<%@ Page Title="" Language="C#" MasterPageFile="~/Site1.Master" AutoEventWireup="true" CodeBehind="PrincipalDecIva.aspx.cs" Inherits="AspxMvc.GestionTributaria.PrincipalDecIva" %>
<asp:Content ID="Content1" ContentPlaceHolderID="head" runat="server">
</asp:Content>
<asp:Content ID="Content2" ContentPlaceHolderID="MainContent" runat="server">
      <telerik:RadTabStrip RenderMode="Lightweight" runat="server" ID="RadTabStrip1" MultiPageID="paginas" Skin="Silk" SelectedIndex="1" CausesValidation="False" OnTabClick="RadTabStrip1_TabClick1">
                <Tabs>
                    <telerik:RadTab Height="30px" Text="INICIO" Width="200px"></telerik:RadTab>
                    <telerik:RadTab Text="VENTAS" Width="200px" Height="30px" Selected="True" ></telerik:RadTab>
                    <telerik:RadTab Text="COMPRAS" Width="200px" Height="30px"></telerik:RadTab>
                    <telerik:RadTab Text="DECLARACIÓN" Width="200px" Height="30px"></telerik:RadTab>
                    <telerik:RadTab Text="REPORTES" Width="200px" Height="30px"></telerik:RadTab>
                </Tabs>
            </telerik:RadTabStrip>
            <telerik:RadMultiPage runat="server" ID="paginas" CssClass="innerMultiPage" SelectedIndex="1">
                 <telerik:RadPageView ID="INICIO" runat="server" style="display:block; width:100vw; height:100vh;">
                     <asp:Literal ID="ltrInicio" runat="server"></asp:Literal>
                </telerik:RadPageView>
                <telerik:RadPageView runat="server" ID="VENTAS" Selected="true" style="display:block; width:100vw; height:100vh;">
                    <asp:Literal ID="ltrVentas" runat="server"></asp:Literal>
                </telerik:RadPageView>
                <telerik:RadPageView runat="server" ID="COMPRAS" style="display:block; width:100vw; height:100vh;">
                    <asp:Literal ID="ltrCompras" runat="server"></asp:Literal>
                </telerik:RadPageView>
                <telerik:RadPageView runat="server" ID="DECLARACION" style="display:block; width:100vw; height:100vh;">
                    <asp:Literal ID="ltrDdeclaracion" runat="server"></asp:Literal>
                </telerik:RadPageView>
                <telerik:RadPageView runat="server" ID="REPORTES" style="display:block; width:100vw; height:100vh;">
                    <asp:Literal ID="ltrReportes" runat="server"></asp:Literal>
                </telerik:RadPageView>
            </telerik:RadMultiPage>
</asp:Content>
