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
    /// Handler HTTP que genera el Excel de Compras.
    /// Este handler solo transforma la salida del Excel; no modifica la lógica
    /// de registro, cálculo ni persistencia de compras.
    /// </summary>
    public class ExportComprasExcel : IHttpHandler, IRequiresSessionState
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
            if (string.IsNullOrEmpty(idMovimiento) || !System.Text.RegularExpressions.Regex.IsMatch(idMovimiento, @"^\d+$"))
            {
                context.Response.StatusCode = 400;
                context.Response.Write("Parámetro idMov inválido");
                return;
            }

            string connStr = ConfigurationManager.ConnectionStrings["DB_9AE444_facturacionAvConnectionString"].ConnectionString;

            using (var excel = new ExcelPackage())
            {
                string qFac =
                    "SELECT c.identificacionComprador, c.serie, c.numFactura, " +
                    "CONVERT(varchar, c.fechaEmision, 103) AS fechaEmision, " +
                    "c.ruc, c.razonSocial, c.concepto, c.casilla, c.tarifa, c.base, c.valorAlIva " +
                    "FROM gtCompras c " +
                    "WHERE c.idMovimiento = @idMov AND c.estado = 'true' AND c.tipo = 'IVA' " +
                    "ORDER BY c.numDocumento";

                DataTable dtFacOrigen = ExecuteQuery(connStr, qFac, idMovimiento);
                DataTable dtFac = CrearComprasExport(dtFacOrigen);
                AgregarHoja(excel, "Compras", dtFac);

                string qNC =
                    "SELECT nc.serie, nc.numNotaCred, CONVERT(varchar, nc.fechaEmision, 103) AS fechaEmision, " +
                    "nc.ruc, nc.razonSocial, nc.concepto, nc.casilla, nc.tarifa, nc.base, nc.valorIva, " +
                    "nc.numFactura, nc.serieFac " +
                    "FROM gtNotasCreditoCompras nc " +
                    "WHERE nc.idMovimiento = @idMov AND nc.estado = 'true' " +
                    "ORDER BY nc.numDocumento";

                DataTable dtNCOrigen = ExecuteQuery(connStr, qNC, idMovimiento);
                DataTable dtNC = CrearNotasCreditoExport(dtNCOrigen);
                AgregarHoja(excel, "Notas de Credito", dtNC);

                string fileName = "Compras_" + idMovimiento + "_" + DateTime.Now.ToString("yyyyMMdd_HHmmss") + ".xlsx";

                context.Response.Clear();
                context.Response.ContentType = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";
                context.Response.AddHeader("content-disposition", "attachment; filename=" + fileName);
                context.Response.BinaryWrite(excel.GetAsByteArray());
                context.Response.Flush();
                context.Response.End();
            }
        }

        private DataTable CrearComprasExport(DataTable origen)
        {
            DataTable destino = new DataTable();
            AgregarColumna(destino, "identificacionComprador", origen, "identificacionComprador");
            destino.Columns.Add("numFactura", typeof(string));
            AgregarColumna(destino, "fechaEmision", origen, "fechaEmision");
            AgregarColumna(destino, "ruc", origen, "ruc");
            AgregarColumna(destino, "razonSocial", origen, "razonSocial");
            AgregarColumna(destino, "concepto", origen, "concepto");
            AgregarColumna(destino, "casilla", origen, "casilla");
            AgregarColumna(destino, "tarifa", origen, "tarifa");
            AgregarColumna(destino, "base", origen, "base");
            AgregarColumna(destino, "valorAlIva", origen, "valorAlIva");

            foreach (DataRow fila in origen.Rows)
            {
                DataRow nueva = destino.NewRow();
                Copiar(nueva, fila, "identificacionComprador");
                nueva["numFactura"] = FormatearDocumento(fila["serie"], fila["numFactura"]);
                Copiar(nueva, fila, "fechaEmision");
                Copiar(nueva, fila, "ruc");
                Copiar(nueva, fila, "razonSocial");
                Copiar(nueva, fila, "concepto");
                Copiar(nueva, fila, "casilla");
                Copiar(nueva, fila, "tarifa");
                Copiar(nueva, fila, "base");
                Copiar(nueva, fila, "valorAlIva");
                destino.Rows.Add(nueva);
            }

            return destino;
        }

        private DataTable CrearNotasCreditoExport(DataTable origen)
        {
            DataTable destino = new DataTable();
            destino.Columns.Add("numNotaCred", typeof(string));
            AgregarColumna(destino, "fechaEmision", origen, "fechaEmision");
            AgregarColumna(destino, "ruc", origen, "ruc");
            AgregarColumna(destino, "razonSocial", origen, "razonSocial");
            AgregarColumna(destino, "concepto", origen, "concepto");
            AgregarColumna(destino, "casilla", origen, "casilla");
            AgregarColumna(destino, "tarifa", origen, "tarifa");
            AgregarColumna(destino, "base", origen, "base");
            AgregarColumna(destino, "valorIva", origen, "valorIva");
            destino.Columns.Add("numFactura", typeof(string));

            foreach (DataRow fila in origen.Rows)
            {
                DataRow nueva = destino.NewRow();
                nueva["numNotaCred"] = FormatearDocumento(fila["serie"], fila["numNotaCred"]);
                Copiar(nueva, fila, "fechaEmision");
                Copiar(nueva, fila, "ruc");
                Copiar(nueva, fila, "razonSocial");
                Copiar(nueva, fila, "concepto");
                Copiar(nueva, fila, "casilla");
                Copiar(nueva, fila, "tarifa");
                Copiar(nueva, fila, "base");
                Copiar(nueva, fila, "valorIva");
                nueva["numFactura"] = FormatearDocumento(fila["serieFac"], fila["numFactura"]);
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
