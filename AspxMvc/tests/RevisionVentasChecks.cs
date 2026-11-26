// Ejecutar contra una base LocalDB desechable con el esquema de pruebas.
// No utiliza la configuración ni los datos del sistema publicado.
using System;
using System.Data;
using System.Data.SqlClient;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Web;
using System.Web.SessionState;
using System.Web.UI;
using System.Web.UI.WebControls;
using AspxMvc.Datos;
using MailKit;
using System.Collections.Generic;
using System.Runtime.Remoting.Messaging;
using System.Runtime.Remoting.Proxies;

internal sealed class MailInterfaceProxy<T> : RealProxy where T : class
{
    private readonly Func<IMethodCallMessage, object> handler;
    internal MailInterfaceProxy(Func<IMethodCallMessage, object> handler) : base(typeof(T)) { this.handler = handler; }
    internal T Value { get { return (T)GetTransparentProxy(); } }
    public override IMessage Invoke(IMessage message)
    {
        var call = (IMethodCallMessage)message;
        try { return new ReturnMessage(handler(call), null, 0, call.LogicalCallContext, call); }
        catch (Exception ex) { return new ReturnMessage(ex, call); }
    }
}

public sealed class RevisionChecksRunner : MarshalByRefObject
{
    public int Run(string connection, string projectRoot) { return RevisionVentasChecks.Main(new[] { connection, projectRoot }); }
    public int RunCoordinador(string connection, string projectRoot) { return RevisionVentasChecks.Main(new[] { connection, projectRoot, "COORDINADOR" }); }
    public int RunFormasPago(string connection, string projectRoot) { return RevisionVentasChecks.Main(new[] { connection, projectRoot, "FORMAS_PAGO" }); }
    public int RunDatosElectronicos(string connection, string projectRoot) { return RevisionVentasChecks.Main(new[] { connection, projectRoot, "DATOS_ELECTRONICOS" }); }
    public int RunConfiguracionIncompleta(string connection, string projectRoot) { return RevisionVentasChecks.Main(new[] { connection, projectRoot, "CONFIGURACION_INCOMPLETA" }); }
    public int RunCliente360(string connection, string projectRoot) { return Cliente360Checks.Run(connection, projectRoot); }
}

internal static class RevisionVentasChecks
{
    private static int checks;
    private static readonly Assembly App = typeof(DB_9AE444_facturacionAvEntities).Assembly;
    private static string Connection;
    private static object Call(string type, string method, params object[] args)
    {
        try { return App.GetType(type, true).GetMethods(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic)
            .Single(m => m.Name == method && m.GetParameters().Length == args.Length).Invoke(null, args); }
        catch (TargetInvocationException ex) { throw ex.InnerException; }
    }
    private static void Check(bool value, string name)
    {
        if (!value) throw new Exception("FAIL: " + name);
        checks++; Console.WriteLine("PASS: " + name);
    }
    private static void Sql(string text)
    {
        using (var db = new SqlConnection(Connection))
        using (var command = new SqlCommand(text, db)) { db.Open(); command.ExecuteNonQuery(); }
    }
    private static object Value(string text)
    {
        using (var db = new SqlConnection(Connection))
        using (var command = new SqlCommand(text, db)) { db.Open(); return command.ExecuteScalar(); }
    }
    private static object Property(object value, string name) { return value.GetType().GetProperty(name).GetValue(value, null); }
    private static object CallPage(object page, string method, params object[] args)
    {
        typeof(System.Web.UI.Page).GetMethod("SetIntrinsics", BindingFlags.Instance | BindingFlags.NonPublic,
            null, new[] { typeof(HttpContext) }, null).Invoke(page, new object[] { HttpContext.Current });
        return page.GetType().GetMethod(method, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic).Invoke(page, args);
    }
    private static void Field(object page, string name, object value)
    { page.GetType().GetField(name, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance).SetValue(page, value); }
    private static void BorradorDeclaracionChecks()
    {
        using (var db = new DB_9AE444_facturacionAvEntities())
        using (var tx = db.Database.BeginTransaction())
        {
            db.Database.ExecuteSqlCommand(@"INSERT GTCLIENTESSERVICIOS(sec,estado,EsVentaDevoluciones) VALUES
                (901,'PROCESADO',0),(902,'COORDINADORC',0),(903,'PROCESADO',1),
                (904,'COTIZACION',0),(905,'INCOMPLETA',0),(906,'PROCESADO',0),(907,'PROCESADO',0);");
            const string flujo = "AspxMvc.VentasFlujoService";
            const string iniciar = "IniciarBorradorDeclaracion";
            Call(flujo, iniciar, db, 901, "DECLARACION IVA");
            Call(flujo, iniciar, db, 902, "Declaración Renta");
            Call(flujo, iniciar, db, 903, "DECLARACION RENTA");
            Call(flujo, iniciar, db, 904, "DECLARACION IVA");
            Call(flujo, iniciar, db, 905, "DECLARACION IVA");
            Call(flujo, iniciar, db, 906, "ASESORIA TRIBUTARIA");

            var pendientes = db.Database.SqlQuery<int>(@"SELECT sec FROM GTCLIENTESSERVICIOS
                WHERE EstadoBorradorDeclaracion='PENDIENTE_BORRADOR' ORDER BY sec").ToArray();
            Check(pendientes.SequenceEqual(new[] { 901, 902 }),
                "El borrador se inicia solo para IVA y Renta en ventas normales confirmadas");

            db.Database.ExecuteSqlCommand(@"UPDATE GTCLIENTESSERVICIOS SET EstadoBorradorDeclaracion='EN_REVISION' WHERE sec=901;
                UPDATE GTCLIENTESSERVICIOS SET estado='PROCESADO' WHERE sec=905;");
            Call(flujo, iniciar, db, 901, "DECLARACION IVA");
            Call(flujo, iniciar, db, 905, "DECLARACION IVA");
            Check(db.Database.SqlQuery<string>(@"SELECT EstadoBorradorDeclaracion FROM GTCLIENTESSERVICIOS
                WHERE sec IN (901,905) ORDER BY sec").SequenceEqual(new[] { "EN_REVISION", "PENDIENTE_BORRADOR" }),
                "El reintento conserva el estado y una venta incompleta se habilita al confirmarse");
            tx.Rollback();
        }
    }

    private static void ConfiguracionIncompletaChecks(string revision)
    {
        var panel = new Panel();
        var fuentes = new TextBox { ID = "txtDeclaracionRentaFuentes", Text = "3" };
        var exoneraciones = new DropDownList { ID = "ddlDeclaracionRentaExoneraciones" };
        exoneraciones.Items.Add("NO");
        exoneraciones.Items.Add("SI");
        exoneraciones.SelectedValue = "SI";
        panel.Controls.Add(fuentes);
        panel.Controls.Add(exoneraciones);
        panel.Controls.Add(new TextBox { ID = "txtOtroServicio", Visible = false, Text = "4" });

        var campos = new Dictionary<string, string>();
        Call("AspxMvc.GestionTributaria.FormularioVentaCampos", "CapturarConfiguracion", campos, new Control[] { panel });
        using (var db = new DB_9AE444_facturacionAvEntities())
        using (var tx = db.Database.BeginTransaction())
        {
            Check(((Dictionary<string, string>)Call(revision, "LeerConfiguracion", db, 1)).Count == 0,
                "Venta anterior sin configuración abre con valores predeterminados");
            Call(revision, "GuardarConfiguracion", db, 1, campos);
            fuentes.Text = "1";
            exoneraciones.SelectedValue = "NO";
            var guardados = (Dictionary<string, string>)Call(revision, "LeerConfiguracion", db, 1);
            Call("AspxMvc.GestionTributaria.FormularioVentaCampos", "RestaurarConfiguracion", guardados, new Control[] { panel });
            Check(fuentes.Text == "3" && exoneraciones.SelectedValue == "SI" && guardados.Count == 2,
                "Se recuperan las fuentes y las exoneraciones sin datos de otros servicios");

            db.Database.ExecuteSqlCommand("INSERT GTSERVICIODEVREQ(idClientesServicios,idDevolucionRequisitos,estado) VALUES(1,1,1),(1,2,0),(1,1,0);");
            var requisitos = (Dictionary<int, bool>)Call(revision, "RequisitosGuardados", db, 1);
            Check(requisitos.Count == 2 && !requisitos[1] && !requisitos[2] && !requisitos.ContainsKey(3),
                "La última respuesta prevalece y un requisito pendiente conserva la ausencia de respuesta");
            tx.Rollback();
        }

        using (var db = new DB_9AE444_facturacionAvEntities())
        using (var tx = db.Database.BeginTransaction())
        {
            db.Database.ExecuteSqlCommand("ALTER TABLE dbo.GTCLIENTESSERVICIOS DROP COLUMN ConfiguracionServicio");
            var sinCampos = new Dictionary<string, string>();
            Check(((Dictionary<string, string>)Call(revision, "LeerConfiguracion", db, 1)).Count == 0,
                "La venta puede abrirse mientras la base aún no tiene la columna de configuración");
            Call(revision, "GuardarConfiguracion", db, 1, sinCampos);
            bool migracionRequerida = false;
            try { Call(revision, "GuardarConfiguracion", db, 1, campos); }
            catch (InvalidOperationException ex) { migracionRequerida = ex.Message.Contains("20261123_001"); }
            Check(migracionRequerida, "Una base desactualizada identifica la migración requerida al guardar campos");
            tx.Rollback();
        }
    }

    private static void EnvioBorradorDeclaracionChecks()
    {
        Sql(@"INSERT GTSERVICIOS(idServicio,descripcion) VALUES(57,'DECLARACION IVA'),(58,'DECLARACION RENTA');
            INSERT Usuario(usu_secuencial,usu_nombre,usu_estado,tipoUsuario)
            VALUES(21,'Analista','A',4),(22,'Vendedor','A',3),(23,'Otro vendedor','A',3);
            INSERT VENDEDOR(sec,idUsuario) VALUES(24,22);
            INSERT GTCLIENTESSERVICIOS(sec,idCliente,idServicio,estado,estadoProceso,EsVentaDevoluciones,
                        EstadoBorradorDeclaracion,idVendedor1,asignacionUsuario,anio,mes,anioHasta,mesHasta)
            VALUES(901,1,57,'PROCESADO',2,0,'PENDIENTE_BORRADOR',24,21,'2025','12','2026','1'),
                  (902,1,58,'PROCESADO',2,0,'PENDIENTE_BORRADOR',22,21,'2025',NULL,NULL,NULL);");

        const string servicio = "AspxMvc.GestionTributaria.BorradoresDeclaracion";
        byte[] pdf = System.Text.Encoding.ASCII.GetBytes("%PDF-1.5");
        Action<int, int, int, byte[]> enviar = (venta, usuario, periodo, contenido) =>
            Call(servicio, "Enviar", venta, usuario, periodo, 0, "borrador.pdf", contenido);
        Check(FallaBorrador(() => enviar(901, 23, 202512, pdf))
            && FallaBorrador(() => enviar(901, 21, 202602, pdf))
            && FallaBorrador(() => enviar(901, 21, 202512, new byte[] { 1, 2 })),
            "El envío rechaza al usuario ajeno, al período fuera de la venta y al archivo inválido");

        enviar(901, 21, 202512, pdf);
        Check(FallaBorrador(() => enviar(901, 21, 202512, pdf)), "El primer borrador del mismo período no se duplica");
        var vista = Call(servicio, "Consultar", 901, 21, true);
        var periodos = (Array)vista.GetType().GetField("Periodos").GetValue(vista);
        Check(periodos.Cast<object>().Where(p => (bool)Property(p, "AdmiteEnvio"))
            .Select(p => (int)Property(p, "Codigo")).SequenceEqual(new[] { 202601 }),
            "Se conserva el segundo período pendiente de IVA");
        enviar(901, 21, 202601, pdf);

        Sql("ALTER TABLE Mensajes ADD CONSTRAINT CK_PruebaAvisoBorrador CHECK (idServicio <> 902);");
        bool avisoRechazado = false;
        try { enviar(902, 21, 202500, pdf); }
        catch (System.Data.Entity.Infrastructure.DbUpdateException) { avisoRechazado = true; }
        finally { Sql("ALTER TABLE Mensajes DROP CONSTRAINT CK_PruebaAvisoBorrador;"); }
        Check(avisoRechazado && (int)Value("SELECT COUNT(*) FROM dbo.VentaDeclaracionBorrador WHERE VentaId=902") == 0
            && (string)Value("SELECT EstadoBorradorDeclaracion FROM GTCLIENTESSERVICIOS WHERE sec=902") == "PENDIENTE_BORRADOR",
            "Si falla el aviso, se revierten el PDF y el cambio de estado");
        enviar(902, 21, 202500, pdf);

        int documento = (int)Value("SELECT Id FROM dbo.VentaDeclaracionBorrador WHERE VentaId=901 AND Periodo=202512");
        Check(((byte[])Call(servicio, "Descargar", 901, documento, 22)).SequenceEqual(pdf)
            && Call(servicio, "Descargar", 901, documento, 23) == null
            && Call(servicio, "Descargar", 902, documento, 22) == null,
            "La descarga devuelve el PDF íntegro únicamente a usuarios autorizados para esa venta");
        Check((int)Value(@"SELECT COUNT(*) FROM Mensajes WHERE DestinatarioID=22
                AND estado='BORRADOR_DECLARACION_ENVIADO' AND idServicio IN (901,902)") == 3
            && (int)Value(@"SELECT COUNT(*) FROM GTCLIENTESSERVICIOS
                WHERE sec IN (901,902) AND EstadoBorradorDeclaracion='EN_REVISION'") == 2,
            "Cada PDF enviado deja un aviso al vendedor y la venta pasa a revisión");
    }

    private static void RespuestasBorradorDeclaracionChecks()
    {
        const string servicio = "AspxMvc.GestionTributaria.BorradoresDeclaracion";
        byte[] pdfCorregido = System.Text.Encoding.ASCII.GetBytes("%PDF-1.7");
        int original = (int)Value("SELECT Id FROM dbo.VentaDeclaracionBorrador WHERE VentaId=901 AND Periodo=202512");
        int otroPeriodo = (int)Value("SELECT Id FROM dbo.VentaDeclaracionBorrador WHERE VentaId=901 AND Periodo=202601");
        Action<int, int, int, string, string, DateTime?> responder = (usuario, documento, anterior, estado, motivo, fecha) =>
            Call(servicio, "RegistrarRespuesta", 901, usuario, documento, anterior, estado, motivo, fecha);

        Check(FallaBorrador(() => responder(23, original, 0, "AUTORIZADA", null, null))
            && FallaBorrador(() => responder(22, original, 0, "EN_CORRECCION", " ", null))
            && FallaBorrador(() => responder(22, original, 0, "APLAZADA", null, null))
            && FallaBorrador(() => Call(servicio, "Enviar", 901, 21, 202512, original, "corregido.pdf", pdfCorregido)),
            "Solo el vendedor responsable puede responder y Análisis requiere observaciones antes de corregir");

        responder(22, original, 0, "EN_CORRECCION", "Incluir ingresos adicionales", null);
        Check((string)Value("SELECT EstadoBorradorDeclaracion FROM GTCLIENTESSERVICIOS WHERE sec=901") == "EN_CORRECCION"
            && (int)Value("SELECT COUNT(*) FROM Mensajes WHERE idServicio=901 AND DestinatarioID=21 AND estado='BORRADOR_RESPUESTA_CLIENTE'") == 1,
            "La observación cambia el estado y avisa al analista asignado");

        Call(servicio, "Enviar", 901, 21, 202512, original, "corregido.pdf", pdfCorregido);
        int corregido = (int)Value("SELECT Id FROM dbo.VentaDeclaracionBorrador WHERE VentaId=901 AND Periodo=202512 AND Version=2");
        Check(FallaBorrador(() => responder(22, original, 0, "AUTORIZADA", null, null))
            && FallaBorrador(() => Call(servicio, "Enviar", 901, 21, 202512, original, "corregido.pdf", pdfCorregido))
            && Call(servicio, "Descargar", 901, original, 22) != null
            && (string)Value("SELECT Motivo FROM dbo.VentaDeclaracionRespuesta WHERE BorradorId=" + original) == "Incluir ingresos adicionales",
            "La corrección conserva la versión y observaciones anteriores y rechaza acciones sobre una versión obsoleta");

        DateTime fechaPrevista = new DateTime(2026, 12, 15);
        responder(22, corregido, 0, "APLAZADA", "El cliente pidió esperar para pagar", fechaPrevista);
        int aplazamiento = (int)Value("SELECT Id FROM dbo.VentaDeclaracionRespuesta WHERE BorradorId=" + corregido);
        responder(22, otroPeriodo, 0, "AUTORIZADA", null, null);
        Check(FallaBorrador(() => responder(22, corregido, 0, "AUTORIZADA", null, null))
            && (string)Value("SELECT EstadoBorradorDeclaracion FROM GTCLIENTESSERVICIOS WHERE sec=901") == "APLAZADA"
            && (DateTime)Value("SELECT FechaPrevista FROM dbo.VentaDeclaracionRespuesta WHERE Id=" + aplazamiento) == fechaPrevista,
            "El aplazamiento registra motivo y fecha y exige una autorización posterior para ese período");

        responder(22, corregido, aplazamiento, "AUTORIZADA", null, null);
        Check((string)Value("SELECT EstadoBorradorDeclaracion FROM GTCLIENTESSERVICIOS WHERE sec=901") == "AUTORIZADA"
            && (int)Value("SELECT COUNT(*) FROM dbo.VentaDeclaracionRespuesta WHERE BorradorId=" + corregido) == 2
            && FallaBorrador(() => responder(22, corregido, aplazamiento, "AUTORIZADA", null, null)),
            "La venta se autoriza al completar todos sus períodos y se conserva el historial de respuestas");

        Sql("UPDATE GTCLIENTESSERVICIOS SET asignacionUsuario=NULL WHERE sec=902;");
        int renta = (int)Value("SELECT Id FROM dbo.VentaDeclaracionBorrador WHERE VentaId=902");
        Call(servicio, "RegistrarRespuesta", 902, 22, renta, 0, "EN_CORRECCION", "Revisar ingresos", null);
        Check((int)Value("SELECT COUNT(*) FROM Mensajes WHERE idServicio=902 AND DestinatarioID=21 AND estado='BORRADOR_RESPUESTA_CLIENTE'") == 1,
            "Al faltar un analista asignado, el autor del borrador de Renta recibe la observación");
    }

    private static bool FallaBorrador(Action accion)
    {
        try { accion(); return false; }
        catch (InvalidOperationException) { return true; }
    }

    private static void CatalogoDevolucionesIncompletasChecks()
    {
        Sql(@"UPDATE GTSERVICIOS SET linea='TRIBUTARIA' WHERE idServicio IN (54,60);
              INSERT GTSERVICIOS(idServicio,descripcion,linea) VALUES
              (61,'Tercera edad','TRIBUTARIA'),(66,'Devolución 66','TRIBUTARIA'),(67,'Devolución 67','TRIBUTARIA'),
              (68,'Devolución 68','TRIBUTARIA'),(69,'Devolución 69','TRIBUTARIA');");
        Context("COMERCIAL", 1, 1, "");
        var esperados = new[] { 60, 61, 66, 67, 68, 69 };
        var venta = new AspxMvc.GTVENTAS();
        var edicion = new AspxMvc.GestionTributaria.GTVENTASEDICION();
        var estado = (StateBag)typeof(Page).GetProperty("ViewState", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(venta, null);
        estado["DevolucionIncompletaEditada"] = true;
        foreach (var pagina in new Page[] { venta, edicion })
        {
            var linea = new DropDownList { Enabled = false };
            linea.Items.Add("TRIBUTARIA");
            var servicios = new DropDownList();
            Field(pagina, "ddlServicioLinea", linea);
            Field(pagina, "ddlServicios", servicios);
            if (pagina == venta)
            {
                Field(venta, "lblIdVenta", new Label { Text = "1" });
                Field(venta, "lblIdServicio", new Label { Text = "60" });
            }
            CallPage(pagina, "cargaServicios");
            Check(servicios.Items.Cast<ListItem>().Skip(1).Select(i => int.Parse(i.Value)).OrderBy(i => i).SequenceEqual(esperados),
                pagina.GetType().Name + " conserva el catálogo de seis devoluciones sin incluir otros servicios tributarios");
            Check(esperados.All(id =>
            {
                servicios.SelectedValue = id.ToString();
                return (bool)CallPage(pagina, "UsaInstitucionSri") && !(bool)CallPage(pagina, "RequiereSeleccionInstitucion");
            }), pagina.GetType().Name + " asigna SRI y omite la selección en los seis tipos de devolución");
        }
        var condiciones = new DropDownList();
        condiciones.Items.Add(new ListItem("Sin anticipo", "3"));
        Field(edicion, "ddlCondiciones", condiciones);
        Field(edicion, "txtAnticipo", new TextBox { Text = "0" });
        var borrador = new GTCLIENTESSERVICIOS { sec = 1, institucion = "IESS Patronal" };
        CallPage(edicion, "GuardarDatosPagoEdicion", borrador);
        Check(borrador.institucion == "Servicio de Rentas Internas (SRI)",
            "Al guardar el borrador se reemplaza la institución anterior por el valor de SRI");
    }
    private static void BillingControls()
    {
        var page = new AspxMvc.GTVENTAS();
        var services = new System.Web.UI.WebControls.DropDownList();
        services.Items.Add(new System.Web.UI.WebControls.ListItem("FACTURACION ELECTRONICA", "54"));
        services.Items.Add(new System.Web.UI.WebControls.ListItem("FIRMA ELECTRONICA", "55"));
        services.Items.Add(new System.Web.UI.WebControls.ListItem("OTRO SERVICIO", "0"));
        Field(page, "ddlServicios", services);
        var sri = new System.Web.UI.HtmlControls.HtmlGenericControl("div");
        var municipality = new System.Web.UI.HtmlControls.HtmlGenericControl("div");
        var invoices = new System.Web.UI.WebControls.Panel();
        var expiry = new System.Web.UI.WebControls.Panel();
        var title = new System.Web.UI.HtmlControls.HtmlGenericControl("label");
        var heading = new System.Web.UI.HtmlControls.HtmlGenericControl("span");
        var date = new System.Web.UI.WebControls.TextBox();
        var count = new System.Web.UI.WebControls.TextBox { Text = "37" };
        Field(page, "pnlFechaDeclaracionSRI", sri); Field(page, "pnlFechaDeclaracionMunicipio", municipality);
        Field(page, "pnlFacturasEmitir", invoices); Field(page, "pnlVencimientoServicio", expiry);
        Field(page, "lblDetalleTitle", title); Field(page, "txtVencimientoServicio", date); Field(page, "txtFacturasEmitir", count);
        Field(page, "lblTituloDetalleRevision", heading);
        Field(page, "divEspecificaciones", new System.Web.UI.HtmlControls.HtmlGenericControl("div"));
        Field(page, "divDetalleFacturacion", new System.Web.UI.HtmlControls.HtmlGenericControl("div"));
        var detail = new System.Web.UI.WebControls.TextBox();
        var specifications = new System.Web.UI.WebControls.TextBox();
        Field(page, "txtDetalle", detail); Field(page, "txtEspecificaciones", specifications);
        var providers = new System.Web.UI.WebControls.DropDownList();
        foreach (string provider in new[] { "Seleccione", "Facturador SRI", "Efact", "iConta", "Contifico", "Perseo", "Fenix" }) providers.Items.Add(provider);
        Field(page, "ddlProveedorFacturacionElectronica", providers);
        Field(page, "txtFechaVenta", new Telerik.Web.UI.RadDatePicker { SelectedDate = new DateTime(2026,10,5) });
        var duration = new System.Web.UI.WebControls.DropDownList(); duration.Items.Add("7 días"); Field(page, "ddlCotParam1", duration);
        var update = page.GetType().GetMethod("ActualizarCamposRevision", BindingFlags.Instance | BindingFlags.NonPublic);
        update.Invoke(page, null);
        Check(!sri.Visible && !municipality.Visible, "Facturación oculta ambas fechas de declaración");
        Check(invoices.Visible && title.InnerText == "Detalle:" && heading.InnerText == "Detalle", "Facturación muestra cantidad y ambos títulos Detalle");
        Check(specifications.Text == "Emisión de factura" && detail.Text == "",
            "Facturación propone Emisión de factura en Especificaciones del caso y deja libre Detalle");
        specifications.Text = "Indicaciones del cliente"; detail.Text = "Emisión de factura";
        update.Invoke(page, null);
        Check(specifications.Text == "Indicaciones del cliente" && detail.Text == "",
            "Actualizar el formulario retira el texto automático anterior sin sobrescribir especificaciones escritas");
        detail.Text = "Detalle manual"; update.Invoke(page, null);
        Check(detail.Text == "Detalle manual" && specifications.Text == "Indicaciones del cliente",
            "Facturación conserva el detalle y las especificaciones ingresados manualmente");
        Check(date.Text == "2026-10-20", "Venta propone vencimiento automático editable");
        date.Text = "2026-11-01"; update.Invoke(page, null);
        Check(date.Text == "2026-11-01", "El formulario conserva el vencimiento manual");
        var datosElectronicos = new AspxMvc.GestionTributaria.VentaElectronicaDatos();
        Field(datosElectronicos,"facturasJson",new System.Web.UI.WebControls.HiddenField { Value="[{},{},{},{},{}]" });
        Field(page,"datosElectronicos",datosElectronicos);
        Check(Convert.ToInt32(page.GetType().GetMethod("LeerFacturasRevision",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(page,null))==5 && count.Text=="5",
            "El servidor cuenta cinco registros y sustituye la cantidad manual por cinco facturas");
        services.SelectedValue = "55"; date.Text = ""; update.Invoke(page, null);
        Check(!invoices.Visible && sri.Visible && municipality.Visible && expiry.Visible, "Cantidad exclusiva de facturación; firma conserva sus campos");
        Check(date.Text == "2026-10-12", "Formulario de firma utiliza la duración seleccionada");
        services.SelectedValue = "0"; update.Invoke(page, null);
        Check(!invoices.Visible && !expiry.Visible && title.InnerText == "Detalle del Servicio:", "Otros servicios conservan su presentación");
        Sql("INSERT GTSERVICIOS(idServicio,descripcion) VALUES(151,'PAQUETE DE FACTURACION');");
        services.Items.Add(new System.Web.UI.WebControls.ListItem("PAQUETE DE FACTURACION","151"));
        services.SelectedValue="151";
        Field(page,"txtValorSolicitar",new System.Web.UI.WebControls.TextBox { Text="10" });
        Field(page,"txtExtra",new System.Web.UI.WebControls.TextBox { Text="2" });
        Field(page,"txtDescuento",new System.Web.UI.WebControls.TextBox { Text="10" });
        decimal basePaquete=(decimal)page.GetType().GetMethod("ObtenerBaseImponibleConDescuento",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(page,null);
        Check(basePaquete==10.80m,"La recarga aplica cargo extra y descuento con el cálculo existente");
        Field(page,"pnlConfiguracionEfact",new System.Web.UI.WebControls.Panel());
        Field(page,"lblTotal",new System.Web.UI.WebControls.Label { Text="12.42" });
        Field(page,"lblValorIva",new System.Web.UI.WebControls.Label { Text="1.62" });
        var subtotalRecarga=new System.Web.UI.WebControls.Label();
        var ivaRecarga=new System.Web.UI.WebControls.Label();
        var totalRecarga=new System.Web.UI.WebControls.Label();
        Field(page,"lblEfactSubtotal",subtotalRecarga);Field(page,"lblEfactIva",ivaRecarga);Field(page,"lblEfactTotal",totalRecarga);
        update.Invoke(page,null);
        Check(subtotalRecarga.Text=="USD $10.80" && ivaRecarga.Text=="USD $1.62" && totalRecarga.Text=="USD $12.42",
            "Documentos de la recarga muestra subtotal, IVA y total finales con descuento y cargo extra");
    }
    private static HttpContext Context(string module, int user, int profile, string query)
    {
        var context = new HttpContext(new HttpRequest("", "http://localhost/GestionTributaria/test.aspx", query), new HttpResponse(new StringWriter()));
        var session = new HttpSessionStateContainer("revision-test", new SessionStateItemCollection(), new HttpStaticObjectsCollection(), 30, true, HttpCookieMode.UseCookies, SessionStateMode.InProc, false);
        session["modulo"] = module; session["userId"] = user; session["tipouser"] = profile; session["userName"] = "Prueba";
        SessionStateUtility.AddHttpSessionStateToContext(context, session);
        HttpContext.Current = context;
        return context;
    }
    public static int Main(string[] args)
    {
        try
        {
            Connection = args[0];
            var connection = new SqlConnectionStringBuilder(Connection);
            if (connection.DataSource != @"(localdb)\MSSQLLocalDB" || !System.Text.RegularExpressions.Regex.IsMatch(connection.InitialCatalog, @"^CRM_Revision_Checks_[0-9a-f]{32}$"))
                throw new InvalidOperationException("Las pruebas requieren una base LocalDB desechable y exclusiva de esta ejecución.");
            string revision = "AspxMvc.GestionTributaria.VentaRevisionService";
            DateTime sale = new DateTime(2026, 10, 5);
            Check((DateTime)Call(revision, "VencimientoPredeterminado", sale, "FACTURACION ELECTRONICA", "") == sale.AddDays(15), "Facturación: plazo de 15 días");
            Check((DateTime)Call(revision, "VencimientoPredeterminado", sale, "FIRMA ELECTRONICA", "7 días") == sale.AddDays(7), "Firma: vigencia de 7 días");
            Check((DateTime)Call(revision, "VencimientoPredeterminado", sale, "FIRMA ELECTRONICA", "Servicio de firma con vigencia de 2 años") == sale.AddYears(2), "Firma: vigencia contratada de 2 años");
            Check((DateTime)Call(revision, "VencimientoPredeterminado", sale, "FIRMA ELECTRONICA", "") == sale.AddDays(15), "Firma sin duración: alternativa de 15 días");
            Check((string)Call(revision, "DetallePeriodo", "2024", "9", "2025", "SEPTIEMBRE") == "Desde septiembre 2024 hasta septiembre 2025", "Detalle con período desde/hasta");
            Check((string)Call(revision, "RequisitoDevolucion", "Copia cédula identida") == "Cédula de identidad", "Corrección del requisito de cédula también al editar");
            Check((string)Call(revision, "RequisitoDevolucion", "Copia de papeleta de votación") == "Papeleta de votación", "Requisito de votación sin Copia");
            Sql(@"INSERT CLIENTES(codCliente,nombreRazonSocial,numeroIdentificacion,estado,tipo_cliente,codigo) VALUES(1,'Cliente Prueba','0000000000','A','1','TEST');
                INSERT GTSERVICIOS(idServicio,descripcion) VALUES(60,'DEVOLUCION IVA DISCAPACITADOS'),(54,'FACTURACION ELECTRONICA'),(55,'FIRMA ELECTRONICA');
                INSERT Usuario(usu_secuencial,usu_nombre,usu_estado,tipoUsuario) VALUES(1,'Prueba Admin','A',1),(2,'Prueba Servicio','A',5);
                INSERT MENU(id,url) VALUES(42,'~/GestionTributaria/HistorialDevueltas.aspx');
                INSERT PERFILES(idPerfil,idMenu) VALUES(5,42);
                INSERT GTCLIENTESSERVICIOS(sec,idCliente,idServicio,proceso,estado,estadoProceso,valorReclamo,anio,mes,anioHasta,mesHasta,condicionesPago,estadoEliminado,EsVentaDevoluciones,FechaVenta,asignacionUsuario)
                VALUES(1,1,60,'PRUEBA-1','COORDINADORC',2,2000,'2024','9','2025','9','1','NO',1,'20261005',2),
                      (2,1,60,'PRUEBA-2','COORDINADORC',2,2000,'2024','9','2025','9','2','NO',1,'20261005',NULL),
                      (3,1,60,'PRUEBA-3','COORDINADORC',2,2000,'2024','9','2025','9','3','NO',1,'20261005',NULL),
                      (4,1,60,'PRUEBA-4','PROCESADO',2,900,'2024','9','2025','9','1','NO',0,'20261005',NULL),
                      (5,1,55,'PRUEBA-5','PROCESADO',10,0,'','','','','1','NO',0,'20261005',2);");
            ConfiguracionIncompletaChecks(revision);
            if (args.Length > 2 && args[2] == "CONFIGURACION_INCOMPLETA")
            {
                BorradorDeclaracionChecks();
                EnvioBorradorDeclaracionChecks();
                RespuestasBorradorDeclaracionChecks();
                CatalogoDevolucionesIncompletasChecks();
                Console.WriteLine("COMPLETADO: " + checks + " comprobaciones en LocalDB aislada.");
                return 0;
            }
            if (args.Length > 2 && args[2] == "FORMAS_PAGO")
            {
                Sql("INSERT Usuario(usu_secuencial,usu_nombre,usu_estado,tipoUsuario) VALUES(3,'Prueba Comercial','A',2),(4,'Prueba Servicio Dos','A',5);");
                ElectronicAssignmentChecks();
                Console.WriteLine("COMPLETADO: " + checks + " comprobaciones de facturas y formas de pago en LocalDB aislada.");
                return 0;
            }
            if (args.Length > 2 && args[2] == "DATOS_ELECTRONICOS")
            {
                Sql(@"INSERT Usuario(usu_secuencial,usu_nombre,usu_estado,tipoUsuario)
                    VALUES(3,'Prueba Comercial','A',2),(4,'Prueba Servicio Dos','A',5),(6,'Prueba Cobranza','A',14),
                        (80,'Inactivo Servicio','I',5),(81,'Coordinador Servicio','A',8),(83,'Administrador inactivo','I',1);");
                ElectronicCreationChecks(args[1]);
                Console.WriteLine("COMPLETADO: " + checks + " comprobaciones de datos electrónicos en LocalDB aislada.");
                return 0;
            }
            BillingControls();
            using (var db = new DB_9AE444_facturacionAvEntities())
                Call(revision, "Guardar", db, 5, 37, sale.AddDays(24), false);
            object stored = Call(revision, "Obtener", 5);
            Check(Convert.ToInt32(Property(stored, "CantidadFacturasEmitir")) == 37, "Cantidad de facturas persiste por venta");
            Check(Convert.ToDateTime(Property(stored, "FechaVencimientoServicio")) == sale.AddDays(24), "Vencimiento manual persiste sin reemplazarse");
            var signaturePage = new AspxMvc.GestionTributaria.FirmaElectronica();
            var signatureData = (DataTable)signaturePage.GetType().GetMethod("ObtenerDatosGestion", BindingFlags.Instance | BindingFlags.NonPublic)
                .Invoke(signaturePage, new object[] { 5 });
            Check(signatureData.Rows.Count == 1 && signatureData.Columns.Contains("FechaVencimientoServicio")
                && signatureData.Columns.Contains("FechaVenta") && signatureData.Columns.Contains("Detalle"), "Gestionar firma incluye todos los campos de vencimiento en la consulta real");
            Check(Convert.ToDateTime(signatureData.Rows[0]["FechaVencimientoServicio"]) == sale.AddDays(24), "Gestionar firma carga el vencimiento guardado sin excepción");
            string orders = "AspxMvc.GestionTributaria.OrdenesDevolucionesService";
            for (int i = 1; i <= 2; i++)
            {
                Call("AspxMvc.VentasFlujoService", "PrepararVentaNueva", i, 1);
                Check(Convert.ToInt32(Value("SELECT COUNT(*) FROM GTORDENESDEVOLUCIONES WHERE VentaId=" + i)) == 1, "Orden creada con condición de pago " + i);
                Check(Convert.ToInt32(Value("SELECT estadoProceso FROM GTCLIENTESSERVICIOS WHERE sec=" + i)) == 6, "Venta disponible en Análisis con condición " + i);
            }
            Sql(@"INSERT Usuario(usu_secuencial,usu_nombre,usu_estado,tipoUsuario) VALUES(20001,'Coordinador Prueba','A',2);
                INSERT GTSERVICIOS(idServicio,descripcion) VALUES(61,'DEVOLUCION IVA TERCERA EDAD'),(66,'DEVOLUCION DE RETENCION EN LA FUENTE DE IVA EMPRESAS'),
                    (67,'DEVOLUCION DE RETENCION EN LA FUENTE DE IVA NATURALES'),(68,'RECLAMO DE RENTA EMPRESAS'),(69,'RECLAMO DE RENTA NATURALES');
                CREATE TABLE GTCLIENTEGRUPOTERCERAEDAD(ClienteId INT PRIMARY KEY,Grupo INT NOT NULL);
                INSERT GTCLIENTEGRUPOTERCERAEDAD(ClienteId,Grupo) VALUES(1,1);");
            foreach (int servicio in new[] {60,61,66,67,68,69})
            foreach (string ruta in new[] {"PREANALISIS","PROCESAR"})
            {
                int venta = 98000 + servicio * 2 + (ruta == "PROCESAR" ? 1 : 0);
                Sql("INSERT GTCLIENTESSERVICIOS(sec,idCliente,idServicio,proceso,estado,estadoProceso,total,condicionesPago,estadoEliminado,EsVentaDevoluciones) VALUES("
                    + venta + ",1," + servicio + ",'COORD-" + venta + "','COORDINADORC',2,100,'3','NO',1)");
                Call("AspxMvc.VentasFlujoService", "PrepararVentaNueva", venta, 1, ruta);
                Check((string)Value("SELECT estado FROM GTCLIENTESSERVICIOS WHERE sec=" + venta) == "COORDINADORC"
                    && (string)Value("SELECT aprobacion FROM GTCLIENTESSERVICIOS WHERE sec=" + venta) == "PENDIENTE COORDINADOR COMERCIAL",
                    servicio + " / " + ruta + ": sin anticipo queda pendiente de Coordinador");
                Check(Convert.ToInt32(Value("SELECT COUNT(*) FROM GTFLUJOESTADO WHERE idServicioFlujo=" + venta + " AND idReceptor=20001 AND origen='VENTAS' AND estado='PENDIENTE'")) == 1,
                    "El coordinador recibe la notificación de la venta sin anticipo");
                Check(!(bool)Call("AspxMvc.VentasFlujoService", "EnrutarVentaSiLista", venta, 1), "Reenrutar no omite la aprobación");
                Call(orders, "CrearOrdenDesdeVentaRegistrada", venta, 1);
                foreach (string filtroEstado in new[] {"",ruta})
                    Check(((DataTable)Call(orders,"ConsultarOrdenes","","COORD-" + venta,filtroEstado,0,null,null,0)).Rows.Count == 0,
                        "La orden pendiente no aparece en Análisis, tampoco filtrando por estado");
                int orden = Convert.ToInt32(Value("SELECT Id FROM GTORDENESDEVOLUCIONES WHERE VentaId=" + venta));
                bool bloqueada = false;
                try { Call(orders,"ActualizarEstado",orden,"PROCESAR",1); }
                catch (InvalidOperationException ex) { bloqueada = ex.Message.Contains("coordinador"); }
                Check(bloqueada, "Cambiar el estado no permite saltar Coordinador");
                Check((bool)Call("AspxMvc.VentasFlujoService","ResolverVentaSinAnticipo",venta,false,"Revisar condiciones",20001,2), "El coordinador puede rechazar la venta");
                Check(!(bool)Call("AspxMvc.VentasFlujoService","EnrutarVentaSiLista",venta,1), "Una venta rechazada no avanza a Análisis");
                Check((bool)Call("AspxMvc.VentasFlujoService","ResolverVentaSinAnticipo",venta,true,"Autorizada",20001,2), "El coordinador puede autorizar la venta");
                Check(Convert.ToInt32(Value("SELECT estadoProceso FROM GTCLIENTESSERVICIOS WHERE sec=" + venta)) == 6
                    && (string)Value("SELECT estado FROM GTCLIENTESSERVICIOS WHERE sec=" + venta) == "PROCESADO"
                    && (string)Value("SELECT estadoAprobado FROM GTCLIENTESSERVICIOS WHERE sec=" + venta) == "PENDIENTE",
                    "Solo la aprobación envía la venta a Análisis");
                Check((string)Value("SELECT Estado FROM GTORDENESDEVOLUCIONES WHERE VentaId=" + venta) == ruta
                    && Convert.ToInt32(Value("SELECT COUNT(*) FROM GTORDENESDEVOLUCIONES WHERE VentaId=" + venta)) == 1,
                    "La aprobación conserva " + ruta + " sin duplicar la orden");
                Check(((DataTable)Call(orders,"ConsultarOrdenes","","COORD-" + venta,"",0,null,null,0)).Rows.Count == 1,
                    "La orden aprobada ya aparece en Órdenes Devoluciones");
                Sql("DELETE GTFLUJOESTADO WHERE idServicioFlujo=" + venta
                    + "; DELETE GTORDENESDEVOLUCIONES WHERE VentaId=" + venta
                    + "; DELETE GTCLIENTESSERVICIOS WHERE sec=" + venta);
            }
            Sql("DELETE Usuario WHERE usu_secuencial=20001; DELETE GTSERVICIOS WHERE idServicio IN(61,66,67,68,69); DROP TABLE GTCLIENTEGRUPOTERCERAEDAD;");
            if (args.Length > 2 && args[2] == "COORDINADOR")
            {
                Console.WriteLine("COMPLETADO: " + checks + " comprobaciones de ventas y Coordinador en LocalDB aislada.");
                return 0;
            }
            Check((bool)Call(orders, "CrearOrdenDesdeVentaRegistrada", 1, 1), "Reintento de enrutamiento aceptado");
            Check(Convert.ToInt32(Value("SELECT COUNT(*) FROM GTORDENESDEVOLUCIONES WHERE VentaId=1")) == 1, "Reintento no duplica la orden");
            Check(!(bool)Call(orders, "CrearOrdenDesdeVentaRegistrada", 4, 1), "Venta fuera de Venta Devoluciones no crea orden");
            var data = (DataTable)Call(orders, "ConsultarOrdenes", "", "PRUEBA-1", "", 0, null, null, 1);
            Check(data.Rows.Count == 1 && Convert.ToDecimal(data.Rows[0]["ValorSolicitado"]) == 2000m, "Orden carga valor solicitado 2000 desde la venta");
            Sql(@"SET IDENTITY_INSERT GTSERVICIOREQUISITOS ON;
                INSERT GTSERVICIOREQUISITOS(sec,tipo,requisito) VALUES(1,'NATURAL','Foto de la cedula parte delantera y posterior'),(2,'NATURAL','Foto de la persona junto con su cedula');
                SET IDENTITY_INSERT GTSERVICIOREQUISITOS OFF;
                INSERT GTSERVICIOSAREAS(idServicio,area,tipo) VALUES(55,'1','requisito'),(55,'2','requisito');
                INSERT GTSERVICIODEVREQ(idClientesServicios,idDevolucionRequisitos,estado) VALUES(5,1,1),(5,2,0);
                SET IDENTITY_INSERT GTFLUJOESTADO ON;
                INSERT GTFLUJOESTADO(sec,idServicioFlujo,idReceptor,origen,estado,atendido) VALUES(1,1,2,'FLUJO','PENDIENTE',0),(2,5,2,'FLUJO','PENDIENTE',0);
                SET IDENTITY_INSERT GTFLUJOESTADO OFF;
                INSERT VentasDevueltasHistorial(VentaId,Movimiento,AreaOrigen,AreaDestino,Motivo,UsuarioId,UsuarioNombre,PerfilNombre,Proceso,Cliente,Servicio)
                VALUES(1,'DEVOLUCION','Análisis','Comercial','Primer motivo',1,'Prueba Admin','Admin','PRUEBA-1','Cliente Prueba','Devolución'),
                      (1,'RETORNO','Comercial','Análisis','Primera respuesta',1,'Prueba Admin','Admin','PRUEBA-1','Cliente Prueba','Devolución'),
                      (2,'DEVOLUCION','Análisis','Comercial','Otra orden',1,'Prueba Admin','Admin','PRUEBA-2','Cliente Prueba','Devolución'),
                      (1,'DEVOLUCION','Comercial','Análisis','Segundo motivo',1,'Prueba Admin','Admin','PRUEBA-1','Cliente Prueba','Devolución'),
                      (5,'RETORNO','Comercial','Servicio al Cliente','Completar firma',1,'Prueba Admin','Admin','PRUEBA-5','Cliente Prueba','FIRMA ELECTRONICA');");
            var req = (System.Collections.IList)Call(revision, "RequisitosFirma", 5);
            Check(req.Count == 2 && (bool)Property(req[0], "Cumplido") && !(bool)Property(req[1], "Cumplido"), "Firma muestra requisitos cumplidos y N/A registrados");
            string history = "AspxMvc.GestionTributaria.HistorialDevueltasService";
            object[] historyArgs = { 2, false, "", "", null, null, 0, int.MaxValue, 0, 1 };
            var movements = (DataTable)Call(history, "Consultar", historyArgs);
            Check(movements.Rows.Count == 3 && Convert.ToInt32(historyArgs[8]) == 3, "Historial filtra una orden y conserva sus tres movimientos");
            Check((bool)Call(history, "PuedeConsultar", 2, 5), "Historial respeta asignación de perfil");
            Check(!(bool)Call(history, "PuedeConsultar", 3, 9), "Historial no habilita perfiles sin asignación");
            Sql("UPDATE GTFLUJOESTADO SET estado='PROCESADO',atendido=1 WHERE idServicioFlujo=5;");
            var context = Context("EXPERTICIA", 2, 5, "");
            object alert = Call("AspxMvc.GestionTributaria.AvisosRevisionService", "Consultar", context);
            Check((string)Property(alert, "Version") != "0" && ((string)Property(alert, "Html")).Contains("firmaelectronica.aspx"), "Servicio al Cliente detecta retorno electrónico aun con el flujo anterior atendido");
            Check(((string)Property(alert, "Html")).Contains("Devuelto a Servicio al Cliente"), "Aviso destaca el departamento de destino");
            Check(((string)Property(alert, "Html")).Contains("<a href='#' class='crm-history-link'")
                && !((string)Property(alert, "Html")).Contains("<button type='button' class='crm-history-link'"), "Historial del aviso es un enlace de texto");
            string oldVersion = (string)Property(alert, "Version");
            Sql(@"INSERT VentasDevueltasHistorial(VentaId,Movimiento,AreaOrigen,AreaDestino,Motivo,UsuarioId,UsuarioNombre,PerfilNombre,Proceso,Cliente,Servicio)
                VALUES(5,'RETORNO','Comercial','Servicio al Cliente','Nueva respuesta',1,'Prueba Admin','Admin','PRUEBA-5','Cliente Prueba','FIRMA ELECTRONICA');");
            alert = Call("AspxMvc.GestionTributaria.AvisosRevisionService", "Consultar", context);
            Check((string)Property(alert, "Version") != oldVersion, "Nueva devolución o retorno renueva el aviso");
            var denied = Context("EXPERTICIA", 3, 9, "accion=historial&venta=1");
            var handler = new AspxMvc.GestionTributaria.RevisionVentasHandler();
            handler.ProcessRequestAsync(denied).GetAwaiter().GetResult();
            Check(denied.Response.StatusCode == 403, "El endpoint rechaza el historial sin permiso");
            PendingChecks(args[1]);
            ReturnDestinationsChecks();
            ReturnWorkflowChecks();
            ElectronicAssignmentChecks();
            SentFolderChecks();
            AdministratorSupervisionChecks(args[1]);
            SharedServiceManagementChecks();
            EditableServiceFieldsChecks();
            AdministratorGlobalAccessChecks();
            ElectronicCreationChecks(args[1]);
            ReturnNavigationChecks();
            AnalysisServiceRoutingChecks();
            Console.WriteLine("COMPLETADO: " + checks + " comprobaciones.");
            return 0;
        }
        catch (Exception ex) { Console.Error.WriteLine(ex); return 1; }
    }

    private static void AdministratorSupervisionChecks(string projectRoot)
    {
        const string service="AspxMvc.GestionTributaria.FacturacionElectronicaFlujoService";
        Sql(@"INSERT Usuario(usu_secuencial,usu_nombre,usu_estado,tipoUsuario) VALUES(81,'Coordinador Servicio','A',8);
            INSERT CLIENTES(codCliente,nombreRazonSocial,numeroIdentificacion,estado,tipo_cliente,codigo,idEjecutivoCuenta)
                VALUES(21,'Cliente supervisión','0000000000','A','1','SUP',2);
            INSERT GTCLIENTESSERVICIOS(sec,idCliente,idServicio,estado,estadoProceso,estadoEliminado,asignacionUsuario)
                VALUES(900,21,54,'PROCESADO',10,'NO',NULL),(901,21,54,'PROCESADO',10,'NO',1),
                    (902,21,57,'PROCESADO',10,'NO',1),(903,21,55,'PROCESADO',6,'NO',1),
                    (904,21,55,'PROCESADO',1,'NO',1),(905,21,55,'PROCESADO',10,'NO',1),
                    (906,1,54,'PROCESADO',10,'NO',1),(907,21,54,'PROCESADO',10,'NO',4);
            INSERT FacturacionElectronicaGestion(VentaId,Estado,ResponsableId,ReferenciaEfact,EvidenciaNombre)
                VALUES(901,'EN_GESTION',1,'Conservar referencia','conservar.pdf'),(905,'EN_GESTION',4,'Firma','firma.pdf'),
                    (906,'EN_GESTION',1,'Sin empleado definido','');");
        object[] take={900,1,null};
        Check((bool)Call(service,"TomarGestion",take) && Value("SELECT asignacionUsuario FROM GTCLIENTESSERVICIOS WHERE sec=900")==DBNull.Value
            && Convert.ToInt32(Value("SELECT ResponsableId FROM FacturacionElectronicaGestion WHERE VentaId=900"))==0,
            "Admin gestiona ventas pendientes sin reservarlas ni bloquear a Servicio al Cliente");
        take=new object[]{900,3,null};
        Check(!(bool)Call(service,"TomarGestion",take),"Un perfil de otro departamento no toma la gestión electrónica");
        take=new object[]{900,81,null};
        Check((bool)Call(service,"TomarGestion",take),"Ejecutivo de Cuenta (perfil 8) mantiene la gestión operativa");
        Sql("UPDATE FacturacionElectronicaGestion SET ReferenciaEfact='Referencia empleado',FechaInicio='20260101' WHERE VentaId=900;");
        take=new object[]{900,1,null};
        Check((bool)Call(service,"TomarGestion",take) && (bool)Call(service,"TomarGestion",take)
            && Convert.ToInt32(Value("SELECT asignacionUsuario FROM GTCLIENTESSERVICIOS WHERE sec=900"))==81
            && Convert.ToInt32(Value("SELECT ResponsableId FROM FacturacionElectronicaGestion WHERE VentaId=900"))==81
            && (string)Value("SELECT ReferenciaEfact FROM FacturacionElectronicaGestion WHERE VentaId=900")=="Referencia empleado"
            && Convert.ToDateTime(Value("SELECT FechaInicio FROM FacturacionElectronicaGestion WHERE VentaId=900"))==new DateTime(2026,1,1),
            "Admin abre y reabre la gestión del empleado conservando responsable, datos y fecha de inicio");
        take=new object[]{900,81,null};
        Check((bool)Call(service,"TomarGestion",take),"El empleado sigue gestionando después de que Admin abre su venta");
        foreach(var page in new System.Web.UI.Page[]{new AspxMvc.GestionTributaria.FacturacionElectronica(),new AspxMvc.GestionTributaria.FirmaElectronica()})
        {
            Context("EXPERTICIA",1,1,"");
            Check((string)CallPage(page,"ObtenerComandoAccion",10,2,1)=="Gestionar"
                && (string)CallPage(page,"ObtenerComandoAccion",10,0,0)=="Tomar"
                && (string)CallPage(page,"ObtenerComandoAccion",3,2,1)=="VerGestion"
                && (string)CallPage(page,"ObtenerComandoAccion",6,5,1)=="",
                page.GetType().Name+": Admin gestiona ventas activas sin abrir desde Servicio al Cliente las que están en otro departamento");
            Check((bool)CallPage(page,"PuedeCambiarEstado",10,0,0) && (bool)CallPage(page,"PuedeCambiarEstado",10,2,1)
                && (bool)CallPage(page,"PuedeCambiarEstado",1,0,1),
                page.GetType().Name+": Admin puede cambiar estados y reabrir una gestión finalizada");
            Context("EXPERTICIA",2,5,"");
            var employeePage=Activator.CreateInstance(page.GetType());
            Check((string)CallPage(employeePage,"ObtenerComandoAccion",10,2,1)=="Gestionar"
                && (string)CallPage(employeePage,"ObtenerComandoAccion",10,4,1)=="Gestionar",
                page.GetType().Name+": la asignación a otro empleado no bloquea la gestión");
        }
        string migration=File.ReadAllText(Path.Combine(projectRoot,"db/20261014_001_desbloquear_gestion_administrador.sql"));
        Sql(migration);
        Check(Convert.ToInt32(Value("SELECT asignacionUsuario FROM GTCLIENTESSERVICIOS WHERE sec=901"))==2
            && Convert.ToInt32(Value("SELECT ResponsableId FROM FacturacionElectronicaGestion WHERE VentaId=901"))==2,
            "La corrección devuelve la venta al ejecutivo de Servicio al Cliente de su cliente");
        Check((string)Value("SELECT ReferenciaEfact FROM FacturacionElectronicaGestion WHERE VentaId=901")=="Conservar referencia"
            && (string)Value("SELECT EvidenciaNombre FROM FacturacionElectronicaGestion WHERE VentaId=901")=="conservar.pdf",
            "Desbloquear conserva los datos y la evidencia de gestión");
        Check(Convert.ToInt32(Value("SELECT asignacionUsuario FROM GTCLIENTESSERVICIOS WHERE sec=905"))==4,
            "La corrección prioriza al empleado operativo que ya tenía la gestión");
        Check(Value("SELECT asignacionUsuario FROM GTCLIENTESSERVICIOS WHERE sec=906")==DBNull.Value
            && Convert.ToInt32(Value("SELECT ResponsableId FROM FacturacionElectronicaGestion WHERE VentaId=906"))==0,
            "Con varios empleados y sin responsable conocido, la venta queda disponible sin elegir uno arbitrariamente");
        Check(Convert.ToInt32(Value("SELECT COUNT(*) FROM GTCLIENTESSERVICIOS WHERE sec IN(902,903,904) AND asignacionUsuario=1"))==3
            && Convert.ToInt32(Value("SELECT asignacionUsuario FROM GTCLIENTESSERVICIOS WHERE sec=907"))==4,
            "La corrección preserva otros servicios, departamentos, finalizados y asignaciones de empleados");
        int audited=Convert.ToInt32(Value("SELECT COUNT(*) FROM FacturacionElectronicaGestionHistorial WHERE Evento='REASIGNADA'"));
        Sql(migration);
        Check(audited==3 && Convert.ToInt32(Value("SELECT COUNT(*) FROM FacturacionElectronicaGestionHistorial WHERE Evento='REASIGNADA'"))==audited,
            "La corrección es repetible y registra cada cambio de responsable una sola vez");
        Sql("UPDATE GTCLIENTESSERVICIOS SET asignacionUsuario=NULL WHERE sec=904; UPDATE FacturacionElectronicaGestion SET ResponsableId=1 WHERE VentaId=906; INSERT FacturacionElectronicaGestionHistorial(VentaId,Evento,Detalle,UsuarioId) VALUES(906,'RETORNADA_EFACT','Retorno legado',1);");
        Call(service,"RestaurarRetornosEnGestion");
        Check(Value("SELECT asignacionUsuario FROM GTCLIENTESSERVICIOS WHERE sec=906")==DBNull.Value,
            "Un retorno antiguo no vuelve a asignar la venta al administrador");
        using(var db=new DB_9AE444_facturacionAvEntities())
            Check(Convert.ToInt32(Call(service,"ObtenerResponsableRetorno",db,906))==0,
                "El responsable de retorno debe ser de Servicio al Cliente");

        var invoice=((System.Collections.IEnumerable)Call(service,"ObtenerFacturas",800)).Cast<object>().Single();
        invoice.GetType().GetProperty("Concepto").SetValue(invoice,"Editada por Admin",null);
        Call(service,"RegistrarFactura",800,1,invoice);
        Call(service,"CambiarEstadoFactura",800,(int)Property(invoice,"IdFactura"),1,false);
        Check((string)Value("SELECT Concepto FROM FacturacionElectronicaFacturas WHERE VentaId=800")=="Editada por Admin"
            && Convert.ToInt32(Value("SELECT asignacionUsuario FROM GTCLIENTESSERVICIOS WHERE sec=800"))==2
            && !(bool)Value("SELECT Finalizada FROM FacturacionElectronicaFacturas WHERE VentaId=800"),
            "Admin edita y cambia el estado de facturas de otro responsable sin reasignar la venta");
        Sql(@"INSERT GTSERVICIOREQUISITOS(requisito,tipo) VALUES('Requisito prueba Admin','NATURAL');
            INSERT GTSERVICIOSAREAS(idServicio,tipo,area) VALUES(55,'requisito',CONVERT(varchar(20),SCOPE_IDENTITY()));");
        var requirements=((System.Collections.IEnumerable)Call("AspxMvc.GestionTributaria.VentaRevisionService","RequisitosFirma",801))
            .Cast<object>().ToDictionary(r=>Convert.ToInt32(Property(r,"Id")),r=>true);
        Call("AspxMvc.GestionTributaria.VentaRevisionService","GuardarRequisitosFirma",801,1,requirements);
        Check(Convert.ToInt32(Value("SELECT COUNT(*) FROM GTSERVICIODEVREQ WHERE idClientesServicios=801 AND estado=1"))==requirements.Count
            && Convert.ToInt32(Value("SELECT asignacionUsuario FROM GTCLIENTESSERVICIOS WHERE sec=801"))==4,
            "Admin guarda requisitos de firma sin reemplazar al empleado asignado");
        Check((bool)Call(service,"LiberarGestion",801,1),"Admin puede dejar pendiente una firma asignada a un empleado");
        take=new object[]{801,1,null};
        Check((bool)Call(service,"TomarGestion",take) && Value("SELECT asignacionUsuario FROM GTCLIENTESSERVICIOS WHERE sec=801")==DBNull.Value,
            "Admin vuelve a gestionar una firma pendiente sin apropiarse de su asignación");
        object[] finalize={801,1,"Prueba Admin",new DateTime(2026,10,14),(DateTime?)new DateTime(2027,10,14),
            "Prueba completada","", "prueba.pdf","/evidencia/prueba.pdf","application/pdf",100,null};
        Check((bool)Call(service,"FinalizarGestion",finalize)
            && Convert.ToInt32(Value("SELECT estadoProceso FROM GTCLIENTESSERVICIOS WHERE sec=801"))==1
            && Convert.ToInt32(Value("SELECT FinalizadoPorId FROM FacturacionElectronicaGestion WHERE VentaId=801"))==1,
            "Admin finaliza una firma con evidencia y queda registrado como autor del cierre");
        Check((bool)Call(service,"LiberarGestion",801,1),"Admin reabre una firma finalizada sin asignación");
    }

    private static void SharedServiceManagementChecks()
    {
        const string service="AspxMvc.GestionTributaria.FacturacionElectronicaFlujoService";
        const string revision="AspxMvc.GestionTributaria.VentaRevisionService";
        const string flow="AspxMvc.VentasFlujoService";
        Sql(@"INSERT GTCLIENTESSERVICIOS(sec,idCliente,idServicio,estado,estadoProceso,estadoEliminado,asignacionUsuario)
            VALUES(910,1,54,'PROCESADO',10,'NO',1),(911,1,55,'PROCESADO',10,'NO',4),(912,1,57,'PROCESADO',3,'NO',1);
            INSERT FacturacionElectronicaGestion(VentaId,Estado,ResponsableId,ReferenciaEfact,FechaInicio)
            VALUES(910,'EN_GESTION',1,'Datos del admin','20260101'),(911,'EN_GESTION',4,'Datos del empleado','20260102');");
        foreach(int actor in new[]{81,2,1})
        {
            object[] taking={910,actor,null};
            Check((bool)Call(service,"TomarGestion",taking)
                && Convert.ToInt32(Value("SELECT asignacionUsuario FROM GTCLIENTESSERVICIOS WHERE sec=910"))==1
                && Convert.ToInt32(Value("SELECT ResponsableId FROM FacturacionElectronicaGestion WHERE VentaId=910"))==1
                && (string)Value("SELECT ReferenciaEfact FROM FacturacionElectronicaGestion WHERE VentaId=910")=="Datos del admin",
                "Perfil "+actor+": abre facturación asignada a Admin sin bloquear ni borrar datos");
        }
        foreach(var identity in new[]{new{User=2,Profile=5},new{User=81,Profile=8}})
        {
            Context("EXPERTICIA",identity.User,identity.Profile,"");
            foreach(var page in new System.Web.UI.Page[]{new AspxMvc.GestionTributaria.FacturacionElectronica(),new AspxMvc.GestionTributaria.FirmaElectronica()})
            {
                Check((string)CallPage(page,"ObtenerComandoAccion",10,1,1)=="Gestionar"
                    && (bool)CallPage(page,"PuedeCambiarEstado",10,1,1)
                    && (bool)CallPage(page,"PuedeCambiarEstado",1,4,1),
                    page.GetType().Name+": perfil "+identity.Profile+" gestiona y cambia estados con cualquier responsable");
                foreach(int state in new[]{6,7,11})
                    Check((string)CallPage(page,"ObtenerComandoAccion",state,1,1)==""
                        && !(bool)CallPage(page,"PuedeCambiarEstado",state,1,1),
                        page.GetType().Name+": bloquea gestión en departamento ajeno, estado "+state);
            }
        }
        var invoice=((System.Collections.IEnumerable)Call(service,"ObtenerFacturas",800)).Cast<object>().Single();
        invoice.GetType().GetProperty("IdFactura").SetValue(invoice,0,null);
        invoice.GetType().GetProperty("Concepto").SetValue(invoice,"Factura compartida",null);
        Call(service,"RegistrarFactura",910,81,invoice);
        invoice=((System.Collections.IEnumerable)Call(service,"ObtenerFacturas",910)).Cast<object>().Single();
        invoice.GetType().GetProperty("Concepto").SetValue(invoice,"Editada por otro empleado",null);
        Call(service,"RegistrarFactura",910,2,invoice);
        Call(service,"CambiarEstadoFactura",910,(int)Property(invoice,"IdFactura"),2,true);
        Check((string)Value("SELECT Concepto FROM FacturacionElectronicaFacturas WHERE VentaId=910")=="Editada por otro empleado"
            && Convert.ToInt32(Value("SELECT asignacionUsuario FROM GTCLIENTESSERVICIOS WHERE sec=910"))==1
            && (bool)Value("SELECT Finalizada FROM FacturacionElectronicaFacturas WHERE VentaId=910"),
            "Dos empleados guardan y editan la misma factura aunque la venta esté asignada a Admin");
        foreach(int actor in new[]{3,80})
        {
            bool denied=false;
            try { Call(service,"RegistrarFactura",910,actor,invoice); } catch(InvalidOperationException) { denied=true; }
            Check(denied,"La gestión compartida no habilita otros departamentos ni usuarios inactivos: "+actor);
        }
        Call(service,"AgregarObservacion",910,2,"Observación del empleado");
        Check((string)Value("SELECT observacion FROM GTCLIENTESSERVICIOS WHERE sec=910")=="Observación del empleado",
            "El empleado agrega observaciones en una venta asignada a Admin");
        object[] take={911,81,null};
        Check((bool)Call(service,"TomarGestion",take),"Ejecutivo de Cuenta abre firma asignada a otro empleado");
        var requirements=((System.Collections.IEnumerable)Call(revision,"RequisitosFirma",911)).Cast<object>()
            .ToDictionary(r=>Convert.ToInt32(Property(r,"Id")),r=>true);
        Call(revision,"GuardarRequisitosFirma",911,81,requirements);
        Check(Convert.ToInt32(Value("SELECT COUNT(*) FROM GTSERVICIODEVREQ WHERE idClientesServicios=911 AND estado=1"))==requirements.Count
            && Convert.ToInt32(Value("SELECT asignacionUsuario FROM GTCLIENTESSERVICIOS WHERE sec=911"))==4,
            "Ejecutivo de Cuenta guarda los requisitos sin quitar el responsable anterior");
        object[] finalize={911,81,"Firma compartida",new DateTime(2026,10,14),(DateTime?)new DateTime(2027,10,14),
            "Completada","", "prueba.pdf","/evidencia/prueba.pdf","application/pdf",100,null};
        Check((bool)Call(service,"FinalizarGestion",finalize)
            && Convert.ToInt32(Value("SELECT FinalizadoPorId FROM FacturacionElectronicaGestion WHERE VentaId=911"))==81,
            "El empleado finaliza una firma asignada a otro usuario y se registra al autor real");
        Check((bool)Call(service,"LiberarGestion",911,2),"Otro empleado reabre la firma finalizada sin bloqueo de asignación");
        Check((bool)Call(flow,"DevolverVenta",910,"COBRANZA","Continuar la gestión",81,0),
            "Ejecutivo de Cuenta devuelve una venta asignada a Admin al departamento solicitado");
        take=new object[]{910,2,null};
        Check(!(bool)Call(service,"TomarGestion",take) && !(bool)Call(service,"LiberarGestion",910,2),
            "Una devolución a Cobranza bloquea tomar o reabrir desde Servicio al Cliente");
        bool blocked=false;
        try { Call(service,"RegistrarFactura",910,2,invoice); } catch(InvalidOperationException) { blocked=true; }
        Check(blocked,"No se editan facturas mientras la venta está devuelta a otro departamento");
        Check((bool)Call(flow,"GestionarServicioCliente",912,81,"3-GESTION")
            && Convert.ToInt32(Value("SELECT asignacionUsuario FROM GTCLIENTESSERVICIOS WHERE sec=912"))==1,
            "La gestión general de Servicio al Cliente tampoco bloquea por asignación a Admin");
        Check((bool)Call(flow,"DevolverVenta",912,"ANALISIS","Revisión",2,0)
            && !(bool)Call(flow,"GestionarServicioCliente",912,81,"3-GESTION"),
            "La gestión general permite devolver y respeta el bloqueo mientras está en Análisis");
    }

    private static void EditableServiceFieldsChecks()
    {
        const string service="AspxMvc.GestionTributaria.FacturacionElectronicaFlujoService";
        Sql(@"INSERT GTCLIENTESSERVICIOS(sec,idCliente,idServicio,estado,estadoProceso,estadoEliminado,asignacionUsuario)
            VALUES(920,1,54,'PROCESADO',10,'NO',2),(921,1,55,'PROCESADO',10,'NO',2),
                (922,1,54,'PROCESADO',1,'NO',2),(923,1,55,'PROCESADO',1,'NO',2);
            INSERT FacturacionElectronicaGestion(VentaId,Estado,ResponsableId,ReferenciaEfact,EvidenciaNombre,FechaFinalizacion,FinalizadoPorId)
            VALUES(922,'FINALIZADA',2,'Conservar referencia','conservar.pdf','20261014',1),
                (923,'FINALIZADA',2,'Conservar referencia','conservar.pdf','20261014',1);");
        foreach(int sale in new[]{920,921,922,923})
        {
            Call(service,"AgregarObservacion",sale,2,"Primera observación");
            Call(service,"AgregarObservacion",sale,4,"Segunda observación\nCorregida");
            Call(service,"AgregarObservacion",sale,1,"Última versión");
            Check((string)Value("SELECT observacion FROM GTCLIENTESSERVICIOS WHERE sec="+sale)=="Última versión",
                "Observación editable repetidamente, incluso en venta finalizada: "+sale);
            foreach(int responsible in new[]{4,0,2,4})
            {
                Call(service,"AsignarGestion",sale,responsible,2);
                Check(Convert.ToInt32(Value("SELECT ISNULL(asignacionUsuario,0) FROM GTCLIENTESSERVICIOS WHERE sec="+sale))==responsible
                    && Convert.ToInt32(Value("SELECT ResponsableId FROM FacturacionElectronicaGestion WHERE VentaId="+sale))==responsible,
                    "Asignación se cambia y puede volver a Sin asignar: "+sale+" → "+responsible);
            }
            if(sale>=922)
                Check(Convert.ToInt32(Value("SELECT estadoProceso FROM GTCLIENTESSERVICIOS WHERE sec="+sale))==1
                    && (string)Value("SELECT Estado FROM FacturacionElectronicaGestion WHERE VentaId="+sale)=="FINALIZADA"
                    && (string)Value("SELECT EvidenciaNombre FROM FacturacionElectronicaGestion WHERE VentaId="+sale)=="conservar.pdf"
                    && Convert.ToDateTime(Value("SELECT FechaFinalizacion FROM FacturacionElectronicaGestion WHERE VentaId="+sale))==new DateTime(2026,10,14),
                    "Reasignar y editar observación conserva el cierre y su evidencia: "+sale);
        }
        Context("EXPERTICIA",2,5,"");
        foreach(var type in new[]{typeof(AspxMvc.GestionTributaria.FacturacionElectronica),typeof(AspxMvc.GestionTributaria.FirmaElectronica)})
        foreach(int state in new[]{10,1,6,7,11})
        {
            var data=new DataTable();
            data.Columns.Add("EstadoProceso",typeof(int)); data.Columns.Add("AsignacionUsuario",typeof(int));
            data.Rows.Add(state,4);
            var row=new System.Web.UI.WebControls.GridViewRow(0,0,System.Web.UI.WebControls.DataControlRowType.DataRow,
                System.Web.UI.WebControls.DataControlRowState.Normal){DataItem=data.DefaultView[0]};
            var cell=new System.Web.UI.WebControls.TableCell();
            var list=new System.Web.UI.WebControls.DropDownList{ID="ddlAsignacionGestion"};
            cell.Controls.Add(list); row.Cells.Add(cell);
            var page=Activator.CreateInstance(type);
            CallPage(page,"gvVentas_RowDataBound",null,new System.Web.UI.WebControls.GridViewRowEventArgs(row));
            Check(list.Enabled==(state==10 || state==1) && list.Items[0].Attributes["disabled"]==null
                && list.Items[0].Value=="0" && list.SelectedValue=="4",
                type.Name+": selector editable y Sin asignar disponible; estado "+state);
        }
    }

    private static void AdministratorGlobalAccessChecks()
    {
        Sql(@"INSERT Usuario(usu_secuencial,usu_nombre,usu_estado,tipoUsuario)
            VALUES(82,'Administrador de pruebas','A',1),(83,'Administrador inactivo','I',1);
            INSERT GTCLIENTESSERVICIOS(sec,idCliente,idServicio,estado,estadoProceso,estadoEliminado,asignacionUsuario)
            VALUES(930,1,54,'PROCESADO',10,'NO',2),(931,1,57,'PROCESADO',6,'NO',7);");
        Context("EXPERTICIA",82,1,"");
        Check(AspxMvc.Clases.AccesoAdministrador.Actual,"Admin global se identifica por perfil, no por nombre de usuario");
        var all=AspxMvc.Clases.AccesoAdministrador.UsuariosActivos(5,8).AsEnumerable()
            .Select(r=>r.Field<int>("usu_secuencial")).ToList();
        Check(all.Contains(1) && all.Contains(3) && all.Contains(5) && all.Contains(6) && all.Contains(82)
            && !all.Contains(80) && !all.Contains(83),"Admin ve usuarios activos de todos los perfiles en los selectores");
        Check(Convert.ToString(CallPage(new AspxMvc.GestionTributaria.Renovacion(),"obtenerNombreAsesorUsuario",2))=="Prueba Servicio",
            "Admin ve en Renovaciones el asesor asignado aunque tenga otro perfil");
        Context("COMERCIAL",3,2,"");
        Check(Convert.ToString(CallPage(new AspxMvc.GestionTributaria.Renovacion(),"obtenerNombreAsesorUsuario",2))=="",
            "Renovaciones conserva el filtro de asesores de los perfiles normales");
        foreach(var identity in new[]{new{User=82,Profile=1},new{User=2,Profile=5}})
        foreach(var type in new[]{typeof(AspxMvc.Formulario_web1),typeof(AspxMvc.GestionTributaria.GTCLIENTESEDICION),
            typeof(AspxMvc.GTVENTAS),typeof(AspxMvc.GestionTributaria.GTVENTASEDICION)})
        {
            Context("COMERCIAL",identity.User,identity.Profile,"");
            var page=Activator.CreateInstance(type);
            foreach(string name in new[]{"ddlEjecutivoCuenta","cbxVendedor","cbxVendedor2"})
                if(type.GetField(name,BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public)!=null)
                    Field(page,name,new System.Web.UI.WebControls.DropDownList());
            CallPage(page,"cargaEjecutivo");
            var executives=(System.Web.UI.WebControls.DropDownList)type.GetField("ddlEjecutivoCuenta",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(page);
            Check((executives.Items.FindByValue("3")!=null)==(identity.Profile==1)
                && executives.Items.FindByValue("2")!=null && executives.Items.FindByValue("80")==null,
                type.Name+": ejecutivos de todos los perfiles sólo para Admin");
            CallPage(page,"cargaVendedor");
            var field=type.GetField(type==typeof(AspxMvc.GTVENTAS) || type==typeof(AspxMvc.GestionTributaria.GTVENTASEDICION)
                ? "cbxVendedor2" : "cbxVendedor",BindingFlags.Instance|BindingFlags.NonPublic);
            var sellers=(System.Web.UI.WebControls.DropDownList)field.GetValue(page);
            Check((sellers.Items.FindByValue("2")!=null)==(identity.Profile==1) && sellers.Items.FindByValue("3")!=null,
                type.Name+": vendedores amplios para Admin y filtrados para otros usuarios");
        }
        const string electronic="AspxMvc.GestionTributaria.FacturacionElectronicaFlujoService";
        Call(electronic,"AsignarGestion",930,3,82);
        Check(Convert.ToInt32(Value("SELECT asignacionUsuario FROM GTCLIENTESSERVICIOS WHERE sec=930"))==3,
            "Admin guarda una asignación electrónica a un usuario activo de otro perfil");
        bool denied=false;
        try { Call(electronic,"AsignarGestion",930,3,2); } catch(InvalidOperationException) { denied=true; }
        Check(denied,"El servidor mantiene los límites de asignación del usuario normal");
        Check((bool)Call("AspxMvc.VentasFlujoService","AsignarVentaAnalisis",931,3,82)
            && !(bool)Call("AspxMvc.VentasFlujoService","AsignarVentaAnalisis",931,3,5),
            "Admin puede asignar cualquier perfil en Análisis y el coordinador conserva sus límites");
        var permissions=new AspxMvc.Clases.validaAccesos();
        Check(permissions.acceso("Factura",82) && permissions.acceso("Clientes",82)
            && !permissions.acceso("Clientes",2) && !permissions.acceso("Clientes",83),
            "Permisos globales de Admin sin conceder acceso a perfiles normales o administradores inactivos");
        Context("ANALISIS",82,1,"");
        Check((bool)CallPage(new AspxMvc.GestionTributaria.PrincipalFlujo(),"PuedeGestionarCotizacion","COTIZACION","PENDIENTE","",false),
            "Admin puede gestionar aprobaciones de cotizaciones");
        Context("COMERCIAL",3,2,"");
        Check(!(bool)CallPage(new AspxMvc.GestionTributaria.PrincipalFlujo(),"PuedeGestionarCotizacion","COTIZACION","PENDIENTE","",false),
            "La ampliación de Admin no habilita aprobaciones de cotizaciones para Comercial");
        Sql(@"INSERT FacturacionElectronicaGestionHistorial(VentaId,Evento,Detalle,UsuarioId)
            VALUES(920,'RETORNADA_EFACT','Respuesta para el equipo',3);");
        Check(Call(electronic,"ObtenerRespuestaRetorno",920,82,"FACTURACION ELECTRONICA")!=null
            && Convert.ToInt32(Call(electronic,"ContarRetornosPendientes",82,"FACTURACION ELECTRONICA"))>0,
            "Admin consulta respuestas de ventas de otros responsables");
        Check(Call(electronic,"ObtenerRespuestaRetorno",920,2,"FACTURACION ELECTRONICA")==null,
            "Los filtros de respuestas de otros usuarios conservan su comportamiento");
    }

    private static void ElectronicCreationChecks(string projectRoot)
    {
        const string service="AspxMvc.GestionTributaria.VentaElectronicaDatosService";
        Sql("ALTER TABLE dbo.VentaPaqueteFacturacion DROP COLUMN NombreFirma,DocumentoFirma,NombreClave,DocumentoClave;");
        Sql(@"INSERT GTSERVICIOS(idServicio,descripcion) VALUES(150,'PAQUETE DE FACTURACION');
            INSERT GTCLIENTESSERVICIOS(sec,idCliente,idServicio,idUser,estado,estadoProceso,estadoEliminado)
            VALUES(9501,1,150,3,'PROCESADO',10,'NO'),(9502,1,54,3,'PROCESADO',2,'NO');");
        const string package="{\"Paquete\":{\"PuntoEmision\":\"001\",\"PuntoEstablecimiento\":\"002\",\"Secuencia\":\"000001\",\"FirmaElectronica\":true,\"Clave\":false}}";
        const string invoices="{\"Facturas\":[{\"FechaEmision\":\"2026-09-01\",\"Ruc\":\"1712345678001\",\"ClienteFactura\":\"Cliente de prueba\",\"Concepto\":\"Arriendo\",\"Detalle\":\"Septiembre\",\"Cantidad\":1,\"ValorUnitario\":10,\"FacturacionIva0\":0,\"FacturacionIva15\":10,\"Iva15\":1.5,\"Total\":11.5,\"Finalizada\":true}]}";
        using(var db=new DB_9AE444_facturacionAvEntities())
        using(var tx=db.Database.BeginTransaction()) {
            Call(service,"Guardar",db,9501,3,package);
            Call(service,"Guardar",db,9502,3,invoices);
            tx.Commit();
        }
        Check((string)Value("SELECT Secuencia FROM VentaPaqueteFacturacion WHERE VentaId=9501")=="000001"
            && Convert.ToBoolean(Value("SELECT FirmaElectronica FROM VentaPaqueteFacturacion WHERE VentaId=9501"))
            && !Convert.ToBoolean(Value("SELECT Clave FROM VentaPaqueteFacturacion WHERE VentaId=9501"))
            && Value("SELECT DocumentoPdf FROM VentaPaqueteFacturacion WHERE VentaId=9501")==DBNull.Value,
            "Paquete guarda puntos, secuencia y checks y permite el PDF y la clave pendientes");
        var paqueteAnterior = Call(service,"ObtenerPaquete",9501);
        Check((string)Property(paqueteAnterior,"PuntoEmision")=="001" && Property(paqueteAnterior,"NombreFirma")==null
            && Property(paqueteAnterior,"NombreClave")==null,
            "El paquete abre con el esquema anterior sin exigir las columnas nuevas de adjuntos");
        Check(Call(service,"ObtenerPaquete",-1)==null,"Una venta sin paquete también abre sin las columnas nuevas");
        Check(Convert.ToDateTime(Value("SELECT FechaEmision FROM FacturacionElectronicaFacturas WHERE VentaId=9502"))==new DateTime(2026,9,1)
            && !(bool)Value("SELECT Finalizada FROM FacturacionElectronicaFacturas WHERE VentaId=9502"),
            "Crear la venta conserva la fecha de emisión indicada y no permite marcar la factura finalizada");
        bool denied=false;
        using(var db=new DB_9AE444_facturacionAvEntities())
            try { Call(service,"Guardar",db,9502,4,invoices); } catch(InvalidOperationException) {denied=true;}
        Check(denied,"La carga inicial de facturas no permite modificar ventas ajenas");
        Context("COMERCIAL",3,2,"");
        string token=Guid.NewGuid().ToString("N");
        var document=Activator.CreateInstance(App.GetType("AspxMvc.GestionTributaria.DocumentoPaquete",true));
        byte[] pdf=System.Text.Encoding.ASCII.GetBytes("%PDF-1.4\nPrueba de almacenamiento");
        document.GetType().GetProperty("Contenido").SetValue(document,pdf,null);
        document.GetType().GetProperty("Nombre").SetValue(document,"prueba.pdf",null);
        HttpContext.Current.Session["PaquetePdf:"+token]=document;
        using(var db=new DB_9AE444_facturacionAvEntities())
            Call(service,"Guardar",db,9501,3,package.Replace("\"PuntoEmision\"","\"PdfToken\":\""+token+"\",\"PuntoEmision\""));
        var downloaded=Call(service,"Documento",9501,2);
        Check(downloaded!=null && ((byte[])Property(downloaded,"Contenido")).SequenceEqual(pdf)
            && (string)Property(downloaded,"Nombre")=="prueba.pdf","El PDF del paquete conserva nombre y contenido y está disponible para Servicio al Cliente");
        var packageControl=new AspxMvc.GestionTributaria.VentaElectronicaDatos();
        foreach(string name in new[] {"emision","establecimiento","secuencia"})
            Field(packageControl,name,new System.Web.UI.WebControls.TextBox());
        foreach(string name in new[] {"archivoActual","firmaActual","claveActual","error"})
            Field(packageControl,name,new System.Web.UI.WebControls.Label());
        foreach(string name in new[] {"firma","clave"})
            Field(packageControl,name,new System.Web.UI.WebControls.CheckBox());
        Field(packageControl,"facturasJson",new System.Web.UI.WebControls.HiddenField());
        var downloadButton=new System.Web.UI.WebControls.Button(); Field(packageControl,"descargar",downloadButton);
        Field(packageControl,"descargarFirma",new System.Web.UI.WebControls.Button());
        Field(packageControl,"descargarClave",new System.Web.UI.WebControls.Button());
        packageControl.CargarVenta(9501,true);
        var fileLabel=(System.Web.UI.WebControls.Label)packageControl.GetType().GetField("archivoActual",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(packageControl);
        Check(fileLabel.Text=="prueba.pdf" && downloadButton.Visible,
            "Servicio al Cliente carga el nombre del PDF guardado y muestra Descargar PDF en los requisitos");
        Check(Call(service,"Documento",9501,6)==null,"La descarga de PDF respeta el perfil y la relación con la venta");
        using(var db=new DB_9AE444_facturacionAvEntities()) Call(service,"Guardar",db,9501,3,package);
        Check(Convert.ToInt32(Value("SELECT DATALENGTH(DocumentoPdf) FROM VentaPaqueteFacturacion WHERE VentaId=9501"))==pdf.Length,
            "Editar los datos del paquete conserva el PDF sin exigir que se suba de nuevo");
        string firmaToken=Guid.NewGuid().ToString("N"),claveToken=Guid.NewGuid().ToString("N");
        HttpContext.Current.Session["PaqueteFirma:"+firmaToken]=document;
        HttpContext.Current.Session["PaqueteClave:"+claveToken]=document;
        string conArchivos=package.Replace("\"PuntoEmision\"","\"FirmaToken\":\""+firmaToken+"\",\"ClaveToken\":\""+claveToken+"\",\"PuntoEmision\"")
            .Replace("\"FirmaElectronica\":true","\"FirmaElectronica\":false");
        denied=false;
        using(var db=new DB_9AE444_facturacionAvEntities())
            try
            {
                using(var tx=db.Database.BeginTransaction(IsolationLevel.Serializable))
                {
                    db.Database.ExecuteSqlCommand(@"INSERT GTCLIENTESSERVICIOS(sec,idCliente,idServicio,idUser,estado,estadoProceso,estadoEliminado)
                        VALUES(9503,1,150,3,'PROCESADO',2,'NO');");
                    Call(service,"Guardar",db,9503,3,conArchivos);
                    tx.Commit();
                }
            }
            catch(InvalidOperationException ex) { denied=ex.Message.Contains("actualización"); }
        Check(denied && Convert.ToInt32(Value("SELECT COUNT(*) FROM GTCLIENTESSERVICIOS WHERE sec=9503"))==0,
            "Sin migración, los adjuntos solicitan actualizar la base y revierten toda la venta");
        Check(Call(service,"DocumentoRequisito",9501,2,"Firma")==null && Call(service,"DocumentoRequisito",9501,2,"Clave")==null,
            "Las descargas de adjuntos ausentes no provocan errores de columnas");
        for(int i=0;i<2;i++)
            Sql(File.ReadAllText(Path.Combine(projectRoot,"db","20261019_001_archivos_requisitos_paquete.sql")));
        using(var db=new DB_9AE444_facturacionAvEntities())
        using(var tx=db.Database.BeginTransaction(IsolationLevel.Serializable))
        {
            db.Database.ExecuteSqlCommand(@"INSERT GTCLIENTESSERVICIOS(sec,idCliente,idServicio,idUser,estado,estadoProceso,estadoEliminado)
                VALUES(9503,1,150,3,'PROCESADO',2,'NO');");
            Call(service,"Guardar",db,9503,3,conArchivos.Replace("\"PuntoEmision\"","\"PdfToken\":\""+token+"\",\"PuntoEmision\""));
            tx.Commit();
        }
        Check(Convert.ToInt32(Value(@"SELECT COUNT(*) FROM GTCLIENTESSERVICIOS V INNER JOIN VentaPaqueteFacturacion P ON P.VentaId=V.sec
            WHERE V.sec=9503 AND DATALENGTH(DocumentoPdf)>0 AND DATALENGTH(DocumentoFirma)>0 AND DATALENGTH(DocumentoClave)>0"))==1,
            "La migración permite registrar una venta nueva con PDF, firma y clave en la misma transacción");
        Sql("DELETE VentaPaqueteFacturacion WHERE VentaId=9503; DELETE GTCLIENTESSERVICIOS WHERE sec=9503;");
        using(var db=new DB_9AE444_facturacionAvEntities()) Call(service,"Guardar",db,9501,3,conArchivos);
        Check(Convert.ToBoolean(Value("SELECT FirmaElectronica FROM VentaPaqueteFacturacion WHERE VentaId=9501"))
            && Convert.ToBoolean(Value("SELECT Clave FROM VentaPaqueteFacturacion WHERE VentaId=9501")),
            "Los archivos de firma y clave cumplen ambos requisitos con sus casillas desmarcadas");
        foreach(string tipo in new[] {"Firma","Clave"}) {
            Check(((byte[])Property(Call(service,"DocumentoRequisito",9501,2,tipo),"Contenido")).SequenceEqual(pdf),
                "El adjunto de "+tipo+" se conserva y puede descargarse con autorización");
            Check(Call(service,"DocumentoRequisito",9501,6,tipo)==null,"El adjunto de "+tipo+" rechaza descargas sin autorización");
        }
        using(var db=new DB_9AE444_facturacionAvEntities()) Call(service,"Guardar",db,9501,3,package.Replace("\"FirmaElectronica\":true","\"FirmaElectronica\":false"));
        Check(Convert.ToBoolean(Value("SELECT FirmaElectronica FROM VentaPaqueteFacturacion WHERE VentaId=9501"))
            && Convert.ToBoolean(Value("SELECT Clave FROM VentaPaqueteFacturacion WHERE VentaId=9501")),
            "Guardar sin reenviar los adjuntos conserva los archivos y los requisitos cumplidos");
        Check((string)Value("SELECT RazonSocial FROM FacturacionElectronicaFacturas WHERE VentaId=9502")=="CLIENTE DE PRUEBA",
            "Las facturas se guardan en mayúsculas también desde el servidor");
        Sql("UPDATE GTCLIENTESSERVICIOS SET asignacionUsuario=1 WHERE sec=9501");
        string updatedPackage=package.Replace("000001","000002").Replace("\"Clave\":false","\"Clave\":true");
        foreach (int actor in new[] {2,4,81,1})
            Call(service,"ActualizarPaquete",9501,actor,updatedPackage);
        Check((string)Value("SELECT Secuencia FROM VentaPaqueteFacturacion WHERE VentaId=9501")=="000002"
            && Convert.ToBoolean(Value("SELECT Clave FROM VentaPaqueteFacturacion WHERE VentaId=9501"))
            && Convert.ToInt32(Value("SELECT asignacionUsuario FROM GTCLIENTESSERVICIOS WHERE sec=9501"))==1,
            "Servicio al Cliente, coordinación y Admin completan requisitos sin bloqueos de asignación");
        Check(((byte[])Property(Call(service,"Documento",9501,2),"Contenido")).SequenceEqual(pdf),
            "Completar requisitos desde Servicio al Cliente conserva el PDF existente");
        byte[] updatedPdf=System.Text.Encoding.ASCII.GetBytes("%PDF-1.4\nDocumento actualizado");
        document.GetType().GetProperty("Contenido").SetValue(document,updatedPdf,null);
        document.GetType().GetProperty("Nombre").SetValue(document,"actualizado.pdf",null);
        Call(service,"ActualizarPaquete",9501,2,updatedPackage.Replace("\"PuntoEmision\"","\"PdfToken\":\""+token+"\",\"PuntoEmision\""));
        var replaced=Call(service,"Documento",9501,2);
        Check(((byte[])Property(replaced,"Contenido")).SequenceEqual(updatedPdf) && (string)Property(replaced,"Nombre")=="actualizado.pdf",
            "Servicio al Cliente puede sustituir el PDF y volver a completar requisitos");
        foreach (int actor in new[] {3,80,83}) {
            denied=false;
            try { Call(service,"ActualizarPaquete",9501,actor,package); } catch(InvalidOperationException) {denied=true;}
            Check(denied,"Actualizar requisitos rechaza perfiles no autorizados o inactivos: "+actor);
        }
        foreach (int state in new[] {1,2,3,6,7,11}) {
            Sql("UPDATE GTCLIENTESSERVICIOS SET estadoProceso="+state+" WHERE sec=9501");
            denied=false;
            try { Call(service,"ActualizarPaquete",9501,1,package); } catch(InvalidOperationException) {denied=true;}
            Check(denied,"No actualizar requisitos fuera de gestión activa de Servicio al Cliente: "+state);
        }
        Sql("UPDATE GTCLIENTESSERVICIOS SET estadoProceso=10,estadoEliminado='SI' WHERE sec=9501");
        denied=false;
        try { Call(service,"ActualizarPaquete",9501,1,package); } catch(InvalidOperationException) {denied=true;}
        Check(denied,"No actualizar los requisitos de una venta eliminada");
        Sql("UPDATE GTCLIENTESSERVICIOS SET estadoEliminado='NO' WHERE sec=9501");
        denied=false;
        try { Call(service,"ActualizarPaquete",9502,1,package); } catch(InvalidOperationException) {denied=true;}
        Check(denied,"El guardado de requisitos del paquete no modifica otros servicios");
        Sql(@"INSERT VentasDevueltasHistorial(VentaId,Movimiento,AreaOrigen,AreaDestino,Motivo,UsuarioId,UsuarioNombre,PerfilNombre,Proceso,Cliente,Servicio)
            VALUES(9501,'DEVOLUCION',N'Análisis',N'Servicio al Cliente','Gestionar',1,'Admin','Admin','9501','Cliente','PAQUETE DE FACTURACION');");
        Call("AspxMvc.GestionTributaria.FacturacionElectronicaFlujoService","AgregarObservacion",9501,2,"Una observación sin devolver");
        Check((string)Value("SELECT TOP(1) Movimiento FROM VentasObservacionesHistorial WHERE VentaId=9501 ORDER BY Id DESC")=="OBSERVACION"
            && Convert.ToInt32(Value("SELECT estadoProceso FROM GTCLIENTESSERVICIOS WHERE sec=9501"))==10,
            "La observación se registra en el historial sin cambiar el departamento");
        object[] combined={2,true,"","",null,null,0,100,0,9501};
        var movements=(DataTable)Call("AspxMvc.GestionTributaria.HistorialDevueltasService","Consultar",combined);
        Check(movements.Rows.Count==2 && movements.AsEnumerable().Any(r=>r.Field<string>("Movimiento")=="OBSERVACION")
            && Convert.ToInt32(Value("SELECT COUNT(*) FROM VentasDevueltasHistorial WHERE VentaId=9501"))==1,
            "El historial combina observaciones y devoluciones sin modificar los registros que usa la versión publicada");
        string filter=(string)Call("AspxMvc.GestionTributaria.HistorialDevueltasService","FiltroVigente","V");
        Check(Convert.ToInt32(Value("SELECT COUNT(*) FROM GTCLIENTESSERVICIOS V WHERE V.sec=9501"+filter))==1
            && (string)Call("AspxMvc.GestionTributaria.HistorialDevueltasService","DepartamentoOrigen",9501)=="Análisis",
            "Agregar una observación no altera la bandeja de devueltas ni el departamento de origen");
        foreach(int profile in new[]{1,5,8,7,13}) {
            Context("EXPERTICIA",1,profile,"");
            foreach(var page in new System.Web.UI.Page[]{new AspxMvc.GestionTributaria.FacturacionElectronica(),new AspxMvc.GestionTributaria.FirmaElectronica()})
                Check(new[]{2,6,7,11}.All(state=>(string)CallPage(page,"ObtenerComandoAccion",state,1,1)==""),
                    page.GetType().Name+": una orden en otro departamento no se abre desde Servicio al Cliente para perfil "+profile);
        }
    }

    private static void SentFolderChecks()
    {
        const string service = "AspxMvc.GestionTributaria.ClienteCorreoService";
        bool subscribed=false;
        int subscriptions=0, appends=0, searches=0, namespacesRead=0;
        FolderAccess opened=FolderAccess.ReadOnly;
        IAppendRequest appended=null;
        var sent=new MailInterfaceProxy<IMailFolder>(call=>{
            switch(call.MethodName) {
                case "get_Name": return "Sent";
                case "get_FullName": return "INBOX.Sent";
                case "get_Attributes": return FolderAttributes.Sent;
                case "get_IsSubscribed": return subscribed;
                case "Subscribe": subscribed=true; subscriptions++; return null;
                case "Open": opened=(FolderAccess)call.Args[0]; return opened;
                case "Search": searches++; return (IList<UniqueId>)(appends==0 ? new List<UniqueId>() : new List<UniqueId>{new UniqueId(1)});
                case "Append": appends++; appended=(IAppendRequest)call.Args[0]; return (UniqueId?)new UniqueId(1);
                default: throw new NotSupportedException(call.MethodName);
            }
        }).Value;
        var namespaces=new FolderNamespaceCollection();
        namespaces.Add(new FolderNamespace('.',"")); namespaces.Add(new FolderNamespace('.',"INBOX"));
        var config=new DataTable(); config.Columns.Add("CarpetaEnviados",typeof(string));
        var row=config.Rows.Add(DBNull.Value);
        var special=new MailInterfaceProxy<IMailStore>(call=>{
            if(call.MethodName=="GetFolder") return sent;
            throw new NotSupportedException(call.MethodName);
        }).Value;
        Check(ReferenceEquals(Call(service,"Enviados",special,row),sent) && subscribed && opened==FolderAccess.ReadWrite,
            "Enviados usa la carpeta especial del buzón y la suscribe para Outlook");
        Call(service,"Enviados",special,row);
        Check(subscriptions==1,"La carpeta ya suscrita no se vuelve a suscribir");
        var fallback=new MailInterfaceProxy<IMailStore>(call=>{
            if(call.MethodName=="GetFolder") throw new NotSupportedException("SPECIAL-USE no disponible");
            if(call.MethodName=="get_PersonalNamespaces") return namespaces;
            if(call.MethodName=="GetFolders") {
                namespacesRead++;
                return (IList<IMailFolder>)(((FolderNamespace)call.Args[0]).Path.Length==0
                    ? new List<IMailFolder>() : new List<IMailFolder>{sent});
            }
            throw new NotSupportedException(call.MethodName);
        }).Value;
        Check(ReferenceEquals(Call(service,"Enviados",fallback,row),sent) && namespacesRead==2,
            "El proveedor sin SPECIAL-USE encuentra Enviados en un namespace anidado");
        row["CarpetaEnviados"]=" INBOX.Sent ";
        var configured=new MailInterfaceProxy<IMailStore>(call=>{
            if(call.MethodName=="GetFolder" && call.Args[0] is string && (string)call.Args[0]=="INBOX.Sent") return sent;
            throw new InvalidOperationException("Debe respetar la carpeta configurada para la cuenta.");
        }).Value;
        Check(ReferenceEquals(Call(service,"Enviados",configured,row),sent),
            "La carpeta configurada para cada cuenta tiene prioridad y admite espacios externos");
        var message=new MimeKit.MimeMessage {MessageId="misma-id@example.invalid",Date=new DateTimeOffset(2026,10,14,11,0,0,TimeSpan.Zero),Subject="PRUEBA"};
        message.From.Add(new MimeKit.MailboxAddress("Empleado Uno","uno@example.invalid"));
        message.To.Add(new MimeKit.MailboxAddress("Cliente","cliente@example.invalid"));
        message.Body=new MimeKit.TextPart("plain"){Text="Mensaje de prueba sin envío SMTP"};
        Call(service,"PrepararEnvio",2,6,"uno@example.invalid",message);
        Call(service,"MarcarEnvio","uno@example.invalid",message.MessageId,"ENVIADO");
        Call(service,"Copiar",sent,"uno@example.invalid",message);
        Call(service,"Copiar",sent,"uno@example.invalid",message);
        Check(appends==1 && searches==2 && ReferenceEquals(appended.Message,message)
            && appended.InternalDate==message.Date && (appended.Flags & MessageFlags.Seen)!=0,
            "La copia conserva el correo y su fecha, y el reintento no duplica Enviados");
        Check(Convert.ToInt32(Value("SELECT CopiadoEnEnviados FROM ClienteCorreoHistorial WHERE Cuenta='uno@example.invalid'"))==1,
            "La copia confirmada queda marcada únicamente para la cuenta emisora");
        message.From.Clear(); message.From.Add(new MimeKit.MailboxAddress("Empleado Dos","dos@example.invalid"));
        Call(service,"PrepararEnvio",4,6,"dos@example.invalid",message);
        Check(Convert.ToInt32(Value("SELECT CopiadoEnEnviados FROM ClienteCorreoHistorial WHERE Cuenta='dos@example.invalid'"))==0,
            "Otra cuenta con el mismo Message-ID conserva su propio estado de copia");
    }

    private static void ElectronicAssignmentChecks()
    {
        const string service = "AspxMvc.GestionTributaria.FacturacionElectronicaFlujoService";
        Context("EXPERTICIA",2,5,"");
        Sql(@"INSERT Usuario(usu_secuencial,usu_nombre,usu_estado,tipoUsuario) VALUES(80,'Inactivo Servicio','I',5);
            INSERT GTCLIENTESSERVICIOS(sec,idCliente,idServicio,estado,estadoProceso,estadoEliminado,asignacionUsuario,FechaVenta,fechaRegistro)
            VALUES(800,1,54,'PROCESADO',10,'NO',NULL,'20260901','20261012'),(801,1,55,'PROCESADO',10,'NO',NULL,'20260902','20261012'),
                (802,1,54,'PROCESADO',6,'NO',2,'20260901','20261012'),(803,1,57,'PROCESADO',10,'NO',NULL,'20260901','20261012');");
        var users = (System.Collections.IEnumerable)Call(service, "UsuariosServicioCliente");
        var names = users.Cast<object>().ToDictionary(u => (int)Property(u,"Key"), u => (string)Property(u,"Value"));
        Check(names.ContainsKey(2) && names.ContainsKey(4) && !names.ContainsKey(1) && !names.ContainsKey(3) && !names.ContainsKey(80),
            "Asignación incluye únicamente nombres de usuarios activos de Servicio al Cliente");
        Call(service,"AsignarGestion",800,2,2);
        Check(Convert.ToInt32(Value("SELECT asignacionUsuario FROM GTCLIENTESSERVICIOS WHERE sec=800")) == 2
            && Convert.ToInt32(Value("SELECT ResponsableId FROM FacturacionElectronicaGestion WHERE VentaId=800")) == 2,
            "Asignar facturación sincroniza la venta y su gestión");
        Sql("UPDATE FacturacionElectronicaGestion SET Observacion=N'Conservar',ReferenciaEfact=N'800' WHERE VentaId=800;");
        Call(service,"AsignarGestion",800,4,2);
        Check(Convert.ToInt32(Value("SELECT ResponsableId FROM FacturacionElectronicaGestion WHERE VentaId=800")) == 4
            && (string)Value("SELECT Observacion FROM FacturacionElectronicaGestion WHERE VentaId=800") == "Conservar",
            "Reasignar conserva los datos de gestión existentes");
        Action<int,int,int,string> denied = (sale,user,actor,name) => {
            bool rejected=false;
            try { Call(service,"AsignarGestion",sale,user,actor); } catch (InvalidOperationException) { rejected=true; }
            Check(rejected,name);
        };
        Call(service,"AsignarGestion",800,2,2);
        Check(Convert.ToInt32(Value("SELECT asignacionUsuario FROM GTCLIENTESSERVICIOS WHERE sec=800"))==2,
            "Un empleado de Servicio al Cliente puede cambiar la asignación sin bloqueo por otro responsable");
        denied(800,3,2,"Un empleado de Servicio al Cliente no asigna a un destinatario de Comercial");
        denied(800,80,1,"La asignación rechaza destinatarios inactivos");
        denied(800,2,3,"Comercial no cambia la asignación de Servicio al Cliente");
        denied(802,4,1,"Asignación no altera una venta devuelta a otro departamento");
        denied(803,2,1,"El control electrónico no modifica otros servicios");
        Call(service,"AsignarGestion",800,2,1);
        Call(service,"AsignarGestion",801,4,1);
        Check(Convert.ToInt32(Value("SELECT ResponsableId FROM FacturacionElectronicaGestion WHERE VentaId=801")) == 4,
            "Firma electrónica admite asignación desde la bandeja");
        Check(Convert.ToInt32(Value("SELECT COUNT(*) FROM FacturacionElectronicaGestionHistorial WHERE VentaId=800 AND Evento='ASIGNADA'")) == 3,
            "Los cambios de asignación quedan registrados sin duplicar una asignación existente");
        var original=Call(service,"ObtenerDatosOrdenFactura",800);
        Check(Convert.ToDateTime(Property(original,"FechaVenta")) == new DateTime(2026,9,1),
            "La factura toma la fecha original de venta, aunque se registrara después");
        var page=new AspxMvc.GestionTributaria.FacturacionElectronica();
        var originalDate=new System.Web.UI.WebControls.HiddenField();
        var date=new System.Web.UI.WebControls.TextBox();
        Field(page,"hfFechaVentaOriginal",originalDate); Field(page,"txtFacturaFecha",date);
        foreach(var field in new[]{"txtFacturaAsesor","txtFacturaSistema","txtFacturaClienteNumeros","txtFacturaRuc"})
            Field(page,field,new System.Web.UI.WebControls.TextBox());
        CallPage(page,"CargarDatosOrdenFactura",800);
        Check(date.Text == "2026-09-01" && originalDate.Value == date.Text,
            "El formulario inicializa la fecha de emisión con la fecha de venta");
        var type=App.GetType("AspxMvc.GestionTributaria.FacturaProcesoElectronico",true);
        var invoice=Activator.CreateInstance(type);
        Action<string,object> set=(name,value)=>type.GetProperty(name).SetValue(invoice,value,null);
        set("FechaEmision",date.Text); set("ClienteFactura","Cliente factura"); set("Ruc","001");
        set("Concepto","Servicio"); set("Detalle","Detalle"); set("Cantidad",1m); set("ValorUnitario",10m);
        set("FacturacionIva15",10m); set("Iva15",1.5m); set("Total",11.5m); set("Observacion","Observación anterior");
        Call(service,"RegistrarFactura",800,2,invoice);
        var stored=((System.Collections.IEnumerable)Call(service,"ObtenerFacturas",800)).Cast<object>().Single();
        set("IdFactura",Property(stored,"IdFactura")); set("FechaEmision","2026-09-03"); set("Observacion",null);
        Check(Property(stored,"FormaPago")==null && (string)Property(stored,"FormaPagoDescripcion")=="—",
            "Las facturas anteriores sin forma de pago se consultan sin inventar un valor");
        foreach (string formaPago in new[] { "16", "19", "20", "01" })
        {
            set("FormaPago",formaPago);
            Call(service,"RegistrarFactura",800,2,invoice);
            var pagada=((System.Collections.IEnumerable)Call(service,"ObtenerFacturas",800)).Cast<object>().Single();
            Check((string)Property(pagada,"FormaPago")==formaPago && (string)Property(pagada,"FormaPagoDescripcion")!="—",
                "La forma de pago "+formaPago+" persiste y se recupera al editar la factura");
        }
        set("FormaPago","99");
        bool formaPagoInvalida=false;
        try { Call(service,"RegistrarFactura",800,2,invoice); } catch(InvalidOperationException) { formaPagoInvalida=true; }
        Check(formaPagoInvalida && (string)Value("SELECT FormaPago FROM FacturacionElectronicaFacturas WHERE VentaId=800")=="01",
            "Una forma de pago inválida se rechaza y conserva el valor guardado");
        set("FormaPago","01");
        Call(service,"RegistrarFactura",800,2,invoice);
        Sql("INSERT GTCLIENTESSERVICIOS(sec,idCliente,idServicio,idUser,estado,estadoProceso,estadoEliminado,asignacionUsuario) VALUES(805,1,54,1,'PROCESADO',10,'NO',2);");
        object facturaOriginal=Property(stored,"IdFactura");
        set("IdFactura",0); set("FormaPago","19"); set("Finalizada",true);
        string datosVenta=new System.Web.Script.Serialization.JavaScriptSerializer().Serialize(new { Facturas=new[] { invoice } });
        using (var db=new DB_9AE444_facturacionAvEntities())
        using (var tx=db.Database.BeginTransaction())
        {
            Call("AspxMvc.GestionTributaria.VentaElectronicaDatosService","Guardar",db,805,1,datosVenta);
            tx.Commit();
        }
        Check((string)Value("SELECT FormaPago FROM FacturacionElectronicaFacturas WHERE VentaId=805")=="19"
            && !(bool)Value("SELECT Finalizada FROM FacturacionElectronicaFacturas WHERE VentaId=805"),
            "La información inicial de la venta persiste la forma de pago e ignora la finalización enviada por el cliente");
        set("IdFactura",facturaOriginal); set("FormaPago","01"); set("Finalizada",false);
        stored=((System.Collections.IEnumerable)Call(service,"ObtenerFacturas",800)).Cast<object>().Single();
        Check((string)Property(stored,"FechaEmision") == "2026-09-03" && (string)Property(stored,"Observacion") == "Observación anterior",
            "La fecha se puede editar y retirar el campo de observación no borra datos anteriores");
        Call(service,"FinalizarFactura",800,(int)Property(stored,"IdFactura"),2);
        set("FacturacionIva0",5m); set("Total",16.5m);
        Call(service,"RegistrarFactura",800,2,invoice);
        stored=((System.Collections.IEnumerable)Call(service,"ObtenerFacturas",800)).Cast<object>().Single();
        Check(Convert.ToBoolean(Property(stored,"Finalizada")) && Convert.ToDecimal(Property(stored,"FacturacionIva0")) == 5m,
            "Editar sin check conserva la finalización y los valores de tarifa 0%");
        Call(service,"AgregarObservacion",800,2,"Observación de la venta\nSegunda línea");
        Call(service,"AgregarObservacion",801,4,"Observación de firma");
        Check((string)Value("SELECT observacion FROM GTCLIENTESSERVICIOS WHERE sec=800") == "Observación de la venta\nSegunda línea"
            && (string)Value("SELECT observacion FROM GTCLIENTESSERVICIOS WHERE sec=801") == "Observación de firma",
            "El botón Agregar guarda la observación de facturación y firma en su venta");
        Sql(@"INSERT GTCLIENTESSERVICIOS(sec,idCliente,idServicio,estado,estadoProceso,estadoEliminado,asignacionUsuario)
            VALUES(804,1,55,'PROCESADO',10,'NO',2);");
        Action<int,int,string,string> observationDenied=(sale,user,text,name)=>{
            bool rejected=false;
            try { Call(service,"AgregarObservacion",sale,user,text); } catch(InvalidOperationException) { rejected=true; }
            Check(rejected,name);
        };
        Call(service,"AgregarObservacion",800,2,"Otro texto");
        Check((string)Value("SELECT observacion FROM GTCLIENTESSERVICIOS WHERE sec=800")=="Otro texto",
            "Guardar permite editar una observación ya registrada");
        Call(service,"AgregarObservacion",804,4,"Texto");
        Check((string)Value("SELECT observacion FROM GTCLIENTESSERVICIOS WHERE sec=804")=="Texto",
            "Un empleado agrega observaciones aunque la venta tenga otro responsable");
        observationDenied(804,3,"Texto","Comercial no modifica observaciones desde Servicio al Cliente");
        observationDenied(802,2,"Texto","Agregar observación no modifica ventas en otro departamento");
        observationDenied(803,2,"Texto","Agregar observación no afecta otros tipos de servicio");
        observationDenied(804,2,"   ","Una observación vacía no se guarda");
        observationDenied(804,2,new string('x',501),"Se respeta el límite de 500 caracteres de la base");
        Check((string)Value("SELECT observacion FROM GTCLIENTESSERVICIOS WHERE sec=800") == "Otro texto",
            "Las solicitudes rechazadas conservan las observaciones existentes");
        var history=((System.Collections.IEnumerable)Call(service,"ObtenerObservaciones",800,2)).Cast<object>().ToList();
        Check(history.Count==2 && ((string)Property(history[0],"Motivo")).EndsWith("Otro texto")
            && ((string)Property(history[1],"Motivo")).EndsWith("Observación de la venta\nSegunda línea"),
            "El registro conserva todas las observaciones de la orden y presenta primero la más reciente");
        var signatureHistory=((System.Collections.IEnumerable)Call(service,"ObtenerObservaciones",801,2)).Cast<object>().ToList();
        Check(signatureHistory.Count==1 && ((string)Property(signatureHistory[0],"Motivo")).EndsWith("Observación de firma")
            && !string.IsNullOrWhiteSpace((string)Property(signatureHistory[0],"UsuarioNombre")),
            "Firma consulta sus propias observaciones con fecha y autor, sin mezclar otras ventas");
        Check(!((System.Collections.IEnumerable)Call(service,"ObtenerObservaciones",800,3)).Cast<object>().Any(),
            "Comercial no consulta observaciones desde la gestión electrónica");
        Sql(@"INSERT GTSERVICIOS(idServicio,descripcion) VALUES(806,'PAQUETE DE FACTURACION');
            INSERT GTCLIENTESSERVICIOS(sec,idCliente,idServicio,estado,estadoProceso,estadoEliminado,asignacionUsuario)
            VALUES(806,1,806,'PROCESADO',10,'NO',2);");
        Call(service,"AgregarObservacion",806,2,"Primera observación del paquete");
        Call(service,"AgregarObservacion",806,4,"Segunda observación del paquete");
        Check(((System.Collections.IEnumerable)Call(service,"ObtenerObservaciones",806,2)).Cast<object>().Count()==2,
            "Paquetes conserva varias observaciones sin devolver ni cambiar el estado de la orden");
        Context("EXPERTICIA",2,5,"");
        int totalObservaciones=2;
        foreach(var pageType in new[]{typeof(AspxMvc.GestionTributaria.FacturacionElectronica),typeof(AspxMvc.GestionTributaria.FirmaElectronica)})
        {
            var observationPage=Activator.CreateInstance(pageType);
            var input=new System.Web.UI.WebControls.TextBox { Text="Nueva nota desde el modal" };
            var result=new System.Web.UI.WebControls.Label();
            var entries=new System.Web.UI.WebControls.Repeater();
            Field(observationPage,"hfVentaId",new System.Web.UI.WebControls.HiddenField { Value="806" });
            Field(observationPage,"hfObservacionVentaId",new System.Web.UI.WebControls.HiddenField { Value="806" });
            Field(observationPage,"txtObservacionVenta",input); Field(observationPage,"lblObservacionVentaMensaje",result);
            Field(observationPage,"rptObservacionesVenta",entries); Field(observationPage,"lblObservacionesVacias",new System.Web.UI.WebControls.Label());
            CallPage(observationPage,"GuardarObservacionVenta_Click",null,EventArgs.Empty);
            Check(input.Text=="" && entries.Items.Count==++totalObservaciones && result.Text.Contains("correctamente"),
                "Guardar actualiza el registro del modal sin recargar la bandeja: "+pageType.Name);
        }
    }

    private static void ReturnDestinationsChecks()
    {
        foreach (int profile in new[] { 1, 5, 8 })
        {
            Context("EXPERTICIA", 1, profile, "gestiones=ASIGNADA");
            var page = new AspxMvc.GestionTributaria.PrincipalFlujo();
            Check((bool)CallPage(page, "EsVistaServicioCliente"), "Ventas devueltas respeta el módulo Servicio al Cliente con perfil " + profile);
            foreach (int state in new[] { 3, 10 })
            {
                Check((bool)CallPage(page, "PuedeEnviarGestionA", state, 7)
                    && (bool)CallPage(page, "PuedeEnviarGestionA", state, 6)
                    && (bool)CallPage(page, "PuedeEnviarGestionA", state, 11)
                    && !(bool)CallPage(page, "MostrarEnvioServicioCliente", state, "FIRMA ELECTRONICA")
                    && !(bool)CallPage(page, "PuedeRetornarAAnalisis", state),
                    "Servicio al Cliente muestra sólo Comercial, Análisis y Cobranza: perfil " + profile + ", estado " + state);
            }
        }
        Context("EXPERTICIA", 1, 1, "gestiones=TODAS");
        var allAreas = new AspxMvc.GestionTributaria.PrincipalFlujo();
        Check((bool)CallPage(allAreas, "EsBandejaTodasDevoluciones") && !(bool)CallPage(allAreas, "EsVistaServicioCliente"), "La consulta explícita de todas las áreas sigue disponible para el administrador");
        Context("EXPERTICIA",2,5,"servicio=90");
        Check((bool)CallPage(new AspxMvc.GestionTributaria.PrincipalFlujo(),"EsVistaServicioCliente")
            && !(bool)CallPage(new AspxMvc.GestionTributaria.PrincipalFlujo(),"EsModoGestiones"),
            "Una venta normal de Servicio al Cliente se abre como gestión individual, fuera de Ventas Devueltas");
        Context("EXPERTICIA",3,2,"servicio=90");
        Check(!(bool)CallPage(new AspxMvc.GestionTributaria.PrincipalFlujo(),"EsVistaServicioCliente"),
            "El enlace de venta normal no habilita Servicio al Cliente para un perfil Comercial");
        foreach (var area in new[] { new { Module="ANALISIS", State=6 }, new { Module="COMERCIAL", State=7 }, new { Module="COBRANZA", State=11 } })
        {
            Context(area.Module, 1, 1, "gestiones=ASIGNADA");
            Check((int)CallPage(new AspxMvc.GestionTributaria.PrincipalFlujo(), "ObtenerEstadoBandejaGestiones", 1) == area.State,
                "El administrador abre la bandeja del módulo " + area.Module);
        }
        foreach (var area in new[] { new { Module="ANALISIS", Profile=4, State=6 }, new { Module="COMERCIAL", Profile=2, State=7 }, new { Module="COBRANZA", Profile=14, State=11 } })
        {
            Context(area.Module, 1, area.Profile, "gestiones=ASIGNADA");
            var page = new AspxMvc.GestionTributaria.PrincipalFlujo();
            Check((bool)CallPage(page, "MostrarEnvioServicioCliente", area.State, "FIRMA ELECTRONICA"),
                area.Module + " permite devolver a Servicio al Cliente también los servicios electrónicos");
        }
    }

    private static void ReturnNavigationChecks()
    {
        const string alerts="AspxMvc.GestionTributaria.AvisosRevisionService";
        // El runner no aloja ASP.NET; el master necesita una raíz virtual para resolver el módulo.
        var runtime=typeof(HttpRuntime).GetField("_theRuntime",BindingFlags.Static|BindingFlags.NonPublic).GetValue(null);
        var appPath=typeof(HttpRuntime).GetField("_appDomainAppVPath",BindingFlags.Instance|BindingFlags.NonPublic);
        appPath.SetValue(runtime,appPath.FieldType.GetMethod("Create",BindingFlags.Static|BindingFlags.Public|BindingFlags.NonPublic,
            null,new[] {typeof(string)},null).Invoke(null,new object[] {"/"}));
        Sql(@"INSERT MENU(id,padre,descripcion,url,tipo) VALUES
            (2001,NULL,'VENTAS DEVUELTAS','~/GestionTributaria/PrincipalFlujo.aspx?gestiones=ASIGNADA','EXPERTICIA'),
            (2002,NULL,'FLUJO','~/GestionTributaria/PrincipalFlujo.aspx','ANALISIS');");
        foreach (var area in new[] {
            new {Module="ANALISIS",Name="ANALISIS",State=6,Profile=4},
            new {Module="COMERCIAL",Name="COMERCIAL",State=7,Profile=2},
            new {Module="EXPERTICIA",Name="SERVICIO_CLIENTE",State=3,Profile=5},
            new {Module="COBRANZA",Name="COBRANZA",State=11,Profile=14}})
        {
            Context(area.Module,1,1,"");
            var host=new System.Web.UI.Page();
            typeof(System.Web.UI.Page).GetMethod("SetIntrinsics",BindingFlags.Instance|BindingFlags.NonPublic,
                null,new[] {typeof(HttpContext)},null).Invoke(host,new object[] {HttpContext.Current});
            var master=new AspxMvc.Site1 {Page=host};
            var menu=(DataTable)typeof(AspxMvc.Site1).GetMethod("ObtenerMenuAdministrador",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(master,null);
            Check(menu.AsEnumerable().Any(r=>Convert.ToInt32(r["id"])==2001),"El menú Admin incluye Ventas Devueltas en "+area.Module);
            var filtered=AspxMvc.Clases.SidebarOrden.FiltrarPorModulo(menu,area.Module);
            Check(filtered.AsEnumerable().Any(r=>Convert.ToInt32(r["id"])==2001),"El filtro lateral conserva Ventas Devueltas en "+area.Module);
            string route=(string)Call(alerts,"RutaGestion",area.State,area.State,false,"","PAQUETE DE FACTURACION",9601);
            Check(route.Contains("gestiones="+area.Name),"El aviso abre la bandeja de Ventas Devueltas de "+area.Module);
            foreach(int profile in new[] {1,area.Profile})
            {
                Context(area.Module,1,profile,route.Substring(route.IndexOf('?')+1));
                var page=new AspxMvc.GestionTributaria.PrincipalFlujo();
                Check((bool)CallPage(page,"EsModoGestiones") && (int)CallPage(page,"ObtenerEstadoBandejaGestiones",profile)==area.State,
                    "La alerta usa la vista de gestión de devoluciones en "+area.Module+", perfil "+profile);
            }
            Context(area.Module,1,area.Profile,"devueltos=1");
            var legacy=new AspxMvc.GestionTributaria.PrincipalFlujo();
            Check((bool)CallPage(legacy,"EsModoGestiones") && (int)CallPage(legacy,"ObtenerEstadoBandejaGestiones",area.Profile)==area.State,
                "Los enlaces antiguos abren la bandeja del departamento para "+area.Module);
        }
        Context("ANALISIS",1,1,"devueltos=1");
        Check(!(bool)CallPage(new AspxMvc.GestionTributaria.PrincipalFlujo(),"EsModoGestiones"),"Admin conserva su vista de Flujo con filtro de devueltos");
        Context("ANALISIS",1,10,"devueltos=1");
        Check((bool)CallPage(new AspxMvc.GestionTributaria.PrincipalFlujo(),"EsModoGestiones"),"Analista también abre la vista de Ventas Devueltas desde enlaces antiguos");
        Check((string)Call(alerts,"RutaGestion",6,6,true,"EN_ANALISIS","DEVOLUCION IVA",9601)=="~/GestionTributaria/TramitesAnalisis.aspx"
            && ((string)Call(alerts,"RutaGestion",6,6,true,"","DEVOLUCION IVA",9601)).Contains("ordenesdevoluciones.aspx?venta=9601"),
            "Las órdenes tributarias conservan sus rutas de análisis específicas");
        Check(((string)Call(alerts,"RutaGestion",3,10,false,"","FIRMA ELECTRONICA",9601)).Contains("firmaelectronica.aspx")
            && ((string)Call(alerts,"RutaGestion",3,10,false,"","FACTURACION ELECTRONICA",9601)).Contains("FacturacionElectronica.aspx"),
            "Los retornos electrónicos activos conservan su gestión específica en Servicio al Cliente");
        Sql(@"INSERT GTCLIENTESSERVICIOS(sec,idCliente,idServicio,proceso,estado,estadoProceso,estadoEliminado)
            VALUES(9601,1,150,'PRUEBA-DEV-ANALISIS','PROCESADO',6,'NO');
            INSERT GTFLUJOESTADO(idServicioFlujo,idReceptor,origen,estado,atendido) VALUES(9601,5,'FLUJO','PENDIENTE',0);
            INSERT VentasDevueltasHistorial(VentaId,Movimiento,AreaOrigen,AreaDestino,Motivo,UsuarioId,UsuarioNombre,PerfilNombre,Proceso,Cliente,Servicio)
            VALUES(9601,'DEVOLUCION',N'Servicio al Cliente',N'Análisis','Revisar requisitos',2,'Servicio','Servicio','PRUEBA-DEV-ANALISIS','Cliente Prueba','PAQUETE DE FACTURACION');");
        foreach(var actor in new[] {new {Id=1,Profile=1},new {Id=5,Profile=4}})
        {
            var context=Context("ANALISIS",actor.Id,actor.Profile,"");
            var alert=Call(alerts,"Consultar",context);
            Check(((string)Property(alert,"Html")).Contains("gestiones=ANALISIS"),"El enlace real Gestionar ahora lleva a Ventas Devueltas de Análisis, perfil "+actor.Profile);
        }
    }

    private static void AnalysisServiceRoutingChecks()
    {
        Sql(@"INSERT GTCLIENTESSERVICIOS(sec,idCliente,idServicio,proceso,estado,estadoProceso,estadoEliminado,asignacionUsuario)
            VALUES(9701,1,54,'PRUEBA-FE-ANALISIS','PROCESADO',6,'NO',5),
                (9702,1,55,'PRUEBA-FIRMA-ANALISIS','PROCESADO',6,'NO',5),
                (9703,1,57,'PRUEBA-ANALISIS-NUEVA','PROCESADO',2,'NO',5),
                (9704,1,57,'PRUEBA-ANALISIS-RETORNO','PROCESADO',6,'NO',5);
            UPDATE GTCLIENTESSERVICIOS SET asignacionUsuario=5 WHERE sec=9601;
            INSERT GTFLUJOESTADO(idServicioFlujo,idReceptor,origen,estado,atendido)
                VALUES(9701,5,'FLUJO','PENDIENTE',0),(9702,5,'FLUJO','PENDIENTE',0);
            INSERT VentasDevueltasHistorial(VentaId,Movimiento,AreaOrigen,AreaDestino,Motivo,UsuarioId,UsuarioNombre,PerfilNombre,Proceso,Cliente,Servicio)
                VALUES(9701,'DEVOLUCION',N'Servicio al Cliente',N'Análisis','Revisar',2,'Servicio','Servicio','PRUEBA-FE-ANALISIS','Cliente Prueba','FACTURACION ELECTRONICA'),
                    (9702,'DEVOLUCION',N'Servicio al Cliente',N'Análisis','Revisar',2,'Servicio','Servicio','PRUEBA-FIRMA-ANALISIS','Cliente Prueba','FIRMA ELECTRONICA'),
                    (9704,'RETORNO',N'Comercial',N'Análisis','Atendido',3,'Comercial','Comercial','PRUEBA-ANALISIS-RETORNO','Cliente Prueba','SERVICIO GENERAL');");
        Func<int,int,string,string,DataTable> load=(user,profile,query,state)=> {
            Context("ANALISIS",user,profile,query);
            var page=new AspxMvc.GestionTributaria.PrincipalFlujo();
            Field(page,"txtNombreC",new Telerik.Web.UI.RadAutoCompleteBox());
            Field(page,"txtFiltroProceso",new System.Web.UI.WebControls.TextBox());
            foreach(string name in new[] {"ddlFiltroEstado","ddlFiltroResponsable","ddlFiltroServicio"})
            {
                var list=new System.Web.UI.WebControls.DropDownList();
                list.Items.Add(new System.Web.UI.WebControls.ListItem("Todos","0"));
                list.Items.Add(new System.Web.UI.WebControls.ListItem("Análisis","6"));
                list.SelectedValue=name=="ddlFiltroEstado" ? state : "0";
                Field(page,name,list);
            }
            Field(page,"dtpFechaDesde",new Telerik.Web.UI.RadDatePicker());
            Field(page,"dtpFechaHasta",new Telerik.Web.UI.RadDatePicker());
            var grid=new Telerik.Web.UI.RadGrid(); Field(page,"RadGrid1",grid);
            CallPage(page,"RadGrid1_NeedDataSource",null,null);
            return (DataTable)grid.DataSource;
        };
        foreach(var actor in new[] {new {Id=1,Profile=1},new {Id=5,Profile=4},new {Id=5,Profile=10}})
        {
            foreach(string state in new[] {"0","6"})
            {
                var rows=load(actor.Id,actor.Profile,"",state);
                Check(!rows.AsEnumerable().Any(r=>new[] {9601,9701,9702}.Contains(Convert.ToInt32(r["COD"]))),
                    "Flujo excluye paquete, facturación y firma devueltos desde Servicio al Cliente, perfil "+actor.Profile+", estado "+state);
                Check(rows.AsEnumerable().Any(r=>Convert.ToInt32(r["COD"])==9704)
                    && (state=="6" || rows.AsEnumerable().Any(r=>Convert.ToInt32(r["COD"])==9703)),
                    "Flujo conserva ventas propias de Análisis y sus retornos, perfil "+actor.Profile+", estado "+state);
            }
            var returned=load(actor.Id,actor.Profile,"gestiones=ANALISIS","0");
            Check(new[] {9601,9701,9702}.All(sale=>returned.AsEnumerable().Any(r=>Convert.ToInt32(r["COD"])==sale)),
                "Ventas Devueltas mantiene los tres servicios recibidos desde Servicio al Cliente, perfil "+actor.Profile);
        }
    }

    private static bool InReturnQueue(int sale, int state, int user)
    {
        string filter = (string)Call("AspxMvc.GestionTributaria.HistorialDevueltasService", "FiltroBandeja", "V", state, user, false);
        return Convert.ToInt32(Value("SELECT COUNT(*) FROM GTCLIENTESSERVICIOS V WHERE V.sec=" + sale + filter)) == 1;
    }

    private static void ReturnWorkflowChecks()
    {
        const string flow = "AspxMvc.VentasFlujoService";
        const string history = "AspxMvc.GestionTributaria.HistorialDevueltasService";
        const string electronic = "AspxMvc.GestionTributaria.FacturacionElectronicaFlujoService";
        Sql(@"INSERT Usuario(usu_secuencial,usu_nombre,usu_estado,tipoUsuario)
            VALUES(5,'Coordinador Análisis','A',4),(6,'Empleado Cobranza','A',14),(7,'Analista','A',10);
            INSERT GTCLIENTESSERVICIOS(sec,idCliente,idServicio,estado,estadoProceso,estadoEliminado,asignacionUsuario)
            VALUES(90,1,57,'PROCESADO',3,'NO',2),(91,1,55,'PROCESADO',10,'NO',2),(92,1,57,'PROCESADO',2,'NO',5);");
        Check(!InReturnQueue(90,3,2) && !InReturnQueue(91,3,2) && !InReturnQueue(92,6,5),
            "Las ventas generadas sin devolución no aparecen en Ventas Devueltas");
        Check(!(bool)Call(flow,"DevolverVenta",90,"SERVICIO_CLIENTE","No debe enviarse al propio departamento",2,0)
            && !(bool)Call(flow,"DevolverVenta",91,"SERVICIO_CLIENTE","No debe enviarse al propio departamento",2,0)
            && !(bool)Call(flow,"DevolverVenta",92,"ANALISIS","No debe enviarse al propio departamento",5,0),
            "El servidor rechaza devoluciones al propio departamento, incluidos los estados equivalentes");
        Check(!(bool)Call(flow,"RetornarAlOrigen",90,"No existe devolución",2), "No se inventa un origen para una venta normal");
        int sale = 100;
        foreach (var source in new[] { new { State=2, Service=57, User=5 }, new { State=3, Service=57, User=2 },
            new { State=10, Service=55, User=2 }, new { State=2, Service=55, User=5 } })
        {
            int sourceQueue = source.State == 2 ? 6 : 3;
            string sourceName = sourceQueue == 6 ? "Análisis" : "Servicio al Cliente";
            int[] targets = sourceQueue == 6 ? new[] { 7,11,3 } : new[] { 7,11,6 };
            foreach (int target in targets)
            {
                sale++;
                string targetCode = target == 7 ? "COMERCIAL" : target == 11 ? "COBRANZA" : target == 6 ? "ANALISIS" : "SERVICIO_CLIENTE";
                int receiver = target == 7 ? 3 : target == 11 ? 6 : target == 6 ? 5 : 2;
                string label = sourceName + " → " + targetCode + " (servicio " + source.Service + ")";
                Sql("INSERT GTCLIENTESSERVICIOS(sec,idCliente,idServicio,proceso,estado,estadoAprobado,estadoProceso,estadoEliminado,asignacionUsuario) VALUES("
                    + sale + ",1," + source.Service + ",'CICLO-" + sale + "','PROCESADO','APROBADO'," + source.State + ",'NO'," + source.User + ");");
                Check((bool)Call(flow,"DevolverVenta",sale,targetCode,"Solicitud de gestión",source.User,0), label + ": envío autorizado");
                int expectedState = target == 3 && source.Service == 55 ? 10 : target;
                Check(Convert.ToInt32(Value("SELECT estadoProceso FROM GTCLIENTESSERVICIOS WHERE sec=" + sale)) == expectedState
                    && (string)Value("SELECT TOP(1) Movimiento FROM VentasDevueltasHistorial WHERE VentaId=" + sale + " ORDER BY Id DESC") == "DEVOLUCION",
                    label + ": destino y movimiento correctos");
                Check(InReturnQueue(sale,target,receiver) && !InReturnQueue(sale,sourceQueue,source.User), label + ": sólo está en la bandeja receptora");
                var destinations = new System.Web.UI.WebControls.DropDownList();
                Call(history,"PrepararDestinos",destinations,sale,targetCode);
                Check((string)Call(history,"DepartamentoOrigen",sale) == sourceName && destinations.Items.Count == 3
                    && destinations.Items.FindByValue(targetCode) == null && destinations.Items[0].Text.Contains(sourceName)
                    && destinations.Items[0].Text.Contains("(origen)"), label + ": origen resaltado y propio departamento excluido");
                if (target == 3)
                {
                    if (source.Service == 55)
                    {
                        object[] taking = { sale, receiver, null };
                        Check((bool)Call(electronic,"TomarGestion",taking), label + ": Servicio al Cliente toma la gestión electrónica");
                    }
                    else Check((bool)Call(flow,"GestionarServicioCliente",sale,receiver,"3-GESTION"), label + ": Servicio al Cliente toma la gestión");
                }
                Check(!(bool)Call(flow,"RetornarAlOrigen",sale,"",receiver), label + ": exige respuesta antes de retornar");
                Check((bool)Call(flow,"RetornarAlOrigen",sale,"Gestión completada",receiver), label + ": retorna al origen real");
                int expectedReturn = source.State == 2 ? 6 : source.State;
                Check(Convert.ToInt32(Value("SELECT estadoProceso FROM GTCLIENTESSERVICIOS WHERE sec=" + sale)) == expectedReturn
                    && (string)Value("SELECT TOP(1) Movimiento FROM VentasDevueltasHistorial WHERE VentaId=" + sale + " ORDER BY Id DESC") == "RETORNO",
                    label + ": retorno independiente del tipo de servicio");
                Check(!InReturnQueue(sale,target,receiver) && InReturnQueue(sale,sourceQueue,source.User)
                    && Convert.ToInt32(Value("SELECT COUNT(*) FROM GTFLUJOESTADO WHERE idServicioFlujo=" + sale
                        + " AND idReceptor=" + receiver + " AND estado='PENDIENTE' AND ISNULL(atendido,0)=0")) == 0,
                    label + ": sale de la bandeja atendida y llega al origen");
            }
        }
    }

    private static void PendingChecks(string projectRoot)
    {
        string revision = "AspxMvc.GestionTributaria.VentaRevisionService";
        string history = "AspxMvc.GestionTributaria.HistorialDevueltasService";
        Sql(@"INSERT GTSERVICIOS(idServicio,descripcion) VALUES(56,'ACTUALIZACION RUC'),(57,'SERVICIO GENERAL');
            INSERT GTSERVICIOREQUISITOS(tipo,requisito) VALUES('EMPRESA','Requisito de Actualización RUC');
            INSERT GTSERVICIOSAREAS(idServicio,area,tipo) VALUES(56,CONVERT(varchar(50),SCOPE_IDENTITY()),'requisito');");
        string migration = File.ReadAllText(Path.Combine(projectRoot, "db", "20261013_002_requisitos_firma_natural_sociedad.sql"));
        Sql(migration);
        int catalogCount = Convert.ToInt32(Value("SELECT COUNT(*) FROM GTSERVICIOREQUISITOS"));
        int responsesCount = Convert.ToInt32(Value("SELECT COUNT(*) FROM GTSERVICIODEVREQ"));
        Sql(migration);
        Check(catalogCount == Convert.ToInt32(Value("SELECT COUNT(*) FROM GTSERVICIOREQUISITOS"))
            && responsesCount == Convert.ToInt32(Value("SELECT COUNT(*) FROM GTSERVICIODEVREQ")), "Migración de requisitos repetible sin duplicar catálogo ni respuestas");
        using (var db = new DB_9AE444_facturacionAvEntities())
        {
            var natural = (System.Collections.IList)Call(revision, "RequisitosFirmaServicio", db, 55, "NATURAL");
            var company = (System.Collections.IList)Call(revision, "RequisitosFirmaServicio", db, 55, "EMPRESA");
            Check(natural.Count == 4 && company.Count == 5, "Catálogo de firma carga 4 requisitos naturales y 5 de sociedad");
            Check(Convert.ToString(Property(natural[1], "Descripcion")) == "RUC de la persona natural"
                && Convert.ToString(Property(company[1], "Descripcion")) == "RUC de la empresa", "Cada tipo muestra su RUC y orden de requisitos correspondiente");
            Call(revision, "GuardarTipoFirma", db, 5, "EMPRESA");
        }
        Check((string)Call(revision, "TipoRequisitosFirma", 5) == "EMPRESA"
            && ((System.Collections.IList)Call(revision, "RequisitosFirma", 5)).Count == 5, "Una persona natural puede contratar firma de sociedad y conservarla al gestionar");
        using (var db = new DB_9AE444_facturacionAvEntities()) Call(revision, "GuardarTipoFirma", db, 5, "NATURAL");
        var restored = (System.Collections.IList)Call(revision, "RequisitosFirma", 5);
        Check(restored.Count == 4 && (bool)Property(restored[0], "Cumplido"), "Volver a natural muestra los nuevos requisitos y conserva la cédula cumplida");
        Check(Convert.ToInt32(Value("SELECT COUNT(*) FROM GTSERVICIOSAREAS WHERE idServicio=56 AND tipo='requisito'")) == 1
            && Convert.ToInt32(Value("SELECT COUNT(*) FROM GTSERVICIOSAREAS WHERE idServicio=55 AND tipo='requisito_legado'")) == 2, "Migración conserva requisitos antiguos y no altera Actualización RUC");
        Check((string)Call(history, "NombreDepartamento", "  ANALISIS ") == "Análisis", "Departamento de origen reconoce acentos, mayúsculas y espacios");
        var destinations = new System.Web.UI.WebControls.DropDownList();
        Call(history, "PrepararDestinos", destinations, 5, "SERVICIO_CLIENTE");
        Check(destinations.Items.Count == 3 && destinations.Items.FindByValue("SERVICIO_CLIENTE") == null
            && destinations.Items[0].Value == "COMERCIAL" && destinations.Items[0].Text.Contains("(origen)"), "Devolver excluye el propio departamento y prioriza el origen");

        Sql(@"INSERT Usuario(usu_secuencial,usu_nombre,usu_estado,tipoUsuario) VALUES(3,'Prueba Comercial','A',2),(4,'Prueba Servicio Dos','A',5);
            INSERT GTCLIENTESSERVICIOS(sec,idCliente,idServicio,estado,estadoProceso,estadoEliminado,asignacionUsuario,fechaRegistro,FechaVenta)
                VALUES(6,1,57,'PROCESADO',3,'NO',NULL,'20261012','20261012'),(7,1,57,'PROCESADO',3,'NO',NULL,'20250101','20250101');");
        string flow = "AspxMvc.VentasFlujoService";
        Check(!(bool)Call(flow, "GestionarServicioCliente", 6, 3, "3-GESTION"), "Comercial no cambia estados de Servicio al Cliente");
        Check((bool)Call(flow, "GestionarServicioCliente", 6, 2, "3-GESTION"), "Servicio al Cliente toma una gestión pendiente");
        Check((bool)Call(flow, "GestionarServicioCliente", 6, 4, "1"), "Otro empleado finaliza la gestión sin bloqueo por asignación");
        Check((bool)Call(flow, "GestionarServicioCliente", 6, 2, "3-GESTION"), "Otro empleado reabre la gestión finalizada");
        Check(!(bool)Call(flow, "GestionarServicioCliente", 6, 2, "6")
            && Convert.ToInt32(Value("SELECT estadoProceso FROM GTCLIENTESSERVICIOS WHERE sec=6")) == 3, "Cambiar a departamento requiere la devolución con motivo");
        Check((bool)Call(flow, "GestionarServicioCliente", 6, 2, "1")
            && Convert.ToInt32(Value("SELECT COUNT(*) FROM VentasDevueltasHistorial WHERE VentaId=6 AND Movimiento='FINALIZAR'")) == 2, "Finalizado guarda estado y auditoría de Servicio al Cliente");
        Check((bool)Call(flow, "GestionarServicioCliente", 6, 2, "3")
            && Value("SELECT asignacionUsuario FROM GTCLIENTESSERVICIOS WHERE sec=6") == DBNull.Value, "Reabrir como pendiente libera la asignación");
        Check((string)Call(history, "AreaEstado", 1) == "Finalizado", "Finalización no se presenta como devolución a otro departamento");
        object[] closedHistory = { 2, true, "", "", null, null, 0, int.MaxValue, 0, 6 };
        Check(((DataTable)Call(history, "Consultar", closedHistory)).Rows.Count == 0, "El historial de devoluciones no mezcla finalizaciones y reaperturas");
        Sql("INSERT GTFLUJOESTADO(idServicioFlujo,idReceptor,origen,estado,atendido) VALUES(6,2,'FLUJO','PENDIENTE',0);");
        Sql("UPDATE GTCLIENTESSERVICIOS SET estadoProceso=1 WHERE sec=5;");
        var noReturnAlert = Call("AspxMvc.GestionTributaria.AvisosRevisionService", "Consultar", Context("EXPERTICIA", 2, 5, ""));
        Check((string)Property(noReturnAlert, "Version") == "0", "Reabrir un servicio no genera una falsa alerta de devolución");
        using (var db = new DB_9AE444_facturacionAvEntities())
        using (var transaction = db.Database.BeginTransaction())
        {
            Call(history, "Registrar", db, 5, 1, 10, "REABRIR", "Prueba de reapertura", 2);
            transaction.Commit();
        }
        Check((string)Call(history, "DepartamentoOrigen", 5) == "Comercial", "La reapertura conserva el departamento del que vino la devolución");
        Check(Convert.ToInt32(Value("SELECT TOP(1) sec FROM GTCLIENTESSERVICIOS WHERE sec IN(6,7) ORDER BY sec DESC")) == 7, "La venta registrada después aparece primero aunque su fecha sea anterior");

        string mail = "AspxMvc.GestionTributaria.ClienteCorreoService";
        var message = new MimeKit.MimeMessage { MessageId = "prueba-envio@example.invalid", Subject = "PRUEBA", Date = DateTimeOffset.Now };
        message.From.Add(new MimeKit.MailboxAddress("Empleado", "empleado@example.invalid"));
        message.To.Add(new MimeKit.MailboxAddress("Cliente", "cliente@example.invalid"));
        message.Body = new MimeKit.TextPart("plain") { Text = "Correo de prueba local" };
        Call(mail, "PrepararEnvio", 2, 6, "empleado@example.invalid", message);
        Call(mail, "PrepararEnvio", 2, 6, "empleado@example.invalid", message);
        Check(Convert.ToInt32(Value("SELECT COUNT(*) FROM ClienteCorreoHistorial")) == 1, "Historial conserva el MIME del correo preparado sin duplicarlo");
        Call(mail, "MarcarEnvio", "empleado@example.invalid", message.MessageId, "ENVIADO");
        Check((string)Value("SELECT Estado FROM ClienteCorreoHistorial") == "ENVIADO"
            && Convert.ToInt32(Value("SELECT DATALENGTH(ContenidoMime) FROM ClienteCorreoHistorial")) > 0, "Historial distingue envío realizado y conserva el correo descargable");
        var reply = new MimeKit.MimeMessage { MessageId = "prueba-respuesta@example.invalid", InReplyTo = message.MessageId, Subject = "RE: PRUEBA", Date = DateTimeOffset.Now };
        reply.From.Add(new MimeKit.MailboxAddress("Cliente", "cliente@example.invalid"));
        reply.To.Add(new MimeKit.MailboxAddress("Empleado", "empleado@example.invalid"));
        reply.Body = new MimeKit.TextPart("plain") { Text = "Respuesta de prueba local" };
        Call(mail, "Guardar", 1, (int?)6, 2, "empleado@example.invalid", "EMAIL_IN", "RECIBIDO", reply);
        Check((string)Value("SELECT InReplyTo FROM ClienteCorreoHistorial WHERE Tipo='EMAIL_IN'") == message.MessageId, "Historial guarda respuestas vinculadas al correo original sin enviar mensajes reales");
    }
}
