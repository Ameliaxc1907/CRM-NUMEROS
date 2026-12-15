<%@ Page Title="Gestión de cartera" Language="C#" MasterPageFile="~/Site1.Master" AutoEventWireup="true" CodeBehind="GestionCartera.aspx.cs" Inherits="AspxMvc.GestionTributaria.Cobranza.GestionCartera" %>
<%@ Register Src="~/Controls/AccionesCobranza.ascx" TagPrefix="uc" TagName="AccionesCobranza" %>
<%@ Register Src="~/GestionTributaria/VentasBaja.ascx" TagPrefix="uc" TagName="VentasBaja" %>

<asp:Content ID="Content1" ContentPlaceHolderID="head" runat="server">
    <style>
        :root { --cartera-blue:#075ccf; --cartera-navy:#0b2c5f; --cartera-border:#dce6f2; --cartera-muted:#667892; --cartera-bg:#f5f8fc; }
        .cartera-page { padding:14px 18px; color:#13233b; background:var(--cartera-bg); min-height:calc(100vh - 130px); font-size:13.5px; }
        .cartera-head { display:flex; align-items:center; gap:11px; margin-bottom:12px; }
        .cartera-page-icon { display:flex; width:38px; height:38px; align-items:center; justify-content:center; border-radius:9px; border:1px solid #c9dcf8; background:#eaf2ff; color:#075ccf; flex-shrink:0; }
        .cartera-page-icon svg, .cartera-page-icon svg * { width:18px; height:18px; stroke:currentColor !important; fill:none !important; stroke-width:2; stroke-linecap:round; stroke-linejoin:round; }
        .cartera-breadcrumb { color:#5d7190; font-size:11px; font-weight:800; margin-bottom:2px; }
        .cartera-head h1 { margin:0; color:#102b58; font-size:21px; line-height:1.15; font-weight:900; }
        .cartera-head p { margin:3px 0 0; color:#64748b; font-size:12px; }
        .cartera-note,.cartera-message { display:block; padding:9px 12px; border-radius:8px; margin-bottom:10px; font-size:12px; }
        .cartera-note { background:#fff8db; color:#6b5a09; border:1px solid #ecd46b; }
        .cartera-message { background:#ecfdf3; color:#17633c; border:1px solid #a7e1bd; }
        .solicitudes-ayuda { margin:0; padding:12px 16px; color:var(--cartera-muted); font-size:12px; }
        .transfer-comment { width:100%; min-width:210px; box-sizing:border-box; padding:8px; border:1px solid #b8c9dd; border-radius:6px; resize:vertical; }
        .transfer-actions { display:flex; gap:6px; margin-top:6px; }
        .transfer-action { display:inline-block; padding:8px 11px; border-radius:6px; background:#168454; color:#fff !important; font-weight:900; text-decoration:none !important; }
        .transfer-action.return { background:#b35b14; }

        .kpi-grid { display:grid; grid-template-columns:repeat(4,minmax(0,1fr)); gap:10px; margin-bottom:8px; }
        .kpi-card { min-height:72px; padding:11px 14px; border:1px solid var(--cartera-border); border-left:4px solid currentColor; border-radius:10px; background:#fff; box-shadow:0 2px 8px rgba(15,43,84,.05); position:relative; overflow:hidden; cursor:pointer; transition:transform .15s ease,box-shadow .15s ease,border-color .15s ease; }
        .kpi-card:hover { transform:translateY(-2px); box-shadow:0 6px 16px rgba(15,43,84,.1); }
        .kpi-card.kpi-active { outline:2px solid currentColor; outline-offset:1px; box-shadow:0 6px 18px rgba(15,43,84,.12); background:#fafcff; }
        .kpi-filter-hit { position:absolute; inset:0; z-index:5; display:block; overflow:hidden; border-radius:9px; color:transparent !important; font-size:0 !important; text-decoration:none !important; }
        .kpi-filter-hit:focus { outline:2px solid #102b58; outline-offset:-4px; }
        .kpi-title { font-size:11.5px; line-height:1.25; font-weight:800; color:currentColor; margin:0; }
        .kpi-value { margin-top:3px; font-size:21px; line-height:1.15; font-weight:900; color:#102b58; }
        .kpi-count { margin-top:3px; font-size:11px; color:#64748b; font-weight:700; }
        .kpi-total { color:#075ccf; } .kpi-green { color:#1f9d55; } .kpi-orange { color:#d97706; }
        .kpi-red { color:#dc2626; } .kpi-purple { color:#6d28d9; } .kpi-blue { color:#2563eb; }
        .kpi-cyan { color:#0284c7; } .kpi-rose { color:#be123c; }

        .kpi-secondary-details { margin-bottom:10px; border:1px solid var(--cartera-border); border-radius:9px; background:#fff; }
        .kpi-secondary-summary { display:flex; align-items:center; justify-content:space-between; gap:10px; padding:7px 14px; color:#475569; font-size:12px; font-weight:800; cursor:pointer; list-style:none; user-select:none; }
        .kpi-secondary-summary::-webkit-details-marker { display:none; }
        .kpi-secondary-summary:hover { color:#075ccf; background:#f8fbff; border-radius:9px; }
        .kpi-secondary-chevron { font-size:11px; color:#64748b; transition:transform .15s ease; }
        .kpi-secondary-details[open] .kpi-secondary-chevron { transform:rotate(180deg); }
        .kpi-secondary-grid { display:grid; grid-template-columns:repeat(auto-fit,minmax(175px,1fr)); gap:8px; padding:8px 12px 12px; border-top:1px solid #edf2f8; }
        .kpi-mini-card { position:relative; display:flex; align-items:center; justify-content:space-between; gap:8px; padding:8px 10px; border:1px solid #e2e8f0; border-left:3px solid currentColor; border-radius:8px; background:#fafcff; cursor:pointer; transition:background .15s ease,border-color .15s ease; }
        .kpi-mini-card:hover { background:#f1f6ff; }
        .kpi-mini-card.kpi-active { outline:2px solid currentColor; background:#eef5ff; }
        .kpi-mini-title { font-size:11px; font-weight:800; color:currentColor; line-height:1.25; }
        .kpi-mini-sub { font-size:10.5px; color:#64748b; font-weight:600; margin-top:1px; }
        .kpi-mini-val { font-size:13.5px; font-weight:900; color:#102b58; white-space:nowrap; }

        .cartera-card { border:1px solid var(--cartera-border); border-radius:10px; background:#fff; box-shadow:0 2px 10px rgba(16,43,88,.04); }
        .filter-card { padding:12px 14px; margin-bottom:12px; }
        .filter-primary { display:grid; grid-template-columns:2.2fr 1.1fr 1.1fr 1fr auto; gap:10px; align-items:end; }
        .filter-advanced { margin-top:12px; padding-top:12px; border-top:1px solid #edf2f8; }
        .filter-advanced.is-collapsed { display:none; }
        .filter-secondary { display:grid; grid-template-columns:repeat(5,minmax(0,1fr)); gap:10px; align-items:end; }
        .filter-tertiary { display:flex; flex-wrap:wrap; align-items:center; justify-content:space-between; gap:10px; margin-top:10px; padding-top:10px; border-top:1px solid #f1f5f9; }
        .cartera-label { display:block; margin-bottom:4px; color:#516782; font-size:11px; font-weight:800; text-transform:uppercase; letter-spacing:.02em; }
        .cartera-input { width:100%; min-height:36px; border:1px solid #c5d4e6; border-radius:7px; padding:6px 10px; background:#fff; color:#21324a; box-sizing:border-box; font-size:13px; }
        .cartera-input:focus { outline:0; border-color:#6ca4ed; box-shadow:0 0 0 3px rgba(7,92,207,.09); }
        .filter-checks { display:flex; gap:14px; align-items:center; min-height:36px; color:#405671; font-size:12px; font-weight:700; white-space:nowrap; }
        .filter-actions { display:flex; gap:7px; align-items:center; }
        .cartera-btn { min-height:36px; padding:7px 14px; border:1px solid transparent; border-radius:7px; background:var(--cartera-blue); color:#fff; font-size:12.5px; font-weight:800; cursor:pointer; white-space:nowrap; }
        .cartera-btn:hover { background:#064eae; }
        .cartera-btn.secondary { border-color:#cbd9ea; background:#fff; color:#49617f; }
        .cartera-btn.secondary:hover { background:#f8fafc; border-color:#94a3b8; }
        .cartera-btn.active-toggle { border-color:#78acec; background:#eef5ff; color:#075ccf; }
        .cartera-btn.full { width:100%; min-height:40px; font-size:13px; }

        .work-layout { display:grid; grid-template-columns:minmax(0,1fr) minmax(370px,410px); gap:12px; align-items:start; }
        .work-layout.vista-solicitudes { grid-template-columns:minmax(0,1fr); }
        .work-layout.vista-solicitudes .detail-card,
        .work-layout.vista-solicitudes #carteraListaClientes,
        .work-layout.vista-solicitudes .list-count-clientes,
        .work-layout:not(.vista-solicitudes) .cartera-lista-solicitudes,
        .work-layout:not(.vista-solicitudes) .list-count-solicitudes { display:none; }
        .list-card { min-width:0; overflow:hidden; }
        .list-toolbar { display:flex; align-items:center; justify-content:space-between; gap:12px; min-height:46px; padding:0 14px; border-bottom:1px solid #e6edf6; }
        .list-tabs { display:flex; flex-wrap:wrap; align-self:stretch; column-gap:16px; }
        .list-tab { display:flex; align-items:center; min-height:45px; padding:6px 0; border-bottom:3px solid transparent; color:#536b86; font-size:13.5px; font-weight:800; text-decoration:none; }
        .list-tab:hover { color:#164c96; text-decoration:none; }
        .list-tab[aria-current="true"] { border-bottom-color:var(--cartera-blue); color:#164c96; }
        .list-tab:focus-visible { outline:2px solid var(--cartera-blue); outline-offset:-2px; }
        .list-count { color:#75869c; font-size:12.5px; font-weight:800; white-space:nowrap; }
        .grid-wrap { overflow-x:auto; }
        .cartera-grid { width:100%; min-width:680px; border-collapse:collapse; }
        .cartera-grid th,.cartera-grid td { padding:9px 9px; border-bottom:1px solid #e6edf5; vertical-align:middle; font-size:12.5px; line-height:1.3; }
        .cartera-grid th { padding-top:9px; padding-bottom:9px; background:#f8fafd; color:#5e718b; text-align:left; font-size:10.5px; font-weight:800; text-transform:uppercase; white-space:nowrap; }
        .cartera-grid tr:hover td { background:#f8fbff; }
        .cartera-grid tr.cartera-row-selected td { background:#eef5ff; border-bottom-color:#bfd6f6; }
        .cartera-grid tr.cartera-row-selected td:first-child { box-shadow:inset 4px 0 0 #075ccf; }
        .client-name { display:block; min-width:170px; max-width:250px; color:#17365f; font-size:12.5px; line-height:1.3; font-weight:800; }
        .client-id { display:block; margin-top:2px; color:#64748b; font-size:11px; }
        .client-meta-row { display:flex; flex-wrap:wrap; align-items:center; gap:5px; margin-top:3px; }
        .client-note { display:block; margin-top:3px; color:#475569; font-size:11px; line-height:1.3; max-width:230px; }
        .timer-pill { display:inline-flex; align-items:center; gap:4px; padding:2px 7px; border-radius:5px; font-size:10.5px; font-weight:800; }
        .timer-pill.timer-due { background:#fee2e2; color:#b91c1c; border:1px solid #fecaca; }
        .timer-pill.timer-upcoming { background:#dbeafe; color:#1d4ed8; border:1px solid #bfdbfe; }
        .services-summary { display:block; max-width:200px; color:#334155; font-size:11.5px; line-height:1.3; font-weight:600; }
        .services-count-pill { display:inline-block; margin-top:3px; padding:1px 6px; border-radius:999px; background:#eff6ff; color:#1d4ed8; font-size:10.5px; font-weight:800; }
        .writes-pill { display:inline-block; margin-top:3px; padding:1px 6px; border-radius:999px; background:#e0f2fe; color:#0369a1; font-size:10px; font-weight:800; white-space:nowrap; }
        .estado-pill { display:inline-flex; align-items:center; padding:3px 8px; border-radius:6px; font-size:11px; font-weight:800; white-space:nowrap; }
        .estado-pill.estado-neutral { background:#f1f5f9; color:#334155; }
        .estado-pill.estado-progress { background:#e0f2fe; color:#0369a1; }
        .estado-pill.estado-ok { background:#dcfce7; color:#166534; }
        .estado-pill.estado-alert { background:#fee2e2; color:#b91c1c; }
        .quick-links-grid { display:grid; grid-template-columns:repeat(2,minmax(0,1fr)); gap:7px; margin-bottom:8px; }
        .quick-link-btn { display:inline-flex; align-items:center; justify-content:center; min-height:33px; padding:5px 10px; border:1px solid #c5d6ea; border-radius:7px; background:#fff; color:#0d51b8 !important; font-size:11.5px; font-weight:800; text-decoration:none !important; text-align:center; white-space:nowrap; }
        .quick-link-btn:hover { background:#eef5ff; border-color:#78acec; }
        .quick-link-btn.cob-link-disabled { opacity:.5; pointer-events:none; cursor:not-allowed; }
        .mini-grid-wrap { overflow-x:auto; max-width:100%; }
        .mini-svc-name { display:block; font-weight:800; color:#17365f; font-size:11.5px; }
        .mini-svc-doc { display:block; color:#64748b; font-size:10.5px; }
        .mini-svc-det { display:block; color:#475569; font-size:10.5px; margin-top:2px; }
        .money { color:#153963; font-weight:900; white-space:nowrap; font-variant-numeric:tabular-nums; }
        .days { color:#dc2626; font-weight:800; white-space:nowrap; }
        .days-sub { display:block; color:#64748b; font-size:10.5px; font-weight:600; margin-top:1px; }
        .priority { display:inline-flex; align-items:center; padding:2px 6px; border-radius:4px; font-size:10px; font-weight:800; }
        .priority.CRITICO { background:#ffe6e9; color:#bd2532; } .priority.ALTO { background:#fff0dc; color:#c46a0b; }
        .priority.MEDIO { background:#e9f1ff; color:#2766bf; } .priority.BAJO { background:#e8f8ee; color:#278349; }
        .bucket { display:inline-flex; padding:6px 9px; border-radius:6px; font-size:11px; font-weight:900; white-space:nowrap; }
        .bucket.bucket-current { background:#e9f8ee; color:#278349; } .bucket.bucket-30 { background:#eef8e8; color:#4c8c32; }
        .bucket.bucket-60 { background:#fff1df; color:#d47712; } .bucket.bucket-90 { background:#ffe9e7; color:#d24b43; }
        .bucket.bucket-older { background:#efe8ff; color:#7650bd; }
        .type-pill { display:inline-block; padding:5px 8px; border-radius:5px; background:#f0ecff; color:#6b4eae; font-size:11px; font-weight:900; }
        .client-name-link { display:block; font-size:13.5px; font-weight:800; color:#152c4a; text-decoration:none; cursor:pointer; }
        .client-name-link:hover { color:#075ccf; text-decoration:underline; }
        .detail-card.detail-updated { animation:carteraDetailFlash .95s ease; }
        @keyframes carteraDetailFlash { 0% { box-shadow:0 0 0 3px rgba(7,92,207,.38),0 10px 26px rgba(16,43,88,.14); } 100% { box-shadow:0 2px 10px rgba(16,43,88,.04); } }
        .cartera-pager { padding:10px; text-align:center; }
        .cartera-pager a,.cartera-pager span { display:inline-block; min-width:28px; margin:0 2px; padding:5px; border:1px solid #d4dfed; border-radius:5px; color:#2560ac; font-size:12px; text-decoration:none; }
        .cartera-pager span { background:var(--cartera-blue); color:#fff; border-color:var(--cartera-blue); }

        .detail-card { position:sticky; top:12px; overflow:hidden; }
        .detail-card.accion-abierta { position:static; overflow:visible; }
        .detail-head { display:flex; align-items:flex-start; justify-content:space-between; gap:10px; padding:13px 14px 10px; }
        .detail-avatar { width:36px; height:36px; border-radius:8px; background:#eaf2ff; color:#155fbf; display:flex; align-items:center; justify-content:center; font-size:18px; flex-shrink:0; }
        .detail-client { flex:1; min-width:0; }
        .detail-client strong { display:block; overflow:hidden; text-overflow:ellipsis; white-space:normal; color:#17365f; font-size:13.5px; line-height:1.3; }
        .detail-client small { display:block; margin-top:2px; color:#71839b; font-size:11px; }
        .detail-tabs { display:grid; grid-template-columns:repeat(3,1fr); gap:6px; padding:0 12px 10px; border-bottom:1px solid #e2eaf4; }
        .detail-card .detail-tab { min-height:34px; padding:6px 4px !important; border:1px solid rgba(255,255,255,.18) !important; border-radius:7px !important; background:linear-gradient(180deg,#0f4fd8 0%,#0b42bf 58%,#07308f 100%) !important; color:#ffffff !important; box-shadow:0 2px 6px rgba(7,48,143,.16) !important; font-size:11.5px !important; font-weight:800 !important; cursor:pointer; }
        .detail-card .detail-tab:hover { background:linear-gradient(180deg,#2d73ff 0%,#0d57f2 100%) !important; }
        .detail-card .detail-tab.active { border-color:#8ab0ff !important; background:linear-gradient(180deg,#2d73ff 0%,#0d57f2 100%) !important; box-shadow:0 3px 9px rgba(13,87,242,.24) !important; }
        .detail-panel { display:none; padding:12px 14px; max-height:580px; overflow:auto; }
        .detail-panel.active { display:block; }
        .summary-grid { display:grid; grid-template-columns:repeat(2,minmax(0,1fr)); gap:7px; }
        .summary-item { padding:7px 9px; border:1px solid #e3ebf4; border-radius:7px; background:#fafcff; box-sizing:border-box; }
        .summary-item span { display:block; color:#64748b; font-size:10px; line-height:1.2; font-weight:800; text-transform:uppercase; }
        .summary-item strong { display:block; margin-top:3px; color:#193a63; font-size:12.5px; line-height:1.25; word-break:break-word; }
        .detail-section-title { margin:10px 0 8px; color:#3b5270; font-size:11.5px; font-weight:800; text-transform:uppercase; }
        .detail-tab-actions { display:flex; gap:8px; margin-bottom:10px; }
        .detail-tab-actions .quick-link-btn { flex:1; }
        .mini-grid { width:100%; border-collapse:collapse; }
        .mini-grid th,.mini-grid td { padding:8px 5px; border-bottom:1px solid #e6edf5; text-align:left; font-size:11.5px; line-height:1.3; }
        .mini-grid th { color:#697d96; font-size:10.5px; text-transform:uppercase; }
        .mini-grid th:nth-child(2),.mini-grid th:nth-child(3),.mini-grid th:nth-child(4),
        .mini-grid td:nth-child(2),.mini-grid td:nth-child(3),.mini-grid td:nth-child(4) { text-align:right; white-space:nowrap; font-variant-numeric:tabular-nums; }
        .mini-grid td:last-child { font-size:10.5px; word-break:break-word; min-width:72px; }
        .mini-grid tr.service-paid td { background:#e9f8ef; color:#177245; font-weight:800; }
        .mini-grid tr.service-partial td { background:#fff3df; color:#a85f00; font-weight:800; }
        .mini-grid tr.service-overdue td { background:#fff0f1; color:#c63d46; font-weight:800; }
        .history-item { position:relative; padding:0 0 12px 17px; border-left:1px solid #dce6f3; }
        .history-item:before { content:""; position:absolute; left:-4px; top:2px; width:7px; height:7px; border-radius:50%; background:#075ccf; }
        .history-item strong { color:#183c68; font-size:12px; } .history-item time { float:right; color:#8390a2; font-size:11px; }
        .history-item p { margin:6px 0; color:#5f7086; font-size:12px; line-height:1.45; } .history-next { color:#167044; font-size:11px; font-weight:900; }
        .empty-detail { color:#71839b; font-size:13px; line-height:1.5; text-align:center; padding:22px 8px; }
        .detail-action-block { margin-top:10px; padding:11px 12px; border:1px solid #ccdcf0; border-radius:9px; background:#f5f9ff; }
        .detail-action-block strong { display:block; color:#173c70; font-size:12.5px; margin-bottom:7px; }
        .detail-action-block .quick-links-grid { margin-top:0; }
        .contact-links-hidden { display:none !important; }
        .call-number-card { margin:2px 0 18px; padding:20px; border:2px solid #2d73ff; border-radius:12px; background:linear-gradient(145deg,#eef5ff 0%,#ffffff 100%); text-align:center; box-shadow:0 8px 22px rgba(13,87,242,.13); }
        .call-number-card span { display:block; color:#54708f; font-size:12px; font-weight:900; text-transform:uppercase; letter-spacing:.04em; }
        .call-number-card strong { display:block; margin:8px 0 5px; color:#07308f; font-size:32px; line-height:1.15; font-weight:950; letter-spacing:.035em; }
        .call-number-card small { display:block; color:#657993; font-size:13px; line-height:1.4; }
        .call-number-card.no-phone { border-color:#d69e2e; background:#fff9e8; }

        .ficha-accion { margin:14px 0; }
        .ficha-accion .action-modal { width:100%; max-height:none; border:1px solid var(--cartera-border); border-radius:10px; box-shadow:none; }
        .ficha-accion .modal-head { padding:12px 14px; }
        .ficha-accion .modal-head h2 { font-size:16px; }
        .ficha-accion .modal-head p { display:none; }
        .ficha-accion .cartera-modal-body { padding:14px !important; }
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
        .cartera-svg, .cartera-svg * { width:17px; height:17px; stroke:currentColor !important; fill:none !important; stroke-width:2; stroke-linecap:round; stroke-linejoin:round; flex-shrink:0; }
        .comm-scope-note { display:block; margin:6px 0 4px; padding:6px 9px; border-radius:6px; background:#fff8db; border:1px solid #ecd46b; color:#6b5a09; font-size:11.5px; font-weight:700; }
        .selected-action { display:flex; align-items:center; justify-content:space-between; gap:12px; padding:14px 16px; margin-bottom:16px; border-radius:9px; background:#eef5ff; color:#154f9a; font-size:14px; font-weight:900; }
        .selected-action a { color:#075ccf; font-size:13px; }
        .modal-document { margin-bottom:16px; }
        .channel-link { display:inline-block; padding:11px 15px; margin-bottom:16px; border-radius:8px; background:#eaf3ff; color:#075ccf; font-size:13px; font-weight:900; text-decoration:none; }
        .modal-actions { display:flex; justify-content:flex-end; gap:10px; margin-top:18px; }

        .comm-quick-block { margin-top:14px; padding:14px 16px; border:1px solid #d5e2f1; border-radius:10px; background:#f8fbff; }
        .comm-quick-head { display:flex; align-items:center; justify-content:space-between; gap:12px; flex-wrap:wrap; margin-bottom:10px; }
        .comm-quick-head strong { color:#163963; font-size:12.5px; text-transform:uppercase; letter-spacing:.03em; }
        .comm-select { width:auto; min-width:250px; max-width:100%; min-height:36px; height:36px; padding:6px 10px; border:1px solid #b8cde6; border-radius:8px; background:#fff; color:#163963; font-size:12.5px; font-weight:700; box-sizing:border-box; }
        .comm-status-line { display:block; margin-bottom:10px; padding:7px 9px; border-radius:7px; background:#edf4ff; color:#154f9a; font-size:11.5px; font-weight:800; line-height:1.35; }
        .comm-preview-head { display:flex; align-items:center; justify-content:space-between; gap:8px; margin:8px 0 6px; }
        .comm-field-label { display:block; margin:0; color:#49617f; font-size:11px; font-weight:900; text-transform:uppercase; letter-spacing:.02em; }
        .comm-preview-hint { color:#64748b; font-size:11px; font-weight:600; }
        .comm-textarea { width:100%; min-height:175px; max-height:260px; overflow-y:auto; padding:10px 12px; border:1px solid #bfd1e6; border-radius:8px; background:#fff; color:#1e293b; font-size:12.5px; line-height:1.5; box-sizing:border-box; resize:vertical; font-family:inherit; }
        .comm-note-textarea { min-height:66px; }
        .comm-copy-status.copy-warning { background:#fff8db; border-color:#ecd46b; color:#6b5a09; }
        .comm-wa-actions { display:flex; flex-wrap:wrap; align-items:center; gap:10px; margin-top:10px; }
        .comm-btn-row { display:grid; grid-template-columns:repeat(2,minmax(0,1fr)); gap:8px; margin-top:8px; }
        .comm-btn-sm { display:inline-flex; align-items:center; justify-content:center; min-height:36px; padding:7px 14px; border:1px solid #b8cde6; border-radius:8px; background:#fff; color:#124b96; font-size:12.5px; font-weight:800; cursor:pointer; text-align:center; text-decoration:none !important; box-sizing:border-box; }
        .comm-btn-sm:hover:not(:disabled) { background:#eef5ff; border-color:#78acec; }
        .comm-btn-sm.wa-link { background:#ecfdf5; border-color:#86efac; color:#166534 !important; }
        .comm-btn-sm.wa-link:hover { background:#dcfce7; border-color:#4ade80; }
        .comm-btn-sm.primary { background:var(--cartera-blue); border-color:var(--cartera-blue); color:#fff; }
        .comm-btn-sm.primary:hover:not(:disabled) { background:#064eae; }
        .comm-btn-sm.danger { background:#fff5f5; border-color:#f3bcbc; color:#b91c1c; }
        .comm-btn-sm.danger:hover:not(:disabled) { background:#fee2e2; }
        .comm-btn-sm:disabled { opacity:.55; cursor:not-allowed; }
        .comm-copy-status { display:none; margin-top:6px; padding:6px 8px; border-radius:6px; background:#ecfdf3; border:1px solid #a7e1bd; color:#17633c; font-size:11.5px; font-weight:700; }
        .comm-timers-grid { display:grid; grid-template-columns:repeat(4,minmax(0,1fr)); gap:6px; margin-top:6px; }
        .comm-timer-btn { min-height:34px; padding:5px 6px; border:1px solid #c5d6ea; border-radius:7px; background:#fff; color:#1e3a5f; font-size:11px; font-weight:800; cursor:pointer; }
        .comm-timer-btn:hover:not(:disabled) { background:#eef5ff; border-color:#78acec; color:#075ccf; }
        .comm-timer-btn.remove { background:#fff5f5; border-color:#f3c4c4; color:#b91c1c; }
        .comm-timer-btn.remove:hover:not(:disabled) { background:#fee2e2; }
        .comm-timer-btn:disabled { opacity:.55; cursor:not-allowed; }

        @media(max-width:1280px){ .kpi-grid{grid-template-columns:repeat(2,1fr)} .filter-primary{grid-template-columns:repeat(2,1fr)} .filter-secondary{grid-template-columns:repeat(3,1fr)} }
        @media(max-width:980px){ .work-layout{grid-template-columns:1fr} .detail-card{position:static} .filter-secondary{grid-template-columns:repeat(2,1fr)} }
        @media(max-width:680px){ .cartera-page{padding:10px} .kpi-grid{grid-template-columns:1fr} .quick-links-grid,.comm-btn-row{grid-template-columns:1fr} .comm-timers-grid{grid-template-columns:repeat(2,1fr)} .filter-primary,.filter-secondary{grid-template-columns:1fr} .filter-checks{white-space:normal;flex-wrap:wrap} .cartera-modal-body{padding:20px 16px 22px !important} .action-options{grid-template-columns:1fr;padding:0} .call-number-card strong{font-size:26px} }
    </style>
    <script type="text/javascript">
        function carteraToggleFiltrosAvanzados(boton) {
            var panel = document.getElementById('pnlFiltrosAvanzados');
            var hf = document.getElementById('<%= hfFiltrosAvanzadosAbiertos.ClientID %>');
            if (!panel) return false;
            var abierto = panel.classList.toggle('is-collapsed') === false;
            if (hf) hf.value = abierto ? '1' : '0';
            if (boton) {
                boton.setAttribute('aria-expanded', abierto ? 'true' : 'false');
                boton.classList.toggle('active-toggle', abierto);
            }
            return false;
        }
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

        function copiarMensajeWhatsappCartera(botonRegistro, registrar) {
            var caja = document.getElementById('<%= txtMensajeWhatsapp.ClientID %>');
            var estado = document.getElementById('spCopyStatus');
            function mostrar(texto, correcto) {
                estado.classList.toggle('copy-warning', !correcto);
                estado.style.display = 'block';
                estado.textContent = texto;
            }
            if (!caja || !caja.value.trim()) {
                mostrar('Escribe un mensaje antes de copiar.', false);
                return false;
            }
            if (registrar) {
                if (botonRegistro.dataset.enviando === '1') return false;
                botonRegistro.dataset.enviando = '1';
            }
            var texto = caja.value;

            function copiarAlternativo() {
                caja.select();
                try { return document.execCommand('copy'); } catch (e) { return false; }
            }
            function terminar(copiado) {
                if (!copiado) {
                    if (registrar) botonRegistro.dataset.enviando = '0';
                    mostrar('No se pudo copiar. Selecciona y copia el texto manualmente.', false);
                    return;
                }
                mostrar('Mensaje copiado.', true);
                if (registrar) {
                    <%= Page.ClientScript.GetPostBackEventReference(btnCopiarRegistrar, string.Empty) %>;
                }
            }
            if (navigator.clipboard && navigator.clipboard.writeText) {
                navigator.clipboard.writeText(texto).then(function () {
                    terminar(true);
                }, function () {
                    terminar(copiarAlternativo());
                });
            } else {
                terminar(copiarAlternativo());
            }
            return false;
        }

        function carteraEvitarDobleClic(boton) {
            if (!boton) return true;
            if (boton.dataset.enviando === '1') return false;
            boton.dataset.enviando = '1';
            window.setTimeout(function () { if (boton) boton.dataset.enviando = '0'; }, 4000);
            return true;
        }

        function carteraConfirmarAccion(boton, mensaje) {
            if (boton && boton.dataset.enviando === '1') return false;
            if (!window.confirm(mensaje)) return false;
            return carteraEvitarDobleClic(boton);
        }

        function carteraConfirmarGuardarModal(boton) {
            if (boton && boton.dataset.enviando === '1') return false;
            var hf = document.getElementById('<%= hfAccionSeleccionada.ClientID %>');
            if (hf && hf.value === 'WHATSAPP') {
                return carteraConfirmarAccion(boton, '¿Confirmas guardar esta gestión de WhatsApp en el historial del cliente?');
            }
            return carteraEvitarDobleClic(boton);
        }
    </script>
</asp:Content>

<asp:Content ID="Content2" ContentPlaceHolderID="MainContent" runat="server">
    <div class="cartera-page">
        <div class="cartera-head">
            <div class="cartera-page-icon" aria-hidden="true"><svg viewBox="0 0 24 24" width="20" height="20" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round"><path d="M21 12V7H5a2 2 0 0 1 0-4h14v4" fill="none"></path><path d="M3 5v14a2 2 0 0 0 2 2h16v-5" fill="none"></path><path d="M18 12a2 2 0 0 0 0 4h4v-4Z" fill="none"></path></svg></div>
            <div>
                <div class="cartera-breadcrumb">Cobranzas&nbsp;&nbsp;/&nbsp;&nbsp;Gestión de cartera</div>
                <h1>Gestión de cartera</h1>
                <p>Prioriza clientes, consulta su deuda consolidada y registra cada acción de cobranza.</p>
            </div>
        </div>
        <asp:Label ID="lblSchemaWarning" runat="server" CssClass="cartera-note" Visible="false"></asp:Label>
        <asp:Label ID="lblMessage" runat="server" CssClass="cartera-message" Visible="false"></asp:Label>

        <asp:HiddenField ID="hfFiltroKpi" runat="server" />
        <section class="kpi-grid" aria-label="Indicadores principales de cartera">
            <div class='kpi-card kpi-total <%= CssKpiActivo("TOTAL") %>'>
                <asp:LinkButton ID="btnKpiTotal" runat="server" Text="Filtrar por total pendiente por cobrar" CssClass="kpi-filter-hit" CommandArgument="TOTAL" OnCommand="KpiFiltro_Command" CausesValidation="false" aria-label="Mostrar toda la cartera por cobrar" />
                <div class="kpi-title">Total pendiente por cobrar</div>
                <div class="kpi-value"><asp:Label ID="lblKpiTotal" runat="server" Text="$ 0,00" /></div>
                <div class="kpi-count"><asp:Label ID="lblKpiTotalClientes" runat="server" Text="0 clientes" /></div>
            </div>
            <div class='kpi-card kpi-orange <%= CssKpiActivo("VENCIDA") %>'>
                <asp:LinkButton ID="btnKpiVencida" runat="server" Text="Filtrar cartera vencida" CssClass="kpi-filter-hit" CommandArgument="VENCIDA" OnCommand="KpiFiltro_Command" CausesValidation="false" aria-label="Filtrar cartera vencida" />
                <div class="kpi-title">Cartera vencida</div>
                <div class="kpi-value"><asp:Label ID="lblKpiVencida" runat="server" Text="$ 0,00" /></div>
                <div class="kpi-count"><asp:Label ID="lblKpiVencidaClientes" runat="server" Text="Saldo en mora (+1 día)" /></div>
            </div>
            <div class='kpi-card kpi-blue'>
                <asp:LinkButton ID="btnKpiClientesGestionar" runat="server" Text="Ver clientes por gestionar" CssClass="kpi-filter-hit" CommandArgument="TOTAL" OnCommand="KpiFiltro_Command" CausesValidation="false" aria-label="Ver todos los clientes por gestionar" />
                <div class="kpi-title">Clientes por gestionar</div>
                <div class="kpi-value"><asp:Label ID="lblKpiClientesGestionar" runat="server" Text="0" /></div>
                <div class="kpi-count"><asp:Label ID="lblKpiClientesGestionarSub" runat="server" Text="Clientes activos en cartera" /></div>
            </div>
            <div class='kpi-card kpi-rose <%= CssKpiActivo("REC_VENCIDOS") %>'>
                <asp:LinkButton ID="btnKpiRecVencidos" runat="server" Text="Filtrar clientes con recordatorios vencidos" CssClass="kpi-filter-hit" CommandArgument="REC_VENCIDOS" OnCommand="KpiFiltro_Command" CausesValidation="false" aria-label="Filtrar clientes con recordatorios vencidos" />
                <div class="kpi-title">Recordatorios vencidos</div>
                <div class="kpi-value"><asp:Label ID="lblKpiRecVencidos" runat="server" Text="0" /></div>
                <div class="kpi-count"><asp:Label ID="lblKpiRecVencidosSub" runat="server" Text="0 recordatorios vencidos" /></div>
            </div>
        </section>

        <details class="kpi-secondary-details"<%= (hfFiltroKpi.Value == "1-30" || hfFiltroKpi.Value == "31-60" || hfFiltroKpi.Value == "61-90" || hfFiltroKpi.Value == "90+" || hfFiltroKpi.Value == "COBRADO" || hfFiltroKpi.Value == "ESCRITOS" || hfFiltroKpi.Value == "SIN_ESCRITOS" || hfFiltroKpi.Value == "REC_ACTIVOS") ? " open=\"open\"" : string.Empty %>>
            <summary class="kpi-secondary-summary">
                <span>Indicadores complementarios (antigüedad y operativos)</span>
                <span class="kpi-secondary-chevron" aria-hidden="true">▾</span>
            </summary>
            <div class="kpi-secondary-grid" aria-label="Indicadores secundarios de antigüedad y operación">
                <div class='kpi-mini-card kpi-green <%= CssKpiActivo("1-30") %>'>
                    <asp:LinkButton ID="btnKpi30" runat="server" Text="Filtrar vencidos de cero a treinta días" CssClass="kpi-filter-hit" CommandArgument="1-30" OnCommand="KpiFiltro_Command" CausesValidation="false" />
                    <div><div class="kpi-mini-title">Vencido 0 - 30 días</div><div class="kpi-mini-sub"><asp:Label ID="lblKpi30Clientes" runat="server" Text="0 clientes" /></div></div>
                    <div class="kpi-mini-val"><asp:Label ID="lblKpi30" runat="server" Text="$ 0,00" /></div>
                </div>
                <div class='kpi-mini-card kpi-orange <%= CssKpiActivo("31-60") %>'>
                    <asp:LinkButton ID="btnKpi60" runat="server" Text="Filtrar vencidos de treinta y uno a sesenta días" CssClass="kpi-filter-hit" CommandArgument="31-60" OnCommand="KpiFiltro_Command" CausesValidation="false" />
                    <div><div class="kpi-mini-title">Vencido 31 - 60 días</div><div class="kpi-mini-sub"><asp:Label ID="lblKpi60Clientes" runat="server" Text="0 clientes" /></div></div>
                    <div class="kpi-mini-val"><asp:Label ID="lblKpi60" runat="server" Text="$ 0,00" /></div>
                </div>
                <div class='kpi-mini-card kpi-red <%= CssKpiActivo("61-90") %>'>
                    <asp:LinkButton ID="btnKpi90" runat="server" Text="Filtrar vencidos de sesenta y uno a noventa días" CssClass="kpi-filter-hit" CommandArgument="61-90" OnCommand="KpiFiltro_Command" CausesValidation="false" />
                    <div><div class="kpi-mini-title">Vencido 61 - 90 días</div><div class="kpi-mini-sub"><asp:Label ID="lblKpi90Clientes" runat="server" Text="0 clientes" /></div></div>
                    <div class="kpi-mini-val"><asp:Label ID="lblKpi90" runat="server" Text="$ 0,00" /></div>
                </div>
                <div class='kpi-mini-card kpi-purple <%= CssKpiActivo("90+") %>'>
                    <asp:LinkButton ID="btnKpiOlder" runat="server" Text="Filtrar vencidos de más de noventa días" CssClass="kpi-filter-hit" CommandArgument="90+" OnCommand="KpiFiltro_Command" CausesValidation="false" />
                    <div><div class="kpi-mini-title">Más de 90 días</div><div class="kpi-mini-sub"><asp:Label ID="lblKpiOlderClientes" runat="server" Text="0 clientes" /></div></div>
                    <div class="kpi-mini-val"><asp:Label ID="lblKpiOlder" runat="server" Text="$ 0,00" /></div>
                </div>
                <div class='kpi-mini-card kpi-blue <%= CssKpiActivo("COBRADO") %>'>
                    <asp:LinkButton ID="btnKpiCollected" runat="server" Text="Filtrar cobros pendientes de facturar" CssClass="kpi-filter-hit" CommandArgument="COBRADO" OnCommand="KpiFiltro_Command" CausesValidation="false" />
                    <div><div class="kpi-mini-title">Cobrado por facturar</div><div class="kpi-mini-sub"><asp:Label ID="lblKpiCollectedClientes" runat="server" Text="0 clientes" /></div></div>
                    <div class="kpi-mini-val"><asp:Label ID="lblKpiCollected" runat="server" Text="$ 0,00" /></div>
                </div>
                <div class='kpi-mini-card kpi-cyan <%= CssKpiActivo("ESCRITOS") %>'>
                    <asp:LinkButton ID="btnKpiEscritos" runat="server" Text="Filtrar clientes con escritos registrados" CssClass="kpi-filter-hit" CommandArgument="ESCRITOS" OnCommand="KpiFiltro_Command" CausesValidation="false" />
                    <div><div class="kpi-mini-title">Escritos registrados</div><div class="kpi-mini-sub"><asp:Label ID="lblKpiEscritosSub" runat="server" Text="0 clientes" /></div></div>
                    <div class="kpi-mini-val"><asp:Label ID="lblKpiEscritos" runat="server" Text="0" /></div>
                </div>
                <div class='kpi-mini-card kpi-total <%= CssKpiActivo("SIN_ESCRITOS") %>'>
                    <asp:LinkButton ID="btnKpiSinEscritos" runat="server" Text="Filtrar clientes sin contacto escrito" CssClass="kpi-filter-hit" CommandArgument="SIN_ESCRITOS" OnCommand="KpiFiltro_Command" CausesValidation="false" />
                    <div><div class="kpi-mini-title">Por contactar escrito</div><div class="kpi-mini-sub">Con saldo pendiente</div></div>
                    <div class="kpi-mini-val"><asp:Label ID="lblKpiSinEscritos" runat="server" Text="0" /></div>
                </div>
                <div class='kpi-mini-card kpi-purple <%= CssKpiActivo("REC_ACTIVOS") %>'>
                    <asp:LinkButton ID="btnKpiRecActivos" runat="server" Text="Filtrar clientes con seguimientos activos" CssClass="kpi-filter-hit" CommandArgument="REC_ACTIVOS" OnCommand="KpiFiltro_Command" CausesValidation="false" />
                    <div><div class="kpi-mini-title">Seguimientos activos</div><div class="kpi-mini-sub">Programados y vencidos</div></div>
                    <div class="kpi-mini-val"><asp:Label ID="lblKpiRecActivos" runat="server" Text="0" /></div>
                </div>
                <% if (AspxMvc.Clases.CobranzaAuthorization.PuedeVer(Session, "~/GestionTributaria/Cobranza/ResumenPagos.aspx")) { %>
                    <div class="kpi-mini-card kpi-green">
                        <a href="<%= ResolveUrl("~/GestionTributaria/Cobranza/ResumenPagos.aspx") %>" class="kpi-filter-hit">Consultar pagos aprobados</a>
                        <div><div class="kpi-mini-title">Pagos aprobados</div><div class="kpi-mini-sub">Ir a Resumen de pagos</div></div>
                        <div class="kpi-mini-val">↗</div>
                    </div>
                <% } %>
            </div>
        </details>

        <section class="cartera-card filter-card" aria-label="Filtros de cartera" data-filtros-auto="1">
            <asp:HiddenField ID="hfFiltrosAvanzadosAbiertos" runat="server" Value="0" />
            <div class="filter-primary">
                <div><label class="cartera-label" for="<%= txtCliente.ClientID %>">Buscar cliente, identificación, proceso o servicio</label><asp:TextBox ID="txtCliente" runat="server" CssClass="cartera-input" placeholder="Nombre, RUC/cédula, código, proceso o servicio" /><asp:Literal ID="litClientesDatalist" runat="server" /></div>
                <div><label class="cartera-label" for="<%= ddlServicio.ClientID %>">Servicio</label><asp:DropDownList ID="ddlServicio" runat="server" CssClass="cartera-input" /></div>
                <div><label class="cartera-label" for="<%= ddlEstado.ClientID %>">Estado</label><asp:DropDownList ID="ddlEstado" runat="server" CssClass="cartera-input"><asp:ListItem Value="">Todos</asp:ListItem><asp:ListItem>PENDIENTE</asp:ListItem><asp:ListItem>EN_GESTION</asp:ListItem><asp:ListItem>PROMESA_ACTIVA</asp:ListItem><asp:ListItem>PROMESA_INCUMPLIDA</asp:ListItem><asp:ListItem>ACUERDO_ACTIVO</asp:ListItem><asp:ListItem>ACUERDO_INCUMPLIDO</asp:ListItem><asp:ListItem>SUSPENDIDO</asp:ListItem><asp:ListItem>COBRADO_PARCIAL</asp:ListItem><asp:ListItem>DISPUTA</asp:ListItem></asp:DropDownList></div>
                <div><label class="cartera-label" for="<%= ddlRangoSaldo.ClientID %>">Rango de saldo</label><asp:DropDownList ID="ddlRangoSaldo" runat="server" CssClass="cartera-input"><asp:ListItem Value="">Todos</asp:ListItem><asp:ListItem Value="50">Mayor a $ 50</asp:ListItem><asp:ListItem Value="100">Mayor a $ 100</asp:ListItem><asp:ListItem Value="500">Mayor a $ 500</asp:ListItem></asp:DropDownList></div>
                <div class="filter-actions">
                    <button type="button" id="btnToggleFiltrosAvanzados" class="cartera-btn secondary<%= MostrarFiltrosAvanzados ? " active-toggle" : string.Empty %>" aria-expanded="<%= MostrarFiltrosAvanzados ? "true" : "false" %>" aria-controls="pnlFiltrosAvanzados" onclick="return carteraToggleFiltrosAvanzados(this);">Filtros avanzados<%= ContarFiltrosAvanzadosActivos() > 0 ? " (" + ContarFiltrosAvanzadosActivos() + ")" : string.Empty %></button>
                    <asp:Button ID="btnLimpiarFiltros" runat="server" Text="Limpiar" CssClass="cartera-btn secondary" OnClick="btnLimpiarFiltros_Click" CausesValidation="false" />
                    <asp:Button ID="btnFiltrar" runat="server" Text="Aplicar filtros" CssClass="cartera-btn" OnClick="btnFiltrar_Click" data-consultar-auto="1" CausesValidation="false" />
                </div>
            </div>
            <div id="pnlFiltrosAvanzados" class="filter-advanced<%= MostrarFiltrosAvanzados ? string.Empty : " is-collapsed" %>">
                <div class="filter-secondary">
                    <div><label class="cartera-label" for="<%= txtIdentificacion.ClientID %>">Identificación</label><asp:TextBox ID="txtIdentificacion" runat="server" CssClass="cartera-input" placeholder="RUC / Cédula" /></div>
                    <div><label class="cartera-label" for="<%= ddlAgenda.ClientID %>">Agenda</label><asp:DropDownList ID="ddlAgenda" runat="server" CssClass="cartera-input"><asp:ListItem Value="">Todas</asp:ListItem><asp:ListItem Value="VENCIDOS">Recordatorios vencidos</asp:ListItem><asp:ListItem Value="HOY">Recordatorios de hoy</asp:ListItem><asp:ListItem Value="PROGRAMADOS">Programados</asp:ListItem><asp:ListItem Value="ACTIVOS">Todos los activos</asp:ListItem></asp:DropDownList></div>
                    <div><label class="cartera-label" for="<%= ddlAntiguedad.ClientID %>">Antigüedad</label><asp:DropDownList ID="ddlAntiguedad" runat="server" CssClass="cartera-input"><asp:ListItem Value="">Todas</asp:ListItem><asp:ListItem Value="VIGENTE">Vigente</asp:ListItem><asp:ListItem Value="1-30">0 - 30 días</asp:ListItem><asp:ListItem Value="31-60">31 - 60 días</asp:ListItem><asp:ListItem Value="61-90">61 - 90 días</asp:ListItem><asp:ListItem Value="90+">Más de 90 días</asp:ListItem></asp:DropDownList></div>
                    <div><label class="cartera-label" for="<%= ddlTipoCliente.ClientID %>">Tipo de cliente</label><asp:DropDownList ID="ddlTipoCliente" runat="server" CssClass="cartera-input"><asp:ListItem Value="">Todos</asp:ListItem><asp:ListItem Value="NATURAL">Natural</asp:ListItem><asp:ListItem Value="JURIDICA">Jurídica</asp:ListItem></asp:DropDownList></div>
                    <div><label class="cartera-label" for="<%= ddlResponsable.ClientID %>">Asesor comercial</label><asp:DropDownList ID="ddlResponsable" runat="server" CssClass="cartera-input" /></div>
                    <div><label class="cartera-label" for="<%= ddlMorosidad.ClientID %>">Morosidad</label><asp:DropDownList ID="ddlMorosidad" runat="server" CssClass="cartera-input" /></div>
                    <div><label class="cartera-label" for="<%= txtFechaDesde.ClientID %>">Vence desde</label><asp:TextBox ID="txtFechaDesde" runat="server" TextMode="Date" CssClass="cartera-input" /></div>
                    <div><label class="cartera-label" for="<%= txtFechaHasta.ClientID %>">Vence hasta</label><asp:TextBox ID="txtFechaHasta" runat="server" TextMode="Date" CssClass="cartera-input" /></div>
                    <div>
                        <label class="cartera-label" for="<%= ddlUltimoDigito.ClientID %>">Último dígito del código</label>
                        <asp:DropDownList ID="ddlUltimoDigito" runat="server" CssClass="cartera-input">
                            <asp:ListItem Value="">Todos</asp:ListItem>
                            <asp:ListItem>0</asp:ListItem><asp:ListItem>1</asp:ListItem><asp:ListItem>2</asp:ListItem><asp:ListItem>3</asp:ListItem><asp:ListItem>4</asp:ListItem>
                            <asp:ListItem>5</asp:ListItem><asp:ListItem>6</asp:ListItem><asp:ListItem>7</asp:ListItem><asp:ListItem>8</asp:ListItem><asp:ListItem>9</asp:ListItem>
                        </asp:DropDownList>
                    </div>
                </div>
                <div class="filter-tertiary">
                    <div class="filter-checks"><asp:CheckBox ID="chkConPromesa" runat="server" Text="Con promesa" /><asp:CheckBox ID="chkConAcuerdo" runat="server" Text="Con acuerdo" /><asp:CheckBox ID="chkSinGestion" runat="server" Text="Sin gestión reciente" /></div>
                </div>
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
                    <asp:GridView ID="gvCartera" runat="server" AutoGenerateColumns="False" DataKeyNames="IdCliente" CssClass="cartera-grid" AllowPaging="true" PageSize="12" EmptyDataText="No se encontraron clientes con los filtros seleccionados." OnRowCommand="gvCartera_RowCommand" OnRowDataBound="gvCartera_RowDataBound" OnPageIndexChanging="gvCartera_PageIndexChanging">
                        <PagerSettings Mode="NumericFirstLast" FirstPageText="‹" LastPageText="›" PageButtonCount="4" /><PagerStyle CssClass="cartera-pager" HorizontalAlign="Center" />
                        <Columns>
                            <asp:TemplateField HeaderText="Cliente">
                                <ItemTemplate>
                                    <asp:LinkButton ID="lnkSeleccionarCliente" runat="server" CssClass="client-name-link" CommandName="SeleccionarCliente" CommandArgument='<%# Eval("IdCliente") + "|" + Eval("IdDocumentoCartera") %>' CausesValidation="false" ToolTip="Ver ficha de gestión del cliente"><%# System.Web.HttpUtility.HtmlEncode(Convert.ToString(Eval("Cliente"))) %></asp:LinkButton>
                                    <div class="client-meta-row">
                                        <span class="client-id"><%# System.Web.HttpUtility.HtmlEncode(Convert.ToString(Eval("Identificacion"))) %> · Cód. <%# Eval("IdCliente") %></span>
                                        <span class='priority <%# Eval("NivelPrioridad") %>'><%# Eval("NivelPrioridad") %></span>
                                    </div>
                                </ItemTemplate>
                            </asp:TemplateField>
                            <asp:TemplateField HeaderText="Servicios pendientes">
                                <ItemTemplate>
                                    <span class="services-summary"><%# System.Web.HttpUtility.HtmlEncode(Convert.ToString(Eval("ServiciosResumen"))) %></span>
                                    <span class="services-count-pill"><%# Eval("ServiciosPendientes") %> pend.</span>
                                </ItemTemplate>
                            </asp:TemplateField>
                            <asp:BoundField DataField="SaldoActual" HeaderText="Saldo pendiente" DataFormatString="{0:C2}" ItemStyle-CssClass="money" />
                            <asp:TemplateField HeaderText="Días de mora">
                                <ItemTemplate>
                                    <span class="days"><%# Eval("DiasMora") %> d</span>
                                    <span class="days-sub"><%# Eval("FechaVencimiento", "{0:dd/MM/yyyy}") %></span>
                                </ItemTemplate>
                            </asp:TemplateField>
                            <asp:TemplateField HeaderText="Estado">
                                <ItemTemplate>
                                    <span class='estado-pill <%# CssEstadoCobranza(Eval("EstadoCobranza")) %>'><%# System.Web.HttpUtility.HtmlEncode(TextoEstadoCobranza(Eval("EstadoCobranza"))) %></span>
                                    <%# Convert.ToInt32(Eval("EscritosEnviados")) > 0 ? FormatearBadgeEscritos(Eval("EscritosEnviados")) : string.Empty %>
                                </ItemTemplate>
                            </asp:TemplateField>
                            <asp:TemplateField HeaderText="Próxima gestión">
                                <ItemTemplate>
                                    <%# FormatearBadgeRecordatorio(Eval("RecordatoriosVencidos"), Eval("ProximoRecordatorioFecha"), Eval("ProximoRecordatorioAsunto")) %>
                                    <%# FormatearUltimaNota(Eval("UltimaGestionTexto")) %>
                                </ItemTemplate>
                            </asp:TemplateField>
                            <asp:TemplateField HeaderText="">
                                <ItemTemplate>
                                    <asp:LinkButton ID="lnkGestionarCliente" runat="server" CssClass="quick-link-btn" CommandName="SeleccionarCliente" CommandArgument='<%# Eval("IdCliente") + "|" + Eval("IdDocumentoCartera") %>' CausesValidation="false">Gestionar</asp:LinkButton>
                                </ItemTemplate>
                            </asp:TemplateField>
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

            <aside class="cartera-card detail-card<%= pnlActionModal.Visible ? " accion-abierta" : string.Empty %>">
                <asp:HiddenField ID="hfDocumentoSeleccionado" runat="server" /><asp:HiddenField ID="hfClienteSeleccionado" runat="server" /><asp:HiddenField ID="hfAccionSeleccionada" runat="server" /><asp:HiddenField ID="hfTelefonoCliente" runat="server" />
                <div class="detail-head"><div class="detail-avatar" aria-hidden="true"><svg class="cartera-svg" viewBox="0 0 24 24"><path d="M16 21v-2a4 4 0 0 0-4-4H6a4 4 0 0 0-4 4v2"></path><circle cx="9" cy="7" r="4"></circle><path d="M22 21v-2a4 4 0 0 0-3-3.87"></path><path d="M16 3.13a4 4 0 0 1 0 7.75"></path></svg></div><div class="detail-client"><strong><asp:Label ID="lblCliente" runat="server" Text="Seleccione un cliente" /></strong><small>RUC / Cédula: <asp:Label ID="lblIdentificacion" runat="server" Text="-" /></small></div></div>
                <div class="detail-tabs">
                    <button type="button" class="detail-tab active" onclick="carteraTab(this,'carteraResumen')">Resumen</button>
                    <button type="button" class="detail-tab" onclick="carteraTab(this,'carteraEstadoCuenta')">Estado de cuenta</button>
                    <button type="button" class="detail-tab" onclick="carteraTab(this,'carteraHistorial')">Historial</button>
                </div>
                <div id="carteraResumen" class="detail-panel active">
                    <div class="summary-grid">
                        <div class="summary-item"><span>Saldo actual</span><strong><asp:Label ID="lblSaldo" runat="server" Text="$ 0,00" /></strong></div>
                        <div class="summary-item"><span>Días de mora</span><strong><asp:Label ID="lblDiasMora" runat="server" Text="0" /></strong></div>
                        <div class="summary-item"><span>Vencimiento antiguo</span><strong><asp:Label ID="lblVencimiento" runat="server" Text="-" /></strong></div>
                        <div class="summary-item"><span>Tramo mora</span><strong><asp:Label ID="lblMorosidad" runat="server" Text="-" /></strong></div>
                        <div class="summary-item"><span>Tipo de cliente</span><strong><asp:Label ID="lblTipoClienteDetalle" runat="server" Text="-" /></strong></div>
                        <div class="summary-item"><span>Servicios a cobrar</span><strong><asp:Label ID="lblTotalServicios" runat="server" Text="0" /></strong></div>
                        <div class="summary-item"><span>Asesor comercial</span><strong><asp:Label ID="lblResponsableDetalle" runat="server" Text="-" /></strong></div>
                        <div class="summary-item"><span>Última gestión</span><strong><asp:Label ID="lblUltimaGestion" runat="server" Text="-" /></strong></div>
                    </div>
                    <div class="contact-links-hidden" aria-hidden="true"><asp:HyperLink ID="hlTelefono" runat="server" Text="Llamar" Target="_blank" /><asp:HyperLink ID="hlWhatsapp" runat="server" Text="WhatsApp" Target="_blank" /><asp:HyperLink ID="hlCorreo" runat="server" Text="Correo" Target="_blank" /><asp:HyperLink ID="hlEstadoCuenta" runat="server" Text="Estado de cuenta" /><asp:HyperLink ID="hlRegistrarPago" runat="server" Text="Registrar pago" /></div>
                    <div class="detail-action-block">
                        <strong>Acciones principales</strong>
                        <div class="quick-links-grid">
                            <asp:LinkButton ID="btnFichaWhatsapp" runat="server" Text="Mensaje WhatsApp" CssClass="quick-link-btn" CommandArgument="WHATSAPP" OnCommand="Accion_Command" CausesValidation="false" />
                            <asp:HyperLink ID="hlAccesoRegistrarPago" runat="server" Text="Registrar pago" CssClass="quick-link-btn" />
                            <asp:LinkButton ID="btnFichaAgenda" runat="server" Text="Seguimiento" CssClass="quick-link-btn" CommandArgument="RECORDATORIO" OnCommand="Accion_Command" CausesValidation="false" />
                            <asp:LinkButton ID="btnFichaNota" runat="server" Text="Nota interna" CssClass="quick-link-btn" CommandArgument="NOTA_INTERNA" OnCommand="Accion_Command" CausesValidation="false" />
                        </div>
                        <asp:HiddenField ID="hfTokenFase3" runat="server" />
                        <asp:Label ID="lblSeguimientoResumen" runat="server" CssClass="comm-status-line" Text="Sin cliente seleccionado" />
                        <asp:Button ID="btnAbrirAcciones" runat="server" Text="Más acciones" CssClass="cartera-btn full" OnClick="btnAbrirAcciones_Click" />
                    </div>
                </div>
                <div id="carteraEstadoCuenta" class="detail-panel">
                    <div class="detail-tab-actions">
                        <asp:HyperLink ID="hlAccesoEstadoCuenta" runat="server" Text="Ver estado completo" CssClass="quick-link-btn" />
                        <asp:HyperLink ID="hlAccesoPdf" runat="server" download="" Text="Descargar PDF" CssClass="quick-link-btn" />
                    </div>
                    <div class="detail-section-title">Servicios pendientes</div>
                    <div class="mini-grid-wrap">
                        <asp:GridView ID="gvDocumentosCliente" runat="server" AutoGenerateColumns="False" CssClass="mini-grid" EmptyDataText="No hay servicios pendientes." OnRowDataBound="gvDocumentosCliente_RowDataBound">
                            <Columns>
                                <asp:TemplateField HeaderText="Servicio / Proceso">
                                    <ItemTemplate>
                                        <span class="mini-svc-name"><%# System.Web.HttpUtility.HtmlEncode(Convert.ToString(Eval("Servicio"))) %></span>
                                        <span class="mini-svc-doc"><%# System.Web.HttpUtility.HtmlEncode(Convert.ToString(Eval("NumeroDocumento"))) %> · Vence <%# Eval("FechaVencimiento", "{0:dd/MM/yyyy}") %></span>
                                        <%# FormatearDetalleServicio(Eval("Detalle")) %>
                                    </ItemTemplate>
                                </asp:TemplateField>
                                <asp:BoundField DataField="MontoOriginal" HeaderText="Deuda" DataFormatString="{0:C2}" />
                                <asp:BoundField DataField="MontoPagado" HeaderText="Abono" DataFormatString="{0:C2}" />
                                <asp:BoundField DataField="SaldoPendiente" HeaderText="Saldo" DataFormatString="{0:C2}" />
                                <asp:BoundField DataField="EstadoCobranza" HeaderText="Estado" />
                            </Columns>
                        </asp:GridView>
                    </div>
                </div>
                <div id="carteraHistorial" class="detail-panel">
                    <div class="detail-section-title">Historial de gestiones</div>
                    <asp:Repeater ID="rpHistorial" runat="server"><ItemTemplate><article class="history-item"><strong><%# System.Web.HttpUtility.HtmlEncode(Convert.ToString(Eval("TipoGestion"))) %> · <%# System.Web.HttpUtility.HtmlEncode(Convert.ToString(Eval("Resultado"))) %></strong><time><%# Eval("FechaGestion", "{0:dd/MM/yy HH:mm}") %></time><p><%# System.Web.HttpUtility.HtmlEncode(Convert.ToString(Eval("Observacion"))) %></p><span class="history-next"><%# FormatearProximaGestion(Eval("ProximaFechaGestion")) %></span></article></ItemTemplate></asp:Repeater>
                    <asp:Label ID="lblHistorialVacio" runat="server" CssClass="empty-detail" Text="Aún no existen gestiones registradas para este cliente." />
                </div>
                <asp:Panel ID="pnlActionModal" runat="server" Visible="false" CssClass="modal-mask">
                        <div class="action-modal" role="<%= pnlActionModal.CssClass == "ficha-accion" ? "region" : "dialog" %>" aria-modal="<%= pnlActionModal.CssClass == "ficha-accion" ? "false" : "true" %>" aria-labelledby="modalActionTitle">
                            <div class="modal-head"><div><h2 id="modalActionTitle" tabindex="-1">Acciones para: <asp:Label ID="lblClienteAccion" runat="server" /></h2><p>Selecciona una acción y registra el resultado de la gestión.</p></div><asp:Button ID="btnCerrarAcciones" runat="server" Text="×" CssClass="modal-close" OnClick="btnCerrarAcciones_Click" CausesValidation="false" /></div>
                            <div class="cartera-modal-body">
                                <asp:Panel ID="pnlSeleccionAccion" runat="server">
                                    <div class="detail-section-title">Seleccionar acción</div>
                                    <div class="action-options">
                                        <asp:LinkButton runat="server" CssClass="action-option" CommandArgument="LLAMADA" OnCommand="Accion_Command" ToolTip="Registrar llamada telefónica"><span class="action-icon" aria-hidden="true"><svg class="cartera-svg" viewBox="0 0 24 24"><path d="M22 16.92v3a2 2 0 0 1-2.18 2 19.79 19.79 0 0 1-8.63-3.07 19.5 19.5 0 0 1-6-6 19.79 19.79 0 0 1-3.07-8.67A2 2 0 0 1 4.11 2h3a2 2 0 0 1 2 1.72c.12.81.31 1.6.57 2.35a2 2 0 0 1-.45 2.11L8.09 9.91a16 16 0 0 0 6 6l1.27-1.27a2 2 0 0 1 2.11-.45c.75.26 1.54.45 2.35.57A2 2 0 0 1 22 16.92z"></path></svg></span>Llamar</asp:LinkButton>
                                        <asp:LinkButton runat="server" CssClass="action-option" CommandArgument="WHATSAPP" OnCommand="Accion_Command" ToolTip="Preparar y registrar mensaje de WhatsApp"><span class="action-icon" aria-hidden="true"><svg class="cartera-svg" viewBox="0 0 24 24"><path d="M7.9 20A9 9 0 1 0 4 16.1L2 22Z"></path></svg></span>Mensaje WhatsApp</asp:LinkButton>
                                        <asp:LinkButton runat="server" CssClass="action-option" CommandArgument="CORREO" OnCommand="Accion_Command" ToolTip="Registrar gestión por correo electrónico"><span class="action-icon" aria-hidden="true"><svg class="cartera-svg" viewBox="0 0 24 24"><rect width="20" height="16" x="2" y="4" rx="2"></rect><path d="m22 7-8.97 5.7a1.94 1.94 0 0 1-2.06 0L2 7"></path></svg></span>Enviar correo</asp:LinkButton>
                                        <asp:LinkButton ID="btnAccionSuspension" runat="server" CssClass="action-option" CommandArgument="SUSPENSION" OnCommand="Accion_Command" ToolTip="Suspender servicio por mora"><span class="action-icon" aria-hidden="true"><svg class="cartera-svg" viewBox="0 0 24 24"><circle cx="12" cy="12" r="10"></circle><line x1="10" x2="10" y1="15" y2="9"></line><line x1="14" x2="14" y1="15" y2="9"></line></svg></span>Suspender servicio</asp:LinkButton>
                                        <asp:LinkButton runat="server" CssClass="action-option" CommandArgument="ACUERDO" OnCommand="Accion_Command" ToolTip="Registrar acuerdo de pago en cuotas"><span class="action-icon" aria-hidden="true"><svg class="cartera-svg" viewBox="0 0 24 24"><path d="M14 2H6a2 2 0 0 0-2 2v16a2 2 0 0 0 2 2h12a2 2 0 0 0 2-2V8z"></path><polyline points="14 2 14 8 20 8"></polyline><path d="m9 15 2 2 4-4"></path></svg></span>Acuerdo de pago</asp:LinkButton>
                                        <asp:LinkButton runat="server" CssClass="action-option" CommandArgument="RECORDATORIO" OnCommand="Accion_Command" ToolTip="Programar recordatorio rápido o personalizado"><span class="action-icon" aria-hidden="true"><svg class="cartera-svg" viewBox="0 0 24 24"><path d="M21 7.5V6a2 2 0 0 0-2-2H5a2 2 0 0 0-2 2v14a2 2 0 0 0 2 2h3.5"></path><path d="M16 2v4"></path><path d="M8 2v4"></path><path d="M3 10h5"></path><circle cx="17.5" cy="17.5" r="4.5"></circle><path d="M17.5 15.5v2l1.5 1"></path></svg></span>Generar recordatorio</asp:LinkButton>
                                        <asp:LinkButton runat="server" CssClass="action-option" CommandArgument="ESTADO_CUENTA" OnCommand="Accion_Command" ToolTip="Registrar envío de estado de cuenta"><span class="action-icon" aria-hidden="true"><svg class="cartera-svg" viewBox="0 0 24 24"><path d="M14 2H6a2 2 0 0 0-2 2v16a2 2 0 0 0 2 2h12a2 2 0 0 0 2-2V8z"></path><polyline points="14 2 14 8 20 8"></polyline><line x1="16" x2="8" y1="13" y2="13"></line><line x1="16" x2="8" y1="17" y2="17"></line></svg></span>Enviar estado de cuenta</asp:LinkButton>
                                        <asp:LinkButton ID="btnAccionFacturar" runat="server" CssClass="action-option" CommandArgument="REGISTRAR_PAGO" OnCommand="Accion_Command" ToolTip="Ir a registro de pago del servicio"><span class="action-icon" aria-hidden="true"><svg class="cartera-svg" viewBox="0 0 24 24"><rect width="20" height="14" x="2" y="5" rx="2"></rect><line x1="2" x2="22" y1="10" y2="10"></line></svg></span>Facturar cobro / registrar pago</asp:LinkButton>
                                        <asp:LinkButton runat="server" CssClass="action-option" CommandArgument="NOTA_INTERNA" OnCommand="Accion_Command" ToolTip="Registrar nota interna en el historial"><span class="action-icon" aria-hidden="true"><svg class="cartera-svg" viewBox="0 0 24 24"><path d="M17 3a2.85 2.83 0 1 1 4 4L7.5 20.5 2 22l1.5-5.5Z"></path><path d="m15 5 4 4"></path></svg></span>Nota interna</asp:LinkButton>
                                    </div>
                                </asp:Panel>
                                <asp:Panel ID="pnlRegistroAccion" runat="server" Visible="false">
                                    <div class="selected-action"><span>Acción seleccionada: <asp:Label ID="lblAccionSeleccionada" runat="server" /></span><asp:LinkButton ID="btnCambiarAccion" runat="server" Text="Cambiar" OnClick="btnCambiarAccion_Click" ToolTip="Elegir otra acción" /></div>
                                    <div class="modal-document"><label class="cartera-label" for="<%= ddlDocumentoAccion.ClientID %>">Servicio relacionado</label><asp:DropDownList ID="ddlDocumentoAccion" runat="server" CssClass="cartera-input" AutoPostBack="true" OnSelectedIndexChanged="ddlDocumentoAccion_SelectedIndexChanged" /></div>
                                    <asp:Panel ID="pnlNumeroLlamada" runat="server" Visible="false" CssClass="call-number-card">
                                        <span>Número telefónico del cliente</span>
                                        <strong><asp:Label ID="lblNumeroLlamada" runat="server" /></strong>
                                        <small>Márcalo manualmente desde tu celular personal. El sistema no intentará abrir ninguna aplicación de llamadas.</small>
                                    </asp:Panel>
                                    <asp:Panel ID="pnlWhatsappModal" runat="server" Visible="false" CssClass="comm-quick-block">
                                        <div class="comm-quick-head">
                                            <strong>Mensaje de cobranza</strong>
                                            <div style="display:flex;gap:8px;flex-wrap:wrap;align-items:center;">
                                                <asp:DropDownList ID="ddlAlcanceWhatsapp" runat="server" CssClass="comm-select" AutoPostBack="true" OnSelectedIndexChanged="ddlAlcanceWhatsapp_SelectedIndexChanged" aria-label="Alcance del cobro" ToolTip="Seleccionar alcance del mensaje">
                                                    <asp:ListItem Value="TODOS" Selected="True">Alcance: Todos los pendientes</asp:ListItem>
                                                    <asp:ListItem Value="INDIVIDUAL">Alcance: Solo servicio seleccionado</asp:ListItem>
                                                </asp:DropDownList>
                                                <asp:DropDownList ID="ddlPlantillaWhatsapp" runat="server" CssClass="comm-select" AutoPostBack="true" OnSelectedIndexChanged="ddlPlantillaWhatsapp_SelectedIndexChanged" aria-label="Plantilla WhatsApp" ToolTip="Seleccionar plantilla de WhatsApp" />
                                            </div>
                                        </div>
                                        <asp:Label ID="lblAvisoAlcanceWhatsapp" runat="server" CssClass="comm-scope-note" Visible="false" />
                                        <div class="comm-preview-head">
                                            <label class="comm-field-label" for="<%= txtMensajeWhatsapp.ClientID %>">Vista previa editable del mensaje</label>
                                            <span class="comm-preview-hint">Puedes editar el texto antes de copiar o guardar</span>
                                        </div>
                                        <asp:TextBox ID="txtMensajeWhatsapp" runat="server" TextMode="MultiLine" CssClass="comm-textarea" />
                                        <div class="comm-wa-actions">
                                            <button type="button" id="btnCopiarWhatsapp" class="comm-btn-sm" title="Copiar mensaje al portapapeles sin registrar gestión" onclick="return copiarMensajeWhatsappCartera(null, false);">Solo copiar</button>
                                            <asp:LinkButton ID="btnCopiarRegistrar" runat="server" CssClass="comm-btn-sm primary" OnClick="btnCopiarRegistrar_Click" OnClientClick="return copiarMensajeWhatsappCartera(this, true);" CausesValidation="false">Copiar y registrar escrito</asp:LinkButton>
                                            <asp:HyperLink ID="hlAbrirWhatsapp" runat="server" CssClass="comm-btn-sm wa-link" Visible="false" Target="_blank" ToolTip="Abrir chat de WhatsApp en nueva pestaña" />
                                        </div>
                                        <span id="spCopyStatus" class="comm-copy-status" role="status"></span>
                                    </asp:Panel>
                                    <asp:Panel ID="pnlRecordatorioRapidoModal" runat="server" Visible="false" CssClass="comm-quick-block">
                                        <div class="comm-quick-head">
                                            <strong>Recordatorios rápidos (Ecuador UTC-5)</strong>
                                        </div>
                                        <div class="comm-timers-grid">
                                            <asp:Button ID="btnTimer2h" runat="server" Text="+2 horas" ToolTip="Programar recordatorio en 2 horas" CssClass="comm-timer-btn" OnClick="btnTimer2h_Click" CausesValidation="false" OnClientClick="return carteraEvitarDobleClic(this);" />
                                            <asp:Button ID="btnTimerManana" runat="server" Text="Mañana" ToolTip="Programar recordatorio para mañana a las 09:00" CssClass="comm-timer-btn" OnClick="btnTimerManana_Click" CausesValidation="false" OnClientClick="return carteraEvitarDobleClic(this);" />
                                            <asp:Button ID="btnTimer3d" runat="server" Text="+3 días" ToolTip="Programar recordatorio en 3 días a las 09:00" CssClass="comm-timer-btn" OnClick="btnTimer3d_Click" CausesValidation="false" OnClientClick="return carteraEvitarDobleClic(this);" />
                                            <asp:Button ID="btnTimerQuitar" runat="server" Text="Quitar pendientes" ToolTip="Cancelar recordatorios pendientes activos del cliente" CssClass="comm-timer-btn remove" OnClick="btnTimerQuitar_Click" CausesValidation="false" OnClientClick="return carteraConfirmarAccion(this, '¿Confirmas cancelar los recordatorios pendientes activos de este cliente? Se conservará el historial y la bitácora.');" />
                                        </div>
                                    </asp:Panel>
                                    <asp:HyperLink ID="hlEjecutarCanal" runat="server" CssClass="channel-link" Visible="false" Target="_blank" />
                                    <uc:AccionesCobranza ID="accionesCobranza" runat="server" />
                                    <div class="modal-actions"><asp:Button ID="btnCancelarAccion" runat="server" Text="Cancelar" CssClass="cartera-btn secondary" OnClick="btnCerrarAcciones_Click" CausesValidation="false" /><asp:Button ID="btnGuardarAccion" runat="server" Text="Guardar gestión" CssClass="cartera-btn" OnClick="btnGuardarAccion_Click" CausesValidation="false" OnClientClick="return carteraConfirmarGuardarModal(this);" /></div>
                                </asp:Panel>
                            </div>
                        </div>
                    </asp:Panel>
            </aside>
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
            html body .cartera-page .action-modal select.comm-select {
                width: auto !important;
                min-width: 250px !important;
                max-width: 100% !important;
                height: 36px !important;
                min-height: 36px !important;
                padding: 6px 10px !important;
                border-radius: 8px !important;
                border: 1px solid #b8cde6 !important;
                background-color: #ffffff !important;
                color: #163963 !important;
                font-size: 12.5px !important;
                font-weight: 700 !important;
                margin: 0 !important;
            }
        </style>
    </div>
</asp:Content>
