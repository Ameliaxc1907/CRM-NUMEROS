using System;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.IO;
using System.Reflection;
using System.Text.RegularExpressions;
using System.Web;
using System.Web.SessionState;

internal static class Cliente360Fase15Checks
{
    private static Type servicioInteracciones, notasHtml, entrada;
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

    private static void Reject<T>(Action action, string message) where T : Exception
    {
        try { action(); }
        catch (T) { Check(true, message); return; }
        throw new Exception("No rechazo: " + message);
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

    private static HttpSessionState NewSession(int usuarioId, int tipoUsuario)
    {
        var req = new HttpRequest("", "http://localhost/", "");
        var res = new HttpResponse(new StringWriter());
        var ctx = new HttpContext(req, res);
        var container = new HttpSessionStateContainer("s-" + Guid.NewGuid().ToString("N"),
            new SessionStateItemCollection(), new HttpStaticObjectsCollection(), 20, true,
            HttpCookieMode.UseCookies, SessionStateMode.InProc, false);
        SessionStateUtility.AddHttpSessionStateToContext(ctx, container);
        ctx.Session["userId"] = usuarioId;
        ctx.Session["userName"] = "Admin prueba";
        ctx.Session["tipouser"] = tipoUsuario;
        return ctx.Session;
    }

    private static object NuevaEntrada(int ventaId, int contactoId, string titulo, string resumen, string resumenHtml)
    {
        object obj = Activator.CreateInstance(entrada);
        entrada.GetProperty("VentaId").SetValue(obj, ventaId);
        entrada.GetProperty("ContactoId").SetValue(obj, contactoId);
        entrada.GetProperty("Canal").SetValue(obj, "CORREO");
        entrada.GetProperty("Motivo").SetValue(obj, "DOCUMENTOS");
        entrada.GetProperty("Titulo").SetValue(obj, titulo);
        entrada.GetProperty("Resumen").SetValue(obj, resumen);
        entrada.GetProperty("ResumenHtml").SetValue(obj, resumenHtml);
        entrada.GetProperty("Acuerdos").SetValue(obj, "Enviar confirmación");
        entrada.GetProperty("Estado").SetValue(obj, "EN_SEGUIMIENTO");
        return obj;
    }

    public static int Main(string[] args)
    {
        string root = args[0];
        string cs = ConfigurationManager.ConnectionStrings["DB_9AE444_facturacionAvConnectionString"].ConnectionString;
        var asm = Assembly.LoadFrom(Path.Combine(root, "bin", "AspxMvc.dll"));
        servicioInteracciones = asm.GetType("AspxMvc.GestionTributaria.Cliente360InteraccionesService", true);
        notasHtml = asm.GetType("AspxMvc.GestionTributaria.Cliente360NotasHtml", true);
        entrada = asm.GetType("AspxMvc.GestionTributaria.Cliente360InteraccionDatos", true);

        ExecSql(cs, @"
CREATE TABLE dbo.CLIENTES (codCliente int NOT NULL PRIMARY KEY, estado varchar(1) NOT NULL);
CREATE TABLE dbo.Usuario (usu_secuencial int NOT NULL PRIMARY KEY, tipoUsuario int NOT NULL, usu_estado varchar(1) NOT NULL, usu_nombre nvarchar(100) NULL);
CREATE TABLE dbo.USUARIOTIPO (sec int IDENTITY(1,1) NOT NULL PRIMARY KEY, idTipoUsuario int NOT NULL, descripcion nvarchar(120) NULL, estado bit NOT NULL);
CREATE TABLE dbo.GTCLIENTESSERVICIOS (sec int NOT NULL PRIMARY KEY, idCliente int NOT NULL);
CREATE TABLE dbo.GTCONTACTOS (sec int NOT NULL PRIMARY KEY, idCliente int NOT NULL, estado bit NOT NULL);
CREATE TABLE dbo.Xperticia360Atencion (
    Id int IDENTITY(1,1) NOT NULL PRIMARY KEY, ClienteId int NOT NULL, UsuarioId int NOT NULL,
    FechaAtencion datetime NOT NULL, TipoAtencion varchar(50) NOT NULL, Estado nvarchar(30) NULL,
    Comentario nvarchar(2000) NOT NULL, ArchivoNombre nvarchar(255) NULL, ArchivoRuta nvarchar(500) NULL,
    ArchivoTipo nvarchar(120) NULL, ArchivoTamanoBytes int NULL
);
INSERT dbo.USUARIOTIPO(idTipoUsuario,descripcion,estado) VALUES(1,N'ADMINISTRADOR',1);
INSERT dbo.Usuario(usu_secuencial,tipoUsuario,usu_estado,usu_nombre) VALUES(7,1,'A',N'Admin');
INSERT dbo.CLIENTES(codCliente,estado) VALUES(10,'A');
INSERT dbo.GTCLIENTESSERVICIOS(sec,idCliente) VALUES(101,10);
INSERT dbo.GTCONTACTOS(sec,idCliente,estado) VALUES(201,10,1);
");
        ExecSql(cs, File.ReadAllText(Path.Combine(root, "db", "20261116_001_cliente360_interacciones.sql")));
        ExecSql(cs, File.ReadAllText(Path.Combine(root, "db", "20261116_004_cliente360_auditoria.sql")));
        ExecSql(cs, File.ReadAllText(Path.Combine(root, "db", "20261116_025_cliente360_notas_enriquecidas.sql")));
        ExecSql(cs, File.ReadAllText(Path.Combine(root, "db", "20261116_025_cliente360_notas_enriquecidas.sql")));

        using (var cn = new SqlConnection(cs))
        {
            cn.Open();
            using (var cmd = new SqlCommand(File.ReadAllText(Path.Combine(root, "db", "20261116_026_cliente360_notas_enriquecidas_verificar.sql")).Replace("GO", ""), cn))
            using (var rd = cmd.ExecuteReader())
            {
                Check(rd.Read() && rd.GetString(0) == "PRESENTE" && rd.GetInt32(1) == 0, "Script 025 idempotente y script 026 verifica columna ResumenHtml");
            }
        }

        // 1. Sanitizador XSS + Word/Outlook + caracteres especiales + tabla
        string sucio = "<!--[if gte mso 9]><xml><w:WordDocument></w:WordDocument></xml><![endif]-->" +
            "<o:p></o:p><script>alert(1)</script><style>body{color:red}</style>" +
            "<h1 style=\"color:red\" onclick=\"alert(2)\">Resumen Ñandú &amp; €</h1>" +
            "<p>Detalle con <strong data-x=\"1\">negrita</strong>, <a href=\"javascript:alert(3)\">enlace seguro texto</a> e imagen <img src=x onerror=alert(4) />.</p>" +
            "<ul><li>Punto 1</li><li>Punto 2</li></ul>" +
            "<table><thead><tr><th colspan=\"2\">Cuadro</th></tr></thead><tbody><tr><td>A</td><td>B</td></tr></tbody></table>" +
            "<svg onload=\"alert(5)\"></svg><iframe src=\"https://evil.test\"></iframe>";

        string saneado = (string)Call(notasHtml, "SanearHtml", sucio);
        Check(!saneado.Contains("<script") && !saneado.Contains("onerror") && !saneado.Contains("onload") && !saneado.Contains("javascript:") && !saneado.Contains("<iframe") && !saneado.Contains("<svg") && !saneado.Contains("style=") && !saneado.Contains("o:p"),
            "Sanitizador elimina scripts, eventos, estilos, iframes, svg, img y etiquetas Office");
        Check(saneado.Contains("<h3>Resumen Ñandú &amp; €</h3>") && saneado.Contains("<strong>negrita</strong>") && saneado.Contains("enlace seguro texto") && saneado.Contains("<th colspan=\"2\">Cuadro</th>"),
            "Sanitizador conserva jerarquía permitida, texto de enlaces sin href, tablas y caracteres especiales");

        string plano = (string)Call(notasHtml, "ExtraerTextoPlano", saneado);
        Check(plano.Contains("Resumen Ñandú & €") && plano.Contains("negrita") && plano.Contains("A | B"),
            "ExtraerTextoPlano conserva texto buscable y legible");

        // 2. Límites estrictos sin truncamiento silencioso
        var sesion = NewSession(7, 1);
        Reject<InvalidOperationException>(() =>
            Call(servicioInteracciones, "RegistrarConDocumentos", sesion, 10,
                NuevaEntrada(101, 201, "Límite texto", "", "<p>" + new string('a', 2005) + "</p>"),
                Guid.NewGuid(), null, null),
            "Rechaza sin truncar texto plano superior a 2000 caracteres");

        Reject<InvalidOperationException>(() =>
            Call(servicioInteracciones, "RegistrarConDocumentos", sesion, 10,
                NuevaEntrada(101, 201, "Límite HTML", "", string.Concat(System.Linq.Enumerable.Repeat("<p><strong>x</strong></p>", 550))),
                Guid.NewGuid(), null, null),
            "Rechaza sin truncar HTML superior a 12000 caracteres");

        // 3. Guardado y corrección con HTML enriquecido + búsqueda en texto plano
        DataRow creada = (DataRow)Call(servicioInteracciones, "RegistrarConDocumentos", sesion, 10,
            NuevaEntrada(101, 201, "Nota enriquecida", "fallback", "<h4>Acuerdo inicial</h4><ul><li>Revisar RUC</li></ul>"),
            Guid.NewGuid(), null, null);
        int atencionId = (int)creada["AtencionId"];
        Check(Convert.ToString(creada["Comentario"]).Contains("Acuerdo inicial") && Convert.ToString(creada["Comentario"]).Contains("Revisar RUC"),
            "Comentario guarda representación en texto plano para búsqueda");
        Check(Convert.ToString(creada["ResumenHtml"]).Contains("<h4>Acuerdo inicial</h4>"),
            "ResumenHtml persiste el HTML saneado autorizado");

        DataRow corregida = (DataRow)Call(servicioInteracciones, "Corregir", sesion, 10, atencionId, (byte[])creada["Version"],
            NuevaEntrada(101, 201, "Nota corregida", "", "<h3>Actualizado</h3><p>Confirmado <script>bad()</script>OK</p>"),
            "Ajuste de formato", Guid.NewGuid());
        Check(Convert.ToString(corregida["ResumenHtml"]).Contains("<h3>Actualizado</h3>") && !Convert.ToString(corregida["ResumenHtml"]).Contains("<script"),
            "Corrección actualiza y vuelve a sanear ResumenHtml");

        // 4. Compatibilidad hacia atrás con texto plano sin HTML
        DataRow simple = (DataRow)Call(servicioInteracciones, "Registrar", sesion, 10,
            NuevaEntrada(101, 201, "Nota simple", "Texto plano sin HTML", null),
            Guid.NewGuid());
        Check(simple["ResumenHtml"] == DBNull.Value && Convert.ToString(simple["Comentario"]) == "Texto plano sin HTML",
            "Compatibilidad con interacciones en texto plano");

        // 5. Script 027 bloquea si hay datos y revierte cuando está vacío
        Reject<SqlException>(() => ExecSql(cs, File.ReadAllText(Path.Combine(root, "db", "20261116_027_cliente360_notas_enriquecidas_revertir_vacio.sql"))),
            "Script 027 bloquea reversión mientras existan notas con ResumenHtml");

        ExecSql(cs, "UPDATE dbo.Xperticia360Interaccion SET ResumenHtml = NULL;");
        ExecSql(cs, File.ReadAllText(Path.Combine(root, "db", "20261116_027_cliente360_notas_enriquecidas_revertir_vacio.sql")));
        using (var cn = new SqlConnection(cs))
        {
            cn.Open();
            using (var cmd = new SqlCommand("SELECT CASE WHEN COL_LENGTH(N'dbo.Xperticia360Interaccion', N'ResumenHtml') IS NULL THEN 1 ELSE 0 END", cn))
                Check(Convert.ToInt32(cmd.ExecuteScalar()) == 1, "Script 027 revierte columna ResumenHtml cuando está vacía");
        }

        Console.WriteLine("TOTAL_CHECKS=" + checks);
        return 0;
    }
}
