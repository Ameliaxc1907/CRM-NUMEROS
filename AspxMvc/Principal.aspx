<%@ Page Title="" Language="C#" MasterPageFile="~/Site1.Master" AutoEventWireup="true" CodeBehind="Principal.aspx.cs" Inherits="AspxMvc.Principal" %>

<asp:Content ID="Content1" ContentPlaceHolderID="head" runat="server">
    <script src="https://cdn.jsdelivr.net/npm/chart.js"></script>
    <style>
        /* Contenedor Principal */
        .dashboard-container {
            padding: 20px;
            max-width: 1200px;
            margin: 0 auto;
        }

        .dashboard-title {
            font-size: 1.8rem;
            font-weight: 700;
            color: #1e293b;
            margin-bottom: 25px;
        }

        .dashboard-topbar {
            display: flex;
            justify-content: space-between;
            align-items: flex-start;
            gap: 16px;
            margin-bottom: 18px;
        }

        .dashboard-title-block {
            min-width: 260px;
        }

        .quick-action-bar {
            display: flex;
            gap: 10px;
            flex-wrap: wrap;
            justify-content: flex-end;
        }

        .quick-action-link {
            display: inline-flex;
            align-items: center;
            gap: 8px;
            min-height: 38px;
            padding: 8px 14px;
            border-radius: 8px;
            background: #ffffff;
            border: 1px solid #cbd5e1;
            color: #0f172a;
            font-size: 13px;
            font-weight: 800;
            text-decoration: none;
            box-shadow: 0 2px 8px rgba(15, 23, 42, 0.06);
        }

            .quick-action-link.primary {
                background: #1d4ed8;
                border-color: #1d4ed8;
                color: #ffffff;
            }

            .quick-action-link:hover {
                background: #e0f2fe;
                color: #075985;
                text-decoration: none;
            }

            .quick-action-link.primary:hover {
                background: #1e40af;
                color: #ffffff;
            }

        .commercial-summary-grid {
            display: grid;
            grid-template-columns: repeat(3, minmax(0, 1fr));
            gap: 14px;
            margin-bottom: 18px;
        }

        .commercial-summary-card {
            background: #ffffff;
            border: 1px solid #dbe3ee;
            border-left: 5px solid #1d4ed8;
            border-radius: 8px;
            padding: 14px;
            min-height: 88px;
            box-shadow: 0 4px 12px rgba(15, 23, 42, 0.05);
        }

            .commercial-summary-card.warning {
                border-left-color: #d97706;
            }

            .commercial-summary-card.success {
                border-left-color: #059669;
            }

        .summary-label {
            display: block;
            color: #64748b;
            font-size: 12px;
            font-weight: 800;
            text-transform: uppercase;
        }

        .summary-value {
            display: block;
            color: #0f172a;
            font-size: 24px;
            font-weight: 900;
            margin-top: 8px;
        }

        .summary-help {
            display: block;
            color: #64748b;
            font-size: 12px;
            margin-top: 4px;
        }

        .dashboard-analytics-grid {
            display: grid;
            grid-template-columns: minmax(0, 1.7fr) minmax(280px, 0.9fr);
            gap: 16px;
            margin-bottom: 18px;
        }

        .dashboard-chart-panel {
            background: #ffffff;
            border: 1px solid #dbe3ee;
            border-radius: 8px;
            padding: 16px;
            min-width: 0;
            box-shadow: 0 10px 24px rgba(15, 23, 42, 0.07);
        }

        .dashboard-chart-panel.emphasis {
            border-top: 4px solid #087f8c;
        }

        .dashboard-chart-header {
            display: flex;
            align-items: flex-start;
            justify-content: space-between;
            gap: 12px;
            margin-bottom: 10px;
        }

        .dashboard-chart-title {
            display: block;
            color: #0f172a;
            font-size: 14px;
            font-weight: 900;
            text-transform: uppercase;
        }

        .dashboard-chart-subtitle {
            display: block;
            color: #64748b;
            font-size: 12px;
            margin-top: 4px;
        }

        .dashboard-detail-grid {
            display: grid;
            grid-template-columns: repeat(2, minmax(0, 1fr));
            gap: 16px;
            margin-bottom: 18px;
        }

        .dashboard-work-grid {
            display: grid;
            grid-template-columns: minmax(0, 1.45fr) minmax(300px, 0.8fr);
            gap: 16px;
            margin-bottom: 18px;
        }

        .priority-grid {
            border: 0;
            font-size: 12px;
        }

        .priority-grid .rgHeader {
            background: #f8fafc;
            color: #334155;
            font-size: 11px;
            font-weight: 900;
            text-transform: uppercase;
        }

        .priority-grid .rgRow td,
        .priority-grid .rgAltRow td {
            border-color: #e2e8f0;
            color: #0f172a;
            vertical-align: middle;
        }

        .priority-grid .rgAltRow {
            background: #f8fafc;
        }

        /* Grid System */
        .dashboard-grid {
            display: grid;
            grid-template-columns: repeat(3, 1fr);
            gap: 16px;
            margin-bottom: 18px;
        }

        /* Estilo Base de Tarjetas */
        .card {
            background: rgba(255, 255, 255, 0.7);
            backdrop-filter: blur(10px);
            border: 1px solid rgba(255, 255, 255, 0.5);
            border-radius: 8px;
            padding: 20px;
            box-shadow: 0 8px 32px rgba(0, 0, 0, 0.05);
            transition: transform 0.3s ease;
        }

            .card:hover {
                transform: translateY(-5px);
            }

        /* Tarjetas de Estadísticas */
        .stat-card {
            display: flex;
            align-items: center;
            gap: 15px;
            position: relative;
        }

        .card-icon {
            width: 50px;
            height: 50px;
            border-radius: 12px;
            background: #fdf2f2;
            color: #f43f5e;
            display: flex;
            align-items: center;
            justify-content: center;
            font-size: 1.5rem;
        }

            .card-icon.blue {
                background: #eff6ff;
                color: #3b82f6;
            }

            .card-icon.purple {
                background: #f5f3ff;
                color: #8b5cf6;
            }

        .card-label {
            display: block;
            color: #64748b;
            font-size: 0.85rem;
            font-weight: 500;
        }

        .card-value {
            display: block;
            font-size: 1.5rem;
            font-weight: 700;
            color: #1e293b;
        }

        .card-trend {
            position: absolute;
            top: 15px;
            right: 15px;
            font-size: 0.75rem;
            padding: 2px 8px;
            border-radius: 20px;
            background: #f1f5f9;
        }

            .card-trend.positive {
                color: #10b981;
                background: #ecfdf5;
            }

        /* Tarjetas Grandes */
        .main-card {
            grid-column: span 2;
        }

        .card-header {
            display: flex;
            justify-content: space-between;
            align-items: center;
            margin-bottom: 20px;
        }

        .btn-view-all {
            background: none;
            border: 1px solid #e2e8f0;
            padding: 5px 12px;
            border-radius: 8px;
            font-size: 0.8rem;
            cursor: pointer;
        }

        /* Acciones Rápidas */
        .quick-actions {
            display: flex;
            flex-direction: column;
            gap: 10px;
            margin-top: 15px;
        }

        .action-item {
            padding: 12px;
            border-radius: 12px;
            border: none;
            background: white;
            text-align: left;
            display: flex;
            align-items: center;
            gap: 10px;
            cursor: pointer;
            font-weight: 500;
            color: #475569;
            box-shadow: 0 2px 4px rgba(0,0,0,0.02);
        }

            .action-item:hover {
                background: #6366f1;
                color: white;
            }

        /* Responsive */
        @media (max-width: 768px) {
            .dashboard-topbar {
                flex-direction: column;
            }

            .quick-action-bar {
                justify-content: flex-start;
            }

            .commercial-summary-grid {
                grid-template-columns: 1fr;
            }

            .dashboard-work-grid,
            .dashboard-analytics-grid,
            .dashboard-detail-grid {
                grid-template-columns: 1fr;
            }

            .dashboard-grid {
                grid-template-columns: 1fr;
                grid-template-rows: auto;
            }

            .main-card {
                grid-column: span 1;
            }
        }
    </style>
    <style>
        /* Ocultamos el checkbox */
        .toggle-checkbox {
            display: none;
        }

        /* El Label que actúa como botón */
        .label-trigger {
            display: inline-flex;
            align-items: center;
            gap: 8px;
            margin-top: 5px;
            font-size: 0.85rem;
            color: #2563eb; /* Azul moderno */
            cursor: pointer;
            transition: all 0.2s ease;
            user-select: none;
        }

            .label-trigger:hover {
                color: #1d4ed8;
                text-decoration: underline;
            }

        /* Icono de flecha minimalista con CSS puro */
        .arrow-icon {
            width: 8px;
            height: 8px;
            border-right: 2px solid currentColor;
            border-bottom: 2px solid currentColor;
            transform: rotate(45deg);
            transition: transform 0.3s cubic-bezier(0.4, 0, 0.2, 1);
            display: inline-block;
            margin-bottom: 3px;
        }

        /* Panel de contenido */
        .content-panel {
            max-height: 0;
            overflow: hidden;
            transition: max-height 0.4s ease-out, opacity 0.3s ease;
            opacity: 0;
            background: #fdfdfd;
            border-left: 3px solid #2563eb;
            margin-top: 5px;
        }

        .inner-content {
            padding: 10px 15px;
            font-size: 0.9rem;
            color: #4b5563;
            line-height: 1.5;
        }

        /* Lógica de apertura */
        .toggle-checkbox:checked ~ .content-panel {
            max-height: 500px; /* Suficiente para el texto */
            opacity: 1;
        }

        .toggle-checkbox:checked ~ .label-trigger .arrow-icon {
            transform: rotate(-135deg); /* Gira la flecha hacia arriba */
            margin-bottom: -2px;
        }
    </style>
    <style>
        .dashboard-wrapper {
            display: grid;
            grid-template-columns: 1fr 550px;
            gap: 20px;
            padding: 20px;
            background-color: #f4f7f6;
        }

        .todo-panel {
            background: #ffffff;
            border-radius: 8px;
            border: 1px solid #e0e0e0;
            display: flex;
            flex-direction: column;
            height: 750px;
        }

        .calendar-section {
            background: #ffffff;
            border-radius: 8px;
            border: 1px solid #ddd;
            padding: 10px;
            box-shadow: 0 4px 10px rgba(0,0,0,0.05);
        }

        .todo-header {
            padding: 15px;
            background: #007bff;
            color: white;
            border-radius: 8px 8px 0 0;
            display: flex;
            justify-content: space-between;
            align-items: center;
        }

        .todo-list-container {
            flex-grow: 1;
            overflow-y: auto;
            padding: 10px;
        }

        .todo-card {
            background: #fff;
            border: 1px solid #eee;
            border-left: 4px solid #28a745;
            padding: 10px;
            margin-bottom: 10px;
            border-radius: 4px;
            transition: transform 0.2s;
        }

            .todo-card.completed {
                opacity: 0.6;
                border-left-color: #6c757d;
            }

        .label-mini {
            font-size: 10px;
            font-weight: bold;
            color: #999;
            text-transform: uppercase;
            display: block;
        }

        /* Estilos Formulario Avanzado */
        .my-advanced-form {
            padding: 15px;
            width: 400px;
        }

        .field-group {
            margin-bottom: 10px;
        }

        .field-label {
            font-weight: bold;
            display: block;
            margin-bottom: 3px;
            font-size: 12px;
        }

        .time-grid {
            display: grid;
            grid-template-columns: 1fr 1fr;
            gap: 10px;
        }

        .dashboard-ops-grid {
            display: grid;
            grid-template-columns: repeat(4, minmax(0, 1fr));
            gap: 14px;
            margin-top: 18px;
        }

        .ops-card {
            background: #ffffff;
            border: 1px solid #e2e8f0;
            border-radius: 8px;
            padding: 14px;
            min-height: 78px;
        }

        .ops-label {
            display: block;
            color: #64748b;
            font-size: 12px;
            font-weight: 700;
            text-transform: uppercase;
        }

        .ops-value {
            display: block;
            color: #0f172a;
            font-size: 26px;
            font-weight: 800;
            margin-top: 6px;
        }

        .task-create-panel {
            padding: 14px;
            background: #f8fafc;
            border-bottom: 1px solid #e2e8f0;
        }

        .task-create-grid {
            display: grid;
            grid-template-columns: 1.5fr 1fr 1fr;
            gap: 10px;
            align-items: end;
        }

        .announcement-list {
            padding: 15px;
        }

        .announcement-item {
            border-bottom: 1px solid #e2e8f0;
            padding: 10px 0;
        }

        .announcement-title {
            font-weight: 800;
            color: #0f172a;
        }

        .announcement-meta {
            color: #64748b;
            font-size: 12px;
        }

        @media (max-width: 900px) {
            .dashboard-ops-grid,
            .task-create-grid {
                grid-template-columns: 1fr;
            }
        }
        /* Ocultar detalles por defecto */
        .task-details {
            display: none;
            margin-top: 10px;
            padding-top: 10px;
            border-top: 1px dashed #eee;
        }

        /* Estilo para el asunto clickable */
        .todo-header-row {
            display: flex;
            align-items: center;
            gap: 8px;
            cursor: pointer;
        }

            /* Indicador visual de que se puede desplegar */
            .todo-header-row::after {
                content: '▼';
                font-size: 10px;
                color: #ccc;
                margin-left: auto;
            }

            .todo-header-row.is-open::after {
                content: '▲';
                color: #007bff;
            }
    </style>

    <style>
        /* Dashboard general compacto basado en gráficos */
        .dashboard-container.x-dashboard-container {
            width: 100%;
            max-width: none;
            margin: 0;
            padding: 18px 22px 26px;
            box-sizing: border-box;
        }

        .x-dashboard-hidden {
            display: none !important;
        }

        .x-dashboard-hero {
            display: flex;
            align-items: center;
            justify-content: space-between;
            gap: 16px;
            padding: 18px 20px;
            margin-bottom: 14px;
            border-radius: 16px;
            border: 1px solid #dbeafe;
            border-top: 4px solid #1d4ed8;
            background:
                radial-gradient(circle at top right, rgba(29, 78, 216, .13), transparent 30%),
                linear-gradient(135deg, #ffffff 0%, #f8fbff 62%, #eef6ff 100%);
            box-shadow: 0 12px 30px rgba(15, 23, 42, .07);
        }

        .x-dashboard-hero h1 {
            margin: 0;
            color: #0b3352;
            font-size: clamp(1.45rem, 2vw, 2rem);
            font-weight: 950;
            letter-spacing: -.035em;
        }

        .x-dashboard-hero p {
            margin: 6px 0 0;
            color: #64748b;
            font-size: .88rem;
            line-height: 1.45;
        }

        .x-hero-pill {
            display: inline-flex;
            align-items: center;
            gap: 8px;
            min-height: 36px;
            padding: 0 14px;
            border-radius: 999px;
            border: 1px solid #bfdbfe;
            background: #eff6ff;
            color: #1d4ed8;
            font-size: .78rem;
            font-weight: 900;
            text-transform: uppercase;
            letter-spacing: .04em;
            white-space: nowrap;
        }

        .x-chart-grid {
            display: grid;
            grid-template-columns: repeat(12, minmax(0, 1fr));
            gap: 14px;
            align-items: stretch;
        }

        .x-panel {
            position: relative;
            min-width: 0;
            min-height: 260px;
            padding: 14px 16px;
            border-radius: 16px;
            border: 1px solid #dbe3ee;
            background: rgba(255,255,255,.96);
            box-shadow: 0 10px 24px rgba(15, 23, 42, .055);
            overflow: hidden;
        }

        .x-panel::before {
            content: "";
            position: absolute;
            inset: 0 auto auto 0;
            height: 3px;
            width: 100%;
            background: linear-gradient(90deg, #1d4ed8, #0ea5e9, #6366f1);
        }

        .x-panel.x-danger::before { background: linear-gradient(90deg, #dc2626, #f97316); }
        .x-panel.x-warning::before { background: linear-gradient(90deg, #f59e0b, #f97316); }
        .x-panel.x-success::before { background: linear-gradient(90deg, #16a34a, #0ea5e9); }

        .x-panel-header {
            display: flex;
            align-items: flex-start;
            justify-content: space-between;
            gap: 10px;
            margin-bottom: 8px;
        }

        .x-panel-title {
            display: block;
            color: #0f172a;
            font-size: .88rem;
            font-weight: 950;
            letter-spacing: -.01em;
        }

        .x-panel-subtitle {
            display: block;
            margin-top: 3px;
            color: #64748b;
            font-size: .74rem;
            line-height: 1.35;
        }

        .x-panel-link,
        .x-panel-link:visited {
            color: #1d4ed8;
            font-size: .76rem;
            font-weight: 900;
            text-decoration: none;
            white-space: nowrap;
        }

        .x-chart-box {
            position: relative;
            height: 205px;
        }

        .x-chart-box.x-short { height: 180px; }
        .x-chart-box.x-tall { height: 250px; }
        .x-chart-box.x-wide { height: 270px; }

        .x-span-3 { grid-column: span 3; }
        .x-span-4 { grid-column: span 4; }
        .x-span-5 { grid-column: span 5; }
        .x-span-6 { grid-column: span 6; }
        .x-span-7 { grid-column: span 7; }
        .x-span-8 { grid-column: span 8; }
        .x-span-12 { grid-column: span 12; }

        .x-priority-panel {
            min-height: auto;
            padding-bottom: 10px;
        }

        .x-priority-wrap {
            max-height: 235px;
            overflow: auto;
            border: 1px solid #e2e8f0;
            border-radius: 12px;
        }

        .x-priority-wrap .priority-grid,
        .x-priority-wrap .RadGrid {
            font-size: 11px;
        }

        .x-priority-wrap .rgHeader,
        .x-priority-wrap th {
            position: sticky;
            top: 0;
            z-index: 2;
        }

        .x-mini-note {
            display: inline-flex;
            align-items: center;
            gap: 6px;
            color: #64748b;
            font-size: .72rem;
            font-weight: 800;
        }

        @media (max-width: 1280px) {
            .x-span-3 { grid-column: span 6; }
            .x-span-4 { grid-column: span 6; }
            .x-span-5, .x-span-6, .x-span-7, .x-span-8 { grid-column: span 12; }
            .x-chart-box.x-wide { height: 240px; }
        }

        @media (max-width: 760px) {
            .dashboard-container.x-dashboard-container { padding: 12px; }
            .x-dashboard-hero { flex-direction: column; align-items: flex-start; }
            .x-chart-grid { grid-template-columns: 1fr; }
            .x-span-3, .x-span-4, .x-span-5, .x-span-6, .x-span-7, .x-span-8, .x-span-12 { grid-column: span 1; }
            .x-chart-box, .x-chart-box.x-short, .x-chart-box.x-tall, .x-chart-box.x-wide { height: 230px; }
        }
    </style>
</asp:Content>
<asp:Content ID="Content2" ContentPlaceHolderID="MainContent" runat="server">

    <asp:Panel ID="Panel1" runat="server">
        <%-- <div style=" height: 50px"></div>--%>
        <div class="dashboard-container x-dashboard-container">
            <div class="x-dashboard-hidden">
                <div id="quickActionBar" runat="server" class="quick-action-bar" aria-label="Acciones rápidas comerciales"></div>
                <span id="lblResumen1Titulo" runat="server"></span>
                <span id="lblResumen1Ayuda" runat="server"></span>
                <span id="lblResumen2Titulo" runat="server"></span>
                <span id="lblResumen2Ayuda" runat="server"></span>
                <span id="lblResumen3Titulo" runat="server"></span>
                <span id="lblResumen3Ayuda" runat="server"></span>
                <asp:Label ID="lblVentasMes" runat="server" Text="$ 0.00"></asp:Label>
                <asp:Label ID="lblClientesNuevos" runat="server" Text="0"></asp:Label>
                <asp:Label ID="lblVentasPorCerrar" runat="server" Text="0"></asp:Label>
                <asp:LinkButton ID="LinkButton1" runat="server" OnClick="LinkButton1_Click">LinkButton</asp:LinkButton>
                <asp:LinkButton ID="LinkButton2" runat="server" OnClick="LinkButton2_Click">LinkButton</asp:LinkButton>
                <asp:LinkButton ID="LinkButton3" runat="server" OnClick="LinkButton3_Click">LinkButton</asp:LinkButton>
                <asp:Label ID="lblValor1" runat="server" Text="0"></asp:Label>
                <asp:Label ID="lblValor2" runat="server" Text="0"></asp:Label>
                <asp:Label ID="lblValor3" runat="server" Text="0"></asp:Label>
                <asp:Label ID="lblTipo1" runat="server" Text="FLUJO"></asp:Label>
                <asp:Label ID="lblTipo2" runat="server" Text="VENTAS"></asp:Label>
                <asp:Label ID="lblTipo3" runat="server" Text="TAREAS"></asp:Label>
                <asp:Label ID="lblPendientesCriticos" runat="server" Text="0"></asp:Label>
                <asp:Label ID="lblElementosVencidos" runat="server" Text="0"></asp:Label>
                <asp:Label ID="lblProcesosSinGestionar" runat="server" Text="0"></asp:Label>
                <asp:LinkButton ID="lnkAlertasAnuncios" runat="server" OnClick="lnkAlertasAnuncios_Click">0</asp:LinkButton>
                <asp:Label ID="lblProcesosCurso" runat="server" Text="0"></asp:Label>
                <asp:Label ID="lblProcesosFinalizados" runat="server" Text="0"></asp:Label>
                <asp:Label ID="lblTareasHoy" runat="server" Text="0"></asp:Label>
                <asp:Label ID="lblTareasVencidas" runat="server" Text="0"></asp:Label>
            </div>

            <div class="x-dashboard-hero">
                <div>
                    <h1><asp:Label ID="lblTitulo" runat="server"></asp:Label><asp:Label ID="lblTipo" runat="server" Visible="False"></asp:Label></h1>
                    <p>Dashboard visual por perfil: gráficos, prioridades y pendientes accionables para decidir a quién atender primero.</p>
                </div>
                <span class="x-hero-pill">Vista priorizada</span>
            </div>

            <div class="x-chart-grid">
                <div class="x-panel x-span-3 x-danger">
                    <div class="x-panel-header">
                        <div>
                            <span id="lblRiesgoTitulo" runat="server" class="x-panel-title">Riesgo de atención</span>
                            <span id="lblRiesgoSubtitulo" runat="server" class="x-panel-subtitle">Vencidos, vencen hoy y pendientes.</span>
                        </div>
                    </div>
                    <div class="x-chart-box x-short"><canvas id="chartRiesgoJs"></canvas></div>
                </div>

                <div class="x-panel x-span-3">
                    <div class="x-panel-header">
                        <div>
                            <span id="lblCargaOperativaTitulo" runat="server" class="x-panel-title">Carga operativa</span>
                            <span id="lblCargaOperativaSubtitulo" runat="server" class="x-panel-subtitle">Distribución actual por flujo, ventas, tareas y alertas.</span>
                        </div>
                    </div>
                    <div class="x-chart-box x-short"><canvas id="chartCargaOperativaJs"></canvas></div>
                </div>

                <div class="x-panel x-span-3 x-warning">
                    <div class="x-panel-header">
                        <div>
                            <span id="lblTareasMensajesTitulo" runat="server" class="x-panel-title">Tareas y mensajes</span>
                            <span id="lblTareasMensajesSubtitulo" runat="server" class="x-panel-subtitle">Pendientes internos que requieren revisión.</span>
                        </div>
                    </div>
                    <div class="x-chart-box x-short"><canvas id="chartTareasMensajesJs"></canvas></div>
                </div>

                <div class="x-panel x-span-3 x-success">
                    <div class="x-panel-header">
                        <div>
                            <span id="lblEmbudoTitulo" runat="server" class="x-panel-title">Embudo comercial</span>
                            <span id="lblEmbudoSubtitulo" runat="server" class="x-panel-subtitle">Estado de oportunidades desde cotización hasta cierre.</span>
                        </div>
                    </div>
                    <div class="x-chart-box x-short"><canvas id="chartEmbudoJs"></canvas></div>
                </div>

                <div class="x-panel x-span-4">
                    <div class="x-panel-header">
                        <div>
                            <span id="lblResumenOperativoTitulo" runat="server" class="x-panel-title">Resumen operativo</span>
                            <span id="lblResumenOperativoSubtitulo" runat="server" class="x-panel-subtitle">Lectura radial del estado actual del usuario o módulo.</span>
                        </div>
                    </div>
                    <div class="x-chart-box x-tall"><canvas id="chartResumenRadarJs"></canvas></div>
                </div>

                <div class="x-panel x-span-8">
                    <div class="x-panel-header">
                        <div>
                            <span id="lblVentasAnioTitulo" runat="server" class="x-panel-title">Ventas del año</span>
                            <span id="lblVentasAnioSubtitulo" runat="server" class="x-panel-subtitle">Tendencia mensual para detectar meses fuertes y caídas.</span>
                        </div>
                    </div>
                    <div class="x-chart-box x-wide"><canvas id="chartVentasMensualesJs"></canvas></div>
                </div>

                <div class="x-panel x-span-6">
                    <div class="x-panel-header">
                        <div>
                            <span id="lblServiciosTopTitulo" runat="server" class="x-panel-title">Servicios con más movimiento</span>
                            <span id="lblServiciosTopSubtitulo" runat="server" class="x-panel-subtitle">Ranking de servicios con más actividad en los últimos 6 meses.</span>
                        </div>
                    </div>
                    <div class="x-chart-box x-tall"><canvas id="chartServiciosTopJs"></canvas></div>
                </div>

                <div class="x-panel x-span-6">
                    <div class="x-panel-header">
                        <div>
                            <span id="lblMapaPendientesTitulo" runat="server" class="x-panel-title">Mapa de pendientes</span>
                            <span id="lblMapaPendientesSubtitulo" runat="server" class="x-panel-subtitle">Vista comparativa para ubicar cuellos de botella.</span>
                        </div>
                    </div>
                    <div class="x-chart-box x-tall"><canvas id="chartPendientesComparativoJs"></canvas></div>
                </div>

                <div class="x-panel x-span-12 x-priority-panel">
                    <div class="x-panel-header">
                        <div>
                            <span id="lblPendientesTitulo" runat="server" class="x-panel-title">Pendientes prioritarios</span>
                            <span id="lblPendientesSubtitulo" runat="server" class="x-panel-subtitle">Listado accionable ordenado por riesgo, vencimiento y prioridad.</span>
                        </div>
                        <span class="x-mini-note">Tabla compacta</span>
                    </div>
                    <div class="x-priority-wrap">
                        <telerik:RadGrid ID="gridPendientesPrioritarios" runat="server" AutoGenerateColumns="False" AllowPaging="False"
                            CssClass="priority-grid" GridLines="None" RenderMode="Lightweight" Width="100%">
                            <MasterTableView>
                                <NoRecordsTemplate>
                                    <div style="padding: 14px; color: #64748b; font-weight: 700;">No hay pendientes críticos para mostrar.</div>
                                </NoRecordsTemplate>
                                <Columns>
                                    <telerik:GridBoundColumn DataField="Tipo" HeaderText="Tipo" UniqueName="Tipo" HeaderStyle-Width="80px"></telerik:GridBoundColumn>
                                    <telerik:GridBoundColumn DataField="Pendiente" HeaderText="Pendiente" UniqueName="Pendiente"></telerik:GridBoundColumn>
                                    <telerik:GridBoundColumn DataField="Cliente" HeaderText="Cliente" UniqueName="Cliente"></telerik:GridBoundColumn>
                                    <telerik:GridBoundColumn DataField="FechaLimite" HeaderText="Límite" UniqueName="FechaLimite" HeaderStyle-Width="90px"></telerik:GridBoundColumn>
                                    <telerik:GridBoundColumn DataField="Estado" HeaderText="Estado" UniqueName="Estado" HeaderStyle-Width="105px"></telerik:GridBoundColumn>
                                </Columns>
                            </MasterTableView>
                        </telerik:RadGrid>
                    </div>
                </div>
            </div>
        </div>

        <script>
            (function () {
                var palette = ['#1d4ed8', '#0ea5e9', '#6366f1', '#f59e0b', '#dc2626', '#16a34a', '#64748b', '#8b5cf6'];
                var dangerPalette = ['#dc2626', '#f59e0b', '#1d4ed8', '#16a34a', '#64748b'];
                var dashboardData = {
                    riesgo: <%= ChartRiesgoPendientesJson %>,
                    carga: <%= ChartCargaOperativaJson %>,
                    tareas: <%= ChartTareasMensajesJson %>,
                    embudo: <%= ChartEmbudoComercialJson %>,
                    resumen: <%= ChartResumenOperativoJson %>,
                    ventas: <%= ChartVentasMensualesJson %>,
                    servicios: <%= ChartServiciosTopJson %>
                };

                function safeData(data) {
                    if (!data || !data.labels || !data.values) {
                        return { labels: [], values: [] };
                    }
                    return data;
                }

                function renderChart(id, config) {
                    if (!window.Chart) return;
                    var canvas = document.getElementById(id);
                    if (!canvas) return;
                    window.principalDashboardCharts = window.principalDashboardCharts || {};
                    if (window.principalDashboardCharts[id]) {
                        window.principalDashboardCharts[id].destroy();
                    }
                    window.principalDashboardCharts[id] = new Chart(canvas.getContext('2d'), config);
                }

                function sharedPlugins(showLegend, position) {
                    return {
                        legend: {
                            display: showLegend,
                            position: position || 'bottom',
                            labels: { boxWidth: 10, boxHeight: 10, usePointStyle: true, font: { size: 10, weight: '700' } }
                        },
                        tooltip: {
                            backgroundColor: '#0f172a',
                            padding: 10,
                            titleFont: { weight: '900' },
                            bodyFont: { weight: '700' }
                        }
                    };
                }

                function initPrincipalDashboardCharts() {
                    var riesgo = safeData(dashboardData.riesgo);
                    renderChart('chartRiesgoJs', {
                        type: 'doughnut',
                        data: { labels: riesgo.labels, datasets: [{ data: riesgo.values, backgroundColor: dangerPalette, borderColor: '#ffffff', borderWidth: 2 }] },
                        options: { responsive: true, maintainAspectRatio: false, cutout: '64%', plugins: sharedPlugins(true, 'bottom') }
                    });

                    var carga = safeData(dashboardData.carga);
                    renderChart('chartCargaOperativaJs', {
                        type: 'polarArea',
                        data: { labels: carga.labels, datasets: [{ data: carga.values, backgroundColor: palette.map(function(c){ return c + 'cc'; }), borderColor: '#ffffff', borderWidth: 2 }] },
                        options: { responsive: true, maintainAspectRatio: false, plugins: sharedPlugins(true, 'bottom'), scales: { r: { ticks: { display: false }, grid: { color: '#e2e8f0' } } } }
                    });

                    var tareas = safeData(dashboardData.tareas);
                    renderChart('chartTareasMensajesJs', {
                        type: 'pie',
                        data: { labels: tareas.labels, datasets: [{ data: tareas.values, backgroundColor: ['#1d4ed8', '#dc2626', '#f59e0b', '#64748b'], borderColor: '#ffffff', borderWidth: 2 }] },
                        options: { responsive: true, maintainAspectRatio: false, plugins: sharedPlugins(true, 'bottom') }
                    });

                    var embudo = safeData(dashboardData.embudo);
                    renderChart('chartEmbudoJs', {
                        type: 'doughnut',
                        data: { labels: embudo.labels, datasets: [{ data: embudo.values, backgroundColor: ['#1d4ed8', '#0ea5e9', '#16a34a', '#6366f1', '#f59e0b'], borderColor: '#ffffff', borderWidth: 2 }] },
                        options: { responsive: true, maintainAspectRatio: false, cutout: '55%', plugins: sharedPlugins(true, 'bottom') }
                    });

                    var resumen = safeData(dashboardData.resumen);
                    renderChart('chartResumenRadarJs', {
                        type: 'radar',
                        data: {
                            labels: resumen.labels,
                            datasets: [{
                                label: 'Índice operativo',
                                data: resumen.values,
                                fill: true,
                                backgroundColor: 'rgba(29, 78, 216, .16)',
                                borderColor: '#1d4ed8',
                                pointBackgroundColor: '#0ea5e9',
                                pointBorderColor: '#ffffff',
                                pointHoverBackgroundColor: '#ffffff',
                                pointHoverBorderColor: '#1d4ed8'
                            }]
                        },
                        options: { responsive: true, maintainAspectRatio: false, plugins: sharedPlugins(false), scales: { r: { beginAtZero: true, ticks: { backdropColor: 'transparent', font: { size: 9 } }, angleLines: { color: '#e2e8f0' }, grid: { color: '#e2e8f0' }, pointLabels: { color: '#334155', font: { size: 10, weight: '800' } } } } }
                    });

                    var ventas = safeData(dashboardData.ventas);
                    renderChart('chartVentasMensualesJs', {
                        type: 'line',
                        data: { labels: ventas.labels, datasets: [{ label: 'Valor mensual', data: ventas.values, fill: true, tension: .38, borderColor: '#1d4ed8', backgroundColor: 'rgba(29, 78, 216, .12)', pointBackgroundColor: '#1d4ed8', pointRadius: 3 }] },
                        options: { responsive: true, maintainAspectRatio: false, plugins: sharedPlugins(false), scales: { x: { grid: { display: false }, ticks: { color: '#64748b' } }, y: { beginAtZero: true, grid: { color: '#e2e8f0' }, ticks: { color: '#64748b' } } } }
                    });

                    var servicios = safeData(dashboardData.servicios);
                    renderChart('chartServiciosTopJs', {
                        type: 'bar',
                        data: { labels: servicios.labels, datasets: [{ label: 'Movimientos', data: servicios.values, backgroundColor: '#1d4ed8', borderRadius: 8, barThickness: 18 }] },
                        options: { indexAxis: 'y', responsive: true, maintainAspectRatio: false, plugins: sharedPlugins(false), scales: { x: { beginAtZero: true, grid: { color: '#e2e8f0' } }, y: { grid: { display: false }, ticks: { color: '#334155', font: { size: 10, weight: '800' } } } } }
                    });

                    renderChart('chartPendientesComparativoJs', {
                        type: 'bar',
                        data: { labels: carga.labels, datasets: [{ label: 'Registros', data: carga.values, backgroundColor: palette, borderRadius: 8, barThickness: 20 }] },
                        options: { responsive: true, maintainAspectRatio: false, plugins: sharedPlugins(false), scales: { x: { grid: { display: false }, ticks: { color: '#334155', font: { size: 10, weight: '800' } } }, y: { beginAtZero: true, grid: { color: '#e2e8f0' } } } }
                    });
                }

                if (document.readyState === 'loading') {
                    document.addEventListener('DOMContentLoaded', initPrincipalDashboardCharts);
                } else {
                    initPrincipalDashboardCharts();
                }
                if (window.Sys && Sys.Application) {
                    Sys.Application.add_load(initPrincipalDashboardCharts);
                }
            })();
        </script>

        <asp:SqlDataSource ID="SqlAsignacion" runat="server" ConnectionString="<%$ ConnectionStrings:DB_9AE444_facturacionAvConnectionString %>" SelectCommand="SELECT [usu_secuencial], [usu_nombre] FROM [Usuario] where usu_estado = 'A'"></asp:SqlDataSource>
        <asp:SqlDataSource ID="sqlEstadoProc" runat="server" ConnectionString="<%$ ConnectionStrings:DB_9AE444_facturacionAvConnectionString %>" SelectCommand="SELECT [idEstadoProc], [descripcion] FROM [gtestadoproceso] where estado = 'true' ORDER BY idEstadoProc"></asp:SqlDataSource>

        <telerik:RadWindow ID="RadWindow4" runat="server" Height="500px" Modal="true" RenderMode="Lightweight" Width="1500px">
            <ContentTemplate>
                <telerik:RadGrid ID="RadGrid2" runat="server" AllowPaging="True"
                    AllowSorting="True"
                    PageSize="50"
                    Culture="es-ES"
                    OnItemCommand="RadGrid2_ItemCommand" CssClass="modern-radgrid" Font-Size="Small" GridLines="None" RenderMode="Lightweight" OnPageIndexChanged="RadGrid1_PageIndexChanged" OnPageSizeChanged="RadGrid1_PageSizeChanged" OnSortCommand="RadGrid1_SortCommand">
                    <GroupingSettings CollapseAllTooltip="Collapse all groups" />
                    <MasterTableView DataKeyNames="COD" AutoGenerateColumns="False" HeaderStyle-Font-Bold="true" HeaderStyle-ForeColor="#475569">
                        <PagerStyle Mode="NextPrevAndNumeric" PageButtonCount="5"
                            AlwaysVisible="true"
                            PagerTextFormat="{4} página {0} de {1}, registros {2} al {3} de {5}" />
                        <Columns>
                            <telerik:GridBoundColumn DataField="PROCESO" HeaderText="Nº PROCESO" SortExpression="PROCESO" UniqueName="PROCESO"></telerik:GridBoundColumn>
                            <telerik:GridBoundColumn DataField="VENDEDOR" HeaderText="VENDEDOR" SortExpression="VENDEDOR" UniqueName="VENDEDOR"></telerik:GridBoundColumn>
                            <telerik:GridBoundColumn DataField="ejecutivoCuenta" HeaderText="EJECUTIVO" SortExpression="ejecutivoCuenta" UniqueName="ejecutivoCuenta"></telerik:GridBoundColumn>
                            <telerik:GridBoundColumn DataField="fechaVenta" HeaderText="INGRESO" SortExpression="fechaVenta" UniqueName="fechaVenta"></telerik:GridBoundColumn>
                            <telerik:GridBoundColumn DataField="fechaEntrega" HeaderText="ENTREGA MÁX." SortExpression="fechaEntrega" UniqueName="fechaEntrega"></telerik:GridBoundColumn>
                            <telerik:GridBoundColumn DataField="DIASTRANSCURRIDOS" HeaderText="D. TRANS" SortExpression="DIASTRANSCURRIDOS" UniqueName="DIASTRANSCURRIDOS"></telerik:GridBoundColumn>

                            <telerik:GridTemplateColumn DataField="FECHAANALISIS" HeaderText="FECHA ANALISIS" Display="false" UniqueName="FECHAANALISIS">
                                <ItemTemplate>
                                    <telerik:RadDatePicker ID="txtFechaAnalisis" runat="server" AutoPostBack="True" ToolTip='<%# DataBinder.Eval(Container, "DataItem.COD") %>' OnSelectedDateChanged="txtFechaAnalisis_SelectedDateChanged">
                                        <DateInput DateFormat="dd/MM/yyyy" DisplayDateFormat="dd/MM/yyyy"></DateInput>
                                    </telerik:RadDatePicker>
                                </ItemTemplate>
                            </telerik:GridTemplateColumn>

                            <telerik:GridBoundColumn DataField="COD" Display="false" UniqueName="COD"></telerik:GridBoundColumn>
                            <telerik:GridBoundColumn DataField="IDCLIENTE" HeaderText="COD" UniqueName="IDCLIENTE"></telerik:GridBoundColumn>

                            <telerik:GridTemplateColumn DataField="CLIENTE" HeaderText="CLIENTE" SortExpression="CLIENTE" UniqueName="CLIENTE">
                                <ItemTemplate>
                                    <asp:Label ID="lblCliente" runat="server" Text='<%# DataBinder.Eval(Container, "DataItem.CLIENTE") %>' Style="font-weight: 600; color: #1e293b;"></asp:Label>
                                    <div>
                                        <asp:LinkButton ID="lnkClaves" runat="server" Font-Underline="false" CommandName="Claves" Style="color: darkgoldenrod; font-size: 14px">Ver claves...</asp:LinkButton>
                                    </div>


                                </ItemTemplate>
                            </telerik:GridTemplateColumn>

                            <telerik:GridTemplateColumn DataField="SERVICIO" HeaderText="SERVICIO" SortExpression="SERVICIO" UniqueName="SERVICIO">
                                <ItemTemplate>
                                    <asp:LinkButton ID="lnkServicio" runat="server" CommandName="Ingresar" CssClass="select-link" Font-Bold="true"><%# DataBinder.Eval(Container, "DataItem.SERVICIO") %></asp:LinkButton>
                                    <div class="modern-container">
                                        <input type="checkbox" id='toggle-<%# Container.ItemIndex %>' class="toggle-checkbox">

                                        <label for='toggle-<%# Container.ItemIndex %>' class="label-trigger">
                                            <span style="color: darkgoldenrod">Ver especificaciones</span>
                                            <i style="color: darkgoldenrod" class="arrow-icon"></i>
                                        </label>

                                        <div class="content-panel">
                                            <div class="inner-content">
                                                <%# DataBinder.Eval(Container, "DataItem.ESPECIFICACIONES") %>
                                            </div>
                                        </div>
                                    </div>
                                </ItemTemplate>
                            </telerik:GridTemplateColumn>

                            <telerik:GridTemplateColumn DataField="PERIODO" HeaderText="PERIODO" UniqueName="PERIODO">
                                <ItemTemplate>
                                    <div style="font-size: 12px; line-height: 1.2; color: #64748b;">
                                        <asp:Label ID="lblAnioDesde" runat="server" Text="Desde:" Visible="false"></asp:Label>
                                        <asp:Label ID="lblAnio" runat="server" Text='<%# DataBinder.Eval(Container, "DataItem.anio") %>' Visible="false"></asp:Label>
                                        <asp:Label ID="lblMes" runat="server" Text='<%# DataBinder.Eval(Container, "DataItem.mes") %>' Visible="false"></asp:Label>
                                        <br />
                                        <asp:Label ID="lblAnioHasta" runat="server" Text="Hasta:" Visible="false"></asp:Label>
                                        <asp:Label ID="lblAnio2" runat="server" Text='<%# DataBinder.Eval(Container, "DataItem.anioHasta") %>' Visible="false"></asp:Label>
                                        <asp:Label ID="lblMes2" runat="server" Text='<%# DataBinder.Eval(Container, "DataItem.mesHasta") %>' Visible="false"></asp:Label>
                                    </div>
                                </ItemTemplate>
                            </telerik:GridTemplateColumn>

                            <telerik:GridBoundColumn DataField="DETALLE" HeaderText="DETALLE" UniqueName="DETALLE"></telerik:GridBoundColumn>

                            <telerik:GridTemplateColumn DataField="ESTADOPROC" HeaderText="ESTADO" UniqueName="ESTADOPROC">
                                <ItemTemplate>
                                    <asp:DropDownList ID="ddlEstadoProc" runat="server" DataSourceID="sqlEstadoProc" DataTextField="descripcion" DataValueField="idEstadoProc" AutoPostBack="true" OnSelectedIndexChanged="ddlEstadoProc_SelectedIndexChanged" CssClass="grid-select"></asp:DropDownList>
                                </ItemTemplate>
                            </telerik:GridTemplateColumn>

                            <telerik:GridBoundColumn DataField="ESPECIFICACIONES" HeaderText="ESPECIFICACIONES" UniqueName="ESPECIFICACIONES" Display="false"></telerik:GridBoundColumn>
                            <telerik:GridBoundColumn DataField="OBSERVACION" HeaderText="OBSERVACIONES" UniqueName="OBSERVACION" Display="false"></telerik:GridBoundColumn>

                            <telerik:GridTemplateColumn DataField="RESPONSABLE" Display="false" UniqueName="RESPONSABLE">
                                <ItemTemplate>
                                    <asp:DropDownList ID="ddlNovedades" runat="server" DataSourceID="SqlAsignacion" DataTextField="usu_nombre" DataValueField="usu_secuencial" OnSelectedIndexChanged="ddlNovedades_SelectedIndexChanged" AutoPostBack="true"></asp:DropDownList>
                                </ItemTemplate>
                            </telerik:GridTemplateColumn>

                            <telerik:GridButtonColumn ButtonType="ImageButton" CommandName="Editar" Display="false" ImageUrl="~/imagenes/GRABAR.png" UniqueName="Editar"></telerik:GridButtonColumn>

                            <telerik:GridBoundColumn DataField="Id" Display="false" UniqueName="Id"></telerik:GridBoundColumn>
                            <telerik:GridBoundColumn DataField="IdServicio" Display="false" UniqueName="IdServicio"></telerik:GridBoundColumn>
                            <telerik:GridBoundColumn DataField="asignacionUsuario" Display="false" UniqueName="asignacionUsuario"></telerik:GridBoundColumn>
                            <telerik:GridBoundColumn DataField="asignacionNovedades" Display="false" UniqueName="asignacionNovedades"></telerik:GridBoundColumn>
                            <telerik:GridBoundColumn DataField="estadoProceso" Display="false" UniqueName="estadoProceso"></telerik:GridBoundColumn>
                            <telerik:GridBoundColumn DataField="fechaObsAnalisis" Display="false" UniqueName="fechaObsAnalisis"></telerik:GridBoundColumn>

                            <telerik:GridTemplateColumn DataField="envio" HeaderText="MENSAJE" Display="false" UniqueName="envio">
                                <ItemTemplate>
                                    <asp:LinkButton ID="txtObsAnalisis" runat="server" Text='<%# DataBinder.Eval(Container, "DataItem.MENSAJE") %>' CommandName="mensajes" Style="color: #64748b;"></asp:LinkButton>
                                    <asp:LinkButton ID="lnkHistorico" runat="server" Text="Ver mensajes" CommandName="VerHistorico" CommandArgument='<%# Eval("COD") %>'></asp:LinkButton>
                                </ItemTemplate>

                            </telerik:GridTemplateColumn>

                            <telerik:GridBoundColumn DataField="fechaMensajeEnvio" HeaderText="F. ENVÍO" UniqueName="fechaMensajeEnvio" Display="false"></telerik:GridBoundColumn>
                            <telerik:GridBoundColumn DataField="MENSAJERECEPTOR" HeaderText="RESPUESTA" UniqueName="MENSAJERECEPTOR" Display="false"></telerik:GridBoundColumn>
                            <telerik:GridBoundColumn DataField="fechaMensajeReceptor" HeaderText="F. RECP." UniqueName="fechaMensajeReceptor" Display="false"></telerik:GridBoundColumn>

                            <telerik:GridTemplateColumn UniqueName="btnMensaje" HeaderText="COMENTARIOS">
                                <ItemTemplate>
                                    <asp:Button ID="Button1" runat="server" Text="Enviar" CommandName="MensajeEmisor" CssClass="btn-modern btn-primary" Style="padding: 4px 8px;" />
                                    <asp:LinkButton ID="lnkHistoricoMensajes" runat="server" Text="Ver mensajes" CommandName="Historico"></asp:LinkButton>
                                </ItemTemplate>
                            </telerik:GridTemplateColumn>

                            <telerik:GridTemplateColumn DataField="ASIGNACION" HeaderText="ASIGNACIÓN" UniqueName="ASIGNACION">
                                <ItemTemplate>
                                    <asp:DropDownList ID="ddlAsignacion" runat="server" DataSourceID="SqlAsignacion" DataTextField="usu_nombre" DataValueField="usu_secuencial" OnSelectedIndexChanged="ddlAsignacion_SelectedIndexChanged" AutoPostBack="true" CssClass="grid-select"></asp:DropDownList>
                                </ItemTemplate>
                            </telerik:GridTemplateColumn>

                            <telerik:GridBoundColumn DataField="idEjecutivoCuenta" Display="false" UniqueName="idEjecutivoCuenta"></telerik:GridBoundColumn>
                            <telerik:GridButtonColumn ButtonType="LinkButton" CommandName="tramite" Text="Trámite" HeaderStyle-Width="60px" UniqueName="tramiteCol">
                                <HeaderStyle Width="60px" />
                            </telerik:GridButtonColumn>
                        </Columns>
                        <HeaderStyle Font-Bold="True" ForeColor="#475569" />
                    </MasterTableView>
                    <HeaderStyle BackColor="#f8fafc" Height="40px" />
                    <ItemStyle Height="45px" />
                    <FilterMenu RenderMode="Lightweight">
                    </FilterMenu>
                    <HeaderContextMenu RenderMode="Lightweight">
                    </HeaderContextMenu>
                </telerik:RadGrid>

            </ContentTemplate>
        </telerik:RadWindow>
        <telerik:RadWindow ID="RadWindow1" runat="server" Height="500px" Modal="true" RenderMode="Lightweight" Width="1000px">
            <ContentTemplate>
                <div class="grids-layout">
                    <div class="grid-box">
                        <telerik:RadGrid ID="RadGrid1" runat="server" OnItemCommand="RadGrid1_ItemCommand" CssClass="modern-radgrid">
                            <GroupingSettings CollapseAllTooltip="Collapse all groups" />
                            <MasterTableView AutoGenerateColumns="False" DataKeyNames="COD">
                                <Columns>
                                    <telerik:GridBoundColumn DataField="PROCESO" Display="false" HeaderText="PROCESO" SortExpression="PROCESO" UniqueName="PROCESO"></telerik:GridBoundColumn>
                                    <telerik:GridBoundColumn DataField="idvendedor1" Display="false" HeaderText="idvendedor1" SortExpression="idvendedor1" UniqueName="idvendedor1"></telerik:GridBoundColumn>

                                    <telerik:GridBoundColumn DataField="VENDEDOR" HeaderText="VENDEDOR SERVICIO" SortExpression="VENDEDOR" UniqueName="VENDEDOR"></telerik:GridBoundColumn>
                                    <telerik:GridBoundColumn DataField="fechaVenta" HeaderText="FECHA INGRESO" SortExpression="fechaVenta" UniqueName="fechaVenta"></telerik:GridBoundColumn>
                                    <telerik:GridBoundColumn DataField="DIASTRANSCURRIDOS" Display="false" HeaderText="DIAS TRANSCURRIDOS" SortExpression="DIASTRANSCURRIDOS" UniqueName="DIASTRANSCURRIDOS"></telerik:GridBoundColumn>
                                    <telerik:GridBoundColumn DataField="COD" Display="false" HeaderText="COD" SortExpression="COD" UniqueName="COD"></telerik:GridBoundColumn>
                                    <telerik:GridBoundColumn DataField="CLIENTE" HeaderText="CLIENTE" SortExpression="CLIENTE" UniqueName="CLIENTE"></telerik:GridBoundColumn>

                                    <telerik:GridBoundColumn DataField="SERVICIO" HeaderText="SERVICIO" SortExpression="SERVICIO" UniqueName="SERVICIO"></telerik:GridBoundColumn>

                                    <telerik:GridBoundColumn DataField="DETALLE" HeaderText="DETALLE" SortExpression="DETALLE" UniqueName="DETALLE"></telerik:GridBoundColumn>

                                    <telerik:GridTemplateColumn DataField="ASIGNACION" Display="false" HeaderText="ASIGNACIÓN" SortExpression="ASIGNACION" UniqueName="ASIGNACION">
                                        <ItemTemplate>
                                            <asp:DropDownList ID="ddlAsignacion" runat="server" DataSourceID="SqlAsignacion" DataTextField="usu_nombre" DataValueField="usu_secuencial" CssClass="grid-select"></asp:DropDownList>
                                        </ItemTemplate>
                                    </telerik:GridTemplateColumn>

                                    <telerik:GridBoundColumn DataField="ESPECIFICACIONES" Display="false" HeaderText="ESPECIFICACIONES DEL CASO" SortExpression="ESPECIFICACIONES" UniqueName="ESPECIFICACIONES"></telerik:GridBoundColumn>
                                    <telerik:GridBoundColumn DataField="OBSERVACION" Display="false" HeaderText="OBSERVACIONES ADICIONALES" SortExpression="OBSERVACION" UniqueName="OBSERVACION"></telerik:GridBoundColumn>

                                    <telerik:GridBoundColumn DataField="serviciotipo" Display="false" HeaderText="Tipo" SortExpression="serviciotipo" UniqueName="serviciotipo"></telerik:GridBoundColumn>
                                    <telerik:GridBoundColumn DataField="periodicidad" Display="false" HeaderText="Periodicidad" SortExpression="periodicidad" UniqueName="periodicidad"></telerik:GridBoundColumn>
                                    <telerik:GridBoundColumn DataField="tiempo" HeaderText="Detalle" Display="false" SortExpression="tiempo" UniqueName="tiempo"></telerik:GridBoundColumn>

                                    <telerik:GridTemplateColumn DataField="ESTADOPROC" Display="false" HeaderText="ESTADO PROCESO" SortExpression="ESTADOPROC" UniqueName="ESTADOPROC">
                                        <ItemTemplate>
                                            <asp:DropDownList ID="ddlEstadoProc" runat="server" DataSourceID="sqlEstadoProc" DataTextField="descripcion" DataValueField="idEstadoProc" CssClass="grid-select"></asp:DropDownList>
                                        </ItemTemplate>
                                    </telerik:GridTemplateColumn>

                                    <telerik:GridTemplateColumn DataField="OBSANALISIS" Display="false" HeaderText="OBSERVACIONES ANALISIS" SortExpression="OBSANALISIS" UniqueName="OBSANALISIS">
                                        <ItemTemplate>
                                            <asp:TextBox ID="txtObsAnalisis" runat="server" TextMode="MultiLine" CssClass="grid-textarea"></asp:TextBox>
                                        </ItemTemplate>
                                    </telerik:GridTemplateColumn>

                                    <telerik:GridTemplateColumn DataField="fechaObs" Display="false" HeaderText="FECHA OBSERVACIONES" SortExpression="fechaObs" UniqueName="fechaObs">
                                        <ItemTemplate>
                                            <telerik:RadDatePicker ID="txtFechaObs" runat="server" DateInput-DateFormat="dd/MM/yyyy" DateInput-DisplayDateFormat="dd/MM/yyyy"></telerik:RadDatePicker>
                                        </ItemTemplate>
                                    </telerik:GridTemplateColumn>

                                    <telerik:GridBoundColumn DataField="fechaEntrega" HeaderText="Fecha de Entrega" SortExpression="fechaEntrega" UniqueName="fechaEntrega"></telerik:GridBoundColumn>
                                    <telerik:GridBoundColumn DataField="ESTADOAPROBADO" HeaderText="ESTADO SERVICIO" SortExpression="ESTADOAPROBADO" UniqueName="ESTADOAPROBADO"></telerik:GridBoundColumn>
                                    <telerik:GridBoundColumn DataField="condicion" HeaderText="CONDICIÓN" SortExpression="condicion" UniqueName="condicion"></telerik:GridBoundColumn>
                                    <telerik:GridBoundColumn DataField="anticipo" HeaderText="ANTICIPO" SortExpression="anticipo" UniqueName="anticipo"></telerik:GridBoundColumn>
                                    <telerik:GridBoundColumn DataField="minimo" HeaderText="MIN. PAGAR" SortExpression="minimo" UniqueName="minimo"></telerik:GridBoundColumn>
                                    <telerik:GridBoundColumn DataField="total" HeaderText="TOTAL" SortExpression="total" UniqueName="total"></telerik:GridBoundColumn>
                                    <telerik:GridTemplateColumn UniqueName="btnMensaje" HeaderText="COMENTARIOS">
                                        <ItemTemplate>
                                            <asp:Button ID="Button1" runat="server" Text="Enviar" CommandName="MensajeEmisor" CssClass="btn-modern btn-primary" Style="padding: 4px 8px;" />
                                            <br /><asp:LinkButton ID="lnkHistorico" runat="server" Text="Ver mensajes" CommandName="Historico"></asp:LinkButton>
                                        </ItemTemplate>
                                    </telerik:GridTemplateColumn>
              <%--                      <telerik:GridButtonColumn ButtonType="ImageButton" CommandName="Editar" ImageUrl="~/imagenes/editar.png" Text="Editar" UniqueName="Editar" Display="false"></telerik:GridButtonColumn>
             --%>                      <telerik:GridTemplateColumn UniqueName="ColAprobar" >
                                        <ItemTemplate>
                                            <asp:LinkButton ID="btnAprobar" runat="server" Text="Aprobar" CommandName="Aprobar" CssClass="btn-modern btn-primary" Style="padding: 4px 8px;" />
                                        </ItemTemplate>
                                       </telerik:GridTemplateColumn>
                                        <telerik:GridTemplateColumn UniqueName="ColRechazar" >
                                        <ItemTemplate>
                                            <asp:LinkButton ID="btnRechazar" runat="server" Text="Rechazar" CommandName="Rechazar" CssClass="btn-modern btn-primary" Style="padding: 4px 8px;" />                   
                                        </ItemTemplate>
                                            </telerik:GridTemplateColumn>
                        <%--            <telerik:GridButtonColumn ButtonType="ImageButton" CommandName="Aprobar" ImageUrl="~/imagenes/Ok.ico" Text="Aprobar" UniqueName="Aprobar"></telerik:GridButtonColumn>
                                    <telerik:GridButtonColumn ButtonType="ImageButton" CommandName="Rechazar" ConfirmText="Rechazar venta?" ImageUrl="~/imagenes/retorno.png" Text="Rechazar" UniqueName="DeleteColumn"></telerik:GridButtonColumn>--%>
                                </Columns>
                            </MasterTableView>
                        </telerik:RadGrid>

                    </div>
            </ContentTemplate>
        </telerik:RadWindow>
        <telerik:RadWindow ID="RadWindow2" runat="server" Width="800px" Height="700px" Modal="true" RenderMode="Lightweight" Title="Redactar Mensaje">
            <ContentTemplate>
                <div class="window-content-wrapper" style="padding: 20px;">
                    <h3 style="color: #334155; border-left: 4px solid #4B6D80; padding-left: 10px; margin-bottom: 20px; font-size: 1.1rem; font-weight: bold;">REDACTAR NUEVO MENSAJE MULTI-ÁREA
                    </h3>

                    <div style="background-color: #ffffff; border: 1px solid #e2e8f0; border-radius: 8px; overflow: hidden; box-shadow: 0 2px 4px rgba(0,0,0,0.02);">

                        <div style="padding: 15px; background-color: #f8fafc; border-bottom: 1px solid #e2e8f0;">
                            <span style="display: block; font-weight: 700; color: #64748b; font-size: 0.85rem; margin-bottom: 10px;">PARA (Seleccione una o varias áreas):</span>

                            <div style="max-height: 120px; overflow-y: auto; background: #ffffff; border: 1px solid #e2e8f0; border-radius: 6px; padding: 10px;">
                                <div class="multiselect-container">
                                    <div class="select-box" onclick="toggleCheckboxArea()">
                                        <span id="selectedText">Seleccionar usuarios...</span>
                                        <div class="over-select"></div>
                                    </div>

                                    <div id="checkboxesArea" class="checkboxes-wrapper">
                                        <asp:CheckBoxList ID="chkAreasDestino" runat="server"
                                            RepeatColumns="1"
                                            RepeatDirection="Vertical"
                                            Width="100%"
                                            CssClass="text-help custom-cbl"
                                            Style="font-size: 11px; color: #334155;"
                                            DataSourceID="SqlDataAreas"
                                            DataTextField="usu_nombre"
                                            DataValueField="usu_secuencial">
                                        </asp:CheckBoxList>
                                    </div>
                                </div>
                                <asp:SqlDataSource ID="SqlDataAreas" runat="server" ConnectionString="<%$ ConnectionStrings:DB_9AE444_facturacionAvConnectionString %>" SelectCommand="SELECT [usu_secuencial], [usu_nombre] FROM [USUARIO] WHERE ([usu_estado] = 'A') ORDER BY [usu_username]">
                                    <%-- <SelectParameters>
                                        <asp:Parameter DefaultValue="true" Name="estado" Type="Boolean" />
                                    </SelectParameters>--%>
                                </asp:SqlDataSource>
                            </div>
                        </div>

                        <div style="padding: 10px 15px; border-bottom: 1px solid #f1f5f9; display: flex; align-items: center;">
                            <span style="width: 65px; font-weight: 700; color: #64748b; font-size: 0.85rem;">ASUNTO:</span>
                            <asp:TextBox ID="txtAsunto" runat="server" CssClass="input-modern" Width="100%" placeholder="Indique el motivo del mensaje..." Style="border: none; background: transparent; font-weight: 600;"></asp:TextBox>
                        </div>

                        <div style="padding: 15px;">
                            <asp:Label ID="lblIndexGrid" runat="server" Visible="false"></asp:Label>
                            <asp:TextBox ID="txtEnvio" runat="server" TextMode="MultiLine" Height="180px" Width="100%"
                                CssClass="grid-textarea-light"
                                Style="border: none; outline: none; font-size: 14px; line-height: 1.5; resize: none;"
                                placeholder="Escriba aquí su mensaje detallado...">
                            </asp:TextBox>
                        </div>

                        <div class="modal-footer-actions" style="background-color: #f8fafc; margin-top: 0; border-top: 1px solid #e2e8f0; display: flex; justify-content: space-between; align-items: center;">
                            <div style="font-size: 11px; color: #94a3b8;">
                                <i class="fa fa-info-circle"></i>Se enviará una copia a cada área seleccionada.
                            </div>
                            <div>
                                <asp:Label ID="lblIdMensaje" runat="server" Visible="False"></asp:Label>
                                <asp:Button ID="Button1" runat="server" Text="Enviar Mensaje" OnClick="Button1_Click" CssClass="btn-modern btn-flow" Style="padding: 8px 30px;" />
                            </div>
                        </div>
                    </div>
                </div>
            </ContentTemplate>
        </telerik:RadWindow>
        <telerik:RadWindow ID="RadWindow3" runat="server" Width="800px" Height="500px" Modal="true" RenderMode="Lightweight" Title="Credenciales de Cliente">
            <ContentTemplate>
                <div class="window-content-wrapper" style="padding: 20px;">
                    <h3 style="color: #334155; border-left: 4px solid #f59e0b; padding-left: 10px; margin-bottom: 15px; font-size: 1.1rem; font-weight: bold;">CLAVES DE ACCESO</h3>

                    <telerik:RadGrid ID="rdgClaves" runat="server" RenderMode="Lightweight" CssClass="modern-radgrid" GridLines="None">
                        <MasterTableView DataKeyNames="sec" AutoGenerateColumns="False">
                            <Columns>
                                <telerik:GridBoundColumn DataField="sec" Display="false" UniqueName="sec"></telerik:GridBoundColumn>
                                <telerik:GridBoundColumn DataField="Institucion" HeaderText="Institución" UniqueName="Institucion"></telerik:GridBoundColumn>
                                <telerik:GridBoundColumn DataField="NombreUsuario" HeaderText="Usuario" UniqueName="NombreUsuario"></telerik:GridBoundColumn>

                                <telerik:GridTemplateColumn HeaderText="Contraseña" UniqueName="Password">
                                    <ItemTemplate>
                                        <div style="display: flex; align-items: center; gap: 8px;">
                                            <span class="password-text" style="-webkit-text-security: disc;"><%# Eval("Password") %></span>

                                            <asp:LinkButton ID="btnToggle" runat="server"
                                                OnClientClick="togglePassword(this); return false;"
                                                Style="text-decoration: none; font-size: 1.1rem;">
                                        👁️
                                            </asp:LinkButton>

                                            <button type="button" class="btn-modern"
                                                onclick="copyToClipboard('<%# Eval("Password") %>', this); return false;"
                                                style="padding: 2px 8px; font-size: 0.75rem; background: #f1f5f9; color: #64748b; border: 1px solid #e2e8f0; cursor: pointer;">
                                                📋 Copiar
                                            </button>
                                        </div>
                                    </ItemTemplate>
                                </telerik:GridTemplateColumn>
                            </Columns>
                        </MasterTableView>
                    </telerik:RadGrid>
                </div>
            </ContentTemplate>
        </telerik:RadWindow>
        <telerik:RadWindow ID="RadWindow5" runat="server" Width="900px" Height="620px" Modal="true" RenderMode="Lightweight" Title="Tareas y calendario">
            <ContentTemplate>
                <div class="task-create-panel tw-window-form-panel">
                    <div class="task-create-grid tw-window-form-grid">
                        <div class="tw-window-form-card tw-window-form-card-full">
                            <span class="field-label">Nueva tarea</span>
                            <telerik:RadTextBox ID="txtNuevaTarea" runat="server" Width="100%" EmptyMessage="Asunto de la tarea"></telerik:RadTextBox>
                        </div>
                        <div class="tw-window-form-card">
                            <span class="field-label">Inicio</span>
                            <telerik:RadDateTimePicker ID="dtpNuevaTareaInicio" runat="server" Width="100%"></telerik:RadDateTimePicker>
                        </div>
                        <div class="tw-window-form-card">
                            <span class="field-label">Fecha límite</span>
                            <telerik:RadDateTimePicker ID="dtpNuevaTareaFin" runat="server" Width="100%"></telerik:RadDateTimePicker>
                        </div>
                        <div class="tw-window-form-card">
                            <span class="field-label">Responsable</span>
                            <telerik:RadComboBox ID="ddlNuevaTareaUsuario" runat="server" Width="100%"></telerik:RadComboBox>
                        </div>
                        <div class="tw-window-form-card">
                            <span class="field-label">Prioridad</span>
                            <asp:DropDownList ID="ddlNuevaTareaPrioridad" runat="server" CssClass="grid-select" Width="100%">
                                <asp:ListItem Text="Media" Value="Media"></asp:ListItem>
                                <asp:ListItem Text="Alta" Value="Alta"></asp:ListItem>
                                <asp:ListItem Text="Baja" Value="Baja"></asp:ListItem>
                            </asp:DropDownList>
                        </div>
                        <div class="tw-window-form-card">
                            <span class="field-label">Estado</span>
                            <asp:DropDownList ID="ddlNuevaTareaEstado" runat="server" CssClass="grid-select" Width="100%">
                                <asp:ListItem Text="Pendiente" Value="Pendiente"></asp:ListItem>
                                <asp:ListItem Text="En proceso" Value="En proceso"></asp:ListItem>
                                <asp:ListItem Text="Finalizada" Value="Completada"></asp:ListItem>
                            </asp:DropDownList>
                        </div>
                        <div class="tw-window-form-card">
                            <asp:Button ID="btnCrearTarea" runat="server" Text="Crear tarea" OnClick="btnCrearTarea_Click" CssClass="btn-modern btn-primary tw-window-action" />
                        </div>
                    </div>
                </div>
                <asp:Repeater ID="rptTodoList" runat="server" OnItemDataBound="rptTodoList_ItemDataBound">
                    <ItemTemplate>
                        <div class='<%# "todo-card tw-todo-item " + (Eval("tar_estado").ToString() == "Completada" ? "completed tw-todo-item-completed" : "") %>'>

                            <div class="todo-header-row tw-todo-header" onclick="toggleTaskDetails(this)">
                                <div style="display: flex; align-items: center; gap: 8px; width: 100%;">
                                    <asp:CheckBox ID="chkTask" runat="server" AutoPostBack="true"
                                        OnCheckedChanged="chkTask_CheckedChanged"
                                        Checked='<%# Eval("tar_estado").ToString() == "Completada" %>'
                                        ToolTip='<%# Eval("tar_secuencial") %>'
                                        onclick="event.stopPropagation();" />

                                    <telerik:RadTextBox ID="txtTodoAsunto" runat="server" Width="100%"
                                        Text='<%# Eval("tar_asunto") %>'
                                        OnClientClicking="stopTelerikProp" />

                                    <telerik:RadButton ID="btnUpdateTodo" runat="server" Text="💾"
                                        OnClick="btnUpdateTodo_Click"
                                        CommandArgument='<%# Eval("tar_secuencial") %>'
                                        OnClientClicking="stopTelerikProp" />
                                </div>
                            </div>

                            <div class="task-details tw-task-details">
                                <span class="label-mini">Fechas:</span>
                                <div class="time-grid">
                                    <telerik:RadDateTimePicker ID="dtpTodoInicio" runat="server" Width="100%" SelectedDate='<%# Eval("tar_inicio") %>' />
                                    <telerik:RadDateTimePicker ID="dtpTodoFin" runat="server" Width="100%" SelectedDate='<%# Eval("tar_fin") %>' />
                                </div>
                                <div style="margin-top: 8px;">
                                    <span class="label-mini">Responsable:</span>
                                    <telerik:RadComboBox ID="ddlTodoUser" runat="server" Width="100%" />
                                </div>
                                <div style="margin-top: 8px;">
                                    <span class="label-mini">Prioridad:</span>
                                    <asp:DropDownList ID="ddlTodoPrioridad" runat="server" Width="100%">
                                        <asp:ListItem Text="Media" Value="Media"></asp:ListItem>
                                        <asp:ListItem Text="Alta" Value="Alta"></asp:ListItem>
                                        <asp:ListItem Text="Baja" Value="Baja"></asp:ListItem>
                                    </asp:DropDownList>
                                </div>
                            </div>

                        </div>
                    </ItemTemplate>
                </asp:Repeater>
            </ContentTemplate>
        </telerik:RadWindow>
        <telerik:RadWindow ID="RadWindow6" runat="server" Width="900px" Height="620px" Modal="true" RenderMode="Lightweight" Title="Alertas y anuncios">
            <ContentTemplate>
                <div class="task-create-panel tw-window-form-panel">
                    <div class="task-create-grid tw-window-form-grid">
                        <div class="tw-window-form-card tw-window-form-card-full">
                            <span class="field-label">Anuncio</span>
                            <asp:TextBox ID="txtAnuncio" runat="server" CssClass="input-modern" Width="100%" placeholder="Mensaje para publicar"></asp:TextBox>
                        </div>
                        <div class="tw-window-form-card">
                            <span class="field-label">Destinatario</span>
                            <telerik:RadComboBox ID="ddlAnuncioUsuario" runat="server" Width="100%"></telerik:RadComboBox>
                        </div>
                        <div class="tw-window-form-card">
                            <asp:Button ID="btnPublicarAnuncio" runat="server" Text="Publicar" OnClick="btnPublicarAnuncio_Click" CssClass="btn-modern btn-primary tw-window-action" />
                        </div>
                    </div>
                </div>
                <div class="announcement-list tw-announcement-list">
                    <asp:Repeater ID="rptAnuncios" runat="server">
                        <ItemTemplate>
                            <div class="announcement-item tw-announcement-item">
                                <div class="announcement-title"><%# Eval("Mensaje") %></div>
                                <div class="announcement-meta"><%# Eval("FechaEnvio", "{0:dd/MM/yyyy}") %> · <%# Eval("remitente") %> · <%# Eval("origen") %></div>
                            </div>
                        </ItemTemplate>
                    </asp:Repeater>
                </div>
            </ContentTemplate>
        </telerik:RadWindow>
        <telerik:RadWindow ID="windowHistorico" runat="server" Title="Historial de Mensajes" Height="400px" Width="600px" Modal="true" RenderMode="Lightweight" Behaviors="None">
            <ContentTemplate>
                <div style="padding: 15px;">
                    <telerik:RadGrid ID="gridHistorico" runat="server" AutoGenerateColumns="False" RenderMode="Lightweight">
                        <MasterTableView>
                            <Columns>
                                <telerik:GridBoundColumn DataField="FechaEnvio" HeaderText="Fecha" DataFormatString="{0:dd/MM/yyyy HH:mm}" UniqueName="FechaEnvio" />
                                <telerik:GridBoundColumn DataField="remitente" HeaderText="remitente" UniqueName="remitente" />
                                <telerik:GridBoundColumn DataField="Destinatario" HeaderText="Destinatario" UniqueName="Destinatario" />
                                <telerik:GridBoundColumn DataField="Mensaje" HeaderText="Mensaje" UniqueName="Mensaje" />
                                <telerik:GridBoundColumn DataField="estado" HeaderText="Estado" UniqueName="estado" />
                            </Columns>
                        </MasterTableView>
                    </telerik:RadGrid> 
                    
                </div>
                <div style ="text-align:center; padding:20px">
                    <asp:Button ID="btnCerrarHis" runat="server" Text="Cerrar" OnClick="btnCerrarHis_Click"/>
                </div>
            </ContentTemplate>
        </telerik:RadWindow>
    </asp:Panel>
    <script>
        function toggleAccordion() {
            const item = document.querySelector('.accordion-item');
            item.classList.toggle('active');
        }
        function showQuickInput() {
            var div = document.getElementById("quickInput");
            div.style.display = div.style.display === "none" ? "block" : "none";
        }

        // Evita que el clic en los controles de Telerik active el despliegue
        function stopTelerikProp(sender, args) {
            var ev = args.get_domEvent();
            if (ev) {
                ev.stopPropagation();
            }
        }

        // Maneja el despliegue del acordeón
        function toggleTaskDetails(headerElement) {
            // Buscamos el div de detalles que está justo después del header
            var details = headerElement.nextElementSibling;

            if (details.style.display === "block") {
                details.style.display = "none";
                headerElement.classList.remove("is-open");
            } else {
                details.style.display = "block";
                headerElement.classList.add("is-open");
            }
        }
    </script>
</asp:Content>

