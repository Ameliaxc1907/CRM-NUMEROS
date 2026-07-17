using AspxMvc.Clases;
using System;
using System.Data;
using System.IO;
using System.Text;
using System.Web;
using System.Web.UI.WebControls;
using Telerik.Web.UI;
using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Spreadsheet;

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

            if (!CobranzaAuthorization.PuedeVer(Session, "~/GestionTributaria/Cobranza/ReportesCobranza.aspx"))
            {
                Response.Redirect("~/Principal.aspx");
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
                ConfigurarExportacionPdf(datos);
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
            string nombreArchivo = "Cobranza_" + ddlTipoReporte.SelectedValue + "_" + DateTime.Now.ToString("yyyyMMdd_HHmm");
            if (formato == "PDF")
            {
                rgReporte.ExportSettings.FileName = nombreArchivo;
                rgReporte.MasterTableView.ExportToPdf();
            }
            else
            {
                ExportarExcel(datos, nombreArchivo);
            }
        }

        private void ConfigurarExportacionPdf(DataTable datos)
        {
            rgReporte.ExportSettings.Pdf.PageWidth = Unit.Parse("420mm");
            rgReporte.ExportSettings.Pdf.PageHeight = Unit.Parse("297mm");
            rgReporte.ExportSettings.Pdf.PageTopMargin = Unit.Parse("8mm");
            rgReporte.ExportSettings.Pdf.PageBottomMargin = Unit.Parse("8mm");
            rgReporte.ExportSettings.Pdf.PageLeftMargin = Unit.Parse("8mm");
            rgReporte.ExportSettings.Pdf.PageRightMargin = Unit.Parse("8mm");
            rgReporte.ExportSettings.Pdf.ForceTextWrap = true;
            rgReporte.ExportSettings.Pdf.DefaultFontFamily = "Arial";
            rgReporte.ExportSettings.Pdf.PageTitle = "Reporte de cobranza - " + ddlTipoReporte.SelectedItem.Text;
            rgReporte.MasterTableView.HeaderStyle.Font.Size = FontUnit.Point(6);
            rgReporte.MasterTableView.ItemStyle.Font.Size = FontUnit.Point(6);

            foreach (GridColumn columna in rgReporte.MasterTableView.AutoGeneratedColumns)
            {
                string nombreColumna = columna.UniqueName;
                if (string.IsNullOrWhiteSpace(nombreColumna) && datos != null && columna.OrderIndex >= 0 && columna.OrderIndex < datos.Columns.Count)
                    nombreColumna = datos.Columns[columna.OrderIndex].ColumnName;

                Unit ancho = Unit.Pixel(ObtenerAnchoColumna(nombreColumna));
                columna.HeaderStyle.Width = ancho;
                columna.ItemStyle.Width = ancho;
            }
        }

        private static int ObtenerAnchoColumna(string nombreColumna)
        {
            string nombre = (nombreColumna ?? string.Empty).ToUpperInvariant();
            if (nombre.Contains("CLIENTE")) return 100;
            if (nombre.Contains("IDENTIFICACION")) return 75;
            if (nombre.Contains("NUMERO") || nombre.Contains("REFERENCIA")) return 75;
            if (nombre.Contains("FECHA")) return 70;
            if (nombre.Contains("MONTO") || nombre.Contains("SALDO")) return 60;
            if (nombre.Contains("RESPONSABLE")) return 85;
            if (nombre.Contains("MOTIVO") || nombre.Contains("OBSERVACION")) return 95;
            if (nombre.Contains("ESTADO") || nombre.Contains("RESULTADO")) return 70;
            if (nombre.Contains("DIA") || nombre.Contains("RANGO")) return 45;
            if (nombre.Contains("PRIORIDAD") || nombre.Contains("NIVEL")) return 55;
            return 70;
        }

        private void ExportarExcel(DataTable datos, string nombreArchivo)
        {
            using (MemoryStream stream = new MemoryStream())
            {
                using (SpreadsheetDocument documento = SpreadsheetDocument.Create(stream, SpreadsheetDocumentType.Workbook))
                {
                    WorkbookPart libro = documento.AddWorkbookPart();
                    libro.Workbook = new Workbook();
                    WorksheetPart hoja = libro.AddNewPart<WorksheetPart>();
                    SheetData contenido = new SheetData();
                    Columns columnas = new Columns();

                    for (int i = 0; i < datos.Columns.Count; i++)
                    {
                        columnas.Append(new Column
                        {
                            Min = (uint)(i + 1),
                            Max = (uint)(i + 1),
                            Width = ObtenerAnchoExcel(datos.Columns[i].ColumnName),
                            CustomWidth = true
                        });
                    }

                    contenido.Append(CrearFilaExcel("Reporte de cobranza: " + ddlTipoReporte.SelectedItem.Text));
                    contenido.Append(CrearFilaExcel("Generado: " + DateTime.Now.ToString("dd/MM/yyyy HH:mm") + " | Registros: " + datos.Rows.Count));
                    contenido.Append(new Row());

                    Row encabezados = new Row();
                    foreach (DataColumn columna in datos.Columns)
                        encabezados.Append(CrearCeldaExcel(FormatearEncabezado(columna.ColumnName)));
                    contenido.Append(encabezados);

                    foreach (DataRow fila in datos.Rows)
                    {
                        Row filaExcel = new Row();
                        foreach (DataColumn columna in datos.Columns)
                            filaExcel.Append(CrearCeldaExcel(FormatearValorExcel(fila[columna])));
                        contenido.Append(filaExcel);
                    }

                    hoja.Worksheet = new Worksheet(columnas, contenido);
                    Sheets hojas = libro.Workbook.AppendChild(new Sheets());
                    hojas.Append(new Sheet { Id = libro.GetIdOfPart(hoja), SheetId = 1, Name = "Cobranza" });
                    libro.Workbook.Save();
                }

                Response.Clear();
                Response.ClearHeaders();
                Response.ClearContent();
                Response.Buffer = true;
                Response.Charset = string.Empty;
                Response.ContentEncoding = Encoding.UTF8;
                Response.ContentType = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";
                Response.AddHeader("content-disposition", "attachment; filename=\"" + nombreArchivo + ".xlsx\"");
                Response.Cache.SetCacheability(HttpCacheability.NoCache);
                Response.Cache.SetNoStore();
                Response.BinaryWrite(stream.ToArray());
                Response.Flush();
                Context.ApplicationInstance.CompleteRequest();
            }
        }

        private static Row CrearFilaExcel(string valor)
        {
            Row fila = new Row();
            fila.Append(CrearCeldaExcel(valor));
            return fila;
        }

        private static Cell CrearCeldaExcel(string valor)
        {
            return new Cell
            {
                DataType = CellValues.InlineString,
                InlineString = new InlineString(new DocumentFormat.OpenXml.Spreadsheet.Text(valor ?? string.Empty)
                {
                    Space = SpaceProcessingModeValues.Preserve
                })
            };
        }

        private static string FormatearEncabezado(string encabezado)
        {
            if (string.IsNullOrWhiteSpace(encabezado)) return string.Empty;
            StringBuilder resultado = new StringBuilder();
            for (int i = 0; i < encabezado.Length; i++)
            {
                char caracter = encabezado[i];
                if (i > 0 && char.IsUpper(caracter) && !char.IsUpper(encabezado[i - 1])) resultado.Append(' ');
                resultado.Append(caracter);
            }
            return resultado.ToString();
        }

        private static double ObtenerAnchoExcel(string nombreColumna)
        {
            return Math.Max(12, ObtenerAnchoColumna(nombreColumna) / 7.0);
        }

        private static string FormatearValorExcel(object valor)
        {
            if (valor == null || valor == DBNull.Value) return string.Empty;
            if (valor is DateTime) return ((DateTime)valor).ToString("dd/MM/yyyy");
            if (valor is decimal || valor is double || valor is float)
                return Convert.ToDecimal(valor).ToString("0.00");

            return Convert.ToString(valor) ?? string.Empty;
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
            return CobranzaAuthorization.PuedeGestionar(Session);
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
