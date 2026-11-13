<%@ Page Title="Área Legal" Language="C#" MasterPageFile="~/Site1.Master" AutoEventWireup="true" CodeBehind="DashboardLegal.aspx.cs" Inherits="AspxMvc.Legal.DashboardLegal" %>
<script runat="server">
    protected override void OnPreInit(EventArgs e)
    {
        Session["modulo"] = "LEGAL";
        base.OnPreInit(e);
    }
</script>

<asp:Content ID="Content1" ContentPlaceHolderID="head" runat="server">
    <script src="https://cdn.jsdelivr.net/npm/chart.js"></script>
    <style>
        .legal-container {
            padding: 22px 26px;
            padding: 20px 24px 28px;
            max-width: 100%;
            margin: 0 auto;
            font-family: 'Segoe UI', system-ui, -apple-system, sans-serif;
        }

        
        .legal-container .rfdSelect,
        .legal-container select {
            width: auto !important;
            min-width: 140px;
            display: inline-flex !important;
        }

        /* ===== TOPBAR  */
        .legal-topbar {
            display: flex;
            justify-content: space-between;
            align-items: center;
            margin-bottom: 20px;
            flex-wrap: wrap;
            gap: 14px;
        }
        .legal-topbar-left h1 {
            font-size: 1.65rem;
            font-weight: 800;
            color: #0f172a;
            margin: 0 0 2px 0;
            letter-spacing: -0.02em;
        }
        .legal-topbar-left p {
            font-size: 0.86rem;
            color: #64748b;
            margin: 0;
            font-weight: 500;
        }
        .legal-topbar-right {
            display: flex;
            align-items: center;
            gap: 12px;
        }
        .select-filter {
            border: 1px solid #e2e8f0;
            border-radius: 8px;
            padding: 7px 14px;
            font-size: 0.84rem;
            color: #1e293b;
            background: #ffffff;
            cursor: pointer;
            font-weight: 600;
            box-shadow: 0 1px 2px rgba(15, 23, 42, 0.04);
            outline: none;
        }
        .legal-bell-btn {
            position: relative;
            width: 38px;
            height: 38px;
            border-radius: 10px;
            border: 1px solid #e2e8f0;
            background: #ffffff;
            display: inline-flex;
            align-items: center;
            justify-content: center;
            color: #1e293b;
            cursor: pointer;
            box-shadow: 0 1px 2px rgba(15, 23, 42, 0.04);
        }
        .legal-bell-dot {
            position: absolute;
            top: 6px;
            right: 7px;
            width: 8px;
            height: 8px;
            background: #ef4444;
            border-radius: 50%;
            border: 1.5px solid #ffffff;
        }
        .legal-profile-chip {
            display: inline-flex;
            align-items: center;
            gap: 12px;
        }
        .legal-profile-avatar {
            width: 46px;
            height: 46px;
            min-width: 46px;
            min-height: 46px;
            flex-shrink: 0;
            border-radius: 50%;
            border: 2px solid #ffffff;
            background: linear-gradient(135deg, #2563eb, #1d4ed8);
            color: #ffffff;
            font-weight: 700;
            font-size: 0.92rem;
            display: inline-flex;
            align-items: center;
            justify-content: center;
            box-shadow: 0 3px 10px rgba(37, 99, 235, 0.22);
        }
        .legal-profile-info {
            display: flex;
            flex-direction: column;
            line-height: 1.25;
            white-space: nowrap;
        }
        .legal-profile-name {
            font-size: 0.88rem;
            font-weight: 700;
            color: #0f172a;
        }
        .legal-profile-role {
            font-size: 0.75rem;
            color: #64748b;
            font-weight: 500;
        }
        .legal-dropdown-wrap {
            position: relative;
            display: inline-flex;
            align-items: center;
        }
        .legal-bell-btn:hover {
            background: #f8fafc;
            border-color: #cbd5e1;
        }
        .legal-profile-chip {
            cursor: pointer;
            padding: 5px 14px 5px 6px;
            border-radius: 999px;
            border: 1px solid transparent;
            transition: background .15s, border-color .15s;
            user-select: none;
        }
        .legal-profile-chip:hover,
        .legal-profile-chip.is-open {
            background: #ffffff;
            border-color: #e2e8f0;
            box-shadow: 0 2px 8px rgba(15, 23, 42, 0.06);
        }
        .legal-profile-caret {
            color: #64748b;
            font-size: 11px;
            margin-left: 2px;
        }
        .legal-popover {
            display: none;
            position: absolute;
            top: calc(100% + 10px);
            right: 0;
            width: 265px;
            background: #ffffff;
            border: 1px solid #e2e8f0;
            border-radius: 14px;
            box-shadow: 0 18px 40px rgba(15, 23, 42, 0.14);
            z-index: 9990;
            overflow: hidden;
        }
        .legal-popover.open { display: block; }
        .legal-popover-head {
            padding: 13px 15px;
            background: linear-gradient(135deg, #f8fbff, #eff6ff);
            border-bottom: 1px solid #e2e8f0;
            display: flex;
            align-items: center;
            gap: 10px;
        }
        .legal-popover-title {
            font-size: 13px;
            font-weight: 800;
            color: #0b3352;
        }
        .legal-popover-sub {
            font-size: 11.5px;
            color: #16a34a;
            font-weight: 600;
        }
        .legal-popover-list {
            padding: 6px;
        }
        .legal-menu-item {
            display: flex;
            align-items: center;
            gap: 10px;
            padding: 9px 11px;
            border-radius: 9px;
            font-size: 13px;
            font-weight: 600;
            color: #1e293b;
            cursor: pointer;
            text-decoration: none;
            transition: background .12s, color .12s;
            user-select: none;
        }
        .legal-menu-item:hover {
            background: #eff6ff;
            color: #1d4ed8;
        }
        .legal-menu-sep {
            height: 1px;
            background: #f1f5f9;
            margin: 5px 8px;
        }
        .legal-notif-item {
            display: flex;
            align-items: flex-start;
            gap: 9px;
            padding: 10px 12px;
            border-radius: 9px;
            font-size: 12.5px;
            color: #334155;
            cursor: pointer;
            transition: background .12s;
        }
        .legal-notif-item:hover { background: #f8fafc; }
        .legal-notif-dot {
            width: 8px;
            height: 8px;
            border-radius: 50%;
            margin-top: 5px;
            flex-shrink: 0;
        }
        .legal-profile-modal-bg {
            display: none;
            position: fixed;
            top: 0; left: 0; right: 0; bottom: 0;
            background: linear-gradient(135deg, rgba(15, 23, 42, .58) 0%, rgba(11, 51, 82, .72) 100%);
            backdrop-filter: blur(4px);
            -webkit-backdrop-filter: blur(4px);
            z-index: 99999;
            align-items: center;
            justify-content: center;
        }
        .legal-profile-modal-bg.open { display: flex; }
        .legal-profile-modal {
            background: #fff;
            border-radius: 16px;
            width: 92%;
            max-width: 390px;
            padding: 22px 24px;
            box-shadow: 0 24px 48px rgba(15, 23, 42, .3);
            border: 1px solid #e2e8f0;
        }
        .legal-profile-modal h3 { margin: 0 0 14px; font-size: 16px; font-weight: 800; color: #0b3352; }
        .legal-profile-modal label { display: block; font-size: 12px; font-weight: 700; color: #475569; margin: 10px 0 4px; }
        .legal-profile-modal input {
            width: 100% !important; box-sizing: border-box !important; padding: 9px 11px !important;
            border: 1px solid #cbd5e1 !important; border-radius: 9px !important; font-size: 13px !important;
            background: #fff !important; color: #0f172a !important; box-shadow: none !important;
            font-family: inherit !important;
        }
        .legal-cselect { position: relative; width: 100%; user-select: none; }
        .legal-cselect-btn {
            display: flex; align-items: center; justify-content: space-between;
            width: 100%; box-sizing: border-box; padding: 9px 12px;
            border: 1px solid #cbd5e1; border-radius: 9px; font-size: 13px;
            background: #fff; color: #0f172a; cursor: pointer; font-weight: 500;
        }
        .legal-cselect-btn:hover { border-color: #94a3b8; }
        .legal-cselect-list {
            display: none; position: absolute; left: 0; right: 0; top: calc(100% + 4px);
            background: #fff; border: 1px solid #cbd5e1; border-radius: 10px;
            box-shadow: 0 12px 28px rgba(15, 23, 42, .16); z-index: 100001;
            max-height: 210px; overflow-y: auto; padding: 4px;
        }
        .legal-cselect.open .legal-cselect-list { display: block; }
        .legal-cselect-opt {
            padding: 8px 10px; border-radius: 7px; font-size: 13px; color: #1e293b; cursor: pointer;
        }
        .legal-cselect-opt:hover { background: #eff6ff; color: #1d4ed8; }
        .legal-cselect-opt.active { background: #dbeafe; color: #1d4ed8; font-weight: 700; }
        .legal-pm-actions { display: flex; justify-content: flex-end; gap: 8px; margin-top: 18px; }
        .legal-pm-btn {
            display: inline-flex; align-items: center; justify-content: center;
            padding: 8px 15px; border-radius: 9px; font-size: 13px; font-weight: 700; cursor: pointer; user-select: none;
        }
        .legal-pm-btn--cancel { background: #f1f5f9; color: #475569; border: 1px solid #e2e8f0; }
        .legal-pm-btn--save { background: linear-gradient(135deg, #1d4ed8, #2563eb); color: #fff; }

        /* ===== TARJETAS KPI ===== */
        .kpi-row {
            display: grid;
            grid-template-columns: repeat(4, 1fr);
            gap: 16px;
            margin-bottom: 20px;
        }
        .kpi-card {
            background: #fff;
            border-radius: 14px;
            padding: 18px 20px;
            border: 1.5px solid transparent;
            box-shadow: 0 2px 8px rgba(15, 23, 42, 0.04);
            display: flex;
            justify-content: space-between;
            align-items: flex-start;
            gap: 12px;
            transition: transform 0.15s ease, box-shadow 0.15s ease;
        }
        .kpi-card--green {
            background: linear-gradient(#ffffff, #ffffff) padding-box,
                        linear-gradient(135deg, #16a34a 0%, #dcfce7 100%) border-box;
        }
        .kpi-card--amber {
            background: linear-gradient(#ffffff, #ffffff) padding-box,
                        linear-gradient(135deg, #d97706 0%, #fef3c7 100%) border-box;
        }
        .kpi-card--red {
            background: linear-gradient(#ffffff, #ffffff) padding-box,
                        linear-gradient(135deg, #dc2626 0%, #fee2e2 100%) border-box;
        }
        .kpi-card--blue {
            background: linear-gradient(#ffffff, #ffffff) padding-box,
                        linear-gradient(135deg, #2563eb 0%, #dbeafe 100%) border-box;
        }
        .kpi-card:hover {
            transform: translateY(-2px);
            box-shadow: 0 6px 16px rgba(15, 23, 42, 0.08);
        }
        .kpi-icon {
            width: 44px;
            height: 44px;
            border-radius: 50%;
            display: inline-flex;
            align-items: center;
            justify-content: center;
            flex-shrink: 0;
            border: 1px solid rgba(255, 255, 255, 0.8);
        }
        .kpi-icon svg {
            width: 20px;
            height: 20px;
            stroke: currentColor;
            stroke-width: 2;
            fill: none;
            stroke-linecap: round;
            stroke-linejoin: round;
        }
        .kpi-icon.green { background: #dcfce7; color: #15803d; box-shadow: 0 6px 14px rgba(22, 163, 74, 0.22); }
        .kpi-icon.amber { background: #fef3c7; color: #b45309; box-shadow: 0 6px 14px rgba(217, 119, 6, 0.22); }
        .kpi-icon.red { background: #fee2e2; color: #b91c1c; box-shadow: 0 6px 14px rgba(220, 38, 38, 0.22); }
        .kpi-icon.blue { background: #dbeafe; color: #1d4ed8; box-shadow: 0 6px 14px rgba(37, 99, 235, 0.22); }
        .kpi-card .kpi-label {
            font-size: 0.72rem;
            color: #64748b;
            font-weight: 700;
            text-transform: uppercase;
            letter-spacing: 0.06em;
            margin-bottom: 6px;
        }
        .kpi-card .kpi-value {
            font-size: 2.1rem;
            font-weight: 800;
            color: #0f172a;
            line-height: 1.05;
        }
        .kpi-card .kpi-value.danger { color: #dc2626; }
        .kpi-card .kpi-sub {
            font-size: 0.76rem;
            color: #64748b;
            margin-top: 6px;
            font-weight: 600;
            display: flex;
            align-items: center;
            gap: 4px;
        }
        .kpi-card .kpi-sub.success { color: #16a34a; }
        .kpi-card .kpi-sub.danger { color: #dc2626; }

        /* ===== GRILLA PRINCIPAL  */
        .legal-main-grid {
            display: grid;
            grid-template-columns: 1.55fr 1fr;
            gap: 18px;
            align-items: stretch;
        }
        .legal-right-stack {
            display: flex;
            flex-direction: column;
            gap: 18px;
        }
        .legal-right-stack > .panel-card:last-child {
            flex: 1;
        }
        .panel-card-pending {
            display: flex;
            flex-direction: column;
        }
        .panel-card-pending .panel-card-body {
            flex: 1;
        }
        .panel-card-footer {
            display: flex;
            justify-content: space-between;
            align-items: center;
            padding: 11px 20px;
            border-top: 1px solid #f1f5f9;
            background: #f8fafc;
            border-radius: 0 0 12px 12px;
            font-size: 0.78rem;
            color: #64748b;
            font-weight: 500;
        }
        .panel-card-footer a {
            color: #2563eb;
            font-weight: 700;
            text-decoration: none;
        }
        .panel-card-footer a:hover {
            text-decoration: underline;
        }

        /* ===== PANEL CARD ===== */
        .panel-card {
            background: #fff;
            border-radius: 12px;
            border: 1px solid #e2e8f0;
            box-shadow: 0 1px 3px rgba(15, 23, 42, 0.04);
            overflow: hidden; display: flex; flex-direction: column;
        }
        .panel-card-header {
            padding: 16px 20px 12px;
            display: flex;
            justify-content: space-between;
            align-items: center;
        }
        .panel-card-header h2 {
            font-size: 0.98rem;
            font-weight: 700;
            color: #0f172a;
            margin: 0;
        }
        .btn-ver-todos {
            font-size: 0.76rem;
            color: #2563eb;
            background: #eff6ff;
            border: 1px solid #bfdbfe;
            padding: 4px 10px;
            border-radius: 6px;
            text-decoration: none;
            font-weight: 600;
        }
        .btn-ver-todos:hover { background: #dbeafe; text-decoration: none; }
        .panel-card-body { padding: 4px 20px 18px; flex: 1; display: flex; flex-direction: column; }

        /* ===== TABLA PENDIENTES DE ESTA SEMANA ===== */
        .pending-table { width: 100%; border-collapse: collapse; height: 100%; }
        .pending-table tbody tr { cursor: pointer; transition: background 0.15s; }
        .pending-table tbody tr:hover td { background: #f8fafc; }
        .pending-table th {
            font-size: 0.75rem;
            font-weight: 600;
            color: #64748b;
            padding: 8px 8px 10px 0;
            text-align: left;
            border-bottom: 1px solid #e2e8f0;
        }
        .pending-table td {
            padding: 16px 8px 16px 0;
            font-size: 0.83rem;
            color: #1e293b;
            border-bottom: 1px solid #f1f5f9;
            vertical-align: middle;
        }
        .pending-table tr:last-child td { border-bottom: none; }
        .fecha-dot {
            display: inline-flex;
            align-items: center;
            gap: 7px;
            font-size: 0.8rem;
            color: #334155;
            font-weight: 500;
            white-space: nowrap;
        }
        .dot { width: 8px; height: 8px; border-radius: 50%; display: inline-block; flex-shrink: 0; }
        .dot-red { background: #ea580c; }
        .dot-amber { background: #f59e0b; }
        .dot-crimson { background: #be123c; }
        .dot-green { background: #16a34a; }

        .asunto-title { font-weight: 600; color: #0f172a; line-height: 1.3; }
        .asunto-sub { font-size: 0.76rem; color: #475569; margin-top: 2px; }

        /* ===== BADGES ESTADO ===== */
        .badge-estado {
            display: inline-block;
            padding: 4px 10px;
            border-radius: 6px;
            font-size: 0.74rem;
            font-weight: 600;
            white-space: nowrap;
        }
        .badge-urgente { background: #fee2e2; color: #dc2626; }
        .badge-proceso { background: #fef3c7; color: #b45309; }
        .badge-programado { background: #dbeafe; color: #1d4ed8; }
        .badge-pendiente { background: #f1f5f9; color: #475569; }
        .badge-revision { background: #e0f2fe; color: #0369a1; }
        .badge-activo { background: #dcfce7; color: #15803d; }

        /* ===== ASUNTOS POR PAÍS ===== */
        .country-panel-flex {
            display: flex;
            align-items: center;
            justify-content: space-between;
            gap: 18px;
            padding-top: 6px;
        }
        .chart-donut-wrap {
            position: relative;
            width: 130px;
            height: 130px;
            flex-shrink: 0;
        }
        .chart-donut-center {
            position: absolute;
            top: 50%; left: 50%;
            transform: translate(-50%, -50%);
            text-align: center;
            pointer-events: none;
        }
        .chart-donut-center .num { font-size: 1.65rem; font-weight: 800; color: #0f172a; line-height: 1; }
        .chart-donut-center .lbl { font-size: 0.72rem; color: #64748b; margin-top: 2px; }
        .country-legend { flex: 1; }
        .country-row {
            display: flex;
            justify-content: space-between;
            align-items: center;
            padding: 4px 0;
            font-size: 0.82rem;
        }
        .country-name { display: flex; align-items: center; gap: 8px; color: #334155; }
        .country-num { font-weight: 700; color: #0f172a; }
        .cc { width: 9px; height: 9px; border-radius: 50%; display: inline-block; }

        /* ===== CARGA DE TRABAJO POR ABOGADA ===== */
        .workload-row {
            display: flex;
            align-items: center;
            gap: 12px;
            padding: 5px 0;
        }
        .workload-avatar {
            width: 28px; height: 28px;
            border-radius: 50%;
            display: flex; align-items: center; justify-content: center;
            font-size: 0.7rem;
            font-weight: 700;
            color: #fff;
            flex-shrink: 0;
        }
        .av1 { background: #1e3a8a; }
        .av2 { background: #d97706; }
        .av3 { background: #0f766e; }
        .workload-name { font-size: 0.82rem; color: #1e293b; font-weight: 500; width: 105px; flex-shrink: 0; }
        .workload-bar-wrap { flex: 1; height: 8px; background: #f1f5f9; border-radius: 999px; overflow: hidden; }
        .workload-bar { height: 100%; border-radius: 999px; background: #3b82f6; }
        .workload-num { font-size: 0.82rem; font-weight: 700; color: #0f172a; min-width: 18px; text-align: right; }

        @media (max-width: 768px) {
            .kpi-row { grid-template-columns: repeat(2, 1fr); }
            .legal-main-grid { grid-template-columns: 1fr; }
        }
    </style>
</asp:Content>

<asp:Content ID="Content2" ContentPlaceHolderID="MainContent" runat="server">
<div class="legal-container">

    
    <div class="legal-topbar">
        <div class="legal-topbar-left">
            <h1>Área Legal</h1>
            <p>Resumen general de la firma</p>
        </div>
        <div class="legal-topbar-right">
            <select id="selPeriodo" class="select-filter" data-rfd-skip="true">
                <option value="semana">Esta semana</option>
                <option value="mes">Este mes</option>
                <option value="anio">Este año</option>
            </select>
            <div class="legal-dropdown-wrap">
                <span role="button" tabindex="0" id="btnLegalBell" class="legal-bell-btn" title="Notificaciones" onclick="toggleLegalPopover('popLegalNotif', event)">
                    <svg width="18" height="18" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round">
                        <path d="M18 8A6 6 0 0 0 6 8c0 7-3 9-3 9h18s-3-2-3-9"></path>
                        <path d="M13.73 21a2 2 0 0 1-3.46 0"></path>
                    </svg>
                    <span class="legal-bell-dot" style="<%= (KpiUrgentes + KpiVencidas) > 0 ? "" : "display:none;" %>"></span>
                </span>
                <div id="popLegalNotif" class="legal-popover">
                    <div class="legal-popover-head">
                        <div>
                            <div class="legal-popover-title">Alertas del Área Legal</div>
                            <div class="legal-popover-sub" style="color:#64748b;">Resumen actual del estudio</div>
                        </div>
                    </div>
                    <div class="legal-popover-list">
                        <div class="legal-notif-item" onclick="window.location.href='Asuntos.aspx'">
                            <span class="legal-notif-dot" style="background:#ef4444;"></span>
                            <div><strong><%= KpiUrgentes %> asunto(s) urgentes</strong><br /><span style="color:#64748b;font-size:11.5px;">Prioridad alta en seguimiento</span></div>
                        </div>
                        <div class="legal-notif-item" onclick="window.location.href='Asuntos.aspx'">
                            <span class="legal-notif-dot" style="background:#f59e0b;"></span>
                            <div><strong><%= KpiVencidas %> vencida(s) · <%= KpiPendientes %> pendientes</strong><br /><span style="color:#64748b;font-size:11.5px;">Revisar fechas límite</span></div>
                        </div>
                    </div>
                </div>
            </div>

            <div class="legal-dropdown-wrap">
                <div role="button" tabindex="0" id="btnLegalProfile" class="legal-profile-chip" onclick="toggleLegalPopover('popLegalProfile', event)">
                    <span id="lblProfileAvatar" class="legal-profile-avatar">BJ</span>
                    <div class="legal-profile-info">
                        <span id="lblProfileName" class="legal-profile-name">Abg</span>
                        <span id="lblProfileRole" class="legal-profile-role">Asistente Legal</span>
                    </div>
                    <span class="legal-profile-caret">▾</span>
                </div>
                <div id="popLegalProfile" class="legal-popover">
                    <div class="legal-popover-head">
                        <span id="lblPopoverAvatar" class="legal-profile-avatar" style="width:40px;height:40px;min-width:40px;min-height:40px;font-size:.82rem;">BJ</span>
                        <div>
                            <div id="lblPopoverName" class="legal-popover-title">Abg</div>
                            <div class="legal-popover-sub">● En línea · <span id="lblPopoverRole">Asistente Legal</span></div>
                        </div>
                    </div>
                    <div class="legal-popover-list">
                        <div class="legal-menu-item" onclick="abrirModalPerfilLegal()">
                            <svg width="16" height="16" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.9" stroke-linecap="round" stroke-linejoin="round"><path d="M12 20h9"/><path d="M16.5 3.5a2.121 2.121 0 0 1 3 3L7 19l-4 1 1-4L16.5 3.5z"/></svg>
                            <span>Editar perfil visible</span>
                        </div>
                        <div class="legal-menu-item" onclick="window.location.href='Configuracion.aspx'">
                            <svg width="16" height="16" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.9" stroke-linecap="round" stroke-linejoin="round"><path d="M17 21v-2a4 4 0 0 0-4-4H5a4 4 0 0 0-4 4v2"/><circle cx="9" cy="7" r="4"/><path d="M23 21v-2a4 4 0 0 0-3-3.87"/><path d="M16 3.13a4 4 0 0 1 0 7.75"/></svg>
                            <span>Gestionar responsables</span>
                        </div>
                        <div class="legal-menu-item" onclick="window.location.href='Asuntos.aspx'">
                            <svg width="16" height="16" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.9" stroke-linecap="round" stroke-linejoin="round"><path d="M22 19a2 2 0 0 1-2 2H4a2 2 0 0 1-2-2V5a2 2 0 0 1 2-2h5l2 3h9a2 2 0 0 1 2 2z"/></svg>
                            <span>Ver todos los asuntos</span>
                        </div>
                        <div class="legal-menu-sep"></div>
                        <div class="legal-menu-item" onclick="exportarResumenCsv()">
                            <svg width="16" height="16" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.9" stroke-linecap="round" stroke-linejoin="round"><path d="M21 15v4a2 2 0 0 1-2 2H5a2 2 0 0 1-2-2v-4"/><polyline points="7 10 12 15 17 10"/><line x1="12" y1="15" x2="12" y2="3"/></svg>
                            <span>Exportar resumen (CSV)</span>
                        </div>
                        <div class="legal-menu-item" onclick="cerrarPopoversLegal();window.print();">
                            <svg width="16" height="16" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.9" stroke-linecap="round" stroke-linejoin="round"><polyline points="6 9 6 2 18 2 18 9"/><path d="M6 18H4a2 2 0 0 1-2-2v-5a2 2 0 0 1 2-2h16a2 2 0 0 1 2 2v5a2 2 0 0 1-2 2h-2"/><rect x="6" y="14" width="12" height="8"/></svg>
                            <span>Imprimir resumen</span>
                        </div>
                        <div class="legal-menu-item" onclick="window.location.reload()">
                            <svg width="16" height="16" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.9" stroke-linecap="round" stroke-linejoin="round"><polyline points="23 4 23 10 17 10"/><polyline points="1 20 1 14 7 14"/><path d="M3.51 9a9 9 0 0 1 14.85-3.36L23 10M1 14l4.64 4.36A9 9 0 0 0 20.49 15"/></svg>
                            <span>Actualizar tablero</span>
                        </div>
                    </div>
                </div>
            </div>
        </div>
    </div>

    <!-- 4 KPI CARDS  -->
    <div class="kpi-row">
        <div class="kpi-card kpi-card--green">
            <div>
                <div class="kpi-label">Asuntos activos</div>
                <div class="kpi-value"><asp:Literal ID="ltTotalAsuntos" runat="server">0</asp:Literal></div>
                <div class="kpi-sub success">↑ +<%= KpiActivosMes %> este mes</div>
            </div>
            <span class="kpi-icon green" aria-hidden="true">
                <svg viewBox="0 0 24 24"><rect x="2" y="7" width="20" height="14" rx="2" ry="2"/><path d="M16 21V5a2 2 0 0 0-2-2h-4a2 2 0 0 0-2 2v16"/></svg>
            </span>
        </div>
        <div class="kpi-card kpi-card--amber">
            <div>
                <div class="kpi-label">Pendientes</div>
                <div class="kpi-value"><%= KpiPendientes %></div>
                <div class="kpi-sub danger">↑ <%= KpiUrgentes %> urgentes</div>
            </div>
            <span class="kpi-icon amber" aria-hidden="true">
                <svg viewBox="0 0 24 24"><circle cx="12" cy="12" r="10"/><polyline points="12 6 12 12 16 14"/></svg>
            </span>
        </div>
        <div class="kpi-card kpi-card--red">
            <div>
                <div class="kpi-label">Vencidas</div>
                <div class="kpi-value danger"><%= KpiVencidas %></div>
                <div class="kpi-sub danger">⊘ Requieren atención</div>
            </div>
            <span class="kpi-icon red" aria-hidden="true">
                <svg viewBox="0 0 24 24"><path d="M10.29 3.86L1.82 18a2 2 0 0 0 1.71 3h16.94a2 2 0 0 0 1.71-3L13.71 3.86a2 2 0 0 0-3.42 0z"/><line x1="12" y1="9" x2="12" y2="13"/><line x1="12" y1="17" x2="12.01" y2="17"/></svg>
            </span>
        </div>
        <div class="kpi-card kpi-card--blue">
            <div>
                <div class="kpi-label">En revisión</div>
                <div class="kpi-value"><%= KpiEnRevision %></div>
                <div class="kpi-sub">○ Contratos y escritos</div>
            </div>
            <span class="kpi-icon blue" aria-hidden="true">
                <svg viewBox="0 0 24 24"><path d="M14 2H6a2 2 0 0 0-2 2v16a2 2 0 0 0 2 2h12a2 2 0 0 0 2-2V8z"/><polyline points="14 2 14 8 20 8"/><line x1="16" y1="13" x2="8" y2="13"/><line x1="16" y1="17" x2="8" y2="17"/></svg>
            </span>
        </div>
    </div>

    <!-- FILA PRINCIPAL  -->
    <div class="legal-main-grid">

        <!-- PENDIENTES DE ESTA SEMANA -->
        <div class="panel-card panel-card-pending">
            <div class="panel-card-header">
                <h2>Pendientes de esta semana</h2>
                <a href="Tareas.aspx" class="btn-ver-todos">Ver todos</a>
            </div>
            <div class="panel-card-body">
                <table class="pending-table">
                    <thead>
                        <tr>
                            <th>Fecha</th>
                            <th>Asunto</th>
                            <th>Cliente</th>
                            <th>Estado</th>
                        </tr>
                    </thead>
                    <tbody>
                        <asp:Literal ID="ltFilasPendientes" runat="server"></asp:Literal>
                    </tbody>
                </table>
            </div>
            <div class="panel-card-footer">
                <span>Haz clic en cualquier expediente para abrir su ficha completa</span>
                <a href="Asuntos.aspx">Ver catálogo completo →</a>
            </div>
        </div>

        <div class="legal-right-stack">

            <!-- ASUNTOS POR PAÍS -->
            <div class="panel-card" style="cursor: pointer;" onclick="window.location.href='Paises.aspx'" title="Ver gestión completa por país">
                <div class="panel-card-header" style="display:flex; justify-content:space-between; align-items:center;">
                    <h2>Asuntos por país</h2>
                    <span style="font-size: 0.75rem; color: #2563eb; font-weight: 600;">Ver matriz →</span>
                </div>
                <div class="panel-card-body">
                    <div class="country-panel-flex">
                        <div class="chart-donut-wrap">
                            <canvas id="chartPaises"></canvas>
                            <div class="chart-donut-center">
                                <div class="num"><%= TotalExpedientes %></div>
                                <div class="lbl">asuntos</div>
                            </div>
                        </div>
                        <div class="country-legend">
                            <%= HtmlPaisesLeyenda %>
                        </div>
                    </div>
                </div>
            </div>

            <!-- CARGA DE TRABAJO POR ABOGADA -->
            <div class="panel-card">
                <div class="panel-card-header">
                    <h2>Carga de trabajo por abogada</h2>
                </div>
                <div class="panel-card-body">
                    <%= HtmlCargaAbogadas %>
                </div>
            </div>

        </div>

    </div>

</div>

<script>
    (function () {
        var ctx = document.getElementById('chartPaises').getContext('2d');
        new Chart(ctx, {
            type: 'doughnut',
            data: {
                labels: <%= JsonPaisesLabels %>,
                datasets: [{
                    data: <%= JsonPaisesData %>,
                    backgroundColor: <%= JsonPaisesColors %>,
                    borderWidth: 2,
                    borderColor: '#fff'
                }]
            },
            options: {
                cutout: '70%',
                plugins: { legend: { display: false } },
                animation: { animateRotate: true }
               
            }
        });

        var pendingRows = document.querySelectorAll('.pending-table tbody tr');
        for (var i = 0; i < pendingRows.length; i++) {
            pendingRows[i].addEventListener('click', function (e) {
                var row = this.closest ? this.closest('tr') : this;
                var id = (row ? row.getAttribute('data-id') : null) || this.getAttribute('data-id') || 'A-008';
                window.location.href = 'FichaAsunto.aspx?id=' + encodeURIComponent(id);
            });
        }
    })();

    function cerrarPopoversLegal() {
        var pops = document.querySelectorAll('.legal-popover');
        for (var i = 0; i < pops.length; i++) pops[i].classList.remove('open');
        var chip = document.getElementById('btnLegalProfile');
        if (chip) chip.classList.remove('is-open');
    }

    function toggleLegalPopover(id, ev) {
        if (ev) ev.stopPropagation();
        var el = document.getElementById(id);
        var wasOpen = el && el.classList.contains('open');
        cerrarPopoversLegal();
        if (el && !wasOpen) {
            el.classList.add('open');
            if (id === 'popLegalProfile') {
                var chip = document.getElementById('btnLegalProfile');
                if (chip) chip.classList.add('is-open');
            }
        }
    }

    document.addEventListener('click', function () { cerrarPopoversLegal(); });

    function aplicarPerfilGuardado() {
        try {
            var raw = localStorage.getItem('legal_dash_profile');
            if (!raw) return;
            var p = JSON.parse(raw);
            if (p.nombre) {
                document.getElementById('lblProfileName').textContent = p.nombre;
                document.getElementById('lblPopoverName').textContent = p.nombre;
            }
            if (p.rol) {
                document.getElementById('lblProfileRole').textContent = p.rol;
                document.getElementById('lblPopoverRole').textContent = p.rol;
            }
            var iniVal = p.iniciales || 'BJ';
            var av1 = document.getElementById('lblProfileAvatar');
            var av2 = document.getElementById('lblPopoverAvatar');
            if (p.foto) {
                av1.style.backgroundImage = 'url(' + p.foto + ')';
                av1.style.backgroundSize = 'cover';
                av1.style.backgroundPosition = 'center';
                av1.textContent = '';
                av2.style.backgroundImage = 'url(' + p.foto + ')';
                av2.style.backgroundSize = 'cover';
                av2.style.backgroundPosition = 'center';
                av2.textContent = '';
            } else {
                av1.style.backgroundImage = '';
                av1.textContent = iniVal;
                av2.style.backgroundImage = '';
                av2.textContent = iniVal;
            }
        } catch (e) { }
    }
    aplicarPerfilGuardado();

    var tempPerfilFoto = '';
    var tempPerfilRol = 'Asistente Legal';

    function calcularInicialesNombre(nombre) {
        var partes = (nombre || '').trim().split(/\s+/).filter(function (p) {
            var l = p.replace(/\./g, '').toLowerCase();
            return l && l !== 'dra' && l !== 'dr' && l !== 'abg' && l !== 'ab' && l !== 'lic';
        });
        if (partes.length >= 2) return (partes[0][0] + partes[1][0]).toUpperCase();
        if (partes.length === 1) return partes[0].substring(0, 2).toUpperCase();
        return 'AB';
    }

    function actualizarPreviewFotoPerfil() {
        var prev = document.getElementById('imgPerfilPreview');
        var nom = (document.getElementById('txtPerfilNombre').value || '').trim() || 'Abg';
        var ini = calcularInicialesNombre(nom);
        if (tempPerfilFoto) {
            prev.style.backgroundImage = 'url(' + tempPerfilFoto + ')';
            prev.style.backgroundSize = 'cover';
            prev.style.backgroundPosition = 'center';
            prev.textContent = '';
        } else {
            prev.style.backgroundImage = '';
            prev.textContent = ini;
        }
    }

    function toggleCargoDropdown(ev) {
        if (ev) ev.stopPropagation();
        var wrap = document.getElementById('cselectPerfilRol');
        if (wrap) wrap.classList.toggle('open');
    }

    function seleccionarCargoPerfil(val, ev) {
        if (ev) ev.stopPropagation();
        tempPerfilRol = val;
        document.getElementById('lblPerfilRolSel').textContent = val;
        var opts = document.querySelectorAll('#cselectPerfilRol .legal-cselect-opt');
        for (var i = 0; i < opts.length; i++) {
            opts[i].classList.toggle('active', opts[i].getAttribute('data-val') === val);
        }
        document.getElementById('cselectPerfilRol').classList.remove('open');
    }

    function leerFotoPerfil(input) {
        if (!input || !input.files || !input.files[0]) return;
        var reader = new FileReader();
        reader.onload = function (ev) {
            var img = new Image();
            img.onload = function () {
                var size = 128;
                var canvas = document.createElement('canvas');
                canvas.width = size;
                canvas.height = size;
                var ctx = canvas.getContext('2d');
                var minSide = Math.min(img.width, img.height);
                var sx = (img.width - minSide) / 2;
                var sy = (img.height - minSide) / 2;
                ctx.drawImage(img, sx, sy, minSide, minSide, 0, 0, size, size);
                tempPerfilFoto = canvas.toDataURL('image/jpeg', 0.85);
                actualizarPreviewFotoPerfil();
            };
            img.src = ev.target.result;
        };
        reader.readAsDataURL(input.files[0]);
    }

    function quitarFotoPerfil() {
        tempPerfilFoto = '';
        var fInput = document.getElementById('filePerfilFoto');
        if (fInput) fInput.value = '';
        actualizarPreviewFotoPerfil();
    }

    function abrirModalPerfilLegal() {
        cerrarPopoversLegal();
        document.getElementById('txtPerfilNombre').value = document.getElementById('lblProfileName').textContent || 'Abg';
        document.getElementById('txtPerfilRol').value = document.getElementById('lblProfileRole').textContent || 'Asistente Legal';

        tempPerfilFoto = '';
        try {
            var raw = localStorage.getItem('legal_dash_profile');
            if (raw) {
                var p = JSON.parse(raw);
                if (p.foto) tempPerfilFoto = p.foto;
            }
        } catch (e) { }
        actualizarPreviewFotoPerfil();
        document.getElementById('modalPerfilLegal').classList.add('open');
    }

    function cerrarModalPerfilLegal() {
        document.getElementById('modalPerfilLegal').classList.remove('open');
    }

    function guardarPerfilLegal() {
        var nombre = (document.getElementById('txtPerfilNombre').value || '').trim() || 'Abg';
        var rol = (document.getElementById('txtPerfilRol').value || '').trim() || 'Asistente Legal';
        var ini = calcularInicialesNombre(nombre);
        try {
            localStorage.setItem('legal_dash_profile', JSON.stringify({
                nombre: nombre,
                rol: rol,
                iniciales: ini,
                foto: tempPerfilFoto || ''
            }));
        } catch (e) { }
        aplicarPerfilGuardado();
        cerrarModalPerfilLegal();
    }

    function exportarResumenCsv() {
        cerrarPopoversLegal();
        var filas = [['Fecha', 'Asunto / Materia', 'Cliente', 'Estado']];
        var trs = document.querySelectorAll('.pending-table tbody tr');
        for (var i = 0; i < trs.length; i++) {
            var tds = trs[i].querySelectorAll('td');
            if (tds.length >= 4) {
                var f = tds[0].textContent.replace(/\s+/g, ' ').trim();
                var a = tds[1].textContent.replace(/\s+/g, ' ').trim();
                var c = tds[2].textContent.replace(/\s+/g, ' ').trim();
                var s = tds[3].textContent.replace(/\s+/g, ' ').trim();
                filas.push([f, a, c, s]);
            }
        }
        var csv = filas.map(function (r) {
            return r.map(function (v) { return '"' + String(v).replace(/"/g, '""') + '"'; }).join(',');
        }).join('\r\n');
        var blob = new Blob(['\uFEFF' + csv], { type: 'text/csv;charset=utf-8;' });
        var url = URL.createObjectURL(blob);
        var aTag = document.createElement('a');
        aTag.href = url;
        aTag.download = 'resumen-area-legal.csv';
        document.body.appendChild(aTag);
        aTag.click();
        document.body.removeChild(aTag);
        URL.revokeObjectURL(url);
    }
</script>

<div id="modalPerfilLegal" class="legal-profile-modal-bg" onclick="if(event.target===this){cerrarModalPerfilLegal();}else{var cs=document.getElementById('cselectPerfilRol');if(cs&&!cs.contains(event.target))cs.classList.remove('open');}">
    <div class="legal-profile-modal">
        <h3>Configurar perfil del tablero</h3>
        <div style="display:flex;align-items:center;gap:14px;margin-bottom:12px;padding:10px 12px;background:#f8fafc;border:1px solid #e2e8f0;border-radius:12px;">
            <span id="imgPerfilPreview" class="legal-profile-avatar" style="width:46px;height:46px;font-size:.95rem;flex-shrink:0;">BJ</span>
            <div style="display:flex;flex-wrap:wrap;gap:6px;">
                <input type="file" id="filePerfilFoto" accept="image/*" style="display:none;" onchange="leerFotoPerfil(this)" />
                <span role="button" tabindex="0" class="legal-pm-btn legal-pm-btn--cancel" style="padding:6px 11px;font-size:12px;" onclick="document.getElementById('filePerfilFoto').click()">Subir foto</span>
                <span role="button" tabindex="0" class="legal-pm-btn legal-pm-btn--cancel" style="padding:6px 11px;font-size:12px;" onclick="quitarFotoPerfil()">Quitar</span>
            </div>
        </div>
        <label for="txtPerfilNombre">Nombre visible</label>
        <input type="text" id="txtPerfilNombre" placeholder="Ej. Dra. Ana Lucía" oninput="actualizarPreviewFotoPerfil()" />
        <label for="txtPerfilRol">Cargo / Rol</label>
        <input type="text" id="txtPerfilRol" autocomplete="off" placeholder="Ej. Asistente Legal" />
        <div class="legal-pm-actions">
            <span role="button" tabindex="0" class="legal-pm-btn legal-pm-btn--cancel" onclick="cerrarModalPerfilLegal()">Cancelar</span>
            <span role="button" tabindex="0" class="legal-pm-btn legal-pm-btn--save" onclick="guardarPerfilLegal()">Guardar</span>
        </div>
    </div>
</div>
</asp:Content>
