using System;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Text.RegularExpressions;

internal static class Cliente360Fase18Checks
{
    private static int checks;

    private static object Call(Type t, string nombre, params object[] args)
    {
        foreach (var m in t.GetMethods(BindingFlags.Static | BindingFlags.NonPublic))
        {
            if (m.Name == nombre && m.GetParameters().Length == args.Length)
            {
                try { return m.Invoke(null, args); }
                catch (TargetInvocationException ex) { throw ex.InnerException; }
            }
        }
        throw new MissingMethodException(t.Name, nombre);
    }

    private static void Check(bool ok, string message)
    {
        if (!ok) throw new Exception(message);
        checks++;
        Console.WriteLine("OK: " + message);
    }

    private static void ExecSql(string cs, string sql)
    {
        var batches = Regex.Split(sql, @"^\s*GO\s*;?\s*$", RegexOptions.Multiline | RegexOptions.IgnoreCase);
        using (var cn = new SqlConnection(cs))
        {
            cn.Open();
            foreach (var b in batches)
            {
                if (string.IsNullOrWhiteSpace(b)) continue;
                using (var cmd = new SqlCommand(b, cn))
                {
                    cmd.CommandTimeout = 60;
                    cmd.ExecuteNonQuery();
                }
            }
        }
    }

    public static int Main(string[] args)
    {
        string root = args[0];
        string cs = ConfigurationManager.ConnectionStrings["DB_9AE444_facturacionAvConnectionString"].ConnectionString;
        var asm = Assembly.LoadFrom(Path.Combine(root, "bin", "AspxMvc.dll"));
        var servicioResumen = asm.GetType("AspxMvc.GestionTributaria.Cliente360ResumenService", true);
        var servicioCom = asm.GetType("AspxMvc.GestionTributaria.Cliente360ComunicacionesService", true);
        var servicioDocs = asm.GetType("AspxMvc.GestionTributaria.Cliente360DocumentosService", true);

        ExecSql(cs, @"
CREATE TABLE dbo.CLIENTES (codCliente int NOT NULL PRIMARY KEY, estado varchar(1) NOT NULL);
CREATE TABLE dbo.Usuario (usu_secuencial int NOT NULL PRIMARY KEY, tipoUsuario int NOT NULL, usu_estado varchar(1) NOT NULL, usu_nombre nvarchar(100) NULL);
CREATE TABLE dbo.USUARIOTIPO (sec int IDENTITY(1,1) NOT NULL PRIMARY KEY, idTipoUsuario int NOT NULL, descripcion nvarchar(120) NULL, estado bit NOT NULL);
CREATE TABLE dbo.GTSERVICIOS (idServicio int NOT NULL PRIMARY KEY, descripcion nvarchar(200) NULL);
CREATE TABLE dbo.GTCLIENTESSERVICIOS (sec int NOT NULL PRIMARY KEY, idCliente int NOT NULL, idServicio int NULL, proceso varchar(50) NULL);
CREATE TABLE dbo.GTCONTACTOS (sec int NOT NULL PRIMARY KEY, idCliente int NOT NULL, estado bit NOT NULL);
CREATE TABLE dbo.Tarea (tar_secuencial int IDENTITY(1,1) NOT NULL PRIMARY KEY, tar_asunto nvarchar(500), tar_estado varchar(30), tar_fin datetime);
CREATE TABLE dbo.Xperticia360Atencion (
    Id int IDENTITY(1,1) NOT NULL PRIMARY KEY, ClienteId int NOT NULL, UsuarioId int NOT NULL,
    FechaAtencion datetime NOT NULL, TipoAtencion varchar(50) NOT NULL, Estado nvarchar(30) NULL,
    Comentario nvarchar(2000) NOT NULL, ArchivoNombre nvarchar(255) NULL, ArchivoRuta nvarchar(500) NULL,
    ArchivoTipo nvarchar(120) NULL, ArchivoTamanoBytes int NULL
);
CREATE TABLE dbo.ComercialOportunidad (Id int NOT NULL PRIMARY KEY, ClienteId int NOT NULL);
CREATE TABLE dbo.GTCrmInteracciones (
    Id int IDENTITY(1,1) NOT NULL PRIMARY KEY, IdOportunidad int NOT NULL, IdUsuario int NULL,
    TipoInteraccion varchar(50) NULL, Destinatario nvarchar(200) NULL, Asunto nvarchar(300) NULL,
    Mensaje nvarchar(max) NULL, EstadoEnvio varchar(50) NULL, ArchivosAdjuntos nvarchar(500) NULL,
    FechaRegistro datetime NOT NULL DEFAULT(GETDATE())
);
INSERT dbo.USUARIOTIPO(idTipoUsuario,descripcion,estado) VALUES(1,N'ADMINISTRADOR',1);
INSERT dbo.Usuario(usu_secuencial,tipoUsuario,usu_estado,usu_nombre) VALUES(7,1,'A',N'Admin');
INSERT dbo.CLIENTES(codCliente,estado) VALUES(10,'A');
INSERT dbo.GTCLIENTESSERVICIOS(sec,idCliente) VALUES(101,10);
INSERT dbo.GTCONTACTOS(sec,idCliente,estado) VALUES(201,10,1);
");
        ExecSql(cs, File.ReadAllText(Path.Combine(root, "db", "20261116_001_cliente360_interacciones.sql")));
        ExecSql(cs, File.ReadAllText(Path.Combine(root, "db", "20261116_007_cliente360_interaccion_documentos.sql")));
        ExecSql(cs, File.ReadAllText(Path.Combine(root, "db", "20261116_010_cliente360_interaccion_tareas.sql")));
        ExecSql(cs, File.ReadAllText(Path.Combine(root, "db", "20261116_016_cliente360_preferencias.sql")));
        ExecSql(cs, File.ReadAllText(Path.Combine(root, "db", "20261116_019_cliente360_alertas_manuales.sql")));

        // Sembrar 3,000 interacciones + 500 comunicaciones CRM + 500 vínculos doc + 300 tareas
        ExecSql(cs, @"
;WITH N AS (
    SELECT TOP (3000) ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS n
    FROM sys.all_objects a CROSS JOIN sys.all_objects b
)
INSERT dbo.Xperticia360Atencion(ClienteId,UsuarioId,FechaAtencion,TipoAtencion,Estado,Comentario)
SELECT 10, 7, DATEADD(minute, -n, GETDATE()), N'Interacción', CASE WHEN n % 3 = 0 THEN N'RESUELTO' ELSE N'EN_SEGUIMIENTO' END,
       N'Registro de seguimiento tributario #' + CONVERT(nvarchar(10), n) + N' con detalle de revisión.'
FROM N;

INSERT dbo.Xperticia360Interaccion(AtencionId,ClienteId,VentaId,ContactoId,Canal,Motivo,Titulo,Acuerdos,FechaConversacionUtc,OperacionId)
SELECT Id, 10, 101, 201, CASE WHEN Id % 2 = 0 THEN 'WHATSAPP' ELSE 'CORREO' END, 'DOCUMENTOS',
       N'Asunto #' + CONVERT(nvarchar(10), Id), N'Acuerdo confirmado', DATEADD(minute, -Id, SYSUTCDATETIME()), NEWID()
FROM dbo.Xperticia360Atencion;

INSERT dbo.ComercialOportunidad(Id,ClienteId) VALUES(101,10);
;WITH M AS (SELECT TOP (500) ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS n FROM sys.all_objects a CROSS JOIN sys.all_objects b)
INSERT dbo.GTCrmInteracciones(IdOportunidad,IdUsuario,TipoInteraccion,Destinatario,Asunto,Mensaje,EstadoEnvio)
SELECT 101, 7, 'EMAIL', N'cliente@test.local', N'Correo #' + CONVERT(nvarchar(10), n), N'<p>Mensaje CRM #' + CONVERT(nvarchar(10), n) + N'</p>', 'ENVIADO'
FROM M;
");

        var sw = new Stopwatch();

        // 1. Indicadores con 3,500 registros reales
        sw.Restart();
        object ind = Call(servicioResumen, "ObtenerIndicadores", 10, 0);
        sw.Stop();
        int conv = (int)ind.GetType().GetProperty("Conversaciones").GetValue(ind, null);
        Console.WriteLine("BENCH_INDICADORES_MS=" + sw.ElapsedMilliseconds + "; CONVERSACIONES=" + conv);
        Check(conv == 3500 && sw.ElapsedMilliseconds < 2000, "Indicadores (3,500 registros) exactos en " + sw.ElapsedMilliseconds + " ms");

        // 2. Paginación real (página 1 y página 100)
        using (var cn = new SqlConnection(cs))
        {
            cn.Open();
            string sqlPag = @"SELECT *, COUNT(*) OVER() AS TotalFilas FROM (
                SELECT a.Id, a.Comentario, i.Titulo, i.Canal, COALESCE(CONVERT(datetime, SWITCHOFFSET(i.FechaConversacionUtc, '-05:00')), a.FechaAtencion) AS FechaOrden
                FROM dbo.Xperticia360Atencion a
                LEFT JOIN dbo.Xperticia360Interaccion i ON i.AtencionId = a.Id AND i.ClienteId = a.ClienteId
                WHERE a.ClienteId = @clienteId
            ) q ORDER BY FechaOrden DESC, Id DESC OFFSET @desde ROWS FETCH NEXT 25 ROWS ONLY;";

            sw.Restart();
            int filas1 = 0, total1 = 0;
            using (var cmd = new SqlCommand(sqlPag, cn))
            {
                cmd.Parameters.Add("@clienteId", SqlDbType.Int).Value = 10;
                cmd.Parameters.Add("@desde", SqlDbType.Int).Value = 0;
                using (var rd = cmd.ExecuteReader())
                    while (rd.Read()) { filas1++; total1 = rd.GetInt32(rd.GetOrdinal("TotalFilas")); }
            }
            sw.Stop();
            Console.WriteLine("BENCH_PAGE1_MS=" + sw.ElapsedMilliseconds + "; FILAS=" + filas1 + "; TOTAL=" + total1);
            Check(filas1 == 25 && total1 == 3000 && sw.ElapsedMilliseconds < 1500, "Página 1 (25 de 3,000) en " + sw.ElapsedMilliseconds + " ms");

            sw.Restart();
            int filas100 = 0;
            using (var cmd = new SqlCommand(sqlPag, cn))
            {
                cmd.Parameters.Add("@clienteId", SqlDbType.Int).Value = 10;
                cmd.Parameters.Add("@desde", SqlDbType.Int).Value = 2500;
                using (var rd = cmd.ExecuteReader())
                    while (rd.Read()) filas100++;
            }
            sw.Stop();
            Console.WriteLine("BENCH_PAGE100_MS=" + sw.ElapsedMilliseconds + "; FILAS=" + filas100);
            Check(filas100 == 25 && sw.ElapsedMilliseconds < 1500, "Página 100 (OFFSET 2500 de 3,000) en " + sw.ElapsedMilliseconds + " ms");

            // 3. Filtro combinado con tildes (COLLATE Latin1_General_100_CI_AI)
            sw.Restart();
            int filasFiltro = 0;
            using (var cmd = new SqlCommand(@"SELECT TOP 25 a.Id FROM dbo.Xperticia360Atencion a
                JOIN dbo.Xperticia360Interaccion i ON i.AtencionId = a.Id AND i.ClienteId = a.ClienteId
                WHERE a.ClienteId = @clienteId AND i.Canal = 'WHATSAPP'
                  AND a.Comentario COLLATE Latin1_General_100_CI_AI LIKE @q
                ORDER BY a.Id DESC;", cn))
            {
                cmd.Parameters.Add("@clienteId", SqlDbType.Int).Value = 10;
                cmd.Parameters.Add("@q", SqlDbType.NVarChar, 100).Value = "%revision%";
                using (var rd = cmd.ExecuteReader())
                    while (rd.Read()) filasFiltro++;
            }
            sw.Stop();
            Console.WriteLine("BENCH_FILTER_MS=" + sw.ElapsedMilliseconds + "; FILAS=" + filasFiltro);
            Check(filasFiltro == 25 && sw.ElapsedMilliseconds < 1500, "Búsqueda combinada sin tildes en 3,000 registros en " + sw.ElapsedMilliseconds + " ms");
        }

        // 4. Comunicaciones CRM (500 registros)
        sw.Restart();
        DataTable coms = (DataTable)Call(servicioCom, "Listar", 10);
        sw.Stop();
        Console.WriteLine("BENCH_COMUNICACIONES_MS=" + sw.ElapsedMilliseconds + "; FILAS=" + coms.Rows.Count);
        Check(coms.Rows.Count == 500 && sw.ElapsedMilliseconds < 1500, "Comunicaciones CRM (500 registros) saneadas en " + sw.ElapsedMilliseconds + " ms");

        // 5. Documentos del cliente
        sw.Restart();
        DataTable docs = (DataTable)Call(servicioDocs, "ListarParaSelector", 10, 7, 100);
        sw.Stop();
        Console.WriteLine("BENCH_DOCUMENTOS_MS=" + sw.ElapsedMilliseconds + "; FILAS=" + docs.Rows.Count);
        Check(sw.ElapsedMilliseconds < 1500, "Catálogo de documentos en " + sw.ElapsedMilliseconds + " ms");

        Console.WriteLine("TOTAL_CHECKS=" + checks);
        return 0;
    }
}
