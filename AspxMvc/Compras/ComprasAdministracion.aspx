<%@ Page Title="" Language="C#" LCID="1033" MasterPageFile="~/Site1.Master" AutoEventWireup="true" CodeBehind="ComprasAdministracion.aspx.cs" Inherits="AspxMvc.Compras.ComprasAdministracion" %>

<%@ Register Assembly="Telerik.Web.UI" Namespace="Telerik.Web.UI" TagPrefix="telerik" %>
<asp:Content ID="Content2" ContentPlaceHolderID="head" runat="Server">
    <script type="text/javascript">
        function validaAutoriza() {
            let aut = document.getElementById("<%= txtAutorizacion.ClientID %>").value;
            if (!(aut.length == 10 || aut.length == 49)) {
                alert('Autorización debe tener 10 o 49 dígitos');
                evt.preventDefault();
            }
        }
    </script>
    <style type="text/css">
        .auto-style4 {
            margin-bottom: 10px;
            width: 100%;
        }
    </style>
</asp:Content>
<asp:Content ID="Content1" ContentPlaceHolderID="MainContent" runat="server">
    <script type="text/javascript">
        function KeyDownHandler(btn) {
            if (event.keyCode == 13) {
                //alert('prueba');
                event.returnValue = false;
                event.cancel = true;
                // aca llamas al evento click del boton que queres que actue, en tu caso es como si apretara el boton de conseguir los datos.
                btn.click();
            }

        }
    </script>
    <script type="text/javascript">
        function validar() {

            if (document.getElementById('MainContent_ddltipId').value == "05" || document.getElementById('MainContent_ddltipId').value == "04") {
                var number = document.getElementById('MainContent_txtTIdentificacion').value;
                var cedula = number.substring(0, 10); //form.cedula.value;
                array = cedula.split("");
                num = ar
                ray.length;
                f (num >= 10) {
                    //if (num == 10) {
                    total = 0;
                    digito = (array[9] * 1);
                    for (i = 0; i < (num - 1); i++) {
                        mult = 0;
                        if ((i % 2) != 0) {
                            total = total + (array[i] * 1);
                        }
                        else {
                            mult = array[i] * 2;
                            if (mult > 9)
                                total = total + (mult - 9);
                            else
                                total = total + mult;
                        }
                    }
                    decena = total / 10;
                    decena = Math.floor(decena);
                    decena = (decena + 1) * 10;
                    final = (decena - total);
                    if ((final == 10 && digito == 0) || (final == digito)) {
                        if (number.length == 10) {
                            return true;
                        }
                    }

                    else {
                        alert("Verifique que la cédula o RUC sea correcto, de ser asi continue con el proceso.");
                        //document.getElementById('MainContent_txtTIdentificacion').value = '';

                        return false;
                    }


                    // }

                    var dto = number.length;
                    var valor;
                    var acu = 0;
                    for (var i = 0; i < dto; i++) {
                        valor = number.substring(i, i + 1);
                        if (valor == 0 || valor == 1 || valor == 2 || valor == 3 || valor == 4 || valor == 5 || valor == 6 || valor == 7 || valor == 8 || valor == 9) {
                            acu = acu + 1;
                        }
                    }
                    if (acu == dto) {
                        while (number.substring(10, 13) != "001") {
                            //alert('Los tres últimos dígitos no tienen el código del RUC 001.');
                            alert('Verifique que la cédula o RUC sea correcto, de ser asi continue con el proceso.');

                            //document.getElementById('MainContent_txtTIdentificacion').value = '';

                            return false;
                        }
                        while (number.substring(0, 2) > 24) {
                            //alert('Los dos primeros dígitos no pueden ser mayores a 24.');
                            alert('RUC incorrecto');
                            //document.getElementById('MainContent_txtTIdentificacion').value = '';

                            return false;
                        }

                    }
                }
                else {
                    alert("Verifique que la cédula o RUC sea correcto, de ser asi continue con el proceso.");
                    //document.getElementById('MainContent_txtTIdentificacion').value = '';

                    return false;
                }
            }
        }


    </script>
    <script type="text/javascript">
        function validarNro(e) {
            var key;
            if (window.event) // IE
            {
                key = e.keyCode;
            }
            else if (e.which) // Netscape/Firefox/Opera
            {
                key = e.which;
            }

            if (key < 48 || key > 57) {
                if (key == 46 || key == 8) // Detectar . (punto) y backspace (retroceso)
                { return true; }
                else { return false; }
            }
            return true;
        }
    </script>
    <script type="text/javascript">
        function calculaDetalle() {
            var precio = parseFloat(document.getElementById('MainContent_txtPrecio').value);
            var cantidad = document.getElementById('MainContent_txtCantidad').value;
            var descuento = document.getElementById('MainContent_txtDescuento').value;
            var tipoDescuento = document.getElementById('MainContent_rdbPorcentaje');
            var tipo = document.getElementById('MainContent_rdbValor');
            var ivaPorc = $("#MainContent_txtVIva option:selected").text()
            var mult;
            if (isNaN(precio)) {
                precio = 0;
                document.getElementById('MainContent_txtPrecio').value = 0;
            }
            if (isNaN(cantidad)) {
                cantidad = 0;
                document.getElementById('MainContent_txtCantidad').value = 0;
            }
            if (isNaN(descuento)) {
                descuento = 0;
                document.getElementById('MainContent_txtDescuento').value = 0;
            }
            if (tipoDescuento.checked) {

                mult = (precio * cantidad - precio * cantidad * descuento / 100);
            }
            if (tipo.checked) {

                mult = precio * cantidad - descuento;
            }
            document.getElementById('MainContent_txtIva').value = (Number(mult) * Number(ivaPorc) / 100).toFixed(2);
            document.getElementById('MainContent_txtTotal').value = mult.toFixed(2);
            mult = Number(mult) + Number(mult) * Number(ivaPorc) / 100;
            document.getElementById('MainContent_txtValorTotal').value = mult.toFixed(2);
        }

    </script>
    <script type="text/javascript">
        function calculaDetalleIva() {
            var precio = parseFloat(document.getElementById('MainContent_txtPrecio').value);
            var cantidad = document.getElementById('MainContent_txtCantidad').value;
            var descuento = document.getElementById('MainContent_txtDescuento').value;
            var tipoDescuento = document.getElementById('MainContent_rdbPorcentaje');
            var tipo = document.getElementById('MainContent_rdbValor');
            var iva = document.getElementById('MainContent_txtIva').value;
            var mult;
            if (isNaN(precio)) {
                precio = 0;
                document.getElementById('MainContent_txtPrecio').value = 0;
            }
            if (isNaN(cantidad)) {
                cantidad = 0;
                document.getElementById('MainContent_txtCantidad').value = 0;
            }
            if (isNaN(descuento)) {
                descuento = 0;
                document.getElementById('MainContent_txtDescuento').value = 0;
            }
            if (tipoDescuento.checked) {

                mult = (precio * cantidad - precio * cantidad * descuento / 100);
            }
            if (tipo.checked) {

                mult = precio * cantidad - descuento;
            }
            document.getElementById('MainContent_txtTotal').value = mult.toFixed(2);
            mult = Number(mult) + Number(iva);
            document.getElementById('MainContent_txtValorTotal').value = mult.toFixed(2);
        }

    </script>
    <telerik:RadAjaxManager ID="RadAjaxManager1" runat="server">
    </telerik:RadAjaxManager>
    <telerik:RadAjaxLoadingPanel ID="RadAjaxLoadingPanel1" runat="server" Skin="Default"></telerik:RadAjaxLoadingPanel>
         <table style="margin: 0 auto; width: 100%">

            <tr>
                <td class="bottom-border text-center" style="height: 42px">
                    <h2 style="color: #1B649B">INGRESO DOCUMENTO DE COMPRA</h2>
                </td>

            </tr>
        </table>
        <table class="auto-style4">
            <tr>
                <td style="width: 25%; font-weight: bold">
                Seleccione archivo XML:</td>
                <td style="width: 30%">
                    <asp:FileUpload ID="fluSinOrdenXml" runat="server"/></td>
                <td>
                    <asp:Label ID="lblUrl" runat="server" Visible="False"></asp:Label>
                </td>
                <td><asp:Button ID="BtnAceptar" runat="server" Text="Aceptar" OnClick="BtnAceptar_Click" /></td>
            </tr>
            </table>
    <telerik:RadAjaxPanel ID="RadAjaxPanel1" runat="server" Width="100%" LoadingPanelID="RadAjaxLoadingPanel1">
        <table class="auto-style4">
             <tr>
                <td style="width: 25%; font-weight: bold">Ingrese la clave de acceso de la factura:</td>
                <td colspan="2">

                    <asp:TextBox ID="txtClaveAcceso" CssClass="controlPersonalizado" runat="server" requerid="" Width="70%"></asp:TextBox>
                    <asp:Button ID="btnAceptarXml" runat="server" OnClick="btnAceptarXml_Click" Text="Aceptar" />
                </td>
            </tr>
        </table>
        <asp:Panel ID="pnlOrdenes" runat="server" Visible ="false">
            <table style="width: 100%" class="margin-bottom-10" data-filtros-auto="1">
                <tr>
                    <td colspan="4">
                        <h2 class="bottom-border">Buscar ordenes de compra autorizadas:  </h2>
                        <asp:Label runat="server" ID="lblidOrdCompra" Visible="false"></asp:Label>
                        <asp:Label runat="server" ID="lbltipoOrd" Visible="false"></asp:Label>
                    </td>
                </tr>
                <tr>
                    <td>Fecha de registro (desde): 
                    </td>
                    <td>
                        <telerik:RadDatePicker runat="server" ID="fechaDesde" DateInput-DateFormat="dd/MM/yyyy" DateInput-DisplayDateFormat="dd/MM/yyyy"></telerik:RadDatePicker>
                    </td>
                    <td>Fecha de registro (hasta):
                    </td>
                    <td>
                        <telerik:RadDatePicker runat="server" ID="fechaHasta" DateInput-DateFormat="dd/MM/yyyy" DateInput-DisplayDateFormat="dd/MM/yyyy"></telerik:RadDatePicker>
                    </td>
                    <tr>
                        <td colspan="4" style="text-align: center">
                            <asp:Button runat="server" ID="btnConsultar" Text="Consultar" CssClass="btn btn-info" OnClick="btnConsultar_Click" data-consultar-auto="1" CausesValidation="false" />
                        </td>
                    </tr>
                <tr>
                    <td colspan="4">
                        <telerik:RadGrid runat="server" ID="GrProductosConsensados" RenderMode="Lightweight" Skin="Default" OnItemCommand="GrProductosConsensados_ItemCommand">

                            <MasterTableView AutoGenerateColumns="False" DataKeyNames="id">

                                <Columns>

                                    <telerik:GridButtonColumn ButtonType="LinkButton" CommandName="Retenciones" Exportable="false"
                                        ImageUrl="assets/img/insert.gif" Text="Seleccionar"
                                        UniqueName="RetencionesColumn" Resizable="false">
                                    </telerik:GridButtonColumn>

                                    <telerik:GridTemplateColumn SortExpression="id" DataField="id" HeaderText="ID">
                                        <ItemTemplate>
                                            <telerik:RadLabel RenderMode="Lightweight" ID="ID" runat="server" Text='<%# DataBinder.Eval(Container, "DataItem.id") %>'>
                                            </telerik:RadLabel>
                                        </ItemTemplate>
                                    </telerik:GridTemplateColumn>

                                    <telerik:GridTemplateColumn SortExpression="ruc" DataField="ruc" HeaderText="RUC">
                                        <ItemTemplate>
                                            <telerik:RadLabel RenderMode="Lightweight" ID="ruc" runat="server" Text='<%# DataBinder.Eval(Container, "DataItem.ruc") %>'>
                                            </telerik:RadLabel>
                                        </ItemTemplate>
                                    </telerik:GridTemplateColumn>

                                    <telerik:GridTemplateColumn SortExpression="proveedor" DataField="proveedor" HeaderText="Proveedor">
                                        <ItemTemplate>
                                            <telerik:RadLabel RenderMode="Lightweight" ID="proveedor" runat="server" Text='<%# DataBinder.Eval(Container, "DataItem.proveedor") %>'>
                                            </telerik:RadLabel>
                                        </ItemTemplate>
                                    </telerik:GridTemplateColumn>

                                    <telerik:GridTemplateColumn SortExpression="total" DataField="total" HeaderText="total">
                                        <ItemTemplate>
                                            <telerik:RadLabel RenderMode="Lightweight" ID="total" runat="server" Text='<%# DataBinder.Eval(Container, "DataItem.total") %>'>
                                            </telerik:RadLabel>
                                        </ItemTemplate>
                                    </telerik:GridTemplateColumn>


                                    <telerik:GridTemplateColumn SortExpression="fecha" DataField="fecha" HeaderText="fecha">
                                        <ItemTemplate>
                                            <telerik:RadLabel RenderMode="Lightweight" ID="fecha" runat="server" Text='<%# DataBinder.Eval(Container, "DataItem.fecha") %>'>
                                            </telerik:RadLabel>
                                        </ItemTemplate>
                                    </telerik:GridTemplateColumn>
                                    <telerik:GridTemplateColumn SortExpression="Xml" DataField="Xml" HeaderText="Subir Xml">
                                        <ItemTemplate>
                                            <asp:FileUpload ID="fluXml" runat="server" />
                                        </ItemTemplate>
                                    </telerik:GridTemplateColumn>

                                </Columns>

                            </MasterTableView>

                        </telerik:RadGrid>


                    </td>

                </tr>
            </table>
        </asp:Panel>
        <%--onchange ="descuento()" --%>

        <table style="margin: 0 auto; width: 100%">

            <tr>
                <td style="width:10%">Buscar por:</td>
                <td style="width:20%">
                    <asp:DropDownList ID="cbx_opcion" runat="server" Width="100%">
                        <asp:ListItem Value="N">NOMBRE / RAZÓN SOCIAL</asp:ListItem>
                        <asp:ListItem Value="C">CÉDULA/RUC</asp:ListItem>
                    </asp:DropDownList>
                    &nbsp;<asp:Button ID="btnNuevoProv" runat="server" CausesValidation="False" CssClass="btn btn-primary" Text="Nuevo Proveedor" OnClick="btnNuevoProv_Click" />
                </td>
                <td colspan="2">
                    <telerik:RadAutoCompleteBox ID="txtNCliente" runat="server" Culture="es-ES" DataSourceID="SqlDataSource1" DataTextField="nombre" DataValueField="idProveedor" EmptyMessage="Seleccione proveedor" OnDataSourceSelect="txtNCliente_DataSourceSelect1" OnEntryAdded="txtNCliente_EntryAdded1" Width="100%" Skin="Windows7">
                    </telerik:RadAutoCompleteBox>
                    <asp:SqlDataSource ID="SqlDataSource1" runat="server" ConnectionString="<%$ ConnectionStrings:DB_9AE444_facturacionAvConnectionString %>" SelectCommand="SELECT [idProveedor], [nombre] FROM [PROVEEDORES]"></asp:SqlDataSource>

                </td>
            </tr>
            <tr>
                <td colspan="4" class="text-center label-info">
                    <h3 class="label label-info">Datos del Proveedor</h3>

                </td>
            </tr>

            <tr>

                <td>N° Id.:</td>
                <td>
                    <asp:TextBox ID="txtTIdentificacion" runat="server" AutoPostBack="True" CssClass="controlPersonalizado" MaxLength="13" OnTextChanged="txtTIdentificacion_TextChanged" TabIndex="0" Width="150px"></asp:TextBox>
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
                <td>Saldo:</td>
                <td>
                    <asp:TextBox ID="tatSaldo" runat="server" CssClass="controlPersonalizado" TabIndex="0" Width="100px"></asp:TextBox>
                </td>
                <td>&nbsp;</td>
                <td>&nbsp;</td>
            </tr>
        </table>
        <table style="margin: 0 auto; width: 100%">
            <%--onchange ="descuento()" --%>
            <tr>
                <td class="text-center label-info" colspan="4">
                    <h3 class="label label-info">Datos de la Factura</h3>
                </td>
            </tr>
            <tr>

                <td>Tipo de documento:</td>
                <td>
                    <asp:DropDownList ID="ddlTipoDocumento" runat="server" DataSourceID="SqlDataSource3" DataTextField="descripcion" DataValueField="id" AutoPostBack="True" OnSelectedIndexChanged="ddlTipoDocumento_SelectedIndexChanged">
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
                    <asp:TextBox ID="txtAutorizacion" runat="server" CssClass="controlPersonalizado" TabIndex="0" Width="100%" MaxLength="49" ></asp:TextBox><%--onchange="validaAutoriza()"--%>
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
                    <asp:TextBox ID="txtDiasPlazo" runat="server" CssClass="controlPersonalizado" Width="30px" AutoPostBack="True" OnTextChanged="txtDiasPlazo_TextChanged"></asp:TextBox>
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
        <table style="text-align: center; width: 100%; font-size: 12px">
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
                    <asp:TextBox ID="txtBarras" runat="server" AutoPostBack="True" CssClass="controlPersonalizado" OnTextChanged="txtBarras_TextChanged" Visible="False"></asp:TextBox>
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
                    <asp:Button ID="Button6" runat="server" OnClick="Button6_Click" Text="Nuevo" />
                    <telerik:RadAutoCompleteBox ID="txtDescripcion" CssClass="controlPersonalizado" runat="server" DataSourceID="SqlDataSource2"
                        DataTextField="caracteristicas" DataValueField="codigo" RenderMode="Lightweight" Width="250px" Style="height: 25px" OnDataSourceSelect="txtDescripcion_DataSourceSelect" OnEntryAdded="txtDescripcion_EntryAdded" OnEntryRemoved="txtDescripcion_EntryRemoved" Font-Size="12px" Skin="Windows7">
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

                    <telerik:RadButton ID="RadButton1" runat="server" CausesValidation="False" OnClick="RadButton1_Click" Text="Agregar">
                    </telerik:RadButton>

                    <asp:DropDownList ID="ddlCodImp" runat="server" Visible="False">
                    </asp:DropDownList>
                </td>
            </tr>

            <tr>
                <td colspan="10">                   
                    <asp:Label ID="lblObsProd" runat="server" ForeColor="Red"></asp:Label></td>
            </tr>
            <tr>
                <td colspan="10">
                    <asp:GridView ID="gvDetalle" runat="server" CellPadding="4" ForeColor="#333333" GridLines="None" OnRowDeleting="gvDetalle_RowDeleting" Width="100%" OnRowDataBound="gvDetalle_RowDataBound">
                        <AlternatingRowStyle BackColor="White" />
                        <Columns>
                            <asp:CommandField ShowDeleteButton="True" />
                            <%-- <asp:TemplateField HeaderText="Lote" Visible ="false">
                            <ItemTemplate>
                                <asp:TextBox ID="txtLoteGrd" runat="server" Text='<%# Bind("Lote") %>'></asp:TextBox>
                            </ItemTemplate>
                        </asp:TemplateField>--%>
                            <asp:TemplateField HeaderText="Fecha Caduca" Visible="false">
                                <ItemTemplate>
                                    <%--<telerik:RadDatePicker ID="txtFechaCaducaGrd" runat="server" Culture="es-ES" DbSelectedDate='<%# Bind("fechaCaduca") %>' Width="120px"></telerik:RadDatePicker>--%>
                                </ItemTemplate>
                            </asp:TemplateField>
                            <asp:TemplateField HeaderText="Cuenta">
                                <ItemTemplate>
                                    <telerik:RadAutoCompleteBox ID="txtCuentaDebe" runat="server" Culture="es-ES" DataSourceID="SqlDataSource6" DataTextField="cuenta" DataValueField="codigo" Width="300px">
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

        </table>
        <div class="row" style="height: 10px"></div>
        <table style="width: 100%">
            
            <tr>
                <td class="auto-style1">Detalle:</td>
                <td>
                    <asp:TextBox ID="tdtDetalle" runat="server" CssClass="controlPersonalizado" TabIndex="0" Width="100%" Height="50px" TextMode="MultiLine"></asp:TextBox>
                </td>
                <td>Subtotal IVA%:</td>
                <td>
                    <asp:TextBox ID="txtST12" runat="server" CssClass="controlPersonalizado"></asp:TextBox>
                </td>
            </tr>
            <tr>
                <td class="auto-style1">Forma de Pago:</td>
                <td>
                    <asp:DropDownList ID="ddlTipoPago" runat="server">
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
                    <asp:SqlDataSource ID="SqlDataSource6" runat="server" ConnectionString="<%$ ConnectionStrings:TFacturacionConnectionString1 %>" SelectCommand="SELECT       codigo, codigo + ' ' + cuenta as cuenta
FROM            CONTPLANCUENTAS"></asp:SqlDataSource>
                </td>
                <td>Dscto:<asp:RadioButton ID="rdbDsctPorcTotal" runat="server" Font-Size="8pt" GroupName="7" Text="%" />
                    <asp:RadioButton ID="rdbDsctValTotal" runat="server" Checked="True" Font-Size="8pt" GroupName="7" Text="$" />
                </td>
                <td>
                    <asp:TextBox ID="txtTDescuento" runat="server" AutoPostBack="True" CssClass="controlPersonalizado" OnTextChanged="txtTDescuento_TextChanged"></asp:TextBox>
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
                    <asp:LinkButton ID="lnkRetenciones" runat="server" OnClick="lnkRetenciones_Click" Visible="False">Agregar Retencion</asp:LinkButton>
                </td>
                <td>Valor Total:</td>
                <td>
                    <asp:TextBox ID="txtVTotal" runat="server" CssClass="controlPersonalizado"></asp:TextBox>
                </td>
            </tr>
            <tr>
                <td class="auto-style1">&nbsp;</td>
                <td>
                    <asp:DropDownList ID="ddlBodega" runat="server" Visible="False">
                    </asp:DropDownList>
                </td>
                <td>&nbsp;</td>
                <td>&nbsp;</td>
            </tr>
            <tr>
                <td class="auto-style1">Nº. Cuotas:</td>
                <td>
                    <asp:TextBox ID="txtNumCuotas" runat="server" AutoPostBack="True" CssClass="controlPersonalizado" OnTextChanged="txtNumCuotas_TextChanged" Width="30px">1</asp:TextBox>
                </td>
                <td>&nbsp;</td>
                <td>&nbsp;</td>
            </tr>
            <tr>
                <td class="auto-style1">
                    <asp:CheckBox ID="chkReembolsos" runat="server" Text="Reembolsos" visible="false"/>
                </td>
                <td colspan="3">

                    <asp:Panel ID="Panel2" runat="server" Visible ="false">

                    <table style="width:100%;">
                        <tr>
                            <td>Proveedor:</td>
                            <td>
                                <telerik:RadAutoCompleteBox ID="txtProvReem" runat="server" Culture="es-ES" DataSourceID="SqlDataSource1" DataTextField="nombre" DataValueField="idProveedor" EmptyMessage="Seleccione proveedor" OnDataSourceSelect="txtNCliente_DataSourceSelect1" OnEntryAdded="txtNCliente_EntryAdded1" Skin="Windows7" Width="100%">
                                </telerik:RadAutoCompleteBox>
                            </td>
                            <td>Cod Pais:</td>
                            <td>
                                <asp:TextBox ID="txtCodPaisReem" runat="server" MaxLength="3" Width="30px">593</asp:TextBox>
                            </td>
                            <td>Serie:</td>
                            <td>
                                <asp:TextBox ID="txtEstReem" runat="server" MaxLength="3" Width="30px"></asp:TextBox>
                                -<asp:TextBox ID="txtPtoReem" runat="server" MaxLength="3" Width="30px"></asp:TextBox>
                            </td>
                            <td>No. Doc:</td>
                            <td>
                                <asp:TextBox ID="txtSecReem" runat="server" Width="80px"></asp:TextBox>
                            </td>
                            <td>&nbsp;</td>
                        </tr>
                        <tr>
                            <td>Autorización:</td>
                            <td>
                                <asp:TextBox ID="txtAutReem" runat="server" MaxLength="49" Width="395px"></asp:TextBox>
                            </td>
                            <td>Base 0%</td>
                            <td>
                                <asp:TextBox ID="txtBase0Reem" runat="server" Width="60px"></asp:TextBox>
                            </td>
                            <td>Base 12%</td>
                            <td>
                                <asp:TextBox ID="txtBase12Reem" runat="server" Width="60px"></asp:TextBox>
                            </td>
                            <td>Fecha:</td>
                            <td>
                                <telerik:RadDatePicker ID="txtFechaReem" runat="server" DateInput-DateFormat="dd/MM/yyyy" DateInput-DisplayDateFormat="dd/MM/yyyy" Width="120px">
                                </telerik:RadDatePicker>
                            </td>
                            <td>
                                <asp:ImageButton ID="imgAgregarReem" runat="server" Height="25px" ImageUrl="~/imagenes/agregar.png" Width="25px" OnClick="imgAgregarReem_Click" />
                            </td>
                        </tr>
                        <tr>
                            <td>Iva:</td>
                            <td>
                                <asp:TextBox ID="txtIvaReem" runat="server" Width="60px"></asp:TextBox>
                            </td>
                            <td>Total:</td>
                            <td>
                                <asp:TextBox ID="txtTotalReem" runat="server" Width="60px"></asp:TextBox>
                            </td>
                            <td>Tipo Documento:</td>
                            <td>
                                <asp:DropDownList ID="ddlTipoDocReem" runat="server">
                                </asp:DropDownList>
                            </td>
                            <td>Tipo Proveedor:</td>
                            <td>
                                <asp:DropDownList ID="ddlTipoProveedorReem" runat="server">
                                </asp:DropDownList>
                            </td>
                            <td>&nbsp;</td>
                        </tr>
                        <tr>
                            <td colspan="9">
                                <asp:GridView ID="GridView1" runat="server" Width="100%">
                                    <Columns>
                                        <asp:CommandField ShowDeleteButton="True" />
                                    </Columns>
                                </asp:GridView>
                            </td>
                        </tr>
                    </table>

               </asp:Panel>

                </td>
            </tr>
            <tr>
                <td colspan="4" style="text-align: center">
                    <asp:Button ID="btnGrabar" CssClass="btn btn-primary" runat="server" Text="Grabar" OnClick="btnGrabar_Click" TabIndex="0"  /><%--OnClientClick="validaAutoriza()"--%>
                    &nbsp;&nbsp;&nbsp;
                <asp:Button ID="btnLimpiar" runat="server" OnClick="btnLimpiar_Click" Text="Nuevo" CausesValidation="False" CssClass="btn btn-primary" />
                    &nbsp;&nbsp;
                    <asp:Button ID="btnImpresion" runat="server" CausesValidation="False" CssClass="btn btn-primary" OnClick="btnImpresion_Click" Text="Imprimir liquidación" />
                    <br />

                </td>
            </tr>
        </table>

        <telerik:RadWindow RenderMode="Lightweight" ID="RadWindow1" runat="server"
            Width="1000px" Height="700px" Modal="true" Style="z-index: 9000;">
            <ContentTemplate>
                <asp:Panel ID="pnlRete" runat="server">
                    <table style="width: 100%">
                        <tr>
                            <td class="bottom-border text-center">
                                <h2 style="color: #1B649B">IVA Y RETENCIONES DE COMPRAS
                        <asp:Label runat="server" ID="lblNuevoAsiento" Visible="false"></asp:Label>
                                </h2>
                            </td>
                        </tr>
                    </table>

                    <table style="width: 100%; margin-top: 10px;">
                        <tr>
                            <td align="center" class="text-center label-info" colspan="4">
                                <h5><strong>GENERAR RETENCIONES</strong> </h5>
                            </td>
                        </tr>
                        <tr>
                            <td colspan="4">
                                <asp:Label ID="lblMensaje" runat="server" Font-Size="Medium" ForeColor="Red"></asp:Label>
                                <asp:Label ID="lblNumSri" runat="server" Visible="False"></asp:Label>
                                <asp:Label ID="lblCAcceso" runat="server" Visible="False"></asp:Label>
                                <asp:Label ID="lblIdReteInfo" runat="server" Visible="False"></asp:Label>
                            </td>
                        </tr>
                        <tr>
                            <td>Nùmero:</td>
                            <td>
                                <asp:TextBox ID="lblSerie" runat="server" Enabled="False" Width="70px"></asp:TextBox>
                                <asp:TextBox ID="txtNroComprob" runat="server" Enabled="False"></asp:TextBox></td>
                            <asp:Label ID="lblClave" runat="server" Visible="False"></asp:Label>
                            <td>Fecha de Emisión:</td>
                            <td>
                                <telerik:RadDatePicker ID="txtFecha" runat="server" Culture="es-ES">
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
                            <td>Periodo Fiscal:</td>
                            <td>mes:
                            <asp:TextBox ID="txtmes" runat="server" Width="50px"></asp:TextBox>
                                &nbsp;&nbsp;
                año:
                            <asp:TextBox ID="txtanio" runat="server" Width="50px"></asp:TextBox>
                            </td>
                            <td>Número Contribuyente (Opcional):</td>
                            <td>
                                <asp:TextBox ID="txtNumCont" runat="server"></asp:TextBox>
                            </td>
                        </tr>
                        <tr>
                            <td>Subtotal: </td>
                            <td>
                                <asp:Label ID="lblSubtotal" runat="server"></asp:Label>
                            </td>
                            <td>Valor IVA:</td>
                            <td>
                                <asp:Label ID="lblValorIvaR" runat="server"></asp:Label>
                            </td>
                        </tr>
                        <tr>
                            <td>EstadoSRI:</td>
                            <td>
                                <asp:Label ID="lblEstadoSRI" runat="server"></asp:Label>
                            </td>
                            <td>&nbsp;</td>
                            <td>&nbsp;</td>
                        </tr>
                    </table>
                    <table style="width: 100%; margin-top: 10px;">
                        <tr>

                            <td style="width: 20%">Buscar tipo de retención:
                            </td>
                            <td style="width: 20%">
                                <asp:CheckBox ID="chkRenta" runat="server" Text="RENTA" AutoPostBack="True" OnCheckedChanged="chkRenta_CheckedChanged" /><asp:CheckBox ID="chkIva" runat="server" Text="IVA" AutoPostBack="True" OnCheckedChanged="chkIva_CheckedChanged" /></td>
                            <td>
                                <telerik:RadAutoCompleteBox ID="radAutoComplete1" runat="server" Width="100%" DataSourceID="SqlDataSource4" DataTextField="RT1_DES" DataValueField="RT1_ID" ZIndex="10001" DropDownWidth="70%" OnDataSourceSelect="radAutoComplete1_DataSourceSelect" OnEntryAdded="radAutoComplete1_EntryAdded"></telerik:RadAutoCompleteBox>
                                <asp:SqlDataSource ID="SqlDataSource4" runat="server" ConnectionString="<%$ ConnectionStrings:DB_9AE444_facturacionAvConnectionString %>" SelectCommand="SELECT COMPRASRETPARAMETROS.RT1_ID, RT1_DES FROM COMPRASRETPARAMETROS WHERE RT1_EST = 'S'" ProviderName="<%$ ConnectionStrings:DB_9AE444_facturacionAvConnectionString.ProviderName %>"></asp:SqlDataSource>
                            </td>
                        </tr>
                        <tr>
                            <td>Valor:</td>
                            <td>
                                <asp:TextBox runat="server" ID="txtValor" Width="100"></asp:TextBox>
                            </td>
                            <td>
                                <asp:Button runat="server" ID="btnAgregarRetencion" Text="Agregar" OnClick="btnAgregarRetencion_Click" />
                                &nbsp;
                            <asp:Button runat="server" ID="btnEnviarSri" Text="Enviar SRI" OnClick="btnEnviarSri_Click" />
                            </td>
                        </tr>
                    </table>
                    <table style="width: 100%; margin-top: 10px;">
                        <tr>

                            <td>

                                <telerik:RadGrid runat="server" ID="RadGridRetenciones" OnItemCommand="RadGridRetenciones_ItemCommand">

                                    <MasterTableView>
                                        <Columns>

                                            <telerik:GridButtonColumn ButtonType="LinkButton" CommandName="Delete" Exportable="false"
                                                ImageUrl="assets/img/insert.gif" Text="Eliminar"
                                                UniqueName="DeleteColumn" Resizable="false">
                                            </telerik:GridButtonColumn>


                                        </Columns>

                                    </MasterTableView>

                                </telerik:RadGrid>


                            </td>

                        </tr>

                    </table>




                    <asp:Panel runat="server" ID="pnlIVA" Visible="false">
                        <table style="width: 100%">
                            <tr>
                                <td align="center" class="text-center label-info">
                                    <h5><strong>GENERAR IVA</strong> </h5>
                                </td>
                            </tr>
                            <tr>
                                <td>
                                    <asp:Label ID="lblDesglose" runat="server" Font-Size="Medium" ForeColor="Red"></asp:Label>
                                </td>
                            </tr>
                            <tr>
                                <td>
                                    <telerik:RadGrid runat="server" ID="grdIVA" CssClass="table-condensed" HeaderStyle-BackColor="">

                                        <GroupingSettings CollapseAllTooltip="Collapse all groups" />
                                        <MasterTableView AutoGenerateColumns="False" DataKeyNames="id" UseAllDataFields="true">
                                            <CommandItemSettings ShowAddNewRecordButton="False" ShowExportToExcelButton="True" ShowRefreshButton="False" />
                                            <Columns>
                                                <telerik:GridTemplateColumn DataField="id" HeaderText="ID" SortExpression="id">
                                                    <ItemTemplate>
                                                        <telerik:RadLabel ID="IDgrdIva" runat="server" RenderMode="Lightweight" Text='<%# DataBinder.Eval(Container, "DataItem.id") %>' Width="80px">
                                                        </telerik:RadLabel>
                                                    </ItemTemplate>
                                                </telerik:GridTemplateColumn>
                                                <telerik:GridTemplateColumn DataField="descripcion" HeaderText="Descripcion" SortExpression="descripcion">
                                                    <ItemTemplate>
                                                        <telerik:RadLabel ID="descripciongrdIva" runat="server" RenderMode="Lightweight" Text='<%# DataBinder.Eval(Container, "DataItem.descripcion") %>' Width="150px">
                                                        </telerik:RadLabel>
                                                    </ItemTemplate>
                                                </telerik:GridTemplateColumn>
                                                <telerik:GridTemplateColumn DataField="valor" HeaderText="Valor" SortExpression="valor">
                                                    <ItemTemplate>
                                                        <telerik:RadTextBox ID="valorgrdIva" runat="server" AutoPostBack="true" OnTextChanged="valor_TextChanged" InputType="Number" RenderMode="Lightweight" Text='<%# DataBinder.Eval(Container, "DataItem.valor") %>' Width="150px">
                                                        </telerik:RadTextBox>
                                                    </ItemTemplate>
                                                </telerik:GridTemplateColumn>
                                            </Columns>
                                        </MasterTableView>

                                    </telerik:RadGrid>

                                </td>

                            </tr>



                        </table>

                        <div style="text-align: center">
                            <asp:Button runat="server" ID="btnGrabaIva" CssClass="btn btn-default" Text="Grabar" OnClick="btnGrabaIva_Click" />
                        </div>
                    </asp:Panel>


                </asp:Panel>

                <asp:Panel ID="pnlCuotas" runat="server">
                    <table style="width: 50%; margin: 0 auto">
                        <tr>
                            <td colspan="2" class="bottom-border text-center" style="height: 42px">
                                <h2 style="color: #1B649B">CUOTAS</h2>
                            </td>
                        </tr>
                        <tr>
                            <td>Nº Cuotas:</td>
                            <td>
                                <asp:Label ID="lblCuotasNum" runat="server"></asp:Label>
                            </td>
                        </tr>
                        <tr>
                            <td>Fecha pago:</td>
                            <td>
                                <telerik:RadDatePicker ID="txtFechaCuotas" runat="server" ZIndex="9001">
                                </telerik:RadDatePicker>

                            </td>
                        </tr>
                        <tr>
                            <td>Valor:</td>
                            <td>

                                <asp:TextBox ID="txtCuotas" runat="server" CssClass="controlPersonalizado"></asp:TextBox>

                            </td>
                        </tr>
                        <tr>
                            <td>Retención:</td>
                            <td>
                                <asp:Label ID="lblCuotasRete" runat="server"></asp:Label>
                            </td>
                        </tr>
                        <tr>
                            <td>Saldo:</td>
                            <td>
                                <asp:Label ID="lblSaldoCuotas" runat="server"></asp:Label>
                            </td>
                        </tr>

                        <tr>
                            <td colspan="2" style="height: 40px; text-align: center">
                                <asp:Button ID="Button1" class="btn btn-primary" runat="server" Text="Ingresar" OnClick="Button1_Click" />
                            </td>
                        </tr>
                        <tr>
                            <td colspan="2" class="text-center label-info">
                                <h3 class="label label-info">REGISTROS INGRESADOS</h3>
                            </td>
                        </tr>
                        <tr>
                            <td colspan="2">
                                <telerik:RadGrid ID="grdCuotas" runat="server" AutoGenerateDeleteColumn="True" Culture="es-ES">
                                    <GroupingSettings CollapseAllTooltip="Collapse all groups" />
                                    <MasterTableView AllowAutomaticDeletes="True">
                                    </MasterTableView>
                                </telerik:RadGrid>
                            </td>
                        </tr>

                    </table>
                </asp:Panel>
                <div style="text-align: center">

                    <asp:Button runat="server" ID="Button7" Text="×" CssClass="app-dialog-close" aria-label="Cerrar" ToolTip="Cerrar" />

                </div>
            </ContentTemplate>
        </telerik:RadWindow>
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

                                            <telerik:GridBoundColumn DataField="BaseImponible" FilterControlAltText="Filter BaseImponible column" HeaderText="BaseImponible" SortExpression="BaseImponible" UniqueName="BaseImponible" Display="false">
                                            </telerik:GridBoundColumn>
                                            <telerik:GridBoundColumn DataField="Cantidad" FilterControlAltText="Filter Cantidad column" HeaderText="Cantidad" SortExpression="Cantidad" UniqueName="Cantidad" Display="false">
                                            </telerik:GridBoundColumn>
                                            <telerik:GridBoundColumn DataField="Codigoprincipal" FilterControlAltText="Filter Codigoprincipal column" HeaderText="Codigoprincipal" SortExpression="Codigoprincipal" UniqueName="Codigoprincipal" Display="false">
                                            </telerik:GridBoundColumn>
                                            <telerik:GridBoundColumn DataField="Descripcion" FilterControlAltText="Filter Descripcion column" HeaderText="Descripcion" SortExpression="Descripcion" UniqueName="Descripcion">
                                            </telerik:GridBoundColumn>
                                            <telerik:GridBoundColumn DataField="Descuento" FilterControlAltText="Filter Descuento column" HeaderText="Descuento por" SortExpression="Descuento" UniqueName="Descuento" Display="false">
                                            </telerik:GridBoundColumn>
                                            <telerik:GridBoundColumn DataField="PrecioTotalSinImpuesto" FilterControlAltText="Filter PrecioTotalSinImpuesto column" HeaderText="PrecioTotalSinImpuesto" SortExpression="PrecioTotalSinImpuesto" UniqueName="PrecioTotalSinImpuesto" Display="false">
                                            </telerik:GridBoundColumn>
                                            <telerik:GridBoundColumn DataField="PrecioUnitario" FilterControlAltText="Filter PrecioUnitario column" HeaderText="PrecioUnitario" SortExpression="PrecioUnitario" UniqueName="PrecioUnitario">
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

        <telerik:RadWindow ID="rdwProv" runat="server" Height="500px" Modal="True" Width="1100px" Style="z-index: 9999">
            <ContentTemplate>
                <table style="width: 95%; margin: 0 auto">
                    <tr>
                        <td colspan="4" class="bottom-border text-center">
                            <h2 style="color: #1B649B">Nuevo Proveedor</h2>
                        </td>
                    </tr>
                    <tr>
                        <td>RUC:</td>
                        <td>
                            <asp:TextBox CssClass="controlPersonalizado" ID="txtRuc" runat="server" Width="300"></asp:TextBox>
                        </td>
                        <td>&nbsp;</td>
                        <td>&nbsp;</td>
                    </tr>
                    <tr>
                        <td>Razón Social:</td>
                        <td>
                            <asp:TextBox ID="txtRazon" CssClass="controlPersonalizado" runat="server" Width="300"></asp:TextBox>
                        </td>
                        <td>Nombre comercial:</td>
                        <td>
                            <asp:TextBox ID="txtNomComercial" CssClass="controlPersonalizado" runat="server" Width="300"></asp:TextBox>
                        </td>
                    </tr>
                    <tr>
                        <td>Dirección:</td>
                        <td>
                            <asp:TextBox ID="txtDir" CssClass="controlPersonalizado" runat="server" Width="300"></asp:TextBox>
                        </td>
                        <td>Teléfono:</td>
                        <td>
                            <asp:TextBox ID="txtTelf" CssClass="controlPersonalizado" runat="server" Width="300"></asp:TextBox>
                        </td>
                    </tr>
                    <tr>
                        <td>Teléfono móvil:</td>
                        <td>
                            <asp:TextBox ID="txtMovil" CssClass="controlPersonalizado" runat="server" Width="300"></asp:TextBox>
                        </td>
                        <td>Email:</td>
                        <td>
                            <asp:TextBox ID="txtEmail" CssClass="controlPersonalizado" runat="server" Width="300"></asp:TextBox>
                        </td>
                    </tr>
                    <tr>
                        <td>Contribuyente especial:</td>
                        <td>
                            <asp:DropDownList ID="ddlCont" runat="server">
                                <asp:ListItem Value="N">OTROS</asp:ListItem>
                                <asp:ListItem Value="S">SI</asp:ListItem>
                                <asp:ListItem Value="S">RIMPE</asp:ListItem>
                            </asp:DropDownList>
                        </td>
                        <td>Tipo persona:</td>
                        <td>
                            <asp:DropDownList ID="ddlTipoP" runat="server">
                                <asp:ListItem Value="N">Natural</asp:ListItem>
                                <asp:ListItem Value="J">Jurídico</asp:ListItem>
                            </asp:DropDownList>
                        </td>
                    </tr>
                    <tr>
                        <td>Tipo cuenta:</td>
                        <td>
                            <asp:DropDownList ID="ddlTipoCuenta" runat="server">
                                <asp:ListItem Value="Ahorros">Ahorros</asp:ListItem>
                                <asp:ListItem Value="Corriente">Corriente</asp:ListItem>
                            </asp:DropDownList>
                        </td>
                        <td>Número cuenta:</td>
                        <td>
                            <asp:TextBox ID="txtNumCuenta" runat="server" CssClass="controlPersonalizado" Width="300"></asp:TextBox>
                        </td>
                    </tr>
                    <tr>
                        <td>Institución financiera:</td>
                        <td>
                            <telerik:RadComboBox ID="CbxBancos" runat="server" Culture="es-ES" DataTextField="descripcion" DataValueField="codigo" ZIndex="10001">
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
                                            <asp:SqlDataSource ID="SqlDataSource5" runat="server" ConnectionString="<%$ ConnectionStrings:TFacturacionConnectionString1 %>" SelectCommand="SELECT       codigo, codigo + ' ' + cuenta as cuenta
FROM            CONTPLANCUENTAS
WHERE       (RIGHT(codigo, 1) &lt;&gt; '.')"></asp:SqlDataSource>
                                        </td>
                                    </tr>
                                    <tr>
                                        <td colspan="2" style="text-align: center">
                                            <asp:Button ID="Button2" runat="server" OnClick="Button2_Click" Text="Agregar Banco" />
                                            <asp:Button ID="Button4" runat="server" Text="×" OnClick="Button4_Click" CssClass="app-dialog-close" aria-label="Cerrar" ToolTip="Cerrar" />
                                        </td>
                                    </tr>
                                </table>
                            </asp:Panel>
                        </td>
                        <td>A nombre de:</td>
                        <td>
                            <asp:TextBox ID="txtNombreDe" runat="server" CssClass="controlPersonalizado" Width="300"></asp:TextBox>
                        </td>
                    </tr>
                    <tr>
                        <td colspan="4" style="height: 40px; text-align: center">
                            <asp:Button ID="Button5" class="btn btn-primary" runat="server" Text="Grabar" OnClick="Button5_Click" />
                        </td>
                    </tr>

                </table>
            </ContentTemplate>
        </telerik:RadWindow>
        <telerik:RadWindow RenderMode="Lightweight" ID="RadWindow2" runat="server" OpenerElementID="imprime"
                    Width="700px" Height="500px" Modal="true" Style="z-index: 100001;">
                    <ContentTemplate>
                        <asp:Literal ID="Literal1" runat="server"></asp:Literal>
                    </ContentTemplate>
                </telerik:RadWindow>
    </telerik:RadAjaxPanel>
</asp:Content>
