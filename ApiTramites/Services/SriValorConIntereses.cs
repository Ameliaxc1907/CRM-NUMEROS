using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace ApiTramites.Services;

public sealed record EmisionSri(string Codigo, DateTime Fecha, decimal Valor, string Fuente);
public sealed record ResultadoValorConIntereses(EmisionSri? Emision, string Mensaje);

public static class SriValorConIntereses
{
    private const int DiasAntesReferencia = 7;
    private const int DiasDespuesReferencia = 45;

    public static string Normalizar(string texto) => Regex.Replace(new string((texto ?? string.Empty).Normalize(NormalizationForm.FormD)
        .Where(c => CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark).ToArray()), @"\s+", " ").Trim().ToUpperInvariant();

    public static decimal? Importe(string texto)
    {
        var numero = Regex.Replace((texto ?? string.Empty).Trim(), @"^(?:USD\.?|US\$|\$)\s*", "", RegexOptions.IgnoreCase);
        if (!Regex.IsMatch(numero, @"^(?:\d{1,3}(?:[.,]\d{3})+|\d+)[.,]\d{2}$")) return null;
        var enteros = numero[..^3];
        if (enteros.Contains(numero[^3])) return null;
        numero = enteros.Replace(".", "").Replace(",", "") + "." + numero[^2..];
        return decimal.TryParse(numero, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var valor)
            && valor <= 9999999999999999.99m ? valor : null;
    }

    public static DateTime? Fecha(string texto)
    {
        var fecha = Regex.Match(texto ?? string.Empty, @"\b(?:\d{4}-\d{2}-\d{2}|\d{1,2}/\d{1,2}/\d{4})\b").Value;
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
        if (codigo.Length == 0 || !fecha.HasValue || !valor.HasValue) return null;
        if (fechaContestacion.HasValue && !FechaCercana(fecha.Value, fechaContestacion.Value)) return null;
        return new(codigo, fecha.Value, valor.Value, "BUZON");
    }

    public static bool FechaCercana(DateTime fecha, DateTime referencia) =>
        fecha.Date >= referencia.Date.AddDays(-DiasAntesReferencia) &&
        fecha.Date <= referencia.Date.AddDays(DiasDespuesReferencia);

    public static DateTime FechaInicioConsulta(DateTime referencia) => referencia.Date.AddDays(-DiasAntesReferencia);

    public static DateTime FechaFinConsulta(DateTime referencia, DateTime hoy)
    {
        var finEsperado = referencia.Date.AddDays(DiasDespuesReferencia);
        return finEsperado < hoy.Date ? finEsperado : hoy.Date;
    }

    public static decimal MargenIntereses(decimal aprobado)
    {
        if (aprobado <= 0) return 0;
        return Math.Max(100m, Math.Min(10000m, aprobado * 0.50m));
    }

    public static EmisionSri? LeerMovimiento(string nombre, string fecha, string codigo, string saldoFinal,
        DateTime referencia, decimal aprobado) =>
        LeerMovimiento(nombre, fecha, codigo, string.Empty, saldoFinal, referencia, aprobado);

    public static EmisionSri? LeerMovimiento(string nombre, string fecha, string codigo,
        string montoMovimiento, string saldoFinal, DateTime referencia, decimal aprobado)
    {
        if (Normalizar(nombre) != "EMISION" || aprobado <= 0 || !Regex.IsMatch((codigo ?? string.Empty).Trim(), @"^\d+$"))
            return null;

        var dia = Fecha(fecha);
        if (!dia.HasValue || !FechaCercana(dia.Value, referencia)) return null;

        // MONTO DEL MOVIMIENTO identifica el valor propio de cada emisión. SALDO FINAL puede ser
        // acumulativo y por eso solo se usa como respaldo cuando el portal no muestra el monto.
        var monto = Importe(montoMovimiento);
        var saldo = Importe(saldoFinal);
        var valor = monto ?? saldo;
        if (!valor.HasValue) return null;

        var diferencia = valor.Value - aprobado;
        if (diferencia < -0.02m || diferencia > MargenIntereses(aprobado)) return null;

        return new(codigo.Trim(), dia.Value, valor.Value, "ESTADO_CUENTA");
    }

    public static ResultadoValorConIntereses ResolverEstadoCuenta(
        IEnumerable<EmisionSri> emisiones,
        DateTime referencia,
        decimal aprobado)
    {
        var candidatos = emisiones
            .Where(e => e.Valor >= aprobado - 0.02m && FechaCercana(e.Fecha, referencia))
            .GroupBy(e => new { e.Codigo, e.Fecha, e.Valor })
            .Select(g => g.First())
            .OrderBy(e => Math.Abs((e.Fecha.Date - referencia.Date).TotalDays))
            .ThenBy(e => Math.Max(0m, e.Valor - aprobado))
            .ThenBy(e => e.Codigo, StringComparer.Ordinal)
            .ToList();

        if (candidatos.Count == 0)
            return new(null, "No se encontró una emisión compatible en ESTADO_CUENTA.");

        var mejor = candidatos[0];
        if (candidatos.Count > 1)
        {
            var segundo = candidatos[1];
            var diasMejor = Math.Abs((mejor.Fecha.Date - referencia.Date).TotalDays);
            var diasSegundo = Math.Abs((segundo.Fecha.Date - referencia.Date).TotalDays);
            var diferenciaMejor = Math.Max(0m, mejor.Valor - aprobado);
            var diferenciaSegundo = Math.Max(0m, segundo.Valor - aprobado);

            if (diasMejor == diasSegundo && Math.Abs(diferenciaMejor - diferenciaSegundo) <= 0.02m)
                return new(null, "Hay varias emisiones equivalentes en ESTADO_CUENTA; se requiere revisar la relación con el trámite.");
        }

        return new(mejor,
            $"Total aprobado más intereses: {mejor.Valor.ToString("F2", CultureInfo.InvariantCulture)}. " +
            $"Fuente: ESTADO_CUENTA; codigoMovimiento={mejor.Codigo}; fecha {mejor.Fecha:yyyy-MM-dd}.");
    }

    public static ResultadoValorConIntereses Resolver(IEnumerable<EmisionSri> emisiones, string fuente)
    {
        var candidatos = emisiones.Distinct().ToList();
        if (candidatos.Count == 1)
        {
            var e = candidatos[0];
            return new(e, $"Total aprobado más intereses: {e.Valor.ToString("F2", CultureInfo.InvariantCulture)}. Fuente: {fuente}; codigoMovimiento={e.Codigo}; fecha {e.Fecha:yyyy-MM-dd}.");
        }
        return new(null, candidatos.Count > 1
            ? $"Hay varias emisiones compatibles en {fuente}; se requiere revisar la relación con el trámite."
            : $"No se encontró una emisión compatible en {fuente}.");
    }
}
