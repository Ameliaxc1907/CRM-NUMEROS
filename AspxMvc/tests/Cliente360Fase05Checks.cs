using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.IO;
using System.Reflection;
using System.Web;
using System.Web.SessionState;

internal static class Cliente360Fase05Checks
{
    private static Type servicio, entrada;
    private static int checks;

    private static object Call(string nombre, params object[] args)
    {
        try { return servicio.GetMethod(nombre, BindingFlags.Static | BindingFlags.NonPublic).Invoke(null, args); }
        catch (TargetInvocationException ex) { throw ex.InnerException; }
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

    private static object Input(int? venta, int? contacto, string canal, string canalOtro, string motivo, string motivoOtro, string titulo, string resumen, string acuerdos, string estado, DateTimeOffset? fecha = null)
    {
        object data = Activator.CreateInstance(entrada);
        var campos = new Dictionary<string, object> {
            { "VentaId", venta }, { "ContactoId", contacto },
            { "Canal", canal }, { "CanalOtro", canalOtro },
            { "Motivo", motivo }, { "MotivoOtro", motivoOtro },
            { "Titulo", titulo }, { "Resumen", resumen },
            { "Acuerdos", acuerdos }, { "Estado", estado },
            { "FechaConversacion", fecha }
        };
        foreach (var campo in campos) entrada.GetProperty(campo.Key).SetValue(data, campo.Value, null);
        return data;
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

            Sql(@"
CREATE TABLE dbo.CLIENTES(codCliente int PRIMARY KEY,estado varchar(1));
INSERT dbo.CLIENTES VALUES(1,'A'),(2,'A');
CREATE TABLE dbo.Usuario(usu_secuencial int PRIMARY KEY,tipoUsuario int,usu_estado varchar(1),usu_nombre nvarchar(100));
INSERT dbo.Usuario VALUES(10,5,'A','Asesor Uno');
CREATE TABLE dbo.USUARIOTIPO(sec int PRIMARY KEY,idTipoUsuario int,descripcion nvarchar(100),estado bit);
INSERT dbo.USUARIOTIPO VALUES(1,5,'Comercial',1);
CREATE TABLE dbo.GTSERVICIOS(idServicio int PRIMARY KEY,descripcion nvarchar(100));
INSERT dbo.GTSERVICIOS VALUES(67,'Devolucion IVA'),(68,'Declaracion Renta');
CREATE TABLE dbo.GTCLIENTESSERVICIOS(sec int PRIMARY KEY,idCliente int,idServicio int,proceso nvarchar(30),estado nvarchar(30));
INSERT dbo.GTCLIENTESSERVICIOS VALUES(101,1,67,'PROC-101','EN PROCESO'),(102,1,68,'PROC-102','FINALIZADO'),(201,2,67,'PROC-201','EN PROCESO');
CREATE TABLE dbo.GTCONTACTOS(sec int PRIMARY KEY,idCliente int,estado bit);
INSERT dbo.GTCONTACTOS VALUES(301,1,1),(302,2,1),(303,1,0);
CREATE TABLE dbo.Tarea(tar_secuencial int PRIMARY KEY,usu_secuencial int,usu_asignado int,tar_estado nvarchar(20));
");
            Sql(File.ReadAllText(Path.Combine(project, "db/20260805_001_xperticia360_atenciones.sql")));
            Sql(File.ReadAllText(Path.Combine(project, "db/20261116_001_cliente360_interacciones.sql")));
            Sql(File.ReadAllText(Path.Combine(project, "db/20261116_004_cliente360_auditoria.sql")));

            HttpSessionState s1 = Session(10, 5);

            // 1. Conversación general sin venta
            Guid opGeneral = Guid.NewGuid();
            DataRow r1 = (DataRow)Call("Registrar", s1, 1,
                Input(null, 301, "WHATSAPP", null, "SEGUIMIENTO_GENERAL", null, "Consulta inicial", "Cliente consulta requisitos generales", "Enviar lista por WhatsApp", "EN_SEGUIMIENTO"),
                opGeneral);
            Check(r1["VentaId"] == DBNull.Value && Convert.ToInt32(r1["ContactoId"]) == 301 && Convert.ToString(r1["AreaRegistro"]) == "Comercial",
                "Conversacion general sin venta registrada con contacto y area del servidor");

            // 2. Doble clic / reintento con mismo OperacionId no duplica
            int antesDobleClic = Count("Xperticia360Interaccion");
            DataRow r1Dup = (DataRow)Call("Registrar", s1, 1,
                Input(null, 301, "WHATSAPP", null, "SEGUIMIENTO_GENERAL", null, "Consulta inicial", "Cliente consulta requisitos generales", "Enviar lista por WhatsApp", "EN_SEGUIMIENTO"),
                opGeneral);
            Check(Count("Xperticia360Interaccion") == antesDobleClic && Convert.ToInt32(r1Dup["AtencionId"]) == Convert.ToInt32(r1["AtencionId"]),
                "Doble clic / reintento con mismo OperacionId devuelve el mismo registro sin duplicar");

            // 3. Cliente con dos ventas (incluyendo venta finalizada) sin cruces
            DataRow rVenta1 = (DataRow)Call("Registrar", s1, 1,
                Input(101, null, "LLAMADA", null, "SERVICIO_TRAMITE", null, "Avance PROC-101", "Revision de documentos IVA", null, "RESUELTO"),
                Guid.NewGuid());
            DataRow rVenta2 = (DataRow)Call("Registrar", s1, 1,
                Input(102, null, "CORREO", null, "ENTREGA_INFORMACION", null, "Entrega final PROC-102", "Se envia respaldo de venta finalizada", null, "RESUELTO"),
                Guid.NewGuid());
            Check(Convert.ToInt32(rVenta1["VentaId"]) == 101 && Convert.ToInt32(rVenta2["VentaId"]) == 102 && Count("Xperticia360Interaccion") == 3,
                "Cliente con dos ventas (activa y finalizada) registra cada interaccion con su venta exacta");

            // 4. Catálogo "Otro" con detalle obligatorio
            DataRow rOtro = (DataRow)Call("Registrar", s1, 1,
                Input(null, null, "OTRO", "Telegram", "OTRO", "Consulta de tarifa", "Canal y motivo Otro", "Detalle valido", null, "RESUELTO"),
                Guid.NewGuid());
            Check(Convert.ToString(rOtro["CanalOtro"]) == "Telegram" && Convert.ToString(rOtro["MotivoOtro"]) == "Consulta de tarifa",
                "Catalogo Otro acepta detalle requerido");

            // 5. Rechazos obligatorios sin escribir datos
            int totalAntesRechazos = Count("Xperticia360Interaccion");
            Reject<UnauthorizedAccessException>(() => Call("Registrar", s1, 1,
                Input(201, null, "LLAMADA", null, "COBRANZA", null, "Venta ajena", "Intento de cruce", null, "RESUELTO"), Guid.NewGuid()),
                "Venta de otro cliente rechazada");
            Reject<UnauthorizedAccessException>(() => Call("Registrar", s1, 1,
                Input(null, 302, "LLAMADA", null, "COBRANZA", null, "Contacto ajeno", "Intento de cruce", null, "RESUELTO"), Guid.NewGuid()),
                "Contacto de otro cliente rechazado");
            Reject<UnauthorizedAccessException>(() => Call("Registrar", s1, 1,
                Input(null, 303, "LLAMADA", null, "COBRANZA", null, "Contacto inactivo", "Contacto desactivado", null, "RESUELTO"), Guid.NewGuid()),
                "Contacto inactivo rechazado");
            Reject<InvalidOperationException>(() => Call("Registrar", s1, 1,
                Input(null, null, "LLAMADA", null, "COBRANZA", null, "Seguimiento sin acuerdo", "Falta acuerdo", null, "EN_SEGUIMIENTO"), Guid.NewGuid()),
                "Seguimiento sin acuerdo rechazado");
            Reject<InvalidOperationException>(() => Call("Registrar", s1, 1,
                Input(null, null, "LLAMADA", null, "COBRANZA", null, "Fecha futura", "Conversacion futura", null, "RESUELTO", DateTimeOffset.UtcNow.AddDays(1)), Guid.NewGuid()),
                "Fecha de conversacion futura rechazada");
            Check(Count("Xperticia360Interaccion") == totalAntesRechazos,
                "Ningun caso invalido escribio registros en BD");

            // 6. Verificar controles de Fase 05 en Xperticia360.aspx y Xperticia360.aspx.cs
            string aspx = File.ReadAllText(Path.Combine(project, "GestionTributaria/Xperticia360.aspx"));
            string cs = File.ReadAllText(Path.Combine(project, "GestionTributaria/Xperticia360.aspx.cs"));
            Check(aspx.Contains("hfOperacionId") && aspx.Contains("rblContextoInteraccion") && aspx.Contains("ddlVentaInteraccion")
                && aspx.Contains("ddlContactoInteraccion") && aspx.Contains("ddlCanalInteraccion") && aspx.Contains("ddlMotivoInteraccion")
                && aspx.Contains("txtFechaConversacion") && aspx.Contains("txtTituloInteraccion") && aspx.Contains("txtAcuerdosInteraccion")
                && aspx.Contains("x360PrepararGuardado"),
                "Controles estructurados e idempotencia presentes en Xperticia360.aspx");
            Check(cs.Contains("Cliente360InteraccionesService.Registrar") && !cs.Contains("INSERT INTO Xperticia360Atencion"),
                "Xperticia360.aspx.cs delega el guardado exclusivamente a Cliente360InteraccionesService.Registrar");

            Console.WriteLine("Verificaciones Fase 05 completadas: " + checks);
            return 0;
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine(ex.ToString());
            return 1;
        }
    }
}
