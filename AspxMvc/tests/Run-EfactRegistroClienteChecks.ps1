param([switch]$CompileMarkup)
$ErrorActionPreference = 'Stop'
$efactRoot = Split-Path $PSScriptRoot -Parent
$efactTemp = Join-Path ([IO.Path]::GetTempPath()) ('crm_efact_checks_' + [Guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $efactTemp | Out-Null
try {
    $efactExe = Join-Path $efactTemp 'EfactRegistroClienteChecks.exe'
    Copy-Item -LiteralPath (Join-Path $efactRoot 'bin/Newtonsoft.Json.dll') -Destination $efactTemp
    $efactSources = @(
        (Join-Path $efactRoot 'GestionTributaria/Cliente360ActividadService.cs'),
        (Join-Path $PSScriptRoot 'EfactRegistroClienteChecks.cs'),
        (Join-Path $efactRoot 'Clases/EfactRegistroResultado.cs'),
        (Join-Path $efactRoot 'Clases/EfactRegistroCoordinador.cs'),
        (Join-Path $efactRoot 'Clases/EfactVinculoRepositorio.cs')
    )
    & 'C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe' /nologo /r:System.Web.dll /r:System.Data.dll /r:System.Net.Http.dll /r:System.Configuration.dll ("/r:" + (Join-Path $efactTemp 'Newtonsoft.Json.dll')) ("/out:" + $efactExe) $efactSources
    if ($LASTEXITCODE -ne 0) { throw 'Falló la compilación de pruebas Efact.' }
    [IO.File]::WriteAllText("$efactExe.config", '<configuration><appSettings><add key="EfactIntegracionHabilitada" value="true"/></appSettings></configuration>')
    & $efactExe (Join-Path $efactRoot 'bin/AspxMvc.dll')
    if ($LASTEXITCODE -ne 0) { throw 'Fallaron las pruebas Efact.' }
    if ($CompileMarkup) {
        $efactSite = Join-Path $efactTemp 'site'
        [void][IO.Directory]::CreateDirectory((Join-Path $efactSite 'bin'))
        [void][IO.Directory]::CreateDirectory((Join-Path $efactSite 'Mantenimientos'))
        Get-ChildItem -LiteralPath (Join-Path $efactRoot 'bin') -Filter *.dll | ForEach-Object { Copy-Item -LiteralPath $_.FullName -Destination (Join-Path $efactSite 'bin') }
        [IO.File]::WriteAllText((Join-Path $efactSite 'Site1.Master'), '<%@ Master Language="C#" %><html><head runat="server"><asp:ContentPlaceHolder ID="head" runat="server" /></head><body><form runat="server"><asp:ScriptManager runat="server" /><asp:ContentPlaceHolder ID="MainContent" runat="server" /></form></body></html>')
        [IO.File]::WriteAllText((Join-Path $efactSite 'Web.config'), '<configuration><appSettings><add key="owin:AutomaticAppStartup" value="false"/></appSettings><system.web><compilation debug="true" targetFramework="4.7.2"/><httpRuntime targetFramework="4.7.2"/><pages><controls><add tagPrefix="telerik" namespace="Telerik.Web.UI" assembly="Telerik.Web.UI"/></controls></pages></system.web></configuration>')
        Copy-Item -LiteralPath (Join-Path $efactRoot 'Mantenimientos/Clientes.aspx') -Destination (Join-Path $efactSite 'Mantenimientos/Clientes.aspx')
        [void][IO.Directory]::CreateDirectory((Join-Path $efactSite 'GestionTributaria'))
        [void][IO.Directory]::CreateDirectory((Join-Path $efactSite 'Controls'))
        foreach($page in @('GTVENTAS.aspx','FacturacionElectronica.aspx','firmaelectronica.aspx','HistorialCliente.ascx','DatosAccesoEfact.ascx','VentaElectronicaDatos.ascx')) {
            Copy-Item -LiteralPath (Join-Path $efactRoot ('GestionTributaria/'+$page)) -Destination (Join-Path $efactSite ('GestionTributaria/'+$page))
        }
        foreach ($control in @('PeriodicidadServicioInfo.ascx','EfactIntegracionPanel.ascx','FirmaElectronicaVentaPanel.ascx')) {
            Copy-Item -LiteralPath (Join-Path $efactRoot ('Controls/' + $control)) -Destination (Join-Path $efactSite 'Controls')
        }
        $probe = @'
<%@ Page Language="C#" %>
<%@ Register Src="~/GestionTributaria/VentaElectronicaDatos.ascx" TagPrefix="crm" TagName="Datos" %>
<%@ Register Src="~/GestionTributaria/DatosAccesoEfact.ascx" TagPrefix="crm" TagName="Acceso" %>
<%@ Register Src="~/GestionTributaria/HistorialCliente.ascx" TagPrefix="crm" TagName="Historial" %>
<script runat="server">
protected void Page_Load(object sender, EventArgs e) {
    historial.RegistrarApertura(abrirHistorial);
    bool paquete = Request.QueryString["modo"] != "facturacion";
    datos.Configurar(paquete, new DateTime(2026,9,1), "Asesor de prueba", "Cliente de prueba", "Efact");
    if (Request.QueryString["modo"] == "consulta") datos.SoloConsulta();
    if (Request.QueryString["modo"] == "editar") { datos.SoloConsulta(); datos.SoloConsulta(false); }
    if (Request.QueryString["modo"] == "descarga") ((System.Web.UI.WebControls.Button)datos.FindControl("descargar")).Visible = true;
    contenedor.Visible = Request.QueryString["modo"] != "oculto";
    if ((Request.QueryString["modo"] ?? "").StartsWith("historial")) {
        ((System.Web.UI.WebControls.Panel)historial.FindControl("pnlHistorial")).Visible = true;
        ((System.Web.UI.WebControls.HiddenField)historial.FindControl("hfHistorialAbierto")).Value = Request.QueryString["modo"] == "historial" ? "1" : "0";
    }
}
protected void PdfActualizado(object sender, EventArgs e) {
    resultadoPdf.Text = HttpUtility.HtmlEncode(datos.Exportar(true));
}
</script>
<html><body><form runat="server"><asp:ScriptManager runat="server" /><asp:Button ID="abrirHistorial" runat="server" Text="Historial" /><asp:Panel ID="contenedor" runat="server" Visible="false"><crm:Datos ID="datos" runat="server" OnArchivoActualizado="PdfActualizado" /><crm:Acceso ID="acceso" runat="server" /></asp:Panel><asp:Label ID="resultadoPdf" runat="server" /><crm:Historial ID="historial" runat="server" /></form></body></html>
'@
        [IO.File]::WriteAllText((Join-Path $efactSite 'ElectronicosProbe.aspx'), $probe)
        $efactDiagnostics = & 'C:\Windows\Microsoft.NET\Framework64\v4.0.30319\aspnet_compiler.exe' -nologo -v /crm_efact_checks -p $efactSite 2>&1
        if ($LASTEXITCODE -ne 0) { throw ('Falló la compilación de pantallas: '+($efactDiagnostics -join "`n")) }
        Write-Output 'Clientes, Nueva venta, Facturación, Firma y sus controles compilados sin conectar a la BD.'
        $markupExe = Join-Path $efactSite 'bin/ServiciosElectronicosMarkupChecks.exe'
        & 'C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe' /nologo /r:System.Web.dll ("/out:" + $markupExe) (Join-Path $PSScriptRoot 'ServiciosElectronicosMarkupChecks.cs')
        if ($LASTEXITCODE -ne 0) { throw 'Falló la compilación de pruebas de renderizado.' }
        & $markupExe $efactSite
        if ($LASTEXITCODE -ne 0) { throw 'Falló el renderizado real de los controles de servicios electrónicos.' }
    }
} finally {
    $efactResolved = [IO.Path]::GetFullPath($efactTemp)
    if ($efactResolved.StartsWith([IO.Path]::GetFullPath([IO.Path]::GetTempPath()), [StringComparison]::OrdinalIgnoreCase) -and [IO.Path]::GetFileName($efactResolved).StartsWith('crm_efact_checks_')) {
        Remove-Item -LiteralPath $efactResolved -Recurse -Force
    }
}
