using System;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.IO;
using System.Reflection;
using System.Text.RegularExpressions;

internal static class Cliente360Fase16Checks
{
    private static Type servicioComunicaciones;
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
                using (var cmd = new SqlCommand(b, cn)) cmd.ExecuteNonQuery();
            }
        }
    }

    public static int Main(string[] args)
    {
        string root = args[0];
        string cs = ConfigurationManager.ConnectionStrings["DB_9AE444_facturacionAvConnectionString"].ConnectionString;
        var asm = Assembly.LoadFrom(Path.Combine(root, "bin", "AspxMvc.dll"));
        servicioComunicaciones = asm.GetType("AspxMvc.GestionTributaria.Cliente360ComunicacionesService", true);

        ExecSql(cs, @"
CREATE TABLE dbo.Usuario (usu_secuencial int NOT NULL PRIMARY KEY, usu_nombre nvarchar(100) NULL);
CREATE TABLE dbo.ComercialOportunidad (Id int NOT NULL PRIMARY KEY, ClienteId int NOT NULL);
CREATE TABLE dbo.GTCrmInteracciones (
    Id int IDENTITY(1,1) NOT NULL PRIMARY KEY, IdOportunidad int NOT NULL, IdUsuario int NULL,
    TipoInteraccion varchar(50) NULL, Destinatario nvarchar(200) NULL, Asunto nvarchar(300) NULL,
    Mensaje nvarchar(max) NULL, EstadoEnvio varchar(50) NULL, ArchivosAdjuntos nvarchar(500) NULL,
    FechaRegistro datetime NOT NULL DEFAULT(GETDATE())
);
CREATE TABLE dbo.ServicioClienteSeguimiento (Id int NOT NULL PRIMARY KEY, ClienteId int NOT NULL);
CREATE TABLE dbo.ServicioClienteInteracciones (
    Id int IDENTITY(1,1) NOT NULL PRIMARY KEY, IdSeguimiento int NOT NULL, IdUsuario int NULL,
    TipoInteraccion varchar(50) NULL, Destinatario nvarchar(200) NULL, Asunto nvarchar(300) NULL,
    Mensaje nvarchar(max) NULL, EstadoEnvio varchar(50) NULL, ArchivosAdjuntos nvarchar(500) NULL,
    FechaRegistro datetime NOT NULL DEFAULT(GETDATE())
);
INSERT dbo.Usuario(usu_secuencial,usu_nombre) VALUES(7,N'Asesor Uno');
INSERT dbo.ComercialOportunidad(Id,ClienteId) VALUES(101,10),(102,20);
INSERT dbo.ServicioClienteSeguimiento(Id,ClienteId) VALUES(201,10),(202,20);
INSERT dbo.GTCrmInteracciones(IdOportunidad,IdUsuario,TipoInteraccion,Destinatario,Asunto,Mensaje,EstadoEnvio,ArchivosAdjuntos)
VALUES
(101,7,'EMAIL',N'cliente10@test.local',N'Propuesta <script>alert(1)</script>',N'<p>Hola <b>cliente</b></p><img src=""https://evil.test/pixel.png"" onerror=""alert(2)"" /><script>x()</script>',N'ENVIADO',N'adj1.pdf'),
(102,7,'EMAIL',N'cliente20@test.local',N'Otro cliente',N'No debe verse en cliente 10',N'ENVIADO',NULL);
INSERT dbo.ServicioClienteInteracciones(IdSeguimiento,IdUsuario,TipoInteraccion,Destinatario,Asunto,Mensaje,EstadoEnvio,ArchivosAdjuntos)
VALUES
(201,7,'WHATSAPP',N'0999999999',N'Seguimiento',N'Confirmamos recepción de documentos.',N'ENVIADO',NULL),
(202,7,'WHATSAPP',N'0988888888',N'Cliente 20',N'Aislado',N'ENVIADO',NULL);
");

        using (var cn = new SqlConnection(cs))
        {
            cn.Open();
            Check((bool)Call(servicioComunicaciones, "ModuloCrmDisponible", cn, null), "Detecta módulo CRM disponible");
            Check((bool)Call(servicioComunicaciones, "ModuloServicioDisponible", cn, null), "Detecta módulo Servicio al Cliente disponible");
        }

        DataTable dt = (DataTable)Call(servicioComunicaciones, "Listar", 10);
        Check(dt.Rows.Count == 2, "Listar devuelve solo las 2 comunicaciones del cliente 10 (aisladas del cliente 20)");

        bool vioCrm = false, vioServ = false;
        foreach (DataRow row in dt.Rows)
        {
            string mod = Convert.ToString(row["ModuloOrigen"]);
            if (mod == "CRM")
            {
                vioCrm = true;
                string msg = Convert.ToString(row["MensajeSeguro"]);
                string asunto = Convert.ToString(row["Asunto"]);
                string url = Convert.ToString(row["DocumentoVisorUrl"]);
                Check(!msg.Contains("<script") && !msg.Contains("<img") && !msg.Contains("onerror") && !asunto.Contains("<script"),
                    "SanearContenidoCorreo elimina scripts e imágenes remotas de correos CRM");
                Check(msg.Contains("Hola cliente") && Convert.ToString(row["ContextoModulo"]) == "Oportunidad #101",
                    "Conserva texto legible y trazabilidad Oportunidad #101 sin inferir venta");
                Check(url.Contains("origen=CRM") && url.Contains("id=" + row["OrigenId"]),
                    "Construye enlace protegido de adjuntos CRM");
            }
            else if (mod == "SERVICIO_CLIENTE")
            {
                vioServ = true;
                Check(Convert.ToString(row["ContextoModulo"]) == "Seguimiento #201",
                    "Conserva trazabilidad Seguimiento #201 de Servicio al Cliente");
            }
        }
        Check(vioCrm && vioServ, "Incluye comunicaciones de CRM y Servicio al Cliente con origen diferenciado");

        // Deduplicación de reflejos automáticos vs cambios administrativos reales
        Check((bool)Call(servicioComunicaciones, "EsReflejoDuplicado", "Interacción registrada: EMAIL (ENVIADO)", "Oportunidad #101.", true, true),
            "Identifica reflejo automático CRM como duplicado cuando módulo CRM está activo");
        Check((bool)Call(servicioComunicaciones, "EsReflejoDuplicado", "Interacción registrada: WHATSAPP (ENVIADO)", "Seguimiento #201.", true, true),
            "Identifica reflejo automático Servicio al Cliente como duplicado");
        Check(!(bool)Call(servicioComunicaciones, "EsReflejoDuplicado", "Actividad automática", "Venta iniciada desde oportunidad #101.", true, true),
            "Conserva cambios administrativos automáticos distintos de comunicaciones");

        Console.WriteLine("TOTAL_CHECKS=" + checks);
        return 0;
    }
}
