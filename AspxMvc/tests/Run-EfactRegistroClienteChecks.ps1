param([switch]$CompileMarkup)
$ErrorActionPreference = 'Stop'
$efactRoot = Split-Path $PSScriptRoot -Parent
$efactTemp = Join-Path ([IO.Path]::GetTempPath()) ('crm_efact_checks_' + [Guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $efactTemp | Out-Null
try {
    $efactExe = Join-Path $efactTemp 'EfactRegistroClienteChecks.exe'
    Copy-Item -LiteralPath (Join-Path $efactRoot 'bin/Newtonsoft.Json.dll') -Destination $efactTemp
    $efactSources = @(
        (Join-Path $PSScriptRoot 'EfactRegistroClienteChecks.cs'),
        (Join-Path $efactRoot 'Clases/EfactRegistroResultado.cs'),
        (Join-Path $efactRoot 'Clases/EfactRegistroCoordinador.cs'),
        (Join-Path $efactRoot 'Clases/EfactVinculoRepositorio.cs')
    )
    & 'C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe' /nologo /r:System.Web.dll /r:System.Data.dll /r:System.Net.Http.dll /r:System.Configuration.dll ("/r:" + (Join-Path $efactTemp 'Newtonsoft.Json.dll')) ("/out:" + $efactExe) $efactSources
    if ($LASTEXITCODE -ne 0) { throw 'Falló la compilación de pruebas Efact.' }
    & $efactExe (Join-Path $efactRoot 'bin/AspxMvc.dll')
    if ($LASTEXITCODE -ne 0) { throw 'Fallaron las pruebas Efact.' }
    if ($CompileMarkup) {
        $efactSite = Join-Path $efactTemp 'site'
        [void][IO.Directory]::CreateDirectory((Join-Path $efactSite 'bin'))
        [void][IO.Directory]::CreateDirectory((Join-Path $efactSite 'Mantenimientos'))
        Get-ChildItem -LiteralPath (Join-Path $efactRoot 'bin') -Filter *.dll | ForEach-Object { Copy-Item -LiteralPath $_.FullName -Destination (Join-Path $efactSite 'bin') }
        [IO.File]::WriteAllText((Join-Path $efactSite 'Site1.Master'), '<%@ Master Language="C#" %><html><head runat="server"><asp:ContentPlaceHolder ID="head" runat="server" /></head><body><form runat="server"><asp:ScriptManager runat="server" /><asp:ContentPlaceHolder ID="MainContent" runat="server" /></form></body></html>')
        [IO.File]::WriteAllText((Join-Path $efactSite 'Web.config'), '<configuration><system.web><compilation debug="true" targetFramework="4.7.2"/><httpRuntime targetFramework="4.7.2"/></system.web></configuration>')
        Copy-Item -LiteralPath (Join-Path $efactRoot 'Mantenimientos/Clientes.aspx') -Destination (Join-Path $efactSite 'Mantenimientos/Clientes.aspx')
        & 'C:\Windows\Microsoft.NET\Framework64\v4.0.30319\aspnet_compiler.exe' -nologo -v /crm_efact_checks -p $efactSite
        if ($LASTEXITCODE -ne 0) { throw 'Falló la compilación de Clientes.aspx.' }
        Write-Output 'Clientes.aspx compilado en entorno aislado, sin ejecutar el login ni conectar a la BD.'
    }
} finally {
    $efactResolved = [IO.Path]::GetFullPath($efactTemp)
    if ($efactResolved.StartsWith([IO.Path]::GetFullPath([IO.Path]::GetTempPath()), [StringComparison]::OrdinalIgnoreCase) -and [IO.Path]::GetFileName($efactResolved).StartsWith('crm_efact_checks_')) {
        Remove-Item -LiteralPath $efactResolved -Recurse -Force
    }
}
