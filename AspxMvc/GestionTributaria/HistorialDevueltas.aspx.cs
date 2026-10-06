using System;
using System.Data;
using System.Globalization;
using System.IO;
using System.Web;
using System.Web.UI;
using System.Web.UI.WebControls;
using Telerik.Web.UI;
using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using Excel = DocumentFormat.OpenXml.Spreadsheet;

namespace AspxMvc.GestionTributaria
{
    public partial class HistorialDevueltas : Page
    {
        protected TextBox Busqueda, Desde, Hasta, Orden;
        protected DropDownList Movimiento;
        protected Label Alcance, Mensaje;
        protected RadGrid Historial;
        protected Label ResumenRegistros, ResumenPagina;
        protected LinkButton Primera, Anterior, Siguiente, Ultima;
        private DataTable datosExportacion;
        private bool excelExportado;
        private int Usuario { get { return Convert.ToInt32(Session["userId"]); } }
        private bool VerTodo { get { return Convert.ToInt32(Session["tipouser"]) == 1; } }

        protected override void OnInit(EventArgs e)
        {
            if (Session["userName"] == null)
            {
                Response.Redirect("~/PaginasUsuarios/IngresoSistema.aspx");
                return;
            }
            if (!HistorialDevueltasService.PuedeConsultar(Usuario, Convert.ToInt32(Session["tipouser"])))
                throw new HttpException(403, "Su perfil no tiene acceso al historial de devoluciones.");
            ViewStateUserKey = Session.SessionID;
            base.OnInit(e);
        }

        protected void Page_Load(object sender, EventArgs e)
        {
            if (!IsPostBack && Request.QueryString["venta"] != null) Orden.Text = Request.QueryString["venta"];
            Alcance.Text = VerTodo ? "Consulta de todo el historial." : "Historial de las ventas en cuyos movimientos ha participado.";
        }

        protected void Consultar_Click(object sender, EventArgs e)
        {
            Historial.CurrentPageIndex = 0;
            Historial.Rebind();
        }

        protected void Limpiar_Click(object sender, EventArgs e)
        {
            Orden.Text = Busqueda.Text = Desde.Text = Hasta.Text = string.Empty;
            Movimiento.SelectedIndex = 0;
            Consultar_Click(sender, e);
        }

        protected void CambiarPagina(object sender, CommandEventArgs e)
        {
            int ultima = Math.Max(0, (Historial.VirtualItemCount - 1) / 50);
            int pagina = Historial.CurrentPageIndex;
            switch (Convert.ToString(e.CommandArgument))
            {
                case "primera": pagina = 0; break;
                case "anterior": pagina--; break;
                case "siguiente": pagina++; break;
                case "ultima": pagina = ultima; break;
            }
            Historial.CurrentPageIndex = Math.Max(0, Math.Min(pagina, ultima));
            Historial.Rebind();
        }

        protected override void OnPreRender(EventArgs e)
        {
            base.OnPreRender(e);
            int total = Historial.VirtualItemCount;
            int paginas = Math.Max(1, (int)Math.Ceiling(total / 50d));
            int pagina = Historial.CurrentPageIndex;
            ResumenPagina.Text = "Página " + (pagina + 1) + " de " + paginas;
            ResumenRegistros.Text = total == 0 ? "Sin registros · 50 por página"
                : "Mostrando " + (pagina * 50 + 1) + "–" + Math.Min((long)(pagina + 1) * 50, total)
                    + " de " + total + " registros · 50 por página";
            Primera.Enabled = Anterior.Enabled = total > 0 && pagina > 0;
            Siguiente.Enabled = Ultima.Enabled = total > 0 && pagina < paginas - 1;
        }

        protected void Historial_ItemDataBound(object sender, GridItemEventArgs e)
        {
            var item = e.Item as GridDataItem;
            if (item == null) return;
            if (datosExportacion != null)
            {
                foreach (TableCell celda in item.Cells)
                {
                    celda.Style["padding"] = "5px";
                    celda.Style["font-size"] = "8pt";
                    celda.Style["vertical-align"] = "top";
                    celda.Style["border-bottom"] = "1px solid #dbe5ef";
                    celda.Text = celda.Text.Replace("\r\n", "\n").Replace("\r", "\n").Replace("\n", "<br />");
                }
                return;
            }
            item["Movimiento"].CssClass = Convert.ToString(DataBinder.Eval(item.DataItem, "Movimiento")) == "RETORNO"
                ? "hist-return" : "hist-devolution";
        }

        private DataTable ObtenerDatos(int pagina, int tamano, out int total)
        {
            DateTime? desde = Fecha(Desde.Text), hasta = Fecha(Hasta.Text);
            if (desde.HasValue && hasta.HasValue && desde > hasta)
                throw new InvalidOperationException("La fecha Desde no puede ser posterior a Hasta.");
            int orden = 0;
            if (!string.IsNullOrWhiteSpace(Orden.Text) && (!int.TryParse(Orden.Text, out orden) || orden <= 0))
                throw new InvalidOperationException("Ingrese un número de orden válido.");
            return HistorialDevueltasService.Consultar(Usuario, VerTodo, Busqueda.Text,
                Movimiento.SelectedValue, desde, hasta, pagina, tamano, out total, orden);
        }

        protected void Exportar_Click(object sender, EventArgs e)
        {
            try
            {
                int total;
                DataTable datos = ObtenerDatos(0, int.MaxValue, out total);
                if (total == 0)
                {
                    Mensaje.Text = "No hay movimientos para exportar con los filtros seleccionados.";
                    return;
                }
                string nombre = "HistorialDevueltas_" + DateTime.Now.ToString("yyyyMMdd_HHmmss");
                if (((Button)sender).CommandArgument == "EXCEL")
                {
                    ExportarArchivoExcel(datos, nombre);
                    return;
                }
                datosExportacion = datos;
                Historial.AllowCustomPaging = false;
                Historial.AllowPaging = false;
                Historial.CurrentPageIndex = 0;
                Historial.ExportSettings.FileName = nombre;
                Historial.MasterTableView.Font.Size = FontUnit.Point(8);
                Historial.MasterTableView.HeaderStyle.Font.Size = FontUnit.Point(8);
                Historial.MasterTableView.ItemStyle.Font.Size = FontUnit.Point(8);
                Historial.MasterTableView.AlternatingItemStyle.Font.Size = FontUnit.Point(8);
                Historial.MasterTableView.HeaderStyle.BackColor = System.Drawing.Color.FromArgb(231, 240, 250);
                Historial.MasterTableView.HeaderStyle.ForeColor = System.Drawing.Color.FromArgb(18, 57, 91);
                Historial.MasterTableView.TableLayout = GridTableLayout.Fixed;
                int[] anchosPdf = { 105, 45, 65, 135, 115, 80, 75, 75, 100, 110, 240 };
                for (int i = 0; i < Historial.MasterTableView.Columns.Count; i++)
                {
                    Historial.MasterTableView.Columns[i].HeaderStyle.Width = Unit.Pixel(anchosPdf[i]);
                    Historial.MasterTableView.Columns[i].ItemStyle.Width = Unit.Pixel(anchosPdf[i]);
                }
                Historial.DataSource = datosExportacion;
                Historial.DataBind();
                Historial.MasterTableView.ExportToPdf();
            }
            catch (InvalidOperationException ex)
            {
                Mensaje.Text = Server.HtmlEncode(ex.Message);
            }
            catch (System.Data.SqlClient.SqlException ex)
            {
                System.Diagnostics.Trace.TraceError("HistorialDevueltas exportación: {0}", ex);
                Mensaje.Text = "No se pudo exportar el historial. Intente nuevamente.";
            }
        }

        private void ExportarArchivoExcel(DataTable datos, string nombre)
        {
            using (var stream = new MemoryStream())
            {
                using (var documento = SpreadsheetDocument.Create(stream, SpreadsheetDocumentType.Workbook))
                {
                    var libro = documento.AddWorkbookPart();
                    libro.Workbook = new Excel.Workbook();
                    var estilos = libro.AddNewPart<WorkbookStylesPart>();
                    estilos.Stylesheet = new Excel.Stylesheet(
                        new Excel.NumberingFormats(new Excel.NumberingFormat { NumberFormatId = 164, FormatCode = "dd/mm/yyyy hh:mm:ss" }),
                        new Excel.Fonts(new Excel.Font(new Excel.FontSize { Val = 11 }), new Excel.Font(new Excel.Bold(), new Excel.FontSize { Val = 11 })),
                        new Excel.Fills(new Excel.Fill(new Excel.PatternFill { PatternType = Excel.PatternValues.None }), new Excel.Fill(new Excel.PatternFill { PatternType = Excel.PatternValues.Gray125 }),
                            new Excel.Fill(new Excel.PatternFill(new Excel.ForegroundColor { Rgb = "FFE7F0FA" }, new Excel.BackgroundColor { Indexed = 64 }) { PatternType = Excel.PatternValues.Solid })),
                        new Excel.Borders(new Excel.Border()),
                        new Excel.CellStyleFormats(new Excel.CellFormat()),
                        new Excel.CellFormats(
                            new Excel.CellFormat(new Excel.Alignment { WrapText = true, Vertical = Excel.VerticalAlignmentValues.Top }) { ApplyAlignment = true },
                            new Excel.CellFormat(new Excel.Alignment { WrapText = true, Vertical = Excel.VerticalAlignmentValues.Top }) { FontId = 1, FillId = 2, ApplyFont = true, ApplyFill = true, ApplyAlignment = true },
                            new Excel.CellFormat(new Excel.Alignment { Vertical = Excel.VerticalAlignmentValues.Top }) { NumberFormatId = 164, ApplyNumberFormat = true, ApplyAlignment = true }));
                    var hoja = libro.AddNewPart<WorksheetPart>();
                    var contenido = new Excel.SheetData();
                    var encabezados = new Excel.Row();
                    var columnas = new Excel.Columns();
                    double[] anchos = { 22, 12, 16, 32, 30, 17, 23, 23, 25, 28, 60 };
                    for (int i = 0; i < Historial.MasterTableView.Columns.Count; i++)
                    {
                        encabezados.Append(CeldaTexto(Historial.MasterTableView.Columns[i].HeaderText, 1));
                        columnas.Append(new Excel.Column { Min = (uint)i + 1, Max = (uint)i + 1, Width = anchos[i], CustomWidth = true });
                    }
                    contenido.Append(encabezados);
                    foreach (DataRow registro in datos.Rows)
                    {
                        var fila = new Excel.Row();
                        foreach (GridBoundColumn columna in Historial.MasterTableView.Columns)
                        {
                            object valor = registro[columna.DataField];
                            if (valor is DateTime)
                                fila.Append(new Excel.Cell { DataType = Excel.CellValues.Number, StyleIndex = 2, CellValue = new Excel.CellValue(((DateTime)valor).ToOADate().ToString(CultureInfo.InvariantCulture)) });
                            else if (valor is int)
                                fila.Append(new Excel.Cell { DataType = Excel.CellValues.Number, CellValue = new Excel.CellValue(Convert.ToString(valor, CultureInfo.InvariantCulture)) });
                            else
                                fila.Append(CeldaTexto(Convert.ToString(valor), 0));
                        }
                        contenido.Append(fila);
                    }
                    hoja.Worksheet = new Excel.Worksheet(
                        new Excel.SheetViews(new Excel.SheetView(new Excel.Pane { VerticalSplit = 1, TopLeftCell = "A2", ActivePane = Excel.PaneValues.BottomLeft, State = Excel.PaneStateValues.Frozen }) { WorkbookViewId = 0 }),
                        columnas, contenido, new Excel.AutoFilter { Reference = "A1:K" + (datos.Rows.Count + 1) });
                    libro.Workbook.Append(new Excel.Sheets(new Excel.Sheet { Id = libro.GetIdOfPart(hoja), SheetId = 1, Name = "Historial devueltas" }));
                    libro.Workbook.Save();
                }
                Response.Clear();
                Response.ClearHeaders();
                Response.ContentType = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";
                Response.AddHeader("Content-Disposition", "attachment; filename=\"" + nombre + ".xlsx\"");
                Response.Cache.SetCacheability(HttpCacheability.NoCache);
                Response.Cache.SetNoStore();
                Response.BinaryWrite(stream.ToArray());
                excelExportado = true;
                Context.ApplicationInstance.CompleteRequest();
            }
        }

        private static Excel.Cell CeldaTexto(string texto, uint estilo)
        {
            return new Excel.Cell
            {
                DataType = Excel.CellValues.InlineString,
                StyleIndex = estilo,
                InlineString = new Excel.InlineString(new Excel.Text(texto ?? string.Empty) { Space = SpaceProcessingModeValues.Preserve })
            };
        }

        protected override void Render(HtmlTextWriter writer)
        {
            if (!excelExportado) base.Render(writer);
        }

        private static DateTime? Fecha(string texto)
        {
            if (string.IsNullOrWhiteSpace(texto)) return null;
            DateTime fecha;
            if (!DateTime.TryParseExact(texto, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out fecha)
                || fecha.Year < 1900 || fecha.Year >= 9999)
                throw new InvalidOperationException("Ingrese una fecha válida.");
            return fecha;
        }

        protected void Historial_NeedDataSource(object sender, GridNeedDataSourceEventArgs e)
        {
            try
            {
                if (datosExportacion != null)
                {
                    Historial.DataSource = datosExportacion;
                    return;
                }
                int total;
                Historial.DataSource = ObtenerDatos(Historial.CurrentPageIndex, 50, out total);
                if (total > 0 && (long)Historial.CurrentPageIndex * 50 >= total)
                {
                    Historial.CurrentPageIndex = (total - 1) / 50;
                    Historial.DataSource = ObtenerDatos(Historial.CurrentPageIndex, 50, out total);
                }
                Historial.VirtualItemCount = total;
                Mensaje.Text = total == 1 ? "1 movimiento encontrado." : total + " movimientos encontrados.";
            }
            catch (InvalidOperationException ex)
            {
                Mensaje.Text = Server.HtmlEncode(ex.Message);
                Historial.DataSource = new DataTable();
                Historial.VirtualItemCount = 0;
            }
            catch (System.Data.SqlClient.SqlException ex)
            {
                System.Diagnostics.Trace.TraceError("HistorialDevueltas: {0}", ex);
                Mensaje.Text = "No se pudo consultar el historial. Verifique la conexión y la instalación del historial de devoluciones.";
                Historial.DataSource = new DataTable();
                Historial.VirtualItemCount = 0;
            }
        }
    }
}
