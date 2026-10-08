$ErrorActionPreference='Stop'
$projectRoot=Split-Path -Parent $PSScriptRoot
$cfg=[xml][IO.File]::ReadAllText((Join-Path $projectRoot 'Web.config'))
$sqlEntry=$cfg.configuration.connectionStrings.add | Where-Object name -eq 'DB_9AE444_facturacionAvConnectionString'
$builder=[System.Data.SqlClient.SqlConnectionStringBuilder]::new([string]$sqlEntry.connectionString)
if($builder.DataSource -ne 'localhost' -or $builder.InitialCatalog -ne 'db_aab800_numerosacesores'){throw 'Solo se permite la base local autorizada'}
& 'C:\Program Files (x86)\Microsoft Visual Studio\2019\Community\MSBuild\Current\Bin\MSBuild.exe' (Join-Path $projectRoot 'AspxMvc.csproj') /t:Build /p:Configuration=Debug /v:quiet /nologo /clp:ErrorsOnly
if($LASTEXITCODE -ne 0){throw 'Falló la compilación del proyecto'}
$testRoot=Join-Path ([IO.Path]::GetTempPath()) ('crm_iva_local_'+[Guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $testRoot | Out-Null
try {
    foreach($library in (Get-ChildItem -LiteralPath (Join-Path $projectRoot 'bin') -Filter '*.dll')) {
        Copy-Item -LiteralPath $library.FullName -Destination (Join-Path $testRoot $library.Name)
    }
    $exe=Join-Path $testRoot 'IvaTerceraEdadLocalChecks.exe'
    & 'C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe' /nologo /r:System.Configuration.dll /r:System.Data.dll /r:System.Data.Entity.dll "/out:$exe" (Join-Path $PSScriptRoot 'IvaTerceraEdadLocalChecks.cs')
    if($LASTEXITCODE -ne 0){throw 'Falló la compilación de pruebas'}
    $testCfg=[xml]'<configuration><connectionStrings /></configuration>'
    foreach($entry in $cfg.configuration.connectionStrings.add | Where-Object name -in @('DB_9AE444_facturacionAvConnectionString','DB_9AE444_facturacionAvEntities')) {
        [void]$testCfg.SelectSingleNode('/configuration/connectionStrings').AppendChild($testCfg.ImportNode($entry,$true))
    }
    $testCfg.Save($exe+'.config')
    & $exe (Join-Path $testRoot 'AspxMvc.dll')
    if($LASTEXITCODE -ne 0){throw 'Fallaron las comprobaciones locales'}
} finally {
    Get-ChildItem -LiteralPath $testRoot -File | ForEach-Object { Remove-Item -LiteralPath $_.FullName }
    Remove-Item -LiteralPath $testRoot
}
