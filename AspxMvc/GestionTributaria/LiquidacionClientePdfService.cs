using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.Drawing;
using System.Drawing.Imaging;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Web.Hosting;

namespace AspxMvc.GestionTributaria
{
    public sealed class LiquidacionDocumentoServicioItem
    {
        public int IdDocumentoCartera { get; set; }
        public bool EsServicioPrincipal { get; set; }
        public string Codigo { get; set; }
        public string NombreServicio { get; set; }
        public string Periodo { get; set; }
        public decimal ValorTotal { get; set; }
        public decimal PagosPrevios { get; set; }
        public decimal Valor { get; set; }
    }

    public sealed class LiquidacionDocumentoDto
    {
        public int TramiteId { get; set; }
        public int ClienteId { get; set; }
        public string CodigoCliente { get; set; }
        public string NumeroLiquidacion { get; set; }
        public string CodigoProceso { get; set; }
        public string TramiteSri { get; set; }
        public string ClienteNombreCompleto { get; set; }
        public string ClienteIdentificacion { get; set; }
        public string NumeroResolucion { get; set; }
        public DateTime? FechaResolucion { get; set; }
        public string FormaPago { get; set; }
        public string NumeroNotaCredito { get; set; }
        public string CodigoEndoso { get; set; }
        public bool EsLiquidacionIva { get; set; }
        public bool LiquidacionPreparada { get; set; }
        public string EstadoCalculado { get; set; }
        public DateTime FechaEmision { get; set; }

        // Desglose económico (copiado exactamente desde NotasNegociacionesService.CalcularImportesLiquidacion)
        public decimal ValorSolicitadoSri { get; set; }
        public decimal ValorFavorSri { get; set; }
        public decimal InteresAFavor { get; set; }
        public decimal ValorNotaCredito { get; set; }
        public decimal CompensacionOficialSri { get; set; }
        public decimal NetoSri { get; set; }
        public decimal TasaDescuento { get; set; }
        public decimal DescuentoEndosoBolsa { get; set; }
        public decimal SubtotalParaReembolso { get; set; }

        // Descuentos de NÚMEROS ASESORES diferenciados
        public decimal PorcentajeComision { get; set; }
        public decimal ServicioPrincipalTotal { get; set; }
        public decimal ServicioPrincipalPagos { get; set; }
        public decimal TotalServicioPrincipal { get; set; }
        public decimal TotalOtrasDeudas { get; set; }
        public decimal TotalServiciosDescontar { get; set; }

        public decimal SubtotalFinal { get; set; }
        public decimal LiquidoATransferir { get; set; }
        public bool AplicaAjusteLegacySubtotal { get; set; }

        // Cuenta bancaria y texto institucional
        public string BancoBeneficiario { get; set; }
        public string TipoCuentaBeneficiario { get; set; }
        public string NumeroCuentaBeneficiario { get; set; }
        public string TextoAceptacion { get; set; }

        public List<LiquidacionDocumentoServicioItem> Servicios { get; set; }

        public LiquidacionDocumentoDto()
        {
            Servicios = new List<LiquidacionDocumentoServicioItem>();
            TextoAceptacion = LiquidacionClientePdfService.TextoAceptacionInstitucional;
            FechaEmision = DateTime.Now;
        }
    }

    /// <summary>
    /// Construye el modelo de documento de liquidación al cliente y genera su versión PDF en formato A4,
    /// reutilizando exclusivamente los cálculos vigentes de NotasNegociacionesService sin alterar estados ni BD.
    /// </summary>
    public static class LiquidacionClientePdfService
    {
        public const string TextoAceptacionInstitucional =
            "El envío de sus datos bancarios representa la aceptación de la liquidación de su devolución.";

        private static readonly CultureInfo CulturaMoneda = CultureInfo.InvariantCulture;

        private sealed class InfoDocumentoCarteraBd
        {
            public string Codigo { get; set; }
            public string NombreServicio { get; set; }
            public string Periodo { get; set; }
        }

        public static LiquidacionDocumentoDto ConstruirDocumentoDesdeTramite(int tramiteId)
        {
            if (tramiteId <= 0)
                throw new InvalidOperationException("Identificador de trámite no válido.");

            var dto = NotasNegociacionesService.ObtenerDetalle(tramiteId);
            if (dto == null)
                throw new InvalidOperationException("No se encontró la liquidación para el trámite #" + tramiteId + ".");

            return ConstruirDocumentoDesdeDto(dto, true);
        }

        public static LiquidacionDocumentoDto ConstruirDocumentoDesdeDto(
            NotasNegociacionesService.NotaNegociacionDto dto,
            bool enriquecerDesdeBd = true,
            IList<DeudaCarteraItem> deudasOverride = null)
        {
            if (dto == null) throw new ArgumentNullException("dto");

            // Reutiliza obligatoriamente el cálculo oficial sin duplicar fórmulas.
            var deudasParaCalculo = deudasOverride
                ?? (dto.ValorPendienteNumeros <= 0m && dto.DeudasCartera != null && dto.DeudasCartera.Count > 0
                    ? dto.DeudasCartera
                    : null);
            NotasNegociacionesService.RecalcularDetalleDesdeEstadoActual(dto, deudasParaCalculo);

            string numeroLiquidacion = ResolverNumeroLiquidacion(dto);
            string codigoCliente = !string.IsNullOrWhiteSpace(dto.CodigoCliente)
                ? dto.CodigoCliente.Trim()
                : (dto.ClienteId > 0 ? dto.ClienteId.ToString(CultureInfo.InvariantCulture) : string.Empty);

            decimal totalServicios = Math.Round(dto.ValorComision + dto.ValorPendienteNumeros, 2, MidpointRounding.AwayFromZero);
            bool ajusteLegacy = !dto.EsLiquidacionIva && Math.Round(dto.SubtotalALiquidar - dto.ValorComision, 2, MidpointRounding.AwayFromZero) != dto.Subtotal;

            var doc = new LiquidacionDocumentoDto
            {
                TramiteId = dto.TramiteId,
                ClienteId = dto.ClienteId,
                CodigoCliente = codigoCliente,
                NumeroLiquidacion = numeroLiquidacion,
                CodigoProceso = dto.CodigoProceso ?? string.Empty,
                TramiteSri = dto.TramiteSri ?? string.Empty,
                ClienteNombreCompleto = (dto.Cliente ?? string.Empty).Trim(),
                ClienteIdentificacion = (dto.Identificacion ?? string.Empty).Trim(),
                NumeroResolucion = (dto.NumeroResolucion ?? string.Empty).Trim(),
                FechaResolucion = dto.FechaResolucion,
                FormaPago = (dto.FormaPago ?? string.Empty).Trim(),
                NumeroNotaCredito = (dto.NumeroNotaCredito ?? string.Empty).Trim(),
                CodigoEndoso = (dto.CodigoEndoso ?? string.Empty).Trim(),
                EsLiquidacionIva = dto.EsLiquidacionIva,
                LiquidacionPreparada = dto.LiquidacionPreparada,
                EstadoCalculado = dto.Estado ?? "PENDIENTE",
                FechaEmision = AutorizacionNegociacionPdfService.ObtenerFechaLocalEcuador(),
                ValorSolicitadoSri = dto.ValorSolicitado,
                ValorFavorSri = dto.ValorResolucion,
                InteresAFavor = dto.Interes,
                ValorNotaCredito = dto.TotalConIntereses,
                CompensacionOficialSri = dto.DeudaCompensada,
                NetoSri = dto.NetoSri,
                TasaDescuento = dto.TasaDescuento,
                DescuentoEndosoBolsa = dto.ValorDescuento,
                SubtotalParaReembolso = dto.SubtotalALiquidar,
                PorcentajeComision = dto.PorcentajeComision,
                ServicioPrincipalTotal = dto.ValorServicio,
                ServicioPrincipalPagos = dto.PagosServicio,
                TotalServicioPrincipal = dto.ValorComision,
                TotalOtrasDeudas = dto.ValorPendienteNumeros,
                TotalServiciosDescontar = totalServicios,
                SubtotalFinal = dto.Subtotal,
                LiquidoATransferir = dto.LiquidoATransferir,
                AplicaAjusteLegacySubtotal = ajusteLegacy,
                BancoBeneficiario = (dto.Banco ?? string.Empty).Trim(),
                TipoCuentaBeneficiario = (dto.TipoCuenta ?? string.Empty).Trim(),
                NumeroCuentaBeneficiario = (dto.NumeroCuenta ?? string.Empty).Trim(),
                TextoAceptacion = TextoAceptacionInstitucional
            };

            string nombrePrincipal = !string.IsNullOrWhiteSpace(dto.ServicioDescripcion)
                ? dto.ServicioDescripcion.Trim()
                : (!string.IsNullOrWhiteSpace(dto.TipoTramite) ? dto.TipoTramite.Trim() : string.Empty);

            if (!string.IsNullOrWhiteSpace(nombrePrincipal) || dto.ValorServicio > 0m || dto.ValorComision > 0m)
            {
                string codigoPrincipal = !string.IsNullOrWhiteSpace(dto.ProcesoVenta)
                    ? dto.ProcesoVenta.Trim()
                    : (!string.IsNullOrWhiteSpace(dto.CodigoProceso) ? dto.CodigoProceso.Trim() : string.Empty);

                doc.Servicios.Add(new LiquidacionDocumentoServicioItem
                {
                    IdDocumentoCartera = 0,
                    EsServicioPrincipal = true,
                    Codigo = codigoPrincipal,
                    NombreServicio = string.IsNullOrWhiteSpace(nombrePrincipal) ? "SERVICIO PRINCIPAL DEL TRÁMITE" : nombrePrincipal,
                    Periodo = (dto.PeriodoFiscal ?? string.Empty).Trim(),
                    ValorTotal = dto.ValorServicio,
                    PagosPrevios = dto.PagosServicio,
                    Valor = dto.ValorComision
                });
            }

            var deudas = dto.DeudasCartera ?? new List<DeudaCarteraItem>();
            Dictionary<int, InfoDocumentoCarteraBd> infoPorDoc = enriquecerDesdeBd
                ? ConsultarInfoDocumentosCartera(deudas)
                : new Dictionary<int, InfoDocumentoCarteraBd>();

            foreach (var deuda in deudas)
            {
                if (deuda == null) continue;
                InfoDocumentoCarteraBd info = null;
                if (deuda.IdDocumentoCartera > 0)
                    infoPorDoc.TryGetValue(deuda.IdDocumentoCartera, out info);

                string codigo = info != null && !string.IsNullOrWhiteSpace(info.Codigo)
                    ? info.Codigo
                    : (deuda.NumeroDocumento ?? string.Empty).Trim();

                string nombre = info != null && !string.IsNullOrWhiteSpace(info.NombreServicio)
                    ? info.NombreServicio
                    : (deuda.Servicio ?? string.Empty).Trim();

                string periodo = info != null && !string.IsNullOrWhiteSpace(info.Periodo)
                    ? info.Periodo
                    : string.Empty;

                doc.Servicios.Add(new LiquidacionDocumentoServicioItem
                {
                    IdDocumentoCartera = deuda.IdDocumentoCartera,
                    EsServicioPrincipal = false,
                    Codigo = codigo,
                    NombreServicio = string.IsNullOrWhiteSpace(nombre) ? "SERVICIO / DEUDA DE CARTERA" : nombre,
                    Periodo = periodo,
                    ValorTotal = deuda.Monto,
                    PagosPrevios = 0m,
                    Valor = deuda.Monto
                });
            }

            return doc;
        }

        internal static string ResolverNumeroLiquidacion(NotasNegociacionesService.NotaNegociacionDto dto)
        {
            if (!string.IsNullOrWhiteSpace(dto.LiquidacionId))
                return dto.LiquidacionId.Trim();
            if (dto.LiquidacionComercialId > 0)
                return "LIQ-" + dto.LiquidacionComercialId.ToString("D6", CultureInfo.InvariantCulture);
            if (!string.IsNullOrWhiteSpace(dto.CodigoProceso))
                return dto.CodigoProceso.Trim();
            return "TRM-" + dto.TramiteId.ToString("D6", CultureInfo.InvariantCulture);
        }

        private static Dictionary<int, InfoDocumentoCarteraBd> ConsultarInfoDocumentosCartera(IEnumerable<DeudaCarteraItem> deudas)
        {
            var resultado = new Dictionary<int, InfoDocumentoCarteraBd>();
            if (deudas == null) return resultado;

            var ids = deudas.Where(d => d != null && d.IdDocumentoCartera > 0)
                            .Select(d => d.IdDocumentoCartera)
                            .Distinct()
                            .ToList();
            if (ids.Count == 0) return resultado;

            try
            {
                using (var cn = new SqlConnection(NotasNegociacionesService.CadenaConexion))
                {
                    cn.Open();
                    var parametros = new List<string>();
                    using (var cmd = new SqlCommand())
                    {
                        cmd.Connection = cn;
                        for (int i = 0; i < ids.Count; i++)
                        {
                            string p = "@id" + i.ToString(CultureInfo.InvariantCulture);
                            parametros.Add(p);
                            cmd.Parameters.Add(p, SqlDbType.Int).Value = ids[i];
                        }

                        cmd.CommandText = @"
SELECT
    d.IdDocumentoCartera,
    COALESCE(NULLIF(LTRIM(RTRIM(cs.proceso)), ''), NULLIF(LTRIM(RTRIM(d.NumeroDocumento)), ''), '') AS CodigoRef,
    ISNULL(NULLIF(LTRIM(RTRIM(s.descripcion)), ''), '') AS NombreServicio,
    CASE
        WHEN NULLIF(LTRIM(RTRIM(cs.anio)), '') IS NOT NULL THEN
            CASE
                WHEN NULLIF(LTRIM(RTRIM(cs.anioHasta)), '') IS NULL OR LTRIM(RTRIM(cs.anio)) = LTRIM(RTRIM(cs.anioHasta))
                    THEN LTRIM(RTRIM(cs.anio))
                ELSE LTRIM(RTRIM(cs.anio)) + ' - ' + LTRIM(RTRIM(cs.anioHasta))
            END
        ELSE ''
    END AS Periodo
FROM dbo.CobranzaDocumento d WITH (NOLOCK)
LEFT JOIN dbo.GTCLIENTESSERVICIOS cs WITH (NOLOCK)
    ON d.OrigenDocumento = 'GTCLIENTESSERVICIOS' AND cs.sec = d.IdOrigen
LEFT JOIN dbo.GTSERVICIOS s WITH (NOLOCK)
    ON s.idServicio = cs.idServicio
WHERE d.IdDocumentoCartera IN (" + string.Join(", ", parametros) + ");";

                        using (var rd = cmd.ExecuteReader())
                        {
                            while (rd.Read())
                            {
                                int id = Convert.ToInt32(rd["IdDocumentoCartera"], CultureInfo.InvariantCulture);
                                resultado[id] = new InfoDocumentoCarteraBd
                                {
                                    Codigo = Convert.ToString(rd["CodigoRef"]).Trim(),
                                    NombreServicio = Convert.ToString(rd["NombreServicio"]).Trim(),
                                    Periodo = Convert.ToString(rd["Periodo"]).Trim()
                                };
                            }
                        }
                    }
                }
            }
            catch
            {
                // Si falla la consulta de enriquecimiento, se mantienen los datos originales sin fallar ni inventar valores.
            }

            return resultado;
        }

        public static string FormatearMoneda(decimal valor)
        {
            return "$ " + valor.ToString("N2", CulturaMoneda);
        }

        public static string GenerarNombreArchivoPdf(LiquidacionDocumentoDto doc)
        {
            if (doc == null) return "Liquidacion.pdf";
            string num = LimpiarNombreArchivo(doc.NumeroLiquidacion);
            string cli = LimpiarNombreArchivo(doc.ClienteNombreCompleto);
            if (cli.Length > 45) cli = cli.Substring(0, 45).TrimEnd('_', '-');
            if (string.IsNullOrEmpty(num)) num = doc.TramiteId.ToString(CultureInfo.InvariantCulture);
            return string.IsNullOrEmpty(cli)
                ? "Liquidacion_" + num + ".pdf"
                : "Liquidacion_" + num + "_" + cli + ".pdf";
        }

        private static string LimpiarNombreArchivo(string valor)
        {
            if (string.IsNullOrWhiteSpace(valor)) return string.Empty;
            var sb = new StringBuilder();
            foreach (char c in valor.Trim())
            {
                if (char.IsLetterOrDigit(c) || c == '-' || c == '_') sb.Append(c);
                else if (char.IsWhiteSpace(c)) sb.Append('_');
            }
            return sb.ToString().Trim('_');
        }

        // ====================================================================
        // GENERADOR PDF A4 CORPORATIVO (MULTI-PÁGINA, SIN DEPENDENCIAS COM)
        // ====================================================================
        private sealed class PdfLogoData
        {
            public byte[] JpegBytes { get; set; }
            public int PixelWidth { get; set; }
            public int PixelHeight { get; set; }
        }

        private sealed class PdfCursor
        {
            public List<StringBuilder> Pages { get; set; }
            public StringBuilder S { get; set; }
            public float Y { get; set; }
            public float MarginL { get; set; }
            public float ContentW { get; set; }
            public float TopStartY { get; set; }
            public float BottomLimit { get; set; }
            public LiquidacionDocumentoDto Doc { get; set; }

            public void NuevaPagina()
            {
                if (S != null && S.Length > 0) Pages.Add(S);
                S = new StringBuilder();
                Y = TopStartY;
                DibujarEncabezadoCompactoContinuacion(this);
            }
        }

        public static byte[] GenerarPdf(LiquidacionDocumentoDto doc)
        {
            if (doc == null) throw new ArgumentNullException("doc");

            const float pageW = 595.28f; // A4
            const float pageH = 841.89f;
            const float marginL = 36f;
            const float marginR = 36f;
            const float contentW = pageW - marginL - marginR; // 523.28 pt
            const float topStartY = pageH - 36f;
            const float bottomLimit = 46f;

            var ctx = new PdfCursor
            {
                Pages = new List<StringBuilder>(),
                S = new StringBuilder(),
                Y = topStartY,
                MarginL = marginL,
                ContentW = contentW,
                TopStartY = topStartY,
                BottomLimit = bottomLimit,
                Doc = doc
            };

            // Encabezado limpio estilo Imagen 1 (Cliente izquierda | Liquidación Nº derecha | línea | Cod)
            DibujarEncabezadoPrincipal(ctx);

            // Bloque 1: Resumen económico
            ctx.Y -= 4f;
            if (ctx.Y - 125f < ctx.BottomLimit) ctx.NuevaPagina();
            DibujarResumenEconomico(ctx);

            // Bloque 2: Detalle de servicios y total de servicios
            ctx.Y -= 4f;
            if (ctx.Y - 60f < ctx.BottomLimit) ctx.NuevaPagina();
            DibujarSeccionServicios(ctx);

            // Bloque 3 y 4: Líquido a transferir + Aviso de aceptación (mantener juntos sin corte entre páginas)
            var lineasAcep = EnvolverPorAncho(doc.TextoAceptacion, contentW - 24f, 8.6f, false);
            float hAcep = Math.Max(46f, 24f + lineasAcep.Count * 11f);
            float hBloqueFinal = 6f + 36f + 8f + hAcep;
            if (ctx.Y - hBloqueFinal < ctx.BottomLimit) ctx.NuevaPagina();

            ctx.Y -= 6f;
            DibujarBloqueLiquido(ctx);
            ctx.Y -= 8f;
            DibujarAvisoAceptacion(ctx, lineasAcep, hAcep);

            if (ctx.S.Length > 0) ctx.Pages.Add(ctx.S);

            int totalPages = ctx.Pages.Count;
            if (totalPages > 1)
            {
                for (int i = 0; i < totalPages; i++)
                    DibujarPiePagina(ctx.Pages[i], doc, i + 1, totalPages, marginL, contentW);
            }

            return EnsamblarDocumentoPdf(ctx.Pages, null, pageW, pageH);
        }

        private static void DibujarEncabezadoPrincipal(PdfCursor ctx)
        {
            var s = ctx.S;
            var doc = ctx.Doc;
            float x = ctx.MarginL;
            float w = ctx.ContentW;

            string nombreCliente = string.IsNullOrWhiteSpace(doc.ClienteNombreCompleto) ? "—" : doc.ClienteNombreCompleto.Trim();
            var lineasNombre = EnvolverPorAncho(nombreCliente, w - 185f, 10.5f, true);
            if (lineasNombre.Count == 0) lineasNombre.Add("—");

            float ty = ctx.Y - 12f;
            foreach (string ln in lineasNombre)
            {
                Texto(s, ln, x + 2f, ty, 10.5f, true, 0.059f, 0.090f, 0.165f);
                ty -= 13f;
            }

            string lblNum = "Liquidación Nº  " + (string.IsNullOrWhiteSpace(doc.NumeroLiquidacion) ? "—" : doc.NumeroLiquidacion.Trim());
            TextoAlineadoDerecha(s, lblNum, x + w - 2f, ctx.Y - 12f, 10.2f, true, 0.059f, 0.090f, 0.165f);

            float lineY = Math.Min(ty + 4f, ctx.Y - 22f);
            LineaHorizontal(s, x, lineY, w, 1.1f, 0.059f, 0.090f, 0.165f);

            // Fila independiente de Código de cliente ("Cod    1782")
            float codY = lineY - 15f;
            Texto(s, "Cod", x + 12f, codY, 9.2f, true, 0.059f, 0.090f, 0.165f);
            Texto(s, string.IsNullOrWhiteSpace(doc.CodigoCliente) ? "—" : doc.CodigoCliente.Trim(), x + 175f, codY, 9.2f, true, 0.059f, 0.090f, 0.165f);

            ctx.Y = codY - 8f;
        }

        private static void DibujarEncabezadoCompactoContinuacion(PdfCursor ctx)
        {
            var s = ctx.S;
            var doc = ctx.Doc;
            float x = ctx.MarginL;
            float w = ctx.ContentW;
            Texto(s, (doc.ClienteNombreCompleto ?? "—").Trim(), x + 2f, ctx.Y - 11f, 8.8f, true, 0.059f, 0.090f, 0.165f);
            TextoAlineadoDerecha(s, "Liquidación Nº " + doc.NumeroLiquidacion + "  |  Cod: " + (string.IsNullOrWhiteSpace(doc.CodigoCliente) ? "—" : doc.CodigoCliente),
                x + w - 2f, ctx.Y - 11f, 8.2f, false, 0.278f, 0.333f, 0.412f);
            LineaHorizontal(s, x, ctx.Y - 17f, w, 0.8f, 0.200f, 0.255f, 0.333f);
            ctx.Y -= 24f;
        }

        private static void DibujarResumenEconomico(PdfCursor ctx)
        {
            var s = ctx.S;
            var doc = ctx.Doc;
            float x = ctx.MarginL;
            float w = ctx.ContentW;

            // (etiqueta, valor, esNegrita, esSubtotalDestacado, alternarFondo)
            var filas = new List<Tuple<string, string, bool, bool, bool>>();
            filas.Add(Tuple.Create("(+) Valor a favor aceptado por el SRI según resolución", FormatearMoneda(doc.ValorFavorSri), false, false, false));
            filas.Add(Tuple.Create("(+) Interés a favor", FormatearMoneda(doc.InteresAFavor), false, false, true));
            filas.Add(Tuple.Create("(=) Valor de la nota de crédito", FormatearMoneda(doc.ValorNotaCredito), true, false, false));

            if (doc.CompensacionOficialSri > 0m)
            {
                if (doc.EsLiquidacionIva)
                {
                    filas.Add(Tuple.Create("(-) Compensaciones oficiales aplicadas por el SRI", FormatearMoneda(doc.CompensacionOficialSri), false, false, true));
                    filas.Add(Tuple.Create("(=) Neto acreditado por el SRI", FormatearMoneda(doc.NetoSri), true, false, false));
                }
                else
                {
                    filas.Add(Tuple.Create("Compensación oficial informada en resolución SRI (referencia)", FormatearMoneda(doc.CompensacionOficialSri), false, false, true));
                }
            }

            string etiquetaBolsa = doc.TasaDescuento > 0m
                ? string.Format(CulturaMoneda, "(-) Descuento por el endoso Bolsa de Valores ({0:N2}%)", doc.TasaDescuento)
                : "(-) Descuento por el endoso Bolsa de Valores";
            filas.Add(Tuple.Create(etiquetaBolsa, FormatearMoneda(doc.DescuentoEndosoBolsa), false, false, false));
            filas.Add(Tuple.Create("(=) Subtotal para reembolso", FormatearMoneda(doc.SubtotalParaReembolso), true, !doc.AplicaAjusteLegacySubtotal, true));
            if (doc.AplicaAjusteLegacySubtotal)
                filas.Add(Tuple.Create("(=) Subtotal aplicado (regla mínima vigente del CRM)", FormatearMoneda(doc.SubtotalFinal), true, true, true));

            const float rowH = 21f;
            for (int i = 0; i < filas.Count; i++)
            {
                var f = filas[i];
                float rowBottom = ctx.Y - rowH;
                if (f.Item4)
                    RectanguloRelleno(s, x, rowBottom, w, rowH, 0.875f, 0.898f, 0.929f); // #DFE5ED
                else if (f.Item5)
                    RectanguloRelleno(s, x, rowBottom, w, rowH, 0.933f, 0.949f, 0.969f); // #EEF2F7
                else
                    RectanguloRelleno(s, x, rowBottom, w, rowH, 1f, 1f, 1f);

                if (f.Item4)
                {
                    LineaHorizontal(s, x, ctx.Y, w, 0.7f, 0.278f, 0.333f, 0.412f);
                    LineaHorizontal(s, x, rowBottom, w, 0.9f, 0.278f, 0.333f, 0.412f);
                }

                bool bold = f.Item3;
                Texto(s, f.Item1, x + 12f, rowBottom + 7f, bold ? 9.3f : 8.8f, bold, 0.059f, 0.090f, 0.165f);
                TextoAlineadoDerecha(s, f.Item2, x + w - 12f, rowBottom + 7f, bold ? 9.4f : 8.8f, bold, 0.059f, 0.090f, 0.165f);
                ctx.Y = rowBottom;
            }
        }

        private static void DibujarSeccionServicios(PdfCursor ctx)
        {
            var doc = ctx.Doc;
            float x = ctx.MarginL;
            float w = ctx.ContentW;

            const float wCod = 82f;
            const float wPer = 98f;
            const float wVal = 90f;
            float wServ = w - wCod - wPer - wVal; // ~253 pt

            DibujarCabeceraTablaServicios(ctx, wCod, wServ, wPer, wVal);

            if (doc.Servicios == null || doc.Servicios.Count == 0)
            {
                float rBottom = ctx.Y - 20f;
                RectanguloRelleno(ctx.S, x, rBottom, w, 20f, 1f, 1f, 1f);
                Texto(ctx.S, "No existen servicios ni descuentos de cartera registrados en esta liquidación.", x + 12f, rBottom + 6.5f, 8.3f, false, 0.392f, 0.455f, 0.545f);
                ctx.Y = rBottom;
            }
            else
            {
                for (int i = 0; i < doc.Servicios.Count; i++)
                {
                    var item = doc.Servicios[i];
                    string nombre = (item.NombreServicio ?? string.Empty).Trim();
                    var lineasNombre = EnvolverPorAncho(nombre, wServ - 12f, 8.2f, false);
                    if (lineasNombre.Count == 0) lineasNombre.Add("—");

                    string periodo = (item.Periodo ?? string.Empty).Trim();
                    var lineasPeriodo = string.IsNullOrWhiteSpace(periodo)
                        ? new List<string>()
                        : EnvolverPorAncho(periodo, wPer - 8f, 7.8f, false);

                    int maxLineas = Math.Max(lineasNombre.Count, Math.Max(1, lineasPeriodo.Count));
                    float rowH = Math.Max(19f, 8f + (maxLineas * 10.5f));

                    if (ctx.Y - rowH < ctx.BottomLimit + 28f)
                    {
                        ctx.NuevaPagina();
                        DibujarCabeceraTablaServicios(ctx, wCod, wServ, wPer, wVal);
                    }

                    var s = ctx.S;
                    float rowBottom = ctx.Y - rowH;
                    if (i % 2 == 1)
                        RectanguloRelleno(s, x, rowBottom, w, rowH, 0.933f, 0.949f, 0.969f); // #EEF2F7
                    else
                        RectanguloRelleno(s, x, rowBottom, w, rowH, 1f, 1f, 1f);

                    string codMostrar = string.IsNullOrWhiteSpace(item.Codigo) ? "—" : TruncarSiExcede(item.Codigo.Trim(), 14, 8.1f, false);
                    Texto(s, codMostrar, x + 12f, ctx.Y - 12.5f, 8.1f, false, 0.118f, 0.161f, 0.231f);

                    float sy = ctx.Y - 12.5f;
                    foreach (string ln in lineasNombre)
                    {
                        Texto(s, ln, x + wCod + 6f, sy, 8.2f, false, 0.059f, 0.090f, 0.165f);
                        sy -= 10.5f;
                    }

                    if (lineasPeriodo.Count > 0)
                    {
                        float py = ctx.Y - 12.5f;
                        foreach (string pl in lineasPeriodo)
                        {
                            TextoCentrado(s, pl, x + wCod + wServ + wPer / 2f, py, 7.8f, false, 0.278f, 0.333f, 0.412f);
                            py -= 10.5f;
                        }
                    }

                    TextoAlineadoDerecha(s, FormatearMoneda(item.Valor), x + w - 12f, ctx.Y - 12.5f, 8.5f, false, 0.059f, 0.090f, 0.165f);
                    ctx.Y = rowBottom;
                }
            }

            if (ctx.Y - 26f < ctx.BottomLimit)
            {
                ctx.NuevaPagina();
            }

            // Línea divisoria y total de servicios según Imagen 1
            ctx.Y -= 2f;
            LineaHorizontal(ctx.S, x, ctx.Y, w, 0.9f, 0.200f, 0.255f, 0.333f);
            float totBottom = ctx.Y - 22f;
            RectanguloRelleno(ctx.S, x, totBottom, w, 22f, 1f, 1f, 1f);
            Texto(ctx.S, "(-) Detalle de servicios de NÚMEROS ASESORES (incluye impuestos)", x + 12f, totBottom + 7.5f, 9.2f, true, 0.059f, 0.090f, 0.165f);
            TextoAlineadoDerecha(ctx.S, FormatearMoneda(doc.TotalServiciosDescontar), x + w - 12f, totBottom + 7.5f, 9.4f, true, 0.059f, 0.090f, 0.165f);
            ctx.Y = totBottom;
        }

        private static void DibujarCabeceraTablaServicios(PdfCursor ctx, float wCod, float wServ, float wPer, float wVal)
        {
            var s = ctx.S;
            float x = ctx.MarginL;
            float w = ctx.ContentW;
            const float h = 17f;
            float bottom = ctx.Y - h;

            RectanguloRelleno(s, x, bottom, w, h, 0.969f, 0.976f, 0.988f);
            LineaHorizontal(s, x, bottom, w, 0.5f, 0.796f, 0.835f, 0.882f);

            Texto(s, "Código", x + 12f, bottom + 5.5f, 7.6f, true, 0.278f, 0.333f, 0.412f);
            Texto(s, "Servicio", x + wCod + 6f, bottom + 5.5f, 7.6f, true, 0.278f, 0.333f, 0.412f);
            TextoCentrado(s, "Período", x + wCod + wServ + wPer / 2f, bottom + 5.5f, 7.6f, true, 0.278f, 0.333f, 0.412f);
            TextoAlineadoDerecha(s, "Valor", x + w - 12f, bottom + 5.5f, 7.6f, true, 0.278f, 0.333f, 0.412f);

            ctx.Y = bottom;
        }

        private static void DibujarBloqueLiquido(PdfCursor ctx)
        {
            var s = ctx.S;
            var doc = ctx.Doc;
            float x = ctx.MarginL;
            float w = ctx.ContentW;
            const float h = 36f;
            float bottom = ctx.Y - h;

            // Franja turquesa / verde azulado (#05A89B) igual a Imagen 1
            RectanguloRelleno(s, x, bottom, w, h, 0.020f, 0.659f, 0.608f);
            Texto(s, "LÍQUIDO A TRANSFERIR", x + 14f, bottom + 13.5f, 12.2f, true, 1f, 1f, 1f);
            TextoAlineadoDerecha(s, FormatearMoneda(doc.LiquidoATransferir), x + w - 14f, bottom + 12.5f, 13.8f, true, 1f, 1f, 1f);
            ctx.Y = bottom;
        }

        private static void DibujarAvisoAceptacion(PdfCursor ctx, List<string> lineasAcep, float hAcep)
        {
            var s = ctx.S;
            float x = ctx.MarginL;
            float w = ctx.ContentW;
            float bAcep = ctx.Y - hAcep;

            // Fondo amarillo claro discreto (#FEFCE8) igual a Imagen 1
            RectanguloRelleno(s, x, bAcep, w, hAcep, 0.996f, 0.988f, 0.910f);

            float ay = ctx.Y - 14f;
            foreach (string l in lineasAcep)
            {
                TextoCentrado(s, l, x + w / 2f, ay, 8.6f, false, 0.176f, 0.216f, 0.282f);
                ay -= 11f;
            }
            ctx.Y = bAcep;
        }

        private static void DibujarPiePagina(
            StringBuilder s, LiquidacionDocumentoDto doc, int paginaActual, int totalPaginas, float x, float w)
        {
            TextoAlineadoDerecha(s,
                string.Format(CultureInfo.InvariantCulture, "Liquidación Nº {0}  |  Página {1} de {2}", doc.NumeroLiquidacion, paginaActual, totalPaginas),
                x + w, 24f, 7.5f, false, 0.450f, 0.500f, 0.580f);
        }

        private static PdfLogoData CargarLogoJpeg()
        {
            try
            {
                string ruta = HostingEnvironment.MapPath("~/imagenes/numeros-logo.png");
                if (string.IsNullOrWhiteSpace(ruta) || !File.Exists(ruta))
                    ruta = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "imagenes", "numeros-logo.png");
                if (!File.Exists(ruta))
                    return null;

                using (var src = Image.FromFile(ruta))
                using (var bmp = new Bitmap(src.Width, src.Height, PixelFormat.Format24bppRgb))
                {
                    using (var g = Graphics.FromImage(bmp))
                    {
                        g.Clear(Color.White);
                        g.DrawImage(src, 0, 0, src.Width, src.Height);
                    }
                    using (var ms = new MemoryStream())
                    {
                        bmp.Save(ms, ImageFormat.Jpeg);
                        return new PdfLogoData
                        {
                            JpegBytes = ms.ToArray(),
                            PixelWidth = bmp.Width,
                            PixelHeight = bmp.Height
                        };
                    }
                }
            }
            catch
            {
                return null;
            }
        }

        private static byte[] EnsamblarDocumentoPdf(List<StringBuilder> pages, PdfLogoData logo, float pageW, float pageH)
        {
            Encoding enc = Encoding.GetEncoding(1252);
            bool tieneLogo = logo != null && logo.JpegBytes != null && logo.JpegBytes.Length > 0;

            var objetos = new List<byte[]>();
            objetos.Add(new byte[0]); // índice 0 dummy

            const int objCatalog = 1;
            const int objPages = 2;
            const int objF1 = 3; // Helvetica
            const int objF2 = 4; // Helvetica-Bold
            int objImg = tieneLogo ? 5 : 0;
            int firstPageObj = tieneLogo ? 6 : 5;

            objetos.Add(enc.GetBytes("<< /Type /Catalog /Pages 2 0 R >>")); // 1

            var kids = new List<string>();
            for (int i = 0; i < pages.Count; i++)
                kids.Add((firstPageObj + i * 2) + " 0 R");
            objetos.Add(enc.GetBytes(string.Format(CultureInfo.InvariantCulture,
                "<< /Type /Pages /Kids [{0}] /Count {1} >>", string.Join(" ", kids), pages.Count))); // 2

            objetos.Add(enc.GetBytes("<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica /Encoding /WinAnsiEncoding >>")); // 3
            objetos.Add(enc.GetBytes("<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica-Bold /Encoding /WinAnsiEncoding >>")); // 4

            if (tieneLogo)
            {
                byte[] imgHead = enc.GetBytes(string.Format(CultureInfo.InvariantCulture,
                    "<< /Type /XObject /Subtype /Image /Width {0} /Height {1} /ColorSpace /DeviceRGB /BitsPerComponent 8 /Filter /DCTDecode /Length {2} >>\nstream\n",
                    logo.PixelWidth, logo.PixelHeight, logo.JpegBytes.Length));
                byte[] imgFoot = enc.GetBytes("\nendstream");
                objetos.Add(Combinar(imgHead, logo.JpegBytes, imgFoot)); // 5
            }

            string xObjRes = tieneLogo ? " /XObject << /Im1 " + objImg + " 0 R >>" : string.Empty;

            for (int i = 0; i < pages.Count; i++)
            {
                int pageObj = firstPageObj + i * 2;
                int contentObj = pageObj + 1;

                objetos.Add(enc.GetBytes(string.Format(CultureInfo.InvariantCulture,
                    "<< /Type /Page /Parent {0} 0 R /MediaBox [0 0 {1:0.##} {2:0.##}] /Resources << /Font << /F1 {3} 0 R /F2 {4} 0 R >>{5} >> /Contents {6} 0 R >>",
                    objPages, pageW, pageH, objF1, objF2, xObjRes, contentObj)));

                byte[] streamBytes = enc.GetBytes(pages[i].ToString());
                byte[] sHead = enc.GetBytes("<< /Length " + streamBytes.Length + " >>\nstream\n");
                byte[] sFoot = enc.GetBytes("\nendstream");
                objetos.Add(Combinar(sHead, streamBytes, sFoot));
            }

            using (var ms = new MemoryStream())
            {
                byte[] header = enc.GetBytes("%PDF-1.4\n");
                ms.Write(header, 0, header.Length);

                var offsets = new long[objetos.Count];
                for (int i = 1; i < objetos.Count; i++)
                {
                    offsets[i] = ms.Position;
                    byte[] oHead = enc.GetBytes(i + " 0 obj\n");
                    ms.Write(oHead, 0, oHead.Length);
                    ms.Write(objetos[i], 0, objetos[i].Length);
                    byte[] oFoot = enc.GetBytes("\nendobj\n");
                    ms.Write(oFoot, 0, oFoot.Length);
                }

                long xrefPos = ms.Position;
                byte[] xHead = enc.GetBytes("xref\n0 " + objetos.Count + "\n0000000000 65535 f \n");
                ms.Write(xHead, 0, xHead.Length);
                for (int i = 1; i < objetos.Count; i++)
                {
                    byte[] entry = enc.GetBytes(offsets[i].ToString("D10", CultureInfo.InvariantCulture) + " 00000 n \n");
                    ms.Write(entry, 0, entry.Length);
                }
                byte[] trailer = enc.GetBytes(string.Format(CultureInfo.InvariantCulture,
                    "trailer\n<< /Size {0} /Root {1} 0 R >>\nstartxref\n{2}\n%%EOF",
                    objetos.Count, objCatalog, xrefPos));
                ms.Write(trailer, 0, trailer.Length);
                return ms.ToArray();
            }
        }

        // ====================================================================
        // PRIMITIVAS VECTORIALES Y MEDICIÓN DE TEXTO WINANSI
        // ====================================================================
        private static void RectanguloRelleno(StringBuilder s, float x, float y, float w, float h, float r, float g, float b)
        {
            s.AppendFormat(CultureInfo.InvariantCulture, "{0:0.###} {1:0.###} {2:0.###} rg {3:0.##} {4:0.##} {5:0.##} {6:0.##} re f\n",
                r, g, b, x, y, w, h);
        }

        private static void RectanguloBorde(StringBuilder s, float x, float y, float w, float h, float lineW, float r, float g, float b)
        {
            s.AppendFormat(CultureInfo.InvariantCulture, "{0:0.##} w {1:0.###} {2:0.###} {3:0.###} RG {4:0.##} {5:0.##} {6:0.##} {7:0.##} re S\n",
                lineW, r, g, b, x, y, w, h);
        }

        private static void LineaHorizontal(StringBuilder s, float x, float y, float w, float lineW, float r, float g, float b)
        {
            s.AppendFormat(CultureInfo.InvariantCulture, "{0:0.##} w {1:0.###} {2:0.###} {3:0.###} RG {4:0.##} {5:0.##} m {6:0.##} {5:0.##} l S\n",
                lineW, r, g, b, x, y, x + w);
        }

        private static void Texto(StringBuilder s, string texto, float x, float y, float size, bool bold, float r, float g, float b)
        {
            string font = bold ? "/F2" : "/F1";
            s.AppendFormat(CultureInfo.InvariantCulture,
                "BT {0} {1:0.##} Tf {2:0.###} {3:0.###} {4:0.###} rg {5:0.##} {6:0.##} Td ({7}) Tj ET\n",
                font, size, r, g, b, x, y, EscaparPdf(LimpiarWinAnsi(texto)));
        }

        private static void TextoAlineadoDerecha(StringBuilder s, string texto, float xRight, float y, float size, bool bold, float r, float g, float b)
        {
            string limpio = LimpiarWinAnsi(texto);
            float ancho = MedirTexto(limpio, bold, size);
            Texto(s, limpio, xRight - ancho, y, size, bold, r, g, b);
        }

        private static void TextoCentrado(StringBuilder s, string texto, float xCenter, float y, float size, bool bold, float r, float g, float b)
        {
            string limpio = LimpiarWinAnsi(texto);
            float ancho = MedirTexto(limpio, bold, size);
            Texto(s, limpio, xCenter - (ancho / 2f), y, size, bold, r, g, b);
        }

        private static List<string> EnvolverPorAncho(string texto, float anchoMax, float size, bool bold)
        {
            var lineas = new List<string>();
            if (string.IsNullOrWhiteSpace(texto)) return lineas;

            var palabras = LimpiarWinAnsi(texto).Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            var actual = new StringBuilder();
            foreach (string p in palabras)
            {
                string candidato = actual.Length == 0 ? p : actual.ToString() + " " + p;
                if (actual.Length > 0 && MedirTexto(candidato, bold, size) > anchoMax)
                {
                    lineas.Add(actual.ToString());
                    actual.Clear();
                    actual.Append(p);
                }
                else
                {
                    if (actual.Length > 0) actual.Append(' ');
                    actual.Append(p);
                }
            }
            if (actual.Length > 0) lineas.Add(actual.ToString());
            return lineas;
        }

        private static string TruncarSiExcede(string texto, int maxChars, float size, bool bold)
        {
            string t = LimpiarWinAnsi(texto);
            if (t.Length <= maxChars) return t;
            return t.Substring(0, Math.Max(1, maxChars - 3)) + "...";
        }

        private static float MedirTexto(string texto, bool bold, float size)
        {
            if (string.IsNullOrEmpty(texto)) return 0f;
            float factor = size / 1000f;
            float total = 0f;
            foreach (char c in texto)
                total += ObtenerAnchoGlifo(c, bold) * factor;
            return total;
        }

        private static float ObtenerAnchoGlifo(char c, bool bold)
        {
            if (c == ' ') return 278f;
            if (c == '.' || c == ',' || c == ':' || c == ';' || c == '\'' || c == '|') return 278f;
            if (c == '(' || c == ')' || c == '[' || c == ']' || c == '-' || c == '/') return 333f;
            if (c == 'i' || c == 'l' || c == 'I' || c == 'í' || c == 'Í' || c == 'j' || c == 't' || c == 'f' || c == 'r')
                return bold ? 360f : 310f;
            if (c == 'm' || c == 'w' || c == 'M' || c == 'W') return bold ? 920f : 833f;
            if (char.IsUpper(c)) return bold ? 722f : 667f;
            if (char.IsDigit(c) || c == '$') return 556f;
            return bold ? 600f : 540f;
        }

        private static string LimpiarWinAnsi(string texto)
        {
            if (string.IsNullOrEmpty(texto)) return string.Empty;
            string normalizado = texto.Replace('\r', ' ').Replace('\n', ' ').Replace('\t', ' ').Replace('\u2014', '-').Replace('\u2013', '-').Replace('\u2212', '-');
            Encoding enc = Encoding.GetEncoding(1252, EncoderFallback.ReplacementFallback, DecoderFallback.ReplacementFallback);
            byte[] bytes = enc.GetBytes(normalizado);
            return enc.GetString(bytes);
        }

        private static string EscaparPdf(string texto)
        {
            return (texto ?? string.Empty).Replace("\\", "\\\\").Replace("(", "\\(").Replace(")", "\\)");
        }

        private static byte[] Combinar(params byte[][] partes)
        {
            int len = partes.Sum(p => p.Length);
            var res = new byte[len];
            int offset = 0;
            foreach (byte[] p in partes)
            {
                Buffer.BlockCopy(p, 0, res, offset, p.Length);
                offset += p.Length;
            }
            return res;
        }
    }
}
