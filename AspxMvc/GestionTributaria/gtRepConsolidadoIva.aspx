<%@ Page Language="C#" AutoEventWireup="true" CodeBehind="gtRepConsolidadoIva.aspx.cs" Inherits="AspxMvc.gtRepConsolidadoIva" %>

<!DOCTYPE html>

<html xmlns="http://www.w3.org/1999/xhtml">
<head runat="server">
<meta http-equiv="Content-Type" content="text/html; charset=utf-8"/>
    <title>Consolidado mensual | Declaración de IVA</title>
      <link href='http://fonts.googleapis.com/css?family=Open+Sans:300italic,400italic,600italic,700italic,800italic,400,300,600,700,800' rel='stylesheet' type='text/css' />

    <link rel="stylesheet" href="../css/bootstrap.css" />
    <link rel="stylesheet" href="../css/font-awesome.css" />
    <link rel="stylesheet" href="../css/templatemo_style.css" />
    <link rel="stylesheet" href="../css/templatemo_misc.css" />
    <link rel="stylesheet" href="../css/flexslider.css" />
    <link rel="stylesheet" href="../css/testimonails-slider.css" />
    <style>
          table {
            width: 100%;
            border-collapse: collapse;
        }

        th, td {
            border: 1px solid silver;
            padding: 2px;
        }

        th {
            background-color: #E2EAF4;
            color: #4B6D80;
        }

        </style>
    <script src="../js/vendor/modernizr-2.6.1-respond-1.1.0.min.js"></script>
    <link rel="stylesheet" href="../Content/flujo-analisis.css?v=20260820" />
    <script>(function(){try{var t=localStorage.getItem('crm-theme');if(t!=='dark'&&t!=='light'&&window.top&&window.top!==window){try{t=window.top.document.documentElement.getAttribute('data-theme');}catch(e){}}t=(t==='dark')?'dark':'light';document.documentElement.setAttribute('data-theme',t);document.documentElement.style.colorScheme=t;}catch(e){document.documentElement.setAttribute('data-theme','light');}})();</script>
    <link rel="stylesheet" href="../Content/crm-dark-theme.css?v=20261119-darkfix" />
    <script src="../Scripts/crm-theme.js?v=20261118-v2"></script>
</head>
<body class="flow-report-page flow-report-content">
    <form id="form1" runat="server">
        <telerik:RadScriptManager ID="RadScriptManager1" runat="server">
            <Scripts>
                <asp:ScriptReference Assembly="Telerik.Web.UI" Name="Telerik.Web.UI.Common.Core.js" />
                <asp:ScriptReference Assembly="Telerik.Web.UI" Name="Telerik.Web.UI.Common.jQuery.js" />
                <asp:ScriptReference Assembly="Telerik.Web.UI" Name="Telerik.Web.UI.Common.jQueryInclude.js" />
            </Scripts>
        </telerik:RadScriptManager>         
        <div>
              <table style="width: 98%; margin: 0 auto;">
                    <tr>
                        <td colspan="5" style="background-color: #4B6D80; color: white; text-align: center; height: 40px"><strong>Consolidado mensual de ventas y compras
                         
                        </strong></td>
                        </tr>
                  </table>
            <table border="0" cellspacing="0" style="margin: 0 auto; width: 90%">
                <tr>
                    <td>
                        <asp:Label ID="lblIdMovimiento" runat="server"></asp:Label>
                        <asp:Label ID="lblIdCli" runat="server"></asp:Label>
                    </td>
                    <th>
                        Enero
                    </th>
                    <th>
                        Febrero
                    </th>
                    <th>
                        Marzo
                    </th>
                    <th>
                        Abril
                    </th>
                    <th>
                        Mayo
                    </th>
                    <th>
                        Junio
                    </th>
                    <th>
                        Julio
                    </th>
                    <th>
                        Agosto
                    </th>
                    <th>
                        Septiembre
                    </th>
                    <th>
                        Octubre
                    </th>
                    <th>
                        Noviembre
                    </th>
                    <th>
                        Diciembre
                    </th>
                   
                    <th>
                        Total</th>
                   
                </tr>
                <tr>
                    <th>Crédito tributario Inicial</th>
                    <td>
                        <asp:Label ID="lblCredTrib" runat="server"></asp:Label>
                    </td>
                    <td>
                        <asp:Label ID="lblCredTrib0" runat="server"></asp:Label>
                    </td>
                    <td>
                        <asp:Label ID="lblCredTrib1" runat="server"></asp:Label>
                    </td>
                    <td>
                        <asp:Label ID="lblCredTrib2" runat="server"></asp:Label>
                    </td>
                    <td>
                        <asp:Label ID="lblCredTrib3" runat="server"></asp:Label>
                    </td>
                    <td>
                        <asp:Label ID="lblCredTrib4" runat="server"></asp:Label>
                    </td>
                    <td>
                        <asp:Label ID="lblCredTrib5" runat="server"></asp:Label>
                    </td>
                    <td>
                        <asp:Label ID="lblCredTrib6" runat="server"></asp:Label>
                    </td>
                    <td>
                        <asp:Label ID="lblCredTrib7" runat="server"></asp:Label>
                    </td>
                    <td>
                        <asp:Label ID="lblCredTrib8" runat="server"></asp:Label>
                    </td>
                    <td>
                        <asp:Label ID="lblCredTrib9" runat="server"></asp:Label>
                    </td>
                    <td>
                        <asp:Label ID="lblCredTrib10" runat="server"></asp:Label>
                    </td>
                    
                    <td>
                        <asp:Label ID="lblCredTrib11" runat="server"></asp:Label>
                    </td>
                    
                </tr>
                <tr>
                    <th>Devoliciones de IVA</th>
                    <td>
                        <asp:Label ID="lblDevIVA" runat="server"></asp:Label>
                    </td>
                    <td>
                        <asp:Label ID="lblDevIVA0" runat="server"></asp:Label>
                    </td>
                    <td>
                        <asp:Label ID="lblDevIVA1" runat="server"></asp:Label>
                    </td>
                    <td>
                        <asp:Label ID="lblDevIVA2" runat="server"></asp:Label>
                    </td>
                    <td>
                        <asp:Label ID="lblDevIVA3" runat="server"></asp:Label>
                    </td>
                    <td>
                        <asp:Label ID="lblDevIVA4" runat="server"></asp:Label>
                    </td>
                    <td>
                        <asp:Label ID="lblDevIVA5" runat="server"></asp:Label>
                    </td>
                    <td>
                        <asp:Label ID="lblDevIVA6" runat="server"></asp:Label>
                    </td>
                    <td>
                        <asp:Label ID="lblDevIVA7" runat="server"></asp:Label>
                    </td>
                    <td>
                        <asp:Label ID="lblDevIVA8" runat="server"></asp:Label>
                    </td>
                    <td>
                        <asp:Label ID="lblDevIVA9" runat="server"></asp:Label>
                    </td>
                    <td>
                        <asp:Label ID="lblDevIVA10" runat="server"></asp:Label>
                    </td>
                    
                    <td>
                        <asp:Label ID="lblDevIVA11" runat="server"></asp:Label>
                    </td>
                    
                </tr>
                <tr>
                    <th>Ventas</th>
                    <td>
                        <asp:Label ID="lblVentas" runat="server"></asp:Label>
                    </td>
                    <td>
                        <asp:Label ID="lblVentas0" runat="server"></asp:Label>
                    </td>
                    <td>
                        <asp:Label ID="lblVentas1" runat="server"></asp:Label>
                    </td>
                    <td>
                        <asp:Label ID="lblVentas2" runat="server"></asp:Label>
                    </td>
                    <td>
                        <asp:Label ID="lblVentas3" runat="server"></asp:Label>
                    </td>
                    <td>
                        <asp:Label ID="lblVentas4" runat="server"></asp:Label>
                    </td>
                    <td>
                        <asp:Label ID="lblVentas5" runat="server"></asp:Label>
                    </td>
                    <td>
                        <asp:Label ID="lblVentas6" runat="server"></asp:Label>
                    </td>
                    <td>
                        <asp:Label ID="lblVentas7" runat="server"></asp:Label>
                    </td>
                    <td>
                        <asp:Label ID="lblVentas8" runat="server"></asp:Label>
                    </td>
                    <td>
                        <asp:Label ID="lblVentas9" runat="server"></asp:Label>
                    </td>
                    <td>
                        <asp:Label ID="lblVentas10" runat="server"></asp:Label>
                    </td>
                    
                    <td>
                        <asp:Label ID="lblVentas11" runat="server"></asp:Label>
                    </td>
                    
                </tr>
                <tr>
                    <th>Compras</th>
                    <td>
                        <asp:Label ID="lblCompras" runat="server"></asp:Label>
                    </td>
                    <td>
                        <asp:Label ID="lblCompras0" runat="server"></asp:Label>
                    </td>
                    <td>
                        <asp:Label ID="lblCompras1" runat="server"></asp:Label>
                    </td>
                    <td>
                        <asp:Label ID="lblCompras2" runat="server"></asp:Label>
                    </td>
                    <td>
                        <asp:Label ID="lblCompras3" runat="server"></asp:Label>
                    </td>
                    <td>
                        <asp:Label ID="lblCompras4" runat="server"></asp:Label>
                    </td>
                    <td>
                        <asp:Label ID="lblCompras5" runat="server"></asp:Label>
                    </td>
                    <td>
                        <asp:Label ID="lblCompras6" runat="server"></asp:Label>
                    </td>
                    <td>
                        <asp:Label ID="lblCompras7" runat="server"></asp:Label>
                    </td>
                    <td>
                        <asp:Label ID="lblCompras8" runat="server"></asp:Label>
                    </td>
                    <td>
                        <asp:Label ID="lblCompras9" runat="server"></asp:Label>
                    </td>
                    <td>
                        <asp:Label ID="lblCompras10" runat="server"></asp:Label>
                    </td>
                    
                    <td>
                        <asp:Label ID="lblCompras11" runat="server"></asp:Label>
                    </td>
                    
                </tr>
                <tr>
                    <th>Impuesto Causado</th>
                    <td>
                        <asp:Label ID="lblImpCausado" runat="server"></asp:Label>
                    </td>
                    <td>
                        <asp:Label ID="lblImpCausado0" runat="server"></asp:Label>
                    </td>
                    <td>
                        <asp:Label ID="lblImpCausado1" runat="server"></asp:Label>
                    </td>
                    <td>
                        <asp:Label ID="lblImpCausado2" runat="server"></asp:Label>
                    </td>
                    <td>
                        <asp:Label ID="lblImpCausado3" runat="server"></asp:Label>
                    </td>
                    <td>
                        <asp:Label ID="lblImpCausado4" runat="server"></asp:Label>
                    </td>
                    <td>
                        <asp:Label ID="lblImpCausado5" runat="server"></asp:Label>
                    </td>
                    <td>
                        <asp:Label ID="lblImpCausado6" runat="server"></asp:Label>
                    </td>
                    <td>
                        <asp:Label ID="lblImpCausado7" runat="server"></asp:Label>
                    </td>
                    <td>
                        <asp:Label ID="lblImpCausado8" runat="server"></asp:Label>
                    </td>
                    <td>
                        <asp:Label ID="lblImpCausado9" runat="server"></asp:Label>
                    </td>
                    <td>
                        <asp:Label ID="lblImpCausado10" runat="server"></asp:Label>
                    </td>
                    
                    <td>
                        <asp:Label ID="lblImpCausado11" runat="server"></asp:Label>
                    </td>
                    
                </tr>
                <tr>
                    <th>Retenciones IVA</th>
                    <td>
                        <asp:Label ID="lblRetencionesIVA" runat="server"></asp:Label>
                    </td>
                    <td>
                        <asp:Label ID="lblRetencionesIVA0" runat="server"></asp:Label>
                    </td>
                    <td>
                        <asp:Label ID="lblRetencionesIVA1" runat="server"></asp:Label>
                    </td>
                    <td>
                        <asp:Label ID="lblRetencionesIVA2" runat="server"></asp:Label>
                    </td>
                    <td>
                        <asp:Label ID="lblRetencionesIVA3" runat="server"></asp:Label>
                    </td>
                    <td>
                        <asp:Label ID="lblRetencionesIVA4" runat="server"></asp:Label>
                    </td>
                    <td>
                        <asp:Label ID="lblRetencionesIVA5" runat="server"></asp:Label>
                    </td>
                    <td>
                        <asp:Label ID="lblRetencionesIVA6" runat="server"></asp:Label>
                    </td>
                    <td>
                        <asp:Label ID="lblRetencionesIVA7" runat="server"></asp:Label>
                    </td>
                    <td>
                        <asp:Label ID="lblRetencionesIVA8" runat="server"></asp:Label>
                    </td>
                    <td>
                        <asp:Label ID="lblRetencionesIVA9" runat="server"></asp:Label>
                    </td>
                    <td>
                        <asp:Label ID="lblRetencionesIVA10" runat="server"></asp:Label>
                    </td>
                    
                    <td>
                        <asp:Label ID="lblRetencionesIVA11" runat="server"></asp:Label>
                    </td>
                    
                </tr>
                <tr>
                    <th>Crédito tributario mes</th>
                    <td>
                        <asp:Label ID="lblCreditoTributarioMes" runat="server"></asp:Label>
                    </td>
                    <td>
                        <asp:Label ID="lblCreditoTributarioMes0" runat="server"></asp:Label>
                    </td>
                    <td>
                        <asp:Label ID="lblCreditoTributarioMes1" runat="server"></asp:Label>
                    </td>
                    <td>
                        <asp:Label ID="lblCreditoTributarioMes2" runat="server"></asp:Label>
                    </td>
                    <td>
                        <asp:Label ID="lblCreditoTributarioMes3" runat="server"></asp:Label>
                    </td>
                    <td>
                        <asp:Label ID="lblCreditoTributarioMes4" runat="server"></asp:Label>
                    </td>
                    <td>
                        <asp:Label ID="lblCreditoTributarioMes5" runat="server"></asp:Label>
                    </td>
                    <td>
                        <asp:Label ID="lblCreditoTributarioMes6" runat="server"></asp:Label>
                    </td>
                    <td>
                        <asp:Label ID="lblCreditoTributarioMes7" runat="server"></asp:Label>
                    </td>
                    <td>
                        <asp:Label ID="lblCreditoTributarioMes8" runat="server"></asp:Label>
                    </td>
                    <td>
                        <asp:Label ID="lblCreditoTributarioMes9" runat="server"></asp:Label>
                    </td>
                    <td>
                        <asp:Label ID="lblCreditoTributarioMes10" runat="server"></asp:Label>
                    </td>
                    
                    <td>
                        <asp:Label ID="lblCreditoTributarioMes11" runat="server"></asp:Label>
                    </td>
                    
                </tr>
                <tr>
                    <th>Impuesto a pagar del mes</th>
                    <td>
                        <asp:Label ID="lblImpPagarMes" runat="server"></asp:Label>
                    </td>
                    <td>
                        <asp:Label ID="lblImpPagarMes0" runat="server"></asp:Label>
                    </td>
                    <td>
                        <asp:Label ID="lblImpPagarMes1" runat="server"></asp:Label>
                    </td>
                    <td>
                        <asp:Label ID="lblImpPagarMes2" runat="server"></asp:Label>
                    </td>
                    <td>
                        <asp:Label ID="lblImpPagarMes3" runat="server"></asp:Label>
                    </td>
                    <td>
                        <asp:Label ID="lblImpPagarMes4" runat="server"></asp:Label>
                    </td>
                    <td>
                        <asp:Label ID="lblImpPagarMes5" runat="server"></asp:Label>
                    </td>
                    <td>
                        <asp:Label ID="lblImpPagarMes6" runat="server"></asp:Label>
                    </td>
                    <td>
                        <asp:Label ID="lblImpPagarMes7" runat="server"></asp:Label>
                    </td>
                    <td>
                        <asp:Label ID="lblImpPagarMes8" runat="server"></asp:Label>
                    </td>
                    <td>
                        <asp:Label ID="lblImpPagarMes9" runat="server"></asp:Label>
                    </td>
                    <td>
                        <asp:Label ID="lblImpPagarMes10" runat="server"></asp:Label>
                    </td>
                    
                    <td>
                        <asp:Label ID="lblImpPagarMes11" runat="server"></asp:Label>
                    </td>
                    
                </tr>
            </table>
             <table style="width: 98%; margin: 0 auto;">
                    <tr>
                        <td colspan="5" style="background-color: #4B6D80; color: white; text-align: center; height: 40px"><strong>RESUMEN CONSOLIDADO DE VENTAS Y COMPRAS SEMESTRAL
                         
                        </strong></td>
                        </tr>
                  </table>
            <table border="0" cellspacing="0" style="margin: 0 auto; width: 90%">
                <tr>
                    <td>
                        &nbsp;</td>
                    <th>
                        1er Semestre </th>
                    <th>
                        2do Semestre
                    </th>
                    <th>
                        Total
                    </th>
                   
                </tr>
                <tr>
                    <th>Crédito tributario Inicial</th>
                    <td>
                        <asp:Label ID="lblCredTrib12" runat="server"></asp:Label>
                    </td>
                    <td>
                        <asp:Label ID="lblCredTrib13" runat="server"></asp:Label>
                    </td>
                    <td>
                        <asp:Label ID="lblCredTrib14" runat="server"></asp:Label>
                    </td>
                    
                </tr>
                <tr>
                    <th>Devoliciones de IVA</th>
                    <td>
                        <asp:Label ID="lblDevIVA12" runat="server"></asp:Label>
                    </td>
                    <td>
                        <asp:Label ID="lblDevIVA13" runat="server"></asp:Label>
                    </td>
                    <td>
                        <asp:Label ID="lblDevIVA14" runat="server"></asp:Label>
                    </td>
                    
                </tr>
                <tr>
                    <th>Ventas</th>
                    <td>
                        <asp:Label ID="lblVentas12" runat="server"></asp:Label>
                    </td>
                    <td>
                        <asp:Label ID="lblVentas13" runat="server"></asp:Label>
                    </td>
                    <td>
                        <asp:Label ID="lblVentas14" runat="server"></asp:Label>
                    </td>
                    
                </tr>
                <tr>
                    <th>Compras</th>
                    <td>
                        <asp:Label ID="lblCompras12" runat="server"></asp:Label>
                    </td>
                    <td>
                        <asp:Label ID="lblCompras13" runat="server"></asp:Label>
                    </td>
                    <td>
                        <asp:Label ID="lblCompras14" runat="server"></asp:Label>
                    </td>
                    
                </tr>
                <tr>
                    <th>Impuesto Causado</th>
                    <td>
                        <asp:Label ID="lblImpCausado12" runat="server"></asp:Label>
                    </td>
                    <td>
                        <asp:Label ID="lblImpCausado13" runat="server"></asp:Label>
                    </td>
                    <td>
                        <asp:Label ID="lblImpCausado14" runat="server"></asp:Label>
                    </td>
                    
                </tr>
                <tr>
                    <th>Retenciones IVA</th>
                    <td>
                        <asp:Label ID="lblRetencionesIVA12" runat="server"></asp:Label>
                    </td>
                    <td>
                        <asp:Label ID="lblRetencionesIVA13" runat="server"></asp:Label>
                    </td>
                    <td>
                        <asp:Label ID="lblRetencionesIVA14" runat="server"></asp:Label>
                    </td>
                    
                </tr>
                <tr>
                    <th>Crédito tributario mes</th>
                    <td>
                        <asp:Label ID="lblCreditoTributarioMes12" runat="server"></asp:Label>
                    </td>
                    <td>
                        <asp:Label ID="lblCreditoTributarioMes13" runat="server"></asp:Label>
                    </td>
                    <td>
                        <asp:Label ID="lblCreditoTributarioMes14" runat="server"></asp:Label>
                    </td>
                    
                </tr>
                <tr>
                    <th>Impuesto a pagar del mes</th>
                    <td>
                        <asp:Label ID="lblImpPagarMes12" runat="server"></asp:Label>
                    </td>
                    <td>
                        <asp:Label ID="lblImpPagarMes13" runat="server"></asp:Label>
                    </td>
                    <td>
                        <asp:Label ID="lblImpPagarMes14" runat="server"></asp:Label>
                    </td>
                    
                </tr>
            </table>
        </div>
    </form>
</body>
</html>
