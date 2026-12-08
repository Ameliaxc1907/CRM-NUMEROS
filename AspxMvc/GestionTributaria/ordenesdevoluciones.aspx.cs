using System;
using System.Data;
using System.Globalization;
using System.Linq;
using System.Web;
using System.Web.UI;
using System.Web.UI.WebControls;

namespace AspxMvc.GestionTributaria
{
    public partial class OrdenesDevoluciones : Page
    {
        protected Panel pnlTabRegistradas;
        protected Panel pnlTabGestion;
        protected Panel pnlTabEnAnalisis;
        protected OrdenesDevolucionesGestion gestionDevoluciones;
        protected BandejaCasosAnalisis bandejaEnAnalisis;
        public string TabActiva { get; set; }

        private DataTable analistas;
        private int perfilActual;

        private int UsuarioActual { get; set; }

        protected void Page_Init(object sender, EventArgs e)
        {
            string tab = (Request.QueryString["tab"] ?? "registradas").ToLowerInvariant();
            if (tab == "analisis")
            {
                TabActiva = "analisis";
                if (gestionDevoluciones != null)
                {
                    gestionDevoluciones.Bandeja = "ANALISIS";
                    gestionDevoluciones.Area = "ANALISIS";
                }
            }
            else if (tab == "aceptadas")
            {
                TabActiva = "aceptadas";
                if (gestionDevoluciones != null)
                {
                    gestionDevoluciones.Bandeja = "ACEPTADAS";
                    gestionDevoluciones.Area = "ANALISIS";
                }
            }
            else if (tab == "enanalisis")
            {
                TabActiva = "enanalisis";
            }
            else
            {
                TabActiva = "registradas";
            }
        }

        protected void Page_Load(object sender, EventArgs e)
        {
            if (Session["userName"] == null)
            {
                Response.Redirect("~/PaginasUsuarios/IngresoSistema.aspx");
                return;
            }
            int usuario;
            UsuarioActual = int.TryParse(Convert.ToString(Session["userId"]), out usuario) ? usuario : 0;
            if ((TabActiva == "aceptadas" || TabActiva == "enanalisis") && !OrdenesDevolucionesGestionService.EsModuloAnalisis(Convert.ToString(Session["modulo"])))
                throw new HttpException(403, "Órdenes en Análisis está disponible en el módulo de Análisis.");
            perfilActual = OrdenesDevolucionesGestionService.Perfil(UsuarioActual);
            if (perfilActual == 0 && Session["tipouser"] != null)
            {
                int.TryParse(Convert.ToString(Session["tipouser"]), out perfilActual);
            }
            if (!OrdenesDevolucionesGestionService.PerfilDelArea(perfilActual, "ANALISIS"))
            {
                MostrarMensaje("No tiene acceso a la bandeja de órdenes de Análisis.", false);
                if (pnlTabRegistradas != null) pnlTabRegistradas.Visible = false;
                if (pnlTabGestion != null) pnlTabGestion.Visible = false;
                if (pnlTabEnAnalisis != null) pnlTabEnAnalisis.Visible = false;
                return;
            }

            if (pnlTabRegistradas != null) pnlTabRegistradas.Visible = (TabActiva == "registradas");
            if (pnlTabGestion != null) pnlTabGestion.Visible = (TabActiva == "analisis" || TabActiva == "aceptadas");
            if (pnlTabEnAnalisis != null) pnlTabEnAnalisis.Visible = (TabActiva == "enanalisis");

            if (!IsPostBack)
            {
                if (Session["od_mensaje"] != null)
                {
                    MostrarMensaje(Convert.ToString(Session["od_mensaje"]), true);
                    Session.Remove("od_mensaje");
                }
                try
                {
                    if (TabActiva == "registradas")
                    {
                        CargarServicios();
                        int venta;
                        if (int.TryParse(Request.QueryString["venta"], out venta) && venta > 0)
                        {
                            using (var db = new Datos.DB_9AE444_facturacionAvEntities())
                                txtProceso.Text = db.GTCLIENTESSERVICIOS.Where(v => v.sec == venta).Select(v => v.proceso).FirstOrDefault() ?? "";
                        }
                        CargarOrdenes();
                    }
                    else if ((TabActiva == "analisis" || TabActiva == "aceptadas") && gestionDevoluciones != null)
                    {
                        int venta;
                        if (int.TryParse(Request.QueryString["venta"], out venta) && venta > 0)
                        {
                            if (pnlMensaje != null) pnlMensaje.Visible = false;
                            gestionDevoluciones.AbrirGestion(venta);
                        }
                    }
                    else if (TabActiva == "enanalisis" && bandejaEnAnalisis != null)
                    {
                        int venta;
                        if (int.TryParse(Request.QueryString["venta"], out venta) && venta > 0)
                        {
                            if (pnlMensaje != null) pnlMensaje.Visible = false;
                            bandejaEnAnalisis.FiltrarPorVenta(venta);
                        }
                    }
                }
                catch (Exception ex)
                {
                    MostrarMensaje("No fue posible cargar las órdenes de devolución: " + ex.Message, false);
                }
            }
        }

        protected void btnConsultar_Click(object sender, EventArgs e)
        {
            gvOrdenes.PageIndex = 0;
            CargarOrdenes();
        }

        protected void btnLimpiar_Click(object sender, EventArgs e)
        {
            txtCliente.ClearSelection();
            txtCliente.Text = string.Empty;
            txtProceso.Text = string.Empty;
            ddlEstado.SelectedIndex = 0;
            ddlServicio.SelectedIndex = 0;
            txtDesde.Text = string.Empty;
            txtHasta.Text = string.Empty;
            gvOrdenes.PageIndex = 0;
            pnlMensaje.Visible = false;
            CargarOrdenes();
        }

        protected void gvOrdenes_PageIndexChanging(object sender, GridViewPageEventArgs e)
        {
            gvOrdenes.PageIndex = e.NewPageIndex;
            CargarOrdenes();
        }

        protected void gvOrdenes_RowDataBound(object sender, GridViewRowEventArgs e)
        {
            if (e.Row.RowType != DataControlRowType.DataRow)
                return;
            DataRowView fila = (DataRowView)e.Row.DataItem;
            DropDownList estado = (DropDownList)e.Row.FindControl("ddlEstadoFila");
            if (estado != null)
            {
                string estadoFila = Convert.ToString(fila["Estado"]);
                if (estado.Items.FindByValue(estadoFila) != null)
                    estado.SelectedValue = estadoFila;
            }

            DropDownList analista = (DropDownList)e.Row.FindControl("ddlAnalista");
            if (analista != null)
            {
                if (analistas == null)
                    analistas = OrdenesDevolucionesService.ObtenerAnalistas();
                analista.DataSource = analistas;
                analista.DataTextField = "usu_nombre";
                analista.DataValueField = "usu_secuencial";
                analista.DataBind();
                analista.Items.Insert(0, new ListItem("Sin asignar", string.Empty));
                string asignado = fila["asignacionUsuario"] == DBNull.Value ? string.Empty : Convert.ToString(fila["asignacionUsuario"]);
                if (analista.Items.FindByValue(asignado) != null)
                    analista.SelectedValue = asignado;
                if (string.IsNullOrEmpty(asignado))
                {
                    // analista.CssClass = "od-select";
                    // asignacion opcional
                }
            }

            int estadoProc;
            int.TryParse(Convert.ToString(fila["estadoProceso"]), out estadoProc);
            bool activa = estadoProc == 2 || estadoProc == 6;
            bool sinGestion = string.IsNullOrWhiteSpace(Convert.ToString(fila["EtapaGestion"]));
            int? responsable = fila["asignacionUsuario"] == DBNull.Value ? (int?)null : Convert.ToInt32(fila["asignacionUsuario"]);
            bool puedeGestionar = activa && (Convert.ToString(fila["Estado"]) == "PREANALISIS" || Convert.ToString(fila["Estado"]) == "PROCESAR")
                && OrdenesDevolucionesGestionService.PuedeGestionarAnalisis(perfilActual, UsuarioActual, responsable);

            if (estado != null)
            {
                estado.Enabled = puedeGestionar && sinGestion;
                bool gestionDisp = false;
                if (fila["GestionDisponible"] != DBNull.Value)
                    bool.TryParse(Convert.ToString(fila["GestionDisponible"]), out gestionDisp);
                if (gestionDisp && Convert.ToString(fila["Estado"]) != "FINALIZADO")
                {
                    var itemFinalizado = estado.Items.FindByValue("FINALIZADO");
                    if (itemFinalizado != null)
                        estado.Items.Remove(itemFinalizado);
                }
            }

            if (analista != null)
            {
                bool puedeAsignar = perfilActual == 1 || perfilActual == 4 || perfilActual == 7 || perfilActual == 13;
                analista.Visible = puedeAsignar;
                analista.Enabled = puedeGestionar && puedeAsignar;
            }

            LinkButton btnGestionar = (LinkButton)e.Row.FindControl("btnGestionarOrden");
            if (btnGestionar != null)
                btnGestionar.Visible = puedeGestionar && sinGestion && Convert.ToString(fila["Estado"]) == "PREANALISIS";

            Panel pnlGestion = (Panel)e.Row.FindControl("pnlGestionProcesar");
            int servicioId = Convert.ToInt32(fila["ServicioId"]);
            bool esArrastre = ArrastreIvaRepository.EsServicioAutorizado(servicioId);
            if (pnlGestion != null)
                pnlGestion.Visible = puedeGestionar && sinGestion && Convert.ToString(fila["Estado"]) == "PROCESAR" && !esArrastre;
            HyperLink flujo = (HyperLink)e.Row.FindControl("lnkFlujoArrastre");
            if (flujo != null)
            {
                string etapa = Convert.ToString(fila["EtapaGestion"]);
                bool analisisRentaPendiente = OrdenesDevolucionesService.EsReclamoRentaId(servicioId)
                    && etapa == "ACEPTADA";
                flujo.Visible = puedeGestionar && Convert.ToString(fila["Estado"]) == "PROCESAR"
                    && (analisisRentaPendiente || (esArrastre && (sinGestion || etapa == "ACEPTADA")));
                flujo.NavigateUrl = "~/GestionTributaria/PrincipalFlujo.aspx?servicio=" + Convert.ToInt32(fila["VentaId"]);
            }
        }

        protected void ddlEstadoFila_SelectedIndexChanged(object sender, EventArgs e)
        {
            try
            {
                DropDownList lista = (DropDownList)sender;
                GridViewRow fila = (GridViewRow)lista.NamingContainer;
                int ordenId = Convert.ToInt32(gvOrdenes.DataKeys[fila.RowIndex].Values["OrdenId"]);
                OrdenesDevolucionesService.ActualizarEstado(ordenId, lista.SelectedValue, UsuarioActual);
                MostrarMensaje("Estado actualizado correctamente.", true);
            }
            catch (Exception ex)
            {
                MostrarMensaje(ex.Message, false);
            }
            CargarOrdenes();
        }

        protected void ddlAnalista_SelectedIndexChanged(object sender, EventArgs e)
        {
            try
            {
                DropDownList lista = (DropDownList)sender;
                GridViewRow fila = (GridViewRow)lista.NamingContainer;
                int ordenId = Convert.ToInt32(gvOrdenes.DataKeys[fila.RowIndex].Values["OrdenId"]);
                int analista;
                int? analistaId = int.TryParse(lista.SelectedValue, out analista) && analista > 0 ? (int?)analista : null;
                OrdenesDevolucionesService.Asignar(ordenId, analistaId, UsuarioActual);

                CargarOrdenes();
                return;



            }
            catch (Exception ex)
            {
                MostrarMensaje(ex.Message, false);
            }
            CargarOrdenes();
        }

        protected void gvOrdenes_RowCommand(object sender, GridViewCommandEventArgs e)
        {
            if (e.CommandName != "GestionarOrden")
                return;
            try
            {
                int venta = Convert.ToInt32(e.CommandArgument);
                GridViewRow fila = ((Control)e.CommandSource).NamingContainer as GridViewRow;
                if (fila != null)
                {
                    DropDownList ddl = fila.FindControl("ddlAnalista") as DropDownList;
                    int analistaId;
                    if (ddl != null && int.TryParse(ddl.SelectedValue, out analistaId) && analistaId > 0)
                    {
                        int ordenId = Convert.ToInt32(gvOrdenes.DataKeys[fila.RowIndex].Values["OrdenId"]);
                        OrdenesDevolucionesService.Asignar(ordenId, analistaId, UsuarioActual);
                    }
                }
                if (!OrdenesDevolucionesGestionService.EstructuraDisponible())
                    throw new InvalidOperationException("Ejecute manualmente " + OrdenesDevolucionesGestionService.Script + ".");
                OrdenesDevolucionesGestionService.Gestionar(venta, UsuarioActual);
                if (Response != null)
                {
                    Response.Redirect("~/GestionTributaria/ordenesdevoluciones.aspx?tab=analisis&venta=" + venta, false);
                    if (Context != null && Context.ApplicationInstance != null)
                        Context.ApplicationInstance.CompleteRequest();
                    return;
                }
                MostrarMensaje("Orden enviada a Órdenes en Análisis.", true);
            }
            catch (Exception ex)
            {
                MostrarMensaje(ex.Message, false);
            }
            CargarOrdenes();
        }

        protected void btnEnviarProcesar_Click(object sender, EventArgs e)
        {
            try
            {
                LinkButton btn = (LinkButton)sender;
                GridViewRow fila = btn.NamingContainer as GridViewRow;
                if (fila != null)
                {
                    DropDownList ddl = fila.FindControl("ddlAnalista") as DropDownList;
                    int analistaId;
                    if (ddl != null && int.TryParse(ddl.SelectedValue, out analistaId) && analistaId > 0)
                    {
                        int ordenId = Convert.ToInt32(gvOrdenes.DataKeys[fila.RowIndex].Values["OrdenId"]);
                        OrdenesDevolucionesService.Asignar(ordenId, analistaId, UsuarioActual);
                    }
                }
                if (!OrdenesDevolucionesGestionService.EstructuraDisponible())
                    throw new InvalidOperationException("Ejecute manualmente " + OrdenesDevolucionesGestionService.Script + ".");
                int ventaId = Convert.ToInt32(btn.CommandArgument);
                OrdenesDevolucionesGestionService.EnviarProcesarATramite(ventaId, UsuarioActual);
                string msgAceptada = "Orden marcada como aceptada. La venta se dirigió al departamento de Análisis (Trámite SRI / Órdenes Aceptadas).";
                Session["od_mensaje"] = msgAceptada;
                MostrarMensaje(msgAceptada, true);
                if (Response != null)
                {
                    Response.Redirect("~/GestionTributaria/ordenesdevoluciones.aspx?tab=aceptadas&venta=" + ventaId, false);
                    if (Context != null && Context.ApplicationInstance != null)
                        Context.ApplicationInstance.CompleteRequest();
                }
            }
            catch (Exception ex)
            {
                MostrarMensaje(ex.Message, false);
            }
        }

        protected string FormatearDetalle(object detalle, object desde, object hasta, object especificaciones)
        {
            DateTime fechaDesde;
            DateTime fechaHasta;
            string periodo = DateTime.TryParse(Convert.ToString(desde), out fechaDesde) && DateTime.TryParse(Convert.ToString(hasta), out fechaHasta)
                ? fechaDesde.ToString("MMM yyyy", CultureInfo.GetCultureInfo("es-EC")).ToUpperInvariant() + " A " + fechaHasta.ToString("MMM yyyy", CultureInfo.GetCultureInfo("es-EC")).ToUpperInvariant()
                : string.Empty;
            string alcance = Convert.ToString(detalle).Trim();
            string texto = Convert.ToString(especificaciones).Trim();
            string resultado = alcance;
            if (!string.IsNullOrEmpty(periodo))
                resultado += (resultado.Length == 0 ? string.Empty : " · ") + periodo;
            if (!string.IsNullOrEmpty(texto))
                resultado += (resultado.Length == 0 ? string.Empty : " · ") + texto;
            return Server.HtmlEncode(resultado);
        }

        private void CargarServicios()
        {
            ddlServicio.DataSource = OrdenesDevolucionesService.ObtenerServiciosPermitidos();
            ddlServicio.DataTextField = "descripcion";
            ddlServicio.DataValueField = "idServicio";
            ddlServicio.DataBind();
            ddlServicio.Items.Insert(0, new ListItem("Todos", "0"));
        }

        protected void txtCliente_ItemsRequested(object sender, Telerik.Web.UI.RadComboBoxItemsRequestedEventArgs e)
        {
            using (var db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                var clientes = db.Database.SqlQuery<ClienteSugerenciaRevision>(@"SELECT codCliente AS Id,
                    nombreRazonSocial AS Nombre, ISNULL(numeroIdentificacion,'') AS Identificacion FROM CLIENTES
                    WHERE estado='A' AND (nombreRazonSocial LIKE @texto OR numeroIdentificacion LIKE @texto)
                    ORDER BY nombreRazonSocial,codCliente OFFSET @inicio ROWS FETCH NEXT 31 ROWS ONLY",
                    new System.Data.SqlClient.SqlParameter("@texto", "%" + (e.Text ?? "").Trim() + "%"),
                    new System.Data.SqlClient.SqlParameter("@inicio", e.NumberOfItems)).ToList();
                foreach (var cliente in clientes.Take(30))
                    txtCliente.Items.Add(new Telerik.Web.UI.RadComboBoxItem(cliente.Nombre + " · " + cliente.Identificacion, cliente.Id.ToString()));
                e.EndOfItems = clientes.Count <= 30;
                e.Message = clientes.Count + " clientes encontrados; escriba más para precisar la búsqueda.";
            }
        }

        private sealed class ClienteSugerenciaRevision
        {
            public int Id { get; set; }
            public string Nombre { get; set; }
            public string Identificacion { get; set; }
        }

        private void CargarOrdenes()
        {
            DateTime fecha;
            DateTime? desde = DateTime.TryParseExact(txtDesde.Text, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out fecha) ? (DateTime?)fecha : null;
            DateTime? hasta = DateTime.TryParseExact(txtHasta.Text, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out fecha) ? (DateTime?)fecha : null;
            int servicio;
            int servicioId = int.TryParse(ddlServicio.SelectedValue, out servicio) ? servicio : 0;
            int clienteId;
            int.TryParse(txtCliente.SelectedValue, out clienteId);
            DataTable tabla = OrdenesDevolucionesService.ConsultarOrdenes(txtCliente.Text, txtProceso.Text, ddlEstado.SelectedValue, servicioId, desde, hasta, clienteId, perfilActual, UsuarioActual);
            gvOrdenes.DataSource = tabla;
            gvOrdenes.DataBind();
            lblCantidad.Text = tabla.Rows.Count.ToString(CultureInfo.InvariantCulture) + (tabla.Rows.Count == 1 ? " orden" : " órdenes");
        }

        private void MostrarMensaje(string mensaje, bool correcto)
        {
            pnlMensaje.Visible = true;
            pnlMensaje.CssClass = "od-message " + (correcto ? "ok" : "error");
            lblMensaje.Text = mensaje;
        }
    }
}
