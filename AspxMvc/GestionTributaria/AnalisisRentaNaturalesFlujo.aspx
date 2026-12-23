<%@ Page Title="Análisis de Reclamo de Renta Personas Naturales (Servicio 69)" Language="C#" MasterPageFile="~/Site1.Master" AutoEventWireup="true" CodeBehind="AnalisisRentaNaturalesFlujo.aspx.cs" Inherits="AspxMvc.GestionTributaria.AnalisisRentaNaturalesFlujo" MaintainScrollPositionOnPostback="true" ResponseEncoding="utf-8" %>

<asp:Content ID="HeadContent" ContentPlaceHolderID="head" runat="server">
    <script src="https://cdn.jsdelivr.net/npm/sweetalert2@11"></script>
</asp:Content>

<asp:Content ID="MainContent" ContentPlaceHolderID="MainContent" runat="server">
    <style>
        .swal2-container { z-index: 20000 !important; }
        .rnf-scope {
            max-width: 1420px;
            margin: 0 auto;
            padding: 14px 12px 40px;
            font-family: -apple-system, BlinkMacSystemFont, "Segoe UI", Roboto, Arial, sans-serif;
            color: #1e293b;
        }
        .rnf-scope .rnf-card {
            background: #ffffff;
            border: 1px solid #cbdbe9;
            border-radius: 10px;
            box-shadow: 0 2px 10px rgba(15, 23, 42, 0.05);
            overflow: hidden;
            margin-bottom: 16px;
        }
        .rnf-scope .rnf-ficha-bar {
            display: grid;
            grid-template-columns: repeat(auto-fit, minmax(190px, 1fr));
            gap: 10px 14px;
            padding: 14px 18px;
            background: #f8fafc;
            border-bottom: 1px solid #e2e8f0;
        }
        .rnf-scope .rnf-ficha-lbl { font-size: 10.5px; font-weight: 700; text-transform: uppercase; letter-spacing: 0.04em; color: #64748b; }
        .rnf-scope .rnf-ficha-val { font-size: 13px; font-weight: 700; color: #0f172a; margin-top: 2px; word-break: break-word; }
        .rnf-scope .rnf-steps-bar {
            display: grid;
            grid-template-columns: repeat(auto-fit, minmax(170px, 1fr));
            gap: 8px;
            padding: 12px 18px;
            background: #ffffff;
            border-bottom: 1px solid #e2e8f0;
        }
        .rnf-scope .rnf-step-pill {
            border: 1px solid #cbd5e1;
            border-radius: 8px;
            padding: 8px 10px;
            background: #f8fafc;
            font-size: 11.5px;
        }
        .rnf-scope .rnf-step-pill.ok { border-color: #86efac; background: #f0fdf4; }
        .rnf-scope .rnf-step-pill.warn { border-color: #fde68a; background: #fffbeb; }
        html body main.app-content div.rnf-scope div.rnf-tabs {
            display: flex !important;
            align-items: stretch !important;
            background: #eef3f8 !important;
            padding: 0 12px !important;
            border: none !important;
            border-bottom: 2px solid #cbd5e1 !important;
            overflow-x: auto !important;
            gap: 2px !important;
        }
        html body main.app-content div.rnf-scope div.rnf-tabs input[type="submit"].rnf-tab-btn {
            appearance: none !important;
            -webkit-appearance: none !important;
            margin: 0 !important;
            padding: 12px 20px !important;
            font-size: 12.5px !important;
            font-weight: 600 !important;
            color: #0c4a6e !important;
            background: transparent !important;
            background-image: none !important;
            border: 0 !important;
            border-bottom: 3px solid transparent !important;
            border-radius: 0 !important;
            box-shadow: none !important;
            cursor: pointer !important;
            white-space: nowrap !important;
        }
        html body main.app-content div.rnf-scope div.rnf-tabs input[type="submit"].rnf-tab-btn:hover {
            background: #e0edf7 !important;
            border-bottom: 3px solid #93c5fd !important;
        }
        html body main.app-content div.rnf-scope div.rnf-tabs input[type="submit"].rnf-tab-btn.active {
            background: #0c4a6e !important;
            color: #ffffff !important;
            border-bottom: 3px solid #00b4d8 !important;
        }
        .rnf-scope .rnf-body { padding: 18px 20px; }
        .rnf-scope .rnf-sec-title { font-size: 14px; font-weight: 800; color: #0c4a6e; margin: 0 0 10px; text-transform: uppercase; letter-spacing: .02em; }
        .rnf-scope .rnf-box {
            border: 1px solid #e2e8f0;
            border-top: 3px solid #0c4a6e;
            border-radius: 10px;
            padding: 14px 16px;
            background: #ffffff;
            box-shadow: 0 1px 3px rgba(15, 23, 42, .05);
            margin-bottom: 16px;
        }
        .rnf-scope .rnf-grid {
            display: grid;
            grid-template-columns: repeat(auto-fit, minmax(235px, 1fr));
            gap: 12px 14px;
            align-items: end;
        }
        .rnf-scope label.rnf-lbl { display: block; font-size: 11px; font-weight: 700; color: #475569; margin-bottom: 4px; text-transform: uppercase; letter-spacing: .02em; }
        .rnf-scope .rnf-inp {
            width: 100%;
            min-height: 36px;
            box-sizing: border-box;
            padding: 7px 10px;
            border: 1px solid #cbd5e1;
            border-radius: 6px;
            font-size: 12.5px;
            background: #ffffff !important;
            background-image: none !important;
            color: #0f172a;
            box-shadow: none !important;
            transition: border-color .15s ease, box-shadow .15s ease;
        }
        .rnf-scope .rnf-inp:focus { outline: none; border-color: #0284c7; box-shadow: 0 0 0 3px rgba(2,132,199,.16) !important; }
        .rnf-scope .rnf-btn {
            display: inline-flex;
            align-items: center;
            justify-content: center;
            gap: 6px;
            min-height: 36px;
            padding: 7px 14px;
            border-radius: 6px;
            font-size: 12.5px;
            font-weight: 700;
            border: 1px solid #0284c7;
            background: #0284c7 !important;
            background-image: none !important;
            color: #ffffff !important;
            cursor: pointer;
            text-decoration: none;
            box-shadow: none !important;
            white-space: nowrap;
            transition: background-color .15s ease, border-color .15s ease, filter .15s ease;
        }
        .rnf-scope .rnf-btn:hover { filter: brightness(0.94); }
        .rnf-scope .rnf-btn:disabled, .rnf-scope .rnf-btn[disabled] { opacity: .55; cursor: not-allowed; }
        .rnf-scope .rnf-btn-sec {
            background: #ffffff !important;
            color: #334155 !important;
            border: 1px solid #cbd5e1 !important;
        }
        .rnf-scope .rnf-btn-ok {
            background: #15803d !important;
            border-color: #15803d !important;
            color: #ffffff !important;
        }
        .rnf-scope .rnf-btn-warn {
            background: #fffbeb !important;
            border-color: #f59e0b !important;
            color: #92400e !important;
        }
        .rnf-scope .rnf-btn-danger {
            background: #fef2f2 !important;
            border-color: #fecaca !important;
            color: #b91c1c !important;
        }
        .rnf-scope .rnf-table-wrap,
        .rnf-scope .h4-table-wrap { width: 100%; overflow-x: auto; border: 1px solid #cbd5e1; border-radius: 8px; background: #ffffff; margin-top: 8px; }
        .rnf-scope table.rnf-tbl,
        .rnf-scope table.h4-table { width: 100%; border-collapse: collapse; font-size: 12.5px; margin: 0; }
        .rnf-scope table.rnf-tbl th,
        .rnf-scope table.h4-table th { background: #0099cc; color: #ffffff; text-align: left; padding: 8px 10px; font-size: 11.5px; border-bottom: 2px solid #0284c7; white-space: nowrap; }
        .rnf-scope table.rnf-tbl td,
        .rnf-scope table.h4-table td { padding: 8px 10px; border-bottom: 1px solid #e2e8f0; vertical-align: middle; color: #1e293b; }
        .rnf-scope table.rnf-tbl tbody tr:nth-child(even),
        .rnf-scope table.h4-table tbody tr:nth-child(even) { background: #f8fafc; }
        .rnf-scope table.rnf-tbl tbody tr:hover,
        .rnf-scope table.h4-table tbody tr:hover { background: #f0f9ff; }
        .rnf-scope table.rnf-tbl tr.h4-row-obs,
        .rnf-scope table.h4-table tr.h4-row-obs { background: #fef2f2 !important; }
        .rnf-scope table.rnf-tbl td.num, .rnf-scope table.rnf-tbl th.num,
        .rnf-scope table.h4-table td.ref-num, .rnf-scope table.h4-table th.ref-num { text-align: right; font-variant-numeric: tabular-nums; white-space: nowrap; }
        .rnf-scope .rnf-badge, .rnf-scope .ref-badge { display: inline-block; padding: 2px 8px; border-radius: 999px; font-size: 11px; font-weight: 700; }
        .rnf-scope .b-ok, .rnf-scope .ref-badge-ok { background: #dcfce7; color: #166534; }
        .rnf-scope .b-warn, .rnf-scope .ref-badge-warn { background: #fef3c7; color: #92400e; }
        .rnf-scope .b-err, .rnf-scope .ref-badge-err { background: #fee2e2; color: #991b1b; }
        .rnf-scope .b-info, .rnf-scope .ref-badge-info { background: #e0f2fe; color: #075985; }
        .rnf-scope .h4-head {
            display: flex; justify-content: space-between; align-items: flex-start; flex-wrap: wrap; gap: 12px;
            padding-bottom: 14px; margin-bottom: 16px; border-bottom: 1px solid #e2e8f0;
        }
        .rnf-scope .h4-head-text { flex: 1; min-width: 260px; }
        .rnf-scope .h4-card {
            background: #ffffff; border: 1px solid #e2e8f0; border-top: 3px solid #0c4a6e; border-radius: 10px;
            box-shadow: 0 1px 3px rgba(15,23,42,.06); margin-bottom: 16px; overflow: hidden;
        }
        .rnf-scope .h4-card-head {
            display: flex; justify-content: space-between; align-items: center; flex-wrap: wrap; gap: 8px;
            padding: 11px 16px; background: #f8fafc; border-bottom: 1px solid #e2e8f0;
        }
        .rnf-scope .h4-card-title { margin: 0; font-size: 13px; font-weight: 800; color: #0c4a6e; letter-spacing: .02em; text-transform: uppercase; }
        .rnf-scope .h4-card-sub { font-size: 12px; color: #475569; }
        .rnf-scope .h4-card-body { padding: 14px 16px; }
        .rnf-scope .rfdCheckboxChecked, .rnf-scope .rfdCheckboxUnchecked { background: none !important; padding-left: 0 !important; }
        .rnf-scope .rnf-chk-card {
            display: inline-flex; align-items: center; gap: 10px; min-height: 36px; padding: 6px 14px;
            border: 1px solid #cbd5e1; border-radius: 8px; background: #ffffff; color: #1e293b;
            font-size: 12.5px; font-weight: 600; cursor: pointer; user-select: none; margin: 0;
            transition: background-color .15s ease, border-color .15s ease, box-shadow .15s ease;
        }
        .rnf-scope .rnf-chk-card:hover { background: #f8fafc; border-color: #94a3b8; }
        .rnf-scope .rnf-chk-card:focus-within { border-color: #2563eb; box-shadow: 0 0 0 3px rgba(37, 99, 235, 0.18); }
        .rnf-scope .rnf-chk-card.is-checked { background: #eff6ff; border-color: #2563eb; color: #0f172a; }
        .rnf-scope input.rnf-chk-input[type="checkbox"],
        .rnf-scope input.dep-chk-input[type="checkbox"] {
            -webkit-appearance: none !important; -moz-appearance: none !important; appearance: none !important;
            position: relative !important; width: 18px !important; height: 18px !important;
            min-width: 18px !important; min-height: 18px !important; margin: 0 !important; padding: 0 !important;
            border: 1.5px solid #94a3b8 !important; border-radius: 5px !important;
            background: #ffffff !important; background-image: none !important; box-shadow: none !important;
            cursor: pointer; flex-shrink: 0; opacity: 1 !important;
        }
        .rnf-scope input.rnf-chk-input[type="checkbox"]:checked,
        .rnf-scope input.dep-chk-input[type="checkbox"]:checked { background-color: #1d4ed8 !important; border-color: #1d4ed8 !important; }
        .rnf-scope input.rnf-chk-input[type="checkbox"]:checked::after,
        .rnf-scope input.dep-chk-input[type="checkbox"]:checked::after {
            content: ""; position: absolute; left: 5px; top: 2px; width: 5px; height: 9px;
            border: solid #ffffff; border-width: 0 2px 2px 0; transform: rotate(45deg);
        }
        .rnf-scope .rnf-alert { padding: 10px 14px; border-radius: 8px; margin-bottom: 12px; font-size: 12.5px; }
        .rnf-scope .rnf-alert-ok { background: #f0fdf4; border: 1px solid #86efac; color: #166534; }
        .rnf-scope .rnf-alert-err { background: #fef2f2; border: 1px solid #fecaca; color: #991b1b; }
        .rnf-scope .rnf-grid-12 {
            display: grid;
            grid-template-columns: repeat(12, minmax(0, 1fr));
            gap: 12px 14px;
            align-items: end;
        }
        .rnf-scope .rnf-col-2 { grid-column: span 2; }
        .rnf-scope .rnf-col-3 { grid-column: span 3; }
        .rnf-scope .rnf-col-4 { grid-column: span 4; }
        .rnf-scope .rnf-col-6 { grid-column: span 6; }
        .rnf-scope .rnf-col-8 { grid-column: span 8; }
        .rnf-scope .rnf-col-12 { grid-column: span 12; }
        .rnf-scope textarea.rnf-inp {
            min-height: 44px;
            line-height: 1.4;
            resize: vertical;
            font-family: inherit;
        }
        .rnf-scope .rnf-norm-box {
            margin-top: 12px;
            padding: 10px 12px;
            border-radius: 8px;
            background: #f0f9ff;
            border: 1px solid #bae6fd;
            font-size: 12.5px;
            color: #0c4a6e;
            line-height: 1.45;
        }
        .rnf-scope .rnf-guide-banner {
            display: flex;
            align-items: center;
            justify-content: space-between;
            flex-wrap: wrap;
            gap: 8px;
            padding: 9px 14px;
            background: #f8fafc;
            border-bottom: 1px solid #e2e8f0;
            font-size: 12px;
            color: #334155;
        }
        .rnf-scope .rnf-btn.is-busy {
            opacity: 0.72;
            pointer-events: none;
            cursor: wait;
        }
        .rnf-scope .rnf-radio-group {
            display: flex;
            flex-wrap: wrap;
            gap: 12px;
            margin: 10px 0 12px;
        }
        .rnf-scope .rnf-radio-card {
            display: inline-flex;
            align-items: center;
            gap: 10px;
            min-height: 44px;
            padding: 8px 16px;
            border: 1.5px solid #cbd5e1;
            border-radius: 8px;
            background: #ffffff;
            color: #1e293b;
            font-size: 13px;
            font-weight: 600;
            cursor: pointer;
            user-select: none;
            transition: background-color .15s ease, border-color .15s ease, box-shadow .15s ease;
        }
        .rnf-scope .rnf-radio-card:hover { background: #f8fafc; border-color: #94a3b8; }
        .rnf-scope .rnf-radio-card:focus-within { border-color: #2563eb; box-shadow: 0 0 0 3px rgba(37, 99, 235, 0.18); }
        .rnf-scope .rnf-radio-card.is-selected { background: #eff6ff; border-color: #2563eb; color: #0f172a; }
        .rnf-scope input.rnf-radio-input[type="radio"] {
            -webkit-appearance: none !important;
            -moz-appearance: none !important;
            appearance: none !important;
            position: relative !important;
            width: 18px !important;
            height: 18px !important;
            min-width: 18px !important;
            min-height: 18px !important;
            margin: 0 !important;
            border: 1.5px solid #94a3b8 !important;
            border-radius: 999px !important;
            background: #ffffff !important;
            cursor: pointer;
            flex-shrink: 0;
        }
        .rnf-scope input.rnf-radio-input[type="radio"]:checked {
            border-color: #1d4ed8 !important;
            border-width: 5px !important;
        }
        .rnf-scope .rnf-clasif-footer {
            display: flex;
            justify-content: space-between;
            align-items: center;
            flex-wrap: wrap;
            gap: 12px;
            padding-top: 10px;
            border-top: 1px solid #e2e8f0;
        }
        @media (max-width: 1024px) {
            .rnf-scope .rnf-col-4, .rnf-scope .rnf-col-3, .rnf-scope .rnf-col-2 { grid-column: span 6; }
            .rnf-scope .rnf-col-6, .rnf-scope .rnf-col-8 { grid-column: span 12; }
        }
        @media (max-width: 640px) {
            .rnf-scope .rnf-col-2, .rnf-scope .rnf-col-3, .rnf-scope .rnf-col-4,
            .rnf-scope .rnf-col-6, .rnf-scope .rnf-col-8 { grid-column: span 12; }
        }
    </style>

    <div class="rnf-scope">
        <asp:HiddenField ID="hfVentaId" runat="server" />
        <asp:HiddenField ID="hfOrdenId" runat="server" />
        <asp:HiddenField ID="hfTabActiva" runat="server" Value="1" />

        <div style="display:flex; justify-content:space-between; align-items:center; flex-wrap:wrap; gap:10px; margin-bottom:12px;">
            <div>
                <h2 style="margin:0; font-size:18px; font-weight:800; color:#0c4a6e;">ANÁLISIS DE RECLAMO DE RENTA PERSONAS NATURALES (SERVICIO 69)</h2>
                <div style="font-size:12px; color:#64748b;">Análisis → Flujo · Clasificación contable (RALRTI Art. 37), validación documental, retenciones y expediente SRI</div>
            </div>
            <div style="display:flex; gap:8px; flex-wrap:wrap;">
                <a href="PrincipalFlujo.aspx" class="rnf-btn rnf-btn-sec">← Volver a Flujo</a>
                <asp:HyperLink ID="hlVerHistorial" runat="server" CssClass="rnf-btn rnf-btn-sec" Target="_blank" Text="Ver historial" />
            </div>
        </div>

        <asp:Panel ID="pnlMensaje" runat="server" Visible="false" CssClass="rnf-alert">
            <asp:Literal ID="litMensaje" runat="server" />
        </asp:Panel>

        <asp:Panel ID="pnlContenido" runat="server">
            <div class="rnf-card">
                <div class="rnf-ficha-bar">
                    <div><div class="rnf-ficha-lbl">Contribuyente</div><div class="rnf-ficha-val"><asp:Literal ID="litContribuyente" runat="server" /></div></div>
                    <div><div class="rnf-ficha-lbl">RUC / Cédula</div><div class="rnf-ficha-val"><asp:Literal ID="litRuc" runat="server" /></div></div>
                    <div><div class="rnf-ficha-lbl">Orden / Proceso</div><div class="rnf-ficha-val"><asp:Literal ID="litOrdenProceso" runat="server" /></div></div>
                    <div><div class="rnf-ficha-lbl">Ejercicios fiscales</div><div class="rnf-ficha-val"><asp:Literal ID="litEjercicios" runat="server" /></div></div>
                    <div><div class="rnf-ficha-lbl">Condición contable</div><div class="rnf-ficha-val"><asp:Literal ID="litCondicionContable" runat="server" /></div></div>
                    <div><div class="rnf-ficha-lbl">Analista / Estado</div><div class="rnf-ficha-val"><asp:Literal ID="litAnalista" runat="server" /> · <asp:Literal ID="litEstadoServicio" runat="server" /></div></div>
                </div>

                <div class="rnf-steps-bar">
                    <asp:Literal ID="litResumenPasos" runat="server" />
                </div>

                <div class="rnf-guide-banner">
                    <asp:Literal ID="litOrientacionAsesor" runat="server" />
                </div>

                <div class="rnf-tabs">
                    <asp:Button ID="btnTab1" runat="server" Text="1. DECLARACIONES Y PREANÁLISIS" CssClass="rnf-tab-btn" OnClick="CambiarTab_Click" CommandArgument="1" CausesValidation="false" />
                    <asp:Button ID="btnTab4" runat="server" Text="2. DOCUMENTACIÓN Y VALIDACIÓN" CssClass="rnf-tab-btn" OnClick="CambiarTab_Click" CommandArgument="4" CausesValidation="false" />
                    <asp:Button ID="btnTab21" runat="server" Text="2.1 RETENCIONES" CssClass="rnf-tab-btn" OnClick="CambiarTab_Click" CommandArgument="21" CausesValidation="false" />
                    <asp:Button ID="btnTab5" runat="server" Text="3. ANÁLISIS TRIBUTARIO" CssClass="rnf-tab-btn" OnClick="CambiarTab_Click" CommandArgument="5" CausesValidation="false" />
                    <asp:Button ID="btnTab9" runat="server" Text="4. RESULTADO Y CIERRE" CssClass="rnf-tab-btn" OnClick="CambiarTab_Click" CommandArgument="9" CausesValidation="false" />
                </div>

                <div class="rnf-body">
                    <!-- PESTAÑA 1: DECLARACIONES F102/102A Y CLASIFICACIÓN CONTABLE -->
                    <asp:Panel ID="pnlHoja1" runat="server">
                        <div class="rnf-box">
                            <div class="rnf-sec-title">CLASIFICACIÓN CONTABLE</div>
                            <div style="font-size:13px;font-weight:700;color:#0f172a;margin-bottom:4px;">
                                ¿El contribuyente está obligado a llevar contabilidad?
                            </div>
                            <div class="rnf-radio-group">
                                <label class="rnf-radio-card" for="<%= rbObligadoSi.ClientID %>">
                                    <asp:RadioButton ID="rbObligadoSi" runat="server" GroupName="ObligadoContabilidad" CssClass="rfdIgnore" />
                                    <span>SÍ, obligado a llevar contabilidad</span>
                                </label>
                                <label class="rnf-radio-card" for="<%= rbObligadoNo.ClientID %>">
                                    <asp:RadioButton ID="rbObligadoNo" runat="server" GroupName="ObligadoContabilidad" CssClass="rfdIgnore" />
                                    <span>NO, no obligado a llevar contabilidad</span>
                                </label>
                            </div>
                            <div class="rnf-clasif-footer">
                                <div style="display:flex;align-items:center;gap:10px;flex-wrap:wrap;">
                                    <span style="font-size:12px;font-weight:700;color:#475569;">Resultado:</span>
                                    <asp:Label ID="lblResultadoClasificacion" runat="server" CssClass="rnf-badge b-info" Text="No obligado a llevar contabilidad" />
                                </div>
                                <asp:Button ID="btnGuardarClasificacion" runat="server" Text="Guardar clasificación" CssClass="rnf-btn rfdIgnore" OnClick="btnGuardarClasificacion_Click" CausesValidation="false" />
                            </div>
                            <asp:Panel ID="pnlAdvertenciaRlrti" runat="server" Visible="false" class="rnf-norm-box" style="background:#fffbeb;border-color:#fde68a;color:#92400e;">
                                <asp:Literal ID="litSugerenciaRlrti" runat="server" />
                            </asp:Panel>
                            <div style="display:none;">
                                <asp:DropDownList ID="ddlObligadoContabilidad" runat="server">
                                    <asp:ListItem Value="NO" Text="No obligado a llevar contabilidad (Formulario 102A)" />
                                    <asp:ListItem Value="SI" Text="Obligado a llevar contabilidad (Formulario 102)" />
                                </asp:DropDownList>
                                <asp:DropDownList ID="ddlRegimenTributario" runat="server">
                                    <asp:ListItem Value="GENERAL" Text="Régimen General" />
                                    <asp:ListItem Value="RELACION_DEPENDENCIA" Text="Relación de Dependencia" />
                                    <asp:ListItem Value="RIMPE_EMPRENDEDOR" Text="RIMPE Emprendedor" />
                                    <asp:ListItem Value="MIXTO" Text="Mixto (General / Dependencia / RIMPE)" />
                                </asp:DropDownList>
                                <asp:DropDownList ID="ddlMotivoReclamo" runat="server">
                                    <asp:ListItem Value="PAGO_EXCESO" Text="Pago en Exceso (Art. 123 CT)" />
                                    <asp:ListItem Value="PAGO_INDEBIDO" Text="Pago Indebido (Art. 122 CT)" />
                                </asp:DropDownList>
                                <asp:TextBox ID="txtActividadEconomica" runat="server" TextMode="MultiLine" Rows="2" />
                                <asp:TextBox ID="txtCapitalPropio" runat="server" />
                                <asp:TextBox ID="txtIngresosBrutos" runat="server" />
                                <asp:TextBox ID="txtCostosGastos" runat="server" />
                            </div>
                        </div>

                        <div class="rnf-box">
                            <div class="rnf-sec-title">Cargar Declaración de Impuesto a la Renta (Formulario 102A / 102)</div>
                            <div class="rnf-grid">
                                <div>
                                    <label class="rnf-lbl">Ejercicio fiscal</label>
                                    <asp:DropDownList ID="ddlAnioF102" runat="server" CssClass="rnf-inp" />
                                </div>
                                <div>
                                    <label class="rnf-lbl">Archivo PDF de declaración</label>
                                    <asp:FileUpload ID="fuDeclaracionF102" runat="server" CssClass="rnf-inp" accept=".pdf" />
                                </div>
                                <div>
                                    <label class="rnf-lbl">&nbsp;</label>
                                    <label class="rnf-chk-card" for="<%= chkReemplazarF102.ClientID %>">
                                        <asp:CheckBox ID="chkReemplazarF102" runat="server" CssClass="rfdIgnore" />
                                        <span>Reemplazar declaración activa (sustitutiva)</span>
                                    </label>
                                </div>
                                <div>
                                    <asp:Button ID="btnCargarF102" runat="server" Text="Cargar y extraer declaración" CssClass="rnf-btn" OnClick="btnCargarF102_Click" CausesValidation="false" />
                                </div>
                            </div>
                        </div>

                        <div class="rnf-box">
                            <div class="rnf-sec-title">Matriz de Casilleros — Personas Naturales (Declarado vs Ajustado)</div>
                            <asp:Literal ID="litMatrizNaturales" runat="server" />
                            <div class="rnf-grid" style="margin-top:12px;">
                                <div>
                                    <label class="rnf-lbl">Ejercicio ajuste</label>
                                    <asp:DropDownList ID="ddlAnioAjuste" runat="server" CssClass="rnf-inp" />
                                </div>
                                <div>
                                    <label class="rnf-lbl">Casillero</label>
                                    <asp:DropDownList ID="ddlCasilleroAjuste" runat="server" CssClass="rnf-inp" />
                                </div>
                                <div>
                                    <label class="rnf-lbl">Valor ajustado ($)</label>
                                    <asp:TextBox ID="txtValorAjuste" runat="server" CssClass="rnf-inp" />
                                </div>
                                <div>
                                    <label class="rnf-lbl">Observación del analista</label>
                                    <asp:TextBox ID="txtObsAjuste" runat="server" CssClass="rnf-inp" />
                                </div>
                                <div>
                                    <asp:Button ID="btnGuardarAjuste" runat="server" Text="Guardar ajuste" CssClass="rnf-btn" OnClick="btnGuardarAjuste_Click" CausesValidation="false" />
                                </div>
                            </div>
                        </div>

                        <div class="rnf-box">
                            <div class="rnf-sec-title">Informe de Diagnóstico Word (Personas Naturales)</div>
                            <div style="display:flex; gap:10px; flex-wrap:wrap; align-items:center;">
                                <asp:Button ID="btnGenerarInformeWord" runat="server" Text="Generar / Actualizar Informe Word" CssClass="rnf-btn" OnClick="btnGenerarInformeWord_Click" CausesValidation="false" />
                                <asp:HyperLink ID="hlDescargarInformeWord" runat="server" CssClass="rnf-btn rnf-btn-sec" Text="Descargar Informe Word" Visible="false" />
                            </div>
                        </div>
                    </asp:Panel>

                    <!-- PESTAÑA 2: DOCUMENTACIÓN Y VALIDACIÓN -->
                    <asp:Panel ID="pnlHoja4" runat="server" Visible="false">
                        <div class="rnf-box">
                            <div class="rnf-sec-title">Carta de Certificación de Documentación (Persona Natural)</div>
                            <div style="display:flex; gap:10px; flex-wrap:wrap; align-items:center;">
                                <asp:Button ID="btnGenerarCertificado" runat="server" Text="Generar Certificado Word" CssClass="rnf-btn" OnClick="btnGenerarCertificado_Click" CausesValidation="false" />
                                <asp:HyperLink ID="hlDescargarCertificado" runat="server" CssClass="rnf-btn rnf-btn-sec" Text="Descargar Certificado generado" Visible="false" />
                            </div>
                        </div>

                        <div class="rnf-box">
                            <div class="rnf-sec-title">Cargar Documento Legal / Identificación</div>
                            <div class="rnf-grid">
                                <div>
                                    <label class="rnf-lbl">Tipo de documento</label>
                                    <asp:DropDownList ID="ddlTipoDocLegal" runat="server" CssClass="rnf-inp" />
                                </div>
                                <div>
                                    <label class="rnf-lbl">Estado de revisión</label>
                                    <asp:DropDownList ID="ddlEstadoDocLegal" runat="server" CssClass="rnf-inp">
                                        <asp:ListItem Value="CARGADO" Text="CARGADO" />
                                        <asp:ListItem Value="VALIDADO" Text="VALIDADO" />
                                        <asp:ListItem Value="OBSERVADO" Text="OBSERVADO" />
                                        <asp:ListItem Value="NO_APLICA" Text="NO APLICA" />
                                    </asp:DropDownList>
                                </div>
                                <div>
                                    <label class="rnf-lbl">Archivo</label>
                                    <asp:FileUpload ID="fuDocLegal" runat="server" CssClass="rnf-inp" />
                                </div>
                                <div>
                                    <label class="rnf-lbl">Observación / Justificación</label>
                                    <asp:TextBox ID="txtObsDocLegal" runat="server" CssClass="rnf-inp" />
                                </div>
                                <div>
                                    <asp:Button ID="btnSubirDocLegal" runat="server" Text="Guardar documento" CssClass="rnf-btn" OnClick="btnSubirDocLegal_Click" CausesValidation="false" />
                                </div>
                            </div>
                        </div>

                        <div class="rnf-box">
                            <div class="rnf-sec-title">Checklist Documental Legal y de Identificación</div>
                            <asp:Literal ID="litTablaDocsLegal" runat="server" />
                        </div>
                    </asp:Panel>

                    <!-- PESTAÑA 2.1: RETENCIONES -->
                    <asp:Panel ID="pnlHoja21" runat="server" Visible="false">
                        <div class="h4-head">
                            <div class="h4-head-text">
                                <h3 style="margin:0 0 4px;font-size:16px;font-weight:800;color:#0c4a6e;">2.1 Retenciones de Impuesto a la Renta (Comprobantes SRI)</h3>
                                <p style="margin:0;font-size:12.5px;color:#64748b;">Consulta, revisión por comprobante, confirmación por ejercicio y generación de Excel (las retenciones en relación de dependencia / F107 se concilian en la pestaña 3. Análisis Tributario).</p>
                                <asp:UpdatePanel ID="upEstadoConsultaRetenciones" runat="server" UpdateMode="Conditional">
                                    <ContentTemplate>
                                        <p style="margin:6px 0 0;font-size:12px;color:#0369a1;font-weight:600;" role="status">
                                            <asp:Literal ID="litEstadoConsultaRetenciones" runat="server" Mode="Encode" />
                                        </p>
                                        <asp:Timer ID="tmrConsultaRetenciones" runat="server" Enabled="false" Interval="5000" OnTick="tmrConsultaRetenciones_Tick" />
                                    </ContentTemplate>
                                </asp:UpdatePanel>
                            </div>
                            <div style="display:flex;gap:8px;flex-wrap:wrap;align-items:center;">
                                <asp:Button ID="btnConsultarSriRet" runat="server" Text="Consultar retenciones del SRI" CssClass="rnf-btn rnf-btn-sec rfdIgnore" OnClick="btnConsultarSriRet_Click" CausesValidation="false" />
                                <asp:Button ID="btnLimpiarRetenciones21" runat="server" Text="Limpiar retenciones" CssClass="rnf-btn rnf-btn-danger rfdIgnore" OnClick="btnLimpiarRetenciones21_Click" CausesValidation="false" />
                                <asp:HyperLink ID="hlDescargarExcelRetOrden" runat="server" CssClass="rnf-btn rfdIgnore" Target="_blank" Text="Generar Excel consolidado" Visible="false" />
                            </div>
                        </div>
                        <div class="h4-card" style="border-top:3px solid #0284c7;margin-bottom:14px;">
                            <div class="h4-card-head" style="padding:10px 14px;">
                                <h4 class="h4-card-title" style="margin:0;font-size:13.5px;">IMPORTAR RETENCIONES DESDE ARCHIVOS</h4>
                                <span class="h4-card-sub">Incorpore comprobantes de Impuesto a la Renta (código 1) sin reemplazar la consulta al SRI.</span>
                            </div>
                            <div class="h4-card-body" style="padding:12px 14px;">
                                <div style="display:grid;grid-template-columns:repeat(auto-fit,minmax(280px,1fr));gap:12px;">
                                    <div style="border:1px solid #e2e8f0;border-radius:8px;padding:10px 12px;background:#f8fafc;">
                                        <div style="font-size:11px;font-weight:700;color:#0c4a6e;margin-bottom:6px;text-transform:uppercase;">Archivos XML / ZIP masivos</div>
                                        <div style="display:flex;gap:8px;align-items:center;flex-wrap:wrap;">
                                            <asp:FileUpload ID="fuRetXmlZip21" runat="server" AllowMultiple="true" accept=".xml,.zip" CssClass="rnf-inp rfdIgnore" style="flex:1;min-width:170px;" />
                                            <asp:Button ID="btnImportarRetXmlZip21" runat="server" Text="Importar XML / ZIP" CssClass="rnf-btn rfdIgnore" CausesValidation="false" OnClick="btnImportarRetXmlZip21_Click" />
                                        </div>
                                    </div>
                                    <div style="border:1px solid #e2e8f0;border-radius:8px;padding:10px 12px;background:#f8fafc;">
                                        <div style="font-size:11px;font-weight:700;color:#0c4a6e;margin-bottom:6px;text-transform:uppercase;">Listado (Excel / CSV / TXT)</div>
                                        <div style="display:flex;gap:8px;align-items:center;flex-wrap:wrap;">
                                            <asp:FileUpload ID="fuRetListado21" runat="server" accept=".xlsx,.xls,.csv,.txt" CssClass="rnf-inp rfdIgnore" style="flex:1;min-width:170px;" />
                                            <asp:Button ID="btnImportarRetListado21" runat="server" Text="Importar listado" CssClass="rnf-btn rnf-btn-sec rfdIgnore" CausesValidation="false" OnClick="btnImportarRetListado21_Click" />
                                        </div>
                                    </div>
                                </div>
                                <asp:Literal ID="litResumenImportacionRet21" runat="server" />
                            </div>
                        </div>
                        <div style="display:none;">
                            <asp:DropDownList ID="ddlAnioRet" runat="server" />
                            <asp:Button ID="btnConfirmarRet" runat="server" Text="Confirmar" OnClick="btnConfirmarRet_Click" CausesValidation="false" />
                            <asp:Literal ID="litEstadoRetenciones" runat="server" />
                        </div>
                        <asp:Repeater ID="rptRetencionesTab21" runat="server" OnItemCommand="rptRetencionesTab21_ItemCommand">
                            <ItemTemplate>
                                <div class="h4-card">
                                    <div class="h4-card-head">
                                        <div>
                                            <h4 class="h4-card-title">EJERCICIO FISCAL <%# Eval("AnioFiscal") %> — <%#: Eval("RazonSocial") %> (<%#: Eval("IdentificacionLabel") %> <%#: Eval("Ruc") %>)</h4>
                                            <span class="h4-card-sub">
                                                Comprobantes: <strong><%# Eval("CantidadComprobantes") %></strong> &nbsp;·&nbsp;
                                                Total Base Imponible: <strong>$ <%# Eval("TotalBaseTexto") %></strong> &nbsp;·&nbsp;
                                                Total Retenciones IR: <strong>$ <%# Eval("TotalRetencionesTexto") %></strong>
                                            </span>
                                        </div>
                                        <div style="display:flex;gap:8px;align-items:center;flex-wrap:wrap;">
                                            <span class='ref-badge <%# Eval("BadgeCss") %>'><%# Eval("EstadoVisual") %></span>
                                        </div>
                                    </div>
                                    <div class="h4-card-body">
                                        <%# Eval("AlertasHtml") %>
                                        <div style="display:flex;justify-content:space-between;align-items:center;flex-wrap:wrap;gap:8px;margin-bottom:8px;">
                                            <input type="search" class="rnf-inp ret-filter-inp" placeholder="Filtrar por comprobante, autorización o RUC agente..." style="max-width:360px;" />
                                        </div>
                                        <div class="h4-table-wrap" style="margin-bottom:10px;">
                                            <%# Eval("TablaComprobantesHtml") %>
                                        </div>
                                        <div style="display:flex;justify-content:space-between;align-items:center;flex-wrap:wrap;gap:10px;padding:10px 12px;background:#f8fafc;border:1px solid #e2e8f0;border-radius:8px;margin-bottom:10px;">
                                            <div style="font-size:12px;color:#1e293b;">
                                                <%# Eval("ConfirmacionInfoHtml") %>
                                            </div>
                                            <asp:Button ID="btnConfirmarRet21" runat="server" Text="CONFIRMAR RETENCIONES DEL EJERCICIO" CommandName="CONFIRMAR" CommandArgument='<%# Eval("AnioFiscal") %>' Enabled='<%# (bool)Eval("PuedeConfirmar") %>' CssClass="rnf-btn rnf-btn-ok rfdIgnore" CausesValidation="false" />
                                        </div>
                                        <div style="display:flex;justify-content:space-between;align-items:center;flex-wrap:wrap;gap:10px;padding:10px 12px;background:#ffffff;border:1px solid #cbd5e1;border-radius:8px;">
                                            <div style="display:flex;gap:8px;flex-wrap:wrap;align-items:center;">
                                                <asp:HyperLink ID="hlDescargarExcelRet21" runat="server" Target="_blank" Visible='<%# (bool)Eval("TieneArchivo") %>' NavigateUrl='<%# Eval("UrlDescarga") %>' CssClass="rnf-btn rnf-btn-sec rfdIgnore" Text='<%# "Descargar Excel (" + Server.HtmlEncode(Convert.ToString(Eval("NombreArchivo"))) + ")" %>' />
                                            </div>
                                            <div style="display:flex;gap:8px;flex-wrap:wrap;align-items:center;">
                                                <asp:FileUpload ID="fuRetEditado21" runat="server" CssClass="rnf-inp rfdIgnore" style="max-width:260px;" />
                                                <asp:Button ID="btnSubirRetEdit21" runat="server" Text="Cargar versión editada" CommandName="SUBIR_EDITADO" CommandArgument='<%# Eval("AnioFiscal") %>' CssClass="rnf-btn rnf-btn-sec rfdIgnore" CausesValidation="false" />
                                            </div>
                                        </div>
                                    </div>
                                </div>
                            </ItemTemplate>
                        </asp:Repeater>
                    </asp:Panel>

                    <!-- PESTAÑA 3: ANÁLISIS TRIBUTARIO Y DOCUMENTOS ADAPTADOS -->
                    <asp:Panel ID="pnlHoja5" runat="server" Visible="false">
                        <div class="rnf-box">
                            <div class="rnf-sec-title">Validación Tributaria por Ejercicio Fiscal</div>
                            <asp:Literal ID="litResumenTributario" runat="server" />
                        </div>

                        <div class="rnf-box">
                            <div class="rnf-sec-title">Cargar Respaldo Tributario / Contable (según condición del contribuyente)</div>
                            <div class="rnf-grid">
                                <div>
                                    <label class="rnf-lbl">Tipo de respaldo</label>
                                    <asp:DropDownList ID="ddlTipoDocTrib" runat="server" CssClass="rnf-inp" />
                                </div>
                                <div>
                                    <label class="rnf-lbl">Ejercicio fiscal</label>
                                    <asp:DropDownList ID="ddlAnioDocTrib" runat="server" CssClass="rnf-inp" />
                                </div>
                                <div>
                                    <label class="rnf-lbl">Monto sustentado ($)</label>
                                    <asp:TextBox ID="txtMontoDocTrib" runat="server" CssClass="rnf-inp" placeholder="Opcional / según doc" />
                                </div>
                                <div>
                                    <label class="rnf-lbl">Estado</label>
                                    <asp:DropDownList ID="ddlEstadoDocTrib" runat="server" CssClass="rnf-inp">
                                        <asp:ListItem Value="CARGADO" Text="CARGADO" />
                                        <asp:ListItem Value="VALIDADO" Text="VALIDADO" />
                                        <asp:ListItem Value="OBSERVADO" Text="OBSERVADO" />
                                        <asp:ListItem Value="NO_APLICA" Text="NO APLICA" />
                                    </asp:DropDownList>
                                </div>
                                <div>
                                    <label class="rnf-lbl">Archivo</label>
                                    <asp:FileUpload ID="fuDocTrib" runat="server" CssClass="rnf-inp" />
                                </div>
                                <div>
                                    <label class="rnf-lbl">Observación / Justificación</label>
                                    <asp:TextBox ID="txtObsDocTrib" runat="server" CssClass="rnf-inp" />
                                </div>
                                <div>
                                    <asp:Button ID="btnSubirDocTrib" runat="server" Text="Guardar respaldo" CssClass="rnf-btn" OnClick="btnSubirDocTrib_Click" CausesValidation="false" />
                                </div>
                            </div>
                        </div>

                        <div class="rnf-box">
                            <div class="rnf-sec-title">Checklist de Respaldos Tributarios</div>
                            <asp:Literal ID="litTablaDocsTrib" runat="server" />
                        </div>

                        <div class="rnf-box dep-scope rfdIgnore">
                            <style>
                                .dep-scope { display: grid; gap: 14px; }
                                .dep-scope *, .dep-scope *::before, .dep-scope *::after { box-sizing: border-box; }
                                .dep-scope .dep-subtitle { font-size: 12px; color: #475569; line-height: 1.45; margin: 0; }
                                .dep-scope .dep-flag-bar {
                                    display: flex; align-items: flex-end; justify-content: space-between;
                                    flex-wrap: wrap; gap: 12px; background: #f8fafc;
                                    border: 1px solid #e2e8f0; border-radius: 8px; padding: 12px 14px;
                                }
                                .dep-scope .dep-flag-left { display: flex; align-items: flex-end; flex-wrap: wrap; gap: 12px; flex: 1 1 auto; }
                                .dep-scope .dep-field { display: flex; flex-direction: column; gap: 5px; min-width: 0; }
                                .dep-scope .dep-field-lbl { font-size: 11px; font-weight: 700; color: #475569; text-transform: uppercase; letter-spacing: .03em; margin: 0; }
                                .dep-scope .rfdCheckboxChecked, .dep-scope .rfdCheckboxUnchecked { background: none !important; padding-left: 0 !important; }
                                .dep-scope .dep-chk-card {
                                    display: inline-flex; align-items: center; gap: 10px; min-height: 36px; padding: 6px 14px;
                                    border: 1px solid #cbd5e1; border-radius: 8px; background: #ffffff; color: #1e293b;
                                    font-size: 12.5px; font-weight: 600; cursor: pointer; user-select: none; margin: 0;
                                    transition: background-color .15s ease, border-color .15s ease, box-shadow .15s ease;
                                }
                                .dep-scope .dep-chk-card:hover { background: #f8fafc; border-color: #94a3b8; }
                                .dep-scope .dep-chk-card:focus-within { border-color: #2563eb; box-shadow: 0 0 0 3px rgba(37, 99, 235, 0.18); }
                                .dep-scope .dep-chk-card.is-checked { background: #eff6ff; border-color: #2563eb; color: #0f172a; }
                                .dep-scope input.dep-chk-input[type="checkbox"] {
                                    -webkit-appearance: none !important; -moz-appearance: none !important; appearance: none !important;
                                    position: relative !important; width: 18px !important; height: 18px !important;
                                    min-width: 18px !important; min-height: 18px !important; margin: 0 !important; padding: 0 !important;
                                    border: 1.5px solid #94a3b8 !important; border-radius: 5px !important;
                                    background: #ffffff !important; background-image: none !important; box-shadow: none !important;
                                    cursor: pointer; flex-shrink: 0; opacity: 1 !important;
                                    transition: background-color .15s ease, border-color .15s ease;
                                }
                                .dep-scope input.dep-chk-input[type="checkbox"]:checked { background-color: #1d4ed8 !important; border-color: #1d4ed8 !important; }
                                .dep-scope input.dep-chk-input[type="checkbox"]:checked::after {
                                    content: ""; position: absolute; left: 5px; top: 2px; width: 5px; height: 9px;
                                    border: solid #ffffff; border-width: 0 2px 2px 0; transform: rotate(45deg);
                                }
                                .dep-scope input.dep-chk-input[type="checkbox"]:focus-visible { outline: 2px solid #2563eb; outline-offset: 2px; }
                                .dep-scope .dep-upload-box {
                                    background: #ffffff; border: 1px dashed #93c5fd; border-radius: 8px; padding: 14px; display: grid; gap: 12px;
                                }
                                .dep-scope .dep-upload-fields {
                                    display: grid; grid-template-columns: repeat(auto-fit, minmax(175px, 1fr)); gap: 12px; align-items: end;
                                }
                                .dep-scope .dep-upload-actions {
                                    display: flex; align-items: center; justify-content: space-between; flex-wrap: wrap; gap: 10px;
                                    padding-top: 10px; border-top: 1px solid #f1f5f9;
                                }
                                .dep-scope .dep-rev-box {
                                    background: #f8fafc; border: 1px solid #e2e8f0; border-radius: 8px; padding: 12px 14px;
                                    display: grid; grid-template-columns: repeat(auto-fit, minmax(170px, 1fr)); gap: 12px; align-items: end;
                                }
                                .dep-scope .dep-years-list { display: grid; gap: 10px; }
                                .dep-scope .dep-year-card {
                                    background: #ffffff; border: 1px solid #cbd5e1; border-radius: 8px; padding: 12px 14px; display: grid; gap: 10px;
                                }
                                .dep-scope .dep-year-top { display: flex; justify-content: space-between; align-items: center; flex-wrap: wrap; gap: 10px; }
                                .dep-scope .dep-year-title { font-size: 13px; font-weight: 800; color: #0f172a; }
                                .dep-scope .dep-metrics {
                                    display: flex; align-items: center; flex-wrap: wrap; gap: 10px;
                                    font-size: 12px; color: #334155; font-variant-numeric: tabular-nums;
                                }
                                .dep-scope .dep-metric-item {
                                    display: inline-flex; align-items: baseline; gap: 5px; background: #f8fafc;
                                    border: 1px solid #e2e8f0; border-radius: 6px; padding: 4px 9px;
                                }
                                .dep-scope .dep-alert-line {
                                    font-size: 12px; color: #92400e; background: #fffbeb;
                                    border: 1px solid #fde68a; border-radius: 6px; padding: 7px 10px;
                                }
                                .dep-scope .dep-table-wrap { width: 100%; overflow-x: auto; }
                                .dep-scope .dep-badge {
                                    display: inline-flex; align-items: center; padding: 3px 10px; border-radius: 999px;
                                    font-size: 11px; font-weight: 700; white-space: nowrap;
                                }
                                .dep-scope .dep-badge-ok { background: #dcfce7; color: #166534; border: 1px solid #86efac; }
                                .dep-scope .dep-badge-warn { background: #fef3c7; color: #92400e; border: 1px solid #fcd34d; }
                                .dep-scope .dep-badge-err { background: #fee2e2; color: #991b1b; border: 1px solid #fca5a5; }
                                .dep-scope .dep-badge-info { background: #e0f2fe; color: #075985; border: 1px solid #bae6fd; }
                                .dep-scope .dep-badge-muted { background: #f1f5f9; color: #475569; border: 1px solid #cbd5e1; }
                                .dep-scope .dep-dropzone {
                                    display: flex; align-items: center; justify-content: space-between; flex-wrap: wrap; gap: 12px;
                                    border: 1.5px dashed #60a5fa; border-radius: 8px; background: #f8fbff; padding: 12px 14px;
                                    transition: border-color .15s ease, background-color .15s ease;
                                }
                                .dep-scope .dep-dropzone.is-dragover { border-color: #1d4ed8; background: #eff6ff; }
                                .dep-scope .dep-dropzone-info { display: flex; flex-direction: column; gap: 3px; flex: 1 1 240px; }
                                .dep-scope .dep-dropzone-title { font-size: 12.5px; font-weight: 700; color: #0f172a; }
                                .dep-scope .dep-dropzone-hint { font-size: 11.5px; color: #475569; }
                                .dep-scope .dep-preview-box {
                                    background: #ffffff; border: 1.5px solid #93c5fd; border-radius: 8px; padding: 14px; display: grid; gap: 12px;
                                }
                                .dep-scope .dep-preview-hdr {
                                    display: flex; justify-content: space-between; align-items: center; flex-wrap: wrap; gap: 8px;
                                    border-bottom: 1px solid #e2e8f0; padding-bottom: 8px;
                                }
                                .dep-scope .dep-doc-grid { display: grid; grid-template-columns: repeat(auto-fit, minmax(280px, 1fr)); gap: 10px; }
                                .dep-scope .dep-doc-card {
                                    border: 1px solid #e2e8f0; border-radius: 8px; background: #f8fafc; padding: 10px 12px; display: grid; gap: 6px;
                                }
                                .dep-scope .dep-doc-card-top { display: flex; justify-content: space-between; align-items: flex-start; gap: 8px; }
                                .dep-scope .dep-doc-emp { font-size: 12.5px; font-weight: 700; color: #0f172a; }
                                .dep-scope .dep-doc-meta { font-size: 11.5px; color: #475569; }
                                .dep-scope .dep-doc-nums {
                                    display: flex; flex-wrap: wrap; gap: 8px; font-size: 11.5px; color: #334155; font-variant-numeric: tabular-nums;
                                }
                                .dep-scope .dep-doc-actions {
                                    display: flex; justify-content: space-between; align-items: center; flex-wrap: wrap; gap: 8px;
                                    padding-top: 6px; border-top: 1px solid #e2e8f0; font-size: 11.5px;
                                }
                                @media (max-width: 640px) {
                                    .dep-scope .dep-flag-bar, .dep-scope .dep-flag-left, .dep-scope .dep-upload-actions {
                                        flex-direction: column; align-items: stretch;
                                    }
                                }
                            </style>
                            <div class="rnf-sec-title" style="margin-bottom:0;">Documentación de Relación de Dependencia (Formulario 107 y RDEP Complementario)</div>
                            <p class="dep-subtitle">
                                Los respaldos cargados en preanálisis se conservan automáticamente. El <strong>Formulario 107</strong> soporta múltiples empleadores por año y concilia contra el casillero <strong>846</strong> (sin duplicar valores). El <strong>RDEP</strong> es respaldo complementario opcional y no obligatorio para el trabajador.
                            </p>

                            <div class="dep-flag-bar">
                                <div class="dep-flag-left">
                                    <div class="dep-field" style="min-width:120px;">
                                        <label class="dep-field-lbl" for="<%= ddlAnioDep.ClientID %>">Ejercicio fiscal</label>
                                        <asp:DropDownList ID="ddlAnioDep" runat="server" CssClass="rnf-inp rfdIgnore"
                                            AutoPostBack="true" OnSelectedIndexChanged="ddlAnioDep_SelectedIndexChanged" />
                                    </div>
                                    <label class="dep-chk-card" for="<%= chkTieneDep.ClientID %>">
                                        <asp:CheckBox ID="chkTieneDep" runat="server" CssClass="rfdIgnore" />
                                        <span>¿Tuvo ingresos bajo relación de dependencia durante este ejercicio?</span>
                                    </label>
                                </div>
                                <asp:Button ID="btnGuardarDepFlag" runat="server" Text="Guardar respuesta" CssClass="rnf-btn rnf-btn-sec rfdIgnore" OnClick="btnGuardarDepFlag_Click" CausesValidation="false" />
                            </div>

                            <asp:Panel ID="pnlCargaDepAnalisis" runat="server" CssClass="dep-upload-box">
                                <div class="dep-dropzone" id="depDropzoneAnalisis">
                                    <div class="dep-dropzone-info">
                                        <span class="dep-dropzone-title">Carga inteligente de respaldo (Formulario 107 o RDEP opcional)</span>
                                        <span class="dep-dropzone-hint">Seleccione o arrastre el PDF. El sistema identificará el tipo y extraerá los datos para su revisión antes de guardar.</span>
                                    </div>
                                    <div style="display:flex;align-items:center;gap:8px;flex-wrap:wrap;flex:1 1 320px;justify-content:flex-end;">
                                        <asp:FileUpload ID="fuDepArchivo" runat="server" CssClass="rnf-inp rfdIgnore" accept=".pdf" style="max-width:280px;" />
                                        <asp:Button ID="btnAnalizarDepAnalisis" runat="server" Text="Analizar documento PDF" CssClass="rnf-btn rfdIgnore" OnClick="btnAnalizarDepAnalisis_Click" CausesValidation="false" />
                                    </div>
                                </div>
                            </asp:Panel>

                            <asp:Panel ID="pnlPreviewDepAnalisis" runat="server" Visible="false" CssClass="dep-preview-box">
                                <asp:HiddenField ID="hfPreviewTokenDepAnalisis" runat="server" />
                                <asp:HiddenField ID="hfPreviewAnioDepAnalisis" runat="server" />
                                <div class="dep-preview-hdr">
                                    <div>
                                        <div style="font-size:12.5px;font-weight:800;color:#0c4a6e;text-transform:uppercase;">Vista previa y confirmación de datos extraídos</div>
                                        <asp:Literal ID="litPreviewEstadoDeteccionAnalisis" runat="server" />
                                    </div>
                                </div>
                                <div class="dep-upload-fields">
                                    <div class="dep-field">
                                        <label class="dep-field-lbl" for="<%= ddlTipoDep.ClientID %>">Tipo documental</label>
                                        <asp:DropDownList ID="ddlTipoDep" runat="server" CssClass="rnf-inp rfdIgnore">
                                            <asp:ListItem Value="FORMULARIO_107" Text="Formulario 107 (Empleador)" />
                                            <asp:ListItem Value="RDEP_COMPLEMENTARIO" Text="RDEP Complementario (Opcional)" />
                                        </asp:DropDownList>
                                    </div>
                                    <div class="dep-field">
                                        <label class="dep-field-lbl" for="<%= txtRucEmpleadorDep.ClientID %>">RUC empleador</label>
                                        <asp:TextBox ID="txtRucEmpleadorDep" runat="server" CssClass="rnf-inp rfdIgnore" MaxLength="13" placeholder="13 dígitos" />
                                    </div>
                                    <div class="dep-field">
                                        <label class="dep-field-lbl" for="<%= txtNombreEmpleadorDep.ClientID %>">Razón social empleador</label>
                                        <asp:TextBox ID="txtNombreEmpleadorDep" runat="server" CssClass="rnf-inp rfdIgnore" MaxLength="180" />
                                    </div>
                                    <div class="dep-field">
                                        <label class="dep-field-lbl" for="<%= txtRetDep.ClientID %>">Retención IR ($)</label>
                                        <asp:TextBox ID="txtRetDep" runat="server" CssClass="rnf-inp rfdIgnore" placeholder="0.00" />
                                    </div>
                                    <div class="dep-field">
                                        <label class="dep-field-lbl" for="<%= txtIngresosDepAnalisis.ClientID %>">Ingresos gravados ($)</label>
                                        <asp:TextBox ID="txtIngresosDepAnalisis" runat="server" CssClass="rnf-inp rfdIgnore" placeholder="0.00" />
                                    </div>
                                    <div class="dep-field">
                                        <label class="dep-field-lbl" for="<%= txtIessDepAnalisis.ClientID %>">Aporte personal IESS ($)</label>
                                        <asp:TextBox ID="txtIessDepAnalisis" runat="server" CssClass="rnf-inp rfdIgnore" placeholder="0.00" />
                                    </div>
                                    <div class="dep-field">
                                        <label class="dep-field-lbl" for="<%= txtImpuestoCausadoDepAnalisis.ClientID %>">Impuesto causado ($)</label>
                                        <asp:TextBox ID="txtImpuestoCausadoDepAnalisis" runat="server" CssClass="rnf-inp rfdIgnore" placeholder="0.00" />
                                    </div>
                                </div>
                                <div class="dep-upload-actions">
                                    <label class="dep-chk-card" for="<%= chkReemplazarDep.ClientID %>">
                                        <asp:CheckBox ID="chkReemplazarDep" runat="server" CssClass="rfdIgnore" />
                                        <span>Reemplazar si ya existe para este empleador</span>
                                    </label>
                                    <div style="display:flex;gap:8px;flex-wrap:wrap;">
                                        <asp:Button ID="btnConfirmarDepAnalisis" runat="server" Text="Confirmar y guardar" CssClass="rnf-btn rnf-btn-ok rfdIgnore" OnClick="btnConfirmarDepAnalisis_Click" CausesValidation="false" />
                                        <asp:Button ID="btnCancelarPreviewDepAnalisis" runat="server" Text="Cancelar" CssClass="rnf-btn rnf-btn-sec rfdIgnore" OnClick="btnCancelarPreviewDepAnalisis_Click" CausesValidation="false" />
                                    </div>
                                </div>
                            </asp:Panel>
                            <div style="display:none;">
                                <asp:Button ID="btnSubirDep" runat="server" Text="Cargar respaldo F107/RDEP" OnClick="btnSubirDep_Click" CausesValidation="false" />
                            </div>

                            <div class="dep-rev-box">
                                <div class="dep-field">
                                    <label class="dep-field-lbl" for="<%= ddlItemDepRevision.ClientID %>">Documento cargado a revisar</label>
                                    <asp:DropDownList ID="ddlItemDepRevision" runat="server" CssClass="rnf-inp rfdIgnore" />
                                </div>
                                <div class="dep-field">
                                    <label class="dep-field-lbl" for="<%= ddlEstadoDepRevision.ClientID %>">Estado de revisión</label>
                                    <asp:DropDownList ID="ddlEstadoDepRevision" runat="server" CssClass="rnf-inp rfdIgnore">
                                        <asp:ListItem Value="VALIDADO" Text="VALIDADO" />
                                        <asp:ListItem Value="OBSERVADO" Text="OBSERVADO" />
                                        <asp:ListItem Value="CARGADO" Text="CARGADO" />
                                    </asp:DropDownList>
                                </div>
                                <div class="dep-field">
                                    <label class="dep-field-lbl" for="<%= txtRetEditDep.ClientID %>">Ajustar retención F107 (opc. $)</label>
                                    <asp:TextBox ID="txtRetEditDep" runat="server" CssClass="rnf-inp rfdIgnore" placeholder="Dejar vacío para conservar" />
                                </div>
                                <div class="dep-field">
                                    <label class="dep-field-lbl" for="<%= txtObsDepRevision.ClientID %>">Observación de revisión</label>
                                    <asp:TextBox ID="txtObsDepRevision" runat="server" CssClass="rnf-inp rfdIgnore" placeholder="Ej. Conciliado con casillero 846" />
                                </div>
                                <div class="dep-field">
                                    <asp:Button ID="btnActualizarEstadoDep" runat="server" Text="Actualizar estado F107/RDEP" CssClass="rnf-btn rnf-btn-ok rfdIgnore" OnClick="btnActualizarEstadoDep_Click" CausesValidation="false" />
                                </div>
                            </div>

                            <div class="dep-years-list">
                                <asp:Literal ID="litTablaDepAnalisis" runat="server" />
                            </div>
                            <script type="text/javascript">
                                (function () {
                                    function syncRnfDepCheckboxes() {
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
                                        var dz = document.getElementById('depDropzoneAnalisis');
                                        var fu = document.getElementById('<%= fuDepArchivo.ClientID %>');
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
                                    if (document.readyState === 'loading') document.addEventListener('DOMContentLoaded', syncRnfDepCheckboxes);
                                    else syncRnfDepCheckboxes();
                                    if (window.Sys && Sys.WebForms && Sys.WebForms.PageRequestManager) {
                                        Sys.WebForms.PageRequestManager.getInstance().add_endRequest(syncRnfDepCheckboxes);
                                    }
                                })();
                            </script>
                        </div>
                    </asp:Panel>

                    <!-- PESTAÑA 4: RESULTADO Y CIERRE -->
                    <asp:Panel ID="pnlHoja9" runat="server" Visible="false">
                        <div class="rnf-box">
                            <div class="rnf-sec-title" style="display:flex;justify-content:space-between;align-items:center;flex-wrap:wrap;gap:8px;">
                                <span>1. Solicitud de Devolución / Escrito Inicial (Persona Natural)</span>
                                <asp:Label ID="lblEstadoSolicitud" runat="server" CssClass="ref-badge ref-badge-warn" Text="Pendiente" />
                            </div>
                            <div class="rnf-grid">
                                <div>
                                    <label class="rnf-lbl">Ejercicio fiscal</label>
                                    <asp:DropDownList ID="ddlAnioEscrito" runat="server" CssClass="rnf-inp" />
                                </div>
                                <div>
                                    <label class="rnf-lbl">Valor reclamado ($)</label>
                                    <asp:TextBox ID="txtValorReclamadoEscrito" runat="server" CssClass="rnf-inp" />
                                </div>
                                <div>
                                    <label class="rnf-lbl">Cédula contribuyente</label>
                                    <asp:TextBox ID="txtCedulaEscrito" runat="server" CssClass="rnf-inp" />
                                </div>
                                <div>
                                    <label class="rnf-lbl">Correo notificaciones</label>
                                    <asp:TextBox ID="txtCorreoEscrito" runat="server" CssClass="rnf-inp" />
                                </div>
                                <div>
                                    <label class="rnf-lbl">Domicilio notificaciones</label>
                                    <asp:TextBox ID="txtDomicilioEscrito" runat="server" CssClass="rnf-inp" />
                                </div>
                            </div>
                            <div style="display:flex;gap:8px;flex-wrap:wrap;align-items:center;margin-top:12px;">
                                <asp:Button ID="btnGenerarSolicitud" runat="server" Text="Generar Solicitud Word" CssClass="rnf-btn rfdIgnore" OnClick="btnGenerarSolicitud_Click" CausesValidation="false" />
                                <asp:HyperLink ID="hlDescargarSolicitud" runat="server" Target="_blank" Visible="false" CssClass="rnf-btn rnf-btn-sec rfdIgnore" Text="Descargar Solicitud Word (.docx)" />
                            </div>
                            <div style="display:flex;gap:8px;flex-wrap:wrap;align-items:center;border-top:1px dashed #cbd5e1;padding-top:10px;margin-top:12px;">
                                <asp:FileUpload ID="fuEscritoFirmado" runat="server" accept=".pdf,.docx" CssClass="rnf-inp rfdIgnore" style="flex:1;min-width:200px;max-width:340px;" />
                                <asp:Button ID="btnSubirEscritoFirmado" runat="server" Text="Subir escrito firmado" CssClass="rnf-btn rnf-btn-sec rfdIgnore" OnClick="btnSubirEscritoFirmado_Click" CausesValidation="false" />
                            </div>
                        </div>

                        <div class="rnf-box">
                            <div class="rnf-sec-title" style="display:flex;justify-content:space-between;align-items:center;flex-wrap:wrap;gap:8px;">
                                <span>2. Integridad Digital (Carta CD, Listado MD5 y Paquete ZIP)</span>
                                <div style="display:flex;gap:6px;flex-wrap:wrap;">
                                    <asp:Label ID="lblEstadoCartaCd" runat="server" CssClass="ref-badge ref-badge-warn" Text="Carta CD: Pendiente" />
                                    <asp:Label ID="lblEstadoListadoMd5" runat="server" CssClass="ref-badge ref-badge-warn" Text="Listado MD5: Pendiente" />
                                </div>
                            </div>
                            <div style="display:flex; gap:8px; flex-wrap:wrap; align-items:center; margin-bottom:10px;">
                                <asp:Button ID="btnGenerarCartaMd5" runat="server" Text="Generar Carta CD y Listado MD5" CssClass="rnf-btn rfdIgnore" OnClick="btnGenerarCartaMd5_Click" CausesValidation="false" />
                                <asp:HyperLink ID="hlDescargarCartaCd" runat="server" Target="_blank" Visible="false" CssClass="rnf-btn rnf-btn-sec rfdIgnore" Text="Descargar Carta CD (.docx)" />
                                <asp:HyperLink ID="hlDescargarListadoMd5" runat="server" Target="_blank" Visible="false" CssClass="rnf-btn rnf-btn-sec rfdIgnore" Text="Descargar Excel MD5 (.xlsx)" />
                                <asp:Button ID="btnDescargarZip" runat="server" Text="Descargar Paquete Definitivo ZIP" CssClass="rnf-btn rnf-btn-ok rfdIgnore" OnClick="btnDescargarZip_Click" CausesValidation="false" />
                            </div>
                            <asp:Literal ID="litControlIntegridad" runat="server" />
                        </div>

                        <div class="rnf-box">
                            <div class="rnf-sec-title">3. Cierre del Análisis y Continuación del Flujo CRM</div>
                            <div class="rnf-grid">
                                <div>
                                    <label class="rnf-lbl">Valor recuperable final confirmado ($)</label>
                                    <asp:TextBox ID="txtValorFinalCierre" runat="server" CssClass="rnf-inp" />
                                </div>
                                <div>
                                    <label class="rnf-lbl">Observación de cierre / devolución</label>
                                    <asp:TextBox ID="txtObservacionCierre" runat="server" CssClass="rnf-inp" />
                                </div>
                                <div style="display:flex; gap:8px; flex-wrap:wrap;">
                                    <asp:Button ID="btnCerrarYAvanzar" runat="server" Text="Finalizar análisis y continuar" CssClass="rnf-btn rnf-btn-ok" OnClick="btnCerrarYAvanzar_Click" CausesValidation="false" />
                                    <asp:Button ID="btnDevolverComercial" runat="server" Text="Devolver a Comercial" CssClass="rnf-btn rnf-btn-warn" OnClick="btnDevolverComercial_Click" CausesValidation="false" />
                                </div>
                            </div>
                        </div>
                    </asp:Panel>
                </div>
            </div>
        </asp:Panel>
    </div>
    <script type="text/javascript">
        (function () {
            function initRnfGlobalUi() {
                // Sincronizar tarjetas checkbox (.rnf-chk-card y .dep-chk-card)
                var cards = document.querySelectorAll('.rnf-scope .rnf-chk-card, .rnf-scope .dep-chk-card');
                for (var i = 0; i < cards.length; i++) {
                    var card = cards[i];
                    var inp = card.querySelector('input[type="checkbox"]');
                    if (!inp) continue;
                    inp.classList.add('rfdIgnore', 'rnf-chk-input');
                    card.classList.toggle('is-checked', !!inp.checked);
                    if (!inp.getAttribute('data-rnf-bound')) {
                        inp.setAttribute('data-rnf-bound', '1');
                        inp.addEventListener('change', (function (c, el) {
                            return function () { c.classList.toggle('is-checked', !!el.checked); };
                        })(card, inp));
                    }
                }

                // Sincronizar tarjetas radio de Clasificacion Contable (.rnf-radio-card)
                var radioCards = document.querySelectorAll('.rnf-scope .rnf-radio-card');
                function refreshRadioCards() {
                    for (var j = 0; j < radioCards.length; j++) {
                        var rc = radioCards[j];
                        var r = rc.querySelector('input[type="radio"]');
                        if (!r) continue;
                        r.classList.add('rfdIgnore', 'rnf-radio-input');
                        rc.classList.toggle('is-selected', !!r.checked);
                        if (!r.getAttribute('data-rnf-rbound')) {
                            r.setAttribute('data-rnf-rbound', '1');
                            r.addEventListener('change', refreshRadioCards);
                        }
                    }
                }
                refreshRadioCards();

                // Filtro y paginacion ligera cliente para tablas de retenciones 2.1 (manteniendo total general visible)
                document.querySelectorAll('table.tbl-ret-21').forEach(function (tbl) {
                    if (tbl.getAttribute('data-ret-init')) return;
                    tbl.setAttribute('data-ret-init', '1');
                    var tbody = tbl.querySelector('tbody');
                    if (!tbody) return;
                    var rows = Array.prototype.slice.call(tbody.querySelectorAll('tr.ret-data-row'));
                    if (rows.length === 0) return;

                    var cardBody = tbl.closest('.h4-card-body');
                    var filterInp = cardBody ? cardBody.querySelector('input.ret-filter-inp') : null;
                    var pageSize = 25;
                    var page = 1;

                    var pager = document.createElement('div');
                    pager.style.cssText = 'display:flex;justify-content:space-between;align-items:center;padding:8px 6px;font-size:12px;color:#475569;flex-wrap:wrap;gap:8px;';
                    var info = document.createElement('span');
                    var btns = document.createElement('div');
                    btns.style.cssText = 'display:flex;gap:6px;';
                    var prev = document.createElement('button');
                    prev.type = 'button'; prev.className = 'rnf-btn rnf-btn-sec'; prev.textContent = 'Anterior';
                    var next = document.createElement('button');
                    next.type = 'button'; next.className = 'rnf-btn rnf-btn-sec'; next.textContent = 'Siguiente';
                    btns.appendChild(prev); btns.appendChild(next);
                    pager.appendChild(info); pager.appendChild(btns);
                    tbl.parentNode.appendChild(pager);

                    function getFilteredRows() {
                        var term = filterInp ? (filterInp.value || '').trim().toLowerCase() : '';
                        if (!term) return rows;
                        return rows.filter(function (r) {
                            return (r.textContent || '').toLowerCase().indexOf(term) !== -1;
                        });
                    }

                    function renderPage() {
                        var filtered = getFilteredRows();
                        var totalPages = Math.max(1, Math.ceil(filtered.length / pageSize));
                        if (page > totalPages) page = totalPages;
                        var start = (page - 1) * pageSize;
                        var end = start + pageSize;
                        rows.forEach(function (r) { r.style.display = 'none'; });
                        filtered.forEach(function (r, idx) {
                            r.style.display = (idx >= start && idx < end) ? '' : 'none';
                        });
                        info.textContent = filtered.length === 0
                            ? 'Sin coincidencias en la búsqueda'
                            : ('Mostrando ' + (start + 1) + '–' + Math.min(end, filtered.length) + ' de ' + filtered.length + ' líneas (Página ' + page + '/' + totalPages + ')');
                        prev.disabled = page <= 1;
                        next.disabled = page >= totalPages;
                        pager.style.display = rows.length <= pageSize && (!filterInp || !filterInp.value) ? 'none' : 'flex';
                    }

                    if (filterInp) {
                        filterInp.addEventListener('input', function () { page = 1; renderPage(); });
                    }
                    prev.addEventListener('click', function () { if (page > 1) { page--; renderPage(); } });
                    next.addEventListener('click', function () {
                        var totalPages = Math.max(1, Math.ceil(getFilteredRows().length / pageSize));
                        if (page < totalPages) { page++; renderPage(); }
                    });
                    renderPage();
                });

                // Prevencion de doble clic e indicador de procesamiento en botones de accion
                document.querySelectorAll('.rnf-scope input[type="submit"].rnf-btn').forEach(function (btn) {
                    if (btn.getAttribute('data-busy-bound')) return;
                    btn.setAttribute('data-busy-bound', '1');
                    if (btn.id === '<%= btnDescargarZip.ClientID %>') return;
                    btn.addEventListener('click', function (ev) {
                        if (btn.getAttribute('data-rnf-busy') === '1') {
                            ev.preventDefault();
                            return false;
                        }
                        if ((btn.id === '<%= btnCerrarYAvanzar.ClientID %>' || btn.id === '<%= btnDevolverComercial.ClientID %>' || btn.id === '<%= btnLimpiarRetenciones21.ClientID %>')
                            && btn.getAttribute('data-swal-ok') !== '1' && window.Swal) {
                            ev.preventDefault();
                            var esCierre = btn.id === '<%= btnCerrarYAvanzar.ClientID %>';
                            var esLimpiar = btn.id === '<%= btnLimpiarRetenciones21.ClientID %>';
                            Swal.fire({
                                icon: esLimpiar ? 'warning' : 'question',
                                title: esLimpiar
                                    ? '¿Limpiar retenciones cargadas?'
                                    : (esCierre ? '¿Finalizar análisis y continuar?' : '¿Devolver expediente a Comercial?'),
                                text: esLimpiar
                                    ? 'Se eliminarán las retenciones cargadas (SRI XML e importadas) y las confirmaciones de esta orden para volver a cargarlas.'
                                    : (esCierre ? 'Se validará el expediente y avanzará a Trámite SRI.' : 'El expediente retornará a Comercial con la observación ingresada.'),
                                showCancelButton: true,
                                confirmButtonText: esLimpiar ? 'Sí, limpiar' : (esCierre ? 'Sí, finalizar' : 'Sí, devolver'),
                                cancelButtonText: 'Cancelar',
                                confirmButtonColor: esLimpiar ? '#b91c1c' : undefined
                            }).then(function (r) {
                                if (r.isConfirmed) {
                                    btn.setAttribute('data-swal-ok', '1');
                                    btn.click();
                                }
                            });
                            return false;
                        }
                        btn.setAttribute('data-rnf-busy', '1');
                        var esConsultaSri = (btn.id === '<%= btnConsultarSriRet.ClientID %>');
                        setTimeout(function () {
                            btn.classList.add('is-busy');
                            if (esConsultaSri) {
                                btn.disabled = true;
                                btn.value = 'Consultando SRI...';
                            } else {
                                btn.value = 'Procesando...';
                            }
                        }, 10);
                    });
                });
            }
            if (document.readyState === 'loading') document.addEventListener('DOMContentLoaded', initRnfGlobalUi);
            else initRnfGlobalUi();
            if (window.Sys && Sys.WebForms && Sys.WebForms.PageRequestManager) {
                Sys.WebForms.PageRequestManager.getInstance().add_endRequest(initRnfGlobalUi);
            }
        })();
    </script>
</asp:Content>
