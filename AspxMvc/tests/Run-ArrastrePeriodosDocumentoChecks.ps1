param([string]$ProjectPath = (Split-Path $PSScriptRoot -Parent))

# Ejecutar con Windows PowerShell despues de compilar el proyecto. No accede a SQL.
$ErrorActionPreference = 'Stop'
$ProgressPreference = 'SilentlyContinue'
$bin = Join-Path $ProjectPath 'bin'
Add-Type -AssemblyName System.Web
[void][Reflection.Assembly]::LoadFrom((Join-Path $bin 'Newtonsoft.Json.dll'))
[void][Reflection.Assembly]::LoadFrom((Join-Path $bin 'AspxMvc.dll'))

Add-Type -ReferencedAssemblies @(
    (Join-Path $bin 'AspxMvc.dll'), 'System.Web.dll', 'System.Core.dll'
) -TypeDefinition @'
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.Serialization;
using System.Text.RegularExpressions;
using AspxMvc.GestionTributaria;

public static class ArrastrePeriodosDocumentoChecks
{
    private static readonly BindingFlags Flags = BindingFlags.Instance | BindingFlags.NonPublic;

    private static void Assert(bool condition, string message)
    {
        if (!condition) throw new Exception(message);
    }

    private static ArrastrePeriodoDto Periodo(int year, int month)
    {
        return new ArrastrePeriodoDto { Anio = year, Mes = month, Dec499 = 100m, Dec564 = 25m };
    }

    private static void VerificarMatrices(object page, List<ArrastrePeriodoDto> periods, int expected)
    {
        foreach (string method in new[] { "RenderizarMatrizIngresoHorizontal", "RenderizarMatrizDiferenciasHorizontal" })
        {
            string html = (string)typeof(AnalisisArrastre).GetMethod(method, Flags).Invoke(page, new object[] { periods });
            if (expected == 0)
            {
                Assert(html == string.Empty, method + ": genero meses sin documentos.");
                continue;
            }
            var header = Regex.Match(html, @"<thead>\s*<tr>(.*?)</tr>", RegexOptions.Singleline).Groups[1].Value;
            Assert(Regex.Matches(header, "colspan=").Count == expected, method + ": cantidad incorrecta de meses.");
            Assert(!html.Contains("Sin declaración"), method + ": genero una columna vacia.");
            Assert(header.IndexOf("ENERO", StringComparison.Ordinal) < header.IndexOf("NOVIEMBRE", StringComparison.Ordinal),
                method + ": meses desordenados.");
            if (expected == 6)
                Assert(!header.Contains("FEBRERO") && !header.Contains("DICIEMBRE"), method + ": invento meses ausentes.");
            if (expected == 7)
                Assert(header.Contains("2025"), method + ": excluyo un documento de otro anio.");
        }
    }

    public static string Run()
    {
        object page = FormatterServices.GetUninitializedObject(typeof(AnalisisArrastre));
        var state = (System.Web.UI.StateBag)typeof(System.Web.UI.Control).GetProperty("ViewState", Flags).GetValue(page, null);
        state["AnioDesde"] = 2024;
        state["MesDesde"] = 1;
        state["AnioHasta"] = 2025;
        state["MesHasta"] = 1;
        var periods = new List<ArrastrePeriodoDto>();
        VerificarMatrices(page, null, 0);
        VerificarMatrices(page, periods, 0);
        foreach (int month in new[] { 11, 7, 3, 9, 1, 5 }) periods.Add(Periodo(2024, month));
        VerificarMatrices(page, periods, 6);
        state["AnioHasta"] = 2024;
        state["MesHasta"] = 12;
        periods.Add(Periodo(2025, 1));
        VerificarMatrices(page, periods, 7);
        periods.Add(Periodo(2024, 1));
        VerificarMatrices(page, periods, 7);
        periods.RemoveAt(periods.Count - 1);

        var keys = new HashSet<int>(periods.Select(p => p.Anio * 100 + p.Mes));
        typeof(AnalisisArrastre).GetField("_periodosDeclarados", Flags).SetValue(page, keys);
        var classify = typeof(AnalisisArrastre).GetMethod("ClasificarRangoPeriodo", Flags);
        Assert((string)classify.Invoke(page, new object[] { 2025, 1 }) == "EN_RANGO", "Excluyo el mayor de un mes 104 de 2025.");
        Assert((string)classify.Invoke(page, new object[] { 2024, 2 }) == "FUERA_DE_RANGO", "Incluyo un mayor de un mes sin 104.");
        Assert((string)classify.Invoke(page, new object[] { 2023, 12 }) == "ANTECEDENTE", "Perdio el soporte historico.");
        keys.Clear();
        Assert((string)classify.Invoke(page, new object[] { 2024, 1 }) == "FUERA_DE_RANGO", "Activo un mes sin declaraciones.");

        var result = new ArrastreIvaCalculatorService().ProcesarCadena(periods,
            new List<ArrastreComprobanteDto>(), new List<ArrastreCuentaMayorDto>(),
            new List<ArrastreConciliacionPeriodoDto>(), 0m, 0m, false, new DateTime(2026, 11, 11));
        Assert(result.Periodos.Count == 7 && result.Conciliaciones.Count == 7, "El calculo exigio meses sin documentos.");
        Assert(result.Periodos.Last().Anio == 2025, "El calculo excluyo el documento de 2025.");

        var january = new ArrastrePeriodoDto { Anio = 2024, Mes = 1, Dec499 = 1575m, Dec564 = 465m, Dec609 = 110m };
        var february = Periodo(2024, 2);
        var ledgers = new List<ArrastreCuentaMayorDto>();
        foreach (string kind in new[] { TipoMayorContable.IvaVentas, TipoMayorContable.IvaCompras, TipoMayorContable.RetencionesIva })
            ledgers.Add(new ArrastreCuentaMayorDto { Anio = 2024, Mes = 1, TipoMayor = kind, Creditos = 45m, SaldoFinal = 45m });
        new ArrastreIvaCalculatorService().ProcesarCadena(new List<ArrastrePeriodoDto> { january, february },
            new List<ArrastreComprobanteDto>(), ledgers, new List<ArrastreConciliacionPeriodoDto>(),
            0m, 2000m, true, new DateTime(2026, 11, 11));
        Assert(january.MayorDebitoVentas == 45m && january.MayorCreditoCompras == 45m && january.MayorRetenciones == 45m,
            "Los mayores de enero no llegaron al analisis.");
        Assert(january.BaseDebitoAjustado == 1575m && january.BaseCreditoAjustado == 45m, "No aplico MAX en ventas / MIN en compras.");
        Assert(!february.MayorDebitoVentas.HasValue && !february.MayorCreditoCompras.HasValue && !february.MayorRetenciones.HasValue,
            "Asigno a febrero un mayor que solo contiene enero.");
        return "OK: matrices vacias, 6 meses discontinuos, otro anio, columnas unicas, mayores y calculo sobre los meses cargados.";
    }
}
'@

[ArrastrePeriodosDocumentoChecks]::Run()
