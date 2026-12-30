using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using UglyToad.PdfPig;

namespace AspxMvc.GestionTributaria
{
    /// <summary>
    /// Lector independiente de facturas electrónicas RIDE del SRI en formato PDF digital.
    /// Utiliza UglyToad.PdfPig (ya referenciado en el proyecto).
    /// </summary>
    public static class SriFacturaPdfParser
    {
        public const int MaxPdfBytes = 10 * 1024 * 1024; // 10 MB

        private static readonly Regex RxRuc = new Regex(@"\b(\d{13})\b", RegexOptions.Compiled);
        private static readonly Regex RxClaveAcceso = new Regex(@"\b(\d{49})\b", RegexOptions.Compiled);
        private static readonly Regex RxNumFactura = new Regex(@"(?:N[°ºo.]?\s*|NO\.?\s*|FACTURA\s*N[°ºo.]?\s*)?(\d{3})\s*-\s*(\d{3})\s*-\s*(\d{6,9})\b", RegexOptions.Compiled | RegexOptions.IgnoreCase);
        private static readonly Regex RxFechaEmision = new Regex(@"Fecha\s+(?:de\s+)?Emisi[oó]n\s*:?\s*(\d{2}/\d{2}/\d{4})", RegexOptions.Compiled | RegexOptions.IgnoreCase);
        private static readonly Regex RxFechaGenerica = new Regex(@"\b(\d{2}/\d{2}/\d{4})\b", RegexOptions.Compiled);
        private static readonly Regex RxIdComprador = new Regex(@"(?:Identificaci[oó]n|RUC\s*/?\s*CI|C\.I\.|R\.U\.C\.)\s*:?\s*(\d{10,13})", RegexOptions.Compiled | RegexOptions.IgnoreCase);
        private static readonly Regex RxRazonComprador = new Regex(@"(?:Raz[oó]n\s+Social\s*/\s*Nombres\s+y\s+Apellidos|Cliente|Se[ñn]or(?:\(es\))?|Nombre\s+Cliente)\s*:?\s*([^\r\n]+)", RegexOptions.Compiled | RegexOptions.IgnoreCase);
        private static readonly Regex RxSubtotalTarifa = new Regex(@"SUBTOTAL\s+(15|14|13|12|8|5|0)\s*%\s*[:$]?\s*([\d.,]+)", RegexOptions.Compiled | RegexOptions.IgnoreCase);
        private static readonly Regex RxSubtotalNoObj = new Regex(@"SUBTOTAL\s+(?:NO\s+OBJETO(?:\s+DE)?\s+IVA|EXENTO(?:\s+DE)?\s+IVA)\s*[:$]?\s*([\d.,]+)", RegexOptions.Compiled | RegexOptions.IgnoreCase);
        private static readonly Regex RxIvaTarifa = new Regex(@"\bIVA\s+(15|14|13|12|8|5)\s*%\s*[:$]?\s*([\d.,]+)", RegexOptions.Compiled | RegexOptions.IgnoreCase);
        private static readonly Regex RxTotal = new Regex(@"(?:VALOR\s+TOTAL|IMPORTE\s+TOTAL|TOTAL\s+A\s+PAGAR)\s*[:$]?\s*([\d.,]+)", RegexOptions.Compiled | RegexOptions.IgnoreCase);

        public static bool EsArchivoPdfValido(byte[] bytes)
        {
            if (bytes == null || bytes.Length < 5) return false;
            // Magic header "%PDF-"
            return bytes[0] == 0x25 && bytes[1] == 0x50 && bytes[2] == 0x44 && bytes[3] == 0x46 && bytes[4] == 0x2D;
        }

        public static SriXmlImportItemResult ParsearFacturaPdf(
            string nombreArchivo,
            byte[] contenido,
            string rucContribuyente,
            bool esCompra)
        {
            var item = new SriXmlImportItemResult
            {
                ArchivoOrigen = nombreArchivo,
                TipoDocumento = "pdf-factura",
                Estado = "ERROR DE LECTURA"
            };

            if (contenido == null || contenido.Length == 0)
            {
                item.Detalle = "El archivo PDF está vacío.";
                return item;
            }

            if (contenido.Length > MaxPdfBytes)
            {
                item.Estado = "RECHAZADO";
                item.Detalle = "El archivo PDF excede el tamaño máximo permitido (10 MB).";
                return item;
            }

            if (!EsArchivoPdfValido(contenido))
            {
                item.Estado = "TIPO NO ADMITIDO";
                item.Detalle = "El contenido del archivo no corresponde a un PDF válido (cabecera %PDF- ausente).";
                return item;
            }

            string texto;
            try
            {
                var sb = new StringBuilder();
                using (var ms = new MemoryStream(contenido, false))
                using (var pdf = PdfDocument.Open(ms))
                {
                    foreach (var page in pdf.GetPages())
                    {
                        sb.AppendLine(page.Text);
                    }
                }
                texto = sb.ToString();
            }
            catch (Exception ex)
            {
                item.Detalle = "No se pudo leer la estructura del PDF: " + ex.Message;
                return item;
            }

            if (string.IsNullOrWhiteSpace(texto) || texto.Trim().Length < 25)
            {
                item.Estado = "PENDIENTE DE VALIDACIÓN";
                item.Detalle = "PDF escaneado o sin texto extraíble. Requiere OCR o ingreso manual.";
                return item;
            }

            // Clave de acceso (49 dígitos)
            var mClave = RxClaveAcceso.Match(texto);
            if (mClave.Success)
                item.ClaveAcceso = mClave.Groups[1].Value;

            // Número de factura (estab-ptoEmi-secuencial)
            var mNum = RxNumFactura.Match(texto);
            if (mNum.Success)
            {
                string estab = mNum.Groups[1].Value;
                string pto = mNum.Groups[2].Value;
                string sec = mNum.Groups[3].Value.PadLeft(9, '0');
                item.Serie = estab + pto;
                item.NumFactura = sec;
                item.NumeroFactura = $"{estab}-{pto}-{sec}";
            }

            // Fecha de emisión
            var mFecha = RxFechaEmision.Match(texto);
            string fechaStr = mFecha.Success ? mFecha.Groups[1].Value : string.Empty;
            if (string.IsNullOrEmpty(fechaStr))
            {
                var mFg = RxFechaGenerica.Match(texto);
                if (mFg.Success) fechaStr = mFg.Groups[1].Value;
            }
            if (DateTime.TryParseExact(fechaStr, "dd/MM/yyyy", CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime dtFecha))
            {
                item.FechaEmisionDt = dtFecha;
                item.FechaEmision = dtFecha.ToString("dd/MM/yyyy");
            }

            // RUC emisor (primer RUC de 13 dígitos distinto al comprador)
            var rucs = RxRuc.Matches(texto).Cast<Match>().Select(m => m.Groups[1].Value).Distinct().ToList();
            if (rucs.Count > 0)
                item.RucEmisor = rucs[0];

            // Razón social emisor (primera línea significativa antes de RUC si existe)
            var lineas = texto.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries)
                              .Select(l => l.Trim())
                              .Where(l => l.Length >= 3)
                              .ToList();
            item.RazonSocialEmisor = lineas.FirstOrDefault(l => !l.StartsWith("R.U.C", StringComparison.OrdinalIgnoreCase) && !l.StartsWith("FACTURA", StringComparison.OrdinalIgnoreCase)) ?? string.Empty;

            // Identificación comprador
            var mComp = RxIdComprador.Match(texto);
            if (mComp.Success)
                item.IdentificacionComprador = mComp.Groups[1].Value;
            else if (rucs.Count >= 2)
                item.IdentificacionComprador = rucs[1];

            // Razón social comprador
            var mRazonComp = RxRazonComprador.Match(texto);
            if (mRazonComp.Success)
                item.RazonSocial = mRazonComp.Groups[1].Value.Trim();

            if (string.IsNullOrWhiteSpace(item.RazonSocial))
                item.RazonSocial = esCompra ? item.RazonSocialEmisor : "CONSUMIDOR FINAL";

            // Bases imponibles por tarifa
            var subtotales = new Dictionary<int, decimal>();
            foreach (Match m in RxSubtotalTarifa.Matches(texto))
            {
                int tarifa = int.Parse(m.Groups[1].Value);
                decimal val = ParseMonto(m.Groups[2].Value);
                if (val > 0m || !subtotales.ContainsKey(tarifa))
                    subtotales[tarifa] = val;
            }
            foreach (Match m in RxSubtotalNoObj.Matches(texto))
            {
                decimal val = ParseMonto(m.Groups[1].Value);
                if (val > 0m)
                    subtotales[0] = (subtotales.ContainsKey(0) ? subtotales[0] : 0m) + val;
            }

            // IVA por tarifa
            var ivas = new Dictionary<int, decimal>();
            foreach (Match m in RxIvaTarifa.Matches(texto))
            {
                int tarifa = int.Parse(m.Groups[1].Value);
                decimal val = ParseMonto(m.Groups[2].Value);
                if (val > 0m || !ivas.ContainsKey(tarifa))
                    ivas[tarifa] = val;
            }

            // Total
            var mTotal = RxTotal.Match(texto);
            if (mTotal.Success)
                item.Total = ParseMonto(mTotal.Groups[1].Value);

            // Construir líneas de impuesto por tarifa
            var impuestos = new List<SriXmlImpuestoLinea>();
            foreach (var kv in subtotales.OrderByDescending(k => k.Key))
            {
                decimal ivaVal = ivas.ContainsKey(kv.Key) ? ivas[kv.Key] : (kv.Key > 0 ? decimal.Round(kv.Value * kv.Key / 100m, 2) : 0m);
                if (kv.Value > 0m || ivaVal > 0m)
                {
                    impuestos.Add(new SriXmlImpuestoLinea
                    {
                        CodigoImpuesto = "2",
                        Tarifa = kv.Key,
                        BaseImponible = decimal.Round(kv.Value, 2),
                        Valor = decimal.Round(ivaVal, 2)
                    });
                }
            }

            item.Impuestos = impuestos;
            item.ImpuestosParaGuardar = impuestos.ToList();
            item.BaseImponible = decimal.Round(impuestos.Sum(x => x.BaseImponible), 2);
            item.Iva = decimal.Round(impuestos.Sum(x => x.Valor), 2);
            item.ConceptoPrincipal = "Factura importada desde PDF";
            item.DetallesDescripcion.Add(item.ConceptoPrincipal);

            // Validaciones mínimas de integridad: NO inventar datos faltantes
            var faltantes = new List<string>();
            if (string.IsNullOrEmpty(item.Serie) || string.IsNullOrEmpty(item.NumFactura)) faltantes.Add("número de factura");
            if (!item.FechaEmisionDt.HasValue) faltantes.Add("fecha de emisión");
            if (string.IsNullOrEmpty(item.RucEmisor)) faltantes.Add("RUC emisor");
            if (impuestos.Count == 0) faltantes.Add("bases imponibles/IVA");

            if (faltantes.Count > 0)
            {
                item.Estado = "PENDIENTE DE VALIDACIÓN";
                item.Detalle = "Formato PDF no reconocido completamente. Faltan: " + string.Join(", ", faltantes) + ". Verifique manualmente.";
                return item;
            }

            // Validar pertenencia al contribuyente según rol (Ventas=emisor / Compras=comprador)
            if (!string.IsNullOrEmpty(rucContribuyente) && rucContribuyente.Length >= 10)
            {
                string prefijoContrib = rucContribuyente.Substring(0, 10);
                if (esCompra)
                {
                    if (string.IsNullOrEmpty(item.IdentificacionComprador) || item.IdentificacionComprador.Length < 10 ||
                        !string.Equals(prefijoContrib, item.IdentificacionComprador.Substring(0, 10), StringComparison.Ordinal))
                    {
                        item.Estado = "RECHAZADO";
                        item.Detalle = $"El comprador del PDF ({item.IdentificacionComprador}) no coincide con el contribuyente ({rucContribuyente}).";
                        return item;
                    }
                }
                else
                {
                    if (item.RucEmisor.Length < 10 ||
                        !string.Equals(prefijoContrib, item.RucEmisor.Substring(0, 10), StringComparison.Ordinal))
                    {
                        item.Estado = "RECHAZADO";
                        item.Detalle = $"El RUC emisor del PDF ({item.RucEmisor}) no coincide con el contribuyente ({rucContribuyente}).";
                        return item;
                    }
                }
            }

            item.Estado = "VALIDO";
            item.Detalle = "Factura PDF digital extraída correctamente.";
            return item;
        }

        private static decimal ParseMonto(string texto)
        {
            if (string.IsNullOrWhiteSpace(texto)) return 0m;
            string s = texto.Trim();
            if (s.Contains(",") && s.Contains("."))
            {
                if (s.LastIndexOf(',') > s.LastIndexOf('.'))
                    s = s.Replace(".", "").Replace(",", ".");
                else
                    s = s.Replace(",", "");
            }
            else if (s.Contains(","))
            {
                int idx = s.LastIndexOf(',');
                if (s.Length - idx - 1 == 2) s = s.Replace(",", ".");
                else s = s.Replace(",", "");
            }
            return decimal.TryParse(s, NumberStyles.Any, CultureInfo.InvariantCulture, out decimal val) ? val : 0m;
        }
    }
}
