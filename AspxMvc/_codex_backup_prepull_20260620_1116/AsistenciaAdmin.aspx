<%@ Page Language="C#" AutoEventWireup="true" MasterPageFile="~/Site.Master" CodeBehind="AsistenciaAdmin.aspx.cs" Inherits="AspxMvc.rrhh.AsistenciaAdmin" %>

<asp:Content ID="Content1" ContentPlaceHolderID="head" runat="server">
    <script src="https://cdn.jsdelivr.net/npm/chart.js"></script>
    <style>
        body.rrhh-fullwidth-page .app-sidebar,
        body.rrhh-fullwidth-page .app-sidebar-toggle {
            display: none !important;
        }

        body.rrhh-fullwidth-page .app-workspace {
            display: block !important;
        }

        body.rrhh-fullwidth-page .app-main-panel {
            width: 100% !important;
            max-width: none !important;
            margin: 0 !important;
        }

        .admin-shell {
            display: flex;
            flex-direction: column;
            gap: 18px;
            padding-bottom: 18px;
        }

        .admin-hero {
            position: relative;
            overflow: hidden;
            border: 1px solid #d8e6f0;
            border-radius: 24px;
            padding: 28px 30px;
            background:
                radial-gradient(circle at top right, rgba(14, 102, 135, 0.18), transparent 28%),
                radial-gradient(circle at bottom left, rgba(22, 163, 74, 0.14), transparent 24%),
                linear-gradient(135deg, #fbfdff 0%, #eef8fb 52%, #ffffff 100%);
            box-shadow: 0 16px 34px rgba(15, 23, 42, 0.07);
        }

        .admin-hero h1 {
            margin: 0 0 8px 0;
            color: #0f3a4b;
            font-size: 2rem;
            font-weight: 900;
            letter-spacing: -.03em;
        }

        .admin-hero p {
            margin: 0;
            max-width: 820px;
            color: #516273;
            font-size: .95rem;
            line-height: 1.55;
        }

        .admin-modules {
            display: grid;
            grid-template-columns: repeat(7, minmax(0, 1fr));
            gap: 12px;
        }

        .module-dropdown {
            position: relative;
        }

        .module-trigger,
        .module-direct {
            width: 100%;
            display: flex;
            align-items: center;
            justify-content: center;
            gap: 8px;
            min-height: 52px;
            padding: 0 14px;
            border: 1px solid #d6e3ec;
            border-radius: 16px;
            background: #ffffff;
            color: #153746;
            font-size: .84rem;
            font-weight: 900;
            text-align: center;
            box-shadow: 0 10px 22px rgba(15, 23, 42, 0.05);
            cursor: pointer;
            transition: transform .18s ease, border-color .18s ease, box-shadow .18s ease, background .18s ease;
        }

        .module-trigger:hover,
        .module-direct:hover,
        .module-trigger.active,
        .module-direct.active {
            transform: translateY(-1px);
            border-color: #0e6687;
            background: #f2fbfd;
            box-shadow: 0 14px 26px rgba(14, 102, 135, 0.12);
        }

        .module-menu {
            position: absolute;
            top: calc(100% + 10px);
            left: 0;
            right: 0;
            display: none;
            padding: 14px;
            border: 1px solid #d6e3ec;
            border-radius: 18px;
            background: rgba(255, 255, 255, 0.98);
            box-shadow: 0 18px 34px rgba(15, 23, 42, 0.12);
            backdrop-filter: blur(10px);
            z-index: 40;
            max-height: 420px;
            overflow-y: auto;
        }

        .module-menu.open {
            display: block;
        }

        .module-menu-group + .module-menu-group {
            margin-top: 12px;
            padding-top: 12px;
            border-top: 1px solid #edf2f7;
        }

        .module-menu-title {
            display: block;
            margin-bottom: 8px;
            color: #64748b;
            font-size: .72rem;
            font-weight: 900;
            letter-spacing: .08em;
            text-transform: uppercase;
        }

        .module-menu-link {
            width: 100%;
            display: block;
            padding: 9px 10px;
            border: 0;
            border-radius: 10px;
            background: transparent;
            color: #0f172a;
            font-size: .84rem;
            font-weight: 700;
            text-align: left;
            cursor: pointer;
            transition: background .15s ease, color .15s ease;
        }

        .module-menu-link:hover {
            background: #edf8fc;
            color: #0e6687;
        }

        .module-menu-link.disabled {
            color: #94a3b8;
            cursor: default;
            pointer-events: none;
        }

        .admin-section {
            display: none;
            flex-direction: column;
            gap: 18px;
        }

        .admin-grid {
            display: grid;
            grid-template-columns: repeat(12, minmax(0, 1fr));
            gap: 18px;
        }

        .admin-card {
            background: #ffffff;
            border: 1px solid #dbe7f0;
            border-radius: 22px;
            padding: 22px;
            box-shadow: 0 14px 30px rgba(15, 23, 42, 0.06);
        }

        .span-12 { grid-column: span 12; }
        .span-8 { grid-column: span 8; }
        .span-7 { grid-column: span 7; }
        .span-6 { grid-column: span 6; }
        .span-5 { grid-column: span 5; }
        .span-4 { grid-column: span 4; }
        .span-3 { grid-column: span 3; }

        .card-header {
            display: flex;
            justify-content: space-between;
            align-items: flex-start;
            gap: 14px;
            margin-bottom: 16px;
        }

        .card-header h3,
        .card-header h2 {
            margin: 0;
            color: #142c39;
            font-size: 1rem;
            font-weight: 900;
        }

        .card-header p {
            margin: 6px 0 0 0;
            color: #64748b;
            font-size: .82rem;
            line-height: 1.45;
        }

        .kpi-grid {
            display: grid;
            grid-template-columns: repeat(5, minmax(0, 1fr));
            gap: 14px;
        }

        .kpi-card {
            position: relative;
            overflow: hidden;
            min-height: 120px;
            border: 1px solid #dce8ef;
            border-radius: 18px;
            padding: 18px;
            background: linear-gradient(180deg, #ffffff 0%, #f8fbfd 100%);
        }

        .kpi-card::after {
            content: "";
            position: absolute;
            inset: auto -22px -28px auto;
            width: 84px;
            height: 84px;
            border-radius: 50%;
            background: rgba(14, 102, 135, 0.08);
        }

        .kpi-label {
            display: block;
            color: #64748b;
            font-size: .77rem;
            font-weight: 900;
            text-transform: uppercase;
            letter-spacing: .05em;
        }

        .kpi-value {
            display: block;
            margin-top: 10px;
            color: #0f172a;
            font-size: 1.9rem;
            font-weight: 900;
            letter-spacing: -.03em;
        }

        .kpi-help {
            display: block;
            margin-top: 6px;
            color: #64748b;
            font-size: .8rem;
            line-height: 1.4;
        }

        .chart-wrap {
            position: relative;
            min-height: 280px;
        }

        .chart-wrap.small {
            min-height: 210px;
        }

        .stats-list {
            display: grid;
            gap: 10px;
        }

        .stats-item {
            display: flex;
            align-items: center;
            justify-content: space-between;
            padding: 10px 14px;
            border: 1px solid #e6edf3;
            border-radius: 14px;
            background: #fbfdff;
            color: #334155;
            font-size: .85rem;
        }

        .stats-item strong {
            color: #0f172a;
            font-size: .95rem;
        }

        .toolbar {
            display: flex;
            align-items: end;
            justify-content: space-between;
            gap: 14px;
            flex-wrap: wrap;
            margin-bottom: 16px;
        }

        .toolbar-group {
            display: flex;
            gap: 12px;
            flex-wrap: wrap;
        }

        .field {
            display: flex;
            flex-direction: column;
            gap: 6px;
            min-width: 180px;
        }

        .field label,
        .label-like {
            color: #64748b;
            font-size: .78rem;
            font-weight: 900;
        }

        .form-control,
        .admin-textarea,
        select,
        input[type="text"],
        input[type="date"],
        input[type="time"],
        input[type="number"] {
            width: 100%;
            min-height: 42px;
            padding: 9px 12px;
            border: 1px solid #cbd5e1;
            border-radius: 12px;
            background: #ffffff;
            color: #0f172a;
            font-size: .88rem;
            outline: 0;
            box-sizing: border-box;
            transition: border-color .18s ease, box-shadow .18s ease;
        }

        .admin-textarea {
            min-height: 110px;
            resize: vertical;
        }

        .form-control:focus,
        .admin-textarea:focus,
        select:focus,
        input:focus,
        textarea:focus {
            border-color: #0e6687;
            box-shadow: 0 0 0 3px rgba(14, 102, 135, 0.12);
        }

        .btn-primary-soft,
        .btn-action {
            display: inline-flex;
            align-items: center;
            justify-content: center;
            gap: 8px;
            min-height: 40px;
            padding: 0 16px;
            border: 1px solid #0e6687;
            border-radius: 12px;
            background: #0e6687;
            color: #ffffff;
            font-size: .84rem;
            font-weight: 900;
            text-decoration: none;
            cursor: pointer;
            transition: transform .18s ease, box-shadow .18s ease, background .18s ease;
        }

        .btn-primary-soft:hover,
        .btn-action:hover {
            transform: translateY(-1px);
            background: #0c5873;
            color: #ffffff;
        }

        .btn-action.btn-reject {
            border-color: #ef4444;
            background: #ffffff;
            color: #ef4444;
        }

        .btn-action.btn-reject:hover {
            background: #fff4f4;
            color: #dc2626;
        }

        .btn-action.btn-approve {
            border-color: #16a34a;
            background: #ffffff;
            color: #15803d;
        }

        .btn-action.btn-approve:hover {
            background: #f0fdf4;
            color: #15803d;
        }

        .table-wrap {
            overflow-x: auto;
        }

        .admin-table,
        .rrhh-table {
            width: 100%;
            border-collapse: collapse;
            font-size: .84rem;
        }

        .admin-table th,
        .rrhh-table th {
            padding: 12px 14px;
            background: #f8fafc;
            border-bottom: 1px solid #dfe7ee;
            color: #475569;
            font-size: .76rem;
            font-weight: 900;
            text-transform: uppercase;
            letter-spacing: .05em;
            text-align: left;
        }

        .admin-table td,
        .rrhh-table td {
            padding: 13px 14px;
            border-bottom: 1px solid #edf2f7;
            color: #0f172a;
            vertical-align: middle;
        }

        .admin-table tr:hover td,
        .rrhh-table tr:hover td {
            background: #fbfdff;
        }

        .empty-box,
        .rrhh-empty {
            padding: 18px;
            border: 1px dashed #cbd5e1;
            border-radius: 14px;
            background: #fbfdff;
            color: #64748b;
            font-size: .84rem;
        }

        .summary-panel {
            display: grid;
            grid-template-columns: repeat(2, minmax(0, 1fr));
            gap: 14px;
        }

        .summary-block {
            padding: 14px 16px;
            border: 1px solid #e4edf3;
            border-radius: 16px;
            background: linear-gradient(180deg, #ffffff 0%, #f8fbfd 100%);
        }

        .summary-block .small-label {
            display: block;
            color: #64748b;
            font-size: .75rem;
            font-weight: 900;
            text-transform: uppercase;
        }

        .summary-block .big-value {
            display: block;
            margin-top: 8px;
            color: #0f172a;
            font-size: 1.2rem;
            font-weight: 900;
        }

        .summary-block .muted-copy {
            display: block;
            margin-top: 4px;
            color: #64748b;
            font-size: .8rem;
        }

        .richtext {
            display: grid;
            gap: 14px;
        }

        .rich-grid {
            display: grid;
            grid-template-columns: repeat(2, minmax(0, 1fr));
            gap: 12px;
        }

        .rich-item {
            padding: 12px 14px;
            border: 1px solid #e6edf3;
            border-radius: 14px;
            background: #fbfdff;
        }

        .rich-item span {
            display: block;
        }

        .rich-item .name {
            color: #64748b;
            font-size: .73rem;
            font-weight: 900;
            text-transform: uppercase;
        }

        .rich-item .value {
            margin-top: 6px;
            color: #0f172a;
            font-size: .9rem;
            font-weight: 700;
            line-height: 1.45;
        }

        .calendar-box {
            display: inline-block;
            border: 1px solid #dbe7f0;
            border-radius: 16px;
            padding: 12px;
            background: #f8fbfd;
        }

        .selected-dates {
            display: flex;
            flex-wrap: wrap;
            gap: 8px;
            margin-top: 14px;
        }

        .selected-chip {
            display: inline-flex;
            align-items: center;
            padding: 6px 10px;
            border-radius: 999px;
            background: #e0f2fe;
            color: #0f172a;
            font-size: .78rem;
            font-weight: 700;
        }

        .rrhh-date-selected a {
            background: #0e6687 !important;
            border-color: #0e6687 !important;
            color: #ffffff !important;
        }

        .horarios-subtabs {
            display: flex;
            flex-wrap: wrap;
            gap: 10px;
            margin-bottom: 6px;
        }

        .horarios-subtabs button {
            min-height: 40px;
            padding: 0 14px;
            border: 1px solid #d4e3ec;
            border-radius: 12px;
            background: #ffffff;
            color: #334155;
            font-size: .82rem;
            font-weight: 900;
            cursor: pointer;
        }

        .horarios-subtabs button.active,
        .horarios-subtabs button:hover {
            border-color: #0e6687;
            background: #edf8fc;
            color: #0e6687;
        }

        .horarios-pane {
            display: none;
        }

        .note-box {
            padding: 14px 16px;
            border-left: 4px solid #0e6687;
            border-radius: 14px;
            background: #f8fbfd;
            color: #475569;
            font-size: .84rem;
            line-height: 1.55;
        }

        .rrhh-pager {
            padding: 16px 8px 4px;
            text-align: right;
        }

        .rrhh-pager a,
        .rrhh-pager span {
            display: inline-block;
            min-width: 34px;
            padding: 7px 10px;
            margin-left: 6px;
            border-radius: 10px;
            border: 1px solid #dbe7f0;
            text-decoration: none;
            color: #334155;
            background: #ffffff;
        }

        .rrhh-modal {
            display: none;
            position: fixed;
            inset: 0;
            z-index: 60;
            background: rgba(15, 23, 42, 0.42);
            align-items: center;
            justify-content: center;
            padding: 18px;
        }

        .rrhh-modal-content {
            width: min(520px, 100%);
            border-radius: 18px;
            overflow: hidden;
            background: #ffffff;
            box-shadow: 0 24px 52px rgba(15, 23, 42, 0.18);
        }

        .rrhh-modal-header,
        .rrhh-modal-footer {
            padding: 16px 20px;
            background: #f8fafc;
            border-bottom: 1px solid #e5edf3;
        }

        .rrhh-modal-footer {
            border-top: 1px solid #e5edf3;
            border-bottom: 0;
            display: flex;
            justify-content: flex-end;
            gap: 10px;
        }

        .rrhh-modal-header h3 {
            margin: 0;
            color: #142c39;
            font-size: 1rem;
            font-weight: 900;
        }

        .rrhh-modal-body {
            padding: 18px 20px;
            display: grid;
            gap: 12px;
        }

        .rrhh-close {
            float: right;
            color: #64748b;
            font-size: 1.2rem;
            cursor: pointer;
        }

        @media (max-width: 1400px) {
            .admin-modules {
                grid-template-columns: repeat(4, minmax(0, 1fr));
            }

            .kpi-grid {
                grid-template-columns: repeat(3, minmax(0, 1fr));
            }

            .span-8,
            .span-7,
            .span-6,
            .span-5,
            .span-4,
            .span-3 {
                grid-column: span 12;
            }
        }

        @media (max-width: 900px) {
            .admin-modules,
            .kpi-grid,
            .summary-panel,
            .rich-grid {
                grid-template-columns: 1fr;
            }

            .module-menu {
                position: static;
                margin-top: 10px;
            }
        }
    </style>
</asp:Content>

<asp:Content ID="Content2" ContentPlaceHolderID="MainContent" runat="server">
    <div class="admin-shell">
        <section class="admin-hero">
            <h1>Panel Administrativo y Horarios</h1>
            <p>Centraliza asistencia, personal, vacaciones, vestimenta, multas, reportes y ficha personal en un solo espacio. La idea es que el equipo administrativo pueda ver y gestionar todo sin estar bajando entre paneles separados.</p>
        </section>

        <div class="admin-modules">
            <div class="module-dropdown">
                <button type="button" class="module-trigger" onclick="toggleModuleMenu(this, 'menuPersonal'); return false;">Personal</button>
                <div id="menuPersonal" class="module-menu">
                    <asp:Literal ID="litMenuPersonal" runat="server"></asp:Literal>
                </div>
            </div>
            <div class="module-dropdown">
                <button type="button" class="module-trigger" onclick="toggleModuleMenu(this, 'menuHorarios'); return false;">Horarios</button>
                <div id="menuHorarios" class="module-menu">
                    <asp:Literal ID="litMenuHorarios" runat="server"></asp:Literal>
                </div>
            </div>
            <div class="module-dropdown">
                <button type="button" class="module-trigger" onclick="toggleModuleMenu(this, 'menuVacaciones'); return false;">Vacaciones</button>
                <div id="menuVacaciones" class="module-menu">
                    <asp:Literal ID="litMenuVacaciones" runat="server"></asp:Literal>
                </div>
            </div>
            <div class="module-dropdown">
                <button type="button" class="module-trigger" onclick="toggleModuleMenu(this, 'menuVestimenta'); return false;">Vestimenta</button>
                <div id="menuVestimenta" class="module-menu">
                    <asp:Literal ID="litMenuVestimenta" runat="server"></asp:Literal>
                </div>
            </div>
            <div class="module-dropdown">
                <button type="button" class="module-trigger" onclick="toggleModuleMenu(this, 'menuMultas'); return false;">Multas</button>
                <div id="menuMultas" class="module-menu">
                    <asp:Literal ID="litMenuMultas" runat="server"></asp:Literal>
                </div>
            </div>
            <button type="button" class="module-direct" onclick="switchTab('tab-reportes'); return false;">Reportes</button>
            <div class="module-dropdown">
                <button type="button" class="module-trigger" onclick="toggleModuleMenu(this, 'menuFicha'); return false;">Ficha personal</button>
                <div id="menuFicha" class="module-menu">
                    <asp:Literal ID="litMenuFicha" runat="server"></asp:Literal>
                </div>
            </div>
        </div>

        <asp:HiddenField ID="hfSelectedNovedadId" runat="server" />
        <asp:HiddenField ID="hfAprobacionComentario" runat="server" />
        <asp:HiddenField ID="hfAprobacionMinutos" runat="server" />
        <asp:HiddenField ID="hfRechazoMotivo" runat="server" />
        <asp:HiddenField ID="hfShortcutUserId" runat="server" ClientIDMode="Static" />
        <asp:HiddenField ID="hfShortcutTab" runat="server" ClientIDMode="Static" />
        <asp:HiddenField ID="hfActiveTab" runat="server" ClientIDMode="Static" Value="tab-personal" />
        <asp:HiddenField ID="hfHorariosTab" runat="server" ClientIDMode="Static" Value="horarios-diario" />
        <asp:HiddenField ID="hfFechasVacaciones" runat="server" ClientIDMode="Static" />
        <asp:Button ID="btnShortcutSelect" runat="server" Text="shortcut" OnClick="btnShortcutSelect_Click" Style="display:none;" UseSubmitBehavior="false" />

        <section id="sec-personal" class="admin-section">
            <div class="kpi-grid">
                <div class="kpi-card">
                    <span class="kpi-label">Personal activo</span>
                    <span class="kpi-value"><%= TotalPersonalActivo %></span>
                    <span class="kpi-help">Colaboradores considerados en el panel administrativo.</span>
                </div>
                <div class="kpi-card">
                    <span class="kpi-label">Solicitudes pendientes</span>
                    <span class="kpi-value"><%= TotalSolicitudesPendientes %></span>
                    <span class="kpi-help">Permisos o novedades esperando aprobación.</span>
                </div>
                <div class="kpi-card">
                    <span class="kpi-label">Vacaciones del mes</span>
                    <span class="kpi-value"><%= TotalVacacionesMes %></span>
                    <span class="kpi-help">Días programados en el mes consultado.</span>
                </div>
                <div class="kpi-card">
                    <span class="kpi-label">Vestimenta registrada</span>
                    <span class="kpi-value"><%= TotalVestimentaMes %></span>
                    <span class="kpi-help">Observaciones del mes actual.</span>
                </div>
                <div class="kpi-card">
                    <span class="kpi-label">Multas del mes</span>
                    <span class="kpi-value"><%= TotalMultasMes %></span>
                    <span class="kpi-help">Valor acumulado: <%= ValorMultasMes.ToString("0.00") %></span>
                </div>
            </div>

            <div class="admin-grid">
                <div class="admin-card span-4">
                    <div class="card-header">
                        <div>
                            <h3>Estado del personal hoy</h3>
                            <p>Distribución de asistencia en tiempo real.</p>
                        </div>
                    </div>
                    <div class="chart-wrap small">
                        <canvas id="chartPersonalState"></canvas>
                    </div>
                    <div class="stats-list" style="margin-top:16px;">
                        <div class="stats-item"><span>Trabajando</span><strong id="valTrabajando"><%= IndTrabajando %></strong></div>
                        <div class="stats-item"><span>En almuerzo</span><strong id="valAlmuerzo"><%= IndAlmuerzo %></strong></div>
                        <div class="stats-item"><span>Con permiso</span><strong id="valPermiso"><%= IndPermiso %></strong></div>
                        <div class="stats-item"><span>Visita clientes</span><strong id="valVisita"><%= IndVisita %></strong></div>
                        <div class="stats-item"><span>Ausente / fuera</span><strong id="valAusente"><%= IndAusente %></strong></div>
                    </div>
                </div>

                <div class="admin-card span-4">
                    <div class="card-header">
                        <div>
                            <h3>Distribución por área</h3>
                            <p>Composición del equipo administrativo configurado.</p>
                        </div>
                    </div>
                    <div class="chart-wrap small">
                        <canvas id="chartAreaDistribution"></canvas>
                    </div>
                </div>

                <div class="admin-card span-4">
                    <div class="card-header">
                        <div>
                            <h3>Resumen general del mes</h3>
                            <p>Lectura compacta de gestión interna.</p>
                        </div>
                    </div>
                    <div class="chart-wrap small">
                        <canvas id="chartReportSummary"></canvas>
                    </div>
                </div>

                <div class="admin-card span-12">
                    <div class="card-header">
                        <div>
                            <h3>Vista rápida por colaborador</h3>
                            <p>Selecciona a una persona para ver su resumen operativo, contacto y carga administrativa.</p>
                        </div>
                    </div>
                    <div class="toolbar">
                        <div class="toolbar-group">
                            <div class="field">
                                <label>Colaborador</label>
                                <asp:DropDownList ID="ddlPersonalUsuario" runat="server" CssClass="form-control" AutoPostBack="true" OnSelectedIndexChanged="ddlPersonalUsuario_SelectedIndexChanged"></asp:DropDownList>
                            </div>
                        </div>
                    </div>
                    <asp:Literal ID="litPersonalResumen" runat="server"></asp:Literal>
                </div>
            </div>
        </section>

        <section id="sec-horarios" class="admin-section">
            <div class="admin-card span-12">
                <div class="card-header">
                    <div>
                        <h2>Horarios</h2>
                        <p>Aquí queda toda la parte de asistencia y horarios agrupada dentro del módulo administrativo.</p>
                    </div>
                </div>
                <div class="horarios-subtabs">
                    <button type="button" data-horarios="horarios-diario" onclick="switchHorarioTab('horarios-diario'); return false;">Control diario</button>
                    <button type="button" data-horarios="horarios-reportes" onclick="switchHorarioTab('horarios-reportes'); return false;">Reportes</button>
                    <button type="button" data-horarios="horarios-auditoria" onclick="switchHorarioTab('horarios-auditoria'); return false;">Auditoría</button>
                    <button type="button" data-horarios="horarios-config" onclick="switchHorarioTab('horarios-config'); return false;">Configuración</button>
                </div>
            </div>

            <div id="horarios-diario" class="horarios-pane">
                <div class="admin-grid">
                    <div class="admin-card span-8">
                        <div class="card-header">
                            <div>
                                <h3>Solicitudes pendientes de aprobación</h3>
                                <p>Permisos, novedades y tiempos especiales por revisar.</p>
                            </div>
                            <span class="selected-chip"><asp:Label ID="lblSolicitudesCount" runat="server" Text="0"></asp:Label></span>
                        </div>
                        <div class="table-wrap">
                            <asp:GridView ID="gridSolicitudes" runat="server" AutoGenerateColumns="False" CssClass="rrhh-table" GridLines="None" ShowHeaderWhenEmpty="true" OnRowCommand="gridSolicitudes_RowCommand">
                                <Columns>
                                    <asp:BoundField DataField="NombreUsuario" HeaderText="Colaborador" />
                                    <asp:BoundField DataField="SubTipo" HeaderText="Tipo" />
                                    <asp:BoundField DataField="FechaInicio" HeaderText="Inicio" DataFormatString="{0:dd/MM/yyyy HH:mm}" />
                                    <asp:BoundField DataField="FechaFin" HeaderText="Fin" DataFormatString="{0:dd/MM/yyyy HH:mm}" />
                                    <asp:BoundField DataField="MinutosSolicitados" HeaderText="Min." />
                                    <asp:BoundField DataField="Observacion" HeaderText="Motivo" />
                                    <asp:TemplateField HeaderText="Acciones">
                                        <ItemTemplate>
                                            <div style="display:flex; gap:6px; flex-wrap:wrap;">
                                                <button type="button" class="btn-action btn-approve" onclick="abrirModalAprobacion('<%# Eval("IdNovedad") %>', '<%# Eval("NombreUsuario") %>', '<%# Eval("SubTipo") %>', '<%# Eval("MinutosSolicitados") %>')">Aprobar</button>
                                                <button type="button" class="btn-action btn-reject" onclick="abrirModalRechazo('<%# Eval("IdNovedad") %>', '<%# Eval("NombreUsuario") %>')">Rechazar</button>
                                            </div>
                                        </ItemTemplate>
                                    </asp:TemplateField>
                                </Columns>
                                <EmptyDataTemplate>
                                    <div class="rrhh-empty">No hay solicitudes pendientes de aprobación.</div>
                                </EmptyDataTemplate>
                            </asp:GridView>
                        </div>
                    </div>

                    <div class="admin-card span-4">
                        <div class="card-header">
                            <div>
                                <h3>Lectura rápida</h3>
                                <p>Apoyo visual del estado general de asistencia.</p>
                            </div>
                        </div>
                        <div class="note-box">
                            El control diario sigue usando la lógica actual de marcaciones, solicitudes, horas y auditoría. Lo agrupé aquí para que “Horarios” ya no dependa del acceso superior antiguo.
                        </div>
                        <div class="stats-list" style="margin-top:14px;">
                            <div class="stats-item"><span>Horarios configurados</span><strong><%= TotalPersonalConHorario %></strong></div>
                            <div class="stats-item"><span>Marcaciones del mes</span><strong><%= TotalMarcacionesMes %></strong></div>
                            <div class="stats-item"><span>Mes de análisis</span><strong><%= NombrePeriodoReporte %></strong></div>
                        </div>
                    </div>
                </div>
            </div>

            <div id="horarios-reportes" class="horarios-pane">
                <div class="admin-card span-12">
                    <div class="card-header">
                        <div>
                            <h3>Reportes de jornadas y diferencias</h3>
                            <p>Reportes diarios y mensuales del control horario.</p>
                        </div>
                    </div>

                    <div class="toolbar">
                        <div class="toolbar-group">
                            <div class="field">
                                <label>Tipo de reporte</label>
                                <asp:DropDownList ID="ddlTipoReporte" runat="server" CssClass="form-control" AutoPostBack="true" OnSelectedIndexChanged="ddlTipoReporte_SelectedIndexChanged">
                                    <asp:ListItem Value="Diario">Reporte diario detallado</asp:ListItem>
                                    <asp:ListItem Value="Mensual">Reporte mensual acumulado</asp:ListItem>
                                </asp:DropDownList>
                            </div>
                            <asp:PlaceHolder ID="phFiltroDiario" runat="server" Visible="true">
                                <div class="field">
                                    <label>Fecha</label>
                                    <asp:TextBox ID="txtFechaReporte" runat="server" TextMode="Date" CssClass="form-control"></asp:TextBox>
                                </div>
                            </asp:PlaceHolder>
                            <asp:PlaceHolder ID="phFiltroMensual" runat="server" Visible="false">
                                <div class="field">
                                    <label>Año</label>
                                    <asp:DropDownList ID="ddlAnio" runat="server" CssClass="form-control">
                                        <asp:ListItem>2026</asp:ListItem>
                                        <asp:ListItem>2025</asp:ListItem>
                                        <asp:ListItem>2024</asp:ListItem>
                                    </asp:DropDownList>
                                </div>
                                <div class="field">
                                    <label>Mes</label>
                                    <asp:DropDownList ID="ddlMes" runat="server" CssClass="form-control">
                                        <asp:ListItem Value="1">Enero</asp:ListItem>
                                        <asp:ListItem Value="2">Febrero</asp:ListItem>
                                        <asp:ListItem Value="3">Marzo</asp:ListItem>
                                        <asp:ListItem Value="4">Abril</asp:ListItem>
                                        <asp:ListItem Value="5">Mayo</asp:ListItem>
                                        <asp:ListItem Value="6">Junio</asp:ListItem>
                                        <asp:ListItem Value="7">Julio</asp:ListItem>
                                        <asp:ListItem Value="8">Agosto</asp:ListItem>
                                        <asp:ListItem Value="9">Septiembre</asp:ListItem>
                                        <asp:ListItem Value="10">Octubre</asp:ListItem>
                                        <asp:ListItem Value="11">Noviembre</asp:ListItem>
                                        <asp:ListItem Value="12">Diciembre</asp:ListItem>
                                    </asp:DropDownList>
                                </div>
                            </asp:PlaceHolder>
                        </div>

                        <div class="toolbar-group">
                            <asp:Button ID="btnFiltrar" runat="server" CssClass="btn-primary-soft" Text="Generar" OnClick="btnFiltrar_Click" />
                            <asp:Button ID="btnExportar" runat="server" CssClass="btn-primary-soft" Text="Exportar Excel" OnClick="btnExportar_Click" OnClientClick="return exportarReporteExcel();" CausesValidation="false" UseSubmitBehavior="false" />
                        </div>
                    </div>

                    <asp:PlaceHolder ID="phGridDiario" runat="server">
                        <div class="table-wrap">
                            <asp:GridView ID="gridReporteDiario" runat="server" AutoGenerateColumns="False" CssClass="rrhh-table" GridLines="None">
                                <Columns>
                                    <asp:BoundField DataField="NombreUsuario" HeaderText="Colaborador" />
                                    <asp:BoundField DataField="Fecha" HeaderText="Fecha" DataFormatString="{0:dd/MM/yyyy}" />
                                    <asp:BoundField DataField="HoraEntrada" HeaderText="Ingreso" DataFormatString="{0:HH:mm}" />
                                    <asp:BoundField DataField="HoraSalidaAlmuerzo" HeaderText="Sal. Almuerzo" DataFormatString="{0:HH:mm}" />
                                    <asp:BoundField DataField="HoraEntradaAlmuerzo" HeaderText="Reg. Almuerzo" DataFormatString="{0:HH:mm}" />
                                    <asp:BoundField DataField="HoraSalida" HeaderText="Salida" DataFormatString="{0:HH:mm}" />
                                    <asp:TemplateField HeaderText="Almuerzo">
                                        <ItemTemplate>
                                            <%# Eval("MinutosAlmuerzo") != DBNull.Value ? Eval("MinutosAlmuerzo") + " min" : "--" %>
                                        </ItemTemplate>
                                    </asp:TemplateField>
                                    <asp:TemplateField HeaderText="Total lab.">
                                        <ItemTemplate>
                                            <%# Eval("MinutosTrabajados") != DBNull.Value ? Math.Round(Convert.ToInt32(Eval("MinutosTrabajados"))/60.0, 1) + " hrs" : "--" %>
                                        </ItemTemplate>
                                    </asp:TemplateField>
                                    <asp:BoundField DataField="MinutosConcedidos" HeaderText="Min. concedidos" />
                                    <asp:BoundField DataField="MinutosUtilizados" HeaderText="Min. usados" />
                                    <asp:TemplateField HeaderText="Diferencia">
                                        <ItemTemplate>
                                            <span style='<%# ObtenerEstiloMinutosReporte(Eval("MinutosDiferencia")) %>'><%# FormatearMinutosReporte(Eval("MinutosDiferencia")) %></span>
                                        </ItemTemplate>
                                    </asp:TemplateField>
                                    <asp:BoundField DataField="AusenciasLaborales" HeaderText="Aus. lab." />
                                    <asp:BoundField DataField="AusenciasAutomaticas" HeaderText="Aus. auto." />
                                </Columns>
                                <EmptyDataTemplate>
                                    <div class="rrhh-empty">No se encontraron registros para la fecha seleccionada.</div>
                                </EmptyDataTemplate>
                            </asp:GridView>
                        </div>
                    </asp:PlaceHolder>

                    <asp:PlaceHolder ID="phGridMensual" runat="server" Visible="false">
                        <div class="table-wrap">
                            <asp:GridView ID="gridReporteMensual" runat="server" AutoGenerateColumns="False" CssClass="rrhh-table" GridLines="None">
                                <Columns>
                                    <asp:BoundField DataField="NombreUsuario" HeaderText="Colaborador" />
                                    <asp:BoundField DataField="DiasLaborados" HeaderText="Días laborados" />
                                    <asp:TemplateField HeaderText="Horas trabajadas">
                                        <ItemTemplate>
                                            <%# FormatearHorasReporte(Eval("HorasTrabajadas")) %>
                                        </ItemTemplate>
                                    </asp:TemplateField>
                                    <asp:BoundField DataField="NumeroPermisos" HeaderText="N° permisos" />
                                    <asp:TemplateField HeaderText="Horas autorizadas">
                                        <ItemTemplate>
                                            <%# FormatearHorasReporte(Eval("HorasAutorizadas")) %>
                                        </ItemTemplate>
                                    </asp:TemplateField>
                                    <asp:BoundField DataField="AusenciasLaborales" HeaderText="Aus. lab." />
                                    <asp:BoundField DataField="AusenciasDetectadas" HeaderText="Aus. auto." />
                                    <asp:BoundField DataField="MinutosConcedidos" HeaderText="Min. concedidos" />
                                    <asp:BoundField DataField="MinutosUtilizados" HeaderText="Min. usados" />
                                    <asp:TemplateField HeaderText="Diferencia acumulada">
                                        <ItemTemplate>
                                            <span style='<%# ObtenerEstiloMinutosReporte(Eval("DiferenciaAcumulada")) %>'><%# FormatearMinutosReporte(Eval("DiferenciaAcumulada")) %></span>
                                        </ItemTemplate>
                                    </asp:TemplateField>
                                </Columns>
                                <EmptyDataTemplate>
                                    <div class="rrhh-empty">No se encontraron registros para el mes y año seleccionados.</div>
                                </EmptyDataTemplate>
                            </asp:GridView>
                        </div>
                    </asp:PlaceHolder>
                </div>
            </div>

            <div id="horarios-auditoria" class="horarios-pane">
                <div class="admin-card span-12">
                    <div class="card-header">
                        <div>
                            <h3>Auditoría e historial de modificaciones</h3>
                            <p>Traza de cambios en horarios, configuraciones y aprobaciones.</p>
                        </div>
                    </div>
                    <div class="toolbar">
                        <div class="toolbar-group">
                            <div class="field">
                                <label>Colaborador</label>
                                <asp:DropDownList ID="ddlAuditoriaUsuario" runat="server" CssClass="form-control"></asp:DropDownList>
                            </div>
                            <div class="field">
                                <label>Fecha desde</label>
                                <asp:TextBox ID="txtAuditoriaDesde" runat="server" TextMode="Date" CssClass="form-control"></asp:TextBox>
                            </div>
                            <div class="field">
                                <label>Fecha hasta</label>
                                <asp:TextBox ID="txtAuditoriaHasta" runat="server" TextMode="Date" CssClass="form-control"></asp:TextBox>
                            </div>
                        </div>
                        <div class="toolbar-group">
                            <asp:Button ID="btnFiltrarAuditoria" runat="server" CssClass="btn-primary-soft" Text="Filtrar" OnClick="btnFiltrarAuditoria_Click" />
                            <asp:Button ID="btnLimpiarAuditoria" runat="server" CssClass="btn-primary-soft" Text="Limpiar" OnClick="btnLimpiarAuditoria_Click" />
                            <button type="button" class="btn-primary-soft" onclick="return exportarAuditoria('excel');">Excel</button>
                            <button type="button" class="btn-primary-soft" onclick="return exportarAuditoria('pdf');">PDF</button>
                        </div>
                    </div>
                    <div class="table-wrap">
                        <asp:GridView ID="gridAuditoria" runat="server" AutoGenerateColumns="False" CssClass="rrhh-table" GridLines="None" AllowPaging="true" PageSize="10" OnPageIndexChanging="gridAuditoria_PageIndexChanging">
                            <Columns>
                                <asp:BoundField DataField="FechaHora" HeaderText="Fecha y hora" DataFormatString="{0:dd/MM/yyyy HH:mm:ss}" />
                                <asp:BoundField DataField="NombreUsuario" HeaderText="Colaborador" />
                                <asp:BoundField DataField="AccionRealizada" HeaderText="Acción auditada" />
                                <asp:BoundField DataField="Motivo" HeaderText="Detalle / justificación" />
                                <asp:BoundField DataField="NombreAprobador" HeaderText="Administrador / aprobador" NullDisplayText="Sistema / Usuario" />
                            </Columns>
                            <PagerStyle CssClass="rrhh-pager" />
                            <EmptyDataTemplate>
                                <div class="rrhh-empty">No hay registros de auditoría almacenados.</div>
                            </EmptyDataTemplate>
                        </asp:GridView>
                    </div>
                </div>
            </div>

            <div id="horarios-config" class="horarios-pane">
                <div class="admin-grid">
                    <div class="admin-card span-6">
                        <div class="card-header">
                            <div>
                                <h3>Fin de semana global</h3>
                                <p>Fechas habilitadas para marcar fuera de semana.</p>
                            </div>
                        </div>
                        <label class="field">
                            <span class="label-like">Permiso global</span>
                            <asp:CheckBox ID="chkPermiteFinSemana" runat="server" />
                        </label>
                        <div class="note-box" style="margin:14px 0;">
                            Solo los sábados listados aquí estarán habilitados para timbrar. Si una fecha no aparece en la lista, queda bloqueada.
                        </div>
                        <div id="panelFinSemanaGlobal">
                            <div class="calendar-box" id="calendarFinSemanaGlobal"></div>
                            <div id="finSemanaGlobalSeleccionada" class="selected-dates"></div>
                            <div class="toolbar" style="margin-top:14px;">
                                <div class="toolbar-group">
                                    <asp:TextBox ID="txtFechaFinSemanaGlobal" runat="server" CssClass="form-control" Style="display:none;"></asp:TextBox>
                                    <asp:Button ID="btnAgregarFinSemanaGlobal" runat="server" CssClass="btn-primary-soft" Text="Agregar sábados seleccionados" OnClick="btnAgregarFinSemanaGlobal_Click" />
                                </div>
                            </div>
                            <div class="table-wrap">
                                <asp:GridView ID="gridFinSemanaGlobal" runat="server" AutoGenerateColumns="False" CssClass="rrhh-table" GridLines="None" DataKeyNames="IdFechaFinSemana" OnRowDeleting="gridFinSemanaGlobal_RowDeleting">
                                    <Columns>
                                        <asp:BoundField DataField="Fecha" HeaderText="Fecha" DataFormatString="{0:dd/MM/yyyy}" />
                                        <asp:BoundField DataField="NombreDia" HeaderText="Día" />
                                        <asp:TemplateField HeaderText="Acción">
                                            <ItemTemplate>
                                                <asp:Button ID="btnEliminarFinSemana" runat="server" CommandName="Delete" Text="Quitar" CssClass="btn-action btn-reject" OnClientClick="return confirm('¿Quitar esta fecha de fin de semana habilitada?');" />
                                            </ItemTemplate>
                                        </asp:TemplateField>
                                    </Columns>
                                    <EmptyDataTemplate>
                                        <div class="rrhh-empty">No hay fines de semana habilitados todavía.</div>
                                    </EmptyDataTemplate>
                                </asp:GridView>
                            </div>
                        </div>
                    </div>

                    <div class="admin-card span-6">
                        <div class="card-header">
                            <div>
                                <h3>Configuración del colaborador</h3>
                                <p>Sueldo base, entradas tempranas y horario semanal.</p>
                            </div>
                        </div>
                        <div class="field" style="margin-bottom:14px;">
                            <label>Seleccione colaborador</label>
                            <asp:DropDownList ID="ddlUsuariosHorario" runat="server" CssClass="form-control" AutoPostBack="true" OnSelectedIndexChanged="ddlUsuariosHorario_SelectedIndexChanged"></asp:DropDownList>
                        </div>
                        <div class="summary-panel">
                            <div class="summary-block">
                                <span class="small-label">Sueldo</span>
                                <asp:TextBox ID="txtSueldoColaborador" runat="server" CssClass="form-control" placeholder="0.00"></asp:TextBox>
                            </div>
                            <div class="summary-block">
                                <span class="small-label">Entrada anticipada</span>
                                <label style="display:flex; align-items:center; gap:8px; margin-top:10px;">
                                    <asp:CheckBox ID="chkPermitirEntradaTemprana" runat="server" />
                                    <span class="muted-copy">Permitir acceso antes de la hora por fechas</span>
                                </label>
                            </div>
                        </div>

                        <div id="panelEntradaTemprana" style="margin-top:16px;">
                            <asp:HiddenField ID="hfFechasEntradaTemprana" runat="server" />
                            <div class="calendar-box" id="calendarEntradaTemprana"></div>
                            <div id="entradaTempranaSeleccionadas" class="selected-dates"></div>
                            <div class="toolbar" style="margin-top:14px;">
                                <div class="toolbar-group">
                                    <asp:TextBox ID="txtFechaEntradaTemprana" runat="server" CssClass="form-control" Style="display:none;"></asp:TextBox>
                                    <asp:Button ID="btnAgregarEntradaTemprana" runat="server" CssClass="btn-primary-soft" Text="Agregar fechas seleccionadas" OnClick="btnAgregarEntradaTemprana_Click" />
                                </div>
                            </div>
                            <div class="table-wrap">
                                <asp:GridView ID="gridEntradaTemprana" runat="server" AutoGenerateColumns="False" CssClass="rrhh-table" GridLines="None" DataKeyNames="IdFechaEntradaTemprana" OnRowDeleting="gridEntradaTemprana_RowDeleting">
                                    <Columns>
                                        <asp:BoundField DataField="Fecha" HeaderText="Fecha" DataFormatString="{0:dd/MM/yyyy}" />
                                        <asp:BoundField DataField="NombreDia" HeaderText="Día" />
                                        <asp:TemplateField HeaderText="Acción">
                                            <ItemTemplate>
                                                <asp:Button ID="btnEliminarEntradaTemprana" runat="server" CommandName="Delete" Text="Quitar" CssClass="btn-action btn-reject" OnClientClick="return confirm('¿Quitar esta fecha de entrada temprana?');" />
                                            </ItemTemplate>
                                        </asp:TemplateField>
                                    </Columns>
                                    <EmptyDataTemplate>
                                        <div class="rrhh-empty">No hay fechas especiales de entrada anticipada para este colaborador.</div>
                                    </EmptyDataTemplate>
                                </asp:GridView>
                            </div>
                        </div>

                        <div class="toolbar" style="margin-top:16px;">
                            <div class="toolbar-group">
                                <asp:Button ID="btnGuardarConfiguracionUsuario" runat="server" CssClass="btn-primary-soft" Text="Guardar configuración del colaborador" OnClick="btnGuardarConfiguracionUsuario_Click" />
                            </div>
                        </div>
                    </div>

                    <div class="admin-card span-12">
                        <div class="card-header">
                            <div>
                                <h3>Horarios semanales del colaborador</h3>
                                <p>Configuración regular y edición puntual del horario.</p>
                            </div>
                        </div>
                        <div class="toolbar">
                            <div class="toolbar-group">
                                <div class="field">
                                    <label>Día de la semana</label>
                                    <asp:DropDownList ID="ddlDiaSemana" runat="server" CssClass="form-control">
                                        <asp:ListItem Value="0">Todos (lunes a viernes)</asp:ListItem>
                                        <asp:ListItem Value="1">Lunes</asp:ListItem>
                                        <asp:ListItem Value="2">Martes</asp:ListItem>
                                        <asp:ListItem Value="3">Miércoles</asp:ListItem>
                                        <asp:ListItem Value="4">Jueves</asp:ListItem>
                                        <asp:ListItem Value="5">Viernes</asp:ListItem>
                                        <asp:ListItem Value="6">Sábado</asp:ListItem>
                                        <asp:ListItem Value="7">Domingo</asp:ListItem>
                                    </asp:DropDownList>
                                </div>
                                <div class="field">
                                    <label>Hora entrada</label>
                                    <asp:TextBox ID="txtHoraEntrada" runat="server" TextMode="Time" CssClass="form-control"></asp:TextBox>
                                </div>
                                <div class="field">
                                    <label>Salida almuerzo</label>
                                    <asp:TextBox ID="txtSalidaAlmuerzo" runat="server" TextMode="Time" CssClass="form-control"></asp:TextBox>
                                </div>
                                <div class="field">
                                    <label>Entrada almuerzo</label>
                                    <asp:TextBox ID="txtEntradaAlmuerzo" runat="server" TextMode="Time" CssClass="form-control"></asp:TextBox>
                                </div>
                                <div class="field">
                                    <label>Hora salida</label>
                                    <asp:TextBox ID="txtHoraSalida" runat="server" TextMode="Time" CssClass="form-control"></asp:TextBox>
                                </div>
                            </div>
                            <div class="toolbar-group">
                                <asp:Button ID="btnGuardarHorario" runat="server" CssClass="btn-primary-soft" Text="Guardar horario" OnClick="btnGuardarHorario_Click" />
                            </div>
                        </div>
                        <div class="table-wrap">
                            <asp:GridView ID="gridHorarios" runat="server" AutoGenerateColumns="False" CssClass="rrhh-table" GridLines="None" DataKeyNames="IdHorario" OnRowDeleting="gridHorarios_RowDeleting" OnRowCommand="gridHorarios_RowCommand">
                                <Columns>
                                    <asp:BoundField DataField="NombreDia" HeaderText="Día" />
                                    <asp:TemplateField HeaderText="Entrada">
                                        <ItemTemplate><%# FormatearHora(Eval("HoraEntrada")) %></ItemTemplate>
                                    </asp:TemplateField>
                                    <asp:TemplateField HeaderText="Salida almuerzo">
                                        <ItemTemplate><%# FormatearHora(Eval("HoraSalidaAlmuerzo")) %></ItemTemplate>
                                    </asp:TemplateField>
                                    <asp:TemplateField HeaderText="Entrada almuerzo">
                                        <ItemTemplate><%# FormatearHora(Eval("HoraEntradaAlmuerzo")) %></ItemTemplate>
                                    </asp:TemplateField>
                                    <asp:TemplateField HeaderText="Salida">
                                        <ItemTemplate><%# FormatearHora(Eval("HoraSalida")) %></ItemTemplate>
                                    </asp:TemplateField>
                                    <asp:TemplateField HeaderText="Acción">
                                        <ItemTemplate>
                                            <div style="display:flex; gap:6px; flex-wrap:wrap;">
                                                <asp:Button ID="btnEditarHorario" runat="server" CommandName="EditarHorario" CommandArgument='<%# Eval("IdHorario") %>' Text="Editar" CssClass="btn-action btn-approve" />
                                                <asp:Button ID="btnEliminarHorario" runat="server" CommandName="Delete" Text="Eliminar" CssClass="btn-action btn-reject" OnClientClick="return confirm('¿Seguro que deseas eliminar este horario?');" />
                                            </div>
                                        </ItemTemplate>
                                    </asp:TemplateField>
                                </Columns>
                                <EmptyDataTemplate>
                                    <div class="rrhh-empty">Este colaborador no tiene horarios específicos configurados todavía.</div>
                                </EmptyDataTemplate>
                            </asp:GridView>
                        </div>
                    </div>
                </div>
            </div>
        </section>

        <section id="sec-vacaciones" class="admin-section">
            <div class="admin-grid">
                <div class="admin-card span-5">
                    <div class="card-header">
                        <div>
                            <h3>Calendario mensual de vacaciones</h3>
                            <p>Selecciona días y guárdalos por colaborador.</p>
                        </div>
                    </div>
                    <div class="toolbar">
                        <div class="toolbar-group">
                            <div class="field">
                                <label>Colaborador</label>
                                <asp:DropDownList ID="ddlVacacionesUsuario" runat="server" CssClass="form-control" AutoPostBack="true" OnSelectedIndexChanged="ddlVacacionesUsuario_SelectedIndexChanged"></asp:DropDownList>
                            </div>
                        </div>
                    </div>
                    <div class="calendar-box" id="calendarVacaciones"></div>
                    <div id="vacacionesSeleccionadas" class="selected-dates"></div>
                    <div class="toolbar" style="margin-top:14px;">
                        <div class="toolbar-group">
                            <asp:TextBox ID="txtFechaVacaciones" runat="server" CssClass="form-control" Style="display:none;"></asp:TextBox>
                            <asp:Button ID="btnGuardarVacaciones" runat="server" CssClass="btn-primary-soft" Text="Guardar fechas seleccionadas" OnClick="btnGuardarVacaciones_Click" />
                        </div>
                    </div>
                </div>
                <div class="admin-card span-7">
                    <div class="card-header">
                        <div>
                            <h3>Vacaciones registradas</h3>
                            <p>Listado cronológico del colaborador seleccionado.</p>
                        </div>
                    </div>
                    <div class="table-wrap">
                        <asp:GridView ID="gridVacaciones" runat="server" AutoGenerateColumns="False" CssClass="admin-table" GridLines="None" DataKeyNames="IdVacacion" OnRowDeleting="gridVacaciones_RowDeleting">
                            <Columns>
                                <asp:BoundField DataField="Fecha" HeaderText="Fecha" DataFormatString="{0:dd/MM/yyyy}" />
                                <asp:BoundField DataField="NombreDia" HeaderText="Día" />
                                <asp:TemplateField HeaderText="Acción">
                                    <ItemTemplate>
                                        <asp:Button ID="btnEliminarVacacion" runat="server" CommandName="Delete" Text="Eliminar" CssClass="btn-action btn-reject" OnClientClick="return confirm('¿Eliminar esta fecha de vacaciones?');" />
                                    </ItemTemplate>
                                </asp:TemplateField>
                            </Columns>
                            <EmptyDataTemplate>
                                <div class="empty-box">No hay fechas de vacaciones registradas para este colaborador.</div>
                            </EmptyDataTemplate>
                        </asp:GridView>
                    </div>
                </div>
            </div>
        </section>

        <section id="sec-vestimenta" class="admin-section">
            <div class="admin-grid">
                <div class="admin-card span-5">
                    <div class="card-header">
                        <div>
                            <h3>Registro de vestimenta</h3>
                            <p>La fecha se toma automáticamente; solo se registra la observación.</p>
                        </div>
                    </div>
                    <div class="toolbar">
                        <div class="toolbar-group">
                            <div class="field">
                                <label>Colaborador</label>
                                <asp:DropDownList ID="ddlVestimentaUsuario" runat="server" CssClass="form-control" AutoPostBack="true" OnSelectedIndexChanged="ddlVestimentaUsuario_SelectedIndexChanged"></asp:DropDownList>
                            </div>
                        </div>
                    </div>
                    <div class="field">
                        <label>Observación</label>
                        <asp:TextBox ID="txtVestimentaObservacion" runat="server" CssClass="admin-textarea" TextMode="MultiLine"></asp:TextBox>
                    </div>
                    <div class="toolbar" style="margin-top:14px;">
                        <div class="toolbar-group">
                            <asp:Button ID="btnGuardarVestimenta" runat="server" CssClass="btn-primary-soft" Text="Guardar observación" OnClick="btnGuardarVestimenta_Click" />
                        </div>
                    </div>
                </div>
                <div class="admin-card span-7">
                    <div class="card-header">
                        <div>
                            <h3>Historial de observaciones</h3>
                            <p>Incidencias registradas por vestimenta.</p>
                        </div>
                    </div>
                    <div class="table-wrap">
                        <asp:GridView ID="gridVestimenta" runat="server" AutoGenerateColumns="False" CssClass="admin-table" GridLines="None" DataKeyNames="IdVestimenta" OnRowDeleting="gridVestimenta_RowDeleting">
                            <Columns>
                                <asp:BoundField DataField="FechaRegistro" HeaderText="Fecha" DataFormatString="{0:dd/MM/yyyy}" />
                                <asp:BoundField DataField="Observacion" HeaderText="Observación" />
                                <asp:TemplateField HeaderText="Acción">
                                    <ItemTemplate>
                                        <asp:Button ID="btnEliminarVestimenta" runat="server" CommandName="Delete" Text="Eliminar" CssClass="btn-action btn-reject" OnClientClick="return confirm('¿Eliminar esta observación?');" />
                                    </ItemTemplate>
                                </asp:TemplateField>
                            </Columns>
                            <EmptyDataTemplate>
                                <div class="empty-box">No hay observaciones de vestimenta registradas.</div>
                            </EmptyDataTemplate>
                        </asp:GridView>
                    </div>
                </div>
            </div>
        </section>

        <section id="sec-multas" class="admin-section">
            <div class="admin-grid">
                <div class="admin-card span-5">
                    <div class="card-header">
                        <div>
                            <h3>Registro de multas</h3>
                            <p>Guarda fecha, valor y observación de cada multa.</p>
                        </div>
                    </div>
                    <div class="toolbar">
                        <div class="toolbar-group">
                            <div class="field">
                                <label>Colaborador</label>
                                <asp:DropDownList ID="ddlMultasUsuario" runat="server" CssClass="form-control" AutoPostBack="true" OnSelectedIndexChanged="ddlMultasUsuario_SelectedIndexChanged"></asp:DropDownList>
                            </div>
                            <div class="field">
                                <label>Fecha</label>
                                <asp:TextBox ID="txtFechaMulta" runat="server" TextMode="Date" CssClass="form-control"></asp:TextBox>
                            </div>
                        </div>
                    </div>
                    <div class="field">
                        <label>Valor</label>
                        <asp:TextBox ID="txtValorMulta" runat="server" TextMode="Number" CssClass="form-control"></asp:TextBox>
                    </div>
                    <div class="field" style="margin-top:12px;">
                        <label>Observación</label>
                        <asp:TextBox ID="txtObservacionMulta" runat="server" CssClass="admin-textarea" TextMode="MultiLine"></asp:TextBox>
                    </div>
                    <div class="toolbar" style="margin-top:14px;">
                        <div class="toolbar-group">
                            <asp:Button ID="btnGuardarMulta" runat="server" CssClass="btn-primary-soft" Text="Guardar multa" OnClick="btnGuardarMulta_Click" />
                        </div>
                    </div>
                </div>
                <div class="admin-card span-7">
                    <div class="card-header">
                        <div>
                            <h3>Historial de multas</h3>
                            <p>Detalle registrado para el colaborador seleccionado.</p>
                        </div>
                    </div>
                    <div class="table-wrap">
                        <asp:GridView ID="gridMultas" runat="server" AutoGenerateColumns="False" CssClass="admin-table" GridLines="None" DataKeyNames="IdMulta" OnRowDeleting="gridMultas_RowDeleting">
                            <Columns>
                                <asp:BoundField DataField="Fecha" HeaderText="Fecha" DataFormatString="{0:dd/MM/yyyy}" />
                                <asp:BoundField DataField="Valor" HeaderText="Valor" DataFormatString="{0:N2}" />
                                <asp:BoundField DataField="Observacion" HeaderText="Observación" />
                                <asp:TemplateField HeaderText="Acción">
                                    <ItemTemplate>
                                        <asp:Button ID="btnEliminarMulta" runat="server" CommandName="Delete" Text="Eliminar" CssClass="btn-action btn-reject" OnClientClick="return confirm('¿Eliminar esta multa?');" />
                                    </ItemTemplate>
                                </asp:TemplateField>
                            </Columns>
                            <EmptyDataTemplate>
                                <div class="empty-box">No hay multas registradas para este colaborador.</div>
                            </EmptyDataTemplate>
                        </asp:GridView>
                    </div>
                </div>
            </div>
        </section>

        <section id="sec-reportes" class="admin-section">
            <div class="admin-card span-12">
                <div class="card-header">
                    <div>
                        <h2>Reportes generales</h2>
                        <p>Visión consolidada del módulo administrativo con asistencia, vacaciones, multas y observaciones.</p>
                    </div>
                </div>
                <div class="toolbar">
                    <div class="toolbar-group">
                        <div class="field">
                            <label>Año</label>
                            <asp:DropDownList ID="ddlReporteGeneralAnio" runat="server" CssClass="form-control">
                                <asp:ListItem>2026</asp:ListItem>
                                <asp:ListItem>2025</asp:ListItem>
                                <asp:ListItem>2024</asp:ListItem>
                            </asp:DropDownList>
                        </div>
                        <div class="field">
                            <label>Mes</label>
                            <asp:DropDownList ID="ddlReporteGeneralMes" runat="server" CssClass="form-control">
                                <asp:ListItem Value="1">Enero</asp:ListItem>
                                <asp:ListItem Value="2">Febrero</asp:ListItem>
                                <asp:ListItem Value="3">Marzo</asp:ListItem>
                                <asp:ListItem Value="4">Abril</asp:ListItem>
                                <asp:ListItem Value="5">Mayo</asp:ListItem>
                                <asp:ListItem Value="6">Junio</asp:ListItem>
                                <asp:ListItem Value="7">Julio</asp:ListItem>
                                <asp:ListItem Value="8">Agosto</asp:ListItem>
                                <asp:ListItem Value="9">Septiembre</asp:ListItem>
                                <asp:ListItem Value="10">Octubre</asp:ListItem>
                                <asp:ListItem Value="11">Noviembre</asp:ListItem>
                                <asp:ListItem Value="12">Diciembre</asp:ListItem>
                            </asp:DropDownList>
                        </div>
                    </div>
                    <div class="toolbar-group">
                        <asp:Button ID="btnActualizarReportesGenerales" runat="server" CssClass="btn-primary-soft" Text="Actualizar reportes" OnClick="btnActualizarReportesGenerales_Click" />
                    </div>
                </div>
            </div>

            <div class="kpi-grid">
                <div class="kpi-card">
                    <span class="kpi-label">Horas / marcaciones</span>
                    <span class="kpi-value"><%= TotalMarcacionesMes %></span>
                    <span class="kpi-help">Marcaciones registradas durante el periodo.</span>
                </div>
                <div class="kpi-card">
                    <span class="kpi-label">Vacaciones</span>
                    <span class="kpi-value"><%= TotalVacacionesMes %></span>
                    <span class="kpi-help">Días cargados en el mes seleccionado.</span>
                </div>
                <div class="kpi-card">
                    <span class="kpi-label">Vestimenta</span>
                    <span class="kpi-value"><%= TotalVestimentaMes %></span>
                    <span class="kpi-help">Observaciones administrativas del mes.</span>
                </div>
                <div class="kpi-card">
                    <span class="kpi-label">Multas</span>
                    <span class="kpi-value"><%= TotalMultasMes %></span>
                    <span class="kpi-help">Registros con impacto económico o disciplinario.</span>
                </div>
                <div class="kpi-card">
                    <span class="kpi-label">Valor multas</span>
                    <span class="kpi-value"><%= ValorMultasMes.ToString("0.00") %></span>
                    <span class="kpi-help">Total monetario acumulado del mes.</span>
                </div>
            </div>

            <div class="admin-grid">
                <div class="admin-card span-6">
                    <div class="card-header">
                        <div>
                            <h3>Top multas del mes</h3>
                            <p>Colaboradores con mayor número o valor acumulado.</p>
                        </div>
                    </div>
                    <div class="table-wrap">
                        <asp:GridView ID="gridTopMultas" runat="server" AutoGenerateColumns="False" CssClass="admin-table" GridLines="None">
                            <Columns>
                                <asp:BoundField DataField="NombreUsuario" HeaderText="Colaborador" />
                                <asp:BoundField DataField="TotalMultas" HeaderText="Multas" />
                                <asp:BoundField DataField="ValorAcumulado" HeaderText="Valor" DataFormatString="{0:N2}" />
                            </Columns>
                            <EmptyDataTemplate>
                                <div class="empty-box">No hay multas registradas para el periodo consultado.</div>
                            </EmptyDataTemplate>
                        </asp:GridView>
                    </div>
                </div>

                <div class="admin-card span-6">
                    <div class="card-header">
                        <div>
                            <h3>Top observaciones de vestimenta</h3>
                            <p>Resumen de incidencias por colaborador.</p>
                        </div>
                    </div>
                    <div class="table-wrap">
                        <asp:GridView ID="gridTopVestimenta" runat="server" AutoGenerateColumns="False" CssClass="admin-table" GridLines="None">
                            <Columns>
                                <asp:BoundField DataField="NombreUsuario" HeaderText="Colaborador" />
                                <asp:BoundField DataField="Observaciones" HeaderText="Observaciones" />
                                <asp:BoundField DataField="UltimaFecha" HeaderText="Última fecha" DataFormatString="{0:dd/MM/yyyy}" />
                            </Columns>
                            <EmptyDataTemplate>
                                <div class="empty-box">No hay observaciones de vestimenta en el periodo consultado.</div>
                            </EmptyDataTemplate>
                        </asp:GridView>
                    </div>
                </div>
            </div>
        </section>

        <section id="sec-ficha" class="admin-section">
            <div class="admin-grid">
                <div class="admin-card span-12">
                    <div class="card-header">
                        <div>
                            <h2>Ficha personal</h2>
                            <p>Resumen integral y datos editables del colaborador seleccionado.</p>
                        </div>
                    </div>
                    <div class="toolbar">
                        <div class="toolbar-group">
                            <div class="field">
                                <label>Colaborador</label>
                                <asp:DropDownList ID="ddlFichaUsuario" runat="server" CssClass="form-control" AutoPostBack="true" OnSelectedIndexChanged="ddlFichaUsuario_SelectedIndexChanged"></asp:DropDownList>
                            </div>
                        </div>
                    </div>
                </div>

                <div class="admin-card span-5">
                    <div class="card-header">
                        <div>
                            <h3>Resumen del colaborador</h3>
                            <p>Información general consolidada.</p>
                        </div>
                    </div>
                    <asp:Literal ID="litFichaResumen" runat="server"></asp:Literal>
                </div>

                <div class="admin-card span-7">
                    <div class="card-header">
                        <div>
                            <h3>Información editable</h3>
                            <p>Datos internos que alimentan la ficha personal.</p>
                        </div>
                    </div>
                    <div class="admin-grid" style="gap:12px;">
                        <div class="field span-6">
                            <label>Área</label>
                            <asp:TextBox ID="txtFichaArea" runat="server" CssClass="form-control"></asp:TextBox>
                        </div>
                        <div class="field span-6">
                            <label>Cargo</label>
                            <asp:TextBox ID="txtFichaCargo" runat="server" CssClass="form-control"></asp:TextBox>
                        </div>
                        <div class="field span-6">
                            <label>Jefe inmediato</label>
                            <asp:TextBox ID="txtFichaJefe" runat="server" CssClass="form-control"></asp:TextBox>
                        </div>
                        <div class="field span-6">
                            <label>Correo corporativo</label>
                            <asp:TextBox ID="txtFichaCorreoCorporativo" runat="server" CssClass="form-control"></asp:TextBox>
                        </div>
                        <div class="field span-4">
                            <label>Teléfono</label>
                            <asp:TextBox ID="txtFichaTelefono" runat="server" CssClass="form-control"></asp:TextBox>
                        </div>
                        <div class="field span-4">
                            <label>Celular</label>
                            <asp:TextBox ID="txtFichaCelular" runat="server" CssClass="form-control"></asp:TextBox>
                        </div>
                        <div class="field span-4">
                            <label>Tipo de contrato</label>
                            <asp:TextBox ID="txtFichaTipoContrato" runat="server" CssClass="form-control"></asp:TextBox>
                        </div>
                        <div class="field span-4">
                            <label>Fecha de ingreso</label>
                            <asp:TextBox ID="txtFichaFechaIngreso" runat="server" TextMode="Date" CssClass="form-control"></asp:TextBox>
                        </div>
                        <div class="field span-8">
                            <label>Observaciones</label>
                            <asp:TextBox ID="txtFichaObservaciones" runat="server" CssClass="admin-textarea" TextMode="MultiLine"></asp:TextBox>
                        </div>
                    </div>
                    <div class="toolbar" style="margin-top:16px;">
                        <div class="toolbar-group">
                            <asp:Button ID="btnGuardarFicha" runat="server" CssClass="btn-primary-soft" Text="Guardar ficha personal" OnClick="btnGuardarFicha_Click" />
                        </div>
                    </div>
                </div>

                <div class="admin-card span-4">
                    <div class="card-header">
                        <div>
                            <h3>Vacaciones</h3>
                            <p>Próximas fechas registradas.</p>
                        </div>
                    </div>
                    <asp:Literal ID="litFichaVacaciones" runat="server"></asp:Literal>
                </div>

                <div class="admin-card span-4">
                    <div class="card-header">
                        <div>
                            <h3>Vestimenta</h3>
                            <p>Últimas observaciones cargadas.</p>
                        </div>
                    </div>
                    <asp:Literal ID="litFichaVestimenta" runat="server"></asp:Literal>
                </div>

                <div class="admin-card span-4">
                    <div class="card-header">
                        <div>
                            <h3>Multas</h3>
                            <p>Resumen disciplinario y económico.</p>
                        </div>
                    </div>
                    <asp:Literal ID="litFichaMultas" runat="server"></asp:Literal>
                </div>

                <div class="admin-card span-12">
                    <div class="card-header">
                        <div>
                            <h3>Historial salarial</h3>
                            <p>Cambios registrados del sueldo base del colaborador.</p>
                        </div>
                    </div>
                    <div class="table-wrap">
                        <asp:GridView ID="gridHistorialSalarial" runat="server" AutoGenerateColumns="False" CssClass="admin-table" GridLines="None">
                            <Columns>
                                <asp:BoundField DataField="FechaVigencia" HeaderText="Fecha de vigencia" DataFormatString="{0:dd/MM/yyyy}" />
                                <asp:BoundField DataField="SueldoAnterior" HeaderText="Sueldo anterior" DataFormatString="{0:N2}" />
                                <asp:BoundField DataField="NuevoSueldo" HeaderText="Nuevo sueldo" DataFormatString="{0:N2}" />
                                <asp:BoundField DataField="Motivo" HeaderText="Motivo" />
                            </Columns>
                            <EmptyDataTemplate>
                                <div class="empty-box">Todavía no hay cambios salariales registrados para este colaborador.</div>
                            </EmptyDataTemplate>
                        </asp:GridView>
                    </div>
                </div>
            </div>
        </section>
    </div>

    <div id="modalAprobar" class="rrhh-modal">
        <div class="rrhh-modal-content">
            <div class="rrhh-modal-header">
                <h3>Confirmar aprobación</h3>
                <span class="rrhh-close" onclick="document.getElementById('modalAprobar').style.display='none'">&times;</span>
            </div>
            <div class="rrhh-modal-body">
                <p>Vas a aprobar la solicitud para <strong id="lblAprobarUsuario">--</strong>.</p>
                <p style="font-size:.84rem; color:#64748b;">Tipo de solicitud: <span id="lblAprobarTipo">--</span></p>
                <div class="field">
                    <label for="txtMinutosAprobados">Minutos aprobados de ausencia</label>
                    <input type="number" id="txtMinutosAprobados" class="form-control" min="0" />
                </div>
                <div class="field">
                    <label for="txtComentariosAprobacion">Comentarios</label>
                    <textarea id="txtComentariosAprobacion" class="admin-textarea"></textarea>
                </div>
            </div>
            <div class="rrhh-modal-footer">
                <button type="button" class="btn-action btn-reject" onclick="document.getElementById('modalAprobar').style.display='none'">Cancelar</button>
                <asp:Button ID="btnPostAprobar" runat="server" CssClass="btn-primary-soft" Text="Aprobar solicitud" OnClick="btnPostAprobar_Click" OnClientClick="return prepararAprobacion();" />
            </div>
        </div>
    </div>

    <div id="modalRechazar" class="rrhh-modal">
        <div class="rrhh-modal-content">
            <div class="rrhh-modal-header">
                <h3>Rechazar solicitud</h3>
                <span class="rrhh-close" onclick="document.getElementById('modalRechazar').style.display='none'">&times;</span>
            </div>
            <div class="rrhh-modal-body">
                <p>Vas a rechazar la solicitud de <strong id="lblRechazarUsuario">--</strong>.</p>
                <div class="field">
                    <label for="txtMotivoRechazo">Motivo del rechazo</label>
                    <textarea id="txtMotivoRechazo" class="admin-textarea"></textarea>
                </div>
            </div>
            <div class="rrhh-modal-footer">
                <button type="button" class="btn-action btn-reject" onclick="document.getElementById('modalRechazar').style.display='none'">Cancelar</button>
                <asp:Button ID="btnPostRechazar" runat="server" CssClass="btn-primary-soft" Text="Confirmar rechazo" OnClick="btnPostRechazar_Click" OnClientClick="return prepararRechazo();" />
            </div>
        </div>
    </div>

    <script>
        function closeModuleMenus() {
            var menus = document.querySelectorAll('.module-menu');
            var triggers = document.querySelectorAll('.module-trigger');
            for (var i = 0; i < menus.length; i++) {
                menus[i].classList.remove('open');
            }
            for (var j = 0; j < triggers.length; j++) {
                triggers[j].classList.remove('active');
            }
        }

        function toggleModuleMenu(trigger, menuId) {
            var menu = document.getElementById(menuId);
            var shouldOpen = menu && !menu.classList.contains('open');
            closeModuleMenus();
            if (shouldOpen && menu) {
                menu.classList.add('open');
                trigger.classList.add('active');
            }
        }

        document.addEventListener('click', function (event) {
            if (!event.target.closest('.module-dropdown')) {
                closeModuleMenus();
            }
        });

        function switchTab(tabId) {
            var sections = document.querySelectorAll('.admin-section');
            for (var i = 0; i < sections.length; i++) {
                sections[i].style.display = 'none';
            }

            var target = document.getElementById('sec-' + tabId.replace('tab-', ''));
            if (target) {
                target.style.display = 'flex';
            }

            var hidden = document.getElementById('hfActiveTab');
            if (hidden) {
                hidden.value = tabId;
            }

            closeModuleMenus();
        }

        function switchHorarioTab(tabId) {
            var panes = document.querySelectorAll('.horarios-pane');
            var buttons = document.querySelectorAll('.horarios-subtabs button');
            for (var i = 0; i < panes.length; i++) {
                panes[i].style.display = 'none';
            }
            for (var j = 0; j < buttons.length; j++) {
                buttons[j].classList.remove('active');
            }

            var target = document.getElementById(tabId);
            if (target) {
                target.style.display = 'block';
            }

            var button = document.querySelector('.horarios-subtabs button[data-horarios="' + tabId + '"]');
            if (button) {
                button.classList.add('active');
            }

            var hidden = document.getElementById('hfHorariosTab');
            if (hidden) {
                hidden.value = tabId;
            }
        }

        function seleccionarModulo(tabId, userId) {
            var tab = document.getElementById('hfShortcutTab');
            var user = document.getElementById('hfShortcutUserId');
            if (tab) {
                tab.value = tabId;
            }
            if (user) {
                user.value = userId || '';
            }
            var btn = document.getElementById('<%= btnShortcutSelect.ClientID %>');
            if (btn) {
                btn.click();
            }
        }

        function seleccionarHorarioSubtab(tabInterno) {
            var tab = document.getElementById('hfShortcutTab');
            var sub = document.getElementById('hfHorariosTab');
            if (tab) {
                tab.value = 'tab-horarios';
            }
            if (sub) {
                sub.value = tabInterno;
            }
            var btn = document.getElementById('<%= btnShortcutSelect.ClientID %>');
            if (btn) {
                btn.click();
            }
        }

        function abrirModalAprobacion(novedadId, usuario, tipo, minutos) {
            document.getElementById('<%= hfSelectedNovedadId.ClientID %>').value = novedadId;
            document.getElementById('lblAprobarUsuario').textContent = usuario;
            document.getElementById('lblAprobarTipo').textContent = tipo;
            document.getElementById('txtMinutosAprobados').value = minutos;
            document.getElementById('txtComentariosAprobacion').value = 'Solicitud aprobada correctamente.';
            document.getElementById('modalAprobar').style.display = 'flex';
        }

        function prepararAprobacion() {
            var min = document.getElementById('txtMinutosAprobados').value;
            if (!min || parseInt(min, 10) < 0) {
                alert('Indique una cantidad de minutos válida.');
                return false;
            }
            document.getElementById('<%= hfAprobacionMinutos.ClientID %>').value = min;
            document.getElementById('<%= hfAprobacionComentario.ClientID %>').value = document.getElementById('txtComentariosAprobacion').value;
            return true;
        }

        function abrirModalRechazo(novedadId, usuario) {
            document.getElementById('<%= hfSelectedNovedadId.ClientID %>').value = novedadId;
            document.getElementById('lblRechazarUsuario').textContent = usuario;
            document.getElementById('txtMotivoRechazo').value = '';
            document.getElementById('modalRechazar').style.display = 'flex';
        }

        function prepararRechazo() {
            var motivo = document.getElementById('txtMotivoRechazo').value.trim();
            if (!motivo) {
                alert('Debe justificar el motivo del rechazo.');
                return false;
            }
            document.getElementById('<%= hfRechazoMotivo.ClientID %>').value = motivo;
            return true;
        }

        function exportarAuditoria(formato) {
            var usuario = document.getElementById('<%= ddlAuditoriaUsuario.ClientID %>');
            var desde = document.getElementById('<%= txtAuditoriaDesde.ClientID %>');
            var hasta = document.getElementById('<%= txtAuditoriaHasta.ClientID %>');
            var url = '<%= ResolveUrl("~/rrhh/AsistenciaAdmin.aspx") %>?auditExport=' + encodeURIComponent(formato);

            if (usuario && usuario.value) {
                url += '&auditUsuarioId=' + encodeURIComponent(usuario.value);
            }
            if (desde && desde.value) {
                url += '&auditDesde=' + encodeURIComponent(desde.value);
            }
            if (hasta && hasta.value) {
                url += '&auditHasta=' + encodeURIComponent(hasta.value);
            }

            window.open(url, '_blank');
            return false;
        }

        function exportarReporteExcel() {
            var tipo = document.getElementById('<%= ddlTipoReporte.ClientID %>');
            var fecha = document.getElementById('<%= txtFechaReporte.ClientID %>');
            var anio = document.getElementById('<%= ddlAnio.ClientID %>');
            var mes = document.getElementById('<%= ddlMes.ClientID %>');
            var url = '<%= ResolveUrl("~/rrhh/AsistenciaAdmin.aspx") %>?reportExport=excel';

            if (tipo && tipo.value) {
                url += '&reportType=' + encodeURIComponent(tipo.value);
            }
            if (fecha && fecha.value) {
                url += '&reportFecha=' + encodeURIComponent(fecha.value);
            }
            if (anio && anio.value) {
                url += '&reportAnio=' + encodeURIComponent(anio.value);
            }
            if (mes && mes.value) {
                url += '&reportMes=' + encodeURIComponent(mes.value);
            }

            window.open(url, '_blank');
            return false;
        }

        function buildCalendar(calendarId, hiddenId, selectedId, onlySaturday) {
            var hidden = document.getElementById(hiddenId);
            var $calendar = $('#' + calendarId);
            var $selected = $('#' + selectedId);

            if (!hidden || !$calendar.length || !$selected.length || !window.jQuery || !$.datepicker) {
                return;
            }

            var selectedDates = hidden.value ? hidden.value.split(',').filter(Boolean) : [];

            function sync() {
                selectedDates.sort();
                hidden.value = selectedDates.join(',');
                $selected.empty();
                if (!selectedDates.length) {
                    $selected.append('<span class="selected-chip">No hay fechas seleccionadas</span>');
                    return;
                }
                for (var i = 0; i < selectedDates.length; i++) {
                    var parts = selectedDates[i].split('-');
                    var text = parts.length === 3 ? (parts[2] + '/' + parts[1] + '/' + parts[0]) : selectedDates[i];
                    $selected.append('<span class="selected-chip">' + text + '</span>');
                }
            }

            $calendar.datepicker('destroy');
            $calendar.datepicker({
                dateFormat: 'yy-mm-dd',
                beforeShowDay: function (date) {
                    var key = $.datepicker.formatDate('yy-mm-dd', date);
                    if (onlySaturday && date.getDay() !== 6) {
                        return [false, ''];
                    }
                    return [true, selectedDates.indexOf(key) >= 0 ? 'rrhh-date-selected' : ''];
                },
                onSelect: function (dateText) {
                    var index = selectedDates.indexOf(dateText);
                    if (index >= 0) {
                        selectedDates.splice(index, 1);
                    } else {
                        selectedDates.push(dateText);
                    }
                    sync();
                    $calendar.datepicker('refresh');
                }
            });

            sync();
        }

        function initEntradaTempranaCalendar() {
            var hidden = document.getElementById('<%= hfFechasEntradaTemprana.ClientID %>');
            var legacy = document.getElementById('<%= txtFechaEntradaTemprana.ClientID %>');
            buildCalendar('calendarEntradaTemprana', '<%= hfFechasEntradaTemprana.ClientID %>', 'entradaTempranaSeleccionadas', false);
            if (hidden && legacy) {
                legacy.value = hidden.value;
                hidden.addEventListener('change', function () {
                    legacy.value = hidden.value;
                });
            }
        }

        function initFinSemanaGlobalCalendar() {
            buildCalendar('calendarFinSemanaGlobal', '<%= txtFechaFinSemanaGlobal.ClientID %>', 'finSemanaGlobalSeleccionada', true);
        }

        function initVacacionesCalendar() {
            buildCalendar('calendarVacaciones', 'hfFechasVacaciones', 'vacacionesSeleccionadas', false);
            var hidden = document.getElementById('hfFechasVacaciones');
            var legacy = document.getElementById('<%= txtFechaVacaciones.ClientID %>');
            if (hidden && legacy) {
                legacy.value = hidden.value;
                hidden.addEventListener('change', function () {
                    legacy.value = hidden.value;
                });
            }
        }

        function togglePolicyPanels() {
            var finSemanaCheck = document.getElementById('<%= chkPermiteFinSemana.ClientID %>');
            var entradaCheck = document.getElementById('<%= chkPermitirEntradaTemprana.ClientID %>');
            var finSemanaPanel = document.getElementById('panelFinSemanaGlobal');
            var entradaPanel = document.getElementById('panelEntradaTemprana');

            if (finSemanaCheck && finSemanaPanel) {
                finSemanaPanel.style.display = finSemanaCheck.checked ? 'block' : 'none';
            }
            if (entradaCheck && entradaPanel) {
                entradaPanel.style.display = entradaCheck.checked ? 'block' : 'none';
            }
        }

        function initCharts() {
            if (!window.Chart) {
                return;
            }

            var personalCanvas = document.getElementById('chartPersonalState');
            if (personalCanvas) {
                new Chart(personalCanvas.getContext('2d'), {
                    type: 'doughnut',
                    data: {
                        labels: ['Trabajando', 'En almuerzo', 'Con permiso', 'Visita clientes', 'Ausente'],
                        datasets: [{
                            data: [
                                parseInt(document.getElementById('valTrabajando').textContent || '0', 10),
                                parseInt(document.getElementById('valAlmuerzo').textContent || '0', 10),
                                parseInt(document.getElementById('valPermiso').textContent || '0', 10),
                                parseInt(document.getElementById('valVisita').textContent || '0', 10),
                                parseInt(document.getElementById('valAusente').textContent || '0', 10)
                            ],
                            backgroundColor: ['#16a34a', '#d97706', '#7c3aed', '#2563eb', '#ef4444'],
                            borderColor: '#ffffff',
                            borderWidth: 2
                        }]
                    },
                    options: {
                        responsive: true,
                        maintainAspectRatio: false,
                        plugins: { legend: { position: 'bottom' } },
                        cutout: '68%'
                    }
                });
            }

            var areaCanvas = document.getElementById('chartAreaDistribution');
            if (areaCanvas) {
                new Chart(areaCanvas.getContext('2d'), {
                    type: 'bar',
                    data: {
                        labels: <%= ChartAreasLabelsJson %>,
                        datasets: [{
                            label: 'Colaboradores',
                            data: <%= ChartAreasDataJson %>,
                            backgroundColor: ['#0e6687', '#16a34a', '#f59e0b', '#8b5cf6', '#ef4444', '#0ea5e9', '#64748b']
                        }]
                    },
                    options: {
                        responsive: true,
                        maintainAspectRatio: false,
                        scales: { y: { beginAtZero: true, ticks: { precision: 0 } } },
                        plugins: { legend: { display: false } }
                    }
                });
            }

            var reportCanvas = document.getElementById('chartReportSummary');
            if (reportCanvas) {
                new Chart(reportCanvas.getContext('2d'), {
                    type: 'polarArea',
                    data: {
                        labels: <%= ChartResumenLabelsJson %>,
                        datasets: [{
                            data: <%= ChartResumenDataJson %>,
                            backgroundColor: ['#0e6687', '#16a34a', '#f59e0b', '#ef4444', '#8b5cf6']
                        }]
                    },
                    options: {
                        responsive: true,
                        maintainAspectRatio: false,
                        plugins: { legend: { position: 'bottom' } }
                    }
                });
            }
        }

        document.addEventListener('DOMContentLoaded', function () {
            document.body.classList.add('rrhh-fullwidth-page');
            var activeTab = document.getElementById('hfActiveTab') ? document.getElementById('hfActiveTab').value : 'tab-personal';
            switchTab(activeTab || 'tab-personal');
            switchHorarioTab(document.getElementById('hfHorariosTab') ? document.getElementById('hfHorariosTab').value : 'horarios-diario');
            togglePolicyPanels();
            initEntradaTempranaCalendar();
            initFinSemanaGlobalCalendar();
            initVacacionesCalendar();
            initCharts();

            var finSemanaCheck = document.getElementById('<%= chkPermiteFinSemana.ClientID %>');
            var entradaCheck = document.getElementById('<%= chkPermitirEntradaTemprana.ClientID %>');
            if (finSemanaCheck) {
                finSemanaCheck.addEventListener('change', togglePolicyPanels);
            }
            if (entradaCheck) {
                entradaCheck.addEventListener('change', togglePolicyPanels);
            }
        });
    </script>
</asp:Content>
