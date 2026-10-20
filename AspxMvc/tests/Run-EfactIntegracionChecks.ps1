param([switch]$CompileMarkup)
$ErrorActionPreference = 'Stop'
$efactIntegrationRoot = Split-Path $PSScriptRoot -Parent
$efactIntegrationTemp = Join-Path ([IO.Path]::GetTempPath()) ('crm_efact_integration_' + [Guid]::NewGuid().ToString('N'))
[void][IO.Directory]::CreateDirectory($efactIntegrationTemp)
try {
    Copy-Item -LiteralPath (Join-Path $efactIntegrationRoot 'bin/Newtonsoft.Json.dll') -Destination $efactIntegrationTemp
    $efactIntegrationSources = @('GestionTributaria/Cliente360ActividadService.cs','Clases/EfactDtos.cs','Clases/EfactApiTransporte.cs','Clases/EfactOperacionRepositorio.cs','Clases/EfactDocumentosService.cs','Clases/EfactFirmaService.cs','Clases/EfactEvidenciaValidacion.cs',
        'Clases/EfactRegistroResultado.cs','Clases/EfactVinculoRepositorio.cs','Controls/EfactIntegracionPanel.ascx.cs','GestionTributaria/EfactEvidencia.ashx.cs',
        'tests/EfactIntegracionChecks.cs','tests/EfactOperacionesChecks.cs','tests/EfactDocumentosChecks.cs','tests/EfactFirmaChecks.cs') | ForEach-Object { Join-Path $efactIntegrationRoot $_ }
    $efactIntegrationExe = Join-Path $efactIntegrationTemp 'EfactIntegracionChecks.exe'
    & 'C:/Windows/Microsoft.NET/Framework64/v4.0.30319/csc.exe' /nologo /r:System.Data.dll /r:System.Net.Http.dll /r:System.Configuration.dll /r:System.Web.dll /r:System.Xml.dll /r:System.Drawing.dll ("/r:" + (Join-Path $efactIntegrationTemp 'Newtonsoft.Json.dll')) ("/out:" + $efactIntegrationExe) $efactIntegrationSources
    if ($LASTEXITCODE -ne 0) { throw 'No compiló el ejecutor de integración Efact.' }
    & $efactIntegrationExe
    if ($LASTEXITCODE -ne 0) { throw 'Fallaron las comprobaciones de integración Efact.' }
    if ($CompileMarkup) {
        $efactIntegrationSite = Join-Path $efactIntegrationTemp 'site'
        @('bin','GestionTributaria','Mantenimientos','Controls') | ForEach-Object { [void][IO.Directory]::CreateDirectory((Join-Path $efactIntegrationSite $_)) }
        Get-ChildItem -LiteralPath (Join-Path $efactIntegrationRoot 'bin') -Filter *.dll | ForEach-Object { Copy-Item -LiteralPath $_.FullName -Destination (Join-Path $efactIntegrationSite 'bin') }
        [IO.File]::WriteAllText((Join-Path $efactIntegrationSite 'Site1.Master'), '<%@ Master Language="C#" %><html><head runat="server"><asp:ContentPlaceHolder ID="head" runat="server" /></head><body><form runat="server"><asp:ScriptManager runat="server" /><asp:ContentPlaceHolder ID="MainContent" runat="server" /></form></body></html>')
        [IO.File]::WriteAllText((Join-Path $efactIntegrationSite 'Web.config'), '<configuration><system.web><compilation debug="true" targetFramework="4.7.2"/><httpRuntime targetFramework="4.7.2"/></system.web></configuration>')
        @('GestionTributaria/FacturacionElectronica.aspx','GestionTributaria/firmaelectronica.aspx','GestionTributaria/HistorialCliente.ascx','GestionTributaria/VentaElectronicaDatos.ascx','GestionTributaria/DatosAccesoEfact.ascx','GestionTributaria/EfactEvidencia.ashx','Mantenimientos/Clientes.aspx','Controls/EfactIntegracionPanel.ascx') | Where-Object { Test-Path (Join-Path $efactIntegrationRoot $_) } | ForEach-Object { Copy-Item -LiteralPath (Join-Path $efactIntegrationRoot $_) -Destination (Join-Path $efactIntegrationSite $_) }
        & 'C:/Windows/Microsoft.NET/Framework64/v4.0.30319/aspnet_compiler.exe' -nologo -v /crm_efact_integration -p $efactIntegrationSite
        if ($LASTEXITCODE -ne 0) { throw 'No compiló el markup aislado de Clientes, Facturación, Firma y panel Efact.' }
        Write-Output 'Clientes, Facturación, Firma y panel Efact compilados sin ejecutar sus procesos ni conectar a SQL.'
    }
} finally {
    $efactIntegrationResolved = [IO.Path]::GetFullPath($efactIntegrationTemp)
    if ($efactIntegrationResolved.StartsWith([IO.Path]::GetFullPath([IO.Path]::GetTempPath()), [StringComparison]::OrdinalIgnoreCase) -and [IO.Path]::GetFileName($efactIntegrationResolved).StartsWith('crm_efact_integration_')) {
        Remove-Item -LiteralPath $efactIntegrationResolved -Recurse -Force
    }
}
