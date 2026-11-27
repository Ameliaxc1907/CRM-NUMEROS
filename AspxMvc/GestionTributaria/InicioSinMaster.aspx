<%@ Page Language="C#" AutoEventWireup="true" CodeBehind="InicioSinMaster.aspx.cs" Inherits="AspxMvc.GestionTributaria.InicioSinMaster" %>

<!DOCTYPE html>

<html xmlns="http://www.w3.org/1999/xhtml">
<head runat="server">
<meta http-equiv="Content-Type" content="text/html; charset=utf-8"/>
    <meta charset="utf-8" />
    <meta name="viewport" content="width=device-width, initial-scale=1.0" />
    <script type="text/javascript" src="js/validaciones.js"></script>

    <title>IVA</title>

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
    <!-- Google Fonts-->
    <link href="http://fonts.googleapis.com/css?family=Roboto+Condensed:400,300" rel="stylesheet" type="text/css" />
    <!-- Estilos Propios-->
    <link rel="stylesheet" href="~/EstilosExtras.css" />
    <style>
        .dashboard-shell {
            margin: 20px 0;
            padding: 18px;
            border: 1px solid #d7e4ec;
            border-radius: 8px;
            background: #f4f8fb;
            font-family: 'Segoe UI', Arial, sans-serif;
        }

        .dashboard-header {
            margin-bottom: 14px;
            padding: 14px 18px;
            border-left: 6px solid #125b7c;
            border-radius: 8px;
            background: #ffffff;
            color: #102a43;
            box-shadow: 0 8px 22px rgba(15, 23, 42, 0.06);
        }

        .dashboard-header h2 {
            margin: 0;
            font-size: 22px;
            font-weight: 850;
            letter-spacing: 0;
        }

        .dashboard-kpis {
            display: grid;
            grid-template-columns: repeat(auto-fit, minmax(180px, 1fr));
            gap: 14px;
            margin-bottom: 16px;
        }

        .dashboard-kpi,
        .dashboard-panel {
            padding: 16px;
            border: 1px solid #d7e4ec;
            border-radius: 8px;
            background: #ffffff;
            box-shadow: 0 8px 22px rgba(15, 23, 42, 0.06);
        }

        .dashboard-kpi strong {
            display: block;
            color: #607282;
            font-size: 11px;
            font-weight: 850;
            text-transform: uppercase;
            letter-spacing: 0;
            margin-bottom: 8px;
        }

        .dashboard-kpi span {
            display: block;
            color: #102a43;
            font-size: 28px;
            font-weight: 850;
            line-height: 1.1;
        }

        .dashboard-kpi small {
            display: block;
            color: #71869a;
            margin-top: 8px;
            font-size: 12px;
        }

        .dashboard-grid {
            display: grid;
            grid-template-columns: minmax(0, 2fr) minmax(280px, 1fr);
            gap: 16px;
        }

        .movement-table-wrap {
            overflow-x: auto;
        }

        .movement-table {
            min-width: 1050px;
            border-collapse: collapse;
        }

        .movement-table th,
        .movement-table td {
            padding: 9px 10px;
            border-bottom: 1px solid #edf2f7;
            text-align: center;
            white-space: nowrap;
        }

        .movement-table th:first-child,
        .movement-table td:first-child {
            text-align: left;
            font-weight: 800;
            background: #f8fafc;
        }

        @media (max-width: 980px) {
            .dashboard-grid {
                grid-template-columns: 1fr;
            }
        }
    </style>
    <script>(function(){try{var t=localStorage.getItem('crm-theme');if(t!=='dark'&&t!=='light'&&window.top&&window.top!==window){try{t=window.top.document.documentElement.getAttribute('data-theme');}catch(e){}}t=(t==='dark')?'dark':'light';document.documentElement.setAttribute('data-theme',t);document.documentElement.style.colorScheme=t;}catch(e){document.documentElement.setAttribute('data-theme','light');}})();</script>
    <link rel="stylesheet" href="../Content/crm-dark-theme.css?v=20261127-dark-v4" />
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
    <telerik:RadAjaxLoadingPanel ID="RadAjaxLoadingPanel1" runat="server" Skin="Default"></telerik:RadAjaxLoadingPanel>
    <telerik:RadAjaxPanel ID="RadAjaxPanel1" runat="server" Width="100%" LoadingPanelID="RadAjaxLoadingPanel1">
        <div class="dashboard-shell">
            <div class="dashboard-header">
                <h2>Dashboard de movimientos</h2>
            </div>
            <div class="dashboard-kpis">
                <div class="dashboard-kpi">
                    <strong>Total anual</strong>
                    <span><asp:Label ID="lblDashboardTotal" runat="server" Text="0"></asp:Label></span>
                    <small>Ingresos, compras y retenciones</small>
                </div>
                <div class="dashboard-kpi">
                    <strong>Promedio mensual</strong>
                    <span><asp:Label ID="lblDashboardPromedio" runat="server" Text="0"></asp:Label></span>
                    <small>Meses con movimiento</small>
                </div>
                <div class="dashboard-kpi">
                    <strong>Mes con mayor carga</strong>
                    <span><asp:Label ID="lblDashboardMesMayor" runat="server" Text="-"></asp:Label></span>
                    <small><asp:Label ID="lblDashboardMesMayorDetalle" runat="server" Text="0 movimientos"></asp:Label></small>
                </div>
                <div class="dashboard-kpi">
                    <strong>Alertas de incremento</strong>
                    <span><asp:Label ID="lblDashboardAlertas" runat="server" Text="0"></asp:Label></span>
                    <small>Meses por encima del 25%</small>
                </div>
            </div>
            <div class="dashboard-grid">
                <div class="dashboard-panel">
                    <telerik:RadHtmlChart ID="chartMovimientosMensuales" runat="server" Width="100%" Height="320px" Skin="Bootstrap" Transitions="true">
                        <PlotArea>
                            <Series>
                                <telerik:ColumnSeries DataFieldY="Ingresos" Name="Ingresos">
                                    <LabelsAppearance Visible="false"></LabelsAppearance>
                                    <TooltipsAppearance DataFormatString="{0} ingresos"></TooltipsAppearance>
                                </telerik:ColumnSeries>
                                <telerik:ColumnSeries DataFieldY="Compras" Name="Compras">
                                    <LabelsAppearance Visible="false"></LabelsAppearance>
                                    <TooltipsAppearance DataFormatString="{0} compras"></TooltipsAppearance>
                                </telerik:ColumnSeries>
                                <telerik:LineSeries DataFieldY="Retenciones" Name="Retenciones">
                                    <LabelsAppearance Visible="false"></LabelsAppearance>
                                    <TooltipsAppearance DataFormatString="{0} retenciones"></TooltipsAppearance>
                                </telerik:LineSeries>
                            </Series>
                            <XAxis DataLabelsField="Mes">
                                <LabelsAppearance RotationAngle="-45"></LabelsAppearance>
                            </XAxis>
                        </PlotArea>
                        <Legend>
                            <Appearance Position="Bottom"></Appearance>
                        </Legend>
                    </telerik:RadHtmlChart>
                </div>
                <div class="dashboard-panel">
                    <telerik:RadHtmlChart ID="chartMovimientosTipo" runat="server" Width="100%" Height="320px" Skin="Bootstrap" Transitions="true">
                        <PlotArea>
                            <Series>
                                <telerik:PieSeries DataFieldY="Total" NameField="Tipo" StartAngle="90">
                                    <LabelsAppearance DataFormatString="{0}" Position="OutsideEnd"></LabelsAppearance>
                                    <TooltipsAppearance DataFormatString="{0} movimientos"></TooltipsAppearance>
                                </telerik:PieSeries>
                            </Series>
                        </PlotArea>
                        <Legend>
                            <Appearance Position="Bottom"></Appearance>
                        </Legend>
                    </telerik:RadHtmlChart>
                </div>
            </div>
        </div>
        <div class="movement-table-wrap">
        <table class="nav-justified movement-table">
            <tr>
                <td colspan="4" class="text-center">

                    <h2>
                        <asp:Label ID="lblServicio" runat="server"></asp:Label></h2>
                    <hr />
                </td>
            </tr>
            <tr>
                <td style="background-color: #b9d5de; width: 15%">
                    <h2>Cliente:</h2>
                    <asp:Label ID="lblIdCli" runat="server" Visible="False"></asp:Label>
                    <asp:Label ID="lblIdServicio" runat="server" Visible="False"></asp:Label>
                </td>
                <td colspan="3" style="background-color: #b9d5de">
                    <h2>
                        <asp:Label ID="lblNombre" runat="server"></asp:Label></h2>
                    <asp:DropDownList ID="cbx_opcion" runat="server" AutoPostBack="True" OnSelectedIndexChanged="cbx_opcion_SelectedIndexChanged" Width="100%" Visible="False">
                        <asp:ListItem Value="N">NOMBRE</asp:ListItem>
                        <asp:ListItem Value="C">CEDULA/RUC</asp:ListItem>
                    </asp:DropDownList>
                    <telerik:RadAutoCompleteBox ID="txtNombreC" runat="server" Culture="es-ES" DataSourceID="SqlDataSource1" DataTextField="nombreRazonSocial" DataValueField="codCliente" EmptyMessage="Seleccione Cliente" OnDataSourceSelect="txtNombreC_DataSourceSelect1" OnEntryAdded="txtNombreC_EntryAdded1" Visible="False" Width="100%">
                    </telerik:RadAutoCompleteBox>
                    <asp:SqlDataSource ID="SqlDataSource1" runat="server" ConnectionString="<%$ ConnectionStrings:DB_9AE444_facturacionAvConnectionString %>" SelectCommand="SELECT [codCliente], [nombreRazonSocial] FROM [CLIENTES]"></asp:SqlDataSource>
                    <asp:Label ID="lblIdMovimiento" runat="server" Visible="false"></asp:Label>
                </td>
            </tr>
            <tr>
                <td colspan="4" class="text-center label-info">
                    <h3 class="label label-info" style="font-size: 14px">INFORMACIÓN PERSONAL</h3>
            </tr>
            <tr>
                <td class="auto-style7">Tipo:</td>
                <td class="auto-style7">
                    <asp:DropDownList ID="ddlTipo" runat="server">
                        <asp:ListItem>MANEJO</asp:ListItem>
                        <asp:ListItem>GENERAL</asp:ListItem>
                        <asp:ListItem>NUEVO</asp:ListItem>
                    </asp:DropDownList>
                </td>
                <td class="auto-style7">Tipo Actividad 1:</td>
                <td class="auto-style7">
                    <asp:DropDownList ID="ddlActividad1" runat="server">
                    </asp:DropDownList>
                </td>
            </tr>
            <tr>
                <td>Declaración:</td>
                <td>
                    <asp:DropDownList ID="ddlDeclaracion" runat="server">
                    </asp:DropDownList>
                    <asp:DropDownList ID="ddlRegimen" runat="server" Visible="False">
                    </asp:DropDownList>
                </td>
                <td>Tipo Actividad 2:</td>
                <td>
                    <asp:DropDownList ID="ddlActividad2" runat="server">
                    </asp:DropDownList>
                </td>
            </tr>
            <tr>
                <td class="auto-style6">Periodo:</td>
                <td class="auto-style6">
                    <asp:DropDownList ID="ddlPeriodicidad" runat="server" AutoPostBack="True" Enabled="False" OnSelectedIndexChanged="ddlPeriodicidad_SelectedIndexChanged">
                    </asp:DropDownList>
                </td>
                <td class="auto-style6">
                    <asp:Label ID="lblTipoPeriodicidad" runat="server" Text="mes/semestre:" Visible="False"></asp:Label>
                </td>
                <td class="auto-style6">
                    <asp:DropDownList ID="ddlMes" runat="server" AutoPostBack="True" OnSelectedIndexChanged="ddlMes_SelectedIndexChanged" Visible="False">
                        <asp:ListItem Value="0">AGREGAR MES</asp:ListItem>
                        <asp:ListItem Value="1">ENERO</asp:ListItem>
                        <asp:ListItem Value="2">FEBRERO</asp:ListItem>
                        <asp:ListItem Value="3">MARZO</asp:ListItem>
                        <asp:ListItem Value="4">ABRIL</asp:ListItem>
                        <asp:ListItem Value="5">MAYO</asp:ListItem>
                        <asp:ListItem Value="6">JUNIO</asp:ListItem>
                        <asp:ListItem Value="7">JULIO</asp:ListItem>
                        <asp:ListItem Value="8">AGOSTO</asp:ListItem>
                        <asp:ListItem Value="9">SEPTIEMBRE</asp:ListItem>
                        <asp:ListItem Value="10">OCTUBRE</asp:ListItem>
                        <asp:ListItem Value="11">NOVIEMBRE</asp:ListItem>
                        <asp:ListItem Value="12">DICIEMBRE</asp:ListItem>
                    </asp:DropDownList>
                    <asp:DropDownList ID="ddlSemestre" runat="server" AutoPostBack="True" OnSelectedIndexChanged="ddlSemestre_SelectedIndexChanged" Visible="False">
                        <asp:ListItem Value="0">AGREGAR SEMESTRE</asp:ListItem>
                        <asp:ListItem>PRIMERO</asp:ListItem>
                        <asp:ListItem>SEGUNDO</asp:ListItem>
                    </asp:DropDownList>
                </td>
            </tr>
            <tr>
                <td class="auto-style6">
                    <asp:Label ID="Label1" runat="server" Text="Periodo:"></asp:Label>
                </td>
                <td class="auto-style6" colspan="3">
                    <table style="width: 100%">
                        <tr>
                            <td>
                                <asp:Label ID="lblDesde" runat="server" Text="Desde:" Visible="False"></asp:Label>
                                &nbsp;<asp:Label ID="lblAnioInicio" runat="server" Text="Año:" Visible="False"></asp:Label>
                                &nbsp;<asp:TextBox ID="txtAnioInicio" runat="server" CssClass="controlPersonalizado" Visible="False" Width="50px" Enabled="False"></asp:TextBox>
                                &nbsp;<asp:Label ID="lblMesInicio" runat="server" Text="Mes:" Visible="False"></asp:Label>
                                &nbsp;<asp:DropDownList ID="ddlMesInicio" runat="server" Visible="False" Enabled="False">
                                </asp:DropDownList>
                                &nbsp;&nbsp;&nbsp;
                        <asp:Label ID="lblHasta" runat="server" Text="Hasta:" Visible="False"></asp:Label>
                                &nbsp;<asp:Label ID="lblAnioHasta" runat="server" Text="Año:" Visible="False"></asp:Label>
                                &nbsp;<asp:TextBox ID="txtAnioFinal" runat="server" Visible="False" Width="50px" Enabled="False"></asp:TextBox>
                                &nbsp;<asp:Label ID="lblMesHasta" runat="server" Text="Mes:" Visible="False"></asp:Label>
                                &nbsp;<asp:DropDownList ID="ddlMesFinal" runat="server" Visible="False" Enabled="False">
                                </asp:DropDownList></td>
                        </tr>
                    </table>
                </td>
            </tr>
            <tr>
                <td></td>
                <td colspan="3">
                    <asp:CheckBoxList ID="chkActividades" runat="server" RepeatColumns="6" Visible="False">
                    </asp:CheckBoxList>
                </td>
            </tr>
            <tr>
                <td></td>
                <td>
                    <asp:Label ID="lblEdad" runat="server" Visible="False"></asp:Label>
                </td>
                <td></td>
                <td>
                    <asp:Label ID="lblTerceraEdad" runat="server" Visible="False"></asp:Label>
                </td>
            </tr>
            <tr>
                <td></td>
                <td>
                    <asp:DropDownList ID="ddlDiscapacidad" runat="server" AutoPostBack="True" OnSelectedIndexChanged="ddlDiscapacidad_SelectedIndexChanged" Visible="False">
                        <asp:ListItem>NO</asp:ListItem>
                        <asp:ListItem>SI</asp:ListItem>
                    </asp:DropDownList>
                </td>
                <td>
                    <asp:Label ID="lblPorcDis" runat="server" ForeColor="#0066FF" Text="Porcentaje discapacidad:" Visible="False"></asp:Label>
                </td>
                <td>
                    <asp:TextBox ID="txtPorcDiscapacidad" runat="server" CssClass="auto-style7" Visible="False" Width="100%"></asp:TextBox>
                </td>
            </tr>
            <tr>
                <td colspan="4" class="text-center label-info">
                    <h3 class="label label-info" style="font-size: 14px">REBAJA CREDITO TRIBUTARIO</h3>
                </td>
            </tr>
            <tr>
                <td>Valor:</td>
                <td>$<asp:TextBox ID="txtRebaja" runat="server" CssClass="controlPersonalizado"></asp:TextBox>
                </td>
                <td></td>
                <td></td>
            </tr>
            <tr>
                <td colspan="4" class="text-center label-info">
                    <h3 class="label label-info" style="font-size: 14px">CREDITO TRIBUTARIO</h3>
                </td>
            </tr>
            <tr>
                <td>Compras:</td>
                <td>$<asp:TextBox ID="txtCompras" runat="server" CssClass="controlPersonalizado"></asp:TextBox>
                </td>
                <td>Retenciones:</td>
                <td>$<asp:TextBox ID="txtRetenciones" runat="server" CssClass="controlPersonalizado"></asp:TextBox>
                </td>
            </tr>
            <tr>
                <td colspan="4" class="text-center label-info">
                    <h3 class="label label-info" style="font-size: 14px">VALORES PENDIENTE DE PAGO PERIODO ANTERIOR POR VENTAS A CREDITO</h3>
                </td>
            </tr>
            <tr>
                <td>Valor:</td>
                <td>$<asp:TextBox ID="txtIva" runat="server" CssClass="controlPersonalizado"></asp:TextBox>
                </td>
                <td>
                    <asp:TextBox ID="txtFactor" runat="server" CssClass="controlPersonalizado" Visible="False"></asp:TextBox>
                </td>
                <td></td>
            </tr>
            <tr>
                <td>

                    <asp:CheckBox ID="CheckBox1" runat="server" Text="Realizar ventas a crédito" AutoPostBack="True" OnCheckedChanged="CheckBox1_CheckedChanged" />

                </td>
                <td colspan="3">
                    <asp:Panel ID="pnlVentas" runat="server">
                        <asp:Label ID="lblMesAPagar" runat="server" Text="Mes a pagar"></asp:Label>
                        <asp:DropDownList ID="ddlMesAPagar" runat="server">
                            <asp:ListItem>0</asp:ListItem>
                            <asp:ListItem>1</asp:ListItem>
                            <asp:ListItem>2</asp:ListItem>
                            <asp:ListItem>3</asp:ListItem>
                        </asp:DropDownList>
                        <asp:Label ID="lblCOPCI" runat="server" Text="Tamaño COPCI"></asp:Label>
                        <asp:DropDownList ID="ddlCopci" runat="server">
                            <asp:ListItem>NO APLICA</asp:ListItem>
                            <asp:ListItem>MICRO</asp:ListItem>
                            <asp:ListItem>PEQUEÑA</asp:ListItem>
                            <asp:ListItem>MEDIANA</asp:ListItem>
                        </asp:DropDownList>
                    </asp:Panel>
                </td>
            </tr>
            <tr>
                <td>
                    <asp:CheckBox ID="CheckBox2" runat="server" Text="Fuente agente de retención" AutoPostBack="True" OnCheckedChanged="CheckBox2_CheckedChanged" />
                </td>
                <td colspan="3">
                    <asp:Panel ID="pnlPorcentaje" runat="server">
                        <table>
                            <tr>
                                <td>
                                    <asp:Label ID="lblPorcentaje" runat="server" Text="Porcentaje"></asp:Label>
                                </td>
                                <td>
                                    <asp:Label ID="lblValor" runat="server" Text="Valor"></asp:Label>
                                </td>
                            </tr>
                            <tr>
                                <td>
                                    <asp:Label ID="lblPorcentaje0" runat="server" Text="Porcentaje 10%"></asp:Label>
                                </td>
                                <td>
                                    <asp:TextBox ID="txt10" runat="server"></asp:TextBox>
                                </td>
                            </tr>
                            <tr>
                                <td>
                                    <asp:Label ID="lblPorcentaje1" runat="server" Text="Porcentaje 20%"></asp:Label>
                                </td>
                                <td>
                                    <asp:TextBox ID="txt20" runat="server"></asp:TextBox>
                                </td>
                            </tr>
                            <tr>
                                <td>
                                    <asp:Label ID="lblPorcentaje2" runat="server" Text="Porcentaje 30%"></asp:Label>
                                </td>
                                <td>
                                    <asp:TextBox ID="txt30" runat="server"></asp:TextBox>
                                </td>
                            </tr>
                            <tr>
                                <td>
                                    <asp:Label ID="lblPorcentaje3" runat="server" Text="Porcentaje 50%"></asp:Label>
                                </td>
                                <td>
                                    <asp:TextBox ID="txt50" runat="server"></asp:TextBox>
                                </td>
                            </tr>
                            <tr>
                                <td>
                                    <asp:Label ID="lblPorcentaje4" runat="server" Text="Porcentaje 70%"></asp:Label>
                                </td>
                                <td>
                                    <asp:TextBox ID="txt70" runat="server"></asp:TextBox>
                                </td>
                            </tr>
                            <tr>
                                <td>
                                    <asp:Label ID="lblPorcentaje5" runat="server" Text="Porcentaje 100%"></asp:Label>
                                </td>
                                <td>
                                    <asp:TextBox ID="txt100" runat="server"></asp:TextBox>
                                </td>
                            </tr>
                        </table>
                    </asp:Panel>
                </td>
            </tr>
            <tr>
                <td colspan="4" class="text-center label-info">
                    <h3 class="label label-info" style="font-size: 14px">REGISTRE EL PAGO PREVIO EN CASO DE DECLARACIONES SUSTITUTIVAS</h3>
                </td>
            </tr>
            <tr>
                <td>Valor Interes:</td>
                <td>$<asp:TextBox ID="txtInteres" runat="server" CssClass="controlPersonalizado"></asp:TextBox>
                </td>
                <td></td>
                <td></td>
            </tr>
            <tr>
                <td>Valor Impuestos:</td>
                <td>$<asp:TextBox ID="txtImpuesto" runat="server" CssClass="controlPersonalizado"></asp:TextBox>
                </td>
                <td></td>
                <td></td>
            </tr>
            <tr>
                <td>Valor Multas:</td>
                <td>$<asp:TextBox ID="txtMulta" runat="server" CssClass="controlPersonalizado"></asp:TextBox>
                </td>
                <td></td>
                <td></td>
            </tr>
            <tr>
                <td colspan="4" style="text-align: center">
                    <asp:ImageButton ID="ImageButton1" runat="server" ImageUrl="~/imagenes/avanzar.png" OnClick="ImageButton1_Click" Width="45px" Visible="False" />
                </td>
            </tr>
        </table>
        </div>
        <table class="nav-justified">
            <tr>
                <td colspan="13" class="bottom-border text-center">
                    <h2>MOVIMIENTOS</h2>
                </td>
            </tr>
            <tr>
                <td>CANTIDAD DE MOVIMIENTOS</td>
                <td>ENERO</td>
                <td>FEBRERO</td>
                <td>MARZO</td>
                <td>ABRIL</td>
                <td>MAYO</td>
                <td>JUNIO</td>
                <td>JULIO</td>
                <td>AGOSTO</td>
                <td>SEPTIEMBRE</td>
                <td>OCTUBRE</td>
                <td>NOVIEMBRE</td>
                <td>DICIEMBRE</td>
            </tr>
            <tr>
                <td class="auto-style6">Ingresos:</td>
                <td class="auto-style6">
                    <asp:Label ID="lbl1" runat="server"></asp:Label>
                </td>
                <td class="auto-style6">
                    <asp:Label ID="lbl2" runat="server"></asp:Label>
                </td>
                <td class="auto-style6">
                    <asp:Label ID="lbl3" runat="server"></asp:Label>
                </td>
                <td class="auto-style6">
                    <asp:Label ID="lbl4" runat="server"></asp:Label>
                </td>
                <td class="auto-style6">
                    <asp:Label ID="lbl5" runat="server"></asp:Label>
                </td>
                <td class="auto-style6">
                    <asp:Label ID="lbl6" runat="server"></asp:Label>
                </td>
                <td class="auto-style6">
                    <asp:Label ID="lbl7" runat="server"></asp:Label>
                </td>
                <td class="auto-style6">
                    <asp:Label ID="lbl8" runat="server"></asp:Label>
                </td>
                <td class="auto-style6">
                    <asp:Label ID="lbl9" runat="server"></asp:Label>
                </td>
                <td class="auto-style6">
                    <asp:Label ID="lbl10" runat="server"></asp:Label>
                </td>
                <td class="auto-style6">
                    <asp:Label ID="lbl11" runat="server"></asp:Label>
                </td>
                <td class="auto-style6">
                    <asp:Label ID="lbl12" runat="server"></asp:Label>
                </td>
            </tr>
            <tr>
                <td>Compras:</td>
                <td>
                    <asp:Label ID="lbl13" runat="server"></asp:Label>
                </td>
                <td>
                    <asp:Label ID="lbl14" runat="server"></asp:Label>
                </td>
                <td>
                    <asp:Label ID="lbl15" runat="server"></asp:Label>
                </td>
                <td>
                    <asp:Label ID="lbl16" runat="server"></asp:Label>
                </td>
                <td>
                    <asp:Label ID="lbl17" runat="server"></asp:Label>
                </td>
                <td>
                    <asp:Label ID="lbl18" runat="server"></asp:Label>
                </td>
                <td>
                    <asp:Label ID="lbl19" runat="server"></asp:Label>
                </td>
                <td>
                    <asp:Label ID="lbl20" runat="server"></asp:Label>
                </td>
                <td>
                    <asp:Label ID="lbl21" runat="server"></asp:Label>
                </td>
                <td>
                    <asp:Label ID="lbl22" runat="server"></asp:Label>
                </td>
                <td>
                    <asp:Label ID="lbl23" runat="server"></asp:Label>
                </td>
                <td>
                    <asp:Label ID="lbl24" runat="server"></asp:Label>
                </td>
            </tr>
            <tr>
                <td>Retenciones:</td>
                <td>
                    <asp:Label ID="lbl25" runat="server"></asp:Label>
                </td>
                <td>
                    <asp:Label ID="lbl26" runat="server"></asp:Label>
                </td>
                <td>
                    <asp:Label ID="lbl27" runat="server"></asp:Label>
                </td>
                <td>
                    <asp:Label ID="lbl28" runat="server"></asp:Label>
                </td>
                <td>
                    <asp:Label ID="lbl29" runat="server"></asp:Label>
                </td>
                <td>
                    <asp:Label ID="lbl30" runat="server"></asp:Label>
                </td>
                <td>
                    <asp:Label ID="lbl31" runat="server"></asp:Label>
                </td>
                <td>
                    <asp:Label ID="lbl32" runat="server"></asp:Label>
                </td>
                <td>
                    <asp:Label ID="lbl33" runat="server"></asp:Label>
                </td>
                <td>
                    <asp:Label ID="lbl34" runat="server"></asp:Label>
                </td>
                <td>
                    <asp:Label ID="lbl35" runat="server"></asp:Label>
                </td>
                <td>
                    <asp:Label ID="lbl36" runat="server"></asp:Label>
                </td>
            </tr>
            <tr>
                <td>Total:</td>
                <td>
                    <asp:Label ID="lblTotal1" runat="server"></asp:Label>
                </td>
                <td>
                    <asp:Label ID="lblTotal2" runat="server"></asp:Label>
                </td>
                <td>
                    <asp:Label ID="lblTotal3" runat="server"></asp:Label>
                </td>
                <td>
                    <asp:Label ID="lblTotal4" runat="server"></asp:Label>
                </td>
                <td>
                    <asp:Label ID="lblTotal5" runat="server"></asp:Label>
                </td>
                <td>
                    <asp:Label ID="lblTotal6" runat="server"></asp:Label>
                </td>
                <td>
                    <asp:Label ID="lblTotal7" runat="server"></asp:Label>
                </td>
                <td>
                    <asp:Label ID="lblTotal8" runat="server"></asp:Label>
                </td>
                <td>
                    <asp:Label ID="lblTotal9" runat="server"></asp:Label>
                </td>
                <td>
                    <asp:Label ID="lblTotal10" runat="server"></asp:Label>
                </td>
                <td>
                    <asp:Label ID="lblTotal11" runat="server"></asp:Label>
                </td>
                <td>
                    <asp:Label ID="lblTotal12" runat="server"></asp:Label>
                </td>
            </tr>
            <tr>
                <td>Incremento mas del 25%</td>
                <td></td>
                <td>
                    <asp:Label ID="lblPor1" runat="server"></asp:Label>
                </td>
                <td>
                    <asp:Label ID="lblPor2" runat="server"></asp:Label>
                </td>
                <td>
                    <asp:Label ID="lblPor3" runat="server"></asp:Label>
                </td>
                <td>
                    <asp:Label ID="lblPor4" runat="server"></asp:Label>
                </td>
                <td>
                    <asp:Label ID="lblPor5" runat="server"></asp:Label>
                </td>
                <td>
                    <asp:Label ID="lblPor6" runat="server"></asp:Label>
                </td>
                <td>
                    <asp:Label ID="lblPor7" runat="server"></asp:Label>
                </td>
                <td>
                    <asp:Label ID="lblPor8" runat="server"></asp:Label>
                </td>
                <td>
                    <asp:Label ID="lblPor9" runat="server"></asp:Label>
                </td>
                <td>
                    <asp:Label ID="lblPor10" runat="server"></asp:Label>
                </td>
                <td>
                    <asp:Label ID="lblPor11" runat="server"></asp:Label>
                </td>
            </tr>
            <tr>
                <td>Promedio:</td>
                <td>
                    <asp:Label ID="lblPromedio" runat="server"></asp:Label>
                </td>
                <td>&nbsp;</td>
                <td>&nbsp;</td>
                <td>&nbsp;</td>
                <td>&nbsp;</td>
                <td>&nbsp;</td>
                <td>&nbsp;</td>
                <td>&nbsp;</td>
                <td>&nbsp;</td>
                <td>&nbsp;</td>
                <td>&nbsp;</td>
                <td>&nbsp;</td>
            </tr>
        </table>
    </telerik:RadAjaxPanel>
    </form>
</body>
</html>
