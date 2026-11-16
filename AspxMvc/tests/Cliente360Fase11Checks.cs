using System;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.IO;
using System.Reflection;
using System.Web;
using System.Web.SessionState;

internal static class Cliente360Fase11Checks
{
    private static Type servicioPref;
    private static int checks;

    private static object Call(string nombre, params object[] args)
    {
        foreach (var m in servicioPref.GetMethods(BindingFlags.Static | BindingFlags.NonPublic))
        {
            if (m.Name == nombre && m.GetParameters().Length == args.Length)
            {
                try { return m.Invoke(null, args); }
                catch (TargetInvocationException ex) { throw ex.InnerException; }
            }
        }
        throw new MissingMethodException("Cliente360PreferenciasService", nombre);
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
            servicioPref = asm.GetType("AspxMvc.GestionTributaria.Cliente360PreferenciasService", true);

            Sql(@"
CREATE TABLE dbo.CLIENTES(codCliente int PRIMARY KEY,estado varchar(1));
INSERT dbo.CLIENTES VALUES(1,'A'),(2,'A');
CREATE TABLE dbo.Usuario(usu_secuencial int PRIMARY KEY,tipoUsuario int,usu_estado varchar(1),usu_nombre nvarchar(100));
INSERT dbo.Usuario VALUES(10,5,'A','Autor'),(20,5,'A','Otro Usuario'),(30,1,'A','Admin');
CREATE TABLE dbo.GTCLIENTESSERVICIOS(sec int PRIMARY KEY,idCliente int);
CREATE TABLE dbo.GTCONTACTOS(sec int PRIMARY KEY,idCliente int,nombre nvarchar(100),estado bit);
INSERT dbo.GTCONTACTOS VALUES(101,1,'Maria Perez',1),(102,1,'Carlos Ruiz',1),(201,2,'Ajeno',1);
");
            string mig16 = File.ReadAllText(Path.Combine(project, "db/20261116_016_cliente360_preferencias.sql"));
            string ver17 = File.ReadAllText(Path.Combine(project, "db/20261116_017_cliente360_preferencias_verificar.sql"));
            string rev18 = File.ReadAllText(Path.Combine(project, "db/20261116_018_cliente360_preferencias_revertir_vacio.sql"));

            Sql(mig16); Sql(mig16); Sql(ver17);
            Check(Count("Xperticia360Preferencia") == 0, "Migracion 016 repetible e idempotente");
            Sql(rev18); Sql(rev18);
            Check(Convert.ToInt32(Sql("SELECT COUNT(*) FROM sys.tables WHERE name='Xperticia360Preferencia'")) == 0, "Reversion vacia 018 repetible");
            Sql(mig16);

            HttpSessionState s1 = Session(10, 5), s2 = Session(20, 5);
            DateTime ahora = DateTime.Now.AddMinutes(-10);

            // 1. Preferencia general y de contacto especifico
            DataRow pGen = (DataRow)Call("Registrar", s1, 1, (int?)null, "WHATSAPP", "Lunes a Viernes", "09:00 a 12:00", "Solo mensajes", "Llamada", "Gerente", ahora, (string)null);
            DataRow pCon = (DataRow)Call("Registrar", s1, 1, (int?)101, "CORREO", "Martes y Jueves", "15:00 a 17:00", "Copiar a contabilidad", "Correo", "Maria Perez", ahora, (string)null);
            Check(((DataTable)Call("ListarVigentes", 1)).Rows.Count == 2, "Preferencia general y de contacto especifico conviven vigentes");

            // 2. Sustitucion de horario sin duplicar vigentes
            Call("Registrar", s1, 1, (int?)null, "LLAMADA", "Lunes a Viernes", "14:00 a 17:00", "Llamar tarde", "Llamada", "Gerente", ahora, "Cambio de horario");
            DataTable vig = (DataTable)Call("ListarVigentes", 1);
            Check(vig.Rows.Count == 2 && ((DataTable)Call("ListarHistorial", s1, 1)).Rows.Count == 3,
                "Sustitucion conserva historial y mantiene una sola vigente por alcance");

            // 3. Contacto retirado conserva historial indicando estado
            Sql("UPDATE dbo.GTCONTACTOS SET estado=0 WHERE sec=101;");
            DataTable vigPost = (DataTable)Call("ListarVigentes", 1);
            Check(Convert.ToString(vigPost.Rows[1]["AlcanceNombre"]).Contains("contacto retirado"),
                "Contacto retirado identificado claramente");

            // 4. Retiro autorizado vs usuario sin permiso
            int idGen = Convert.ToInt32(vigPost.Rows[0]["Id"]);
            Reject<UnauthorizedAccessException>(() => Call("Retirar", s2, 1, idGen, "Intento ajeno"), "Usuario sin permiso no puede retirar preferencia ajena");
            Call("Retirar", s1, 1, idGen, "Cliente pidio eliminar restriccion");
            Check(((DataTable)Call("ListarVigentes", 1)).Rows.Count == 1, "Preferencia retirada sale de vigentes");

            // 5. Contacto de otro cliente rechazado
            Reject<UnauthorizedAccessException>(() => Call("Registrar", s1, 1, (int?)201, "CORREO", null, null, null, "Correo", "Ajeno", ahora, (string)null),
                "Contacto de otro cliente rechazado");

            Console.WriteLine("Verificaciones Fase 11 completadas: " + checks);
            return 0;
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine(ex.ToString());
            return 1;
        }
    }
}
