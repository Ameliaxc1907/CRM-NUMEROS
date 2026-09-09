using System.Text.RegularExpressions;

namespace ApiTramites.Services;

public static class SriDocumentoTramite
{
    public static bool Corresponde(string texto, string tramite)
    {
        if (!Regex.IsMatch(tramite, @"^\d{15,16}$")) return false;
        var normalizado = SriValorConIntereses.Normalizar(texto);
        var inicioAntecedentes = Regex.Match(normalizado, @"\b(?:CONSIDERANDO|VISTOS|ANTECEDENTES)\b");
        var encabezado = normalizado[..Math.Min(inicioAntecedentes.Success ? inicioAntecedentes.Index : normalizado.Length, 6000)];
        var titulares = Regex.Matches(encabezado,
            @"\b(?:NUMERO\s+DE\s+)?TRAMITE\s*(?:(?:NUMERO|NRO|NO|N)[.°º:]?\s*)?[:#.-]?\s*(\d{15,16})(?!\d)")
            .Select(m => m.Groups[1].Value).Distinct().ToArray();
        if (titulares.Length > 0) return titulares.Length == 1 && titulares[0] == tramite;

        // Documentos sin encabezado reconocible: sólo aceptar una referencia única.
        // Un número citado en los antecedentes no identifica al titular de la resolución.
        var referencias = Regex.Matches(normalizado, @"(?<!\d)\d{15,16}(?!\d)")
            .Select(m => m.Value).Distinct().ToArray();
        return referencias.Length == 1 && referencias[0] == tramite;
    }
}
