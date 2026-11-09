<%@ Page Title="Área Legal" Language="C#" MasterPageFile="~/Site1.Master" AutoEventWireup="true" CodeBehind="DashboardLegal.aspx.cs" Inherits="AspxMvc.Legal.DashboardLegal" %>

<asp:Content ID="Content1" ContentPlaceHolderID="head" runat="server">
    <script src="https://cdn.jsdelivr.net/npm/chart.js"></script>
    <style>
        /* ===== LAYOUT GENERAL ===== */
        .legal-container {
            padding: 24px 28px;
            max-width: 1300px;
            margin: 0 auto;
        }

        /* ===== TOPBAR ===== */
        .legal-topbar {
            display: flex;
            justify-content: space-between;
            align-items: flex-start;
            margin-bottom: 22px;
            flex-wrap: wrap;
            gap: 12px;
        }
        .legal-topbar-left h1 {
            font-size: 1.5rem;
            font-weight: 700;
            color: #1e293b;
            margin: 0 0 2px 0;
        }
        .legal-topbar-left p {
            font-size: 0.82rem;
            color: #64748b;
            margin: 0;
        }
        .legal-topbar-right {
            display: flex;
            align-items: center;
            gap: 10px;
        }
        .btn-legal-new {
            background: #1e4d8c;
            color: #fff;
            border: none;
            border-radius: 8px;
            padding: 8px 16px;
            font-size: 0.84rem;
            font-weight: 600;
            cursor: pointer;
            display: flex;
            align-items: center;
            gap: 6px;
        }
        .btn-legal-new:hover { background: #163d70; }
        .select-periodo {
            border: 1px solid #cbd5e1;
            border-radius: 8px;
            padding: 7px 12px;
            font-size: 0.83rem;
            color: #334155;
            background: #fff;
            cursor: pointer;
        }

        /* ===== TARJETAS KPI ===== */
        .kpi-row {
            display: grid;
            grid-template-columns: repeat(4, 1fr);
            gap: 16px;
            margin-bottom: 24px;
        }
        .kpi-card {
            background: #fff;
            border-radius: 12px;
            padding: 20px 22px;
            border: 1px solid #e2e8f0;
            box-shadow: 0 1px 4px rgba(0,0,0,0.05);
        }
        .kpi-card .kpi-label {
            font-size: 0.75rem;
            color: #64748b;
            font-weight: 500;
            text-transform: uppercase;
            letter-spacing: .4px;
            margin-bottom: 6px;
        }
        .kpi-card .kpi-value {
            font-size: 2.2rem;
            font-weight: 800;
            color: #1e293b;
            line-height: 1;
        }
        .kpi-card .kpi-sub {
            font-size: 0.75rem;
            color: #64748b;
            margin-top: 4px;
        }
        .kpi-card .kpi-sub.danger { color: #ef4444; }
        .kpi-card .kpi-sub.warning { color: #f59e0b; }
        .kpi-card .kpi-sub.info { color: #3b82f6; }

        /* ===== FILA PRINCIPAL (2 columnas) ===== */
        .legal-main-row {
            display: grid;
            grid-template-columns: 1fr 340px;
            gap: 20px;
            margin-bottom: 20px;
        }

        /* ===== PANEL CARD ===== */
        .panel-card {
            background: #fff;
            border-radius: 12px;
            border: 1px solid #e2e8f0;
            box-shadow: 0 1px 4px rgba(0,0,0,0.05);
            overflow: hidden;
        }
        .panel-card-header {
            padding: 14px 20px;
            border-bottom: 1px solid #f1f5f9;
            display: flex;
            justify-content: space-between;
            align-items: center;
        }
        .panel-card-header h2 {
            font-size: 0.9rem;
            font-weight: 700;
            color: #1e293b;
            margin: 0;
        }
        .panel-card-header a {
            font-size: 0.78rem;
            color: #1e4d8c;
            text-decoration: none;
            font-weight: 500;
        }
        .panel-card-body { padding: 16px 20px; }

        /* ===== TABLA PENDIENTES ===== */
        .pending-table { width: 100%; border-collapse: collapse; }
        .pending-table th {
            font-size: 0.72rem;
            font-weight: 600;
            color: #94a3b8;
            text-transform: uppercase;
            letter-spacing: .4px;
            padding: 0 8px 10px 0;
            text-align: left;
            border-bottom: 1px solid #f1f5f9;
        }
        .pending-table td {
            padding: 10px 8px 10px 0; 
            font-size: 0.82rem;
            color: #334155;
            border-bottom: 1px solid #f8fafc;
            vertical-align: middle;
        }
        .pending-table tr:last-child td { border-bottom: none; }
        .fecha-dot {
            display: inline-flex;
            align-items: center;
            gap: 5px;
            font-size: 0.75rem;
            color: #64748b;
        }
        .dot { width: 8px; height: 8px; border-radius: 50%; display: inline-block; }
        .dot-green { background: #22c55e; }
        .dot-orange { background: #f59e0b; }
        .dot-red { background: #ef4444; }
        .dot-blue { background: #3b82f6; }
        .asunto-nombre { font-weight: 600; color: #1e293b; font-size: 0.83rem; }
        .asunto-cliente { font-size: 0.75rem; color: #64748b; }

        /* ===== BADGES ESTADO ===== */
        .badge-estado {
            display: inline-block;
            padding: 3px 9px;
            border-radius: 20px;
            font-size: 0.72rem;
            font-weight: 600;
        }
        .badge-urgente { background: #fef2f2; color: #ef4444; }
        .badge-proceso { background: #f0fdf4; color: #16a34a; }
        .badge-revision { background: #eff6ff; color: #2563eb; }
        .badge-pendiente { background: #fffbeb; color: #d97706; }
        .badge-programado { background: #f8fafc; color: #64748b; }

        /* ===== PANEL DONUT ===== */
        .chart-donut-wrap {
            position: relative;
            width: 160px;
            height: 160px;
            margin: 10px auto;
        }
        .chart-donut-center {
            position: absolute;
            top: 50%; left: 50%;
            transform: translate(-50%, -50%);
            text-align: center;
        }
        .chart-donut-center .num { font-size: 1.8rem; font-weight: 800; color: #1e293b; line-height: 1; }
        .chart-donut-center .lbl { font-size: 0.7rem; color: #64748b; }
        .country-legend { margin-top: 12px; }
        .country-row {
            display: flex;
            justify-content: space-between;
            align-items: center;
            padding: 5px 0;
            border-bottom: 1px solid #f8fafc;
            font-size: 0.8rem;
        }
        
        .country-row:last-child { border-bottom: none; }
        .country-name { display: flex; align-items: center; gap: 8px; color: #334155; }
        .country-num { font-weight: 700; color: #1e293b; }
        .cc { width: 10px; height: 10px; border-radius: 2px; display: inline-block; }

        /* ===== FILA SECUNDARIA (3 columnas) ===== */
        .legal-secondary-row {
            display: grid;
            grid-template-columns: 1fr 1fr 1fr;
            gap: 20px;
            margin-bottom: 20px;
        }

        /* ===== CARGA DE TRABAJO ===== */
        .workload-row {
            display: flex;
            align-items: center;
            gap: 10px;
            padding: 8px 0;
            border-bottom: 1px solid #f8fafc;
        }
        .workload-row:last-child { border-bottom: none; }
        .workload-avatar {
            width: 32px; height: 32px;
            border-radius: 50%;
            display: flex; align-items: center; justify-content: center;
            font-size: 0.75rem;
            font-weight: 700;
            color: #fff;
            flex-shrink: 0;
        }
        .av1 { background: #1e4d8c; }
        .av2 { background: #0ea5e9; }
        .av3 { background: #8b5cf6; }
        .workload-name { font-size: 0.82rem; color: #334155; font-weight: 500; flex: 1; }
        .workload-bar-wrap { flex: 2; height: 6px; background: #f1f5f9; border-radius: 4px; }
        .workload-bar { height: 100%; border-radius: 4px; }
        .bar-blue { background: #1e4d8c; }
        .bar-sky { background: #0ea5e9; }
        .bar-purple { background: #8b5cf6; }
        .workload-num { font-size: 0.8rem; font-weight: 700; color: #1e293b; min-width: 20px; text-align: right; }

        /* ===== VENCIMIENTOS ===== */
        .venc-item {
            display: flex;
            gap: 12px;
            padding: 10px 0;
            border-bottom: 1px solid #f8fafc;
        }
        .venc-item:last-child { border-bottom: none; }
        .venc-date-box {
            min-width: 42px;
            text-align: center;
            background: #f8fafc;
            border-radius: 8px;
            padding: 6px 4px;
        }
        .venc-date-box .vd { font-size: 1.1rem; font-weight: 800; color: #1e293b; line-height: 1; }
        .venc-date-box .vm { font-size: 0.65rem; color: #64748b; text-transform: uppercase; }
        .venc-info { flex: 1; }
        .venc-titulo { font-size: 0.82rem; font-weight: 600; color: #1e293b; }
        .venc-cliente { font-size: 0.74rem; color: #64748b; }
        .venc-info .badge-estado { margin-top: 3px; }

        /* ===== MÓDULOS NAVEGACIÓN ===== */
        .modules-row {
            display: grid;
            grid-template-columns: repeat(6, 1fr);
            gap: 14px;
            margin-bottom: 20px;
        }
        .module-btn {
            background: #fff;
            border: 1px solid #e2e8f0;
            border-radius: 12px;
            padding: 18px 12px 16px;
            text-align: center;
            cursor: pointer;
            text-decoration: none;
            display: block;
            transition: all .2s;
            box-shadow: 0 1px 3px rgba(0,0,0,0.04);
        }
        .module-btn:hover {
            border-color: #1e4d8c;
            box-shadow: 0 4px 12px rgba(30,77,140,0.12);
            transform: translateY(-2px);
            text-decoration: none;
        }
        .module-btn .mod-icon {
            font-size: 1.6rem;
            margin-bottom: 8px;
            display: block;
        }
        .module-btn .mod-label {
            font-size: 0.75rem;
            font-weight: 600;
            color: #334155;
            line-height: 1.3;
        }
        .module-btn.active-module {
            border-color: #1e4d8c;
            background: #eff6ff;
        }
        .module-btn.active-module .mod-label { color: #1e4d8c; }

        /* ===== ALERTAS ===== */
        .alert-legal {
            border-radius: 10px;
            padding: 10px 16px;
            font-size: 0.82rem;
            display: flex;
            align-items: center;
            gap: 10px;
            margin-bottom: 10px;
            border: 1px solid transparent;
        }
        .alert-legal.alert-red { background: #fef2f2; border-color: #fecaca; color: #991b1b; }
        .alert-legal.alert-orange { background: #fffbeb; border-color: #fde68a; color: #92400e; }
        .alert-legal.alert-blue { background: #eff6ff; border-color: #bfdbfe; color: #1e40af; }
    </style>
</asp:Content>

<asp:Content ID="Content2" ContentPlaceHolderID="MainContent" runat="server">
<div class="legal-container">

    <!-- TOPBAR -->
    <div class="legal-topbar">
        <div class="legal-topbar-left">
            <h1>⚖️ Área Legal</h1>
            <p>Resumen general de la firma</p>
        </div>
        <div class="legal-topbar-right">
            <select class="select-periodo">
                <option>Esta semana</option>
                <option>Este mes</option>
                <option>Este año</option>
            </select>
            <button class="btn-legal-new">
                <span>＋</span> Nuevo asunto
            </button>
        </div>
    </div>

    <!-- KPI CARDS -->
    <div class="kpi-row">
        <div class="kpi-card">
            <div class="kpi-label">Asuntos activos</div>
            <div class="kpi-value">—</div>
            <div class="kpi-sub info">— este mes</div>
        </div>
        <div class="kpi-card">
            <div class="kpi-label">Pendientes</div>
            <div class="kpi-value">—</div>
            <div class="kpi-sub warning">— urgentes</div>
        </div>
        <div class="kpi-card">
            <div class="kpi-label">Vencidas</div>
            <div class="kpi-value">—</div>
            <div class="kpi-sub danger">Requieren atención</div>
        </div>
        <div class="kpi-card">
            <div class="kpi-label">En revisión</div>
            <div class="kpi-value">—</div>
            <div class="kpi-sub info">Contratos y escritos</div>
        </div>
    </div>

    <!-- MÓDULOS DE NAVEGACIÓN -->
    <div class="modules-row">
        <a href="DashboardLegal.aspx" class="module-btn active-module">
            <span class="mod-icon">🏠</span>
            <div class="mod-label">Dashboard</div>
        </a>
        <a href="Asuntos.aspx" class="module-btn">
            <span class="mod-icon">📋</span>
            <div class="mod-label">Asuntos</div>
        </a>
        <a href="Contratos.aspx" class="module-btn">
            <span class="mod-icon">📄</span>
            <div class="mod-label">Contratos</div>
        </a>
        <a href="Tareas.aspx" class="module-btn">
            <span class="mod-icon">✅</span>
            <div class="mod-label">Tareas</div>
        </a>
        <a href="Calendario.aspx" class="module-btn">
            <span class="mod-icon">📅</span>
            <div class="mod-label">Calendario</div>
        </a>
        <a href="Paises.aspx" class="module-btn">
            <span class="mod-icon">🌎</span>
            <div class="mod-label">Internacional</div>
        </a>
    </div>

    <!-- FILA PRINCIPAL -->
    <div class="legal-main-row">

        <!-- PENDIENTES DE LA SEMANA -->
        <div class="panel-card">
            <div class="panel-card-header">
                <h2>📌 Pendientes de esta semana</h2>
                <a href="Tareas.aspx">Ver todos</a>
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
                        <tr>
                            <td><span class="fecha-dot"><span class="dot dot-orange"></span> —</span></td>
                            <td><div class="asunto-nombre">—</div></td>
                            <td><div class="asunto-cliente">—</div></td>
                            <td><span class="badge-estado badge-urgente">Urgente</span></td>
                        </tr>
                        <tr>
                            <td><span class="fecha-dot"><span class="dot dot-green"></span> —</span></td>
                            <td><div class="asunto-nombre">—</div></td>
                            <td><div class="asunto-cliente">—</div></td>
                            <td><span class="badge-estado badge-proceso">En proceso</span></td>
                        </tr>
                        <tr>
                            <td><span class="fecha-dot"><span class="dot dot-blue"></span> —</span></td>
                            <td><div class="asunto-nombre">—</div></td>
                            <td><div class="asunto-cliente">—</div></td>
                            <td><span class="badge-estado badge-pendiente">Pendiente</span></td>
                        </tr>
                        <tr>
                            <td><span class="fecha-dot"><span class="dot dot-red"></span> —</span></td>
                            <td><div class="asunto-nombre">—</div></td>
                            <td><div class="asunto-cliente">—</div></td>
                            <td><span class="badge-estado badge-revision">En revisión</span></td>
                        </tr>
                        <tr>
                            <td><span class="fecha-dot"><span class="dot dot-orange"></span> —</span></td>
                            <td><div class="asunto-nombre">—</div></td>
                            <td><div class="asunto-cliente">—</div></td>
                            <td><span class="badge-estado badge-programado">Programado</span></td>
                        </tr>
                    </tbody>
                </table>
            </div>
        </div>

        <!-- ASUNTOS POR PAÍS -->
        <div class="panel-card">
            <div class="panel-card-header">
                <h2>🌎 Asuntos por país</h2>
            </div>
            <div class="panel-card-body">
                <div class="chart-donut-wrap">
                    <canvas id="chartPaises"></canvas>
                    <div class="chart-donut-center">
                        <div class="num">—</div>
                        <div class="lbl">asuntos</div>
                    </div>
                </div>
                <div class="country-legend">
                    <div class="country-row">
                        <span class="country-name"><span class="cc" style="background:#1e4d8c"></span> Ecuador</span>
                        <span class="country-num">—</span>
                    </div>
                    <div class="country-row">
                        <span class="country-name"><span class="cc" style="background:#0ea5e9"></span> Perú</span>
                        <span class="country-num">—</span>
                    </div>
                    <div class="country-row">
                        <span class="country-name"><span class="cc" style="background:#8b5cf6"></span> Chile</span>
                        <span class="country-num">—</span>
                    </div>
                    <div class="country-row">
                        <span class="country-name"><span class="cc" style="background:#f59e0b"></span> México</span>
                        <span class="country-num">—</span>
                    </div>
                    <div class="country-row">
                        <span class="country-name"><span class="cc" style="background:#64748b"></span> Otros</span>
                        <span class="country-num">—</span>
                    </div>
                </div>
            </div>
        </div>

    </div>

    <!-- FILA SECUNDARIA -->
    <div class="legal-secondary-row">

        <!-- CARGA DE TRABAJO POR ABOGADA -->
        <div class="panel-card">
            <div class="panel-card-header">
                <h2>👩‍⚖️ Carga por abogada</h2>
            </div>
            <div class="panel-card-body">
                <div class="workload-row">
                    <div class="workload-avatar av1">A1</div>
                    <div class="workload-name">Abogada 1</div>
                    <div class="workload-bar-wrap"><div class="workload-bar bar-blue" style="width:0%"></div></div>
                    <div class="workload-num">—</div>
                </div>
                <div class="workload-row">
                    <div class="workload-avatar av2">A2</div>
                    <div class="workload-name">Abogada 2</div>
                    <div class="workload-bar-wrap"><div class="workload-bar bar-sky" style="width:0%"></div></div>
                    <div class="workload-num">—</div>
                </div>
                <div class="workload-row">
                    <div class="workload-avatar av3">CO</div>
                    <div class="workload-name">Colaboradores</div>
                    <div class="workload-bar-wrap"><div class="workload-bar bar-purple" style="width:0%"></div></div>
                    <div class="workload-num">—</div>
                </div>
            </div>
        </div>

        <!-- PRÓXIMOS VENCIMIENTOS -->
        <div class="panel-card">
            <div class="panel-card-header">
                <h2>⏰ Próximos vencimientos</h2>
                <a href="Calendario.aspx">Ver calendario</a>
            </div>
            <div class="panel-card-body">
                <div class="venc-item">
                    <div class="venc-date-box"><div class="vd">—</div><div class="vm">—</div></div>
                    <div class="venc-info">
                        <div class="venc-titulo">—</div>
                        <div class="venc-cliente">—</div>
                        <span class="badge-estado badge-urgente">Urgente</span>
                    </div>
                </div>
                <div class="venc-item">
                    <div class="venc-date-box"><div class="vd">—</div><div class="vm">—</div></div>
                    <div class="venc-info">
                        <div class="venc-titulo">—</div>
                        <div class="venc-cliente">—</div>
                        <span class="badge-estado badge-pendiente">Pendiente</span>
                    </div>
                </div>
                <div class="venc-item">
                    <div class="venc-date-box"><div class="vd">—</div><div class="vm">—</div></div>
                    <div class="venc-info">
                        <div class="venc-titulo">—</div>
                        <div class="venc-cliente">—</div>
                        <span class="badge-estado badge-revision">En revisión</span>
                    </div>
                </div>
            </div>
        </div>

        <!-- ALERTAS Y AVISOS -->
        <div class="panel-card">
            <div class="panel-card-header">
                <h2>🔔 Alertas</h2>
            </div>
            <div class="panel-card-body">
                <div class="alert-legal alert-red">
                    <span>🔴</span>
                    <span>Sin datos aún. Los avisos de vencimientos críticos aparecerán aquí.</span>
                </div>
                <div class="alert-legal alert-orange">
                    <span>🟡</span>
                    <span>Los asuntos internacionales sin novedades se mostrarán aquí.</span>
                </div>
                <div class="alert-legal alert-blue">
                    <span>🔵</span>
                    <span>Recordatorios de contratos por renovar aparecerán aquí.</span>
                </div>
            </div>
        </div>

    </div>

</div>

<script>
    // Donut chart placeholder (vacío)
    var ctx = document.getElementById('chartPaises').getContext('2d');
    new Chart(ctx, {
        type: 'doughnut',
        data: {
            labels: ['Ecuador', 'Perú', 'Chile', 'México', 'Otros'],
            datasets: [{
                data: [1, 1, 1, 1, 1],
                backgroundColor: ['#1e4d8c', '#0ea5e9', '#8b5cf6', '#f59e0b', '#64748b'],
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
</script>
</asp:Content>
