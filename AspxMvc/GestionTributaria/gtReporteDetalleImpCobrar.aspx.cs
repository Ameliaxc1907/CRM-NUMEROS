using CrystalDecisions.CrystalReports.Engine;
using CrystalDecisions.Shared;
using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Web;
using System.Web.UI;
using System.Web.UI.WebControls;

namespace AspxMvc.GestionTributaria
{
    public partial class gtReporteDetalleImpCobrar : System.Web.UI.Page
    {
        protected void Page_Load(object sender, EventArgs e)
        {

            if (Session["userName"] == null)
                Response.Redirect("~/PaginasUsuarios/IngresoSistema.aspx");
        }
        void reporteIngresos()
        {
            ReportDocument rep = new ReportDocument();
            string consulta;
            DataSet ds;
            Clases.sqlMetodos sql = new Clases.sqlMetodos();
            string condicion = "";
            condicion = " where GTINGRESOS.sec > 0  and GTINGRESOS.estado = 'true' ";

            if (txtDesde.SelectedDate.ToString().Trim() != "")
            {
                try
                {
                    DateTime des = Convert.ToDateTime(txtDesde.SelectedDate);
                    string desde = des.ToString("yyyyMMdd");
                    condicion += " and fechaEmision >= '" + desde + "'";
                }
                catch
                {

                }
            }
            if (txtHasta.SelectedDate.ToString().Trim() != "")
            {
                DateTime has = Convert.ToDateTime(txtHasta.SelectedDate).AddDays(1);
                string hasta = has.ToString("yyyyMMdd");
                condicion += " and fechaEmision <= '" + hasta + "'";

            }

            if (txtCliente.Text.Trim() != "")
                condicion += " and nombreRazonSocial like '%" + txtCliente.Text + "%'";

            //using (Datasets.DsFacturas ds = new Datasets.DsFacturas())
            //{
            consulta = " SELECT        CLIENTES.nombreRazonSocial, sum(GTINGRESOS.base), sum(GTINGRESOS.valorAlIva) as ivaBase";
            consulta += " FROM            GTINICIAL INNER JOIN";
            consulta += " GTINGRESOS ON GTINICIAL.sec = GTINGRESOS.idMovimiento INNER JOIN";
            consulta += " CLIENTES ON GTINGRESOS.idCliente = CLIENTES.codCliente";
            consulta += " " + condicion + " group by codCliente";
            ds = sql.EjecutarConsulta(consulta, null);

            decimal sumaBase = 0;
            decimal sumIva = 0;
            try
            {
                sumaBase = decimal.Parse(ds.Tables[0].Rows[0][1].ToString());
                sumIva = decimal.Parse(ds.Tables[0].Rows[0][1].ToString());
            }
            catch
            {

            }
          

            //ds.DataTable1.Load(new DataTable1TableAdapter().GetData(codFac).CreateDataReader());

            rep = new ReportDocument();

            rep.Load(Server.MapPath(@"..\Reportes\gtRepIngresos.rpt"));

            rep.SetDataSource(ds.Tables[0]);

            ExportOptions crExportOptions;
            DiskFileDestinationOptions crDestination = new DiskFileDestinationOptions();
            PdfRtfWordFormatOptions tipo = new PdfRtfWordFormatOptions();
            string fecHora = Convert.ToString(DateTime.Now).Replace("/", "").Replace(":", "").Replace(" ", "");
            crDestination.DiskFileName = Server.MapPath("..\\temporales\\RepIng" + fecHora + ".pdf");

            crExportOptions = rep.ExportOptions;
            {
                crExportOptions.ExportDestinationType = ExportDestinationType.DiskFile;
                crExportOptions.ExportFormatType = ExportFormatType.PortableDocFormat;
                crExportOptions.ExportDestinationOptions = crDestination;
                crExportOptions.ExportFormatOptions = tipo;
            }
            try
            {
                rep.Export();
                rep.Dispose();
                rep.Close();
            }
            catch (Exception ex)
            {
                rep.Dispose();
                rep.Close();
            }
            RadPdfViewer1.PdfjsProcessingSettings.File = "../temporales/RepIng" + fecHora + ".pdf";
        }


        protected void btnReporte_Click(object sender, EventArgs e)
        {

            reporteIngresos();
        }

        protected void ImageButton1_Click(object sender, ImageClickEventArgs e)
        {

        }
    }
}
