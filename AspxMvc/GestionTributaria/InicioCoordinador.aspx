
<%@ Page Title="" Language="C#" MasterPageFile="~/Site1.Master" AutoEventWireup="true" CodeBehind="InicioCoordinador.aspx.cs" Inherits="AspxMvc.GestionTributaria.InicioCoordinador" %>
<asp:Content ID="Content1" ContentPlaceHolderID="head" runat="server">
    <style>
        .ops-dashboard {
            width: 100%;
            padding: 20px;
            background: #f4f8fb;
            font-family: 'Segoe UI', Arial, sans-serif;
        }

        .ops-header {
            padding: 18px 20px;
            border: 1px solid #d7e4ec;
            border-left: 6px solid #125b7c;
            border-radius: 8px;
            background: #ffffff;
            box-shadow: 0 8px 22px rgba(15, 23, 42, 0.06);
            margin-bottom: 16px;
        }

        .ops-header h1 {
            margin: 0;
            color: #102a43;
            font-size: 24px;
            font-weight: 850;
            letter-spacing: 0;
        }

        .ops-header span {
            display: block;
            margin-top: 4px;
            color: #607282;
            font-size: 13px;
            font-weight: 650;
        }

        .ops-kpis {
            display: grid;
            grid-template-columns: repeat(auto-fit, minmax(190px, 1fr));
            gap: 14px;
            margin-bottom: 16px;
        }

        .ops-kpi {
            min-height: 105px;
            padding: 16px;
            border: 1px solid #d7e4ec;
            border-radius: 8px;
            background: #ffffff;
            box-shadow: 0 8px 22px rgba(15, 23, 42, 0.06);
        }

        .ops-kpi strong {
            display: block;
            color: #607282;
            font-size: 11px;
            font-weight: 850;
            text-transform: uppercase;
            letter-spacing: 0;
            margin-bottom: 8px;
        }

        .ops-kpi span {
            display: block;
            color: #102a43;
            font-size: 28px;
            font-weight: 850;
            line-height: 1.1;
        }

        .ops-kpi small {
            display: block;
            color: #71869a;
            margin-top: 8px;
            font-size: 12px;
        }

        .ops-chart-grid {
            display: grid;
            grid-template-columns: minmax(280px, 1fr) minmax(280px, 1fr);
            gap: 16px;
            margin-bottom: 18px;
        }

        .ops-panel {
            min-width: 0;
            padding: 16px;
            border: 1px solid #d7e4ec;
            border-radius: 8px;
            background: #ffffff;
            box-shadow: 0 8px 22px rgba(15, 23, 42, 0.06);
        }

        .ops-panel h3 {
            margin: 0 0 12px;
            color: #18364a;
            font-size: 15px;
            font-weight: 850;
            letter-spacing: 0;
        }

        .ops-section-title {
            margin: 18px 0 10px;
            padding: 12px 16px;
            border-radius: 8px;
            background: #125b7c;
            color: #ffffff;
            font-size: 16px;
            font-weight: 850;
            letter-spacing: 0;
        }

        .ops-grid-wrap {
            padding: 16px;
            border: 1px solid #d7e4ec;
            border-radius: 8px;
            background: #ffffff;
            box-shadow: 0 8px 22px rgba(15, 23, 42, 0.06);
            overflow-x: auto;
        }

        .ops-filter {
            margin-bottom: 12px;
        }

        @media (max-width: 900px) {
            .ops-chart-grid {
                grid-template-columns: 1fr;
            }
        }
    </style>
</asp:Content>
<asp:Content ID="Content2" ContentPlaceHolderID="MainContent" runat="server">
        <telerik:RadAjaxManager ID="RadAjaxManager1" runat="server">
        </telerik:RadAjaxManager>
        <telerik:RadAjaxLoadingPanel ID="RadAjaxLoadingPanel1" runat="server" Skin="Default"></telerik:RadAjaxLoadingPanel>
        <telerik:RadAjaxPanel ID="RadAjaxPanel1" runat="server" Width="100%" LoadingPanelID="RadAjaxLoadingPanel1">

            <div id="body-bg">
                <%-- <div class="col-md-1">
                </div>
                <div class="col-md-11">
                    <a href="http://numerosasesoria.com/paginasusuarios/ingresosistema" title="">
                        <img alt="" src="../imagenes/LogoOneee.jpeg" class="auto-style3" /></a>&nbsp;&nbsp;&nbsp;&nbsp;
                            <span class="glyphicon glyphicon-user"></span>
                    <asp:Label ID="Label2" runat="server" Font-Size="15px"></asp:Label>
                    &nbsp;&nbsp;&nbsp;
                            <a href="http://numerosasesoria.com/paginasusuarios/ingresosistema" title="">Cerrar Sesión</a>
                </div>--%>
                <div class="ops-dashboard tw-ops-shell">
                    <div class="ops-header tw-ops-header">
                        <h1>Dashboard de coordinación</h1>
                        <span>Seguimiento de flujo y excepciones de ventas sin anticipo</span>
                    </div>
                    <div class="ops-kpis tw-ops-kpis">
                        <div class="ops-kpi tw-ops-kpi">
                            <strong>Novedades en flujo</strong>
                            <span><asp:Label ID="lblCoordFlujo" runat="server" Text="0"></asp:Label></span>
                            <small>Pendientes para responder</small>
                        </div>
                        <div class="ops-kpi tw-ops-kpi">
                            <strong>Casos del filtro</strong>
                            <span><asp:Label ID="lblCoordCasos" runat="server" Text="0"></asp:Label></span>
                            <small>Excepciones sin anticipo</small>
                        </div>
                        <div class="ops-kpi tw-ops-kpi">
                            <strong>No atendidos</strong>
                            <span><asp:Label ID="lblCoordNoAtendidos" runat="server" Text="0"></asp:Label></span>
                            <small>Requieren acción</small>
                        </div>
                        <div class="ops-kpi tw-ops-kpi">
                            <strong>Atendidos</strong>
                            <span><asp:Label ID="lblCoordAtendidos" runat="server" Text="0"></asp:Label></span>
                            <small>Ya gestionados</small>
                        </div>
                    </div>
                    <div class="ops-chart-grid tw-ops-chart-grid">
                        <div class="ops-panel tw-ops-panel">
                            <h3>Distribución de atención</h3>
                            <telerik:RadHtmlChart ID="chartCoordAtencion" runat="server" Width="100%" Height="300px" Skin="Bootstrap" Transitions="true">
                                <PlotArea>
                                    <Series>
                                        <telerik:PieSeries DataFieldY="Total" NameField="Estado" StartAngle="90">
                                            <LabelsAppearance DataFormatString="{0}" Position="OutsideEnd"></LabelsAppearance>
                                            <TooltipsAppearance DataFormatString="{0} casos"></TooltipsAppearance>
                                        </telerik:PieSeries>
                                    </Series>
                                </PlotArea>
                                <Legend>
                                    <Appearance Position="Bottom"></Appearance>
                                </Legend>
                            </telerik:RadHtmlChart>
                        </div>
                        <div class="ops-panel tw-ops-panel">
                            <h3>Carga por vendedor</h3>
                            <telerik:RadHtmlChart ID="chartCoordVendedor" runat="server" Width="100%" Height="300px" Skin="Bootstrap" Transitions="true">
                                <PlotArea>
                                    <Series>
                                        <telerik:ColumnSeries DataFieldY="Total" Name="Casos">
                                            <LabelsAppearance Visible="false"></LabelsAppearance>
                                            <TooltipsAppearance DataFormatString="{0} casos"></TooltipsAppearance>
                                        </telerik:ColumnSeries>
                                    </Series>
                                    <XAxis DataLabelsField="Vendedor">
                                        <LabelsAppearance RotationAngle="-45"></LabelsAppearance>
                                    </XAxis>
                                </PlotArea>
                                <Legend>
                                    <Appearance Visible="false"></Appearance>
                                </Legend>
                            </telerik:RadHtmlChart>
                        </div>
                    </div>
                </div>

                 <div class="col-md-12 ops-section-title tw-ops-section-title">
                    NOVEDADES PENDIENTES EN FLUJO
                </div>
                <div class="col-md-11 ops-grid-wrap tw-ops-grid-wrap">
                    <telerik:RadGrid ID="RadGrid1" runat="server" OnItemCommand="RadGrid1_ItemCommand">
                        <GroupingSettings CollapseAllTooltip="Collapse all groups" />
                        <MasterTableView AutoGenerateColumns="False">
                            <Columns>
                                 <telerik:GridBoundColumn DataField="COD" FilterControlAltText="Filter COD column" HeaderText="COD" SortExpression="COD" UniqueName="COD" Display="false">
                                    </telerik:GridBoundColumn>
                                  <telerik:GridBoundColumn DataField="sec" FilterControlAltText="Filter sec column" HeaderText="sec" SortExpression="sec" UniqueName="sec" Display="false">
                                    </telerik:GridBoundColumn>
                                  <telerik:GridBoundColumn DataField="idEmisor" Display="false" FilterControlAltText="Filter idEmisor column" HeaderText="idEmisor" SortExpression="idEmisor" UniqueName="idEmisor"></telerik:GridBoundColumn>
                                    <telerik:GridBoundColumn DataField="idReceptor" Display="false" FilterControlAltText="Filter idReceptor column" HeaderText="idReceptor" SortExpression="idReceptor" UniqueName="idReceptor"></telerik:GridBoundColumn>
                                <telerik:GridBoundColumn DataField="VENDEDOR" FilterControlAltText="Filter VENDEDOR column" HeaderText="VENDEDOR SERVICIO" SortExpression="VENDEDOR" UniqueName="VENDEDOR">
                                </telerik:GridBoundColumn>
                                <telerik:GridBoundColumn DataField="fechaVenta" FilterControlAltText="Filter fechaVenta column" HeaderText="FECHA INGRESO" SortExpression="fechaVenta" UniqueName="fechaVenta">
                                </telerik:GridBoundColumn>
<%--                                <telerik:GridBoundColumn DataField="PROCESO" FilterControlAltText="Filter PROCESO column" HeaderText="PROCESO" SortExpression="PROCESO" UniqueName="PROCESO">
                                </telerik:GridBoundColumn>--%>
                                <telerik:GridBoundColumn DataField="CLIENTE" FilterControlAltText="Filter CLIENTE column" HeaderText="CLIENTE" SortExpression="CLIENTE" UniqueName="CLIENTE">
                                </telerik:GridBoundColumn>
                                <telerik:GridBoundColumn DataField="SERVICIO" FilterControlAltText="Filter SERVICIO column" HeaderText="SERVICIO" SortExpression="SERVICIO" UniqueName="SERVICIO">
                                </telerik:GridBoundColumn>
                                <telerik:GridBoundColumn DataField="ESTADOPROCESO" FilterControlAltText="Filter ESTADOPROCESO column" HeaderText="ESTADO PROCESO" SortExpression="ESTADOPROCESO" UniqueName="ESTADOPROCESO">
                                </telerik:GridBoundColumn>
                                     <telerik:GridBoundColumn DataField="FECHA" FilterControlAltText="Filter FECHA column" HeaderText="FECHA ORIGEN" SortExpression="FECHA" UniqueName="FECHA">
                                </telerik:GridBoundColumn>
                                <telerik:GridBoundColumn DataField="MensajeEmisor" FilterControlAltText="Filter MensajeEmisor column" HeaderText="MENSAJE" SortExpression="MensajeEmisor" UniqueName="MensajeEmisor">
                                </telerik:GridBoundColumn>
                            <telerik:GridBoundColumn DataField="MensajeReceptor" FilterControlAltText="Filter MensajeReceptor column" HeaderText="RESPUESTA" SortExpression="MensajeReceptor" UniqueName="MensajeReceptor">
                                </telerik:GridBoundColumn>
                                   <telerik:GridTemplateColumn DataField="boton" HeaderText="" SortExpression="">
                                        <ItemTemplate>
                                            <asp:Button ID="btnReceptor" runat="server" Text="Responder" CommandName="MensajeReceptor" />
                                        </ItemTemplate>
                                       </telerik:GridTemplateColumn>
                                 <telerik:GridTemplateColumn DataField="ATENDIDO" HeaderText="ATENDIDO" SortExpression="ATENDIDO">
                                    <ItemTemplate>
                                        <asp:CheckBox ID="chkAtendido" runat="server"  Checked='<%# DataBinder.Eval(Container, "DataItem.atendido") %>' />
                                    </ItemTemplate>
                                </telerik:GridTemplateColumn>
                                  <telerik:GridButtonColumn ButtonType="ImageButton" CommandName="Editar" ImageUrl="~/imagenes/GRABAR.png" Text="Editar" UniqueName="Editar">
                                    </telerik:GridButtonColumn>
                            </Columns>
                        </MasterTableView>
                    </telerik:RadGrid>
                    <hr />
                     <div class="col-md-12 ops-section-title tw-ops-section-title">
                    VENTAS SIN ANTICIPO PENDIENTES
                </div>
                    <div class="ops-filter">
                             <asp:DropDownList ID="DropDownList1" runat="server" AutoPostBack="True" OnSelectedIndexChanged="DropDownList1_SelectedIndexChanged">
                                 <asp:ListItem Value ="1" Text ="Personales no atendidos"></asp:ListItem>
                                 <asp:ListItem Value ="2" Text ="Personales atendidos"></asp:ListItem>
                                 <asp:ListItem Value ="3" Text ="Todos"></asp:ListItem>
                                 <asp:ListItem Value ="4" Text ="Todos atendidos"></asp:ListItem>
                                 <asp:ListItem Value ="5" Text ="Todos no atendidos"></asp:ListItem>
                             </asp:DropDownList></div>
                    <telerik:RadGrid ID="RadGrid2" runat="server" OnItemCommand="RadGrid2_FlujoVentas_ItemCommand" OnNeedDataSource="RadGrid2_NeedDataSource">
                        <GroupingSettings CollapseAllTooltip="Collapse all groups" />
                        <MasterTableView DataKeyNames="COD" AutoGenerateColumns="False">
                            <Columns>
                                 <telerik:GridBoundColumn DataField="COD" FilterControlAltText="Filter COD column" HeaderText="COD" SortExpression="COD" UniqueName="COD" Display="false">
                                    </telerik:GridBoundColumn>
                                <telerik:GridBoundColumn DataField="sec" FilterControlAltText="Filter sec column" HeaderText="sec" SortExpression="sec" UniqueName="sec" Display="false">
                                    </telerik:GridBoundColumn>
                                  <telerik:GridBoundColumn DataField="idEmisor" Display="false" FilterControlAltText="Filter idEmisor column" HeaderText="idEmisor" SortExpression="idEmisor" UniqueName="idEmisor"></telerik:GridBoundColumn>
                                    <telerik:GridBoundColumn DataField="idReceptor" Display="false" FilterControlAltText="Filter idReceptor column" HeaderText="idReceptor" SortExpression="idReceptor" UniqueName="idReceptor"></telerik:GridBoundColumn>
                                <telerik:GridBoundColumn DataField="VENDEDOR" FilterControlAltText="Filter VENDEDOR column" HeaderText="VENDEDOR SERVICIO" SortExpression="VENDEDOR" UniqueName="VENDEDOR">
                                </telerik:GridBoundColumn>
                                <telerik:GridBoundColumn DataField="fechaVenta" FilterControlAltText="Filter fechaVenta column" HeaderText="FECHA INGRESO" SortExpression="fechaVenta" UniqueName="fechaVenta">
                                </telerik:GridBoundColumn>                             
                                <telerik:GridBoundColumn DataField="CLIENTE" FilterControlAltText="Filter CLIENTE column" HeaderText="CLIENTE" SortExpression="CLIENTE" UniqueName="CLIENTE">
                                </telerik:GridBoundColumn>
                                <telerik:GridBoundColumn DataField="SERVICIO" FilterControlAltText="Filter SERVICIO column" HeaderText="SERVICIO" SortExpression="SERVICIO" UniqueName="SERVICIO">
                                </telerik:GridBoundColumn>
                                <telerik:GridBoundColumn DataField="DETALLE" FilterControlAltText="Filter DETALLE column" HeaderText="DETALLE" SortExpression="DETALLE" UniqueName="DETALLE">
                                </telerik:GridBoundColumn>                            
                                <telerik:GridBoundColumn DataField="condicionesPago" FilterControlAltText="Filter condicionesPago column" HeaderText="CONDICIONES DE PAGO" SortExpression="condicionesPago" UniqueName="condicionesPago">
                                </telerik:GridBoundColumn>
                                <telerik:GridBoundColumn DataField="acuerdopago" FilterControlAltText="Filter acuerdopago column" HeaderText="ACUERDO DE PAGO" SortExpression="acuerdopago" UniqueName="acuerdopago">
                                </telerik:GridBoundColumn>           
                                <telerik:GridTemplateColumn DataField="ESTADOSERV" HeaderText="ESTADO" SortExpression="ESTADOSERV">
                                    <ItemTemplate>
                                        <asp:DropDownList ID="ddlEstadoServicio" runat="server">
                                            <asp:ListItem Text="Pendiente" Value="PENDIENTE"></asp:ListItem>
                                            <asp:ListItem Text="Aprobar excepción" Value="APROBADO"></asp:ListItem>
                                            <asp:ListItem Text="Rechazar" Value="RECHAZADO"></asp:ListItem>
                                        </asp:DropDownList>
                                    </ItemTemplate>
                                </telerik:GridTemplateColumn>
                                <telerik:GridTemplateColumn DataField="MOTIVO" HeaderText="MOTIVO" SortExpression="MOTIVO">
                                    <ItemTemplate>
                                        <asp:TextBox ID="txtMotivoNegado" runat="server"  Text= '<%# DataBinder.Eval(Container, "DataItem.observacionCoordinador") %>' TextMode="MultiLine"></asp:TextBox>
                                    </ItemTemplate>
                                </telerik:GridTemplateColumn>
                                          <telerik:GridBoundColumn DataField="MensajeEmisor" FilterControlAltText="Filter MensajeEmisor column" HeaderText="MENSAJE" SortExpression="MensajeEmisor" UniqueName="MensajeEmisor">
                                </telerik:GridBoundColumn>
                            <telerik:GridBoundColumn DataField="MensajeReceptor" FilterControlAltText="Filter MensajeReceptor column" HeaderText="RESPUESTA" SortExpression="MensajeReceptor" UniqueName="MensajeReceptor"></telerik:GridBoundColumn>
                    
                                 <telerik:GridBoundColumn DataField="estadoAprobado" FilterControlAltText="Filter estadoAprobado column" HeaderText="estadoAprobado" SortExpression="estadoAprobado" UniqueName="estadoAprobado" Display="false">
                                    </telerik:GridBoundColumn>
                                <telerik:GridTemplateColumn DataField="boton" HeaderText="" SortExpression="">
                                        <ItemTemplate>
                                            <asp:Button ID="btnReceptor" runat="server" Text="Responder" CommandName="MensajeReceptor" />
                                        </ItemTemplate>
                                    </telerik:GridTemplateColumn>
                                 <telerik:GridTemplateColumn DataField="ATENDIDO" HeaderText="ATENDIDO" SortExpression="ATENDIDO">
                                    <ItemTemplate>
                                        <asp:CheckBox ID="chkAtendido" runat="server" Checked='<%# DataBinder.Eval(Container, "DataItem.atendido") %>' />
                                    </ItemTemplate>
                                </telerik:GridTemplateColumn>
                                <telerik:GridButtonColumn ButtonType="ImageButton" CommandName="Editar" ImageUrl="~/imagenes/GRABAR.png" Text="Editar" UniqueName="Editar">
                                    </telerik:GridButtonColumn>
                            </Columns>
                        </MasterTableView>
                    </telerik:RadGrid>       
                </div>
                <div class="clearfix "></div>

                <!-- === END CONTENT === -->
                <!-- === BEGIN FOOTER === -->
                <div id="base">
                    <div class="container bottom-border padding-vert-30">
                        <div class="row">
                            <!-- Disclaimer -->
                            <!-- End Disclaimer -->
                            <!-- Contact Details -->
                            <!-- End Contact Details -->
                            <!-- Sample Menu -->
                            <!-- End Sample Menu -->
                        </div>
                    </div>
                </div>
                <!-- Footer -->
                <div id="footer" class="background-grey noprint">
                    <div class="container">
                        <div class="row">
                            <!-- Footer Menu -->
                            <!-- End Footer Menu -->
                            <!-- Copyright -->
                            <div id="copyright" class="col-md-12">
                                <p style="text-align: center">Copyright © <a href="http://www.hospitaliec.com">Hospitali</a> | Design: <a href="http://www.hospitaliec.com" title="Hospitali">Hospitali</a></p>
                            </div>
                            <!-- End Copyright -->
                        </div>
                    </div>
                </div>
            </div>
              <telerik:RadWindow ID="RadWindow1" runat="server" Width="600px" Height="500px">
            <ContentTemplate>
                <table style="margin: 0 auto; width: 90%">
                    <tr>
                        <td style="text-align: center; background-color: cornflowerblue; color: white; height: 50PX">
                            <h2>MENSAJE</h2>
                        </td>
                    </tr>
                    <tr>
                        <td style="text-align: center;">
                            <asp:TextBox ID="txtEnvio" runat="server" TextMode="MultiLine" Height="200px" Width="100%"></asp:TextBox>
                        </td>
                    </tr>
                </table>
                <div style="width: 100%; text-align: center">
                    <asp:Button ID="Button1" runat="server" Text="Enviar mensaje" OnClick="Button1_Click" />
                    <asp:Label ID="lblIdMensaje" runat="server" Visible="False"></asp:Label>
                </div>
            </ContentTemplate>
        </telerik:RadWindow>
        </telerik:RadAjaxPanel>
 </asp:Content>

