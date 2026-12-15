<%@ Page Title="Reportes y Estadísticas - Área Legal" Language="C#" MasterPageFile="~/Site1.Master" AutoEventWireup="true" %>
<script runat="server">
    protected string NombreUsuario = "Abogada";
    protected string InicialesUsuario = "AB";
    protected override void OnPreInit(EventArgs e)
    {
        Session["modulo"] = "LEGAL";
        base.OnPreInit(e);
    }
    protected void Page_Load(object sender, EventArgs e)
    {
        string u = Convert.ToString(Session["userName"] ?? Session["usuario"] ?? "").Trim();
        if (!string.IsNullOrEmpty(u))
        {
            NombreUsuario = u;
            string[] pts = u.Split(new[] { ' ', '.' }, StringSplitOptions.RemoveEmptyEntries);
            if (pts.Length >= 2) InicialesUsuario = (pts[0].Substring(0, 1) + pts[1].Substring(0, 1)).ToUpperInvariant();
            else if (u.Length >= 2) InicialesUsuario = u.Substring(0, 2).ToUpperInvariant();
            else InicialesUsuario = u.ToUpperInvariant();
        }
    }
</script>

<asp:Content ID="Content1" ContentPlaceHolderID="head" runat="server">
    <script src="https://cdn.jsdelivr.net/npm/sweetalert2@11"></script>
    <script src="LegalSwalFix.js?v=20261211-capa"></script>
    <link href="LegalTypography.css" rel="stylesheet" />
    <style>
        .rep-scope {
            width: 100%;
            padding: 18px 22px 32px;
            box-sizing: border-box;
            color: #0f172a;
        }
        .rep-scope * { box-sizing: border-box; }
        .rep-card {
            background: #ffffff;
            border: 1px solid #e2e8f0;
            border-radius: 16px;
            padding: 18px 20px;
            box-shadow: 0 6px 20px rgba(15, 23, 42, 0.045);
        }
        .rep-top-grid {
            display: block;
            margin-bottom: 16px;
        }

        .rep-exec-head {
            display: flex; justify-content: space-between; align-items: flex-start;
            gap: 12px; flex-wrap: wrap; margin-bottom: 14px;
        }
        .rep-exec-title { font-size: 1rem; font-weight: 800; color: #0f172a; margin: 0; }
        .rep-exec-sub { font-size: 0.8rem; color: #64748b; margin: 2px 0 0; }
        .rep-btn-dl {
            display: inline-flex; align-items: center; gap: 7px;
            height: 34px; padding: 0 15px; border-radius: 9999px;
            background: #0d9488; color: #ffffff !important;
            font-size: 0.78rem; font-weight: 700; cursor: pointer;
            border: 1px solid #0d9488; text-decoration: none !important;
            user-select: none; transition: background-color .15s;
        }
        .rep-btn-dl:hover { background: #0f766e; border-color: #0f766e; }

        .rep-kpi-row {
            display: grid;
            grid-template-columns: repeat(3, 1fr);
            gap: 12px;
        }
        @media (max-width: 720px) { .rep-kpi-row { grid-template-columns: 1fr; } }
        .rep-kpi-box {
            border-radius: 12px;
            padding: 14px 16px;
            color: #ffffff;
            display: flex;
            flex-direction: column;
            gap: 4px;
            cursor: pointer;
            transition: transform .15s ease, box-shadow .15s ease;
            user-select: none;
        }
        .rep-kpi-box:hover { transform: translateY(-2px); box-shadow: 0 8px 20px rgba(15, 23, 42, 0.16); }
        .rep-kpi-amber { background: linear-gradient(135deg, #f59e0b 0%, #d97706 100%); }
        .rep-kpi-indigo { background: linear-gradient(135deg, #1e3a8a 0%, #312e81 100%); }
        .rep-kpi-blue { background: linear-gradient(135deg, #0284c7 0%, #0369a1 100%); }
        .rep-kpi-lbl { font-size: 0.76rem; font-weight: 700; opacity: .92; }
        .rep-kpi-val { font-size: 1.75rem; font-weight: 900; line-height: 1.1; text-align: right; }
        .rep-kpi-meta { font-size: 0.72rem; opacity: .9; text-align: right; }

        .rep-mid-grid {
            display: grid;
            grid-template-columns: 2fr 1fr;
            gap: 16px;
            margin-bottom: 16px;
        }
        @media (max-width: 1024px) { .rep-mid-grid { grid-template-columns: 1fr; } }

        .rep-chart-title { font-size: 0.96rem; font-weight: 800; color: #0f172a; margin: 0 0 10px; }
        .rep-legend {
            display: flex; flex-wrap: wrap; justify-content: center; gap: 16px;
            margin-top: 10px; font-size: 0.78rem; font-weight: 600; color: #475569;
        }
        .rep-leg-item { display: inline-flex; align-items: center; gap: 6px; }
        .rep-leg-dot { width: 10px; height: 10px; border-radius: 3px; display: inline-block; }

        .rep-bot-head {
            display: flex; justify-content: space-between; align-items: center;
            flex-wrap: wrap; gap: 12px; margin-bottom: 14px;
        }
        .rep-filters { display: flex; align-items: center; gap: 8px; flex-wrap: wrap; }
        .rep-inp {
            height: 34px !important; min-height: 34px !important;
            border: 1px solid #cbd5e1 !important; border-radius: 9999px !important;
            padding: 0 14px !important; font-size: 0.8rem !important;
            background: #f8fafc !important; color: #0f172a !important;
            box-shadow: none !important; margin: 0 !important; outline: none !important;
        }
        .rep-inp:focus { border-color: #084298 !important; background: #ffffff !important; }
        .rep-sel-pill {
            display: inline-block !important;
            width: auto !important;
            min-width: 185px !important;
            height: 36px !important; min-height: 36px !important;
            border-radius: 9999px !important; border: 1px solid #0d9488 !important;
            background: #0d9488 !important; background-image: none !important; color: #ffffff !important;
            font-size: 0.8rem !important; font-weight: 700 !important;
            padding: 0 28px 0 14px !important; cursor: pointer; box-shadow: none !important; margin: 0 !important;
        }

        .rep-rings-grid {
            display: grid;
            grid-template-columns: 1fr 1fr 1.1fr;
            gap: 16px;
            align-items: center;
        }
        @media (max-width: 960px) { .rep-rings-grid { grid-template-columns: 1fr; } }
        .rep-ring-item { display: flex; align-items: center; gap: 14px; }
        .rep-ring-info h4 { margin: 0; font-size: 0.85rem; font-weight: 700; color: #64748b; }
        .rep-ring-info .rep-ring-big { font-size: 1.35rem; font-weight: 900; color: #0f172a; margin: 2px 0; }
        .rep-ring-badge {
            display: inline-block; padding: 2px 8px; border-radius: 6px;
            font-size: 0.72rem; font-weight: 700;
        }
        .rep-mini-spark {
            background: #f8fafc; border: 1px solid #e2e8f0; border-radius: 12px;
            padding: 12px 14px;
        }

        .rep-tabs {
            display: flex; flex-wrap: wrap; gap: 8px; margin-bottom: 12px;
        }
        .rep-tab {
            display: inline-flex; align-items: center; gap: 6px;
            padding: 7px 15px; border-radius: 9999px;
            border: 1px solid #cbd5e1; background: #ffffff; color: #334155;
            font-size: 0.8rem; font-weight: 700; cursor: pointer; user-select: none;
            transition: all .15s;
        }
        .rep-tab:hover { border-color: #084298; color: #084298; background: #eff6ff; }
        .rep-tab.active { background: #084298; border-color: #084298; color: #ffffff; }

        .rep-table-wrap { overflow-x: auto; }
        .rep-table { width: 100%; border-collapse: collapse; font-size: 0.82rem; }
        .rep-table th {
            text-align: left; padding: 10px 14px; font-size: 0.7rem;
            text-transform: uppercase; letter-spacing: .05em; color: #64748b;
            background: #f8fafc; border-bottom: 1px solid #e2e8f0;
        }
        .rep-table td { padding: 11px 14px; border-bottom: 1px solid #f1f5f9; color: #1e293b; }
        .rep-table tr:last-child td { border-bottom: none; }
        .rep-pill {
            display: inline-block; padding: 2px 9px; border-radius: 9999px;
            font-size: 0.72rem; font-weight: 700;
        }
        .rep-pill--ok { background: #dcfce7; color: #15803d; }
        .rep-pill--warn { background: #fef3c7; color: #b45309; }
        .rep-pill--bad { background: #fee2e2; color: #b91c1c; }
        .rep-pill--info { background: #eff6ff; color: #1d4ed8; }

        .rep-cli-preview {
            border: 1px solid #e2e8f0; border-radius: 12px; padding: 16px; background: #f8fafc;
            margin-top: 12px;
        }
    </style>
</asp:Content>

<asp:Content ID="Content2" ContentPlaceHolderID="MainContent" runat="server">
    <div class="rep-scope">
        <!-- FILA SUPERIOR: Resumen Ejecutivo con 3 KPIs -->
        <div class="rep-top-grid">
            <div class="rep-card">
                <div class="rep-exec-head">
                    <div>
                        <h2 class="rep-exec-title">Reportes Gerenciales y de Clientes — Área Legal</h2>
                        <p class="rep-exec-sub">Corte: <span id="repFechaHoy" style="text-transform:capitalize;font-weight:600;"></span> · <span id="repScopeResumen">Local / Internacional</span></p>
                    </div>
                    <span role="button" tabindex="0" class="rep-btn-dl" onclick="descargarReporteExcel('GERENCIAL')">⬇ Descargar Reporte</span>
                </div>
                <div class="rep-kpi-row">
                    <div class="rep-kpi-box rep-kpi-amber" role="button" tabindex="0" onclick="window.location.href='Asuntos.aspx'">
                        <span class="rep-kpi-lbl">Asuntos Activos</span>
                        <span class="rep-kpi-val" id="kpiAsuntos">0</span>
                        <span class="rep-kpi-meta" id="kpiAsuntosMeta">0 Local · 0 Intl.</span>
                    </div>
                    <div class="rep-kpi-box rep-kpi-indigo" role="button" tabindex="0" onclick="window.location.href='Tareas.aspx'">
                        <span class="rep-kpi-lbl">Tareas Pendientes</span>
                        <span class="rep-kpi-val" id="kpiTareas">0</span>
                        <span class="rep-kpi-meta" id="kpiTareasMeta">0 vencidas</span>
                    </div>
                    <div class="rep-kpi-box rep-kpi-blue" role="button" tabindex="0" onclick="window.location.href='Contratos.aspx'">
                        <span class="rep-kpi-lbl">Contratos y Obligaciones</span>
                        <span class="rep-kpi-val" id="kpiContratos">0</span>
                        <span class="rep-kpi-meta" id="kpiContratosMeta">0 obligaciones pend.</span>
                    </div>
                </div>
            </div>
        </div>

        <!-- FILA CENTRAL: Tendencia Mensual + Dona por País -->
        <div class="rep-mid-grid">
            <div class="rep-card">
                <h3 class="rep-chart-title">Tendencia Mensual de Gestión (<%= DateTime.Now.Year %>)</h3>
                <div id="repLineChartWrap" style="width:100%;overflow:hidden;"></div>
                <div class="rep-legend">
                    <span class="rep-leg-item"><span class="rep-leg-dot" style="background:#f59e0b;"></span>Asuntos abiertos</span>
                    <span class="rep-leg-item"><span class="rep-leg-dot" style="background:#0284c7;"></span>Tareas creadas</span>
                </div>
            </div>
            <div class="rep-card">
                <h3 class="rep-chart-title">Asuntos por País</h3>
                <div id="repDonutWrap" style="display:flex;justify-content:center;align-items:center;min-height:175px;"></div>
                <div class="rep-legend" id="repDonutLegend"></div>
            </div>
        </div>

        <!-- FILA INFERIOR: Analítica y Filtros -->
        <div class="rep-card" style="margin-bottom:16px;">
            <div class="rep-bot-head">
                <div>
                    <h3 class="rep-exec-title">Analítica de Cumplimiento y Presupuesto</h3>
                    <p class="rep-exec-sub">Control de avance operativo, ejecución de honorarios y vencimientos próximos.</p>
                </div>
                <div class="rep-filters">
                    <select id="repFiltroPeriodo" class="rep-sel-pill" onchange="cargarReportes()">
                        <option value="ALL|ALL">Todo el período</option>
                        <option value="ALL|30D">Últimos 30 días</option>
                        <option value="ALL|ANIO">Este año</option>
                        <option value="LOCAL|ALL">Solo Local (EC)</option>
                        <option value="INTERNACIONAL|ALL">Solo Internacional</option>
                    </select>
                </div>
            </div>

            <div class="rep-rings-grid">
                <div class="rep-ring-item">
                    <div id="repRingTareas"></div>
                    <div class="rep-ring-info">
                        <h4>Cumplimiento de Tareas</h4>
                        <div class="rep-ring-big" id="repRingTareasTxt">0 / 0</div>
                        <span class="rep-ring-badge rep-pill--ok" id="repRingTareasBadge">0% completado</span>
                    </div>
                </div>
                <div class="rep-ring-item">
                    <div id="repRingHon"></div>
                    <div class="rep-ring-info">
                        <h4>Honorarios Pagados</h4>
                        <div class="rep-ring-big" id="repRingHonTxt">$ 0.00</div>
                        <span class="rep-ring-badge rep-pill--info" id="repRingHonBadge">de $ 0.00 aprobados</span>
                    </div>
                </div>
                <div class="rep-mini-spark">
                    <div style="display:flex;justify-content:space-between;align-items:baseline;margin-bottom:6px;">
                        <span style="font-size:1.25rem;font-weight:900;color:#0f172a;" id="repVencCount">0</span>
                        <span style="font-size:0.75rem;font-weight:700;color:#64748b;">Vencimientos ≤ 90 días</span>
                    </div>
                    <div id="repSparkWrap"></div>
                    <div style="font-size:0.74rem;color:#64748b;margin-top:4px;" id="repVencDetalle">0 vencidos · 0 en próximos 30 días</div>
                </div>
            </div>
        </div>

        <!-- TABLAS OPERATIVAS Y RESUMEN PARA CLIENTE -->
        <div class="rep-card">
            <div class="rep-tabs" id="repTabs">
                <span role="button" tabindex="0" class="rep-tab active" data-tab="CARGA" onclick="cambiarTabReporte('CARGA', this)">Carga por Abogada</span>
                <span role="button" tabindex="0" class="rep-tab" data-tab="PAISES" onclick="cambiarTabReporte('PAISES', this)">Situación por País</span>
                <span role="button" tabindex="0" class="rep-tab" data-tab="HONORARIOS" onclick="cambiarTabReporte('HONORARIOS', this)">Honorarios</span>
                <span role="button" tabindex="0" class="rep-tab" data-tab="VENCIMIENTOS" onclick="cambiarTabReporte('VENCIMIENTOS', this)">Vencimientos Críticos</span>
                <span role="button" tabindex="0" class="rep-tab" data-tab="CLIENTE" onclick="cambiarTabReporte('CLIENTE', this)">Resumen para Cliente</span>
            </div>

            <div id="tabCARGA" class="rep-tab-pane">
                <div class="rep-table-wrap">
                    <table class="rep-table">
                        <thead><tr><th>Abogada</th><th>Cargo</th><th>Asuntos Activos</th><th>Tareas Pendientes</th><th>Vencidas</th><th>En Revisión</th><th>Contratos en Curso</th></tr></thead>
                        <tbody id="tbCargaAbogadas"></tbody>
                    </table>
                </div>
            </div>

            <div id="tabPAISES" class="rep-tab-pane" style="display:none;">
                <div class="rep-table-wrap">
                    <table class="rep-table">
                        <thead><tr><th>País</th><th>Asunto</th><th>Profesional</th><th>Actividad Actual</th><th>Último Avance</th><th>Sin Novedad</th><th>Siguiente Paso</th></tr></thead>
                        <tbody id="tbSegPaises"></tbody>
                    </table>
                </div>
            </div>

            <div id="tabHONORARIOS" class="rep-tab-pane" style="display:none;">
                <div class="rep-table-wrap">
                    <table class="rep-table">
                        <thead><tr><th>País</th><th>Sociedad / Asunto</th><th>Profesional</th><th>Cotizado</th><th>Aprobado</th><th>Pagado</th><th>Pendiente</th></tr></thead>
                        <tbody id="tbHonorarios"></tbody>
                    </table>
                </div>
            </div>

            <div id="tabVENCIMIENTOS" class="rep-tab-pane" style="display:none;">
                <div class="rep-table-wrap">
                    <table class="rep-table">
                        <thead><tr><th>Tipo</th><th>Código</th><th>Descripción</th><th>País</th><th>Responsable</th><th>Vence</th><th>Días</th></tr></thead>
                        <tbody id="tbVencimientos"></tbody>
                    </table>
                </div>
            </div>

            <div id="tabCLIENTE" class="rep-tab-pane" style="display:none;">
                <div style="display:flex;flex-wrap:wrap;gap:10px;align-items:center;">
                    <select id="repClienteExp" class="rep-inp" style="min-width:280px;flex:1;max-width:460px;" onchange="cargarResumenCliente()">
                        <option value="0">-- Selecciona un expediente para generar informe --</option>
                    </select>
                    <span role="button" tabindex="0" class="rep-btn-dl" onclick="descargarReporteCliente()">⬇ Descargar Informe Cliente (Excel)</span>
                </div>
                <div id="repCliPreview" class="rep-cli-preview" style="display:none;"></div>
            </div>
        </div>
    </div>

    <script>
        var REP_DATA = null;
        var repTimer = null;

        function escR(s) {
            return String(s || '').replace(/&/g, '&amp;').replace(/</g, '&lt;').replace(/>/g, '&gt;').replace(/"/g, '&quot;');
        }
        function fmtMoney(n, mon) {
            var v = Number(n || 0);
            return (mon || '$') + ' ' + v.toLocaleString('en-US', { minimumFractionDigits: 2, maximumFractionDigits: 2 });
        }
        function filtrarReportesDebounce() {
            clearTimeout(repTimer);
            repTimer = setTimeout(cargarReportes, 260);
        }

        function cargarReportes() {
            var sel = (document.getElementById('repFiltroPeriodo').value || 'ALL|ALL').split('|');
            var url = 'ReportesOperacion.ashx?op=resumen&ambito=' + encodeURIComponent(sel[0]) +
                '&periodo=' + encodeURIComponent(sel[1]);

            fetch(url, { credentials: 'same-origin' })
                .then(function (r) { return r.json(); })
                .then(function (res) {
                    if (!res || !res.success) {
                        Swal.fire({ icon: 'error', title: 'Error', text: (res && res.error) || 'No se pudieron cargar los reportes.' });
                        return;
                    }
                    REP_DATA = res;
                    renderDashboardReportes(res);
                })
                .catch(function () {
                    Swal.fire({ icon: 'error', title: 'Sin conexión', text: 'No se pudo consultar la base de datos de reportes.' });
                });
        }

        function renderDashboardReportes(d) {
            document.getElementById('repFechaHoy').textContent = d.fechaActual || '';
            var k = d.kpis || {};
            var h = d.honorariosResumen || {};

            document.getElementById('repScopeResumen').textContent = (k.asuntosLocales || 0) + ' Local · ' + (k.asuntosIntl || 0) + ' Internacional';
            document.getElementById('kpiAsuntos').textContent = k.asuntosActivos || 0;
            document.getElementById('kpiAsuntosMeta').textContent = (k.asuntosLocales || 0) + ' Local · ' + (k.asuntosIntl || 0) + ' Intl.';
            document.getElementById('kpiTareas').textContent = k.tareasPendientes || 0;
            document.getElementById('kpiTareasMeta').textContent = (k.tareasVencidas || 0) + ' vencidas';
            document.getElementById('kpiContratos').textContent = (k.contratosActivos || 0) + (k.obligacionesPendientes || 0);
            document.getElementById('kpiContratosMeta').textContent = (k.contratosActivos || 0) + ' contratos · ' + (k.obligacionesPendientes || 0) + ' oblig.';

            renderLineChart(d.tendencia || {});
            renderDonutChart(d.distPais || []);

            renderRingSvg('repRingTareas', k.pctTareas || 0, '#f59e0b');
            document.getElementById('repRingTareasTxt').textContent = (k.tareasCompletadas || 0) + ' / ' + (k.tareasTotal || 0);
            document.getElementById('repRingTareasBadge').textContent = (k.pctTareas || 0) + '% completado';

            renderRingSvg('repRingHon', h.pctPagado || 0, '#65a30d');
            document.getElementById('repRingHonTxt').textContent = fmtMoney(h.pagado || 0, '$');
            document.getElementById('repRingHonBadge').textContent = 'de ' + fmtMoney(h.aprobado || 0, '$') + ' aprobados';

            var vencs = d.vencimientos || [];
            document.getElementById('repVencCount').textContent = vencs.length;
            document.getElementById('repVencDetalle').textContent = (k.vencidos || 0) + ' vencidos · ' + (k.proximos30 || 0) + ' en próximos 30 días';
            renderSparkline(vencs);

            renderTablas(d);
        }

        function renderLineChart(tend) {
            var wrap = document.getElementById('repLineChartWrap');
            var meses = ['Ene', 'Feb', 'Mar', 'Abr', 'May', 'Jun', 'Jul', 'Ago', 'Sep', 'Oct', 'Nov', 'Dic'];
            var a = tend.asuntos || [0,0,0,0,0,0,0,0,0,0,0,0];
            var t = tend.tareas || [0,0,0,0,0,0,0,0,0,0,0,0];
            var maxVal = 5;
            for (var i = 0; i < 12; i++) maxVal = Math.max(maxVal, a[i] || 0, t[i] || 0);

            var W = 620, H = 190, padL = 34, padR = 16, padT = 16, padB = 26;
            var cw = W - padL - padR, ch = H - padT - padB;
            function px(idx) { return padL + (idx * (cw / 11)); }
            function py(val) { return padT + ch - ((val / maxVal) * ch); }

            var grid = '';
            for (var g = 0; g <= 4; g++) {
                var y = padT + (ch * g / 4);
                var lbl = Math.round(maxVal * (4 - g) / 4);
                grid += '<line x1="' + padL + '" y1="' + y + '" x2="' + (W - padR) + '" y2="' + y + '" stroke="#f1f5f9" stroke-width="1"/>';
                grid += '<text x="' + (padL - 6) + '" y="' + (y + 4) + '" text-anchor="end" font-size="10" fill="#94a3b8">' + lbl + '</text>';
            }

            var ptsA = [], ptsT = [], dots = '', xLabels = '';
            for (var i = 0; i < 12; i++) {
                var x = px(i), ya = py(a[i] || 0), yt = py(t[i] || 0);
                ptsA.push(x + ',' + ya);
                ptsT.push(x + ',' + yt);
                dots += '<circle cx="' + x + '" cy="' + ya + '" r="4" fill="#f59e0b" stroke="#0f172a" stroke-width="1.5"><title>' + meses[i] + ': ' + (a[i] || 0) + ' asuntos</title></circle>';
                dots += '<circle cx="' + x + '" cy="' + yt + '" r="3.5" fill="#0284c7" stroke="#ffffff" stroke-width="1.5"><title>' + meses[i] + ': ' + (t[i] || 0) + ' tareas</title></circle>';
                xLabels += '<text x="' + x + '" y="' + (H - 6) + '" text-anchor="middle" font-size="10" fill="#64748b">' + meses[i] + '</text>';
            }
            var areaA = padL + ',' + (padT + ch) + ' ' + ptsA.join(' ') + ' ' + px(11) + ',' + (padT + ch);
            wrap.innerHTML = '<svg viewBox="0 0 ' + W + ' ' + H + '" style="width:100%;height:190px;">' +
                grid +
                '<polygon points="' + areaA + '" fill="rgba(245,158,11,0.16)"/>' +
                '<polyline points="' + ptsA.join(' ') + '" fill="none" stroke="#f59e0b" stroke-width="2.5" stroke-linejoin="round"/>' +
                '<polyline points="' + ptsT.join(' ') + '" fill="none" stroke="#0284c7" stroke-width="2" stroke-dasharray="4 3"/>' +
                dots + xLabels + '</svg>';
        }

        function renderDonutChart(dist) {
            var wrap = document.getElementById('repDonutWrap');
            var leg = document.getElementById('repDonutLegend');
            var colors = ['#f59e0b', '#0d9488', '#1e3a8a', '#0284c7', '#8b5cf6', '#64748b'];
            var total = dist.reduce(function (s, x) { return s + (x.total || 0); }, 0);
            if (!total) {
                wrap.innerHTML = '<div style="font-size:0.82rem;color:#94a3b8;">Sin asuntos registrados</div>';
                leg.innerHTML = '';
                return;
            }
            var r = 52, cx = 70, cy = 70, circ = 2 * Math.PI * r, offset = 0, segs = '', legHtml = '';
            dist.forEach(function (item, idx) {
                var val = item.total || 0;
                var len = (val / total) * circ;
                var col = colors[idx % colors.length];
                segs += '<circle cx="' + cx + '" cy="' + cy + '" r="' + r + '" fill="none" stroke="' + col + '" stroke-width="18" ' +
                    'stroke-dasharray="' + len.toFixed(2) + ' ' + circ.toFixed(2) + '" stroke-dashoffset="-' + offset.toFixed(2) + '" transform="rotate(-90 ' + cx + ' ' + cy + ')"><title>' + escR(item.pais) + ': ' + val + '</title></circle>';
                offset += len;
                legHtml += '<span class="rep-leg-item"><span class="rep-leg-dot" style="background:' + col + ';"></span>' + escR(item.pais) + ' (' + val + ')</span>';
            });
            wrap.innerHTML = '<svg width="140" height="140" viewBox="0 0 140 140">' + segs +
                '<text x="70" y="75" text-anchor="middle" font-size="22" font-weight="900" fill="#0f172a">' + total + '</text></svg>';
            leg.innerHTML = legHtml;
        }

        function renderRingSvg(elId, pct, color) {
            var r = 28, c = 2 * Math.PI * r;
            var dash = (Math.min(100, Math.max(0, pct)) / 100) * c;
            document.getElementById(elId).innerHTML =
                '<svg width="70" height="70" viewBox="0 0 70 70">' +
                '<circle cx="35" cy="35" r="' + r + '" fill="none" stroke="#e2e8f0" stroke-width="7"/>' +
                '<circle cx="35" cy="35" r="' + r + '" fill="none" stroke="' + color + '" stroke-width="7" stroke-linecap="round" ' +
                'stroke-dasharray="' + dash.toFixed(1) + ' ' + c.toFixed(1) + '" transform="rotate(-90 35 35)"/>' +
                '<text x="35" y="40" text-anchor="middle" font-size="13" font-weight="800" fill="#0f172a">' + pct + '%</text></svg>';
        }

        function renderSparkline(vencs) {
            var buckets = [0, 0, 0, 0, 0];
            vencs.forEach(function (v) {
                var d = v.diasRestantes || 0;
                if (d < 0) buckets[0]++;
                else if (d <= 15) buckets[1]++;
                else if (d <= 30) buckets[2]++;
                else if (d <= 60) buckets[3]++;
                else buckets[4]++;
            });
            var mx = Math.max(1, Math.max.apply(null, buckets));
            var pts = buckets.map(function (v, i) { return (10 + i * 45) + ',' + (32 - (v / mx) * 24); }).join(' ');
            document.getElementById('repSparkWrap').innerHTML =
                '<svg viewBox="0 0 200 38" style="width:100%;height:38px;">' +
                '<polyline points="' + pts + '" fill="none" stroke="#0d9488" stroke-width="2.2" stroke-linejoin="round"/>' +
                buckets.map(function (v, i) {
                    var x = 10 + i * 45, y = 32 - (v / mx) * 24;
                    return '<circle cx="' + x + '" cy="' + y + '" r="3" fill="#ffffff" stroke="#0d9488" stroke-width="2"/>';
                }).join('') + '</svg>';
        }

        function renderTablas(d) {
            var tbC = document.getElementById('tbCargaAbogadas');
            var carga = d.cargaAbogadas || [];
            tbC.innerHTML = carga.length ? carga.map(function (x) {
                return '<tr><td><strong>' + escR(x.abogada) + '</strong></td><td>' + escR(x.cargo || '—') + '</td>' +
                    '<td>' + x.asuntosActivos + '</td><td>' + x.tareasPendientes + '</td>' +
                    '<td><span class="rep-pill ' + (x.tareasVencidas > 0 ? 'rep-pill--bad' : 'rep-pill--ok') + '">' + x.tareasVencidas + '</span></td>' +
                    '<td>' + x.tareasEnRevision + '</td><td>' + x.contratosEnCurso + '</td></tr>';
            }).join('') : '<tr><td colspan="7" style="text-align:center;color:#94a3b8;">Sin registros</td></tr>';

            var tbP = document.getElementById('tbSegPaises');
            var paises = d.segPaises || [];
            tbP.innerHTML = paises.length ? paises.map(function (x) {
                var sinCls = x.diasSinNovedad >= 10 ? 'rep-pill--warn' : 'rep-pill--ok';
                return '<tr><td><strong>' + escR(x.pais) + '</strong></td><td>' + escR(x.asunto) + '</td><td>' + escR(x.profesional) + '</td>' +
                    '<td>' + escR(x.queHace) + '</td><td>' + escR(x.ultimoAvance) + ' <small style="color:#64748b;">(' + escR(x.fechaAvance) + ')</small></td>' +
                    '<td><span class="rep-pill ' + sinCls + '">' + x.diasSinNovedad + ' d</span></td><td>' + escR(x.siguientePaso) + '</td></tr>';
            }).join('') : '<tr><td colspan="7" style="text-align:center;color:#94a3b8;">Sin seguimientos</td></tr>';

            var tbH = document.getElementById('tbHonorarios');
            var hon = d.honorarios || [];
            tbH.innerHTML = hon.length ? hon.map(function (x) {
                return '<tr><td><strong>' + escR(x.pais) + '</strong></td><td>' + escR(x.sociedad || x.asunto) + '</td><td>' + escR(x.profesional) + '</td>' +
                    '<td>' + fmtMoney(x.cotizado, x.moneda) + '</td><td>' + fmtMoney(x.aprobado, x.moneda) + '</td>' +
                    '<td>' + fmtMoney(x.pagado, x.moneda) + '</td><td><strong style="color:' + (x.pendiente > 0 ? '#b45309' : '#15803d') + ';">' + fmtMoney(x.pendiente, x.moneda) + '</strong></td></tr>';
            }).join('') : '<tr><td colspan="7" style="text-align:center;color:#94a3b8;">Sin honorarios registrados</td></tr>';

            var tbV = document.getElementById('tbVencimientos');
            var vencs = d.vencimientos || [];
            tbV.innerHTML = vencs.length ? vencs.map(function (x) {
                var cls = x.diasRestantes < 0 ? 'rep-pill--bad' : (x.diasRestantes <= 15 ? 'rep-pill--warn' : 'rep-pill--info');
                var txtD = x.diasRestantes < 0 ? ('Vencido (' + Math.abs(x.diasRestantes) + 'd)') : (x.diasRestantes + ' días');
                return '<tr><td><strong>' + escR(x.tipo) + '</strong></td><td>' + escR(x.codigo) + '</td><td>' + escR(x.descripcion) + '</td>' +
                    '<td>' + escR(x.pais) + '</td><td>' + escR(x.responsable) + '</td><td>' + escR(x.fecha) + '</td>' +
                    '<td><span class="rep-pill ' + cls + '">' + txtD + '</span></td></tr>';
            }).join('') : '<tr><td colspan="7" style="text-align:center;color:#94a3b8;">Sin vencimientos próximos</td></tr>';

            var selCli = document.getElementById('repClienteExp');
            var cur = selCli.value;
            selCli.innerHTML = '<option value="0">-- Selecciona un expediente para generar informe --</option>';
            (d.expedientes || []).forEach(function (e) {
                selCli.insertAdjacentHTML('beforeend', '<option value="' + e.id + '">' + escR(e.codigo + ' · ' + e.titulo + ' (' + e.cliente + ')') + '</option>');
            });
            if (cur && cur !== '0') selCli.value = cur;
        }

        function cambiarTabReporte(tab, el) {
            document.querySelectorAll('#repTabs .rep-tab').forEach(function (t) { t.classList.remove('active'); });
            if (el) el.classList.add('active');
            document.querySelectorAll('.rep-tab-pane').forEach(function (p) { p.style.display = 'none'; });
            var pane = document.getElementById('tab' + tab);
            if (pane) pane.style.display = 'block';
        }

        function cargarResumenCliente() {
            var id = parseInt(document.getElementById('repClienteExp').value, 10) || 0;
            var box = document.getElementById('repCliPreview');
            if (!id) { box.style.display = 'none'; return; }
            fetch('ReportesOperacion.ashx?op=resumen_cliente&expedienteId=' + id, { credentials: 'same-origin' })
                .then(function (r) { return r.json(); })
                .then(function (res) {
                    if (!res || !res.success || !res.encontrado) { box.style.display = 'none'; return; }
                    var bits = (res.bitacora || []).map(function (b) {
                        return '<li><strong>' + escR(b.fecha) + ' · ' + escR(b.tipo) + ':</strong> ' + escR(b.descripcion) + '</li>';
                    }).join('') || '<li style="color:#64748b;">Sin actuaciones públicas registradas.</li>';
                    var pasos = (res.proximosPasos || []).map(function (p) {
                        return '<li><strong>' + escR(p.titulo) + '</strong> (' + escR(p.estado) + ') — Límite: ' + escR(p.fechaLimite) + '</li>';
                    }).join('') || '<li style="color:#64748b;">Sin tareas pendientes.</li>';
                    box.innerHTML =
                        '<div style="display:flex;justify-content:space-between;flex-wrap:wrap;gap:8px;border-bottom:1px solid #e2e8f0;padding-bottom:10px;margin-bottom:10px;">' +
                        '<div><strong style="font-size:1rem;color:#0f172a;">' + escR(res.codigo + ' · ' + res.titulo) + '</strong><div style="font-size:0.8rem;color:#64748b;">Cliente: ' + escR(res.cliente) + ' · País: ' + escR(res.pais) + ' · Materia: ' + escR(res.materia) + '</div></div>' +
                        '<span class="rep-pill rep-pill--info">Estado: ' + escR(res.estado) + '</span></div>' +
                        '<div style="font-size:0.82rem;"><strong>Bitácora de actuaciones (sin notas internas):</strong><ul style="margin:6px 0 12px;padding-left:18px;">' + bits + '</ul>' +
                        '<strong>Próximos pasos:</strong><ul style="margin:6px 0 0;padding-left:18px;">' + pasos + '</ul></div>';
                    box.style.display = 'block';
                });
        }

        function descargarReporteExcel(tipo) {
            var sel = (document.getElementById('repFiltroPeriodo').value || 'ALL|ALL').split('|');
            window.location.href = 'ReportesOperacion.ashx?op=exportar_excel&tipo=' + encodeURIComponent(tipo || 'GERENCIAL') +
                '&ambito=' + encodeURIComponent(sel[0]) + '&periodo=' + encodeURIComponent(sel[1]);
        }

        function descargarReporteCliente() {
            var id = parseInt(document.getElementById('repClienteExp').value, 10) || 0;
            if (!id) {
                Swal.fire({ icon: 'warning', title: 'Selecciona un expediente', text: 'Elige un expediente para descargar el informe de cliente.' });
                return;
            }
            window.location.href = 'ReportesOperacion.ashx?op=exportar_excel&tipo=CLIENTE&expedienteId=' + id;
        }

        cargarReportes();
    </script>
</asp:Content>
