<%@ Page Language="C#" AutoEventWireup="true" CodeBehind="DeclaracionIva.aspx.cs" Inherits="AspxMvc.GestionTributaria.DeclaracionIva" %>

<!DOCTYPE html>

<html xmlns="http://www.w3.org/1999/xhtml">
<head>
    <meta charset="utf-8" />
    <title>Resumen y envío | Declaración de IVA</title>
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
    <style type="text/css">
        .auto-style1 {
            width: 114px;
        }

        .auto-style2 {
            text-align: right;
            width: 114px;
        }

        .auto-style3 {
            height: 18px;
        }
    </style>
    <link rel="stylesheet" href="../Content/flujo-analisis.css?v=20260820-3" />
</head>
<body class="flow-embedded-page flow-declaration-page">
    <div style="font-family: Calibri">
        <form id="form1" runat="server">
            <div class="flow-stage-header">
            <span class="flow-stage-icon" aria-hidden="true"><svg viewBox="0 0 24 24"><path d="M8 3h8l3 3v15H5V3h3Z"/><path d="m9 14 2 2 4-5M9 8h6"/></svg></span>
            <div class="flow-stage-copy">
                <h1>Resumen y envío</h1>
                <p>Revise las casillas calculadas, complete ajustes y confirme la declaración antes de presentarla.</p>
            </div>
            <span class="flow-stage-badge">Declaración de IVA</span>
        </div>
            <telerik:RadScriptManager ID="RadScriptManager1" runat="server">

                

&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp; <Scripts>
&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp; <asp:ScriptReference Assembly="Telerik.Web.UI" Name="Telerik.Web.UI.Common.Core.js" />
&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp; <asp:ScriptReference Assembly="Telerik.Web.UI" Name="Telerik.Web.UI.Common.jQuery.js" />
&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp; <asp:ScriptReference Assembly="Telerik.Web.UI" Name="Telerik.Web.UI.Common.jQueryInclude.js" />
&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp; </Scripts>
&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp;&nbsp; </telerik:RadScriptManager>
            <telerik:RadAjaxManager ID="RadAjaxManager1" runat="server">
            </telerik:RadAjaxManager>
            <telerik:RadAjaxLoadingPanel ID="RadAjaxLoadingPanel1" runat="server" Skin="Default"></telerik:RadAjaxLoadingPanel>
            <telerik:RadAjaxPanel ID="RadAjaxPanel1" runat="server" Width="100%" LoadingPanelID="RadAjaxLoadingPanel1">

                <table style="width: 100%">
                    <tr>
                        <td style="background-color: #143a52; height: 50px">
                            <h3 style="color: white"></h3>
                        </td>
                    </tr>
                </table>
                <table border="0" cellspacing="0" style="margin: 0 auto; width: 90%">

                    <tr>
                        <td align="left" bgcolor="#FFFFFF" height="18" valign="bottom"><b><font color="#2F0DBF" face="Calibri">DECLARACIÓN DE IVA · RESUMEN DEL PERÍODO</font></b></td>


                        <td align="left" bgcolor="#FFFFFF" valign="bottom"><font color="#000000">Mes:
                                                              
                        </font></td>


                        <td align="center" bgcolor="#FFFFFF" style="border-top: 2px double #f2f2f2; border-bottom: 2px double #f2f2f2; border-left: 2px double #f2f2f2" valign="bottom">
                            <asp:DropDownList ID="ddlMesInicio" runat="server" AutoPostBack="True" OnSelectedIndexChanged="ddlMesInicio_SelectedIndexChanged">
                            </asp:DropDownList>
                        </td>


                        <td align="left" bgcolor="#FFFFFF" style="border-top: 2px double #f2f2f2; border-bottom: 2px double #f2f2f2" valign="bottom"><font face="Century Gothic" size="1">Año:
                        </font></td>


                        <td align="center" bgcolor="#FFFFFF" sdnum="1033;" sdval="2023" style="border-top: 2px double #f2f2f2; border-bottom: 2px double #f2f2f2; border-right: 2px double #f2f2f2" valign="bottom" class="auto-style1">
                            <asp:TextBox ID="txtAnioInicio" runat="server" CssClass="controlPersonalizado" Width="50px"></asp:TextBox>
                        </td>


                        <td align="left" bgcolor="#FFFFFF" valign="bottom"><font face="Century Gothic" size="1"></font></td>


                        <td align="left" bgcolor="#FFFFFF" valign="bottom"><font face="Century Gothic" size="1">

                            <asp:Label ID="lblNumPeriodos" runat="server"></asp:Label>





                        </font></td>










                    </tr>


                    <tr>


                        <td align="left" bgcolor="#0070C0" height="18" valign="bottom"><b><font color="#FFFFFF" face="Century Gothic" size="1">RESUMEN DE VENTAS Y OTRAS OPERACIONES DEL PERÍODO QUE DECLARA</font></b></td>


                        <td align="left" bgcolor="#FFFFFF" valign="bottom"><font face="Century Gothic" size="1"></font></td>


                        <td align="center" bgcolor="#0070C0" sdnum="1033;0;0.00" valign="middle"><font color="#FFFFFF" face="Century Gothic" size="1">VALOR BRUTO</font></td>


                        <td align="center" bgcolor="#0070C0" valign="middle"><font color="#FFFFFF" face="Century Gothic" size="1"></font></td>


                        <td align="center" bgcolor="#0070C0" sdnum="1033;0;0.00" valign="middle" class="auto-style1"><font color="#FFFFFF" face="Century Gothic" size="1">VALOR NETO</font></td>


                        <td align="center" bgcolor="#0070C0" valign="middle"><font color="#FFFFFF" face="Century Gothic" size="1"></font></td>


                        <td align="center" bgcolor="#0070C0" sdnum="1033;0;0.00" valign="middle"><font color="#FFFFFF" face="Century Gothic" size="1">IMPUESTO GENERADO</font></td>










                    </tr>


                    <tr>


                        <td align="left" bgcolor="#FFFFFF" height="18" valign="bottom">
                            <asp:Label ID="lblIdMovimiento" runat="server" Visible="False"></asp:Label>
                            <font face="Century Gothic" size="1">

                                <asp:Label ID="lblIdCli" runat="server" Visible="False"></asp:Label>





                            </font></td>


                        <td align="left" bgcolor="#FFFFFF" valign="bottom"><font face="Century Gothic" size="1"></font></td>


                        <td align="left" bgcolor="#FFFFFF" valign="bottom"><font face="Century Gothic" size="1"></font></td>


                        <td align="left" bgcolor="#FFFFFF" valign="bottom"><font face="Century Gothic" size="1"></font></td>


                        <td align="center" bgcolor="#0070C0" sdnum="1033;0;0.00" valign="middle" class="auto-style1"><font color="#FFFFFF" face="Century Gothic" size="1">(VALOR BRUTO - N/C)
                                                                                    
                                                                                    
                                                                                    
                                                                                    
                        </font></td>


                        <td align="left" bgcolor="#FFFFFF" valign="bottom"><font face="Century Gothic" size="1"></font></td>


                        <td align="left" bgcolor="#FFFFFF" valign="bottom"><font face="Century Gothic" size="1"></font></td>










                    </tr>


                    <tr>


                        <td align="left" bgcolor="#FFFFFF" height="18" valign="bottom"><font color="#2F0DBF" face="Century Gothic" size="1">Ventas locales (excluye activos fijos) gravadas tarifa diferente de cero</font></td>


                        <td align="center" bgcolor="#B4C7E7" sdnum="1033;" sdval="401" style="border-top: 1px solid #ffffff; border-bottom: 1px solid #ffffff; border-left: 1px solid #ffffff; border-right: 1px solid #ffffff" valign="bottom"><font color="#2F0DBF" face="Century Gothic" size="1">401</font></td>


                        <td align="right" bgcolor="#FFFFFF" sdval="0" style="border-top: 2px double #bfbfbf; border-bottom: 2px double #bfbfbf; border-right: 2px double #bfbfbf" valign="bottom"><font face="Century Gothic" size="1">
                            <asp:Label ID="c401" runat="server"></asp:Label>
                        </font></td>


                        <td align="center" bgcolor="#B4C7E7" sdnum="1033;" sdval="411" style="border-top: 1px solid #ffffff; border-bottom: 1px solid #ffffff; border-left: 1px solid #ffffff; border-right: 1px solid #ffffff" valign="bottom"><font color="#2F0DBF" face="Century Gothic" size="1">411</font></td>


                        <td align="right" bgcolor="#FFFFFF" sdval="0" style="border-top: 2px double #d9d9d9; border-bottom: 2px double #d9d9d9; border-left: 2px double #d9d9d9; border-right: 2px double #d9d9d9" valign="bottom" class="auto-style1"><font face="Century Gothic" size="1">
                            <asp:Label ID="c411" runat="server"></asp:Label>
                        </font></td>


                        <td align="center" bgcolor="#B4C7E7" sdnum="1033;" sdval="421" style="border-top: 1px solid #ffffff; border-bottom: 1px solid #ffffff; border-left: 1px solid #ffffff; border-right: 1px solid #ffffff" valign="bottom"><font color="#2F0DBF" face="Century Gothic" size="1">421</font></td>


                        <td align="right" bgcolor="#FFFFFF" sdval="0" style="border-top: 2px double #bfbfbf; border-bottom: 2px double #bfbfbf; border-left: 2px double #bfbfbf; border-right: 2px double #bfbfbf" valign="bottom"><font face="Century Gothic" size="1">
                            <asp:Label ID="c421" runat="server"></asp:Label>
                        </font></td>










                    </tr>


                    <tr>


                        <td align="left" bgcolor="#FFFFFF" height="18" valign="bottom"><font color="#2F0DBF" face="Century Gothic" size="1">Ventas de activos fijos gravadas tarifa diferente de cero</font></td>


                        <td align="center" bgcolor="#B4C7E7" sdnum="1033;" sdval="402" style="border-top: 1px solid #ffffff; border-bottom: 1px solid #ffffff; border-left: 1px solid #ffffff; border-right: 1px solid #ffffff" valign="bottom"><font color="#2F0DBF" face="Century Gothic" size="1">402</font></td>


                        <td align="right" bgcolor="#FFFFFF" sdval="0" style="border-top: 2px double #bfbfbf; border-bottom: 2px double #bfbfbf; border-left: 2px double #bfbfbf; border-right: 2px double #bfbfbf" valign="bottom"><font face="Century Gothic" size="1">
                            <asp:Label ID="c402" runat="server"></asp:Label>
                        </font></td>


                        <td align="center" bgcolor="#B4C7E7" sdnum="1033;" sdval="412" style="border-top: 1px solid #ffffff; border-bottom: 1px solid #ffffff; border-left: 1px solid #ffffff; border-right: 1px solid #ffffff" valign="bottom"><font color="#2F0DBF" face="Century Gothic" size="1">412</font></td>


                        <td align="right" bgcolor="#FFFFFF" sdval="0" style="border-top: 2px double #d9d9d9; border-bottom: 2px double #d9d9d9; border-left: 2px double #d9d9d9; border-right: 2px double #d9d9d9" valign="bottom" class="auto-style1"><font face="Century Gothic" size="1">
                            <asp:Label ID="c412" runat="server"></asp:Label>
                        </font></td>


                        <td align="center" bgcolor="#B4C7E7" sdnum="1033;" sdval="422" style="border-top: 1px solid #ffffff; border-bottom: 1px solid #ffffff; border-left: 1px solid #ffffff; border-right: 1px solid #ffffff" valign="bottom"><font color="#2F0DBF" face="Century Gothic" size="1">422</font></td>


                        <td align="right" bgcolor="#FFFFFF" sdval="0" style="border-top: 2px double #bfbfbf; border-bottom: 2px double #bfbfbf; border-left: 2px double #bfbfbf; border-right: 2px double #bfbfbf" valign="bottom"><font face="Century Gothic" size="1">
                            <asp:Label ID="c422" runat="server"></asp:Label>
                        </font></td>










                    </tr>


                    <tr>


                        <td align="left" bgcolor="#FFFFFF" height="18" valign="bottom"><font color="#2F0DBF" face="Century Gothic" size="1">Ventas locales (excluye activos fijos) gravadas tarifa diferente de cero (TARIFA VARIABLE)</td>


                        <td align="center" bgcolor="#B4C7E7" sdnum="1033;" sdval="402" style="border-top: 1px solid #ffffff; border-bottom: 1px solid #ffffff; border-left: 1px solid #ffffff; border-right: 1px solid #ffffff" valign="bottom"><font color="#2F0DBF" face="Century Gothic" size="1">410</font></td>


                        <td align="right" bgcolor="#FFFFFF" sdval="0" style="border-top: 2px double #bfbfbf; border-bottom: 2px double #bfbfbf; border-left: 2px double #bfbfbf; border-right: 2px double #bfbfbf" valign="bottom"><font face="Century Gothic" size="1">
                            <asp:Label ID="c410" runat="server"></asp:Label>
                        </font></td>


                        <td align="center" bgcolor="#B4C7E7" sdnum="1033;" sdval="412" style="border-top: 1px solid #ffffff; border-bottom: 1px solid #ffffff; border-left: 1px solid #ffffff; border-right: 1px solid #ffffff" valign="bottom"><font color="#2F0DBF" face="Century Gothic" size="1">420</font></td>


                        <td align="right" bgcolor="#FFFFFF" sdval="0" style="border-top: 2px double #d9d9d9; border-bottom: 2px double #d9d9d9; border-left: 2px double #d9d9d9; border-right: 2px double #d9d9d9" valign="bottom" class="auto-style1"><font face="Century Gothic" size="1">
                            <asp:Label ID="c420" runat="server"></asp:Label>
                        </font></td>


                        <td align="center" bgcolor="#B4C7E7" sdnum="1033;" sdval="422" style="border-top: 1px solid #ffffff; border-bottom: 1px solid #ffffff; border-left: 1px solid #ffffff; border-right: 1px solid #ffffff" valign="bottom"><font color="#2F0DBF" face="Century Gothic" size="1">430</font></td>


                        <td align="right" bgcolor="#FFFFFF" sdval="0" style="border-top: 2px double #bfbfbf; border-bottom: 2px double #bfbfbf; border-left: 2px double #bfbfbf; border-right: 2px double #bfbfbf" valign="bottom"><font face="Century Gothic" size="1">
                            <asp:Label ID="c430" runat="server"></asp:Label>
                        </font></td>










                    </tr>


                    <tr>


                        <td align="left" bgcolor="#FFFFFF" height="18" valign="bottom"><font color="#2F0DBF" face="Century Gothic" size="1">Ventas locales (excluye activos fijos) gravadas tarifa 5%</td>


                        <td align="center" bgcolor="#B4C7E7" sdnum="1033;" sdval="402" style="border-top: 1px solid #ffffff; border-bottom: 1px solid #ffffff; border-left: 1px solid #ffffff; border-right: 1px solid #ffffff" valign="bottom"><font color="#2F0DBF" face="Century Gothic" size="1">425</font></td>


                        <td align="right" bgcolor="#FFFFFF" sdval="0" style="border-top: 2px double #bfbfbf; border-bottom: 2px double #bfbfbf; border-left: 2px double #bfbfbf; border-right: 2px double #bfbfbf" valign="bottom"><font face="Century Gothic" size="1">
                            <asp:Label ID="c425" runat="server"></asp:Label>
                        </font></td>


                        <td align="center" bgcolor="#B4C7E7" sdnum="1033;" sdval="412" style="border-top: 1px solid #ffffff; border-bottom: 1px solid #ffffff; border-left: 1px solid #ffffff; border-right: 1px solid #ffffff" valign="bottom"><font color="#2F0DBF" face="Century Gothic" size="1">435</font></td>


                        <td align="right" bgcolor="#FFFFFF" sdval="0" style="border-top: 2px double #d9d9d9; border-bottom: 2px double #d9d9d9; border-left: 2px double #d9d9d9; border-right: 2px double #d9d9d9" valign="bottom" class="auto-style1"><font face="Century Gothic" size="1">
                            <asp:Label ID="c435" runat="server"></asp:Label>
                        </font></td>


                        <td align="center" bgcolor="#B4C7E7" sdnum="1033;" sdval="422" style="border-top: 1px solid #ffffff; border-bottom: 1px solid #ffffff; border-left: 1px solid #ffffff; border-right: 1px solid #ffffff" valign="bottom"><font color="#2F0DBF" face="Century Gothic" size="1">445</font></td>


                        <td align="right" bgcolor="#FFFFFF" sdval="0" style="border-top: 2px double #bfbfbf; border-bottom: 2px double #bfbfbf; border-left: 2px double #bfbfbf; border-right: 2px double #bfbfbf" valign="bottom"><font face="Century Gothic" size="1">
                            <asp:Label ID="c445" runat="server"></asp:Label>
                        </font></td>










                    </tr>


                    <tr>


                        <td align="left" bgcolor="#FFFFFF" class="auto-style5" valign="bottom"><font color="#2F0DBF" face="Century Gothic" size="1">IVA generado en la diferencia entre ventas y notas de crédito con distinta tarifa (ajuste a pagar)</font></td>


                        <td align="center" bgcolor="#FFFFFF" class="auto-style5" valign="bottom"><font color="#2F0DBF" face="Century Gothic" size="1"></font></td>


                        <td align="center" bgcolor="#FFFFFF" class="auto-style5" valign="bottom"><font color="#2F0DBF" face="Century Gothic" size="1"></font></td>


                        <td align="center" bgcolor="#FFFFFF" class="auto-style5" style="border-left: 1px solid #f2f2f2" valign="bottom"><font color="#2F0DBF" face="Century Gothic" size="1"></font></td>


                        <td align="center" bgcolor="#FFFFFF" class="auto-style1" valign="bottom"><font color="#2F0DBF" face="Century Gothic" size="1"></font></td>


                        <td align="center" bgcolor="#B4C7E7" class="auto-style5" sdnum="1033;" sdval="423" style="border-top: 1px solid #ffffff; border-bottom: 1px solid #ffffff; border-left: 1px solid #ffffff; border-right: 1px solid #ffffff" valign="bottom"><font color="#2F0DBF" face="Century Gothic" size="1">423</font></td>


                        <td align="right" bgcolor="#FFFFFF" class="auto-style5" sdval="0" style="border-top: 2px double #bfbfbf; border-bottom: 2px double #bfbfbf; border-left: 2px double #bfbfbf; border-right: 2px double #bfbfbf" valign="bottom">
                            <asp:TextBox ID="c423" runat="server" AutoPostBack="True" OnTextChanged="c423_TextChanged" Width="100%" Style="text-align: right; font-family: Century Gothic; font-size: 10px"></asp:TextBox>
                        </td>










                    </tr>


                    <tr>


                        <td align="left" bgcolor="#FFFFFF" height="18" valign="bottom"><font color="#2F0DBF" face="Century Gothic" size="1">IVA generado en la diferencia entre ventas y notas de crédito con distinta tarifa (ajuste a favor)</font></td>


                        <td align="center" bgcolor="#FFFFFF" valign="bottom"><font color="#2F0DBF" face="Century Gothic" size="1"></font></td>


                        <td align="center" bgcolor="#FFFFFF" valign="bottom"><font color="#2F0DBF" face="Century Gothic" size="1"></font></td>


                        <td align="center" bgcolor="#FFFFFF" style="border-left: 1px solid #f2f2f2" valign="bottom"><font color="#2F0DBF" face="Century Gothic" size="1"></font></td>


                        <td align="center" bgcolor="#FFFFFF" valign="bottom" class="auto-style1"><font color="#2F0DBF" face="Century Gothic" size="1"></font></td>


                        <td align="center" bgcolor="#B4C7E7" sdnum="1033;" sdval="424" style="border-top: 1px solid #ffffff; border-bottom: 1px solid #ffffff; border-left: 1px solid #ffffff; border-right: 1px solid #ffffff" valign="bottom"><font color="#2F0DBF" face="Century Gothic" size="1">424</font></td>


                        <td align="right" bgcolor="#FFFFFF" sdval="0" style="border-top: 2px double #bfbfbf; border-bottom: 2px double #bfbfbf; border-left: 2px double #bfbfbf; border-right: 2px double #bfbfbf" valign="bottom">
                            <asp:TextBox ID="c424" runat="server" AutoPostBack="True" OnTextChanged="c424_TextChanged" Width="100%" Style="text-align: right; font-family: Century Gothic; font-size: 10px"></asp:TextBox>
                        </td>










                    </tr>


                    <tr>


                        <td align="left" bgcolor="#FFFFFF" height="18" valign="bottom"><font color="#2F0DBF" face="Century Gothic" size="1">Ventas locales (excluye activos fijos) gravadas tarifa 0% que no dan derecho a crédito tributario</font></td>


                        <td align="center" bgcolor="#B4C7E7" sdnum="1033;" sdval="403" style="border-top: 1px solid #ffffff; border-bottom: 1px solid #ffffff; border-left: 1px solid #ffffff; border-right: 1px solid #ffffff" valign="bottom"><font color="#2F0DBF" face="Century Gothic" size="1">403</font></td>


                        <td align="right" bgcolor="#FFFFFF" sdval="0" style="border-top: 2px double #bfbfbf; border-bottom: 2px double #bfbfbf; border-left: 2px double #bfbfbf; border-right: 2px double #bfbfbf" valign="bottom"><font face="Century Gothic" size="1">
                            <asp:Label ID="c403" runat="server"></asp:Label>
                        </font></td>


                        <td align="center" bgcolor="#B4C7E7" sdnum="1033;" sdval="413" style="border-top: 1px solid #ffffff; border-bottom: 1px solid #ffffff; border-left: 1px solid #ffffff; border-right: 1px solid #ffffff" valign="bottom"><font color="#2F0DBF" face="Century Gothic" size="1">413</font></td>


                        <td align="right" bgcolor="#FFFFFF" sdval="0" style="border-top: 2px double #d9d9d9; border-bottom: 2px double #d9d9d9; border-left: 2px double #d9d9d9; border-right: 2px double #d9d9d9" valign="bottom" class="auto-style1"><font face="Century Gothic" size="1">
                            <asp:Label ID="c413" runat="server"></asp:Label>
                        </font></td>


                        <td align="left" bgcolor="#FFFFFF" valign="bottom"><font color="#2F0DBF" face="Century Gothic" size="1"></font></td>


                        <td align="left" bgcolor="#FFFFFF" valign="bottom"><font color="#2F0DBF" face="Century Gothic" size="1"></font></td>










                    </tr>


                    <tr>


                        <td align="left" bgcolor="#FFFFFF" height="18" valign="bottom"><font color="#2F0DBF" face="Century Gothic" size="1">Ventas de activos fijos gravadas tarifa 0% que no dan derecho a crédito tributario</font></td>


                        <td align="center" bgcolor="#B4C7E7" sdnum="1033;" sdval="404" style="border-top: 1px solid #ffffff; border-bottom: 1px solid #ffffff; border-left: 1px solid #ffffff; border-right: 1px solid #ffffff" valign="bottom"><font color="#2F0DBF" face="Century Gothic" size="1">404</font></td>


                        <td align="right" bgcolor="#FFFFFF" sdval="0" style="border-top: 2px double #bfbfbf; border-bottom: 2px double #bfbfbf; border-left: 2px double #bfbfbf; border-right: 2px double #bfbfbf" valign="bottom"><font face="Century Gothic" size="1">
                            <asp:Label ID="c404" runat="server"></asp:Label>
                        </font></td>


                        <td align="center" bgcolor="#B4C7E7" sdnum="1033;" sdval="414" style="border-top: 1px solid #ffffff; border-bottom: 1px solid #ffffff; border-left: 1px solid #ffffff; border-right: 1px solid #ffffff" valign="bottom"><font color="#2F0DBF" face="Century Gothic" size="1">414</font></td>


                        <td align="right" bgcolor="#FFFFFF" sdval="0" style="border-top: 2px double #d9d9d9; border-bottom: 2px double #d9d9d9; border-left: 2px double #d9d9d9; border-right: 2px double #d9d9d9" valign="bottom" class="auto-style1"><font face="Century Gothic" size="1">
                            <asp:Label ID="c414" runat="server"></asp:Label>
                        </font></td>


                        <td align="left" bgcolor="#FFFFFF" valign="bottom"><font color="#2F0DBF" face="Century Gothic" size="1"></font></td>


                        <td align="left" bgcolor="#FFFFFF" sdnum="1033;0;0.00" valign="bottom"><font face="Century Gothic" size="1"></font></td>










                    </tr>


                    <tr>


                        <td align="left" bgcolor="#FFFFFF" height="18" valign="bottom"><font color="#2F0DBF" face="Century Gothic" size="1">Ventas locales (excluye activos fijos) gravadas tarifa 0% que dan derecho a crédito tributario</font></td>


                        <td align="center" bgcolor="#B4C7E7" sdnum="1033;" sdval="405" style="border-top: 1px solid #ffffff; border-bottom: 1px solid #ffffff; border-left: 1px solid #ffffff; border-right: 1px solid #ffffff" valign="bottom"><font color="#2F0DBF" face="Century Gothic" size="1">405</font></td>


                        <td align="right" bgcolor="#FFFFFF" sdval="0" style="border-top: 2px double #bfbfbf; border-bottom: 2px double #bfbfbf; border-left: 2px double #bfbfbf; border-right: 2px double #bfbfbf" valign="bottom"><font face="Century Gothic" size="1">
                            <asp:Label ID="c405" runat="server"></asp:Label>
                        </font></td>


                        <td align="center" bgcolor="#B4C7E7" sdnum="1033;" sdval="415" style="border-top: 1px solid #ffffff; border-bottom: 1px solid #ffffff; border-left: 1px solid #ffffff; border-right: 1px solid #ffffff" valign="bottom"><font color="#2F0DBF" face="Century Gothic" size="1">415</font></td>


                        <td align="right" bgcolor="#FFFFFF" sdval="0" style="border-top: 2px double #d9d9d9; border-bottom: 2px double #d9d9d9; border-left: 2px double #d9d9d9; border-right: 2px double #d9d9d9" valign="bottom" class="auto-style1"><font face="Century Gothic" size="1">
                            <asp:Label ID="c415" runat="server"></asp:Label>
                        </font></td>


                        <td align="left" bgcolor="#FFFFFF" valign="bottom"><font color="#2F0DBF" face="Century Gothic" size="1"></font></td>


                        <td align="left" bgcolor="#FFFFFF" sdnum="1033;0;0.00" valign="bottom"><font face="Century Gothic" size="1"></font></td>










                    </tr>


                    <tr>


                        <td align="left" bgcolor="#FFFFFF" height="18" valign="bottom"><font color="#2F0DBF" face="Century Gothic" size="1">Ventas de activos fijos gravadas tarifa 0% que dan derecho a crédito tributario</font></td>


                        <td align="center" bgcolor="#B4C7E7" sdnum="1033;" sdval="406" style="border-top: 1px solid #ffffff; border-bottom: 1px solid #ffffff; border-left: 1px solid #ffffff; border-right: 1px solid #ffffff" valign="bottom"><font color="#2F0DBF" face="Century Gothic" size="1">406</font></td>


                        <td align="right" bgcolor="#FFFFFF" sdval="0" style="border-top: 2px double #bfbfbf; border-bottom: 2px double #bfbfbf; border-left: 2px double #bfbfbf; border-right: 2px double #bfbfbf" valign="bottom"><font face="Century Gothic" size="1">
                            <asp:Label ID="c406" runat="server"></asp:Label>
                        </font></td>


                        <td align="center" bgcolor="#B4C7E7" sdnum="1033;" sdval="416" style="border-top: 1px solid #ffffff; border-bottom: 1px solid #ffffff; border-left: 1px solid #ffffff; border-right: 1px solid #ffffff" valign="bottom"><font color="#2F0DBF" face="Century Gothic" size="1">416</font></td>


                        <td align="right" bgcolor="#FFFFFF" sdval="0" style="border-top: 2px double #d9d9d9; border-bottom: 2px double #d9d9d9; border-left: 2px double #d9d9d9; border-right: 2px double #d9d9d9" valign="bottom" class="auto-style1"><font face="Century Gothic" size="1">
                            <asp:Label ID="c416" runat="server"></asp:Label>
                        </font></td>


                        <td align="left" bgcolor="#FFFFFF" valign="bottom"><font color="#2F0DBF" face="Century Gothic" size="1"></font></td>


                        <td align="left" bgcolor="#FFFFFF" sdnum="1033;0;0.00" valign="bottom"><font face="Century Gothic" size="1"></font></td>










                    </tr>


                    <tr>


                        <td align="left" bgcolor="#FFFFFF" height="18" valign="bottom"><font color="#2F0DBF" face="Century Gothic" size="1">Exportaciones de bienes</font></td>


                        <td align="center" bgcolor="#B4C7E7" sdnum="1033;" sdval="407" style="border-top: 1px solid #ffffff; border-bottom: 1px solid #ffffff; border-left: 1px solid #ffffff; border-right: 1px solid #ffffff" valign="bottom"><font color="#2F0DBF" face="Century Gothic" size="1">407</font></td>


                        <td bgcolor="#FFFFFF" class="text-right" style="border-top: 2px double #bfbfbf; border-bottom: 2px double #bfbfbf; border-left: 2px double #bfbfbf; border-right: 2px double #bfbfbf" valign="bottom"><font face="Century Gothic" size="1">

                            <asp:Label ID="c407" runat="server"></asp:Label>





                        </font></td>


                        <td align="center" bgcolor="#B4C7E7" sdnum="1033;" sdval="417" style="border-top: 1px solid #ffffff; border-bottom: 1px solid #ffffff; border-left: 1px solid #ffffff; border-right: 1px solid #ffffff" valign="bottom"><font color="#2F0DBF" face="Century Gothic" size="1">417</font></td>


                        <td bgcolor="#FFFFFF" class="auto-style2" style="border-top: 2px double #d9d9d9; border-bottom: 2px double #d9d9d9; border-left: 2px double #d9d9d9; border-right: 2px double #d9d9d9" valign="bottom"><font face="Century Gothic" size="1">
                            <asp:Label ID="c417" runat="server"></asp:Label>
                        </font></td>


                        <td align="left" bgcolor="#FFFFFF" valign="bottom"><font color="#2F0DBF" face="Century Gothic" size="1"></font></td>


                        <td align="left" bgcolor="#FFFFFF" sdnum="1033;0;0.00" valign="bottom"><font face="Century Gothic" size="1"></font></td>










                    </tr>


                    <tr>


                        <td align="left" bgcolor="#FFFFFF" height="18" valign="bottom"><font color="#2F0DBF" face="Century Gothic" size="1">Exportaciones de servicios y/o derechos</font></td>


                        <td align="center" bgcolor="#B4C7E7" sdnum="1033;" sdval="408" style="border-top: 1px solid #ffffff; border-bottom: 1px solid #ffffff; border-left: 1px solid #ffffff; border-right: 1px solid #ffffff" valign="bottom"><font color="#2F0DBF" face="Century Gothic" size="1">408</font></td>


                        <td bgcolor="#FFFFFF" class="text-right" style="border-top: 2px double #bfbfbf; border-bottom: 2px double #bfbfbf; border-left: 2px double #bfbfbf; border-right: 2px double #bfbfbf" valign="bottom"><font face="Century Gothic" size="1">

                            <asp:Label ID="c408" runat="server"></asp:Label>





                        </font></td>


                        <td align="center" bgcolor="#B4C7E7" sdnum="1033;" sdval="418" style="border-top: 1px solid #ffffff; border-bottom: 1px solid #ffffff; border-left: 1px solid #ffffff; border-right: 1px solid #ffffff" valign="bottom"><font color="#2F0DBF" face="Century Gothic" size="1">418</font></td>


                        <td bgcolor="#FFFFFF" class="auto-style2" style="border-top: 2px double #d9d9d9; border-bottom: 2px double #d9d9d9; border-left: 2px double #d9d9d9; border-right: 2px double #d9d9d9" valign="bottom"><font face="Century Gothic" size="1">

                            <asp:Label ID="c418" runat="server"></asp:Label>





                        </font></td>


                        <td align="left" bgcolor="#FFFFFF" valign="bottom"><font color="#2F0DBF" face="Century Gothic" size="1"></font></td>


                        <td align="left" bgcolor="#FFFFFF" sdnum="1033;0;0.00" valign="bottom"><font face="Century Gothic" size="1"></font></td>










                    </tr>


                    <tr>


                        <td align="left" bgcolor="#FFC000" height="18" valign="bottom"><b><font face="Century Gothic" size="1">TOTAL VENTAS</font></b></td>


                        <td align="center" bgcolor="#FFC000" sdnum="1033;" sdval="409" style="border-top: 1px solid #ffffff; border-bottom: 1px solid #ffffff; border-left: 1px solid #ffffff; border-right: 1px solid #ffffff" valign="bottom"><font color="#2F0DBF" face="Century Gothic" size="1">409</font></td>


                        <td align="right" bgcolor="#FFC000" sdval="0" style="border-top: 2px double #bfbfbf; border-bottom: 2px double #bfbfbf; border-left: 2px double #bfbfbf; border-right: 2px double #bfbfbf" valign="bottom"><font face="Century Gothic" size="1">
                            <asp:Label ID="c409" runat="server"></asp:Label>
                        </font></td>


                        <td align="center" bgcolor="#FFC000" style="border-top: 1px solid #ffffff; border-bottom: 1px solid #ffffff; border-left: 1px solid #ffffff; border-right: 1px solid #ffffff" valign="bottom"><font color="#2F0DBF" face="Century Gothic" size="1">419</font></td>


                        <td align="right" bgcolor="#FFC000" sdval="0" style="border-top: 2px double #bfbfbf; border-bottom: 2px double #bfbfbf; border-left: 2px double #bfbfbf; border-right: 2px double #bfbfbf" valign="bottom" class="auto-style1"><font face="Century Gothic" size="1">
                            <asp:Label ID="c419" runat="server"></asp:Label>
                        </font></td>


                        <td align="center" bgcolor="#FFC000" sdnum="1033;" sdval="429" style="border-top: 1px solid #ffffff; border-bottom: 1px solid #ffffff; border-left: 1px solid #ffffff; border-right: 1px solid #ffffff" valign="bottom"><font color="#2F0DBF" face="Century Gothic" size="1">429</font></td>


                        <td align="right" bgcolor="#FFC000" sdval="0" style="border-top: 2px double #bfbfbf; border-bottom: 2px double #bfbfbf; border-left: 2px double #bfbfbf; border-right: 2px double #bfbfbf" valign="bottom"><font face="Century Gothic" size="1">
                            <asp:Label ID="c429" runat="server"></asp:Label>
                        </font></td>










                    </tr>


                    <tr>


                        <td align="left" bgcolor="#FFFFFF" height="18" valign="bottom"><font color="#2F0DBF" face="Century Gothic" size="1">Transferencias no objeto o excentas de IVA </font></td>


                        <td align="center" bgcolor="#B4C7E7" sdnum="1033;" sdval="431" style="border-top: 1px solid #ffffff; border-bottom: 1px solid #ffffff; border-left: 1px solid #ffffff; border-right: 1px solid #ffffff" valign="bottom"><font color="#2F0DBF" face="Century Gothic" size="1">431</font></td>


                        <td align="right" bgcolor="#FFFFFF" sdval="0" style="border-top: 2px double #bfbfbf; border-bottom: 2px double #bfbfbf; border-left: 2px double #bfbfbf; border-right: 2px double #bfbfbf" valign="bottom"><font face="Century Gothic" size="1">
                            <asp:Label ID="c431" runat="server"></asp:Label>
                        </font></td>


                        <td align="center" bgcolor="#B4C7E7" sdnum="1033;" sdval="441" style="border-top: 1px solid #ffffff; border-bottom: 1px solid #ffffff; border-left: 1px solid #ffffff; border-right: 1px solid #ffffff" valign="bottom"><font color="#2F0DBF" face="Century Gothic" size="1">441</font></td>


                        <td align="right" bgcolor="#FFFFFF" sdval="0" style="border-top: 2px double #d9d9d9; border-bottom: 2px double #d9d9d9; border-left: 2px double #d9d9d9; border-right: 2px double #d9d9d9" valign="bottom" class="auto-style1"><font face="Century Gothic" size="1">
                            <asp:Label ID="c441" runat="server"></asp:Label>
                        </font></td>


                        <td align="left" bgcolor="#FFFFFF" valign="bottom"><font color="#2F0DBF" face="Century Gothic" size="1"></font></td>


                        <td align="left" bgcolor="#FFFFFF" sdnum="1033;0;0.00" valign="bottom"><font face="Century Gothic" size="1"></font></td>










                    </tr>


                    <tr>


                        <td align="left" bgcolor="#FFFFFF" height="18" valign="bottom"><font color="#2F0DBF" face="Century Gothic" size="1">Notas de credito tarifa 0% por compensar</font></td>


                        <td align="left" bgcolor="#FFFFFF" valign="bottom"><font color="#2F0DBF" face="Century Gothic" size="1"></font></td>


                        <td align="left" bgcolor="#FFFFFF" sdnum="1033;0;0.00" valign="bottom"><font face="Century Gothic" size="1"></font></td>


                        <td align="center" bgcolor="#B4C7E7" sdnum="1033;" sdval="442" style="border-top: 1px solid #ffffff; border-bottom: 1px solid #ffffff; border-left: 1px solid #ffffff; border-right: 1px solid #ffffff" valign="bottom"><font color="#2F0DBF" face="Century Gothic" size="1">442</font></td>


                        <td align="right" bgcolor="#FFFFFF" sdval="0" style="border-top: 2px double #d9d9d9; border-bottom: 2px double #d9d9d9; border-left: 2px double #d9d9d9; border-right: 2px double #d9d9d9" valign="bottom" class="auto-style1">
                            <asp:TextBox ID="c442" runat="server" AutoPostBack="True" OnTextChanged="c442_TextChanged" Width="100%" Style="text-align: right; font-family: Century Gothic; font-size: 10px"></asp:TextBox>
                        </td>


                        <td align="left" bgcolor="#FFFFFF" valign="bottom"><font color="#2F0DBF" face="Century Gothic" size="1"></font></td>


                        <td align="left" bgcolor="#FFFFFF" valign="bottom"><font color="#2F0DBF" face="Century Gothic" size="1"></font></td>










                    </tr>


                    <tr>


                        <td align="left" bgcolor="#FFFFFF" height="18" valign="bottom"><font color="#2F0DBF" face="Century Gothic" size="1">Notas de credito tarifa 12% por compensar</font></td>


                        <td align="left" bgcolor="#FFFFFF" valign="bottom"><font color="#2F0DBF" face="Century Gothic" size="1"></font></td>


                        <td align="left" bgcolor="#FFFFFF" sdnum="1033;0;0.00" valign="bottom"><font face="Century Gothic" size="1"></font></td>


                        <td align="center" bgcolor="#B4C7E7" sdnum="1033;" sdval="443" style="border-top: 1px solid #ffffff; border-bottom: 1px solid #ffffff; border-left: 1px solid #ffffff; border-right: 1px solid #ffffff" valign="bottom"><font color="#2F0DBF" face="Century Gothic" size="1">443</font></td>


                        <td align="right" bgcolor="#FFFFFF" sdval="0" style="border-top: 2px double #d9d9d9; border-bottom: 2px double #d9d9d9; border-left: 2px double #d9d9d9; border-right: 2px double #d9d9d9" valign="bottom" class="auto-style1">
                            <asp:TextBox ID="c443" runat="server" AutoPostBack="True" OnTextChanged="c443_TextChanged" Width="100%" Style="text-align: right; font-family: Century Gothic; font-size: 10px"></asp:TextBox>
                        </td>


                        <td align="center" bgcolor="#B4C7E7" sdnum="1033;" sdval="453" style="border-top: 1px solid #ffffff; border-bottom: 1px solid #ffffff; border-left: 1px solid #ffffff; border-right: 1px solid #ffffff" valign="bottom"><font color="#2F0DBF" face="Century Gothic" size="1">453</font></td>


                        <td align="right" bgcolor="#FFFFFF" sdval="0" style="border-top: 2px double #bfbfbf; border-bottom: 2px double #bfbfbf; border-left: 2px double #bfbfbf; border-right: 2px double #bfbfbf" valign="bottom">
                            <asp:TextBox ID="c453" runat="server" AutoPostBack="True" OnTextChanged="c453_TextChanged" Width="100%" Style="text-align: right; font-family: Century Gothic; font-size: 10px"></asp:TextBox>
                        </td>










                    </tr>


                    <tr>


                        <td align="left" bgcolor="#FFFFFF" height="18" valign="bottom"><font color="#2F0DBF" face="Century Gothic" size="1">Ingresos como reembolso</font></td>


                        <td align="center" bgcolor="#B4C7E7" sdnum="1033;" sdval="434" style="border-top: 1px solid #ffffff; border-bottom: 1px solid #ffffff; border-left: 1px solid #ffffff; border-right: 1px solid #ffffff" valign="bottom"><font color="#2F0DBF" face="Century Gothic" size="1">434</font></td>


                        <td align="right" bgcolor="#FFFFFF" sdval="1867.03" style="border-top: 2px double #bfbfbf; border-bottom: 2px double #bfbfbf; border-left: 2px double #bfbfbf; border-right: 2px double #bfbfbf" valign="bottom"><font face="Century Gothic" size="1">
                            <asp:Label ID="c434" runat="server"></asp:Label>
                        </font></td>


                        <td align="center" bgcolor="#B4C7E7" sdnum="1033;" sdval="444" style="border-top: 1px solid #ffffff; border-bottom: 1px solid #ffffff; border-left: 1px solid #ffffff; border-right: 1px solid #ffffff" valign="bottom"><font color="#2F0DBF" face="Century Gothic" size="1">444</font></td>


                        <td align="right" bgcolor="#FFFFFF" sdval="1867.03" style="border-top: 2px double #d9d9d9; border-bottom: 2px double #d9d9d9; border-left: 2px double #d9d9d9; border-right: 2px double #d9d9d9" valign="bottom" class="auto-style1"><font face="Century Gothic" size="1">
                            <asp:Label ID="c444" runat="server"></asp:Label>
                        </font></td>


                        <td align="center" bgcolor="#B4C7E7" sdnum="1033;" sdval="454" style="border-top: 1px solid #ffffff; border-bottom: 1px solid #ffffff; border-left: 1px solid #ffffff; border-right: 1px solid #ffffff" valign="bottom"><font color="#2F0DBF" face="Century Gothic" size="1">454</font></td>


                        <td align="right" bgcolor="#FFFFFF" sdval="213.17" style="border-top: 2px double #bfbfbf; border-bottom: 2px double #bfbfbf; border-left: 2px double #bfbfbf; border-right: 2px double #bfbfbf" valign="bottom"><font face="Century Gothic" size="1">
                            <asp:Label ID="c454" runat="server"></asp:Label>
                        </font></td>










                    </tr>


                    <tr>


                        <td align="left" bgcolor="#FFFFFF" height="18" valign="bottom"><font color="#2F0DBF" face="Century Gothic" size="1"></font></td>


                        <td align="left" bgcolor="#FFFFFF" valign="bottom"><font color="#2F0DBF" face="Century Gothic" size="1"></font></td>


                        <td align="left" bgcolor="#FFFFFF" sdnum="1033;0;0.00" valign="bottom"><font face="Century Gothic" size="1"></font></td>


                        <td align="left" bgcolor="#FFFFFF" valign="bottom"><font color="#2F0DBF" face="Century Gothic" size="1"></font></td>


                        <td align="left" bgcolor="#FFFFFF" sdnum="1033;0;0.00" valign="bottom" class="auto-style1"><font face="Century Gothic" size="1"></font></td>


                        <td align="left" bgcolor="#FFFFFF" valign="bottom"><font color="#2F0DBF" face="Century Gothic" size="1"></font></td>


                        <td align="left" bgcolor="#FFFFFF" sdnum="1033;0;0.00" valign="bottom"><font face="Century Gothic" size="1"></font></td>










                    </tr>


                    <tr>


                        <td align="left" bgcolor="#FFFFFF" height="18" valign="bottom"><font color="#2F0DBF" face="Century Gothic" size="1">Total transferencias gravadas tarifa diferente de cero a contado este mes</font></td>


                        <td align="center" bgcolor="#B4C7E7" sdnum="1033;" sdval="480" style="border-top: 1px solid #ffffff; border-bottom: 1px solid #ffffff; border-left: 1px solid #ffffff; border-right: 1px solid #ffffff" valign="bottom"><font color="#2F0DBF" face="Century Gothic" size="1">480</font></td>


                        <td align="right" bgcolor="#FFFFFF" sdval="0" style="border-top: 2px double #bfbfbf; border-bottom: 2px double #bfbfbf; border-left: 2px double #bfbfbf; border-right: 2px double #bfbfbf" valign="bottom"><font face="Century Gothic" size="1">
                            <asp:Label ID="c480" runat="server"></asp:Label>
                        </font></td>


                        <td align="left" bgcolor="#FFFFFF" valign="bottom"><font color="#2F0DBF" face="Century Gothic" size="1"></font></td>


                        <td align="center" bgcolor="#FFFFFF" valign="middle" class="auto-style1"><font color="#2F0DBF" face="Century Gothic" size="1"></font></td>


                        <td align="left" bgcolor="#FFFFFF" valign="bottom"><font color="#2F0DBF" face="Century Gothic" size="1"></font></td>


                        <td align="center" bgcolor="#FFFFFF" valign="middle"><font color="#2F0DBF" face="Century Gothic" size="1"></font></td>










                    </tr>


                    <tr>


                        <td align="left" bgcolor="#FFFFFF" height="18" valign="bottom"><font color="#2F0DBF" face="Century Gothic" size="1">Total transferencias gravadas tarifa diferente de cero a crédito este mes</font></td>


                        <td align="center" bgcolor="#B4C7E7" sdnum="1033;" sdval="481" style="border-top: 1px solid #ffffff; border-bottom: 1px solid #ffffff; border-left: 1px solid #ffffff; border-right: 1px solid #ffffff" valign="bottom"><font color="#2F0DBF" face="Century Gothic" size="1">481</font></td>


                        <td align="right" bgcolor="#FFFFFF" sdval="0" style="border-top: 2px double #bfbfbf; border-bottom: 2px double #bfbfbf; border-left: 2px double #bfbfbf; border-right: 2px double #bfbfbf" valign="bottom"><font face="Century Gothic" size="1">
                            <asp:Label ID="c481" runat="server"></asp:Label>
                        </font></td>


                        <td align="left" bgcolor="#FFFFFF" valign="bottom"><font color="#2F0DBF" face="Century Gothic" size="1"></font></td>


                        <td align="center" bgcolor="#FFFFFF" valign="middle" class="auto-style1"><font color="#2F0DBF" face="Century Gothic" size="1"></font></td>


                        <td align="center" bgcolor="#FFFFFF" valign="middle"><font color="#2F0DBF" face="Century Gothic" size="1"></font></td>


                        <td align="center" bgcolor="#FFFFFF" valign="middle"><font color="#2F0DBF" face="Century Gothic" size="1"></font></td>










                    </tr>


                    <tr>


                        <td align="left" bgcolor="#FFFFFF" height="18" valign="bottom"><font color="#2F0DBF" face="Century Gothic" size="1">Total impuesto generado</font></td>


                        <td align="center" bgcolor="#B4C7E7" sdnum="1033;" sdval="482" style="border-top: 1px solid #ffffff; border-bottom: 1px solid #ffffff; border-left: 1px solid #ffffff; border-right: 1px solid #ffffff" valign="bottom"><font color="#2F0DBF" face="Century Gothic" size="1">482</font></td>


                        <td align="right" bgcolor="#FFFFFF" sdval="0" style="border-top: 2px double #bfbfbf; border-bottom: 2px double #bfbfbf; border-left: 2px double #bfbfbf; border-right: 2px double #bfbfbf" valign="bottom"><font face="Century Gothic" size="1">
                            <asp:Label ID="c482" runat="server"></asp:Label>
                        </font></td>


                        <td align="left" bgcolor="#FFFFFF" valign="bottom"><font color="#2F0DBF" face="Century Gothic" size="1"></font></td>


                        <td align="left" bgcolor="#FFFFFF" valign="bottom" class="auto-style1"><font color="#2F0DBF" face="Century Gothic" size="1"></font></td>


                        <td align="left" bgcolor="#FFFFFF" valign="bottom"><font color="#2F0DBF" face="Century Gothic" size="1"></font></td>


                        <td align="center" bgcolor="#FFFFFF" valign="middle"><font color="#2F0DBF" face="Century Gothic" size="1"></font></td>










                    </tr>


                    <tr>


                        <td align="left" bgcolor="#FFFFFF" height="18" valign="bottom"><font color="#2F0DBF" face="Century Gothic" size="1">Impuesto a liquidar del mes anterior</font></td>


                        <td align="center" bgcolor="#B4C7E7" sdnum="1033;" sdval="483" style="border-top: 1px solid #ffffff; border-bottom: 1px solid #ffffff; border-left: 1px solid #ffffff; border-right: 1px solid #ffffff" valign="bottom"><font color="#2F0DBF" face="Century Gothic" size="1">483</font></td>


                        <td align="right" bgcolor="#FFFFFF" sdval="0" style="border-top: 2px double #bfbfbf; border-bottom: 2px double #bfbfbf; border-left: 2px double #bfbfbf; border-right: 2px double #bfbfbf" valign="bottom"><font face="Century Gothic" size="1">
                            <asp:Label ID="c483" runat="server"></asp:Label>
                        </font></td>


                        <td align="left" bgcolor="#FFFFFF" valign="bottom"><font color="#2F0DBF" face="Century Gothic" size="1"></font></td>


                        <td align="left" bgcolor="#FFFFFF" valign="bottom" class="auto-style1"><font color="#2F0DBF" face="Century Gothic" size="1"></font></td>


                        <td align="left" bgcolor="#FFFFFF" valign="bottom"><font color="#2F0DBF" face="Century Gothic" size="1"></font></td>


                        <td align="left" bgcolor="#FFFFFF" valign="bottom"><font color="#2F0DBF" face="Century Gothic" size="1"></font></td>










                    </tr>


                    <tr>


                        <td align="left" bgcolor="#FFFFFF" height="18" valign="bottom"><font color="#2F0DBF" face="Century Gothic" size="1">Impuesto a liquidar en este mes</font></td>


                        <td align="center" bgcolor="#B4C7E7" sdnum="1033;" sdval="484" style="border-top: 1px solid #ffffff; border-bottom: 1px solid #ffffff; border-left: 1px solid #ffffff; border-right: 1px solid #ffffff" valign="bottom"><font color="#2F0DBF" face="Century Gothic" size="1">484</font></td>


                        <td align="right" bgcolor="#FFFFFF" sdval="0" style="border-top: 2px double #bfbfbf; border-bottom: 2px double #bfbfbf; border-left: 2px double #bfbfbf; border-right: 2px double #bfbfbf" valign="bottom"><font face="Century Gothic" size="1">
                            <asp:Label ID="c484" runat="server"></asp:Label>
                        </font></td>


                        <td align="left" bgcolor="#FFFFFF" valign="bottom"><font color="#2F0DBF" face="Century Gothic" size="1"></font></td>


                        <td align="left" bgcolor="#FFFFFF" valign="bottom" class="auto-style1"><font color="#2F0DBF" face="Century Gothic" size="1"></font></td>


                        <td align="left" bgcolor="#FFFFFF" valign="bottom"><font color="#2F0DBF" face="Century Gothic" size="1"></font></td>


                        <td align="center" bgcolor="#FFFFFF" valign="middle"><font color="#2F0DBF" face="Century Gothic" size="1"></font></td>










                    </tr>


                    <tr>


                        <td align="left" bgcolor="#FFFFFF" height="18" valign="bottom"><font color="#2F0DBF" face="Century Gothic" size="1">Impuesto a liquidar en el próximo mes</font></td>


                        <td align="center" bgcolor="#B4C7E7" sdnum="1033;" sdval="485" style="border-top: 1px solid #ffffff; border-bottom: 1px solid #ffffff; border-left: 1px solid #ffffff; border-right: 1px solid #ffffff" valign="bottom"><font color="#2F0DBF" face="Century Gothic" size="1">485</font></td>


                        <td align="right" bgcolor="#FFFFFF" sdval="0" style="border-top: 2px double #bfbfbf; border-bottom: 2px double #bfbfbf; border-left: 2px double #bfbfbf; border-right: 2px double #bfbfbf" valign="bottom"><font face="Century Gothic" size="1">
                            <asp:Label ID="c485" runat="server"></asp:Label>
                        </font></td>


                        <td align="left" bgcolor="#FFFFFF" valign="bottom"><font color="#2F0DBF" face="Century Gothic" size="1"></font></td>


                        <td align="left" bgcolor="#FFFFFF" valign="bottom" class="auto-style1"><font color="#2F0DBF" face="Century Gothic" size="1"></font></td>


                        <td align="left" bgcolor="#FFFFFF" valign="bottom"><font color="#2F0DBF" face="Century Gothic" size="1"></font></td>


                        <td align="left" bgcolor="#FFFFFF" valign="bottom"><font color="#2F0DBF" face="Century Gothic" size="1"></font></td>










                    </tr>


                    <tr>


                        <td align="left" bgcolor="#FFFFFF" height="18" valign="bottom"><font color="#2F0DBF" face="Century Gothic" size="1">Mes a pagar el monto de IVA diferente de cero por ventas a crédito de este mes</td>


                        <td align="center" bgcolor="#B4C7E7" sdnum="1033;" sdval="485" style="border-top: 1px solid #ffffff; border-bottom: 1px solid #ffffff; border-left: 1px solid #ffffff; border-right: 1px solid #ffffff" valign="bottom"><font color="#2F0DBF" face="Century Gothic" size="1">486</font></td>


                        <td align="right" bgcolor="#FFFFFF" sdval="0" style="border-top: 2px double #bfbfbf; border-bottom: 2px double #bfbfbf; border-left: 2px double #bfbfbf; border-right: 2px double #bfbfbf" valign="bottom"><font face="Century Gothic" size="1">
                            <asp:Label ID="c486" runat="server"></asp:Label>
                        </font></td>


                        <td align="left" bgcolor="#FFFFFF" valign="bottom"></td>


                        <td align="left" bgcolor="#FFFFFF" valign="bottom" class="auto-style1"></td>


                        <td align="left" bgcolor="#FFFFFF" valign="bottom"></td>


                        <td align="left" bgcolor="#FFFFFF" valign="bottom"></td>










                    </tr>


                    <tr>


                        <td align="left" bgcolor="#FFFFFF" height="18" valign="bottom"><font color="#2F0DBF" face="Century Gothic" size="1">Tamaño COPCI</td>


                        <td align="center" bgcolor="#B4C7E7" sdnum="1033;" sdval="485" style="border-top: 1px solid #ffffff; border-bottom: 1px solid #ffffff; border-left: 1px solid #ffffff; border-right: 1px solid #ffffff" valign="bottom"><font color="#2F0DBF" face="Century Gothic" size="1">487</font></td>


                        <td align="right" bgcolor="#FFFFFF" sdval="0" style="border-top: 2px double #bfbfbf; border-bottom: 2px double #bfbfbf; border-left: 2px double #bfbfbf; border-right: 2px double #bfbfbf" valign="bottom"><font face="Century Gothic" size="1">
                            <asp:Label ID="c487" runat="server"></asp:Label>
                        </font></td>


                        <td align="left" bgcolor="#FFFFFF" valign="bottom"></td>


                        <td align="left" bgcolor="#FFFFFF" valign="bottom" class="auto-style1"></td>


                        <td align="left" bgcolor="#FFFFFF" valign="bottom"></td>


                        <td align="left" bgcolor="#FFFFFF" valign="bottom"></td>










                    </tr>


                    <tr>


                        <td align="left" bgcolor="#FFC000" height="18" valign="bottom"><b><font face="Century Gothic" size="1">TOTAL IMPUESTO A LIQUIDAR EN ESTE MES</font></b></td>


                        <td align="center" bgcolor="#FFC000" sdnum="1033;" sdval="499" style="border-top: 1px solid #ffffff; border-bottom: 1px solid #ffffff; border-left: 1px solid #ffffff; border-right: 1px solid #ffffff" valign="bottom"><font color="#2F0DBF" face="Century Gothic" size="1">499</font></td>


                        <td align="right" bgcolor="#FFC000" sdval="0" style="border-top: 2px double #bfbfbf; border-bottom: 2px double #bfbfbf; border-left: 2px double #bfbfbf; border-right: 2px double #bfbfbf" valign="bottom"><font face="Century Gothic" size="1">
                            <asp:Label ID="c499" runat="server"></asp:Label>
                        </font></td>


                        <td align="left" bgcolor="#FFFFFF" valign="bottom"><font color="#2F0DBF" face="Century Gothic" size="1"></font></td>


                        <td align="left" bgcolor="#FFFFFF" sdnum="1033;0;0.00" valign="bottom" class="auto-style1"><font face="Century Gothic" size="1"></font></td>


                        <td align="left" bgcolor="#FFFFFF" valign="bottom"><font color="#2F0DBF" face="Century Gothic" size="1"></font></td>


                        <td align="left" bgcolor="#FFFFFF" sdnum="1033;0;0.00" valign="bottom"><font face="Century Gothic" size="1"></font></td>










                    </tr>


                    <tr>


                        <td align="left" bgcolor="#FFFFFF" height="18" valign="bottom"><font color="#2F0DBF" face="Century Gothic" size="1">Comprobantes de venta emitidos</font></td>


                        <td align="center" bgcolor="#B4C7E7" sdnum="1033;" sdval="111" style="border-top: 1px solid #ffffff; border-bottom: 1px solid #ffffff; border-left: 1px solid #ffffff; border-right: 1px solid #ffffff" valign="bottom"><font color="#2F0DBF" face="Century Gothic" size="1">111</font></td>


                        <td bgcolor="#FFFFFF" class="text-right" sdnum="1033;" sdval="1" style="border-top: 2px double #bfbfbf; border-bottom: 2px double #bfbfbf; border-left: 2px double #bfbfbf; border-right: 2px double #bfbfbf" valign="bottom"><font face="Century Gothic" size="1">
                            <asp:Label ID="c111" runat="server"></asp:Label>
                        </font></td>


                        <td align="left" bgcolor="#FFFFFF" valign="bottom"><font face="Century Gothic" size="1"></font></td>


                        <td align="left" bgcolor="#FFFFFF" valign="bottom" class="auto-style1"><font color="#2F0DBF" face="Century Gothic" size="1">Anulados</font></td>


                        <td align="center" bgcolor="#B4C7E7" sdnum="1033;" sdval="113" style="border-top: 1px solid #ffffff; border-bottom: 1px solid #ffffff; border-left: 1px solid #ffffff; border-right: 1px solid #ffffff" valign="bottom"><font color="#2F0DBF" face="Century Gothic" size="1">113</font></td>


                        <td bgcolor="#FFFFFF" class="text-right" sdnum="1033;" sdval="0" style="border-top: 2px double #bfbfbf; border-bottom: 2px double #bfbfbf; border-left: 2px double #bfbfbf; border-right: 2px double #bfbfbf" valign="bottom"><font face="Century Gothic" size="1">
                            <asp:Label ID="c113" runat="server"></asp:Label>
                        </font></td>










                    </tr>


                    <tr>


                        <td align="left" bgcolor="#FFFFFF" height="18" valign="bottom"><font color="#2F0DBF" face="Century Gothic" size="1"></font></td>


                        <td align="left" bgcolor="#FFFFFF" valign="bottom"><font color="#2F0DBF" face="Century Gothic" size="1"></font></td>


                        <td align="left" bgcolor="#FFFFFF" sdnum="1033;0;0.00" valign="bottom"><font face="Century Gothic" size="1"></font></td>


                        <td align="left" bgcolor="#FFFFFF" valign="bottom"><font color="#2F0DBF" face="Century Gothic" size="1"></font></td>


                        <td align="left" bgcolor="#FFFFFF" sdnum="1033;0;0.00" valign="bottom" class="auto-style1"><font face="Century Gothic" size="1"></font></td>


                        <td align="left" bgcolor="#FFFFFF" valign="bottom"><font color="#2F0DBF" face="Century Gothic" size="1"></font></td>


                        <td align="left" bgcolor="#FFFFFF" sdnum="1033;0;0.00" valign="bottom"><font face="Century Gothic" size="1"></font></td>










                    </tr>


                    <tr>


                        <td align="left" bgcolor="#0070C0" height="18" valign="bottom"><b><font color="#FFFFFF" face="Century Gothic" size="1">RESUMEN DE ADQUISICIONES Y PAGOS DEL PERÍODO QUE DECLARA</font></b></td>


                        <td align="left" bgcolor="#FFFFFF" valign="bottom"><font color="#2F0DBF" face="Century Gothic" size="1"></font></td>


                        <td align="center" bgcolor="#0070C0" sdnum="1033;0;0.00" valign="middle"><font color="#FFFFFF" face="Century Gothic" size="1">VALOR BRUTO</font></td>


                        <td align="center" bgcolor="#0070C0" valign="middle"><font color="#FFFFFF" face="Century Gothic" size="1"></font></td>


                        <td align="center" bgcolor="#0070C0" sdnum="1033;0;0.00" valign="middle" class="auto-style1"><font color="#FFFFFF" face="Century Gothic" size="1">VALOR NETO</font></td>


                        <td align="center" bgcolor="#0070C0" valign="middle"><font color="#FFFFFF" face="Century Gothic" size="1"></font></td>


                        <td align="center" bgcolor="#0070C0" sdnum="1033;0;0.00" valign="middle"><font color="#FFFFFF" face="Century Gothic" size="1">IMPUESTO GENERADO</font></td>










                    </tr>


                    <tr>


                        <td align="left" bgcolor="#FFFFFF" height="18" valign="bottom"><font color="#2F0DBF" face="Century Gothic" size="1"></font></td>


                        <td align="left" bgcolor="#FFFFFF" valign="bottom"><font color="#2F0DBF" face="Century Gothic" size="1"></font></td>


                        <td align="left" bgcolor="#FFFFFF" valign="bottom"><font color="#2F0DBF" face="Century Gothic" size="1"></font></td>


                        <td align="left" bgcolor="#FFFFFF" valign="bottom"><font color="#2F0DBF" face="Century Gothic" size="1"></font></td>


                        <td align="center" bgcolor="#FFFFFF" sdnum="1033;0;0.00" valign="middle" class="auto-style1"><font color="#FFFFFF" face="Century Gothic" size="1">(VALOR BRUTO - N/C)
                                                                                                                                                                                                                
                                                                                                                                                                                                                
                                                                                                                                                                                                                
                                                                                                                                                                                                                
                        </font></td>


                        <td align="left" bgcolor="#FFFFFF" valign="bottom"><font color="#2F0DBF" face="Century Gothic" size="1"></font></td>


                        <td align="left" bgcolor="#FFFFFF" valign="bottom"><font color="#2F0DBF" face="Century Gothic" size="1"></font></td>










                    </tr>


                    <tr>


                        <td align="left" bgcolor="#FFFFFF" class="auto-style5" valign="bottom"><font color="#2F0DBF" face="Century Gothic" size="1">Adquisiciones y pagos (excluye activos fijos) gravados tarifa diferente de cero (con derecho a crédito tributario)</font></td>


                        <td align="center" bgcolor="#B4C7E7" class="auto-style5" sdnum="1033;" sdval="500" style="border-top: 1px solid #ffffff; border-bottom: 1px solid #ffffff; border-left: 1px solid #ffffff; border-right: 1px solid #ffffff" valign="bottom"><font color="#2F0DBF" face="Century Gothic" size="1">500</font></td>


                        <td align="right" bgcolor="#FFFFFF" class="auto-style5" sdval="53.49" style="border-top: 2px double #bfbfbf; border-bottom: 2px double #bfbfbf; border-right: 2px double #bfbfbf" valign="bottom"><font face="Century Gothic" size="1">
                            <asp:Label ID="c500" runat="server"></asp:Label>
                        </font></td>


                        <td align="center" bgcolor="#B4C7E7" class="auto-style5" sdnum="1033;" sdval="510" style="border-top: 1px solid #ffffff; border-bottom: 1px solid #ffffff; border-left: 1px solid #ffffff; border-right: 1px solid #ffffff" valign="bottom"><font color="#2F0DBF" face="Century Gothic" size="1">510</font></td>


                        <td align="right" bgcolor="#FFFFFF" class="auto-style1" sdval="53.49" style="border-top: 2px double #d9d9d9; border-bottom: 2px double #d9d9d9; border-left: 2px double #d9d9d9; border-right: 2px double #d9d9d9" valign="bottom"><font face="Century Gothic" size="1">
                            <asp:Label ID="c510" runat="server"></asp:Label>
                        </font></td>


                        <td align="center" bgcolor="#B4C7E7" class="auto-style5" sdnum="1033;" sdval="520" style="border-top: 1px solid #ffffff; border-bottom: 1px solid #ffffff; border-left: 1px solid #ffffff; border-right: 1px solid #ffffff" valign="bottom"><font color="#2F0DBF" face="Century Gothic" size="1">520</font></td>


                        <td align="right" bgcolor="#FFFFFF" class="auto-style5" sdval="6.42" style="border-top: 2px double #bfbfbf; border-bottom: 2px double #bfbfbf; border-left: 2px double #bfbfbf; border-right: 2px double #bfbfbf" valign="bottom"><font face="Century Gothic" size="1">
                            <asp:Label ID="c520" runat="server"></asp:Label>
                        </font></td>










                    </tr>


                    <tr>


                        <td align="left" bgcolor="#FFFFFF" height="18" valign="bottom"><font color="#2F0DBF" face="Century Gothic" size="1">Adquisiciones locales de activos fijos gravados tarifa diferente de cero (con derecho a crédito tributario)</font></td>


                        <td align="center" bgcolor="#B4C7E7" sdnum="1033;" sdval="501" style="border-top: 1px solid #ffffff; border-bottom: 1px solid #ffffff; border-left: 1px solid #ffffff; border-right: 1px solid #ffffff" valign="bottom"><font color="#2F0DBF" face="Century Gothic" size="1">501</font></td>


                        <td align="right" bgcolor="#FFFFFF" sdval="0" style="border-top: 2px double #bfbfbf; border-bottom: 2px double #bfbfbf; border-right: 2px double #bfbfbf" valign="bottom"><font face="Century Gothic" size="1">
                            <asp:Label ID="c501" runat="server"></asp:Label>
                        </font></td>


                        <td align="center" bgcolor="#B4C7E7" sdnum="1033;" sdval="511" style="border-top: 1px solid #ffffff; border-bottom: 1px solid #ffffff; border-left: 1px solid #ffffff; border-right: 1px solid #ffffff" valign="bottom"><font color="#2F0DBF" face="Century Gothic" size="1">511</font></td>


                        <td align="right" bgcolor="#FFFFFF" sdval="0" style="border-top: 2px double #d9d9d9; border-bottom: 2px double #d9d9d9; border-left: 2px double #d9d9d9; border-right: 2px double #d9d9d9" valign="bottom" class="auto-style1"><font face="Century Gothic" size="1">
                            <asp:Label ID="c511" runat="server"></asp:Label>
                        </font></td>


                        <td align="center" bgcolor="#B4C7E7" sdnum="1033;" sdval="521" style="border-top: 1px solid #ffffff; border-bottom: 1px solid #ffffff; border-left: 1px solid #ffffff; border-right: 1px solid #ffffff" valign="bottom"><font color="#2F0DBF" face="Century Gothic" size="1">521</font></td>


                        <td align="right" bgcolor="#FFFFFF" sdval="0" style="border-top: 2px double #bfbfbf; border-bottom: 2px double #bfbfbf; border-left: 2px double #bfbfbf; border-right: 2px double #bfbfbf" valign="bottom"><font face="Century Gothic" size="1">
                            <asp:Label ID="c521" runat="server"></asp:Label>
                        </font></td>










                    </tr>


                    <tr>


                        <td align="left" bgcolor="#FFFFFF" height="18" valign="bottom"><font color="#2F0DBF" face="Century Gothic" size="1">Adquisiciones y pagos (excluye activos fijos) gravados tarifa diferente de cero (con derecho a crédito tributario tarifa variable)</td>


                        <td align="center" bgcolor="#B4C7E7" sdnum="1033;" sdval="501" style="border-top: 1px solid #ffffff; border-bottom: 1px solid #ffffff; border-left: 1px solid #ffffff; border-right: 1px solid #ffffff" valign="bottom"><font color="#2F0DBF" face="Century Gothic" size="1">530</font></td>


                        <td align="right" bgcolor="#FFFFFF" sdval="0" style="border-top: 2px double #bfbfbf; border-bottom: 2px double #bfbfbf; border-right: 2px double #bfbfbf" valign="bottom"><font face="Century Gothic" size="1">
                            <asp:Label ID="c530" runat="server"></asp:Label>
                        </font></td>


                        <td align="center" bgcolor="#B4C7E7" sdnum="1033;" sdval="511" style="border-top: 1px solid #ffffff; border-bottom: 1px solid #ffffff; border-left: 1px solid #ffffff; border-right: 1px solid #ffffff" valign="bottom"><font color="#2F0DBF" face="Century Gothic" size="1">533</font></td>


                        <td align="right" bgcolor="#FFFFFF" sdval="0" style="border-top: 2px double #d9d9d9; border-bottom: 2px double #d9d9d9; border-left: 2px double #d9d9d9; border-right: 2px double #d9d9d9" valign="bottom" class="auto-style1"><font face="Century Gothic" size="1">
                            <asp:Label ID="c533" runat="server"></asp:Label>
                        </font></td>


                        <td align="center" bgcolor="#B4C7E7" sdnum="1033;" sdval="521" style="border-top: 1px solid #ffffff; border-bottom: 1px solid #ffffff; border-left: 1px solid #ffffff; border-right: 1px solid #ffffff" valign="bottom"><font color="#2F0DBF" face="Century Gothic" size="1">534</font></td>


                        <td align="right" bgcolor="#FFFFFF" sdval="0" style="border-top: 2px double #bfbfbf; border-bottom: 2px double #bfbfbf; border-left: 2px double #bfbfbf; border-right: 2px double #bfbfbf" valign="bottom"><font face="Century Gothic" size="1">
                            <asp:Label ID="c534" runat="server"></asp:Label>
                        </font></td>










                    </tr>


                    <tr>


                        <td align="left" bgcolor="#FFFFFF" height="18" valign="bottom"><font color="#2F0DBF" face="Century Gothic" size="1">Adquisiciones y pagos locales(excluye activos fi jos) gravados con tarifa 5% (con derecho acrédito tributario)</td>


                        <td align="center" bgcolor="#B4C7E7" sdnum="1033;" sdval="501" style="border-top: 1px solid #ffffff; border-bottom: 1px solid #ffffff; border-left: 1px solid #ffffff; border-right: 1px solid #ffffff" valign="bottom"><font color="#2F0DBF" face="Century Gothic" size="1">540</font></td>


                        <td align="right" bgcolor="#FFFFFF" sdval="0" style="border-top: 2px double #bfbfbf; border-bottom: 2px double #bfbfbf; border-right: 2px double #bfbfbf" valign="bottom"><font face="Century Gothic" size="1">
                            <asp:Label ID="c540" runat="server"></asp:Label>
                        </font></td>


                        <td align="center" bgcolor="#B4C7E7" sdnum="1033;" sdval="511" style="border-top: 1px solid #ffffff; border-bottom: 1px solid #ffffff; border-left: 1px solid #ffffff; border-right: 1px solid #ffffff" valign="bottom"><font color="#2F0DBF" face="Century Gothic" size="1">550</font></td>


                        <td align="right" bgcolor="#FFFFFF" sdval="0" style="border-top: 2px double #d9d9d9; border-bottom: 2px double #d9d9d9; border-left: 2px double #d9d9d9; border-right: 2px double #d9d9d9" valign="bottom" class="auto-style1"><font face="Century Gothic" size="1">
                            <asp:Label ID="c550" runat="server"></asp:Label>
                        </font></td>


                        <td align="center" bgcolor="#B4C7E7" sdnum="1033;" sdval="521" style="border-top: 1px solid #ffffff; border-bottom: 1px solid #ffffff; border-left: 1px solid #ffffff; border-right: 1px solid #ffffff" valign="bottom"><font color="#2F0DBF" face="Century Gothic" size="1">560</font></td>


                        <td align="right" bgcolor="#FFFFFF" sdval="0" style="border-top: 2px double #bfbfbf; border-bottom: 2px double #bfbfbf; border-left: 2px double #bfbfbf; border-right: 2px double #bfbfbf" valign="bottom"><font face="Century Gothic" size="1">
                            <asp:Label ID="c560" runat="server"></asp:Label>
                        </font></td>










                    </tr>


                    <tr>


                        <td align="left" bgcolor="#FFFFFF" height="18" valign="bottom"><font color="#2F0DBF" face="Century Gothic" size="1">Otras adquisiciones y pagos gravados tarifa diferente de cero (sin derecho a crédito tributario)</font></td>


                        <td align="center" bgcolor="#B4C7E7" sdnum="1033;" sdval="502" style="border-top: 1px solid #ffffff; border-bottom: 1px solid #ffffff; border-left: 1px solid #ffffff; border-right: 1px solid #ffffff" valign="bottom"><font color="#2F0DBF" face="Century Gothic" size="1">502</font></td>


                        <td align="right" bgcolor="#FFFFFF" sdval="0" style="border-top: 2px double #bfbfbf; border-bottom: 2px double #bfbfbf; border-right: 2px double #bfbfbf" valign="bottom"><font face="Century Gothic" size="1">
                            <asp:Label ID="c502" runat="server"></asp:Label>
                        </font></td>


                        <td align="center" bgcolor="#B4C7E7" sdnum="1033;" sdval="512" style="border-top: 1px solid #ffffff; border-bottom: 1px solid #ffffff; border-left: 1px solid #ffffff; border-right: 1px solid #ffffff" valign="bottom"><font color="#2F0DBF" face="Century Gothic" size="1">512</font></td>


                        <td align="right" bgcolor="#FFFFFF" sdval="0" style="border-top: 2px double #d9d9d9; border-bottom: 2px double #d9d9d9; border-left: 2px double #d9d9d9; border-right: 2px double #d9d9d9" valign="bottom" class="auto-style1"><font face="Century Gothic" size="1">
                            <asp:Label ID="c512" runat="server"></asp:Label>
                        </font></td>


                        <td align="center" bgcolor="#B4C7E7" sdnum="1033;" sdval="522" style="border-top: 1px solid #ffffff; border-bottom: 1px solid #ffffff; border-left: 1px solid #ffffff; border-right: 1px solid #ffffff" valign="bottom"><font color="#2F0DBF" face="Century Gothic" size="1">522</font></td>


                        <td align="right" bgcolor="#FFFFFF" sdval="0" style="border-top: 2px double #bfbfbf; border-bottom: 2px double #bfbfbf; border-left: 2px double #bfbfbf; border-right: 2px double #bfbfbf" valign="bottom"><font face="Century Gothic" size="1">
                            <asp:Label ID="c522" runat="server"></asp:Label>
                        </font></td>










                    </tr>


                    <tr>


                        <td align="left" bgcolor="#FFFFFF" height="18" valign="bottom"><font color="#2F0DBF" face="Century Gothic" size="1">Importaciones de servicios y/o derechos gravados tarifa diferente de cero</font></td>


                        <td align="center" bgcolor="#B4C7E7" sdnum="1033;" sdval="503" style="border-top: 1px solid #ffffff; border-bottom: 1px solid #ffffff; border-left: 1px solid #ffffff; border-right: 1px solid #ffffff" valign="bottom"><font color="#2F0DBF" face="Century Gothic" size="1">503</font></td>


                        <td bgcolor="#FFFFFF" class="text-right" style="border-top: 2px double #bfbfbf; border-bottom: 2px double #bfbfbf; border-right: 2px double #bfbfbf" valign="bottom"><font face="Century Gothic" size="1">

                            <asp:Label ID="c503" runat="server"></asp:Label>





                        </font></td>


                        <td align="center" bgcolor="#B4C7E7" sdnum="1033;" sdval="513" style="border-top: 1px solid #ffffff; border-bottom: 1px solid #ffffff; border-left: 1px solid #ffffff; border-right: 1px solid #ffffff" valign="bottom"><font color="#2F0DBF" face="Century Gothic" size="1">513</font></td>


                        <td bgcolor="#FFFFFF" class="auto-style2" style="border-top: 2px double #d9d9d9; border-bottom: 2px double #d9d9d9; border-left: 2px double #d9d9d9; border-right: 2px double #d9d9d9" valign="bottom"><font face="Century Gothic" size="1">

                            <asp:Label ID="c513" runat="server"></asp:Label>





                        </font></td>


                        <td align="center" bgcolor="#B4C7E7" sdnum="1033;" sdval="523" style="border-top: 1px solid #ffffff; border-bottom: 1px solid #ffffff; border-left: 1px solid #ffffff; border-right: 1px solid #ffffff" valign="bottom"><font color="#2F0DBF" face="Century Gothic" size="1">523</font></td>


                        <td bgcolor="#FFFFFF" class="text-right" style="border-top: 2px double #bfbfbf; border-bottom: 2px double #bfbfbf; border-left: 2px double #bfbfbf; border-right: 2px double #bfbfbf" valign="bottom"><font face="Century Gothic" size="1">

                            <asp:Label ID="c523" runat="server"></asp:Label>





                        </font></td>










                    </tr>


                    <tr>


                        <td align="left" bgcolor="#FFFFFF" height="18" valign="bottom"><font color="#2F0DBF" face="Century Gothic" size="1">Importaciones de bienes (excluye activos fijos) gravados tarifa diferente de cero</font></td>


                        <td align="center" bgcolor="#B4C7E7" sdnum="1033;" sdval="504" style="border-top: 1px solid #ffffff; border-bottom: 1px solid #ffffff; border-left: 1px solid #ffffff; border-right: 1px solid #ffffff" valign="bottom"><font color="#2F0DBF" face="Century Gothic" size="1">504</font></td>


                        <td align="right" bgcolor="#FFFFFF" sdval="0" style="border-top: 2px double #bfbfbf; border-bottom: 2px double #bfbfbf; border-right: 2px double #bfbfbf" valign="bottom"><font face="Century Gothic" size="1">
                            <asp:Label ID="c504" runat="server"></asp:Label>
                        </font></td>


                        <td align="center" bgcolor="#B4C7E7" sdnum="1033;" sdval="514" style="border-top: 1px solid #ffffff; border-bottom: 1px solid #ffffff; border-left: 1px solid #ffffff; border-right: 1px solid #ffffff" valign="bottom"><font color="#2F0DBF" face="Century Gothic" size="1">514</font></td>


                        <td align="right" bgcolor="#FFFFFF" sdval="0" style="border-top: 2px double #d9d9d9; border-bottom: 2px double #d9d9d9; border-left: 2px double #d9d9d9; border-right: 2px double #d9d9d9" valign="bottom" class="auto-style1"><font face="Century Gothic" size="1">
                            <asp:Label ID="c514" runat="server"></asp:Label>
                        </font></td>


                        <td align="center" bgcolor="#B4C7E7" sdnum="1033;" sdval="524" style="border-top: 1px solid #ffffff; border-bottom: 1px solid #ffffff; border-left: 1px solid #ffffff; border-right: 1px solid #ffffff" valign="bottom"><font color="#2F0DBF" face="Century Gothic" size="1">524</font></td>


                        <td align="right" bgcolor="#FFFFFF" sdval="0" style="border-top: 2px double #bfbfbf; border-bottom: 2px double #bfbfbf; border-left: 2px double #bfbfbf; border-right: 2px double #bfbfbf" valign="bottom"><font face="Century Gothic" size="1">
                            <asp:Label ID="c524" runat="server"></asp:Label>
                        </font></td>










                    </tr>


                    <tr>


                        <td align="left" bgcolor="#FFFFFF" height="18" valign="bottom"><font color="#2F0DBF" face="Century Gothic" size="1">Importaciones de activos fijos gravados tarifa diferente de cero</font></td>


                        <td align="center" bgcolor="#B4C7E7" sdnum="1033;" sdval="505" valign="bottom"><font color="#2F0DBF" face="Century Gothic" size="1">505</font></td>


                        <td bgcolor="#FFFFFF" class="text-right" style="border-top: 2px double #bfbfbf; border-bottom: 2px double #bfbfbf; border-right: 2px double #bfbfbf" valign="bottom"><font face="Century Gothic" size="1">

                            <asp:Label ID="c505" runat="server"></asp:Label>





                        </font></td>


                        <td align="center" bgcolor="#B4C7E7" sdnum="1033;" sdval="515" valign="bottom"><font color="#2F0DBF" face="Century Gothic" size="1">515</font></td>


                        <td bgcolor="#FFFFFF" class="auto-style2" style="border-top: 2px double #d9d9d9; border-bottom: 2px double #d9d9d9; border-left: 2px double #d9d9d9; border-right: 2px double #d9d9d9" valign="bottom"><font face="Century Gothic" size="1">

                            <asp:Label ID="c515" runat="server"></asp:Label>





                        </font></td>


                        <td align="center" bgcolor="#B4C7E7" sdnum="1033;" sdval="525" style="border-top: 1px solid #ffffff; border-bottom: 1px solid #ffffff; border-left: 1px solid #ffffff; border-right: 1px solid #ffffff" valign="bottom"><font color="#2F0DBF" face="Century Gothic" size="1">525</font></td>


                        <td bgcolor="#FFFFFF" class="text-right" style="border-top: 2px double #bfbfbf; border-bottom: 2px double #bfbfbf; border-left: 2px double #bfbfbf; border-right: 2px double #bfbfbf" valign="bottom"><font face="Century Gothic" size="1">

                            <asp:Label ID="c525" runat="server"></asp:Label>





                        </font></td>










                    </tr>


                    <tr>


                        <td align="left" bgcolor="#FFFFFF" height="18" valign="bottom"><font color="#2F0DBF" face="Century Gothic" size="1">IVA generado en la diferencia entre compras y notas credito con difernte tarifa</font></td>


                        <td align="center" bgcolor="#FFFFFF" valign="bottom"><font color="#2F0DBF" face="Century Gothic" size="1"></font></td>


                        <td align="center" bgcolor="#FFFFFF" valign="bottom"><font color="#2F0DBF" face="Century Gothic" size="1"></font></td>


                        <td align="center" bgcolor="#FFFFFF" style="border-left: 1px solid #f2f2f2" valign="bottom"><font color="#2F0DBF" face="Century Gothic" size="1"></font></td>


                        <td align="center" bgcolor="#FFFFFF" style="border-left: 1px solid #f2f2f2" valign="bottom" class="auto-style1"><font color="#2F0DBF" face="Century Gothic" size="1"></font></td>


                        <td align="center" bgcolor="#B4C7E7" sdnum="1033;" sdval="526" style="border-top: 1px solid #ffffff; border-bottom: 1px solid #ffffff; border-left: 1px solid #ffffff; border-right: 1px solid #ffffff" valign="bottom"><font color="#2F0DBF" face="Century Gothic" size="1">526</font></td>


                        <td align="right" bgcolor="#FFFFFF" sdval="0" style="border-top: 2px double #bfbfbf; border-bottom: 2px double #bfbfbf; border-left: 2px double #bfbfbf; border-right: 2px double #bfbfbf" valign="bottom">
                            <asp:TextBox ID="c526" runat="server" AutoPostBack="True" OnTextChanged="c526_TextChanged" Width="100%" Style="text-align: right; font-family: Century Gothic; font-size: 10px"></asp:TextBox>
                        </td>










                    </tr>


                    <tr>


                        <td align="left" bgcolor="#FFFFFF" height="18" valign="bottom"><font color="#2F0DBF" face="Century Gothic" size="1">IVA generado en la diferencia entre adquisiciones y notas de crédito con distinta tarifa (ajuste en negativo al crédito tributario)</font></td>


                        <td align="center" bgcolor="#FFFFFF" valign="bottom"><font color="#2F0DBF" face="Century Gothic" size="1"></font></td>


                        <td align="center" bgcolor="#FFFFFF" valign="bottom"><font color="#2F0DBF" face="Century Gothic" size="1"></font></td>


                        <td align="center" bgcolor="#FFFFFF" valign="bottom"><font color="#2F0DBF" face="Century Gothic" size="1"></font></td>


                        <td align="center" bgcolor="#FFFFFF" valign="bottom" class="auto-style1"><font color="#2F0DBF" face="Century Gothic" size="1"></font></td>


                        <td align="center" bgcolor="#B4C7E7" sdnum="1033;" sdval="527" style="border-top: 1px solid #ffffff; border-left: 1px solid #ffffff; border-right: 1px solid #ffffff" valign="bottom"><font color="#2F0DBF" face="Century Gothic" size="1">527</font></td>


                        <td align="right" bgcolor="#FFFFFF" sdval="0" style="border-top: 2px double #d9d9d9; border-bottom: 2px double #d9d9d9; border-left: 2px double #d9d9d9; border-right: 2px double #d9d9d9" valign="bottom">
                            <asp:TextBox ID="c527" runat="server" AutoPostBack="True" OnTextChanged="c527_TextChanged" Width="100%" Style="text-align: right; font-family: Century Gothic; font-size: 10px"></asp:TextBox>
                        </td>










                    </tr>


                    <tr>


                        <td align="left" bgcolor="#FFFFFF" height="18" valign="bottom"><font color="#2F0DBF" face="Century Gothic" size="1">Importaciones de bienes (incluye activos fijos) gravados tarifa 0%</font></td>


                        <td align="center" bgcolor="#B4C7E7" sdnum="1033;" sdval="506" style="border-top: 1px solid #ffffff; border-bottom: 1px solid #ffffff; border-left: 1px solid #ffffff; border-right: 1px solid #ffffff" valign="bottom"><font color="#2F0DBF" face="Century Gothic" size="1">506</font></td>


                        <td bgcolor="#FFFFFF" class="text-right" style="border-top: 2px double #bfbfbf; border-bottom: 2px double #bfbfbf; border-right: 2px double #bfbfbf" valign="bottom"><font face="Century Gothic" size="1">

                            <asp:Label ID="c506" runat="server"></asp:Label>





                        </font></td>


                        <td align="center" bgcolor="#B4C7E7" sdnum="1033;" sdval="517" style="border-top: 1px solid #ffffff; border-bottom: 1px solid #ffffff; border-left: 1px solid #ffffff; border-right: 1px solid #ffffff" valign="bottom"><font color="#2F0DBF" face="Century Gothic" size="1">516
                        </font></td>


                        <td bgcolor="#FFFFFF" class="auto-style2" valign="bottom"><font color="#2F0DBF" face="Century Gothic" size="1">
                            <font face="Century Gothic" size="1">
                                <asp:Label ID="c516" runat="server"></asp:Label>
                            </font>





                        </font></td>


                        <td></td>


                        <td align="left" bgcolor="#FFFFFF" valign="bottom"><font face="Century Gothic" size="1"></font></td>










                    </tr>


                    <tr>


                        <td align="left" bgcolor="#FFFFFF" height="18" valign="bottom"><font color="#2F0DBF" face="Century Gothic" size="1">Adquisiciones y pagos (incluye activos fijos) gravados tarifa 0%</font></td>


                        <td align="center" bgcolor="#B4C7E7" sdnum="1033;" sdval="507" style="border-top: 1px solid #ffffff; border-bottom: 1px solid #ffffff; border-left: 1px solid #ffffff; border-right: 1px solid #ffffff" valign="bottom"><font color="#2F0DBF" face="Century Gothic" size="1">507</font></td>


                        <td align="right" bgcolor="#FFFFFF" sdval="0" style="border-top: 2px double #bfbfbf; border-bottom: 2px double #bfbfbf; border-right: 2px double #bfbfbf" valign="bottom"><font face="Century Gothic" size="1">
                            <asp:Label ID="c507" runat="server"></asp:Label>
                        </font></td>


                        <td align="center" bgcolor="#B4C7E7" sdnum="1033;" sdval="517" style="border-top: 1px solid #ffffff; border-bottom: 1px solid #ffffff; border-left: 1px solid #ffffff; border-right: 1px solid #ffffff" valign="bottom"><font color="#2F0DBF" face="Century Gothic" size="1">517</font></td>


                        <td align="right" bgcolor="#FFFFFF" sdval="0" style="border-top: 2px double #d9d9d9; border-bottom: 2px double #d9d9d9; border-left: 2px double #d9d9d9; border-right: 2px double #d9d9d9" valign="bottom" class="auto-style1"><font face="Century Gothic" size="1">
                            <asp:Label ID="c517" runat="server"></asp:Label>
                        </font></td>


                        <td align="left" valign="bottom"><font color="#000000"></font></td>


                        <td align="left" valign="bottom"><font color="#000000"></font></td>










                    </tr>


                    <tr>


                        <td align="left" bgcolor="#FFFFFF" height="18" valign="bottom"><font color="#2F0DBF" face="Century Gothic" size="1">Adquisiciones realizadas a contribuyentes RISE</font></td>


                        <td align="center" bgcolor="#B4C7E7" sdnum="1033;" sdval="508" style="border-top: 1px solid #ffffff; border-bottom: 1px solid #ffffff; border-left: 1px solid #ffffff; border-right: 1px solid #ffffff" valign="bottom"><font color="#2F0DBF" face="Century Gothic" size="1">508</font></td>


                        <td align="right" bgcolor="#FFFFFF" sdval="0" style="border-top: 2px double #bfbfbf; border-bottom: 2px double #bfbfbf; border-right: 2px double #bfbfbf" valign="bottom"><font face="Century Gothic" size="1">
                            <asp:Label ID="c508" runat="server"></asp:Label>
                        </font></td>


                        <td align="center" bgcolor="#B4C7E7" sdnum="1033;" sdval="518" style="border-top: 1px solid #ffffff; border-bottom: 1px solid #ffffff; border-left: 1px solid #ffffff; border-right: 1px solid #ffffff" valign="bottom"><font color="#2F0DBF" face="Century Gothic" size="1">518</font></td>


                        <td align="right" bgcolor="#FFFFFF" sdval="0" style="border-top: 2px double #d9d9d9; border-bottom: 2px double #d9d9d9; border-left: 2px double #d9d9d9; border-right: 2px double #d9d9d9" valign="bottom" class="auto-style1"><font face="Century Gothic" size="1">
                            <asp:Label ID="c518" runat="server"></asp:Label>
                        </font></td>


                        <td align="left" bgcolor="#FFFFFF" valign="bottom"><font color="#2F0DBF" face="Century Gothic" size="1"></font></td>


                        <td align="left" bgcolor="#FFFFFF" sdnum="1033;0;0.00" valign="bottom"><font face="Century Gothic" size="1"></font></td>










                    </tr>


                    <tr>


                        <td align="left" bgcolor="#FFC000" height="18" valign="bottom"><b><font face="Century Gothic" size="1">TOTAL ADQUISCIONES</font></b></td>


                        <td align="center" bgcolor="#FFC000" sdnum="1033;" sdval="509" style="border-top: 1px solid #ffffff; border-bottom: 1px solid #ffffff; border-left: 1px solid #ffffff; border-right: 1px solid #ffffff" valign="bottom"><font color="#2F0DBF" face="Century Gothic" size="1">509</font></td>


                        <td align="right" bgcolor="#FFC000" sdval="53.49" style="border-top: 2px double #bfbfbf; border-bottom: 2px double #bfbfbf; border-right: 2px double #bfbfbf" valign="bottom"><font face="Century Gothic" size="1">
                            <asp:Label ID="c509" runat="server"></asp:Label>
                        </font></td>


                        <td align="center" bgcolor="#FFC000" sdnum="1033;" sdval="519" style="border-top: 1px solid #ffffff; border-bottom: 1px solid #ffffff; border-left: 1px solid #ffffff; border-right: 1px solid #ffffff" valign="bottom"><font color="#2F0DBF" face="Century Gothic" size="1">519</font></td>


                        <td align="right" bgcolor="#FFC000" sdval="53.49" style="border-top: 2px double #bfbfbf; border-bottom: 2px double #bfbfbf; border-right: 2px double #bfbfbf" valign="bottom" class="auto-style1"><font face="Century Gothic" size="1">
                            <asp:Label ID="c519" runat="server"></asp:Label>
                        </font></td>


                        <td align="center" bgcolor="#FFC000" sdnum="1033;" sdval="529" style="border-bottom: 1px solid #ffffff; border-left: 1px solid #ffffff; border-right: 1px solid #ffffff" valign="bottom"><font color="#2F0DBF" face="Century Gothic" size="1">529</font></td>


                        <td align="right" bgcolor="#FFC000" sdval="6.42" style="border-bottom: 2px double #bfbfbf; border-left: 2px double #bfbfbf; border-right: 2px double #bfbfbf" valign="bottom"><font face="Century Gothic" size="1">
                            <asp:Label ID="c529" runat="server"></asp:Label>
                        </font></td>










                    </tr>


                    <tr>


                        <td align="left" bgcolor="#FFFFFF" height="18" valign="bottom"><font color="#2F0DBF" face="Century Gothic" size="1">Adquisciones no objeto de IVA</font></td>


                        <td align="center" bgcolor="#B4C7E7" sdnum="1033;" sdval="531" style="border-top: 1px solid #ffffff; border-bottom: 1px solid #ffffff; border-left: 1px solid #ffffff; border-right: 1px solid #ffffff" valign="bottom"><font color="#2F0DBF" face="Century Gothic" size="1">531</font></td>


                        <td align="right" bgcolor="#FFFFFF" sdval="0" style="border-top: 2px double #bfbfbf; border-bottom: 2px double #bfbfbf; border-right: 2px double #bfbfbf" valign="bottom"><font face="Century Gothic" size="1">
                            <asp:Label ID="c531" runat="server"></asp:Label>
                        </font></td>


                        <td align="center" bgcolor="#B4C7E7" sdnum="1033;" sdval="541" style="border-top: 1px solid #ffffff; border-bottom: 1px solid #ffffff; border-left: 1px solid #ffffff; border-right: 1px solid #ffffff" valign="bottom"><font color="#2F0DBF" face="Century Gothic" size="1">541</font></td>


                        <td align="right" bgcolor="#FFFFFF" sdval="0" style="border-top: 2px double #d9d9d9; border-bottom: 2px double #d9d9d9; border-left: 2px double #d9d9d9; border-right: 2px double #d9d9d9" valign="bottom" class="auto-style1"><font face="Century Gothic" size="1">
                            <asp:Label ID="c541" runat="server"></asp:Label>
                        </font></td>


                        <td align="left" bgcolor="#FFFFFF" valign="bottom"><font face="Century Gothic" size="1"></font></td>


                        <td align="left" bgcolor="#FFFFFF" sdnum="1033;0;0.00" valign="bottom"><font face="Century Gothic" size="1"></font></td>










                    </tr>


                    <tr>


                        <td align="left" bgcolor="#FFFFFF" height="18" valign="bottom"><font color="#2F0DBF" face="Century Gothic" size="1">Adquisciones exentas pago del IVA</font></td>


                        <td align="center" bgcolor="#B4C7E7" sdnum="1033;" sdval="532" style="border-top: 1px solid #ffffff; border-bottom: 1px solid #ffffff; border-left: 1px solid #ffffff; border-right: 1px solid #ffffff" valign="bottom"><font color="#2F0DBF" face="Century Gothic" size="1">532</font></td>


                        <td align="right" bgcolor="#FFFFFF" sdval="0" style="border-top: 2px double #bfbfbf; border-bottom: 2px double #bfbfbf; border-right: 2px double #bfbfbf" valign="bottom"><font face="Century Gothic" size="1">
                            <asp:Label ID="c532" runat="server"></asp:Label>
                        </font></td>


                        <td align="center" bgcolor="#B4C7E7" sdnum="1033;" sdval="542" style="border-top: 1px solid #ffffff; border-bottom: 1px solid #ffffff; border-left: 1px solid #ffffff; border-right: 1px solid #ffffff" valign="bottom"><font color="#2F0DBF" face="Century Gothic" size="1">542</font></td>


                        <td align="right" bgcolor="#FFFFFF" sdval="0" style="border-top: 2px double #d9d9d9; border-bottom: 2px double #d9d9d9; border-left: 2px double #d9d9d9; border-right: 2px double #d9d9d9" valign="bottom" class="auto-style1"><font face="Century Gothic" size="1">
                            <asp:Label ID="c542" runat="server"></asp:Label>
                        </font></td>


                        <td align="left" bgcolor="#FFFFFF" valign="bottom"><font color="#2F0DBF" face="Century Gothic" size="1"></font></td>


                        <td align="left" bgcolor="#FFFFFF" valign="bottom"><font color="#2F0DBF" face="Century Gothic" size="1"></font></td>










                    </tr>


                    <tr>


                        <td align="left" bgcolor="#FFFFFF" height="18" valign="bottom"><font color="#2F0DBF" face="Century Gothic" size="1">Notas de credito tarifa 0% por compensar</font></td>


                        <td align="left" bgcolor="#FFFFFF" valign="bottom"><font color="#2F0DBF" face="Century Gothic" size="1"></font></td>


                        <td align="left" bgcolor="#FFFFFF" valign="bottom"><font face="Century Gothic" size="1"></font></td>


                        <td align="center" bgcolor="#B4C7E7" sdnum="1033;" sdval="543" style="border-top: 1px solid #ffffff; border-bottom: 1px solid #ffffff; border-left: 1px solid #ffffff; border-right: 1px solid #ffffff" valign="bottom"><font color="#2F0DBF" face="Century Gothic" size="1">543</font></td>


                        <td align="right" bgcolor="#FFFFFF" sdval="0" style="border-top: 2px double #d9d9d9; border-bottom: 2px double #d9d9d9; border-left: 2px double #d9d9d9; border-right: 2px double #d9d9d9" valign="bottom" class="auto-style1">
                            <asp:TextBox ID="c543" runat="server" AutoPostBack="True" OnTextChanged="c543_TextChanged" Width="100%" Style="text-align: right; font-family: Century Gothic; font-size: 10px"></asp:TextBox>
                        </td>


                        <td align="left" bgcolor="#FFFFFF" valign="bottom"><font face="Century Gothic" size="1"></font></td>


                        <td align="left" bgcolor="#FFFFFF" sdnum="1033;0;0.00" valign="bottom"><font face="Century Gothic" size="1"></font></td>










                    </tr>


                    <tr>


                        <td align="left" bgcolor="#FFFFFF" height="18" valign="bottom"><font color="#2F0DBF" face="Century Gothic" size="1">Notas de crédito tarifa diferente de cero por compensar próximo mes</font></td>


                        <td align="left" bgcolor="#FFFFFF" valign="bottom"><font color="#2F0DBF" face="Century Gothic" size="1"></font></td>


                        <td align="left" bgcolor="#FFFFFF" valign="bottom"><font face="Century Gothic" size="1"></font></td>


                        <td align="center" bgcolor="#B4C7E7" sdnum="1033;" sdval="544" style="border-top: 1px solid #ffffff; border-bottom: 1px solid #ffffff; border-left: 1px solid #ffffff; border-right: 1px solid #ffffff" valign="bottom"><font color="#2F0DBF" face="Century Gothic" size="1">544</font></td>


                        <td align="right" bgcolor="#FFFFFF" sdval="0" style="border-top: 2px double #d9d9d9; border-bottom: 2px double #d9d9d9; border-left: 2px double #d9d9d9; border-right: 2px double #d9d9d9" valign="bottom" class="auto-style1"><font face="Century Gothic" size="1">
                            <asp:Label ID="c544" runat="server"></asp:Label>
                        </font></td>


                        <td align="center" bgcolor="#B4C7E7" sdnum="1033;" sdval="554" style="border-top: 1px solid #ffffff; border-bottom: 1px solid #ffffff; border-left: 1px solid #ffffff; border-right: 1px solid #ffffff" valign="bottom"><font color="#2F0DBF" face="Century Gothic" size="1">554</font></td>


                        <td align="right" bgcolor="#FFFFFF" sdval="0" style="border-top: 2px double #bfbfbf; border-bottom: 2px double #bfbfbf; border-left: 2px double #bfbfbf; border-right: 2px double #bfbfbf" valign="bottom"><font face="Century Gothic" size="1">
                            <asp:Label ID="c554" runat="server"></asp:Label>
                        </font></td>










                    </tr>


                    <tr>


                        <td align="left" bgcolor="#FFFFFF" height="18" valign="bottom"><font color="#2F0DBF" face="Century Gothic" size="1">Pagos netos por reembolso como intermediario</font></td>


                        <td align="center" bgcolor="#B4C7E7" sdnum="1033;" sdval="535" style="border-top: 1px solid #ffffff; border-bottom: 1px solid #ffffff; border-left: 1px solid #ffffff; border-right: 1px solid #ffffff" valign="bottom"><font color="#2F0DBF" face="Century Gothic" size="1">535</font></td>


                        <td align="right" bgcolor="#FFFFFF" sdval="1867.03" style="border-top: 2px double #d9d9d9; border-bottom: 2px double #d9d9d9; border-left: 2px double #d9d9d9; border-right: 2px double #d9d9d9" valign="bottom"><font face="Century Gothic" size="1">
                            <asp:Label ID="c535" runat="server"></asp:Label>
                        </font></td>


                        <td align="center" bgcolor="#B4C7E7" sdnum="1033;" sdval="545" style="border-top: 1px solid #ffffff; border-bottom: 1px solid #ffffff; border-left: 1px solid #ffffff; border-right: 1px solid #ffffff" valign="bottom"><font color="#2F0DBF" face="Century Gothic" size="1">545</font></td>


                        <td align="right" bgcolor="#FFFFFF" sdval="1867.03" style="border-top: 2px double #d9d9d9; border-bottom: 2px double #d9d9d9; border-left: 2px double #d9d9d9; border-right: 2px double #d9d9d9" valign="bottom" class="auto-style1"><font face="Century Gothic" size="1">
                            <asp:Label ID="c545" runat="server"></asp:Label>
                        </font></td>


                        <td align="center" bgcolor="#B4C7E7" sdnum="1033;" sdval="555" style="border-top: 1px solid #ffffff; border-bottom: 1px solid #ffffff; border-left: 1px solid #ffffff; border-right: 1px solid #ffffff" valign="bottom"><font color="#2F0DBF" face="Century Gothic" size="1">555</font></td>


                        <td align="right" bgcolor="#FFFFFF" sdval="213.17" style="border-top: 2px double #bfbfbf; border-bottom: 2px double #bfbfbf; border-left: 2px double #bfbfbf; border-right: 2px double #bfbfbf" valign="bottom"><font face="Century Gothic" size="1">
                            <asp:Label ID="c555" runat="server"></asp:Label>
                        </font></td>










                    </tr>


                    <tr>


                        <td align="left" bgcolor="#FFFFFF" height="18" valign="bottom"><font color="#2F0DBF" face="Century Gothic" size="1"></font></td>


                        <td align="left" bgcolor="#FFFFFF" valign="bottom"><font color="#2F0DBF" face="Century Gothic" size="1"></font></td>


                        <td align="left" bgcolor="#FFFFFF" valign="bottom"><font face="Century Gothic" size="1"></font></td>


                        <td align="left" bgcolor="#FFFFFF" valign="bottom"><font face="Century Gothic" size="1"></font></td>


                        <td align="left" bgcolor="#FFFFFF" valign="bottom" class="auto-style1"><font face="Century Gothic" size="1"></font></td>


                        <td align="left" bgcolor="#FFFFFF" valign="bottom"><font face="Century Gothic" size="1"></font></td>


                        <td align="left" bgcolor="#FFFFFF" sdnum="1033;0;0.00" valign="bottom"><font face="Century Gothic" size="1"></font></td>










                    </tr>


                    <tr>


                        <td align="left" bgcolor="#FFFFFF" height="18" valign="bottom"><font color="#2F0DBF" face="Century Gothic" size="1">FactorFactor de proporcionalidad para crédito tributario</font></td>


                        <td align="left" bgcolor="#FFFFFF" valign="bottom"><font color="#2F0DBF" face="Century Gothic" size="1"></font></td>


                        <td align="left" bgcolor="#FFFFFF" style="background-color: yellow" valign="bottom"><font face="Century Gothic" size="1">

                            <asp:CheckBox ID="chkManual" runat="server" Text="Manual" />





                        </font></td>


                        <td align="left" bgcolor="#FFFFFF" valign="bottom"><font face="Century Gothic" size="1"></font></td>


                        <td align="left" bgcolor="#FFFFFF" valign="bottom" class="auto-style1"><font face="Century Gothic" size="1"></font></td>


                        <td align="center" bgcolor="#B4C7E7" sdnum="1033;" sdval="563" style="border-top: 1px solid #ffffff; border-bottom: 1px solid #ffffff; border-left: 1px solid #ffffff; border-right: 1px solid #ffffff" valign="bottom"><font color="#2F0DBF" face="Century Gothic" size="1">563</font></td>


                        <td align="right" bgcolor="#FFFFFF" sdval="0" style="border-top: 2px double #bfbfbf; border-bottom: 2px double #bfbfbf; border-left: 2px double #bfbfbf; border-right: 2px double #bfbfbf" valign="bottom">
                            <font face="Century Gothic" size="1">
                                <asp:Label ID="c563" runat="server" AutoPostBack="True"></asp:Label></font>
                        </td>










                    </tr>


                    <tr>


                        <td align="left" bgcolor="#FFFFFF" height="18" valign="bottom"><font color="#2F0DBF" face="Century Gothic" size="1">Crédito tributario aplicable en este período (de acuerdo al factor de proporcionalidad o a su contabilidad)</font></td>


                        <td align="left" bgcolor="#FFFFFF" valign="bottom"><font color="#2F0DBF" face="Century Gothic" size="1"></font></td>


                        <td align="left" bgcolor="#FFFFFF" valign="bottom"><font face="Century Gothic" size="1"></font></td>


                        <td align="left" bgcolor="#FFFFFF" valign="bottom"><font face="Century Gothic" size="1"></font></td>


                        <td align="left" bgcolor="#FFFFFF" valign="bottom" class="auto-style1"><font face="Century Gothic" size="1"></font></td>


                        <td align="center" bgcolor="#B4C7E7" sdnum="1033;" sdval="564" style="border-top: 1px solid #ffffff; border-bottom: 1px solid #ffffff; border-left: 1px solid #ffffff; border-right: 1px solid #ffffff" valign="bottom"><font color="#2F0DBF" face="Century Gothic" size="1">564</font></td>


                        <td align="right" bgcolor="#FFFFFF" sdval="0" style="border-top: 2px double #bfbfbf; border-bottom: 2px double #bfbfbf; border-left: 2px double #bfbfbf; border-right: 2px double #bfbfbf" valign="bottom"><font face="Century Gothic" size="1">
                            <asp:TextBox ID="c564" runat="server" AutoPostBack="True" OnTextChanged="c564_TextChanged" Width="100%" Style="text-align: right; font-family: Century Gothic; font-size: 10px"></asp:TextBox>
                        </font></td>










                    </tr>


                    <tr>


                        <td align="left" bgcolor="#FFFFFF" height="18" valign="bottom"><font color="#2F0DBF" face="Century Gothic" size="1">Valor de IVA no considerado como crédito triburatio por factor de proporcionalidad
                                                                                                                                                                                                                                                                                            
                                                                                                                                                                                                                                                                                            
                                                                                                                                                                                                                                                                                            
                                                                                                                                                                                                                                                                                            
                        </font></td>


                        <td align="left" bgcolor="#FFFFFF" valign="bottom"><font color="#2F0DBF" face="Century Gothic" size="1"></font></td>


                        <td align="left" bgcolor="#FFFFFF" valign="bottom"><font face="Century Gothic" size="1"></font></td>


                        <td align="left" bgcolor="#FFFFFF" valign="bottom"><font face="Century Gothic" size="1"></font></td>


                        <td align="left" bgcolor="#FFFFFF" valign="bottom" class="auto-style1"><font face="Century Gothic" size="1"></font></td>


                        <td align="center" bgcolor="#B4C7E7" sdnum="1033;" sdval="564" style="border-top: 1px solid #ffffff; border-bottom: 1px solid #ffffff; border-left: 1px solid #ffffff; border-right: 1px solid #ffffff" valign="bottom"><font color="#2F0DBF" face="Century Gothic" size="1">565</font>
                        </td>


                        <td align="right" bgcolor="#FFFFFF" sdval="0" style="border-top: 2px double #bfbfbf; border-bottom: 2px double #bfbfbf; border-left: 2px double #bfbfbf; border-right: 2px double #bfbfbf" valign="bottom">
                            <font face="Century Gothic" size="1">
                                <asp:Label ID="c565" runat="server" AutoPostBack="True"></asp:Label></font>

                        </td>
                    </tr>


                    <tr>


                        <td align="left" bgcolor="#FFFFFF" height="18" valign="bottom"><font color="#2F0DBF" face="Century Gothic" size="1">Total de comprobantes de venta recibidos</font></td>


                        <td align="center" bgcolor="#B4C7E7" sdnum="1033;" sdval="115" style="border-top: 1px solid #ffffff; border-bottom: 1px solid #ffffff; border-left: 1px solid #ffffff; border-right: 1px solid #ffffff" valign="bottom"><font color="#2F0DBF" face="Century Gothic" size="1">115</font></td>


                        <td align="right" bgcolor="#FFFFFF" sdnum="1033;" sdval="2" style="border-top: 2px double #bfbfbf; border-bottom: 2px double #bfbfbf; border-left: 2px double #bfbfbf; border-right: 2px double #bfbfbf" valign="bottom"><font face="Century Gothic" size="1">
                            <asp:Label ID="c115" runat="server"></asp:Label>
                        </font></td>


                        <td align="left" bgcolor="#FFFFFF" valign="bottom"><font face="Century Gothic" size="1"></font></td>


                        <td align="left" bgcolor="#FFFFFF" valign="bottom" class="auto-style1"><font color="#2F0DBF" face="Century Gothic" size="1">Notas de venta</font></td>


                        <td align="center" bgcolor="#B4C7E7" sdnum="1033;" sdval="117" style="border-top: 1px solid #ffffff; border-bottom: 1px solid #ffffff; border-left: 1px solid #ffffff; border-right: 1px solid #ffffff" valign="bottom"><font color="#2F0DBF" face="Century Gothic" size="1">117</font></td>


                        <td align="right" bgcolor="#FFFFFF" sdnum="1033;" sdval="0" style="border-top: 2px double #bfbfbf; border-bottom: 2px double #bfbfbf; border-left: 2px double #bfbfbf; border-right: 2px double #bfbfbf" valign="bottom"><font face="Century Gothic" size="1">
                            <asp:Label ID="c117" runat="server"></asp:Label>
                        </font></td>










                    </tr>


                    <tr>


                        <td align="left" bgcolor="#FFFFFF" height="18" valign="bottom"><font color="#2F0DBF" face="Century Gothic" size="1">Total liquidaciones de compra emitidas (por pagos tarifa 0% de IVA, o por reembolsos en relación de dependencia)</font></td>


                        <td align="left" bgcolor="#FFFFFF" valign="bottom"><font color="#2F0DBF" face="Century Gothic" size="1"></font></td>


                        <td align="left" bgcolor="#FFFFFF" valign="bottom"><font face="Century Gothic" size="1"></font></td>


                        <td align="left" bgcolor="#FFFFFF" valign="bottom"><font face="Century Gothic" size="1"></font></td>


                        <td align="left" bgcolor="#FFFFFF" valign="bottom" class="auto-style1"><font face="Century Gothic" size="1"></font></td>


                        <td align="center" bgcolor="#B4C7E7" sdnum="1033;" sdval="119" style="border-top: 1px solid #ffffff; border-bottom: 1px solid #ffffff; border-left: 1px solid #ffffff; border-right: 1px solid #ffffff" valign="bottom"><font color="#2F0DBF" face="Century Gothic" size="1">119</font></td>


                        <td align="right" bgcolor="#FFFFFF" sdnum="1033;" sdval="0" style="border-top: 2px double #bfbfbf; border-bottom: 2px double #bfbfbf; border-left: 2px double #bfbfbf; border-right: 2px double #bfbfbf" valign="bottom">
                            <asp:TextBox ID="c119" runat="server" AutoPostBack="True" OnTextChanged="c119_TextChanged" Width="100%" Style="text-align: right; font-family: Century Gothic; font-size: 10px"></asp:TextBox>
                        </td>










                    </tr>


                    <tr>


                        <td align="left" bgcolor="#0070C0" height="18" valign="bottom" colspan="7"><b><font color="#FFFFFF" face="Century Gothic" size="1">RESUMEN IMPOSITIVO: AGENTE DE PERCEPCIÓN DEL IMPUESTO AL VALOR AGREGADO</font></b></td>










                    </tr>


                    <tr>


                        <td align="left" bgcolor="#FFFFFF" height="18" valign="bottom" colspan="5"><font color="#2F0DBF" face="Century Gothic" size="1">Imp causado</font></td>


                        <td align="center" bgcolor="#B4C7E7" sdnum="1033;" sdval="601" style="border-top: 1px solid #ffffff; border-bottom: 1px solid #ffffff; border-left: 1px solid #ffffff; border-right: 1px solid #ffffff" valign="bottom"><font color="#2F0DBF" face="Century Gothic" size="1">601</font></td>


                        <td align="right" bgcolor="#FFFFFF" sdval="0" style="border-top: 2px double #bfbfbf; border-bottom: 2px double #bfbfbf; border-left: 2px double #bfbfbf; border-right: 2px double #bfbfbf" valign="bottom"><font face="Century Gothic" size="1">
                            <asp:Label ID="c601" runat="server"></asp:Label>
                        </font></td>










                    </tr>


                    <tr>


                        <td align="left" bgcolor="#FFFFFF" height="18" valign="bottom" colspan="5"><font color="#2F0DBF" face="Century Gothic" size="1">Crédito tributario aplicable en este período</font></td>


                        <td align="center" bgcolor="#B4C7E7" sdnum="1033;" sdval="602" style="border-top: 1px solid #ffffff; border-bottom: 1px solid #ffffff; border-left: 1px solid #ffffff; border-right: 1px solid #ffffff" valign="bottom"><font color="#2F0DBF" face="Century Gothic" size="1">602</font></td>


                        <td align="right" bgcolor="#FFFFFF" sdval="0" style="border-top: 2px double #bfbfbf; border-bottom: 2px double #bfbfbf; border-left: 2px double #bfbfbf; border-right: 2px double #bfbfbf" valign="bottom"><font face="Century Gothic" size="1">
                            <asp:Label ID="c602" runat="server"></asp:Label>
                        </font></td>










                    </tr>


                    <tr>


                        <td align="left" bgcolor="#FFFFFF" colspan="5" height="18" valign="bottom"><font color="#2F0DBF" face="Century Gothic" size="1">(-) Compensacion IVA ventas efectuadas totalidad medio electronico</font></td>


                        <td align="center" bgcolor="#B4C7E7" sdnum="1033;" sdval="603" style="border-top: 1px solid #ffffff; border-bottom: 1px solid #ffffff; border-left: 1px solid #ffffff; border-right: 1px solid #ffffff" valign="bottom"><font color="#2F0DBF" face="Century Gothic" size="1">603</font></td>


                        <td align="right" bgcolor="#FFFFFF" sdval="0" style="border-top: 2px double #bfbfbf; border-bottom: 2px double #bfbfbf; border-left: 2px double #bfbfbf; border-right: 2px double #bfbfbf" valign="bottom"><font face="Century Gothic" size="1">
                            <asp:Label ID="c603" runat="server"></asp:Label>
                        </font></td>








                    </tr>


                    <tr>


                        <td align="left" bgcolor="#FFFFFF" colspan="5" height="18" valign="bottom"><font color="#2F0DBF" face="Century Gothic" size="1">(-) Compensacion IVA ventas efectuadas zona de Ley Solidaria</font></td>


                        <td align="center" bgcolor="#B4C7E7" sdnum="1033;" sdval="604" style="border-top: 1px solid #ffffff; border-bottom: 1px solid #ffffff; border-left: 1px solid #ffffff; border-right: 1px solid #ffffff" valign="bottom"><font color="#2F0DBF" face="Century Gothic" size="1">604</font></td>


                        <td align="right" bgcolor="#FFFFFF" sdval="0" style="border-top: 2px double #bfbfbf; border-bottom: 2px double #bfbfbf; border-left: 2px double #bfbfbf; border-right: 2px double #bfbfbf" valign="bottom">
                            <asp:TextBox ID="c604" runat="server" AutoPostBack="True" OnTextChanged="c604_TextChanged" Width="100%" Style="text-align: right; font-family: Century Gothic; font-size: 10px"></asp:TextBox>
                        </td>








                    </tr>


                    <tr>


                        <td align="left" bgcolor="#FFFFFF" height="18" valign="bottom" colspan="5"><font color="#2F0DBF" face="Century Gothic" size="1">(-) Saldo credito tributario mes anterior por adquisiciones e importaciones</font></td>


                        <td align="center" bgcolor="#B4C7E7" sdnum="1033;" sdval="605" style="border-top: 1px solid #ffffff; border-bottom: 1px solid #ffffff; border-left: 1px solid #ffffff; border-right: 1px solid #ffffff" valign="bottom"><font color="#2F0DBF" face="Century Gothic" size="1">605</font></td>


                        <td align="right" bgcolor="#FFFFFF" sdval="0" style="border-top: 2px double #bfbfbf; border-bottom: 2px double #bfbfbf; border-left: 2px double #bfbfbf; border-right: 2px double #bfbfbf" valign="bottom"><font face="Century Gothic" size="1">
                            <asp:Label ID="c605" runat="server"></asp:Label>
                        </font></td>










                    </tr>


                    <tr>


                        <td align="left" bgcolor="#FFFFFF" height="18" valign="bottom" colspan="5"><font color="#2F0DBF" face="Century Gothic" size="1">(-) Saldo credito tributario mes anterior por retenciones en la fuente de IVA que le han sido efectuadas</font></td>


                        <td align="center" bgcolor="#B4C7E7" sdnum="1033;" sdval="606" style="border-top: 1px solid #ffffff; border-bottom: 1px solid #ffffff; border-left: 1px solid #ffffff; border-right: 1px solid #ffffff" valign="bottom"><font color="#2F0DBF" face="Century Gothic" size="1">606</font></td>


                        <td align="right" bgcolor="#FFFFFF" sdval="1894.44" style="border-top: 2px double #bfbfbf; border-bottom: 2px double #bfbfbf; border-left: 2px double #bfbfbf; border-right: 2px double #bfbfbf" valign="bottom"><font face="Century Gothic" size="1">
                            <asp:Label ID="c606" runat="server"></asp:Label>
                        </font></td>
                    </tr>


                    <tr>


                        <td align="left" bgcolor="#FFFFFF" colspan="5" height="18" style="border-right: 1px solid #f2f2f2" valign="bottom"><font color="#2F0DBF" face="Century Gothic" size="1">(-) Saldo credito tributario mes anterior por compensación de IVA por ventas efectuadas con medio electrónico</font></td>


                        <td align="center" bgcolor="#B4C7E7" sdnum="1033;" sdval="607" style="border-top: 1px solid #ffffff; border-bottom: 1px solid #ffffff; border-left: 1px solid #ffffff; border-right: 1px solid #ffffff" valign="bottom"><font color="#2F0DBF" face="Century Gothic" size="1">607</font></td>


                        <td align="right" bgcolor="#FFFFFF" sdval="0" style="border-top: 2px double #bfbfbf; border-bottom: 2px double #bfbfbf; border-left: 2px double #bfbfbf; border-right: 2px double #bfbfbf" valign="bottom">
                            <asp:TextBox ID="c607" runat="server" AutoPostBack="True" OnTextChanged="c607_TextChanged" Width="100%" Style="text-align: right; font-family: Century Gothic; font-size: 10px"></asp:TextBox>
                        </td>






                    </tr>


                    <tr>


                        <td align="left" bgcolor="#FFFFFF" colspan="5" height="18" style="border-right: 1px solid #f2f2f2" valign="bottom"><font color="#2F0DBF" face="Century Gothic" size="1">(-) Saldo credito tributario mes anterior por compensacion IVA ventas efectuadas totalidad medio electronico</font></td>


                        <td align="center" bgcolor="#B4C7E7" sdnum="1033;" sdval="608" style="border-top: 1px solid #ffffff; border-bottom: 1px solid #ffffff; border-left: 1px solid #ffffff; border-right: 1px solid #ffffff" valign="bottom"><font color="#2F0DBF" face="Century Gothic" size="1">608</font></td>


                        <td align="right" bgcolor="#FFFFFF" sdval="0" style="border-top: 2px double #bfbfbf; border-bottom: 2px double #bfbfbf; border-left: 2px double #bfbfbf; border-right: 2px double #bfbfbf" valign="bottom">
                            <asp:TextBox ID="c608" runat="server" AutoPostBack="True" OnTextChanged="c608_TextChanged" Width="100%"></asp:TextBox>
                        </td>






                    </tr>


                    <tr>


                        <td align="left" bgcolor="#FFFFFF" height="18" valign="bottom" colspan="5"><font color="#2F0DBF" face="Century Gothic" size="1">(-) Retenciones en la fuente de IVA que le han sido efectuadas en este período</font></td>


                        <td align="center" bgcolor="#B4C7E7" sdnum="1033;" sdval="609" style="border-top: 1px solid #ffffff; border-bottom: 1px solid #ffffff; border-left: 1px solid #ffffff; border-right: 1px solid #ffffff" valign="bottom"><font color="#2F0DBF" face="Century Gothic" size="1">609</font></td>


                        <td align="right" bgcolor="#FFFFFF" sdval="0" style="border-top: 2px double #bfbfbf; border-bottom: 2px double #bfbfbf; border-left: 2px double #bfbfbf; border-right: 2px double #bfbfbf" valign="bottom"><font face="Century Gothic" size="1">
                            <asp:Label ID="c609" runat="server"></asp:Label>
                        </font></td>










                    </tr>


                    <tr>


                        <td align="left" bgcolor="#FFFFFF" height="18" valign="bottom" colspan="5"><font color="#2F0DBF" face="Century Gothic" size="1">(-) Iva devuelto o descontado por transacciones realizadas con personas adultas mayores a personas con discapacidad</font></td>


                        <td align="center" bgcolor="#B4C7E7" sdnum="1033;" sdval="610" style="border-top: 1px solid #ffffff; border-bottom: 1px solid #ffffff; border-left: 1px solid #ffffff; border-right: 1px solid #ffffff" valign="bottom"><font color="#2F0DBF" face="Century Gothic" size="1">622</font></td>


                        <td align="right" bgcolor="#FFFFFF" sdval="0" style="border-top: 2px double #bfbfbf; border-bottom: 2px double #bfbfbf; border-left: 2px double #bfbfbf; border-right: 2px double #bfbfbf" valign="bottom">
                            <asp:TextBox ID="c622" runat="server" AutoPostBack="True" OnTextChanged="c622_TextChanged" Width="100%" Style="text-align: right; font-family: Century Gothic; font-size: 10px"></asp:TextBox>
                        </td>
                    </tr>


                    <tr>


                        <td align="left" bgcolor="#FFFFFF" height="18" valign="bottom" colspan="5"><font color="#2F0DBF" face="Century Gothic" size="1">(+) Ajuste por IVA devuelto o descontado por adquisiciones con medio electronico</font></td>


                        <td align="center" bgcolor="#B4C7E7" sdnum="1033;" sdval="610" style="border-top: 1px solid #ffffff; border-bottom: 1px solid #ffffff; border-left: 1px solid #ffffff; border-right: 1px solid #ffffff" valign="bottom"><font color="#2F0DBF" face="Century Gothic" size="1">610</font></td>


                        <td align="right" bgcolor="#FFFFFF" sdval="0" style="border-top: 2px double #bfbfbf; border-bottom: 2px double #bfbfbf; border-left: 2px double #bfbfbf; border-right: 2px double #bfbfbf" valign="bottom">
                            <asp:TextBox ID="c610" runat="server" AutoPostBack="True" OnTextChanged="c610_TextChanged" Width="100%" Style="text-align: right; font-family: Century Gothic; font-size: 10px"></asp:TextBox>
                        </td>

                    </tr>


                    <tr>


                        <td align="left" bgcolor="#FFFFFF" height="18" valign="bottom" colspan="5"><font color="#2F0DBF" face="Century Gothic" size="1">(+) Ajuste por IVA devuelto o descontado por adquisiciones Ley Solidaridad</font></td>


                        <td align="center" bgcolor="#B4C7E7" sdnum="1033;" sdval="611" style="border-top: 1px solid #ffffff; border-bottom: 1px solid #ffffff; border-left: 1px solid #ffffff; border-right: 1px solid #ffffff" valign="bottom"><font color="#2F0DBF" face="Century Gothic" size="1">611</font></td>


                        <td align="right" bgcolor="#FFFFFF" sdval="0" style="border-top: 2px double #bfbfbf; border-bottom: 2px double #bfbfbf; border-left: 2px double #bfbfbf; border-right: 2px double #bfbfbf" valign="bottom">
                            <asp:TextBox ID="c611" runat="server" AutoPostBack="True" OnTextChanged="c611_TextChanged" Width="100%" Style="text-align: right; font-family: Century Gothic; font-size: 10px"></asp:TextBox>
                        </td>

                    </tr>


                    <tr>


                        <td align="left" bgcolor="#FFFFFF" height="18" valign="bottom" colspan="5"><font color="#2F0DBF" face="Century Gothic" size="1">(+) Ajuste por IVA devuelto imputable al credio tributario del mes por devoluciones IVA</font></td>


                        <td align="center" bgcolor="#B4C7E7" sdnum="1033;" sdval="612" style="border-top: 1px solid #ffffff; border-bottom: 1px solid #ffffff; border-left: 1px solid #ffffff; border-right: 1px solid #ffffff" valign="bottom"><font color="#2F0DBF" face="Century Gothic" size="1">612</font></td>


                        <td align="right" bgcolor="#FFFFFF" sdval="0" style="border-top: 2px double #bfbfbf; border-bottom: 2px double #bfbfbf; border-left: 2px double #bfbfbf; border-right: 2px double #bfbfbf" valign="bottom">
                            <asp:TextBox ID="c612" runat="server" AutoPostBack="True" OnTextChanged="c612_TextChanged" Width="100%" Style="text-align: right; font-family: Century Gothic; font-size: 10px"></asp:TextBox>
                        </td>
                    </tr>


                    <tr>


                        <td align="left" bgcolor="#FFFFFF" height="18" valign="bottom" colspan="5"><font color="#2F0DBF" face="Century Gothic" size="1">(+) Ajuste por IVA devuelto imputable al credio tributario del mes por retenciones IVA</font></td>


                        <td align="center" bgcolor="#B4C7E7" sdnum="1033;" sdval="613" style="border-top: 1px solid #ffffff; border-bottom: 1px solid #ffffff; border-left: 1px solid #ffffff; border-right: 1px solid #ffffff" valign="bottom"><font color="#2F0DBF" face="Century Gothic" size="1">613</font></td>


                        <td align="right" bgcolor="#FFFFFF" sdval="0" style="border-top: 2px double #bfbfbf; border-bottom: 2px double #bfbfbf; border-left: 2px double #bfbfbf; border-right: 2px double #bfbfbf" valign="bottom"><font face="Century Gothic" size="1">
                            <asp:Label ID="c613" runat="server"></asp:Label>
                        </font></td>

                    </tr>


                    <tr>


                        <td align="left" bgcolor="#FFFFFF" height="18" valign="bottom" colspan="5"><font color="#2F0DBF" face="Century Gothic" size="1">Ajuste por IVA devuelto por devolucion sector publico</font></td>


                        <td align="center" bgcolor="#B4C7E7" sdnum="1033;" sdval="614" style="border-top: 1px solid #ffffff; border-bottom: 1px solid #ffffff; border-left: 1px solid #ffffff; border-right: 1px solid #ffffff" valign="bottom"><font color="#2F0DBF" face="Century Gothic" size="1">614</font></td>


                        <td align="right" bgcolor="#FFFFFF" sdval="0" style="border-top: 2px double #bfbfbf; border-bottom: 2px double #bfbfbf; border-left: 2px double #bfbfbf; border-right: 2px double #bfbfbf" valign="bottom">
                            <asp:TextBox ID="c614" runat="server" AutoPostBack="True" OnTextChanged="c614_TextChanged" Width="100%" Style="text-align: right; font-family: Century Gothic; font-size: 10px"></asp:TextBox>
                        </td>

                    </tr>


                    <tr>


                        <td align="left" bgcolor="#FFFFFF" height="18" valign="bottom" colspan="5"><font color="#2F0DBF" face="Century Gothic" size="1">Saldo credito tributario proximo mes por adquisciones</font></td>


                        <td align="center" bgcolor="#B4C7E7" sdnum="1033;" sdval="615" style="border-top: 1px solid #ffffff; border-bottom: 1px solid #ffffff; border-left: 1px solid #ffffff; border-right: 1px solid #ffffff" valign="bottom"><font color="#2F0DBF" face="Century Gothic" size="1">615</font></td>


                        <td align="right" bgcolor="#FFFFFF" sdval="0" style="border-top: 2px double #bfbfbf; border-bottom: 2px double #bfbfbf; border-left: 2px double #bfbfbf; border-right: 2px double #bfbfbf" valign="bottom"><font face="Century Gothic" size="1">
                            <asp:Label ID="c615" runat="server"></asp:Label>
                        </font></td>
                    </tr>


                    <tr>


                        <td align="left" bgcolor="#FFFFFF" height="18" valign="bottom" colspan="5"><font color="#2F0DBF" face="Century Gothic" size="1">Saldo credito tributario proximo mes por retenciones</font></td>


                        <td align="center" bgcolor="#B4C7E7" sdnum="1033;" sdval="617" style="border-top: 1px solid #ffffff; border-bottom: 1px solid #ffffff; border-left: 1px solid #ffffff; border-right: 1px solid #ffffff" valign="bottom"><font color="#2F0DBF" face="Century Gothic" size="1">617</font></td>


                        <td align="right" bgcolor="#FFFFFF" sdval="1894.44" style="border-top: 2px double #bfbfbf; border-bottom: 2px double #bfbfbf; border-left: 2px double #bfbfbf; border-right: 2px double #bfbfbf" valign="bottom"><font face="Century Gothic" size="1">
                            <asp:Label ID="c617" runat="server"></asp:Label>
                        </font></td>
                    </tr>


                    <tr>


                        <td align="left" bgcolor="#FFFFFF" colspan="5" height="18" valign="bottom"><font color="#2F0DBF" face="Century Gothic" size="1">(-) Saldo credito tributario por compensacion IVA ventas efectuadas totalidad medio electronico</font></td>


                        <td align="center" bgcolor="#B4C7E7" sdnum="1033;" sdval="618" style="border-top: 1px solid #ffffff; border-bottom: 1px solid #ffffff; border-left: 1px solid #ffffff; border-right: 1px solid #ffffff" valign="bottom"><font color="#2F0DBF" face="Century Gothic" size="1">618</font></td>


                        <td align="right" bgcolor="#FFFFFF" sdval="0" style="border-top: 2px double #bfbfbf; border-bottom: 2px double #bfbfbf; border-left: 2px double #bfbfbf; border-right: 2px double #bfbfbf" valign="bottom">
                            <asp:TextBox ID="c618" runat="server" AutoPostBack="True" OnTextChanged="c618_TextChanged" Width="100%" Style="text-align: right; font-family: Century Gothic; font-size: 10px"></asp:TextBox>
                        </td>

                    </tr>


                    <tr>


                        <td align="left" bgcolor="#FFFFFF" colspan="5" height="18" valign="bottom"><font color="#2F0DBF" face="Century Gothic" size="1">(-) Saldo credito tributario por compensacion IVA ventas efectuadas zona Ley Solidaria</font></td>


                        <td align="center" bgcolor="#B4C7E7" sdnum="1033;" sdval="619" style="border-top: 1px solid #ffffff; border-bottom: 1px solid #ffffff; border-left: 1px solid #ffffff; border-right: 1px solid #ffffff" valign="bottom"><font color="#2F0DBF" face="Century Gothic" size="1">619</font></td>


                        <td align="right" bgcolor="#FFFFFF" sdval="0" style="border-top: 2px double #bfbfbf; border-bottom: 2px double #bfbfbf; border-left: 2px double #bfbfbf; border-right: 2px double #bfbfbf" valign="bottom">
                            <asp:TextBox ID="c619" runat="server" AutoPostBack="True" OnTextChanged="c619_TextChanged" Width="100%" Style="text-align: right; font-family: Century Gothic; font-size: 10px"></asp:TextBox>
                        </td>

                    </tr>


                    <tr>
                        <td align="left" bgcolor="#FFFFFF" colspan="5" height="18" valign="bottom"><font color="#2F0DBF" face="Century Gothic" size="1">IVA pagado y no compensado en la adquisición ocal o importación de bienes o servicios que se carga al gasto de impuesto a la renta</td>
                        <td align="center" bgcolor="#B4C7E7" sdnum="1033;" sdval="619" style="border-top: 1px solid #ffffff; border-bottom: 1px solid #ffffff; border-left: 1px solid #ffffff; border-right: 1px solid #ffffff" valign="bottom"><font color="#2F0DBF" face="Century Gothic" size="1">624</font></td>
                        <td align="right" bgcolor="#FFFFFF" sdval="0" style="border-top: 2px double #bfbfbf; border-bottom: 2px double #bfbfbf; border-left: 2px double #bfbfbf; border-right: 2px double #bfbfbf" valign="bottom"><font face="Century Gothic" size="1">
                            <asp:Label ID="c624" runat="server"></asp:Label>
                        </font></td>
                    </tr>
                  <%--  <tr>
                        <td align="left" bgcolor="#0070C0" height="18" valign="bottom"><b><font color="#FFFFFF" face="Century Gothic" size="1">IMPUESTO A LA SALIDA DE DIVISAS A EFECTOS DE DEVOLUCION A EXPORTADORES HABITUALES DE BIENES</font></b></td>
                        <td align="left" bgcolor="#0070C0" colspan="2" valign="bottom"><b><font color="#FFFFFF" face="Century Gothic" size="1">VALOR</font></b></td>
                        <td align="left" bgcolor="#0070C0" valign="bottom" colspan="2">&nbsp;</td>
                        <td align="left" bgcolor="#0070C0" colspan="2" valign="bottom"><b><font color="#FFFFFF" face="Century Gothic" size="1">ISD PAGADO
                                                                                                                                                                                                                                                                                                                                                                                                        
                        </font></b></td>

                    </tr>--%>
                      <tr>
                          <td align="left" bgcolor="#FFFFFF" colspan="5" height="18" valign="bottom">Prescripción de crédito tributario</td>
                          <td align="center" bgcolor="#B4C7E7" sdnum="1033;" sdval="619" style="border-top: 1px solid #ffffff; border-bottom: 1px solid #ffffff; border-left: 1px solid #ffffff; border-right: 1px solid #ffffff" valign="bottom">625</td>
                          <td align="right" bgcolor="#FFFFFF" sdval="0" style="border-top: 2px double #bfbfbf; border-bottom: 2px double #bfbfbf; border-left: 2px double #bfbfbf; border-right: 2px double #bfbfbf" valign="bottom"><font face="Century Gothic" size="1">
                              <asp:Label ID="c625" runat="server"></asp:Label>
                              </font></td>
                    </tr>
                      <tr>


                        <td align="left" bgcolor="#FFFFFF" height="18" valign="bottom" colspan="5"><font color="#2F0DBF" face="Century Gothic" size="1">SUBTOTAL A PAGAR</font></td>


                        <td align="center" bgcolor="#B4C7E7" sdnum="1033;" sdval="620" style="border-top: 1px solid #ffffff; border-bottom: 1px solid #ffffff; border-left: 1px solid #ffffff; border-right: 1px solid #ffffff" valign="bottom"><font color="#2F0DBF" face="Century Gothic" size="1">620</font></td>


                        <td align="right" bgcolor="#FFFFFF" sdval="0" style="border-top: 2px double #bfbfbf; border-bottom: 2px double #bfbfbf; border-left: 2px double #bfbfbf; border-right: 2px double #bfbfbf" valign="bottom"><font face="Century Gothic" size="1">
                            <asp:Label ID="c620" runat="server"></asp:Label>
                        </font></td>

                    </tr>


                    <tr>


                        <td align="left" bgcolor="#FFFFFF" colspan="5" height="18" valign="bottom"><font color="#2F0DBF" face="Century Gothic" size="1">Retenciones de IVA en ventas diferentes porcentajes (aplica para ejercicion posteriores al 2021)</td>


                        <td align="center" bgcolor="#B4C7E7" sdnum="1033;" sdval="620" style="border-top: 1px solid #ffffff; border-bottom: 1px solid #ffffff; border-left: 1px solid #ffffff; border-right: 1px solid #ffffff" valign="bottom"><font color="#2F0DBF" face="Century Gothic" size="1">621</font></td>


                        <td align="right" bgcolor="#FFFFFF" sdval="0" style="border-top: 2px double #bfbfbf; border-bottom: 2px double #bfbfbf; border-left: 2px double #bfbfbf; border-right: 2px double #bfbfbf" valign="bottom">
                            <asp:TextBox ID="c621" runat="server" AutoPostBack="True" OnTextChanged="c621_TextChanged" Width="100%" Style="text-align: right; font-family: Century Gothic; font-size: 10px"></asp:TextBox>
                        </td>

                    </tr>


                    <tr>


                        <td align="left"  bgcolor="#FFC000" colspan="5" height="18" valign="bottom"><font color="#2F0DBF" face="Century Gothic" size="1">TOTAL IMPUESTO A PAGAR POR PERCEPCIÓN Y RETENCIONES EFECTUADAS EN VENTAS</td>


                        <td align="center"  bgcolor="#FFC000" sdnum="1033;" sdval="620" style="border-top: 1px solid #ffffff; border-bottom: 1px solid #ffffff; border-left: 1px solid #ffffff; border-right: 1px solid #ffffff" valign="bottom"><font color="#2F0DBF" face="Century Gothic" size="1">699</font></td>


                        <td align="right"  bgcolor="#FFC000" sdval="0" style="border-top: 2px double #bfbfbf; border-bottom: 2px double #bfbfbf; border-left: 2px double #bfbfbf; border-right: 2px double #bfbfbf" valign="bottom"><font face="Century Gothic" size="1">
                            <asp:Label ID="c699" runat="server"></asp:Label>
                        </font></td>
                    </tr>
                    <tr>


                        <td align="left" bgcolor="#FFFFFF" class="auto-style6" height="18" valign="bottom"></td>


                        <td align="left" bgcolor="#FFFFFF" valign="bottom" colspan="2">
                            <asp:TextBox ID="c700" runat="server" AutoPostBack="True" Width="100%" Style="text-align: right; font-family: Century Gothic; font-size: 10px"></asp:TextBox>
                        </td>


                        <td align="left" bgcolor="#FFFFFF" valign="bottom" colspan="2"></td>


                        <td align="center" bgcolor="#B4C7E7" colspan="2" sdnum="1033;" sdval="890" style="border-top: 1px solid #ffffff; border-bottom: 1px solid #ffffff; border-left: 1px solid #ffffff; border-right: 1px solid #ffffff" valign="bottom"><font color="#2F0DBF" face="Century Gothic" size="1">PORCENTAJE</font></td>









                    </tr>


                    <tr>


                        <td align="left" bgcolor="#FFFFFF" colspan="5" height="18" valign="bottom"><font color="#2F0DBF" face="Century Gothic" size="1">Importaciones de materias primas, insumos y bienes de capital que sean incorporadas en procesos productivos de bienes que se exporten</span></td>


                        <td align="center" bgcolor="#B4C7E7" sdnum="1033;" sdval="890" style="border-top: 1px solid #ffffff; border-bottom: 1px solid #ffffff; border-left: 1px solid #ffffff; border-right: 1px solid #ffffff" valign="bottom"><font color="#2F0DBF" face="Century Gothic" size="1">701</font></td>


                        <td align="right" bgcolor="#FFFFFF" sdval="0" style="border-top: 2px double #bfbfbf; border-bottom: 2px double #bfbfbf; border-left: 2px double #bfbfbf; border-right: 2px double #bfbfbf" valign="bottom">
                            <asp:TextBox ID="c701" runat="server" AutoPostBack="True" Width="100%" Style="text-align: right; font-family: Century Gothic; font-size: 10px"></asp:TextBox>
                        </td>

                    </tr>


                    <tr>
                        <td align="left" bgcolor="#FFFFFF" colspan="5" height="18" valign="bottom"><font color="#2F0DBF" face="Century Gothic" size="1">Proporción del ingreso neto de divisas desde el exterior al Ecuador, respecto del total de las exportaciones netas de bienes</td>
                        <td align="center" bgcolor="#B4C7E7" sdnum="1033;" sdval="890" style="border-top: 1px solid #ffffff; border-bottom: 1px solid #ffffff; border-left: 1px solid #ffffff; border-right: 1px solid #ffffff" valign="bottom"><font color="#2F0DBF" face="Century Gothic" size="1">702</font></td>
                        <td align="right" bgcolor="#FFFFFF" style="border-top: 2px double #bfbfbf; border-bottom: 2px double #bfbfbf; border-left: 2px double #bfbfbf; border-right: 2px double #bfbfbf" valign="bottom">
                            <asp:TextBox ID="c702" runat="server" AutoPostBack="True" Width="100%" Style="text-align: right; font-family: Century Gothic; font-size: 10px"></asp:TextBox>
                        </td>
                    </tr>


                  
                    <tr>
                        <td align="left" bgcolor="#FFFFFF" height="18" valign="bottom" colspan="7">&nbsp;</td>
                    </tr>
                    <tr>


                        <td align="left" bgcolor="#FFFFFF" colspan="5" height="18" valign="bottom"><font color="#2F0DBF" face="Century Gothic" size="1">Retención del 10%</font></td>


                        <td align="center" bgcolor="#B4C7E7" sdnum="1033;" sdval="619" style="border-top: 1px solid #ffffff; border-bottom: 1px solid #ffffff; border-left: 1px solid #ffffff; border-right: 1px solid #ffffff" valign="bottom"><font color="#2F0DBF" face="Century Gothic" size="1">721</font></td>


                        <td align="right" bgcolor="#FFFFFF" sdval="0" style="border-top: 2px double #bfbfbf; border-bottom: 2px double #bfbfbf; border-left: 2px double #bfbfbf; border-right: 2px double #bfbfbf" valign="bottom">
                            <asp:TextBox ID="c721" runat="server" AutoPostBack="True" OnTextChanged="c721_TextChanged" Width="100%" Style="text-align: right; font-family: Century Gothic; font-size: 10px"></asp:TextBox>
                        </td>

                    </tr>
                    <tr>
                        <td align="left" bgcolor="#FFFFFF" colspan="5" height="18" valign="bottom"><font color="#2F0DBF" face="Century Gothic" size="1">Retención del 20%</font></td>
                        <td align="center" bgcolor="#B4C7E7" sdnum="1033;" sdval="619" style="border-top: 1px solid #ffffff; border-bottom: 1px solid #ffffff; border-left: 1px solid #ffffff; border-right: 1px solid #ffffff" valign="bottom"><font color="#2F0DBF" face="Century Gothic" size="1">723</font></td>
                        <td align="right" bgcolor="#FFFFFF" style="border-top: 2px double #bfbfbf; border-bottom: 2px double #bfbfbf; border-left: 2px double #bfbfbf; border-right: 2px double #bfbfbf" valign="bottom">
                            <asp:TextBox ID="c723" runat="server" AutoPostBack="True" OnTextChanged="c723_TextChanged" Width="100%" Style="text-align: right; font-family: Century Gothic; font-size: 10px"></asp:TextBox>
                        </td>
                    </tr>
                    <tr>
                        <td align="left" bgcolor="#FFFFFF" colspan="5" height="18" valign="bottom"><font color="#2F0DBF" face="Century Gothic" size="1">Retención del 30%</font></td>
                        <td align="center" bgcolor="#B4C7E7" sdnum="1033;" sdval="619" style="border-top: 1px solid #ffffff; border-bottom: 1px solid #ffffff; border-left: 1px solid #ffffff; border-right: 1px solid #ffffff" valign="bottom"><font color="#2F0DBF" face="Century Gothic" size="1">725</font></td>
                        <td align="right" bgcolor="#FFFFFF" style="border-top: 2px double #bfbfbf; border-bottom: 2px double #bfbfbf; border-left: 2px double #bfbfbf; border-right: 2px double #bfbfbf" valign="bottom">
                            <asp:TextBox ID="c725" runat="server" AutoPostBack="True" OnTextChanged="c725_TextChanged" Width="100%" Style="text-align: right; font-family: Century Gothic; font-size: 10px"></asp:TextBox>
                        </td>
                    </tr>
                    <tr>
                        <td align="left" bgcolor="#FFFFFF" colspan="5" height="18" valign="bottom"><font color="#2F0DBF" face="Century Gothic" size="1">Retención del 50%</font></td>
                        <td align="center" bgcolor="#B4C7E7" sdnum="1033;" sdval="619" style="border-top: 1px solid #ffffff; border-bottom: 1px solid #ffffff; border-left: 1px solid #ffffff; border-right: 1px solid #ffffff" valign="bottom"><font color="#2F0DBF" face="Century Gothic" size="1">727</font></td>
                        <td align="right" bgcolor="#FFFFFF" style="border-top: 2px double #bfbfbf; border-bottom: 2px double #bfbfbf; border-left: 2px double #bfbfbf; border-right: 2px double #bfbfbf" valign="bottom">
                            <asp:TextBox ID="c727" runat="server" AutoPostBack="True" OnTextChanged="c727_TextChanged" Width="100%" Style="text-align: right; font-family: Century Gothic; font-size: 10px"></asp:TextBox>
                        </td>
                    </tr>
                    <tr>
                        <td align="left" bgcolor="#FFFFFF" colspan="5" height="18" valign="bottom"><font color="#2F0DBF" face="Century Gothic" size="1">Retención del 70%</font></td>
                        <td align="center" bgcolor="#B4C7E7" sdnum="1033;" sdval="619" style="border-top: 1px solid #ffffff; border-bottom: 1px solid #ffffff; border-left: 1px solid #ffffff; border-right: 1px solid #ffffff" valign="bottom"><font color="#2F0DBF" face="Century Gothic" size="1">729</font></td>
                        <td align="right" bgcolor="#FFFFFF" style="border-top: 2px double #bfbfbf; border-bottom: 2px double #bfbfbf; border-left: 2px double #bfbfbf; border-right: 2px double #bfbfbf" valign="bottom">
                            <asp:TextBox ID="c729" runat="server" AutoPostBack="True" OnTextChanged="c729_TextChanged" Width="100%" Style="text-align: right; font-family: Century Gothic; font-size: 10px"></asp:TextBox>
                        </td>
                    </tr>
                    <tr>
                        <td align="left" bgcolor="#FFFFFF" colspan="5" height="18" valign="bottom"><font color="#2F0DBF" face="Century Gothic" size="1">Retención del 100%</font></td>
                        <td align="center" bgcolor="#B4C7E7" sdnum="1033;" sdval="619" style="border-top: 1px solid #ffffff; border-bottom: 1px solid #ffffff; border-left: 1px solid #ffffff; border-right: 1px solid #ffffff" valign="bottom"><font color="#2F0DBF" face="Century Gothic" size="1">731</font></td>
                        <td align="right" bgcolor="#FFFFFF" style="border-top: 2px double #bfbfbf; border-bottom: 2px double #bfbfbf; border-left: 2px double #bfbfbf; border-right: 2px double #bfbfbf" valign="bottom">
                            <asp:TextBox ID="c731" runat="server" AutoPostBack="True" Height="21px" Width="100%" Style="text-align: right; font-family: Century Gothic; font-size: 10px"></asp:TextBox>
                        </td>
                    </tr>
                    <tr>
                        <td align="left" bgcolor="#FFFFFF" colspan="5" height="18" valign="bottom"><font color="#2F0DBF" face="Century Gothic" size="1">TOTAL IMPUESTO RETENIDO</td>

                        <td align="center" bgcolor="#B4C7E7" sdnum="1033;" sdval="890" style="border-top: 1px solid #ffffff; border-bottom: 1px solid #ffffff; border-left: 1px solid #ffffff; border-right: 1px solid #ffffff" valign="bottom"><font color="#2F0DBF" face="Century Gothic" size="1">799</font></td>
                        <td align="right" bgcolor="#FFFFFF" style="border-top: 2px double #bfbfbf; border-bottom: 2px double #bfbfbf; border-left: 2px double #bfbfbf; border-right: 2px double #bfbfbf" valign="bottom"><font face="Century Gothic" size="1">
                            <asp:Label ID="c799" runat="server"></asp:Label>
                        </font></td>
                    </tr>
                    <tr>
                        <td align="left" bgcolor="#FFFFFF" colspan="5" height="18" valign="bottom"><font color="#2F0DBF" face="Century Gothic" size="1">Devolución provisional del IVA mediante compensación con retenciones efectuadas</td>

                        <td align="center" bgcolor="#B4C7E7" sdnum="1033;" sdval="890" style="border-top: 1px solid #ffffff; border-bottom: 1px solid #ffffff; border-left: 1px solid #ffffff; border-right: 1px solid #ffffff" valign="bottom"><font color="#2F0DBF" face="Century Gothic" size="1">800</font></td>
                        <td align="right" bgcolor="#FFFFFF" style="border-top: 2px double #bfbfbf; border-bottom: 2px double #bfbfbf; border-left: 2px double #bfbfbf; border-right: 2px double #bfbfbf" valign="bottom">
                            <asp:TextBox ID="c800" runat="server" AutoPostBack="True" Height="21px" Width="100%" Style="text-align: right; font-family: Century Gothic; font-size: 10px"></asp:TextBox>
                        </td>
                    </tr>
                    <tr>
                        <td align="left" bgcolor="#FFFFFF" colspan="5" height="18" valign="bottom"><font color="#2F0DBF" face="Century Gothic" size="1">Retenciones efectuadas y no pagadas sector público, univaersidades y escuelas politécnicas</td>
                        <td align="center" bgcolor="#B4C7E7" sdnum="1033;" sdval="890" style="border-top: 1px solid #ffffff; border-bottom: 1px solid #ffffff; border-left: 1px solid #ffffff; border-right: 1px solid #ffffff" valign="bottom"><font color="#2F0DBF" face="Century Gothic" size="1">802</font></td>
                        <td align="right" bgcolor="#FFFFFF" style="border-top: 2px double #bfbfbf; border-bottom: 2px double #bfbfbf; border-left: 2px double #bfbfbf; border-right: 2px double #bfbfbf" valign="bottom">
                            <asp:TextBox ID="c802" runat="server" AutoPostBack="True" Height="21px" OnTextChanged="c802_TextChanged" Width="100%" Style="text-align: right"></asp:TextBox>
                        </td>
                    </tr>
                    <tr>
                        <td align="left" bgcolor="#FFFFFF" colspan="5" height="18" valign="bottom"><font color="#2F0DBF" face="Century Gothic" size="1">TOTAL IMPUESTO RETENIDO</td>
                        <td align="center" bgcolor="#B4C7E7" sdnum="1033;" sdval="620" style="border-top: 1px solid #ffffff; border-bottom: 1px solid #ffffff; border-left: 1px solid #ffffff; border-right: 1px solid #ffffff" valign="bottom"><font color="#2F0DBF" face="Century Gothic" size="1">801</font></td>
                        <td align="right" bgcolor="#FFFFFF" style="border-top: 2px double #bfbfbf; border-bottom: 2px double #bfbfbf; border-left: 2px double #bfbfbf; border-right: 2px double #bfbfbf" valign="bottom"><font face="Century Gothic" size="1">
                            <asp:Label ID="c801" runat="server"></asp:Label>
                        </font></td>
                    </tr>
                    <tr>
                        <td align="left" bgcolor="#FFFFFF" colspan="5" height="18" valign="bottom"><font color="#2F0DBF" face="Century Gothic" size="1">TOTAL CONSOLIDADO DE IMPUESTO AL VALOR AGREGADO</td>
                        <td align="center" bgcolor="#B4C7E7" sdnum="1033;" sdval="620" style="border-top: 1px solid #ffffff; border-bottom: 1px solid #ffffff; border-left: 1px solid #ffffff; border-right: 1px solid #ffffff" valign="bottom"><font color="#2F0DBF" face="Century Gothic" size="1">859</font></td>
                        <td align="right" bgcolor="#FFFFFF" style="border-top: 2px double #bfbfbf; border-bottom: 2px double #bfbfbf; border-left: 2px double #bfbfbf; border-right: 2px double #bfbfbf" valign="bottom"><font face="Century Gothic" size="1">
                            <asp:Label ID="c859" runat="server"></asp:Label>
                        </font></td>
                    </tr>
                    <tr>
                        <td align="left" bgcolor="#FFFFFF" colspan="5" height="18" valign="bottom"><font color="#2F0DBF" face="Century Gothic" size="1">Pago previo</td>
                        <td align="center" bgcolor="#B4C7E7" sdnum="1033;" sdval="890" style="border-top: 1px solid #ffffff; border-bottom: 1px solid #ffffff; border-left: 1px solid #ffffff; border-right: 1px solid #ffffff" valign="bottom"><font color="#2F0DBF" face="Century Gothic" size="1">890</font></td>
                        <td align="right" bgcolor="#FFFFFF" style="border-top: 2px double #bfbfbf; border-bottom: 2px double #bfbfbf; border-left: 2px double #bfbfbf; border-right: 2px double #bfbfbf" valign="bottom"><font face="Century Gothic" size="1">
                            <asp:Label ID="c890" runat="server"></asp:Label>
                        </font></td>
                    </tr>
                    <tr>
                        <td align="left" bgcolor="#FFFFFF" colspan="5" height="18" valign="bottom"><font color="#2F0DBF" face="Century Gothic" size="1">Interes</td>
                        <td align="center" bgcolor="#B4C7E7" sdnum="1033;" sdval="897" style="border-top: 1px solid #ffffff; border-bottom: 1px solid #ffffff; border-left: 1px solid #ffffff; border-right: 1px solid #ffffff" valign="bottom"><font color="#2F0DBF" face="Century Gothic" size="1">897</font></td>
                        <td align="right" bgcolor="#FFFFFF" style="border-top: 2px double #bfbfbf; border-bottom: 2px double #bfbfbf; border-left: 2px double #bfbfbf; border-right: 2px double #bfbfbf" valign="bottom"><font face="Century Gothic" size="1">
                            <asp:Label ID="c897" runat="server"></asp:Label>
                        </font></td>
                    </tr>
                    <tr>
                        <td align="left" bgcolor="#FFFFFF" colspan="5" height="18" valign="bottom"><font color="#2F0DBF" face="Century Gothic" size="1">Impuesto</td>
                        <td align="center" bgcolor="#B4C7E7" sdnum="1033;" sdval="898" style="border-top: 1px solid #ffffff; border-bottom: 1px solid #ffffff; border-left: 1px solid #ffffff; border-right: 1px solid #ffffff" valign="bottom"><font color="#2F0DBF" face="Century Gothic" size="1">898</font></td>
                        <td align="right" bgcolor="#FFFFFF" style="border-top: 2px double #bfbfbf; border-bottom: 2px double #bfbfbf; border-left: 2px double #bfbfbf; border-right: 2px double #bfbfbf" valign="bottom"><font face="Century Gothic" size="1">
                            <asp:Label ID="c898" runat="server"></asp:Label>
                        </font></td>
                    </tr>
                    <tr>
                        <td align="left" bgcolor="#FFFFFF" colspan="5" height="18" valign="bottom"><font color="#2F0DBF" face="Century Gothic" size="1">Multa</td>
                        <td align="center" bgcolor="#B4C7E7" sdnum="1033;" sdval="899" style="border-top: 1px solid #ffffff; border-bottom: 1px solid #ffffff; border-left: 1px solid #ffffff; border-right: 1px solid #ffffff" valign="bottom"><font color="#2F0DBF" face="Century Gothic" size="1">899</font></td>
                        <td align="right" bgcolor="#FFFFFF" style="border-top: 2px double #bfbfbf; border-bottom: 2px double #bfbfbf; border-left: 2px double #bfbfbf; border-right: 2px double #bfbfbf" valign="bottom"><font face="Century Gothic" size="1">
                            <asp:Label ID="c899" runat="server"></asp:Label>
                        </font></td>
                    </tr>
                    <tr>
                        <td align="left" bgcolor="#FFFFFF" colspan="5" height="18" valign="bottom"><font color="#2F0DBF" face="Century Gothic" size="1">Impuesto a pagar</td>
                        <td align="center" bgcolor="#B4C7E7" sdnum="1033;" sdval="902" style="border-top: 1px solid #ffffff; border-bottom: 1px solid #ffffff; border-left: 1px solid #ffffff; border-right: 1px solid #ffffff" valign="bottom"><font color="#2F0DBF" face="Century Gothic" size="1">902</font></td>
                        <td align="right" bgcolor="#FFFFFF" style="border-top: 2px double #bfbfbf; border-bottom: 2px double #bfbfbf; border-left: 2px double #bfbfbf; border-right: 2px double #bfbfbf" valign="bottom"><font face="Century Gothic" size="1">
                            <asp:Label ID="c902" runat="server"></asp:Label>
                        </font></td>
                    </tr>
                    <tr>
                        <td align="left" bgcolor="#FFFFFF" colspan="5" height="18" valign="bottom"><font color="#2F0DBF" face="Century Gothic" size="1">Interes</td>
                        <td align="center" bgcolor="#B4C7E7" sdnum="1033;" sdval="903" style="border-top: 1px solid #ffffff; border-bottom: 1px solid #ffffff; border-left: 1px solid #ffffff; border-right: 1px solid #ffffff" valign="bottom"><font color="#2F0DBF" face="Century Gothic" size="1">903</font></td>
                        <td align="right" bgcolor="#FFFFFF" style="border-top: 2px double #bfbfbf; border-bottom: 2px double #bfbfbf; border-left: 2px double #bfbfbf; border-right: 2px double #bfbfbf" valign="bottom">
                            <asp:TextBox ID="c903" runat="server" AutoPostBack="True" OnTextChanged="c903_TextChanged" Width="100%" Style="text-align: right; font-family: Century Gothic; font-size: 10px"></asp:TextBox>
                        </td>
                    </tr>
                    <tr>
                        <td align="left" bgcolor="#FFFFFF" colspan="5" height="18" valign="bottom"><font color="#2F0DBF" face="Century Gothic" size="1">Multa</td>
                        <td align="center" bgcolor="#B4C7E7" sdnum="1033;" sdval="904" style="border-top: 1px solid #ffffff; border-bottom: 1px solid #ffffff; border-left: 1px solid #ffffff; border-right: 1px solid #ffffff" valign="bottom"><font color="#2F0DBF" face="Century Gothic" size="1">904</font></td>
                        <td align="right" bgcolor="#FFFFFF" style="border-top: 2px double #bfbfbf; border-bottom: 2px double #bfbfbf; border-left: 2px double #bfbfbf; border-right: 2px double #bfbfbf" valign="bottom">
                            <asp:TextBox ID="c904" runat="server" AutoPostBack="True" OnTextChanged="c904_TextChanged" Width="100%" Style="text-align: right; font-family: Century Gothic; font-size: 10px"></asp:TextBox>
                        </td>
                    </tr>
                    <tr>
                        <td align="left" bgcolor="#FFFFFF" colspan="5" valign="bottom" class="auto-style3"><font color="#2F0DBF" face="Century Gothic" size="1">TOTAL</td>
                        <td align="center" bgcolor="#B4C7E7" sdnum="1033;" sdval="905" style="border-top: 1px solid #ffffff; border-bottom: 1px solid #ffffff; border-left: 1px solid #ffffff; border-right: 1px solid #ffffff" valign="bottom" class="auto-style3"><font color="#2F0DBF" face="Century Gothic" size="1">905</font></td>
                        <td align="right" bgcolor="#FFFFFF" style="border-top: 2px double #bfbfbf; border-bottom: 2px double #bfbfbf; border-left: 2px double #bfbfbf; border-right: 2px double #bfbfbf" valign="bottom" class="auto-style3"><font face="Century Gothic" size="1">
                            <asp:Label ID="c905" runat="server"></asp:Label>
                        </font></td>
                    </tr>

                </table>
                <table style="width: 100%">
                    <tr>
                        <td style="background-color: #143a52; height: 50px">
                            <h3 style="color: white"></h3>
                        </td>
                    </tr>
                </table>
            </telerik:RadAjaxPanel>
        </form>
    </div>
</body>
</html>
