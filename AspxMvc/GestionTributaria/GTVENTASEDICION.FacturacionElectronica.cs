using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;
using System.Web.UI.WebControls;

namespace AspxMvc.GestionTributaria
{
    public partial class GTVENTASEDICION
    {
        private bool EsServicioElectronicoRevision()
        {
            string nombre = ddlServicios.SelectedItem == null ? "" : NormalizarNombreServicioEdicion(ddlServicios.SelectedItem.Text);
            return nombre.Contains("FACTURACION ELECTRONICA") || nombre.Contains("PAQUETE DE FACTURACION") || nombre.Contains("FIRMA ELECTRONICA");
        }

        private void ActualizarCamposRevision()
        {
            bool facturacion = EsFacturacionElectronicaSeleccionadaEdicion();
            ConfigurarProveedoresPaqueteFacturacionEdicion();
            pnlFechaDeclaracionSRI.Visible = pnlFechaDeclaracionMunicipio.Visible = !EsServicioFacturacionSeleccionadoEdicion();
            pnlFacturasEmitir.Visible = facturacion;
            lblTituloDetalleRevision.InnerText = facturacion ? "Detalle" : EsServicioFacturacionSeleccionadoEdicion() ? "Detalle" : "Detalle del servicio";
            pnlVencimientoServicio.Visible = EsServicioElectronicoRevision();
            lblDetalleRevision.InnerText = facturacion ? "Detalle:" : EsServicioFacturacionSeleccionadoEdicion() ? "Detalle:" : "Detalle del Servicio:";
            bool esEfactVenta = Clases.EfactApiFabrica.IntegracionHabilitada && facturacion && EsProveedorEfactSeleccionado();
            pnlConsultaSaldoEfact.Visible = esEfactVenta;
            if (esEfactVenta && string.IsNullOrWhiteSpace(txtIdUsuarioEfact.Text))
            {
                int cliId = ObtenerClienteIdEdicion();
                CargarIdUsuarioEfactClienteEdicion(cliId);
            }
            if (!esEfactVenta)
            {
                pnlAlertaSaldoEfact.Visible = false;
                lblAvisoFacturasEfact.Text = string.Empty;
            }
            if (facturacion)
            {
                divEspecificacionesFacturacionEdicion.Style["order"] = "1";
                divDetalleFacturacionEdicion.Style["order"] = "2";
                txtDetalle.Text = FacturacionElectronicaFlujoService.DetalleVisible(txtDetalle.Text);
                if (string.IsNullOrWhiteSpace(txtDetalle.Text)) txtDetalle.Text = "Emision de Factura";
            }
            else
            {
                divEspecificacionesFacturacionEdicion.Style.Remove("order");
                divDetalleFacturacionEdicion.Style.Remove("order");
            }
            if (pnlVencimientoServicio.Visible)
            {
                string servicio = ddlServicios.SelectedItem.Text;
                string duracion = txtDetalle.Text;
                string fecha = GestionTributaria.VentaRevisionService.VencimientoPredeterminado(
                    txtFechaVenta.SelectedDate ?? DateTime.Today, servicio, duracion).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
                if (string.IsNullOrWhiteSpace(txtVencimientoServicio.Text)
                    || txtVencimientoServicio.Text == Convert.ToString(ViewState["VencimientoAutomatico"]))
                    txtVencimientoServicio.Text = fecha;
                ViewState["VencimientoAutomatico"] = fecha;
            }
            if (EsPaqueteFacturacionSeleccionadoEdicion() && pnlConfiguracionEfact.Visible)
            {
                decimal total = v.validaNum(lblTotal.Text), iva = v.validaNum(lblValorIva.Text);
                lblEfactSubtotal.Text = FormatoUsdEfactEdicion(Math.Max(0m, total - iva));
                lblEfactIva.Text = FormatoUsdEfactEdicion(iva);
                lblEfactTotal.Text = FormatoUsdEfactEdicion(total);
            }
        }

        private bool CargarDatosRevisionVenta(int ventaId)
        {
            var datos = GestionTributaria.VentaRevisionService.Obtener(ventaId);
            txtFacturasEmitir.Text = datos.CantidadFacturasEmitir.HasValue ? datos.CantidadFacturasEmitir.Value.ToString() : "";
            ViewState["CantidadFacturasPrecioAutomatico"] = datos.CantidadFacturasEmitir;
            txtVencimientoServicio.Text = datos.FechaVencimientoServicio.HasValue
                ? datos.FechaVencimientoServicio.Value.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) : "";
            ViewState["VencimientoAutomatico"] = null;
            return datos.EsVentaDevoluciones;
        }

        private DateTime? LeerVencimientoRevision()
        {
            ActualizarCamposRevision();
            if (!EsServicioElectronicoRevision()) return null;
            DateTime fecha;
            if (!DateTime.TryParseExact(txtVencimientoServicio.Text, "yyyy-MM-dd", CultureInfo.InvariantCulture,
                DateTimeStyles.None, out fecha)) throw new InvalidOperationException("Ingrese una fecha de vencimiento válida.");
            return fecha.Date;
        }

        private int? LeerFacturasRevision()
        {
            if (!EsFacturacionElectronicaSeleccionadaEdicion()) return null;
            int cantidad;
            if (!int.TryParse(txtFacturasEmitir.Text, out cantidad) || cantidad <= 0)
                throw new InvalidOperationException("Ingrese la cantidad de facturas por emitir, mayor a cero.");
            return cantidad;
        }

        private void ActualizarPrecioFacturasElectronicas()
        {
            if (!EsFacturacionElectronicaSeleccionadaEdicion()) return;
            int cantidad;
            if (!int.TryParse(txtFacturasEmitir.Text, out cantidad) || cantidad <= 0) cantidad = 0;
            int anterior = ViewState["CantidadFacturasPrecioAutomatico"] == null
                ? 0 : Convert.ToInt32(ViewState["CantidadFacturasPrecioAutomatico"], CultureInfo.InvariantCulture);
            if (cantidad == anterior) return;
            txtValorSolicitar.Text = cantidad > 0
                ? (cantidad * GestionTributaria.VentaRevisionService.PrecioFacturaElectronicaSinIva).ToString("0.00", CultureInfo.CurrentCulture)
                : string.Empty;
            ViewState["CantidadFacturasPrecioAutomatico"] = cantidad > 0 ? (object)cantidad : null;
        }

        protected void txtFacturasEmitir_TextChanged(object sender, EventArgs e)
        {
            calculoTotal();
            if (Clases.EfactApiFabrica.IntegracionHabilitada && EsFacturacionElectronicaSeleccionadaEdicion() && EsProveedorEfactSeleccionado())
            {
                int facturas;
                if (!int.TryParse(txtFacturasEmitir.Text, out facturas) || facturas <= 0) facturas = 0;
                if (ViewState["EfactSaldoConsultado"] != null)
                {
                    long saldo = Convert.ToInt64(ViewState["EfactSaldoConsultado"], CultureInfo.InvariantCulture);
                    if (facturas > 0 && saldo < facturas)
                    {
                        string aviso = "Debe adquirir un paquete de facturación. El saldo en Efact (" + saldo + ") es menor a las " + facturas + " facturas por emitir.";
                        lblAlertaSaldoEfact.Text = aviso;
                        pnlAlertaSaldoEfact.Visible = true;
                        lblAvisoFacturasEfact.Text = "⚠️ " + aviso;
                        mostrarMensaje(aviso);
                    }
                    else
                    {
                        pnlAlertaSaldoEfact.Visible = false;
                        lblAvisoFacturasEfact.Text = string.Empty;
                    }
                }
                else if (!string.IsNullOrWhiteSpace(txtIdUsuarioEfact.Text))
                {
                    ConsultarSaldoEfactEnVenta(true);
                }
            }
        }

        private void GuardarDatosRevisionVenta(int ventaId)
        {
            using (var contexto = new Datos.DB_9AE444_facturacionAvEntities())
                GestionTributaria.VentaRevisionService.Guardar(contexto, ventaId, LeerFacturasRevision(),
                    LeerVencimientoRevision(), false);
        }


        private sealed class PlanFacturacionElectronicaEdicion
        {
            public string Codigo { get; set; }
            public int? CantidadDocumentos { get; set; }
            public string Documentos { get; set; }
            public decimal TotalConIva { get; set; }
            public string Descripcion { get; set; }
        }

        private static readonly PlanFacturacionElectronicaEdicion[] PlanesFacturacionElectronicaEdicion =
        {
            new PlanFacturacionElectronicaEdicion { Codigo = "25", CantidadDocumentos = 25, Documentos = "25 documentos", TotalConIva = 11.50m, Descripcion = "Una recarga simple para comenzar." },
            new PlanFacturacionElectronicaEdicion { Codigo = "120", CantidadDocumentos = 120, Documentos = "120 documentos", TotalConIva = 31.74m, Descripcion = "Equilibrio ideal para la operación diaria." },
            new PlanFacturacionElectronicaEdicion { Codigo = "600", CantidadDocumentos = 600, Documentos = "600 documentos", TotalConIva = 69.00m, Descripcion = "Mayor capacidad para una operación constante." },
            new PlanFacturacionElectronicaEdicion { Codigo = "ILIMITADO", CantidadDocumentos = null, Documentos = "Documentos ilimitados durante 1 año", TotalConIva = 90.00m, Descripcion = "Emisión ilimitada durante un año." }
        };

        private bool EsFacturacionElectronicaSeleccionadaEdicion()
        {
            string servicio = ddlServicios.SelectedItem == null ? string.Empty : ddlServicios.SelectedItem.Text;
            return NormalizarNombreServicioEdicion(servicio) == "FACTURACION ELECTRONICA";
        }

        private bool EsPaqueteFacturacionSeleccionadoEdicion()
        {
            string servicio = ddlServicios.SelectedItem == null ? string.Empty : ddlServicios.SelectedItem.Text;
            return NormalizarNombreServicioEdicion(servicio) == "PAQUETE DE FACTURACION";
        }

        private bool EsServicioFacturacionSeleccionadoEdicion()
        {
            return EsFacturacionElectronicaSeleccionadaEdicion() || EsPaqueteFacturacionSeleccionadoEdicion();
        }

        private string ProveedorFacturacionSeleccionadoEdicion()
        {
            return ddlProveedorFacturacionElectronica.SelectedValue == FacturacionElectronicaFlujoService.OtroProveedor
                ? txtOtroProveedorFacturacion.Text.Trim()
                : ddlProveedorFacturacionElectronica.SelectedValue;
        }

        private PlanFacturacionElectronicaEdicion ObtenerPlanFacturacionElectronicaEdicion(string codigo)
        {
            foreach (PlanFacturacionElectronicaEdicion plan in PlanesFacturacionElectronicaEdicion)
            {
                if (string.Equals(plan.Codigo, codigo, StringComparison.OrdinalIgnoreCase))
                    return plan;
            }
            return PlanesFacturacionElectronicaEdicion[0];
        }

        private string FormatoUsdEfactEdicion(decimal valor)
        {
            return "USD $" + valor.ToString("0.00", CultureInfo.InvariantCulture);
        }

        private decimal LeerDecimalEfactEdicion(string texto)
        {
            string valor = (texto ?? string.Empty).Replace("USD", string.Empty).Replace("$", string.Empty).Trim();
            decimal resultado;
            if (decimal.TryParse(valor, NumberStyles.Any, CultureInfo.CurrentCulture, out resultado))
                return resultado;
            if (decimal.TryParse(valor.Replace(",", "."), NumberStyles.Any, CultureInfo.InvariantCulture, out resultado))
                return resultado;
            return 0m;
        }

        private decimal TarifaEfactPorDocumentosEdicion(int documentos)
        {
            if (documentos <= 25) return 0.46m;
            if (documentos <= 48) return 17.66m / 48m;
            if (documentos <= 120) return 31.74m / 120m;
            if (documentos <= 240) return 44.16m / 240m;
            if (documentos <= 600) return 69.00m / 600m;
            return 0.06m;
        }

        private decimal CalcularTotalEfactPorDocumentosEdicion(int documentos)
        {
            documentos = Math.Max(10, documentos);
            decimal total = decimal.Round(documentos * TarifaEfactPorDocumentosEdicion(documentos), 2, MidpointRounding.AwayFromZero);
            if (documentos > 600 && total < 65m)
                total = 65m;
            return total;
        }

        private int CalcularDocumentosEfactPorMontoEdicion(decimal monto)
        {
            monto = Math.Max(4.60m, monto);
            decimal tarifa;
            int minimo;
            int maximo;

            if (monto < 9.57m)
            {
                tarifa = 0.46m; minimo = 10; maximo = 25;
            }
            else if (monto < 12.96m)
            {
                tarifa = 17.66m / 48m; minimo = 26; maximo = 48;
            }
            else if (monto < 22.26m)
            {
                tarifa = 31.74m / 120m; minimo = 49; maximo = 120;
            }
            else if (monto < 27.72m)
            {
                tarifa = 44.16m / 240m; minimo = 121; maximo = 240;
            }
            else if (monto < 65m)
            {
                tarifa = 69.00m / 600m; minimo = 241; maximo = 600;
            }
            else
            {
                tarifa = 0.06m; minimo = 601; maximo = int.MaxValue;
            }

            int documentos = (int)Math.Round(monto / tarifa, 0, MidpointRounding.AwayFromZero);
            documentos = Math.Max(minimo, documentos);
            if (maximo != int.MaxValue)
                documentos = Math.Min(maximo, documentos);
            return documentos;
        }

        private void ConfigurarFacturacionElectronicaEdicion()
        {
            ConfigurarProveedoresPaqueteFacturacionEdicion();
            bool visible = EsServicioFacturacionSeleccionadoEdicion();
            pnlFacturacionElectronica.Visible = visible;
            pnlPeriodosContenedor.Visible = !visible;

            if (!visible)
            {
                hfFacturacionElectronicaPlan.Value = string.Empty;
                pnlConfiguracionEfact.Visible = false;
                return;
            }

            pnlFacturacionElectronica.CssClass = "service-parameter-panel efact-config efact-config--full crm-section";
            if (string.IsNullOrWhiteSpace(ddlProveedorFacturacionElectronica.SelectedValue))
            {
                string proveedor = FacturacionElectronicaFlujoService.ExtraerProveedorRegistrado(txtDetalle.Text);
                if (!string.IsNullOrEmpty(proveedor) && ddlProveedorFacturacionElectronica.Items.FindByValue(proveedor) == null)
                {
                    ddlProveedorFacturacionElectronica.SelectedValue = FacturacionElectronicaFlujoService.OtroProveedor;
                    txtOtroProveedorFacturacion.Text = proveedor;
                }
                else
                    ddlProveedorFacturacionElectronica.SelectedValue = string.IsNullOrEmpty(proveedor) ? "Efact" : proveedor;
            }
            pnlOtroProveedorFacturacion.Visible = ddlProveedorFacturacionElectronica.SelectedValue == FacturacionElectronicaFlujoService.OtroProveedor;
            bool esEfact = EsPaqueteFacturacionSeleccionadoEdicion() && EsProveedorEfactSeleccionado();
            pnlConfiguracionEfact.Visible = esEfact;
            txtValorSolicitar.ReadOnly = esEfact;
            if (!esEfact)
            {
                hfFacturacionElectronicaPlan.Value = string.Empty;
                return;
            }
            bool tieneDetalleEfact = EsDetalleRecargaEfactEdicion(txtDetalle.Text);
            bool necesitaInicializar = string.IsNullOrWhiteSpace(hfFacturacionElectronicaPlan.Value);
            if (!necesitaInicializar)
                return;

            hfFacturacionElectronicaPlan.Value = InferirPlanFacturacionElectronicaEdicion();
            if (string.Equals(hfFacturacionElectronicaPlan.Value, "PERSONALIZADO", StringComparison.OrdinalIgnoreCase))
            {
                int documentos = ExtraerDocumentosFacturacionElectronicaEdicion();
                decimal total = decimal.Round(v.validaNum(txtValorSolicitar.Text) * 1.15m, 2, MidpointRounding.AwayFromZero);
                if (documentos <= 0)
                    documentos = CalcularDocumentosEfactPorMontoEdicion(total);
                AplicarSeleccionFacturacionElectronicaEdicion("PERSONALIZADO", documentos,
                    documentos + " documentos", total, "Recarga personalizada registrada.", false, false);
            }
            else
            {
                AplicarPlanFacturacionElectronicaEdicion(!tieneDetalleEfact, !tieneDetalleEfact);
            }
        }

        private void ConfigurarProveedoresPaqueteFacturacionEdicion()
        {
            bool paquete = EsPaqueteFacturacionSeleccionadoEdicion();
            string[] adicionales = { "Facturador SRI", "Perseo", "Fenix" };
            if (paquete)
            {
                foreach (string proveedor in adicionales)
                {
                    ListItem opcion = ddlProveedorFacturacionElectronica.Items.FindByValue(proveedor);
                    if (opcion != null) ddlProveedorFacturacionElectronica.Items.Remove(opcion);
                }
            }
            else
            {
                if (ddlProveedorFacturacionElectronica.Items.FindByValue("Facturador SRI") == null)
                    ddlProveedorFacturacionElectronica.Items.Insert(1, new ListItem("Facturador SRI"));
                if (ddlProveedorFacturacionElectronica.Items.FindByValue("Perseo") == null)
                    ddlProveedorFacturacionElectronica.Items.Insert(5, new ListItem("Perseo"));
                if (ddlProveedorFacturacionElectronica.Items.FindByValue("Fenix") == null)
                    ddlProveedorFacturacionElectronica.Items.Insert(6, new ListItem("Fenix"));
            }
        }

        private bool EsProveedorEfactSeleccionado()
        {
            return string.Equals(FacturacionElectronicaFlujoService
                .NormalizarProveedor(ddlProveedorFacturacionElectronica.SelectedValue), "Efact", StringComparison.OrdinalIgnoreCase);
        }

        private void LimpiarConfiguracionEfactEdicion(bool limpiarPrecio)
        {
            pnlConfiguracionEfact.Visible = false;
            hfFacturacionElectronicaPlan.Value = string.Empty;
            txtEfactDocumentosPersonalizados.Text = string.Empty;
            txtEfactMontoPersonalizado.Text = string.Empty;
            lblEfactDocumentos.Text = string.Empty;
            lblEfactSubtotal.Text = string.Empty;
            lblEfactIva.Text = string.Empty;
            lblEfactTotal.Text = string.Empty;
            lblEfactDescripcion.Text = string.Empty;
            lblEfactTarifa.Text = string.Empty;
            if (pnlConsultaSaldoEfact != null) pnlConsultaSaldoEfact.Visible = Clases.EfactApiFabrica.IntegracionHabilitada && EsFacturacionElectronicaSeleccionadaEdicion() && EsProveedorEfactSeleccionado();
            if (!EsProveedorEfactSeleccionado())
            {
                if (pnlAlertaSaldoEfact != null) pnlAlertaSaldoEfact.Visible = false;
                if (lblSaldoDocumentosEfact != null) lblSaldoDocumentosEfact.Text = string.Empty;
                if (lblAlertaSaldoEfact != null) lblAlertaSaldoEfact.Text = string.Empty;
                if (lblAvisoFacturasEfact != null) lblAvisoFacturasEfact.Text = string.Empty;
                ViewState["EfactSaldoConsultado"] = null;
            }
            txtDetalle.Text = string.Join(Environment.NewLine, (txtDetalle.Text ?? string.Empty)
                .Split(new[] { "\r\n", "\n", "\r" }, StringSplitOptions.RemoveEmptyEntries)
                .Select(a => a.Trim())
                .Where(a => !EsDetalleRecargaEfactEdicion(a))
                .ToArray());
            if (limpiarPrecio)
                txtValorSolicitar.Text = string.Empty;
        }

        private string InferirPlanFacturacionElectronicaEdicion()
        {
            string detalle = txtDetalle.Text ?? string.Empty;
            if (detalle.IndexOf("ilimit", StringComparison.OrdinalIgnoreCase) >= 0)
                return "ILIMITADO";
            if (detalle.IndexOf("600 documentos", StringComparison.OrdinalIgnoreCase) >= 0)
                return "600";
            if (detalle.IndexOf("120 documentos", StringComparison.OrdinalIgnoreCase) >= 0)
                return "120";
            if (detalle.IndexOf("25 documentos", StringComparison.OrdinalIgnoreCase) >= 0)
                return "25";
            if (EsDetalleRecargaEfactEdicion(detalle))
                return "PERSONALIZADO";

            decimal subtotal = v.validaNum(txtValorSolicitar.Text);
            if (Math.Abs(subtotal - 78.26m) <= 0.02m) return "ILIMITADO";
            if (Math.Abs(subtotal - 60m) <= 0.02m) return "600";
            if (Math.Abs(subtotal - 27.60m) <= 0.02m) return "120";
            return "25";
        }

        private int ExtraerDocumentosFacturacionElectronicaEdicion()
        {
            Match coincidencia = Regex.Match(txtDetalle.Text ?? string.Empty,
                @"(?:Recarga e-fact:\s*|recarga efact\s*)(\d+)\s+documentos", RegexOptions.IgnoreCase);
            int documentos;
            return coincidencia.Success && int.TryParse(coincidencia.Groups[1].Value, out documentos)
                ? documentos
                : 0;
        }

        private void AplicarPlanFacturacionElectronicaEdicion(bool recalcular, bool actualizarDetalle)
        {
            PlanFacturacionElectronicaEdicion plan =
                ObtenerPlanFacturacionElectronicaEdicion(hfFacturacionElectronicaPlan.Value);
            AplicarSeleccionFacturacionElectronicaEdicion(plan.Codigo, plan.CantidadDocumentos, plan.Documentos,
                plan.TotalConIva, plan.Descripcion, recalcular, actualizarDetalle);
        }

        private void AplicarSeleccionFacturacionElectronicaEdicion(string codigo, int? cantidadDocumentos,
            string documentos, decimal totalConIva, string descripcion, bool recalcular, bool actualizarDetalle)
        {
            hfFacturacionElectronicaPlan.Value = codigo;
            decimal subtotal = decimal.Round(totalConIva / 1.15m, 2, MidpointRounding.AwayFromZero);
            decimal iva = decimal.Round(totalConIva - subtotal, 2, MidpointRounding.AwayFromZero);

            ListItem opcionIva = ddlIva.Items.FindByValue("15");
            if (opcionIva != null)
                ddlIva.SelectedValue = "15";

            if (recalcular)
                txtValorSolicitar.Text = subtotal.ToString("0.##", CultureInfo.InvariantCulture);
            txtValorSolicitar.ReadOnly = true;
            txtEfactDocumentosPersonalizados.Text = cantidadDocumentos.HasValue
                ? cantidadDocumentos.Value.ToString(CultureInfo.InvariantCulture)
                : string.Empty;
            txtEfactMontoPersonalizado.Text = totalConIva.ToString("0.00", CultureInfo.InvariantCulture);

            lblEfactDocumentos.Text = documentos;
            lblEfactSubtotal.Text = FormatoUsdEfactEdicion(subtotal);
            lblEfactIva.Text = FormatoUsdEfactEdicion(iva);
            lblEfactTotal.Text = FormatoUsdEfactEdicion(totalConIva);
            lblEfactDescripcion.Text = descripcion;
            lblEfactTarifa.Text = cantidadDocumentos.HasValue && cantidadDocumentos.Value > 0
                ? FormatoUsdEfactEdicion(totalConIva / cantidadDocumentos.Value) + " por documento"
                : "Plan anual ilimitado";

            LinkButton[] botones = { btnEfact25, btnEfact120, btnEfact600, btnEfactIlimitado };
            string[] codigos = { "25", "120", "600", "ILIMITADO" };
            for (int i = 0; i < botones.Length; i++)
            {
                bool seleccionado = string.Equals(codigos[i], codigo, StringComparison.OrdinalIgnoreCase);
                botones[i].CssClass = "efact-plan-card" + (seleccionado ? " is-selected" : "");
                botones[i].Attributes["aria-pressed"] = seleccionado ? "true" : "false";
            }

            if (actualizarDetalle)
                ActualizarDetalleFacturacionElectronicaEdicion(documentos, totalConIva);

            if (recalcular)
                calculoTotal();
        }

        private void ActualizarDetalleFacturacionElectronicaEdicion(string documentos, decimal totalConIva)
        {
            List<string> lineas = new List<string>();
            string[] actuales = FacturacionElectronicaFlujoService.DetalleVisible(txtDetalle.Text)
                .Split(new[] { "\r\n", "\n", "\r" }, StringSplitOptions.RemoveEmptyEntries);

            foreach (string linea in actuales)
            {
                if (!EsDetalleRecargaEfactEdicion(linea))
                    lineas.Add(linea.Trim());
            }

            lineas.Add("recarga efact " + documentos.ToLowerInvariant());
            txtDetalle.Text = string.Join(Environment.NewLine, lineas.ToArray());
        }

        private static bool EsDetalleRecargaEfactEdicion(string detalle)
        {
            return (detalle ?? string.Empty).IndexOf("Recarga e-fact:", StringComparison.OrdinalIgnoreCase) >= 0
                || (detalle ?? string.Empty).IndexOf("recarga efact ", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private bool ProveedorFacturacionElectronicaValido()
        {
            return !string.IsNullOrEmpty(FacturacionElectronicaFlujoService
                .NormalizarProveedor(ProveedorFacturacionSeleccionadoEdicion()));
        }

        private void PrepararDetalleProveedorFacturacionElectronica()
        {
            if (EsServicioFacturacionSeleccionadoEdicion() && ProveedorFacturacionElectronicaValido())
                txtDetalle.Text = EsPaqueteFacturacionSeleccionadoEdicion() && EsProveedorEfactSeleccionado()
                    ? FacturacionElectronicaFlujoService.DetalleVisible(txtDetalle.Text)
                    : FacturacionElectronicaFlujoService.AplicarProveedor(
                        txtDetalle.Text, ProveedorFacturacionSeleccionadoEdicion());
        }

        protected void ddlProveedorFacturacionElectronica_SelectedIndexChanged(object sender, EventArgs e)
        {
            bool teniaConfiguracionEfact = !string.IsNullOrWhiteSpace(hfFacturacionElectronicaPlan.Value)
                || EsDetalleRecargaEfactEdicion(txtDetalle.Text);
            pnlOtroProveedorFacturacion.Visible = ddlProveedorFacturacionElectronica.SelectedValue == FacturacionElectronicaFlujoService.OtroProveedor;
            if (pnlConsultaSaldoEfact != null)
                pnlConsultaSaldoEfact.Visible = Clases.EfactApiFabrica.IntegracionHabilitada && EsFacturacionElectronicaSeleccionadaEdicion() && EsProveedorEfactSeleccionado();
            if (!EsProveedorEfactSeleccionado())
            {
                if (pnlAlertaSaldoEfact != null) pnlAlertaSaldoEfact.Visible = false;
                if (lblAvisoFacturasEfact != null) lblAvisoFacturasEfact.Text = string.Empty;
            }
            if (EsPaqueteFacturacionSeleccionadoEdicion() && EsProveedorEfactSeleccionado())
            {
                pnlConfiguracionEfact.Visible = true;
                txtValorSolicitar.ReadOnly = true;
                if (string.IsNullOrWhiteSpace(hfFacturacionElectronicaPlan.Value))
                    hfFacturacionElectronicaPlan.Value = "25";
                AplicarPlanFacturacionElectronicaEdicion(true, true);
            }
            else
            {
                LimpiarConfiguracionEfactEdicion(teniaConfiguracionEfact);
                txtValorSolicitar.ReadOnly = !EsFacturacionElectronicaSeleccionadaEdicion()
                    && !ProveedorFacturacionElectronicaValido() && !pnlOtroProveedorFacturacion.Visible;
                if (ProveedorFacturacionElectronicaValido() && !EsFacturacionElectronicaSeleccionadaEdicion())
                    lblMensaje.Text = "Ingrese manualmente el precio del servicio.";
                calculoTotal();
            }
            PrepararDetalleProveedorFacturacionElectronica();
        }

        protected void facturacionElectronicaPlan_Command(object sender, CommandEventArgs e)
        {
            if (!EsPaqueteFacturacionSeleccionadoEdicion() || !EsProveedorEfactSeleccionado())
                return;

            hfFacturacionElectronicaPlan.Value = Convert.ToString(e.CommandArgument, CultureInfo.InvariantCulture);
            AplicarPlanFacturacionElectronicaEdicion(true, true);
            AplicarRestriccionesPagoServicio();
        }

        protected void facturacionElectronicaDocumentos_Changed(object sender, EventArgs e)
        {
            if (!EsPaqueteFacturacionSeleccionadoEdicion() || !EsProveedorEfactSeleccionado())
                return;

            int documentos;
            if (!int.TryParse(txtEfactDocumentosPersonalizados.Text, out documentos) || documentos <= 0)
            {
                lblMensaje.Text = "Ingrese una cantidad válida de documentos.";
                return;
            }

            documentos = Math.Max(10, documentos);
            decimal total = CalcularTotalEfactPorDocumentosEdicion(documentos);
            AplicarSeleccionFacturacionElectronicaEdicion("PERSONALIZADO", documentos, documentos + " documentos",
                total, "Recarga personalizada calculada por cantidad de documentos.", true, true);
            lblMensaje.Text = documentos > 600
                ? "Se aplicó la tarifa masiva con recarga mínima de USD $65.00."
                : string.Empty;
            AplicarRestriccionesPagoServicio();
        }

        protected void facturacionElectronicaMonto_Changed(object sender, EventArgs e)
        {
            if (!EsPaqueteFacturacionSeleccionadoEdicion() || !EsProveedorEfactSeleccionado())
                return;

            decimal monto = LeerDecimalEfactEdicion(txtEfactMontoPersonalizado.Text);
            if (monto <= 0m)
            {
                lblMensaje.Text = "Ingrese un valor válido para la recarga.";
                return;
            }

            monto = Math.Max(4.60m, decimal.Round(monto, 2, MidpointRounding.AwayFromZero));
            int documentos = CalcularDocumentosEfactPorMontoEdicion(monto);
            AplicarSeleccionFacturacionElectronicaEdicion("PERSONALIZADO", documentos, documentos + " documentos",
                monto, "Recarga personalizada calculada desde el valor ingresado.", true, true);
            lblMensaje.Text = monto >= 65m
                ? "Se aplicó la tarifa masiva de USD $0.06 por documento."
                : string.Empty;
            AplicarRestriccionesPagoServicio();
        }

        private int ObtenerClienteIdEdicion()
        {
            if (txtNombreC != null && txtNombreC.Entries.Count > 0)
                return v.validaNumInt(txtNombreC.Entries[0].Value);
            return v.validaNumInt(lblIdCliente.Text);
        }

        protected void txtIdUsuarioEfact_TextChanged(object sender, EventArgs e)
        {
            ViewState["EfactSaldoConsultado"] = null;
            lblSaldoDocumentosEfact.Text = string.Empty;
            pnlAlertaSaldoEfact.Visible = false;
            lblAvisoFacturasEfact.Text = string.Empty;
            if (!string.IsNullOrWhiteSpace(txtIdUsuarioEfact.Text))
                ConsultarSaldoEfactEnVenta(false);
        }

        protected void btnConsultarSaldoEfact_Click(object sender, EventArgs e)
        {
            ConsultarSaldoEfactEnVenta(true);
        }

        private void CargarIdUsuarioEfactClienteEdicion(int clienteId)
        {
            if (!Clases.EfactApiFabrica.IntegracionHabilitada) return;

            if (clienteId <= 0)
            {
                txtIdUsuarioEfact.Text = string.Empty;
                lblSaldoDocumentosEfact.Text = string.Empty;
                pnlAlertaSaldoEfact.Visible = false;
                lblAvisoFacturasEfact.Text = string.Empty;
                ViewState["EfactSaldoConsultado"] = null;
                return;
            }
            try
            {
                long? idUsuario = FacturacionElectronicaFlujoService.ObtenerIdUsuarioEfact(clienteId);
                if (idUsuario.HasValue && idUsuario.Value > 0)
                {
                    txtIdUsuarioEfact.Text = idUsuario.Value.ToString(CultureInfo.InvariantCulture);
                    ConsultarSaldoEfactEnVenta(false);
                }
                else
                {
                    txtIdUsuarioEfact.Text = string.Empty;
                    lblSaldoDocumentosEfact.Text = "Cliente sin ID de usuario Efact registrado";
                    ViewState["EfactSaldoConsultado"] = null;
                }
            }
            catch { }
        }

        private bool ConsultarSaldoEfactEnVenta(bool mostrarMensajeUI)
        {
            if (!Clases.EfactApiFabrica.IntegracionHabilitada) return false;
            long idUsuario;
            if (!long.TryParse((txtIdUsuarioEfact.Text ?? string.Empty).Trim(), out idUsuario) || idUsuario <= 0)
            {
                int cliId = ObtenerClienteIdEdicion();
                if (cliId > 0)
                {
                    long? resId = FacturacionElectronicaFlujoService.ObtenerIdUsuarioEfact(cliId);
                    if (resId.HasValue && resId.Value > 0)
                    {
                        idUsuario = resId.Value;
                        txtIdUsuarioEfact.Text = idUsuario.ToString(CultureInfo.InvariantCulture);
                    }
                }
            }

            if (idUsuario <= 0)
            {
                ViewState["EfactSaldoConsultado"] = null;
                ViewState["EfactSaldoError"] = "Falta un vínculo Efact válido para el cliente seleccionado.";
                lblSaldoDocumentosEfact.Text = "Falta un vínculo Efact válido para el cliente seleccionado.";
                string aviso = "Falta un vínculo Efact válido para el cliente seleccionado para consultar el saldo de documentos.";
                lblAlertaSaldoEfact.Text = aviso;
                pnlAlertaSaldoEfact.Visible = true;
                if (mostrarMensajeUI) mostrarMensaje(aviso);
                return false;
            }
            try
            {
                var res = FacturacionElectronicaFlujoService.ConsultarSaldoEfact(idUsuario);
                if (res != null && res.ConsultaCorrecta && res.SaldoDocumentos.HasValue)
                {
                    long saldo = res.SaldoDocumentos.Value;
                    ViewState["EfactSaldoConsultado"] = saldo;
                    ViewState["EfactSaldoError"] = null;
                    lblSaldoDocumentosEfact.Text = "Saldo documental disponible: " + saldo + " documentos.";
                    int facturas;
                    int.TryParse(txtFacturasEmitir.Text, out facturas);
                    if (saldo <= 0)
                    {
                        string aviso = "No tienes documentos de facturación electrónica disponibles. Adquiere un paquete de facturación para continuar con la venta.";
                        lblAlertaSaldoEfact.Text = aviso;
                        pnlAlertaSaldoEfact.Visible = true;
                        lblAvisoFacturasEfact.Text = "⚠️ " + aviso;
                        if (mostrarMensajeUI) mostrarMensaje(aviso);
                    }
                    else if (facturas > 0 && saldo < facturas)
                    {
                        string aviso = "Saldo insuficiente: dispone de " + saldo + " documentos y la venta requiere " + facturas + " facturas. Adquiere un paquete de facturación para continuar con la venta.";
                        lblAlertaSaldoEfact.Text = aviso;
                        pnlAlertaSaldoEfact.Visible = true;
                        lblAvisoFacturasEfact.Text = "⚠️ " + aviso;
                        if (mostrarMensajeUI) mostrarMensaje(aviso);
                    }
                    else
                    {
                        pnlAlertaSaldoEfact.Visible = false;
                        lblAvisoFacturasEfact.Text = string.Empty;
                    }
                    return true;
                }
                else
                {
                    ViewState["EfactSaldoConsultado"] = null;
                    string err = res != null && !string.IsNullOrWhiteSpace(res.Mensaje) ? res.Mensaje : "No fue posible consultar el saldo en Efact.";
                    ViewState["EfactSaldoError"] = err;
                    lblSaldoDocumentosEfact.Text = err;
                    lblAlertaSaldoEfact.Text = err;
                    pnlAlertaSaldoEfact.Visible = true;
                    if (mostrarMensajeUI) mostrarMensaje(err);
                    return false;
                }
            }
            catch (Exception ex)
            {
                ViewState["EfactSaldoConsultado"] = null;
                string err = "Error al consultar saldo en Efact: " + ex.Message;
                ViewState["EfactSaldoError"] = err;
                lblSaldoDocumentosEfact.Text = err;
                lblAlertaSaldoEfact.Text = err;
                pnlAlertaSaldoEfact.Visible = true;
                if (mostrarMensajeUI) mostrarMensaje(err);
                return false;
            }
        }

        private bool ValidarSaldoDocumentosEfactVentaEdicion(out string errorMensaje)
        {
            errorMensaje = null;
            if (!Clases.EfactApiFabrica.IntegracionHabilitada) return true;
            if (!EsFacturacionElectronicaSeleccionadaEdicion() || !EsProveedorEfactSeleccionado())
                return true;

            long idUsuario;
            if (!long.TryParse((txtIdUsuarioEfact.Text ?? string.Empty).Trim(), out idUsuario) || idUsuario <= 0)
            {
                int cliId = ObtenerClienteIdEdicion();
                if (cliId > 0)
                {
                    long? resId = FacturacionElectronicaFlujoService.ObtenerIdUsuarioEfact(cliId);
                    if (resId.HasValue && resId.Value > 0)
                    {
                        idUsuario = resId.Value;
                        txtIdUsuarioEfact.Text = idUsuario.ToString(CultureInfo.InvariantCulture);
                    }
                }
            }

            if (idUsuario <= 0)
            {
                errorMensaje = "Falta un vínculo Efact válido para el cliente seleccionado.";
                lblAlertaSaldoEfact.Text = errorMensaje;
                pnlAlertaSaldoEfact.Visible = true;
                return false;
            }

            if (ViewState["EfactSaldoConsultado"] == null)
            {
                ConsultarSaldoEfactEnVenta(false);
            }

            if (ViewState["EfactSaldoConsultado"] == null)
            {
                string err = Convert.ToString(ViewState["EfactSaldoError"]);
                errorMensaje = !string.IsNullOrWhiteSpace(err) ? err : "Debe consultar y verificar el saldo de documentos en Efact antes de realizar la venta.";
                lblAlertaSaldoEfact.Text = errorMensaje;
                pnlAlertaSaldoEfact.Visible = true;
                return false;
            }

            long saldo = Convert.ToInt64(ViewState["EfactSaldoConsultado"], CultureInfo.InvariantCulture);
            int facturas;
            int.TryParse(txtFacturasEmitir.Text, out facturas);
            if (saldo <= 0)
            {
                errorMensaje = "No tienes documentos de facturación electrónica disponibles. Adquiere un paquete de facturación para continuar con la venta.";
                lblAlertaSaldoEfact.Text = errorMensaje;
                pnlAlertaSaldoEfact.Visible = true;
                lblAvisoFacturasEfact.Text = "⚠️ " + errorMensaje;
                return false;
            }
            if (facturas > 0 && saldo < facturas)
            {
                errorMensaje = "Saldo insuficiente: dispone de " + saldo + " documentos y la venta requiere " + facturas + " facturas. Adquiere un paquete de facturación para continuar con la venta.";
                lblAlertaSaldoEfact.Text = errorMensaje;
                pnlAlertaSaldoEfact.Visible = true;
                lblAvisoFacturasEfact.Text = "⚠️ " + errorMensaje;
                return false;
            }

            pnlAlertaSaldoEfact.Visible = false;
            lblAvisoFacturasEfact.Text = string.Empty;
            return true;
        }
    }
}
