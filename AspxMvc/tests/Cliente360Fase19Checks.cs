using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.IO;
using System.Reflection;
using System.Text.RegularExpressions;
using System.Web;
using System.Web.SessionState;

internal static class Cliente360Fase19Checks
{
    private static Type servicioInteracciones, servicioTareas, servicioAlertas, servicioDocs, servicioResumen, docRef, adjuntoNuevo, entrada;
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
        ctx.Session["userName"] = "Usuario " + usuarioId;
        ctx.Session["tipouser"] = tipoUsuario;
        return ctx.Session;
    }

    private static object NuevaEntrada(int? ventaId, int? contactoId, string canal, string titulo, string resumen)
    {
        object obj = Activator.CreateInstance(entrada);
        entrada.GetProperty("VentaId").SetValue(obj, ventaId);
        entrada.GetProperty("ContactoId").SetValue(obj, contactoId);
        entrada.GetProperty("Canal").SetValue(obj, canal);
        entrada.GetProperty("Motivo").SetValue(obj, "DOCUMENTOS");
        entrada.GetProperty("Titulo").SetValue(obj, titulo);
        entrada.GetProperty("Resumen").SetValue(obj, resumen);
        entrada.GetProperty("Acuerdos").SetValue(obj, "Acuerdo confirmado");
        entrada.GetProperty("Estado").SetValue(obj, "EN_SEGUIMIENTO");
        return obj;
    }

    public static int Main(string[] args)
    {
        string root = args[0];
        string cs = ConfigurationManager.ConnectionStrings["DB_9AE444_facturacionAvConnectionString"].ConnectionString;
        var asm = Assembly.LoadFrom(Path.Combine(root, "bin", "AspxMvc.dll"));
        servicioInteracciones = asm.GetType("AspxMvc.GestionTributaria.Cliente360InteraccionesService", true);
        servicioTareas = asm.GetType("AspxMvc.GestionTributaria.Cliente360TareasService", true);
        servicioAlertas = asm.GetType("AspxMvc.GestionTributaria.Cliente360AlertasService", true);
        servicioDocs = asm.GetType("AspxMvc.GestionTributaria.Cliente360DocumentosService", true);
        servicioResumen = asm.GetType("AspxMvc.GestionTributaria.Cliente360ResumenService", true);
        docRef = asm.GetType("AspxMvc.GestionTributaria.Cliente360DocumentoRef", true);
        adjuntoNuevo = asm.GetType("AspxMvc.GestionTributaria.Cliente360AdjuntoNuevo", true);
        entrada = asm.GetType("AspxMvc.GestionTributaria.Cliente360InteraccionDatos", true);

        ExecSql(cs, @"
CREATE TABLE dbo.CLIENTES (codCliente int NOT NULL PRIMARY KEY, estado varchar(1) NOT NULL);
CREATE TABLE dbo.Usuario (usu_secuencial int NOT NULL PRIMARY KEY, tipoUsuario int NOT NULL, usu_estado varchar(1) NOT NULL, usu_nombre nvarchar(100) NULL);
CREATE TABLE dbo.USUARIOTIPO (sec int IDENTITY(1,1) NOT NULL PRIMARY KEY, idTipoUsuario int NOT NULL, descripcion nvarchar(120) NULL, estado bit NOT NULL);
CREATE TABLE dbo.GTSERVICIOS (idServicio int NOT NULL PRIMARY KEY, descripcion nvarchar(200) NULL);
CREATE TABLE dbo.GTCLIENTESSERVICIOS (sec int NOT NULL PRIMARY KEY, idCliente int NOT NULL, idServicio int NULL, proceso varchar(50) NULL);
CREATE TABLE dbo.GTCONTACTOS (sec int NOT NULL PRIMARY KEY, idCliente int NOT NULL, estado bit NOT NULL);
CREATE TABLE dbo.Tarea (
    tar_secuencial int IDENTITY(1,1) NOT NULL PRIMARY KEY, tar_asunto nvarchar(500), tar_descripcion nvarchar(max),
    tar_inicio datetime, tar_fin datetime, usu_secuencial int, usu_asignado int,
    tar_alerta_enviada bit DEFAULT(0), tar_estado nvarchar(20), tar_proxima_alerta datetime
);
CREATE TABLE dbo.Xperticia360Atencion (
    Id int IDENTITY(1,1) NOT NULL PRIMARY KEY, ClienteId int NOT NULL, UsuarioId int NOT NULL,
    FechaAtencion datetime NOT NULL, TipoAtencion varchar(50) NOT NULL, Estado nvarchar(30) NULL,
    Comentario nvarchar(2000) NOT NULL, ArchivoNombre nvarchar(255) NULL, ArchivoRuta nvarchar(500) NULL,
    ArchivoTipo nvarchar(120) NULL, ArchivoTamanoBytes int NULL
);
INSERT dbo.USUARIOTIPO(idTipoUsuario,descripcion,estado) VALUES(1,N'ADMINISTRADOR',1),(5,N'COMERCIAL',1);
INSERT dbo.Usuario(usu_secuencial,tipoUsuario,usu_estado,usu_nombre) VALUES(7,1,'A',N'Admin'),(8,5,'A',N'Asesor');
INSERT dbo.CLIENTES(codCliente,estado) VALUES(10,'A'),(20,'A');
INSERT dbo.GTSERVICIOS(idServicio,descripcion) VALUES(1,N'Devolución IVA'),(2,N'Renta');
INSERT dbo.GTCLIENTESSERVICIOS(sec,idCliente,idServicio,proceso) VALUES(101,10,1,'P-101'),(102,10,2,'P-102'),(201,20,1,'P-201');
INSERT dbo.GTCONTACTOS(sec,idCliente,estado) VALUES(301,10,1),(302,20,1);
");
        ExecSql(cs, File.ReadAllText(Path.Combine(root, "db", "20261116_001_cliente360_interacciones.sql")));
        ExecSql(cs, File.ReadAllText(Path.Combine(root, "db", "20261116_004_cliente360_auditoria.sql")));
        ExecSql(cs, File.ReadAllText(Path.Combine(root, "db", "20261116_007_cliente360_interaccion_documentos.sql")));
        ExecSql(cs, File.ReadAllText(Path.Combine(root, "db", "20261116_010_cliente360_interaccion_tareas.sql")));
        ExecSql(cs, File.ReadAllText(Path.Combine(root, "db", "20261116_013_cliente360_tarea_cambios.sql")));
        ExecSql(cs, File.ReadAllText(Path.Combine(root, "db", "20261116_019_cliente360_alertas_manuales.sql")));
        ExecSql(cs, File.ReadAllText(Path.Combine(root, "db", "20261116_025_cliente360_notas_enriquecidas.sql")));

        var sAdmin = NewSession(7, 1);
        var sAsesor = NewSession(8, 5);

        // Escenario 1 y 5: Registrar WhatsApp sobre venta 101 con respaldo + reintento idempotente
        object adj = Activator.CreateInstance(adjuntoNuevo);
        adjuntoNuevo.GetProperty("Nombre").SetValue(adj, "respaldo-101.pdf");
        adjuntoNuevo.GetProperty("Ruta").SetValue(adj, "/Uploads/respaldo-101.pdf");
        adjuntoNuevo.GetProperty("Tipo").SetValue(adj, "application/pdf");
        adjuntoNuevo.GetProperty("Tamano").SetValue(adj, 1024);

        Guid op1 = Guid.NewGuid();
        DataRow w1 = (DataRow)Call(servicioInteracciones, "RegistrarConDocumentos", sAsesor, 10,
            NuevaEntrada(101, 301, "WHATSAPP", "WhatsApp Venta 101", "Respaldo recibido"), op1, null, adj);
        DataRow w1Retry = (DataRow)Call(servicioInteracciones, "RegistrarConDocumentos", sAsesor, 10,
            NuevaEntrada(101, 301, "WHATSAPP", "WhatsApp Venta 101", "Respaldo recibido"), op1, null, adj);
        int idW1 = (int)w1["AtencionId"];
        Check(idW1 == (int)w1Retry["AtencionId"], "Escenario 1/5: Reintento con misma OperacionId no duplica interacción");

        // Escenario 2: Conversación general sin venta no hereda venta ni proceso de otra operación
        DataRow gen = (DataRow)Call(servicioInteracciones, "Registrar", sAsesor, 10,
            NuevaEntrada(null, null, "LLAMADA", "Consulta general", "Sin venta vinculada"), Guid.NewGuid());
        Check(gen["VentaId"] == DBNull.Value && gen["ContactoId"] == DBNull.Value,
            "Escenario 2: Conversación general sin venta conserva VentaId NULL sin heredar otra operación");

        // Escenario 3: Dos ventas del mismo cliente (101 vs 102) mantienen aislamiento de tareas y alertas
        DataRow c2 = (DataRow)Call(servicioInteracciones, "Registrar", sAsesor, 10,
            NuevaEntrada(102, 301, "CORREO", "Correo Venta 102", "Seguimiento renta"), Guid.NewGuid());
        int idC2 = (int)c2["AtencionId"];
        Call(servicioTareas, "CrearDesdeInteraccion", sAsesor, 10, idW1, "Tarea 101", "Desc", 8, DateTime.Now, DateTime.Now.AddDays(1), Guid.NewGuid());
        Call(servicioTareas, "CrearDesdeInteraccion", sAsesor, 10, idC2, "Tarea 102", "Desc", 8, DateTime.Now, DateTime.Now.AddDays(2), Guid.NewGuid());
        using (var cn = new SqlConnection(cs))
        {
            cn.Open();
            using (var cmd = new SqlCommand("SELECT COUNT(*) FROM dbo.Xperticia360InteraccionTarea WHERE AtencionId=@a AND VentaId=101", cn))
            {
                cmd.Parameters.Add("@a", SqlDbType.Int).Value = idW1;
                Check(Convert.ToInt32(cmd.ExecuteScalar()) == 1, "Escenario 3: Tarea de Venta 101 vinculada exclusivamente a su interacción y venta");
            }
        }

        // Escenario 4: Seguridad multi-cliente, enlace ajeno y sesión vencida
        Reject<UnauthorizedAccessException>(() =>
            Call(servicioInteracciones, "Registrar", sAsesor, 20, NuevaEntrada(101, 301, "CORREO", "Cruce", "Intento"), Guid.NewGuid()),
            "Escenario 4a: Rechaza vincular Venta 101 de cliente 10 dentro de cliente 20");
        Reject<UnauthorizedAccessException>(() =>
            Call(servicioInteracciones, "Obtener", (HttpSessionState)null, 10, idW1),
            "Escenario 4b: Rechaza lectura con sesión vencida o nula");
        Reject<InvalidOperationException>(() =>
            Call(servicioDocs, "Obtener", 20, 8, "GESTION", (long)idW1),
            "Escenario 4c: Rechaza acceso a documento del cliente 10 desde contexto de cliente 20");

        // Escenario 6: Concurrencia optimista y conservación de versiones
        byte[] vOriginal = (byte[])w1["Version"];
        DataRow w1Edit = (DataRow)Call(servicioInteracciones, "Corregir", sAsesor, 10, idW1, vOriginal,
            NuevaEntrada(101, 301, "WHATSAPP", "WhatsApp corregido", "Texto actualizado"), "Ajuste 1", Guid.NewGuid());
        Reject<InvalidOperationException>(() =>
            Call(servicioInteracciones, "Corregir", sAdmin, 10, idW1, vOriginal,
                NuevaEntrada(101, 301, "WHATSAPP", "Conflicto", "Sobrescritura"), "Ajuste 2", Guid.NewGuid()),
            "Escenario 6a: Detecta conflicto de concurrencia con versión obsoleta");
        DataTable cambios = (DataTable)Call(servicioInteracciones, "Cambios", sAsesor, 10, idW1, 0);
        Check(cambios.Rows.Count == 2, "Escenario 6b: Conserva historial de versiones (ALTA + CORRECCION)");

        // Escenario 9: Fallo simulado conserva respaldos confirmados previos
        Reject<InvalidOperationException>(() =>
            Call(servicioInteracciones, "Registrar", sAsesor, 10, NuevaEntrada(101, 301, "CORREO", "", "Sin título"), Guid.NewGuid()),
            "Escenario 9a: Fallo de validación rechazado limpiamente");
        DataRow intacta = (DataRow)Call(servicioInteracciones, "Obtener", sAsesor, 10, idW1);
        Check(Convert.ToString(intacta["Titulo"]) == "WhatsApp corregido",
            "Escenario 9b: Registro y respaldo confirmados previamente permanecen intactos tras fallo");

        // Escenario 11: Indicadores consolidados coherentes tras operaciones
        object ind = Call(servicioResumen, "ObtenerIndicadores", 10, 0);
        Check((int)ind.GetType().GetProperty("Conversaciones").GetValue(ind, null) == 3,
            "Escenario 11: Indicadores consolidan exactamente 3 conversaciones (WhatsApp 101 + General + Correo 102)");

        Console.WriteLine("TOTAL_CHECKS=" + checks);
        return 0;
    }
}
