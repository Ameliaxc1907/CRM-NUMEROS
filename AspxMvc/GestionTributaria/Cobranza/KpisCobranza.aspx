<%@ Page Title="KPIs de cobranza" Language="C#" MasterPageFile="~/Site1.Master" AutoEventWireup="true" CodeBehind="KpisCobranza.aspx.cs" Inherits="AspxMvc.GestionTributaria.Cobranza.KpisCobranza" %>

<asp:Content ID="Content1" ContentPlaceHolderID="head" runat="server">
    <style>
        .kpi-page {
            --kpi-navy: #082c69;
            --kpi-blue: #0d57f2;
            --kpi-blue-soft: #eaf2ff;
            --kpi-green: #22a66f;
            --kpi-orange: #ff941f;
            --kpi-red: #ef4d55;
            --kpi-purple: #7a4de8;
            --kpi-border: #d9e5f2;
            --kpi-muted: #6d7f9c;
            min-height: calc(100vh - 130px);
            padding: 22px 18px 42px;
            background: #f5f8fc;
            color: #173154;
            font-family: Inter, "Segoe UI", Arial, sans-serif;
        }
        .kpi-page *, .kpi-page *::before, .kpi-page *::after { box-sizing: border-box; }
        .kpi-head { display: flex; justify-content: space-between; gap: 18px; align-items: center; margin-bottom: 16px; }
        .kpi-head-title { display: flex; align-items: center; gap: 13px; }
        .kpi-page-icon { display: flex; width: 42px; height: 42px; align-items: center; justify-content: center; border-radius: 10px; border: 1px solid #c9dcf8; background: #eaf2ff; color: #075ccf; flex-shrink: 0; }
        .kpi-page-icon svg { width: 20px; height: 20px; stroke: currentColor !important; fill: none !important; stroke-width: 2; stroke-linecap: round; stroke-linejoin: round; }
        .kpi-breadcrumb { margin: 0 0 3px; color: #5d7190; font-size: 11.5px; font-weight: 800; }
        .kpi-head h1 { margin: 0; color: #102b58; font-size: 24px; line-height: 1.15; font-weight: 900; }
        .kpi-head p { margin: 4px 0 0; color: var(--kpi-muted); font-size: 12.5px; }
        .kpi-actions { display: flex; gap: 9px; flex-wrap: wrap; }
        .kpi-quick-nav { display: flex; flex-wrap: wrap; gap: 8px; margin: 0 0 14px; padding: 10px 12px; border: 1px solid var(--kpi-border); border-radius: 12px; background: #fff; box-shadow: 0 6px 18px rgba(25, 62, 103, .04); }
        .kpi-quick-link { display: inline-flex; align-items: center; gap: 6px; padding: 7px 12px; border: 1px solid #d5e3f3; border-radius: 8px; background: #f8fbff; color: #154079; font-size: 12px; font-weight: 800; text-decoration: none; transition: background .15s ease, border-color .15s ease; }
        .kpi-quick-link:hover { background: #eaf2ff; border-color: #7ea9de; color: #0a3c91; }
        .kpi-svg { width: 15px; height: 15px; stroke: currentColor; fill: none; stroke-width: 2; stroke-linecap: round; stroke-linejoin: round; flex-shrink: 0; }
        .top-client-link { color: #16365f; text-decoration: none; font-weight: 800; }
        .top-client-link:hover { color: #0d57f2; text-decoration: underline; }
        .kpi-btn { display: inline-flex; align-items: center; justify-content: center; min-height: 40px; padding: 9px 15px; border: 1px solid #bed0e5; border-radius: 10px; background: #fff; color: #173b6e; font-size: 12px; font-weight: 800; text-decoration: none; cursor: pointer; box-shadow: 0 6px 16px rgba(22, 62, 110, .07); }
        .kpi-btn:hover { border-color: #7ea9de; background: #f5f9ff; }
        .kpi-btn-primary { border-color: #0d57f2; background: linear-gradient(180deg, #2471ff, #0d57f2); color: #fff; box-shadow: 0 8px 18px rgba(13, 87, 242, .22); }
        .kpi-warning { display: block; margin: 0 0 14px; padding: 11px 13px; border: 1px solid #f1d181; border-radius: 10px; background: #fff9e8; color: #755b13; font-size: 12px; }

        .kpi-filter-card, .kpi-panel, .kpi-stat { border: 1px solid var(--kpi-border); background: #fff; box-shadow: 0 10px 28px rgba(25, 62, 103, .06); }
        .kpi-filter-card { margin-bottom: 14px; padding: 14px; border-radius: 14px; }
        .kpi-filter-grid { display: grid; grid-template-columns: minmax(220px, 1.5fr) repeat(4, minmax(150px, 1fr)) auto; gap: 12px; align-items: end; }
        .kpi-field label { display: block; margin: 0 0 6px; color: #536986; font-size: 10px; font-weight: 900; letter-spacing: .035em; text-transform: uppercase; }
        .kpi-input { width: 100%; min-height: 40px; padding: 9px 11px; border: 1px solid #bfd0e2; border-radius: 9px; background: #fbfdff; color: #173154; font-size: 12px; outline: none; }
        .kpi-input:focus { border-color: #2d73ff; box-shadow: 0 0 0 3px rgba(45, 115, 255, .12); }
        .kpi-filter-actions { display: flex; gap: 8px; }

        .kpi-stat-grid { display: grid; grid-template-columns: repeat(6, minmax(0, 1fr)); gap: 11px; margin-bottom: 14px; }
        .kpi-stat { position: relative; min-height: 108px; padding: 14px 15px; border-radius: 11px; overflow: hidden; border-top: 3.5px solid var(--card-color); }
        .kpi-stat::after { display: none; }
        .kpi-stat-label { position: relative; z-index: 1; display: block; min-height: 31px; color: #526785; font-size: 10.5px; font-weight: 850; line-height: 1.35; }
        .kpi-stat-value { position: relative; z-index: 1; display: block; margin-top: 7px; color: #082f70; font-size: clamp(18px, 1.35vw, 25px); font-weight: 900; letter-spacing: -.025em; }
        .kpi-stat-count { position: relative; z-index: 1; display: block; margin-top: 4px; color: #667b98; font-size: 10.5px; font-weight: 700; }
        .stat-total { --card-color: #2d73ff; --card-soft: #e8f0ff; }
        .stat-green { --card-color: #28ad72; --card-soft: #e9f8f0; }
        .stat-orange { --card-color: #ff941f; --card-soft: #fff2df; }
        .stat-red { --card-color: #ef4d55; --card-soft: #ffeaec; }
        .stat-purple { --card-color: #7a4de8; --card-soft: #f0eaff; }
        .stat-invoice { --card-color: #446ce7; --card-soft: #e9edff; }

        .kpi-dashboard { display: grid; grid-template-columns: repeat(2, minmax(0, 1fr)); gap: 14px; margin-bottom: 14px; align-items: stretch; }
        .kpi-panel { border-radius: 15px; overflow: hidden; }
        .kpi-panel-head { display: flex; justify-content: space-between; align-items: flex-start; gap: 12px; padding: 16px 17px 12px; border-bottom: 1px solid #edf2f8; }
        .kpi-panel-head h2 { margin: 0; color: #17365f; font-size: 14px; font-weight: 900; }
        .kpi-panel-head p { margin: 4px 0 0; color: #7b8aa3; font-size: 10.5px; line-height: 1.45; }
        .kpi-link { color: #0d57f2; font-size: 10.5px; font-weight: 850; text-decoration: none; white-space: nowrap; }
        .kpi-panel-body { padding: 16px 17px; }

        .aging-layout { display: grid; grid-template-columns: 148px minmax(0, 1fr); gap: 17px; align-items: center; }
        .aging-donut { position: relative; width: 148px; height: 148px; border-radius: 50%; transform: rotate(-90deg); box-shadow: inset 0 0 0 1px rgba(31, 70, 120, .06); }
        .aging-donut::after { content: ""; position: absolute; inset: 26px; border-radius: 50%; background: #fff; box-shadow: 0 0 0 1px #e8eef6; }
        .aging-donut-center { position: absolute; z-index: 2; inset: 0; display: flex; flex-direction: column; align-items: center; justify-content: center; transform: rotate(90deg); color: #6b7e99; font-size: 9px; font-weight: 800; text-transform: uppercase; }
        .aging-donut-center strong { display: block; margin-top: 3px; color: #0a326e; font-size: 17px; font-weight: 900; text-transform: none; }
        .aging-list { display: grid; gap: 9px; }
        .aging-item { display: grid; grid-template-columns: 9px 1fr auto; gap: 8px; align-items: center; padding-bottom: 8px; border-bottom: 1px solid #edf2f7; }
        .aging-item:last-child { padding-bottom: 0; border-bottom: 0; }
        .aging-dot { width: 9px; height: 9px; border-radius: 50%; background: var(--dot); }
        .aging-name { color: #526785; font-size: 10px; font-weight: 750; }
        .aging-data { text-align: right; }
        .aging-data strong { display: block; color: #17365f; font-size: 10.5px; }
        .aging-data small { color: #7b8ba2; font-size: 9px; }

        .evolution-wrap { min-height: 226px; }
        .evolution-svg { width: 100%; height: auto; min-height: 210px; display: block; }
        .chart-legend { display: flex; gap: 16px; margin-top: 4px; color: #667a95; font-size: 10px; font-weight: 750; }
        .chart-legend span::before { content: ""; display: inline-block; width: 16px; height: 3px; margin-right: 6px; border-radius: 9px; background: var(--legend); vertical-align: middle; }

        .state-bars { display: flex; justify-content: space-around; gap: 14px; height: 242px; padding-top: 10px; }
        .state-column { display: flex; flex: 1; min-width: 0; flex-direction: column; align-items: center; justify-content: flex-end; }
        .state-value { margin-bottom: 7px; color: #19385e; font-size: 11px; font-weight: 900; text-align: center; }
        .state-track { display: flex; align-items: flex-end; width: 42px; height: 150px; border-radius: 11px 11px 6px 6px; background: #edf2f8; overflow: hidden; }
        .state-fill { width: 100%; min-height: 4px; border-radius: 10px 10px 4px 4px; background: var(--bar); }
        .state-name { margin-top: 9px; color: #657993; font-size: 9.5px; font-weight: 850; line-height: 1.25; text-align: center; }

        .kpi-lower { display: grid; grid-template-columns: .85fr 1.45fr 1fr; gap: 14px; align-items: start; }
        .management-primary { padding: 14px; border-radius: 12px; background: linear-gradient(135deg, #eef4ff, #f7faff); border: 1px solid #dbe7fb; }
        .management-primary small { color: #617795; font-size: 10px; font-weight: 800; text-transform: uppercase; }
        .management-primary strong { display: block; margin: 7px 0 4px; color: #0c3d84; font-size: 22px; font-weight: 900; }
        .management-title { display: block; margin: 7px 0 4px; color: #0c3d84; font-size: 22px; font-weight: 900; }
        .management-primary span { color: #607591; font-size: 11px; }
        .management-list { display: grid; gap: 10px; margin-top: 14px; }
        .management-row-head { display: flex; justify-content: space-between; gap: 8px; margin-bottom: 5px; color: #526885; font-size: 10px; font-weight: 800; }
        .management-track { height: 6px; border-radius: 99px; background: #edf2f8; overflow: hidden; }
        .management-fill { height: 100%; border-radius: inherit; background: linear-gradient(90deg, #0d57f2, #4f8cff); }

        .top-table { width: 100%; border-collapse: collapse; }
        .top-table th { padding: 0 9px 9px; color: #71829a; font-size: 9px; font-weight: 900; text-align: left; text-transform: uppercase; }
        .top-table td { padding: 10px 9px; border-top: 1px solid #edf2f7; color: #405674; font-size: 10.5px; vertical-align: middle; }
        .top-client { display: block; color: #16365f; font-weight: 850; }
        .top-id { display: block; margin-top: 2px; color: #8090a6; font-size: 9px; }
        .top-amount { color: #0a397c; font-weight: 900; white-space: nowrap; }
        .top-days { display: inline-flex; padding: 4px 7px; border-radius: 99px; background: #ffeaec; color: #cf303b; font-size: 9px; font-weight: 900; white-space: nowrap; }

        .commitments { display: grid; gap: 12px; }
        .commitment-box { padding: 13px; border: 1px solid #e0e9f3; border-radius: 12px; background: #fbfdff; }
        .commitment-head { display: flex; justify-content: space-between; align-items: center; gap: 10px; margin-bottom: 11px; }
        .commitment-head strong { color: #19385f; font-size: 12px; }
        .commitment-counts { display: grid; grid-template-columns: repeat(3, 1fr); gap: 7px; }
        .commitment-count { min-width: 0; padding: 9px 7px; border-radius: 9px; background: #fff; border: 1px solid #e5edf6; text-align: center; }
        .commitment-count strong { display: block; color: var(--count-color); font-size: 18px; font-weight: 900; }
        .commitment-count span { display: block; margin-top: 2px; color: #71819a; font-size: 8px; font-weight: 850; line-height: 1.25; text-transform: uppercase; }
        .empty-state { padding: 24px 10px; color: #8190a5; font-size: 11px; text-align: center; }

        /* Analisis de gestion y recuperacion */
        .an-section { margin-bottom: 16px; padding: 16px; border: 1px solid var(--kpi-border); border-radius: 15px; background: #fff; box-shadow: 0 10px 28px rgba(25, 62, 103, .06); }
        .an-head { display: flex; flex-wrap: wrap; justify-content: space-between; align-items: flex-end; gap: 12px; padding-bottom: 13px; margin-bottom: 14px; border-bottom: 1px solid #edf2f8; }
        .an-head-title { display: flex; align-items: center; gap: 10px; }
        .an-head-icon { display: inline-flex; width: 34px; height: 34px; align-items: center; justify-content: center; border-radius: 9px; background: #eaf2ff; border: 1px solid #c9dcf8; color: #075ccf; flex-shrink: 0; }
        .an-head h2 { margin: 0; color: #102b58; font-size: 16px; font-weight: 900; letter-spacing: .01em; }
        .an-head p { margin: 3px 0 0; color: #64748b; font-size: 11.5px; }
        .an-period-bar { display: flex; flex-wrap: wrap; gap: 8px; align-items: end; }
        .an-period-field label { display: block; margin: 0 0 4px; color: #536986; font-size: 9.5px; font-weight: 900; text-transform: uppercase; letter-spacing: .03em; }
        .an-period-meta { margin-bottom: 12px; padding: 8px 11px; border: 1px solid #e2ebf5; border-radius: 9px; background: #f8fbff; color: #475569; font-size: 11px; display: flex; flex-wrap: wrap; gap: 8px 16px; align-items: center; }
        .an-stat-grid { display: grid; grid-template-columns: repeat(4, minmax(0, 1fr)); gap: 10px; margin-bottom: 14px; }
        .an-card { padding: 12px 14px; border: 1px solid #dce6f2; border-top: 3.5px solid var(--an-color, #0d57f2); border-radius: 10px; background: #fff; }
        .an-card-lbl { display: block; color: #526785; font-size: 10.5px; font-weight: 850; text-transform: uppercase; letter-spacing: .02em; }
        .an-card-val { display: block; margin-top: 5px; color: #082f70; font-size: 21px; font-weight: 900; line-height: 1.15; }
        .an-card-sub { display: block; margin-top: 4px; color: #64748b; font-size: 10.5px; font-weight: 700; line-height: 1.3; }
        .an-mgmt-grid { display: grid; grid-template-columns: repeat(6, minmax(0, 1fr)); gap: 8px; margin-bottom: 14px; }
        .an-mini { padding: 9px 10px; border: 1px solid #e2ebf5; border-radius: 9px; background: #f9fbff; }
        .an-mini span { display: block; color: #64748b; font-size: 9.5px; font-weight: 800; text-transform: uppercase; line-height: 1.25; }
        .an-mini strong { display: block; margin-top: 4px; color: #102b58; font-size: 16px; font-weight: 900; }
        .an-charts-grid { display: grid; grid-template-columns: repeat(3, minmax(0, 1fr)); gap: 12px; margin-bottom: 14px; }
        .an-chart-box { padding: 13px 14px; border: 1px solid #e1e9f3; border-radius: 11px; background: #fcfdff; }
        .an-chart-box h3 { margin: 0; color: #17365f; font-size: 13px; font-weight: 900; }
        .an-chart-box p.an-chart-desc { margin: 3px 0 10px; color: #64748b; font-size: 10.5px; }
        .an-limit-note { margin: 8px 0 0; padding: 7px 9px; border-radius: 7px; background: #fffbeb; border: 1px solid #fde68a; color: #92400e; font-size: 10px; line-height: 1.35; }
        .an-bar-list { display: grid; gap: 8px; }
        .an-bar-row-head { display: flex; justify-content: space-between; gap: 8px; font-size: 11px; font-weight: 800; color: #334155; margin-bottom: 3px; }
        .an-bar-track { height: 8px; border-radius: 99px; background: #e8eff8; overflow: hidden; }
        .an-bar-fill { height: 100%; border-radius: inherit; }
        .an-results-strip { display: flex; flex-wrap: wrap; gap: 8px; margin-bottom: 12px; }
        .an-pill { padding: 6px 10px; border: 1px solid #dbe7f5; border-radius: 999px; background: #f8fbff; color: #1e3a5f; font-size: 11px; font-weight: 800; }
        .an-pill strong { color: #075ccf; font-weight: 900; }
        .an-table-wrap { overflow-x: auto; border: 1px solid #e1e9f3; border-radius: 10px; }
        .an-table { width: 100%; border-collapse: collapse; font-size: 11.5px; }
        .an-table th { padding: 9px 10px; background: #f6f9fd; color: #5e718b; font-size: 10px; font-weight: 900; text-transform: uppercase; text-align: left; border-bottom: 1px solid #e3ebf4; white-space: nowrap; }
        .an-table td { padding: 9px 10px; border-bottom: 1px solid #e8eff7; color: #334155; vertical-align: middle; }
        .an-table tr:last-child td { border-bottom: 0; }
        .an-badge { display: inline-block; padding: 3px 7px; border-radius: 6px; font-size: 10px; font-weight: 850; background: #eef2ff; color: #3730a3; white-space: nowrap; }
        .an-badge.ok { background: #dcfce7; color: #166534; }
        .an-badge.warn { background: #fef3c7; color: #92400e; }
        .an-badge.bad { background: #fee2e2; color: #991b1b; }

        .an-pct-bar { display: flex; height: 7px; border-radius: 99px; overflow: hidden; background: #fee2e2; margin-top: 7px; }
        .an-pct-fill { height: 100%; background: #22a66f; }
        .an-pct-pend { height: 100%; background: #ff941f; }
        .an-title-wrap { position: relative; }
        .an-title-btn { display: inline-flex; align-items: center; gap: 8px; padding: 4px 10px 4px 4px; border: 1px solid transparent; border-radius: 9px; background: transparent; cursor: pointer; color: #102b58; font-size: 16px; font-weight: 900; text-align: left; transition: background .15s, border-color .15s; }
        .an-title-btn:hover { background: #f1f6ff; border-color: #cbdcf2; }
        .an-title-caret { font-size: 11px; color: #075ccf; font-weight: 900; }
        .an-mode-menu { position: absolute; top: calc(100% + 4px); left: 0; z-index: 30; min-width: 240px; padding: 6px; border: 1px solid #cbd9ea; border-radius: 10px; background: #fff; box-shadow: 0 12px 28px rgba(15, 23, 42, .14); display: none; }
        .an-mode-menu.is-open { display: grid; gap: 3px; }
        .an-mode-opt { padding: 8px 10px; border: 0; border-radius: 7px; background: transparent; color: #1e3a5f; font-size: 12px; font-weight: 800; text-align: left; cursor: pointer; }
        .an-mode-opt:hover { background: #eef5ff; color: #075ccf; }
        .an-mode-opt.is-active { background: #075ccf; color: #fff; }
        .an-toolbar { display: grid; grid-template-columns: repeat(6, minmax(0, 1fr)) auto; gap: 8px; align-items: end; margin-bottom: 12px; }
        .an-series-bar { display: flex; flex-wrap: wrap; align-items: center; justify-content: space-between; gap: 10px; margin-bottom: 10px; padding: 8px 12px; border: 1px solid #e2ebf5; border-radius: 9px; background: #f8fbff; }
        .an-series-checks { display: flex; flex-wrap: wrap; gap: 12px; align-items: center; }
        .an-series-pill { display: inline-flex; align-items: center; gap: 6px; padding: 5px 10px; border: 1px solid #cbd9ea; border-radius: 999px; background: #fff; font-size: 11.5px; font-weight: 800; color: #64748b; cursor: pointer; user-select: none; transition: all .15s ease; }
        .an-series-pill:hover { border-color: #94a3b8; color: #1e293b; }
        .an-series-pill.is-active { border-color: var(--pill-color, #0d57f2); background: #eff6ff; color: #0f172a; }
        .an-series-pill .an-pill-box { display: inline-flex; align-items: center; justify-content: center; width: 14px; height: 14px; border-radius: 4px; border: 1.5px solid #94a3b8; background: transparent; color: #fff; font-size: 10px; line-height: 1; }
        .an-series-pill.is-active .an-pill-box { border-color: var(--pill-color, #0d57f2); background: var(--pill-color, #0d57f2); }
        .an-series-pill.is-active .an-pill-box::after { content: "✓"; font-weight: 900; }
        html[data-theme="dark"] .kpi-page .an-series-pill { background: var(--crm-bg-card, #202C3A); border-color: var(--crm-border, #3A4859); color: var(--crm-text-secondary, #B8C4D3); }
        html[data-theme="dark"] .kpi-page .an-series-pill.is-active { background: rgba(77, 155, 232, .16); border-color: var(--pill-color, #4D9BE8); color: var(--crm-text-primary, #F1F5F9); }
        .an-series-dot { width: 10px; height: 10px; border-radius: 99px; display: inline-block; }
        .an-chart-stage { position: relative; width: 100%; min-height: 260px; padding: 12px 14px; border: 1px solid #e1e9f3; border-radius: 12px; background: #fcfdff; margin-bottom: 12px; }
        .an-tooltip { position: absolute; pointer-events: none; z-index: 20; min-width: 170px; padding: 8px 10px; border-radius: 8px; background: rgba(15, 23, 42, .94); color: #f8fafc; font-size: 11px; line-height: 1.45; box-shadow: 0 8px 20px rgba(0,0,0,.22); display: none; }
        html[data-theme="dark"] .kpi-page .an-pct-bar { background: var(--crm-bg-input, #16202C); }
        html[data-theme="dark"] .kpi-page .an-title-btn { color: var(--crm-text-primary, #F1F5F9); }
        html[data-theme="dark"] .kpi-page .an-title-btn:hover { background: var(--crm-bg-surface-2, #273547); border-color: var(--crm-border, #3A4859); }
        html[data-theme="dark"] .kpi-page .an-mode-menu { background: var(--crm-bg-elevated, #2C3C50); border-color: var(--crm-border-strong, #52657C); }
        html[data-theme="dark"] .kpi-page .an-mode-opt { color: var(--crm-text-primary, #F1F5F9); }
        html[data-theme="dark"] .kpi-page .an-mode-opt:hover { background: var(--crm-bg-surface-2, #273547); color: #93C5FD; }
        html[data-theme="dark"] .kpi-page .an-series-bar,
        html[data-theme="dark"] .kpi-page .an-chart-stage { background: var(--crm-bg-surface-2, #273547); border-color: var(--crm-border, #3A4859); }
        html[data-theme="dark"] .kpi-page .an-series-chk { color: var(--crm-text-primary, #F1F5F9); }

        @media (max-width: 1180px) { .an-stat-grid { grid-template-columns: repeat(2, minmax(0, 1fr)); } .an-toolbar { grid-template-columns: repeat(3, minmax(0, 1fr)); } }
        @media (max-width: 850px) { .an-stat-grid, .an-toolbar { grid-template-columns: 1fr; } }

        /* Dark mode fixes para tarjetas originales y nueva seccion */
        html[data-theme="dark"] .kpi-page .kpi-stat { border-top-color: var(--card-color) !important; }
        html[data-theme="dark"] .kpi-page .aging-data strong,
        html[data-theme="dark"] .kpi-page .top-amount,
        html[data-theme="dark"] .kpi-page .top-client-link,
        html[data-theme="dark"] .kpi-page .kpi-panel-head h2,
        html[data-theme="dark"] .kpi-page .commitment-head strong,
        html[data-theme="dark"] .kpi-page .management-primary strong,
        html[data-theme="dark"] .kpi-page .management-title { color: var(--crm-text-primary, #F1F5F9) !important; }
        html[data-theme="dark"] .kpi-page .an-section { background: var(--crm-bg-card, #202C3A); border-color: var(--crm-border, #3A4859); }
        html[data-theme="dark"] .kpi-page .an-head { border-bottom-color: var(--crm-border, #3A4859); }
        html[data-theme="dark"] .kpi-page .an-head-icon { background: var(--crm-bg-surface-2, #273547); border-color: var(--crm-border-strong, #52657C); color: var(--crm-text-link, #70B1F0); }
        html[data-theme="dark"] .kpi-page .an-head h2,
        html[data-theme="dark"] .kpi-page .an-card-val,
        html[data-theme="dark"] .kpi-page .an-mini strong,
        html[data-theme="dark"] .kpi-page .an-chart-box h3 { color: var(--crm-text-primary, #F1F5F9); }
        html[data-theme="dark"] .kpi-page .an-head p,
        html[data-theme="dark"] .kpi-page .an-card-lbl,
        html[data-theme="dark"] .kpi-page .an-card-sub,
        html[data-theme="dark"] .kpi-page .an-mini span,
        html[data-theme="dark"] .kpi-page .an-chart-box p.an-chart-desc,
        html[data-theme="dark"] .kpi-page .an-period-field label { color: var(--crm-text-secondary, #B8C4D3); }
        html[data-theme="dark"] .kpi-page .an-period-meta { background: var(--crm-bg-surface-2, #273547); border-color: var(--crm-border, #3A4859); color: var(--crm-text-secondary, #B8C4D3); }
        html[data-theme="dark"] .kpi-page .an-card { background: var(--crm-bg-surface-2, #273547); border-right-color: var(--crm-border, #3A4859); border-bottom-color: var(--crm-border, #3A4859); border-left-color: var(--crm-border, #3A4859); border-top-color: var(--an-color, #4D9BE8); }
        html[data-theme="dark"] .kpi-page .an-mini,
        html[data-theme="dark"] .kpi-page .an-chart-box,
        html[data-theme="dark"] .kpi-page .an-pill { background: var(--crm-bg-surface-2, #273547); border-color: var(--crm-border, #3A4859); color: var(--crm-text-primary, #F1F5F9); }
        html[data-theme="dark"] .kpi-page .an-pill strong { color: var(--crm-text-link, #70B1F0); }
        html[data-theme="dark"] .kpi-page .an-bar-row-head { color: var(--crm-text-secondary, #B8C4D3); }
        html[data-theme="dark"] .kpi-page .an-bar-track { background: var(--crm-bg-input, #16202C); }
        html[data-theme="dark"] .kpi-page .an-limit-note { background: rgba(233, 180, 76, .14); border-color: rgba(233, 180, 76, .4); color: #FDE68A; }
        html[data-theme="dark"] .kpi-page .an-table-wrap { border-color: var(--crm-border, #3A4859); }
        html[data-theme="dark"] .kpi-page .an-table th { background: var(--crm-bg-surface-2, #273547); color: var(--crm-text-secondary, #B8C4D3); border-bottom-color: var(--crm-border, #3A4859); }
        html[data-theme="dark"] .kpi-page .an-table td { color: var(--crm-text-table, #E2EAF3); border-bottom-color: var(--crm-border, #3A4859); }
        html[data-theme="dark"] .kpi-page .an-badge { background: rgba(77, 155, 232, .2); color: #93C5FD; }
        html[data-theme="dark"] .kpi-page .an-badge.ok { background: rgba(67, 181, 129, .2); color: #6EE7B7; }
        html[data-theme="dark"] .kpi-page .an-badge.warn { background: rgba(233, 180, 76, .2); color: #FDE68A; }
        html[data-theme="dark"] .kpi-page .an-badge.bad { background: rgba(230, 107, 115, .2); color: #FCA5A5; }

        @media (max-width: 1280px) {
            .kpi-stat-grid { grid-template-columns: repeat(3, minmax(0, 1fr)); }
            .kpi-filter-grid { grid-template-columns: repeat(3, minmax(0, 1fr)); }
            .kpi-dashboard { grid-template-columns: minmax(280px, .9fr) minmax(420px, 1.4fr); }
            .kpi-dashboard .state-panel { grid-column: 1 / -1; }
            .state-bars { height: 220px; }
            .kpi-lower { grid-template-columns: 1fr 1.4fr; }
            .kpi-lower .commitments-panel { grid-column: 1 / -1; }
            .commitments { grid-template-columns: repeat(2, 1fr); }
        }
        @media (max-width: 850px) {
            .kpi-page { padding: 14px 0 30px; }
            .kpi-head { flex-direction: column; }
            .kpi-filter-grid, .kpi-stat-grid, .kpi-dashboard, .kpi-lower { grid-template-columns: 1fr; }
            .kpi-dashboard .state-panel, .kpi-lower .commitments-panel { grid-column: auto; }
            .aging-layout { grid-template-columns: 1fr; justify-items: center; }
            .aging-list { width: 100%; }
            .commitments { grid-template-columns: 1fr; }
        }
        @media print {
            @page { size: landscape; margin: 9mm; }
            body { background: #fff !important; }
            .app-topbar, .app-sidebar, .kpi-filter-card, .kpi-actions { display: none !important; }
            .app-workspace { display: block !important; width: 100% !important; max-width: none !important; }
            .app-main-panel, .app-content { width: 100% !important; max-width: none !important; padding: 0 !important; }
            .kpi-page { padding: 0; zoom: .78; }
            .kpi-stat, .kpi-panel { box-shadow: none; break-inside: avoid; }
            .kpi-dashboard, .kpi-lower { break-inside: avoid; }
        }
    </style>
</asp:Content>

<asp:Content ID="Content2" ContentPlaceHolderID="MainContent" runat="server">
    <div class="kpi-page">
        <header class="kpi-head">
            <div class="kpi-head-title">
                <div class="kpi-page-icon" aria-hidden="true"><svg viewBox="0 0 24 24" width="20" height="20" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round"><path d="M12 16v5" fill="none"></path><path d="M16 14v7" fill="none"></path><path d="M20 10v11" fill="none"></path><path d="m22 3-8.646 8.646a.5.5 0 0 1-.708 0L9.354 8.354a.5.5 0 0 0-.707 0L2 15" fill="none"></path><path d="M4 18v3" fill="none"></path><path d="M8 14v7" fill="none"></path></svg></div>
                <div>
                    <div class="kpi-breadcrumb">Cobranzas&nbsp;&nbsp;/&nbsp;&nbsp;KPIs de cobranza</div>
                    <h1>Indicadores de cobranza</h1>
                    <p>Supervisa la cartera, su evolución y la actividad operativa con información actual del sistema.</p>
                </div>
            </div>
            <div class="kpi-actions">
                <button type="button" class="kpi-btn" title="Exportar o imprimir el panel de indicadores" onclick="window.print(); return false;"><svg class="kpi-svg" viewBox="0 0 24 24" width="15" height="15" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true" style="margin-right:6px;"><path d="M21 15v4a2 2 0 0 1-2 2H5a2 2 0 0 1-2-2v-4" fill="none"></path><polyline points="7 10 12 15 17 10" fill="none"></polyline><line x1="12" x2="12" y1="15" y2="3"></line></svg>Exportar pantalla a PDF</button>
                <a class="kpi-btn kpi-btn-primary" title="Abrir bandeja operativa de Gestión de Cartera" href="<%= ResolveUrl("~/GestionTributaria/Cobranza/GestionCartera.aspx") %>"><svg class="kpi-svg" viewBox="0 0 24 24" width="15" height="15" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true" style="margin-right:6px;"><path d="M21 12V7H5a2 2 0 0 1 0-4h14v4" fill="none"></path><path d="M3 5v14a2 2 0 0 0 2 2h16v-5" fill="none"></path><path d="M18 12a2 2 0 0 0 0 4h4v-4Z" fill="none"></path></svg>Ir a gestión de cartera</a>
            </div>
        </header>

        <asp:Label ID="lblSchemaWarning" runat="server" CssClass="kpi-warning" Visible="false"></asp:Label>

        <section class="kpi-filter-card" aria-label="Filtros universales del dashboard">
            <div class="kpi-filter-grid">
                <div class="kpi-field"><label for="<%= txtCliente.ClientID %>">Cliente o identificación</label><asp:TextBox ID="txtCliente" runat="server" CssClass="kpi-input" placeholder="Nombre, RUC o cédula" /></div>
                <div class="kpi-field"><label for="<%= ddlResponsable.ClientID %>">Responsable</label><asp:DropDownList ID="ddlResponsable" runat="server" CssClass="kpi-input" /></div>
                <div class="kpi-field"><label for="<%= ddlTipoCliente.ClientID %>">Tipo de cliente</label><asp:DropDownList ID="ddlTipoCliente" runat="server" CssClass="kpi-input"><asp:ListItem Value="">Todos</asp:ListItem><asp:ListItem Value="1">Persona natural</asp:ListItem><asp:ListItem Value="2">Persona jurídica</asp:ListItem></asp:DropDownList></div>
                <div class="kpi-field"><label for="<%= txtFechaDesde.ClientID %>">Vencimiento desde</label><asp:TextBox ID="txtFechaDesde" runat="server" TextMode="Date" CssClass="kpi-input" /></div>
                <div class="kpi-field"><label for="<%= txtFechaHasta.ClientID %>">Vencimiento hasta</label><asp:TextBox ID="txtFechaHasta" runat="server" TextMode="Date" CssClass="kpi-input" /></div>
                <div class="kpi-filter-actions"><asp:Button ID="btnLimpiar" runat="server" Text="Limpiar" CssClass="kpi-btn" OnClick="btnLimpiar_Click" /><asp:Button ID="btnAplicar" runat="server" Text="Aplicar filtros" CssClass="kpi-btn kpi-btn-primary" OnClick="btnAplicar_Click" /></div>
            </div>
        </section>

        <section class="kpi-stat-grid" aria-label="Resumen monetario">
            <article class="kpi-stat stat-total"><span class="kpi-stat-label">Total por cobrar</span><asp:Label ID="lblTotalPorCobrar" runat="server" CssClass="kpi-stat-value" /><asp:Label ID="lblClientesTotal" runat="server" CssClass="kpi-stat-count" /></article>
            <article class="kpi-stat stat-green"><span class="kpi-stat-label">Vencido 0 - 30 días</span><asp:Label ID="lblVencido30" runat="server" CssClass="kpi-stat-value" /><asp:Label ID="lblClientes30" runat="server" CssClass="kpi-stat-count" /></article>
            <article class="kpi-stat stat-orange"><span class="kpi-stat-label">Vencido 31 - 60 días</span><asp:Label ID="lblVencido60" runat="server" CssClass="kpi-stat-value" /><asp:Label ID="lblClientes60" runat="server" CssClass="kpi-stat-count" /></article>
            <article class="kpi-stat stat-red"><span class="kpi-stat-label">Vencido 61 - 90 días</span><asp:Label ID="lblVencido90" runat="server" CssClass="kpi-stat-value" /><asp:Label ID="lblClientes90" runat="server" CssClass="kpi-stat-count" /></article>
            <article class="kpi-stat stat-purple"><span class="kpi-stat-label">Más de 90 días</span><asp:Label ID="lblVencidoMas90" runat="server" CssClass="kpi-stat-value" /><asp:Label ID="lblClientesMas90" runat="server" CssClass="kpi-stat-count" /></article>
            <article class="kpi-stat stat-invoice"><span class="kpi-stat-label">Cobrado pendiente de facturar</span><asp:Label ID="lblCobradoPendiente" runat="server" CssClass="kpi-stat-value" /><asp:Label ID="lblClientesCobrado" runat="server" CssClass="kpi-stat-count" /></article>
        </section>

        <section class="an-section" aria-label="Análisis comparativo de ventas, cobros y cartera">
            <div class="an-head">
                <div class="an-head-title">
                    <span class="an-head-icon" aria-hidden="true">
                        <svg viewBox="0 0 24 24" width="18" height="18" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round"><path d="M3 3v18h18"></path><path d="m19 9-5 5-4-4-3 3"></path></svg>
                    </span>
                    <div class="an-title-wrap">
                        <button type="button" id="anTitleBtn" class="an-title-btn" onclick="anToggleModeMenu(event);" title="Haz clic para cambiar el tipo de análisis">
                            <span id="anTitleText">Ventas vs. cobros</span>
                            <span class="an-title-caret">▼</span>
                        </button>
                        <div id="anModeMenu" class="an-mode-menu" role="menu">
                            <button type="button" class="an-mode-opt is-active" data-mode="VENTAS_COBROS" onclick="anSelectMode('VENTAS_COBROS');">1. Ventas vs. cobros</button>
                            <button type="button" class="an-mode-opt" data-mode="RECUPERACION_META" onclick="anSelectMode('RECUPERACION_META');">2. Recuperación vs. meta</button>
                            <button type="button" class="an-mode-opt" data-mode="CARTERA_PENDIENTE" onclick="anSelectMode('CARTERA_PENDIENTE');">3. Cartera pendiente</button>
                            <button type="button" class="an-mode-opt" data-mode="RENDIMIENTO_SERVICIO" onclick="anSelectMode('RENDIMIENTO_SERVICIO');">4. Rendimiento por servicio</button>
                            <button type="button" class="an-mode-opt" data-mode="CUMPLIMIENTO" onclick="anSelectMode('CUMPLIMIENTO');">5. Cumplimiento de cobranza</button>
                            <button type="button" class="an-mode-opt" data-mode="EVOLUCION_PAGOS" onclick="anSelectMode('EVOLUCION_PAGOS');">6. Evolución de pagos</button>
                        </div>
                        <p id="anSubtitleText">Comparativo de obligaciones generadas, cobros aplicados, saldo pendiente y meta (hora Ecuador UTC-05:00).</p>
                    </div>
                </div>
            </div>

            <div class="an-toolbar">
                <div class="an-period-field">
                    <label for="<%= ddlPeriodoAnalisis.ClientID %>">Período</label>
                    <asp:DropDownList ID="ddlPeriodoAnalisis" runat="server" CssClass="kpi-input" AutoPostBack="true" OnSelectedIndexChanged="ddlPeriodoAnalisis_SelectedIndexChanged">
                        <asp:ListItem Value="HOY">Hoy</asp:ListItem>
                        <asp:ListItem Value="7D">Últimos 7 días</asp:ListItem>
                        <asp:ListItem Value="30D" Selected="True">Últimos 30 días</asp:ListItem>
                        <asp:ListItem Value="MES_ACTUAL">Mes actual</asp:ListItem>
                        <asp:ListItem Value="MES_ANTERIOR">Mes anterior</asp:ListItem>
                        <asp:ListItem Value="12M">Últimos 12 meses</asp:ListItem>
                        <asp:ListItem Value="ANIO_ACTUAL">Año actual (Ene - Dic)</asp:ListItem>
                        <asp:ListItem Value="PERSONALIZADO">Rango personalizado</asp:ListItem>
                    </asp:DropDownList>
                </div>
                <div class="an-period-field">
                    <label for="<%= txtAnalisisDesde.ClientID %>">Desde</label>
                    <asp:TextBox ID="txtAnalisisDesde" runat="server" TextMode="Date" CssClass="kpi-input" />
                </div>
                <div class="an-period-field">
                    <label for="<%= txtAnalisisHasta.ClientID %>">Hasta</label>
                    <asp:TextBox ID="txtAnalisisHasta" runat="server" TextMode="Date" CssClass="kpi-input" />
                </div>
                <div class="an-period-field">
                    <label for="<%= ddlServicioAnalisis.ClientID %>">Servicio</label>
                    <asp:DropDownList ID="ddlServicioAnalisis" runat="server" CssClass="kpi-input" />
                </div>
                <div class="an-period-field">
                    <label for="<%= ddlModoFechaAnalisis.ClientID %>">Tipo de análisis</label>
                    <asp:DropDownList ID="ddlModoFechaAnalisis" runat="server" CssClass="kpi-input">
                        <asp:ListItem Value="ACTIVIDAD" Selected="True">Actividad del período</asp:ListItem>
                        <asp:ListItem Value="COHORTE">Recuperación de cohorte</asp:ListItem>
                    </asp:DropDownList>
                </div>
                <div class="an-period-field">
                    <label for="<%= txtMetaCobranza.ClientID %>">Meta ($)</label>
                    <asp:TextBox ID="txtMetaCobranza" runat="server" CssClass="kpi-input" Text="0.00" placeholder="Ej. 10000" />
                </div>
                <asp:Button ID="btnAplicarAnalisis" runat="server" Text="Aplicar" CssClass="kpi-btn kpi-btn-primary" OnClick="btnAplicarAnalisis_Click" CausesValidation="false" />
            </div>

            <div class="an-series-bar">
                <div class="an-series-checks">
                    <span id="pillSerieVentas" role="checkbox" aria-checked="true" tabindex="0" class="an-series-pill is-active" style="--pill-color:#0d57f2;" onclick="anToggleSeries(this);" onkeydown="if(event.key==='Enter'||event.key===' '){event.preventDefault();anToggleSeries(this);}"><span class="an-pill-box" aria-hidden="true"></span>Ventas generadas</span>
                    <span id="pillSerieCobros" role="checkbox" aria-checked="true" tabindex="0" class="an-series-pill is-active" style="--pill-color:#22a66f;" onclick="anToggleSeries(this);" onkeydown="if(event.key==='Enter'||event.key===' '){event.preventDefault();anToggleSeries(this);}"><span class="an-pill-box" aria-hidden="true"></span>Cobros aplicados</span>
                    <span id="pillSeriePendiente" role="checkbox" aria-checked="true" tabindex="0" class="an-series-pill is-active" style="--pill-color:#f59e0b;" onclick="anToggleSeries(this);" onkeydown="if(event.key==='Enter'||event.key===' '){event.preventDefault();anToggleSeries(this);}"><span class="an-pill-box" aria-hidden="true"></span>Saldo pendiente</span>
                    <span id="pillSerieMeta" role="checkbox" aria-checked="false" tabindex="0" class="an-series-pill" style="--pill-color:#7a4de8;" onclick="anToggleSeries(this);" onkeydown="if(event.key==='Enter'||event.key===' '){event.preventDefault();anToggleSeries(this);}"><span class="an-pill-box" aria-hidden="true"></span>Meta de cobranza</span>
                </div>
                <span style="font-size:11px;color:#64748b;"><strong>Rango:</strong> <asp:Label ID="lblAnRangoActivo" runat="server" Text="-" /> · <asp:Label ID="lblAnCriterioFecha" runat="server" Text="" /></span>
            </div>

            <div class="an-chart-stage">
                <div id="anChartHost"></div>
                <div id="anChartTooltip" class="an-tooltip"></div>
                <asp:Literal ID="litAnChartDataScript" runat="server" />
            </div>

            <div class="an-stat-grid" style="margin-bottom:0;">
                <div class="an-card" style="--an-color:#0d57f2;">
                    <span class="an-card-lbl">Ventas generadas</span>
                    <asp:Label ID="lblAnVentasMonto" runat="server" CssClass="an-card-val" Text="$ 0,00" />
                    <asp:Label ID="lblAnVentasDetalle" runat="server" CssClass="an-card-sub" Text="0 documentos" />
                </div>
                <div class="an-card" style="--an-color:#22a66f;">
                    <span class="an-card-lbl">Cobros aplicados</span>
                    <asp:Label ID="lblAnMontoRecuperado" runat="server" CssClass="an-card-val" Text="$ 0,00" />
                    <asp:Label ID="lblAnMontoRecuperadoDetalle" runat="server" CssClass="an-card-sub" Text="0 documentos" />
                </div>
                <div class="an-card" style="--an-color:#f59e0b;">
                    <span class="an-card-lbl">Saldo pendiente</span>
                    <asp:Label ID="lblAnCarteraPendiente" runat="server" CssClass="an-card-val" Text="$ 0,00" />
                    <asp:Label ID="lblAnCarteraPendienteDetalle" runat="server" CssClass="an-card-sub" Text="0 documentos" />
                </div>
                <div class="an-card" style="--an-color:#7a4de8;">
                    <span class="an-card-lbl">Recuperación / Meta</span>
                    <asp:Label ID="lblAnPctRecuperacion" runat="server" CssClass="an-card-val" Text="0,0% / 0,0%" />
                    <div class="an-pct-bar" aria-hidden="true"><asp:Literal ID="litAnBarraPct" runat="server" /></div>
                    <asp:Label ID="lblAnBaseComparable" runat="server" CssClass="an-card-sub" Text="Total: 0 | Parcial: 0 | Sin cobro: 0" />
                </div>
            </div>
        </section>

        <section class="kpi-dashboard">
            <article class="kpi-panel">
                <div class="kpi-panel-head"><div><h2>Distribución por antigüedad</h2><p>Participación de la cartera vencida.</p></div></div>
                <div class="kpi-panel-body aging-layout">
                    <div class="aging-donut" style="background:<%= DonutBackground %>"><div class="aging-donut-center">Cartera vencida<strong><%= TotalVencidoTexto %></strong></div></div>
                    <div class="aging-list"><asp:Repeater ID="rptAntiguedad" runat="server"><ItemTemplate><div class="aging-item"><span class="aging-dot" style='--dot:<%# Eval("Color") %>'></span><span class="aging-name"><%# Eval("Nombre") %></span><span class="aging-data"><strong><%# Eval("MontoTexto") %></strong><small><%# Eval("PorcentajeTexto") %></small></span></div></ItemTemplate></asp:Repeater></div>
                </div>
            </article>

            <article class="kpi-panel state-panel">
                <div class="kpi-panel-head"><div><h2>Estado de cartera</h2><p>Distribución monetaria de los estados actuales.</p></div></div>
                <div class="kpi-panel-body state-bars"><asp:Repeater ID="rptEstadoCartera" runat="server"><ItemTemplate><div class="state-column"><div class="state-value"><%# Eval("PorcentajeTexto") %></div><div class="state-track"><div class="state-fill" style='--bar:<%# Eval("Color") %>;height:<%# Eval("Altura") %>%'></div></div><div class="state-name"><%# Eval("Nombre") %><br /><%# Eval("MontoTexto") %></div></div></ItemTemplate></asp:Repeater></div>
            </article>
        </section>

        <section class="kpi-lower">
            <article class="kpi-panel">
                <div class="kpi-panel-head"><div><h2>Gestión del mes</h2><p>Acciones registradas por el equipo de cobranza.</p></div></div>
                <div class="kpi-panel-body">
                    <div class="management-primary"><small>Acción más realizada</small><asp:Label ID="lblGestionPrincipal" runat="server" CssClass="management-title" /><asp:Label ID="lblGestionPrincipalDetalle" runat="server" /></div>
                    <div class="management-list"><asp:Repeater ID="rptGestionesMes" runat="server"><ItemTemplate><div><div class="management-row-head"><span><%# Eval("Nombre") %></span><span><%# Eval("PorcentajeTexto") %></span></div><div class="management-track"><div class="management-fill" style='width:<%# Eval("Porcentaje") %>%'></div></div></div></ItemTemplate></asp:Repeater></div>
                </div>
            </article>

            <article class="kpi-panel">
                <div class="kpi-panel-head"><div><h2>Top clientes con montos vencidos</h2><p>Clientes de mayor impacto económico para priorizar contacto.</p></div><a class="kpi-link" href="<%= ResolveUrl("~/GestionTributaria/Cobranza/GestionCartera.aspx") %>">Ver todos</a></div>
                <div class="kpi-panel-body" style="padding-top:10px"><asp:Repeater ID="rptTopClientes" runat="server"><HeaderTemplate><table class="top-table"><thead><tr><th>Cliente</th><th>Saldo vencido</th><th>Días mora</th></tr></thead><tbody></HeaderTemplate><ItemTemplate><tr><td><span class="top-client"><a class="top-client-link" href='<%# ResolveUrl("~/GestionTributaria/Cobranza/GestionCartera.aspx?idCli=" + Eval("IdCliente")) %>'><%# Eval("Cliente") %></a></span><span class="top-id"><%# Eval("Identificacion") %></span></td><td><span class="top-amount"><%# Eval("MontoTexto") %></span></td><td><span class="top-days"><%# Eval("DiasTexto") %></span></td></tr></ItemTemplate><FooterTemplate></tbody></table></FooterTemplate></asp:Repeater><asp:Panel ID="pnlTopVacio" runat="server" CssClass="empty-state" Visible="false">No hay clientes vencidos para los filtros seleccionados.</asp:Panel></div>
            </article>

            <article class="kpi-panel commitments-panel">
                <div class="kpi-panel-head"><div><h2>Compromisos de pago</h2><p>Seguimiento de acuerdos y promesas registrados.</p></div></div>
                <div class="kpi-panel-body commitments">
                    <div class="commitment-box"><div class="commitment-head"><strong>Acuerdos de pago</strong><a class="kpi-link" href="<%= ResolveUrl("~/GestionTributaria/Cobranza/PromesasPago.aspx?vista=ACUERDOS") %>">Ver todos</a></div><div class="commitment-counts"><div class="commitment-count" style="--count-color:#25a66f"><asp:Label ID="lblAcuerdosAlDia" runat="server" /><span>Al día</span></div><div class="commitment-count" style="--count-color:#0d57f2"><asp:Label ID="lblAcuerdosCurso" runat="server" /><span>En curso</span></div><div class="commitment-count" style="--count-color:#ef4d55"><asp:Label ID="lblAcuerdosIncumplidos" runat="server" /><span>Incumplidos</span></div></div></div>
                    <div class="commitment-box"><div class="commitment-head"><strong>Promesas de pago</strong><a class="kpi-link" href="<%= ResolveUrl("~/GestionTributaria/Cobranza/PromesasPago.aspx") %>">Ver todas</a></div><div class="commitment-counts"><div class="commitment-count" style="--count-color:#25a66f"><asp:Label ID="lblPromesasAlDia" runat="server" /><span>Al día</span></div><div class="commitment-count" style="--count-color:#0d57f2"><asp:Label ID="lblPromesasCurso" runat="server" /><span>En curso</span></div><div class="commitment-count" style="--count-color:#ef4d55"><asp:Label ID="lblPromesasIncumplidas" runat="server" /><span>Incumplidas</span></div></div></div>
                </div>
            </article>
        </section>
    </div>
    <style>
        .app-content .kpi-page .kpi-btn,
        .app-content .kpi-page input.kpi-btn,
        .RadForm_Silk.rfdButton .app-content .kpi-page input.kpi-btn {
            min-height: 40px !important;
            padding: 9px 15px !important;
            border: 1px solid #bed0e5 !important;
            border-radius: 10px !important;
            background: #ffffff !important;
            color: #173b6e !important;
            font-size: 12px !important;
            font-weight: 800 !important;
            box-shadow: 0 6px 16px rgba(22, 62, 110, .07) !important;
        }
        .app-content .kpi-page .kpi-btn:hover,
        .app-content .kpi-page input.kpi-btn:hover {
            border-color: #7ea9de !important;
            background: #f5f9ff !important;
            color: #173b6e !important;
        }
        .app-content .kpi-page .kpi-btn-primary,
        .app-content .kpi-page input.kpi-btn-primary,
        .RadForm_Silk.rfdButton .app-content .kpi-page input.kpi-btn-primary {
            border-color: #0d57f2 !important;
            background: linear-gradient(180deg, #2471ff, #0d57f2) !important;
            color: #ffffff !important;
            box-shadow: 0 8px 18px rgba(13, 87, 242, .22) !important;
        }
        .app-content .kpi-page .kpi-btn-primary:hover,
        .app-content .kpi-page input.kpi-btn-primary:hover {
            border-color: #0846cb !important;
            background: linear-gradient(180deg, #1d63e7, #0846cb) !important;
            color: #ffffff !important;
        }
        .app-content .kpi-page .kpi-input {
            width: 100% !important;
            min-height: 40px !important;
            padding: 9px 11px !important;
            border: 1px solid #bfd0e2 !important;
            border-radius: 9px !important;
            background: #fbfdff !important;
            color: #173154 !important;
            box-shadow: none !important;
        }
        .app-content .kpi-page .kpi-input:focus {
            border-color: #2d73ff !important;
            box-shadow: 0 0 0 3px rgba(45, 115, 255, .12) !important;
        }
    </style>
    <script>
        (function () {
            var anMode = 'VENTAS_COBROS';
            var modeConfig = {
                VENTAS_COBROS: { title: 'Ventas vs. cobros', sub: 'Comparativo de obligaciones generadas, cobros aplicados y saldo pendiente.', series: { v: true, c: true, p: true, m: false } },
                RECUPERACION_META: { title: 'Recuperación vs. meta', sub: 'Comparación de cobros efectivamente aplicados frente a la meta configurable.', series: { v: false, c: true, p: false, m: true } },
                CARTERA_PENDIENTE: { title: 'Cartera pendiente', sub: 'Saldo pendiente real frente a ventas generadas en el período.', series: { v: true, c: false, p: true, m: false } },
                RENDIMIENTO_SERVICIO: { title: 'Rendimiento por servicio', sub: 'Comparativo horizontal de ventas, cobros y saldo pendiente por servicio.', series: { v: true, c: true, p: true, m: false } },
                CUMPLIMIENTO: { title: 'Cumplimiento de cobranza', sub: 'Evolución conjunta de ventas, cobros aplicados y meta de cobranza.', series: { v: true, c: true, p: false, m: true } },
                EVOLUCION_PAGOS: { title: 'Evolución de pagos', sub: 'Tendencia cronológica de cobros efectivamente aplicados.', series: { v: false, c: true, p: false, m: false } }
            };

            function fmtUsd(val) {
                var n = Number(val || 0);
                return '$ ' + n.toLocaleString('es-EC', { minimumFractionDigits: 2, maximumFractionDigits: 2 });
            }

            function fmtShort(val) {
                var n = Number(val || 0);
                if (n >= 1000000) return '$' + (n / 1000000).toFixed(1) + 'M';
                if (n >= 1000) return '$' + (n / 1000).toFixed(1) + 'K';
                return '$' + Math.round(n);
            }

            function esc(s) {
                return String(s || '').replace(/&/g, '&amp;').replace(/</g, '&lt;').replace(/>/g, '&gt;');
            }

            window.anToggleModeMenu = function (e) {
                if (e && e.stopPropagation) e.stopPropagation();
                var m = document.getElementById('anModeMenu');
                if (m) m.classList.toggle('is-open');
            };

            function setPillState(id, active) {
                var el = document.getElementById(id);
                if (!el) return;
                el.setAttribute('aria-checked', active ? 'true' : 'false');
                el.classList.toggle('is-active', !!active);
            }

            function isPillActive(id) {
                var el = document.getElementById(id);
                return !!(el && el.getAttribute('aria-checked') === 'true');
            }

            window.anToggleSeries = function (el) {
                if (!el) return;
                var next = el.getAttribute('aria-checked') !== 'true';
                el.setAttribute('aria-checked', next ? 'true' : 'false');
                el.classList.toggle('is-active', next);
                window.anRenderChart();
            };

            window.anSelectMode = function (mode) {
                anMode = modeConfig[mode] ? mode : 'VENTAS_COBROS';
                var cfg = modeConfig[anMode];
                var t = document.getElementById('anTitleText');
                var s = document.getElementById('anSubtitleText');
                if (t) t.textContent = cfg.title;
                if (s) s.textContent = cfg.sub;
                setPillState('pillSerieVentas', cfg.series.v);
                setPillState('pillSerieCobros', cfg.series.c);
                setPillState('pillSeriePendiente', cfg.series.p);
                setPillState('pillSerieMeta', cfg.series.m);
                Array.prototype.forEach.call(document.querySelectorAll('#anModeMenu .an-mode-opt'), function (btn) {
                    btn.classList.toggle('is-active', btn.getAttribute('data-mode') === anMode);
                });
                var m = document.getElementById('anModeMenu');
                if (m) m.classList.remove('is-open');
                window.anRenderChart();
            };

            window.anRenderChart = function () {
                var host = document.getElementById('anChartHost');
                var tip = document.getElementById('anChartTooltip');
                var data = window.anChartPayload;
                if (!host || !data) return;
                if (tip) tip.style.display = 'none';

                var showV = isPillActive('pillSerieVentas');
                var showC = isPillActive('pillSerieCobros');
                var showP = isPillActive('pillSeriePendiente');
                var showM = isPillActive('pillSerieMeta');

                if (anMode === 'RENDIMIENTO_SERVICIO') {
                    var srvs = data.services || [];
                    if (srvs.length === 0) {
                        host.innerHTML = '<div class="empty-state">No existen datos por servicio en el período seleccionado.</div>';
                        return;
                    }
                    var maxS = 1;
                    srvs.forEach(function (r) { maxS = Math.max(maxS, showV ? r.v : 0, showC ? r.c : 0, showP ? r.p : 0); });
                    var html = '<div class="an-bar-list">';
                    srvs.slice(0, 8).forEach(function (r) {
                        html += '<div><div class="an-bar-row-head"><span>' + esc(r.n) + '</span><span>V: ' + fmtUsd(r.v) + ' · C: ' + fmtUsd(r.c) + ' · P: ' + fmtUsd(r.p) + '</span></div>';
                        if (showV) html += '<div class="an-bar-track" style="margin-bottom:3px;"><div class="an-bar-fill" style="width:' + Math.min(100, (r.v * 100 / maxS)).toFixed(1) + '%;background:#0d57f2;"></div></div>';
                        if (showC) html += '<div class="an-bar-track" style="margin-bottom:3px;"><div class="an-bar-fill" style="width:' + Math.min(100, (r.c * 100 / maxS)).toFixed(1) + '%;background:#22a66f;"></div></div>';
                        if (showP) html += '<div class="an-bar-track"><div class="an-bar-fill" style="width:' + Math.min(100, (r.p * 100 / maxS)).toFixed(1) + '%;background:#f59e0b;"></div></div>';
                        html += '</div>';
                    });
                    html += '</div>';
                    host.innerHTML = html;
                    return;
                }

                var pts = data.points || [];
                if (pts.length === 0) {
                    host.innerHTML = '<div class="empty-state">No hay puntos de datos para el rango seleccionado.</div>';
                    return;
                }

                var metaVal = Number(data.meta || 0);
                var maxVal = 1;
                pts.forEach(function (pt) {
                    if (showV) maxVal = Math.max(maxVal, pt.v);
                    if (showC) maxVal = Math.max(maxVal, pt.c);
                    if (showP) maxVal = Math.max(maxVal, pt.p);
                    if (showM) maxVal = Math.max(maxVal, metaVal);
                });

                var W = 960, H = 250, pL = 58, pR = 20, pT = 18, pB = 34;
                var plotW = W - pL - pR, plotH = H - pT - pB;
                var svg = '<svg viewBox="0 0 ' + W + ' ' + H + '" style="width:100%;height:auto;display:block;" role="img">';
                for (var g = 0; g <= 4; g++) {
                    var gy = pT + (plotH * g / 4);
                    var gVal = maxVal * (4 - g) / 4;
                    svg += '<line x1="' + pL + '" y1="' + gy.toFixed(1) + '" x2="' + (W - pR) + '" y2="' + gy.toFixed(1) + '" stroke="rgba(148,163,184,0.22)" stroke-dasharray="3,3" />';
                    svg += '<text x="' + (pL - 8) + '" y="' + (gy + 3.5).toFixed(1) + '" text-anchor="end" fill="currentColor" opacity="0.65" font-size="10">' + esc(fmtShort(gVal)) + '</text>';
                }

                var n = pts.length;
                function xAt(i) { return n === 1 ? pL + plotW / 2 : pL + (plotW * i / (n - 1)); }
                function yAt(v) { return pT + plotH - ((v / maxVal) * plotH); }

                function buildLine(key, color, dashed) {
                    var poly = '', dots = '';
                    for (var i = 0; i < n; i++) {
                        var val = key === 'm' ? metaVal : Number(pts[i][key] || 0);
                        var x = xAt(i), y = yAt(val);
                        poly += x.toFixed(1) + ',' + y.toFixed(1) + ' ';
                        if (key !== 'm') dots += '<circle cx="' + x.toFixed(1) + '" cy="' + y.toFixed(1) + '" r="3.5" fill="' + color + '" />';
                    }
                    var dash = dashed ? ' stroke-dasharray="6,4"' : '';
                    return '<polyline fill="none" stroke="' + color + '" stroke-width="2.5" stroke-linecap="round" stroke-linejoin="round"' + dash + ' points="' + poly.trim() + '" />' + dots;
                }

                if (showV) svg += buildLine('v', '#0d57f2', false);
                if (showC) svg += buildLine('c', '#22a66f', false);
                if (showP) svg += buildLine('p', '#f59e0b', false);
                if (showM) svg += buildLine('m', '#7a4de8', true);

                var stepLbl = n <= 12 ? 1 : Math.ceil(n / 10);
                for (var i = 0; i < n; i++) {
                    var x = xAt(i);
                    if (i === 0 || i === n - 1 || i % stepLbl === 0) {
                        svg += '<text x="' + x.toFixed(1) + '" y="' + (H - 10) + '" text-anchor="middle" fill="currentColor" opacity="0.7" font-size="10">' + esc(pts[i].l) + '</text>';
                    }
                    var colW = n === 1 ? plotW : (plotW / n);
                    svg += '<rect class="an-hover-col" data-idx="' + i + '" x="' + (x - colW / 2).toFixed(1) + '" y="' + pT + '" width="' + colW.toFixed(1) + '" height="' + plotH + '" fill="transparent" style="cursor:crosshair;" />';
                }
                svg += '</svg>';
                host.innerHTML = svg;

                Array.prototype.forEach.call(host.querySelectorAll('.an-hover-col'), function (rect) {
                    rect.addEventListener('mousemove', function (ev) {
                        if (!tip) return;
                        var idx = parseInt(rect.getAttribute('data-idx'), 10);
                        var pt = pts[idx];
                        if (!pt) return;
                        var lines = ['<strong>' + esc(pt.l) + '</strong>'];
                        if (showV) lines.push('<span style="color:#60a5fa;">● Ventas:</span> ' + fmtUsd(pt.v));
                        if (showC) lines.push('<span style="color:#34d399;">● Cobros:</span> ' + fmtUsd(pt.c));
                        if (showP) lines.push('<span style="color:#fbbf24;">● Pendiente:</span> ' + fmtUsd(pt.p));
                        if (showM) lines.push('<span style="color:#c4b5fd;">● Meta:</span> ' + fmtUsd(metaVal));
                        tip.innerHTML = lines.join('<br/>');
                        tip.style.display = 'block';
                        var box = host.parentElement.getBoundingClientRect();
                        var left = Math.min(box.width - 190, Math.max(8, ev.clientX - box.left + 12));
                        var top = Math.max(8, ev.clientY - box.top - 18);
                        tip.style.left = left + 'px';
                        tip.style.top = top + 'px';
                    });
                    rect.addEventListener('mouseleave', function () {
                        if (tip) tip.style.display = 'none';
                    });
                });
            };

            document.addEventListener('click', function () {
                var m = document.getElementById('anModeMenu');
                if (m) m.classList.remove('is-open');
            });

            if (document.readyState === 'loading') {
                document.addEventListener('DOMContentLoaded', window.anRenderChart);
            } else {
                window.anRenderChart();
            }
        })();
    </script>
</asp:Content>
