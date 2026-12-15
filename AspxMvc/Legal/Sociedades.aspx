<%@ Page Title="Sociedades, Poderes y Actas - Área Legal" Language="C#" MasterPageFile="~/Site1.Master" AutoEventWireup="true" CodeBehind="Sociedades.aspx.cs" Inherits="AspxMvc.Legal.Sociedades" %>

<asp:Content ID="Content1" ContentPlaceHolderID="head" runat="server">
    <link href="LegalTypography.css" rel="stylesheet" />
    <script src="LegalSwalFix.js?v=20261211-capa"></script>
    <script src="LegalImportModal.js?v=20261215-drag"></script>
    <script src="https://cdn.jsdelivr.net/npm/sweetalert2@11"></script>
    <style>
        .soc-wrap { width: 100%; background: #F8FAFC; padding: 18px 22px 34px; box-sizing: border-box; color: #0F172A; }
        .soc-head { display: flex; justify-content: space-between; align-items: center; gap: 14px; flex-wrap: wrap; margin-bottom: 14px; background: #FFFFFF; border: 1.5px solid #E2E8F0; border-radius: 16px; padding: 16px 22px; }
        .soc-head h1 { margin: 0; font-size: 1.45rem; font-weight: 800; color: #0F172A; }
        .soc-head p { margin: 3px 0 0; font-size: 12.5px; color: #64748B; }
        .soc-btn-hero { display: inline-flex; align-items: center; gap: 6px; padding: 7px 16px; border-radius: 9999px; background-color: #084298; background-image: none; color: #fff !important; font-size: 12.5px; font-weight: 700; cursor: pointer; user-select: none; box-shadow: none; border: 1px solid #084298; text-decoration: none; white-space: nowrap; transition: background-color .15s ease; }
        .soc-btn-hero:hover { background-color: #06357a; border-color: #06357a; }
        .soc-btn-sec { display: inline-flex; align-items: center; gap: 5px; padding: 6px 11px; border-radius: 9px; background: #fff; border: 1px solid #CBD5E1; color: #1E293B; font-size: 11.5px; font-weight: 700; cursor: pointer; user-select: none; text-decoration: none; transition: all .14s; white-space: nowrap; }
        .soc-btn-sec:hover { border-color: #0A54A9; color: #0A54A9; background: #EFF6FF; }
        .soc-btn-del { color: #DC2626; border-color: #FECACA; background: #FEF2F2; }
        .soc-btn-del:hover { background: #FEE2E2; border-color: #EF4444; color: #B91C1C; }
        .soc-btn-warn { color: #B45309; border-color: #FCD34D; background: #FFFBEB; }
        .soc-btn-warn:hover { background: #FEF3C7; border-color: #F59E0B; color: #92400E; }

        .soc-kpis { display: grid; grid-template-columns: repeat(4, 1fr); gap: 14px; margin-bottom: 14px; }
        @media (max-width: 1100px) { .soc-kpis { grid-template-columns: repeat(2, 1fr); } }
        @media (max-width: 600px) { .soc-kpis { grid-template-columns: 1fr; } }
        .soc-kpi { background: #fff; border: 1.5px solid #E2E8F0; border-radius: 16px; padding: 14px 18px; display: flex; flex-direction: column; justify-content: space-between; gap: 8px; cursor: pointer; transition: all .16s ease; }
        .soc-kpi--row { flex-direction: row; align-items: center; }
        .soc-kpi--crit { border-color: #FECACA; }
        .soc-kpi:hover { transform: translateY(-2px); box-shadow: 0 8px 22px rgba(15,49,95,.09); border-color: #CBD5E1; }
        .soc-kpi-top { display: flex; justify-content: space-between; align-items: center; gap: 10px; width: 100%; }
        .soc-kpi-lbl { font-size: 10.5px; font-weight: 800; text-transform: uppercase; letter-spacing: .05em; color: #64748B; }
        .soc-kpi-num { font-size: 26px; font-weight: 800; margin-top: 4px; line-height: 1.1; color: #0F172A; display: flex; align-items: baseline; gap: 6px; flex-wrap: wrap; }
        .soc-kpi-sub { font-size: 11px; color: #64748B; margin-top: 4px; }
        .soc-seg-bar { width: 100%; height: 8px; background: #E2E8F0; border-radius: 9999px; overflow: hidden; display: flex; }
        .soc-seg-leg { display: flex; justify-content: space-between; gap: 8px; font-size: 10.5px; color: #64748B; font-weight: 600; margin-top: 2px; }

        /* TOOLBAR DE FILTROS INTEGRADA EN CABECERA BLANCA */
        .soc-toolbar { display: flex; align-items: center; gap: 8px; flex-wrap: nowrap; flex: 1; justify-content: flex-end; min-width: 0; }
        .soc-toolbar .soc-sel { width: auto !important; min-width: 135px; flex-shrink: 0; }
        #filCliSoc.soc-sel { min-width: 195px; }
        .soc-toolbar .soc-search { flex: 1 1 165px; min-width: 150px; max-width: 260px; width: auto !important; }
        @media (max-width: 1179px) {
            #secCat .soc-card-head, #secOrg .soc-card-head { flex-wrap: wrap !important; }
            .soc-toolbar { flex-wrap: wrap; justify-content: flex-start; }
        }
        .soc-btn-icon { width: 30px; height: 30px; padding: 0; display: inline-flex; align-items: center; justify-content: center; border-radius: 8px; }

        /* BARRA DE 3 PESTAÑAS */
        .soc-tabs { display: flex; gap: 8px; flex-wrap: wrap; margin-bottom: 14px; align-items: center; }
        .soc-tab { padding: 8px 16px; border-radius: 9999px; font-size: 12.5px; font-weight: 700; cursor: pointer; border: 1px solid #E2E8F0; background: #fff; color: #475569; user-select: none; transition: all .15s; display: inline-flex; align-items: center; gap: 6px; }
        .soc-tab:hover { border-color: #CBD5E1; color: #0F315F; }
        .soc-tab.active { background: #0F315F; border-color: #0F315F; color: #FFFFFF !important; box-shadow: 0 4px 12px rgba(15,49,95,.18); }

        .soc-card { background: #fff; border: 1.5px solid rgba(15,49,95,.1); border-radius: 16px; box-shadow: 0 6px 20px rgba(15,49,95,.04); overflow: hidden; margin-bottom: 16px; }
        .soc-card-head { padding: 13px 18px; border-bottom: 1px solid #F1F5F9; display: flex; justify-content: space-between; align-items: center; gap: 12px; flex-wrap: wrap; }
        #secCat .soc-card-head { flex-wrap: nowrap; }
        .soc-card-head h2 { margin: 0; font-size: 15px; font-weight: 800; color: #0F315F; white-space: nowrap; flex-shrink: 0; }
        .soc-inp { padding: 7px 11px; border: 1px solid #CBD5E1 !important; border-radius: 9px; font-size: 12.5px; color: #0F172A; background: #fff !important; box-sizing: border-box; box-shadow: none !important; outline: none !important; }
        .soc-inp:focus { border-color: #0A54A9 !important; }
        .soc-inp:disabled, .soc-inp[readonly] { background-color: #F1F5F9 !important; color: #64748B !important; pointer-events: none !important; user-select: none !important; cursor: default !important; }
        html[data-legal-palette]:is(html, #_crm_d1_#_crm_d2_#_crm_d3_) .app-content :is(.soc-modal, .soc-ficha-drawer) :is(input, select, textarea).soc-inp:not([aria-invalid="true"]) { background: var(--legal-wash) !important; background-image: none !important; border: 1px solid var(--legal-border) !important; color: var(--legal-ink) !important; box-shadow: none !important; }
        html[data-legal-palette]:is(html, #_crm_d1_#_crm_d2_#_crm_d3_) .app-content :is(.soc-modal, .soc-ficha-drawer) :is(input, select, textarea).soc-inp:focus { border-color: var(--legal-accent) !important; background: var(--legal-surface) !important; }

        .soc-table { width: 100%; border-collapse: collapse; font-size: 12.5px; }
        .soc-table thead th, .soc-table th { text-align: left; padding: 10px 14px; font-size: 10.5px; text-transform: uppercase; letter-spacing: .04em; color: #FFFFFF !important; background: #0f4c81; border-bottom: 1px solid #0f4c81; }
        .soc-table td { padding: 11px 14px; border-bottom: 1px solid #F1F5F9; vertical-align: middle; }
        .soc-table tr:hover td { background: #F8FAFC; }

        .soc-pill { display: inline-flex; align-items: center; gap: 4px; padding: 3px 9px; border-radius: 9999px; font-size: 10.5px; font-weight: 800; white-space: nowrap; }
        .soc-pill--blue { background: #EFF6FF; color: #0A54A9; border: 1px solid #BFDBFE; }
        .soc-pill--amber { background: #FFFBEB; color: #B45309; border: 1px solid #FDE68A; }
        .soc-pill--red { background: #FEF2F2; color: #DC2626; border: 1px solid #FECACA; }
        .soc-pill--darkred { background: #881337; color: #FFFFFF; border: 1px solid #881337; }
        .soc-pill--green { background: #ECFDF5; color: #047857; border: 1px solid #A7F3D0; }
        .soc-pill--slate { background: #F1F5F9; color: #475569; border: 1px solid #CBD5E1; }
        .soc-pill--navy { background: #E0E7FF; color: #1E3A8A; border: 1px solid #C7D2FE; }

        .soc-modal-bg { position: fixed !important; top: 0 !important; left: 0 !important; right: 0 !important; bottom: 0 !important; width: 100vw !important; height: 100vh !important; background-color: rgba(15, 23, 42, 0.62) !important; backdrop-filter: blur(3px); -webkit-backdrop-filter: blur(3px); z-index: 9990 !important; display: none; align-items: center; justify-content: center; padding: 16px; box-sizing: border-box; }
        .soc-modal-bg.open { display: flex !important; }
        .soc-modal { width: 100%; max-width: 720px; max-height: 92vh; background: #fff; border-radius: 16px; box-shadow: 0 24px 60px rgba(15,23,42,.28); display: flex; flex-direction: column; overflow: hidden; }
        .soc-modal--lg { max-width: 860px; }
        .soc-ficha-bg { position: fixed !important; top: 0 !important; right: 0 !important; bottom: 0 !important; left: 0 !important; background-color: rgba(15, 23, 42, 0.58) !important; backdrop-filter: blur(2px); z-index: 9990 !important; display: none; justify-content: flex-end; align-items: stretch; }
        .soc-ficha-bg.open { display: flex !important; }
        .soc-ficha-drawer { width: 100%; max-width: 820px; height: 100vh; background: #fff; box-shadow: -12px 0 40px rgba(15,23,42,.28); display: flex; flex-direction: column; overflow: hidden; }
        .soc-ficha-drawer .soc-modal-body { flex: 1; overflow-y: auto; padding: 18px 20px; display: block; }
        .soc-ficha-drawer .soc-modal-body > div { margin-bottom: 14px; }
        .soc-modal-head { padding: 14px 20px; background: linear-gradient(135deg,#0F315F 0%,#0A54A9 100%); color: #FFFFFF !important; display: flex; justify-content: space-between; align-items: center; }
        .soc-modal-head h2, .soc-modal-head h3, .soc-modal-head h3 span { margin: 0; font-size: 15.5px; font-weight: 800; color: #FFFFFF !important; }
        .soc-modal-close { width: 30px; height: 30px; border-radius: 9999px; background: rgba(255,255,255,.16); color: #FFFFFF !important; display: inline-flex; align-items: center; justify-content: center; cursor: pointer; font-weight: 800; border: 1px solid rgba(255,255,255,.25); }
        .soc-modal-body { padding: 18px 20px; overflow-y: auto; flex: 1; display: flex; flex-direction: column; gap: 12px; }
        .soc-modal-foot { padding: 12px 20px; border-top: 1px solid #E2E8F0; background: #F8FAFC; display: flex; justify-content: flex-end; gap: 8px; }
        .soc-grid-2 { display: grid; grid-template-columns: 1fr 1fr; gap: 11px; }
        .soc-grid-3 { display: grid; grid-template-columns: 1fr 1fr 1fr; gap: 11px; }
        @media (max-width: 680px) { .soc-grid-2, .soc-grid-3 { grid-template-columns: 1fr; } }
        .soc-lbl { font-size: 10.5px; font-weight: 800; text-transform: uppercase; color: #64748B; display: block; margin-bottom: 4px; letter-spacing: .03em; }

        .soc-cap-box { background: #F8FAFC; border: 1px solid #E2E8F0; border-radius: 12px; padding: 14px 16px; }
        .soc-cap-bar { width: 100%; height: 14px; background: #E2E8F0; border-radius: 9999px; overflow: hidden; display: flex; margin: 10px 0; box-shadow: inset 0 1px 2px rgba(15,23,42,.08); }
        .soc-cap-seg-mat { background: #0F315F; height: 100%; transition: width .25s ease; }
        .soc-cap-seg-acc { background: #2563EB; height: 100%; transition: width .25s ease; }
        .soc-info-grid { display: grid; grid-template-columns: repeat(auto-fit, minmax(185px, 1fr)); gap: 10px; background: #FFFFFF; border: 1px solid #E2E8F0; border-radius: 12px; padding: 13px 15px; font-size: 12.5px; }

        /* ===== ORGANIGRAMA GRÁFICO MATRIZ - SUBSIDIARIAS ===== */
        .org-controls-bar { padding: 10px 18px; background: #F8FAFC; border-bottom: 1px solid #E2E8F0; display: flex; justify-content: space-between; align-items: center; gap: 12px; flex-wrap: wrap; }
        .org-zoom-grp { display: inline-flex; align-items: center; gap: 4px; background: #FFFFFF; border: 1px solid #CBD5E1; border-radius: 10px; padding: 3px; }
        .org-zoom-btn { padding: 4px 10px; border-radius: 7px; font-size: 11.5px; font-weight: 700; color: #475569; cursor: pointer; user-select: none; border: none; background: transparent; }
        .org-zoom-btn.active { background: #0F315F; color: #FFFFFF !important; }
        .org-legend { display: flex; align-items: center; gap: 12px; flex-wrap: wrap; font-size: 11.5px; font-weight: 600; color: #475569; }
        .org-leg-dot { width: 10px; height: 10px; border-radius: 3px; display: inline-block; margin-right: 5px; vertical-align: -1px; }

        .org-canvas { padding: 20px 18px 28px; overflow-x: auto; background: radial-gradient(#CBD5E1 1px, transparent 1px); background-size: 18px 18px; background-color: #F8FAFC; }
        .org-zoom-stage { transform-origin: top center; transition: transform .2s ease; }

        .org-holding-panel { background: rgba(255,255,255,.88); border: 1.5px solid #CBD5E1; border-radius: 18px; box-shadow: 0 10px 26px rgba(15,49,95,.05); margin-bottom: 24px; overflow: hidden; }
        .org-holding-hdr { background: linear-gradient(90deg, #F1F5F9 0%, #EFF6FF 100%); border-bottom: 1px solid #E2E8F0; padding: 12px 18px; display: flex; justify-content: space-between; align-items: center; flex-wrap: wrap; gap: 12px; }
        .org-holding-title { font-size: 14px; font-weight: 800; color: #0F315F; display: flex; align-items: center; gap: 8px; }
        .org-holding-kpis { display: flex; align-items: center; gap: 14px; flex-wrap: wrap; font-size: 11.5px; color: #334155; }
        .org-holding-kpi-pill { background: #FFFFFF; border: 1px solid #CBD5E1; border-radius: 9px; padding: 4px 10px; font-weight: 700; display: inline-flex; align-items: center; gap: 5px; }

        .org-group-block { display: flex; flex-direction: column; align-items: center; padding: 24px 18px 28px; min-width: 660px; }
        .org-node-root { width: 370px; background: #0f4c81; color: #FFFFFF; border-radius: 16px; padding: 15px 18px; box-shadow: 0 12px 28px rgba(15, 76, 129, 0.24); cursor: pointer; transition: transform .16s ease, box-shadow .16s ease; position: relative; border: 1.5px solid rgba(255,255,255,.25); }
        .org-node-root:hover { transform: translateY(-2px); box-shadow: 0 16px 34px rgba(15, 49, 95, 0.34); }
        .org-root-top { display: flex; justify-content: space-between; align-items: center; gap: 8px; margin-bottom: 8px; }
        .org-badge-hold { background: rgba(255,255,255,.18); color: #FFFFFF !important; border: 1px solid rgba(255,255,255,.32); font-size: 10px; font-weight: 800; padding: 2px 9px; border-radius: 9999px; letter-spacing: .04em; text-transform: uppercase; }
        .org-root-tit { font-size: 15px; font-weight: 800; color: #FFFFFF !important; line-height: 1.25; margin-bottom: 4px; }
        .org-root-sub { font-size: 11.5px; color: #BAE6FD; margin-bottom: 10px; }
        .org-root-meta { display: grid; grid-template-columns: 1fr 1fr; gap: 8px; padding-top: 9px; border-top: 1px solid rgba(255,255,255,.18); font-size: 11.5px; color: #E0F2FE; }
        .org-root-meta strong { display: block; color: #FFFFFF !important; font-size: 12px; }

        .org-stem-down { width: 2.5px; height: 26px; background: #64748B; }
        .org-children-row { display: flex; justify-content: center; align-items: flex-start; gap: 26px; position: relative; padding-top: 34px; flex-wrap: nowrap; }
        .org-child-col { display: flex; flex-direction: column; align-items: center; position: relative; }
        .org-child-col::before { content: ''; position: absolute; top: -34px; left: -13px; right: -13px; height: 2.5px; background: #64748B; }
        .org-child-col:first-child::before { left: 50%; right: -13px; }
        .org-child-col:last-child::before { left: -13px; right: 50%; }
        .org-child-col:only-child::before { display: none; }
        .org-child-drop { width: 2.5px; height: 42px; background: #64748B; margin-top: -34px; padding-bottom: 6px; box-sizing: border-box; position: relative; display: flex; align-items: center; justify-content: center; }
        .org-child-drop::after { content: ''; position: absolute; bottom: 0; left: -3.75px; width: 0; height: 0; border-left: 5px solid transparent; border-right: 5px solid transparent; border-top: 6px solid #0f4c81; }
        .org-drop-pct { background: #0f4c81; color: #FFFFFF !important; font-family: 'JetBrains Mono', monospace; font-size: 10px; font-weight: 800; padding: 2px 8px; border-radius: 9999px; border: 1.5px solid #FFFFFF; box-shadow: 0 2px 6px rgba(15,23,42,.18); white-space: nowrap; z-index: 2; }

        .org-node-sub { width: 300px; background: #FFFFFF; border: 1.5px solid #BAE6FD; border-radius: 14px; padding: 0; overflow: hidden; box-shadow: 0 8px 20px rgba(15,23,42,.06); cursor: pointer; transition: all .16s ease; text-align: left; }
        .org-node-sub:hover { transform: translateY(-2px); border-color: #0f4c81; box-shadow: 0 12px 26px rgba(15,76,129,.14); }
        .org-pct-banner { display: flex; justify-content: space-between; align-items: center; gap: 6px; background: linear-gradient(90deg, #F0F9FF 0%, rgba(238,242,255,0.7) 100%); border-bottom: 1px solid #E0F2FE; padding: 8px 13px; margin: 0; font-size: 11px; font-weight: 800; color: #0f4c81; }
        .org-sub-body { padding: 11px 14px 12px; }
        .org-sub-tit { font-size: 13.8px; font-weight: 800; color: #0F172A; margin-bottom: 3px; line-height: 1.25; }
        .org-sub-id { font-size: 11px; color: #64748B; margin-bottom: 7px; }
        .org-minor-box { background: rgba(238,242,255,0.6); border: 1px solid #E0E7FF; border-radius: 8px; padding: 6px 9px; margin: 7px 0; font-size: 10.8px; color: #334155; line-height: 1.4; }
        .org-sub-meta { display: flex; flex-direction: column; gap: 3px; font-size: 11.5px; color: #334155; }
        .org-sub-foot { border-top: 1px solid #F1F5F9; padding-top: 8px; margin-top: 8px; display: flex; justify-content: space-between; align-items: center; gap: 8px; font-size: 11.5px; }
        .org-footer-bar { padding: 12px 18px; background: #FFFFFF; border-top: 1px solid #E2E8F0; display: flex; justify-content: space-between; align-items: center; gap: 12px; flex-wrap: wrap; font-size: 11.5px; color: #475569; }
        @media print {
            @page { size: A4 landscape; margin: 10mm; }
            * { -webkit-print-color-adjust: exact !important; print-color-adjust: exact !important; }
            .soc-head, .soc-kpis, .soc-tabs, .soc-card-head, .org-holding-hdr, .org-indep-panel, .org-inspect-link { display: none !important; }
            .soc-wrap, .soc-card, .org-canvas { background: #FFFFFF !important; border: none !important; box-shadow: none !important; padding: 0 !important; margin: 0 !important; }
            .org-holding-panel { break-inside: avoid !important; page-break-inside: avoid !important; border: none !important; box-shadow: none !important; margin: 0 !important; }
            .org-group-block { padding: 8px 6px !important; min-width: 0 !important; }
        }

        /* SECCIÓN INFERIOR: ENTIDADES INDEPENDIENTES EN CUADRÍCULA 3 COLUMNAS */
        .org-indep-panel { background: #FFFFFF; border: 1.5px solid #E2E8F0; border-radius: 16px; padding: 16px 18px; margin-top: 8px; }
        .org-indep-hdr { display: flex; justify-content: space-between; align-items: center; margin-bottom: 12px; padding-bottom: 9px; border-bottom: 1px solid #F1F5F9; }
        .org-indep-grid { display: grid; grid-template-columns: repeat(3, minmax(250px, 1fr)); gap: 14px; }
        @media (max-width: 1020px) { .org-indep-grid { grid-template-columns: repeat(2, 1fr); } }
        @media (max-width: 680px) { .org-indep-grid { grid-template-columns: 1fr; } }
        .org-indep-card { background: #F8FAFC; border: 1.5px solid #CBD5E1; border-left: 4px solid #0F315F; border-radius: 12px; padding: 13px 14px; cursor: pointer; transition: all .15s ease; }
        .org-indep-card:hover { background: #FFFFFF; border-color: #0A54A9; transform: translateY(-2px); box-shadow: 0 8px 20px rgba(15,49,95,.09); }

        /* PANEL LATERAL DERECHO: INSPECTOR CORPORATIVO */
        .org-insp-bg { position: fixed !important; top: 0 !important; left: 0 !important; right: 0 !important; bottom: 0 !important; width: 100vw !important; height: 100vh !important; background: rgba(15,23,42,.38) !important; backdrop-filter: blur(2px); z-index: 9985 !important; display: none; justify-content: flex-end; }
        .org-insp-bg.open { display: flex !important; }
        .org-insp-drawer { width: 100%; max-width: 450px; height: 100vh; background: #FFFFFF; box-shadow: -12px 0 36px rgba(15,23,42,.24); display: flex; flex-direction: column; overflow: hidden; animation: orgSlideIn .18s ease-out; }
        @keyframes orgSlideIn { from { transform: translateX(100%); } to { transform: translateX(0); } }
        .org-insp-head { padding: 15px 18px; background: linear-gradient(135deg,#0F315F 0%,#0A54A9 100%); color: #FFFFFF !important; display: flex; justify-content: space-between; align-items: flex-start; gap: 10px; }
        .org-insp-head h3, #inspSocTit { margin: 2px 0 0; font-size: 15px; font-weight: 800; color: #FFFFFF !important; }
        .org-insp-body { padding: 16px 18px; overflow-y: auto; flex: 1; display: flex; flex-direction: column; gap: 14px; }
        .org-insp-sec { background: #F8FAFC; border: 1px solid #E2E8F0; border-radius: 12px; padding: 12px 14px; }
        .org-insp-sec-tit { font-size: 11px; font-weight: 800; color: #0F315F; text-transform: uppercase; letter-spacing: .04em; margin-bottom: 8px; }
        .org-insp-foot { padding: 12px 18px; border-top: 1px solid #E2E8F0; background: #F8FAFC; display: flex; justify-content: space-between; gap: 8px; }
        .org-insp-tabs { display: flex; gap: 6px; padding: 10px 18px 0; background: #F8FAFC; border-bottom: 1px solid #E2E8F0; flex-wrap: wrap; }
        .org-insp-tab { padding: 7px 11px; font-size: 11.5px; font-weight: 700; color: #64748B; border-bottom: 2.5px solid transparent; cursor: pointer; user-select: none; }
        .org-insp-tab.active { color: #0f4c81; border-bottom-color: #0f4c81; }
        .org-acc-node { width: 220px; background: #FFFFFF; border: 1.5px solid #C7D2FE; border-radius: 12px; padding: 10px 12px; text-align: left; box-shadow: 0 4px 12px rgba(15,23,42,.05); }
        .org-acc-drop { width: 2.5px; height: 28px; background: #64748B; position: relative; display: flex; align-items: center; justify-content: center; }
        .org-acc-row { display: flex; justify-content: center; align-items: flex-end; gap: 20px; position: relative; padding-bottom: 24px; flex-wrap: nowrap; }
        .org-acc-col { display: flex; flex-direction: column; align-items: center; position: relative; }
        .org-acc-col::after { content: ''; position: absolute; bottom: 0; left: -10px; right: -10px; height: 2.5px; background: #64748B; }
        .org-acc-col:first-child::after { left: 50%; right: -10px; }
        .org-acc-col:last-child::after { left: -10px; right: 50%; }
        .org-acc-col:only-child::after { display: none; }
    </style>
</asp:Content>

<asp:Content ID="Content2" ContentPlaceHolderID="MainContent" runat="server">
    <div class="soc-wrap">
        <div class="soc-head">
            <div>
                <h1>Gobierno Societario, Poderes y Actas</h1>
                <p>Fichas societarias, composición accionaria, vencimiento de nombramientos/poderes (alertas 90/60 días) y libro digital de actas</p>
            </div>
            <div style="display:flex;gap:8px;flex-wrap:wrap;align-items:center;">
                <span role="button" tabindex="0" class="soc-btn-sec" onclick="LegalImport.abrir({ modulo: 'SOCIEDADES', onSuccess: function(){ location.reload(); } })">Importar</span>
                <a class="soc-btn-sec" href="Sociedades?op=exportar_excel">📊 Exportar Resumen (.xls)</a>
                <span role="button" tabindex="0" id="btnAccionContextual" class="soc-btn-hero" onclick="ejecutarAccionContextual()">＋ Nueva Sociedad</span>
            </div>
        </div>

        <!-- 4 KPIs LEGALTECH PRO CON MICRO-GRÁFICOS SVG -->
        <div class="soc-kpis">
            <div class="soc-kpi" onclick="cambiarTabSoc('CAT', false)">
                <div class="soc-kpi-top">
                    <div class="soc-kpi-lbl">Sociedades Activas</div>
                    <span id="kpiSocPctOp" class="soc-pill soc-pill--green">0% Operativas</span>
                </div>
                <div class="soc-kpi-num">
                    <span id="kpiSocActivas">0</span>
                    <span id="kpiSocTotalSub" style="font-size:13px;font-weight:700;color:#64748B;">/ 0</span>
                </div>
                <div id="kpiSocPaisBar" class="soc-seg-bar"></div>
                <div id="kpiSocPaisLeg" class="soc-seg-leg"></div>
            </div>

            <div class="soc-kpi soc-kpi--row" onclick="cambiarTabSoc('POD', true)">
                <div>
                    <div class="soc-kpi-lbl">Por Vencer ≤ 90 días</div>
                    <div class="soc-kpi-num" id="kpiNomb90" style="color:#D97706;">0</div>
                    <div class="soc-kpi-sub" id="kpiVigenciaSub">Índice vigencia: 100%</div>
                </div>
                <svg id="kpiDonutVigencia" width="54" height="54" viewBox="0 0 42 42" style="flex-shrink:0;"></svg>
            </div>

            <div class="soc-kpi soc-kpi--row soc-kpi--crit" onclick="cambiarTabSoc('POD', true)">
                <div>
                    <div class="soc-kpi-lbl">Alertas Críticas ≤ 60d</div>
                    <div class="soc-kpi-num">
                        <span id="kpiCrit60" style="color:#DC2626;">0</span>
                        <span class="soc-pill soc-pill--red" style="font-size:10px;">Acefalía</span>
                    </div>
                    <div class="soc-kpi-sub" id="kpiProxVencSub" style="color:#DC2626;font-weight:700;">Próximo vence en —</div>
                </div>
                <svg id="kpiGaugeAcefalia" width="68" height="46" viewBox="0 0 80 50" style="flex-shrink:0;"></svg>
            </div>

            <div class="soc-kpi soc-kpi--row" onclick="cambiarTabSoc('ACT', false)">
                <div>
                    <div class="soc-kpi-lbl">Actas Societarias</div>
                    <div class="soc-kpi-num" id="kpiActasReg" style="color:#047857;">0</div>
                    <div class="soc-kpi-sub" id="kpiUltimaActa">Última: —</div>
                </div>
                <svg id="kpiActasSpark" width="76" height="40" viewBox="0 0 76 38" style="flex-shrink:0;"></svg>
            </div>
        </div>

        <!-- BARRA DE PESTAÑAS SIN NUMERACIÓN -->
        <div class="soc-tabs">
            <span role="button" tabindex="0" class="soc-tab active" data-t="CAT" onclick="cambiarTabSoc('CAT', false)">Catálogo y Accionistas (<span id="tabCntCat">0</span>)</span>
            <span role="button" tabindex="0" class="soc-tab" data-t="POD" onclick="cambiarTabSoc('POD', false)">Nombramientos y Poderes · Alertas 90/60d (<span id="tabCntPod">0</span>)</span>
            <span role="button" tabindex="0" class="soc-tab" data-t="ACT" onclick="cambiarTabSoc('ACT', false)">Libro Digital de Actas (<span id="tabCntAct">0</span>)</span>
            <span role="button" tabindex="0" class="soc-tab" data-t="ORG" onclick="cambiarTabSoc('ORG', false)">Organigrama Gráfico (Matriz–Subsidiarias)</span>
        </div>

        <!-- TARJETA BLANCA UNIFICADA -->
        <div class="soc-card">
        <!-- PESTAÑA 1: CATÁLOGO DE SOCIEDADES (6 COLUMNAS COMPACTAS) -->
        <div id="secCat">
            <div class="soc-card-head">
                <h2>Catálogo de Sociedades y Entidades (<span id="lblSocCnt">0</span>)</h2>
                <div class="soc-toolbar">
                    <select id="filPaisSoc" class="soc-inp soc-sel" onchange="aplicarFiltrosGlobalesSoc()">
                        <option value="">Todos los países</option>
                    </select>
                    <select id="filCliSoc" class="soc-inp soc-sel" onchange="aplicarFiltrosGlobalesSoc()">
                        <option value="">Todos los grupos / clientes</option>
                    </select>
                    <input type="text" id="txtBusSoc" class="soc-inp soc-search" autocomplete="off" value="" placeholder="Buscar razón social, código, RUC / Tax ID..." oninput="aplicarFiltrosGlobalesSoc()" />
                </div>
            </div>
            <div style="overflow-x:auto;">
                <table class="soc-table">



                    <thead>
                        <tr>
                            <th>Sociedad / Código</th>
                            <th>Estructura y Grupo</th>
                            <th>Capital</th>
                            <th>Representante Legal</th>
                            <th>Estado</th>
                            <th style="text-align:right;">Acciones</th>
                        </tr>
                    </thead>
                    <tbody id="tbSociedades"></tbody>
                </table>
            </div>
        </div>

        <!-- PESTAÑA 2: NOMBRAMIENTOS Y PODERES (ALERTAS 90/60 DÍAS) -->
        <div id="secPod" style="display:none;">
            <div class="soc-card-head">
                <h2>Control de Vigencia de Nombramientos y Poderes (<span id="lblPodCnt">0</span>)</h2>
                <div style="display:flex;gap:8px;align-items:center;flex-wrap:wrap;">
                    <span role="button" tabindex="0" id="btnSoloAlertasPod" class="soc-btn-sec soc-btn-warn" onclick="toggleSoloAlertasPod()">⚠ Filtrar alertas ≤ 90d / vencidos</span>
                </div>
            </div>
            <div style="overflow-x:auto;">
                <table class="soc-table">
                    <thead>
                        <tr>
                            <th>Sociedad</th>
                            <th>Apoderado / Representante</th>
                            <th>Instrumento y Cargo</th>
                            <th>Facultades y Límites</th>
                            <th>Notaría / Registro</th>
                            <th>Otorgamiento / Vencimiento</th>
                            <th>Semáforo 90 / 60 días</th>
                            <th style="text-align:right;">Renovación / Acciones</th>
                        </tr>
                    </thead>
                    <tbody id="tbPoderes"></tbody>
                </table>
            </div>
        </div>

        <!-- PESTAÑA 3: LIBRO DIGITAL DE ACTAS -->
        <div id="secAct" style="display:none;">
            <div class="soc-card-head">
                <h2>Libro Digital de Actas de Junta y Resoluciones (<span id="lblActCnt">0</span>)</h2>
            </div>
            <div style="overflow-x:auto;">
                <table class="soc-table">
                    <thead>
                        <tr>
                            <th>N.° Acta</th>
                            <th>Sociedad</th>
                            <th>Tipo de Junta</th>
                            <th>Fecha y Quórum</th>
                            <th>Orden del Día y Resoluciones Clave</th>
                            <th>Estado de Inscripción</th>
                            <th style="text-align:right;">Acciones</th>
                        </tr>
                    </thead>
                    <tbody id="tbActas"></tbody>
                </table>
            </div>
        </div>

        <!-- PESTAÑA 4: ORGANIGRAMA GRÁFICO MATRIZ - SUBSIDIARIAS -->
        <div id="secOrg" style="display:none;">
            <div class="soc-card-head" style="flex-wrap:nowrap;">
                <h2>Estructura Societaria (Matriz – Subsidiarias y Participaciones)</h2>
                <div style="display:flex;gap:8px;align-items:center;flex-wrap:nowrap;flex-shrink:0;">
                    <select id="filGrupoOrg" class="soc-inp" style="width:auto;min-width:210px;max-width:240px;" onchange="renderOrganigrama()">
                        <option value="">Todos los grupos y sociedades</option>
                    </select>
                    <input type="text" id="txtBusOrg" class="soc-inp" autocomplete="off" style="width:190px;min-width:150px;" placeholder="Filtrar por letras..." oninput="renderOrganigrama()" />
                    <div class="org-zoom-grp">
                        <button type="button" class="org-zoom-btn" data-z="0.85" onclick="setOrgZoom(0.85, this)">85%</button>
                        <button type="button" class="org-zoom-btn active" data-z="1" onclick="setOrgZoom(1, this)">100%</button>
                    </div>
                    <span role="button" tabindex="0" class="soc-btn-sec" onclick="imprimirOrganigramaSoc()">🖨️ Exportar Organigrama (PDF)</span>
                </div>
            </div>
            <div id="orgTreeWrap" class="org-canvas"></div>
            <div id="orgFooterBar" class="org-footer-bar"></div>
        </div>
        </div><!-- /.soc-card unificada -->
    </div>

    <!-- PANEL LATERAL DERECHO: INSPECTOR CORPORATIVO -->
    <div id="orgInspBg" class="org-insp-bg" onclick="if(event.target===this)cerrarInspectorOrg();">
        <div class="org-insp-drawer">
            <div class="org-insp-head">
                <div>
                    <div id="inspSocCod" class="font-code" style="font-size:11px;color:#BAE6FD;font-weight:700;"></div>
                    <h3 id="inspSocTit" style="color:#FFFFFF !important;">Inspector Corporativo</h3>
                </div>
                <span role="button" tabindex="0" class="soc-modal-close" onclick="cerrarInspectorOrg()">✕</span>
            </div>
            <div class="org-insp-body" id="inspSocBody"></div>
            <div class="org-insp-foot">
                <span role="button" tabindex="0" class="soc-btn-sec" onclick="cerrarInspectorOrg()">Cerrar</span>
                <span role="button" tabindex="0" id="btnInspAbrirFicha" class="soc-btn-hero">Abrir Ficha Completa →</span>
            </div>
        </div>
    </div>

    <!-- MODAL CREAR / EDITAR SOCIEDAD -->
    <div id="modalSocBg" class="soc-modal-bg" onclick="if(event.target===this)cerrarModalSociedad();">
        <div class="soc-modal">
            <div class="soc-modal-head">
                <h3 id="lblModalSocTit" style="color:#FFFFFF !important;">Nueva Sociedad</h3>
                <span role="button" tabindex="0" class="soc-modal-close" onclick="cerrarModalSociedad()">✕</span>
            </div>
            <div class="soc-modal-body">
                <input type="hidden" id="hdSocId" value="0" />
                <div class="soc-grid-2">
                    <div>
                        <label class="soc-lbl">Razón Social *</label>
                        <input type="text" id="socRazon" class="soc-inp" style="width:100%;" />
                    </div>
                    <div>
                        <label class="soc-lbl">Código Societario</label>
                        <input type="text" id="socCodigo" tabindex="-1" class="soc-inp font-code" style="width:100%;background-color:#F1F5F9 !important;color:#64748B !important;pointer-events:none;user-select:none;" readonly="readonly" />
                    </div>
                </div>
                <div class="soc-grid-3">
                    <div>
                        <label class="soc-lbl">RUC / Tax ID</label>
                        <input type="text" id="socRuc" class="soc-inp" maxlength="25" oninput="this.value=this.value.replace(/[^A-Za-z0-9-]/g,'').slice(0,25)" style="width:100%;" />
                    </div>
                    <div>
                        <label class="soc-lbl">País *</label>
                        <select id="socPais" class="soc-inp" style="width:100%;" onchange="alCambiarPaisSociedad(this.value)"></select>
                    </div>
                    <div>
                        <label class="soc-lbl">Grupo / Cliente vinculado</label>
                        <select id="socCliente" class="soc-inp" style="width:100%;"></select>
                    </div>
                </div>
                <div class="soc-grid-2">
                    <div>
                        <label class="soc-lbl">Tipo Societario *</label>
                        <input type="text" id="socTipo" class="soc-inp" autocomplete="off" style="width:100%;" />
                    </div>
                    <div>
                        <label class="soc-lbl">Forma de Constitución</label>
                        <input type="text" id="socForma" class="soc-inp" autocomplete="off" style="width:100%;" />
                    </div>
                </div>
                <div class="soc-grid-3">
                    <div>
                        <label class="soc-lbl">Moneda</label>
                        <select id="socMoneda" class="soc-inp" style="width:100%;">
                            <option value="USD">USD</option>
                            <option value="PEN">PEN</option>
                            <option value="COP">COP</option>
                            <option value="BRL">BRL</option>
                            <option value="CLP">CLP</option>
                            <option value="MXN">MXN</option>
                            <option value="CRC">CRC</option>
                            <option value="EUR">EUR</option>
                            <option value="ARS">ARS</option>
                            <option value="PYG">PYG</option>
                            <option value="UYU">UYU</option>
                            <option value="JPY">JPY</option>
                        </select>
                    </div>
                    <div>
                        <label class="soc-lbl">Capital Suscrito</label>
                        <input type="number" id="socCapSus" class="soc-inp" style="width:100%;" min="0" step="0.01" />
                    </div>
                    <div>
                        <label class="soc-lbl">Capital Pagado</label>
                        <input type="number" id="socCapPag" class="soc-inp" style="width:100%;" min="0" step="0.01" />
                    </div>
                </div>
                <div class="soc-grid-3">
                    <div>
                        <label class="soc-lbl">Fecha de Constitución</label>
                        <input type="date" id="socFechaConst" class="soc-inp" style="width:100%;" />
                    </div>
                    <div>
                        <label class="soc-lbl">Registro / Inscripción</label>
                        <input type="text" id="socRegInsc" class="soc-inp" style="width:100%;" />
                    </div>
                    <div>
                        <label class="soc-lbl">Representante Legal</label>
                        <input type="text" id="socRepLegal" class="soc-inp" style="width:100%;" />
                    </div>
                </div>
                <div>
                    <label class="soc-lbl">Estado Societario</label>
                    <select id="socEstado" class="soc-inp" style="width:220px;">
                        <option value="Activa">Activa</option>
                        <option value="En Constitución">En Constitución</option>
                        <option value="Inactiva">Inactiva</option>
                    </select>
                </div>
            </div>
            <div class="soc-modal-foot">
                <span role="button" tabindex="0" class="soc-btn-sec" onclick="cerrarModalSociedad()">Cancelar</span>
                <span role="button" tabindex="0" class="soc-btn-hero" onclick="guardarSociedad()">Guardar sociedad</span>
            </div>
        </div>
    </div>

    <!-- CAJÓN LATERAL FICHA SOCIETARIA Y COMPOSICIÓN ACCIONARIA -->
    <div id="modalFichaSocBg" class="soc-ficha-bg" onclick="if(event.target===this)cerrarFichaSociedad();">
        <div class="soc-ficha-drawer">
            <div class="soc-modal-head">
                <div>
                    <div id="fichaSocCod" class="font-code" style="font-size:11px;color:#BAE6FD;font-weight:700;"></div>
                    <h3 id="fichaSocTit" style="color:#FFFFFF !important;">Ficha Societaria y Composición Accionaria</h3>
                </div>
                <span role="button" tabindex="0" class="soc-modal-close" onclick="cerrarFichaSociedad()">✕</span>
            </div>
            <div class="soc-modal-body">
                <div id="fichaSocDatos" class="soc-info-grid"></div>

                <div class="soc-cap-box">
                    <div style="display:flex;justify-content:space-between;align-items:center;flex-wrap:wrap;gap:8px;">
                        <div style="font-size:12px;font-weight:800;color:#0F315F;text-transform:uppercase;">Distribución del Capital Social (% Matriz + % Accionistas)</div>
                        <div id="fichaCapBadge"></div>
                    </div>
                    <div class="soc-cap-bar">
                        <div id="barCapMatriz" class="soc-cap-seg-mat" style="width:0%;" title="Control Sociedad Matriz"></div>
                        <div id="barCapAcc" class="soc-cap-seg-acc" style="width:0%;" title="Participación Accionistas"></div>
                    </div>
                    <div id="fichaCapLeyenda" style="display:flex;flex-wrap:wrap;gap:14px;font-size:12px;color:#334155;"></div>
                </div>

                <div style="border:1px solid #E2E8F0;border-radius:12px;overflow:hidden;">
                    <div style="background:#F8FAFC;padding:10px 14px;border-bottom:1px solid #E2E8F0;font-size:12px;font-weight:800;color:#0F315F;">
                        LIBRO DE ACCIONISTAS / SOCIOS REGISTRADOS (<span id="lblAccCnt">0</span>)
                    </div>
                    <div style="overflow-x:auto;width:100%;">
                        <table class="soc-table" style="width:100%;">
                            <thead>
                                <tr>
                                    <th>Accionista / Socio</th>
                                    <th style="white-space:nowrap;">Cédula / RUC / Tax ID</th>
                                    <th>Tipo Persona</th>
                                    <th>% Participación</th>
                                    <th>Capital Aportado</th>
                                    <th>Ingreso</th>
                                    <th style="text-align:right;">Acción</th>
                                </tr>
                            </thead>
                            <tbody id="tbAccionistas"></tbody>
                        </table>
                    </div>
                </div>

                <div style="background:#F8FAFC;border:1px solid #CBD5E1;border-radius:12px;padding:13px 15px;">
                    <div style="font-size:11.5px;font-weight:800;color:#0F315F;text-transform:uppercase;margin-bottom:10px;">＋ Agregar Accionista / Socio</div>
                    <div class="soc-grid-3" style="margin-bottom:10px;">
                        <div>
                            <label class="soc-lbl">Nombre o Razón Social *</label>
                            <input type="text" id="accNombre" class="soc-inp" style="width:100%;" placeholder="Ej. Inversiones Andinas S.A." />
                        </div>
                        <div>
                            <label class="soc-lbl">Cédula / RUC / Tax ID</label>
                            <input type="text" id="accIdent" class="soc-inp" style="width:100%;" placeholder="Identificación" />
                        </div>
                        <div>
                            <label class="soc-lbl">Tipo de Persona</label>
                            <select id="accTipo" class="soc-inp" style="width:100%;">
                                <option value="Persona Jurídica">Persona Jurídica</option>
                                <option value="Persona Natural">Persona Natural</option>
                            </select>
                        </div>
                    </div>
                    <div class="soc-grid-3" style="align-items:end;">
                        <div>
                            <label class="soc-lbl">% Participación *</label>
                            <input type="number" id="accPct" class="soc-inp" style="width:100%;" min="0.01" max="100" step="0.01" placeholder="Ej. 20.00" oninput="calcularCapitalSugeridoAcc()" />
                        </div>
                        <div>
                            <label class="soc-lbl">Capital Aportado</label>
                            <input type="number" id="accCapital" class="soc-inp" style="width:100%;" min="0" step="0.01" placeholder="0.00" />
                        </div>
                        <div style="display:flex;gap:8px;align-items:center;">
                            <div style="flex:1;">
                                <label class="soc-lbl">Fecha Ingreso</label>
                                <input type="date" id="accFecha" class="soc-inp" style="width:100%;" />
                            </div>
                            <span role="button" tabindex="0" class="soc-btn-hero" style="margin-top:16px;white-space:nowrap;" onclick="guardarAccionista()">＋ Agregar</span>
                        </div>
                    </div>
                </div>
            </div>
            <div class="soc-modal-foot">
                <span role="button" tabindex="0" class="soc-btn-sec" onclick="cerrarFichaSociedad()">Cerrar ficha</span>
            </div>
        </div>
    </div>

    <!-- MODAL NOMBRAMIENTO / PODER -->
    <div id="modalPodBg" class="soc-modal-bg" onclick="if(event.target===this)cerrarModalPoder();">
        <div class="soc-modal">
            <div class="soc-modal-head">
                <h3 id="lblModalPodTit" style="color:#FFFFFF !important;">Registrar Nombramiento / Poder</h3>
                <span role="button" tabindex="0" class="soc-modal-close" onclick="cerrarModalPoder()">✕</span>
            </div>
            <div class="soc-modal-body">
                <input type="hidden" id="hdPodId" value="0" />
                <div class="soc-grid-2">
                    <div>
                        <label class="soc-lbl">Sociedad *</label>
                        <select id="podSociedad" class="soc-inp" style="width:100%;"></select>
                    </div>
                    <div>
                        <label class="soc-lbl">Tipo *</label>
                        <select id="podTipoInst" class="soc-inp" style="width:100%;">
                            <option value="Nombramiento de Representante Legal">Nombramiento de Representante Legal</option>
                            <option value="Poder General">Poder General</option>
                            <option value="Poder Especial">Poder Especial</option>
                            <option value="Licencia / Permiso de Funcionamiento">Licencia / Permiso de Funcionamiento</option>
                            <option value="Certificado Societario / Registro">Certificado Societario / Registro</option>
                            <option value="Documento de Identificación Corporativa">Documento de Identificación Corporativa</option>
                            <option value="Contrato de Arrendamiento de Establecimiento">Contrato de Arrendamiento de Establecimiento</option>
                        </select>
                    </div>
                </div>
                <div class="soc-grid-3">
                    <div>
                        <label class="soc-lbl">Apoderado / Representante *</label>
                        <input type="text" id="podApoderado" class="soc-inp" style="width:100%;" placeholder="Nombre completo" />
                    </div>
                    <div>
                        <label class="soc-lbl">Cédula / Pasaporte / ID</label>
                        <input type="text" id="podIdent" class="soc-inp" style="width:100%;" placeholder="Identificación" />
                    </div>
                    <div>
                        <label class="soc-lbl">Cargo / Tipo de Poder *</label>
                        <input type="text" id="podCargo" class="soc-inp" style="width:100%;" placeholder="Ej. Gerente General / Poder Especial" />
                    </div>
                </div>
                <div>
                    <label class="soc-lbl">Facultades y Límites de Actuación</label>
                    <input type="text" id="podFacultades" class="soc-inp" style="width:100%;" placeholder="Ej. Representación legal y firma individual hasta USD 250,000" />
                </div>
                <div class="soc-grid-3">
                    <div>
                        <label class="soc-lbl">Notaría / Registro Mercantil</label>
                        <input type="text" id="podNotaria" class="soc-inp" style="width:100%;" placeholder="Ej. Registro Mercantil Quito #8812" />
                    </div>
                    <div>
                        <label class="soc-lbl">Fecha de Otorgamiento *</label>
                        <input type="date" id="podFechaOto" class="soc-inp" style="width:100%;" />
                    </div>
                    <div>
                        <label class="soc-lbl">Fecha de Vencimiento (vacío = indefinido)</label>
                        <input type="date" id="podFechaVen" class="soc-inp" style="width:100%;" />
                    </div>
                </div>
                <div>
                    <label class="soc-lbl">Estado del Nombramiento / Poder</label>
                    <select id="podEstado" class="soc-inp" style="width:240px;">
                        <option value="Vigente">Vigente</option>
                        <option value="Revocado">Revocado (terminación anticipada)</option>
                        <option value="Vencido">Vencido</option>
                    </select>
                </div>
            </div>
            <div class="soc-modal-foot">
                <span role="button" tabindex="0" class="soc-btn-sec" onclick="cerrarModalPoder()">Cancelar</span>
                <span role="button" tabindex="0" class="soc-btn-hero" onclick="guardarPoder()">Guardar registro</span>
            </div>
        </div>
    </div>

    <!-- MODAL LIBRO DIGITAL DE ACTAS -->
    <div id="modalActBg" class="soc-modal-bg" onclick="if(event.target===this)cerrarModalActa();">
        <div class="soc-modal">
            <div class="soc-modal-head">
                <h3 id="lblModalActTit" style="color:#FFFFFF !important;">Nueva Acta de Junta</h3>
                <span role="button" tabindex="0" class="soc-modal-close" onclick="cerrarModalActa()">✕</span>
            </div>
            <div class="soc-modal-body">
                <input type="hidden" id="hdActId" value="0" />
                <div class="soc-grid-2">
                    <div>
                        <label class="soc-lbl">Sociedad *</label>
                        <select id="actSociedad" class="soc-inp" style="width:100%;"></select>
                    </div>
                    <div>
                        <label class="soc-lbl">Número de Acta</label>
                        <input type="text" id="actNumero" tabindex="-1" class="soc-inp font-code" style="width:100%;background-color:#F1F5F9 !important;color:#64748B !important;pointer-events:none;user-select:none;" readonly="readonly" />
                    </div>
                </div>
                <div class="soc-grid-3">
                    <div>
                        <label class="soc-lbl">Tipo de Junta *</label>
                        <select id="actTipoJunta" class="soc-inp" style="width:100%;" onchange="alCambiarTipoJuntaActa(this.value)">
                            <option value="Junta General Ordinaria">Junta General Ordinaria</option>
                            <option value="Junta General Extraordinaria">Junta General Extraordinaria</option>
                            <option value="Junta Universal">Junta Universal</option>
                        </select>
                    </div>
                    <div>
                        <label class="soc-lbl">Fecha de Junta *</label>
                        <input type="date" id="actFecha" class="soc-inp" style="width:100%;" />
                    </div>
                    <div>
                        <label class="soc-lbl">Quórum de Instalación (%)</label>
                        <input type="number" id="actQuorum" class="soc-inp" style="width:100%;" min="0.01" max="100" step="0.01" value="100.00" />
                    </div>
                </div>
                <div>
                    <label class="soc-lbl">Orden del Día *</label>
                    <input type="text" id="actOrden" class="soc-inp" style="width:100%;" placeholder="1. Aprobación de estados financieros. 2. Designación de administradores..." />
                </div>
                <div>
                    <label class="soc-lbl">Resoluciones Clave Adoptadas</label>
                    <textarea id="actResoluciones" class="soc-inp" style="width:100%;min-height:76px;resize:vertical;" placeholder="Resumen de acuerdos aprobados y delegaciones otorgadas..."></textarea>
                </div>
                <div>
                    <label class="soc-lbl">Estado de Formalización / Inscripción</label>
                    <select id="actEstadoInsc" class="soc-inp" style="width:280px;">
                        <option value="Aprobada y Firmada">Aprobada y Firmada</option>
                        <option value="En Marginación Notarial">En Marginación Notarial</option>
                        <option value="Inscrita en Registro/SuperCías">Inscrita en Registro/SuperCías</option>
                    </select>
                </div>
            </div>
            <div class="soc-modal-foot">
                <span role="button" tabindex="0" class="soc-btn-sec" onclick="cerrarModalActa()">Cancelar</span>
                <span role="button" tabindex="0" class="soc-btn-hero" onclick="guardarActa()">Guardar acta</span>
            </div>
        </div>
    </div>

    <script>
        var SOC_DATA = <%= JsonInicial %> || { kpis: {}, catalogos: { paises: [], clientes: [] }, sociedades: [], poderes: [], actas: [] };
        var fichaSociedadActualId = 0;
        var tabActualSoc = 'CAT';
        var soloAlertasPoderes = false;

        var ISO_SOC = {
            'ecuador': 'ec', 'perú': 'pe', 'peru': 'pe', 'colombia': 'co', 'costa rica': 'cr',
            'chile': 'cl', 'méxico': 'mx', 'mexico': 'mx', 'estados unidos': 'us', 'españa': 'es',
            'argentina': 'ar', 'paraguay': 'py', 'brasil': 'br', 'portugal': 'pt', 'japón': 'jp',
            'japon': 'jp', 'panamá': 'pa', 'panama': 'pa', 'uruguay': 'uy', 'bolivia': 'bo'
        };

        function escS(v) {
            return String(v == null ? '' : v)
                .replace(/&/g, '&amp;')
                .replace(/</g, '&lt;')
                .replace(/>/g, '&gt;')
                .replace(/"/g, '&quot;')
                .replace(/'/g, '&#39;');
        }

        function flagSoc(pais) {
            var code = ISO_SOC[String(pais || '').trim().toLowerCase()];
            if (!code) return '';
            return '<img src="https://flagcdn.com/w20/' + code + '.png" alt="" style="width:16px;height:12px;border-radius:2px;object-fit:cover;vertical-align:-1px;margin-right:6px;box-shadow:0 0 0 1px rgba(15,23,42,.12);" />';
        }

        function fmtMon(n, mon) {
            var v = Number(n || 0);
            return (mon ? escS(mon) + ' ' : '') + v.toLocaleString('en-US', { minimumFractionDigits: 2, maximumFractionDigits: 2 });
        }

        function fmtPct(n) {
            return Number(n || 0).toFixed(2) + '%';
        }

        function buscarSociedad(id) {
            var list = SOC_DATA.sociedades || [];
            for (var i = 0; i < list.length; i++) if (list[i].id === id) return list[i];
            return null;
        }

        function buscarPoder(id) {
            var list = SOC_DATA.poderes || [];
            for (var i = 0; i < list.length; i++) if (list[i].id === id) return list[i];
            return null;
        }

        function buscarActa(id) {
            var list = SOC_DATA.actas || [];
            for (var i = 0; i < list.length; i++) if (list[i].id === id) return list[i];
            return null;
        }

        function sumaPctAccionistas(soc) {
            var accs = (soc && soc.accionistas) ? soc.accionistas : [];
            var s = 0;
            for (var i = 0; i < accs.length; i++) s += Number(accs[i].porcentajeParticipacion || 0);
            return Math.round(s * 100) / 100;
        }

        function ejecutarAccionContextual() {
            if (tabActualSoc === 'POD') abrirModalPoder(0);
            else if (tabActualSoc === 'ACT') abrirModalActa(0);
            else abrirModalSociedad(0);
        }

        function syncBotonContextual() {
            var btn = document.getElementById('btnAccionContextual');
            if (!btn) return;
            if (tabActualSoc === 'POD') btn.textContent = '＋ Nuevo Nombramiento / Poder';
            else if (tabActualSoc === 'ACT') btn.textContent = '＋ Nueva Acta';
            else btn.textContent = '＋ Nueva Sociedad';
        }

        function cambiarTabSoc(tab, activarSoloAlertas) {
            tabActualSoc = tab;
            document.getElementById('secCat').style.display = tab === 'CAT' ? '' : 'none';
            document.getElementById('secPod').style.display = tab === 'POD' ? '' : 'none';
            document.getElementById('secAct').style.display = tab === 'ACT' ? '' : 'none';
            document.getElementById('secOrg').style.display = tab === 'ORG' ? '' : 'none';

            var tabs = document.querySelectorAll('.soc-tab');
            for (var i = 0; i < tabs.length; i++) {
                tabs[i].classList.toggle('active', tabs[i].getAttribute('data-t') === tab);
            }
            syncBotonContextual();
            if (tab === 'POD' && activarSoloAlertas) {
                soloAlertasPoderes = true;
                syncBotonAlertasPod();
                renderPoderes();
            }
            if (tab === 'ORG') {
                renderOrganigrama();
            }
        }

        function toggleSoloAlertasPod() {
            soloAlertasPoderes = !soloAlertasPoderes;
            syncBotonAlertasPod();
            renderPoderes();
        }

        function syncBotonAlertasPod() {
            var b = document.getElementById('btnSoloAlertasPod');
            if (!b) return;
            if (soloAlertasPoderes) {
                b.style.background = '#DC2626';
                b.style.color = '#FFFFFF';
                b.style.borderColor = '#DC2626';
                b.textContent = '⚠ Viendo solo alertas ≤ 90d / vencidos (Ver todos)';
            } else {
                b.style.background = '#FFFBEB';
                b.style.color = '#B45309';
                b.style.borderColor = '#FCD34D';
                b.textContent = '⚠ Filtrar alertas ≤ 90d / vencidos';
            }
        }

        function renderKpiMicroGraficos() {
            var socs = SOC_DATA.sociedades || [];
            var pods = SOC_DATA.poderes || [];
            var acts = SOC_DATA.actas || [];

            // 1. % Operativas + Barra horizontal segmentada por país
            var totalSoc = socs.length;
            var activas = socs.filter(function (s) { return s.estado === 'Activa'; }).length;
            var pctOp = totalSoc > 0 ? Math.round((activas / totalSoc) * 100) : 0;
            var elPct = document.getElementById('kpiSocPctOp');
            if (elPct) elPct.textContent = pctOp + '% Operativas';

            var porPais = {};
            socs.forEach(function (s) {
                var p = String(s.pais || 'Ecuador');
                porPais[p] = (porPais[p] || 0) + 1;
            });
            var paisKeys = Object.keys(porPais).sort(function (a, b) { return porPais[b] - porPais[a]; });
            var pal = ['#0f4c81', '#2563EB', '#059669', '#D97706', '#7C3AED', '#64748B'];
            var barEl = document.getElementById('kpiSocPaisBar');
            var legEl = document.getElementById('kpiSocPaisLeg');
            var enConst = socs.filter(function (s) { return s.estado === 'En Constitución'; }).length;
            if (barEl && legEl) {
                if (totalSoc === 0) {
                    barEl.innerHTML = '<div style="width:100%;background:#E2E8F0;"></div>';
                    legEl.innerHTML = '<span>Sin registros</span>';
                } else {
                    barEl.innerHTML = paisKeys.map(function (p, idx) {
                        var w = (porPais[p] / totalSoc) * 100;
                        return '<div title="' + escS(p) + ': ' + porPais[p] + '" style="width:' + w.toFixed(2) + '%;background:' + pal[idx % pal.length] + ';height:100%;"></div>';
                    }).join('');
                    legEl.innerHTML = '<span>en ' + paisKeys.length + (paisKeys.length === 1 ? ' jurisdicción' : ' jurisdicciones') + '</span>' +
                        '<span>' + enConst + ' en constitución</span>';
                }
            }

            // 2. Donut SVG índice de vigencia general
            var podsAct = pods.filter(function (p) { return p.nivelAlerta !== 'REVOCADO' && String(p.estado || '').toLowerCase() !== 'revocado'; });
            var podsVig = podsAct.filter(function (p) { return p.nivelAlerta !== 'VENCIDO' && p.nivelAlerta !== 'CRITICO_60'; });
            var idxVig = podsAct.length > 0 ? Math.round((podsVig.length / podsAct.length) * 100) : 100;
            var donutEl = document.getElementById('kpiDonutVigencia');
            var vigSub = document.getElementById('kpiVigenciaSub');
            if (vigSub) vigSub.textContent = 'Índice vigencia: ' + idxVig + '% (' + podsVig.length + '/' + podsAct.length + ')';
            if (donutEl) {
                var r = 15.9155;
                var colD = idxVig >= 80 ? '#059669' : (idxVig >= 50 ? '#D97706' : '#DC2626');
                donutEl.innerHTML =
                    '<circle cx="21" cy="21" r="' + r + '" fill="transparent" stroke="#FDE68A" stroke-width="5"></circle>' +
                    '<circle cx="21" cy="21" r="' + r + '" fill="transparent" stroke="' + colD + '" stroke-width="5" stroke-dasharray="' + idxVig + ' ' + (100 - idxVig) + '" stroke-dashoffset="25" stroke-linecap="round"></circle>' +
                    '<text x="21" y="24" text-anchor="middle" font-size="9.5" font-weight="800" fill="#0F172A">' + idxVig + '%</text>';
            }

            // 3. Tacómetro semicircular SVG con días al próximo vencimiento
            var minDias = null;
            podsAct.forEach(function (p) {
                if (p.nivelAlerta !== 'INDEFINIDO' && p.diasRestantes !== null && p.diasRestantes !== undefined) {
                    var d = Number(p.diasRestantes);
                    if (minDias === null || d < minDias) minDias = d;
                }
            });
            var proxEl = document.getElementById('kpiProxVencSub');
            if (proxEl) {
                proxEl.textContent = minDias === null ? 'Sin vencimientos próximos' : (minDias <= 0 ? 'Vencido hace ' + Math.abs(minDias) + ' días' : 'Próximo vencimiento: ' + minDias + ' días');
            }
            var gaugeEl = document.getElementById('kpiGaugeAcefalia');
            if (gaugeEl) {
                var ratio = minDias === null ? 1 : Math.max(0, Math.min(1, minDias / 90));
                var dashTotal = 94.25;
                var dashVal = (1 - ratio) * dashTotal;
                var gCol = (minDias !== null && minDias <= 60) ? '#DC2626' : '#D97706';
                var txtG = minDias === null ? 'OK' : (minDias <= 0 ? '0d' : minDias + 'd');
                gaugeEl.innerHTML =
                    '<path d="M 10 42 A 30 30 0 0 1 70 42" fill="none" stroke="#FEE2E2" stroke-width="7" stroke-linecap="round"></path>' +
                    '<path d="M 10 42 A 30 30 0 0 1 70 42" fill="none" stroke="' + gCol + '" stroke-width="7" stroke-linecap="round" stroke-dasharray="' + dashVal.toFixed(1) + ' ' + dashTotal + '"></path>' +
                    '<text x="40" y="40" text-anchor="middle" font-size="11" font-weight="800" fill="#0F172A">' + txtG + '</text>';
            }

            // 4. Sparkline de barras SVG + referencia de última acta
            var ultEl = document.getElementById('kpiUltimaActa');
            if (ultEl) {
                if (acts.length > 0) {
                    var ord = acts.slice().sort(function (a, b) { return String(b.fechaJunta || '').localeCompare(String(a.fechaJunta || '')); });
                    var u = ord[0];
                    ultEl.textContent = 'Última: ' + (u.numeroActa || '—') + (u.fechaJunta ? ' · ' + u.fechaJunta : '');
                } else {
                    ultEl.textContent = 'Última acta: Sin registros';
                }
            }
            var sparkEl = document.getElementById('kpiActasSpark');
            if (sparkEl) {
                var buckets = [0, 0, 0, 0, 0, 0];
                acts.forEach(function (a, i) {
                    var m = parseInt(String(a.fechaJunta || '').split('-')[1], 10);
                    var idx = !isNaN(m) ? (m - 1) % 6 : (i % 6);
                    buckets[idx]++;
                });
                var maxB = Math.max.apply(null, buckets.concat([1]));
                sparkEl.innerHTML = buckets.map(function (v, idx) {
                    var h = Math.max(4, Math.round((v / maxB) * 30));
                    var x = 4 + idx * 12;
                    var y = 34 - h;
                    return '<rect x="' + x + '" y="' + y + '" width="8" height="' + h + '" rx="2" fill="' + (v > 0 ? '#059669' : '#CBD5E1') + '"></rect>';
                }).join('');
            }
        }

        function reconstruirJerarquiaDesdeAccionistas() {
            var socs = SOC_DATA.sociedades || [];
            var porNombre = {};
            var porRuc = {};
            var porCod = {};
            socs.forEach(function (m) {
                var nom = String(m.razonSocial || '').trim().toLowerCase();
                var ruc = String(m.rucTaxId || '').trim().toLowerCase();
                var cod = String(m.codigo || '').trim().toLowerCase();
                if (nom) porNombre[nom] = m;
                if (ruc) porRuc[ruc] = m;
                if (cod) porCod[cod] = m;
            });

            socs.forEach(function (s) {
                var accs = s.accionistas || [];
                var mejorMatriz = null;
                var mejorAcc = null;
                accs.forEach(function (a) {
                    var aNom = String(a.nombreAccionista || '').trim().toLowerCase();
                    var aId = String(a.identificacion || '').trim().toLowerCase();
                    var match = porNombre[aNom] || (aId ? (porRuc[aId] || porCod[aId]) : null);
                    if (match && match.id !== s.id) {
                        if (!mejorAcc || Number(a.porcentajeParticipacion || 0) > Number(mejorAcc.porcentajeParticipacion || 0)) {
                            mejorMatriz = match;
                            mejorAcc = a;
                        }
                    }
                });
                if (mejorMatriz && mejorAcc) {
                    s.sociedadMatrizId = mejorMatriz.id;
                    s.matrizNombre = mejorMatriz.razonSocial;
                    s.porcentajeControlMatriz = Number(mejorAcc.porcentajeParticipacion || 0);
                    s._matrizAccionistaId = mejorAcc.id;
                } else {
                    s.sociedadMatrizId = 0;
                    s.matrizNombre = '';
                    s.porcentajeControlMatriz = 0;
                    s._matrizAccionistaId = 0;
                }
            });
        }

        function inicializarVistaSociedades() {
            reconstruirJerarquiaDesdeAccionistas();
            document.querySelectorAll('.soc-wrap input, .soc-wrap textarea, .soc-modal input, .soc-modal textarea').forEach(function (el) {
                el.setAttribute('autocomplete', 'off');
            });
            var k = SOC_DATA.kpis || {};
            document.getElementById('kpiSocActivas').textContent = k.sociedadesActivas || 0;
            document.getElementById('kpiSocTotalSub').textContent = '/ ' + (k.totalSociedades || 0);
            document.getElementById('kpiNomb90').textContent = k.nombramientos90 || 0;
            document.getElementById('kpiCrit60').textContent = k.alertasCriticas60 || 0;
            document.getElementById('kpiActasReg').textContent = k.actasRegistradas || 0;
            renderKpiMicroGraficos();
            syncBotonContextual();

            document.getElementById('tabCntCat').textContent = (SOC_DATA.sociedades || []).length;
            document.getElementById('tabCntPod').textContent = (SOC_DATA.poderes || []).length;
            document.getElementById('tabCntAct').textContent = (SOC_DATA.actas || []).length;

            var cat = SOC_DATA.catalogos || {};
            var PAISES_ESTUDIO = (cat.paises && cat.paises.length) ? cat.paises.slice() : ['Ecuador', 'Brasil', 'Colombia', 'Perú', 'Argentina', 'Chile', 'Costa Rica', 'Paraguay', 'México', 'Portugal'];
            if (PAISES_ESTUDIO.indexOf('Otro país') < 0) PAISES_ESTUDIO.push('Otro país');
            var selP = document.getElementById('filPaisSoc');
            var curP = selP.value;
            var optsP = '<option value="">Todos los países</option>';
            PAISES_ESTUDIO.forEach(function (p) { optsP += '<option value="' + escS(p) + '">' + escS(p) + '</option>'; });
            selP.innerHTML = optsP;
            selP.value = curP;

            var selC = document.getElementById('filCliSoc');
            var curC = selC.value;
            var optsC = '<option value="">Todos los grupos / clientes</option>';
            (cat.clientes || []).forEach(function (c) { optsC += '<option value="' + c.id + '">' + escS(c.nombre) + '</option>'; });
            selC.innerHTML = optsC;
            selC.value = curC;

            aplicarFiltrosGlobalesSoc();
            if (fichaSociedadActualId > 0 && document.getElementById('modalFichaSocBg').classList.contains('open')) {
                renderContenidoFicha(fichaSociedadActualId);
            }
        }

        function aplicarFiltrosGlobalesSoc() {
            renderSociedades();
            renderPoderes();
            renderActas();
            poblarSelectorMatrizOrg();
            renderOrganigrama();
        }

        var orgZoomLevel = 1;
        var orgFilialesColapsadas = false;

        function setOrgZoom(z, btn) {
            orgZoomLevel = z;
            var btns = document.querySelectorAll('.org-zoom-btn');
            for (var i = 0; i < btns.length; i++) btns[i].classList.toggle('active', btns[i] === btn);
            var st = document.getElementById('orgZoomStage');
            if (st) st.style.transform = 'scale(' + z + ')';
        }

        function toggleColapsarFilialesOrg() {
            orgFilialesColapsadas = !orgFilialesColapsadas;
            var b = document.getElementById('btnToggleFilialesOrg');
            if (b) b.textContent = orgFilialesColapsadas ? '▸ Expandir Filiales' : '▾ Colapsar Filiales';
            renderOrganigrama();
        }

        function estadoAlertaSociedad(socId) {
            var pods = SOC_DATA.poderes || [];
            var venc = 0, crit = 0, prev = 0;
            for (var i = 0; i < pods.length; i++) {
                if (pods[i].sociedadId !== socId) continue;
                if (pods[i].nivelAlerta === 'VENCIDO') venc++;
                else if (pods[i].nivelAlerta === 'CRITICO_60') crit++;
                else if (pods[i].nivelAlerta === 'ALERTA_90') prev++;
            }
            return { venc: venc, crit: crit, prev: prev };
        }

        function alertasPoderPorSociedad(socId) {
            var st = estadoAlertaSociedad(socId);
            if (st.venc > 0) return '<span class="soc-pill soc-pill--darkred">⛔ ' + st.venc + ' Poder/Nombr. Vencido</span>';
            if (st.crit > 0) return '<span class="soc-pill soc-pill--red">🚨 ' + st.crit + ' Crítico ≤ 60d</span>';
            if (st.prev > 0) return '<span class="soc-pill soc-pill--amber">⚠ ' + st.prev + ' Alerta ≤ 90d</span>';
            return '<span class="soc-pill soc-pill--green">✓ Poderes vigentes</span>';
        }

        function obtenerDescendientesGrupo(raizId) {
            var list = SOC_DATA.sociedades || [];
            var res = [];
            var vis = {};
            function rec(pid) {
                for (var i = 0; i < list.length; i++) {
                    var s = list[i];
                    if (s.sociedadMatrizId === pid && !vis[s.id]) {
                        vis[s.id] = true;
                        res.push(s);
                        rec(s.id);
                    }
                }
            }
            rec(raizId);
            return res;
        }

        function poblarSelectorMatrizOrg() {
            var sel = document.getElementById('filGrupoOrg');
            if (!sel) return;
            var cur = sel.value || '';
            var list = SOC_DATA.sociedades || [];
            var vistos = {};
            var opts = '<option value="">Todos los grupos y sociedades</option>';
            list.forEach(function (s) {
                var grp = String(s.clienteNombre || '').trim();
                if (grp && !vistos['G:' + grp.toLowerCase()]) {
                    vistos['G:' + grp.toLowerCase()] = true;
                    opts += '<option value="G:' + escS(grp) + '">Grupo: ' + escS(grp) + '</option>';
                }
            });
            list.filter(function (s) { return !s.sociedadMatrizId || s.sociedadMatrizId === 0; }).forEach(function (r) {
                if (r.razonSocial && !vistos['S:' + r.id]) {
                    vistos['S:' + r.id] = true;
                    opts += '<option value="S:' + r.id + '">' + escS(r.codigo + ' · ' + r.razonSocial) + '</option>';
                }
            });
            sel.innerHTML = opts;
            sel.value = cur;
            if (sel.value !== cur) sel.value = '';
        }

        function renderSubarbolFiliales(padreId, visitados) {
            if (orgFilialesColapsadas) return '';
            var list = SOC_DATA.sociedades || [];
            var hijas = list.filter(function (s) { return s.sociedadMatrizId === padreId && !visitados[s.id]; });
            if (!hijas.length) return '';

            var cols = hijas.map(function (h) {
                visitados[h.id] = true;
                var nietas = list.filter(function (x) { return x.sociedadMatrizId === h.id && !visitados[x.id]; });
                var pctMat = Math.min(100, Number(h.porcentajeControlMatriz || 0));
                var accs = (h.accionistas || []).filter(function (a) { return a.id !== h._matrizAccionistaId; });
                var estPill = h.estado === 'Activa'
                    ? '<span class="soc-pill soc-pill--green">● Activa</span>'
                    : (h.estado === 'En Constitución'
                        ? '<span class="soc-pill soc-pill--amber">◐ En Constitución</span>'
                        : '<span class="soc-pill soc-pill--slate">○ Inactiva</span>');

                var minorBox = accs.length
                    ? '<div class="org-minor-box"><strong style="font-size:10px;text-transform:uppercase;color:#3730A3;display:block;margin-bottom:2px;">Accionistas minoritarios</strong>' +
                      accs.map(function (a) {
                          return '<div>• ' + escS(a.nombreAccionista) + ' <strong>(' + fmtPct(a.porcentajeParticipacion) + ')</strong></div>';
                      }).join('') + '</div>'
                    : '';

                return '<div class="org-child-col">' +
                    '<div class="org-child-drop"><span class="org-drop-pct">' + fmtPct(pctMat) + ' directa</span></div>' +
                    '<div class="org-node-sub" onclick="abrirInspectorOrg(' + h.id + ')" title="Clic para abrir en el Inspector Corporativo">' +
                        '<div class="org-pct-banner">' +
                            '<span>' + flagSoc(h.pais) + escS(h.pais) + ' · <span class="font-code">' + escS(h.codigo) + '</span></span>' +
                            '<span class="soc-pill soc-pill--blue" style="padding:1px 7px;font-size:10px;">' + escS(h.tipoSocietario) + '</span>' +
                        '</div>' +
                        '<div class="org-sub-body">' +
                            '<div class="org-sub-tit">' + escS(h.razonSocial) + '</div>' +
                            '<div class="org-sub-id">ID Fiscal: <span class="font-code">' + escS(h.rucTaxId || 'No registrado') + '</span></div>' +
                            '<div class="org-sub-meta">' +
                                '<div><strong>Rep. Legal:</strong> ' + escS(h.representanteLegal || 'Por designar') + '</div>' +
                            '</div>' +
                            minorBox +
                            '<div class="org-sub-foot">' +
                                '<span><strong>Capital:</strong> <span class="font-code">' + fmtMon(h.capitalSuscrito, h.moneda) + '</span></span>' +
                                estPill +
                            '</div>' +
                        '</div>' +
                    '</div>' +
                    (nietas.length ? '<div class="org-stem-down"></div>' + renderSubarbolFiliales(h.id, visitados) : '') +
                '</div>';
            }).join('');

            return '<div class="org-children-row">' + cols + '</div>';
        }

        function renderOrganigrama() {
            var wrap = document.getElementById('orgTreeWrap');
            if (!wrap) return;
            var selGrp = ((document.getElementById('filGrupoOrg') || {}).value || '').trim();
            var qOrg = ((document.getElementById('txtBusOrg') || {}).value || '').trim().toLowerCase();
            var fp = (document.getElementById('filPaisSoc').value || '').toLowerCase();
            var fc = parseInt(document.getElementById('filCliSoc').value, 10) || 0;

            var list = SOC_DATA.sociedades || [];
            var raices = list.filter(function (s) {
                if (s.sociedadMatrizId && s.sociedadMatrizId > 0) return false;
                if (fc > 0 && s.clienteId !== fc) return false;
                var desc = obtenerDescendientesGrupo(s.id);
                var nodosGrupo = [s].concat(desc);
                if (selGrp) {
                    if (selGrp.indexOf('G:') === 0) {
                        var gNom = selGrp.substring(2).toLowerCase();
                        if (!nodosGrupo.some(function (n) { return String(n.clienteNombre || '').trim().toLowerCase() === gNom; })) return false;
                    } else if (selGrp.indexOf('S:') === 0) {
                        var sId = parseInt(selGrp.substring(2), 10) || 0;
                        if (s.id !== sId) return false;
                    }
                }
                if (fp) {
                    var tieneHijaPais = desc.some(function (h) { return String(h.pais || '').toLowerCase() === fp; });
                    if (String(s.pais || '').toLowerCase() !== fp && !tieneHijaPais) return false;
                }
                if (qOrg) {
                    var coincide = nodosGrupo.some(function (n) {
                        var hay = (n.codigo + ' ' + n.razonSocial + ' ' + (n.clienteNombre || '') + ' ' + (n.rucTaxId || '') + ' ' + (n.pais || '')).toLowerCase();
                        return hay.indexOf(qOrg) >= 0;
                    });
                    if (!coincide) return false;
                }
                return true;
            });

            if (!raices.length) {
                wrap.innerHTML = '<div style="text-align:center;color:#64748B;padding:32px;">No hay estructuras societarias para mostrar con el filtro actual.</div>';
                return;
            }

            var gruposHolding = [];
            var independientes = [];
            raices.forEach(function (r) {
                var hijasDirectas = list.filter(function (x) { return x.sociedadMatrizId === r.id; });
                if (hijasDirectas.length > 0) gruposHolding.push(r);
                else independientes.push(r);
            });

            var visitados = {};
            var htmlGrupos = gruposHolding.map(function (r) {
                visitados[r.id] = true;
                var desc = obtenerDescendientesGrupo(r.id);
                var hijasDirectas = list.filter(function (x) { return x.sociedadMatrizId === r.id; });
                var todosNodos = [r].concat(desc);
                var capConsolidado = 0;
                var paisesMap = {};
                var paisesArr = [];
                todosNodos.forEach(function (n) {
                    capConsolidado += Number(n.capitalSuscrito || 0);
                    var p = String(n.pais || 'Ecuador');
                    if (!paisesMap[p]) { paisesMap[p] = true; paisesArr.push(p); }
                });
                var banderasGrupo = paisesArr.map(function (p) { return '<span>' + flagSoc(p) + escS(p) + '</span>'; }).join(' · ');
                var subTree = (!orgFilialesColapsadas && hijasDirectas.length > 0)
                    ? ('<div class="org-stem-down"></div>' + renderSubarbolFiliales(r.id, visitados))
                    : '';

                var estRootPill = r.estado === 'Activa'
                    ? '<span class="soc-pill soc-pill--green">● Activa</span>'
                    : (r.estado === 'En Constitución'
                        ? '<span class="soc-pill soc-pill--amber">◐ En Constitución</span>'
                        : '<span class="soc-pill soc-pill--slate">○ Inactiva</span>');

                return '<div class="org-holding-panel">' +
                    '<div class="org-holding-hdr">' +
                        '<div class="org-holding-title">' +
                            '<span>🏢 Grupo Empresarial: ' + escS(r.clienteNombre || r.razonSocial) + '</span>' +
                        '</div>' +
                        '<div class="org-holding-kpis">' +
                            '<span class="org-holding-kpi-pill">Entidades: <strong>' + todosNodos.length + '</strong> (1 Matriz + ' + desc.length + ' Filiales)</span>' +
                            '<span class="org-holding-kpi-pill">Presencia: ' + banderasGrupo + '</span>' +
                            '<span class="org-holding-kpi-pill">Capital Consolidado: <strong class="font-code">' + fmtMon(capConsolidado, r.moneda) + '</strong></span>' +
                        '</div>' +
                    '</div>' +
                    '<div class="org-group-block">' +
                        '<div class="org-node-root" onclick="abrirInspectorOrg(' + r.id + ')" title="Clic para inspeccionar Matriz">' +
                            '<div class="org-root-top">' +
                                '<span style="font-size:11px;font-weight:700;color:#BAE6FD;">' + flagSoc(r.pais) + escS(r.pais) + ' · ' + escS(r.tipoSocietario) + '</span>' +
                                '<span class="org-badge-hold font-code">' + escS(r.codigo) + '</span>' +
                            '</div>' +
                            '<div class="org-root-tit">' + escS(r.razonSocial) + '</div>' +
                            '<div class="org-root-sub">ID Fiscal: <span class="font-code">' + escS(r.rucTaxId || 'No registrado') + '</span> · Rep. Legal: ' + escS(r.representanteLegal || 'Por designar') + '</div>' +
                            '<div style="display:flex;justify-content:space-between;align-items:center;padding-top:9px;border-top:1px solid rgba(255,255,255,.18);font-size:11.5px;color:#E0F2FE;">' +
                                '<span>Capital: <strong class="font-code" style="color:#FFFFFF;">' + fmtMon(r.capitalSuscrito, r.moneda) + '</strong></span>' +
                                estRootPill +
                            '</div>' +
                        '</div>' +
                        subTree +
                    '</div>' +
                '</div>';
            }).join('');

            var indepConAcc = independientes.filter(function (x) { return (x.accionistas || []).length > 0; });
            var indepSinAcc = independientes.filter(function (x) { return !(x.accionistas || []).length; });

            var htmlIndepAcc = indepConAcc.map(function (ind) {
                var accs = ind.accionistas || [];
                var estInd = ind.estado === 'Activa'
                    ? '<span class="soc-pill soc-pill--green">● Activa</span>'
                    : (ind.estado === 'En Constitución'
                        ? '<span class="soc-pill soc-pill--amber">◐ En Constitución</span>'
                        : '<span class="soc-pill soc-pill--slate">○ Inactiva</span>');

                var accCols = accs.map(function (a) {
                    return '<div class="org-acc-col">' +
                        '<div class="org-acc-node">' +
                            '<div style="display:flex;justify-content:space-between;align-items:center;gap:4px;margin-bottom:4px;">' +
                                '<span style="font-size:10px;font-weight:800;color:#475569;text-transform:uppercase;">' + escS(a.tipoPersona || 'Accionista') + '</span>' +
                                '<span class="soc-pill" style="background:#0f4c81;color:#fff;font-size:10px;">' + fmtPct(a.porcentajeParticipacion) + '</span>' +
                            '</div>' +
                            '<div style="font-size:12.5px;font-weight:800;color:#0F172A;line-height:1.25;">' + escS(a.nombreAccionista) + '</div>' +
                            (a.identificacion ? '<div class="font-code" style="font-size:10.5px;color:#64748B;margin-top:2px;">ID: ' + escS(a.identificacion) + '</div>' : '') +
                        '</div>' +
                        '<div class="org-acc-drop"></div>' +
                    '</div>';
                }).join('');

                return '<div class="org-holding-panel">' +
                    '<div class="org-holding-hdr">' +
                        '<div class="org-holding-title"><span>🏛️ Composición Accionaria: ' + escS(ind.razonSocial) + '</span></div>' +
                        '<div class="org-holding-kpis">' +
                            '<span class="org-holding-kpi-pill">Accionistas: <strong>' + accs.length + '</strong></span>' +
                            '<span class="org-holding-kpi-pill">Capital: <strong class="font-code">' + fmtMon(ind.capitalSuscrito, ind.moneda) + '</strong></span>' +
                        '</div>' +
                    '</div>' +
                    '<div class="org-group-block">' +
                        '<div class="org-acc-row">' + accCols + '</div>' +
                        '<div class="org-child-drop" style="margin-top:0;height:30px;"><span class="org-drop-pct">' + fmtPct(sumaPctAccionistas(ind)) + '</span></div>' +
                        '<div class="org-node-sub" style="width:340px;" onclick="abrirInspectorOrg(' + ind.id + ')" title="Clic para abrir en el Inspector Corporativo">' +
                            '<div class="org-pct-banner">' +
                                '<span>' + flagSoc(ind.pais) + escS(ind.pais) + ' · <span class="font-code">' + escS(ind.codigo) + '</span></span>' +
                                '<span class="soc-pill soc-pill--blue" style="padding:1px 7px;font-size:10px;">' + escS(ind.tipoSocietario) + '</span>' +
                            '</div>' +
                            '<div class="org-sub-body">' +
                                '<div class="org-sub-tit">' + escS(ind.razonSocial) + '</div>' +
                                '<div class="org-sub-id">ID Fiscal: <span class="font-code">' + escS(ind.rucTaxId || 'No registrado') + '</span></div>' +
                                '<div class="org-sub-meta"><div><strong>Rep. Legal:</strong> ' + escS(ind.representanteLegal || 'Por designar') + '</div></div>' +
                                '<div class="org-sub-foot"><span><strong>Capital:</strong> <span class="font-code">' + fmtMon(ind.capitalSuscrito, ind.moneda) + '</span></span>' + estInd + '</div>' +
                            '</div>' +
                        '</div>' +
                    '</div>' +
                '</div>';
            }).join('');

            var htmlIndep = htmlIndepAcc;
            if (indepSinAcc.length > 0) {
                htmlIndep += '<div class="org-indep-panel">' +
                    '<div class="org-indep-hdr">' +
                        '<div style="font-size:13.5px;font-weight:800;color:#0F315F;">Entidades Independientes (' + indepSinAcc.length + ')</div>' +
                        '<div style="font-size:11.5px;color:#64748B;">Sociedades sin matriz ni accionistas registrados aún</div>' +
                    '</div>' +
                    '<div class="org-indep-grid">' +
                        indepSinAcc.map(function (ind) {
                            return '<div class="org-indep-card" onclick="abrirInspectorOrg(' + ind.id + ')" title="Clic para abrir Inspector Corporativo">' +
                                '<div style="display:flex;justify-content:space-between;align-items:center;margin-bottom:6px;">' +
                                    '<span class="font-code" style="font-size:11px;font-weight:800;color:#0F315F;">' + escS(ind.codigo) + '</span>' +
                                    '<span class="soc-pill soc-pill--blue">' + escS(ind.tipoSocietario) + '</span>' +
                                '</div>' +
                                '<div style="font-size:13.5px;font-weight:800;color:#0F172A;margin-bottom:3px;">' + flagSoc(ind.pais) + escS(ind.razonSocial) + '</div>' +
                                '<div style="font-size:11px;color:#64748B;margin-bottom:8px;">' + escS(ind.pais) + (ind.rucTaxId ? ' · ID: <span class="font-code">' + escS(ind.rucTaxId) + '</span>' : '') + '</div>' +
                                '<div style="font-size:11.5px;color:#334155;margin-bottom:6px;">' +
                                    '<div><strong>Capital:</strong> <span class="font-code">' + fmtMon(ind.capitalSuscrito, ind.moneda) + '</span></div>' +
                                    '<div><strong>Rep. Legal:</strong> ' + escS(ind.representanteLegal || 'Por designar') + '</div>' +
                                '</div>' +
                            '</div>';
                        }).join('') +
                    '</div>' +
                '</div>';
            }

            wrap.innerHTML = '<div id="orgZoomStage" class="org-zoom-stage" style="transform:scale(' + orgZoomLevel + ');">' + htmlGrupos + htmlIndep + '</div>';

            var totSocs = 0, totCap = 0;
            var paisesUnicos = {};
            gruposHolding.forEach(function (r) {
                var nodos = [r].concat(obtenerDescendientesGrupo(r.id));
                nodos.forEach(function (n) {
                    totSocs++;
                    totCap += Number(n.capitalSuscrito || 0);
                    if (n.pais) paisesUnicos[String(n.pais)] = true;
                });
            });
            independientes.forEach(function (ind) {
                totSocs++;
                totCap += Number(ind.capitalSuscrito || 0);
                if (ind.pais) paisesUnicos[String(ind.pais)] = true;
            });

            var footBar = document.getElementById('orgFooterBar');
            if (footBar) {
                footBar.innerHTML =
                    '<div style="display:flex;gap:14px;align-items:center;flex-wrap:wrap;">' +
                        '<span><span class="org-leg-dot" style="background:#0f4c81;"></span>Sociedad Matriz / Holding</span>' +
                        '<span><span class="org-leg-dot" style="background:#EEF2FF;border:1px solid #BAE6FD;"></span>Subsidiaria / Entidad</span>' +
                        '<span><span style="color:#047857;font-weight:800;">●</span> Activa</span>' +
                        '<span><span style="color:#B45309;font-weight:800;">◐</span> En Constitución</span>' +
                    '</div>' +
                    '<div style="display:flex;gap:14px;align-items:center;flex-wrap:wrap;font-weight:700;color:#0F172A;">' +
                        '<span>Sociedades: <strong>' + totSocs + '</strong></span>' +
                        '<span>Países: <strong>' + Object.keys(paisesUnicos).length + '</strong></span>' +
                        '<span>Capital Consolidado: <strong class="font-code">' + fmtMon(totCap, 'USD') + '</strong></span>' +
                    '</div>';
            }
        }

        function abrirInspectorOrg(socId) {
            var s = buscarSociedad(socId);
            if (!s) return;
            document.getElementById('inspSocCod').textContent = s.codigo + ' · ' + s.tipoSocietario + ' · ' + s.estado.toUpperCase();
            document.getElementById('inspSocTit').innerHTML = flagSoc(s.pais) + escS(s.razonSocial);

            var pctMat = Number(s.porcentajeControlMatriz || 0);
            var accs = s.accionistas || [];
            var pods = (SOC_DATA.poderes || []).filter(function (p) { return p.sociedadId === s.id; });

            var accHtml = '';
            if (s.sociedadMatrizId > 0) {
                accHtml += '<div style="display:flex;justify-content:space-between;padding:6px 0;border-bottom:1px solid #E2E8F0;font-size:12px;">' +
                    '<div><strong>🏢 ' + escS(s.matrizNombre) + '</strong> <span class="soc-pill soc-pill--navy">Matriz</span></div>' +
                    '<strong class="font-code">' + fmtPct(pctMat) + '</strong></div>';
            }
            if (accs.length > 0) {
                accHtml += accs.map(function (a) {
                    return '<div style="display:flex;justify-content:space-between;padding:6px 0;border-bottom:1px solid #E2E8F0;font-size:12px;">' +
                        '<div><strong>' + escS(a.nombreAccionista) + '</strong><div style="font-size:10.5px;color:#64748B;">' + escS(a.tipoPersona) + (a.identificacion ? ' · ' + escS(a.identificacion) : '') + '</div></div>' +
                        '<div style="text-align:right;"><strong class="font-code">' + fmtPct(a.porcentajeParticipacion) + '</strong><div class="font-code" style="font-size:10.5px;color:#64748B;">' + fmtMon(a.capitalAportado, s.moneda) + '</div></div></div>';
                }).join('');
            }
            if (!accHtml) {
                accHtml = '<div style="font-size:12px;color:#94A3B8;">Sin accionistas registrados aún.</div>';
            }

            var podHtml = pods.length
                ? pods.map(function (p) {
                    var bdg = p.nivelAlerta === 'REVOCADO'
                        ? '<span class="soc-pill soc-pill--slate">⊘ Revocado</span>'
                        : (p.nivelAlerta === 'VENCIDO'
                            ? '<span class="soc-pill soc-pill--darkred">⛔ Vencido</span>'
                            : (p.nivelAlerta === 'CRITICO_60'
                                ? '<span class="soc-pill soc-pill--red">🚨 Crítico (' + p.diasRestantes + 'd)</span>'
                                : (p.nivelAlerta === 'ALERTA_90'
                                    ? '<span class="soc-pill soc-pill--amber">⚠ Alerta (' + p.diasRestantes + 'd)</span>'
                                    : '<span class="soc-pill soc-pill--green">● Vigente</span>')));
                    return '<div style="padding:7px 0;border-bottom:1px solid #E2E8F0;font-size:12px;">' +
                        '<div style="display:flex;justify-content:space-between;align-items:center;gap:6px;">' +
                            '<strong>' + escS(p.apoderado) + '</strong>' + bdg +
                        '</div>' +
                        '<div style="font-size:11px;color:#475569;margin-top:2px;">' + escS(p.tipoInstrumento + ' · ' + p.cargoTipoPoder) + ' · Vence: <strong>' + escS(p.fechaVencimientoFmt) + '</strong></div>' +
                    '</div>';
                }).join('')
                : '<div style="font-size:12px;color:#94A3B8;">Sin nombramientos o poderes vinculados.</div>';

            var actasSoc = (SOC_DATA.actas || []).filter(function (a) { return a.sociedadId === s.id; });
            var actasHtml = actasSoc.length
                ? actasSoc.map(function (a) {
                    return '<div style="padding:7px 0;border-bottom:1px solid #E2E8F0;font-size:12px;">' +
                        '<div style="display:flex;justify-content:space-between;align-items:center;gap:6px;">' +
                            '<strong class="font-code" style="color:#0f4c81;">' + escS(a.numeroActa) + '</strong>' +
                            '<span class="soc-pill soc-pill--blue" style="font-size:10px;">' + escS(a.fechaJuntaFmt || a.fechaJunta || '') + '</span>' +
                        '</div>' +
                        '<div style="font-weight:700;color:#0F172A;margin-top:2px;">' + escS(a.tipoJunta) + '</div>' +
                        '<div style="font-size:11px;color:#475569;margin-top:2px;">' + escS(a.resolucionesClave || a.ordenDelDia || '') + '</div>' +
                        '<div style="font-size:10.5px;color:#64748B;margin-top:2px;">Estado: <strong>' + escS(a.estadoInscripcion || 'Pendiente') + '</strong></div>' +
                    '</div>';
                }).join('')
                : '<div style="font-size:12px;color:#94A3B8;">Sin actas o reformas registradas para esta sociedad.</div>';

            document.getElementById('inspSocBody').innerHTML =
                '<div class="org-insp-tabs" style="margin:-16px -18px 8px;">' +
                    '<span class="org-insp-tab active" data-it="ACC" onclick="cambiarTabInspectorOrg(\'ACC\', this)">Accionistas (' + accs.length + ')</span>' +
                    '<span class="org-insp-tab" data-it="POD" onclick="cambiarTabInspectorOrg(\'POD\', this)">Rep. Legales / Poderes (' + pods.length + ')</span>' +
                    '<span class="org-insp-tab" data-it="ACT" onclick="cambiarTabInspectorOrg(\'ACT\', this)">Reformas / Actas / Docs (' + actasSoc.length + ')</span>' +
                '</div>' +
                '<div id="inspTabACC">' +
                    '<div class="org-insp-sec" style="margin-bottom:10px;">' +
                        '<div class="org-insp-sec-tit">Estructura de Propiedad y Socios</div>' +
                        accHtml +
                    '</div>' +
                    '<div class="org-insp-sec">' +
                        '<div class="org-insp-sec-tit">Capital y Datos Registrales</div>' +
                        '<div style="display:grid;grid-template-columns:1fr 1fr;gap:8px;font-size:12px;">' +
                            '<div><span class="soc-lbl">RUC / Tax ID</span><strong class="font-code">' + escS(s.rucTaxId || '-') + '</strong></div>' +
                            '<div><span class="soc-lbl">País</span><strong>' + flagSoc(s.pais) + escS(s.pais) + '</strong></div>' +
                            '<div><span class="soc-lbl">Capital Suscrito</span><strong class="font-code">' + fmtMon(s.capitalSuscrito, s.moneda) + '</strong></div>' +
                            '<div><span class="soc-lbl">Capital Pagado</span><strong class="font-code">' + fmtMon(s.capitalPagado, s.moneda) + '</strong></div>' +
                        '</div>' +
                    '</div>' +
                '</div>' +
                '<div id="inspTabPOD" style="display:none;">' +
                    '<div class="org-insp-sec" style="margin-bottom:10px;">' +
                        '<div class="org-insp-sec-tit">Representante Legal / Administración</div>' +
                        '<div style="font-size:12.5px;"><strong>' + escS(s.representanteLegal || 'Por designar') + '</strong></div>' +
                    '</div>' +
                    '<div class="org-insp-sec">' +
                        '<div class="org-insp-sec-tit">Nombramientos y Poderes Vigentes (' + pods.length + ')</div>' +
                        podHtml +
                    '</div>' +
                '</div>' +
                '<div id="inspTabACT" style="display:none;">' +
                    '<div class="org-insp-sec" style="margin-bottom:10px;">' +
                        '<div class="org-insp-sec-tit">Constitución y Registro</div>' +
                        '<div style="font-size:12px;display:flex;flex-direction:column;gap:4px;">' +
                            '<div><strong>Forma:</strong> ' + escS(s.formaConstitucion || '-') + '</div>' +
                            '<div><strong>Registro / Inscripción:</strong> ' + escS(s.registroInscripcion || '-') + '</div>' +
                        '</div>' +
                    '</div>' +
                    '<div class="org-insp-sec">' +
                        '<div class="org-insp-sec-tit">Reformas, Actas y Resoluciones (' + actasSoc.length + ')</div>' +
                        actasHtml +
                    '</div>' +
                '</div>';

            var btnFicha = document.getElementById('btnInspAbrirFicha');
            btnFicha.onclick = function () {
                cerrarInspectorOrg();
                abrirFichaSociedad(s.id);
            };

            document.getElementById('orgInspBg').classList.add('open');
        }

        function cambiarTabInspectorOrg(tab, el) {
            ['ACC', 'POD', 'ACT'].forEach(function (t) {
                var p = document.getElementById('inspTab' + t);
                if (p) p.style.display = t === tab ? '' : 'none';
            });
            document.querySelectorAll('.org-insp-tab').forEach(function (x) {
                x.classList.toggle('active', x === el);
            });
        }

        function cerrarInspectorOrg() {
            document.getElementById('orgInspBg').classList.remove('open');
        }

        function imprimirOrganigramaSoc() {
            var wrap = document.getElementById('orgTreeWrap');
            if (!wrap) return;

            var oldFrame = document.getElementById('iframePrintOrgSoc');
            if (oldFrame && oldFrame.parentNode) oldFrame.parentNode.removeChild(oldFrame);

            var stylesHtml = '';
            var nodes = document.querySelectorAll('head link[rel="stylesheet"], head style, style');
            for (var i = 0; i < nodes.length; i++) {
                var n = nodes[i];
                if (n.tagName.toLowerCase() === 'link') {
                    if (n.href && n.href.toLowerCase().indexOf('legaltypography') >= 0) {
                        stylesHtml += '<link rel="stylesheet" href="' + n.href + '" />';
                    }
                } else if (n.tagName.toLowerCase() === 'style') {
                    if (n.innerHTML.indexOf('.org-canvas') >= 0) {
                        stylesHtml += '<style>' + n.innerHTML + '</style>';
                    }
                }
            }

            var printRules = '<style>' +
                '@page { size: A4 landscape; margin: 10mm; }' +
                '* { -webkit-print-color-adjust: exact !important; print-color-adjust: exact !important; box-sizing: border-box; }' +
                'html, body { font-family: "Plus Jakarta Sans", "Segoe UI", Arial, sans-serif; margin: 0 !important; padding: 0 !important; height: auto !important; min-height: 0 !important; overflow: visible !important; background: #FFFFFF !important; color: #0F172A; }' +
                '.org-canvas { background: #FFFFFF !important; overflow: visible !important; padding: 4px 0 0 !important; margin: 0 !important; display: flex; flex-direction: column; align-items: center; zoom: 0.78; }' +
                '#orgZoomStage, .org-zoom-stage { transform: none !important; width: 100% !important; margin: 0 auto !important; display: flex; flex-direction: column; align-items: center; }' +
                '.org-holding-panel { break-inside: avoid !important; page-break-inside: avoid !important; box-shadow: none !important; border: none !important; background: transparent !important; margin: 0 0 6px 0 !important; width: 100%; }' +
                '.org-group-block { padding: 8px 6px 10px !important; margin: 0 auto !important; min-width: 0 !important; }' +
                '.org-holding-hdr, .org-holding-kpis, .org-indep-panel, .org-inspect-link { display: none !important; }' +
                '.org-print-footer { margin-top: 8px; padding-top: 7px; border-top: 1.5px solid #CBD5E1; display: flex; justify-content: space-between; align-items: center; gap: 12px; font-size: 10.5px; color: #334155; }' +
                '@media print { html, body { margin: 0 !important; padding: 0 !important; height: auto !important; min-height: 0 !important; } .org-canvas { zoom: 0.78; } }' +
                '</style>';

            var clone = wrap.cloneNode(true);
            var toRemove = clone.querySelectorAll('.org-holding-hdr, .org-holding-kpis, .org-indep-panel, .org-inspect-link');
            for (var rIdx = 0; rIdx < toRemove.length; rIdx++) {
                if (toRemove[rIdx].parentNode) toRemove[rIdx].parentNode.removeChild(toRemove[rIdx]);
            }

            var selGrpEl = document.getElementById('filGrupoOrg');
            var grpTxt = (selGrpEl && selGrpEl.selectedIndex > 0) ? selGrpEl.options[selGrpEl.selectedIndex].text : '';
            var busTxt = ((document.getElementById('txtBusOrg') || {}).value || '').trim();
            var filtroResumen = grpTxt || busTxt || 'Todos los grupos y sociedades';
            var hoy = new Date();
            var fechaCorte = String(hoy.getDate()).padStart(2, '0') + '/' + String(hoy.getMonth() + 1).padStart(2, '0') + '/' + hoy.getFullYear();

            var footBarEl = document.getElementById('orgFooterBar');
            var footHtml = '<div class="org-print-footer">' + (footBarEl ? footBarEl.innerHTML : '') + '</div>';

            var hdrHtml =
                '<div style="display:flex;justify-content:space-between;align-items:flex-end;border-bottom:2px solid #0f4c81;padding-bottom:6px;margin-bottom:8px;">' +
                    '<div>' +
                        '<h2 style="color:#0f4c81;margin:0;font-size:15.5px;font-weight:800;">Numeros-Asesoría Legal y Tributaria · Reporte Oficial de Estructura Societaria</h2>' +
                        '<div style="font-size:11px;color:#475569;font-weight:600;margin-top:2px;">Grupo filtrado: <strong style="color:#0F172A;">' + escS(filtroResumen) + '</strong></div>' +
                    '</div>' +
                    '<div style="font-size:11px;color:#475569;font-weight:700;">Fecha de corte: ' + fechaCorte + '</div>' +
                '</div>';

            var iframe = document.createElement('iframe');
            iframe.id = 'iframePrintOrgSoc';
            iframe.style.cssText = 'position:fixed;right:0;bottom:0;width:0;height:0;border:0;visibility:hidden;pointer-events:none;';
            document.body.appendChild(iframe);

            var iw = iframe.contentWindow || iframe;
            var idoc = iw.document || iframe.contentDocument;
            idoc.open();
            idoc.write('<!DOCTYPE html><html><head><meta charset="utf-8" /><title>Numeros-Asesoría Legal y Tributaria · Estructura Corporativa Matriz–Subsidiarias</title>' +
                stylesHtml + printRules + '</head><body>' +
                hdrHtml +
                '<div class="org-canvas">' + clone.innerHTML + '</div>' +
                footHtml +
                '</body></html>');
            idoc.close();

            function limpiarIframePrint() {
                if (iframe && iframe.parentNode) iframe.parentNode.removeChild(iframe);
            }
            iw.onafterprint = limpiarIframePrint;

            setTimeout(function () {
                try {
                    iw.focus();
                    iw.print();
                } catch (e) { }
                setTimeout(limpiarIframePrint, 3000);
            }, 300);
        }

        function renderSociedades() {
            var fp = (document.getElementById('filPaisSoc').value || '').toLowerCase();
            var fc = parseInt(document.getElementById('filCliSoc').value, 10) || 0;
            var q = (document.getElementById('txtBusSoc').value || '').trim().toLowerCase();

            var list = (SOC_DATA.sociedades || []).filter(function (s) {
                if (fp && String(s.pais || '').toLowerCase() !== fp) return false;
                if (fc > 0 && s.clienteId !== fc) return false;
                if (q) {
                    var hay = (s.codigo + ' ' + s.razonSocial + ' ' + s.rucTaxId + ' ' + s.pais + ' ' + s.clienteNombre + ' ' + s.representanteLegal).toLowerCase();
                    if (hay.indexOf(q) < 0) return false;
                }
                return true;
            });

            document.getElementById('lblSocCnt').textContent = list.length;
            var tb = document.getElementById('tbSociedades');
            if (!list.length) {
                tb.innerHTML = '<tr><td colspan="6" style="text-align:center;color:#94A3B8;padding:26px;">No se encontraron sociedades con los filtros seleccionados.</td></tr>';
                return;
            }

            tb.innerHTML = list.map(function (s) {
                var estPill = s.estado === 'Activa'
                    ? '<span class="soc-pill soc-pill--green">● Activa</span>'
                    : (s.estado === 'En Constitución'
                        ? '<span class="soc-pill soc-pill--amber">◐ En Constitución</span>'
                        : '<span class="soc-pill soc-pill--slate">○ Inactiva</span>');

                var matHtml = s.sociedadMatrizId > 0
                    ? '<div style="font-weight:700;color:#1E3A8A;font-size:12px;">↳ Filial de ' + escS(s.matrizNombre) + ' <span class="soc-pill soc-pill--navy">' + fmtPct(s.porcentajeControlMatriz) + '</span></div>'
                    : '<div style="font-weight:700;color:#0F315F;font-size:12px;">Matriz / Independiente</div>';
                if (s.clienteNombre) {
                    matHtml += '<div style="font-size:11px;color:#64748B;margin-top:2px;">Grupo: ' + escS(s.clienteNombre) + '</div>';
                }

                var totAsig = Math.min(100, s._matrizAccionistaId > 0 ? sumaPctAccionistas(s) : (Number(s.porcentajeControlMatriz || 0) + sumaPctAccionistas(s)));

                return '<tr>' +
                    '<td>' +
                        '<div style="display:flex;align-items:center;gap:6px;flex-wrap:wrap;">' +
                            '<span class="font-code" style="background:#F1F5F9;border:1px solid #E2E8F0;color:#0f4c81;font-size:10.5px;font-weight:800;padding:1px 7px;border-radius:6px;white-space:nowrap;">' + escS(s.codigo) + '</span>' +
                            '<span style="font-weight:800;color:#0F172A;">' + flagSoc(s.pais) + escS(s.razonSocial) + '</span>' +
                        '</div>' +
                        '<div style="font-size:11px;color:#64748B;margin-top:3px;">' + escS(s.pais) + (s.rucTaxId ? ' · ID: <span class="font-code">' + escS(s.rucTaxId) + '</span>' : '') + (s.formaConstitucion ? ' · ' + escS(s.formaConstitucion) : '') + '</div>' +
                    '</td>' +
                    '<td>' +
                        '<span class="soc-pill soc-pill--blue" style="margin-bottom:4px;">' + escS(s.tipoSocietario) + '</span>' +
                        matHtml +
                    '</td>' +
                    '<td>' +
                        '<div class="font-code" style="font-weight:700;color:#0F172A;">' + fmtMon(s.capitalSuscrito, s.moneda) + '</div>' +
                        '<div style="font-size:11px;color:#64748B;">Pagado: ' + fmtMon(s.capitalPagado, s.moneda) + ' · ' + fmtPct(totAsig) + '</div>' +
                    '</td>' +
                    '<td>' +
                        '<div style="font-weight:700;color:#1E293B;">' + escS(s.representanteLegal || 'Por designar') + '</div>' +
                        '<div style="font-size:11px;color:#64748B;">' + escS(s.registroInscripcion || 'Sin registro mercantil') + '</div>' +
                    '</td>' +
                    '<td>' + estPill + '</td>' +
                    '<td style="text-align:right;white-space:nowrap;">' +
                        '<span role="button" tabindex="0" class="soc-btn-sec" onclick="abrirFichaSociedad(' + s.id + ')">Ficha (' + (s.accionistas ? s.accionistas.length : 0) + ')</span> ' +
                        '<span role="button" tabindex="0" class="soc-btn-sec soc-btn-icon" title="Editar sociedad" onclick="abrirModalSociedad(' + s.id + ')">✎</span> ' +
                        '<span role="button" tabindex="0" class="soc-btn-sec soc-btn-del soc-btn-icon" title="Eliminar sociedad" onclick="eliminarSociedad(' + s.id + ')">🗑</span>' +
                    '</td>' +
                '</tr>';
            }).join('');
        }

        function renderPoderes() {
            var fp = (document.getElementById('filPaisSoc').value || '').toLowerCase();
            var fc = parseInt(document.getElementById('filCliSoc').value, 10) || 0;
            var q = (document.getElementById('txtBusSoc').value || '').trim().toLowerCase();

            var list = (SOC_DATA.poderes || []).filter(function (p) {
                if (fp && String(p.sociedadPais || '').toLowerCase() !== fp) return false;
                if (fc > 0 && p.clienteId !== fc) return false;
                if (soloAlertasPoderes && !(p.nivelAlerta === 'ALERTA_90' || p.nivelAlerta === 'CRITICO_60' || p.nivelAlerta === 'VENCIDO')) return false;
                if (q) {
                    var hay = (p.sociedadCodigo + ' ' + p.sociedadNombre + ' ' + p.apoderado + ' ' + p.identificacion + ' ' + p.cargoTipoPoder + ' ' + p.notariaRegistro).toLowerCase();
                    if (hay.indexOf(q) < 0) return false;
                }
                return true;
            });

            document.getElementById('lblPodCnt').textContent = list.length;
            var tb = document.getElementById('tbPoderes');
            if (!list.length) {
                tb.innerHTML = '<tr><td colspan="8" style="text-align:center;color:#94A3B8;padding:26px;">No hay nombramientos o poderes que coincidan con el filtro actual.</td></tr>';
                return;
            }

            tb.innerHTML = list.map(function (p) {
                var semHtml = '';
                var esAlerta = false;
                if (p.nivelAlerta === 'REVOCADO' || String(p.estado || '').toLowerCase() === 'revocado') {
                    semHtml = '<span class="soc-pill soc-pill--slate">⊘ Revocado</span>';
                } else if (p.nivelAlerta === 'VENCIDO') {
                    esAlerta = true;
                    semHtml = '<span class="soc-pill soc-pill--darkred">⛔ Vencido · Riesgo de Acefalía (hace ' + Math.abs(p.diasRestantes) + 'd)</span>';
                } else if (p.nivelAlerta === 'CRITICO_60') {
                    esAlerta = true;
                    semHtml = '<span class="soc-pill soc-pill--red">🚨 Crítico ≤ 60d (' + p.diasRestantes + ' días)</span>';
                } else if (p.nivelAlerta === 'ALERTA_90') {
                    esAlerta = true;
                    semHtml = '<span class="soc-pill soc-pill--amber">⚠ Alerta Preventiva ≤ 90d (' + p.diasRestantes + ' días)</span>';
                } else if (p.nivelAlerta === 'INDEFINIDO') {
                    semHtml = '<span class="soc-pill soc-pill--green">● Vigente · Indefinido</span>';
                } else {
                    semHtml = '<span class="soc-pill soc-pill--green">● Vigente (' + p.diasRestantes + ' días)</span>';
                }

                var btnTarea = '';
                if (p.tareaRenovacionCodigo) {
                    btnTarea = '<a href="Tareas.aspx" class="soc-pill soc-pill--blue" style="text-decoration:none;margin-right:4px;" title="Ver en módulo de Tareas">✓ Tarea ' + escS(p.tareaRenovacionCodigo) + '</a> ';
                } else if (esAlerta) {
                    btnTarea = '<span role="button" tabindex="0" class="soc-btn-sec soc-btn-warn" onclick="generarTareaRenovacion(' + p.id + ')">⚡ Generar Tarea de Renovación</span> ';
                }

                return '<tr>' +
                    '<td>' +
                        '<div style="font-weight:800;color:#0F172A;">' + flagSoc(p.sociedadPais) + escS(p.sociedadNombre) + '</div>' +
                        '<div class="font-code" style="font-size:11px;color:#64748B;">' + escS(p.sociedadCodigo) + ' · ' + escS(p.sociedadPais) + '</div>' +
                    '</td>' +
                    '<td>' +
                        '<div style="font-weight:700;color:#0F172A;">' + escS(p.apoderado) + '</div>' +
                        '<div class="font-code" style="font-size:11px;color:#64748B;">' + escS(p.identificacion || '-') + '</div>' +
                    '</td>' +
                    '<td>' +
                        '<div><span class="soc-pill soc-pill--navy">' + escS(p.tipoInstrumento) + '</span></div>' +
                        '<div style="font-weight:700;color:#1E293B;margin-top:3px;">' + escS(p.cargoTipoPoder) + '</div>' +
                    '</td>' +
                    '<td style="max-width:230px;font-size:11.5px;color:#334155;">' + escS(p.facultadesLimites || '-') + '</td>' +
                    '<td style="font-size:11.5px;color:#475569;">' + escS(p.notariaRegistro || '-') + '</td>' +
                    '<td>' +
                        '<div style="font-size:11.5px;color:#64748B;">Otorg.: ' + escS(p.fechaOtorgamientoFmt) + '</div>' +
                        '<div style="font-weight:700;color:#0F172A;">Vence: ' + escS(p.fechaVencimientoFmt) + '</div>' +
                    '</td>' +
                    '<td>' + semHtml + '</td>' +
                    '<td style="text-align:right;white-space:nowrap;">' +
                        btnTarea +
                        '<span role="button" tabindex="0" class="soc-btn-sec" onclick="abrirModalPoder(' + p.id + ')">Editar</span> ' +
                        '<span role="button" tabindex="0" class="soc-btn-sec soc-btn-del" onclick="eliminarPoder(' + p.id + ')">Eliminar</span>' +
                    '</td>' +
                '</tr>';
            }).join('');
        }

        function renderActas() {
            var fp = (document.getElementById('filPaisSoc').value || '').toLowerCase();
            var fc = parseInt(document.getElementById('filCliSoc').value, 10) || 0;
            var q = (document.getElementById('txtBusSoc').value || '').trim().toLowerCase();

            var list = (SOC_DATA.actas || []).filter(function (a) {
                if (fp && String(a.sociedadPais || '').toLowerCase() !== fp) return false;
                if (fc > 0 && a.clienteId !== fc) return false;
                if (q) {
                    var hay = (a.numeroActa + ' ' + a.sociedadNombre + ' ' + a.tipoJunta + ' ' + a.ordenDelDia + ' ' + a.resolucionesClave).toLowerCase();
                    if (hay.indexOf(q) < 0) return false;
                }
                return true;
            });

            document.getElementById('lblActCnt').textContent = list.length;
            var tb = document.getElementById('tbActas');
            if (!list.length) {
                tb.innerHTML = '<tr><td colspan="7" style="text-align:center;color:#94A3B8;padding:26px;">No hay actas registradas para los filtros seleccionados.</td></tr>';
                return;
            }

            tb.innerHTML = list.map(function (a) {
                var estPill = a.estadoInscripcion === 'Inscrita en Registro/SuperCías'
                    ? '<span class="soc-pill soc-pill--green">✓ ' + escS(a.estadoInscripcion) + '</span>'
                    : (a.estadoInscripcion === 'En Marginación Notarial'
                        ? '<span class="soc-pill soc-pill--amber">◐ ' + escS(a.estadoInscripcion) + '</span>'
                        : '<span class="soc-pill soc-pill--blue">● ' + escS(a.estadoInscripcion) + '</span>');

                return '<tr>' +
                    '<td><strong class="font-code" style="color:#0F315F;">' + escS(a.numeroActa) + '</strong></td>' +
                    '<td>' +
                        '<div style="font-weight:800;color:#0F172A;">' + flagSoc(a.sociedadPais) + escS(a.sociedadNombre) + '</div>' +
                        '<div class="font-code" style="font-size:11px;color:#64748B;">' + escS(a.sociedadCodigo) + '</div>' +
                    '</td>' +
                    '<td><span class="soc-pill soc-pill--navy">' + escS(a.tipoJunta) + '</span></td>' +
                    '<td>' +
                        '<div style="font-weight:700;color:#0F172A;">' + escS(a.fechaJuntaFmt) + '</div>' +
                        '<div style="font-size:11px;color:#64748B;">Quórum: <strong>' + fmtPct(a.quorumPorcentaje) + '</strong></div>' +
                    '</td>' +
                    '<td style="max-width:340px;">' +
                        '<div style="font-weight:700;color:#1E293B;font-size:12px;">' + escS(a.ordenDelDia) + '</div>' +
                        (a.resolucionesClave ? '<div style="font-size:11.5px;color:#475569;margin-top:3px;"><strong>Resoluciones:</strong> ' + escS(a.resolucionesClave) + '</div>' : '') +
                    '</td>' +
                    '<td>' + estPill + '</td>' +
                    '<td style="text-align:right;white-space:nowrap;">' +
                        '<span role="button" tabindex="0" class="soc-btn-sec" onclick="abrirModalActa(' + a.id + ')">Editar</span> ' +
                        '<span role="button" tabindex="0" class="soc-btn-sec soc-btn-del" onclick="eliminarActa(' + a.id + ')">Eliminar</span>' +
                    '</td>' +
                '</tr>';
            }).join('');
        }

        function sugerirFormaConstitucion(tipo) {
            if (tipo === 'S.A.S.') return 'Documento privado / Registro SuperCías';
            if (tipo === 'S.A.' || tipo === 'Cía. Ltda.' || tipo === 'Holding / Matriz') return 'Escritura pública / Registro Mercantil';
            if (tipo === 'Sucursal Extranjera') return 'Domiciliación / Escritura pública y SuperCías';
            return '';
        }

        var MONEDA_POR_PAIS = {
            'ecuador': 'USD', 'estados unidos': 'USD', 'usa': 'USD', 'panamá': 'USD', 'panama': 'USD',
            'perú': 'PEN', 'peru': 'PEN', 'colombia': 'COP', 'brasil': 'BRL', 'chile': 'CLP',
            'méxico': 'MXN', 'mexico': 'MXN', 'costa rica': 'CRC', 'portugal': 'EUR', 'españa': 'EUR',
            'espana': 'EUR', 'argentina': 'ARS', 'paraguay': 'PYG', 'uruguay': 'UYU', 'japón': 'JPY', 'japon': 'JPY'
        };

        function obtenerMonedaPorPais(pais) {
            var pRaw = String(pais || '').trim();
            var pKey = pRaw.toLowerCase();
            if (MONEDA_POR_PAIS[pKey]) return MONEDA_POR_PAIS[pKey];
            var catMon = (SOC_DATA.catalogos && SOC_DATA.catalogos.monedasPais) ? SOC_DATA.catalogos.monedasPais : {};
            if (catMon[pRaw]) return catMon[pRaw];
            return 'USD';
        }

        function alCambiarPaisSociedad(pais) {
            var selMon = document.getElementById('socMoneda');
            if (!selMon) return;
            var mon = obtenerMonedaPorPais(pais);
            selMon.value = mon;
            if (selMon.value !== mon) selMon.value = 'USD';
        }

        function alCambiarTipoSocietario(tipo) {
            var inp = document.getElementById('socForma');
            if (inp) inp.value = sugerirFormaConstitucion(tipo);
        }

        function alCambiarMatrizSoc() {
            var matId = parseInt(document.getElementById('socMatriz').value, 10) || 0;
            var inpPct = document.getElementById('socPctMatriz');
            if (matId > 0) {
                inpPct.disabled = false;
                if (Number(inpPct.value) <= 0) inpPct.value = '51.00';
            } else {
                inpPct.value = '0.00';
                inpPct.disabled = true;
            }
        }

        function abrirModalSociedad(id) {
            var s = id > 0 ? buscarSociedad(id) : null;
            document.getElementById('hdSocId').value = s ? s.id : 0;
            document.getElementById('lblModalSocTit').textContent = s ? ('Editar Sociedad · ' + s.codigo) : 'Nueva Sociedad';

            var cat = SOC_DATA.catalogos || {};
            var paises = (cat.paises && cat.paises.length) ? cat.paises.slice() : ['Ecuador', 'Brasil', 'Colombia', 'Perú', 'Argentina', 'Chile', 'Costa Rica', 'Paraguay', 'México', 'Portugal'];
            if (paises.indexOf('Otro país') < 0) paises.push('Otro país');
            if (s && s.pais && paises.indexOf(s.pais) < 0) paises.push(s.pais);
            document.getElementById('socPais').innerHTML = paises.map(function (p) {
                return '<option value="' + escS(p) + '">' + escS(p) + '</option>';
            }).join('');

            var cliOpts = '<option value="0">-- Sin cliente / Grupo general --</option>';
            (cat.clientes || []).forEach(function (c) {
                cliOpts += '<option value="' + c.id + '">' + escS(c.nombre) + '</option>';
            });
            document.getElementById('socCliente').innerHTML = cliOpts;

            var excluidos = {};
            if (s) {
                excluidos[s.id] = true;
                var desc = obtenerDescendientesGrupo(s.id);
                for (var dIdx = 0; dIdx < desc.length; dIdx++) excluidos[desc[dIdx].id] = true;
            }
            var paisSel = s ? s.pais : (paises[0] || 'Ecuador');
            document.getElementById('socRazon').value = s ? s.razonSocial : '';
            document.getElementById('socCodigo').value = s ? s.codigo : (SOC_DATA.siguienteCodigoSociedad || 'SOC-2026-006');
            document.getElementById('socRuc').value = s ? s.rucTaxId : '';
            document.getElementById('socPais').value = paisSel;
            document.getElementById('socCliente').value = s ? (s.clienteId || 0) : 0;
            document.getElementById('socTipo').value = s ? (s.tipoSocietario || '') : '';
            document.getElementById('socForma').value = s ? (s.formaConstitucion || '') : '';
            document.getElementById('socMoneda').value = s ? (s.moneda || obtenerMonedaPorPais(paisSel)) : obtenerMonedaPorPais(paisSel);
            document.getElementById('socCapSus').value = s ? s.capitalSuscrito : '';
            document.getElementById('socCapPag').value = s ? s.capitalPagado : '';
            document.getElementById('socFechaConst').value = s ? (s.fechaConstitucion || '') : '';
            document.getElementById('socRegInsc').value = s ? s.registroInscripcion : '';
            document.getElementById('socRepLegal').value = s ? s.representanteLegal : '';
            document.getElementById('socEstado').value = s ? s.estado : 'Activa';

            document.getElementById('modalSocBg').classList.add('open');
        }

        function cerrarModalSociedad() {
            document.getElementById('modalSocBg').classList.remove('open');
        }

        function hoyIsoLocal() {
            var d = new Date();
            var m = String(d.getMonth() + 1);
            var day = String(d.getDate());
            return d.getFullYear() + '-' + (m.length < 2 ? '0' + m : m) + '-' + (day.length < 2 ? '0' + day : day);
        }

        function esFechaFuturaIso(val) {
            if (!val) return false;
            return String(val).trim() > hoyIsoLocal();
        }

        function aplicarMaxFechasHoy() {
            var maxHoy = hoyIsoLocal();
            ['socFechaConst', 'podFechaOto', 'actFecha', 'accFecha'].forEach(function (id) {
                var el = document.getElementById(id);
                if (el) el.setAttribute('max', maxHoy);
            });
        }

        function guardarSociedad() {
            var id = parseInt(document.getElementById('hdSocId').value, 10) || 0;
            var razon = (document.getElementById('socRazon').value || '').trim();
            if (!razon) {
                Swal.fire({ icon: 'warning', title: 'Campo obligatorio', text: 'Ingresa la Razón Social de la sociedad.' });
                return;
            }
            var ruc = (document.getElementById('socRuc').value || '').trim();
            var pais = (document.getElementById('socPais').value || 'Ecuador').trim();
            if (!ruc) {
                Swal.fire({ icon: 'warning', title: 'RUC / Tax ID obligatorio', text: 'Ingresa el RUC o Tax ID de la sociedad.' });
                return;
            }
            if (pais.toLowerCase() === 'ecuador') {
                if (!/^\d{10}001$/.test(ruc)) {
                    Swal.fire({
                        icon: 'warning',
                        title: 'Formato de RUC ecuatoriano',
                        html: 'Para sociedades en <strong>Ecuador</strong>, el RUC debe tener exactamente <strong>13 dígitos numéricos</strong> y terminar en <strong>001</strong> (ej. <code>1793148201001</code>).'
                    });
                    return;
                }
            } else {
                if (!/^[A-Za-z0-9.\-/]{6,35}$/.test(ruc)) {
                    Swal.fire({
                        icon: 'warning',
                        title: 'Formato de Tax ID internacional',
                        text: 'Para sociedades internacionales, el Tax ID debe tener al menos 6 caracteres alfanuméricos, guiones o puntos válidos (sin espacios ni símbolos).'
                    });
                    return;
                }
            }
            var dupSoc = (SOC_DATA.sociedades || []).some(function (x) {
                return x.id !== id &&
                       String(x.pais || '').trim().toLowerCase() === pais.toLowerCase() &&
                       String(x.rucTaxId || '').trim().toLowerCase() === ruc.toLowerCase();
            });
            if (dupSoc) {
                Swal.fire({
                    icon: 'warning',
                    title: 'RUC / Tax ID duplicado',
                    html: 'Ya existe una sociedad registrada en <strong>' + escS(pais) + '</strong> con el RUC / Tax ID <code>' + escS(ruc) + '</code>.'
                });
                return;
            }
            var fConst = document.getElementById('socFechaConst').value;
            if (esFechaFuturaIso(fConst)) {
                Swal.fire({ icon: 'warning', title: 'Fecha de constitución inválida', text: 'La Fecha de Constitución no puede ser mayor a la fecha de hoy.' });
                return;
            }
            var tipoSoc = (document.getElementById('socTipo').value || '').trim();
            if (!tipoSoc) {
                Swal.fire({ icon: 'warning', title: 'Tipo Societario obligatorio', text: 'Ingresa o selecciona el Tipo Societario.' });
                return;
            }
            var mon = document.getElementById('socMoneda').value || 'USD';
            var capSus = parseFloat(document.getElementById('socCapSus').value);
            var capPag = parseFloat(document.getElementById('socCapPag').value);
            if (isNaN(capSus) || capSus <= 0) {
                Swal.fire({ icon: 'warning', title: 'Capital Suscrito inválido', text: 'El Capital Suscrito debe ser mayor a 0.' });
                return;
            }
            if (isNaN(capPag) || capPag < 0) {
                Swal.fire({ icon: 'warning', title: 'Capital Pagado inválido', text: 'El Capital Pagado no puede ser negativo.' });
                return;
            }
            if (capPag > capSus) {
                Swal.fire({
                    icon: 'warning',
                    title: 'Inconsistencia financiera',
                    html: 'El <strong>Capital Pagado (' + fmtMon(capPag, mon) + ')</strong> no puede superar al <strong>Capital Suscrito (' + fmtMon(capSus, mon) + ')</strong>.'
                });
                return;
            }

            var formParams = new URLSearchParams({
                id: String(id),
                razonSocial: razon,
                codigo: (document.getElementById('socCodigo').value || '').trim(),
                rucTaxId: ruc,
                pais: pais,
                clienteId: String(parseInt(document.getElementById('socCliente').value, 10) || 0),
                tipoSocietario: tipoSoc,
                formaConstitucion: (document.getElementById('socForma').value || '').trim(),
                sociedadMatrizId: '0',
                porcentajeControlMatriz: '0',
                moneda: mon,
                capitalSuscrito: String(capSus),
                capitalPagado: String(capPag),
                fechaConstitucion: fConst,
                registroInscripcion: (document.getElementById('socRegInsc').value || '').trim(),
                representanteLegal: (document.getElementById('socRepLegal').value || '').trim(),
                estado: document.getElementById('socEstado').value
            });

            fetch('Sociedades?op=guardar_sociedad', {
                method: 'POST',
                headers: { 'Content-Type': 'application/x-www-form-urlencoded; charset=UTF-8' },
                body: formParams.toString()
            }).then(function (r) { return r.json(); }).then(function (res) {
                if (res && res.success) {
                    SOC_DATA = res.payload || SOC_DATA;
                    cerrarModalSociedad();
                    inicializarVistaSociedades();
                    Swal.fire({ icon: 'success', title: id > 0 ? 'Sociedad actualizada' : 'Sociedad registrada', timer: 1300, showConfirmButton: false });
                } else {
                    Swal.fire({ icon: 'error', title: 'Validación societaria', text: (res && res.error) ? res.error : 'No se pudo guardar la sociedad.' });
                }
            });
        }

        function eliminarSociedad(id) {
            var s = buscarSociedad(id);
            if (!s) return;
            var filiales = (SOC_DATA.sociedades || []).filter(function (x) { return x.sociedadMatrizId === id; });
            if (filiales.length > 0) {
                Swal.fire({
                    icon: 'warning',
                    title: 'Sociedad con filiales vinculadas',
                    html: 'No se puede eliminar <strong>' + escS(s.razonSocial) + '</strong> porque tiene <strong>' + filiales.length + ' filial(es)</strong> vinculada(s).<br/>Primero debes desvincular o reasignar sus subsidiarias.'
                });
                return;
            }
            Swal.fire({
                icon: 'warning',
                title: '¿Eliminar sociedad?',
                html: 'Se eliminará <strong>' + escS(s.razonSocial) + '</strong> (' + escS(s.codigo) + ') junto con sus accionistas, poderes y actas.',
                showCancelButton: true,
                confirmButtonColor: '#DC2626',
                confirmButtonText: 'Sí, eliminar',
                cancelButtonText: 'Cancelar'
            }).then(function (r) {
                if (!r.isConfirmed) return;
                fetch('Sociedades?op=eliminar_sociedad', {
                    method: 'POST',
                    headers: { 'Content-Type': 'application/json; charset=utf-8' },
                    body: JSON.stringify({ id: id })
                }).then(function (res) { return res.json(); }).then(function (d) {
                    if (d && d.success) {
                        SOC_DATA = d.payload || SOC_DATA;
                        inicializarVistaSociedades();
                        Swal.fire({ icon: 'success', title: 'Sociedad eliminada', timer: 1200, showConfirmButton: false });
                    } else {
                        Swal.fire({ icon: 'error', title: 'No se puede eliminar', text: (d && d.error) ? d.error : 'Error al eliminar.' });
                    }
                });
            });
        }

        function abrirFichaSociedad(id) {
            fichaSociedadActualId = id;
            renderContenidoFicha(id);
            document.getElementById('accNombre').value = '';
            document.getElementById('accIdent').value = '';
            document.getElementById('accPct').value = '';
            document.getElementById('accCapital').value = '';
            document.getElementById('accFecha').value = new Date().toISOString().slice(0, 10);
            document.getElementById('modalFichaSocBg').classList.add('open');
        }

        function cerrarFichaSociedad() {
            document.getElementById('modalFichaSocBg').classList.remove('open');
            fichaSociedadActualId = 0;
        }

        function renderContenidoFicha(id) {
            var s = buscarSociedad(id);
            if (!s) return;
            document.getElementById('fichaSocCod').textContent = s.codigo + ' · ' + s.tipoSocietario + ' · ' + s.estado.toUpperCase();
            document.getElementById('fichaSocTit').innerHTML = flagSoc(s.pais) + escS(s.razonSocial);

            document.getElementById('fichaSocDatos').innerHTML =
                '<div><span class="soc-lbl">RUC / Tax ID</span><strong class="font-code">' + escS(s.rucTaxId || 'No registrado') + '</strong></div>' +
                '<div><span class="soc-lbl">País / Jurisdicción</span><strong>' + flagSoc(s.pais) + escS(s.pais) + '</strong></div>' +
                '<div><span class="soc-lbl">Grupo / Cliente</span><strong>' + escS(s.clienteNombre || 'General') + '</strong></div>' +
                '<div><span class="soc-lbl">Forma de Constitución</span><strong>' + escS(s.formaConstitucion || '-') + '</strong></div>' +
                '<div><span class="soc-lbl">Fecha Constitución</span><strong>' + escS(s.fechaConstitucionFmt) + '</strong></div>' +
                '<div><span class="soc-lbl">Registro / Inscripción</span><strong>' + escS(s.registroInscripcion || 'Por inscribir') + '</strong></div>' +
                '<div><span class="soc-lbl">Representante Legal</span><strong>' + escS(s.representanteLegal || 'Por designar') + '</strong></div>' +
                '<div><span class="soc-lbl">Capital Suscrito / Pagado</span><strong class="font-code">' + fmtMon(s.capitalSuscrito, s.moneda) + ' / ' + fmtMon(s.capitalPagado, s.moneda) + '</strong></div>';

            var pctMat = s._matrizAccionistaId > 0 ? 0 : Number(s.porcentajeControlMatriz || 0);
            var pctAcc = sumaPctAccionistas(s);
            var totAsig = Math.round((pctMat + pctAcc) * 100) / 100;
            var disp = Math.max(0, Math.round((100 - totAsig) * 100) / 100);

            document.getElementById('barCapMatriz').style.width = Math.min(100, pctMat) + '%';
            document.getElementById('barCapAcc').style.width = Math.min(100 - Math.min(100, pctMat), pctAcc) + '%';

            document.getElementById('fichaCapBadge').innerHTML = Math.abs(totAsig - 100) < 0.01
                ? '<span class="soc-pill soc-pill--green">✓ 100.00% Capital Asignado</span>'
                : '<span class="soc-pill soc-pill--amber">Disponible por asignar: ' + fmtPct(disp) + '</span>';

            document.getElementById('fichaCapLeyenda').innerHTML =
                (pctMat > 0 ? '<span><span style="display:inline-block;width:10px;height:10px;border-radius:3px;background:#0F315F;margin-right:5px;"></span><strong>Matriz' + (s.matrizNombre ? ' (' + escS(s.matrizNombre) + ')' : '') + ':</strong> ' + fmtPct(pctMat) + '</span>' : '') +
                '<span><span style="display:inline-block;width:10px;height:10px;border-radius:3px;background:#2563EB;margin-right:5px;"></span><strong>Accionistas:</strong> ' + fmtPct(pctAcc) + '</span>' +
                '<span><strong>Total Asignado:</strong> ' + fmtPct(totAsig) + '</span>' +
                '<span><span style="display:inline-block;width:10px;height:10px;border-radius:3px;background:#E2E8F0;margin-right:5px;"></span><strong>Disponible:</strong> ' + fmtPct(disp) + '</span>';

            var accs = s.accionistas || [];
            document.getElementById('lblAccCnt').textContent = accs.length;
            var tbA = document.getElementById('tbAccionistas');
            if (!accs.length) {
                tbA.innerHTML = '<tr><td colspan="7" style="text-align:center;color:#94A3B8;padding:16px;">No hay accionistas adicionales registrados en esta sociedad.</td></tr>';
            } else {
                tbA.innerHTML = accs.map(function (a) {
                    return '<tr>' +
                        '<td><strong>' + escS(a.nombreAccionista) + '</strong></td>' +
                        '<td class="font-code" style="white-space:nowrap;">' + escS(a.identificacion || '-') + '</td>' +
                        '<td><span class="soc-pill soc-pill--slate">' + escS(a.tipoPersona) + '</span></td>' +
                        '<td><span class="soc-pill soc-pill--blue">' + fmtPct(a.porcentajeParticipacion) + '</span></td>' +
                        '<td class="font-code">' + fmtMon(a.capitalAportado, s.moneda) + '</td>' +
                        '<td>' + escS(a.fechaIngresoFmt) + '</td>' +
                        '<td style="text-align:right;"><span role="button" tabindex="0" class="soc-btn-sec soc-btn-del" onclick="eliminarAccionista(' + a.id + ')">Quitar</span></td>' +
                    '</tr>';
                }).join('');
            }
        }

        function calcularCapitalSugeridoAcc() {
            var s = buscarSociedad(fichaSociedadActualId);
            if (!s) return;
            var pct = parseFloat(document.getElementById('accPct').value) || 0;
            var capSus = Number(s.capitalSuscrito || 0);
            if (pct > 0 && capSus > 0) {
                document.getElementById('accCapital').value = ((pct / 100) * capSus).toFixed(2);
            } else if (pct <= 0) {
                document.getElementById('accCapital').value = '';
            }
        }

        function validarNombreAccionista(nom, tipo) {
            var v = String(nom || '').trim();
            if (v.length < 4) return 'El nombre o razón social debe tener al menos 4 caracteres.';
            if (/[a-zA-ZáéíóúüñÁÉÍÓÚÜÑ]\d|\d[a-zA-ZáéíóúüñÁÉÍÓÚÜÑ]/.test(v)) {
                return 'El nombre o razón social no debe mezclar números dentro de las palabras.';
            }
            if (!/[a-zA-ZáéíóúüñÁÉÍÓÚÜÑ]{2,}/.test(v) || !/[aeiouáéíóúüAEIOUÁÉÍÓÚÜ]/.test(v)) {
                return 'Ingresa un nombre o razón social válido con letras reales.';
            }
            if (/(.)\1{3,}/.test(v) || /\b(prueba|test|asdf|qwer|zxcv|asdsaf|gffdgd|1234)\b/i.test(v)) {
                return 'El nombre o razón social contiene texto de prueba o secuencias no válidas.';
            }
            if (tipo === 'Persona Natural') {
                var pals = v.match(/[a-zA-ZáéíóúüñÁÉÍÓÚÜÑ]{2,}/g) || [];
                if (pals.length < 2) return 'Para Persona Natural debes ingresar al menos nombre y apellido (2 palabras).';
            }
            return null;
        }

        function validarIdentAccionista(ident, soc, accIdEdit) {
            var idTxt = String(ident || '').trim();
            if (!idTxt) return null;
            if (!/^[A-Za-z0-9.\-/]{6,20}$/.test(idTxt)) {
                return 'La Cédula / RUC / Tax ID debe tener entre 6 y 20 caracteres ([A-Z0-9.-/]).';
            }
            var soloDig = idTxt.replace(/\D/g, '');
            if (soloDig.length < 5) {
                return 'La Cédula / RUC / Tax ID debe incluir al menos 5 dígitos numéricos.';
            }
            if (/^\d{15,}$/.test(idTxt) || /(\d)\1{5,}/.test(soloDig) || /(012345|123456|234567|345678|456789|567890|987654|876543|765432|654321|543210)/.test(soloDig)) {
                return 'La identificación contiene dígitos repetidos o consecutivos inválidos.';
            }
            var dup = (soc.accionistas || []).some(function (a) {
                return a.id !== accIdEdit && String(a.identificacion || '').trim().toLowerCase() === idTxt.toLowerCase();
            });
            if (dup) {
                return 'Ya existe otro accionista registrado en esta sociedad con el mismo Cédula / RUC / Tax ID.';
            }
            return null;
        }

        function guardarAccionista() {
            var s = buscarSociedad(fichaSociedadActualId);
            if (!s) return;
            var nom = (document.getElementById('accNombre').value || '').trim();
            var ident = (document.getElementById('accIdent').value || '').trim();
            var tipo = document.getElementById('accTipo').value;
            var pct = parseFloat(document.getElementById('accPct').value) || 0;
            var cap = parseFloat(document.getElementById('accCapital').value);
            if (isNaN(cap)) cap = 0;
            var fec = document.getElementById('accFecha').value;

            var pctMat = s._matrizAccionistaId > 0 ? 0 : Number(s.porcentajeControlMatriz || 0);
            var pctAcc = sumaPctAccionistas(s);
            var disp = Math.max(0, Math.round((100 - (pctMat + pctAcc)) * 100) / 100);
            if (disp <= 0) {
                Swal.fire({
                    icon: 'warning',
                    title: '100% del capital asignado',
                    text: 'El 100.00% del capital de esta sociedad ya está asignado. No es posible agregar otro accionista.'
                });
                return;
            }

            var errNom = validarNombreAccionista(nom, tipo);
            if (errNom) {
                Swal.fire({ icon: 'warning', title: 'Nombre inválido', text: errNom });
                return;
            }
            var errId = validarIdentAccionista(ident, s, 0);
            if (errId) {
                Swal.fire({ icon: 'warning', title: 'Identificación inválida', text: errId });
                return;
            }
            if (pct <= 0 || pct > 100) {
                Swal.fire({ icon: 'warning', title: 'Porcentaje inválido', text: 'El porcentaje de participación debe ser mayor a 0% y hasta 100%.' });
                return;
            }
            var capSus = Number(s.capitalSuscrito || 0);
            if (cap < 0) {
                Swal.fire({ icon: 'warning', title: 'Capital inválido', text: 'El Capital Aportado no puede ser negativo.' });
                return;
            }
            if (capSus > 0 && cap > capSus + 0.01) {
                Swal.fire({
                    icon: 'warning',
                    title: 'Supera el capital total',
                    text: 'El Capital Aportado (' + fmtMon(cap, s.moneda) + ') no puede superar el Capital Suscrito (' + fmtMon(capSus, s.moneda) + ').'
                });
                return;
            }
            if (esFechaFuturaIso(fec)) {
                Swal.fire({ icon: 'warning', title: 'Fecha de ingreso inválida', text: 'La Fecha de Ingreso del accionista no puede ser una fecha futura.' });
                return;
            }

            var totNuevo = Math.round((pctMat + pctAcc + pct) * 100) / 100;
            if (totNuevo > 100.00) {
                Swal.fire({
                    icon: 'warning',
                    title: 'Supera el 100.00% del capital',
                    html: 'La participación total alcanzaría <strong>' + totNuevo.toFixed(2) + '%</strong>.<br/>Porcentaje máximo disponible: <strong>' + disp.toFixed(2) + '%</strong>.'
                });
                return;
            }

            fetch('Sociedades?op=guardar_accionista', {
                method: 'POST',
                headers: { 'Content-Type': 'application/json; charset=utf-8' },
                body: JSON.stringify({
                    sociedadId: s.id,
                    nombreAccionista: nom,
                    identificacion: ident,
                    tipoPersona: tipo,
                    porcentajeParticipacion: pct,
                    capitalAportado: cap,
                    fechaIngreso: fec
                })
            }).then(function (r) { return r.json(); }).then(function (res) {
                if (res && res.success) {
                    SOC_DATA = res.payload || SOC_DATA;
                    document.getElementById('accNombre').value = '';
                    document.getElementById('accIdent').value = '';
                    document.getElementById('accPct').value = '';
                    document.getElementById('accCapital').value = '';
                    inicializarVistaSociedades();
                    Swal.fire({ icon: 'success', title: 'Accionista agregado', timer: 1200, showConfirmButton: false });
                } else {
                    Swal.fire({ icon: 'error', title: 'Validación de capital', text: (res && res.error) ? res.error : 'No se pudo registrar el accionista.' });
                }
            });
        }

        function eliminarAccionista(accId) {
            var s = buscarSociedad(fichaSociedadActualId);
            var acc = (s && s.accionistas) ? s.accionistas.find(function (x) { return x.id === accId; }) : null;
            var nomAcc = acc ? acc.nombreAccionista : 'este accionista';
            Swal.fire({
                icon: 'warning',
                title: '¿Está seguro de quitar este accionista?',
                html: 'Se eliminará permanentemente a <strong>' + escS(nomAcc) + '</strong> del libro de accionistas.',
                showCancelButton: true,
                confirmButtonColor: '#DC2626',
                confirmButtonText: 'Sí, quitar',
                cancelButtonText: 'Cancelar'
            }).then(function (r) {
                if (!r.isConfirmed) return;
                fetch('Sociedades?op=eliminar_accionista', {
                    method: 'POST',
                    headers: { 'Content-Type': 'application/json; charset=utf-8' },
                    body: JSON.stringify({ id: accId })
                }).then(function (res) { return res.json(); }).then(function (res) {
                    if (res && res.success) {
                        SOC_DATA = res.payload || SOC_DATA;
                        inicializarVistaSociedades();
                        Swal.fire({ icon: 'success', title: 'Accionista quitado', timer: 1100, showConfirmButton: false });
                    } else {
                        Swal.fire({ icon: 'error', title: 'Error', text: (res && res.error) ? res.error : 'No se pudo quitar el accionista.' });
                    }
                });
            });
        }

        /* ===== NOMBRAMIENTOS Y PODERES ===== */
        function poblarSelectSociedades(selId, selectedVal) {
            var sel = document.getElementById(selId);
            if (!sel) return;
            var list = SOC_DATA.sociedades || [];
            sel.innerHTML = list.map(function (s) {
                return '<option value="' + s.id + '">' + escS(s.codigo + ' · ' + s.razonSocial + ' (' + s.pais + ')') + '</option>';
            }).join('');
            if (selectedVal) sel.value = selectedVal;
        }

        function abrirModalPoder(id) {
            var p = id > 0 ? buscarPoder(id) : null;
            document.getElementById('hdPodId').value = p ? p.id : 0;
            document.getElementById('lblModalPodTit').textContent = p ? 'Editar Nombramiento / Poder' : 'Registrar Nombramiento / Poder';
            poblarSelectSociedades('podSociedad', p ? p.sociedadId : 0);
            var selTipo = document.getElementById('podTipoInst');
            var tipoVal = p ? (p.tipoInstrumento || 'Nombramiento de Representante Legal') : 'Nombramiento de Representante Legal';
            var existeTipo = Array.prototype.some.call(selTipo.options, function (o) { return o.value === tipoVal; });
            if (!existeTipo && tipoVal) selTipo.add(new Option(tipoVal, tipoVal));
            selTipo.value = tipoVal;
            document.getElementById('podApoderado').value = p ? p.apoderado : '';
            document.getElementById('podIdent').value = p ? p.identificacion : '';
            document.getElementById('podCargo').value = p ? p.cargoTipoPoder : 'Gerente General';
            document.getElementById('podFacultades').value = p ? p.facultadesLimites : '';
            document.getElementById('podNotaria').value = p ? p.notariaRegistro : '';
            document.getElementById('podFechaOto').value = p ? p.fechaOtorgamiento : new Date().toISOString().slice(0, 10);
            document.getElementById('podFechaVen').value = p ? (p.fechaVencimiento || '') : '';
            document.getElementById('podEstado').value = p ? (p.estado || 'Vigente') : 'Vigente';
            document.getElementById('modalPodBg').classList.add('open');
        }

        function cerrarModalPoder() {
            document.getElementById('modalPodBg').classList.remove('open');
        }

        function guardarPoder() {
            var id = parseInt(document.getElementById('hdPodId').value, 10) || 0;
            var socId = parseInt(document.getElementById('podSociedad').value, 10) || 0;
            var apod = (document.getElementById('podApoderado').value || '').trim();
            var cargo = (document.getElementById('podCargo').value || '').trim();
            if (!socId || !apod || !cargo) {
                Swal.fire({ icon: 'warning', title: 'Campos obligatorios', text: 'Completa Sociedad, Apoderado y Cargo / Tipo de Poder.' });
                return;
            }
            var fOto = document.getElementById('podFechaOto').value;
            if (esFechaFuturaIso(fOto)) {
                Swal.fire({ icon: 'warning', title: 'Fecha de otorgamiento inválida', text: 'La Fecha de Otorgamiento no puede ser mayor a la fecha de hoy.' });
                return;
            }
            fetch('Sociedades?op=guardar_poder', {
                method: 'POST',
                headers: { 'Content-Type': 'application/json; charset=utf-8' },
                body: JSON.stringify({
                    id: id,
                    sociedadId: socId,
                    tipoInstrumento: document.getElementById('podTipoInst').value,
                    apoderado: apod,
                    identificacion: (document.getElementById('podIdent').value || '').trim(),
                    cargoTipoPoder: cargo,
                    facultadesLimites: (document.getElementById('podFacultades').value || '').trim(),
                    notariaRegistro: (document.getElementById('podNotaria').value || '').trim(),
                    fechaOtorgamiento: document.getElementById('podFechaOto').value,
                    fechaVencimiento: document.getElementById('podFechaVen').value,
                    estado: document.getElementById('podEstado').value
                })
            }).then(function (r) { return r.json(); }).then(function (res) {
                if (res && res.success) {
                    SOC_DATA = res.payload || SOC_DATA;
                    cerrarModalPoder();
                    cambiarTabSoc('POD', false);
                    inicializarVistaSociedades();
                    Swal.fire({ icon: 'success', title: id > 0 ? 'Registro actualizado' : 'Nombramiento / poder registrado', timer: 1300, showConfirmButton: false });
                } else {
                    Swal.fire({ icon: 'error', title: 'Error', text: (res && res.error) ? res.error : 'No se pudo guardar.' });
                }
            });
        }

        function eliminarPoder(id) {
            var p = buscarPoder(id);
            if (!p) return;
            Swal.fire({
                icon: 'warning',
                title: '¿Eliminar nombramiento / poder?',
                html: 'Se eliminará el registro de <strong>' + escS(p.apoderado) + '</strong> (' + escS(p.cargoTipoPoder) + ').',
                showCancelButton: true,
                confirmButtonColor: '#DC2626',
                confirmButtonText: 'Sí, eliminar',
                cancelButtonText: 'Cancelar'
            }).then(function (r) {
                if (!r.isConfirmed) return;
                fetch('Sociedades?op=eliminar_poder', {
                    method: 'POST',
                    headers: { 'Content-Type': 'application/json; charset=utf-8' },
                    body: JSON.stringify({ id: id })
                }).then(function (res) { return res.json(); }).then(function (d) {
                    if (d && d.success) {
                        SOC_DATA = d.payload || SOC_DATA;
                        inicializarVistaSociedades();
                        Swal.fire({ icon: 'success', title: 'Eliminado', timer: 1100, showConfirmButton: false });
                    }
                });
            });
        }

        function generarTareaRenovacion(podId) {
            var idNum = parseInt(podId, 10) || 0;
            if (idNum <= 0) return;
            var p = buscarPoder(idNum);
            Swal.fire({
                icon: 'question',
                title: '¿Está seguro de generar la tarea de renovación?',
                html: p ? ('Se creará una tarea permanente en el módulo de Tareas para renovar a <strong>' + escS(p.apoderado) + '</strong> (' + escS(p.cargoTipoPoder) + ').') : 'Se creará una tarea permanente en el módulo de Tareas.',
                showCancelButton: true,
                confirmButtonColor: '#0f4c81',
                confirmButtonText: 'Sí, generar tarea',
                cancelButtonText: 'Cancelar'
            }).then(function (r) {
                if (!r.isConfirmed) return;
                fetch('Sociedades?op=generar_tarea&id=' + idNum, {
                    method: 'POST',
                    headers: { 'Content-Type': 'application/json; charset=utf-8' },
                    body: JSON.stringify({ id: idNum, poderId: idNum })
                }).then(function (res) { return res.json(); }).then(function (res) {
                    if (res && res.success) {
                        SOC_DATA = res.payload || SOC_DATA;
                        inicializarVistaSociedades();
                        Swal.fire({
                            icon: 'success',
                            title: 'Tarea de renovación creada',
                            html: 'Se registró la tarea <strong>' + escS(res.codigoTarea) + '</strong> asignada a <strong>' + escS(res.responsable) + '</strong> en el módulo de Tareas.'
                        });
                    } else {
                        Swal.fire({ icon: 'info', title: 'Aviso', text: (res && res.error) ? res.error : 'No se pudo generar la tarea.' });
                    }
                });
            });
        }

        /* ===== LIBRO DIGITAL DE ACTAS ===== */
        function alCambiarTipoJuntaActa(tipo) {
            var inpQ = document.getElementById('actQuorum');
            if (!inpQ) return;
            if (tipo === 'Junta Universal') {
                inpQ.value = '100.00';
            }
        }

        function abrirModalActa(id) {
            var a = id > 0 ? buscarActa(id) : null;
            document.getElementById('hdActId').value = a ? a.id : 0;
            document.getElementById('lblModalActTit').textContent = a ? ('Editar Acta · ' + a.numeroActa) : 'Nueva Acta de Junta';
            poblarSelectSociedades('actSociedad', a ? a.sociedadId : 0);
            document.getElementById('actNumero').value = a ? a.numeroActa : (SOC_DATA.siguienteNumeroActa || 'ACT-2026-004');
            document.getElementById('actTipoJunta').value = a ? a.tipoJunta : 'Junta General Ordinaria';
            document.getElementById('actFecha').value = a ? a.fechaJunta : new Date().toISOString().slice(0, 10);
            document.getElementById('actQuorum').value = a ? Number(a.quorumPorcentaje || 100).toFixed(2) : '100.00';
            document.getElementById('actOrden').value = a ? a.ordenDelDia : '';
            document.getElementById('actResoluciones').value = a ? a.resolucionesClave : '';
            document.getElementById('actEstadoInsc').value = a ? a.estadoInscripcion : 'Aprobada y Firmada';
            document.getElementById('modalActBg').classList.add('open');
        }

        function cerrarModalActa() {
            document.getElementById('modalActBg').classList.remove('open');
        }

        function guardarActa() {
            var id = parseInt(document.getElementById('hdActId').value, 10) || 0;
            var socId = parseInt(document.getElementById('actSociedad').value, 10) || 0;
            var tipoJunta = document.getElementById('actTipoJunta').value;
            var orden = (document.getElementById('actOrden').value || '').trim();
            var quorum = parseFloat(document.getElementById('actQuorum').value);
            if (!socId || !orden) {
                Swal.fire({ icon: 'warning', title: 'Campos obligatorios', text: 'Selecciona la sociedad e ingresa el Orden del Día.' });
                return;
            }
            var fJunta = document.getElementById('actFecha').value;
            if (esFechaFuturaIso(fJunta)) {
                Swal.fire({ icon: 'warning', title: 'Fecha de junta inválida', text: 'La Fecha de Junta no puede ser mayor a la fecha de hoy.' });
                return;
            }
            if (isNaN(quorum) || quorum < 0.01 || quorum > 100.00) {
                Swal.fire({ icon: 'warning', title: 'Quórum inválido', text: 'El porcentaje de quórum debe estar entre 0.01% y 100.00%.' });
                return;
            }
            if (tipoJunta === 'Junta Universal' && Math.abs(quorum - 100) > 0.001) {
                Swal.fire({
                    icon: 'warning',
                    title: 'Quórum de Junta Universal',
                    text: 'En una Junta Universal el quórum de instalación debe ser obligatoriamente del 100.00%.'
                });
                document.getElementById('actQuorum').value = '100.00';
                return;
            }
            fetch('Sociedades?op=guardar_acta', {
                method: 'POST',
                headers: { 'Content-Type': 'application/json; charset=utf-8' },
                body: JSON.stringify({
                    id: id,
                    sociedadId: socId,
                    tipoJunta: document.getElementById('actTipoJunta').value,
                    fechaJunta: document.getElementById('actFecha').value,
                    quorumPorcentaje: quorum,
                    ordenDelDia: orden,
                    resolucionesClave: (document.getElementById('actResoluciones').value || '').trim(),
                    estadoInscripcion: document.getElementById('actEstadoInsc').value
                })
            }).then(function (r) { return r.json(); }).then(function (res) {
                if (res && res.success) {
                    SOC_DATA = res.payload || SOC_DATA;
                    cerrarModalActa();
                    cambiarTabSoc('ACT', false);
                    inicializarVistaSociedades();
                    Swal.fire({ icon: 'success', title: id > 0 ? 'Acta actualizada' : 'Acta registrada en libro digital', timer: 1300, showConfirmButton: false });
                } else {
                    Swal.fire({ icon: 'error', title: 'Error', text: (res && res.error) ? res.error : 'No se pudo guardar el acta.' });
                }
            });
        }

        function eliminarActa(id) {
            var a = buscarActa(id);
            if (!a) return;
            Swal.fire({
                icon: 'warning',
                title: '¿Eliminar acta del libro?',
                html: 'Se eliminará el acta <strong>' + escS(a.numeroActa) + '</strong> de <strong>' + escS(a.sociedadNombre) + '</strong>.',
                showCancelButton: true,
                confirmButtonColor: '#DC2626',
                confirmButtonText: 'Sí, eliminar',
                cancelButtonText: 'Cancelar'
            }).then(function (r) {
                if (!r.isConfirmed) return;
                fetch('Sociedades?op=eliminar_acta', {
                    method: 'POST',
                    headers: { 'Content-Type': 'application/json; charset=utf-8' },
                    body: JSON.stringify({ id: id })
                }).then(function (res) { return res.json(); }).then(function (d) {
                    if (d && d.success) {
                        SOC_DATA = d.payload || SOC_DATA;
                        inicializarVistaSociedades();
                        Swal.fire({ icon: 'success', title: 'Acta eliminada', timer: 1100, showConfirmButton: false });
                    }
                });
            });
        }

        document.addEventListener('DOMContentLoaded', function () {
            var bus = document.getElementById('txtBusSoc');
            if (bus) bus.value = '';
            aplicarMaxFechasHoy();
            inicializarVistaSociedades();
        });
    </script>
</asp:Content>
