<%@ Page Title="" Language="C#" MasterPageFile="~/Site1.Master" AutoEventWireup="true" CodeBehind="ComprasAnticipos.aspx.cs" Inherits="AspxMvc.Compras.ComprasAnticipos" %>
<asp:Content ID="Content1" ContentPlaceHolderID="head" runat="server">
</asp:Content>
<asp:Content ID="Content2" ContentPlaceHolderID="MainContent" runat="server">
        <telerik:RadAjaxLoadingPanel ID="RadAjaxLoadingPanel1" runat="server" Skin="Default"></telerik:RadAjaxLoadingPanel>
    <telerik:RadAjaxPanel ID="RadAjaxPanel1" runat="server" Width="100%" LoadingPanelID="RadAjaxLoadingPanel1">

        <table style="width: 100%">

            <tr>
                <td>
                    <telerik:RadMenu ID="RadMenu1" runat="server" Skin="Black" Width="100%">
                    </telerik:RadMenu>

                </td>
            </tr>
        </table>

        <table style="width: 100%">
            <tr>
                <td class="titulos">ADMINISTRACIÓN ANTICIPOS</td>
            </tr>
        </table>

        <table style="width: 100%">
            <tr>
                <td style="width: 20%"><b>Seleccione cliente:</b></td>
                <td style="width: 65%">
                    <telerik:RadAutoCompleteBox ID="txtNombreC" runat="server" Culture="es-ES" DataSourceID="SqlDataSource1" DataTextField="nombreRazonSocial" DataValueField="codCliente" EmptyMessage="Seleccione Cliente" OnDataSourceSelect="txtNombreC_DataSourceSelect1" OnEntryAdded="txtNombreC_EntryAdded1" Width="90%">
                    </telerik:RadAutoCompleteBox>
                    <asp:SqlDataSource ID="SqlDataSource1" runat="server" ConnectionString="<%$ ConnectionStrings:DB_9AE444_facturacionAvConnectionString %>" SelectCommand="SELECT [codCliente], [nombreRazonSocial] FROM [CLIENTES]"></asp:SqlDataSource>
                </td>
                <td style="width: 5%; text-align: center">Ruc:</td>
                <td style="width: 10%">
                    <asp:Label ID="lblRuc" runat="server"></asp:Label>
                    <asp:Label ID="lblNumFacturas" runat="server" Visible="False"></asp:Label>
                </td>
            </tr>
        </table>
        <table style="width: 100%; border-collapse: separate; border-spacing: 5px 5px">
            <tr>
                <td class="titulos">SERVICIOS</td>
                <td class="titulos">PAGOS</td>
            </tr>
            <tr>
                <td style="text-align: center; vertical-align: top">
                    <telerik:RadGrid ID="rdgFacturas" runat="server" AllowSorting="True">
                        <GroupingSettings CollapseAllTooltip="Collapse all groups" />
                        <ClientSettings>
                            <Selecting AllowRowSelect="True" EnableDragToSelectRows="true" UseClientSelectColumnOnly="true" />
                        </ClientSettings>
                        <MasterTableView AutoGenerateColumns="False">
                            <Columns>
                                <telerik:GridButtonColumn Text="Select" CommandName="Select" ButtonType="LinkButton">
                                </telerik:GridButtonColumn>
                                <telerik:GridClientSelectColumn UniqueName="chkSeleccion" Display="false"></telerik:GridClientSelectColumn>
                                <telerik:GridBoundColumn DataField="Proceso" FilterControlAltText="Filter Proceso column" HeaderText="Proceso" SortExpression="Proceso" UniqueName="Proceso">
                                </telerik:GridBoundColumn>
                                <telerik:GridBoundColumn DataField="Codigo" FilterControlAltText="Filter Codigo column" HeaderText="Código" SortExpression="Codigo" UniqueName="Codigo">
                                </telerik:GridBoundColumn>
                                <telerik:GridBoundColumn DataField="Fecha" FilterControlAltText="Filter Fecha column" HeaderText="Fecha venta" SortExpression="Fecha" UniqueName="Fecha">
                                </telerik:GridBoundColumn>
                                <telerik:GridBoundColumn DataField="Servicio" FilterControlAltText="Filter Servicio column" HeaderText="Servicio" SortExpression="Servicio" UniqueName="Servicio">
                                </telerik:GridBoundColumn>
                                <telerik:GridBoundColumn DataField="Detalle" FilterControlAltText="Filter Detalle column" HeaderText="Detalle" SortExpression="Detalle" UniqueName="Detalle">
                                </telerik:GridBoundColumn>
                                <telerik:GridBoundColumn DataField="Valor" FilterControlAltText="Filter Valor column" HeaderText="Valor" SortExpression="Valor" UniqueName="Valor">
                                </telerik:GridBoundColumn>
                                <telerik:GridBoundColumn DataField="Pagos" FilterControlAltText="Filter Pagos column" HeaderText="Pagos Realizados" SortExpression="Pagos" UniqueName="Pagos">
                                </telerik:GridBoundColumn>
                                <telerik:GridBoundColumn DataField="Saldo" FilterControlAltText="Filter Saldo column" HeaderText="Saldo" SortExpression="Saldo" UniqueName="Saldo">
                                </telerik:GridBoundColumn>
                            </Columns>
                        </MasterTableView>
                    </telerik:RadGrid>
                </td>
                <td style="text-align: center; vertical-align: top">
                    <telerik:RadGrid runat="server" ID="rdgAnticipos" AllowMultiRowSelection="True" OnSelectedIndexChanged="rdgAnticipos_SelectedIndexChanged">
                        <GroupingSettings CollapseAllTooltip="Collapse all groups" />
                        <ClientSettings>
                            <Selecting AllowRowSelect="True" EnableDragToSelectRows="true" UseClientSelectColumnOnly="true" />
                        </ClientSettings>
                        <MasterTableView AutoGenerateColumns="False">
                            <Columns>
                                <%-- <telerik:GridButtonColumn Text="Select" CommandName="Select" ButtonType="LinkButton">
                                        </telerik:GridButtonColumn>
                                        <telerik:GridButtonColumn Text="Deselect" CommandName="Deselect" ButtonType="LinkButton">
                                        </telerik:GridButtonColumn>
                                        <telerik:GridClientSelectColumn UniqueName="chkSeleccion" Display="false"></telerik:GridClientSelectColumn>--%>
                              <telerik:GridBoundColumn DataField="sec" Display="false" FilterControlAltText="Filter sec column" HeaderText="sec" ReadOnly="True" SortExpression="sec" UniqueName="sec">
                            </telerik:GridBoundColumn>
                            <telerik:GridBoundColumn DataField="Valor" FilterControlAltText="Filter IdServCli column" HeaderText="IdServCli" ReadOnly="True" SortExpression="IdServCli" UniqueName="IdServCli">
                            </telerik:GridBoundColumn>
                            <telerik:GridBoundColumn DataField="codigo" FilterControlAltText="Filter codigo column" HeaderText="codigo" ReadOnly="True" SortExpression="codigo" UniqueName="codigo">
                            </telerik:GridBoundColumn>
                            <telerik:GridBoundColumn DataField="Nombre" FilterControlAltText="Filter Nombre column" HeaderText="Nombre" SortExpression="Nombre" UniqueName="Nombre">
                            </telerik:GridBoundColumn>
                            <telerik:GridBoundColumn DataField="origen" FilterControlAltText="Filter origen column" HeaderText="Origen" SortExpression="origen" UniqueName="origen">
                            </telerik:GridBoundColumn>
                            <telerik:GridBoundColumn DataField="numComprobante" FilterControlAltText="Filter numComprobante column" HeaderText="Nº Comprobante" SortExpression="numComprobante" UniqueName="numComprobante">
                            </telerik:GridBoundColumn>
                            <telerik:GridBoundColumn DataField="Tipo" FilterControlAltText="Filter Tipo column" HeaderText="Tipo" SortExpression="Tipo" UniqueName="Tipo">
                            </telerik:GridBoundColumn>
                            <telerik:GridBoundColumn DataField="Fecha" FilterControlAltText="Filter Fecha column" HeaderText="Fecha" SortExpression="Fecha" UniqueName="Fecha">
                            </telerik:GridBoundColumn>
                            <telerik:GridButtonColumn ButtonType="ImageButton" CommandName="Editar" ImageUrl="~/imagenes/editar.png" Text="Editar" UniqueName="Editar">
                            </telerik:GridButtonColumn>
                            <telerik:GridButtonColumn ButtonType="ImageButton" CommandName="Eliminar" ConfirmText="Está seguro de eiminar el registro=?" ImageUrl="~/imagenes/delete.png" Text="Eliminar" UniqueName="Eliminar">
                            </telerik:GridButtonColumn>
                                <telerik:GridTemplateColumn HeaderText="Valor a cruzar">
                                    <ItemTemplate>
                                        <asp:TextBox ID="txtAbono" runat="server" ToolTip='<%#((GridDataItem)Container).ItemIndex  %>' Width="90px" ForeColor="black" AutoPostBack="True" OnTextChanged="txtAbono_TextChanged"></asp:TextBox>
                                    </ItemTemplate>
                                </telerik:GridTemplateColumn>
                                <telerik:GridBoundColumn DataField="Saldo" FilterControlAltText="Filter Saldo column" HeaderText="Saldo" SortExpression="Saldo" UniqueName="Saldo">
                                </telerik:GridBoundColumn>
                            </Columns>
                        </MasterTableView>
                    </telerik:RadGrid>
                    <div style="height: 10px"></div>
                    <table style="width: 100%">
                        <tr>
                            <td style="width: 15%"><b>N° Factura:</b></td>
                            <td>
                                <asp:Label ID="lblIdFactura" runat="server" Visible="False"></asp:Label>
                                <asp:Label ID="lblNumFactura" runat="server"></asp:Label>
                            </td>
                            <td style="width: 10%"><b>Valor:</b></td>
                            <td>
                                <asp:Label ID="lblValorFactura" runat="server"></asp:Label></td>
                            <td style="width: 20%"><strong>Total Marcados:</strong></td>
                            <td>
                                <asp:Label ID="lblTotalMarcados" runat="server"></asp:Label>
                            </td>
                            <td style="width: 15%"><strong>Total Saldo:</strong></td>
                            <td>
                                <asp:Label ID="lblTotalSaldo" runat="server"></asp:Label>
                            </td>
                        </tr>
                        <tr>
                            <td style="text-align: center" colspan="8">
                                <asp:Button ID="btnGrabar" runat="server" Text="Grabar" />
                            </td>
                        </tr>
                    </table>
                </td>
            </tr>
        </table>
    </telerik:RadAjaxPanel>
</asp:Content>
