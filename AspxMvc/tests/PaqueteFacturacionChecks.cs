// El runner incorpora los métodos reales de planes y cálculo; las dependencias externas quedan aisladas.
using System;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Web.UI;
using System.Web.UI.WebControls;
namespace AspxMvc.Datos
{
    public class GTSERVICIOS { public string descripcion; }
}

namespace AspxMvc
{
    public partial class GTVENTAS
    {
        private readonly Datos.GTSERVICIOS servicioPrueba = new Datos.GTSERVICIOS { descripcion = "PAQUETE DE FACTURACIÓN" };
        private readonly Panel pnlFacturacionElectronica = new Panel(), pnlPeriodosContenedor = new Panel(),
            pnlCantidadServicio = new Panel(), pnlOtroProveedorFacturacion = new Panel(), pnlConfiguracionEfact = new Panel(),
            pnlConsultaSaldoEfact = new Panel(), pnlAlertaSaldoEfact = new Panel(), pnlFacturasEmitir = new Panel();
        private readonly DropDownList ddlProveedorFacturacionElectronica = new DropDownList(), ddlIva = new DropDownList();
        private readonly TextBox txtValorSolicitar = new TextBox(), txtOtroProveedorFacturacion = new TextBox(),
            txtEfactDocumentosPersonalizados = new TextBox(), txtEfactMontoPersonalizado = new TextBox(),
            txtDetalle = new TextBox(), txtCantidad = new TextBox(), txtIdUsuarioEfact = new TextBox(), txtFacturasEmitir = new TextBox();
        private readonly Label lblMensaje = new Label(), lblIdVenta = new Label(), lblEfactDocumentos = new Label(),
            lblEfactSubtotal = new Label(), lblEfactIva = new Label(), lblEfactTotal = new Label(),
            lblEfactDescripcion = new Label(), lblEfactTarifa = new Label(), lblValorIva = new Label(),
            lblTotal = new Label(), lblSaldo = new Label(), lblSaldoDocumentosEfact = new Label(),
            lblAlertaSaldoEfact = new Label(), lblAvisoFacturasEfact = new Label();
        private readonly Button btnConsultarSaldoEfact = new Button();
        private readonly HiddenField hfFacturacionElectronicaPlan = new HiddenField();
        private readonly System.Web.UI.HtmlControls.HtmlGenericControl tituloPlanesFacturacion, ayudaPlanesFacturacion,
            proveedorPlanesFacturacion, documentosPlanesFacturacion, recargaPersonalizadaEfact, notaRecargaEfact;
        private readonly LinkButton btnEfact25 = new TarjetaPrueba(), btnEfact120 = new TarjetaPrueba(),
            btnEfact600 = new TarjetaPrueba(), btnEfactIlimitado = new TarjetaPrueba();
        private readonly ParserPrueba v = new ParserPrueba();
        private static int comprobaciones;

        public GTVENTAS()
        {
            foreach (string proveedor in new[] { "", "Facturador SRI", "Efact", "iConta", "Contifico", "Perseo", "Fenix", "__OTRO_PROVEEDOR__" })
                ddlProveedorFacturacionElectronica.Items.Add(new ListItem(proveedor, proveedor));
            ddlIva.Items.Add(new ListItem("15", "15"));
            tituloPlanesFacturacion = new System.Web.UI.HtmlControls.HtmlGenericControl("span");
            ayudaPlanesFacturacion = new System.Web.UI.HtmlControls.HtmlGenericControl("span");
            proveedorPlanesFacturacion = new System.Web.UI.HtmlControls.HtmlGenericControl("span");
            documentosPlanesFacturacion = new System.Web.UI.HtmlControls.HtmlGenericControl("span");
            recargaPersonalizadaEfact = new System.Web.UI.HtmlControls.HtmlGenericControl("div");
            notaRecargaEfact = new System.Web.UI.HtmlControls.HtmlGenericControl("div");
            foreach (TarjetaPrueba tarjeta in new[] { btnEfact25, btnEfact120, btnEfact600, btnEfactIlimitado })
                tarjeta.IniciarEstado();
        }

        private Datos.GTSERVICIOS ServicioSeleccionadoCotizacion() { return servicioPrueba; }
        private string NormalizarTextoCotizacion(string valor) { return GestionTributaria.FacturacionElectronicaFlujoService.Normalizar(valor); }
        private string FormatoCotizacion(decimal valor) { return valor.ToString("0.00", CultureInfo.CurrentCulture); }
        private void AplicarRestriccionesPagoServicio() { }
        private void ActualizarPrecioFacturasElectronicas() { }
        private decimal ObtenerBaseImponibleConDescuento() { return decimal.Parse(txtValorSolicitar.Text.Length == 0 ? "0" : txtValorSolicitar.Text); }
        private decimal PorcentajeIvaCotizacionActual() { return 15m; }
        private decimal AplicarRecargoPrioridadLegal(decimal total) { return total; }
        private decimal AplicarCondicionPago(decimal total) { return 0m; }
        private void ActualizarResumenCliente() { }
        private void ActualizarResumenValorOportunidad() { }

        private class ParserPrueba
        {
            public int validaNumInt(string valor) { int numero; return int.TryParse(valor, out numero) ? numero : 0; }
            public decimal validaNum(string valor) { return decimal.Parse(valor.Length == 0 ? "0" : valor); }
        }

        private sealed class TarjetaPrueba : LinkButton
        {
            public void IniciarEstado() { TrackViewState(); }
            public object GuardarEstado() { return SaveViewState(); }
            public void RestaurarEstado(object estado) { LoadViewState(estado); }
            public string Html()
            {
                using (StringWriter salida = new StringWriter())
                {
                    RenderControl(new HtmlTextWriter(salida));
                    return salida.ToString();
                }
            }
        }

        private static void Comprobar(bool condicion, string nombre)
        {
            if (!condicion) throw new Exception(nombre);
            comprobaciones++;
        }

        private void CambiarProveedor(string proveedor)
        {
            ddlProveedorFacturacionElectronica.SelectedValue = proveedor;
            ddlProveedorFacturacionElectronica_SelectedIndexChanged(null, EventArgs.Empty);
        }

        private void Seleccionar(string codigo)
        {
            facturacionElectronicaPlan_Command(null, new CommandEventArgs("", codigo));
        }

        public static void Main()
        {
            foreach (string cultura in new[] { "es-EC", "en-US" })
            {
                CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo(cultura);
                GTVENTAS pagina = new GTVENTAS();
                string[] proveedores = { "Efact", "Contifico", "iConta" };
                string[][] codigos = { new[] { "25", "120", "600", "ILIMITADO" }, new[] { "48", "120", "480" }, new[] { "25", "48", "120" } };
                decimal[][] precios = { new[] { 11.50m, 31.74m, 69m, 90m }, new[] { 26.65m, 53.17m, 80.47m }, new[] { 11.05m, 16.58m, 33.14m } };
                decimal[][] totales = { new[] { 11.50m, 31.74m, 69m, 90m }, new[] { 30.65m, 61.15m, 92.54m }, new[] { 12.71m, 19.07m, 38.11m } };
                for (int p = 0; p < proveedores.Length; p++)
                {
                    pagina.CambiarProveedor(proveedores[p]);
                    bool efact = p == 0;
                    Comprobar(pagina.recargaPersonalizadaEfact.Visible == efact && pagina.notaRecargaEfact.Visible == efact, "Visibilidad personalizada " + proveedores[p]);
                    Comprobar(pagina.btnEfactIlimitado.Visible == efact, "Solo Efact tiene cuarta tarjeta");
                    if (!efact)
                    {
                        Comprobar(pagina.hfFacturacionElectronicaPlan.Value == "" && pagina.txtValorSolicitar.Text == "", "Cambio elimina selección y precio anteriores");
                        Comprobar(!pagina.ProveedorFacturacionElectronicaValido(), "No guardar paquete sin seleccionar");
                        Comprobar(!pagina.txtDetalle.Text.Split(new[] { '\r', '\n' }).Any(EsDetallePlanFacturacion), "Sin detalle de paquete anterior");
                    }
                    PlanFacturacionElectronica[] planes = pagina.ObtenerPlanesProveedorFacturacion();
                    Comprobar(planes.Length == codigos[p].Length, "Cantidad de planes " + proveedores[p]);
                    LinkButton[] preciosTarjetas = { pagina.btnEfact25, pagina.btnEfact120, pagina.btnEfact600, pagina.btnEfactIlimitado };
                    for (int i = 0; i < planes.Length; i++)
                    {
                        Comprobar(preciosTarjetas[i].Text.Contains(pagina.FormatoUsdEfact(precios[p][i])), "Precio visible exacto");
                        pagina.Seleccionar(codigos[p][i]);
                        decimal subtotal = decimal.Parse(pagina.txtValorSolicitar.Text);
                        Comprobar(subtotal == (efact ? decimal.Round(precios[p][i] / 1.15m, 2, MidpointRounding.AwayFromZero) : precios[p][i]), "Base sin IVA exacta");
                        Comprobar(pagina.lblEfactTotal.Text == pagina.FormatoUsdEfact(totales[p][i]), "Total resumen exacto");
                        Comprobar(decimal.Parse(pagina.lblTotal.Text) == totales[p][i], "Total venta coincide con resumen");
                        Comprobar(pagina.lblEfactIva.Text == pagina.FormatoUsdEfact(totales[p][i] - subtotal), "IVA una sola vez");
                        Comprobar(pagina.lblEfactDocumentos.Text == planes[i].Documentos, "Documentos seleccionados");
                        pagina.PrepararDetalleProveedorFacturacionElectronica();
                        Comprobar(pagina.ProveedorFacturacionElectronicaValido(), "Selección válida para guardado");
                        Comprobar(GestionTributaria.FacturacionElectronicaFlujoService.ExtraerProveedorRegistrado(pagina.txtDetalle.Text) == proveedores[p], "Proveedor del detalle guardable");
                        Comprobar(efact
                            ? pagina.txtDetalle.Text.Split(new[] { '\r', '\n' }).Contains("recarga efact " + planes[i].Documentos.ToLowerInvariant())
                            : pagina.txtDetalle.Text.Contains(planes[i].Documentos) && pagina.txtDetalle.Text.Contains(pagina.FormatoUsdEfact(totales[p][i])),
                            "Detalle conserva el formato del proveedor y los documentos seleccionados");
                        Comprobar(pagina.txtDetalle.Text.Split(new[] { '\r', '\n' }).Count(EsDetallePlanFacturacion) == 1, "Un único paquete en detalle");
                        LinkButton[] botones = { pagina.btnEfact25, pagina.btnEfact120, pagina.btnEfact600, pagina.btnEfactIlimitado };
                        Comprobar(botones.Count(b => b.Visible && b.CssClass.Contains("is-selected")) == 1 && botones[i].Attributes["aria-pressed"] == "true", "Selección visual y accesible");
                        TarjetaPrueba original = (TarjetaPrueba)botones[i];
                        TarjetaPrueba postback = new TarjetaPrueba();
                        postback.IniciarEstado();
                        postback.RestaurarEstado(original.GuardarEstado());
                        string html = postback.Html();
                        Comprobar(html == original.Html(), "HTML completo sobrevive al postback");
                        Comprobar(html.Contains("<svg") && html.Contains("efact-plan-quantity") && html.Contains("efact-plan-unit")
                            && html.Contains("efact-plan-price") && html.Contains("efact-plan-copy"), "Tarjeta renderiza icono, cantidad, unidad, precio y descripción");
                        Comprobar(html.Contains(pagina.FormatoUsdEfact(precios[p][i]))
                            && html.Contains(codigos[p][i] == "ILIMITADO" ? "Ilimitados" : ">" + codigos[p][i] + "</strong>"), "Datos visibles correctos después del postback");
                        Comprobar(postback.CommandArgument == codigos[p][i] && postback.Attributes["aria-pressed"] == "true", "Acción y selección sobreviven al postback");
                        Console.WriteLine("PASS " + cultura + " " + proveedores[p] + " " + codigos[p][i] + " base=" + subtotal + " total=" + pagina.lblTotal.Text);
                    }
                }
                pagina.CambiarProveedor("Efact");
                Comprobar(pagina.hfFacturacionElectronicaPlan.Value == "25", "Volver a Efact reinicia su plan");
                pagina.txtEfactDocumentosPersonalizados.Text = "1000";
                pagina.facturacionElectronicaDocumentos_Changed(null, EventArgs.Empty);
                Comprobar(pagina.hfFacturacionElectronicaPlan.Value == "PERSONALIZADO" && pagina.lblEfactTotal.Text == "USD $65.00", "Recarga por documentos y mínimo masivo");
                pagina.txtEfactMontoPersonalizado.Text = 90m.ToString("0.00", CultureInfo.CurrentCulture);
                pagina.facturacionElectronicaMonto_Changed(null, EventArgs.Empty);
                Comprobar(pagina.txtEfactDocumentosPersonalizados.Text == "1500" && pagina.lblEfactTotal.Text == "USD $90.00", "Recarga por dinero");
                Comprobar(pagina.CalcularTotalEfactPorDocumentos(25) == 11.50m && pagina.CalcularTotalEfactPorDocumentos(120) == 31.74m && pagina.CalcularTotalEfactPorDocumentos(600) == 69m, "Tarifas Efact conservadas");
                pagina.CambiarProveedor("Contifico"); pagina.Seleccionar("480"); pagina.CambiarProveedor("iConta");
                Comprobar(pagina.ObtenerPlanFacturacionElectronica("480") == null, "No acepta plan de Contifico en iConta");
                pagina.txtEfactMontoPersonalizado.Text = "200"; pagina.facturacionElectronicaMonto_Changed(null, EventArgs.Empty);
                Comprobar(pagina.hfFacturacionElectronicaPlan.Value == "", "Otro proveedor no acepta recarga personalizada");
                foreach (string otro in new[] { "Facturador SRI", "Perseo", "Fenix", "__OTRO_PROVEEDOR__" })
                {
                    pagina.CambiarProveedor(otro);
                    Comprobar(!pagina.pnlConfiguracionEfact.Visible && !pagina.txtValorSolicitar.ReadOnly, "Otros proveedores mantienen precio manual");
                }
                pagina.txtValorSolicitar.Text = "100";
                pagina.CambiarProveedor("Contifico");
                Comprobar(pagina.txtValorSolicitar.Text == "" && pagina.hfFacturacionElectronicaPlan.Value == "", "No conserva precio manual al elegir proveedor con paquetes");
                pagina.servicioPrueba.descripcion = "FACTURACIÓN ELECTRÓNICA";
                pagina.CambiarProveedor("Contifico");
                Comprobar(pagina.ObtenerPlanesProveedorFacturacion().Length == 0 && !pagina.pnlConfiguracionEfact.Visible && !pagina.txtValorSolicitar.ReadOnly, "Facturación electrónica no muestra planes");
                pagina.CambiarProveedor("Efact");
                Comprobar(pagina.pnlConsultaSaldoEfact.Visible, "Facturación electrónica con Efact muestra panel de consulta de saldo");
                pagina.CambiarProveedor("Contifico");
                Comprobar(!pagina.pnlConsultaSaldoEfact.Visible, "Otro proveedor oculta panel de consulta de saldo");
            }
            Console.WriteLine(comprobaciones + " comprobaciones sin base de datos: OK");
        }
    }
}
