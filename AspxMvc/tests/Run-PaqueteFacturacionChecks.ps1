param([switch]$SkipBuild)
$ErrorActionPreference = 'Stop'
$projectRoot = Split-Path -Parent $PSScriptRoot
if (!$SkipBuild) {
    & 'C:\Program Files (x86)\Microsoft Visual Studio\2019\Community\MSBuild\Current\Bin\MSBuild.exe' (Join-Path $projectRoot 'AspxMvc.csproj') /t:Build /p:Configuration=Debug /v:quiet /nologo /clp:ErrorsOnly
    if ($LASTEXITCODE -ne 0) { throw 'Falló la compilación del CRM' }
}

# Compila los métodos reales con controles WebForms y dependencias aisladas: no carga Web.config ni ejecuta SQL.
$source = [IO.File]::ReadAllText((Join-Path $projectRoot 'GestionTributaria\GTVENTAS.FacturacionElectronica.cs'))
$header = "using System;`nusing System.Collections.Generic;`nusing System.Globalization;`nusing System.Linq;`nusing System.Web.UI.WebControls;`nnamespace AspxMvc { public partial class GTVENTAS : System.Web.UI.Page { void limpiarDespuesDeGuardar() {} void mostrarMensaje(string m) {} bool EsModoCotizacion() { return false; }`n"
$plans = $source.Substring($source.IndexOf('        private sealed class PlanFacturacionElectronica'))
$mainSource = [IO.File]::ReadAllText((Join-Path $projectRoot 'GestionTributaria\GTVENTAS.aspx.cs'))
$totalStart = $mainSource.IndexOf('        void calculoTotal()')
$total = $mainSource.Substring($totalStart, $mainSource.IndexOf('        private string ObtenerBancoPago()', $totalStart) - $totalStart)
$flow = [IO.File]::ReadAllText((Join-Path $projectRoot 'GestionTributaria\FacturacionElectronicaFlujoService.cs'))
$flowStart = $flow.IndexOf('        private const string PrefijoProveedor')
$flowHeader = "    internal class FacturacionElectronicaEvidenciasInfo { public bool TieneAprobacion; public string AprobacionDataUrl; }`n    internal static class FacturacionElectronicaFlujoService {`n        internal static FacturacionElectronicaEvidenciasInfo ObtenerEvidenciaAprobacionEfact(int v, string c) { return null; }`n" +
    $flow.Substring($flowStart, $flow.IndexOf('        internal static bool EsProveedorPredefinido', $flowStart) - $flowStart)
$detailStart = $flow.IndexOf('        internal static string ExtraerProveedorRegistrado')
$detail = $flow.Substring($detailStart, $flow.IndexOf('        internal static bool InstitucionCorresponde', $detailStart) - $detailStart)
$normStart = $flow.IndexOf('        private static string Normalizar(')
$normEnd = $flow.IndexOf('        internal static FacturacionElectronicaEvidenciasInfo', $normStart)
if ($normEnd -gt $normStart) {
    $normalizer = $flow.Substring($normStart, $normEnd - $normStart).Replace('private static string Normalizar(', 'internal static string Normalizar(') + "`n    }`n}"
} else {
    $normalizer = $flow.Substring($normStart).Replace('private static string Normalizar(', 'internal static string Normalizar(')
}
$generated = $header + $plans + "`nnamespace AspxMvc { public partial class GTVENTAS {`n" + $total + "} }`n"
$generated += "namespace AspxMvc.GestionTributaria {`n" + $flowHeader + $detail + $normalizer
$generated = "using System.Text;`n" + $generated

$testRoot = Join-Path ([IO.Path]::GetTempPath()) ('crm_paquetes_' + [Guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $testRoot | Out-Null
try {
    $generatedPath = Join-Path $testRoot 'PlanesActuales.cs'
    [IO.File]::WriteAllText($generatedPath, $generated, [Text.UTF8Encoding]::new($true))
    $exe = Join-Path $testRoot 'PaqueteFacturacionChecks.exe'
    & 'C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe' /nologo /r:System.Web.dll "/out:$exe" $generatedPath (Join-Path $PSScriptRoot 'PaqueteFacturacionChecks.cs')
    if ($LASTEXITCODE -ne 0) { throw 'Falló la compilación de pruebas' }
    & $exe
    if ($LASTEXITCODE -ne 0) { throw 'Fallaron las pruebas de paquetes' }
} finally {
    Get-ChildItem -LiteralPath $testRoot -File | ForEach-Object { Remove-Item -LiteralPath $_.FullName }
    Remove-Item -LiteralPath $testRoot
}
