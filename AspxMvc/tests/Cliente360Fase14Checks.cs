using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.IO;
using System.Reflection;
using System.Web;
using System.Web.SessionState;

internal static class Cliente360Fase14Checks
{
    private static Type servicioInteracciones, servicioEtiquetas, entrada;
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
            servicioEtiquetas = asm.GetType("AspxMvc.GestionTributaria.Cliente360EtiquetasService", true);
            entrada = asm.GetType("AspxMvc.GestionTributaria.Cliente360InteraccionDatos", true);

            Sql(@"
CREATE TABLE dbo.CLIENTES(codCliente int PRIMARY KEY,estado varchar(1));
INSERT dbo.CLIENTES VALUES(1,'A'),(2,'A');
CREATE TABLE dbo.Usuario(usu_secuencial int PRIMARY KEY,tipoUsuario int,usu_estado varchar(1),usu_nombre nvarchar(100));
INSERT dbo.Usuario VALUES(10,5,'A','Asesor'),(20,1,'A','Admin');
CREATE TABLE dbo.USUARIOTIPO(sec int PRIMARY KEY,idTipoUsuario int,descripcion nvarchar(100),estado bit);
INSERT dbo.USUARIOTIPO VALUES(1,5,'Comercial',1);
CREATE TABLE dbo.GTCLIENTESSERVICIOS(sec int PRIMARY KEY,idCliente int);
CREATE TABLE dbo.GTCONTACTOS(sec int PRIMARY KEY,idCliente int,estado bit);
CREATE TABLE dbo.Tarea(tar_secuencial int IDENTITY PRIMARY KEY,tar_asunto nvarchar(500));
");
            Sql(File.ReadAllText(Path.Combine(project, "db/20260805_001_xperticia360_atenciones.sql")));
            Sql(File.ReadAllText(Path.Combine(project, "db/20261116_001_cliente360_interacciones.sql")));
            Sql(File.ReadAllText(Path.Combine(project, "db/20261116_004_cliente360_auditoria.sql")));

            string mig22 = File.ReadAllText(Path.Combine(project, "db/20261116_022_cliente360_etiquetas.sql"));
            string ver23 = File.ReadAllText(Path.Combine(project, "db/20261116_023_cliente360_etiquetas_verificar.sql"));
            string rev24 = File.ReadAllText(Path.Combine(project, "db/20261116_024_cliente360_etiquetas_revertir_vacio.sql"));

            Sql(mig22); Sql(mig22); Sql(ver23);
            Check(Count("Xperticia360Etiqueta") == 6, "Migracion 022 repetible e idempotente con 6 etiquetas iniciales");
            Sql(rev24); Sql(rev24);
            Check(Convert.ToInt32(Sql("SELECT COUNT(*) FROM sys.tables WHERE name='Xperticia360Etiqueta'")) == 0, "Reversion vacia 024 repetible");
            Sql(mig22);

            HttpSessionState sAsesor = Session(10, 5), sAdmin = Session(20, 1);

            // Permisos de catalogo: asesor no puede crear etiqueta; admin si
            Reject<UnauthorizedAccessException>(() => Call(servicioEtiquetas, "CrearEtiquetaCatalogo", sAsesor, "Nueva"),
                "Asesor sin administracion no puede crear etiqueta de catalogo");
            DataRow etNueva = (DataRow)Call(servicioEtiquetas, "CrearEtiquetaCatalogo", sAdmin, "Revisión Fiscal");
            Check(Convert.ToInt32(etNueva["Id"]) > 0, "Administracion crea nueva etiqueta en catalogo controlado");

            // Asignar etiquetas a interaccion del cliente 1 y rechazar asignacion cruzada a cliente 2
            object datos = Activator.CreateInstance(entrada);
            entrada.GetProperty("Canal").SetValue(datos, "CORREO", null);
            entrada.GetProperty("Motivo").SetValue(datos, "DOCUMENTOS", null);
            entrada.GetProperty("Titulo").SetValue(datos, "Revisión de declaración", null);
            entrada.GetProperty("Resumen").SetValue(datos, "Se envió información con tildes y detalle", null);
            entrada.GetProperty("Estado").SetValue(datos, "RESUELTO", null);
            DataRow inter = (DataRow)Call(servicioInteracciones, "Registrar", sAsesor, 1, datos, Guid.NewGuid());
            int atId = Convert.ToInt32(inter["AtencionId"]);

            Call(servicioEtiquetas, "AsignarAInteraccion", sAsesor, 1, atId, new List<int> { 1, Convert.ToInt32(etNueva["Id"]), 1 });
            Check(Count("Xperticia360InteraccionEtiqueta") == 2, "Etiquetas asignadas sin duplicados");

            Reject<UnauthorizedAccessException>(() => Call(servicioEtiquetas, "AsignarAInteraccion", sAsesor, 2, atId, new List<int> { 1 }),
                "Asignacion cruzada a otro cliente rechazada");

            // Verificar busqueda insensible a tildes en SQL
            int encontrados = Convert.ToInt32(Sql("SELECT COUNT(*) FROM dbo.Xperticia360Interaccion WHERE ClienteId=1 AND Titulo COLLATE Latin1_General_100_CI_AI LIKE N'%revision%'"));
            Check(encontrados == 1, "Busqueda con COLLATE CI_AI resuelve tildes correctamente");

            Console.WriteLine("Verificaciones Fase 14 completadas: " + checks);
            return 0;
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine(ex.ToString());
            return 1;
        }
    }
}
