<%@ Page Title="Gestión de cartera" Language="C#" MasterPageFile="~/Site1.Master" AutoEventWireup="true" CodeBehind="GestionCartera.aspx.cs" Inherits="AspxMvc.GestionTributaria.Cobranza.GestionCartera" %>
<%@ Register Src="~/Controls/AccionesCobranza.ascx" TagPrefix="uc" TagName="AccionesCobranza" %>
<%@ Register Src="~/GestionTributaria/VentasBaja.ascx" TagPrefix="uc" TagName="VentasBaja" %>
<%@ Register Src="~/GestionTributaria/OrdenesDevolucionesGestion.ascx" TagPrefix="od" TagName="Gestion" %>

<asp:Content ID="Content1" ContentPlaceHolderID="head" runat="server">
    <style>
        :root { --cartera-blue:#075ccf; --cartera-navy:#0b2c5f; --cartera-border:#dce6f2; --cartera-muted:#667892; --cartera-bg:#f5f8fc; }
        .cartera-page { padding:20px; color:#13233b; background:var(--cartera-bg); min-height:calc(100vh - 130px); font-size:14px; }
        .cartera-head { display:flex; align-items:flex-start; justify-content:space-between; gap:16px; margin-bottom:14px; }
        .cartera-breadcrumb { color:#5d7190; font-size:14px; font-weight:700; margin-bottom:5px; }
        .cartera-head h1 { margin:0; color:#102b58; font-size:30px; line-height:1.15; font-weight:900; }
        .cartera-head p { margin:7px 0 0; color:#73839a; font-size:14px; }
        .cartera-note,.cartera-message { display:block; padding:10px 12px; border-radius:8px; margin-bottom:12px; font-size:12px; }
        .cartera-note { background:#fff8db; color:#6b5a09; border:1px solid #ecd46b; }
        .cartera-message { background:#ecfdf3; color:#17633c; border:1px solid #a7e1bd; }
        .solicitudes-ayuda { margin:0; padding:12px 16px; color:var(--cartera-muted); font-size:12px; }
        .transfer-comment { width:100%; min-width:210px; box-sizing:border-box; padding:8px; border:1px solid #b8c9dd; border-radius:6px; resize:vertical; }
        .transfer-actions { display:flex; gap:6px; margin-top:6px; }
        .transfer-action { display:inline-block; padding:8px 11px; border-radius:6px; background:#168454; color:#fff !important; font-weight:900; text-decoration:none !important; }
        .transfer-action.return { background:#b35b14; }

        .kpi-grid { display:grid; grid-template-columns:repeat(6,minmax(0,1fr)); gap:12px; margin-bottom:15px; }
        .kpi-card { min-height:108px; padding:16px; border:1px solid var(--cartera-border); border-top:5px solid currentColor; border-radius:12px; background:#fff; box-shadow:0 6px 16px rgba(15,43,84,.08); position:relative; overflow:hidden; cursor:pointer; transition:transform .18s ease,box-shadow .18s ease; }
        .kpi-card:hover { transform:translateY(-3px); box-shadow:0 12px 24px rgba(15,43,84,.15); }
        .kpi-card.kpi-active { outline:3px solid currentColor; outline-offset:2px; box-shadow:0 13px 28px rgba(15,43,84,.18); }
        .kpi-filter-hit { position:absolute; inset:0; z-index:5; display:block; overflow:hidden; border-radius:10px; color:transparent !important; font-size:0 !important; text-decoration:none !important; }
        .kpi-filter-hit:focus { outline:3px solid #102b58; outline-offset:-5px; }
        .kpi-card:before { content:""; position:absolute; left:0; top:0; bottom:0; width:5px; background:currentColor; opacity:.8; }
        .kpi-card:after { content:""; position:absolute; width:82px; height:82px; border-radius:50%; right:-25px; bottom:-34px; background:currentColor; opacity:.15; }
        .kpi-title { font-size:12px; line-height:1.3; font-weight:800; color:#5e708a; min-height:31px; }
        .kpi-value { margin-top:4px; font-size:23px; line-height:1.1; font-weight:900; color:#102b58; }
        .kpi-count { margin-top:8px; font-size:12px; color:#7888a0; font-weight:700; }
        .kpi-total { color:#2563eb; background:linear-gradient(145deg,#ffffff 58%,#eaf2ff 100%); } .kpi-green { color:#1f9d55; background:linear-gradient(145deg,#ffffff 58%,#e7f8ee 100%); } .kpi-orange { color:#ed8a18; background:linear-gradient(145deg,#ffffff 58%,#fff1df 100%); }
        .kpi-red { color:#e5484d; background:linear-gradient(145deg,#ffffff 58%,#ffe8e9 100%); } .kpi-purple { color:#7c4dcc; background:linear-gradient(145deg,#ffffff 58%,#f1eaff 100%); } .kpi-blue { color:#4169d8; background:linear-gradient(145deg,#ffffff 58%,#e8edff 100%); }
        .kpi-card .kpi-title { color:currentColor; }

        .cartera-card { border:1px solid var(--cartera-border); border-radius:10px; background:#fff; box-shadow:0 4px 16px rgba(16,43,88,.045); }
        .filter-card { padding:16px; margin-bottom:15px; }
        .filter-grid { display:grid; grid-template-columns:2fr repeat(5,minmax(120px,1fr)); gap:12px; align-items:end; }
        .filter-secondary { display:grid; grid-template-columns:repeat(4,minmax(0,1fr)) 2fr auto; gap:12px; align-items:end; margin-top:12px; }
        .cartera-label { display:block; margin-bottom:6px; color:#516782; font-size:12px; font-weight:900; text-transform:uppercase; letter-spacing:.02em; }
        .cartera-input { width:100%; min-height:42px; border:1px solid #c5d4e6; border-radius:8px; padding:9px 12px; background:#fff; color:#21324a; box-sizing:border-box; font-size:14px; }
        .cartera-input:focus { outline:0; border-color:#6ca4ed; box-shadow:0 0 0 3px rgba(7,92,207,.09); }
        .filter-checks { display:flex; gap:14px; align-items:center; min-height:42px; color:#405671; font-size:12px; font-weight:700; white-space:nowrap; }
        .filter-actions { display:flex; gap:7px; }
        .cartera-btn { min-height:42px; padding:9px 17px; border:1px solid transparent; border-radius:8px; background:var(--cartera-blue); color:#fff; font-size:13px; font-weight:900; cursor:pointer; }
        .cartera-btn:hover { background:#064eae; }
        .cartera-btn.secondary { border-color:#cbd9ea; background:#fff; color:#49617f; }
        .cartera-btn.full { width:100%; min-height:48px; font-size:14px; }

        .work-layout { display:grid; grid-template-columns:minmax(0,1fr) minmax(360px,390px); gap:15px; align-items:start; }
        .work-layout.vista-solicitudes { grid-template-columns:minmax(0,1fr); }
        .work-layout.vista-solicitudes .detail-card,
        .work-layout.vista-solicitudes #carteraListaClientes,
        .work-layout.vista-solicitudes .list-count-clientes,
        .work-layout:not(.vista-solicitudes) .cartera-lista-solicitudes,
        .work-layout:not(.vista-solicitudes) .list-count-solicitudes { display:none; }
        .list-card { min-width:0; overflow:hidden; }
        .list-toolbar { display:flex; align-items:center; justify-content:space-between; gap:12px; min-height:52px; padding:0 16px; border-bottom:1px solid #e6edf6; }
        .list-tabs { display:flex; flex-wrap:wrap; align-self:stretch; column-gap:18px; }
        .list-tab { display:flex; align-items:center; min-height:51px; padding:8px 0; border-bottom:3px solid transparent; color:#536b86; font-size:14px; font-weight:900; text-decoration:none; }
        .list-tab:hover { color:#164c96; text-decoration:none; }
        .list-tab[aria-current="true"] { border-bottom-color:var(--cartera-blue); color:#164c96; }
        .list-tab:focus-visible { outline:2px solid var(--cartera-blue); outline-offset:-2px; }
        .list-count { color:#75869c; font-size:13px; font-weight:800; white-space:nowrap; }
        .grid-wrap { overflow-x:auto; }
        .cartera-grid { width:100%; min-width:1080px; border-collapse:collapse; }
        .cartera-grid th,.cartera-grid td { padding:12px 10px; border-bottom:1px solid #e3ebf4; vertical-align:middle; font-size:13px; line-height:1.35; }
        .cartera-grid th { padding-top:11px; padding-bottom:11px; background:#f6f9fd; color:#5e718b; text-align:left; font-size:11px; font-weight:900; text-transform:uppercase; white-space:nowrap; }
        .cartera-grid tr:hover td { background:#f8fbff; }
        .client-name { display:block; min-width:205px; max-width:260px; color:#17365f; font-size:13px; line-height:1.35; font-weight:900; }
        .client-id { display:block; margin-top:4px; color:#75879f; font-size:11px; }
        .money { color:#153963; font-weight:900; white-space:nowrap; }
        .days { color:#e04d55; font-weight:900; }
        .priority { display:inline-flex; align-items:center; padding:5px 9px; border-radius:999px; font-size:11px; font-weight:900; }
        .priority.CRITICO { background:#ffe6e9; color:#bd2532; } .priority.ALTO { background:#fff0dc; color:#c46a0b; }
        .priority.MEDIO { background:#e9f1ff; color:#2766bf; } .priority.BAJO { background:#e8f8ee; color:#278349; }
        .bucket { display:inline-flex; padding:6px 9px; border-radius:6px; font-size:11px; font-weight:900; white-space:nowrap; }
        .bucket.bucket-current { background:#e9f8ee; color:#278349; } .bucket.bucket-30 { background:#eef8e8; color:#4c8c32; }
        .bucket.bucket-60 { background:#fff1df; color:#d47712; } .bucket.bucket-90 { background:#ffe9e7; color:#d24b43; }
        .bucket.bucket-older { background:#efe8ff; color:#7650bd; }
        .type-pill { display:inline-block; padding:5px 8px; border-radius:5px; background:#f0ecff; color:#6b4eae; font-size:11px; font-weight:900; }
        .dots-btn { display:inline-flex; align-items:center; justify-content:center; width:36px; height:34px; padding:0; border:1px solid #cbd9e9; border-radius:7px; background:#fff; color:#365575; font-size:22px; line-height:20px; text-decoration:none; cursor:pointer; }
        .dots-btn:hover { color:#075ccf; border-color:#83ace1; background:#f3f8ff; }
        .cartera-pager { padding:10px; text-align:center; }
        .cartera-pager a,.cartera-pager span { display:inline-block; min-width:28px; margin:0 2px; padding:6px; border:1px solid #d4dfed; border-radius:5px; color:#2560ac; font-size:12px; text-decoration:none; }
        .cartera-pager span { background:var(--cartera-blue); color:#fff; border-color:var(--cartera-blue); }

        .detail-card { position:sticky; top:12px; overflow:hidden; }
        .detail-head { display:flex; align-items:flex-start; justify-content:space-between; gap:12px; padding:17px 17px 13px; }
        .detail-avatar { width:42px; height:42px; border-radius:9px; background:#eaf2ff; color:#155fbf; display:flex; align-items:center; justify-content:center; font-size:20px; }
        .detail-client { flex:1; min-width:0; }
        .detail-client strong { display:block; overflow:hidden; text-overflow:ellipsis; white-space:normal; color:#17365f; font-size:14px; line-height:1.35; }
        .detail-client small { display:block; margin-top:4px; color:#71839b; font-size:11px; }
        .detail-tabs { display:grid; grid-template-columns:repeat(3,1fr); gap:7px; padding:0 14px 13px; border-bottom:1px solid #e2eaf4; }
        .detail-card .detail-tab { min-height:42px; padding:10px 6px !important; border:1px solid rgba(255,255,255,.18) !important; border-radius:8px !important; background:linear-gradient(180deg,#0f4fd8 0%,#0b42bf 58%,#07308f 100%) !important; color:#ffffff !important; box-shadow:0 5px 12px rgba(7,48,143,.2) !important; font-size:12px !important; font-weight:900 !important; text-shadow:0 1px 1px rgba(0,0,0,.18); cursor:pointer; }
        .detail-card .detail-tab:hover { background:linear-gradient(180deg,#2d73ff 0%,#0d57f2 100%) !important; transform:translateY(-1px); }
        .detail-card .detail-tab.active { border-color:#8ab0ff !important; background:linear-gradient(180deg,#2d73ff 0%,#0d57f2 100%) !important; box-shadow:0 6px 15px rgba(13,87,242,.3) !important; }
        .detail-panel { display:none; padding:16px; max-height:610px; overflow:auto; }
        .detail-panel.active { display:block; }
        .summary-grid { display:grid; grid-template-columns:repeat(2,minmax(0,1fr)); gap:10px; }
        .summary-item { min-height:66px; padding:11px; border:1px solid #dfe8f3; border-radius:8px; background:#fbfcfe; box-sizing:border-box; }
        .summary-item span { display:block; color:#718098; font-size:11px; line-height:1.25; font-weight:900; text-transform:uppercase; }
        .summary-item strong { display:block; margin-top:6px; color:#193a63; font-size:13px; line-height:1.3; word-break:break-word; }
        .detail-section-title { margin:16px 0 9px; color:#3b5270; font-size:12px; font-weight:900; text-transform:uppercase; }
        .mini-grid { width:100%; border-collapse:collapse; }
        .mini-grid th,.mini-grid td { padding:10px 7px; border-bottom:1px solid #e6edf5; text-align:left; font-size:12px; line-height:1.35; }
        .mini-grid th { color:#697d96; font-size:11px; text-transform:uppercase; }
        .mini-grid tr.service-paid td { background:#e9f8ef; color:#177245; font-weight:800; }
        .mini-grid tr.service-partial td { background:#fff3df; color:#a85f00; font-weight:800; }
        .mini-grid tr.service-overdue td { background:#fff0f1; color:#c63d46; font-weight:800; }
        .history-item { position:relative; padding:0 0 12px 17px; border-left:1px solid #dce6f3; }
        .history-item:before { content:""; position:absolute; left:-4px; top:2px; width:7px; height:7px; border-radius:50%; background:#075ccf; }
        .history-item strong { color:#183c68; font-size:12px; } .history-item time { float:right; color:#8390a2; font-size:11px; }
        .history-item p { margin:6px 0; color:#5f7086; font-size:12px; line-height:1.45; } .history-next { color:#167044; font-size:11px; font-weight:900; }
        .empty-detail { color:#71839b; font-size:13px; line-height:1.5; text-align:center; padding:22px 8px; }
        .detail-action-block { margin-top:16px; padding:15px; border:1px solid #ccdcf0; border-radius:10px; background:linear-gradient(180deg,#f5f9ff 0%,#eef5ff 100%); }
        .detail-action-block strong { display:block; color:#173c70; font-size:14px; }
        .detail-action-block p { margin:6px 0 12px; color:#60738e; font-size:12px; line-height:1.45; }
        .contact-links-hidden { display:none !important; }
        .call-number-card { margin:2px 0 18px; padding:20px; border:2px solid #2d73ff; border-radius:12px; background:linear-gradient(145deg,#eef5ff 0%,#ffffff 100%); text-align:center; box-shadow:0 8px 22px rgba(13,87,242,.13); }
        .call-number-card span { display:block; color:#54708f; font-size:12px; font-weight:900; text-transform:uppercase; letter-spacing:.04em; }
        .call-number-card strong { display:block; margin:8px 0 5px; color:#07308f; font-size:32px; line-height:1.15; font-weight:950; letter-spacing:.035em; }
        .call-number-card small { display:block; color:#657993; font-size:13px; line-height:1.4; }
        .call-number-card.no-phone { border-color:#d69e2e; background:#fff9e8; }

        .modal-mask { position:fixed; inset:0; z-index:10050; display:flex; align-items:center; justify-content:center; padding:18px; background:rgba(10,25,48,.48); }
        .action-modal { width:min(960px,96vw); max-height:92vh; overflow:auto; border-radius:16px; background:#fff; box-shadow:0 24px 70px rgba(5,22,50,.28); }
        .modal-head { display:flex; justify-content:space-between; gap:18px; padding:24px 26px 18px; border-bottom:1px solid #e5ebf4; }
        .modal-head h2 { margin:0; color:#172e52; font-size:24px; line-height:1.3; } .modal-head p { margin:8px 0 0; color:#687b94; font-size:14px; }
        .modal-close { width:42px; height:42px; border:1px solid #d5e0ed; background:#f8fafc; border-radius:9px; color:#3e5572; font-size:23px; cursor:pointer; }
        .cartera-modal-body { padding:26px 32px 30px !important; }
        .action-options { display:grid; grid-template-columns:repeat(2,minmax(0,1fr)); gap:14px; padding:4px; }
        .action-option { display:flex; align-items:center; width:100%; min-height:62px; padding:12px 15px; border:1px solid #d6e1ef; border-radius:10px; background:#fff; color:#294563; text-align:left; font-size:14px; font-weight:900; text-decoration:none; box-sizing:border-box; cursor:pointer; }
        .action-option:hover { border-color:#77a7e7; background:#f4f8ff; color:#075ccf; }
        .action-icon { display:inline-flex; flex:0 0 36px; width:36px; height:36px; margin-right:12px; align-items:center; justify-content:center; border-radius:8px; background:#edf4ff; color:#075ccf; font-size:17px; }
        .selected-action { display:flex; align-items:center; justify-content:space-between; gap:12px; padding:14px 16px; margin-bottom:16px; border-radius:9px; background:#eef5ff; color:#154f9a; font-size:14px; font-weight:900; }
        .selected-action a { color:#075ccf; font-size:13px; }
        .modal-document { margin-bottom:16px; }
        .channel-link { display:inline-block; padding:11px 15px; margin-bottom:16px; border-radius:8px; background:#eaf3ff; color:#075ccf; font-size:13px; font-weight:900; text-decoration:none; }
        .modal-actions { display:flex; justify-content:flex-end; gap:10px; margin-top:18px; }

        @media(max-width:1280px){ .kpi-grid{grid-template-columns:repeat(3,1fr)} .filter-grid{grid-template-columns:repeat(3,1fr)} .filter-secondary{grid-template-columns:repeat(3,1fr)} }
        @media(max-width:980px){ .work-layout{grid-template-columns:1fr} .detail-card{position:static} .filter-secondary{grid-template-columns:repeat(2,1fr)} }
        @media(max-width:680px){ .cartera-page{padding:10px} .kpi-grid{grid-template-columns:repeat(2,1fr)} .filter-grid,.filter-secondary{grid-template-columns:1fr} .filter-checks{white-space:normal;flex-wrap:wrap} .cartera-modal-body{padding:20px 16px 22px !important} .action-options{grid-template-columns:1fr;padding:0} .call-number-card strong{font-size:26px} }
    </style>
    <script type="text/javascript">
        function carteraVista(enlace, vista) {
            var bandeja = enlace.closest('.work-layout');
            bandeja.classList.toggle('vista-solicitudes', vista === 'solicitudes');
            bandeja.querySelectorAll('.list-tab').forEach(function (tab) {
                tab.setAttribute('aria-current', tab === enlace ? 'true' : 'false');
            });
            document.getElementById('hfVistaCartera').value = vista;
        }

        function carteraTab(button, panelId) {
            var root = button.closest('.detail-card');
            var tabs = root.querySelectorAll('.detail-tab');
            var panels = root.querySelectorAll('.detail-panel');
            for (var i=0;i<tabs.length;i++) tabs[i].classList.remove('active');
            for (var j=0;j<panels.length;j++) panels[j].classList.remove('active');
            button.classList.add('active');
            document.getElementById(panelId).classList.add('active');
        }
    </script>
</asp:Content>

<asp:Content ID="Content2" ContentPlaceHolderID="MainContent" runat="server">
    <od:Gestion ID="gestionOrdenes" runat="server" Bandeja="COBRANZA" Area="COBRANZA" />
    <div class="cartera-page">
        <div class="cartera-head">
            <div>
                <div class="cartera-breadcrumb">Cobranzas&nbsp;&nbsp;/&nbsp;&nbsp;Gestión de cartera</div>
                <h1>Gestión de cartera</h1>
                <p>Prioriza clientes, consulta su deuda consolidada y registra cada acción de cobranza.</p>
            </div>
        </div>
        <asp:Label ID="lblSchemaWarning" runat="server" CssClass="cartera-note" Visible="false"></asp:Label>
        <asp:Label ID="lblMessage" runat="server" CssClass="cartera-message" Visible="false"></asp:Label>

        <asp:HiddenField ID="hfFiltroKpi" runat="server" />
        <section class="kpi-grid" aria-label="Indicadores y filtros rápidos de cartera">
            <div class='kpi-card kpi-total <%= CssKpiActivo("TOTAL") %>'><asp:LinkButton ID="btnKpiTotal" runat="server" Text="Filtrar por total por cobrar" CssClass="kpi-filter-hit" CommandArgument="TOTAL" OnCommand="KpiFiltro_Command" aria-label="Mostrar toda la cartera por cobrar" /><div class="kpi-title">Total por cobrar</div><div class="kpi-value"><asp:Label ID="lblKpiTotal" runat="server" Text="$ 0,00" /></div><div class="kpi-count"><asp:Label ID="lblKpiTotalClientes" runat="server" Text="0 clientes" /></div></div>
            <div class='kpi-card kpi-green <%= CssKpiActivo("1-30") %>'><asp:LinkButton ID="btnKpi30" runat="server" Text="Filtrar vencidos de cero a treinta días" CssClass="kpi-filter-hit" CommandArgument="1-30" OnCommand="KpiFiltro_Command" aria-label="Filtrar vencidos de cero a treinta días" /><div class="kpi-title">Vencido 0 - 30 días</div><div class="kpi-value"><asp:Label ID="lblKpi30" runat="server" Text="$ 0,00" /></div><div class="kpi-count"><asp:Label ID="lblKpi30Clientes" runat="server" Text="0 clientes" /></div></div>
            <div class='kpi-card kpi-orange <%= CssKpiActivo("31-60") %>'><asp:LinkButton ID="btnKpi60" runat="server" Text="Filtrar vencidos de treinta y uno a sesenta días" CssClass="kpi-filter-hit" CommandArgument="31-60" OnCommand="KpiFiltro_Command" aria-label="Filtrar vencidos de treinta y uno a sesenta días" /><div class="kpi-title">Vencido 31 - 60 días</div><div class="kpi-value"><asp:Label ID="lblKpi60" runat="server" Text="$ 0,00" /></div><div class="kpi-count"><asp:Label ID="lblKpi60Clientes" runat="server" Text="0 clientes" /></div></div>
            <div class='kpi-card kpi-red <%= CssKpiActivo("61-90") %>'><asp:LinkButton ID="btnKpi90" runat="server" Text="Filtrar vencidos de sesenta y uno a noventa días" CssClass="kpi-filter-hit" CommandArgument="61-90" OnCommand="KpiFiltro_Command" aria-label="Filtrar vencidos de sesenta y uno a noventa días" /><div class="kpi-title">Vencido 61 - 90 días</div><div class="kpi-value"><asp:Label ID="lblKpi90" runat="server" Text="$ 0,00" /></div><div class="kpi-count"><asp:Label ID="lblKpi90Clientes" runat="server" Text="0 clientes" /></div></div>
            <div class='kpi-card kpi-purple <%= CssKpiActivo("90+") %>'><asp:LinkButton ID="btnKpiOlder" runat="server" Text="Filtrar vencidos de más de noventa días" CssClass="kpi-filter-hit" CommandArgument="90+" OnCommand="KpiFiltro_Command" aria-label="Filtrar vencidos de más de noventa días" /><div class="kpi-title">Más de 90 días</div><div class="kpi-value"><asp:Label ID="lblKpiOlder" runat="server" Text="$ 0,00" /></div><div class="kpi-count"><asp:Label ID="lblKpiOlderClientes" runat="server" Text="0 clientes" /></div></div>
            <div class='kpi-card kpi-blue <%= CssKpiActivo("COBRADO") %>'><asp:LinkButton ID="btnKpiCollected" runat="server" Text="Filtrar cobros pendientes de facturar" CssClass="kpi-filter-hit" CommandArgument="COBRADO" OnCommand="KpiFiltro_Command" aria-label="Filtrar cobros pendientes de facturar" /><div class="kpi-title">Cobrado pendiente de facturar</div><div class="kpi-value"><asp:Label ID="lblKpiCollected" runat="server" Text="$ 0,00" /></div><div class="kpi-count"><asp:Label ID="lblKpiCollectedClientes" runat="server" Text="0 clientes" /></div></div>
        </section>

        <section class="cartera-card filter-card" aria-label="Filtros de cartera" data-filtros-auto="1">
            <div class="filter-grid">
                <div><label class="cartera-label" for="<%= txtCliente.ClientID %>">Buscar cliente</label><asp:TextBox ID="txtCliente" runat="server" CssClass="cartera-input" placeholder="Cliente, RUC o cédula" /><asp:Literal ID="litClientesDatalist" runat="server" /></div>
                <div><label class="cartera-label" for="<%= txtIdentificacion.ClientID %>">Identificación</label><asp:TextBox ID="txtIdentificacion" runat="server" CssClass="cartera-input" /></div>
                <div><label class="cartera-label" for="<%= ddlAntiguedad.ClientID %>">Antigüedad</label><asp:DropDownList ID="ddlAntiguedad" runat="server" CssClass="cartera-input"><asp:ListItem Value="">Todas</asp:ListItem><asp:ListItem Value="VIGENTE">Vigente</asp:ListItem><asp:ListItem Value="1-30">0 - 30 días</asp:ListItem><asp:ListItem Value="31-60">31 - 60 días</asp:ListItem><asp:ListItem Value="61-90">61 - 90 días</asp:ListItem><asp:ListItem Value="90+">Más de 90 días</asp:ListItem></asp:DropDownList></div>
                <div><label class="cartera-label" for="<%= ddlEstado.ClientID %>">Estado</label><asp:DropDownList ID="ddlEstado" runat="server" CssClass="cartera-input"><asp:ListItem Value="">Todos</asp:ListItem><asp:ListItem>PENDIENTE</asp:ListItem><asp:ListItem>EN_GESTION</asp:ListItem><asp:ListItem>PROMESA_ACTIVA</asp:ListItem><asp:ListItem>PROMESA_INCUMPLIDA</asp:ListItem><asp:ListItem>ACUERDO_ACTIVO</asp:ListItem><asp:ListItem>ACUERDO_INCUMPLIDO</asp:ListItem><asp:ListItem>SUSPENDIDO</asp:ListItem><asp:ListItem>COBRADO_PARCIAL</asp:ListItem><asp:ListItem>DISPUTA</asp:ListItem></asp:DropDownList></div>
                <div><label class="cartera-label" for="<%= ddlTipoCliente.ClientID %>">Tipo de cliente</label><asp:DropDownList ID="ddlTipoCliente" runat="server" CssClass="cartera-input"><asp:ListItem Value="">Todos</asp:ListItem><asp:ListItem Value="NATURAL">Natural</asp:ListItem><asp:ListItem Value="JURIDICA">Jurídica</asp:ListItem></asp:DropDownList></div>
                <div><label class="cartera-label" for="<%= ddlResponsable.ClientID %>">Asesor comercial</label><asp:DropDownList ID="ddlResponsable" runat="server" CssClass="cartera-input" /></div>
            </div>
            <div class="filter-secondary">
                <div><label class="cartera-label" for="<%= ddlMorosidad.ClientID %>">Morosidad</label><asp:DropDownList ID="ddlMorosidad" runat="server" CssClass="cartera-input" /></div>
                <div><label class="cartera-label" for="<%= txtFechaDesde.ClientID %>">Vence desde</label><asp:TextBox ID="txtFechaDesde" runat="server" TextMode="Date" CssClass="cartera-input" /></div>
                <div><label class="cartera-label" for="<%= txtFechaHasta.ClientID %>">Vence hasta</label><asp:TextBox ID="txtFechaHasta" runat="server" TextMode="Date" CssClass="cartera-input" /></div>
                <div class="filter-checks"><asp:CheckBox ID="chkConPromesa" runat="server" Text="Con promesa" /><asp:CheckBox ID="chkConAcuerdo" runat="server" Text="Con acuerdo" /><asp:CheckBox ID="chkSinGestion" runat="server" Text="Sin gestión reciente" /></div>
                <div></div>
                <div class="filter-actions"><asp:Button ID="btnLimpiarFiltros" runat="server" Text="Limpiar" CssClass="cartera-btn secondary" OnClick="btnLimpiarFiltros_Click" /><asp:Button ID="btnFiltrar" runat="server" Text="Aplicar filtros" CssClass="cartera-btn" OnClick="btnFiltrar_Click" data-consultar-auto="1" CausesValidation="false" /></div>
            </div>
        </section>

        <asp:HiddenField ID="hfVistaCartera" runat="server" ClientIDMode="Static" Value="clientes" />
        <uc:VentasBaja ID="bandejaBajas" runat="server" Visible="false" />
        <asp:Panel ID="pnlCarteraActiva" runat="server">
        <div class="work-layout<%= VerSolicitudes ? " vista-solicitudes" : string.Empty %>">
            <section class="cartera-card list-card">
                <div class="list-toolbar">
                    <nav class="list-tabs" aria-label="Bandejas de cartera">
                        <a href="#carteraListaClientes" class="list-tab" aria-current="<%= VerSolicitudes ? "false" : "true" %>" onclick="carteraVista(this,'clientes'); return false;">Clientes que requieren gestión</a>
                        <% if (pnlSolicitudesCobranza.Visible) { %>
                        <a href="#<%= pnlSolicitudesCobranza.ClientID %>" class="list-tab" aria-current="<%= VerSolicitudes ? "true" : "false" %>" onclick="carteraVista(this,'solicitudes'); return false;">Solicitudes pendientes de aceptación</a>
                        <% } %>
                    </nav>
                    <asp:Label ID="lblResultados" runat="server" CssClass="list-count list-count-clientes" />
                    <asp:Label ID="lblTotalSolicitudes" runat="server" CssClass="list-count list-count-solicitudes" />
                </div>
                <div id="carteraListaClientes" class="grid-wrap">
                    <asp:GridView ID="gvCartera" runat="server" AutoGenerateColumns="False" DataKeyNames="IdCliente" CssClass="cartera-grid" AllowPaging="true" PageSize="12" EmptyDataText="No se encontraron clientes con los filtros seleccionados." OnRowCommand="gvCartera_RowCommand" OnPageIndexChanging="gvCartera_PageIndexChanging">
                        <PagerSettings Mode="NumericFirstLast" FirstPageText="‹" LastPageText="›" PageButtonCount="4" /><PagerStyle CssClass="cartera-pager" HorizontalAlign="Center" />
                        <Columns>
                            <asp:TemplateField HeaderText="Prioridad"><ItemTemplate><span class='priority <%# Eval("NivelPrioridad") %>'><%# Eval("NivelPrioridad") %></span></ItemTemplate></asp:TemplateField>
                            <asp:TemplateField HeaderText="Cliente"><ItemTemplate><span class="client-name"><%# System.Web.HttpUtility.HtmlEncode(Convert.ToString(Eval("Cliente"))) %></span><span class="client-id"><%# System.Web.HttpUtility.HtmlEncode(Convert.ToString(Eval("Identificacion"))) %></span></ItemTemplate></asp:TemplateField>
                            <asp:TemplateField HeaderText="Tipo"><ItemTemplate><span class="type-pill"><%# System.Web.HttpUtility.HtmlEncode(Convert.ToString(Eval("TipoCliente"))) %></span></ItemTemplate></asp:TemplateField>
                            <asp:BoundField DataField="SaldoActual" HeaderText="Saldo actual" DataFormatString="{0:C2}" ItemStyle-CssClass="money" />
                            <asp:BoundField DataField="FechaVencimiento" HeaderText="Vencimiento" DataFormatString="{0:dd/MM/yyyy}" NullDisplayText="-" />
                            <asp:BoundField DataField="DiasMora" HeaderText="Días mora" ItemStyle-CssClass="days" />
                            <asp:TemplateField HeaderText="Estado"><ItemTemplate><span class='bucket <%# CssRango(Eval("RangoAntiguedad")) %>'><%# TextoRango(Eval("RangoAntiguedad")) %></span></ItemTemplate></asp:TemplateField>
                            <asp:BoundField DataField="ResponsableCobranza" HeaderText="Asesor" />
                            <asp:BoundField DataField="ServiciosPendientes" HeaderText="Servicios" />
                            <asp:TemplateField HeaderText="Detalle"><ItemTemplate><asp:LinkButton ID="btnDetalle" runat="server" Text="⋯" ToolTip="Ver detalle del cliente" CommandName="SeleccionarCliente" CommandArgument='<%# Eval("IdCliente") + "|" + Eval("IdDocumentoCartera") %>' CssClass="dots-btn" /></ItemTemplate></asp:TemplateField>
                        </Columns>
                    </asp:GridView>
                </div>
                <asp:Panel ID="pnlSolicitudesCobranza" runat="server" CssClass="cartera-lista-solicitudes">
                    <p class="solicitudes-ayuda">Las ventas se incorporan a cartera cuando Cobranza acepta la solicitud.</p>
                    <div class="grid-wrap">
                        <asp:GridView ID="gvSolicitudesCobranza" runat="server" AutoGenerateColumns="False" DataKeyNames="IdSolicitud"
                            CssClass="cartera-grid" AllowPaging="true" PageSize="12" EmptyDataText="No hay solicitudes pendientes de aceptación."
                            OnRowCommand="gvSolicitudesCobranza_RowCommand" OnPageIndexChanging="gvSolicitudesCobranza_PageIndexChanging">
                            <PagerSettings Mode="NumericFirstLast" FirstPageText="‹" LastPageText="›" PageButtonCount="4" /><PagerStyle CssClass="cartera-pager" HorizontalAlign="Center" />
                            <Columns>
                                <asp:BoundField DataField="Proceso" HeaderText="Proceso" />
                                <asp:TemplateField HeaderText="Cliente"><ItemTemplate><span class="client-name"><%#: Eval("Cliente") %></span></ItemTemplate></asp:TemplateField>
                                <asp:BoundField DataField="Servicio" HeaderText="Servicio" />
                                <asp:BoundField DataField="Saldo" HeaderText="Saldo al envío" DataFormatString="{0:C2}" ItemStyle-CssClass="money" />
                                <asp:BoundField DataField="FechaLimiteCobroComercial" HeaderText="Límite comercial" DataFormatString="{0:dd/MM/yyyy HH:mm}" />
                                <asp:BoundField DataField="FechaEnvio" HeaderText="Enviada" DataFormatString="{0:dd/MM/yyyy HH:mm}" />
                                <asp:BoundField DataField="ComentarioComercial" HeaderText="Comentario comercial" />
                                <asp:TemplateField HeaderText="Respuesta">
                                    <ItemTemplate>
                                        <asp:TextBox ID="txtComentarioRespuestaCobranza" runat="server" TextMode="MultiLine" Rows="2" MaxLength="1500" CssClass="transfer-comment" placeholder="Comentario (obligatorio al devolver)"></asp:TextBox>
                                        <asp:Panel ID="pnlAccionesSolicitudCobranza" runat="server" CssClass="transfer-actions" Visible='<%# PuedeResponderSolicitudCobranza() %>'>
                                            <asp:LinkButton ID="btnAceptarSolicitudCobranza" runat="server" CommandName="AceptarSolicitud" CommandArgument='<%# Eval("IdSolicitud") %>' Text="Aceptar" CssClass="transfer-action" CausesValidation="false"></asp:LinkButton>
                                            <asp:LinkButton ID="btnDevolverSolicitudCobranza" runat="server" CommandName="DevolverSolicitud" CommandArgument='<%# Eval("IdSolicitud") %>' Text="Devolver" CssClass="transfer-action return" CausesValidation="false"></asp:LinkButton>
                                        </asp:Panel>
                                    </ItemTemplate>
                                </asp:TemplateField>
                            </Columns>
                        </asp:GridView>
                    </div>
                </asp:Panel>
            </section>

            <aside class="cartera-card detail-card">
                <asp:HiddenField ID="hfDocumentoSeleccionado" runat="server" /><asp:HiddenField ID="hfClienteSeleccionado" runat="server" /><asp:HiddenField ID="hfAccionSeleccionada" runat="server" /><asp:HiddenField ID="hfTelefonoCliente" runat="server" />
                <div class="detail-head"><div class="detail-avatar">▦</div><div class="detail-client"><strong><asp:Label ID="lblCliente" runat="server" Text="Seleccione un cliente" /></strong><small>RUC / Cédula: <asp:Label ID="lblIdentificacion" runat="server" Text="-" /></small></div></div>
                <div class="detail-tabs">
                    <button type="button" class="detail-tab active" onclick="carteraTab(this,'carteraResumen')">Resumen</button>
                    <button type="button" class="detail-tab" onclick="carteraTab(this,'carteraServicios')">Servicios</button>
                    <button type="button" class="detail-tab" onclick="carteraTab(this,'carteraHistorial')">Historial</button>
                </div>
                <div id="carteraResumen" class="detail-panel active">
                    <div class="summary-grid">
                        <div class="summary-item"><span>Saldo actual</span><strong><asp:Label ID="lblSaldo" runat="server" Text="$ 0,00" /></strong></div>
                        <div class="summary-item"><span>Días de mora</span><strong><asp:Label ID="lblDiasMora" runat="server" Text="0" /></strong></div>
                        <div class="summary-item"><span>Vencimiento más antiguo</span><strong><asp:Label ID="lblVencimiento" runat="server" Text="-" /></strong></div>
                        <div class="summary-item"><span>Estado</span><strong><asp:Label ID="lblMorosidad" runat="server" Text="-" /></strong></div>
                        <div class="summary-item"><span>Tipo de cliente</span><strong><asp:Label ID="lblTipoClienteDetalle" runat="server" Text="-" /></strong></div>
                        <div class="summary-item"><span>Servicios a cobrar</span><strong><asp:Label ID="lblTotalServicios" runat="server" Text="0" /></strong></div>
                        <div class="summary-item"><span>Asesor comercial</span><strong><asp:Label ID="lblResponsableDetalle" runat="server" Text="-" /></strong></div>
                        <div class="summary-item"><span>Última gestión</span><strong><asp:Label ID="lblUltimaGestion" runat="server" Text="-" /></strong></div>
                    </div>
                    <div class="contact-links-hidden" aria-hidden="true"><asp:HyperLink ID="hlTelefono" runat="server" Text="Llamar" Target="_blank" /><asp:HyperLink ID="hlWhatsapp" runat="server" Text="WhatsApp" Target="_blank" /><asp:HyperLink ID="hlCorreo" runat="server" Text="Correo" Target="_blank" /><asp:HyperLink ID="hlEstadoCuenta" runat="server" Text="Estado de cuenta" /><asp:HyperLink ID="hlRegistrarPago" runat="server" Text="Registrar pago" /></div>
                    <div class="detail-action-block">
                        <strong>Acciones de cobranza</strong>
                        <p>Llama, escribe, registra acuerdos, programa recordatorios o procesa un cobro desde un solo flujo.</p>
                        <asp:Button ID="btnAbrirAcciones" runat="server" Text="Ir a acciones  →" CssClass="cartera-btn full" OnClick="btnAbrirAcciones_Click" />
                    </div>
                </div>
                <div id="carteraServicios" class="detail-panel">
                    <div class="detail-section-title">Servicios a cobrar</div>
                    <asp:GridView ID="gvDocumentosCliente" runat="server" AutoGenerateColumns="False" CssClass="mini-grid" EmptyDataText="No hay servicios pendientes." OnRowDataBound="gvDocumentosCliente_RowDataBound"><Columns><asp:BoundField DataField="NumeroDocumento" HeaderText="Servicio" /><asp:BoundField DataField="MontoOriginal" HeaderText="Valor" DataFormatString="{0:C2}" /><asp:BoundField DataField="SaldoPendiente" HeaderText="Restante" DataFormatString="{0:C2}" /><asp:BoundField DataField="FechaVencimiento" HeaderText="Vence" DataFormatString="{0:dd/MM/yyyy}" /></Columns></asp:GridView>
                </div>
                <div id="carteraHistorial" class="detail-panel">
                    <div class="detail-section-title">Historial de gestiones</div>
                    <asp:Repeater ID="rpHistorial" runat="server"><ItemTemplate><article class="history-item"><strong><%# System.Web.HttpUtility.HtmlEncode(Convert.ToString(Eval("TipoGestion"))) %> · <%# System.Web.HttpUtility.HtmlEncode(Convert.ToString(Eval("Resultado"))) %></strong><time><%# Eval("FechaGestion", "{0:dd/MM/yy HH:mm}") %></time><p><%# System.Web.HttpUtility.HtmlEncode(Convert.ToString(Eval("Observacion"))) %></p><span class="history-next"><%# FormatearProximaGestion(Eval("ProximaFechaGestion")) %></span></article></ItemTemplate></asp:Repeater>
                    <asp:Label ID="lblHistorialVacio" runat="server" CssClass="empty-detail" Text="Aún no existen gestiones registradas para este cliente." />
                </div>
            </aside>
        </div>

        </asp:Panel>
        <asp:Panel ID="pnlActionModal" runat="server" Visible="false" CssClass="modal-mask">
            <div class="action-modal" role="dialog" aria-modal="true" aria-labelledby="modalActionTitle">
                <div class="modal-head"><div><h2 id="modalActionTitle">Acciones para: <asp:Label ID="lblClienteAccion" runat="server" /></h2><p>Selecciona una acción y registra el resultado de la gestión.</p></div><asp:Button ID="btnCerrarAcciones" runat="server" Text="×" CssClass="modal-close" OnClick="btnCerrarAcciones_Click" CausesValidation="false" /></div>
                <div class="cartera-modal-body">
                    <asp:Panel ID="pnlSeleccionAccion" runat="server">
                        <div class="detail-section-title">Seleccionar acción</div>
                        <div class="action-options">
                            <asp:LinkButton runat="server" CssClass="action-option" CommandArgument="LLAMADA" OnCommand="Accion_Command"><span class="action-icon">☎</span>Llamar</asp:LinkButton>
                            <asp:LinkButton runat="server" CssClass="action-option" CommandArgument="WHATSAPP" OnCommand="Accion_Command"><span class="action-icon">◉</span>Mensaje WhatsApp</asp:LinkButton>
                            <asp:LinkButton runat="server" CssClass="action-option" CommandArgument="CORREO" OnCommand="Accion_Command"><span class="action-icon">✉</span>Enviar correo</asp:LinkButton>
                            <asp:LinkButton ID="btnAccionSuspension" runat="server" CssClass="action-option" CommandArgument="SUSPENSION" OnCommand="Accion_Command"><span class="action-icon">Ⅱ</span>Suspender servicio</asp:LinkButton>
                            <asp:LinkButton runat="server" CssClass="action-option" CommandArgument="ACUERDO" OnCommand="Accion_Command"><span class="action-icon">◇</span>Acuerdo de pago</asp:LinkButton>
                            <asp:LinkButton runat="server" CssClass="action-option" CommandArgument="RECORDATORIO" OnCommand="Accion_Command"><span class="action-icon">♧</span>Generar recordatorio</asp:LinkButton>
                            <asp:LinkButton runat="server" CssClass="action-option" CommandArgument="ESTADO_CUENTA" OnCommand="Accion_Command"><span class="action-icon">▤</span>Enviar estado de cuenta</asp:LinkButton>
                            <asp:LinkButton ID="btnAccionFacturar" runat="server" CssClass="action-option" CommandArgument="REGISTRAR_PAGO" OnCommand="Accion_Command"><span class="action-icon">▣</span>Facturar cobro / registrar pago</asp:LinkButton>
                        </div>
                    </asp:Panel>
                    <asp:Panel ID="pnlRegistroAccion" runat="server" Visible="false">
                        <div class="selected-action"><span>Acción seleccionada: <asp:Label ID="lblAccionSeleccionada" runat="server" /></span><asp:LinkButton ID="btnCambiarAccion" runat="server" Text="Cambiar" OnClick="btnCambiarAccion_Click" /></div>
                        <div class="modal-document"><label class="cartera-label" for="<%= ddlDocumentoAccion.ClientID %>">Servicio relacionado</label><asp:DropDownList ID="ddlDocumentoAccion" runat="server" CssClass="cartera-input" /></div>
                        <asp:Panel ID="pnlNumeroLlamada" runat="server" Visible="false" CssClass="call-number-card">
                            <span>Número telefónico del cliente</span>
                            <strong><asp:Label ID="lblNumeroLlamada" runat="server" /></strong>
                            <small>Márcalo manualmente desde tu celular personal. El sistema no intentará abrir ninguna aplicación de llamadas.</small>
                        </asp:Panel>
                        <asp:HyperLink ID="hlEjecutarCanal" runat="server" CssClass="channel-link" Visible="false" Target="_blank" />
                        <uc:AccionesCobranza ID="accionesCobranza" runat="server" />
                        <div class="modal-actions"><asp:Button ID="btnCancelarAccion" runat="server" Text="Cancelar" CssClass="cartera-btn secondary" OnClick="btnCerrarAcciones_Click" CausesValidation="false" /><asp:Button ID="btnGuardarAccion" runat="server" Text="Guardar gestión" CssClass="cartera-btn" OnClick="btnGuardarAccion_Click" /></div>
                    </asp:Panel>
                </div>
            </div>
        </asp:Panel>
        <style type="text/css">
            /* Se declara al final para prevalecer sobre Bootstrap, Telerik y los temas globales del master. */
            html body .cartera-page .detail-card .detail-tabs > button.detail-tab,
            html body .cartera-page .detail-card .detail-tabs > button.detail-tab:focus,
            html body .cartera-page .detail-card .detail-tabs > button.detail-tab:active,
            html body .cartera-page .detail-card .detail-tabs > button.detail-tab:visited {
                border: 1px solid rgba(255,255,255,.2) !important;
                background-color: #0b42bf !important;
                background-image: linear-gradient(180deg,#0f4fd8 0%,#0b42bf 58%,#07308f 100%) !important;
                color: #ffffff !important;
                box-shadow: 0 5px 12px rgba(7,48,143,.25) !important;
                text-decoration: none !important;
                filter: none !important;
            }
            html body .cartera-page .detail-card .detail-tabs > button.detail-tab:hover {
                border-color: #8ab0ff !important;
                background-color: #0d57f2 !important;
                background-image: linear-gradient(180deg,#2d73ff 0%,#0d57f2 100%) !important;
                color: #ffffff !important;
                box-shadow: 0 7px 16px rgba(13,87,242,.32) !important;
                filter: none !important;
            }
            html body .cartera-page .detail-card .detail-tabs > button.detail-tab.active,
            html body .cartera-page .detail-card .detail-tabs > button.detail-tab.active:hover {
                border-color: #a9c4ff !important;
                background-color: #0d57f2 !important;
                background-image: linear-gradient(180deg,#2d73ff 0%,#0d57f2 100%) !important;
                color: #ffffff !important;
            }
        </style>
    </div>
</asp:Content>
