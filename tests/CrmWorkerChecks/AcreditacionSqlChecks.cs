using ApiTramites.Services;
using Microsoft.Data.SqlClient;
using System.Data;
using System.Reflection;
using System.Text.RegularExpressions;

internal static class AcreditacionSqlChecks
{
    public static async Task RunAsync()
    {
        var connection = Environment.GetEnvironmentVariable("CRM_CONNECTION_STRING")
            ?? throw new Exception("Configure CRM_CONNECTION_STRING para las comprobaciones con tablas temporales.");
        var type = typeof(SriService).Assembly.GetType("ApiTramites.CrmWorker.SeguimientoCrmSqlService", true)!;
        var service = Activator.CreateInstance(type, connection)!;
        connection = (string)type.GetField("_connectionString", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(service)!;
        await using var cn = new SqlConnection(connection);
        await cn.OpenAsync();
        cn.ChangeDatabase("tempdb");
        await using var setup = cn.CreateCommand();
        setup.CommandText = """
CREATE TABLE #GTSEGUIMIENTOTRAMITES(sec INT PRIMARY KEY,idCliente INT,tramiteNum NVARCHAR(64),nroContestacion NVARCHAR(64),formaPago NVARCHAR(40),fechaAcreditacionFinal DATETIME,fechaActualizacion DATETIME,estadoCrm VARCHAR(30),activo BIT,observacion NVARCHAR(MAX),nombreRazonSocial NVARCHAR(200));
CREATE TABLE #GTSEGUIMIENTOTRAMITESLOG(sec BIGINT IDENTITY PRIMARY KEY,idSeguimiento INT,tipo VARCHAR(40),mensaje NVARCHAR(1500),detalleTecnico NVARCHAR(MAX));
CREATE TABLE #CLIENTES(codCliente INT,nombreRazonSocial NVARCHAR(200),numeroIdentificacion VARCHAR(30),correo NVARCHAR(200),celular VARCHAR(30));
INSERT #GTSEGUIMIENTOTRAMITES(sec,idCliente,tramiteNum,nroContestacion,formaPago,fechaAcreditacionFinal,estadoCrm,activo)
VALUES(1,44,'T1','R1','BANCO',NULL,'CONTESTACION',1),(2,44,'T2','R2','NOTA DE CREDITO',NULL,'EN_NEGOCIACION',1),
(3,44,'T3','R3','BANCO','20260101','CONTESTACION',1),(4,44,'T4','R4','NOTA DE CREDITO',NULL,'CONTESTACION',1),
(5,44,'T5','R5','BANCO',NULL,'FINALIZADO',0);
""";
        await setup.ExecuteNonQueryAsync();
        var worker = File.ReadAllText("ApiTramites/CrmWorker/SeguimientoCrmSqlService.cs");
        var sql = Regex.Match(worker, "private async Task<string> GuardarAcreditacionAsync\\([\\s\\S]*?const string sql = @\"(?<sql>[\\s\\S]*?)\";").Groups["sql"].Value;
        if (string.IsNullOrWhiteSpace(sql)) throw new Exception("No se encontró el SQL real del guardado de acreditación.");
        sql = sql.Replace("dbo.GTSEGUIMIENTOTRAMITESLOG", "#GTSEGUIMIENTOTRAMITESLOG").Replace("dbo.GTSEGUIMIENTOTRAMITES", "#GTSEGUIMIENTOTRAMITES");
        var checks = 0;
        void Check(bool ok, string caso) { if (!ok) throw new Exception(caso); checks++; Console.WriteLine("OK: " + caso); }
        async Task Guardar(int id, DateTime? fecha, string forma, string? resolucion = null, int cliente = 44)
        {
            await using var cmd = new SqlCommand(sql, cn);
            cmd.Parameters.AddWithValue("@sec", id);
            cmd.Parameters.AddWithValue("@cliente", cliente);
            cmd.Parameters.AddWithValue("@tramite", "T" + id);
            cmd.Parameters.AddWithValue("@resolucion", resolucion ?? "R" + id);
            cmd.Parameters.AddWithValue("@formaPago", forma);
            cmd.Parameters.Add("@fecha", SqlDbType.Date).Value = (object?)fecha ?? DBNull.Value;
            cmd.Parameters.AddWithValue("@tipo", fecha.HasValue ? "ACREDITACION_SRI" : "ACREDITACION_PENDIENTE");
            cmd.Parameters.AddWithValue("@mensaje", "Acreditación de prueba");
            cmd.Parameters.AddWithValue("@detalle", "{\"fecha\":\"" + fecha?.ToString("yyyy-MM-dd") + "\"}");
            await cmd.ExecuteNonQueryAsync();
        }
        async Task<bool> FechaYEstado(int id, DateTime? fecha, string estado)
        {
            await using var cmd = new SqlCommand("SELECT fechaAcreditacionFinal,estadoCrm,activo FROM #GTSEGUIMIENTOTRAMITES WHERE sec=@sec", cn);
            cmd.Parameters.AddWithValue("@sec", id);
            await using var dr = await cmd.ExecuteReaderAsync();
            await dr.ReadAsync();
            DateTime? actual = dr.IsDBNull(0) ? null : dr.GetDateTime(0);
            return actual == fecha && dr.GetString(1) == estado && dr.GetBoolean(2) == (estado != "FINALIZADO");
        }
        var banco = new DateTime(2026, 9, 24);
        var nota = new DateTime(2026, 10, 4);
        await Guardar(1, banco, "BANCO");
        Check(await FechaYEstado(1, banco, "CONTESTACION"), "Banco: guarda la acreditación y conserva la orden activa");
        await Guardar(2, nota, "NOTA DE CREDITO");
        Check(await FechaYEstado(2, nota, "EN_NEGOCIACION"), "Nota: guarda la emisión y conserva la negociación activa");
        await Guardar(3, banco, "BANCO");
        Check(await FechaYEstado(3, new DateTime(2026, 1, 1), "CONTESTACION"), "Conserva una fecha manual diferente");
        await Guardar(4, null, "NOTA DE CREDITO");
        Check(await FechaYEstado(4, null, "CONTESTACION"), "Una consulta pendiente no inventa fecha");
        await Guardar(1, banco, "BANCO");
        await using var auditoria = new SqlCommand("SELECT COUNT(*) FROM #GTSEGUIMIENTOTRAMITESLOG WHERE idSeguimiento=1", cn);
        Check((int)(await auditoria.ExecuteScalarAsync())! == 2, "Repetir no duplica el guardado automático ni su evidencia");
        foreach (var caso in new[] { (5,"BANCO","R5",44), (1,"BANCO","OTRA",44), (1,"NOTA DE CREDITO","R1",44), (1,"BANCO","R1",99) })
        {
            try { await Guardar(caso.Item1, banco, caso.Item2, caso.Item3, caso.Item4); throw new Exception("Se aceptó un contexto incorrecto."); }
            catch (SqlException ex) when (ex.Number == 51043) { Check(true, "Rechaza cierre o cambio de cliente, resolución o forma de pago"); }
        }

        var notas = File.ReadAllText("AspxMvc/GestionTributaria/NotasNegociacionesService.cs");
        var metodo = notas[notas.IndexOf("public static void GuardarLiquidacionYPagos(NotaNegociacionDto dto, int usuario, bool cerrar)", StringComparison.Ordinal)..];
        var guardar = Regex.Match(metodo, "new SqlCommand\\(@\"(?<sql>[\\s\\S]*?)\", cn, tx\\)").Groups["sql"].Value;
        if (string.IsNullOrWhiteSpace(guardar)) throw new Exception("No se encontró el SQL real de guardar liquidación.");
        guardar = guardar.Replace("dbo.GTSEGUIMIENTOTRAMITESLOG", "#GTSEGUIMIENTOTRAMITESLOG").Replace("dbo.GTSEGUIMIENTOTRAMITES", "#GTSEGUIMIENTOTRAMITES").Replace("dbo.CLIENTES", "#CLIENTES");
        foreach (var cerrar in new[] { false, true })
        {
            await using var cmd = new SqlCommand(guardar, cn);
            cmd.Parameters.AddWithValue("@sec", 2);
            cmd.Parameters.AddWithValue("@meta", "{}");
            cmd.Parameters.AddWithValue("@nombre", "");
            cmd.Parameters.AddWithValue("@fechaAcred", nota);
            cmd.Parameters.AddWithValue("@cerrar", cerrar);
            cmd.Parameters.AddWithValue("@clienteId", 0);
            foreach (var nombre in new[] { "@ruc", "@correo", "@celular", "@logMensaje" }) cmd.Parameters.AddWithValue(nombre, "prueba");
            await cmd.ExecuteNonQueryAsync();
            Check(await FechaYEstado(2, nota, cerrar ? "FINALIZADO" : "EN_NEGOCIACION"), cerrar
                ? "Solo el cierre explícito finaliza; conserva la fecha de emisión"
                : "Guardar borrador con fecha de emisión no cierra la negociación");
        }
        Console.WriteLine($"Acreditación SQL: {checks} comprobaciones correctas. Solo tablas temporales de tempdb; sin modificar trámites reales.");
    }
}
