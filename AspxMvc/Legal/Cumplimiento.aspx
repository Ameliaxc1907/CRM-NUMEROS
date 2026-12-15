<%@ Page Title="Cumplimiento y Trámites Públicos - Área Legal" Language="C#" MasterPageFile="~/Site1.Master" AutoEventWireup="true" %>
<script runat="server">
    protected override void OnPreInit(EventArgs e)
    {
        Session["modulo"] = "LEGAL";
        base.OnPreInit(e);
    }
</script>

<asp:Content ID="Content1" ContentPlaceHolderID="head" runat="server">
    <link href="LegalTypography.css" rel="stylesheet" />
    <script src="LegalSwalFix.js?v=20261215-lss"></script>
    <style>
        .c-wrap { width: 100%; background: #F8FAFC; padding: 18px 22px 32px; box-sizing: border-box; color: #0F172A; }
        .c-head { display: flex; justify-content: space-between; align-items: center; gap: 14px; flex-wrap: wrap; margin-bottom: 16px; background: #ffffff; border: 1.5px solid #E2E8F0; padding: 18px 22px; border-radius: 16px; color: #0f172a; }
        .c-head h1 { margin: 0; font-size: 1.55rem; font-weight: 800; color: #0f172a !important; }
        .c-head p { margin: 3px 0 0; font-size: 12.5px; color: #64748B !important; }
        .c-btn-hero { display: inline-flex; align-items: center; gap: 6px; padding: 7px 16px; border-radius: 9999px; background-color: #084298; background-image: none; color: #fff; font-size: 12.5px; font-weight: 700; cursor: pointer; user-select: none; box-shadow: none; border: 1px solid #084298; transition: background-color .15s ease; }
        .c-btn-hero:hover { background-color: #06357a; border-color: #06357a; }
        .c-btn-sec { display: inline-flex; align-items: center; gap: 6px; padding: 6px 12px; border-radius: 10px; background: #fff; border: 1px solid #CBD5E1; color: #1E293B; font-size: 12px; font-weight: 700; cursor: pointer; user-select: none; text-decoration: none; }
        .c-btn-sec:hover { border-color: #0A54A9; color: #0A54A9; background: #EFF6FF; }
        .c-btn-ok { background: #047857; color: #fff; border: 1px solid #047857; }
        .c-btn-ok:hover { background: #065F46; color: #fff; }

        .c-kpis { display: grid; grid-template-columns: repeat(4, 1fr); gap: 14px; margin-bottom: 16px; }
        @media (max-width: 980px) { .c-kpis { grid-template-columns: repeat(2, 1fr); } }
        .c-kpi { background: #fff; border: 1.5px solid #E2E8F0; border-radius: 16px; padding: 14px 18px; cursor: pointer; transition: all .16s ease; user-select: none; }
        .c-kpi:hover { transform: translateY(-1px); box-shadow: 0 6px 18px rgba(15,49,95,.08); }
        .c-kpi-lbl { font-size: 11px; font-weight: 800; text-transform: uppercase; letter-spacing: .05em; color: #64748B; }
        .c-kpi-num { font-size: 27px; font-weight: 800; margin-top: 4px; line-height: 1.1; color: #0F315F; }
        .c-kpi-sub { font-size: 11px; color: #64748B; margin-top: 3px; }

        .c-tabs { display: flex; gap: 8px; flex-wrap: wrap; margin-bottom: 14px; }
        .c-tab { padding: 8px 16px; border-radius: 9999px; font-size: 12.5px; font-weight: 700; cursor: pointer; border: 1px solid #E2E8F0; background: #fff; color: #475569; user-select: none; }
        .c-tab.active { background: #0F315F; border-color: #0F315F; color: #fff; }

        .c-card { background: #fff; border: 1.5px solid rgba(15,49,95,.1); border-radius: 16px; box-shadow: 0 6px 20px rgba(15,49,95,.04); overflow: hidden; margin-bottom: 16px; }
        .c-card-head { padding: 13px 18px; border-bottom: 1px solid #F1F5F9; background: #ffffff; display: flex; justify-content: space-between; align-items: center; gap: 10px; flex-wrap: wrap; color: #0f172a; }
        .c-card-head h2 { margin: 0; font-size: 15px; font-weight: 800; color: #0f172a !important; }
        .c-inp { padding: 7px 11px; border: 1px solid #CBD5E1 !important; border-radius: 9px; font-size: 12.5px; color: #0F172A; background: #fff !important; box-sizing: border-box; box-shadow: none !important; outline: none !important; width: 100%; }
        .c-inp:focus { border-color: #0A54A9 !important; }
        .c-toolbar { display: flex; flex-wrap: wrap; align-items: center; gap: 8px; }
        .c-toolbar .c-inp { width: auto !important; min-width: 150px; }

        .c-table-wrap { overflow-x: auto; }
        .c-table { width: 100%; border-collapse: collapse; font-size: 12.5px; }
        .c-table thead th, .c-table th { text-align: left; padding: 10px 12px; font-size: 10.5px; text-transform: uppercase; letter-spacing: .04em; color: #ffffff !important; background: #0f4c81; border-bottom: 1px solid #0f4c81; white-space: nowrap; }
        .c-table td { padding: 10px 12px; border-bottom: 1px solid #F1F5F9; vertical-align: top; }
        .c-table tr:hover td { background: #F8FAFC; }

        .c-pill { display: inline-flex; align-items: center; gap: 4px; padding: 3px 9px; border-radius: 9999px; font-size: 10.5px; font-weight: 800; white-space: nowrap; }
        .c-pill--blue { background: #EFF6FF; color: #0A54A9; border: 1px solid #BFDBFE; }
        .c-pill--amber { background: #FFFBEB; color: #B45309; border: 1px solid #FDE68A; }
        .c-pill--red { background: #FEF2F2; color: #DC2626; border: 1px solid #FECACA; }
        .c-pill--green { background: #ECFDF5; color: #047857; border: 1px solid #A7F3D0; }
        .c-pill--gray { background: #F1F5F9; color: #475569; border: 1px solid #CBD5E1; }

        .c-drw-bg { position: fixed; inset: 0; background: rgba(15,23,42,.5); backdrop-filter: blur(2px); z-index: 99999; opacity: 0; pointer-events: none; transition: opacity .22s ease; }
        .c-drw-bg.open { opacity: 1; pointer-events: auto; }
        .c-drw { position: absolute; top: 0; right: 0; height: 100%; width: 540px; max-width: 100%; background: #fff; box-shadow: -12px 0 40px rgba(15,23,42,.26); transform: translateX(100%); transition: transform .25s ease; display: flex; flex-direction: column; }
        .c-drw-bg.open .c-drw { transform: translateX(0); }
        .c-drw-head, .modal-header { padding: 16px 20px; background: #0f4c81; color: #ffffff !important; display: flex; justify-content: space-between; align-items: center; }
        .c-drw .c-drw-head h1, .c-drw .c-drw-head h2, .c-drw .c-drw-head h3, .c-drw-head h3, .c-drw-head span, .modal-header h1, .modal-header h2, .modal-header h3 { margin: 0; font-size: 16px; font-weight: 800; color: #ffffff !important; }
        .c-drw-body { flex: 1; overflow-y: auto; padding: 18px 20px; display: flex; flex-direction: column; gap: 11px; }
        .c-drw .c-inp, .c-drw input.c-inp, .c-drw select.c-inp, .c-drw textarea.c-inp { width: 100% !important; max-width: 100% !important; box-sizing: border-box !important; display: block; background-image: none !important; box-shadow: none !important; }
        html[data-legal-palette]:is(html, #_crm_d1_#_crm_d2_#_crm_d3_) .app-content .c-drw select.c-inp { background: var(--legal-wash) !important; background-image: none !important; border: 1px solid var(--legal-border) !important; color: var(--legal-ink) !important; box-shadow: none !important; }
        .app-content .c-toolbar select.c-inp,
        .app-content .c-toolbar select.c-inp:hover,
        .app-content .c-toolbar select.c-inp:focus { border-radius: 9999px !important; background-image: none !important; box-shadow: none !important; }
        html[data-legal-palette]:is(html, #_crm_d1_#_crm_d2_#_crm_d3_) .app-content .c-toolbar select.c-inp,
        html[data-legal-palette]:is(html, #_crm_d1_#_crm_d2_#_crm_d3_) .app-content .c-toolbar select.c-inp:hover,
        html[data-legal-palette]:is(html, #_crm_d1_#_crm_d2_#_crm_d3_) .app-content .c-toolbar select.c-inp:focus { background: var(--legal-wash) !important; background-image: none !important; border: 1px solid var(--legal-border) !important; color: var(--legal-ink) !important; box-shadow: none !important; border-radius: 9999px !important; }
        .c-inp--readonly { background: #F1F5F9 !important; color: #64748B !important; font-weight: 700; pointer-events: none; user-select: none; }
        .c-grid2 > div { min-width: 0; }
        .c-drw-foot { padding: 13px 20px; border-top: 1px solid #E2E8F0; display: flex; justify-content: flex-end; gap: 8px; }
        .c-lbl { display: block; font-size: 11.5px; font-weight: 700; color: #334155; margin-bottom: 4px; }
        .c-grid2 { display: grid; grid-template-columns: 1fr 1fr; gap: 10px; }
        .c-act-item { border: 1px solid #E2E8F0; border-radius: 10px; padding: 10px 12px; background: #F8FAFC; }
        .swal2-container { z-index: 999999 !important; }
    </style>
</asp:Content>

<asp:Content ID="Content2" ContentPlaceHolderID="MainContent" runat="server">
    <div class="c-wrap">
        <div class="c-head">
            <div>
                <h1>Cumplimiento: Matriz por País y Trámites Públicos</h1>
                <p>Control de obligaciones validadas por profesional local y seguimiento de trámites ante entidades públicas</p>
            </div>
            <div style="display:flex;gap:8px;flex-wrap:wrap;">
                <a href="DashboardLegal.aspx" class="c-btn-sec">← Área Legal</a>
                <button type="button" class="c-btn-sec" onclick="abrirModalTramite(0)">+ Nuevo Trámite Público</button>
                <button type="button" class="c-btn-hero" onclick="abrirModalObligacion(0)">+ Nueva Obligación</button>
            </div>
        </div>

        <div class="c-kpis">
            <div class="c-kpi" onclick="irFiltroSinValidar()">
                <div class="c-kpi-lbl">Sin Validar (No Existentes)</div>
                <div class="c-kpi-num" id="kpiSinValidar" style="color:#B45309;">0</div>
                <div class="c-kpi-sub">Requieren validación de profesional local</div>
            </div>
            <div class="c-kpi" onclick="cambiarTab('matriz')">
                <div class="c-kpi-lbl">Obligaciones Validadas</div>
                <div class="c-kpi-num" id="kpiValidadas" style="color:#047857;">0</div>
                <div class="c-kpi-sub" id="kpiPorVencerSub">0 por vencer / vencidas</div>
            </div>
            <div class="c-kpi" onclick="cambiarTab('avisos')">
                <div class="c-kpi-lbl">Avisos Escalonados</div>
                <div class="c-kpi-num" id="kpiAvisos" style="color:#0A54A9;">0</div>
                <div class="c-kpi-sub">Pendientes para pedir evidencia</div>
            </div>
            <div class="c-kpi" onclick="cambiarTab('tramites')">
                <div class="c-kpi-lbl">Trámites Públicos Activos</div>
                <div class="c-kpi-num" id="kpiTramites">0</div>
                <div class="c-kpi-sub" id="kpiTramitesAlerta" style="color:#DC2626;">0 con &gt;15 días sin actuación</div>
            </div>
        </div>

        <div class="c-tabs">
            <div class="c-tab active" data-tab="matriz" onclick="cambiarTab('matriz')">Matriz de Obligaciones por País</div>
            <div class="c-tab" data-tab="avisos" onclick="cambiarTab('avisos')">Avisos Escalonados</div>
            <div class="c-tab" data-tab="tramites" onclick="cambiarTab('tramites')">Trámites ante Entidades Públicas</div>
        </div>

        <!-- TAB 1: MATRIZ -->
        <div id="tab-matriz" class="c-card">
            <div class="c-card-head">
                <h2>Matriz de Obligaciones por País</h2>
                <div class="c-toolbar">
                    <select id="fOblPais" class="c-inp" onchange="cargarObligaciones()"><option value="">Todos los países</option></select>
                    <select id="fOblMateria" class="c-inp" onchange="cargarObligaciones()">
                        <option value="">Todas las materias</option>
                        <option value="SOCIETARIA">Societaria</option>
                        <option value="TRIBUTARIA">Tributaria</option>
                        <option value="LABORAL">Laboral</option>
                        <option value="REGULATORIA">Regulatoria</option>
                    </select>
                    <select id="fOblVal" class="c-inp" onchange="cargarObligaciones()">
                        <option value="">Todas (Validadas y Borrador)</option>
                        <option value="1">Solo validadas (Existentes)</option>
                        <option value="0">Solo pendientes de validación</option>
                    </select>
                    <input id="fOblQ" class="c-inp" placeholder="Buscar norma, autoridad..." onkeyup="if(event.key==='Enter')cargarObligaciones()" />
                    <button type="button" class="c-btn-sec" onclick="cargarObligaciones()">Filtrar</button>
                </div>
            </div>
            <div class="c-table-wrap">
                <table class="c-table">
                    <thead>
                        <tr>
                            <th>País / Materia</th>
                            <th>Obligación y Fundamento Normativo</th>
                            <th>Autoridad / Periodicidad</th>
                            <th>Fecha Vencimiento</th>
                            <th>Profesional Local</th>
                            <th>Validación Local</th>
                            <th>Evidencia / Estado</th>
                            <th>Acciones</th>
                        </tr>
                    </thead>
                    <tbody id="tbObligaciones"></tbody>
                </table>
            </div>
        </div>

        <!-- TAB 2: AVISOS -->
        <div id="tab-avisos" class="c-card" style="display:none;">
            <div class="c-card-head">
                <h2>Avisos Escalonados antes de Vencimiento</h2>
                <button type="button" class="c-btn-sec" onclick="cargarAvisos()">Actualizar</button>
            </div>
            <div class="c-table-wrap">
                <table class="c-table">
                    <thead>
                        <tr>
                            <th>Fecha Programada</th>
                            <th>Anticipación</th>
                            <th>País / Materia</th>
                            <th>Obligación / Vencimiento</th>
                            <th>Profesional Local</th>
                            <th>Destinatario Interno</th>
                            <th>Estado Aviso</th>
                            <th>Acciones</th>
                        </tr>
                    </thead>
                    <tbody id="tbAvisos"></tbody>
                </table>
            </div>
        </div>

        <!-- TAB 3: TRÁMITES PÚBLICOS -->
        <div id="tab-tramites" class="c-card" style="display:none;">
            <div class="c-card-head">
                <h2>Trámites ante Entidades Públicas</h2>
                <div class="c-toolbar">
                    <select id="fTrEntidad" class="c-inp" onchange="cargarTramites()">
                        <option value="">Todas las entidades</option>
                        <option value="SUPERCIAS">Superintendencia de Compañías</option>
                        <option value="SRI">SRI</option>
                        <option value="SENADI">SENADI</option>
                        <option value="REGISTRO_MERCANTIL">Registro Mercantil</option>
                        <option value="NOTARIA">Notarías</option>
                        <option value="REGISTRO_PROPIEDAD">Registros de la Propiedad</option>
                        <option value="REGULATORIA_EXTRANJERA">Entidades regulatorias extranjeras</option>
                    </select>
                    <select id="fTrEstado" class="c-inp" onchange="cargarTramites()">
                        <option value="">Todos los estados</option>
                        <option value="INGRESADO">Ingresado</option>
                        <option value="EN_TRAMITE">En trámite</option>
                        <option value="OBSERVADO">Observado</option>
                        <option value="SUBSANACION">Subsanación</option>
                        <option value="RESUELTO">Resuelto</option>
                        <option value="ARCHIVADO">Archivado</option>
                    </select>
                    <input id="fTrQ" class="c-inp" placeholder="Código TRM, nro ingreso, asunto..." onkeyup="if(event.key==='Enter')cargarTramites()" />
                    <button type="button" class="c-btn-sec" onclick="cargarTramites()">Filtrar</button>
                </div>
            </div>
            <div class="c-table-wrap">
                <table class="c-table">
                    <thead>
                        <tr>
                            <th>Código / Ingreso Entidad</th>
                            <th>Entidad / País</th>
                            <th>Asunto / Sociedad</th>
                            <th>Estado</th>
                            <th>Última Actuación</th>
                            <th>Tiempo Sin Actuación</th>
                            <th>Documentos / Siguiente Gestión</th>
                            <th>Acciones</th>
                        </tr>
                    </thead>
                    <tbody id="tbTramites"></tbody>
                </table>
            </div>
        </div>
    </div>

    <input type="file" id="inpEvidenciaFile" accept=".pdf,.doc,.docx,.xls,.xlsx,.jpg,.png" style="display:none;" onchange="subirEvidenciaSeleccionada()" />

    <!-- DRAWER OBLIGACIÓN -->
    <div id="drwObligacion" class="c-drw-bg">
        <div class="c-drw">
            <div class="c-drw-head">
                <h3 id="ttlDrwObl">Nueva Obligación por País</h3>
                <span style="cursor:pointer;font-size:18px;" onclick="cerrarDrw('drwObligacion')">✕</span>
            </div>
            <div class="c-drw-body">
                <input type="hidden" id="oblId" value="0" />
                <div class="c-grid2">
                    <div><label class="c-lbl">País *</label><select id="oblPais" class="c-inp"></select></div>
                    <div>
                        <label class="c-lbl">Materia *</label>
                        <select id="oblMateria" class="c-inp" onchange="toggleOtraMateria()">
                            <option value="SOCIETARIA">Societaria</option>
                            <option value="TRIBUTARIA">Tributaria</option>
                            <option value="LABORAL">Laboral</option>
                            <option value="REGULATORIA">Regulatoria</option>
                            <option value="OTRA">Otra</option>
                        </select>
                    </div>
                </div>
                <div id="grpOtraMateria" style="display:none;">
                    <label class="c-lbl">Especifique la materia *</label>
                    <input id="oblMateriaOtra" class="c-inp" autocomplete="off" placeholder="Ej. Ambiental, Propiedad Intelectual, Aduanera" />
                </div>
                <div><label class="c-lbl">Obligación *</label><input id="oblTitulo" class="c-inp" placeholder="Ej. Presentación de estados financieros anuales" /></div>
                <div><label class="c-lbl">Fundamento Normativo *</label><textarea id="oblFundamento" class="c-inp" rows="2" placeholder="Ley, reglamento, resolución o artículo aplicable"></textarea></div>
                <div class="c-grid2">
                    <div><label class="c-lbl">Autoridad *</label><input id="oblAutoridad" class="c-inp" placeholder="Ej. SuperCías / SRI / Ministerio" /></div>
                    <div>
                        <label class="c-lbl">Periodicidad *</label>
                        <select id="oblPeriodicidad" class="c-inp">
                            <option value="ANUAL">Anual</option>
                            <option value="MENSUAL">Mensual</option>
                            <option value="BIMESTRAL">Bimestral</option>
                            <option value="TRIMESTRAL">Trimestral</option>
                            <option value="SEMESTRAL">Semestral</option>
                            <option value="UNICA">Única</option>
                            <option value="EVENTUAL">Eventual</option>
                        </select>
                    </div>
                </div>
                <div class="c-grid2">
                    <div><label class="c-lbl">Fecha de Vencimiento</label><input id="oblFecha" type="date" class="c-inp" /></div>
                    <div><label class="c-lbl">Profesional Local Responsable *</label><input id="oblProf" class="c-inp" list="dlCorresponsales" placeholder="Nombre del profesional local" /></div>
                </div>
                <datalist id="dlCorresponsales"></datalist>
                <div><label class="c-lbl">Observaciones</label><textarea id="oblObs" class="c-inp" rows="2"></textarea></div>
                <div class="c-pill c-pill--amber" style="white-space:normal;border-radius:10px;padding:8px 10px;">
                    Nota: Toda obligación nueva se guarda como "Pendiente de validación" y no se da por existente hasta registrar quién la validó y cuándo.
                </div>
            </div>
            <div class="c-drw-foot">
                <button type="button" class="c-btn-sec" onclick="cerrarDrw('drwObligacion')">Cancelar</button>
                <button type="button" class="c-btn-hero" onclick="guardarObligacion()">Guardar</button>
            </div>
        </div>
    </div>

    <!-- DRAWER VALIDACIÓN LOCAL -->
    <div id="drwValidar" class="c-drw-bg">
        <div class="c-drw">
            <div class="c-drw-head">
                <h3>Validar Obligación (Profesional Local)</h3>
                <span style="cursor:pointer;font-size:18px;" onclick="cerrarDrw('drwValidar')">✕</span>
            </div>
            <div class="c-drw-body">
                <input type="hidden" id="valOblId" value="0" />
                <div id="valResumen" style="font-size:12.5px;color:#334155;background:#F8FAFC;padding:10px;border-radius:10px;border:1px solid #E2E8F0;"></div>
                <div><label class="c-lbl">Profesional local que valida *</label><input id="valPor" class="c-inp" list="dlCorresponsales" /></div>
                <div class="c-grid2">
                    <div><label class="c-lbl">Fecha de validación</label><input id="valFecha" type="datetime-local" class="c-inp" /></div>
                    <div><label class="c-lbl">Avisos escalonados (días antes)</label><input id="valDiasAvisos" class="c-inp" value="30,15,7,1" /></div>
                </div>
                <div><label class="c-lbl">Destinatario interno de avisos</label><select id="valDest" class="c-inp"><option value="">Seleccionar responsable...</option></select></div>
                <div><label class="c-lbl">Observación de validación</label><textarea id="valObs" class="c-inp" rows="2"></textarea></div>
            </div>
            <div class="c-drw-foot">
                <button type="button" class="c-btn-sec" onclick="cerrarDrw('drwValidar')">Cancelar</button>
                <button type="button" class="c-btn-hero" onclick="confirmarValidacion()">Confirmar Validación</button>
            </div>
        </div>
    </div>

    <!-- DRAWER TRÁMITE PÚBLICO -->
    <div id="drwTramite" class="c-drw-bg">
        <div class="c-drw">
            <div class="c-drw-head">
                <h3 id="ttlDrwTr">Nuevo Trámite ante Entidad Pública</h3>
                <span style="cursor:pointer;font-size:18px;" onclick="cerrarDrw('drwTramite')">✕</span>
            </div>
            <div class="c-drw-body">
                <input type="hidden" id="trId" value="0" />
                <div class="c-grid2">
                    <div><label class="c-lbl">Código Interno</label><input id="trCodigo" tabindex="-1" class="c-inp c-inp--readonly" readonly="readonly" /></div>
                    <div><label class="c-lbl">Nro. Ingreso Entidad (Opcional)</label><input id="trNum" class="c-inp" placeholder="Radicado oficial de la entidad" /></div>
                </div>
                <div><label class="c-lbl">Fecha de Presentación *</label><input id="trFPres" type="date" class="c-inp" /></div>
                <div class="c-grid2">
                    <div>
                        <label class="c-lbl">Entidad Pública *</label>
                        <input id="trEntidad" class="c-inp" placeholder="Ej. Superintendencia de Compañías, SRI, Municipio..." />
                    </div>
                    <div><label class="c-lbl">Detalle de Entidad (Notaría / País / Otro)</label><input id="trEntDet" class="c-inp" placeholder="Ej. Notaría 14 Quito" /></div>
                </div>
                <div class="c-grid2">
                    <div><label class="c-lbl">País</label><input id="trPais" class="c-inp" value="Ecuador" /></div>
                    <div><label class="c-lbl">Sociedad / Cliente</label><input id="trSoc" class="c-inp" /></div>
                </div>
                <div><label class="c-lbl">Asunto del Trámite *</label><input id="trAsunto" class="c-inp" placeholder="Ej. Inscripción de nombramiento / Registro de marca" /></div>
                <div class="c-grid2">
                    <div>
                        <label class="c-lbl">Estado *</label>
                        <select id="trEstado" class="c-inp">
                            <option value="INGRESADO">Ingresado</option>
                            <option value="EN_TRAMITE">En trámite</option>
                            <option value="OBSERVADO">Observado</option>
                            <option value="SUBSANACION">Subsanación</option>
                            <option value="RESUELTO">Resuelto</option>
                            <option value="ARCHIVADO">Archivado</option>
                        </select>
                    </div>
                    <div><label class="c-lbl">Fecha Última Actuación *</label><input id="trFUlt" type="date" class="c-inp" /></div>
                </div>
                <div><label class="c-lbl">Última Actuación *</label><textarea id="trUltAct" class="c-inp" rows="2"></textarea></div>
                <div><label class="c-lbl">Documentos Presentados</label><textarea id="trDocs" class="c-inp" rows="2" placeholder="Lista de documentos ingresados"></textarea></div>
                <div class="c-grid2">
                    <div><label class="c-lbl">Siguiente Gestión *</label><input id="trSig" class="c-inp" /></div>
                    <div><label class="c-lbl">Fecha Siguiente Gestión</label><input id="trFSig" type="date" class="c-inp" /></div>
                </div>
                <div><label class="c-lbl">Responsable Interno</label><select id="trResp" class="c-inp"><option value="">Seleccionar responsable...</option></select></div>
            </div>
            <div class="c-drw-foot">
                <button type="button" class="c-btn-sec" onclick="cerrarDrw('drwTramite')">Cancelar</button>
                <button type="button" class="c-btn-hero" onclick="guardarTramite()">Guardar Trámite</button>
            </div>
        </div>
    </div>

    <!-- DRAWER ACTUACIONES -->
    <div id="drwActuaciones" class="c-drw-bg">
        <div class="c-drw">
            <div class="c-drw-head">
                <h3>Bitácora y Nueva Actuación</h3>
                <span style="cursor:pointer;font-size:18px;" onclick="cerrarDrw('drwActuaciones')">✕</span>
            </div>
            <div class="c-drw-body">
                <input type="hidden" id="actTrId" value="0" />
                <div style="background:#F8FAFC;border:1px solid #E2E8F0;border-radius:12px;padding:12px;display:flex;flex-direction:column;gap:8px;">
                    <strong style="font-size:12.5px;color:#0F315F;">Registrar nueva actuación</strong>
                    <div class="c-grid2">
                        <div><label class="c-lbl">Fecha *</label><input id="actFecha" type="date" class="c-inp" /></div>
                        <div>
                            <label class="c-lbl">Nuevo Estado</label>
                            <select id="actEstado" class="c-inp">
                                <option value="EN_TRAMITE">En trámite</option>
                                <option value="OBSERVADO">Observado</option>
                                <option value="SUBSANACION">Subsanación</option>
                                <option value="RESUELTO">Resuelto</option>
                                <option value="ARCHIVADO">Archivado</option>
                            </select>
                        </div>
                    </div>
                    <div><label class="c-lbl">Descripción de la Actuación *</label><textarea id="actDesc" class="c-inp" rows="2"></textarea></div>
                    <div><label class="c-lbl">Documentos Presentados</label><input id="actDocs" class="c-inp" /></div>
                    <div class="c-grid2">
                        <div><label class="c-lbl">Siguiente Gestión</label><input id="actSig" class="c-inp" /></div>
                        <div><label class="c-lbl">Fecha Siguiente Gestión</label><input id="actFSig" type="date" class="c-inp" /></div>
                    </div>
                    <div><label class="c-lbl">Adjunto (opcional)</label><input id="actArchivo" type="file" class="c-inp" /></div>
                    <div style="text-align:right;">
                        <button type="button" class="c-btn-hero" onclick="guardarActuacion()">Agregar Actuación</button>
                    </div>
                </div>
                <strong style="font-size:12.5px;color:#0F315F;margin-top:4px;">Historial de Actuaciones</strong>
                <div id="lstActuaciones" style="display:flex;flex-direction:column;gap:8px;"></div>
            </div>
        </div>
    </div>

    <script src="https://cdn.jsdelivr.net/npm/sweetalert2@11"></script>
    <script>
        var _obligaciones = [];
        var _tramites = [];
        var _siguienteCodigoTramite = '';
        var _evidenciaOblId = 0;

        function esc(s) {
            return String(s || '').replace(/&/g, '&amp;').replace(/</g, '&lt;').replace(/>/g, '&gt;').replace(/"/g, '&quot;');
        }

        function api(url, opts) {
            return fetch(url, opts).then(function (r) { return r.json(); });
        }

        function alertaSwal(icono, titulo, texto) {
            if (typeof Swal !== 'undefined' && Swal.fire) {
                Swal.fire({
                    icon: icono || 'warning',
                    title: titulo || 'Atención',
                    text: texto || '',
                    showConfirmButton: false,
                    allowOutsideClick: true,
                    allowEscapeKey: true
                });
            }
        }

        function cambiarTab(tab) {
            document.querySelectorAll('.c-tab').forEach(function (el) {
                el.classList.toggle('active', el.getAttribute('data-tab') === tab);
            });
            document.getElementById('tab-matriz').style.display = tab === 'matriz' ? '' : 'none';
            document.getElementById('tab-avisos').style.display = tab === 'avisos' ? '' : 'none';
            document.getElementById('tab-tramites').style.display = tab === 'tramites' ? '' : 'none';
            if (tab === 'avisos') cargarAvisos();
        }

        function irFiltroSinValidar() {
            cambiarTab('matriz');
            document.getElementById('fOblVal').value = '0';
            cargarObligaciones();
        }

        function abrirDrw(id) { document.getElementById(id).classList.add('open'); }
        function cerrarDrw(id) { document.getElementById(id).classList.remove('open'); }

        function cargarObligaciones() {
            var qs = 'CumplimientoOperacion.ashx?accion=listarObligaciones'
                + '&pais=' + encodeURIComponent(document.getElementById('fOblPais').value)
                + '&materia=' + encodeURIComponent(document.getElementById('fOblMateria').value)
                + '&soloValidadas=' + encodeURIComponent(document.getElementById('fOblVal').value)
                + '&q=' + encodeURIComponent(document.getElementById('fOblQ').value);

            api(qs).then(function (res) {
                if (!res.ok) return;
                _obligaciones = res.obligaciones || [];
                poblarCatalogos(res.paises || [], res.corresponsales || [], res.materias || [], res.responsables || []);
                renderObligaciones();
                actualizarKpisObligaciones();
            });
        }

        function poblarCatalogos(paises, corresponsales, materias, responsables) {
            if (responsables && responsables.length > 0) {
                ['valDest', 'trResp'].forEach(function (selId) {
                    var selR = document.getElementById(selId);
                    if (selR && selR.options.length <= 1) {
                        responsables.forEach(function (n) { selR.add(new Option(n, n)); });
                    }
                });
            }
            var selF = document.getElementById('fOblPais');
            var selM = document.getElementById('oblPais');
            if (selF.options.length <= 1 && paises.length > 0) {
                paises.forEach(function (p) {
                    selF.add(new Option(p, p));
                    selM.add(new Option(p, p));
                });
            }
            if (materias && materias.length > 0) {
                var selMat = document.getElementById('fOblMateria');
                var actual = selMat.value;
                selMat.innerHTML = '<option value="">Todas las materias</option>';
                materias.forEach(function (m) {
                    var txt = m.charAt(0).toUpperCase() + m.slice(1).toLowerCase();
                    selMat.add(new Option(txt, m));
                });
                selMat.value = actual;
            }
            var dl = document.getElementById('dlCorresponsales');
            if (dl.children.length === 0 && corresponsales.length > 0) {
                corresponsales.forEach(function (c) {
                    var opt = document.createElement('option');
                    opt.value = c.nombre + (c.firma ? ' (' + c.firma + ')' : '');
                    dl.appendChild(opt);
                });
            }
        }

        function actualizarKpisObligaciones() {
            var sinVal = 0, validadas = 0, porVencer = 0;
            _obligaciones.forEach(function (o) {
                if (!o.validada) sinVal++;
                else {
                    validadas++;
                    if (o.estado === 'POR_VENCER' || o.estado === 'VENCIDA' || (o.diasParaVencer !== null && o.diasParaVencer <= 15 && o.estado !== 'CUMPLIDA')) porVencer++;
                }
            });
            document.getElementById('kpiSinValidar').textContent = sinVal;
            document.getElementById('kpiValidadas').textContent = validadas;
            document.getElementById('kpiPorVencerSub').textContent = porVencer + ' por vencer / vencidas';
        }

        function pillEstadoObl(o) {
            if (!o.validada) return '<span class="c-pill c-pill--gray">No existente (Sin validar)</span>';
            if (o.estado === 'CUMPLIDA') return '<span class="c-pill c-pill--green">Cumplida</span>';
            if (o.estado === 'VENCIDA' || (o.diasParaVencer !== null && o.diasParaVencer < 0)) return '<span class="c-pill c-pill--red">Vencida</span>';
            if (o.estado === 'POR_VENCER' || (o.diasParaVencer !== null && o.diasParaVencer <= 15)) return '<span class="c-pill c-pill--amber">Por vencer</span>';
            return '<span class="c-pill c-pill--blue">' + esc(o.estado) + '</span>';
        }

        function renderObligaciones() {
            var tb = document.getElementById('tbObligaciones');
            if (_obligaciones.length === 0) {
                tb.innerHTML = '<tr><td colspan="8" style="text-align:center;color:#64748B;padding:24px;">No hay obligaciones registradas con los filtros actuales.</td></tr>';
                return;
            }
            tb.innerHTML = _obligaciones.map(function (o) {
                var valHtml = o.validada
                    ? '<span class="c-pill c-pill--green">Validada</span><div style="font-size:11px;color:#475569;margin-top:3px;">Por: <strong>' + esc(o.validadoPor) + '</strong><br/>' + esc(o.fechaValidacion) + '</div>'
                    : '<span class="c-pill c-pill--amber">Pendiente validación</span><div style="font-size:11px;color:#B45309;margin-top:3px;">No existe hasta validar</div>';

                var evHtml = o.evidenciaNombre
                    ? '<a class="c-btn-sec" href="CumplimientoOperacion.ashx?accion=descargarEvidencia&obligacionId=' + o.obligacionId + '">📎 ' + esc(o.evidenciaNombre) + '</a>'
                    : '<span style="font-size:11px;color:#94A3B8;">Sin evidencia</span>';

                var diasTxt = o.fechaVencimiento
                    ? '<strong>' + esc(o.fechaVencimiento) + '</strong>' + (o.diasParaVencer !== null ? '<div style="font-size:11px;color:#64748B;">(' + o.diasParaVencer + ' días)</div>' : '')
                    : '<span style="color:#94A3B8;">Sin fecha</span>';

                return '<tr>'
                    + '<td><strong>' + esc(o.pais) + '</strong><div><span class="c-pill c-pill--blue">' + esc(o.materia) + '</span></div></td>'
                    + '<td><strong>' + esc(o.tituloObligacion) + '</strong><div style="font-size:11.5px;color:#475569;margin-top:2px;">' + esc(o.fundamentoNormativo) + '</div></td>'
                    + '<td>' + esc(o.autoridad) + '<div style="font-size:11px;color:#64748B;">' + esc(o.periodicidad) + '</div></td>'
                    + '<td>' + diasTxt + '</td>'
                    + '<td>' + esc(o.profesionalLocal) + '</td>'
                    + '<td>' + valHtml + '</td>'
                    + '<td>' + pillEstadoObl(o) + '<div style="margin-top:5px;">' + evHtml + '</div></td>'
                    + '<td style="white-space:nowrap;">'
                    + '<button type="button" class="c-btn-sec" onclick="abrirModalObligacion(' + o.obligacionId + ')">Editar</button> '
                    + (!o.validada ? '<button type="button" class="c-btn-sec c-btn-ok" onclick="abrirValidar(' + o.obligacionId + ')">Validar</button> ' : '')
                    + (o.validada ? '<button type="button" class="c-btn-sec" onclick="pedirEvidencia(' + o.obligacionId + ')">Subir evidencia</button>' : '')
                    + '</td></tr>';
            }).join('');
        }

        function toggleOtraMateria() {
            var esOtra = document.getElementById('oblMateria').value === 'OTRA';
            document.getElementById('grpOtraMateria').style.display = esOtra ? '' : 'none';
            if (!esOtra) document.getElementById('oblMateriaOtra').value = '';
        }

        function abrirModalObligacion(id) {
            var o = _obligaciones.find(function (x) { return x.obligacionId === id; });
            document.getElementById('oblId').value = o ? o.obligacionId : 0;
            document.getElementById('ttlDrwObl').textContent = o ? 'Editar Obligación' : 'Nueva Obligación por País';
            var principales = ['SOCIETARIA', 'TRIBUTARIA', 'LABORAL', 'REGULATORIA'];
            if (o) {
                document.getElementById('oblPais').value = o.pais;
                var matUp = (o.materia || '').toUpperCase();
                if (principales.indexOf(matUp) >= 0) {
                    document.getElementById('oblMateria').value = matUp;
                    document.getElementById('oblMateriaOtra').value = '';
                } else {
                    document.getElementById('oblMateria').value = 'OTRA';
                    document.getElementById('oblMateriaOtra').value = o.materia || '';
                }
                document.getElementById('oblTitulo').value = o.tituloObligacion;
                document.getElementById('oblFundamento').value = o.fundamentoNormativo;
                document.getElementById('oblAutoridad').value = o.autoridad;
                document.getElementById('oblPeriodicidad').value = o.periodicidad;
                document.getElementById('oblFecha').value = o.fechaVencimiento || '';
                document.getElementById('oblProf').value = o.profesionalLocal;
                document.getElementById('oblObs').value = o.observaciones || '';
            } else {
                document.getElementById('oblMateria').value = 'SOCIETARIA';
                document.getElementById('oblMateriaOtra').value = '';
                document.getElementById('oblTitulo').value = '';
                document.getElementById('oblFundamento').value = '';
                document.getElementById('oblAutoridad').value = '';
                document.getElementById('oblFecha').value = '';
                document.getElementById('oblProf').value = '';
                document.getElementById('oblObs').value = '';
            }
            toggleOtraMateria();
            abrirDrw('drwObligacion');
        }

        function validarTextoEmpresarial(valor, campo, minLen, minPalabras, soloLetras, permitirPunto) {
            var v = String(valor || '').trim();
            if (v.length < minLen) return campo + ' debe tener al menos ' + minLen + ' caracteres.';
            if (minPalabras > 1) {
                var pals = v.match(/[a-zA-ZáéíóúüñÁÉÍÓÚÜÑ0-9]{2,}/g) || [];
                if (pals.length < minPalabras) return campo + ' debe contener al menos ' + minPalabras + ' palabras.';
            }
            if (!/[aeiouáéíóúüAEIOUÁÉÍÓÚÜ]/.test(v)) return campo + ' debe contener texto legible (con vocales).';
            if (/(.)\1{3,}/.test(v) || /(asdf|qwer|zxcv|1234|abcd)/i.test(v)) return campo + ' contiene repeticiones o secuencias no válidas.';
            if (soloLetras) {
                var pat = permitirPunto ? /^[a-zA-ZáéíóúüñÁÉÍÓÚÜÑ\s.]+$/ : /^[a-zA-ZáéíóúüñÁÉÍÓÚÜÑ\s]+$/;
                if (!pat.test(v)) return campo + ' no debe contener números ni símbolos.';
            }
            return null;
        }

        function validarFundamentoNormativo(valor) {
            var v = String(valor || '').trim();
            if (!(/\b(art|artículo|articulo|ley|resolución|resolucion|reglamento|decreto|código|codigo|norma|acuerdo|instructivo|circular|ordenanza|disposición|disposicion|constitución|constitucion|nro|num)\b|\d+/i.test(v))) {
                return 'Fundamento Normativo debe incluir una referencia normativa válida (ej. Art., Ley, Resolución, Reglamento, Decreto, Código, Norma o numeración).';
            }
            return null;
        }

        function guardarObligacion() {
            var matSel = document.getElementById('oblMateria').value;
            var matFinal = matSel === 'OTRA' ? document.getElementById('oblMateriaOtra').value.trim() : matSel;
            var titulo = document.getElementById('oblTitulo').value.trim();
            var fundamento = document.getElementById('oblFundamento').value.trim();
            var autoridad = document.getElementById('oblAutoridad').value.trim();
            var prof = document.getElementById('oblProf').value.trim();

            var err = null;
            if (matSel === 'OTRA') err = validarTextoEmpresarial(matFinal, 'Materia personalizada', 4, 1, true, false);
            err = err
                || validarTextoEmpresarial(titulo, 'Obligación', 10, 2, false, false)
                || validarTextoEmpresarial(fundamento, 'Fundamento Normativo', 10, 2, false, false)
                || validarFundamentoNormativo(fundamento)
                || validarTextoEmpresarial(autoridad, 'Autoridad', 4, 1, false, false)
                || validarTextoEmpresarial(prof, 'Profesional Local', 4, 1, true, true);
            if (err) {
                alertaSwal('warning', 'Validación', err);
                return;
            }

            var idActual = parseInt(document.getElementById('oblId').value, 10) || 0;
            var paisActual = document.getElementById('oblPais').value.trim().toLowerCase();
            var fechaActual = document.getElementById('oblFecha').value || '';
            var duplicada = _obligaciones.some(function (x) {
                return x.obligacionId !== idActual
                    && (x.pais || '').trim().toLowerCase() === paisActual
                    && (x.tituloObligacion || '').trim().toLowerCase() === titulo.toLowerCase()
                    && (x.fechaVencimiento || '') === fechaActual;
            });
            if (duplicada) {
                alertaSwal('warning', 'Obligación duplicada', 'Ya existe una obligación registrada con el mismo país, título y fecha de vencimiento.');
                return;
            }

            var payload = {
                obligacionId: parseInt(document.getElementById('oblId').value, 10) || 0,
                pais: document.getElementById('oblPais').value.trim(),
                materia: matFinal,
                tituloObligacion: titulo,
                fundamentoNormativo: fundamento,
                autoridad: autoridad,
                periodicidad: document.getElementById('oblPeriodicidad').value,
                fechaVencimiento: document.getElementById('oblFecha').value,
                profesionalLocal: prof,
                observaciones: document.getElementById('oblObs').value.trim()
            };
            api('CumplimientoOperacion.ashx?accion=guardarObligacion', {
                method: 'POST',
                headers: { 'Content-Type': 'application/json' },
                body: JSON.stringify(payload)
            }).then(function (res) {
                if (!res.ok) { alertaSwal('warning', 'Revisa los datos', res.mensaje || 'Error al guardar'); return; }
                cerrarDrw('drwObligacion');
                cargarObligaciones();
                alertaSwal('success', 'Guardado', 'Obligación guardada correctamente.');
            });
        }

        function abrirValidar(id) {
            var o = _obligaciones.find(function (x) { return x.obligacionId === id; });
            if (!o) return;
            document.getElementById('valOblId').value = id;
            document.getElementById('valResumen').innerHTML = '<strong>' + esc(o.pais) + ' · ' + esc(o.materia) + '</strong><br/>' + esc(o.tituloObligacion) + '<br/>Vencimiento: ' + (o.fechaVencimiento || 'Sin fecha');
            document.getElementById('valPor').value = o.profesionalLocal || '';
            document.getElementById('valObs').value = '';
            abrirDrw('drwValidar');
        }

        function confirmarValidacion() {
            var payload = {
                obligacionId: parseInt(document.getElementById('valOblId').value, 10),
                validadoPor: document.getElementById('valPor').value,
                fechaValidacion: document.getElementById('valFecha').value,
                diasAvisos: document.getElementById('valDiasAvisos').value,
                destinatarioAvisos: document.getElementById('valDest').value,
                observacionValidacion: document.getElementById('valObs').value
            };
            api('CumplimientoOperacion.ashx?accion=validarObligacion', {
                method: 'POST',
                headers: { 'Content-Type': 'application/json' },
                body: JSON.stringify(payload)
            }).then(function (res) {
                if (!res.ok) { alertaSwal('warning', 'No se pudo validar', res.mensaje || 'Error al validar'); return; }
                cerrarDrw('drwValidar');
                cargarObligaciones();
                cargarAvisos();
                alertaSwal('success', 'Validada', 'La obligación fue validada y sus avisos fueron programados.');
            });
        }

        function pedirEvidencia(id) {
            _evidenciaOblId = id;
            document.getElementById('inpEvidenciaFile').value = '';
            document.getElementById('inpEvidenciaFile').click();
        }

        function subirEvidenciaSeleccionada() {
            var inp = document.getElementById('inpEvidenciaFile');
            var f = inp.files[0];
            if (!f || !_evidenciaOblId) return;
            var ext = (f.name.split('.').pop() || '').toLowerCase();
            var permitidas = ['pdf', 'doc', 'docx', 'xls', 'xlsx', 'jpg', 'png'];
            if (permitidas.indexOf(ext) < 0) {
                inp.value = '';
                alertaSwal('warning', 'Archivo no permitido', 'Solo se aceptan archivos .pdf, .doc, .docx, .xls, .xlsx, .jpg o .png.');
                return;
            }
            if (f.size > 10 * 1024 * 1024) {
                inp.value = '';
                alertaSwal('warning', 'Archivo muy pesado', 'La evidencia no puede superar los 10 MB.');
                return;
            }
            var fd = new FormData();
            fd.append('obligacionId', _evidenciaOblId);
            fd.append('archivo', f);
            api('CumplimientoOperacion.ashx?accion=subirEvidencia', { method: 'POST', body: fd }).then(function (res) {
                if (!res.ok) { alertaSwal('error', 'Error', res.mensaje || 'Error al subir evidencia'); return; }
                cargarObligaciones();
                cargarAvisos();
                alertaSwal('success', 'Evidencia cargada', 'Se registró la evidencia de cumplimiento.');
            });
        }

        function cargarAvisos() {
            api('CumplimientoOperacion.ashx?accion=listarAvisos').then(function (res) {
                if (!res.ok) return;
                var avisos = res.avisos || [];
                var pend = avisos.filter(function (a) { return a.estadoAviso === 'PENDIENTE' || a.estadoAviso === 'ENVIADO'; }).length;
                document.getElementById('kpiAvisos').textContent = pend;

                var tb = document.getElementById('tbAvisos');
                if (avisos.length === 0) {
                    tb.innerHTML = '<tr><td colspan="8" style="text-align:center;color:#64748B;padding:24px;">No hay avisos escalonados programados.</td></tr>';
                    return;
                }
                tb.innerHTML = avisos.map(function (a) {
                    var cls = a.estadoAviso === 'ATENDIDO' ? 'c-pill--green' : (a.estadoAviso === 'ENVIADO' ? 'c-pill--blue' : 'c-pill--amber');
                    return '<tr>'
                        + '<td><strong>' + esc(a.fechaProgramada) + '</strong></td>'
                        + '<td>' + a.diasAnticipacion + ' días antes</td>'
                        + '<td>' + esc(a.pais) + ' · ' + esc(a.materia) + '</td>'
                        + '<td><strong>' + esc(a.tituloObligacion) + '</strong><div style="font-size:11px;color:#64748B;">Vence: ' + esc(a.fechaVencimiento) + '</div></td>'
                        + '<td>' + esc(a.profesionalLocal) + '</td>'
                        + '<td>' + esc(a.destinatario) + '</td>'
                        + '<td><span class="c-pill ' + cls + '">' + esc(a.estadoAviso) + '</span></td>'
                        + '<td style="white-space:nowrap;">'
                        + (a.estadoAviso === 'PENDIENTE' ? '<button type="button" class="c-btn-sec" onclick="marcarAviso(' + a.avisoId + ',\'ENVIADO\')">Marcar enviado</button> ' : '')
                        + (a.estadoAviso !== 'ATENDIDO' ? '<button type="button" class="c-btn-sec c-btn-ok" onclick="marcarAviso(' + a.avisoId + ',\'ATENDIDO\')">Atendido</button>' : '')
                        + '</td></tr>';
                }).join('');
            });
        }

        function marcarAviso(avisoId, estadoAviso) {
            api('CumplimientoOperacion.ashx?accion=atenderAviso', {
                method: 'POST',
                headers: { 'Content-Type': 'application/json' },
                body: JSON.stringify({ avisoId: avisoId, estadoAviso: estadoAviso })
            }).then(function () { cargarAvisos(); });
        }

        function cargarTramites() {
            var qs = 'CumplimientoOperacion.ashx?accion=listarTramites'
                + '&entidad=' + encodeURIComponent(document.getElementById('fTrEntidad').value)
                + '&estado=' + encodeURIComponent(document.getElementById('fTrEstado').value)
                + '&q=' + encodeURIComponent(document.getElementById('fTrQ').value);

            api(qs).then(function (res) {
                if (!res.ok) return;
                _tramites = res.tramites || [];
                _siguienteCodigoTramite = res.siguienteCodigo || '';
                var activos = 0, alerta = 0;
                _tramites.forEach(function (t) {
                    if (t.estado !== 'RESUELTO' && t.estado !== 'ARCHIVADO') {
                        activos++;
                        if (t.diasSinActuacion > 15) alerta++;
                    }
                });
                document.getElementById('kpiTramites').textContent = activos;
                document.getElementById('kpiTramitesAlerta').textContent = alerta + ' con >15 días sin actuación';
                renderTramites();
            });
        }

        function nombreEntidad(cod) {
            var m = {
                SUPERCIAS: 'SuperCías',
                SRI: 'SRI',
                SENADI: 'SENADI',
                REGISTRO_MERCANTIL: 'Registro Mercantil',
                NOTARIA: 'Notaría',
                REGISTRO_PROPIEDAD: 'Registro de la Propiedad',
                REGULATORIA_EXTRANJERA: 'Regulatoria Extranjera'
            };
            return m[cod] || cod;
        }

        function renderTramites() {
            var tb = document.getElementById('tbTramites');
            if (_tramites.length === 0) {
                tb.innerHTML = '<tr><td colspan="8" style="text-align:center;color:#64748B;padding:24px;">No hay trámites públicos registrados.</td></tr>';
                return;
            }
            tb.innerHTML = _tramites.map(function (t) {
                var d = t.diasSinActuacion;
                var dCls = d > 15 ? 'c-pill--red' : (d >= 8 ? 'c-pill--amber' : 'c-pill--green');
                var eCls = t.estado === 'RESUELTO' ? 'c-pill--green' : (t.estado === 'OBSERVADO' || t.estado === 'SUBSANACION' ? 'c-pill--red' : 'c-pill--blue');

                return '<tr>'
                    + '<td><span class="c-pill c-pill--blue">' + esc(t.codigoInterno || '—') + '</span>'
                    + (t.numeroIngreso ? '<div style="font-size:11.5px;font-weight:700;margin-top:3px;">Entidad: ' + esc(t.numeroIngreso) + '</div>' : '<div style="font-size:11px;color:#94A3B8;margin-top:3px;">Sin radicado oficial</div>')
                    + '<div style="font-size:11px;color:#64748B;">Presentado: ' + esc(t.fechaPresentacion) + '</div></td>'
                    + '<td><strong>' + esc(nombreEntidad(t.entidad)) + '</strong>' + (t.entidadDetalle ? '<div style="font-size:11px;color:#475569;">' + esc(t.entidadDetalle) + '</div>' : '') + '<div style="font-size:11px;color:#64748B;">' + esc(t.pais) + '</div></td>'
                    + '<td><strong>' + esc(t.asuntoTramite) + '</strong><div style="font-size:11px;color:#64748B;">' + esc(t.sociedadCliente) + '</div></td>'
                    + '<td><span class="c-pill ' + eCls + '">' + esc(t.estado) + '</span></td>'
                    + '<td>' + esc(t.ultimaActuacion) + '<div style="font-size:11px;color:#64748B;">Fecha: ' + esc(t.fechaUltimaActuacion) + '</div></td>'
                    + '<td><span class="c-pill ' + dCls + '">' + d + ' días</span></td>'
                    + '<td><div style="font-size:11.5px;"><strong>Docs:</strong> ' + esc(t.documentosPresentados || '—') + '</div><div style="font-size:11.5px;margin-top:2px;"><strong>Sig.:</strong> ' + esc(t.siguienteGestion) + '</div></td>'
                    + '<td style="white-space:nowrap;">'
                    + '<button type="button" class="c-btn-sec" onclick="abrirModalTramite(' + t.tramiteId + ')">Editar</button> '
                    + '<button type="button" class="c-btn-sec" onclick="abrirActuaciones(' + t.tramiteId + ')">Bitácora / Actuación</button>'
                    + '</td></tr>';
            }).join('');
        }

        function abrirModalTramite(id) {
            var t = _tramites.find(function (x) { return x.tramiteId === id; });
            document.getElementById('trId').value = t ? t.tramiteId : 0;
            document.getElementById('ttlDrwTr').textContent = t ? 'Editar Trámite Público' : 'Nuevo Trámite ante Entidad Pública';
            var hoy = new Date().toISOString().slice(0, 10);
            document.getElementById('trCodigo').value = t ? (t.codigoInterno || '') : (_siguienteCodigoTramite || ('TRM-' + new Date().getFullYear() + '-0001'));
            document.getElementById('trNum').value = t ? (t.numeroIngreso || '') : '';
            document.getElementById('trFPres').value = t ? t.fechaPresentacion : hoy;
            document.getElementById('trEntidad').value = t ? nombreEntidad(t.entidad) : '';
            document.getElementById('trEntDet').value = t ? t.entidadDetalle : '';
            document.getElementById('trPais').value = t ? t.pais : 'Ecuador';
            document.getElementById('trSoc').value = t ? t.sociedadCliente : '';
            document.getElementById('trAsunto').value = t ? t.asuntoTramite : '';
            document.getElementById('trEstado').value = t ? t.estado : 'INGRESADO';
            document.getElementById('trFUlt').value = t ? t.fechaUltimaActuacion : hoy;
            document.getElementById('trUltAct').value = t ? t.ultimaActuacion : '';
            document.getElementById('trDocs').value = t ? t.documentosPresentados : '';
            document.getElementById('trSig').value = t ? t.siguienteGestion : '';
            document.getElementById('trFSig').value = t ? (t.fechaSiguienteGestion || '') : '';
            document.getElementById('trResp').value = t ? t.responsableInterno : '';
            abrirDrw('drwTramite');
        }

        function fechaHoyLocal() {
            var now = new Date();
            var m = String(now.getMonth() + 1).padStart(2, '0');
            var d = String(now.getDate()).padStart(2, '0');
            return now.getFullYear() + '-' + m + '-' + d;
        }

        function guardarTramite() {
            var fPres = document.getElementById('trFPres').value;
            var fUlt = document.getElementById('trFUlt').value;
            var fSig = document.getElementById('trFSig').value;
            var hoy = fechaHoyLocal();

            if (!fPres || !fUlt) {
                alertaSwal('warning', 'Fechas requeridas', 'Completa la Fecha de Presentación y la Fecha de Última Actuación.');
                return;
            }
            if (fUlt < fPres) {
                alertaSwal('warning', 'Coherencia de fechas', 'La Fecha de Última Actuación no puede ser menor a la Fecha de Presentación.');
                return;
            }
            if (fUlt > hoy) {
                alertaSwal('warning', 'Coherencia de fechas', 'La Fecha de Última Actuación no puede ser futura respecto a hoy.');
                return;
            }
            if (fSig && fSig < fUlt) {
                alertaSwal('warning', 'Coherencia de fechas', 'La Fecha de Siguiente Gestión debe ser mayor o igual a la Fecha de Última Actuación.');
                return;
            }

            var entidad = document.getElementById('trEntidad').value.trim();
            if (!entidad) {
                alertaSwal('warning', 'Validación', 'Ingresa la Entidad Pública.');
                return;
            }
            var asunto = document.getElementById('trAsunto').value.trim();
            var ultAct = document.getElementById('trUltAct').value.trim();
            var sigGest = document.getElementById('trSig').value.trim();
            var err = validarTextoEmpresarial(asunto, 'Asunto', 10, 2, false, false)
                || validarTextoEmpresarial(ultAct, 'Última Actuación', 10, 2, false, false)
                || validarTextoEmpresarial(sigGest, 'Siguiente Gestión', 10, 2, false, false);
            if (err) {
                alertaSwal('warning', 'Validación', err);
                return;
            }
            var payload = {
                tramiteId: parseInt(document.getElementById('trId').value, 10) || 0,
                numeroIngreso: document.getElementById('trNum').value.trim(),
                fechaPresentacion: document.getElementById('trFPres').value,
                entidad: entidad,
                entidadDetalle: document.getElementById('trEntDet').value.trim(),
                pais: document.getElementById('trPais').value.trim(),
                sociedadCliente: document.getElementById('trSoc').value.trim(),
                asuntoTramite: asunto,
                estado: document.getElementById('trEstado').value,
                fechaUltimaActuacion: document.getElementById('trFUlt').value,
                ultimaActuacion: ultAct,
                documentosPresentados: document.getElementById('trDocs').value.trim(),
                siguienteGestion: sigGest,
                fechaSiguienteGestion: document.getElementById('trFSig').value,
                responsableInterno: document.getElementById('trResp').value
            };
            api('CumplimientoOperacion.ashx?accion=guardarTramite', {
                method: 'POST',
                headers: { 'Content-Type': 'application/json' },
                body: JSON.stringify(payload)
            }).then(function (res) {
                if (!res.ok) { alertaSwal('warning', 'Campos requeridos', res.mensaje || 'Error al guardar trámite'); return; }
                cerrarDrw('drwTramite');
                cargarTramites();
                alertaSwal('success', 'Trámite guardado', 'El trámite se guardó correctamente.');
            });
        }

        function abrirActuaciones(tramiteId) {
            document.getElementById('actTrId').value = tramiteId;
            document.getElementById('actFecha').value = new Date().toISOString().slice(0, 10);
            document.getElementById('actDesc').value = '';
            document.getElementById('actDocs').value = '';
            document.getElementById('actSig').value = '';
            document.getElementById('actFSig').value = '';
            document.getElementById('actArchivo').value = '';
            abrirDrw('drwActuaciones');
            cargarActuaciones(tramiteId);
        }

        function cargarActuaciones(tramiteId) {
            api('CumplimientoOperacion.ashx?accion=listarActuaciones&tramiteId=' + tramiteId).then(function (res) {
                var lst = document.getElementById('lstActuaciones');
                var items = (res && res.actuaciones) || [];
                if (items.length === 0) {
                    lst.innerHTML = '<div style="color:#64748B;font-size:12px;">Sin actuaciones previas.</div>';
                    return;
                }
                lst.innerHTML = items.map(function (a) {
                    return '<div class="c-act-item">'
                        + '<div style="display:flex;justify-content:space-between;font-size:11.5px;"><strong>' + esc(a.fechaActuacion) + '</strong><span class="c-pill c-pill--blue">' + esc(a.estado) + '</span></div>'
                        + '<div style="margin-top:4px;font-size:12.5px;">' + esc(a.descripcion) + '</div>'
                        + (a.documentos ? '<div style="font-size:11px;color:#475569;margin-top:3px;"><strong>Docs:</strong> ' + esc(a.documentos) + '</div>' : '')
                        + (a.siguienteGestion ? '<div style="font-size:11px;color:#475569;"><strong>Siguiente:</strong> ' + esc(a.siguienteGestion) + '</div>' : '')
                        + (a.archivoNombre ? '<div style="margin-top:5px;"><a class="c-btn-sec" href="CumplimientoOperacion.ashx?accion=descargarDocumentoActuacion&actuacionId=' + a.actuacionId + '">📎 ' + esc(a.archivoNombre) + '</a></div>' : '')
                        + '</div>';
                }).join('');
            });
        }

        function guardarActuacion() {
            var id = parseInt(document.getElementById('actTrId').value, 10);
            var fd = new FormData();
            fd.append('tramiteId', id);
            fd.append('fechaActuacion', document.getElementById('actFecha').value);
            fd.append('estado', document.getElementById('actEstado').value);
            fd.append('descripcionActuacion', document.getElementById('actDesc').value);
            fd.append('documentosPresentados', document.getElementById('actDocs').value);
            fd.append('siguienteGestion', document.getElementById('actSig').value);
            fd.append('fechaSiguienteGestion', document.getElementById('actFSig').value);
            var f = document.getElementById('actArchivo').files[0];
            if (f) fd.append('archivo', f);

            api('CumplimientoOperacion.ashx?accion=registrarActuacion', { method: 'POST', body: fd }).then(function (res) {
                if (!res.ok) { alertaSwal('warning', 'Campos requeridos', res.mensaje || 'Error al registrar actuación'); return; }
                cargarActuaciones(id);
                cargarTramites();
                document.getElementById('actDesc').value = '';
                document.getElementById('actArchivo').value = '';
                alertaSwal('success', 'Actuación registrada', 'Se actualizó la bitácora del trámite.');
            });
        }

        function soloPermitir(id, regexEliminar) {
            var el = document.getElementById(id);
            if (!el) return;
            el.addEventListener('input', function () {
                var limpio = this.value.replace(regexEliminar, '');
                if (this.value !== limpio) this.value = limpio;
            });
        }

        document.addEventListener('DOMContentLoaded', function () {
            document.querySelectorAll('.c-drw input, .c-drw textarea, .c-toolbar input').forEach(function (el) {
                el.setAttribute('autocomplete', 'off');
            });
            soloPermitir('oblMateriaOtra', /[^a-zA-ZáéíóúüñÁÉÍÓÚÜÑ\s]/g);
            soloPermitir('oblProf', /[^a-zA-ZáéíóúüñÁÉÍÓÚÜÑ\s.]/g);
            soloPermitir('valPor', /[^a-zA-ZáéíóúüñÁÉÍÓÚÜÑ\s.]/g);
            soloPermitir('trPais', /[^a-zA-ZáéíóúüñÁÉÍÓÚÜÑ\s]/g);
            soloPermitir('trResp', /[^a-zA-ZáéíóúüñÁÉÍÓÚÜÑ\s.]/g);
            soloPermitir('valDiasAvisos', /[^0-9,]/g);

            cargarObligaciones();
            cargarAvisos();
            cargarTramites();
        });
    </script>
</asp:Content>
