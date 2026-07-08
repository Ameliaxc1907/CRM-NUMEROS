<%@ Page Language="C#" AutoEventWireup="true" CodeBehind="PrincipalIva.aspx.cs" Inherits="AspxMvc.GestionTributaria.PrincipalIva" %>

<!DOCTYPE html>

<html xmlns="http://www.w3.org/1999/xhtml">
<head runat="server">
    <meta http-equiv="Content-Type" content="text/html; charset=utf-8" />
    <title></title>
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

            <telerik:RadTabStrip RenderMode="Lightweight" runat="server" ID="RadTabStrip1" MultiPageID="RadMultiPage2" Skin="Silk" SelectedIndex="1" CausesValidation="False">
                <Tabs>
                    
                    <telerik:RadTab Text="VENTAS" Width="200px" Height="30px" Selected="True" NavigateUrl="Ingresos.aspx"></telerik:RadTab>
                    <telerik:RadTab Text="COMPRAS" Width="200px" Height="30px"></telerik:RadTab>
                    <telerik:RadTab Text="DECLARACIÓN" Width="200px" Height="30px"></telerik:RadTab>
                    <telerik:RadTab Text="REPORTES" Width="200px" Height="30px"></telerik:RadTab>
                </Tabs>
            </telerik:RadTabStrip>
            <telerik:RadMultiPage runat="server" ID="RadMultiPage1" CssClass="innerMultiPage" SelectedIndex="1">
               
                <telerik:RadPageView runat="server" ID="VENTAS" Selected="true" ContentUrl="Ingresos.aspx">
                </telerik:RadPageView>
                <telerik:RadPageView runat="server" ID="COMPRAS" ContentUrl="Compras.aspx">
                </telerik:RadPageView>
                <telerik:RadPageView runat="server" ID="DECLARACION" ContentUrl="DeclaracionIva.aspx">
                </telerik:RadPageView>
                <telerik:RadPageView runat="server" ID="REPORTES">
                </telerik:RadPageView>
            </telerik:RadMultiPage>
        </div>
    </form>
</body>
</html>
