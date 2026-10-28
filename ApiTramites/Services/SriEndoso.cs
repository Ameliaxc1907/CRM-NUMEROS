using System.Globalization;
using System.Text.RegularExpressions;

namespace ApiTramites.Services;

public sealed record MovimientoCuentaSri(string Codigo, DateTime? FechaHora, string Nombre, string Tipo,
    decimal? SaldoInicial, decimal? Monto, decimal? SaldoFinal, string? Beneficiario = null);

public sealed record EndosoSri(string CodigoEmision, DateTime FechaEmision, string Codigo,
    DateTime Fecha, decimal Valor, string Beneficiario);

public sealed record ResultadoEndosoSri(EndosoSri? Endoso, string Mensaje);

public static class SriEndoso
{
    public static DateTime? FechaHora(string texto)
    {
        var formatos = new[] { "dd/MM/yyyy HH:mm:ss", "d/M/yyyy H:mm:ss", "yyyy-MM-dd HH:mm:ss", "yyyy/MM/dd HH:mm:ss" };
        return DateTime.TryParseExact(texto.Trim(), formatos, CultureInfo.InvariantCulture,
            DateTimeStyles.None, out var fecha) ? fecha : null;
    }

    public static string? LeerBeneficiario(string texto)
    {
        var normalizado = SriValorConIntereses.Normalizar(texto);
        if (!normalizado.Contains("DATOS DEL NUEVO BENEFICIARIO", StringComparison.Ordinal)) return null;
        var identificacion = Regex.Match(normalizado, @"\bIDENTIFICACION\s*:\s*(\d{10}(?:\d{3})?)\b");
        return identificacion.Success ? identificacion.Groups[1].Value : null;
    }

    public static ResultadoEndosoSri Relacionar(EmisionSri emision,
        IEnumerable<IReadOnlyList<MovimientoCuentaSri>> bloques, string? beneficiarioEsperado)
    {
        ResultadoEndosoSri Pendiente(string motivo) => new(null, "Endoso pendiente: " + motivo);
        if (emision.Fuente != "BUZON" || emision.FormaPago != "NOTA DE CREDITO")
            return Pendiente("no hay una emisión vinculada exactamente al trámite en el buzón.");

        var cuentas = bloques.ToList();
        var coincidencias = cuentas.SelectMany(b => b).Count(m => m.Codigo == emision.Codigo);
        if (coincidencias != 1)
            return Pendiente("el código de emisión no aparece una sola vez en el historial completo consultado.");
        var cuenta = cuentas.Single(b => b.Any(m => m.Codigo == emision.Codigo));
        if (cuenta.Any(m => !m.FechaHora.HasValue || !Regex.IsMatch(m.Codigo, @"^\d{1,100}$")))
            return Pendiente("hay movimientos sin fecha/hora o código legibles; no se puede asegurar la secuencia.");

        var movimientos = cuenta.OrderBy(m => m.FechaHora).ToList();
        var indice = movimientos.FindIndex(m => m.Codigo == emision.Codigo);
        var origen = movimientos[indice];
        if (SriValorConIntereses.Normalizar(origen.Nombre) != "EMISION"
            || SriValorConIntereses.Normalizar(origen.Tipo) != "CREDITO"
            || origen.FechaHora!.Value.Date != emision.Fecha.Date
            || emision.Valor <= 0 || origen.SaldoInicial != 0m
            || origen.Monto != emision.Valor || origen.SaldoFinal != emision.Valor)
            return Pendiente("la emisión no inicia desde cero con el importe exacto del buzón.");
        if (indice + 1 >= movimientos.Count)
            return Pendiente("todavía no aparece un movimiento posterior a la emisión.");

        var destino = movimientos[indice + 1];
        if (movimientos.Count(m => m.FechaHora == origen.FechaHora) != 1
            || movimientos.Count(m => m.FechaHora == destino.FechaHora) != 1
            || destino.FechaHora <= origen.FechaHora
            || SriValorConIntereses.Normalizar(destino.Nombre) != "ENDOSO"
            || SriValorConIntereses.Normalizar(destino.Tipo) != "DEBITO"
            || destino.SaldoInicial != emision.Valor || destino.Monto != emision.Valor || destino.SaldoFinal != 0m)
            return Pendiente("el siguiente movimiento no es un endoso total aislado que deje el saldo en cero.");
        if (destino.Beneficiario is null || !Regex.IsMatch(destino.Beneficiario, @"^(?:\d{10}|\d{13})$"))
            return Pendiente("no se pudo comprobar la identificación del nuevo beneficiario en la lupa.");
        if (!string.IsNullOrWhiteSpace(beneficiarioEsperado) && destino.Beneficiario != beneficiarioEsperado)
            return Pendiente("el nuevo beneficiario no coincide con el esperado.");

        return new(new EndosoSri(origen.Codigo, origen.FechaHora.Value, destino.Codigo,
                destino.FechaHora!.Value, emision.Valor, destino.Beneficiario),
            $"Endoso {destino.Codigo} relacionado con la emisión {origen.Codigo}: saldo cero, importe exacto y sin movimientos intermedios.");
    }
}
