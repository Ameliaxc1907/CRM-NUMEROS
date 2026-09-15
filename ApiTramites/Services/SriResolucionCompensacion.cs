using System.Text;
using System.Text.RegularExpressions;
using UglyToad.PdfPig;

namespace ApiTramites.Services;

public sealed record ResolucionCompensacionSri(decimal ValorDeuda, decimal ValorDevolucion)
{
    public decimal ValorAntesCompensacion => ValorDeuda + ValorDevolucion;
}

public static class SriResolucionCompensacion
{
    public static ResolucionCompensacionSri? Leer(string rutaPdf, string numeroTramite)
    {
        var texto = ExtraerTexto(rutaPdf);
        return LeerTexto(texto, numeroTramite);
    }

    public static ResolucionCompensacionSri? LeerTexto(string texto, string numeroTramite)
    {
        if (!SriDocumentoTramite.Corresponde(texto, numeroTramite) ||
            !SriValorConIntereses.Normalizar(texto).Contains("RESOLUCION DE COMPENSACION", StringComparison.Ordinal))
            return null;

        var deuda = BuscarImporte(texto, @"TOTAL\s+DEUDA\s+CONTRIBUYENTE\s*:\s*(?:USD\.?|US\$|\$)?\s*([\d.,]+)");
        var devolucion = BuscarImporte(texto, @"TOTAL\s+VALORES\s+POR\s+DEVOLVER\s*(?:USD\.?|US\$|\$)?\s*([\d.,]+)");
        if (!deuda.HasValue || !devolucion.HasValue || deuda.Value <= 0 || devolucion.Value < 0)
            return null;

        return new ResolucionCompensacionSri(deuda.Value, devolucion.Value);
    }

    private static decimal? BuscarImporte(string texto, string patron)
    {
        var coincidencias = Regex.Matches(SriValorConIntereses.Normalizar(texto), patron);
        if (coincidencias.Count == 0) return null;
        return SriValorConIntereses.Importe(coincidencias[^1].Groups[1].Value);
    }

    private static string ExtraerTexto(string rutaPdf)
    {
        var texto = new StringBuilder();
        try
        {
            using var documento = PdfDocument.Open(rutaPdf);
            foreach (var pagina in documento.GetPages())
            {
                texto.AppendLine(UglyToad.PdfPig.DocumentLayoutAnalysis.TextExtractor.ContentOrderTextExtractor.GetText(pagina));
                if (texto.Length > 300_000) break;
            }
        }
        catch { }
        return texto.ToString();
    }
}
