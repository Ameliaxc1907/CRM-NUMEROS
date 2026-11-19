<%@ Page Language="C#" AutoEventWireup="true" CodeBehind="PrincipalIva.aspx.cs" Inherits="AspxMvc.GestionTributaria.PrincipalIva" %>

<!DOCTYPE html>

<html xmlns="http://www.w3.org/1999/xhtml">
<head runat="server">
    <meta http-equiv="Content-Type" content="text/html; charset=utf-8" />
    <title>Gestión Tributaria y Contable | CRM</title>
    <script>(function(){try{var t=localStorage.getItem('crm-theme');if(t!=='dark'&&t!=='light'&&window.top&&window.top!==window){try{t=window.top.document.documentElement.getAttribute('data-theme');}catch(e){}}t=(t==='dark')?'dark':'light';document.documentElement.setAttribute('data-theme',t);document.documentElement.style.colorScheme=t;}catch(e){document.documentElement.setAttribute('data-theme','light');}})();</script>
    <link rel="stylesheet" href="../Content/crm-dark-theme.css?v=20261119-darkfix" />
    <script src="../Scripts/crm-theme.js?v=20261118-v2"></script>
</head>
<body>
    <form id="form1" runat="server">
        <div>
            <telerik:RadScriptManager ID="RadScriptManager1" runat="server">
                <Scripts>
                    <asp:ScriptReference Assembly="Telerik.Web.UI" Name="Telerik.Web.UI.Common.Core.js" />
                    <asp:ScriptReference Assembly="Telerik.Web.UI" Name="Telerik.Web.UI.Common.jQuery.js" />
                    <asp:ScriptReference Assembly="Telerik.Web.UI" Name="Telerik.Web.UI.Common.jQueryInclude.js" />
                </Scripts>
            </telerik:RadScriptManager>

            <telerik:RadTabStrip RenderMode="Lightweight" runat="server" ID="RadTabStrip1" MultiPageID="RadMultiPage1" Skin="Silk" SelectedIndex="0" CausesValidation="False">
                <Tabs>
                    <telerik:RadTab Text="VENTAS" Width="160px" Height="30px" Selected="True"></telerik:RadTab>
                    <telerik:RadTab Text="COMPRAS" Width="160px" Height="30px"></telerik:RadTab>
                    <telerik:RadTab Text="DECLARACIÓN" Width="160px" Height="30px"></telerik:RadTab>
                    <telerik:RadTab Text="ASIENTOS CONTABLES" Width="180px" Height="30px"></telerik:RadTab>
                    <telerik:RadTab Text="CONFIG. ASIENTOS" Width="170px" Height="30px"></telerik:RadTab>
                    <telerik:RadTab Text="ESTADOS FINANCIEROS" Width="180px" Height="30px"></telerik:RadTab>
                </Tabs>
            </telerik:RadTabStrip>
            <telerik:RadMultiPage runat="server" ID="RadMultiPage1" CssClass="innerMultiPage" SelectedIndex="0">
                <telerik:RadPageView runat="server" ID="VENTAS" Selected="true" ContentUrl="Ingresos.aspx">
                </telerik:RadPageView>
                <telerik:RadPageView runat="server" ID="COMPRAS" ContentUrl="Compras.aspx">
                </telerik:RadPageView>
                <telerik:RadPageView runat="server" ID="DECLARACION" ContentUrl="DeclaracionIva.aspx">
                </telerik:RadPageView>
                <telerik:RadPageView runat="server" ID="ASIENTOS" ContentUrl="AsientosContables.aspx">
                </telerik:RadPageView>
                <telerik:RadPageView runat="server" ID="CONFIG_ASIENTOS" ContentUrl="ConfiguracionAsientos.aspx">
                </telerik:RadPageView>
                <telerik:RadPageView runat="server" ID="ESTADOS_FINANCIEROS" ContentUrl="ReportesContables.aspx">
                </telerik:RadPageView>
            </telerik:RadMultiPage>
        </div>
    </form>
</body>
</html>
