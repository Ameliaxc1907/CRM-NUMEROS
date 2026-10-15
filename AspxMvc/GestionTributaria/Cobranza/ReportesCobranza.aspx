<%@ Page Title="Reportes de cobranza" Language="C#" MasterPageFile="~/Site1.Master" AutoEventWireup="true" CodeBehind="ReportesCobranza.aspx.cs" Inherits="AspxMvc.GestionTributaria.Cobranza.ReportesCobranza" %>

<asp:Content ID="Content1" ContentPlaceHolderID="head" runat="server">
    <style>
        .cob-report-page { max-width:1420px;margin:0 auto;padding:30px;background:radial-gradient(circle at 94% 0,#d9f2fc 0,transparent 28%),linear-gradient(145deg,#f7fcfe,#eaf3f7);color:#163447; }
        .cob-report-header { position:relative;display:flex;align-items:center;gap:18px;margin:0 0 22px;padding:26px 28px;overflow:hidden;border:0;border-radius:20px;background:linear-gradient(120deg,#123a52,#176087 58%,#2b91bb);box-shadow:0 16px 30px rgba(15,59,83,.22); }.cob-report-header:before { content:'';position:absolute;right:125px;top:-88px;width:190px;height:190px;border:32px solid rgba(255,255,255,.09);border-radius:50%; }.cob-report-header:after { content:'PANEL DE ANÁLISIS';position:absolute;right:26px;bottom:23px;padding:7px 10px;border:1px solid rgba(255,255,255,.28);border-radius:99px;color:#fff;font-size:10px;font-weight:800;letter-spacing:.08em; }.cob-report-icon { position:relative;z-index:1;width:56px;height:56px;display:flex;align-items:center;justify-content:center;border-radius:16px;background:rgba(255,255,255,.16);border:1px solid rgba(255,255,255,.26);color:#fff;font-size:25px;box-shadow:0 9px 18px rgba(4,34,52,.20); }.cob-report-page h1 { position:relative;z-index:1;margin:0;color:#fff;font-size:29px;font-weight:900;letter-spacing:-.5px; }.cob-report-header p { position:relative;z-index:1;margin:5px 0 0;color:#dff2fa;font-size:13px; }
        .cob-report-filters { position:relative;display:grid;grid-template-columns:repeat(4,minmax(0,1fr));gap:14px;padding:16px 20px 20px;margin-bottom:20px;overflow:hidden;background:#fff;border:1px solid #d7e5ec;border-radius:17px;box-shadow:0 12px 24px rgba(28,74,99,.09); }.cob-report-filter-heading { position:relative;z-index:1;grid-column:1 / -1;display:flex;align-items:center;gap:10px;margin:-16px -20px 4px;padding:15px 20px;color:#fff;background:linear-gradient(90deg,#143d55,#1d7297);font-size:16px;font-weight:850; }.cob-report-filter-heading:after { content:'Configura los criterios antes de generar el reporte';margin-left:auto;color:#d5f0fa;font-size:11px;font-weight:normal; }.cob-report-filter-heading i { width:31px;height:31px;display:inline-flex;align-items:center;justify-content:center;border-radius:9px;background:rgba(255,255,255,.14);color:#fff; }.cob-report-field { position:relative;z-index:1;padding:12px;border:1px solid #dce9ef;border-radius:12px;background:linear-gradient(145deg,#fff,#f7fbfc);box-shadow:0 4px 10px rgba(28,74,99,.035); }.cob-report-field.report-type { grid-column:span 2; }
        .cob-report-label { display:block;margin-bottom:6px;color:#476375;font-size:11px;font-weight:800;text-transform:uppercase;letter-spacing:.04em; }.cob-report-input { width:100%;min-height:42px;padding:8px 11px;box-sizing:border-box;border:1px solid #c8d9e3;border-radius:9px;background:#fbfdfe;color:#163447;transition:border-color .18s,box-shadow .18s; }.cob-report-input:focus { outline:0;border-color:#4d97bb;box-shadow:0 0 0 3px rgba(23,96,135,.10); }
        .cob-report-actions { position:relative;z-index:1;grid-column:1 / -1;display:flex;align-items:center;flex-wrap:wrap;gap:10px;margin-top:4px;padding:15px 0 0;border-top:1px solid #e5eef3; }.cob-report-actions-label { margin-right:auto;color:#607a8b;font-size:12px;font-weight:700; }.cob-report-btn { min-height:44px;padding:9px 18px;border:1px solid #b9d3e2;border-radius:10px;background:#f4fafc;color:#176087;font-weight:800;cursor:pointer;box-shadow:none;transition:transform .18s,box-shadow .18s; }.cob-report-btn:hover { transform:translateY(-2px);box-shadow:0 8px 16px rgba(23,96,135,.16); }.cob-report-btn.primary { background:linear-gradient(135deg,#176087,#267fa6);border-color:#176087;color:#fff;box-shadow:0 6px 13px rgba(23,96,135,.20); }.cob-report-btn.excel { color: #1e527a;background: #e8f2ff;border-color: #b7d3f2; }.cob-report-btn.pdf { color:#b64444;background:#fff4f3;border-color:#f0c7c4; }
        .cob-report-card { position:relative;padding:0;overflow:auto;background:#fff;border:1px solid #d7e5ec;border-radius:17px;box-shadow:0 12px 24px rgba(28,74,99,.09); }.cob-report-result-heading { position:relative;z-index:1;display:flex;align-items:center;gap:10px;padding:16px 20px;color:#fff;background:linear-gradient(90deg,#143d55,#1d7297);font-size:16px;font-weight:850; }.cob-report-result-heading i { width:29px;height:29px;display:inline-flex;align-items:center;justify-content:center;border-radius:8px;background:rgba(255,255,255,.14);color:#fff;font-size:16px; }.cob-report-summary { position:relative;z-index:1;display:block;margin:0;padding:14px 20px;color:#456779;font-size:13px;background:#f6fbfd;border-bottom:1px solid #dfeaf0; }.cob-report-summary:before { content:'Registros obtenidos';display:inline-block;margin-right:10px;padding:4px 8px;border-radius:99px;background:#dceff7;color:#176087;font-size:10px;font-weight:800;text-transform:uppercase;letter-spacing:.04em; }.cob-report-card .RadGrid { position:relative;z-index:1;border:0 !important;background:transparent !important; }.cob-report-card .rgHeader,.cob-report-card .rgHeader a { background:#e9f4f8 !important;color:#244f65 !important;font-size:10px !important;font-weight:800 !important;text-transform:uppercase;letter-spacing:.04em; }.cob-report-card .rgHeader,.cob-report-card .rgRow td,.cob-report-card .rgAltRow td { border-color:#e2edf2 !important;padding:12px 14px !important;font-size:12px !important; }.cob-report-card .rgAltRow td { background:#fbfdfe !important; }.cob-report-card .rgRow:hover td,.cob-report-card .rgAltRow:hover td { background:#edf8fc !important; }.cob-report-card .rgPager { background:#f4fafc !important;border-color:#dfeaf0 !important;padding:10px 14px !important; }.cob-note { display:block;padding:11px 13px;border-radius:9px;margin-bottom:14px;background:#fff8db;color:#6b5a09;border:1px solid #ecd46b; }
        /* Paleta azul principal y contraste reforzado. */
        .cob-report-header { background:linear-gradient(115deg,#fff,#f5f8ff 70%,#eaf0ff) !important;border:1px solid #d9e3fb;box-shadow:0 10px 22px rgba(30,64,145,.08); }.cob-report-header:before { border-color:rgba(18,55,232,.07); }.cob-report-header:after { color:#173f98;background:#eef3ff;border-color:#c9d8ff; }.cob-report-page .cob-report-header h1 { color:#092b72 !important;text-shadow:none; }.cob-report-header p { color:#526b9f !important; }.cob-report-icon { background:#e6edff;color:#1237e8;border-color:#d3defe;box-shadow:none; }.cob-report-icon i,.cob-report-filter-heading i,.cob-report-result-heading i { display:none; }.cob-report-icon:after { content:'▦';font-size:25px;line-height:1;color:#1237e8; }.cob-report-filter-heading { background:linear-gradient(90deg,#eaf0ff,#f5f7ff) !important;color:#102f80; }.cob-report-filter-heading:after { color:#6279ae; }.cob-report-filter-heading:before { content:'⌕';width:31px;height:31px;display:inline-flex;align-items:center;justify-content:center;border-radius:9px;background:#dce6ff;color:#1237e8;font-size:20px; }.cob-report-result-heading { background:linear-gradient(90deg,#eaf0ff,#f5f7ff) !important;color:#102f80; }.cob-report-result-heading:before { content:'☷';width:29px;height:29px;display:inline-flex;align-items:center;justify-content:center;border-radius:8px;background:#dce6ff;color:#1237e8;font-size:17px; }.cob-report-btn.primary { background:linear-gradient(135deg,#1237e8,#2453dc);border-color:#1237e8; }.cob-report-btn { color:#1237a5;border-color:#adc0ee; }.cob-report-summary:before { background:#e5edff;color:#1237b8; }
        @media (max-width:960px) { .cob-report-filters { grid-template-columns:repeat(2,minmax(0,1fr)); }.cob-report-field.report-type { grid-column:span 1; } }.@media (max-width:620px) { .cob-report-page { padding:14px; }.cob-report-header { padding:17px; }.cob-report-header:after { display:none; }.cob-report-filter-heading:after { display:none; }.cob-report-icon { width:40px;height:40px; }.cob-report-page h1 { font-size:22px; }.cob-report-filters { grid-template-columns:1fr; }.cob-report-btn { width:100%; }.cob-report-actions-label { width:100%; }.cob-report-card { border-radius:12px; } }
    </style>
</asp:Content>

<asp:Content ID="Content2" ContentPlaceHolderID="MainContent" runat="server">
    <div class="cob-report-page">
        <div class="cob-report-header"><div class="cob-report-icon"><i class="fa fa-bar-chart"></i></div><div><h1>Reportes de cobranza</h1><p>Consulta y exporta la información clave de la cartera y su gestión.</p></div></div>
        <asp:Label ID="lblMensaje" runat="server" CssClass="cob-note" Visible="false"></asp:Label>

        <div class="cob-report-filters" data-filtros-auto="1">
            <div class="cob-report-filter-heading"><i class="fa fa-filter"></i>Filtros del reporte</div>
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
            <div class="cob-report-result-heading"><i class="fa fa-list-alt"></i>Resultado del reporte</div>
            <asp:Label ID="lblResumen" runat="server" CssClass="cob-report-summary"></asp:Label>
            <telerik:RadGrid ID="rgReporte" runat="server" RenderMode="Lightweight" AllowPaging="true" AllowSorting="true" PageSize="30" OnPageIndexChanged="rgReporte_PageIndexChanged" OnPageSizeChanged="rgReporte_PageSizeChanged" OnSortCommand="rgReporte_SortCommand">
                <ExportSettings ExportOnlyData="true" IgnorePaging="true" OpenInNewWindow="true" FileName="ReporteCobranza">
                    <Pdf PageHeight="297mm" PageWidth="420mm" PageTopMargin="8mm" PageBottomMargin="8mm" PageLeftMargin="8mm" PageRightMargin="8mm" DefaultFontFamily="Arial" ForceTextWrap="true" />
                </ExportSettings>
                <MasterTableView AutoGenerateColumns="true" />
            </telerik:RadGrid>
        </div>
    </div>
</asp:Content>
