<%@ Page Title="Análisis - Legalización de Décimos" Language="C#" MasterPageFile="~/Site1.Master" AutoEventWireup="true" CodeBehind="LegalizacionDecimosAnalisis.aspx.cs" Inherits="AspxMvc.GestionTributaria.LegalizacionDecimosAnalisis" MaintainScrollPositionOnPostBack="true" ResponseEncoding="utf-8" %>
<asp:Content ID="HeadContent" ContentPlaceHolderID="head" runat="server">
    <style>
        #ldPage, #ldPage * { box-sizing:border-box; }
        #ldPage { max-width:1500px; margin:12px auto 36px; padding:0 14px; color:#17324d; font-family:'Segoe UI',Arial,sans-serif; text-align:left; }
        #ldPage .ld-header,#ldPage .ld-card { background:#fff; border:1px solid #d7e6f5; border-radius:10px; box-shadow:0 2px 9px rgba(24,61,96,.04); }
        #ldPage .ld-header { border-top:4px solid #0879b9; padding:18px 22px; margin-bottom:14px; display:flex; justify-content:space-between; gap:16px; flex-wrap:wrap; align-items:center; }
        #ldPage h1 { margin:2px 0 5px; font-size:1.45rem; line-height:1.25; color:#0b4368; font-weight:800; }
        #ldPage h2 { margin:0; font-size:1rem; color:#0b4368; font-weight:800; }
        #ldPage .ld-eyebrow { font-size:.72rem; letter-spacing:.08em; color:#0879b9; font-weight:800; text-transform:uppercase; }
        #ldPage .ld-muted { color:#64778b; font-size:.82rem; }
        #ldPage .ld-context { display:flex; gap:10px 22px; flex-wrap:wrap; margin-top:9px; font-size:.82rem; }
        #ldPage .ld-context strong { color:#123b58; }
        #ldPage .ld-badge { display:inline-block; background:#eff8ff; border:1px solid #c6e4f8; color:#07669e; border-radius:6px; padding:6px 10px; font-size:.77rem; font-weight:700; }
        #ldPage .ld-card { margin-bottom:14px; overflow:hidden; }
        #ldPage .ld-card-head { display:flex; justify-content:space-between; align-items:center; gap:12px; flex-wrap:wrap; padding:12px 18px; background:#f0f8ff; border-bottom:1px solid #d7e6f5; border-left:4px solid #0879b9; }
        #ldPage .ld-card-body { padding:17px 20px; }
        #ldPage .ld-grid { display:grid; grid-template-columns:repeat(4,minmax(0,1fr)); gap:14px; }
        #ldPage .ld-field { display:flex; flex-direction:column; gap:5px; min-width:0; font-size:.76rem; color:#40566b; font-weight:700; }
        #ldPage .ld-field input,#ldPage .ld-field select,#ldPage .ld-field textarea { width:100%; min-height:36px; border:1px solid #b9d0e4; border-radius:6px; padding:7px 9px; background:#fff; color:#17324d; font:500 .85rem 'Segoe UI',Arial,sans-serif; box-shadow:none; }
        #ldPage .ld-field textarea { min-height:78px; resize:vertical; }
        #ldPage .ld-field input:focus,#ldPage .ld-field select:focus,#ldPage .ld-field textarea:focus { outline:2px solid #b8e4ff; border-color:#0879b9; }
        #ldPage .ld-field input[disabled] { background:#f3f7fb; color:#456077; }
        #ldPage .ld-field small { color:#6d8193; font-weight:400; }
        #ldPage .ld-value { min-height:36px; padding:8px 10px; border:1px solid #e1eaf3; border-radius:6px; background:#f8fbfe; color:#1b4b6c; font-size:.85rem; overflow-wrap:anywhere; }
        #ldPage .ld-btn { appearance:none!important; background:#0879b9!important; color:#fff!important; border:1px solid #07699f!important; border-radius:6px!important; padding:8px 14px!important; min-height:36px!important; font:700 .83rem 'Segoe UI',Arial,sans-serif!important; text-shadow:none!important; box-shadow:none!important; cursor:pointer; text-decoration:none; display:inline-flex; align-items:center; justify-content:center; gap:6px; line-height:1.2!important; }
        #ldPage .ld-btn:hover:not(:disabled) { background:#075d91!important; color:#fff!important; }
        #ldPage .ld-btn--secondary { background:#fff!important; color:#086b9d!important; border-color:#a9d4ee!important; }
        #ldPage .ld-btn--secondary:hover:not(:disabled) { background:#eff8ff!important; color:#075d91!important; }
        #ldPage .ld-btn--danger { background:#fff6f6!important; color:#b42332!important; border-color:#efb7bc!important; }
        #ldPage .ld-btn--danger:hover:not(:disabled) { background:#ffe8eb!important; color:#992030!important; }
        #ldPage .ld-btn:disabled { opacity:.5; cursor:default; }
        #ldPage .ld-btn--small { min-height:28px!important; padding:5px 9px!important; font-size:.74rem!important; }
        #ldPage .ld-btn[hidden] { display:none!important; }
        /* Neutralizador de Telerik RadFormDecorator / Botones verdes */
        #ldPage .radPreventDecorate,
        .rfdButton button,
        .rfdButton a.rfdSkinnedButton,
        .RadForm_Silk.rfdButton button,
        .RadForm_Default.rfdButton button,
        #ldPage button.ld-tab {
            background-image: none !important;
            filter: none !important;
            text-shadow: none !important;
        }
        #ldPage .ld-tabs { display:flex; gap:8px; overflow-x:auto; padding:2px 2px 14px; border-bottom:2px solid #e2e8f0; margin-bottom:16px; }
        #ldPage button.ld-tab {
            appearance: none !important;
            -webkit-appearance: none !important;
            background: #ffffff !important;
            background-color: #ffffff !important;
            background-image: none !important;
            color: #475569 !important;
            border: 1px solid #cbd5e1 !important;
            border-radius: 8px !important;
            padding: 8px 18px !important;
            font-family: 'Segoe UI', Arial, sans-serif !important;
            font-weight: 700 !important;
            font-size: 0.84rem !important;
            line-height: normal !important;
            cursor: pointer !important;
            white-space: nowrap !important;
            box-shadow: 0 1px 2px rgba(0, 0, 0, 0.04) !important;
            transition: all 0.15s ease !important;
            display: inline-flex !important;
            align-items: center !important;
            justify-content: center !important;
            height: 38px !important;
            min-height: 38px !important;
            text-decoration: none !important;
        }
        #ldPage button.ld-tab:hover:not([aria-selected="true"]) {
            background: #f0f9ff !important;
            background-color: #f0f9ff !important;
            border-color: #7dd3fc !important;
            color: #0284c7 !important;
        }
        #ldPage button.ld-tab[aria-selected="true"] {
            background: #0284c7 !important;
            background-color: #0284c7 !important;
            background-image: none !important;
            color: #ffffff !important;
            border-color: #0284c7 !important;
            box-shadow: 0 2px 6px rgba(2, 132, 199, 0.32) !important;
        }
        #ldPage .ld-summary { display:flex; gap:10px; flex-wrap:wrap; align-items:center; }
        #ldPage .ld-summary-item { border:1px solid #d4e8f8; border-radius:7px; padding:6px 10px; background:#fff; color:#145378; font-weight:700; font-size:.79rem; }
        #ldPage .ld-table-wrap { width:100%; overflow-x:auto; }
        #ldPage table { width:100%; border-collapse:collapse; font-size:.81rem; min-width:980px; }
        #ldPage th { background:#f5f9fd; color:#385975; text-transform:uppercase; letter-spacing:.03em; font-size:.7rem; text-align:left; padding:9px 10px; border-bottom:1px solid #d7e6f5; white-space:nowrap; }
        #ldPage td { padding:9px 10px; border-bottom:1px solid #e6edf5; vertical-align:middle; white-space:nowrap; }
        #ldPage tr:last-child td { border-bottom:0; }
        #ldPage .ld-actions { display:flex; gap:6px; justify-content:flex-end; white-space:nowrap; }
        #ldPage .ld-empty { border:1px dashed #cbddeb; border-radius:7px; background:#f9fcff; padding:24px; text-align:center; color:#718397; font-size:.84rem; }
        #ldPage .ld-footer { display:flex; justify-content:space-between; gap:10px; flex-wrap:wrap; align-items:center; margin-top:18px; }
        #ldPage .ld-footer-actions { display:flex; gap:8px; flex-wrap:wrap; }
        #ldPage .ld-alert { display:block; border-radius:7px; padding:10px 13px; margin:0 0 13px; font-size:.83rem; border:1px solid; }
        #ldPage .ld-alert:empty { display:none; }
        #ldPage .ld-alert--ok { color:#14532d; background:#f0fdf4; border-color:#bbf7d0; }
        #ldPage .ld-alert--error { color:#991b1b; background:#fff4f4; border-color:#fecaca; }
        #ldPage .ld-modal[hidden] { display:none; }
        #ldPage .ld-modal { position:fixed; inset:0; background:rgba(15,35,57,.58); z-index:1500; display:flex; justify-content:center; align-items:flex-start; overflow-y:auto; padding:24px 12px; }
        #ldPage .ld-dialog { width:min(920px,100%); max-height:calc(100vh - 48px); overflow-y:auto; background:#fff; border-radius:10px; border:1px solid #c9deed; box-shadow:0 18px 45px rgba(12,35,56,.25); }
        #ldPage .ld-dialog.ld-dialog--calc { width:min(620px,100%) !important; border-top:4px solid #0284c7 !important; border-radius:12px !important; }
        #ldPage .ld-dialog-head { position:sticky; top:0; z-index:1; background:#f0f8ff; border-bottom:1px solid #d7e6f5; padding:14px 18px; display:flex; justify-content:space-between; align-items:center; gap:12px; }
        #ldPage .ld-dialog-head .modal-title-wrap { display:flex; align-items:center; gap:10px; color:#075985; font-size:1.06rem; font-weight:700; margin:0; }
        #ldPage .ld-dialog-head .modal-title-icon { width:32px; height:32px; background:#e0f2fe; color:#0284c7; border-radius:8px; display:inline-flex; align-items:center; justify-content:center; font-size:0.95rem; }
        #ldPage button.btn-close-modal { background:transparent !important; border:none !important; color:#64748b !important; font-size:1.45rem !important; line-height:1 !important; width:32px !important; height:32px !important; min-height:32px !important; padding:0 !important; border-radius:8px !important; cursor:pointer !important; display:inline-flex !important; align-items:center !important; justify-content:center !important; transition:all 0.15s ease !important; }
        #ldPage button.btn-close-modal:hover { background:#f1f5f9 !important; color:#0f172a !important; }
        #ldPage .ld-dialog-body { padding:17px 20px; }
        #ldPage .ld-dialog-footer { position:sticky; bottom:0; background:#fff; border-top:1px solid #d7e6f5; padding:12px 18px; display:flex; justify-content:flex-end; gap:8px; }
        #ldPage .ld-group { border:0; border-top:1px solid #dfebf4; margin:14px 0 0; padding:14px 0 0; }
        #ldPage .ld-group legend { color:#0b5f91; font-size:.83rem; font-weight:800; padding:0 8px 0 0; }
        #ldPage .ld-form-grid { display:grid; grid-template-columns:repeat(2,minmax(0,1fr)); gap:13px; }
        /* Clases de asistente de cálculo idénticas a Relación de Dependencia */
        #ldPage .rdep-modal-worker-info { background:#f8fafc; border:1px solid #e2e8f0; border-left:3px solid #0284c7; border-radius:8px; padding:10px 14px; margin-bottom:14px; font-size:0.84rem; color:#0f172a; display:flex; align-items:center; justify-content:space-between; flex-wrap:wrap; gap:8px; }
        #ldPage .rdep-modal-table-box { background:#ffffff; border:1px solid #e2e8f0; border-radius:8px; overflow:hidden; margin-bottom:14px; }
        #ldPage .modal-field-row { display:flex; align-items:center; justify-content:space-between; padding:9px 16px; border-bottom:1px solid #f1f5f9; gap:16px; }
        #ldPage .modal-field-row:nth-child(even) { background:#fafcff; }
        #ldPage .modal-field-row:last-child { border-bottom:none; }
        #ldPage .modal-field-label { font-size:0.84rem; font-weight:700; color:#334155; flex:1; }
        #ldPage .modal-field-label small { display:block; font-size:0.73rem; color:#64748b; font-weight:normal; margin-top:1px; }
        #ldPage .modal-field-control { width:170px; display:flex; align-items:center; justify-content:flex-end; }
        #ldPage .modal-field-control .ctrl-input { border:1px solid #cbd5e1; border-radius:6px; padding:6px 10px; font-size:0.86rem; background:#ffffff; color:#0f172a; height:32px; box-sizing:border-box; width:100%; }
        #ldPage .modal-field-control .ctrl-num { text-align:right; font-family:ui-monospace,SFMono-Regular,Consolas,monospace; }
        #ldPage .rdep-modal-result-box { background:#f0f9ff; border:1px solid #bae6fd; border-left:4px solid #0284c7; border-radius:8px; padding:12px 18px; display:flex; align-items:center; justify-content:space-between; margin-top:4px; margin-bottom:14px; }
        #ldPage .rdep-modal-result-box .res-label { font-size:0.86rem; font-weight:800; color:#075985; text-transform:uppercase; letter-spacing:0.02em; }
        #ldPage .rdep-modal-result-box .res-val { font-size:1.45rem; font-weight:800; color:#0284c7; font-family:ui-monospace,SFMono-Regular,Consolas,monospace; }
        @media(max-width:900px) { #ldPage .ld-grid { grid-template-columns:repeat(2,minmax(0,1fr)); } }
        @media(max-width:600px) { #ldPage .ld-grid,#ldPage .ld-form-grid { grid-template-columns:1fr; } #ldPage .ld-header,#ldPage .ld-card-body { padding:14px; } #ldPage .ld-table-wrap table { min-width:570px; } }
    </style>
</asp:Content>
<asp:Content ID="MainContent" ContentPlaceHolderID="MainContent" runat="server">
    <section class="panel panel-default" style="margin:16px;padding:16px">
        <h3>Archivos del servicio</h3>
        <p>Consulte los documentos y sus versiones, descargue PDF individuales o todos los archivos en ZIP. Disponible también después de finalizar.</p>
        <a class="btn btn-primary" target="_blank" rel="noopener" href='<%= ResolveUrl("~/GestionTributaria/ArchivosServicio.aspx?idServicio=" + IdClienteServicio) %>'>Ver archivos PDF y ZIP</a>
    </section>

    <asp:HiddenField ID="hfDocumento" runat="server" />
    <asp:HiddenField ID="hfConfiguracion" runat="server" />
    <asp:HiddenField ID="hfPestana" runat="server" />
    <asp:HiddenField ID="hfSoloLectura" runat="server" Value="1" />
    <asp:HiddenField ID="hfNomina" runat="server" Value="[]" />
    <asp:HiddenField ID="hfNominaPendiente" runat="server" Value="0" />
    <section id="ldPage" aria-label="Legalización de Décimos">
        <div class="ld-header">
            <div>
                <span class="ld-eyebrow">Flujo de Análisis · Servicio 82</span>
                <h1>Legalización de Décimos</h1>
                <div class="ld-muted">Gestión del empleador y de los trabajadores por servicio.</div>
                <div class="ld-context">
                    <span><strong>Cliente:</strong> <asp:Label ID="lblCliente" runat="server" /></span>
                    <span><strong>Identificación:</strong> <asp:Label ID="lblIdentificacion" runat="server" /></span>
                    <span><strong>Proceso:</strong> <asp:Label ID="lblProceso" runat="server" /></span>
                    <span><strong>Venta:</strong> <asp:Label ID="lblServicio" runat="server" /></span>
                </div>
            </div>
            <span class="ld-badge"><asp:Label ID="lblEstado" runat="server" Text="Pendiente" /></span>
        </div>

        <asp:Label ID="lblMensaje" runat="server" CssClass="ld-alert" role="alert" />

        <div class="ld-card">
            <div class="ld-card-head"><h2>Datos del empleador</h2><span class="ld-muted">Se toman del cliente; complete aquí solo los que falten.</span></div>
            <div class="ld-card-body"><div id="ldEmployer" class="ld-grid"></div></div>
        </div>
        <div class="ld-card">
            <div class="ld-card-head"><h2>Período de la gestión</h2><span class="ld-muted">La base anual se consulta en el catálogo propio de Décimos.</span></div>
            <div class="ld-card-body">
                <div class="ld-grid">
                    <label class="ld-field">Año de cálculo<input id="ldAnio" type="number" step="1" inputmode="numeric" /><small>Año fiscal de la gestión</small></label>
                    <label class="ld-field">Región Décimo Cuarto<select id="ldRegion"><option value="">Seleccione</option><option value="COSTA">Costa / Insular</option><option value="SIERRA">Sierra / Amazonía</option></select><small>Determina régimen escolar</small></label>
                    <div class="ld-field">Período Décimo Cuarto<span id="ldPeriodo" class="ld-value">Seleccione año y región</span><small id="ldBase">Base SBU: Sin base configurada</small></div>
                    <div class="ld-field">Período Décimo Tercero<span id="ldPeriodo13" class="ld-value">Seleccione año</span><small id="ldHint13">Régimen unificado nacional (01/dic – 30/nov)</small></div>
                </div>
            </div>
        </div>

        <div class="ld-tabs radPreventDecorate" role="tablist" aria-label="Áreas de trabajo">
            <button type="button" class="ld-tab radPreventDecorate" data-tab="trabajadores" role="tab" aria-selected="true"><i class="fa fa-users" style="margin-right:5px;"></i> 1. Trabajadores</button>
            <button type="button" class="ld-tab radPreventDecorate" data-tab="cuarto" role="tab" aria-selected="false"><i class="fa fa-graduation-cap" style="margin-right:5px;"></i> 2. Décimo Cuarto</button>
            <button type="button" class="ld-tab radPreventDecorate" data-tab="tercero" role="tab" aria-selected="false"><i class="fa fa-gift" style="margin-right:5px;"></i> 3. Décimo Tercero</button>
            <button type="button" class="ld-tab radPreventDecorate" data-tab="rdep" role="tab" aria-selected="false"><i class="fa fa-file-text-o" style="margin-right:5px;"></i> 4. RDEP</button>
        </div>
        <div class="ld-card">
            <div class="ld-card-head">
                <div><h2 id="ldTabTitle">Décimo Cuarto</h2><span id="ldTabHint" class="ld-muted"></span></div>
                <div class="ld-summary"><span id="ldCount" class="ld-summary-item">0 trabajadores</span><span id="ldTotal" class="ld-summary-item"></span><button id="ldFromNomina" type="button" class="ld-btn ld-btn--secondary" hidden>↓ Agregar desde Nómina</button><button id="ldAdd" type="button" class="ld-btn">+ Agregar trabajador</button></div>
            </div>
            <div class="ld-card-body">
                <div id="ldEmpty" class="ld-empty">Todavía no hay trabajadores en esta pestaña.</div>
                <div id="ldTable" class="ld-table-wrap" hidden>
                    <table><thead id="ldThead"></thead><tbody id="ldRows"></tbody></table>
                </div>
            </div>
        </div>
        <div class="ld-footer">
            <asp:HyperLink ID="lnkVolver" runat="server" CssClass="ld-btn ld-btn--secondary" Text="← Volver al flujo" />
            <div class="ld-footer-actions">
                <asp:Button ID="btnGuardar" runat="server" Text="Guardar borrador" CssClass="ld-btn ld-btn--secondary" OnClick="btnGuardar_Click" OnClientClick="return window.decimosAntesDeGuardar(false);" />
                <asp:Button ID="btnFinalizar" runat="server" Text="Finalizar en Análisis" CssClass="ld-btn" OnClick="btnFinalizar_Click" OnClientClick="return window.decimosAntesDeGuardar(true);" />
            </div>
        </div>

        <div id="ldEditor" class="ld-modal" hidden role="dialog" aria-modal="true" aria-labelledby="ldEditorTitle">
            <div class="ld-dialog" id="ldDialog">
                <div class="ld-dialog-head"><div id="ldEditorTitle" class="modal-title-wrap">Trabajador</div><button id="ldCloseTop" type="button" class="btn-close-modal" aria-label="Cerrar" title="Cerrar">&times;</button></div>
                <div class="ld-dialog-body" id="ldEditorBody"></div>
                <div class="ld-dialog-footer"><button id="ldCancel" type="button" class="ld-btn ld-btn--secondary">Cancelar</button><button id="ldApply" type="button" class="ld-btn">Aplicar al Formulario</button></div>
            </div>
        </div>
        <div id="ldNominaModal" class="ld-modal" hidden role="dialog" aria-modal="true" aria-labelledby="ldNominaTitle">
            <div class="ld-dialog" style="max-width:760px;">
                <div class="ld-dialog-head"><strong id="ldNominaTitle">TRABAJADORES DISPONIBLES DESDE NÓMINA</strong><button id="ldNominaClose" type="button" class="btn-close-modal" aria-label="Cerrar">&times;</button></div>
                <div class="ld-dialog-body"><label><input id="ldNominaAll" type="checkbox" /> Seleccionar todos los disponibles</label><div class="ld-table-wrap" style="margin-top:10px;"><table><thead><tr><th>Seleccionar</th><th>Identificación</th><th>Trabajador</th><th>Estado</th></tr></thead><tbody id="ldNominaRows"></tbody></table></div><p class="ld-muted">Solo se incorpora la identidad. Guarde el borrador para conservarla.</p></div>
                <div class="ld-dialog-footer"><button id="ldNominaCancel" type="button" class="ld-btn ld-btn--secondary">Cancelar</button><asp:Button ID="btnImportarNomina" runat="server" Text="Agregar seleccionados" CssClass="ld-btn" OnClick="btnImportarNomina_Click" OnClientClick="return window.decimosAntesDeImportar();" /></div>
            </div>
        </div>
    </section>
    <script>
    (function () {
        'use strict';
        var root = document.getElementById('ldPage');
        if (!root) return;
        var docInput = document.getElementById('<%= hfDocumento.ClientID %>');
        var configInput = document.getElementById('<%= hfConfiguracion.ClientID %>');
        var tabInput = document.getElementById('<%= hfPestana.ClientID %>');
        var readonlyInput = document.getElementById('<%= hfSoloLectura.ClientID %>');
        var nominaInput = document.getElementById('<%= hfNomina.ClientID %>');
        if (!docInput || !docInput.value || !configInput || !configInput.value) return;
        var doc, config;
        try { doc = JSON.parse(docInput.value); config = JSON.parse(configInput.value); }
        catch (e) { return; }
        doc.Trabajadores = doc.Trabajadores || [];
        var nomina = [];
        try { nomina = JSON.parse(nominaInput.value || '[]'); } catch (e) { nomina = []; }
        doc.Anio = Number(doc.Anio) || new Date().getFullYear();
        if (!doc.RegionCuarto) doc.RegionCuarto = 'SIERRA';
        var locked = readonlyInput.value === '1';
        var tab = /^(trabajadores|cuarto|tercero|rdep)$/.test(tabInput.value) ? tabInput.value : 'trabajadores';
        var editing = null, submitting = false, dirty = document.getElementById('<%= hfNominaPendiente.ClientID %>').value === '1';
        var names = { trabajadores: 'Trabajadores del Cliente', cuarto: 'Décimo Cuarto', tercero: 'Décimo Tercero', rdep: 'RDEP' };
        var keys = { cuarto: 'Cuarto', tercero: 'Tercero', rdep: 'Rdep' };
        var specs = { cuarto: config.CamposCuarto || [], tercero: config.CamposTercero || [], rdep: config.CamposRdep || [] };
        function el(id) { return document.getElementById(id); }
        function esc(value) { return String(value == null ? '' : value).replace(/[&<>"']/g, function (c) { return {'&':'&amp;','<':'&lt;','>':'&gt;','"':'&quot;',"'":'&#39;'}[c]; }); }
        function val(object, key) { return object && object[key] != null ? String(object[key]) : ''; }
        function parseNum(value) {
            if (value == null) return null;
            var s = String(value).trim().replace(/[\$\s]/g, '');
            if (s === '') return null;
            if (s.indexOf('.') !== -1 && s.indexOf(',') !== -1) {
                if (s.lastIndexOf(',') > s.lastIndexOf('.')) {
                    s = s.replace(/\./g, '').replace(',', '.');
                } else {
                    s = s.replace(/,/g, '');
                }
            } else if (s.indexOf(',') !== -1) {
                var parts = s.split(',');
                if (parts.length === 2 && parts[1].length >= 3) {
                    if (parts[1].length === 3) s = parts[0] + parts[1];
                    else s = parts[0] + parts[1].slice(0, 3) + '.' + parts[1].slice(3);
                } else {
                    s = s.replace(',', '.');
                }
            } else if (s.indexOf('.') !== -1) {
                var parts = s.split('.');
                if (parts.length === 2 && parts[1].length === 3 && Number(parts[0]) > 0 && Number(parts[0]) < 100) {
                    s = parts[0] + parts[1];
                }
            }
            var n = Number(s);
            return isFinite(n) ? n : null;
        }
        function cleanNum(value) {
            if (value == null) return '';
            var n = parseNum(value);
            if (n == null) return String(value).trim();
            return (n % 1 === 0) ? String(n) : String(Math.round(n * 100) / 100);
        }
        function money(number) { return '$' + Number(number).toLocaleString('es-EC', { minimumFractionDigits:2, maximumFractionDigits:2 }); }
        function base() {
            var y = String(doc.Anio || new Date().getFullYear());
            var n = config.Bases && (config.Bases[y] != null ? config.Bases[y] : config.Bases['2026']);
            return n == null ? 482 : Number(n);
        }
        function hasData(d, area) {
            if (!d) return false;
            if (area === 'cuarto') {
                return (d.Dias != null && String(d.Dias).trim() !== '') ||
                       (d.Horas != null && String(d.Horas).trim() !== '') ||
                       (d.Retencion != null && String(d.Retencion).trim() !== '') ||
                       d.Mensualizado === 'SI' ||
                       (d.EstadoAnalisis && d.EstadoAnalisis.trim() !== '') ||
                       (d.NumeroFormulario && d.NumeroFormulario.trim() !== '');
            }
            if (area === 'tercero') {
                return (d.GanadoAnio != null && String(d.GanadoAnio).trim() !== '') ||
                       (d.Dias != null && String(d.Dias).trim() !== '') ||
                       (d.ValorPagadoMensualizado != null && String(d.ValorPagadoMensualizado).trim() !== '') ||
                       d.Mensualizado === 'SI' ||
                       (d.EstadoAnalisis && d.EstadoAnalisis.trim() !== '') ||
                       (d.NumeroFormulario && d.NumeroFormulario.trim() !== '');
            }
            if (area === 'rdep') {
                return (d.Fecha != null && String(d.Fecha).trim() !== '') ||
                       (d.Sueldos != null && String(d.Sueldos).trim() !== '') ||
                       (d.EnviadoServicioCliente && d.EnviadoServicioCliente.trim() !== '');
            }
            return false;
        }
        function result(detail, area) {
            if (!detail) return null;
            if (area === 'cuarto') {
                if (detail.Mensualizado === 'SI') return 0;
                var d = parseNum(detail.Dias), h = parseNum(detail.Horas), b = base();
                if (d == null || h == null || b == null) return null;
                var ret = parseNum(detail.Retencion) || 0;
                var factorHoras = Math.min(40, Math.max(1, h)) / 40;
                var factorDias = Math.min(360, Math.max(0, d)) / 360;
                return Math.max(0, Math.round(((factorDias * b * factorHoras) - ret) * 100) / 100);
            }
            if (area === 'tercero') {
                if (detail.Mensualizado === 'SI') return 0;
                var g = parseNum(detail.GanadoAnio);
                if (g == null) return null;
                var ret = parseNum(detail.ValorPagadoMensualizado) || 0;
                return Math.max(0, Math.round(((g / 12) - ret) * 100) / 100);
            }
            return null;
        }
        function sync() { docInput.value = JSON.stringify(doc); tabInput.value = tab; }
        function markDirty() { dirty = true; sync(); }
        function period() {
            var y = Number(doc.Anio), region = doc.RegionCuarto || '';
            var sbuVal = base();
            var sbuText = sbuVal == null ? 'Sin base configurada' : money(sbuVal);
            var endFeb = y ? new Date(y, 2, 0).getDate() : 28;

            if (el('ldPeriodo')) {
                if (!y || !region) {
                    el('ldPeriodo').textContent = 'Seleccione año y región';
                    if (el('ldBase')) el('ldBase').textContent = 'Base SBU: ' + sbuText;
                } else {
                    var p14 = region === 'COSTA'
                        ? '01/03/' + (y - 1) + ' – ' + endFeb + '/02/' + y
                        : '01/08/' + (y - 1) + ' – 31/07/' + y;
                    el('ldPeriodo').textContent = p14;
                    if (el('ldBase')) el('ldBase').textContent = 'Base SBU: ' + sbuText + ' (' + (region === 'COSTA' ? 'Costa / Insular' : 'Sierra / Amazonía') + ')';
                }
            }

            if (el('ldPeriodo13')) {
                if (!y) {
                    el('ldPeriodo13').textContent = 'Seleccione año';
                } else {
                    el('ldPeriodo13').textContent = '01/12/' + (y - 1) + ' – 30/11/' + y;
                }
            }
        }
        function employer() {
            var defs = [
                ['Patrono', 'Patrono / cliente', 'PatronoComplemento'],
                ['Identificacion', 'RUC / identificación', 'IdentificacionComplemento'],
                ['Representante', 'Representante legal', 'RepresentanteComplemento'],
                ['IdentificacionRep', 'Identificación del representante', 'IdentificacionRepComplemento'],
                ['ClaveIess', 'Clave IESS', 'ClaveIessComplemento'],
                ['ClaveMrl', 'Clave MRL / SUT', 'ClaveMrlComplemento']
            ];
            el('ldEmployer').innerHTML = defs.map(function (d) {
                var existing = val(config.Empleador, d[0]);
                return '<label class="ld-field">' + esc(d[1]) + (existing ?
                    '<span class="ld-value">' + esc(existing) + '</span><small>Dato del cliente</small>' :
                    (d[2] ? '<input type="text" data-employer="' + d[2] + '" value="' + esc(val(doc, d[2])) + '" ' + (locked ? 'disabled' : '') + ' /><small>Completar solo para esta gestión</small>' : '<span class="ld-value">—</span><small>No registrada</small>')) + '</label>';
            }).join('');
        }
        function render() {
            root.querySelectorAll('.ld-tab').forEach(function (button) { button.setAttribute('aria-selected', button.getAttribute('data-tab') === tab ? 'true' : 'false'); });
            el('ldTabTitle').textContent = names[tab];
            var y = Number(doc.Anio) || new Date().getFullYear();
            var region = doc.RegionCuarto || 'SIERRA';
            var endFeb = new Date(y, 2, 0).getDate();
            var p14 = region === 'COSTA'
                ? '01/03/' + (y - 1) + ' al ' + endFeb + '/02/' + y
                : '01/08/' + (y - 1) + ' al 31/07/' + y;
            var regName = region === 'COSTA' ? 'Costa / Insular' : 'Sierra / Amazonía';
            var p13 = '01/12/' + (y - 1) + ' al 30/11/' + y;

            var hints = {
                trabajadores: 'Apartado para crear y gestionar los trabajadores de este cliente.',
                cuarto: 'Período aplicable (' + regName + '): ' + p14 + ' · Base SBU ' + y + ': ' + (base() != null ? money(base()) : '$482,00') + ' · Fórmula: (Días / 360) × SBU × (Horas / 40).',
                tercero: 'Período aplicable (Régimen Nacional): ' + p13 + ' · Fórmula: Total ganado en el período / 12 (o $0,00 si está mensualizado).',
                rdep: 'Registro operativo de retenciones en la fuente RDEP para los trabajadores de este cliente.'
            };
            el('ldTabHint').textContent = hints[tab] || '';
            var allWorkers = doc.Trabajadores;
            el('ldFromNomina').hidden = locked || nomina.length === 0 || tab !== 'trabajadores';

            if (tab === 'trabajadores') {
                el('ldCount').textContent = allWorkers.length === 0
                    ? '0 trabajadores en el cliente'
                    : allWorkers.length + (allWorkers.length === 1 ? ' trabajador registrado' : ' trabajadores registrados');
                el('ldTotal').hidden = true;
                el('ldEmpty').hidden = allWorkers.length > 0;
                el('ldTable').hidden = allWorkers.length === 0;
                el('ldAdd').hidden = locked;
                el('ldAdd').textContent = '+ Nuevo trabajador';

                el('ldThead').innerHTML = '<tr>' +
                    '<th>Trabajador</th>' +
                    '<th>Identificación</th>' +
                    '<th>Cód. Ocupación</th>' +
                    '<th>Décimo Cuarto</th>' +
                    '<th>Décimo Tercero</th>' +
                    '<th>RDEP</th>' +
                    '<th style="text-align:right">Acciones</th>' +
                    '</tr>';

                el('ldRows').innerHTML = allWorkers.map(function (t) {
                    var nombre = (val(t,'Nombres') + ' ' + val(t,'Apellidos')).trim() || 'Sin nombre';
                    var ident = esc(val(t,'Identificacion') || '—');
                    var codOcup = esc(val(t,'CodigoOcupacion') || '—');

                    var badge14 = '<span class="ld-muted">Sin registrar</span>';
                    if (t.Cuarto && hasData(t.Cuarto, 'cuarto')) {
                        var r14 = result(t.Cuarto, 'cuarto');
                        badge14 = t.Cuarto.Mensualizado === 'SI'
                            ? '<span style="background:#eff8ff;color:#0369a1;padding:2px 8px;border-radius:4px;font-weight:700;font-size:0.77rem;border:1px solid #bae6fd;">$0,00 (Mens.)</span>'
                            : (r14 != null ? '<span style="background:#f0fdf4;color:#15803d;padding:2px 8px;border-radius:4px;font-weight:700;font-size:0.77rem;border:1px solid #bbf7d0;">' + money(r14) + '</span>' : '<span style="background:#fef3c7;color:#b45309;padding:2px 8px;border-radius:4px;font-weight:700;font-size:0.77rem;">Pendiente</span>');
                    }

                    var badge13 = '<span class="ld-muted">Sin registrar</span>';
                    if (t.Tercero && hasData(t.Tercero, 'tercero')) {
                        var r13 = result(t.Tercero, 'tercero');
                        badge13 = t.Tercero.Mensualizado === 'SI'
                            ? '<span style="background:#eff8ff;color:#0369a1;padding:2px 8px;border-radius:4px;font-weight:700;font-size:0.77rem;border:1px solid #bae6fd;">$0,00 (Mens.)</span>'
                            : (r13 != null ? '<span style="background:#f0fdf4;color:#15803d;padding:2px 8px;border-radius:4px;font-weight:700;font-size:0.77rem;border:1px solid #bbf7d0;">' + money(r13) + '</span>' : '<span style="background:#fef3c7;color:#b45309;padding:2px 8px;border-radius:4px;font-weight:700;font-size:0.77rem;">Pendiente</span>');
                    }

                    var badgeRdep = '<span class="ld-muted">Sin registrar</span>';
                    if (t.Rdep && hasData(t.Rdep, 'rdep')) {
                        badgeRdep = '<span style="background:#eff8ff;color:#0369a1;padding:2px 8px;border-radius:4px;font-weight:700;font-size:0.77rem;border:1px solid #bae6fd;">Registrado</span>';
                    }

                    var actions = '';
                    if (!locked) {
                        actions = '<button type="button" class="ld-btn ld-btn--secondary ld-btn--small" data-action="edit-worker" data-id="' + esc(t.Id) + '">Editar datos</button>' +
                                  '<button type="button" class="ld-btn ld-btn--danger ld-btn--small" data-action="delete-worker" data-id="' + esc(t.Id) + '" title="Eliminar trabajador del cliente">Eliminar</button>';
                    }

                    return '<tr>' +
                        '<td><strong>' + esc(nombre) + '</strong></td>' +
                        '<td>' + ident + '</td>' +
                        '<td>' + codOcup + '</td>' +
                        '<td>' + badge14 + '</td>' +
                        '<td>' + badge13 + '</td>' +
                        '<td>' + badgeRdep + '</td>' +
                        '<td><div class="ld-actions">' + actions + '</div></td>' +
                        '</tr>';
                }).join('');

                period(); sync();
                return;
            }

            var registered = allWorkers.filter(function (t) { return hasData(t[keys[tab]], tab); });
            el('ldCount').textContent = allWorkers.length === 0
                ? '0 trabajadores en el cliente'
                : allWorkers.length + (allWorkers.length === 1 ? ' trabajador' : ' trabajadores') +
                  ' (' + registered.length + ' con ' + names[tab] + ' registrado)';

            var total = 0, incomplete = false;
            if (tab !== 'rdep') {
                registered.forEach(function (t) {
                    var n = result(t[keys[tab]], tab);
                    if (n == null) incomplete = true;
                    else total += n;
                });
            }
            el('ldTotal').hidden = tab === 'rdep';
            el('ldTotal').textContent = tab === 'rdep'
                ? ''
                : 'Total a pagar (' + names[tab] + '): ' + (registered.length === 0 ? '$0,00' : (incomplete ? 'pendiente de datos' : money(total)));
            el('ldEmpty').hidden = allWorkers.length > 0;
            el('ldTable').hidden = allWorkers.length === 0;
            el('ldAdd').hidden = locked;
            el('ldAdd').textContent = '+ Agregar trabajador al cliente';

            if (tab === 'cuarto') {
                el('ldThead').innerHTML = '<tr>' +
                    '<th>Trabajador</th>' +
                    '<th>Identificación</th>' +
                    '<th>Cód. Ocupación</th>' +
                    '<th>Días</th>' +
                    '<th>Horas</th>' +
                    '<th>Retención</th>' +
                    '<th>Mensualizado</th>' +
                    '<th>Discapacidad</th>' +
                    '<th>Valor a pagar</th>' +
                    '<th>Estado análisis</th>' +
                    '<th>No. Formulario</th>' +
                    '<th style="text-align:right">Acciones</th>' +
                    '</tr>';
            } else if (tab === 'tercero') {
                el('ldThead').innerHTML = '<tr>' +
                    '<th>Trabajador</th>' +
                    '<th>Identificación</th>' +
                    '<th>Cód. Ocupación</th>' +
                    '<th>Días</th>' +
                    '<th>Total ganado período</th>' +
                    '<th>Retención</th>' +
                    '<th>Mensualizado</th>' +
                    '<th>Discapacidad</th>' +
                    '<th>Valor a pagar</th>' +
                    '<th>Estado análisis</th>' +
                    '<th>No. Formulario</th>' +
                    '<th style="text-align:right">Acciones</th>' +
                    '</tr>';
            } else {
                el('ldThead').innerHTML = '<tr>' +
                    '<th>Trabajador</th>' +
                    '<th>Identificación</th>' +
                    '<th>Cód. Ocupación</th>' +
                    '<th>Fecha</th>' +
                    '<th>Sueldos</th>' +
                    '<th>13vo Sueldo</th>' +
                    '<th>14vo Sueldo</th>' +
                    '<th>Fondo Reserva</th>' +
                    '<th>Aporte IESS</th>' +
                    '<th>Enviado Serv. Cliente</th>' +
                    '<th style="text-align:right">Acciones</th>' +
                    '</tr>';
            }

            el('ldRows').innerHTML = allWorkers.map(function (t) {
                var d = t[keys[tab]];
                var hasTab = hasData(d, tab);
                var r = hasTab ? result(d, tab) : null;
                var nombre = (val(t,'Nombres') + ' ' + val(t,'Apellidos')).trim() || 'Sin nombre';
                var ident = esc(val(t,'Identificacion') || '—');
                var codOcup = esc(val(t,'CodigoOcupacion') || '—');
                var disc = (hasTab && d.Discapacidad) ? d.Discapacidad : (t.Discapacidad || 'NO');

                var actions = '';
                if (!locked) {
                    if (hasTab) {
                        actions = '<button type="button" class="ld-btn ld-btn--secondary ld-btn--small" data-action="edit-detail" data-area="' + esc(tab) + '" data-id="' + esc(t.Id) + '">Editar</button>' +
                                  '<button type="button" class="ld-btn ld-btn--danger ld-btn--small" data-action="clear-tab" data-area="' + esc(tab) + '" data-id="' + esc(t.Id) + '" title="Quitar sólo de ' + esc(names[tab]) + '">Quitar</button>';
                    } else {
                        var regLabel = tab === 'cuarto' ? '+ Registrar Décimo 4to' : tab === 'tercero' ? '+ Registrar Décimo 3ro' : '+ Registrar RDEP';
                        actions = '<button type="button" class="ld-btn ld-btn--small" data-action="edit-detail" data-area="' + esc(tab) + '" data-id="' + esc(t.Id) + '">' + esc(regLabel) + '</button>';
                    }
                }

                if (tab === 'cuarto') {
                    var valorCol = '';
                    if (!hasTab) valorCol = '<span style="background:#eef2f6;color:#64748b;padding:3px 8px;border-radius:4px;font-size:0.78rem;font-weight:600;">Sin registrar</span>';
                    else if (d.Mensualizado === 'SI') valorCol = '<strong>$0,00</strong> <small class="ld-muted">(Mensualizado)</small>';
                    else if (r != null) valorCol = '<strong>' + money(r) + '</strong>';
                    else valorCol = '<span style="background:#fef3c7;color:#b45309;padding:3px 8px;border-radius:4px;font-size:0.78rem;font-weight:600;">Pendiente</span>';

                    var retCol14 = (hasTab && d.Retencion != null && String(d.Retencion).trim() !== '') ? money(parseNum(d.Retencion) || 0) : (hasTab ? '$0,00' : '—');

                    return '<tr>' +
                        '<td><strong>' + esc(nombre) + '</strong></td>' +
                        '<td>' + ident + '</td>' +
                        '<td>' + codOcup + '</td>' +
                        '<td>' + (hasTab && d.Dias != null && String(d.Dias).trim() !== '' ? esc(cleanNum(d.Dias)) : '—') + '</td>' +
                        '<td>' + (hasTab && d.Horas != null && String(d.Horas).trim() !== '' ? esc(cleanNum(d.Horas)) : '—') + '</td>' +
                        '<td>' + retCol14 + '</td>' +
                        '<td>' + (hasTab ? (d.Mensualizado === 'SI' ? '<span style="color:#0284c7;font-weight:600;">SI</span>' : (esc(d.Mensualizado) || 'NO')) : '—') + '</td>' +
                        '<td>' + (hasTab ? (disc === 'SI' ? '<span style="color:#7c3aed;font-weight:600;">SI</span>' : esc(disc)) : '—') + '</td>' +
                        '<td>' + valorCol + '</td>' +
                        '<td>' + (hasTab ? esc(val(d, 'EstadoAnalisis') || '—') : '—') + '</td>' +
                        '<td>' + (hasTab ? esc(val(d, 'NumeroFormulario') || '—') : '—') + '</td>' +
                        '<td><div class="ld-actions">' + actions + '</div></td>' +
                        '</tr>';
                }

                if (tab === 'tercero') {
                    var valorCol = '';
                    if (!hasTab) valorCol = '<span style="background:#eef2f6;color:#64748b;padding:3px 8px;border-radius:4px;font-size:0.78rem;font-weight:600;">Sin registrar</span>';
                    else if (d.Mensualizado === 'SI') valorCol = '<strong>$0,00</strong> <small class="ld-muted">(Mensualizado)</small>';
                    else if (r != null) valorCol = '<strong>' + money(r) + '</strong>';
                    else valorCol = '<span style="background:#fef3c7;color:#b45309;padding:3px 8px;border-radius:4px;font-size:0.78rem;font-weight:600;">Pendiente</span>';

                    var diasCol = (hasTab && d.Dias != null && String(d.Dias).trim() !== '') ? esc(cleanNum(d.Dias)) : '—';
                    var ganadoCol = hasTab && d.GanadoAnio != null && String(d.GanadoAnio).trim() !== '' ? '<strong>' + money(parseNum(d.GanadoAnio) || 0) + '</strong>' : '—';
                    var retCol = (hasTab && d.ValorPagadoMensualizado != null && String(d.ValorPagadoMensualizado).trim() !== '') ? money(parseNum(d.ValorPagadoMensualizado) || 0) : (hasTab ? '$0,00' : '—');

                    return '<tr>' +
                        '<td><strong>' + esc(nombre) + '</strong></td>' +
                        '<td>' + ident + '</td>' +
                        '<td>' + codOcup + '</td>' +
                        '<td>' + diasCol + '</td>' +
                        '<td>' + ganadoCol + '</td>' +
                        '<td>' + retCol + '</td>' +
                        '<td>' + (hasTab ? (d.Mensualizado === 'SI' ? '<span style="color:#0284c7;font-weight:600;">SI</span>' : (esc(d.Mensualizado) || 'NO')) : '—') + '</td>' +
                        '<td>' + (hasTab ? (disc === 'SI' ? '<span style="color:#7c3aed;font-weight:600;">SI</span>' : esc(disc)) : '—') + '</td>' +
                        '<td>' + valorCol + '</td>' +
                        '<td>' + (hasTab ? esc(val(d, 'EstadoAnalisis') || '—') : '—') + '</td>' +
                        '<td>' + (hasTab ? esc(val(d, 'NumeroFormulario') || '—') : '—') + '</td>' +
                        '<td><div class="ld-actions">' + actions + '</div></td>' +
                        '</tr>';
                }

                return '<tr>' +
                    '<td><strong>' + esc(nombre) + '</strong></td>' +
                    '<td>' + ident + '</td>' +
                    '<td>' + codOcup + '</td>' +
                    '<td>' + (hasTab ? esc(val(d, 'Fecha') || '—') : '—') + '</td>' +
                    '<td>' + (hasTab && d.Sueldos != null && String(d.Sueldos).trim() !== '' ? money(parseNum(d.Sueldos) || 0) : '—') + '</td>' +
                    '<td>' + (hasTab && d.DecimoTercero != null && String(d.DecimoTercero).trim() !== '' ? money(parseNum(d.DecimoTercero) || 0) : '—') + '</td>' +
                    '<td>' + (hasTab && d.DecimoCuarto != null && String(d.DecimoCuarto).trim() !== '' ? money(parseNum(d.DecimoCuarto) || 0) : '—') + '</td>' +
                    '<td>' + (hasTab && d.FondoReserva != null && String(d.FondoReserva).trim() !== '' ? money(parseNum(d.FondoReserva) || 0) : '—') + '</td>' +
                    '<td>' + (hasTab && d.AporteIessPersonal != null && String(d.AporteIessPersonal).trim() !== '' ? money(parseNum(d.AporteIessPersonal) || 0) : '—') + '</td>' +
                    '<td>' + (hasTab ? esc(val(d, 'EnviadoServicioCliente') || '—') : '—') + '</td>' +
                    '<td><div class="ld-actions">' + actions + '</div></td>' +
                    '</tr>';
            }).join('');
            period(); sync();
        }
        function input(key, label, value, type, options, disabled) {
            if (type === 'number' || type === 'money-input') value = cleanNum(value);
            var content, attrs = ' data-field="' + esc(key) + '" ' + (disabled ? 'disabled ' : '');
            if (type === 'select') content = '<select' + attrs + '><option value="">Seleccione</option>' + (options || []).map(function (v) { return '<option value="' + esc(v) + '" ' + (String(value) === v ? 'selected' : '') + '>' + esc(v) + '</option>'; }).join('') + '</select>';
            else if (type === 'textarea') content = '<textarea' + attrs + '>' + esc(value) + '</textarea>';
            else content = '<input type="' + (type === 'date' ? 'date' : type === 'number' || type === 'money-input' ? 'number' : 'text') + '" ' + (type === 'number' || type === 'money-input' ? 'step="any" min="0" ' : '') + attrs + ' value="' + esc(value) + '" />';
            return '<label class="ld-field">' + esc(label) + content + '</label>';
        }
        function fieldsHtml(area, detail) {
            var group = '', html = '';
            specs[area].forEach(function (f) {
                if (f.Group !== group) { if (group) html += '</div></fieldset>'; group = f.Group; html += '<fieldset class="ld-group"><legend>' + esc(group) + '</legend><div class="ld-form-grid">'; }
                if (f.ReadOnly) html += '<label class="ld-field">' + esc(f.Label) + '<input data-calculated="1" type="text" disabled value="' + esc(result(detail, area) == null ? 'Pendiente' : money(result(detail, area))) + '" /></label>';
                else html += input(f.Key, f.Label, val(detail, f.Key), f.Type, f.Options, false);
            });
            return html + (group ? '</div></fieldset>' : '');
        }
        function openWorkerEditor(id) {
            if (locked) return;
            var t = doc.Trabajadores.find(function (w) { return w.Id === id; });
            editing = { mode: 'worker', id: id || '', fromTab: tab };
            var master = t || {};
            var diag = el('ldDialog');
            if (diag) diag.classList.remove('ld-dialog--calc');
            el('ldEditorTitle').innerHTML = '<span class="modal-title-icon"><i class="fa fa-user"></i></span><span>' + (id ? 'Editar datos del trabajador' : 'Registrar trabajador') + ' (Empleado de este cliente)</span>';
            el('ldEditorBody').innerHTML = '<fieldset class="ld-group" style="margin-top:0;padding-top:0;border-top:0;"><legend>Datos del trabajador (empleado de este cliente)</legend><div class="ld-form-grid">' +
                input('Nombres', 'Nombres', val(master,'Nombres'), 'text') +
                input('Apellidos', 'Apellidos', val(master,'Apellidos'), 'text') +
                input('Identificacion', 'Cédula / Identificación', val(master,'Identificacion'), 'text') +
                input('CodigoOcupacion', 'Código de ocupación', val(master,'CodigoOcupacion'), 'text') +
                '</div></fieldset>';
            el('ldApply').textContent = 'Guardar trabajador';
            el('ldEditor').hidden = false;
            var firstInput = el('ldEditorBody').querySelector('input');
            if (firstInput) firstInput.focus();
        }
        function openDetailEditor(id, area) {
            if (locked) return;
            var t = doc.Trabajadores.find(function (w) { return w.Id === id; });
            if (!t) return;
            editing = { mode: 'detail', id: id, area: area };
            var detail = (t && t[keys[area]]) ? Object.assign({}, t[keys[area]]) : {};
            if (!detail.Discapacidad && t.Discapacidad) detail.Discapacidad = t.Discapacidad;

            var diag = el('ldDialog');
            var nombre = (val(t,'Nombres') + ' ' + val(t,'Apellidos')).trim() || 'Trabajador en edición';
            var ident = esc(val(t,'Identificacion') || '—');

            if (area === 'tercero') {
                if (diag) diag.classList.add('ld-dialog--calc');
                el('ldEditorTitle').innerHTML = '<span class="modal-title-icon"><i class="fa fa-calculator"></i></span><span>Cálculo de Décimo Tercera Remuneración</span>';

                // Cálculo automático desde RDEP (Sueldo + Sobresueldo + Utilidades)
                var rdepSueldo = parseNum(t.Rdep && t.Rdep.Sueldos) || 0;
                var rdepSob = parseNum(t.Rdep && t.Rdep.Sobresueldos) || 0;
                var rdepUtil = parseNum(t.Rdep && t.Rdep.Utilidades) || 0;
                var rdepTotal = rdepSueldo + rdepSob + rdepUtil;

                var curGanado = val(detail, 'GanadoAnio');
                if ((!curGanado || parseNum(curGanado) === 0) && rdepTotal > 0) {
                    detail.GanadoAnio = rdepTotal.toFixed(2);
                }
                if (!detail.Mensualizado) detail.Mensualizado = 'NO';

                var syncBtn = rdepTotal > 0
                    ? '<div style="margin-top:2px;"><a href="#" id="ldBtnSyncRdep13" style="color:#0284c7;font-size:0.73rem;font-weight:600;text-decoration:none;"><i class="fa fa-refresh"></i> Calcular automáticamente desde RDEP ($' + rdepTotal.toFixed(2) + ')</a></div>'
                    : '';

                var y13 = Number(doc.Anio) || new Date().getFullYear();
                var p13 = '01/12/' + (y13 - 1) + ' al 30/11/' + y13;

                var html = '<div class="rdep-modal-worker-info">' +
                    '<div><span style="color:#64748b;font-size:0.78rem;font-weight:600;">CÉDULA:</span> <strong style="color:#0284c7;font-family:monospace;">' + ident + '</strong></div>' +
                    '<div><span style="color:#64748b;font-size:0.78rem;font-weight:600;">TRABAJADOR:</span> <strong style="color:#0f172a;">' + esc(nombre) + '</strong></div>' +
                    '</div>' +
                    '<div class="rdep-modal-table-box">' +
                    '<div class="modal-field-row">' +
                    '<div class="modal-field-label">PERÍODO DE CÁLCULO<small>Régimen unificado a nivel nacional (01/dic al 30/nov)</small></div>' +
                    '<div class="modal-field-control"><span style="font-weight:700;color:#0284c7;background:#f0f9ff;border:1px solid #bae6fd;padding:5px 12px;border-radius:6px;font-size:0.83rem;">' + p13 + '</span></div>' +
                    '</div>' +
                    '<div class="modal-field-row">' +
                    '<div class="modal-field-label">DÍAS TRABAJADOS *<small>360 para año completo o días efectivamente laborados (ej. 209, 194)</small></div>' +
                    '<div class="modal-field-control"><input type="number" id="m13_dias" data-field="Dias" class="ctrl-input ctrl-num" style="width:140px;" min="1" max="360" value="' + esc(cleanNum(detail.Dias || '')) + '" placeholder="Ej. 360" /></div>' +
                    '</div>' +
                    '<div class="modal-field-row">' +
                    '<div class="modal-field-label">TOTAL GANADO EN EL PERÍODO ($) *<small>Sueldos, sobretiempos, comisiones y utilidades del período (' + p13 + ')</small>' + syncBtn + '</div>' +
                    '<div class="modal-field-control"><input type="number" step="0.01" id="m13_totalGanado" data-field="GanadoAnio" class="ctrl-input ctrl-num" style="width:140px;" value="' + esc(cleanNum(detail.GanadoAnio || '')) + '" placeholder="0.00" /></div>' +
                    '</div>' +
                    '<div class="modal-field-row">' +
                    '<div class="modal-field-label">RETENCIÓN / ANTICIPOS ($)<small>Valores retenidos o pagados de forma anticipada (opcional)</small></div>' +
                    '<div class="modal-field-control"><input type="number" step="0.01" id="m13_retencion" data-field="ValorPagadoMensualizado" class="ctrl-input ctrl-num" style="width:140px;" value="' + esc(cleanNum(detail.ValorPagadoMensualizado || '')) + '" placeholder="0.00" /></div>' +
                    '</div>' +
                    '<div class="modal-field-row">' +
                    '<div class="modal-field-label">DÉCIMO MENSUALIZADO<small>Marcar SI si el trabajador percibe el décimo mensualmente en su rol ($0,00 a pagar)</small></div>' +
                    '<div class="modal-field-control"><select id="m13_mensualizado" data-field="Mensualizado" class="ctrl-input" style="width:140px;"><option value="NO"' + (detail.Mensualizado === 'NO' ? ' selected' : '') + '>NO</option><option value="SI"' + (detail.Mensualizado === 'SI' ? ' selected' : '') + '>SI</option></select></div>' +
                    '</div>' +
                    '</div>' +
                    '<div class="rdep-modal-result-box">' +
                    '<div class="res-label">VALOR DÉCIMO TERCERO:</div>' +
                    '<div class="res-val" id="ldCalcResult">$ 0.00</div>' +
                    '</div>' +
                    '<div style="margin-top:14px;border-top:1px solid #e2e8f0;padding-top:10px;">' +
                    '<div style="font-size:0.78rem;font-weight:800;color:#64748b;margin-bottom:8px;text-transform:uppercase;letter-spacing:0.02em;">Seguimiento y Registro</div>' +
                    '<div class="ld-form-grid">' +
                    input('Discapacidad', 'Discapacidad', val(detail,'Discapacidad') || val(t,'Discapacidad') || 'NO', 'select', ['NO','SI']) +
                    input('EstadoAnalisis', 'Estado de análisis', val(detail,'EstadoAnalisis'), 'text') +
                    input('NumeroFormulario', 'Número de formulario', val(detail,'NumeroFormulario'), 'text') +
                    input('CargadoSistema', 'Cargado al sistema', val(detail,'CargadoSistema'), 'text') +
                    input('EnvioServicioCliente', 'Envío de legalización a servicio al cliente', val(detail,'EnvioServicioCliente'), 'text') +
                    input('FechaEnvioCliente', 'Fecha de envío al cliente', val(detail,'FechaEnvioCliente'), 'date') +
                    input('Observaciones', 'Observaciones', val(detail,'Observaciones'), 'textarea') +
                    '</div></div>';

                el('ldEditorBody').innerHTML = html;

                var btnSyncRdep = el('ldEditorBody').querySelector('#ldBtnSyncRdep13');
                if (btnSyncRdep) {
                    btnSyncRdep.addEventListener('click', function (e) {
                        e.preventDefault();
                        var inp = el('ldEditorBody').querySelector('[data-field="GanadoAnio"]');
                        if (inp) {
                            inp.value = rdepTotal.toFixed(2);
                            preview();
                        }
                    });
                }
            } else if (area === 'cuarto') {
                if (diag) diag.classList.add('ld-dialog--calc');
                el('ldEditorTitle').innerHTML = '<span class="modal-title-icon"><i class="fa fa-calculator"></i></span><span>Cálculo de Décimo Cuarta Remuneración</span>';

                var sbu = base();
                var curReg = doc.RegionCuarto || 'SIERRA';
                var regNombre = curReg === 'COSTA' ? 'Costa / Insular' : 'Sierra / Amazonía';
                var y14 = Number(doc.Anio) || new Date().getFullYear();
                var endFeb14 = new Date(y14, 2, 0).getDate();
                var regPeriodo = curReg === 'COSTA' ? ('01/03/' + (y14 - 1) + ' al ' + endFeb14 + '/02/' + y14) : ('01/08/' + (y14 - 1) + ' al 31/07/' + y14);
                detail.Region = curReg;
                if (!detail.Mensualizado) detail.Mensualizado = 'NO';

                var html = '<div class="rdep-modal-worker-info">' +
                    '<div><span style="color:#64748b;font-size:0.78rem;font-weight:600;">CÉDULA:</span> <strong style="color:#0284c7;font-family:monospace;">' + ident + '</strong></div>' +
                    '<div><span style="color:#64748b;font-size:0.78rem;font-weight:600;">TRABAJADOR:</span> <strong style="color:#0f172a;">' + esc(nombre) + '</strong></div>' +
                    '</div>' +
                    '<div class="rdep-modal-table-box">' +
                    '<div class="modal-field-row">' +
                    '<div class="modal-field-label">REGIÓN Y PERÍODO DE CÁLCULO<small>Régimen escolar ' + regNombre + '</small></div>' +
                    '<div class="modal-field-control"><span style="font-weight:700;color:#0284c7;background:#f0f9ff;border:1px solid #bae6fd;padding:5px 12px;border-radius:6px;font-size:0.83rem;">' + regPeriodo + '</span></div>' +
                    '</div>' +
                    '<div class="modal-field-row">' +
                    '<div class="modal-field-label">SALARIO BÁSICO UNIFICADO (SBU) *<small>SBU oficial vigente del año fiscal</small></div>' +
                    '<div class="modal-field-control"><input type="text" id="m14_sbu" data-field="Sbu" class="ctrl-input ctrl-num" style="width:140px;" readonly value="' + sbu.toFixed(2) + '" /></div>' +
                    '</div>' +
                    '<div class="modal-field-row">' +
                    '<div class="modal-field-label">DÍAS TRABAJADOS *<small>360 para año completo o días efectivamente laborados (ej. 209, 194)</small></div>' +
                    '<div class="modal-field-control"><input type="number" id="m14_dias" data-field="Dias" class="ctrl-input ctrl-num" style="width:140px;" min="1" max="360" value="' + esc(cleanNum(detail.Dias || '')) + '" placeholder="Ej. 360" /></div>' +
                    '</div>' +
                    '<div class="modal-field-row">' +
                    '<div class="modal-field-label">JORNADA SEMANAL (HORAS) *<small>Jornada completa: 40 horas semanales | Parcial: horas semanales</small></div>' +
                    '<div class="modal-field-control"><input type="number" id="m14_horas" data-field="Horas" class="ctrl-input ctrl-num" style="width:140px;" min="1" max="40" value="' + esc(cleanNum(detail.Horas || '')) + '" placeholder="Ej. 40" /></div>' +
                    '</div>' +
                    '<div class="modal-field-row">' +
                    '<div class="modal-field-label">RETENCIÓN / ANTICIPOS ($)<small>Valores retenidos o pagados de forma anticipada (opcional)</small></div>' +
                    '<div class="modal-field-control"><input type="number" step="0.01" id="m14_retencion" data-field="Retencion" class="ctrl-input ctrl-num" style="width:140px;" value="' + esc(cleanNum(detail.Retencion || '')) + '" placeholder="0.00" /></div>' +
                    '</div>' +
                    '<div class="modal-field-row">' +
                    '<div class="modal-field-label">DÉCIMO MENSUALIZADO<small>Marcar SI si el trabajador percibe el décimo mensualmente en su rol ($0,00 a pagar)</small></div>' +
                    '<div class="modal-field-control"><select id="m14_mensualizado" data-field="Mensualizado" class="ctrl-input" style="width:140px;"><option value="NO"' + (detail.Mensualizado === 'NO' ? ' selected' : '') + '>NO</option><option value="SI"' + (detail.Mensualizado === 'SI' ? ' selected' : '') + '>SI</option></select></div>' +
                    '</div>' +
                    '</div>' +
                    '<div class="rdep-modal-result-box">' +
                    '<div class="res-label">VALOR DÉCIMO CUARTO:</div>' +
                    '<div class="res-val" id="ldCalcResult">$ 0.00</div>' +
                    '</div>' +
                    '<div style="margin-top:14px;border-top:1px solid #e2e8f0;padding-top:10px;">' +
                    '<div style="font-size:0.78rem;font-weight:800;color:#64748b;margin-bottom:8px;text-transform:uppercase;letter-spacing:0.02em;">Seguimiento y Registro</div>' +
                    '<div class="ld-form-grid">' +
                    input('Discapacidad', 'Discapacidad', val(detail,'Discapacidad') || val(t,'Discapacidad') || 'NO', 'select', ['NO','SI']) +
                    input('EstadoAnalisis', 'Estado de análisis', val(detail,'EstadoAnalisis'), 'text') +
                    input('NumeroFormulario', 'Número de formulario', val(detail,'NumeroFormulario'), 'text') +
                    input('FechaCarga', 'Fecha en que se cargó al sistema', val(detail,'FechaCarga'), 'date') +
                    input('EnvioServicioCliente', 'Envío de legalización a servicio al cliente', val(detail,'EnvioServicioCliente'), 'text') +
                    input('FechaEnvioCliente', 'Fecha de envío al cliente', val(detail,'FechaEnvioCliente'), 'date') +
                    input('FechaSuspensionInicio', 'Fecha de suspensión: inicio', val(detail,'FechaSuspensionInicio'), 'date') +
                    input('FechaSuspensionFin', 'Fecha de suspensión: final', val(detail,'FechaSuspensionFin'), 'date') +
                    '</div></div>';

                el('ldEditorBody').innerHTML = html;
            } else {
                if (diag) diag.classList.remove('ld-dialog--calc');
                el('ldEditorTitle').innerHTML = '<span class="modal-title-icon"><i class="fa fa-folder-open"></i></span><span>RDEP · ' + esc(nombre) + '</span>';
                var banner = '<div style="background:#f0f8ff;border:1px solid #cce4f5;border-left:4px solid #0879b9;border-radius:6px;padding:9px 13px;margin-bottom:14px;font-size:0.83rem;">' +
                    '<strong>Trabajador:</strong> ' + esc(nombre) +
                    ' &bull; <strong>Cédula:</strong> ' + ident +
                    ' &bull; <strong>Cód. Ocupación:</strong> ' + esc(val(t,'CodigoOcupacion') || '—') +
                    '</div>';
                el('ldEditorBody').innerHTML = banner + fieldsHtml(area, detail);
            }

            el('ldApply').textContent = 'Aplicar al Formulario';
            el('ldEditor').hidden = false;
            preview();
            var firstInput = el('ldEditorBody').querySelector('input,select');
            if (firstInput) firstInput.focus();
        }
        function preview() {
            if (!editing || editing.mode !== 'detail') return;
            var box = el('ldEditorBody');
            var resBox = el('ldCalcResult');

            if (editing.area === 'tercero') {
                var inGanado = box.querySelector('[data-field="GanadoAnio"]');
                var inRet = box.querySelector('[data-field="ValorPagadoMensualizado"]');
                var inMen = box.querySelector('[data-field="Mensualizado"]');
                var men = inMen && inMen.value === 'SI';
                if (resBox) {
                    if (men) {
                        resBox.innerText = '$ 0.00 (Mens.)';
                    } else {
                        var rawG = inGanado ? inGanado.value.trim() : '';
                        if (!rawG) {
                            resBox.innerText = '$ 0.00';
                        } else {
                            var g = parseNum(rawG);
                            if (g == null) {
                                resBox.innerText = '$ 0.00';
                            } else {
                                var ret = parseNum(inRet ? inRet.value : 0) || 0;
                                var valor = Math.max(0, Math.round(((g / 12) - ret) * 100) / 100);
                                resBox.innerText = '$ ' + valor.toFixed(2);
                            }
                        }
                    }
                }
            } else if (editing.area === 'cuarto') {
                var inDias = box.querySelector('[data-field="Dias"]');
                var inHoras = box.querySelector('[data-field="Horas"]');
                var inRet = box.querySelector('[data-field="Retencion"]');
                var inMen = box.querySelector('[data-field="Mensualizado"]');
                var men = inMen && inMen.value === 'SI';
                if (resBox) {
                    if (men) {
                        resBox.innerText = '$ 0.00 (Mens.)';
                    } else {
                        var rawD = inDias ? inDias.value.trim() : '';
                        var rawH = inHoras ? inHoras.value.trim() : '';
                        if (!rawD || !rawH) {
                            resBox.innerText = '$ 0.00';
                        } else {
                            var sbu = base();
                            var d = parseNum(rawD);
                            var h = parseNum(rawH);
                            if (d == null || h == null) {
                                resBox.innerText = '$ 0.00';
                            } else {
                                var ret = parseNum(inRet ? inRet.value : 0) || 0;
                                var factorHoras = Math.min(40, Math.max(1, h)) / 40;
                                var factorDias = Math.min(360, Math.max(0, d)) / 360;
                                var valor = Math.max(0, Math.round(((factorDias * sbu * factorHoras) - ret) * 100) / 100);
                                resBox.innerText = '$ ' + valor.toFixed(2);
                            }
                        }
                    }
                }
            } else {
                var output = box.querySelector('[data-calculated]');
                if (output) {
                    var d = {};
                    specs[editing.area].forEach(function (f) { var e = box.querySelector('[data-field="' + f.Key + '"]'); if (e) d[f.Key] = e.value; });
                    var n = result(d, editing.area);
                    output.value = n == null ? 'Pendiente' : money(n);
                }
            }
        }
        function uuid() {
            if (window.crypto && window.crypto.randomUUID) return window.crypto.randomUUID();
            return 'xxxxxxxx-xxxx-4xxx-yxxx-xxxxxxxxxxxx'.replace(/[xy]/g, function (c) { var r = Math.random()*16|0; return (c === 'x' ? r : (r&3|8)).toString(16); });
        }
        function closeEditor() { el('ldEditor').hidden = true; editing = null; }
        function applyEditor() {
            if (!editing) return true;
            var box = el('ldEditorBody');
            if (editing.mode === 'worker') {
                var nom = (box.querySelector('[data-field="Nombres"]') || {}).value || '';
                var ape = (box.querySelector('[data-field="Apellidos"]') || {}).value || '';
                var ide = (box.querySelector('[data-field="Identificacion"]') || {}).value || '';
                var cod = (box.querySelector('[data-field="CodigoOcupacion"]') || {}).value || '';
                if (!nom.trim() || !ape.trim()) {
                    alert('Por favor complete al menos nombres y apellidos del trabajador.');
                    return false;
                }
                var id = editing.id || uuid();
                var t = doc.Trabajadores.find(function (w) { return w.Id === id; });
                var isNew = !t;
                if (!t) {
                    t = { Id: id, Nombres: '', Apellidos: '', Identificacion: '', CodigoOcupacion: '', Discapacidad: '', Cuarto: null, Tercero: null, Rdep: null };
                    doc.Trabajadores.push(t);
                }
                t.Nombres = nom.trim();
                t.Apellidos = ape.trim();
                t.Identificacion = ide.trim();
                t.CodigoOcupacion = cod.trim();
                var fromTab = editing.fromTab;
                closeEditor();
                markDirty();
                render();
                if (isNew && fromTab && fromTab !== 'trabajadores') {
                    openDetailEditor(id, fromTab);
                }
                return true;
            } else if (editing.mode === 'detail') {
                var t = doc.Trabajadores.find(function (w) { return w.Id === editing.id; });
                if (!t) { closeEditor(); return true; }
                var d = t[keys[editing.area]] || {};
                var allInputs = box.querySelectorAll('[data-field]');
                allInputs.forEach(function (inp) {
                    var k = inp.getAttribute('data-field');
                    if (k) d[k] = inp.value != null ? String(inp.value).trim() : '';
                });
                if (editing.area === 'cuarto') {
                    d.Region = doc.RegionCuarto || 'SIERRA';
                }
                var calc = result(d, editing.area);
                if (calc != null) d.ValorPagar = (calc).toFixed(2);
                else d.ValorPagar = '';
                t[keys[editing.area]] = d;
                if (d.Discapacidad) t.Discapacidad = d.Discapacidad;
                closeEditor();
                markDirty();
                render();
                return true;
            }
            return true;
        }
        root.querySelectorAll('.ld-tab').forEach(function (button) { button.addEventListener('click', function () { tab = this.getAttribute('data-tab'); render(); }); });
        el('ldAdd').addEventListener('click', function () { openWorkerEditor(''); });
        el('ldFromNomina').addEventListener('click', function () {
            var existentes = {};
            doc.Trabajadores.forEach(function (t) { existentes[String(t.Identificacion || '').trim().toUpperCase()] = true; });
            el('ldNominaRows').innerHTML = nomina.map(function (t) {
                var registrado = !!existentes[String(t.Identificacion || '').trim().toUpperCase()];
                return '<tr><td><input type="checkbox" name="nominaSeleccion" value="' + Number(t.Id) + '" ' + (registrado ? 'disabled' : '') + ' /></td><td>' + esc(t.Identificacion) + '</td><td>' + esc((t.Apellidos + ' ' + t.Nombres).trim()) + '</td><td>' + (registrado ? 'YA REGISTRADO' : 'Disponible') + '</td></tr>';
            }).join('');
            el('ldNominaAll').checked = false;
            el('ldNominaModal').hidden = false;
        });
        el('ldNominaAll').addEventListener('change', function () { var checked = this.checked; el('ldNominaRows').querySelectorAll('input:not(:disabled)').forEach(function (c) { c.checked = checked; }); });
        el('ldNominaClose').addEventListener('click', function () { el('ldNominaModal').hidden = true; });
        el('ldNominaCancel').addEventListener('click', function () { el('ldNominaModal').hidden = true; });
        el('ldRows').addEventListener('click', function (event) {
            var button = event.target.closest('[data-action]'); if (!button || locked) return;
            var act = button.getAttribute('data-action');
            var id = button.getAttribute('data-id'), t = doc.Trabajadores.find(function (w) { return w.Id === id; }); if (!t) return;
            if (act === 'edit-worker') openWorkerEditor(id);
            else if (act === 'edit-detail') {
                var area = button.getAttribute('data-area') || tab;
                openDetailEditor(id, area);
            }
            else if (act === 'clear-tab') {
                var area = button.getAttribute('data-area') || tab;
                if (window.confirm('¿Desea quitar los datos de ' + names[area] + ' de este trabajador?')) {
                    t[keys[area]] = null;
                    markDirty(); render();
                }
            } else if (act === 'delete-worker') {
                if (window.confirm('¿Eliminar definitivamente a este trabajador del cliente?')) {
                    doc.Trabajadores = doc.Trabajadores.filter(function (w) { return w.Id !== id; });
                    markDirty(); render();
                }
            }
        });
        el('ldCloseTop').addEventListener('click', closeEditor);
        el('ldCancel').addEventListener('click', closeEditor);
        el('ldApply').addEventListener('click', applyEditor);
        el('ldEditorBody').addEventListener('input', preview);
        el('ldEditorBody').addEventListener('change', preview);
        el('ldEmployer').addEventListener('input', function (event) { var k = event.target.getAttribute('data-employer'); if (k) { doc[k] = event.target.value; markDirty(); } });
        el('ldAnio').addEventListener('input', function () { doc.Anio = this.value === '' ? 0 : Number(this.value); markDirty(); period(); render(); });
        el('ldRegion').addEventListener('change', function () { doc.RegionCuarto = this.value; markDirty(); period(); render(); });
        el('ldAnio').value = doc.Anio || '';
        el('ldRegion').value = doc.RegionCuarto || '';
        if (locked) { el('ldAnio').disabled = true; el('ldRegion').disabled = true; }
        employer(); period(); render();
        window.decimosAntesDeGuardar = function (finalizar) {
            if (editing && !applyEditor()) return false;
            sync();
            if (finalizar && !window.confirm('¿Finalizar este servicio en el flujo de Análisis?')) return false;
            submitting = true; return true;
        };
        window.decimosAntesDeImportar = function () { if (editing && !applyEditor()) return false; sync(); submitting = true; return true; };
        window.addEventListener('beforeunload', function (event) { if (dirty && !submitting) { event.preventDefault(); event.returnValue = ''; } });
    }());
    </script>
</asp:Content>
