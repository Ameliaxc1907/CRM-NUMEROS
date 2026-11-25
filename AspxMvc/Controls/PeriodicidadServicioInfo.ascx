<%@ Control Language="C#" AutoEventWireup="true" CodeBehind="PeriodicidadServicioInfo.ascx.cs" Inherits="AspxMvc.Controls.PeriodicidadServicioInfo" %>
<style>
    .periodicidad-comercial { width:100%; margin:0; }
    .periodicidad-comercial .declaration-iva-body { grid-template-columns:minmax(0,1fr); }
    .contabilidad-ventas-panel:has(.periodicidad-comercial) { padding:0 !important; border:0 !important; background:transparent !important; }
    .periodicidad-comercial .iva-periodicity-options tr { display:flex; flex-wrap:wrap; gap:8px; }
    html body .commercial-workflow .periodicidad-comercial .iva-periodicity-options td { flex:1 1 135px; min-width:135px; height:110px !important; }
    html body .commercial-workflow .periodicidad-comercial .iva-periodicity-options td::before,
    html body .commercial-workflow .periodicidad-comercial .iva-periodicity-options td::after { content:none !important; }
    html body .commercial-workflow .periodicidad-comercial .iva-periodicity-options input[type="radio"] + label,
    html body .commercial-workflow .periodicidad-comercial .iva-periodicity-options input[type="radio"]:checked + label,
    html body .commercial-workflow .periodicidad-comercial .iva-periodicity-options input[type="radio"] + label:hover,
    html body .commercial-workflow .periodicidad-comercial .iva-periodicity-options input[type="radio"]:checked + label:hover { display:flex !important; flex-direction:column; align-items:center !important; justify-content:center !important; gap:8px; padding:10px 4px !important; }
    .periodicidad-comercial .periodicidad-icono { display:inline-flex; align-items:center; justify-content:center; width:26px; height:26px; border-radius:6px; background:#fff; color:#0863bd; }
    .periodicidad-comercial .periodicidad-descripcion { font-size:9px; font-weight:600; line-height:1.3; text-align:center; }
</style>
<section class="service-parameter-panel declaration-iva-config periodicidad-comercial crm-section">
    <div class="declaration-iva-heading">
        <div>
            <span class="service-parameter-heading">INFORMACIÓN DEL SERVICIO</span>
            <span class="service-parameter-help">Seleccione la periodicidad del servicio.</span>
        </div>
    </div>
    <div class="declaration-iva-body">
        <div class="declaration-iva-periodicity">
            <label class="label-modern">Periodicidad del servicio <span class="required-mark">*</span></label>
            <asp:RadioButtonList ID="opciones" runat="server" AutoPostBack="true" RepeatDirection="Horizontal" RepeatLayout="Table" CssClass="iva-periodicity-options" OnSelectedIndexChanged="SeleccionCambio" />
            <asp:Label ID="historica" runat="server" Visible="false" CssClass="service-parameter-help" />
        </div>
    </div>
</section>
