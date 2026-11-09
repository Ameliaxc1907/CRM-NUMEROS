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

        /* ===== TOPBAR (Idéntico a la captura) ===== */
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
            gap: 10px;
        }
        .legal-profile-avatar {
            width: 38px;
            height: 38px;
            border-radius: 50%;
            background: linear-gradient(135deg, #2563eb, #1d4ed8);
            color: #ffffff;
            font-weight: 700;
            font-size: 0.85rem;
            display: inline-flex;
            align-items: center;
            justify-content: center;
            box-shadow: 0 2px 6px rgba(37, 99, 235, 0.25);
        }
        .legal-profile-info {
            display: flex;
            flex-direction: column;
            line-height: 1.2;
        }
        .legal-profile-name {
            font-size: 0.86rem;
            font-weight: 700;
            color: #0f172a;
        }
        .legal-profile-role {
            font-size: 0.75rem;
            color: #64748b;
            font-weight: 500;
        }

        /* ===== TARJETAS KPI ===== */
        .kpi-row {
            display: grid;
            grid-template-columns: repeat(4, 1fr);
            gap: 16px;
            margin-bottom: 20px;
        }
        .kpi-card {
            background: #fff;
            border-radius: 12px;
            padding: 18px 22px;
            border: 1px solid #e2e8f0;
            box-shadow: 0 1px 3px rgba(15, 23, 42, 0.04);
        }
        .kpi-card .kpi-label {
            font-size: 0.82rem;
            color: #475569;
            font-weight: 500;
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

        /* ===== GRILLA PRINCIPAL (Izquierda: Pendientes | Derecha: País + Carga) ===== */
        .legal-main-grid {
            display: grid;
            grid-template-columns: 1.55fr 1fr;
            gap: 18px;
            align-items: start;
        }
        .legal-right-stack {
            display: flex;
            flex-direction: column;
            gap: 18px;
        }

        /* ===== PANEL CARD ===== */
        .panel-card {
            background: #fff;
            border-radius: 12px;
            border: 1px solid #e2e8f0;
            box-shadow: 0 1px 3px rgba(15, 23, 42, 0.04);
            overflow: hidden;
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
        .panel-card-body { padding: 4px 20px 18px; }

        /* ===== TABLA PENDIENTES DE ESTA SEMANA ===== */
        .pending-table { width: 100%; border-collapse: collapse; }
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
            padding: 12px 8px 12px 0;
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
            width: 145px;
            height: 145px;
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
            padding: 7px 0;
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

        @media (max-width: 1024px) {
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
            <button type="button" class="legal-bell-btn" title="Notificaciones">
                <svg width="18" height="18" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round">
                    <path d="M18 8A6 6 0 0 0 6 8c0 7-3 9-3 9h18s-3-2-3-9"></path>
                    <path d="M13.73 21a2 2 0 0 1-3.46 0"></path>
                </svg>
                <span class="legal-bell-dot"></span>
            </button>
            <div class="legal-profile-chip">
                <span class="legal-profile-avatar">BJ</span>
                <div class="legal-profile-info">
                    <span class="legal-profile-name">Abg</span>
                    <span class="legal-profile-role">Asistente Legal</span>
                </div>
            </div>
        </div>
    </div>

    <!-- 4 KPI CARDS (Idéntico a captura 1) -->
    <div class="kpi-row">
        <div class="kpi-card">
            <div class="kpi-label">Asuntos activos</div>
            <div class="kpi-value">48</div>
            <div class="kpi-sub success">↑ +6 este mes</div>
        </div>
        <div class="kpi-card">
            <div class="kpi-label">Pendientes</div>
            <div class="kpi-value">18</div>
            <div class="kpi-sub danger">↑ 4 urgentes</div>
        </div>
        <div class="kpi-card">
            <div class="kpi-label">Vencidas</div>
            <div class="kpi-value danger">7</div>
            <div class="kpi-sub danger">⊘ Requieren atención</div>
        </div>
        <div class="kpi-card">
            <div class="kpi-label">En revisión</div>
            <div class="kpi-value">6</div>
            <div class="kpi-sub">○ Contratos y escritos</div>
        </div>
    </div>

    <!-- FILA PRINCIPAL (Izquierda: Pendientes de esta semana | Derecha: Asuntos por país + Carga por abogada) -->
    <div class="legal-main-grid">

        <!-- PENDIENTES DE ESTA SEMANA -->
        <div class="panel-card">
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
                        <tr data-id="A-008">
                            <td><span class="fecha-dot"><span class="dot dot-red"></span> 03 nov</span></td>
                            <td>
                                <div class="asunto-title">Escrito de contestación</div>
                            </td>
                            <td>Pérez &amp; Asociados</td>
                            <td><span class="badge-estado badge-urgente">Urgente</span></td>
                        </tr>
                        <tr data-id="A-002">
                            <td><span class="fecha-dot"><span class="dot dot-amber"></span> 05 nov</span></td>
                            <td>
                                <div class="asunto-title">Renovación de poder</div>
                            </td>
                            <td>Nipponflex – Perú</td>
                            <td><span class="badge-estado badge-proceso">En proceso</span></td>
                        </tr>
                        <tr data-id="A-004">
                            <td><span class="fecha-dot"><span class="dot dot-crimson"></span> 06 nov</span></td>
                            <td>
                                <div class="asunto-title">Audiencia</div>
                                <div class="asunto-sub">Juicio de alimentos</div>
                            </td>
                            <td>Mendoza</td>
                            <td><span class="badge-estado badge-programado">Programado</span></td>
                        </tr>
                        <tr data-id="A-003">
                            <td><span class="fecha-dot"><span class="dot dot-green"></span> 07 nov</span></td>
                            <td>
                                <div class="asunto-title">Declaración tributaria</div>
                            </td>
                            <td>Nipponflex – México</td>
                            <td><span class="badge-estado badge-pendiente">Pendiente</span></td>
                        </tr>
                        <tr data-id="A-006">
                            <td><span class="fecha-dot"><span class="dot dot-amber"></span> 08 nov</span></td>
                            <td>
                                <div class="asunto-title">Revisión de contrato</div>
                            </td>
                            <td>Grupo Andino</td>
                            <td><span class="badge-estado badge-revision">En revisión</span></td>
                        </tr>
                    </tbody>
                </table>
            </div>
        </div>

        <!-- COLUMNA DERECHA APILADA -->
        <div class="legal-right-stack">

            <!-- ASUNTOS POR PAÍS -->
            <div class="panel-card">
                <div class="panel-card-header">
                    <h2>Asuntos por país</h2>
                </div>
                <div class="panel-card-body">
                    <div class="country-panel-flex">
                        <div class="chart-donut-wrap">
                            <canvas id="chartPaises"></canvas>
                            <div class="chart-donut-center">
                                <div class="num">48</div>
                                <div class="lbl">asuntos</div>
                            </div>
                        </div>
                        <div class="country-legend">
                            <div class="country-row">
                                <span class="country-name"><span class="cc" style="background:#3b82f6"></span> Ecuador</span>
                                <span class="country-num">18</span>
                            </div>
                            <div class="country-row">
                                <span class="country-name"><span class="cc" style="background:#2563eb"></span> Perú</span>
                                <span class="country-num">8</span>
                            </div>
                            <div class="country-row">
                                <span class="country-name"><span class="cc" style="background:#f59e0b"></span> Chile</span>
                                <span class="country-num">6</span>
                            </div>
                            <div class="country-row">
                                <span class="country-name"><span class="cc" style="background:#10b981"></span> México</span>
                                <span class="country-num">6</span>
                            </div>
                            <div class="country-row">
                                <span class="country-name"><span class="cc" style="background:#64748b"></span> Otros</span>
                                <span class="country-num">10</span>
                            </div>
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
                    <div class="workload-row">
                        <div class="workload-avatar av1">A1</div>
                        <div class="workload-name">Abogada 1</div>
                        <div class="workload-bar-wrap"><div class="workload-bar" style="width:80%"></div></div>
                        <div class="workload-num">8</div>
                    </div>
                    <div class="workload-row">
                        <div class="workload-avatar av2">A2</div>
                        <div class="workload-name">Abogada 2</div>
                        <div class="workload-bar-wrap"><div class="workload-bar" style="width:60%"></div></div>
                        <div class="workload-num">6</div>
                    </div>
                    <div class="workload-row">
                        <div class="workload-avatar av3">CO</div>
                        <div class="workload-name">Colaboradores</div>
                        <div class="workload-bar-wrap"><div class="workload-bar" style="width:40%"></div></div>
                        <div class="workload-num">4</div>
                    </div>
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
                labels: ['Ecuador', 'Perú', 'Chile', 'México', 'Otros'],
                datasets: [{
                    data: [18, 8, 6, 6, 10],
                    backgroundColor: ['#3b82f6', '#2563eb', '#f59e0b', '#10b981', '#94a3b8'],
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
</script>
</asp:Content>
