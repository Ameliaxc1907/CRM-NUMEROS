using System;
using System.Collections;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.IO;
using System.Reflection;
using System.Web;
using System.Web.SessionState;

internal static class Cliente360Fase07Checks
{
    private static Type servicio, entrada, docRef, adjNuevo, docsService;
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

    private static object Input(int? venta, string titulo)
    {
        object data = Activator.CreateInstance(entrada);
        entrada.GetProperty("VentaId").SetValue(data, venta, null);
        entrada.GetProperty("Canal").SetValue(data, "CORREO", null);
        entrada.GetProperty("Motivo").SetValue(data, "DOCUMENTOS", null);
        entrada.GetProperty("Titulo").SetValue(data, titulo, null);
        entrada.GetProperty("Resumen").SetValue(data, "Respaldo documental adjunto", null);
        entrada.GetProperty("Estado").SetValue(data, "RESUELTO", null);
        return data;
    }

    private static IList MakeRefs(params Tuple<string, long>[] items)
    {
        var list = (IList)Activator.CreateInstance(typeof(List<>).MakeGenericType(docRef));
        foreach (var it in items)
        {
            object r = Activator.CreateInstance(docRef);
            docRef.GetProperty("Origen").SetValue(r, it.Item1, null);
            docRef.GetProperty("DocumentoId").SetValue(r, it.Item2, null);
            list.Add(r);
        }
        return list;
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
            servicio = asm.GetType("AspxMvc.GestionTributaria.Cliente360InteraccionesService", true);
            entrada = asm.GetType("AspxMvc.GestionTributaria.Cliente360InteraccionDatos", true);
            docRef = asm.GetType("AspxMvc.GestionTributaria.Cliente360DocumentoRef", true);
            adjNuevo = asm.GetType("AspxMvc.GestionTributaria.Cliente360AdjuntoNuevo", true);
            docsService = asm.GetType("AspxMvc.GestionTributaria.Cliente360DocumentosService", true);

            Sql(@"
CREATE TABLE dbo.CLIENTES(codCliente int PRIMARY KEY,estado varchar(1));
INSERT dbo.CLIENTES VALUES(1,'A'),(2,'A');
CREATE TABLE dbo.Usuario(usu_secuencial int PRIMARY KEY,tipoUsuario int,usu_estado varchar(1),usu_nombre nvarchar(100));
INSERT dbo.Usuario VALUES(10,5,'A','Asesor Uno');
CREATE TABLE dbo.USUARIOTIPO(sec int PRIMARY KEY,idTipoUsuario int,descripcion nvarchar(100),estado bit);
INSERT dbo.USUARIOTIPO VALUES(1,5,'Comercial',1);
CREATE TABLE dbo.GTSERVICIOS(idServicio int PRIMARY KEY,descripcion nvarchar(100));
INSERT dbo.GTSERVICIOS VALUES(67,'Devolucion IVA');
CREATE TABLE dbo.GTCLIENTESSERVICIOS(sec int PRIMARY KEY,idCliente int,idServicio int,proceso nvarchar(30),estado nvarchar(30));
INSERT dbo.GTCLIENTESSERVICIOS VALUES(101,1,67,'PROC-101','EN PROCESO'),(201,2,67,'PROC-201','EN PROCESO');
CREATE TABLE dbo.GTCONTACTOS(sec int PRIMARY KEY,idCliente int,estado bit);
CREATE TABLE dbo.Tarea(tar_secuencial int PRIMARY KEY,usu_secuencial int,usu_asignado int,tar_estado nvarchar(20));
");
            Sql(File.ReadAllText(Path.Combine(project, "db/20260805_001_xperticia360_atenciones.sql")));
            Sql(File.ReadAllText(Path.Combine(project, "db/20261116_001_cliente360_interacciones.sql")));
            Sql(File.ReadAllText(Path.Combine(project, "db/20261116_004_cliente360_auditoria.sql")));

            string mig07 = File.ReadAllText(Path.Combine(project, "db/20261116_007_cliente360_interaccion_documentos.sql"));
            string ver08 = File.ReadAllText(Path.Combine(project, "db/20261116_008_cliente360_interaccion_documentos_verificar.sql"));
            string rev09 = File.ReadAllText(Path.Combine(project, "db/20261116_009_cliente360_interaccion_documentos_revertir_vacio.sql"));

            Sql(mig07); Sql(mig07); Sql(ver08);
            Check(Count("Xperticia360InteraccionDocumento") == 0, "Migracion 007 repetible e idempotente");
            Sql(rev09); Sql(rev09);
            Check(Convert.ToInt32(Sql("SELECT COUNT(*) FROM sys.tables WHERE name='Xperticia360InteraccionDocumento'")) == 0, "Reversion vacia 009 repetible");
            Sql(mig07);

            // Documento previo del cliente 2 (ajeno)
            Sql("INSERT dbo.Xperticia360Atencion(ClienteId,UsuarioId,TipoAtencion,Estado,Comentario,ArchivoNombre,ArchivoRuta) VALUES(2,10,N'Manual','RESUELTO',N'Doc ajeno','ajeno.pdf','~/Uploads/Xperticia360/ajeno.pdf');");
            int docAjenoId = Convert.ToInt32(Sql("SELECT MAX(Id) FROM dbo.Xperticia360Atencion"));

            HttpSessionState s1 = Session(10, 5);

            // 1. Subir respaldo nuevo en interaccion con venta
            object adj = Activator.CreateInstance(adjNuevo);
            adjNuevo.GetProperty("Nombre").SetValue(adj, "respaldo_iva.pdf", null);
            adjNuevo.GetProperty("Ruta").SetValue(adj, "~/Uploads/Xperticia360/respaldo_iva.pdf", null);
            adjNuevo.GetProperty("Tipo").SetValue(adj, "application/pdf", null);
            adjNuevo.GetProperty("Tamano").SetValue(adj, 12345, null);

            DataRow r1 = (DataRow)Call(servicio, "RegistrarConDocumentos", s1, 1, Input(101, "Envio respaldo IVA"), Guid.NewGuid(), null, adj);
            int atencion1 = Convert.ToInt32(r1["AtencionId"]);
            Check(Count("Xperticia360InteraccionDocumento") == 1, "Respaldo nuevo vinculado en Xperticia360InteraccionDocumento");

            DataTable docsCliente1 = (DataTable)Call(docsService, "ListarParaSelector", 1, 10, 100);
            Check(docsCliente1.Rows.Count == 1 && Convert.ToInt32(docsCliente1.Rows[0]["VentaId"]) == 101 && Convert.ToString(docsCliente1.Rows[0]["Nombre"]) == "respaldo_iva.pdf",
                "Respaldo nuevo aparece en Documentos con VentaId=101 derivado de la interaccion");

            // 2. Reutilizar documento existente por referencia (sin duplicar archivo fisico) + deduplicacion
            var refs = MakeRefs(Tuple.Create("GESTION", (long)atencion1), Tuple.Create("GESTION", (long)atencion1));
            DataRow r2 = (DataRow)Call(servicio, "RegistrarConDocumentos", s1, 1, Input(101, "Seguimiento con doc existente"), Guid.NewGuid(), refs, null);
            Check(Count("Xperticia360InteraccionDocumento") == 2 && docsCliente1.Rows.Count == 1,
                "Documento existente reutilizado por referencia sin duplicar filas en Documentos");

            // 3. Rechazar documento de otro cliente sin escribir nada (rollback completo)
            int atencionesAntes = Count("Xperticia360Atencion");
            int vinculosAntes = Count("Xperticia360InteraccionDocumento");
            var refsAjenas = MakeRefs(Tuple.Create("GESTION", (long)docAjenoId));
            Reject<InvalidOperationException>(() => Call(servicio, "RegistrarConDocumentos", s1, 1, Input(null, "Intento cruce doc"), Guid.NewGuid(), refsAjenas, null),
                "Documento de otro cliente rechazado");
            Check(Count("Xperticia360Atencion") == atencionesAntes && Count("Xperticia360InteraccionDocumento") == vinculosAntes,
                "Rechazo de documento ajeno hace rollback completo");

            Console.WriteLine("Verificaciones Fase 07 completadas: " + checks);
            return 0;
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine(ex.ToString());
            return 1;
        }
    }
}
