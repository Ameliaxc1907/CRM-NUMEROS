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
        .legal-container {
            padding: 22px 26px;
            max-width: 1360px;
            margin: 0 auto;
            font-family: 'Segoe UI', system-ui, -apple-system, sans-serif;
        }

        .legal-container .rfdSelect,
        .legal-container select {
            width: auto !important;
            min-width: 140px;
            display: inline-flex !important;
        }

        /* ===== TOPBAR ===== */
        .tareas-topbar {
            display: flex;
            justify-content: space-between;
            align-items: center;
            margin-bottom: 20px;
            flex-wrap: wrap;
            gap: 14px;
        }
        .tareas-topbar-left h1 {
            font-size: 1.6rem;
            font-weight: 800;
            color: #0f172a;
            margin: 0 0 2px 0;
            letter-spacing: -0.02em;
        }
        .tareas-topbar-left p {
            font-size: 0.85rem;
            color: #64748b;
            margin: 0;
            font-weight: 500;
        }
        .tareas-topbar-right {
            display: flex;
            align-items: center;
            gap: 10px;
            flex-wrap: wrap;
        }

        .btn-action-primary {
            background: #2563eb;
            color: #ffffff !important;
            border: 1px solid #2563eb;
            border-radius: 8px;
            padding: 8px 16px;
            font-size: 0.83rem;
            font-weight: 700;
            cursor: pointer;
            display: inline-flex;
            align-items: center;
            gap: 6px;
            text-decoration: none !important;
            transition: all 0.15s;
        }
        .btn-action-primary:hover { background: #1d4ed8; }

        .btn-action-secondary {
            background: #ffffff;
            color: #334155;
            border: 1px solid #cbd5e1;
            border-radius: 8px;
            padding: 8px 14px;
            font-size: 0.83rem;
            font-weight: 600;
            cursor: pointer;
            display: inline-flex;
            align-items: center;
            gap: 6px;
            text-decoration: none;
            transition: all 0.15s;
        }
        .btn-action-secondary:hover { background: #f8fafc; border-color: #94a3b8; }

        /* ===== SEGMENTED SWITCH DE VISTAS (Requisito 2.3: "Mi día" vs "Toda la firma") ===== */
        .view-switch-panel {
            display: flex;
            justify-content: space-between;
            align-items: center;
            background: #ffffff;
            border: 1px solid #e2e8f0;
            border-radius: 12px;
            padding: 8px 14px;
            margin-bottom: 20px;
            box-shadow: 0 1px 3px rgba(15, 23, 42, 0.04);
            flex-wrap: wrap;
            gap: 12px;
        }
        .view-pills {
            display: inline-flex;
            background: #f1f5f9;
            border-radius: 8px;
            padding: 3px;
            gap: 2px;
        }
        .view-pill {
            border: none;
            background: transparent;
            color: #475569;
            font-size: 0.82rem;
            font-weight: 700;
            padding: 7px 16px;
            border-radius: 6px;
            cursor: pointer;
            transition: all 0.15s;
            display: inline-flex;
            align-items: center;
            gap: 6px;
        }
        .view-pill.active {
            background: #2563eb;
            color: #ffffff;
            box-shadow: 0 1px 3px rgba(37, 99, 235, 0.25);
        }
        .view-pill .pill-badge {
            background: rgba(255, 255, 255, 0.25);
            font-size: 0.72rem;
            padding: 1px 6px;
            border-radius: 999px;
        }
        .view-pill:not(.active) .pill-badge {
            background: #e2e8f0;
            color: #334155;
        }

        .quick-stats {
            display: flex;
            align-items: center;
            gap: 16px;
            font-size: 0.8rem;
            color: #64748b;
        }
        .quick-stat-item {
            display: flex;
            align-items: center;
            gap: 6px;
        }
        .quick-stat-num {
            font-weight: 800;
            color: #0f172a;
        }
        .quick-stat-dot {
            width: 8px;
            height: 8px;
            border-radius: 50%;
        }

        /* ===== CONTENEDORES DE VISTA ===== */
        .view-container { display: none; }
        .view-container.active { display: block; }

        /* ===== TARJETAS DE TAREA (Especificación 2.3) ===== */
        .tasks-grid {
            display: flex;
            flex-direction: column;
            gap: 12px;
        }
        .task-card {
            background: #ffffff;
            border: 1px solid #e2e8f0;
            border-radius: 12px;
            padding: 16px 20px;
            box-shadow: 0 1px 3px rgba(15, 23, 42, 0.03);
            transition: all 0.15s;
            display: grid;
            grid-template-columns: 24px 1fr 180px 140px 140px 110px;
            align-items: center;
            gap: 16px;
        }
        .task-card:hover {
            border-color: #cbd5e1;
            box-shadow: 0 4px 12px rgba(15, 23, 42, 0.06);
        }
        .task-card.is-urgent {
            border-left: 4px solid #ef4444;
        }
        .task-card.is-blocked {
            border-left: 4px solid #f59e0b;
            background: #fffdfb;
        }
        .task-card.is-completed {
            border-left: 4px solid #10b981;
            opacity: 0.8;
            background: #fafcfb;
        }

        .task-chk {
            width: 18px;
            height: 18px;
            border-radius: 4px;
            cursor: pointer;
            accent-color: #2563eb;
        }

        .task-info-col {
            display: flex;
            flex-direction: column;
            gap: 4px;
            min-width: 0;
        }
        .task-title-row {
            display: flex;
            align-items: center;
            gap: 8px;
            flex-wrap: wrap;
        }
        .task-title {
            font-size: 0.92rem;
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
            font-size: 0.73rem;
            font-weight: 600;
            color: #2563eb;
            background: #eff6ff;
            border: 1px solid #bfdbfe;
            padding: 2px 8px;
            border-radius: 5px;
            text-decoration: none;
        }
        .task-asunto-tag:hover { text-decoration: underline; }

        /* Dependencia bloqueante & siguiente acción */
        .task-dependency-banner {
            display: inline-flex;
            align-items: center;
            gap: 6px;
            background: #fef3c7;
            border: 1px solid #fde68a;
            color: #92400e;
            padding: 3px 8px;
            border-radius: 5px;
            font-size: 0.74rem;
            font-weight: 600;
            margin-top: 3px;
        }
        .task-next-action {
            display: flex;
            align-items: center;
            gap: 6px;
            font-size: 0.76rem;
            color: #475569;
            margin-top: 2px;
        }
        .task-next-action strong { color: #0f172a; }

        /* Colaboradores / Responsable */
        .task-team-col {
            display: flex;
            align-items: center;
            gap: 6px;
        }
        .avatar-circle {
            width: 26px;
            height: 26px;
            border-radius: 50%;
            display: flex;
            align-items: center;
            justify-content: center;
            font-size: 0.68rem;
            font-weight: 800;
            color: #ffffff;
            box-shadow: 0 0 0 2px #ffffff;
        }
        .avatar-stack {
            display: flex;
            align-items: center;
            margin-left: -4px;
        }
        .avatar-stack .avatar-circle:not(:first-child) {
            margin-left: -8px;
        }
        .team-meta {
            display: flex;
            flex-direction: column;
            line-height: 1.15;
            font-size: 0.76rem;
        }
        .team-primary { font-weight: 700; color: #0f172a; }
        .team-colabs { color: #64748b; font-size: 0.7rem; }

        /* Progreso */
        .task-progress-col {
            display: flex;
            flex-direction: column;
            gap: 4px;
        }
        .progress-bar-wrap {
            width: 100%;
            height: 6px;
            background: #e2e8f0;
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
            font-weight: 700;
            color: #64748b;
        }

        /* Vencimiento & Prioridad */
        .task-due-col {
            display: flex;
            flex-direction: column;
            gap: 3px;
            text-align: right;
            font-size: 0.78rem;
        }
        .due-date { font-weight: 700; color: #0f172a; }
        .due-urgent { color: #dc2626; }
        .priority-badge {
            display: inline-block;
            font-size: 0.7rem;
            font-weight: 700;
            padding: 2px 7px;
            border-radius: 4px;
            align-self: flex-end;
        }
        .prio-alta { background: #fee2e2; color: #dc2626; }
        .prio-media { background: #fef3c7; color: #b45309; }
        .prio-baja { background: #f1f5f9; color: #475569; }

        /* Acciones rápidas de tarjeta */
        .task-actions-col {
            display: flex;
            align-items: center;
            justify-content: flex-end;
            gap: 6px;
        }
        .btn-icon-task {
            width: 30px;
            height: 30px;
            border-radius: 6px;
            border: 1px solid #e2e8f0;
            background: #ffffff;
            color: #475569;
            display: flex;
            align-items: center;
            justify-content: center;
            cursor: pointer;
            font-size: 0.85rem;
            transition: all 0.15s;
        }
        .btn-icon-task:hover { background: #f1f5f9; color: #0f172a; border-color: #cbd5e1; }

        /* ===== VISTA DE PLANTILLAS POR TIPO DE TRÁMITE (Requisito 2.3) ===== */
        .template-panel {
            background: #ffffff;
            border: 1px solid #e2e8f0;
            border-radius: 12px;
            padding: 22px;
            box-shadow: 0 1px 3px rgba(15, 23, 42, 0.04);
        }
        .template-header {
            display: flex;
            justify-content: space-between;
            align-items: center;
            margin-bottom: 18px;
            padding-bottom: 14px;
            border-bottom: 1px solid #e2e8f0;
        }
        .template-header h2 {
            font-size: 1.15rem;
            font-weight: 800;
            color: #0f172a;
            margin: 0 0 4px 0;
        }
        .template-selector-wrap {
            display: flex;
            align-items: center;
            gap: 12px;
            margin-bottom: 20px;
        }
        .steps-timeline {
            display: flex;
            flex-direction: column;
            gap: 10px;
        }
        .step-item {
            display: flex;
            align-items: center;
            justify-content: space-between;
            padding: 12px 16px;
            background: #f8fafc;
            border: 1px solid #e2e8f0;
            border-radius: 8px;
            font-size: 0.85rem;
        }
        .step-item-left {
            display: flex;
            align-items: center;
            gap: 12px;
        }
        .step-num {
            width: 26px;
            height: 26px;
            border-radius: 50%;
            background: #2563eb;
            color: #fff;
            display: flex;
            align-items: center;
            justify-content: center;
            font-size: 0.75rem;
            font-weight: 800;
        }

        /* ===== MODALES ===== */
        .legal-modal-overlay {
            display: none;
            position: fixed;
            inset: 0;
            z-index: 99999;
            background: rgba(15, 23, 42, 0.6);
            backdrop-filter: blur(4px);
            align-items: center;
            justify-content: center;
            padding: 20px;
        }
        .legal-modal-overlay.is-active { display: flex; }
        .legal-modal-card {
            background: #ffffff;
            border-radius: 14px;
            max-width: 580px;
            width: 100%;
            max-height: 90vh;
            overflow-y: auto;
            box-shadow: 0 25px 50px -12px rgba(15, 23, 42, 0.25);
            border: 1px solid #cbd5e1;
            display: flex;
            flex-direction: column;
        }
        .legal-modal-header {
            padding: 18px 24px;
            border-bottom: 1px solid #e2e8f0;
            display: flex;
            justify-content: space-between;
            align-items: center;
            background: #f8fafc;
        }
        .legal-modal-header h3 {
            margin: 0;
            font-size: 1.1rem;
            font-weight: 800;
            color: #0f172a;
        }
        .legal-modal-close {
            background: transparent;
            border: none;
            font-size: 1.3rem;
            color: #64748b;
            cursor: pointer;
            padding: 0;
        }
        .legal-modal-body {
            padding: 22px 24px;
            font-size: 0.85rem;
            line-height: 1.5;
        }
        .form-row {
            margin-bottom: 14px;
        }
        .form-row label {
            display: block;
            font-size: 0.82rem;
            font-weight: 700;
            color: #334155;
            margin-bottom: 5px;
        }
        .form-input {
            width: 100%;
            border: 1px solid #cbd5e1;
            border-radius: 8px;
            padding: 8px 12px;
            font-size: 0.85rem;
            box-sizing: border-box;
            background: #ffffff;
            outline: none;
        }
        .legal-modal-footer {
            padding: 14px 24px;
            border-top: 1px solid #e2e8f0;
            background: #f8fafc;
            display: flex;
            justify-content: flex-end;
            gap: 10px;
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
<div class="legal-container">

    <!-- TOPBAR -->
    <div class="tareas-topbar">
        <div class="tareas-topbar-left">
            <h1>Tareas y Pendientes</h1>
            <p>Control de plazos, asignaciones, dependencias operativas y flujos por trámite</p>
        </div>
        <div class="tareas-topbar-right">
            <button type="button" class="btn-action-secondary" onclick="abrirModalReasignar()" title="Reasignar tareas por ausencia o baja sin perder historial">
                🔄 Reasignar por ausencia
            </button>
            <button type="button" class="btn-action-secondary" onclick="activarVista('view-plantillas')">
                📋 Listas de trámites y requisitos
            </button>
            <button type="button" class="btn-action-primary" onclick="abrirModalNuevaTarea()">
                ＋ Nueva tarea
            </button>
        </div>
    </div>

    <!-- SWITCH DE VISTAS (Requisito 2.3: "Mi día" vs "Toda la firma" vs "Plantillas") -->
    <div class="view-switch-panel">
        <div class="view-pills" id="taskViewPills">
            <button type="button" class="view-pill active" data-view="view-midia">
                ☀️ Mi Día <span class="pill-badge" id="badgeCountMiDia">4</span>
            </button>
            <button type="button" class="view-pill" data-view="view-todafirma">
                🏢 Toda la firma <span class="pill-badge">18</span>
            </button>
            <button type="button" class="view-pill" data-view="view-plantillas">
                📋 Plantillas de Trámites <span class="pill-badge">Editables</span>
            </button>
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
                <span class="quick-stat-dot" style="background:#16a34a;"></span>
                <span>Completadas esta semana: <strong class="quick-stat-num">12</strong></span>
            </div>
        </div>
    </div>

    <!-- ================= VISTA 1: MI DÍA (Cada abogada) ================= -->
    <div id="view-midia" class="view-container active">
        <div style="margin-bottom:14px; display:flex; justify-content:space-between; align-items:center;">
            <div style="font-size:0.86rem; color:#475569; font-weight:600;">
                Prioridades enfocadas para hoy · Abogada 1 (4 pendientes directos)
            </div>
            <div style="font-size:0.8rem; color:#64748b;">
                Progreso del día: <strong>50%</strong> (2 de 4 gestionadas)
            </div>
        </div>

        <div class="tasks-grid">

            <!-- TAREA 1: Con dependencia bloqueante (Requisito 2.3) -->
            <div class="task-card is-blocked">
                <input type="checkbox" class="task-chk" title="Marcar como completada" />
                <div class="task-info-col">
                    <div class="task-title-row">
                        <h3 class="task-title">Presentar escrito de contestación en judicatura</h3>
                        <a href="FichaAsunto.aspx?id=A-001" class="task-asunto-tag">A-001 · Arrendamiento</a>
                    </div>
                    <!-- Dependencia bloqueante clara -->
                    <div class="task-dependency-banner">
                        <span>⚠️ Dependencia bloqueante:</span>
                        <span>No puedo presentar el escrito hasta recibir el poder notarial registrado de Lima</span>
                    </div>
                    <div class="task-next-action">
                        <span>Siguiente acción:</span>
                        <strong>Llamar a Estudio Torres para verificar salida de la Notaría 14</strong>
                    </div>
                </div>

                <!-- Equipo: Responsable + Colaboradoras -->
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

                <!-- Porcentaje de avance interactivo -->
                <div class="task-progress-col">
                    <div class="progress-meta">
                        <span>Avance</span>
                        <span>60%</span>
                    </div>
                    <div class="progress-bar-wrap">
                        <div class="progress-bar-fill" style="width: 60%; background:#f59e0b;"></div>
                    </div>
                </div>

                <!-- Vencimiento & Prioridad -->
                <div class="task-due-col">
                    <span class="due-date due-urgent">Hoy (17:00)</span>
                    <span class="priority-badge prio-alta">Urgente</span>
                </div>

                <!-- Acciones -->
                <div class="task-actions-col">
                    <button type="button" class="btn-icon-task" title="Ver comentarios y notas" onclick="abrirComentarios('Presentar escrito de contestación')">💬 2</button>
                    <button type="button" class="btn-icon-task" title="Reasignar tarea" onclick="abrirModalReasignar('Presentar escrito de contestación')">🔄</button>
                    <a href="FichaAsunto.aspx?id=A-001" class="btn-icon-task" title="Ver ficha del expediente">📁</a>
                </div>
            </div>

            <!-- TAREA 2: Urgente sin bloqueo -->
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
                    <button type="button" class="btn-icon-task" title="Ver comentarios" onclick="abrirComentarios('Enviar contrapropuesta')">💬 1</button>
                    <button type="button" class="btn-icon-task" title="Reasignar tarea" onclick="abrirModalReasignar('Enviar contrapropuesta')">🔄</button>
                    <a href="FichaAsunto.aspx?id=A-001" class="btn-icon-task" title="Ver ficha del expediente">📁</a>
                </div>
            </div>

            <!-- TAREA 3: Normal -->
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
                    <button type="button" class="btn-icon-task" title="Ver comentarios" onclick="abrirComentarios('Obligaciones México')">💬 0</button>
                    <button type="button" class="btn-icon-task" title="Reasignar tarea" onclick="abrirModalReasignar('Obligaciones México')">🔄</button>
                    <a href="FichaAsunto.aspx?id=A-003" class="btn-icon-task" title="Ver ficha del expediente">📁</a>
                </div>
            </div>

            <!-- TAREA 4: Completada -->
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
                    <button type="button" class="btn-icon-task" title="Ver comentarios">💬 3</button>
                    <a href="FichaAsunto.aspx?id=A-002" class="btn-icon-task">📁</a>
                </div>
            </div>

        </div>
    </div>

    <!-- ================= VISTA 2: TODA LA FIRMA (Para la Abogada Principal) ================= -->
    <div id="view-todafirma" class="view-container">
        <div style="background:#ffffff; border:1px solid #e2e8f0; border-radius:12px; padding:18px 20px; margin-bottom:16px;">
            <div style="display:flex; justify-content:space-between; align-items:center; flex-wrap:wrap; gap:10px;">
                <div style="display:flex; align-items:center; gap:12px;">
                    <select id="fltAbogadaFirma" class="select-filter">
                        <option value="">Todas las abogadas y colaboradoras</option>
                        <option value="A1">Abogada 1 (8 tareas asignadas)</option>
                        <option value="A2">Abogada 2 (6 tareas asignadas)</option>
                        <option value="CO">Colaboradores (4 tareas asignadas)</option>
                    </select>
                    <select id="fltEstadoFirma" class="select-filter">
                        <option value="">Todos los estados</option>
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
        </div>

        <div class="tasks-grid">
            <!-- Tarea asignada a Abogada 2 -->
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
                    <button type="button" class="btn-icon-task" onclick="abrirModalReasignar('Audiencia alimentos')">🔄</button>
                    <a href="FichaAsunto.aspx?id=A-004" class="btn-icon-task">📁</a>
                </div>
            </div>

            <!-- Tarea asignada a Colaborador -->
            <div class="task-card is-blocked">
                <input type="checkbox" class="task-chk" />
                <div class="task-info-col">
                    <div class="task-title-row">
                        <h3 class="task-title">Reingreso de trámite de Devolución de IVA en portal SRI</h3>
                        <a href="FichaAsunto.aspx?id=A-005" class="task-asunto-tag">A-005 · Tributario SRI</a>
                    </div>
                    <div class="task-dependency-banner">
                        <span>⚠️ Dependencia:</span>
                        <span>Esperando cierre de cruce fiscal con el departamento contable del cliente</span>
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
                    <button type="button" class="btn-icon-task" onclick="abrirModalReasignar('Devolución IVA SRI')">🔄</button>
                    <a href="FichaAsunto.aspx?id=A-005" class="btn-icon-task">📁</a>
                </div>
            </div>
        </div>
    </div>

    <!-- ================= VISTA 3: PLANTILLAS Y REQUISITOS POR TRÁMITE (Requisito 2.3) ================= -->
    <div id="view-plantillas" class="view-container">
        <div class="template-panel">
            <div class="template-header">
                <div>
                    <h2>Listas de pasos y requisitos editables por tipo de trámite</h2>
                    <p style="font-size:0.84rem; color:#64748b; margin:0;">
                        Estandariza los requisitos de trámites frecuentes para que el equipo no olvide ningún paso reglamentario.
                    </p>
                </div>
                <button type="button" class="btn-action-primary" onclick="agregarNuevoPaso()">
                    ＋ Agregar paso a la plantilla
                </button>
            </div>

            <div class="template-selector-wrap">
                <label style="font-size:0.84rem; font-weight:700; color:#0f172a;">Seleccionar plantilla de trámite:</label>
                <select id="selPlantillaTramite" class="select-filter" onchange="cambiarPlantilla(this.value)">
                    <option value="sas">Cancelación / Disolución de una S.A.S. (Superintendencia de Compañías)</option>
                    <option value="iva">Devolución de IVA a Exportadores / Tercera Edad (SRI)</option>
                    <option value="arriendo">Contrato de Arrendamiento Internacional con Homologación</option>
                    <option value="poder">Poder Notarial Apostillado Multipaís</option>
                </select>
                <button type="button" class="btn-action-secondary" onclick="aplicarPlantillaAAsunto()">
                    ⚡ Aplicar esta lista a un asunto nuevo
                </button>
            </div>

            <div id="contenedorPasos" class="steps-timeline">
                <!-- Se llena dinámicamente con JS -->
            </div>
        </div>
    </div>

</div>

<!-- ================= MODAL 1: REASIGNACIÓN POR AUSENCIA SIN PERDER HISTORIAL (Requisito 2.3) ================= -->
<div id="modalReasignar" class="legal-modal-overlay">
    <div class="legal-modal-card">
        <div class="legal-modal-header">
            <h3>Reasignar Tareas por Ausencia o Transición</h3>
            <button type="button" class="legal-modal-close" onclick="cerrarModalReasignar()">&times;</button>
        </div>
        <div class="legal-modal-body">
            <div style="background:#eff6ff; border:1px solid #bfdbfe; border-radius:8px; padding:12px; margin-bottom:16px; font-size:0.8rem; color:#1e40af;">
                ℹ️ <strong>Auditoría garantizada:</strong> Al reasignar, todo el historial de actuaciones previas, notas, bitácora y colaboradoras se mantiene intacto. El sistema registrará el cambio de titular con fecha y motivo.
            </div>

            <div class="form-row">
                <label>Abogada actual que se ausenta o deja la firma:</label>
                <select id="selAbogadaOrigen" class="select-filter" style="width:100% !important;">
                    <option value="Abogada 1">Abogada 1 (8 tareas pendientes)</option>
                    <option value="Abogada 2">Abogada 2 (6 tareas pendientes)</option>
                    <option value="Colaborador">Colaboradores (4 tareas pendientes)</option>
                </select>
            </div>

            <div class="form-row">
                <label>Alcance de la reasignación:</label>
                <select id="selAlcanceReasig" class="select-filter" style="width:100% !important;">
                    <option value="todas">Todas las tareas activas de esta profesional</option>
                    <option value="solo_hoy">Solo las tareas que vencen esta semana</option>
                    <option value="especifica">Solo la tarea seleccionada actualmente</option>
                </select>
            </div>

            <div class="form-row">
                <label>Nueva abogada responsable titular:</label>
                <select id="selAbogadaDestino" class="select-filter" style="width:100% !important;">
                    <option value="Abogada 2">Abogada 2</option>
                    <option value="Abogada 1">Abogada 1</option>
                    <option value="Colaborador">Colaboradores</option>
                </select>
            </div>

            <div class="form-row">
                <label>Motivo de la reasignación (quedará en la bitácora):</label>
                <input type="text" id="txtMotivoReasig" class="form-input" placeholder="Ej: Vacaciones del 10 al 20 de nov / Licencia médica / Transición de cartera" />
            </div>
        </div>
        <div class="legal-modal-footer">
            <button type="button" class="btn-action-secondary" onclick="cerrarModalReasignar()">Cancelar</button>
            <button type="button" class="btn-action-primary" onclick="confirmarReasignacion()">🔄 Confirmar reasignación segura</button>
        </div>
    </div>
</div>

<!-- ================= MODAL 2: NUEVA TAREA (Requisito 2.3: todos los campos) ================= -->
<div id="modalNuevaTarea" class="legal-modal-overlay">
    <div class="legal-modal-card" style="max-width:640px;">
        <div class="legal-modal-header">
            <h3>Nueva Tarea o Pendiente</h3>
            <button type="button" class="legal-modal-close" onclick="cerrarModalNuevaTarea()">&times;</button>
        </div>
        <div class="legal-modal-body">
            <div class="form-row">
                <label>Título de la tarea:</label>
                <input type="text" id="txtTareaTitulo" class="form-input" placeholder="Ej: Redactar escrito de descargo / Liquidar tasa judicial" />
            </div>

            <div style="display:grid; grid-template-columns:1fr 1fr; gap:12px;">
                <div class="form-row">
                    <label>Asunto o Expediente vinculado:</label>
                    <select id="selTareaAsunto" class="select-filter" style="width:100% !important;">
                        <option value="A-001">A-001 · Arrendamiento (Nipponflex - Perú)</option>
                        <option value="A-002">A-002 · Poderes (Nipponflex - Chile)</option>
                        <option value="A-004">A-004 · Juicio de alimentos (Mendoza - Ecuador)</option>
                        <option value="A-005">A-005 · Devolución IVA (Cliente Local)</option>
                    </select>
                </div>

                <div class="form-row">
                    <label>Responsable titular:</label>
                    <select id="selTareaResponsable" class="select-filter" style="width:100% !important;">
                        <option value="Abogada 1">Abogada 1</option>
                        <option value="Abogada 2">Abogada 2</option>
                        <option value="Colaborador">Colaborador</option>
                    </select>
                </div>
            </div>

            <div style="display:grid; grid-template-columns:1fr 1fr; gap:12px;">
                <div class="form-row">
                    <label>Colaboradoras de apoyo:</label>
                    <input type="text" id="txtTareaColabs" class="form-input" placeholder="Ej: Abogada 2, Colaborador" />
                </div>

                <div class="form-row">
                    <label>Fecha y hora límite:</label>
                    <input type="date" id="txtTareaFecha" class="form-input" value="2026-11-10" />
                </div>
            </div>

            <div style="display:grid; grid-template-columns:1fr 1fr; gap:12px;">
                <div class="form-row">
                    <label>Prioridad:</label>
                    <select id="selTareaPrioridad" class="select-filter" style="width:100% !important;">
                        <option value="alta">Alta / Urgente</option>
                        <option value="media">Media</option>
                        <option value="baja">Baja</option>
                    </select>
                </div>

                <div class="form-row">
                    <label>Porcentaje inicial de avance:</label>
                    <select id="selTareaAvance" class="select-filter" style="width:100% !important;">
                        <option value="0">0% - Por iniciar</option>
                        <option value="25">25% - En recopilación</option>
                        <option value="50">50% - En borrador</option>
                        <option value="75">75% - En revisión interna</option>
                    </select>
                </div>
            </div>

            <div class="form-row">
                <label style="color:#b45309;">⚠️ Dependencia (“No puedo realizar esta tarea hasta que...”):</label>
                <input type="text" id="txtTareaDependencia" class="form-input" placeholder="Ej: No puedo presentar el escrito hasta recibir el poder notarial registrado" />
            </div>

            <div class="form-row">
                <label>Siguiente acción inmediata:</label>
                <input type="text" id="txtTareaSiguienteAccion" class="form-input" placeholder="Ej: Llamar al cliente para solicitar firma del poder" />
            </div>

            <div class="form-row">
                <label>Comentarios / Instrucciones de trabajo:</label>
                <textarea id="txtTareaComentarios" class="form-input" rows="2" placeholder="Notas internas para el equipo ejecutor..."></textarea>
            </div>
        </div>
        <div class="legal-modal-footer">
            <button type="button" class="btn-action-secondary" onclick="cerrarModalNuevaTarea()">Cancelar</button>
            <button type="button" class="btn-action-primary" onclick="guardarNuevaTarea()">＋ Crear tarea con dependencias</button>
        </div>
    </div>
</div>

<script>
    // Navegación de vistas: Mi Día / Toda la firma / Plantillas
    function activarVista(vistaId) {
        var pills = document.querySelectorAll('#taskViewPills .view-pill');
        var vistas = document.querySelectorAll('.view-container');

        for (var i = 0; i < pills.length; i++) {
            if (pills[i].getAttribute('data-view') === vistaId) pills[i].classList.add('active');
            else pills[i].classList.remove('active');
        }
        for (var j = 0; j < vistas.length; j++) {
            if (vistas[j].id === vistaId) vistas[j].classList.add('active');
            else vistas[j].classList.remove('active');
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

    // Plantillas de trámites editables (Requisito 2.3)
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
                '    <strong style="color:#0f172a; font-size:0.88rem;">' + p.titulo + '</strong>' +
                '    <div style="font-size:0.76rem; color:#64748b; margin-top:2px;">Requisito clave: <em>' + p.requisito + '</em> · Sugerido a: ' + p.responsable + '</div>' +
                '  </div>' +
                '</div>' +
                '<div style="display:flex; gap:6px;">' +
                '  <button type="button" class="btn-action-secondary" style="padding:4px 8px; font-size:0.75rem;" onclick="editarPaso(' + i + ')">✏️ Editar</button>' +
                '  <button type="button" class="btn-action-secondary" style="padding:4px 8px; font-size:0.75rem; color:#dc2626;" onclick="eliminarPaso(' + i + ')">✕</button>' +
                '</div>';
            container.appendChild(div);
        }
    }

    function cambiarPlantilla(tipo) {
        renderPlantilla(tipo);
    }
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
        alert("Paso agregado exitosamente a la plantilla.");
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
        alert("Se han generado las tareas automáticas del trámite '" + tipo + "' vinculadas al expediente seleccionado.");
        activarVista('view-midia');
    }

    // Modales de Reasignación y Nueva Tarea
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
        var motivo = document.getElementById('txtMotivoReasig').value || "Ausencia temporal";
        alert("Tareas reasignadas exitosamente de " + orig + " a " + dest + ".\nMotivo registrado en bitácora: " + motivo + "\nHistorial y colaboradoras conservadas sin alteración.");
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
        var dep = document.getElementById('txtTareaDependencia').value.trim();
        var resp = document.getElementById('selTareaResponsable').value;
        alert("Tarea '" + tit + "' creada con éxito asignada a " + resp + (dep ? " con dependencia bloqueante registrada." : "."));
        cerrarModalNuevaTarea();
    }

    function abrirComentarios(tarea) {
        alert("Comentarios e historial de '" + tarea + "':\n- 08 Nov: Se revisó primer borrador (Abogada 1)\n- 07 Nov: Llamada de coordinación (Abogada 2)");
    }
</script>
</asp:Content>
