using System;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.IO;
using System.Reflection;

internal static class Cliente360Fase13Checks
{
    private static Type servicioAlertas;
    private static int checks;

    private static object Call(string nombre, params object[] args)
    {
        foreach (var m in servicioAlertas.GetMethods(BindingFlags.Static | BindingFlags.NonPublic))
        {
            if (m.Name == nombre && m.GetParameters().Length == args.Length)
            {
                try { return m.Invoke(null, args); }
                catch (TargetInvocationException ex) { throw ex.InnerException; }
            }
        }
        throw new MissingMethodException("Cliente360AlertasService", nombre);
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
            servicioAlertas = asm.GetType("AspxMvc.GestionTributaria.Cliente360AlertasService", true);

            Sql(@"
CREATE TABLE dbo.CLIENTES(codCliente int PRIMARY KEY,estado varchar(1));
INSERT dbo.CLIENTES VALUES(1,'A');
CREATE TABLE dbo.Usuario(usu_secuencial int PRIMARY KEY,tipoUsuario int,usu_estado varchar(1),usu_nombre nvarchar(100));
INSERT dbo.Usuario VALUES(10,5,'A','Asesor');
CREATE TABLE dbo.GTCLIENTESSERVICIOS(sec int PRIMARY KEY,idCliente int);
CREATE TABLE dbo.GTCONTACTOS(sec int PRIMARY KEY,idCliente int,estado bit);
CREATE TABLE dbo.Tarea(tar_secuencial int IDENTITY PRIMARY KEY,tar_asunto nvarchar(500),tar_descripcion nvarchar(max),tar_inicio datetime,tar_fin datetime,usu_secuencial int,usu_asignado int,tar_alerta_enviada bit,tar_estado nvarchar(20));
");
            Sql(File.ReadAllText(Path.Combine(project, "db/20260805_001_xperticia360_atenciones.sql")));
            Sql(File.ReadAllText(Path.Combine(project, "db/20261116_001_cliente360_interacciones.sql")));
            Sql(File.ReadAllText(Path.Combine(project, "db/20261116_010_cliente360_interaccion_tareas.sql")));
            Sql(File.ReadAllText(Path.Combine(project, "db/20261116_019_cliente360_alertas_manuales.sql")));

            // Seguimiento abierto hace 5 dias + tarea vencida vinculada
            Sql(@"INSERT dbo.Xperticia360Atencion(ClienteId,UsuarioId,FechaAtencion,TipoAtencion,Estado,Comentario)
VALUES(1,10,DATEADD(DAY,-5,GETDATE()),N'Interacción','EN_SEGUIMIENTO',N'Pendiente');");
            int atId = Convert.ToInt32(Sql("SELECT MAX(Id) FROM dbo.Xperticia360Atencion"));
            Sql(@"INSERT dbo.Xperticia360Interaccion(AtencionId,ClienteId,Canal,Motivo,Titulo,Acuerdos,FechaConversacionUtc,FechaRegistroUtc,OperacionId)
VALUES(" + atId + ",1,'LLAMADA','SEGUIMIENTO_GENERAL',N'Prueba',N'Dar seguimiento',SYSUTCDATETIME(),SYSUTCDATETIME(),NEWID());");
            Sql(@"INSERT dbo.Tarea(tar_asunto,tar_inicio,tar_fin,usu_secuencial,usu_asignado,tar_alerta_enviada,tar_estado)
VALUES(N'Tarea atrasada',DATEADD(DAY,-2,GETDATE()),DATEADD(DAY,-1,GETDATE()),10,10,0,N'Pendiente');");
            int tarId = Convert.ToInt32(Sql("SELECT MAX(tar_secuencial) FROM dbo.Tarea"));
            Sql(@"INSERT dbo.Xperticia360InteraccionTarea(AtencionId,ClienteId,TareaId,UsuarioId,OperacionId)
VALUES(" + atId + ",1," + tarId + ",10,NEWID());");

            var servicios = new DataTable();
            servicios.Columns.Add("Servicio", typeof(string));
            servicios.Columns.Add("Estado", typeof(string));
            servicios.Columns.Add("Fecha", typeof(DateTime));
            servicios.Columns.Add("NumeroProceso", typeof(string));
            servicios.Columns.Add("VendedorId", typeof(int));
            servicios.Columns.Add("VendedorNombre", typeof(string));
            servicios.Rows.Add("Devolucion IVA", "EN PROCESO", DateTime.Today.AddDays(-10), "PROC-10", 10, "Asesor");

            DataTable a1 = (DataTable)Call("CalcularAutomaticas", 1, "Cliente Prueba", servicios, null);
            DataTable a2 = (DataTable)Call("CalcularAutomaticas", 1, "Cliente Prueba", servicios, null);
            Check(a1.Rows.Count == 3 && a2.Rows.Count == 3, "Tres causas automaticas detectadas sin duplicacion al refrescar");
            Check(Convert.ToInt32(Sql("SELECT COUNT(*) FROM dbo.Xperticia360AlertaManual")) == 0 && Convert.ToInt32(Sql("SELECT COUNT(*) FROM dbo.Tarea")) == 1,
                "Calcular alertas automaticas no crea alertas manuales ni tareas adicionales");

            // Resolver causas y verificar desaparicion
            Sql("UPDATE dbo.Tarea SET tar_estado=N'Completada' WHERE tar_secuencial=" + tarId);
            Sql("UPDATE dbo.Xperticia360Atencion SET Estado='RESUELTO' WHERE Id=" + atId);
            servicios.Rows[0]["Estado"] = "FINALIZADO";
            DataTable a3 = (DataTable)Call("CalcularAutomaticas", 1, "Cliente Prueba", servicios, null);
            Check(a3.Rows.Count == 0, "Al resolver las causas desaparecen los avisos automaticos");

            Console.WriteLine("Verificaciones Fase 13 completadas: " + checks);
            return 0;
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine(ex.ToString());
            return 1;
        }
    }
}
