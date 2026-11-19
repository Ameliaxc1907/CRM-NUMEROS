<%@ Page Language="C#" AutoEventWireup="true" CodeBehind="ReporteIngresosRetencionesGastos.aspx.cs" Inherits="AspxMvc.GestionTributaria.ReporteIngresosRetencionesGastos" %>
<%@ Register Assembly="Telerik.Web.UI" Namespace="Telerik.Web.UI" TagPrefix="telerik" %>

<!DOCTYPE html>
<html xmlns="http://www.w3.org/1999/xhtml">
<head runat="server">
    <meta charset="utf-8" />
    <title>Reporte de Ingresos, Retenciones y Gastos</title>
    <style>
        body { font-family: 'Segoe UI', Tahoma, Geneva, Verdana, sans-serif; background-color: #f8fafc; padding: 20px; color: #1e293b; }
        .header-title { font-size: 1.5em; font-weight: bold; color: #1e3a8a; margin-bottom: 20px; text-transform: uppercase; }
        .badge { background-color: #e0f2fe; color: #0369a1; padding: 4px 10px; border-radius: 20px; font-size: 0.8em; margin-bottom: 20px; display: inline-block; }
        
        .info-panel { display: flex; gap: 10px; margin-bottom: 30px; }
        .info-box { border: 1px solid #cbd5e1; border-radius: 4px; padding: 10px; flex: 1; background-color: white; }
        .info-label { font-size: 0.8em; color: #64748b; font-weight: bold; margin-bottom: 5px; text-transform: uppercase; }
        .info-value { font-size: 1em; font-weight: bold; color: #0f172a; }
        
        .section-title { font-size: 1.3em; font-weight: bold; color: #0f172a; margin-bottom: 10px; margin-top: 30px; text-transform: uppercase; border-bottom: 2px solid #cbd5e1; padding-bottom: 5px; }
        
        .grid-container { background-color: white; border: 1px solid #cbd5e1; border-radius: 4px; padding: 10px; margin-bottom: 10px; overflow-x: auto; }
        .RadGrid_Bootstrap .rgHeader { background-color: #e0f2fe !important; color: #0369a1 !important; font-weight: bold !important; font-size: 0.75em !important; text-align: center !important; }
        .empty-message { text-align: center; color: #94a3b8; padding: 20px; font-style: italic; }
        
        .total-records { background-color: #e0f2fe; color: #0369a1; padding: 10px; border-radius: 4px; font-weight: bold; font-size: 0.9em; margin-bottom: 20px; }
        
        .footer-buttons { display: flex; justify-content: flex-end; gap: 10px; margin-top: 30px; background-color: #e0f2fe; padding: 15px; border-radius: 4px; }
        .btn-action { background-color: white; border: 1px solid #cbd5e1; padding: 8px 20px; border-radius: 4px; color: #0f172a; font-weight: bold; cursor: pointer; transition: all 0.2s; }
        .btn-action:hover { background-color: #f1f5f9; }
    </style>
    <script>(function(){try{var t=localStorage.getItem('crm-theme');if(t!=='dark'&&t!=='light'&&window.top&&window.top!==window){try{t=window.top.document.documentElement.getAttribute('data-theme');}catch(e){}}t=(t==='dark')?'dark':'light';document.documentElement.setAttribute('data-theme',t);document.documentElement.style.colorScheme=t;}catch(e){document.documentElement.setAttribute('data-theme','light');}})();</script>
    <link rel="stylesheet" href="../Content/crm-dark-theme.css?v=20261119-darkfix" />
    <script src="../Scripts/crm-theme.js?v=20261118-v2"></script>
</head>
<body>
    <form id="form1" runat="server">
        <telerik:RadScriptManager runat="server" ID="RadScriptManager1" />
        
        <div style="font-size: 0.8em; color: #64748b; margin-bottom: 5px;">GESTIÓN DE PROCESOS: ANÁLISIS</div>
        <div class="header-title">REPORTE DE INGRESOS RETENCIONES Y GASTOS</div>
        <div class="badge">Monitoreo Activo</div>

        <!-- Info Panel -->
        <div class="info-panel">
            <div class="info-box" style="flex: 2;">
                <div class="info-label">CLIENTE</div>
                <asp:Label ID="lblCliente" runat="server" CssClass="info-value"></asp:Label>
            </div>
            <div class="info-box">
                <div class="info-label">MES</div>
                <asp:Label ID="lblMes" runat="server" CssClass="info-value"></asp:Label>
            </div>
            <div class="info-box">
                <div class="info-label">AÑO</div>
                <asp:Label ID="lblAnio" runat="server" CssClass="info-value"></asp:Label>
            </div>
        </div>

        <!-- INGRESOS -->
        <div class="section-title">INGRESOS</div>
        <div class="grid-container">
            <telerik:RadGrid ID="rdgIngresos" runat="server" Skin="Bootstrap" AutoGenerateColumns="false" ShowHeader="true">
                <MasterTableView NoMasterRecordsText="No se encontraron registros">
                    <Columns>
                        <telerik:GridBoundColumn DataField="Mes" HeaderText="MES" />
                        <telerik:GridBoundColumn DataField="Actividad" HeaderText="ACTIVIDAD" />
                        <telerik:GridBoundColumn DataField="NumFactura" HeaderText="N° FACTURA" />
                        <telerik:GridBoundColumn DataField="RazonSocial" HeaderText="RAZÓN SOCIAL" />
                        <telerik:GridBoundColumn DataField="Concepto" HeaderText="CONCEPTO" />
                        <telerik:GridBoundColumn DataField="Ventas401" HeaderText="Ventas locales (excluye activos fijos) gravadas tarifa diferente de cero (401) (-)N/C (411)" />
                        <telerik:GridBoundColumn DataField="Ventas403" HeaderText="Ventas locales (excluye activos fijos) gravadas tarifa 0% que no dan derecho crédito tributario (403) (-)N/C (413)" />
                        <telerik:GridBoundColumn DataField="Exportaciones408" HeaderText="Exportaciones de servicio y/o derechos (408) (-)N/C (418)" />
                        <telerik:GridBoundColumn DataField="Ingresos434" HeaderText="Ingresos por reembolso, intermediario/valores facturados... (434) (-)N/C (444)" />
                    </Columns>
                </MasterTableView>
            </telerik:RadGrid>
        </div>
        <div class="total-records">Total de registros: <asp:Label ID="lblTotalIngresos" runat="server" Text="0"></asp:Label></div>

        <!-- RETENCIONES -->
        <div class="section-title">RETENCIONES</div>
        <div class="grid-container">
            <telerik:RadGrid ID="rdgRetenciones" runat="server" Skin="Bootstrap" AutoGenerateColumns="false" ShowHeader="true">
                <MasterTableView NoMasterRecordsText="No se encontraron registros">
                    <Columns>
                        <telerik:GridBoundColumn DataField="Mes" HeaderText="MES" />
                        <telerik:GridBoundColumn DataField="Actividad" HeaderText="ACTIVIDAD" />
                        <telerik:GridBoundColumn DataField="NumRetencion" HeaderText="NO. COMPR. RETENCIÓN" />
                        <telerik:GridBoundColumn DataField="NumAutorizacion" HeaderText="NO. AUTORIZACIÓN COMP. RETENCIÓN" />
                        <telerik:GridBoundColumn DataField="FechaEmision" HeaderText="FECHA DE EMISIÓN" />
                        <telerik:GridBoundColumn DataField="RucAgente" HeaderText="RUC AGENTE DE RETENCIÓN" />
                        <telerik:GridBoundColumn DataField="BaseRenta" HeaderText="BASE IMPONIBLE RENTA" />
                        <telerik:GridBoundColumn DataField="PorcRenta" HeaderText="% RETENCIÓN RENTA" />
                        <telerik:GridBoundColumn DataField="ValorRenta" HeaderText="VALOR RETENIDO" />
                        <telerik:GridBoundColumn DataField="BaseIva" HeaderText="BASE IMPONIBLE IVA" />
                        <telerik:GridBoundColumn DataField="PorcIva" HeaderText="% RETENCIÓN IVA" />
                        <telerik:GridBoundColumn DataField="ValorIva" HeaderText="VALOR RETENIDO" />
                    </Columns>
                </MasterTableView>
            </telerik:RadGrid>
        </div>
        <div class="total-records">Total de registros: <asp:Label ID="lblTotalRetenciones" runat="server" Text="0"></asp:Label></div>

        <!-- GASTOS -->
        <div class="section-title">GASTOS</div>
        <div class="grid-container">
            <telerik:RadGrid ID="rdgGastos" runat="server" Skin="Bootstrap" AutoGenerateColumns="false" ShowHeader="true">
                <MasterTableView NoMasterRecordsText="No se encontraron registros">
                    <Columns>
                        <telerik:GridBoundColumn DataField="Mes" HeaderText="MES" />
                        <telerik:GridBoundColumn DataField="Actividad" HeaderText="ACTIVIDAD" />
                        <telerik:GridBoundColumn DataField="NumFactura" HeaderText="N° FACTURA" />
                        <telerik:GridBoundColumn DataField="RazonSocial" HeaderText="RAZÓN SOCIAL" />
                        <telerik:GridBoundColumn DataField="Concepto" HeaderText="CONCEPTO" />
                        <telerik:GridBoundColumn DataField="Adq500" HeaderText="Adquisiciones y pagos gravados tarifa dif. de cero (con derecho crédito) (500) (-)N/C (510)" />
                        <telerik:GridBoundColumn DataField="Adq530" HeaderText="Adquisiciones y pagos gravados tarifa dif. de cero (con derecho crédito variable) (530) (-)N/C (533)" />
                        <telerik:GridBoundColumn DataField="Adq540" HeaderText="Adquisiciones y pagos gravados tarifa 5% (con derecho crédito) (540) (-)N/C (550)" />
                        <telerik:GridBoundColumn DataField="Adq502" HeaderText="Adquisiciones y pagos gravados tarifa dif. de cero (sin derecho crédito) (502) (-)N/C (512)" />
                        <telerik:GridBoundColumn DataField="Adq507" HeaderText="Adquisiciones y pagos gravados tarifa 0% (507) (-)N/C (517)" />
                        <telerik:GridBoundColumn DataField="Adq508" HeaderText="Adquisiciones realizadas a contribuyentes RISE-RIMPE (508) (-)N/C (518)" />
                        <telerik:GridBoundColumn DataField="Pagos535" HeaderText="Pagos netos por reembolso como intermediarios (535) (-)N/C (545)" />
                    </Columns>
                </MasterTableView>
            </telerik:RadGrid>
        </div>
        <div class="total-records">Total de registros: <asp:Label ID="lblTotalGastos" runat="server" Text="0"></asp:Label></div>

        <!-- Footer Buttons -->
        <div class="footer-buttons">
            <asp:Button ID="btnExportar" runat="server" Text="Exportar" CssClass="btn-action" />
            <asp:Button ID="btnImprimir" runat="server" Text="Imprimir" CssClass="btn-action" OnClientClick="window.print(); return false;" />
        </div>
    </form>
</body>
</html>