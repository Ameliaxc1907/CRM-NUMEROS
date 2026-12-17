using AspxMvc.GestionTributaria;
using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Globalization;
using System.Linq;
using System.Web.UI.WebControls;
using Telerik.Web.UI;

namespace AspxMvc
{
    public partial class GTVENTAS
    {
        [Serializable]
        private sealed class VentaServicioPendiente
        {
            public string Token { get; set; }
            public int CotizacionId { get; set; }
            public string RevisionCotizacion { get; set; }
            public int IdCliente { get; set; }
            public string Cliente { get; set; }
            public int IdServicio { get; set; }
            public string Servicio { get; set; }
            public string TipoRequisitosFirma { get; set; }
            public string LineaServicio { get; set; }
            public string LineaNombre { get; set; }
            public DateTime FechaVenta { get; set; }
            public string NumCotizacion { get; set; }
            public string Proceso { get; set; }
            public int Cantidad { get; set; }
            public int? CantidadFacturasEmitir { get; set; }
            public DateTime? FechaVencimientoServicio { get; set; }
            public bool EsVentaDevoluciones { get; set; }
            public bool? ObligadoContabilidadIva { get; set; }
            public bool NegociacionConNumeros { get; set; }
            public int AutorizacionFirmadaAtencionId { get; set; }
            public decimal Precio { get; set; }
            public decimal DescuentoPorcentaje { get; set; }
            public decimal CargoExtra { get; set; }
            public decimal PorcentajeIva { get; set; }
            public decimal Iva { get; set; }
            public decimal Total { get; set; }
            public decimal Anticipo { get; set; }
            public decimal Saldo { get; set; }
            public string CondicionPago { get; set; }
            public string BancoPago { get; set; }
            public string NumeroComprobante { get; set; }
            public string Institucion { get; set; }
            public string Detalle { get; set; }
            public string Especificaciones { get; set; }
            public DateTime? FechaEntrega { get; set; }
            public int? IdVendedor1 { get; set; }
            public int IdVendedor2 { get; set; }
            public int IdEjecutivoCuenta { get; set; }
            public int Periodicidad { get; set; }
            public string Anio { get; set; }
            public string Mes { get; set; }
            public string AnioHasta { get; set; }
            public string MesHasta { get; set; }
            public List<int> PeriodosRenta { get; set; }
            public decimal TasaDevolucion { get; set; }
            public decimal ValorReclamo { get; set; }
            public decimal? ValorSaldoFavorEstimado { get; set; }
            public int? OrdenOrigenId { get; set; }
            public int IdColaboradorSolicitudTasa9 { get; set; }
            public string EstadoInterno { get; set; }
            public string PayloadPatrimonial { get; set; }
            public string DatosElectronicos { get; set; }
            public bool EsLegal { get; set; }
            public string AreaLegal { get; set; }
            public string PrioridadLegal { get; set; }
            public decimal RecargoLegal { get; set; }
            public string ResponsableLegal { get; set; }
            public string OtroAbogadoLegal { get; set; }
            public DateTime? FechaLegal { get; set; }
            public string TipoCostoLegal { get; set; }
            public Dictionary<int, bool> Requisitos { get; set; }
            public Dictionary<string, string> ConfiguracionServicio { get; set; }
            public GestionTributaria.ServicioDesgloseCabeceraDto DesgloseServicio { get; set; }
        }

        private sealed class VentaDuplicadaException : Exception
        {
        }

        private sealed class CotizacionNoDisponibleException : Exception
        {
        }

        private string ClaveServiciosPendientes
        {
            get
            {
                string lote = ViewState["VentaLoteId"] as string;
                if (string.IsNullOrWhiteSpace(lote))
                {
                    lote = Guid.NewGuid().ToString("N");
                    ViewState["VentaLoteId"] = lote;
                }
                return "VentaServiciosPendientes|" + lote;
            }
        }

        private List<VentaServicioPendiente> ServiciosPendientes
        {
            get
            {
                List<VentaServicioPendiente> servicios = Session[ClaveServiciosPendientes] as List<VentaServicioPendiente>;
                if (servicios == null)
                {
                    servicios = new List<VentaServicioPendiente>();
                    Session[ClaveServiciosPendientes] = servicios;
                }
                return servicios;
            }
        }

        private decimal ObtenerDescuentoPorcentaje()
        {
            decimal porcentaje = v.validaNum(txtDescuento.Text);
            if (porcentaje < 0m)
                porcentaje = 0m;
            if (porcentaje > 100m)
                porcentaje = 100m;
            txtDescuento.Text = FormatoCotizacion(porcentaje);
            return porcentaje;
        }

        private decimal ObtenerBaseImponibleConDescuento()
        {
            decimal cantidadFacturable = EsDeclaracionIvaSeleccionada() ? 1m : ObtenerCantidadVenta();
            return GestionTributaria.OrdenesDevolucionesGestionService.BaseVentaConDescuento(
                v.validaNum(txtValorSolicitar.Text), cantidadFacturable, v.validaNum(txtExtra.Text), ObtenerDescuentoPorcentaje());
        }

        protected void txtDescuento_TextChanged(object sender, EventArgs e)
        {
            if (txtNombreC.Entries.Count == 0)
            {
                mostrarMensaje("PRIMERO SELECCIONE UN CLIENTE");
                return;
            }
            ObtenerDescuentoPorcentaje();
            calculoTotal();
        }

        private bool RequierePagoDeContadoSeleccionado()
        {
            return RequierePagoDeContado(ddlServicios.SelectedItem?.Text);
        }

        private const bool ExigirDatosComprobanteVenta = false;

        internal static bool RequiereComprobanteVenta(bool devoluciones, bool cotizacion, string condicion)
        {
            return ExigirDatosComprobanteVenta && !devoluciones && !cotizacion
                && (condicion == CondicionContado || condicion == CondicionCredito);
        }

        private readonly Dictionary<int, int> gruposTerceraEdad = new Dictionary<int, int>();

        private int GrupoTerceraEdadVenta(int clienteId)
        {
            int grupo;
            if (!gruposTerceraEdad.TryGetValue(clienteId, out grupo))
            {
                grupo = GestionTributaria.OrdenesDevolucionesService.ObtenerGrupoTerceraEdad(clienteId);
                gruposTerceraEdad.Add(clienteId, grupo);
            }
            return grupo;
        }

        private bool CobroPosteriorDevolucionSeleccionada()
        {
            return !EsModoCotizacion() && EsServicioDevolucionSeleccionado();
        }

        internal static bool EsServicioPagoInmediato(string nombre)
        {
            string normalizado = NormalizarTextoCotizacion(nombre);
            return normalizado.Contains("PAQUETE DE FACTURACION") ||
                   normalizado.Contains("FIRMA ELECTRONICA");
        }

        internal static bool RequierePagoDeContado(string servicio)
        {
            return FacturacionElectronicaFlujoService.EsServicioEmisionFacturas(servicio)
                || EsServicioPagoInmediato(servicio);
        }

        internal const string MensajeCobroFacturacionElectronica =
            "Pago de contado. Puede registrar el cobro desde la confirmación de la venta, sin anticipo obligatorio.";

        internal static void LimitarPagoAContado(DropDownList condiciones)
        {
            for (int i = condiciones.Items.Count - 1; i >= 0; i--)
                if (condiciones.Items[i].Value != CondicionContado)
                    condiciones.Items.RemoveAt(i);

            if (condiciones.Items.Count == 0)
                condiciones.Items.Add(new ListItem("CONTADO", CondicionContado));
            else
                condiciones.Items[0].Text = "CONTADO";
            condiciones.SelectedValue = CondicionContado;
        }

        internal static bool EsContadoAlFinalizar(string condicion, bool devolucion, string servicio)
        {
            return devolucion || (condicion == CondicionContado && !EsServicioPagoInmediato(servicio));
        }

        private bool EsAnexoPatrimonial(string nombre)
        {
            string normalizado = NormalizarTextoCotizacion(nombre);
            return normalizado.Contains("ANEXO") && normalizado.Contains("PATRIMONIAL");
        }

        private void AplicarRestriccionesPagoServicio()
        {
            bool soloContado = RequierePagoDeContadoSeleccionado();
            bool esGrupo1Credito = EsTerceraEdadGrupo1Seleccionado();
            bool anticipoPosterior = CobroPosteriorDevolucionSeleccionada();
            string seleccionAnterior = ddlCondiciones.SelectedValue;

            if (!soloContado && (!anticipoPosterior || esGrupo1Credito) && (ddlCondiciones.Items.FindByValue(CondicionCredito) == null
                || ddlCondiciones.Items.FindByValue(CondicionSinAnticipo) == null))
            {
                cargaCondiciones();
                if (!string.IsNullOrWhiteSpace(seleccionAnterior) &&
                    ddlCondiciones.Items.FindByValue(seleccionAnterior) != null)
                {
                    ddlCondiciones.SelectedValue = seleccionAnterior;
                }
            }

            if (soloContado)
            {
                LimitarPagoAContado(ddlCondiciones);
            }
            else if (EsFlujoVentaDefinitivaOContinuacionPreanalisis())
            {
                if (ddlCondiciones.Items.FindByValue(CondicionContado) == null)
                    cargaCondiciones();
                ListItem sinAnticipo = ddlCondiciones.Items.FindByValue(CondicionSinAnticipo);
                if (sinAnticipo != null)
                    ddlCondiciones.Items.Remove(sinAnticipo);
                ListItem contadoItem = ddlCondiciones.Items.FindByValue(CondicionContado);
                if (contadoItem == null)
                {
                    contadoItem = new ListItem("SIN ANTICIPO", CondicionContado);
                    ddlCondiciones.Items.Add(contadoItem);
                }
                else
                {
                    contadoItem.Text = "SIN ANTICIPO";
                }
                ListItem creditoItem = ddlCondiciones.Items.FindByValue(CondicionCredito);
                if (creditoItem == null)
                {
                    creditoItem = new ListItem("CON ANTICIPO", CondicionCredito);
                    ddlCondiciones.Items.Add(creditoItem);
                }
                else
                {
                    creditoItem.Text = "CON ANTICIPO";
                }
                if (!string.IsNullOrWhiteSpace(seleccionAnterior) && ddlCondiciones.Items.FindByValue(seleccionAnterior) != null)
                    ddlCondiciones.SelectedValue = seleccionAnterior;
                else
                    ddlCondiciones.SelectedValue = CondicionCredito;
            }
            else if (esGrupo1Credito)
            {
                ListItem contado = ddlCondiciones.Items.FindByValue(CondicionContado);
                if (contado != null)
                    ddlCondiciones.Items.Remove(contado);
                ListItem sinAnticipo = ddlCondiciones.Items.FindByValue(CondicionSinAnticipo);
                if (sinAnticipo != null)
                    ddlCondiciones.Items.Remove(sinAnticipo);
                if (ddlCondiciones.Items.FindByValue(CondicionCredito) != null)
                    ddlCondiciones.SelectedValue = CondicionCredito;
            }
            else if (anticipoPosterior)
            {
                ListItem credito = ddlCondiciones.Items.FindByValue(CondicionCredito);
                if (credito != null)
                    ddlCondiciones.Items.Remove(credito);
                ListItem sinAnticipo = ddlCondiciones.Items.FindByValue(CondicionSinAnticipo);
                if (sinAnticipo != null)
                    ddlCondiciones.Items.Remove(sinAnticipo);
                if (ddlCondiciones.Items.FindByValue(CondicionContado) != null)
                    ddlCondiciones.SelectedValue = CondicionContado;
            }

            AplicarCondicionPago(v.validaNum(lblTotal.Text));
            if (EsSolicitudPreanalisisReclamo())
            {
                if (pnlCondicionesPago != null) pnlCondicionesPago.Visible = false;
                if (pnlDatosComprobante != null) pnlDatosComprobante.Visible = false;
                if (pnlAnticipo != null) pnlAnticipo.Visible = false;
            }
        }

        private bool CapturarServicioActual(out VentaServicioPendiente pendiente, bool validarFormulario,
            bool preanalisisDevolucion = false, bool guardarIncompleta = false)
        {
            pendiente = null;
            if (!ValidarPeriodicidadComercial(false)) return false;
            int idServicio = v.validaNumInt(ddlServicios.SelectedValue);
            if (idServicio <= 0)
            {
                mostrarMensaje("SELECCIONE EL SERVICIO QUE DESEA AGREGAR");
                return false;
            }

            bool registraObligacionContable = EsVentaIvaNaturalesSeleccionada();
            if (registraObligacionContable && (chkObligadoContabilidadIva == null || pnlObligacionContableIva?.Visible != true))
            {
                mostrarMensaje("Vuelva a abrir Venta Devoluciones para cargar la opción de obligación contable.");
                return false;
            }

            string datosElectronicosPendientes = null;
            int? cantidadFacturas;
            DateTime? vencimientoServicio;
            try
            {
                cantidadFacturas = LeerFacturasRevision();
                vencimientoServicio = LeerVencimientoRevision();
                if (EsServicioFacturacionSeleccionado()) datosElectronicosPendientes = datosElectronicos.Exportar(EsPaqueteFacturacionSeleccionado());
            }
            catch (InvalidOperationException ex) { mostrarMensaje(ex.Message); return false; }

            bool esPreanalisisReclamo = preanalisisDevolucion && EsSolicitudPreanalisisReclamo();
            decimal valorAproximadoPreanalisis = 0m;
            if (esPreanalisisReclamo && txtValorAproximadoSolicitar != null)
            {
                string rawAprox = (txtValorAproximadoSolicitar.Text ?? string.Empty).Trim();
                if (!string.IsNullOrEmpty(rawAprox))
                {
                    try
                    {
                        valorAproximadoPreanalisis = GestionTributaria.OrdenesDevolucionesGestionService.Importe(rawAprox, true);
                    }
                    catch (InvalidOperationException)
                    {
                        mostrarMensaje("INGRESE UN VALOR APROXIMADO A SOLICITAR VÁLIDO, CON HASTA DOS DECIMALES.");
                        return false;
                    }
                }
            }

            bool sinPrecioVenta = !EsModoCotizacion()
                && (GestionTributaria.OrdenesDevolucionesService.EsServicioIvaEspecialSinPrecioVenta(idServicio)
                    || esPreanalisisReclamo);
            SincronizarAnioFiscalDesdeFormulario();
            SincronizarValoresRentaDesdeFormulario();
            if (validarFormulario && !validarVenta(0, false, preanalisisDevolucion || sinPrecioVenta, guardarIncompleta))
                return false;

            bool esRenta = EsServicioRentaSeleccionado();
            decimal? saldoFavorEstimado = esRenta
                ? (esPreanalisisReclamo ? valorAproximadoPreanalisis : v.validaNum(txtValorSaldoFavorEstimado.Text))
                : (decimal?)null;
            if (validarFormulario && saldoFavorEstimado.HasValue && saldoFavorEstimado.Value <= 0m)
            {
                mostrarMensaje(esPreanalisisReclamo
                    ? "EL VALOR APROXIMADO A SOLICITAR DEBE SER MAYOR A CERO"
                    : "EL VALOR DEL SALDO A FAVOR ESTIMADO (CASILLA 869) DEBE SER MAYOR A CERO");
                return false;
            }

            AplicarRestriccionesPagoServicio();
            calculoTotal();

            Datos.GTSERVICIOS servicio = ServicioSeleccionadoCotizacion();
            if (servicio == null)
            {
                mostrarMensaje("NO FUE POSIBLE IDENTIFICAR EL SERVICIO SELECCIONADO");
                return false;
            }

            if (EsServicioFacturacionSeleccionado() && !ProveedorFacturacionElectronicaValido())
            {
                mostrarMensaje("SELECCIONE EL PROVEEDOR DE FACTURACIÓN ELECTRÓNICA");
                return false;
            }
            PrepararDetalleProveedorFacturacionElectronica();

            bool esGrupo1TerceraEdad = idServicio == GestionTributaria.OrdenesDevolucionesService.ServicioIvaTerceraEdadId
                && txtNombreC.Entries.Count > 0
                && GestionTributaria.OrdenesDevolucionesService.ObtenerGrupoTerceraEdad(v.validaNumInt(txtNombreC.Entries[0].Value)) == 1;
            string condicion = RequierePagoDeContado(servicio.descripcion)
                ? CondicionContado
                : (esGrupo1TerceraEdad && !EsModoCotizacion() ? CondicionCredito : ddlCondiciones.SelectedValue);
            bool devolucion = EsModoDevoluciones() || GestionTributaria.OrdenesDevolucionesService.EsServicioDevolucionId(idServicio);
            bool contadoAlFinalizar = EsContadoAlFinalizar(condicion, devolucion, servicio.descripcion);
            if (validarFormulario && !preanalisisDevolucion && !contadoAlFinalizar && RequiereComprobanteVenta(devolucion, EsModoCotizacion(), condicion) &&
                (string.IsNullOrWhiteSpace(ObtenerBancoPago()) || string.IsNullOrWhiteSpace(txtNumeroComprobante.Text)))
            {
                mostrarMensaje("INGRESE EL BANCO Y EL NÚMERO DE COMPROBANTE PARA LA VENTA");
                return false;
            }
            if (validarFormulario && (EsModoCotizacion() || !devolucion) && EsServicioConInstitucion(servicio.descripcion) &&
                string.IsNullOrWhiteSpace(ddlInstitucionTramite.SelectedValue))
            {
                mostrarMensaje("SELECCIONE LA INSTITUCIÓN DEL TRÁMITE");
                return false;
            }
            decimal anticipo = (contadoAlFinalizar || sinPrecioVenta) ? 0m : v.validaNum(txtAnticipo.Text);
            decimal total = sinPrecioVenta ? 0m : v.validaNum(lblTotal.Text);
            var periodo = new Datos.GTCLIENTESSERVICIOS { idServicio = idServicio };
            AplicarPeriodoVenta(periodo);

            GestionTributaria.ServicioDesgloseCabeceraDto desgloseCapturado = null;
            if (ucServicioDesglose != null && ucServicioDesglose.EstaActivo)
            {
                desgloseCapturado = ucServicioDesglose.ObtenerDesgloseValidado(idServicio);
                if (desgloseCapturado != null)
                {
                    string errorAsociado = GestionTributaria.ServicioDesgloseService.ValidarServiciosAsociados(desgloseCapturado);
                    if (!string.IsNullOrEmpty(errorAsociado))
                    {
                        mostrarMensaje(errorAsociado);
                        return false;
                    }
                    txtValorSolicitar.Text = desgloseCapturado.TotalServicio.ToString("0.00", CultureInfo.InvariantCulture);
                    calculoTotal();
                }
            }

            pendiente = new VentaServicioPendiente
            {
                Token = Guid.NewGuid().ToString("N"),
                IdCliente = v.validaNumInt(txtNombreC.Entries[0].Value),
                Cliente = txtNombreC.Entries[0].Text,
                IdServicio = idServicio,
                Servicio = servicio.descripcion,
                LineaServicio = ddlServicioLinea.SelectedValue,
                LineaNombre = ddlServicioLinea.SelectedItem == null ? ddlServicioLinea.SelectedValue : ddlServicioLinea.SelectedItem.Text,
                FechaVenta = txtFechaVenta.SelectedDate.Value,
                NumCotizacion = txtCotizacion.Text,
                Proceso = lblNumProceso.Text,
                Cantidad = ObtenerCantidadVenta(),
                CantidadFacturasEmitir = cantidadFacturas,
                FechaVencimientoServicio = vencimientoServicio,
                EsVentaDevoluciones = devolucion,
                ObligadoContabilidadIva = registraObligacionContable ? (bool?)chkObligadoContabilidadIva.Checked : null,
                NegociacionConNumeros = GestionTributaria.OrdenesDevolucionesService.EsServicioReclamoId(idServicio) && chkNegociacionConNumeros.Checked,
                AutorizacionFirmadaAtencionId = (GestionTributaria.AutorizacionNegociacionFirmadaService.EsServicioObligatorioAutorizacionFirmada(idServicio) && chkNegociacionConNumeros.Checked) ? AutorizacionFirmadaAtencionId : 0,
                Precio = sinPrecioVenta ? 0m : v.validaNum(txtValorSolicitar.Text),
                DescuentoPorcentaje = sinPrecioVenta ? 0m : ObtenerDescuentoPorcentaje(),
                CargoExtra = sinPrecioVenta ? 0m : v.validaNum(txtExtra.Text),
                PorcentajeIva = PorcentajeIvaCotizacionActual(),
                Iva = sinPrecioVenta ? 0m : v.validaNum(lblValorIva.Text),
                Total = total,
                Anticipo = anticipo,
                Saldo = sinPrecioVenta ? 0m : decimal.Round(total - anticipo, 2),
                CondicionPago = condicion,
                BancoPago = !contadoAlFinalizar && !EsModoCotizacion() && (condicion == CondicionContado || condicion == CondicionCredito) ? ObtenerBancoPago() : null,
                NumeroComprobante = !contadoAlFinalizar && !EsModoCotizacion() && (condicion == CondicionContado || condicion == CondicionCredito) ? txtNumeroComprobante.Text.Trim() : null,
                Institucion = !EsModoCotizacion() && devolucion
                    ? GestionTributaria.OrdenesDevolucionesService.InstitucionSri
                    : (EsServicioConInstitucion(servicio.descripcion) ? ddlInstitucionTramite.SelectedValue : null),
                Detalle = ObtenerDetallePeriodoRevision(),
                Especificaciones = txtEspecificaciones.Text,
                FechaEntrega = txtFechaEntrega.SelectedDate,
                IdVendedor1 = ObtenerIdVendedorPrincipal(),
                IdVendedor2 = v.validaNumInt(cbxVendedor2.SelectedValue),
                IdEjecutivoCuenta = v.validaNumInt(ddlEjecutivoCuenta.SelectedValue),
                Periodicidad = v.validaNumInt(ddlPeriodicidad.SelectedValue),
                Anio = periodo.anio,
                Mes = periodo.mes ?? "",
                AnioHasta = periodo.anioHasta,
                MesHasta = periodo.mesHasta ?? "",
                PeriodosRenta = GestionTributaria.OrdenesDevolucionesService.EsReclamoRentaId(idServicio) ? LeerPeriodosRentaSeleccionados() : null,
                TasaDevolucion = sinPrecioVenta ? 0m : v.validaNum(txtTasa.Text),
                ValorReclamo = esPreanalisisReclamo
                    ? valorAproximadoPreanalisis
                    : (sinPrecioVenta ? 0m : v.validaNum(txtValorReclamo.Text)),
                ValorSaldoFavorEstimado = saldoFavorEstimado,
                IdColaboradorSolicitudTasa9 = ObtenerColaboradorSolicitudTasa9(),
                EstadoInterno = condicion == CondicionSinAnticipo ? "COORDINADORC" : "PROCESADO",
                PayloadPatrimonial = EsAnexoPatrimonial(servicio.descripcion) ? hfPatrimonialData.Value : "",
                DatosElectronicos = datosElectronicosPendientes,
                Requisitos = GestionTributaria.FormularioVentaCampos.CapturarRequisitos(rdgRequisitos),
                ConfiguracionServicio = CapturarConfiguracionServicio(),
                DesgloseServicio = desgloseCapturado,
                TipoRequisitosFirma = ddlTipoRequisitosFirma.Visible ? ddlTipoRequisitosFirma.SelectedValue : null
            };
            CompletarDetalleLegal(pendiente);
            return true;
        }

        protected void btnAgregarOtroServicio_Click(object sender, EventArgs e)
        {
            if (IdLineaCotizada > 0 || Convert.ToInt32(ViewState["VentaIncompletaEditada"] ?? 0) > 0)
                return;
            VentaServicioPendiente pendiente;
            if (!CapturarServicioActual(out pendiente, true))
                return;

            List<VentaServicioPendiente> servicios = ServiciosPendientes;
            if (servicios.Any(item => item.IdCliente != pendiente.IdCliente))
            {
                mostrarMensaje("TODOS LOS SERVICIOS DEL LOTE DEBEN PERTENECER AL MISMO CLIENTE");
                return;
            }

            servicios.Add(pendiente);
            Session[ClaveServiciosPendientes] = servicios;
            LimpiarCamposServicioActual(true);
            hfPatrimonialData.Value = "[]";
            hfPatrimonialLoadedFor.Value = "";
            AplicarRestriccionesPagoServicio();
            EnlazarServiciosPendientes();
            bool habiaServicioOportunidad = ObtenerServiciosOportunidadPendientes().Count > 0;
            if (SeleccionarSiguienteServicioOportunidad())
                mostrarMensaje("SERVICIO AGREGADO. SE PRECARGÓ EL SIGUIENTE SERVICIO DE LA OPORTUNIDAD; COMPLETE LOS DATOS FALTANTES");
            else if (habiaServicioOportunidad)
                mostrarMensaje("SERVICIO AGREGADO, PERO NO FUE POSIBLE PRECARGAR EL SIGUIENTE SERVICIO DE LA OPORTUNIDAD");
            else
                mostrarMensaje("SERVICIO AGREGADO. PUEDE CONFIGURAR EL SIGUIENTE SERVICIO");
        }

        protected void RadGridServiciosPendientes_ItemCommand(object sender, GridCommandEventArgs e)
        {
            if (IdLineaCotizada > 0 || !string.Equals(e.CommandName, "EliminarPendiente", StringComparison.OrdinalIgnoreCase))
                return;

            GridDataItem fila = e.Item as GridDataItem;
            if (fila == null)
                return;

            string token = Convert.ToString(fila.GetDataKeyValue("TOKEN"));
            List<VentaServicioPendiente> servicios = ServiciosPendientes;
            servicios.RemoveAll(item => string.Equals(item.Token, token, StringComparison.OrdinalIgnoreCase));
            Session[ClaveServiciosPendientes] = servicios;
            EnlazarServiciosPendientes();
        }

        private void EnlazarServiciosPendientes()
        {
            List<VentaServicioPendiente> servicios = ServiciosPendientes;
            pnlServiciosPendientes.Visible = servicios.Count > 0;
            lblCantidadServiciosPendientes.Text = servicios.Count == 1 ? "1 servicio" : servicios.Count + " servicios";
            RadGridServiciosPendientes.MasterTableView.GetColumn("EliminarPendiente").Visible = IdLineaCotizada == 0;
            RadGridServiciosPendientes.DataSource = servicios.Select(item => new
            {
                TOKEN = item.Token,
                LINEA = item.LineaNombre,
                SERVICIO = item.Servicio,
                CANTIDAD = item.Cantidad,
                PRECIO = item.Precio,
                DESCUENTO = item.DescuentoPorcentaje,
                IVA = item.Iva,
                TOTAL = item.Total,
                AREA_LEGAL = item.EsLegal ? item.AreaLegal : "",
                PRIORIDAD_LEGAL = item.EsLegal ? item.PrioridadLegal : "",
                ENTREGA = item.FechaEntrega
            }).ToList();
            RadGridServiciosPendientes.DataBind();
        }

        private void LimpiarServiciosPendientes()
        {
            Session.Remove(ClaveServiciosPendientes);
            ViewState["OportunidadServiciosPendientes"] = null;
            ViewState["OportunidadDescripcion"] = null;
            ViewState["OportunidadPrioridad"] = null;
            if (pnlServiciosPendientes != null)
                pnlServiciosPendientes.Visible = false;
        }

        private static string ClaveUnicaVenta(VentaServicioPendiente servicio)
        {
            string proceso = (servicio.Proceso ?? string.Empty).Trim().ToUpperInvariant();
            if (!string.IsNullOrEmpty(proceso))
                return servicio.IdCliente + "|" + servicio.IdServicio + "|PROCESO|" + proceso;

            string numero = (servicio.NumCotizacion ?? string.Empty).Trim().ToUpperInvariant();
            if (!string.IsNullOrEmpty(numero))
                return servicio.IdCliente + "|" + servicio.IdServicio + "|NUM|" +
                    servicio.FechaVenta.Year + "|" + numero;

            return servicio.IdCliente + "|" + servicio.IdServicio + "|PERIODO|" +
                servicio.Periodicidad + "|" + (servicio.Anio ?? string.Empty).Trim() + "|" +
                (servicio.Mes ?? string.Empty).Trim() + "|" +
                (servicio.AnioHasta ?? string.Empty).Trim() + "|" +
                (servicio.MesHasta ?? string.Empty).Trim() + "|" +
                servicio.FechaVenta.Date.ToString("yyyyMMdd", CultureInfo.InvariantCulture);
        }

        private static bool ExisteVentaGuardada(
            Datos.DB_9AE444_facturacionAvEntities contexto,
            VentaServicioPendiente servicio, int ventaExcluida, int? oportunidadCotizacion)
        {
            string proceso = (servicio.Proceso ?? string.Empty).Trim().ToUpperInvariant();
            string numero = (servicio.NumCotizacion ?? string.Empty).Trim().ToUpperInvariant();
            var ventas = contexto.GTCLIENTESSERVICIOS.Where(a =>
                a.sec != ventaExcluida && a.idCliente == servicio.IdCliente &&
                a.idServicio == servicio.IdServicio &&
                (a.estado ?? "") != "ELIMINADO" &&
                (a.estado ?? "") != "COTIZACION");

            if (servicio.CotizacionId > 0)
            {
                // El número de proceso es común a las líneas de una cotización.
                var otrasLineas = LineasPorNumero(contexto, servicio.IdCliente, numero)
                    .Where(a => a.OportunidadId == oportunidadCotizacion && a.sec != servicio.CotizacionId)
                    .Select(a => a.sec);
                return ventas.Any(a => a.CotizacionOrigenId == servicio.CotizacionId
                    || ((a.proceso ?? "").Trim().ToUpper() == proceso
                        && (!a.CotizacionOrigenId.HasValue || !otrasLineas.Contains(a.CotizacionOrigenId.Value))));
            }

            if (!string.IsNullOrEmpty(proceso))
                return ventas.Any(a => (a.proceso ?? "").Trim().ToUpper() == proceso);

            if (!string.IsNullOrEmpty(numero))
            {
                DateTime inicioAnio = new DateTime(servicio.FechaVenta.Year, 1, 1);
                DateTime inicioAnioSiguiente = inicioAnio.AddYears(1);
                return ventas.Any(a =>
                    (a.NumCotizacion ?? "").Trim().ToUpper() == numero &&
                    a.FechaVenta >= inicioAnio && a.FechaVenta < inicioAnioSiguiente);
            }

            DateTime fechaVenta = servicio.FechaVenta.Date;
            DateTime fechaSiguiente = fechaVenta.AddDays(1);
            return ventas.Any(a =>
                a.periodicidad == servicio.Periodicidad &&
                (a.anio ?? "") == (servicio.Anio ?? "") &&
                (a.mes ?? "") == (servicio.Mes ?? "") &&
                (a.anioHasta ?? "") == (servicio.AnioHasta ?? "") &&
                (a.mesHasta ?? "") == (servicio.MesHasta ?? "") &&
                a.FechaVenta >= fechaVenta && a.FechaVenta < fechaSiguiente);
        }

        private static bool TieneColumnasVinculoOrigen(Datos.DB_9AE444_facturacionAvEntities contexto)
        {
            try
            {
                int? disponibles = contexto.Database.SqlQuery<int?>(
                    "SELECT CASE WHEN COL_LENGTH('dbo.GTCLIENTESSERVICIOS', 'OportunidadId') IS NOT NULL " +
                    "AND COL_LENGTH('dbo.GTCLIENTESSERVICIOS', 'CotizacionOrigenId') IS NOT NULL THEN 1 ELSE 0 END")
                    .FirstOrDefault();
                return disponibles.GetValueOrDefault() == 1;
            }
            catch
            {
                return false;
            }
        }

        private void GuardarLoteServicios(string estadoAprobado, string estadoOrdenDevolucion = null)
        {
            if (ObtenerOrigenDeclaracionRenta() > 0 && MovimientoDeclaracionRentaId <= 0)
            {
                mostrarMensaje("VALIDE EL SALDO A FAVOR DE LA DECLARACION DE ORIGEN ANTES DE GENERAR EL RECLAMO");
                return;
            }

            int serviciosOportunidadPendientes = ObtenerServiciosOportunidadPendientes().Count;
            if (serviciosOportunidadPendientes > 0)
            {
                mostrarMensaje("AÚN HAY " + serviciosOportunidadPendientes
                    + " SERVICIO" + (serviciosOportunidadPendientes == 1 ? "" : "S")
                    + " DE LA OPORTUNIDAD POR CONFIGURAR. USE EL BOTÓN AGREGAR Y CONTINUAR");
                return;
            }

            bool esCotizacion = EsModoCotizacion();
            string numeroCotizacionLote = esCotizacion ? txtCotizacion.Text.Trim() : null;
            if (esCotizacion && numeroCotizacionLote.Length == 0)
            {
                mostrarMensaje("INGRESE EL NÚMERO DE COTIZACIÓN");
                return;
            }
            if (esCotizacion && numeroCotizacionLote.Length > txtCotizacion.MaxLength)
            {
                mostrarMensaje("EL NÚMERO DE COTIZACIÓN DEBE TENER HASTA 50 CARACTERES");
                return;
            }
            bool guardarIncompleta = estadoAprobado == VentasFlujoService.EstadoIncompleta;
            int idBorrador = Convert.ToInt32(ViewState["VentaIncompletaEditada"] ?? 0);
            int idCotizacionOrigen = esCotizacion ? 0 : ObtenerCotizacionOrigenId();
            List<VentaServicioPendiente> servicios;
            if (idCotizacionOrigen > 0)
            {
                if (guardarIncompleta || !PrepararConversionCotizacion(out servicios))
                    return;
            }
            else
            {
                servicios = new List<VentaServicioPendiente>(ServiciosPendientes);
                if (v.validaNumInt(ddlServicios.SelectedValue) > 0)
                {
                    VentaServicioPendiente actual;
                    if (!CapturarServicioActual(out actual, true,
                        EsModoDevoluciones() && estadoOrdenDevolucion == GestionTributaria.OrdenesDevolucionesService.EstadoPreanalisis, guardarIncompleta))
                        return;
                    servicios.Add(actual);
                }
            }

            if (idBorrador > 0 && (servicios.Count != 1 || v.validaNumInt(ddlServicios.SelectedValue) <= 0))
            {
                mostrarMensaje("COMPLETE EL SERVICIO DE LA VENTA INCOMPLETA");
                return;
            }

            if (servicios.Count == 0)
            {
                mostrarMensaje("AGREGUE AL MENOS UN SERVICIO ANTES DE CONTINUAR");
                return;
            }

            foreach (var servicio in servicios)
            {
                if (FacturacionElectronicaFlujoService.EsServicioEmisionFacturas(servicio.Servicio))
                    servicio.CondicionPago = CondicionContado;
                if (!EsContadoAlFinalizar(servicio.CondicionPago, servicio.EsVentaDevoluciones, servicio.Servicio))
                    continue;
                servicio.Anticipo = 0m;
                servicio.Saldo = servicio.Total;
                servicio.BancoPago = null;
                servicio.NumeroComprobante = null;
            }

            if (!esCotizacion && !guardarIncompleta
                && estadoOrdenDevolucion != GestionTributaria.OrdenesDevolucionesService.EstadoPreanalisis
                && servicios.Any(item => GestionTributaria.OrdenesDevolucionesService.EsServicioReclamoId(item.IdServicio)))
            {
                mostrarMensaje("EL RECLAMO REQUIERE PREANÁLISIS Y ACEPTACIÓN DEL CLIENTE ANTES DE REGISTRAR LA VENTA DEFINITIVA");
                return;
            }

            if (!esCotizacion && servicios.Any(item => !EsContadoAlFinalizar(item.CondicionPago, item.EsVentaDevoluciones, item.Servicio)
                && !GestionTributaria.OrdenesDevolucionesGestionService.CumpleAnticipoCredito(
                    GestionTributaria.OrdenesDevolucionesService.EsTerceraEdad(item.Servicio), item.CondicionPago, item.Total, item.Anticipo)))
            {
                mostrarMensaje("PARA UNA VENTA A CRÉDITO EL TOTAL DEBE SER POSITIVO Y EL ANTICIPO DEBE CUBRIR AL MENOS EL 50 %, INCLUSO EN PREANÁLISIS");
                return;
            }

            try { ValidarGuardadoRenovacion(servicios, estadoAprobado); }
            catch (InvalidOperationException ex) { ErrorRenovacion(ex); return; }

            bool esSolicitudRenta = estadoOrdenDevolucion == GestionTributaria.OrdenesDevolucionesService.EstadoPreanalisis
                && EsSolicitudPreanalisisRenta();
            bool esSolicitudRetencionIva = estadoOrdenDevolucion == GestionTributaria.OrdenesDevolucionesService.EstadoPreanalisis
                && EsSolicitudPreanalisisRetencionIva();
            if (!esCotizacion && string.Equals(Convert.ToString(Session["modulo"]), "COMERCIAL", StringComparison.OrdinalIgnoreCase)
                && servicios.Any(item => !(esSolicitudRenta && GestionTributaria.OrdenesDevolucionesService.EsServicioRentaId(item.IdServicio))
                    && !(esSolicitudRetencionIva && GestionTributaria.OrdenesDevolucionesService.EsServicioRetencionIvaId(item.IdServicio))
                    && !Clases.PeriodicidadComercialServicio.Valida(item.IdServicio, item.Periodicidad, 0, 0)))
            {
                mostrarMensaje("EL LOTE CONTIENE UNA PERIODICIDAD NO PERMITIDA PARA EL SERVICIO");
                return;
            }

            try
            {
                if (!esCotizacion && EsModoDevoluciones())
                {
                    if (estadoOrdenDevolucion == GestionTributaria.OrdenesDevolucionesService.EstadoProcesar
                        && servicios.Any(item => item.IdServicio == GestionTributaria.OrdenesDevolucionesService.ServicioIvaDiscapacitadosId))
                    {
                        mostrarMensaje("DEVOLUCIÓN IVA DISCAPACITADOS REQUIERE PREANÁLISIS, ACEPTACIÓN DEL CLIENTE Y COBRO EN COBRANZA ANTES DE PROCESAR");
                        return;
                    }
                    if (estadoOrdenDevolucion == GestionTributaria.OrdenesDevolucionesService.EstadoProcesar
                        && servicios.Any(item => (item.IdServicio == GestionTributaria.OrdenesDevolucionesService.ServicioIvaTerceraEdadId
                            || GestionTributaria.OrdenesDevolucionesService.EsTerceraEdad(item.Servicio))
                            && GrupoTerceraEdadVenta(item.IdCliente) != 1))
                    {
                        mostrarMensaje("TERCERA EDAD CLIENTE NUEVO (GRUPO 2) REQUIERE PREANÁLISIS, ACEPTACIÓN DEL CLIENTE Y COBRO EN COBRANZA ANTES DE PROCESAR");
                        return;
                    }
                    if (estadoOrdenDevolucion == GestionTributaria.OrdenesDevolucionesService.EstadoPreanalisis
                        && servicios.Any(item => (item.IdServicio == GestionTributaria.OrdenesDevolucionesService.ServicioIvaTerceraEdadId
                            || GestionTributaria.OrdenesDevolucionesService.EsTerceraEdad(item.Servicio))
                            && GrupoTerceraEdadVenta(item.IdCliente) == 1))
                    {
                        mostrarMensaje("TERCERA EDAD CLIENTE ANTIGUO (GRUPO 1) DEBE ENVIARSE DIRECTAMENTE MEDIANTE PROCESAR");
                        return;
                    }
                }
            }
            catch (SqlException)
            {
                mostrarMensaje("NO SE PUDO VALIDAR EL GRUPO DE TERCERA EDAD. REVISE LA ESTRUCTURA DE DATOS");
                return;
            }
            if (MovimientoDeclaracionRentaId > 0)
            {
                using (var db = new Datos.DB_9AE444_facturacionAvEntities())
                {
                    int movimientoId = MovimientoDeclaracionRentaId;
                    var movimiento = db.GTINICIAL.SingleOrDefault(a => a.sec == movimientoId);
                    if (movimiento == null || servicios.Count != 1 || !EsModoDevoluciones() || esCotizacion
                        || servicios[0].IdCliente != movimiento.idCli
                        || servicios[0].Anio != movimiento.anio.GetValueOrDefault().ToString(CultureInfo.InvariantCulture)
                        || !GestionTributaria.OrdenesDevolucionesService.EsServicioRentaId(servicios[0].IdServicio))
                    {
                        mostrarMensaje("EL RECLAMO DEBE CORRESPONDER AL CLIENTE Y EJERCICIO DE LA DECLARACION DE ORIGEN");
                        return;
                    }

                    var calculo = new GestionTributaria.CalculoDeclaracionRenta(movimiento);
                    if (!calculo.TieneSaldoReclamable)
                    {
                        mostrarMensaje("LA DECLARACION DE ORIGEN NO TIENE SALDO A FAVOR RECLAMABLE");
                        return;
                    }
                    servicios[0].ValorSaldoFavorEstimado = calculo.SaldoFavor;
                }
            }
            if (EsModoDevoluciones() || servicios.Any(s => GestionTributaria.OrdenesDevolucionesService.EsServicioDevolucionId(s.IdServicio)))
            {
                foreach (var sItem in servicios)
                {
                    if (GestionTributaria.OrdenesDevolucionesService.EsServicioRentaPorDescripcion(sItem.Servicio))
                    {
                        if (sItem.ValorSaldoFavorEstimado == null || sItem.ValorSaldoFavorEstimado.Value <= 0)
                        {
                            mostrarMensaje("EL VALOR DEL SALDO A FAVOR ESTIMADO (CASILLA 869) DEBE SER MAYOR A CERO");
                            return;
                        }
                        try
                        {
                            GestionTributaria.OrdenesDevolucionesService.ValidarOrdenNoDuplicada(sItem.IdCliente, sItem.IdServicio, sItem.Anio);
                        }
                        catch (InvalidOperationException ex)
                        {
                            mostrarMensaje(ex.Message.ToUpperInvariant());
                            return;
                        }
                        catch (SqlException ex) when (ex.Number == 51301)
                        {
                            mostrarMensaje("OPERACION RECHAZADA: YA EXISTE UNA ORDEN ACTIVA PARA ESTE CLIENTE, SERVICIO Y EJERCICIO FISCAL.");
                            return;
                        }
                    }
                }
            }

            if (!esCotizacion && !guardarIncompleta && !esSolicitudRenta
                && (EsModoDevoluciones() || servicios.Any(s => GestionTributaria.OrdenesDevolucionesService.EsServicioDevolucionId(s.IdServicio)))
                && servicios.Any(s => GestionTributaria.OrdenesDevolucionesService.EsServicioRentaId(s.IdServicio)
                    || GestionTributaria.OrdenesDevolucionesService.EsServicioRentaPorDescripcion(s.Servicio)))
            {
                try
                {
                    ExigirDocumentosObligatoriosRenta(v.validaNumInt(lblIdVenta.Text),
                        ObtenerArchivosDevolucionPendientes().Select(archivo => archivo.Key));
                }
                catch (InvalidOperationException ex)
                {
                    mostrarMensaje(ex.Message);
                    return;
                }
            }

            if (!esCotizacion && estadoOrdenDevolucion != GestionTributaria.OrdenesDevolucionesService.EstadoPreanalisis
                && servicios.Any(item =>
                !EsContadoAlFinalizar(item.CondicionPago, item.EsVentaDevoluciones, item.Servicio) &&
                RequiereComprobanteVenta(item.EsVentaDevoluciones, esCotizacion, item.CondicionPago) &&
                (string.IsNullOrWhiteSpace(item.BancoPago) || string.IsNullOrWhiteSpace(item.NumeroComprobante))))
            {
                mostrarMensaje("COMPLETE BANCO Y NO. DE COMPROBANTE EN CADA SERVICIO DE LA VENTA");
                return;
            }

            if (servicios.Any(item => (esCotizacion || !item.EsVentaDevoluciones)
                && EsServicioConInstitucion(item.Servicio) && string.IsNullOrWhiteSpace(item.Institucion)))
            {
                mostrarMensaje("SELECCIONE LA INSTITUCIÓN EN CADA SERVICIO DE TRÁMITE");
                return;
            }

            if (!esCotizacion && idCotizacionOrigen == 0 && servicios.GroupBy(ClaveUnicaVenta).Any(grupo => grupo.Count() > 1))
            {
                mostrarMensaje("EL MISMO SERVICIO EST\u00c1 REPETIDO EN LA VENTA");
                return;
            }

            int idCliente = servicios[0].IdCliente;
            if (idCliente <= 0 || servicios.Any(item => item.IdCliente != idCliente))
            {
                mostrarMensaje("EL LOTE CONTIENE SERVICIOS DE CLIENTES DIFERENTES");
                return;
            }

            if (!esCotizacion)
            {
                int idVentaActualLote = v.validaNumInt(lblIdVenta.Text);
                foreach (var item in servicios)
                {
                    if (item.NegociacionConNumeros && GestionTributaria.AutorizacionNegociacionFirmadaService.EsServicioObligatorioAutorizacionFirmada(item.IdServicio))
                    {
                        var respaldo = GestionTributaria.AutorizacionNegociacionFirmadaService.ObtenerRespaldoParaClienteVenta(
                            idCliente, idVentaActualLote, item.AutorizacionFirmadaAtencionId);
                        if (respaldo == null)
                        {
                            string msgAuth = "DEBE SUBIR LA AUTORIZACIÓN FIRMADA Y RESPALDARLA EN CLIENTE 360 ANTES DE GUARDAR LA VENTA CON NEGOCIACIÓN CON NÚMEROS.";
                            if (lblMensajeAutorizacionFirmada != null)
                                lblMensajeAutorizacionFirmada.Text = "<span style=\"color:#b91c1c; font-weight:600;\"><i class=\"fa fa-exclamation-triangle\"></i> " + System.Web.HttpUtility.HtmlEncode(msgAuth) + "</span>";
                            mostrarMensaje(msgAuth);
                            return;
                        }
                        item.AutorizacionFirmadaAtencionId = respaldo.AtencionId;
                    }
                }
            }

            int idUsuario = (int)Session["userId"];
            int oportunidadId = idCotizacionOrigen == 0 ? ObtenerOportunidadOrigenId(idCliente) : 0;
            List<KeyValuePair<VentaServicioPendiente, Datos.GTCLIENTESSERVICIOS>> guardados =
                new List<KeyValuePair<VentaServicioPendiente, Datos.GTCLIENTESSERVICIOS>>();
            var renovacionesGrupo1PorItem = new Dictionary<VentaServicioPendiente, int>();
            Dictionary<int, string> estadosIniciales;

            try
            {
                using (Datos.DB_9AE444_facturacionAvEntities contexto = new Datos.DB_9AE444_facturacionAvEntities())
                using (var transaccion = contexto.Database.BeginTransaction(IsolationLevel.Serializable))
                {
                    if (EsSolicitudRenovacion)
                        GestionTributaria.RenovacionesService.Bloquear(contexto, renovacionActual, idUsuario, servicios[0].Periodicidad);
                    if (!esCotizacion)
                    {
                        foreach (var itemRec in servicios)
                        {
                            int? renVincular = GestionTributaria.RenovacionesService.ValidarRecurrenciaGrupo1EnTransaccion(
                                contexto, itemRec.IdCliente, itemRec.IdServicio, itemRec.Anio, itemRec.Mes,
                                itemRec.FechaVenta, EsSolicitudRenovacion ? (int?)renovacionActual.Id : null);
                            if (renVincular.HasValue && !EsSolicitudRenovacion)
                                renovacionesGrupo1PorItem[itemRec] = renVincular.Value;
                        }
                    }
                    // Los vínculos CRM/cotización son complementarios. Algunos respaldos locales
                    // aún no incluyen estas columnas, por lo que no deben impedir guardar la venta.
                    bool puedeVincularOrigen = TieneColumnasVinculoOrigen(contexto);

                    if (idCotizacionOrigen > 0)
                    {
                        if (!puedeVincularOrigen)
                            throw new InvalidOperationException("Falta el vínculo de origen en la base de datos de ventas.");
                        oportunidadId = ConfirmarLineasCotizadas(contexto, idCotizacionOrigen, servicios);
                    }

                    if (esCotizacion
                        && LineasPorNumero(contexto, idCliente, numeroCotizacionLote).Any())
                        throw new InvalidOperationException("Ya existe una cotización con ese número para el cliente.");

                    Datos.GTCLIENTESSERVICIOS borrador = null;
                    if (idBorrador > 0)
                    {
                        borrador = contexto.GTCLIENTESSERVICIOS.SqlQuery(
                            @"SELECT * FROM dbo.GTCLIENTESSERVICIOS WITH (UPDLOCK, HOLDLOCK)
                              WHERE sec=@venta AND estado='INCOMPLETA' AND estadoAprobado='INCOMPLETA'
                                AND ISNULL(estadoEliminado,'NO')<>'SI'",
                            new SqlParameter("@venta", idBorrador)).SingleOrDefault();
                        if (borrador == null || borrador.idCliente != idCliente)
                            throw new InvalidOperationException("La venta incompleta ya no está disponible para edición.");
                    }

                    if (!esCotizacion && servicios.Any(item =>
                        ExisteVentaGuardada(contexto, item, idBorrador, oportunidadId > 0 ? (int?)oportunidadId : null)))
                        throw new VentaDuplicadaException();

                    foreach (VentaServicioPendiente item in servicios)
                    {
                        Datos.GTCLIENTESSERVICIOS registro = borrador ?? new Datos.GTCLIENTESSERVICIOS();
                        registro.fechaRegistro = item.FechaVenta;
                        registro.FechaVenta = item.FechaVenta;
                        registro.NumCotizacion = esCotizacion ? numeroCotizacionLote : item.NumCotizacion;
                        registro.proceso = esCotizacion ? null : item.Proceso;
                        registro.total = item.Total;
                        registro.cantidad = item.Cantidad;
                        registro.iva = item.Iva;
                        registro.anticipo = item.Anticipo;
                        registro.condicionesPago = item.CondicionPago;
                        registro.acuerdoPago = !esCotizacion && (item.CondicionPago == CondicionContado || item.CondicionPago == CondicionCredito)
                                && (!string.IsNullOrWhiteSpace(item.BancoPago) || !string.IsNullOrWhiteSpace(item.NumeroComprobante))
                                ? "Banco: " + item.BancoPago + " | No. de Comprobante: " + item.NumeroComprobante : null;
                        registro.institucion = !esCotizacion && item.EsVentaDevoluciones
                            ? GestionTributaria.OrdenesDevolucionesService.InstitucionSri : item.Institucion;
                        registro.Especificaciones = item.Especificaciones;
                        registro.FechaEntrega = item.FechaEntrega;
                        registro.idCliente = item.IdCliente;
                        registro.idServicio = item.IdServicio;
                        registro.idVendedor1 = item.IdVendedor1;
                        registro.idVendedor2 = item.IdVendedor2;
                        registro.porcentajeIva = item.PorcentajeIva;
                        registro.aprobacion = esCotizacion ? "PENDIENTE ACEPTACION" :
                                (item.CondicionPago == CondicionSinAnticipo
                                    ? "PENDIENTE COORDINADOR COMERCIAL"
                                    : "NO REQUIERE APROBACION");
                        registro.estadoAprobado = estadoAprobado;
                        registro.estadoEliminado = "NO";
                        registro.valor = item.Precio;
                        registro.rebaja = item.DescuentoPorcentaje.ToString(CultureInfo.InvariantCulture);
                        registro.anio = item.Anio;
                        registro.mes = item.Mes;
                        registro.anioHasta = item.AnioHasta;
                        registro.mesHasta = item.MesHasta;
                        registro.Detalle = item.Detalle;
                        registro.cargoExtra = item.CargoExtra;
                        registro.lineaServicio = item.LineaServicio;
                        registro.idUser = idUsuario;
                        registro.estado = esCotizacion
                                ? "COTIZACION"
                                : (string.Equals(estadoAprobado, VentasFlujoService.EstadoIncompleta, StringComparison.OrdinalIgnoreCase)
                                    ? "INCOMPLETA"
                                    : item.EstadoInterno);
                        registro.periodicidad = esSolicitudRenta && GestionTributaria.OrdenesDevolucionesService.EsServicioRentaId(item.IdServicio)
                             ? (int?)null : item.Periodicidad;
                        registro.idEjecutivoCuenta = item.IdEjecutivoCuenta;
                        registro.TasaDevolucion = item.TasaDevolucion;
                        registro.valorReclamo = item.ValorReclamo;
                        registro.estadoProceso = 2;
                        if (borrador == null)
                        {
                            registro.vendido = false;
                            contexto.GTCLIENTESSERVICIOS.Add(registro);
                        }
                        guardados.Add(new KeyValuePair<VentaServicioPendiente, Datos.GTCLIENTESSERVICIOS>(item, registro));
                    }

                    contexto.SaveChanges();

                    estadosIniciales = guardados.ToDictionary(guardado => guardado.Value.sec, guardado => guardado.Value.estado);

                    foreach (var guardado in guardados.Where(g => g.Key.ObligadoContabilidadIva.HasValue))
                        GestionTributaria.ArrastreIvaRepository.GuardarObligacionContable(
                            contexto, guardado.Value.sec, guardado.Key.IdServicio, guardado.Key.ObligadoContabilidadIva.Value);

                    if (!esCotizacion)
                        foreach (KeyValuePair<VentaServicioPendiente, Datos.GTCLIENTESSERVICIOS> guardado in guardados)
                            if (GestionTributaria.OrdenesDevolucionesService.EsServicioReclamoId(guardado.Key.IdServicio))
                            {
                                contexto.Database.ExecuteSqlCommand("UPDATE dbo.GTCLIENTESSERVICIOS SET NegociacionConNumeros=@negociacion WHERE sec=@venta",
                                    new SqlParameter("@negociacion", guardado.Key.NegociacionConNumeros),
                                    new SqlParameter("@venta", guardado.Value.sec));

                                if (guardado.Key.NegociacionConNumeros && guardado.Key.AutorizacionFirmadaAtencionId > 0)
                                    GestionTributaria.AutorizacionNegociacionFirmadaService.VincularAutorizacionConVenta(
                                        (SqlConnection)contexto.Database.Connection,
                                        (SqlTransaction)transaccion.UnderlyingTransaction,
                                        guardado.Key.AutorizacionFirmadaAtencionId,
                                        guardado.Key.IdCliente,
                                        guardado.Value.sec);
                            }

                    if (!esCotizacion)
                        foreach (KeyValuePair<VentaServicioPendiente, Datos.GTCLIENTESSERVICIOS> guardado in guardados)
                            if (guardado.Key.EsVentaDevoluciones
                                && GestionTributaria.OrdenesDevolucionesService.EsTerceraEdad(guardado.Key.Servicio))
                                GestionTributaria.OrdenesDevolucionesService.RegistrarGrupoTerceraEdad(
                                    contexto, guardado.Key.IdCliente, idUsuario);

                    if (idBorrador == 0 && puedeVincularOrigen)
                    {
                        foreach (KeyValuePair<VentaServicioPendiente, Datos.GTCLIENTESSERVICIOS> guardado in guardados)
                        {
                            contexto.Database.ExecuteSqlCommand(@"
                                UPDATE GTCLIENTESSERVICIOS
                                   SET OportunidadId=@oportunidad,
                                       CotizacionOrigenId=@cotizacion
                                 WHERE sec=@sec",
                                new SqlParameter("@oportunidad", oportunidadId > 0 ? (object)oportunidadId : DBNull.Value),
                                new SqlParameter("@cotizacion", guardado.Key.CotizacionId > 0 ? (object)guardado.Key.CotizacionId : DBNull.Value),
                                new SqlParameter("@sec", guardado.Value.sec));
                        }
                    }

                    foreach (KeyValuePair<VentaServicioPendiente, Datos.GTCLIENTESSERVICIOS> guardado in guardados)
                    {
                        if (idBorrador == 0 && !esCotizacion
                            && ContratoServicios.RequiereContrato(guardado.Key.Servicio)
                            && !ContratoServicios.EstaTemporalmenteDesactivado(guardado.Key.LineaServicio, guardado.Key.Servicio))
                            contexto.Database.ExecuteSqlCommand("UPDATE GTCLIENTESSERVICIOS SET ContratoFirmado = 0 WHERE sec = @sec", new SqlParameter("@sec", guardado.Value.sec));
                    }

                    foreach (KeyValuePair<VentaServicioPendiente, Datos.GTCLIENTESSERVICIOS> guardado in guardados)
                    {
                        if (guardado.Key.EsLegal)
                        {
                            GuardarDetalleLegal(
                                contexto.Database.Connection,
                                transaccion.UnderlyingTransaction,
                                guardado.Value.sec,
                                guardado.Key);
                        }
                        if (guardado.Key.DesgloseServicio != null)
                        {
                            GestionTributaria.ServicioDesgloseService.GuardarEnTransaccion(
                                (SqlConnection)contexto.Database.Connection,
                                (SqlTransaction)transaccion.UnderlyingTransaction,
                                guardado.Value.sec,
                                guardado.Key.IdServicio,
                                guardado.Key.DesgloseServicio,
                                idUsuario,
                                guardado.Key.CotizacionId > 0 ? (int?)guardado.Key.CotizacionId : null);
                        }
                    }

                    foreach (KeyValuePair<VentaServicioPendiente, Datos.GTCLIENTESSERVICIOS> guardado in guardados)
                    {
                        GestionTributaria.VentaRevisionService.Guardar(contexto, guardado.Value.sec,
                            guardado.Key.CantidadFacturasEmitir, guardado.Key.FechaVencimientoServicio, guardado.Key.EsVentaDevoluciones);
                        if (!esCotizacion && !guardarIncompleta && !guardado.Key.EsVentaDevoluciones)
                            VentasFlujoService.IniciarBorradorDeclaracion(contexto, guardado.Value.sec, guardado.Key.Servicio);
                        if (!string.IsNullOrEmpty(guardado.Key.TipoRequisitosFirma))
                            GestionTributaria.VentaRevisionService.GuardarTipoFirma(contexto, guardado.Value.sec, guardado.Key.TipoRequisitosFirma);
                        if (!string.IsNullOrEmpty(guardado.Key.DatosElectronicos))
                            GestionTributaria.VentaElectronicaDatosService.Guardar(contexto, guardado.Value.sec,
                                idUsuario, guardado.Key.DatosElectronicos, copiarFacturas: guardado.Key.CotizacionId > 0);
                        if (idBorrador > 0 || guardado.Key.ConfiguracionServicio.Count > 0)
                            GestionTributaria.VentaRevisionService.GuardarConfiguracion(contexto, guardado.Value.sec, guardado.Key.ConfiguracionServicio);
                        GestionTributaria.VentaRevisionService.GuardarRequisitos(contexto, guardado.Value.sec,
                            guardado.Key.Requisitos, idBorrador > 0);
                        if (guardado.Key.CotizacionId > 0
                            && !string.IsNullOrWhiteSpace(guardado.Key.PayloadPatrimonial)
                            && guardado.Key.PayloadPatrimonial != "[]")
                            GestionTributaria.AnexoPatrimonialStore.GuardarEnTransaccion(
                                (SqlTransaction)transaccion.UnderlyingTransaction,
                                guardado.Value.sec, idUsuario, guardado.Key.PayloadPatrimonial);
                    }

                    foreach (var guardado in guardados)
                    {
                        if (!esCotizacion && GestionTributaria.OrdenesDevolucionesService.EsReclamoRentaId(guardado.Key.IdServicio))
                        {
                            var periodosItem = (guardado.Key.PeriodosRenta != null && guardado.Key.PeriodosRenta.Count > 0)
                                ? guardado.Key.PeriodosRenta
                                : LeerPeriodosRentaSeleccionados();
                            GestionTributaria.ReclamoRentaPeriodosService.GuardarPeriodosVenta(
                                (SqlConnection)contexto.Database.Connection,
                                (SqlTransaction)transaccion.UnderlyingTransaction,
                                guardado.Value.sec,
                                periodosItem,
                                idUsuario);
                        }
                    }

                    foreach (var guardado in guardados)
                    {
                        if (!esCotizacion && !guardarIncompleta
                            && (guardado.Key.EsVentaDevoluciones || GestionTributaria.OrdenesDevolucionesService.EsServicioDevolucionId(guardado.Key.IdServicio)))
                        {
                            VentasFlujoService.PrepararVentaDevolucionEnTransaccion(
                                (SqlConnection)contexto.Database.Connection,
                                (SqlTransaction)transaccion.UnderlyingTransaction,
                                guardado.Value,
                                idUsuario,
                                estadoOrdenDevolucion,
                                guardado.Key.ValorSaldoFavorEstimado,
                                guardado.Key.OrdenOrigenId);
                        }
                    }

                    contexto.SaveChanges();
                    if (idCotizacionOrigen > 0 && oportunidadId > 0)
                        MarcarOportunidadCotizadaComoGanada(contexto, oportunidadId, idUsuario);
                    if (EsSolicitudRenovacion)
                        GestionTributaria.RenovacionesService.VincularVenta(contexto, renovacionActual, idUsuario, guardados.Single().Value.sec, guardados.Single().Key.Periodicidad);
                    transaccion.Commit();
                    if (EsSolicitudRenovacion) ventaRenovacionCreada = true;
                }
            }
            catch (VentaDuplicadaException)
            {
                mostrarMensaje("LA VENTA YA FUE REGISTRADA. NO SE CRE\u00d3 UN DUPLICADO");
                return;
            }
            catch (CotizacionNoDisponibleException)
            {
                mostrarMensaje("LA COTIZACIÓN YA FUE CONVERTIDA O CAMBIÓ. VUELVA AL REPOSITORIO.");
                return;
            }
            catch (InvalidOperationException ex)
            {
                System.Diagnostics.Trace.TraceError("Error al guardar lote de venta/cotización: {0}", ex);
                mostrarMensaje("NO SE REGISTRÓ NINGÚN SERVICIO. " + ex.Message);
                return;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.TraceError("Error al guardar lote de venta/cotización: {0}", ex);
                mostrarMensaje("NO FUE POSIBLE GUARDAR TODOS LOS SERVICIOS. NO SE REGISTRÓ NINGUNO");
                return;
            }

            List<string> advertencias = new List<string>();
            foreach (KeyValuePair<VentaServicioPendiente, Datos.GTCLIENTESSERVICIOS> guardado in guardados)
            {
                VentaServicioPendiente item = guardado.Key;
                int idRegistro = guardado.Value.sec;

                // El historial usa otra conexión y su clave foránea requiere que la venta esté confirmada.
                string estadoInicial = estadosIniciales[idRegistro];
                GestionTributaria.VentaHistorialService.Registrar(idRegistro, idUsuario, null, estadoInicial,
                    "Venta registrada por Comercial", "COMERCIAL");
                if (guardado.Value.estado == "COORDINADORC" && estadoInicial != guardado.Value.estado)
                    VentasFlujoService.RegistrarHistorialSinAnticipo(idRegistro, idUsuario, estadoInicial);

                if (!esCotizacion && !guardarIncompleta && item.DesgloseServicio != null)
                {
                    try
                    {
                        GestionTributaria.ServicioDesgloseService.GenerarYGuardarFichaInternaAutomatica(
                            idRegistro, idUsuario, Server.MapPath("~/imagenes/numeros-logo.png"));
                    }
                    catch (Exception exFicha)
                    {
                        System.Diagnostics.Trace.TraceError("Error al generar ficha interna automática para venta #{0}: {1}", idRegistro, exFicha);
                        advertencias.Add("ficha interna de " + item.Servicio + " (pendiente de generación)");
                    }
                }

                if (item.CotizacionId == 0
                    && !string.IsNullOrWhiteSpace(item.PayloadPatrimonial) && item.PayloadPatrimonial != "[]")
                {
                    try
                    {
                        string errorPatrimonial;
                        if (!GestionTributaria.AnexoPatrimonialStore.Guardar(idRegistro, idUsuario, item.PayloadPatrimonial, out errorPatrimonial))
                            advertencias.Add("anexo patrimonial de " + item.Servicio);
                    }
                    catch
                    {
                        advertencias.Add("anexo patrimonial de " + item.Servicio);
                    }
                }

                try
                {
                    if (esCotizacion)
                        continue;

                    if (guardarIncompleta)
                        continue;

                    bool esDevolucionPreparada = item.EsVentaDevoluciones || GestionTributaria.OrdenesDevolucionesService.EsServicioDevolucionId(item.IdServicio);
                    if (!esDevolucionPreparada)
                        VentasFlujoService.PrepararVentaNueva(idRegistro, idUsuario, estadoOrdenDevolucion, item.ValorSaldoFavorEstimado, item.OrdenOrigenId);
                    if (estadoOrdenDevolucion == GestionTributaria.OrdenesDevolucionesService.EstadoProcesar
                        && item.IdServicio == GestionTributaria.OrdenesDevolucionesService.ServicioIvaTerceraEdadId
                        && GrupoTerceraEdadVenta(item.IdCliente) == 1)
                    {
                        GestionTributaria.OrdenesDevolucionesGestionService.DirigirGrupo1DirectoAAceptadas(idRegistro, idUsuario);
                    }
                    int renIdManual;
                    if (!EsSolicitudRenovacion && renovacionesGrupo1PorItem.TryGetValue(item, out renIdManual) && renIdManual > 0)
                    {
                        GestionTributaria.RenovacionesService.VincularVentaManualGrupo1(idRegistro, renIdManual, idUsuario, item.Periodicidad);
                    }
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Trace.TraceError("Error al preparar venta nueva: {0}", ex);
                    advertencias.Add(item.EsVentaDevoluciones ? ("orden de devoluciones del proceso " + item.Proceso + ": " + ex.Message) : ("notificación de " + item.Servicio + ": " + ex.Message));
                }
            }

            List<KeyValuePair<VentaServicioPendiente, Datos.GTCLIENTESSERVICIOS>> devoluciones =
                guardados.Where(item => item.Key.EsVentaDevoluciones).ToList();
            var mensajesDocumentos = new List<string>();
            if (!esCotizacion && !esSolicitudRenta)
            {
                if (devoluciones.Count == 1)
                    mensajesDocumentos = GuardarDocumentoDevolucionSiExiste(devoluciones[0].Value.sec);
                else if (devoluciones.Count > 1)
                    advertencias.Add("documentos de la devolución: adjúntelos desde la edición de cada venta");
            }
            var documentosFallidos = mensajesDocumentos
                .Where(mensaje => !mensaje.StartsWith("Documento cargado:", StringComparison.OrdinalIgnoreCase))
                .ToList();
            if (documentosFallidos.Count > 0)
                advertencias.Add("documentos de la devolución: " + string.Join("; ", documentosFallidos));

            bool avisoEnPopup = false;
            if (MovimientoDeclaracionRentaId > 0)
            {
                try
                {
                    avisoEnPopup = VincularOrigenDeclaracionSiAplica(guardados.Single().Value.sec, advertencias.Count == 0);
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Trace.TraceError("Error al vincular la declaración de origen: {0}", ex);
                    advertencias.Add("vínculo entre la declaración y el expediente de reclamo");
                }
            }

            if (!esCotizacion && idCotizacionOrigen > 0)
                NotificacionesAutomaticasService.NotificarCotizacionAceptada(
                    guardados.Select(a => a.Value.sec).FirstOrDefault(), idUsuario);

            int cantidadGuardada = guardados.Count;
            LimpiarServiciosPendientes();
            limpiarDespuesDeGuardar();
            EnlazarServiciosPendientes();
            if (idCotizacionOrigen > 0)
            {
                ViewState.Remove("IdLineaCotizada");
                Button4.Visible = false;
            }

            string mensajeFinal;
            bool esPreanalisisDevolucion = estadoOrdenDevolucion == GestionTributaria.OrdenesDevolucionesService.EstadoPreanalisis
                || EsSolicitudPreanalisisRetencionIva();
            if (esCotizacion)
            {
                mensajeFinal = cantidadGuardada == 1
                    ? "COTIZACIÓN REGISTRADA EN EL REPOSITORIO"
                    : cantidadGuardada + " SERVICIOS DE LA COTIZACIÓN REGISTRADOS EN EL REPOSITORIO";
            }
            else if (idCotizacionOrigen > 0)
            {
                mensajeFinal = "VENTA CREADA DESDE LA COTIZACIÓN (" + cantidadGuardada + " SERVICIOS)";
            }
            else if (esPreanalisisDevolucion)
            {
                mensajeFinal = cantidadGuardada == 1
                    ? "PREANÁLISIS ENVIADO CORRECTAMENTE"
                    : cantidadGuardada + " PREANÁLISIS ENVIADOS CORRECTAMENTE";
            }
            else
            {
                mensajeFinal = cantidadGuardada == 1
                    ? "1 SERVICIO REGISTRADO"
                    : cantidadGuardada + " SERVICIOS REGISTRADOS";
            }
            if (!esCotizacion && guardados.Any(item =>
                ContratoServicios.RequiereContrato(item.Key.Servicio)
                && !ContratoServicios.EstaTemporalmenteDesactivado(item.Key.LineaServicio, item.Key.Servicio)))
                mensajeFinal += ". CONTRATO PENDIENTE: descárguelo y confírmelo desde la edición del servicio";
            if (advertencias.Count > 0)
                mensajeFinal += ". REVISE: " + string.Join(", ", advertencias.Distinct());
            if (!avisoEnPopup)
            {
                if (!esCotizacion && !guardarIncompleta && !procesandoLoteRenovaciones)
                {
                    string textoEnc = System.Web.HttpUtility.JavaScriptStringEncode(mensajeFinal);
                    string urlDestino = System.Web.HttpUtility.JavaScriptStringEncode(ResolveUrl("~/GestionTributaria/VentasConsultas.aspx"));
                    string scriptRedir = "(function(){var go=function(){window.location.href='" + urlDestino + "';};"
                        + "if(window.Swal&&Swal.fire){Swal.fire({icon:'success',title:'Venta registrada',text:'" + textoEnc + "',confirmButtonText:'Aceptar'}).then(go);}"
                        + "else{alert('" + textoEnc + "');go();}})();";
                    System.Web.UI.ScriptManager.RegisterStartupScript(this, GetType(), "msgboxRedirect", scriptRedir, true);
                }
                else
                {
                    mostrarMensaje(mensajeFinal);
                }
            }
        }
    }
}
