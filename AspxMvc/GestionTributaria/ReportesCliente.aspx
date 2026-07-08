<%@ Page Language="C#" AutoEventWireup="true" CodeBehind="ReportesCliente.aspx.cs" Inherits="AspxMvc.GestionTributaria.ReportesCliente" %>

<!DOCTYPE html>

<html xmlns="http://www.w3.org/1999/xhtml">
<head runat="server">
<meta http-equiv="Content-Type" content="text/html; charset=utf-8"/>
    <title></title>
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
        <telerik:RadTabStrip RenderMode="Lightweight" runat="server" ID="RadTabStrip1" MultiPageID="paginas" Skin="Windows7" CausesValidation="False" SelectedIndex="5">
        <Tabs>
            <telerik:RadTab Text="INGRESOS" Width="200px" Height="30px"></telerik:RadTab>
            <telerik:RadTab Text="EGRESOS" Width="200px" Height="30px"></telerik:RadTab>
            <telerik:RadTab Text="RETENCIONES" Width="200px" Height="30px"></telerik:RadTab>
            <telerik:RadTab Text="RESUMEN IVA" Width="200px" Height="30px"></telerik:RadTab>
            <telerik:RadTab Text="RENTA" Width="200px" Height="30px"></telerik:RadTab>
             <telerik:RadTab Text="CONSOLIDADO" Width="200px" Height="30px" Selected="True"></telerik:RadTab>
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
