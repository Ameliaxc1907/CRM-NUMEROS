<%@ Page Title="" Language="C#" MasterPageFile="~/Site1.Master" AutoEventWireup="true" CodeBehind="GTSERVICIOS.aspx.cs" Inherits="AspxMvc.GestionTributaria.GTSERVICIOS" %>

<asp:Content ID="Content1" ContentPlaceHolderID="head" runat="server">
    <style type="text/css">
        .auto-style5 {
            width: 15%;
            height: 24px;
        }

        .auto-style6 {
            height: 24px;
        }

        .auto-style7 {
        }

        .auto-style8 {
            width: 95%;
        }
    </style>
</asp:Content>
<asp:Content ID="Content2" ContentPlaceHolderID="MainContent" runat="server">
    <telerik:RadAjaxManager ID="RadAjaxManager1" runat="server">
    </telerik:RadAjaxManager>
    <telerik:RadAjaxLoadingPanel ID="RadAjaxLoadingPanel1" runat="server" Skin="Default"></telerik:RadAjaxLoadingPanel>
    <telerik:RadAjaxPanel ID="RadAjaxPanel1" runat="server" Width="100%" LoadingPanelID="RadAjaxLoadingPanel1">
        <div style="margin: 0 auto" class="auto-style8 commercial-workflow commercial-workflow--sales commercial-workflow--legacy-sales">
            <header class="header-minimalist" aria-labelledby="serviciosVentaTitulo">
                <div class="header-content">
                    <span class="header-subtitle">Gestión de operaciones</span>
                    <h1 id="serviciosVentaTitulo" class="main-title">Registro de ventas</h1>
                    <p>SELECCIONE EL CLIENTE, CONFIGURE EL SERVICIO Y CONFIRME SUS VALORES ANTES DE ALMACENARLO.</p>
                </div>
            </header>
            <table class="nav-justified main-card-service crm-legacy-form">
                <tr>
                    <td colspan="6" class="text-center label-info">
                        <div class="section-header-modern">
                            <h3 id="serviciosVentaDatosTitulo" class="label label-info" style="font-size: 14px; font-weight: bold">DATOS DE LA VENTA</h3>
                        </div>
                    </td>
                </tr>
                <tr>
                    <td colspan="2" class="crm-quick-action">
                        <asp:LinkButton ID="LinkButton1" runat="server" OnClick="LinkButton1_Click">Ver clientes sin servicio seleccionado en este mes</asp:LinkButton>
                    </td>
                    <td>&nbsp;</td>
                    <td>&nbsp;</td>
                    <td>&nbsp;</td>
                    <td>&nbsp;</td>
                </tr>
                <tr>
                    <td class="label-modern" style="width: 20%">Filtro de búsqueda por nombre:</td>
                    <td>
                        <telerik:RadAutoCompleteBox ID="txtNombreC" runat="server" Culture="es-ES" DataSourceID="SqlDataSource1" DataTextField="nombreRazonSocial" DataValueField="codCliente" EmptyMessage="Seleccione Cliente" OnDataSourceSelect="txtNombreC_DataSourceSelect1" OnEntryAdded="txtNombreC_EntryAdded1" Width="100%">
                        </telerik:RadAutoCompleteBox>
                    </td>
                    <td>
                        <asp:DropDownList ID="cbx_opcion" runat="server" AutoPostBack="True" Visible="False" Width="100%" CssClass="input-modern-full" aria-label="Tipo de búsqueda de cliente">
                            <asp:ListItem Value="N">NOMBRE</asp:ListItem>
                            <asp:ListItem Value="C">CEDULA/RUC</asp:ListItem>
                        </asp:DropDownList>
                    </td>
                    <td>
                        <asp:SqlDataSource ID="SqlDataSource1" runat="server" ConnectionString="<%$ ConnectionStrings:DB_9AE444_facturacionAvConnectionString %>" SelectCommand="SELECT [codCliente], [nombreRazonSocial] FROM [CLIENTES]"></asp:SqlDataSource>
                    </td>
                    <td>&nbsp;</td>
                    <td>&nbsp;</td>
                </tr>
                <tr>
                    <td>Fecha de Venta:</td>
                    <td>
                        <telerik:RadDatePicker ID="txtFechaVenta" runat="server" DateInput-DateFormat="dd/MM/yyyy" DateInput-DisplayDateFormat="dd/MM/yyyy">
                        </telerik:RadDatePicker>
                    </td>
                    <td>Nº Cotización:</td>
                    <td>
                        <asp:TextBox ID="txtCotizacion" runat="server" CssClass="controlPersonalizado input-modern-full" aria-label="Número de cotización"></asp:TextBox>
                    </td>
                    <td>&nbsp;</td>
                    <td>&nbsp;</td>
                </tr>
                <tr>
                    <td class="auto-style6">Vendedor:</td>
                    <td class="auto-style6">
                        <asp:DropDownList ID="cbxVendedor" runat="server" Width="220px" Visible="False">
                        </asp:DropDownList>
                        <asp:Label ID="lblVendedor" runat="server"></asp:Label>
                        <asp:Label ID="lblIdCliente" runat="server" Visible="False"></asp:Label>
                        <asp:Label ID="lblIdVendedor" runat="server" Visible="False"></asp:Label>
                        <asp:Label ID="lblIdPeriodo" runat="server" Visible="False"></asp:Label>
                        <asp:Label ID="lblIdVenta" runat="server" Visible="False"></asp:Label>
                    </td>
                    <td class="auto-style6"></td>
                    <td class="auto-style6">
                        <asp:Label ID="lblNumProceso" runat="server" Visible="False"></asp:Label>
                    </td>
                    <td class="auto-style6"></td>
                    <td class="auto-style6"></td>
                </tr>
                <tr>
                    <td>Vendedor compartido:</td>
                    <td>
                        <asp:DropDownList ID="cbxVendedor2" runat="server" Width="220px" CssClass="input-modern-full" aria-label="Vendedor compartido">
                        </asp:DropDownList>
                    </td>
                    <td>
                        <asp:Label ID="lblIdServicio" runat="server" Visible="False"></asp:Label>
                        Ejecutivo de Cuenta:</td>
                    <td>
                        <asp:DropDownList ID="ddlEjecutivoCuenta" runat="server" Width="220px" CssClass="input-modern-full" aria-label="Ejecutivo de cuenta">
                        </asp:DropDownList>
                    </td>
                    <td>&nbsp;</td>
                    <td>&nbsp;</td>
                </tr>
                <tr>
                    <td class="text-center label-info" colspan="6">
                        <div class="section-header-modern">
                            <h3 class="label label-info" style="font-size: 14px; font-weight: bold">TIPO DE SERVICIO</h3>
                        </div>
                    </td>
                </tr>
                <tr>
                    <td>
                        <asp:Label ID="lblPeriodicidad" runat="server" Text="Agregar periodicidad:"></asp:Label>
                    </td>
                    <td>
                        <asp:DropDownList ID="ddlPeriodicidad" runat="server" Width="220px" AutoPostBack="True" OnSelectedIndexChanged="ddlPeriodicidad_SelectedIndexChanged" CssClass="input-modern-full" aria-label="Periodicidad">
                        </asp:DropDownList>
                    </td>
                    <td>&nbsp;</td>
                    <td>&nbsp;</td>
                    <td>&nbsp;</td>
                    <td>&nbsp;</td>
                </tr>
                <tr>
                    <td>Categoría:</td>
                    <td colspan="5">
                        <asp:DropDownList ID="ddlServicio" runat="server" AutoPostBack="True" OnSelectedIndexChanged="ddlServicio_SelectedIndexChanged" Width="220px" CssClass="input-modern-full" aria-label="Categoría de servicio">
                        </asp:DropDownList>
                    </td>
                </tr>
                <tr>
                    <td>Servicio Solicitado:</td>
                    <td>
                        <asp:DropDownList ID="cbxServicios" runat="server" OnSelectedIndexChanged="cbxServicios_SelectedIndexChanged" Width="220px" AutoPostBack="True" CssClass="input-modern-full" aria-label="Servicio solicitado">
                        </asp:DropDownList>
                    </td>
                    <td>&nbsp;</td>
                    <td>&nbsp;</td>
                    <td>&nbsp;</td>
                    <td>&nbsp;</td>
                </tr>
                <tr>
                    <td>
                        <asp:Label ID="Label1" runat="server" Text="Periodo:"></asp:Label>
                    </td>
                    <td colspan="5">
                        <asp:Label ID="lblDesde" runat="server" Text="Desde:"></asp:Label>
                        &nbsp;<asp:Label ID="lblAnioInicio" runat="server" Text="Año:"></asp:Label>
                        &nbsp;<asp:TextBox ID="txtAnioInicio" runat="server" CssClass="controlPersonalizado" Width="50px"></asp:TextBox>
                        &nbsp;<asp:Label ID="lblMesInicio" runat="server" Text="Mes:"></asp:Label>
                        &nbsp;<asp:DropDownList ID="ddlMesInicio" runat="server">
                        </asp:DropDownList>
                        &nbsp;&nbsp;&nbsp;
                        <asp:Label ID="lblHasta" runat="server" Text="Hasta:" Visible="False"></asp:Label>
                        &nbsp;<asp:Label ID="lblAnioHasta" runat="server" Text="Año:" Visible="False"></asp:Label>
                        &nbsp;<asp:TextBox ID="txtAnioFinal" runat="server" Visible="False" Width="50px"></asp:TextBox>
                        &nbsp;<asp:Label ID="lblMesHasta" runat="server" Text="Mes:" Visible="False"></asp:Label>
                        &nbsp;<asp:DropDownList ID="ddlMesFinal" runat="server" Visible="False">
                        </asp:DropDownList>
                    </td>
                </tr>
                <tr>
                    <td>
                        <asp:Label ID="lblInstitucion" runat="server" Text="Institución:" Visible="False"></asp:Label>
                    </td>
                    <td colspan="5">
                        <asp:DropDownList ID="ddlInstitucion" runat="server">
                            <asp:ListItem>SRI</asp:ListItem>
                            <asp:ListItem>MUNICIPIO</asp:ListItem>
                            <asp:ListItem>IESS</asp:ListItem>
                            <asp:ListItem>OTROS</asp:ListItem>
                        </asp:DropDownList>
                    </td>
                </tr>
                <tr>
                    <td>
                        <asp:Label ID="lblDetalle" runat="server" Text="Detalle:"></asp:Label>
                    </td>
                    <td colspan="5">
                        <asp:TextBox ID="txtDetalle" runat="server" OnTextChanged="txtDetalle_TextChanged" Width="95%" CssClass="controlPersonalizado input-modern-full" aria-label="Detalle del servicio"></asp:TextBox>
                    </td>
                </tr>
                <tr>
                    <td>Especificaciones:</td>
                    <td colspan="5">
                        <asp:TextBox ID="txtEspecificaciones" runat="server" CssClass="controlPersonalizado input-modern-full" Width="95%" aria-label="Especificaciones del caso"></asp:TextBox>
                    </td>
                </tr>
                <tr>
                    <td>Observaciones adicionales:</td>
                    <td colspan="5">
                        <asp:TextBox ID="txtObs" runat="server" CssClass="controlPersonalizado input-modern-full" Width="95%" aria-label="Observaciones adicionales"></asp:TextBox>
                    </td>
                </tr>
                <tr>
                    <td>Fecha Entrega:</td>
                    <td colspan="5">
                        <telerik:RadDatePicker ID="txtFechaEntrega" runat="server" DateInput-DateFormat="dd/MM/yyyy" DateInput-DisplayDateFormat="dd/MM/yyyy">
                        </telerik:RadDatePicker>
                    </td>
                </tr>
                <tr>
                    <td>
                        <asp:Label ID="lblValor" runat="server" Text="Valor a solicitar:" Visible="False"></asp:Label>
                    </td>
                    <td>
                        <asp:TextBox ID="txtValorSolicitar" runat="server" AutoPostBack="True" CssClass="controlPersonalizado" OnTextChanged="txtValorSolicitar_TextChanged" Width="20%" Wrap="False" Visible="False"></asp:TextBox>
                    </td>
                    <td></td>
                    <td></td>
                    <td></td>
                    <td></td>
                </tr>
                <tr>
                    <td>
                        <asp:Label ID="lblTasa" runat="server" Text="Tasa:" Visible="False"></asp:Label>
                    </td>
                    <td>
                        <asp:TextBox ID="txtTasa" runat="server" AutoPostBack="True" CssClass="controlPersonalizado" OnTextChanged="txtTasa_TextChanged" Width="15%" ReadOnly="True" Visible="False"></asp:TextBox>
                        <asp:Label ID="lblPorc" runat="server" Text="% En caso de devoluciones" Visible="False"></asp:Label>
                    </td>
                    <td>
                        <asp:Label ID="lblRebaja" runat="server" Text="Solicitar rebaja de tasa:" Visible="False"></asp:Label>
                    </td>
                    <td>
                        <asp:DropDownList ID="ddlRebaja" runat="server" Visible="False">
                            <asp:ListItem>NO</asp:ListItem>
                            <asp:ListItem>SI</asp:ListItem>
                        </asp:DropDownList>
                    </td>
                    <td></td>
                    <td></td>
                </tr>

                <tr>
                    <td class="auto-style7">Cargo extra por entrega:</td>
                    <td class="auto-style7">
                        <asp:TextBox ID="txtExtra" runat="server" AutoPostBack="True" CssClass="controlPersonalizado" OnTextChanged="txtExtra_TextChanged" Width="20%"></asp:TextBox>
                    </td>
                    <td colspan="4" rowspan="4">
                        <asp:Panel ID="pnlRequisitos" runat="server" Visible="False">
                            <table class="crm-requirements-table" style="width: 100%">
                                <tr>
                                    <td class="text-center label-info">
                                        <div class="section-header-modern">
                                            <h3 class="label label-info" style="font-size: 14px; font-weight: bold">REQUISITOS</h3>
                                        </div>
                                    </td>

                                </tr>
                                <tr>
                                    <td style="background-color: antiquewhite">
                                        <asp:CheckBoxList ID="chkRequisitos" runat="server" RepeatColumns="2">
                                        </asp:CheckBoxList></td>
                                </tr>
                            </table>
                        </asp:Panel>

                    </td>
                </tr>
                <tr>
                    <td>Tarifa:</td>
                    <td>
                        <asp:TextBox ID="txtTarifa" runat="server" AutoPostBack="True" CssClass="controlPersonalizado" OnTextChanged="txtTarifa_TextChanged" Width="20%"></asp:TextBox>
                    </td>
                </tr>
                <tr>
                    <td>Iva %:<asp:DropDownList ID="ddlIva" runat="server" AutoPostBack="True" OnSelectedIndexChanged="ddlIva_SelectedIndexChanged" Width="50px">
                    </asp:DropDownList>
                    </td>
                    <td>
                        <asp:Label ID="lblValorIva" runat="server"></asp:Label>
                    </td>
                </tr>
                <tr>
                    <td class="auto-style5">Total:</td>
                    <td class="auto-style6">
                        <asp:Label ID="lblTotal" runat="server"></asp:Label>
                    </td>
                </tr>
                <tr>
                    <td class="auto-style5">Condiciones de Pago:</td>
                    <td class="auto-style6">
                        <asp:DropDownList ID="ddlCondiciones" runat="server" Width="220px" AutoPostBack="True" OnSelectedIndexChanged="ddlCondiciones_SelectedIndexChanged">
                        </asp:DropDownList>
                        <asp:Label ID="lblEstado" runat="server"></asp:Label>
                    </td>
                    <td>&nbsp;</td>
                    <td colspan="3">&nbsp;</td>
                </tr>
                <tr>
                    <td class="auto-style5">Acuerdo de Pago:</td>
                    <td class="auto-style6">
                        <asp:TextBox ID="txtAcuerdoPago" runat="server" CssClass="controlPersonalizado" Width="100%"></asp:TextBox>
                    </td>
                    <td>&nbsp;</td>
                    <td colspan="3">&nbsp;</td>
                </tr>
                <tr>
                    <td class="auto-style5">Anticipo:</td>
                    <td class="auto-style6">
                        <asp:TextBox ID="txtAnticipo" runat="server" CssClass="controlPersonalizado" Width="20%"></asp:TextBox>
                    </td>
                    <td class="auto-style5">
                        <asp:Label ID="lblAprobado" runat="server" Visible="False"></asp:Label>
                    </td>
                    <td class="auto-style6">&nbsp;</td>
                    <td class="auto-style6">&nbsp;</td>
                    <td class="auto-style6"></td>
                </tr>

                <tr>
                    <td colspan="6" style="text-align: center">
                        <asp:ImageButton ID="ImageButton1" runat="server" ImageUrl="~/imagenes/agregarAzul.png" OnClick="ImageButton1_Click" Width="30px" Visible="False" />
                    </td>
                </tr>
            </table>
            <table class="nav-justified main-card-service crm-results-table">
                <tr>
                    <td class="crm-summary-heading" style="text-align: center">RESUMEN DE SERVICIOS ALMACENADOS</td>
                    <td class="crm-summary-heading" style="text-align: center">RESUMEN DE SERVICIOS PROCESADOS</td>
                </tr>
                <tr>
                    <td role="region" aria-label="Servicios almacenados" style="text-align: center">
                        <telerik:RadGrid ID="RadGrid1" runat="server" OnItemCommand="RadGrid1_ItemCommand" Width="60%" Style="margin: 0 auto" CssClass="modern-radgrid">
                            <GroupingSettings CollapseAllTooltip="Collapse all groups" />
                            <MasterTableView AutoGenerateColumns="False" DataKeyNames="COD">
                                <Columns>
                                    <telerik:GridBoundColumn DataField="PROCESO" Display="false" FilterControlAltText="Filter PROCESO column" HeaderText="PROCESO" SortExpression="PROCESO" UniqueName="PROCESO">
                                    </telerik:GridBoundColumn>
                                    <telerik:GridBoundColumn DataField="VENDEDOR" Display="false" FilterControlAltText="Filter VENDEDOR column" HeaderText="VENDEDOR SERVICIO" SortExpression="VENDEDOR" UniqueName="VENDEDOR">
                                    </telerik:GridBoundColumn>
                                    <telerik:GridBoundColumn DataField="fechaVenta" Display="false" FilterControlAltText="Filter fechaVenta column" HeaderText="FECHA INGRESO" SortExpression="fechaVenta" UniqueName="fechaVenta">
                                    </telerik:GridBoundColumn>

                                    <telerik:GridBoundColumn DataField="DIASTRANSCURRIDOS" Display="false" FilterControlAltText="Filter DIASTRANSCURRIDOS column" HeaderText="DIAS TRANSCURRIDOS" SortExpression="DIASTRANSCURRIDOS" UniqueName="DIASTRANSCURRIDOS">
                                    </telerik:GridBoundColumn>
                                    <telerik:GridBoundColumn DataField="COD" Display="false" FilterControlAltText="Filter COD column" HeaderText="COD" SortExpression="COD" UniqueName="COD">
                                    </telerik:GridBoundColumn>
                                    <telerik:GridBoundColumn DataField="CLIENTE" Display="false" FilterControlAltText="Filter CLIENTE column" HeaderText="CLIENTE" SortExpression="CLIENTE" UniqueName="CLIENTE">
                                    </telerik:GridBoundColumn>
                                    <telerik:GridBoundColumn DataField="SERVICIO" FilterControlAltText="Filter SERVICIO column" HeaderText="SERVICIO" SortExpression="SERVICIO" UniqueName="SERVICIO">
                                    </telerik:GridBoundColumn>
                                    <telerik:GridBoundColumn DataField="DETALLE" Display="false" FilterControlAltText="Filter DETALLE column" HeaderText="DETALLE" SortExpression="DETALLE" UniqueName="DETALLE">
                                    </telerik:GridBoundColumn>
                                    <telerik:GridTemplateColumn DataField="ASIGNACION" Display="false" HeaderText="ASIGNACIÓN" SortExpression="ASIGNACION">
                                        <ItemTemplate>
                                            <asp:DropDownList ID="ddlAsignacion" runat="server" DataSourceID="SqlAsignacion" DataTextField="usu_nombre" DataValueField="usu_secuencial">
                                            </asp:DropDownList>
                                        </ItemTemplate>
                                    </telerik:GridTemplateColumn>
                                    <telerik:GridBoundColumn DataField="ESPECIFICACIONES" Display="false" FilterControlAltText="Filter ESPECIFICACIONES column" HeaderText="ESPECIFICACIONES DEL CASO" SortExpression="ESPECIFICACIONES" UniqueName="ESPECIFICACIONES">
                                    </telerik:GridBoundColumn>
                                    <telerik:GridBoundColumn DataField="OBSERVACION" Display="false" FilterControlAltText="Filter OBSERVACION column" HeaderText="OBSERVACIONES ADICIONALES" SortExpression="OBSERVACION" UniqueName="OBSERVACION">
                                    </telerik:GridBoundColumn>
                                    <telerik:GridBoundColumn DataField="serviciotipo" FilterControlAltText="Filter serviciotipo column" HeaderText="Tipo" SortExpression="serviciotipo" UniqueName="serviciotipo">
                                    </telerik:GridBoundColumn>
                                    <telerik:GridBoundColumn DataField="periodicidad" FilterControlAltText="Filter periodicidad column" HeaderText="Periodicidad" SortExpression="periodicidad" UniqueName="periodicidad">
                                    </telerik:GridBoundColumn>
                                    <telerik:GridBoundColumn DataField="tiempo" FilterControlAltText="Filter tiempo column" HeaderText="Detalle" SortExpression="tiempo" UniqueName="tiempo">
                                    </telerik:GridBoundColumn>

                                    <telerik:GridTemplateColumn DataField="ESTADOPROC" Display="false" HeaderText="ESTADO PROCESO" SortExpression="ESTADOPROC">
                                        <ItemTemplate>
                                            <asp:DropDownList ID="ddlEstadoProc" runat="server" DataSourceID="sqlEstadoProc" DataTextField="descripcion" DataValueField="idEstadoProc">
                                            </asp:DropDownList>
                                        </ItemTemplate>
                                    </telerik:GridTemplateColumn>
                                    <telerik:GridTemplateColumn DataField="OBSANALISIS" Display="false" HeaderText="OBSERVACIONES ANALISIS" SortExpression="OBSANALISIS">
                                        <ItemTemplate>
                                            <asp:TextBox ID="txtObsAnalisis" runat="server" TextMode="MultiLine">
                                            </asp:TextBox>
                                        </ItemTemplate>
                                    </telerik:GridTemplateColumn>
                                    <telerik:GridTemplateColumn DataField="fechaObs" Display="false" HeaderText="FECHA OBSERVACIONES" SortExpression="fechaObs">
                                        <ItemTemplate>
                                            <telerik:RadDatePicker ID="txtFechaObs" runat="server" DateInput-DateFormat="dd/MM/yyyy" DateInput-DisplayDateFormat="dd/MM/yyyy">
                                            </telerik:RadDatePicker>
                                        </ItemTemplate>
                                    </telerik:GridTemplateColumn>
                                    <telerik:GridBoundColumn DataField="fechaEntrega" FilterControlAltText="Filter fechaEntrega column" HeaderText="Fecha de Entrega" SortExpression="fechaEntrega" UniqueName="fechaEntrega">
                                    </telerik:GridBoundColumn>
                                    <telerik:GridBoundColumn DataField="ESTADOAPROBADO" FilterControlAltText="Filter ESTADOAPROBADO column" HeaderText="ESTADO SERVICIO" SortExpression="ESTADOAPROBADO" UniqueName="ESTADOAPROBADO">
                                    </telerik:GridBoundColumn>
                                    <telerik:GridButtonColumn ButtonType="ImageButton" CommandName="Editar" ImageUrl="~/imagenes/editar.png" Text="Editar" UniqueName="Editar">
                                    </telerik:GridButtonColumn>
                                    <telerik:GridButtonColumn ButtonType="ImageButton" CommandName="Aprobar" ImageUrl="~/imagenes/Ok.ico" Text="Aprobar" UniqueName="Aprobar">
                                    </telerik:GridButtonColumn>
                                    <telerik:GridButtonColumn ButtonType="ImageButton" CommandName="Eliminar" ConfirmText="Eliminar registro?" FilterControlAltText="Filter DeleteColumn column" ImageUrl="~/imagenes/delete.png" Resizable="false" Text="Eliminar" UniqueName="DeleteColumn">
                                        <HeaderStyle CssClass="rgHeader ButtonColumnHeader" />
                                        <ItemStyle CssClass="ButtonColumn" />
                                    </telerik:GridButtonColumn>
                                </Columns>
                            </MasterTableView>
                        </telerik:RadGrid>
                        <asp:SqlDataSource ID="SqlAsignacion" runat="server" ConnectionString="<%$ ConnectionStrings:DB_9AE444_facturacionAvConnectionString %>" SelectCommand="SELECT [usu_secuencial], [usu_nombre] FROM [Usuario] where usu_estado = 'A'"></asp:SqlDataSource>
                        <asp:SqlDataSource ID="sqlEstadoProc" runat="server" ConnectionString="<%$ ConnectionStrings:DB_9AE444_facturacionAvConnectionString %>" SelectCommand="SELECT [idEstadoProc], [descripcion] FROM [gtestadoproceso] where estado = 'true' ORDER BY idEstadoProc"></asp:SqlDataSource>
                    </td>
                    <td role="region" aria-label="Servicios procesados" style="text-align: center">
                        <telerik:RadGrid ID="RadGrid2" runat="server" OnItemCommand="RadGrid2_ItemCommand" Width="60%" Style="margin: 0 auto" CssClass="modern-radgrid">
                            <GroupingSettings CollapseAllTooltip="Collapse all groups" />
                            <MasterTableView AutoGenerateColumns="False" DataKeyNames="COD">
                                <Columns>
                                    <telerik:GridBoundColumn DataField="PROCESO" Display="false" FilterControlAltText="Filter PROCESO column" HeaderText="PROCESO" SortExpression="PROCESO" UniqueName="PROCESO">
                                    </telerik:GridBoundColumn>
                                    <telerik:GridBoundColumn DataField="VENDEDOR" Display="false" FilterControlAltText="Filter VENDEDOR column" HeaderText="VENDEDOR SERVICIO" SortExpression="VENDEDOR" UniqueName="VENDEDOR">
                                    </telerik:GridBoundColumn>
                                    <telerik:GridBoundColumn DataField="fechaVenta" Display="false" FilterControlAltText="Filter fechaVenta column" HeaderText="FECHA INGRESO" SortExpression="fechaVenta" UniqueName="fechaVenta">
                                    </telerik:GridBoundColumn>

                                    <telerik:GridBoundColumn DataField="DIASTRANSCURRIDOS" Display="false" FilterControlAltText="Filter DIASTRANSCURRIDOS column" HeaderText="DIAS TRANSCURRIDOS" SortExpression="DIASTRANSCURRIDOS" UniqueName="DIASTRANSCURRIDOS">
                                    </telerik:GridBoundColumn>
                                    <telerik:GridBoundColumn DataField="COD" Display="false" FilterControlAltText="Filter COD column" HeaderText="COD" SortExpression="COD" UniqueName="COD">
                                    </telerik:GridBoundColumn>
                                    <telerik:GridBoundColumn DataField="CLIENTE" Display="false" FilterControlAltText="Filter CLIENTE column" HeaderText="CLIENTE" SortExpression="CLIENTE" UniqueName="CLIENTE">
                                    </telerik:GridBoundColumn>
                                    <telerik:GridBoundColumn DataField="SERVICIO" FilterControlAltText="Filter SERVICIO column" HeaderText="SERVICIO" SortExpression="SERVICIO" UniqueName="SERVICIO">
                                    </telerik:GridBoundColumn>
                                    <telerik:GridBoundColumn DataField="DETALLE" Display="false" FilterControlAltText="Filter DETALLE column" HeaderText="DETALLE" SortExpression="DETALLE" UniqueName="DETALLE">
                                    </telerik:GridBoundColumn>
                                    <telerik:GridTemplateColumn DataField="ASIGNACION" Display="false" HeaderText="ASIGNACIÓN" SortExpression="ASIGNACION">
                                        <ItemTemplate>
                                            <asp:DropDownList ID="ddlAsignacion" runat="server" DataSourceID="SqlAsignacion" DataTextField="usu_nombre" DataValueField="usu_secuencial">
                                            </asp:DropDownList>
                                        </ItemTemplate>
                                    </telerik:GridTemplateColumn>
                                    <telerik:GridBoundColumn DataField="ESPECIFICACIONES" Display="false" FilterControlAltText="Filter ESPECIFICACIONES column" HeaderText="ESPECIFICACIONES DEL CASO" SortExpression="ESPECIFICACIONES" UniqueName="ESPECIFICACIONES">
                                    </telerik:GridBoundColumn>
                                    <telerik:GridBoundColumn DataField="OBSERVACION" Display="false" FilterControlAltText="Filter OBSERVACION column" HeaderText="OBSERVACIONES ADICIONALES" SortExpression="OBSERVACION" UniqueName="OBSERVACION">
                                    </telerik:GridBoundColumn>
                                    <telerik:GridBoundColumn DataField="serviciotipo" FilterControlAltText="Filter serviciotipo column" HeaderText="Tipo" SortExpression="serviciotipo" UniqueName="serviciotipo">
                                    </telerik:GridBoundColumn>
                                    <telerik:GridBoundColumn DataField="periodicidad" FilterControlAltText="Filter periodicidad column" HeaderText="Periodicidad" SortExpression="periodicidad" UniqueName="periodicidad">
                                    </telerik:GridBoundColumn>
                                    <telerik:GridBoundColumn DataField="tiempo" FilterControlAltText="Filter tiempo column" HeaderText="Detalle" SortExpression="tiempo" UniqueName="tiempo">
                                    </telerik:GridBoundColumn>
                                    <telerik:GridTemplateColumn DataField="ESTADOPROC" Display="false" HeaderText="ESTADO PROCESO" SortExpression="ESTADOPROC">
                                        <ItemTemplate>
                                            <asp:DropDownList ID="ddlEstadoProc" runat="server" DataSourceID="sqlEstadoProc" DataTextField="descripcion" DataValueField="idEstadoProc">
                                            </asp:DropDownList>
                                        </ItemTemplate>
                                    </telerik:GridTemplateColumn>
                                    <telerik:GridTemplateColumn DataField="OBSANALISIS" Display="false" HeaderText="OBSERVACIONES ANALISIS" SortExpression="OBSANALISIS">
                                        <ItemTemplate>
                                            <asp:TextBox ID="txtObsAnalisis" runat="server" TextMode="MultiLine">
                                            </asp:TextBox>
                                        </ItemTemplate>
                                    </telerik:GridTemplateColumn>
                                    <telerik:GridTemplateColumn DataField="fechaObs" Display="false" HeaderText="FECHA OBSERVACIONES" SortExpression="fechaObs">
                                        <ItemTemplate>
                                            <telerik:RadDatePicker ID="txtFechaObs" runat="server" DateInput-DateFormat="dd/MM/yyyy" DateInput-DisplayDateFormat="dd/MM/yyyy">
                                            </telerik:RadDatePicker>
                                        </ItemTemplate>
                                    </telerik:GridTemplateColumn>
                                    <telerik:GridBoundColumn DataField="fechaEntrega" FilterControlAltText="Filter fechaEntrega column" HeaderText="Fecha de Entrega" SortExpression="fechaEntrega" UniqueName="fechaEntrega">
                                    </telerik:GridBoundColumn>
                                    <telerik:GridBoundColumn DataField="ESTADOAPROBADO" FilterControlAltText="Filter ESTADOAPROBADO column" HeaderText="ESTADO SERVICIO" SortExpression="ESTADOAPROBADO" UniqueName="ESTADOAPROBADO">
                                    </telerik:GridBoundColumn>
                                    <telerik:GridButtonColumn ButtonType="ImageButton" CommandName="Editar" ImageUrl="~/imagenes/editar.png" Text="Editar" UniqueName="Editar">
                                    </telerik:GridButtonColumn>
                                    <telerik:GridButtonColumn ButtonType="ImageButton" CommandName="Desaprobar" ImageUrl="~/imagenes/retorno.png" Text="Desaprobar" UniqueName="Desaprobar">
                                    </telerik:GridButtonColumn>
                                    <telerik:GridButtonColumn ButtonType="ImageButton" CommandName="Eliminar" ConfirmText="Eliminar registro?" FilterControlAltText="Filter DeleteColumn column" ImageUrl="~/imagenes/delete.png" Resizable="false" Text="Eliminar" UniqueName="DeleteColumn">
                                        <HeaderStyle CssClass="rgHeader ButtonColumnHeader" />
                                        <ItemStyle CssClass="ButtonColumn" />
                                    </telerik:GridButtonColumn>
                                </Columns>
                            </MasterTableView>
                        </telerik:RadGrid>
                        <asp:SqlDataSource ID="SqlDataSource2" runat="server" ConnectionString="<%$ ConnectionStrings:DB_9AE444_facturacionAvConnectionString %>" SelectCommand="SELECT [usu_secuencial], [usu_nombre] FROM [Usuario] where usu_estado = 'A'"></asp:SqlDataSource>
                        <asp:SqlDataSource ID="SqlDataSource3" runat="server" ConnectionString="<%$ ConnectionStrings:DB_9AE444_facturacionAvConnectionString %>" SelectCommand="SELECT [idEstadoProc], [descripcion] FROM [gtestadoproceso] where estado = 'true' ORDER BY idEstadoProc"></asp:SqlDataSource>
                    </td>
                </tr>
                <tr>
                    <td colspan="2" style="text-align: center">
                        <div class="crm-action-bar" role="group" aria-label="Acciones del registro de venta">
                            <asp:Button ID="Button1" runat="server" OnClick="Button1_Click" Text="Enviar Orden" Visible="False" CssClass="btn btn-primary" />
                            <asp:Button ID="Button2" runat="server" OnClick="Button2_Click" Text="Almacenar" CssClass="btn btn-primary" />
                            <asp:Button ID="Button3" runat="server" OnClick="Button3_Click" Text="Actualizar" CssClass="btn btn-primary" />
                            <asp:Button ID="nuevo" runat="server" Text="Nuevo" OnClick="nuevo_Click1" CssClass="btn btn-secondary" />
                        </div>
                    </td>
                </tr>
            </table>
        </div>
        <telerik:RadWindow RenderMode="Lightweight" ID="RadWindow1" runat="server" OpenerElementID="imprime"
            Width="1000px" Height="500px" Modal="true" Title="Generar servicios periódicos">
            <ContentTemplate>
                <telerik:RadGrid ID="RadGrid3" runat="server" AllowPaging="True" AllowSorting="True" Culture="es-ES" OnItemCommand="RadGrid3_ItemCommand" PageSize="50" CssClass="modern-radgrid">
                    <GroupingSettings CollapseAllTooltip="Collapse all groups" />
                    <MasterTableView AutoGenerateColumns="False" DataKeyNames="IdServCli">
                        <Columns>

                            <telerik:GridBoundColumn DataField="IdServCli" DataType="System.Int32" Display="false" FilterControlAltText="Filter IdServCli column" HeaderText="IdServCli" ReadOnly="True" SortExpression="IdServCli" UniqueName="IdServCli">
                            </telerik:GridBoundColumn>
                            <telerik:GridBoundColumn DataField="IdCli" DataType="System.Int32" Display="false" FilterControlAltText="Filter IdCli column" HeaderText="IdCli" ReadOnly="True" SortExpression="IdCli" UniqueName="IdCli">
                            </telerik:GridBoundColumn>
                            <telerik:GridBoundColumn DataField="nombre" FilterControlAltText="Filter nombre column" HeaderText="Nombre" SortExpression="nombre" UniqueName="nombre">
                            </telerik:GridBoundColumn>
                            <telerik:GridBoundColumn DataField="periodicidad" FilterControlAltText="Filter periodicidad column" HeaderText="Periodicidad" SortExpression="periodicidad" UniqueName="periodicidad">
                            </telerik:GridBoundColumn>
                            <telerik:GridBoundColumn DataField="TipoServ" FilterControlAltText="Filter TipoServ column" HeaderText="TipoServ" SortExpression="TipoServ" UniqueName="TipoServ">
                            </telerik:GridBoundColumn>
                            <telerik:GridBoundColumn DataField="servicio" FilterControlAltText="Filter servicio column" HeaderText="Servicio" SortExpression="servicio" UniqueName="servicio">
                            </telerik:GridBoundColumn>
                            <telerik:GridBoundColumn DataField="preServicio" FilterControlAltText="Filter preServicio column" HeaderText="Servicio Existente" SortExpression="preServicio" UniqueName="preServicio">
                            </telerik:GridBoundColumn>
                            <telerik:GridTemplateColumn DataField="Obs" HeaderText="Observación" SortExpression="Obs">
                                <ItemTemplate>
                                    <asp:TextBox ID="txtObservacion" runat="server" TextMode="MultiLine" Width="300px" Text='<%# DataBinder.Eval(Container, "DataItem.observacion") %>'></asp:TextBox>
                                </ItemTemplate>
                            </telerik:GridTemplateColumn>
                            <telerik:GridTemplateColumn DataField="Generar" HeaderText="Marque para generar servicio" SortExpression="Generar">
                                <ItemTemplate>
                                    <asp:CheckBox ID="chkGenerar" runat="server" />
                                </ItemTemplate>
                            </telerik:GridTemplateColumn>

                        </Columns>
                    </MasterTableView>
                </telerik:RadGrid>
                <div class="crm-action-bar" role="group" aria-label="Acciones de generación periódica" style="width: 100%; text-align: center">
                    <asp:Button ID="btnGenerar" runat="server" Text="Generar" OnClick="btnGenerar_Click" CssClass="btn btn-primary" />

                </div>
            </ContentTemplate>
        </telerik:RadWindow>
        &nbsp;
    </telerik:RadAjaxPanel>
</asp:Content>
