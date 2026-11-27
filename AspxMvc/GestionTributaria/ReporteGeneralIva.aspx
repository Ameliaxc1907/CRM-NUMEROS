<%@ Page Language="C#" AutoEventWireup="true" CodeBehind="ReporteGeneralIva.aspx.cs" Inherits="AspxMvc.GestionTributaria.ReporteGeneralIva" %>

<!DOCTYPE html>

<html xmlns="http://www.w3.org/1999/xhtml">
<head runat="server">
<meta http-equiv="Content-Type" content="text/html; charset=utf-8"/>
    <title></title>
    <script>(function(){try{var t=localStorage.getItem('crm-theme');if(t!=='dark'&&t!=='light'&&window.top&&window.top!==window){try{t=window.top.document.documentElement.getAttribute('data-theme');}catch(e){}}t=(t==='dark')?'dark':'light';document.documentElement.setAttribute('data-theme',t);document.documentElement.style.colorScheme=t;}catch(e){document.documentElement.setAttribute('data-theme','light');}})();</script>
    <link rel="stylesheet" href="../Content/crm-dark-theme.css?v=20261127-dark-v4" />
    <script src="../Scripts/crm-theme.js?v=20261118-v2"></script>
</head>
<body>
    <form id="form1" runat="server">
         <telerik:RadScriptManager ID="RadScriptManager1" runat="server">
            <Scripts>
                <asp:ScriptReference Assembly="Telerik.Web.UI" Name="Telerik.Web.UI.Common.Core.js" />
                <asp:ScriptReference Assembly="Telerik.Web.UI" Name="Telerik.Web.UI.Common.jQuery.js" />
                <asp:ScriptReference Assembly="Telerik.Web.UI" Name="Telerik.Web.UI.Common.jQueryInclude.js" />
            </Scripts>
        </telerik:RadScriptManager>         
        <telerik:RadTabStrip RenderMode="Lightweight" runat="server" ID="RadTabStrip1" MultiPageID="paginas" Skin="Bootstrap" CausesValidation="False">
        <Tabs>
            <telerik:RadTab Text="INGRESOS" Width="200px" Height="30px"></telerik:RadTab>
            <telerik:RadTab Text="EGRESOS" Width="200px" Height="30px"></telerik:RadTab>
            <telerik:RadTab Text="RETENCIONES" Width="200px" Height="30px"></telerik:RadTab>
            <telerik:RadTab Text="RESUMEN IVA" Width="200px" Height="30px"></telerik:RadTab>
            <telerik:RadTab Text="RENTA" Width="200px" Height="30px"></telerik:RadTab>
             <telerik:RadTab Text="RESUMEN CONSOLIDADO" Width="200px" Height="30px"></telerik:RadTab>
        </Tabs>
    </telerik:RadTabStrip>
    <telerik:RadMultiPage runat="server" ID="paginas" CssClass="innerMultiPage">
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
