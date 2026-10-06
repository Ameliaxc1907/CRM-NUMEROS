// Ejecutar contra una base LocalDB desechable con el esquema de pruebas.
// No utiliza la configuración ni los datos del sistema publicado.
using System;
using System.Data;
using System.Data.SqlClient;
using System.IO;
using System.Reflection;
using System.Web;
using System.Web.SessionState;
using AspxMvc.Datos;

internal static class RevisionVentasChecks
{
    private static int checks;
    private static readonly Assembly App = typeof(DB_9AE444_facturacionAvEntities).Assembly;
    private static string Connection;
    private static object Call(string type, string method, params object[] args)
    {
        try { return App.GetType(type, true).GetMethod(method, BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic).Invoke(null, args); }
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
    private static void Field(object page, string name, object value)
    { page.GetType().GetField(name, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance).SetValue(page, value); }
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
        Field(page, "txtFechaVenta", new Telerik.Web.UI.RadDatePicker { SelectedDate = new DateTime(2026,10,5) });
        var duration = new System.Web.UI.WebControls.DropDownList(); duration.Items.Add("7 días"); Field(page, "ddlCotParam1", duration);
        var update = page.GetType().GetMethod("ActualizarCamposRevision", BindingFlags.Instance | BindingFlags.NonPublic);
        update.Invoke(page, null);
        Check(!sri.Visible && !municipality.Visible, "Facturación oculta ambas fechas de declaración");
        Check(invoices.Visible && title.InnerText == "Emisión de factura:" && heading.InnerText == "Emisión de factura", "Facturación muestra cantidad y ambos títulos Emisión de factura");
        Check(date.Text == "2026-10-20", "Venta propone vencimiento automático editable");
        date.Text = "2026-11-01"; update.Invoke(page, null);
        Check(date.Text == "2026-11-01", "El formulario conserva el vencimiento manual");
        services.SelectedValue = "55"; date.Text = ""; update.Invoke(page, null);
        Check(!invoices.Visible && sri.Visible && municipality.Visible && expiry.Visible, "Cantidad exclusiva de facturación; firma conserva sus campos");
        Check(date.Text == "2026-10-12", "Formulario de firma utiliza la duración seleccionada");
        services.SelectedValue = "0"; update.Invoke(page, null);
        Check(!invoices.Visible && !expiry.Visible && title.InnerText == "Detalle del Servicio:", "Otros servicios conservan su presentación");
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
            if (connection.DataSource != @"(localdb)\MSSQLLocalDB" || connection.InitialCatalog != "CRM_Revision_20261005_Checks")
                throw new InvalidOperationException("Las pruebas requieren la base LocalDB desechable CRM_Revision_20261005_Checks.");
            Sql("DELETE VentasDevueltasHistorial; DELETE GTORDENESDEVOLUCIONES; DELETE GTFLUJOESTADO; DELETE GTSERVICIODEVREQ; DELETE GTSERVICIOREQUISITOS; DELETE PERFILES; DELETE MENUACCESO; DELETE MENU; DELETE GTCLIENTESSERVICIOS; DELETE GTSERVICIOS; DELETE CLIENTES; DELETE Usuario;");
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
            for (int i = 1; i <= 3; i++)
            {
                Call("AspxMvc.VentasFlujoService", "PrepararVentaNueva", i, 1);
                Check(Convert.ToInt32(Value("SELECT COUNT(*) FROM GTORDENESDEVOLUCIONES WHERE VentaId=" + i)) == 1, "Orden creada con condición de pago " + i);
                Check(Convert.ToInt32(Value("SELECT estadoProceso FROM GTCLIENTESSERVICIOS WHERE sec=" + i)) == 6, "Venta disponible en Análisis con condición " + i);
            }
            Check((bool)Call(orders, "CrearOrdenDesdeVentaRegistrada", 1, 1), "Reintento de enrutamiento aceptado");
            Check(Convert.ToInt32(Value("SELECT COUNT(*) FROM GTORDENESDEVOLUCIONES WHERE VentaId=1")) == 1, "Reintento no duplica la orden");
            Check(!(bool)Call(orders, "CrearOrdenDesdeVentaRegistrada", 4, 1), "Venta fuera de Venta Devoluciones no crea orden");
            var data = (DataTable)Call(orders, "ConsultarOrdenes", "", "PRUEBA-1", "", 0, null, null, 1);
            Check(data.Rows.Count == 1 && Convert.ToDecimal(data.Rows[0]["ValorSolicitado"]) == 2000m, "Orden carga valor solicitado 2000 desde la venta");
            Sql(@"INSERT GTSERVICIOREQUISITOS(sec,tipo,requisito) VALUES(1,'NATURAL','Cédula de identidad'),(2,'NATURAL','Foto del solicitante');
                INSERT GTSERVICIODEVREQ(idClientesServicios,idDevolucionRequisitos,estado) VALUES(5,1,1),(5,2,0);
                INSERT GTFLUJOESTADO(sec,idServicioFlujo,idReceptor,origen,estado,atendido) VALUES(1,1,2,'FLUJO','PENDIENTE',0),(2,5,2,'FLUJO','PENDIENTE',0);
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
            File.WriteAllText(Path.Combine(Path.GetTempPath(), "crm_revision_tests_0510", "alert.json"),
                new System.Web.Script.Serialization.JavaScriptSerializer().Serialize(alert));
            var denied = Context("EXPERTICIA", 3, 9, "accion=historial&venta=1");
            var handler = new AspxMvc.GestionTributaria.RevisionVentasHandler();
            handler.ProcessRequestAsync(denied).GetAwaiter().GetResult();
            Check(denied.Response.StatusCode == 403, "El endpoint rechaza el historial sin permiso");
            Console.WriteLine("COMPLETADO: " + checks + " comprobaciones.");
            return 0;
        }
        catch (Exception ex) { Console.Error.WriteLine(ex); return 1; }
    }
}
