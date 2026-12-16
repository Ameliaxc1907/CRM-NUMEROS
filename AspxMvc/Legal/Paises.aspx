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
    <script src="LegalSwalFix.js?v=20261211-capa"></script>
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

        .p-mod-bg { position: fixed; inset: 0; background: rgba(15,23,42,.55); -webkit-backdrop-filter: blur(2px); backdrop-filter: blur(2px); z-index: 10050; display: none; align-items: center; justify-content: center; padding: 16px; box-sizing: border-box; }
        .p-mod-bg.open { display: flex; }
        .p-mod { width: 100%; max-width: 900px; max-height: 90vh; background: #fff; border-radius: 16px; box-shadow: 0 24px 60px rgba(15,23,42,.26); display: flex; flex-direction: column; overflow: hidden; }
        .p-mod-head { padding: 15px 20px; background: linear-gradient(135deg,#0B315B 0%,#1769C2 100%) !important; color: #FFFFFF !important; display: flex; justify-content: space-between; align-items: center; }
        #modalAdminPaises .p-mod-head h3 { margin: 0; font-size: 16px; font-weight: 800; color: #FFFFFF !important; background: transparent !important; text-shadow: none !important; }
        .p-mod-body { padding: 18px 20px; overflow-y: auto; flex: 1; display: flex; flex-direction: column; gap: 14px; }
        .p-mod-form { background: #F8FAFC; border: 1px solid #E2E8F0; border-radius: 12px; padding: 14px; display: grid; grid-template-columns: 2.2fr 0.8fr 0.9fr auto; gap: 10px; align-items: end; }
        @media (max-width: 720px) { .p-mod-form { grid-template-columns: 1fr; } }
        .p-pred-wrap { position: relative; width: 100%; }
        .p-pred-ghost { position: absolute; inset: 0; padding: 7px 11px; font-size: 12.5px; color: #94A3B8; pointer-events: none; white-space: nowrap; overflow: hidden; border: 1px solid transparent; box-sizing: border-box; }
        .p-pred-wrap input.p-inp { position: relative; background: transparent !important; width: 100%; z-index: 2; }
        .p-sug-list { position: absolute; top: calc(100% + 4px); left: 0; right: 0; background: #FFFFFF; border: 1px solid #CBD5E1; border-radius: 10px; box-shadow: 0 12px 26px rgba(15,23,42,.16); max-height: 210px; overflow-y: auto; z-index: 40; display: none; }
        .p-sug-list.open { display: block; }
        .p-sug-item { padding: 8px 11px; font-size: 12.5px; color: #0F172A; display: flex; justify-content: space-between; align-items: center; gap: 8px; cursor: pointer; border-bottom: 1px solid #F1F5F9; }
        .p-sug-item:last-child { border-bottom: none; }
        .p-sug-item:hover { background: #EFF6FF; color: #0A54A9; }
        .p-sug-meta { font-size: 11px; font-weight: 700; color: #64748B; }
        .p-act-btn { display: inline-flex; align-items: center; padding: 4px 10px; border-radius: 8px; border: 1px solid #CBD5E1; background: #fff; color: #0F315F; font-size: 11.5px; font-weight: 600; cursor: pointer; user-select: none; }
        .p-act-btn:hover { border-color: #1769C2; color: #1769C2; background: #EFF6FF; }
        .p-act-btn--warn { color: #B45309; border-color: #FDE68A; background: #FFFBEB; }
        .p-act-btn--ok { color: #047857; border-color: #A7F3D0; background: #ECFDF5; }
        .p-act-btn--del { color: #DC2626; border-color: #FECACA; background: #FEF2F2; }
        .swal2-container { z-index: 20000 !important; }
    </style>
</asp:Content>

<asp:Content ID="Content2" ContentPlaceHolderID="MainContent" runat="server">
    <div class="p-wrap">
        <div class="p-head">
            <div>
                <h1>Seguimiento Internacional y Honorarios</h1>
                <p>Control por país (qué está haciendo, último avance, siguiente paso), alertas de inactividad, directorio de corresponsales y presupuestos externos</p>
            </div>
            <div style="display:flex;gap:8px;flex-wrap:wrap;">
                <span role="button" tabindex="0" class="p-btn-sec" onclick="imprimirReporteEjecutivoPaises()">Reporte Ejecutivo</span>
                <span role="button" tabindex="0" class="p-btn-sec" onclick="abrirModalAdminPaises()">Administrar países</span>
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

    <div id="modalAdminPaises" class="p-mod-bg" onclick="if(event.target===this)cerrarModalAdminPaises()">
        <div class="p-mod">
            <div class="p-mod-head">
                <h3>Administrar países</h3>
                <span role="button" tabindex="0" onclick="cerrarModalAdminPaises()" style="width:28px;height:28px;border-radius:9999px;background:rgba(255,255,255,.16);color:#fff;display:inline-flex;align-items:center;justify-content:center;cursor:pointer;font-weight:700;">&#10005;</span>
            </div>
            <div class="p-mod-body">
                <input type="hidden" id="hdAdmPaisId" value="0" />
                <div class="p-mod-form">
                    <div>
                        <label class="p-lbl" for="admPaisNombre">Nombre del país (Tab para autocompletar)</label>
                        <div class="p-pred-wrap">
                            <span id="admPaisGhost" class="p-pred-ghost"></span>
                            <input type="text" id="admPaisNombre" class="p-inp" maxlength="80" placeholder="Ej. España, Uruguay, Panamá..." autocomplete="off" oninput="actualizarPredictorPais()" onkeydown="manejarTabPais(event)" onfocus="actualizarPredictorPais()" onblur="setTimeout(cerrarSugerenciasPais, 160)" />
                            <div id="admPaisSugBox" class="p-sug-list"></div>
                        </div>
                    </div>
                    <div>
                        <label class="p-lbl" for="admPaisIso">Código ISO</label>
                        <input type="text" id="admPaisIso" class="p-inp" maxlength="3" placeholder="EC" style="width:100%;text-transform:uppercase;" />
                    </div>
                    <div>
                        <label class="p-lbl" for="admPaisMoneda">Moneda</label>
                        <input type="text" id="admPaisMoneda" class="p-inp" maxlength="40" placeholder="USD" style="width:100%;text-transform:uppercase;" />
                    </div>
                    <div style="display:flex;gap:6px;">
                        <span id="btnGuardarAdmPais" role="button" tabindex="0" class="p-btn-hero" onclick="guardarPaisAdmin()">Agregar</span>
                        <span id="btnCancelarEditPais" role="button" tabindex="0" class="p-btn-sec" style="display:none;" onclick="limpiarFormPaisAdmin()">Cancelar</span>
                    </div>
                </div>

                <div style="display:flex;justify-content:space-between;align-items:center;gap:10px;flex-wrap:wrap;">
                    <span style="font-size:12.5px;font-weight:700;color:#0F315F;">Catálogo centralizado de países (<span id="lblAdmPaisesCnt">0</span>)</span>
                    <input type="search" id="txtBusAdmPais" class="p-inp" style="min-width:220px;" placeholder="Buscar por nombre, ISO o moneda..." oninput="renderTablaAdminPaises()" />
                </div>

                <div style="overflow:auto;max-height:360px;border:1px solid #E2E8F0;border-radius:12px;">
                    <table class="p-table">
                        <thead>
                            <tr>
                                <th>País</th>
                                <th>ISO</th>
                                <th>Moneda</th>
                                <th>Estado</th>
                                <th style="text-align:right;">Acciones</th>
                            </tr>
                        </thead>
                        <tbody id="tbAdminPaises"></tbody>
                    </table>
                </div>
            </div>
        </div>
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
            if (el) {
                el.value = monedaDePais(pais);
                el.dispatchEvent(new Event('change', { bubbles: true }));
            }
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

        function imprimirReporteEjecutivoPaises() {
            var segs = P_DATA.seguimientos || [];
            var hons = P_DATA.honorarios || [];
            var fp = (document.getElementById('filPaisSeg') || {}).value || '';
            var lista = fp ? segs.filter(function (s) { return s.pais === fp; }) : segs;
            var honLista = fp ? hons.filter(function (h) { return h.pais === fp; }) : hons;
            var alertas = lista.filter(function (s) { return s.alertaInactividad; }).length;
            var aprobTot = honLista.reduce(function (a, h) { return a + (Number(h.aprobado) || 0); }, 0);
            var pendTot = honLista.reduce(function (a, h) { return a + (Number(h.pendiente) || 0); }, 0);
            var fechaStr = new Date().toLocaleString('es-EC', { dateStyle: 'medium', timeStyle: 'short' });
            var logoUrl = '<%= ResolveUrl("~/Legal/img/numeros-one-logo.jpg") %>';

            var rowsSeg = lista.length ? lista.map(function (s) {
                return '<tr>' +
                    '<td><strong>' + escP(s.pais) + '</strong></td>' +
                    '<td>' + escP(s.asunto) + '</td>' +
                    '<td>' + escP(s.profesional) + '</td>' +
                    '<td>' + escP(s.queHace) + ' <span class="pill ' + (s.alertaInactividad ? 'pill-red' : 'pill-ok') + '">' + escP(s.estado) + '</span></td>' +
                    '<td><strong>' + escP(s.fechaUltimoAvanceFmt) + ':</strong> ' + escP(s.ultimoAvance) + (s.alertaInactividad ? '<div class="alerta">' + escP(s.alertaMotivo) + '</div>' : '') + '</td>' +
                    '<td>' + escP(s.siguientePaso) + '<div class="sub">Compromiso: ' + escP(s.fechaComprometidaFmt) + '</div></td>' +
                '</tr>';
            }).join('') : '<tr><td colspan="6" style="text-align:center;color:#64748B;">Sin gestiones registradas.</td></tr>';

            var rowsHon = honLista.length ? honLista.map(function (h) {
                return '<tr>' +
                    '<td><strong>' + escP(h.pais) + '</strong></td>' +
                    '<td>' + escP(h.sociedad || '-') + '</td>' +
                    '<td>' + escP(h.asunto || '-') + '</td>' +
                    '<td style="text-align:right;">$' + (Number(h.aprobado) || 0).toLocaleString('en-US', { minimumFractionDigits: 2 }) + '</td>' +
                    '<td style="text-align:right;">$' + (Number(h.anticipos) || 0).toLocaleString('en-US', { minimumFractionDigits: 2 }) + '</td>' +
                    '<td style="text-align:right;font-weight:700;color:#B45309;">$' + (Number(h.pendiente) || 0).toLocaleString('en-US', { minimumFractionDigits: 2 }) + '</td>' +
                '</tr>';
            }).join('') : '<tr><td colspan="6" style="text-align:center;color:#64748B;">Sin honorarios registrados.</td></tr>';

            var docHtml = '<!DOCTYPE html><html><head><meta charset="utf-8"><title>Reporte Ejecutivo Internacional</title><style>' +
                '@page{size:A4 landscape;margin:12mm;} body{font-family:"Segoe UI",Arial,sans-serif;color:#0F172A;margin:0;font-size:11.5px;}' +
                '.hd{display:flex;justify-content:space-between;align-items:flex-end;border-bottom:3px solid #0F315F;padding-bottom:10px;margin-bottom:14px;}' +
                '.hd-l{display:flex;align-items:center;gap:12px;} .hd-l img{height:44px;width:auto;object-fit:contain;}' +
                '.brand{font-size:10px;font-weight:800;color:#0A54A9;text-transform:uppercase;letter-spacing:.06em;}' +
                'h1{margin:2px 0 0;font-size:18px;color:#0F315F;} .meta{text-align:right;font-size:11px;color:#475569;}' +
                '.kpis{display:grid;grid-template-columns:repeat(4,1fr);gap:10px;margin-bottom:14px;}' +
                '.kpi{border:1px solid #CBD5E1;border-radius:8px;padding:8px 12px;background:#F8FAFC;}' +
                '.kpi-l{font-size:9.5px;font-weight:700;color:#64748B;text-transform:uppercase;} .kpi-v{font-size:18px;font-weight:800;color:#0F315F;margin-top:2px;}' +
                'h2{font-size:12px;text-transform:uppercase;color:#0F315F;margin:14px 0 6px;border-left:3px solid #0A54A9;padding-left:8px;}' +
                'table{width:100%;border-collapse:collapse;margin-bottom:12px;} th{background:#0F315F;color:#fff;text-align:left;padding:7px 8px;font-size:10px;text-transform:uppercase;}' +
                'td{border:1px solid #E2E8F0;padding:6px 8px;vertical-align:top;} tr:nth-child(even) td{background:#F8FAFC;}' +
                '.pill{display:inline-block;padding:1px 6px;border-radius:99px;font-size:9.5px;font-weight:700;} .pill-ok{background:#DBEAFE;color:#0F315F;} .pill-red{background:#FEE2E2;color:#B91C1C;}' +
                '.alerta{color:#B91C1C;font-weight:700;font-size:10px;margin-top:2px;} .sub{color:#64748B;font-size:10px;margin-top:2px;}' +
                '.ft{margin-top:12px;border-top:1px solid #CBD5E1;padding-top:6px;display:flex;justify-content:space-between;font-size:10px;color:#64748B;}' +
                '</style></head><body>' +
                '<div class="hd"><div class="hd-l"><img src="' + logoUrl + '" alt="Números" /><div><div class="brand">Números - Asesoría Legal y Tributaria</div><h1>Reporte Ejecutivo Internacional por País' + (fp ? (' — ' + escP(fp)) : '') + '</h1></div></div><div class="meta">Emitido: ' + escP(fechaStr) + '</div></div>' +
                '<div class="kpis">' +
                '  <div class="kpi"><div class="kpi-l">Gestiones activas</div><div class="kpi-v">' + lista.length + '</div></div>' +
                '  <div class="kpi"><div class="kpi-l">Alertas sin novedades</div><div class="kpi-v" style="color:#B91C1C;">' + alertas + '</div></div>' +
                '  <div class="kpi"><div class="kpi-l">Honorarios aprobados</div><div class="kpi-v">$' + aprobTot.toLocaleString('en-US', { minimumFractionDigits: 0, maximumFractionDigits: 0 }) + '</div></div>' +
                '  <div class="kpi"><div class="kpi-l">Saldo pendiente</div><div class="kpi-v" style="color:#B45309;">$' + pendTot.toLocaleString('en-US', { minimumFractionDigits: 0, maximumFractionDigits: 0 }) + '</div></div>' +
                '</div>' +
                '<h2>Situación operativa por país</h2>' +
                '<table><thead><tr><th>País</th><th>Asunto</th><th>Profesional / Firma</th><th>Qué está haciendo</th><th>Último avance</th><th>Siguiente paso</th></tr></thead><tbody>' + rowsSeg + '</tbody></table>' +
                '<h2>Control de honorarios y presupuestos externos</h2>' +
                '<table><thead><tr><th>País</th><th>Sociedad</th><th>Asunto</th><th style="text-align:right;">Aprobado</th><th style="text-align:right;">Anticipos</th><th style="text-align:right;">Pendiente</th></tr></thead><tbody>' + rowsHon + '</tbody></table>' +
                '<div class="ft"><span>Números - Asesoría Legal y Tributaria</span><span>Reporte gerencial consolidado</span></div>' +
                '</body></html>';

            var frm = document.getElementById('frmPrintPaises');
            if (!frm) {
                frm = document.createElement('iframe');
                frm.id = 'frmPrintPaises';
                frm.style.cssText = 'position:fixed;right:0;bottom:0;width:0;height:0;border:0;visibility:hidden;';
                document.body.appendChild(frm);
            }
            frm.contentWindow.document.open();
            frm.contentWindow.document.write(docHtml);
            frm.contentWindow.document.close();
            setTimeout(function () { frm.contentWindow.focus(); frm.contentWindow.print(); }, 250);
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
            var lista = (P_DATA.paises || []).slice();
            if (sel && lista.indexOf(sel) < 0) lista.unshift(sel);
            return lista.map(function (p) { return '<option value="' + escP(p) + '"' + (p === sel ? ' selected' : '') + '>' + escP(p) + '</option>'; }).join('');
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

        var CATALOGO_PAISES_STD = [
            { nombre: 'Ecuador', iso: 'EC', moneda: 'USD' },
            { nombre: 'Colombia', iso: 'CO', moneda: 'COP' },
            { nombre: 'Perú', iso: 'PE', moneda: 'PEN' },
            { nombre: 'Argentina', iso: 'AR', moneda: 'ARS' },
            { nombre: 'Chile', iso: 'CL', moneda: 'CLP' },
            { nombre: 'Brasil', iso: 'BR', moneda: 'BRL' },
            { nombre: 'México', iso: 'MX', moneda: 'MXN' },
            { nombre: 'Costa Rica', iso: 'CR', moneda: 'CRC' },
            { nombre: 'Paraguay', iso: 'PY', moneda: 'PYG' },
            { nombre: 'Uruguay', iso: 'UY', moneda: 'UYU' },
            { nombre: 'Bolivia', iso: 'BO', moneda: 'BOB' },
            { nombre: 'Panamá', iso: 'PA', moneda: 'USD' },
            { nombre: 'Guatemala', iso: 'GT', moneda: 'GTQ' },
            { nombre: 'Honduras', iso: 'HN', moneda: 'HNL' },
            { nombre: 'El Salvador', iso: 'SV', moneda: 'USD' },
            { nombre: 'Nicaragua', iso: 'NI', moneda: 'NIO' },
            { nombre: 'República Dominicana', iso: 'DO', moneda: 'DOP' },
            { nombre: 'Venezuela', iso: 'VE', moneda: 'VES' },
            { nombre: 'Estados Unidos', iso: 'US', moneda: 'USD' },
            { nombre: 'Canadá', iso: 'CA', moneda: 'CAD' },
            { nombre: 'España', iso: 'ES', moneda: 'EUR' },
            { nombre: 'Portugal', iso: 'PT', moneda: 'EUR' },
            { nombre: 'Francia', iso: 'FR', moneda: 'EUR' },
            { nombre: 'Alemania', iso: 'DE', moneda: 'EUR' },
            { nombre: 'Italia', iso: 'IT', moneda: 'EUR' },
            { nombre: 'Reino Unido', iso: 'GB', moneda: 'GBP' },
            { nombre: 'Suiza', iso: 'CH', moneda: 'CHF' },
            { nombre: 'Países Bajos', iso: 'NL', moneda: 'EUR' },
            { nombre: 'Japón', iso: 'JP', moneda: 'JPY' },
            { nombre: 'China', iso: 'CN', moneda: 'CNY' }
        ];
        var ADM_PAISES = [];
        var admPaisSugerencia = null;

        function normTxtPais(s) {
            return String(s || '').toLowerCase().normalize('NFD').replace(/[\u0300-\u036f]/g, '').trim();
        }

        function actualizarPredictorPais() {
            var inp = document.getElementById('admPaisNombre');
            var ghost = document.getElementById('admPaisGhost');
            var box = document.getElementById('admPaisSugBox');
            if (!inp || !ghost) return;
            var val = inp.value || '';
            var nv = normTxtPais(val);
            admPaisSugerencia = null;
            if (!nv) {
                ghost.textContent = '';
                if (box) { box.innerHTML = ''; box.classList.remove('open'); }
                return;
            }
            var matches = [];
            for (var i = 0; i < CATALOGO_PAISES_STD.length; i++) {
                var item = CATALOGO_PAISES_STD[i];
                var nm = normTxtPais(item.nombre);
                if (nm.indexOf(nv) === 0 && !admPaisSugerencia && item.nombre.length > val.length) {
                    admPaisSugerencia = item;
                }
                if (nm.indexOf(nv) >= 0 || normTxtPais(item.iso).indexOf(nv) === 0) {
                    matches.push({ idx: i, item: item });
                }
            }
            ghost.textContent = admPaisSugerencia ? (val + admPaisSugerencia.nombre.substring(val.length)) : '';
            if (box) {
                if (matches.length) {
                    box.innerHTML = matches.slice(0, 8).map(function (m) {
                        return '<div class="p-sug-item" onmousedown="seleccionarSugerenciaPais(' + m.idx + ')">' +
                            '<strong>' + escP(m.item.nombre) + '</strong>' +
                            '<span class="p-sug-meta">' + escP(m.item.iso) + ' · ' + escP(m.item.moneda) + '</span></div>';
                    }).join('');
                    box.classList.add('open');
                } else {
                    box.innerHTML = '';
                    box.classList.remove('open');
                }
            }
        }

        function seleccionarSugerenciaPais(idx) {
            var item = CATALOGO_PAISES_STD[idx];
            if (!item) return;
            document.getElementById('admPaisNombre').value = item.nombre;
            document.getElementById('admPaisGhost').textContent = '';
            document.getElementById('admPaisIso').value = item.iso;
            document.getElementById('admPaisMoneda').value = item.moneda;
            admPaisSugerencia = null;
            cerrarSugerenciasPais();
        }

        function cerrarSugerenciasPais() {
            var box = document.getElementById('admPaisSugBox');
            if (box) box.classList.remove('open');
            autocompletarCatalogoPais();
        }

        function manejarTabPais(e) {
            if (e.key === 'Tab' && admPaisSugerencia) {
                e.preventDefault();
                document.getElementById('admPaisNombre').value = admPaisSugerencia.nombre;
                document.getElementById('admPaisGhost').textContent = '';
                document.getElementById('admPaisIso').value = admPaisSugerencia.iso;
                document.getElementById('admPaisMoneda').value = admPaisSugerencia.moneda;
                admPaisSugerencia = null;
                var box = document.getElementById('admPaisSugBox');
                if (box) box.classList.remove('open');
            }
        }

        function autocompletarCatalogoPais() {
            var val = normTxtPais(document.getElementById('admPaisNombre').value);
            if (!val) return;
            for (var i = 0; i < CATALOGO_PAISES_STD.length; i++) {
                if (normTxtPais(CATALOGO_PAISES_STD[i].nombre) === val) {
                    if (!document.getElementById('admPaisIso').value.trim()) document.getElementById('admPaisIso').value = CATALOGO_PAISES_STD[i].iso;
                    if (!document.getElementById('admPaisMoneda').value.trim()) document.getElementById('admPaisMoneda').value = CATALOGO_PAISES_STD[i].moneda;
                    break;
                }
            }
        }

        function abrirModalAdminPaises() {
            limpiarFormPaisAdmin();
            document.getElementById('modalAdminPaises').classList.add('open');
            cargarCatalogoPaisesAdmin();
        }
        function cerrarModalAdminPaises() {
            document.getElementById('modalAdminPaises').classList.remove('open');
        }
        function limpiarFormPaisAdmin() {
            document.getElementById('hdAdmPaisId').value = '0';
            document.getElementById('admPaisNombre').value = '';
            document.getElementById('admPaisGhost').textContent = '';
            document.getElementById('admPaisIso').value = '';
            document.getElementById('admPaisMoneda').value = '';
            document.getElementById('btnGuardarAdmPais').textContent = 'Agregar';
            document.getElementById('btnCancelarEditPais').style.display = 'none';
            admPaisSugerencia = null;
        }
        function cargarCatalogoPaisesAdmin() {
            fetch('PaisOperacion.ashx?accion=listar_paises&_=' + Date.now(), { credentials: 'same-origin' })
                .then(function (r) { return r.json(); })
                .then(function (res) {
                    if (!res || !res.success) return;
                    ADM_PAISES = res.paises || [];
                    renderTablaAdminPaises();
                });
        }
        function renderTablaAdminPaises() {
            var tb = document.getElementById('tbAdminPaises');
            var q = normTxtPais(document.getElementById('txtBusAdmPais').value);
            var rows = ADM_PAISES.filter(function (p) {
                return !q || normTxtPais(p.nombre + ' ' + p.iso + ' ' + p.moneda).indexOf(q) >= 0;
            });
            document.getElementById('lblAdmPaisesCnt').textContent = rows.length;
            if (!rows.length) {
                tb.innerHTML = '<tr><td colspan="5" style="text-align:center;color:#64748B;padding:18px;">Sin países registrados.</td></tr>';
                return;
            }
            tb.innerHTML = rows.map(function (p) {
                var estPill = p.activo
                    ? '<span class="p-pill p-pill--green">Activo</span>'
                    : '<span class="p-pill p-pill--amber">Inactivo</span>';
                var btnToggle = p.activo
                    ? '<span role="button" tabindex="0" class="p-act-btn p-act-btn--warn" onclick="togglePaisAdmin(' + p.id + ')">Desactivar</span>'
                    : '<span role="button" tabindex="0" class="p-act-btn p-act-btn--ok" onclick="togglePaisAdmin(' + p.id + ')">Activar</span>';
                var btnDel = p.enUso === 0
                    ? ' <span role="button" tabindex="0" class="p-act-btn p-act-btn--del" onclick="eliminarPaisAdmin(' + p.id + ', \'' + escP(p.nombre).replace(/'/g, "\\'") + '\')">Eliminar</span>'
                    : '';
                return '<tr>' +
                    '<td><strong>' + escP(p.nombre) + '</strong>' + (p.enUso > 0 ? ' <span style="font-size:11px;color:#64748B;">(' + p.enUso + ' reg.)</span>' : '') + '</td>' +
                    '<td>' + escP(p.iso || '-') + '</td>' +
                    '<td>' + escP(p.moneda || '-') + '</td>' +
                    '<td>' + estPill + '</td>' +
                    '<td style="text-align:right;white-space:nowrap;">' +
                        '<span role="button" tabindex="0" class="p-act-btn" onclick="editarPaisAdmin(' + p.id + ')">Editar</span> ' +
                        btnToggle + btnDel +
                    '</td></tr>';
            }).join('');
        }
        function editarPaisAdmin(id) {
            var p = ADM_PAISES.find(function (x) { return x.id === id; });
            if (!p) return;
            document.getElementById('hdAdmPaisId').value = p.id;
            document.getElementById('admPaisNombre').value = p.nombre || '';
            document.getElementById('admPaisGhost').textContent = '';
            document.getElementById('admPaisIso').value = p.iso || '';
            document.getElementById('admPaisMoneda').value = p.moneda || '';
            document.getElementById('btnGuardarAdmPais').textContent = 'Guardar';
            document.getElementById('btnCancelarEditPais').style.display = 'inline-flex';
        }
        function guardarPaisAdmin() {
            var id = parseInt(document.getElementById('hdAdmPaisId').value || '0', 10) || 0;
            var nombre = (document.getElementById('admPaisNombre').value || '').trim();
            var iso = (document.getElementById('admPaisIso').value || '').trim().toUpperCase();
            var moneda = (document.getElementById('admPaisMoneda').value || '').trim().toUpperCase();
            if (!nombre || !iso || !moneda) {
                Swal.fire({ icon: 'warning', title: 'Campos requeridos', text: 'Completa nombre, código ISO y moneda predeterminada.' });
                return;
            }
            var existente = ADM_PAISES.find(function (x) { return x.id === id; });
            fetch('PaisOperacion.ashx', {
                method: 'POST',
                headers: { 'Content-Type': 'application/json' },
                credentials: 'same-origin',
                body: JSON.stringify({ accion: 'guardarpais', id: id, nombre: nombre, iso: iso, moneda: moneda, activo: existente ? existente.activo : true })
            }).then(function (r) { return r.json(); }).then(function (res) {
                if (res && res.success) {
                    limpiarFormPaisAdmin();
                    cargarCatalogoPaisesAdmin();
                    cargarDatosPaises();
                    Swal.fire({ icon: 'success', title: id > 0 ? 'País actualizado' : 'País agregado', timer: 1300, showConfirmButton: false });
                } else {
                    Swal.fire({ icon: 'error', title: 'No se pudo guardar', text: (res && res.error) || 'Verifica los datos ingresados.' });
                }
            });
        }
        function togglePaisAdmin(id) {
            fetch('PaisOperacion.ashx', {
                method: 'POST',
                headers: { 'Content-Type': 'application/json' },
                credentials: 'same-origin',
                body: JSON.stringify({ accion: 'togglepais', id: id })
            }).then(function (r) { return r.json(); }).then(function (res) {
                if (res && res.success) {
                    cargarCatalogoPaisesAdmin();
                    cargarDatosPaises();
                } else {
                    Swal.fire({ icon: 'error', title: 'Error', text: (res && res.error) || 'No se pudo actualizar el estado.' });
                }
            });
        }
        function eliminarPaisAdmin(id, nombre) {
            Swal.fire({
                icon: 'warning',
                title: '¿Eliminar país?',
                text: 'Se eliminará "' + nombre + '" porque no tiene registros asociados.',
                showCancelButton: true,
                confirmButtonText: 'Sí, eliminar',
                cancelButtonText: 'Cancelar',
                confirmButtonColor: '#DC2626'
            }).then(function (r) {
                if (!r.isConfirmed) return;
                fetch('PaisOperacion.ashx', {
                    method: 'POST',
                    headers: { 'Content-Type': 'application/json' },
                    credentials: 'same-origin',
                    body: JSON.stringify({ accion: 'eliminarpais', id: id })
                }).then(function (resp) { return resp.json(); }).then(function (res) {
                    if (res && res.success) {
                        cargarCatalogoPaisesAdmin();
                        cargarDatosPaises();
                    } else {
                        Swal.fire({ icon: 'error', title: 'No permitido', text: (res && res.error) || 'No se pudo eliminar.' });
                    }
                });
            });
        }

        cargarDatosPaises();
    </script>
</asp:Content>
