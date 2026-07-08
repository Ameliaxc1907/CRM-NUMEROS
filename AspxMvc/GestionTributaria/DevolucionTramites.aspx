<%@ Page Language="C#" Title="" AutoEventWireup="true" MasterPageFile="~/Site1.Master" CodeBehind="DevolucionTramites.aspx.cs" Inherits="AspxMvc.GestionTributaria.DevolucionTramites" %>

<asp:Content ID="Content1" ContentPlaceHolderID="head" runat="server">
</asp:Content>
<asp:Content ID="Content2" ContentPlaceHolderID="MainContent" runat="server">

        <div>
            <telerik:RadAjaxPanel ID="RadAjaxPanel1" runat="server" Width="100%" LoadingPanelID="RadAjaxLoadingPanel1">
                <div class="col-md-12" style="background-color: white;">
                    <table style="margin: 0 auto; width: 100%">
                        <tr>
                            <td colspan="4" class="text-center">
                                <div style="height: 10px"></div>
                                <h2>SERVICIOS APROBADOS</h2>
                                <hr />
                            </td>
                        </tr>
                        <tr>
                            <td style="width: 20%">Filtro de búsqueda por nombre:</td>
                            <td>
                                <asp:DropDownList ID="cbx_opcion" runat="server" Visible="false" AutoPostBack="True" Width="100%">
                                    <asp:ListItem Value="N">NOMBRE</asp:ListItem>
                                    <asp:ListItem Value="C">CEDULA/RUC</asp:ListItem>
                                </asp:DropDownList></td>
                            <td colspan="2">
                                <telerik:RadAutoCompleteBox ID="txtNombreC" runat="server" Width="100%" Culture="es-ES" DataSourceID="SqlDataSource1" DataTextField="nombreRazonSocial" DataValueField="codCliente" EmptyMessage="Seleccione Cliente" OnDataSourceSelect="txtNombreC_DataSourceSelect1" OnEntryAdded="txtNombreC_EntryAdded1" OnEntryRemoved="txtNombreC_EntryRemoved"></telerik:RadAutoCompleteBox>
                                <asp:SqlDataSource ID="SqlDataSource1" runat="server"
                                    ConnectionString="<%$ ConnectionStrings:DB_9AE444_facturacionAvConnectionString %>"
                                    SelectCommand="SELECT [codCliente], [nombreRazonSocial] FROM [CLIENTES]"></asp:SqlDataSource>
                            </td>
                        </tr>
                    </table>
                </div>
                <div class="col-md-12" style="background-color: white; font-size: 13px">
                    <telerik:RadGrid ID="RadGrid1" runat="server" OnItemCommand="RadGrid1_ItemCommand">
                        <GroupingSettings CollapseAllTooltip="Collapse all groups" />
                        <MasterTableView DataKeyNames="COD" AutoGenerateColumns="False">
                            <Columns>
                                <telerik:GridBoundColumn DataField="PROCESO" FilterControlAltText="Filter PROCESO column" HeaderText="PRO" SortExpression="PROCESO" UniqueName="PROCESO"></telerik:GridBoundColumn>
                                <telerik:GridBoundColumn DataField="fechaVenta" FilterControlAltText="Filter fechaVenta column" HeaderText="FECHA INGRESO" SortExpression="fechaVenta" UniqueName="fechaVenta"></telerik:GridBoundColumn>
                                <telerik:GridBoundColumn DataField="VENDEDOR" FilterControlAltText="Filter VENDEDOR column" HeaderText="ASESOR" SortExpression="VENDEDOR" UniqueName="VENDEDOR"></telerik:GridBoundColumn>
                                <telerik:GridBoundColumn DataField="ejecutivoCuenta" FilterControlAltText="Filter ejecutivoCuenta column" HeaderText="Ejecutivo de Cuenta" SortExpression="ejecutivoCuenta" UniqueName="ejecutivoCuenta"></telerik:GridBoundColumn>
                                <telerik:GridBoundColumn DataField="COD" FilterControlAltText="Filter COD column" HeaderText="SEC" SortExpression="COD" UniqueName="COD"></telerik:GridBoundColumn>
                                <telerik:GridBoundColumn DataField="IDCLIENTE" FilterControlAltText="Filter IDCLIENTE column" HeaderText="COD" SortExpression="IDCLIENTE" UniqueName="IDCLIENTE" Display="false"></telerik:GridBoundColumn>
                                <telerik:GridBoundColumn DataField="CLIENTE" FilterControlAltText="Filter CLIENTE column" HeaderText="RAZON SOCIAL" SortExpression="CLIENTE" UniqueName="CLIENTE"></telerik:GridBoundColumn>
                                <telerik:GridTemplateColumn DataField="SERVICIO" HeaderText="SERVICIO" SortExpression="SERVICIO">
                                    <ItemTemplate>
                                        <asp:LinkButton ID="lnkServicio" runat="server" CommandName="Ingresar" ForeColor="#006699" Font-Underline="true"><%# DataBinder.Eval(Container, "DataItem.SERVICIO") %></asp:LinkButton>
                                    </ItemTemplate>
                                </telerik:GridTemplateColumn>
                                <telerik:GridBoundColumn DataField="DETALLE" FilterControlAltText="Filter DETALLE column" HeaderText="DETALLE" SortExpression="DETALLE" UniqueName="DETALLE"></telerik:GridBoundColumn>
                                <telerik:GridBoundColumn DataField="fechaEntrega" FilterControlAltText="Filter fechaEntrega column" HeaderText="FECHA ENTREGA MÁXIMA" SortExpression="fechaEntrega" UniqueName="fechaEntrega"></telerik:GridBoundColumn>
                                <telerik:GridBoundColumn DataField="ACUERDO" FilterControlAltText="Filter ACUERDO column" HeaderText="ACUERDO" SortExpression="ACUERDO" UniqueName="ACUERDO"></telerik:GridBoundColumn>
                                <telerik:GridBoundColumn DataField="TASA" FilterControlAltText="Filter TASA column" HeaderText="TASA" SortExpression="TASA" UniqueName="TASA"></telerik:GridBoundColumn>
                                <telerik:GridBoundColumn DataField="ORIGEN" FilterControlAltText="Filter ORIGEN column" HeaderText="ORIGEN" SortExpression="ORIGEN" UniqueName="ORIGEN"></telerik:GridBoundColumn>
                                <telerik:GridTemplateColumn DataField="DOCUMENTOS" HeaderText="DOCUMENTOS RECIBIDOS/ESPECIFICADO" SortExpression="DOCUMENTOS">
                                    <ItemTemplate>
                                        <asp:Label ID="lblDocumentos" runat="server"></asp:Label>
                                    </ItemTemplate>
                                </telerik:GridTemplateColumn>
                                <telerik:GridTemplateColumn DataField="ASIGNACION" HeaderText="ASIGNACIÓN" SortExpression="ASIGNACION">
                                    <ItemTemplate>
                                        <asp:DropDownList ID="ddlAsignacion" runat="server" DataSourceID="SqlAsignacion" DataTextField="usu_nombre" DataValueField="usu_secuencial" OnSelectedIndexChanged="ddlAsignacion_SelectedIndexChanged" AutoPostBack="true"></asp:DropDownList>
                                    </ItemTemplate>
                                </telerik:GridTemplateColumn>
                                <telerik:GridTemplateColumn DataField="ESTADOPROC" HeaderText="ESTADO PROCESO" SortExpression="ESTADOPROC">
                                    <ItemTemplate>
                                        <asp:DropDownList ID="ddlEstadoProc" runat="server" DataSourceID="sqlEstadoProc" DataTextField="descripcion" DataValueField="idEstadoProc" AutoPostBack="true" OnSelectedIndexChanged="ddlEstadoProc_SelectedIndexChanged"></asp:DropDownList>
                                    </ItemTemplate>
                                </telerik:GridTemplateColumn>
                                <telerik:GridBoundColumn DataField="estadoProceso" FilterControlAltText="Filter estadoProceso column" HeaderText="estadoProceso" SortExpression="estadoProceso" UniqueName="estadoProceso" Display="false"></telerik:GridBoundColumn>
                                <telerik:GridTemplateColumn DataField="envio" HeaderText="MENSAJE" SortExpression="">
                                    <ItemTemplate>
                                        <asp:TextBox ID="txtObsAnalisis" runat="server" Width="200px" TextMode="MultiLine" Text='<%# DataBinder.Eval(Container, "DataItem.MENSAJE") %>'>
                                        </asp:TextBox>
                                    </ItemTemplate>
                                </telerik:GridTemplateColumn>
                                <telerik:GridBoundColumn DataField="fechaObsAnalisis" FilterControlAltText="Filter fechaObsAnalisis column" HeaderText="fechaObsAnalisis" SortExpression="fechaObsAnalisis" UniqueName="fechaObsAnalisis" Display="false"></telerik:GridBoundColumn>
                                   <telerik:GridBoundColumn DataField="OBSERVACION" FilterControlAltText="Filter OBSERVACION column" HeaderText="OBSERVACIONES ADICIONALES" SortExpression="OBSERVACION" UniqueName="OBSERVACION"></telerik:GridBoundColumn>

                                <telerik:GridTemplateColumn DataField="PERIODO" HeaderText="PERIODO" SortExpression="PERIODO" Display="false">
                                    <ItemTemplate>
                                        <table>
                                            <tr>
                                                <td>
                                                    <asp:Label ID="lblAnioDesde" runat="server" Text="Desde:" Visible="false"></asp:Label></td>
                                                <td>
                                                    <asp:Label ID="lblAnio" runat="server" Text='<%# DataBinder.Eval(Container, "DataItem.anio") %>' Visible="false"></asp:Label></td>
                                                <td>
                                                    <asp:Label ID="lblMes" runat="server" Text='<%# DataBinder.Eval(Container, "DataItem.mes") %>' Visible="false"></asp:Label></td>
                                            </tr>
                                            <tr>
                                                <td>
                                                    <asp:Label ID="lblAnioHasta" runat="server" Text="Hasta:" Visible="false"></asp:Label></td>
                                                <td>
                                                    <asp:Label ID="lblAnio2" runat="server" Text='<%# DataBinder.Eval(Container, "DataItem.anioHasta") %>' Visible="false"></asp:Label></td>
                                                <td>
                                                    <asp:Label ID="lblMes2" runat="server" Text='<%# DataBinder.Eval(Container, "DataItem.mesHasta") %>' Visible="false"></asp:Label></td>
                                            </tr>
                                        </table>
                                    </ItemTemplate>
                                </telerik:GridTemplateColumn>


                                <telerik:GridBoundColumn DataField="ESPECIFICACIONES" FilterControlAltText="Filter ESPECIFICACIONES column" HeaderText="ESPECIFICACIONES DEL CASO" SortExpression="ESPECIFICACIONES" UniqueName="ESPECIFICACIONES"></telerik:GridBoundColumn>
                             
                                <telerik:GridTemplateColumn DataField="RESPONSABLE" HeaderText="RESPONSABLE NOVEDADES" SortExpression="RESPONSABLE">
                                    <ItemTemplate>
                                        <asp:DropDownList ID="ddlNovedades" runat="server" DataSourceID="SqlAsignacion" DataTextField="usu_nombre" DataValueField="usu_secuencial" OnSelectedIndexChanged="ddlNovedades_SelectedIndexChanged" AutoPostBack="true"></asp:DropDownList>
                                    </ItemTemplate>
                                </telerik:GridTemplateColumn>
                                <telerik:GridButtonColumn ButtonType="ImageButton" CommandName="Editar" Display="false" ImageUrl="~/imagenes/GRABAR.png" Text="Editar" UniqueName="Editar"></telerik:GridButtonColumn>
                                <telerik:GridBoundColumn DataField="Id" FilterControlAltText="Filter Id column" HeaderText="Id" SortExpression="Id" UniqueName="Id" Display="false"></telerik:GridBoundColumn>
                                <telerik:GridBoundColumn DataField="IdServicio" FilterControlAltText="Filter IdServicio column" HeaderText="IdServicio" SortExpression="IdServicio" UniqueName="IdServicio" Display="false"></telerik:GridBoundColumn>
                                <telerik:GridBoundColumn DataField="asignacionUsuario" FilterControlAltText="Filter asignacionUsuario column" HeaderText="asignacionUsuario" SortExpression="asignacionUsuario" UniqueName="asignacionUsuario" Display="false"></telerik:GridBoundColumn>
                                <telerik:GridBoundColumn DataField="asignacionNovedades" FilterControlAltText="Filter asignacionNovedades column" HeaderText="asignacionNovedades" SortExpression="asignacionNovedades" UniqueName="asignacionNovedades" Display="false"></telerik:GridBoundColumn>



                                <telerik:GridBoundColumn DataField="MENSAJERECEPTOR" FilterControlAltText="Filter MENSAJERECEPTOR column" HeaderText="RESPUESTA" SortExpression="MENSAJERECEPTOR" UniqueName="MENSAJERECEPTOR"></telerik:GridBoundColumn>

                                <%--    <telerik:GridTemplateColumn DataField="respuesta" HeaderText="RESPUESTA" SortExpression="">
                                    <ItemTemplate>
                                        <asp:Label ID="txtRespuestaVendedor" runat="server" Width="90%">
                                        </asp:Label>
                                    </ItemTemplate>
                                </telerik:GridTemplateColumn>--%>
                                <telerik:GridTemplateColumn DataField="boton" HeaderText="" SortExpression="">
                                    <ItemTemplate>
                                        <asp:Button ID="Button1" runat="server" Text="Enviar mensaje" CommandName="MensajeEmisor" />
                                    </ItemTemplate>
                                </telerik:GridTemplateColumn>

                            </Columns>

                            <%--   <NestedViewTemplate>
                                <div style="width: 100%">
                                    <table style="width: 70%; margin: 0 auto">
                                        <tr>
                                            <td style="text-align: center; background-color: lightsteelblue">DETALLE DE OBSERVACIONES ANALISIS </td>
                                            <td style="text-align: center; background-color: lightsteelblue">FECHA DE LAS OBSERVACIONES </td>
                                            <td style="text-align: center; background-color: lightsteelblue">RESPUESTA DEL VENDEDOR </td>
                                        </tr>
                                        <tr>
                                            <td style="text-align: center;">
                                                <asp:TextBox ID="txtObsAnalisis" runat="server" Width="90%" TextMode="MultiLine" Text='<%# DataBinder.Eval(Container, "DataItem.observacionAnalisis") %>'>
                                                </asp:TextBox></td>
                                           <td style="text-align: center;">
                                                <telerik:RadDatePicker ID="txtFechaObs" DateInput-DisplayText="" runat="server" DateInput-DateFormat="dd/MM/yyyy" DateInput-DisplayDateFormat="dd/MM/yyyy"></telerik:RadDatePicker>
                                            </td>
                                            <td style="text-align: center;">
                                                <asp:Label ID="txtRespuestaVendedor" runat="server" Width="90%">
                                                </asp:Label></td>
                                             <td>
                                               
                                            </td>
                                        </tr>
                                 
                                    </table>
                                </div>
                            </NestedViewTemplate>--%>
                        </MasterTableView>
                    </telerik:RadGrid><asp:SqlDataSource ID="SqlAsignacion" runat="server" ConnectionString="<%$ ConnectionStrings:DB_9AE444_facturacionAvConnectionString %>" SelectCommand="SELECT [usu_secuencial], [usu_nombre] FROM [Usuario] where usu_estado = 'A'"></asp:SqlDataSource>
                    <asp:SqlDataSource ID="sqlEstadoProc" runat="server" ConnectionString="<%$ ConnectionStrings:DB_9AE444_facturacionAvConnectionString %>" SelectCommand="SELECT [idEstadoProc], [descripcion] FROM [gtestadoproceso] where estado = 'true' ORDER BY idEstadoProc"></asp:SqlDataSource>
                </div>
            </telerik:RadAjaxPanel>
        </div>
</asp:Content>
