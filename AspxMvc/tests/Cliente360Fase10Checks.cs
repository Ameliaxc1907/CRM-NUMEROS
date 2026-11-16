using System;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.IO;
using System.Reflection;
using System.Web;
using System.Web.SessionState;

internal static class Cliente360Fase10Checks
{
    private static Type servicioInteracciones, servicioTareas, entrada;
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
            servicioTareas = asm.GetType("AspxMvc.GestionTributaria.Cliente360TareasService", true);
            entrada = asm.GetType("AspxMvc.GestionTributaria.Cliente360InteraccionDatos", true);

            Sql(@"
CREATE TABLE dbo.CLIENTES(codCliente int PRIMARY KEY,estado varchar(1));
INSERT dbo.CLIENTES VALUES(1,'A');
CREATE TABLE dbo.Usuario(usu_secuencial int PRIMARY KEY,tipoUsuario int,usu_estado varchar(1),usu_nombre nvarchar(100));
INSERT dbo.Usuario VALUES(10,5,'A','Creador'),(20,8,'A','Asesor Dos'),(30,5,'A','Asesor Tres');
CREATE TABLE dbo.USUARIOTIPO(sec int PRIMARY KEY,idTipoUsuario int,descripcion nvarchar(100),estado bit);
INSERT dbo.USUARIOTIPO VALUES(1,5,'Comercial',1);
CREATE TABLE dbo.GTSERVICIOS(idServicio int PRIMARY KEY,descripcion nvarchar(100));
CREATE TABLE dbo.GTCLIENTESSERVICIOS(sec int PRIMARY KEY,idCliente int,idServicio int,proceso nvarchar(30),estado nvarchar(30));
CREATE TABLE dbo.GTCONTACTOS(sec int PRIMARY KEY,idCliente int,estado bit);
CREATE TABLE dbo.Tarea(tar_secuencial int IDENTITY PRIMARY KEY,tar_asunto nvarchar(500),tar_descripcion nvarchar(max),tar_inicio datetime,tar_fin datetime,usu_secuencial int,usu_asignado int,tar_alerta_enviada bit,tar_estado nvarchar(20),tar_proxima_alerta datetime);
");
            Sql(File.ReadAllText(Path.Combine(project, "db/20260805_001_xperticia360_atenciones.sql")));
            Sql(File.ReadAllText(Path.Combine(project, "db/20261116_001_cliente360_interacciones.sql")));
            Sql(File.ReadAllText(Path.Combine(project, "db/20261116_004_cliente360_auditoria.sql")));
            Sql(File.ReadAllText(Path.Combine(project, "db/20261116_010_cliente360_interaccion_tareas.sql")));

            string mig13 = File.ReadAllText(Path.Combine(project, "db/20261116_013_cliente360_tarea_cambios.sql"));
            string ver14 = File.ReadAllText(Path.Combine(project, "db/20261116_014_cliente360_tarea_cambios_verificar.sql"));
            string rev15 = File.ReadAllText(Path.Combine(project, "db/20261116_015_cliente360_tarea_cambios_revertir_vacio.sql"));

            Sql(mig13); Sql(mig13); Sql(ver14);
            Check(Count("Xperticia360TareaCambio") == 0, "Migracion 013 repetible e idempotente");
            Sql(rev15); Sql(rev15);
            Check(Convert.ToInt32(Sql("SELECT COUNT(*) FROM sys.tables WHERE name='Xperticia360TareaCambio'")) == 0, "Reversion vacia 015 repetible");
            Sql(mig13);

            HttpSessionState s1 = Session(10, 5);
            object datos = Activator.CreateInstance(entrada);
            entrada.GetProperty("Canal").SetValue(datos, "LLAMADA", null);
            entrada.GetProperty("Motivo").SetValue(datos, "SEGUIMIENTO_GENERAL", null);
            entrada.GetProperty("Titulo").SetValue(datos, "Seguimiento ciclo tarea", null);
            entrada.GetProperty("Resumen").SetValue(datos, "Acuerdo con vencimiento", null);
            entrada.GetProperty("Acuerdos").SetValue(datos, "Revisar manana", null);
            entrada.GetProperty("Estado").SetValue(datos, "EN_SEGUIMIENTO", null);
            DataRow inter = (DataRow)Call(servicioInteracciones, "Registrar", s1, 1, datos, Guid.NewGuid());
            int atencionId = Convert.ToInt32(inter["AtencionId"]);

            DateTime ini = new DateTime(2026, 11, 16, 12, 0, 0);
            DateTime fin = new DateTime(2026, 11, 18, 17, 0, 0);
            DataRow t1 = (DataRow)Call(servicioTareas, "CrearDesdeInteraccion", s1, 1, atencionId, "Tarea ciclo", "Detalle", 20, ini, fin, Guid.NewGuid());
            int tareaId = Convert.ToInt32(t1["TareaId"]);

            // Simular cambios realizados en Agenda
            DateTime finReprog = new DateTime(2026, 11, 20, 17, 0, 0);
            Sql("UPDATE dbo.Tarea SET usu_asignado=30 WHERE tar_secuencial=" + tareaId);
            Call(servicioTareas, "RegistrarCambioSiVinculada", tareaId, 10, "Pendiente", "Pendiente", (int?)20, (int?)30, (DateTime?)fin, (DateTime?)fin, (string)null);

            Sql("UPDATE dbo.Tarea SET tar_fin='2026-11-20T17:00:00' WHERE tar_secuencial=" + tareaId);
            Call(servicioTareas, "RegistrarCambioSiVinculada", tareaId, 30, "Pendiente", "Pendiente", (int?)30, (int?)30, (DateTime?)fin, (DateTime?)finReprog, "Cliente pidio prorroga");

            DataTable activas = (DataTable)Call(servicioTareas, "ListarProximasYVencidas", 1);
            Check(activas.Rows.Count == 1 && Convert.ToString(activas.Rows[0]["ResponsableNombre"]) == "Asesor Tres",
                "Cliente 360 refleja reasignacion y reprogramacion desde dbo.Tarea");

            // Completar y luego reabrir
            Sql("UPDATE dbo.Tarea SET tar_estado=N'Completada' WHERE tar_secuencial=" + tareaId);
            Call(servicioTareas, "RegistrarCambioSiVinculada", tareaId, 30, "Pendiente", "Completada", (int?)null, (int?)null, (DateTime?)null, (DateTime?)null, (string)null);
            Check(((DataTable)Call(servicioTareas, "ListarProximasYVencidas", 1)).Rows.Count == 0,
                "Tarea completada desaparece de proximas acciones");

            Sql("UPDATE dbo.Tarea SET tar_estado=N'Pendiente' WHERE tar_secuencial=" + tareaId);
            Call(servicioTareas, "RegistrarCambioSiVinculada", tareaId, 10, "Completada", "Pendiente", (int?)null, (int?)null, (DateTime?)null, (DateTime?)null, "Reabierta por revision");
            Check(((DataTable)Call(servicioTareas, "ListarProximasYVencidas", 1)).Rows.Count == 1,
                "Tarea reabierta vuelve a aparecer en proximas acciones");

            // Retiro logico
            Sql("UPDATE dbo.Tarea SET tar_estado=N'Eliminado' WHERE tar_secuencial=" + tareaId);
            Call(servicioTareas, "RegistrarCambioSiVinculada", tareaId, 10, "Pendiente", "Eliminado", (int?)null, (int?)null, (DateTime?)null, (DateTime?)null, (string)null);
            Check(((DataTable)Call(servicioTareas, "ListarProximasYVencidas", 1)).Rows.Count == 0,
                "Tarea retirada en Agenda desaparece de proximas acciones");

            DataTable historial = (DataTable)Call(servicioTareas, "ListarCambiosTarea", s1, 1, tareaId);
            Check(historial.Rows.Count == 5, "Historial conserva los 5 cambios (reasignacion, reprogramacion, finalizacion, reapertura, retiro)");

            // Refrescar Cliente 360 no altera tar_alerta_enviada
            Check(Convert.ToBoolean(Sql("SELECT tar_alerta_enviada FROM dbo.Tarea WHERE tar_secuencial=" + tareaId)) == false,
                "Consultar Cliente 360 no dispara ni altera recordatorios");

            Console.WriteLine("Verificaciones Fase 10 completadas: " + checks);
            return 0;
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine(ex.ToString());
            return 1;
        }
    }
}
