using System.Globalization;
using System.Text.RegularExpressions;

namespace ApiTramites.Services;

public sealed record AcreditacionSri(string Tramite, string Resolucion, DateTime Fecha, decimal Monto);
public sealed record ResultadoAcreditacionSri(AcreditacionSri? Acreditacion, string Mensaje);

public static class SriAcreditacion
{
    public static ResultadoAcreditacionSri Leer(string tramite, string resolucion, string detalle,
        DateTime? fechaNotificacion, DateTime hoy)
    {
        ResultadoAcreditacionSri Pendiente(string motivo) => new(null, "Acreditación SRI pendiente: " + motivo);
        if (string.IsNullOrWhiteSpace(tramite) || string.IsNullOrWhiteSpace(resolucion))
            return Pendiente("falta identificar el trámite y su resolución.");
        var texto = SriValorConIntereses.Normalizar(detalle);
        foreach (var etiqueta in new[] { "ESTADO ACREDITACION", "FECHA ACREDITACION", "MONTO ACREDITACION" })
            if (Regex.Matches(texto, @"\b" + etiqueta + @"\b").Count != 1)
                return Pendiente("el detalle no identifica una sola acreditación completa.");
        var match = Regex.Match(texto,
            @"\bESTADO ACREDITACION\s*:?\s*(?<estado>.*?)\s+FECHA ACREDITACION\s*:?\s*(?<fecha>.*?)\s+MONTO ACREDITACION\s*:?\s*(?<monto>(?:USD\.?\s*\$?|US\$|\$)?\s*\d[\d.,]*)(?=\s|$)");
        if (!match.Success || match.Groups["estado"].Value.Trim() != "ACREDITADA")
            return Pendiente("el SRI no confirma el estado Acreditada.");
        if (!DateTime.TryParseExact(match.Groups["fecha"].Value.Trim(), new[] { "dd/MM/yyyy", "d/M/yyyy" },
                CultureInfo.InvariantCulture, DateTimeStyles.None, out var fecha)
            || fecha.Year < 1753 || fecha.Date > hoy.Date
            || fechaNotificacion.HasValue && fecha.Date < fechaNotificacion.Value.Date)
            return Pendiente("la fecha de acreditación es inválida o no corresponde al período de la resolución.");
        var monto = SriValorConIntereses.Importe(match.Groups["monto"].Value);
        if (!monto.HasValue || monto.Value <= 0)
            return Pendiente("el monto acreditado no es válido.");
        return new(new(tramite.Trim(), resolucion.Trim(), fecha.Date, monto.Value),
            $"El SRI confirma la acreditación bancaria el {fecha:dd/MM/yyyy}, por USD {monto.Value:F2}.");
    }

    public static ResultadoAcreditacionSri DesdeEmision(string tramite, string resolucion, EmisionSri? emision, DateTime hoy)
    {
        if (string.IsNullOrWhiteSpace(tramite) || string.IsNullOrWhiteSpace(resolucion)
            || emision is null || emision.FormaPago != "NOTA DE CREDITO" || emision.Fuente != "BUZON"
            || !Regex.IsMatch(emision.Codigo, @"^\d+$") || emision.Valor <= 0
            || emision.Fecha.Year < 1753 || emision.Fecha.Date > hoy.Date)
            return new(null, "Acreditación de nota de crédito pendiente: falta una emisión real del buzón vinculada exactamente al trámite y resolución.");
        return new(new(tramite.Trim(), resolucion.Trim(), emision.Fecha.Date, emision.Valor),
            $"Nota de crédito acreditada por emisión el {emision.Fecha:dd/MM/yyyy}. Movimiento SRI: {emision.Codigo}.");
    }
}
