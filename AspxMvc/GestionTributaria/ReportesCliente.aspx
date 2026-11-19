<%@ Page Language="C#" AutoEventWireup="true" CodeBehind="ReportesCliente.aspx.cs" Inherits="AspxMvc.GestionTributaria.ReportesCliente" %>

<!DOCTYPE html>

<html xmlns="http://www.w3.org/1999/xhtml">
<head runat="server">
<meta http-equiv="Content-Type" content="text/html; charset=utf-8"/>
    <title>Reportes | Declaración de IVA</title>
    <link rel="stylesheet" href="../Content/flujo-analisis.css?v=20260820-3" />
    <script>(function(){try{var t=localStorage.getItem('crm-theme');if(t!=='dark'&&t!=='light'&&window.top&&window.top!==window){try{t=window.top.document.documentElement.getAttribute('data-theme');}catch(e){}}t=(t==='dark')?'dark':'light';document.documentElement.setAttribute('data-theme',t);document.documentElement.style.colorScheme=t;}catch(e){document.documentElement.setAttribute('data-theme','light');}})();</script>
    <link rel="stylesheet" href="../Content/crm-dark-theme.css?v=20261119-darkfix" />
    <script src="../Scripts/crm-theme.js?v=20261118-v2"></script>
</head>
<body class="flow-report-page">
    <form id="form1" runat="server">
        <div class="flow-stage-header">
            <span class="flow-stage-icon" aria-hidden="true"><svg viewBox="0 0 24 24"><path d="M5 20V10M12 20V4M19 20v-7"/><path d="M3 20h18"/></svg></span>
            <div class="flow-stage-copy">
                <h1>Reportes de la declaración</h1>
                <p>Consulte resultados por categoría y genere los respaldos necesarios para el cliente.</p>
            </div>
            <span class="flow-stage-badge">Consulta y exportación</span>
        </div>
         <telerik:RadScriptManager ID="RadScriptManager1" runat="server">
            <Scripts>
                <asp:ScriptReference Assembly="Telerik.Web.UI" Name="Telerik.Web.UI.Common.Core.js" />
                <asp:ScriptReference Assembly="Telerik.Web.UI" Name="Telerik.Web.UI.Common.jQuery.js" />
                <asp:ScriptReference Assembly="Telerik.Web.UI" Name="Telerik.Web.UI.Common.jQueryInclude.js" />
            </Scripts>
        </telerik:RadScriptManager>         
        <telerik:RadTabStrip RenderMode="Lightweight" runat="server" ID="RadTabStrip1" MultiPageID="paginas" Skin="Bootstrap" CausesValidation="False" SelectedIndex="5" CssClass="flow-report-tabs">
        <Tabs>
            <telerik:RadTab Text="Ventas"></telerik:RadTab>
            <telerik:RadTab Text="Compras"></telerik:RadTab>
            <telerik:RadTab Text="Retenciones"></telerik:RadTab>
            <telerik:RadTab Text="Resumen IVA"></telerik:RadTab>
            <telerik:RadTab Text="Renta"></telerik:RadTab>
             <telerik:RadTab Text="Consolidado" Selected="True"></telerik:RadTab>
        </Tabs>
    </telerik:RadTabStrip>
    <telerik:RadMultiPage runat="server" ID="paginas" CssClass="innerMultiPage" SelectedIndex="5">
        <telerik:RadPageView ID="ingresos" runat="server" Style="display: block; height: 100vh;" ContentUrl="GTReporteIngresos.aspx?tipo=cliente">
            </telerik:RadPageView>
         <telerik:RadPageView ID="egresos" runat="server" Style="display: block; height: 100vh;" ContentUrl="GTReporteEgresos.aspx?tipo=cliente">
            </telerik:RadPageView>
         <telerik:RadPageView ID="retenciones" runat="server" Style="display: block; height: 100vh;" ContentUrl="GTReporteRetencion.aspx?tipo=cliente">
            </telerik:RadPageView>
          <telerik:RadPageView ID="iva" runat="server" Style="display: block; height: 100vh;" ContentUrl="GTReporteIva.aspx?tipo=cliente">
            </telerik:RadPageView>
        <telerik:RadPageView ID="renta" runat="server" Style="display: block; height: 100vh;" ContentUrl="GTReporteRenta.aspx?tipo=cliente">
            </telerik:RadPageView>
             <telerik:RadPageView ID="consolidado" runat="server" Style="display: block; height: 100vh;" ContentUrl="gtRepConsolidadoIva.aspx?tipo=cliente">
            </telerik:RadPageView>
        </telerik:RadMultiPage>
    </form>
</body>
</html>
