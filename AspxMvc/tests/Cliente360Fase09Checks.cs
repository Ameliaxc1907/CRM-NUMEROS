using System;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.IO;
using System.Reflection;
using System.Web;
using System.Web.SessionState;

internal static class Cliente360Fase09Checks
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
            servicioTareas = asm.GetType("AspxMvc.GestionTributaria.Cliente360TareasService", true);
            entrada = asm.GetType("AspxMvc.GestionTributaria.Cliente360InteraccionDatos", true);

            Sql(@"
CREATE TABLE dbo.CLIENTES(codCliente int PRIMARY KEY,estado varchar(1));
INSERT dbo.CLIENTES VALUES(1,'A'),(2,'A');
CREATE TABLE dbo.Usuario(usu_secuencial int PRIMARY KEY,tipoUsuario int,usu_estado varchar(1),usu_nombre nvarchar(100));
INSERT dbo.Usuario VALUES(10,5,'A','Creador'),(20,8,'A','Responsable'),(30,5,'I','Inactivo');
CREATE TABLE dbo.USUARIOTIPO(sec int PRIMARY KEY,idTipoUsuario int,descripcion nvarchar(100),estado bit);
INSERT dbo.USUARIOTIPO VALUES(1,5,'Comercial',1);
CREATE TABLE dbo.GTSERVICIOS(idServicio int PRIMARY KEY,descripcion nvarchar(100));
INSERT dbo.GTSERVICIOS VALUES(67,'Devolucion IVA');
CREATE TABLE dbo.GTCLIENTESSERVICIOS(sec int PRIMARY KEY,idCliente int,idServicio int,proceso nvarchar(30),estado nvarchar(30));
INSERT dbo.GTCLIENTESSERVICIOS VALUES(101,1,67,'PROC-101','EN PROCESO'),(201,2,67,'PROC-201','EN PROCESO');
CREATE TABLE dbo.GTCONTACTOS(sec int PRIMARY KEY,idCliente int,estado bit);
CREATE TABLE dbo.Tarea(tar_secuencial int IDENTITY PRIMARY KEY,tar_asunto nvarchar(500),tar_descripcion nvarchar(max),tar_inicio datetime,tar_fin datetime,usu_secuencial int,usu_asignado int,tar_alerta_enviada bit,tar_estado nvarchar(20),tar_proxima_alerta datetime);
INSERT dbo.Tarea(tar_asunto,tar_descripcion,tar_inicio,tar_fin,usu_secuencial,usu_asignado,tar_alerta_enviada,tar_estado)
VALUES(N'Tarea propia existente',N'Detalle',GETDATE(),DATEADD(DAY,2,GETDATE()),10,10,0,N'Pendiente'),
      (N'Tarea de otro usuario',N'Ajena',GETDATE(),DATEADD(DAY,2,GETDATE()),20,20,0,N'Pendiente');
");
            Sql(File.ReadAllText(Path.Combine(project, "db/20260805_001_xperticia360_atenciones.sql")));
            Sql(File.ReadAllText(Path.Combine(project, "db/20261116_001_cliente360_interacciones.sql")));
            Sql(File.ReadAllText(Path.Combine(project, "db/20261116_004_cliente360_auditoria.sql")));

            string mig10 = File.ReadAllText(Path.Combine(project, "db/20261116_010_cliente360_interaccion_tareas.sql"));
            string ver11 = File.ReadAllText(Path.Combine(project, "db/20261116_011_cliente360_interaccion_tareas_verificar.sql"));
            string rev12 = File.ReadAllText(Path.Combine(project, "db/20261116_012_cliente360_interaccion_tareas_revertir_vacio.sql"));

            Sql(mig10); Sql(mig10); Sql(ver11);
            Check(Count("Xperticia360InteraccionTarea") == 0, "Migracion 010 repetible e idempotente");
            Sql(rev12); Sql(rev12);
            Check(Convert.ToInt32(Sql("SELECT COUNT(*) FROM sys.tables WHERE name='Xperticia360InteraccionTarea'")) == 0, "Reversion vacia 012 repetible");
            Sql(mig10);

            HttpSessionState s1 = Session(10, 5);
            object datos = Activator.CreateInstance(entrada);
            entrada.GetProperty("VentaId").SetValue(datos, 101, null);
            entrada.GetProperty("Canal").SetValue(datos, "LLAMADA", null);
            entrada.GetProperty("Motivo").SetValue(datos, "SERVICIO_TRAMITE", null);
            entrada.GetProperty("Titulo").SetValue(datos, "Compromiso IVA", null);
            entrada.GetProperty("Resumen").SetValue(datos, "Cliente enviara factura manana", null);
            entrada.GetProperty("Acuerdos").SetValue(datos, "Llamar manana 10am", null);
            entrada.GetProperty("Estado").SetValue(datos, "EN_SEGUIMIENTO", null);
            DataRow inter = (DataRow)Call(servicioInteracciones, "Registrar", s1, 1, datos, Guid.NewGuid());
            int atencionId = Convert.ToInt32(inter["AtencionId"]);

            // 1. Crear tarea real en Agenda desde interaccion + idempotencia
            Guid opTarea = Guid.NewGuid();
            DateTime ini = new DateTime(2026, 11, 16, 12, 0, 0);
            DateTime fin = new DateTime(2026, 11, 17, 17, 0, 0);
            DataRow t1 = (DataRow)Call(servicioTareas, "CrearDesdeInteraccion", s1, 1, atencionId, "Llamar por factura", "Confirmar envio", 20, ini, fin, opTarea);
            Check(Convert.ToInt32(t1["VentaId"]) == 101 && Convert.ToInt32(t1["usu_asignado"]) == 20 && Convert.ToString(t1["tar_estado"]) == "Pendiente",
                "Tarea creada en dbo.Tarea con VentaId, responsable activo y estado Pendiente");

            int tareasAntes = Count("Tarea");
            DataRow t1Dup = (DataRow)Call(servicioTareas, "CrearDesdeInteraccion", s1, 1, atencionId, "Llamar por factura", "Confirmar envio", 20, ini, fin, opTarea);
            Check(Count("Tarea") == tareasAntes && Convert.ToInt32(t1Dup["TareaId"]) == Convert.ToInt32(t1["TareaId"]),
                "Repetir misma OperacionId no crea una segunda tarea");

            // 2. Vincular tarea existente autorizada y rechazar tarea ajena
            DataRow tVin = (DataRow)Call(servicioTareas, "VincularExistente", s1, 1, atencionId, 1, Guid.NewGuid());
            Check(Convert.ToInt32(tVin["TareaId"]) == 1, "Tarea existente autorizada vinculada correctamente");
            Reject<UnauthorizedAccessException>(() => Call(servicioTareas, "VincularExistente", s1, 1, atencionId, 2, Guid.NewGuid()),
                "Tarea de otro usuario sin facultad rechazada");

            // 3. Validaciones de responsable inactivo y fechas invertidas
            Reject<InvalidOperationException>(() => Call(servicioTareas, "CrearDesdeInteraccion", s1, 1, atencionId, "Invalida", "Desc", 30, ini, fin, Guid.NewGuid()),
                "Responsable inactivo rechazado");
            Reject<InvalidOperationException>(() => Call(servicioTareas, "CrearDesdeInteraccion", s1, 1, atencionId, "Invalida", "Desc", 20, fin, ini, Guid.NewGuid()),
                "Vencimiento anterior al inicio rechazado");

            Console.WriteLine("Verificaciones Fase 09 completadas: " + checks);
            return 0;
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine(ex.ToString());
            return 1;
        }
    }
}
