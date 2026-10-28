using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace ApiTramites.Services;

public sealed record EmisionSri(
    string Codigo,
    DateTime Fecha,
    decimal Valor,
    string Fuente,
    string FormaPago = "NO APLICA");
public sealed record ResultadoValorConIntereses(
    EmisionSri? Emision,
    string Mensaje,
    decimal? ValorDeudaCompensada = null,
    decimal? ValorDevolucionCompensada = null,
    string? RutaPdfCompensacion = null)
{
    [System.Text.Json.Serialization.JsonIgnore]
    public ResultadoEndosoSri? BusquedaEndoso { get; init; }

    [System.Text.Json.Serialization.JsonIgnore]
    public bool TieneImportesCompletos => Emision is not null
        && ValorDeudaCompensada.HasValue && ValorDevolucionCompensada.HasValue
        && Emision.Valor >= 0 && ValorDeudaCompensada.Value >= 0 && ValorDevolucionCompensada.Value >= 0
        && Emision.Valor == ValorDeudaCompensada.Value + ValorDevolucionCompensada.Value;
}

public static class SriValorConIntereses
{
    private const int DiasAntesReferencia = 15;
    private const int DiasDespuesReferencia = 180;

    public static ResultadoValorConIntereses CompletarConRespaldo(
        ResultadoValorConIntereses principal, ResultadoValorConIntereses? respaldo)
    {
        if (respaldo?.TieneImportesCompletos != true)
            return respaldo is not null && !principal.TieneImportesCompletos && !string.IsNullOrWhiteSpace(respaldo.Mensaje)
                ? principal with { Mensaje = principal.Mensaje + " Compensación SRI y neto devuelto pendientes: " + respaldo.Mensaje }
                : principal;
        if (principal.Emision is null) return respaldo with { BusquedaEndoso = principal.BusquedaEndoso ?? respaldo.BusquedaEndoso };
        var forma = principal.Emision.FormaPago == "NO APLICA"
            ? respaldo.Emision!.FormaPago : principal.Emision.FormaPago;
        if (principal.TieneImportesCompletos)
            return principal.Emision.Valor == respaldo.Emision!.Valor
                ? principal with { Emision = principal.Emision with { FormaPago = forma } } : principal;
        if (principal.Emision.Valor != respaldo.Emision!.Valor)
            return principal with
            {
                Mensaje = principal.Mensaje + " El total de la emisión difiere de la liquidación de la resolución; no se mezclaron los importes. Requiere revisión."
            };

        return principal with
        {
            Emision = principal.Emision with { FormaPago = forma },
            ValorDeudaCompensada = respaldo.ValorDeudaCompensada,
            ValorDevolucionCompensada = respaldo.ValorDevolucionCompensada,
            RutaPdfCompensacion = respaldo.RutaPdfCompensacion,
            Mensaje = principal.Mensaje + " " + respaldo.Mensaje
        };
    }

    public static string Normalizar(string texto) => Regex.Replace(new string((texto ?? string.Empty).Normalize(NormalizationForm.FormD)
        .Where(c => CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark).ToArray()), @"\s+", " ").Trim().ToUpperInvariant();

    public static decimal? Importe(string texto)
    {
        var numero = (texto ?? string.Empty)
            .Replace('\u00A0', ' ')
            .Trim();
        numero = Regex.Replace(numero, @"^(?:USD\.?|US\$|\$)\s*", "", RegexOptions.IgnoreCase)
            .Replace(" ", string.Empty)
            .Replace("'", string.Empty);

        if (numero.Length == 0 || numero.StartsWith("-", StringComparison.Ordinal)) return null;
        if (numero.StartsWith("+", StringComparison.Ordinal)) numero = numero[1..];
        if (!Regex.IsMatch(numero, @"^[0-9.,]+$")) return null;

        var ultimoPunto = numero.LastIndexOf('.');
        var ultimaComa = numero.LastIndexOf(',');
        var separador = Math.Max(ultimoPunto, ultimaComa);
        string normalizado;

        if (separador >= 0)
        {
            var decimales = numero.Length - separador - 1;
            if (decimales is 1 or 2)
            {
                var entero = numero[..separador].Replace(".", string.Empty).Replace(",", string.Empty);
                var decimalTexto = numero[(separador + 1)..];
                if (entero.Length == 0) entero = "0";
                normalizado = entero + "." + decimalTexto.PadRight(2, '0');
            }
            else
            {
                normalizado = numero.Replace(".", string.Empty).Replace(",", string.Empty);
            }
        }
        else
        {
            normalizado = numero;
        }

        return decimal.TryParse(normalizado, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var valor)
            && valor >= 0m && valor <= 9999999999999999.99m
            ? decimal.Round(valor, 2, MidpointRounding.AwayFromZero)
            : null;
    }

    public static DateTime? Fecha(string texto)
    {
        var fecha = Regex.Match(texto ?? string.Empty, @"\b(?:\d{4}[-/]\d{1,2}[-/]\d{1,2}|\d{1,2}/\d{1,2}/\d{4})\b").Value;
        return DateTime.TryParseExact(fecha, new[] { "yyyy-MM-dd", "yyyy/M/d", "yyyy/MM/dd", "dd/MM/yyyy", "d/M/yyyy", "dd/M/yyyy", "d/MM/yyyy" },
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

        // El número de trámite (y, cuando existe, la resolución) identifican de forma exacta
        // la emisión del buzón. No se descarta una coincidencia exacta solo por una ventana
        // estimada de fechas, porque el SRI puede emitir/notificar días o meses después.
        return new(codigo, fecha.Value, valor.Value, "BUZON", "NOTA DE CREDITO");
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

        // Este margen únicamente evita relacionar importes desproporcionados. La selección
        // principal se hace por tipo EMISION, fecha, código de movimiento y cercanía al trámite.
        // Se admite una diferencia amplia porque en expedientes antiguos los intereses pueden
        // superar ampliamente los pocos dólares que permitía la regla inicial.
        return Math.Max(500m, Math.Min(100000m, aprobado * 2.00m));
    }

    public static bool EsValorCompatible(decimal valor, decimal aprobado, bool referenciaEsValorSolicitado = false)
    {
        if (aprobado <= 0) return false;
        var toleranciaInferior = referenciaEsValorSolicitado
            ? Math.Max(1m, Math.Min(50m, aprobado * 0.005m))
            : 0.02m;
        if (valor < aprobado - toleranciaInferior) return false;
        return valor - aprobado <= MargenIntereses(aprobado);
    }

    public static IReadOnlyList<EmisionSri> LeerMovimientos(string nombre, string fecha, string codigo,
        string montoMovimiento, string saldoFinal, DateTime referencia, decimal aprobado,
        bool referenciaEsValorSolicitado = false)
    {
        var nombreNormalizado = Normalizar(nombre);
        if (!nombreNormalizado.Contains("EMISION", StringComparison.Ordinal) ||
            aprobado <= 0 ||
            !Regex.IsMatch((codigo ?? string.Empty).Trim(), @"^\d+$"))
            return Array.Empty<EmisionSri>();

        var dia = Fecha(fecha);
        if (!dia.HasValue || !FechaCercana(dia.Value, referencia)) return Array.Empty<EmisionSri>();

        var monto = Importe(montoMovimiento);
        var saldo = Importe(saldoFinal);
        var candidatos = new List<EmisionSri>(2);
        var formaPago = FormaPago(nombreNormalizado);

        // SALDO FINAL es la fuente del total aprobado más intereses. El monto del
        // movimiento se usa únicamente cuando la fila no contiene un saldo válido.
        if (saldo.HasValue && EsValorCompatible(saldo.Value, aprobado, referenciaEsValorSolicitado))
            candidatos.Add(new EmisionSri((codigo ?? string.Empty).Trim(), dia.Value, saldo.Value, "ESTADO_CUENTA_SALDO", formaPago));
        else if (monto.HasValue && EsValorCompatible(monto.Value, aprobado, referenciaEsValorSolicitado))
            candidatos.Add(new EmisionSri((codigo ?? string.Empty).Trim(), dia.Value, monto.Value, "ESTADO_CUENTA_MONTO", formaPago));

        return candidatos
            .GroupBy(x => new { x.Codigo, x.Fecha, x.Valor })
            .Select(g => g.First())
            .ToList();
    }

    public static string FormaPago(string textoNormalizado)
    {
        var texto = Normalizar(textoNormalizado);
        if (texto.Contains("NOTA DE CREDITO", StringComparison.Ordinal))
            return "NOTA DE CREDITO";
        if (texto.Contains("BANCO", StringComparison.Ordinal) ||
            texto.Contains("CUENTA BANCARIA", StringComparison.Ordinal) ||
            texto.Contains("TRANSFERENCIA", StringComparison.Ordinal) ||
            texto.Contains("ACREDITACION", StringComparison.Ordinal))
            return "BANCO";
        return "NO APLICA";
    }

    public static EmisionSri? LeerMovimiento(string nombre, string fecha, string codigo, string saldoFinal,
        DateTime referencia, decimal aprobado) =>
        LeerMovimientos(nombre, fecha, codigo, string.Empty, saldoFinal, referencia, aprobado).FirstOrDefault();

    public static EmisionSri? LeerMovimiento(string nombre, string fecha, string codigo,
        string montoMovimiento, string saldoFinal, DateTime referencia, decimal aprobado) =>
        ResolverEstadoCuenta(LeerMovimientos(nombre, fecha, codigo, montoMovimiento, saldoFinal, referencia, aprobado), referencia, aprobado).Emision;

    public static ResultadoValorConIntereses ResolverEstadoCuenta(
        IEnumerable<EmisionSri> emisiones,
        DateTime referencia,
        decimal aprobado,
        bool referenciaEsValorSolicitado = false)
    {
        var compatibles = emisiones
            .Where(e => EsValorCompatible(e.Valor, aprobado, referenciaEsValorSolicitado) && FechaCercana(e.Fecha, referencia))
            .GroupBy(e => new { e.Codigo, e.Fecha, e.Valor })
            .Select(g => g.OrderBy(x => PrioridadFuente(x.Fuente)).First())
            .ToList();

        if (compatibles.Count == 0)
            return new(null, "No se encontró una emisión compatible en ESTADO_CUENTA.");

        // Una misma fila puede aportar MONTO y SALDO. Primero se deja un único valor por
        // código/fecha, priorizando SALDO cuando representa un total superior compatible;
        // si el saldo resulta acumulado o desproporcionado, ya habrá sido filtrado.
        var porMovimiento = compatibles
            .GroupBy(e => new { e.Codigo, e.Fecha })
            .Select(g =>
            {
                var saldo = g.Where(x => x.Fuente.Contains("SALDO", StringComparison.Ordinal))
                    .OrderByDescending(x => x.Valor)
                    .FirstOrDefault();
                var monto = g.Where(x => x.Fuente.Contains("MONTO", StringComparison.Ordinal))
                    .OrderBy(x => Math.Abs(x.Valor - aprobado))
                    .FirstOrDefault();

                if (saldo is not null && monto is not null)
                {
                    // El saldo final representa el importe neto vigente del título valor;
                    // el monto del movimiento puede incluir un valor distinto al aprobado.
                    return saldo;
                }
                return saldo ?? monto ?? g.First();
            })
            .OrderBy(e => Math.Abs((e.Fecha.Date - referencia.Date).TotalDays))
            .ThenBy(e => PrioridadFuente(e.Fuente))
            .ThenBy(e => Math.Abs(e.Valor - aprobado))
            .ThenBy(e => e.Codigo, StringComparer.Ordinal)
            .ToList();

        var exactas = porMovimiento.Where(e => Math.Abs(e.Valor - aprobado) <= 0.02m).ToList();
        var seleccionables = exactas.Count > 0 ? exactas : porMovimiento;
        var mejor = seleccionables[0];
        var extra = seleccionables.Count > 1
            ? $" Se evaluaron {seleccionables.Count} emisiones del estado de cuenta y se seleccionó la más cercana al trámite."
            : string.Empty;

        return new(mejor,
            $"Total aprobado más intereses: {mejor.Valor.ToString("F2", CultureInfo.InvariantCulture)}. " +
            $"Fuente: {mejor.Fuente}; codigoMovimiento={mejor.Codigo}; fecha {mejor.Fecha:yyyy-MM-dd}.{extra}");
    }

    private static int PrioridadFuente(string fuente)
    {
        if (fuente.Contains("SALDO", StringComparison.Ordinal)) return 0;
        if (fuente.Contains("MONTO", StringComparison.Ordinal)) return 1;
        return 2;
    }

    public static ResultadoValorConIntereses Resolver(IEnumerable<EmisionSri> emisiones, string fuente)
    {
        var candidatos = emisiones
            .GroupBy(e => new { e.Codigo, e.Fecha, e.Valor })
            .Select(g => g.First())
            .ToList();

        if (candidatos.Count == 1)
        {
            var e = candidatos[0];
            return new(e, $"Total aprobado más intereses: {e.Valor.ToString("F2", CultureInfo.InvariantCulture)}. Fuente: {fuente}; codigoMovimiento={e.Codigo}; fecha {e.Fecha:yyyy-MM-dd}.");
        }

        return new(null, candidatos.Count > 1
            ? $"Hay varias emisiones compatibles en {fuente}; se requiere revisar la relación exacta con el trámite."
            : $"No se encontró una emisión compatible en {fuente}.");
    }
}
