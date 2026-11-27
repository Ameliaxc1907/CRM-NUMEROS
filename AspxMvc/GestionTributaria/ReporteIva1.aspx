<%@ Page Language="C#" AutoEventWireup="true" CodeBehind="ReporteIva1.aspx.cs" Inherits="AspxMvc.GestionTributaria.ReporteIva1" %>
<%@ Register Assembly="Telerik.Web.UI" Namespace="Telerik.Web.UI" TagPrefix="telerik" %>
<%@ Register Assembly="Telerik.Web.UI" Namespace="Telerik.Charting" TagPrefix="telerik" %>
<!DOCTYPE html>

<html xmlns="http://www.w3.org/1999/xhtml">
<head>
    <meta charset="utf-8" />
    <title>Login Factura</title>
    <meta name="description" content="" />
    <meta name="viewport" content="width=device-width" />

    <link href='http://fonts.googleapis.com/css?family=Open+Sans:300italic,400italic,600italic,700italic,800italic,400,300,600,700,800' rel='stylesheet' type='text/css' />

    <link rel="stylesheet" href="../css/bootstrap.css" />
    <link rel="stylesheet" href="../css/font-awesome.css" />
    <link rel="stylesheet" href="../css/templatemo_style.css" />
    <link rel="stylesheet" href="../css/templatemo_misc.css" />
    <link rel="stylesheet" href="../css/flexslider.css" />
    <link rel="stylesheet" href="../css/testimonails-slider.css" />

    <script src="../js/vendor/modernizr-2.6.1-respond-1.1.0.min.js"></script>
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
        <div>
            <div class="col-md-12" style="text-align: center">
                <h2>Reporte de Información Declaraciones IVA</h2>
            </div>
             <table class="nav-justified">
                <tr>
                    <td style="background-color: #b9d5de; width: 10%">
                        <h2>Cliente:</h2>
                        <asp:Label ID="lblIdCli" runat="server" Visible="False"></asp:Label>
                        <asp:Label ID="Label1" runat="server" Visible="False"></asp:Label>
                                <asp:Label ID="lblIdServicio" runat="server" Visible="False"></asp:Label>
                                <asp:Label ID="lblIdIngreso" runat="server" Visible="False"></asp:Label>
                                <asp:Label ID="lblIdMovimiento" runat="server" Text="0" Visible="False"></asp:Label>
                    </td>
                    <td style="background-color: #b9d5de">
                        <h2>
                            <asp:Label ID="lblNombre" runat="server"></asp:Label></h2>
                    </td>
                </tr>
               
            </table>
            <table class="nav-justified">

                <tr>
                    <td style="background-color: #b9d5de; width: 10%">Anio:</td>
                    <td>
                        <asp:Label ID="lblAnio" runat="server"></asp:Label>
                    </td>
                    <td>&nbsp;</td>
                    <td>
                        &nbsp;</td>
                </tr>

                <tr>
                    <td style="background-color: #b9d5de; width: 10%">&nbsp;</td>
                    <td>
                        <asp:DropDownList ID="DropDownList1" runat="server" Visible="False"></asp:DropDownList>
                    </td>
                    <td>&nbsp;</td>
                    <td>
                        <asp:CheckBox ID="chkIngresos" runat="server" Text="Ingresos" Visible="False" />
                        <asp:CheckBox ID="chkIngresos0" runat="server" Text="Notas Crédito Ingresos" Visible="False" />
                        <asp:CheckBox ID="chkCompras" runat="server" Text="Compras" Visible="False" />
                        <asp:CheckBox ID="chkNotasCredito" runat="server" Text="Notas Crédito Compras" Visible="False" />
                        <asp:CheckBox ID="chkRetenciones" runat="server" Text="Retenciones" Visible="False" />
                    </td>
                </tr>

                <tr>
                    <td style="background-color: #b9d5de; width: 10%">&nbsp;</td>
                    <td colspan="3">
                        <asp:TextBox ID="txtAnio" runat="server" Visible="False"></asp:TextBox>
                        <asp:CheckBoxList ID="chkMes" runat="server" RepeatColumns="12" Visible="False">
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
                        </asp:CheckBoxList>
                    </td>
                </tr>
            </table>
            <table class="nav-justified" style="text-align: center; border-spacing: 5px; border-collapse: separate; border: 1px solid silver">
                <tr>
                    <td>
                        <strong>CONSOLIDADO TODOS LOS INGRESOS
                        </strong>
                        </td>
                    <td>

                        GRÁFICA</td>
                </tr>
                <tr>
                    <td>
                       
                                <telerik:RadGrid ID="rdgMeses" runat="server">
                                    <GroupingSettings CollapseAllTooltip="Collapse all groups" />
                                    <MasterTableView AutoGenerateColumns="False" DataKeyNames="NumMes">
                                        <Columns>
                                            <telerik:GridBoundColumn DataField="NumMes" DataType="System.Int32" Display="false" FilterControlAltText="Filter NumMes column" HeaderText="Nº Mes" ReadOnly="True" SortExpression="NumMes" UniqueName="NumMes">
                                            </telerik:GridBoundColumn>
                                            <telerik:GridBoundColumn DataField="Mes" FilterControlAltText="Filter Mes column" HeaderText="MES" SortExpression="Mes" UniqueName="Mes">
                                            </telerik:GridBoundColumn>
                                            <telerik:GridTemplateColumn DataField="Ingresos" HeaderText="Ingresos" SortExpression="INGRESOS">
                                                <ItemTemplate>
                                                    <asp:Label ID="lblIngresos" runat="server" Text='<%# DataBinder.Eval(Container, "DataItem.Ingresos") %>'></asp:Label>
                                                </ItemTemplate>
                                            </telerik:GridTemplateColumn>
                                            <telerik:GridTemplateColumn DataField="Compras" HeaderText="Compras" SortExpression="COMPRAS">
                                                <ItemTemplate>
                                                    <asp:Label ID="lblCompras" runat="server" Text='<%# DataBinder.Eval(Container, "DataItem.Compras") %>'></asp:Label>
                                                </ItemTemplate>
                                            </telerik:GridTemplateColumn>
                                              <telerik:GridTemplateColumn DataField="RetRenta" HeaderText="RetRenta" SortExpression="RETRENTA">
                                                <ItemTemplate>
                                                    <asp:Label ID="lblRetRenta" runat="server" Text='<%# DataBinder.Eval(Container, "DataItem.RetRenta") %>'></asp:Label>
                                                </ItemTemplate>
                                            </telerik:GridTemplateColumn>
                                              <telerik:GridTemplateColumn DataField="RetIva" HeaderText="RetIva" SortExpression="RETIVA">
                                                <ItemTemplate>
                                                    <asp:Label ID="lblRetIva" runat="server" Text='<%# DataBinder.Eval(Container, "DataItem.RetIva") %>'></asp:Label>
                                                </ItemTemplate>
                                            </telerik:GridTemplateColumn>
                                          
                                        </Columns>
                                    </MasterTableView>
                                </telerik:RadGrid>
                       
                              
                       
                        </td>
                    <td>
                          <telerik:RadChart ID="RadChart2" runat="server" Legend-Appearance-Position-AlignedPosition ="Bottom"  Height="500px" Width="1500px" DefaultType="Line" Skin="Colorful">
                            <Series>
                                <telerik:ChartSeries Name="Ingresos" DataYColumn="Ingresos" Type="Line">
                                    <Appearance>
                                        <FillStyle MainColor="255, 186, 74" SecondColor="255, 244, 227">
                                        </FillStyle>
                                        <Border Color="DimGray" />
                                    </Appearance>
                                </telerik:ChartSeries>
                                <telerik:ChartSeries DataYColumn="Compras" Name="Compras" Type="Line">
                                    <Appearance>
                                        <FillStyle MainColor="21, 197, 22" SecondColor="218, 246, 218">
                                        </FillStyle>
                                        <Border Color="DimGray" />
                                    </Appearance>
                                </telerik:ChartSeries>
                            </Series>
                            <Legend>
                                <Appearance>
                                    <ItemTextAppearance TextProperties-Color="DimGray">
                                    </ItemTextAppearance>
                                    <Border Color="DimGray" />
                                </Appearance>
                            </Legend>
                            <PlotArea>
                                <XAxis>
                                    <Appearance>
                                        <MajorGridLines Color="DimGray" Width="0" />
                                    </Appearance>
                                    <AxisLabel>
                                        <TextBlock>
                                            <Appearance TextProperties-Font="Calibri, 9.75pt, style=Bold">
                                            </Appearance>
                                        </TextBlock>
                                    </AxisLabel>
                                </XAxis>
                                <YAxis>
                                    <Appearance>
                                        <MajorGridLines Color="DimGray" />
                                    </Appearance>
                                    <AxisLabel>
                                        <TextBlock>
                                            <Appearance TextProperties-Font="Calibri, 9.75pt, style=Bold">
                                            </Appearance>
                                        </TextBlock>
                                    </AxisLabel>
                                </YAxis>
                                <YAxis2>
                                    <AxisLabel>
                                        <TextBlock>
                                            <Appearance TextProperties-Font="Calibri, 9.75pt, style=Bold">
                                            </Appearance>
                                        </TextBlock>
                                    </AxisLabel>
                                </YAxis2>
                                <Appearance Corners="Round, Round, Round, Round, 6">
                                    <FillStyle FillType="Solid" MainColor="White">
                                    </FillStyle>
                                    <Border Color="DimGray" />
                                </Appearance>
                            </PlotArea>
                            <ChartTitle>
                                <Appearance Corners="Round, Round, Round, Round, 6" Dimensions-Margins="4%, 10px, 14px, 0%" Position-AlignedPosition="Top">
                                    <FillStyle GammaCorrection="False" MainColor="224, 224, 224">
                                    </FillStyle>
                                    <Border Color="DimGray" />
                                </Appearance>
                                <TextBlock Text="Ingresos - Compras">
                                    <Appearance TextProperties-Font="Calibri, 11.25pt">
                                    </Appearance>
                                </TextBlock>
                            </ChartTitle>
                        </telerik:RadChart>

                        </td>
                </tr>


            </table>
            <table class="nav-justified" style="text-align: center; border-spacing: 5px; border-collapse: separate; border: 1px solid silver">
                <tr>
                    <td>
                        &nbsp;</td>
                </tr>
            </table>

            <table class="nav-justified" style="text-align: center; border-spacing: 5px; border-collapse: separate; border: 1px solid silver">
                <tr>
                    <td>
                        &nbsp;</td>
                </tr>
            </table>

            <table class="nav-justified" style="text-align: center; border-spacing: 5px; border-collapse: separate; border: 1px solid silver">
                <tr>
                    <td>
                        &nbsp;</td>
                </tr>
            </table>
            <table class="nav-justified" style="text-align: center; border-spacing: 5px; border-collapse: separate; border: 1px solid silver">

                <tr>
                    <td colspan="14">
                        <asp:SqlDataSource ID="SqlDataSource1" runat="server" ConnectionString="<%$ ConnectionStrings:DB_9AE444_facturacionAvConnectionString %>" SelectCommand="SELECT [idTipoIngresoAsociado],descripcion FROM [GTTIPOINGRESOASOCIADOPARAM] where estado = 'true' ORDER BY descripcion"></asp:SqlDataSource>
                        <asp:Label ID="lblErroresRet" runat="server" ForeColor="Red"></asp:Label>
                    </td>
                </tr>
            </table>
        </div>
    </form>
</body>
</html>
