using AspxMvc.Clases;
using System;
using System.Data;
using System.Web.UI.WebControls;
using Telerik.Web.UI;

namespace AspxMvc.GestionTributaria.Cobranza
{
    public partial class ReportesCobranza : System.Web.UI.Page
    {
        private readonly CobranzaDataAccess _dataAccess = new CobranzaDataAccess();

        protected void Page_Load(object sender, EventArgs e)
        {
            if (Session["userName"] == null)
            {
                Response.Redirect("~/PaginasUsuarios/IngresoSistema.aspx");
                return;
            }

            if (!IsPostBack)
            {
                txtFechaDesde.Text = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1).ToString("yyyy-MM-dd");
                txtFechaHasta.Text = DateTime.Today.ToString("yyyy-MM-dd");
                CargarSelectores();
                CargarReporte();
            }
        }

        protected void btnConsultar_Click(object sender, EventArgs e)
        {
            CargarReporte();
        }

        protected void btnExcel_Click(object sender, EventArgs e)
        {
            Exportar("EXCEL");
        }

        protected void btnPdf_Click(object sender, EventArgs e)
        {
            Exportar("PDF");
        }

        protected void rgReporte_PageIndexChanged(object sender, GridPageChangedEventArgs e)
        {
            CargarReporte();
        }

        protected void rgReporte_PageSizeChanged(object sender, GridPageSizeChangedEventArgs e)
        {
            CargarReporte();
        }

        protected void rgReporte_SortCommand(object sender, GridSortCommandEventArgs e)
        {
            CargarReporte();
        }

        private void CargarSelectores()
        {
            ddlCliente.DataSource = _dataAccess.ObtenerClientesCobranza();
            ddlCliente.DataTextField = "Cliente";
            ddlCliente.DataValueField = "IdCliente";
            ddlCliente.DataBind();
            ddlCliente.Items.Insert(0, new ListItem("Todos los clientes", "0"));

            ddlResponsable.DataSource = _dataAccess.ObtenerResponsablesCobranza();
            ddlResponsable.DataTextField = "usu_nombre";
            ddlResponsable.DataValueField = "usu_secuencial";
            ddlResponsable.DataBind();
            ddlResponsable.Items.Insert(0, new ListItem("Todos los responsables", "0"));
        }

        private DataTable CargarReporte()
        {
            try
            {
                DataTable datos = _dataAccess.ObtenerReporteCobranza(ConstruirFiltro());
                rgReporte.DataSource = datos;
                rgReporte.DataBind();
                lblResumen.Text = "Registros encontrados: " + datos.Rows.Count;
                lblMensaje.Visible = false;
                return datos;
            }
            catch (Exception ex)
            {
                lblMensaje.Text = ex.Message;
                lblMensaje.Visible = true;
                rgReporte.DataSource = null;
                rgReporte.DataBind();
                return new DataTable();
            }
        }

        private void Exportar(string formato)
        {
            if (!UsuarioPuedeExportar())
            {
                lblMensaje.Text = "Solo los usuarios de cobranza tipo 14 pueden exportar informacion.";
                lblMensaje.Visible = true;
                return;
            }

            DataTable datos = CargarReporte();
            if (datos.Rows.Count == 0)
            {
                lblMensaje.Text = "No existen datos para exportar con los filtros seleccionados.";
                lblMensaje.Visible = true;
                return;
            }

            _dataAccess.RegistrarExportacionReporte(ddlTipoReporte.SelectedValue, formato, LeerEntero(Session["userId"]), datos.Rows.Count);
            rgReporte.ExportSettings.FileName = "Cobranza_" + ddlTipoReporte.SelectedValue + "_" + DateTime.Now.ToString("yyyyMMdd_HHmm");
            if (formato == "PDF")
                rgReporte.MasterTableView.ExportToPdf();
            else
                rgReporte.MasterTableView.ExportToExcel();
        }

        private CobranzaReporteFiltro ConstruirFiltro()
        {
            return new CobranzaReporteFiltro
            {
                TipoReporte = ddlTipoReporte.SelectedValue,
                IdCliente = LeerEntero(ddlCliente.SelectedValue),
                ResponsableId = LeerEntero(ddlResponsable.SelectedValue),
                Estado = txtEstado.Text.Trim(),
                FechaDesde = LeerFecha(txtFechaDesde.Text),
                FechaHasta = LeerFecha(txtFechaHasta.Text)
            };
        }

        private bool UsuarioPuedeExportar()
        {
            return LeerEntero(Session["tipouser"]) == 14;
        }

        private static DateTime? LeerFecha(string valor)
        {
            DateTime fecha;
            return DateTime.TryParse(valor, out fecha) ? fecha.Date : (DateTime?)null;
        }

        private static int LeerEntero(object valor)
        {
            int resultado;
            int.TryParse(Convert.ToString(valor), out resultado);
            return resultado;
        }
    }
}
