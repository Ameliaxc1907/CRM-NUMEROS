using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Xml;
using AspxMvc.Clases;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Formatting = Newtonsoft.Json.Formatting;

internal static class EfactPersistenciaSqlChecks
{
    private const string Database = "db_aab800_numerosacesores";
    private static string connection, manifestPath, run;
    private static int first, second, checks;
    private static string docA, docB, name;
    private static JObject manifest;
    private static readonly List<Task> running = new List<Task>();

    private static void Check(bool condition, string label)
    {
        if (!condition) throw new InvalidOperationException("Comprobación fallida: " + label);
        checks++; Console.WriteLine("OK: " + label);
    }
    private static SqlConnection Open()
    {
        var sql = new SqlConnection(connection); sql.Open(); return sql;
    }
    private static SqlCommand Command(SqlConnection sql, string text, SqlTransaction transaction = null)
    {
        return new SqlCommand(text, sql, transaction) { CommandTimeout = 10 };
    }
    private static void Configure(string root)
    {
        var config = new XmlDocument(); config.Load(Path.Combine(root, "Web.config"));
        var node = config.SelectSingleNode("/configuration/connectionStrings/add[@name='DB_9AE444_facturacionAvConnectionString']");
        if (node == null) throw new InvalidOperationException("No existe la conexión SQL esperada.");
        var builder = new SqlConnectionStringBuilder(node.Attributes["connectionString"].Value);
        if (!string.Equals(builder.DataSource, "localhost", StringComparison.OrdinalIgnoreCase)
            || !string.Equals(builder.InitialCatalog, Database, StringComparison.Ordinal)
            || !string.IsNullOrEmpty(builder.AttachDBFilename))
            throw new InvalidOperationException("Se permite únicamente localhost y la base local verificada.");
        builder.ConnectTimeout = 5; builder.ApplicationName = "EfactPersistenciaSqlChecks";
        connection = builder.ConnectionString;
    }
    private static EfactVinculoRepositorio Repository() { return new EfactVinculoRepositorio(connection); }
    private static JObject Request(string document)
    {
        return new JObject { { "tipoDocumento", "PASAPORTE" }, { "identificacion", document } };
    }
    private static EfactRegistroResultado Result(string document, string status = null, bool identity = true)
    {
        var response = new JObject { { "success", status == null }, { "idUsuario", 900000000000001L }, { "idVendedor", 900000000000002L } };
        if (status != null) response["status"] = status;
        if (identity) { response["identificacion"] = document; response["tipoDocumento"] = "PASAPORTE"; }
        return EfactRegistroValidacion.Interpretar(201, response.ToString(Formatting.None), Request(document));
    }
    private static string EnvironmentFor(string test) { return "SQLTEST-" + run + "-" + test; }
    private static string Reference(string test) { return run + "-" + test; }
    private static EfactRegistroResultado Register(string test, Func<JObject, Task<EfactRegistroResultado>> send, string document = null, bool enabled = true)
    {
        return new EfactRegistroCoordinador(Repository(), send, EnvironmentFor(test), enabled)
            .RegistrarAsync(first, Request(document ?? docA), Reference(test)).GetAwaiter().GetResult();
    }
    private static void Preflight()
    {
        Check(Repository().Disponible, "Esquema compatible con el repositorio real");
        using (var sql = Open())
        using (var command = Command(sql, @"
SELECT CASE WHEN DB_NAME()=@db AND SERVERPROPERTY('IsLocalDB')=0
 AND CONVERT(nvarchar(128),SERVERPROPERTY('MachineName'))=@machine
 AND NOT EXISTS(SELECT 1 FROM sys.triggers WHERE parent_id IN (OBJECT_ID(N'dbo.CLIENTES'),OBJECT_ID(N'dbo.ClienteEfactVinculo')) AND is_disabled=0)
 AND (SELECT COUNT(*) FROM sys.columns WHERE object_id=OBJECT_ID(N'dbo.CLIENTES') AND is_nullable=0)=1
 AND EXISTS(SELECT 1 FROM sys.columns WHERE object_id=OBJECT_ID(N'dbo.CLIENTES') AND name='codCliente' AND is_identity=1)
 AND (SELECT COUNT(*) FROM sys.check_constraints WHERE parent_object_id=OBJECT_ID(N'dbo.ClienteEfactVinculo') AND is_disabled=0 AND is_not_trusted=0
  AND name IN ('CK_ClienteEfactVinculo_Estado','CK_ClienteEfactVinculo_Identificadores','CK_ClienteEfactVinculo_Confirmacion','CK_ClienteEfactVinculo_Http'))=4
 AND NOT EXISTS(SELECT 1 FROM sys.foreign_keys F WHERE F.referenced_object_id=OBJECT_ID(N'dbo.ClienteEfactVinculo')
  AND NOT(F.name=N'FK_EfactOperacion_Vinculo' AND F.parent_object_id=ISNULL(OBJECT_ID(N'dbo.EfactOperacion'),-1)
   AND F.is_disabled=0 AND F.is_not_trusted=0 AND F.delete_referential_action=0 AND F.update_referential_action=0
   AND(SELECT COUNT(*) FROM sys.foreign_key_columns FC WHERE FC.constraint_object_id=F.object_id)=3
   AND NOT EXISTS(SELECT 1 FROM sys.foreign_key_columns FC WHERE FC.constraint_object_id=F.object_id
    AND(COL_NAME(FC.parent_object_id,FC.parent_column_id)<>COL_NAME(FC.referenced_object_id,FC.referenced_column_id)
     OR COL_NAME(FC.parent_object_id,FC.parent_column_id) NOT IN(N'ClienteId',N'Proveedor',N'Ambiente')))))
 AND NOT EXISTS(SELECT 1 FROM sys.foreign_keys WHERE referenced_object_id=OBJECT_ID(N'dbo.CLIENTES') AND (delete_referential_action<>0 OR is_disabled=1 OR is_not_trusted=1))
 THEN 1 ELSE 0 END;"))
        {
            command.Parameters.Add("@db", SqlDbType.NVarChar, 128).Value = Database;
            command.Parameters.Add("@machine", SqlDbType.NVarChar, 128).Value = Environment.MachineName;
            Check(Convert.ToInt32(command.ExecuteScalar()) == 1, "Metadatos y restricciones de seguridad verificados antes de escribir");
        }
    }
    private static string Baseline()
    {
        using (var sql = Open())
        using (var command = Command(sql, @"
SELECT CONCAT(COUNT_BIG(*),':',COALESCE(CHECKSUM_AGG(BINARY_CHECKSUM(*)),0)) FROM dbo.CLIENTES;
SELECT CONCAT(COUNT_BIG(*),':',COALESCE(CHECKSUM_AGG(BINARY_CHECKSUM(*)),0)) FROM dbo.ClienteEfactVinculo;"))
        using (var reader = command.ExecuteReader())
        {
            reader.Read(); string customers = reader.GetString(0); reader.NextResult(); reader.Read();
            return customers + "|" + reader.GetString(0);
        }
    }
    private static void WriteManifest() { File.WriteAllText(manifestPath, manifest.ToString(Formatting.Indented)); }
    private static void CreateFixtures()
    {
        run = Guid.NewGuid().ToString("N"); docA = "EFSQA" + run.Substring(0, 7) + "A"; docB = "EFSQA" + run.Substring(0, 7) + "B";
        name = "PRUEBA SQL EFACT " + run;
        manifest = new JObject { { "servidor", "localhost" }, { "base", Database }, { "run", run },
            { "nombre", name }, { "documentoA", docA }, { "documentoB", docB }, { "clienteA", 0 }, { "clienteB", 0 },
            { "maximoVinculos", 10 }, { "limpiezaConfirmada", false } };
        WriteManifest();
        using (var sql = Open())
        using (var transaction = sql.BeginTransaction())
        using (var command = Command(sql, @"
IF EXISTS(SELECT 1 FROM dbo.CLIENTES WHERE numeroIdentificacion IN (@a,@b) OR nombreRazonSocial=@nombre)
 THROW 51020,'Los marcadores de prueba ya existen; no se insertaron clientes.',1;
INSERT dbo.CLIENTES(nombreRazonSocial,numeroIdentificacion) OUTPUT INSERTED.codCliente,INSERTED.numeroIdentificacion VALUES(@nombre,@a),(@nombre,@b);", transaction))
        {
            command.Parameters.Add("@a", SqlDbType.VarChar, 13).Value = docA;
            command.Parameters.Add("@b", SqlDbType.VarChar, 13).Value = docB;
            command.Parameters.Add("@nombre", SqlDbType.VarChar, 100).Value = name;
            using (var reader = command.ExecuteReader())
            {
                while (reader.Read())
                {
                    string document = reader.GetString(1);
                    if (document == docA && first == 0) first = reader.GetInt32(0);
                    else if (document == docB && second == 0) second = reader.GetInt32(0);
                    else throw new InvalidOperationException("La inserción no devolvió exactamente los clientes ficticios esperados.");
                }
            }
            Check(first > 0 && second > 0 && first != second, "IDs de clientes ficticios mapeados por documento, sin depender del orden SQL");
            manifest["clienteA"] = first; manifest["clienteB"] = second;
            WriteManifest(); transaction.Commit();
        }
        Console.WriteLine("Manifest de recuperación: " + manifestPath);
    }
    private static void AssertSaved(string test, EfactRegistroEstado expected, bool ids)
    {
        var value = Repository().Consultar(first, "Efact", EnvironmentFor(test));
        Check(value != null && value.Estado == EfactVinculoRepositorio.EstadoPersistido(expected), "Estado SQL: " + test);
        if (ids) Check(value.IdUsuario == 900000000000001L && value.IdVendedor == 900000000000002L, "Ambos identificadores recuperados desde SQL: " + test);
    }
    private sealed class BarrierRepository : IEfactVinculoRepositorio
    {
        private readonly IEfactVinculoRepositorio inner;
        private readonly Barrier barrier;
        private bool firstRead = true;
        internal BarrierRepository(Barrier barrier) { this.barrier = barrier; inner = Repository(); if (!inner.Disponible) throw new InvalidOperationException("Repositorio no disponible."); }
        public bool Disponible { get { return inner.Disponible; } }
        public EfactVinculo Consultar(int id, string provider, string environment)
        {
            var value = inner.Consultar(id, provider, environment);
            if (firstRead) { firstRead = false; if (!barrier.SignalAndWait(TimeSpan.FromSeconds(10))) throw new TimeoutException("No llegaron ambas lecturas de concurrencia."); }
            return value;
        }
        public bool IntentarIniciar(int id, string p, string e, string type, string doc, string reference) { return inner.IntentarIniciar(id, p, e, type, doc, reference); }
        public void Completar(int id, string p, string e, string reference, EfactRegistroResultado result) { inner.Completar(id, p, e, reference, result); }
    }
    private static void Concurrent()
    {
        var gate = new TaskCompletionSource<EfactRegistroResultado>(); int calls = 0;
        var barrier = new Barrier(2);
        Func<JObject, Task<EfactRegistroResultado>> fake = body => { Interlocked.Increment(ref calls); return gate.Task; };
        var a = new EfactRegistroCoordinador(new BarrierRepository(barrier), fake, EnvironmentFor("concurrente"), true);
        var b = new EfactRegistroCoordinador(new BarrierRepository(barrier), fake, EnvironmentFor("concurrente"), true);
        var left = Task.Run(() => a.RegistrarAsync(first, Request(docA), Reference("concurrente-a")));
        var right = Task.Run(() => b.RegistrarAsync(first, Request(docA), Reference("concurrente-b")));
        running.Add(left); running.Add(right);
        bool sent = SpinWait.SpinUntil(() => Volatile.Read(ref calls) == 1, TimeSpan.FromSeconds(12));
        gate.TrySetResult(Result(docA));
        Check(Task.WaitAll(new Task[] { left, right }, TimeSpan.FromSeconds(45)) && sent, "Solicitudes concurrentes terminan dentro del plazo");
        Check(calls == 1, "Concurrencia SQL permite una sola invocación externa simulada");
        AssertSaved("concurrente", EfactRegistroEstado.RegistroConfirmado, true); barrier.Dispose();
    }
    private static void Cases(string root)
    {
        int calls = 0;
        Func<JObject, Task<EfactRegistroResultado>> fake = body => { calls++; return Task.FromResult(Result(docA)); };
        Check(Register("nuevo", fake).Confirmado, "Registro nuevo confirmado con respuesta simulada");
        AssertSaved("nuevo", EfactRegistroEstado.RegistroConfirmado, true);
        Check(Register("nuevo", fake).Confirmado && calls == 1, "Otra instancia no duplica el registro");
        Check(Register("nuevo", fake, enabled: false).Confirmado && calls == 1, "Envío desactivado recupera vínculo confirmado sin enviar");
        var start = new ProcessStartInfo(Process.GetCurrentProcess().MainModule.FileName,
            "--read-only \"" + root + "\" \"" + manifestPath + "\"") { UseShellExecute = false, CreateNoWindow = true };
        using (var child = Process.Start(start))
        {
            if (!child.WaitForExit(20000)) { child.Kill(); throw new TimeoutException("No terminó la lectura independiente."); }
            Check(child.ExitCode == 0, "Proceso nuevo recupera IDs sin Session ni memoria compartida");
        }
        Concurrent();
        Check(Register("existente", body => Task.FromResult(Result(docA, "already_registered"))).Estado == EfactRegistroEstado.UsuarioExistenteVerificado, "Cuenta existente con identidad exacta no se trata como alta nueva");
        AssertSaved("existente", EfactRegistroEstado.UsuarioExistenteVerificado, true);
        foreach (string test in new[] { "pendiente", "incompleto", "http", "timeout" })
        {
            int attempts = 0;
            Func<JObject, Task<EfactRegistroResultado>> response = body => {
                attempts++;
                if (test == "timeout") throw new TaskCanceledException("Timeout ficticio, sin red.");
                if (test == "pendiente") return Task.FromResult(Result(docA, "already_registered", false));
                return Task.FromResult(EfactRegistroValidacion.Interpretar(test == "http" ? 400 : 201, test == "http" ? "{\"success\":false}" : "{}", Request(docA)));
            };
            var result = Register(test, response);
            Check(!result.Confirmado, "Resultado no confirmado: " + test); AssertSaved(test, result.Estado, test == "pendiente");
            Check(!Register(test, response).Confirmado && attempts == 1, "Se conserva la reserva y no se reenvía: " + test);
        }
        Check(!Register("nuevo", fake, docB).Confirmado && calls == 1, "Identidad diferente no reemplaza un vínculo existente");
        Check(!Register("cliente-equivocado", fake, docB).Confirmado && calls == 1
            && Repository().Consultar(first, "Efact", EnvironmentFor("cliente-equivocado")) == null, "Documento de otro cliente rechazado antes de reservar/enviar");
        int disabledCalls = 0;
        Check(!Register("desactivado", body => { disabledCalls++; return Task.FromResult(Result(docA)); }, enabled: false).Confirmado
            && disabledCalls == 0 && Repository().Consultar(first, "Efact", EnvironmentFor("desactivado")) == null, "Integración desactivada no escribe reserva ni envía");
        var repository = Repository(); string pending = EnvironmentFor("reserva-persistente");
        Check(repository.IntentarIniciar(first, "Efact", pending, "PASAPORTE", docA, Reference("propietario")), "Reserva SQL real creada");
        foreach (int customer in new[] { first, second })
        {
            bool rejected = false;
            try { repository.Completar(customer, "Efact", pending, Reference("incorrecta"), Result(docA)); }
            catch (InvalidOperationException) { rejected = true; }
            Check(rejected, "Referencia/cliente ajenos no pueden completar la reserva");
        }
        Check(repository.Consultar(first, "Efact", pending).Estado == "ENVIANDO"
            && repository.Consultar(second, "Efact", pending) == null, "Fallo de confirmación conserva reserva y aislamiento por cliente");
        Check(!Register("reserva-persistente", fake).Confirmado && calls == 1, "Reserva interrumpida impide un nuevo envío");
    }
    private static void ReadIndependent()
    {
        manifest = JObject.Parse(File.ReadAllText(manifestPath)); run = (string)manifest["run"]; first = (int)manifest["clienteA"]; docA = (string)manifest["documentoA"];
        Check(Guid.ParseExact(run, "N") != Guid.Empty, "Manifest independiente válido");
        int sends = 0;
        var value = Register("nuevo", body => { sends++; throw new InvalidOperationException("El proceso lector nunca debe enviar."); }, enabled: false);
        Check(value.Confirmado && value.IdUsuario == 900000000000001L && value.IdVendedor == 900000000000002L && sends == 0, "Lectura independiente de IDs persistidos");
    }
    private static void Cleanup()
    {
        if (first <= 0 || second <= 0) return;
        if (running.Any(task => !task.IsCompleted)) throw new InvalidOperationException("Hay pruebas aún activas; se conserva manifest y no se inicia limpieza concurrente.");
        using (var sql = Open())
        using (var transaction = sql.BeginTransaction(IsolationLevel.Serializable))
        {
            var incoming = new List<Tuple<string, string, string>>();
            using (var metadata = Command(sql, @"SELECT SCHEMA_NAME(T.schema_id),T.name,C.name FROM sys.foreign_keys F JOIN sys.foreign_key_columns FC ON FC.constraint_object_id=F.object_id JOIN sys.tables T ON T.object_id=F.parent_object_id JOIN sys.columns C ON C.object_id=T.object_id AND C.column_id=FC.parent_column_id WHERE F.referenced_object_id=OBJECT_ID(N'dbo.CLIENTES') AND F.parent_object_id<>OBJECT_ID(N'dbo.ClienteEfactVinculo');", transaction))
            using (var reader = metadata.ExecuteReader()) { while (reader.Read()) incoming.Add(Tuple.Create(reader.GetString(0), reader.GetString(1), reader.GetString(2))); }
            foreach (var fk in incoming)
            using (var check = Command(sql, "SELECT COUNT_BIG(*) FROM " + Quote(fk.Item1) + "." + Quote(fk.Item2) + " WHERE " + Quote(fk.Item3) + " IN (@a,@b);", transaction))
            {
                AddIds(check); if (Convert.ToInt64(check.ExecuteScalar()) != 0) throw new InvalidOperationException("El cliente ficticio adquirió dependencias; se conserva sin borrarlas.");
            }
            using (var command = Command(sql, @"
IF (SELECT COUNT(*) FROM dbo.CLIENTES WITH(UPDLOCK,HOLDLOCK) WHERE (codCliente=@a AND numeroIdentificacion=@docA AND nombreRazonSocial=@nombre) OR (codCliente=@b AND numeroIdentificacion=@docB AND nombreRazonSocial=@nombre))<>2
 THROW 51021,'No coinciden exactamente los clientes ficticios; limpieza cancelada.',1;
IF EXISTS(SELECT 1 FROM dbo.ClienteEfactVinculo WITH(UPDLOCK,HOLDLOCK) WHERE ClienteId IN (@a,@b) AND (Proveedor<>N'Efact' OR LEFT(Ambiente,LEN(@prefix))<>@prefix OR LEFT(Referencia,LEN(@run))<>@run))
 THROW 51022,'El cliente ficticio tiene vínculos fuera de esta ejecución; limpieza cancelada.',1;
IF (SELECT COUNT(*) FROM dbo.ClienteEfactVinculo WHERE ClienteId IN (@a,@b))>10
 THROW 51023,'Se excedió el máximo previsto; revisar antes de borrar.',1;
IF OBJECT_ID(N'dbo.EfactOperacion',N'U') IS NOT NULL
BEGIN
 DECLARE @operacionesPresentes bit=0;
 EXEC sys.sp_executesql N'SELECT @presentes=CASE WHEN EXISTS(SELECT 1 FROM dbo.EfactOperacion WITH(UPDLOCK,HOLDLOCK)
  WHERE ClienteId IN(@clienteA,@clienteB)) THEN 1 ELSE 0 END;',
  N'@clienteA int,@clienteB int,@presentes bit OUTPUT',@clienteA=@a,@clienteB=@b,@presentes=@operacionesPresentes OUTPUT;
 IF @operacionesPresentes<>0
  THROW 51025,'Existen operaciones dependientes de los clientes ficticios; se conserva manifest y no se elimina ningún dato.',1;
END;
DELETE dbo.ClienteEfactVinculo WHERE ClienteId IN (@a,@b) AND Proveedor=N'Efact' AND LEFT(Ambiente,LEN(@prefix))=@prefix AND LEFT(Referencia,LEN(@run))=@run;
DELETE dbo.CLIENTES WHERE (codCliente=@a AND numeroIdentificacion=@docA AND nombreRazonSocial=@nombre) OR (codCliente=@b AND numeroIdentificacion=@docB AND nombreRazonSocial=@nombre);
IF @@ROWCOUNT<>2 THROW 51024,'No se eliminaron exactamente los dos clientes ficticios.',1;", transaction))
            {
                AddIds(command); command.Parameters.AddWithValue("@docA", docA); command.Parameters.AddWithValue("@docB", docB);
                command.Parameters.AddWithValue("@nombre", name); command.Parameters.AddWithValue("@prefix", "SQLTEST-" + run + "-"); command.Parameters.AddWithValue("@run", run);
                command.ExecuteNonQuery();
            }
            transaction.Commit();
        }
        using (var sql = Open())
        using (var command = Command(sql, @"SELECT (SELECT COUNT(*) FROM dbo.CLIENTES WHERE codCliente IN(@a,@b) OR numeroIdentificacion IN(@docA,@docB) OR nombreRazonSocial=@nombre)+(SELECT COUNT(*) FROM dbo.ClienteEfactVinculo WHERE ClienteId IN(@a,@b) OR LEFT(Ambiente,LEN(@prefix))=@prefix);"))
        {
            AddIds(command); command.Parameters.AddWithValue("@docA", docA); command.Parameters.AddWithValue("@docB", docB); command.Parameters.AddWithValue("@nombre", name); command.Parameters.AddWithValue("@prefix", "SQLTEST-" + run + "-");
            Check(Convert.ToInt32(command.ExecuteScalar()) == 0, "Limpieza verificada: cero clientes/vínculos de prueba residuales");
        }
        manifest["limpiezaConfirmada"] = true; WriteManifest();
    }
    private static string Quote(string identifier) { return "[" + identifier.Replace("]", "]]") + "]"; }
    private static void AddIds(SqlCommand command) { command.Parameters.Add("@a", SqlDbType.Int).Value = first; command.Parameters.Add("@b", SqlDbType.Int).Value = second; }
    public static int Main(string[] args)
    {
        try
        {
            if (args.Length != 3 || (args[0] != "--escrituras-autorizadas" && args[0] != "--read-only")) throw new InvalidOperationException("Modo explícito requerido.");
            manifestPath = Path.GetFullPath(args[2]); Configure(Path.GetFullPath(args[1]));
            if (args[0] == "--read-only") { ReadIndependent(); return 0; }
            if (!Path.GetFileName(Path.GetDirectoryName(manifestPath)).StartsWith("crm_efact_sql_checks_", StringComparison.Ordinal)
                || File.Exists(manifestPath)) throw new InvalidOperationException("Manifest nuevo en carpeta temporal de prueba requerido.");
            Preflight(); string baseline = Baseline();
            try { CreateFixtures(); Cases(Path.GetFullPath(args[1])); }
            finally { Cleanup(); }
            Check(Baseline() == baseline, "Conteos y checksum agregados preexistentes conservados (no equivalen a una auditoría criptográfica)");
            Console.WriteLine(checks + " comprobaciones SQL reales con respuestas externas simuladas; sin HTTP."); return 0;
        }
        catch (Exception error)
        {
            var sql = error.GetBaseException() as SqlException;
            Console.Error.WriteLine("Prueba no aprobada. " + (sql == null ? error.Message : "Código SQL " + sql.Number + ". Revisar ejecución y manifest sin reenviar registros."));
            if (!string.IsNullOrEmpty(manifestPath)) Console.Error.WriteLine("Manifest/recuperación: " + manifestPath);
            return 1;
        }
    }
}
