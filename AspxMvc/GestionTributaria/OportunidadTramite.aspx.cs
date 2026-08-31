using System;
using System.Linq;
using System.Web.UI;
using System.Web.UI.WebControls;
using Telerik.Web.UI;

namespace AspxMvc.GestionTributaria
{
    public partial class OportunidadTramite : Page
    {
        protected void Page_Load(object sender, EventArgs e)
        {
            if (!IsPostBack)
            {
                CargarLineasServicio();
                PrepararFormulario();
            }
        }

        protected void btnIngresarOportunidad_Click(object sender, EventArgs e)
        {
            pnlFormulario.Visible = true;
            PrepararFormulario();
        }

        protected void ddlLineaServicio_SelectedIndexChanged(object sender, EventArgs e)
        {
            CargarServicios();
        }

        protected void acbCliente_DataSourceSelect(object sender, AutoCompleteBoxDataSourceSelectEventArgs e)
        {
            string filtro = (e.FilterString ?? string.Empty).Trim().Replace(" ", "%");
            SqlClientes.SelectParameters["filtro"].DefaultValue = "%" + filtro + "%";
        }

        private void PrepararFormulario()
        {
            DateTime hoy = DateTime.Today;
            txtFechaIngreso.Text = hoy.ToString("dd/MM/yyyy");
            txtFechaEntrega.Text = SumarDiasLaborables(hoy, 5).ToString("yyyy-MM-dd");
        }

        private void CargarLineasServicio()
        {
            using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                ddlLineaServicio.DataSource = db.GTSERVICIOSLINEA.OrderBy(x => x.descripcion).ToList();
                ddlLineaServicio.DataTextField = "descripcion";
                ddlLineaServicio.DataValueField = "idLinea";
                ddlLineaServicio.DataBind();
                ddlLineaServicio.Items.Insert(0, new ListItem("Seleccione una línea", string.Empty));
            }
            CargarServicios();
        }

        private void CargarServicios()
        {
            string linea = ddlLineaServicio.SelectedValue ?? string.Empty;
            ddlServicio.Items.Clear();
            ddlServicio.Items.Add(new ListItem("Seleccione un servicio", string.Empty));
            if (string.IsNullOrWhiteSpace(linea))
                return;

            using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                string lineaBusqueda = string.Equals(linea, "LEGALES", StringComparison.OrdinalIgnoreCase)
                    ? "LEGAL"
                    : linea;
                var servicios = db.GTSERVICIOS
                    .Where(x => x.linea == linea || x.linea == lineaBusqueda)
                    .OrderBy(x => x.descripcion)
                    .ToList();
                ddlServicio.DataSource = servicios;
                ddlServicio.DataTextField = "descripcion";
                ddlServicio.DataValueField = "idServicio";
                ddlServicio.DataBind();
                ddlServicio.Items.Insert(0, new ListItem("Seleccione un servicio", string.Empty));
            }
        }

        private static DateTime SumarDiasLaborables(DateTime fecha, int dias)
        {
            DateTime resultado = fecha;
            int agregados = 0;
            while (agregados < dias)
            {
                resultado = resultado.AddDays(1);
                if (resultado.DayOfWeek != DayOfWeek.Saturday && resultado.DayOfWeek != DayOfWeek.Sunday)
                    agregados++;
            }
            return resultado;
        }
    }
}
