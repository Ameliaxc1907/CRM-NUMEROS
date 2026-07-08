using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Web;
using System.Web.UI;
using System.Web.UI.WebControls;
using CrystalDecisions.CrystalReports.Engine;
using CrystalDecisions.Shared;
namespace AspxMvc.GestionTributaria
{
    public partial class gtReporteEgresos : System.Web.UI.Page
    {
        protected void Page_Load(object sender, EventArgs e)
        {
            if (Session["userName"] == null)
                Response.Redirect("~/PaginasUsuarios/IngresoSistema.aspx");
            if (Page.IsPostBack == false)
            {

                
                if (Request.QueryString["tipo"] == "cliente")
                {
                    if (Session["idCliente"] is null || Session["idCliente"].ToString() == "")
                    {
                        Response.Redirect("Inicio.aspx");
                        return;
                    }
                    int idCli = int.Parse(Session["idCliente"].ToString());
                    txtCliente.Enabled = false;
                    using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
                    {
                        txtCliente.Text = db.CLIENTES.Single(a => a.codCliente == idCli).nombreRazonSocial;
                        txtEmail.Text = db.CLIENTES.Single(a => a.codCliente == idCli).correo;
                    }

                }
            }
        }
        void reporteIngresos()
        {
            ReportDocument rep = new ReportDocument();
            string consulta;
            DataSet ds;
            Clases.sqlMetodos sql = new Clases.sqlMetodos();
            string condicion = "";
            condicion = " where GTCOMPRAS.sec > 0 and GTCOMPRAS.estado = 'true' ";
            if (Request.QueryString["tipo"] == "cliente")
            {
                condicion += " and codcliente = " + Session["idCliente"].ToString() + "";

            }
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
                DateTime has = Convert.ToDateTime(txtHasta.SelectedDate);
                string hasta = has.ToString("yyyyMMdd");
                condicion += " and fechaEmision <= '" + hasta + "'";

            }

            if (txtCliente.Text.Trim() != "")
                condicion += " and nombreRazonSocial like '%" + txtCliente.Text + "%'";

            //using (Datasets.DsFacturas ds = new Datasets.DsFacturas())
            //{
            consulta = " SELECT        CLIENTES.nombreRazonSocial, GTINICIAL.desdeMes, GTCOMPRAS.fechaEmision, GTCOMPRAS.serie, GTCOMPRAS.numFactura, GTCOMPRAS.razonSocial, GTACTIVIDADESPARAM.descripcion, ";
            consulta += "  GTCOMPRAS.concepto, GTCOMPRAS.base, isnull(valorAlIva,0) as ivaBase, ventasCredIva, valorIva, GTCOMPRAS.casilla";
            consulta += " FROM            GTINICIAL INNER JOIN";
            consulta += " GTCOMPRAS ON GTINICIAL.sec = GTCOMPRAS.idMovimiento INNER JOIN";
            consulta += " CLIENTES ON GTCOMPRAS.idCliente = CLIENTES.codCliente INNER JOIN";
            consulta += " GTACTIVIDADESPARAM ON GTCOMPRAS.tipoFacturacion = GTACTIVIDADESPARAM.idActividad";
            consulta += " " + condicion + " ORDER BY  GTCOMPRAS.fechaEmision";
            ds = sql.EjecutarConsulta(consulta, null);

            //ds.DataTable1.Load(new DataTable1TableAdapter().GetData(codFac).CreateDataReader());

            rep = new ReportDocument();

            rep.Load(Server.MapPath(@"..\Reportes\gtRepEgresos.rpt"));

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
            lblUrl.Text = "..\\temporales\\RepIng" + fecHora + ".pdf";
        }


        protected void btnReporte_Click(object sender, EventArgs e)
        {

            reporteIngresos();
        }

        protected void ImageButton1_Click(object sender, ImageClickEventArgs e)
        {

        }

        protected void brnEmail_Click(object sender, EventArgs e)
        {
            try
            {
                string mensaje;
                mensaje = "Estimado(a) cliente,</br>";
                mensaje += txtCliente.Text + "</br>";
                mensaje += "Gracias por preferirnos, adjunto encontrará su reporte de Egresos desde: " + txtDesde.SelectedDate + ", hasta: " + txtHasta.SelectedDate + " en formato PDF</br>";
                mensaje += "Saludos Cordiales.</br></br>";
                mensaje += "Números Asesores";
                Clases.EnvioEmail email = new Clases.EnvioEmail();
                email.EnviarMailReportes(txtEmail.Text, "", "Reporte Egresos Números Asesores", mensaje, Server.MapPath(lblUrl.Text));

            }
            catch (Exception ex)
            {

            }
        }
    }
}