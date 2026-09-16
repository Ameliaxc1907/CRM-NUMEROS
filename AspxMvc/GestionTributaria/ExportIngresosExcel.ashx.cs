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
    /// Este handler solo transforma la salida del Excel; no modifica la lógica
    /// de registro, cálculo ni persistencia de ventas/compras.
    /// </summary>
    public class ExportIngresosExcel : IHttpHandler, IRequiresSessionState
    {
        public bool IsReusable => false;

        public void ProcessRequest(HttpContext context)
        {
            if (context.Session["userName"] == null)
            {
                context.Response.StatusCode = 401;
                context.Response.Write("Sesión no válida");
                return;
            }

            string idMovimiento = context.Request.QueryString["idMov"];
            if (string.IsNullOrEmpty(idMovimiento))
            {
                context.Response.StatusCode = 400;
                context.Response.Write("Parámetro idMov requerido");
                return;
            }

            if (!System.Text.RegularExpressions.Regex.IsMatch(idMovimiento, @"^\d+$"))
            {
                context.Response.StatusCode = 400;
                context.Response.Write("Parámetro idMov inválido");
                return;
            }

            string connStr = ConfigurationManager.ConnectionStrings["DB_9AE444_facturacionAvConnectionString"].ConnectionString;

            using (var excel = new ExcelPackage())
            {
                string qFac =
                    "SELECT CONVERT(varchar, i.fechaEmision, 103) AS fechaEmision, " +
                    "i.serie, i.numFactura, i.ruc, i.razonSocial, i.concepto, i.base, i.tarifa, " +
                    "i.valorAlIva, i.casilla, i.tipoFacturacion, i.ventasCredIva, " +
                    "(SELECT TOP 1 a.descripcion FROM GTACTIVIDADESPARAM a " +
                    " WHERE a.idActividad = i.tipoFacturacion AND (a.tipo = 'I' OR a.tipo = 'T') ORDER BY a.sec) AS actividadAplicada " +
                    "FROM gtingresos i " +
                    "WHERE i.idMovimiento = @idMov AND i.estado = 'true' AND i.tipo = 'IVA' " +
                    "ORDER BY i.numDocumento";

                DataTable dtFacOrigen = ExecuteQuery(connStr, qFac, idMovimiento);
                DataTable dtFac = CrearFacturasExport(dtFacOrigen);
                AgregarHoja(excel, "Facturas", dtFac);

                string qNC =
                    "SELECT nc.serie, nc.numNotaCred, CONVERT(varchar, nc.fechaEmision, 103) AS fechaEmision, " +
                    "nc.ruc, nc.razonSocial, nc.concepto, nc.casilla, nc.tarifa, nc.base, nc.valorIva, " +
                    "nc.numFactura, nc.serieFac " +
                    "FROM gtNotasCredito nc " +
                    "WHERE nc.idMovimiento = @idMov AND nc.estado = 'true' " +
                    "ORDER BY nc.numDocumento";

                DataTable dtNCOrigen = ExecuteQuery(connStr, qNC, idMovimiento);
                DataTable dtNC = CrearNotasCreditoExport(dtNCOrigen);
                AgregarHoja(excel, "Notas de Credito", dtNC);

                string qRet =
                    "SELECT r.serie, r.numComprobRetencion, r.numFactura, " +
                    "CONVERT(varchar, r.fechaEmision, 103) AS fechaEmision, " +
                    "r.ruc, r.razonSocial, r.baseRet, r.porRete, r.valorRetRenta, " +
                    "r.baseIva, r.porRetIva, r.valorRetIva, r.numAutorizacion, r.serieFac " +
                    "FROM gtingresoRete r " +
                    "WHERE r.idMovimiento = @idMov AND r.estado = 'true' AND r.tipo = 'IVA' " +
                    "ORDER BY r.numDocumento";

                DataTable dtRetOrigen = ExecuteQuery(connStr, qRet, idMovimiento);
                DataTable dtRet = CrearRetencionesExport(dtRetOrigen);
                AgregarHoja(excel, "Retenciones", dtRet);

                string fileName = "Ingresos_" + idMovimiento + "_" + DateTime.Now.ToString("yyyyMMdd_HHmmss") + ".xlsx";

                context.Response.Clear();
                context.Response.ContentType = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";
                context.Response.AddHeader("content-disposition", "attachment; filename=" + fileName);
                context.Response.BinaryWrite(excel.GetAsByteArray());
                context.Response.Flush();
                context.Response.End();
            }
        }

        private DataTable CrearFacturasExport(DataTable origen)
        {
            DataTable destino = new DataTable();
            AgregarColumna(destino, "fechaEmision", origen, "fechaEmision");
            destino.Columns.Add("numFactura", typeof(string));
            AgregarColumna(destino, "ruc", origen, "ruc");
            AgregarColumna(destino, "razonSocial", origen, "razonSocial");
            AgregarColumna(destino, "concepto", origen, "concepto");
            AgregarColumna(destino, "base", origen, "base");
            AgregarColumna(destino, "tarifa", origen, "tarifa");
            AgregarColumna(destino, "valorAlIva", origen, "valorAlIva");
            AgregarColumna(destino, "casilla", origen, "casilla");
            destino.Columns.Add("Actividad aplicada", typeof(string));
            destino.Columns.Add("ventas a credito", typeof(string));

            foreach (DataRow fila in origen.Rows)
            {
                DataRow nueva = destino.NewRow();
                Copiar(nueva, fila, "fechaEmision");
                nueva["numFactura"] = FormatearDocumento(fila["serie"], fila["numFactura"]);
                Copiar(nueva, fila, "ruc");
                Copiar(nueva, fila, "razonSocial");
                Copiar(nueva, fila, "concepto");
                Copiar(nueva, fila, "base");
                Copiar(nueva, fila, "tarifa");
                Copiar(nueva, fila, "valorAlIva");
                Copiar(nueva, fila, "casilla");
                nueva["Actividad aplicada"] = ValorTexto(fila["actividadAplicada"]);
                nueva["ventas a credito"] = TieneValorCredito(fila["ventasCredIva"]) ? "SI" : "NO";
                destino.Rows.Add(nueva);
            }

            return destino;
        }

        private DataTable CrearNotasCreditoExport(DataTable origen)
        {
            DataTable destino = new DataTable();
            destino.Columns.Add("numfactura", typeof(string));
            destino.Columns.Add("numNotaCred", typeof(string));
            AgregarColumna(destino, "fechaEmision", origen, "fechaEmision");
            AgregarColumna(destino, "ruc", origen, "ruc");
            AgregarColumna(destino, "razonSocial", origen, "razonSocial");
            AgregarColumna(destino, "concepto", origen, "concepto");
            AgregarColumna(destino, "casilla", origen, "casilla");
            AgregarColumna(destino, "tarifa", origen, "tarifa");
            AgregarColumna(destino, "base", origen, "base");
            AgregarColumna(destino, "valorIva", origen, "valorIva");

            foreach (DataRow fila in origen.Rows)
            {
                DataRow nueva = destino.NewRow();
                nueva["numfactura"] = FormatearDocumento(fila["serieFac"], fila["numFactura"]);
                nueva["numNotaCred"] = FormatearDocumento(fila["serie"], fila["numNotaCred"]);
                Copiar(nueva, fila, "fechaEmision");
                Copiar(nueva, fila, "ruc");
                Copiar(nueva, fila, "razonSocial");
                Copiar(nueva, fila, "concepto");
                Copiar(nueva, fila, "casilla");
                Copiar(nueva, fila, "tarifa");
                Copiar(nueva, fila, "base");
                Copiar(nueva, fila, "valorIva");
                destino.Rows.Add(nueva);
            }

            return destino;
        }

        private DataTable CrearRetencionesExport(DataTable origen)
        {
            DataTable destino = new DataTable();
            destino.Columns.Add("numFactura", typeof(string));
            destino.Columns.Add("numComprobRetencion", typeof(string));
            AgregarColumna(destino, "numAutorizacion", origen, "numAutorizacion");
            AgregarColumna(destino, "fechaEmision", origen, "fechaEmision");
            AgregarColumna(destino, "ruc", origen, "ruc");
            AgregarColumna(destino, "razonSocial", origen, "razonSocial");
            AgregarColumna(destino, "baseRet", origen, "baseRet");
            AgregarColumna(destino, "porRete", origen, "porRete");
            AgregarColumna(destino, "valorRetRenta", origen, "valorRetRenta");
            AgregarColumna(destino, "baseIva", origen, "baseIva");
            AgregarColumna(destino, "porRetIva", origen, "porRetIva");
            AgregarColumna(destino, "valorRetIva", origen, "valorRetIva");

            foreach (DataRow fila in origen.Rows)
            {
                DataRow nueva = destino.NewRow();
                nueva["numFactura"] = FormatearDocumento(fila["serieFac"], fila["numFactura"]);
                nueva["numComprobRetencion"] = FormatearDocumento(fila["serie"], fila["numComprobRetencion"]);
                Copiar(nueva, fila, "numAutorizacion");
                Copiar(nueva, fila, "fechaEmision");
                Copiar(nueva, fila, "ruc");
                Copiar(nueva, fila, "razonSocial");
                Copiar(nueva, fila, "baseRet");
                Copiar(nueva, fila, "porRete");
                Copiar(nueva, fila, "valorRetRenta");
                Copiar(nueva, fila, "baseIva");
                Copiar(nueva, fila, "porRetIva");
                Copiar(nueva, fila, "valorRetIva");
                destino.Rows.Add(nueva);
            }

            return destino;
        }

        private void AgregarHoja(ExcelPackage excel, string nombre, DataTable datos)
        {
            var ws = excel.Workbook.Worksheets.Add(nombre);
            ws.Cells["A1"].LoadFromDataTable(datos, true);
            if (ws.Dimension != null)
            {
                ws.Cells[ws.Dimension.Address].AutoFitColumns();
            }
        }

        private void AgregarColumna(DataTable destino, string nombreDestino, DataTable origen, string nombreOrigen)
        {
            Type tipo = origen.Columns.Contains(nombreOrigen)
                ? origen.Columns[nombreOrigen].DataType
                : typeof(string);

            destino.Columns.Add(nombreDestino, tipo);
        }

        private void Copiar(DataRow destino, DataRow origen, string columna)
        {
            if (origen.Table.Columns.Contains(columna))
            {
                destino[columna] = origen[columna];
            }
        }

        private bool TieneValorCredito(object valor)
        {
            if (valor == null || valor == DBNull.Value)
            {
                return false;
            }

            decimal numero;
            return decimal.TryParse(Convert.ToString(valor), out numero) && numero > 0;
        }

        private string FormatearDocumento(object serieObj, object numeroObj)
        {
            string serie = ValorTexto(serieObj).Replace("-", "").Replace(" ", "");
            string numero = ValorTexto(numeroObj).Trim();

            if (string.IsNullOrEmpty(numero))
            {
                return string.Empty;
            }

            if (numero.IndexOf('-') >= 0)
            {
                return numero;
            }

            string numeroLimpio = numero.Replace(" ", "");
            long numeroNumerico;
            if (long.TryParse(numeroLimpio, out numeroNumerico) && numeroLimpio.Length < 9)
            {
                numeroLimpio = numeroLimpio.PadLeft(9, '0');
            }

            if (string.IsNullOrEmpty(serie))
            {
                return numeroLimpio;
            }

            string serieFormateada = serie;
            if (serie.Length >= 6)
            {
                serieFormateada = serie.Substring(0, 3) + "-" + serie.Substring(3, 3);
            }

            return serieFormateada + "-" + numeroLimpio;
        }

        private string ValorTexto(object valor)
        {
            return valor == null || valor == DBNull.Value ? string.Empty : Convert.ToString(valor).Trim();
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
