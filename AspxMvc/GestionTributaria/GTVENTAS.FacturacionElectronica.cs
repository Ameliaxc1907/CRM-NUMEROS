using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Web.UI;
using System.Web.UI.WebControls;

namespace AspxMvc
{
    public partial class GTVENTAS
    {
        protected GestionTributaria.VentaElectronicaDatos datosElectronicos;
        protected System.Web.UI.HtmlControls.HtmlGenericControl pnlFirmaEleccion;
        protected System.Web.UI.WebControls.Literal requisitosFirmaNatural, requisitosFirmaJuridica;

        private void PrepararDatosElectronicos()
        {
            bool electronico = EsServicioFacturacionSeleccionado();
            datosElectronicos.Visible = electronico;
            if (electronico)
            {
                string nombre = txtNombreC.Entries.Count > 0 ? txtNombreC.Entries[0].Text : string.Empty;
                int actor = v.validaNumInt(Convert.ToString(Session["userId"]));
                string asesor = db.Usuario.Where(u => u.usu_secuencial == actor).Select(u => u.usu_nombre).FirstOrDefault();
                datosElectronicos.Configurar(EsPaqueteFacturacionSeleccionado(), txtFechaVenta.SelectedDate ?? DateTime.Today,
                    asesor, nombre, ProveedorFacturacionSeleccionado(), txtFechaVenta.ClientID);
                datosElectronicos.ControlCantidadFacturas = txtFacturasEmitir.ClientID;
                if (EsPaqueteFacturacionSeleccionado()) pnlRequisitos.Visible = false;
            }
            pnlFirmaEleccion.Visible = ddlTipoRequisitosFirma.Visible;
            if (pnlFirmaEleccion.Visible)
            {
                pnlFirmaEleccion.Attributes["data-tipo"] = ddlTipoRequisitosFirma.SelectedValue;
                int id = v.validaNumInt(ddlServicios.SelectedValue);
                requisitosFirmaNatural.Text = ListaFirma(id, "NATURAL");
                requisitosFirmaJuridica.Text = ListaFirma(id, "EMPRESA");
            }
        }

        private string ListaFirma(int servicio, string tipo)
        {
            return "<ul>" + string.Join("", GestionTributaria.VentaRevisionService.RequisitosFirmaServicio(db, servicio, tipo)
                .Select(r => "<li>" + System.Web.HttpUtility.HtmlEncode(r.Descripcion) + "</li>")) + "</ul>";
        }

        private bool EsServicioElectronicoRevision()
        {
            string nombre = ddlServicios.SelectedItem == null ? "" : NormalizarTextoCotizacion(ddlServicios.SelectedItem.Text);
            return nombre.Contains("FACTURACION ELECTRONICA") || nombre.Contains("PAQUETE DE FACTURACION") || nombre.Contains("FIRMA ELECTRONICA");
        }

        private void ActualizarCamposRevision()
        {
            bool facturacion = EsFacturacionElectronicaSeleccionada();
            ConfigurarProveedoresPaqueteFacturacion();
            pnlFechaDeclaracionSRI.Visible = pnlFechaDeclaracionMunicipio.Visible = !EsServicioFacturacionSeleccionado();
            pnlFacturasEmitir.Visible = facturacion;
            lblTituloDetalleRevision.InnerText = facturacion ? "Detalle" : EsServicioFacturacionSeleccionado() ? "Detalle" : "Detalle del servicio";
            pnlVencimientoServicio.Visible = EsServicioElectronicoRevision();
            bool esEfactVenta = Clases.EfactApiFabrica.IntegracionHabilitada && facturacion && EsProveedorEfactSeleccionado();
            pnlConsultaSaldoEfact.Visible = esEfactVenta;
            if (esEfactVenta && string.IsNullOrWhiteSpace(txtIdUsuarioEfact.Text))
            {
                int cliId = ObtenerClienteIdFacturacion();
                CargarIdUsuarioEfactCliente(cliId);
            }
            if (!esEfactVenta)
            {
                pnlAlertaSaldoEfact.Visible = false;
                lblAvisoFacturasEfact.Text = string.Empty;
            }
            if (facturacion)
            {
                lblDetalleTitle.InnerText = "Detalle:";
                divEspecificaciones.Style["order"] = "1";
                divDetalleFacturacion.Style["order"] = "2";
                txtDetalle.Text = GestionTributaria.FacturacionElectronicaFlujoService.DetalleVisible(txtDetalle.Text);
                if (NormalizarTextoCotizacion(txtDetalle.Text) == "EMISION DE FACTURA")
                    txtDetalle.Text = string.Empty;
                if (string.IsNullOrWhiteSpace(txtEspecificaciones.Text))
                    txtEspecificaciones.Text = "Emisión de factura";
            }
            else
            {
                divEspecificaciones.Style.Remove("order");
                divDetalleFacturacion.Style.Remove("order");
                if (EsServicioFacturacionSeleccionado()) lblDetalleTitle.InnerText = "Detalle:";
                else if (lblDetalleTitle.InnerText == "Emisión de factura:" || lblDetalleTitle.InnerText == "Detalle:") lblDetalleTitle.InnerText = "Detalle del Servicio:";
            }
            if (pnlVencimientoServicio.Visible)
            {
                string servicio = ddlServicios.SelectedItem.Text;
                string duracion = servicio.ToUpperInvariant().Contains("FIRMA") && ddlCotParam1.SelectedItem != null
                    ? ddlCotParam1.SelectedItem.Text : "";
                string fecha = GestionTributaria.VentaRevisionService.VencimientoPredeterminado(
                    txtFechaVenta.SelectedDate ?? DateTime.Today, servicio, duracion).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
                if (string.IsNullOrWhiteSpace(txtVencimientoServicio.Text)
                    || txtVencimientoServicio.Text == Convert.ToString(ViewState["VencimientoAutomatico"]))
                    txtVencimientoServicio.Text = fecha;
                ViewState["VencimientoAutomatico"] = fecha;
            }
            if (EsPaqueteFacturacionSeleccionado() && pnlConfiguracionEfact.Visible)
            {
                decimal total = v.validaNum(lblTotal.Text), iva = v.validaNum(lblValorIva.Text);
                lblEfactSubtotal.Text = FormatoUsdEfact(Math.Max(0m, total - iva));
                lblEfactIva.Text = FormatoUsdEfact(iva);
                lblEfactTotal.Text = FormatoUsdEfact(total);
            }
        }

        private void CargarDatosRevisionVenta(int ventaId)
        {
            if (EsServicioFacturacionSeleccionado()) datosElectronicos.CargarVenta(ventaId, EsPaqueteFacturacionSeleccionado());
            var datos = GestionTributaria.VentaRevisionService.Obtener(ventaId);
            txtFacturasEmitir.Text = datos.CantidadFacturasEmitir.HasValue ? datos.CantidadFacturasEmitir.Value.ToString() : "";
            ViewState["CantidadFacturasPrecioAutomatico"] = datos.CantidadFacturasEmitir;
            txtVencimientoServicio.Text = datos.FechaVencimientoServicio.HasValue
                ? datos.FechaVencimientoServicio.Value.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) : "";
            ViewState["VencimientoAutomatico"] = null;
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
            if (!EsFacturacionElectronicaSeleccionada()) return null;
            int cantidad = datosElectronicos.CantidadFacturas;
            txtFacturasEmitir.Text = cantidad.ToString(CultureInfo.InvariantCulture);
            if (cantidad <= 0)
                throw new InvalidOperationException("Ingrese la cantidad de facturas por emitir, mayor a cero.");
            return cantidad;
        }

        private void ActualizarPrecioFacturasElectronicas()
        {
            if (!EsFacturacionElectronicaSeleccionada()) return;
            int cantidad = datosElectronicos.CantidadFacturas;
            txtFacturasEmitir.Text = cantidad.ToString(CultureInfo.InvariantCulture);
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
            if (Clases.EfactApiFabrica.IntegracionHabilitada && EsFacturacionElectronicaSeleccionada() && EsProveedorEfactSeleccionado())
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
                    LeerVencimientoRevision(), EsModoDevoluciones());
        }


        private void ActualizarDetallePeriodoRevision()
        {
            if (!EsModoDevoluciones() || Convert.ToBoolean(ViewState["DetallePeriodoManual"] ?? false)) return;
            var periodo = new Datos.GTCLIENTESSERVICIOS { idServicio = v.validaNumInt(ddlServicios.SelectedValue) };
            if (UsaAnioFiscal(periodo.idServicio.GetValueOrDefault()) && !EsAnioFiscalValido(txtProyeccionAnioFiscal.SelectedDate))
            {
                if (txtDetalle.Text == Convert.ToString(ViewState["DetallePeriodoAutomatico"])) txtDetalle.Text = string.Empty;
                ViewState.Remove("DetallePeriodoAutomatico");
                return;
            }
            AplicarPeriodoVenta(periodo);
            string detalle = UsaAnioFiscal(periodo.idServicio.GetValueOrDefault())
                ? GestionTributaria.VentaRevisionService.DetallePeriodo(periodo.anio, "1", periodo.anio, "12")
                : GestionTributaria.VentaRevisionService.DetallePeriodo(periodo.anio, periodo.mes, periodo.anioHasta, periodo.mesHasta);
            if (string.IsNullOrEmpty(detalle)) return;
            string anterior = Convert.ToString(ViewState["DetallePeriodoAutomatico"]);
            if (string.IsNullOrWhiteSpace(txtDetalle.Text) || txtDetalle.Text == anterior
                || txtDetalle.Text.StartsWith("Elaboración y presentación", StringComparison.OrdinalIgnoreCase))
                txtDetalle.Text = detalle;
            ViewState["DetallePeriodoAutomatico"] = detalle;
            txtDetalle.ReadOnly = false;
        }

        private string ObtenerDetallePeriodoRevision()
        {
            ActualizarDetallePeriodoRevision();
            return txtDetalle.Text;
        }

        private int ObtenerClienteIdFacturacion()
        {
            return txtNombreC != null && txtNombreC.Entries.Count > 0 ? v.validaNumInt(txtNombreC.Entries[0].Value) : 0;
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

        private void CargarIdUsuarioEfactCliente(int clienteId)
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
                long? idUsuario = GestionTributaria.FacturacionElectronicaFlujoService.ObtenerIdUsuarioEfact(clienteId);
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
                int cliId = ObtenerClienteIdFacturacion();
                if (cliId > 0)
                {
                    long? resId = GestionTributaria.FacturacionElectronicaFlujoService.ObtenerIdUsuarioEfact(cliId);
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
                var res = GestionTributaria.FacturacionElectronicaFlujoService.ConsultarSaldoEfact(idUsuario);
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

        private bool ValidarSaldoDocumentosEfactVenta(out string errorMensaje)
        {
            errorMensaje = null;
            if (!Clases.EfactApiFabrica.IntegracionHabilitada) return true;
            if (!EsFacturacionElectronicaSeleccionada() || !EsProveedorEfactSeleccionado())
                return true;

            long idUsuario;
            if (!long.TryParse((txtIdUsuarioEfact.Text ?? string.Empty).Trim(), out idUsuario) || idUsuario <= 0)
            {
                int cliId = ObtenerClienteIdFacturacion();
                if (cliId > 0)
                {
                    long? resId = GestionTributaria.FacturacionElectronicaFlujoService.ObtenerIdUsuarioEfact(cliId);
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

        private sealed class PlanFacturacionElectronica
        {
            public string Codigo { get; set; }
            public int? CantidadDocumentos { get; set; }
            public string Documentos { get; set; }
            public decimal TotalConIva { get; set; }
            public decimal? PrecioSinIva { get; set; }
            public string TextoTarjeta { get; set; }
            public string Descripcion { get; set; }
        }

        private static readonly PlanFacturacionElectronica[] PlanesFacturacionElectronica =
        {
            new PlanFacturacionElectronica { Codigo = "25", CantidadDocumentos = 25, Documentos = "25 documentos", TotalConIva = 11.50m, TextoTarjeta = "Recarga inicial", Descripcion = "Una recarga simple para comenzar." },
            new PlanFacturacionElectronica { Codigo = "120", CantidadDocumentos = 120, Documentos = "120 documentos", TotalConIva = 31.74m, TextoTarjeta = "Recomendado", Descripcion = "Equilibrio ideal para la operación diaria." },
            new PlanFacturacionElectronica { Codigo = "600", CantidadDocumentos = 600, Documentos = "600 documentos", TotalConIva = 69.00m, TextoTarjeta = "Operación constante", Descripcion = "Mayor capacidad para una operación constante." },
            new PlanFacturacionElectronica { Codigo = "ILIMITADO", CantidadDocumentos = null, Documentos = "Documentos ilimitados durante 1 año", TotalConIva = 90.00m, TextoTarjeta = "Mayor ahorro", Descripcion = "Emisión ilimitada durante un año." }
        };

        private static readonly Dictionary<string, PlanFacturacionElectronica[]> PlanesPorProveedorFacturacion =
            new Dictionary<string, PlanFacturacionElectronica[]>(StringComparer.OrdinalIgnoreCase)
            {
                { "Efact", PlanesFacturacionElectronica },
                { "Contifico", new[] { CrearPaqueteFacturacion(48, 26.65m), CrearPaqueteFacturacion(120, 53.17m), CrearPaqueteFacturacion(480, 80.47m) } },
                { "iConta", new[] { CrearPaqueteFacturacion(25, 11.05m), CrearPaqueteFacturacion(48, 16.58m), CrearPaqueteFacturacion(120, 33.14m) } }
            };

        private static PlanFacturacionElectronica CrearPaqueteFacturacion(int documentos, decimal precioSinIva)
        {
            return new PlanFacturacionElectronica
            {
                Codigo = documentos.ToString(CultureInfo.InvariantCulture), CantidadDocumentos = documentos,
                Documentos = documentos + " documentos", PrecioSinIva = precioSinIva,
                TotalConIva = precioSinIva + decimal.Round(precioSinIva * 0.15m, 2, MidpointRounding.AwayFromZero),
                TextoTarjeta = "Precio sin IVA", Descripcion = "Paquete de " + documentos + " documentos."
            };
        }

        private PlanFacturacionElectronica[] ObtenerPlanesProveedorFacturacion()
        {
            PlanFacturacionElectronica[] planes;
            return EsPaqueteFacturacionSeleccionado() && PlanesPorProveedorFacturacion.TryGetValue(
                ddlProveedorFacturacionElectronica.SelectedValue, out planes) ? planes : new PlanFacturacionElectronica[0];
        }

        private PlanFacturacionElectronica ObtenerPlanFacturacionElectronica(string codigo)
        {
            PlanFacturacionElectronica[] planes = ObtenerPlanesProveedorFacturacion();
            foreach (PlanFacturacionElectronica plan in planes)
            {
                if (string.Equals(plan.Codigo, codigo, StringComparison.OrdinalIgnoreCase))
                    return plan;
            }
            return EsProveedorEfactSeleccionado() && planes.Length > 0 ? planes[0] : null;
        }

        private string ContenidoTarjetaPlanFacturacion(PlanFacturacionElectronica plan, int indice)
        {
            string[] iconos =
            {
                "<path d=\"M7 3h10v18l-2-1.5L13 21l-2-1.5L9 21l-2-1.5V3z\"/><path d=\"M10 8h4m-4 4h4m-4 4h3\"/>",
                "<path d=\"M5 4h14v16H5z\"/><path d=\"M8 8h8M8 12h8M8 16h5\"/>",
                "<path d=\"M4 7l8-4 8 4-8 4-8-4z\"/><path d=\"M4 12l8 4 8-4M4 17l8 4 8-4\"/>",
                "<path d=\"M7.5 8.5c-2.2 0-4 1.6-4 3.5s1.8 3.5 4 3.5c4 0 5-7 9-7 2.2 0 4 1.6 4 3.5s-1.8 3.5-4 3.5c-4 0-5-7-9-7z\"/>"
            };
            bool ilimitado = !plan.CantidadDocumentos.HasValue;
            string cantidad = ilimitado ? "Ilimitados" : plan.CantidadDocumentos.Value.ToString(CultureInfo.InvariantCulture);
            // LinkButton restaura Text al cargar ViewState y elimina los controles hijos; guardar la tarjeta completa en Text.
            return "<span class=\"efact-plan-icon\" aria-hidden=\"true\"><svg viewBox=\"0 0 24 24\">" + iconos[indice] + "</svg></span>"
                + "<strong class=\"efact-plan-quantity" + (ilimitado ? " efact-plan-quantity--word" : string.Empty) + "\">" + cantidad + "</strong>"
                + "<span class=\"efact-plan-unit\">" + (ilimitado ? "durante 1 a&ntilde;o" : "documentos") + "</span>"
                + "<span class=\"efact-plan-price\">" + FormatoUsdEfact(plan.PrecioSinIva ?? plan.TotalConIva) + "</span>"
                + "<span class=\"efact-plan-copy\">" + System.Web.HttpUtility.HtmlEncode(plan.TextoTarjeta) + "</span>";
        }

        private bool EsFacturacionElectronicaSeleccionada()
        {
            Datos.GTSERVICIOS servicio = ServicioSeleccionadoCotizacion();
            if (servicio == null)
                return false;
            string nombre = NormalizarTextoCotizacion(servicio.descripcion);
            return nombre == "FACTURACION ELECTRONICA";
        }

        private bool EsPaqueteFacturacionSeleccionado()
        {
            Datos.GTSERVICIOS servicio = ServicioSeleccionadoCotizacion();
            return servicio != null && NormalizarTextoCotizacion(servicio.descripcion) == "PAQUETE DE FACTURACION";
        }

        private bool EsServicioFacturacionSeleccionado()
        {
            return EsFacturacionElectronicaSeleccionada() || EsPaqueteFacturacionSeleccionado();
        }

        private string ProveedorFacturacionSeleccionado()
        {
            return ddlProveedorFacturacionElectronica.SelectedValue == GestionTributaria.FacturacionElectronicaFlujoService.OtroProveedor
                ? txtOtroProveedorFacturacion.Text.Trim()
                : ddlProveedorFacturacionElectronica.SelectedValue;
        }

        private string FormatoUsdEfact(decimal valor)
        {
            return "USD $" + valor.ToString("0.00", CultureInfo.InvariantCulture);
        }

        private decimal LeerDecimalEfact(string texto)
        {
            string valor = (texto ?? string.Empty).Replace("USD", string.Empty).Replace("$", string.Empty).Trim();
            decimal resultado;
            if (decimal.TryParse(valor, NumberStyles.Any, CultureInfo.CurrentCulture, out resultado))
                return resultado;
            if (decimal.TryParse(valor.Replace(",", "."), NumberStyles.Any, CultureInfo.InvariantCulture, out resultado))
                return resultado;
            return 0m;
        }

        private decimal TarifaEfactPorDocumentos(int documentos)
        {
            if (documentos <= 25) return 0.46m;
            if (documentos <= 48) return 17.66m / 48m;
            if (documentos <= 120) return 31.74m / 120m;
            if (documentos <= 240) return 44.16m / 240m;
            if (documentos <= 600) return 69.00m / 600m;
            return 0.06m;
        }

        private decimal CalcularTotalEfactPorDocumentos(int documentos)
        {
            documentos = Math.Max(10, documentos);
            decimal total = decimal.Round(documentos * TarifaEfactPorDocumentos(documentos), 2, MidpointRounding.AwayFromZero);
            if (documentos > 600 && total < 65m)
                total = 65m;
            return total;
        }

        private int CalcularDocumentosEfactPorMonto(decimal monto)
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

        private void OcultarFacturacionElectronica()
        {
            pnlFacturacionElectronica.Visible = false;
            pnlPeriodosContenedor.Visible = true;
            pnlCantidadServicio.Visible = false;
            txtValorSolicitar.ReadOnly = false;
        }

        private void ConfigurarFacturacionElectronica(bool limpiarValores)
        {
            ConfigurarProveedoresPaqueteFacturacion();
            pnlFacturacionElectronica.Visible = true;
            pnlFacturacionElectronica.CssClass = "service-parameter-panel efact-config efact-config--full crm-section";
            pnlPeriodosContenedor.Visible = false;
            pnlCantidadServicio.Visible = false;
            lblMensaje.Text = string.Empty;

            if (limpiarValores)
            {
                ddlProveedorFacturacionElectronica.SelectedValue = EsPaqueteFacturacionSeleccionado() ? "Efact" : "";
                txtOtroProveedorFacturacion.Text = string.Empty;
                pnlOtroProveedorFacturacion.Visible = false;
                LimpiarConfiguracionEfact(true);
                ViewState["CantidadFacturasPrecioAutomatico"] = null;
                txtValorSolicitar.ReadOnly = !EsFacturacionElectronicaSeleccionada();
                if (EsPaqueteFacturacionSeleccionado()) ConfigurarVistaProveedorFacturacionElectronica(true);
                return;
            }
            else if (string.IsNullOrWhiteSpace(ddlProveedorFacturacionElectronica.SelectedValue)
                && v.validaNumInt(lblIdVenta.Text) > 0)
            {
                string proveedor = GestionTributaria.FacturacionElectronicaFlujoService.ExtraerProveedorRegistrado(txtDetalle.Text);
                if (!string.IsNullOrEmpty(proveedor) && ddlProveedorFacturacionElectronica.Items.FindByValue(proveedor) == null)
                {
                    ddlProveedorFacturacionElectronica.SelectedValue = GestionTributaria.FacturacionElectronicaFlujoService.OtroProveedor;
                    txtOtroProveedorFacturacion.Text = proveedor;
                }
                else
                    ddlProveedorFacturacionElectronica.SelectedValue = string.IsNullOrEmpty(proveedor) ? "Efact" : proveedor;
            }

            ConfigurarVistaProveedorFacturacionElectronica(true);
        }

        private void ConfigurarProveedoresPaqueteFacturacion()
        {
            bool paquete = EsPaqueteFacturacionSeleccionado();
            string[] adicionales = { "Facturador SRI", "iConta", "Contifico", "Perseo", "Fenix" };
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
                if (ddlProveedorFacturacionElectronica.Items.FindByValue("iConta") == null)
                    ddlProveedorFacturacionElectronica.Items.Insert(3, new ListItem("iConta"));
                if (ddlProveedorFacturacionElectronica.Items.FindByValue("Contifico") == null)
                    ddlProveedorFacturacionElectronica.Items.Insert(4, new ListItem("Contifico"));
                if (ddlProveedorFacturacionElectronica.Items.FindByValue("Perseo") == null)
                    ddlProveedorFacturacionElectronica.Items.Insert(5, new ListItem("Perseo"));
                if (ddlProveedorFacturacionElectronica.Items.FindByValue("Fenix") == null)
                    ddlProveedorFacturacionElectronica.Items.Insert(6, new ListItem("Fenix"));
            }
        }

        private bool EsProveedorEfactSeleccionado()
        {
            return string.Equals(GestionTributaria.FacturacionElectronicaFlujoService
                .NormalizarProveedor(ddlProveedorFacturacionElectronica.SelectedValue), "Efact", StringComparison.OrdinalIgnoreCase);
        }

        private void ConfigurarVistaProveedorFacturacionElectronica(bool inicializarEfact)
        {
            string proveedor = GestionTributaria.FacturacionElectronicaFlujoService
                .NormalizarProveedor(ProveedorFacturacionSeleccionado());
            bool esEfact = EsPaqueteFacturacionSeleccionado() && string.Equals(proveedor, "Efact", StringComparison.OrdinalIgnoreCase);
            PlanFacturacionElectronica[] planes = ObtenerPlanesProveedorFacturacion();
            bool tienePlanes = planes.Length > 0;
            pnlOtroProveedorFacturacion.Visible = ddlProveedorFacturacionElectronica.SelectedValue == GestionTributaria.FacturacionElectronicaFlujoService.OtroProveedor;
            pnlConfiguracionEfact.Visible = tienePlanes;
            recargaPersonalizadaEfact.Visible = notaRecargaEfact.Visible = esEfact;
            if (tienePlanes)
            {
                tituloPlanesFacturacion.InnerText = esEfact ? "Plan / Recarga e-fact" : "Planes " + proveedor;
                ayudaPlanesFacturacion.InnerText = esEfact
                    ? "Seleccione la cantidad de documentos. Los precios mostrados ya incluyen IVA."
                    : "Seleccione un paquete. Los precios mostrados no incluyen IVA.";
                proveedorPlanesFacturacion.InnerText = proveedor;
                documentosPlanesFacturacion.InnerText = esEfact ? "Documentos de la recarga" : "Documentos del paquete";
                LinkButton[] botones = { btnEfact25, btnEfact120, btnEfact600, btnEfactIlimitado };
                for (int i = 0; i < botones.Length; i++)
                {
                    botones[i].Visible = i < planes.Length;
                    if (!botones[i].Visible) continue;
                    PlanFacturacionElectronica plan = planes[i];
                    botones[i].CommandArgument = plan.Codigo;
                    botones[i].Text = ContenidoTarjetaPlanFacturacion(plan, i);
                    bool seleccionado = hfFacturacionElectronicaPlan.Value == plan.Codigo;
                    botones[i].CssClass = "efact-plan-card" + (seleccionado ? " is-selected" : "");
                    botones[i].Attributes["aria-pressed"] = seleccionado ? "true" : "false";
                }
            }

            if (string.IsNullOrEmpty(proveedor))
            {
                txtValorSolicitar.ReadOnly = !pnlOtroProveedorFacturacion.Visible && !EsFacturacionElectronicaSeleccionada();
                return;
            }

            txtValorSolicitar.ReadOnly = tienePlanes;
            if (!tienePlanes)
            {
                hfFacturacionElectronicaPlan.Value = string.Empty;
                return;
            }

            if (esEfact && inicializarEfact && string.IsNullOrWhiteSpace(hfFacturacionElectronicaPlan.Value))
            {
                hfFacturacionElectronicaPlan.Value = "25";
                AplicarPlanFacturacionElectronica(false);
            }
        }

        private void LimpiarConfiguracionEfact(bool limpiarPrecio)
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
            if (pnlConsultaSaldoEfact != null) pnlConsultaSaldoEfact.Visible = Clases.EfactApiFabrica.IntegracionHabilitada && EsFacturacionElectronicaSeleccionada() && EsProveedorEfactSeleccionado();
            if (!EsProveedorEfactSeleccionado())
            {
                if (pnlAlertaSaldoEfact != null) pnlAlertaSaldoEfact.Visible = false;
                if (lblSaldoDocumentosEfact != null) lblSaldoDocumentosEfact.Text = string.Empty;
                if (lblAlertaSaldoEfact != null) lblAlertaSaldoEfact.Text = string.Empty;
                if (lblAvisoFacturasEfact != null) lblAvisoFacturasEfact.Text = string.Empty;
                ViewState["EfactSaldoConsultado"] = null;
            }

            List<string> lineas = (txtDetalle.Text ?? string.Empty)
                .Split(new[] { "\r\n", "\n", "\r" }, StringSplitOptions.RemoveEmptyEntries)
                .Select(a => a.Trim())
                .Where(a => !EsDetallePlanFacturacion(a))
                .ToList();
            txtDetalle.Text = string.Join(Environment.NewLine, lineas.ToArray());
            if (limpiarPrecio)
                txtValorSolicitar.Text = string.Empty;
        }

        private void AplicarPlanFacturacionElectronica(bool actualizarDetalle)
        {
            PlanFacturacionElectronica plan = ObtenerPlanFacturacionElectronica(hfFacturacionElectronicaPlan.Value);
            if (plan == null) return;
            AplicarSeleccionFacturacionElectronica(plan.Codigo, plan.CantidadDocumentos, plan.Documentos,
                plan.TotalConIva, plan.Descripcion, actualizarDetalle);
        }

        private void AplicarSeleccionFacturacionElectronica(string codigo, int? cantidadDocumentos,
            string documentos, decimal totalConIva, string descripcion, bool actualizarDetalle)
        {
            hfFacturacionElectronicaPlan.Value = codigo;
            decimal subtotal = decimal.Round(totalConIva / 1.15m, 2, MidpointRounding.AwayFromZero);
            decimal iva = decimal.Round(totalConIva - subtotal, 2, MidpointRounding.AwayFromZero);

            ListItem opcionIva = ddlIva.Items.FindByValue("15");
            if (opcionIva != null)
                ddlIva.SelectedValue = "15";

            txtCantidad.Text = "1";
            txtValorSolicitar.Text = FormatoCotizacion(subtotal);
            txtValorSolicitar.ReadOnly = true;
            txtEfactDocumentosPersonalizados.Text = cantidadDocumentos.HasValue
                ? cantidadDocumentos.Value.ToString(CultureInfo.InvariantCulture)
                : string.Empty;
            txtEfactMontoPersonalizado.Text = totalConIva.ToString("0.00", CultureInfo.InvariantCulture);

            lblEfactDocumentos.Text = documentos;
            lblEfactSubtotal.Text = FormatoUsdEfact(subtotal);
            lblEfactIva.Text = FormatoUsdEfact(iva);
            lblEfactTotal.Text = FormatoUsdEfact(totalConIva);
            lblEfactDescripcion.Text = descripcion;
            lblEfactTarifa.Text = cantidadDocumentos.HasValue && cantidadDocumentos.Value > 0
                ? FormatoUsdEfact(totalConIva / cantidadDocumentos.Value) + " por documento"
                : "Plan anual ilimitado";

            LinkButton[] botones = { btnEfact25, btnEfact120, btnEfact600, btnEfactIlimitado };
            for (int i = 0; i < botones.Length; i++)
            {
                bool seleccionado = string.Equals(botones[i].CommandArgument, codigo, StringComparison.OrdinalIgnoreCase);
                botones[i].CssClass = "efact-plan-card" + (seleccionado ? " is-selected" : "");
                botones[i].Attributes["aria-pressed"] = seleccionado ? "true" : "false";
            }

            if (actualizarDetalle || string.IsNullOrWhiteSpace(txtDetalle.Text) ||
                txtDetalle.Text.Split(new[] { '\r', '\n' }).Any(EsDetallePlanFacturacion))
            {
                ActualizarDetalleFacturacionElectronica(documentos, totalConIva);
            }

            calculoTotal();
        }

        private void ActualizarDetalleFacturacionElectronica(string documentos, decimal totalConIva)
        {
            List<string> lineas = new List<string>();
            string[] actuales = GestionTributaria.FacturacionElectronicaFlujoService.DetalleVisible(txtDetalle.Text)
                .Split(new[] { "\r\n", "\n", "\r" }, StringSplitOptions.RemoveEmptyEntries);

            foreach (string linea in actuales)
            {
                if (!EsDetallePlanFacturacion(linea))
                    lineas.Add(linea.Trim());
            }

            bool esEfact = EsProveedorEfactSeleccionado();
            lineas.Add(esEfact ? "recarga efact " + documentos.ToLowerInvariant()
                : "Paquete de facturación: " + ProveedorFacturacionSeleccionado() + " - "
                    + documentos + " por " + FormatoUsdEfact(totalConIva) + " (precio final con IVA incluido).");
            txtDetalle.Text = string.Join(Environment.NewLine, lineas.ToArray());
        }

        private static bool EsDetallePlanFacturacion(string linea)
        {
            linea = (linea ?? string.Empty).TrimStart();
            return linea.StartsWith("Recarga e-fact:", StringComparison.OrdinalIgnoreCase)
                || linea.StartsWith("recarga efact ", StringComparison.OrdinalIgnoreCase)
                || linea.StartsWith("Paquete de facturación:", StringComparison.OrdinalIgnoreCase);
        }

        private bool ProveedorFacturacionElectronicaValido()
        {
            if (ObtenerPlanesProveedorFacturacion().Length > 0 && !EsProveedorEfactSeleccionado()
                && ObtenerPlanFacturacionElectronica(hfFacturacionElectronicaPlan.Value) == null) return false;
            return !string.IsNullOrEmpty(GestionTributaria.FacturacionElectronicaFlujoService
                .NormalizarProveedor(ProveedorFacturacionSeleccionado()));
        }

        private void PrepararDetalleProveedorFacturacionElectronica()
        {
            if (EsServicioFacturacionSeleccionado() && ProveedorFacturacionElectronicaValido())
                txtDetalle.Text = EsPaqueteFacturacionSeleccionado() && EsProveedorEfactSeleccionado()
                    ? GestionTributaria.FacturacionElectronicaFlujoService.DetalleVisible(txtDetalle.Text)
                    : GestionTributaria.FacturacionElectronicaFlujoService.AplicarProveedor(
                        txtDetalle.Text, ProveedorFacturacionSeleccionado());
        }

        protected void ddlProveedorFacturacionElectronica_SelectedIndexChanged(object sender, EventArgs e)
        {
            bool teniaConfiguracionEfact = !string.IsNullOrWhiteSpace(hfFacturacionElectronicaPlan.Value)
                || (txtDetalle.Text ?? string.Empty).Split(new[] { '\r', '\n' }).Any(EsDetallePlanFacturacion);
            if (EsPaqueteFacturacionSeleccionado())
                LimpiarConfiguracionEfact(teniaConfiguracionEfact || ObtenerPlanesProveedorFacturacion().Length > 0);
            if (pnlConsultaSaldoEfact != null)
                pnlConsultaSaldoEfact.Visible = Clases.EfactApiFabrica.IntegracionHabilitada && EsFacturacionElectronicaSeleccionada() && EsProveedorEfactSeleccionado();
            if (!EsProveedorEfactSeleccionado())
            {
                if (pnlAlertaSaldoEfact != null) pnlAlertaSaldoEfact.Visible = false;
                if (lblAvisoFacturasEfact != null) lblAvisoFacturasEfact.Text = string.Empty;
            }
            if (EsPaqueteFacturacionSeleccionado() && EsProveedorEfactSeleccionado())
            {
                ConfigurarVistaProveedorFacturacionElectronica(false);
                if (string.IsNullOrWhiteSpace(hfFacturacionElectronicaPlan.Value))
                    hfFacturacionElectronicaPlan.Value = "25";
                AplicarPlanFacturacionElectronica(true);
            }
            else
            {
                LimpiarConfiguracionEfact(teniaConfiguracionEfact);
                ConfigurarVistaProveedorFacturacionElectronica(false);
                if (ObtenerPlanesProveedorFacturacion().Length > 0)
                    lblMensaje.Text = "Seleccione un paquete de documentos.";
                else if (ProveedorFacturacionElectronicaValido() && !EsFacturacionElectronicaSeleccionada())
                    lblMensaje.Text = "Ingrese manualmente el precio del servicio.";
                calculoTotal();
            }
            PrepararDetalleProveedorFacturacionElectronica();
        }

        protected void facturacionElectronicaPlan_Command(object sender, CommandEventArgs e)
        {
            if (ObtenerPlanesProveedorFacturacion().Length == 0)
                return;

            hfFacturacionElectronicaPlan.Value = Convert.ToString(e.CommandArgument, CultureInfo.InvariantCulture);
            AplicarPlanFacturacionElectronica(true);
            if (!EsProveedorEfactSeleccionado())
            {
                lblMensaje.Text = string.Empty;
                PrepararDetalleProveedorFacturacionElectronica();
            }
            AplicarRestriccionesPagoServicio();
        }

        protected void facturacionElectronicaDocumentos_Changed(object sender, EventArgs e)
        {
            if (!EsPaqueteFacturacionSeleccionado() || !EsProveedorEfactSeleccionado())
                return;

            int documentos;
            if (!int.TryParse(txtEfactDocumentosPersonalizados.Text, out documentos) || documentos <= 0)
            {
                lblMensaje.Text = "Ingrese una cantidad válida de documentos.";
                return;
            }

            documentos = Math.Max(10, documentos);
            decimal total = CalcularTotalEfactPorDocumentos(documentos);
            AplicarSeleccionFacturacionElectronica("PERSONALIZADO", documentos, documentos + " documentos",
                total, "Recarga personalizada calculada por cantidad de documentos.", true);
            lblMensaje.Text = documentos > 600
                ? "Se aplicó la tarifa masiva con recarga mínima de USD $65.00."
                : string.Empty;
            AplicarRestriccionesPagoServicio();
        }

        protected void facturacionElectronicaMonto_Changed(object sender, EventArgs e)
        {
            if (!EsPaqueteFacturacionSeleccionado() || !EsProveedorEfactSeleccionado())
                return;

            decimal monto = LeerDecimalEfact(txtEfactMontoPersonalizado.Text);
            if (monto <= 0m)
            {
                lblMensaje.Text = "Ingrese un valor válido para la recarga.";
                return;
            }

            monto = Math.Max(4.60m, decimal.Round(monto, 2, MidpointRounding.AwayFromZero));
            int documentos = CalcularDocumentosEfactPorMonto(monto);
            AplicarSeleccionFacturacionElectronica("PERSONALIZADO", documentos, documentos + " documentos",
                monto, "Recarga personalizada calculada desde el valor ingresado.", true);
            lblMensaje.Text = monto >= 65m
                ? "Se aplicó la tarifa masiva de USD $0.06 por documento."
                : string.Empty;
            AplicarRestriccionesPagoServicio();
        }

        private void VerificarPopUpRecargaEfact(int ventaId, string estado)
        {
            bool esRecargaEfactExitosa = false;
            string evidenciaDataUrlExitosa = null;
            try
            {
                string carpetaEvidencias = Server.MapPath("~/App_Data/FacturacionElectronicaEvidencias");
                var evidenciaAprob = GestionTributaria.FacturacionElectronicaFlujoService.ObtenerEvidenciaAprobacionEfact(ventaId, carpetaEvidencias);
                if (evidenciaAprob != null && evidenciaAprob.TieneAprobacion && !string.IsNullOrWhiteSpace(evidenciaAprob.AprobacionDataUrl))
                {
                    esRecargaEfactExitosa = true;
                    evidenciaDataUrlExitosa = evidenciaAprob.AprobacionDataUrl;
                }
            }
            catch { }

            limpiarDespuesDeGuardar();
            if (esRecargaEfactExitosa && !string.IsNullOrWhiteSpace(evidenciaDataUrlExitosa))
            {
                System.Web.UI.ScriptManager.RegisterStartupScript(this, GetType(), "PopUpCompraExitosa_" + ventaId,
                    "crmAbrirCompraModal('" + evidenciaDataUrlExitosa + "', 'Recarga comercial realizada exitosamente en Efact.');", true);
            }
            else
            {
                mostrarMensaje(EsModoCotizacion() && estado == "Espera" ? "COTIZACI\u00d3N REGISTRADA" : "TRANSACCI\u00d3N REGISTRADA");
            }
        }
    }
}