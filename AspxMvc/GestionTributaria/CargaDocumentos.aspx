<%@ Page Title="" Language="C#" MasterPageFile="~/Site1.Master" AutoEventWireup="true" CodeBehind="CargaDocumentos.aspx.cs" Inherits="AspxMvc.GestionTributaria.CargaDocumentos" %>

<asp:Content ID="Content1" ContentPlaceHolderID="head" runat="server">
    <style type="text/css">
        .auto-style5 {
            left: 0px;
            top: 0px;
        }
    </style>
</asp:Content>
<asp:Content ID="Content2" ContentPlaceHolderID="MainContent" runat="server">
    <telerik:RadAjaxLoadingPanel ID="RadAjaxLoadingPanel1" runat="server" Skin="Default"></telerik:RadAjaxLoadingPanel>

    <div style="font-family:Calibri">
        <table style="margin: 0 auto; width: 100%">
            <tr>
                <td class="bottom-border text-center" style="height: 42px">
                    <h2 style="color: #1B649B">SUBIR DOCUMENTOS SRI</h2>
                </td>
            </tr>
        </table>
        <table style="margin: 0 auto; width: 100%">
            <tr>
                <td class="text-center label-info">
                    <h3 class="label label-info">LISTA DE ARCHIVOS</h3>

                </td>
            </tr>
        </table>
        <table style="margin: 0 auto; width: 100%; height: 48px;">
            <tr>
                <td>Desde:
                </td>
                <td>
                    <telerik:RadDatePicker runat="server" ID="fechaDesde" DateInput-DateFormat="dd/MM/yyyy" DateInput-DisplayDateFormat="dd/MM/yyyy"></telerik:RadDatePicker>
                </td>
                <td>Hasta:</td>
                <td>
                    <telerik:RadDatePicker runat="server" ID="fechaHasta" DateInput-DateFormat="dd/MM/yyyy" DateInput-DisplayDateFormat="dd/MM/yyyy"></telerik:RadDatePicker>
                </td>
            </tr>
            <tr>
                <td>Buscar documentos en PC:</td>
                <td colspan="3">
                    <div class="demo-container size-wide">
                        <telerik:RadFileExplorer RenderMode="Lightweight" runat="server" ID="RadFileExplorer1" Width="795px" Height="320px"
                            EnableOpenFile="true" OnExplorerPopulated="RadFileExplorer1_ExplorerPopulated" EnableCreateNewFolder="false" Configuration-MaxUploadFileSize="40000000" style="top: 0px; left: 0px">
                            <Configuration ViewPaths="~/archivosXml/" DeletePaths="~/archivosXml/"
                                UploadPaths="~/archivosXml/"></Configuration>
                        </telerik:RadFileExplorer>
                    </div>

                    <telerik:RadAjaxManager ID="theAjaxManager" runat="server">
                        <AjaxSettings>
                            <telerik:AjaxSetting AjaxControlID="AddDateColumn">
                                <UpdatedControls>
                                    <telerik:AjaxUpdatedControl ControlID="RadFileExplorer1" LoadingPanelID="theLoadingPanel" />
                                </UpdatedControls>
                            </telerik:AjaxSetting>
                            <telerik:AjaxSetting AjaxControlID="AddOwnerColumn">
                                <UpdatedControls>
                                    <telerik:AjaxUpdatedControl ControlID="RadFileExplorer1" LoadingPanelID="theLoadingPanel" />
                                </UpdatedControls>
                            </telerik:AjaxSetting>
                        </AjaxSettings>
                    </telerik:RadAjaxManager>
                    <telerik:RadAjaxLoadingPanel ID="theLoadingPanel" runat="server"></telerik:RadAjaxLoadingPanel>
                    <asp:Button ID="btnEjecutar" runat="server" Text="Ejecutar" OnClick="btnEjecutar_Click" />
                </td>
            </tr>
            <tr>
                <td>Buscar por Clave SRI:</td>
                <td>
                    <asp:TextBox ID="txtClave" runat="server" Width="100%"></asp:TextBox>
                </td>
                <td>Buscar desde archivo de texto SRI:</td>
                <td>
                    <asp:FileUpload ID="FileUpload1" runat="server" />
                </td>
            </tr>
        </table>

        <table style="margin: 0 auto; width: 100%">
            <tr>
                <td style="width: 10%">Tipo Pago:</td>
                <td style="width: 20%">
                    <asp:DropDownList ID="ddlTipoPago" runat="server">
                    </asp:DropDownList>
                </td>
                <td style="width: 10%">Días Vencimiento</td>
                <td>
                    <asp:TextBox ID="txtDiasPlazo" runat="server" CssClass="controlPersonalizado" Width="30px" AutoPostBack="True">30</asp:TextBox>
                </td>
            </tr>
        </table>
        <table style="margin: 0 auto; width: 100%">
            <tr>
                <td style="text-align: center">
                    <asp:Button ID="btnConsultar" runat="server" Text="Procesar documentos" OnClick="btnConsultar_Click" />
                    <asp:Button ID="btnBuscarDocumentos" runat="server" Text="Buscar" CausesValidation="false" OnClick="btnBuscarDocumentos_Click" Style="display:none" />
                    <br />
                    <asp:Panel ID="Panel3" runat="server" ScrollBars="Auto" Height="150" Visible="False">
                        <asp:Label ID="lblErrores" runat="server" ForeColor="Red"></asp:Label>
                    </asp:Panel>
                </td>
            </tr>
        </table>
        <telerik:RadAjaxPanel ID="RadAjaxPanel1" runat="server" Width="100%" LoadingPanelID="RadAjaxLoadingPanel1">
            <asp:Panel ID="Panel1" runat="server" Height="300px" ScrollBars="Vertical">
                <table style="margin: 0 auto;" class="nav-justified">
                    <tr>
                        <td style="text-align: center">
                            <telerik:RadGrid ID="rdgDocumentos" runat="server" OnItemCommand="rdgDocumentos_ItemCommand">
                                <GroupingSettings CollapseAllTooltip="Collapse all groups" />
                                <MasterTableView AutoGenerateColumns="False">
                                    <Columns>
                                        <telerik:GridBoundColumn DataField="COMPROBANTE" FilterControlAltText="Filter COMPROBANTE column" HeaderText="COMPROBANTE" SortExpression="COMPROBANTE" UniqueName="COMPROBANTE">
                                        </telerik:GridBoundColumn>
                                        <telerik:GridBoundColumn DataField="SERIE_COMPROBANTE" FilterControlAltText="Filter SERIE_COMPROBANTE column" HeaderText="SERIE_COMPROBANTE" SortExpression="SERIE_COMPROBANTE" UniqueName="SERIE_COMPROBANTE">
                                        </telerik:GridBoundColumn>
                                        <telerik:GridBoundColumn DataField="RUC_EMISOR" FilterControlAltText="Filter RUC_EMISOR column" HeaderText="RUC_EMISOR" SortExpression="RUC_EMISOR" UniqueName="RUC_EMISOR">
                                        </telerik:GridBoundColumn>
                                        <telerik:GridBoundColumn DataField="RAZON_SOCIAL_EMISOR" FilterControlAltText="Filter RAZON_SOCIAL_EMISOR column" HeaderText="RAZON_SOCIAL_EMISOR" SortExpression="RAZON_SOCIAL_EMISOR" UniqueName="RAZON_SOCIAL_EMISOR">
                                        </telerik:GridBoundColumn>
                                        <telerik:GridBoundColumn DataField="FECHA_EMISION" FilterControlAltText="Filter FECHA_EMISION column" HeaderText="FECHA_EMISION" SortExpression="FECHA_EMISION" UniqueName="FECHA_EMISION">
                                        </telerik:GridBoundColumn>
                                        <telerik:GridBoundColumn DataField="FECHA_AUTORIZACION" Display="false" FilterControlAltText="Filter FECHA_AUTORIZACION column" HeaderText="FECHA_AUTORIZACION" SortExpression="FECHA_AUTORIZACION" UniqueName="FECHA_AUTORIZACION">
                                        </telerik:GridBoundColumn>
                                        <telerik:GridBoundColumn DataField="TIPO_EMISION" Display="false" FilterControlAltText="Filter TIPO_EMISION column" HeaderText="TIPO_EMISION" SortExpression="TIPO_EMISION" UniqueName="TIPO_EMISION">
                                        </telerik:GridBoundColumn>
                                        <telerik:GridBoundColumn DataField="IDENTIFICACION_RECEPTOR" Display="false" FilterControlAltText="Filter IDENTIFICACION_RECEPTOR column" HeaderText="IDENTIFICACION_RECEPTOR" SortExpression="IDENTIFICACION_RECEPTOR" UniqueName="IDENTIFICACION_RECEPTOR">
                                        </telerik:GridBoundColumn>
                                        <telerik:GridBoundColumn DataField="CLAVE_ACCESO" Display="false" FilterControlAltText="Filter CLAVE_ACCESO column" HeaderText="CLAVE_ACCESO" SortExpression="CLAVE_ACCESO" UniqueName="CLAVE_ACCESO">
                                        </telerik:GridBoundColumn>
                                        <telerik:GridBoundColumn DataField="NUMERO_AUTORIZACION" FilterControlAltText="Filter NUMERO_AUTORIZACION column" HeaderText="NUMERO_AUTORIZACION" SortExpression="NUMERO_AUTORIZACION" UniqueName="NUMERO_AUTORIZACION">
                                        </telerik:GridBoundColumn>
                                        <telerik:GridBoundColumn DataField="IMPORTE_TOTAL" Display="false" FilterControlAltText="Filter IMPORTE_TOTAL column" HeaderText="IMPORTE_TOTAL" SortExpression="IMPORTE_TOTAL" UniqueName="IMPORTE_TOTAL">
                                        </telerik:GridBoundColumn>
                                        <telerik:GridTemplateColumn HeaderText="Homologar" UniqueName="Homologar">
                                            <ItemTemplate>
                                                <asp:LinkButton ID="lnkHomologacion" runat="server" CommandName="Homo">Homologar</asp:LinkButton>
                                            </ItemTemplate>
                                        </telerik:GridTemplateColumn>
                                        <telerik:GridTemplateColumn HeaderText="Contabilizar" UniqueName="Contabilizar">
                                            <ItemTemplate>
                                                <asp:LinkButton ID="lnkContabilizar" runat="server" CommandName="Conta">Contabilizar</asp:LinkButton>
                                            </ItemTemplate>
                                        </telerik:GridTemplateColumn>
                                        <telerik:GridTemplateColumn HeaderText="Ver Factura" UniqueName="verFactura">
                                            <ItemTemplate>
                                                <asp:LinkButton ID="lnkVerFactura" runat="server" CommandName="ver">Ver Factura</asp:LinkButton>
                                            </ItemTemplate>
                                        </telerik:GridTemplateColumn>
                                        <telerik:GridBoundColumn DataField="codFactura" Display="false" FilterControlAltText="Filter codFactura column" HeaderText="codFactura" SortExpression="codFactura" UniqueName="codFactura">
                                        </telerik:GridBoundColumn>
                                    </Columns>
                                </MasterTableView>
                            </telerik:RadGrid>
                            <asp:SqlDataSource ID="SqlDataSource6" runat="server" ConnectionString="<%$ ConnectionStrings:TFacturacionConnectionString1 %>" SelectCommand="SELECT       codigo, codigo + ' ' + cuenta as cuenta
FROM            CONTPLANCUENTAS"></asp:SqlDataSource>
                        </td>
                    </tr>
                </table>
            </asp:Panel>
            <%--<telerik:RadWindow ID="rdwDocumento" runat="server" Height="700px" Modal="True" Width="1100px" Style="z-index: 9999">--%>
            <%--<ContentTemplate>--%>
            <br />
            <div style="width: 100%; background-color: gainsboro;display:none">
                <table style="width: 95%; margin: 0 auto;">
                    <tr>
                        <td class="bottom-border text-center" style="height: 42px">
                            <h2 style="color: #1B649B">INFORMACIÓN FACTURA PROVEEDOR</h2>
                        </td>
                    </tr>
                </table>
                <table style="width: 95%; margin: 0 auto;">
                    <tr>
                        <td colspan="4" class="text-center label-info">
                            <h3 class="label label-info">Datos del Proveedor</h3>

                        </td>
                    </tr>

                    <tr>

                        <td>N° Id.:</td>
                        <td>
                            <asp:TextBox ID="txtTIdentificacion" runat="server" AutoPostBack="True" CssClass="controlPersonalizado" MaxLength="13" TabIndex="0" Width="150px"></asp:TextBox>
                        </td>
                        <td>&nbsp;</td>
                        <td>
                            <asp:Label ID="lblEstadoFactura" runat="server" Visible="False"></asp:Label>
                            <asp:Label ID="lblIdCliente" runat="server" Visible="False"></asp:Label>
                            <asp:Label ID="lblidFactura" runat="server" Visible="False"></asp:Label>
                            <asp:Label ID="lblNumAsiento" runat="server" Visible="False"></asp:Label>
                            <asp:Label ID="lblTipoProd" runat="server" Visible="False"></asp:Label>
                        </td>
                    </tr>
                    <tr>
                        <td>Proveedor:</td>
                        <td>
                            <asp:TextBox ID="txtNombre" CssClass="controlPersonalizado" runat="server" requerid="" Width="90%"></asp:TextBox>
                        </td>
                        <td>Dirección:</td>
                        <td>
                            <asp:TextBox ID="txtDireccion" runat="server" CssClass="controlPersonalizado" TabIndex="0" Width="100%"></asp:TextBox>
                        </td>
                    </tr>
                    <tr>
                        <td>Teléfono:</td>
                        <td>

                            <asp:TextBox ID="txtTConvencional" CssClass="controlPersonalizado" runat="server" TabIndex="0" Width="100px"></asp:TextBox>
                        </td>
                        <td>Correo:</td>
                        <td>
                            <asp:TextBox ID="txtCorreo" CssClass="controlPersonalizado" runat="server" Width="150px" TabIndex="0"></asp:TextBox>
                        </td>
                    </tr>
                    <tr>
                        <td></td>
                        <td>
                            <asp:TextBox ID="tatSaldo" runat="server" CssClass="controlPersonalizado" TabIndex="0" Width="100px" Visible="False"></asp:TextBox>
                        </td>
                        <td></td>
                        <td></td>
                    </tr>
                </table>
                <table style="margin: 0 auto; width: 95%">
                    <%--onchange ="descuento()" --%>
                    <tr>
                        <td class="text-center label-info" colspan="4">
                            <h3 class="label label-info">Datos de la Factura</h3>
                        </td>
                    </tr>
                    <tr>

                        <td>Tipo de documento:</td>
                        <td>
                            <asp:DropDownList ID="ddlTipoDocumento" runat="server" DataSourceID="SqlDataSource3" DataTextField="descripcion" DataValueField="id">
                            </asp:DropDownList>
                            <asp:SqlDataSource ID="SqlDataSource3" runat="server" ConnectionString="<%$ ConnectionStrings:DB_9AE444_facturacionAvConnectionString %>" SelectCommand="SELECT [id], [descripcion] FROM [COMPRASTIPODOC] WHERE ([estado] = @estado)">
                                <SelectParameters>
                                    <asp:Parameter DefaultValue="true" Name="estado" Type="Boolean" />
                                </SelectParameters>
                            </asp:SqlDataSource>
                        </td>
                        <td>Serie:</td>
                        <td>
                            <asp:TextBox ID="txtSerie" runat="server" CssClass="controlPersonalizado" TabIndex="0" Width="100px" MaxLength="6"></asp:TextBox>
                        </td>
                    </tr>
                    <tr>
                        <td>Nº. Documento:</td>
                        <td>
                            <asp:TextBox ID="txtNumDocumento" CssClass="controlPersonalizado" runat="server" requerid="" MaxLength="9"></asp:TextBox>
                        </td>
                        <td>Nº. Autorización:</td>
                        <td>
                            <asp:TextBox ID="txtAutorizacion" runat="server" CssClass="controlPersonalizado" TabIndex="0" Width="100%" MaxLength="49" onchange="validaAutoriza()"></asp:TextBox>
                        </td>
                    </tr>
                    <tr>
                        <td>Fecha Factura:</td>
                        <td>

                            <telerik:RadDatePicker ID="txtFechaFactura" runat="server" Culture="es-ES">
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
                        <td>Fecha Caducidad:</td>
                        <td>
                            <telerik:RadDatePicker ID="txtFechaCaducidad" runat="server" Culture="es-ES">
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
                    </tr>
                    <tr>
                        <td>Fecha Ingreso:</td>
                        <td>
                            <telerik:RadDatePicker ID="txtFechaIngreso" runat="server" Culture="es-ES">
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
                        <td>Dias plazo</td>
                        <td>
                            <asp:TextBox ID="TextBox2" runat="server" CssClass="controlPersonalizado" Width="30px" AutoPostBack="True"></asp:TextBox>
                        </td>
                    </tr>
                    <tr>
                        <td>Vencimiento Pago:</td>
                        <td>
                            <telerik:RadDatePicker ID="txtFechaVencimiento" runat="server" Culture="es-ES">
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
                        <td>&nbsp;</td>
                        <td>&nbsp;</td>
                    </tr>
                </table>
                <table style="text-align: center; width: 100%; font-size: 12px; display: none">
                    <tr>

                        <td colspan="10" class="text-center label-info">
                            <h3 style="font-size: 13px" class="label label-info">Ítems Factura</h3>
                            <asp:Label ID="lblBienServicio" runat="server" Visible="False"></asp:Label>
                            <asp:TextBox ID="txtDescripcion0" CssClass="controlPersonalizado" runat="server" Font-Size="12px" TabIndex="0" Width="120px" Visible="False"></asp:TextBox>

                        </td>
                    </tr>
                    <tr>
                        <td>
                            <asp:RadioButton ID="rdbSiIva" runat="server" GroupName="4" Text="Si" Font-Size="8pt" Visible="False" />
                            <asp:RadioButton ID="rdbNoIva" runat="server" GroupName="4" Text="No" Font-Size="8pt" Checked="True" Visible="False" />
                            <asp:TextBox ID="txtBarras" runat="server" AutoPostBack="True" CssClass="controlPersonalizado" Visible="False"></asp:TextBox>
                            <asp:TextBox ID="txtCProducto" runat="server" CssClass="controlPersonalizado" Font-Size="12px" Visible="False"></asp:TextBox>
                        </td>
                        <td>Stock</td>
                        <td>Costo Unitario</td>
                        <td>Cantidad</td>
                        <td>Dscto<asp:RadioButton ID="rdbPorcentaje" runat="server" Font-Size="8pt" GroupName="5" Text="%" />
                            <asp:RadioButton ID="rdbValor" runat="server" Font-Size="8pt" GroupName="5" Text="$" Checked="True" />
                        </td>
                        <td>% Impuesto</td>
                        <td>Total Neto</td>
                        <td>Iva</td>
                        <td>Total</td>
                        <td>
                            <asp:Label ID="Lbliva" runat="server"></asp:Label>
                        </td>
                    </tr>
                    <tr>
                        <td>
                            <asp:SqlDataSource ID="SqlDataSource2" runat="server" ConnectionString="<%$ ConnectionStrings:DB_9AE444_facturacionAvConnectionString %>" SelectCommand="SELECT [PRODUCTO.CODIGO], nombre as caracteristicas FROM [PRODUCTO] where TIPO_PRODUCTO = 'B'"></asp:SqlDataSource>
                            <asp:Button ID="Button6" runat="server" Text="Nuevo" />
                            <telerik:RadAutoCompleteBox ID="txtDescripcion" CssClass="controlPersonalizado" runat="server" DataSourceID="SqlDataSource2"
                                DataTextField="caracteristicas" DataValueField="codigo" RenderMode="Lightweight" Width="250px" Style="height: 25px" Font-Size="12px" Skin="Windows7">
                            </telerik:RadAutoCompleteBox>

                        </td>
                        <td>
                            <asp:TextBox ID="txtStock" CssClass="controlPersonalizado" runat="server" Font-Size="12px" onchange="calculaDetalle()" onkeypress="javascript:return validarNro(event)" TabIndex="0" Width="30px" Enabled="False"></asp:TextBox>
                        </td>
                        <td>
                            <asp:TextBox ID="txtPrecio" CssClass="controlPersonalizado" Width="60px" runat="server" TabIndex="0" onchange="calculaDetalle()" Font-Size="12px" Height="20px"></asp:TextBox>
                        </td>
                        <td>
                            <asp:TextBox ID="txtCantidad" CssClass="controlPersonalizado" Width="30" runat="server" onkeypress="javascript:return validarNro(event)" onchange="calculaDetalle()" TabIndex="0" Font-Size="12px"></asp:TextBox>
                        </td>
                        <td>
                            <asp:TextBox ID="txtDescuento" CssClass="controlPersonalizado" Width="60" runat="server" TabIndex="0" onchange="calculaDetalle()" Font-Size="12px"></asp:TextBox><%--onchange ="descuento()" --%>
                        </td>
                        <td>
                            <asp:DropDownList ID="txtVIva" runat="server" Width="60" Font-Size="12px" onchange="calculaDetalle()">
                            </asp:DropDownList>
                        </td>
                        <td>
                            <asp:TextBox ID="txtTotal" CssClass="controlPersonalizado" Width="60" runat="server" onchange="calculaDetalle()" Font-Size="12px"></asp:TextBox>
                        </td>
                        <td>
                            <asp:TextBox ID="txtIva" CssClass="controlPersonalizado" Width="60" runat="server" onchange="calculaDetalleIva()" Font-Size="12px"></asp:TextBox>
                            <asp:TextBox ID="txtLote" runat="server" Visible="False"></asp:TextBox>
                        </td>
                        <td>
                            <asp:TextBox ID="txtValorTotal" CssClass="controlPersonalizado" Width="60" runat="server" Font-Size="12px"></asp:TextBox>
                            <telerik:RadDatePicker ID="txtFechaCaduca" runat="server" Culture="es-ES" Visible="False">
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
                        <td rowspan="2">

                            <telerik:RadButton ID="RadButton1" runat="server" CausesValidation="False" Text="Agregar">
                            </telerik:RadButton>

                            <asp:DropDownList ID="ddlCodImp" runat="server" Visible="False">
                            </asp:DropDownList>
                        </td>
                    </tr>

                    <tr>
                        <td colspan="10">
                            <asp:Label ID="lblObsProd" runat="server" ForeColor="Red"></asp:Label></td>
                    </tr>
                </table>
                <table style="text-align: center; width: 95%; margin: 0 auto;">
                    <tr>
                        <td>
                            <asp:GridView ID="GridView1" runat="server" CellPadding="4" ForeColor="#333333" GridLines="None" Width="100%" AutoGenerateColumns="False">
                                <AlternatingRowStyle BackColor="White" />

                                <Columns>
                                    <asp:TemplateField HeaderText="Id" Visible="false">
                                        <ItemTemplate>
                                            <asp:Label ID="lblIdGrd" runat="server" Text='<%# Bind("Id") %>'></asp:Label>
                                        </ItemTemplate>
                                    </asp:TemplateField>
                                    <asp:TemplateField HeaderText="Id Producto" Visible="false">
                                        <ItemTemplate>
                                            <asp:Label ID="lblIdProdGrd" runat="server" Text='<%# Bind("IdProducto") %>'></asp:Label>
                                        </ItemTemplate>
                                    </asp:TemplateField>
                                    <asp:TemplateField HeaderText="Descripción">
                                        <ItemTemplate>
                                            <asp:Label ID="lblDesc" runat="server" Text='<%# Bind("Descripcion") %>'></asp:Label><br />
                                            <telerik:RadAutoCompleteBox ID="txtProdGrd" runat="server" Culture="es-ES" DataSourceID="SqlDataSource4" DataTextField="NOMBRE" DataValueField="CODIGO" Width="300px" ZIndex="99999">
                                            </telerik:RadAutoCompleteBox>
                                        </ItemTemplate>
                                    </asp:TemplateField>
                                    <asp:TemplateField HeaderText="Costo">
                                        <ItemTemplate>
                                            <asp:Label ID="lblCostoGrd" runat="server" Text='<%# Bind("Costo") %>'></asp:Label>
                                        </ItemTemplate>
                                    </asp:TemplateField>
                                    <asp:TemplateField HeaderText="Cantidad">
                                        <ItemTemplate>
                                            <asp:Label ID="lblCantGrd" runat="server" Text='<%# Bind("Cantidad") %>'></asp:Label>
                                        </ItemTemplate>
                                    </asp:TemplateField>
                                    <asp:TemplateField HeaderText="Descuento">
                                        <ItemTemplate>
                                            <asp:Label ID="lblDescGrd" runat="server" Text='<%# Bind("Descuento") %>'></asp:Label>
                                        </ItemTemplate>
                                    </asp:TemplateField>
                                    <asp:TemplateField HeaderText="Valor">
                                        <ItemTemplate>
                                            <asp:Label ID="lblValGrd" runat="server" Text='<%# Bind("Valor") %>'></asp:Label>
                                        </ItemTemplate>
                                    </asp:TemplateField>
                                    <asp:TemplateField HeaderText="IVA">
                                        <ItemTemplate>
                                            <asp:Label ID="lvlIvaGrd" runat="server" Text='<%# Bind("IVA") %>'></asp:Label>
                                        </ItemTemplate>
                                    </asp:TemplateField>
                                    <asp:TemplateField HeaderText="Cuenta">
                                        <ItemTemplate>
                                            <asp:Label ID="lblCuen" runat="server" Text='<%# Bind("cuentaContable") %>'></asp:Label><br />
                                            <telerik:RadAutoCompleteBox ID="txtCuentaGrd" runat="server" Culture="es-ES" DataSourceID="SqlDataSource6" DataTextField="cuenta" DataValueField="codigo" Width="300px" ZIndex="99999">
                                            </telerik:RadAutoCompleteBox>
                                        </ItemTemplate>
                                    </asp:TemplateField>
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
                            <asp:SqlDataSource ID="SqlDataSource4" runat="server"
                                ConnectionString="<%$ ConnectionStrings:DB_9AE444_facturacionAvConnectionString %>"
                                SelectCommand="SELECT [CODIGO], [NOMBRE] FROM [PRODUCTO] where estado = 'A'"></asp:SqlDataSource>
                        </td>

                    </tr>
                    <tr>
                        <td style="text-align: center">
                            <br />
                            <asp:Button ID="btnActualizarPC" runat="server" Text="Actualizar Producto/Cuenta" OnClick="btnActualizarPC_Click" />
                            <br />
                        </td>
                    </tr>
                </table>
                <table style="width: 95%; margin: 0 auto;">

                    <tr>
                        <td class="auto-style1">Detalle:</td>
                        <td>
                            <asp:TextBox ID="tdtDetalle" runat="server" CssClass="controlPersonalizado" TabIndex="0" Width="100%" Height="50px" TextMode="MultiLine"></asp:TextBox>
                        </td>
                        <td>Subtotal 12%:</td>
                        <td>
                            <asp:TextBox ID="txtST12" runat="server" CssClass="controlPersonalizado" Style="text-align: right"></asp:TextBox>
                        </td>
                    </tr>
                    <tr>
                        <td class="auto-style1">Forma de Pago:</td>
                        <td>
                            <asp:DropDownList ID="ddlTipoPagoDoc" runat="server">
                            </asp:DropDownList>
                        </td>
                        <td>Subtotal 0%:</td>
                        <td>
                            <asp:TextBox ID="txtST0" runat="server" CssClass="controlPersonalizado"></asp:TextBox>
                        </td>
                    </tr>
                    <tr>
                        <td class="auto-style1">&nbsp;</td>
                        <td>&nbsp;</td>
                        <td>Subtotal:</td>
                        <td>
                            <asp:TextBox ID="txtSTSImpuesto" runat="server" CssClass="controlPersonalizado"></asp:TextBox>
                        </td>
                    </tr>
                    <tr>
                        <td class="auto-style1">&nbsp;</td>
                        <td>
                            <asp:SqlDataSource ID="SqlDataSource1" runat="server" ConnectionString="<%$ ConnectionStrings:TFacturacionConnectionString1 %>" SelectCommand="SELECT       codigo, codigo + ' ' + cuenta as cuenta
FROM            CONTPLANCUENTAS"></asp:SqlDataSource>
                        </td>
                        <td>Dscto:<asp:RadioButton ID="rdbDsctPorcTotal" runat="server" Font-Size="8pt" GroupName="7" Text="%" />
                            <asp:RadioButton ID="rdbDsctValTotal" runat="server" Checked="True" Font-Size="8pt" GroupName="7" Text="$" />
                        </td>
                        <td>
                            <asp:TextBox ID="txtTDescuento" runat="server" AutoPostBack="True" CssClass="controlPersonalizado"></asp:TextBox>
                        </td>
                    </tr>
                    <tr>
                        <td class="auto-style1">&nbsp;</td>
                        <td>
                            <asp:RadioButton ID="rdbSustSI" runat="server" GroupName="c" Text="SI" Visible="False" />
                            <asp:RadioButton ID="rdbSustNO" runat="server" Checked="True" GroupName="c" Text="NO" Visible="False" />
                        </td>
                        <td>IVA
                        <asp:Label ID="lblValorIVA" runat="server"></asp:Label>
                            %:</td>
                        <td>
                            <asp:TextBox ID="txtTIVA" runat="server" CssClass="controlPersonalizado"></asp:TextBox>
                        </td>
                    </tr>
                    <tr>
                        <td class="auto-style1">&nbsp;</td>
                        <td>
                            <asp:LinkButton ID="lnkRetenciones" runat="server" Visible="False">Agregar Retencion</asp:LinkButton>
                            <asp:DropDownList ID="ddlBodega" runat="server" Visible="False">
                            </asp:DropDownList>
                            <asp:TextBox ID="txtNumCuotas" runat="server" AutoPostBack="True" CssClass="controlPersonalizado" Visible="False" Width="30px">1</asp:TextBox>
                        </td>
                        <td>Valor Total:</td>
                        <td>
                            <asp:TextBox ID="txtVTotal" runat="server" CssClass="controlPersonalizado"></asp:TextBox>
                        </td>
                    </tr>
                </table>
                <table style="width: 100%; display: none">
                    <tr>
                        <td style="text-align: center">
                            <asp:Button ID="btnGrabar" CssClass="btn btn-primary" runat="server" Text="Grabar" TabIndex="0" OnClientClick="validaAutoriza()" />
                            &nbsp;&nbsp;&nbsp;
                <asp:Button ID="btnLimpiar" runat="server" Text="Nuevo" CausesValidation="False" CssClass="btn btn-primary" />
                            <br />

                        </td>
                    </tr>
                </table>
            </div>
            <%--</ContentTemplate>--%>
            <%--</telerik:RadWindow>--%>
        <telerik:RadWindow ID="rdwNoHomologados" runat="server" Height="500px" Modal="True" Width="1100px" Style="z-index: 9999">
                <ContentTemplate>

                    <asp:Panel runat="server" ID="pnlTabla" Width="100%">

                        <table class="nav-justified" style="width: 95%; margin: 0 auto;">
                            <tr>
                                <td>
                                    <telerik:RadGrid runat="server" ID="rdgNoHomologados" OnItemCommand="rdgNoHomologados_ItemCommand">
                                        <GroupingSettings CollapseAllTooltip="Collapse all groups" />
                                        <ClientSettings>
                                            <Selecting EnableDragToSelectRows="true" UseClientSelectColumnOnly="true" />
                                        </ClientSettings>
                                        <MasterTableView AutoGenerateColumns="False">

                                            <Columns>

                                                <telerik:GridTemplateColumn HeaderText="Buscar productos">
                                                    <ItemTemplate>
                                                        <telerik:RadAutoCompleteBox ID="txtProductosBuscar" Width="300px" runat="server" DataSourceID="sqlProductos" DataTextField="nombre" DataValueField="codigo" ZIndex="99999"></telerik:RadAutoCompleteBox>
                                                    </ItemTemplate>
                                                </telerik:GridTemplateColumn>

                                                <telerik:GridBoundColumn DataField="codPrincipal" FilterControlAltText="Filter codPrincipal column" HeaderText="codPrincipal" SortExpression="codPrincipal" UniqueName="codPrincipal" Display="false">
                                                </telerik:GridBoundColumn>

                                                <telerik:GridBoundColumn DataField="Descripcion" FilterControlAltText="Filter Descripcion column" HeaderText="Descripción" SortExpression="Descripcion" UniqueName="Descripcion">
                                                </telerik:GridBoundColumn>
                                                 <telerik:GridBoundColumn DataField="Tarifa" FilterControlAltText="Filter Tarifa column" HeaderText="Tarifa" SortExpression="Tarifa" UniqueName="Tarifa" Display="false">
                                            </telerik:GridBoundColumn>
                                            <telerik:GridBoundColumn DataField="Valor" FilterControlAltText="Filter Valor column" HeaderText="Valor" SortExpression="Valor" UniqueName="Valor" Display="false">
                                            </telerik:GridBoundColumn>
                                                <telerik:GridTemplateColumn HeaderText="Nuevo producto">
                                                    <ItemTemplate>
                                                        <telerik:RadButton ID="btnNuevoProd" runat="server" Text="nuevo" CommandName="nuevoProd"></telerik:RadButton>
                                                    </ItemTemplate>
                                                </telerik:GridTemplateColumn>

                                            </Columns>
                                        </MasterTableView>
                                    </telerik:RadGrid>
                                    <asp:SqlDataSource ID="sqlProductos" runat="server" ConnectionString="<%$ ConnectionStrings:TFacturacionConnectionString1 %>" SelectCommand="SELECT [codigo], [nombre] FROM [producto] order by nombre" ProviderName="<%$ ConnectionStrings:TFacturacionConnectionString1.ProviderName %>"></asp:SqlDataSource>

                                </td>
                            </tr>
                        </table>

                        <div style="text-align: center">
                            <telerik:RadButton ID="RadButton2" runat="server" RenderMode="Lightweight" Text="Grabar" OnClick="RadButton2_Click">
                                <Icon PrimaryIconCssClass="rbSave" />
                            </telerik:RadButton>
                            <asp:Label ID="lblRuc" runat="server" Visible="False"></asp:Label>

                        </div>

                    </asp:Panel>
                    <asp:Panel runat="server" ID="pnlProd" Width="100%">
                        <table class="nav-justified" style="width: 95%; margin: 0 auto;">
                            <tr>
                                <td colspan="4" class="bottom-border text-center">
                                    <h2 style="color: #1B649B">NUEVO PRODUCTO</h2>
                                </td>
                            </tr>

                            <tr>
                                <td style="width: 150px">Tipo item:</td>
                                <td style="width: 300px">
                                    <asp:DropDownList ID="DllBienServicio" runat="server">
                                        <asp:ListItem Value="B">Bien</asp:ListItem>
                                        <asp:ListItem Value="S">Servicio</asp:ListItem>
                                    </asp:DropDownList>
                                </td>
                                <td style="width: 150px">&nbsp;</td>
                                <td>&nbsp;</td>
                            </tr>
                            <tr>
                                <td style="width: 150px">Código Interno:</td>
                                <td style="width: 300px">
                                    <asp:TextBox ID="TextBox1" runat="server" CssClass="controlPersonalizado" Enabled="False" Width="280px"></asp:TextBox>
                                </td>
                                <td style="width: 150px">
                                    <asp:Label ID="lblCodProv" runat="server" Visible="false"></asp:Label></td>
                                <td>
                                    <asp:CheckBox ID="chkEstado" runat="server" Visible="false" />
                                    <asp:Label ID="lblIndexHomo" runat="server" Visible="False"></asp:Label>
                                </td>
                            </tr>
                            <tr>
                                <td style="width: 150px">Nombre Producto:</td>
                                <td style="width: 300px">
                                    <asp:TextBox ID="txtNProducto" CssClass="controlPersonalizado" runat="server" Width="280px"></asp:TextBox>
                                </td>
                                <td style="width: 150px">Registro Sanitario:</td>
                                <td>
                                    <asp:TextBox ID="txtCAuxiliar" CssClass="controlPersonalizado" runat="server" Width="280px"></asp:TextBox>
                                </td>
                            </tr>
                            <tr>
                                <td>Clasificación:</td>
                                <td style="width: 300px">
                                    <asp:DropDownList ID="ddlClasificacion" runat="server" AutoPostBack="True" OnSelectedIndexChanged="ddlClasificacion_SelectedIndexChanged">
                                    </asp:DropDownList>
                                </td>
                                <td style="width: 150px">Sub Clasificación:</td>
                                <td>
                                    <asp:DropDownList ID="ddlSubClasificacion" runat="server">
                                    </asp:DropDownList>
                                    <asp:Label ID="lblidSubClasificacion" runat="server" Visible="False"></asp:Label>
                                </td>
                            </tr>
                            <tr>
                                <td>Marca:</td>
                                <td style="width: 300px">
                                    <asp:DropDownList ID="ddlMarca" runat="server">
                                    </asp:DropDownList>
                                </td>
                                <td style="width: 150px">Porcentaje Impuesto:</td>
                                <td>
                                    <asp:DropDownList ID="ddlPorImp" runat="server">
                                    </asp:DropDownList>
                                </td>
                            </tr>
                            <tr>
                                <td>Código Impuestos:</td>
                                <td style="width: 300px">
                                    <asp:DropDownList ID="ddlCodImpProd" runat="server">
                                    </asp:DropDownList>
                                </td>
                                <td style="width: 150px">PVP unitario:</td>
                                <td>
                                    <asp:TextBox ID="txtVUnitario" CssClass="controlPersonalizado" runat="server"></asp:TextBox>
                                </td>
                            </tr>
                            <tr>
                                <td>Código Barras:</td>
                                <td colspan="3">
                                    <asp:TextBox ID="txtBarrasProd" runat="server" CssClass="controlPersonalizado" Width="100%" MaxLength="70"></asp:TextBox>
                                </td>
                            </tr>
                            <tr>
                                <td style="height: 36px">Observación:</td>
                                <td colspan="3" style="height: 36px">
                                    <asp:TextBox ID="txtObs" runat="server" TextMode="MultiLine" Width="100%"></asp:TextBox>
                                </td>
                            </tr>
                            <tr>
                                <td style="text-align: center" colspan="4">
                                    <asp:Button ID="btnGrabProd" runat="server" Text="Grabar" OnClick="btnGrabProd_Click" />
                                </td>
                            </tr>
                        </table>
                    </asp:Panel>

                </ContentTemplate>
            </telerik:RadWindow>
            <telerik:RadWindow ID="RadWindow1" runat="server" Height="500px" Modal="True" Width="1100px" Style="z-index: 9999">
                <ContentTemplate>
                    <table style="width: 90%; margin: 0 auto">
                        <tr>
                            <td>Proveedor:
                            </td>
                            <td>
                                <asp:Label ID="lblProveedor" runat="server"></asp:Label>

                            </td>
                        </tr>
                    </table>
                    <table style="width: 90%; margin: 0 auto">
                        <tr>
                            <td>
                                <asp:GridView ID="gvDetalle" runat="server" CellPadding="4" ForeColor="#333333" GridLines="None" OnRowDeleting="gvDetalle_RowDeleting" Width="100%" OnRowDataBound="gvDetalle_RowDataBound" OnSelectedIndexChanging="gvDetalle_SelectedIndexChanging">
                                    <AlternatingRowStyle BackColor="White" />
                                    <Columns>
                                        <asp:CommandField ShowSelectButton="True" SelectText="Actualizar" Visible="false" />
                                        <asp:CommandField ShowDeleteButton="True" Visible="false" DeleteText="Eliminar" />
                                        <asp:TemplateField HeaderText="Cuenta">
                                            <ItemTemplate>
                                                <telerik:RadAutoCompleteBox ID="txtCuentaDebe" runat="server" Culture="es-ES" DataSourceID="SqlDataSource6" DataTextField="cuenta" DataValueField="codigo" Width="300px" ZIndex="99999">
                                                </telerik:RadAutoCompleteBox>
                                            </ItemTemplate>
                                        </asp:TemplateField>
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
                        <tr>
                            <td style="text-align: center">
                                <asp:Button ID="btnActualizar" runat="server" Text="Actualizar" OnClick="btnActualizar_Click1" /></td>

                        </tr>
                    </table>
                </ContentTemplate>
            </telerik:RadWindow>
        </telerik:RadAjaxPanel>
    </div>

</asp:Content>
