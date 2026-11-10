<%@ Page Title="Tareas y Pendientes - Área Legal" Language="C#" MasterPageFile="~/Site1.Master" AutoEventWireup="true" %>
<script runat="server">
    protected override void OnPreInit(EventArgs e)
    {
        Session["modulo"] = "LEGAL";
        base.OnPreInit(e);
    }
</script>

<asp:Content ID="Content1" ContentPlaceHolderID="head" runat="server">
    <style>
        .tareas-wrap, .tareas-wrap * {
            box-sizing: border-box;
        }

        .tareas-wrap {
            padding: 24px 28px 40px;
            max-width: 1360px;
            margin: 0 auto;
            font-family: -apple-system, BlinkMacSystemFont, "Segoe UI", Roboto, Helvetica, Arial, sans-serif;
            color: #1e293b;
        }

        .tareas-wrap .rfdSelect,
        .tareas-wrap .rfdSelect_Silk,
        .tareas-wrap span.rfdSelect,
        .tareas-wrap select.clean-select {
            width: auto !important;
            min-width: 180px !important;
            max-width: 280px !important;
            display: inline-flex !important;
            flex: 0 0 auto !important;
            margin: 0 !important;
        }

        /* ===== CABECERA ===== */
        .tareas-topbar {
            display: flex !important;
            justify-content: space-between !important;
            align-items: center !important;
            margin-bottom: 20px;
            flex-wrap: wrap;
            gap: 14px;
        }
        .tareas-topbar-left h1 {
            font-size: 1.5rem;
            font-weight: 800;
            color: #0b2341;
            margin: 0 0 4px 0;
            letter-spacing: -0.015em;
        }
        .tareas-topbar-left p {
            font-size: 0.84rem;
            color: #64748b;
            margin: 0;
        }
        .tareas-topbar-right {
            display: flex;
            align-items: center;
            gap: 10px;
            flex-wrap: wrap;
        }

        .btn-primary-clean {
            background: #2563eb !important;
            background-image: none !important;
            color: #ffffff !important;
            border: 1px solid #2563eb !important;
            border-radius: 8px !important;
            padding: 8px 16px !important;
            font-size: 0.82rem !important;
            font-weight: 600 !important;
            cursor: pointer !important;
            display: inline-flex !important;
            align-items: center !important;
            gap: 7px !important;
            text-decoration: none !important;
            box-shadow: 0 1px 2px rgba(37, 99, 235, 0.15) !important;
            transition: background 0.15s !important;
            line-height: 1.4 !important;
        }
        .btn-primary-clean:hover {
            background: #1d4ed8 !important;
            border-color: #1d4ed8 !important;
        }

        .btn-outline-clean {
            background: #ffffff !important;
            background-image: none !important;
            color: #334155 !important;
            border: 1px solid #cbd5e1 !important;
            border-radius: 8px !important;
            padding: 8px 14px !important;
            font-size: 0.82rem !important;
            font-weight: 600 !important;
            cursor: pointer !important;
            display: inline-flex !important;
            align-items: center !important;
            gap: 7px !important;
            text-decoration: none !important;
            box-shadow: none !important;
            transition: all 0.15s !important;
            line-height: 1.4 !important;
        }
        .btn-outline-clean:hover {
            background: #f8fafc !important;
            border-color: #94a3b8 !important;
            color: #0f172a !important;
        }

        /* ===== BARRA DE VISTAS Y RESUMEN ===== */
        .view-switch-panel {
            display: flex;
            justify-content: space-between;
            align-items: center;
            background: #ffffff;
            border: 1px solid #e2e8f0;
            border-radius: 12px;
            padding: 8px 14px;
            margin-bottom: 18px;
            box-shadow: 0 1px 3px rgba(15, 23, 42, 0.03);
            flex-wrap: wrap;
            gap: 12px;
        }
        .view-pills {
            display: inline-flex;
            background: #f1f5f9;
            border-radius: 9px;
            padding: 4px;
            gap: 4px;
        }
        .view-pill {
            display: inline-flex !important;
            align-items: center !important;
            gap: 7px !important;
            padding: 7px 15px !important;
            border-radius: 7px !important;
            font-size: 0.82rem !important;
            font-weight: 600 !important;
            color: #475569 !important;
            text-decoration: none !important;
            cursor: pointer !important;
            transition: all 0.15s !important;
            background: transparent !important;
            border: none !important;
        }
        .view-pill:hover {
            color: #0f172a !important;
        }
        .view-pill.active {
            background: #2563eb !important;
            color: #ffffff !important;
            box-shadow: 0 1px 3px rgba(37, 99, 235, 0.25) !important;
        }
        .view-pill .pill-badge {
            background: rgba(255, 255, 255, 0.22);
            font-size: 0.72rem;
            font-weight: 700;
            padding: 1px 7px;
            border-radius: 999px;
        }
        .view-pill:not(.active) .pill-badge {
            background: #e2e8f0;
            color: #334155;
        }

        .quick-stats {
            display: flex;
            align-items: center;
            gap: 18px;
            font-size: 0.8rem;
            color: #64748b;
            padding-right: 4px;
        }
        .quick-stat-item {
            display: flex;
            align-items: center;
            gap: 6px;
        }
        .quick-stat-num {
            font-weight: 700;
            color: #0f172a;
        }
        .quick-stat-dot {
            width: 8px;
            height: 8px;
            border-radius: 50%;
        }

        .view-container { display: none; }
        .view-container.active { display: block; }

       
        .tasks-grid {
            display: flex;
            flex-direction: column;
            gap: 10px;
        }
        .task-card {
            background: #ffffff;
            border: 1px solid #e5e7eb;
            border-radius: 12px;
            padding: 16px 20px;
            box-shadow: 0 1px 2px rgba(15, 23, 42, 0.03);
            transition: all 0.15s;
            display: grid;
            grid-template-columns: 24px 1fr 175px 140px 130px 115px;
            align-items: center;
            gap: 16px;
        }
        .task-card:hover {
            border-color: #cbd5e1;
            box-shadow: 0 4px 10px rgba(15, 23, 42, 0.05);
        }
        .task-card.is-urgent { border-left: 3.5px solid #ef4444; }
        .task-card.is-blocked { border-left: 3.5px solid #f59e0b; }
        .task-card.is-completed {
            border-left: 3.5px solid #10b981;
            background: #fafafa;
        }

        .task-chk {
            width: 17px;
            height: 17px;
            border-radius: 4px;
            cursor: pointer;
            accent-color: #2563eb;
            margin: 0;
        }

        .task-info-col {
            display: flex;
            flex-direction: column;
            gap: 5px;
            min-width: 0;
        }
        .task-title-row {
            display: flex;
            align-items: center;
            gap: 8px;
            flex-wrap: wrap;
        }
        .task-title {
            font-size: 0.9rem;
            font-weight: 700;
            color: #0f172a;
            margin: 0;
            line-height: 1.3;
        }
        .task-card.is-completed .task-title {
            text-decoration: line-through;
            color: #64748b;
        }
        .task-asunto-tag {
            font-size: 0.72rem;
            font-weight: 600;
            color: #2563eb;
            background: #eff6ff;
            border: 1px solid #dbeafe;
            padding: 2px 8px;
            border-radius: 5px;
            text-decoration: none;
        }
        .task-asunto-tag:hover { background: #dbeafe; }

        /* Banner de Dependencia con icono SVG limpio */
        .task-dependency-banner {
            display: inline-flex;
            align-items: center;
            gap: 7px;
            background: #fffbeb;
            border: 1px solid #fde68a;
            color: #92400e;
            padding: 5px 10px;
            border-radius: 6px;
            font-size: 0.75rem;
            font-weight: 500;
            margin-top: 2px;
            width: fit-content;
        }
        .task-dependency-banner svg {
            flex-shrink: 0;
            color: #d97706;
        }
        .task-dependency-banner strong {
            font-weight: 700;
            color: #78350f;
        }

        .task-next-action {
            display: flex;
            align-items: center;
            gap: 5px;
            font-size: 0.76rem;
            color: #64748b;
        }
        .task-next-action strong {
            color: #334155;
            font-weight: 600;
        }

        /* Equipo */
        .task-team-col {
            display: flex;
            align-items: center;
            gap: 8px;
        }
        .avatar-circle {
            width: 26px;
            height: 26px;
            border-radius: 50%;
            display: flex;
            align-items: center;
            justify-content: center;
            font-size: 0.68rem;
            font-weight: 700;
            color: #ffffff;
            box-shadow: 0 0 0 2px #ffffff;
        }
        .avatar-stack {
            display: flex;
            align-items: center;
        }
        .avatar-stack .avatar-circle:not(:first-child) {
            margin-left: -7px;
        }
        .team-meta {
            display: flex;
            flex-direction: column;
            line-height: 1.2;
            font-size: 0.76rem;
        }
        .team-primary { font-weight: 600; color: #0f172a; }
        .team-colabs { color: #64748b; font-size: 0.7rem; }

        /* Progreso */
        .task-progress-col {
            display: flex;
            flex-direction: column;
            gap: 5px;
        }
        .progress-bar-wrap {
            width: 100%;
            height: 6px;
            background: #f1f5f9;
            border-radius: 999px;
            overflow: hidden;
        }
        .progress-bar-fill {
            height: 100%;
            border-radius: 999px;
            background: #2563eb;
        }
        .progress-meta {
            display: flex;
            justify-content: space-between;
            font-size: 0.72rem;
            font-weight: 600;
            color: #64748b;
        }

        /* Vencimiento & Prioridad */
        .task-due-col {
            display: flex;
            flex-direction: column;
            gap: 4px;
            text-align: right;
            font-size: 0.78rem;
        }
        .due-date { font-weight: 700; color: #0f172a; }
        .due-urgent { color: #dc2626; }
        .priority-badge {
            display: inline-block;
            font-size: 0.7rem;
            font-weight: 600;
            padding: 2px 8px;
            border-radius: 5px;
            align-self: flex-end;
        }
        .prio-alta { background: #fee2e2; color: #b91c1c; }
        .prio-media { background: #fef3c7; color: #b45309; }
        .prio-baja { background: #f1f5f9; color: #475569; }

        /* Acciones rápidas de tarjeta */
        .task-actions-col {
            display: flex;
            align-items: center;
            justify-content: flex-end;
            gap: 6px;
        }
        .icon-action-link {
            height: 30px !important;
            min-width: 30px !important;
            padding: 0 7px !important;
            border-radius: 7px !important;
            border: 1px solid #e2e8f0 !important;
            background: #ffffff !important;
            color: #475569 !important;
            display: inline-flex !important;
            align-items: center !important;
            justify-content: center !important;
            gap: 4px !important;
            cursor: pointer !important;
            font-size: 0.75rem !important;
            font-weight: 600 !important;
            text-decoration: none !important;
            transition: all 0.15s !important;
            box-shadow: none !important;
        }
        .icon-action-link:hover {
            background: #f8fafc !important;
            color: #2563eb !important;
            border-color: #cbd5e1 !important;
        }

        /* ===== PLANTILLAS DE TRÁMITES ===== */
        .template-panel {
            background: #ffffff;
            border: 1px solid #e2e8f0;
            border-radius: 12px;
            padding: 22px 24px;
            box-shadow: 0 1px 3px rgba(15, 23, 42, 0.03);
        }
        .template-header {
            display: flex;
            justify-content: space-between;
            align-items: center;
            margin-bottom: 18px;
            padding-bottom: 14px;
            border-bottom: 1px solid #f1f5f9;
            flex-wrap: wrap;
            gap: 12px;
        }
        .template-header h2 {
            font-size: 1.1rem;
            font-weight: 800;
            color: #0f172a;
            margin: 0 0 3px 0;
        }
        .template-selector-wrap {
            display: flex;
            align-items: center;
            gap: 12px;
            margin-bottom: 18px;
            flex-wrap: wrap;
        }
        .clean-select {
            background: #ffffff !important;
            border: 1px solid #d1d5db !important;
            border-radius: 8px !important;
            padding: 7px 12px !important;
            font-size: 0.82rem !important;
            color: #374151 !important;
            font-weight: 500 !important;
            outline: none !important;
            height: 36px !important;
        }
        .steps-timeline {
            display: flex;
            flex-direction: column;
            gap: 8px;
        }
        .step-item {
            display: flex;
            align-items: center;
            justify-content: space-between;
            padding: 12px 16px;
            background: #f8fafc;
            border: 1px solid #e2e8f0;
            border-radius: 9px;
            font-size: 0.84rem;
        }
        .step-item-left {
            display: flex;
            align-items: center;
            gap: 12px;
        }
        .step-num {
            width: 24px;
            height: 24px;
            border-radius: 50%;
            background: #2563eb;
            color: #fff;
            display: flex;
            align-items: center;
            justify-content: center;
            font-size: 0.73rem;
            font-weight: 700;
            flex-shrink: 0;
        }

        
        .legal-modal-backdrop {
            display: none;
            position: fixed !important;
            top: 0 !important;
            left: 0 !important;
            right: 0 !important;
            bottom: 0 !important;
            width: 100vw !important;
            height: 100vh !important;
            background-color: rgba(15, 23, 42, 0.78) !important;
            backdrop-filter: blur(5px) !important;
            -webkit-backdrop-filter: blur(5px) !important;
            z-index: 2147483640 !important;
            align-items: center !important;
            justify-content: center !important;
            padding: 20px !important;
        }
        .legal-modal-backdrop.is-active {
            display: flex !important;
        }
        .legal-modal-dialog {
            background: #ffffff !important;
            background-color: #ffffff !important;
            opacity: 1 !important;
            border-radius: 14px !important;
            width: 100% !important;
            max-width: 580px !important;
            max-height: 90vh !important;
            overflow-y: auto !important;
            box-shadow: 0 25px 50px -12px rgba(0, 0, 0, 0.45) !important;
            border: 1px solid #e2e8f0 !important;
            font-family: -apple-system, BlinkMacSystemFont, "Segoe UI", Roboto, sans-serif !important;
        }
        .legal-modal-head {
            padding: 18px 24px !important;
            background: #f8fafc !important;
            border-bottom: 1px solid #e2e8f0 !important;
            display: flex !important;
            justify-content: space-between !important;
            align-items: center !important;
        }
        .legal-modal-head h3 {
            margin: 0 !important;
            font-size: 1.05rem !important;
            font-weight: 800 !important;
            color: #0f172a !important;
        }
        .legal-modal-close {
            width: 30px !important;
            height: 30px !important;
            border-radius: 7px !important;
            border: 1px solid #cbd5e1 !important;
            background: #ffffff !important;
            color: #475569 !important;
            display: inline-flex !important;
            align-items: center !important;
            justify-content: center !important;
            cursor: pointer !important;
            text-decoration: none !important;
            font-size: 0.95rem !important;
            font-weight: 700 !important;
        }
        .legal-modal-body {
            padding: 20px 24px !important;
            background: #ffffff !important;
            display: flex !important;
            flex-direction: column !important;
            gap: 14px !important;
        }
        .legal-form-row {
            display: grid !important;
            grid-template-columns: 1fr 1fr !important;
            gap: 14px !important;
            width: 100% !important;
        }
        .legal-field {
            display: flex !important;
            flex-direction: column !important;
            gap: 5px !important;
            width: 100% !important;
        }
        .legal-field label {
            font-size: 0.76rem !important;
            font-weight: 700 !important;
            color: #334155 !important;
            text-transform: uppercase !important;
            letter-spacing: 0.02em !important;
            margin: 0 !important;
        }
        .legal-field input,
        .legal-field select,
        .legal-field textarea {
            width: 100% !important;
            max-width: 100% !important;
            box-sizing: border-box !important;
            padding: 9px 12px !important;
            border: 1px solid #cbd5e1 !important;
            border-radius: 8px !important;
            font-size: 0.84rem !important;
            color: #0f172a !important;
            background: #ffffff !important;
            outline: none !important;
            margin: 0 !important;
        }
        .legal-modal-foot {
            padding: 14px 24px !important;
            background: #f8fafc !important;
            border-top: 1px solid #e2e8f0 !important;
            display: flex !important;
            justify-content: flex-end !important;
            gap: 10px !important;
        }

        @media (max-width: 980px) {
            .task-card {
                grid-template-columns: 24px 1fr;
                gap: 10px;
            }
            .task-team-col, .task-progress-col, .task-due-col, .task-actions-col {
                grid-column: 2;
                justify-content: flex-start;
                text-align: left;
            }
            .priority-badge { align-self: flex-start; }
        }
    </style>
</asp:Content>

<asp:Content ID="Content2" ContentPlaceHolderID="MainContent" runat="server">
<div class="tareas-wrap">

    <div class="tareas-topbar">
        <div class="tareas-topbar-left">
            <h1>Tareas y Pendientes</h1>
            <p>Control de plazos, asignaciones, dependencias operativas y flujos por trámite</p>
        </div>
        <div class="tareas-topbar-right">
            <a href="javascript:void(0)" class="btn-outline-clean" onclick="abrirModalReasignar()">
                <svg width="15" height="15" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round"><path d="M16 21v-2a4 4 0 0 0-4-4H6a4 4 0 0 0-4 4v2"/><circle cx="9" cy="7" r="4"/><polyline points="16 11 18 13 22 9"/></svg>
                Reasignar por ausencia
            </a>
            <a href="javascript:void(0)" class="btn-outline-clean" onclick="activarVista('view-plantillas')">
                <svg width="15" height="15" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round"><line x1="8" y1="6" x2="21" y2="6"/><line x1="8" y1="12" x2="21" y2="12"/><line x1="8" y1="18" x2="21" y2="18"/><line x1="3" y1="6" x2="3.01" y2="6"/><line x1="3" y1="12" x2="3.01" y2="12"/><line x1="3" y1="18" x2="3.01" y2="18"/></svg>
                Listas de trámites y requisitos
            </a>
            <a href="javascript:void(0)" class="btn-primary-clean" onclick="abrirModalNuevaTarea()">
                <svg width="15" height="15" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2.2" stroke-linecap="round" stroke-linejoin="round"><line x1="12" y1="5" x2="12" y2="19"/><line x1="5" y1="12" x2="19" y2="12"/></svg>
                Nueva tarea
            </a>
        </div>
    </div>

 
    <div class="view-switch-panel">
        <div class="view-pills" id="taskViewPills">
            <a href="javascript:void(0)" class="view-pill active" data-view="view-midia">
                <svg width="15" height="15" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round"><circle cx="12" cy="12" r="10"/><polyline points="12 6 12 12 16 14"/></svg>
                Mi Día <span class="pill-badge" id="badgeCountMiDia">4</span>
            </a>
            <a href="javascript:void(0)" class="view-pill" data-view="view-todafirma">
                <svg width="15" height="15" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round"><path d="M17 21v-2a4 4 0 0 0-4-4H5a4 4 0 0 0-4 4v2"/><circle cx="9" cy="7" r="4"/><path d="M23 21v-2a4 4 0 0 0-3-3.87"/><path d="M16 3.13a4 4 0 0 1 0 7.75"/></svg>
                Toda la firma <span class="pill-badge">18</span>
            </a>
            <a href="javascript:void(0)" class="view-pill" data-view="view-plantillas">
                <svg width="15" height="15" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round"><path d="M14 2H6a2 2 0 0 0-2 2v16a2 2 0 0 0 2 2h12a2 2 0 0 0 2-2V8z"/><polyline points="14 2 14 8 20 8"/><line x1="16" y1="13" x2="8" y2="13"/><line x1="16" y1="17" x2="8" y2="17"/></svg>
                Plantillas de Trámites <span class="pill-badge">Editables</span>
            </a>
        </div>

        <div class="quick-stats">
            <div class="quick-stat-item">
                <span class="quick-stat-dot" style="background:#dc2626;"></span>
                <span>Urgentes: <strong class="quick-stat-num">4</strong></span>
            </div>
            <div class="quick-stat-item">
                <span class="quick-stat-dot" style="background:#f59e0b;"></span>
                <span>Bloqueadas por dependencia: <strong class="quick-stat-num">2</strong></span>
            </div>
            <div class="quick-stat-item">
                <span class="quick-stat-dot" style="background:#10b981;"></span>
                <span>Completadas esta semana: <strong class="quick-stat-num">12</strong></span>
            </div>
        </div>
    </div>

    <!-- ================= VISTA 1: MI DÍA ================= -->
    <div id="view-midia" class="view-container active">
        <div style="margin-bottom:14px; display:flex; justify-content:space-between; align-items:center;">
            <div style="font-size:0.84rem; color:#475569; font-weight:600;">
                Prioridades enfocadas para hoy · Abogada 1 (4 pendientes directos)
            </div>
            <div style="font-size:0.8rem; color:#64748b;">
                Progreso del día: <strong>50%</strong> (2 de 4 gestionadas)
            </div>
        </div>

        <div class="tasks-grid">

            <!-- TAREA 1 -->
            <div class="task-card is-blocked">
                <input type="checkbox" class="task-chk" title="Marcar como completada" />
                <div class="task-info-col">
                    <div class="task-title-row">
                        <h3 class="task-title">Presentar escrito de contestación en judicatura</h3>
                        <a href="FichaAsunto.aspx?id=A-001" class="task-asunto-tag">A-001 · Arrendamiento</a>
                    </div>
                    <div class="task-dependency-banner">
                        <svg width="14" height="14" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2.2" stroke-linecap="round" stroke-linejoin="round"><rect x="3" y="11" width="18" height="11" rx="2" ry="2"/><path d="M7 11V7a5 5 0 0 1 10 0v4"/></svg>
                        <span><strong>Dependencia:</strong> No puedo presentar el escrito hasta recibir el poder notarial registrado de Lima</span>
                    </div>
                    <div class="task-next-action">
                        <span>Siguiente acción:</span>
                        <strong>Llamar a Estudio Torres para verificar salida de la Notaría 14</strong>
                    </div>
                </div>

                <div class="task-team-col">
                    <div class="avatar-stack">
                        <span class="avatar-circle" style="background:#1e3a8a;" title="Responsable: Abogada 1">A1</span>
                        <span class="avatar-circle" style="background:#d97706;" title="Colaboradora: Abogada 2">A2</span>
                    </div>
                    <div class="team-meta">
                        <span class="team-primary">Abogada 1</span>
                        <span class="team-colabs">+ Abogada 2</span>
                    </div>
                </div>

                <div class="task-progress-col">
                    <div class="progress-meta">
                        <span>Avance</span>
                        <span>60%</span>
                    </div>
                    <div class="progress-bar-wrap">
                        <div class="progress-bar-fill" style="width: 60%; background:#f59e0b;"></div>
                    </div>
                </div>

                <div class="task-due-col">
                    <span class="due-date due-urgent">Hoy (17:00)</span>
                    <span class="priority-badge prio-alta">Urgente</span>
                </div>

                <div class="task-actions-col">
                    <a href="javascript:void(0)" class="icon-action-link" title="Comentarios" onclick="abrirComentarios('Presentar escrito de contestación')">
                        <svg width="14" height="14" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round"><path d="M21 15a2 2 0 0 1-2 2H7l-4 4V5a2 2 0 0 1 2-2h14a2 2 0 0 1 2 2z"/></svg>
                        <span>2</span>
                    </a>
                    <a href="javascript:void(0)" class="icon-action-link" title="Reasignar tarea" onclick="abrirModalReasignar('Presentar escrito de contestación')">
                        <svg width="14" height="14" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round"><polyline points="17 1 21 5 17 9"/><path d="M3 11V9a4 4 0 0 1 4-4h14"/><polyline points="7 23 3 19 7 15"/><path d="M21 13v2a4 4 0 0 1-4 4H3"/></svg>
                    </a>
                    <a href="FichaAsunto.aspx?id=A-001" class="icon-action-link" title="Abrir expediente">
                        <svg width="14" height="14" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round"><path d="M18 13v6a2 2 0 0 1-2 2H5a2 2 0 0 1-2-2V8a2 2 0 0 1 2-2h6"/><polyline points="15 3 21 3 21 9"/><line x1="10" y1="14" x2="21" y2="3"/></svg>
                    </a>
                </div>
            </div>

            <!-- TAREA 2 -->
            <div class="task-card is-urgent">
                <input type="checkbox" class="task-chk" title="Marcar como completada" />
                <div class="task-info-col">
                    <div class="task-title-row">
                        <h3 class="task-title">Enviar contrapropuesta con adenda de plazo a contraparte</h3>
                        <a href="FichaAsunto.aspx?id=A-001" class="task-asunto-tag">A-001 · Arrendamiento</a>
                    </div>
                    <div class="task-next-action">
                        <span>Siguiente acción:</span>
                        <strong>Remitir correo con documento v4 a Inmobiliaria Andina S.A.</strong>
                    </div>
                </div>

                <div class="task-team-col">
                    <div class="avatar-circle" style="background:#1e3a8a;">A1</div>
                    <div class="team-meta">
                        <span class="team-primary">Abogada 1</span>
                        <span class="team-colabs">Titular</span>
                    </div>
                </div>

                <div class="task-progress-col">
                    <div class="progress-meta">
                        <span>Avance</span>
                        <span>80%</span>
                    </div>
                    <div class="progress-bar-wrap">
                        <div class="progress-bar-fill" style="width: 80%; background:#2563eb;"></div>
                    </div>
                </div>

                <div class="task-due-col">
                    <span class="due-date due-urgent">Hoy (18:30)</span>
                    <span class="priority-badge prio-alta">Alta</span>
                </div>

                <div class="task-actions-col">
                    <a href="javascript:void(0)" class="icon-action-link" title="Comentarios" onclick="abrirComentarios('Enviar contrapropuesta')">
                        <svg width="14" height="14" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round"><path d="M21 15a2 2 0 0 1-2 2H7l-4 4V5a2 2 0 0 1 2-2h14a2 2 0 0 1 2 2z"/></svg>
                        <span>1</span>
                    </a>
                    <a href="javascript:void(0)" class="icon-action-link" title="Reasignar tarea" onclick="abrirModalReasignar('Enviar contrapropuesta')">
                        <svg width="14" height="14" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round"><polyline points="17 1 21 5 17 9"/><path d="M3 11V9a4 4 0 0 1 4-4h14"/><polyline points="7 23 3 19 7 15"/><path d="M21 13v2a4 4 0 0 1-4 4H3"/></svg>
                    </a>
                    <a href="FichaAsunto.aspx?id=A-001" class="icon-action-link" title="Abrir expediente">
                        <svg width="14" height="14" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round"><path d="M18 13v6a2 2 0 0 1-2 2H5a2 2 0 0 1-2-2V8a2 2 0 0 1 2-2h6"/><polyline points="15 3 21 3 21 9"/><line x1="10" y1="14" x2="21" y2="3"/></svg>
                    </a>
                </div>
            </div>

            <!-- TAREA 3 -->
            <div class="task-card">
                <input type="checkbox" class="task-chk" title="Marcar como completada" />
                <div class="task-info-col">
                    <div class="task-title-row">
                        <h3 class="task-title">Revisión de obligaciones tributarias anuales en México</h3>
                        <a href="FichaAsunto.aspx?id=A-003" class="task-asunto-tag">A-003 · Tributario</a>
                    </div>
                    <div class="task-next-action">
                        <span>Siguiente acción:</span>
                        <strong>Validar retenciones de no residentes con el área fiscal</strong>
                    </div>
                </div>

                <div class="task-team-col">
                    <div class="avatar-stack">
                        <span class="avatar-circle" style="background:#1e3a8a;">A1</span>
                        <span class="avatar-circle" style="background:#0f766e;">CO</span>
                    </div>
                    <div class="team-meta">
                        <span class="team-primary">Abogada 1</span>
                        <span class="team-colabs">+ Colaborador</span>
                    </div>
                </div>

                <div class="task-progress-col">
                    <div class="progress-meta">
                        <span>Avance</span>
                        <span>40%</span>
                    </div>
                    <div class="progress-bar-wrap">
                        <div class="progress-bar-fill" style="width: 40%; background:#2563eb;"></div>
                    </div>
                </div>

                <div class="task-due-col">
                    <span class="due-date">Mañana</span>
                    <span class="priority-badge prio-media">Media</span>
                </div>

                <div class="task-actions-col">
                    <a href="javascript:void(0)" class="icon-action-link" title="Comentarios" onclick="abrirComentarios('Obligaciones México')">
                        <svg width="14" height="14" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round"><path d="M21 15a2 2 0 0 1-2 2H7l-4 4V5a2 2 0 0 1 2-2h14a2 2 0 0 1 2 2z"/></svg>
                        <span>0</span>
                    </a>
                    <a href="javascript:void(0)" class="icon-action-link" title="Reasignar tarea" onclick="abrirModalReasignar('Obligaciones México')">
                        <svg width="14" height="14" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round"><polyline points="17 1 21 5 17 9"/><path d="M3 11V9a4 4 0 0 1 4-4h14"/><polyline points="7 23 3 19 7 15"/><path d="M21 13v2a4 4 0 0 1-4 4H3"/></svg>
                    </a>
                    <a href="FichaAsunto.aspx?id=A-003" class="icon-action-link" title="Abrir expediente">
                        <svg width="14" height="14" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round"><path d="M18 13v6a2 2 0 0 1-2 2H5a2 2 0 0 1-2-2V8a2 2 0 0 1 2-2h6"/><polyline points="15 3 21 3 21 9"/><line x1="10" y1="14" x2="21" y2="3"/></svg>
                    </a>
                </div>
            </div>

            <!-- TAREA 4 -->
            <div class="task-card is-completed">
                <input type="checkbox" class="task-chk" checked title="Completada" />
                <div class="task-info-col">
                    <div class="task-title-row">
                        <h3 class="task-title">Convalidar poderes y personerías jurídicas</h3>
                        <a href="FichaAsunto.aspx?id=A-002" class="task-asunto-tag">A-002 · Notarial</a>
                    </div>
                    <div class="task-next-action">
                        <span>Estado:</span>
                        <strong>Poder validado y remitido a notaría</strong>
                    </div>
                </div>

                <div class="task-team-col">
                    <div class="avatar-circle" style="background:#1e3a8a;">A1</div>
                    <div class="team-meta">
                        <span class="team-primary">Abogada 1</span>
                        <span class="team-colabs">Completado</span>
                    </div>
                </div>

                <div class="task-progress-col">
                    <div class="progress-meta">
                        <span>Avance</span>
                        <span>100%</span>
                    </div>
                    <div class="progress-bar-wrap">
                        <div class="progress-bar-fill" style="width: 100%; background:#10b981;"></div>
                    </div>
                </div>

                <div class="task-due-col">
                    <span class="due-date" style="color:#10b981;">Finalizada</span>
                    <span class="priority-badge prio-baja">Baja</span>
                </div>

                <div class="task-actions-col">
                    <a href="javascript:void(0)" class="icon-action-link" title="Comentarios">
                        <svg width="14" height="14" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round"><path d="M21 15a2 2 0 0 1-2 2H7l-4 4V5a2 2 0 0 1 2-2h14a2 2 0 0 1 2 2z"/></svg>
                        <span>3</span>
                    </a>
                    <a href="FichaAsunto.aspx?id=A-002" class="icon-action-link" title="Abrir expediente">
                        <svg width="14" height="14" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round"><path d="M18 13v6a2 2 0 0 1-2 2H5a2 2 0 0 1-2-2V8a2 2 0 0 1 2-2h6"/><polyline points="15 3 21 3 21 9"/><line x1="10" y1="14" x2="21" y2="3"/></svg>
                    </a>
                </div>
            </div>

        </div>
    </div>

    <!-- ================= VISTA 2: TODA LA FIRMA ================= -->
    <div id="view-todafirma" class="view-container">
        <div style="background:#ffffff; border:1px solid #e2e8f0; border-radius:12px; padding:14px 18px; margin-bottom:16px; display:flex; justify-content:space-between; align-items:center; flex-wrap:wrap; gap:10px;">
            <div style="display:flex; align-items:center; gap:10px; flex-wrap:wrap;">
                <select id="fltAbogadaFirma" class="clean-select">
                    <option value="">Responsable: Todas las abogadas</option>
                    <option value="A1">Abogada 1 (8 tareas)</option>
                    <option value="A2">Abogada 2 (6 tareas)</option>
                    <option value="CO">Colaboradores (4 tareas)</option>
                </select>
                <select id="fltEstadoFirma" class="clean-select">
                    <option value="">Estado: Todos</option>
                    <option value="urgente">Urgentes</option>
                    <option value="bloqueada">Bloqueadas con dependencia</option>
                    <option value="proceso">En curso</option>
                    <option value="completada">Completadas</option>
                </select>
            </div>
            <div style="font-size:0.82rem; color:#64748b;">
                Carga global: <strong>18 tareas activas</strong> en la firma
            </div>
        </div>

        <div class="tasks-grid">
            <div class="task-card">
                <input type="checkbox" class="task-chk" />
                <div class="task-info-col">
                    <div class="task-title-row">
                        <h3 class="task-title">Preparación de audiencia juicio de alimentos</h3>
                        <a href="FichaAsunto.aspx?id=A-004" class="task-asunto-tag">A-004 · Judicial Ecuador</a>
                    </div>
                    <div class="task-next-action">
                        <span>Siguiente acción:</span>
                        <strong>Entrevista preparatoria con el patrocinado</strong>
                    </div>
                </div>
                <div class="task-team-col">
                    <div class="avatar-circle" style="background:#d97706;">A2</div>
                    <div class="team-meta">
                        <span class="team-primary">Abogada 2</span>
                        <span class="team-colabs">Responsable</span>
                    </div>
                </div>
                <div class="task-progress-col">
                    <div class="progress-meta">
                        <span>Avance</span>
                        <span>70%</span>
                    </div>
                    <div class="progress-bar-wrap">
                        <div class="progress-bar-fill" style="width: 70%; background:#2563eb;"></div>
                    </div>
                </div>
                <div class="task-due-col">
                    <span class="due-date due-urgent">06/11/2026</span>
                    <span class="priority-badge prio-alta">Audiencia</span>
                </div>
                <div class="task-actions-col">
                    <a href="javascript:void(0)" class="icon-action-link" onclick="abrirModalReasignar('Audiencia alimentos')" title="Reasignar">
                        <svg width="14" height="14" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round"><polyline points="17 1 21 5 17 9"/><path d="M3 11V9a4 4 0 0 1 4-4h14"/><polyline points="7 23 3 19 7 15"/><path d="M21 13v2a4 4 0 0 1-4 4H3"/></svg>
                    </a>
                    <a href="FichaAsunto.aspx?id=A-004" class="icon-action-link" title="Abrir expediente">
                        <svg width="14" height="14" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round"><path d="M18 13v6a2 2 0 0 1-2 2H5a2 2 0 0 1-2-2V8a2 2 0 0 1 2-2h6"/><polyline points="15 3 21 3 21 9"/><line x1="10" y1="14" x2="21" y2="3"/></svg>
                    </a>
                </div>
            </div>

            <div class="task-card is-blocked">
                <input type="checkbox" class="task-chk" />
                <div class="task-info-col">
                    <div class="task-title-row">
                        <h3 class="task-title">Reingreso de trámite de Devolución de IVA en portal SRI</h3>
                        <a href="FichaAsunto.aspx?id=A-005" class="task-asunto-tag">A-005 · Tributario SRI</a>
                    </div>
                    <div class="task-dependency-banner">
                        <svg width="14" height="14" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2.2" stroke-linecap="round" stroke-linejoin="round"><rect x="3" y="11" width="18" height="11" rx="2" ry="2"/><path d="M7 11V7a5 5 0 0 1 10 0v4"/></svg>
                        <span><strong>Dependencia:</strong> Esperando cierre de cruce fiscal con el departamento contable del cliente</span>
                    </div>
                </div>
                <div class="task-team-col">
                    <div class="avatar-circle" style="background:#0f766e;">CO</div>
                    <div class="team-meta">
                        <span class="team-primary">Colaborador</span>
                        <span class="team-colabs">+ Abogada 1</span>
                    </div>
                </div>
                <div class="task-progress-col">
                    <div class="progress-meta">
                        <span>Avance</span>
                        <span>30%</span>
                    </div>
                    <div class="progress-bar-wrap">
                        <div class="progress-bar-fill" style="width: 30%; background:#f59e0b;"></div>
                    </div>
                </div>
                <div class="task-due-col">
                    <span class="due-date">12/11/2026</span>
                    <span class="priority-badge prio-media">Media</span>
                </div>
                <div class="task-actions-col">
                    <a href="javascript:void(0)" class="icon-action-link" onclick="abrirModalReasignar('Devolución IVA SRI')" title="Reasignar">
                        <svg width="14" height="14" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round"><polyline points="17 1 21 5 17 9"/><path d="M3 11V9a4 4 0 0 1 4-4h14"/><polyline points="7 23 3 19 7 15"/><path d="M21 13v2a4 4 0 0 1-4 4H3"/></svg>
                    </a>
                    <a href="FichaAsunto.aspx?id=A-005" class="icon-action-link" title="Abrir expediente">
                        <svg width="14" height="14" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round"><path d="M18 13v6a2 2 0 0 1-2 2H5a2 2 0 0 1-2-2V8a2 2 0 0 1 2-2h6"/><polyline points="15 3 21 3 21 9"/><line x1="10" y1="14" x2="21" y2="3"/></svg>
                    </a>
                </div>
            </div>
        </div>
    </div>

    <!-- ================= VISTA 3: PLANTILLAS Y REQUISITOS ================= -->
    <div id="view-plantillas" class="view-container">
        <div class="template-panel">
            <div class="template-header">
                <div>
                    <h2>Listas de pasos y requisitos editables por tipo de trámite</h2>
                    <p style="font-size:0.84rem; color:#64748b; margin:0;">
                        Estandariza los requisitos de trámites frecuentes para que el equipo no olvide ningún paso reglamentario.
                    </p>
                </div>
                <a href="javascript:void(0)" class="btn-primary-clean" onclick="agregarNuevoPaso()">
                    <svg width="15" height="15" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2.2" stroke-linecap="round" stroke-linejoin="round"><line x1="12" y1="5" x2="12" y2="19"/><line x1="5" y1="12" x2="19" y2="12"/></svg>
                    Agregar paso a la plantilla
                </a>
            </div>

            <div class="template-selector-wrap">
                <label style="font-size:0.83rem; font-weight:700; color:#0f172a;">Plantilla de trámite:</label>
                <select id="selPlantillaTramite" class="clean-select" onchange="cambiarPlantilla(this.value)">
                    <option value="sas">Cancelación / Disolución de una S.A.S. (Superintendencia de Compañías)</option>
                    <option value="iva">Devolución de IVA a Exportadores / Tercera Edad (SRI)</option>
                    <option value="arriendo">Contrato de Arrendamiento Internacional con Homologación</option>
                </select>
                <a href="javascript:void(0)" class="btn-outline-clean" onclick="aplicarPlantillaAAsunto()">
                    Aplicar lista a un asunto
                </a>
            </div>

            <div id="contenedorPasos" class="steps-timeline"></div>
        </div>
    </div>

</div>

<!-- ================= MODAL 1: REASIGNACIÓN POR AUSENCIA ================= -->
<div id="modalReasignar" class="legal-modal-backdrop">
    <div class="legal-modal-dialog">
        <div class="legal-modal-head">
            <h3>Reasignar Tareas por Ausencia o Transición</h3>
            <a href="javascript:void(0)" class="legal-modal-close" onclick="cerrarModalReasignar()">✕</a>
        </div>
        <div class="legal-modal-body">
            <div style="background:#eff6ff; border:1px solid #bfdbfe; border-radius:8px; padding:11px 14px; font-size:0.8rem; color:#1e40af;">
                <strong>Auditoría garantizada:</strong> Al reasignar, todo el historial de actuaciones previas, notas y colaboradoras se mantiene intacto.
            </div>

            <div class="legal-field">
                <label>Profesional que se ausenta</label>
                <select id="selAbogadaOrigen">
                    <option value="Abogada 1">Abogada 1 (8 tareas pendientes)</option>
                    <option value="Abogada 2">Abogada 2 (6 tareas pendientes)</option>
                    <option value="Colaborador">Colaboradores (4 tareas pendientes)</option>
                </select>
            </div>

            <div class="legal-form-row">
                <div class="legal-field">
                    <label>Alcance</label>
                    <select id="selAlcanceReasig">
                        <option value="todas">Todas sus tareas activas</option>
                        <option value="solo_hoy">Solo las de esta semana</option>
                        <option value="especifica">Solo la tarea seleccionada</option>
                    </select>
                </div>
                <div class="legal-field">
                    <label>Nueva responsable titular</label>
                    <select id="selAbogadaDestino">
                        <option value="Abogada 2">Abogada 2</option>
                        <option value="Abogada 1">Abogada 1</option>
                        <option value="Colaborador">Colaboradores</option>
                    </select>
                </div>
            </div>

            <div class="legal-field">
                <label>Motivo (quedará en bitácora)</label>
                <input type="text" id="txtMotivoReasig" placeholder="Ej: Vacaciones / Licencia / Transición de cartera" />
            </div>
        </div>
        <div class="legal-modal-foot">
            <a href="javascript:void(0)" class="btn-outline-clean" onclick="cerrarModalReasignar()">Cancelar</a>
            <a href="javascript:void(0)" class="btn-primary-clean" onclick="confirmarReasignacion()">Confirmar reasignación</a>
        </div>
    </div>
</div>

<!-- ================= MODAL 2: NUEVA TAREA ================= -->
<div id="modalNuevaTarea" class="legal-modal-backdrop">
    <div class="legal-modal-dialog">
        <div class="legal-modal-head">
            <h3>Nueva Tarea o Pendiente</h3>
            <a href="javascript:void(0)" class="legal-modal-close" onclick="cerrarModalNuevaTarea()">✕</a>
        </div>
        <div class="legal-modal-body">
            <div class="legal-field">
                <label>Título de la tarea</label>
                <input type="text" id="txtTareaTitulo" placeholder="Ej: Redactar escrito de descargo / Liquidar tasa judicial" />
            </div>

            <div class="legal-form-row">
                <div class="legal-field">
                    <label>Asunto vinculado</label>
                    <select id="selTareaAsunto">
                        <option value="A-001">A-001 · Arrendamiento (Perú)</option>
                        <option value="A-002">A-002 · Poderes (Chile)</option>
                        <option value="A-004">A-004 · Juicio de alimentos (Ecuador)</option>
                        <option value="A-005">A-005 · Devolución IVA (SRI)</option>
                    </select>
                </div>
                <div class="legal-field">
                    <label>Responsable titular</label>
                    <select id="selTareaResponsable">
                        <option value="Abogada 1">Abogada 1</option>
                        <option value="Abogada 2">Abogada 2</option>
                        <option value="Colaborador">Colaborador</option>
                    </select>
                </div>
            </div>

            <div class="legal-form-row">
                <div class="legal-field">
                    <label>Colaboradoras de apoyo</label>
                    <input type="text" id="txtTareaColabs" placeholder="Ej: Abogada 2, Colaborador" />
                </div>
                <div class="legal-field">
                    <label>Fecha límite</label>
                    <input type="date" id="txtTareaFecha" value="2026-11-10" />
                </div>
            </div>

            <div class="legal-form-row">
                <div class="legal-field">
                    <label>Prioridad</label>
                    <select id="selTareaPrioridad">
                        <option value="alta">Alta / Urgente</option>
                        <option value="media">Media</option>
                        <option value="baja">Baja</option>
                    </select>
                </div>
                <div class="legal-field">
                    <label>Porcentaje de avance</label>
                    <select id="selTareaAvance">
                        <option value="0">0% - Por iniciar</option>
                        <option value="25">25% - En recopilación</option>
                        <option value="50">50% - En borrador</option>
                        <option value="75">75% - En revisión interna</option>
                    </select>
                </div>
            </div>

            <div class="legal-field">
                <label>Dependencia previa (Opcional)</label>
                <input type="text" id="txtTareaDependencia" placeholder="Ej: No puedo presentar el escrito hasta recibir el poder notarial" />
            </div>

            <div class="legal-field">
                <label>Siguiente acción inmediata</label>
                <input type="text" id="txtTareaSiguienteAccion" placeholder="Ej: Llamar al cliente para solicitar firma del poder" />
            </div>
        </div>
        <div class="legal-modal-foot">
            <a href="javascript:void(0)" class="btn-outline-clean" onclick="cerrarModalNuevaTarea()">Cancelar</a>
            <a href="javascript:void(0)" class="btn-primary-clean" onclick="guardarNuevaTarea()">Guardar tarea</a>
        </div>
    </div>
</div>

<script>
    (function () {
        var modales = ['modalReasignar', 'modalNuevaTarea'];
        for (var i = 0; i < modales.length; i++) {
            var el = document.getElementById(modales[i]);
            if (el && el.parentElement !== document.body) {
                document.body.appendChild(el);
            }
        }
    })();

    function activarVista(vistaId) {
        var pills = document.querySelectorAll('#taskViewPills .view-pill');
        var vistas = document.querySelectorAll('.view-container');

        for (var i = 0; i < pills.length; i++) {
            pills[i].classList.toggle('active', pills[i].getAttribute('data-view') === vistaId);
        }
        for (var j = 0; j < vistas.length; j++) {
            vistas[j].classList.toggle('active', vistas[j].id === vistaId);
        }
    }

    (function () {
        var pills = document.querySelectorAll('#taskViewPills .view-pill');
        for (var i = 0; i < pills.length; i++) {
            pills[i].addEventListener('click', function () {
                activarVista(this.getAttribute('data-view'));
            });
        }
    })();

    var plantillasData = {
        sas: [
            { num: 1, titulo: "Junta General Universal de disolución y nombramiento de liquidador", requisito: "Acta firmada por el 100% de accionistas", responsable: "Abogada 1" },
            { num: 2, titulo: "Inscripción en Registro de Sociedades de la Superintendencia", requisito: "Trámite virtual con firma electrónica", responsable: "Colaborador" },
            { num: 3, titulo: "Balance final de liquidación suscrito por contador y liquidador", requisito: "Cero deudas con SRI e IESS", responsable: "Abogada 1" },
            { num: 4, titulo: "Cancelación de RUC ante el Servicio de Rentas Internas (SRI)", requisito: "Resolución de disolución emitida", responsable: "Colaborador" },
            { num: 5, titulo: "Inscripción de cancelación definitiva y archivo mercantil", requisito: "Oficio formal de cierre de compañía", responsable: "Abogada 1" }
        ],
        iva: [
            { num: 1, titulo: "Recopilación de facturas electrónicas y comprobantes de retención", requisito: "Archivo XML y RIDE del período solicitado", responsable: "Colaborador" },
            { num: 2, titulo: "Validación en catastro de proveedores del SRI y cruce tributario", requisito: "Verificación de validez y bancarización", responsable: "Abogada 1" },
            { num: 3, titulo: "Carga de solicitud formal por SRI en Línea", requisito: "Formulario de devolución firmado digitalmente", responsable: "Colaborador" },
            { num: 4, titulo: "Atención de requerimiento de información o subsanación", requisito: "Plazo improrrogable de 5 días hábiles", responsable: "Abogada 2" },
            { num: 5, titulo: "Emisión y acreditación de Nota de Crédito Desmaterializada", requisito: "Resolución favorable del SRI notificada", responsable: "Abogada 1" }
        ],
        arriendo: [
            { num: 1, titulo: "Revisión de título de propiedad y gravámenes del inmueble", requisito: "Certificado de tradición y libertad al día", responsable: "Abogada 1" },
            { num: 2, titulo: "Redacción y ajuste de cláusulas de garantía, canon y penalidades", requisito: "Borrador alineado a normativa local", responsable: "Abogada 1" },
            { num: 3, titulo: "Negociación de adenda de plazo con contraparte", requisito: "Acuerdo por escrito de fechas de entrega", responsable: "Abogada 1" },
            { num: 4, titulo: "Suscripción y legalización notarial de firmas", requisito: "Poderes vigentes de representantes", responsable: "Abogada 2" }
        ]
    };

    function renderPlantilla(tipo) {
        var pasos = plantillasData[tipo] || [];
        var container = document.getElementById('contenedorPasos');
        container.innerHTML = '';

        for (var i = 0; i < pasos.length; i++) {
            var p = pasos[i];
            var div = document.createElement('div');
            div.className = 'step-item';
            div.innerHTML =
                '<div class="step-item-left">' +
                '  <span class="step-num">' + p.num + '</span>' +
                '  <div>' +
                '    <strong style="color:#0f172a; font-size:0.86rem;">' + p.titulo + '</strong>' +
                '    <div style="font-size:0.76rem; color:#64748b; margin-top:2px;">Requisito: ' + p.requisito + ' · Sugerido a: ' + p.responsable + '</div>' +
                '  </div>' +
                '</div>' +
                '<div style="display:flex; gap:6px;">' +
                '  <a href="javascript:void(0)" class="icon-action-link" onclick="editarPaso(' + i + ')">Editar</a>' +
                '  <a href="javascript:void(0)" class="icon-action-link" style="color:#dc2626 !important;" onclick="eliminarPaso(' + i + ')">✕</a>' +
                '</div>';

            container.appendChild(div);
        }
    }

    function cambiarPlantilla(tipo) { renderPlantilla(tipo); }
    renderPlantilla('sas');

    function agregarNuevoPaso() {
        var titulo = prompt("Ingrese el título del nuevo paso para esta plantilla:");
        if (!titulo) return;
        var req = prompt("Ingrese el requisito o documento necesario:");
        var tipo = document.getElementById('selPlantillaTramite').value;
        if (!plantillasData[tipo]) plantillasData[tipo] = [];
        plantillasData[tipo].push({
            num: plantillasData[tipo].length + 1,
            titulo: titulo,
            requisito: req || "Documentación reglamentaria",
            responsable: "Abogada 1"
        });
        renderPlantilla(tipo);
    }

    function editarPaso(idx) {
        var tipo = document.getElementById('selPlantillaTramite').value;
        var paso = plantillasData[tipo][idx];
        var nuevo = prompt("Modificar título del paso:", paso.titulo);
        if (nuevo) {
            paso.titulo = nuevo;
            renderPlantilla(tipo);
        }
    }

    function eliminarPaso(idx) {
        if (!confirm("¿Desea eliminar este paso de la plantilla?")) return;
        var tipo = document.getElementById('selPlantillaTramite').value;
        plantillasData[tipo].splice(idx, 1);
        for (var i = 0; i < plantillasData[tipo].length; i++) plantillasData[tipo][i].num = i + 1;
        renderPlantilla(tipo);
    }

    function aplicarPlantillaAAsunto() {
        var tipo = document.getElementById('selPlantillaTramite').options[document.getElementById('selPlantillaTramite').selectedIndex].text;
        alert("Se han generado las tareas automáticas del trámite '" + tipo + "'.");
        activarVista('view-midia');
    }

    function abrirModalReasignar(tareaNombre) {
        if (tareaNombre) {
            document.getElementById('txtMotivoReasig').value = "Reasignación puntual de: " + tareaNombre;
        }
        document.getElementById('modalReasignar').classList.add('is-active');
    }
    function cerrarModalReasignar() {
        document.getElementById('modalReasignar').classList.remove('is-active');
    }
    function confirmarReasignacion() {
        var orig = document.getElementById('selAbogadaOrigen').value;
        var dest = document.getElementById('selAbogadaDestino').value;
        alert("Tareas reasignadas exitosamente de " + orig + " a " + dest + " conservando el historial.");
        cerrarModalReasignar();
    }

    function abrirModalNuevaTarea() {
        document.getElementById('modalNuevaTarea').classList.add('is-active');
    }
    function cerrarModalNuevaTarea() {
        document.getElementById('modalNuevaTarea').classList.remove('is-active');
    }
    function guardarNuevaTarea() {
        var tit = document.getElementById('txtTareaTitulo').value.trim();
        if (!tit) {
            alert("Por favor ingrese el título de la tarea.");
            return;
        }
        alert("Tarea '" + tit + "' creada exitosamente.");
        cerrarModalNuevaTarea();
    }

    function abrirComentarios(tarea) {
        alert("Historial de '" + tarea + "':\n- 08 Nov: Revisión primer borrador (Abogada 1)\n- 07 Nov: Coordinación interna (Abogada 2)");
    }
</script>
</asp:Content>
