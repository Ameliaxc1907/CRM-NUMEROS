<%@ Page Language="C#" AutoEventWireup="true" CodeBehind="InicioVendedor.aspx.cs" Inherits="AspxMvc.GestionTributaria.InicioVendedor" %>

<!DOCTYPE html>

<html xmlns="http://www.w3.org/1999/xhtml">
<head runat="server">
    <style type="text/css">
        .modalLocal {
            position: fixed;
            z-index: 99999;
            height: 100%;
            width: 100%;
            top: 0;
            background-color: Black;
            filter: alpha(opacity=60);
            opacity: 0.6;
            -moz-opacity: 0.8;
        }

        .centerLocal {
            z-index: 100000;
            margin: 300px auto;
            padding: 10px;
            width: 40px;
            background-color: White;
            border-radius: 10px;
            filter: alpha(opacity=80);
            opacity: 1;
            -moz-opacity: 1;
        }

            .centerLocal img {
                /*height: 128px;*/
                width: 20px;
            }

        @font-face {
            font-family: 'code 128';
            src: url(../fonts/code128.ttf) format('truetype');
        }

        .barras {
            font-family: 'code 128';
        }

        /*tamaño cuadro de texto forzado*/
        .controlPersonalizado {
            height: 20px;
            font-size: small;
            padding: 0px 0px 4px 0px;
            line-height: 20px;
        }

        .ancholabelPrincipal {
            line-height: 16px;
        }

        div {
            padding: 1px 0;
            margin: 0;
        }

        .ops-dashboard {
            width: 100%;
            padding: 20px;
            background: #f4f8fb;
            font-family: 'Segoe UI', Arial, sans-serif;
            box-sizing: border-box;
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

        .ops-kpi,
        .ops-panel,
        .ops-grid-wrap {
            padding: 16px;
            border: 1px solid #d7e4ec;
            border-radius: 8px;
            background: #ffffff;
            box-shadow: 0 8px 22px rgba(15, 23, 42, 0.06);
        }

        .ops-kpi {
            min-height: 105px;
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

        .ops-panel,
        .ops-grid-wrap {
            min-width: 0;
            overflow-x: auto;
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
            box-sizing: border-box;
        }

        @media (max-width: 900px) {
            .ops-chart-grid {
                grid-template-columns: 1fr;
            }
        }
    </style>


    <meta http-equiv="Content-Type" content="text/html; charset=utf-8" />
    <meta charset="utf-8" />
    <meta name="viewport" content="width=device-width, initial-scale=1.0" />
    <script type="text/javascript" src="js/validaciones.js"></script>

    <title><%: Page.Title %></title>

    <meta http-equiv="Content-Type" content="text/html; charset=utf-8" />
    <!-- Favicon -->
    <link href="~/assets/img/icon.png" type="image/png" rel="shortcut icon" />
    <!-- Bootstrap Core CSS -->
    <link rel="stylesheet" href="~/assets/css/bootstrap.css" />
    <!-- Template CSS -->
    <%--<link rel="stylesheet" href="../assets/css/animate.css" />--%>
    <link rel="stylesheet" href="~/assets/css/font-awesome.css" />
    <link rel="stylesheet" href="~/assets/css/nexus.css" />
    <link rel="stylesheet" href="~/assets/css/responsive.css" />
    <link rel="stylesheet" href="~/assets/css/custom.css" />
    <link rel="stylesheet" href="../Content/tailwind.generated.css?v=20260601" />
    <!-- Google Fonts-->
    <link href="http://fonts.googleapis.com/css?family=Roboto+Condensed:400,300" rel="stylesheet" type="text/css" />
    <!-- Estilos Propios-->
    <link rel="stylesheet" href="~/EstilosExtras.css" />
    <script>(function(){try{var t=localStorage.getItem('crm-theme');if(t!=='dark'&&t!=='light'&&window.top&&window.top!==window){try{t=window.top.document.documentElement.getAttribute('data-theme');}catch(e){}}t=(t==='dark')?'dark':'light';document.documentElement.setAttribute('data-theme',t);document.documentElement.style.colorScheme=t;}catch(e){document.documentElement.setAttribute('data-theme','light');}})();</script>
    <link rel="stylesheet" href="../Content/crm-dark-theme.css?v=20261119-darkfix" />
    <script src="../Scripts/crm-theme.js?v=20261118-v2"></script>
</head>
<body>
    <form id="form1" runat="server">
        <telerik:RadScriptManager ID="RadScriptManager1" runat="server">
            <Scripts>
                <asp:ScriptReference Assembly="Telerik.Web.UI" Name="Telerik.Web.UI.Common.Core.js" />
                <asp:ScriptReference Assembly="Telerik.Web.UI" Name="Telerik.Web.UI.Common.jQuery.js" />
                <asp:ScriptReference Assembly="Telerik.Web.UI" Name="Telerik.Web.UI.Common.jQueryInclude.js" />
            </Scripts>
        </telerik:RadScriptManager>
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
                        <h1>Dashboard de vendedor</h1>
                        <a href="ComunicacionesResolucionesSri.aspx">Comunicaciones SRI</a>
                        <span>Novedades y casos devueltos para seguimiento comercial</span>
                    </div>
                    <div class="ops-kpis tw-ops-kpis">
                        <div class="ops-kpi tw-ops-kpi">
                            <strong>Novedades pendientes</strong>
                            <span><asp:Label ID="lblVenNovedades" runat="server" Text="0"></asp:Label></span>
                            <small>Observaciones por resolver</small>
                        </div>
                        <div class="ops-kpi tw-ops-kpi">
                            <strong>Casos pendientes</strong>
                            <span><asp:Label ID="lblVenPendientes" runat="server" Text="0"></asp:Label></span>
                            <small>Servicios negados o devueltos</small>
                        </div>
                        <div class="ops-kpi tw-ops-kpi">
                            <strong>Total activo</strong>
                            <span><asp:Label ID="lblVenTotal" runat="server" Text="0"></asp:Label></span>
                            <small>Trabajo visible del tablero</small>
                        </div>
                        <div class="ops-kpi tw-ops-kpi">
                            <strong>Cliente crítico</strong>
                            <span><asp:Label ID="lblVenClienteCritico" runat="server" Text="-"></asp:Label></span>
                            <small><asp:Label ID="lblVenClienteDetalle" runat="server" Text="0 casos"></asp:Label></small>
                        </div>
                    </div>
                    <div class="ops-chart-grid tw-ops-chart-grid">
                        <div class="ops-panel tw-ops-panel">
                            <h3>Composición del tablero</h3>
                            <telerik:RadHtmlChart ID="chartVenTipo" runat="server" Width="100%" Height="300px" Skin="Bootstrap" Transitions="true">
                                <PlotArea>
                                    <Series>
                                        <telerik:PieSeries DataFieldY="Total" NameField="Tipo" StartAngle="90">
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
                            <h3>Carga por cliente</h3>
                            <telerik:RadHtmlChart ID="chartVenCliente" runat="server" Width="100%" Height="300px" Skin="Bootstrap" Transitions="true">
                                <PlotArea>
                                    <Series>
                                        <telerik:ColumnSeries DataFieldY="Total" Name="Casos">
                                            <LabelsAppearance Visible="false"></LabelsAppearance>
                                            <TooltipsAppearance DataFormatString="{0} casos"></TooltipsAppearance>
                                        </telerik:ColumnSeries>
                                    </Series>
                                    <XAxis DataLabelsField="Cliente">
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
                                <telerik:GridBoundColumn DataField="VENDEDOR" FilterControlAltText="Filter VENDEDOR column" HeaderText="VENDEDOR SERVICIO" SortExpression="VENDEDOR" UniqueName="VENDEDOR">
                                </telerik:GridBoundColumn>
                                <telerik:GridBoundColumn DataField="fechaVenta" FilterControlAltText="Filter fechaVenta column" HeaderText="FECHA INGRESO" SortExpression="fechaVenta" UniqueName="fechaVenta">
                                </telerik:GridBoundColumn>
                                <telerik:GridBoundColumn DataField="PROCESO" FilterControlAltText="Filter PROCESO column" HeaderText="PROCESO" SortExpression="PROCESO" UniqueName="PROCESO">
                                </telerik:GridBoundColumn>
                                <telerik:GridBoundColumn DataField="CLIENTE" FilterControlAltText="Filter CLIENTE column" HeaderText="CLIENTE" SortExpression="CLIENTE" UniqueName="CLIENTE">
                                </telerik:GridBoundColumn>
                                <telerik:GridBoundColumn DataField="SERVICIO" FilterControlAltText="Filter SERVICIO column" HeaderText="SERVICIO" SortExpression="SERVICIO" UniqueName="SERVICIO">
                                </telerik:GridBoundColumn>
                                <telerik:GridBoundColumn DataField="DETALLE" FilterControlAltText="Filter DETALLE column" HeaderText="DETALLE" SortExpression="DETALLE" UniqueName="DETALLE">
                                </telerik:GridBoundColumn>
                                <telerik:GridBoundColumn DataField="OBSERVACION" FilterControlAltText="Filter OBSERVACION column" HeaderText="DETALLE DE OBSERVACIONES DE ANALISIS" SortExpression="OBSERVACION" UniqueName="OBSERVACION">
                                </telerik:GridBoundColumn>
                                <telerik:GridBoundColumn DataField="FECHA" FilterControlAltText="Filter FECHA column" HeaderText="FECHA DE LAS OBSERVACIONES" SortExpression="DETALLE" UniqueName="FECHA">
                                </telerik:GridBoundColumn>
                                 <telerik:GridTemplateColumn DataField="RESPUESTA" HeaderText="RESPUESTA" SortExpression="RESPUESTA">
                                    <ItemTemplate>
                                        <asp:TextBox ID="txtRespuesta" runat="server"></asp:TextBox>
                                    </ItemTemplate>
                                </telerik:GridTemplateColumn> 
                                <telerik:GridTemplateColumn DataField="ENVIO" HeaderText="ENVIAR A FLUJO ESTADO PROCESO ANALISIS" SortExpression="ENVIO">
                                    <ItemTemplate>
                                        <asp:DropDownList ID="ddlEstadoAnalisis" runat="server">
                                            <asp:ListItem>NO</asp:ListItem>
                                            <asp:ListItem>SI</asp:ListItem>
                                        </asp:DropDownList>
                                    </ItemTemplate>
                                </telerik:GridTemplateColumn>
                                <telerik:GridButtonColumn ButtonType="ImageButton" CommandName="Editar" ImageUrl="~/imagenes/GRABAR.png" Text="Editar" UniqueName="Editar">
                                    </telerik:GridButtonColumn>
                            </Columns>
                        </MasterTableView>
                    </telerik:RadGrid>
                     <hr />
                     <div class="col-md-12 ops-section-title tw-ops-section-title">
                    CASOS PENDIENTES DE APROBACIÓN
                </div>
                    <telerik:RadGrid ID="RadGrid2" runat="server" OnItemCommand="RadGrid2_ItemCommand">
                        <GroupingSettings CollapseAllTooltip="Collapse all groups" />
                        <MasterTableView DataKeyNames="COD" AutoGenerateColumns="False">
                            <Columns>
                                 <telerik:GridBoundColumn DataField="COD" FilterControlAltText="Filter COD column" HeaderText="COD" SortExpression="COD" UniqueName="COD" Display="false">
                                    </telerik:GridBoundColumn>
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
                                <telerik:GridBoundColumn DataField="acuerdopago" FilterControlAltText="Filter acuerdopago column" HeaderText="CONDICIONES DE PAGO" SortExpression="acuerdopago" UniqueName="acuerdopago">
                                </telerik:GridBoundColumn>
                                <telerik:GridBoundColumn DataField="OBSERVACION" FilterControlAltText="Filter OBSERVACION column" HeaderText="OBSERVACIÓN DEL COORDINADOR" SortExpression="OBSERVACION" UniqueName="OBSERVACION">
                                </telerik:GridBoundColumn>
                                <telerik:GridTemplateColumn DataField="ESTADOSERV" HeaderText="DESEA ELIMINAR EL SERVICIO" SortExpression="ESTADOSERV">
                                    <ItemTemplate>
                                        <asp:DropDownList ID="ddlEstadoServicio" runat="server">
                                            <asp:ListItem>NO</asp:ListItem>
                                            <asp:ListItem>SI</asp:ListItem>
                                        </asp:DropDownList>
                                    </ItemTemplate>
                                </telerik:GridTemplateColumn>
                                <telerik:GridTemplateColumn DataField="REENVIAR" HeaderText="REENVIAR A COORDINADOR" SortExpression="REENVIAR">
                                    <ItemTemplate>
                                        <asp:DropDownList ID="ddlReenviar" runat="server">
                                            <asp:ListItem>NO</asp:ListItem>
                                            <asp:ListItem>SI</asp:ListItem>
                                        </asp:DropDownList>
                                    </ItemTemplate>
                                </telerik:GridTemplateColumn>
                                 <telerik:GridButtonColumn ButtonType="ImageButton" CommandName="Editar" ImageUrl="~/imagenes/GRABAR.png" Text="Editar" UniqueName="Editar">
                                    </telerik:GridButtonColumn>
                                <telerik:GridBoundColumn DataField="estado" FilterControlAltText="Filter estado column" HeaderText="estado" SortExpression="estado" UniqueName="estado" Display="false">
                                    </telerik:GridBoundColumn>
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
        </telerik:RadAjaxPanel>
    </form>
</body>
</html>

