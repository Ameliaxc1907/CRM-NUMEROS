using System.Linq;
using System;
using System.Data;
using System.Web;
using System.Web.SessionState;
using System.Configuration;
using System.Data.SqlClient;
using OfficeOpenXml;
using System.Collections.Generic;
using AspxMvc.Clases;

namespace AspxMvc.GestionTributaria
{
    public class ImportIngresosExcel : IHttpHandler, IRequiresSessionState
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

            try
            {
                if (context.Request.Files.Count == 0)
                {
                    context.Response.StatusCode = 400;
                    context.Response.Write("No se subió ningún archivo");
                    return;
                }

                HttpPostedFile file = context.Request.Files[0];
                if (file == null || file.ContentLength == 0)
                {
                    context.Response.StatusCode = 400;
                    context.Response.Write("Archivo vacío");
                    return;
                }

                string idMovStr = context.Request.QueryString["idMov"];
                if (string.IsNullOrEmpty(idMovStr) || !int.TryParse(idMovStr, out int idMov) || idMov <= 0)
                {
                    context.Response.StatusCode = 400;
                    context.Response.Write("ID de movimiento inválido");
                    return;
                }

                int idServicio = context.Session["idServicio"] != null ? Convert.ToInt32(context.Session["idServicio"]) : 0;
                int idCliente = context.Session["idCliente"] != null ? Convert.ToInt32(context.Session["idCliente"]) : 0;
                int idUser = context.Session["userId"] != null ? Convert.ToInt32(context.Session["userId"]) : 0;

                string connStr = ConfigurationManager.ConnectionStrings["DB_9AE444_facturacionAvConnectionString"].ConnectionString;

                using (var stream = file.InputStream)
                using (var excel = new ExcelPackage(stream))
                {
                    using (var conn = new SqlConnection(connStr))
                    {
                        conn.Open();

                        // 1. Facturas
                        var wsFac = excel.Workbook.Worksheets["Facturas"];
                        if (wsFac != null)
                        {
                            ImportTable(conn, wsFac, "gtingresos",
                                new[] { "tipoFacturacion", "serie", "numFactura", "fechaEmision", "ruc", "razonSocial", "concepto", "casilla", "tarifa", "base", "valorAlIva", "ventasCredIva", "valorIva" },
                                idMov, idServicio, idCliente, idUser, "numFactura");
                        }

                        // 2. Notas de Crédito
                        var wsNC = excel.Workbook.Worksheets.FirstOrDefault(w => w.Name.StartsWith("Notas de Cr"));
                        if (wsNC != null)
                        {
                            ImportTable(conn, wsNC, "gtNotasCredito",
                                new[] { "tipoFacturacion", "serie", "numNotaCred", "fechaEmision", "ruc", "razonSocial", "concepto", "casilla", "tarifa", "base", "valorIva", "numFactura", "serieFac" },
                                idMov, idServicio, idCliente, idUser, "numNotaCred");
                        }

                        // 3. Retenciones
                        var wsRet = excel.Workbook.Worksheets["Retenciones"];
                        if (wsRet != null)
                        {
                            ImportTable(conn, wsRet, "gtingresoRete",
                                new[] { "serie", "numComprobRetencion", "numFactura", "fechaEmision", "ruc", "razonSocial", "baseRet", "porRete", "valorRetRenta", "baseIva", "porRetIva", "valorRetIva", "tipoIngresoAsociado", "numAutorizacion", "serieFac" },
                                idMov, idServicio, idCliente, idUser, "numComprobRetencion");
                        }
                    }
                }

                context.Response.ContentType = "text/plain";
                context.Response.Write("Importación completada correctamente");
            }
            catch (Exception ex)
            {
                context.Response.StatusCode = 500;
                context.Response.Write("Error: " + ex.Message);
            }
        }

        private string PadNum(string num)
        {
            if (string.IsNullOrEmpty(num)) return "000000000";
            num = num.Trim();
            if (num.Length < 9)
            {
                return num.PadLeft(9, '0');
            }
            return num;
        }

        private void ImportTable(SqlConnection conn, ExcelWorksheet ws, string tableName, string[] importColumns, int idMovimiento, int idServicio, int idCliente, int idUser, string keyColumn)
        {
            int rowCount = ws.Dimension.Rows;
            int importados = 0;
            int colCount = ws.Dimension.Columns;

            var headers = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            for (int col = 1; col <= colCount; col++)
            {
                string header = ws.Cells[1, col].Text.Trim();
                if (!string.IsNullOrEmpty(header)) headers[header] = col;
            }

            if (!headers.ContainsKey(keyColumn)) return;

            for (int row = 2; row <= rowCount; row++)
            {
                string serieVal = "";
                string numKeyVal = ws.Cells[row, headers[keyColumn]].Text.Trim();
                try
                {
                    serieVal = numKeyVal.Substring(0, 7).Replace("-", "");
                    numKeyVal = numKeyVal.Substring(8, 9);
                }
                catch
                {

                }

                if (string.IsNullOrEmpty(numKeyVal)) continue;

                // Formatear numFactura a 9 dgitos (como en Ingresos.aspx.cs numFac())
                numKeyVal = PadNum(numKeyVal);



                if (headers.ContainsKey("serie"))
                {
                    serieVal = ws.Cells[row, headers["serie"]].Text.Trim();
                }

                string rucVal = "";
                if (headers.ContainsKey("ruc"))
                {
                    rucVal = ws.Cells[row, headers["ruc"]].Text.Trim();
                }
                string tarifa = "";
                if (headers.ContainsKey("tarifa"))
                {
                    tarifa = ws.Cells[row, headers["tarifa"]].Text.Trim();
                }
                // Validacin Antiduplicados (serie + numDoc + ruc + idMovimiento)
                bool exists = false;
                string qCheck = $"SELECT COUNT(*) FROM {tableName} WHERE {keyColumn} = @key AND serie = @serie AND ruc = @ruc AND idMovimiento = @idMov and estado ='true' AND tarifa = @tarifa";

                string porRete = "";
                string porRetIva = "";
                if (tableName == "gtingresoRete")
                {

                    if (headers.ContainsKey("porRete"))
                    {
                        porRete = ws.Cells[row, headers["porRete"]].Text.Trim();
                    }

                    if (headers.ContainsKey("porRetIva"))
                    {
                        porRetIva = ws.Cells[row, headers["porRetIva"]].Text.Trim();
                    }
                    qCheck = $"SELECT COUNT(*) FROM {tableName} WHERE {keyColumn} = @key AND serie = @serie AND idMovimiento = @idMov and estado ='true' and (porRete = @porRete OR porRetIva = @porRetIva)"; // Retenciones a veces no asocian ruc como primary check
                }

                using (var checkCmd = new SqlCommand(qCheck, conn))
                {
                    checkCmd.Parameters.AddWithValue("@key", numKeyVal);
                    checkCmd.Parameters.AddWithValue("@serie", serieVal);
                    checkCmd.Parameters.AddWithValue("@ruc", rucVal);
                    checkCmd.Parameters.AddWithValue("@tarifa", tarifa);
                    checkCmd.Parameters.AddWithValue("@idMov", idMovimiento);
                    if (tableName == "gtingresoRete")
                    {
                        checkCmd.Parameters.AddWithValue("@porRete", porRete);
                        checkCmd.Parameters.AddWithValue("@porRetIva", porRetIva);
                    }
                    int count = Convert.ToInt32(checkCmd.ExecuteScalar());
                    if (count > 0) exists = true;
                }

                if (exists) continue; // Si existe, lo saltamos limpiamente

                var colNames = new List<string>();
                var paramNames = new List<string>();
                var cmd = new SqlCommand();
                cmd.Connection = conn;

                colNames.Add("idMovimiento"); paramNames.Add("@idMovimiento"); cmd.Parameters.AddWithValue("@idMovimiento", idMovimiento);
                colNames.Add("idServicio"); paramNames.Add("@idServicio"); cmd.Parameters.AddWithValue("@idServicio", idServicio);
                colNames.Add("idCliente"); paramNames.Add("@idCliente"); cmd.Parameters.AddWithValue("@idCliente", idCliente);

                // idUserIngreso
                if (tableName == "gtingresos" || tableName == "gtNotasCredito" || tableName == "gtingresoRete")
                {
                    colNames.Add("idUserIngreso"); paramNames.Add("@idUserIngreso"); cmd.Parameters.AddWithValue("@idUserIngreso", idUser);
                }

                colNames.Add("estado"); paramNames.Add("@estado"); cmd.Parameters.AddWithValue("@estado", true);

                if (tableName == "gtingresos")
                {
                    colNames.Add("tipo"); paramNames.Add("@tipo"); cmd.Parameters.AddWithValue("@tipo", "IVA");
                    colNames.Add("anulados"); paramNames.Add("@anulados"); cmd.Parameters.AddWithValue("@anulados", false);
                }
                string serieFacRet = "";
                string numFacRet = "";
                if (tableName == "gtingresoRete")
                {
                    numFacRet = ws.Cells[row, headers["numFactura"]].Text.Trim();
                    serieFacRet = numKeyVal.Substring(0, 7).Replace("-", "");
                    numFacRet = numFacRet.Substring(8, 9);
                    colNames.Add("tipo"); paramNames.Add("@tipo"); cmd.Parameters.AddWithValue("@tipo", "IVA");
                }

                int numDoc = 0;
                if (int.TryParse(numKeyVal, out int parsedNum)) numDoc = parsedNum;
                colNames.Add("numDocumento"); paramNames.Add("@numDocumento"); cmd.Parameters.AddWithValue("@numDocumento", numDoc);


                //ammentar los otros documentos Actividad Aplicada
                string tipoFac = "";
                if (headers.ContainsKey("Actividad aplicada"))
                {
                    try
                    {
                        sqlMetodos sql = new sqlMetodos();
                        tipoFac = ws.Cells[row, headers["Actividad aplicada"]].Text.Trim();
                        string consulta = "SELECT idTipoIngresoAsociado, descripcion, estado FROM GTTIPOINGRESOASOCIADOPARAM where descripcion = '" + tipoFac + "'";

                        tipoFac = sql.EjecutarConsulta(consulta, null).Tables[0].Rows[0][0].ToString();
                        //colNames.Add(colName); paramNames.Add("@" + colName);
                        //cmd.Parameters.AddWithValue("@" + colName, tipoFac);
                    }
                    catch
                    {

                    }
                }

                foreach (string colName in importColumns)
                {
                    if (colName == "tipoFacturacion")
                    {
                        colNames.Add(colName); paramNames.Add("@" + colName);
                        cmd.Parameters.AddWithValue("@" + colName, tipoFac);
                        continue;
                    }
                    if (tableName == "gtingresoRete")
                    {
                        if (colName == "numFactura")
                    {
                        colNames.Add(colName); paramNames.Add("@" + colName);
                        cmd.Parameters.AddWithValue("@" + colName, numFacRet);
                            continue;
                        }
                    }
                    if (headers.TryGetValue(colName, out int colIdx))
                    {
                        string val = ws.Cells[row, colIdx].Text;

                        if (colName.Equals(keyColumn, StringComparison.OrdinalIgnoreCase))
                        {
                            val = numKeyVal; // El valor formateado a 9 digitos
                        }

                        if (string.IsNullOrWhiteSpace(val))
                        {
                            if (colName.ToLower() == "concepto")
                            {
                                colNames.Add(colName); paramNames.Add("@" + colName);
                                cmd.Parameters.AddWithValue("@" + colName, "Sin registros");
                            }
                        }
                      
                        else
                        {

                            colNames.Add(colName); paramNames.Add("@" + colName);

                            if (colName.ToLower() == "fechaemision")
                            {
                                if (DateTime.TryParseExact(val, "dd/MM/yyyy", null, System.Globalization.DateTimeStyles.None, out DateTime dt))
                                    cmd.Parameters.AddWithValue("@" + colName, dt);
                                else if (DateTime.TryParse(val, out DateTime dt2))
                                    cmd.Parameters.AddWithValue("@" + colName, dt2);
                                else
                                    cmd.Parameters.AddWithValue("@" + colName, DBNull.Value);
                            }
                            else if (colName.ToLower() == "ventascrediva" || colName.ToLower() == "anulados")
                            {
                                bool bVal = val == "1" || val.ToLower() == "true" || val.ToLower() == "verdadero";
                                cmd.Parameters.AddWithValue("@" + colName, bVal);
                            }
                            else if (val.Contains(",") || val.Contains("."))
                            {
                                object rawValue = ws.Cells[row, colIdx].Value;
                                if (rawValue is double || rawValue is decimal)
                                {
                                    cmd.Parameters.AddWithValue("@" + colName, rawValue);
                                }
                                else
                                {
                                    if (decimal.TryParse(val.Replace(".", ","), out decimal dec1))
                                        cmd.Parameters.AddWithValue("@" + colName, dec1);
                                    else if (decimal.TryParse(val.Replace(",", "."), out decimal dec2))
                                        cmd.Parameters.AddWithValue("@" + colName, dec2);
                                    else
                                        cmd.Parameters.AddWithValue("@" + colName, val);
                                }
                            }
                            else
                            {
                                cmd.Parameters.AddWithValue("@" + colName, val);
                            }
                        }
                    }
                }

                if (colNames.Count > 0)
                {
                    if (tableName == "gtingresoRete")
                    {
                        cmd.CommandText = $"INSERT INTO {tableName} ({string.Join(", ", colNames)},serie,serieFac) VALUES ({string.Join(", ", paramNames)},'" + serieVal + "','" + serieFacRet + "'); SELECT SCOPE_IDENTITY();";
                    }
                    else
                        cmd.CommandText = $"INSERT INTO {tableName} ({string.Join(", ", colNames)},serie) VALUES ({string.Join(", ", paramNames)},'" + serieVal + "'); SELECT SCOPE_IDENTITY();";
                    try
                    {
                        object newId = cmd.ExecuteScalar();
                        if (newId != null && int.TryParse(newId.ToString(), out int insertedId) && insertedId > 0)
                        {
                            importados++;
                            try
                            {
                                if (tableName == "gtingresos")
                                    AspxMvc.Clases.ContabilidadTributariaService.ContabilizarFacturaVenta(insertedId, idUser);
                                else if (tableName == "gtNotasCredito")
                                    AspxMvc.Clases.ContabilidadTributariaService.ContabilizarNotaCreditoVenta(insertedId, idUser);
                                else if (tableName == "gtingresoRete")
                                    AspxMvc.Clases.ContabilidadTributariaService.ContabilizarRetencionVenta(insertedId, idUser);
                            }
                            catch { }
                        }
                    }
                    catch { }
                }
            }
            if (importados > 0) Cliente360ActividadService.Registrar(conn, null, idCliente, idUser, "Ingresos importados desde Excel", importados.ToString() + " registros incorporados.");
        }
    }
}