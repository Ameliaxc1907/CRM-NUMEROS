param([string[]]$IdentificacionesReales = @())
$ErrorActionPreference = 'Stop'
$consultaRoot = Split-Path $PSScriptRoot -Parent
$consultaTemp = Join-Path ([IO.Path]::GetTempPath()) ('crm_identificacion_' + [Guid]::NewGuid().ToString('N'))
[void][IO.Directory]::CreateDirectory($consultaTemp)
try {
    Copy-Item -LiteralPath (Join-Path $consultaRoot 'bin/Newtonsoft.Json.dll') -Destination $consultaTemp
    if ($IdentificacionesReales.Count) {
        Copy-Item -LiteralPath (Join-Path $consultaRoot 'appSettings.local.config') -Destination $consultaTemp
    }
    $consultaExe = Join-Path $consultaTemp 'ConsultaIdentificacionChecks.exe'
    [IO.File]::WriteAllText(($consultaExe + '.config'), '<configuration><appSettings file="appSettings.local.config" /></configuration>')
    & 'C:/Windows/Microsoft.NET/Framework64/v4.0.30319/csc.exe' /nologo /r:System.Web.dll /r:System.Net.Http.dll /r:System.Configuration.dll ("/r:" + (Join-Path $consultaTemp 'Newtonsoft.Json.dll')) ("/out:" + $consultaExe) (Join-Path $consultaRoot 'GestionTributaria/ConsultaIdentificacion.ashx.cs') (Join-Path $PSScriptRoot 'ConsultaIdentificacionChecks.cs')
    if ($LASTEXITCODE -ne 0) { throw 'No compiló la prueba de consulta de identificación.' }
    & $consultaExe @IdentificacionesReales
    if ($LASTEXITCODE -ne 0) { throw 'Falló la prueba de consulta de identificación.' }
} finally {
    $consultaResolved = [IO.Path]::GetFullPath($consultaTemp)
    if ($consultaResolved.StartsWith([IO.Path]::GetFullPath([IO.Path]::GetTempPath()), [StringComparison]::OrdinalIgnoreCase) -and [IO.Path]::GetFileName($consultaResolved).StartsWith('crm_identificacion_')) {
        Remove-Item -LiteralPath $consultaResolved -Recurse -Force
    }
}
