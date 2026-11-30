using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Web.Hosting;
using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Wordprocessing;

namespace AspxMvc.GestionTributaria
{
    public sealed class LiquidacionIvaDeudaPdfItem
    {
        public int IdDocumentoCartera { get; set; }
        public string NumeroDocumento { get; set; }
        public string Concepto { get; set; }
        public bool EsDeudaPrincipal { get; set; }
        public decimal SaldoAntes { get; set; }
        public decimal MontoACompensar { get; set; }
        public decimal SaldoDespues { get; set; }
    }

    public sealed class LiquidacionIvaPdfDto
    {
        public int TramiteId { get; set; }
        public int OrdenId { get; set; }
        public int VentaId { get; set; }
        public int ClienteId { get; set; }
        public int ServicioId { get; set; }
        public string ServicioDescripcion { get; set; }
        public string Proceso { get; set; }
        public string ClienteNombre { get; set; }
        public string ClienteIdentificacion { get; set; }
        public int VersionNumero { get; set; }
        public decimal ValorSolicitadoSri { get; set; }
        public decimal ValorAprobadoSri { get; set; }
        public decimal ValorNetoSri { get; set; }
        public decimal PorcentajeHonorarios { get; set; }
        public decimal HonorariosTotales { get; set; }
        public decimal DescuentoMonto { get; set; }
        public decimal PagosPrevios { get; set; }
        public decimal SaldoHonorarioBase { get; set; }
        public decimal TotalDeudasCompensar { get; set; }
        public decimal ValorNetoTransferir { get; set; }
        public string BancoBeneficiario { get; set; }
        public string TipoCuentaBeneficiario { get; set; }
        public string NumeroCuentaBeneficiario { get; set; }
        public string PreparadoPorNombre { get; set; }
        public string ObservacionCobranza { get; set; }
        public DateTime FechaGeneracion { get; set; }
        public List<LiquidacionIvaDeudaPdfItem> Deudas { get; set; }

        public LiquidacionIvaPdfDto()
        {
            Deudas = new List<LiquidacionIvaDeudaPdfItem>();
            VersionNumero = 1;
            FechaGeneracion = DateTime.Now;
        }
    }

    public sealed class LiquidacionIvaPdfAlmacenadoDto
    {
        public int AtencionId { get; set; }
        public string NombreArchivo { get; set; }
        public string RutaRelativa { get; set; }
        public string HashSha256 { get; set; }
        public byte[] PdfBytes { get; set; }
        public string MotorPdf { get; set; }
    }

    /// <summary>
    /// Genera y almacena el documento PDF formal de liquidación al cliente (Servicios 66 y 67).
    /// </summary>
    public static class LiquidacionIvaPdfService
    {
        private static readonly object WordLock = new object();
        private static readonly CultureInfo CulturaEs = CultureInfo.GetCultureInfo("es-EC");
        private static string CadenaConexion
        {
            get { return ConfigurationManager.ConnectionStrings["DB_9AE444_facturacionAvConnectionString"].ConnectionString; }
        }

        public static byte[] GenerarPdfDesdeDto(LiquidacionIvaPdfDto dto, out string motorPdf)
        {
            if (dto == null) throw new ArgumentNullException("dto");
            if (dto.ServicioId != 66 && dto.ServicioId != 67 && dto.ServicioId != 68 && dto.ServicioId != 69)
                throw new InvalidOperationException("El documento PDF de liquidación aplica únicamente para los servicios 66, 67, 68 y 69.");

            LiquidacionDocumentoDto docCobranza = null;
            if (dto.TramiteId > 0)
            {
                try
                {
                    docCobranza = LiquidacionClientePdfService.ConstruirDocumentoDesdeTramite(dto.TramiteId);
                }
                catch
                {
                    docCobranza = null;
                }
            }

            if (docCobranza == null)
            {
                docCobranza = MapearADocumentoCobranza(dto);
            }

            motorPdf = "PDF_FORMATO_COBRANZA";
            return LiquidacionClientePdfService.GenerarPdf(docCobranza);
        }

        private static LiquidacionDocumentoDto MapearADocumentoCobranza(LiquidacionIvaPdfDto dto)
        {
            decimal interes = Math.Max(0m, Math.Round(dto.ValorNetoSri - dto.ValorAprobadoSri, 2, MidpointRounding.AwayFromZero));
            var doc = new LiquidacionDocumentoDto
            {
                TramiteId = dto.TramiteId,
                ClienteId = dto.ClienteId,
                CodigoCliente = dto.ClienteId > 0 ? dto.ClienteId.ToString(CultureInfo.InvariantCulture) : string.Empty,
                NumeroLiquidacion = dto.TramiteId > 0 ? ("TRM-" + dto.TramiteId.ToString("D6", CultureInfo.InvariantCulture)) : "—",
                ClienteNombreCompleto = dto.ClienteNombre ?? string.Empty,
                ClienteIdentificacion = dto.ClienteIdentificacion ?? string.Empty,
                EsLiquidacionIva = dto.ServicioId == 66 || dto.ServicioId == 67,
                ValorSolicitadoSri = dto.ValorSolicitadoSri,
                ValorFavorSri = dto.ValorAprobadoSri,
                InteresAFavor = interes,
                ValorNotaCredito = dto.ValorAprobadoSri + interes,
                NetoSri = dto.ValorNetoSri,
                DescuentoEndosoBolsa = dto.DescuentoMonto,
                SubtotalParaReembolso = dto.ValorNetoSri - dto.DescuentoMonto,
                PorcentajeComision = dto.PorcentajeHonorarios,
                ServicioPrincipalTotal = dto.HonorariosTotales,
                ServicioPrincipalPagos = dto.PagosPrevios,
                TotalServicioPrincipal = dto.SaldoHonorarioBase,
                TotalOtrasDeudas = dto.TotalDeudasCompensar,
                TotalServiciosDescontar = Math.Round(dto.SaldoHonorarioBase + dto.TotalDeudasCompensar, 2, MidpointRounding.AwayFromZero),
                LiquidoATransferir = dto.ValorNetoTransferir,
                BancoBeneficiario = dto.BancoBeneficiario ?? string.Empty,
                TipoCuentaBeneficiario = dto.TipoCuentaBeneficiario ?? string.Empty,
                NumeroCuentaBeneficiario = dto.NumeroCuentaBeneficiario ?? string.Empty
            };

            if (dto.Deudas != null)
            {
                foreach (var d in dto.Deudas)
                {
                    if (d == null) continue;
                    doc.Servicios.Add(new LiquidacionDocumentoServicioItem
                    {
                        IdDocumentoCartera = d.IdDocumentoCartera,
                        EsServicioPrincipal = d.EsDeudaPrincipal,
                        Codigo = d.NumeroDocumento ?? string.Empty,
                        NombreServicio = d.Concepto ?? string.Empty,
                        ValorTotal = d.MontoACompensar,
                        Valor = d.MontoACompensar
                    });
                }
            }

            return doc;
        }

        private static byte[] GenerarPdfDesdeDtoLegacy(LiquidacionIvaPdfDto dto, out string motorPdf)
        {
            byte[] docxBytes = ConstruirDocx(dto);
            string tempDir = Path.GetTempPath();
            string baseName = "liq_iva_" + Guid.NewGuid().ToString("N");
            string tempDocx = Path.Combine(tempDir, baseName + ".docx");
            string tempPdf = Path.Combine(tempDir, baseName + ".pdf");

            try
            {
                File.WriteAllBytes(tempDocx, docxBytes);
                if (IntentarExportarConWordCom(tempDocx, tempPdf) && File.Exists(tempPdf) && new FileInfo(tempPdf).Length > 1024)
                {
                    motorPdf = "DOCX_WORD_COM_PDF";
                    return File.ReadAllBytes(tempPdf);
                }
            }
            catch
            {
            }
            finally
            {
                try { if (File.Exists(tempDocx)) File.Delete(tempDocx); } catch { }
                try { if (File.Exists(tempPdf)) File.Delete(tempPdf); } catch { }
            }

            motorPdf = "PDF_RESPALDO_CORPORATIVO";
            return ConstruirPdfRespaldo(dto);
        }

        public static string CalcularHashSha256(byte[] bytes)
        {
            if (bytes == null || bytes.Length == 0) return string.Empty;
            using (var sha = SHA256.Create())
            {
                byte[] hash = sha.ComputeHash(bytes);
                var sb = new StringBuilder(hash.Length * 2);
                foreach (byte b in hash)
                    sb.Append(b.ToString("x2", CultureInfo.InvariantCulture));
                return sb.ToString();
            }
        }

        public static LiquidacionIvaPdfAlmacenadoDto GuardarPdfEnCliente360(
            SqlConnection cn,
            SqlTransaction tx,
            LiquidacionIvaPdfDto dto,
            int usuarioId)
        {
            if (cn == null) throw new ArgumentNullException("cn");
            if (dto == null) throw new ArgumentNullException("dto");

            string motor;
            byte[] pdfBytes = GenerarPdfDesdeDto(dto, out motor);
            string hash = CalcularHashSha256(pdfBytes);

            string carpetaRelativa = "~/Uploads/Xperticia360/";
            string carpetaFisica = HostingEnvironment.MapPath(carpetaRelativa);
            if (string.IsNullOrWhiteSpace(carpetaFisica))
                carpetaFisica = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Uploads", "Xperticia360");
            Directory.CreateDirectory(carpetaFisica);

            string nombreArchivo = string.Format(
                CultureInfo.InvariantCulture,
                "Liquidacion_IVA_S{0}_T{1}_V{2}_{3:yyyyMMddHHmmss}.pdf",
                dto.ServicioId,
                dto.TramiteId,
                dto.VersionNumero,
                DateTime.Now);
            string rutaFisica = Path.Combine(carpetaFisica, nombreArchivo);
            File.WriteAllBytes(rutaFisica, pdfBytes);
            string rutaRelativa = carpetaRelativa + nombreArchivo;

            const string sqlInsert = @"
INSERT INTO dbo.Xperticia360Atencion
    (ClienteId, UsuarioId, FechaAtencion, TipoAtencion, Estado, Comentario, ArchivoNombre, ArchivoRuta, ArchivoTipo, ArchivoTamanoBytes)
VALUES
    (@ClienteId, @UsuarioId, GETDATE(), @TipoAtencion, 'RESUELTO', @Comentario, @NombreArchivo, @RutaArchivo, 'application/pdf', @TamanoBytes);
SELECT CAST(SCOPE_IDENTITY() AS INT);";

            int atencionId;
            using (var cmd = new SqlCommand(sqlInsert, cn, tx))
            {
                cmd.Parameters.Add("@ClienteId", SqlDbType.Int).Value = dto.ClienteId;
                cmd.Parameters.Add("@UsuarioId", SqlDbType.Int).Value = usuarioId;
                cmd.Parameters.Add("@TipoAtencion", SqlDbType.NVarChar, 100).Value = "Liquidación al cliente IVA";
                cmd.Parameters.Add("@NombreArchivo", SqlDbType.NVarChar, 260).Value = nombreArchivo;
                cmd.Parameters.Add("@RutaArchivo", SqlDbType.NVarChar, 500).Value = rutaRelativa;
                cmd.Parameters.Add("@TamanoBytes", SqlDbType.Int).Value = pdfBytes.Length;
                cmd.Parameters.Add("@Comentario", SqlDbType.NVarChar, 2000).Value = string.Format(
                    CulturaEs,
                    "Liquidación IVA v{0} (Trámite #{1}). Neto a transferir: USD {2:N2}.",
                    dto.VersionNumero,
                    dto.TramiteId,
                    dto.ValorNetoTransferir);
                atencionId = Convert.ToInt32(cmd.ExecuteScalar(), CultureInfo.InvariantCulture);
            }

            return new LiquidacionIvaPdfAlmacenadoDto
            {
                AtencionId = atencionId,
                NombreArchivo = nombreArchivo,
                RutaRelativa = rutaRelativa,
                HashSha256 = hash,
                PdfBytes = pdfBytes,
                MotorPdf = motor
            };
        }

        public static byte[] LeerArchivoAlmacenado(int atencionId, out string nombreArchivo, out int clienteId, out int ventaId)
        {
            nombreArchivo = string.Empty;
            clienteId = 0;
            ventaId = 0;
            if (atencionId <= 0) throw new InvalidOperationException("Registro de documento no válido.");

            using (var cn = new SqlConnection(CadenaConexion))
            using (var cmd = new SqlCommand(@"
SELECT TOP 1 ClienteId, CAST(0 AS INT) AS VentaId, ISNULL(ArchivoNombre, '') AS NombreArchivo, ISNULL(ArchivoRuta, '') AS RutaArchivo
FROM dbo.Xperticia360Atencion WITH (NOLOCK)
WHERE Id = @Id;", cn))
            {
                cmd.Parameters.Add("@Id", SqlDbType.Int).Value = atencionId;
                cn.Open();
                using (var rd = cmd.ExecuteReader())
                {
                    if (!rd.Read())
                        throw new InvalidOperationException("No se encontró el documento de liquidación en Cliente 360.");

                    clienteId = Convert.ToInt32(rd["ClienteId"]);
                    ventaId = Convert.ToInt32(rd["VentaId"]);
                    nombreArchivo = Convert.ToString(rd["NombreArchivo"]).Trim();
                    string rutaRel = Convert.ToString(rd["RutaArchivo"]).Trim();
                    string fisica = ResolverRutaFisica(rutaRel);
                    if (string.IsNullOrWhiteSpace(fisica) || !File.Exists(fisica))
                        throw new FileNotFoundException("El archivo PDF almacenado ya no se encuentra en el servidor.");
                    return File.ReadAllBytes(fisica);
                }
            }
        }

        private static string ResolverRutaFisica(string rutaRelativa)
        {
            if (string.IsNullOrWhiteSpace(rutaRelativa)) return string.Empty;
            if (Path.IsPathRooted(rutaRelativa)) return rutaRelativa;
            string mapped = HostingEnvironment.MapPath(rutaRelativa);
            if (!string.IsNullOrWhiteSpace(mapped)) return mapped;
            string limpio = rutaRelativa.TrimStart('~', '/').Replace('/', Path.DirectorySeparatorChar);
            return Path.Combine(AppDomain.CurrentDomain.BaseDirectory, limpio);
        }

        private static byte[] ConstruirDocx(LiquidacionIvaPdfDto dto)
        {
            using (var ms = new MemoryStream())
            {
                using (var doc = WordprocessingDocument.Create(ms, WordprocessingDocumentType.Document, true))
                {
                    var mainPart = doc.AddMainDocumentPart();
                    mainPart.Document = new Document(new Body());
                    var body = mainPart.Document.Body;

                    var secProps = new SectionProperties(
                        new PageSize { Width = 11906U, Height = 16838U },
                        new PageMargin { Top = 720, Bottom = 720, Left = 860, Right = 860 });

                    body.Append(CrearParrafo("NÚMEROS ASESORÍA LEGAL Y TRIBUTARIA", true, "24", "1E3A8A", JustificationValues.Left));
                    body.Append(CrearParrafo("DETALLE FORMAL DE LIQUIDACIÓN AL CLIENTE — DEVOLUCIÓN DE RETENCIÓN IVA", true, "22", "0F172A", JustificationValues.Left));
                    body.Append(CrearParrafo(
                        string.Format(CulturaEs, "Versión v{0} | Trámite #{1} | Orden #{2} | Fecha: {3:dd/MM/yyyy HH:mm}",
                            dto.VersionNumero, dto.TramiteId, dto.OrdenId, dto.FechaGeneracion),
                        false, "18", "475569", JustificationValues.Left));
                    body.Append(CrearParrafo(" ", false, "12", "000000", JustificationValues.Left));

                    // Tabla datos generales
                    var tblGeneral = CrearTabla(new[] { 3200, 6900 });
                    AgregarFilaTabla(tblGeneral, new[] { "Cliente / Razón Social", dto.ClienteNombre ?? "" }, true);
                    AgregarFilaTabla(tblGeneral, new[] { "RUC / Identificación", dto.ClienteIdentificacion ?? "" }, false);
                    AgregarFilaTabla(tblGeneral, new[] { "Servicio", dto.ServicioId + " - " + (dto.ServicioDescripcion ?? "") }, false);
                    AgregarFilaTabla(tblGeneral, new[] { "Proceso / Venta", (dto.Proceso ?? "") + " (Venta #" + dto.VentaId + ")" }, false);
                    AgregarFilaTabla(tblGeneral, new[] { "Preparado por (Cobranzas)", dto.PreparadoPorNombre ?? "Sistema CRM" }, false);
                    body.Append(tblGeneral);
                    body.Append(CrearParrafo(" ", false, "12", "000000", JustificationValues.Left));

                    // Tabla valores SRI y liquidación
                    body.Append(CrearParrafo("1. RESUMEN DE RESOLUCIÓN SRI Y CÁLCULO DE LIQUIDACIÓN", true, "20", "1E3A8A", JustificationValues.Left));
                    var tblResumen = CrearTabla(new[] { 6500, 3600 });
                    AgregarFilaTabla(tblResumen, new[] { "Concepto", "Valor (USD)" }, true);
                    AgregarFilaTabla(tblResumen, new[] { "Valor solicitado ante el SRI", Money(dto.ValorSolicitadoSri) }, false);
                    AgregarFilaTabla(tblResumen, new[] { "Valor aprobado SRI", Money(dto.ValorAprobadoSri) }, false);
                    AgregarFilaTabla(tblResumen, new[] { "Valor neto acreditado SRI", Money(dto.ValorNetoSri) }, false);
                    AgregarFilaTabla(tblResumen, new[] { string.Format(CulturaEs, "Honorarios pactados ({0:N2}%)", dto.PorcentajeHonorarios), Money(dto.HonorariosTotales) }, false);
                    AgregarFilaTabla(tblResumen, new[] { "Descuento autorizado", Money(dto.DescuentoMonto) }, false);
                    AgregarFilaTabla(tblResumen, new[] { "Pagos previos recibidos", Money(dto.PagosPrevios) }, false);
                    AgregarFilaTabla(tblResumen, new[] { "Saldo honorario pendiente antes de otras deudas", Money(dto.SaldoHonorarioBase) }, false);
                    AgregarFilaTabla(tblResumen, new[] { "Total cartera / deudas propuestas a compensar", Money(dto.TotalDeudasCompensar) }, false);
                    AgregarFilaTabla(tblResumen, new[] { "VALOR NETO A TRANSFERIR AL CLIENTE", Money(dto.ValorNetoTransferir) }, true);
                    body.Append(tblResumen);
                    body.Append(CrearParrafo(" ", false, "12", "000000", JustificationValues.Left));

                    // Tabla detalle de deudas propuestas
                    body.Append(CrearParrafo("2. DETALLE DE DOCUMENTOS DE CARTERA PROPUESTOS A COMPENSAR", true, "20", "1E3A8A", JustificationValues.Left));
                    if (dto.Deudas != null && dto.Deudas.Count > 0)
                    {
                        var tblDeudas = CrearTabla(new[] { 2500, 3100, 1500, 1500, 1500 });
                        AgregarFilaTabla(tblDeudas, new[] { "Documento", "Concepto", "Saldo previo", "A compensar", "Saldo posterior" }, true);
                        foreach (var d in dto.Deudas)
                        {
                            AgregarFilaTabla(tblDeudas, new[]
                            {
                                (d.NumeroDocumento ?? ("DOC #" + d.IdDocumentoCartera)) + (d.EsDeudaPrincipal ? " (Principal)" : ""),
                                string.IsNullOrWhiteSpace(d.Concepto) ? "Cartera CRM" : d.Concepto,
                                Money(d.SaldoAntes),
                                Money(d.MontoACompensar),
                                Money(d.SaldoDespues)
                            }, false);
                        }
                        body.Append(tblDeudas);
                    }
                    else
                    {
                        body.Append(CrearParrafo("No se registran documentos de cartera adicionales a compensar.", false, "18", "334155", JustificationValues.Left));
                    }
                    body.Append(CrearParrafo(" ", false, "12", "000000", JustificationValues.Left));

                    // Cuenta bancaria
                    body.Append(CrearParrafo("3. DATOS BANCARIOS DEL BENEFICIARIO", true, "20", "1E3A8A", JustificationValues.Left));
                    var tblBanco = CrearTabla(new[] { 3400, 6700 });
                    AgregarFilaTabla(tblBanco, new[] { "Institución financiera", dto.BancoBeneficiario ?? "" }, false);
                    AgregarFilaTabla(tblBanco, new[] { "Tipo de cuenta", dto.TipoCuentaBeneficiario ?? "" }, false);
                    AgregarFilaTabla(tblBanco, new[] { "Número de cuenta", dto.NumeroCuentaBeneficiario ?? "" }, false);
                    AgregarFilaTabla(tblBanco, new[] { "Titular / RUC-Cédula", (dto.ClienteNombre ?? "") + " — " + (dto.ClienteIdentificacion ?? "") }, false);
                    body.Append(tblBanco);

                    if (!string.IsNullOrWhiteSpace(dto.ObservacionCobranza))
                    {
                        body.Append(CrearParrafo(" ", false, "10", "000000", JustificationValues.Left));
                        body.Append(CrearParrafo("Observaciones: " + dto.ObservacionCobranza.Trim(), false, "18", "334155", JustificationValues.Left));
                    }

                    body.Append(CrearParrafo(" ", false, "14", "000000", JustificationValues.Left));
                    body.Append(CrearParrafo(
                        "Nota operativa: Esta liquidación adquiere firmeza únicamente tras la aceptación expresa del cliente registrada por el área Comercial. La compensación en cartera se ejecutará tras dicha aceptación y el pago bancario quedará sujeto a verificación y confirmación de Contabilidad.",
                        false, "16", "475569", JustificationValues.Both));

                    body.Append(secProps);
                    mainPart.Document.Save();
                }
                return ms.ToArray();
            }
        }

        private static string Money(decimal valor)
        {
            return "USD " + valor.ToString("N2", CulturaEs);
        }

        private static Paragraph CrearParrafo(string texto, bool negrita, string fontSizeHalfPoints, string colorHex, JustificationValues align)
        {
            var rPr = new RunProperties(
                new RunFonts { Ascii = "Calibri", HighAnsi = "Calibri" },
                new FontSize { Val = fontSizeHalfPoints },
                new Color { Val = colorHex });
            if (negrita) rPr.Append(new Bold());

            return new Paragraph(
                new ParagraphProperties(
                    new SpacingBetweenLines { Before = "40", After = "60" },
                    new Justification { Val = align }),
                new Run(rPr, new Text(texto ?? string.Empty) { Space = SpaceProcessingModeValues.Preserve }));
        }

        private static Table CrearTabla(int[] colWidths)
        {
            var props = new TableProperties(
                new TableBorders(
                    new TopBorder { Val = BorderValues.Single, Size = 4, Color = "CBD5E1" },
                    new BottomBorder { Val = BorderValues.Single, Size = 4, Color = "CBD5E1" },
                    new LeftBorder { Val = BorderValues.Single, Size = 4, Color = "CBD5E1" },
                    new RightBorder { Val = BorderValues.Single, Size = 4, Color = "CBD5E1" },
                    new InsideHorizontalBorder { Val = BorderValues.Single, Size = 4, Color = "E2E8F0" },
                    new InsideVerticalBorder { Val = BorderValues.Single, Size = 4, Color = "E2E8F0" }),
                new TableWidth { Width = "5000", Type = TableWidthUnitValues.Pct });

            var grid = new TableGrid();
            foreach (int w in colWidths)
                grid.Append(new GridColumn { Width = w.ToString(CultureInfo.InvariantCulture) });

            var tbl = new Table();
            tbl.Append(props);
            tbl.Append(grid);
            return tbl;
        }

        private static void AgregarFilaTabla(Table tbl, string[] valores, bool destacar)
        {
            var row = new TableRow();
            foreach (string v in valores)
            {
                var cellProps = new TableCellProperties(
                    new TableCellMargin(
                        new TopMargin { Width = "80", Type = TableWidthUnitValues.Dxa },
                        new BottomMargin { Width = "80", Type = TableWidthUnitValues.Dxa },
                        new LeftMargin { Width = "110", Type = TableWidthUnitValues.Dxa },
                        new RightMargin { Width = "110", Type = TableWidthUnitValues.Dxa }));
                if (destacar)
                    cellProps.Append(new Shading { Val = ShadingPatternValues.Clear, Color = "auto", Fill = "EFF6FF" });

                var cell = new TableCell(
                    cellProps,
                    CrearParrafo(v ?? string.Empty, destacar, "18", destacar ? "1E3A8A" : "0F172A", JustificationValues.Left));
                row.Append(cell);
            }
            tbl.Append(row);
        }

        private static bool IntentarExportarConWordCom(string docxPath, string pdfPath)
        {
            Type wordType = Type.GetTypeFromProgID("Word.Application");
            if (wordType == null) return false;

            lock (WordLock)
            {
                object wordApp = null;
                object documents = null;
                object doc = null;
                try
                {
                    wordApp = Activator.CreateInstance(wordType);
                    wordType.InvokeMember("Visible", BindingFlags.SetProperty, null, wordApp, new object[] { false });
                    wordType.InvokeMember("DisplayAlerts", BindingFlags.SetProperty, null, wordApp, new object[] { 0 });
                    documents = wordType.InvokeMember("Documents", BindingFlags.GetProperty, null, wordApp, null);
                    doc = documents.GetType().InvokeMember("Open", BindingFlags.InvokeMethod, null, documents,
                        new object[] { docxPath, false, true });
                    doc.GetType().InvokeMember("ExportAsFixedFormat", BindingFlags.InvokeMethod, null, doc,
                        new object[] { pdfPath, 17 });
                    doc.GetType().InvokeMember("Close", BindingFlags.InvokeMethod, null, doc, new object[] { false });
                    doc = null;
                    wordType.InvokeMember("Quit", BindingFlags.InvokeMethod, null, wordApp, new object[] { false });
                    wordApp = null;
                    return File.Exists(pdfPath);
                }
                catch
                {
                    return false;
                }
                finally
                {
                    if (doc != null)
                    {
                        try { doc.GetType().InvokeMember("Close", BindingFlags.InvokeMethod, null, doc, new object[] { false }); } catch { }
                        try { Marshal.ReleaseComObject(doc); } catch { }
                    }
                    if (documents != null)
                    {
                        try { Marshal.ReleaseComObject(documents); } catch { }
                    }
                    if (wordApp != null)
                    {
                        try { wordType.InvokeMember("Quit", BindingFlags.InvokeMethod, null, wordApp, new object[] { false }); } catch { }
                        try { Marshal.ReleaseComObject(wordApp); } catch { }
                    }
                }
            }
        }

        private static byte[] ConstruirPdfRespaldo(LiquidacionIvaPdfDto dto)
        {
            var lineas = new List<Tuple<string, bool, float>>
            {
                Tuple.Create("NUMEROS ASESORIA LEGAL Y TRIBUTARIA", true, 12f),
                Tuple.Create("LIQUIDACION FORMAL AL CLIENTE - DEVOLUCION RETENCION IVA", true, 11f),
                Tuple.Create(string.Format(CulturaEs, "Version v{0} | Tramite #{1} | Orden #{2} | Venta #{3}",
                    dto.VersionNumero, dto.TramiteId, dto.OrdenId, dto.VentaId), false, 9.5f),
                Tuple.Create("Fecha: " + dto.FechaGeneracion.ToString("dd/MM/yyyy HH:mm", CulturaEs), false, 9.5f),
                Tuple.Create("", false, 6f),
                Tuple.Create("DATOS DEL CLIENTE", true, 10.5f),
                Tuple.Create("Cliente: " + (dto.ClienteNombre ?? ""), false, 9.5f),
                Tuple.Create("RUC/Identificacion: " + (dto.ClienteIdentificacion ?? ""), false, 9.5f),
                Tuple.Create("Servicio: " + dto.ServicioId + " - " + (dto.ServicioDescripcion ?? ""), false, 9.5f),
                Tuple.Create("Proceso: " + (dto.Proceso ?? ""), false, 9.5f),
                Tuple.Create("", false, 6f),
                Tuple.Create("RESUMEN DE LIQUIDACION", true, 10.5f),
                Tuple.Create("Valor solicitado SRI: " + Money(dto.ValorSolicitadoSri), false, 9.5f),
                Tuple.Create("Valor aprobado SRI: " + Money(dto.ValorAprobadoSri), false, 9.5f),
                Tuple.Create("Valor neto SRI: " + Money(dto.ValorNetoSri), false, 9.5f),
                Tuple.Create(string.Format(CulturaEs, "Honorarios ({0:N2}%): {1}", dto.PorcentajeHonorarios, Money(dto.HonorariosTotales)), false, 9.5f),
                Tuple.Create("Descuento: " + Money(dto.DescuentoMonto), false, 9.5f),
                Tuple.Create("Pagos previos: " + Money(dto.PagosPrevios), false, 9.5f),
                Tuple.Create("Saldo honorario base: " + Money(dto.SaldoHonorarioBase), false, 9.5f),
                Tuple.Create("Total deudas a compensar: " + Money(dto.TotalDeudasCompensar), false, 9.5f),
                Tuple.Create("NETO A TRANSFERIR AL CLIENTE: " + Money(dto.ValorNetoTransferir), true, 10.5f),
                Tuple.Create("", false, 6f),
                Tuple.Create("CUENTA BANCARIA BENEFICIARIA", true, 10.5f),
                Tuple.Create("Banco: " + (dto.BancoBeneficiario ?? ""), false, 9.5f),
                Tuple.Create("Tipo cuenta: " + (dto.TipoCuentaBeneficiario ?? ""), false, 9.5f),
                Tuple.Create("Numero cuenta: " + (dto.NumeroCuentaBeneficiario ?? ""), false, 9.5f),
                Tuple.Create("", false, 6f),
                Tuple.Create("DEUDAS PROPUESTAS A COMPENSAR", true, 10.5f)
            };

            if (dto.Deudas != null && dto.Deudas.Count > 0)
            {
                foreach (var d in dto.Deudas)
                {
                    lineas.Add(Tuple.Create(
                        string.Format(CulturaEs, "- {0} | Previo: {1} | Compensar: {2} | Posterior: {3}",
                            d.NumeroDocumento ?? ("DOC #" + d.IdDocumentoCartera),
                            Money(d.SaldoAntes),
                            Money(d.MontoACompensar),
                            Money(d.SaldoDespues)),
                        false, 9f));
                }
            }
            else
            {
                lineas.Add(Tuple.Create("- Sin documentos adicionales de cartera.", false, 9f));
            }

            return RenderPdfWinAnsi(lineas);
        }

        private static byte[] RenderPdfWinAnsi(List<Tuple<string, bool, float>> bloques)
        {
            Encoding win1252 = Encoding.GetEncoding(1252);
            var paginas = new List<StringBuilder>();
            var actual = new StringBuilder();
            float y = 760f;
            const float margenIzq = 54f;
            const float margenInf = 60f;
            const int maxChars = 90;

            Action nuevaPagina = () =>
            {
                if (actual.Length > 0) paginas.Add(actual);
                actual = new StringBuilder();
                y = 760f;
            };

            foreach (var b in bloques)
            {
                if (string.IsNullOrEmpty(b.Item1))
                {
                    y -= b.Item3;
                    if (y < margenInf) nuevaPagina();
                    continue;
                }
                string font = b.Item2 ? "/F2" : "/F1";
                float size = b.Item3;
                float step = size + 4f;
                foreach (string linea in EnvolverTexto(b.Item1, maxChars))
                {
                    if (y < margenInf) nuevaPagina();
                    actual.AppendFormat(CultureInfo.InvariantCulture,
                        "BT {0} {1:0.##} Tf {2:0.##} {3:0.##} Td ({4}) Tj ET\n",
                        font, size, margenIzq, y, EscaparPdf(linea));
                    y -= step;
                }
            }
            if (actual.Length > 0) paginas.Add(actual);

            using (var ms = new MemoryStream())
            {
                Action<string> write = s =>
                {
                    byte[] bytes = win1252.GetBytes(s);
                    ms.Write(bytes, 0, bytes.Length);
                };

                var offsets = new List<long> { 0L };
                write("%PDF-1.4\n");
                int total = paginas.Count;
                const int objCatalog = 1, objPages = 2, objF1 = 3, objF2 = 4, firstPageObj = 5;

                offsets.Add(ms.Position);
                write(string.Format("{0} 0 obj\n<< /Type /Catalog /Pages {1} 0 R >>\nendobj\n", objCatalog, objPages));

                var kids = new List<string>();
                for (int i = 0; i < total; i++) kids.Add((firstPageObj + (i * 2)) + " 0 R");
                offsets.Add(ms.Position);
                write(string.Format("{0} 0 obj\n<< /Type /Pages /Kids [{1}] /Count {2} >>\nendobj\n", objPages, string.Join(" ", kids), total));

                offsets.Add(ms.Position);
                write(string.Format("{0} 0 obj\n<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica /Encoding /WinAnsiEncoding >>\nendobj\n", objF1));
                offsets.Add(ms.Position);
                write(string.Format("{0} 0 obj\n<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica-Bold /Encoding /WinAnsiEncoding >>\nendobj\n", objF2));

                for (int i = 0; i < total; i++)
                {
                    int objPage = firstPageObj + (i * 2);
                    int objContent = objPage + 1;
                    byte[] streamBytes = win1252.GetBytes(paginas[i].ToString());

                    offsets.Add(ms.Position);
                    write(string.Format("{0} 0 obj\n<< /Type /Page /Parent {1} 0 R /MediaBox [0 0 595 842] /Resources << /Font << /F1 {2} 0 R /F2 {3} 0 R >> >> /Contents {4} 0 R >>\nendobj\n",
                        objPage, objPages, objF1, objF2, objContent));

                    offsets.Add(ms.Position);
                    write(string.Format("{0} 0 obj\n<< /Length {1} >>\nstream\n", objContent, streamBytes.Length));
                    ms.Write(streamBytes, 0, streamBytes.Length);
                    write("\nendstream\nendobj\n");
                }

                long xrefPos = ms.Position;
                write(string.Format("xref\n0 {0}\n0000000000 65535 f \n", offsets.Count));
                for (int i = 1; i < offsets.Count; i++)
                    write(string.Format("{0:D10} 00000 n \n", offsets[i]));

                write(string.Format("trailer\n<< /Size {0} /Root {1} 0 R >>\nstartxref\n{2}\n%%EOF\n", offsets.Count, objCatalog, xrefPos));
                return ms.ToArray();
            }
        }

        private static IEnumerable<string> EnvolverTexto(string texto, int maxChars)
        {
            var palabras = texto.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            var actual = new StringBuilder();
            foreach (string p in palabras)
            {
                if (actual.Length > 0 && actual.Length + 1 + p.Length > maxChars)
                {
                    yield return actual.ToString();
                    actual.Clear();
                }
                if (actual.Length > 0) actual.Append(' ');
                actual.Append(p);
            }
            if (actual.Length > 0) yield return actual.ToString();
        }

        private static string EscaparPdf(string texto)
        {
            return (texto ?? string.Empty)
                .Replace("\\", "\\\\")
                .Replace("(", "\\(")
                .Replace(")", "\\)");
        }
    }
}
