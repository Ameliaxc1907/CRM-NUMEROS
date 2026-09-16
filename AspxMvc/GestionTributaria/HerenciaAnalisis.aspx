<%@ Page Title="An&aacute;lisis - Declaraci&oacute;n de Herencias" Language="C#" MasterPageFile="~/Site1.Master" AutoEventWireup="true" CodeBehind="HerenciaAnalisis.aspx.cs" Inherits="AspxMvc.GestionTributaria.HerenciaAnalisis" MaintainScrollPositionOnPostBack="true" ResponseEncoding="utf-8" %>
<asp:Content ID="Content1" ContentPlaceHolderID="head" runat="server">
    <style>
        #herenciaPage { width:100%;max-width:1580px;margin:10px auto 40px;padding:0 16px;box-sizing:border-box;font-family:'Segoe UI',sans-serif;color:#0f172a;text-align:left; }
        #herenciaPage * { box-sizing:border-box; }
        #herenciaPage .radPreventDecorate { background-image:none!important; }
        #herenciaPage button.radPreventDecorate,#herenciaPage input.h-btn.radPreventDecorate { appearance:none;float:none;position:static;text-indent:0;line-height:normal; }
        #herenciaPage label.radPreventDecorate { width:auto;float:none;position:static;text-indent:0; }
        #herenciaPage .h-btn { min-height:34px!important;height:auto!important;font-family:'Segoe UI',sans-serif!important;font-weight:600!important;line-height:1.3!important;letter-spacing:0!important;text-shadow:none!important;box-shadow:0 1px 3px rgba(2,132,199,.12)!important;transform:none!important;background:#0284c7!important;color:#fff!important;border:1px solid #0369a1!important;border-radius:6px!important;padding:6px 15px!important;font-size:.84rem!important;cursor:pointer;text-decoration:none;display:inline-flex;align-items:center;justify-content:center;gap:6px;transition:background .16s,box-shadow .16s; }
        #herenciaPage .h-btn:hover:not(:disabled) { background:#0369a1!important;box-shadow:0 2px 5px rgba(2,132,199,.22)!important; }
        #herenciaPage .h-btn:disabled { opacity:.5;cursor:default; }
        #herenciaPage .h-btn-secondary { background:#fff!important;color:#0369a1!important;border-color:#bae6fd!important; }
        #herenciaPage .h-btn-secondary:hover:not(:disabled) { background:#f0f9ff!important;border-color:#38bdf8!important; }
        #herenciaPage .h-btn-danger { background:#fee2e2!important;color:#b91c1c!important;border-color:#fca5a5!important;padding:4px 10px!important;min-height:28px!important;font-size:.78rem!important; }
        #herenciaPage .h-btn-danger:hover:not(:disabled) { background:#fecaca!important; }
        #herenciaPage .h-btn-close { background:#0284c7!important;border-color:#0369a1!important;font-weight:700!important;padding:10px 20px!important;font-size:.9rem!important; }
        #herenciaPage .h-header { background:#fff;border:1px solid #cce4f5;border-top:4px solid #0284c7;border-radius:8px;margin-bottom:16px;box-shadow:0 3px 12px rgba(2,132,199,.05);padding:14px 20px;display:flex;justify-content:space-between;gap:14px;flex-wrap:wrap;align-items:center; }
        #herenciaPage h1 { font-size:1.35rem;color:#075985;font-weight:800;margin:0 0 4px; }
        #herenciaPage h2 { font-size:1.05rem;color:#075985;margin:0 0 14px;font-weight:700; }
        #herenciaPage .h-subtitle { color:#0284c7;font-size:.72rem;font-weight:700;letter-spacing:.08em; }
        #herenciaPage .h-note { color:#64748b;font-size:.82rem; }
        #herenciaPage .h-card { background:#fff;border:1px solid #cce4f5;border-radius:8px;margin-bottom:16px;box-shadow:0 2px 8px rgba(2,132,199,.04);overflow:hidden; }
        #herenciaPage .h-card-header { padding:10px 18px;background:linear-gradient(135deg,#f0f9ff 0%,#e0f2fe 100%);border-bottom:1px solid #bae6fd;border-left:4px solid #0284c7;display:flex;align-items:center;justify-content:space-between;gap:12px;flex-wrap:wrap;color:#075985;font-size:.88rem;font-weight:700; }
        #herenciaPage .h-card-body { padding:16px 20px; }
        #herenciaPage .h-client-grid { display:grid;grid-template-columns:2fr 1fr 220px;gap:16px; }
        #herenciaPage .h-client-field { min-width:0;display:flex;flex-direction:column;gap:6px;font-size:.76rem;font-weight:700;color:#475569; }
        #herenciaPage .h-client-value { display:block;min-height:36px;padding:7px 10px;box-sizing:border-box;border:1px solid #e2e8f0;border-radius:5px;background:#f1f5f9;color:#075985;font-size:.88rem;overflow-wrap:anywhere; }
        #herenciaPage .h-client-field select { height:36px;padding:4px 8px;border:1px solid #cbd5e1;border-radius:6px;background:#fff;font-size:.84rem;font-weight:600;color:#075985; }
        #herenciaPage .h-state { border-radius:6px;padding:6px 12px;background:#f0f9ff;color:#075985;font-weight:700;font-size:.82rem;border:1px solid #bae6fd; }
        /* Stepper Navigation */
        #herenciaPage .h-stepper { display:flex;gap:6px;background:#f8fafc;padding:10px 14px;border-bottom:2px solid #e2e8f0;overflow-x:auto; }
        #herenciaPage .h-step-item { flex:1 1 0;min-width:130px;display:flex;align-items:center;gap:10px;padding:9px 12px;background:#fff!important;border:1px solid #cbd5e1!important;border-radius:6px;cursor:pointer;transition:all .18s;text-align:left;position:relative; }
        #herenciaPage .h-step-item:hover { border-color:#0284c7!important;background:#f0f9ff!important; }
        #herenciaPage .h-step-item.active { background:#0284c7!important;border-color:#0369a1!important;box-shadow:0 2px 6px rgba(2,132,199,.25); }
        #herenciaPage .h-step-item.completed { border-color:#7dd3fc!important;background:#f8fafc!important; }
        #herenciaPage .h-step-num { width:24px;height:24px;min-width:24px;border-radius:50%;display:flex;align-items:center;justify-content:center;background:#e2e8f0;color:#475569;font-size:.76rem;font-weight:800; }
        #herenciaPage .h-step-item.active .h-step-num { background:#fff;color:#0284c7; }
        #herenciaPage .h-step-item.completed .h-step-num { background:#e0f2fe;color:#0369a1; }
        #herenciaPage .h-step-text { display:flex;flex-direction:column;min-width:0; }
        #herenciaPage .h-step-title { font-size:.80rem;font-weight:700;color:#334155;line-height:1.2;white-space:nowrap;overflow:hidden;text-overflow:ellipsis; }
        #herenciaPage .h-step-desc { font-size:.68rem;color:#64748b;line-height:1.2;white-space:nowrap;overflow:hidden;text-overflow:ellipsis; }
        #herenciaPage .h-step-item.active .h-step-title { color:#fff; }
        #herenciaPage .h-step-item.active .h-step-desc { color:#e0f2fe; }
        /* Stepper Panels */
        #herenciaPage .h-pane { padding:20px 24px; }
        #herenciaPage .h-pane[hidden] { display:none!important; }
        #herenciaPage .h-pane-intro { margin-bottom:18px;display:flex;justify-content:space-between;align-items:center;gap:14px;flex-wrap:wrap;border-bottom:1px solid #e2e8f0;padding-bottom:12px; }
        #herenciaPage .h-pane-intro h2 { margin:0; }
        /* Modular Category Cards */
        #herenciaPage .h-cat-card { background:#fff;border:1px solid #cce4f5;border-radius:8px;margin-bottom:16px;overflow:hidden;box-shadow:0 1px 4px rgba(2,132,199,.04); }
        #herenciaPage .h-cat-header { padding:10px 16px;background:linear-gradient(135deg,#f8fafc 0%,#f0f9ff 100%);border-bottom:1px solid #e2e8f0;border-left:4px solid #0284c7;display:flex;align-items:center;justify-content:space-between;gap:12px;flex-wrap:wrap; }
        #herenciaPage .h-cat-left { display:flex;align-items:center;gap:10px;flex-wrap:wrap; }
        #herenciaPage .h-cat-badge { background:#0284c7;color:#fff;font-size:.74rem;font-weight:800;padding:3px 8px;border-radius:4px;letter-spacing:.02em; }
        #herenciaPage .h-cat-title { font-size:.88rem;font-weight:700;color:#075985; }
        #herenciaPage .h-cat-right { display:flex;align-items:center;gap:12px;flex-wrap:wrap; }
        #herenciaPage .h-cat-subtotal { font-size:.84rem;font-weight:700;color:#0369a1;background:#e0f2fe;padding:4px 10px;border-radius:5px;border:1px solid #bae6fd; }
        #herenciaPage .h-cat-count { font-size:.76rem;color:#64748b;font-weight:600; }
        #herenciaPage .h-cat-body { padding:12px 16px; }
        /* Tables */
        #herenciaPage .h-table-wrap { overflow-x:auto; }
        #herenciaPage table { width:100%;border-collapse:collapse;font-size:.82rem; }
        #herenciaPage th { background:#f1f5f9;color:#334155;text-align:left;white-space:nowrap;font-size:.76rem;text-transform:uppercase;letter-spacing:.03em;border-bottom:2px solid #cbd5e1!important;padding:9px 10px; }
        #herenciaPage td { padding:9px 10px;border-bottom:1px solid #e2e8f0;color:#1e293b; }
        #herenciaPage .h-money { text-align:right;white-space:nowrap;font-variant-numeric:tabular-nums;font-weight:600; }
        #herenciaPage .h-quota { text-align:center;white-space:nowrap; }
        #herenciaPage tbody tr:hover { background:#f8fafc; }
        #herenciaPage td:last-child { white-space:nowrap; }
        #herenciaPage td .h-btn + .h-btn { margin-left:6px; }
        #herenciaPage .h-empty-state { text-align:center;padding:24px 16px;color:#64748b;font-size:.82rem;background:#f8fafc;border-radius:6px;border:1px dashed #cbd5e1; }
        /* Forms and Inputs */
        #herenciaPage .h-data-block { background:#f8fafc;border:1px solid #e2e8f0;border-radius:8px;padding:16px;margin-bottom:14px; }
        #herenciaPage .h-data-block h3 { margin:0 0 12px;color:#075985;font-size:.84rem;font-weight:700; }
        #herenciaPage .h-data-row { display:grid;grid-template-columns:repeat(2,minmax(0,1fr));gap:14px; }
        #herenciaPage .h-field { display:flex;flex-direction:column;gap:5px;font-size:.80rem;font-weight:600;color:#334155; }
        #herenciaPage .h-field-wide { grid-column:1 / -1; }
        #herenciaPage input:not([type=checkbox]),#herenciaPage select { border:1px solid #cbd5e1;border-radius:6px;padding:7px 10px;font:inherit;font-size:.84rem;min-width:0;background:#fff;height:36px; }
        #herenciaPage input[readonly] { background:#f1f5f9;color:#334155; }
        #herenciaPage input:focus-visible,#herenciaPage select:focus-visible,#herenciaPage button:focus-visible { outline:2px solid #0284c7;outline-offset:2px; }
        /* Multi Picker */
        #herenciaPage .h-multi-picker { min-width:0;border:1px solid #cbd5e1;border-radius:6px;background:#fff;position:relative; }
        #herenciaPage .h-multi-picker > summary { display:block;margin:0;padding:8px 30px 8px 10px;border:0;border-radius:6px;background:#fff;color:#334155;font-size:.84rem;font-weight:400;overflow-wrap:anywhere;position:relative;cursor:pointer; }
        #herenciaPage .h-multi-picker > summary::after { content:'\2304';position:absolute;right:12px;top:6px;color:#0284c7;font-size:1.1rem; }
        #herenciaPage .h-multi-picker > summary::-webkit-details-marker { display:none; }
        #herenciaPage .h-multi-picker[open] > summary { margin:0;border-bottom:1px solid #e2e8f0;border-radius:6px 6px 0 0; }
        #herenciaPage .h-choice-list { display:grid;gap:4px;padding:8px;max-height:220px;overflow:auto;position:absolute;top:100%;left:-1px;right:-1px;z-index:20;background:#fff;border:1px solid #cbd5e1;border-radius:0 0 6px 6px;box-shadow:0 8px 20px rgba(15,23,42,.12); }
        #herenciaPage .h-choice { display:flex!important;align-items:center;gap:8px;padding:6px!important;margin:0!important;border-radius:4px;font-size:.82rem!important;color:#334155;cursor:pointer; }
        #herenciaPage .h-choice:hover { background:#f0f9ff; }
        #herenciaPage .h-choice input[type=checkbox] { width:16px!important;height:16px!important;min-height:16px!important;flex:0 0 16px;margin:0!important;accent-color:#0284c7; }
        /* Summary Banner in Steps */
        #herenciaPage .h-summary-banner { display:flex;justify-content:space-between;align-items:center;padding:12px 18px;background:#f0f9ff;border:1px solid #bae6fd;border-radius:8px;margin-top:16px;font-weight:700;color:#075985;font-size:.88rem;flex-wrap:wrap;gap:10px; }
        #herenciaPage .h-summary-amount { font-size:1.05rem;color:#0284c7;font-variant-numeric:tabular-nums; }
        /* Stepper Bottom Navigation */
        #herenciaPage .h-stepper-footer { display:flex;justify-content:space-between;align-items:center;gap:12px;flex-wrap:wrap;margin-top:24px;padding-top:16px;border-top:1px solid #e2e8f0; }
        #herenciaPage .h-footer-center { display:flex;gap:8px;align-items:center; }
        /* Step 5: Liquidacion Table */
        #herenciaPage .h-liq-table { width:100%;border-collapse:collapse;border:1px solid #cce4f5;border-radius:8px;overflow:hidden;background:#fff;margin-bottom:16px; }
        #herenciaPage .h-liq-table td { padding:11px 16px;border-bottom:1px solid #e2e8f0;font-size:.86rem; }
        #herenciaPage .h-liq-table tr:hover { background:#f8fafc; }
        #herenciaPage .h-liq-op { width:36px;font-weight:800;color:#0284c7;text-align:center;font-size:1.1rem; }
        #herenciaPage .h-liq-desc { font-weight:600;color:#334155; }
        #herenciaPage .h-liq-code { font-size:.74rem;background:#e0f2fe;color:#0369a1;padding:2px 6px;border-radius:4px;font-weight:700;margin-left:6px; }
        #herenciaPage .h-liq-val { text-align:right;font-weight:700;color:#075985;font-family:ui-monospace,monospace;font-size:.95rem; }
        #herenciaPage .h-liq-highlight { background:#f0f9ff;border-top:2px solid #0284c7;border-bottom:2px solid #0284c7; }
        #herenciaPage .h-liq-highlight td { font-weight:800;font-size:.92rem;color:#075985; }
        #herenciaPage .h-liq-total { background:#e0f2fe;border-top:2px solid #0284c7; }
        #herenciaPage .h-liq-total td { font-weight:800;font-size:1.02rem;color:#0369a1; }
        /* Step 6: Executive Summary */
        #herenciaPage .h-resumen-grid { display:grid;grid-template-columns:repeat(auto-fit,minmax(320px,1fr));gap:16px;margin-bottom:16px; }
        #herenciaPage .h-resumen-card { background:#fff;border:1px solid #cce4f5;border-radius:8px;box-shadow:0 2px 6px rgba(2,132,199,.04);overflow:hidden;display:flex;flex-direction:column; }
        #herenciaPage .h-resumen-card-header { padding:10px 14px;background:#f8fafc;border-bottom:1px solid #e2e8f0;display:flex;justify-content:space-between;align-items:center;gap:10px;font-weight:700;color:#075985;font-size:.84rem; }
        #herenciaPage .h-resumen-card-body { padding:14px;flex:1 1 auto;font-size:.82rem;color:#334155;line-height:1.5; }
        #herenciaPage .h-resumen-row { display:flex;justify-content:space-between;padding:4px 0;border-bottom:1px dashed #e2e8f0; }
        #herenciaPage .h-resumen-row:last-child { border-bottom:none;font-weight:700;color:#075985;padding-top:8px; }
        /* Step 7: SRI Confirmation */
        #herenciaPage .h-sri-card { background:#fff;border:1px solid #cce4f5;border-top:4px solid #0284c7;border-radius:8px;padding:20px;margin-bottom:16px;box-shadow:0 2px 8px rgba(2,132,199,.05); }
        #herenciaPage .h-sri-check { display:flex;align-items:center;gap:10px;font-size:.92rem;font-weight:700;color:#075985;cursor:pointer;margin-bottom:14px; }
        #herenciaPage .h-sri-check input[type=checkbox] { width:18px!important;height:18px!important;accent-color:#0284c7; }
        /* Modal Dialog */
        #herenciaPage dialog { width:min(820px,calc(100vw - 32px));max-height:90vh;overflow:auto;border:1px solid #cce4f5;border-top:4px solid #0284c7;border-radius:8px;padding:0;color:#0f172a;box-shadow:0 12px 32px rgba(15,23,42,.22); }
        #herenciaPage dialog::backdrop { background:rgba(15,23,42,.5);backdrop-filter:blur(2px); }
        #herenciaPage .h-dialog-title { display:flex;align-items:center;justify-content:space-between;gap:12px;padding:12px 18px;background:linear-gradient(135deg,#f0f9ff,#e0f2fe);border-bottom:1px solid #bae6fd; }
        #herenciaPage .h-dialog-title h2 { margin:0;font-size:1.02rem; }
        #herenciaPage .h-dialog-body { padding:18px; }
        #herenciaPage .h-dialog-footer { display:flex;justify-content:flex-end;gap:8px;border-top:1px solid #e2e8f0;padding-top:14px;margin-top:16px;flex-wrap:wrap; }
        /* Responsive */
        @media(max-width:1050px) {
            #herenciaPage .h-client-grid { grid-template-columns:1fr 1fr; }
            #herenciaPage .h-client-grid > div:first-child { grid-column:1 / -1; }
            #herenciaPage .h-stepper { flex-wrap:wrap; }
            #herenciaPage .h-step-item { flex:1 1 28%;min-width:140px; }
        }
        @media(max-width:720px) {
            #herenciaPage { padding:0 8px; }
            #herenciaPage .h-client-grid { grid-template-columns:1fr; }
            #herenciaPage .h-data-row { grid-template-columns:1fr; }
            #herenciaPage .h-pane { padding:14px; }
            #herenciaPage .h-step-item { flex:1 1 45%; }
            #herenciaPage .h-stepper-footer { flex-direction:column;align-items:stretch; }
            #herenciaPage .h-stepper-footer button { width:100%; }
        }
        #herenciaPage [hidden] { display:none!important; }
        #herenciaPage .alert:empty { display:none; }
    </style>
</asp:Content>
<asp:Content ID="Content2" ContentPlaceHolderID="MainContent" runat="server">
    <div class="herencia-page" id="herenciaPage">
        <asp:HiddenField ID="hfDocumento" runat="server" />
        <asp:HiddenField ID="hfConfiguracion" runat="server" />
        <asp:HiddenField ID="hfSoloLectura" runat="server" Value="1" />
        <input type="hidden" id="hTabActiva" name="herenciaTab" value="<%= Server.HtmlEncode(Request.Form["herenciaTab"] ?? "1") %>" />

        <!-- Header -->
        <div class="h-header">
            <div>
                <span class="h-subtitle">GESTI&Oacute;N DE PROCESOS &middot; FLUJO DE AN&Aacute;LISIS</span>
                <h1>Declaraci&oacute;n de Herencias y Donaciones</h1>
                <div class="h-note">Estructura oficial Formulario 108 SRI &middot; Registro por etapas, deducciones, exenciones y liquidaci&oacute;n del impuesto.</div>
            </div>
            <div class="h-actions" style="display:flex;gap:8px;align-items:center;">
                <a class="h-btn h-btn-secondary" href="PrincipalFlujo.aspx">
                    <svg width="14" height="14" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2.2" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true"><path d="M19 12H5m7 7-7-7 7-7"/></svg>Volver a Bandeja
                </a>
                <asp:Button ID="btnGuardar" runat="server" Text="Guardar Avance" CssClass="h-btn h-btn-secondary radPreventDecorate" OnClick="btnGuardar_Click" OnClientClick="return window.herenciaPreparar(false);" />
            </div>
        </div>

        <asp:Label ID="lblMensaje" runat="server" role="status" />

        <!-- Parametros Principales -->
        <div class="h-card">
            <div class="h-card-header">
                <span>Par&aacute;metros de la Declaraci&oacute;n</span>
                <span>Servicio Flujo: #<asp:Label ID="lblVenta" runat="server" /></span>
            </div>
            <div class="h-card-body">
                <div class="h-client-grid">
                    <div class="h-client-field">
                        <span>RAZ&Oacute;N SOCIAL / NOMBRES DEL CLIENTE</span>
                        <asp:Label ID="lblCliente" runat="server" CssClass="h-client-value" />
                    </div>
                    <div class="h-client-field">
                        <span>IDENTIFICACI&Oacute;N DEL CLIENTE</span>
                        <asp:Label ID="lblRuc" runat="server" CssClass="h-client-value" />
                    </div>
                    <label class="h-client-field radPreventDecorate" for="hModalidad">
                        <span>MODALIDAD DEL ACTO</span>
                        <select class="radPreventDecorate" id="hModalidad" aria-label="Modalidad">
                            <option value="HERENCIA">HERENCIA O LEGADO</option>
                            <option value="DONACION">DONACI&Oacute;N (ENTRE VIVOS)</option>
                        </select>
                    </label>
                </div>
            </div>
        </div>

        <!-- Stepper Workspace -->
        <div class="h-card" id="herenciaWorkspace" style="border-top:4px solid #0284c7">
            <div class="h-card-header" style="background:#fff;border-bottom:1px solid #e2e8f0;padding:12px 18px">
                <h2 style="margin:0;font-size:1.05rem">Ficha de Declaraci&oacute;n SRI &mdash; Proceso Guiado</h2>
                <asp:Label ID="lblEstado" runat="server" CssClass="h-state" />
            </div>

            <!-- Horizontal Stepper Bar (7 Steps) -->
            <nav class="h-stepper" aria-label="Pasos de la declaraci&oacute;n">
                <button type="button" class="h-step-item radPreventDecorate active" data-step="1">
                    <span class="h-step-num">1</span>
                    <div class="h-step-text">
                        <span class="h-step-title">Datos Generales</span>
                        <span class="h-step-desc" id="hStepDesc1">Causante y Hecho</span>
                    </div>
                </button>
                <button type="button" class="h-step-item radPreventDecorate" data-step="2">
                    <span class="h-step-num">2</span>
                    <div class="h-step-text">
                        <span class="h-step-title">Bienes y Derechos</span>
                        <span class="h-step-desc">Casilleros 331&ndash;336</span>
                    </div>
                </button>
                <button type="button" class="h-step-item radPreventDecorate" data-step="3">
                    <span class="h-step-num">3</span>
                    <div class="h-step-text">
                        <span class="h-step-title">Deducciones</span>
                        <span class="h-step-desc">Casilleros 431&ndash;432</span>
                    </div>
                </button>
                <button type="button" class="h-step-item radPreventDecorate" data-step="4">
                    <span class="h-step-num">4</span>
                    <div class="h-step-text">
                        <span class="h-step-title">Exenciones</span>
                        <span class="h-step-desc">Leyes especiales</span>
                    </div>
                </button>
                <button type="button" class="h-step-item radPreventDecorate" data-step="5">
                    <span class="h-step-num">5</span>
                    <div class="h-step-text">
                        <span class="h-step-title">Liquidaci&oacute;n</span>
                        <span class="h-step-desc">C&aacute;lculo Impuesto SRI</span>
                    </div>
                </button>
                <button type="button" class="h-step-item radPreventDecorate" data-step="6">
                    <span class="h-step-num">6</span>
                    <div class="h-step-text">
                        <span class="h-step-title">Resumen</span>
                        <span class="h-step-desc">Revisi&oacute;n general</span>
                    </div>
                </button>
                <button type="button" class="h-step-item radPreventDecorate" data-step="7">
                    <span class="h-step-num">7</span>
                    <div class="h-step-text">
                        <span class="h-step-title">Confirmaci&oacute;n SRI</span>
                        <span class="h-step-desc">Comprobante y Cierre</span>
                    </div>
                </button>
            </nav>

            <!-- PASO 1: DATOS GENERALES -->
            <section id="hPane1" class="h-pane" data-step-pane="1">
                <div class="h-pane-intro">
                    <div>
                        <h2 id="hDatosTitulo">Paso 1: Datos del Causante y del Acto</h2>
                        <span class="h-note">Informaci&oacute;n identificativa, fechas que determinan el ejercicio fiscal y condiciones del beneficiario.</span>
                    </div>
                </div>
                <div id="hDatosContenedor"></div>
                <div class="h-stepper-footer">
                    <div></div>
                    <div class="h-footer-center">
                        <button type="button" class="h-btn h-btn-secondary radPreventDecorate btnGuardarAvance">
                            <svg width="14" height="14" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2.2" stroke-linecap="round" stroke-linejoin="round"><path d="M19 21H5a2 2 0 0 1-2-2V5a2 2 0 0 1 2-2h11l5 5v11a2 2 0 0 1-2 2z"/><polyline points="17 21 17 13 7 13 7 21"/><polyline points="7 3 7 8 15 8"/></svg>Guardar Avance
                        </button>
                    </div>
                    <button type="button" class="h-btn radPreventDecorate" data-goto-step="2">
                        Siguiente: Bienes y Derechos <svg width="14" height="14" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2.2" stroke-linecap="round" stroke-linejoin="round"><path d="m9 18 6-6-6-6"/></svg>
                    </button>
                </div>
            </section>

            <!-- PASO 2: BIENES Y DERECHOS (INGRESOS 331 a 336) -->
            <section id="hPane2" class="h-pane" data-step-pane="2" hidden>
                <div class="h-pane-intro">
                    <div>
                        <h2>Paso 2: Bienes y Derechos Transmitidos (Ingresos)</h2>
                        <span class="h-note">Casilleros 331 a 336 del Formulario 108 SRI. Registre los bienes, veh&iacute;culos, inmuebles y derechos con su porcentaje de cuota.</span>
                    </div>
                </div>
                <div id="hIngresosCards"></div>
                <div class="h-summary-banner">
                    <span>Total Porci&oacute;n de Bienes y Derechos (Casilleros 331 al 336):</span>
                    <span class="h-summary-amount" id="hTotalIngresos">$0.00</span>
                </div>
                <div class="h-stepper-footer">
                    <button type="button" class="h-btn h-btn-secondary radPreventDecorate" data-goto-step="1">
                        <svg width="14" height="14" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2.2" stroke-linecap="round" stroke-linejoin="round"><path d="m15 18-6-6 6-6"/></svg>Anterior: Datos Generales
                    </button>
                    <div class="h-footer-center">
                        <button type="button" class="h-btn h-btn-secondary radPreventDecorate btnGuardarAvance">
                            <svg width="14" height="14" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2.2" stroke-linecap="round" stroke-linejoin="round"><path d="M19 21H5a2 2 0 0 1-2-2V5a2 2 0 0 1 2-2h11l5 5v11a2 2 0 0 1-2 2z"/><polyline points="17 21 17 13 7 13 7 21"/><polyline points="7 3 7 8 15 8"/></svg>Guardar Avance
                        </button>
                    </div>
                    <button type="button" class="h-btn radPreventDecorate" data-goto-step="3">
                        Siguiente: Deducciones <svg width="14" height="14" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2.2" stroke-linecap="round" stroke-linejoin="round"><path d="m9 18 6-6-6-6"/></svg>
                    </button>
                </div>
            </section>

            <!-- PASO 3: DEDUCCIONES (431 y 432) -->
            <section id="hPane3" class="h-pane" data-step-pane="3" hidden>
                <div class="h-pane-intro">
                    <div>
                        <h2>Paso 3: Gastos y Deudas Deducibles</h2>
                        <span class="h-note">Casilleros 431 y 432 del Formulario 108 SRI. Aplica &uacute;nicamente para sucesiones por causa de muerte (Herencias y Legados).</span>
                    </div>
                </div>
                <div id="hDeduccionesDonacionAviso" class="h-card" style="border-left:4px solid #0284c7;background:#f0f9ff" hidden>
                    <div class="h-card-body" style="padding:14px 18px">
                        <strong style="color:#075985;display:block;margin-bottom:6px">Deducciones No Aplicables a Donaciones</strong>
                        <span class="h-note" style="color:#0369a1">
                            De acuerdo con el Art. 36 de la Ley de R&eacute;gimen Tributario Interno (LRTI) y la normativa del Formulario 108 SRI, los gastos de &uacute;ltima enfermedad, funerales y deudas hereditarias aplican exclusivamente a las sucesiones por causa de muerte. En las donaciones entre vivos no aplican deducciones hereditarias.
                        </span>
                    </div>
                </div>
                <div id="hDeduccionesCards"></div>
                <div class="h-data-block" id="hBlockDeudaExt" style="margin-top:14px">
                    <h3>Informaci&oacute;n Complementaria del Exterior</h3>
                    <div id="hInfoDeudas"></div>
                </div>
                <div class="h-summary-banner" id="hBannerDeducibles">
                    <span>Total Monto Deducible (Casilleros 431 y 432):</span>
                    <span class="h-summary-amount" id="hTotalDeducibles">$0.00</span>
                </div>
                <div class="h-stepper-footer">
                    <button type="button" class="h-btn h-btn-secondary radPreventDecorate" data-goto-step="2">
                        <svg width="14" height="14" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2.2" stroke-linecap="round" stroke-linejoin="round"><path d="m15 18-6-6 6-6"/></svg>Anterior: Bienes y Derechos
                    </button>
                    <div class="h-footer-center">
                        <button type="button" class="h-btn h-btn-secondary radPreventDecorate btnGuardarAvance">
                            <svg width="14" height="14" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2.2" stroke-linecap="round" stroke-linejoin="round"><path d="M19 21H5a2 2 0 0 1-2-2V5a2 2 0 0 1 2-2h11l5 5v11a2 2 0 0 1-2 2z"/><polyline points="17 21 17 13 7 13 7 21"/><polyline points="7 3 7 8 15 8"/></svg>Guardar Avance
                        </button>
                    </div>
                    <button type="button" class="h-btn radPreventDecorate" data-goto-step="4">
                        Siguiente: Exenciones <svg width="14" height="14" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2.2" stroke-linecap="round" stroke-linejoin="round"><path d="m9 18 6-6-6-6"/></svg>
                    </button>
                </div>
            </section>

            <!-- PASO 4: EXENCIONES Y REBAJAS (EX) -->
            <section id="hPane4" class="h-pane" data-step-pane="4" hidden>
                <div class="h-pane-intro">
                    <div>
                        <h2>Paso 4: Exenciones y Exoneraciones Especiales</h2>
                        <span class="h-note">Casillero EX del Formulario 108 SRI para exoneraciones amparadas en leyes especiales con Registro Oficial.</span>
                    </div>
                </div>
                <div id="hExencionesCards"></div>
                <div class="h-data-block" style="margin-top:14px">
                    <h3>Informaci&oacute;n Complementaria del Exterior</h3>
                    <div id="hInfoIngresos"></div>
                </div>
                <div class="h-summary-banner">
                    <span>Total Exoneraciones por Leyes Especiales:</span>
                    <span class="h-summary-amount" id="hTotalExenciones">$0.00</span>
                </div>
                <div class="h-stepper-footer">
                    <button type="button" class="h-btn h-btn-secondary radPreventDecorate" data-goto-step="3">
                        <svg width="14" height="14" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2.2" stroke-linecap="round" stroke-linejoin="round"><path d="m15 18-6-6 6-6"/></svg>Anterior: Deducciones
                    </button>
                    <div class="h-footer-center">
                        <button type="button" class="h-btn h-btn-secondary radPreventDecorate btnGuardarAvance">
                            <svg width="14" height="14" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2.2" stroke-linecap="round" stroke-linejoin="round"><path d="M19 21H5a2 2 0 0 1-2-2V5a2 2 0 0 1 2-2h11l5 5v11a2 2 0 0 1-2 2z"/><polyline points="17 21 17 13 7 13 7 21"/><polyline points="7 3 7 8 15 8"/></svg>Guardar Avance
                        </button>
                    </div>
                    <button type="button" class="h-btn radPreventDecorate" data-goto-step="5">
                        Siguiente: Liquidaci&oacute;n <svg width="14" height="14" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2.2" stroke-linecap="round" stroke-linejoin="round"><path d="m9 18 6-6-6-6"/></svg>
                    </button>
                </div>
            </section>

            <!-- PASO 5: LIQUIDACION DEL IMPUESTO -->
            <section id="hPane5" class="h-pane" data-step-pane="5" hidden>
                <div class="h-pane-intro">
                    <div>
                        <h2>Paso 5: Liquidaci&oacute;n del Impuesto a la Renta SRI</h2>
                        <span class="h-note">Determinaci&oacute;n de la base gravada y aplicaci&oacute;n de la tabla progresiva vigente (Art. 36 LRTI).</span>
                    </div>
                </div>
                <table class="h-liq-table" aria-label="Liquidaci&oacute;n tributaria">
                    <tbody>
                        <tr>
                            <td class="h-liq-op">+</td>
                            <td class="h-liq-desc">Total Porci&oacute;n de Bienes y Derechos Transmitidos <span class="h-liq-code">Casilleros 331&ndash;336</span></td>
                            <td class="h-liq-val" id="hLiqIngresos">$0.00</td>
                        </tr>
                        <tr>
                            <td class="h-liq-op">&minus;</td>
                            <td class="h-liq-desc">Total Gastos y Deudas Deducibles <span class="h-liq-code">Casilleros 431&ndash;432</span></td>
                            <td class="h-liq-val" id="hLiqDeducibles">$0.00</td>
                        </tr>
                        <tr>
                            <td class="h-liq-op">&minus;</td>
                            <td class="h-liq-desc">Total Exoneraciones por Leyes Especiales <span class="h-liq-code">Casillero EX</span></td>
                            <td class="h-liq-val" id="hLiqExenciones">$0.00</td>
                        </tr>
                        <tr class="h-liq-highlight">
                            <td class="h-liq-op">=</td>
                            <td class="h-liq-desc">Base Imponible Gravada <span class="h-liq-code">Casillero 631</span></td>
                            <td class="h-liq-val" id="hLiqBase">$0.00</td>
                        </tr>
                        <tr>
                            <td class="h-liq-op"></td>
                            <td class="h-liq-desc">Impuesto a la Renta Calculado (seg&uacute;n tabla progresiva SRI) <span class="h-liq-code">Casillero 632</span></td>
                            <td class="h-liq-val" id="hLiqImpuesto">$0.00</td>
                        </tr>
                        <tr>
                            <td class="h-liq-op">&minus;</td>
                            <td class="h-liq-desc">Reducci&oacute;n por Parentesco en Primer Grado o C&oacute;nyuge (50%) <span class="h-liq-code">Casillero 635</span></td>
                            <td class="h-liq-val" id="hLiqReduccion">$0.00</td>
                        </tr>
                        <tr class="h-liq-total">
                            <td class="h-liq-op">=</td>
                            <td class="h-liq-desc">Impuesto a la Renta Causado a Pagar <span class="h-liq-code">Casillero 699</span></td>
                            <td class="h-liq-val" id="hLiqCausado">$0.00</td>
                        </tr>
                    </tbody>
                </table>
                <div id="hAvisoCalculo" class="h-note" style="padding:10px 14px;background:#f8fafc;border-left:3px solid #0284c7;border-radius:4px" role="status"></div>
                <div class="h-stepper-footer">
                    <button type="button" class="h-btn h-btn-secondary radPreventDecorate" data-goto-step="4">
                        <svg width="14" height="14" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2.2" stroke-linecap="round" stroke-linejoin="round"><path d="m15 18-6-6 6-6"/></svg>Anterior: Exenciones
                    </button>
                    <div class="h-footer-center">
                        <button type="button" class="h-btn h-btn-secondary radPreventDecorate btnGuardarAvance">
                            <svg width="14" height="14" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2.2" stroke-linecap="round" stroke-linejoin="round"><path d="M19 21H5a2 2 0 0 1-2-2V5a2 2 0 0 1 2-2h11l5 5v11a2 2 0 0 1-2 2z"/><polyline points="17 21 17 13 7 13 7 21"/><polyline points="7 3 7 8 15 8"/></svg>Guardar Avance
                        </button>
                    </div>
                    <button type="button" class="h-btn radPreventDecorate" data-goto-step="6">
                        Siguiente: Resumen Ejecutivo <svg width="14" height="14" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2.2" stroke-linecap="round" stroke-linejoin="round"><path d="m9 18 6-6-6-6"/></svg>
                    </button>
                </div>
            </section>

            <!-- PASO 6: RESUMEN EJECUTIVO -->
            <section id="hPane6" class="h-pane" data-step-pane="6" hidden>
                <div class="h-pane-intro">
                    <div>
                        <h2>Paso 6: Resumen Ejecutivo de la Declaraci&oacute;n</h2>
                        <span class="h-note">Verifique todos los rubros consolidados antes de proceder a la confirmaci&oacute;n de la declaraci&oacute;n SRI.</span>
                    </div>
                </div>
                <div class="h-resumen-grid" id="hResumenContenedor"></div>
                <div class="h-stepper-footer">
                    <button type="button" class="h-btn h-btn-secondary radPreventDecorate" data-goto-step="5">
                        <svg width="14" height="14" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2.2" stroke-linecap="round" stroke-linejoin="round"><path d="m15 18-6-6 6-6"/></svg>Anterior: Liquidaci&oacute;n
                    </button>
                    <div class="h-footer-center">
                        <button type="button" class="h-btn h-btn-secondary radPreventDecorate btnGuardarAvance">
                            <svg width="14" height="14" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2.2" stroke-linecap="round" stroke-linejoin="round"><path d="M19 21H5a2 2 0 0 1-2-2V5a2 2 0 0 1 2-2h11l5 5v11a2 2 0 0 1-2 2z"/><polyline points="17 21 17 13 7 13 7 21"/><polyline points="7 3 7 8 15 8"/></svg>Guardar Avance
                        </button>
                    </div>
                    <button type="button" class="h-btn radPreventDecorate" data-goto-step="7">
                        Continuar a Confirmaci&oacute;n SRI <svg width="14" height="14" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2.2" stroke-linecap="round" stroke-linejoin="round"><path d="m9 18 6-6-6-6"/></svg>
                    </button>
                </div>
            </section>

            <!-- PASO 7: CONFIRMACION Y CIERRE SRI -->
            <section id="hPane7" class="h-pane" data-step-pane="7" hidden>
                <div class="h-pane-intro">
                    <div>
                        <h2>Paso 7: Confirmaci&oacute;n de Declaraci&oacute;n en el SRI y Cierre</h2>
                        <span class="h-note">Registro del comprobante oficial presentado en el portal del SRI para finalizar el servicio y avanzar el proceso en el flujo.</span>
                    </div>
                </div>
                <div class="h-sri-card">
                    <label class="h-sri-check radPreventDecorate" for="hDeclarado">
                        <input class="radPreventDecorate" type="checkbox" id="hDeclarado" /> Confirmo que la declaraci&oacute;n fue realizada formalmente en el SRI
                    </label>
                    <div id="hSriCampos" hidden style="margin-top:14px">
                        <div class="h-data-row">
                            <label class="h-field radPreventDecorate" for="hFechaSri">
                                <span>Fecha de declaraci&oacute;n en el SRI</span>
                                <input class="radPreventDecorate" type="date" id="hFechaSri" />
                            </label>
                            <label class="h-field radPreventDecorate" for="hComprobanteSri">
                                <span>N&uacute;mero de declaraci&oacute;n / comprobante SRI</span>
                                <input class="radPreventDecorate" type="text" id="hComprobanteSri" maxlength="500" placeholder="Ej: 1081234567890" />
                            </label>
                        </div>
                    </div>
                    <p class="h-note" style="margin-top:12px">
                        Registre el n&uacute;mero de comprobante emitido por el SRI tras la presentaci&oacute;n del Formulario 108. Esta pantalla almacena la constancia y no realiza env&iacute;os directos al portal del SRI.
                    </p>
                </div>
                <div class="h-card" style="border-top:4px solid #0284c7">
                    <div class="h-card-header">Finalizaci&oacute;n y Avance del Servicio</div>
                    <div class="h-card-body" style="display:flex;align-items:center;justify-content:space-between;gap:16px;flex-wrap:wrap">
                        <div>
                            <strong>Avanzar Proceso en el Flujo de An&aacute;lisis</strong>
                            <p class="h-note" style="margin:4px 0 0">
                                Al presionar finalizar, se validar&aacute; la declaraci&oacute;n del SRI y se avanzar&aacute; el estado de la venta al siguiente paso del CRM.
                            </p>
                        </div>
                        <asp:Button ID="btnFinalizar" runat="server" Text="Finalizar Servicio y Avanzar Proceso" CssClass="h-btn h-btn-close radPreventDecorate" OnClick="btnFinalizar_Click" OnClientClick="return window.herenciaPreparar(true);" />
                    </div>
                </div>
                <div class="h-stepper-footer">
                    <button type="button" class="h-btn h-btn-secondary radPreventDecorate" data-goto-step="6">
                        <svg width="14" height="14" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2.2" stroke-linecap="round" stroke-linejoin="round"><path d="m15 18-6-6 6-6"/></svg>Anterior: Resumen Ejecutivo
                    </button>
                    <div class="h-footer-center">
                        <button type="button" class="h-btn h-btn-secondary radPreventDecorate btnGuardarAvance">
                            <svg width="14" height="14" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2.2" stroke-linecap="round" stroke-linejoin="round"><path d="M19 21H5a2 2 0 0 1-2-2V5a2 2 0 0 1 2-2h11l5 5v11a2 2 0 0 1-2 2z"/><polyline points="17 21 17 13 7 13 7 21"/><polyline points="7 3 7 8 15 8"/></svg>Guardar Avance
                        </button>
                    </div>
                    <div></div>
                </div>
            </section>
        </div>

        <!-- Modal Dialog for Table Items -->
        <dialog id="hDialogo" aria-labelledby="hDialogoTitulo">
            <div class="h-dialog-title">
                <h2 id="hDialogoTitulo">Registro</h2>
                <span class="h-subtitle">FORMULARIO 108 SRI</span>
            </div>
            <div class="h-dialog-body">
                <div class="h-data-row" id="hFilaCampos"></div>
                <p id="hFilaError" class="alert alert-danger" role="alert" hidden style="margin-top:12px"></p>
                <p id="hFilaAyuda" class="h-field-help" style="margin-top:10px">
                    Puede marcar varios tipos en un mismo registro. El valor total y la cuota corresponden al conjunto seleccionado; para valores separados, agregue otro registro.
                </p>
                <div class="h-dialog-footer">
                    <button type="button" id="hFilaCancelar" class="h-btn h-btn-secondary radPreventDecorate">Cancelar</button>
                    <button type="button" id="hFilaGuardarOtro" class="h-btn h-btn-secondary radPreventDecorate">Guardar y agregar otro</button>
                    <button type="button" id="hFilaGuardar" class="h-btn radPreventDecorate">Guardar registro</button>
                </div>
            </div>
        </dialog>
    </div>

    <script>
    (function () {
        'use strict';
        try {
            var root = document.getElementById('herenciaPage');
            if (!root) return;
            var payload = document.getElementById('<%= hfDocumento.ClientID %>');
            var hfCfg = document.getElementById('<%= hfConfiguracion.ClientID %>');
            var config = JSON.parse((hfCfg && hfCfg.value) ? hfCfg.value : '{}');
            if (!config.Campos || !config.Campos.length) return;
            var hfReadOnly = document.getElementById('<%= hfSoloLectura.ClientID %>');
            var readOnly = hfReadOnly ? (hfReadOnly.value === '1') : true;

            var doc;
            try { doc = JSON.parse((payload && payload.value) ? payload.value : '{}'); } catch (_) { doc = {}; }
            doc.Datos = doc.Datos || {};
            doc.Tablas = doc.Tablas || {};
            doc.Modalidad = doc.Modalidad || 'HERENCIA';
            doc.PasoActual = doc.PasoActual || 1;

            var byId = function (id) { return document.getElementById(id); };
            var money = function (value) { return value == null ? 'Pendiente' : '$' + Number(value).toLocaleString('es-EC', { minimumFractionDigits: 2, maximumFractionDigits: 2 }); };
            var numeric = function (field) { return field && (field.Tipo === 'money' || field.Tipo === 'percent' || field.Tipo === 'integer'); };
            var pad2 = function (n) { return (n < 10 ? '0' : '') + n; };
            var today = new Date();
            var maxDate = today.getFullYear() + '-' + pad2(today.getMonth() + 1) + '-' + pad2(today.getDate());

            var dirty = false, editing = null;

            function element(tag, text, className) {
                var e = document.createElement(tag);
                if (text != null) e.textContent = text;
                if (className) e.className = className;
                if (tag === 'button' || tag === 'input' || tag === 'select' || tag === 'label') {
                    e.className = (e.className ? e.className + ' ' : '') + 'radPreventDecorate';
                }
                return e;
            }

            function clearChildren(el) {
                if (!el) return;
                while (el.firstChild) { el.removeChild(el.firstChild); }
            }

            function selectedValues(value) {
                if (!value) return [];
                if (value.trim().indexOf('[') === 0) {
                    try { var values = JSON.parse(value); return Array.isArray(values) ? values : []; } catch (_) { return []; }
                }
                return [value];
            }

            // Fast lookup for Campos
            var camposMap = {};
            for (var i = 0; i < config.Campos.length; i++) {
                camposMap[config.Campos[i].Nombre] = config.Campos[i];
            }

            /* Multi-picker dropdown handler */
            root.addEventListener('click', function (event) {
                var openPickers = root.querySelectorAll('.h-multi-picker[open]');
                for (var p = 0; p < openPickers.length; p++) {
                    if (!openPickers[p].contains(event.target)) openPickers[p].open = false;
                }
            });

            root.addEventListener('keydown', function (event) {
                if (event.key !== 'Escape') return;
                var openPickers = root.querySelectorAll('.h-multi-picker[open]');
                if (openPickers.length) {
                    event.preventDefault(); event.stopPropagation();
                    for (var p = 0; p < openPickers.length; p++) {
                        openPickers[p].open = false;
                        var sum = openPickers[p].querySelector('summary');
                        if (sum) sum.focus();
                    }
                }
            });

            /* Field control builder */
            function fieldControl(field, value, parent, prefix) {
                var label = element(field.Multiple ? 'div' : 'label', null, 'h-field');
                label.setAttribute('data-field', field.Nombre);
                label.appendChild(element('span', field.Etiqueta));
                var options = field.Opciones || (field.Tipo === 'sino' ? ['SI', 'NO'] : field.Tipo === 'representante' ? ['NINGUNO', 'TUTOR', 'CURADOR', 'APODERADO'] : null);

                if (field.Multiple && options) {
                    var input = element('input');
                    input.type = 'hidden'; input.id = prefix + field.Nombre; input.value = value || '';
                    input.setAttribute('data-row-control', '1');
                    var picker = element('details', null, 'h-multi-picker');
                    var summary = element('summary'); summary.setAttribute('aria-label', 'Seleccionar ' + field.Etiqueta);
                    var choices = element('div', null, 'h-choice-list');
                    var selected = selectedValues(value);
                    var refresh = function () {
                        var checkedInputs = choices.querySelectorAll('input:checked');
                        var values = [];
                        for (var c = 0; c < checkedInputs.length; c++) { values.push(checkedInputs[c].value); }
                        input.value = values.length > 1 ? JSON.stringify(values) : (values[0] || '');
                        summary.textContent = values.length ? values.join(', ') : 'Seleccione una o varias opciones';
                    };
                    for (var oIdx = 0; oIdx < options.length; oIdx++) {
                        var optVal = options[oIdx];
                        var choice = element('label', null, 'h-choice');
                        var checkbox = element('input');
                        checkbox.type = 'checkbox'; checkbox.id = input.id + 'Opcion' + oIdx; checkbox.value = optVal;
                        checkbox.checked = (selected.indexOf(optVal) >= 0); checkbox.disabled = readOnly;
                        choice.htmlFor = checkbox.id; checkbox.addEventListener('change', refresh);
                        choice.appendChild(checkbox);
                        choice.appendChild(element('span', optVal));
                        choices.appendChild(choice);
                    }
                    refresh();
                    picker.appendChild(summary);
                    picker.appendChild(choices);
                    label.appendChild(input);
                    label.appendChild(picker);
                    parent.appendChild(label);
                    return input;
                }

                var input = element(options ? 'select' : 'input');
                input.id = prefix + field.Nombre; input.setAttribute('data-row-control', '1');
                label.htmlFor = input.id; input.setAttribute('aria-label', field.Etiqueta);
                if (options) {
                    var blank = element('option', 'Seleccione'); blank.value = ''; input.appendChild(blank);
                    for (var oIdx = 0; oIdx < options.length; oIdx++) {
                        var optVal = options[oIdx];
                        var optText = optVal === 'SI' ? 'S\u00ed' : optVal === 'NO' ? 'No' : optVal;
                        var opt = element('option', optText); opt.value = optVal; input.appendChild(opt);
                    }
                } else {
                    input.type = numeric(field) ? 'number' : (field.Tipo === 'date' ? 'date' : 'text');
                    if (numeric(field)) {
                        input.min = '0'; input.max = field.Tipo === 'percent' ? '100' : '999999999999';
                        input.step = field.Tipo === 'integer' ? '1' : 'any';
                    }
                    if (input.type === 'date') input.max = maxDate;
                    if (input.type === 'text') input.maxLength = 500;
                }
                input.value = value == null ? '' : value;
                input.disabled = readOnly;
                label.appendChild(input);
                parent.appendChild(label);
                return input;
            }

            function isVisible(field) {
                if (!field.Condicion) return true;
                if (field.Condicion === 'HERENCIA') return doc.Modalidad === 'HERENCIA';
                if (field.Condicion === 'DONACION') return doc.Modalidad === 'DONACION';
                if (field.Condicion === 'Representante') return !!doc.Datos.Representante && doc.Datos.Representante !== 'NINGUNO';
                if ((field.Condicion === 'Testamento' || field.Condicion === 'SucesionIndivisa') && doc.Modalidad !== 'HERENCIA') return false;
                return doc.Datos[field.Condicion] === 'SI';
            }

            /* Build Step 1 Form Blocks */
            var step1Groups = [
                { id: 'causante', title: 'Identificaci\u00f3n de la Persona', fields: ['TipoId', 'NumeroId', 'Nombres', 'EstadoCivil'] },
                { id: 'hecho', title: 'Fechas del Hecho Generador', fields: ['FechaDefuncion', 'FechaAceptacion', 'FechaDonacion'] },
                { id: 'beneficiario', title: 'Beneficiario y Parentesco', fields: ['Parentesco', 'PrimerGrado', 'Discapacidad', 'PorcentajeDiscapacidad'] },
                { id: 'testamento', title: 'Testamento y Sucesi\u00f3n', fields: ['Testamento', 'FechaTestamento', 'TotalHerederos', 'SucesionIndivisa', 'RucSucesion'], herenciaOnly: true },
                { id: 'representante', title: 'Representante Legal o Apoderado', fields: ['Representante', 'TipoIdRepresentante', 'NumeroIdRepresentante', 'NombresRepresentante'] },
                { id: 'exterior', title: 'Bienes en el Exterior', fields: ['BienesExterior'] }
            ];

            var containerDatos = byId('hDatosContenedor');
            if (containerDatos) {
                clearChildren(containerDatos);
                for (var g = 0; g < step1Groups.length; g++) {
                    var grp = step1Groups[g];
                    var block = element('div', null, 'h-data-block');
                    block.id = 'hBlock_' + grp.id;
                    var h3 = element('h3', grp.title);
                    block.appendChild(h3);
                    var row = element('div', null, 'h-data-row');
                    block.appendChild(row);

                    for (var fIdx = 0; fIdx < grp.fields.length; fIdx++) {
                        var nombre = grp.fields[fIdx];
                        var f = camposMap[nombre];
                        if (!f) continue;
                        (function (fieldObj) {
                            var input = fieldControl(fieldObj, doc.Datos[fieldObj.Nombre], row, 'hDato');
                            input.addEventListener('input', function () {
                                doc.Datos[fieldObj.Nombre] = input.value;
                                dirty = true;
                                conditional();
                                calculate();
                            });
                        })(f);
                    }
                    containerDatos.appendChild(block);
                }
            }

            /* Complementary fields in Steps 3 and 4 */
            var compFields = [
                ['PorcionExterior', 'Valor de la porci\u00f3n correspondiente a incrementos del exterior (informativo)', 'hInfoIngresos'],
                ['DeudaExterior', 'Deudas heredadas provenientes del exterior (informativo)', 'hInfoDeudas']
            ];
            for (var cIdx = 0; cIdx < compFields.length; cIdx++) {
                (function (item) {
                    var parent = byId(item[2]);
                    if (!parent) return;
                    clearChildren(parent);
                    var input = fieldControl({ Nombre: item[0], Etiqueta: item[1], Tipo: 'money' }, doc.Datos[item[0]], parent, 'hDato');
                    input.addEventListener('input', function () { doc.Datos[item[0]] = input.value; dirty = true; });
                })(compFields[cIdx]);
            }

            /* Build Modular Cards for Tables */
            for (var tIdx = 0; tIdx < config.Tablas.length; tIdx++) {
                (function (t) {
                    doc.Tablas[t.Codigo] = doc.Tablas[t.Codigo] || [];
                    var isIngreso = t.Codigo.indexOf('3') === 0;
                    var isDeducible = t.Codigo.indexOf('4') === 0;
                    var parentCard = byId(isIngreso ? 'hIngresosCards' : isDeducible ? 'hDeduccionesCards' : 'hExencionesCards');
                    if (!parentCard) return;

                    var card = element('div', null, 'h-cat-card');
                    card.id = 'hCatCard_' + t.Codigo;

                    var header = element('div', null, 'h-cat-header');
                    var left = element('div', null, 'h-cat-left');
                    var badge = element('span', t.Codigo === 'EX' ? 'EX' : 'Casillero ' + t.Codigo, 'h-cat-badge');
                    var title = element('span', t.Titulo, 'h-cat-title');
                    left.appendChild(badge);
                    left.appendChild(title);

                    var right = element('div', null, 'h-cat-right');
                    var count = element('span', null, 'h-cat-count'); count.id = 'hCantidad' + t.Codigo;
                    var subtotal = element('span', null, 'h-cat-subtotal'); subtotal.id = 'hSubtotal' + t.Codigo;
                    var addBtn = element('button', '+ Agregar Registro', 'h-btn');
                    addBtn.type = 'button'; addBtn.disabled = readOnly;
                    addBtn.addEventListener('click', function () { openRow(t, -1); });
                    right.appendChild(count);
                    right.appendChild(subtotal);
                    right.appendChild(addBtn);

                    header.appendChild(left);
                    header.appendChild(right);
                    card.appendChild(header);

                    var body = element('div', null, 'h-cat-body');
                    var wrap = element('div', null, 'h-table-wrap'); wrap.id = 'hTabla' + t.Codigo;
                    body.appendChild(wrap);
                    card.appendChild(body);

                    parentCard.appendChild(card);
                    renderTable(t);
                })(config.Tablas[tIdx]);
            }

            function renderTable(t) {
                var wrap = byId('hTabla' + t.Codigo);
                if (!wrap) return;
                clearChildren(wrap);
                var rows = doc.Tablas[t.Codigo] || [];
                var count = rows.length;
                var total = 0;
                for (var rIdx = 0; rIdx < rows.length; rIdx++) {
                    total += Number(rows[rIdx].ValorTotal || 0) * (t.Codigo === 'EX' ? 1 : Number(rows[rIdx].Cuota || 0) / 100);
                }

                byId('hCantidad' + t.Codigo).textContent = count + (count === 1 ? ' registro' : ' registros');
                byId('hSubtotal' + t.Codigo).textContent = 'Subtotal: ' + money(total);

                if (!count) {
                    var empty = element('div', 'Sin registros ingresados en esta categor\u00eda.', 'h-empty-state');
                    wrap.appendChild(empty);
                    return;
                }

                var table = element('table'), head = element('thead'), tr = element('tr');
                for (var fIdx = 0; fIdx < t.Campos.length; fIdx++) {
                    tr.appendChild(element('th', t.Campos[fIdx].Etiqueta));
                }
                tr.appendChild(element('th', t.EtiquetaValor, 'h-money'));
                if (t.Codigo !== 'EX') {
                    tr.appendChild(element('th', '% Cuota', 'h-quota'));
                    tr.appendChild(element('th', 'Valor Porci\u00f3n', 'h-money'));
                }
                tr.appendChild(element('th', 'Acciones'));
                head.appendChild(tr); table.appendChild(head);

                var tbody = element('tbody');
                for (var rowIdx = 0; rowIdx < rows.length; rowIdx++) {
                    (function (rowIndex, rowData) {
                        var r = element('tr');
                        for (var fIdx = 0; fIdx < t.Campos.length; fIdx++) {
                            var f = t.Campos[fIdx];
                            var text = f.Multiple ? selectedValues(rowData.Campos[f.Nombre]).join(' \u00b7 ') : (rowData.Campos[f.Nombre] || '');
                            r.appendChild(element('td', text));
                        }
                        r.appendChild(element('td', money(rowData.ValorTotal), 'h-money'));
                        if (t.Codigo !== 'EX') {
                            r.appendChild(element('td', (rowData.Cuota || 0) + '%', 'h-quota'));
                            r.appendChild(element('td', money(Number(rowData.ValorTotal || 0) * Number(rowData.Cuota || 0) / 100), 'h-money'));
                        }
                        var actions = element('td');
                        var edit = element('button', 'Editar', 'h-btn h-btn-secondary');
                        edit.type = 'button'; edit.disabled = readOnly;
                        edit.addEventListener('click', function () { openRow(t, rowIndex); });
                        actions.appendChild(edit);

                        var del = element('button', 'Eliminar', 'h-btn h-btn-danger');
                        del.type = 'button'; del.disabled = readOnly;
                        del.addEventListener('click', function () {
                            doc.Tablas[t.Codigo].splice(rowIndex, 1);
                            dirty = true;
                            renderTable(t);
                            calculate();
                        });
                        actions.appendChild(del);

                        r.appendChild(actions);
                        tbody.appendChild(r);
                    })(rowIdx, rows[rowIdx]);
                }
                table.appendChild(tbody);
                wrap.appendChild(table);
            }

            /* Modal Row Dialog Logic */
            function openRow(t, index) {
                editing = { table: t, index: index };
                var row = index < 0 ? { Campos: {}, ValorTotal: '', Cuota: 100 } : doc.Tablas[t.Codigo][index];
                byId('hDialogoTitulo').textContent = (index < 0 ? 'Agregar: ' : 'Editar: ') + t.Titulo;
                clearChildren(byId('hFilaCampos'));
                byId('hFilaError').hidden = true;
                var hasMulti = false;
                for (var fIdx = 0; fIdx < t.Campos.length; fIdx++) {
                    if (t.Campos[fIdx].Multiple) { hasMulti = true; break; }
                }
                byId('hFilaAyuda').hidden = !hasMulti;

                for (var fIdx = 0; fIdx < t.Campos.length; fIdx++) {
                    var f = t.Campos[fIdx];
                    var input = fieldControl(f, row.Campos[f.Nombre], byId('hFilaCampos'), 'hFila');
                    input.required = true;
                }

                var total = fieldControl({ Nombre: 'ValorTotal', Etiqueta: t.EtiquetaValor, Tipo: 'money' }, row.ValorTotal, byId('hFilaCampos'), 'hFila');
                total.required = true;

                if (t.Codigo !== 'EX') {
                    var cuota = fieldControl({ Nombre: 'Cuota', Etiqueta: '% Cuota / porci\u00f3n', Tipo: 'percent' }, row.Cuota, byId('hFilaCampos'), 'hFila');
                    cuota.required = true;
                    var portion = fieldControl({ Nombre: 'Porcion', Etiqueta: 'Valor calculado de la porci\u00f3n', Tipo: 'text' }, '', byId('hFilaCampos'), 'hFila');
                    portion.readOnly = true; portion.parentElement.className = (portion.parentElement.className ? portion.parentElement.className + ' ' : '') + 'h-field-wide';
                    var preview = function () {
                        portion.value = money(Number(total.value || 0) * Number(cuota.value || 0) / 100);
                    };
                    total.addEventListener('input', preview); cuota.addEventListener('input', preview);
                    preview();
                }

                var dlg = byId('hDialogo');
                if (dlg) {
                    if (dlg.showModal) { if (!dlg.open) dlg.showModal(); }
                    else dlg.setAttribute('open', '');
                }
            }

            function saveRow(another) {
                var controls = byId('hFilaCampos').querySelectorAll('[data-row-control]');
                var invalid = false;
                for (var c = 0; c < controls.length; c++) {
                    var ctrl = controls[c];
                    if (ctrl.readOnly) continue;
                    if ((ctrl.reportValidity && !ctrl.reportValidity()) || !ctrl.value.trim()) {
                        invalid = true; break;
                    }
                }
                if (invalid) {
                    byId('hFilaError').textContent = 'Complete todos los campos del registro con informaci\u00f3n v\u00e1lida.';
                    byId('hFilaError').hidden = false;
                    return;
                }
                var row = {
                    Campos: {},
                    ValorTotal: Number(byId('hFilaValorTotal').value),
                    Cuota: editing.table.Codigo === 'EX' ? 100 : Number(byId('hFilaCuota').value),
                    Porcion: 0
                };
                for (var fIdx = 0; fIdx < editing.table.Campos.length; fIdx++) {
                    var f = editing.table.Campos[fIdx];
                    row.Campos[f.Nombre] = byId('hFila' + f.Nombre).value.trim();
                }
                var rows = doc.Tablas[editing.table.Codigo];
                if (editing.index < 0) rows.push(row); else rows[editing.index] = row;
                dirty = true;
                renderTable(editing.table);
                calculate();
                if (another) openRow(editing.table, -1);
                else closeDialog();
            }

            function closeDialog() {
                var dlg = byId('hDialogo');
                if (dlg) {
                    if (dlg.close) dlg.close();
                    else dlg.removeAttribute('open');
                }
            }

            byId('hFilaGuardar').addEventListener('click', function () { saveRow(false); });
            byId('hFilaGuardarOtro').addEventListener('click', function () { saveRow(true); });
            byId('hFilaCancelar').addEventListener('click', closeDialog);
            byId('hDialogo').addEventListener('close', function () { clearChildren(byId('hFilaCampos')); editing = null; });

            /* Calculations & Conditional Visibility */
            function conditional() {
                var isHerencia = doc.Modalidad === 'HERENCIA';
                byId('hDatosTitulo').textContent = isHerencia ? 'Paso 1: Datos del Causante y del Acto (Fallecido)' : 'Paso 1: Datos del Donante y del Acto (Donaci\u00f3n)';
                byId('hStepDesc1').textContent = isHerencia ? 'Causante y Hecho' : 'Donante y Hecho';

                var blockCausante = byId('hBlock_causante');
                if (blockCausante) {
                    var blockCausanteH3 = blockCausante.querySelector('h3');
                    if (blockCausanteH3) blockCausanteH3.textContent = isHerencia ? 'Identificaci\u00f3n del Causante (Fallecido)' : 'Identificaci\u00f3n del Donante';
                }

                var blockTestamento = byId('hBlock_testamento');
                if (blockTestamento) blockTestamento.hidden = !isHerencia;

                for (var i = 0; i < config.Campos.length; i++) {
                    var f = config.Campos[i];
                    var input = byId('hDato' + f.Nombre);
                    if (!input) continue;
                    var show = isVisible(f);
                    if (input.parentElement) input.parentElement.hidden = !show;
                    if (!show) { input.value = ''; delete doc.Datos[f.Nombre]; }
                }

                // Deducciones en Donacion vs Herencia
                byId('hDeduccionesDonacionAviso').hidden = isHerencia;
                byId('hDeduccionesCards').hidden = !isHerencia;
                byId('hBlockDeudaExt').hidden = !isHerencia;
                byId('hBannerDeducibles').hidden = !isHerencia;

                // SRI Confirmation controls
                byId('hSriCampos').hidden = !byId('hDeclarado').checked;
            }

            function calculate() {
                var income = 0, deductions = 0, exemptions = 0;
                for (var tIdx = 0; tIdx < config.Tablas.length; tIdx++) {
                    var t = config.Tablas[tIdx];
                    var rows = doc.Tablas[t.Codigo] || [];
                    var total = 0;
                    for (var rIdx = 0; rIdx < rows.length; rIdx++) {
                        total += Number(rows[rIdx].ValorTotal || 0) * (t.Codigo === 'EX' ? 1 : Number(rows[rIdx].Cuota || 0) / 100);
                    }
                    if (t.Codigo.indexOf('3') === 0) income += total;
                    else if (t.Codigo.indexOf('4') === 0) {
                        if (doc.Modalidad === 'HERENCIA') deductions += total;
                    }
                    else exemptions += total;
                }

                byId('hTotalIngresos').textContent = money(income);
                byId('hTotalDeducibles').textContent = money(deductions);
                byId('hTotalExenciones').textContent = money(exemptions);

                // Step 5 Breakdown
                byId('hLiqIngresos').textContent = money(income);
                byId('hLiqDeducibles').textContent = money(deductions);
                byId('hLiqExenciones').textContent = money(exemptions);

                var base = Math.max(0, income - deductions - exemptions);
                byId('hLiqBase').textContent = money(base);

                var fechaHecho = doc.Modalidad === 'HERENCIA' ? (doc.Datos.FechaDefuncion || '') : (doc.Datos.FechaDonacion || '');
                var tax = null, note = '';

                if (!fechaHecho) {
                    note = doc.Modalidad === 'HERENCIA' ? 'Ingrese la fecha de defunci\u00f3n en Datos Generales para determinar el ejercicio fiscal aplicable.' : 'Ingrese la fecha de donaci\u00f3n en Datos Generales para determinar el ejercicio fiscal aplicable.';
                } else {
                    var year = fechaHecho.slice(0, 4);
                    var bands = config.Tarifas ? config.Tarifas[year] : null;
                    if (year === '2024') {
                        if (base <= 76558) tax = 0;
                        else note = 'Ejercicio fiscal 2024: Base exenta hasta $76,558.00.';
                    } else if (!bands) {
                        note = 'Ejercicio fiscal ' + year + ' sin tabla tributaria registrada en el sistema.';
                    } else {
                        for (var bIdx = 0; bIdx < bands.length; bIdx++) {
                            if (base <= bands[bIdx][1]) {
                                tax = bands[bIdx][2] + (base - bands[bIdx][0]) * bands[bIdx][3];
                                break;
                            }
                        }
                    }
                }

                var reduction = tax == null ? null : (doc.Datos.PrimerGrado === 'SI' ? tax / 2 : 0);
                var caused = tax == null ? null : Math.max(0, tax - reduction);

                byId('hLiqImpuesto').textContent = money(tax);
                byId('hLiqReduccion').textContent = reduction == null ? 'Pendiente' : '-' + money(reduction);
                byId('hLiqCausado').textContent = money(caused);
                byId('hAvisoCalculo').textContent = note || ('Ejercicio fiscal aplicado: ' + (fechaHecho.slice(0, 4) || 'Pendiente') + '. C\u00e1lculo basado en el Art. 36 LRTI.');
            }

            /* Step 6: Render Resumen Ejecutivo */
            function renderResumen() {
                var contenedor = byId('hResumenContenedor');
                if (!contenedor) return;
                clearChildren(contenedor);

                // 1. Datos Generales Card
                var c1 = element('div', null, 'h-resumen-card');
                var h1 = element('div', null, 'h-resumen-card-header');
                h1.appendChild(element('span', '1. Datos Generales'));
                h1.appendChild(editStepBtn(1, 'Editar Datos'));
                var b1 = element('div', null, 'h-resumen-card-body');
                b1.appendChild(resumenRow('Modalidad', doc.Modalidad === 'HERENCIA' ? 'Herencia o Legado' : 'Donaci\u00f3n'));
                b1.appendChild(resumenRow(doc.Modalidad === 'HERENCIA' ? 'Causante' : 'Donante', (doc.Datos.Nombres || 'Pendiente') + ' (' + (doc.Datos.NumeroId || '') + ')'));
                b1.appendChild(resumenRow(doc.Modalidad === 'HERENCIA' ? 'Fecha Defunci\u00f3n' : 'Fecha Donaci\u00f3n', doc.Modalidad === 'HERENCIA' ? (doc.Datos.FechaDefuncion || 'Pendiente') : (doc.Datos.FechaDonacion || 'Pendiente')));
                b1.appendChild(resumenRow('Parentesco', doc.Datos.Parentesco || 'Pendiente'));
                b1.appendChild(resumenRow('Primer Grado', doc.Datos.PrimerGrado === 'SI' ? 'S\u00ed (Aplica 50% reducci\u00f3n)' : 'No'));
                c1.appendChild(h1); c1.appendChild(b1);

                // 2. Bienes y Derechos Card
                var c2 = element('div', null, 'h-resumen-card');
                var h2 = element('div', null, 'h-resumen-card-header');
                h2.appendChild(element('span', '2. Bienes y Derechos (331\u2013336)'));
                h2.appendChild(editStepBtn(2, 'Editar Bienes'));
                var b2 = element('div', null, 'h-resumen-card-body');
                var totalIng = 0;
                for (var tIdx = 0; tIdx < config.Tablas.length; tIdx++) {
                    var t = config.Tablas[tIdx];
                    if (t.Codigo.indexOf('3') === 0) {
                        var rows = doc.Tablas[t.Codigo] || [];
                        var sub = 0;
                        for (var r = 0; r < rows.length; r++) { sub += Number(rows[r].ValorTotal || 0) * (Number(rows[r].Cuota || 0) / 100); }
                        totalIng += sub;
                        b2.appendChild(resumenRow(t.Titulo, rows.length + ' reg. \u00b7 ' + money(sub)));
                    }
                }
                b2.appendChild(resumenRow('Total Ingresos', money(totalIng)));
                c2.appendChild(h2); c2.appendChild(b2);

                // 3. Deducciones Card
                var c3 = element('div', null, 'h-resumen-card');
                var h3 = element('div', null, 'h-resumen-card-header');
                h3.appendChild(element('span', '3. Deducciones (431\u2013432)'));
                h3.appendChild(editStepBtn(3, 'Editar Deducciones'));
                var b3 = element('div', null, 'h-resumen-card-body');
                if (doc.Modalidad === 'DONACION') {
                    b3.appendChild(element('p', 'No aplican a donaciones entre vivos (Art. 36 LRTI).', 'h-note'));
                } else {
                    var totalDed = 0;
                    for (var tIdx = 0; tIdx < config.Tablas.length; tIdx++) {
                        var t = config.Tablas[tIdx];
                        if (t.Codigo.indexOf('4') === 0) {
                            var rows = doc.Tablas[t.Codigo] || [];
                            var sub = 0;
                            for (var r = 0; r < rows.length; r++) { sub += Number(rows[r].ValorTotal || 0) * (Number(rows[r].Cuota || 0) / 100); }
                            totalDed += sub;
                            b3.appendChild(resumenRow(t.Titulo, rows.length + ' reg. \u00b7 ' + money(sub)));
                        }
                    }
                    b3.appendChild(resumenRow('Total Deducible', money(totalDed)));
                }
                c3.appendChild(h3); c3.appendChild(b3);

                // 4. Exenciones Card
                var c4 = element('div', null, 'h-resumen-card');
                var h4 = element('div', null, 'h-resumen-card-header');
                h4.appendChild(element('span', '4. Exenciones por Leyes Especiales'));
                h4.appendChild(editStepBtn(4, 'Editar Exenciones'));
                var b4 = element('div', null, 'h-resumen-card-body');
                var rowsEx = doc.Tablas['EX'] || [];
                var totalEx = 0;
                for (var r = 0; r < rowsEx.length; r++) { totalEx += Number(rowsEx[r].ValorTotal || 0); }
                b4.appendChild(resumenRow('Exoneraciones Especiales', rowsEx.length + ' reg. \u00b7 ' + money(totalEx)));
                b4.appendChild(resumenRow('Total Exenciones', money(totalEx)));
                c4.appendChild(h4); c4.appendChild(b4);

                // 5. Liquidacion Card
                var c5 = element('div', null, 'h-resumen-card');
                var h5 = element('div', null, 'h-resumen-card-header');
                h5.appendChild(element('span', '5. Liquidaci\u00f3n del Impuesto'));
                h5.appendChild(editStepBtn(5, 'Ver Liquidaci\u00f3n'));
                var b5 = element('div', null, 'h-resumen-card-body');
                b5.appendChild(resumenRow('Base Imponible [631]', byId('hLiqBase').textContent));
                b5.appendChild(resumenRow('Impuesto Calculado [632]', byId('hLiqImpuesto').textContent));
                b5.appendChild(resumenRow('Reducci\u00f3n 1er Grado [635]', byId('hLiqReduccion').textContent));
                b5.appendChild(resumenRow('Impuesto Causado a Pagar [699]', byId('hLiqCausado').textContent));
                c5.appendChild(h5); c5.appendChild(b5);

                contenedor.appendChild(c1);
                contenedor.appendChild(c2);
                contenedor.appendChild(c3);
                contenedor.appendChild(c4);
                contenedor.appendChild(c5);
            }

            function resumenRow(label, val) {
                var r = element('div', null, 'h-resumen-row');
                r.appendChild(element('span', label));
                r.appendChild(element('strong', val));
                return r;
            }

            function editStepBtn(targetStep, text) {
                var btn = element('button', text, 'h-btn h-btn-secondary');
                btn.type = 'button';
                btn.style.fontSize = '.74rem'; btn.style.minHeight = '24px'; btn.style.padding = '2px 8px';
                btn.addEventListener('click', function () { goToStep(targetStep); });
                return btn;
            }

            /* Stepper Flow Controller */
            var currentStep = Number(doc.PasoActual) || 1;
            if (currentStep < 1 || currentStep > 7) currentStep = 1;

            function goToStep(step) {
                if (step < 1 || step > 7) return;
                currentStep = step;
                doc.PasoActual = step;
                var hTabActiva = byId('hTabActiva');
                if (hTabActiva) hTabActiva.value = String(step);

                // Update Stepper Navigation buttons
                var stepItems = root.querySelectorAll('.h-step-item');
                for (var i = 0; i < stepItems.length; i++) {
                    var item = stepItems[i];
                    var s = Number(item.getAttribute('data-step'));
                    if (s === currentStep) {
                        item.className = 'h-step-item radPreventDecorate active';
                    } else if (s < currentStep) {
                        item.className = 'h-step-item radPreventDecorate completed';
                    } else {
                        item.className = 'h-step-item radPreventDecorate';
                    }
                }

                // Toggle Panes
                var panes = root.querySelectorAll('[data-step-pane]');
                for (var i = 0; i < panes.length; i++) {
                    var pane = panes[i];
                    pane.hidden = (Number(pane.getAttribute('data-step-pane')) !== currentStep);
                }

                if (currentStep === 5) calculate();
                if (currentStep === 6) { calculate(); renderResumen(); }

                // Scroll gently to top of workspace
                var ws = byId('herenciaWorkspace');
                if (ws && window.scrollY > ws.offsetTop) {
                    if (ws.scrollIntoView) {
                        try { ws.scrollIntoView({ behavior: 'smooth', block: 'start' }); }
                        catch (_) { ws.scrollIntoView(true); }
                    }
                }
            }

            // Stepper nav buttons click
            var stepBtns = root.querySelectorAll('.h-step-item');
            for (var i = 0; i < stepBtns.length; i++) {
                (function (btn) {
                    btn.addEventListener('click', function () {
                        goToStep(Number(btn.getAttribute('data-step')));
                    });
                })(stepBtns[i]);
            }

            // "data-goto-step" buttons
            var gotoBtns = root.querySelectorAll('[data-goto-step]');
            for (var i = 0; i < gotoBtns.length; i++) {
                (function (btn) {
                    btn.addEventListener('click', function () {
                        goToStep(Number(btn.getAttribute('data-goto-step')));
                    });
                })(gotoBtns[i]);
            }

            // Footer "Guardar Avance" buttons
            var guardarBtns = root.querySelectorAll('.btnGuardarAvance');
            for (var i = 0; i < guardarBtns.length; i++) {
                guardarBtns[i].addEventListener('click', function () {
                    var btnServer = byId('<%= btnGuardar.ClientID %>');
                    if (btnServer) btnServer.click();
                });
            }

            // Modalidad listener
            var selModalidad = byId('hModalidad');
            if (selModalidad) {
                selModalidad.value = doc.Modalidad;
                selModalidad.addEventListener('change', function () {
                    doc.Modalidad = selModalidad.value;
                    dirty = true;
                    conditional();
                    calculate();
                });
                selModalidad.disabled = readOnly;
            }

            // SRI confirmation checkbox & fields
            var chkDeclarado = byId('hDeclarado');
            var txtFechaSri = byId('hFechaSri');
            var txtComprobanteSri = byId('hComprobanteSri');

            if (chkDeclarado) chkDeclarado.checked = !!doc.DeclaradoSri;
            if (txtFechaSri) { txtFechaSri.value = doc.FechaSri || ''; txtFechaSri.max = maxDate; }
            if (txtComprobanteSri) txtComprobanteSri.value = doc.ComprobanteSri || '';

            var sriInputs = [chkDeclarado, txtFechaSri, txtComprobanteSri];
            for (var i = 0; i < sriInputs.length; i++) {
                if (!sriInputs[i]) continue;
                sriInputs[i].disabled = readOnly;
                sriInputs[i].addEventListener('input', function () { dirty = true; conditional(); });
            }

            /* Window Preparation before Save / Finalize */
            window.herenciaPreparar = function (finish) {
                var dlg = byId('hDialogo');
                if (dlg && dlg.open) {
                    alert('Guarde o cierre el di\u00e1logo del registro abierto antes de continuar.');
                    return false;
                }
                doc.PasoActual = currentStep;
                doc.DeclaradoSri = chkDeclarado ? chkDeclarado.checked : false;
                doc.FechaSri = txtFechaSri ? txtFechaSri.value : '';
                doc.ComprobanteSri = txtComprobanteSri ? txtComprobanteSri.value.trim() : '';

                if (finish) {
                    if (!doc.DeclaradoSri) {
                        alert('El caso permanece abierto hasta registrar la declaraci\u00f3n realizada en el SRI (Paso 7).');
                        goToStep(7);
                        return false;
                    }
                    if (!doc.FechaSri) {
                        alert('Ingrese la fecha en la que se realiz\u00f3 la declaraci\u00f3n en el SRI.');
                        goToStep(7);
                        if (txtFechaSri) txtFechaSri.focus();
                        return false;
                    }
                    if (!doc.ComprobanteSri) {
                        alert('Ingrese el n\u00famero de comprobante o formulario SRI registrado.');
                        goToStep(7);
                        if (txtComprobanteSri) txtComprobanteSri.focus();
                        return false;
                    }
                }
                conditional();
                calculate();
                if (payload) payload.value = JSON.stringify(doc);
                dirty = false;
                return true;
            };

            window.addEventListener('beforeunload', function (e) {
                if (dirty) { e.preventDefault(); e.returnValue = ''; }
            });

            // Initial setup
            conditional();
            calculate();
            goToStep(currentStep);
        } catch (err) {
            console.error('Error inicializando Herencias:', err);
            var errDiv = document.createElement('div');
            errDiv.className = 'alert alert-danger';
            errDiv.style.cssText = 'margin:12px;padding:12px;border:1px solid #ef4444;border-radius:6px;font-weight:bold;';
            errDiv.textContent = 'Aviso de Inicializaci\u00f3n: ' + (err.message || err);
            var target = document.getElementById('herenciaWorkspace') || document.body;
            target.insertBefore(errDiv, target.firstChild);
        }
    })();
    </script>
</asp:Content>
