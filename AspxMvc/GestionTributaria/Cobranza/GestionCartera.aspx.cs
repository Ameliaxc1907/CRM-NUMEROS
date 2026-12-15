using AspxMvc.Clases;
using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using System.Text;
using System.Web;
using System.Web.UI;
using System.Web.UI.WebControls;

namespace AspxMvc.GestionTributaria.Cobranza
{
    public partial class GestionCartera : System.Web.UI.Page
    {
        private readonly CobranzaDataAccess _dataAccess = new CobranzaDataAccess();
        protected VentasBaja bandejaBajas;
        protected Panel pnlCarteraActiva;
        private bool? permisoBajas;
        private bool PuedeConsultarBajas()
        {
            if (!permisoBajas.HasValue)
                permisoBajas = BajaServicioAutorizacionService.PuedeGestionarVentasBaja(LeerEntero(Session["userId"]));
            return permisoBajas.Value;
        }

        protected override void OnPreRender(EventArgs e)
        {
            bool bajas = PuedeConsultarBajas() && ddlEstado.SelectedValue == "BAJAS";
            bandejaBajas.Visible = bajas;
            pnlCarteraActiva.Visible = !bajas;
            if (bajas) pnlActionModal.Visible = false;
            bandejaBajas.Cliente = string.IsNullOrWhiteSpace(txtCliente.Text) ? txtIdentificacion.Text : txtCliente.Text;
            base.OnPreRender(e);
        }

        // Controles Fase 2 declarados aquí para no modificar GestionCartera.aspx.designer.cs
        protected LinkButton btnKpiRecVencidos;
        protected Label lblKpiRecVencidos;
        protected Label lblKpiRecVencidosSub;
        protected LinkButton btnKpiEscritos;
        protected Label lblKpiEscritos;
        protected Label lblKpiEscritosSub;
        protected DropDownList ddlServicio;
        protected DropDownList ddlAgenda;
        protected DropDownList ddlRangoSaldo;
        protected HyperLink hlAccesoPdf;
        protected LinkButton btnFichaWhatsapp;
        protected LinkButton btnFichaNota;
        protected LinkButton btnFichaAgenda;
        protected LinkButton btnCopiarRegistrar;
        protected Label lblKpiSinEscritos;
        protected Label lblKpiRecActivos;
        protected DropDownList ddlUltimoDigito;
        protected HyperLink hlAccesoEstadoCuenta;
        protected HyperLink hlAccesoRegistrarPago;

        // Controles Fase 3 declarados aquí para no modificar GestionCartera.aspx.designer.cs
        protected HiddenField hfTokenFase3;
        protected Label lblSeguimientoResumen;
        protected Panel pnlWhatsappModal;
        protected DropDownList ddlAlcanceWhatsapp;
        protected DropDownList ddlPlantillaWhatsapp;
        protected Label lblAvisoAlcanceWhatsapp;
        protected TextBox txtMensajeWhatsapp;
        protected HyperLink hlAbrirWhatsapp;
        protected Panel pnlRecordatorioRapidoModal;
        protected Button btnTimer2h;
        protected Button btnTimerManana;
        protected Button btnTimer3d;
        protected Button btnTimerQuitar;

        // Controles optimización visual
        protected LinkButton btnKpiVencida;
        protected Label lblKpiVencida;
        protected Label lblKpiVencidaClientes;
        protected LinkButton btnKpiClientesGestionar;
        protected Label lblKpiClientesGestionar;
        protected Label lblKpiClientesGestionarSub;
        protected HiddenField hfFiltrosAvanzadosAbiertos;

        protected void Page_Load(object sender, EventArgs e)
        {
            if (Session["userName"] == null)
            {
                Response.Redirect("~/PaginasUsuarios/IngresoSistema.aspx");
                return;
            }

            if (!PuedeConsultarBajas() && !CobranzaAuthorization.PuedeVer(Session, "~/GestionTributaria/Cobranza/GestionCartera.aspx"))
            {
                Response.Redirect("~/Principal.aspx");
                return;
            }

            if (PuedeConsultarBajas() && ddlEstado.Items.FindByValue("BAJAS") == null)
                ddlEstado.Items.Add(new ListItem("Servicios dados de baja", "BAJAS"));
            if (!PuedeConsultarBajas())
                ddlEstado.Items.Remove(ddlEstado.Items.FindByValue("BAJAS"));

            if (!IsPostBack)
            {
                CargarResponsables();
                CargarServicios();
                CargarEstadosMorosidad();
                CargarPlantillasWhatsapp();
                MostrarEstadoEsquema();
                LimpiarDetalleSeleccionado();
                hfFiltroKpi.Value = "TOTAL";
                CargarIndicadores();
                CargarCartera();
                CargarSolicitudesCobranza();

                int idDocumento = LeerEntero(Request.QueryString["idDoc"]);
                int idCliente = LeerEntero(Request.QueryString["idCli"]);
                if (idDocumento > 0)
                {
                    DataRow documento = _dataAccess.ObtenerDetalleDocumento(idDocumento);
                    if (documento != null)
                        CargarDetalleCliente(LeerEntero(documento["IdCliente"]), idDocumento);
                }
                else if (idCliente > 0)
                {
                    CargarDetalleCliente(idCliente, 0);
                }
            }

            ConfigurarAccionesSegunPermisos();
            ConfigurarAutocompleteClientes();
        }

        protected bool VerSolicitudes => pnlSolicitudesCobranza.Visible && hfVistaCartera.Value == "solicitudes";

        private void CargarSolicitudesCobranza(bool procesarVencimientos = true)
        {
            pnlSolicitudesCobranza.Visible = SolicitudCobranzaService.EsquemaDisponible();
            if (procesarVencimientos && pnlSolicitudesCobranza.Visible && PuedeResponderSolicitudCobranza())
            {
                try { SolicitudCobranzaService.ProcesarVencimientos(); }
                catch (System.Data.SqlClient.SqlException ex)
                {
                    System.Diagnostics.Trace.TraceWarning("Cobranza: no se pudieron procesar los vencimientos. Error SQL {0}.", ex.Number);
                }
            }
            DataTable solicitudes = pnlSolicitudesCobranza.Visible
                ? SolicitudCobranzaService.ObtenerBandejaCobranza()
                : null;
            int total = solicitudes?.Rows.Count ?? 0;
            int ultimaPagina = total == 0 ? 0 : (total - 1) / gvSolicitudesCobranza.PageSize;
            gvSolicitudesCobranza.PageIndex = Math.Min(gvSolicitudesCobranza.PageIndex, ultimaPagina);
            gvSolicitudesCobranza.DataSource = solicitudes;
            gvSolicitudesCobranza.DataBind();
            lblTotalSolicitudes.Text = total == 1 ? "1 solicitud" : total + " solicitudes";
        }

        protected bool PuedeResponderSolicitudCobranza()
        {
            return CobranzaAuthorization.PuedeGestionar(Session);
        }

        protected void gvSolicitudesCobranza_PageIndexChanging(object sender, GridViewPageEventArgs e)
        {
            hfVistaCartera.Value = "solicitudes";
            gvSolicitudesCobranza.PageIndex = e.NewPageIndex;
            CargarSolicitudesCobranza(false);
        }

        protected void gvSolicitudesCobranza_RowCommand(object sender, GridViewCommandEventArgs e)
        {
            bool aceptar = e.CommandName == "AceptarSolicitud";
            if (!aceptar && e.CommandName != "DevolverSolicitud")
                return;
            hfVistaCartera.Value = "solicitudes";
            if (!CobranzaAuthorization.PuedeGestionar(Session))
            {
                MostrarMensaje("Su perfil no tiene permiso para responder solicitudes.");
                return;
            }
            GridViewRow fila = ((Control)e.CommandSource).NamingContainer as GridViewRow;
            TextBox comentario = fila == null ? null : fila.FindControl("txtComentarioRespuestaCobranza") as TextBox;
            string texto = comentario == null ? string.Empty : comentario.Text.Trim();
            if (!aceptar && string.IsNullOrWhiteSpace(texto))
            {
                MostrarMensaje("Ingrese el motivo antes de devolver la solicitud a Comercial.");
                return;
            }
            int solicitudId = LeerEntero(e.CommandArgument);
            int usuarioId = LeerEntero(Session["userId"]);
            bool respondida = SolicitudCobranzaService.ResponderDesdeCobranza(
                solicitudId, usuarioId, aceptar, texto);
            MostrarMensaje(respondida
                ? (aceptar
                    ? "Solicitud aceptada. La venta ya está disponible en la cartera de Cobranza."
                    : "Solicitud devuelta a Comercial para corrección.")
                : "No fue posible responder la solicitud; verifique que continúe pendiente.");
            CargarSolicitudesCobranza();
            CargarIndicadores();
            CargarCartera();
        }

        private void MostrarEstadoEsquema()
        {
            lblSchemaWarning.Visible = !_dataAccess.EsquemaCobranzaDisponible();
            lblSchemaWarning.Text = _dataAccess.ObtenerMensajeEsquema();
        }

        private void CargarResponsables()
        {
            ddlResponsable.DataSource = _dataAccess.ObtenerResponsablesCobranza();
            ddlResponsable.DataTextField = "usu_nombre";
            ddlResponsable.DataValueField = "usu_secuencial";
            ddlResponsable.DataBind();
            ddlResponsable.Items.Insert(0, new ListItem("Todos", "0"));
        }

        private void CargarServicios()
        {
            ddlServicio.DataSource = _dataAccess.ObtenerServiciosCartera();
            ddlServicio.DataTextField = "Descripcion";
            ddlServicio.DataValueField = "IdServicio";
            ddlServicio.DataBind();
            ddlServicio.Items.Insert(0, new ListItem("Todos", "0"));
        }

        private void CargarEstadosMorosidad()
        {
            ddlMorosidad.DataSource = _dataAccess.ObtenerEstadosMorosidad();
            ddlMorosidad.DataTextField = "Descripcion";
            ddlMorosidad.DataValueField = "Descripcion";
            ddlMorosidad.DataBind();
            ddlMorosidad.Items.Insert(0, new ListItem("Todas", string.Empty));
        }

        private CobranzaFiltro CrearFiltro()
        {
            return new CobranzaFiltro
            {
                BusquedaGeneral = txtCliente.Text.Trim(),
                ResponsableCobranzaId = LeerEntero(ddlResponsable.SelectedValue),
                Identificacion = txtIdentificacion.Text.Trim(),
                EstadoCobranza = ddlEstado.SelectedValue,
                RangoAntiguedad = ddlAntiguedad.SelectedValue,
                EstadoMorosidad = ddlMorosidad.SelectedValue,
                TipoCliente = ddlTipoCliente.SelectedValue,
                IdServicio = LeerEntero(ddlServicio.SelectedValue),
                FiltroAgenda = ddlAgenda.SelectedValue,
                SoloConEscritos = hfFiltroKpi.Value == "ESCRITOS",
                SoloSinEscritos = hfFiltroKpi.Value == "SIN_ESCRITOS",
                FechaDesde = LeerFecha(txtFechaDesde.Text),
                FechaHasta = LeerFecha(txtFechaHasta.Text),
                ConPromesaActiva = chkConPromesa.Checked,
                ConAcuerdoActivo = chkConAcuerdo.Checked,
                SinGestionReciente = chkSinGestion.Checked
            };
        }

        private void CargarIndicadores()
        {
            DataTable tabla = _dataAccess.ObtenerResumenGestionCartera();
            if (tabla.Rows.Count > 0)
            {
                DataRow row = tabla.Rows[0];
                lblKpiTotal.Text = FormatearDinero(row["TotalPorCobrar"]);
                lblKpiTotalClientes.Text = FormatearClientes(row["ClientesTotal"]);
                lblKpi30.Text = FormatearDinero(row["Vencido30"]);
                lblKpi30Clientes.Text = FormatearClientes(row["Clientes30"]);
                lblKpi60.Text = FormatearDinero(row["Vencido60"]);
                lblKpi60Clientes.Text = FormatearClientes(row["Clientes60"]);
                lblKpi90.Text = FormatearDinero(row["Vencido90"]);
                lblKpi90Clientes.Text = FormatearClientes(row["Clientes90"]);
                lblKpiOlder.Text = FormatearDinero(row["VencidoMas90"]);
                lblKpiOlderClientes.Text = FormatearClientes(row["ClientesMas90"]);
                lblKpiCollected.Text = FormatearDinero(row["CobradoPendienteFacturar"]);
                lblKpiCollectedClientes.Text = FormatearClientes(row["ClientesCobradoPendienteFacturar"]);

                decimal vencidoTotal = DecimalSeguro(row, "Vencido30")
                    + DecimalSeguro(row, "Vencido60")
                    + DecimalSeguro(row, "Vencido90")
                    + DecimalSeguro(row, "VencidoMas90");
                lblKpiVencida.Text = FormatearDinero(vencidoTotal);
                lblKpiVencidaClientes.Text = "Saldo en mora (+1 día)";

                int totalClientes = EnteroSeguro(row, "ClientesTotal");
                lblKpiClientesGestionar.Text = totalClientes.ToString();
                lblKpiClientesGestionarSub.Text = totalClientes == 1 ? "Cliente activo en cartera" : "Clientes activos en cartera";
            }

            DataTable operativo = _dataAccess.ObtenerResumenOperativoCartera();
            if (operativo.Rows.Count > 0)
            {
                DataRow op = operativo.Rows[0];
                int clientesVencidos = EnteroSeguro(op, "ClientesRecordatoriosVencidos");
                int totalVencidos = EnteroSeguro(op, "TotalRecordatoriosVencidos");
                lblKpiRecVencidos.Text = clientesVencidos.ToString();
                lblKpiRecVencidosSub.Text = totalVencidos == 1 ? "1 recordatorio vencido" : totalVencidos + " recordatorios vencidos";

                int escritosTotal = EnteroSeguro(op, "EscritosEnviadosTotal");
                int clientesEscritos = EnteroSeguro(op, "ClientesConEscritos");
                lblKpiEscritos.Text = escritosTotal.ToString();
                lblKpiEscritosSub.Text = FormatearClientes(clientesEscritos);
                lblKpiSinEscritos.Text = EnteroSeguro(op, "ClientesSinEscritos").ToString();
                lblKpiRecActivos.Text = EnteroSeguro(op, "ClientesRecordatoriosActivos").ToString();
            }
        }

        private void CargarCartera()
        {
            if (ddlEstado.SelectedValue == "BAJAS") return;
            DataTable documentos = string.Equals(hfFiltroKpi.Value, "COBRADO", StringComparison.OrdinalIgnoreCase)
                ? _dataAccess.ObtenerCarteraCobradoPendienteFacturar()
                : _dataAccess.ObtenerCartera(CrearFiltro());
            DataTable seguimiento = _dataAccess.ObtenerSeguimientoClientesCartera();
            decimal? saldoMinimo = LeerDecimalRango(ddlRangoSaldo.SelectedValue);
            int ultimoDigito = string.IsNullOrEmpty(ddlUltimoDigito.SelectedValue)
                ? -1
                : LeerEntero(ddlUltimoDigito.SelectedValue);
            bool soloVencida = string.Equals(hfFiltroKpi.Value, "VENCIDA", StringComparison.OrdinalIgnoreCase);
            DataTable clientes = CrearBandejaClientes(documentos, seguimiento, saldoMinimo, ultimoDigito, soloVencida);

            int pageSize = gvCartera.PageSize > 0 ? gvCartera.PageSize : 1;
            int totalPaginas = Math.Max(1, (int)Math.Ceiling(clientes.Rows.Count / (double)pageSize));
            if (gvCartera.PageIndex >= totalPaginas)
                gvCartera.PageIndex = 0;

            gvCartera.DataSource = clientes;
            gvCartera.DataBind();
            lblResultados.Text = clientes.Rows.Count == 1 ? "1 cliente" : clientes.Rows.Count + " clientes";

            if (clientes.Rows.Count > 0 && LeerEntero(hfClienteSeleccionado.Value) <= 0)
            {
                DataRow primero = clientes.Rows[0];
                CargarDetalleCliente(LeerEntero(primero["IdCliente"]), LeerEntero(primero["IdDocumentoCartera"]));
            }
        }

        private static DataTable CrearBandejaClientes(DataTable documentos, DataTable seguimiento, decimal? saldoMinimo, int ultimoDigito, bool soloVencida = false)
        {
            DataTable clientes = new DataTable();
            clientes.Columns.Add("IdCliente", typeof(int));
            clientes.Columns.Add("IdDocumentoCartera", typeof(int));
            clientes.Columns.Add("Cliente", typeof(string));
            clientes.Columns.Add("Identificacion", typeof(string));
            clientes.Columns.Add("TipoCliente", typeof(string));
            clientes.Columns.Add("SaldoActual", typeof(decimal));
            clientes.Columns.Add("FechaVencimiento", typeof(DateTime));
            clientes.Columns.Add("DiasMora", typeof(int));
            clientes.Columns.Add("RangoAntiguedad", typeof(string));
            clientes.Columns.Add("EstadoCobranza", typeof(string));
            clientes.Columns.Add("ResponsableCobranza", typeof(string));
            clientes.Columns.Add("ServiciosPendientes", typeof(int));
            clientes.Columns.Add("PuntajePrioridad", typeof(decimal));
            clientes.Columns.Add("NivelPrioridad", typeof(string));
            clientes.Columns.Add("ServiciosResumen", typeof(string));
            clientes.Columns.Add("UltimaGestionTexto", typeof(string));
            clientes.Columns.Add("RecordatoriosVencidos", typeof(int));
            clientes.Columns.Add("ProximoRecordatorioFecha", typeof(DateTime));
            clientes.Columns.Add("ProximoRecordatorioAsunto", typeof(string));
            clientes.Columns.Add("EscritosEnviados", typeof(int));

            Dictionary<int, DataRow> seguimientoPorCliente = new Dictionary<int, DataRow>();
            if (seguimiento != null)
            {
                foreach (DataRow rowSeg in seguimiento.Rows)
                {
                    int idCliSeg = LeerEntero(rowSeg["IdCliente"]);
                    if (idCliSeg > 0 && !seguimientoPorCliente.ContainsKey(idCliSeg))
                        seguimientoPorCliente.Add(idCliSeg, rowSeg);
                }
            }

            Dictionary<int, DataRow> agrupados = new Dictionary<int, DataRow>();
            Dictionary<int, List<string>> serviciosPorCliente = new Dictionary<int, List<string>>();
            foreach (DataRow documento in documentos.Rows)
            {
                int idCliente = LeerEntero(documento["IdCliente"]);
                if (idCliente <= 0 || (ultimoDigito >= 0 && idCliente % 10 != ultimoDigito))
                    continue;

                DataRow cliente;
                if (!agrupados.TryGetValue(idCliente, out cliente))
                {
                    cliente = clientes.NewRow();
                    cliente["IdCliente"] = idCliente;
                    cliente["IdDocumentoCartera"] = LeerEntero(documento["IdDocumentoCartera"]);
                    cliente["Cliente"] = Texto(documento, "Cliente");
                    cliente["Identificacion"] = Texto(documento, "Identificacion");
                    cliente["TipoCliente"] = Texto(documento, "TipoCliente");
                    cliente["SaldoActual"] = 0m;
                    cliente["FechaVencimiento"] = DBNull.Value;
                    cliente["DiasMora"] = 0;
                    cliente["EstadoCobranza"] = Texto(documento, "EstadoCobranza");
                    cliente["ResponsableCobranza"] = Texto(documento, "ResponsableCobranza");
                    cliente["ServiciosPendientes"] = 0;
                    cliente["PuntajePrioridad"] = 0m;
                    cliente["NivelPrioridad"] = "BAJO";
                    clientes.Rows.Add(cliente);
                    agrupados.Add(idCliente, cliente);
                    serviciosPorCliente.Add(idCliente, new List<string>());
                }

                string nombreServicio = Texto(documento, "Servicio").Trim();
                if (!string.IsNullOrWhiteSpace(nombreServicio)
                    && !serviciosPorCliente[idCliente].Contains(nombreServicio))
                {
                    serviciosPorCliente[idCliente].Add(nombreServicio);
                }

                cliente["SaldoActual"] = DecimalSeguro(cliente["SaldoActual"]) + DecimalSeguro(documento, "SaldoPendiente");
                cliente["ServiciosPendientes"] = LeerEntero(cliente["ServiciosPendientes"]) + 1;

                DateTime fecha;
                if (FechaSegura(documento, "FechaVencimiento", out fecha)
                    && (cliente["FechaVencimiento"] == DBNull.Value || fecha < Convert.ToDateTime(cliente["FechaVencimiento"])))
                    cliente["FechaVencimiento"] = fecha;

                int dias = EnteroSeguro(documento, "DiasMora");
                if (dias > LeerEntero(cliente["DiasMora"]))
                    cliente["DiasMora"] = dias;

                decimal puntaje = DecimalSeguro(documento, "PuntajePrioridad");
                if (puntaje >= DecimalSeguro(cliente["PuntajePrioridad"]))
                {
                    cliente["PuntajePrioridad"] = puntaje;
                    cliente["NivelPrioridad"] = Texto(documento, "NivelPrioridad");
                    cliente["IdDocumentoCartera"] = LeerEntero(documento["IdDocumentoCartera"]);
                    cliente["EstadoCobranza"] = Texto(documento, "EstadoCobranza");
                    cliente["ResponsableCobranza"] = Texto(documento, "ResponsableCobranza");
                }
            }

            for (int i = clientes.Rows.Count - 1; i >= 0; i--)
            {
                DataRow cliente = clientes.Rows[i];
                if (saldoMinimo.HasValue && DecimalSeguro(cliente["SaldoActual"]) <= saldoMinimo.Value)
                {
                    clientes.Rows.RemoveAt(i);
                    continue;
                }
                if (soloVencida && LeerEntero(cliente["DiasMora"]) <= 0)
                {
                    clientes.Rows.RemoveAt(i);
                    continue;
                }

                int idCli = LeerEntero(cliente["IdCliente"]);
                cliente["RangoAntiguedad"] = CalcularRango(LeerEntero(cliente["DiasMora"]));
                cliente["ServiciosResumen"] = ConstruirResumenServicios(serviciosPorCliente, idCli);

                DataRow seg;
                if (seguimientoPorCliente.TryGetValue(idCli, out seg))
                {
                    cliente["UltimaGestionTexto"] = Texto(seg, "UltimaGestionTexto");
                    cliente["RecordatoriosVencidos"] = EnteroSeguro(seg, "RecordatoriosVencidos");
                    cliente["ProximoRecordatorioFecha"] = seg.Table.Columns.Contains("ProximoRecordatorioFecha") && seg["ProximoRecordatorioFecha"] != DBNull.Value
                        ? seg["ProximoRecordatorioFecha"]
                        : DBNull.Value;
                    cliente["ProximoRecordatorioAsunto"] = Texto(seg, "ProximoRecordatorioAsunto");
                    cliente["EscritosEnviados"] = EnteroSeguro(seg, "EscritosEnviados");
                }
                else
                {
                    cliente["UltimaGestionTexto"] = string.Empty;
                    cliente["RecordatoriosVencidos"] = 0;
                    cliente["ProximoRecordatorioFecha"] = DBNull.Value;
                    cliente["ProximoRecordatorioAsunto"] = string.Empty;
                    cliente["EscritosEnviados"] = 0;
                }
            }

            DataView vista = clientes.DefaultView;
            vista.Sort = "PuntajePrioridad DESC, DiasMora DESC, SaldoActual DESC, Cliente ASC";
            return vista.ToTable();
        }

        private static string ConstruirResumenServicios(Dictionary<int, List<string>> serviciosPorCliente, int idCliente)
        {
            List<string> lista;
            if (!serviciosPorCliente.TryGetValue(idCliente, out lista) || lista.Count == 0)
                return "Sin servicio asignado";

            if (lista.Count == 1)
                return lista[0];

            if (lista.Count == 2)
                return lista[0] + ", " + lista[1];

            return lista[0] + ", " + lista[1] + " (+" + (lista.Count - 2) + ")";
        }

        protected void btnFiltrar_Click(object sender, EventArgs e)
        {
            hfVistaCartera.Value = "clientes";
            lblMessage.Visible = false;
            hfFiltroKpi.Value = string.Empty;
            gvCartera.PageIndex = 0;
            LimpiarDetalleSeleccionado();
            CargarCartera();
        }

        protected void btnLimpiarFiltros_Click(object sender, EventArgs e)
        {
            RestablecerFiltros();
            hfFiltroKpi.Value = "TOTAL";
            lblMessage.Visible = false;
            gvCartera.PageIndex = 0;
            LimpiarDetalleSeleccionado();
            CargarCartera();
        }

        protected void KpiFiltro_Command(object sender, CommandEventArgs e)
        {
            string filtro = Convert.ToString(e.CommandArgument).Trim().ToUpperInvariant();
            RestablecerFiltros();
            hfFiltroKpi.Value = filtro;

            if (filtro == "1-30" || filtro == "31-60" || filtro == "61-90" || filtro == "90+")
                ddlAntiguedad.SelectedValue = filtro;
            else if (filtro == "REC_VENCIDOS")
                ddlAgenda.SelectedValue = "VENCIDOS";
            else if (filtro == "REC_ACTIVOS")
                ddlAgenda.SelectedValue = "ACTIVOS";

            gvCartera.PageIndex = 0;
            LimpiarDetalleSeleccionado();
            CargarCartera();
            MostrarMensaje("Filtro rápido aplicado: " + NombreFiltroKpi(filtro) + ".");
        }

        private void RestablecerFiltros()
        {
            hfVistaCartera.Value = "clientes";
            txtCliente.Text = string.Empty;
            txtIdentificacion.Text = string.Empty;
            ddlResponsable.SelectedIndex = 0;
            ddlServicio.SelectedIndex = 0;
            ddlAgenda.SelectedIndex = 0;
            ddlUltimoDigito.SelectedIndex = 0;
            ddlRangoSaldo.SelectedIndex = 0;
            ddlEstado.SelectedIndex = 0;
            ddlAntiguedad.SelectedIndex = 0;
            ddlMorosidad.SelectedIndex = 0;
            ddlTipoCliente.SelectedIndex = 0;
            txtFechaDesde.Text = string.Empty;
            txtFechaHasta.Text = string.Empty;
            chkConPromesa.Checked = false;
            chkConAcuerdo.Checked = false;
            chkSinGestion.Checked = false;
            if (hfFiltrosAvanzadosAbiertos != null)
                hfFiltrosAvanzadosAbiertos.Value = "0";
        }

        protected int ContarFiltrosAvanzadosActivos()
        {
            int count = 0;
            if (!string.IsNullOrWhiteSpace(txtIdentificacion.Text)) count++;
            if (ddlAgenda.SelectedIndex > 0) count++;
            if (ddlAntiguedad.SelectedIndex > 0) count++;
            if (ddlTipoCliente.SelectedIndex > 0) count++;
            if (ddlResponsable.SelectedIndex > 0) count++;
            if (ddlMorosidad.SelectedIndex > 0) count++;
            if (!string.IsNullOrWhiteSpace(txtFechaDesde.Text)) count++;
            if (!string.IsNullOrWhiteSpace(txtFechaHasta.Text)) count++;
            if (ddlUltimoDigito.SelectedIndex > 0) count++;
            if (chkConPromesa.Checked) count++;
            if (chkConAcuerdo.Checked) count++;
            if (chkSinGestion.Checked) count++;
            return count;
        }

        protected bool MostrarFiltrosAvanzados
        {
            get
            {
                return (hfFiltrosAvanzadosAbiertos != null && hfFiltrosAvanzadosAbiertos.Value == "1")
                    || ContarFiltrosAvanzadosActivos() > 0;
            }
        }

        public string CssKpiActivo(string filtro)
        {
            return string.Equals(hfFiltroKpi.Value, filtro, StringComparison.OrdinalIgnoreCase) ? "kpi-active" : string.Empty;
        }

        private static string NombreFiltroKpi(string filtro)
        {
            switch (filtro)
            {
                case "VENCIDA": return "cartera vencida";
                case "1-30": return "vencido de 0 a 30 días";
                case "31-60": return "vencido de 31 a 60 días";
                case "61-90": return "vencido de 61 a 90 días";
                case "90+": return "más de 90 días";
                case "COBRADO": return "cobrado pendiente de facturar";
                case "REC_VENCIDOS": return "con recordatorios vencidos";
                case "REC_ACTIVOS": return "con seguimientos activos";
                case "SIN_ESCRITOS": return "por contactar por escrito";
                case "ESCRITOS": return "con escritos registrados";
                default: return "total por cobrar";
            }
        }

        protected void gvCartera_PageIndexChanging(object sender, GridViewPageEventArgs e)
        {
            gvCartera.PageIndex = e.NewPageIndex;
            CargarCartera();
        }

        protected void gvCartera_RowDataBound(object sender, GridViewRowEventArgs e)
        {
            if (e.Row.RowType != DataControlRowType.DataRow)
                return;

            int idSeleccionado = LeerEntero(hfClienteSeleccionado.Value);
            int idFila = idSeleccionado > 0 ? LeerEntero(gvCartera.DataKeys[e.Row.RowIndex].Value) : 0;
            AplicarEstiloSeleccionFila(e.Row, idSeleccionado > 0 && idFila == idSeleccionado);
        }

        protected void gvCartera_RowCommand(object sender, GridViewCommandEventArgs e)
        {
            if (e.CommandName != "SeleccionarCliente")
                return;

            string[] valores = Convert.ToString(e.CommandArgument).Split('|');
            int idCliente = valores.Length > 0 ? LeerEntero(valores[0]) : 0;
            int idDocumento = valores.Length > 1 ? LeerEntero(valores[1]) : 0;
            if (idCliente <= 0)
                return;

            if (!CargarDetalleCliente(idCliente, idDocumento))
            {
                MostrarMensaje("No se encontraron documentos activos con saldo pendiente para el cliente Cód. " + idCliente + ".");
                return;
            }

            pnlActionModal.Visible = false;
            MostrarMensaje("Ficha actualizada: " + HttpUtility.HtmlEncode(lblCliente.Text) + " (Cód. " + idCliente + ").");
            NotificarDetalleActualizado();
        }

        private bool CargarDetalleCliente(int idCliente, int idDocumentoPreferido)
        {
            DataTable documentos = _dataAccess.ObtenerDocumentosCliente(idCliente);
            if (documentos.Rows.Count == 0)
                return false;

            int idDocumento = idDocumentoPreferido;
            if (idDocumento <= 0)
                idDocumento = LeerEntero(documentos.Rows[0]["IdDocumentoCartera"]);

            DataRow detalle = _dataAccess.ObtenerDetalleDocumento(idDocumento);
            if (detalle == null || LeerEntero(detalle["IdCliente"]) != idCliente)
            {
                idDocumento = LeerEntero(documentos.Rows[0]["IdDocumentoCartera"]);
                detalle = _dataAccess.ObtenerDetalleDocumento(idDocumento);
            }
            if (detalle == null)
                return false;

            hfDocumentoSeleccionado.Value = idDocumento.ToString();
            hfClienteSeleccionado.Value = idCliente.ToString();
            lblCliente.Text = Texto(detalle, "Cliente");
            lblClienteAccion.Text = Texto(detalle, "Cliente");
            lblIdentificacion.Text = Texto(detalle, "Identificacion");
            lblTipoClienteDetalle.Text = Texto(detalle, "TipoCliente");

            decimal saldo = 0m;
            int diasMora = 0;
            DateTime? vencimiento = null;
            foreach (DataRow documento in documentos.Rows)
            {
                saldo += DecimalSeguro(documento, "SaldoPendiente");
                diasMora = Math.Max(diasMora, EnteroSeguro(documento, "DiasMora"));
                DateTime fecha;
                if (FechaSegura(documento, "FechaVencimiento", out fecha) && (!vencimiento.HasValue || fecha < vencimiento.Value))
                    vencimiento = fecha;
            }

            lblSaldo.Text = FormatearDinero(saldo);
            lblDiasMora.Text = diasMora.ToString();
            lblVencimiento.Text = vencimiento.HasValue ? vencimiento.Value.ToString("dd/MM/yyyy") : "-";
            lblMorosidad.Text = TextoRango(CalcularRango(diasMora));
            lblResponsableDetalle.Text = Texto(detalle, "ResponsableCobranza");
            lblTotalServicios.Text = documentos.Rows.Count.ToString();

            string celular = ObtenerTextoDetalle(detalle, "TelefonoMovilCobranza", "celular");
            string telefono = ObtenerTextoDetalle(detalle, "TelefonoFijoCobranza", "telefonoConvencional");
            string correo = ObtenerTextoDetalle(detalle, "CorreoCobranza", "correo");
            string numeroPrincipal = !string.IsNullOrWhiteSpace(celular) ? celular : telefono;
            string numeroMarcacion = LimpiarTelefono(numeroPrincipal);
            string numeroWhatsapp = NormalizarTelefonoWhatsapp(numeroMarcacion);
            hfTelefonoCliente.Value = string.IsNullOrWhiteSpace(numeroPrincipal) ? string.Empty : numeroPrincipal.Trim();

            ConfigurarEnlace(hlTelefono, string.Empty, false, "Las llamadas se marcan manualmente desde un celular personal.", false);
            ConfigurarEnlace(hlWhatsapp, "https://wa.me/" + numeroWhatsapp, !string.IsNullOrWhiteSpace(numeroWhatsapp), "El cliente no tiene teléfono registrado.", true);
            ConfigurarEnlace(hlCorreo, "mailto:" + correo, !string.IsNullOrWhiteSpace(correo), "El cliente no tiene correo registrado.", true);
            string urlEstadoCuenta = "~/GestionTributaria/Cobranza/EstadoCuenta.aspx?idCli=" + idCliente;
            string urlRegistrarPago = "~/GestionTributaria/Cobranza/RegistroPago.aspx?idCli=" + idCliente + "&idDoc=" + idDocumento;
            bool puedePagar = UsuarioPuedeRegistrarPago();
            ConfigurarEnlace(hlEstadoCuenta, urlEstadoCuenta, true, string.Empty, false);
            ConfigurarEnlace(hlRegistrarPago, urlRegistrarPago, puedePagar, "No tiene permisos para registrar pagos.", false);
            ConfigurarEnlaceConClaseBase(hlAccesoEstadoCuenta, urlEstadoCuenta, true, string.Empty, "quick-link-btn");
            ConfigurarEnlaceConClaseBase(hlAccesoPdf, urlEstadoCuenta + "&pdf=1", true, string.Empty, "quick-link-btn");
            ConfigurarEnlaceConClaseBase(hlAccesoRegistrarPago, urlRegistrarPago, puedePagar, "No tiene permisos para registrar pagos.", "quick-link-btn");

            DataTable servicios = _dataAccess.ObtenerDocumentosSelector(idCliente);
            EnriquecerDetallesServicios(servicios, idCliente);
            gvDocumentosCliente.DataSource = servicios;
            gvDocumentosCliente.DataBind();
            CargarDocumentosAccion(documentos, idDocumento);

            DataTable historial = _dataAccess.ObtenerHistorialGestiones(0, idCliente);
            rpHistorial.DataSource = historial;
            rpHistorial.DataBind();
            lblHistorialVacio.Visible = historial.Rows.Count == 0;
            lblUltimaGestion.Text = historial.Rows.Count == 0
                ? "Sin gestiones"
                : Texto(historial.Rows[0], "TipoGestion") + " · " + Texto(historial.Rows[0], "Resultado");

            ActualizarSeguimientoYPlantillaDetalle(idCliente, Texto(detalle, "Cliente"), saldo, servicios);
            RenovarTokenFase3();
            ConfigurarAccionesCliente(true);
            MarcarFilaSeleccionadaCartera();
            return true;
        }

        private void MarcarFilaSeleccionadaCartera()
        {
            int idSeleccionado = LeerEntero(hfClienteSeleccionado.Value);
            foreach (GridViewRow row in gvCartera.Rows)
            {
                if (row.RowType != DataControlRowType.DataRow)
                    continue;

                int idFila = LeerEntero(gvCartera.DataKeys[row.RowIndex].Value);
                AplicarEstiloSeleccionFila(row, idSeleccionado > 0 && idFila == idSeleccionado);
            }
        }

        private static void AplicarEstiloSeleccionFila(GridViewRow row, bool seleccionada)
        {
            row.CssClass = seleccionada ? "cartera-row-selected" : string.Empty;
        }

        private void NotificarDetalleActualizado()
        {
            string script = @"(function(){
                var card = document.querySelector('.cartera-page .detail-card');
                if (!card) return;
                card.classList.remove('detail-updated');
                void card.offsetWidth;
                card.classList.add('detail-updated');
                var rect = card.getBoundingClientRect();
                if (rect.top < 0 || rect.top > (window.innerHeight || document.documentElement.clientHeight) * 0.75) {
                    card.scrollIntoView({ behavior: 'smooth', block: 'nearest' });
                }
            })();";
            ScriptManager.RegisterStartupScript(this, GetType(), "detalleActualizado", script, true);
        }

        protected void gvDocumentosCliente_RowDataBound(object sender, GridViewRowEventArgs e)
        {
            if (e.Row.RowType != DataControlRowType.DataRow)
                return;

            DataRowView vista = e.Row.DataItem as DataRowView;
            if (vista == null)
                return;

            DataRow servicio = vista.Row;
            decimal saldoPendiente = DecimalSeguro(servicio, "SaldoPendiente");
            decimal montoPagado = DecimalSeguro(servicio, "MontoPagado");
            DateTime fechaVencimiento;

            if (saldoPendiente <= 0)
                e.Row.CssClass = "service-paid";
            else if (montoPagado > 0)
                e.Row.CssClass = "service-partial";
            else if (FechaSegura(servicio, "FechaVencimiento", out fechaVencimiento)
                && fechaVencimiento.Date < DateTime.Today)
                e.Row.CssClass = "service-overdue";
        }

        private void CargarDocumentosAccion(DataTable documentos, int seleccionado)
        {
            DataTable copia = documentos.Copy();
            if (!copia.Columns.Contains("DescripcionAccion"))
                copia.Columns.Add("DescripcionAccion", typeof(string));
            foreach (DataRow row in copia.Rows)
                row["DescripcionAccion"] = Texto(row, "NumeroDocumento") + " · " + FormatearDinero(DecimalSeguro(row, "SaldoPendiente"));

            ddlDocumentoAccion.DataSource = copia;
            ddlDocumentoAccion.DataTextField = "DescripcionAccion";
            ddlDocumentoAccion.DataValueField = "IdDocumentoCartera";
            ddlDocumentoAccion.DataBind();
            ListItem item = ddlDocumentoAccion.Items.FindByValue(seleccionado.ToString());
            if (item != null)
                ddlDocumentoAccion.SelectedValue = seleccionado.ToString();
        }

        public string CssRango(object valor)
        {
            switch (Convert.ToString(valor))
            {
                case "1-30": return "bucket-30";
                case "31-60": return "bucket-60";
                case "61-90": return "bucket-90";
                case "90+": return "bucket-older";
                default: return "bucket-current";
            }
        }

        public string TextoRango(object valor)
        {
            switch (Convert.ToString(valor))
            {
                case "1-30": return "Vencido 0 - 30 días";
                case "31-60": return "Vencido 31 - 60 días";
                case "61-90": return "Vencido 61 - 90 días";
                case "90+": return "Más de 90 días";
                default: return "Vigente";
            }
        }

        public string TextoEstadoCobranza(object valor)
        {
            switch (Convert.ToString(valor).Trim().ToUpperInvariant())
            {
                case "PENDIENTE": return "Pendiente";
                case "EN_GESTION": return "En gestión";
                case "PROMESA_ACTIVA": return "Promesa activa";
                case "PROMESA_INCUMPLIDA": return "Promesa incumplida";
                case "ACUERDO_ACTIVO": return "Acuerdo activo";
                case "ACUERDO_INCUMPLIDO": return "Acuerdo incumplido";
                case "SUSPENDIDO": return "Suspendido";
                case "COBRADO_PARCIAL": return "Cobrado parcial";
                case "DISPUTA": return "Disputa";
                default: return Convert.ToString(valor);
            }
        }

        public string CssEstadoCobranza(object valor)
        {
            switch (Convert.ToString(valor).Trim().ToUpperInvariant())
            {
                case "PROMESA_INCUMPLIDA":
                case "ACUERDO_INCUMPLIDO":
                case "SUSPENDIDO":
                case "DISPUTA":
                    return "estado-alert";
                case "PROMESA_ACTIVA":
                case "ACUERDO_ACTIVO":
                case "COBRADO_PARCIAL":
                    return "estado-ok";
                case "EN_GESTION":
                    return "estado-progress";
                default:
                    return "estado-neutral";
            }
        }

        public string FormatearProximaGestion(object valor)
        {
            DateTime fecha;
            return DateTime.TryParse(Convert.ToString(valor), out fecha) ? "Siguiente acción: " + fecha.ToString("dd/MM/yyyy HH:mm") : string.Empty;
        }

        protected void btnAbrirAcciones_Click(object sender, EventArgs e)
        {
            if (LeerEntero(hfClienteSeleccionado.Value) <= 0)
            {
                MostrarMensaje("Seleccione primero un cliente de la cartera.");
                return;
            }

            accionesCobranza.Limpiar();
            hfAccionSeleccionada.Value = string.Empty;
            pnlWhatsappModal.Visible = false;
            pnlRecordatorioRapidoModal.Visible = false;
            RenovarTokenFase3();
            pnlSeleccionAccion.Visible = true;
            pnlRegistroAccion.Visible = false;
            pnlActionModal.CssClass = "modal-mask";
            pnlActionModal.Visible = true;
        }

        protected void btnCerrarAcciones_Click(object sender, EventArgs e)
        {
            pnlActionModal.Visible = false;
            pnlRegistroAccion.Visible = false;
            pnlWhatsappModal.Visible = false;
            pnlRecordatorioRapidoModal.Visible = false;
            pnlSeleccionAccion.Visible = true;
        }

        protected void btnCambiarAccion_Click(object sender, EventArgs e)
        {
            hfAccionSeleccionada.Value = string.Empty;
            pnlWhatsappModal.Visible = false;
            pnlRecordatorioRapidoModal.Visible = false;
            pnlSeleccionAccion.Visible = true;
            pnlRegistroAccion.Visible = false;
            pnlActionModal.CssClass = "modal-mask";
            pnlActionModal.Visible = true;
        }

        protected void Accion_Command(object sender, CommandEventArgs e)
        {
            string tipo = Convert.ToString(e.CommandArgument).Trim().ToUpperInvariant();
            if (!CobranzaAuthorization.PuedeGestionar(Session) || LeerEntero(hfClienteSeleccionado.Value) <= 0)
            {
                MostrarMensaje("Seleccione un cliente y verifique que tenga permisos para gestionar su cartera.");
                return;
            }

            if (tipo == "SUSPENSION" && !UsuarioPuedeSuspender())
            {
                MostrarMensaje("No tiene permisos para suspender servicios.");
                pnlActionModal.Visible = false;
                return;
            }
            if (tipo == "REGISTRAR_PAGO")
            {
                int idCliente = LeerEntero(hfClienteSeleccionado.Value);
                int idDocumento = LeerEntero(ddlDocumentoAccion.SelectedValue);
                Response.Redirect("~/GestionTributaria/Cobranza/RegistroPago.aspx?idCli=" + idCliente + "&idDoc=" + idDocumento);
                return;
            }

            accionesCobranza.Limpiar();
            accionesCobranza.TipoGestion = tipo;
            accionesCobranza.Resultado = ResultadoPredeterminado(tipo);
            hfAccionSeleccionada.Value = tipo;
            lblAccionSeleccionada.Text = NombreAccion(tipo);
            ConfigurarCanalAccion(tipo);
            pnlWhatsappModal.Visible = (tipo == "WHATSAPP");
            pnlRecordatorioRapidoModal.Visible = (tipo == "RECORDATORIO");
            if (tipo == "WHATSAPP")
            {
                ddlPlantillaWhatsapp_SelectedIndexChanged(ddlPlantillaWhatsapp, EventArgs.Empty);
            }
            RenovarTokenFase3();
            pnlSeleccionAccion.Visible = false;
            pnlRegistroAccion.Visible = true;
            bool desdeFicha = sender == btnFichaWhatsapp || sender == btnFichaNota || sender == btnFichaAgenda;
            pnlActionModal.CssClass = desdeFicha ? "ficha-accion" : "modal-mask";
            pnlActionModal.Visible = true;
            if (desdeFicha)
                Page.SetFocus("modalActionTitle");
        }

        protected void btnCopiarRegistrar_Click(object sender, EventArgs e)
        {
            if (pnlWhatsappModal.Visible && hfAccionSeleccionada.Value == "WHATSAPP")
                btnGuardarAccion_Click(sender, e);
        }

        protected void btnGuardarAccion_Click(object sender, EventArgs e)
        {
            if (!CobranzaAuthorization.PuedeGestionar(Session))
            {
                MostrarMensaje("No tiene permisos para registrar gestiones de cobranza.");
                return;
            }

            int idDocumento = LeerEntero(ddlDocumentoAccion.SelectedValue);
            int idCliente = LeerEntero(hfClienteSeleccionado.Value);
            if (idCliente <= 0 || idDocumento <= 0)
            {
                MostrarMensaje("Seleccione un cliente y un servicio válido.");
                return;
            }

            string tipoAccion = !string.IsNullOrWhiteSpace(hfAccionSeleccionada.Value)
                ? hfAccionSeleccionada.Value.Trim().ToUpperInvariant()
                : accionesCobranza.TipoGestion;

            string observacion = (accionesCobranza.Observacion ?? string.Empty).Trim();
            if (tipoAccion == "NOTA_INTERNA" && string.IsNullOrWhiteSpace(observacion))
            {
                pnlActionModal.Visible = true;
                pnlRegistroAccion.Visible = true;
                MostrarMensaje("Ingrese el detalle de la nota interna antes de guardar.");
                return;
            }

            if (tipoAccion == "WHATSAPP")
            {
                bool esIndividual = ddlAlcanceWhatsapp != null && string.Equals(ddlAlcanceWhatsapp.SelectedValue, "INDIVIDUAL", StringComparison.OrdinalIgnoreCase);
                string mensajeWa = (txtMensajeWhatsapp.Text ?? string.Empty).Trim();
                if (string.IsNullOrWhiteSpace(mensajeWa))
                {
                    pnlActionModal.Visible = true;
                    pnlRegistroAccion.Visible = true;
                    MostrarMensaje("Escriba un mensaje de WhatsApp antes de guardar.");
                    return;
                }
                if (string.IsNullOrWhiteSpace(observacion))
                {
                    string nombrePlantilla = ddlPlantillaWhatsapp.SelectedItem != null
                        ? ddlPlantillaWhatsapp.SelectedItem.Text
                        : "WhatsApp";
                    string etiquetaAlcance = esIndividual ? "Individual" : "Todos los pendientes";
                    string extracto = mensajeWa.Length > 340 ? mensajeWa.Substring(0, 340).TrimEnd() + "..." : mensajeWa;
                    observacion = "WhatsApp [" + nombrePlantilla + " · " + etiquetaAlcance + "]: " + extracto;
                }
            }

            if (!ValidarYConsumirTokenFase3())
            {
                MostrarMensaje("La gestión ya fue procesada. Se evitó un registro duplicado.");
                return;
            }

            try
            {
                _dataAccess.GuardarGestion(new CobranzaGestionInput
                {
                    IdDocumentoCartera = idDocumento,
                    IdCliente = idCliente,
                    TipoGestion = tipoAccion,
                    Resultado = tipoAccion == "NOTA_INTERNA" ? "REGISTRADA" : accionesCobranza.Resultado,
                    Observacion = observacion,
                    ProximaFechaGestion = tipoAccion == "NOTA_INTERNA" ? (DateTime?)null : accionesCobranza.ProximaFechaGestion,
                    EvidenciaUrl = tipoAccion == "NOTA_INTERNA" ? string.Empty : accionesCobranza.EvidenciaUrl,
                    UsuarioGestion = LeerEntero(Session["userId"]),
                    FechaPromesa = accionesCobranza.FechaPromesa,
                    MontoPrometido = accionesCobranza.MontoPrometido,
                    MontoAcuerdo = accionesCobranza.MontoAcuerdo,
                    MontoInicial = accionesCobranza.MontoInicial,
                    NumeroCuotas = accionesCobranza.NumeroCuotas,
                    FechaRecordatorio = accionesCobranza.FechaRecordatorio,
                    AsuntoRecordatorio = accionesCobranza.AsuntoRecordatorio
                });

                accionesCobranza.Limpiar();
                pnlActionModal.Visible = false;
                pnlRegistroAccion.Visible = false;
                pnlWhatsappModal.Visible = false;
                pnlRecordatorioRapidoModal.Visible = false;
                RefrescarCarteraManteniendoSeleccion(idCliente, idDocumento);
                MostrarMensaje("La gestión se guardó y ya aparece en el historial del cliente.");
            }
            catch (Exception ex)
            {
                RenovarTokenFase3();
                pnlActionModal.Visible = true;
                pnlRegistroAccion.Visible = true;
                MostrarMensaje(ex.Message);
            }
        }

        private void ConfigurarCanalAccion(string tipo)
        {
            hlEjecutarCanal.Visible = false;
            hlAbrirWhatsapp.Visible = false;
            pnlNumeroLlamada.Visible = false;
            pnlNumeroLlamada.CssClass = "call-number-card";
            lblNumeroLlamada.Text = string.Empty;

            if (tipo == "LLAMADA")
            {
                string numero = hfTelefonoCliente.Value.Trim();
                bool tieneNumero = !string.IsNullOrWhiteSpace(numero);
                lblNumeroLlamada.Text = tieneNumero ? numero : "Sin número registrado";
                pnlNumeroLlamada.CssClass = tieneNumero ? "call-number-card" : "call-number-card no-phone";
                pnlNumeroLlamada.Visible = true;
                return;
            }

            if (tipo == "WHATSAPP")
            {
                if (hlWhatsapp != null && hlWhatsapp.Enabled && !string.IsNullOrWhiteSpace(hlWhatsapp.NavigateUrl))
                {
                    hlAbrirWhatsapp.NavigateUrl = hlWhatsapp.NavigateUrl;
                    hlAbrirWhatsapp.Target = hlWhatsapp.Target;
                    hlAbrirWhatsapp.Text = "Abrir WhatsApp ↗";
                    hlAbrirWhatsapp.Visible = true;
                }
                return;
            }

            HyperLink origen = null;
            string texto = string.Empty;
            if (tipo == "CORREO") { origen = hlCorreo; texto = "Redactar correo"; }
            else if (tipo == "ESTADO_CUENTA") { origen = hlEstadoCuenta; texto = "Abrir estado de cuenta"; }

            if (origen != null && origen.Enabled && !string.IsNullOrWhiteSpace(origen.NavigateUrl))
            {
                hlEjecutarCanal.NavigateUrl = origen.NavigateUrl;
                hlEjecutarCanal.Target = origen.Target;
                hlEjecutarCanal.Text = texto + " ↗";
                hlEjecutarCanal.Visible = true;
            }
        }

        private static string ResultadoPredeterminado(string tipo)
        {
            switch (tipo)
            {
                case "SUSPENSION": return "SUSPENDIDO_SERVICIO";
                case "RECORDATORIO": return "RECONTACTAR";
                case "NOTA_INTERNA": return "REGISTRADA";
                default: return "CONTACTADO";
            }
        }

        private static string NombreAccion(string tipo)
        {
            switch (tipo)
            {
                case "LLAMADA": return "Llamar";
                case "WHATSAPP": return "Mensaje WhatsApp";
                case "CORREO": return "Enviar correo";
                case "SUSPENSION": return "Suspender servicio";
                case "ACUERDO": return "Acuerdo de pago";
                case "RECORDATORIO": return "Generar recordatorio";
                case "ESTADO_CUENTA": return "Enviar estado de cuenta";
                case "NOTA_INTERNA": return "Nota interna";
                default: return tipo;
            }
        }

        private void MostrarMensaje(string texto)
        {
            lblMessage.Text = texto;
            lblMessage.Visible = true;
        }

        private void ConfigurarAutocompleteClientes()
        {
            txtCliente.Attributes["list"] = "dlClientesGestionCartera";
            txtCliente.Attributes["autocomplete"] = "off";
            litClientesDatalist.Text = ConstruirDatalistClientes("dlClientesGestionCartera");
        }

        private string ConstruirDatalistClientes(string listId)
        {
            DataTable clientes = _dataAccess.ObtenerClientesCobranza();
            StringBuilder builder = new StringBuilder();
            builder.Append("<datalist id=\"").Append(listId).Append("\">");
            foreach (DataRow row in clientes.Rows)
                builder.Append("<option value=\"").Append(HttpUtility.HtmlEncode(Convert.ToString(row["Cliente"]))).Append("\"></option>");
            builder.Append("</datalist>");
            return builder.ToString();
        }

        private void ConfigurarAccionesSegunPermisos()
        {
            accionesCobranza.ConfigurarPermisos(UsuarioPuedeSuspender(), UsuarioPuedeRegistrarPago());
            btnAccionSuspension.Visible = UsuarioPuedeSuspender();
            btnAccionFacturar.Visible = UsuarioPuedeRegistrarPago();
            ConfigurarAccionesCliente(LeerEntero(hfClienteSeleccionado.Value) > 0);
        }

        private void ConfigurarAccionesCliente(bool hayClienteSeleccionado)
        {
            bool puedeGestionar = hayClienteSeleccionado && CobranzaAuthorization.PuedeGestionar(Session);
            btnAbrirAcciones.Enabled = puedeGestionar;
            btnFichaWhatsapp.Enabled = puedeGestionar;
            btnFichaNota.Enabled = puedeGestionar;
            btnFichaAgenda.Enabled = puedeGestionar;
            ddlPlantillaWhatsapp.Enabled = hayClienteSeleccionado;
            txtMensajeWhatsapp.Enabled = hayClienteSeleccionado;
            btnTimer2h.Enabled = puedeGestionar;
            btnTimerManana.Enabled = puedeGestionar;
            btnTimer3d.Enabled = puedeGestionar;
            btnTimerQuitar.Enabled = puedeGestionar;
            if (hayClienteSeleccionado)
                return;

            ConfigurarEnlace(hlTelefono, string.Empty, false, "Seleccione un cliente para llamar.", false);
            ConfigurarEnlace(hlWhatsapp, string.Empty, false, "Seleccione un cliente para abrir WhatsApp.", true);
            ConfigurarEnlace(hlCorreo, string.Empty, false, "Seleccione un cliente para enviar correo.", true);
            ConfigurarEnlace(hlEstadoCuenta, string.Empty, false, "Seleccione un cliente para consultar su estado de cuenta.", false);
            ConfigurarEnlace(hlRegistrarPago, string.Empty, false, "Seleccione un cliente para registrar un pago.", false);
            ConfigurarEnlaceConClaseBase(hlAccesoEstadoCuenta, string.Empty, false, "Seleccione un cliente para consultar su estado de cuenta.", "quick-link-btn");
            ConfigurarEnlaceConClaseBase(hlAccesoPdf, string.Empty, false, "Seleccione un cliente para descargar su estado de cuenta.", "quick-link-btn");
            ConfigurarEnlaceConClaseBase(hlAccesoRegistrarPago, string.Empty, false, "Seleccione un cliente para registrar un pago.", "quick-link-btn");
        }

        private void LimpiarDetalleSeleccionado()
        {
            hfDocumentoSeleccionado.Value = string.Empty;
            hfClienteSeleccionado.Value = string.Empty;
            hfAccionSeleccionada.Value = string.Empty;
            hfTelefonoCliente.Value = string.Empty;
            lblCliente.Text = "Seleccione un cliente";
            lblClienteAccion.Text = string.Empty;
            lblIdentificacion.Text = "-";
            lblSaldo.Text = "$ 0,00";
            lblVencimiento.Text = "-";
            lblDiasMora.Text = "0";
            lblMorosidad.Text = "-";
            lblTipoClienteDetalle.Text = "-";
            lblTotalServicios.Text = "0";
            lblResponsableDetalle.Text = "-";
            lblUltimaGestion.Text = "-";
            lblSeguimientoResumen.Text = "Sin cliente seleccionado";
            txtMensajeWhatsapp.Text = string.Empty;
            gvDocumentosCliente.DataSource = null;
            gvDocumentosCliente.DataBind();
            rpHistorial.DataSource = null;
            rpHistorial.DataBind();
            lblHistorialVacio.Visible = true;
            ddlDocumentoAccion.Items.Clear();
            pnlNumeroLlamada.Visible = false;
            lblNumeroLlamada.Text = string.Empty;
            pnlActionModal.Visible = false;
            ConfigurarAccionesCliente(false);
        }

        private bool UsuarioPuedeSuspender()
        {
            return CobranzaAuthorization.PuedeGestionar(Session);
        }

        private bool UsuarioPuedeRegistrarPago()
        {
            return CobranzaAuthorization.PuedeGestionar(Session);
        }

        private void CargarPlantillasWhatsapp()
        {
            ddlPlantillaWhatsapp.DataSource = CobranzaDataAccess.ObtenerPlantillasWhatsapp();
            ddlPlantillaWhatsapp.DataTextField = "Nombre";
            ddlPlantillaWhatsapp.DataValueField = "Codigo";
            ddlPlantillaWhatsapp.DataBind();
        }

        private void ActualizarSeguimientoYPlantillaDetalle(int idCliente, string nombreCliente, decimal saldoTotal, DataTable servicios)
        {
            txtMensajeWhatsapp.Text = CobranzaDataAccess.GenerarMensajeWhatsapp(
                ddlPlantillaWhatsapp.SelectedValue,
                idCliente,
                nombreCliente,
                saldoTotal,
                servicios);

            DataTable seguimiento = _dataAccess.ObtenerSeguimientoClientesCartera();
            DataRow segCliente = null;
            foreach (DataRow row in seguimiento.Rows)
            {
                if (LeerEntero(row["IdCliente"]) == idCliente)
                {
                    segCliente = row;
                    break;
                }
            }

            int escritos = segCliente != null ? EnteroSeguro(segCliente, "EscritosEnviados") : 0;
            int vencidos = segCliente != null ? EnteroSeguro(segCliente, "RecordatoriosVencidos") : 0;
            string textoEscritos = escritos == 1 ? "1 escrito" : escritos + " escritos";

            string textoAgenda = "Sin recordatorio pendiente";
            if (vencidos > 0)
            {
                textoAgenda = vencidos == 1 ? "1 recordatorio vencido" : vencidos + " recordatorios vencidos";
            }
            else if (segCliente != null && segCliente["ProximoRecordatorioFecha"] != DBNull.Value)
            {
                DateTime prox;
                if (DateTime.TryParse(Convert.ToString(segCliente["ProximoRecordatorioFecha"]), out prox))
                    textoAgenda = "Próx. recordatorio: " + prox.ToString("dd/MM/yyyy HH:mm");
            }

            lblSeguimientoResumen.Text = textoEscritos + " · " + textoAgenda;
        }

        protected void ddlPlantillaWhatsapp_SelectedIndexChanged(object sender, EventArgs e)
        {
            RegenerarMensajeWhatsappModal();
        }

        protected void ddlAlcanceWhatsapp_SelectedIndexChanged(object sender, EventArgs e)
        {
            RegenerarMensajeWhatsappModal();
        }

        protected void ddlDocumentoAccion_SelectedIndexChanged(object sender, EventArgs e)
        {
            int idDoc = LeerEntero(ddlDocumentoAccion.SelectedValue);
            if (idDoc > 0)
                hfDocumentoSeleccionado.Value = idDoc.ToString(CultureInfo.InvariantCulture);

            if (pnlWhatsappModal != null && pnlWhatsappModal.Visible)
                RegenerarMensajeWhatsappModal();
        }

        private void RegenerarMensajeWhatsappModal()
        {
            int idCliente = LeerEntero(hfClienteSeleccionado.Value);
            if (idCliente <= 0)
                return;

            DataTable servicios = _dataAccess.ObtenerDocumentosSelector(idCliente);
            decimal saldoTotal = 0m;
            foreach (DataRow row in servicios.Rows)
            {
                decimal s = DecimalSeguro(row, "SaldoPendiente");
                if (s > 0m) saldoTotal += s;
            }

            bool esIndividual = ddlAlcanceWhatsapp != null
                && string.Equals(ddlAlcanceWhatsapp.SelectedValue, "INDIVIDUAL", StringComparison.OrdinalIgnoreCase);
            int idDocSeleccionado = LeerEntero(ddlDocumentoAccion != null ? ddlDocumentoAccion.SelectedValue : hfDocumentoSeleccionado.Value);

            string generado = CobranzaDataAccess.GenerarMensajeWhatsapp(
                ddlPlantillaWhatsapp.SelectedValue,
                idCliente,
                lblCliente.Text,
                saldoTotal,
                servicios,
                esIndividual,
                idDocSeleccionado);

            if (esIndividual && string.IsNullOrWhiteSpace(generado))
            {
                txtMensajeWhatsapp.Text = string.Empty;
                if (lblAvisoAlcanceWhatsapp != null)
                {
                    lblAvisoAlcanceWhatsapp.Text = "Seleccione un servicio relacionado válido con saldo pendiente para generar el mensaje individual.";
                    lblAvisoAlcanceWhatsapp.Visible = true;
                }
                return;
            }

            if (lblAvisoAlcanceWhatsapp != null)
            {
                lblAvisoAlcanceWhatsapp.Visible = false;
                lblAvisoAlcanceWhatsapp.Text = string.Empty;
            }
            txtMensajeWhatsapp.Text = generado;
        }

        protected void btnTimer2h_Click(object sender, EventArgs e)
        {
            DateTime ahora = CobranzaDataAccess.ObtenerFechaHoraEcuador();
            ProgramarRecordatorioRapido(ahora.AddHours(2), "+2 horas");
        }

        protected void btnTimerManana_Click(object sender, EventArgs e)
        {
            DateTime ahora = CobranzaDataAccess.ObtenerFechaHoraEcuador();
            ProgramarRecordatorioRapido(ahora.Date.AddDays(1).AddHours(9), "Mañana 09:00");
        }

        protected void btnTimer3d_Click(object sender, EventArgs e)
        {
            DateTime ahora = CobranzaDataAccess.ObtenerFechaHoraEcuador();
            ProgramarRecordatorioRapido(ahora.Date.AddDays(3).AddHours(9), "+3 días 09:00");
        }

        protected void btnTimerQuitar_Click(object sender, EventArgs e)
        {
            if (!CobranzaAuthorization.PuedeGestionar(Session))
            {
                MostrarMensaje("No tiene permisos para cancelar recordatorios.");
                return;
            }

            int idCliente = LeerEntero(hfClienteSeleccionado.Value);
            int idDocumento = LeerEntero(hfDocumentoSeleccionado.Value);
            if (idCliente <= 0)
            {
                MostrarMensaje("Seleccione primero un cliente.");
                return;
            }

            if (!ValidarYConsumirTokenFase3())
            {
                MostrarMensaje("La cancelación ya fue procesada. Se evitó un reenvío.");
                return;
            }

            int cancelados = _dataAccess.CancelarRecordatoriosPendientesCliente(
                idCliente,
                LeerEntero(Session["userId"]),
                "Cancelado desde recordatorios rápidos de Gestión de Cartera");

            pnlActionModal.Visible = false;
            pnlRegistroAccion.Visible = false;
            pnlRecordatorioRapidoModal.Visible = false;
            RefrescarCarteraManteniendoSeleccion(idCliente, idDocumento);
            MostrarMensaje(cancelados == 0
                ? "El cliente no tenía recordatorios pendientes activos."
                : (cancelados == 1
                    ? "Se canceló 1 recordatorio pendiente del cliente."
                    : "Se cancelaron " + cancelados + " recordatorios pendientes del cliente."));
        }

        private void ProgramarRecordatorioRapido(DateTime fechaObjetivo, string etiqueta)
        {
            if (!CobranzaAuthorization.PuedeGestionar(Session))
            {
                MostrarMensaje("No tiene permisos para programar recordatorios.");
                return;
            }

            int idCliente = LeerEntero(hfClienteSeleccionado.Value);
            int idDocumento = LeerEntero(hfDocumentoSeleccionado.Value);
            if (idCliente <= 0)
            {
                MostrarMensaje("Seleccione primero un cliente.");
                return;
            }

            if (!ValidarYConsumirTokenFase3())
            {
                MostrarMensaje("El recordatorio ya fue programado. Se evitó un registro duplicado.");
                return;
            }

            int usuarioId = LeerEntero(Session["userId"]);
            _dataAccess.GuardarRecordatorio(new CobranzaRecordatorioInput
            {
                IdDocumentoCartera = idDocumento,
                IdCliente = idCliente,
                FechaRecordatorio = fechaObjetivo,
                Asunto = "Seguimiento rápido (" + etiqueta + ") - " + lblCliente.Text,
                Descripcion = "Programado desde modal de acciones de Gestión de Cartera (" + etiqueta + ")",
                Estado = "PENDIENTE",
                UsuarioAsignado = usuarioId,
                UsuarioRegistro = usuarioId
            });

            pnlActionModal.Visible = false;
            pnlRegistroAccion.Visible = false;
            pnlRecordatorioRapidoModal.Visible = false;
            RefrescarCarteraManteniendoSeleccion(idCliente, idDocumento);
            MostrarMensaje("Recordatorio programado para " + fechaObjetivo.ToString("dd/MM/yyyy HH:mm") + " (hora Ecuador).");
        }

        private void RefrescarCarteraManteniendoSeleccion(int idCliente, int idDocumento)
        {
            CargarIndicadores();
            CargarCartera();
            CargarDetalleCliente(idCliente, idDocumento);
        }

        private void RenovarTokenFase3()
        {
            string nuevoToken = Guid.NewGuid().ToString("N");
            ViewState["TokenFase3"] = nuevoToken;
            hfTokenFase3.Value = nuevoToken;
        }

        private bool ValidarYConsumirTokenFase3()
        {
            string esperado = Convert.ToString(ViewState["TokenFase3"]);
            string recibido = hfTokenFase3 != null ? Convert.ToString(hfTokenFase3.Value) : string.Empty;
            if (string.IsNullOrEmpty(esperado) || !string.Equals(esperado, recibido, StringComparison.Ordinal))
                return false;

            RenovarTokenFase3();
            return true;
        }

        private static void ConfigurarEnlace(HyperLink enlace, string url, bool habilitado, string mensajeNoDisponible, bool abrirNuevaVentana)
        {
            enlace.Enabled = habilitado;
            enlace.NavigateUrl = habilitado ? url : string.Empty;
            enlace.Target = habilitado && abrirNuevaVentana ? "_blank" : string.Empty;
            enlace.CssClass = habilitado ? string.Empty : "cob-link-disabled";
            enlace.ToolTip = habilitado ? string.Empty : mensajeNoDisponible;
        }

        private static void ConfigurarEnlaceConClaseBase(HyperLink enlace, string url, bool habilitado, string mensajeNoDisponible, string claseBase)
        {
            enlace.Enabled = habilitado;
            enlace.NavigateUrl = habilitado ? url : string.Empty;
            enlace.Target = string.Empty;
            enlace.CssClass = habilitado ? claseBase : claseBase + " cob-link-disabled";
            enlace.ToolTip = habilitado ? string.Empty : mensajeNoDisponible;
        }

        private void EnriquecerDetallesServicios(DataTable servicios, int idCliente)
        {
            if (servicios == null)
                return;

            if (!servicios.Columns.Contains("Detalle"))
                servicios.Columns.Add("Detalle", typeof(string));

            if (servicios.Rows.Count == 0 || idCliente <= 0)
                return;

            DataTable detalles = _dataAccess.ObtenerDetallesDocumentosCliente(idCliente);
            Dictionary<int, string> detallePorDocumento = new Dictionary<int, string>();
            foreach (DataRow row in detalles.Rows)
            {
                int idDoc = LeerEntero(row["IdDocumentoCartera"]);
                if (idDoc > 0 && !detallePorDocumento.ContainsKey(idDoc))
                    detallePorDocumento.Add(idDoc, Texto(row, "Detalle"));
            }

            foreach (DataRow row in servicios.Rows)
            {
                int idDoc = LeerEntero(row["IdDocumentoCartera"]);
                string detalle;
                row["Detalle"] = detallePorDocumento.TryGetValue(idDoc, out detalle) ? detalle : string.Empty;
            }
        }

        private static decimal? LeerDecimalRango(string valor)
        {
            if (string.IsNullOrWhiteSpace(valor))
                return null;

            decimal resultado;
            return decimal.TryParse(valor, NumberStyles.Any, CultureInfo.InvariantCulture, out resultado) && resultado > 0m
                ? resultado
                : (decimal?)null;
        }

        protected static string FormatearUltimaNota(object textoObj)
        {
            string nota = Convert.ToString(textoObj).Trim();
            if (string.IsNullOrWhiteSpace(nota))
                return string.Empty;

            string completa = nota;
            if (nota.Length > 86)
                nota = nota.Substring(0, 86).TrimEnd() + "...";

            return "<span class=\"client-note\" title=\"" + HttpUtility.HtmlEncode(completa) + "\">Última nota: " + HttpUtility.HtmlEncode(nota) + "</span>";
        }

        protected static string FormatearBadgeRecordatorio(object vencidosObj, object fechaObj, object asuntoObj)
        {
            int vencidos = LeerEntero(vencidosObj);
            string asunto = Convert.ToString(asuntoObj).Trim();
            string sufijoAsunto = string.IsNullOrWhiteSpace(asunto) ? string.Empty : " · " + asunto;

            if (vencidos > 0)
            {
                string texto = vencidos == 1 ? "1 recordatorio vencido" : vencidos + " recordatorios vencidos";
                return "<span class=\"timer-pill timer-due\" title=\"" + HttpUtility.HtmlEncode(texto + sufijoAsunto) + "\">" + HttpUtility.HtmlEncode(texto) + "</span>";
            }

            DateTime fecha;
            if (fechaObj != null && fechaObj != DBNull.Value && DateTime.TryParse(Convert.ToString(fechaObj), out fecha))
            {
                string etiqueta = fecha.Date == DateTime.Today
                    ? "Hoy " + fecha.ToString("HH:mm")
                    : "Próx. " + fecha.ToString("dd/MM HH:mm");
                return "<span class=\"timer-pill timer-upcoming\" title=\"" + HttpUtility.HtmlEncode(etiqueta + sufijoAsunto) + "\">" + HttpUtility.HtmlEncode(etiqueta) + "</span>";
            }

            return string.Empty;
        }

        protected static string FormatearBadgeEscritos(object escritosObj)
        {
            int escritos = LeerEntero(escritosObj);
            if (escritos <= 0)
                return "<span class=\"writes-pill zero\">0 escritos</span>";

            string texto = escritos == 1 ? "1 escrito" : escritos + " escritos";
            return "<span class=\"writes-pill\">" + HttpUtility.HtmlEncode(texto) + "</span>";
        }

        protected static string FormatearDetalleServicio(object detalleObj)
        {
            string detalle = Convert.ToString(detalleObj).Trim();
            if (string.IsNullOrWhiteSpace(detalle))
                return string.Empty;

            return "<span class=\"mini-svc-det\">" + HttpUtility.HtmlEncode(detalle) + "</span>";
        }

        private static int LeerEntero(object valor)
        {
            int resultado;
            int.TryParse(Convert.ToString(valor), out resultado);
            return resultado;
        }

        private static int EnteroSeguro(DataRow row, string columna)
        {
            return row.Table.Columns.Contains(columna) && row[columna] != DBNull.Value ? LeerEntero(row[columna]) : 0;
        }

        private static decimal DecimalSeguro(DataRow row, string columna)
        {
            return row.Table.Columns.Contains(columna) && row[columna] != DBNull.Value ? DecimalSeguro(row[columna]) : 0m;
        }

        private static decimal DecimalSeguro(object valor)
        {
            decimal resultado;
            decimal.TryParse(Convert.ToString(valor), out resultado);
            return resultado;
        }

        private static bool FechaSegura(DataRow row, string columna, out DateTime fecha)
        {
            fecha = DateTime.MinValue;
            return row.Table.Columns.Contains(columna) && row[columna] != DBNull.Value && DateTime.TryParse(Convert.ToString(row[columna]), out fecha);
        }

        private static string Texto(DataRow row, string columna)
        {
            return row.Table.Columns.Contains(columna) && row[columna] != DBNull.Value ? Convert.ToString(row[columna]) : string.Empty;
        }

        private static DateTime? LeerFecha(string valor)
        {
            DateTime fecha;
            return DateTime.TryParse(valor, out fecha) ? fecha.Date : (DateTime?)null;
        }

        private static string CalcularRango(int diasMora)
        {
            if (diasMora <= 0) return "VIGENTE";
            if (diasMora <= 30) return "1-30";
            if (diasMora <= 60) return "31-60";
            if (diasMora <= 90) return "61-90";
            return "90+";
        }

        private static string FormatearDinero(object valor)
        {
            return "$ " + DecimalSeguro(valor).ToString("N2");
        }

        private static string FormatearClientes(object valor)
        {
            int cantidad = LeerEntero(valor);
            return cantidad == 1 ? "1 cliente" : cantidad + " clientes";
        }

        private static string LimpiarTelefono(string valor)
        {
            if (string.IsNullOrWhiteSpace(valor))
                return string.Empty;
            StringBuilder builder = new StringBuilder();
            foreach (char item in valor)
                if (char.IsDigit(item)) builder.Append(item);
            return builder.ToString();
        }

        private static string ObtenerTextoDetalle(DataRow detalle, params string[] columnas)
        {
            foreach (string columna in columnas)
            {
                if (!detalle.Table.Columns.Contains(columna) || detalle[columna] == DBNull.Value)
                    continue;
                string valor = Convert.ToString(detalle[columna]).Trim();
                if (!string.IsNullOrWhiteSpace(valor)) return valor;
            }
            return string.Empty;
        }

        private static string NormalizarTelefonoWhatsapp(string numero)
        {
            if (string.IsNullOrWhiteSpace(numero)) return string.Empty;
            string resultado = numero;
            if (resultado.StartsWith("00")) resultado = resultado.Substring(2);
            if (resultado.StartsWith("0")) return "593" + resultado.Substring(1);
            if (resultado.Length == 9 && resultado.StartsWith("9")) return "593" + resultado;
            return resultado;
        }
    }
}
