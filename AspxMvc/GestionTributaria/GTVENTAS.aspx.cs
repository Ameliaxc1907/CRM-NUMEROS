using AspxMvc.Clases;
using AspxMvc.GestionTributaria;
using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Web;
using System.Web.UI;
using System.Web.UI.WebControls;
using Telerik.Web.UI;

namespace AspxMvc
{
    public partial class GTVENTAS : System.Web.UI.Page
    {
        private const string CondicionContado = "1";
        private const string CondicionCredito = "2";
        private const string CondicionSinAnticipo = "3";
        private const decimal PorcentajeMinimoAnticipoCredito = 0.50m;

        private const string EstadoPendienteAprobacion = "PENDIENTE";
        private const string TipoReglaFijo = "FIJO";
        private const string TipoReglaPorcentaje = "PORCENTAJE";
        private const string TipoReglaVariable = "VARIABLE";
        private const string TipoReglaManual = "MANUAL";
        private class ReglaCotizacion
        {
            public string Tipo { get; set; }
            public decimal Precio { get; set; }
            public decimal Tasa { get; set; }
            public string Mensaje { get; set; }
        }

        private static readonly Dictionary<string, decimal> PreciosFijosCotizacion = new Dictionary<string, decimal>(StringComparer.OrdinalIgnoreCase)
        {
            { "AVISO DE ENTRADA IESS", 10m },
            { "AVISO DE SALIDA IESS", 10m },
            { "BAJA DE OBLIGACIONES MUNICIPALES", 30m },
            { "CONFIGURACION SISTEMA", 7m },
            { "ELABORACION ACTA FINIQUITO", 30m },
            { "ELABORACION DE CONTRATO TRABAJO", 40m },
            { "GENERACION COMPROBANTES PAGO IESS MIN TRAB SRI", 5m },
            { "GENERACION PATENTE ANUAL", 15m },
            { "IGUALACION PATENTE DESDE 3 ANOS", 12m },
            { "LEGALIZACION ACTA DE FINIQUITO", 10m },
            { "LEGALIZACION CONTRATO TRABAJO", 10m },
            { "LICENCIA LUAE", 30m },
            { "NOMINA PAQUETE BASICO", 20m },
            { "NOMINA PAQUETE IDEAL", 30m },
            { "NOMINA PAQUETE PREMIUM", 50m },
            { "OBTENCION CLAVE MUNICIPIO", 30m },
            { "OBTENCION CLAVE MUNICIPIO RUC SUSPENDIDO", 40m },
            { "PROYECCION DE GASTOS", 8m },
            { "REPROCESO FIRMAS", 10m },
            { "REPROCESO GENERAL", 3m },
            { "SOLICITUD DE PRESCRIPCION", 60m },
            { "COPIAS A BLANCO Y NEGRO", 0.25m },
            { "COPIAS A COLOR", 0.50m },
            { "IMPRESIONES", 0.50m }
        };

        private static readonly HashSet<string> ServiciosPorPorcentajeCotizacion = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "DEVOLUCION IVA DISCAPACITADOS",
            "DEVOLUCION IVA TERCERA EDAD",
            "DEVOLUCION DE RETENCION EN LA FUENTE DE IVA EMPRESAS",
            "DEVOLUCION DE RETENCION EN LA FUENTE DE IVA NATURALES",
            "RECLAMO DE IVA EMPRESAS",
            "RECLAMO DE IVA NATURALES",
            "RECLAMO DE RENTA EMPRESAS",
            "RECLAMO DE RENTA NATURALES"
        };


        private bool EsServicioConInstitucion(string servicio)
        {
            return ServiciosPorPorcentajeCotizacion.Contains(NormalizarTextoCotizacion(servicio));
        }

        private bool UsaInstitucionSri()
        {
            return !EsModoCotizacion() && (EsModoDevoluciones()
                || GestionTributaria.OrdenesDevolucionesService.EsServicioDevolucionId(v.validaNumInt(ddlServicios.SelectedValue)));
        }

        private bool RequiereSeleccionInstitucion()
        {
            if (UsaInstitucionSri()) return false;
            Datos.GTSERVICIOS servicio = ServicioSeleccionadoCotizacion();
            return servicio != null && EsServicioConInstitucion(servicio.descripcion);
        }

        private bool EsServicioRentaSeleccionado()
        {
            if (ddlServicios == null) return false;
            int idServicio = v.validaNumInt(ddlServicios.SelectedValue);
            if (GestionTributaria.OrdenesDevolucionesService.EsServicioRentaId(idServicio)) return true;
            if (ddlServicios.SelectedItem == null) return false;
            return GestionTributaria.OrdenesDevolucionesService.EsServicioRentaPorDescripcion(ddlServicios.SelectedItem.Text);
        }

        private bool EsServicioIvaEspecialSinPrecioVenta()
        {
            if (EsModoCotizacion() || ddlServicios == null) return false;
            int idServicio = v.validaNumInt(ddlServicios.SelectedValue);
            return GestionTributaria.OrdenesDevolucionesService.EsServicioIvaEspecialSinPrecioVenta(idServicio);
        }

        private bool EsTerceraEdadGrupo1Seleccionado()
        {
            if (EsModoCotizacion() || ddlServicios == null) return false;
            int idServicio = v.validaNumInt(ddlServicios.SelectedValue);
            if (idServicio != GestionTributaria.OrdenesDevolucionesService.ServicioIvaTerceraEdadId) return false;
            int idCli = ObtenerClienteIdSeleccionadoDevolucion();
            return idCli > 0 && GrupoTerceraEdadVenta(idCli) == 1;
        }

        private string ObtenerMensajeSinPrecioIvaEspecial()
        {
            return EsTerceraEdadGrupo1Seleccionado()
                ? "Cliente antiguo Tercera Edad (Grupo 1 \u2014 venta a cr\u00e9dito): el valor a recuperar y honorarios se determinan directamente en An\u00e1lisis (sin prean\u00e1lisis ni cobro previo)."
                : "Los valores recuperables y honorarios de este servicio se determinan en Prean\u00e1lisis / An\u00e1lisis.";
        }

        private int ObtenerClienteIdSeleccionadoDevolucion()
        {
            int idCli = txtNombreC != null && txtNombreC.Entries.Count > 0 ? v.validaNumInt(txtNombreC.Entries[0].Value) : 0;
            if (idCli <= 0 && lblIdCliente != null) idCli = v.validaNumInt(lblIdCliente.Text);
            return idCli;
        }

        private int VentaDefinitivaDevolucionId
        {
            get
            {
                if (ViewState["VentaDefinitivaDevolucionId"] is int)
                    return (int)ViewState["VentaDefinitivaDevolucionId"];
                int id = v.validaNumInt(Request.QueryString["ventaDefinitiva"]);
                return id > 0 ? id : 0;
            }
            set
            {
                ViewState["VentaDefinitivaDevolucionId"] = value > 0 ? (object)value : null;
            }
        }

        private bool EsModoVentaDefinitivaDevolucion()
        {
            return EsModoDevoluciones() && VentaDefinitivaDevolucionId > 0;
        }

        private bool EsContinuacionPreanalisisIvaFavorableValida()
        {
            if (EsModoCotizacion() || !EsModoDevoluciones() || EsSolicitudRenovacion || EsModoVentaDefinitivaDevolucion())
                return false;

            int preanalisisId = v.validaNumInt(Request.QueryString["preanalisisId"]);
            int usuarioId = v.validaNumInt(Convert.ToString(Session["userId"]));
            if (preanalisisId <= 0 || usuarioId <= 0)
                return false;

            int idServicio = ddlServicios == null ? 0 : v.validaNumInt(ddlServicios.SelectedValue);
            if (!GestionTributaria.OrdenesDevolucionesService.EsServicioReclamoId(idServicio))
                return false;

            string cacheKey = "PreanalisisContinuacionDto_" + preanalisisId;
            var datos = HttpContext.Current != null
                ? HttpContext.Current.Items[cacheKey] as GestionTributaria.PreanalisisIvaProspectoService.PreanalisisContinuacionDto
                : null;
            if (datos == null)
            {
                datos = new GestionTributaria.PreanalisisIvaProspectoService(usuarioId).ObtenerDatosContinuacion(preanalisisId);
                if (datos == null)
                    return false;
                if (HttpContext.Current != null)
                    HttpContext.Current.Items[cacheKey] = datos;
            }

            int oportunidadId = v.validaNumInt(Request.QueryString["oportunidadId"]);
            if (datos.EsClientePotencial && (oportunidadId <= 0 || datos.OportunidadId != oportunidadId))
                return false;

            int idCli = ObtenerClienteIdSeleccionadoDevolucion();
            if (idCli > 0 && datos.ClienteId > 0 && idCli != datos.ClienteId)
                return false;

            if (datos.ServicioPrincipalId > 0 && idServicio != datos.ServicioPrincipalId)
                return false;

            return true;
        }

        private bool EsFlujoVentaDefinitivaOContinuacionPreanalisis()
        {
            return EsModoVentaDefinitivaDevolucion() || EsContinuacionPreanalisisIvaFavorableValida();
        }

        private bool EsSolicitudPreanalisisReclamo()
        {
            if (EsModoCotizacion() || !EsModoDevoluciones() || EsSolicitudRenovacion || EsModoVentaDefinitivaDevolucion() || EsContinuacionPreanalisisIvaFavorableValida())
                return false;
            int idServicio = ddlServicios == null ? 0 : v.validaNumInt(ddlServicios.SelectedValue);
            return GestionTributaria.OrdenesDevolucionesService.EsServicioReclamoId(idServicio);
        }

        private bool EsSolicitudPreanalisisRenta()
        {
            return EsSolicitudPreanalisisReclamo() && EsServicioRentaSeleccionado();
        }

        private bool EsSolicitudPreanalisisRetencionIva()
        {
            if (!EsSolicitudPreanalisisReclamo()) return false;
            int idServicio = ddlServicios == null ? 0 : v.validaNumInt(ddlServicios.SelectedValue);
            return GestionTributaria.OrdenesDevolucionesService.EsServicioRetencionIvaId(idServicio);
        }

        private void ConfigurarBotonesYPreciosDevolucion()
        {
            int idServicio = ddlServicios == null ? 0 : v.validaNumInt(ddlServicios.SelectedValue);
            int idCli = ObtenerClienteIdSeleccionadoDevolucion();
            bool esPreanalisisReclamo = EsSolicitudPreanalisisReclamo();
            bool sinPrecioVenta = (!EsModoCotizacion() && GestionTributaria.OrdenesDevolucionesService.EsServicioIvaEspecialSinPrecioVenta(idServicio))
                || esPreanalisisReclamo;

            if (pnlResumenEconomicoServicio != null)
                pnlResumenEconomicoServicio.Visible = !sinPrecioVenta;
            if (pnlCondicionesPago != null)
                pnlCondicionesPago.Visible = !esPreanalisisReclamo;
            if (pnlValorAproximadoSolicitar != null)
                pnlValorAproximadoSolicitar.Visible = esPreanalisisReclamo;
            if (esPreanalisisReclamo)
            {
                if (pnlRequisitos != null) pnlRequisitos.Visible = false;
                if (pnlContratoRequerido != null) pnlContratoRequerido.Visible = false;
                if (pnlNegociacionConNumeros != null) pnlNegociacionConNumeros.Visible = false;
                if (EsSolicitudPreanalisisRetencionIva())
                {
                    if (pnlContabilidadVentasPanel != null) pnlContabilidadVentasPanel.Visible = false;
                    if (ddlPeriodicidad != null) ddlPeriodicidad.Visible = false;
                    if (pnlObligacionContableIva != null) pnlObligacionContableIva.Visible = false;
                    if (divEspecificaciones != null) divEspecificaciones.Visible = true;
                }
            }
            else if (UsarPeriodicidadComercial())
            {
                PrepararPeriodicidadComercial();
            }

            if (sinPrecioVenta)
            {
                if (pnlSolicitudTasaDevolucion != null) pnlSolicitudTasaDevolucion.Visible = false;
                if (pnlDatosComprobante != null) pnlDatosComprobante.Visible = false;
                if (pnlAnticipo != null) pnlAnticipo.Visible = false;
                SolicitudTasa9Preparada = false;
                if (txtValorReclamo != null) txtValorReclamo.Text = "0";
                if (txtTasa != null) txtTasa.Text = "0";
                if (txtValorSolicitar != null) txtValorSolicitar.Text = "0";
                if (txtDescuento != null) txtDescuento.Text = "0";
                if (txtExtra != null) txtExtra.Text = "0";
                if (lblValorIva != null) lblValorIva.Text = "0";
                if (lblTotal != null) lblTotal.Text = "0";
                if (txtAnticipo != null) txtAnticipo.Text = "0";
                if (lblSaldo != null) lblSaldo.Text = "0";
            }

            if (pnlCambioTarifaDefinitiva != null)
            {
                if (EsVentaDefinitivaConAutorizacionTarifa())
                    ActualizarPanelCambioTarifaVentaDefinitiva(idServicio, v.validaNum(txtValorReclamo != null ? txtValorReclamo.Text : "0"));
                else
                    pnlCambioTarifaDefinitiva.Visible = false;
            }
            if (pnlRecurrenciaGrupo1 != null)
            {
                pnlRecurrenciaGrupo1.Visible = false;
                if (litRecurrenciaGrupo1 != null) litRecurrenciaGrupo1.Text = string.Empty;
            }
            if (btnProcesarDevolucion != null)
            {
                btnProcesarDevolucion.Enabled = true;
                btnProcesarDevolucion.ToolTip = string.Empty;
                btnProcesarDevolucion.Text = EsFlujoVentaDefinitivaOContinuacionPreanalisis() ? "Continuar" : "PROCESAR";
            }
            if (btnPreanalisisDevolucion != null)
                btnPreanalisisDevolucion.Text = esPreanalisisReclamo ? "Solicitar preanálisis" : "PREANALISIS";

            if (EsModoDevoluciones() && !EsSolicitudRenovacion && btnPreanalisisDevolucion != null && btnProcesarDevolucion != null)
            {
                if (esPreanalisisReclamo)
                {
                    btnPreanalisisDevolucion.Visible = true;
                    btnProcesarDevolucion.Visible = false;
                    if (Button2 != null) Button2.Visible = false;
                    if (btnAgregarOtroServicio != null) btnAgregarOtroServicio.Visible = false;
                }
                else if (EsModoVentaDefinitivaDevolucion() || EsContinuacionPreanalisisIvaFavorableValida())
                {
                    btnPreanalisisDevolucion.Visible = false;
                    btnProcesarDevolucion.Visible = true;
                    if (Button2 != null) Button2.Visible = false;
                    if (btnAgregarOtroServicio != null) btnAgregarOtroServicio.Visible = false;
                }
                else if (idServicio == GestionTributaria.OrdenesDevolucionesService.ServicioIvaDiscapacitadosId)
                {
                    btnPreanalisisDevolucion.Visible = true;
                    btnProcesarDevolucion.Visible = false;
                }
                else if (idServicio == GestionTributaria.OrdenesDevolucionesService.ServicioIvaTerceraEdadId)
                {
                    if (idCli > 0)
                    {
                        bool esGrupo1 = GrupoTerceraEdadVenta(idCli) == 1;
                        btnPreanalisisDevolucion.Visible = !esGrupo1;
                        btnProcesarDevolucion.Visible = esGrupo1;
                        if (esGrupo1)
                        {
                            var infoRec = GestionTributaria.RenovacionesService.ConsultarRecurrenciaGrupo1(idCli, DateTime.Today);
                            if (pnlRecurrenciaGrupo1 != null && litRecurrenciaGrupo1 != null)
                            {
                                pnlRecurrenciaGrupo1.Visible = true;
                                litRecurrenciaGrupo1.Text = FormatearResumenRecurrenciaHtml(infoRec);
                            }
                            btnProcesarDevolucion.Enabled = infoRec.PermiteProcesar;
                            if (!infoRec.PermiteProcesar)
                            {
                                btnProcesarDevolucion.ToolTip = infoRec.MensajeBloqueo;
                                lblMensaje.Text = infoRec.MensajeBloqueo;
                            }
                        }
                    }
                    else
                    {
                        btnPreanalisisDevolucion.Visible = false;
                        btnProcesarDevolucion.Visible = false;
                    }
                }
                else
                {
                    btnPreanalisisDevolucion.Visible = true;
                    btnProcesarDevolucion.Visible = true;
                    if (Button2 != null) Button2.Visible = true;
                }
            }
            else if (EsSolicitudRenovacion && idServicio == GestionTributaria.OrdenesDevolucionesService.ServicioIvaTerceraEdadId
                && idCli > 0 && GrupoTerceraEdadVenta(idCli) == 1)
            {
                var infoRec = GestionTributaria.RenovacionesService.ConsultarRecurrenciaGrupo1(idCli, DateTime.Today);
                if (pnlRecurrenciaGrupo1 != null && litRecurrenciaGrupo1 != null)
                {
                    pnlRecurrenciaGrupo1.Visible = true;
                    litRecurrenciaGrupo1.Text = FormatearResumenRecurrenciaHtml(infoRec);
                }
            }
        }

        private string FormatearResumenRecurrenciaHtml(GestionTributaria.RenovacionesService.RecurrenciaGrupo1Resumen resumen)
        {
            var sb = new StringBuilder();
            sb.Append("<div style=\"font-weight:700;color:#075985;font-size:13px;margin-bottom:8px;\">Servicios recurrentes del cliente (Grupo 1)</div>");
            if (resumen == null || !resumen.TieneRecurrencias)
            {
                sb.Append("<div style=\"color:#334155;font-size:12.5px;\">Este cliente no tiene servicios recurrentes configurados. Puede continuar con el proceso de venta manual.</div>");
                return sb.ToString();
            }

            if (!resumen.PermiteProcesar && !string.IsNullOrWhiteSpace(resumen.MensajeBloqueo))
            {
                sb.Append("<div style=\"padding:8px 10px;margin-bottom:10px;border:1px solid #fca5a5;border-radius:6px;background:#fef2f2;color:#991b1b;font-weight:600;font-size:12.5px;\">");
                sb.Append(HttpUtility.HtmlEncode(resumen.MensajeBloqueo));
                sb.Append("</div>");
            }
            else if (resumen.RenovacionPendienteId.HasValue)
            {
                string urlRen = ResolveUrl("~/GestionTributaria/GTVENTAS.aspx?renovacion=" + resumen.RenovacionPendienteId.Value.ToString(CultureInfo.InvariantCulture) + "&modo=DEVOLUCIONES");
                sb.Append("<div style=\"padding:8px 10px;margin-bottom:10px;border:1px solid #93c5fd;border-radius:6px;background:#eff6ff;color:#1e3a8a;font-size:12.5px;display:flex;justify-content:space-between;align-items:center;gap:8px;flex-wrap:wrap;\">");
                sb.Append("<span>Existe una renovación pendiente para este servicio. Puede gestionarla directamente o continuar con PROCESAR.</span>");
                sb.Append("<a href=\"" + HttpUtility.HtmlAttributeEncode(urlRen) + "\" style=\"font-weight:700;color:#1d4ed8;text-decoration:underline;\">Gestionar renovación #" + resumen.RenovacionPendienteId.Value.ToString(CultureInfo.InvariantCulture) + "</a>");
                sb.Append("</div>");
            }

            sb.Append("<div style=\"overflow-x:auto;\"><table style=\"width:100%;border-collapse:collapse;font-size:12px;background:#fff;\">");
            sb.Append("<thead><tr style=\"background:#edf6fc;color:#075985;text-align:left;\">");
            sb.Append("<th style=\"padding:6px 8px;border:1px solid #dbeafe;\">Servicio recurrente</th>");
            sb.Append("<th style=\"padding:6px 8px;border:1px solid #dbeafe;\">Periodicidad</th>");
            sb.Append("<th style=\"padding:6px 8px;border:1px solid #dbeafe;\">Fecha de inicio</th>");
            sb.Append("<th style=\"padding:6px 8px;border:1px solid #dbeafe;\">Último período atendido</th>");
            sb.Append("<th style=\"padding:6px 8px;border:1px solid #dbeafe;\">Última venta generada</th>");
            sb.Append("<th style=\"padding:6px 8px;border:1px solid #dbeafe;\">Próximo período habilitado</th>");
            sb.Append("<th style=\"padding:6px 8px;border:1px solid #dbeafe;\">Renovaciones pendientes</th>");
            sb.Append("<th style=\"padding:6px 8px;border:1px solid #dbeafe;\">Estado</th>");
            sb.Append("</tr></thead><tbody>");

            foreach (var it in resumen.Items)
            {
                string ultVenta = it.UltimaVentaId.HasValue
                    ? ("#" + it.UltimaVentaId.Value.ToString(CultureInfo.InvariantCulture) + (string.IsNullOrWhiteSpace(it.UltimaVentaProceso) ? "" : " (" + it.UltimaVentaProceso + ")"))
                    : "No registrado";
                sb.Append("<tr>");
                sb.Append("<td style=\"padding:6px 8px;border:1px solid #e2e8f0;font-weight:600;\">" + HttpUtility.HtmlEncode(it.Servicio ?? "No registrado") + "</td>");
                sb.Append("<td style=\"padding:6px 8px;border:1px solid #e2e8f0;\">" + HttpUtility.HtmlEncode(string.IsNullOrWhiteSpace(it.Periodicidad) ? "No registrado" : it.Periodicidad) + "</td>");
                sb.Append("<td style=\"padding:6px 8px;border:1px solid #e2e8f0;\">" + HttpUtility.HtmlEncode(it.FechaInicio.HasValue ? it.FechaInicio.Value.ToString("dd/MM/yyyy") : "No registrado") + "</td>");
                sb.Append("<td style=\"padding:6px 8px;border:1px solid #e2e8f0;\">" + HttpUtility.HtmlEncode(it.UltimoPeriodoAtendido.HasValue ? it.UltimoPeriodoAtendido.Value.ToString("MM/yyyy") : "No registrado") + "</td>");
                sb.Append("<td style=\"padding:6px 8px;border:1px solid #e2e8f0;\">" + HttpUtility.HtmlEncode(ultVenta) + "</td>");
                sb.Append("<td style=\"padding:6px 8px;border:1px solid #e2e8f0;\">" + HttpUtility.HtmlEncode(it.ProximoPeriodoHabilitado.HasValue ? it.ProximoPeriodoHabilitado.Value.ToString("MM/yyyy") : "No registrado") + "</td>");
                sb.Append("<td style=\"padding:6px 8px;border:1px solid #e2e8f0;\">" + HttpUtility.HtmlEncode(string.IsNullOrWhiteSpace(it.RenovacionesPendientesTexto) ? "No registrado" : it.RenovacionesPendientesTexto) + "</td>");
                sb.Append("<td style=\"padding:6px 8px;border:1px solid #e2e8f0;font-weight:600;\">" + HttpUtility.HtmlEncode(it.EstadoTexto ?? "No registrado") + "</td>");
                sb.Append("</tr>");
            }
            sb.Append("</tbody></table></div>");
            return sb.ToString();
        }

        private bool EsServicioDevolucionSeleccionado()
        {
            if (ddlServicios == null || ddlServicios.SelectedItem == null) return false;
            int idServicio = v.validaNumInt(ddlServicios.SelectedValue);
            return GestionTributaria.OrdenesDevolucionesService.EsServicioDevolucionId(idServicio)
                || GestionTributaria.OrdenesDevolucionesService.EsServicioRentaPorDescripcion(ddlServicios.SelectedItem.Text);
        }

        internal void SincronizarAnioFiscalDesdeFormulario()
        {
            if ((!txtProyeccionAnioFiscal.SelectedDate.HasValue || txtProyeccionAnioFiscal.SelectedDate.Value.Year < 2000)
                && Request != null && Request.Form != null)
            {
                string raw = Request.Form["pgFiscalYearSelect"];
                if (string.IsNullOrWhiteSpace(raw))
                {
                    foreach (string key in Request.Form.AllKeys)
                    {
                        if (key != null && key.EndsWith("pgFiscalYearSelect", StringComparison.OrdinalIgnoreCase))
                        {
                            raw = Request.Form[key];
                            break;
                        }
                    }
                }
                int anio;
                if (!string.IsNullOrWhiteSpace(raw) && int.TryParse(raw.Trim(), out anio) && anio >= 2000 && anio <= 2100)
                {
                    txtProyeccionAnioFiscal.SelectedDate = new DateTime(anio, 1, 1);
                }
            }
            if (txtProyeccionAnioFiscal.SelectedDate.HasValue && txtProyeccionAnioFiscal.SelectedDate.Value.Year >= 2000)
            {
                txtAnioInicio.Text = txtProyeccionAnioFiscal.SelectedDate.Value.Year.ToString(CultureInfo.InvariantCulture);
            }
        }

        internal void SincronizarValoresRentaDesdeFormulario()
        {
            if (!EsServicioRentaSeleccionado() || EsSolicitudPreanalisisReclamo() || EsFlujoVentaDefinitivaOContinuacionPreanalisis())
                return;

            decimal estimado = v.validaNum(txtValorSaldoFavorEstimado.Text);
            if (estimado <= 0m)
            {
                estimado = v.validaNum(txtValorReclamo.Text);
                if (estimado > 0m)
                    txtValorSaldoFavorEstimado.Text = FormatoCotizacion(estimado);
            }
            if (estimado > 0m)
            {
                txtValorReclamo.Text = FormatoCotizacion(estimado);
                Datos.GTSERVICIOS srv = ServicioSeleccionadoCotizacion();
                if (srv != null)
                {
                    decimal tasa = TasaPorMontoCotizacion(srv, estimado);
                    if (tasa > 0m)
                        txtTasa.Text = FormatoCotizacion(tasa);
                    else if (v.validaNum(txtTasa.Text) <= 0m)
                        txtTasa.Text = "10.00";

                    decimal tasaAplicada = v.validaNum(txtTasa.Text);
                    txtValorSolicitar.Text = FormatoCotizacion(decimal.Round(estimado * tasaAplicada / 100m, 2));
                    calcularValorTarifa();
                }
            }
        }

        protected void txtValorSaldoFavorEstimado_TextChanged(object sender, EventArgs e)
        {
            SincronizarValoresRentaDesdeFormulario();
        }

        private static readonly Dictionary<string, decimal> TasasDirectasCotizacion = new Dictionary<string, decimal>(StringComparer.OrdinalIgnoreCase)
        {
            { "NEGOCIACION NOTAS DE CREDITO", 10m },
            { "NEGOCIACION DE NOTAS DE CREDITO", 10m }
        };

        private static readonly HashSet<string> ServiciosVariablesCotizacion = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "ANEXO GASTOS PERSONALES",
            "ANEXO PATRIMONIAL",
            "ANEXO RELACION DEPENDENCIA",
            "ASESORIA TRIBUTARIA",
            "ACTUALIZACION RUC",
            "DECLARACION DE HERENCIAS",
            "DECLARACION IVA",
            "DECLARACION RENTA",
            "OTRAS DECLARACIONES",
            "FACTURACION ELECTRONICA",
            "PAQUETE DE FACTURACION",
            "FACTURACION PREIMPRESA",
            "FIRMA ELECTRONICA",
            "ASESORIA MUNICIPAL",
            "ASESORIA LABORAL",
            "LEGALIZACION DECIMOS",
            "CONTABILIDAD",
            "IGUALACION CONTABLE",
            "CONTABILIDAD EXTERNA",
            "SERVICIOS RELACIONADOS CON LA CONTABILIDAD",
            "ASISTENCIA LEGAL",
            "SERVICIO A DOMICILIO",
            "CAPACITACION",
            "OTROS SERVICIOS",
            "REEMBOLSO DE GASTOS"
        };

        Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities();
        Clases.valida v = new Clases.valida();
        protected TextBox txtCantidad;
        protected Panel pnlResumenEconomicoServicio, pnlRecurrenciaGrupo1;
        protected Literal litRecurrenciaGrupo1;
        protected Button btnPreanalisisDevolucion, btnProcesarDevolucion;
        protected Panel pnlEstadoSinAnticipo;
        protected Label lblEstadoSinAnticipo;
        protected HiddenField hdnRequiereAuthSinAnticipo, hdnEstadoSinAnticipo, hdnMotivoSinAnticipo;
        protected Button btnSolicitarSinAnticipo, btnRefrescarEstadoSinAnticipo;
        protected System.Web.UI.HtmlControls.HtmlButton btnAbrirModalSinAnticipo;
        private static bool? _gtClientesServiciosTieneCantidad;
        int contProceso = 0;



        private static bool EsServicioRetiradoComercial(string descripcion)
        {
            string norm = NormalizarTextoCotizacion(descripcion);
            return norm == "PAQUETE DE FACTURACION" || norm == "FIRMA ELECTRONICA";
        }

        protected void Page_Load(object sender, EventArgs e)
        {
            if (Session["userName"] == null)
                Response.Redirect("~/PaginasUsuarios/IngresoSistema.aspx");
            if (Page.Form != null)
                Page.Form.Enctype = "multipart/form-data";
            if (Page.IsPostBack != true)
            {

                cargaPeriodicidad();
                cargaVendedor();
                cargaIva();
                cargaCondiciones();
                cargaTipoServicio();
                cargaTipoPeriodo();
                txtFechaVenta.SelectedDate = DateTime.Today;
                txtAnioInicio.Text = "";
                ddlMesInicio.SelectedIndex = 0;
                cargaEjecutivo();
                AplicarModoVenta();
                if (!CargarCotizacionAprobadaDesdeQuery() && !CargarVentaDefinitivaDevolucionDesdeQuery())
                {
                    SeleccionarClienteDesdeQuery();
                    CargarOportunidadDesdeQuery();
            CargarReferenciaPreanalisisIva();
                    CargarOrigenDeclaracionRentaDesdeQuery();
                    VincularVentaDefinitivaBorradorExistenteSiExiste();
                }

            }
            else
            {
                CargarExpedienteDevolucionSiAplica();
            }
            InicializarRenovacion();
        }

        private int AutorizacionFirmadaAtencionId
        {
            get { return ViewState["AutorizacionFirmadaAtencionId"] != null ? (int)ViewState["AutorizacionFirmadaAtencionId"] : 0; }
            set { ViewState["AutorizacionFirmadaAtencionId"] = value; }
        }

        private int AutorizacionFirmadaClienteId
        {
            get { return ViewState["AutorizacionFirmadaClienteId"] != null ? (int)ViewState["AutorizacionFirmadaClienteId"] : 0; }
            set { ViewState["AutorizacionFirmadaClienteId"] = value; }
        }

        private int ObtenerClienteIdActualFormulario()
        {
            int idCli = v.validaNumInt(lblIdCliente.Text);
            if (idCli <= 0 && txtNombreC != null && txtNombreC.Entries.Count > 0)
                idCli = v.validaNumInt(txtNombreC.Entries[0].Value);
            return idCli;
        }

        private void LimpiarEstadoAutorizacionFirmada()
        {
            AutorizacionFirmadaAtencionId = 0;
            AutorizacionFirmadaClienteId = 0;
            if (pnlAutorizacionFirmada != null) pnlAutorizacionFirmada.Visible = false;
            if (pnlCargaAutorizacionFirmada != null) pnlCargaAutorizacionFirmada.Visible = true;
            if (pnlAutorizacionFirmadaExistente != null) pnlAutorizacionFirmadaExistente.Visible = false;
            if (lblNombreAutorizacionFirmada != null) lblNombreAutorizacionFirmada.Text = string.Empty;
            if (lnkDescargarAutorizacionFirmada != null) lnkDescargarAutorizacionFirmada.NavigateUrl = string.Empty;
            if (lblMensajeAutorizacionFirmada != null) lblMensajeAutorizacionFirmada.Text = string.Empty;
        }

        private void ActualizarEstadoAutorizacionFirmada(int idVenta)
        {
            if (pnlAutorizacionFirmada == null)
                return;

            bool mostrar = pnlNegociacionConNumeros != null
                && pnlNegociacionConNumeros.Visible
                && chkNegociacionConNumeros != null
                && chkNegociacionConNumeros.Checked;

            pnlAutorizacionFirmada.Visible = mostrar;
            if (!mostrar)
            {
                LimpiarEstadoAutorizacionFirmada();
                return;
            }

            int idCliActual = ObtenerClienteIdActualFormulario();
            if (AutorizacionFirmadaClienteId > 0 && idCliActual > 0 && AutorizacionFirmadaClienteId != idCliActual)
            {
                AutorizacionFirmadaAtencionId = 0;
                AutorizacionFirmadaClienteId = 0;
            }

            GestionTributaria.AutorizacionFirmadaInfoDto respaldo = null;
            try
            {
                respaldo = GestionTributaria.AutorizacionNegociacionFirmadaService.ObtenerRespaldoParaClienteVenta(
                    idCliActual, idVenta, AutorizacionFirmadaAtencionId);
            }
            catch { }

            if (respaldo != null)
            {
                AutorizacionFirmadaAtencionId = respaldo.AtencionId;
                AutorizacionFirmadaClienteId = respaldo.ClienteId;
                if (pnlCargaAutorizacionFirmada != null) pnlCargaAutorizacionFirmada.Visible = false;
                if (pnlAutorizacionFirmadaExistente != null) pnlAutorizacionFirmadaExistente.Visible = true;
                if (lblNombreAutorizacionFirmada != null) lblNombreAutorizacionFirmada.Text = Server.HtmlEncode(respaldo.ArchivoNombre);
                if (lnkDescargarAutorizacionFirmada != null) lnkDescargarAutorizacionFirmada.NavigateUrl = ResolveUrl(respaldo.ArchivoRuta);
                if (lblMensajeAutorizacionFirmada != null && string.IsNullOrEmpty(lblMensajeAutorizacionFirmada.Text))
                    lblMensajeAutorizacionFirmada.Text = "<span style=\"color:#15803d; font-weight:600;\"><i class=\"fa fa-check-circle\"></i> Autorización firmada respaldada en Cliente 360. Ya puede guardar la venta.</span>";
            }
            else
            {
                AutorizacionFirmadaAtencionId = 0;
                AutorizacionFirmadaClienteId = 0;
                if (pnlCargaAutorizacionFirmada != null) pnlCargaAutorizacionFirmada.Visible = true;
                if (pnlAutorizacionFirmadaExistente != null) pnlAutorizacionFirmadaExistente.Visible = false;
                if (lblNombreAutorizacionFirmada != null) lblNombreAutorizacionFirmada.Text = string.Empty;
                if (lnkDescargarAutorizacionFirmada != null) lnkDescargarAutorizacionFirmada.NavigateUrl = string.Empty;
                if (lblMensajeAutorizacionFirmada != null && string.IsNullOrEmpty(lblMensajeAutorizacionFirmada.Text))
                    lblMensajeAutorizacionFirmada.Text = "<span style=\"color:#b45309; font-weight:600;\"><i class=\"fa fa-clock-o\"></i> Pendiente: descargue la autorización, obtenga la firma del cliente y suba el PDF firmado antes de guardar la venta.</span>";
            }
        }

        private void SincronizarCartaAutorizacionNegociacionConExpediente(
            int ventaId,
            int clienteId,
            int usuarioId,
            string nombreArchivo = null,
            byte[] contenido = null)
        {
            if (ventaId <= 0)
                return;

            try
            {
                int ordenId = GestionTributaria.DevolucionDocumentalService.ObtenerOrdenIdPorVenta(ventaId);
                if (ordenId <= 0)
                    return;

                if (contenido == null || contenido.Length == 0)
                {
                    var respaldo = GestionTributaria.AutorizacionNegociacionFirmadaService.ObtenerRespaldoParaClienteVenta(
                        clienteId, ventaId, AutorizacionFirmadaAtencionId);
                    if (respaldo == null || string.IsNullOrWhiteSpace(respaldo.ArchivoRuta))
                        return;

                    string rutaFisica = HttpContext.Current != null
                        ? Server.MapPath(respaldo.ArchivoRuta)
                        : Path.Combine(AppDomain.CurrentDomain.BaseDirectory,
                            respaldo.ArchivoRuta.TrimStart('~', '/', '\\').Replace('/', Path.DirectorySeparatorChar));
                    if (!File.Exists(rutaFisica))
                        return;

                    contenido = File.ReadAllBytes(rutaFisica);
                    nombreArchivo = string.IsNullOrWhiteSpace(respaldo.ArchivoNombre)
                        ? Path.GetFileName(rutaFisica)
                        : respaldo.ArchivoNombre;
                }

                if (contenido == null || contenido.Length == 0)
                    return;

                string hashNuevo = GestionTributaria.DevolucionDocumentalService.CalcularHashSha256(contenido);
                DataTable docsActuales = GestionTributaria.DevolucionDocumentalService.ObtenerDocumentosPorVenta(ventaId);
                if (docsActuales != null)
                {
                    foreach (DataRow row in docsActuales.Rows)
                    {
                        string tipoRow = Convert.ToString(row["TipoDocumento"]);
                        string hashRow = docsActuales.Columns.Contains("HashSha256") ? Convert.ToString(row["HashSha256"]) : string.Empty;
                        if (string.Equals(tipoRow, "CARTA_AUTORIZACION", StringComparison.OrdinalIgnoreCase)
                            && !string.IsNullOrWhiteSpace(hashRow)
                            && string.Equals(hashRow, hashNuevo, StringComparison.OrdinalIgnoreCase))
                        {
                            return;
                        }
                    }
                }

                GestionTributaria.DevolucionDocumentalService.SubirDocumento(
                    ordenId,
                    "CARTA_AUTORIZACION",
                    string.IsNullOrWhiteSpace(nombreArchivo) ? "Autorizacion_Firmada.pdf" : nombreArchivo,
                    contenido,
                    usuarioId);
            }
            catch
            {
            }
        }

        protected void btnSubirAutorizacionFirmada_Click(object sender, EventArgs e)
        {
            int idVenta = ObtenerVentaIdActivaContrato();
            int idCli = ObtenerClienteIdActualFormulario();
            int idServicio = v.validaNumInt(ddlServicios.SelectedValue);
            try
            {
                if (idCli <= 0)
                    throw new InvalidOperationException("Seleccione un cliente antes de subir la autorización firmada.");

                if (fuAutorizacionFirmada == null || !fuAutorizacionFirmada.HasFile)
                    throw new InvalidOperationException("Seleccione un archivo PDF antes de subir la autorización firmada.");

                int idUsuario = Session["userId"] != null ? v.validaNumInt(Session["userId"].ToString()) : 0;
                byte[] bytesSubidos = fuAutorizacionFirmada.FileBytes;
                string nombreOriginal = fuAutorizacionFirmada.FileName;
                var resultado = GestionTributaria.AutorizacionNegociacionFirmadaService.GuardarAutorizacionFirmada(
                    idCli,
                    idVenta,
                    idServicio,
                    idUsuario,
                    nombreOriginal,
                    bytesSubidos,
                    AutorizacionFirmadaAtencionId);

                AutorizacionFirmadaAtencionId = resultado.AtencionId;
                AutorizacionFirmadaClienteId = resultado.ClienteId;

                if (idVenta > 0)
                {
                    SincronizarCartaAutorizacionNegociacionConExpediente(idVenta, idCli, idUsuario, nombreOriginal, bytesSubidos);
                    CargarExpedienteDevolucion(idVenta);
                }

                string detalleOpt = string.Empty;
                if (resultado.ContieneFirmaDigital)
                    detalleOpt = " (firma digital preservada intacta)";
                else if (resultado.FueOptimizado && resultado.TamanoOriginalBytes > 0)
                    detalleOpt = string.Format(CultureInfo.InvariantCulture, " (optimizado de {0:0.0} KB a {1:0.0} KB)",
                        resultado.TamanoOriginalBytes / 1024.0, resultado.TamanoBytes / 1024.0);

                if (lblMensajeAutorizacionFirmada != null)
                    lblMensajeAutorizacionFirmada.Text = "<span style=\"color:#15803d; font-weight:600;\"><i class=\"fa fa-check-circle\"></i> Autorización firmada cargada y respaldada en Cliente 360" + Server.HtmlEncode(detalleOpt) + ". Ya puede guardar la venta.</span>";

                ActualizarEstadoAutorizacionFirmada(idVenta);
            }
            catch (Exception ex)
            {
                if (lblMensajeAutorizacionFirmada != null)
                    lblMensajeAutorizacionFirmada.Text = "<span style=\"color:#b91c1c; font-weight:600;\"><i class=\"fa fa-exclamation-triangle\"></i> " + Server.HtmlEncode(ex.Message) + "</span>";
                ActualizarEstadoAutorizacionFirmada(idVenta);
            }
        }

        private void ConfigurarNegociacionConNumeros()
        {
            pnlNegociacionConNumeros.Visible = !EsModoCotizacion()
                && !EsSolicitudPreanalisisReclamo()
                && GestionTributaria.OrdenesDevolucionesService.EsServicioReclamoId(v.validaNumInt(ddlServicios.SelectedValue));
            if (!pnlNegociacionConNumeros.Visible)
            {
                chkNegociacionConNumeros.Checked = false;
                if (lnkDescargarAutorizacionNegociacion != null) lnkDescargarAutorizacionNegociacion.Visible = false;
                if (lblMensajeAutorizacionNegociacion != null) lblMensajeAutorizacionNegociacion.Text = string.Empty;
                LimpiarEstadoAutorizacionFirmada();
            }
            else
            {
                ActualizarEstadoAutorizacionFirmada(ObtenerVentaIdActivaContrato());
            }
            ActualizarVisibilidadContenedorDocumentalUnificado();
        }

        protected void chkNegociacionConNumeros_ServerChange(object sender, EventArgs e)
        {
            if (chkNegociacionConNumeros == null)
                return;

            if (!chkNegociacionConNumeros.Checked)
            {
                if (lnkDescargarAutorizacionNegociacion != null)
                    lnkDescargarAutorizacionNegociacion.Visible = false;
                if (lblMensajeAutorizacionNegociacion != null)
                    lblMensajeAutorizacionNegociacion.Text = string.Empty;
                LimpiarEstadoAutorizacionFirmada();

                int ventaActualId = v.validaNumInt(lblIdVenta.Text);
                if (ventaActualId > 0)
                {
                    try
                    {
                        using (var db = new Datos.DB_9AE444_facturacionAvEntities())
                        {
                            db.Database.ExecuteSqlCommand(
                                "UPDATE dbo.GTCLIENTESSERVICIOS SET NegociacionConNumeros=0 WHERE sec=@venta",
                                new System.Data.SqlClient.SqlParameter("@venta", ventaActualId));
                        }
                    }
                    catch { }
                }
                return;
            }

            int idCli = v.validaNumInt(lblIdCliente.Text);
            if (idCli <= 0 && txtNombreC.Entries.Count > 0)
                idCli = v.validaNumInt(txtNombreC.Entries[0].Value);

            int idVenta = v.validaNumInt(lblIdVenta.Text);

            if (idCli <= 0 && idVenta <= 0)
            {
                chkNegociacionConNumeros.Checked = false;
            if (lnkDescargarAutorizacionNegociacion != null) lnkDescargarAutorizacionNegociacion.Visible = false;
            if (lblMensajeAutorizacionNegociacion != null) lblMensajeAutorizacionNegociacion.Text = string.Empty;
            LimpiarEstadoAutorizacionFirmada();
                if (lblMensajeAutorizacionNegociacion != null)
                    lblMensajeAutorizacionNegociacion.Text = "<span style=\"color:#b91c1c;\"><i class=\"fa fa-exclamation-triangle\"></i> Seleccione un cliente antes de activar la negociación.</span>";
                mostrarMensaje("Seleccione un cliente antes de activar la opción Negociación con Números.");
                return;
            }

            try
            {
                var datos = GestionTributaria.AutorizacionNegociacionPdfService.ObtenerDatosCliente(idCli, idVenta);
                byte[] pdfBytes = GestionTributaria.AutorizacionNegociacionPdfService.GenerarPdf(datos);
                string nombreArchivo = GestionTributaria.AutorizacionNegociacionPdfService.GenerarNombreArchivo(datos.Ruc ?? datos.Cedula);

                string sessionKey = "AutorizacionPdf_" + datos.ClienteId + "_" + idVenta;
                string sessionNameKey = "AutorizacionPdfNombre_" + datos.ClienteId + "_" + idVenta;
                Session[sessionKey] = pdfBytes;
                Session[sessionNameKey] = nombreArchivo;

                if (idVenta > 0)
                {
                    using (var db = new Datos.DB_9AE444_facturacionAvEntities())
                    {
                        db.Database.ExecuteSqlCommand(
                            "UPDATE dbo.GTCLIENTESSERVICIOS SET NegociacionConNumeros=1 WHERE sec=@venta",
                            new System.Data.SqlClient.SqlParameter("@venta", idVenta));
                    }
                    int idUsuario = Session["userId"] != null ? v.validaNumInt(Session["userId"].ToString()) : 0;
                    SincronizarCartaAutorizacionNegociacionConExpediente(idVenta, datos.ClienteId, idUsuario);
                    CargarExpedienteDevolucion(idVenta);
                }

                string urlDescarga = ResolveUrl(string.Format("~/GestionTributaria/AutorizacionNegociacionPdf.ashx?cliente={0}&venta={1}", datos.ClienteId, idVenta));
                if (lnkDescargarAutorizacionNegociacion != null)
                {
                    lnkDescargarAutorizacionNegociacion.Visible = true;
                    lnkDescargarAutorizacionNegociacion.NavigateUrl = urlDescarga;
                }

                if (lblMensajeAutorizacionNegociacion != null)
                {
                    lblMensajeAutorizacionNegociacion.Text = "<span style=\"color:#15803d; font-weight:600;\"><i class=\"fa fa-check-circle\"></i> Autorización generada exitosamente.</span>";
                }
                ActualizarEstadoAutorizacionFirmada(idVenta);

                string script = "window.open('" + urlDescarga + "', '_blank');";
                ScriptManager.RegisterStartupScript(this, GetType(), "descargarPdfNegociacion", script, true);
            }
            catch (Exception ex)
            {
                chkNegociacionConNumeros.Checked = false;
                if (lnkDescargarAutorizacionNegociacion != null) lnkDescargarAutorizacionNegociacion.Visible = false;
                if (lblMensajeAutorizacionNegociacion != null)
                    lblMensajeAutorizacionNegociacion.Text = "<span style=\"color:#b91c1c; font-weight:600;\"><i class=\"fa fa-exclamation-triangle\"></i> " + Server.HtmlEncode(ex.Message) + "</span>";
                LimpiarEstadoAutorizacionFirmada();
                mostrarMensaje(ex.Message);
            }
        }

        private bool EsVentaIvaNaturalesSeleccionada()
        {
            return !EsModoCotizacion() && GestionTributaria.ArrastreIvaRepository.EsServicioIvaNaturales(
                v.validaNumInt(ddlServicios.SelectedValue), ddlServicios.SelectedItem?.Text);
        }

        private void ConfigurarObligacionContableIva()
        {
            if (pnlObligacionContableIva == null || chkObligadoContabilidadIva == null)
                return;

            int clienteId = txtNombreC.Entries.Count > 0 ? v.validaNumInt(txtNombreC.Entries[0].Value) : 0;
            bool estabaVisible = pnlObligacionContableIva.Visible;
            int ventaId = v.validaNumInt(lblIdVenta.Text);
            bool esBorrador = ventaId > 0 && Convert.ToInt32(ViewState["VentaIncompletaEditada"] ?? 0) == ventaId;
            pnlObligacionContableIva.Visible = clienteId > 0 && (ventaId <= 0 || esBorrador)
                && EsVentaIvaNaturalesSeleccionada();
            if (pnlObligacionContableIva.Visible && !estabaVisible)
            {
                using (var db = new Datos.DB_9AE444_facturacionAvEntities())
                {
                    var cliente = db.CLIENTES.FirstOrDefault(c => c.codCliente == clienteId);
                    chkObligadoContabilidadIva.Checked = (esBorrador
                        ? GestionTributaria.ArrastreIvaRepository.ObtenerObligacionContable(db, ventaId) : null)
                        ?? GestionTributaria.ArrastreIvaRepository.ClienteObligadoContabilidad(cliente);
                }
            }
        }

        private void OcultarObligacionContableIva()
        {
            if (pnlObligacionContableIva != null)
                pnlObligacionContableIva.Visible = false;
        }

        protected bool EsModoCotizacion()
        {
            string modo = (Request.QueryString["modo"] ?? "VENTA").ToUpperInvariant();
            return modo.Contains("COT");
        }

        public bool EsModoDevoluciones()
        {
            if (modoDevolucionRenovacion.HasValue) return modoDevolucionRenovacion.Value;
            if (ViewState["DevolucionIncompletaEditada"] is bool)
                return (bool)ViewState["DevolucionIncompletaEditada"];
            string modo = (Request.QueryString["modo"] ?? string.Empty).ToUpperInvariant();
            return modo.Contains("DEVOLUCION");
        }

        void AplicarModoVenta()
        {
            bool esCotizacion = EsModoCotizacion();
            bool esDevoluciones = EsModoDevoluciones();
            txtCotizacion.Attributes["aria-required"] = esCotizacion ? "true" : "false";
            ddlServiciosPeriodicos.Enabled = !esDevoluciones;

            if (esDevoluciones)
            {
                lblModoVenta.Text = "Modo devoluciones";
                if (pnlDocumentosDevolucion != null) pnlDocumentosDevolucion.Visible = EsServicioRentaSeleccionado();
                if (EsSolicitudPreanalisisRenta() && pnlDocumentosDevolucion != null) pnlDocumentosDevolucion.Visible = false;
                ActualizarVisibilidadContenedorDocumentalUnificado();
                lblTituloVenta.Text = "Venta Devoluciones";
                Button2.Text = "Guardar incompleta";
                Button4.Text = "Generar venta";
                Button2.Visible = true;
                Button4.Visible = false;
                if (ddlServicioLinea.Items.FindByValue("TRIBUTARIA") != null)
                {
                    ddlServicioLinea.ClearSelection();
                    ddlServicioLinea.SelectedValue = "TRIBUTARIA";
                }
                ddlServicioLinea.Enabled = false;
                cargaServicios();
                ConfigurarBotonesYPreciosDevolucion();
                if (divValorSaldoFavorEstimado != null) divValorSaldoFavorEstimado.Visible = false;
            }
            else if (esCotizacion)
            {
                lblModoVenta.Text = "Modo cotizaci\u00f3n";
                lblTituloVenta.Text = "Registro de Cotizaciones";
                Button2.Text = "Guardar cotización";
                Button4.Text = "Guardar cotización";
                Button2.Visible = false;
                ddlServicioLinea.Enabled = true;
            }
            else
            {
                lblModoVenta.Text = "Modo venta";
                lblTituloVenta.Text = "Registro de Ventas";
                Button2.Text = "Guardar incompleta";
                Button4.Text = "Generar venta";
                Button2.Visible = true;
                ddlServicioLinea.Enabled = true;
            }
        }

        void SeleccionarClienteDesdeQuery()
        {
            int idCli = v.validaNumInt(Request.QueryString["idCli"]);
            if (idCli <= 0)
                return;

            try
            {
                Datos.CLIENTES cliente = db.CLIENTES.Single(a => a.codCliente == idCli);
                txtNombreC.Entries.Clear();
                txtNombreC.Entries.Insert(0, new AutoCompleteBoxEntry(cliente.nombreRazonSocial, cliente.codCliente.ToString()));
                lblIdCliente.Text = cliente.codCliente.ToString();
                CargaGrid();
                cagarParametrosCliente(idCli);
                cargaFechaDeclaracionSRI();
                cargarPeriodicidadServ();
                ActualizarResumenCliente();
                ConfigurarBotonesYPreciosDevolucion();
            }
            catch
            {
            }
        }

        void CargarOportunidadDesdeQuery()
        {
            int oportunidadId = v.validaNumInt(Request.QueryString["oportunidadId"]);
            int idCliente = v.validaNumInt(lblIdCliente.Text);
            if (oportunidadId <= 0 || idCliente <= 0)
                return;

            DataTable tabla = new Clases.sqlMetodos().EjecutarConsulta(@"
                SELECT TOP 1 o.ServicioPrincipalId,o.ServiciosAdicionales,o.ValorEstimado,
                    o.DescripcionNecesidad,o.Prioridad,o.ResponsableUsuarioId
                FROM ComercialOportunidad o
                WHERE o.Id=@oportunidadId AND o.ClienteId=@clienteId
                    AND ((@esCotizacion=1 AND o.Etapa='COTIZACION') OR (@esCotizacion=0 AND o.Etapa='GANADA'))
                    AND o.Estado='ACTIVA'",
                new[]
                {
                    new SqlParameter("@oportunidadId", oportunidadId),
                    new SqlParameter("@clienteId", idCliente),
                    new SqlParameter("@esCotizacion", EsModoCotizacion() ? 1 : 0)
                }).Tables[0];
            if (tabla.Rows.Count == 0)
                return;

            DataRow oportunidad = tabla.Rows[0];
            int servicioPrincipalId = v.validaNumInt(Convert.ToString(oportunidad["ServicioPrincipalId"]));

            ViewState["OportunidadDescripcion"] = Convert.ToString(oportunidad["DescripcionNecesidad"]);
            ViewState["OportunidadPrioridad"] = Convert.ToString(oportunidad["Prioridad"]);

            List<int> serviciosAdicionales = ParsearServiciosOportunidad(
                Convert.ToString(oportunidad["ServiciosAdicionales"]));
            serviciosAdicionales.RemoveAll(id => id == servicioPrincipalId);
            GuardarServiciosOportunidadPendientes(serviciosAdicionales);

            int responsableId = v.validaNumInt(Convert.ToString(oportunidad["ResponsableUsuarioId"]));
            if (responsableId > 0)
            {
                Datos.Usuario responsable = db.Usuario.FirstOrDefault(a => a.usu_secuencial == responsableId);
                if (responsable != null)
                {
                    lblIdVendedor.Text = responsable.usu_secuencial.ToString();
                    lblVendedor.Text = responsable.usu_nombre;
                }
            }

            SeleccionarServicioOportunidad(servicioPrincipalId);
            ActualizarBotonServiciosOportunidad();
        }

        void CargarReferenciaPreanalisisIva()
        {
            int preanalisisId = v.validaNumInt(Request.QueryString["preanalisisId"]);
            int usuarioId = v.validaNumInt(Convert.ToString(Session["userId"]));
            if (preanalisisId <= 0 || usuarioId <= 0)
                return;

            var datos = new GestionTributaria.PreanalisisIvaProspectoService(usuarioId).ObtenerDatosContinuacion(preanalisisId);
            if (datos == null)
                return;

            bool servicioSeleccionado = v.validaNumInt(ddlServicios.SelectedValue) > 0;
            if (!servicioSeleccionado && datos.ServicioPrincipalId > 0)
                servicioSeleccionado = SeleccionarServicioOportunidad(datos.ServicioPrincipalId);

            if (datos.PeriodoInicial.HasValue)
            {
                string anioIniStr = datos.PeriodoInicial.Value.Year.ToString(CultureInfo.InvariantCulture);
                string mesIniStr = datos.PeriodoInicial.Value.Month.ToString(CultureInfo.InvariantCulture);
                if (txtAnioInicio != null && txtAnioInicio.Items.FindByValue(anioIniStr) != null && string.IsNullOrWhiteSpace(txtAnioInicio.SelectedValue))
                    txtAnioInicio.SelectedValue = anioIniStr;
                if (ddlMesInicio != null && ddlMesInicio.Items.FindByValue(mesIniStr) != null && (ddlMesInicio.SelectedIndex <= 0 || string.IsNullOrWhiteSpace(ddlMesInicio.SelectedValue)))
                    ddlMesInicio.SelectedValue = mesIniStr;
            }

            if (datos.PeriodoFinal.HasValue)
            {
                string anioStr = datos.PeriodoFinal.Value.Year.ToString(CultureInfo.InvariantCulture);
                string mesFinStr = datos.PeriodoFinal.Value.Month.ToString(CultureInfo.InvariantCulture);
                if (txtAnioInicio != null && txtAnioInicio.Items.FindByValue(anioStr) != null && string.IsNullOrWhiteSpace(txtAnioInicio.SelectedValue))
                    txtAnioInicio.SelectedValue = anioStr;
                if (txtAnioFinal != null && txtAnioFinal.Items.FindByValue(anioStr) != null && string.IsNullOrWhiteSpace(txtAnioFinal.SelectedValue))
                    txtAnioFinal.SelectedValue = anioStr;
                if (ddlMesFinal != null && ddlMesFinal.Items.FindByValue(mesFinStr) != null && (ddlMesFinal.SelectedIndex <= 0 || string.IsNullOrWhiteSpace(ddlMesFinal.SelectedValue)))
                    ddlMesFinal.SelectedValue = mesFinStr;
                if (txtProyeccionAnioFiscal != null && !txtProyeccionAnioFiscal.SelectedDate.HasValue)
                    txtProyeccionAnioFiscal.SelectedDate = new DateTime(datos.PeriodoFinal.Value.Year, 1, 1);
            }
            if (EsServicioRentaSeleccionado() && hfRentaPeriodos != null && string.IsNullOrWhiteSpace(hfRentaPeriodos.Value))
            {
                var periodosPre = GestionTributaria.ReclamoRentaPeriodosService.ObtenerPeriodosPreanalisis(preanalisisId);
                if (periodosPre.Count > 0)
                {
                    hfRentaPeriodos.Value = string.Join(",", periodosPre);
                    if (txtProyeccionAnioFiscal != null)
                        txtProyeccionAnioFiscal.SelectedDate = new DateTime(periodosPre[0], 1, 1);
                }
            }

            string descOportunidad = Convert.ToString(ViewState["OportunidadDescripcion"]).Trim();
            if (txtDetalle != null && string.IsNullOrWhiteSpace(txtDetalle.Text) && !string.IsNullOrWhiteSpace(descOportunidad))
                txtDetalle.Text = descOportunidad;

            if (datos.Valor.HasValue && datos.Valor.Value > 0m && txtValorReclamo != null && string.IsNullOrWhiteSpace(txtValorReclamo.Text))
            {
                txtValorReclamo.Text = datos.Valor.Value.ToString("0.00", CultureInfo.InvariantCulture);
                calculaTasa(true);
            }

            ConfigurarBotonesYPreciosDevolucion();

            string refValor = datos.Valor.HasValue ? "USD " + datos.Valor.Value.ToString("N2") : "-";
            string refPeriodo = (datos.PeriodoInicial.HasValue && datos.PeriodoFinal.HasValue)
                ? datos.PeriodoInicial.Value.ToString("MM/yyyy") + " a " + datos.PeriodoFinal.Value.ToString("MM/yyyy")
                : "-";
            string notaServicio = servicioSeleccionado
                ? string.Empty
                : " Advertencia: no fue posible precargar automáticamente el servicio de la oportunidad; seleccione manualmente el servicio en «Servicio a realizar».";
            lblMensaje.Text = "Referencia de Preanálisis IVA #" + preanalisisId
                + ": Valor tentativo " + refValor + " | Período: " + refPeriodo
                + " (valor referencial; configure tarifa y condiciones según las reglas de venta)." + notaServicio;
        }

        private int ObtenerOrigenDeclaracionRenta()
        {
            int origenId = v.validaNumInt(Request.QueryString["origenDeclaracionId"]);
            if (origenId <= 0)
                origenId = v.validaNumInt(Request.QueryString["origenRentaId"]);

            return origenId;
        }

        private void CargarOrigenDeclaracionRentaDesdeQuery()
        {
            int origenId = ObtenerOrigenDeclaracionRenta();
            if (origenId <= 0)
                return;

            try
            {
                using (var dbContext = new Datos.DB_9AE444_facturacionAvEntities())
                {
                    var ventaOrigen = dbContext.GTCLIENTESSERVICIOS.FirstOrDefault(a => a.sec == origenId);
                    if (ventaOrigen == null) return;

                    int idCliente = ventaOrigen.idCliente ?? 0;
                    if (idCliente <= 0) return;

                    string anioSolicitado = (Request.QueryString["anio"] ?? ventaOrigen.anio ?? string.Empty).Trim();
                    var movimientos = dbContext.GTINICIAL.Where(a => a.idServicio == origenId && a.idCli == idCliente);
                    int ejercicio;
                    if (int.TryParse(anioSolicitado, NumberStyles.None, CultureInfo.InvariantCulture, out ejercicio))
                        movimientos = movimientos.Where(a => a.anio == ejercicio);

                    var movimiento = movimientos.OrderByDescending(a => a.sec).FirstOrDefault();
                    if (movimiento == null || !movimiento.anio.HasValue)
                    {
                        mostrarMensaje("NO SE ENCONTRO LA DECLARACION DE RENTA DEL EJERCICIO INDICADO");
                        return;
                    }

                    var calculo = new GestionTributaria.CalculoDeclaracionRenta(movimiento);
                    if (!calculo.TieneSaldoReclamable)
                    {
                        mostrarMensaje("LA DECLARACION DE ORIGEN NO TIENE SALDO A FAVOR RECLAMABLE");
                        return;
                    }
                    decimal saldoFavor = calculo.SaldoFavor;

                    // 1. Asegurar seleccion del cliente
                    if (v.validaNumInt(lblIdCliente.Text) != idCliente)
                    {
                        var cli = dbContext.CLIENTES.FirstOrDefault(a => a.codCliente == idCliente);
                        if (cli != null)
                        {
                            txtNombreC.Entries.Clear();
                            txtNombreC.Entries.Insert(0, new AutoCompleteBoxEntry(cli.nombreRazonSocial, cli.codCliente.ToString()));
                            lblIdCliente.Text = cli.codCliente.ToString();
                            CargaGrid();
                            cagarParametrosCliente(idCliente);
                            cargaFechaDeclaracionSRI();
                            cargarPeriodicidadServ();
                            ActualizarResumenCliente();
                        }
                    }

                    // 2. Determinar tipo de servicio automatico:
                    // Persona natural -> 69 (Reclamo de Renta Naturales)
                    // Sociedad -> 68 (Reclamo de Renta Empresas)
                    int servicioIdReclamo = GestionTributaria.SaldoFavorRentaService.ResolverServicioReclamoId(idCliente);
                    if (ddlServicios.Items.FindByValue(servicioIdReclamo.ToString()) != null)
                    {
                        ddlServicios.SelectedValue = servicioIdReclamo.ToString();
                        cbxServicios_SelectedIndexChanged(ddlServicios, EventArgs.Empty);
                    }

                    // 3. Autocompletar anio fiscal
                    string anio = movimiento.anio.Value.ToString(CultureInfo.InvariantCulture);
                    if (!string.IsNullOrEmpty(anio))
                    {
                        if (txtAnioInicio.Items.FindByValue(anio) != null)
                        {
                            txtAnioInicio.SelectedValue = anio;
                        }
                        else if (txtAnioInicio.Items.FindByText(anio) != null)
                        {
                            txtAnioInicio.Items.FindByText(anio).Selected = true;
                        }
                    }

                    // 4. Autocompletar saldo a favor (Casilla 869)
                    txtValorSaldoFavorEstimado.Text = FormatoCotizacion(saldoFavor);
                    if (EsSolicitudPreanalisisReclamo())
                        txtValorAproximadoSolicitar.Text = FormatoCotizacion(saldoFavor);
                    else
                        SincronizarValoresRentaDesdeFormulario();

                    // 5. Detalles y especificaciones autocompletadas (editables por el usuario)
                    string descServicio = ddlServicios.SelectedItem != null ? ddlServicios.SelectedItem.Text : "RECLAMO DE RENTA";
                    txtDetalle.Text = string.Format(CultureInfo.InvariantCulture,
                        "{0} - EJERCICIO {1}", descServicio, anio);

                    txtEspecificaciones.Text = string.Format(CultureInfo.InvariantCulture,
                        "Originado desde Declaracion de Renta finalizada con saldo a favor c869 (Declaracion #{0}, Proceso: {1}). Saldo estimado: ${2}",
                        origenId,
                        !string.IsNullOrEmpty(ventaOrigen.proceso) ? ventaOrigen.proceso : origenId.ToString(),
                        saldoFavor.ToString("N2", CultureInfo.InvariantCulture));

                    // Guardar en ViewState para asociar al guardar
                    ViewState["MovimientoDeclaracionRentaId"] = movimiento.sec;
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.TraceWarning("CargarOrigenDeclaracionRentaDesdeQuery error: " + ex.Message);
            }
        }

        private int MovimientoDeclaracionRentaId
        {
            get { return Convert.ToInt32(ViewState["MovimientoDeclaracionRentaId"] ?? 0, CultureInfo.InvariantCulture); }
        }

        private bool VincularOrigenDeclaracionSiAplica(int nuevaVentaId, bool cerrarPopup = true)
        {
            if (MovimientoDeclaracionRentaId <= 0)
                return false;

            GestionTributaria.SaldoFavorRentaService.RegistrarVentaGenerada(
                MovimientoDeclaracionRentaId, nuevaVentaId, (int)Session["userId"]);

            if (cerrarPopup && Request.QueryString["popup"] == "1")
            {
                ScriptManager.RegisterStartupScript(this, GetType(), "cerrarPopupVenta",
                    "if (window.parent && window.parent.onVentaDevolucionGenerada) { window.parent.onVentaDevolucionGenerada(" + nuevaVentaId + "); }", true);
                return true;
            }
            return false;
        }

        private List<int> ParsearServiciosOportunidad(string valores)
        {
            List<int> servicios = new List<int>();
            foreach (string valor in (valores ?? "").Split(new[] { ',', ';' }, StringSplitOptions.RemoveEmptyEntries))
            {
                int idServicio = v.validaNumInt(valor.Trim());
                if (idServicio > 0 && !servicios.Contains(idServicio))
                    servicios.Add(idServicio);
            }
            return servicios;
        }

        private List<int> ObtenerServiciosOportunidadPendientes()
        {
            return ParsearServiciosOportunidad(Convert.ToString(ViewState["OportunidadServiciosPendientes"]));
        }

        private void GuardarServiciosOportunidadPendientes(IEnumerable<int> servicios)
        {
            ViewState["OportunidadServiciosPendientes"] = string.Join(",",
                servicios.Where(id => id > 0).Distinct());
            ActualizarBotonServiciosOportunidad();
        }

        private string ResolverLineaServicioOportunidad(string linea)
        {
            ListItem coincidencia = ddlServicioLinea.Items.FindByValue(linea);
            if (coincidencia != null)
                return coincidencia.Value;

            string normalizada = NormalizarTextoLegal(linea);
            if (normalizada.StartsWith("LEGAL"))
                coincidencia = ddlServicioLinea.Items.FindByValue("LEGALES");
            else if (normalizada.StartsWith("CONTAB"))
                coincidencia = ddlServicioLinea.Items.FindByValue("CONTABLE");

            if (coincidencia != null)
                return coincidencia.Value;

            foreach (ListItem item in ddlServicioLinea.Items)
            {
                if (NormalizarTextoLegal(item.Value) == normalizada
                    || NormalizarTextoLegal(item.Text) == normalizada)
                    return item.Value;
            }
            return "";
        }

        private bool SeleccionarServicioOportunidad(int idServicio)
        {
            if (idServicio <= 0)
                return false;

            Datos.GTSERVICIOS servicio = db.GTSERVICIOS.FirstOrDefault(a => a.idServicio == idServicio);
            if (servicio == null)
                return false;

            string linea = ResolverLineaServicioOportunidad(servicio.linea);
            if (string.IsNullOrWhiteSpace(linea))
                return false;

            ddlServicioLinea.SelectedValue = linea;
            cargaServicios();

            ListItem itemServicio = ddlServicios.Items.FindByValue(idServicio.ToString());
            if (itemServicio == null)
                return false;

            ddlServicios.SelectedValue = idServicio.ToString();
            cbxServicios_SelectedIndexChanged(ddlServicios, EventArgs.Empty);
            txtDetalle.Text = string.Empty;
            txtDetalle.ReadOnly = false;

            AplicarPrioridadOportunidad();
            calculoTotal();
            return true;
        }

        private void AplicarPrioridadOportunidad()
        {
            if (!EsLineaLegalSeleccionada() || ddlLegalPrioridad == null)
                return;

            string prioridad = NormalizarTextoLegal(Convert.ToString(ViewState["OportunidadPrioridad"]));
            string prioridadLegal = prioridad.Contains("URGENTE")
                ? "URGENTE"
                : prioridad.Contains("ALTA") ? "ALTA" : "NORMAL";
            if (ddlLegalPrioridad.Items.FindByValue(prioridadLegal) != null)
            {
                ddlLegalPrioridad.SelectedValue = prioridadLegal;
                ddlLegalPrioridad_SelectedIndexChanged(ddlLegalPrioridad, EventArgs.Empty);
            }
        }

        private bool SeleccionarSiguienteServicioOportunidad()
        {
            List<int> pendientes = ObtenerServiciosOportunidadPendientes();
            if (pendientes.Count == 0)
                return false;

            int siguiente = pendientes[0];
            if (!SeleccionarServicioOportunidad(siguiente))
                return false;

            pendientes.RemoveAt(0);
            GuardarServiciosOportunidadPendientes(pendientes);
            return true;
        }

        private void ActualizarBotonServiciosOportunidad()
        {
            if (btnAgregarOtroServicio == null)
                return;

            int cantidad = ObtenerServiciosOportunidadPendientes().Count;
            btnAgregarOtroServicio.Text = cantidad > 0
                ? "+ Agregar y continuar con " + cantidad + " servicio" + (cantidad == 1 ? "" : "s")
                : "+ Agregar otro servicio";
        }

        int ObtenerOportunidadOrigenId(int idCliente)
        {
            int oportunidadId = v.validaNumInt(Request.QueryString["oportunidadId"]);
            if (oportunidadId <= 0)
                return 0;
            return db.Database.SqlQuery<int>(@"
                SELECT COUNT(1) FROM ComercialOportunidad
                WHERE Id=@id AND ClienteId=@cliente
                  AND ((@esCotizacion=1 AND Etapa='COTIZACION') OR (@esCotizacion=0 AND Etapa='GANADA'))
                  AND Estado='ACTIVA'",
                new SqlParameter("@id", oportunidadId), new SqlParameter("@cliente", idCliente),
                new SqlParameter("@esCotizacion", EsModoCotizacion() ? 1 : 0)).FirstOrDefault() > 0
                ? oportunidadId : 0;
        }

        int ObtenerCotizacionOrigenId()
        {
            int id = v.validaNumInt(Convert.ToString(ViewState["CotizacionOrigenId"]));
            if (id <= 0)
                id = v.validaNumInt(Request.QueryString["cotizacionId"]);
            return id;
        }

        bool PuedeUsarCotizacion(Datos.GTCLIENTESSERVICIOS cotizacion, Datos.DB_9AE444_facturacionAvEntities contexto = null)
        {
            if (cotizacion == null || Session["userId"] == null || Session["tipouser"] == null)
                return false;

            contexto = contexto ?? db;
            int idUsuario = v.validaNumInt(Convert.ToString(Session["userId"]));
            int tipoUsuario = v.validaNumInt(Convert.ToString(Session["tipouser"]));
            if (tipoUsuario == 1 || tipoUsuario == 7 || tipoUsuario == 13)
                return true;

            Datos.CLIENTES cliente = contexto.CLIENTES.FirstOrDefault(a => a.codCliente == cotizacion.idCliente);
            if (cliente == null)
                return false;

            if (tipoUsuario == 2 || tipoUsuario == 3)
            {
                return cliente.idVendedor == idUsuario || cotizacion.idUser == idUsuario ||
                       cotizacion.idVendedor1 == idUsuario ||
                       contexto.VENDEDOR.Any(a => a.sec == cotizacion.idVendedor1 && a.idUsuario == idUsuario);
            }

            if (tipoUsuario == 5 || tipoUsuario == 8)
                return cliente.idEjecutivoCuenta == idUsuario;

            bool asignado = cotizacion.asignacionUsuario == idUsuario || cotizacion.asignacionNovedades == idUsuario;
            bool enFlujo = contexto.GTFLUJOESTADO.Any(a => a.idServicioFlujo == cotizacion.sec && a.idReceptor == idUsuario);
            if (tipoUsuario == 4 || tipoUsuario == 10)
                return cliente.idEjecutivoCuenta == idUsuario || asignado || enFlujo;
            if (tipoUsuario == 15)
                return cotizacion.asignacionUsuario == idUsuario || enFlujo;
            if (tipoUsuario == 14 || tipoUsuario == 6 || tipoUsuario == 16)
                return string.Equals(cotizacion.estado, "PROCESADO", StringComparison.OrdinalIgnoreCase) ||
                       string.Equals(cotizacion.estado, "COTIZACION", StringComparison.OrdinalIgnoreCase);

            return cotizacion.asignacionUsuario == idUsuario;
        }

        bool CargarCotizacionAprobadaDesdeQuery()
        {
            int idCotizacion = v.validaNumInt(Request.QueryString["cotizacionId"]);
            if (idCotizacion <= 0 || EsModoCotizacion())
                return false;

            Button2.Visible = Button4.Visible = btnAgregarOtroServicio.Visible = false;
            List<Datos.GTCLIENTESSERVICIOS> lineas;
            try
            {
                lineas = CargarLineasParaConvertir(db, idCotizacion);
                if (lineas.Count == 0 || lineas.Any(a => !PuedeUsarCotizacion(a)))
                    throw new CotizacionNoDisponibleException();
                ValidarServicioCotizadoParaConversion(db, lineas);
            }
            catch (CotizacionNoDisponibleException)
            {
                mostrarMensaje("LA COTIZACIÓN YA FUE CONVERTIDA O NO ESTÁ DISPONIBLE");
                return true;
            }
            catch (InvalidOperationException ex)
            {
                mostrarMensaje(ex.Message);
                return true;
            }

            var cotizacion = lineas[0];
            Datos.CLIENTES cliente = db.CLIENTES.FirstOrDefault(a => a.codCliente == cotizacion.idCliente);
            if (cliente == null)
            {
                mostrarMensaje("NO FUE POSIBLE ENCONTRAR EL CLIENTE DE LA COTIZACION");
                return true;
            }

            int oportunidadId = cotizacion.OportunidadId.GetValueOrDefault();
            if (oportunidadId > 0)
            {
                bool clienteCompleto = !string.IsNullOrWhiteSpace(cliente.nombreRazonSocial)
                    && !string.IsNullOrWhiteSpace(cliente.numeroIdentificacion)
                    && !string.IsNullOrWhiteSpace(cliente.tipoIdentificacion)
                    && !string.IsNullOrWhiteSpace(cliente.celular)
                    && cliente.fechaIngreso.HasValue
                    && !string.IsNullOrWhiteSpace(cliente.canal)
                    && !string.IsNullOrWhiteSpace(cliente.grupo)
                    && cliente.idVendedor.GetValueOrDefault() > 0
                    && cliente.origen.GetValueOrDefault() > 0
                    && cliente.idEjecutivoCuenta.GetValueOrDefault() > 0
                    && cliente.regimen.GetValueOrDefault() > 0
                    && !string.IsNullOrWhiteSpace(cliente.actividadEconomica)
                    && (cliente.tipo_cliente == "2" || cliente.tipo_cliente == "1"
                        && !string.IsNullOrWhiteSpace(cliente.nombre1)
                        && !string.IsNullOrWhiteSpace(cliente.apellidoPaterno)
                        && cliente.fechaNacimiento.HasValue
                        && !string.IsNullOrWhiteSpace(cliente.direccion)
                        && cliente.direccion.Trim().Length >= 10);
                if (!clienteCompleto)
                {
                    Response.Redirect("~/Mantenimientos/Clientes.aspx?oportunidadId=" + oportunidadId
                        + "&destino=VENTA&nhcl=" + cliente.codCliente + "&cotizacionId=" + cotizacion.sec, false);
                    Context.ApplicationInstance.CompleteRequest();
                    return true;
                }
            }

            txtNombreC.Entries.Clear();
            txtNombreC.Entries.Add(new AutoCompleteBoxEntry(cliente.nombreRazonSocial, cliente.codCliente.ToString()));
            lblIdCliente.Text = cliente.codCliente.ToString();
            cagarParametrosCliente(cliente.codCliente);
            CargaGrid();
            cargarPeriodicidadServ();
            ViewState["CotizacionOrigenId"] = idCotizacion;
            ViewState["LineasCotizadas"] = lineas.Select(a => a.sec).ToArray();
            CargarLineaCotizada(cotizacion, 0);
            return true;
        }

        private static void MarcarOportunidadCotizadaComoGanada(
            Datos.DB_9AE444_facturacionAvEntities contexto, int oportunidadId, int usuarioId)
        {
            contexto.Database.ExecuteSqlCommand(@"
                UPDATE ComercialOportunidad
                   SET Etapa='GANADA',FechaActualizacion=GETDATE()
                 WHERE Id=@id AND Etapa='COTIZACION' AND Estado='ACTIVA';
                IF @@ROWCOUNT=1
                BEGIN
                    INSERT INTO ComercialOportunidadEtapaHistorial
                        (OportunidadId,EtapaOrigen,EtapaDestino,UsuarioId)
                    VALUES (@id,'COTIZACION','GANADA',@usuario);
                    UPDATE ComercialOportunidadDetalle
                       SET CotizacionEstado='ACEPTADA',
                           GanadaFecha=ISNULL(GanadaFecha,CAST(GETDATE() AS DATE)),
                           FechaActualizacion=GETDATE()
                     WHERE OportunidadId=@id;
                END",
                new SqlParameter("@id", oportunidadId), new SqlParameter("@usuario", usuarioId));
        }
        static string NormalizarTextoCotizacion(string texto)
        {
            if (string.IsNullOrWhiteSpace(texto))
                return "";

            string normalizado = texto.Normalize(NormalizationForm.FormD);
            StringBuilder limpio = new StringBuilder();
            foreach (char c in normalizado)
            {
                UnicodeCategory categoria = CharUnicodeInfo.GetUnicodeCategory(c);
                if (categoria == UnicodeCategory.NonSpacingMark)
                    continue;
                if (char.IsLetterOrDigit(c))
                    limpio.Append(char.ToUpperInvariant(c));
                else
                    limpio.Append(' ');
            }
            return string.Join(" ", limpio.ToString().Split(new char[] { ' ' }, StringSplitOptions.RemoveEmptyEntries));
        }

        bool EsDevolucionIvaConTasaEspecial(Datos.GTSERVICIOS servicio)
        {
            if (servicio == null)
                return false;

            string nombre = NormalizarTextoCotizacion(servicio.descripcion);
            return ServicioEs(nombre, "DEVOLUCION", "IVA", "DISCAPACITADOS")
                || ServicioEs(nombre, "DEVOLUCION", "IVA", "TERCERA", "EDAD");
        }

        bool EsFirmaElectronica(Datos.GTSERVICIOS servicio)
        {
            return servicio != null && ServicioEs(NormalizarTextoCotizacion(servicio.descripcion), "FIRMA", "ELECTRONICA");
        }

        decimal PorcentajeIvaCotizacionActual()
        {
            return EsFirmaElectronica(ServicioSeleccionadoCotizacion()) ? 15m : v.validaNum(ddlIva.SelectedValue);
        }

        void AplicarIvaCotizacionServicio(Datos.GTSERVICIOS servicio)
        {
            bool firmaElectronica = EsFirmaElectronica(servicio);
            if (firmaElectronica && ddlIva.Items.FindByValue("15") != null)
                ddlIva.SelectedValue = "15";
            ddlIva.Enabled = !firmaElectronica;
        }

        private bool SolicitudTasa9Preparada
        {
            get { return Convert.ToBoolean(ViewState["SolicitudTasa9Preparada"] ?? false); }
            set { ViewState["SolicitudTasa9Preparada"] = value; }
        }

        private bool EsDevolucionIvaConTasaEspecialSeleccionada()
        {
            return EsDevolucionIvaConTasaEspecial(ServicioSeleccionadoCotizacion());
        }

        private void CargarColaboradoresTasa9()
        {
            if (ddlColaboradorTasa9.Items.Count > 0)
                return;

            int idActual = v.validaNumInt(Convert.ToString(Session["userId"]));
            var colaboradores = db.Usuario
                .Where(usuario => usuario.usu_estado == "A" && usuario.usu_secuencial != idActual)
                .OrderBy(usuario => usuario.usu_nombre)
                .Select(usuario => new { usuario.usu_secuencial, usuario.usu_nombre })
                .ToList();

            ddlColaboradorTasa9.DataSource = colaboradores;
            ddlColaboradorTasa9.DataTextField = "usu_nombre";
            ddlColaboradorTasa9.DataValueField = "usu_secuencial";
            ddlColaboradorTasa9.DataBind();
            ddlColaboradorTasa9.Items.Insert(0, new ListItem("Seleccione un colaborador", "0"));
        }

        private void ConfigurarSolicitudTasaDevolucion(Datos.GTSERVICIOS servicio, bool reiniciar)
        {
            bool aplica = EsDevolucionIvaConTasaEspecial(servicio);
            bool tasaEditable = GestionTributaria.RepositorioTramitesService.EsServicioDeTramite(servicio == null ? string.Empty : servicio.descripcion);
            pnlSolicitudTasaDevolucion.Visible = false;
            txtTasa.ReadOnly = false;
            if (!aplica)
            {
                SolicitudTasa9Preparada = false;
                return;
            }

            if (tasaEditable)
            {
                SolicitudTasa9Preparada = false;
                if (reiniciar) txtTasa.Text = "10";
                lblSolicitudTasa9.Text = "La tasa puede modificarse para este trámite.";
                return;
            }

            CargarColaboradoresTasa9();
            if (reiniciar)
            {
                chkSolicitarTasa9.Checked = false;
                SolicitudTasa9Preparada = false;
            }

            bool solicitar = chkSolicitarTasa9.Checked;
            ddlColaboradorTasa9.Enabled = solicitar;
            btnSolicitarTasa9.Enabled = solicitar;
            txtTasa.ReadOnly = true;

            if (!SolicitudTasa9Preparada)
            {
                txtTasa.Text = "10";
                lblSolicitudTasa9.Text = solicitar
                    ? "Seleccione un colaborador y env\u00ede la solicitud para aplicar la tasa del 9%."
                    : "La tasa est\u00e1 establecida en 10%.";
            }
            else
            {
                txtTasa.Text = "9";
                lblSolicitudTasa9.Text = "Solicitud preparada; se enviar\u00e1 al registrar el servicio.";
            }
        }

        protected void chkSolicitarTasa9_CheckedChanged(object sender, EventArgs e)
        {
            SolicitudTasa9Preparada = false;
            ConfigurarSolicitudTasaDevolucion(ServicioSeleccionadoCotizacion(), false);
            calculaTasa();
        }

        protected void btnSolicitarTasa9_Click(object sender, EventArgs e)
        {
            if (!EsDevolucionIvaConTasaEspecialSeleccionada() || !chkSolicitarTasa9.Checked)
                return;

            if (v.validaNumInt(ddlColaboradorTasa9.SelectedValue) <= 0)
            {
                mostrarMensaje("SELECCIONE EL COLABORADOR QUE DEBE AUTORIZAR LA TASA DEL 9%");
                return;
            }

            SolicitudTasa9Preparada = true;
            ConfigurarSolicitudTasaDevolucion(ServicioSeleccionadoCotizacion(), false);
            calculaTasa();
        }

        int ObtenerColaboradorSolicitudTasa9()
        {
            return EsDevolucionIvaConTasaEspecialSeleccionada() && SolicitudTasa9Preparada
                ? v.validaNumInt(ddlColaboradorTasa9.SelectedValue)
                : 0;
        }

        void EnviarSolicitudTasa9(int idVenta, int idColaborador, string cliente)
        {
            if (idVenta <= 0 || idColaborador <= 0)
                return;

            int idEmisor = v.validaNumInt(Convert.ToString(Session["userId"]));
            new sqlMetodos().mensaje(idVenta,
                "Solicitud de autorizaci\u00f3n para aplicar tasa del 9% en devoluci\u00f3n de IVA. Cliente: " + cliente,
                idEmisor, idColaborador, "PENDIENTE", "VENTAS");
        }

        string FormatoCotizacion(decimal valor)
        {
            return decimal.Round(valor, 2).ToString("0.##");
        }

        int ObtenerCantidadVenta()
        {
            if (ddlServicios.SelectedItem != null
                && NormalizarTextoCotizacion(ddlServicios.SelectedItem.Text) == "FACTURACION ELECTRONICA") return 1;
            int cantidad = txtCantidad == null ? 1 : v.validaNumInt(txtCantidad.Text);
            return cantidad > 0 ? cantidad : 1;
        }

        bool TablaVentasTieneCantidad()
        {
            if (_gtClientesServiciosTieneCantidad.HasValue)
                return _gtClientesServiciosTieneCantidad.Value;

            Clases.sqlMetodos sql = new Clases.sqlMetodos();
            try
            {
                sql.EjecutarConsulta("select top 0 cantidad from GTCLIENTESSERVICIOS", null);
                _gtClientesServiciosTieneCantidad = true;
            }
            catch
            {
                _gtClientesServiciosTieneCantidad = false;
            }
            return _gtClientesServiciosTieneCantidad.Value;
        }

        int ObtenerCantidadVentaGuardada(int idVenta)
        {
            if (idVenta <= 0 || !TablaVentasTieneCantidad())
                return 1;

            Clases.sqlMetodos sql = new Clases.sqlMetodos();
            try
            {
                DataTable dt = sql.EjecutarConsulta("select isnull(cantidad,1) cantidad from GTCLIENTESSERVICIOS where sec = " + idVenta, null).Tables[0];
                if (dt.Rows.Count == 0)
                    return 1;

                int cantidad = v.validaNumInt(dt.Rows[0]["cantidad"].ToString());
                return cantidad > 0 ? cantidad : 1;
            }
            catch
            {
                return 1;
            }
        }

        void GuardarCantidadVenta(int idVenta, int cantidad)
        {
            if (idVenta <= 0 || !TablaVentasTieneCantidad())
                return;

            Clases.sqlMetodos sql = new Clases.sqlMetodos();
            int cantidadSegura = cantidad > 0 ? cantidad : 1;
            sql.EjecutarComando("update GTCLIENTESSERVICIOS set cantidad = " + cantidadSegura + " where sec = " + idVenta, null);
        }

        Datos.GTSERVICIOS ServicioSeleccionadoCotizacion()
        {
            int idServicio = v.validaNumInt(ddlServicios.SelectedValue);
            if (idServicio == 0)
                return null;
            try
            {
                return db.GTSERVICIOS.Single(a => a.idServicio == idServicio);
            }
            catch
            {
                return null;
            }
        }

        string TipoIvaRentaCotizacion(Datos.GTSERVICIOS servicio)
        {
            string tipo = (servicio.tipoIvaRenta ?? "").Trim().ToUpperInvariant();
            if (tipo == "RENTA" || tipo == "IVA")
                return tipo;

            string nombre = NormalizarTextoCotizacion(servicio.descripcion);
            if (nombre.Contains("RENTA"))
                return "RENTA";
            return "IVA";
        }

        internal static decimal CalcularTasaIvaRetencionPorMonto(decimal montoRecuperable)
        {
            if (montoRecuperable <= 0m)
                return 0m;

            using (var ctx = new Datos.DB_9AE444_facturacionAvEntities())
            {
                return GestionTributaria.OrdenesDevolucionesGestionService.ObtenerTasaPorMonto(
                    ctx, new Datos.GTSERVICIOS { Tasa = null }, montoRecuperable, false);
            }
        }

        decimal TasaPorMontoCotizacion(Datos.GTSERVICIOS servicio, decimal monto)
        {
            if (EsDevolucionIvaConTasaEspecial(servicio))
                return 10m;

            if (EsDevolucionRetencionIva(servicio))
                return CalcularTasaIvaRetencionPorMonto(monto);

            string nombre = NormalizarTextoCotizacion(servicio.descripcion);

            decimal tasaDirecta;
            if (TasasDirectasCotizacion.TryGetValue(nombre, out tasaDirecta))
                return tasaDirecta;

            decimal tasa = GestionTributaria.OrdenesDevolucionesGestionService.ObtenerTasaPorMonto(
                db, servicio, monto, TipoIvaRentaCotizacion(servicio) == "RENTA");
            return tasa;
        }

        private static bool EsDevolucionRetencionIva(Datos.GTSERVICIOS servicio)
        {
            return servicio != null && (servicio.idServicio == 66 || servicio.idServicio == 67);
        }

        ReglaCotizacion ObtenerReglaCotizacion(Datos.GTSERVICIOS servicio)
        {
            string nombre = NormalizarTextoCotizacion(servicio.descripcion);
            if (GestionTributaria.RepositorioTramitesService.EsServicioDeTramite(servicio.descripcion))
            {
                return new ReglaCotizacion
                {
                    Tipo = TipoReglaPorcentaje,
                    Tasa = EsDevolucionIvaConTasaEspecial(servicio) ? 10m : GestionTributaria.OrdenesDevolucionesGestionService.NormalizarTasaCotizacion(v.validaNum(servicio.Tasa.ToString())),
                    Mensaje = EsDevolucionRetencionIva(servicio)
                        ? "Ingrese el valor a solicitar para calcular la tasa automáticamente."
                        : "Ingrese el valor a solicitar y la tasa aplicable al trámite."
                };
            }
            if (EsDevolucionIvaConTasaEspecial(servicio))
            {
                return new ReglaCotizacion
                {
                    Tipo = TipoReglaPorcentaje,
                    Tasa = 10m,
                    Mensaje = "La tasa es 10%. Puede solicitar autorizaci\u00f3n para aplicar 9%."
                };
            }

            decimal precioFijo;
            if (PreciosFijosCotizacion.TryGetValue(nombre, out precioFijo))
            {
                return new ReglaCotizacion
                {
                    Tipo = TipoReglaFijo,
                    Precio = precioFijo,
                    Mensaje = "Precio automático cargado desde la lista general de precios."
                };
            }

            if (ServicioEs(nombre, "ASESORIA", "CONTABLE"))
            {
                return new ReglaCotizacion
                {
                    Tipo = TipoReglaVariable,
                    Mensaje = "" // Sin mensaje de error, ya que tiene su propio panel
                };
            }

            if (nombre.Contains("PATENTE"))
            {
                int idCli = 0;
                if (txtNombreC.Entries.Count > 0) idCli = v.validaNumInt(txtNombreC.Entries[0].Value);
                if (idCli == 0) idCli = v.validaNumInt(lblIdCliente.Text);
                
                string tipoCliente = "1";
                if (idCli > 0)
                {
                    var cli = db.CLIENTES.FirstOrDefault(a => a.codCliente == idCli);
                    if (cli != null) tipoCliente = cli.tipo_cliente;
                }
                bool esSociedad = tipoCliente == "2";
                
                return new ReglaCotizacion
                {
                    Tipo = TipoReglaFijo,
                    Precio = esSociedad ? 50m : 15m,
                    Mensaje = esSociedad ? "Precio automático cargado para patente de sociedad." : "Precio automático cargado para patente."
                };
            }

            if (nombre.Contains("NEGOCIACION") && nombre.Contains("NOTAS") && nombre.Contains("CREDITO"))
            {
                return new ReglaCotizacion
                {
                    Tipo = TipoReglaVariable,
                    Mensaje = "Ingrese el valor de la nota de crédito para calcular la tarifa automática."
                };
            }
            decimal tasaDirecta;
            if (TasasDirectasCotizacion.TryGetValue(nombre, out tasaDirecta))
            {
                return new ReglaCotizacion
                {
                    Tipo = TipoReglaPorcentaje,
                    Tasa = tasaDirecta,
                    Mensaje = "Ingrese el monto base para calcular el precio por porcentaje."
                };
            }

            bool usaPorcentaje = servicio.devolucion == true
                || string.Equals((servicio.tipoPago ?? "").Trim(), "tasa", StringComparison.OrdinalIgnoreCase)
                || ServiciosPorPorcentajeCotizacion.Contains(nombre);
            if (usaPorcentaje)
            {
                return new ReglaCotizacion
                {
                    Tipo = TipoReglaPorcentaje,
                    Mensaje = "Ingrese el monto base; la tasa se calcula por rango y tipo IVA/RENTA."
                };
            }

            if (ServiciosVariablesCotizacion.Contains(nombre))
            {
                return new ReglaCotizacion
                {
                    Tipo = TipoReglaVariable,
                    Mensaje = "Servicio con c\u00e1lculo variable. Complete los datos del caso y revise el precio antes de guardar."
                };
            }

            return new ReglaCotizacion
            {
                Tipo = TipoReglaManual,
                Mensaje = "Servicio sin regla autom\u00e1tica registrada. Ingrese el precio manualmente."
            };
        }

        void MostrarCamposPorcentajeCotizacion(bool mostrar)
        {
            lblTasa.Visible = mostrar;
            txtTasa.Visible = mostrar;
            lblValorReclamo.Visible = mostrar;
            txtValorReclamo.Visible = mostrar;
            lblValorReclamo.Text = mostrar ? "Valor a solicitar:" : "Valor de Reclamo:";
        }

        void LimpiarValoresCotizacion()
        {
            txtValorSolicitar.Text = "";
            txtValorReclamo.Text = "";
            txtValorSaldoFavorEstimado.Text = "";
            if (txtValorAproximadoSolicitar != null) txtValorAproximadoSolicitar.Text = "";
            txtTasa.Text = "";
            txtExtra.Text = "";
            txtDescuento.Text = "0";
            txtAnticipo.Text = "";
            txtBancoPago.Text = txtNumeroComprobante.Text = "";
            ddlBancoPago.SelectedIndex = 0;
            ddlInstitucionTramite.SelectedIndex = 0;
            lblValorIva.Text = "";
            lblTotal.Text = "";
            lblSaldo.Text = "";
            divAutorizacionPatente.Visible = false;
            chkAutorizacionPatente.Checked = false;
            txtValorSolicitar.ReadOnly = false;
            lblEstado.Text = "";
            lblPagoCoord.Text = "";
            if (ddlCondiciones.Items.FindByValue("1") != null)
                ddlCondiciones.SelectedValue = "1";
            else if (ddlCondiciones.Items.Count > 0)
                ddlCondiciones.SelectedIndex = 0;
            pnlAnticipo.Visible = false;
        }

        void LimpiarPeriodoServicio()
        {
            txtAnioInicio.Text = "";
            txtAnioFinal.Text = "";
            if (ddlMesInicio.Items.Count > 0)
                ddlMesInicio.SelectedIndex = 0;
            if (ddlMesFinal.Items.Count > 0)
                ddlMesFinal.SelectedIndex = 0;
            if (ddlPeriodicidad.Items.Count > 0)
                ddlPeriodicidad.SelectedIndex = 0;

            if (ddlPeriodicidad != null) ddlPeriodicidad.Visible = false;

            lblPeriodo.Visible = false;
            lblDesde.Visible = false;
            lblHasta.Visible = false;
            lblAnioInicio.Visible = false;
            lblMesInicio.Visible = false;
            lblAnioHasta.Visible = false;
            lblMesHasta.Visible = false;
            txtAnioInicio.Visible = false;
            txtAnioFinal.Visible = false;
            
            if (pnlPeriodosContenedor != null) pnlPeriodosContenedor.Visible = false;
            ddlMesInicio.Visible = false;
            ddlMesFinal.Visible = false;
        }

        void LimpiarRequisitosServicio()
        {
            if (datosElectronicos != null) datosElectronicos.Limpiar();
            pnlRequisitos.Visible = false;
            pnlContratoRequerido.Visible = false;
            chkRequisitos.Items.Clear();
            rdgRequisitos.DataSource = new string[] { };
            rdgRequisitos.DataBind();
            lblAprobado.Text = "";
        }

        void MarcarRequisitosNoAplicaPorDefecto()
        {
            for (int i = 0; i < rdgRequisitos.Items.Count; i++)
            {
                RadioButton rdgSI = (RadioButton)rdgRequisitos.Items[i].FindControl("rdgSI");
                RadioButton rdgNA = (RadioButton)rdgRequisitos.Items[i].FindControl("rdgNA");
                if (rdgSI != null) rdgSI.Checked = false;
                if (rdgNA != null) rdgNA.Checked = true;
            }
        }

        void MarcarRequisitosSiPorDefecto()
        {
            for (int i = 0; i < rdgRequisitos.Items.Count; i++)
            {
                RadioButton rdgSI = (RadioButton)rdgRequisitos.Items[i].FindControl("rdgSI");
                RadioButton rdgNA = (RadioButton)rdgRequisitos.Items[i].FindControl("rdgNA");
                if (rdgSI != null) rdgSI.Checked = true;
                if (rdgNA != null) rdgNA.Checked = false;
            }
            if (chkConfirmarRequisitosSociedad != null)
                chkConfirmarRequisitosSociedad.Checked = true;
        }

        void LimpiarCamposServicioActual(bool limpiarServicioSeleccionado)
        {
            OcultarObligacionContableIva();
            OcultarDesgloseServicio();
            lblIdServicio.Text = "0";
            lblIdPeriodo.Text = "0";
            lblMensaje.Text = "";
            txtCantidad.Text = "1";
            txtDetalle.Text = "";
            txtDetalle.ReadOnly = false;
            txtEspecificaciones.Text = "";
            txtFechaEntrega.SelectedDate = null;

            LimpiarValoresCotizacion();
            MostrarCamposPorcentajeCotizacion(false);
            OcultarParametrosCotizacion();
            LimpiarPeriodoServicio();
            LimpiarRequisitosServicio();
            LimpiarCamposLegales();

            if (limpiarServicioSeleccionado && ddlServicios.Items.Count > 0)
                ddlServicios.SelectedIndex = 0;

            ConfigurarBotonesYPreciosDevolucion();
        }

        void OcultarAvisoServicioSinVista()
        {
            if (pnlServicioSinVista != null)
                pnlServicioSinVista.Visible = false;
            if (lblServicioSinVistaTitulo != null)
                lblServicioSinVistaTitulo.Text = string.Empty;
            if (lblServicioSinVistaDescripcion != null)
                lblServicioSinVistaDescripcion.Text = string.Empty;
        }

        void MostrarAvisoServicioSinVista(Datos.GTSERVICIOS servicio)
        {
            if (pnlServicioSinVista == null || servicio == null)
                return;

            string nombreServicio = string.IsNullOrWhiteSpace(servicio.descripcion)
                ? "Servicio seleccionado"
                : servicio.descripcion.Trim();
            string linea = ddlServicioLinea != null && ddlServicioLinea.SelectedItem != null
                ? ddlServicioLinea.SelectedItem.Text.Trim()
                : string.Empty;
            string lineaNormalizada = NormalizarTextoCotizacion(linea);
            bool esSociedades = lineaNormalizada.Contains("SOCIEDAD") || lineaNormalizada.Contains("SOCIET");

            pnlServicioSinVista.Visible = true;
            lblServicioSinVistaTitulo.Text = HttpUtility.HtmlEncode(nombreServicio + " · vista pendiente de configurar");
            lblServicioSinVistaDescripcion.Text = HttpUtility.HtmlEncode(esSociedades
                ? "Los servicios de la línea Sociedades todavía no tienen una vista específica definida. Puede completar el detalle, las especificaciones y el precio manual para continuar con la venta."
                : "Este servicio todavía no tiene una vista específica definida. Puede completar el detalle, las especificaciones y el precio manual para continuar con la venta.");
            lblMensaje.Text = string.Empty;
            txtValorSolicitar.ReadOnly = false;
        }

        void AplicarReglaCotizacionSeleccionada(bool limpiarValores)
        {
            Datos.GTSERVICIOS servicio = ServicioSeleccionadoCotizacion();
            if (servicio == null)
                return;

            if (limpiarValores)
                LimpiarValoresCotizacion();

            if (EsLineaLegalSeleccionada())
            {
                lblMensaje.Text = string.Empty;
                OcultarParametrosCotizacion();
                ConfigurarPanelLegal();
                calculoTotal();
                return;
            }

            if (!EsModoCotizacion() && GestionTributaria.OrdenesDevolucionesService.EsServicioIvaEspecialSinPrecioVenta(servicio.idServicio))
            {
                MostrarCamposPorcentajeCotizacion(false);
                OcultarParametrosCotizacion();
                if (pnlSolicitudTasaDevolucion != null) pnlSolicitudTasaDevolucion.Visible = false;
                SolicitudTasa9Preparada = false;
                lblMensaje.Text = ObtenerMensajeSinPrecioIvaEspecial();
                AplicarRestriccionesPagoServicio();
                ConfigurarBotonesYPreciosDevolucion();
                calculoTotal();
                return;
            }

            if (GestionTributaria.ServicioDesgloseService.EsServicioConServiciosAsociados(servicio.idServicio))
            {
                MostrarCamposPorcentajeCotizacion(false);
                OcultarParametrosCotizacion();
                if (pnlSolicitudTasaDevolucion != null) pnlSolicitudTasaDevolucion.Visible = false;
                SolicitudTasa9Preparada = false;
                lblMensaje.Text = string.Empty;
                AplicarRestriccionesPagoServicio();
                ConfigurarBotonesYPreciosDevolucion();
                calculoTotal();
                return;
            }

            ReglaCotizacion regla = ObtenerReglaCotizacion(servicio);
            AplicarIvaCotizacionServicio(servicio);
            ConfigurarSolicitudTasaDevolucion(servicio, limpiarValores);
            lblMensaje.Text = regla.Mensaje;

            if (regla.Tipo == TipoReglaFijo)
            {
                MostrarCamposPorcentajeCotizacion(false);
                OcultarParametrosCotizacion();
                txtValorSolicitar.Text = FormatoCotizacion(regla.Precio);
                
                string srvNombre = NormalizarTextoCotizacion(servicio.descripcion);
                
                int idCli = 0;
                if (txtNombreC.Entries.Count > 0) idCli = v.validaNumInt(txtNombreC.Entries[0].Value);
                if (idCli == 0) idCli = v.validaNumInt(lblIdCliente.Text);
                
                string tipoCliente = "1";
                if (idCli > 0)
                {
                    var cli = db.CLIENTES.FirstOrDefault(a => a.codCliente == idCli);
                    if (cli != null) tipoCliente = cli.tipo_cliente;
                }
                bool esSociedad = tipoCliente == "2";
                
                if (srvNombre.Contains("PATENTE") && esSociedad)
                {
                    divAutorizacionPatente.Visible = true;
                    chkAutorizacionPatente.Checked = false;
                    txtValorSolicitar.ReadOnly = true;
                }
                else
                {
                    divAutorizacionPatente.Visible = false;
                    txtValorSolicitar.ReadOnly = true;
                }

                calculoTotal();
                return;
            }

            if (regla.Tipo == TipoReglaPorcentaje)
            {
                MostrarCamposPorcentajeCotizacion(true);
                OcultarParametrosCotizacion();
                if (regla.Tasa > 0m)
                    txtTasa.Text = FormatoCotizacion(regla.Tasa);
                calculaTasa(true);
                return;
            }

            MostrarCamposPorcentajeCotizacion(false);
            if (regla.Tipo == TipoReglaVariable)
            {
                bool configurado = ConfigurarParametrosCotizacion(servicio, limpiarValores);
                if (!configurado)
                {
                    OcultarParametrosCotizacion();
                    MostrarAvisoServicioSinVista(servicio);
                    calculoTotal();
                }
                return;
            }

            OcultarParametrosCotizacion();
            MostrarAvisoServicioSinVista(servicio);
            calculoTotal();
        }
        void OcultarParametrosCotizacion()
        {
            OcultarAvisoServicioSinVista();
            pnlCotizacionParametros.Visible = false;
            pnlCotizacionParametros.CssClass = "service-parameter-panel crm-section";
            lblCotizacionParametrosTitulo.Visible = true;
            
            pnlAsesoriaUI.Visible = false;
            if (pnlAsesoriaContable != null) pnlAsesoriaContable.Visible = false;
            if (pnlContabilidadVentasPanel != null) pnlContabilidadVentasPanel.Visible = false;
            if (pnlInfoImportante != null) pnlInfoImportante.Visible = false;
            if (pnlFirmaElectronicaMensaje != null) pnlFirmaElectronicaMensaje.Visible = false;
            OcultarFacturacionElectronica();
            Label[] labels = { lblCotParam1, lblCotParam2, lblCotParam3, lblCotParam4, lblCotParam5, lblCotParam6, lblCotParam7, lblCotParam8, lblCotParam9, lblCotParam10 };
            DropDownList[] combos = { ddlCotParam1, ddlCotParam2, ddlCotParam3, ddlCotParam4 };
            TextBox[] textos = { txtCotParam1, txtCotParam2, txtCotParam3, txtCotParam4, txtCotParam5, txtCotParam6, txtCotParam7, txtCotParam8, txtCotParam9, txtCotParam10 };
            foreach (Label label in labels)
            {
                label.Text = "";
                label.Visible = false;
            }
            foreach (DropDownList combo in combos)
            {
                combo.Items.Clear();
                combo.Visible = false;
                combo.AutoPostBack = true;
            }
            foreach (TextBox texto in textos)
            {
                texto.Text = "";
                texto.ReadOnly = false;
                texto.Visible = false;
            }
        }

        void PrepararComboCotizacion(DropDownList combo, Label label, string titulo, params ListItem[] items)
        {
            label.Text = titulo;
            label.Visible = true;
            combo.Items.Clear();
            foreach (ListItem item in items)
                combo.Items.Add(item);
            combo.Visible = true;
        }

        void PrepararTextoCotizacion(TextBox texto, Label label, string titulo, string valorInicial)
        {
            label.Text = titulo;
            label.Visible = true;
            texto.Text = valorInicial;
            texto.ReadOnly = false;
            texto.Visible = true;
        }

        ListItem OpcionCotizacion(string texto, decimal valor)
        {
            return new ListItem(texto, FormatoCotizacion(valor));
        }

        bool ServicioEs(string nombre, params string[] partes)
        {
            foreach (string parte in partes)
            {
                if (!nombre.Contains(parte))
                    return false;
            }
            return true;
        }

        bool ConfigurarParametrosCotizacion(Datos.GTSERVICIOS servicio, bool limpiarValores)
        {
            string nombre = NormalizarTextoCotizacion(servicio.descripcion);
            OcultarParametrosCotizacion();

            if (nombre == "FACTURACION ELECTRONICA")
            {
                ConfigurarFacturacionElectronica(limpiarValores);
                return true;
            }

            if (ServicioEs(nombre, "FACTURACION", "PREIMPRESA"))
            {
                pnlCotizacionParametros.Visible = true;
                PrepararTextoCotizacion(txtCotParam1, lblCotParam1, "Precio manual",
                    limpiarValores ? "0" : txtCotParam1.Text);
                CalcularCotizacionVariableSeleccionada();
                return true;
            }

            if (ServicioEs(nombre, "CAPACITACION"))
            {
                pnlCotizacionParametros.Visible = true;
                PrepararComboCotizacion(ddlCotParam1, lblCotParam1, "Tipo de capacitaci\u00f3n",
                    OpcionCotizacion("Capacitaci\u00f3n firma", 20m),
                    OpcionCotizacion("Capacitaci\u00f3n facturaci\u00f3n", 30m),
                    OpcionCotizacion("Firma + facturaci\u00f3n", 40m));
                CalcularCotizacionVariableSeleccionada();
                return true;
            }

            bool esCotizacion = EsModoCotizacion();

            if (ServicioEs(nombre, "ASESORIA", "CONTABLE"))
            {
                pnlCotizacionParametros.Visible = false;
                if (pnlContabilidadVentasPanel != null) pnlContabilidadVentasPanel.Visible = false;
                if (pnlAsesoriaContable != null) pnlAsesoriaContable.Visible = true;
                if (limpiarValores)
                    txtValorSolicitar.Text = "0";
                calculoTotal();
                return true;
            }

            if (ServicioEs(nombre, "CONTABILIDAD", "EXTERNA") || ServicioEs(nombre, "SERVICIOS", "RELACIONADOS") || (ServicioEs(nombre, "CONTABILIDAD") && !ServicioEs(nombre, "EXTERNA") && !ServicioEs(nombre, "RELACIONADOS")))
            {
                if (esCotizacion)
                {
                    pnlCotizacionParametros.Visible = true;
                    if (pnlContabilidadVentasPanel != null) pnlContabilidadVentasPanel.Visible = false;
                    PrepararTextoCotizacion(txtCotParam1, lblCotParam1, "Meses", limpiarValores ? "12" : txtCotParam1.Text);
                    PrepararTextoCotizacion(txtCotParam2, lblCotParam2, "Precio unitario", limpiarValores ? "270" : txtCotParam2.Text);
                    CalcularCotizacionVariableSeleccionada();
                }
                else
                {
                    pnlCotizacionParametros.Visible = false;
                    if (pnlContabilidadVentasPanel != null) pnlContabilidadVentasPanel.Visible = true;
                    if (limpiarValores)
                        txtValorSolicitar.Text = "0";
                    calculoTotal();
                }
                return true;
            }

            if (ServicioEs(nombre, "ASISTENCIA", "LEGAL"))
            {
                pnlCotizacionParametros.Visible = true;
                PrepararTextoCotizacion(txtCotParam1, lblCotParam1, "Cantidad de horas", limpiarValores ? "1" : txtCotParam1.Text);
                PrepararComboCotizacion(ddlCotParam2, lblCotParam2, "Dificultad",
                    OpcionCotizacion("Bajo", 50m),
                    OpcionCotizacion("Medio", 70m),
                    OpcionCotizacion("Alto", 100m),
                    OpcionCotizacion("Internacional", 200m));
                CalcularCotizacionVariableSeleccionada();
                return true;
            }

            if (ServicioEs(nombre, "ASESORIA", "MUNICIPAL"))
            {
                pnlAsesoriaUI.Visible = false;
                if (pnlInfoImportante != null) pnlInfoImportante.Visible = false;
                pnlCotizacionParametros.Visible = false;
                
                txtDetalle.Text = "Asesoría especializada en temas municipales de acuerdo con la necesidad del cliente.";
                txtDetalle.ReadOnly = false;
                
                CalcularCotizacionVariableSeleccionada();
                return true;
            }

            if (ServicioEs(nombre, "ASESORIA", "LABORAL"))
            {
                pnlAsesoriaUI.Visible = false;
                if (pnlInfoImportante != null) pnlInfoImportante.Visible = false;
                pnlCotizacionParametros.Visible = false;
                
                txtDetalle.Text = "Asesoría especializada en temas laborales de acuerdo con la necesidad del cliente.";
                txtDetalle.ReadOnly = false;
                
                CalcularCotizacionVariableSeleccionada();
                return true;
            }

            if (ServicioEs(nombre, "ASESORIA"))
            {
                pnlAsesoriaUI.Visible = true;
                pnlInfoImportante.Visible = true;
                txtDetalle.Text = "Asesor\u00eda especializada en temas tributarios de acuerdo con la necesidad del cliente.";
                txtDetalle.ReadOnly = true;

                pnlCotizacionParametros.Visible = true;
                pnlCotizacionParametros.Attributes["style"] = "display:none;";
                
                PrepararComboCotizacion(ddlCotParam1, lblCotParam1, "Tipo de asesor\u00eda",
                    OpcionCotizacion("Simple", 50m),
                    OpcionCotizacion("Intermedia", 100m),
                    OpcionCotizacion("Avanzada", 200m));
                lblCotParam1.Visible = false;
                ddlCotParam1.Attributes["style"] = "display:none;";

                PrepararTextoCotizacion(txtCotParam2, lblCotParam2, "Horas / tiempo", limpiarValores ? "1" : txtCotParam2.Text);
                lblCotParam2.Visible = false;
                txtCotParam2.Attributes["style"] = "display:none;";

                CalcularCotizacionVariableSeleccionada();
                return true;
            }

            if (ServicioEs(nombre, "ANEXO", "GASTOS", "PERSONALES"))
            {
                pnlCotizacionParametros.Visible = true;
                PrepararComboCotizacion(ddlCotParam1, lblCotParam1, "Tipo de anexo",
                    OpcionCotizacion("B\u00e1sica", 35m),
                    OpcionCotizacion("Intermedia", 38m),
                    OpcionCotizacion("Completa", 43m),
                    OpcionCotizacion("Especial", 60m));
                PrepararComboCotizacion(ddlCotParam2, lblCotParam2, "Recarga",
                    OpcionCotizacion("Sin recarga", 0m),
                    OpcionCotizacion("Simple", 5m),
                    OpcionCotizacion("Media", 10m),
                    OpcionCotizacion("Compleja", 15m));
                CalcularCotizacionVariableSeleccionada();
                return true;
            }

            if (ServicioEs(nombre, "ANEXO", "PATRIMONIAL"))
            {
                pnlCotizacionParametros.Visible = true;
                PrepararTextoCotizacion(txtCotParam1, lblCotParam1, "Dinero/inversiones financieras (x4)", limpiarValores ? "0" : txtCotParam1.Text);
                PrepararTextoCotizacion(txtCotParam2, lblCotParam2, "Derechos representativos de capital (x6)", limpiarValores ? "0" : txtCotParam2.Text);
                PrepararTextoCotizacion(txtCotParam3, lblCotParam3, "Cuentas por cobrar (x6)", limpiarValores ? "0" : txtCotParam3.Text);
                PrepararTextoCotizacion(txtCotParam4, lblCotParam4, "Bienes muebles/constr. en curso (x3)", limpiarValores ? "0" : txtCotParam4.Text);
                PrepararTextoCotizacion(txtCotParam5, lblCotParam5, "Veh\u00edculos motorizados (x4)", limpiarValores ? "0" : txtCotParam5.Text);
                PrepararTextoCotizacion(txtCotParam6, lblCotParam6, "Derechos (x4)", limpiarValores ? "0" : txtCotParam6.Text);
                PrepararTextoCotizacion(txtCotParam7, lblCotParam7, "Bienes inmuebles (x8)", limpiarValores ? "0" : txtCotParam7.Text);
                PrepararTextoCotizacion(txtCotParam8, lblCotParam8, "Otros activos (x4)", limpiarValores ? "0" : txtCotParam8.Text);
                PrepararTextoCotizacion(txtCotParam9, lblCotParam9, "Deudas (x10)", limpiarValores ? "0" : txtCotParam9.Text);
                PrepararTextoCotizacion(txtCotParam10, lblCotParam10, "Movimientos calculados", "0");
                txtCotParam10.ReadOnly = true;
                CalcularCotizacionVariableSeleccionada();
                return true;
            }
            if (ServicioEs(nombre, "ANEXO", "RELACION", "DEPENDENCIA") || ServicioEs(nombre, "LEGALIZACION", "DECIMOS"))
            {
                pnlCotizacionParametros.Visible = true;
                PrepararTextoCotizacion(txtCotParam1, lblCotParam1, "N\u00famero de empleados", limpiarValores ? "1" : txtCotParam1.Text);
                CalcularCotizacionVariableSeleccionada();
                return true;
            }

            if (ServicioEs(nombre, "DECLARACION", "HERENCIAS"))
            {
                pnlCotizacionParametros.Visible = false;
                lblMensaje.Text = "Consultar con los asesores la magnitud del servicio, complejidad, elementos y dem\u00e1s para poder definir el precio final";
                CalcularCotizacionVariableSeleccionada();
                return true;
            }

            if (ServicioEs(nombre, "DECLARACION", "IVA"))
            {
                pnlCotizacionParametros.Visible = true;
                PrepararComboCotizacion(ddlCotParam1, lblCotParam1, "Periodicidad",
                    new ListItem("Mensual", "MENSUAL"),
                    new ListItem("Semestral", "SEMESTRAL"),
                    new ListItem("Anual", "ANUAL"));
                PrepararTextoCotizacion(txtCotParam2, lblCotParam2, "Movimientos", limpiarValores ? "30" : txtCotParam2.Text);
                CalcularCotizacionVariableSeleccionada();
                return true;
            }

            if (ServicioEs(nombre, "DECLARACION", "RENTA"))
            {
                pnlCotizacionParametros.Visible = true;
                PrepararComboCotizacion(ddlCotParam1, lblCotParam1, "Fuentes de ingreso",
                    OpcionCotizacion("1", 20m),
                    OpcionCotizacion("2", 25m),
                    OpcionCotizacion("3", 30m),
                    OpcionCotizacion("4", 35m));
                PrepararComboCotizacion(ddlCotParam2, lblCotParam2, "Tiene exoneraciones",
                    OpcionCotizacion("No", 0m),
                    OpcionCotizacion("S\u00ed", 3m));
                PrepararComboCotizacion(ddlCotParam3, lblCotParam3, "Uso gastos personales",
                    OpcionCotizacion("No", 0m),
                    OpcionCotizacion("S\u00ed", 5m));
                PrepararComboCotizacion(ddlCotParam4, lblCotParam4, "Revisi\u00f3n documental",
                    OpcionCotizacion("No", 0m),
                    OpcionCotizacion("S\u00ed", 5m));
                PrepararTextoCotizacion(txtCotParam5, lblCotParam5, "Depreciaciones", limpiarValores ? "0" : txtCotParam5.Text);
                PrepararTextoCotizacion(txtCotParam6, lblCotParam6, "Aval\u00faos", limpiarValores ? "0" : txtCotParam6.Text);
                PrepararTextoCotizacion(txtCotParam7, lblCotParam7, "Horas an\u00e1lisis", limpiarValores ? "0" : txtCotParam7.Text);
                CalcularCotizacionVariableSeleccionada();
                return true;
            }

            if (ServicioEs(nombre, "ACTUALIZACION", "RUC"))
            {
                pnlCotizacionParametros.Visible = false;
                txtDetalle.Text = "Realizamos el tr\u00e1mite de actualizaci\u00f3n de informaci\u00f3n en el Registro \u00danico de Contribuyentes (RUC) ante el SRI, seg\u00fan los cambios proporcionados por el cliente.";
                txtDetalle.ReadOnly = true;
                CalcularCotizacionVariableSeleccionada();
                return true;
            }

            if (ServicioEs(nombre, "IGUALACION", "CONTABLE"))
            {
                pnlCotizacionParametros.Visible = true;
                pnlCotizacionParametros.CssClass = "";
                lblCotizacionParametrosTitulo.Visible = false;
                
                PrepararComboCotizacion(ddlCotParam1, lblCotParam1, "Subservicios",
                    OpcionCotizacion("ACTUALIZACION RUC", 0m),
                    OpcionCotizacion("ANEXO RELACION DEPENDENCIA", 0m),
                    OpcionCotizacion("ANEXO TRANSACCIONAL SIMPLIFICADO", 0m),
                    OpcionCotizacion("REPORTE DE BENEFICIARIOS FINALES Y DE COMPOSICION SOCIETARIA REBEFICS ANUAL", 0m),
                    OpcionCotizacion("DECLARACIÓN DE RETENCIONES EN LA FUENTE", 0m),
                    OpcionCotizacion("ANEXO DE DIVIDENDOS, UTILIDADES O BENEFICIOS – ADI", 0m),
                    OpcionCotizacion("PATENTE Y DE 1.5 X MIL SOBRE LOS ACTIVOS TOTALES EN QUITO.", 0m));
                
                ddlCotParam1.AutoPostBack = false;

                string jsIgualacion = @"
                    var srvContainer = document.querySelector('.sales-service-config');
                    var ddlParam1 = document.querySelector(""[id$='ddlCotParam1']"");
                    var condPanel = document.querySelector(""[id$='pnlCondicionesPago']"");
                    
                    if (srvContainer && ddlParam1 && condPanel) {
                        var param1Wrapper = ddlParam1.closest('.form-item');
                        if (param1Wrapper) {
                            srvContainer.appendChild(param1Wrapper);
                        }
                        srvContainer.appendChild(condPanel);
                        
                        // Use standard CSS Grid for 4 columns
                        srvContainer.style.display = 'grid';
                        srvContainer.style.gridTemplateColumns = '22% 28% 28% 18%';
                        srvContainer.style.gap = '15px';
                        srvContainer.style.alignItems = 'start';
                        
                        if(condPanel.classList.contains('mt-3')) condPanel.classList.remove('mt-3');
                        if(param1Wrapper) param1Wrapper.style.marginTop = '0';
                        
                        var pnlCotParam = document.querySelector(""[id$='pnlCotizacionParametros']"");
                        if (pnlCotParam) pnlCotParam.style.display = 'none';
                    }
                ";
                ScriptManager.RegisterStartupScript(this, GetType(), "IgualacionLayoutJS", jsIgualacion, true);

                CalcularCotizacionVariableSeleccionada();
                return true;
            }

            if (ServicioEs(nombre, "NEGOCIACION", "NOTAS", "CREDITO"))
            {
                pnlCotizacionParametros.Visible = true;
                PrepararTextoCotizacion(txtCotParam1, lblCotParam1, "Valor nota de cr\u00e9dito", limpiarValores ? "0" : txtCotParam1.Text);
                CalcularCotizacionVariableSeleccionada();
                return true;
            }

            return false;
        }

        decimal ValorCombo(DropDownList combo)
        {
            return v.validaNum(combo.SelectedValue);
        }

        decimal TarifaNotaCredito(decimal monto)
        {
            if (monto <= 0m)
                return 0m;
            if (monto <= 5000m)
                return 50m;
            if (monto <= 10000m)
                return 100m;
            if (monto <= 20000m)
                return 150m;
            if (monto <= 30000m)
                return 200m;
            if (monto <= 40000m)
                return 250m;
            return 300m;
        }

        decimal MovimientosAnexoPatrimonial()
        {
            return (v.validaNum(txtCotParam1.Text) * 4m)
                + (v.validaNum(txtCotParam2.Text) * 6m)
                + (v.validaNum(txtCotParam3.Text) * 6m)
                + (v.validaNum(txtCotParam4.Text) * 3m)
                + (v.validaNum(txtCotParam5.Text) * 4m)
                + (v.validaNum(txtCotParam6.Text) * 4m)
                + (v.validaNum(txtCotParam7.Text) * 8m)
                + (v.validaNum(txtCotParam8.Text) * 4m)
                + (v.validaNum(txtCotParam9.Text) * 10m);
        }

        decimal TarifaAnexoPatrimonial(decimal movimientos)
        {
            decimal calculado = movimientos * 0.8m;
            if (calculado < 60m)
                return 60m;
            return calculado;
        }

        void CalcularCotizacionVariableSeleccionada()
        {
            Datos.GTSERVICIOS servicio = ServicioSeleccionadoCotizacion();
            if (servicio == null)
                return;

            string nombre = NormalizarTextoCotizacion(servicio.descripcion);
            decimal precio = 0m;

            if (ServicioEs(nombre, "FIRMA", "ELECTRONICA"))
                precio = ValorCombo(ddlCotParam1);
            else if (nombre == "PAQUETE DE FACTURACION")
            {
                if (ObtenerPlanesProveedorFacturacion().Length > 0)
                    AplicarPlanFacturacionElectronica(false);
                else
                    calculoTotal();
                return;
            }
            else if (nombre == "FACTURACION ELECTRONICA")
            {
                calculoTotal();
                return;
            }
            else if (ServicioEs(nombre, "FACTURACION", "PREIMPRESA"))
                precio = v.validaNum(txtCotParam1.Text);
            else if (ServicioEs(nombre, "CAPACITACION"))
                precio = ValorCombo(ddlCotParam1);
            else if (ServicioEs(nombre, "ASESORIA", "CONTABLE") || (ServicioEs(nombre, "CONTABILIDAD") && !ServicioEs(nombre, "EXTERNA") && !ServicioEs(nombre, "RELACIONADOS")))
                precio = 0m;
            else if (ServicioEs(nombre, "CONTABILIDAD", "EXTERNA") || ServicioEs(nombre, "SERVICIOS", "RELACIONADOS"))
                precio = v.validaNum(txtCotParam1.Text) * v.validaNum(txtCotParam2.Text);
            else if (ServicioEs(nombre, "ASISTENCIA", "LEGAL"))
                precio = v.validaNum(txtCotParam1.Text) * ValorCombo(ddlCotParam2);
            else if (ServicioEs(nombre, "ASESORIA", "MUNICIPAL") || ServicioEs(nombre, "ASESORIA", "LABORAL"))
                precio = 0m;
            else if (ServicioEs(nombre, "ASESORIA"))
                precio = ValorCombo(ddlCotParam1) * v.validaNum(txtCotParam2.Text);
            else if (ServicioEs(nombre, "ANEXO", "GASTOS", "PERSONALES"))
                precio = ValorCombo(ddlCotParam1) + ValorCombo(ddlCotParam2);
            else if (ServicioEs(nombre, "ANEXO", "PATRIMONIAL"))
            {
                decimal movimientos = MovimientosAnexoPatrimonial();
                txtCotParam10.Text = movimientos.ToString("0.##");
                precio = TarifaAnexoPatrimonial(movimientos);
            }
            else if (ServicioEs(nombre, "ANEXO", "RELACION", "DEPENDENCIA"))
            {
                int empleados = Math.Max(1, v.validaNumInt(txtCotParam1.Text));
                precio = 20m + ((empleados - 1) * 10m);
            }
            else if (ServicioEs(nombre, "LEGALIZACION", "DECIMOS"))
                precio = Math.Max(20m, v.validaNum(txtCotParam1.Text) * 10m);
            else if (ServicioEs(nombre, "DECLARACION", "HERENCIAS"))
            {
                decimal precioActual = v.validaNum(txtValorSolicitar.Text);
                precio = precioActual < 60m ? 60m : precioActual;
            }
            else if (ServicioEs(nombre, "DECLARACION", "IVA"))
            {
                int movimientos = Math.Max(0, v.validaNumInt(txtCotParam2.Text));
                precio = TarifaDeclaracionIva(movimientos);
            }
            else if (ServicioEs(nombre, "DECLARACION", "RENTA"))
                precio = ValorCombo(ddlCotParam1) + ValorCombo(ddlCotParam2) + ValorCombo(ddlCotParam3) + ValorCombo(ddlCotParam4)
                    + (v.validaNum(txtCotParam5.Text) * 5m) + (v.validaNum(txtCotParam6.Text) * 3m) + (v.validaNum(txtCotParam7.Text) * 10m);
            else if (ServicioEs(nombre, "ACTUALIZACION", "RUC"))
                precio = 30m;
            else if (ServicioEs(nombre, "NEGOCIACION", "NOTAS", "CREDITO"))
                precio = TarifaNotaCredito(v.validaNum(txtCotParam1.Text));

            txtValorSolicitar.Text = FormatoCotizacion(precio);
            calculoTotal();
        }

        void ActualizarDetalleServicioElectronicoSeleccionado()
        {
            Datos.GTSERVICIOS servicio = ServicioSeleccionadoCotizacion();
            if (servicio == null)
                return;

            string nombre = NormalizarTextoCotizacion(servicio.descripcion);
            if (!ServicioEs(nombre, "FIRMA", "ELECTRONICA"))
                return;

            string duracion = ddlCotParam1.SelectedItem == null
                ? string.Empty
                : ddlCotParam1.SelectedItem.Text.Trim();
            string tipoDocumento = ddlCotParam2.SelectedItem == null
                ? string.Empty
                : ddlCotParam2.SelectedItem.Text.Trim().ToLowerInvariant();

            txtDetalle.Text = "Firma electrónica con vigencia de " + duracion
                + (string.IsNullOrEmpty(tipoDocumento) ? "." : " para " + tipoDocumento + ".");
            txtDetalle.ReadOnly = false;
        }

        protected void cotizacionParametro_Changed(object sender, EventArgs e)
        {
            Datos.GTSERVICIOS servicio = ServicioSeleccionadoCotizacion();
            if (servicio == null)
                return;
            CalcularCotizacionVariableSeleccionada();
            ActualizarDetalleServicioElectronicoSeleccionado();
        }
        void cargaOrdenes()
        {
            Clases.sqlMetodos sql = new Clases.sqlMetodos();
            string consulta = "SELECT GTORDENES.sec,VENDEDOR.nombre AS ASESOR, GTPUNTOVENTAPARAM.descripcion AS AGENCIA, GTORDENES.apellidoPaterno, GTORDENES.apellidoMaterno,  GTORDENES.Nombre1, GTORDENES.Nombre2, GTORDENES.fecha,"
                         + " GTSERVICIOS.descripcion AS Servicio, GTORDENES.periodos, GTORDENES.valor, GTORDENES.estado, GTORDENES.obs, GTORDENES.fechaObs, GTORDENES.horaObs, GTORDENES.Obs2, GTORDENES.cargadoSRI,"
                         + " GTORDENES.fechaCarga, GTORDENES.pagoRealizado, Usuario.usu_nombre,GTORDENES.idCliente as idCliente"
                         + " FROM GTORDENES INNER JOIN"
                         + " GTPUNTOVENTAPARAM ON GTORDENES.idAgencia = GTPUNTOVENTAPARAM.idPuntoVenta  LEFT OUTER JOIN"
                         + " VENDEDOR ON GTORDENES.idAsesor = VENDEDOR.sec INNER JOIN"
                         + " GTSERVICIOS ON GTORDENES.idServicio = GTSERVICIOS.idServicio LEFT OUTER JOIN"
                         + " Usuario ON GTORDENES.idAsignado = Usuario.usu_secuencial where GTORDENES.idVenta IS NULL and GTORDENES.idCliente is not NULL";
            rdgOrdenes.DataSource = sql.EjecutarConsulta(consulta, null);
            rdgOrdenes.DataBind();

        }

        void cargarPeriodicidadServ()
        {
            Clases.sqlMetodos sql = new Clases.sqlMetodos();
            try
            {
                string query = "select sec, (SELECT descripcion FROM GTIVAPERIODICIDAD where GTIVAPERIODICIDAD.idPeriodicidad = GTCLIENTEPERIODSERV.idPeriodicidad) as Periodicidad,(SELECT descripcion FROM GTSERVICIOTIPO where GTSERVICIOTIPO.idTipoServicio = GTCLIENTEPERIODSERV.idServicioTipo) as ServicioTipo,(SELECT descripcion FROM GTSERVICIOS where GTSERVICIOS.idServicio = GTCLIENTEPERIODSERV.idServicio) as Servicio, (SELECT linea FROM GTSERVICIOS where GTSERVICIOS.idServicio = GTCLIENTEPERIODSERV.idServicio) as LineaServicio, idServicio from GTCLIENTEPERIODSERV where idCliente = " + lblIdCliente.Text + " and estado = 'true'";
                DataTable dt = sql.EjecutarConsulta(query, null).Tables[0];
                
                ddlServiciosPeriodicos.Items.Clear();
                ddlServiciosPeriodicos.Items.Add(new ListItem("Seleccione servicio periódico", ""));
                
                foreach (DataRow row in dt.Rows)
                {
                    string texto = row["Servicio"].ToString() + " - " + row["Periodicidad"].ToString();
                    string valor = row["LineaServicio"].ToString() + "|" + row["idServicio"].ToString();
                    ddlServiciosPeriodicos.Items.Add(new ListItem(texto, valor));
                }
            }
            catch
            {
            }
            ddlPeriodicidad.SelectedIndex = 0;
        }

        protected void ddlServiciosPeriodicos_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (EsModoDevoluciones()) return;
            if (!string.IsNullOrEmpty(ddlServiciosPeriodicos.SelectedValue))
            {
                string[] partes = ddlServiciosPeriodicos.SelectedValue.Split('|');
                if (partes.Length == 2)
                {
                    string idServicioTipo = partes[0];
                    string idServicio = partes[1];

                    if (ddlServicioLinea.Items.FindByValue(idServicioTipo) != null)
                    {
                        ddlServicioLinea.SelectedValue = idServicioTipo;
                        ddlServicio_SelectedIndexChanged(null, null);
                        
                        if (ddlServicios.Items.FindByValue(idServicio) != null)
                        {
                            ddlServicios.SelectedValue = idServicio;
                            cbxServicios_SelectedIndexChanged(null, null);
                        }
                    }
                }
            }
        }

        void cargaEjecutivo()
        {
            sqlMetodos sql = new sqlMetodos();
            DataTable dt;
            dt = global::AspxMvc.Clases.AccesoAdministrador.UsuariosActivos(5, 8);
            ddlEjecutivoCuenta.DataTextField = "usu_nombre";
            ddlEjecutivoCuenta.DataValueField = "usu_secuencial";
            ddlEjecutivoCuenta.DataSource = dt;
            ddlEjecutivoCuenta.DataBind();
            ddlEjecutivoCuenta.Items.Insert(0, "Seleccione un ejecutivo");
        }
        void cargaFechaDeclaracionSRI()
        {
            try
            {
                int idCli = v.validaNumInt(lblIdCliente.Text);
                if (idCli <= 0)
                {
                    if (txtFechaDeclaracionSRI != null) txtFechaDeclaracionSRI.Text = "";
                    if (txtFechaDeclaracionMunicipio != null) txtFechaDeclaracionMunicipio.Text = "";
                    return;
                }
                var cli = db.CLIENTES.FirstOrDefault(a => a.codCliente == idCli);
                if (cli == null)
                    return;

                string txtNIdentNat = (cli.numeroIdentificacion ?? "").Trim();
                string num = "";

                if (!string.IsNullOrWhiteSpace(cli.fechaDeclaracionSRI))
                {
                    num = cli.fechaDeclaracionSRI.Trim();
                }
                else if (txtNIdentNat.Length >= 9)
                {
                    string f = txtNIdentNat.Substring(8, 1);
                    var gt = db.GTFECHADECLARACIONSRI.FirstOrDefault(a => a.digitoVerificador == f);
                    if (gt != null) num = gt.resultado;
                }

                if (txtFechaDeclaracionSRI != null) txtFechaDeclaracionSRI.Text = num;

                string numMun = "";
                if (!string.IsNullOrWhiteSpace(cli.fechaDeclaracionMun))
                {
                    numMun = cli.fechaDeclaracionMun.Trim();
                }
                else if (txtNIdentNat.Length >= 10)
                {
                    string fMun = txtNIdentNat.Substring(9, 1);
                    var gtMun = db.GTFECHADECLARACIONSRI.FirstOrDefault(a => a.digitoVerificador == fMun);
                    if (gtMun != null) numMun = gtMun.resultado;
                }

                if (txtFechaDeclaracionMunicipio != null) txtFechaDeclaracionMunicipio.Text = numMun;

                if (txtFechaVenta.SelectedDate == null || string.IsNullOrEmpty(num))
                    return;
                DateTime fechaBase = txtFechaVenta.SelectedDate.Value;
                int diaDec = v.validaNumInt(num);
                if (diaDec > 0)
                {
                    int diasEnMes = DateTime.DaysInMonth(fechaBase.Year, fechaBase.Month);
                    int diaFinal = Math.Min(diaDec, diasEnMes);
                    DateTime fecha = new DateTime(fechaBase.Year, fechaBase.Month, diaFinal);
                    txtFechaEntrega.SelectedDate = fecha;
                }
            }
            catch
            {

            }

        }
        void cargaTipoPeriodo()
        {
            ddlMesInicio.DataSource = db.GTPERIODICIDADTIPO.ToList();
            ddlMesInicio.DataTextField = "descripcion";
            ddlMesInicio.DataValueField = "idPeriodoTipo";
            ddlMesInicio.DataBind();
            ddlMesInicio.Items.Insert(0, "Seleccione mes");

            ddlMesFinal.DataSource = db.GTPERIODICIDADTIPO.ToList();
            ddlMesFinal.DataTextField = "descripcion";
            ddlMesFinal.DataValueField = "idPeriodoTipo";
            ddlMesFinal.DataBind();
            ddlMesFinal.Items.Insert(0, "Seleccione mes");
        }
        void cargaRequisitos()
        {
            using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                try
                {
                    string idServ = ddlServicios.SelectedValue;
                    chkRequisitos.DataSource = db.GTDEVOLUCIONREQPARAM.Where(a => a.estado == true).ToList().OrderBy(b => b.descripcion); //&& a.idDevReq.Contains(idServ)
                    chkRequisitos.DataTextField = "descripcion";
                    chkRequisitos.DataValueField = "idDevolucionRequisitos";
                    chkRequisitos.DataBind();
                    foreach (ListItem requisito in chkRequisitos.Items)
                        requisito.Text = requisitoLista.ConInicialMayuscula(requisito.Text);
                }
                catch (Exception ex)
                {
                    string error = ex.Message;
                }

            }
        }

        void cargaPeriodicidad()
        {
            try
            {
                Clases.sqlMetodos sql = new Clases.sqlMetodos();

                ddlPeriodicidad.DataSource = sql.EjecutarConsulta("select * from GTIVAPERIODICIDAD", null).Tables[0];// db.GTIVAPERIODICIDAD.Where(a => a.tipo.Contains("ivaPer")).ToList();
                ddlPeriodicidad.DataTextField = "descripcion";
                ddlPeriodicidad.DataValueField = "idPeriodicidad";
                ddlPeriodicidad.DataBind();
            }
            catch
            {

            }
        }

        void cargaCondiciones()
        {
            ddlCondiciones.DataTextField = "descripcion";
            ddlCondiciones.DataValueField = "idCondicion";
            ddlCondiciones.DataSource = db.GTCONDICIONES.Where(a => a.estado == true && (a.IdCondicion == 1 || a.IdCondicion == 2 || a.IdCondicion == 3)).OrderBy(a => a.IdCondicion).ToList();
            ddlCondiciones.DataBind();
            if (ddlCondiciones.Items.FindByValue(CondicionContado) != null)
                ddlCondiciones.SelectedValue = CondicionContado;
            AplicarCondicionPago(v.validaNum(lblTotal.Text));
        }
        void cargaIva()
        {

            ddlIva.DataTextField = "descripcion";
            ddlIva.DataValueField = "valor";
            ddlIva.DataSource = db.PORCENTAJEIVA.Where(a => a.estadoTributario == "A").ToList();
            ddlIva.DataBind();
            if (ddlIva.Items.FindByValue("15") != null)
                ddlIva.SelectedValue = "15";
        }
        void numProceso(int? anio = null, int? mes = null)
        {
            lblNumProceso.Text = obtenerProceso(anio, mes);
        }

        void asegurarProceso()
        {
            lblNumProceso.Text = (lblNumProceso.Text ?? "").Trim();
            if (lblNumProceso.Text == "")
                numProceso();
        }

        string obtenerProceso(int? anio = null, int? mes = null)
        {
            int anioProceso = anio ?? v.validaNumInt(txtAnioInicio.Text);
            if (anioProceso <= 0 && txtFechaVenta.SelectedDate != null)
                anioProceso = txtFechaVenta.SelectedDate.Value.Year;
            if (anioProceso <= 0)
                return "";

            string numProc;
            Clases.sqlMetodos sql = new Clases.sqlMetodos();
            try
            {
                numProc = sql.EjecutarConsulta("select max(numproceso) from gtnumproceso where anio = " + anioProceso, null).Tables[0].Rows[0][0].ToString();
                if (v.validaNumInt(numProc) == 0)
                    numProc = "1";
                else
                    numProc = (v.validaNumInt(numProc) + 1).ToString();
            }
            catch
            {
                numProc = "1";
            }

            int resultado = sql.EjecutarComando("insert into gtnumproceso (numproceso, anio) values (" + numProc + "," + anioProceso + ")", null);
            if (resultado == -1)
            {
                if (contProceso < 2)
                {
                    contProceso += 1;
                    return obtenerProceso(anioProceso, mes);
                }
            }
            else
            {
                contProceso = 0;
            }

            return anioProceso + "-" + numProc;
        }
        void cargaVendedor()
        {
            sqlMetodos sql = new sqlMetodos();
            DataTable dt;
            dt = global::AspxMvc.Clases.AccesoAdministrador.UsuariosActivos(2, 3, 6, 13);
            cbxVendedor2.DataTextField = "usu_nombre";
            cbxVendedor2.DataValueField = "usu_secuencial";
            cbxVendedor2.DataSource = dt;
            cbxVendedor2.DataBind();
            cbxVendedor2.Items.Insert(0, "Seleccione un vendedor");
        }
        public void cagarParametrosCliente(int idCli)
        {
            try
            {
                Datos.CLIENTES c = new Datos.CLIENTES();
                c = db.CLIENTES.Single(a => a.codCliente == idCli);
                try
                {
                    ddlPeriodicidad.SelectedValue = c.periodicidad.ToString();
                }
                catch
                {

                }
                try
                {
                    ddlEjecutivoCuenta.SelectedValue = c.idEjecutivoCuenta.ToString();
                }
                catch
                {

                }
                Datos.Usuario ve;
                ve = db.Usuario.Single(a => a.usu_secuencial == c.idVendedor);
                lblVendedor.Text = ve.usu_nombre;
                lblIdVendedor.Text = c.idVendedor.ToString();
                ve = db.Usuario.Single(a => a.usu_secuencial == c.idEjecutivoCuenta);
                lblEjecutivoCuenta.Text = ve.usu_nombre;
                lblIdEjecutivoCuenta.Text = c.idEjecutivoCuenta.ToString();
                ActualizarResumenCliente();
                cargaFechaDeclaracionSRI();
            }
            catch
            {

            }
        }

        void ActualizarResumenCliente()
        {
        }
        void cargaTipoServicio()
        {
            using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                IQueryable<Datos.GTSERVICIOSLINEA> lineas = db.GTSERVICIOSLINEA;

                ddlServicioLinea.DataSource = lineas.OrderBy(x => x.descripcion).ToList();
                ddlServicioLinea.DataTextField = "descripcion";
                ddlServicioLinea.DataValueField = "idLinea";
                ddlServicioLinea.DataBind();
                ddlServicioLinea.Items.Insert(0, "Seleccione un tipo");
            }
        }
        protected void Button1_Click(object sender, EventArgs e)
        {
            if (v.validaNumInt(lblIdVenta.Text) != 0)
            {
                Clases.sqlMetodos sql = new Clases.sqlMetodos();
                sql.EjecutarComando("update GTCLIENTESSERVICIOS SET estadoAprobado = 'APROBADO' WHERE SEC = " + lblIdVenta.Text + "", null);
                if (v.validaNumInt(lblIdOrden.Text) > 0)
                {
                    sql.EjecutarComando("update GTORDENES SET idVenta = " + lblIdVenta.Text + " WHERE SEC = " + lblIdOrden.Text + "", null);
                }
                limpiar();
                txtNombreC.Entries.Clear();
                lblIdCliente.Text = "";
            }
        }
        bool ServicioActualRequiereContrato()
        {
            return !EsModoCotizacion()
                && ddlServicios.SelectedItem != null
                && !ContratoServicios.EstaTemporalmenteDesactivado(
                    ddlServicioLinea.SelectedValue,
                    ddlServicios.SelectedItem.Text)
                && ContratoServicios.RequiereContrato(ddlServicios.SelectedItem.Text);
        }

        void ConfigurarContratoServicio(bool permitirEdicion, int idVenta)
        {
            bool requiereContrato = ServicioActualRequiereContrato();
            pnlContratoRequerido.Visible = requiereContrato && !ContratoServicios.OcultarInterfazContrato(ddlServicios.SelectedItem.Text);
            if (!requiereContrato)
                return;

            pnlRequisitos.Visible = !EsSolicitudPreanalisisReclamo()
                && (!ContratoServicios.OcultarInterfazContrato(ddlServicios.SelectedItem.Text) || rdgRequisitos.Items.Count > 0);

            bool ventaDesdeCotizacion = ObtenerCotizacionOrigenId() > 0;
            EstadoContratoServicio estado = ventaDesdeCotizacion
                ? new EstadoContratoServicio()
                : ContratoServicioStore.Obtener(idVenta);
            rblContratoFirmado.SelectedValue = estado.Firmado ? "SI" : "NO";
            rblContratoFirmado.Enabled = permitirEdicion;
            string parametros = idVenta > 0
                ? "venta=" + idVenta
                : "cliente=" + v.validaNumInt(lblIdCliente.Text) + "&servicio=" + HttpUtility.UrlEncode(ddlServicios.SelectedItem.Text);
            lnkDescargarFormatoContrato.NavigateUrl = ResolveUrl("~/GestionTributaria/ContratoFormato.ashx?" + parametros);
            lblEstadoContrato.Text = estado.Firmado
                ? "Contrato firmado y cargado. El servicio está habilitado para Análisis."
                : "Falta el contrato firmado. El servicio no pasará a Análisis hasta confirmarlo desde la edición.";
        }

        private const string PrefijoArchivoDocumentoDevolucion = "docDevArchivo_";
        private const string PrefijoTipoDocumentoDevolucion = "docDevTipo_";

        private List<KeyValuePair<string, System.Web.HttpPostedFile>> ObtenerArchivosDevolucionPendientes()
        {
            var lista = new List<KeyValuePair<string, System.Web.HttpPostedFile>>();
            if (Request == null || Request.Files == null)
                return lista;

            foreach (string key in Request.Files.AllKeys)
            {
                if (string.IsNullOrEmpty(key) || !key.StartsWith(PrefijoArchivoDocumentoDevolucion, StringComparison.OrdinalIgnoreCase))
                    continue;

                System.Web.HttpPostedFile archivo = Request.Files[key];
                if (archivo == null || archivo.ContentLength <= 0 || string.IsNullOrWhiteSpace(archivo.FileName))
                    continue;

                string sufijo = key.Substring(PrefijoArchivoDocumentoDevolucion.Length);
                string tipo = Request.Form[PrefijoTipoDocumentoDevolucion + sufijo];
                if (string.IsNullOrWhiteSpace(tipo))
                    tipo = ddlTipoDocumentoDevolucion.SelectedValue;

                lista.Add(new KeyValuePair<string, System.Web.HttpPostedFile>(tipo, archivo));
            }
            return lista;
        }

        private void ExigirDocumentosObligatoriosRenta(int ventaId, IEnumerable<string> tiposPendientes = null)
        {
            int idCli = ObtenerClienteIdActualFormulario();
            int idUsuario = Session != null && Session["userId"] != null ? v.validaNumInt(Session["userId"].ToString()) : 0;
            bool negociacionActiva = chkNegociacionConNumeros != null && chkNegociacionConNumeros.Checked;

            if (negociacionActiva && fuAutorizacionFirmada != null && fuAutorizacionFirmada.HasFile && idCli > 0)
            {
                GestionTributaria.VentaDevolucionArchivoValidator.ValidarTamanoArchivo(fuAutorizacionFirmada.PostedFile);
                int idServicio = ddlServicios != null ? v.validaNumInt(ddlServicios.SelectedValue) : 0;
                byte[] bytesAuth = fuAutorizacionFirmada.FileBytes;
                string nombreAuth = fuAutorizacionFirmada.FileName;
                var resAuth = GestionTributaria.AutorizacionNegociacionFirmadaService.GuardarAutorizacionFirmada(
                    idCli, ventaId, idServicio, idUsuario, nombreAuth, bytesAuth, AutorizacionFirmadaAtencionId);
                AutorizacionFirmadaAtencionId = resAuth.AtencionId;
                AutorizacionFirmadaClienteId = resAuth.ClienteId;
                if (ventaId > 0)
                    SincronizarCartaAutorizacionNegociacionConExpediente(ventaId, idCli, idUsuario, nombreAuth, bytesAuth);
            }
            else if (negociacionActiva && ventaId > 0 && idCli > 0)
            {
                SincronizarCartaAutorizacionNegociacionConExpediente(ventaId, idCli, idUsuario);
            }

            var tipos = new HashSet<string>(tiposPendientes ?? Enumerable.Empty<string>(), StringComparer.OrdinalIgnoreCase);
            if (ventaId > 0)
            {
                DataTable documentos = GestionTributaria.DevolucionDocumentalService.ObtenerDocumentosPorVenta(ventaId);
                tipos.UnionWith(documentos.Rows.Cast<DataRow>().Select(fila => Convert.ToString(fila["TipoDocumento"])));
            }

            var faltantes = new List<string>();
            if (!tipos.Contains("CEDULA_PAPELETA")) faltantes.Add("Cédula de identidad");
            if (!tipos.Contains("F701")) faltantes.Add("Formulario 701");
            if (negociacionActiva)
            {
                bool tieneCarta = tipos.Contains("CARTA_AUTORIZACION");
                if (!tieneCarta && idCli > 0)
                {
                    var respaldo = GestionTributaria.AutorizacionNegociacionFirmadaService.ObtenerRespaldoParaClienteVenta(
                        idCli, ventaId, AutorizacionFirmadaAtencionId);
                    tieneCarta = respaldo != null;
                }
                if (!tieneCarta)
                    faltantes.Add("Carta de Autorización");
            }
            if (faltantes.Count > 0)
                throw new InvalidOperationException("Adjunte los documentos obligatorios (" + string.Join(", ", faltantes) + ") antes de registrar la venta.");
        }

        List<string> GuardarDocumentoDevolucionSiExiste(int ventaId)
        {
            var mensajes = new List<string>();
            int idCli = ObtenerClienteIdActualFormulario();
            int idUser = Session != null && Session["userId"] != null ? Convert.ToInt32(Session["userId"]) : 0;
            if (chkNegociacionConNumeros != null && chkNegociacionConNumeros.Checked && idCli > 0)
            {
                try
                {
                    if (fuAutorizacionFirmada != null && fuAutorizacionFirmada.HasFile)
                    {
                        int idServicio = ddlServicios != null ? v.validaNumInt(ddlServicios.SelectedValue) : 0;
                        byte[] bytesAuth = fuAutorizacionFirmada.FileBytes;
                        string nombreAuth = fuAutorizacionFirmada.FileName;
                        var resAuth = GestionTributaria.AutorizacionNegociacionFirmadaService.GuardarAutorizacionFirmada(
                            idCli, ventaId, idServicio, idUser, nombreAuth, bytesAuth, AutorizacionFirmadaAtencionId);
                        AutorizacionFirmadaAtencionId = resAuth.AtencionId;
                        AutorizacionFirmadaClienteId = resAuth.ClienteId;
                        SincronizarCartaAutorizacionNegociacionConExpediente(ventaId, idCli, idUser, nombreAuth, bytesAuth);
                    }
                    else
                    {
                        SincronizarCartaAutorizacionNegociacionConExpediente(ventaId, idCli, idUser);
                    }
                }
                catch (Exception exAuth)
                {
                    mensajes.Add(exAuth.Message);
                }
            }

            var archivos = ObtenerArchivosDevolucionPendientes();
            if (archivos.Count == 0)
                return mensajes;

            try
            {
                int ordenDevId = GestionTributaria.DevolucionDocumentalService.ObtenerOrdenIdPorVenta(ventaId);
                if (ordenDevId <= 0)
                    throw new InvalidOperationException("No se guardaron los documentos porque no se encontró la orden de devolución de la venta " + ventaId + ".");

                ProcesarArchivosDevolucion(archivos, ordenDevId, idUser, mensajes);

                if (lblMensajeDocDevolucion != null)
                    lblMensajeDocDevolucion.Text = string.Join("<br/>", mensajes.Select(HttpUtility.HtmlEncode));
            }
            catch (Exception exDoc)
            {
                mensajes.Add(exDoc.Message);
                if (lblMensajeDocDevolucion != null)
                    lblMensajeDocDevolucion.Text = HttpUtility.HtmlEncode(exDoc.Message);
            }
            return mensajes;
        }

        protected void btnSubirDocumentoDevolucion_Click(object sender, EventArgs e)
        {
            int idVenta = v.validaNumInt(lblIdVenta.Text);
            if (idVenta <= 0)
            {
                if (lblMensajeDocDevolucion != null)
                    lblMensajeDocDevolucion.Text = "Los documentos est\u00e1n listos en la lista inferior y se guardar\u00e1n autom\u00e1ticamente en el expediente al registrar la venta.";
                return;
            }

            var archivos = ObtenerArchivosDevolucionPendientes();
            if (archivos.Count == 0)
            {
                if (lblMensajeDocDevolucion != null)
                    lblMensajeDocDevolucion.Text = "Agregue al menos un documento PDF antes de guardar.";
                return;
            }

            try
            {
                int ordenId = GestionTributaria.DevolucionDocumentalService.ObtenerOrdenIdPorVenta(idVenta);
                if (ordenId <= 0)
                {
                    if (lblMensajeDocDevolucion != null)
                        lblMensajeDocDevolucion.Text = "No se encontró una orden de devolución asociada a esta venta.";
                    return;
                }

                int idUser = Session["userId"] != null ? Convert.ToInt32(Session["userId"]) : 0;
                var mensajes = new List<string>();
                ProcesarArchivosDevolucion(archivos, ordenId, idUser, mensajes);

                if (lblMensajeDocDevolucion != null)
                    lblMensajeDocDevolucion.Text = string.Join("<br/>", mensajes.Select(HttpUtility.HtmlEncode));
                CargarExpedienteDevolucion(idVenta);
            }
            catch (Exception exDoc)
            {
                if (lblMensajeDocDevolucion != null)
                    lblMensajeDocDevolucion.Text = HttpUtility.HtmlEncode(exDoc.Message);
            }
        }

        private void ProcesarArchivosDevolucion(List<KeyValuePair<string, System.Web.HttpPostedFile>> archivos, int ordenId, int idUser, List<string> mensajes)
        {
            string tipoPredeterminado = ddlTipoDocumentoDevolucion.SelectedValue;
            var tiposUsados = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            foreach (var item in archivos)
            {
                string tipo = item.Key;
                System.Web.HttpPostedFile archivo = item.Value;
                if (GestionTributaria.VentaDevolucionArchivoValidator.SuperaLimite(archivo))
                {
                    mensajes.Add("No se cargó " + archivo.FileName + ": " + GestionTributaria.VentaDevolucionArchivoValidator.MensajeArchivoDemasiadoGrande);
                    continue;
                }
                tipo = (tipo ?? string.Empty).Trim().ToUpperInvariant();
                if (tipo.Length == 0)
                    tipo = tipoPredeterminado;

                if (!tiposUsados.Add(tipo))
                {
                    mensajes.Add("No se cargó " + archivo.FileName + ": ya hay otro archivo con el mismo tipo en esta selección.");
                    continue;
                }

                try
                {
                    GestionTributaria.DevolucionDocumentalService.SubirDocumento(ordenId, tipo,
                        archivo.FileName, LeerContenidoArchivo(archivo), idUser);
                    mensajes.Add("Documento cargado: " + archivo.FileName);
                }
                catch (Exception exDoc)
                {
                    mensajes.Add(archivo.FileName + ": " + exDoc.Message);
                }
            }
        }
        private void CargarExpedienteDevolucionSiAplica()
        {
            try
            {
                bool muestraExpediente = EsServicioRentaSeleccionado() && !EsSolicitudPreanalisisRenta();
                if (pnlDocumentosDevolucion != null) pnlDocumentosDevolucion.Visible = muestraExpediente;
                int idVenta = ObtenerVentaIdActivaContrato();
                if (btnSubirDocumentoDevolucion != null)
                    btnSubirDocumentoDevolucion.Visible = muestraExpediente && idVenta > 0 && !EsModoVentaDefinitivaDevolucion();
                ActualizarVisibilidadContenedorDocumentalUnificado();
                if (!muestraExpediente) return;

                if (idVenta > 0)
                {
                    CargarExpedienteDevolucion(idVenta);
                }
            }
            catch
            {
            }
        }

        private void CargarExpedienteDevolucion(int ventaId)
        {
            try
            {
                if (gvDocumentosDevolucion != null && ventaId > 0)
                {
                    gvDocumentosDevolucion.DataSource = GestionTributaria.DevolucionDocumentalService.ObtenerDocumentosPorVenta(ventaId);
                    gvDocumentosDevolucion.DataBind();
                }
            }
            catch (Exception ex)
            {
                if (lblMensajeDocDevolucion != null)
                    lblMensajeDocDevolucion.Text = HttpUtility.HtmlEncode(ex.Message);
            }
        }

        protected string FormatearTipoDocumentoDevolucion(object tipo)
        {
            switch (Convert.ToString(tipo))
            {
                case "F701": return "Formulario 701";
                case "CARTA_AUTORIZACION": return "Carta de Autorización";
                case "CEDULA_PAPELETA": return "Cédula de identidad";
                case "CERT_BANCARIA": return "Certificación Bancaria";
                case "ANEXO_SUSTENTO": return "Anexo de Sustento";
                case "COMPROBANTE_SRI": return "Comprobante SRI";
                default: return Convert.ToString(tipo);
            }
        }

        protected void gvDocumentosDevolucion_RowCommand(object sender, GridViewCommandEventArgs e)
        {
            if (!string.Equals(e.CommandName, "QuitarDocumento", StringComparison.OrdinalIgnoreCase))
                return;

            int idVenta = v.validaNumInt(lblIdVenta.Text);
            int documentoId;
            if (idVenta <= 0 || !int.TryParse(Convert.ToString(e.CommandArgument), out documentoId) || documentoId <= 0)
            {
                if (lblMensajeDocDevolucion != null)
                    lblMensajeDocDevolucion.Text = "No se pudo identificar el documento a quitar.";
                return;
            }

            try
            {
                int ordenId = GestionTributaria.DevolucionDocumentalService.ObtenerOrdenIdPorVenta(idVenta);
                if (ordenId <= 0)
                    throw new InvalidOperationException("No se encontró una orden de devolución asociada a esta venta.");
                int idUser = Session["userId"] != null ? Convert.ToInt32(Session["userId"]) : 0;
                GestionTributaria.DevolucionDocumentalService.EliminarDocumento(documentoId, ordenId, idUser);
                if (lblMensajeDocDevolucion != null)
                    lblMensajeDocDevolucion.Text = "Documento quitado correctamente.";
            }
            catch (Exception ex)
            {
                if (lblMensajeDocDevolucion != null)
                    lblMensajeDocDevolucion.Text = HttpUtility.HtmlEncode(ex.Message);
            }
            CargarExpedienteDevolucion(idVenta);
        }

        private static byte[] LeerContenidoArchivo(System.Web.HttpPostedFile archivo)
        {
            if (archivo == null)
                return new byte[0];
            if (archivo.InputStream.CanSeek)
                archivo.InputStream.Position = 0;
            using (var memoria = new MemoryStream())
            {
                archivo.InputStream.CopyTo(memoria);
                return memoria.ToArray();
            }
        }

        void grabaRequisitos(int ventaId)
        {
            bool esPaquete = EsPaqueteFacturacionSeleccionado();
            using (var contexto = new Datos.DB_9AE444_facturacionAvEntities())
            using (var transaccion = contexto.Database.BeginTransaction())
            {
                if (EsServicioFacturacionSeleccionado())
                    GestionTributaria.VentaElectronicaDatosService.Guardar(contexto, ventaId, (int)Session["userId"],
                        datosElectronicos.Exportar(esPaquete));

                if (!esPaquete)
                {
                    if (ddlTipoRequisitosFirma.Visible)
                        GestionTributaria.VentaRevisionService.GuardarTipoFirma(contexto, ventaId, ddlTipoRequisitosFirma.SelectedValue);
                    if (rdgRequisitos.Visible && rdgRequisitos.Items.Count > 0)
                        GestionTributaria.VentaRevisionService.GuardarRequisitos(contexto, ventaId,
                            GestionTributaria.FormularioVentaCampos.CapturarRequisitos(rdgRequisitos), true);
                    contexto.SaveChanges();
                }
                var campos = CapturarConfiguracionServicio();
                if (campos.Count > 0)
                    GestionTributaria.VentaRevisionService.GuardarConfiguracion(contexto, ventaId, campos);
                transaccion.Commit();
            }
            if (!esPaquete && ServicioActualRequiereContrato())
                ContratoServicioStore.MarcarPendiente(ventaId);
        }

        private bool ValidarSeleccionRequisitos()
        {
            if (!pnlRequisitos.Visible) return true;
            foreach (GridDataItem fila in rdgRequisitos.Items)
            {
                var si = (RadioButton)fila.FindControl("rdgSI");
                var noAplica = (RadioButton)fila.FindControl("rdgNA");
                if (si.Checked || noAplica.Checked) continue;
                mostrarMensaje("POR FAVOR, DEBE SELECCIONAR LOS REQUISITOS");
                return false;
            }
            return true;
        }

        void cargaRequisitos(int ventaId)
        {
            if (!rdgRequisitos.Visible) return;
            var requisitos = GestionTributaria.VentaRevisionService.RequisitosGuardados(db, ventaId);
            bool esBorrador = Convert.ToInt32(ViewState["VentaIncompletaEditada"] ?? 0) == ventaId;
            GestionTributaria.FormularioVentaCampos.RestaurarRequisitos(rdgRequisitos, requisitos, !esBorrador);
        }

        private Dictionary<string, string> ConfiguracionVentaPorRestaurar;

        private Control[] PanelesConfiguracionServicio()
        {
            return new Control[] { pnlCotizacionParametros, pnlDeclaracionRenta, pnlDeclaracionIva,
                pnlRelacionDependencia, pnlAsesoriaUI, pnlAsesoriaContable, divValorSaldoFavorEstimado };
        }

        private Dictionary<string, string> CapturarConfiguracionServicio()
        {
            var campos = new Dictionary<string, string>();
            GestionTributaria.FormularioVentaCampos.CapturarConfiguracion(campos, PanelesConfiguracionServicio());
            return campos;
        }

        private void CargarComprobanteVenta(Datos.GTCLIENTESSERVICIOS venta)
        {
            ddlBancoPago.ClearSelection();
            txtBancoPago.Text = txtNumeroComprobante.Text = string.Empty;
            foreach (string dato in (venta.acuerdoPago ?? "").Split(new[] { " | " }, StringSplitOptions.RemoveEmptyEntries))
            {
                if (dato.StartsWith("Banco: ", StringComparison.OrdinalIgnoreCase))
                {
                    string banco = dato.Substring("Banco: ".Length);
                    if (!string.IsNullOrWhiteSpace(banco))
                    {
                        ddlBancoPago.SelectedValue = ddlBancoPago.Items.FindByValue(banco) != null ? banco : "OTRO";
                        if (ddlBancoPago.SelectedValue == "OTRO") txtBancoPago.Text = banco;
                    }
                }
                else if (dato.StartsWith("No. de Comprobante: ", StringComparison.OrdinalIgnoreCase))
                    txtNumeroComprobante.Text = dato.Substring("No. de Comprobante: ".Length);
            }
            ddlInstitucionTramite.ClearSelection();
            if (!string.IsNullOrWhiteSpace(venta.institucion) && ddlInstitucionTramite.Items.FindByValue(venta.institucion) != null)
                ddlInstitucionTramite.SelectedValue = venta.institucion;
        }

        private decimal ObtenerPrecioUnitarioCotizacion(Datos.GTCLIENTESSERVICIOS cotizacion, int cantidad)
        {
            decimal precioGuardado = cotizacion.valor ?? 0m;
            if (precioGuardado > 0m)
                return precioGuardado;

            decimal totalGuardado = cotizacion.total ?? 0m;
            if (totalGuardado <= 0m)
                return 0m;

            decimal totalAntesRecargo = totalGuardado;
            decimal recargoLegal = ObtenerPorcentajeRecargoLegal();
            if (recargoLegal > 0m)
                totalAntesRecargo = totalGuardado / (1m + (recargoLegal / 100m));

            decimal ivaGuardado = cotizacion.iva ?? 0m;
            decimal porcentajeIva = cotizacion.porcentajeIva ?? 0m;
            decimal baseConDescuento;
            if (ivaGuardado > 0m)
                baseConDescuento = Math.Max(0m, totalAntesRecargo - ivaGuardado);
            else if (porcentajeIva > 0m)
                baseConDescuento = totalAntesRecargo / (1m + (porcentajeIva / 100m));
            else
                baseConDescuento = totalAntesRecargo;

            decimal descuento = v.validaNum(cotizacion.rebaja);
            descuento = Math.Max(0m, Math.Min(100m, descuento));
            decimal factorDescuento = 1m - (descuento / 100m);
            decimal subtotalAntesDescuento = factorDescuento > 0m
                ? baseConDescuento / factorDescuento
                : baseConDescuento;

            decimal subtotalSinCargo = Math.Max(0m, subtotalAntesDescuento - (cotizacion.cargoExtra ?? 0m));
            int cantidadSegura = cantidad > 0 ? cantidad : 1;
            return decimal.Round(subtotalSinCargo / cantidadSegura, 2);
        }

        private void RestaurarValoresEconomicosCotizacion(Datos.GTCLIENTESSERVICIOS cotizacion, int idVenta)
        {
            int cantidad = ObtenerCantidadVentaGuardada(idVenta);
            decimal precio = ObtenerPrecioUnitarioCotizacion(cotizacion, cantidad);
            decimal descuento = v.validaNum(cotizacion.rebaja);
            decimal cargoExtra = cotizacion.cargoExtra ?? 0m;
            decimal anticipo = cotizacion.anticipo ?? 0m;
            decimal total = cotizacion.total ?? 0m;
            decimal iva = cotizacion.iva ?? 0m;
            decimal porcentajeIva = cotizacion.porcentajeIva ?? 0m;

            txtCantidad.Text = (cantidad > 0 ? cantidad : 1).ToString(CultureInfo.InvariantCulture);
            txtValorSolicitar.Text = FormatoCotizacion(precio);
            txtDescuento.Text = FormatoCotizacion(descuento);
            txtExtra.Text = FormatoCotizacion(cargoExtra);
            txtAnticipo.Text = FormatoCotizacion(anticipo);

            ListItem opcionIva = ddlIva.Items.Cast<ListItem>()
                .FirstOrDefault(item => v.validaNum(item.Value) == porcentajeIva);
            if (opcionIva != null)
                ddlIva.SelectedValue = opcionIva.Value;

            calculoTotal();

            // Los valores almacenados son la fuente de verdad de la cotización aprobada.
            // Se restauran después de configurar la vista del servicio para que ningún
            // cálculo visual los reemplace durante la conversión.
            lblValorIva.Text = FormatoCotizacion(iva);
            lblTotal.Text = FormatoCotizacion(total);
            lblSaldo.Text = FormatoCotizacion(decimal.Round(total - anticipo, 2));
            ActualizarResumenCliente();
        }

        void cargaServicio(int idVenta)
        {
            OcultarObligacionContableIva();
            using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                Datos.GTCLIENTESSERVICIOS c = db.GTCLIENTESSERVICIOS.FirstOrDefault(a => a.sec == idVenta);
                if (c == null)
                {
                    mostrarMensaje("NO FUE POSIBLE ENCONTRAR LA COTIZACION SELECCIONADA");
                    return;
                }

                Datos.GTSERVICIOS servicio = db.GTSERVICIOS.FirstOrDefault(a => a.idServicio == c.idServicio);
                if (servicio == null)
                {
                    mostrarMensaje("EL SERVICIO DE LA COTIZACION YA NO ESTA DISPONIBLE");
                    return;
                }

                bool devolucionRegistrada = CargarDatosRevisionVenta(idVenta);
                bool esBorrador = string.Equals(c.estado, VentasFlujoService.EstadoIncompleta, StringComparison.OrdinalIgnoreCase);
                bool cambiarModo = esBorrador || ViewState["DevolucionIncompletaEditada"] != null;
                ViewState["VentaIncompletaEditada"] = esBorrador ? (object)idVenta : null;
                ViewState["DevolucionIncompletaEditada"] = esBorrador
                    ? (object)(devolucionRegistrada
                        || GestionTributaria.OrdenesDevolucionesService.EsServicioDevolucionId(servicio.idServicio))
                    : null;
                if (cambiarModo) AplicarModoVenta();
                if (esBorrador)
                {
                    LimpiarServiciosPendientes();
                    btnAgregarOtroServicio.Visible = false;
                }

                txtFechaVenta.SelectedDate = c.FechaVenta;
                txtCotizacion.Text = c.NumCotizacion;
                lblNumProceso.Text = c.proceso;
                lblTotal.Text = c.total.ToString();
                txtCantidad.Text = ObtenerCantidadVentaGuardada(idVenta).ToString();
                txtValorSolicitar.Text = c.valor.ToString();
                txtDescuento.Text = string.IsNullOrWhiteSpace(c.rebaja) ? "0" : c.rebaja;
                lblValorIva.Text = c.iva.ToString();
                txtAnticipo.Text = c.anticipo.ToString();
                try
                {
                    ddlCondiciones.SelectedValue = c.condicionesPago;
                }
                catch
                {

                }
                txtAnioInicio.Text = c.anio;
                int anioProyeccion;
                txtProyeccionAnioFiscal.SelectedDate = UsaAnioFiscal(c.idServicio.GetValueOrDefault())
                    && int.TryParse(c.anio, out anioProyeccion) && anioProyeccion >= 2000 && anioProyeccion <= 2100
                    ? (DateTime?)new DateTime(anioProyeccion, 1, 1) : null;
                //if(txtAnioInicio.Text.Trim() != "")
                //{
                //    lblPeriodo.Visible = true;
                //    txtAnioInicio.Visible = true;
                //}
                txtAnioFinal.Text = c.anioHasta;
                //if (txtAnioFinal.Text.Trim() != "")
                //{
                //    txtAnioFinal.Visible = true;
                //}
                try
                {
                    ddlMesInicio.SelectedValue = c.mes;
                    //ddlMesInicio.Visible = true;
                    //lblMesInicio.Visible = true;
                }
                catch
                {

                }
                try
                {
                    ddlMesFinal.SelectedValue = c.mesHasta;
                    //ddlMesFinal.Visible = true;
                    //lblMesHasta.Visible = true;
                }
                catch
                {

                }
                //if (ddlCondiciones.SelectedValue != "1")
                //{
                //    if (c.estadoAprobado == "APROBADO")
                //        lblEstado.Text = "Aprobado";
                //    else
                //        lblEstado.Text = "Requiere aprobaciÃ³n";
                //}
                //else
                //{
                //    lblEstado.Text = "";
                //}
                txtEspecificaciones.Text = c.Especificaciones;
                ddlEjecutivoCuenta.SelectedValue = c.idEjecutivoCuenta.ToString();
                RecordarPeriodicidadComercial(c);
                if (!UsarPeriodicidadComercial() || c.periodicidad.HasValue)
                    ddlPeriodicidad.SelectedValue = c.periodicidad.ToString();
                txtFechaEntrega.SelectedDate = c.FechaEntrega;
                txtNombreC.Entries[0].Value = c.idCliente.ToString();
                txtDetalle.Text = c.Detalle;
                try
                {
                    ddlIva.SelectedValue = c.porcentajeIva.ToString();
                }
                catch
                {

                }
                try
                {
                    lblIdServicio.Text = c.idServicio.ToString();
                }
                catch
                {

                }

                txtExtra.Text = c.cargoExtra.ToString();
                try
                {
                    cbxVendedor2.SelectedValue = c.idVendedor2.ToString();
                }
                catch
                {

                }
                try
                {
                    int idVendedorCotizacion = c.idVendedor1.GetValueOrDefault();
                    if (idVendedorCotizacion > 0)
                    {
                        lblIdVendedor.Text = idVendedorCotizacion.ToString(CultureInfo.InvariantCulture);
                        Datos.Usuario vendedorCotizacion = db.Usuario.FirstOrDefault(a => a.usu_secuencial == idVendedorCotizacion);
                        if (vendedorCotizacion != null)
                            lblVendedor.Text = vendedorCotizacion.usu_nombre;
                    }
                }
                catch
                {

                }
                try
                {
                if (ddlCondiciones.SelectedValue == "2")
                    {
                        lblAprobado.Text = c.aprobacion;
                    }
                }
                catch
                {

                }
                lblIdPeriodo.Text = c.periodicidad.ToString();

                string lineaRegistrada = EsModoDevoluciones() ? "TRIBUTARIA" : Convert.ToString(c.lineaServicio);
                ListItem opcionLinea = ddlServicioLinea.Items.FindByValue(lineaRegistrada);
                if (opcionLinea == null)
                    opcionLinea = ddlServicioLinea.Items.FindByValue(Convert.ToString(servicio.linea));

                if (opcionLinea != null)
                    ddlServicioLinea.SelectedValue = opcionLinea.Value;

                cargaServicios();

                string idServicioTexto = c.idServicio.ToString();
                ListItem opcionServicio = ddlServicios.Items.FindByValue(idServicioTexto);
                if (opcionServicio == null)
                {
                    if (EsModoDevoluciones())
                    {
                        mostrarMensaje("EL SERVICIO REGISTRADO NO ESTÁ EN EL CATÁLOGO DE DEVOLUCIONES");
                        return;
                    }
                    opcionServicio = new ListItem(servicio.descripcion, idServicioTexto);
                    ddlServicios.Items.Add(opcionServicio);
                }

                ddlServicios.SelectedValue = idServicioTexto;
                lblIdServicio.Text = idServicioTexto;
                CargarComprobanteVenta(c);
                AplicarRestriccionesPagoServicio();
                if (EsVentaIvaNaturalesSeleccionada()) ConfigurarObligacionContableIva();
                if (EsServicioFacturacionSeleccionado()) datosElectronicos.CargarVenta(idVenta, EsPaqueteFacturacionSeleccionado());
                if (EsDeclaracionRentaSeleccionada()) ViewState["DeclaracionRentaServicioCargado"] = null;
                ViewState["FirmaRequisitosContexto"] = null;
                cargaCamposRequisitos(idVenta);
                cargaRequisitos(idVenta);
                ConfigurarContratoServicio(false, idVenta);
                if (EsServicioDevolucionSeleccionado())
                {
                    if (pnlRequisitos != null) pnlRequisitos.Visible = true;
                    bool esRenta = EsServicioRentaSeleccionado();
                    if (pnlDocumentosDevolucion != null) pnlDocumentosDevolucion.Visible = esRenta;
                    if (btnSubirDocumentoDevolucion != null) btnSubirDocumentoDevolucion.Visible = esRenta;
                    if (esRenta)
                    {
                        CargarExpedienteDevolucion(idVenta);
                    }
                }
                lblPago.Text = c.sec.ToString();

                if (GestionTributaria.ServicioDesgloseService.EsServicioConServiciosAsociados(servicio.idServicio))
            {
                MostrarCamposPorcentajeCotizacion(false);
                OcultarParametrosCotizacion();
                if (pnlSolicitudTasaDevolucion != null) pnlSolicitudTasaDevolucion.Visible = false;
                SolicitudTasa9Preparada = false;
                lblMensaje.Text = string.Empty;
                AplicarRestriccionesPagoServicio();
                ConfigurarBotonesYPreciosDevolucion();
                calculoTotal();
                return;
            }

            ReglaCotizacion regla = ObtenerReglaCotizacion(servicio);
                OcultarParametrosCotizacion();
                if (!EsModoCotizacion() && GestionTributaria.OrdenesDevolucionesService.EsServicioIvaEspecialSinPrecioVenta(servicio.idServicio))
                {
                    MostrarCamposPorcentajeCotizacion(false);
                    OcultarParametrosCotizacion();
                    if (pnlSolicitudTasaDevolucion != null) pnlSolicitudTasaDevolucion.Visible = false;
                    SolicitudTasa9Preparada = false;
                    lblMensaje.Text = ObtenerMensajeSinPrecioIvaEspecial();
                }
                else if (EsLineaLegalSeleccionada() || GestionTributaria.ServicioDesgloseService.EsServicioConServiciosAsociados(servicio.idServicio))
                {
                    MostrarCamposPorcentajeCotizacion(false);
                    OcultarParametrosCotizacion();
                    lblMensaje.Text = string.Empty;
                }
                else if (regla.Tipo == TipoReglaPorcentaje)
                {
                    txtTasa.Text = c.TasaDevolucion.ToString();
                    txtValorReclamo.Text = c.valorReclamo.ToString();
                    MostrarCamposPorcentajeCotizacion(true);
                    lblMensaje.Text = regla.Mensaje;
                }
                else
                {
                    MostrarCamposPorcentajeCotizacion(false);
                    if (regla.Tipo == TipoReglaVariable)
                    {
                        lblMensaje.Text = string.Empty;
                        bool configurado = ConfigurarParametrosCotizacion(servicio, false);
                        if (!configurado)
                        {
                            OcultarParametrosCotizacion();
                            MostrarAvisoServicioSinVista(servicio);
                        }
                        else if (string.IsNullOrWhiteSpace(lblMensaje.Text))
                        {
                            lblMensaje.Text = regla.Mensaje;
                        }
                    }
                    else if (regla.Tipo == TipoReglaManual)
                    {
                        OcultarParametrosCotizacion();
                        MostrarAvisoServicioSinVista(servicio);
                        lblMensaje.Text = string.Empty;
                    }
                    else
                    {
                        OcultarParametrosCotizacion();
                        lblMensaje.Text = string.Empty;
                    }
                }

                try
                {
                    bool? negociacion = db.Database.SqlQuery<bool?>(
                        @"SELECT NegociacionConNumeros FROM dbo.GTCLIENTESSERVICIOS WHERE sec=@idVenta",
                        new System.Data.SqlClient.SqlParameter("@idVenta", idVenta)).FirstOrDefault();

                    chkNegociacionConNumeros.Checked = (negociacion == true);
                    if (chkNegociacionConNumeros.Checked && lnkDescargarAutorizacionNegociacion != null)
                    {
                        lnkDescargarAutorizacionNegociacion.Visible = true;
                        lnkDescargarAutorizacionNegociacion.NavigateUrl = ResolveUrl(string.Format("~/GestionTributaria/AutorizacionNegociacionPdf.ashx?cliente={0}&venta={1}", c.idCliente, idVenta));
                    }
                    else if (lnkDescargarAutorizacionNegociacion != null)
                    {
                        lnkDescargarAutorizacionNegociacion.Visible = false;
                    }
                    ActualizarEstadoAutorizacionFirmada(idVenta);
                }
                catch { }

                actualizarVisibilidadPanelPeriodos();
                CargarDetalleLegal(idVenta);
                txtValorSaldoFavorEstimado.Text = EsServicioRentaSeleccionado() ? c.valorReclamo.ToString() : string.Empty;
                txtRelacionDependenciaEmpleados.Text = txtDeclaracionIvaMovimientos.Text = string.Empty;
                PrepararAnexoRelacionDependencia();
                PrepararDeclaracionIva();
                PrepararDeclaracionRenta();
                ConfiguracionVentaPorRestaurar = GestionTributaria.VentaRevisionService.LeerConfiguracion(db, idVenta);
                GestionTributaria.FormularioVentaCampos.RestaurarConfiguracion(ConfiguracionVentaPorRestaurar, PanelesConfiguracionServicio());
                RestaurarValoresEconomicosCotizacion(c, idVenta);
                txtDetalle.Text = c.Detalle ?? string.Empty;
                string periodoGuardado = GestionTributaria.VentaRevisionService.DetallePeriodo(c.anio,c.mes,c.anioHasta,c.mesHasta);
                ViewState["DetallePeriodoAutomatico"] = periodoGuardado;
                ViewState["DetallePeriodoManual"] = !string.IsNullOrWhiteSpace(c.Detalle) && c.Detalle != periodoGuardado;
                ConfigurarBotonesYPreciosDevolucion();
                ActualizarEstadoDocumentoFirmadoVentaDefinitiva();
                ConfigurarDesgloseServicio(idVenta);
            }
        }
        protected void txtNombreC_DataSourceSelect1(object sender, AutoCompleteBoxDataSourceSelectEventArgs e)
        {
            if (cbx_opcion.SelectedValue == "N")
            {
                string filtro = "%" + e.FilterString.Trim();
                filtro = filtro.Replace(" ", "%");
                filtro = filtro + "%";
                SqlDataSource1.SelectCommand = "SELECT [codCliente], [nombreRazonSocial] FROM [CLIENTES] where nombreRazonSocial like '" + filtro + "' and estado = 'A'";
            }
            else
            {
                SqlDataSource1.SelectCommand = "SELECT [codCliente], [nombreRazonSocial] FROM [CLIENTES] where numeroIdentificacion like '%" + e.FilterString + "%' and estado = 'A'";
            }
        }

        protected void txtNombreC_EntryAdded1(object sender, AutoCompleteEntryEventArgs e)
        {
            AutoCompleteBoxEntry entradaSeleccionada = e != null ? e.Entry : null;
            if (entradaSeleccionada == null && txtNombreC.Entries.Count > 0)
                entradaSeleccionada = txtNombreC.Entries[txtNombreC.Entries.Count - 1];

            int idCli = entradaSeleccionada == null ? 0 : v.validaNumInt(entradaSeleccionada.Value);
            if (idCli <= 0)
                return;

            string nombreCliente = entradaSeleccionada.Text;
            LimpiarServiciosPendientes();
            limpiar();
            txtNombreC.Entries.Clear();
            txtNombreC.Entries.Add(new AutoCompleteBoxEntry(nombreCliente, idCli.ToString()));
            lblIdCliente.Text = idCli.ToString();
            CargaGrid();
            cagarParametrosCliente(idCli);
            cargaFechaDeclaracionSRI();
            cargarPeriodicidadServ();
            ActualizarResumenCliente();
            ConfigurarBotonesYPreciosDevolucion();
            AplicarRestriccionesPagoServicio();
            if (EsServicioIvaEspecialSinPrecioVenta()) lblMensaje.Text = ObtenerMensajeSinPrecioIvaEspecial();
            if (EsFacturacionElectronicaSeleccionada() && EsProveedorEfactSeleccionado())
                CargarIdUsuarioEfactCliente(idCli);
        }
        void CargaGrid()
        {
            DataTable dt = new DataTable();
            Clases.sqlMetodos sql = new Clases.sqlMetodos();
            dt = sql.EjecutarConsulta("SELECT  proceso as PROCESO,VENDEDOR.nombre AS VENDEDOR,CONVERT(varchar,fechaVenta,103) as fechaVenta,CONVERT(varchar,fechaEntrega,103) as fechaEntrega,datediff(DAY, fechaVenta, fechaEntrega) AS DIASTRANSCURRIDOS,GTCLIENTESSERVICIOS.SEC AS COD, CLIENTES.nombreRazonSocial as CLIENTE, GTSERVICIOS.descripcion AS SERVICIO, DETALLE,ESPECIFICACIONES,OBSERVACION,gtserviciotipo.descripcion as serviciotipo,gtivaperiodicidad.descripcion as periodicidad,ESTADOAPROBADO"
                 + " ,GTCLIENTESSERVICIOS.anio + '  ' + isnull(GTCLIENTESSERVICIOS.mes,'') + '  ' + isnull(GTCLIENTESSERVICIOS.anioHasta,'') + '  ' + isnull(GTCLIENTESSERVICIOS.mesHasta,'') as tiempo  FROM     GTCLIENTESSERVICIOS left outer JOIN"
                 + " GTIVAPERIODICIDAD ON GTCLIENTESSERVICIOS.PERIODICIDAD = GTIVAPERIODICIDAD.idPeriodicidad left outer JOIN "
                 + " GTSERVICIOTIPO ON GTCLIENTESSERVICIOS.IDSERVICIOTIPO = GTSERVICIOTIPO.idTipoServicio left outer JOIN "
                 + " GTSERVICIOS ON GTCLIENTESSERVICIOS.idServicio = GTSERVICIOS.idServicio left outer JOIN "
                 + " CLIENTES ON GTCLIENTESSERVICIOS.idCliente = CLIENTES.codCliente left outer JOIN "
                 + " VENDEDOR ON GTCLIENTESSERVICIOS.idVendedor1 = VENDEDOR.sec WHERE idCliente = " + lblIdCliente.Text + " AND GTCLIENTESSERVICIOS.ESTADO <> 'ELIMINADO' AND UPPER(LTRIM(RTRIM(ISNULL(GTCLIENTESSERVICIOS.ESTADO,'')))) <> 'COTIZACION' order by GTCLIENTESSERVICIOS.sec DESC", null).Tables[0];
            RadGrid1.DataSource = dt;
            RadGrid1.DataBind();


            dt = sql.EjecutarConsulta("SELECT  proceso as PROCESO,VENDEDOR.nombre AS VENDEDOR,CONVERT(varchar,fechaVenta,103) as fechaVenta,CONVERT(varchar,fechaEntrega,103) as fechaEntrega,datediff(DAY, fechaVenta, fechaEntrega) AS DIASTRANSCURRIDOS,GTCLIENTESSERVICIOS.SEC AS COD, CLIENTES.nombreRazonSocial as CLIENTE, GTSERVICIOS.descripcion AS SERVICIO, DETALLE,ESPECIFICACIONES,OBSERVACION,gtserviciotipo.descripcion as serviciotipo,gtivaperiodicidad.descripcion as periodicidad,ESTADOAPROBADO"
                 + " ,GTCLIENTESSERVICIOS.anio + '  ' + isnull(GTCLIENTESSERVICIOS.mes,'') + '  ' + isnull(GTCLIENTESSERVICIOS.anioHasta,'') + '  ' + isnull(GTCLIENTESSERVICIOS.mesHasta,'') as tiempo FROM     GTCLIENTESSERVICIOS left outer JOIN"
                 + " GTIVAPERIODICIDAD ON GTCLIENTESSERVICIOS.PERIODICIDAD = GTIVAPERIODICIDAD.idPeriodicidad left outer JOIN "
                 + " GTSERVICIOTIPO ON GTCLIENTESSERVICIOS.IDSERVICIOTIPO = GTSERVICIOTIPO.idTipoServicio left outer JOIN "
                 + " GTSERVICIOS ON GTCLIENTESSERVICIOS.idServicio = GTSERVICIOS.idServicio left outer JOIN "
                 + " CLIENTES ON GTCLIENTESSERVICIOS.idCliente = CLIENTES.codCliente left outer JOIN "
                 + " VENDEDOR ON GTCLIENTESSERVICIOS.idVendedor1 = VENDEDOR.sec WHERE idCliente = " + lblIdCliente.Text + " AND GTCLIENTESSERVICIOS.ESTADO <> 'ELIMINADO' AND UPPER(LTRIM(RTRIM(ISNULL(GTCLIENTESSERVICIOS.ESTADO,'')))) <> 'COTIZACION' AND ESTADOAPROBADO = 'APROBADO' order by GTCLIENTESSERVICIOS.sec DESC", null).Tables[0];
            RadGrid2.DataSource = dt;
            RadGrid2.DataBind();
        }
        protected void txtTarifa_TextChanged(object sender, EventArgs e)
        {
            if (txtNombreC.Entries.Count == 0)
            {
                ScriptManager.RegisterClientScriptBlock(this, GetType(), "msgbox", "alert('Primero seleccione un cliente');", true);
                return;
            }
            calculaTarifa();
        }
        private MidpointRounding RedondeoImportesVenta()
        {
            return EsVentaDefinitivaRetencionIva() ? MidpointRounding.AwayFromZero : MidpointRounding.ToEven;
        }

        void calculaTarifa()
        {

            decimal baseImponible = ObtenerBaseImponibleConDescuento();
            decimal valorIva = PorcentajeIvaCotizacionActual();
            lblValorIva.Text = decimal.Round(valorIva / 100m * baseImponible, 2, RedondeoImportesVenta()).ToString();
            decimal totalBase = decimal.Round(baseImponible + v.validaNum(lblValorIva.Text), 2);
            lblTotal.Text = AplicarRecargoPrioridadLegal(totalBase).ToString();
            decimal total = v.validaNum(lblTotal.Text);
            decimal anticipo = AplicarCondicionPago(total);
            lblSaldo.Text = decimal.Round(total - anticipo, 2).ToString();
        }

        protected void ddlIva_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (txtNombreC.Entries.Count == 0)
            {
                ScriptManager.RegisterClientScriptBlock(this, GetType(), "msgbox", "alert('Primero seleccione un cliente');", true);
                return;
            }
            calculoTotal();
        }

        protected void chkAutorizacionPatente_CheckedChanged(object sender, EventArgs e)
        {
            txtValorSolicitar.ReadOnly = !chkAutorizacionPatente.Checked;
        }

        protected void txtValorSolicitar_TextChanged(object sender, EventArgs e)
        {
            if (txtNombreC.Entries.Count == 0)
            {
                ScriptManager.RegisterClientScriptBlock(this, GetType(), "msgbox", "alert('Primero seleccione un cliente');", true);
                return;
            }
            string servName = ddlServicios.SelectedItem != null ? ddlServicios.SelectedItem.Text.Trim().ToUpper() : "";
            if (servName == "DECLARACION DE HERENCIAS")
            {
                decimal valorIngresado = v.validaNum(txtValorSolicitar.Text);
                if (valorIngresado < 60m)
                {
                    txtValorSolicitar.Text = "60";
                    ScriptManager.RegisterClientScriptBlock(this, GetType(), "msgbox", "alert('El precio m\u00ednimo para Declaraci\u00f3n de Herencias es 60.');", true);
                }
            }
            calcularValorTarifa();
            calculoTotal();
            if (ucServicioDesglose != null && ucServicioDesglose.EstaActivo)
                ConfigurarDesgloseServicio(IdLineaCotizada > 0 ? IdLineaCotizada : v.validaNumInt(lblIdVenta.Text));
        }
        void calcularValorTarifa()
        {
            //string tipoCliente;
            //int idCliente = v.validaNumInt(txtNombreC.Entries[0].Value);
            //int idServicio = v.validaNumInt(ddlServicios.SelectedValue);
            //if (idServicio == 0)
            //    return;
            //Datos.GTSERVICIOS s = new Datos.GTSERVICIOS();
            //s = db.GTSERVICIOS.Single(a => a.idServicio == idServicio);
            //using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
            //{
            //    tipoCliente = db.CLIENTES.Single(a => a.codCliente == idCliente).tipo_cliente;
            //}
            calculoTotal();
        }
        void calculoTotal()
        {
            var cotizada = ObtenerLineaCotizada();
            if (cotizada != null)
            {
                var totalCotizado = cotizada.total.GetValueOrDefault();
                var cantidad = Math.Max(1, cotizada.cantidad);
                txtCantidad.Text = cantidad.ToString(CultureInfo.InvariantCulture);
                txtValorSolicitar.Text = FormatoCotizacion(ObtenerPrecioUnitarioCotizacion(cotizada, cantidad));
                txtDescuento.Text = cotizada.rebaja ?? "0";
                txtExtra.Text = FormatoCotizacion(cotizada.cargoExtra.GetValueOrDefault());
                lblValorIva.Text = FormatoCotizacion(cotizada.iva.GetValueOrDefault());
                lblTotal.Text = FormatoCotizacion(totalCotizado);
                lblSaldo.Text = FormatoCotizacion(totalCotizado - AplicarCondicionPago(totalCotizado));
                ActualizarResumenCliente();
                return;
            }
            if (EsServicioIvaEspecialSinPrecioVenta())
            {
                ConfigurarBotonesYPreciosDevolucion();
                AplicarCondicionPago(0m);
                ActualizarResumenCliente();
                return;
            }
            ActualizarPrecioFacturasElectronicas();
            decimal precio = ObtenerBaseImponibleConDescuento();
            decimal iva = PorcentajeIvaCotizacionActual();
            lblValorIva.Text = decimal.Round(precio * iva / 100m, 2, RedondeoImportesVenta()).ToString();
            decimal totalBase = decimal.Round(v.validaNum(lblValorIva.Text) + precio, 2);
            lblTotal.Text = AplicarRecargoPrioridadLegal(totalBase).ToString();
            decimal total = v.validaNum(lblTotal.Text);
            decimal anticipo = AplicarCondicionPago(total);
            lblSaldo.Text = decimal.Round(total - anticipo, 2).ToString();
            ActualizarResumenCliente();
            CargarExpedienteDevolucionSiAplica();

        }

        private string ObtenerBancoPago()
        {
            string banco = ddlBancoPago.SelectedValue;
            return (banco == "OTRO" ? txtBancoPago.Text : banco ?? string.Empty).Trim();
        }

        decimal AplicarCondicionPago(decimal total)
        {
            if (EsSolicitudPreanalisisReclamo())
            {
                if (pnlCondicionesPago != null) pnlCondicionesPago.Visible = false;
                if (pnlDatosComprobante != null) pnlDatosComprobante.Visible = false;
                if (pnlAnticipo != null) pnlAnticipo.Visible = false;
                if (pnlAnticipoPagoDevolucion != null) pnlAnticipoPagoDevolucion.Visible = false;
                if (pnlAnticipoContratoDefinitivo != null) pnlAnticipoContratoDefinitivo.Visible = false;
                ActualizarVisibilidadContenedorDocumentalUnificado();
                if (txtAnticipo != null) txtAnticipo.Text = "0";
                const string institucionSri = "Servicio de Rentas Internas (SRI)";
                if (ddlInstitucionTramite != null && ddlInstitucionTramite.Items.FindByValue(institucionSri) != null)
                    ddlInstitucionTramite.SelectedValue = institucionSri;
                return 0m;
            }
            if (EsFlujoVentaDefinitivaOContinuacionPreanalisis())
            {
                ActualizarEstadoAutorizacionSinAnticipoUi();
                int usuarioIdDef = v.validaNumInt(Convert.ToString(Session["userId"]));
                if (EsVentaDefinitivaSinAnticipoRestringida() && ddlCondiciones.SelectedValue == CondicionContado
                    && !GestionTributaria.VentaSinAnticipoAutorizacionService.UsuarioEstaExento(usuarioIdDef))
                {
                    var estadoSinAnt = GestionTributaria.VentaSinAnticipoAutorizacionService.ObtenerEstadoParaVenta(VentaDefinitivaDevolucionId);
                    if (!estadoSinAnt.TieneAutorizacionAprobada && ddlCondiciones.Items.FindByValue(CondicionCredito) != null)
                        ddlCondiciones.SelectedValue = CondicionCredito;
                }
                string condDef = ddlCondiciones.SelectedValue;
                bool conAnticipoDef = condDef == CondicionCredito;
                if (txtAnticipo != null)
                {
                    txtAnticipo.Text = "0";
                    txtAnticipo.Enabled = false;
                }
                if (pnlAnticipo != null) pnlAnticipo.Visible = false;
                if (pnlAnticipoPagoDevolucion != null) pnlAnticipoPagoDevolucion.Visible = false;
                if (pnlAnticipoContratoDefinitivo != null) pnlAnticipoContratoDefinitivo.Visible = false;
                if (pnlDocumentoFirmadoVentaDefinitiva != null) pnlDocumentoFirmadoVentaDefinitiva.Visible = false;
                bool reqInst = RequiereSeleccionInstitucion();
                if (pnlDatosComprobante != null) pnlDatosComprobante.Visible = reqInst;
                if (pnlBancoPago != null) pnlBancoPago.Visible = false;
                if (pnlNumeroComprobante != null) pnlNumeroComprobante.Visible = false;
                if (pnlInstitucionTramite != null) pnlInstitucionTramite.Visible = reqInst;
                if (reqInst && ddlInstitucionTramite != null && ddlInstitucionTramite.Items.FindByValue("Servicio de Rentas Internas (SRI)") != null)
                    ddlInstitucionTramite.SelectedValue = "Servicio de Rentas Internas (SRI)";
                lblEstado.Text = conAnticipoDef
                    ? "CON ANTICIPO: al pulsar Continuar se guardará la venta definitiva y se abrirá la ventana para registrar el anticipo hacia Cobranza (STAND_BY)."
                    : "SIN ANTICIPO: no se realiza cobro al registrar. Cobranza gestionará el saldo después de la acreditación del SRI (o descuento en liquidación si hay Negociación con Números).";
                lblPagoCoord.Text = "N";
                bool habilitaContratoDef = EsVentaDefinitivaRetencionIva() || EsContratoReclamoRentaDisponible();
                ActualizarVisibilidadContenedorDocumentalUnificado();
                if (pnlAnticipoContratoDefinitivo != null)
                {
                    bool mostrarAntCtr = habilitaContratoDef && conAnticipoDef;
                    pnlAnticipoContratoDefinitivo.Visible = mostrarAntCtr;
                    int idVentaCtr = ObtenerVentaIdActivaContrato();
                    if (mostrarAntCtr && txtContratoPorcentajeAnticipo != null && string.IsNullOrWhiteSpace(txtContratoPorcentajeAnticipo.Text) && idVentaCtr > 0)
                    {
                        var ultimoCtr = EsContratoReclamoRentaDisponible()
                            ? GestionTributaria.ContratoServiciosReclamoRentaService.ObtenerUltimoContratoGenerado(idVentaCtr)
                            : GestionTributaria.ContratoServiciosRetencionIvaService.ObtenerUltimoContratoGenerado(idVentaCtr);
                        if (ultimoCtr != null && ultimoCtr.PorcentajeAnticipo.HasValue && ultimoCtr.PorcentajeAnticipo.Value > 0m)
                            txtContratoPorcentajeAnticipo.Text = FormatoCotizacion(ultimoCtr.PorcentajeAnticipo.Value);
                    }
                }
                return 0m;
            }
            bool mostrarContratoRentaExistente = EsContratoReclamoRentaDisponible();
            if (pnlAnticipoContratoDefinitivo != null)
                pnlAnticipoContratoDefinitivo.Visible = mostrarContratoRentaExistente && ddlCondiciones.SelectedValue == CondicionCredito;
            ActualizarVisibilidadContenedorDocumentalUnificado();
            if (pnlAnticipoPagoDevolucion != null) pnlAnticipoPagoDevolucion.Visible = false;
            bool esGrupo1Credito = EsTerceraEdadGrupo1Seleccionado();
            bool anticipoPosterior = CobroPosteriorDevolucionSeleccionada();
            if (esGrupo1Credito && ddlCondiciones.Items.FindByValue(CondicionCredito) != null)
                ddlCondiciones.SelectedValue = CondicionCredito;
            else if (anticipoPosterior && ddlCondiciones.Items.FindByValue(CondicionContado) != null)
                ddlCondiciones.SelectedValue = CondicionContado;
            string condicion = ddlCondiciones.SelectedValue;
            decimal anticipo = v.validaNum(txtAnticipo.Text);
            bool contadoAlFinalizar = EsContadoAlFinalizarSeleccionado();

            bool requiereInstitucion = RequiereSeleccionInstitucion();
            pnlDatosComprobante.Visible = requiereInstitucion;
            pnlBancoPago.Visible = pnlNumeroComprobante.Visible = false;
            pnlInstitucionTramite.Visible = requiereInstitucion;
            ddlBancoPago.Enabled = txtBancoPago.Enabled = txtNumeroComprobante.Enabled = false;
            ddlInstitucionTramite.Enabled = requiereInstitucion;
            if (requiereInstitucion && EsModoDevoluciones())
            {
                const string institucionSri = "Servicio de Rentas Internas (SRI)";
                if (ddlInstitucionTramite.Items.FindByValue(institucionSri) != null)
                    ddlInstitucionTramite.SelectedValue = institucionSri;
                ddlInstitucionTramite.CssClass = "input-modern-full gtv-institucion-readonly";
                ddlInstitucionTramite.Attributes["tabindex"] = "-1";
                ddlInstitucionTramite.Attributes["aria-readonly"] = "true";
            }
            else
            {
                ddlInstitucionTramite.CssClass = "input-modern-full";
                ddlInstitucionTramite.Attributes.Remove("tabindex");
                ddlInstitucionTramite.Attributes.Remove("aria-readonly");
            }

            txtAnticipo.Enabled = true;
            if (esGrupo1Credito || anticipoPosterior)
            {
                anticipo = 0m;
                txtAnticipo.Text = "0";
                txtAnticipo.Enabled = false;
                pnlAnticipo.Visible = false;
                lblEstado.Text = esGrupo1Credito
                    ? "Venta a crédito (Grupo 1): procese directo a Órdenes Aceptadas. El valor a recuperar y honorarios se determinan en Análisis."
                    : (EsServicioIvaEspecialSinPrecioVenta()
                        ? "Los valores recuperables y honorarios de este servicio se determinan en Prean\u00e1lisis / An\u00e1lisis."
                        : "El servicio no se cobra al registrar la venta. Cobranza gestiona el saldo después de la acreditación del SRI; con Negociación con Números se descuenta en la liquidación.");
                lblPagoCoord.Text = "N";
            }
            else if (condicion == CondicionContado)
            {
                anticipo = contadoAlFinalizar ? 0m : total;
                txtAnticipo.Text = decimal.Round(anticipo, 2).ToString();
                pnlAnticipo.Visible = false;
                lblEstado.Text = contadoAlFinalizar
                    ? (FacturacionElectronicaFlujoService.EsServicioEmisionFacturas(ddlServicios.SelectedItem?.Text)
                        ? MensajeCobroFacturacionElectronica
                        : "Pago de contado al finalizar en Análisis. Comercial gestiona el saldo desde Cliente 360.")
                    : total > 0m ? "Pago de contado: se registra el valor total y el saldo queda en cero." : "";
                lblPagoCoord.Text = "N";
            }
            else if (condicion == CondicionSinAnticipo)
            {
                anticipo = 0m;
                txtAnticipo.Text = "0";
                pnlAnticipo.Visible = false;
                lblEstado.Text = "Venta sin anticipo. Requiere aprobación del coordinador comercial antes de entrar al flujo.";
                lblPagoCoord.Text = "S";
            }
            else
            {
                pnlAnticipo.Visible = true;
                decimal minimo = decimal.Round(total * PorcentajeMinimoAnticipoCredito, 2);
                lblEstado.Text = total > 0m
                    ? "Crédito 50/50: anticipo mínimo requerido $" + minimo.ToString("N2") + "."
                    : "Crédito 50/50: el anticipo no puede ser menor al 50% del total.";
                lblPagoCoord.Text = "N";
            }

            return anticipo;
        }

        private bool EsContadoAlFinalizarSeleccionado()
        {
            int servicioId = v.validaNumInt(ddlServicios.SelectedValue);
            return EsContadoAlFinalizar(ddlCondiciones.SelectedValue,
                EsModoDevoluciones() || GestionTributaria.OrdenesDevolucionesService.EsServicioDevolucionId(servicioId),
                ddlServicios.SelectedItem == null ? string.Empty : ddlServicios.SelectedItem.Text);
        }
        protected void RadGrid1_ItemCommand(object sender, GridCommandEventArgs e)
        {
            if (IdLineaCotizada > 0) return;
            GridDataItem item = e.Item as GridDataItem;
            int cod = v.validaNumInt(item["COD"].Text);
            lblIdVenta.Text = cod.ToString();
            if (e.CommandName == "Editar")
            {
                if (!permiteEditarVenta(cod))
                    return;

                cargaServicio(v.validaNumInt(lblIdVenta.Text));
            }
            if (e.CommandName == "Eliminar")
            {
                int usuarioId = v.validaNumInt(Convert.ToString(Session["userId"] ?? string.Empty));
                string mensajeBloqueo;
                if (!GestionTributaria.BajaServicioAutorizacionService.ValidarBajaDirectaEnRuta(cod, usuarioId, "GTVENTAS", out mensajeBloqueo))
                {
                    mostrarMensaje(mensajeBloqueo);
                    return;
                }
                Clases.sqlMetodos sql = new Clases.sqlMetodos();
                sql.EjecutarComando("update GTCLIENTESSERVICIOS SET estado = 'ELIMINADO' WHERE SEC = " + lblIdVenta.Text + "", null);
                CargaGrid();
            }
            if (e.CommandName == "Aprobar")
            {
                Clases.sqlMetodos sql = new Clases.sqlMetodos();
                sql.EjecutarComando("update GTCLIENTESSERVICIOS SET estadoAprobado = 'APROBADO' WHERE SEC = " + lblIdVenta.Text + "", null);
                CargaGrid();
            }
        }

        void mostrarMensaje(string mensaje)
        {
            if (procesandoLoteRenovaciones) { ultimoMensajeRenovacion = mensaje; return; }
            string texto = HttpUtility.JavaScriptStringEncode(mensaje);
            string script = HttpContext.Current != null
                && (EsModoCotizacion() || HttpContext.Current.Request.QueryString["cotizacionId"] != null)
                ? "Swal.fire({text:'" + texto + "'});"
                : "alert('" + texto + "');";
            ScriptManager.RegisterClientScriptBlock(this, GetType(), "msgbox", script, true);
        }

        bool tienePeriodoVisible()
        {
            return txtAnioInicio.Visible || ddlMesInicio.Visible || txtAnioFinal.Visible || ddlMesFinal.Visible;
        }

        void actualizarVisibilidadPanelPeriodos()
        {
            if (pnlPeriodosContenedor != null)
                pnlPeriodosContenedor.Visible = tienePeriodoVisible();
        }

        int periodoValor(string anio, string mes)
        {
            return (v.validaNumInt(anio) * 100) + v.validaNumInt(mes);
        }

        bool EsDevolucionIvaDiscapacidadOTerceraEdadSeleccionada()
        {
            Datos.GTSERVICIOS servicio = ServicioSeleccionadoCotizacion();
            string nombre = NormalizarTextoCotizacion(servicio == null ? string.Empty : servicio.descripcion);
            return nombre.Contains("DEVOLUCION") && nombre.Contains("IVA")
                && (nombre.Contains("DISCAPACITADOS") || nombre.Contains("TERCERA EDAD"));
        }

        bool ventaAprobada(int idVenta)
        {
            using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                try
                {
                    string estado = db.GTCLIENTESSERVICIOS.Single(a => a.sec == idVenta).estadoAprobado;
                    return estado != null && estado.Trim().ToUpper() == "APROBADO";
                }
                catch
                {
                    return false;
                }
            }
        }

        bool existeVentaDuplicada(int idVentaActual)
        {
            int idCliente = v.validaNumInt(txtNombreC.Entries[0].Value);
            int idServicio = v.validaNumInt(ddlServicios.SelectedValue);
            int idPeriodicidad = v.validaNumInt(ddlPeriodicidad.SelectedValue);
            var periodo = new Datos.GTCLIENTESSERVICIOS { idServicio = idServicio };
            AplicarPeriodoVenta(periodo);
            string anio = (periodo.anio ?? "").Trim();
            string mes = periodo.mes ?? "";
            string anioHasta = (periodo.anioHasta ?? "").Trim();
            string mesHasta = periodo.mesHasta ?? "";
            bool usaPeriodo = UsaAnioFiscal(idServicio) || tienePeriodoVisible();

            using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                return db.GTCLIENTESSERVICIOS.Any(a =>
                    a.sec != idVentaActual &&
                    a.idCliente == idCliente &&
                    a.idServicio == idServicio &&
                    (a.estado ?? "") != "ELIMINADO" &&
                    (a.estado ?? "") != "COTIZACION" &&
                    a.periodicidad == idPeriodicidad &&
                    (
                        !usaPeriodo ||
                        (
                            (a.anio ?? "") == anio &&
                            (a.mes ?? "") == mes &&
                            (a.anioHasta ?? "") == anioHasta &&
                            (a.mesHasta ?? "") == mesHasta
                        )
                    ));
            }
        }

        private static bool UsaAnioFiscal(int servicioId)
        {
            return servicioId == 97 || GestionTributaria.OrdenesDevolucionesService.EsServicioRentaId(servicioId);
        }

        private static bool EsAnioFiscalValido(DateTime? fecha)
        {
            return fecha.HasValue && fecha.Value.Year >= 2000 && fecha.Value.Year <= 2100;
        }

        private List<int> LeerPeriodosRentaSeleccionados()
        {
            var raw = new List<int>();
            if (hfRentaPeriodos != null && !string.IsNullOrWhiteSpace(hfRentaPeriodos.Value))
                raw.AddRange(GestionTributaria.ReclamoRentaPeriodosService.ParsearAnios(hfRentaPeriodos.Value));
            else if (EsAnioFiscalValido(txtProyeccionAnioFiscal.SelectedDate))
                raw.Add(txtProyeccionAnioFiscal.SelectedDate.Value.Year);
            else if (Request != null && Request.Form != null && int.TryParse(Convert.ToString(Request.Form["pgFiscalYearSelect"]).Trim(), out int anioForm) && anioForm >= 2000)
                raw.Add(anioForm);

            return GestionTributaria.ReclamoRentaPeriodosService.ValidarYNormalizarPeriodos(raw);
        }

        private void GuardarPeriodosRentaVentaSiAplica(int ventaId, int servicioId, int usuarioId)
        {
            if (ventaId <= 0 || !GestionTributaria.OrdenesDevolucionesService.EsReclamoRentaId(servicioId))
                return;
            var periodos = LeerPeriodosRentaSeleccionados();
            GestionTributaria.ReclamoRentaPeriodosService.GuardarPeriodosVenta(ventaId, periodos, usuarioId);
        }

        private string LeerAnioFiscalSeleccionado()
        {
            DateTime? fecha = txtProyeccionAnioFiscal.SelectedDate;
            if (!EsAnioFiscalValido(fecha))
                throw new InvalidOperationException("SELECCIONE UN AÑO FISCAL VÁLIDO PARA EL SERVICIO");
            return fecha.Value.Year.ToString(CultureInfo.InvariantCulture);
        }

        private void AplicarPeriodoVenta(Datos.GTCLIENTESSERVICIOS venta, bool soloCamposVisibles = false)
        {
            int servicioId = venta.idServicio.GetValueOrDefault();
            if (GestionTributaria.OrdenesDevolucionesService.EsReclamoRentaId(servicioId))
            {
                var periodos = LeerPeriodosRentaSeleccionados();
                venta.anio = periodos.First().ToString(CultureInfo.InvariantCulture);
                venta.anioHasta = periodos.Count > 1 ? periodos.Last().ToString(CultureInfo.InvariantCulture) : null;
                venta.mes = null;
                venta.mesHasta = null;
                return;
            }
            if (UsaAnioFiscal(servicioId))
            {
                venta.anio = LeerAnioFiscalSeleccionado();
                venta.mes = null;
                venta.anioHasta = null;
                venta.mesHasta = null;
                return;
            }
            if (!soloCamposVisibles || txtAnioInicio.Visible) venta.anio = txtAnioInicio.Text;
            if (soloCamposVisibles ? ddlMesInicio.Visible : ddlMesInicio.SelectedIndex > 0) venta.mes = ddlMesInicio.SelectedValue;
            if (!soloCamposVisibles || txtAnioFinal.Visible) venta.anioHasta = txtAnioFinal.Text;
            if (soloCamposVisibles ? ddlMesFinal.Visible : ddlMesFinal.SelectedIndex > 0) venta.mesHasta = ddlMesFinal.SelectedValue;
        }

        bool validarVenta(int idVentaActual, bool validarDuplicado, bool preanalisisDevolucion = false, bool guardarIncompleta = false)
        {
            if (idVentaActual <= 0)
            {
                Datos.GTSERVICIOS srvActual = ServicioSeleccionadoCotizacion();
                if (srvActual != null && EsServicioRetiradoComercial(srvActual.descripcion))
                {
                    mostrarMensaje("EL SERVICIO SELECCIONADO YA NO SE ENCUENTRA DISPONIBLE PARA NUEVAS VENTAS.");
                    return false;
                }
            }
            if (!ValidarPeriodicidadComercial()) return false;
            if (!ValidarDatosLegales())
                return false;

            if (txtNombreC.Entries.Count == 0)
            {
                mostrarMensaje("POR FAVOR, SELECCIONE UN CLIENTE");
                return false;
            }
            if (txtFechaVenta.SelectedDate == null)
            {
                mostrarMensaje("INGRESE FECHA DE LA VENTA");
                return false;
            }
            if (ObtenerCantidadVenta() <= 0)
            {
                mostrarMensaje("INGRESE UNA CANTIDAD VALIDA");
                return false;
            }
            if (txtFechaVenta.SelectedDate.Value.Date > DateTime.Today)
            {
                mostrarMensaje("LA FECHA DE VENTA NO PUEDE SER FUTURA");
                return false;
            }
            txtCotizacion.Text = (txtCotizacion.Text ?? string.Empty).Trim();
            lblNumProceso.Text = (lblNumProceso.Text ?? string.Empty).Trim();
            if (!EsModoCotizacion() && lblNumProceso.Text == string.Empty)
            {
                mostrarMensaje("INGRESE EL NÚMERO DEL PROCESO");
                return false;
            }
            if (v.validaNumInt(cbxVendedor2.SelectedValue) > 0 && v.validaNumInt(cbxVendedor2.SelectedValue) == v.validaNumInt(lblIdVendedor.Text))
            {
                mostrarMensaje("EL VENDEDOR COMPARTIDO NO PUEDE SER EL MISMO VENDEDOR PRINCIPAL");
                return false;
            }
            if (ddlServicioLinea.SelectedIndex == 0)
            {
                mostrarMensaje("SELECCIONE LINEA DE SERVICIO");
                return false;
            }
            if (ddlServicios.SelectedIndex == 0 || v.validaNumInt(ddlServicios.SelectedValue) == 0)
            {
                mostrarMensaje("SELECCIONE EL SERVICIO A REALIZAR");
                return false;
            }
            int idServValidarAuth = v.validaNumInt(ddlServicios.SelectedValue);
            if (!EsModoCotizacion()
                && GestionTributaria.AutorizacionNegociacionFirmadaService.EsServicioObligatorioAutorizacionFirmada(idServValidarAuth)
                && chkNegociacionConNumeros != null
                && chkNegociacionConNumeros.Checked)
            {
                int idCliValidarAuth = ObtenerClienteIdActualFormulario();
                var respaldoAuth = GestionTributaria.AutorizacionNegociacionFirmadaService.ObtenerRespaldoParaClienteVenta(
                    idCliValidarAuth, idVentaActual, AutorizacionFirmadaAtencionId);
                if (respaldoAuth == null)
                {
                    string msgAuth = "DEBE SUBIR LA AUTORIZACIÓN FIRMADA Y RESPALDARLA EN CLIENTE 360 ANTES DE GUARDAR LA VENTA CON NEGOCIACIÓN CON NÚMEROS.";
                    if (lblMensajeAutorizacionFirmada != null)
                        lblMensajeAutorizacionFirmada.Text = "<span style=\"color:#b91c1c; font-weight:600;\"><i class=\"fa fa-exclamation-triangle\"></i> " + Server.HtmlEncode(msgAuth) + "</span>";
                    mostrarMensaje(msgAuth);
                    return false;
                }
            }
            if (EsServicioFacturacionSeleccionado() && !ProveedorFacturacionElectronicaValido())
            {
                mostrarMensaje("SELECCIONE EL PROVEEDOR DE FACTURACIÓN ELECTRÓNICA");
                return false;
            }
            try { LeerFacturasRevision(); LeerVencimientoRevision(); }
            catch (InvalidOperationException ex) { mostrarMensaje(ex.Message); return false; }
            if (RequierePagoDeContadoSeleccionado())
                LimitarPagoAContado(ddlCondiciones);
            string errorSaldoEfact;
            if (!EsModoCotizacion() && !ValidarSaldoDocumentosEfactVenta(out errorSaldoEfact))
            {
                mostrarMensaje(errorSaldoEfact);
                return false;
            }
            if (EsFacturacionElectronicaSeleccionada())
                calculoTotal();
            SincronizarAnioFiscalDesdeFormulario();
            SincronizarValoresRentaDesdeFormulario();
            int idSrvPeriodo = v.validaNumInt(ddlServicios.SelectedValue);
            if (UsaAnioFiscal(idSrvPeriodo))
            {
                try
                {
                    if (GestionTributaria.OrdenesDevolucionesService.EsReclamoRentaId(idSrvPeriodo))
                        LeerPeriodosRentaSeleccionados();
                    else
                        LeerAnioFiscalSeleccionado();
                }
                catch (InvalidOperationException ex) { mostrarMensaje(ex.Message); return false; }
            }
            if (string.IsNullOrWhiteSpace(ddlCondiciones.SelectedValue))
            {
                mostrarMensaje("INGRESE CONDICI\u00d3N DE PAGO");
                return false;
            }
            if (ddlCondiciones.SelectedValue != CondicionContado
                && ddlCondiciones.SelectedValue != CondicionCredito
                && ddlCondiciones.SelectedValue != CondicionSinAnticipo)
            {
                mostrarMensaje("SELECCIONE UNA CONDICI\u00d3N DE PAGO V\u00c1LIDA");
                return false;
            }
            if (idVentaActual == 0 && !EsModoCotizacion() && !preanalisisDevolucion && pnlBancoPago.Visible &&
                (ddlCondiciones.SelectedValue == CondicionContado || ddlCondiciones.SelectedValue == CondicionCredito))
            {
                bool obligatorio = !EsContadoAlFinalizarSeleccionado() &&
                    RequiereComprobanteVenta(EsModoDevoluciones(), EsModoCotizacion(), ddlCondiciones.SelectedValue);
                txtBancoPago.Text = (txtBancoPago.Text ?? "").Trim();
                txtNumeroComprobante.Text = (txtNumeroComprobante.Text ?? "").Trim();
                string bancoPago = ObtenerBancoPago();
                if ((obligatorio && bancoPago.Length == 0) || bancoPago.Length > 80)
                {
                    mostrarMensaje("INGRESE EL BANCO PARA LA VENTA");
                    return false;
                }
                if ((obligatorio && txtNumeroComprobante.Text.Length == 0) || txtNumeroComprobante.Text.Length > 80)
                {
                    mostrarMensaje("INGRESE EL NÚMERO DE COMPROBANTE PARA LA VENTA");
                    return false;
                }
            }
            if (RequiereSeleccionInstitucion() && string.IsNullOrWhiteSpace(ddlInstitucionTramite.SelectedValue))
            {
                mostrarMensaje("SELECCIONE LA INSTITUCIÓN DEL TRÁMITE");
                return false;
            }
            if (!UsarPeriodicidadComercial() && ddlPeriodicidad.Visible && v.validaNumInt(ddlPeriodicidad.SelectedValue) == 0)
            {
                mostrarMensaje("INGRESE PERIODICIDAD");
                return false;
            }
            bool sinPrecioEnVenta = preanalisisDevolucion || EsServicioIvaEspecialSinPrecioVenta();
            if (!sinPrecioEnVenta && v.validaNum(txtValorSolicitar.Text) <= 0)
            {
                mostrarMensaje("INGRESE UN VALOR MAYOR A CERO");
                return false;
            }
            if (v.validaNum(txtExtra.Text) < 0)
            {
                mostrarMensaje("EL CARGO EXTRA NO PUEDE SER NEGATIVO");
                return false;
            }
            calculoTotal();
            if (!sinPrecioEnVenta && v.validaNum(lblTotal.Text) <= 0)
            {
                mostrarMensaje("EL TOTAL DEBE SER MAYOR A CERO");
                return false;
            }
            if (v.validaNum(txtAnticipo.Text) < 0)
            {
                mostrarMensaje("EL ANTICIPO NO PUEDE SER NEGATIVO");
                return false;
            }
            if (v.validaNum(txtAnticipo.Text) > v.validaNum(lblTotal.Text))
            {
                mostrarMensaje("EL ANTICIPO NO PUEDE SUPERAR EL TOTAL");
                return false;
            }
            if (ddlCondiciones.SelectedValue == CondicionCredito && !EsServicioDevolucionSeleccionado())
            {
                decimal totalCredito = v.validaNum(lblTotal.Text);
                decimal anticipoCredito = v.validaNum(txtAnticipo.Text);
                decimal anticipoMinimo = decimal.Round(totalCredito * PorcentajeMinimoAnticipoCredito, 2);
                bool creditoDevolucion = EsModoDevoluciones()
                    && !GestionTributaria.OrdenesDevolucionesService.EsTerceraEdad(ddlServicios.SelectedItem.Text);
                bool anticipoValido = preanalisisDevolucion || anticipoCredito >= anticipoMinimo;
                if (creditoDevolucion)
                    anticipoValido = GestionTributaria.OrdenesDevolucionesGestionService.CumpleAnticipoCredito(false,
                        ddlCondiciones.SelectedValue, totalCredito, anticipoCredito);
                if (!anticipoValido)
                {
                    mostrarMensaje(creditoDevolucion && totalCredito <= 0m
                        ? "PARA UNA VENTA A CRÉDITO DEFINA UN TOTAL MAYOR A CERO ANTES DE CALCULAR EL ANTICIPO"
                        : "PARA UNA VENTA A CR\u00c9DITO EL ANTICIPO M\u00cdNIMO ES EL 50% DEL TOTAL: $" + anticipoMinimo.ToString("N2"));
                    return false;
                }
            }
            if (txtFechaEntrega.SelectedDate != null && txtFechaEntrega.SelectedDate.Value.Date < txtFechaVenta.SelectedDate.Value.Date)
            {
                mostrarMensaje("LA FECHA DE ENTREGA NO PUEDE SER MENOR A LA FECHA DE VENTA");
                return false;
            }
            if (!sinPrecioEnVenta && txtValorReclamo.Visible && v.validaNum(txtValorReclamo.Text) <= 0)
            {
                mostrarMensaje("INGRESE EL VALOR DE RECLAMO");
                return false;
            }
            if (!sinPrecioEnVenta && txtTasa.Visible && (v.validaNum(txtTasa.Text) <= 0 || v.validaNum(txtTasa.Text) > 100))
            {
                mostrarMensaje("LA TASA DEBE SER MAYOR A 0 Y MENOR O IGUAL A 100");
                return false;
            }
            if (!sinPrecioEnVenta && EsDevolucionIvaConTasaEspecialSeleccionada()
                && !GestionTributaria.RepositorioTramitesService.EsServicioDeTramite(ServicioSeleccionadoCotizacion() == null ? string.Empty : ServicioSeleccionadoCotizacion().descripcion))
            {
                decimal tasaDevolucion = v.validaNum(txtTasa.Text);
                if (tasaDevolucion != 10m && tasaDevolucion != 9m)
                {
                    mostrarMensaje("LA TASA PARA ESTE SERVICIO DEBE SER 10% O 9% CON AUTORIZACION");
                    return false;
                }
                if (tasaDevolucion == 9m && (SolicitudTasa9Preparada == false || ObtenerColaboradorSolicitudTasa9() <= 0))
                {
                    mostrarMensaje("ENVIE LA SOLICITUD AL COLABORADOR ANTES DE APLICAR LA TASA DEL 9%");
                    return false;
                }
            }
            if (txtAnioInicio.Visible)
            {
                int anioInicio = v.validaNumInt(txtAnioInicio.Text);
                if (anioInicio < 1990 || anioInicio > DateTime.Today.Year + 2)
                {
                    mostrarMensaje("INGRESE UN A\u00d1O INICIAL V\u00c1LIDO");
                    return false;
                }
            }
            if (ddlMesInicio.Visible && ddlMesInicio.SelectedIndex == 0)
            {
                mostrarMensaje("INGRESE MES INICIAL");
                return false;
            }
            if (txtAnioFinal.Visible)
            {
                int anioFinal = v.validaNumInt(txtAnioFinal.Text);
                if (anioFinal < 1990 || anioFinal > DateTime.Today.Year + 2)
                {
                    mostrarMensaje("INGRESE UN A\u00d1O FINAL V\u00c1LIDO");
                    return false;
                }
            }
            if (ddlMesFinal.Visible && ddlMesFinal.SelectedIndex == 0)
            {
                mostrarMensaje("INGRESE MES FINAL");
                return false;
            }
            if ((txtAnioInicio.Visible || ddlMesInicio.Visible) && (txtAnioFinal.Visible || ddlMesFinal.Visible))
            {
                if (periodoValor(txtAnioFinal.Text, ddlMesFinal.SelectedValue) < periodoValor(txtAnioInicio.Text, ddlMesInicio.SelectedValue))
                {
                    mostrarMensaje("EL PER\u00cdODO FINAL NO PUEDE SER ANTERIOR AL INICIAL");
                    return false;
                }
                if (EsDevolucionIvaDiscapacidadOTerceraEdadSeleccionada())
                {
                    int meses = ((v.validaNumInt(txtAnioFinal.Text) - v.validaNumInt(txtAnioInicio.Text)) * 12)
                        + v.validaNumInt(ddlMesFinal.SelectedValue) - v.validaNumInt(ddlMesInicio.SelectedValue);
                    if (meses > 60)
                    {
                        mostrarMensaje("EL PER\u00cdODO M\u00c1XIMO PERMITIDO ES DE 60 MESES (5 A\u00d1OS)");
                        return false;
                    }
                }
            }
            if (!guardarIncompleta && !ValidarSeleccionRequisitos())
                return false;
            if (validarDuplicado && existeVentaDuplicada(idVentaActual))
            {
                mostrarMensaje("YA EXISTE UNA VENTA PARA ESTE CLIENTE, SERVICIO Y PER\u00cdODO");
                return false;
            }

            return true;
        }

        private int? ObtenerIdVendedorPrincipal()
        {
            int idVendedor = v.validaNumInt(lblIdVendedor.Text);
            return idVendedor > 0 ? (int?)idVendedor : null;
        }

        private int? ObtenerIdVendedorCompartido()
        {
            int idVendedor = v.validaNumInt(cbxVendedor2.SelectedValue);
            return idVendedor > 0 ? (int?)idVendedor : null;
        }

        private int? ObtenerIdEjecutivoCuenta()
        {
            int idEjecutivo = v.validaNumInt(ddlEjecutivoCuenta.SelectedValue);
            return idEjecutivo > 0 ? (int?)idEjecutivo : null;
        }

        void limpiarDespuesDeGuardar()
        {
            txtFacturasEmitir.Text = txtVencimientoServicio.Text = "";
            ViewState["DetallePeriodoManual"] = null;
            ViewState["VencimientoAutomatico"] = ViewState["DetallePeriodoAutomatico"] = null;
            string idCliente = lblIdCliente.Text;
            string vendedor = lblVendedor.Text;
            string idVendedor = lblIdVendedor.Text;
            string ejecutivo = lblEjecutivoCuenta.Text;
            string idEjecutivo = lblIdEjecutivoCuenta.Text;

            limpiar();

            if (EsModoDevoluciones() && pnlContabilidadVentasPanel != null)
                pnlContabilidadVentasPanel.Visible = false;

            lblIdCliente.Text = idCliente;
            lblVendedor.Text = vendedor;
            lblIdVendedor.Text = idVendedor;
            lblEjecutivoCuenta.Text = ejecutivo;
            lblIdEjecutivoCuenta.Text = idEjecutivo;
            try
            {
                if (v.validaNumInt(idEjecutivo) > 0)
                    ddlEjecutivoCuenta.SelectedValue = idEjecutivo;
            }
            catch
            {
            }
            if (v.validaNumInt(idCliente) > 0)
            {
                CargaGrid();
                cargarPeriodicidadServ();
            }
        }

        protected void Button2_Click(object sender, EventArgs e)
        {
            GuardarLoteServicios(EsModoCotizacion() ? "REGISTRADA" : VentasFlujoService.EstadoIncompleta);
        }
        void grabaVenta(string estado)
        {
            int idVenta = v.validaNumInt(lblIdVenta.Text);
            if (!validarVenta(idVenta, false))
                return;
            AplicarRestriccionesPagoServicio();
            calculoTotal();
            using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                Datos.GTCLIENTESSERVICIOS c = new Datos.GTCLIENTESSERVICIOS();

                c.fechaRegistro = txtFechaVenta.SelectedDate.Value;
                c.FechaVenta = txtFechaVenta.SelectedDate;
                c.NumCotizacion = txtCotizacion.Text;
                c.proceso = lblNumProceso.Text;

                c.total = v.validaNum(lblTotal.Text);

                c.iva = v.validaNum(lblValorIva.Text);
                c.anticipo = v.validaNum(txtAnticipo.Text);
                c.condicionesPago = v.validaNum(ddlCondiciones.SelectedValue).ToString();

                c.Especificaciones = txtEspecificaciones.Text;

                c.FechaEntrega = txtFechaEntrega.SelectedDate;

                c.idCliente = v.validaNumInt(txtNombreC.Entries[0].Value);
                c.idServicio = v.validaNumInt(ddlServicios.SelectedValue);
                c.institucion = UsaInstitucionSri() ? GestionTributaria.OrdenesDevolucionesService.InstitucionSri
                    : (RequiereSeleccionInstitucion() ? ddlInstitucionTramite.SelectedValue : null);
                c.idVendedor1 = ObtenerIdVendedorPrincipal();
                c.idVendedor2 = ObtenerIdVendedorCompartido();
                c.porcentajeIva = PorcentajeIvaCotizacionActual();
                c.aprobacion = "NO AUTORIZADO";
                lblAprobado.Text = "NO AUTORIZADO";
                c.estadoAprobado = estado;
                c.estadoEliminado = "NO";

                c.valor = v.validaNum(txtValorSolicitar.Text);
                c.rebaja = ObtenerDescuentoPorcentaje().ToString(CultureInfo.InvariantCulture);

                AplicarPeriodoVenta(c);
                PrepararDetalleProveedorFacturacionElectronica();
                c.Detalle = txtDetalle.Text;
                c.cargoExtra = v.validaNum(txtExtra.Text);
                c.lineaServicio = ddlServicioLinea.SelectedValue;
                int idUser = (int)Session["userId"];
                c.idUser = idUser;
                if (lblPagoCoord.Text == "N")
                    c.estado = "PROCESADO";
                else
                    c.estado = "COORDINADORC";
                c.periodicidad = PeriodicidadComercialParaGuardar();
                string servName1 = ddlServicios.SelectedItem != null ? ddlServicios.SelectedItem.Text.Trim().ToUpper() : "";
                if (!UsarPeriodicidadComercial() && (servName1 == "DECLARACION RENTA" || servName1 == "ANEXO GASTOS PERSONALES"))
                {
                    foreach (ListItem item in ddlPeriodicidad.Items)
                    {
                        if (item.Text.ToUpper() == "ANUAL")
                        {
                            c.periodicidad = v.validaNumInt(item.Value);
                            break;
                        }
                    }
                }
                c.idEjecutivoCuenta = ObtenerIdEjecutivoCuenta();
                c.TasaDevolucion = v.validaNum(txtTasa.Text);
                c.valorReclamo = v.validaNum(txtValorReclamo.Text);
                c.estadoProceso = 2;
                c.vendido = false;
                db.GTCLIENTESSERVICIOS.Add(c);
                db.SaveChanges();
                GuardarCantidadVenta(c.sec, ObtenerCantidadVenta());
                GuardarDatosRevisionVenta(c.sec);
                //if (v.validaNum(txtAnticipo.Text) > 0)
                //{
                //    grabaPago(c.sec);
                //}
                grabaRequisitos(c.sec);
                GuardarDocumentoDevolucionSiExiste(c.sec);
                GuardarPeriodosRentaVentaSiAplica(c.sec, c.idServicio.GetValueOrDefault(), idUser);
                string mensajeFlujoAnalisis = "Venta en flujo, Cliente: " + txtNombreC.Entries[0].Text + " valor: " + lblSaldo.Text + "";
                if (estado == "Espera")
                {
                    mensajeFlujoAnalisis = "Venta en espera, Cliente: " + txtNombreC.Entries[0].Text + " valor: " + lblSaldo.Text + "";
                    notificarAnalisisFlujoVenta(c.sec, mensajeFlujoAnalisis);
                }
                if (estado != "Espera")
                {
                    notificarAnalisisFlujoVenta(c.sec, mensajeFlujoAnalisis);
                    if (ddlCondiciones.SelectedValue == "1" && !ServicioActualRequiereContrato() && !EsModoDevoluciones())
                    {
                        //grabaFlujoEstado(c.sec);
                        int idCobranza = db.Usuario.First(a => a.cobranza == true).usu_secuencial;
                        mensajeCobranza(idCobranza, "Ingreso de venta pago efectivo, Cliente: " + txtNombreC.Entries[0].Text + " valor: " + lblSaldo.Text + "");
                    }
                    if (ddlCondiciones.SelectedValue == "2")
                    {
                        //grabaFlujoEstadoCredito(c.sec);
                        mensajeCoordinador(c.sec, "Ingreso de venta pago cr\u00e9dito, Cliente: " + txtNombreC.Entries[0].Text + " valor: " + lblSaldo.Text + "");
                    }
                }
                VerificarPopUpRecargaEfact(c.sec, estado);
                // Mensaje o popup gestionado por VerificarPopUpRecargaEfact
            }
        }
        void grabaPago(int idVenta)
        {
            using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                int idUSer = v.validaNumInt(Session["userId"].ToString());
                int id = v.validaNumInt(lblPago.Text);
                Datos.GTPAGOS p = new Datos.GTPAGOS();
                Boolean graba = false;
                try
                {
                    p = db.GTPAGOS.Single(a => a.sec == id);
                }
                catch
                {
                    graba = true;
                }


                p.codigo = txtNombreC.Entries[0].Value;
                p.fecha = txtFechaVenta.SelectedDate.Value;
                try
                {
                    p.idCliente = v.validaNumInt(txtNombreC.Entries[0].Value);
                }
                catch
                {
                    p.idCliente = 0;
                }
                p.nombre = txtNombreC.Entries[0].Text;
                p.origen = "ANTICIPO";
                p.numComprobante = "";
                p.idUser = idUSer;
                p.estado = "CREADO";
                p.tipo = "";
                p.valor = v.validaNum(txtAnticipo.Text);
                p.idClienteServicio = idVenta;
                if (graba == true)
                    db.GTPAGOS.Add(p);

                db.SaveChanges();
            }
        }
        protected void cbxServicios_SelectedIndexChanged(object sender, EventArgs e)
        {
            LimpiarPeriodicidadComercialTemporal();
            if (txtNombreC.Entries.Count == 0)
            {
                ScriptManager.RegisterClientScriptBlock(this, GetType(), "msgbox", "alert('POR FAVOR, SELECCIONE UN CLIENTE');", true);
                LimpiarCamposServicioActual(true);
                return;
            }

            LimpiarCamposServicioActual(false);
            cargaCamposRequisitos();
            ConfigurarContratoServicio(false, 0);
            cargaFechaEntrega();
            AplicarReglaCotizacionSeleccionada(true);
            actualizarVisibilidadPanelPeriodos();
            AplicarRestriccionesPagoServicio();
            ConfigurarPanelLegal();
            ConfigurarDesgloseServicio(IdLineaCotizada > 0 ? IdLineaCotizada : v.validaNumInt(lblIdVenta.Text));
            calculoTotal();
            ConfigurarBotonesYPreciosDevolucion();
            txtDetalle.Text = string.Empty;
            txtDetalle.ReadOnly = false;
            ActualizarDetalleServicioElectronicoSeleccionado();
        }
        protected void txtTasa_TextChanged(object sender, EventArgs e)
        {
            calculaTasa(sender == txtValorReclamo);
        }
        void calculaTasa()
        {
            calculaTasa(false);
        }
        void calculaTasa(bool actualizarTasaDesdeMonto)
        {
            Datos.GTSERVICIOS servicio = ServicioSeleccionadoCotizacion();
            bool esRetencionIva = EsDevolucionRetencionIva(servicio);
            bool esRentaDefinitiva = (EsModoVentaDefinitivaDevolucion() || EsContinuacionPreanalisisIvaFavorableValida()) && EsServicioRentaSeleccionado();
            if (EsDevolucionIvaConTasaEspecial(servicio)
                && !GestionTributaria.RepositorioTramitesService.EsServicioDeTramite(servicio == null ? string.Empty : servicio.descripcion))
            {
                txtTasa.Text = SolicitudTasa9Preparada ? "9" : "10";
            }
            else if (servicio != null && actualizarTasaDesdeMonto
                && (esRetencionIva || esRentaDefinitiva || !GestionTributaria.RepositorioTramitesService.EsServicioDeTramite(servicio.descripcion)))
            {
                decimal monto = v.validaNum(txtValorReclamo.Text);
                decimal tasa = EsVentaDefinitivaConAutorizacionTarifa()
                    ? GestionTributaria.CambioTarifaAutorizacionService.ObtenerEstadoTarifaParaVenta(db, servicio.idServicio, VentaDefinitivaDevolucionId, monto).TarifaAplicable
                    : esRentaDefinitiva
                        ? GestionTributaria.OrdenesDevolucionesGestionService.ObtenerTasaReclamoRenta(db, servicio, monto)
                        : TasaPorMontoCotizacion(servicio, monto);
                if (tasa > 0m)
                    txtTasa.Text = FormatoCotizacion(tasa);
                else if (esRetencionIva)
                    txtTasa.Text = string.Empty;
            }

            decimal precioBase = v.validaNum(txtValorReclamo.Text) * v.validaNum(txtTasa.Text) / 100m;
            txtValorSolicitar.Text = FormatoCotizacion(decimal.Round(precioBase, 2, RedondeoImportesVenta()));
            calcularValorTarifa();
        }
        protected DropDownList ddlTipoRequisitosFirma;
        protected Button btnCambiarTipoRequisitosFirma;

        private bool ConfigurarGrupoRequisitosFirma(string tipoCliente, int ventaId)
        {
            bool firma = ddlServicios.SelectedItem != null && ddlServicios.SelectedItem.Text.IndexOf("FIRMA", StringComparison.OrdinalIgnoreCase) >= 0;
            ddlTipoRequisitosFirma.Visible = firma;
            btnCambiarTipoRequisitosFirma.Visible = false;
            if (!firma) return false;
            string contexto = lblIdCliente.Text + ":" + ddlServicios.SelectedValue;
            if (!string.Equals(Convert.ToString(ViewState["FirmaRequisitosContexto"]), contexto, StringComparison.Ordinal))
            {
                ddlTipoRequisitosFirma.SelectedValue = ventaId > 0
                    ? GestionTributaria.VentaRevisionService.TipoRequisitosFirma(ventaId)
                    : (tipoCliente == "2" ? "EMPRESA" : "NATURAL");
                ViewState["FirmaRequisitosContexto"] = contexto;
            }
            btnCambiarTipoRequisitosFirma.Text = ddlTipoRequisitosFirma.SelectedValue == "NATURAL" ? "Cambiar a persona jurídica" : "Cambiar a persona natural";
            pnlRequisitos.Visible = true;
            return true;
        }

        protected void TipoRequisitosFirma_Changed(object sender, EventArgs e)
        {
            if (sender == btnCambiarTipoRequisitosFirma)
                ddlTipoRequisitosFirma.SelectedValue = ddlTipoRequisitosFirma.SelectedValue == "NATURAL" ? "EMPRESA" : "NATURAL";
            rdgRequisitos.DataSource = AspxMvc.GestionTributaria.VentaRevisionService.RequisitosFirmaServicio(db,
                v.validaNumInt(ddlServicios.SelectedValue), ddlTipoRequisitosFirma.SelectedValue);
            rdgRequisitos.DataBind();
            MarcarRequisitosNoAplicaPorDefecto();
            btnCambiarTipoRequisitosFirma.Text = ddlTipoRequisitosFirma.SelectedValue == "NATURAL" ? "Cambiar a persona jurídica" : "Cambiar a persona natural";
        }
        void cargaCamposRequisitos(int ventaId = 0)
        {
            if (ddlMesInicio.Items.FindByValue("13") == null || ddlMesFinal.Items.FindByValue("13") == null)
                cargaTipoPeriodo();
            rdgRequisitos.DataSource = new requisitoLista[0];
            rdgRequisitos.DataBind();
            if (lblDetalleTitle != null) lblDetalleTitle.InnerText = "Detalle del Servicio:";
            if (lblDetalleHelp != null) lblDetalleHelp.Style["display"] = "none";
            if (txtDetalle != null) txtDetalle.Attributes.Remove("placeholder");
            if (divEspecificaciones != null) divEspecificaciones.Visible = true;
            if (lblFechaEntregaTitle != null) lblFechaEntregaTitle.InnerText = "Fecha de entrega:";
            
            if (divDevolucionFechaInicio != null) divDevolucionFechaInicio.Visible = false;
            if (divDevolucionFechaFin != null) divDevolucionFechaFin.Visible = false;
            if (pnlDevolucionInfo != null) pnlDevolucionInfo.Visible = false;
            if (divDetalleHeaderDevolucion != null) divDetalleHeaderDevolucion.Style["display"] = "flex";
            if (divProyeccionAnioFiscal != null)
            {
                divProyeccionAnioFiscal.Visible = false;
                divProyeccionAnioFiscal.Attributes["class"] = "form-item mt-3";
            }
            if (divValorSaldoFavorEstimado != null) divValorSaldoFavorEstimado.Visible = false;
            if (pnlDocumentosDevolucion != null) pnlDocumentosDevolucion.Visible = false;
            if (btnSubirDocumentoDevolucion != null) btnSubirDocumentoDevolucion.Visible = false;

            lblAnioHasta.Visible = false;
            lblMesInicio.Visible = false;
            txtAnioInicio.Visible = false;
            pnlRequisitos.Visible = false;
            lblPeriodo.Visible = false;
            ddlMesInicio.Visible = false;
            lblAnioInicio.Visible = false;
            lblMesHasta.Visible = false;
            ddlMesFinal.Visible = false;
            lblAnioHasta.Visible = false;
            txtAnioFinal.Visible = false;

            using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                int idServicio = v.validaNumInt(ddlServicios.SelectedValue);
                if (idServicio <= 0)
                    return;

                //var p = db.GTSERVICIOSAREAS.Where(a => a.idServicio == idServicio && a.tipo == "campo");
                //foreach (var a in p)
                //{
                //    lblPeriodo.Visible = true;
                //    if (a.area == "aÃ±o")
                //    {
                //        lblAnioInicio.Visible = true;
                //        txtAnioInicio.Visible = true;
                //    }
                //    if (a.area == "mes")
                //    {
                //        lblMesInicio.Visible = true;
                //        ddlMesInicio.Visible = true;
                //    }
                //}
                var p = db.GTSERVICIOS.FirstOrDefault(a => a.idServicio == idServicio);
                if (p == null)
                    return;

                if (p.anioDesde == true)
                {
                    lblAnioInicio.Visible = true;
                    txtAnioInicio.Visible = true;
                    lblPeriodo.Visible = true;
                }
                if (p.anioHasta == true)
                {
                    lblAnioHasta.Visible = true;
                    txtAnioFinal.Visible = true;
                    lblPeriodo.Visible = true;
                }
                if (p.mesDesde == true)
                {
                    lblMesInicio.Visible = true;
                    ddlMesInicio.Visible = true;
                    lblPeriodo.Visible = true;
                }
                if (p.mesHasta == true)
                {
                    lblMesHasta.Visible = true;
                    ddlMesFinal.Visible = true;
                    lblPeriodo.Visible = true;
                }
                
                string srvNombre = ddlServicios.SelectedItem != null ? ddlServicios.SelectedItem.Text.Trim().ToUpper() : "";
                if (NormalizarTextoCotizacion(srvNombre) == "FACTURACION ELECTRONICA" || NormalizarTextoCotizacion(srvNombre) == "PAQUETE DE FACTURACION" || srvNombre.StartsWith("FACTURACION ELECTRONICA - EMISI") || srvNombre == "FIRMA ELECTRONICA")
                {
                    pnlPeriodosContenedor.Visible = false;
                    lblPeriodo.Visible = false;
                    lblAnioInicio.Visible = false;
                    txtAnioInicio.Visible = false;
                    lblMesInicio.Visible = false;
                    ddlMesInicio.Visible = false;
                    lblAnioHasta.Visible = false;
                    txtAnioFinal.Visible = false;
                    lblMesHasta.Visible = false;
                    ddlMesFinal.Visible = false;
                }
                else
                {
                    pnlPeriodosContenedor.Visible = lblPeriodo.Visible;
                }

                if (EsSolicitudPreanalisisRetencionIva())
                {
                    if (divEspecificaciones != null) divEspecificaciones.Visible = true;
                }
                
                if (srvNombre == "ASESORIA MUNICIPAL" || srvNombre == "BAJA DE OBLIGACIONES MUNICIPALES" || srvNombre == "SOLICITUD DE PRESCRIPCION" || srvNombre == "OBTENCION CLAVE MUNICIPIO")
                {
                    if (pnlPeriodosContenedor != null) pnlPeriodosContenedor.Visible = false;
                    lblPeriodo.Visible = false;
                    lblAnioInicio.Visible = false;
                    txtAnioInicio.Visible = false;
                    lblMesInicio.Visible = false;
                    ddlMesInicio.Visible = false;
                    lblAnioHasta.Visible = false;
                    txtAnioFinal.Visible = false;
                    lblMesHasta.Visible = false;
                    ddlMesFinal.Visible = false;
                }
                
                if (!UsarPeriodicidadComercial() && (srvNombre == "DECLARACION RENTA" || srvNombre == "ANEXO GASTOS PERSONALES"))
                {
                    foreach (ListItem item in ddlPeriodicidad.Items)
                    {
                        if (item.Text.ToUpper() == "ANUAL")
                        {
                            ddlPeriodicidad.SelectedValue = item.Value;
                            break;
                        }
                    }
                }
                
                if (srvNombre == "OTROS SERVICIOS")
                {
                    if (lblDetalleTitle != null) lblDetalleTitle.InnerHtml = "Observaciones / Detalle de la declaración <span class=\"required-mark\">*</span>";
                    if (lblDetalleHelp != null) 
                    {
                        lblDetalleHelp.InnerText = "Describa el tipo de declaración, normativa aplicable o cualquier detalle relevante que permita identificar y ejecutar correctamente el servicio.";
                        lblDetalleHelp.Style["display"] = "block";
                    }
                    if (txtDetalle != null) txtDetalle.Attributes["placeholder"] = "Ejemplo: Declaración de ICE, Impuesto a la Salida de Divisas, Impuesto a los Consumos Especiales, etc.";
                    if (divEspecificaciones != null) divEspecificaciones.Visible = false;
                    if (lblFechaEntregaTitle != null) lblFechaEntregaTitle.InnerText = "Fecha de entrega:";
                    if (pnlPeriodosContenedor != null) pnlPeriodosContenedor.Visible = false;
                }
                
                if (srvNombre == "DEVOLUCION IVA DISCAPACITADOS" || srvNombre == "DEVOLUCION DE IVA DISCAPACITADOS" || srvNombre == "DEVOLUCIÓN DE IVA DISCAPACITADOS" ||
                    srvNombre == "DEVOLUCION IVA TERCERA EDAD" || srvNombre == "DEVOLUCION DE IVA TERCERA EDAD" || srvNombre == "DEVOLUCIÓN DE IVA TERCERA EDAD" ||
                    srvNombre == "RECLAMO DE IVA NATURALES" || srvNombre == "DEVOLUCION DE RETENCION EN LA FUENTE DE IVA NATURALES")
                {
                    bool esDevolucionEspecial = srvNombre.Contains("DISCAPACITADOS") || srvNombre.Contains("TERCERA EDAD");
                    if (divDevolucionFechaInicio != null) divDevolucionFechaInicio.Visible = false;
                    if (divDevolucionFechaFin != null) divDevolucionFechaFin.Visible = false;
                    if (pnlDevolucionInfo != null) pnlDevolucionInfo.Visible = esDevolucionEspecial;
                    if (divDetalleHeaderDevolucion != null) divDetalleHeaderDevolucion.Style["display"] = "flex";
                    if (lblDetalleTitle != null) lblDetalleTitle.InnerHtml = "Detalle del servicio / Alcance <span style=\"color:red;\">*</span>";
                    if (divEspecificaciones != null) divEspecificaciones.Visible = false;

                    if (pnlPeriodosContenedor != null) pnlPeriodosContenedor.Visible = true;
                    if (lblPeriodo != null) lblPeriodo.Visible = true;
                    if (lblDesde != null)
                    {
                        lblDesde.Text = "Desde: *";
                        lblDesde.Visible = true;
                    }
                    if (lblHasta != null)
                    {
                        lblHasta.Text = "Hasta: *";
                        lblHasta.Visible = true;
                    }
                    if (lblAnioInicio != null) lblAnioInicio.Visible = true;
                    if (txtAnioInicio != null) txtAnioInicio.Visible = true;
                    if (lblMesInicio != null) lblMesInicio.Visible = true;
                    if (ddlMesInicio != null) ddlMesInicio.Visible = true;
                    if (lblAnioHasta != null) lblAnioHasta.Visible = true;
                    if (txtAnioFinal != null) txtAnioFinal.Visible = true;
                    if (lblMesHasta != null) lblMesHasta.Visible = true;
                    if (ddlMesFinal != null) ddlMesFinal.Visible = true;
                    if (EsSolicitudPreanalisisRetencionIva() && divEspecificaciones != null)
                        divEspecificaciones.Visible = true;
                    if (esDevolucionEspecial)
                    {
                        ListItem semestreInicio = ddlMesInicio.Items.FindByValue("13");
                        if (semestreInicio != null) ddlMesInicio.Items.Remove(semestreInicio);
                        semestreInicio = ddlMesInicio.Items.FindByValue("14");
                        if (semestreInicio != null) ddlMesInicio.Items.Remove(semestreInicio);
                        ListItem semestreFin = ddlMesFinal.Items.FindByValue("13");
                        if (semestreFin != null) ddlMesFinal.Items.Remove(semestreFin);
                        semestreFin = ddlMesFinal.Items.FindByValue("14");
                        if (semestreFin != null) ddlMesFinal.Items.Remove(semestreFin);
                    }
                    
                    if (txtDetalle != null && string.IsNullOrEmpty(txtDetalle.Text)) 
                    {
                        if (srvNombre.Contains("TERCERA EDAD"))
                        {
                            txtDetalle.Text = "Elaboración y presentación del reclamo de devolución de IVA para personas de la tercera edad, de acuerdo con la normativa vigente.";
                        }
                        else if (srvNombre == "RECLAMO DE IVA NATURALES" || srvNombre == "DEVOLUCION DE RETENCION EN LA FUENTE DE IVA NATURALES")
                        {
                            txtDetalle.Text = "Elaboración y presentación del reclamo de devolución de IVA para personas naturales, incluyendo el análisis de las declaraciones del periodo, la base de retenciones y la documentación de soporte requerida, conforme a la normativa tributaria vigente.";
                        }
                        else
                        {
                            txtDetalle.Text = "Elaboración y presentación del reclamo de devolución de IVA para personas con discapacidad, de acuerdo con la normativa vigente.";
                        }
                    }
                }
                
                if (srvNombre == "PROYECCION DE GASTOS" || srvNombre == "PROYECCIÓN DE GASTOS" || srvNombre == "PROYECCION GASTOS")
                {
                    if (divProyeccionAnioFiscal != null) divProyeccionAnioFiscal.Visible = true;
                    if (divDetalleHeaderDevolucion != null) divDetalleHeaderDevolucion.Style["display"] = "flex";
                    if (lblDetalleTitle != null) lblDetalleTitle.InnerHtml = "Detalle del servicio / Alcance <span style=\"color:red;\">*</span>";
                    if (divEspecificaciones != null) divEspecificaciones.Visible = false;
                    if (pnlPeriodosContenedor != null) pnlPeriodosContenedor.Visible = false;
                    if (txtDetalle != null && string.IsNullOrEmpty(txtDetalle.Text))
                    {
                        txtDetalle.Text = "Elaboracion y presentacion de la proyeccion de gastos personales del contribuyente, optimizando el calculo de deducciones y cargas familiares, conforme a la normativa tributaria ecuatoriana vigente para el anio fiscal seleccionado.";
                    }
                }

                bool esRentaNaturales = srvNombre == "RECLAMO DE RENTA NATURALES" || srvNombre == "RECLAMO RENTA NATURALES";
                bool esRentaEmpresas = srvNombre == "RECLAMO DE RENTA EMPRESAS" || srvNombre == "RECLAMO RENTA EMPRESAS";
                if (esRentaNaturales || esRentaEmpresas)
                {
                    if (divProyeccionAnioFiscal != null)
                    {
                        divProyeccionAnioFiscal.Visible = true;
                        divProyeccionAnioFiscal.Attributes["class"] = "form-item mt-3 renta-year-only";
                    }
                    if (divValorSaldoFavorEstimado != null)
                    {
                        divValorSaldoFavorEstimado.Visible = true;
                        divValorSaldoFavorEstimado.Attributes["style"] = "display:none !important;";
                    }
                    if (divDetalleHeaderDevolucion != null) divDetalleHeaderDevolucion.Style["display"] = "flex";
                    if (lblDetalleTitle != null) lblDetalleTitle.InnerHtml = "Detalle del servicio / Alcance <span style=\"color:red;\">*</span>";
                    if (divEspecificaciones != null) divEspecificaciones.Visible = false;
                    if (pnlPeriodosContenedor != null) pnlPeriodosContenedor.Visible = false;
                    
                    if (lblAnioInicio != null) lblAnioInicio.Visible = false;
                    if (txtAnioInicio != null) txtAnioInicio.Visible = false;
                    if (lblAnioHasta != null) lblAnioHasta.Visible = false;
                    if (txtAnioFinal != null) txtAnioFinal.Visible = false;
                    if (lblMesInicio != null) lblMesInicio.Visible = false;
                    if (ddlMesInicio != null) ddlMesInicio.Visible = false;
                    if (lblMesHasta != null) lblMesHasta.Visible = false;
                    if (ddlMesFinal != null) ddlMesFinal.Visible = false;
                    if (lblPeriodo != null) lblPeriodo.Visible = false;

                    if (txtDetalle != null && string.IsNullOrEmpty(txtDetalle.Text))
                    {
                        txtDetalle.Text = esRentaNaturales
                            ? "Elaboracion y presentacion del reclamo de devolucion del Impuesto a la Renta para personas naturales, incluyendo el analisis de la declaracion base de retenciones de renta y la documentacion de soporte requerida, conforme a la normativa tributaria vigente."
                            : "Elaboracion y presentacion del reclamo de devolucion del Impuesto a la Renta para personas juridicas / empresas, incluyendo el analisis de la declaracion base de retenciones de renta y la documentacion de soporte requerida, conforme a la normativa tributaria vigente.";
                    }
                }
                
                if (srvNombre == "REPORTE DE INGRESOS Y EGRESOS" || srvNombre == "REPORTE INGRESOS Y EGRESOS")
                {
                    if (pnlPeriodosContenedor != null) pnlPeriodosContenedor.Visible = true;
                    if (lblAnioInicio != null) lblAnioInicio.Visible = false;
                    if (txtAnioInicio != null) txtAnioInicio.Visible = true;
                    
                    if (lblMesInicio != null) lblMesInicio.Visible = false;
                    if (ddlMesInicio != null) ddlMesInicio.Visible = true;
                    
                    if (lblMesHasta != null) lblMesHasta.Visible = false;
                    if (ddlMesFinal != null) ddlMesFinal.Visible = true;
                    
                    // Asegurar que txtAnioFinal no estorbe
                    if (txtAnioFinal != null) txtAnioFinal.Visible = false;
                    if (lblAnioHasta != null) lblAnioHasta.Visible = false;
                    if (lblPeriodo != null) lblPeriodo.Visible = false;
                    if (lblDesde != null) lblDesde.Visible = false;
                    if (lblHasta != null) lblHasta.Visible = false;

                    if (ddlPeriodicidad != null) ddlPeriodicidad.Visible = true;

                    if (divDetalleHeaderDevolucion != null) divDetalleHeaderDevolucion.Style["display"] = "flex";
                    if (lblDetalleTitle != null) lblDetalleTitle.InnerHtml = "Detalle del servicio / Alcance";
                    if (divEspecificaciones != null) divEspecificaciones.Visible = true;
                    if (pnlCantidadServicio != null) pnlCantidadServicio.Visible = false;
                    if (divProyeccionAnioFiscal != null)
            {
                divProyeccionAnioFiscal.Visible = false;
                divProyeccionAnioFiscal.Attributes["class"] = "form-item mt-3";
            }
            if (divValorSaldoFavorEstimado != null) divValorSaldoFavorEstimado.Visible = false;
                    if (pnlDeclaracionIva != null) pnlDeclaracionIva.Visible = false;
                    
                    if (txtDetalle != null && string.IsNullOrEmpty(txtDetalle.Text))
                    {
                        txtDetalle.Text = "Elaboración y presentación del Reporte de Ingresos y Egresos (Mensual), conforme a los registros contables y requerimientos de la autoridad tributaria, incluyendo conciliación de cuentas y validación de soportes documentales.";
                    }
                }

                // Evita mostrar el panel decorativo cuando ningún campo de período aplica al servicio.
                // Así los servicios municipales y cualquier otro servicio sin año/mes no dejan un recuadro vacío.
                if (pnlPeriodosContenedor != null)
                    pnlPeriodosContenedor.Visible = tienePeriodoVisible();
                
                if (pnlNominaBasicoInfo != null)
                    pnlNominaBasicoInfo.Visible = (srvNombre == "NOMINA PAQUETE BASICO");
                
                if (pnlNominaIdealInfo != null)
                    pnlNominaIdealInfo.Visible = (srvNombre == "NOMINA PAQUETE IDEAL");
                
                if (pnlNominaPremiumInfo != null)
                    pnlNominaPremiumInfo.Visible = (srvNombre == "NOMINA PAQUETE PREMIUM");
                
                var r = db.GTSERVICIOSAREAS.Where(a => a.idServicio == idServicio && a.tipo == "requisito");
                int tamano = r.Count();
                List<requisitoLista> lr = new List<requisitoLista>();
                int idCli = v.validaNumInt(lblIdCliente.Text);
                string tipoCliente = db.CLIENTES.Single(a => a.codCliente == idCli).tipo_cliente;
                bool firma = ConfigurarGrupoRequisitosFirma(tipoCliente, ventaId);
                if (firma) { lr = AspxMvc.GestionTributaria.VentaRevisionService.RequisitosFirmaServicio(db, idServicio, ddlTipoRequisitosFirma.SelectedValue); tamano = lr.Count; }
                foreach (var a in r.Where(item => !firma))
                {
                    requisitoLista l = new requisitoLista();

                    l.Id = v.validaNumInt(a.area);
                    try
                    {
                        if (idServicio == 55)
                        {
                            if (tipoCliente == "1")
                                l.Descripcion = db.GTSERVICIOREQUISITOS.Single(b => b.sec == l.Id && b.tipo == "NATURAL").requisito;
                            else
                                l.Descripcion = db.GTSERVICIOREQUISITOS.Single(b => b.sec == l.Id && b.tipo == "EMPRESA").requisito;
                        }
                        else
                        {
                            l.Descripcion = db.GTSERVICIOREQUISITOS.Single(b => b.sec == l.Id && b.tipo == "NATURAL").requisito;
                        }
                        lr.Add(l);
                    }
                    catch
                    {

                    }


                }
                try
                {
                    if (srvNombre == "RECLAMO DE IVA NATURALES" || srvNombre == "DEVOLUCION DE RETENCION EN LA FUENTE DE IVA NATURALES")
                    {
                        lr.Clear();
                        lr.Add(new requisitoLista() { Id = 1, Descripcion = "Declaraciones de IVA" });
                        lr.Add(new requisitoLista() { Id = 2, Descripcion = "Base de retenciones de IVA" });
                        lr.Add(new requisitoLista() { Id = 3, Descripcion = "Cédula de identidad" });
                        lr.Add(new requisitoLista() { Id = 4, Descripcion = "Papeleta de votación" });
                    }
                    else if (srvNombre == "RECLAMO DE RENTA NATURALES" || srvNombre == "RECLAMO RENTA NATURALES")
                    {
                        lr.Clear();
                        lr.Add(new requisitoLista() { Id = 1, Descripcion = "Declaración Base de retenciones de renta" });
                        lr.Add(new requisitoLista() { Id = 2, Descripcion = "Cédula de identidad" });
                        lr.Add(new requisitoLista() { Id = 3, Descripcion = "Papeleta de votación" });
                    }
                    else if (srvNombre == "NOMINA PAQUETE BASICO")
                    {
                        lr.Clear();
                    }
                    else if (srvNombre == "NOMINA PAQUETE IDEAL")
                    {
                        lr.Clear();
                    }
                    else if (srvNombre == "IGUALACION CONTABLE")
                    {
                        lr.Clear();
                    }
                    else if (srvNombre == "NOMINA PAQUETE PREMIUM")
                    {
                        lr.Clear();
                    }
                    else if (srvNombre == "ELABORACION ACTA FINIQUITO" || srvNombre == "ELABORACION DE CONTRATO TRABAJO" || srvNombre == "LEGALIZACION ACTA FINIQUITO" || srvNombre == "LEGALIZACION CONTRATO TRABAJO" || srvNombre == "AVISO DE ENTRADA IESS" || srvNombre == "AVISO DE SALIDA IESS" || srvNombre == "UNICAMENTE PLANILLA IESS" || srvNombre == "UNICAMENTE ROLES DE PAGO")
                    {
                        lr.Clear();
                    }

                    if (srvNombre.Contains("ANEXO") && srvNombre.Contains("PATRIMONIAL"))
                    {
                        lr.Clear();
                        lr.Add(new requisitoLista() { Id = 1, Descripcion = "Información de los activos" });
                        lr.Add(new requisitoLista() { Id = 2, Descripcion = "Información de pasivos" });
                        lr.Add(new requisitoLista() { Id = 3, Descripcion = "Información patrimonial anterior" });
                        lr.Add(new requisitoLista() { Id = 4, Descripcion = "Información de cónyuge" });
                    }



                    if (!EsSolicitudPreanalisisReclamo() && lr.Count > 0 && srvNombre != "BAJA DE OBLIGACIONES MUNICIPALES" && !srvNombre.Contains("PATENTE") && srvNombre != "LICENCIA LUAE" && srvNombre != "OBTENCION CLAVE MUNICIPIO")
                    {
                        pnlRequisitos.Visible = true;
                        
                        if (GestionTributaria.OrdenesDevolucionesService.EsServicioDevolucionId(idServicio))
                        {
                            foreach (var requisito in lr) requisito.Descripcion = GestionTributaria.VentaRevisionService.RequisitoDevolucion(requisito.Descripcion);
                        }
                        rdgRequisitos.DataSource = lr;
                        rdgRequisitos.DataBind();
                        if (srvNombre.Contains("ANEXO") && srvNombre.Contains("PATRIMONIAL"))
                            MarcarRequisitosSiPorDefecto();
                        else
                            MarcarRequisitosNoAplicaPorDefecto();
                    }

                    if (EsServicioDevolucionSeleccionado() && !EsSolicitudPreanalisisReclamo() && lr.Count > 0)
                    {
                        if (pnlRequisitos != null) pnlRequisitos.Visible = true;
                    }

                    bool esRentaDocs = EsServicioRentaSeleccionado();
                    if (pnlDocumentosDevolucion != null) pnlDocumentosDevolucion.Visible = esRentaDocs;
                    if (EsSolicitudPreanalisisRenta() && pnlDocumentosDevolucion != null) pnlDocumentosDevolucion.Visible = false;
                    int idVentaActualReq = ObtenerVentaIdActivaContrato();
                    if (btnSubirDocumentoDevolucion != null)
                        btnSubirDocumentoDevolucion.Visible = (pnlDocumentosDevolucion != null && pnlDocumentosDevolucion.Visible) && idVentaActualReq > 0 && !EsModoVentaDefinitivaDevolucion();
                    ActualizarVisibilidadContenedorDocumentalUnificado();
                }
                catch
                {

                }

            }
        }
        DateTime SumarDiasHabiles(DateTime fechaInicial, int dias)
        {
            DateTime fecha = fechaInicial;
            int diasSumados = 0;
            while (diasSumados < dias)
            {
                fecha = fecha.AddDays(1);
                if (fecha.DayOfWeek != DayOfWeek.Saturday && fecha.DayOfWeek != DayOfWeek.Sunday)
                    diasSumados++;
            }
            return fecha;
        }

        DateTime FechaBaseEntrega()
        {
            DateTime fechaVenta = (txtFechaVenta.SelectedDate ?? DateTime.Today).Date;
            return fechaVenta < DateTime.Today ? DateTime.Today : fechaVenta;
        }

        bool AplicarFechaEntregaComplementarios(Datos.GTSERVICIOS servicio)
        {
            if (servicio == null || NormalizarTextoCotizacion(servicio.linea) != "COMPLEMENTARIOS")
                return false;

            DateTime fechaBase = FechaBaseEntrega();
            string nombre = NormalizarTextoCotizacion(servicio.descripcion);

            if (nombre == "FACTURACION ELECTRONICA EMISION FACTURA")
                txtFechaEntrega.SelectedDate = fechaBase.AddDays(1); // 24 horas
            else if (nombre == "FACTURACION PREIMPRESA")
                txtFechaEntrega.SelectedDate = SumarDiasHabiles(fechaBase, 5); // hasta 5 días hábiles
            else if (nombre == "CAPACITACION")
                txtFechaEntrega.SelectedDate = SumarDiasHabiles(fechaBase, 7); // hasta 7 días hábiles
            else if (nombre == "SERVICIO A DOMICILIO")
                txtFechaEntrega.SelectedDate = SumarDiasHabiles(fechaBase, 2); // hasta 48 horas hábiles
            else
                return false;

            return true;
        }

        bool AplicarFechaEntregaContabilidad(Datos.GTSERVICIOS servicio)
        {
            // El texto visible es "Contabilidad", pero el identificador interno de la línea es "CONTABLE".
            if (servicio == null || NormalizarTextoCotizacion(servicio.linea) != "CONTABLE")
                return false;

            DateTime fechaBase = FechaBaseEntrega();
            string nombre = NormalizarTextoCotizacion(servicio.descripcion);

            if (nombre == "ASESORIA CONTABLE")
                txtFechaEntrega.SelectedDate = SumarDiasHabiles(fechaBase, 2); // hasta 48 horas hábiles
            else if (nombre == "CONTABILIDAD")
            {
                DateTime primerDiaMesSiguiente = new DateTime(fechaBase.Year, fechaBase.Month, 1).AddMonths(1);
                txtFechaEntrega.SelectedDate = new DateTime(primerDiaMesSiguiente.Year, primerDiaMesSiguiente.Month, 15);
            }
            else if (nombre == "IGUALACION CONTABLE")
                txtFechaEntrega.SelectedDate = SumarDiasHabiles(fechaBase, 30); // hasta 30 días hábiles
            else
                return false;

            return true;
        }

        bool AplicarFechaEntregaLaboral(Datos.GTSERVICIOS servicio)
        {
            if (servicio == null || NormalizarTextoCotizacion(servicio.linea) != "LABORAL")
                return false;

            string nombre = NormalizarTextoCotizacion(servicio.descripcion);
            int diasHabiles = 0;

            if (nombre == "ASESORIA LABORAL" || nombre == "AVISO DE ENTRADA IESS" ||
                nombre == "AVISO DE SALIDA IESS" || nombre == "ELABORACION ACTA FINIQUITO" ||
                nombre == "ELABORACION DE CONTRATO TRABAJO" || nombre == "LEGALIZACION DECIMOS CUARTO SUELDO" ||
                nombre == "LEGALIZACION DECIMOS TERCER SUELDO" || nombre == "NOMINA ROLES" ||
                nombre == "REGISTRO DE CUENTA BANCARIA" || nombre == "UNICAMENTE PLANILLA IESS" ||
                nombre == "UNICAMENTE ROLES DE PAGO")
                diasHabiles = 2; // hasta 48 horas hábiles
            else if (nombre == "LEGALIZACION ACTA DE FINIQUITO" ||
                     nombre == "NOMINA PAQUETE BASICO" || nombre == "NOMINA PAQUETE IDEAL" ||
                     nombre == "NOMINA PAQUETE PREMIUM")
                diasHabiles = 5; // hasta 5 días hábiles
            else if (nombre == "LEGALIZACION CONTRATO TRABAJO" || nombre == "OTROS SERVICIOS IESS" ||
                     nombre == "OTROS SERVICIOS MINISTERIO TRABAJO")
                diasHabiles = 3; // hasta 72 horas hábiles
            else
                return false;

            txtFechaEntrega.SelectedDate = SumarDiasHabiles(FechaBaseEntrega(), diasHabiles);
            return true;
        }

        bool AplicarFechaEntregaLegal(Datos.GTSERVICIOS servicio)
        {
            string linea = servicio == null ? "" : NormalizarTextoCotizacion(servicio.linea);
            if (linea != "LEGAL" && linea != "LEGALES")
                return false;

            string nombre = NormalizarTextoCotizacion(servicio.descripcion);
            int diasHabiles;

            if (nombre == "ASESORIA LEGAL" || nombre == "CONSULTA LEGAL")
                diasHabiles = 2; // hasta 48 horas hábiles
            else if (nombre == "CONTRATOS")
                diasHabiles = 4; // hasta 4 días hábiles
            else if (nombre == "DEMANDA" || nombre == "TRAMITE LEGAL")
                diasHabiles = 10; // hasta 10 días hábiles
            else
                return false;

            txtFechaEntrega.SelectedDate = SumarDiasHabiles(FechaBaseEntrega(), diasHabiles);
            return true;
        }

        bool AplicarFechaEntregaMunicipal(Datos.GTSERVICIOS servicio)
        {
            if (servicio == null || NormalizarTextoCotizacion(servicio.linea) != "MUNICIPAL")
                return false;

            string nombre = NormalizarTextoCotizacion(servicio.descripcion);
            int diasHabiles;

            if (nombre == "ASESORIA MUNICIPAL" || nombre == "OBTENCION CLAVE MUNICIPIO")
                diasHabiles = 2; // hasta 48 horas hábiles
            else if (nombre == "BAJA DE OBLIGACIONES MUNICIPALES")
                diasHabiles = 15;
            else if (nombre == "LICENCIA LUAE")
                diasHabiles = 10;
            else if (nombre == "PATENTE")
                diasHabiles = 5;
            else if (nombre == "SOLICITUD DE PRESCRIPCION")
                diasHabiles = 30;
            else
                return false;

            txtFechaEntrega.SelectedDate = SumarDiasHabiles(FechaBaseEntrega(), diasHabiles);
            return true;
        }

        bool AplicarFechaEntregaOtros(Datos.GTSERVICIOS servicio)
        {
            if (servicio == null || NormalizarTextoCotizacion(servicio.linea) != "OTROS")
                return false;

            string nombre = NormalizarTextoCotizacion(servicio.descripcion);
            if (nombre != "PAGO DE SERVICIOS A CUENTA DE TERCEROS" && nombre != "REEMBOLSO DE GASTOS")
                return false;

            txtFechaEntrega.SelectedDate = SumarDiasHabiles(FechaBaseEntrega(), 2);
            return true;
        }

        bool AplicarFechaEntregaTributaria(Datos.GTSERVICIOS servicio, Datos.CLIENTES cliente)
        {
            if (servicio == null || NormalizarTextoCotizacion(servicio.linea) != "TRIBUTARIA")
                return false;

            // La fecha sugerida se calcula automáticamente, pero el usuario puede ajustarla.
            txtFechaEntrega.Enabled = true;
            txtFechaEntrega.DateInput.ReadOnly = false;
            txtFechaEntrega.DateInput.Attributes.Remove("readonly");

            string nombre = NormalizarTextoCotizacion(servicio.descripcion);
            int diasHabiles;

            if (nombre == "ACTUALIZACION RUC" || nombre == "ANEXO GASTOS PERSONALES" ||
                nombre == "ASESORIA TRIBUTARIA" || nombre == "DECLARACION IVA" ||
                nombre == "DEVOLUCION IVA DISCAPACITADOS" || nombre == "DEVOLUCION IVA TERCERA EDAD" ||
                nombre == "FACTURACION ELECTRONICA" || nombre == "PAQUETE DE FACTURACION" || nombre == "FIRMA ELECTRONICA" ||
                nombre == "OTRAS DECLARACIONES" || nombre == "PROYECCION DE GASTOS" ||
                nombre == "REPORTE INGRESOS Y EGRESOS")
                diasHabiles = 2; // hasta 48 horas hábiles
            else if (nombre == "ANEXO PATRIMONIAL" || nombre == "ANEXO RELACION DEPENDENCIA" ||
                     nombre == "OTRAS DEVOLUCIONES" || nombre == "RECLAMO DE IVA NATURALES" || nombre == "DEVOLUCION DE RETENCION EN LA FUENTE DE IVA NATURALES" ||
                     nombre == "RECLAMO DE RENTA NATURALES")
                diasHabiles = 5; // hasta 5 días hábiles
            else if (nombre == "DECLARACION DE HERENCIAS" || nombre == "RECLAMO DE IVA EMPRESAS" || nombre == "DEVOLUCION DE RETENCION EN LA FUENTE DE IVA EMPRESAS" ||
                     nombre == "RECLAMO DE RENTA EMPRESAS")
                diasHabiles = 10; // hasta 10 días hábiles
            else if (nombre == "DECLARACION RENTA")
                diasHabiles = cliente != null && cliente.tipo_cliente == "2" ? 10 : 5;
            else
                return false;

            txtFechaEntrega.SelectedDate = SumarDiasHabiles(FechaBaseEntrega(), diasHabiles);
            return true;
        }

        void cargaFechaEntrega()
        {
            using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                try
                {
                    int idCLi = v.validaNumInt(lblIdCliente.Text);
                    int idServ = v.validaNumInt(ddlServicios.SelectedValue);
                    int dias = 0;
                    int mes = 0;
                    var cli = db.CLIENTES.Single(a => a.codCliente == idCLi);
                    var serv = db.GTSERVICIOS.Single(a => a.idServicio == idServ);

                    if (AplicarFechaEntregaComplementarios(serv))
                        return;
                    if (AplicarFechaEntregaContabilidad(serv))
                        return;
                    if (AplicarFechaEntregaLaboral(serv))
                        return;
                    if (AplicarFechaEntregaLegal(serv))
                        return;
                    if (AplicarFechaEntregaMunicipal(serv))
                        return;
                    if (AplicarFechaEntregaOtros(serv))
                        return;
                    if (AplicarFechaEntregaTributaria(serv, cli))
                        return;

                    var clienteExiste = db.GTCLIENTESSERVICIOS.Where(a => a.idCliente == idCLi);
                    if (clienteExiste.Count() == 0)
                    {
                        try
                        {
                            int diaDec = v.validaNumInt(cli.fechaDeclaracionSRI);
                            mes = (int)serv.mesEntrega;
                            int anio = Convert.ToDateTime(txtFechaVenta.SelectedDate).Year + 1;
                            txtFechaEntrega.SelectedDate = new DateTime(anio, mes, diaDec);

                        }
                        catch
                        {

                        }
                    }
                    else
                    {
                        int sucursal = (int)cli.origen;
                        if (sucursal == 1)
                            dias = (int)serv.diasMatriz;
                        else
                            dias = (int)serv.diasSucursal;
                        txtFechaEntrega.SelectedDate = Convert.ToDateTime(txtFechaVenta.SelectedDate).AddDays(dias);
                    }
                }
                catch
                {
                }

            }
        }
        protected void ddlServicio_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (EsModoDevoluciones()) return;
            try
            {
                lblIdServicio.Text = "0";
                cargaServicios();
                LimpiarCamposServicioActual(true);
                ConfigurarPanelLegal();
            }
            catch (Exception ex)
            {
                string err = ex.Message;
            }

        }
        void cargaServicios()
        {

            using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                string idServicioLinea = ddlServicioLinea.SelectedValue;
                bool esCotizacion = EsModoCotizacion();
                bool esDevoluciones = EsModoDevoluciones();
                bool esLineaLegal = NormalizarTextoLegal(idServicioLinea).Contains("LEGAL");
                if (esLineaLegal)
                    idServicioLinea = "LEGALES";

                int idVentaActual = v.validaNumInt(lblIdVenta.Text);
                int idServicioActual = v.validaNumInt(lblIdServicio.Text);

                var query = db.GTSERVICIOS.AsQueryable();
                int[] serviciosDevolucion = GestionTributaria.OrdenesDevolucionesService.ServiciosDevolucionIds;

                if (esDevoluciones)
                {
                    query = query.Where(a => serviciosDevolucion.Contains(a.idServicio));
                }
                else
                {
                    query = query.Where(a => (a.linea == idServicioLinea || (idServicioLinea == "LEGALES" && a.linea == "LEGAL"))
                        && (idVentaActual > 0 || a.idServicio == idServicioActual || !serviciosDevolucion.Contains(a.idServicio)));
                }

                var servicios = query
                    .OrderBy(a => a.descripcion)
                    .ToList()
                    .Where(a => (idVentaActual > 0 && a.idServicio == idServicioActual) || !EsServicioRetiradoComercial(a.descripcion))
                    .ToList();

                if (esLineaLegal && !esDevoluciones)
                {
                    var serviciosLegales = servicios
                        .Select(a => new
                        {
                            Servicio = a,
                            Clave = NormalizarTextoLegal(a.descripcion),
                            Nombre = ObtenerNombreCanonicoServicioLegal(a.descripcion)
                        })
                        .Where(a => !string.IsNullOrWhiteSpace(a.Nombre))
                        .GroupBy(a => a.Clave)
                        .Select(grupo => grupo.OrderBy(a => a.Servicio.idServicio).First())
                        .OrderBy(a => a.Nombre)
                        .ToList();

                    ddlServicios.Items.Clear();
                    ddlServicios.Items.Add(new ListItem("Seleccione un servicio", ""));
                    foreach (var servicioLegal in serviciosLegales)
                    {
                        ddlServicios.Items.Add(new ListItem(
                            servicioLegal.Nombre,
                            servicioLegal.Servicio.idServicio.ToString()));
                    }
                    return;
                }

                ddlServicios.DataSource = servicios;
                ddlServicios.DataTextField = "descripcion";
                ddlServicios.DataValueField = "idServicio";
                ddlServicios.DataBind();
                ddlServicios.Items.Insert(0, "Seleccione un servicio");
            }
        }
        protected void txtExtra_TextChanged(object sender, EventArgs e)
        {
            if (txtNombreC.Entries.Count == 0)
            {
                ScriptManager.RegisterClientScriptBlock(this, GetType(), "msgbox", "alert('Primero seleccione un cliente');", true);
                return;
            }
            calculaTarifa();
        }

        protected void txtDetalle_TextChanged(object sender, EventArgs e)
        {
            ViewState["DetallePeriodoManual"] = !string.IsNullOrWhiteSpace(txtDetalle.Text)
                && txtDetalle.Text != Convert.ToString(ViewState["DetallePeriodoAutomatico"]);
        }

        protected void ImageButton1_Click(object sender, ImageClickEventArgs e)
        {
            int idVenta = v.validaNumInt(lblIdVenta.Text);
            if (!validarVenta(idVenta, false))
                return;
            if (txtNombreC.Entries.Count == 0)
            {
                ScriptManager.RegisterClientScriptBlock(this, GetType(), "msgbox", "alert('POR FAVOR, SELECCIONE UN CLIENTE');", true);
                return;
            }
            if (txtFechaVenta.SelectedDate == null)
            {
                ScriptManager.RegisterClientScriptBlock(this, GetType(), "msgbox", "alert('POR FAVOR, SELECCIONE FECHA DE VENTA');", true);
                return;
            }
            if (txtAnioInicio.Visible == true)
            {
                if (txtAnioInicio.Text == "")
                {
                    ScriptManager.RegisterClientScriptBlock(this, GetType(), "msgbox", "alert('POR FAVOR, INGRESE A\\u00d1O');", true);
                    return;
                }
            }
            if (ddlMesInicio.Visible == true)
            {
                if (ddlMesInicio.SelectedIndex == 0)
                {
                    ScriptManager.RegisterClientScriptBlock(this, GetType(), "msgbox", "alert('POR FAVOR, INGRESE MES');", true);
                    return;
                }
            }
            using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                Boolean grabar = false;
                Datos.GTCLIENTESSERVICIOS c = new Datos.GTCLIENTESSERVICIOS();
                try
                {
                    c = db.GTCLIENTESSERVICIOS.Single(a => a.sec == idVenta);
                }
                catch
                {
                    grabar = true;
                }
                c.fechaRegistro = txtFechaVenta.SelectedDate.Value;
                c.FechaVenta = txtFechaVenta.SelectedDate;
                c.NumCotizacion = txtCotizacion.Text;
                c.proceso = lblNumProceso.Text;

                c.total = v.validaNum(lblTotal.Text);

                c.iva = v.validaNum(lblValorIva.Text);
                c.anticipo = v.validaNum(txtAnticipo.Text);
                c.condicionesPago = v.validaNum(ddlCondiciones.SelectedValue).ToString();

                c.Especificaciones = txtEspecificaciones.Text;

                c.FechaEntrega = txtFechaEntrega.SelectedDate;

                c.idCliente = v.validaNumInt(txtNombreC.Entries[0].Value);
                c.idServicio = v.validaNumInt(ddlServicios.SelectedValue);
                c.idVendedor1 = ObtenerIdVendedorPrincipal();
                c.idVendedor2 = ObtenerIdVendedorCompartido();
                c.porcentajeIva = PorcentajeIvaCotizacionActual();

                c.estadoAprobado = "APROBADO";
                c.aprobacion = "AUTORIZADO";
                lblAprobado.Text = "AUTORIZADO";

                c.estadoEliminado = "NO";

                c.valor = v.validaNum(txtValorSolicitar.Text);
                c.rebaja = ObtenerDescuentoPorcentaje().ToString(CultureInfo.InvariantCulture);

                AplicarPeriodoVenta(c, true);

                PrepararDetalleProveedorFacturacionElectronica();
                c.Detalle = txtDetalle.Text;
                c.cargoExtra = v.validaNum(txtExtra.Text);
                c.lineaServicio = ddlServicioLinea.SelectedValue;
                int idUser = (int)Session["userId"];
                c.idUser = idUser;
                c.estado = "PROCESADO";
                c.periodicidad = PeriodicidadComercialParaGuardar();
                string servName2 = ddlServicios.SelectedItem != null ? ddlServicios.SelectedItem.Text.Trim().ToUpper() : "";
                if (!UsarPeriodicidadComercial() && (servName2 == "DECLARACION RENTA" || servName2 == "ANEXO GASTOS PERSONALES"))
                {
                    foreach (ListItem item in ddlPeriodicidad.Items)
                    {
                        if (item.Text.ToUpper() == "ANUAL")
                        {
                            c.periodicidad = v.validaNumInt(item.Value);
                            break;
                        }
                    }
                }
                c.idEjecutivoCuenta = ObtenerIdEjecutivoCuenta();
                if (grabar == true)
                {
                    db.GTCLIENTESSERVICIOS.Add(c);
                    c.vendido = false;
                }
                db.SaveChanges();
                GuardarCantidadVenta(c.sec, ObtenerCantidadVenta());
                GuardarDatosRevisionVenta(c.sec);
                grabaRequisitos(c.sec);
                GuardarDocumentoDevolucionSiExiste(c.sec);
                GuardarPeriodosRentaVentaSiAplica(c.sec, c.idServicio.GetValueOrDefault(), v.validaNumInt(Convert.ToString(Session["userId"])));
                limpiarDespuesDeGuardar();
                mostrarMensaje("TRANSACCI\u00d3N REGISTRADA");
                return;
            }
        }
        void limpiar()
        {
            bool restaurarModo = ViewState["DevolucionIncompletaEditada"] != null;
            ViewState["VentaIncompletaEditada"] = ViewState["DevolucionIncompletaEditada"] = null;
            OcultarObligacionContableIva();
            chkNegociacionConNumeros.Checked = false;
            if (lnkDescargarAutorizacionNegociacion != null) lnkDescargarAutorizacionNegociacion.Visible = false;
            if (lblMensajeAutorizacionNegociacion != null) lblMensajeAutorizacionNegociacion.Text = string.Empty;
            LimpiarEstadoAutorizacionFirmada();
            if (datosElectronicos != null) datosElectronicos.Limpiar();
            lblIdOrden.Text = "";
            lblVendedor.Text = "";
            lblEstado.Text = "";
            lblIdPeriodo.Text = "0";
            txtFechaVenta.SelectedDate = DateTime.Today;
            txtCotizacion.Text = "";
            lblNumProceso.Text = "";

            lblTotal.Text = "";
            txtCantidad.Text = "1";
            txtValorSolicitar.Text = "";
            txtDescuento.Text = "0";
            lblValorIva.Text = "";
            txtAnticipo.Text = "";
            txtBancoPago.Text = txtNumeroComprobante.Text = "";
            ddlBancoPago.SelectedIndex = 0;
            ddlInstitucionTramite.SelectedIndex = 0;
            if (ddlCondiciones.Items.FindByValue("1") != null)
                ddlCondiciones.SelectedValue = "1";
            else
                ddlCondiciones.SelectedIndex = 0;
            pnlAnticipo.Visible = false;

            txtEspecificaciones.Text = "";

            txtFechaEntrega.SelectedDate = null;
            if (txtFechaDeclaracionSRI != null) txtFechaDeclaracionSRI.Text = "";
            if (txtFechaDeclaracionMunicipio != null) txtFechaDeclaracionMunicipio.Text = "";

            txtDetalle.Text = "";
            txtExtra.Text = "";
            txtAnioInicio.Text = "";
            txtAnioFinal.Text = "";
            ddlMesInicio.SelectedIndex = 0;
            ddlMesFinal.SelectedIndex = 0;

            try
            {
                ddlServicios.SelectedIndex = 0;

            }
            catch
            {

            }

            try
            {
                cbxVendedor.SelectedIndex = 0;
            }
            catch (Exception)
            {
            }
            try
            {
                cbxVendedor2.SelectedIndex = 0;
            }
            catch
            {

            }

            lblAprobado.Text = "";
            lblIdVenta.Text = "";
            if (restaurarModo)
            {
                lblIdServicio.Text = string.Empty;
                btnAgregarOtroServicio.Visible = true;
                AplicarModoVenta();
                cargaServicios();
            }
            chkRequisitos.Items.Clear();
            rdgRequisitos.DataSource = new string[] { };
            rdgRequisitos.DataBind();
            RadGrid1.DataSource = new string[] { };
            RadGrid1.DataBind();
            RadGrid2.DataSource = new string[] { };
            RadGrid2.DataBind();
            RadGrid3.DataSource = new string[] { };
            RadGrid3.DataBind();
            pnlRequisitos.Visible = false;
            lblPeriodo.Visible = false;
            lblAnioHasta.Visible = false;
            lblAnioInicio.Visible = false;
            lblMesHasta.Visible = false;
            lblMesInicio.Visible = false;
            txtAnioFinal.Visible = false;
            txtAnioInicio.Visible = false;
            ddlMesFinal.Visible = false;
            ddlMesInicio.Visible = false;
            lblSaldo.Text = "";
            txtTasa.Text = "";
            txtValorReclamo.Text = "";
            txtValorSaldoFavorEstimado.Text = "";
            if (txtValorAproximadoSolicitar != null) txtValorAproximadoSolicitar.Text = "";
            MostrarCamposPorcentajeCotizacion(false);
            lblMensaje.Text = "";
            ConfigurarBotonesYPreciosDevolucion();
            if (pnlConsultaSaldoEfact != null) pnlConsultaSaldoEfact.Visible = false;
            if (pnlAlertaSaldoEfact != null) pnlAlertaSaldoEfact.Visible = false;
            if (txtIdUsuarioEfact != null) txtIdUsuarioEfact.Text = string.Empty;
            if (lblSaldoDocumentosEfact != null) lblSaldoDocumentosEfact.Text = string.Empty;
            if (lblAlertaSaldoEfact != null) lblAlertaSaldoEfact.Text = string.Empty;
            if (lblAvisoFacturasEfact != null) lblAvisoFacturasEfact.Text = string.Empty;
            ViewState["EfactSaldoConsultado"] = null;
            LimpiarCamposLegales();
        }

        protected void ddlCondiciones_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (EsFlujoVentaDefinitivaOContinuacionPreanalisis())
            {
                int usuarioIdCond = v.validaNumInt(Convert.ToString(Session["userId"]));
                if (EsVentaDefinitivaSinAnticipoRestringida() && ddlCondiciones.SelectedValue == CondicionContado
                    && !GestionTributaria.VentaSinAnticipoAutorizacionService.UsuarioEstaExento(usuarioIdCond))
                {
                    var estadoSinAnt = GestionTributaria.VentaSinAnticipoAutorizacionService.ObtenerEstadoParaVenta(VentaDefinitivaDevolucionId);
                    if (!estadoSinAnt.TieneAutorizacionAprobada)
                    {
                        if (ddlCondiciones.Items.FindByValue(CondicionCredito) != null)
                            ddlCondiciones.SelectedValue = CondicionCredito;
                        mostrarMensaje(estadoSinAnt.TieneSolicitudPendiente
                            ? "La solicitud de venta SIN ANTICIPO (#" + estadoSinAnt.UltimaSolicitud.SolicitudId + ") está PENDIENTE de aprobación del Coordinador Comercial."
                            : "Las ventas de este servicio requieren autorización del Coordinador Comercial para registrarse SIN ANTICIPO.");
                    }
                }
                AplicarRestriccionesPagoServicio();
                calculoTotal();
                return;
            }
            if (RequierePagoDeContadoSeleccionado())
            {
                AplicarRestriccionesPagoServicio();
                calculoTotal();
                return;
            }
            decimal total = v.validaNum(lblTotal.Text);
            if (ddlCondiciones.SelectedValue == CondicionCredito)
                txtAnticipo.Text = decimal.Round(total * PorcentajeMinimoAnticipoCredito, 2).ToString();
            else if (ddlCondiciones.SelectedValue == CondicionSinAnticipo)
                txtAnticipo.Text = "0";
            calculoTotal();
        }


        void cargaClientes()
        {

        }

        protected void RadGrid3_ItemCommand(object sender, GridCommandEventArgs e)
        {
            if (IdLineaCotizada > 0) return;

        }

        protected void LinkButton1_Click(object sender, EventArgs e)
        {
            Clases.sqlMetodos sql = new Clases.sqlMetodos();
            DateTime fecha = DateTime.Today.AddMonths(-1);
            int mes = fecha.Month;
            int anio = fecha.Year;
            DataTable dt;

            List<Clases.SeviciosObj> ls = new List<Clases.SeviciosObj>();
            string cond = "";
            if (txtNombreC.Entries.Count > 0)
                cond = "where codCliente = " + lblIdCliente.Text;
            dt = sql.EjecutarConsulta("SELECT     GTCLIENTEPERIODSERV.sec,   CLIENTES.codCliente, CLIENTES.nombreRazonSocial as nombre, GTIVAPERIODICIDAD.descripcion as periodicidad, GTSERVICIOTIPO.descripcion AS tipo, GTSERVICIOS.descripcion AS servicio,GTCLIENTEPERIODSERV.observacion" +
                        " FROM            GTIVAPERIODICIDAD INNER JOIN" +
                        " GTCLIENTEPERIODSERV ON GTIVAPERIODICIDAD.idPeriodicidad = GTCLIENTEPERIODSERV.idPeriodicidad INNER JOIN" +
                        " GTSERVICIOS ON GTCLIENTEPERIODSERV.idServicio = GTSERVICIOS.idServicio INNER JOIN" +
                        " GTSERVICIOTIPO ON GTCLIENTEPERIODSERV.idServicioTipo = GTSERVICIOTIPO.idTipoServicio INNER JOIN" +
                        " CLIENTES ON GTCLIENTEPERIODSERV.idCliente = CLIENTES.codCliente " + cond, null).Tables[0]; // where codCliente = " + lblIdCliente.Text + " and anio + mes <> " + anio + mes

            for (int i = 0; i < dt.Rows.Count; i++)
            {
                Clases.SeviciosObj s = new Clases.SeviciosObj();
                s.IdCli = v.validaNumInt(dt.Rows[i]["codCliente"].ToString());
                s.IdServCli = v.validaNumInt(dt.Rows[i]["sec"].ToString());
                s.Nombre = dt.Rows[i]["nombre"].ToString();
                s.Observacion = dt.Rows[i]["observacion"].ToString();
                s.Periodicidad = dt.Rows[i]["periodicidad"].ToString();
                s.TipoServ = dt.Rows[i]["tipo"].ToString();
                s.Servicio = dt.Rows[i]["servicio"].ToString();

                try
                {
                    Datos.GTCLIENTEPERIODSERV servCli = new Datos.GTCLIENTEPERIODSERV();
                    servCli = db.GTCLIENTEPERIODSERV.Single(a => a.sec == s.IdServCli);
                    var serv = db.GTCLIENTESSERVICIOS.Where(a => a.idServicio == servCli.idServicio && a.idServicioTipo == servCli.idServicioTipo && a.periodicidad == servCli.idPeriodicidad && a.idCliente == servCli.idCliente).OrderByDescending(b => b.sec);
                    foreach (var a in serv)
                    {
                        s.PreServicio = a.anio;
                        if (v.validaNumInt(a.mes) != 0)
                        {
                            s.PreServicio += " - " + a.mes;
                        }
                        break;
                    }

                }
                catch
                {
                    s.PreServicio = "NO";
                }
                ls.Add(s);
            }
            RadGrid3.DataSource = ls;
            RadGrid3.DataBind();
            string script = "function f(){$find(\"" + RadWindow1.ClientID + "\").show(); Sys.Application.remove_load(f);}Sys.Application.add_load(f);";
            ScriptManager.RegisterStartupScript(Page, Page.GetType(), "key", script, true);
        }

        protected void btnGenerar_Click(object sender, EventArgs e)
        {
            DateTime fecha = DateTime.Today.AddMonths(-1);
            int mes = fecha.Month;
            int anio = fecha.Year;
            for (int j = 0; j < RadGrid3.Items.Count; j++)
            {
                CheckBox chk = (CheckBox)RadGrid3.Items[j].FindControl("chkGenerar");
                if (chk.Checked == true)
                {
                    int idVenta = 0;
                    int cantidadVenta = 1;
                    Clases.sqlMetodos sql = new Clases.sqlMetodos();
                    int idCli = v.validaNumInt(RadGrid3.Items[j].Cells[2].Text);
                    if (ddlPeriodicidad.SelectedValue == "1")
                        idVenta = v.validaNumInt(sql.EjecutarConsulta("select sec from GTCLIENTESSERVICIOS where idCliente = " + idCli + " order by anio desc, mes desc", null).Tables[0].Rows[0][0].ToString());
                    cantidadVenta = ObtenerCantidadVentaGuardada(idVenta);

                    using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
                    {

                        Datos.GTCLIENTESSERVICIOS c = new Datos.GTCLIENTESSERVICIOS();
                        c = db.GTCLIENTESSERVICIOS.Single(a => a.sec == idVenta);

                        c.fechaRegistro = fecha;
                        c.FechaVenta = fecha;
                        c.NumCotizacion = c.NumCotizacion;
                        c.proceso = lblNumProceso.Text;
                        c.Tarifa = c.Tarifa;
                        c.total = c.total;
                        c.iva = c.iva;
                        c.anticipo = c.anticipo;
                        c.condicionesPago = c.condicionesPago;
                        c.acuerdoPago = c.acuerdoPago;
                        c.Especificaciones = c.Especificaciones;
                        c.observacion = c.observacion;
                        c.FechaEntrega = c.FechaEntrega;
                        c.observacion = c.observacion;
                        c.idCliente = c.idCliente;
                        c.idServicio = c.idServicio;
                        c.idVendedor1 = c.idVendedor1;
                        c.idVendedor2 = c.idVendedor2;
                        c.porcentajeIva = c.porcentajeIva;
                        c.aprobacion = "NO AUTORIZADO";
                        lblAprobado.Text = "NO AUTORIZADO";
                        c.estadoAprobado = EstadoPendienteAprobacion;
                        c.estadoEliminado = "NO";
                        c.rebaja = c.rebaja;
                        c.Detalle = c.Detalle;
                        if (ddlPeriodicidad.SelectedValue == "1")
                        {
                            c.anio = anio.ToString();
                            c.mes = mes.ToString();
                        }
                        c.cargoExtra = c.cargoExtra;
                        c.idServicioTipo = c.idServicioTipo;
                        int idUser = (int)Session["userId"];
                        c.idUser = idUser;
                        c.estado = "PROCESADO";
                        c.periodicidad = c.periodicidad;
                        c.idEjecutivoCuenta = c.idEjecutivoCuenta;
                        c.vendido = false;
                        db.GTCLIENTESSERVICIOS.Add(c);
                        db.SaveChanges();
                        GuardarCantidadVenta(c.sec, cantidadVenta);
                        grabaRequisitos(c.sec);
                GuardarDocumentoDevolucionSiExiste(c.sec);
                GuardarPeriodosRentaVentaSiAplica(c.sec, c.idServicio.GetValueOrDefault(), idUser);
                    }
                }
            }

        }

        protected void RadGrid2_ItemCommand(object sender, GridCommandEventArgs e)
        {
            if (IdLineaCotizada > 0) return;
            GridDataItem item = e.Item as GridDataItem;
            int cod = v.validaNumInt(item["COD"].Text);
            lblIdVenta.Text = cod.ToString();
            if (e.CommandName == "Editar")
            {
                if (!permiteEditarVenta(cod))
                    return;

                cargaServicio(v.validaNumInt(lblIdVenta.Text));

            }
            if (e.CommandName == "Eliminar")
            {
                int usuarioId = v.validaNumInt(Convert.ToString(Session["userId"] ?? string.Empty));
                string mensajeBloqueo;
                if (!GestionTributaria.BajaServicioAutorizacionService.ValidarBajaDirectaEnRuta(cod, usuarioId, "GTVENTAS", out mensajeBloqueo))
                {
                    mostrarMensaje(mensajeBloqueo);
                    return;
                }
                Clases.sqlMetodos sql = new Clases.sqlMetodos();
                sql.EjecutarComando("update GTCLIENTESSERVICIOS SET estado = 'ELIMINADO' WHERE SEC = " + lblIdVenta.Text + "", null);
                CargaGrid();
            }
            if (e.CommandName == "Desaprobar")
            {
                ScriptManager.RegisterClientScriptBlock(this, GetType(), "sinAprobacion",
                    "alert('Las ventas con anticipo no requieren aprobación. Las ventas sin anticipo se gestionan exclusivamente con el coordinador comercial.');", true);
            }
        }



        protected void Button3_Click(object sender, EventArgs e)
        {
            int idVenta = v.validaNumInt(lblIdVenta.Text);
            if (idVenta == 0)
            {
                mostrarMensaje("Seleccione la venta que desea actualizar");
                return;
            }
            if (!permiteEditarVenta(idVenta))
                return;

            if (!validarVenta(idVenta, false))
                return;
            using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                Datos.GTCLIENTESSERVICIOS c = new Datos.GTCLIENTESSERVICIOS();
                try
                {
                    c = db.GTCLIENTESSERVICIOS.Single(a => a.sec == idVenta);
                }
                catch
                {
                    ScriptManager.RegisterClientScriptBlock(this, GetType(), "msgbox", "alert('Seleccione la venta que desea actualizar');", true);
                    return;
                }
                c.FechaVenta = txtFechaVenta.SelectedDate;
                c.NumCotizacion = txtCotizacion.Text;

                c.total = v.validaNum(lblTotal.Text);
                c.iva = v.validaNum(lblValorIva.Text);
                c.anticipo = v.validaNum(txtAnticipo.Text);
                c.condicionesPago = v.validaNum(ddlCondiciones.SelectedValue).ToString();

                c.Especificaciones = txtEspecificaciones.Text;

                c.FechaEntrega = txtFechaEntrega.SelectedDate;

                c.idCliente = v.validaNumInt(txtNombreC.Entries[0].Value);
                c.idServicio = v.validaNumInt(ddlServicios.SelectedValue);
                c.idVendedor1 = ObtenerIdVendedorPrincipal();
                c.idVendedor2 = ObtenerIdVendedorCompartido();
                c.porcentajeIva = PorcentajeIvaCotizacionActual();

                c.valor = v.validaNum(txtValorSolicitar.Text);
                c.rebaja = ObtenerDescuentoPorcentaje().ToString(CultureInfo.InvariantCulture);

                AplicarPeriodoVenta(c);
                PrepararDetalleProveedorFacturacionElectronica();
                c.Detalle = txtDetalle.Text;
                c.cargoExtra = v.validaNum(txtExtra.Text);
                c.idServicioTipo = v.validaNumInt(ddlServicioLinea.SelectedValue);
                c.periodicidad = PeriodicidadComercialParaGuardar();
                string servName3 = ddlServicios.SelectedItem != null ? ddlServicios.SelectedItem.Text.Trim().ToUpper() : "";
                if (!UsarPeriodicidadComercial() && (servName3 == "DECLARACION RENTA" || servName3 == "ANEXO GASTOS PERSONALES"))
                {
                    foreach (ListItem item in ddlPeriodicidad.Items)
                    {
                        if (item.Text.ToUpper() == "ANUAL")
                        {
                            c.periodicidad = v.validaNumInt(item.Value);
                            break;
                        }
                    }
                }
                c.idEjecutivoCuenta = ObtenerIdEjecutivoCuenta();
                c.TasaDevolucion = v.validaNum(txtTasa.Text);
                c.valorReclamo = v.validaNum(txtValorReclamo.Text);
                db.SaveChanges();
                GuardarDetalleLegalFueraDeLote(c.sec);
                if (ucServicioDesglose != null && ucServicioDesglose.EstaActivo)
                {
                    var desgloseAct = ucServicioDesglose.ObtenerDesgloseValidado(c.idServicio.GetValueOrDefault());
                    if (desgloseAct != null)
                    {
                        txtValorSolicitar.Text = desgloseAct.TotalServicio.ToString("0.00", CultureInfo.InvariantCulture);
                        calculoTotal();
                        c.valor = v.validaNum(txtValorSolicitar.Text);
                        c.iva = v.validaNum(lblValorIva.Text);
                        c.total = v.validaNum(lblTotal.Text);
                        c.anticipo = v.validaNum(txtAnticipo.Text);
                    }
                    int usuIdDesglose = v.validaNumInt(Convert.ToString(Session["userId"]));
                    GestionTributaria.ServicioDesgloseService.Guardar(c.sec, c.idServicio.GetValueOrDefault(), desgloseAct, usuIdDesglose);
                    if (!string.Equals((c.estado ?? string.Empty).Trim(), "COTIZACION", StringComparison.OrdinalIgnoreCase))
                    {
                        try
                        {
                            GestionTributaria.ServicioDesgloseService.GenerarYGuardarFichaInternaAutomatica(
                                c.sec, usuIdDesglose, Server.MapPath("~/imagenes/numeros-logo.png"));
                        }
                        catch (Exception exFicha)
                        {
                            System.Diagnostics.Trace.TraceError("Error al generar ficha interna automática en edición venta #{0}: {1}", c.sec, exFicha);
                        }
                    }
                }
                GuardarCantidadVenta(c.sec, ObtenerCantidadVenta());
                GuardarDatosRevisionVenta(c.sec);
                grabaRequisitos(c.sec);
                GuardarDocumentoDevolucionSiExiste(c.sec);
                GuardarPeriodosRentaVentaSiAplica(c.sec, c.idServicio.GetValueOrDefault(), v.validaNumInt(Convert.ToString(Session["userId"])));
                limpiarDespuesDeGuardar();
                mostrarMensaje("TRANSACCI\u00d3N ACTUALIZADA");
            }
        }

        protected void nuevo_Click1(object sender, EventArgs e)
        {
            LimpiarServiciosPendientes();
            if (!EsModoCotizacion() && ObtenerCotizacionOrigenId() > 0)
            {
                Response.Redirect(RutaRepositorioCotizaciones, false);
                Context.ApplicationInstance.CompleteRequest();
                return;
            }
            limpiar();
            txtNombreC.Entries.Clear();
        }

        protected void Button4_Click(object sender, EventArgs e)
        {
            if (!EsModoCotizacion() && ObtenerCotizacionOrigenId() > 0)
            {
                GuardarLoteServicios(EstadoPendienteAprobacion);
                return;
            }
            SincronizarAnioFiscalDesdeFormulario();
            SincronizarValoresRentaDesdeFormulario();

            // Prevencion de orden/venta duplicada para el mismo cliente y anio fiscal
            if (EsModoDevoluciones() || EsServicioDevolucionSeleccionado())
            {
                int clienteId = v.validaNumInt(lblIdCliente.Text);
                string anioFiscal = txtAnioInicio != null ? txtAnioInicio.SelectedValue : string.Empty;
                int servicioId = v.validaNumInt(ddlServicios.SelectedValue);

                if (clienteId > 0 && !string.IsNullOrWhiteSpace(anioFiscal) && GestionTributaria.OrdenesDevolucionesService.EsServicioRentaId(servicioId))
                {
                    int ordId, vtaId;
                    string estAmigable;
                    if (GestionTributaria.OrdenesDevolucionesService.ExisteOrdenActivaRenta(clienteId, anioFiscal, out ordId, out vtaId, out estAmigable))
                    {
                        mostrarMensaje(string.Format("Ya existe un tramite de devolucion activo para este cliente y ejercicio fiscal {0} (Orden #{1}, Estado: {2}). No se permite duplicar.", anioFiscal, ordId, estAmigable));
                        return;
                    }
                }
            }

            string estadoDevolucion = null;
            if (!EsModoCotizacion() && (EsModoDevoluciones() || EsServicioDevolucionSeleccionado()))
            {
                int srvId = v.validaNumInt(ddlServicios.SelectedValue);
                int cliId = ObtenerClienteIdSeleccionadoDevolucion();
                if (srvId == GestionTributaria.OrdenesDevolucionesService.ServicioIvaDiscapacitadosId)
                    estadoDevolucion = GestionTributaria.OrdenesDevolucionesService.EstadoPreanalisis;
                else if (srvId == GestionTributaria.OrdenesDevolucionesService.ServicioIvaTerceraEdadId && cliId > 0)
                    estadoDevolucion = GestionTributaria.OrdenesDevolucionesService.ObtenerGrupoTerceraEdad(cliId) == 1
                        ? GestionTributaria.OrdenesDevolucionesService.EstadoProcesar
                        : GestionTributaria.OrdenesDevolucionesService.EstadoPreanalisis;
                else
                    estadoDevolucion = GestionTributaria.OrdenesDevolucionesService.EstadoProcesar;
            }
            GuardarLoteServicios(EsModoCotizacion() ? "REGISTRADA" : EstadoPendienteAprobacion, estadoDevolucion);
        }

        private bool ValidarAccionDevolucionServidor(string estadoSolicitado)
        {
            int idServicio = v.validaNumInt(ddlServicios.SelectedValue);
            int idCli = ObtenerClienteIdSeleccionadoDevolucion();
            if (GestionTributaria.OrdenesDevolucionesService.EsServicioReclamoId(idServicio)
                && !EsModoVentaDefinitivaDevolucion()
                && !EsContinuacionPreanalisisIvaFavorableValida()
                && estadoSolicitado == GestionTributaria.OrdenesDevolucionesService.EstadoProcesar)
            {
                mostrarMensaje("EL RECLAMO REQUIERE PREANÁLISIS Y ACEPTACIÓN DEL CLIENTE ANTES DE REGISTRAR LA VENTA DEFINITIVA");
                ConfigurarBotonesYPreciosDevolucion();
                return false;
            }
            if (idServicio == GestionTributaria.OrdenesDevolucionesService.ServicioIvaDiscapacitadosId
                && estadoSolicitado == GestionTributaria.OrdenesDevolucionesService.EstadoProcesar)
            {
                mostrarMensaje("DEVOLUCIÓN IVA DISCAPACITADOS REQUIERE PREANÁLISIS ANTES DE PROCESAR");
                ConfigurarBotonesYPreciosDevolucion();
                return false;
            }
            if (idServicio == GestionTributaria.OrdenesDevolucionesService.ServicioIvaTerceraEdadId && idCli > 0)
            {
                int grupo = GestionTributaria.OrdenesDevolucionesService.ObtenerGrupoTerceraEdad(idCli);
                if (grupo == 1 && estadoSolicitado == GestionTributaria.OrdenesDevolucionesService.EstadoPreanalisis)
                {
                    mostrarMensaje("TERCERA EDAD CLIENTE ANTIGUO (GRUPO 1) DEBE ENVIARSE DIRECTAMENTE MEDIANTE PROCESAR");
                    ConfigurarBotonesYPreciosDevolucion();
                    return false;
                }
                if (grupo == 1 && estadoSolicitado == GestionTributaria.OrdenesDevolucionesService.EstadoProcesar && !EsSolicitudRenovacion)
                {
                    var infoRec = GestionTributaria.RenovacionesService.ConsultarRecurrenciaGrupo1(idCli, DateTime.Today);
                    if (!infoRec.PermiteProcesar)
                    {
                        mostrarMensaje(infoRec.MensajeBloqueo);
                        ConfigurarBotonesYPreciosDevolucion();
                        return false;
                    }
                }
                if (grupo != 1 && estadoSolicitado == GestionTributaria.OrdenesDevolucionesService.EstadoProcesar)
                {
                    mostrarMensaje("TERCERA EDAD CLIENTE NUEVO (GRUPO 2) REQUIERE PREANÁLISIS ANTES DE PROCESAR");
                    ConfigurarBotonesYPreciosDevolucion();
                    return false;
                }
            }
            return true;
        }

        protected void btnPreanalisisDevolucion_Click(object sender, EventArgs e)
        {
            SincronizarAnioFiscalDesdeFormulario();
            SincronizarValoresRentaDesdeFormulario();
            if ((EsModoDevoluciones() || EsServicioDevolucionSeleccionado())
                && ValidarAccionDevolucionServidor(GestionTributaria.OrdenesDevolucionesService.EstadoPreanalisis))
                GuardarLoteServicios(EstadoPendienteAprobacion, GestionTributaria.OrdenesDevolucionesService.EstadoPreanalisis);
        }

        protected void btnProcesarDevolucion_Click(object sender, EventArgs e)
        {
            if (EsFlujoVentaDefinitivaOContinuacionPreanalisis())
            {
                try
                {
                    if (VentaDefinitivaDevolucionId <= 0)
                        AsegurarVentaDefinitivaBorradorDesdePreanalisisIva();
                    CompletarVentaDefinitivaDevolucion();
                }
                catch (Exception ex)
                {
                    mostrarMensaje(ex.Message);
                }
                return;
            }
            SincronizarAnioFiscalDesdeFormulario();
            SincronizarValoresRentaDesdeFormulario();
            if ((EsModoDevoluciones() || EsServicioDevolucionSeleccionado())
                && ValidarAccionDevolucionServidor(GestionTributaria.OrdenesDevolucionesService.EstadoProcesar))
                GuardarLoteServicios(EstadoPendienteAprobacion, GestionTributaria.OrdenesDevolucionesService.EstadoProcesar);
        }

        private bool CargarVentaDefinitivaDevolucionDesdeQuery()
        {
            int ventaId = v.validaNumInt(Request.QueryString["ventaDefinitiva"]);
            if (!EsModoDevoluciones() || ventaId <= 0)
                return false;

            int usuarioId = v.validaNumInt(Convert.ToString(Session["userId"]));
            try
            {
                var datos = GestionTributaria.OrdenesDevolucionesGestionService.ObtenerDatosVentaDefinitiva(ventaId, usuarioId);
                VentaDefinitivaDevolucionId = datos.VentaId;
                lblIdVenta.Text = datos.VentaId.ToString(CultureInfo.InvariantCulture);

                Datos.CLIENTES cliente = db.CLIENTES.FirstOrDefault(a => a.codCliente == datos.ClienteId);
                if (cliente != null)
                {
                    txtNombreC.Entries.Clear();
                    txtNombreC.Entries.Insert(0, new AutoCompleteBoxEntry(cliente.nombreRazonSocial, cliente.codCliente.ToString()));
                    txtNombreC.Enabled = false;
                    lblIdCliente.Text = cliente.codCliente.ToString();
                    CargaGrid();
                    cagarParametrosCliente(datos.ClienteId);
                    cargaFechaDeclaracionSRI();
                    cargarPeriodicidadServ();
                    ActualizarResumenCliente();
                }

                string srvVal = datos.ServicioId.ToString(CultureInfo.InvariantCulture);
                if (ddlServicios.Items.FindByValue(srvVal) != null)
                {
                    ddlServicios.SelectedValue = srvVal;
                    cbxServicios_SelectedIndexChanged(ddlServicios, EventArgs.Empty);
                    ddlServicios.Enabled = false;
                }

                bool esRetencionIvaPeriodo = GestionTributaria.OrdenesDevolucionesService.EsServicioRetencionIvaId(datos.ServicioId);
                string mesIniVal = esRetencionIvaPeriodo && GestionTributaria.OrdenesDevolucionesService.NumeroMes(datos.MesInicio) > 0
                    ? GestionTributaria.OrdenesDevolucionesService.NumeroMes(datos.MesInicio).ToString(CultureInfo.InvariantCulture)
                    : datos.MesInicio;
                string mesFinVal = esRetencionIvaPeriodo && GestionTributaria.OrdenesDevolucionesService.NumeroMes(datos.MesHasta) > 0
                    ? GestionTributaria.OrdenesDevolucionesService.NumeroMes(datos.MesHasta).ToString(CultureInfo.InvariantCulture)
                    : datos.MesHasta;

                if (esRetencionIvaPeriodo)
                {
                    if (pnlPeriodosContenedor != null) pnlPeriodosContenedor.Visible = true;
                    if (lblPeriodo != null) lblPeriodo.Visible = true;
                    if (lblDesde != null) { lblDesde.Text = "Desde: *"; lblDesde.Visible = true; }
                    if (lblHasta != null) { lblHasta.Text = "Hasta: *"; lblHasta.Visible = true; }
                    if (lblAnioInicio != null) lblAnioInicio.Visible = true;
                    if (txtAnioInicio != null) txtAnioInicio.Visible = true;
                    if (lblMesInicio != null) lblMesInicio.Visible = true;
                    if (ddlMesInicio != null) ddlMesInicio.Visible = true;
                    if (lblAnioHasta != null) lblAnioHasta.Visible = true;
                    if (txtAnioFinal != null) txtAnioFinal.Visible = true;
                    if (lblMesHasta != null) lblMesHasta.Visible = true;
                    if (ddlMesFinal != null) ddlMesFinal.Visible = true;
                }

                if (txtAnioInicio != null && !string.IsNullOrWhiteSpace(datos.AnioInicio))
                {
                    if (txtAnioInicio.Items.FindByValue(datos.AnioInicio) == null)
                        txtAnioInicio.Items.Add(new ListItem(datos.AnioInicio, datos.AnioInicio));
                    txtAnioInicio.SelectedValue = datos.AnioInicio;
                }
                if (ddlMesInicio != null && !string.IsNullOrWhiteSpace(mesIniVal) && ddlMesInicio.Items.FindByValue(mesIniVal) != null)
                    ddlMesInicio.SelectedValue = mesIniVal;
                if (txtAnioFinal != null && !string.IsNullOrWhiteSpace(datos.AnioHasta))
                {
                    if (txtAnioFinal.Items.FindByValue(datos.AnioHasta) == null)
                        txtAnioFinal.Items.Add(new ListItem(datos.AnioHasta, datos.AnioHasta));
                    txtAnioFinal.SelectedValue = datos.AnioHasta;
                }
                if (ddlMesFinal != null && !string.IsNullOrWhiteSpace(mesFinVal) && ddlMesFinal.Items.FindByValue(mesFinVal) != null)
                    ddlMesFinal.SelectedValue = mesFinVal;

                if (esRetencionIvaPeriodo)
                {
                    if (txtAnioInicio != null) txtAnioInicio.Enabled = false;
                    if (ddlMesInicio != null) ddlMesInicio.Enabled = false;
                    if (txtAnioFinal != null) txtAnioFinal.Enabled = false;
                    if (ddlMesFinal != null) ddlMesFinal.Enabled = false;

                    int pInicial = datos.Periodicidad.GetValueOrDefault();
                    if (pInicial != 4 && pInicial != 6 && pInicial != 7 && datos.FechaDesde.Year > 1900 && datos.FechaHasta.Year > 1900)
                    {
                        int mesesDif = (datos.FechaHasta.Year - datos.FechaDesde.Year) * 12 + (datos.FechaHasta.Month - datos.FechaDesde.Month) + 1;
                        if (datos.FechaDesde.Year == datos.FechaHasta.Year && datos.FechaDesde.Month == 1 && datos.FechaHasta.Month == 12 && mesesDif == 12)
                            pInicial = 7;
                        else if (datos.FechaDesde.Year == datos.FechaHasta.Year && mesesDif == 6 && (datos.FechaDesde.Month == 1 || datos.FechaDesde.Month == 7))
                            pInicial = 6;
                        else
                            pInicial = 4;
                    }
                    if (pInicial > 0 && ddlPeriodicidad != null && ddlPeriodicidad.Items.FindByValue(pInicial.ToString(CultureInfo.InvariantCulture)) != null)
                        ddlPeriodicidad.SelectedValue = pInicial.ToString(CultureInfo.InvariantCulture);
                    PrepararPeriodicidadComercial();
                    if (pInicial > 0)
                        ActualizarMensajeCoherenciaPeriodicidadDefinitiva(pInicial, false);
                }

                lblNumProceso.Text = datos.Proceso ?? string.Empty;
                txtCotizacion.Text = datos.NumCotizacion ?? string.Empty;
                txtDetalle.Text = datos.Detalle ?? string.Empty;
                txtEspecificaciones.Text = !string.IsNullOrWhiteSpace(datos.Especificaciones)
                    ? datos.Especificaciones
                    : (datos.Observacion ?? string.Empty);

                if (EsServicioRentaSeleccionado())
                {
                    var periodosExistentes = GestionTributaria.ReclamoRentaPeriodosService.ObtenerPeriodosVenta(ventaId);
                    if (periodosExistentes.Count > 0)
                    {
                        if (hfRentaPeriodos != null)
                            hfRentaPeriodos.Value = string.Join(",", periodosExistentes);
                        txtProyeccionAnioFiscal.SelectedDate = new DateTime(periodosExistentes[0], 1, 1);
                        divProyeccionAnioFiscal.Attributes["data-ejercicio-confirmado"] = periodosExistentes[0].ToString(CultureInfo.InvariantCulture);
                        divProyeccionAnioFiscal.Attributes["data-ejercicios-confirmados"] = string.Join(",", periodosExistentes);
                    }
                    else if (int.TryParse(datos.AnioInicio, out int ejercicio) && ejercicio >= 2000 && ejercicio <= 2100)
                    {
                        txtProyeccionAnioFiscal.SelectedDate = new DateTime(ejercicio, 1, 1);
                        divProyeccionAnioFiscal.Attributes["data-ejercicio-confirmado"] = datos.AnioInicio;
                    }
                    txtProyeccionAnioFiscal.Enabled = false;
                }

                GestionTributaria.ResumenEstadoTarifaVentaDto estadoTarifaRetencion = null;
                bool aplicaAutorizacionTarifa = GestionTributaria.OrdenesDevolucionesService.EsServicioReclamoId(datos.ServicioId);
                if (aplicaAutorizacionTarifa)
                {
                    estadoTarifaRetencion = GestionTributaria.CambioTarifaAutorizacionService.ObtenerEstadoTarifaParaVenta(db, datos.ServicioId, ventaId, datos.ValorRecuperable);
                    if (!datos.VentaDefinitivaRegistradaPendienteAnticipo && estadoTarifaRetencion.UltimaSolicitud != null && estadoTarifaRetencion.UltimaSolicitud.Borrador != null)
                    {
                        var b = estadoTarifaRetencion.UltimaSolicitud.Borrador;
                        if (txtDetalle != null && !string.IsNullOrWhiteSpace(b.Detalle)) txtDetalle.Text = b.Detalle;
                        if (txtEspecificaciones != null && !string.IsNullOrWhiteSpace(b.Especificaciones)) txtEspecificaciones.Text = b.Especificaciones;
                        if (txtDescuento != null) txtDescuento.Text = b.DescuentoPorcentaje.ToString("0.##", CultureInfo.InvariantCulture);
                        if (txtExtra != null) txtExtra.Text = b.CargoExtra.ToString("0.##", CultureInfo.InvariantCulture);
                        if (chkNegociacionConNumeros != null) chkNegociacionConNumeros.Checked = b.NegociacionConNumeros;
                        DateTime fechaBorrador;
                        if (txtFechaVenta != null && !string.IsNullOrWhiteSpace(b.FechaVentaIso) && DateTime.TryParseExact(b.FechaVentaIso, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out fechaBorrador))
                            txtFechaVenta.SelectedDate = fechaBorrador;
                    }
                }

                if (datos.ValorRecuperable > 0m)
                {
                    txtValorReclamo.Text = datos.ValorRecuperable.ToString("0.00", CultureInfo.InvariantCulture);
                    if (aplicaAutorizacionTarifa)
                    {
                        var solicitud = estadoTarifaRetencion.UltimaSolicitud;
                        decimal porcentajeIva = !datos.VentaDefinitivaRegistradaPendienteAnticipo && solicitud != null
                            ? solicitud.PorcentajeIva
                            : (datos.PorcentajeIva ?? PorcentajeIvaCotizacionActual());
                        if (esRetencionIvaPeriodo && porcentajeIva <= 0m) porcentajeIva = 15m;
                        ListItem opcionIva = ddlIva.Items.Cast<ListItem>()
                            .FirstOrDefault(item => v.validaNum(item.Value) == porcentajeIva);
                        if (opcionIva == null)
                            ddlIva.Items.Add(opcionIva = new ListItem(FormatoCotizacion(porcentajeIva) + "%", FormatoCotizacion(porcentajeIva)));
                        ddlIva.SelectedValue = opcionIva.Value;

                        bool usarTasaGuardada = datos.Tasa > 0m && datos.TotalVentaRegistrada > 0m
                            && (datos.VentaDefinitivaRegistradaPendienteAnticipo || (esRetencionIvaPeriodo && solicitud == null));
                        decimal tasa = usarTasaGuardada ? datos.Tasa : estadoTarifaRetencion.TarifaAplicable;
                        if (esRetencionIvaPeriodo && tasa <= 0m) tasa = datos.Tasa;
                        txtTasa.Text = tasa > 0m ? FormatoCotizacion(tasa) : string.Empty;
                        decimal valorBase = usarTasaGuardada && esRetencionIvaPeriodo
                            ? decimal.Round(datos.TotalVentaRegistrada / (1m + porcentajeIva / 100m), 2, RedondeoImportesVenta())
                            : decimal.Round(datos.ValorRecuperable * tasa / 100m, 2, RedondeoImportesVenta());
                        txtValorSolicitar.Text = FormatoCotizacion(valorBase);
                    }
                    else if (datos.ValorServicioPropuesto > 0m)
                    {
                        decimal porcentajeIva = datos.PorcentajeIva ?? PorcentajeIvaCotizacionActual();
                        ListItem opcionIva = ddlIva.Items.Cast<ListItem>()
                            .FirstOrDefault(item => v.validaNum(item.Value) == porcentajeIva);
                        if (opcionIva == null)
                            ddlIva.Items.Add(opcionIva = new ListItem(FormatoCotizacion(porcentajeIva) + "%", FormatoCotizacion(porcentajeIva)));
                        ddlIva.SelectedValue = opcionIva.Value;

                        var servicio = ServicioSeleccionadoCotizacion();
                        decimal tasa = datos.Tasa > 0m ? datos.Tasa
                            : GestionTributaria.OrdenesDevolucionesGestionService.ObtenerTasaReclamoRenta(db, servicio, datos.ValorRecuperable);
                        txtTasa.Text = FormatoCotizacion(tasa);
                        txtValorSolicitar.Text = FormatoCotizacion(datos.ValorServicioPropuesto / (1m + porcentajeIva / 100m));
                    }
                    else
                    {
                        txtTasa_TextChanged(txtValorReclamo, EventArgs.Empty);
                    }
                }

                ViewState["VentaDefinitivaPagosReconocidos"] = datos.PagosReconocidos;
                ViewState["VentaDefinitivaAnticipoStandBy"] = datos.AnticipoPendienteStandBy;
                ViewState["VentaDefinitivaPendienteAnticipo"] = datos.VentaDefinitivaRegistradaPendienteAnticipo;

                ConfigurarBotonesYPreciosDevolucion();
                AplicarRestriccionesPagoServicio();
                if (ddlCondiciones != null && ddlCondiciones.Items.FindByValue(CondicionCredito) != null)
                {
                    string condBorrador = (!datos.VentaDefinitivaRegistradaPendienteAnticipo && estadoTarifaRetencion != null && estadoTarifaRetencion.UltimaSolicitud != null && estadoTarifaRetencion.UltimaSolicitud.Borrador != null)
                        ? estadoTarifaRetencion.UltimaSolicitud.Borrador.CondicionPago
                        : datos.CondicionPagoActual;
                    bool exentoSinAnt = GestionTributaria.VentaSinAnticipoAutorizacionService.UsuarioEstaExento(usuarioId);
                    bool sinAnticipoAprobado = !datos.VentaDefinitivaRegistradaPendienteAnticipo
                        && GestionTributaria.VentaSinAnticipoAutorizacionService.ObtenerEstadoParaVenta(ventaId).TieneAutorizacionAprobada;
                    bool permiteSinAnticipo = sinAnticipoAprobado || exentoSinAnt || !EsVentaDefinitivaSinAnticipoRestringida();
                    ddlCondiciones.SelectedValue = (condBorrador == CondicionContado && permiteSinAnticipo) && ddlCondiciones.Items.FindByValue(CondicionContado) != null
                        ? CondicionContado
                        : CondicionCredito;
                }
                AplicarRestriccionesPagoServicio();
                calculoTotal();
                ConfigurarNegociacionConNumeros();
                ActualizarEstadoDocumentoFirmadoVentaDefinitiva(datos.DocumentoFirmado);
                if (aplicaAutorizacionTarifa)
                {
                    ActualizarPanelCambioTarifaVentaDefinitiva(datos.ServicioId, datos.ValorRecuperable, estadoTarifaRetencion, datos.VentaDefinitivaRegistradaPendienteAnticipo);
                }
                CargarExpedienteDevolucionSiAplica();
                if (EsServicioRentaSeleccionado())
                    cargaRequisitos(ventaId);

                if (datos.VentaDefinitivaRegistradaPendienteAnticipo)
                {
                    AbrirModalAnticipoDefinitivo(datos.TotalVentaRegistrada > 0m ? datos.TotalVentaRegistrada : v.validaNum(lblTotal.Text));
                    mostrarMensaje("La venta definitiva CON ANTICIPO ya está registrada. Complete los datos del anticipo para enviarlo a validación de Cobranza.");
                }
                else if (estadoTarifaRetencion != null && estadoTarifaRetencion.TieneSolicitudPendiente)
                {
                    mostrarMensaje("Solicitud de cambio de tarifa PENDIENTE de autorización por ADMINISTRADOR o GERENCIA GENERAL. No se puede cerrar la venta ni registrar anticipo hasta su resolución.");
                }
                else if (estadoTarifaRetencion != null && estadoTarifaRetencion.TieneContrapropuestaPendiente)
                {
                    mostrarMensaje("Existe una CONTRAPROPUESTA DE TARIFA pendiente de respuesta del cliente. Registre en pantalla si el cliente acepta, negocia o finaliza la oportunidad.");
                }
                else if (estadoTarifaRetencion != null && estadoTarifaRetencion.EstaCerradaSinVenta)
                {
                    mostrarMensaje("Esta oportunidad fue CERRADA SIN VENTA tras no aceptación de la contrapropuesta tarifaria.");
                }
                else
                {
                    mostrarMensaje("Preanálisis aceptado por el cliente (Valor recuperable confirmado: USD "
                        + datos.ValorRecuperable.ToString("N2") + "). Complete las condiciones comerciales de la venta definitiva y pulse Continuar.");
                }
                return true;
            }
            catch (Exception ex)
            {
                VentaDefinitivaDevolucionId = 0;
                mostrarMensaje(ex.Message);
                return false;
            }
        }

        private string ObtenerTagBorradorPreanalisisIva(int oportunidadId, int preanalisisId)
        {
            return oportunidadId > 0
                ? string.Format(CultureInfo.InvariantCulture, "OP{0}-PA{1}", oportunidadId, preanalisisId)
                : string.Format(CultureInfo.InvariantCulture, "PA{0}", preanalisisId);
        }

        private int BuscarVentaDefinitivaBorradorPreanalisisIva(int clienteId, int servicioId, string tag)
        {
            if (clienteId <= 0 || servicioId <= 0 || string.IsNullOrWhiteSpace(tag))
                return 0;
            return db.Database.SqlQuery<int?>(@"
                SELECT TOP 1 cs.sec
                FROM dbo.GTCLIENTESSERVICIOS cs
                INNER JOIN dbo.GTORDENESDEVOLUCIONES od ON od.VentaId = cs.sec
                WHERE cs.idCliente = @clienteId
                  AND cs.idServicio = @servicioId
                  AND cs.NumCotizacion = @tag
                  AND ISNULL(cs.vendido, 0) = 0
                  AND ISNULL(cs.estadoEliminado, 'NO') <> 'SI'
                  AND od.Estado = 'PREANALISIS'
                ORDER BY cs.sec DESC",
                new SqlParameter("@clienteId", clienteId),
                new SqlParameter("@servicioId", servicioId),
                new SqlParameter("@tag", tag)).FirstOrDefault() ?? 0;
        }

        private void VincularVentaDefinitivaBorradorExistenteSiExiste()
        {
            if (VentaDefinitivaDevolucionId > 0 || !EsContinuacionPreanalisisIvaFavorableValida())
                return;

            int preanalisisId = v.validaNumInt(Request.QueryString["preanalisisId"]);
            int oportunidadId = v.validaNumInt(Request.QueryString["oportunidadId"]);
            int clienteId = ObtenerClienteIdSeleccionadoDevolucion();
            int servicioId = ddlServicios == null ? 0 : v.validaNumInt(ddlServicios.SelectedValue);
            string tag = ObtenerTagBorradorPreanalisisIva(oportunidadId, preanalisisId);

            int ventaExistente = BuscarVentaDefinitivaBorradorPreanalisisIva(clienteId, servicioId, tag);
            if (ventaExistente <= 0)
                return;

            VentaDefinitivaDevolucionId = ventaExistente;
            if (lblIdVenta != null)
                lblIdVenta.Text = ventaExistente.ToString(CultureInfo.InvariantCulture);

            decimal valorRec = v.validaNum(txtValorReclamo != null ? txtValorReclamo.Text : "0");
            AplicarRestriccionesPagoServicio();
            calculoTotal();
            ActualizarPanelCambioTarifaVentaDefinitiva(servicioId, valorRec);
            ActualizarEstadoDocumentoFirmadoVentaDefinitiva();
            ConfigurarBotonesYPreciosDevolucion();
        }

        private int AsegurarVentaDefinitivaBorradorDesdePreanalisisIva()
        {
            if (VentaDefinitivaDevolucionId > 0)
                return VentaDefinitivaDevolucionId;

            if (!EsContinuacionPreanalisisIvaFavorableValida())
                throw new InvalidOperationException("NO SE IDENTIFICÓ LA SOLICITUD DE PREANÁLISIS PARA REGISTRAR LA VENTA DEFINITIVA.");

            int usuarioId = v.validaNumInt(Convert.ToString(Session["userId"]));
            int preanalisisId = v.validaNumInt(Request.QueryString["preanalisisId"]);
            int oportunidadId = v.validaNumInt(Request.QueryString["oportunidadId"]);
            int clienteId = ObtenerClienteIdSeleccionadoDevolucion();
            int servicioId = ddlServicios == null ? 0 : v.validaNumInt(ddlServicios.SelectedValue);
            if (clienteId <= 0 || servicioId <= 0)
                throw new InvalidOperationException("Seleccione el cliente y el servicio antes de continuar.");

            string tag = ObtenerTagBorradorPreanalisisIva(oportunidadId, preanalisisId);
            int existente = BuscarVentaDefinitivaBorradorPreanalisisIva(clienteId, servicioId, tag);
            if (existente > 0)
            {
                VentaDefinitivaDevolucionId = existente;
                if (lblIdVenta != null) lblIdVenta.Text = existente.ToString(CultureInfo.InvariantCulture);
                return existente;
            }

            var datosPre = new GestionTributaria.PreanalisisIvaProspectoService(usuarioId).ObtenerDatosContinuacion(preanalisisId);
            bool esRetencionIva = GestionTributaria.OrdenesDevolucionesService.EsServicioRetencionIvaId(servicioId);

            string anioInicioStr = txtAnioInicio != null ? txtAnioInicio.SelectedValue : string.Empty;
            string mesInicioStr = ddlMesInicio != null ? ddlMesInicio.SelectedValue : string.Empty;
            string anioHastaStr = txtAnioFinal != null ? txtAnioFinal.SelectedValue : string.Empty;
            string mesHastaStr = ddlMesFinal != null ? ddlMesFinal.SelectedValue : string.Empty;

            if (datosPre != null && datosPre.PeriodoInicial.HasValue && (string.IsNullOrWhiteSpace(anioInicioStr) || v.validaNumInt(mesInicioStr) <= 0))
            {
                anioInicioStr = datosPre.PeriodoInicial.Value.Year.ToString(CultureInfo.InvariantCulture);
                mesInicioStr = datosPre.PeriodoInicial.Value.Month.ToString(CultureInfo.InvariantCulture);
            }
            if (datosPre != null && datosPre.PeriodoFinal.HasValue && (string.IsNullOrWhiteSpace(anioHastaStr) || v.validaNumInt(mesHastaStr) <= 0))
            {
                anioHastaStr = datosPre.PeriodoFinal.Value.Year.ToString(CultureInfo.InvariantCulture);
                mesHastaStr = datosPre.PeriodoFinal.Value.Month.ToString(CultureInfo.InvariantCulture);
            }

            List<int> periodosRentaBorrador = null;
            DateTime fechaDesde;
            DateTime fechaHasta;
            if (esRetencionIva)
            {
                int a1, m1, a2, m2;
                GestionTributaria.OrdenesDevolucionesGestionService.ValidarYConstruirPeriodoRetencionIva(
                    servicioId, anioInicioStr, mesInicioStr, anioHastaStr, mesHastaStr,
                    out a1, out m1, out a2, out m2, out fechaDesde, out fechaHasta);
                anioInicioStr = a1.ToString(CultureInfo.InvariantCulture);
                mesInicioStr = m1.ToString(CultureInfo.InvariantCulture);
                anioHastaStr = a2.ToString(CultureInfo.InvariantCulture);
                mesHastaStr = m2.ToString(CultureInfo.InvariantCulture);
            }
            else
            {
                var preList = GestionTributaria.ReclamoRentaPeriodosService.ObtenerPeriodosPreanalisis(preanalisisId);
                if (preList.Count > 0)
                    periodosRentaBorrador = GestionTributaria.ReclamoRentaPeriodosService.ValidarYNormalizarPeriodos(preList);
                else if (hfRentaPeriodos != null && !string.IsNullOrWhiteSpace(hfRentaPeriodos.Value))
                    periodosRentaBorrador = LeerPeriodosRentaSeleccionados();
                else
                {
                    int anioRenta = v.validaNumInt(anioHastaStr);
                    if (anioRenta <= 0) anioRenta = v.validaNumInt(anioInicioStr);
                    if (anioRenta <= 0 && txtProyeccionAnioFiscal != null && txtProyeccionAnioFiscal.SelectedDate.HasValue)
                        anioRenta = txtProyeccionAnioFiscal.SelectedDate.Value.Year;
                    if (anioRenta <= 0) anioRenta = DateTime.Today.Year;
                    periodosRentaBorrador = GestionTributaria.ReclamoRentaPeriodosService.ValidarYNormalizarPeriodos(new[] { anioRenta });
                }
                anioInicioStr = periodosRentaBorrador.First().ToString(CultureInfo.InvariantCulture);
                anioHastaStr = periodosRentaBorrador.Last().ToString(CultureInfo.InvariantCulture);
                mesInicioStr = "1";
                mesHastaStr = "12";
                fechaDesde = new DateTime(periodosRentaBorrador.First(), 1, 1);
                fechaHasta = new DateTime(periodosRentaBorrador.Last(), 12, 31);
            }

            decimal valorReclamo = v.validaNum(txtValorReclamo != null ? txtValorReclamo.Text : "0");
            if (valorReclamo <= 0m && datosPre != null && datosPre.Valor.HasValue)
                valorReclamo = datosPre.Valor.Value;
            decimal tasa = v.validaNum(txtTasa != null ? txtTasa.Text : "0");
            decimal valorBase = v.validaNum(txtValorSolicitar != null ? txtValorSolicitar.Text : "0");
            decimal porcentajeIva = ddlIva != null ? v.validaNum(ddlIva.SelectedValue) : 15m;
            if (porcentajeIva <= 0m) porcentajeIva = 15m;
            DateTime fechaVenta = (txtFechaVenta != null && txtFechaVenta.SelectedDate.HasValue) ? txtFechaVenta.SelectedDate.Value : DateTime.Today;
            string nombreSrv = (ddlServicios.SelectedItem != null ? ddlServicios.SelectedItem.Text : string.Empty) ?? string.Empty;
            DateTime fechaEntrega = GestionTributaria.OrdenesDevolucionesService.CalcularFechaEntrega(nombreSrv, fechaVenta);

            int ventaId = 0;
            using (var contexto = new Datos.DB_9AE444_facturacionAvEntities())
            using (var tx = contexto.Database.BeginTransaction(IsolationLevel.Serializable))
            {
                var registro = new Datos.GTCLIENTESSERVICIOS
                {
                    fechaRegistro = fechaVenta,
                    FechaVenta = fechaVenta,
                    NumCotizacion = tag,
                    OportunidadId = oportunidadId > 0 ? (int?)oportunidadId : null,
                    proceso = "PREANALISIS-IVA-" + preanalisisId.ToString(CultureInfo.InvariantCulture),
                    total = 0m,
                    iva = 0m,
                    anticipo = 0m,
                    condicionesPago = CondicionCredito,
                    institucion = GestionTributaria.OrdenesDevolucionesService.InstitucionSri,
                    Especificaciones = txtEspecificaciones != null ? txtEspecificaciones.Text : string.Empty,
                    FechaEntrega = fechaEntrega,
                    idCliente = clienteId,
                    idServicio = servicioId,
                    idVendedor1 = usuarioId,
                    idVendedor2 = 0,
                    porcentajeIva = porcentajeIva,
                    aprobacion = "NO REQUIERE APROBACION",
                    estadoAprobado = EstadoPendienteAprobacion,
                    estadoEliminado = "NO",
                    valor = valorBase,
                    rebaja = "0",
                    anio = anioInicioStr,
                    mes = mesInicioStr,
                    anioHasta = anioHastaStr,
                    mesHasta = mesHastaStr,
                    Detalle = txtDetalle != null ? txtDetalle.Text : string.Empty,
                    cargoExtra = 0m,
                    lineaServicio = ddlServicioLinea != null ? ddlServicioLinea.SelectedValue : "TRIBUTARIA",
                    idUser = usuarioId,
                    estado = GestionTributaria.OrdenesDevolucionesService.EstadoPreanalisis,
                    idEjecutivoCuenta = ddlEjecutivoCuenta != null ? v.validaNumInt(ddlEjecutivoCuenta.SelectedValue) : 0,
                    TasaDevolucion = tasa,
                    valorReclamo = valorReclamo,
                    estadoProceso = 2,
                    vendido = false
                };
                contexto.GTCLIENTESSERVICIOS.Add(registro);
                contexto.SaveChanges();
                ventaId = registro.sec;

                var cn = (SqlConnection)contexto.Database.Connection;
                var sqlTx = (SqlTransaction)tx.UnderlyingTransaction;

                if (periodosRentaBorrador != null && periodosRentaBorrador.Count > 0)
                    GestionTributaria.ReclamoRentaPeriodosService.GuardarPeriodosVenta(cn, sqlTx, ventaId, periodosRentaBorrador, usuarioId);

                int ordenId;
                using (var cmdOrden = new SqlCommand(@"
                    INSERT INTO dbo.GTORDENESDEVOLUCIONES
                        (VentaId, Estado, FechaDesde, FechaHasta, FechaCreacion, CreadoPor, FechaActualizacion, ActualizadoPor, ValorSaldoFavorEstimado)
                    VALUES
                        (@venta, @estado, @desde, @hasta, GETDATE(), @usuario, GETDATE(), @usuario, @valorSaldo);
                    SELECT CAST(SCOPE_IDENTITY() AS int);", cn, sqlTx))
                {
                    cmdOrden.Parameters.AddWithValue("@venta", ventaId);
                    cmdOrden.Parameters.AddWithValue("@estado", GestionTributaria.OrdenesDevolucionesService.EstadoPreanalisis);
                    cmdOrden.Parameters.AddWithValue("@desde", fechaDesde.Date);
                    cmdOrden.Parameters.AddWithValue("@hasta", fechaHasta.Date);
                    cmdOrden.Parameters.AddWithValue("@usuario", usuarioId);
                    cmdOrden.Parameters.AddWithValue("@valorSaldo", valorReclamo > 0m ? (object)valorReclamo : DBNull.Value);
                    ordenId = Convert.ToInt32(cmdOrden.ExecuteScalar(), CultureInfo.InvariantCulture);
                }

                using (var cmdHist = new SqlCommand(@"
                    IF OBJECT_ID('dbo.GTOrdenDevolucionHistorial', 'U') IS NOT NULL
                    BEGIN
                        INSERT INTO dbo.GTOrdenDevolucionHistorial
                            (OrdenId, Etapa, Departamento, Aceptacion, ValorRecuperable, ValorServicioPropuesto, Observaciones, Evidencia, UsuarioId)
                        VALUES
                            (@ordenId, 'ACEPTADA', 'COMERCIAL', 'ACEPTADA', @valorRec, @valorSrv, @obs, NULL, @usuario);
                    END", cn, sqlTx))
                {
                    cmdHist.Parameters.AddWithValue("@ordenId", ordenId);
                    cmdHist.Parameters.AddWithValue("@valorRec", valorReclamo > 0m ? (object)valorReclamo : DBNull.Value);
                    cmdHist.Parameters.AddWithValue("@valorSrv", valorBase > 0m ? (object)valorBase : DBNull.Value);
                    cmdHist.Parameters.AddWithValue("@obs", "Continuación desde Preanálisis de IVA favorable #" + preanalisisId + (oportunidadId > 0 ? " (Oportunidad #" + oportunidadId + ")" : string.Empty));
                    cmdHist.Parameters.AddWithValue("@usuario", usuarioId);
                    cmdHist.ExecuteNonQuery();
                }

                tx.Commit();
            }

            if (esRetencionIva && !GestionTributaria.PropuestaComercialRetencionIvaService.TienePropuestaAlmacenadaEnCliente360(ventaId))
            {
                GestionTributaria.PropuestaComercialRetencionIvaService.GenerarYAlmacenarEnCliente360(ventaId, usuarioId, false);
            }
            if (GestionTributaria.OrdenesDevolucionesService.EsReclamoRentaId(servicioId))
            {
                int ordenRentaId = GestionTributaria.DevolucionDocumentalService.ObtenerOrdenIdPorVenta(ventaId);
                GestionTributaria.RentaInformeDiagnosticoWordService.SincronizarInformePreanalisisEnCliente360(
                    preanalisisId, ventaId, ordenRentaId, usuarioId, Server.MapPath("~/"));
            }

            VentaDefinitivaDevolucionId = ventaId;
            if (lblIdVenta != null)
                lblIdVenta.Text = ventaId.ToString(CultureInfo.InvariantCulture);

            return ventaId;
        }

        private void CompletarVentaDefinitivaDevolucion()
        {
            int ventaId = VentaDefinitivaDevolucionId;
            int usuarioId = v.validaNumInt(Convert.ToString(Session["userId"]));
            if (ventaId <= 0)
            {
                mostrarMensaje("NO SE IDENTIFICÓ LA SOLICITUD DE PREANÁLISIS PARA REGISTRAR LA VENTA DEFINITIVA.");
                return;
            }

            try
            {
                bool esRenta = EsServicioRentaSeleccionado();
                if (esRenta || EsVentaDefinitivaRetencionIva())
                {
                    if (!ValidarPeriodicidadComercial())
                        return;
                }
                if (esRenta)
                {
                    if (!ValidarSeleccionRequisitos())
                        return;
                }
                if (EsVentaDefinitivaConAutorizacionTarifa())
                {
                    int servicioId = v.validaNumInt(ddlServicios.SelectedValue);
                    decimal tarifaOficial = GestionTributaria.CambioTarifaAutorizacionService.ValidarPuedeCerrarVentaDefinitiva(
                        db, servicioId, ventaId, v.validaNum(txtValorReclamo.Text), v.validaNum(txtTasa.Text));
                    txtTasa.Text = FormatoCotizacion(tarifaOficial);
                    calculaTasa(false);
                }
                calculoTotal();
                decimal valorBase = v.validaNum(txtValorSolicitar.Text);
                decimal descuento = v.validaNum(txtDescuento.Text);
                decimal cargoExtra = v.validaNum(txtExtra.Text);
                decimal porcentajeIva = v.validaNum(ddlIva.SelectedValue);
                decimal valorIva = v.validaNum(lblValorIva.Text);
                decimal total = v.validaNum(lblTotal.Text);
                decimal valorReclamo = v.validaNum(txtValorReclamo.Text);
                decimal tasa = v.validaNum(txtTasa.Text);
                string condicion = ddlCondiciones.SelectedValue;

                if (total <= 0m)
                    throw new InvalidOperationException("El valor total del servicio debe ser mayor a cero.");
                if (condicion != CondicionContado && condicion != CondicionCredito)
                    throw new InvalidOperationException("Seleccione la condición de pago (SIN ANTICIPO o CON ANTICIPO).");
                if (condicion == CondicionContado && GestionTributaria.OrdenesDevolucionesService.EsServicioReclamoId(v.validaNumInt(ddlServicios.SelectedValue)))
                    GestionTributaria.VentaSinAnticipoAutorizacionService.ValidarPuedeRegistrarSinAnticipo(ventaId, usuarioId);

                if (EsVentaDefinitivaRetencionIva())
                {
                    if (fuDocumentoFirmadoVenta != null && fuDocumentoFirmadoVenta.HasFile)
                    {
                        GestionTributaria.VentaDevolucionArchivoValidator.ValidarTamanoArchivo(fuDocumentoFirmadoVenta.PostedFile);
                        var docSubido = GestionTributaria.DocumentoFirmadoClienteService.AlmacenarEnCliente360(
                            ventaId,
                            fuDocumentoFirmadoVenta.FileName,
                            fuDocumentoFirmadoVenta.PostedFile != null ? fuDocumentoFirmadoVenta.PostedFile.ContentType : string.Empty,
                            fuDocumentoFirmadoVenta.FileBytes,
                            usuarioId);
                        ActualizarEstadoDocumentoFirmadoVentaDefinitiva(docSubido);
                    }

                    if (fuContratoFirmadoVenta != null && fuContratoFirmadoVenta.HasFile)
                    {
                        GestionTributaria.VentaDevolucionArchivoValidator.ValidarTamanoArchivo(fuContratoFirmadoVenta.PostedFile);
                        var ctrSubido = GestionTributaria.ContratoServiciosRetencionIvaService.AlmacenarContratoFirmadoEnCliente360(
                            ventaId,
                            fuContratoFirmadoVenta.FileName,
                            fuContratoFirmadoVenta.PostedFile != null ? fuContratoFirmadoVenta.PostedFile.ContentType : string.Empty,
                            fuContratoFirmadoVenta.FileBytes,
                            usuarioId);
                        ActualizarEstadoDocumentoFirmadoVentaDefinitiva(null, null, ctrSubido);
                    }

                    if (!GestionTributaria.ContratoServiciosRetencionIvaService.TieneContratoFirmadoAlmacenadoEnCliente360(ventaId))
                    {
                        MostrarMensajePanelDocumentacion(lblContratoFirmadoMensaje, "Debe adjuntar y almacenar en Cliente 360 el contrato firmado por el cliente para cerrar la venta.", true);
                        throw new InvalidOperationException("Debe adjuntar y almacenar el contrato firmado por el cliente para cerrar la venta definitiva.");
                    }
                }

                DateTime fechaVenta = txtFechaVenta.SelectedDate ?? DateTime.Today;
                string nombreSrv = ddlServicios.SelectedItem != null ? ddlServicios.SelectedItem.Text : string.Empty;
                DateTime fechaEntrega = GestionTributaria.OrdenesDevolucionesService.CalcularFechaEntrega(nombreSrv, fechaVenta);
                bool negociacion = chkNegociacionConNumeros != null && chkNegociacionConNumeros.Checked;

                if (esRenta)
                {
                    if (fuDocumentoFirmadoVenta != null && fuDocumentoFirmadoVenta.HasFile)
                    {
                        GestionTributaria.VentaDevolucionArchivoValidator.ValidarTamanoArchivo(fuDocumentoFirmadoVenta.PostedFile);
                        var docSubidoRenta = GestionTributaria.DocumentoFirmadoClienteService.AlmacenarEnCliente360(
                            ventaId,
                            fuDocumentoFirmadoVenta.FileName,
                            fuDocumentoFirmadoVenta.PostedFile != null ? fuDocumentoFirmadoVenta.PostedFile.ContentType : string.Empty,
                            fuDocumentoFirmadoVenta.FileBytes,
                            usuarioId);
                        ActualizarEstadoDocumentoFirmadoVentaDefinitiva(docSubidoRenta);
                    }
                    if (fuContratoFirmadoVenta != null && fuContratoFirmadoVenta.HasFile)
                    {
                        GestionTributaria.VentaDevolucionArchivoValidator.ValidarTamanoArchivo(fuContratoFirmadoVenta.PostedFile);
                        var ctrSubidoRenta = GestionTributaria.ContratoServiciosReclamoRentaService.AlmacenarContratoFirmadoEnCliente360(
                            ventaId,
                            fuContratoFirmadoVenta.FileName,
                            fuContratoFirmadoVenta.PostedFile != null ? fuContratoFirmadoVenta.PostedFile.ContentType : string.Empty,
                            fuContratoFirmadoVenta.FileBytes,
                            usuarioId);
                        ActualizarEstadoDocumentoFirmadoVentaDefinitiva(null, null, ctrSubidoRenta);
                    }

                    var erroresDocumentos = GuardarDocumentoDevolucionSiExiste(ventaId)
                        .Where(mensaje => !mensaje.StartsWith("Documento cargado:", StringComparison.OrdinalIgnoreCase))
                        .ToList();
                    CargarExpedienteDevolucion(ventaId);
                    if (erroresDocumentos.Count > 0)
                        throw new InvalidOperationException(string.Join(" | ", erroresDocumentos));
                    ExigirDocumentosObligatoriosRenta(ventaId);
                }

                var input = new GestionTributaria.OrdenesDevolucionesGestionService.VentaDefinitivaInput
                {
                    VentaId = ventaId,
                    ValorReclamo = valorReclamo,
                    TasaDevolucion = tasa,
                    ValorBase = valorBase,
                    DescuentoPorcentaje = descuento,
                    CargoExtra = cargoExtra,
                    PorcentajeIva = porcentajeIva,
                    ValorIva = valorIva,
                    Total = total,
                    CondicionPago = condicion,
                    Detalle = txtDetalle != null ? txtDetalle.Text : string.Empty,
                    Especificaciones = txtEspecificaciones != null ? txtEspecificaciones.Text : string.Empty,
                    Observacion = txtEspecificaciones != null ? txtEspecificaciones.Text : string.Empty,
                    NegociacionConNumeros = negociacion,
                    ContratoFirmado = true,
                    FechaVenta = fechaVenta,
                    FechaEntrega = fechaEntrega,
                    Periodicidad = (esRenta || EsVentaDefinitivaRetencionIva()) && UsarPeriodicidadComercial() ? PeriodicidadComercialParaGuardar() : null,
                    Requisitos = esRenta ? GestionTributaria.FormularioVentaCampos.CapturarRequisitos(rdgRequisitos) : null
                };

                string destino = GestionTributaria.OrdenesDevolucionesGestionService.RegistrarVentaDefinitivaReclamo(input, usuarioId);
                if (destino == "PENDIENTE_ANTICIPO")
                {
                    ViewState["VentaDefinitivaPendienteAnticipo"] = true;
                    AbrirModalAnticipoDefinitivo(total);
                    return;
                }

                VentaDefinitivaDevolucionId = 0;
                if (destino == "COBRANZA")
                {
                    Session["od_mensaje"] = "Venta definitiva registrada CON ANTICIPO. El anticipo fue enviado a Cobranza (STAND_BY) para verificación y asignación antes de pasar a Análisis.";
                    Response.Redirect("~/GestionTributaria/OrdenesDevueltas.aspx?bandeja=COBRANZA&area=COBRANZA", false);
                }
                else if (destino == "FLUJO")
                {
                    Session["od_mensaje"] = "Venta definitiva registrada al CONTADO. La orden fue enviada a Análisis (Flujo) para continuar el proceso.";
                    Response.Redirect("~/GestionTributaria/PrincipalFlujo.aspx?servicio=" + ventaId, false);
                }
                else
                {
                    Session["od_mensaje"] = "Venta definitiva registrada al CONTADO. La orden fue enviada a Órdenes Aceptadas para el trámite SRI.";
                    Response.Redirect(RutaRetornoVentaEnOrdenesAceptadas(Convert.ToString(Session["modulo"])), false);
                }
                Context.ApplicationInstance.CompleteRequest();
            }
            catch (Exception ex)
            {
                mostrarMensaje(ex.Message);
            }
        }

        private static string RutaRetornoVentaEnOrdenesAceptadas(string modulo)
        {
            const string ruta = "~/GestionTributaria/OrdenesDevueltas.aspx";
            if (GestionTributaria.OrdenesDevolucionesGestionService.EsModuloAnalisis(modulo))
                return ruta + "?bandeja=ACEPTADAS&area=ANALISIS";
            return ruta + (string.Equals(modulo, "EXPERTICIA", StringComparison.OrdinalIgnoreCase)
                ? "?area=SERVICIO_CLIENTE" : "?area=COMERCIAL");
        }

        private void MostrarMensajePanelDocumentacion(Label destino, string mensaje, bool esError)
        {
            if (destino == null) return;
            destino.Text = Server.HtmlEncode(mensaje ?? string.Empty);
            destino.Visible = !string.IsNullOrWhiteSpace(mensaje);
            destino.Style["background"] = esError ? "#fef2f2" : "#ecfdf5";
            destino.Style["border"] = esError ? "1px solid #fecaca" : "1px solid #a7f3d0";
            destino.Style["color"] = esError ? "#b91c1c" : "#065f46";
        }

        private void MostrarMensajeDocumentoFirmado(string mensaje, bool esError)
        {
            MostrarMensajePanelDocumentacion(lblDocFirmadoMensaje, mensaje, esError);
        }

        private static void AplicarBadgeEstadoDocumentacion(Label lbl, bool listo, string textoListo, string textoPendiente)
        {
            if (lbl == null) return;
            lbl.Text = listo ? textoListo : textoPendiente;
            lbl.Style["background"] = listo ? "#dcfce7" : "#fef3c7";
            lbl.Style["color"] = listo ? "#166534" : "#92400e";
            lbl.Style["border"] = listo ? "1px solid #86efac" : "1px solid #fcd34d";
        }

        private int ObtenerVentaIdActivaContrato()
        {
            int idDef = VentaDefinitivaDevolucionId;
            if (idDef > 0) return idDef;
            return lblIdVenta != null ? v.validaNumInt(lblIdVenta.Text) : 0;
        }

        private bool EsVentaDefinitivaSinAnticipoRestringida()
        {
            if (!EsFlujoVentaDefinitivaOContinuacionPreanalisis() || ddlServicios == null)
                return false;
            return GestionTributaria.OrdenesDevolucionesService.EsServicioReclamoId(v.validaNumInt(ddlServicios.SelectedValue));
        }

        private void ActualizarEstadoAutorizacionSinAnticipoUi()
        {
            int usuarioId = v.validaNumInt(Convert.ToString(Session["userId"]));
            bool aplica = EsVentaDefinitivaSinAnticipoRestringida();
            bool exento = aplica && GestionTributaria.VentaSinAnticipoAutorizacionService.UsuarioEstaExento(usuarioId);
            if (hdnRequiereAuthSinAnticipo != null)
                hdnRequiereAuthSinAnticipo.Value = (aplica && !exento) ? "1" : "0";
            if (!aplica || exento)
            {
                if (hdnEstadoSinAnticipo != null) hdnEstadoSinAnticipo.Value = exento ? "EXENTO" : "NONE";
                if (pnlEstadoSinAnticipo != null) pnlEstadoSinAnticipo.Visible = false;
                return;
            }

            var resumen = GestionTributaria.VentaSinAnticipoAutorizacionService.ObtenerEstadoParaVenta(VentaDefinitivaDevolucionId);
            string est = resumen.TieneAutorizacionAprobada
                ? "APROBADA"
                : (resumen.TieneSolicitudPendiente ? "PENDIENTE" : (resumen.TieneSolicitudRechazada ? "RECHAZADA" : "NONE"));
            if (hdnEstadoSinAnticipo != null)
                hdnEstadoSinAnticipo.Value = est;

            if (pnlEstadoSinAnticipo == null || lblEstadoSinAnticipo == null)
                return;

            if (resumen.UltimaSolicitud == null)
            {
                pnlEstadoSinAnticipo.Visible = true;
                pnlEstadoSinAnticipo.Style["background"] = "#eff6ff";
                pnlEstadoSinAnticipo.Style["border"] = "1px solid #bfdbfe";
                pnlEstadoSinAnticipo.Style["color"] = "#1e3a8a";
                lblEstadoSinAnticipo.Text = "Para registrar esta venta SIN ANTICIPO requiere autorización del Coordinador Comercial.";
                if (btnRefrescarEstadoSinAnticipo != null) btnRefrescarEstadoSinAnticipo.Visible = false;
                return;
            }

            pnlEstadoSinAnticipo.Visible = true;
            var sol = resumen.UltimaSolicitud;
            if (resumen.TieneAutorizacionAprobada)
            {
                pnlEstadoSinAnticipo.Style["background"] = "#ecfdf5";
                pnlEstadoSinAnticipo.Style["border"] = "1px solid #a7f3d0";
                pnlEstadoSinAnticipo.Style["color"] = "#065f46";
                lblEstadoSinAnticipo.Text = string.Format("SIN ANTICIPO AUTORIZADO (Solicitud #{0} aprobada por {1} el {2}).",
                    sol.SolicitudId, sol.UsuarioResolucionNombre ?? "Coordinador Comercial", sol.FechaResolucionTexto ?? "");
                if (btnRefrescarEstadoSinAnticipo != null) btnRefrescarEstadoSinAnticipo.Visible = false;
            }
            else if (resumen.TieneSolicitudPendiente)
            {
                pnlEstadoSinAnticipo.Style["background"] = "#fffbeb";
                pnlEstadoSinAnticipo.Style["border"] = "1px solid #fde68a";
                pnlEstadoSinAnticipo.Style["color"] = "#92400e";
                lblEstadoSinAnticipo.Text = string.Format("Solicitud #{0} PENDIENTE de aprobación del Coordinador Comercial (enviada el {1}). La venta se mantiene CON ANTICIPO.",
                    sol.SolicitudId, sol.FechaSolicitudTexto ?? "");
                if (btnRefrescarEstadoSinAnticipo != null) btnRefrescarEstadoSinAnticipo.Visible = true;
            }
            else
            {
                pnlEstadoSinAnticipo.Style["background"] = "#fef2f2";
                pnlEstadoSinAnticipo.Style["border"] = "1px solid #fecaca";
                pnlEstadoSinAnticipo.Style["color"] = "#991b1b";
                lblEstadoSinAnticipo.Text = string.Format("Solicitud #{0} RECHAZADA por {1} el {2}{3}. Debe continuar CON ANTICIPO.",
                    sol.SolicitudId, sol.UsuarioResolucionNombre ?? "Coordinador Comercial", sol.FechaResolucionTexto ?? "",
                    string.IsNullOrWhiteSpace(sol.MotivoRechazo) ? "" : (" · Motivo: " + sol.MotivoRechazo));
                if (btnRefrescarEstadoSinAnticipo != null) btnRefrescarEstadoSinAnticipo.Visible = false;
            }
        }

        protected void btnSolicitarSinAnticipo_Click(object sender, EventArgs e)
        {
            if (!EsVentaDefinitivaSinAnticipoRestringida())
                return;

            int usuarioId = v.validaNumInt(Convert.ToString(Session["userId"]));
            string motivo = hdnMotivoSinAnticipo != null ? hdnMotivoSinAnticipo.Value : string.Empty;
            if (hdnMotivoSinAnticipo != null) hdnMotivoSinAnticipo.Value = string.Empty;

            try
            {
                int ventaId = VentaDefinitivaDevolucionId > 0
                    ? VentaDefinitivaDevolucionId
                    : AsegurarVentaDefinitivaBorradorDesdePreanalisisIva();
                var sol = GestionTributaria.VentaSinAnticipoAutorizacionService.CrearSolicitud(ventaId, usuarioId, motivo);
                if (ddlCondiciones != null && ddlCondiciones.Items.FindByValue(CondicionCredito) != null)
                    ddlCondiciones.SelectedValue = CondicionCredito;
                AplicarRestriccionesPagoServicio();
                calculoTotal();
                mostrarMensaje("Solicitud #" + sol.SolicitudId + " enviada al Coordinador Comercial. La venta permanecerá CON ANTICIPO hasta que sea aprobada.");
            }
            catch (Exception ex)
            {
                if (ddlCondiciones != null && ddlCondiciones.Items.FindByValue(CondicionCredito) != null)
                    ddlCondiciones.SelectedValue = CondicionCredito;
                AplicarRestriccionesPagoServicio();
                calculoTotal();
                mostrarMensaje(ex.Message);
            }
        }

        protected void btnRefrescarEstadoSinAnticipo_Click(object sender, EventArgs e)
        {
            if (!EsVentaDefinitivaSinAnticipoRestringida())
                return;

            ActualizarEstadoAutorizacionSinAnticipoUi();
            var resumen = GestionTributaria.VentaSinAnticipoAutorizacionService.ObtenerEstadoParaVenta(VentaDefinitivaDevolucionId);
            if (resumen.TieneAutorizacionAprobada)
            {
                if (ddlCondiciones != null && ddlCondiciones.Items.FindByValue(CondicionContado) != null)
                {
                    ddlCondiciones.SelectedValue = CondicionContado;
                    AplicarRestriccionesPagoServicio();
                }
                mostrarMensaje("La solicitud #" + resumen.UltimaSolicitud.SolicitudId + " fue APROBADA. Se seleccionó la condición SIN ANTICIPO para esta venta.");
            }
            else if (resumen.TieneSolicitudRechazada)
                mostrarMensaje("La solicitud #" + resumen.UltimaSolicitud.SolicitudId + " fue RECHAZADA. La venta debe continuar CON ANTICIPO.");
            else if (resumen.TieneSolicitudPendiente)
                mostrarMensaje("La solicitud #" + resumen.UltimaSolicitud.SolicitudId + " sigue PENDIENTE de aprobación del Coordinador Comercial.");
            calculoTotal();
        }

        protected bool EsVentaDefinitivaRetencionIva()
        {
            return EsFlujoVentaDefinitivaOContinuacionPreanalisis()
                && GestionTributaria.OrdenesDevolucionesService.EsServicioRetencionIvaId(v.validaNumInt(ddlServicios.SelectedValue));
        }

        private bool EsVentaDefinitivaConAutorizacionTarifa()
        {
            return EsFlujoVentaDefinitivaOContinuacionPreanalisis()
                && GestionTributaria.OrdenesDevolucionesService.EsServicioReclamoId(v.validaNumInt(ddlServicios.SelectedValue));
        }

        private bool EsContratoReclamoRentaDisponible()
        {
            if (EsModoCotizacion() || ddlServicios == null) return false;
            int idServicio = v.validaNumInt(ddlServicios.SelectedValue);
            if (!GestionTributaria.OrdenesDevolucionesService.EsServicioReclamoRentaId(idServicio))
                return false;
            return EsFlujoVentaDefinitivaOContinuacionPreanalisis() || ObtenerVentaIdActivaContrato() > 0;
        }

        private void ActualizarVisibilidadContenedorDocumentalUnificado()
        {
            bool esRetencionIva = EsVentaDefinitivaRetencionIva();
            bool esReclamoRenta = !esRetencionIva && EsContratoReclamoRentaDisponible();
            bool muestraBloqueContractual = esRetencionIva || esReclamoRenta;
            if (pnlBloqueContractualUnificado != null)
                pnlBloqueContractualUnificado.Visible = muestraBloqueContractual;
            if (pnlBloquePropuestaFirmada != null)
                pnlBloquePropuestaFirmada.Visible = muestraBloqueContractual;
            if (lblEstadoDocumentoFirmado != null)
                lblEstadoDocumentoFirmado.Visible = muestraBloqueContractual;

            bool muestraDocsDev = pnlDocumentosDevolucion != null && pnlDocumentosDevolucion.Visible;
            bool muestraNegociacion = pnlNegociacionConNumeros != null && pnlNegociacionConNumeros.Visible;
            if (pnlDocumentoFirmadoVentaDefinitiva != null)
                pnlDocumentoFirmadoVentaDefinitiva.Visible = muestraDocsDev || muestraBloqueContractual || muestraNegociacion;
        }

        private void ActualizarEstadoDocumentoFirmadoVentaDefinitiva(
            GestionTributaria.DocumentoFirmadoClienteDto doc = null,
            GestionTributaria.ContratoAlmacenadoDto contratoGenOverride = null,
            GestionTributaria.ContratoAlmacenadoDto contratoFirmOverride = null)
        {
            if (pnlDocumentoFirmadoVentaDefinitiva == null) return;
            bool esRetencionIva = EsVentaDefinitivaRetencionIva();
            bool esReclamoRenta = !esRetencionIva && EsContratoReclamoRentaDisponible();
            bool requiereDocumento = esRetencionIva || esReclamoRenta;
            ActualizarVisibilidadContenedorDocumentalUnificado();
            if (!requiereDocumento) return;

            int ventaId = ObtenerVentaIdActivaContrato();
            int usuarioId = v.validaNumInt(Convert.ToString(Session["userId"]));
            var resumen = ventaId > 0
                ? (esReclamoRenta
                    ? GestionTributaria.ContratoServiciosReclamoRentaService.ObtenerResumenDocumentacion(ventaId, usuarioId)
                    : GestionTributaria.ContratoServiciosRetencionIvaService.ObtenerResumenDocumentacion(ventaId, usuarioId))
                : new GestionTributaria.ResumenDocumentacionContractualDto();

            if (doc != null) resumen.PropuestaFirmada = doc;
            if (contratoGenOverride != null) resumen.ContratoGenerado = contratoGenOverride;
            if (contratoFirmOverride != null) resumen.ContratoFirmado = contratoFirmOverride;

            bool propGenOk = resumen.TienePropuestaGenerada;
            bool propFirmOk = resumen.TienePropuestaFirmada;
            bool ctrGenOk = resumen.TieneContratoGenerado;
            bool ctrFirmOk = resumen.TieneContratoFirmado;
            bool todoCompleto = esReclamoRenta
                ? (ctrGenOk && ctrFirmOk)
                : (propGenOk && ctrGenOk && ctrFirmOk);

            if (esReclamoRenta)
            {
                AplicarBadgeEstadoDocumentacion(lblEstadoDocumentoFirmado, ctrGenOk,
                    todoCompleto ? "Contrato generado y firmado en Cliente 360" : "Contrato generado en Cliente 360",
                    "Pendiente de generar contrato");
            }
            else
            {
                AplicarBadgeEstadoDocumentacion(lblEstadoDocumentoFirmado, ctrFirmOk,
                    todoCompleto ? "Documentación completa en Cliente 360" : "Contrato firmado en Cliente 360",
                    "Pendiente de contrato firmado");
            }

            AplicarBadgeEstadoDocumentacion(lblDocStatusPropGen, propGenOk,
                propGenOk ? ("Generada v" + resumen.PropuestaGenerada.Version) : "Generada", "Pendiente");
            if (hlVerPropGenDoc != null)
            {
                hlVerPropGenDoc.Visible = propGenOk && resumen.PropuestaGenerada.AtencionId > 0;
                if (hlVerPropGenDoc.Visible)
                    hlVerPropGenDoc.NavigateUrl = ResolveUrl(GestionTributaria.PropuestaComercialPdf.ConstruirUrlAlmacenada(ventaId, resumen.PropuestaGenerada.AtencionId, usuarioId));
            }

            AplicarBadgeEstadoDocumentacion(lblDocStatusPropFirm, propFirmOk,
                propFirmOk ? ("Cargada v" + resumen.PropuestaFirmada.Version) : "Cargada", "Opcional");

            AplicarBadgeEstadoDocumentacion(lblDocStatusContratoGen, ctrGenOk,
                ctrGenOk ? ("Generado v" + resumen.ContratoGenerado.Version) : "Generado", "Pendiente de generar");

            AplicarBadgeEstadoDocumentacion(lblDocStatusContratoFirm, ctrFirmOk,
                ctrFirmOk ? ("Cargado v" + resumen.ContratoFirmado.Version) : "Cargado", "Pendiente de carga");

            if (pnlDocFirmadoConfirmado != null) pnlDocFirmadoConfirmado.Visible = propFirmOk;
            if (propFirmOk)
            {
                var pf = resumen.PropuestaFirmada;
                if (lblDocFirmadoDetalle != null)
                {
                    lblDocFirmadoDetalle.Text = Server.HtmlEncode(string.Format(
                        "{0} · Tipo: {1} · v{2} · Cargado el {3:dd/MM/yyyy HH:mm} por {4} (Cliente 360 #{5})",
                        pf.NombreArchivo, pf.TipoDocumental, pf.Version, pf.FechaCarga, pf.UsuarioNombre, pf.AtencionId));
                }
                if (hlDescargarDocFirmado != null)
                {
                    hlDescargarDocFirmado.NavigateUrl = string.IsNullOrWhiteSpace(pf.EnlaceDescarga) ? "#" : pf.EnlaceDescarga;
                    hlDescargarDocFirmado.Visible = !string.IsNullOrWhiteSpace(pf.EnlaceDescarga);
                }
            }

            if (pnlContratoGenConfirmado != null) pnlContratoGenConfirmado.Visible = ctrGenOk;
            if (ctrGenOk)
            {
                var cg = resumen.ContratoGenerado;
                if (lblContratoGenDetalle != null)
                {
                    lblContratoGenDetalle.Text = Server.HtmlEncode(string.Format(
                        "{0} · v{1} · Generado el {2:dd/MM/yyyy HH:mm} por {3} (Cliente 360 #{4})",
                        cg.ArchivoNombre, cg.Version, cg.FechaRegistro, cg.UsuarioNombre, cg.AtencionId));
                }
                if (hlDescargarContratoPdf != null)
                {
                    string tkCtr = GestionTributaria.PropuestaComercialPdf.CrearTokenAcceso(usuarioId, ventaId, cg.AtencionId);
                    hlDescargarContratoPdf.NavigateUrl = ResolveUrl("~/GestionTributaria/ContratoRetencionIva.ashx?formato=almacenado&ventaId=" + ventaId + "&atencionId=" + cg.AtencionId
                        + (string.IsNullOrEmpty(tkCtr) ? string.Empty : "&tk=" + Uri.EscapeDataString(tkCtr)));
                    hlDescargarContratoPdf.Visible = true;
                }
                if (hlDescargarContratoDocx != null)
                {
                    string qsDocx = ConstruirQueryContratoDocx(ventaId);
                    string tkDocx = GestionTributaria.PropuestaComercialPdf.CrearTokenAcceso(usuarioId, ventaId, 0);
                    hlDescargarContratoDocx.NavigateUrl = ResolveUrl("~/GestionTributaria/ContratoRetencionIva.ashx" + qsDocx
                        + (string.IsNullOrEmpty(tkDocx) ? string.Empty : "&tk=" + Uri.EscapeDataString(tkDocx)));
                    hlDescargarContratoDocx.Visible = true;
                }
            }

            if (pnlContratoFirmadoConfirmado != null) pnlContratoFirmadoConfirmado.Visible = ctrFirmOk;
            if (ctrFirmOk)
            {
                var cf = resumen.ContratoFirmado;
                if (lblContratoFirmadoDetalle != null)
                {
                    lblContratoFirmadoDetalle.Text = Server.HtmlEncode(string.Format(
                        "{0} · Tipo: {1} · v{2} · Cargado el {3:dd/MM/yyyy HH:mm} por {4} (Cliente 360 #{5})",
                        cf.ArchivoNombre, cf.TipoDocumental, cf.Version, cf.FechaRegistro, cf.UsuarioNombre, cf.AtencionId));
                }
                if (hlDescargarContratoFirmado != null)
                {
                    hlDescargarContratoFirmado.NavigateUrl = string.IsNullOrWhiteSpace(cf.EnlaceDescarga) ? "#" : cf.EnlaceDescarga;
                    hlDescargarContratoFirmado.Visible = !string.IsNullOrWhiteSpace(cf.EnlaceDescarga);
                }
            }

            ActualizarPanelVerificacionSriContrato(ventaId, usuarioId, false);
        }

        private void ActualizarPanelVerificacionSriContrato(int ventaId, int usuarioId, bool forzarReconsulta)
        {
            if (pnlDatosSriContrato == null) return;
            bool esRetencionIva = EsVentaDefinitivaRetencionIva();
            bool esReclamoRenta = !esRetencionIva && EsContratoReclamoRentaDisponible();
            bool visible = (esRetencionIva || esReclamoRenta) && ventaId > 0;
            pnlDatosSriContrato.Visible = visible;
            if (!visible) return;

            try
            {
                var verif = esReclamoRenta
                    ? GestionTributaria.ContratoServiciosReclamoRentaService.ObtenerVerificacionSriParaContrato(
                        ventaId, usuarioId, forzarReconsulta)
                    : GestionTributaria.ContratoServiciosRetencionIvaService.ObtenerVerificacionSriParaContrato(
                        ventaId, usuarioId, forzarReconsulta);

                if (lblSriRucConsultado != null)
                    lblSriRucConsultado.Text = Server.HtmlEncode(string.IsNullOrWhiteSpace(verif.RucConsultado) ? "—" : verif.RucConsultado);
                if (lblSriRazonSocial != null)
                    lblSriRazonSocial.Text = Server.HtmlEncode(string.IsNullOrWhiteSpace(verif.RazonSocialCombinada) ? "—" : verif.RazonSocialCombinada);

                string estadoTipo = string.Join(" · ",
                    new[] { verif.EstadoContribuyenteSri, verif.TipoContribuyenteSri, verif.RegimenSri }
                    .Where(s => !string.IsNullOrWhiteSpace(s)));
                if (lblSriEstadoContribuyente != null)
                    lblSriEstadoContribuyente.Text = Server.HtmlEncode(string.IsNullOrWhiteSpace(estadoTipo) ? (verif.ConsultaSriExitosa ? "Activo" : "Sin respuesta SRI") : estadoTipo);

                if (lblSriActividadEconomica != null)
                    lblSriActividadEconomica.Text = Server.HtmlEncode(string.IsNullOrWhiteSpace(verif.ActividadEconomicaCombinada) ? "No registrada" : verif.ActividadEconomicaCombinada);

                if (lblSriRepresentanteLegal != null)
                {
                    string repText = verif.EsEmpresa
                        ? (string.IsNullOrWhiteSpace(verif.RepresentanteLegalCombinado) ? "Falta en CRM / SRI" : verif.RepresentanteLegalCombinado)
                        : "No aplica (Persona natural)";
                    lblSriRepresentanteLegal.Text = Server.HtmlEncode(repText);
                }

                if (lblSriCedulaRepresentante != null)
                {
                    string cedText = verif.EsEmpresa
                        ? (string.IsNullOrWhiteSpace(verif.CedulaRepresentanteCombinada) ? "Falta en CRM / SRI" : verif.CedulaRepresentanteCombinada)
                        : "No aplica";
                    lblSriCedulaRepresentante.Text = Server.HtmlEncode(cedText);
                }

                AplicarBadgeEstadoDocumentacion(
                    lblSriEstadoConsulta,
                    verif.DatosMinimosCompletos && !verif.UsoRespaldoCrm,
                    string.IsNullOrWhiteSpace(verif.EstadoConsultaTexto) ? "Consultado SRI" : verif.EstadoConsultaTexto,
                    string.IsNullOrWhiteSpace(verif.EstadoConsultaTexto) ? "Pendiente" : verif.EstadoConsultaTexto);

                if (lblSriMensajeDetalle != null)
                {
                    bool mostrarBanner = !string.IsNullOrWhiteSpace(verif.MensajeEstadoSri)
                        && (!verif.DatosMinimosCompletos || verif.UsoRespaldoCrm || verif.ConsultaSriExitosa);
                    lblSriMensajeDetalle.Visible = mostrarBanner;
                    if (mostrarBanner)
                    {
                        bool esError = !verif.DatosMinimosCompletos;
                        bool esAdvertencia = verif.UsoRespaldoCrm;
                        lblSriMensajeDetalle.Text = Server.HtmlEncode(verif.MensajeEstadoSri);
                        lblSriMensajeDetalle.Style["background"] = esError ? "#fef2f2" : (esAdvertencia ? "#fffbeb" : "#eff6ff");
                        lblSriMensajeDetalle.Style["color"] = esError ? "#b91c1c" : (esAdvertencia ? "#92400e" : "#1e3a8a");
                        lblSriMensajeDetalle.Style["border"] = esError ? "1px solid #fecaca" : (esAdvertencia ? "1px solid #fde68a" : "1px solid #bfdbfe");
                    }
                }
            }
            catch (Exception ex)
            {
                AplicarBadgeEstadoDocumentacion(lblSriEstadoConsulta, false, "Consultado", "Error SRI");
                if (lblSriMensajeDetalle != null)
                {
                    lblSriMensajeDetalle.Visible = true;
                    lblSriMensajeDetalle.Text = Server.HtmlEncode(ex.Message);
                    lblSriMensajeDetalle.Style["background"] = "#fef2f2";
                    lblSriMensajeDetalle.Style["color"] = "#b91c1c";
                    lblSriMensajeDetalle.Style["border"] = "1px solid #fecaca";
                }
            }
        }

        protected void btnConsultarSriContrato_Click(object sender, EventArgs e)
        {
            if (!EsVentaDefinitivaRetencionIva() && !EsContratoReclamoRentaDisponible()) return;
            int ventaId = ObtenerVentaIdActivaContrato();
            int usuarioId = v.validaNumInt(Convert.ToString(Session["userId"]));
            ActualizarEstadoDocumentoFirmadoVentaDefinitiva();
            ActualizarPanelVerificacionSriContrato(ventaId, usuarioId, true);
        }

        private GestionTributaria.ContratoParametrosGeneracionInput ConstruirParametrosContratoDesdeFormulario()
        {
            string cond = ddlCondiciones != null ? ddlCondiciones.SelectedValue : CondicionContado;
            decimal ivaPct = v.validaNum(ddlIva != null ? ddlIva.SelectedValue : "15");
            if (ivaPct <= 0m) ivaPct = 15m;
            decimal? pctAnt = null;
            decimal? montoAnt = null;
            if (cond == CondicionCredito)
            {
                if (txtContratoPorcentajeAnticipo != null)
                {
                    decimal valPct = v.validaNum(txtContratoPorcentajeAnticipo.Text);
                    if (valPct > 0m) pctAnt = valPct;
                }
                if (!pctAnt.HasValue && txtAnticipo != null)
                {
                    decimal valMonto = v.validaNum(txtAnticipo.Text);
                    if (valMonto > 0m) montoAnt = valMonto;
                }
            }
            decimal? tasaPct = txtTasa != null && v.validaNum(txtTasa.Text) > 0m ? (decimal?)v.validaNum(txtTasa.Text) : null;
            string anioFiscal = null;
            if (txtProyeccionAnioFiscal != null && txtProyeccionAnioFiscal.SelectedDate.HasValue && txtProyeccionAnioFiscal.SelectedDate.Value.Year >= 2000)
                anioFiscal = txtProyeccionAnioFiscal.SelectedDate.Value.Year.ToString(CultureInfo.InvariantCulture);
            else if (txtAnioInicio != null && !string.IsNullOrWhiteSpace(txtAnioInicio.Text))
                anioFiscal = txtAnioInicio.Text.Trim();

            return new GestionTributaria.ContratoParametrosGeneracionInput
            {
                CondicionPago = cond,
                PorcentajeAnticipo = pctAnt,
                MontoAnticipo = montoAnt,
                TasaPorcentaje = tasaPct,
                EjercicioFiscal = anioFiscal,
                DescuentoPorcentaje = txtDescuento != null ? (decimal?)v.validaNum(txtDescuento.Text) : 0m,
                CargoExtra = txtExtra != null ? (decimal?)v.validaNum(txtExtra.Text) : 0m,
                PorcentajeIva = ivaPct
            };
        }

        private string ConstruirQueryContratoDocx(int ventaId)
        {
            var p = ConstruirParametrosContratoDesdeFormulario();
            var inv = CultureInfo.InvariantCulture;
            return string.Format(inv,
                "?formato=docx&descargar=1&ventaId={0}&cond={1}&pctAnt={2}&montoAnt={3}&tasa={4}&anio={5}&desc={6}&extra={7}&iva={8}",
                ventaId,
                Uri.EscapeDataString(p.CondicionPago ?? "1"),
                p.PorcentajeAnticipo.HasValue ? p.PorcentajeAnticipo.Value.ToString("0.##", inv) : "",
                p.MontoAnticipo.HasValue ? p.MontoAnticipo.Value.ToString("0.##", inv) : "",
                p.TasaPorcentaje.HasValue ? p.TasaPorcentaje.Value.ToString("0.##", inv) : "",
                Uri.EscapeDataString(p.EjercicioFiscal ?? ""),
                (p.DescuentoPorcentaje ?? 0m).ToString("0.##", inv),
                (p.CargoExtra ?? 0m).ToString("0.##", inv),
                (p.PorcentajeIva ?? 15m).ToString("0.##", inv));
        }

        protected void btnGenerarContratoDefinitivo_Click(object sender, EventArgs e)
        {
            bool esRetencionIva = EsVentaDefinitivaRetencionIva();
            bool esReclamoRenta = !esRetencionIva && EsContratoReclamoRentaDisponible();
            if (!esRetencionIva && !esReclamoRenta) return;
            int usuarioId = v.validaNumInt(Convert.ToString(Session["userId"]));
            try
            {
                int ventaId = ObtenerVentaIdActivaContrato();
                if (ventaId <= 0 && EsContinuacionPreanalisisIvaFavorableValida())
                    ventaId = AsegurarVentaDefinitivaBorradorDesdePreanalisisIva();
                calculoTotal();
                var param = ConstruirParametrosContratoDesdeFormulario();
                var ctrGen = esReclamoRenta
                    ? GestionTributaria.ContratoServiciosReclamoRentaService.GenerarYAlmacenarContratoEnCliente360(
                        ventaId, usuarioId, param)
                    : GestionTributaria.ContratoServiciosRetencionIvaService.GenerarYAlmacenarContratoEnCliente360(
                        ventaId, usuarioId, param);

                ActualizarEstadoDocumentoFirmadoVentaDefinitiva(null, ctrGen, null);
                MostrarMensajePanelDocumentacion(lblContratoGenMensaje,
                    string.Format("Contrato v{0} generado correctamente desde la plantilla oficial y registrado en Cliente 360.", ctrGen.Version),
                    false);
            }
            catch (Exception ex)
            {
                ActualizarEstadoDocumentoFirmadoVentaDefinitiva();
                MostrarMensajePanelDocumentacion(lblContratoGenMensaje, ex.Message, true);
            }
        }

        protected void btnCargarContratoFirmado_Click(object sender, EventArgs e)
        {
            bool esRetencionIva = EsVentaDefinitivaRetencionIva();
            bool esReclamoRenta = !esRetencionIva && EsContratoReclamoRentaDisponible();
            if (!esRetencionIva && !esReclamoRenta) return;
            int usuarioId = v.validaNumInt(Convert.ToString(Session["userId"]));
            try
            {
                int ventaId = ObtenerVentaIdActivaContrato();
                if (ventaId <= 0 && EsContinuacionPreanalisisIvaFavorableValida())
                    ventaId = AsegurarVentaDefinitivaBorradorDesdePreanalisisIva();
                if (fuContratoFirmadoVenta == null || !fuContratoFirmadoVenta.HasFile)
                    throw new InvalidOperationException("Debe adjuntar el contrato firmado por el cliente para continuar.");
                GestionTributaria.VentaDevolucionArchivoValidator.ValidarTamanoArchivo(fuContratoFirmadoVenta.PostedFile);

                var ctrFirm = esReclamoRenta
                    ? GestionTributaria.ContratoServiciosReclamoRentaService.AlmacenarContratoFirmadoEnCliente360(
                        ventaId,
                        fuContratoFirmadoVenta.FileName,
                        fuContratoFirmadoVenta.PostedFile != null ? fuContratoFirmadoVenta.PostedFile.ContentType : string.Empty,
                        fuContratoFirmadoVenta.FileBytes,
                        usuarioId)
                    : GestionTributaria.ContratoServiciosRetencionIvaService.AlmacenarContratoFirmadoEnCliente360(
                        ventaId,
                        fuContratoFirmadoVenta.FileName,
                        fuContratoFirmadoVenta.PostedFile != null ? fuContratoFirmadoVenta.PostedFile.ContentType : string.Empty,
                        fuContratoFirmadoVenta.FileBytes,
                        usuarioId);

                ActualizarEstadoDocumentoFirmadoVentaDefinitiva(null, null, ctrFirm);
                MostrarMensajePanelDocumentacion(lblContratoFirmadoMensaje,
                    "El contrato firmado se almacenó correctamente en Cliente 360.",
                    false);
            }
            catch (Exception ex)
            {
                ActualizarEstadoDocumentoFirmadoVentaDefinitiva();
                MostrarMensajePanelDocumentacion(lblContratoFirmadoMensaje, ex.Message, true);
            }
        }

        protected void btnCargarDocumentoFirmado_Click(object sender, EventArgs e)
        {
            if (!EsVentaDefinitivaRetencionIva() && !EsContratoReclamoRentaDisponible()) return;
            int usuarioId = v.validaNumInt(Convert.ToString(Session["userId"]));
            try
            {
                int ventaId = ObtenerVentaIdActivaContrato();
                if (ventaId <= 0 && EsContinuacionPreanalisisIvaFavorableValida())
                    ventaId = AsegurarVentaDefinitivaBorradorDesdePreanalisisIva();
                if (fuDocumentoFirmadoVenta == null || !fuDocumentoFirmadoVenta.HasFile)
                    throw new InvalidOperationException("Debe adjuntar la propuesta firmada por el cliente para continuar.");
                GestionTributaria.VentaDevolucionArchivoValidator.ValidarTamanoArchivo(fuDocumentoFirmadoVenta.PostedFile);

                var doc = GestionTributaria.DocumentoFirmadoClienteService.AlmacenarEnCliente360(
                    ventaId,
                    fuDocumentoFirmadoVenta.FileName,
                    fuDocumentoFirmadoVenta.PostedFile != null ? fuDocumentoFirmadoVenta.PostedFile.ContentType : string.Empty,
                    fuDocumentoFirmadoVenta.FileBytes,
                    usuarioId);

                ActualizarEstadoDocumentoFirmadoVentaDefinitiva(doc);
                MostrarMensajeDocumentoFirmado("La propuesta firmada se almacenó correctamente en Cliente 360.", false);
            }
            catch (Exception ex)
            {
                ActualizarEstadoDocumentoFirmadoVentaDefinitiva();
                MostrarMensajeDocumentoFirmado(ex.Message, true);
            }
        }

        private void ActualizarPanelCambioTarifaVentaDefinitiva(int servicioId, decimal valorRecuperable,
            GestionTributaria.ResumenEstadoTarifaVentaDto estado = null, bool ventaPendienteAnticipo = false)
        {
            if (pnlCambioTarifaDefinitiva == null) return;
            bool aplicaAutorizacion = (EsModoVentaDefinitivaDevolucion() || EsContinuacionPreanalisisIvaFavorableValida())
                && GestionTributaria.OrdenesDevolucionesService.EsServicioReclamoId(servicioId);
            pnlCambioTarifaDefinitiva.Visible = aplicaAutorizacion;
            if (!aplicaAutorizacion) return;

            bool esRetencionIva = GestionTributaria.OrdenesDevolucionesService.EsServicioRetencionIvaId(servicioId);

            if (txtValorReclamo != null) txtValorReclamo.ReadOnly = VentaDefinitivaDevolucionId > 0;
            if (txtTasa != null) txtTasa.ReadOnly = true;
            if (txtValorSolicitar != null) txtValorSolicitar.ReadOnly = true;

            int ventaId = VentaDefinitivaDevolucionId;
            if (estado == null)
                estado = GestionTributaria.CambioTarifaAutorizacionService.ObtenerEstadoTarifaParaVenta(db, servicioId, ventaId, valorRecuperable);

            var cultura = CultureInfo.GetCultureInfo("es-EC");
            decimal ivaPct = v.validaNum(ddlIva != null ? ddlIva.SelectedValue : "15");
            if (esRetencionIva && ivaPct <= 0m) ivaPct = 15m;
            decimal honBaseOrig = decimal.Round(valorRecuperable * estado.TarifaOriginalTabla / 100m, 2, MidpointRounding.AwayFromZero);
            decimal honTotOrig = decimal.Round(honBaseOrig * (1m + ivaPct / 100m), 2, MidpointRounding.AwayFromZero);

            if (lblCTValorRecuperable != null) lblCTValorRecuperable.Text = "USD " + valorRecuperable.ToString("N2", cultura);
            if (lblCTTarifaOriginal != null) lblCTTarifaOriginal.Text = estado.TarifaOriginalTabla.ToString("0.##", cultura) + "%";
            if (lblCTHonorariosOriginales != null) lblCTHonorariosOriginales.Text = "USD " + honTotOrig.ToString("N2", cultura);

            var sol = estado.UltimaSolicitud;
            if (pnlCTDetalleSolicitud != null) pnlCTDetalleSolicitud.Visible = sol != null;
            if (pnlCTContrapropuesta != null) pnlCTContrapropuesta.Visible = false;
            if (hlCTPropuestaActualizada != null) hlCTPropuestaActualizada.Visible = false;
            ViewState["CTUltimaSolicitudId"] = sol != null ? sol.SolicitudId : 0;

            if (sol == null)
            {
                if (lblCTEstadoBadge != null)
                {
                    lblCTEstadoBadge.Text = "Tarifa automática de tabla";
                    lblCTEstadoBadge.Style["background"] = "#e0f2fe";
                    lblCTEstadoBadge.Style["color"] = "#075985";
                    lblCTEstadoBadge.Style["border"] = "1px solid #bae6fd";
                }
            }
            else
            {
                if (lblCTTarifaSolicitada != null) lblCTTarifaSolicitada.Text = sol.TarifaSolicitada.ToString("0.##", cultura) + "% (Total: USD " + sol.HonorariosSolicitadosTotal.ToString("N2", cultura) + ")";
                if (lblCTSolicitante != null) lblCTSolicitante.Text = string.Format("{0} ({1})", sol.UsuarioSolicitanteNombre, sol.FechaSolicitudTexto);
                if (lblCTMotivo != null) lblCTMotivo.Text = Server.HtmlEncode(sol.MotivoSolicitud ?? string.Empty);

                if (sol.Estado == GestionTributaria.CambioTarifaAutorizacionService.EstadoPendiente)
                {
                    if (lblCTEstadoBadge != null)
                    {
                        lblCTEstadoBadge.Text = "SOLICITUD PENDIENTE DE AUTORIZACIÓN (RONDA " + (sol.Ronda < 1 ? 1 : sol.Ronda) + ")";
                        lblCTEstadoBadge.Style["background"] = "#fef3c7";
                        lblCTEstadoBadge.Style["color"] = "#92400e";
                        lblCTEstadoBadge.Style["border"] = "1px solid #fcd34d";
                    }
                    if (pnlCTDetalleSolicitud != null)
                    {
                        pnlCTDetalleSolicitud.Style["background"] = "#fffbeb";
                        pnlCTDetalleSolicitud.Style["border"] = "1px solid #fde68a";
                        pnlCTDetalleSolicitud.Style["color"] = "#78350f";
                    }
                    if (lblCTResolucionDetalle != null)
                    {
                        lblCTResolucionDetalle.Text = "Venta retenida en borrador hasta autorización de ADMINISTRADOR o GERENCIA GENERAL.";
                        lblCTResolucionDetalle.Visible = true;
                    }
                }
                else if (sol.Estado == GestionTributaria.CambioTarifaAutorizacionService.EstadoContrapropuesta)
                {
                    if (lblCTEstadoBadge != null)
                    {
                        lblCTEstadoBadge.Text = "CONTRAPROPUESTA DE TARIFA · PENDIENTE DE RESPUESTA DEL CLIENTE";
                        lblCTEstadoBadge.Style["background"] = "#e0f2fe";
                        lblCTEstadoBadge.Style["color"] = "#075985";
                        lblCTEstadoBadge.Style["border"] = "1px solid #38bdf8";
                    }
                    if (pnlCTDetalleSolicitud != null)
                    {
                        pnlCTDetalleSolicitud.Style["background"] = "#f8fafc";
                        pnlCTDetalleSolicitud.Style["border"] = "1px solid #cbd5e1";
                        pnlCTDetalleSolicitud.Style["color"] = "#334155";
                    }
                    if (lblCTResolucionDetalle != null)
                    {
                        lblCTResolucionDetalle.Text = "Venta retenida hasta registrar la respuesta del cliente frente a la contrapropuesta.";
                        lblCTResolucionDetalle.Visible = true;
                    }
                    if (pnlCTContrapropuesta != null)
                    {
                        pnlCTContrapropuesta.Visible = true;
                        if (lblCTContraRonda != null) lblCTContraRonda.Text = "Ronda " + (sol.Ronda < 1 ? 1 : sol.Ronda) + " · Solicitud #" + sol.SolicitudId;
                        if (lblCTContraTarifaOrig != null) lblCTContraTarifaOrig.Text = sol.TarifaOriginal.ToString("0.##", cultura) + "%";
                        if (lblCTContraTarifaSol != null) lblCTContraTarifaSol.Text = sol.TarifaSolicitada.ToString("0.##", cultura) + "%";
                        if (lblCTContraTarifaProp != null) lblCTContraTarifaProp.Text = (sol.TarifaContrapropuesta ?? 0m).ToString("0.##", cultura) + "%";
                        if (lblCTContraHonorarios != null) lblCTContraHonorarios.Text = "Base USD " + (sol.HonorariosContrapropuestaBase ?? 0m).ToString("N2", cultura) + " / Total c/IVA USD " + (sol.HonorariosContrapropuestaTotal ?? 0m).ToString("N2", cultura);
                        if (lblCTContraMotivo != null) lblCTContraMotivo.Text = Server.HtmlEncode(sol.MotivoContrapropuesta ?? string.Empty);
                        if (lblCTContraAutorizador != null) lblCTContraAutorizador.Text = Server.HtmlEncode(sol.UsuarioContrapropuestaNombre ?? string.Empty);
                        if (lblCTContraFecha != null) lblCTContraFecha.Text = Server.HtmlEncode(sol.FechaContrapropuestaTexto ?? string.Empty);
                    }
                }
                else if (sol.Estado == GestionTributaria.CambioTarifaAutorizacionService.EstadoAprobada
                    || sol.Estado == GestionTributaria.CambioTarifaAutorizacionService.EstadoAceptadaCliente)
                {
                    bool esAceptadaCli = sol.Estado == GestionTributaria.CambioTarifaAutorizacionService.EstadoAceptadaCliente;
                    if (lblCTEstadoBadge != null)
                    {
                        lblCTEstadoBadge.Text = (esAceptadaCli ? "CONTRAPROPUESTA ACEPTADA POR CLIENTE (" : "TARIFA AUTORIZADA (")
                            + estado.TarifaAplicable.ToString("0.##", cultura) + "%)";
                        lblCTEstadoBadge.Style["background"] = "#dcfce7";
                        lblCTEstadoBadge.Style["color"] = "#166534";
                        lblCTEstadoBadge.Style["border"] = "1px solid #86efac";
                    }
                    if (pnlCTDetalleSolicitud != null)
                    {
                        pnlCTDetalleSolicitud.Style["background"] = "#ecfdf5";
                        pnlCTDetalleSolicitud.Style["border"] = "1px solid #a7f3d0";
                        pnlCTDetalleSolicitud.Style["color"] = "#065f46";
                    }
                    if (lblCTResolucionDetalle != null)
                    {
                        lblCTResolucionDetalle.Text = Server.HtmlEncode(esAceptadaCli
                            ? string.Format("Contrapropuesta ({0:0.##}%) propuesta por {1} ({2}) y aceptada por el cliente el {3} (Comercial: {4}). Tarifa definitiva bloqueada.",
                                estado.TarifaAplicable, sol.UsuarioContrapropuestaNombre, sol.FechaContrapropuestaTexto, sol.FechaRespuestaClienteTexto, sol.UsuarioRespuestaClienteNombre)
                            : string.Format("Autorizada por {0} el {1}. La tarifa autorizada queda bloqueada para la venta definitiva.", sol.UsuarioResolucionNombre, sol.FechaResolucionTexto));
                        lblCTResolucionDetalle.Visible = true;
                    }
                    if (esRetencionIva && hlCTPropuestaActualizada != null && ventaId > 0)
                    {
                        var propAlm = GestionTributaria.PropuestaComercialRetencionIvaService.ObtenerUltimaPropuestaAlmacenada(ventaId);
                        if (propAlm != null && propAlm.AtencionId > 0)
                        {
                            int uidAct = v.validaNumInt(Convert.ToString(Session["userId"]));
                            hlCTPropuestaActualizada.NavigateUrl = ResolveUrl(GestionTributaria.PropuestaComercialPdf.ConstruirUrlAlmacenada(ventaId, propAlm.AtencionId, uidAct));
                            hlCTPropuestaActualizada.Text = string.Format("Ver propuesta comercial formal actualizada (v{0} · Tarifa {1:0.##}%)", propAlm.Version, estado.TarifaAplicable);
                            hlCTPropuestaActualizada.Visible = true;
                        }
                    }
                }
                else if (sol.Estado == GestionTributaria.CambioTarifaAutorizacionService.EstadoCerradaSinVenta)
                {
                    if (lblCTEstadoBadge != null)
                    {
                        lblCTEstadoBadge.Text = "OPORTUNIDAD CERRADA SIN VENTA";
                        lblCTEstadoBadge.Style["background"] = "#f1f5f9";
                        lblCTEstadoBadge.Style["color"] = "#475569";
                        lblCTEstadoBadge.Style["border"] = "1px solid #cbd5e1";
                    }
                    if (pnlCTDetalleSolicitud != null)
                    {
                        pnlCTDetalleSolicitud.Style["background"] = "#fef2f2";
                        pnlCTDetalleSolicitud.Style["border"] = "1px solid #fecaca";
                        pnlCTDetalleSolicitud.Style["color"] = "#7f1d1d";
                    }
                    if (lblCTResolucionDetalle != null)
                    {
                        lblCTResolucionDetalle.Text = Server.HtmlEncode(string.Format(
                            "Oportunidad cerrada sin venta el {0} por {1}. Motivo: {2}",
                            sol.FechaRespuestaClienteTexto, sol.UsuarioRespuestaClienteNombre, sol.MotivoRespuestaCliente));
                        lblCTResolucionDetalle.Visible = true;
                    }
                }
                else
                {
                    if (lblCTEstadoBadge != null)
                    {
                        lblCTEstadoBadge.Text = "SOLICITUD RECHAZADA (SE MANTIENE TARIFA ORIGINAL)";
                        lblCTEstadoBadge.Style["background"] = "#fee2e2";
                        lblCTEstadoBadge.Style["color"] = "#991b1b";
                        lblCTEstadoBadge.Style["border"] = "1px solid #fca5a5";
                    }
                    if (pnlCTDetalleSolicitud != null)
                    {
                        pnlCTDetalleSolicitud.Style["background"] = "#fef2f2";
                        pnlCTDetalleSolicitud.Style["border"] = "1px solid #fecaca";
                        pnlCTDetalleSolicitud.Style["color"] = "#7f1d1d";
                    }
                    if (lblCTResolucionDetalle != null)
                    {
                        lblCTResolucionDetalle.Text = Server.HtmlEncode(string.Format("Rechazada por {0} el {1}. Motivo: {2}", sol.UsuarioResolucionNombre, sol.FechaResolucionTexto, sol.MotivoRechazo));
                        lblCTResolucionDetalle.Visible = true;
                    }
                }
            }

            if (pnlCTHistorialRondas != null && litCTHistorialRondas != null)
            {
                bool mostrarHist = estado.HistorialRondas != null && estado.HistorialRondas.Count > 1;
                pnlCTHistorialRondas.Visible = mostrarHist;
                if (mostrarHist)
                {
                    var sbHist = new System.Text.StringBuilder();
                    sbHist.Append("<table style='width:100%;border-collapse:collapse;font-size:11px;'><thead><tr style='background:#f1f5f9;color:#334155;'>"
                        + "<th style='padding:4px 6px;text-align:left;'>Ronda</th>"
                        + "<th style='padding:4px 6px;text-align:left;'>Estado</th>"
                        + "<th style='padding:4px 6px;text-align:right;'>Solicitada</th>"
                        + "<th style='padding:4px 6px;text-align:right;'>Contrapropuesta</th>"
                        + "<th style='padding:4px 6px;text-align:left;'>Detalle / Respuesta</th></tr></thead><tbody>");
                    foreach (var r in estado.HistorialRondas)
                    {
                        string det = !string.IsNullOrWhiteSpace(r.MotivoRespuestaCliente)
                            ? r.MotivoRespuestaCliente
                            : (!string.IsNullOrWhiteSpace(r.MotivoContrapropuesta) ? r.MotivoContrapropuesta : (r.MotivoRechazo ?? r.MotivoSolicitud ?? string.Empty));
                        sbHist.Append("<tr style='border-top:1px solid #e2e8f0;'>");
                        sbHist.AppendFormat("<td style='padding:4px 6px;font-weight:700;'>#{0} (R{1})</td>", r.SolicitudId, r.Ronda < 1 ? 1 : r.Ronda);
                        sbHist.AppendFormat("<td style='padding:4px 6px;'>{0}</td>", Server.HtmlEncode(r.Estado ?? string.Empty));
                        sbHist.AppendFormat("<td style='padding:4px 6px;text-align:right;'>{0:0.##}%</td>", r.TarifaSolicitada);
                        sbHist.AppendFormat("<td style='padding:4px 6px;text-align:right;'>{0}</td>", r.TarifaContrapropuesta.HasValue ? r.TarifaContrapropuesta.Value.ToString("0.##", cultura) + "%" : "—");
                        sbHist.AppendFormat("<td style='padding:4px 6px;'>{0}</td>", Server.HtmlEncode(det));
                        sbHist.Append("</tr>");
                    }
                    sbHist.Append("</tbody></table>");
                    litCTHistorialRondas.Text = sbHist.ToString();
                }
                else
                {
                    litCTHistorialRondas.Text = string.Empty;
                }
            }

            if (btnAbrirModalCambioTarifa != null)
            {
                bool bloquearNuevaSolicitud = estado.TieneSolicitudPendiente
                    || estado.TieneContrapropuestaPendiente
                    || estado.TieneTarifaAutorizada
                    || estado.EstaCerradaSinVenta
                    || ventaPendienteAnticipo;
                btnAbrirModalCambioTarifa.Enabled = !bloquearNuevaSolicitud;
                btnAbrirModalCambioTarifa.ToolTip = estado.TieneSolicitudPendiente
                    ? "Ya existe una solicitud pendiente de autorización."
                    : (estado.TieneContrapropuestaPendiente
                        ? "Existe una contrapropuesta pendiente de respuesta del cliente."
                        : (estado.EstaCerradaSinVenta
                            ? "La oportunidad fue cerrada sin venta."
                            : (estado.TieneTarifaAutorizada ? "La tarifa autorizada ya fue aplicada y bloqueada." : "Solicitar cambio de tarifa a Administrador o Gerencia General.")));
            }
            if (btnProcesarDevolucion != null)
            {
                bool bloquearCierre = estado.TieneSolicitudPendiente
                    || estado.TieneContrapropuestaPendiente
                    || estado.EstaCerradaSinVenta;
                btnProcesarDevolucion.Enabled = !bloquearCierre;
                btnProcesarDevolucion.ToolTip = estado.TieneSolicitudPendiente
                    ? "Bloqueado hasta que ADMINISTRADOR o GERENCIA GENERAL resuelva el cambio de tarifa."
                    : (estado.TieneContrapropuestaPendiente
                        ? "Bloqueado hasta registrar la respuesta del cliente frente a la contrapropuesta."
                        : (estado.EstaCerradaSinVenta ? "Oportunidad cerrada sin venta." : string.Empty));
            }
            if (btnGenerarContratoDefinitivo != null)
            {
                bool bloquearContrato = estado.TieneSolicitudPendiente
                    || estado.TieneContrapropuestaPendiente
                    || estado.EstaCerradaSinVenta;
                btnGenerarContratoDefinitivo.Enabled = !bloquearContrato;
                btnGenerarContratoDefinitivo.ToolTip = estado.TieneSolicitudPendiente
                    ? "No se puede generar el contrato mientras exista una solicitud de cambio de tarifa pendiente."
                    : (estado.TieneContrapropuestaPendiente
                        ? "No se puede generar el contrato mientras exista una contrapropuesta pendiente de respuesta del cliente."
                        : (estado.EstaCerradaSinVenta ? "Oportunidad cerrada sin venta." : "Generar contrato oficial desde la plantilla de " + (esRetencionIva ? "IVA." : "Renta.")));
            }
        }

        private GestionTributaria.BorradorVentaTarifaDto ConstruirBorradorTarifaDesdeFormulario()
        {
            decimal ivaPct = v.validaNum(ddlIva != null ? ddlIva.SelectedValue : "15");
            if (ivaPct <= 0m) ivaPct = 15m;
            return new GestionTributaria.BorradorVentaTarifaDto
            {
                CondicionPago = ddlCondiciones != null ? ddlCondiciones.SelectedValue : CondicionCredito,
                DescuentoPorcentaje = v.validaNum(txtDescuento != null ? txtDescuento.Text : "0"),
                CargoExtra = v.validaNum(txtExtra != null ? txtExtra.Text : "0"),
                PorcentajeIva = ivaPct,
                NegociacionConNumeros = chkNegociacionConNumeros != null && chkNegociacionConNumeros.Checked,
                Detalle = txtDetalle != null ? txtDetalle.Text : string.Empty,
                Especificaciones = txtEspecificaciones != null ? txtEspecificaciones.Text : string.Empty,
                FechaVentaIso = (txtFechaVenta != null && txtFechaVenta.SelectedDate.HasValue) ? txtFechaVenta.SelectedDate.Value.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) : DateTime.Today.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)
            };
        }

        protected void btnAceptarContrapropuesta_Click(object sender, EventArgs e)
        {
            if (!EsVentaDefinitivaConAutorizacionTarifa() || VentaDefinitivaDevolucionId <= 0) return;
            try
            {
                int usuarioId = v.validaNumInt(Convert.ToString(Session["userId"]));
                int solicitudId = v.validaNumInt(Convert.ToString(ViewState["CTUltimaSolicitudId"]));
                if (solicitudId <= 0)
                {
                    var estPrev = GestionTributaria.CambioTarifaAutorizacionService.ObtenerEstadoTarifaParaVenta(
                        db, v.validaNumInt(ddlServicios.SelectedValue), VentaDefinitivaDevolucionId,
                        v.validaNum(txtValorReclamo != null ? txtValorReclamo.Text : "0"));
                    solicitudId = estPrev.UltimaSolicitud != null ? estPrev.UltimaSolicitud.SolicitudId : 0;
                }

                var res = GestionTributaria.CambioTarifaAutorizacionService.AceptarContrapropuestaCliente(solicitudId, usuarioId);
                decimal tasaDef = res.TarifaAutorizada ?? res.TarifaContrapropuesta ?? res.TarifaOriginal;
                if (txtTasa != null) txtTasa.Text = FormatoCotizacion(tasaDef);
                calculaTasa(false);
                calculoTotal();

                decimal valorRec = v.validaNum(txtValorReclamo != null ? txtValorReclamo.Text : "0");
                ActualizarPanelCambioTarifaVentaDefinitiva(v.validaNumInt(ddlServicios.SelectedValue), valorRec);
                ActualizarEstadoDocumentoFirmadoVentaDefinitiva();

                mostrarMensaje(string.Format(CultureInfo.GetCultureInfo("es-EC"),
                    "El cliente aceptó la contrapropuesta (#{0}). La tarifa definitiva de {1:0.##}% ha quedado aplicada y bloqueada.",
                    res.SolicitudId, tasaDef));
            }
            catch (Exception ex)
            {
                mostrarMensaje(ex.Message);
            }
        }

        protected void btnContinuarNegociandoTarifa_Click(object sender, EventArgs e)
        {
            if (!EsVentaDefinitivaConAutorizacionTarifa() || VentaDefinitivaDevolucionId <= 0) return;
            try
            {
                int usuarioId = v.validaNumInt(Convert.ToString(Session["userId"]));
                int solicitudId = v.validaNumInt(Convert.ToString(ViewState["CTUltimaSolicitudId"]));
                decimal nuevaTarifa = v.validaNum(txtCTNuevaTarifaNeg != null ? txtCTNuevaTarifaNeg.Text : "0");
                string nuevoMotivo = txtCTNuevoMotivoNeg != null ? txtCTNuevoMotivoNeg.Text : string.Empty;
                var borrador = ConstruirBorradorTarifaDesdeFormulario();

                var nuevaSol = GestionTributaria.CambioTarifaAutorizacionService.ContinuarNegociacionDesdeContrapropuesta(
                    solicitudId, nuevaTarifa, nuevoMotivo, usuarioId, borrador);

                if (txtCTNuevaTarifaNeg != null) txtCTNuevaTarifaNeg.Text = string.Empty;
                if (txtCTNuevoMotivoNeg != null) txtCTNuevoMotivoNeg.Text = string.Empty;

                decimal valorRec = v.validaNum(txtValorReclamo != null ? txtValorReclamo.Text : "0");
                ActualizarPanelCambioTarifaVentaDefinitiva(v.validaNumInt(ddlServicios.SelectedValue), valorRec);
                ActualizarEstadoDocumentoFirmadoVentaDefinitiva();

                mostrarMensaje(string.Format(CultureInfo.GetCultureInfo("es-EC"),
                    "Se registró la no aceptación de la contrapropuesta y se creó una nueva ronda de solicitud (#{0} · Ronda {1}, tarifa {2:0.##}%) enviada a ADMINISTRADOR y GERENCIA GENERAL.",
                    nuevaSol.SolicitudId, nuevaSol.Ronda, nuevaSol.TarifaSolicitada));
            }
            catch (Exception ex)
            {
                mostrarMensaje(ex.Message);
            }
        }

        protected void btnFinalizarOportunidadTarifa_Click(object sender, EventArgs e)
        {
            if (!EsVentaDefinitivaConAutorizacionTarifa() || VentaDefinitivaDevolucionId <= 0) return;
            try
            {
                int usuarioId = v.validaNumInt(Convert.ToString(Session["userId"]));
                int solicitudId = v.validaNumInt(Convert.ToString(ViewState["CTUltimaSolicitudId"]));
                string motivo = txtCTMotivoFinalizarOportunidad != null ? txtCTMotivoFinalizarOportunidad.Text : string.Empty;

                var cerrada = GestionTributaria.CambioTarifaAutorizacionService.FinalizarOportunidadPorTarifa(
                    solicitudId, motivo, usuarioId);

                if (txtCTMotivoFinalizarOportunidad != null) txtCTMotivoFinalizarOportunidad.Text = string.Empty;
                decimal valorRec = v.validaNum(txtValorReclamo != null ? txtValorReclamo.Text : "0");
                ActualizarPanelCambioTarifaVentaDefinitiva(v.validaNumInt(ddlServicios.SelectedValue), valorRec);
                ActualizarEstadoDocumentoFirmadoVentaDefinitiva();

                mostrarMensaje(string.Format(CultureInfo.GetCultureInfo("es-EC"),
                    "Oportunidad finalizada sin venta (#{0}). La orden quedó cerrada conservando el historial completo de negociación tarifaria.",
                    cerrada.SolicitudId));
            }
            catch (Exception ex)
            {
                mostrarMensaje(ex.Message);
            }
        }

        protected void btnAbrirModalCambioTarifa_Click(object sender, EventArgs e)
        {
            if (!EsVentaDefinitivaConAutorizacionTarifa()) return;
            try
            {
                int ventaId = VentaDefinitivaDevolucionId > 0
                    ? VentaDefinitivaDevolucionId
                    : AsegurarVentaDefinitivaBorradorDesdePreanalisisIva();
                decimal valorRecuperable = v.validaNum(txtValorReclamo != null ? txtValorReclamo.Text : "0");
                var estado = GestionTributaria.CambioTarifaAutorizacionService.ObtenerEstadoTarifaParaVenta(
                    db, v.validaNumInt(ddlServicios.SelectedValue), ventaId, valorRecuperable);
                if (estado.TieneSolicitudPendiente)
                    throw new InvalidOperationException("Ya existe una solicitud de cambio de tarifa pendiente de autorización.");
                if (estado.TieneTarifaAutorizada)
                    throw new InvalidOperationException("La venta ya tiene una tarifa autorizada bloqueada.");

                var cultura = CultureInfo.GetCultureInfo("es-EC");
                decimal ivaPct = v.validaNum(ddlIva != null ? ddlIva.SelectedValue : "15");
                if (EsVentaDefinitivaRetencionIva() && ivaPct <= 0m) ivaPct = 15m;
                decimal honBase = decimal.Round(valorRecuperable * estado.TarifaOriginalTabla / 100m, 2, MidpointRounding.AwayFromZero);
                decimal honTotal = decimal.Round(honBase * (1m + ivaPct / 100m), 2, MidpointRounding.AwayFromZero);

                if (hfModalCTValorRecuperable != null) hfModalCTValorRecuperable.Value = valorRecuperable.ToString("0.00", CultureInfo.InvariantCulture);
                if (hfModalCTTarifaOriginal != null) hfModalCTTarifaOriginal.Value = estado.TarifaOriginalTabla.ToString("0.00", CultureInfo.InvariantCulture);
                if (hfModalCTPorcentajeIva != null) hfModalCTPorcentajeIva.Value = ivaPct.ToString("0.00", CultureInfo.InvariantCulture);
                if (lblModalCTRecuperable != null) lblModalCTRecuperable.Text = "USD " + valorRecuperable.ToString("N2", cultura);
                if (lblModalCTTarifaOrig != null) lblModalCTTarifaOrig.Text = estado.TarifaOriginalTabla.ToString("0.##", cultura) + "%";
                if (lblModalCTHonOrig != null) lblModalCTHonOrig.Text = "USD " + honTotal.ToString("N2", cultura);
                if (txtModalTarifaSolicitada != null) txtModalTarifaSolicitada.Text = string.Empty;
                if (txtModalMotivoCambioTarifa != null) txtModalMotivoCambioTarifa.Text = string.Empty;
                if (lblModalCTError != null) { lblModalCTError.Text = string.Empty; lblModalCTError.Visible = false; }
                if (pnlModalCambioTarifa != null) pnlModalCambioTarifa.Visible = true;
            }
            catch (Exception ex)
            {
                mostrarMensaje(ex.Message);
            }
        }

        protected void btnCerrarModalCambioTarifa_Click(object sender, EventArgs e)
        {
            if (pnlModalCambioTarifa != null) pnlModalCambioTarifa.Visible = false;
            if (lblModalCTError != null) { lblModalCTError.Text = string.Empty; lblModalCTError.Visible = false; }
        }

        protected void btnEnviarSolicitudCambioTarifa_Click(object sender, EventArgs e)
        {
            if (!EsVentaDefinitivaConAutorizacionTarifa()) return;
            try
            {
                int ventaId = VentaDefinitivaDevolucionId > 0
                    ? VentaDefinitivaDevolucionId
                    : AsegurarVentaDefinitivaBorradorDesdePreanalisisIva();
                decimal tarifaSolicitada = v.validaNum(txtModalTarifaSolicitada != null ? txtModalTarifaSolicitada.Text : "0");
                string motivo = txtModalMotivoCambioTarifa != null ? txtModalMotivoCambioTarifa.Text : string.Empty;
                int usuarioId = v.validaNumInt(Convert.ToString(Session["userId"]));
                var borrador = ConstruirBorradorTarifaDesdeFormulario();

                var sol = GestionTributaria.CambioTarifaAutorizacionService.CrearSolicitudCambioTarifa(
                    ventaId, tarifaSolicitada, motivo, usuarioId, borrador);

                if (pnlModalCambioTarifa != null) pnlModalCambioTarifa.Visible = false;
                if (lblModalCTError != null) { lblModalCTError.Text = string.Empty; lblModalCTError.Visible = false; }

                decimal valorRec = v.validaNum(txtValorReclamo != null ? txtValorReclamo.Text : "0");
                ActualizarPanelCambioTarifaVentaDefinitiva(v.validaNumInt(ddlServicios.SelectedValue), valorRec);
                ActualizarEstadoDocumentoFirmadoVentaDefinitiva();
                mostrarMensaje(string.Format(CultureInfo.GetCultureInfo("es-EC"),
                    "Solicitud de cambio de tarifa #{0} ({1:0.##}% -> {2:0.##}%) enviada a ADMINISTRADOR y GERENCIA GENERAL. El borrador se guardó y la venta permanecerá bloqueada hasta su resolución.",
                    sol.SolicitudId, sol.TarifaOriginal, sol.TarifaSolicitada));
            }
            catch (Exception ex)
            {
                if (lblModalCTError != null)
                {
                    lblModalCTError.Text = Server.HtmlEncode(ex.Message);
                    lblModalCTError.Visible = true;
                }
                if (pnlModalCambioTarifa != null) pnlModalCambioTarifa.Visible = true;
            }
        }

        private void AbrirModalAnticipoDefinitivo(decimal totalReferencia)
        {
            if (pnlModalAnticipoDefinitivo == null) return;
            var cultura = CultureInfo.GetCultureInfo("es-EC");
            decimal totalRedondeado = Math.Round(Math.Max(0m, totalReferencia), 2, MidpointRounding.AwayFromZero);
            if (hfModalTotalServicioReferencia != null)
                hfModalTotalServicioReferencia.Value = totalRedondeado.ToString("0.00", CultureInfo.InvariantCulture);
            if (lblModalAnticipoTotal != null) lblModalAnticipoTotal.Text = "USD " + totalRedondeado.ToString("N2", cultura);
            if (lblModalPorcentajeSeleccionado != null) lblModalPorcentajeSeleccionado.Text = "0 %";
            if (lblModalAnticipoCalculado != null) lblModalAnticipoCalculado.Text = "USD 0,00";
            if (lblModalSaldoRestante != null) lblModalSaldoRestante.Text = "USD " + totalRedondeado.ToString("N2", cultura);
            if (txtModalFechaAnticipo != null && string.IsNullOrWhiteSpace(txtModalFechaAnticipo.Text))
                txtModalFechaAnticipo.Text = DateTime.Today.ToString("yyyy-MM-dd");
            if (txtModalPorcentajeAnticipo != null && string.IsNullOrWhiteSpace(txtModalPorcentajeAnticipo.Text)
                && txtContratoPorcentajeAnticipo != null && v.validaNum(txtContratoPorcentajeAnticipo.Text) > 0m)
            {
                txtModalPorcentajeAnticipo.Text = txtContratoPorcentajeAnticipo.Text.Trim();
            }
            if (lblModalAnticipoError != null) { lblModalAnticipoError.Text = string.Empty; lblModalAnticipoError.Visible = false; }
            string token = Guid.NewGuid().ToString("N");
            ViewState["TokenAnticipoDefinitivo"] = token;
            if (hfTokenAnticipoDefinitivo != null) hfTokenAnticipoDefinitivo.Value = token;
            pnlModalAnticipoDefinitivo.Visible = true;
        }

        protected void btnCerrarModalAnticipo_Click(object sender, EventArgs e)
        {
            if (pnlModalAnticipoDefinitivo != null) pnlModalAnticipoDefinitivo.Visible = false;
            mostrarMensaje("La venta definitiva permanece guardada. Falta registrar el anticipo para enviarlo a Cobranza; puede retomarlo pulsando Continuar o desde Órdenes Devueltas → Gestionar sin duplicar la venta.");
        }

        protected void btnConfirmarAnticipoModal_Click(object sender, EventArgs e)
        {
            int ventaId = VentaDefinitivaDevolucionId;
            int usuarioId = v.validaNumInt(Convert.ToString(Session["userId"]));
            string rutaPagoFisica = null;
            try
            {
                if (ventaId <= 0)
                    throw new InvalidOperationException("No se identificó la venta definitiva para registrar el anticipo.");

                string tokenEsperado = Convert.ToString(ViewState["TokenAnticipoDefinitivo"]);
                string tokenRecibido = hfTokenAnticipoDefinitivo != null ? hfTokenAnticipoDefinitivo.Value : string.Empty;
                if (string.IsNullOrWhiteSpace(tokenEsperado) || !string.Equals(tokenEsperado, tokenRecibido, StringComparison.Ordinal))
                    throw new InvalidOperationException("Esta solicitud de anticipo ya fue procesada o expiró. Actualice la bandeja para evitar duplicados.");

                decimal total = v.validaNum(lblTotal != null ? lblTotal.Text : "0");
                if (total <= 0m && hfModalTotalServicioReferencia != null)
                    decimal.TryParse(hfModalTotalServicioReferencia.Value, NumberStyles.Any, CultureInfo.InvariantCulture, out total);

                string rawPct = txtModalPorcentajeAnticipo != null ? (txtModalPorcentajeAnticipo.Text ?? string.Empty).Trim().Replace(",", ".") : string.Empty;
                decimal porcentajeAnticipo;
                if (string.IsNullOrWhiteSpace(rawPct) || !decimal.TryParse(rawPct, NumberStyles.Number, CultureInfo.InvariantCulture, out porcentajeAnticipo))
                    throw new InvalidOperationException("Ingrese un porcentaje de anticipo numérico válido (mayor a 0% y hasta 100%).");

                decimal saldoRestante;
                decimal montoAnticipo = GestionTributaria.OrdenesDevolucionesGestionService.CalcularAnticipoPorPorcentaje(total, porcentajeAnticipo, out saldoRestante);

                DateTime fechaPago;
                if (txtModalFechaAnticipo == null || !DateTime.TryParseExact(txtModalFechaAnticipo.Text, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out fechaPago))
                    throw new InvalidOperationException("Ingrese una fecha válida para el anticipo.");

                string metodo = ddlModalMetodoAnticipo != null ? (ddlModalMetodoAnticipo.SelectedValue ?? string.Empty).Trim() : string.Empty;
                if (string.IsNullOrWhiteSpace(metodo))
                    throw new InvalidOperationException("Seleccione el método de pago del anticipo.");

                string nombreArchivo = null, rutaArchivo = null, tipoArchivo = null;
                long tamanoBytes = 0L;
                if (fuModalComprobanteAnticipo != null && fuModalComprobanteAnticipo.HasFile)
                {
                    GestionTributaria.VentaDevolucionArchivoValidator.ValidarTamanoArchivo(fuModalComprobanteAnticipo.PostedFile);
                    var ext = (Path.GetExtension(fuModalComprobanteAnticipo.FileName) ?? string.Empty).ToLowerInvariant();
                    var permitidas = new[] { ".jpg", ".jpeg", ".jpe", ".png", ".gif", ".bmp", ".webp", ".tif", ".tiff" };
                    if (!permitidas.Contains(ext))
                        throw new InvalidOperationException("El comprobante debe ser una imagen válida (JPG, PNG, WEBP, etc.).");
                    if (fuModalComprobanteAnticipo.PostedFile.ContentLength > 8 * 1024 * 1024)
                        throw new InvalidOperationException("El comprobante no puede superar 8 MB.");
                    string nombreSeguro = Guid.NewGuid().ToString("N") + ext;
                    int clienteIdAnticipo = AspxMvc.Clases.OneDriveStorageService.ResolverClientePorVenta(ventaId);
                    nombreArchivo = Path.GetFileName(fuModalComprobanteAnticipo.FileName);
                    rutaArchivo = clienteIdAnticipo > 0
                        ? AspxMvc.Clases.OneDriveStorageService.SubirStreamCliente(clienteIdAnticipo, "COBRANZA", nombreSeguro, fuModalComprobanteAnticipo.PostedFile.InputStream, fuModalComprobanteAnticipo.PostedFile.ContentLength)
                        : AspxMvc.Clases.OneDriveStorageService.SubirStreamSinCliente("COBRANZA", "COBRANZA", nombreSeguro, fuModalComprobanteAnticipo.PostedFile.InputStream, fuModalComprobanteAnticipo.PostedFile.ContentLength);
                    rutaPagoFisica = null;
                    tipoArchivo = fuModalComprobanteAnticipo.PostedFile.ContentType;
                    tamanoBytes = fuModalComprobanteAnticipo.PostedFile.ContentLength;
                }
                else if (string.Equals(metodo, "TRANSFERENCIA", StringComparison.OrdinalIgnoreCase))
                {
                    throw new InvalidOperationException("Adjunte la imagen del comprobante de pago para transferencias.");
                }

                var pago = new GestionTributaria.OrdenesDevolucionesGestionService.DatosPagoClienteOrden
                {
                    MontoPagado = montoAnticipo,
                    PorcentajeAnticipo = porcentajeAnticipo,
                    FechaPago = fechaPago,
                    MetodoPago = metodo,
                    Referencia = txtModalReferenciaAnticipo != null ? txtModalReferenciaAnticipo.Text.Trim() : string.Empty,
                    Observacion = txtModalObservacionAnticipo != null ? txtModalObservacionAnticipo.Text.Trim() : string.Empty,
                    NombreArchivo = nombreArchivo,
                    RutaArchivo = rutaArchivo,
                    TipoArchivo = tipoArchivo,
                    TamanoBytes = tamanoBytes
                };

                GestionTributaria.OrdenesDevolucionesGestionService.RegistrarAnticipoVentaDefinitivaReclamo(ventaId, pago, usuarioId);
                ViewState["TokenAnticipoDefinitivo"] = null;
                ViewState["VentaDefinitivaPendienteAnticipo"] = false;
                VentaDefinitivaDevolucionId = 0;
                if (pnlModalAnticipoDefinitivo != null) pnlModalAnticipoDefinitivo.Visible = false;

                var culturaEc = CultureInfo.GetCultureInfo("es-EC");
                Session["od_mensaje"] = string.Format(
                    "Anticipo del {0}% (USD {1}; saldo restante USD {2}) registrado y enviado a Cobranza (STAND_BY) para verificación y asignación antes de avanzar a Análisis.",
                    porcentajeAnticipo.ToString("0.##", culturaEc),
                    montoAnticipo.ToString("N2", culturaEc),
                    saldoRestante.ToString("N2", culturaEc));
                Response.Redirect("~/GestionTributaria/OrdenesDevueltas.aspx?bandeja=COBRANZA&area=COBRANZA", false);
                Context.ApplicationInstance.CompleteRequest();
            }
            catch (Exception ex)
            {
                if (!string.IsNullOrEmpty(rutaPagoFisica) && File.Exists(rutaPagoFisica))
                {
                    try { File.Delete(rutaPagoFisica); } catch { }
                }
                if (lblModalAnticipoError != null)
                {
                    lblModalAnticipoError.Text = Server.HtmlEncode(ex.Message);
                    lblModalAnticipoError.Visible = true;
                }
                if (pnlModalAnticipoDefinitivo != null) pnlModalAnticipoDefinitivo.Visible = true;
            }
        }

        protected void txtAnticipo_TextChanged(object sender, EventArgs e)
        {
            if (txtNombreC.Entries.Count == 0)
            {
                ScriptManager.RegisterClientScriptBlock(this, GetType(), "msgbox", "alert('Primero seleccione un cliente');", true);
                return;
            }
            calcularValorTarifa();
        }
        void mensajeCobranza(int idServicio, string mensaje)
        {
            // Aviso anterior eliminado: Cobranza solo recibe la transferencia al vencer los 10 días.
        }
        void mensajeCoordinador(int idServicio, string mensaje)
        {
            // Aviso anterior eliminado del flujo automático.
        }
        void notificarAnalisisFlujoVenta(int idServicio, string mensaje)
        {
            if (EsModoDevoluciones())
            {
                GestionTributaria.OrdenesDevolucionesService.CrearOrdenDesdeVentaRegistrada(idServicio, (int)Session["userId"]);
                VincularOrigenDeclaracionSiAplica(idServicio);
                return;
            }
            if (GestionTributaria.FacturacionElectronicaFlujoService.EnviarVenta(idServicio, (int)Session["userId"]))
                return;

            if (GestionTributaria.RepositorioTramitesService.EnviarVentaAlRepositorio(idServicio, (int)Session["userId"]))
                return;

            if (GestionTributaria.OrdenesDevolucionesService.CrearOrdenDesdeVentaRegistrada(idServicio, (int)Session["userId"]))
                return;

            NotificacionesAutomaticasService.NotificarAnalisis(idServicio, (int)Session["userId"],
                NotificacionesAutomaticasService.VentaRegistrada,
                "Venta registrada por Comercial.");
        }
        bool permiteEditarVenta(int idVenta)
        {
            if (idVenta <= 0)
            {
                mostrarMensaje("SELECCIONE UNA VENTA PARA EDITARLA");
                return false;
            }
            return true;
        }
        //void grabaFlujoEstado(int cod)
        //{
        //    using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
        //    {

        //        var receptores = db.Usuario.Where(a => a.tipoUsuario == 14);
        //        int[] idReceptores = new int[receptores.Count()];
        //        int cont = 0;

        //        foreach (var a in receptores)
        //        {
        //            idReceptores[cont] = a.usu_secuencial;
        //            cont++;
        //        }
        //        DateTime fecha = DateTime.Today;//Convert.ToDateTime((item.FindControl("txtFechaObs") as RadDatePicker).SelectedDate);
        //        Datos.GTFLUJOESTADO p = new Datos.GTFLUJOESTADO();
        //        Boolean graba = false;
        //        int idUser = (int)Session["userId"];
        //        try
        //        {
        //            p = db.GTFLUJOESTADO.Single(a => a.idServicioFlujo == cod);
        //        }
        //        catch
        //        {
        //            graba = true;
        //        }
        //        p.mensajeEmisor = "Ingreso de venta pago efectivo, Cliente: " + txtNombreC.Entries[0].Text + " valor: " + lblSaldo.Text + "";
        //        p.fechaEmisor = fecha;
        //        p.idEstadoProceso = 0;
        //        p.idEmisor = idUser;
        //        p.idReceptor = idReceptores[0];
        //        p.estado = "PENDIENTE";
        //        p.idServicioFlujo = cod;
        //        p.origen = "VENTAS";
        //        p.respuestaLeido = false;
        //        p.EmisorLeido = false;
        //        p.atendido = false;
        //        if (graba == true)
        //            db.GTFLUJOESTADO.Add(p);
        //        db.SaveChanges();
        //    }
        //}
        //void grabaFlujoEstadoCredito(int cod)
        //{
        //    using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
        //    {

        //        if ((v.validaNum(lblValorIva.Text) + v.validaNum(txtValorSolicitar.Text)) * 0.7m < v.validaNum(txtAnticipo.Text))
        //        {
        //            var receptores = db.Usuario.Where(a => a.tipoUsuario == 14);

        //            int[] idReceptores = new int[receptores.Count()];
        //            int cont = 0;

        //            foreach (var a in receptores)
        //            {
        //                idReceptores[cont] = a.usu_secuencial;
        //                cont++;
        //            }
        //            DateTime fecha = DateTime.Today;//Convert.ToDateTime((item.FindControl("txtFechaObs") as RadDatePicker).SelectedDate);
        //            Datos.GTFLUJOESTADO p = new Datos.GTFLUJOESTADO();
        //            Boolean graba = false;
        //            int idUser = (int)Session["userId"];
        //            try
        //            {
        //                p = db.GTFLUJOESTADO.Single(a => a.idServicioFlujo == cod);
        //            }
        //            catch
        //            {
        //                graba = true;
        //            }
        //            p.mensajeEmisor = "Ingreso de venta pago crédito, Cliente: " + txtNombreC.Entries[0].Text + " valor: " + lblSaldo.Text + "";
        //            p.fechaEmisor = fecha;
        //            p.idEstadoProceso = 0;
        //            p.idEmisor = idUser;
        //            p.idReceptor = idReceptores[0];
        //            p.estado = "PENDIENTE";
        //            p.idServicioFlujo = cod;
        //            p.origen = "VENTAS";
        //            p.respuestaLeido = false;
        //            p.EmisorLeido = false;
        //            p.atendido = false;
        //            if (graba == true)
        //                db.GTFLUJOESTADO.Add(p);
        //            db.SaveChanges();
        //        }
        //        else
        //        {
        //            if (v.validaNum(txtAnticipo.Text) == 0)
        //            {
        //                var receptores = db.Usuario.Where(a => a.tipoUsuario == 2);

        //                int[] idReceptores = new int[receptores.Count()];
        //                int cont = 0;

        //                foreach (var a in receptores)
        //                {
        //                    idReceptores[cont] = a.usu_secuencial;
        //                    grabaFlujoEstado(cod, idReceptores[cont]);
        //                    cont++;
        //                }
        //            }
        //            else
        //            {
        //                var receptores = db.Usuario.Where(a => a.tipoUsuario == 2);

        //                int[] idReceptores = new int[receptores.Count()];
        //                int cont = 0;

        //                foreach (var a in receptores)
        //                {
        //                    idReceptores[cont] = a.usu_secuencial;
        //                    grabaFlujoEstado(cod, idReceptores[cont]);
        //                    cont++;
        //                }

        //                receptores = db.Usuario.Where(a => a.tipoUsuario == 14);

        //                idReceptores = new int[receptores.Count()];
        //                cont = 0;

        //                foreach (var a in receptores)
        //                {
        //                    idReceptores[cont] = a.usu_secuencial;
        //                    grabaFlujoEstado(cod, idReceptores[cont]);
        //                    cont++;
        //                }
        //            }
        //        }


        //    }
        //}
        //void grabaFlujoEstado(int cod, int idReceptor)
        //{
        //    var receptores = db.Usuario.Where(a => a.tipoUsuario == 2);


        //    DateTime fecha = DateTime.Today;//Convert.ToDateTime((item.FindControl("txtFechaObs") as RadDatePicker).SelectedDate);
        //    Datos.GTFLUJOESTADO p = new Datos.GTFLUJOESTADO();
        //    Boolean graba = false;
        //    int idUser = (int)Session["userId"];
        //    try
        //    {
        //        p = db.GTFLUJOESTADO.Single(a => a.idServicioFlujo == cod && a.idReceptor == idReceptor);
        //    }
        //    catch
        //    {
        //        graba = true;
        //    }
        //    p.mensajeEmisor = "Ingreso de venta pago crédito, Cliente: " + txtNombreC.Entries[0].Text + " valor: " + lblSaldo.Text + "";
        //    p.fechaEmisor = fecha;
        //    p.idEstadoProceso = 0;
        //    p.idEmisor = idUser;
        //    p.idReceptor = idReceptor;
        //    p.estado = "PENDIENTE";
        //    p.idServicioFlujo = cod;
        //    p.origen = "VENTAS";
        //    p.respuestaLeido = false;
        //    p.EmisorLeido = false;
        //    p.atendido = false;
        //    if (graba == true)
        //        db.GTFLUJOESTADO.Add(p);
        //    db.SaveChanges();
        //}
        protected void rdgOrdenes_ItemCommand(object sender, GridCommandEventArgs e)
        {
            GridDataItem item = (GridDataItem)e.Item;
            int id = v.validaNumInt(item["sec"].Text);
            lblIdOrden.Text = item["sec"].Text;
            int idCliente = v.validaNumInt(item["idCliente"].Text);
            txtNombreC.Entries.Clear();
            txtNombreC.Entries.Add(new AutoCompleteBoxEntry(db.CLIENTES.Single(a => a.codCliente == idCliente).nombreRazonSocial, idCliente.ToString()));
            txtNombreC_EntryAdded1(null, null);
            txtValorReclamo.Text = item["valor"].Text;
        }

        protected void LinkButton2_Click(object sender, EventArgs e)
        {
            string script = "function f(){$find(\"" + RadWindow2.ClientID + "\").show(); Sys.Application.remove_load(f);}Sys.Application.add_load(f);";
            ScriptManager.RegisterStartupScript(Page, Page.GetType(), "key", script, true);
            cargaOrdenes();
        }
    }
}
class requisitoLista
{
    int id;
    string descripcion;

    public int Id { get => id; set => id = value; }
    public string Descripcion { get => descripcion; set => descripcion = ConInicialMayuscula(value); }

    public static string ConInicialMayuscula(string texto)
    {
        if (string.IsNullOrEmpty(texto)) return texto;
        for (int i = 0; i < texto.Length; i++)
        {
            if (!char.IsLetter(texto[i])) continue;
            char inicial = char.ToUpper(texto[i], CultureInfo.GetCultureInfo("es-EC"));
            return inicial == texto[i] ? texto : texto.Substring(0, i) + inicial + texto.Substring(i + 1);
        }
        return texto;
    }
}
