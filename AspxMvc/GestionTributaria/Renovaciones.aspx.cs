using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using System.Globalization;
using System.Linq;
using System.Web;
using System.Web.UI;
using System.Web.UI.WebControls;
using Telerik.Web.UI;

namespace AspxMvc.GestionTributaria
{
    public partial class Renovaciones : Page
    {
        protected Literal litTitulo, litActividad, litDescripcion, litHistorialContexto, litObservacionesHistorial;
        protected Label lblMensaje;
        protected Panel pnlBandeja, pnlActividad, pnlAccionesGestion;
        protected TextBox txtCliente, txtMes, txtProceso;
        protected DropDownList ddlServicio, ddlPeriodicidad, ddlEstado, ddlResponsable;
        protected Button btnGuardarGestion, btnGestionar, btnActualizarRenovaciones;
        protected RadioButtonList rblAlcance;
        protected GridView gridHistorial, gridSerieHistorial;
        protected RadGrid gridRenovaciones;
        protected RadWindow ventanaEditarRenovacion;
        private bool disponible;
        private int Usuario { get { return Convert.ToInt32(Session["userId"]); } }
        protected bool Gestion { get { return string.Equals(Request.QueryString["vista"], "GESTIONAR", StringComparison.OrdinalIgnoreCase); } }
        private HashSet<int> seleccionados = new HashSet<int>();

        protected override void OnInit(EventArgs e)
        {
            ViewStateUserKey = Session.SessionID;
            base.OnInit(e);
        }

        protected void Page_Load(object sender, EventArgs e)
        {
            pnlBandeja.Visible = false;
            try
            {
                if (!RenovacionesService.ModuloPermitido(Context)) throw new InvalidOperationException("Acceso exclusivo desde Servicio al Cliente.");
                if (!RenovacionesService.Disponible()) throw new InvalidOperationException("Renovaciones pendiente de habilitación: ejecute manualmente los scripts 20261014_001 y 20261014_002.");
                if (!RenovacionesService.Permitido(Usuario, Gestion ? "GESTIONAR" : "CONSULTAR")) throw new InvalidOperationException("No tiene permiso para esta vista.");
                if (Gestion && !RenovacionesService.SeleccionDisponible()) throw new InvalidOperationException("Ejecute manualmente 20261014_004_seleccion_renovaciones.sql para habilitar la gestión persistente.");
                disponible = pnlBandeja.Visible = true;
                pnlAccionesGestion.Visible = Gestion;
                gridRenovaciones.MasterTableView.GetColumn("Seleccion").Visible = Gestion;
                gridRenovaciones.MasterTableView.GetColumn("InicioServicio").Visible = !Gestion;
                gridRenovaciones.MasterTableView.GetColumn("Gestion").HeaderText = Gestion ? "GESTIÓN" : "HISTORIAL";
                if (!Gestion) pnlActividad.Visible = false;
                RenovacionesService.Sincronizar(Usuario, DateTime.Today);
                if (Gestion) seleccionados = RenovacionesService.Seleccionados(Usuario);
                litTitulo.Text = Gestion ? "Gestionar renovaciones" : "Consultar renovaciones";
                litDescripcion.Text = Gestion ? "Guarde el trabajo y seleccione las renovaciones que desea procesar. La venta se genera después de revisar la selección." : "Consulte los servicios por cliente, sus fechas y su historial. Esta vista es de solo consulta.";
                if (!IsPostBack)
                {
                    AplicarMesInicial();
                    ddlServicio.Items.Add(new ListItem("Todos los servicios", "0"));
                    ddlResponsable.Items.Add(new ListItem("Todos los responsables", "0"));
                    var filas = RenovacionesService.ConsultarFiltros(Usuario, Gestion);
                    foreach (var servicio in filas.GroupBy(a => a.ServicioId).Select(g => g.First()).OrderBy(a => a.Servicio))
                        ddlServicio.Items.Add(new ListItem(servicio.Servicio, servicio.ServicioId.ToString()));
                    foreach (var responsable in filas.Where(f => f.ResponsableId > 0).GroupBy(a => a.ResponsableId).Select(g => g.First()).OrderBy(a => a.Responsable))
                        ddlResponsable.Items.Add(new ListItem(responsable.Responsable, responsable.ResponsableId.ToString()));
                    if (Gestion) ddlEstado.Items.Remove(ddlEstado.Items.FindByValue("RENOVADA"));
                }
            }
            catch (Exception ex) { disponible = pnlBandeja.Visible = false; MostrarError(ex); }
        }

        private void AplicarMesInicial()
        {
            string valor = Request.QueryString["mes"];
            if (string.IsNullOrEmpty(valor)) return;
            DateTime mes;
            if (!DateTime.TryParseExact(valor + "-01", "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out mes))
                throw new InvalidOperationException("El mes indicado en el acceso a Renovaciones no es válido.");
            txtMes.Text = mes.ToString("yyyy-MM", CultureInfo.InvariantCulture);
        }

        private List<RenovacionPendiente> Filas()
        {
            if (!disponible) return new List<RenovacionPendiente>();
            DateTime mes;
            DateTime? filtroMes = string.IsNullOrWhiteSpace(txtMes.Text) ? (DateTime?)null :
                DateTime.TryParseExact(txtMes.Text + "-01", "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out mes) ? mes : throw new InvalidOperationException("Mes inválido.");
            return RenovacionesService.ConsultarVista(Usuario, Gestion, txtCliente.Text, txtProceso.Text, Convert.ToInt32(ddlServicio.SelectedValue), filtroMes,
                Convert.ToInt32(ddlPeriodicidad.SelectedValue), ddlEstado.SelectedValue, Convert.ToInt32(ddlResponsable.SelectedValue));
        }

        protected void Grid_NeedDataSource(object sender, GridNeedDataSourceEventArgs e)
        {
            try { gridRenovaciones.DataSource = Filas(); }
            catch (Exception ex) { MostrarError(ex); gridRenovaciones.DataSource = new List<RenovacionPendiente>(); }
        }
        protected void Grid_ItemDataBound(object sender, GridItemEventArgs e)
        {
            var item = e.Item as GridDataItem;
            var fila = item == null ? null : item.DataItem as RenovacionPendiente;
            if (fila != null && (fila.Estado == "INACTIVA" || !fila.Activa)) item.CssClass += " ren-inactive";
            if (fila != null)
            {
                var seleccion = item.FindControl("chkSeleccion") as CheckBox;
                if (seleccion != null)
                {
                    seleccion.Checked = fila.Elegible && seleccionados.Contains(fila.Id);
                    seleccion.Enabled = Gestion && fila.Elegible;
                    seleccion.ToolTip = fila.Elegible ? "Seleccionar renovación gestionada" : "Primero guarde la gestión con los datos revisados y la aceptación del cliente.";
                    seleccion.InputAttributes["aria-label"] = "Seleccionar " + fila.Cliente + ", " + fila.Servicio;
                }
            }
        }
        protected void Consultar_Click(object sender, EventArgs e) { if (disponible) { gridRenovaciones.CurrentPageIndex = 0; gridRenovaciones.Rebind(); } }
        protected void ActualizarBandeja_Click(object sender, EventArgs e) { if (disponible) gridRenovaciones.Rebind(); }
        protected void Grid_ItemCommand(object sender, GridCommandEventArgs e)
        {
            if (!disponible || !(e.Item is GridDataItem)) return;
            try
            {
                int id = Convert.ToInt32(((GridDataItem)e.Item).GetDataKeyValue("Id"));
                var fila = RenovacionesService.Obtener(id, Usuario);
                if (e.CommandName == "Historial")
                {
                    litHistorialContexto.Text = fila.Cliente + " · " + fila.Servicio + " · Proceso original " + fila.Proceso;
                    gridSerieHistorial.DataSource = RenovacionesService.LeerSerieHistorial(fila, Usuario); gridSerieHistorial.DataBind();
                    gridHistorial.DataSource = RenovacionesService.LeerHistorial(id, Usuario); gridHistorial.DataBind();
                    litObservacionesHistorial.Text = RenovacionesService.ObservacionesBorrador(fila.Borrador);
                    ClientScript.RegisterStartupScript(GetType(), "historialRenovaciones", "crmRenovacionesHistorialAbrir();", true);
                }
                if (e.CommandName == "Actividad")
                {
                    if (!Gestion) throw new InvalidOperationException("Las acciones están disponibles únicamente en Gestionar.");
                    ViewState["RenovacionActividad"] = id;
                    ViewState["ActivarRenovacion"] = fila.Estado == "INACTIVA" || !fila.Activa;
                    litActividad.Text = (bool)ViewState["ActivarRenovacion"] ? "Reactivar renovación" : "Inactivar renovación";
                    pnlActividad.Visible = true;
                    rblAlcance.SelectedValue = !fila.Activa || fila.Estado == "RENOVADA" ? "SERIE" : "PERIODO";
                    rblAlcance.Items[0].Enabled = fila.Activa && fila.Estado != "RENOVADA";
                }
            }
            catch (Exception ex) { MostrarError(ex); }
        }
        protected void Actividad_Click(object sender, EventArgs e)
        {
            if (!disponible) return;
            try
            {
                if (!Gestion) throw new InvalidOperationException("Esta vista es de solo consulta.");
                int id = Convert.ToInt32(ViewState["RenovacionActividad"]);
                var fila = RenovacionesService.Obtener(id, Usuario);
                bool activar = Convert.ToBoolean(ViewState["ActivarRenovacion"]);
                if (activar && !fila.Activa && rblAlcance.SelectedValue != "SERIE") throw new InvalidOperationException("Reactive la recurrencia para habilitar sus pendientes.");
                RenovacionesService.CambiarActividad(id, Usuario, activar, rblAlcance.SelectedValue == "SERIE");
                pnlActividad.Visible = false;
                gridRenovaciones.Rebind();
            }
            catch (Exception ex) { MostrarError(ex); }
        }
        protected void Seleccion_Changed(object sender, EventArgs e)
        {
            if (!disponible || !Gestion) return;
            try
            {
                var check = (CheckBox)sender;
                int id = Convert.ToInt32(((GridDataItem)check.NamingContainer).GetDataKeyValue("Id"));
                RenovacionesService.GuardarSeleccion(Usuario, new Dictionary<int, bool> { { id, check.Checked } });
                if (check.Checked) seleccionados.Add(id); else seleccionados.Remove(id);
            }
            catch (Exception ex) { MostrarError(ex); }
        }

        private void GuardarSeleccionVisible()
        {
            var cambios = new Dictionary<int, bool>();
            foreach (GridDataItem item in gridRenovaciones.Items)
                cambios.Add(Convert.ToInt32(item.GetDataKeyValue("Id")), ((CheckBox)item.FindControl("chkSeleccion")).Checked);
            RenovacionesService.GuardarSeleccion(Usuario, cambios);
            seleccionados = RenovacionesService.Seleccionados(Usuario);
        }

        protected void GuardarGestion_Click(object sender, EventArgs e)
        {
            if (!disponible || !Gestion) return;
            try { GuardarSeleccionVisible(); lblMensaje.Text = "Borrador de gestión guardado. " + seleccionados.Count + " renovaciones seleccionadas; no se generó ninguna venta."; lblMensaje.Visible = true; }
            catch (Exception ex) { MostrarError(ex); }
        }

        protected void Gestionar_Click(object sender, EventArgs e)
        {
            if (!disponible || !Gestion) return;
            try
            {
                GuardarSeleccionVisible();
                int[] ids = seleccionados.OrderBy(id => id).ToArray();
                if (ids.Length == 0) throw new InvalidOperationException("Seleccione las renovaciones que desea gestionar.");
                string lote = Guid.NewGuid().ToString("N");
                Session["RenovacionesLote|" + lote] = ids;
                Response.Redirect("~/GestionTributaria/GTVENTAS.aspx?renovacionesLote=" + lote, false);
                Context.ApplicationInstance.CompleteRequest();
            }
            catch (Exception ex) { MostrarError(ex); }
        }
        protected void Cerrar_Click(object sender, EventArgs e) { pnlActividad.Visible = false; }
        private void MostrarError(Exception ex)
        {
            System.Diagnostics.Trace.TraceWarning("Renovaciones: {0}", ex);
            lblMensaje.Text = HttpUtility.HtmlEncode(MensajeError(ex));
            lblMensaje.Visible = true;
        }

        private static string MensajeError(Exception ex)
        {
            for (Exception causa = ex; causa != null; causa = causa.InnerException)
            {
                var sql = causa as SqlException;
                if (sql != null) return sql.Number == -2
                    ? "La consulta de Renovaciones superó el tiempo de espera (SQL -2). Vuelva a intentarlo o comunique este código."
                    : "No se pudo consultar Renovaciones (SQL " + sql.Number + "). Comunique este código para revisar la causa concreta.";
            }
            if (ex is InvalidOperationException) return ex.Message;
            return "No se pudo cargar Renovaciones. Comunique este código para revisar la causa concreta: " + ex.GetType().Name + ".";
        }
    }
}
