<%@ Page Language="C#" AutoEventWireup="true" CodeBehind="gtReporteIva.aspx.cs" Inherits="AspxMvc.GestionTributaria.gtReporteIva" %>


<!DOCTYPE html>

<html xmlns="http://www.w3.org/1999/xhtml">
<head runat="server">
<meta http-equiv="Content-Type" content="text/html; charset=utf-8"/>
    <title>Resumen de IVA | Declaración de IVA</title>
    <script type="text/javascript" src="https://cdnjs.cloudflare.com/ajax/libs/pdf.js/2.2.2/pdf.js"></script>
    <script type="text/javascript" src="https://cdnjs.cloudflare.com/ajax/libs/pdf.js/2.2.2/pdf.worker.js"></script>
    <style type="text/css">
        .auto-style2 {
            height: 26px;
        }
        .auto-style3 {
            color: white;
        }
    select {
    background: #fff !important;
  }
  button,
select {
  text-transform: none;
}

*, *:before, *:after {
  -moz-box-sizing: border-box; -webkit-box-sizing: border-box; box-sizing: border-box;
 }


* {
  -webkit-box-sizing: border-box;
     -moz-box-sizing: border-box;
          box-sizing: border-box;
}
  * {
    color: #000 !important;
    text-shadow: none !important;
    background: transparent !important;
    box-shadow: none !important;
  }
    </style>
    <link rel="stylesheet" href="../Content/flujo-analisis.css?v=20260820" />
    <script>(function(){try{var t=localStorage.getItem('crm-theme');if(t!=='dark'&&t!=='light'&&window.top&&window.top!==window){try{t=window.top.document.documentElement.getAttribute('data-theme');}catch(e){}}t=(t==='dark')?'dark':'light';document.documentElement.setAttribute('data-theme',t);document.documentElement.style.colorScheme=t;}catch(e){document.documentElement.setAttribute('data-theme','light');}})();</script>
    <link rel="stylesheet" href="../Content/crm-dark-theme.css?v=20261127-dark-v4" />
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
          <script type="text/javascript">
              window.pdfjsLib.GlobalWorkerOptions.workerSrc = 'https://cdnjs.cloudflare.com/ajax/libs/pdf.js/2.2.2/pdf.worker.js';
          </script>
         <table style="width:100%;text-align:center;margin:0 auto">
                        <tr>
                            <td style="background-color: #143a52; height: 50px;">
                                <h3 class="auto-style3">Resumen de IVA</h3>
                            </td>
                        </tr>
                    </table>
        <table style="width:60%;margin:0 auto">

           
            <tr>
                <td>Mes:</td>
                <td>
                    <telerik:RadDatePicker ID="txtDesde" runat="server" Visible="False">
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
                            <asp:DropDownList ID="ddlMesInicio" runat="server" AutoPostBack="True" OnSelectedIndexChanged="ddlMesInicio_SelectedIndexChanged" Enabled="False">
                            </asp:DropDownList>
                    <telerik:RadDatePicker ID="txtHasta" runat="server" Visible="False">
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
                <td>Cliente:</td>
                <td>
                <asp:Label ID="lblNombre" runat="server"></asp:Label>
                            <asp:Label ID="lblIdMovimiento" runat="server" Visible="False"></asp:Label>
                            <asp:Label ID="lblTipo" runat="server" Visible="False"></asp:Label>
                            <asp:Label ID="lblMes" runat="server" Visible="False"></asp:Label>
                            <asp:Label ID="lblIdCliente" runat="server" Visible="False"></asp:Label>
                </td>
            </tr>

           
            <tr>
                <td>Año:</td>
                <td>
                            <asp:TextBox ID="txtAnioInicio" runat="server" CssClass="controlPersonalizado" Width="50px" Enabled="False"></asp:TextBox>
                </td>
                <td>Email:</td>
                <td>
                            <asp:TextBox ID="txtEmail" runat="server" Width="300px"></asp:TextBox>
                <asp:Label ID="lblUrl" runat="server" Visible="False"></asp:Label>
                </td>
            </tr>
            <tr>
                <td class="auto-style2" colspan="4" style="text-align:center">
        <asp:Button ID="brnReporte" runat="server" Text="Ver reporte" OnClick="btnReporte_Click" Visible="False" />
        <asp:Button ID="brnEmail" runat="server" Text="Enviar Email al CLiente" OnClick="brnEmail_Click" />
                    <asp:ImageButton ID="ImageButton1" runat="server" CausesValidation="False" Height="20px" ImageUrl="~/imagenes/logoExcel.png" OnClick="ImageButton1_Click" Width="20px" Visible="False" />
                </td>
            </tr>
            <tr>
             <td colspan="4" style="text-align: center">
                  <telerik:RadPdfViewer ID="RadPdfViewer1" runat="server" Height="550px" Width="100%" >
           
        </telerik:RadPdfViewer>    
                 </td>
                </tr>
            </table>
       
    </form>
</body>
</html>
