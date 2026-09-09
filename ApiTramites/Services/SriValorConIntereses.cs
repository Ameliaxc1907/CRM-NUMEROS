using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace ApiTramites.Services;

public sealed record EmisionSri(string Codigo, DateTime Fecha, decimal Valor, string Fuente);
public sealed record ResultadoValorConIntereses(EmisionSri? Emision, string Mensaje);

public static class SriValorConIntereses
{
    public static string Normalizar(string texto) => Regex.Replace(new string(texto.Normalize(NormalizationForm.FormD)
        .Where(c => CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark).ToArray()), @"\s+", " ").Trim().ToUpperInvariant();

    public static decimal? Importe(string texto)
    {
        var numero = Regex.Replace(texto.Trim(), @"^(?:USD\.?|US\$|\$)\s*", "", RegexOptions.IgnoreCase);
        if (!Regex.IsMatch(numero, @"^(?:\d{1,3}(?:[.,]\d{3})+|\d+)[.,]\d{2}$")) return null;
        var enteros = numero[..^3];
        if (enteros.Contains(numero[^3])) return null;
        numero = enteros.Replace(".", "").Replace(",", "") + "." + numero[^2..];
        return decimal.TryParse(numero, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var valor)
            && valor <= 9999999999999999.99m ? valor : null;
    }

    public static DateTime? Fecha(string texto)
    {
        var fecha = Regex.Match(texto, @"\b(?:\d{4}-\d{2}-\d{2}|\d{1,2}/\d{1,2}/\d{4})\b").Value;
        return DateTime.TryParseExact(fecha, new[] { "yyyy-MM-dd", "dd/MM/yyyy", "d/M/yyyy", "dd/M/yyyy", "d/MM/yyyy" },
            CultureInfo.InvariantCulture, DateTimeStyles.None, out var valor) ? valor.Date : null;
    }

    public static EmisionSri? LeerAlerta(string texto, string tramite, string? resolucion, DateTime? fechaContestacion)
    {
        var t = Normalizar(texto);
        string Campo(string patron) => Regex.Match(t, patron).Groups[1].Value;
        var numeroTramite = Campo(@"NUMERO DE TRAMITE\s*/\s*JUICIO\s*/\s*SOLICITUD\s*:\s*(\d+)\b");
        if (numeroTramite != tramite) return null;
        var numeroResolucion = Campo(@"NUMERO DE RESOLUCION\s*/\s*SENTENCIA\s*/\s*ACTA DE DETERMINACION\s*:\s*([A-Z0-9-]+)");
        if (!string.IsNullOrWhiteSpace(resolucion) && numeroResolucion != Normalizar(resolucion)) return null;
        var codigo = Campo(@"CODIGO DE MOVIMIENTO\s*:\s*(\d+)\b");
        var fecha = Fecha(Campo(@"FECHA DE MOVIMIENTO\s*:\s*(\d{4}-\d{2}-\d{2}|\d{1,2}/\d{1,2}/\d{4})"));
        var valor = Importe(Campo(@"VALOR\s*/\s*SALDO EMITIDO\s*:\s*((?:USD\.?\s*)?[\d.,]+)(?!\d)"));
        if (codigo.Length == 0 || !fecha.HasValue || !valor.HasValue ||
            (fechaContestacion.HasValue && fecha.Value < fechaContestacion.Value.Date)) return null;
        return new(codigo, fecha.Value, valor.Value, "BUZON");
    }

    public static bool FechaCercana(DateTime fecha, DateTime referencia) =>
        fecha.Date >= referencia.Date && fecha.Date <= referencia.Date.AddDays(30);

    public static EmisionSri? LeerMovimiento(string nombre, string fecha, string codigo, string saldo,
        DateTime referencia, decimal aprobado)
    {
        if (Normalizar(nombre) != "EMISION" || aprobado <= 0 || !Regex.IsMatch(codigo.Trim(), @"^\d+$")) return null;
        var dia = Fecha(fecha);
        var valor = Importe(saldo);
        var tolerancia = Math.Min(25m, Math.Max(5m, aprobado * 0.01m));
        if (!dia.HasValue || !valor.HasValue || !FechaCercana(dia.Value, referencia) || Math.Abs(valor.Value - aprobado) > tolerancia) return null;
        return new(codigo.Trim(), dia.Value, valor.Value, "ESTADO_CUENTA");
    }

    public static ResultadoValorConIntereses Resolver(IEnumerable<EmisionSri> emisiones, string fuente)
    {
        var candidatos = emisiones.Distinct().ToList();
        if (candidatos.Count == 1)
        {
            var e = candidatos[0];
            return new(e, $"Total aprobado más intereses: {e.Valor.ToString("F2", CultureInfo.InvariantCulture)}. Fuente: {fuente}; emisión {e.Codigo}; fecha {e.Fecha:yyyy-MM-dd}.");
        }
        return new(null, candidatos.Count > 1
            ? $"Hay varias emisiones compatibles en {fuente}; se requiere revisar la relación con el trámite."
            : $"No se encontró una emisión compatible en {fuente}.");
    }
}
