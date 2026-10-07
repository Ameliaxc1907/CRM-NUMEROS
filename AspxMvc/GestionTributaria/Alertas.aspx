<%@ Page Title="" Language="C#" MasterPageFile="~/Site1.Master" AutoEventWireup="true" CodeBehind="Alertas.aspx.cs" Inherits="AspxMvc.GestionTributaria.Alertas" %>

<asp:Content ID="Content1" ContentPlaceHolderID="head" runat="server">
    <style type="text/css">
        .auto-style1 {
            height: 10px;
        }
    </style>
</asp:Content>
<asp:Content ID="Content2" ContentPlaceHolderID="MainContent" runat="server">
    <telerik:RadAjaxManager ID="RadAjaxManager1" runat="server">
    </telerik:RadAjaxManager>
    <telerik:RadAjaxLoadingPanel ID="RadAjaxLoadingPanel1" runat="server" Skin="Default"></telerik:RadAjaxLoadingPanel>
    <telerik:RadAjaxPanel ID="RadAjaxPanel1" runat="server" Width="100%" LoadingPanelID="RadAjaxLoadingPanel1">
        <table style="margin: 0 auto; width: 90%">
            <tr>
                <td colspan="4" class="text-center">
                    <div class="auto-style1"></div>
                    <h2>PENDIENTES</h2>
                    <hr />
                </td>
            </tr>
            <tr>
                <td>
                    <telerik:RadGrid ID="RadGrid1" runat="server" OnItemCommand="RadGrid1_ItemCommand">
                        <GroupingSettings CollapseAllTooltip="Collapse all groups" />
                        <MasterTableView DataKeyNames="sec" AutoGenerateColumns="False">
                            <Columns>
                                <telerik:GridBoundColumn DataField="sec" Display="false" FilterControlAltText="Filter sec column" HeaderText="sec" SortExpression="sec" UniqueName="sec"></telerik:GridBoundColumn>
                                <telerik:GridBoundColumn DataField="Cliente" FilterControlAltText="Filter Cliente column" HeaderText="Cliente" SortExpression="Cliente" UniqueName="Cliente"></telerik:GridBoundColumn>
                                <telerik:GridBoundColumn DataField="Servicio" FilterControlAltText="Filter Servicio column" HeaderText="Servicio" SortExpression="Servicio" UniqueName="Servicio"></telerik:GridBoundColumn>
                                <telerik:GridBoundColumn DataField="fechaEmisor" FilterControlAltText="Filter fechaEmisor column" HeaderText="FECHA ORIGEN" SortExpression="fechaEmisor" UniqueName="fechaEmisor"></telerik:GridBoundColumn>
                                <telerik:GridTemplateColumn DataField="mensajeEmisor" HeaderText="MENSAJE" SortExpression="mensajeEmisor" UniqueName="mensajeEmisor"><ItemTemplate><%# Server.HtmlEncode(AspxMvc.GestionTributaria.HistorialDevueltasService.MensajeVisible(Convert.ToString(Eval("mensajeEmisor")))) %></ItemTemplate></telerik:GridTemplateColumn>
                                <telerik:GridTemplateColumn DataField="RESPUESTA" HeaderText="RESPUESTA" SortExpression="RESPUESTA">
                                    <ItemTemplate>
                                        <asp:TextBox ID="txtRespuesta" runat="server" Width="200px" TextMode="MultiLine" Text='<%# DataBinder.Eval(Container, "DataItem.mensajeReceptor") %>'>
                                        </asp:TextBox>
                                    </ItemTemplate>
                                </telerik:GridTemplateColumn>
                                <telerik:GridTemplateColumn DataField="boton" HeaderText="" SortExpression="">
                                    <ItemTemplate>
                                        <asp:Button ID="btnReceptor" runat="server" Text="Enviar mensaje" CommandName="MensajeReceptor" />
                                    </ItemTemplate>
                                </telerik:GridTemplateColumn>
                            </Columns>
                        </MasterTableView>
                    </telerik:RadGrid>
                </td>

            </tr>
        </table>
    </telerik:RadAjaxPanel>
</asp:Content>
