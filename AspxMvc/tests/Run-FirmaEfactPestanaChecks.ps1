$ErrorActionPreference = 'Stop'
$testDir = Split-Path $PSScriptRoot -Parent
$tempDir = Join-Path ([IO.Path]::GetTempPath()) ('crm_firma_efact_tab_' + [Guid]::NewGuid().ToString('N'))
[void][IO.Directory]::CreateDirectory($tempDir)

try {
    Copy-Item -LiteralPath (Join-Path $testDir 'bin/Newtonsoft.Json.dll') -Destination $tempDir
    Copy-Item -LiteralPath (Join-Path $testDir 'bin/AspxMvc.dll') -Destination $tempDir

    $source = Join-Path $testDir 'tests/FirmaEfactPestanaChecks.cs'
    $exePath = Join-Path $tempDir 'FirmaEfactPestanaChecks.exe'

    & 'C:/Windows/Microsoft.NET/Framework64/v4.0.30319/csc.exe' /nologo /r:System.Data.dll /r:System.Net.Http.dll /r:System.Configuration.dll /r:System.Web.dll /r:System.Xml.dll /r:System.Drawing.dll ("/r:" + (Join-Path $tempDir 'Newtonsoft.Json.dll')) ("/r:" + (Join-Path $tempDir 'AspxMvc.dll')) ("/out:" + $exePath) $source
    if ($LASTEXITCODE -ne 0) { throw 'No compiló el ejecutor de pruebas de pestaña Efact.' }

    & $exePath
    if ($LASTEXITCODE -ne 0) { throw 'Fallaron las comprobaciones de pestaña Efact.' }
} finally {
    $resolved = [IO.Path]::GetFullPath($tempDir)
    if ($resolved.StartsWith([IO.Path]::GetFullPath([IO.Path]::GetTempPath()), [StringComparison]::OrdinalIgnoreCase) -and [IO.Path]::GetFileName($resolved).StartsWith('crm_firma_efact_tab_')) {
        Remove-Item -LiteralPath $resolved -Recurse -Force
    }
}
