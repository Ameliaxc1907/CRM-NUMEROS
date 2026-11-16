using System;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.IO;
using System.Reflection;
using System.Web;
using System.Web.SessionState;

internal static class Cliente360Fase12Checks
{
    private static Type servicioInteracciones, servicioAlertas, entrada;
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

    private static object Sql(string sql)
    {
        string cs = ConfigurationManager.ConnectionStrings["DB_9AE444_facturacionAvConnectionString"].ConnectionString;
        if (!cs.StartsWith("Data Source=(localdb)\\", StringComparison.Ordinal)) throw new Exception("Solo LocalDB.");
        using (var cn = new SqlConnection(cs))
        using (var cmd = new SqlCommand(sql, cn))
        {
            cn.Open();
            return cmd.ExecuteScalar();
        }
    }

    private static int Count(string table) { return Convert.ToInt32(Sql("SELECT COUNT(*) FROM dbo." + table)); }

    private static HttpSessionState Session(int usuario, int perfil = 5)
    {
        var ctx = new HttpContext(new HttpRequest("", "http://localhost/prueba", ""), new HttpResponse(new StringWriter()));
        var container = new HttpSessionStateContainer(Guid.NewGuid().ToString(), new SessionStateItemCollection(), new HttpStaticObjectsCollection(), 20, true, HttpCookieMode.UseCookies, SessionStateMode.InProc, false);
        SessionStateUtility.AddHttpSessionStateToContext(ctx, container);
        ctx.Session["userId"] = usuario;
        ctx.Session["userName"] = "Asesor prueba";
        ctx.Session["tipouser"] = perfil;
        return ctx.Session;
    }

    public static int Main(string[] args)
    {
        try
        {
            string project = args[0], bin = Path.Combine(project, "bin");
            AppDomain.CurrentDomain.AssemblyResolve += (s, e) => {
                string path = Path.Combine(bin, new AssemblyName(e.Name).Name + ".dll");
                return File.Exists(path) ? Assembly.LoadFrom(path) : null;
            };
            var asm = Assembly.LoadFrom(Path.Combine(bin, "AspxMvc.dll"));
            servicioInteracciones = asm.GetType("AspxMvc.GestionTributaria.Cliente360InteraccionesService", true);
            servicioAlertas = asm.GetType("AspxMvc.GestionTributaria.Cliente360AlertasService", true);
            entrada = asm.GetType("AspxMvc.GestionTributaria.Cliente360InteraccionDatos", true);

            Sql(@"
CREATE TABLE dbo.CLIENTES(codCliente int PRIMARY KEY,estado varchar(1));
INSERT dbo.CLIENTES VALUES(1,'A');
CREATE TABLE dbo.Usuario(usu_secuencial int PRIMARY KEY,tipoUsuario int,usu_estado varchar(1),usu_nombre nvarchar(100));
INSERT dbo.Usuario VALUES(10,5,'A','Autor'),(20,8,'A','Responsable'),(30,5,'A','Tercero');
CREATE TABLE dbo.USUARIOTIPO(sec int PRIMARY KEY,idTipoUsuario int,descripcion nvarchar(100),estado bit);
INSERT dbo.USUARIOTIPO VALUES(1,5,'Comercial',1);
CREATE TABLE dbo.GTCLIENTESSERVICIOS(sec int PRIMARY KEY,idCliente int);
INSERT dbo.GTCLIENTESSERVICIOS VALUES(101,1);
CREATE TABLE dbo.GTCONTACTOS(sec int PRIMARY KEY,idCliente int,estado bit);
CREATE TABLE dbo.Tarea(tar_secuencial int IDENTITY PRIMARY KEY,tar_asunto nvarchar(500));
");
            Sql(File.ReadAllText(Path.Combine(project, "db/20260805_001_xperticia360_atenciones.sql")));
            Sql(File.ReadAllText(Path.Combine(project, "db/20261116_001_cliente360_interacciones.sql")));
            Sql(File.ReadAllText(Path.Combine(project, "db/20261116_004_cliente360_auditoria.sql")));

            string mig19 = File.ReadAllText(Path.Combine(project, "db/20261116_019_cliente360_alertas_manuales.sql"));
            string ver20 = File.ReadAllText(Path.Combine(project, "db/20261116_020_cliente360_alertas_manuales_verificar.sql"));
            string rev21 = File.ReadAllText(Path.Combine(project, "db/20261116_021_cliente360_alertas_manuales_revertir_vacio.sql"));

            Sql(mig19); Sql(mig19); Sql(ver20);
            Check(Count("Xperticia360AlertaManual") == 0, "Migracion 019 repetible e idempotente");
            Sql(rev21); Sql(rev21);
            Check(Convert.ToInt32(Sql("SELECT COUNT(*) FROM sys.tables WHERE name='Xperticia360AlertaManual'")) == 0, "Reversion vacia 021 repetible");
            Sql(mig19);

            HttpSessionState sAutor = Session(10, 5), sResp = Session(20, 8), sTercero = Session(30, 5);
            object datos = Activator.CreateInstance(entrada);
            entrada.GetProperty("VentaId").SetValue(datos, 101, null);
            entrada.GetProperty("Canal").SetValue(datos, "LLAMADA", null);
            entrada.GetProperty("Motivo").SetValue(datos, "RECLAMO", null);
            entrada.GetProperty("Titulo").SetValue(datos, "Reclamo urgente", null);
            entrada.GetProperty("Resumen").SetValue(datos, "Cliente solicita respuesta hoy", null);
            entrada.GetProperty("Estado").SetValue(datos, "RESUELTO", null);
            DataRow inter = (DataRow)Call(servicioInteracciones, "Registrar", sAutor, 1, datos, Guid.NewGuid());
            int atencionId = Convert.ToInt32(inter["AtencionId"]);

            // 1. Crear alerta manual desde interaccion sin crear tarea silenciosa
            DataRow al = (DataRow)Call(servicioAlertas, "CrearManual", sAutor, 1, (int?)atencionId, (int?)null,
                "Validar documento pendiente", "Cliente indico urgencia", "ALTA", 20, (DateTime?)DateTime.Today.AddDays(1));
            int alertaId = Convert.ToInt32(al["Id"]);
            Check(Convert.ToString(al["Estado"]) == "ABIERTA" && Convert.ToInt32(al["VentaId"]) == 101 && Count("Tarea") == 0,
                "Alerta manual creada en ABIERTA heredando VentaId sin crear tarea silenciosa");

            // 2. Permisos: tercero no puede atender; responsable si puede atender y resolver con explicacion
            Reject<UnauthorizedAccessException>(() => Call(servicioAlertas, "CambiarEstado", sTercero, 1, alertaId, "ATENDIDA", null),
                "Usuario ajeno no puede atender alerta");
            Call(servicioAlertas, "CambiarEstado", sResp, 1, alertaId, "ATENDIDA", "En revision");
            Reject<InvalidOperationException>(() => Call(servicioAlertas, "CambiarEstado", sResp, 1, alertaId, "RESUELTA", " "),
                "Resolucion sin explicacion rechazada");
            DataRow res = (DataRow)Call(servicioAlertas, "CambiarEstado", sResp, 1, alertaId, "RESUELTA", "Documento validado y enviado");
            Check(Convert.ToString(res["Estado"]) == "RESUELTA", "Alerta resuelta por responsable");

            // 3. Reapertura por autor con motivo y consulta de historial completo (4 cambios)
            Reject<UnauthorizedAccessException>(() => Call(servicioAlertas, "CambiarEstado", sResp, 1, alertaId, "ABIERTA", "Intento resp"),
                "Responsable sin autoria ni admin no reabre alerta resuelta");
            Call(servicioAlertas, "CambiarEstado", sAutor, 1, alertaId, "ABIERTA", "Cliente envio version actualizada");
            DataTable cambios = (DataTable)Call(servicioAlertas, "ListarCambiosAlerta", sAutor, 1, alertaId);
            Check(cambios.Rows.Count == 4, "Historial conserva creacion, atencion, resolucion y reapertura");

            Console.WriteLine("Verificaciones Fase 12 completadas: " + checks);
            return 0;
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine(ex.ToString());
            return 1;
        }
    }
}
