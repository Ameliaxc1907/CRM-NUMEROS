using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using UglyToad.PdfPig;
using UglyToad.PdfPig.DocumentLayoutAnalysis.TextExtractor;

namespace ApiTramites.CrmWorker;

internal static class ValorAprobadoPdf
{
    public static decimal? Leer(string? ruta, string tramite, decimal? valorSolicitado = null)
    {
        if (string.IsNullOrWhiteSpace(ruta)) return null;
        try
        {
            using var pdf = PdfDocument.Open(ruta);
            var texto = string.Join("\n", pdf.GetPages().Select(page => ContentOrderTextExtractor.GetText(page)));
            if (!ApiTramites.Services.SriDocumentoTramite.Corresponde(texto, tramite)) return null;
            var definitivo = ExtraerDecision(texto);
            if (definitivo.HasValue) return definitivo;
            var cuadros = ExtraerResumenes(string.Join("\n", pdf.GetPages().Select(LeerFilas)), out var tieneCuadro);
            var valorCuadro = ResolverResumen(cuadros, valorSolicitado);
            return valorCuadro ?? Extraer(texto, valorSolicitado);
        }
        catch (Exception ex)
        {
            Console.WriteLine("No se pudo extraer el valor aprobado del PDF: " + ex.GetType().Name);
            return null;
        }
    }

    public static decimal? Extraer(string texto, decimal? valorSolicitado = null)
    {
        var definitivo = ExtraerDecision(texto);
        if (definitivo.HasValue) return definitivo;
        var resumenes = ExtraerResumenes(texto, out var tieneResumen);
        var valorResumen = ResolverResumen(resumenes, valorSolicitado);
        if (valorResumen.HasValue) return valorResumen;
        var normalizado = new string(texto.Normalize(NormalizationForm.FormD)
            .Where(c => CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark).ToArray()).ToUpperInvariant();
        normalizado = Regex.Replace(normalizado, @"\s+", " ");
        const string numero = @"(?<valor>(?:\d{1,3}(?:[.,]\d{3})+|\d+)[.,]\d{2})(?!\d|[.,]\d)";
        var explicitos = Regex.Matches(normalizado,
            @"\b(?:VALOR|MONTO|TOTAL|IMPORTE)\s+(?:TOTAL\s+)?(?:APROBADO|AUTORIZADO|A DEVOLVER|RECONOCIDO)\s*(?:ES\s*|DE\s*)?[:=]?\s*(?:USD|US\$|\$)?\s*" + numero);
        var valores = new HashSet<decimal>();
        foreach (Match match in explicitos)
        {
            var valor = ConvertirImporte(match.Groups["valor"].Value);
            if (!valor.HasValue) return null;
            valores.Add(valor.Value);
        }
        // La evidencia explícita prevalece aunque la aprobación difiera mucho de la solicitud.
        if (valores.Count == 1) return valores.Single();
        if (valores.Count > 1) return ElegirCercano(valores, valorSolicitado);
        if (!valorSolicitado.HasValue || valorSolicitado.Value <= 0) return null;

        var anterior = 0;
        foreach (Match match in Regex.Matches(normalizado, @"(?<![\d.,-])" + numero))
        {
            // No arrastrar el contexto de un importe anterior (solicitado, intereses, etc.).
            var inicio = Math.Max(anterior, match.Index - 180);
            var contexto = normalizado.Substring(inicio, match.Index - inicio);
            anterior = match.Index + match.Length;
            var aprobacion = Regex.Matches(contexto,
                @"\b(?:APROBAR|APROBADO|AUTORIZAR|AUTORIZADO|RECONOCER|RECONOCIDO|DEVOLVER|REINTEGRAR|ACREDITAR)\b").Cast<Match>().LastOrDefault();
            var exclusion = Regex.Matches(contexto,
                @"\b(?:SOLICITAD[OA]|SOLICITA|PETICION|INTERESES|MULTA|SALDO|RECHAZAD[OA]|NEGAD[OA]|NO\s+(?:SE\s+)?(?:AUTORIZA|PROCEDE|RECONOCE)|NEGAR)\b").Cast<Match>().LastOrDefault();
            if (aprobacion is null || (exclusion is not null && exclusion.Index >= aprobacion.Index)) continue;
            if (Regex.IsMatch(contexto, @"\b(?:NO|SIN)\b.{0,35}\b(?:APROBAR|AUTORIZAR|RECONOCER|DEVOLVER|REINTEGRAR|ACREDITAR)\b")) continue;
            var valor = ConvertirImporte(match.Groups["valor"].Value);
            if (valor.HasValue) valores.Add(valor.Value);
        }
        return ElegirCercano(valores, valorSolicitado);
    }

    private static decimal? ExtraerDecision(string texto)
    {
        var normalizado = Normalizar(texto).Replace("\r\n", "\n").Replace("\r", "\n");
        var resuelve = Regex.Matches(normalizado, @"(?m)^\s*RESUELVE\s*:?\s*$").Cast<Match>().LastOrDefault();
        if (resuelve is null) return null;
        var decision = normalizado[(resuelve.Index + resuelve.Length)..];
        var valores = new HashSet<decimal>();
        // Leer el numeral completo: el importe puede estar a varios renglones de RECONOCER.
        foreach (Match punto in Regex.Matches(decision,
            @"(?ms)^\s*\d{1,3}\s*[.\-)]+\s*RECONOCER\b(?<texto>.*?)(?=^\s*\d{1,3}\s*[.\-)]+\s*[A-Z]|\z)"))
        {
            var monedas = Regex.Matches(punto.Groups["texto"].Value, @"(?:\bUSD\.?|US\$|\$)\s*(?<numero>" + Importe + ")");
            foreach (Match moneda in monedas)
            {
                var valor = ConvertirImporte(moneda.Groups["numero"].Value);
                if (valor.HasValue) valores.Add(valor.Value);
            }
        }
        return valores.Count == 1 ? valores.Single() : null;
    }

    private const string Importe = @"(?<![\d.,-])(?:\d{1,3}(?:[.,]\d{3})+|\d+)[.,]\d{2}(?!\d|[.,]\d)";
    private const string EtiquetaResumen = @"\b(?:SALDO\s+A\s+FAVOR\s+DEL\s+CONTRIBUYENTE\s+CALCULADO|TOTAL\s+(?:GENERAL\s+)?(?:APROBADO|AUTORIZADO|A\s+DEVOLVER|RECONOCIDO)|VALOR\s+TOTAL\s+(?:APROBADO|AUTORIZADO|A\s+DEVOLVER|RECONOCIDO))\b";

    private static string Normalizar(string texto) => new string(texto.Normalize(NormalizationForm.FormD)
        .Where(c => CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark).ToArray()).ToUpperInvariant();

    internal static List<List<UglyToad.PdfPig.Content.Word>> AgruparFilas(UglyToad.PdfPig.Content.Page pagina)
    {
        var filas = new List<List<UglyToad.PdfPig.Content.Word>>();
        foreach (var palabra in pagina.GetWords().OrderByDescending(w => w.BoundingBox.Bottom).ThenBy(w => w.BoundingBox.Left))
        {
            var fila = filas.LastOrDefault();
            if (fila is null || Math.Abs(fila[0].BoundingBox.Bottom - palabra.BoundingBox.Bottom) > 3)
            {
                fila = new List<UglyToad.PdfPig.Content.Word>();
                filas.Add(fila);
            }
            fila.Add(palabra);
        }
        return filas;
    }

    private static string LeerFilas(UglyToad.PdfPig.Content.Page pagina)
    {
        return string.Join("\n", AgruparFilas(pagina).Select(fila =>
        {
            var linea = new StringBuilder();
            UglyToad.PdfPig.Content.Word? anterior = null;
            foreach (var palabra in fila.OrderBy(w => w.BoundingBox.Left))
            {
                if (anterior is not null)
                    linea.Append(palabra.BoundingBox.Left - anterior.BoundingBox.Right > Math.Max(12, palabra.BoundingBox.Height * 1.5) ? "\t" : " ");
                linea.Append(palabra.Text);
                anterior = palabra;
            }
            return linea.ToString();
        }));
    }

    private static HashSet<decimal> ExtraerResumenes(string texto, out bool reconocido)
    {
        reconocido = false;
        var lineas = Normalizar(texto).Replace("\r\n", "\n").Replace("\r", "\n").Split('\n');
        var valores = new HashSet<decimal>();
        for (var i = 0; i < lineas.Length; i++)
        {
            var linea = lineas[i];
            // Encabezados largos pueden ocupar hasta tres líneas en una celda.
            for (var fin = i; fin < Math.Min(i + 3, lineas.Length); fin++)
            {
                if (fin > i) linea += " " + lineas[fin];
                var patron = EtiquetaResumen;
                if (linea.Contains('\t')) patron += @"|\bVALOR\s+(?:APROBADO|AUTORIZADO|RECONOCIDO)\b";
                var etiqueta = Regex.Match(Regex.Replace(linea, @"\s+", " "), patron);
                if (!etiqueta.Success) continue;
                reconocido = true;
                var celdas = linea.Split('\t');
                var indice = Array.FindIndex(celdas, c => Regex.IsMatch(Regex.Replace(c, @"\s+", " "), patron));
                var cola = Regex.Replace(linea, @"\s+", " ")[(etiqueta.Index + etiqueta.Length)..];
                var importes = Regex.Matches(cola, Importe);
                if (importes.Count == 1 && !Regex.IsMatch(cola, @"\b(?:SOLICITADO|INTERESES|MULTA|RECHAZADO|NEGADO)\b"))
                    Agregar(importes[0].Value);
                else if (importes.Count == 0 && fin + 1 < lineas.Length)
                {
                    var siguiente = lineas[fin + 1];
                    var datos = siguiente.Split('\t');
                    // Cuadro horizontal: respetar la columna del encabezado, no elegir por cercanía entre columnas.
                    if (indice >= 0 && celdas.Length > 1 && datos.Length == celdas.Length)
                    {
                        var filas = new List<string>();
                        string? total = null;
                        for (var fila = fin + 1; fila < lineas.Length; fila++)
                        {
                            var columnas = lineas[fila].Split('\t');
                            if (columnas.Length != celdas.Length) break;
                            var celda = Regex.Matches(columnas[indice], Importe);
                            if (celda.Count != 1) break;
                            filas.Add(celda[0].Value);
                            if (Regex.IsMatch(columnas[0].Trim(), @"^TOTAL(?:\s+GENERAL)?$"))
                            {
                                total = celda[0].Value;
                                break;
                            }
                        }
                        if (total is not null) Agregar(total);
                        else if (filas.Count == 1) Agregar(filas[0]);
                    }
                    else if (Regex.IsMatch(siguiente.Trim(), @"^(?:USD|US\$|\$)?\s*" + Importe + @"\s*$"))
                        Agregar(Regex.Match(siguiente, Importe).Value);
                }
                break;
            }
        }
        return valores;

        void Agregar(string numero)
        {
            var valor = ConvertirImporte(numero);
            if (valor.HasValue) valores.Add(valor.Value);
        }
    }

    private static decimal? ResolverResumen(HashSet<decimal> valores, decimal? solicitado) =>
        valores.Count == 1 ? valores.Single() : ElegirCercano(valores, solicitado);

    private static decimal? ElegirCercano(IEnumerable<decimal> valores, decimal? solicitado)
    {
        if (!solicitado.HasValue || solicitado.Value <= 0) return null;
        var referencia = solicitado.Value;
        var candidatos = valores.Distinct()
            .Select(valor => new { Valor = valor, Distancia = Math.Abs(valor - referencia) / referencia })
            .Where(x => x.Distancia <= 0.30m).OrderBy(x => x.Distancia).ToList();
        if (candidatos.Count == 0) return null;
        // Diferencias menores a cinco puntos porcentuales no bastan para decidir entre dos importes.
        if (candidatos.Count > 1 && candidatos[1].Distancia - candidatos[0].Distancia < 0.05m) return null;
        return candidatos[0].Valor;
    }

    private static decimal? ConvertirImporte(string numero)
    {
        var separadorDecimal = numero[^3];
        var enteros = numero[..^3];
        if (enteros.Contains(separadorDecimal)) return null;
        numero = enteros.Replace(".", "").Replace(",", "") + "." + numero[^2..];
        return decimal.TryParse(numero, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var valor)
            && valor <= 9999999999999999.99m ? valor : null;
    }
}
