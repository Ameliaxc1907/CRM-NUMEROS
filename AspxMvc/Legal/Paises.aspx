<%@ Page Title="Seguimiento Internacional y Honorarios - Área Legal" Language="C#" MasterPageFile="~/Site1.Master" AutoEventWireup="true" %>
<script runat="server">
    protected override void OnPreInit(EventArgs e)
    {
        Session["modulo"] = "LEGAL";
        base.OnPreInit(e);
    }
</script>

<asp:Content ID="Content1" ContentPlaceHolderID="head" runat="server">
    <link href="LegalTypography.css" rel="stylesheet" />
    <script src="LegalSwalFix.js"></script>
    <style>
        .p-wrap { width: 100%; background: #F8FAFC; padding: 18px 22px 32px; box-sizing: border-box; color: #0F172A; }
        .p-head { display: flex; justify-content: space-between; align-items: center; gap: 14px; flex-wrap: wrap; margin-bottom: 16px; }
        .p-head h1 { margin: 0; font-size: 1.55rem; font-weight: 800; color: #0F315F; }
        .p-head p { margin: 3px 0 0; font-size: 12.5px; color: #64748B; }
        .p-btn-hero { display: inline-flex; align-items: center; gap: 6px; padding: 7px 16px; border-radius: 9999px; background-color: #084298; background-image: none; color: #fff; font-size: 12.5px; font-weight: 700; cursor: pointer; user-select: none; box-shadow: none; border: 1px solid #084298; transition: background-color .15s ease; }
        .p-btn-hero:hover { background-color: #06357a; border-color: #06357a; }
        .p-btn-sec { display: inline-flex; align-items: center; gap: 6px; padding: 6px 12px; border-radius: 10px; background: #fff; border: 1px solid #CBD5E1; color: #1E293B; font-size: 12px; font-weight: 700; cursor: pointer; user-select: none; text-decoration: none; }
        .p-btn-sec:hover { border-color: #0A54A9; color: #0A54A9; background: #EFF6FF; }

        .p-kpis { display: grid; grid-template-columns: repeat(4, 1fr); gap: 14px; margin-bottom: 16px; }
        @media (max-width: 980px) { .p-kpis { grid-template-columns: repeat(2, 1fr); } }
        .p-kpi { background: #fff; border: 1.5px solid #E2E8F0; border-radius: 16px; padding: 14px 18px; display: flex; justify-content: space-between; align-items: flex-start; cursor: pointer; transition: all .16s ease; user-select: none; }
        .p-kpi:hover { transform: translateY(-1px); box-shadow: 0 6px 18px rgba(15,49,95,.08); }
        .p-kpi.active { background: #0A3D82 !important; border-color: #0A3D82 !important; color: #fff; box-shadow: 0 8px 22px rgba(10,61,130,.24); }
        .p-kpi-lbl { font-size: 11px; font-weight: 800; text-transform: uppercase; letter-spacing: .05em; color: #64748B; }
        .p-kpi.active .p-kpi-lbl { color: #BAE6FD; }
        .p-kpi-num { font-size: 27px; font-weight: 800; margin-top: 4px; line-height: 1.1; }
        .p-kpi.active .p-kpi-num { color: #FFFFFF !important; }
        .p-kpi-sub { font-size: 11px; color: #64748B; margin-top: 3px; }
        .p-kpi.active .p-kpi-sub { color: #E0F2FE; }
        .p-kpi-ic { width: 32px; height: 32px; border-radius: 9999px; display: inline-flex; align-items: center; justify-content: center; flex-shrink: 0; }
        .p-kpi.active .p-kpi-ic { background: rgba(255,255,255,.15) !important; color: #FFFFFF !important; }

        .p-tabs { display: flex; gap: 8px; flex-wrap: wrap; margin-bottom: 14px; }
        .p-tab { padding: 8px 16px; border-radius: 9999px; font-size: 12.5px; font-weight: 700; cursor: pointer; border: 1px solid #E2E8F0; background: #fff; color: #475569; user-select: none; }
        .p-tab.active { background: #0F315F; border-color: #0F315F; color: #fff; }

        .p-card { background: #fff; border: 1.5px solid rgba(15,49,95,.1); border-radius: 16px; box-shadow: 0 6px 20px rgba(15,49,95,.04); overflow: hidden; margin-bottom: 16px; }
        .p-card-head { padding: 13px 18px; border-bottom: 1px solid #F1F5F9; display: flex; justify-content: space-between; align-items: center; gap: 10px; flex-wrap: wrap; }
        .p-card-head h2 { margin: 0; font-size: 15px; font-weight: 800; color: #0F315F; }
        .p-inp { padding: 7px 11px; border: 1px solid #CBD5E1 !important; border-radius: 9px; font-size: 12.5px; color: #0F172A; background: #fff !important; box-sizing: border-box; box-shadow: none !important; outline: none !important; appearance: none; -webkit-appearance: none; }
        .p-inp:focus { border-color: #0A54A9 !important; }
        .p-toolbar-inline { display: flex; flex-wrap: wrap; align-items: center; gap: 8px; }
        .p-toolbar-inline .p-inp { width: auto !important; display: inline-block !important; min-width: 170px; }

        .p-table { width: 100%; border-collapse: collapse; font-size: 12.5px; }
        .p-table th { text-align: left; padding: 10px 14px; font-size: 10.5px; text-transform: uppercase; letter-spacing: .04em; color: #64748B; background: #F8FAFC; border-bottom: 1px solid #E2E8F0; }
        .p-table td { padding: 11px 14px; border-bottom: 1px solid #F1F5F9; vertical-align: middle; }
        .p-table tr:hover td { background: #F8FAFC; }

        .p-wrap .rfdCheckbox, .p-wrap .rfdCheckboxChecked, .p-wrap .rfdCheckboxUnchecked { display: none !important; }
        .p-alert-btn { display: inline-flex; align-items: center; gap: 6px; padding: 6px 12px; border-radius: 9999px; font-size: 12px; font-weight: 700; cursor: pointer; user-select: none; background: #FEF2F2; color: #DC2626; border: 1px solid #FECACA; transition: all .15s; }
        .p-alert-btn.active { background: #DC2626; color: #FFFFFF; border-color: #DC2626; }
        .p-pill { display: inline-flex; align-items: center; gap: 4px; padding: 3px 9px; border-radius: 9999px; font-size: 10.5px; font-weight: 800; }
        .p-pill--blue { background: #EFF6FF; color: #0A54A9; border: 1px solid #BFDBFE; }
        .p-pill--amber { background: #FFFBEB; color: #B45309; border: 1px solid #FDE68A; }
        .p-pill--red { background: #FEF2F2; color: #DC2626; border: 1px solid #FECACA; }
        .p-pill--green { background: #ECFDF5; color: #047857; border: 1px solid #A7F3D0; }

        .p-drw-bg { position: fixed; inset: 0; background: rgba(15,23,42,.5); -webkit-backdrop-filter: blur(2px); backdrop-filter: blur(2px); z-index: 99999; opacity: 0; pointer-events: none; transition: opacity .22s ease; }
        .p-drw-bg.open { opacity: 1; pointer-events: auto; }
        .p-drw { position: absolute; top: 0; right: 0; height: 100%; width: 520px; max-width: 100%; background: #fff; box-shadow: -12px 0 40px rgba(15,23,42,.26); transform: translateX(100%); transition: transform .25s ease; display: flex; flex-direction: column; }
        .p-drw-bg.open .p-drw { transform: translateX(0); }
        .p-drw-head { padding: 16px 20px; background: linear-gradient(135deg,#0F315F 0%,#0A54A9 100%); color: #fff; display: flex; justify-content: space-between; align-items: center; }
        .p-drw-head h3 { margin: 0; font-size: 16px; font-weight: 800; color: #FFFFFF !important; }
        .p-drw-body { flex: 1; overflow-y: auto; padding: 18px 20px; display: flex; flex-direction: column; gap: 11px; }
        .p-drw-foot { padding: 13px 20px; border-top: 1px solid #E2E8F0; display: flex; justify-content: flex-end; gap: 8px; }
        .p-lbl { display: block; font-size: 11.5px; font-weight: 700; color: #334155; margin-bottom: 4px; }
    </style>
</asp:Content>

<asp:Content ID="Content2" ContentPlaceHolderID="MainContent" runat="server">
    <div class="p-wrap">
        <div class="p-head">
            <div>
                <h1>Seguimiento Internacional y Honorarios (Nipponflex)</h1>
                <p>Control por país (qué está haciendo, último avance, siguiente paso), alertas de inactividad, directorio de corresponsales y presupuestos externos</p>
            </div>
            <div style="display:flex;gap:8px;flex-wrap:wrap;">
                <span role="button" tabindex="0" class="p-btn-sec" onclick="abrirDrawerCorresponsal(0)">+ Nuevo Profesional</span>
                <span role="button" tabindex="0" class="p-btn-sec" onclick="abrirDrawerHonorario(0)">+ Registrar Honorario</span>
                <span role="button" tabindex="0" class="p-btn-hero" onclick="abrirDrawerSeguimiento(0)">+ Nuevo Seguimiento País</span>
            </div>
        </div>

        <div class="p-kpis">
            <div class="p-kpi active" onclick="cambiarTabPais('SEG', false, this)">
                <div><div class="p-kpi-lbl">Gestiones Internacionales</div><div class="p-kpi-num" id="kpiSegTotal" style="color:#0F172A;">0</div><div class="p-kpi-sub">Asuntos en seguimiento por país</div></div>
                <span class="p-kpi-ic" style="background:#EFF6FF;color:#0A54A9;"><svg width="16" height="16" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2.2"><circle cx="12" cy="12" r="10"/><line x1="2" y1="12" x2="22" y2="12"/><path d="M12 2a15.3 15.3 0 0 1 4 10 15.3 15.3 0 0 1-4 10 15.3 15.3 0 0 1-4-10 15.3 15.3 0 0 1 4-10z"/></svg></span>
            </div>
            <div class="p-kpi" style="border-color:#FECACA;" onclick="cambiarTabPais('SEG', true, this)">
                <div><div class="p-kpi-lbl">Alertas / Sin Novedades</div><div class="p-kpi-num" id="kpiSegAlertas" style="color:#DC2626;">0</div><div class="p-kpi-sub">&ge; 7 días sin avance o vencido</div></div>
                <span class="p-kpi-ic" style="background:#FEF2F2;color:#DC2626;"><svg width="16" height="16" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2.2"><path d="M10.29 3.86L1.82 18a2 2 0 0 0 1.71 3h16.94a2 2 0 0 0 1.71-3L13.71 3.86a2 2 0 0 0-3.42 0z"/><line x1="12" y1="9" x2="12" y2="13"/><line x1="12" y1="17" x2="12.01" y2="17"/></svg></span>
            </div>
            <div class="p-kpi" style="border-color:#C7D2FE;" onclick="cambiarTabPais('DIR', false, this)">
                <div><div class="p-kpi-lbl">Profesionales por País</div><div class="p-kpi-num" id="kpiDirTotal" style="color:#4F46E5;">0</div><div class="p-kpi-sub">Directorio de corresponsales</div></div>
                <span class="p-kpi-ic" style="background:#EEF2FF;color:#4F46E5;"><svg width="16" height="16" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2.2"><path d="M17 21v-2a4 4 0 0 0-4-4H5a4 4 0 0 0-4 4v2"/><circle cx="9" cy="7" r="4"/><path d="M23 21v-2a4 4 0 0 0-3-3.87"/></svg></span>
            </div>
            <div class="p-kpi" style="border-color:#A7F3D0;" onclick="cambiarTabPais('HON', false, this)">
                <div><div class="p-kpi-lbl">Pendiente Honorarios</div><div class="p-kpi-num font-code" id="kpiHonPend" style="color:#047857;">$0</div><div class="p-kpi-sub">Presupuesto externo por pagar</div></div>
                <span class="p-kpi-ic" style="background:#ECFDF5;color:#059669;"><svg width="16" height="16" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2.2"><line x1="12" y1="1" x2="12" y2="23"/><path d="M17 5H9.5a3.5 3.5 0 0 0 0 7h5a3.5 3.5 0 0 1 0 7H6"/></svg></span>
            </div>
        </div>

        <div class="p-tabs">
            <span role="button" tabindex="0" class="p-tab active" data-t="SEG" onclick="cambiarTabPais('SEG', false)">Seguimiento por País </span>
            <span role="button" tabindex="0" class="p-tab" data-t="DIR" onclick="cambiarTabPais('DIR', false)">Directorio de Profesionales</span>
            <span role="button" tabindex="0" class="p-tab" data-t="HON" onclick="cambiarTabPais('HON', false)">Honorarios y Presupuestos </span>
        </div>

        <!-- TAB 1: SEGUIMIENTO POR PAÍS -->
        <div id="secSeg" class="p-card">
            <div class="p-card-head">
                <h2>Tablero de Seguimiento Internacional (<span id="lblSegCnt">0</span>)</h2>
                <div class="p-toolbar-inline flex flex-wrap items-center gap-2">
                    <select id="filPaisSeg" class="p-inp min-w-[170px] whitespace-nowrap shrink-0" onchange="renderSeguimientos()"><option value="">Todos los países</option></select>
                    <span role="button" tabindex="0" id="btnSoloAlertas" class="p-alert-btn whitespace-nowrap shrink-0" style="white-space:nowrap;flex-shrink:0;" onclick="toggleSoloAlertas()">Solo alertas</span>
                    <input type="text" id="txtBusSeg" class="p-inp" style="min-width:220px;" placeholder="Buscar asunto, profesional o avance..." oninput="renderSeguimientos()" />
                </div>
            </div>
            <div style="overflow-x:auto;">
                <table class="p-table">
                    <thead>
                        <tr>
                            <th>País</th>
                            <th>Asunto</th>
                            <th>Profesional / Firma</th>
                            <th>Qué está haciendo</th>
                            <th>Último avance</th>
                            <th>Siguiente paso / Compromiso</th>
                            <th style="text-align:right;">Acciones</th>
                        </tr>
                    </thead>
                    <tbody id="tbSeguimientos"></tbody>
                </table>
            </div>
        </div>

        <!-- TAB 2: DIRECTORIO DE PROFESIONALES -->
        <div id="secDir" class="p-card" style="display:none;">
            <div class="p-card-head">
                <h2>Directorio de Profesionales y Corresponsales (<span id="lblDirCnt">0</span>)</h2>
                <div class="p-toolbar-inline flex flex-wrap items-center gap-2">
                    <select id="filPaisDir" class="p-inp min-w-[170px] whitespace-nowrap shrink-0" onchange="renderCorresponsales()"><option value="">Todos los países</option></select>
                    <input type="text" id="txtBusDir" class="p-inp" placeholder="Buscar nombre, firma o especialidad..." oninput="renderCorresponsales()" />
                </div>
            </div>
            <div style="overflow-x:auto;">
                <table class="p-table">
                    <thead>
                        <tr>
                            <th>País</th>
                            <th>Profesional / Firma</th>
                            <th>Especialidad</th>
                            <th>Contacto</th>
                            <th>Trabajos</th>
                            <th>Honorarios Aprob.</th>
                            <th style="text-align:right;">Acciones</th>
                        </tr>
                    </thead>
                    <tbody id="tbCorresponsales"></tbody>
                </table>
            </div>
        </div>

        <!-- TAB 3: HONORARIOS Y PRESUPUESTOS (4.5) -->
        <div id="secHon" style="display:none;">
            <div class="p-card">
                <div class="p-card-head">
                    <h2>Honorarios y Presupuestos por Asunto (<span id="lblHonCnt">0</span>)</h2>
                    <div class="p-toolbar-inline flex flex-wrap items-center gap-2">
                        <select id="filPaisHon" class="p-inp min-w-[170px] whitespace-nowrap shrink-0" onchange="renderHonorarios()"><option value="">Todos los países</option></select>
                        <input type="text" id="txtBusHon" class="p-inp" placeholder="Buscar sociedad, asunto o profesional..." oninput="renderHonorarios()" />
                    </div>
                </div>
                <div style="overflow-x:auto;">
                    <table class="p-table">
                        <thead>
                            <tr>
                                <th>País / Sociedad</th>
                                <th>Asunto / Profesional</th>
                                <th style="text-align:right;">Cotizado</th>
                                <th style="text-align:right;">Aprobado</th>
                                <th style="text-align:right;">Anticipos</th>
                                <th style="text-align:right;">Facturado</th>
                                <th style="text-align:right;">Pendiente</th>
                                <th style="text-align:right;">Dif. Cotiz/Fact</th>
                                <th style="text-align:right;">Acciones</th>
                            </tr>
                        </thead>
                        <tbody id="tbHonorarios"></tbody>
                    </table>
                </div>
            </div>

            <div class="p-card">
                <div class="p-card-head">
                    <h2>Costo Jurídico Consolidado por País y Sociedad</h2>
                </div>
                <div style="overflow-x:auto;">
                    <table class="p-table">
                        <thead>
                            <tr>
                                <th>País</th>
                                <th>Sociedad / Empresa</th>
                                <th style="text-align:right;">Presupuesto Aprobado</th>
                                <th style="text-align:right;">Anticipos Pagados</th>
                                <th style="text-align:right;">Facturas Recibidas</th>
                                <th style="text-align:right;">Saldo Pendiente</th>
                            </tr>
                        </thead>
                        <tbody id="tbResumenCostos"></tbody>
                    </table>
                </div>
            </div>
        </div>
    </div>

    <div id="pDrawerBg" class="p-drw-bg" onclick="if(event.target===this)cerrarPDrawer()">
        <aside class="p-drw">
            <div class="p-drw-head">
                <h3 id="pDrwTit" style="margin:0;font-size:16px;font-weight:800;color:#FFFFFF !important;"></h3>
                <span role="button" tabindex="0" onclick="cerrarPDrawer()" style="width:28px;height:28px;border-radius:9999px;background:rgba(255,255,255,.16);color:#fff;display:inline-flex;align-items:center;justify-content:center;cursor:pointer;font-weight:700;">&#10005;</span>
            </div>
            <div id="pDrwBody" class="p-drw-body"></div>
            <div id="pDrwFoot" class="p-drw-foot"></div>
        </aside>
    </div>

    <script src="https://cdn.jsdelivr.net/npm/sweetalert2@11"></script>
    <script>
        var P_DATA = { paises: [], expedientes: [], seguimientos: [], corresponsales: [], honorarios: [] };
        var P_TAB = 'SEG';
        var P_SOLO_ALERTAS = false;
        function toggleSoloAlertas() {
            P_SOLO_ALERTAS = !P_SOLO_ALERTAS;
            var b = document.getElementById('btnSoloAlertas');
            if (b) b.classList.toggle('active', P_SOLO_ALERTAS);
            renderSeguimientos();
        }
        var ISO_MAP = { 'ecuador': 'ec', 'colombia': 'co', 'perú': 'pe', 'peru': 'pe', 'chile': 'cl', 'méxico': 'mx', 'mexico': 'mx', 'argentina': 'ar', 'costa rica': 'cr', 'paraguay': 'py', 'brasil': 'br', 'portugal': 'pt', 'japón': 'jp', 'japon': 'jp', 'españa': 'es', 'estados unidos': 'us' };
        var MONEDA_PAIS = {
            'ecuador':'USD','peru':'PEN','colombia':'COP','chile':'CLP','mexico':'MXN','argentina':'ARS',
            'costa rica':'CRC','paraguay':'PYG','brasil':'BRL','portugal':'EUR','espana':'EUR','japon':'JPY',
            'estados unidos':'USD','bolivia':'BOB','uruguay':'UYU','venezuela':'VES','panama':'PAB',
            'guatemala':'GTQ','honduras':'HNL','el salvador':'USD','nicaragua':'NIO','republica dominicana':'DOP',
            'puerto rico':'USD','canada':'CAD','reino unido':'GBP','francia':'EUR','alemania':'EUR','italia':'EUR',
            'suiza':'CHF','china':'CNY','corea del sur':'KRW'
        };
        function normTxtP(s) { return String(s || '').toLowerCase().normalize('NFD').replace(/[\u0300-\u036f]/g, '').trim(); }
        function monedaDePais(pais) {
            if (P_DATA.paisesMonedas && P_DATA.paisesMonedas[pais]) return P_DATA.paisesMonedas[pais];
            return MONEDA_PAIS[normTxtP(pais)] || 'USD';
        }
        var PREFIJO_PAIS = {
            'ecuador':'+593','colombia':'+57','peru':'+51','chile':'+56','mexico':'+52','argentina':'+54',
            'costa rica':'+506','paraguay':'+595','brasil':'+55','portugal':'+351','espana':'+34','japon':'+81',
            'estados unidos':'+1','canada':'+1','bolivia':'+591','uruguay':'+598','venezuela':'+58','panama':'+507',
            'guatemala':'+502','honduras':'+504','el salvador':'+503','nicaragua':'+505','republica dominicana':'+1',
            'puerto rico':'+1','reino unido':'+44','francia':'+33','alemania':'+49','italia':'+39',
            'suiza':'+41','china':'+86','corea del sur':'+82'
        };
        function placeholderTelPais(pais) { return (PREFIJO_PAIS[normTxtP(pais)] || '+593') + ' 999 999 9999'; }
        function actualizarTelPaisCor(pais) {
            var el = document.getElementById('crTel');
            if (el) el.placeholder = placeholderTelPais(pais);
        }
        function actualizarMonedaPaisHon(pais) {
            var el = document.getElementById('hnMon');
            if (el) el.value = monedaDePais(pais);
            recalcularHonLive();
        }

        function escP(s) { return String(s == null ? '' : s).replace(/&/g, '&amp;').replace(/</g, '&lt;').replace(/>/g, '&gt;').replace(/"/g, '&quot;'); }
        function fmtM(v, mon) { return (mon ? mon + ' ' : '$') + (Number(v) || 0).toLocaleString('en-US', { minimumFractionDigits: 2, maximumFractionDigits: 2 }); }
        function flagP(pais) {
            var iso = ISO_MAP[String(pais || '').toLowerCase()] || '';
            return iso ? '<img src="https://flagcdn.com/w20/' + iso + '.png" alt="" style="width:16px;height:12px;border-radius:2px;object-fit:cover;vertical-align:-1px;margin-right:5px;box-shadow:0 0 0 1px rgba(15,23,42,.08);" />' : '';
        }

        function cambiarTabPais(tab, soloAlertas, kpiEl) {
            P_TAB = tab;
            document.getElementById('secSeg').style.display = tab === 'SEG' ? 'block' : 'none';
            document.getElementById('secDir').style.display = tab === 'DIR' ? 'block' : 'none';
            document.getElementById('secHon').style.display = tab === 'HON' ? 'block' : 'none';
            var tabs = document.querySelectorAll('.p-tab');
            for (var i = 0; i < tabs.length; i++) tabs[i].classList.toggle('active', tabs[i].getAttribute('data-t') === tab);
            if (kpiEl) {
                var ks = document.querySelectorAll('.p-kpi');
                for (var k = 0; k < ks.length; k++) ks[k].classList.remove('active');
                kpiEl.classList.add('active');
            }
            P_SOLO_ALERTAS = !!soloAlertas;
            var bAl = document.getElementById('btnSoloAlertas');
            if (bAl) bAl.classList.toggle('active', P_SOLO_ALERTAS);
            renderSeguimientos();
        }

        function cargarDatosPaises() {
            fetch('PaisOperacion.ashx?accion=listar&_=' + Date.now())
                .then(function (r) { return r.json(); })
                .then(function (res) {
                    if (!res || !res.success) return;
                    P_DATA = res;
                    llenarFiltrosPais();
                    actualizarKpisPais();
                    renderSeguimientos();
                    renderCorresponsales();
                    renderHonorarios();
                });
        }

        function llenarFiltrosPais() {
            var opts = '<option value="">Todos los países</option>' + (P_DATA.paises || []).map(function (p) { return '<option value="' + escP(p) + '">' + escP(p) + '</option>'; }).join('');
            ['filPaisSeg', 'filPaisDir', 'filPaisHon'].forEach(function (id) {
                var el = document.getElementById(id);
                if (el) { var v = el.value; el.innerHTML = opts; el.value = v; }
            });
        }

        function actualizarKpisPais() {
            var segs = P_DATA.seguimientos || [];
            var alertas = segs.filter(function (s) { return s.alertaInactividad; }).length;
            var pendTot = (P_DATA.honorarios || []).reduce(function (a, h) { return a + (Number(h.pendiente) || 0); }, 0);
            document.getElementById('kpiSegTotal').textContent = segs.length;
            document.getElementById('kpiSegAlertas').textContent = alertas;
            document.getElementById('kpiDirTotal').textContent = (P_DATA.corresponsales || []).length;
            document.getElementById('kpiHonPend').textContent = '$' + pendTot.toLocaleString('en-US', { minimumFractionDigits: 0, maximumFractionDigits: 0 });
        }

        function renderSeguimientos() {
            var fp = (document.getElementById('filPaisSeg') || {}).value || '';
            var soloAl = P_SOLO_ALERTAS;
            var q = ((document.getElementById('txtBusSeg') || {}).value || '').toLowerCase();
            var list = (P_DATA.seguimientos || []).filter(function (s) {
                if (fp && s.pais !== fp) return false;
                if (soloAl && !s.alertaInactividad) return false;
                if (q && (s.pais + ' ' + s.asunto + ' ' + s.profesional + ' ' + s.queHace + ' ' + s.ultimoAvance).toLowerCase().indexOf(q) < 0) return false;
                return true;
            });
            document.getElementById('lblSegCnt').textContent = list.length;
            var tb = document.getElementById('tbSeguimientos');
            if (!list.length) {
                tb.innerHTML = '<tr><td colspan="7" style="text-align:center;color:#64748B;padding:28px;">No hay seguimientos registrados. Haz clic en <strong>+ Nuevo Seguimiento País</strong> para crear el primero.</td></tr>';
                return;
            }
            tb.innerHTML = list.map(function (s) {
                var estCls = s.estado === 'Completado' ? 'p-pill--green' : (s.alertaInactividad ? 'p-pill--red' : 'p-pill--blue');
                var linkExp = s.expedienteId > 0 ? '<div><a href="FichaAsunto.aspx?id=EXP-' + s.expedienteId + '&tab=correos" style="font-size:11px;color:#0A54A9;font-weight:700;text-decoration:none;">Ver correos / docs (' + escP(s.expCodigo || ('EXP-' + s.expedienteId)) + ')</a></div>' : '';
                return '<tr>' +
                    '<td style="white-space:nowrap;font-weight:700;">' + flagP(s.pais) + escP(s.pais) + '</td>' +
                    '<td><strong>' + escP(s.asunto) + '</strong>' + linkExp + '</td>' +
                    '<td>' + escP(s.profesional) + '</td>' +
                    '<td><div>' + escP(s.queHace) + '</div><span class="p-pill ' + estCls + '" style="margin-top:4px;">' + escP(s.estado) + '</span></td>' +
                    '<td><div><strong class="font-code" style="font-size:11px;color:#0F315F;">' + escP(s.fechaUltimoAvanceFmt) + ':</strong> ' + escP(s.ultimoAvance) + '</div>' +
                    (s.documentoId > 0 ? '<div style="margin-top:4px;"><a href="DocumentoExpediente.ashx?accion=descargar&documentoId=' + s.documentoId + '" target="_blank" style="display:inline-flex;align-items:center;gap:4px;font-size:11px;font-weight:700;color:#0A54A9;text-decoration:none;background:#EFF6FF;border:1px solid #BFDBFE;border-radius:6px;padding:2px 8px;">&#128206; ' + escP(s.documentoNombre || 'Descargar evidencia') + '</a></div>' : '') +
                    (s.alertaInactividad ? '<div style="margin-top:4px;"><span class="p-pill p-pill--red">' + escP(s.alertaMotivo) + '</span></div>' : '') + '</td>' +
                    '<td><div>' + escP(s.siguientePaso) + '</div><div style="font-size:11px;color:#64748B;">Compromiso: <strong class="font-code">' + escP(s.fechaComprometidaFmt) + '</strong></div></td>' +
                    '<td style="text-align:right;white-space:nowrap;">' +
                    '<span role="button" class="p-btn-sec" style="padding:5px 9px;font-size:11px;" onclick="abrirDrawerAvance(' + s.id + ')">Registrar avance</span> ' +
                    '<span role="button" class="p-btn-sec" style="padding:5px 9px;font-size:11px;" onclick="abrirDrawerSeguimiento(' + s.id + ')">Editar</span> ' +
                    '<span role="button" class="p-btn-sec" style="padding:5px 9px;font-size:11px;color:#DC2626;border-color:#FECACA;" onclick="eliminarSeg(' + s.id + ')">Eliminar</span>' +
                    '</td></tr>';
            }).join('');
        }

        function renderCorresponsales() {
            var fp = (document.getElementById('filPaisDir') || {}).value || '';
            var q = ((document.getElementById('txtBusDir') || {}).value || '').toLowerCase();
            var list = (P_DATA.corresponsales || []).filter(function (c) {
                if (fp && c.pais !== fp) return false;
                if (q && (c.pais + ' ' + c.nombre + ' ' + c.firma + ' ' + c.especialidad).toLowerCase().indexOf(q) < 0) return false;
                return true;
            });
            document.getElementById('lblDirCnt').textContent = list.length;
            var tb = document.getElementById('tbCorresponsales');
            if (!list.length) {
                tb.innerHTML = '<tr><td colspan="7" style="text-align:center;color:#64748B;padding:28px;">No hay profesionales externos registrados. Usa <strong>+ Nuevo Profesional</strong>.</td></tr>';
                return;
            }
            tb.innerHTML = list.map(function (c) {
                return '<tr>' +
                    '<td style="white-space:nowrap;font-weight:700;">' + flagP(c.pais) + escP(c.pais) + '</td>' +
                    '<td><strong>' + escP(c.nombre) + '</strong><div style="font-size:11.5px;color:#64748B;">' + escP(c.firma || 'Independiente') + '</div></td>' +
                    '<td>' + escP(c.especialidad || 'General') + '</td>' +
                    '<td><div style="font-size:12px;">' + escP(c.correo || '—') + '</div><div style="font-size:11px;color:#64748B;">' + escP(c.telefono || '') + '</div></td>' +
                    '<td class="font-code"><strong>' + c.trabajos + '</strong></td>' +
                    '<td class="font-code"><strong>' + fmtM(c.honorariosAprobados, '$') + '</strong></td>' +
                    '<td style="text-align:right;white-space:nowrap;">' +
                    '<span role="button" class="p-btn-sec" style="padding:5px 9px;font-size:11px;" onclick="abrirDrawerCorresponsal(' + c.id + ')">Editar</span> ' +
                    '<span role="button" class="p-btn-sec" style="padding:5px 9px;font-size:11px;color:#DC2626;border-color:#FECACA;" onclick="eliminarCor(' + c.id + ')">Eliminar</span>' +
                    '</td></tr>';
            }).join('');
        }

        function renderHonorarios() {
            var fp = (document.getElementById('filPaisHon') || {}).value || '';
            var q = ((document.getElementById('txtBusHon') || {}).value || '').toLowerCase();
            var list = (P_DATA.honorarios || []).filter(function (h) {
                if (fp && h.pais !== fp) return false;
                if (q && (h.pais + ' ' + h.sociedad + ' ' + h.asunto + ' ' + h.profesional).toLowerCase().indexOf(q) < 0) return false;
                return true;
            });
            document.getElementById('lblHonCnt').textContent = list.length;
            var tb = document.getElementById('tbHonorarios');
            if (!list.length) {
                tb.innerHTML = '<tr><td colspan="9" style="text-align:center;color:#64748B;padding:28px;">No hay honorarios ni presupuestos registrados. Usa <strong>+ Registrar Honorario</strong>.</td></tr>';
            } else {
                tb.innerHTML = list.map(function (h) {
                    var difCls = h.diferencia > 0 ? 'color:#DC2626;font-weight:800;' : 'color:#047857;font-weight:700;';
                    var difTxt = (h.diferencia > 0 ? '+' : '') + fmtM(h.diferencia, h.moneda + ' ');
                    return '<tr>' +
                        '<td><div style="font-weight:700;">' + flagP(h.pais) + escP(h.pais) + '</div><div style="font-size:11.5px;color:#64748B;">' + escP(h.sociedad) + '</div></td>' +
                        '<td><strong>' + escP(h.asunto) + '</strong><div style="font-size:11.5px;color:#64748B;">' + escP(h.profesional) + (h.numeroFactura ? ' · Fact. ' + escP(h.numeroFactura) : '') + '</div></td>' +
                        '<td class="font-code" style="text-align:right;">' + fmtM(h.cotizado, h.moneda + ' ') + '</td>' +
                        '<td class="font-code" style="text-align:right;"><strong>' + fmtM(h.aprobado, h.moneda + ' ') + '</strong></td>' +
                        '<td class="font-code" style="text-align:right;">' + fmtM(h.anticipos, h.moneda + ' ') + '</td>' +
                        '<td class="font-code" style="text-align:right;">' + fmtM(h.facturado, h.moneda + ' ') + '</td>' +
                        '<td class="font-code" style="text-align:right;font-weight:800;color:' + (h.pendiente > 0 ? '#B45309' : '#047857') + ';">' + fmtM(h.pendiente, h.moneda + ' ') + '</td>' +
                        '<td class="font-code" style="text-align:right;' + difCls + '">' + difTxt + '</td>' +
                        '<td style="text-align:right;white-space:nowrap;">' +
                        '<span role="button" class="p-btn-sec" style="padding:5px 9px;font-size:11px;" onclick="abrirDrawerHonorario(' + h.id + ')">Editar</span> ' +
                        '<span role="button" class="p-btn-sec" style="padding:5px 9px;font-size:11px;color:#DC2626;border-color:#FECACA;" onclick="eliminarHon(' + h.id + ')">Eliminar</span>' +
                        '</td></tr>';
                }).join('');
            }

            var mapSoc = {};
            list.forEach(function (h) {
                var k = h.pais + '||' + h.sociedad;
                if (!mapSoc[k]) mapSoc[k] = { pais: h.pais, soc: h.sociedad, apr: 0, ant: 0, fac: 0, pend: 0 };
                mapSoc[k].apr += Number(h.aprobado) || 0;
                mapSoc[k].ant += Number(h.anticipos) || 0;
                mapSoc[k].fac += Number(h.facturado) || 0;
                mapSoc[k].pend += Number(h.pendiente) || 0;
            });
            var keys = Object.keys(mapSoc);
            var tbR = document.getElementById('tbResumenCostos');
            tbR.innerHTML = keys.length ? keys.map(function (k) {
                var r = mapSoc[k];
                return '<tr>' +
                    '<td style="font-weight:700;">' + flagP(r.pais) + escP(r.pais) + '</td>' +
                    '<td><strong>' + escP(r.soc) + '</strong></td>' +
                    '<td class="font-code" style="text-align:right;">' + fmtM(r.apr, '$') + '</td>' +
                    '<td class="font-code" style="text-align:right;">' + fmtM(r.ant, '$') + '</td>' +
                    '<td class="font-code" style="text-align:right;">' + fmtM(r.fac, '$') + '</td>' +
                    '<td class="font-code" style="text-align:right;font-weight:800;color:#0F315F;">' + fmtM(r.pend, '$') + '</td></tr>';
            }).join('') : '<tr><td colspan="6" style="text-align:center;color:#64748B;padding:18px;">Sin datos consolidados aún.</td></tr>';
        }

        function abrirPDrawer(tit, body, foot) {
            document.getElementById('pDrwTit').textContent = tit;
            document.getElementById('pDrwBody').innerHTML = body;
            document.getElementById('pDrwFoot').innerHTML = foot;
            document.getElementById('pDrawerBg').classList.add('open');
        }
        function cerrarPDrawer() { document.getElementById('pDrawerBg').classList.remove('open'); }

        function optsPais(sel) {
            return (P_DATA.paises || []).map(function (p) { return '<option value="' + escP(p) + '"' + (p === sel ? ' selected' : '') + '>' + escP(p) + '</option>'; }).join('');
        }
        function optsExp(sel) {
            return '<option value="0">-- Opcional: vincular expediente --</option>' + (P_DATA.expedientes || []).map(function (e) {
                return '<option value="' + e.id + '"' + (e.id === sel ? ' selected' : '') + '>' + escP(e.codigo + ' · ' + e.titulo) + '</option>';
            }).join('');
        }
        function optsCor(sel) {
            return '<option value="0">-- Opcional: elegir del directorio --</option>' + (P_DATA.corresponsales || []).map(function (c) {
                return '<option value="' + c.id + '"' + (c.id === sel ? ' selected' : '') + '>' + escP(c.pais + ' · ' + c.nombre) + '</option>';
            }).join('');
        }

        function abrirDrawerSeguimiento(id) {
            var s = (P_DATA.seguimientos || []).filter(function (x) { return x.id === id; })[0] || null;
            var hoy = new Date().toISOString().slice(0, 10);
            var ests = ['En gestión', 'En revisión', 'Trámite notarial', 'Esperando respuesta', 'Sin novedades', 'Completado'];
            abrirPDrawer(s ? 'Editar Seguimiento por País' : 'Nuevo Seguimiento por País',
                '<div style="display:grid;grid-template-columns:1fr 1fr;gap:10px;">' +
                '<div><label class="p-lbl">País *</label><select id="sgPais" class="p-inp" style="width:100%;">' + optsPais(s ? s.pais : 'Perú') + '</select></div>' +
                '<div><label class="p-lbl">Estado</label><select id="sgEst" class="p-inp" style="width:100%;">' + ests.map(function (e) { return '<option' + (s && s.estado === e ? ' selected' : '') + '>' + e + '</option>'; }).join('') + '</select></div></div>' +
                '<div><label class="p-lbl">Expediente vinculado</label><select id="sgExp" class="p-inp" style="width:100%;">' + optsExp(s ? s.expedienteId : 0) + '</select></div>' +
                '<div><label class="p-lbl">Asunto / Trabajo *</label><input id="sgAsu" class="p-inp" style="width:100%;" value="' + escP(s ? s.asunto : '') + '" placeholder="Ej. Contrato de arrendamiento / Renovación de poderes" /></div>' +
                '<div style="display:grid;grid-template-columns:1fr 1fr;gap:10px;">' +
                '<div><label class="p-lbl">Profesional del directorio</label><select id="sgCor" class="p-inp" style="width:100%;" onchange="if(this.selectedIndex>0){document.getElementById(\'sgProf\').value=this.options[this.selectedIndex].text.split(\' · \')[1];}">' + optsCor(s ? s.corresponsalId : 0) + '</select></div>' +
                '<div><label class="p-lbl">Profesional / Firma a cargo *</label><input id="sgProf" class="p-inp" style="width:100%;" value="' + escP(s ? s.profesional : '') + '" placeholder="Ej. Estudio Lima / Dr. Pérez" /></div></div>' +
                '<div><label class="p-lbl">Qué está haciendo *</label><input id="sgQue" class="p-inp" style="width:100%;" value="' + escP(s ? s.queHace : '') + '" placeholder="Ej. Revisión del profesional local / Trámite notarial" /></div>' +
                '<div><label class="p-lbl">Último avance</label><textarea id="sgUlt" class="p-inp" rows="2" style="width:100%;">' + escP(s ? s.ultimoAvance : '') + '</textarea></div>' +
                '<div style="display:grid;grid-template-columns:1fr 1fr;gap:10px;">' +
                '<div><label class="p-lbl">Fecha último avance</label><input type="date" id="sgFUlt" class="p-inp" style="width:100%;" value="' + escP(s ? s.fechaUltimoAvance : hoy) + '" /></div>' +
                '<div><label class="p-lbl">Fecha comprometida</label><input type="date" id="sgFComp" class="p-inp" style="width:100%;" value="' + escP(s ? s.fechaComprometida : '') + '" /></div></div>' +
                '<div><label class="p-lbl">Siguiente paso</label><input id="sgSig" class="p-inp" style="width:100%;" value="' + escP(s ? s.siguientePaso : '') + '" placeholder="Ej. Respuesta nuestra / Confirmar inscripción" /></div>' +
                '<div><label class="p-lbl">Evidencia / Documento enviado por corresponsal (opcional)</label><input type="file" id="sgFile" class="p-inp" style="width:100%;" /></div>',
                '<span role="button" class="p-btn-sec" onclick="cerrarPDrawer()">Cancelar</span>' +
                '<span role="button" class="p-btn-hero" onclick="guardarSeg(' + id + ')">Guardar seguimiento</span>');
        }

        function guardarSeg(id) {
            var asu = (document.getElementById('sgAsu').value || '').trim();
            var prof = (document.getElementById('sgProf').value || '').trim();
            var que = (document.getElementById('sgQue').value || '').trim();
            if (!asu || !prof || !que) { Swal.fire({ icon: 'warning', title: 'Campos obligatorios', text: 'Completa Asunto, Profesional a cargo y Qué está haciendo.' }); return; }
            var fd = new FormData();
            fd.append('accion', 'guardarseguimiento');
            fd.append('id', id);
            fd.append('pais', document.getElementById('sgPais').value);
            fd.append('estado', document.getElementById('sgEst').value);
            fd.append('expedienteId', document.getElementById('sgExp').value);
            fd.append('corresponsalId', document.getElementById('sgCor').value);
            fd.append('asunto', asu);
            fd.append('profesional', prof);
            fd.append('queHace', que);
            fd.append('ultimoAvance', document.getElementById('sgUlt').value);
            fd.append('fechaUltimoAvance', document.getElementById('sgFUlt').value);
            fd.append('fechaComprometida', document.getElementById('sgFComp').value);
            fd.append('siguientePaso', document.getElementById('sgSig').value);
            var f = document.getElementById('sgFile') && document.getElementById('sgFile').files[0];
            if (f) fd.append('archivo', f);
            fetch('PaisOperacion.ashx', { method: 'POST', body: fd })
                .then(function (r) { return r.json(); }).then(function (res) {
                    if (res && res.success) { cerrarPDrawer(); cargarDatosPaises(); Swal.fire({ icon: 'success', title: 'Registro guardado correctamente', timer: 1300, showConfirmButton: false }); }
                    else Swal.fire({ icon: 'error', title: 'Error', text: (res && res.error) ? res.error : 'No se pudo guardar.' });
                });
        }

        function abrirDrawerAvance(id) {
            var s = (P_DATA.seguimientos || []).filter(function (x) { return x.id === id; })[0];
            if (!s) return;
            var hoy = new Date().toISOString().slice(0, 10);
            var ests = ['En gestión', 'En revisión', 'Trámite notarial', 'Esperando respuesta', 'Sin novedades', 'Completado'];
            abrirPDrawer('Registrar Avance (' + s.pais + ')',
                '<div style="background:#F8FAFC;border:1px solid #E2E8F0;border-radius:10px;padding:10px 12px;font-size:12px;"><strong>' + escP(s.asunto) + '</strong> · ' + escP(s.profesional) + '</div>' +
                '<div><label class="p-lbl">Nuevo avance reportado *</label><textarea id="avUlt" class="p-inp" rows="3" style="width:100%;" placeholder="Ej. Corresponsal envió observaciones por correo..."></textarea></div>' +
                '<div><label class="p-lbl">Qué está haciendo ahora</label><input id="avQue" class="p-inp" style="width:100%;" value="' + escP(s.queHace) + '" /></div>' +
                '<div><label class="p-lbl">Siguiente paso</label><input id="avSig" class="p-inp" style="width:100%;" value="' + escP(s.siguientePaso) + '" /></div>' +
                '<div style="display:grid;grid-template-columns:1fr 1fr 1fr;gap:8px;">' +
                '<div><label class="p-lbl">Estado</label><select id="avEst" class="p-inp" style="width:100%;">' + ests.map(function (e) { return '<option' + (s.estado === e ? ' selected' : '') + '>' + e + '</option>'; }).join('') + '</select></div>' +
                '<div><label class="p-lbl">Fecha avance</label><input type="date" id="avFUlt" class="p-inp" style="width:100%;" value="' + hoy + '" /></div>' +
                '<div><label class="p-lbl">Fecha compromiso</label><input type="date" id="avFComp" class="p-inp" style="width:100%;" value="' + escP(s.fechaComprometida) + '" /></div></div>',
                '<span role="button" class="p-btn-sec" onclick="cerrarPDrawer()">Cancelar</span>' +
                '<span role="button" class="p-btn-hero" onclick="guardarAvance(' + id + ')">Guardar avance</span>');
        }

        function guardarAvance(id) {
            var ult = (document.getElementById('avUlt').value || '').trim();
            if (!ult) { Swal.fire({ icon: 'warning', title: 'Campo obligatorio', text: 'Ingresa el detalle del nuevo avance reportado.' }); return; }
            fetch('PaisOperacion.ashx', {
                method: 'POST', headers: { 'Content-Type': 'application/json' },
                body: JSON.stringify({
                    accion: 'registraravance', id: id,
                    ultimoAvance: document.getElementById('avUlt').value,
                    queHace: document.getElementById('avQue').value,
                    siguientePaso: document.getElementById('avSig').value,
                    estado: document.getElementById('avEst').value,
                    fechaUltimoAvance: document.getElementById('avFUlt').value,
                    fechaComprometida: document.getElementById('avFComp').value
                })
            }).then(function (r) { return r.json(); }).then(function (res) {
                if (res && res.success) { cerrarPDrawer(); cargarDatosPaises(); Swal.fire({ icon: 'success', title: 'Avance registrado', timer: 1300, showConfirmButton: false }); }
                else Swal.fire({ icon: 'error', title: 'Error', text: (res && res.error) ? res.error : 'No se pudo guardar.' });
            });
        }

        function abrirDrawerCorresponsal(id) {
            var c = (P_DATA.corresponsales || []).filter(function (x) { return x.id === id; })[0] || null;
            var paisInit = c ? c.pais : 'Perú';
            abrirPDrawer(c ? 'Editar Profesional Externo' : 'Nuevo Profesional por País',
                '<div><label class="p-lbl">País *</label><select id="crPais" class="p-inp" style="width:100%;" onchange="actualizarTelPaisCor(this.value)">' + optsPais(paisInit) + '</select></div>' +
                '<div><label class="p-lbl">Nombre del profesional *</label><input id="crNom" class="p-inp" maxlength="120" style="width:100%;" value="' + escP(c ? c.nombre : '') + '" placeholder="Ej. Dr. Carlos Mendoza" /></div>' +
                '<div><label class="p-lbl">Firma / Estudio jurídico</label><input id="crFir" class="p-inp" maxlength="150" style="width:100%;" value="' + escP(c ? c.firma : '') + '" /></div>' +
                '<div><label class="p-lbl">Especialidad</label><input id="crEsp" class="p-inp" maxlength="120" style="width:100%;" value="' + escP(c ? c.especialidad : '') + '" placeholder="Ej. Societario / Tributario / Laboral" /></div>' +
                '<div style="display:grid;grid-template-columns:1fr 1fr;gap:10px;">' +
                '<div><label class="p-lbl">Correo</label><input type="email" id="crCor" class="p-inp" maxlength="120" style="width:100%;" value="' + escP(c ? c.correo : '') + '" placeholder="abogado@estudio.com" /></div>' +
                '<div><label class="p-lbl">Teléfono</label><input type="tel" id="crTel" class="p-inp" maxlength="18" oninput="this.value=this.value.replace(/[^0-9+\\s()-]/g,\'\').slice(0,18)" style="width:100%;" value="' + escP(c ? c.telefono : '') + '" placeholder="' + escP(placeholderTelPais(paisInit)) + '" /></div></div>' +
                '<div><label class="p-lbl">Notas</label><textarea id="crNot" class="p-inp" maxlength="500" rows="2" style="width:100%;">' + escP(c ? c.notas : '') + '</textarea></div>',
                '<span role="button" class="p-btn-sec" onclick="cerrarPDrawer()">Cancelar</span>' +
                '<span role="button" class="p-btn-hero" onclick="guardarCor(' + id + ')">Guardar profesional</span>');
        }

        function guardarCor(id) {
            var nom = (document.getElementById('crNom').value || '').trim();
            var cor = (document.getElementById('crCor').value || '').trim();
            var tel = (document.getElementById('crTel').value || '').trim();
            if (nom.length < 3) { Swal.fire({ icon: 'warning', title: 'Nombre inválido', text: 'Ingresa el nombre completo del profesional (mín. 3 caracteres).' }); return; }
            if (cor && !/^[^\s@]+@[^\s@]+\.[^\s@]{2,}$/.test(cor)) { Swal.fire({ icon: 'warning', title: 'Correo inválido', text: 'Ingresa un correo electrónico válido (ej. abogado@estudio.com).' }); return; }
            var digTel = tel.replace(/\D/g, '');
            if (tel && (!/^[\d\s+\-().]{7,18}$/.test(tel) || digTel.length < 7 || digTel.length > 15 || /^(\d)\1+$/.test(digTel))) { Swal.fire({ icon: 'warning', title: 'Teléfono inválido', text: 'Ingresa un teléfono válido de 7 a 15 dígitos (ej. +57 300 123 4567).' }); return; }
            fetch('PaisOperacion.ashx', {
                method: 'POST', headers: { 'Content-Type': 'application/json' },
                body: JSON.stringify({
                    accion: 'guardarcorresponsal', id: id,
                    pais: document.getElementById('crPais').value,
                    nombre: document.getElementById('crNom').value,
                    firma: document.getElementById('crFir').value,
                    especialidad: document.getElementById('crEsp').value,
                    correo: document.getElementById('crCor').value,
                    telefono: document.getElementById('crTel').value,
                    notas: document.getElementById('crNot').value
                })
            }).then(function (r) { return r.json(); }).then(function (res) {
                if (res && res.success) { cerrarPDrawer(); cargarDatosPaises(); Swal.fire({ icon: 'success', title: 'Registro guardado correctamente', timer: 1300, showConfirmButton: false }); }
                else Swal.fire({ icon: 'error', title: 'Error', text: (res && res.error) ? res.error : 'No se pudo guardar.' });
            });
        }

        function abrirDrawerHonorario(id) {
            var h = (P_DATA.honorarios || []).filter(function (x) { return x.id === id; })[0] || null;
            var paisInit = h ? h.pais : 'Perú';
            var monInit = h ? h.moneda : monedaDePais(paisInit);
            var monedas = ['USD', 'PEN', 'COP', 'CLP', 'MXN', 'ARS', 'CRC', 'PYG', 'BRL', 'EUR', 'JPY', 'BOB', 'UYU', 'PAB', 'GTQ', 'HNL', 'NIO', 'DOP', 'CAD', 'GBP', 'CHF', 'CNY'];
            if (monedas.indexOf(monInit) < 0) monedas.unshift(monInit);
            var monOpts = monedas.map(function (m) { return '<option value="' + m + '"' + (m === monInit ? ' selected' : '') + '>' + m + '</option>'; }).join('');
            abrirPDrawer(h ? 'Editar Honorario / Presupuesto' : 'Registrar Honorario Externo',
                '<div style="display:grid;grid-template-columns:1fr 1fr;gap:10px;">' +
                '<div><label class="p-lbl">País *</label><select id="hnPais" class="p-inp" style="width:100%;" onchange="actualizarMonedaPaisHon(this.value)">' + optsPais(paisInit) + '</select></div>' +
                '<div><label class="p-lbl">Sociedad / Empresa *</label><input id="hnSoc" class="p-inp" style="width:100%;" value="' + escP(h ? h.sociedad : 'Nipponflex') + '" placeholder="Ej. Nipponflex Perú S.A.C." /></div></div>' +
                '<div><label class="p-lbl">Expediente vinculado</label><select id="hnExp" class="p-inp" style="width:100%;">' + optsExp(h ? h.expedienteId : 0) + '</select></div>' +
                '<div><label class="p-lbl">Asunto *</label><input id="hnAsu" class="p-inp" style="width:100%;" value="' + escP(h ? h.asunto : '') + '" placeholder="Ej. Renovación de poderes / Asesoría anual" /></div>' +
                '<div style="display:grid;grid-template-columns:1fr 1fr;gap:10px;">' +
                '<div><label class="p-lbl">Profesional del directorio</label><select id="hnCor" class="p-inp" style="width:100%;" onchange="if(this.selectedIndex>0){document.getElementById(\'hnProf\').value=this.options[this.selectedIndex].text.split(\' · \')[1];}">' + optsCor(h ? h.corresponsalId : 0) + '</select></div>' +
                '<div><label class="p-lbl">Profesional externo *</label><input id="hnProf" class="p-inp" style="width:100%;" value="' + escP(h ? h.profesional : '') + '" /></div></div>' +
                '<div style="display:grid;grid-template-columns:1fr 1fr 1fr;gap:8px;align-items:end;">' +
                '<div><label class="p-lbl">Moneda</label><select id="hnMon" class="p-inp" style="width:100%;font-weight:700;" onchange="recalcularHonLive()">' + monOpts + '</select></div>' +
                '<div><label class="p-lbl">Cotizado</label><input type="number" step="0.01" min="0" id="hnCot" class="p-inp" style="width:100%;" value="' + (h ? h.cotizado : 0) + '" oninput="recalcularHonLive()" /></div>' +
                '<div><label class="p-lbl">Aprobado</label><input type="number" step="0.01" min="0" id="hnApr" class="p-inp" style="width:100%;" value="' + (h ? h.aprobado : 0) + '" oninput="recalcularHonLive()" /></div></div>' +
                '<div class="items-end" style="display:grid;grid-template-columns:1fr 1fr 1fr;gap:8px;align-items:end;">' +
                '<div><label class="p-lbl">Anticipos realizados</label><input type="number" step="0.01" min="0" id="hnAnt" class="p-inp" style="width:100%;" value="' + (h ? h.anticipos : 0) + '" oninput="recalcularHonLive()" /></div>' +
                '<div><label class="p-lbl">Monto facturado</label><input type="number" step="0.01" min="0" id="hnFac" class="p-inp" style="width:100%;" value="' + (h ? h.facturado : 0) + '" oninput="recalcularHonLive()" /></div>' +
                '<div><label class="p-lbl">N° Factura</label><input id="hnNFac" class="p-inp" style="width:100%;" value="' + escP(h ? h.numeroFactura : '') + '" /></div></div>' +
                '<div id="hnCalcLive" style="background:#F8FAFC;border:1px solid #E2E8F0;border-radius:10px;padding:10px 12px;display:grid;grid-template-columns:1fr 1fr;gap:8px;font-size:12px;"></div>' +
                '<div><label class="p-lbl">Observaciones</label><textarea id="hnObs" class="p-inp" rows="2" style="width:100%;">' + escP(h ? h.observaciones : '') + '</textarea></div>',
                '<span role="button" class="p-btn-sec" onclick="cerrarPDrawer()">Cancelar</span>' +
                '<span role="button" class="p-btn-hero" onclick="guardarHon(' + id + ')">Guardar honorario</span>');
            recalcularHonLive();
        }

        function recalcularHonLive() {
            var box = document.getElementById('hnCalcLive');
            if (!box) return;
            var mon = (document.getElementById('hnMon') || {}).value || 'USD';
            var cot = parseFloat((document.getElementById('hnCot') || {}).value || '0') || 0;
            var apr = parseFloat((document.getElementById('hnApr') || {}).value || '0') || 0;
            var ant = parseFloat((document.getElementById('hnAnt') || {}).value || '0') || 0;
            var fac = parseFloat((document.getElementById('hnFac') || {}).value || '0') || 0;
            var baseP = fac > 0 ? fac : apr;
            var pend = Math.max(0, baseP - ant);
            var dif = fac > 0 ? (fac - cot) : (apr - cot);
            var difCol = dif > 0 ? '#DC2626' : '#047857';
            box.innerHTML =
                '<div><div style="font-size:10px;font-weight:800;color:#64748B;text-transform:uppercase;">Pendiente de pago</div><div class="font-code" style="font-size:14px;font-weight:800;color:' + (pend > 0 ? '#B45309' : '#047857') + ';">' + fmtM(pend, mon + ' ') + '</div></div>' +
                '<div><div style="font-size:10px;font-weight:800;color:#64748B;text-transform:uppercase;">Dif. Cotiz. vs Fact.</div><div class="font-code" style="font-size:14px;font-weight:800;color:' + difCol + ';">' + (dif > 0 ? '+' : '') + fmtM(dif, mon + ' ') + '</div></div>';
        }

        function guardarHon(id) {
            var soc = (document.getElementById('hnSoc').value || '').trim();
            var asu = (document.getElementById('hnAsu').value || '').trim();
            var prof = (document.getElementById('hnProf').value || '').trim();
            var cot = parseFloat(document.getElementById('hnCot').value || '0');
            var apr = parseFloat(document.getElementById('hnApr').value || '0');
            var ant = parseFloat(document.getElementById('hnAnt').value || '0');
            var fac = parseFloat(document.getElementById('hnFac').value || '0');
            if (!soc || !asu || !prof) { Swal.fire({ icon: 'warning', title: 'Campos obligatorios', text: 'Completa Sociedad, Asunto y Profesional externo.' }); return; }
            if (cot < 0 || apr < 0 || ant < 0 || fac < 0) { Swal.fire({ icon: 'warning', title: 'Montos inválidos', text: 'Los montos no pueden ser negativos.' }); return; }
            fetch('PaisOperacion.ashx', {
                method: 'POST', headers: { 'Content-Type': 'application/json' },
                body: JSON.stringify({
                    accion: 'guardarhonorario', id: id,
                    pais: document.getElementById('hnPais').value,
                    sociedad: document.getElementById('hnSoc').value,
                    expedienteId: document.getElementById('hnExp').value,
                    asunto: document.getElementById('hnAsu').value,
                    corresponsalId: document.getElementById('hnCor').value,
                    profesional: document.getElementById('hnProf').value,
                    moneda: document.getElementById('hnMon').value,
                    cotizado: document.getElementById('hnCot').value,
                    aprobado: document.getElementById('hnApr').value,
                    anticipos: document.getElementById('hnAnt').value,
                    facturado: document.getElementById('hnFac').value,
                    numeroFactura: document.getElementById('hnNFac').value,
                    observaciones: document.getElementById('hnObs').value
                })
            }).then(function (r) { return r.json(); }).then(function (res) {
                if (res && res.success) { cerrarPDrawer(); cargarDatosPaises(); Swal.fire({ icon: 'success', title: 'Registro guardado correctamente', timer: 1300, showConfirmButton: false }); }
                else Swal.fire({ icon: 'error', title: 'Error', text: (res && res.error) ? res.error : 'No se pudo guardar.' });
            });
        }

        function eliminarSeg(id) {
            Swal.fire({ icon: 'warning', title: '¿Eliminar seguimiento?', showCancelButton: true, confirmButtonText: 'Sí, eliminar', cancelButtonText: 'Cancelar', confirmButtonColor: '#DC2626' })
                .then(function (r) { if (r.isConfirmed) fetch('PaisOperacion.ashx', { method: 'POST', headers: { 'Content-Type': 'application/json' }, body: JSON.stringify({ accion: 'eliminarseguimiento', id: id }) }).then(function () { cargarDatosPaises(); }); });
        }
        function eliminarCor(id) {
            Swal.fire({ icon: 'warning', title: '¿Eliminar profesional del directorio?', showCancelButton: true, confirmButtonText: 'Sí, eliminar', cancelButtonText: 'Cancelar', confirmButtonColor: '#DC2626' })
                .then(function (r) { if (r.isConfirmed) fetch('PaisOperacion.ashx', { method: 'POST', headers: { 'Content-Type': 'application/json' }, body: JSON.stringify({ accion: 'eliminarcorresponsal', id: id }) }).then(function () { cargarDatosPaises(); }); });
        }
        function eliminarHon(id) {
            Swal.fire({ icon: 'warning', title: '¿Eliminar registro de honorarios?', showCancelButton: true, confirmButtonText: 'Sí, eliminar', cancelButtonText: 'Cancelar', confirmButtonColor: '#DC2626' })
                .then(function (r) { if (r.isConfirmed) fetch('PaisOperacion.ashx', { method: 'POST', headers: { 'Content-Type': 'application/json' }, body: JSON.stringify({ accion: 'eliminarhonorario', id: id }) }).then(function () { cargarDatosPaises(); }); });
        }

        cargarDatosPaises();
    </script>
</asp:Content>
