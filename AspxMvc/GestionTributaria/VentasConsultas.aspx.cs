using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Globalization;
using System.Linq;
using System.Web;
using System.Web.UI;
using System.Web.UI.HtmlControls;
using Telerik.Web.UI;

namespace AspxMvc.GestionTributaria
{
    public partial class VentasConsultas : System.Web.UI.Page
    {
        Clases.valida v = new Clases.valida();
        protected VentasBaja bandejaBajas;
        protected HtmlGenericControl resultadosVentas;
        protected AspxMvc.Controls.BorradoresDeclaracionPanel panelBorradoresDeclaracion;

        protected int ObtenerUsuarioActualId()
        {
            return v.validaNumInt(Convert.ToString(Session["userId"] ?? string.Empty));
        }

        private bool? puedeGestionarBajas;
        protected bool PuedeConsultarBajas()
        {
            if (!puedeGestionarBajas.HasValue)
                puedeGestionarBajas = BajaServicioAutorizacionService.PuedeGestionarVentasBaja(ObtenerUsuarioActualId());
            return puedeGestionarBajas.Value;
        }

        protected bool PuedeGestionarSolicitudesBaja()
        {
            return BajaServicioAutorizacionService.EsAprobadorAutorizado(ObtenerUsuarioActualId());
        }

        void configurarAccionesGrid()
        {
            if (RadGrid1.MasterTableView.GetColumn("DesactivarVenta") != null)
                RadGrid1.MasterTableView.GetColumn("DesactivarVenta").Visible = true;

            bool puedeGestionar = PuedeGestionarSolicitudesBaja();
            btnTabSolicitudesBaja.Visible = puedeGestionar;
            if (puedeGestionar)
                ActualizarBadgePendientesBaja();
        }

        private void ActualizarBadgePendientesBaja()
        {
            int userId = ObtenerUsuarioActualId();
            DataTable dt = BajaServicioAutorizacionService.ListarSolicitudesParaCoordinador(userId, "PENDIENTES");
            string total = dt != null ? dt.Rows.Count.ToString(CultureInfo.InvariantCulture) : "0";
            lblBadgePendientesBaja.Text = total;
            // En WebForms, LinkButton con controles hijos mixtos pierde su contenido en LoadViewState tras postback.
            btnTabSolicitudesBaja.Text = "<i class=\"fas fa-user-shield\" aria-hidden=\"true\"></i> Solicitudes de Baja <span class=\"baja-tab-badge\">"
                + HttpUtility.HtmlEncode(total) + "</span>";
        }

        protected void Page_Load(object sender, EventArgs e)
        {
            if (Session["userName"] == null)
            {
                Response.Redirect("~/PaginasUsuarios/IngresoSistema.aspx");
                return;
            }

            int userId = ObtenerUsuarioActualId();
            if (!PuedeConsultarBajas() && !BajaServicioAutorizacionService.UsuarioTieneAccesoPantalla(userId, "VentasConsultas.aspx"))
            {
                Response.Redirect("~/GestionTributaria/BajaServiciosSolicitudes.aspx", false);
                Context.ApplicationInstance.CompleteRequest();
                return;
            }

            configurarAccionesGrid();
            int ventaBorrador = v.validaNumInt(Request.QueryString["borradores"]);
            if (!IsPostBack && ventaBorrador > 0)
                panelBorradoresDeclaracion.Abrir(ventaBorrador);
            if (!PuedeConsultarBajas())
            {
                ddlFiltroEstadoVenta.Items.Remove(ddlFiltroEstadoVenta.Items.FindByValue("DESACTIVADAS"));
                ddlFiltroEstadoVenta.Items.Remove(ddlFiltroEstadoVenta.Items.FindByValue("TODAS"));
            }
        }

        private bool VerBajas => ddlFiltroEstadoVenta.SelectedValue == "DESACTIVADAS" && PuedeConsultarBajas();

        protected override void OnPreRender(EventArgs e)
        {
            bool bajas = pnlConsultaVentas.Visible && VerBajas;
            bandejaBajas.Visible = bajas;
            resultadosVentas.Visible = !bajas;
            if (bajas)
            {
                bandejaBajas.ClienteId = ObtenerIdClienteSeleccionado();
                bandejaBajas.Cliente = ObtenerNombreClienteBuscado();
                bandejaBajas.Servicio = txtFiltroServicio.Text.Trim();
                bandejaBajas.UsarFechaRegistro = true;
                if (DateTime.TryParse(txtFechaDesde.Text, out DateTime desde)) bandejaBajas.FechaDesde = desde.Date;
                if (DateTime.TryParse(txtFechaHasta.Text, out DateTime hasta)) bandejaBajas.FechaHasta = hasta.Date;
            }
            base.OnPreRender(e);
        }

        private DataTable consultarVentas()
        {
            Clases.sqlMetodos sql = new Clases.sqlMetodos();
            int idCliente = ObtenerIdClienteSeleccionado();
            string nombreCliente = ObtenerNombreClienteBuscado();
            string servicio = (txtFiltroServicio.Text ?? string.Empty).Trim();
            string estadoVenta = PuedeConsultarBajas() ? ddlFiltroEstadoVenta.SelectedValue : "ACTIVAS";
            DateTime fechaDesde;
            DateTime fechaHasta;
            var filtros = new List<string>();
            var parametros = new List<SqlParameter>();

            if (estadoVenta != "TODAS")
            {
                filtros.Add("ISNULL(GTCLIENTESSERVICIOS.ESTADO,'') <> @estadoVenta AND ISNULL(GTCLIENTESSERVICIOS.estadoEliminado,'NO') <> 'SI'");
                parametros.Add(new SqlParameter("@estadoVenta", "ELIMINADO"));
            }

            if (idCliente > 0)
            {
                filtros.Add("GTCLIENTESSERVICIOS.idCliente = @idCliente");
                parametros.Add(new SqlParameter("@idCliente", idCliente));
            }
            else if (!string.IsNullOrWhiteSpace(nombreCliente))
            {
                filtros.Add("CLIENTES.nombreRazonSocial LIKE @nombreCliente");
                parametros.Add(new SqlParameter("@nombreCliente", "%" + nombreCliente + "%"));
            }
            int ventaBorrador = v.validaNumInt(Request.QueryString["borradores"]);
            if (ventaBorrador > 0)
            {
                filtros.Add("GTCLIENTESSERVICIOS.sec = @ventaBorrador");
                parametros.Add(new SqlParameter("@ventaBorrador", ventaBorrador));
            }

            if (!string.IsNullOrWhiteSpace(servicio))
            {
                filtros.Add("GTSERVICIOS.descripcion LIKE @servicio");
                parametros.Add(new SqlParameter("@servicio", "%" + servicio + "%"));
            }

            if (DateTime.TryParse(txtFechaDesde.Text, out fechaDesde))
            {
                filtros.Add("GTCLIENTESSERVICIOS.fechaRegistro >= @fechaDesde");
                parametros.Add(new SqlParameter("@fechaDesde", fechaDesde.Date));
            }

            if (DateTime.TryParse(txtFechaHasta.Text, out fechaHasta))
            {
                filtros.Add("GTCLIENTESSERVICIOS.fechaRegistro < @fechaHasta");
                parametros.Add(new SqlParameter("@fechaHasta", fechaHasta.Date.AddDays(1)));
            }

            string filtrosConsulta = filtros.Count == 0 ? string.Empty : " AND " + string.Join(" AND ", filtros);

            DataSet resultado = sql.EjecutarConsulta(
                "SELECT proceso AS PROCESO, VENDEDOR.nombre AS VENDEDOR, " +
                "CONVERT(varchar, fechaVenta, 103) AS fechaVenta, " +
                "CONVERT(varchar, fechaEntrega, 103) AS fechaEntrega, " +
                "DATEDIFF(DAY, fechaVenta, fechaEntrega) AS DIASTRANSCURRIDOS, " +
                "GTCLIENTESSERVICIOS.SEC AS COD, CLIENTES.nombreRazonSocial AS CLIENTE, " +
                "CLIENTES.codCliente AS codcliente, GTSERVICIOS.descripcion AS SERVICIO, GTCLIENTESSERVICIOS.idServicio AS ServicioId, " +
                "DETALLE, ESPECIFICACIONES, OBSERVACION, gtserviciotipo.descripcion AS serviciotipo, " +
                "gtivaperiodicidad.descripcion AS periodicidad, ESTADOAPROBADO, " +
                "GTCLIENTESSERVICIOS.anio + '  ' + ISNULL(GTCLIENTESSERVICIOS.mes,'') + '  ' + " +
                "ISNULL(GTCLIENTESSERVICIOS.anioHasta,'') + '  ' + ISNULL(GTCLIENTESSERVICIOS.mesHasta,'') AS tiempo, " +
                "ISNULL(total,0) - ISNULL(anticipo,0) AS Valor, " +
                "ISNULL((SELECT SUM(pago) FROM GTPAGOSERVICIOS WHERE idServicio = GTCLIENTESSERVICIOS.sec),0) AS Pagos_realizados, " +
                "ISNULL(total,0) - ISNULL(anticipo,0) - " +
                "ISNULL((SELECT SUM(pago) FROM GTPAGOSERVICIOS WHERE idServicio = GTCLIENTESSERVICIOS.sec),0) AS Saldo, " +
                "valor AS valorServicio, iva, total, 1 AS cantidad, " +
                "CASE WHEN ISNULL(GTCLIENTESSERVICIOS.ESTADO,'') = 'ELIMINADO' OR GTCLIENTESSERVICIOS.estadoEliminado = 'SI' THEN 'DESACTIVADA' ELSE 'ACTIVA' END AS ESTADO_VENTA, " +
                "GTCLIENTESSERVICIOS.EstadoBorradorDeclaracion AS EstadoBorrador, " +
                "CASE WHEN GTCLIENTESSERVICIOS.EstadoBorradorDeclaracion IS NOT NULL AND EXISTS " +
                "(SELECT 1 FROM dbo.VentaDeclaracionBorrador B WHERE B.VentaId = GTCLIENTESSERVICIOS.sec) THEN 1 ELSE 0 END AS TieneBorradores, " +
                "GTCLIENTESSERVICIOS.fechaRegistro AS fechaIngreso, GTPUNTOVENTAPARAM.descripcion AS origen " +
                "FROM GTCLIENTESSERVICIOS " +
                "LEFT JOIN GTIVAPERIODICIDAD ON GTCLIENTESSERVICIOS.PERIODICIDAD = GTIVAPERIODICIDAD.idPeriodicidad " +
                "LEFT JOIN GTSERVICIOTIPO ON GTCLIENTESSERVICIOS.IDSERVICIOTIPO = GTSERVICIOTIPO.idTipoServicio " +
                "LEFT JOIN GTSERVICIOS ON GTCLIENTESSERVICIOS.idServicio = GTSERVICIOS.idServicio " +
                "LEFT JOIN CLIENTES ON GTCLIENTESSERVICIOS.idCliente = CLIENTES.codCliente " +
                "LEFT JOIN VENDEDOR ON GTCLIENTESSERVICIOS.idVendedor1 = VENDEDOR.sec " +
                "LEFT JOIN GTPUNTOVENTAPARAM ON GTPUNTOVENTAPARAM.idPuntoVenta = CLIENTES.origen " +
                "WHERE ISNULL(GTCLIENTESSERVICIOS.ESTADO,'') <> 'COTIZACION' " +
                filtrosConsulta +
                " ORDER BY GTCLIENTESSERVICIOS.sec DESC",
                parametros.Count == 0 ? null : parametros.ToArray());

            return resultado != null && resultado.Tables.Count > 0
                ? resultado.Tables[0]
                : new DataTable();
        }

        protected string TextoEstadoBorrador(object estado)
        {
            return BorradoresDeclaracion.DescripcionEstado(Convert.ToString(estado));
        }

        protected void RadGrid1_NeedDataSource(object sender, GridNeedDataSourceEventArgs e)
        {
            RadGrid1.DataSource = VerBajas ? new DataTable() : consultarVentas();
        }

        protected void RadGrid1_FilterCheckListItemsRequested(object sender, GridFilterCheckListItemsRequestedEventArgs e)
        {
            IGridDataColumn columna = e.Column as IGridDataColumn;
            if (columna == null)
                return;

            string campo = columna.GetActiveDataField();
            if (campo != "PROCESO" && campo != "CLIENTE" && campo != "SERVICIO" && campo != "fechaIngreso")
                return;

            DataTable distintos = consultarVentas().DefaultView.ToTable(true, campo);
            e.ListBox.DataSource = distintos;
            e.ListBox.DataKeyField = campo;
            e.ListBox.DataTextField = campo;
            e.ListBox.DataValueField = campo;
            e.ListBox.DataBind();
        }

        protected void btnBuscarNombre_Click(object sender, EventArgs e)
        {
            AplicarFiltros();
        }

        protected void ddlFiltroEstadoVenta_SelectedIndexChanged(object sender, EventArgs e)
        {
            AplicarFiltros();
        }

        protected void btnLimpiarNombre_Click(object sender, EventArgs e)
        {
            txtBusquedaPrincipal.Entries.Clear();
            txtFiltroServicio.Text = string.Empty;
            txtFechaDesde.Text = string.Empty;
            txtFechaHasta.Text = string.Empty;
            ddlFiltroEstadoVenta.SelectedIndex = 0;
            AplicarFiltros();
        }

        protected void txtBusquedaPrincipal_DataSourceSelect(object sender, AutoCompleteBoxDataSourceSelectEventArgs e)
        {
            SqlClientesBusqueda.SelectParameters["filtro"].DefaultValue = CrearPatronBusqueda(e.FilterString);
        }

        protected void txtBusquedaPrincipal_EntryAdded(object sender, AutoCompleteEntryEventArgs e)
        {
            AplicarFiltros();
        }

        protected void txtBusquedaPrincipal_EntryRemoved(object sender, AutoCompleteEntryEventArgs e)
        {
            AplicarFiltros();
        }

        private string ObtenerNombreClienteBuscado()
        {
            if (txtBusquedaPrincipal.Entries.Count > 0)
                return (txtBusquedaPrincipal.Entries[0].Text ?? string.Empty).Trim();

            return Clases.FiltrosAutomaticos.Texto(this, txtBusquedaPrincipal, txtBusquedaPrincipal.Text).Trim();
        }

        private int ObtenerIdClienteSeleccionado()
        {
            int idCliente;
            if (txtBusquedaPrincipal.Entries.Count > 0 &&
                int.TryParse(txtBusquedaPrincipal.Entries[0].Value, out idCliente))
            {
                return idCliente;
            }

            return 0;
        }

        private static string CrearPatronBusqueda(string filtro)
        {
            string[] terminos = (filtro ?? string.Empty)
                .Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            return terminos.Length == 0 ? "%" : "%" + string.Join("%", terminos) + "%";
        }

        private void AplicarFiltros()
        {
            RadGrid1.CurrentPageIndex = 0;
            RadGrid1.Rebind();
        }

        protected bool TieneArchivosServicio(object servicioId)
        {
            int id;
            return int.TryParse(Convert.ToString(servicioId), out id) && ServicioArchivos.EsCompatible(id);
        }

        protected bool EsAnexoPatrimonial(object servicioObj)
        {
            if (servicioObj == null)
                return false;

            string servicio = servicioObj.ToString().Trim().ToUpperInvariant();
            return servicio.Contains("ANEXO") && servicio.Contains("PATRIMONIAL");
        }

        protected bool EsVentaDesactivada(object estadoObj)
        {
            return string.Equals(
                Convert.ToString(estadoObj),
                "DESACTIVADA",
                StringComparison.OrdinalIgnoreCase);
        }

        protected string ObtenerClaseEstadoVenta(object estadoObj)
        {
            return EsVentaDesactivada(estadoObj)
                ? "sale-status sale-status-inactive"
                : "sale-status sale-status-active";
        }

        protected bool EstaAbiertoPatrimonial(object codObj)
        {
            if (pnlDetallePatrimonial == null || !pnlDetallePatrimonial.Visible)
                return false;

            int cod = v.validaNumInt(codObj != null ? codObj.ToString() : string.Empty);
            return cod > 0 && hfPatrimonialSec.Value == cod.ToString(CultureInfo.InvariantCulture);
        }

        protected void RadGrid1_ItemDataBound(object sender, GridItemEventArgs e)
        {
            if (e.Item is GridDataItem)
            {
                GridDataItem item = (GridDataItem)e.Item;
                int cod = v.validaNumInt(item["COD"].Text);
                bool ventaDesactivada = EsVentaDesactivada(DataBinder.Eval(item.DataItem, "ESTADO_VENTA"));

                if (ventaDesactivada)
                {
                    item.CssClass = (item.CssClass ?? string.Empty) + " sale-inactive-grid-row";
                }

                if (cod > 0 && EstaAbiertoPatrimonial(cod))
                {
                    item.CssClass = (item.CssClass ?? string.Empty) + " patrimonial-active-grid-row";
                }

                var btnDesactivarVenta = item.FindControl("btnDesactivarVenta") as System.Web.UI.WebControls.LinkButton;
                if (btnDesactivarVenta != null && btnDesactivarVenta.Visible && cod > 0)
                {
                    BajaServicioAutorizacionService.ConfigurarControlSolicitudBaja(btnDesactivarVenta, cod, ObtenerUsuarioActualId());
                }
            }
        }

        protected void PanelBorradores_RespuestaRegistrada(object sender, EventArgs e)
        {
            RadGrid1.Rebind();
        }

        protected void RadGrid1_ItemCommand(object sender, GridCommandEventArgs e)
        {
            if (e.CommandName == "VerBorradores" && e.Item is GridDataItem filaBorrador)
            {
                panelBorradoresDeclaracion.Abrir(Convert.ToInt32(filaBorrador.GetDataKeyValue("COD")));
                return;
            }

            if (e.CommandName == "ReactivarVenta" && (e.Item is GridDataItem))
            {
                int cod = v.validaNumInt(((GridDataItem)e.Item)["COD"].Text);
                if (cod <= 0)
                    return;

                var resultado = BajaServicioAutorizacionService.ReactivarVenta(cod, ObtenerUsuarioActualId());
                MostrarAlerta(resultado.Mensaje);
                RadGrid1.Rebind();
                return;
            }

            if (e.CommandName == "DesactivarVenta" && (e.Item is GridDataItem))
            {
                int cod = v.validaNumInt(((GridDataItem)e.Item)["COD"].Text);
                if (cod <= 0)
                    return;

                var resumen = BajaServicioAutorizacionService.ObtenerResumenVenta(cod);
                if (resumen == null)
                {
                    MostrarAlerta("No se encontró la venta seleccionada.");
                    return;
                }

                if (string.Equals((resumen.EstadoVenta ?? string.Empty).Trim(), "ELIMINADO", StringComparison.OrdinalIgnoreCase)
                    || string.Equals((resumen.EstadoEliminado ?? string.Empty).Trim(), "SI", StringComparison.OrdinalIgnoreCase))
                {
                    MostrarAlerta("Este servicio ya se encuentra desactivado.");
                    return;
                }

                var solicitudVigente = BajaServicioAutorizacionService.ObtenerSolicitudVigente(cod);
                if (solicitudVigente != null)
                {
                    string msgVigente = solicitudVigente.UsuarioSolicitanteId != ObtenerUsuarioActualId()
                        ? string.Format("Este servicio ya fue solicitado de baja por otro asesor ({0}).", solicitudVigente.NombreSolicitante)
                        : string.Format("Ya existe una solicitud de baja vigente (#{0}, estado: {1}) para este servicio.", solicitudVigente.SolicitudId, solicitudVigente.Estado);
                    MostrarAlerta(msgVigente);
                    return;
                }

                hfBajaVentaId.Value = cod.ToString(CultureInfo.InvariantCulture);
                lblBajaProceso.Text = string.IsNullOrWhiteSpace(resumen.Proceso) ? ("Venta #" + cod) : resumen.Proceso;
                lblBajaCliente.Text = string.IsNullOrWhiteSpace(resumen.ClienteNombre) ? ("Cliente #" + resumen.ClienteId) : resumen.ClienteNombre;
                lblBajaServicio.Text = string.IsNullOrWhiteSpace(resumen.ServicioNombre) ? "Servicio" : resumen.ServicioNombre;
                lblBajaArea.Text = resumen.AreaResuelta;
                txtMotivoSolicitudBaja.Text = string.Empty;
                pnlModalSolicitudBaja.Visible = true;
                return;
            }

            if (e.CommandName == "VerPatrimonial" && (e.Item is GridDataItem))
            {
                int cod = v.validaNumInt(((GridDataItem)e.Item)["COD"].Text);
                if (cod <= 0)
                    return;

                if (pnlDetallePatrimonial != null && pnlDetallePatrimonial.Visible && hfPatrimonialSec.Value == cod.ToString(CultureInfo.InvariantCulture))
                {
                    pnlDetallePatrimonial.Visible = false;
                    hfPatrimonialSec.Value = string.Empty;
                }
                else
                {
                    CargarDetallePatrimonial(cod);
                }

                RadGrid1.Rebind();
                return;
            }
        }

        protected void btnCerrarPatrimonial_Click(object sender, EventArgs e)
        {
            if (pnlDetallePatrimonial != null)
                pnlDetallePatrimonial.Visible = false;

            if (hfPatrimonialSec != null)
                hfPatrimonialSec.Value = string.Empty;

            RadGrid1.Rebind();
        }

        private void CargarDetallePatrimonial(int cod)
        {
            using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                var venta = db.GTCLIENTESSERVICIOS.FirstOrDefault(s => s.sec == cod);
                if (venta == null)
                    return;

                var cliente = db.CLIENTES.FirstOrDefault(c => c.codCliente == venta.idCliente);
                string razonSocial = cliente != null ? (cliente.nombreRazonSocial ?? string.Empty) : ("Cliente #" + venta.idCliente);
                string ruc = cliente != null ? (cliente.numeroIdentificacion ?? string.Empty) : string.Empty;
                string tipoIdent = cliente != null ? (cliente.tipoIdentificacion ?? "R") : "R";
                string proceso = venta.proceso ?? "S/N";
                string anio = !string.IsNullOrWhiteSpace(venta.anio) ? venta.anio : DateTime.Now.Year.ToString(CultureInfo.InvariantCulture);
                decimal total = venta.total ?? 0m;

                lblPatProceso.Text = proceso;
                lblPatCliente.Text = razonSocial;
                lblPatRuc.Text = string.IsNullOrWhiteSpace(ruc) ? "Sin RUC" : ruc;
                lblPatAnio.Text = anio;
                lblPatTotal.Text = string.Format(CultureInfo.InvariantCulture, "$ {0:N2}", total);

                pnlDetallePatrimonial.Attributes["data-cliente-ruc"] = ruc;
                pnlDetallePatrimonial.Attributes["data-cliente-nombre"] = razonSocial;
                pnlDetallePatrimonial.Attributes["data-cliente-tipo"] = tipoIdent;
                pnlDetallePatrimonial.Attributes["data-anio-fiscal"] = anio;

                string errorCarga;
                string json = AnexoPatrimonialStore.Cargar(cod, out errorCarga);
                hfPatrimonialData.Value = string.IsNullOrWhiteSpace(json) ? "[]" : json;
                hfPatrimonialSec.Value = cod.ToString(CultureInfo.InvariantCulture);
                hfPatrimonialLoadedFor.Value = cod.ToString(CultureInfo.InvariantCulture);
                pnlDetallePatrimonial.Visible = true;

                string script = "setTimeout(function() { " +
                                "  var el = document.getElementById('" + pnlDetallePatrimonial.ClientID + "'); " +
                                "  if (el) { el.scrollIntoView({ behavior: 'smooth', block: 'start' }); } " +
                                "  if (window.AnexoPatrimonial && typeof window.AnexoPatrimonial.init === 'function') { window.AnexoPatrimonial.init(); } " +
                                "}, 120);";
                ScriptManager.RegisterStartupScript(this, GetType(), "scrollPatrimonial_" + cod, script, true);
            }
        }

        private void MostrarAlerta(string mensaje)
        {
            ScriptManager.RegisterClientScriptBlock(
                this,
                GetType(),
                "bajaMsg_" + Guid.NewGuid().ToString("N"),
                "alert('" + HttpUtility.JavaScriptStringEncode(mensaje ?? string.Empty) + "');",
                true);
        }

        private void MostrarVista(string vista)
        {
            bool esVentas = vista == "VENTAS";
            bool esSolicitudes = vista == "SOLICITUDES" && PuedeGestionarSolicitudesBaja();
            bool esMis = vista == "MIS";

            if (!esVentas && !esSolicitudes && !esMis)
                esVentas = true;

            pnlConsultaVentas.Visible = esVentas;
            pnlSolicitudesBaja.Visible = esSolicitudes;
            pnlMisSolicitudesBaja.Visible = esMis;

            btnTabVentas.CssClass = "baja-tab-btn" + (esVentas ? " is-active" : string.Empty);
            btnTabSolicitudesBaja.CssClass = "baja-tab-btn" + (esSolicitudes ? " is-active" : string.Empty);
            btnTabMisSolicitudes.CssClass = "baja-tab-btn" + (esMis ? " is-active" : string.Empty);

            if (esSolicitudes)
                RadGridSolicitudesBaja.Rebind();
            else if (esMis)
                RadGridMisSolicitudes.Rebind();
            else
                RadGrid1.Rebind();
        }

        protected void btnTabVentas_Click(object sender, EventArgs e)
        {
            MostrarVista("VENTAS");
        }

        protected void btnTabSolicitudesBaja_Click(object sender, EventArgs e)
        {
            if (!PuedeGestionarSolicitudesBaja())
            {
                MostrarAlerta("Acceso denegado: no tiene áreas asignadas como coordinador.");
                MostrarVista("VENTAS");
                return;
            }
            MostrarVista("SOLICITUDES");
        }

        protected void btnTabMisSolicitudes_Click(object sender, EventArgs e)
        {
            MostrarVista("MIS");
        }

        protected void btnCancelarModalBaja_Click(object sender, EventArgs e)
        {
            pnlModalSolicitudBaja.Visible = false;
            hfBajaVentaId.Value = string.Empty;
            txtMotivoSolicitudBaja.Text = string.Empty;
        }

        protected void btnConfirmarGenerarSolicitud_Click(object sender, EventArgs e)
        {
            int ventaId = v.validaNumInt(hfBajaVentaId.Value);
            int userId = ObtenerUsuarioActualId();
            string motivo = (txtMotivoSolicitudBaja.Text ?? string.Empty).Trim();

            if (string.IsNullOrWhiteSpace(motivo))
            {
                MostrarAlerta("Debe ingresar el motivo de la solicitud de desactivación.");
                return;
            }

            var res = BajaServicioAutorizacionService.CrearSolicitudBaja(ventaId, userId, motivo, "VentasConsultas.aspx");
            pnlModalSolicitudBaja.Visible = false;
            hfBajaVentaId.Value = string.Empty;
            txtMotivoSolicitudBaja.Text = string.Empty;

            if (PuedeGestionarSolicitudesBaja())
                ActualizarBadgePendientesBaja();

            MostrarAlerta(res.Mensaje);
            if (pnlMisSolicitudesBaja.Visible)
                RadGridMisSolicitudes.Rebind();
            else
                RadGrid1.Rebind();
        }

        protected string ObtenerClaseEstadoSolicitud(object estadoObj)
        {
            string estado = Convert.ToString(estadoObj ?? string.Empty).Trim().ToUpperInvariant();
            switch (estado)
            {
                case "PENDIENTE_APROBACION":
                    return "baja-status-pill baja-status-pend";
                case "PENDIENTE_RESPONSABLE":
                    return "baja-status-pill baja-status-resp";
                case "APROBADA":
                    return "baja-status-pill baja-status-aprob";
                case "EJECUTADA":
                    return "baja-status-pill baja-status-ejec";
                case "RECHAZADA":
                    return "baja-status-pill baja-status-rech";
                default:
                    return "baja-status-pill";
            }
        }

        protected bool PuedeAprobarORechazarFila(object estadoObj, object solicitanteIdObj)
        {
            int solicitanteId = v.validaNumInt(Convert.ToString(solicitanteIdObj ?? string.Empty));
            int usuarioActual = ObtenerUsuarioActualId();
            if (!BajaServicioAutorizacionService.EsAprobadorAutorizado(usuarioActual))
                return false;

            if (solicitanteId > 0 && solicitanteId == usuarioActual)
                return false;

            string estado = Convert.ToString(estadoObj ?? string.Empty).Trim().ToUpperInvariant();
            return estado == BajaServicioAutorizacionService.EstadoPendienteAprobacion
                || estado == BajaServicioAutorizacionService.EstadoPendienteResponsable;
        }

        protected void ddlFiltroEstadoSolicitud_SelectedIndexChanged(object sender, EventArgs e)
        {
            RadGridSolicitudesBaja.Rebind();
        }

        protected void btnRefrescarSolicitudes_Click(object sender, EventArgs e)
        {
            ActualizarBadgePendientesBaja();
            RadGridSolicitudesBaja.Rebind();
        }

        protected void RadGridSolicitudesBaja_NeedDataSource(object sender, GridNeedDataSourceEventArgs e)
        {
            int userId = ObtenerUsuarioActualId();
            if (!PuedeGestionarSolicitudesBaja())
            {
                RadGridSolicitudesBaja.DataSource = new DataTable();
                return;
            }
            RadGridSolicitudesBaja.DataSource = BajaServicioAutorizacionService.ListarSolicitudesParaCoordinador(userId, ddlFiltroEstadoSolicitud.SelectedValue);
        }

        protected void RadGridMisSolicitudes_NeedDataSource(object sender, GridNeedDataSourceEventArgs e)
        {
            RadGridMisSolicitudes.DataSource = BajaServicioAutorizacionService.ListarSolicitudesDeUsuario(ObtenerUsuarioActualId());
        }

        protected void RadGridSolicitudesBaja_ItemCommand(object sender, GridCommandEventArgs e)
        {
            int solId = v.validaNumInt(Convert.ToString(e.CommandArgument));
            if (solId <= 0)
                return;

            int userId = ObtenerUsuarioActualId();
            if (!PuedeGestionarSolicitudesBaja())
            {
                MostrarAlerta("Acceso denegado.");
                return;
            }

            if (e.CommandName == "AbrirAprobar")
            {
                hfResolucionSolicitudId.Value = solId.ToString(CultureInfo.InvariantCulture);
                hfResolucionAccion.Value = "APROBAR";
                bool esAdmin54 = BajaServicioAutorizacionService.EsAdministradorExcepcional(userId);
                lblTituloResolucionBaja.Text = esAdmin54 ? "Aprobación (Administrador)" : "Confirmar aprobación";
                lblMensajeResolucionBaja.Text = "¿Confirma aprobar la solicitud #" + solId + " y ejecutar la desactivación del servicio?";
                lblEtiquetaMotivoResolucion.Text = esAdmin54 ? "Motivo de resolución (obligatorio para excepción)" : "Comentario de resolución (opcional)";
                txtMotivoResolucionBaja.Text = string.Empty;
                pnlModalResolucionBaja.Visible = true;
                return;
            }

            if (e.CommandName == "AbrirRechazar")
            {
                hfResolucionSolicitudId.Value = solId.ToString(CultureInfo.InvariantCulture);
                hfResolucionAccion.Value = "RECHAZAR";
                lblTituloResolucionBaja.Text = "Confirmar rechazo";
                lblMensajeResolucionBaja.Text = "¿Confirma rechazar la solicitud #" + solId + "? El servicio permanecerá activo.";
                lblEtiquetaMotivoResolucion.Text = "Motivo del rechazo *";
                txtMotivoResolucionBaja.Text = string.Empty;
                pnlModalResolucionBaja.Visible = true;
                return;
            }

            if (e.CommandName == "ReintentarEjecucion")
            {
                var res = BajaServicioAutorizacionService.EjecutarBajaAprobada(solId, userId);
                ActualizarBadgePendientesBaja();
                RadGridSolicitudesBaja.Rebind();
                MostrarAlerta(res.Mensaje);
            }
        }

        protected void btnCancelarResolucionBaja_Click(object sender, EventArgs e)
        {
            pnlModalResolucionBaja.Visible = false;
            hfResolucionSolicitudId.Value = string.Empty;
            hfResolucionAccion.Value = string.Empty;
            txtMotivoResolucionBaja.Text = string.Empty;
        }

        protected void btnConfirmarResolucionBaja_Click(object sender, EventArgs e)
        {
            int solId = v.validaNumInt(hfResolucionSolicitudId.Value);
            string accion = (hfResolucionAccion.Value ?? string.Empty).Trim().ToUpperInvariant();
            string motivo = (txtMotivoResolucionBaja.Text ?? string.Empty).Trim();
            int userId = ObtenerUsuarioActualId();
            bool esAdmin54 = BajaServicioAutorizacionService.EsAdministradorExcepcional(userId);
            bool esCoord = BajaServicioAutorizacionService.EsCoordinadorAutorizado(userId);
            bool esExcepcional = esAdmin54 && !esCoord;

            BajaServicioAutorizacionService.ResultadoOperacionBaja res;
            if (accion == "APROBAR")
            {
                res = BajaServicioAutorizacionService.AprobarYEjecutarSolicitud(solId, userId, motivo, false);
            }
            else if (accion == "RECHAZAR")
            {
                if (string.IsNullOrWhiteSpace(motivo))
                {
                    MostrarAlerta("El motivo del rechazo es obligatorio.");
                    return;
                }
                res = BajaServicioAutorizacionService.RechazarSolicitud(solId, userId, motivo, esExcepcional);
            }
            else
            {
                return;
            }

            pnlModalResolucionBaja.Visible = false;
            hfResolucionSolicitudId.Value = string.Empty;
            hfResolucionAccion.Value = string.Empty;
            txtMotivoResolucionBaja.Text = string.Empty;

            ActualizarBadgePendientesBaja();
            RadGridSolicitudesBaja.Rebind();
            MostrarAlerta(res.Mensaje);
        }
    }
}
