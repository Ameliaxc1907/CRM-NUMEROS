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
        /* Revisión / Pago */
        #herenciaPage .h-resumen-grid { display:grid;grid-template-columns:repeat(auto-fit,minmax(320px,1fr));gap:16px;margin-bottom:16px; }
        #herenciaPage .h-resumen-card { background:#fff;border:1px solid #cce4f5;border-radius:8px;box-shadow:0 2px 6px rgba(2,132,199,.04);overflow:hidden;display:flex;flex-direction:column; }
        #herenciaPage .h-resumen-card-header { padding:10px 14px;background:#f8fafc;border-bottom:1px solid #e2e8f0;display:flex;justify-content:space-between;align-items:center;gap:10px;font-weight:700;color:#075985;font-size:.84rem; }
        #herenciaPage .h-resumen-card-body { padding:14px;flex:1 1 auto;font-size:.82rem;color:#334155;line-height:1.5; }
        #herenciaPage .h-resumen-row { display:flex;justify-content:space-between;padding:4px 0;border-bottom:1px dashed #e2e8f0; }
        #herenciaPage .h-resumen-row:last-child { border-bottom:none;font-weight:700;color:#075985;padding-top:8px; }
        /* Resumen Oficial SRI - Formato Tablas */
        #herenciaPage .nm-sri-table-card { margin-top:18px;margin-bottom:20px;border:1px solid #1f4e78;border-radius:4px;overflow:hidden;background:#fff;box-shadow:0 2px 6px rgba(0,0,0,.06); }
        #herenciaPage .nm-sri-table-title { background:#28527a;color:#fff;font-weight:700;font-size:.86rem;text-align:center;padding:7px 12px;letter-spacing:.5px;text-transform:uppercase; }
        #herenciaPage .nm-sri-table-wrap { overflow-x:auto;width:100%; }
        #herenciaPage .nm-sri-table { width:100%;border-collapse:collapse;font-size:.76rem;color:#1e293b;white-space:nowrap; }
        #herenciaPage .nm-sri-table th { background:#41719c;color:#fff;font-weight:600;font-size:.73rem;padding:6px 8px;border:1px solid #1f4e78;text-align:center;line-height:1.2; }
        #herenciaPage .nm-sri-table td { padding:6px 8px;border:1px solid #cbd5e1;text-align:center;font-size:.76rem; }
        #herenciaPage .nm-sri-table td.text-left { text-align:left; }
        #herenciaPage .nm-sri-table td.text-right { text-align:right;font-variant-numeric:tabular-nums; }
        #herenciaPage .nm-sri-table tbody tr:nth-child(even) { background-color:#f8fafc; }
        #herenciaPage .nm-sri-table tbody tr:hover { background-color:#f1f5f9; }
        /* Confirmación SRI */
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
        #herenciaPage summary.h-card-header { cursor:pointer; }
        #herenciaPage .h-form-section { margin-bottom:12px; }
        #herenciaPage [hidden] { display:none!important; }
        #herenciaPage .alert:empty { display:none; }
    </style>
</asp:Content>
<asp:Content ID="Content2" ContentPlaceHolderID="MainContent" runat="server">
    <section class="panel panel-default" style="margin:16px;padding:16px">
        <h3>Archivos del servicio</h3>
        <p>Consulte los documentos y sus versiones, descargue PDF individuales o todos los archivos en ZIP. Disponible también después de finalizar.</p>
        <a class="btn btn-primary" target="_blank" rel="noopener" href='<%= ResolveUrl("~/GestionTributaria/ArchivosServicio.aspx?idServicio=" + IdClienteServicio) %>'>Ver archivos PDF y ZIP</a>
    </section>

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
                <div class="h-note">Estructura oficial Formulario 108 SRI &middot; Período, preguntas, formulario, revisión / pago y confirmación SRI.</div>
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

            <nav class="h-stepper" aria-label="Pasos de la declaración">
                <button type="button" class="h-step-item radPreventDecorate" data-step="1">
                    <span class="h-step-num">1</span>
                    <div class="h-step-text">
                        <span class="h-step-title">Período</span>
                        <span class="h-step-desc">Modalidad y hecho generador</span>
                    </div>
                </button>
                <button type="button" class="h-step-item radPreventDecorate" data-step="2">
                    <span class="h-step-num">2</span>
                    <div class="h-step-text">
                        <span class="h-step-title">Preguntas</span>
                        <span class="h-step-desc">Condiciones del formulario</span>
                    </div>
                </button>
                <button type="button" class="h-step-item radPreventDecorate" data-step="3">
                    <span class="h-step-num">3</span>
                    <div class="h-step-text">
                        <span class="h-step-title">Formulario</span>
                        <span class="h-step-desc">Información tributaria</span>
                    </div>
                </button>
                <button type="button" class="h-step-item radPreventDecorate" data-step="4">
                    <span class="h-step-num">4</span>
                    <div class="h-step-text">
                        <span class="h-step-title">Revisión / Pago</span>
                        <span class="h-step-desc">Totales y valores pendientes</span>
                    </div>
                </button>
                <button type="button" class="h-step-item radPreventDecorate" data-step="5">
                    <span class="h-step-num">5</span>
                    <div class="h-step-text">
                        <span class="h-step-title">Confirmación SRI</span>
                        <span class="h-step-desc">Comprobante y cierre</span>
                    </div>
                </button>
            </nav>
            <p id="hPasoError" class="alert alert-danger" role="alert" hidden>
            </p>
            <section id="hPane1" class="h-pane" data-step-pane="1">
                <div class="h-pane-intro">
                    <h2>Paso 1: Período fiscal</h2>
                </div>
                <div id="hPeriodoContenedor">
                </div>
                <p class="h-note" id="hPeriodoResumen">
                </p>
                <div class="h-stepper-footer">
                    <div>
                    </div>
                    <button type="button" class="h-btn h-btn-secondary radPreventDecorate btnGuardarAvance"><svg width="14" height="14" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2.2" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true"><path d="M19 21H5a2 2 0 0 1-2-2V5a2 2 0 0 1 2-2h11l5 5v11a2 2 0 0 1-2 2z"/><polyline points="17 21 17 13 7 13 7 21"/><polyline points="7 3 7 8 15 8"/></svg>Guardar Avance</button>
                    <button type="button" class="h-btn radPreventDecorate" data-goto-step="2">Siguiente <svg width="14" height="14" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2.2" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true"><path d="m9 18 6-6-6-6"/></svg></button>
                </div>
            </section>
            <section id="hPane2" class="h-pane" data-step-pane="2" hidden>
                <div class="h-pane-intro">
                    <h2>Paso 2: Preguntas</h2>
                </div>
                <p class="h-note">Las respuestas determinan las secciones habilitadas en Formulario.</p>
                <div id="hPreguntasContenedor">
                </div>
                <div class="h-stepper-footer">
                    <button type="button" class="h-btn h-btn-secondary radPreventDecorate" data-goto-step="1"><svg width="14" height="14" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2.2" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true"><path d="m15 18-6-6 6-6"/></svg>Anterior</button>
                    <button type="button" class="h-btn h-btn-secondary radPreventDecorate btnGuardarAvance"><svg width="14" height="14" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2.2" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true"><path d="M19 21H5a2 2 0 0 1-2-2V5a2 2 0 0 1 2-2h11l5 5v11a2 2 0 0 1-2 2z"/><polyline points="17 21 17 13 7 13 7 21"/><polyline points="7 3 7 8 15 8"/></svg>Guardar Avance</button>
                    <button type="button" class="h-btn radPreventDecorate" data-goto-step="3">Siguiente <svg width="14" height="14" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2.2" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true"><path d="m9 18 6-6-6-6"/></svg></button>
                </div>
            </section>
            <section id="hPane3" class="h-pane" data-step-pane="3" hidden>
                <div class="h-pane-intro">
                    <h2>Paso 3: Formulario</h2>
                </div>
                <details class="h-card h-form-section" id="hBeneficiarioSection" open>
                    <summary class="h-card-header">Datos del beneficiario</summary>
                    <div class="h-card-body">
                        <div id="hBeneficiarioInfo">
                        </div>
                        <div id="hBeneficiarioCampos">
                        </div>
                    </div>
                </details>
                <details class="h-card h-form-section" id="hCausanteSection" open>
                    <summary class="h-card-header">Identificación del fallecido / sucesión</summary>
                    <div class="h-card-body">
                        <div id="hCausanteContenedor">
                        </div>
                        <div id="hCausanteInfo">
                            <div class="h-resumen-row"><span>225 · Total herederos / legatarios</span><strong id="hInfoTotalHerederos"></strong></div>
                            <div class="h-resumen-row"><span>226 · Fecha de fallecimiento</span><strong id="hInfoFechaDefuncion"></strong></div>
                            <div class="h-resumen-row" id="hInfoAceptacionFila"><span>229 · Fecha de posesión efectiva o aceptación de herencia / legado</span><strong id="hInfoFechaAceptacion"></strong></div>
                        </div>
                        <div id="hSucesionContenedor"></div>
                    </div>
                </details>
                <details class="h-card h-form-section" id="hDonantesSection" open>
                    <summary class="h-card-header">Identificación del donante</summary>
                    <div class="h-card-body">
                        <div id="hDonantesCards">
                        </div>
                        <p id="hDonantesTotales" class="h-note">
                        </p>
                    </div>
                </details>
                <details class="h-card h-form-section" id="hRepresentanteSection" open>
                    <summary class="h-card-header">Representante</summary>
                    <div class="h-card-body">
                        <div id="hRepresentanteContenedor">
                        </div>
                    </div>
                </details>
                <details class="h-card h-form-section" id="hBienesSection" open>
                    <summary class="h-card-header">Bienes y derechos · 331–336</summary>
                    <div class="h-card-body">
                        <div id="hIngresosCards">
                        </div>
                        <div class="h-summary-banner">
                            <span>399 · Monto total de porción recibida</span>
                            <strong id="hTotalIngresos">
                            </strong>
                        </div>
                    </div>
                </details>
                <details class="h-card h-form-section" id="hDeduccionesSection" open>
                    <summary class="h-card-header">Deducibles para herencias y legados</summary>
                    <div class="h-card-body">
                        <p class="h-note">Solo gastos no cubiertos por seguros u otros, sustentados con comprobantes válidos; derechos de albacea con tenencia de bienes e impuestos del causante hasta el fallecimiento.</p>
                        <div id="hDeduccionesCards">
                        </div>
                        <div class="h-table-wrap">
                            <table class="h-deducciones-resumen">
                                <thead><tr><th>Tipo</th><th>Número de comprobantes</th><th>Total deducibles</th><th>Monto asumido</th></tr></thead>
                                <tbody>
                                    <tr><td>Gastos no cubiertos por seguros</td><td>411 · <strong id="hComprobantes411">0</strong></td><td>421 · <strong id="hDeducibles421">0.00</strong></td><td>431 · <strong id="hAsumido431">0.00</strong></td></tr>
                                    <tr><td>Deudas hereditarias</td><td>—</td><td>422 · <strong id="hDeducibles422">0.00</strong></td><td>432 · <strong id="hAsumido432">0.00</strong></td></tr>
                                </tbody>
                            </table>
                        </div>
                        <div class="h-summary-banner">
                            <span>499 · Monto total deducible de la porción asumida</span>
                            <strong id="hTotalDeducibles">
                            </strong>
                        </div>
                    </div>
                </details>
                <details class="h-card h-form-section" id="hExencionesSection" open>
                    <summary class="h-card-header">Exenciones</summary>
                    <div class="h-card-body">
                        <div id="hExencionesCards">
                        </div>
                        <div class="h-resumen-row" id="hExencionPrimerGrado" hidden>
                            <span>526 · Primer grado de consanguinidad: Sí · 536 · Exoneración</span><strong id="hExencion536"></strong>
                        </div>
                        <div id="hConyugeExencionContenedor"></div>
                        <div class="h-resumen-row" id="hExencionConyuge" hidden>
                            <span>537 · Exoneración del cónyuge sin hijos</span><strong id="hExencion537"></strong>
                        </div>
                        <div class="h-summary-banner">
                            <span>599 · Total exenciones (532 + 533 + 534 + 535 + 536 + 537)</span>
                            <strong id="hTotalExenciones">
                            </strong>
                        </div>
                    </div>
                </details>
                <details class="h-card h-form-section" id="hCalculoSection" open>
                    <summary class="h-card-header">Cálculo de la base imponible y el impuesto a pagar</summary>
                    <div class="h-card-body">
                        <div id="hCalculoDetalle">
                            <div class="h-resumen-row"><span>631 · Total base gravada imponible (399 − 499 − 599)</span><strong id="hLiqBase"></strong></div>
                            <div class="h-resumen-row"><span>632 · Impuesto calculado antes de reducciones (aplicar tabla vigente)</span><strong id="hLiqImpuesto"></strong></div>
                            <p class="h-note">Reducciones en herencias y legados</p>
                            <div id="hReduccionMenor" hidden>
                                <div id="hMenorContenedor"></div>
                                <div class="h-resumen-row"><span>633 · Reducción por hijo menor de edad</span><strong id="hLiqMenor"></strong></div>
                            </div>
                            <div id="hReduccionDiscapacidad" hidden>
                                <div class="h-resumen-row"><span>624 · Hijo mayor de edad con discapacidad</span><strong id="hLiqDiscapacidadRespuesta"></strong></div>
                                <div class="h-resumen-row"><span>634 · Reducción por hijo con discapacidad</span><strong id="hLiqDiscapacidad"></strong></div>
                            </div>
                            <div class="h-resumen-row"><span>625 · Primer grado de consanguinidad</span><strong id="hLiqPrimerGradoRespuesta"></strong></div>
                            <div class="h-resumen-row"><span>635 · Reducción por primer grado de consanguinidad</span><strong id="hLiqReduccion"></strong></div>
                            <div class="h-resumen-row"><span>699 · Impuesto a la Renta causado (632 − 633 − 634 − 635)</span><strong id="hLiqCausado"></strong></div>
                        </div>
                        <p class="h-note">Crédito tributario</p>
                        <div id="hCreditoContenedor"></div>
                        <p class="h-note" id="hCreditoExteriorAyuda">732 se limita al impuesto generado en Ecuador por el mismo incremento del exterior. Registre el límite verificado en SRI.</p>
                        <div class="h-summary-banner"><span>799 · Impuesto a la Renta a pagar (699 − 731 − 732 − 733)</span><strong id="hImpuestoPagar"></strong></div>
                        <p id="hAvisoCalculo" class="h-note" role="status"></p>
                    </div>
                </details>
                <details class="h-card h-form-section" id="hValoresSection" open>
                    <summary class="h-card-header">Valores a pagar</summary>
                    <div class="h-card-body">
                        <div id="hValoresContenedor">
                        </div>
                        <div id="hValoresOriginal">
                            <div class="h-resumen-row"><span>890 · Pago previo (informativo)</span><strong>0.00</strong></div>
                            <p class="h-note">Detalle de imputación al pago (para declaraciones sustitutivas)</p>
                            <div class="h-resumen-row"><span>897 · Interés</span><strong>0.00</strong></div>
                            <div class="h-resumen-row"><span>898 · Impuesto</span><strong>0.00</strong></div>
                            <div class="h-resumen-row"><span>899 · Multa</span><strong>0.00</strong></div>
                        </div>
                        <div class="h-summary-banner">
                            <span>902 · Total impuesto a pagar (799 − 898)</span><strong id="hImpuestoPendiente"></strong>
                        </div>
                    </div>
                </details>
                <div class="h-stepper-footer">
                    <button type="button" class="h-btn h-btn-secondary radPreventDecorate" data-goto-step="2"><svg width="14" height="14" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2.2" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true"><path d="m15 18-6-6 6-6"/></svg>Anterior</button>
                    <button type="button" class="h-btn h-btn-secondary radPreventDecorate btnGuardarAvance"><svg width="14" height="14" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2.2" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true"><path d="M19 21H5a2 2 0 0 1-2-2V5a2 2 0 0 1 2-2h11l5 5v11a2 2 0 0 1-2 2z"/><polyline points="17 21 17 13 7 13 7 21"/><polyline points="7 3 7 8 15 8"/></svg>Guardar Avance</button>
                    <button type="button" class="h-btn radPreventDecorate" data-goto-step="4">Siguiente <svg width="14" height="14" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2.2" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true"><path d="m9 18 6-6-6-6"/></svg></button>
                </div>
            </section>
            <section id="hPane4" class="h-pane" data-step-pane="4" hidden>
                <div class="h-pane-intro">
                    <h2>Paso 4: Revisión / Pago</h2>
                </div>
                <div class="h-resumen-grid" id="hResumenContenedor">
                </div>
                <div id="hResumenTablasContenedor"></div>
                <div class="h-card">
                    <div class="h-card-header">Intereses y multas determinados por SRI</div>
                    <div class="h-card-body">
                        <div id="hRecargosContenedor"></div>
                        <p class="h-note">Registre los intereses y multas pendientes determinados por SRI, luego de la imputación al pago.</p>
                        <div class="h-summary-banner"><span>999 · TOTAL A PAGAR (902 + 903 + 904)</span><strong id="hTotalPagar"></strong></div>
                    </div>
                </div>
                <p class="h-note">La presentación y el pago se realizan en SRI. Verifique allí intereses, multas y medios de pago antes de registrar la confirmación.</p>
                <div class="h-stepper-footer">
                    <button type="button" class="h-btn h-btn-secondary radPreventDecorate" data-goto-step="3"><svg width="14" height="14" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2.2" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true"><path d="m15 18-6-6 6-6"/></svg>Anterior</button>
                    <button type="button" class="h-btn h-btn-secondary radPreventDecorate btnGuardarAvance"><svg width="14" height="14" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2.2" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true"><path d="M19 21H5a2 2 0 0 1-2-2V5a2 2 0 0 1 2-2h11l5 5v11a2 2 0 0 1-2 2z"/><polyline points="17 21 17 13 7 13 7 21"/><polyline points="7 3 7 8 15 8"/></svg>Guardar Avance</button>
                    <button type="button" class="h-btn radPreventDecorate" data-goto-step="5">Siguiente <svg width="14" height="14" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2.2" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true"><path d="m9 18 6-6-6-6"/></svg></button>
                </div>
            </section>
            <!-- PASO 5: CONFIRMACION Y CIERRE SRI -->
            <section id="hPane5" class="h-pane" data-step-pane="5" hidden>
                <div class="h-pane-intro">
                    <div>
                        <h2>Paso 5: Confirmaci&oacute;n de Declaraci&oacute;n en el SRI y Cierre</h2>
                        <span class="h-note">Registre el comprobante oficial presentado en el SRI. Al finalizar, el caso quedará cerrado en el flujo de Análisis.</span>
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
                    <div class="h-card-header">Cierre del caso en An&aacute;lisis</div>
                    <div class="h-card-body" style="display:flex;align-items:center;justify-content:space-between;gap:16px;flex-wrap:wrap">
                        <div>
                            <strong>Finalizar el caso</strong>
                            <p class="h-note" style="margin:4px 0 0">
                                Al finalizar, se validar&aacute; la constancia del SRI y el caso quedar&aacute; cerrado en el flujo de An&aacute;lisis.
                            </p>
                        </div>
                        <asp:Button ID="btnFinalizar" runat="server" Text="Finalizar caso" CssClass="h-btn h-btn-close radPreventDecorate" OnClick="btnFinalizar_Click" OnClientClick="return window.herenciaPreparar(true);" />
                    </div>
                </div>
                <div class="h-stepper-footer">
                    <button type="button" class="h-btn h-btn-secondary radPreventDecorate" data-goto-step="4">
                        <svg width="14" height="14" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2.2" stroke-linecap="round" stroke-linejoin="round"><path d="m15 18-6-6 6-6"/></svg>Anterior: Revisión / Pago
                    </button>
                    <div class="h-footer-center">
                        <button type="button" class="h-btn h-btn-secondary radPreventDecorate btnGuardarAvance">
                            <svg width="14" height="14" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2.2" stroke-linecap="round" stroke-linejoin="round"><path d="M19 21H5a2 2 0 0 1-2-2V5a2 2 0 0 1 2-2h11l5 5v11a2 2 0 0 1-2 2z"/><polyline points="17 21 17 13 7 13 7 21"/><polyline points="7 3 7 8 15 8"/></svg>Guardar Avance
                        </button>
                    </div>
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
            doc.VersionFlujo = 2;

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

                if (options && options.indexOf('ID tributaria del exterior') >= 0) {
                    if (value === 'Cedula') value = 'Cédula';
                    if (value === 'Identificacion del exterior' || value === 'Identificación del exterior') value = 'ID tributaria del exterior';
                }
                if (field.Nombre === 'PaisResidencia' && options && value && options.indexOf(value) < 0) {
                    options = options.slice();
                    var countryIndex = options.map(function(country) {return country.toUpperCase();}).indexOf(value.trim().toUpperCase());
                    if (countryIndex >= 0) options[countryIndex] = value;
                    else options.push(value);
                }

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
                        var optText = field.Nombre === 'PaisResidencia' ? optVal.toUpperCase() : optVal === 'SI' ? 'S\u00ed' : optVal === 'NO' ? 'No' : optVal;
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

            function fechaHecho() {
                return doc.Modalidad === 'DONACION' ? (doc.Datos.FechaDonacion || '') :
                    doc.Datos.FechaDefuncion && doc.Datos.FechaDefuncion < '2016-07-21' ? doc.Datos.FechaDefuncion : (doc.Datos.FechaAceptacion || '');
            }
            function historica() { var f = fechaHecho(); return doc.Modalidad === 'HERENCIA' && f >= '2021-11-29' && f < '2023-01-11'; }
            function isVisible(field) {
                var c = field.Condicion;
                if (!c) return true;
                if (c === 'HERENCIA' || c === 'DONACION') return doc.Modalidad === c;
                if (c === 'ACEPTACION') return doc.Modalidad === 'HERENCIA' && (!doc.Datos.FechaDefuncion || doc.Datos.FechaDefuncion >= '2016-07-21');
                if (c === 'HIJO') return doc.Modalidad === 'HERENCIA' && doc.Datos.Parentesco === 'Hijo';
                if (c === 'CONYUGE_HISTORICO') return historica() && doc.Datos.Parentesco === 'Cónyuge';
                if (c === 'SUSTITUTIVA') return doc.Datos.TipoDeclaracion === 'SUSTITUTIVA';
                if (c === 'Representante') return doc.Datos.MantieneRepresentante === 'SI' && !!doc.Datos.Representante && doc.Datos.Representante !== 'NINGUNO';
                if ((c === 'Testamento' || c === 'SucesionIndivisa' || c === 'Discapacidad') && doc.Modalidad !== 'HERENCIA') return false;
                if (c === 'PresuncionDonacion' && doc.Modalidad !== 'DONACION') return false;
                return doc.Datos[c] === 'SI';
            }
            function rowVisible(field, fields) {
                if (field.Condicion === 'DONACION' && doc.Modalidad !== 'DONACION') return false;
                var ub = (fields.Ubicacion || '').toLowerCase();
                var esExt = ub.indexOf('exterior') >= 0;
                if (field.Nombre === 'Pais') return esExt;
                if (field.Nombre === 'Provincia' || field.Nombre === 'Canton') return !esExt;
                if (field.Nombre === 'PaisNotaria') return (fields.UbicacionNotaria || '').toLowerCase().indexOf('exterior') >= 0;
                if (field.Nombre === 'CantonNotaria') return (fields.UbicacionNotaria || '').toLowerCase().indexOf('ecuador') >= 0;
                if (field.Nombre === 'NumeroNotaria') return fields.UbicacionNotaria !== 'No aplica';
                return true;
            }
            function conditionalRow() {
                if (!editing) return;
                var fields = {};
                editing.table.Campos.forEach(function (f) { fields[f.Nombre] = byId('hFila' + f.Nombre).value; });
                editing.table.Campos.forEach(function (f) {
                    var input = byId('hFila' + f.Nombre), show = rowVisible(f, fields);
                    input.parentElement.hidden = !show; input.required = show;
                    input.disabled = readOnly || !show;
                });
            }

            function buildFields(names, target) {
                var parent = byId(target), row = element('div', null, 'h-data-row');
                parent.appendChild(row);
                names.forEach(function (name) {
                    var f = camposMap[name];
                    var codes = {TipoId:'221',NumeroId:'222',Nombres:'223',EstadoCivil:'224',RucSucesion:'230',DenominacionSucesion:'231'};
                    var display = codes[name] ? Object.assign({},f,{Etiqueta:codes[name] + ' · ' + f.Etiqueta}) : f;
                    var input = fieldControl(display, doc.Datos[name], row, 'hDato');
                    if (name === 'InformarValores') { input.value = 'SI'; doc.Datos[name] = 'SI'; input.disabled = true; }
                    input.addEventListener('input', function () {
                        doc.Datos[name] = input.value; dirty = true; conditional(); calculate();
                    });
                });
            }
            buildFields(['FechaDefuncion','FechaAceptacion','FechaDonacion'], 'hPeriodoContenedor');
            buildFields(['InformarValores','Parentesco','Discapacidad','PorcentajeDiscapacidad','Testamento','TotalHerederos','MantieneRepresentante','BienesExterior','SucesionIndivisa'], 'hPreguntasContenedor');
            buildFields(['HijoMenor'], 'hMenorContenedor');
            buildFields(['ConyugeSinHijos'], 'hConyugeExencionContenedor');
            buildFields(['TipoId','NumeroId','Nombres','EstadoCivil'], 'hCausanteContenedor');
            buildFields(['FechaTestamento','RucSucesion','DenominacionSucesion'], 'hSucesionContenedor');
            buildFields(['Representante','TipoIdRepresentante','NumeroIdRepresentante','NombresRepresentante'], 'hRepresentanteContenedor');
            buildFields(['Retenciones731','CreditoExterior732','LimiteCreditoExterior','PresuncionDonacion','Municipal733'], 'hCreditoContenedor');
            buildFields(['PagoPrevio890','Imputacion897','Imputacion898','Imputacion899'], 'hValoresContenedor');
            buildFields(['Interes903','Multa904'], 'hRecargosContenedor');
            byId('hBeneficiarioInfo').appendChild(resumenRow('Beneficiario', config.Beneficiario.Nombres));
            byId('hBeneficiarioInfo').appendChild(resumenRow('Identificación', config.Beneficiario.Identificacion));

            /* Build Modular Cards for Tables */
            for (var tIdx = 0; tIdx < config.Tablas.length; tIdx++) {
                (function (t) {
                    doc.Tablas[t.Codigo] = doc.Tablas[t.Codigo] || [];
                    var isIngreso = t.Codigo.indexOf('3') === 0;
                    var isDeducible = t.Codigo.indexOf('4') === 0;
                    var parentCard = byId(t.Codigo === 'DON' ? 'hDonantesCards' : isIngreso ? 'hIngresosCards' : isDeducible ? 'hDeduccionesCards' : 'hExencionesCards');
                    if (!parentCard) return;

                    var card = element('div', null, 'h-cat-card');
                    card.id = 'hCatCard_' + t.Codigo;

                    var header = element('div', null, 'h-cat-header');
                    var left = element('div', null, 'h-cat-left');
                    var badge = element('span', t.Codigo === 'EX' ? 'Casillas 524 / 534' : 'Casillero ' + t.Codigo, 'h-cat-badge');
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
                var total = 0, valueTotal = 0, quantity = 0;
                for (var rIdx = 0; rIdx < rows.length; rIdx++) {
                    total += portion(t,rows[rIdx]);
                    valueTotal += Number(rows[rIdx].ValorTotal || 0);
                    quantity += rows[rIdx].Campos.Cantidad ? Number(rows[rIdx].Campos.Cantidad) : 1;
                }

                byId('hCantidad' + t.Codigo).textContent = count + (count === 1 ? ' registro' : ' registros');
                byId('hSubtotal' + t.Codigo).textContent = t.Codigo === 'DON' ? '' : t.Codigo === 'EX' ? '534 · Total exonerado: ' + money(total) : t.Codigo.indexOf('4') === 0 ? 'Total deducibles: ' + money(valueTotal) + ' · Monto asumido: ' + money(total) : quantity + ' bienes / derechos · Valor total: ' + money(valueTotal) + ' · Porción: ' + money(total);

                if (!count) {
                    var empty = element('div', 'Sin registros ingresados en esta categor\u00eda.', 'h-empty-state');
                    wrap.appendChild(empty);
                    return;
                }

                var table = element('table'), head = element('thead'), tr = element('tr');
                for (var fIdx = 0; fIdx < t.Campos.length; fIdx++) {
                    if (t.Campos[fIdx].Condicion === 'DONACION' && doc.Modalidad !== 'DONACION') continue;
                    tr.appendChild(element('th', t.Campos[fIdx].Etiqueta));
                }
                if (t.Codigo !== 'DON') {
                tr.appendChild(element('th', t.EtiquetaValor, 'h-money'));
                if (t.Codigo !== 'EX') {
                    tr.appendChild(element('th', '% Cuota', 'h-quota'));
                    tr.appendChild(element('th', 'Valor Porci\u00f3n', 'h-money'));
                }
                }
                tr.appendChild(element('th', 'Acciones'));
                head.appendChild(tr); table.appendChild(head);

                var tbody = element('tbody');
                for (var rowIdx = 0; rowIdx < rows.length; rowIdx++) {
                    (function (rowIndex, rowData) {
                        var r = element('tr');
                        for (var fIdx = 0; fIdx < t.Campos.length; fIdx++) {
                            var f = t.Campos[fIdx];
                            if (f.Condicion === 'DONACION' && doc.Modalidad !== 'DONACION') continue;
                            var text = f.Multiple ? selectedValues(rowData.Campos[f.Nombre]).join(' \u00b7 ') : (rowData.Campos[f.Nombre] || '');
                            r.appendChild(element('td', text));
                        }
                        if (t.Codigo !== 'DON') {
                        r.appendChild(element('td', money(rowData.ValorTotal), 'h-money'));
                        if (t.Codigo !== 'EX') {
                            r.appendChild(element('td', (rowData.Cuota || 0) + '%', 'h-quota'));
                            r.appendChild(element('td', money(portion(t,rowData)), 'h-money'));
                        }
                        }
                        var actions = element('td');
                        var edit = element('button', 'Editar', 'h-btn h-btn-secondary');
                        edit.type = 'button'; edit.disabled = readOnly;
                        edit.addEventListener('click', function () { openRow(t, rowIndex); });
                        actions.appendChild(edit);

                        var del = element('button', 'Eliminar', 'h-btn h-btn-danger');
                        del.type = 'button'; del.disabled = readOnly;
                        del.addEventListener('click', function () {
                            if (t.Codigo === 'DON' && donorUsed(rowData.Campos.NumeroId)) {
                                alert('Cambie el donante de sus bienes antes de eliminarlo.'); return;
                            }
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

            function donorUsed(id) {
                return config.Tablas.some(function(t) { return t.Codigo.indexOf('3') === 0 && (doc.Tablas[t.Codigo] || []).some(function(r) {return r.Campos.Donante === id;}); });
            }

            /* Modal Row Dialog Logic */
            function openRow(t, index) {
                editing = { table: t, index: index };
                var row = index < 0 ? { Campos: { FechaEscritura: doc.Datos.FechaDonacion || '', Ubicacion: doc.Datos.BienesExterior === 'SI' ? '' : 'Ecuador' }, ValorTotal: '', Cuota: 100 } : doc.Tablas[t.Codigo][index];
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
                    if (f.Nombre === 'Donante') {
                        f = Object.assign({}, f, { Opciones:(doc.Tablas.DON || []).map(function(d) {return d.Campos.NumeroId;}) });
                    }
                    if (f.Nombre === 'Ubicacion' && doc.Datos.BienesExterior !== 'SI') f = Object.assign({},f,{ Opciones:['Ecuador'] });
                    var input = fieldControl(f, row.Campos[f.Nombre], byId('hFilaCampos'), 'hFila');
                    input.required = true;
                    input.addEventListener('input', conditionalRow);
                }
                if (t.Codigo !== 'DON') {
                var total = fieldControl({ Nombre: 'ValorTotal', Etiqueta: t.EtiquetaValor, Tipo: 'money' }, row.ValorTotal, byId('hFilaCampos'), 'hFila');
                total.required = true;

                if (t.Codigo !== 'EX') {
                    var cuota = fieldControl({ Nombre: 'Cuota', Etiqueta: '% Cuota / porci\u00f3n', Tipo: 'percent' }, row.Cuota, byId('hFilaCampos'), 'hFila');
                    cuota.required = true;
                    var portion = fieldControl({ Nombre: 'Porcion', Etiqueta: 'Valor calculado de la porci\u00f3n', Tipo: 'text' }, '', byId('hFilaCampos'), 'hFila');
                    portion.readOnly = true; portion.parentElement.className = (portion.parentElement.className ? portion.parentElement.className + ' ' : '') + 'h-field-wide';
                    var preview = function () {
                        var condition = byId('hFilaCondicionDonacion');
                        var factor = doc.Modalidad === 'DONACION' && condition ? (condition.value === 'Nuda propiedad' ? .4 : condition.value === 'Derecho de usufructo' ? .6 : 1) : 1;
                        portion.value = money(round(Number(total.value || 0) * Number(cuota.value || 0) / 100 * factor));
                    };
                    total.addEventListener('input', preview); cuota.addEventListener('input', preview);
                    var conditionInput = byId('hFilaCondicionDonacion'); if (conditionInput) conditionInput.addEventListener('input',preview);
                    preview();
                }
                }
                conditionalRow();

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
                    if (ctrl.readOnly || ctrl.disabled) continue;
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
                    ValorTotal: editing.table.Codigo === 'DON' ? 0 : Number(byId('hFilaValorTotal').value),
                    Cuota: editing.table.Codigo === 'EX' || editing.table.Codigo === 'DON' ? 100 : Number(byId('hFilaCuota').value),
                    Porcion: 0
                };
                for (var fIdx = 0; fIdx < editing.table.Campos.length; fIdx++) {
                    var f = editing.table.Campos[fIdx];
                    row.Campos[f.Nombre] = byId('hFila' + f.Nombre).value.trim();
                }
                var rows = doc.Tablas[editing.table.Codigo];
                if (editing.table.Codigo === 'DON') {
                    if (row.Campos.FechaEscritura !== doc.Datos.FechaDonacion || rows.some(function(d,i) {return i !== editing.index && d.Campos.NumeroId === row.Campos.NumeroId;})) {
                        byId('hFilaError').textContent = 'La fecha debe coincidir con el período y la identificación no puede duplicarse.'; byId('hFilaError').hidden = false; return;
                    }
                    if (editing.index >= 0) {
                        var oldId = rows[editing.index].Campos.NumeroId;
                        config.Tablas.filter(function(t) {return t.Codigo.indexOf('3') === 0;}).forEach(function(t) {
                            doc.Tablas[t.Codigo].forEach(function(r) {if (r.Campos.Donante === oldId) r.Campos.Donante = row.Campos.NumeroId;});
                        });
                    }
                }
                if (editing.index < 0) rows.push(row); else rows[editing.index] = row;
                dirty = true;
                renderTable(editing.table);
                if (editing.table.Codigo === 'DON') config.Tablas.filter(function(t) {return t.Codigo.indexOf('3') === 0;}).forEach(renderTable);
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

            function conditional() {
                config.Campos.forEach(function (f) {
                    var input = byId('hDato' + f.Nombre);
                    if (!input) return;
                    var show = isVisible(f);
                    input.parentElement.hidden = !show;
                    if (!show) { input.value = ''; delete doc.Datos[f.Nombre]; }
                });
                var inheritance = doc.Modalidad === 'HERENCIA';
                byId('hCausanteSection').hidden = !inheritance;
                byId('hDonantesSection').hidden = inheritance;
                byId('hDeduccionesSection').hidden = !inheritance;
                byId('hRepresentanteSection').hidden = doc.Datos.MantieneRepresentante !== 'SI';
                byId('hCreditoExteriorAyuda').hidden = doc.Datos.BienesExterior !== 'SI';
                byId('hValoresOriginal').hidden = doc.Datos.TipoDeclaracion === 'SUSTITUTIVA';
                byId('hReduccionMenor').hidden = !inheritance || doc.Datos.Parentesco !== 'Hijo';
                byId('hReduccionDiscapacidad').hidden = !inheritance || doc.Datos.Parentesco !== 'Hijo';
                byId('hSriCampos').hidden = !byId('hDeclarado').checked;
                var info = byId('hBeneficiarioInfo');
                var old = byId('hSujetoInfo'); if (old) info.removeChild(old);
                var subject = element('div'); subject.id = 'hSujetoInfo';
                subject.appendChild(resumenRow('107 · Sujeto declarante',doc.Datos.MantieneRepresentante === 'SI' ? (doc.Datos.Representante || 'Pendiente') : 'CONTRIBUYENTE'));
                subject.appendChild(resumenRow('204 · Parentesco o relación con el fallecido / donante',doc.Datos.Parentesco || 'Pendiente'));
                if (inheritance) {
                    subject.appendChild(resumenRow('205 · Grupo prioritario: persona con discapacidad',doc.Datos.Discapacidad === 'SI' ? 'Sí' : doc.Datos.Discapacidad === 'NO' ? 'No' : 'Pendiente'));
                    subject.appendChild(resumenRow('206 · Porcentaje de discapacidad',doc.Datos.Discapacidad === 'SI' ? (doc.Datos.PorcentajeDiscapacidad || 'Pendiente') + (doc.Datos.PorcentajeDiscapacidad ? ' %' : '') : '0 %'));
                }
                info.appendChild(subject);
                function infoDate(value) { return value ? value.split('-').reverse().join('/') : 'Pendiente'; }
                byId('hInfoTotalHerederos').textContent = doc.Datos.TotalHerederos || 'Pendiente';
                byId('hInfoFechaDefuncion').textContent = infoDate(doc.Datos.FechaDefuncion);
                byId('hInfoFechaAceptacion').textContent = infoDate(doc.Datos.FechaAceptacion);
                byId('hInfoAceptacionFila').hidden = !isVisible(camposMap.FechaAceptacion);
                if (currentStep > 1) byId('hModalidad').disabled = true;
                else byId('hModalidad').disabled = readOnly;
            }
            function round(value) { return Math.round((value + Number.EPSILON) * 100) / 100; }
            function portion(t,row) {
                if (t.Codigo === 'DON') return 0;
                var condition = doc.Modalidad === 'DONACION' && t.Codigo === '332' ? row.Campos.CondicionDonacion : '';
                var factor = condition === 'Nuda propiedad' ? .4 : condition === 'Derecho de usufructo' ? .6 : 1;
                return round(Number(row.ValorTotal || 0) * (t.Codigo === 'EX' ? 1 : Number(row.Cuota || 0) / 100) * factor);
            }
            function amount(name) { return Number(doc.Datos[name] || 0); }
            var calc = {};
            function calculate() {
                var totals = {}, income = 0, deductions = 0;
                config.Tablas.forEach(function (t) {
                    var rows = doc.Tablas[t.Codigo] || [], sum = 0;
                    rows.forEach(function (r) { sum += portion(t,r); });
                    totals[t.Codigo] = t.Codigo.indexOf('4') === 0 && doc.Modalidad !== 'HERENCIA' ? 0 : round(sum);
                    if (t.Codigo.indexOf('3') === 0) income += sum;
                    if (t.Codigo.indexOf('4') === 0 && doc.Modalidad === 'HERENCIA') deductions += sum;
                });
                totals['411'] = doc.Modalidad === 'HERENCIA' ? (doc.Tablas['431'] || []).reduce(function(sum,r) { return sum + Number(r.Campos.Comprobantes || 0); },0) : 0;
                ['431','432'].forEach(function(code) { totals[code === '431' ? '421' : '422'] = doc.Modalidad === 'HERENCIA' ? round((doc.Tablas[code] || []).reduce(function(sum,r) { return sum + round(Number(r.ValorTotal || 0)); },0)) : 0; });
                byId('hComprobantes411').textContent = totals['411'];
                [['hDeducibles421',totals['421']],['hAsumido431',totals['431']],['hDeducibles422',totals['422']],['hAsumido432',totals['432']]].forEach(function(item) { byId(item[0]).textContent = money(item[1]); });
                var first = doc.Modalidad === 'HERENCIA' && ['Hijo','Padre','Madre'].indexOf(doc.Datos.Parentesco) >= 0;
                var ex = totals.EX || 0;
                if (historica() && (first || doc.Datos.ConyugeSinHijos === 'SI')) ex += Math.max(0, income - deductions - ex);
                var base = round(Math.max(0, income - deductions - ex));
                var date = fechaHecho(), year = date.slice(0,4), bands = config.Tarifas[year], tax = null, note = '';
                if (!date) note = 'Complete las fechas en Período para determinar el ejercicio tributario.';
                else if (!bands) note = 'Ejercicio ' + year + ' sin tabla oficial soportada. Puede guardar avance; requiere una tabla verificada para continuar a revisión.';
                else for (var i = 0; i < bands.length; i++) {
                    if (base <= bands[i][1]) { tax = round(bands[i][2] + (base - bands[i][0]) * bands[i][3]); break; }
                }
                var child = doc.Modalidad === 'HERENCIA' && doc.Datos.Parentesco === 'Hijo';
                var degree = amount('PorcentajeDiscapacidad');
                var benefit = child && doc.Datos.Discapacidad === 'SI' && degree >= 30 ? (degree >= 85 ? 1 : degree >= 75 ? .8 : degree >= 50 ? .7 : .6) : 0;
                var minor = tax == null ? null : child && doc.Datos.HijoMenor === 'SI' ? tax : 0;
                var disability = tax == null ? null : minor > 0 ? 0 : round(tax * benefit);
                var reduction = tax == null ? null : first && !historica() ? round((tax - minor - disability) / 2) : 0;
                var caused = tax == null ? null : round(Math.max(0, tax - minor - disability - reduction));
                var c731 = doc.Modalidad === 'DONACION' ? round(amount('Retenciones731')) : 0;
                var c732 = caused == null ? null : doc.Datos.BienesExterior === 'SI' ? round(Math.min(amount('CreditoExterior732'), amount('LimiteCreditoExterior'), caused)) : 0;
                var c733 = doc.Modalidad === 'DONACION' && doc.Datos.PresuncionDonacion === 'SI' ? round(amount('Municipal733')) : 0;
                var payable = caused == null ? null : round(Math.max(0, caused - c731 - c732 - c733));
                var pending = payable == null ? null : round(Math.max(0, payable - amount('Imputacion898')));
                calc = { totals:totals, income:round(income), deductions:round(deductions), exemptions:round(ex), base:base, tax:tax, minor:minor, disability:disability, reduction:reduction, caused:caused, c731:c731, c732:c732, c733:c733, payable:payable, pending:pending,
                    final:pending == null ? null : round(pending + amount('Interes903') + amount('Multa904')), date:date, year:year };
                [['hTotalIngresos',income],['hTotalDeducibles',deductions],['hTotalExenciones',ex],['hLiqBase',base],['hLiqImpuesto',tax],['hLiqMenor',minor],['hLiqDiscapacidad',disability],['hLiqReduccion',reduction],['hLiqCausado',caused],['hImpuestoPagar',payable],['hImpuestoPendiente',pending],['hTotalPagar',calc.final]].forEach(function (item) { byId(item[0]).textContent = money(item[1]); });
                byId('hLiqPrimerGradoRespuesta').textContent = first ? 'Sí' : 'No';
                byId('hLiqDiscapacidadRespuesta').textContent = child && doc.Datos.HijoMenor !== 'SI' && doc.Datos.Discapacidad === 'SI' ? 'Sí' : 'No';
                byId('hExencionPrimerGrado').hidden = !historica() || !first;
                byId('hExencion536').textContent = money(historica() && first ? Math.max(0,income-deductions-(totals.EX || 0)) : 0);
                byId('hExencionConyuge').hidden = !historica() || doc.Datos.Parentesco !== 'Cónyuge';
                byId('hExencion537').textContent = money(historica() && doc.Datos.ConyugeSinHijos === 'SI' ? Math.max(0,income-deductions-(totals.EX || 0)) : 0);
                byId('hAvisoCalculo').textContent = note || 'Ejercicio fiscal: ' + year + '. LRTI art. 36(d). Reducciones exclusivas de herencias / legados; el cónyuge no constituye primer grado de consanguinidad.';
                byId('hPeriodoResumen').textContent = 'Obligación ' + (doc.Modalidad === 'HERENCIA' ? '1088 · Herencias / legados' : '1087 · Donaciones') + ' · Hecho generador: ' + (date || 'Pendiente') + ' · Ejercicio: ' + (year || 'Pendiente');
                var donors = doc.Tablas.DON || [], local = donors.filter(function (d) { return (d.Campos.PaisResidencia || '').trim().toLowerCase() === 'ecuador'; }).length;
                byId('hDonantesTotales').textContent = '298 · Donantes locales: ' + local + ' / 299 · Donantes del exterior: ' + donors.filter(function(d) {return (d.Campos.PaisResidencia || '').trim() && d.Campos.PaisResidencia.trim().toLowerCase() !== 'ecuador';}).length;
                if (currentStep === 4) renderResumen();
            }
            function renderResumen() {
                var container = byId('hResumenContenedor'); clearChildren(container);
                function card(title, rows, step) {
                    var c = element('div',null,'h-resumen-card'), h = element('div',null,'h-resumen-card-header'), body = element('div',null,'h-resumen-card-body');
                    h.appendChild(element('span',title)); h.appendChild(editStepBtn(step,'Editar'));
                    rows.forEach(function (r) { body.appendChild(resumenRow(r[0], r[1])); });
                    c.appendChild(h); c.appendChild(body); container.appendChild(c);
                }
                card('Período y beneficiario', [['Modalidad',doc.Modalidad === 'HERENCIA' ? 'Herencia / Legado' : 'Donación'],['Hecho generador',calc.date],['Ejercicio fiscal',calc.year],['Beneficiario',config.Beneficiario.Nombres],['Identificación',config.Beneficiario.Identificacion],['Parentesco',doc.Datos.Parentesco]],1);
                var persons = doc.Modalidad === 'HERENCIA' ? [['Causante',doc.Datos.Nombres],['Identificación',doc.Datos.NumeroId],['Fallecimiento',doc.Datos.FechaDefuncion]] : (doc.Tablas.DON || []).map(function (d) { return [d.Campos.Nombres,d.Campos.NumeroId + ' · ' + d.Campos.PaisResidencia]; });
                if (doc.Datos.MantieneRepresentante === 'SI') persons.push(['Representante',doc.Datos.NombresRepresentante + ' · ' + doc.Datos.NumeroIdRepresentante]);
                card(doc.Modalidad === 'HERENCIA' ? 'Causante / Representante' : 'Donantes / Representante',persons,3);
                var assets = config.Tablas.filter(function(t) {return t.Codigo.indexOf('3') === 0;}).map(function(t) {
                    var rows = doc.Tablas[t.Codigo] || [], value = 0, quantity = 0;
                    rows.forEach(function(r) {value += Number(r.ValorTotal); quantity += r.Campos.Cantidad ? Number(r.Campos.Cantidad) : 1;});
                    return [t.Codigo + ' · ' + t.Titulo,quantity + ' bienes / derechos · Total ' + money(value) + ' · Porción ' + money(calc.totals[t.Codigo])];
                });
                assets.push(['399 · Porción recibida',money(calc.income)]); card('Bienes y derechos',assets,3);
                if (doc.Modalidad === 'HERENCIA') card('Deducibles',[['411 · Número de comprobantes',calc.totals['411']],['421 · Total gastos',money(calc.totals['421'])],['431 · Gastos asumidos',money(calc.totals['431'])],['422 · Total deudas',money(calc.totals['422'])],['432 · Deudas asumidas',money(calc.totals['432'])],['499 · Total porción asumida',money(calc.deductions)]],3);
                var exemptions = [['524 · Leyes especiales',(doc.Tablas.EX || []).map(function(r) {return r.Campos.BaseLegal;}).join(', ') || 'Sin registros'],['534 · Otras exoneraciones por leyes especiales',money(calc.totals.EX)]];
                if (!byId('hExencionPrimerGrado').hidden) exemptions.push(['526 · Primer grado de consanguinidad','Sí'],['536 · Exoneración primer grado',byId('hExencion536').textContent]);
                if (!byId('hExencionConyuge').hidden) exemptions.push(['527 · Cónyuge sin hijos',doc.Datos.ConyugeSinHijos],['537 · Exoneración cónyuge',byId('hExencion537').textContent]);
                exemptions.push(['599 · Total exenciones',money(calc.exemptions)]); card('Exenciones',exemptions,3);
                var taxRows = [['631 · Total base gravada imponible',money(calc.base)],['632 · Impuesto antes de reducciones',money(calc.tax)]];
                if (doc.Modalidad === 'HERENCIA' && doc.Datos.Parentesco === 'Hijo') taxRows.push(['623 · Hijo menor de edad',doc.Datos.HijoMenor],['633 · Reducción hijo menor',money(calc.minor)],['624 · Hijo mayor con discapacidad',byId('hLiqDiscapacidadRespuesta').textContent],['634 · Reducción por discapacidad',money(calc.disability)]);
                taxRows.push(['625 · Primer grado',byId('hLiqPrimerGradoRespuesta').textContent],['635 · Reducción primer grado',money(calc.reduction)],['699 · Impuesto causado',money(calc.caused)]);
                card('Cálculo de base e impuesto',taxRows,3);
                var payment = [];
                if (doc.Modalidad === 'DONACION') payment.push(['731 · Retenciones',money(calc.c731)]);
                if (doc.Datos.BienesExterior === 'SI') payment.push(['732 · Crédito exterior aplicado',money(calc.c732)]);
                if (doc.Datos.PresuncionDonacion === 'SI') payment.push(['733 · Municipal',money(calc.c733)]);
                payment.push(['799 · Impuesto a pagar',money(calc.payable)]);
                payment.push(['890 · Pago previo',money(amount('PagoPrevio890'))],['897 · Imputado a interés',money(amount('Imputacion897'))],['898 · Imputado al impuesto',money(amount('Imputacion898'))],['899 · Imputado a multa',money(amount('Imputacion899'))]);
                payment.push(['902 · Total impuesto a pagar',money(calc.pending)],['903 · Interés registrado de SRI',money(amount('Interes903'))],['904 · Multa registrada de SRI',money(amount('Multa904'))],['999 · TOTAL A PAGAR (902 + 903 + 904)',money(calc.final)]);
                card('Créditos y valores a pagar',payment,3);
                renderResumenTablas();
            }

            function renderResumenTablas() {
                var target = byId('hResumenTablasContenedor');
                if (!target) return;
                clearChildren(target);

                var table332 = config.Tablas.filter(function(t) { return t.Codigo === '332'; })[0];
                var rows332 = doc.Tablas['332'] || [];

                var cardInmuebles = element('div', null, 'nm-sri-table-card');
                cardInmuebles.appendChild(element('div', 'LISTA DE BIENES INMUEBLES', 'nm-sri-table-title'));

                var wrapInmuebles = element('div', null, 'nm-sri-table-wrap');
                var t = element('table', null, 'nm-sri-table');
                var thead = element('thead');
                var trh = element('tr');
                var headers = [
                    'Tipo de inmueble',
                    'Clave catastral o número de predio',
                    'Ubicación',
                    'País',
                    'Provincia',
                    'Cantón',
                    'Avalúo comercial',
                    'Condición de la donación',
                    '(%) Valor Imponible',
                    'Valor Imponible',
                    '(%) Cuota / porción',
                    'Valor de la porción'
                ];
                headers.forEach(function(h) { trh.appendChild(element('th', h)); });
                thead.appendChild(trh);
                t.appendChild(thead);

                var tbody = element('tbody');
                if (!rows332.length) {
                    var trEmpty = element('tr');
                    var tdEmpty = element('td', 'Sin bienes inmuebles declarados.');
                    tdEmpty.colSpan = 12;
                    tdEmpty.style.padding = '10px';
                    tdEmpty.style.color = '#64748b';
                    trEmpty.appendChild(tdEmpty);
                    tbody.appendChild(trEmpty);
                } else {
                    rows332.forEach(function(r) {
                        var tr = element('tr');
                        var esExt = (r.Campos.Ubicacion || '').toLowerCase().indexOf('exterior') >= 0;
                        var ubicacionTxt = esExt ? 'EN EL EXTERIOR' : 'EN EL ECUADOR';
                        var paisTxt = esExt ? (r.Campos.Pais || '') : (r.Campos.Pais || 'ECUADOR');
                        var provTxt = esExt ? '' : (r.Campos.Provincia || '');
                        var cantonTxt = esExt ? '' : (r.Campos.Canton || '');
                        var avaluo = Number(r.ValorTotal || 0);
                        var condDon = r.Campos.CondicionDonacion || (doc.Modalidad === 'DONACION' ? 'SELECCIONE' : 'SELECCIONE');
                        var pctImponible = '0.0';
                        var valImponible = '0.0';
                        if (doc.Modalidad === 'DONACION') {
                            if (condDon === 'Nuda propiedad') { pctImponible = '40.0'; valImponible = money(round(avaluo * 0.4)); }
                            else if (condDon === 'Derecho de usufructo') { pctImponible = '60.0'; valImponible = money(round(avaluo * 0.6)); }
                            else if (condDon === 'Sin reservas') { pctImponible = '100.0'; valImponible = money(avaluo); }
                        }
                        var cuotaTxt = Number(r.Cuota || 0).toFixed(2);
                        var porcionVal = money(table332 ? portion(table332, r) : round(avaluo * Number(r.Cuota || 0) / 100));

                        tr.appendChild(element('td', (r.Campos.Tipo || '').toUpperCase()));
                        tr.appendChild(element('td', r.Campos.Predio || ''));
                        tr.appendChild(element('td', ubicacionTxt));
                        tr.appendChild(element('td', (paisTxt || '').toUpperCase()));
                        tr.appendChild(element('td', (provTxt || '').toUpperCase()));
                        tr.appendChild(element('td', (cantonTxt || '').toUpperCase()));
                        tr.appendChild(element('td', money(avaluo), 'text-right'));
                        tr.appendChild(element('td', condDon.toUpperCase()));
                        tr.appendChild(element('td', pctImponible));
                        tr.appendChild(element('td', valImponible, valImponible !== '0.0' ? 'text-right' : ''));
                        tr.appendChild(element('td', cuotaTxt));
                        tr.appendChild(element('td', porcionVal, 'text-right'));
                        tbody.appendChild(tr);
                    });
                }
                t.appendChild(tbody);
                wrapInmuebles.appendChild(t);
                cardInmuebles.appendChild(wrapInmuebles);
                target.appendChild(cardInmuebles);

                var otrasTablas = [
                    { cod: '333', title: 'LISTA DE VEHÍCULOS MOTORIZADOS', cols: ['Tipo', 'Ubicación', 'País', 'Placa / RAMV / CPN', 'Total avalúos comerciales', '(%) Cuota / porción', 'Valor de la porción'],
                      map: function(r, tDef) {
                        return [r.Campos.Tipo || '', (r.Campos.Ubicacion || '').toLowerCase().indexOf('exterior') >= 0 ? 'EN EL EXTERIOR' : 'EN EL ECUADOR', r.Campos.Pais || 'ECUADOR', r.Campos.Identificacion || '', money(r.ValorTotal), Number(r.Cuota || 0).toFixed(2), money(portion(tDef, r))];
                      }
                    },
                    { cod: '334', title: 'LISTA DE DINERO EN EFECTIVO Y ACREENCIAS', cols: ['Tipo', 'Ubicación', 'País', 'Identificación', 'Institución financiera', 'Documento / Cuenta', 'Valor total', '(%) Cuota / porción', 'Valor de la porción'],
                      map: function(r, tDef) {
                        return [r.Campos.Tipo || '', (r.Campos.Ubicacion || '').toLowerCase().indexOf('exterior') >= 0 ? 'EN EL EXTERIOR' : 'EN EL ECUADOR', r.Campos.Pais || 'ECUADOR', r.Campos.Identificacion || '', r.Campos.Institucion || '', r.Campos.Documento || '', money(r.ValorTotal), Number(r.Cuota || 0).toFixed(2), money(portion(tDef, r))];
                      }
                    },
                    { cod: '335', title: 'LISTA DE DERECHOS REPRESENTATIVOS DE CAPITAL', cols: ['Tipo', 'Ubicación', 'País', 'Identificación', 'Razón social / Institución', 'Cantidad de derechos', 'Valor total', '(%) Cuota / porción', 'Valor de la porción'],
                      map: function(r, tDef) {
                        return [r.Campos.Tipo || '', (r.Campos.Ubicacion || '').toLowerCase().indexOf('exterior') >= 0 ? 'EN EL EXTERIOR' : 'EN EL ECUADOR', r.Campos.Pais || 'ECUADOR', r.Campos.Identificacion || '', r.Campos.Institucion || '', r.Campos.Cantidad || '1', money(r.ValorTotal), Number(r.Cuota || 0).toFixed(2), money(portion(tDef, r))];
                      }
                    },
                    { cod: '336', title: 'LISTA DE OTROS MUEBLES Y DERECHOS', cols: ['Tipo', 'Ubicación', 'País', 'Cantidad', 'Avalúo comercial total', '(%) Cuota / porción', 'Valor de la porción'],
                      map: function(r, tDef) {
                        return [r.Campos.Tipo || '', (r.Campos.Ubicacion || '').toLowerCase().indexOf('exterior') >= 0 ? 'EN EL EXTERIOR' : 'EN EL ECUADOR', r.Campos.Pais || 'ECUADOR', r.Campos.Cantidad || '1', money(r.ValorTotal), Number(r.Cuota || 0).toFixed(2), money(portion(tDef, r))];
                      }
                    }
                ];

                otrasTablas.forEach(function(ot) {
                    var tDef = config.Tablas.filter(function(tbl) { return tbl.Codigo === ot.cod; })[0];
                    var rows = doc.Tablas[ot.cod] || [];
                    if (!rows.length) return;
                    var c = element('div', null, 'nm-sri-table-card');
                    c.appendChild(element('div', ot.title, 'nm-sri-table-title'));
                    var w = element('div', null, 'nm-sri-table-wrap');
                    var tbl = element('table', null, 'nm-sri-table');
                    var thd = element('thead'), trHead = element('tr');
                    ot.cols.forEach(function(col) { trHead.appendChild(element('th', col)); });
                    thd.appendChild(trHead); tbl.appendChild(thd);
                    var tbd = element('tbody');
                    rows.forEach(function(r) {
                        var trRow = element('tr');
                        var vals = ot.map(r, tDef);
                        vals.forEach(function(v, idx) {
                            var isMoney = idx >= vals.length - 3;
                            trRow.appendChild(element('td', v, isMoney ? 'text-right' : ''));
                        });
                        tbd.appendChild(trRow);
                    });
                    tbl.appendChild(tbd); w.appendChild(tbl); c.appendChild(w); target.appendChild(c);
                });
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
            if (currentStep < 1 || currentStep > 5) currentStep = 1;

            function validateStage(stage) {
                var names = ['FechaDefuncion','FechaAceptacion','FechaDonacion'];
                if (stage >= 2) names = names.concat(['InformarValores','Parentesco','Discapacidad','Testamento','TotalHerederos','MantieneRepresentante','BienesExterior','SucesionIndivisa']);
                if (stage >= 3) names = names.concat(['TipoId','NumeroId','Nombres','EstadoCivil','PorcentajeDiscapacidad','FechaTestamento','Representante','TipoIdRepresentante','NumeroIdRepresentante','NombresRepresentante','RucSucesion','DenominacionSucesion','HijoMenor','ConyugeSinHijos','PresuncionDonacion']);
                var error = '';
                names.some(function(name) {
                    var f = camposMap[name], input = byId('hDato' + name);
                    if (isVisible(f) && (!input.value.trim() || (input.checkValidity && !input.checkValidity()))) { error = 'Complete ' + f.Etiqueta + '.'; return true; }
                    return false;
                });
                if (!error && doc.Modalidad === 'HERENCIA' && doc.Datos.FechaDefuncion >= '2016-07-21' && doc.Datos.FechaAceptacion < doc.Datos.FechaDefuncion) error = 'La aceptación no puede ser anterior al fallecimiento.';
                if (!error && stage >= 2 && doc.Modalidad === 'HERENCIA' && amount('TotalHerederos') < 1) error = 'Debe existir al menos un heredero / legatario.';
                if (!error && stage >= 3) {
                    if (doc.Datos.MantieneRepresentante === 'SI' && doc.Datos.Representante === 'NINGUNO') error = 'Seleccione Tutor, Curador o Apoderado.';
                    if (doc.Datos.Discapacidad === 'SI' && amount('PorcentajeDiscapacidad') <= 0) error = 'El porcentaje de discapacidad debe ser mayor a cero.';
                    if (doc.Datos.RucSucesion && !/^\d{13}$/.test(doc.Datos.RucSucesion)) error = 'El RUC de sucesión debe contener 13 dígitos.';
                    if (doc.Modalidad === 'DONACION' && !doc.Tablas.DON.length) error = 'Registre al menos un donante.';
                    config.Tablas.forEach(function(t) {
                        if (t.Codigo === 'DON' && doc.Modalidad !== 'DONACION' || t.Codigo.indexOf('4') === 0 && doc.Modalidad !== 'HERENCIA') return;
                        (doc.Tablas[t.Codigo] || []).forEach(function(r) {
                            t.Campos.forEach(function(f) { if (rowVisible(f,r.Campos) && !r.Campos[f.Nombre]) error = 'Complete ' + f.Etiqueta + ' en ' + t.Titulo + '.'; });
                            if (r.Campos.Ubicacion === 'Exterior' && doc.Datos.BienesExterior !== 'SI') error = 'Revise los registros del exterior o habilite su respuesta en Preguntas.';
                            if (t.Codigo === 'DON' && r.Campos.FechaEscritura !== doc.Datos.FechaDonacion) error = 'La fecha de cada donante debe coincidir con el período.';
                            if (t.Codigo.indexOf('3') === 0 && doc.Modalidad === 'DONACION' && !doc.Tablas.DON.some(function(d) {return d.Campos.NumeroId === r.Campos.Donante;})) error = 'Seleccione un donante registrado para cada bien.';
                        });
                    });
                    if (calc.tax == null) error = byId('hAvisoCalculo').textContent;
                    if (amount('CreditoExterior732') > 0 && !doc.Datos.LimiteCreditoExterior) error = 'Registre el límite exterior verificado en SRI.';
                    if (amount('LimiteCreditoExterior') > calc.caused) error = 'El límite exterior no puede superar el impuesto causado.';
                    if (amount('Imputacion898') > calc.payable) error = 'La imputación al impuesto supera el impuesto a pagar.';
                    if (amount('Imputacion897') + amount('Imputacion898') + amount('Imputacion899') > amount('PagoPrevio890')) error = 'La imputación total supera el pago previo.';
                }
                byId('hPasoError').textContent = error; byId('hPasoError').hidden = !error;
                if (error && byId('hPasoError').scrollIntoView) byId('hPasoError').scrollIntoView({ behavior: 'smooth', block: 'center' });
                return !error;
            }

            function goToStep(step, restore) {
                if (step < 1 || step > 5) return;
                if (!restore && !readOnly && step > currentStep && !validateStage(Math.min(3,step - 1))) return;
                if (!restore && step !== currentStep) dirty = true;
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

                conditional();
                calculate();
                if (currentStep === 4) renderResumen();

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
                    config.Tablas.forEach(renderTable);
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
                var fVal = txtFechaSri ? txtFechaSri.value.trim() : '';
                var cVal = txtComprobanteSri ? txtComprobanteSri.value.trim() : '';
                doc.FechaSri = fVal;
                doc.ComprobanteSri = cVal;
                if (fVal && cVal) {
                    if (chkDeclarado) chkDeclarado.checked = true;
                    doc.DeclaradoSri = true;
                }

                if (finish) {
                    if (chkDeclarado && !chkDeclarado.checked) {
                        chkDeclarado.checked = true;
                        if (byId('hSriCampos')) byId('hSriCampos').hidden = false;
                    }
                    if (!doc.FechaSri) {
                        alert('Ingrese la fecha en la que se realiz\u00f3 la declaraci\u00f3n en el SRI.');
                        goToStep(5);
                        if (txtFechaSri) txtFechaSri.focus();
                        return false;
                    }
                    if (txtFechaSri && txtFechaSri.value) {
                        var fPartes = txtFechaSri.value.split('-');
                        if (fPartes.length === 3) {
                            var fIngreso = new Date(parseInt(fPartes[0], 10), parseInt(fPartes[1], 10) - 1, parseInt(fPartes[2], 10));
                            var hoy = new Date();
                            hoy.setHours(23, 59, 59, 999);
                            if (fIngreso > hoy) {
                                alert('La fecha de declaraci\u00f3n en el SRI no puede ser futura.');
                                goToStep(5);
                                if (txtFechaSri) txtFechaSri.focus();
                                return false;
                            }
                        }
                    }
                    if (!doc.ComprobanteSri) {
                        alert('Ingrese el n\u00famero de comprobante o formulario SRI registrado.');
                        goToStep(5);
                        if (txtComprobanteSri) txtComprobanteSri.focus();
                        return false;
                    }
                    doc.DeclaradoSri = true;
                    if (chkDeclarado) chkDeclarado.checked = true;
                }
                conditional();
                calculate();
                if (finish && !validateStage(3)) {
                    var errBox = byId('hPasoError');
                    var errMsg = (errBox && errBox.textContent) ? errBox.textContent : 'Revise los campos requeridos del formulario antes de continuar.';
                    alert(errMsg);
                    return false;
                }
                if (finish && !confirm('\u00bfEst\u00e1 seguro de finalizar este caso? Esta acci\u00f3n registrar\u00e1 el cierre en el flujo de An\u00e1lisis.')) {
                    return false;
                }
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
            goToStep(currentStep, true);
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
