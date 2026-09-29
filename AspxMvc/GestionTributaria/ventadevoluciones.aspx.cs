using System;
using System.Data;
using System.Globalization;
using System.Web.UI;
using System.Web.UI.WebControls;
using Telerik.Web.UI;

namespace AspxMvc.GestionTributaria
{
    public partial class VentaDevoluciones : Page
    {
        private int UsuarioActual
        {
            get
            {
                int usuario;
                return int.TryParse(Convert.ToString(Session["userId"]), out usuario) ? usuario : 0;
            }
        }

        protected void Page_Load(object sender, EventArgs e)
        {
            if (Session["userName"] == null)
            {
                Response.Redirect("~/PaginasUsuarios/IngresoSistema.aspx");
                return;
            }
            if (!IsPostBack)
            {
                CargarServicios();
                txtFechaVenta.Text = DateTime.Today.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            }
        }

        protected void txtCliente_DataSourceSelect(object sender, AutoCompleteBoxDataSourceSelectEventArgs e)
        {
            string filtro = (e.FilterString ?? string.Empty).Trim().Replace("'", "''").Replace(" ", "%");
            dsClientes.SelectCommand = "SELECT TOP 20 codCliente,nombreRazonSocial FROM CLIENTES WHERE estado='A' AND nombreRazonSocial LIKE '%" + filtro + "%' ORDER BY nombreRazonSocial";
        }

        protected void txtCliente_EntryAdded(object sender, AutoCompleteEntryEventArgs e)
        {
            int clienteId;
            if (!int.TryParse(e.Entry.Value, out clienteId))
                return;
            DataRow cliente = OrdenesDevolucionesService.ObtenerCliente(clienteId);
            txtVendedor.Text = cliente == null ? "Sin vendedor asignado" : Convert.ToString(cliente["Vendedor"]);
        }

        protected void ddlServicio_SelectedIndexChanged(object sender, EventArgs e)
        {
            txtDetalle.Text = ddlServicio.SelectedIndex > 0 ? ddlServicio.SelectedItem.Text : string.Empty;
            if (ddlServicio.SelectedIndex > 0)
                txtFechaEntrega.Text = OrdenesDevolucionesService.CalcularFechaEntrega(ddlServicio.SelectedItem.Text, DateTime.Today).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        }

        protected void btnCancelar_Click(object sender, EventArgs e)
        {
            LimpiarFormulario();
            OcultarMensaje();
        }

        protected void btnPreanalisis_Click(object sender, EventArgs e)
        {
            Guardar(OrdenesDevolucionesService.EstadoPreanalisis);
        }

        protected void btnProcesar_Click(object sender, EventArgs e)
        {
            Guardar(OrdenesDevolucionesService.EstadoProcesar);
        }

        private void Guardar(string estado)
        {
            try
            {
                if (UsuarioActual <= 0)
                    throw new InvalidOperationException("No fue posible identificar al usuario conectado.");
                if (txtCliente.Entries.Count == 0)
                    throw new InvalidOperationException("Seleccione un cliente.");

                int clienteId;
                int servicioId;
                DateTime desde;
                DateTime hasta;
                DateTime entrega;
                if (!int.TryParse(txtCliente.Entries[0].Value, out clienteId) || clienteId <= 0)
                    throw new InvalidOperationException("Seleccione nuevamente el cliente.");
                if (!int.TryParse(ddlServicio.SelectedValue, out servicioId) || servicioId <= 0)
                    throw new InvalidOperationException("Seleccione el servicio.");
                if (!DateTime.TryParseExact(txtDesde.Text, "yyyy-MM", CultureInfo.InvariantCulture, DateTimeStyles.None, out desde)
                    || !DateTime.TryParseExact(txtHasta.Text, "yyyy-MM", CultureInfo.InvariantCulture, DateTimeStyles.None, out hasta))
                    throw new InvalidOperationException("Seleccione el mes y año del periodo desde y hasta.");
                desde = new DateTime(desde.Year, desde.Month, 1);
                hasta = new DateTime(hasta.Year, hasta.Month, DateTime.DaysInMonth(hasta.Year, hasta.Month));
                if (!DateTime.TryParseExact(txtFechaEntrega.Text, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out entrega))
                    throw new InvalidOperationException("Ingrese una fecha de entrega válida.");

                string cotizacion;
                int ventaId = OrdenesDevolucionesService.CrearOrden(clienteId, servicioId, txtProceso.Text,
                    txtCotizacion.Text, txtDetalle.Text, txtEspecificaciones.Text, desde, hasta, entrega, estado, UsuarioActual, out cotizacion);
                LimpiarFormulario();
                MostrarMensaje("La venta " + ventaId + " fue enviada a Órdenes devoluciones con estado " + estado + ". Cotización: " + cotizacion + ".", true);
            }
            catch (Exception ex)
            {
                MostrarMensaje(ex.Message, false);
            }
        }

        private void CargarServicios()
        {
            ddlServicio.DataSource = OrdenesDevolucionesService.ObtenerServiciosPermitidos();
            ddlServicio.DataTextField = "descripcion";
            ddlServicio.DataValueField = "idServicio";
            ddlServicio.DataBind();
            ddlServicio.Items.Insert(0, new ListItem("Seleccione un servicio", string.Empty));
        }

        private void LimpiarFormulario()
        {
            txtCliente.Entries.Clear();
            txtProceso.Text = string.Empty;
            txtCotizacion.Text = string.Empty;
            ddlServicio.SelectedIndex = 0;
            txtDetalle.Text = string.Empty;
            txtEspecificaciones.Text = string.Empty;
            txtDesde.Text = string.Empty;
            txtHasta.Text = string.Empty;
            txtVendedor.Text = "Seleccione un cliente";
            txtFechaVenta.Text = DateTime.Today.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            txtFechaEntrega.Text = string.Empty;
        }

        private void MostrarMensaje(string mensaje, bool correcto)
        {
            pnlMensaje.Visible = true;
            pnlMensaje.CssClass = "vd-message " + (correcto ? "ok" : "error");
            lblMensaje.Text = mensaje;
        }

        private void OcultarMensaje()
        {
            pnlMensaje.Visible = false;
            lblMensaje.Text = string.Empty;
        }
    }
}
