<%@ Page Title="Reportes de cobranza" Language="C#" MasterPageFile="~/Site1.Master" AutoEventWireup="true" CodeBehind="ReportesCobranza.aspx.cs" Inherits="AspxMvc.GestionTributaria.Cobranza.ReportesCobranza" %>

<asp:Content ID="Content1" ContentPlaceHolderID="head" runat="server">
    <style>
        .cob-report-page { min-height:calc(100vh - 130px);padding:20px;background:#f5f8fc;color:#13233b; }
        .cob-report-header { display:flex;align-items:center;gap:13px;margin:0 0 16px;padding:0;border:0;background:transparent;box-shadow:none; }
        .cob-report-icon { width:42px;height:42px;display:flex;align-items:center;justify-content:center;border-radius:10px;background:#eaf2ff;border:1px solid #c9dcf8;color:#075ccf;flex-shrink:0; }
        .cob-report-icon svg { width:20px;height:20px;stroke:currentColor !important;fill:none !important;stroke-width:2;stroke-linecap:round;stroke-linejoin:round; }
        .cob-report-breadcrumb { margin-bottom:3px;color:#5d7190;font-size:11.5px;font-weight:800; }
        .cob-report-page h1 { margin:0;color:#102b58 !important;font-size:24px;line-height:1.15;font-weight:900; }
        .cob-report-header p { margin:4px 0 0;color:#64748b;font-size:12.5px; }
        .cob-report-filters { display:grid;grid-template-columns:repeat(4,minmax(0,1fr));gap:12px;padding:16px 18px;margin-bottom:14px;background:#fff;border:1px solid #dce6f2;border-radius:10px;box-shadow:0 2px 10px rgba(16,43,88,.04); }
        .cob-report-filter-heading { grid-column:1 / -1;display:flex;align-items:center;gap:8px;margin:0 0 4px;padding-bottom:10px;border-bottom:1px solid #e6edf6;color:#17365f;font-size:15px;font-weight:900; }
        .cob-report-filter-heading svg, .cob-report-result-heading svg { width:17px;height:17px;stroke:#075ccf !important;fill:none !important;stroke-width:2;stroke-linecap:round;stroke-linejoin:round;flex-shrink:0; }
        .cob-report-field { padding:0;border:0;background:transparent;box-shadow:none; }
        .cob-report-field.report-type { grid-column:span 2; }
        .cob-report-label { display:block;margin-bottom:5px;color:#516782;font-size:11px;font-weight:900;text-transform:uppercase;letter-spacing:.02em; }
        .cob-report-input { width:100%;min-height:38px;padding:7px 11px;box-sizing:border-box;border:1px solid #c5d4e6;border-radius:8px;background:#fff;color:#21324a;font-size:13px; }
        .cob-report-input:focus { outline:0;border-color:#6ca4ed;box-shadow:0 0 0 3px rgba(7,92,207,.10); }
        .cob-report-actions { grid-column:1 / -1;display:flex;align-items:center;flex-wrap:wrap;gap:8px;margin-top:4px;padding:12px 0 0;border-top:1px solid #e6edf6; }
        .cob-report-actions-label { margin-right:auto;color:#64748b;font-size:12px;font-weight:600; }
        .cob-report-btn { min-height:38px;padding:8px 15px;border:1px solid #cbd9ea;border-radius:8px;background:#fff;color:#355675;font-size:12.5px;font-weight:800;cursor:pointer;box-shadow:none; }
        .cob-report-btn:hover { background:#f2f7ff;border-color:#9dbbe0; }
        .cob-report-btn.primary { background:linear-gradient(180deg,#176be1,#0754c0);border-color:#075ccf;color:#fff; }
        .cob-report-btn.excel { color:#166534;background:#f0fdf4;border-color:#bbf7d0; }
        .cob-report-btn.pdf { color:#991b1b;background:#fef2f2;border-color:#fecaca; }
        .cob-report-card { padding:0;overflow:hidden;background:#fff;border:1px solid #dce6f2;border-radius:10px;box-shadow:0 2px 10px rgba(16,43,88,.04); }
        .cob-report-grid-wrap { width:100%;overflow-x:auto; }
        .cob-report-result-heading { display:flex;align-items:center;gap:8px;padding:14px 18px;color:#17365f;background:#fff;border-bottom:1px solid #e6edf6;font-size:15px;font-weight:900; }
        .cob-report-summary { display:block;margin:0;padding:10px 18px;color:#475569;font-size:12.5px;background:#f8fbff;border-bottom:1px solid #e6edf6; }
        .cob-report-card .RadGrid { border:0 !important;background:transparent !important;min-width:100%;width:max-content !important; }
        .cob-report-card .rgMasterTable { width:auto !important;min-width:100%; }
        .cob-report-card .rgHeader,.cob-report-card .rgHeader a { background:#f6f9fd !important;color:#5e718b !important;font-size:10px !important;font-weight:900 !important;text-transform:uppercase;letter-spacing:.02em; }
        .cob-report-card .rgHeader,.cob-report-card .rgRow td,.cob-report-card .rgAltRow td { border-color:#e3ebf4 !important;padding:10px 12px !important;font-size:12px !important; }
        .cob-report-card .rgAltRow td { background:#fcfdff !important; }
        .cob-report-card .rgRow:hover td,.cob-report-card .rgAltRow:hover td { background:#f8fbff !important; }
        .cob-report-card .rgPager { background:#f8fbff !important;border-color:#e3ebf4 !important;padding:10px 14px !important; }
        .cob-note { display:block;padding:11px 13px;border-radius:9px;margin-bottom:14px;background:#fff8db;color:#6b5a09;border:1px solid #ecd46b;font-size:12px;font-weight:700; }
        @media (max-width:960px) { .cob-report-filters { grid-template-columns:repeat(2,minmax(0,1fr)); }.cob-report-field.report-type { grid-column:span 1; } }
        @media (max-width:620px) { .cob-report-page { padding:12px; }.cob-report-filters { grid-template-columns:1fr; }.cob-report-btn { width:100%; }.cob-report-actions-label { width:100%; } }
    </style>
</asp:Content>

<asp:Content ID="Content2" ContentPlaceHolderID="MainContent" runat="server">
    <div class="cob-report-page">
        <div class="cob-report-header">
            <div class="cob-report-icon" aria-hidden="true"><svg viewBox="0 0 24 24" width="20" height="20" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round"><path d="M3 3v16a2 2 0 0 0 2 2h16" fill="none"></path><path d="M18 17V9" fill="none"></path><path d="M13 17V5" fill="none"></path><path d="M8 17v-3" fill="none"></path></svg></div>
            <div><div class="cob-report-breadcrumb">Cobranzas / Análisis</div><h1>Reportes de cobranza</h1><p>Consulta y exporta la información clave de la cartera y su gestión.</p></div>
        </div>
        <asp:Label ID="lblMensaje" runat="server" CssClass="cob-note" Visible="false"></asp:Label>

        <div class="cob-report-filters" data-filtros-auto="1">
            <div class="cob-report-filter-heading"><svg viewBox="0 0 24 24" width="17" height="17" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true"><polygon points="22 3 2 3 10 12.46 10 19 14 21 14 12.46 22 3" fill="none"></polygon></svg>Filtros del reporte</div>
            <div class="cob-report-field report-type">
                <label class="cob-report-label" for="<%= ddlTipoReporte.ClientID %>">Reporte</label>
                <asp:DropDownList ID="ddlTipoReporte" runat="server" CssClass="cob-report-input">
                    <asp:ListItem Value="PENDIENTES">Documentos pendientes</asp:ListItem>
                    <asp:ListItem Value="ANTIGUEDAD">Deuda por antiguedad</asp:ListItem>
                    <asp:ListItem Value="PAGOS">Pagos registrados</asp:ListItem>
                    <asp:ListItem Value="RECUPERACION">Recuperacion mensual vs. periodo anterior</asp:ListItem>
                    <asp:ListItem Value="PROMESAS">Promesas de pago</asp:ListItem>
                    <asp:ListItem Value="GESTIONES">Gestiones por cobrador</asp:ListItem>
                    <asp:ListItem Value="TOP_CLIENTES">Top clientes</asp:ListItem>
                    <asp:ListItem Value="ESTADOS_ESPECIALES">Disputa, suspension e incobrable</asp:ListItem>
                </asp:DropDownList>
            </div>
            <div class="cob-report-field">
                <label class="cob-report-label" for="<%= ddlCliente.ClientID %>">Cliente</label>
                <asp:DropDownList ID="ddlCliente" runat="server" CssClass="cob-report-input"></asp:DropDownList>
            </div>
            <div class="cob-report-field">
                <label class="cob-report-label" for="<%= ddlResponsable.ClientID %>">Responsable</label>
                <asp:DropDownList ID="ddlResponsable" runat="server" CssClass="cob-report-input"></asp:DropDownList>
            </div>
            <div class="cob-report-field">
                <label class="cob-report-label" for="<%= txtEstado.ClientID %>">Estado / resultado</label>
                <asp:TextBox ID="txtEstado" runat="server" CssClass="cob-report-input" placeholder="Opcional"></asp:TextBox>
            </div>
            <div class="cob-report-field">
                <label class="cob-report-label" for="<%= txtFechaDesde.ClientID %>">Fecha desde</label>
                <asp:TextBox ID="txtFechaDesde" runat="server" TextMode="Date" CssClass="cob-report-input"></asp:TextBox>
            </div>
            <div class="cob-report-field">
                <label class="cob-report-label" for="<%= txtFechaHasta.ClientID %>">Fecha hasta</label>
                <asp:TextBox ID="txtFechaHasta" runat="server" TextMode="Date" CssClass="cob-report-input"></asp:TextBox>
            </div>
            <div class="cob-report-actions">
                <span class="cob-report-actions-label">Genera el reporte o descarga la información.</span>
                <asp:Button ID="btnConsultar" runat="server" Text="Consultar" CssClass="cob-report-btn primary" OnClick="btnConsultar_Click"  data-consultar-auto="1" CausesValidation="false"/>
                <asp:Button ID="btnExcel" runat="server" Text="Exportar Excel" CssClass="cob-report-btn excel" OnClick="btnExcel_Click" OnClientClick="window.setTimeout(function () { if (window.AppGlobalLoader) { window.AppGlobalLoader.hide(); } }, 1500);" />
                <asp:Button ID="btnPdf" runat="server" Text="Exportar PDF" CssClass="cob-report-btn pdf" OnClick="btnPdf_Click" OnClientClick="window.setTimeout(function () { if (window.AppGlobalLoader) { window.AppGlobalLoader.hide(); } }, 1500);" />
            </div>
        </div>

        <div class="cob-report-card">
            <div class="cob-report-result-heading"><svg viewBox="0 0 24 24" width="17" height="17" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true"><rect width="8" height="4" x="8" y="2" rx="1" ry="1" fill="none"></rect><path d="M16 4h2a2 2 0 0 1 2 2v14a2 2 0 0 1-2 2H6a2 2 0 0 1-2-2V6a2 2 0 0 1 2-2h2" fill="none"></path><path d="M12 11h4" fill="none"></path><path d="M12 16h4" fill="none"></path><path d="M8 11h.01" fill="none"></path><path d="M8 16h.01" fill="none"></path></svg>Resultado del reporte</div>
            <asp:Label ID="lblResumen" runat="server" CssClass="cob-report-summary"></asp:Label>
            <div class="cob-report-grid-wrap">
            <telerik:RadGrid ID="rgReporte" runat="server" RenderMode="Lightweight" AllowPaging="true" AllowSorting="true" PageSize="30" OnPageIndexChanged="rgReporte_PageIndexChanged" OnPageSizeChanged="rgReporte_PageSizeChanged" OnSortCommand="rgReporte_SortCommand">
                <ExportSettings ExportOnlyData="true" IgnorePaging="true" OpenInNewWindow="true" FileName="ReporteCobranza">
                    <Pdf PageHeight="297mm" PageWidth="420mm" PageTopMargin="8mm" PageBottomMargin="8mm" PageLeftMargin="8mm" PageRightMargin="8mm" DefaultFontFamily="Arial" ForceTextWrap="true" />
                </ExportSettings>
                <MasterTableView AutoGenerateColumns="true" />
            </telerik:RadGrid>
            </div>
        </div>
    </div>
</asp:Content>
