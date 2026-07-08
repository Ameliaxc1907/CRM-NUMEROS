<%@ Page Title="" Language="C#" MasterPageFile="~/Site1.Master" AutoEventWireup="true" CodeBehind="Reportes.aspx.cs" Inherits="AspxMvc.GestionTributaria.Reportes" %>
<asp:Content ID="Content1" ContentPlaceHolderID="head" runat="server">
</asp:Content>
<asp:Content ID="Content2" ContentPlaceHolderID="MainContent" runat="server">
      <telerik:RadTabStrip RenderMode="Lightweight" runat="server" ID="RadTabStrip1" MultiPageID="paginas" Skin="Silk" SelectedIndex="0" CausesValidation="False">
        <Tabs>
            <telerik:RadTab Text="INGRESOS" Width="200px" Height="30px" Selected="True"></telerik:RadTab>
            <telerik:RadTab Text="EGRESOS" Width="200px" Height="30px"></telerik:RadTab>
            <telerik:RadTab Text="RETENCIONES" Width="200px" Height="30px"></telerik:RadTab>
            <telerik:RadTab Text="IVA" Width="200px" Height="30px"></telerik:RadTab>
            <telerik:RadTab Text="RENTA" Width="200px" Height="30px"></telerik:RadTab>
        </Tabs>
    </telerik:RadTabStrip>
    <telerik:RadMultiPage runat="server" ID="paginas" CssClass="innerMultiPage" SelectedIndex="0">
        <telerik:RadPageView ID="ingresos" runat="server" Style="display: block; height: 100vh;" Selected="true" ContentUrl="GTReporteIngresos.aspx">
            </telerik:RadPageView>
         <telerik:RadPageView ID="egresos" runat="server" Style="display: block; height: 100vh;" ContentUrl="GTReporteEgresos.aspx">
            </telerik:RadPageView>
         <telerik:RadPageView ID="retenciones" runat="server" Style="display: block; height: 100vh;" ContentUrl="GTReporteRetencion.aspx">
            </telerik:RadPageView>
        </telerik:RadMultiPage>
</asp:Content>
