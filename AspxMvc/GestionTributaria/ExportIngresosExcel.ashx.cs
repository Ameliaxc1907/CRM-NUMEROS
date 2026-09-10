using System;
using System.Data;
using System.Web;
using System.Web.SessionState;
using System.Configuration;
using System.Data.SqlClient;
using OfficeOpenXml;

namespace AspxMvc.GestionTributaria
{
    /// <summary>
    /// Handler HTTP que genera el Excel de Ingresos sin postback.
    /// Se invoca via window.open() desde el cliente, asÃ­ Telerik
    /// nunca intercepta la solicitud y no aparece el "pensador".
    /// </summary>
    public class ExportIngresosExcel : IHttpHandler, IRequiresSessionState
    {
        public bool IsReusable => false;

        public void ProcessRequest(HttpContext context)
        {
            // Validar sesiÃ³n
            if (context.Session["userName"] == null)
            {
                context.Response.StatusCode = 401;
                context.Response.Write("SesiÃ³n no vÃ¡lida");
                return;
            }

            string idMovimiento = context.Request.QueryString["idMov"];
            if (string.IsNullOrEmpty(idMovimiento))
            {
                context.Response.StatusCode = 400;
                context.Response.Write("ParÃ¡metro idMov requerido");
                return;
            }

            // Sanitizar: solo dÃ­gitos
            if (!System.Text.RegularExpressions.Regex.IsMatch(idMovimiento, @"^\d+$"))
            {
                context.Response.StatusCode = 400;
                context.Response.Write("ParÃ¡metro idMov invÃ¡lido");
                return;
            }

            string connStr = ConfigurationManager.ConnectionStrings["DB_9AE444_facturacionAvConnectionString"].ConnectionString;

            using (var excel = new ExcelPackage())
            {
                // 1. Facturas
                string qFac = "SELECT sec, idMovimiento, idServicio, idCliente, tipoFacturacion, " +
                    "serie, numFactura, CONVERT(varchar,fechaEmision,103) as fechaEmision, ruc, razonSocial, " +
                    "concepto, casilla, tarifa, base, valorAlIva, ventasCredIva, valorIva, anulados, ivaDevuelto, " +
                    "numDocumento FROM gtingresos WHERE idMovimiento = @idMov AND estado = 'true' AND tipo = 'IVA' ORDER BY numDocumento";
                DataTable dtFac = ExecuteQuery(connStr, qFac, idMovimiento);
                if (dtFac != null)
                {
                    var ws = excel.Workbook.Worksheets.Add("Facturas");
                    ws.Cells["A1"].LoadFromDataTable(dtFac, true);
                    ws.Cells[ws.Dimension.Address].AutoFitColumns();
                }

                // 2. Notas de CrÃ©dito
                string qNC = "SELECT sec, idMovimiento, idServicio, idCliente, tipoFacturacion, " +
                    "serie, numNotaCred, CONVERT(varchar,fechaEmision,103) as fechaEmision, ruc, razonSocial, " +
                    "concepto, casilla, tarifa, base, valorIva, numDocumento, numfactura, serieFac " +
                    "FROM gtNotasCredito WHERE idMovimiento = @idMov AND estado = 'true' ORDER BY numDocumento";
                DataTable dtNC = ExecuteQuery(connStr, qNC, idMovimiento);
                if (dtNC != null)
                {
                    var ws = excel.Workbook.Worksheets.Add("Notas de Credito");
                    ws.Cells["A1"].LoadFromDataTable(dtNC, true);
                    ws.Cells[ws.Dimension.Address].AutoFitColumns();
                }

                // 3. Retenciones
                string qRet = "SELECT sec, idMovimiento, idServicio, idCliente, " +
                    "serie, numComprobRetencion, numFactura, CONVERT(varchar,fechaEmision,103) as fechaEmision, " +
                    "ruc, razonSocial, baseRet, porRete, valorRetRenta, baseIva, porRetIva, valorRetIva, " +
                    "tipoIngresoAsociado, numAutorizacion, serieFac " +
                    "FROM gtingresoRete WHERE idMovimiento = @idMov AND estado = 'true' AND tipo = 'IVA' ORDER BY numDocumento";
                DataTable dtRet = ExecuteQuery(connStr, qRet, idMovimiento);
                if (dtRet != null)
                {
                    var ws = excel.Workbook.Worksheets.Add("Retenciones");
                    ws.Cells["A1"].LoadFromDataTable(dtRet, true);
                    ws.Cells[ws.Dimension.Address].AutoFitColumns();
                }

                string fileName = "Ingresos_" + idMovimiento + "_" + DateTime.Now.ToString("yyyyMMdd_HHmmss") + ".xlsx";

                context.Response.Clear();
                context.Response.ContentType = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";
                context.Response.AddHeader("content-disposition", "attachment; filename=" + fileName);
                context.Response.BinaryWrite(excel.GetAsByteArray());
                context.Response.Flush();
                context.Response.End();
            }
        }

        private DataTable ExecuteQuery(string connStr, string sql, string idMovimiento)
        {
            using (var conn = new SqlConnection(connStr))
            using (var cmd = new SqlCommand(sql, conn))
            {
                cmd.Parameters.AddWithValue("@idMov", int.Parse(idMovimiento));
                using (var da = new SqlDataAdapter(cmd))
                {
                    DataTable dt = new DataTable();
                    da.Fill(dt);
                    return dt;
                }
            }
        }
    }
}
