using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Xml;
using AspxMvc.Clases;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Formatting = Newtonsoft.Json.Formatting;

internal static class EfactOperacionesSqlChecks
{
    private const string Database = "db_aab800_numerosacesores";
    private const long UserA = 900000000000111L, UserB = 900000000000222L;
    private static string connection, root, path, run, environment, documentA, documentB, name;
    private static int customerA, customerB, saleA, saleB, invoice, checks;
    private static bool fixturesCommitted;
    private static JObject manifest;
    private static readonly List<Process> children = new List<Process>();
    private static readonly string[] Cases = { "recarga", "factura", "concurrente", "timeout", "http", "incompleto", "reservada", "firma" };
    private static void Check(bool value, string label) { if (!value) throw new InvalidOperationException("Falló: " + label); checks++; Console.WriteLine("OK: " + label); }
    private static SqlConnection Open()
    {
        var sql = new SqlConnection(connection);
        try
        {
            sql.Open();
            using (var command = new SqlCommand(@"SET ANSI_NULLS ON; SET ANSI_PADDING ON; SET ANSI_WARNINGS ON;
SET ARITHABORT ON; SET CONCAT_NULL_YIELDS_NULL ON; SET QUOTED_IDENTIFIER ON; SET NUMERIC_ROUNDABORT OFF;", sql))
            { command.CommandTimeout = 10; command.ExecuteNonQuery(); }
            return sql;
        }
        catch { sql.Dispose(); throw; }
    }
    private static SqlCommand Command(SqlConnection sql, string text, SqlTransaction transaction = null) { return new SqlCommand(text, sql, transaction) { CommandTimeout = 10 }; }
    private static void Add(SqlCommand command, string name, object value) { command.Parameters.AddWithValue(name, value ?? DBNull.Value); }
    private static EfactOperacionRepositorio Repository() { return new EfactOperacionRepositorio(connection); }
    private static string Quote(string value) { return "[" + value.Replace("]", "]]") + "]"; }
    private static void Configure()
    {
        var xml = new XmlDocument(); xml.Load(Path.Combine(root, "Web.config"));
        var node = xml.SelectSingleNode("/configuration/connectionStrings/add[@name='DB_9AE444_facturacionAvConnectionString']");
        if (node == null) throw new InvalidOperationException("No existe la conexión esperada.");
        var builder = new SqlConnectionStringBuilder(node.Attributes["connectionString"].Value);
        if (builder.DataSource != "localhost" || builder.InitialCatalog != Database || !string.IsNullOrEmpty(builder.AttachDBFilename))
            throw new InvalidOperationException("Solo se permite la base SQL local previamente autorizada.");
        builder.ConnectTimeout = 5; builder.ApplicationName = "EfactOperacionesSqlChecks"; connection = builder.ConnectionString;
        using (var sql = Open())
        using (var command = Command(sql, "SELECT DB_NAME(),CONVERT(nvarchar(128),SERVERPROPERTY('MachineName'));"))
        using (var reader = command.ExecuteReader())
        { reader.Read(); if (reader.GetString(0) != Database || !string.Equals(reader.GetString(1), Environment.MachineName, StringComparison.OrdinalIgnoreCase)) throw new InvalidOperationException("El destino SQL efectivo no es la máquina local."); }
    }
    private static void Preflight()
    {
        Check(Repository().Disponible, "Repositorio real compatible con las 33 columnas instaladas; no se instala ningún script");
        Check(new EfactVinculoRepositorio(connection).Disponible, "Vinculación instalada y compatible");
        using (var sql = Open())
        using (var command = Command(sql, @"
SELECT CASE WHEN NOT EXISTS(SELECT 1 FROM sys.triggers WHERE parent_id IN(OBJECT_ID(N'dbo.CLIENTES'),OBJECT_ID(N'dbo.GTCLIENTESSERVICIOS'),OBJECT_ID(N'dbo.FacturacionElectronicaFacturas'),OBJECT_ID(N'dbo.ClienteEfactVinculo'),OBJECT_ID(N'dbo.EfactOperacion')) AND is_disabled=0)
 AND OBJECT_ID(N'dbo.FacturacionElectronicaFacturas',N'U') IS NOT NULL
 AND NOT EXISTS(SELECT 1 FROM sys.columns WHERE object_id=OBJECT_ID(N'dbo.CLIENTES') AND is_nullable=0 AND is_identity=0 AND default_object_id=0)
 AND NOT EXISTS(SELECT 1 FROM sys.columns WHERE object_id=OBJECT_ID(N'dbo.GTCLIENTESSERVICIOS') AND is_nullable=0 AND is_identity=0 AND default_object_id=0)
 AND EXISTS(SELECT 1 FROM sys.columns WHERE object_id=OBJECT_ID(N'dbo.GTCLIENTESSERVICIOS') AND name=N'sec' AND is_identity=1)
 AND EXISTS(SELECT 1 FROM sys.columns WHERE object_id=OBJECT_ID(N'dbo.FacturacionElectronicaFacturas') AND name=N'IdFactura' AND is_identity=1)
 AND NOT EXISTS(SELECT 1 FROM sys.columns WHERE object_id=OBJECT_ID(N'dbo.FacturacionElectronicaFacturas') AND is_nullable=0 AND is_identity=0 AND default_object_id=0
  AND name NOT IN(N'VentaId',N'FechaEmision',N'Ruc',N'RazonSocial',N'Concepto',N'Base',N'Tarifa',N'ValorAlIva',N'VentasACredito',N'CreadoPorId'))
 AND NOT EXISTS(SELECT 1 FROM sys.foreign_keys WHERE referenced_object_id IN(OBJECT_ID(N'dbo.CLIENTES'),OBJECT_ID(N'dbo.GTCLIENTESSERVICIOS'),OBJECT_ID(N'dbo.FacturacionElectronicaFacturas'),OBJECT_ID(N'dbo.ClienteEfactVinculo'),OBJECT_ID(N'dbo.EfactOperacion')) AND(is_disabled=1 OR is_not_trusted=1))
 THEN 1 ELSE 0 END;"))
        { Check(Convert.ToInt32(command.ExecuteScalar()) == 1, "Fixtures compatibles y sin triggers/dependencias deshabilitadas"); }
    }
    private static string Baseline()
    {
        var result = new List<string>();
        using (var sql = Open())
        foreach (string table in new[] { "CLIENTES", "GTCLIENTESSERVICIOS", "FacturacionElectronicaFacturas", "ClienteEfactVinculo", "EfactOperacion" })
        using (var command = Command(sql, "SELECT CONCAT(COUNT_BIG(*),':',COALESCE(CHECKSUM_AGG(BINARY_CHECKSUM(*)),0)) FROM dbo." + Quote(table))) result.Add((string)command.ExecuteScalar());
        return string.Join("|", result);
    }
    private static void Save()
    {
        manifest["clienteA"] = customerA; manifest["clienteB"] = customerB; manifest["ventaA"] = saleA; manifest["ventaB"] = saleB; manifest["factura"] = invoice;
        File.WriteAllText(path, manifest.ToString(Formatting.Indented));
    }
    private static void Create()
    {
        run = Guid.NewGuid().ToString("N"); environment = "SQLTEST-OPS-" + run; name = "PRUEBA SQL EFACT OPS " + run;
        documentA = "EFSOP" + run.Substring(0, 7) + "A"; documentB = "EFSOP" + run.Substring(0, 7) + "B";
        manifest = new JObject { { "servidor", "localhost" }, { "base", Database }, { "run", run }, { "ambiente", environment },
            { "nombre", name }, { "documentoA", documentA }, { "documentoB", documentB }, { "maximoFilas", 17 }, { "limpiezaConfirmada", false } }; Save();
        using (var sql = Open())
        using (var transaction = sql.BeginTransaction())
        {
            using (var command = Command(sql, @"
IF EXISTS(SELECT 1 FROM dbo.CLIENTES WHERE numeroIdentificacion IN(@docA,@docB) OR nombreRazonSocial=@nombre)
 THROW 51200,'Los marcadores ficticios ya existen.',1;
INSERT dbo.CLIENTES(nombreRazonSocial,numeroIdentificacion) OUTPUT INSERTED.codCliente,INSERTED.numeroIdentificacion VALUES(@nombre,@docA),(@nombre,@docB);", transaction))
            {
                Add(command, "@nombre", name); Add(command, "@docA", documentA); Add(command, "@docB", documentB);
                using (var reader = command.ExecuteReader()) while (reader.Read()) { if (reader.GetString(1) == documentA) customerA = reader.GetInt32(0); else if (reader.GetString(1) == documentB) customerB = reader.GetInt32(0); else throw new InvalidOperationException("ID ficticio inesperado."); }
            }
            Check(customerA > 0 && customerB > 0 && customerA != customerB, "Clientes ficticios identificados por documento exacto");
            using (var command = Command(sql, @"
INSERT dbo.GTCLIENTESSERVICIOS(idCliente,proceso,Detalle,estado,estadoEliminado,vendido)
 OUTPUT INSERTED.sec,INSERTED.idCliente VALUES(@a,@procesoA,@nombre,'EFACT_SQL_TEST','SI',0),(@b,@procesoB,@nombre,'EFACT_SQL_TEST','SI',0);", transaction))
            {
                Add(command, "@a", customerA); Add(command, "@b", customerB); Add(command, "@nombre", name); Add(command, "@procesoA", run + "-A"); Add(command, "@procesoB", run + "-B");
                using (var reader = command.ExecuteReader()) while (reader.Read()) { if (reader.GetInt32(1) == customerA) saleA = reader.GetInt32(0); else if (reader.GetInt32(1) == customerB) saleB = reader.GetInt32(0); else throw new InvalidOperationException("Venta ficticia inesperada."); }
            }
            Check(saleA > 0 && saleB > 0 && saleA != saleB, "Ventas ficticias asociadas únicamente a los dos clientes ficticios");
            using (var command = Command(sql, @"
INSERT dbo.FacturacionElectronicaFacturas(VentaId,FechaEmision,Ruc,RazonSocial,Concepto,Base,Tarifa,ValorAlIva,VentasACredito,CreadoPorId)
 OUTPUT INSERTED.IdFactura VALUES(@venta,CONVERT(date,SYSUTCDATETIME()),@doc,@nombre,@nombre,0,15,0,0,0);", transaction))
            { Add(command, "@venta", saleA); Add(command, "@doc", documentA); Add(command, "@nombre", name); invoice = Convert.ToInt32(command.ExecuteScalar()); }
            Save(); transaction.Commit(); fixturesCommitted = true;
        }
        var links = new EfactVinculoRepositorio(connection);
        foreach (int id in new[] { customerA, customerB })
        {
            Check(links.IntentarIniciar(id, "Efact", environment, "PASAPORTE", id == customerA ? documentA : documentB, run + "-vinculo-" + id), "Reserva ficticia de vinculación creada");
            links.Completar(id, "Efact", environment, run + "-vinculo-" + id, new EfactRegistroResultado { Estado = EfactRegistroEstado.RegistroConfirmado, IdUsuario = id == customerA ? UserA : UserB, IdVendedor = 900000000000333L, HttpStatus = 201 });
        }
        Console.WriteLine("Manifiesto de recuperación: " + path);
    }
    private static void Load()
    {
        manifest = JObject.Parse(File.ReadAllText(path)); run = (string)manifest["run"]; environment = (string)manifest["ambiente"]; name = (string)manifest["nombre"];
        if (Guid.ParseExact(run, "N") == Guid.Empty || environment != "SQLTEST-OPS-" + run || (string)manifest["base"] != Database) throw new InvalidOperationException("Manifiesto inválido.");
        documentA = (string)manifest["documentoA"]; documentB = (string)manifest["documentoB"]; customerA = (int)manifest["clienteA"]; customerB = (int)manifest["clienteB"];
        saleA = (int)manifest["ventaA"]; saleB = (int)manifest["ventaB"]; invoice = (int)manifest["factura"];
        if (name != "PRUEBA SQL EFACT OPS " + run || documentA != "EFSOP" + run.Substring(0, 7) + "A"
            || documentB != "EFSOP" + run.Substring(0, 7) + "B" || customerA <= 0 || customerB <= 0 || customerA == customerB
            || saleA <= 0 || saleB <= 0 || saleA == saleB || invoice <= 0 || (int)manifest["maximoFilas"] != 17)
            throw new InvalidOperationException("Los identificadores o marcadores del manifiesto no corresponden a una ejecución completa de este harness.");
    }
    private static EfactOperacionSolicitud Request(string test)
    {
        string type = test == "recarga" ? "RECARGA_DOCUMENTOS" : test == "factura" ? "EMISION_FACTURA" : test == "firma" ? "FIRMA_SOLICITUD" : "FIRMA_PAGO";
        string key = test == "recarga" ? saleA.ToString(CultureInfo.InvariantCulture) : test == "factura" ? invoice.ToString(CultureInfo.InvariantCulture) : test == "firma" ? run : (900001 + Array.IndexOf(Cases, test)).ToString(CultureInfo.InvariantCulture);
        return new EfactOperacionSolicitud { ClienteId = customerA, IdUsuario = UserA, Proveedor = "Efact", Ambiente = environment, Tipo = type,
            VentaId = saleA, FacturaId = test == "factura" ? (int?)invoice : null, ClaveOperacion = key, RequestId = run + "-" + test,
            HuellaSolicitud = EfactOperacionValidacion.Huella(new JObject { { "casoFicticio", test }, { "run", run } }) };
    }
    private static EfactApiRespuesta Response(int status = 201) { return new EfactApiRespuesta { HttpStatus = status, Contenido = "{}", ResultadoDesconocido = false }; }
    private static EfactOperacionResultado Result(string test)
    {
        var result = new EfactOperacionResultado { Estado = "PENDIENTE", IdUsuario = UserA, HttpStatus = 201 };
        if (test == "recarga") { result.PurchaseId = run; result.IdReporte = 900000000000444L; result.EstadoExterno = "Pendiente"; }
        else if (test == "factura") { result.CodFactura = 900000000000555L; result.EstadoSRI = "AUTORIZADO"; result.FacturaAutorizada = true; result.Estado = "CONFIRMADA"; }
        else { result.SolicitudId = test == "firma" ? 900000000000666L : long.Parse(Request(test).ClaveOperacion, CultureInfo.InvariantCulture); result.EstadoPago = "PENDIENTE_PAGO"; }
        return result;
    }
    private static EfactOperacionResultado Execute(string test, Func<Task<EfactApiRespuesta>> send, Func<EfactApiRespuesta, EfactOperacionResultado> parse)
    { return new EfactOperacionCoordinador(Repository()).EjecutarAsync(Request(test), send, parse).GetAwaiter().GetResult(); }
    private static Process Child(string mode, string worker = null)
    {
        var process = Process.Start(new ProcessStartInfo(Process.GetCurrentProcess().MainModule.FileName,
            mode + " \"" + root + "\" \"" + path + "\"" + (worker == null ? "" : " " + worker)) { UseShellExecute = false, CreateNoWindow = true });
        children.Add(process); return process;
    }
    private static bool WaitFile(string file, int seconds)
    {
        var clock = Stopwatch.StartNew(); while (!File.Exists(file) && clock.Elapsed < TimeSpan.FromSeconds(seconds)) Thread.Sleep(50); return File.Exists(file);
    }
    private sealed class WorkerRepository : IEfactOperacionRepositorio
    {
        private readonly EfactOperacionRepositorio inner = Repository(); private readonly string id; private bool initial = true;
        internal WorkerRepository(string id) { this.id = id; }
        public bool Disponible { get { return inner.Disponible; } }
        public EfactOperacionPersistida Consultar(EfactOperacionSolicitud request)
        {
            var value = inner.Consultar(request);
            if (initial) { initial = false; if (value != null) throw new InvalidOperationException("La carrera debe comenzar con dos lecturas vacías."); File.WriteAllText(Path.Combine(Path.GetDirectoryName(path), id + ".ready"), run); if (!WaitFile(Path.Combine(Path.GetDirectoryName(path), "start.flag"), 20)) throw new TimeoutException("Barrera de procesos no liberada."); }
            return value;
        }
        public bool IntentarIniciar(EfactOperacionSolicitud r) { return inner.IntentarIniciar(r); }
        public void Completar(EfactOperacionSolicitud r, EfactOperacionResultado value) { inner.Completar(r, value); }
    }
    private static void Worker(string id)
    {
        if (id != "worker1" && id != "worker2") throw new InvalidOperationException("Proceso de prueba desconocido.");
        var result = new EfactOperacionCoordinador(new WorkerRepository(id)).EjecutarAsync(Request("concurrente"), () => {
            File.WriteAllText(Path.Combine(Path.GetDirectoryName(path), id + ".sent"), run); return Task.FromResult(Response());
        }, response => Result("concurrente")).GetAwaiter().GetResult();
        Check(result.Estado == "PENDIENTE" || result.Estado == "RESULTADO_DESCONOCIDO", "Resultado de proceso concurrente controlado");
    }
    private static void CasesRun()
    {
        int calls = 0; Func<Task<EfactApiRespuesta>> fake = () => { calls++; return Task.FromResult(Response()); };
        Check(Execute("recarga", fake, r => Result("recarga")).PurchaseId == run, "PurchaseId conservado con SQL real y respuesta simulada");
        var stored = Repository().Consultar(Request("recarga")); Check(stored.Resultado.IdUsuario == UserA && stored.Resultado.IdReporte == 900000000000444L, "IDs recuperados desde conexión SQL nueva");
        Check(Execute("recarga", fake, r => Result("recarga")).PurchaseId == run && calls == 1, "Duplicado no repite envío simulado");
        var child = Child("--read-only"); if (!child.WaitForExit(20000)) throw new TimeoutException("No terminó la recuperación independiente."); Check(child.ExitCode == 0, "Recuperación independiente de proceso/Session aprobada");
        var changed = Request("recarga"); changed.HuellaSolicitud = new string('a', 64);
        Check(new EfactOperacionCoordinador(Repository()).EjecutarAsync(changed, fake, r => Result("recarga")).GetAwaiter().GetResult().Estado == "RECHAZADA" && calls == 1, "Misma clave con otro contenido rechazada");
        changed = Request("recarga"); changed.ClienteId = customerB; changed.IdUsuario = UserB;
        Check(new EfactOperacionCoordinador(Repository()).EjecutarAsync(changed, fake, r => Result("recarga")).GetAwaiter().GetResult().Estado != "PENDIENTE" && calls == 1, "Venta de otro cliente rechazada antes del envío");
        Check(Execute("factura", fake, r => Result("factura")).CodFactura == 900000000000555L, "Factura ficticia asociada a su cliente/venta y codfactura persistido");
        changed = Request("factura"); changed.ClienteId = customerB; changed.IdUsuario = UserB; changed.VentaId = saleB;
        Check(new EfactOperacionCoordinador(Repository()).EjecutarAsync(changed, fake, r => Result("factura")).GetAwaiter().GetResult().Estado != "CONFIRMADA" && calls == 2, "Factura local ajena rechazada antes del envío");
        var left = Child("--worker-autorizado", "worker1"); var right = Child("--worker-autorizado", "worker2");
        string folder = Path.GetDirectoryName(path);
        Check(WaitFile(Path.Combine(folder, "worker1.ready"), 15) && WaitFile(Path.Combine(folder, "worker2.ready"), 15), "Dos procesos OS alcanzan lectura inicial vacía");
        File.WriteAllText(Path.Combine(folder, "start.flag"), run);
        Check(left.WaitForExit(45000) && right.WaitForExit(45000) && left.ExitCode == 0 && right.ExitCode == 0, "Carrera SQL entre dos procesos finaliza correctamente");
        Check(new[] { "worker1.sent", "worker2.sent" }.Count(f => File.Exists(Path.Combine(folder, f))) == 1, "Una sola invocación simulada después de reservas concurrentes SQL");
        Check(Repository().Consultar(Request("concurrente")).Resultado.SolicitudId == Result("concurrente").SolicitudId, "SolicitudId del ganador recuperado de SQL");
        foreach (string test in new[] { "timeout", "http", "incompleto" })
        {
            int attempts = 0; Func<Task<EfactApiRespuesta>> send = () => { attempts++; if (test == "timeout") throw new TaskCanceledException(); return Task.FromResult(Response(test == "http" ? 400 : 201)); };
            Func<EfactApiRespuesta, EfactOperacionResultado> parse = r => new EfactOperacionResultado { Estado = test == "http" ? "RECHAZADA" : "CONFIRMADA" };
            var result = Execute(test, send, parse); Check(result.Estado == (test == "http" ? "RECHAZADA" : "RESULTADO_DESCONOCIDO"), "Estado durable correcto: " + test);
            Execute(test, send, parse); Check(attempts == 1 && Repository().Consultar(Request(test)).Resultado.Estado == result.Estado, "Resultado " + test + " sobrevive reapertura y no se reenvía");
        }
        Check(Execute("firma", fake, r => Result("firma")).SolicitudId == 900000000000666L, "Identificador ficticio de firma persistido sin crear firma externa");
        var reserve = Request("reservada"); Check(Repository().IntentarIniciar(reserve), "Reserva durable sin respuesta creada");
        var badReference = EfactOperacionValidacion.Copiar(reserve); badReference.RequestId = run + "-referencia-ajena"; bool rejected = false;
        try { Repository().Completar(badReference, Result("reservada")); } catch (InvalidOperationException) { rejected = true; }
        Check(rejected, "Respuesta con referencia ajena no completa la reserva");
        int unknownSends = 0; Check(Execute("reservada", () => { unknownSends++; return Task.FromResult(Response()); }, r => Result("reservada")).Estado == "RESULTADO_DESCONOCIDO" && unknownSends == 0, "Reserva interrumpida permanece bloqueada");
        Check(Repository().ActualizarSeguimiento(Request("recarga"), new EfactOperacionResultado { PurchaseId = run, IdUsuario = UserA, Aprobada = true, SaldoAplicado = false, EstadoExterno = "Aprobada" }), "Seguimiento SQL conserva aprobación y saldo como hechos distintos");
        stored = Repository().Consultar(Request("recarga")); Check(stored.Resultado.Estado == "PENDIENTE" && stored.Resultado.Aprobada == true && stored.Resultado.SaldoAplicado == false && stored.UltimaConsultaUtc.HasValue, "Seguimiento no sustituye resultado inicial del POST ni identificadores");
        Check(!Repository().ActualizarSeguimiento(Request("recarga"), new EfactOperacionResultado { PurchaseId = Guid.NewGuid().ToString("N"), Aprobada = false }), "Seguimiento con purchaseId ajeno no cambia datos");
        Check(Repository().ListarPorCliente(customerA, "Efact", environment).Count <= 10, "Límite máximo de diez operaciones ficticias respetado");
    }
    private static void ReadIndependent()
    {
        var value = new EfactOperacionCoordinador(Repository()).ConsultarExistente(Request("recarga"));
        Check(value != null && value.PurchaseId == run && value.IdUsuario == UserA && value.IdReporte == 900000000000444L, "Proceso nuevo recupera cuenta, purchaseId y reporte sin Session ni transporte");
    }
    private static void StopChildren()
    {
        foreach (var process in children) { try { if (!process.HasExited) { process.Kill(); if (!process.WaitForExit(10000)) throw new InvalidOperationException("Un proceso no se detuvo; conservar manifiesto."); } } catch (InvalidOperationException) { if (!process.HasExited) throw; } }
    }
    private static void RequireStoppedProcesses()
    {
        string original = Path.Combine(Path.GetDirectoryName(path), "EfactOperacionesSqlChecks.exe");
        foreach (var process in Process.GetProcessesByName("EfactOperacionesSqlChecks"))
        using (process)
        {
            if (process.Id == Process.GetCurrentProcess().Id) continue;
            try
            {
                if (!process.HasExited && string.Equals(process.MainModule.FileName, original, StringComparison.OrdinalIgnoreCase))
                    throw new InvalidOperationException("La ejecución original todavía tiene procesos activos; no se inicia recuperación concurrente.");
            }
            catch (System.ComponentModel.Win32Exception) { throw new InvalidOperationException("No se pudo comprobar que los procesos de prueba estén detenidos; limpieza bloqueada."); }
        }
    }
    private static void DetermineCommit()
    {
        using (var sql = Open())
        using (var command = Command(sql, @"
SELECT(SELECT COUNT(*) FROM dbo.CLIENTES WHERE(codCliente=@a AND numeroIdentificacion=@docA AND nombreRazonSocial=@nombre) OR(codCliente=@b AND numeroIdentificacion=@docB AND nombreRazonSocial=@nombre)),
 (SELECT COUNT(*) FROM dbo.GTCLIENTESSERVICIOS WHERE((sec=@ventaA AND idCliente=@a AND proceso=@run+'-A') OR(sec=@ventaB AND idCliente=@b AND proceso=@run+'-B')) AND Detalle=@nombre AND estadoEliminado='SI' AND estado='EFACT_SQL_TEST'),
 (SELECT COUNT(*) FROM dbo.FacturacionElectronicaFacturas WHERE IdFactura=@factura AND VentaId=@ventaA AND Ruc=@docA AND RazonSocial=@nombre AND Concepto=@nombre);"))
        {
            FixtureParameters(command);
            using (var reader = command.ExecuteReader())
            {
                reader.Read(); int customers = reader.GetInt32(0), sales = reader.GetInt32(1), invoices = reader.GetInt32(2);
                if (customers == 0 && sales == 0 && invoices == 0) fixturesCommitted = false;
                else if (customers == 2 && sales == 2 && invoices == 1) fixturesCommitted = true;
                else throw new InvalidOperationException("Estado parcial o marcadores cambiados: conservar manifiesto y revisar antes de limpiar.");
            }
        }
    }
    private sealed class ForeignKey
    {
        internal string Child, Parent;
        internal readonly List<string> Join = new List<string>();
    }
    private static void FixtureParameters(SqlCommand command)
    {
        Add(command, "@a", customerA); Add(command, "@b", customerB); Add(command, "@ventaA", saleA); Add(command, "@ventaB", saleB);
        Add(command, "@factura", invoice); Add(command, "@ambiente", environment); Add(command, "@nombre", name); Add(command, "@docA", documentA); Add(command, "@docB", documentB); Add(command, "@run", run);
    }
    private static void Cleanup()
    {
        StopChildren(); RequireStoppedProcesses();
        if (manifest == null) return;
        if (!fixturesCommitted)
        {
            using (var sql = Open())
            using (var command = Command(sql, @"
SELECT(SELECT COUNT(*) FROM dbo.CLIENTES WHERE nombreRazonSocial=@nombre OR numeroIdentificacion IN(@docA,@docB))
 +(SELECT COUNT(*) FROM dbo.GTCLIENTESSERVICIOS WHERE proceso IN(@run+'-A',@run+'-B') OR Detalle=@nombre)
 +(SELECT COUNT(*) FROM dbo.FacturacionElectronicaFacturas WHERE RazonSocial=@nombre OR Concepto=@nombre)
 +(SELECT COUNT(*) FROM dbo.ClienteEfactVinculo WHERE Ambiente=@ambiente)
 +(SELECT COUNT(*) FROM dbo.EfactOperacion WHERE Ambiente=@ambiente);"))
            { FixtureParameters(command); Check(Convert.ToInt32(command.ExecuteScalar()) == 0, "Fallo previo al commit: rollback de fixtures verificado sin borrar otras filas"); }
            manifest["limpiezaConfirmada"] = true; Save(); return;
        }
        using (var sql = Open())
        using (var transaction = sql.BeginTransaction(IsolationLevel.Serializable))
        {
            using (var command = Command(sql, @"
SELECT codCliente FROM dbo.CLIENTES WITH(XLOCK,HOLDLOCK) WHERE codCliente IN(@a,@b);
SELECT sec FROM dbo.GTCLIENTESSERVICIOS WITH(XLOCK,HOLDLOCK) WHERE sec IN(@ventaA,@ventaB);
SELECT IdFactura FROM dbo.FacturacionElectronicaFacturas WITH(XLOCK,HOLDLOCK) WHERE IdFactura=@factura;
SELECT ClienteId FROM dbo.ClienteEfactVinculo WITH(XLOCK,HOLDLOCK) WHERE ClienteId IN(@a,@b);
SELECT ClienteId FROM dbo.EfactOperacion WITH(XLOCK,HOLDLOCK) WHERE ClienteId IN(@a,@b);", transaction))
            { FixtureParameters(command); using (var reader = command.ExecuteReader()) do { while (reader.Read()) { } } while (reader.NextResult()); }
            using (var command = Command(sql, @"
IF (SELECT COUNT(*) FROM dbo.CLIENTES WHERE (codCliente=@a AND numeroIdentificacion=@docA AND nombreRazonSocial=@nombre) OR(codCliente=@b AND numeroIdentificacion=@docB AND nombreRazonSocial=@nombre))<>2
 THROW 51201,'Marcadores de clientes incompatibles; limpieza cancelada.',1;
IF (SELECT COUNT(*) FROM dbo.GTCLIENTESSERVICIOS WHERE((sec=@ventaA AND idCliente=@a AND proceso=@run+'-A' AND Detalle=@nombre) OR(sec=@ventaB AND idCliente=@b AND proceso=@run+'-B' AND Detalle=@nombre))
 AND estadoEliminado='SI' AND vendido=0 AND estado='EFACT_SQL_TEST' AND idServicio IS NULL AND FechaVenta IS NULL)<>2
 THROW 51202,'Marcadores de ventas incompatibles; limpieza cancelada.',1;
IF NOT EXISTS(SELECT 1 FROM dbo.FacturacionElectronicaFacturas WHERE IdFactura=@factura AND VentaId=@ventaA AND Ruc=@docA AND RazonSocial=@nombre AND Concepto=@nombre)
 THROW 51203,'Marcador de factura incompatible; limpieza cancelada.',1;
IF EXISTS(SELECT 1 FROM dbo.ClienteEfactVinculo WHERE ClienteId IN(@a,@b) AND(Proveedor<>N'Efact' OR Ambiente<>@ambiente OR LEFT(Referencia,LEN(@run))<>@run))
 THROW 51204,'Existen vínculos ajenos; limpieza cancelada.',1;
IF (SELECT COUNT(*) FROM dbo.EfactOperacion WHERE ClienteId IN(@a,@b))>10
 THROW 51205,'Existen más operaciones de las autorizadas; limpieza cancelada.',1;", transaction))
            { FixtureParameters(command); command.ExecuteNonQuery(); }
            using (var command = Command(sql, "SELECT ClienteId,Proveedor,Ambiente,Tipo,ClaveOperacion,RequestId FROM dbo.EfactOperacion WHERE ClienteId IN(@a,@b);", transaction))
            {
                FixtureParameters(command);
                using (var reader = command.ExecuteReader()) while (reader.Read())
                {
                    string test = Cases.FirstOrDefault(c => Request(c).Tipo == reader.GetString(3) && Request(c).ClaveOperacion == reader.GetString(4) && Request(c).RequestId == reader.GetString(5));
                    if (reader.GetInt32(0) != customerA || reader.GetString(1) != "Efact" || reader.GetString(2) != environment || test == null) throw new InvalidOperationException("Operación fuera del inventario ficticio; no se elimina.");
                }
            }
            var incoming = new Dictionary<int, ForeignKey>();
            using (var command = Command(sql, @"
SELECT F.object_id,SCHEMA_NAME(C.schema_id),C.name,P.name,COL_NAME(FC.parent_object_id,FC.parent_column_id),COL_NAME(FC.referenced_object_id,FC.referenced_column_id)
FROM sys.foreign_keys F JOIN sys.foreign_key_columns FC ON FC.constraint_object_id=F.object_id
JOIN sys.tables C ON C.object_id=F.parent_object_id JOIN sys.tables P ON P.object_id=F.referenced_object_id
WHERE F.referenced_object_id IN(OBJECT_ID(N'dbo.CLIENTES'),OBJECT_ID(N'dbo.GTCLIENTESSERVICIOS'),OBJECT_ID(N'dbo.FacturacionElectronicaFacturas'),OBJECT_ID(N'dbo.ClienteEfactVinculo'),OBJECT_ID(N'dbo.EfactOperacion'))
ORDER BY F.object_id,FC.constraint_column_id;", transaction))
            using (var reader = command.ExecuteReader()) while (reader.Read())
            {
                int id = reader.GetInt32(0); ForeignKey fk;
                if (!incoming.TryGetValue(id, out fk)) { fk = new ForeignKey { Child = Quote(reader.GetString(1)) + "." + Quote(reader.GetString(2)), Parent = reader.GetString(3) }; incoming.Add(id, fk); }
                fk.Join.Add("C." + Quote(reader.GetString(4)) + "=P." + Quote(reader.GetString(5)));
            }
            foreach (var fk in incoming.Values)
            {
                if ((fk.Parent == "CLIENTES" && fk.Child == "[dbo].[ClienteEfactVinculo]") || (fk.Parent == "ClienteEfactVinculo" && fk.Child == "[dbo].[EfactOperacion]")) continue;
                string where = fk.Parent == "CLIENTES" ? "P.codCliente IN(@a,@b)" : fk.Parent == "GTCLIENTESSERVICIOS" ? "P.sec IN(@ventaA,@ventaB)" : fk.Parent == "FacturacionElectronicaFacturas" ? "P.IdFactura=@factura" : "P.ClienteId IN(@a,@b) AND P.Proveedor=N'Efact' AND P.Ambiente=@ambiente";
                if (fk.Parent == "CLIENTES" && fk.Child == "[dbo].[GTCLIENTESSERVICIOS]") where += " AND C.sec NOT IN(@ventaA,@ventaB)";
                if (fk.Parent == "GTCLIENTESSERVICIOS" && fk.Child == "[dbo].[FacturacionElectronicaFacturas]") where += " AND C.IdFactura<>@factura";
                using (var command = Command(sql, "SELECT COUNT_BIG(*) FROM " + fk.Child + " C JOIN dbo." + Quote(fk.Parent) + " P ON " + string.Join(" AND ", fk.Join) + " WHERE " + where, transaction))
                { FixtureParameters(command); if (Convert.ToInt64(command.ExecuteScalar()) != 0) throw new InvalidOperationException("Los fixtures adquirieron dependencias externas; limpieza cancelada antes de borrar o ejecutar cascadas."); }
            }
            using (var command = Command(sql, @"
DELETE dbo.EfactOperacion WHERE ClienteId=@a AND Proveedor=N'Efact' AND Ambiente=@ambiente;
DELETE dbo.ClienteEfactVinculo WHERE ClienteId IN(@a,@b) AND Proveedor=N'Efact' AND Ambiente=@ambiente;
DELETE dbo.FacturacionElectronicaFacturas WHERE IdFactura=@factura AND VentaId=@ventaA AND Ruc=@docA AND Concepto=@nombre;
IF @@ROWCOUNT<>1 THROW 51206,'No se eliminó exactamente la factura ficticia.',1;
DELETE dbo.GTCLIENTESSERVICIOS WHERE(sec=@ventaA AND idCliente=@a AND proceso=@run+'-A') OR(sec=@ventaB AND idCliente=@b AND proceso=@run+'-B');
IF @@ROWCOUNT<>2 THROW 51207,'No se eliminaron exactamente las ventas ficticias.',1;
DELETE dbo.CLIENTES WHERE(codCliente=@a AND numeroIdentificacion=@docA AND nombreRazonSocial=@nombre) OR(codCliente=@b AND numeroIdentificacion=@docB AND nombreRazonSocial=@nombre);
IF @@ROWCOUNT<>2 THROW 51208,'No se eliminaron exactamente los clientes ficticios.',1;", transaction))
            { FixtureParameters(command); command.ExecuteNonQuery(); }
            transaction.Commit();
        }
        using (var sql = Open())
        using (var command = Command(sql, @"
SELECT(SELECT COUNT(*) FROM dbo.CLIENTES WHERE codCliente IN(@a,@b) OR nombreRazonSocial=@nombre OR numeroIdentificacion IN(@docA,@docB))
 +(SELECT COUNT(*) FROM dbo.GTCLIENTESSERVICIOS WHERE sec IN(@ventaA,@ventaB) OR idCliente IN(@a,@b) OR Detalle=@nombre)
 +(SELECT COUNT(*) FROM dbo.FacturacionElectronicaFacturas WHERE IdFactura=@factura OR VentaId IN(@ventaA,@ventaB) OR Concepto=@nombre)
 +(SELECT COUNT(*) FROM dbo.ClienteEfactVinculo WHERE ClienteId IN(@a,@b) OR Ambiente=@ambiente)
 +(SELECT COUNT(*) FROM dbo.EfactOperacion WHERE ClienteId IN(@a,@b) OR Ambiente=@ambiente);"))
        { FixtureParameters(command); Check(Convert.ToInt32(command.ExecuteScalar()) == 0, "Cero residuos ficticios en las cinco tablas"); }
        manifest["limpiezaConfirmada"] = true; Save();
    }
    public static int Main(string[] args)
    {
        try
        {
            if (args.Length < 3 || args.Length > 4 || !new[] { "--escrituras-autorizadas", "--read-only", "--worker-autorizado", "--limpieza-autorizada" }.Contains(args[0])) throw new InvalidOperationException("Modo explícito requerido.");
            root = Path.GetFullPath(args[1]); path = Path.GetFullPath(args[2]); Configure();
            if (args[0] == "--limpieza-autorizada")
            {
                if (args.Length != 3 || Path.GetFileName(path) != "recuperacion.json"
                    || !Path.GetDirectoryName(path).StartsWith(Path.GetFullPath(Path.GetTempPath()), StringComparison.OrdinalIgnoreCase)
                    || !Path.GetFileName(Path.GetDirectoryName(path)).StartsWith("crm_efact_ops_sql_", StringComparison.Ordinal))
                    throw new InvalidOperationException("Recuperación limitada al manifiesto temporal original del harness.");
                Load(); RequireStoppedProcesses(); Preflight(); DetermineCommit(); Cleanup();
                Console.WriteLine("Limpieza de recuperación verificada. No se crearon fixtures ni se ejecutaron casos."); return 0;
            }
            if (args[0] != "--escrituras-autorizadas") { Load(); if (args[0] == "--read-only") ReadIndependent(); else { if (args.Length != 4) throw new InvalidOperationException("Worker requerido."); Worker(args[3]); } return 0; }
            if (File.Exists(path) || !Path.GetFileName(Path.GetDirectoryName(path)).StartsWith("crm_efact_ops_sql_", StringComparison.Ordinal)) throw new InvalidOperationException("Se requiere manifiesto nuevo en carpeta temporal de prueba.");
            Preflight(); string before = Baseline();
            try { Create(); CasesRun(); } finally { Cleanup(); }
            Check(Baseline() == before, "Conteos/checksum agregados preexistentes conservados; los contadores IDENTITY/rowversion no se restablecen");
            Console.WriteLine(checks + " comprobaciones SQL reales con respuestas externas simuladas; sin HTTP."); return 0;
        }
        catch (Exception error)
        {
            var sql = error.GetBaseException() as SqlException;
            Console.Error.WriteLine(sql == null ? error.Message : "Fallo SQL " + sql.Number + ". Revisar manifiesto; no reenviar operaciones.");
            Console.Error.WriteLine("Manifiesto/ejecutor conservados: " + path); return 1;
        }
    }
}
