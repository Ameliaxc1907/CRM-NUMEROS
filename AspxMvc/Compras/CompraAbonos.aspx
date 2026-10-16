<%@ Page Title="" Language="C#" MasterPageFile="~/Site.Master" LCID="1033" AutoEventWireup="true" CodeBehind="CompraAbonos.aspx.cs" Inherits="AspxMvc.GestionTributaria.CompraAbonos" %>

<%@ Register Assembly="Telerik.Web.UI" Namespace="Telerik.Web.UI" TagPrefix="telerik" %>
<%@ Register Assembly="CrystalDecisions.Web, Version=13.0.4000.0, Culture=neutral, PublicKeyToken=692fbea5521e1304"
    Namespace="CrystalDecisions.Web" TagPrefix="CR" %>
<asp:Content ID="Content1" ContentPlaceHolderID="MainContent" runat="server">
    <telerik:RadAjaxManager ID="RadAjaxManager1" runat="server">
    </telerik:RadAjaxManager>
    <h2 style="color: #1B649B; text-align: center; width: 100%">&nbsp;ABONOS A FACTURAS COMPRAS</h2>
    <telerik:RadTabStrip RenderMode="Lightweight" runat="server" ID="RadTabStrip1" MultiPageID="RadMultiPage2" Skin="Silk" SelectedIndex="0" CausesValidation="False" OnTabClick="RadTabStrip1_TabClick">
        <Tabs>
            <telerik:RadTab Text="Abono" Width="200px" Height="30px" Selected="True"></telerik:RadTab>
            <telerik:RadTab Text="Imprimir listado" Width="200px" Height="30px"></telerik:RadTab>
            <telerik:RadTab Text="Imprimir por proveedor" Width="200px" Height="30px"></telerik:RadTab>
          
        </Tabs>
    </telerik:RadTabStrip>
    <telerik:RadAjaxLoadingPanel ID="RadAjaxLoadingPanel1" runat="server" Skin="Default" Modal="true"></telerik:RadAjaxLoadingPanel>
    <telerik:RadAjaxPanel ID="RadAjaxPanel1" runat="server" Width="100%" LoadingPanelID="RadAjaxLoadingPanel1">

        <asp:Label ID="lblSucursal" runat="server" Visible="false"></asp:Label>

        <asp:Label ID="lblIdAbono" runat="server" Visible="False"></asp:Label>

        <table class="nav-justified">
            <tbody data-filtros-auto="1">

            <tr>
                <td colspan="4" class="text-center label-info">
                    <h3 class="label label-info">CONSULTA DOCUMENTOS</h3>
                </td>
            </tr>
            <tr>
                <td>Fecha: Desde/Hasta</td>
                <td>
                    <telerik:RadDatePicker ID="txtDesde" runat="server">
                        <Calendar Culture="es-ES" EnableWeekends="True" FastNavigationNextText="&amp;lt;&amp;lt;" UseColumnHeadersAsSelectors="False" UseRowHeadersAsSelectors="False">
                        </Calendar>
                        <DateInput DateFormat="dd/MM/yyyy" DisplayDateFormat="dd/MM/yyyy" LabelWidth="40%">
                            <EmptyMessageStyle Resize="None" />
                            <ReadOnlyStyle Resize="None" />
                            <FocusedStyle Resize="None" />
                            <DisabledStyle Resize="None" />
                            <InvalidStyle Resize="None" />
                            <HoveredStyle Resize="None" />
                            <EnabledStyle Resize="None" />
                        </DateInput>
                        <DatePopupButton HoverImageUrl="" ImageUrl="" />
                    </telerik:RadDatePicker>
                    /<telerik:RadDatePicker ID="txtHasta" runat="server">
                        <Calendar Culture="es-ES" EnableWeekends="True" FastNavigationNextText="&amp;lt;&amp;lt;" UseColumnHeadersAsSelectors="False" UseRowHeadersAsSelectors="False">
                        </Calendar>
                        <DateInput DateFormat="dd/MM/yyyy" DisplayDateFormat="dd/MM/yyyy" LabelWidth="40%">
                            <EmptyMessageStyle Resize="None" />
                            <ReadOnlyStyle Resize="None" />
                            <FocusedStyle Resize="None" />
                            <DisabledStyle Resize="None" />
                            <InvalidStyle Resize="None" />
                            <HoveredStyle Resize="None" />
                            <EnabledStyle Resize="None" />
                        </DateInput>
                        <DatePopupButton HoverImageUrl="" ImageUrl="" />
                    </telerik:RadDatePicker>
                </td>
                <td>Número Factura:</td>
                <td>
                    <asp:TextBox ID="txtNumFactura" CssClass="controlPersonalizado" runat="server" Width="100px"></asp:TextBox>
                </td>
            </tr>
            <tr>
                <td>Cliente:</td>
                <td>
                    <asp:TextBox ID="txtCliente" CssClass="controlPersonalizado" runat="server" Width="300px"></asp:TextBox>
                </td>
                <td>Tipo Documento:</td>
                <td>
                    <asp:DropDownList ID="ddlTipoDocumento" runat="server">
                        <asp:ListItem Value="0">Todos</asp:ListItem>
                        <asp:ListItem Value="1">Factura</asp:ListItem>
                        <asp:ListItem Value="2">Nota de Venta</asp:ListItem>
                    </asp:DropDownList>
                </td>
            </tr>
            <tr>
                <td>Saldo/Pagadas:</td>
                <td>
                    <asp:DropDownList ID="ddlPagados" runat="server">
                        <asp:ListItem Value="0">Todos</asp:ListItem>
                        <asp:ListItem Value="1">Con saldo</asp:ListItem>
                        <asp:ListItem Value="2">Canceladas</asp:ListItem>
                    </asp:DropDownList>
                    <asp:DropDownList ID="ddlVendedor" runat="server" Visible="False">
                    </asp:DropDownList>
                </td>
                <td>Usuario:</td>
                <td>
                    <asp:DropDownList ID="ddlUsuario" runat="server">
                    </asp:DropDownList>
                </td>
            </tr>
            <tr>
                <td>Detalles:</td>
                <td>
                    <asp:CheckBox ID="CheckBox1" runat="server" />
                </td>
                <td>&nbsp;</td>
                <td>&nbsp;</td>
            </tr>
            <tr>
                <td colspan="4" style="text-align: center">
                    <asp:DropDownList ID="ddlEstado" runat="server" Visible="False">
                        <asp:ListItem Value="0">Todas</asp:ListItem>
                        <asp:ListItem Value="S">AUTORIZADO</asp:ListItem>
                        <asp:ListItem Value="N">NO AUTORIZADO</asp:ListItem>
                        <asp:ListItem Value="I">NO ENVIADO</asp:ListItem>
                    </asp:DropDownList>
                    <asp:Button ID="Button1" runat="server" CausesValidation="False" CssClass="btn btn-primary " OnClick="Button1_Click" Text="Consultar" data-consultar-auto="1" />
                    <CR:CrystalReportSource ID="CrystalReportSource1" runat="server">
        </CR:CrystalReportSource>
                </td>
            </tr>
            </tbody>
            <tbody>
            <tr>
                <td colspan="4" style="margin: 0 auto">
                    <asp:GridView ID="GridView1" runat="server" AllowPaging="True" AutoGenerateColumns="False" CellPadding="4" ForeColor="#333333" GridLines="None" OnPageIndexChanging="GridView1_PageIndexChanging" OnSelectedIndexChanging="GridView1_SelectedIndexChanging" Width="100%" Font-Size="Small" PageSize="5">
                        <AlternatingRowStyle BackColor="White" />
                        <Columns>
                            <asp:TemplateField HeaderText="Id">
                                <ItemTemplate>
                                    <asp:Label ID="lblGrdIdFactura" runat="server" Text='<%# Bind("codFactura") %>'></asp:Label>
                                </ItemTemplate>
                            </asp:TemplateField>
                            <asp:TemplateField HeaderText="Nombre">
                                <ItemTemplate>
                                    <asp:Label ID="lblGrdRazonSocial" runat="server" Text='<%# Bind("nombreRazonSocial") %>'></asp:Label>
                                </ItemTemplate>
                            </asp:TemplateField>
                            <asp:TemplateField HeaderText="Num. Factura">
                                <ItemTemplate>
                                    <asp:Label ID="lblGrdNumFactura" runat="server" Text='<%# Bind("numFactura") %>'></asp:Label>
                                </ItemTemplate>
                            </asp:TemplateField>
                            <asp:TemplateField HeaderText="Fecha">
                                <ItemTemplate>
                                    <asp:Label ID="lblFecha" runat="server" Text='<%# Bind("fecha") %>'></asp:Label>
                                </ItemTemplate>
                            </asp:TemplateField>
                            <asp:TemplateField HeaderText="Total Fac. - NC">
                                <ItemTemplate>
                                    <asp:Label ID="lblValorTotal" runat="server" Text='<%# Bind("valorTotal") %>'></asp:Label>
                                </ItemTemplate>
                            </asp:TemplateField>
                            <asp:TemplateField HeaderText="Abonos">
                                <ItemTemplate>
                                    <asp:Label ID="lblAbono" runat="server" Text='<%# Bind("abonos") %>'></asp:Label>
                                </ItemTemplate>
                            </asp:TemplateField>
                            <asp:TemplateField HeaderText="Retención">
                                <ItemTemplate>
                                    <asp:Label ID="lblRetencion" runat="server" Text='<%# Bind("Retencion") %>'></asp:Label>
                                </ItemTemplate>
                            </asp:TemplateField>
                            <asp:TemplateField HeaderText="Saldo">
                                <ItemTemplate>
                                    <asp:Label ID="lblSaldo" runat="server" Text='<%# Bind("saldo") %>'></asp:Label>
                                </ItemTemplate>
                            </asp:TemplateField>
                            <asp:TemplateField HeaderText="Estado" Visible="false">
                                <ItemTemplate>
                                    <asp:Label ID="lblEstado" runat="server" Text='<%# Bind("Autorizado") %>'></asp:Label>
                                </ItemTemplate>
                            </asp:TemplateField>
                            <asp:TemplateField HeaderText="Mensaje" Visible="false">
                                <ItemTemplate>
                                    <asp:Label ID="lblMensaje" runat="server" Text='<%# Bind("mensaje") %>'></asp:Label>
                                </ItemTemplate>
                            </asp:TemplateField>
                            <asp:TemplateField HeaderText="Num. Autorización SRI" Visible="false">
                                <ItemTemplate>
                                    <asp:Label ID="lblGrdAutorizaSRI" runat="server" Text='<%# Bind("numAutorización") %>'></asp:Label>
                                </ItemTemplate>
                            </asp:TemplateField>
                            <asp:TemplateField HeaderText="Fecha Autoriza SRI" Visible="false">
                                <ItemTemplate>
                                    <asp:Label ID="lblGrdFechaSRI" runat="server" Text='<%# Bind("fechaAutoSRI") %>'></asp:Label>
                                </ItemTemplate>
                            </asp:TemplateField>
                            <asp:TemplateField Visible="False">
                                <ItemTemplate>
                                    <asp:CheckBox ID="chkGrdEnvia" runat="server" />
                                </ItemTemplate>
                            </asp:TemplateField>
                            <asp:CommandField ShowSelectButton="True" />
                        </Columns>
                        <EditRowStyle BackColor="#7C6F57" />
                        <FooterStyle BackColor="#1C5E55" Font-Bold="True" ForeColor="White" />
                        <HeaderStyle BackColor="#1C5E55" Font-Bold="True" ForeColor="White" />
                        <PagerStyle BackColor="#666666" ForeColor="White" HorizontalAlign="Center" />
                        <RowStyle BackColor="#E3EAEB" />
                        <SelectedRowStyle BackColor="#C5BBAF" Font-Bold="True" ForeColor="#333333" />
                        <SortedAscendingCellStyle BackColor="#F8FAFA" />
                        <SortedAscendingHeaderStyle BackColor="#246B61" />
                        <SortedDescendingCellStyle BackColor="#D4DFE1" />
                        <SortedDescendingHeaderStyle BackColor="#15524A" />
                    </asp:GridView>
                </td>
            </tr>
            </tbody>
        </table>

        <telerik:RadMultiPage runat="server" ID="RadMultiPage2" CssClass="innerMultiPage" SelectedIndex="0">
            <telerik:RadPageView runat="server" ID="Abono" Selected="true">
                <table style="width: 100%">
                    <tr>
                        <td colspan="5" class="text-center label-info">
                            <h3 class="label label-info">INFORMACIÓN ABONOS</h3>
                        </td>
                    </tr>
                    <tr>
                        <td>Forma de pago:</td>
                        <td>
                            <telerik:RadComboBox ID="CbxFormaPago" runat="server" Culture="es-ES" DataSourceID="SqlFormasPago" DataTextField="descripcion" DataValueField="codigo" OnSelectedIndexChanged="CbxFormaPago_SelectedIndexChanged" AutoPostBack="True">
                            </telerik:RadComboBox>
                            <asp:SqlDataSource ID="SqlFormasPago" runat="server" ConnectionString="<%$ ConnectionStrings:DB_9AE444_facturacionAvConnectionString %>" SelectCommand="SELECT [codigo], [descripcion] FROM [FORMASDEPAGO] where tipocompra = 'true' and estado = 'true'"></asp:SqlDataSource>
                        </td>
                        <td colspan="2">Fecha de Pago:</td>
                        <td>
                            <telerik:RadDatePicker ID="txtFechaPago" runat="server">
                            </telerik:RadDatePicker>
                        </td>
                    </tr>
                    <tr>
                        <td>Banco:</td>
                        <td>
                            <telerik:RadComboBox ID="CbxBancos" runat="server" Culture="es-ES" DataTextField="descripcion" DataValueField="codigo">
                            </telerik:RadComboBox>
                            <asp:Button ID="Button3" runat="server" OnClick="Button3_Click" Text="Nuevo" />
                            <asp:Panel ID="Panel1" runat="server" Visible="false">
                                <table>
                                    <tr>
                                        <td>Descripción</td>
                                        <td>
                                            <asp:TextBox ID="txtBanco" runat="server" Width="210px"></asp:TextBox>
                                        </td>
                                    </tr>
                                    <tr>
                                        <td>Cuenta contable:</td>
                                        <td>
                                            <telerik:RadAutoCompleteBox ID="txtCuenta" runat="server" Culture="es-ES" DataSourceID="SqlDataSource2" DataTextField="cuenta" DataValueField="codigo" Width="100%" DropDownWidth="400px">
                                            </telerik:RadAutoCompleteBox>
                                            <asp:SqlDataSource ID="SqlDataSource2" runat="server" ConnectionString="<%$ ConnectionStrings:TFacturacionConnectionString1 %>" SelectCommand="SELECT       codigo, codigo + ' ' + cuenta as cuenta
FROM            CONTPLANCUENTAS
WHERE       (RIGHT(codigo, 1) &lt;&gt; '.')"></asp:SqlDataSource>
                                        </td>
                                    </tr>
                                    <tr>
                                        <td colspan="2" style="text-align: center">
                                            <asp:Button ID="Button2" runat="server" OnClick="Button2_Click" Text="Agregar Banco" />
                                            <asp:Button ID="Button4" runat="server" OnClick="Button4_Click" Text="×" CssClass="app-dialog-close" aria-label="Cerrar" ToolTip="Cerrar" />
                                        </td>
                                    </tr>
                                </table>



                            </asp:Panel>
                        </td>
                        <td colspan="2">
                            <asp:Label ID="lblNumDocumento" runat="server" Text="Número Documento"></asp:Label>
                        </td>
                        <td>
                            <telerik:RadTextBox ID="txtNumDocumento" runat="server" Width="100px">
                            </telerik:RadTextBox>
                            <telerik:RadCheckBox ID="chkTrans" runat="server" AutoPostBack="False" Text="Trans." Visible="False">
                            </telerik:RadCheckBox>
                        </td>
                    </tr>
                    <tr>
                        <td>Observación:</td>
                        <td>
                            <telerik:RadTextBox ID="txtObservacion" runat="server" Width="100%">
                            </telerik:RadTextBox>
                        </td>
                        <td colspan="2">
                            <asp:Label ID="lblCheque" runat="server" Text="Fecha Cheque" Visible="False"></asp:Label>
                        </td>
                        <td>
                            <telerik:RadDatePicker ID="txtFechaCheque" runat="server" Visible="False">
                            </telerik:RadDatePicker>
                        </td>
                    </tr>
                </table>
                <asp:Panel ID="pnlRetencion" runat="server">
                    <table style="width: 100%">
                        <tr>
                            <td colspan="5" class="text-center label-info">
                                <h3 class="label label-info">INFORMACION RETENCIÓN<asp:Label ID="lblNumFactura" runat="server"></asp:Label>
                                    <asp:Label ID="lblValorFactura" runat="server" Visible="False"></asp:Label>
                                    <asp:Label ID="lblValorAbonos" runat="server" Visible="False"></asp:Label>
                                    <asp:Label ID="lblIdFactura" runat="server" Visible="False">0</asp:Label>
                                    <asp:DropDownList ID="ddlCobrador" runat="server" Visible="False">
                                    </asp:DropDownList>
                                </h3>
                            </td>
                        </tr>
                        <tr>
                            <td style="text-align: center"><strong>Num. Autorización:</strong></td>
                            <td style="text-align: center"><strong>Serie</strong></td>
                            <td style="text-align: center"><strong>Base</strong></td>
                            <td style="text-align: center"><strong>Porcentaje</strong></td>
                        </tr>
                        <tr>
                            <td style="text-align: center">
                                <telerik:RadTextBox ID="txtNumAut" runat="server">
                                </telerik:RadTextBox>
                            </td>
                            <td style="text-align: center">
                                <telerik:RadTextBox ID="txtSerie" runat="server" Width="60px">
                                </telerik:RadTextBox>
                            </td>
                            <td style="text-align: center">
                                <telerik:RadNumericTextBox ID="txtBase" runat="server" Width="50px">
                                </telerik:RadNumericTextBox>
                            </td>
                            <td style="text-align: center">
                                <telerik:RadNumericTextBox ID="txtPorc" runat="server" Width="50px">
                                </telerik:RadNumericTextBox>
                            </td>
                        </tr>
                    </table>
                </asp:Panel>
                <table style="width: 100%">

                    <tr>
                        <td colspan="11" class="text-center label-info">
                            <h3 class="label label-info">VALOR ABONO</h3>
                        </td>
                    </tr>
                    <tr>
                        <td>Valor a abonar a la factura:
                        </td>
                        <td>

                            <telerik:RadNumericTextBox ID="txtValorAbono" runat="server" Width="80px">
                            </telerik:RadNumericTextBox>
                        </td>

                        <td>Total:</td>
                        <td>
                            <asp:Label ID="lblTotal" runat="server" CssClass="auto-style5" ForeColor="#006699"></asp:Label>
                        </td>
                        <td style="text-align: center;">Valor NC.</td>
                        <td>
                            <asp:Label ID="lblNc" runat="server" CssClass="auto-style5" ForeColor="#006699"></asp:Label>
                        </td>
                        <td style="text-align: center">Valor Retención:</td>
                        <td>
                            <asp:Label ID="lblRetencion" runat="server" CssClass="auto-style5" ForeColor="#006699"></asp:Label>
                        </td>
                        <td style="text-align: center;">
                            <telerik:RadButton ID="BtnAbono" runat="server" OnClick="BtnAbono_Click" Text="Abonar">
                            </telerik:RadButton>
                        </td>
                        <td>Saldo:</td>
                        <td>
                            <asp:Label ID="lblSaldo" runat="server" CssClass="auto-style5" ForeColor="Red"></asp:Label>
                        </td>

                    </tr>

                </table>
                <table style="width: 100%">
                    <tr>
                        <td class="text-center label-info">
                            <h3 class="label label-info">ABONOS REALIZADOS</h3>
                        </td>

                    </tr>
                    <tr>
                        <td>
                            <telerik:RadGrid ID="RadGrid1" runat="server" Culture="es-ES" DataSourceID="SqlRealizados" CellSpacing="-1" GridLines="Both" OnItemCommand="RadGrid1_ItemCommand">
                                <GroupingSettings CollapseAllTooltip="Collapse all groups" />
                                <MasterTableView DataSourceID="SqlRealizados" AutoGenerateColumns="False" DataKeyNames="sec">
                                    <Columns>
                                        <telerik:GridBoundColumn DataField="descripcion" FilterControlAltText="Filter descripcion column" HeaderText="Banco" SortExpression="descripcion" UniqueName="descripcion">
                                        </telerik:GridBoundColumn>
                                        <telerik:GridBoundColumn DataField="abono" DataType="System.Decimal" FilterControlAltText="Filter abono column" HeaderText="Abono" SortExpression="abono" UniqueName="abono">
                                        </telerik:GridBoundColumn>
                                        <telerik:GridBoundColumn DataField="formaPago" FilterControlAltText="Filter formaPago column" HeaderText="Forma Pago" SortExpression="formaPago" UniqueName="formaPago">
                                        </telerik:GridBoundColumn>
                                        <telerik:GridBoundColumn DataField="fechaPago" DataType="System.DateTime" FilterControlAltText="Filter Fecha Pago column" HeaderText="fechaPago" SortExpression="fechaPago" UniqueName="fechaPago">
                                        </telerik:GridBoundColumn>
                                        <telerik:GridBoundColumn DataField="numDocumento" FilterControlAltText="Filter numDocumento column" HeaderText="Num. Documento" SortExpression="numDocumento" UniqueName="numDocumento">
                                        </telerik:GridBoundColumn>
                                        <telerik:GridBoundColumn DataField="numAutorizacion" Display="false" FilterControlAltText="Filter numAutorizacion column" HeaderText="Num. Autorizacion" SortExpression="numAutorizacion" UniqueName="numAutorizacion">
                                        </telerik:GridBoundColumn>
                                        <telerik:GridBoundColumn DataField="serie" FilterControlAltText="Filter serie column" HeaderText="serie" Display="false" SortExpression="serie" UniqueName="serie">
                                        </telerik:GridBoundColumn>
                                        <telerik:GridBoundColumn DataField="base" Display="false" DataType="System.Decimal" FilterControlAltText="Filter base column" HeaderText="Base" SortExpression="base" UniqueName="base">
                                        </telerik:GridBoundColumn>
                                        <telerik:GridBoundColumn DataField="porcentaje" Display="false" DataType="System.Decimal" FilterControlAltText="Filter Porcentaje column" HeaderText="porcentaje" SortExpression="porcentaje" UniqueName="porcentaje">
                                        </telerik:GridBoundColumn>
                                        <telerik:GridBoundColumn DataField="numDeposito" Display="false" FilterControlAltText="Filter numDeposito column" HeaderText="Num. Deposito" SortExpression="numDeposito" UniqueName="numDeposito">
                                        </telerik:GridBoundColumn>
                                        <telerik:GridBoundColumn DataField="numTransferencia" Display="false" FilterControlAltText="Filter numTransferencia column" HeaderText="Num. Transferencia" SortExpression="numTransferencia" UniqueName="numTransferencia">
                                        </telerik:GridBoundColumn>
                                        <telerik:GridBoundColumn DataField="sec" DataType="System.Int32" FilterControlAltText="Filter sec column" Display="false" HeaderText="sec" ReadOnly="True" SortExpression="sec" UniqueName="sec">
                                        </telerik:GridBoundColumn>
                                        <telerik:GridBoundColumn DataField="Cobrador" Display="false" FilterControlAltText="Filter Cobrador column" HeaderText="Quien Cobró" SortExpression="Cobrador" UniqueName="Cobrador">
                                        </telerik:GridBoundColumn>
                                        <telerik:GridBoundColumn DataField="Observacion" FilterControlAltText="Filter Observacion column" HeaderText="Observacion" SortExpression="Observacion" UniqueName="Observacion">
                                        </telerik:GridBoundColumn>
                                        <telerik:GridButtonColumn CommandName="Imprimir" Text="Imprimir" UniqueName="Imprimir" ButtonType="ImageButton" ImageUrl="~/imagenes/imprimir.png">
                                        </telerik:GridButtonColumn>
                                        <telerik:GridButtonColumn ButtonType="ImageButton" CommandName="Eliminar"
                                            FilterControlAltText="Filter DeleteColumn column"
                                            ImageUrl="~/imagenes/delete.png" Text="Eliminar"
                                            UniqueName="DeleteColumn" Resizable="false" ConfirmText="Eliminar registro?">
                                            <HeaderStyle CssClass="rgHeader ButtonColumnHeader"></HeaderStyle>
                                            <ItemStyle CssClass="ButtonColumn" />
                                        </telerik:GridButtonColumn>
                                    </Columns>
                                </MasterTableView>
                            </telerik:RadGrid>
                            <asp:SqlDataSource ID="SqlRealizados" runat="server" ConnectionString="<%$ ConnectionStrings:DB_9AE444_facturacionAvConnectionString %>" SelectCommand="SELECT ENTIDADESBANCARIAS.descripcion, COMPRASABONOS.abono, (select descripcion from formasDePago where codigo = formaPago) as FormaPago, COMPRASABONOS.fechaPago, COMPRASABONOS.numDocumento, 
                        COMPRASABONOS.numAutorizacion, COMPRASABONOS.serie, COMPRASABONOS.base, COMPRASABONOS.porcentaje, COMPRASABONOS.numDeposito, COMPRASABONOS.numTransferencia, COMPRASABONOS.sec, isnull((select nombre from vendedor where sec = idCobrador),'') as Cobrador,COMPRASABONOS.observacion FROM COMPRASABONOS INNER JOIN 
                        COMPRASFACTURA ON COMPRASABONOS.codFactura = COMPRASFACTURA.codFactura INNER JOIN 
                        PROVEEDORES ON COMPRASFACTURA.codClientes = PROVEEDORES.idProveedor left outer JOIN 
                        ENTIDADESBANCARIAS ON COMPRASABONOS.idBanco = ENTIDADESBANCARIAS.codigo where COMPRASABONOS.codFactura = @idFac">


                                <SelectParameters>
                                    <asp:ControlParameter ControlID="lblIdFactura" PropertyName="Text" DefaultValue="0" Name="idFac" />
                                </SelectParameters>
                            </asp:SqlDataSource>
                        </td>

                    </tr>

                </table>
                <telerik:RadWindow ID="RadWinDoc" runat="server" Height="500px" Modal="True" Width="700px" Style="z-index: 9999">
                    <ContentTemplate>
                        <asp:Literal ID="ltrEgreso" runat="server"></asp:Literal>
                    </ContentTemplate>
                </telerik:RadWindow>
            </telerik:RadPageView>

            <telerik:RadPageView runat="server" ID="Imprimir" Height="800">
                <asp:Literal ID="ltrImprimir" runat="server"></asp:Literal>
            </telerik:RadPageView>
            <telerik:RadPageView runat="server" ID="ImprimirInd" Height="800">
                <asp:Literal ID="ltrImprimirInd" runat="server"></asp:Literal>
            </telerik:RadPageView>



        </telerik:RadMultiPage>
    </telerik:RadAjaxPanel>
</asp:Content>
