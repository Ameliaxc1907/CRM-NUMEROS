using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using UglyToad.PdfPig;
using UglyToad.PdfPig.DocumentLayoutAnalysis.TextExtractor;

namespace ApiTramites.Services;

public static class SriProvidenciaPlazo
{
    private static readonly IReadOnlyDictionary<string, int> Numeros = new Dictionary<string, int>
    {
        ["UNO"] = 1,
        ["DOS"] = 2,
        ["TRES"] = 3,
        ["CUATRO"] = 4,
        ["CINCO"] = 5,
        ["SEIS"] = 6,
        ["SIETE"] = 7,
        ["OCHO"] = 8,
        ["NUEVE"] = 9,
        ["DIEZ"] = 10,
        ["QUINCE"] = 15,
        ["VEINTE"] = 20,
        ["TREINTA"] = 30
    };

    public static DateTime? LeerFechaLimite(string? rutaPdf, DateTime? fechaNotificacion)
    {
        if (!fechaNotificacion.HasValue || string.IsNullOrWhiteSpace(rutaPdf) || !File.Exists(rutaPdf))
            return null;

        var texto = ExtraerTexto(rutaPdf);
        if (string.IsNullOrWhiteSpace(texto)) return null;

        var normalizado = SriValorConIntereses.Normalizar(texto);
        var coincidencia = Regex.Match(normalizado,
            @"(?:PLAZO\s+PROBATORIO\s+POR|TERMINO\s+DE)\s+(?:(?<palabra>[A-Z]+)\s*)?(?:\((?<numero>\d{1,2})\)\s*)?DIAS\s+HABILES(?:\s*\((?<numeroPosterior>\d{1,2})\))?",
            RegexOptions.CultureInvariant);
        if (!coincidencia.Success) return null;

        int dias;
        var numero = coincidencia.Groups["numero"].Success
            ? coincidencia.Groups["numero"].Value
            : coincidencia.Groups["numeroPosterior"].Value;
        if (!int.TryParse(numero, NumberStyles.None, CultureInfo.InvariantCulture, out dias) &&
            !Numeros.TryGetValue(coincidencia.Groups["palabra"].Value, out dias))
            return null;
        if (dias <= 0 || dias > 60) return null;

        return SumarDiasLaborables(fechaNotificacion.Value.Date, dias);
    }

    internal static DateTime SumarDiasLaborables(DateTime fecha, int dias)
    {
        var resultado = fecha.Date;
        var agregados = 0;
        while (agregados < dias)
        {
            resultado = resultado.AddDays(1);
            if (resultado.DayOfWeek is not DayOfWeek.Saturday and not DayOfWeek.Sunday)
                agregados++;
        }
        return resultado;
    }

    private static string ExtraerTexto(string rutaPdf)
    {
        var texto = new StringBuilder();
        try
        {
            using var pdf = PdfDocument.Open(rutaPdf);
            foreach (var pagina in pdf.GetPages())
            {
                texto.AppendLine(ContentOrderTextExtractor.GetText(pagina));
                if (texto.Length > 300_000) break;
            }
        }
        catch
        {
            return string.Empty;
        }
        return texto.ToString();
    }
}
