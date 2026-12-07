<%@ Control Language="C#" AutoEventWireup="true" CodeBehind="AnalisisDocumentalRentaControl.ascx.cs" Inherits="AspxMvc.GestionTributaria.AnalisisDocumentalRentaControl" %>

<style type="text/css">
    .adr-wrap { border: 1px solid #cbd5e1; border-radius: 10px; background: #ffffff; padding: 18px; display: grid; gap: 16px; font-family: 'Segoe UI', Tahoma, Arial, sans-serif; box-shadow: 0 4px 14px rgba(15, 23, 42, 0.04); }
    .adr-excel-banner { background: linear-gradient(135deg, #0099cc 0%, #027aa3 100%); color: #ffffff; padding: 14px 18px; display: flex; justify-content: space-between; align-items: center; gap: 12px; border-radius: 8px 8px 0 0; border: 1px solid #007aa3; }
    .adr-excel-banner-title { margin: 0; font-size: 14px; font-weight: 800; letter-spacing: 0.03em; text-transform: uppercase; }
    .adr-excel-banner-ver { font-size: 12px; font-weight: 800; white-space: nowrap; background: rgba(255,255,255,0.18); padding: 3px 10px; border-radius: 999px; }
    .adr-excel-meta-wrap { border: 1px solid #94a3b8; border-radius: 8px; overflow: hidden; }
    .adr-excel-razon { background: #e2e8f0; padding: 9px 14px; font-size: 13px; font-weight: 800; color: #0f172a; border-bottom: 1px solid #94a3b8; display: flex; justify-content: space-between; align-items: center; flex-wrap: wrap; gap: 8px; }
    .adr-excel-meta-grid { display: grid; grid-template-columns: repeat(auto-fit, minmax(200px, 1fr)); background: #f8fafc; font-size: 12.5px; }
    .adr-excel-meta-cell { padding: 8px 14px; border-right: 1px solid #e2e8f0; border-bottom: 1px solid #e2e8f0; display: grid; gap: 2px; }
    .adr-excel-meta-cell strong { color: #64748b; text-transform: uppercase; font-size: 10.5px; letter-spacing: 0.04em; }
    .adr-badge { display: inline-flex; align-items: center; gap: 5px; padding: 3px 10px; border-radius: 999px; font-size: 11px; font-weight: 700; }
    .adr-badge-ok { background: #dcfce7; color: #166534; border: 1px solid #86efac; }
    .adr-badge-warn { background: #fef3c7; color: #92400e; border: 1px solid #fcd34d; }
    .adr-badge-info { background: #e0f2fe; color: #075985; border: 1px solid #7dd3fc; }
    .adr-upload-box { background: #f8fafc; border: 1.5px dashed #0284c7; border-radius: 8px; padding: 14px 16px; display: grid; gap: 12px; }
    .adr-upload-grid { display: flex; gap: 14px; align-items: flex-end; flex-wrap: wrap; }
    .adr-field-lbl { font-size: 11px; font-weight: 700; text-transform: uppercase; color: #475569; display: block; margin-bottom: 4px; letter-spacing: 0.03em; }
    .adr-select { padding: 7px 10px; border: 1px solid #cbd5e1; border-radius: 6px; font-size: 12.5px; background: #ffffff; color: #0f172a; min-width: 110px; }
    .adr-select:focus { outline: 2px solid #0284c7; border-color: #0284c7; }
    .adr-file-zone { display: flex; align-items: center; gap: 10px; flex-wrap: wrap; padding: 5px 10px; border: 1px solid #cbd5e1; border-radius: 6px; background: #ffffff; min-height: 36px; }
    .adr-file-status { font-size: 11.5px; color: #0369a1; font-weight: 600; }
    .adr-switch-btn { display: inline-flex; align-items: center; gap: 9px; cursor: pointer; user-select: none; font-size: 12px; font-weight: 700; color: #0f172a; padding: 6px 12px; border-radius: 6px; border: 1px solid #cbd5e1; background: #ffffff !important; box-shadow: none !important; transition: border-color .15s, background .15s; }
    .adr-switch-btn:hover { border-color: #0284c7; background: #f0f9ff !important; }
    .adr-switch-btn:focus-visible { outline: 2px solid #0284c7; outline-offset: 2px; }
    .adr-switch-track { width: 36px; height: 20px; background: #cbd5e1; border-radius: 999px; position: relative; transition: background .2s; flex-shrink: 0; display: inline-block; }
    .adr-switch-track::after { content: ''; position: absolute; top: 2px; left: 2px; width: 16px; height: 16px; border-radius: 50%; background: #ffffff; box-shadow: 0 1px 3px rgba(0,0,0,.25); transition: transform .2s; }
    .adr-switch-btn.is-on { border-color: #0099cc; background: #f0f9ff !important; }
    .adr-switch-btn.is-on .adr-switch-track { background: #0099cc; }
    .adr-switch-btn.is-on .adr-switch-track::after { transform: translateX(16px); }
    .adr-tabs-bar { display: flex; justify-content: space-between; align-items: flex-end; flex-wrap: wrap; gap: 10px; border-bottom: 2px solid #0099cc; padding-bottom: 0; }
    .adr-tabs { display: flex; gap: 6px; flex-wrap: wrap; }
    .adr-tab-btn { padding: 9px 18px; border: 1px solid #cbd5e1; border-bottom: none; border-radius: 8px 8px 0 0; background: #f1f5f9; color: #334155; font-size: 12.5px; font-weight: 700; cursor: pointer; transition: background .15s, color .15s; }
    .adr-tab-btn:hover { background: #e0f2fe; color: #075985; }
    .adr-tab-btn.active { background: #0099cc; color: #ffffff; border-color: #0099cc; }
    .adr-filter-bar { display: flex; align-items: center; gap: 10px; padding-bottom: 6px; flex-wrap: wrap; }
    .adr-filter-count { font-size: 11.5px; color: #475569; font-weight: 600; }
    .adr-sheet-wrap { overflow: auto; max-height: 68vh; border: 1px solid #0f172a; border-radius: 4px; }
    .adr-sheet { width: 100%; border-collapse: collapse; font-size: 12px; color: #0f172a; }
    .adr-sheet thead th { position: sticky; top: 0; z-index: 2; background: #0099cc; color: #ffffff; padding: 8px 10px; text-align: left; border: 1px solid #0f172a; font-weight: 800; white-space: nowrap; text-transform: uppercase; font-size: 11.5px; }
    .adr-sheet thead th:first-child { min-width: 280px; }
    .adr-sheet th.adr-th-cas { text-align: center; width: 78px; }
    .adr-sheet th.adr-th-num { text-align: right; min-width: 115px; }
    .adr-sheet thead th.adr-th-sub { background: #027aa3; font-size: 10.5px; padding: 6px 8px; top: 31px; }
    .adr-sheet td { padding: 7px 10px; border: 1px solid #475569; vertical-align: middle; background: #ffffff; line-height: 1.35; }
    .adr-sheet td.adr-cas { text-align: center; font-weight: 700; background: #f8fafc; width: 78px; }
    .adr-sheet tr.adr-sec-hdr td { background: #f1f5f9; font-weight: 800; font-size: 11.5px; text-transform: uppercase; border-top: 2px solid #0f172a; border-bottom: 2px solid #0f172a; padding: 8px 10px; color: #0c4a6e; }
    .adr-sheet tr.adr-row-gold td { background: #ffc000 !important; font-weight: 700; color: #000000; }
    .adr-sheet tr.adr-row-yellow td { background: #ffff99 !important; font-weight: 700; color: #000000; }
    .adr-sheet tr.adr-row-green td { background: #92d050 !important; font-weight: 800; color: #000000; }
    .adr-sheet tr.adr-row-grey td { background: #d9d9d9 !important; font-weight: 800; color: #000000; border-top: 2px solid #0f172a; }
    .adr-sheet tr.adr-calc td { background: #f1f5f9; font-weight: 700; }
    .adr-sheet tr.adr-row-hidden { display: none !important; }
    .adr-tab-panel-hidden { display: none !important; }
    .adr-num { text-align: right; font-variant-numeric: tabular-nums; white-space: nowrap; }
    .adr-tag-orig { display: inline-block; margin-left: 6px; font-size: 9.5px; font-weight: 700; padding: 1px 6px; border-radius: 4px; background: rgba(15,23,42,0.08); color: #334155; }
    .adr-rev { background: #fffbeb !important; color: #92400e; font-weight: 700; }
    .adr-mod { background: #ecfdf5 !important; border-left: 3px solid #10b981 !important; }
    .adr-input-num { width: 102px; text-align: right; padding: 5px 7px; border: 1px solid #64748b; border-radius: 4px; font-size: 12px; background: #ffffff; font-variant-numeric: tabular-nums; }
    .adr-input-num:focus { outline: 2px solid #0099cc; border-color: #0099cc; }
    .adr-input-obs { width: 175px; padding: 5px 7px; border: 1px solid #94a3b8; border-radius: 4px; font-size: 11.5px; background: #ffffff; }
    .adr-input-obs:focus { outline: 2px solid #0099cc; border-color: #0099cc; }
    .adr-actions { display: flex; justify-content: space-between; align-items: center; flex-wrap: wrap; gap: 10px; padding-top: 8px; }
    .adr-btn { padding: 8px 16px; border-radius: 6px; border: 1px solid #cbd5e1; background: #ffffff; color: #0f172a; font-size: 12.5px; font-weight: 700; cursor: pointer; transition: background .15s, border-color .15s; }
    .adr-btn:hover { background: #f1f5f9; }
    .adr-btn-primary { background: #0099cc; border-color: #007aa3; color: #ffffff; }
    .adr-btn-primary:hover { background: #0284c7; }
    .adr-btn-pdf { background: #0f766e; border-color: #0f766e; color: #ffffff; }
    .adr-btn-pdf:hover { background: #115e59; }
    .adr-msg-ok { padding: 10px 14px; border-radius: 8px; background: #dcfce7; border: 1px solid #86efac; border-left: 4px solid #16a34a; color: #166534; font-size: 12.5px; font-weight: 600; }
    .adr-msg-err { padding: 10px 14px; border-radius: 8px; background: #fee2e2; border: 1px solid #fca5a5; border-left: 4px solid #dc2626; color: #991b1b; font-size: 12.5px; font-weight: 600; }
    .adr-trace-grid { display: grid; grid-template-columns: repeat(auto-fit, minmax(320px, 1fr)); gap: 12px; }
    .adr-trace-card { border: 1px solid #cbd5e1; border-radius: 8px; background: #f8fafc; padding: 12px 14px; }
    .adr-trace-card h5 { margin: 0 0 8px 0; font-size: 11.5px; font-weight: 800; color: #0c4a6e; text-transform: uppercase; letter-spacing: 0.03em; }
    .adr-mini-table { width: 100%; border-collapse: collapse; font-size: 11.5px; }
    .adr-mini-table th, .adr-mini-table td { border: 1px solid #cbd5e1; padding: 5px 7px; text-align: left; }
    .adr-mini-table th { background: #e2e8f0; color: #0f172a; font-weight: 700; }
    @media (max-width: 768px) {
        .adr-wrap { padding: 12px; }
        .adr-tabs-bar { flex-direction: column; align-items: stretch; }
        .adr-sheet thead th:first-child { min-width: 200px; }
    }
</style>

<asp:Panel ID="pnlContenedorRenta" runat="server" Visible="false" CssClass="adr-wrap">
    <asp:HiddenField ID="hfOrigenTipo" runat="server" />
    <asp:HiddenField ID="hfOrigenId" runat="server" />
    <asp:HiddenField ID="hfServicioId" runat="server" />
    <asp:HiddenField ID="hfRuc" runat="server" />
    <asp:HiddenField ID="hfRazonSocial" runat="server" />
    <asp:HiddenField ID="hfPeriodos" runat="server" />
    <asp:HiddenField ID="hfSoloLectura" runat="server" />
    <asp:HiddenField ID="hfAnalistaNombre" runat="server" />
    <asp:HiddenField ID="hfTabActiva" runat="server" Value="SRI" />
    <asp:HiddenField ID="hfSoloConValores" runat="server" Value="0" />

    <div>
        <div class="adr-excel-banner">
            <h4 class="adr-excel-banner-title">LEVANTAMIENTO DE LA INFORMACIÓN REPORTADA EN LA DECLARACIÓN DE IMPUESTO A LA RENTA</h4>
            <div class="adr-excel-banner-ver">VERSIÓN 2.0</div>
        </div>
        <div class="adr-excel-meta-wrap" style="border-top:none;border-radius:0 0 8px 8px;">
            <div class="adr-excel-razon">
                <div>RAZÓN SOCIAL: <asp:Label ID="lblRazonSocial" runat="server" /></div>
                <div><asp:Label ID="lblEstadoCarga" runat="server" CssClass="adr-badge adr-badge-info" /></div>
            </div>
            <div class="adr-excel-meta-grid">
                <div class="adr-excel-meta-cell"><strong><asp:Literal ID="litTipoIdentificacion" runat="server" Text="RUC" /></strong><asp:Label ID="lblRuc" runat="server" /></div>
                <div class="adr-excel-meta-cell"><strong>Servicio</strong><asp:Label ID="lblServicio" runat="server" Text="RECLAMO DE RENTA EMPRESAS" /></div>
                <div class="adr-excel-meta-cell"><strong>Ejercicios fiscales analizados</strong><asp:Label ID="lblPeriodos" runat="server" /></div>
                <div class="adr-excel-meta-cell"><strong>Analista responsable</strong><asp:Label ID="lblAnalista" runat="server" /></div>
                <div class="adr-excel-meta-cell"><strong>Fecha de análisis</strong><asp:Label ID="lblFechaAnalisis" runat="server" /></div>
            </div>
        </div>
    </div>

    <asp:Label ID="lblMensajeRenta" runat="server" Visible="false" />

    <asp:Panel ID="pnlCargaDocRenta" runat="server" CssClass="adr-upload-box">
        <div style="font-size:12.5px;font-weight:800;color:#075985;"><asp:Label ID="lblTituloCargaRenta" runat="server" Text="Carga de Declaración de Impuesto a la Renta (Formulario 101 / 1021 · PDF máx. 10 MB)" /></div>
        <div class="adr-upload-grid">
            <div>
                <label class="adr-field-lbl" for="<%= ddlAnioCargaRenta.ClientID %>">Ejercicio fiscal</label>
                <asp:DropDownList ID="ddlAnioCargaRenta" runat="server" CssClass="adr-select" />
            </div>
            <div style="flex:1;min-width:240px;">
                <label class="adr-field-lbl" for="<%= fuDeclaracionRenta.ClientID %>">Archivo PDF de declaración SRI</label>
                <div class="adr-file-zone">
                    <asp:FileUpload ID="fuDeclaracionRenta" runat="server" accept=".pdf" style="font-size:12px;" onchange="adrActualizarNombreArchivo(this);" />
                    <span id="adrNombreArchivoSel" class="adr-file-status">Ningún archivo seleccionado</span>
                </div>
            </div>
            <div>
                <asp:Button ID="btnCargarDeclaracionRenta" runat="server" Text="Leer y guardar declaración"
                    CssClass="adr-btn adr-btn-primary" CausesValidation="false"
                    OnClick="btnCargarDeclaracionRenta_Click" />
            </div>
        </div>
    </asp:Panel>

    <asp:Repeater ID="rptDocumentosRenta" runat="server" OnItemCommand="rptDocumentosRenta_ItemCommand">
        <HeaderTemplate>
            <div style="display:flex;flex-wrap:wrap;gap:8px;">
        </HeaderTemplate>
        <ItemTemplate>
            <div style="padding:7px 12px;border:1px solid #cbd5e1;border-radius:8px;background:#f8fafc;font-size:12px;display:flex;align-items:center;gap:8px;">
                <strong><%# Eval("AnioFiscal") %>:</strong>
                <span><%# Server.HtmlEncode(Convert.ToString(Eval("NombreArchivo"))) %></span>
                <span class='<%# Convert.ToString(Eval("EstadoValidacion")) == "VALIDO" ? "adr-badge adr-badge-ok" : "adr-badge adr-badge-warn" %>'>
                    <%# Eval("TipoDeclaracion") %> · <%# Eval("OrigenLectura") %> · <%# Eval("EstadoValidacion") %>
                </span>
                <a href='<%# UrlVerDocumento(Eval("Id")) %>' target="_blank"
                    style="color:#0284c7;font-weight:700;text-decoration:underline;">Ver declaración original</a>
            </div>
        </ItemTemplate>
        <FooterTemplate>
            </div>
        </FooterTemplate>
    </asp:Repeater>

    <asp:Panel ID="pnlDependenciaRenta" runat="server" Visible="false" CssClass="dep-scope rfdIgnore">
        <style>
            .dep-scope {
                border: 1px solid #cbd5e1;
                border-radius: 10px;
                padding: 16px 18px;
                background: #f8fafc;
                display: grid;
                gap: 14px;
                box-sizing: border-box;
                margin-top: 6px;
            }
            .dep-scope *, .dep-scope *::before, .dep-scope *::after { box-sizing: border-box; }
            .dep-scope .dep-header {
                display: flex;
                justify-content: space-between;
                align-items: flex-start;
                flex-wrap: wrap;
                gap: 8px;
                border-bottom: 1px solid #e2e8f0;
                padding-bottom: 10px;
            }
            .dep-scope .dep-title {
                font-size: 13px;
                font-weight: 800;
                color: #0f172a;
                letter-spacing: .02em;
                text-transform: uppercase;
                margin: 0 0 3px 0;
            }
            .dep-scope .dep-subtitle {
                font-size: 12px;
                color: #475569;
                line-height: 1.45;
                margin: 0;
            }
            .dep-scope .dep-flag-bar {
                display: flex;
                align-items: flex-end;
                justify-content: space-between;
                flex-wrap: wrap;
                gap: 12px;
                background: #ffffff;
                border: 1px solid #e2e8f0;
                border-radius: 8px;
                padding: 12px 14px;
            }
            .dep-scope .dep-flag-left {
                display: flex;
                align-items: flex-end;
                flex-wrap: wrap;
                gap: 12px;
                flex: 1 1 auto;
            }
            .dep-scope .dep-field {
                display: flex;
                flex-direction: column;
                gap: 5px;
                min-width: 0;
            }
            .dep-scope .dep-field-lbl {
                font-size: 11px;
                font-weight: 700;
                color: #475569;
                text-transform: uppercase;
                letter-spacing: .03em;
                margin: 0;
                white-space: nowrap;
            }
            .dep-scope select.dep-select,
            .dep-scope input[type="text"].dep-input,
            .dep-scope input[type="file"].dep-input {
                height: 36px;
                padding: 6px 10px;
                border: 1px solid #cbd5e1;
                border-radius: 6px;
                font-size: 12.5px;
                color: #0f172a;
                background: #ffffff !important;
                background-image: none !important;
                box-shadow: none !important;
                width: 100%;
                transition: border-color .15s ease, box-shadow .15s ease;
            }
            .dep-scope input[type="file"].dep-input { padding: 5px 8px; }
            .dep-scope select.dep-select:focus,
            .dep-scope input[type="text"].dep-input:focus,
            .dep-scope input[type="file"].dep-input:focus {
                outline: none;
                border-color: #2563eb;
                box-shadow: 0 0 0 3px rgba(37, 99, 235, 0.16) !important;
            }
            /* Checkbox corporativo moderno sin apariencia Telerik */
            .dep-scope .rfdCheckboxChecked,
            .dep-scope .rfdCheckboxUnchecked {
                background: none !important;
                padding-left: 0 !important;
            }
            .dep-scope .dep-chk-card {
                display: inline-flex;
                align-items: center;
                gap: 10px;
                min-height: 36px;
                padding: 6px 14px;
                border: 1px solid #cbd5e1;
                border-radius: 8px;
                background: #ffffff;
                color: #1e293b;
                font-size: 12.5px;
                font-weight: 600;
                cursor: pointer;
                user-select: none;
                transition: background-color .15s ease, border-color .15s ease, box-shadow .15s ease, color .15s ease;
                margin: 0;
            }
            .dep-scope .dep-chk-card:hover {
                background: #f8fafc;
                border-color: #94a3b8;
            }
            .dep-scope .dep-chk-card:focus-within {
                border-color: #2563eb;
                box-shadow: 0 0 0 3px rgba(37, 99, 235, 0.18);
            }
            .dep-scope .dep-chk-card.is-checked {
                background: #eff6ff;
                border-color: #2563eb;
                color: #0f172a;
            }
            .dep-scope .dep-chk-wrap {
                display: inline-flex;
                align-items: center;
                justify-content: center;
            }
            .dep-scope input.dep-chk-input[type="checkbox"] {
                -webkit-appearance: none !important;
                -moz-appearance: none !important;
                appearance: none !important;
                position: relative !important;
                width: 18px !important;
                height: 18px !important;
                min-width: 18px !important;
                min-height: 18px !important;
                margin: 0 !important;
                padding: 0 !important;
                border: 1.5px solid #94a3b8 !important;
                border-radius: 5px !important;
                background: #ffffff !important;
                background-image: none !important;
                box-shadow: none !important;
                cursor: pointer;
                flex-shrink: 0;
                transition: background-color .15s ease, border-color .15s ease;
                opacity: 1 !important;
                vertical-align: middle;
            }
            .dep-scope input.dep-chk-input[type="checkbox"]:checked {
                background-color: #1d4ed8 !important;
                border-color: #1d4ed8 !important;
            }
            .dep-scope input.dep-chk-input[type="checkbox"]:checked::after {
                content: "";
                position: absolute;
                left: 5px;
                top: 2px;
                width: 5px;
                height: 9px;
                border: solid #ffffff;
                border-width: 0 2px 2px 0;
                transform: rotate(45deg);
            }
            .dep-scope input.dep-chk-input[type="checkbox"]:focus-visible {
                outline: 2px solid #2563eb;
                outline-offset: 2px;
            }
            .dep-scope .dep-btn {
                display: inline-flex;
                align-items: center;
                justify-content: center;
                height: 36px;
                padding: 0 14px;
                border-radius: 6px;
                border: 1px solid #cbd5e1;
                background: #ffffff !important;
                background-image: none !important;
                color: #0f172a !important;
                font-size: 12px;
                font-weight: 700;
                cursor: pointer;
                white-space: nowrap;
                box-shadow: none !important;
                transition: background-color .15s ease, border-color .15s ease, color .15s ease;
            }
            .dep-scope .dep-btn:hover { background: #f1f5f9 !important; border-color: #94a3b8; }
            .dep-scope .dep-btn:focus-visible { outline: none; box-shadow: 0 0 0 3px rgba(37, 99, 235, 0.2) !important; }
            .dep-scope .dep-btn-primary {
                background: #0284c7 !important;
                border-color: #0284c7 !important;
                color: #ffffff !important;
            }
            .dep-scope .dep-btn-primary:hover {
                background: #0369a1 !important;
                border-color: #0369a1 !important;
            }
            .dep-scope .dep-btn-secondary {
                background: #eff6ff !important;
                border-color: #93c5fd !important;
                color: #1e40af !important;
            }
            .dep-scope .dep-btn-secondary:hover {
                background: #dbeafe !important;
                border-color: #60a5fa !important;
            }
            .dep-scope .dep-upload-box {
                background: #ffffff;
                border: 1px dashed #93c5fd;
                border-radius: 8px;
                padding: 14px;
                display: grid;
                gap: 12px;
            }
            .dep-scope .dep-upload-fields {
                display: grid;
                grid-template-columns: minmax(210px, 1.4fr) minmax(130px, 0.8fr) minmax(180px, 1.3fr) minmax(115px, 0.6fr);
                gap: 12px;
                align-items: end;
            }
            .dep-scope .dep-upload-actions {
                display: flex;
                align-items: center;
                justify-content: space-between;
                flex-wrap: wrap;
                gap: 10px;
                padding-top: 10px;
                border-top: 1px solid #f1f5f9;
            }
            .dep-scope .dep-btn-group {
                display: flex;
                align-items: center;
                flex-wrap: wrap;
                gap: 8px;
            }
            .dep-scope .dep-years-list {
                display: grid;
                gap: 10px;
            }
            .dep-scope .dep-year-card {
                background: #ffffff;
                border: 1px solid #cbd5e1;
                border-radius: 8px;
                padding: 12px 14px;
                display: grid;
                gap: 10px;
            }
            .dep-scope .dep-year-top {
                display: flex;
                justify-content: space-between;
                align-items: center;
                flex-wrap: wrap;
                gap: 10px;
            }
            .dep-scope .dep-year-title {
                font-size: 13px;
                font-weight: 800;
                color: #0f172a;
            }
            .dep-scope .dep-metrics {
                display: flex;
                align-items: center;
                flex-wrap: wrap;
                gap: 14px;
                font-size: 12px;
                color: #334155;
                font-variant-numeric: tabular-nums;
            }
            .dep-scope .dep-metric-item {
                display: inline-flex;
                align-items: baseline;
                gap: 5px;
                background: #f8fafc;
                border: 1px solid #e2e8f0;
                border-radius: 6px;
                padding: 4px 9px;
            }
            .dep-scope .dep-metric-item strong { color: #0f172a; }
            .dep-scope .dep-badge {
                display: inline-flex;
                align-items: center;
                padding: 3px 10px;
                border-radius: 999px;
                font-size: 11px;
                font-weight: 700;
                letter-spacing: .01em;
                white-space: nowrap;
            }
            .dep-scope .dep-badge-ok { background: #dcfce7; color: #166534; border: 1px solid #86efac; }
            .dep-scope .dep-badge-warn { background: #fef3c7; color: #92400e; border: 1px solid #fcd34d; }
            .dep-scope .dep-badge-err { background: #fee2e2; color: #991b1b; border: 1px solid #fca5a5; }
            .dep-scope .dep-badge-info { background: #e0f2fe; color: #075985; border: 1px solid #bae6fd; }
            .dep-scope .dep-badge-muted { background: #f1f5f9; color: #475569; border: 1px solid #cbd5e1; }
            .dep-scope .dep-dropzone {
                display: flex;
                align-items: center;
                justify-content: space-between;
                flex-wrap: wrap;
                gap: 12px;
                border: 1.5px dashed #60a5fa;
                border-radius: 8px;
                background: #f8fbff;
                padding: 12px 14px;
                transition: border-color .15s ease, background-color .15s ease;
            }
            .dep-scope .dep-dropzone.is-dragover {
                border-color: #1d4ed8;
                background: #eff6ff;
            }
            .dep-scope .dep-dropzone-info {
                display: flex;
                flex-direction: column;
                gap: 3px;
                flex: 1 1 240px;
            }
            .dep-scope .dep-dropzone-title { font-size: 12.5px; font-weight: 700; color: #0f172a; }
            .dep-scope .dep-dropzone-hint { font-size: 11.5px; color: #475569; }
            .dep-scope .dep-preview-box {
                background: #ffffff;
                border: 1.5px solid #93c5fd;
                border-radius: 8px;
                padding: 14px;
                display: grid;
                gap: 12px;
            }
            .dep-scope .dep-preview-hdr {
                display: flex;
                justify-content: space-between;
                align-items: center;
                flex-wrap: wrap;
                gap: 8px;
                border-bottom: 1px solid #e2e8f0;
                padding-bottom: 8px;
            }
            .dep-scope .dep-doc-grid {
                display: grid;
                grid-template-columns: repeat(auto-fit, minmax(280px, 1fr));
                gap: 10px;
            }
            .dep-scope .dep-doc-card {
                border: 1px solid #e2e8f0;
                border-radius: 8px;
                background: #f8fafc;
                padding: 10px 12px;
                display: grid;
                gap: 6px;
            }
            .dep-scope .dep-doc-card-top {
                display: flex;
                justify-content: space-between;
                align-items: flex-start;
                gap: 8px;
            }
            .dep-scope .dep-doc-emp { font-size: 12.5px; font-weight: 700; color: #0f172a; }
            .dep-scope .dep-doc-meta { font-size: 11.5px; color: #475569; }
            .dep-scope .dep-doc-nums {
                display: flex;
                flex-wrap: wrap;
                gap: 8px;
                font-size: 11.5px;
                color: #334155;
                font-variant-numeric: tabular-nums;
            }
            .dep-scope .dep-doc-actions {
                display: flex;
                justify-content: space-between;
                align-items: center;
                flex-wrap: wrap;
                gap: 8px;
                padding-top: 6px;
                border-top: 1px solid #e2e8f0;
                font-size: 11.5px;
            }
            .dep-scope .dep-doc-link {
                color: #0284c7;
                font-weight: 700;
                text-decoration: none;
            }
            .dep-scope .dep-doc-link:hover { text-decoration: underline; }
            .dep-scope .dep-alert-line {
                font-size: 12px;
                color: #92400e;
                background: #fffbeb;
                border: 1px solid #fde68a;
                border-radius: 6px;
                padding: 7px 10px;
            }
            .dep-scope .dep-table-wrap { width: 100%; overflow-x: auto; }
            .dep-scope .dep-feedback {
                font-size: 12px;
                font-weight: 600;
                padding: 8px 12px;
                border-radius: 6px;
            }
            .dep-scope .dep-feedback-ok { background: #ecfdf5; color: #065f46; border: 1px solid #a7f3d0; }
            .dep-scope .dep-feedback-err { background: #fef2f2; color: #991b1b; border: 1px solid #fecaca; }
            @media (max-width: 960px) {
                .dep-scope .dep-upload-fields { grid-template-columns: repeat(2, minmax(0, 1fr)); }
            }
            @media (max-width: 640px) {
                .dep-scope { padding: 12px; }
                .dep-scope .dep-upload-fields { grid-template-columns: 1fr; }
                .dep-scope .dep-flag-bar,
                .dep-scope .dep-flag-left,
                .dep-scope .dep-upload-actions { flex-direction: column; align-items: stretch; }
                .dep-scope .dep-btn-group { width: 100%; }
                .dep-scope .dep-btn { width: 100%; }
            }
        </style>
        <div class="dep-header">
            <div>
                <h4 class="dep-title">DOCUMENTACIÓN DE RELACIÓN DE DEPENDENCIA (FORMULARIO 107 Y RDEP COMPLEMENTARIO)</h4>
                <p class="dep-subtitle">Formulario 107: comprobante individual emitido por cada empleador (permite varios empleadores por año). RDEP: respaldo complementario opcional (no obligatorio para el trabajador).</p>
            </div>
        </div>
        <asp:Literal ID="litFeedbackDependenciaPre" runat="server" />
        <div class="dep-flag-bar">
            <div class="dep-flag-left">
                <div class="dep-field" style="min-width:120px;">
                    <label class="dep-field-lbl" for="<%= ddlAnioDepPre.ClientID %>">Ejercicio fiscal</label>
                    <asp:DropDownList ID="ddlAnioDepPre" runat="server" CssClass="dep-select rfdIgnore"
                        AutoPostBack="true" OnSelectedIndexChanged="ddlAnioDepPre_SelectedIndexChanged" />
                </div>
                <label class="dep-chk-card" for="<%= chkTieneDependenciaPre.ClientID %>">
                    <asp:CheckBox ID="chkTieneDependenciaPre" runat="server" CssClass="dep-chk-wrap rfdIgnore" />
                    <span>¿Tuvo ingresos bajo relación de dependencia durante este ejercicio?</span>
                </label>
            </div>
            <asp:Button ID="btnGuardarDependenciaFlag" runat="server" Text="Guardar respuesta"
                CssClass="dep-btn rfdIgnore" CausesValidation="false" OnClick="btnGuardarDependenciaFlag_Click" />
        </div>
        <asp:Panel ID="pnlCargaDependenciaPre" runat="server" CssClass="dep-upload-box">
            <div class="dep-dropzone" id="depDropzonePre">
                <div class="dep-dropzone-info">
                    <span class="dep-dropzone-title">Carga inteligente de respaldo (Formulario 107 o RDEP opcional)</span>
                    <span class="dep-dropzone-hint">Seleccione o arrastre el PDF. El sistema identificará el tipo y extraerá los datos para su revisión antes de guardar.</span>
                </div>
                <div class="dep-btn-group" style="flex: 1 1 320px; justify-content: flex-end;">
                    <asp:FileUpload ID="fuDepPre" runat="server" accept=".pdf,application/pdf" CssClass="dep-input rfdIgnore" style="max-width:290px;" />
                    <asp:Button ID="btnAnalizarDepPre" runat="server" Text="Analizar documento PDF"
                        CssClass="dep-btn dep-btn-primary rfdIgnore" CausesValidation="false" OnClick="btnAnalizarDepPre_Click" />
                </div>
            </div>
        </asp:Panel>
        <asp:Panel ID="pnlPreviewDepPre" runat="server" Visible="false" CssClass="dep-preview-box">
            <asp:HiddenField ID="hfPreviewTokenDepPre" runat="server" />
            <asp:HiddenField ID="hfPreviewAnioDepPre" runat="server" />
            <div class="dep-preview-hdr">
                <div>
                    <div style="font-size:12.5px;font-weight:800;color:#0c4a6e;text-transform:uppercase;">Vista previa y confirmación de datos extraídos</div>
                    <asp:Literal ID="litPreviewEstadoDeteccionPre" runat="server" />
                </div>
            </div>
            <div class="dep-upload-fields">
                <div class="dep-field">
                    <label class="dep-field-lbl" for="<%= ddlTipoPreviewDepPre.ClientID %>">Tipo documental</label>
                    <asp:DropDownList ID="ddlTipoPreviewDepPre" runat="server" CssClass="dep-select rfdIgnore">
                        <asp:ListItem Value="FORMULARIO_107" Text="Formulario 107 (Empleador)" />
                        <asp:ListItem Value="RDEP_COMPLEMENTARIO" Text="RDEP Complementario (Opcional)" />
                    </asp:DropDownList>
                </div>
                <div class="dep-field">
                    <label class="dep-field-lbl" for="<%= txtRucEmpleadorPre.ClientID %>">RUC empleador</label>
                    <asp:TextBox ID="txtRucEmpleadorPre" runat="server" MaxLength="13" CssClass="dep-input rfdIgnore" placeholder="13 dígitos" />
                </div>
                <div class="dep-field">
                    <label class="dep-field-lbl" for="<%= txtNombreEmpleadorPre.ClientID %>">Razón social empleador</label>
                    <asp:TextBox ID="txtNombreEmpleadorPre" runat="server" MaxLength="180" CssClass="dep-input rfdIgnore" placeholder="Detectado del PDF" />
                </div>
                <div class="dep-field">
                    <label class="dep-field-lbl" for="<%= txtRetencionesF107Pre.ClientID %>">Retención IR ($)</label>
                    <asp:TextBox ID="txtRetencionesF107Pre" runat="server" CssClass="dep-input rfdIgnore" placeholder="0.00" />
                </div>
                <div class="dep-field">
                    <label class="dep-field-lbl" for="<%= txtIngresosDepPre.ClientID %>">Ingresos gravados ($)</label>
                    <asp:TextBox ID="txtIngresosDepPre" runat="server" CssClass="dep-input rfdIgnore" placeholder="0.00" />
                </div>
                <div class="dep-field">
                    <label class="dep-field-lbl" for="<%= txtIessDepPre.ClientID %>">Aporte personal IESS ($)</label>
                    <asp:TextBox ID="txtIessDepPre" runat="server" CssClass="dep-input rfdIgnore" placeholder="0.00" />
                </div>
                <div class="dep-field">
                    <label class="dep-field-lbl" for="<%= txtImpuestoCausadoDepPre.ClientID %>">Impuesto causado ($)</label>
                    <asp:TextBox ID="txtImpuestoCausadoDepPre" runat="server" CssClass="dep-input rfdIgnore" placeholder="0.00" />
                </div>
            </div>
            <div class="dep-upload-actions">
                <label class="dep-chk-card" for="<%= chkReemplazarDepPre.ClientID %>">
                    <asp:CheckBox ID="chkReemplazarDepPre" runat="server" CssClass="dep-chk-wrap rfdIgnore" />
                    <span>Reemplazar si ya existe para este empleador</span>
                </label>
                <div class="dep-btn-group">
                    <asp:Button ID="btnConfirmarDepPre" runat="server" Text="Confirmar y guardar"
                        CssClass="dep-btn dep-btn-primary rfdIgnore" CausesValidation="false" OnClick="btnConfirmarDepPre_Click" />
                    <asp:Button ID="btnCancelarPreviewDepPre" runat="server" Text="Cancelar"
                        CssClass="dep-btn rfdIgnore" CausesValidation="false" OnClick="btnCancelarPreviewDepPre_Click" />
                </div>
            </div>
        </asp:Panel>
        <div style="display:none;">
            <asp:Button ID="btnSubirF107Pre" runat="server" Text="Cargar Formulario 107" CausesValidation="false" OnClick="btnSubirF107Pre_Click" />
            <asp:Button ID="btnSubirRdepCompPre" runat="server" Text="Cargar RDEP (Opcional)" CausesValidation="false" OnClick="btnSubirRdepCompPre_Click" />
        </div>
        <div class="dep-years-list">
            <asp:Literal ID="litTablaDependenciaPre" runat="server" />
        </div>
        <script type="text/javascript">
            (function () {
                function initDepSmartUi() {
                    var cards = document.querySelectorAll('.dep-scope .dep-chk-card');
                    for (var i = 0; i < cards.length; i++) {
                        var card = cards[i];
                        var inp = card.querySelector('input[type="checkbox"]');
                        if (!inp) continue;
                        inp.classList.add('rfdIgnore', 'dep-chk-input');
                        card.classList.toggle('is-checked', !!inp.checked);
                        if (!inp.getAttribute('data-dep-bound')) {
                            inp.setAttribute('data-dep-bound', '1');
                            inp.addEventListener('change', (function (c, el) {
                                return function () { c.classList.toggle('is-checked', !!el.checked); };
                            })(card, inp));
                        }
                    }
                    var dz = document.getElementById('depDropzonePre');
                    var fu = document.getElementById('<%= fuDepPre.ClientID %>');
                    if (dz && fu && !dz.getAttribute('data-dz-bound')) {
                        dz.setAttribute('data-dz-bound', '1');
                        dz.addEventListener('dragover', function (e) { e.preventDefault(); dz.classList.add('is-dragover'); });
                        dz.addEventListener('dragleave', function () { dz.classList.remove('is-dragover'); });
                        dz.addEventListener('drop', function (e) {
                            e.preventDefault();
                            dz.classList.remove('is-dragover');
                            if (e.dataTransfer && e.dataTransfer.files && e.dataTransfer.files.length > 0) {
                                try { fu.files = e.dataTransfer.files; } catch (err) { }
                            }
                        });
                    }
                }
                if (document.readyState === 'loading') document.addEventListener('DOMContentLoaded', initDepSmartUi);
                else initDepSmartUi();
                if (window.Sys && Sys.WebForms && Sys.WebForms.PageRequestManager) {
                    Sys.WebForms.PageRequestManager.getInstance().add_endRequest(initDepSmartUi);
                }
            })();
        </script>
    </asp:Panel>

    <div class="adr-tabs-bar">
        <div class="adr-tabs">
            <button type="button" id="adrBtnTabSri" class="adr-tab-btn active" onclick="adrCambiarTab('SRI');">1. DECLARACIÓN SRI (Original extraída)</button>
            <button type="button" id="adrBtnTabAnalisis" class="adr-tab-btn" onclick="adrCambiarTab('ANALISIS');">2. ANÁLISIS Y AJUSTES (Editable)</button>
        </div>
        <div class="adr-filter-bar">
            <button type="button" id="btnSwitchSoloConValores" role="switch" aria-checked="false" class="adr-switch-btn"
                onclick="adrToggleSoloConValores();" title="Ocultar temporalmente los casilleros sin valores (conserva valores en 0.00)">
                <span class="adr-switch-track"></span>
                <span>Mostrar solo casilleros con valores</span>
            </button>
            <span id="adrFiltroContador" class="adr-filter-count"></span>
        </div>
    </div>

    <asp:Panel ID="pnlTabDeclaracionSri" runat="server">
        <div class="adr-sheet-wrap">
            <asp:Literal ID="litTablaDeclaracionSri" runat="server" />
        </div>
        <div style="font-size:11.5px;color:#64748b;margin-top:6px;">
            Esta pestaña refleja los valores originales extraídos de las declaraciones SRI cargadas y no permite edición directa. Los campos en amarillo requieren revisión manual.
        </div>
    </asp:Panel>

    <asp:Panel ID="pnlTabAnalisisAjustes" runat="server" CssClass="adr-tab-panel-hidden">
        <div class="adr-sheet-wrap">
            <asp:Literal ID="litTablaAnalisisAjustes" runat="server" />
        </div>
        <div class="adr-actions">
            <div style="font-size:11.5px;color:#64748b;">
                Las modificaciones se guardan con usuario, fecha y hora sin alterar los valores originales de la pestaña Declaración SRI.
            </div>
            <div style="display:flex;gap:8px;flex-wrap:wrap;">
                <asp:Button ID="btnGuardarAnalisisRenta" runat="server" Text="Guardar análisis y ajustes"
                    CssClass="adr-btn adr-btn-primary" CausesValidation="false" OnClick="btnGuardarAnalisisRenta_Click" />
            </div>
        </div>
    </asp:Panel>

    <div class="adr-actions" style="border-top:1px solid #cbd5e1;padding-top:12px;">
        <div style="font-size:11.5px;color:#64748b;">
            Casilleros 401 / 402 (Microempresas): pendientes de validación normativa contra Formulario 125 SRI (no incluidos en extracción F101).
        </div>
        <div style="display:flex;gap:8px;flex-wrap:wrap;align-items:center;">
            <asp:Button ID="btnGenerarInformeWord" runat="server" Text="Generar Informe de Diagnóstico Word"
                CssClass="adr-btn adr-btn-primary" CausesValidation="false" OnClick="btnGenerarInformeWord_Click" />
            <asp:HyperLink ID="hlDescargarInformeWord" runat="server" Target="_blank" Visible="false"
                Text="Descargar Informe Word (.docx)" CssClass="adr-btn" style="text-decoration:none;border-color:#0284c7;color:#0369a1;" />
            <asp:Label ID="lblSinInformeWord" runat="server" Visible="false" CssClass="adr-badge adr-badge-warn"
                Text="Todavía no se ha generado o enviado un Informe de Diagnóstico Word." />
            <asp:HyperLink ID="hlExportarPdfRenta" runat="server" Target="_blank" Text="Exportar PDF (Formato Excel)"
                CssClass="adr-btn adr-btn-pdf" style="text-decoration:none;display:inline-block;" />
        </div>
    </div>

    <asp:Panel ID="pnlEditorInformeWord" runat="server" Visible="false" style="border:1px solid #93c5fd;border-radius:8px;background:#f8fafc;padding:14px;display:grid;gap:10px;">
        <div style="display:flex;justify-content:space-between;align-items:center;flex-wrap:wrap;gap:8px;">
            <h5 style="margin:0;font-size:12.5px;font-weight:800;color:#0c4a6e;text-transform:uppercase;">Edición y Versiones — Informe de Diagnóstico Word</h5>
            <asp:Label ID="lblEstadoInformeWord" runat="server" CssClass="adr-badge adr-badge-info" />
        </div>
        <div>
            <label class="adr-field-lbl" for="<%= txtWordObservaciones.ClientID %>">2. Observaciones (Narrativa del informe)</label>
            <asp:TextBox ID="txtWordObservaciones" runat="server" TextMode="MultiLine" Rows="4" style="width:100%;padding:8px;border:1px solid #cbd5e1;border-radius:6px;font-size:12px;box-sizing:border-box;" />
        </div>
        <div>
            <label class="adr-field-lbl" for="<%= txtWordConclusiones.ClientID %>">3. Conclusiones y Recomendaciones</label>
            <asp:TextBox ID="txtWordConclusiones" runat="server" TextMode="MultiLine" Rows="4" style="width:100%;padding:8px;border:1px solid #cbd5e1;border-radius:6px;font-size:12px;box-sizing:border-box;" />
        </div>
        <div>
            <label class="adr-field-lbl" for="<%= txtWordIva.ClientID %>">Análisis Crédito Tributario IVA</label>
            <asp:TextBox ID="txtWordIva" runat="server" TextMode="MultiLine" Rows="2" style="width:100%;padding:8px;border:1px solid #cbd5e1;border-radius:6px;font-size:12px;box-sizing:border-box;" />
        </div>
        <div style="display:flex;justify-content:space-between;align-items:center;flex-wrap:wrap;gap:10px;border-top:1px solid #cbd5e1;padding-top:10px;">
            <div style="display:flex;align-items:center;gap:8px;flex-wrap:wrap;">
                <asp:FileUpload ID="fuWordEditado" runat="server" accept=".docx" style="font-size:12px;" />
                <asp:Button ID="btnSubirWordEditado" runat="server" Text="Subir versión editada en Word"
                    CssClass="adr-btn" CausesValidation="false" OnClick="btnSubirWordEditado_Click" />
            </div>
            <asp:Button ID="btnGuardarEdicionWord" runat="server" Text="Guardar cambios y actualizar Word"
                CssClass="adr-btn adr-btn-primary" CausesValidation="false" OnClick="btnGuardarEdicionWord_Click" />
        </div>
        <asp:Literal ID="litVersionesInformeWord" runat="server" />
    </asp:Panel>

    <div class="adr-trace-grid">
        <div class="adr-trace-card">
            <h5>Versiones de declaraciones cargadas</h5>
            <asp:Literal ID="litVersionesDocumentos" runat="server" />
        </div>
        <div class="adr-trace-card">
            <h5>Observaciones y trazabilidad (Historial)</h5>
            <asp:Literal ID="litHistorialAnalisis" runat="server" />
        </div>
    </div>
</asp:Panel>

<script type="text/javascript">
    function adrActualizarNombreArchivo(input) {
        var lbl = document.getElementById('adrNombreArchivoSel');
        if (!lbl) return;
        lbl.textContent = (input && input.files && input.files.length > 0)
            ? 'Seleccionado: ' + input.files[0].name
            : 'Ningún archivo seleccionado';
    }

    function adrSyncSwitchBtn(btn, activo) {
        if (!btn) return;
        btn.classList.toggle('is-on', !!activo);
        btn.setAttribute('aria-checked', activo ? 'true' : 'false');
    }

    function adrToggleSoloConValores(forzarEstado) {
        var hf = document.getElementById('<%= hfSoloConValores.ClientID %>');
        var btn = document.getElementById('btnSwitchSoloConValores');
        var actual = hf && hf.value === '1';
        var activo = (typeof forzarEstado === 'boolean') ? forzarEstado : !actual;
        if (hf) hf.value = activo ? '1' : '0';
        adrSyncSwitchBtn(btn, activo);
        adrAplicarFiltroCasilleros(activo);
    }

    function adrFilaTieneValor(tr) {
        var numInputs = tr.querySelectorAll('input.adr-input-num');
        var obsInputs = tr.querySelectorAll('input.adr-input-obs');
        if (numInputs.length > 0 || obsInputs.length > 0) {
            for (var i = 0; i < numInputs.length; i++) {
                var raw = (numInputs[i].value || '').trim().replace(/,/g, '');
                var n = parseFloat(raw);
                if (!isNaN(n) && n !== 0) return true;
            }
            for (var j = 0; j < obsInputs.length; j++) {
                if ((obsInputs[j].value || '').trim() !== '') return true;
            }
        }
        return tr.getAttribute('data-has-value') === '1';
    }

    function adrCambiarTab(tab) {
        var hfTab = document.getElementById('<%= hfTabActiva.ClientID %>');
        var btnSri = document.getElementById('adrBtnTabSri');
        var btnAna = document.getElementById('adrBtnTabAnalisis');
        var pnlSri = document.getElementById('<%= pnlTabDeclaracionSri.ClientID %>');
        var pnlAna = document.getElementById('<%= pnlTabAnalisisAjustes.ClientID %>');
        var esSri = (tab !== 'ANALISIS');
        if (hfTab) hfTab.value = esSri ? 'SRI' : 'ANALISIS';
        if (btnSri) btnSri.classList.toggle('active', esSri);
        if (btnAna) btnAna.classList.toggle('active', !esSri);
        if (pnlSri) pnlSri.classList.toggle('adr-tab-panel-hidden', !esSri);
        if (pnlAna) pnlAna.classList.toggle('adr-tab-panel-hidden', esSri);
        var hfFiltro = document.getElementById('<%= hfSoloConValores.ClientID %>');
        adrAplicarFiltroCasilleros(!!(hfFiltro && hfFiltro.value === '1'));
    }

    function adrAplicarFiltroCasilleros(soloConValores) {
        var total = 0, visibles = 0;
        document.querySelectorAll('.adr-sheet tbody').forEach(function (tbody) {
            var panel = tbody.closest('[id*="pnlTab"]');
            var panelVisible = !panel || !panel.classList.contains('adr-tab-panel-hidden');
            var rows = Array.prototype.slice.call(tbody.querySelectorAll('tr'));
            rows.forEach(function (tr) {
                if (tr.hasAttribute('data-casillero')) {
                    var mostrar = !soloConValores || adrFilaTieneValor(tr);
                    tr.classList.toggle('adr-row-hidden', !mostrar);
                    if (panelVisible) {
                        total++;
                        if (mostrar) visibles++;
                    }
                }
            });
            rows.forEach(function (tr, idx) {
                if (!tr.classList.contains('adr-sec-hdr')) return;
                var tieneHijosVisibles = false;
                for (var j = idx + 1; j < rows.length; j++) {
                    var sig = rows[j];
                    if (sig.classList.contains('adr-sec-hdr') || sig.classList.contains('adr-row-grey')) break;
                    if (sig.hasAttribute('data-casillero') && !sig.classList.contains('adr-row-hidden')) {
                        tieneHijosVisibles = true;
                        break;
                    }
                }
                tr.classList.toggle('adr-row-hidden', !tieneHijosVisibles);
            });
        });
        var cnt = document.getElementById('adrFiltroContador');
        if (cnt && total > 0) {
            cnt.textContent = soloConValores
                ? ('Mostrando ' + visibles + ' de ' + total + ' casilleros')
                : (total + ' casilleros');
        }
    }

    (function () {
        var init = function () {
            var hfTab = document.getElementById('<%= hfTabActiva.ClientID %>');
            adrCambiarTab(hfTab && hfTab.value === 'ANALISIS' ? 'ANALISIS' : 'SRI');

            var hf = document.getElementById('<%= hfSoloConValores.ClientID %>');
            var btn = document.getElementById('btnSwitchSoloConValores');
            if (!btn) return;
            var activo = hf && hf.value === '1';
            adrSyncSwitchBtn(btn, activo);
            adrAplicarFiltroCasilleros(activo);
            document.querySelectorAll('.adr-sheet input.adr-input-num').forEach(function (inp) {
                inp.addEventListener('input', function () {
                    var isOn = hf && hf.value === '1';
                    if (isOn) adrAplicarFiltroCasilleros(true);
                });
            });
        };
        if (document.readyState === 'loading') document.addEventListener('DOMContentLoaded', init);
        else init();
    })();
</script>
