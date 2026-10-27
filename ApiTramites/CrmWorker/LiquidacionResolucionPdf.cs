using System.Text.RegularExpressions;
using ApiTramites.Services;
using UglyToad.PdfPig;
using UglyToad.PdfPig.Content;
using UglyToad.PdfPig.DocumentLayoutAnalysis.TextExtractor;

namespace ApiTramites.CrmWorker;

internal static class LiquidacionResolucionPdf
{
    public static ResultadoValorConIntereses? Leer(string? ruta, string tramite, string resolucion, DateTime fecha)
    {
        if (string.IsNullOrWhiteSpace(ruta)) return null;
        try
        {
            using var pdf = PdfDocument.Open(ruta);
            var paginas = pdf.GetPages().ToArray();
            var texto = string.Join("\n", paginas.Select(p => ContentOrderTextExtractor.GetText(p)));
            if (!SriDocumentoTramite.Corresponde(texto, tramite)) return null;
            var compensacion = SriResolucionCompensacion.LeerTexto(texto, tramite);
            if (compensacion is not null)
            {
                var resultado = Crear(compensacion.ValorAntesCompensacion, compensacion.ValorDeuda,
                    compensacion.ValorDevolucion, texto, resolucion, fecha, "RESOLUCION_COMPENSACION");
                return resultado is null ? null : resultado with { RutaPdfCompensacion = ruta };
            }

            var totales = LeerTabla(paginas, out var tablaReconocida);
            if (tablaReconocida)
                return totales.HasValue
                    ? Crear(totales.Value.Deuda + totales.Value.Neto, totales.Value.Deuda,
                        totales.Value.Neto, texto, resolucion, fecha)
                    : null;
            return LeerTexto(texto, tramite, resolucion, fecha);
        }
        catch (Exception ex)
        {
            Console.WriteLine("No se pudo extraer la liquidación de la resolución: " + ex.GetType().Name);
            return null;
        }
    }

    internal static ResultadoValorConIntereses? LeerTexto(string texto, string tramite, string resolucion, DateTime fecha)
    {
        if (!SriDocumentoTramite.Corresponde(texto, tramite)) return null;
        var decision = Decision(texto);
        if (decision is null) return null;
        bool ambiguo = false;
        decimal? Leer(string etiqueta)
        {
            var valores = Regex.Matches(decision,
                    @"\b(?:" + etiqueta + @")\s*(?::|=|(?=USD|US\$|\$))\s*(?:USD\.?\s*\$?|US\$|\$)?\s*(?<valor>[+-]?\d(?:[\d.,]*\d)?)(?!\d|[.,]\d)")
                .Select(m =>
                {
                    var importe = m.Groups["valor"].Value;
                    var valido = Regex.IsMatch(importe,
                        @"^[+-]?(?:\d{1,3}(?:\.\d{3})+(?:,\d{1,2})?|\d{1,3}(?:,\d{3})+(?:\.\d{1,2})?|\d+(?:[.,]\d{1,2})?)$");
                    return valido ? SriValorConIntereses.Importe(importe) : null;
                }).ToArray();
            if (valores.Any(v => !v.HasValue) || valores.Distinct().Count() > 1) ambiguo = true;
            return valores.FirstOrDefault();
        }

        var total = Leer(@"VALOR\s+(?:APROBADO\s+MAS\s+INTERESES|CON\s+INTERESES)|TOTAL\s+(?:CON\s+INTERESES|ANTES\s+DE\s+(?:LA\s+)?COMPENSACION)");
        var capital = Leer(@"CAPITAL(?:\s+APROBADO)?|MONTO\s+APROBADO|VALOR\s+APROBADO");
        var intereses = Leer(@"INTERESES(?:\s+(?:RECONOCIDOS|APROBADOS))?");
        var deuda = Leer(@"COMPENSACION(?:\s+(?:SRI|TRIBUTARIA))?|TOTAL\s+DEUDA(?:\s+CONTRIBUYENTE)?");
        var neto = Leer(@"NETO(?:\s+(?:A\s+DEVOLVER|DEVUELTO))?|TOTAL\s+A\s+DEVOLVER|TOTAL\s+VALORES\s+POR\s+DEVOLVER|VALOR\s+NETO(?:\s+(?:DEVUELTO|A\s+DEVOLVER))?");
        if (ambiguo) return null;
        if (!deuda.HasValue && Regex.IsMatch(decision, @"\bSIN\s+COMPENSACION\b")) deuda = 0m;
        if (!total.HasValue && capital.HasValue && intereses.HasValue) total = capital.Value + intereses.Value;
        if (!total.HasValue && deuda.HasValue && neto.HasValue) total = deuda.Value + neto.Value;
        if (!neto.HasValue && total.HasValue && deuda.HasValue) neto = total.Value - deuda.Value;
        return total.HasValue && deuda.HasValue && neto.HasValue
            ? Crear(total.Value, deuda.Value, neto.Value, texto, resolucion, fecha) : null;
    }

    private static ResultadoValorConIntereses? Crear(decimal total, decimal deuda, decimal neto,
        string texto, string resolucion, DateTime fecha, string fuente = "RESOLUCION_DEVOLUCION")
    {
        const decimal maximo = 9999999999999999.99m;
        if (total < 0 || deuda < 0 || neto < 0 || total > maximo || deuda > maximo || neto > maximo
            || total != deuda + neto) return null;
        var forma = SriValorConIntereses.FormaPago(Decision(texto) ?? string.Empty);
        return new(new EmisionSri(resolucion, fecha, total, fuente, forma),
            $"Liquidación de la resolución {resolucion}: total reconocido USD {total:F2}; compensación SRI USD {deuda:F2}; neto a devolver USD {neto:F2}. La resolución no confirma la fecha de acreditación efectiva.",
            deuda, neto);
    }

    private static string? Decision(string texto)
    {
        var normalizado = SriValorConIntereses.Normalizar(texto);
        var inicio = normalizado.LastIndexOf("RESUELVE", StringComparison.Ordinal);
        return inicio < 0 ? null : normalizado[(inicio + "RESUELVE".Length)..];
    }

    private static (decimal Deuda, decimal Neto)? LeerTabla(IEnumerable<Page> paginas, out bool reconocida)
    {
        reconocida = false;
        var totales = new HashSet<(decimal Deuda, decimal Neto)>();
        foreach (var pagina in paginas)
        {
            var filas = ValorAprobadoPdf.AgruparFilas(pagina);
            var palabras = filas.SelectMany(f => f).ToArray();
            foreach (var cabecera in palabras.Where(p =>
                SriValorConIntereses.Normalizar(p.Text).Replace(" ", "") is "COMPENSACION" or "COMPENSA"))
            {
                double Centro(Word p) => (p.BoundingBox.Left + p.BoundingBox.Right) / 2;
                var xDeuda = Centro(cabecera);
                var devolver = palabras.Where(p => SriValorConIntereses.Normalizar(p.Text) == "DEVOLVER"
                        && Centro(p) > xDeuda && Centro(p) - xDeuda < 180
                        && Math.Abs(p.BoundingBox.Bottom - cabecera.BoundingBox.Bottom) < 30)
                    .OrderBy(p => Centro(p) - xDeuda).FirstOrDefault();
                if (devolver is null) continue;
                reconocida = true;
                var xNeto = Centro(devolver);
                var separacion = xNeto - xDeuda;
                var izquierda = xDeuda - separacion / 2;
                var centro = (xDeuda + xNeto) / 2;
                var derecha = xNeto + separacion / 2;
                var debajo = Math.Min(cabecera.BoundingBox.Bottom, devolver.BoundingBox.Bottom) - 2;
                decimal sumaDeuda = 0, sumaNeto = 0;
                var cantidad = 0;
                double? ultimaFila = null;
                foreach (var fila in filas.Where(f => f[0].BoundingBox.Bottom < debajo))
                {
                    decimal? Celda(double desde, double hasta)
                    {
                        var contenido = string.Join("", fila.Where(p => Centro(p) >= desde && Centro(p) < hasta)
                            .OrderBy(p => p.BoundingBox.Left).Select(p => p.Text));
                        contenido = Regex.Replace(contenido, @"^(?:USD\.?\$?|US\$|\$)", "", RegexOptions.IgnoreCase);
                        return SriValorConIntereses.Importe(contenido);
                    }
                    var deuda = Celda(izquierda, centro);
                    var neto = Celda(centro, derecha);
                    if (!deuda.HasValue || !neto.HasValue)
                    {
                        // Un mes partido en varias líneas no añade otra fila de importes.
                        if (ultimaFila.HasValue && fila.All(p => p.BoundingBox.Right < izquierda)
                            && ultimaFila.Value - fila[0].BoundingBox.Bottom <= Math.Max(12, fila.Max(p => p.BoundingBox.Height) * 2.5))
                        {
                            ultimaFila = fila[0].BoundingBox.Bottom;
                            continue;
                        }
                        if (cantidad > 0 || debajo - fila[0].BoundingBox.Bottom > 35) break;
                        continue;
                    }
                    if (fila.Any(p => SriValorConIntereses.Normalizar(p.Text) == "TOTAL"))
                    {
                        if (cantidad > 0 && (sumaDeuda != deuda.Value || sumaNeto != neto.Value)) return null;
                        totales.Add((deuda.Value, neto.Value));
                        break;
                    }
                    sumaDeuda += deuda.Value;
                    sumaNeto += neto.Value;
                    cantidad++;
                    ultimaFila = fila[0].BoundingBox.Bottom;
                }
            }
        }
        return totales.Count == 1 ? totales.Single() : null;
    }
}
