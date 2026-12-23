<%@ Page Title="Análisis de Reclamo de Renta Empresas (Servicio 68)" Language="C#" MasterPageFile="~/Site1.Master" AutoEventWireup="true" CodeBehind="AnalisisRentaEmpresasFlujo.aspx.cs" Inherits="AspxMvc.GestionTributaria.AnalisisRentaEmpresasFlujo" MaintainScrollPositionOnPostback="true" ResponseEncoding="utf-8" %>

<asp:Content ID="HeadContent" ContentPlaceHolderID="head" runat="server">
    <script src="https://cdn.jsdelivr.net/npm/sweetalert2@11"></script>
</asp:Content>

<asp:Content ID="MainContent" ContentPlaceHolderID="MainContent" runat="server">
    <style>
        .ref-scope {
            max-width: 1420px;
            margin: 0 auto;
            padding: 14px 12px 40px;
            font-family: -apple-system, BlinkMacSystemFont, "Segoe UI", Roboto, Arial, sans-serif;
            color: #1e293b;
        }
        .ref-scope .ref-card {
            background: #ffffff;
            border: 1px solid #cbdbe9;
            border-radius: 10px;
            box-shadow: 0 2px 10px rgba(15, 23, 42, 0.05);
            overflow: hidden;
            margin-bottom: 16px;
        }
        .ref-scope .ref-ficha-bar {
            display: grid;
            grid-template-columns: repeat(auto-fit, minmax(190px, 1fr));
            gap: 10px 14px;
            padding: 14px 18px;
            background: #f8fafc;
            border-bottom: 1px solid #e2e8f0;
        }
        .ref-scope .ref-ficha-lbl { font-size: 10.5px; font-weight: 700; text-transform: uppercase; letter-spacing: 0.04em; color: #64748b; }
        .ref-scope .ref-ficha-val { font-size: 13px; font-weight: 700; color: #0f172a; margin-top: 2px; word-break: break-word; }
        .ref-scope .ref-steps-bar {
            display: grid;
            grid-template-columns: repeat(auto-fit, minmax(170px, 1fr));
            gap: 8px;
            padding: 12px 18px;
            background: #ffffff;
            border-bottom: 1px solid #e2e8f0;
        }
        .ref-scope .ref-step-pill {
            border: 1px solid #cbd5e1;
            border-radius: 8px;
            padding: 8px 10px;
            background: #f8fafc;
            font-size: 11.5px;
        }
        .ref-scope .ref-step-pill.ok { border-color: #86efac; background: #f0fdf4; }
        .ref-scope .ref-step-pill.warn { border-color: #fde68a; background: #fffbeb; }
        html body main.app-content div.ref-scope div.ref-tabs {
            display: flex !important;
            align-items: stretch !important;
            background: #eef3f8 !important;
            padding: 0 12px !important;
            border: none !important;
            border-bottom: 2px solid #cbd5e1 !important;
            border-radius: 0 !important;
            overflow-x: auto !important;
            max-width: 100% !important;
            gap: 2px !important;
            scrollbar-width: thin;
        }
        html body main.app-content div.ref-scope div.ref-tabs input[type="submit"].ref-tab-btn,
        #MainContent_btnTab1,
        #MainContent_btnTab4,
        #MainContent_btnTab21,
        #MainContent_btnTab5,
        #MainContent_btnTab9 {
            appearance: none !important;
            -webkit-appearance: none !important;
            margin: 0 !important;
            padding: 12px 20px !important;
            font-size: 12.5px !important;
            font-weight: 600 !important;
            line-height: 1.2 !important;
            color: #0c4a6e !important;
            background: transparent !important;
            background-color: transparent !important;
            background-image: none !important;
            border: 0 !important;
            border-top: 0 !important;
            border-left: 0 !important;
            border-right: 0 !important;
            border-bottom: 3px solid transparent !important;
            border-radius: 0 !important;
            box-shadow: none !important;
            text-shadow: none !important;
            cursor: pointer !important;
            white-space: nowrap !important;
            min-height: 0 !important;
            transition: background-color .15s ease, color .15s ease, border-color .15s ease;
        }
        html body main.app-content div.ref-scope div.ref-tabs input[type="submit"].ref-tab-btn:hover,
        #MainContent_btnTab1:hover,
        #MainContent_btnTab4:hover,
        #MainContent_btnTab21:hover,
        #MainContent_btnTab5:hover,
        #MainContent_btnTab9:hover {
            background: #e0edf7 !important;
            background-color: #e0edf7 !important;
            color: #0f3a60 !important;
            border: 0 !important;
            border-bottom: 3px solid #93c5fd !important;
            border-radius: 0 !important;
            box-shadow: none !important;
        }
        html body main.app-content div.ref-scope div.ref-tabs input[type="submit"].ref-tab-btn.active,
        html body main.app-content div.ref-scope div.ref-tabs input[type="submit"].ref-tab-btn.active:hover,
        #MainContent_btnTab1.active,
        #MainContent_btnTab4.active,
        #MainContent_btnTab21.active,
        #MainContent_btnTab5.active,
        #MainContent_btnTab9.active,
        #MainContent_btnTab1.active:hover,
        #MainContent_btnTab4.active:hover,
        #MainContent_btnTab21.active:hover,
        #MainContent_btnTab5.active:hover,
        #MainContent_btnTab9.active:hover {
            background: #0c4a6e !important;
            background-color: #0c4a6e !important;
            color: #ffffff !important;
            font-weight: 700 !important;
            border: 0 !important;
            border-bottom: 3px solid #00b4d8 !important;
            border-radius: 0 !important;
            box-shadow: none !important;
        }
        .ref-scope .ref-body { padding: 18px 20px; }
        .ref-scope .ref-title { margin: 0 0 4px; font-size: 16px; font-weight: 800; color: #0c4a6e; }
        .ref-scope .ref-desc { margin: 0 0 14px; font-size: 12.5px; color: #64748b; }
        .ref-scope .ref-toolbar {
            display: flex; flex-wrap: wrap; align-items: flex-end; gap: 10px;
            padding: 12px; background: #f8fafc; border: 1px solid #e2e8f0; border-radius: 8px; margin-bottom: 14px;
        }
        .ref-scope .ref-field { display: flex; flex-direction: column; gap: 3px; }
        .ref-scope .ref-field label { font-size: 11px; font-weight: 700; color: #475569; text-transform: uppercase; }
        .ref-scope .ref-input, .ref-scope select.ref-input, .ref-scope textarea.ref-input {
            padding: 6px 9px; border: 1px solid #cbd5e1; border-radius: 6px; font-size: 12.5px; background: #ffffff; color: #0f172a; background-image: none; box-shadow: none;
        }
        .ref-scope .ref-btn {
            min-height: 36px;
            padding: 7px 14px; border-radius: 6px; font-size: 12.5px; font-weight: 700; cursor: pointer;
            border: 1px solid #cbd5e1; background: #ffffff; color: #334155; background-image: none; box-shadow: none; text-decoration: none; display: inline-flex; align-items: center; justify-content: center; gap: 6px;
            transition: background-color .15s ease, border-color .15s ease, box-shadow .15s ease, filter .15s ease;
        }
        .swal2-container { z-index: 20000 !important; }
        .ref-scope .ref-btn-pri { background: #0284c7; border-color: #0284c7; color: #ffffff; }
        .ref-scope .ref-btn-ok { background: #15803d; border-color: #15803d; color: #ffffff; }
        .ref-scope .ref-btn-warn { background: #fffbeb; border-color: #f59e0b; color: #92400e; }
        .ref-scope .ref-btn-danger { background: #fef2f2; border-color: #fecaca; color: #b91c1c; }
        .ref-scope .ref-btn:disabled, .ref-scope .ref-btn[disabled] { opacity: .55; cursor: not-allowed; filter: grayscale(0.2); }
        .ref-scope .ref-input { min-height: 36px; }
        .ref-scope .ref-sec-head { margin: 14px 0 8px; padding-bottom: 4px; border-bottom: 1px solid #e2e8f0; font-size: 13.5px; font-weight: 800; color: #0c4a6e; display: flex; justify-content: space-between; align-items: center; }
        .ref-scope .ref-decl-chips { display: flex; flex-wrap: wrap; gap: 8px; margin-bottom: 12px; }
        .ref-scope .ref-decl-chip { padding: 6px 11px; border-radius: 7px; border: 1px solid #cbd5e1; background: #f8fafc; font-size: 12px; color: #1e293b; display: inline-flex; align-items: center; gap: 8px; }
        .ref-scope .ref-exec-grid { display: grid; grid-template-columns: repeat(auto-fit, minmax(190px, 1fr)); gap: 10px; padding: 14px; background: #f8fafc; border: 1px solid #e2e8f0; border-radius: 10px; margin-bottom: 14px; }
        .ref-scope .ref-exec-item { background: #ffffff; border: 1px solid #e2e8f0; border-radius: 8px; padding: 10px 12px; }
        .ref-scope .ref-exec-lbl { font-size: 10.5px; font-weight: 700; text-transform: uppercase; color: #64748b; }
        .ref-scope .ref-exec-val { font-size: 14px; font-weight: 800; color: #0c4a6e; margin-top: 3px; }
        .ref-scope details.h4-details { background: #ffffff; border: 1px solid #e2e8f0; border-radius: 10px; margin-bottom: 12px; box-shadow: 0 1px 3px rgba(15,23,42,.05); }
        .ref-scope details.h4-details > summary { list-style: none; cursor: pointer; padding: 11px 16px; background: #f8fafc; font-size: 12.5px; font-weight: 800; color: #0c4a6e; text-transform: uppercase; letter-spacing: .02em; display: flex; justify-content: space-between; align-items: center; border-radius: 10px; }
        .ref-scope details.h4-details[open] > summary { border-bottom: 1px solid #e2e8f0; border-radius: 10px 10px 0 0; }
        .ref-scope details.h4-details > summary span.h4-sum-hint { font-size: 11px; font-weight: 600; color: #64748b; text-transform: none; }
        .ref-scope .ref-table-wrap { width: 100%; overflow-x: auto; border: 1px solid #cbd5e1; border-radius: 6px; margin-bottom: 14px; }
        .ref-scope .ref-table { width: 100%; border-collapse: collapse; font-size: 12px; }
        .ref-scope .ref-table th { background: #0099cc; color: #ffffff; padding: 7px 8px; text-align: left; border: 1px solid #0284c7; white-space: nowrap; }
        .ref-scope .ref-table td { padding: 6px 8px; border: 1px solid #e2e8f0; vertical-align: middle; }
        .ref-scope .ref-num { text-align: right; font-variant-numeric: tabular-nums; white-space: nowrap; }
        .ref-scope .ref-alert { padding: 10px 14px; border-radius: 8px; margin-bottom: 12px; font-size: 12.5px; font-weight: 600; }
        .ref-scope .ref-alert-err { background: #fef2f2; border: 1px solid #fecaca; color: #991b1b; }
        .ref-scope .ref-alert-ok { background: #f0fdf4; border: 1px solid #bbf7d0; color: #166534; }
        .ref-scope .ref-badge { display: inline-block; padding: 2px 7px; border-radius: 999px; font-size: 10.5px; font-weight: 700; }
        .ref-scope .ref-badge-ok { background: #dcfce7; color: #166534; }
        .ref-scope .ref-badge-warn { background: #fef3c7; color: #92400e; }
        .ref-scope .ref-badge-err { background: #fee2e2; color: #991b1b; }
        .ref-scope .ref-badge-info { background: #e0f2fe; color: #075985; }
        .ref-scope .ref-btn { transition: background-color .15s ease, border-color .15s ease, box-shadow .15s ease; }
        .ref-scope .ref-btn:hover { filter: brightness(0.95); }
        .ref-scope .ref-btn:focus, .ref-scope .ref-input:focus { outline: none; border-color: #0284c7; box-shadow: 0 0 0 2px rgba(2,132,199,.18); }

        /* Estilos exclusivos Hoja 4: Levantamiento Documental y Contable */
        .ref-scope .h4-head {
            display: flex; justify-content: space-between; align-items: flex-start; flex-wrap: wrap; gap: 12px;
            padding-bottom: 14px; margin-bottom: 16px; border-bottom: 1px solid #e2e8f0;
        }
        .ref-scope .h4-head-text { flex: 1; min-width: 260px; }
        .ref-scope .h4-kpis { display: flex; flex-wrap: wrap; gap: 8px; }
        .ref-scope .h4-kpi {
            display: flex; align-items: center; gap: 7px; padding: 6px 11px;
            border-radius: 8px; border: 1px solid #e2e8f0; background: #f8fafc; font-size: 12px; color: #334155;
        }
        .ref-scope .h4-kpi strong { font-size: 14px; font-weight: 800; }
        .ref-scope .h4-kpi-load { background: #eff6ff; border-color: #bfdbfe; color: #1e40af; }
        .ref-scope .h4-kpi-pend { background: #fffbeb; border-color: #fde68a; color: #92400e; }
        .ref-scope .h4-kpi-ok { background: #f0fdf4; border-color: #bbf7d0; color: #166534; }
        .ref-scope .h4-kpi-obs { background: #fef2f2; border-color: #fecaca; color: #991b1b; }

        .ref-scope .h4-card {
            background: #ffffff; border: 1px solid #e2e8f0; border-radius: 10px;
            box-shadow: 0 1px 3px rgba(15,23,42,.06); margin-bottom: 16px; overflow: hidden;
        }
        .ref-scope .h4-card-head {
            display: flex; justify-content: space-between; align-items: center; flex-wrap: wrap; gap: 8px;
            padding: 11px 16px; background: #f8fafc; border-bottom: 1px solid #e2e8f0;
        }
        .ref-scope .h4-card-title { margin: 0; font-size: 13px; font-weight: 800; color: #0c4a6e; letter-spacing: .02em; text-transform: uppercase; }
        .ref-scope .h4-card-sub { font-size: 11.5px; color: #64748b; }
        .ref-scope .h4-card-body { padding: 14px 16px; }
        .ref-scope .h4-upload { border-top: 3px solid #0284c7; }
        .ref-scope .h4-review { border-top: 3px solid #0099cc; background: #ffffff; }

        .ref-scope .h4-subgrid { display: grid; grid-template-columns: repeat(12, minmax(0, 1fr)); gap: 12px; }
        .ref-scope .h4-subblock {
            background: #f8fafc; border: 1px solid #e2e8f0; border-radius: 8px; padding: 12px;
            display: flex; flex-direction: column; gap: 10px;
        }
        .ref-scope .h4-subblock-title {
            font-size: 11px; font-weight: 800; color: #0369a1; text-transform: uppercase;
            letter-spacing: .04em; border-bottom: 1px solid #e2e8f0; padding-bottom: 5px;
        }
        .ref-scope .h4-col-5 { grid-column: span 5; }
        .ref-scope .h4-col-4 { grid-column: span 4; }
        .ref-scope .h4-col-3 { grid-column: span 3; }
        .ref-scope .h4-col-6 { grid-column: span 6; }
        .ref-scope .h4-col-2 { grid-column: span 2; }
        .ref-scope .h4-col-12 { grid-column: span 12; }
        .ref-scope .h4-inline-2 { display: grid; grid-template-columns: 1fr 1fr; gap: 10px; }
        .ref-scope .h4-file-meta { font-size: 11px; color: #64748b; line-height: 1.4; }
        .ref-scope .h4-file-name { font-size: 11.5px; font-weight: 600; color: #0c4a6e; word-break: break-all; }
        .ref-scope .h4-actions-end { display: flex; justify-content: space-between; align-items: center; flex-wrap: wrap; gap: 10px; margin-top: 4px; }
        .ref-scope .h4-btn-upload { padding: 9px 18px; font-size: 13px; box-shadow: 0 2px 4px rgba(2,132,199,.22); }
        .ref-scope .h4-btn-review { padding: 8px 16px; font-size: 12.5px; box-shadow: 0 2px 4px rgba(21,128,61,.18); }

        .ref-scope .h4-legend { display: flex; flex-wrap: wrap; gap: 6px; align-items: center; }
        .ref-scope .h4-badge-rev { background: #e0f2fe; color: #0369a1; }
        .ref-scope .h4-badge-load { background: #dbeafe; color: #1d4ed8; }
        .ref-scope .h4-badge-na { background: #f1f5f9; color: #475569; border: 1px solid #cbd5e1; }

        .ref-scope .h4-table-wrap { border: 1px solid #cbd5e1; border-radius: 8px; overflow-x: auto; margin-bottom: 16px; background: #ffffff; }
        .ref-scope .h4-table { width: 100%; border-collapse: collapse; font-size: 12.5px; }
        .ref-scope .h4-table th { background: #0099cc; color: #ffffff; padding: 9px 10px; text-align: left; border-bottom: 2px solid #0284c7; font-size: 11.5px; letter-spacing: .02em; }
        .ref-scope .h4-table td { padding: 9px 10px; border-bottom: 1px solid #e2e8f0; vertical-align: middle; color: #1e293b; }
        .ref-scope .h4-table tbody tr:nth-child(even) { background: #f8fafc; }
        .ref-scope .h4-table tbody tr:hover { background: #f0f9ff; }
        .ref-scope .h4-table tr.h4-group-row td {
            background: #e0f2fe; color: #0c4a6e; font-weight: 800; font-size: 11.5px;
            text-transform: uppercase; letter-spacing: .04em; padding: 8px 10px; border-top: 1px solid #bae6fd; border-bottom: 1px solid #bae6fd;
        }
        .ref-scope .h4-table tr.h4-group-comp td { background: #f1f5f9; color: #334155; border-top-color: #cbd5e1; border-bottom-color: #cbd5e1; }
        .ref-scope .h4-table tr.h4-row-obs { background: #fef2f2 !important; }
        .ref-scope .h4-table tr.h4-row-pend td:first-child { border-left: 3px solid #f59e0b; }
        .ref-scope .h4-table tr.h4-row-obs td:first-child { border-left: 3px solid #dc2626; }
        .ref-scope .h4-doc-title { font-weight: 600; color: #0f172a; line-height: 1.35; }
        .ref-scope .h4-cat-pill { display: inline-block; font-size: 10px; font-weight: 700; padding: 2px 6px; border-radius: 4px; background: #e0f2fe; color: #0369a1; }
        .ref-scope .h4-cat-comp { background: #f1f5f9; color: #475569; }
        @media (max-width: 980px) {
            .ref-scope .h4-col-5, .ref-scope .h4-col-4, .ref-scope .h4-col-3, .ref-scope .h4-col-6, .ref-scope .h4-col-2 { grid-column: span 12; }
            .ref-scope .h4-inline-2 { grid-template-columns: 1fr; }
        }
    </style>
    <div class="ref-scope">
        <asp:HiddenField ID="hfTabActiva" runat="server" Value="1" />
        <asp:HiddenField ID="hfVentaId" runat="server" />
        <asp:HiddenField ID="hfOrdenId" runat="server" />

        <div style="display:flex;justify-content:space-between;align-items:center;flex-wrap:wrap;gap:10px;margin-bottom:12px;">
            <div>
                <h2 style="margin:0;font-size:18px;font-weight:800;color:#0c4a6e;">ANÁLISIS DE RECLAMO DE RENTA EMPRESAS (SERVICIO 68)</h2>
                <div style="font-size:12px;color:#64748b;">Análisis → Flujo · Control documental, contable, tributario y cierre de expediente</div>
            </div>
            <div style="display:flex;gap:8px;flex-wrap:wrap;">
                <asp:HyperLink ID="hlVolverFlujo" runat="server" NavigateUrl="~/GestionTributaria/PrincipalFlujo.aspx" CssClass="ref-btn" Text="← Volver a Flujo" />
                <asp:HyperLink ID="hlVerHistorial" runat="server" Target="_blank" CssClass="ref-btn" Text="Ver historial" />
            </div>
        </div>

        <asp:Panel ID="pnlError" runat="server" Visible="false" CssClass="ref-alert ref-alert-err">
            <asp:Literal ID="litError" runat="server" Mode="Encode" />
        </asp:Panel>
        <asp:Panel ID="pnlOk" runat="server" Visible="false" CssClass="ref-alert ref-alert-ok">
            <asp:Literal ID="litOk" runat="server" Mode="Encode" />
        </asp:Panel>

        <asp:Panel ID="pnlContenido" runat="server" CssClass="ref-card">
            <div class="ref-ficha-bar">
                <div><div class="ref-ficha-lbl">Contribuyente</div><div class="ref-ficha-val"><asp:Literal ID="litContribuyente" runat="server" Mode="Encode" /></div></div>
                <div><div class="ref-ficha-lbl">RUC</div><div class="ref-ficha-val"><asp:Literal ID="litRuc" runat="server" Mode="Encode" /></div></div>
                <div><div class="ref-ficha-lbl">Venta · Orden · Proceso</div><div class="ref-ficha-val"><asp:Literal ID="litOrdenProceso" runat="server" Mode="Encode" /></div></div>
                <div><div class="ref-ficha-lbl">Ejercicios Fiscales</div><div class="ref-ficha-val"><asp:Literal ID="litEjercicios" runat="server" Mode="Encode" /></div></div>
                <div><div class="ref-ficha-lbl">Analista Responsable</div><div class="ref-ficha-val"><asp:Literal ID="litAnalista" runat="server" Mode="Encode" /></div></div>
                <div><div class="ref-ficha-lbl">Estado · Servicio</div><div class="ref-ficha-val"><asp:Literal ID="litEstadoServicio" runat="server" Mode="Encode" /></div></div>
            </div>

            <div class="ref-steps-bar">
                <asp:Literal ID="litIndicadoresAvance" runat="server" />
            </div>

            <div class="ref-tabs">
                <asp:Button ID="btnTab1" runat="server" Text="1. DECLARACIONES" CommandArgument="1" OnClick="CambiarTab_Click" CausesValidation="false" CssClass="ref-tab-btn" />
                <asp:Button ID="btnTab4" runat="server" Text="2. DOCUMENTACIÓN Y VALIDACIÓN" CommandArgument="4" OnClick="CambiarTab_Click" CausesValidation="false" CssClass="ref-tab-btn" />
                <asp:Button ID="btnTab21" runat="server" Text="2.1 RETENCIONES" CommandArgument="21" OnClick="CambiarTab_Click" CausesValidation="false" CssClass="ref-tab-btn" />
                <asp:Button ID="btnTab5" runat="server" Text="3. ANÁLISIS TRIBUTARIO" CommandArgument="5" OnClick="CambiarTab_Click" CausesValidation="false" CssClass="ref-tab-btn" />
                <asp:Button ID="btnTab9" runat="server" Text="4. RESULTADO Y CIERRE" CommandArgument="9" OnClick="CambiarTab_Click" CausesValidation="false" CssClass="ref-tab-btn" />
                <asp:Button ID="btnTab2" runat="server" Visible="false" CommandArgument="2" OnClick="CambiarTab_Click" CausesValidation="false" />
                <asp:Button ID="btnTab3" runat="server" Visible="false" CommandArgument="3" OnClick="CambiarTab_Click" CausesValidation="false" />
                <asp:Button ID="btnTab6" runat="server" Visible="false" CommandArgument="6" OnClick="CambiarTab_Click" CausesValidation="false" />
                <asp:Button ID="btnTab7" runat="server" Visible="false" CommandArgument="7" OnClick="CambiarTab_Click" CausesValidation="false" />
                <asp:Button ID="btnTab8" runat="server" Visible="false" CommandArgument="8" OnClick="CambiarTab_Click" CausesValidation="false" />
            </div>

            <div class="ref-body">
                <!-- APARTADO 1: DECLARACIONES -->
                <asp:Panel ID="pnlHoja1" runat="server">
                    <h3 class="ref-title">Declaraciones de Impuesto a la Renta (F101 / 1021)</h3>
                    <p class="ref-desc">Cargue o consulte las declaraciones por ejercicio fiscal. Los valores originales extraídos del SRI permanecen inmutables.</p>
                    <asp:Literal ID="litEstadoDeclaraciones" runat="server" />
                    <div class="ref-toolbar">
                        <div class="ref-field">
                            <label>Ejercicio fiscal</label>
                            <asp:DropDownList ID="ddlAnioF101" runat="server" CssClass="ref-input" />
                        </div>
                        <div class="ref-field" style="flex:1;min-width:240px;">
                            <label>Archivo PDF Formulario 101 / 1021</label>
                            <asp:FileUpload ID="fuF101" runat="server" accept=".pdf" CssClass="ref-input" />
                        </div>
                        <asp:Button ID="btnCargarF101" runat="server" Text="Leer y guardar F101" CssClass="ref-btn ref-btn-pri" CausesValidation="false" OnClick="btnCargarF101_Click" />
                    </div>
                    <div class="ref-table-wrap"><asp:Literal ID="litTablaHoja1" runat="server" /></div>
                </asp:Panel>

                <!-- APARTADO 3 (SECCIONES AGRUPADAS): ANÁLISIS TRIBUTARIO -->
                <asp:Panel ID="pnlHoja2" runat="server" Visible="false">
                    <h3 class="ref-title">Análisis Tributario y Conciliación</h3>
                    <p class="ref-desc">Cruce de valores declarados, respaldo contable, cálculo real y ajustes justificados del analista.</p>

                    <div class="ref-sec-head"><span>Diferencias e inconsistencias detectadas</span></div>
                    <div class="ref-table-wrap" style="margin-bottom:14px;"><asp:Literal ID="litTablaHoja2" runat="server" /></div>

                    <details class="h4-details" open="open" style="margin-bottom:14px;">
                        <summary><span>Cargar documento contable o tributario faltante</span><span class="h4-sum-hint">Exclusivo catálogo contable/tributario · mismo expediente y versionado</span></summary>
                        <div class="h4-card-body">
                            <div class="h4-subgrid" style="align-items:end;">
                                <div class="ref-field h4-col-4">
                                    <label>Tipo de documento</label>
                                    <asp:DropDownList ID="ddlTipoDocTab3" runat="server" CssClass="ref-input" />
                                </div>
                                <div class="ref-field h4-col-2">
                                    <label>Ejercicio fiscal</label>
                                    <asp:DropDownList ID="ddlAnioDocTab3" runat="server" CssClass="ref-input" />
                                </div>
                                <div class="ref-field h4-col-2" id="divMontoDocTab3">
                                    <label>Monto sustentado (opcional)</label>
                                    <asp:TextBox ID="txtMontoDocTab3" runat="server" CssClass="ref-input" placeholder="0.00" />
                                </div>
                                <div class="ref-field h4-col-4">
                                    <label>Archivo</label>
                                    <asp:FileUpload ID="fuDocTab3" runat="server" accept=".pdf,.xlsx,.xlsm,.xls,.docx,.png,.jpg,.jpeg" CssClass="ref-input" />
                                </div>
                                <div class="ref-field h4-col-12">
                                    <div style="display:flex;gap:10px;flex-wrap:wrap;align-items:center;">
                                        <asp:TextBox ID="txtObsDocTab3" runat="server" CssClass="ref-input" MaxLength="500" style="flex:1;min-width:220px;" placeholder="Observación de carga (opcional)..." />
                                        <asp:Button ID="btnSubirDocTab3" runat="server" Text="Cargar y analizar documento" CssClass="ref-btn ref-btn-pri" CausesValidation="false" OnClick="btnSubirDocTab3_Click" />
                                    </div>
                                </div>
                            </div>
                        </div>
                    </details>
                </asp:Panel>

                <asp:Panel ID="pnlHoja3" runat="server" Visible="false">
                    <div class="ref-table-wrap"><asp:Literal ID="litTablaHoja3" runat="server" /></div>
                </asp:Panel>

                <!-- HOJA 4: LEVANTAMIENTO CONTABLE -->
                <asp:Panel ID="pnlHoja4" runat="server" Visible="false">
                    <div class="h4-head">
                        <div class="h4-head-text">
                            <h3 class="ref-title">Expediente Legal y Administrativo</h3>
                            <p class="ref-desc" style="margin-bottom:0;">Certificado de documentación, firma electrónica, nombramiento, poder de representación y certificación bancaria.</p>
                        </div>
                        <asp:Literal ID="litKpisHoja4" runat="server" />
                    </div>

                    <div class="h4-card" style="border-top:3px solid #0c4a6e;">
                        <div class="h4-card-head">
                            <h4 class="h4-card-title">Documentos Generados (Expediente SRI)</h4>
                            <span class="h4-card-sub">Generación desde plantillas oficiales, recepción con validación de firma electrónica y trazabilidad en Cliente 360.</span>
                        </div>
                        <div class="h4-card-body">
                            <div class="h4-subgrid">
                                <div class="h4-subblock h4-col-12">
                                    <div class="h4-subblock-title" style="display:flex;justify-content:space-between;align-items:center;">
                                        <span>A. Certificado de documentación (Word)</span>
                                        <asp:Label ID="lblEstadoCertificado" runat="server" CssClass="ref-badge ref-badge-warn" Text="Pendiente de generación" />
                                    </div>
                                    <asp:Literal ID="litResumenDatosCertificado" runat="server" />
                                    <div style="display:flex;gap:8px;flex-wrap:wrap;align-items:center;">
                                        <asp:Button ID="btnGenerarCertificado" runat="server" Text="Generar certificado" CssClass="ref-btn ref-btn-pri" CausesValidation="false" OnClick="btnGenerarCertificado_Click" />
                                        <asp:HyperLink ID="hlDescargarCertificado" runat="server" Target="_blank" Visible="false" CssClass="ref-btn" Text="Descargar Word (.docx)" />
                                    </div>
                                    <div style="border-top:1px dashed #cbd5e1;padding-top:10px;margin-top:4px;display:flex;flex-direction:column;gap:8px;">
                                        <div style="display:flex;justify-content:space-between;align-items:center;flex-wrap:wrap;gap:6px;">
                                            <strong style="font-size:12px;color:#0c4a6e;letter-spacing:.3px;">SUBIR CERTIFICADO FIRMADO (PDF)</strong>
                                            <asp:Label ID="lblEstadoCertFirmado" runat="server" CssClass="ref-badge ref-badge-warn" Text="PENDIENTE_RECEPCION" />
                                        </div>
                                        <span style="font-size:11.5px;color:#475569;">Adjunte el certificado en PDF (con firma electrónica o escaneado con firma manuscrita). El Word original no se sobrescribe.</span>
                                        <div style="display:flex;gap:8px;flex-wrap:wrap;align-items:center;">
                                            <asp:FileUpload ID="fuCertFirmado" runat="server" accept=".pdf,application/pdf" CssClass="ref-input" style="flex:1;min-width:170px;" />
                                            <asp:Button ID="btnValidarRecibirCertFirmado" runat="server" Text="Validar firma y recibir documento" CssClass="ref-btn ref-btn-pri" CausesValidation="false" OnClick="btnValidarRecibirCertFirmado_Click" />
                                        </div>
                                        <asp:Literal ID="litDetalleCertFirmado" runat="server" />
                                        <asp:Panel ID="pnlRevisionCertFirmado" runat="server" Visible="false" style="display:flex;gap:8px;flex-wrap:wrap;align-items:center;background:#f8fafc;border:1px solid #e2e8f0;border-radius:8px;padding:8px;">
                                            <asp:HyperLink ID="hlDescargarCertFirmado" runat="server" Target="_blank" Visible="false" CssClass="ref-btn" Text="Descargar PDF recibido" />
                                            <asp:TextBox ID="txtObsCertFirmado" runat="server" CssClass="ref-input" placeholder="Observación de revisión manual (obligatoria si observa)" style="flex:1;min-width:160px;" />
                                            <asp:Button ID="btnValidarManualCertFirmado" runat="server" Text="Validar manualmente" CssClass="ref-btn" CausesValidation="false" OnClick="btnValidarManualCertFirmado_Click" />
                                        </asp:Panel>
                                    </div>
                                </div>
                            </div>
                        </div>
                    </div>

                    <details class="h4-details" open="open">
                        <summary><span>Cargar documento legal o administrativo</span><span class="h4-sum-hint">Nombramiento, poder, certificación bancaria · PDF, Word o imagen · máx. 15 MB</span></summary>
                        <div class="h4-card-body">
                            <div class="h4-subgrid">
                                <div class="h4-subblock h4-col-5">
                                    <div class="h4-subblock-title">A. Información del documento</div>
                                    <div class="ref-field">
                                        <label>Tipo de documento</label>
                                        <asp:DropDownList ID="ddlTipoDocContable" runat="server" CssClass="ref-input" />
                                    </div>
                                    <div class="h4-inline-2">
                                        <div class="ref-field">
                                            <label>Ejercicio fiscal</label>
                                            <asp:DropDownList ID="ddlAnioDocContable" runat="server" CssClass="ref-input" />
                                        </div>
                                        <div class="ref-field" id="divMontoDocContable" style="display:none;">
                                            <label>Monto sustentado (opcional)</label>
                                            <asp:TextBox ID="txtMontoDocContable" runat="server" CssClass="ref-input" placeholder="Ej. 13937.75" />
                                        </div>
                                    </div>
                                </div>

                                <div class="h4-subblock h4-col-4">
                                    <div class="h4-subblock-title">B. Archivo</div>
                                    <div class="ref-field">
                                        <label>Selector de archivo</label>
                                        <asp:FileUpload ID="fuDocContable" runat="server" CssClass="ref-input" />
                                    </div>
                                    <div class="h4-file-name" id="h4ArchivoSeleccionado">Ningún archivo seleccionado</div>
                                    <div class="h4-file-meta">
                                        Formatos permitidos: <strong>PDF, Excel (.xlsx, .xlsm, .xls), Word (.docx) e imagen (.png, .jpg)</strong>.<br />
                                        Tamaño máximo permitido: <strong>15 MB</strong>.
                                    </div>
                                </div>

                                <div class="h4-subblock h4-col-3">
                                    <div class="h4-subblock-title">C. Observaciones</div>
                                    <div class="ref-field" style="flex:1;">
                                        <label>Observación de carga</label>
                                        <asp:TextBox ID="txtObsDocContable" runat="server" CssClass="ref-input" MaxLength="500" placeholder="Detalle o referencia del respaldo..." />
                                    </div>
                                    <div class="h4-actions-end" style="justify-content:flex-end;">
                                        <asp:Button ID="btnSubirDocContable" runat="server" Text="Cargar documento" CssClass="ref-btn ref-btn-pri h4-btn-upload" CausesValidation="false" OnClick="btnSubirDocContable_Click" />
                                    </div>
                                </div>
                            </div>
                        </div>
                    </details>

                    <details class="h4-details">
                        <summary><span>Revisión y validación documental</span><span class="h4-sum-hint">Cambiar estado, validar, observar o justificar NO APLICA</span></summary>
                        <div class="h4-card-body">
                            <div class="h4-legend" style="margin-bottom:10px;">
                                <span class="ref-badge ref-badge-warn">PENDIENTE</span>
                                <span class="ref-badge h4-badge-load">CARGADO</span>
                                <span class="ref-badge h4-badge-rev">EN REVISIÓN</span>
                                <span class="ref-badge ref-badge-ok">VALIDADO</span>
                                <span class="ref-badge ref-badge-err">OBSERVADO</span>
                                <span class="ref-badge h4-badge-na">NO APLICA</span>
                            </div>
                            <div class="h4-subgrid" style="align-items:end;">
                                <div class="ref-field h4-col-4">
                                    <label>Documento a revisar</label>
                                    <asp:DropDownList ID="ddlRevTipoDoc" runat="server" CssClass="ref-input" />
                                </div>
                                <div class="ref-field h4-col-2">
                                    <label>Ejercicio fiscal</label>
                                    <asp:DropDownList ID="ddlRevAnioDoc" runat="server" CssClass="ref-input" />
                                </div>
                                <div class="ref-field h4-col-2">
                                    <label>Estado de revisión</label>
                                    <asp:DropDownList ID="ddlRevEstado" runat="server" CssClass="ref-input">
                                        <asp:ListItem Value="EN_REVISION" Text="EN REVISIÓN" />
                                        <asp:ListItem Value="VALIDADO" Text="VALIDADO" />
                                        <asp:ListItem Value="OBSERVADO" Text="OBSERVADO" />
                                        <asp:ListItem Value="NO_APLICA" Text="NO APLICA (con justificación)" />
                                        <asp:ListItem Value="PENDIENTE" Text="PENDIENTE" />
                                    </asp:DropDownList>
                                </div>
                                <div class="ref-field h4-col-2" id="divRevMontoDoc" style="display:none;">
                                    <label>Monto sustentado (USD)</label>
                                    <asp:TextBox ID="txtRevMonto" runat="server" CssClass="ref-input" placeholder="0.00" />
                                </div>
                                <div class="ref-field h4-col-12">
                                    <label>Observación o justificación de NO APLICA</label>
                                    <div style="display:flex;gap:10px;flex-wrap:wrap;align-items:center;">
                                        <asp:TextBox ID="txtRevJustificacion" runat="server" CssClass="ref-input" MaxLength="500" style="flex:1;min-width:240px;" placeholder="Obligatorio si selecciona NO APLICA; recomendado para OBSERVADO." />
                                        <asp:Button ID="btnActualizarEstadoDoc" runat="server" Text="Guardar revisión" CssClass="ref-btn ref-btn-ok h4-btn-review" CausesValidation="false" OnClick="btnActualizarEstadoDoc_Click" />
                                    </div>
                                </div>
                            </div>
                        </div>
                    </details>

                    <div class="h4-table-wrap"><asp:Literal ID="litTablaDocsContables" runat="server" /></div>
                </asp:Panel>

                <!-- APARTADO 2.1: RETENCIONES POR EJERCICIO -->
                <asp:Panel ID="pnlHoja21" runat="server" Visible="false">
                    <div class="h4-head">
                        <div class="h4-head-text">
                            <h3 class="ref-title">2.1 Retenciones de Impuesto a la Renta</h3>
                            <p class="ref-desc" style="margin-bottom:0;">Descarga todas las retenciones cargadas en un Excel con una hoja por ejercicio fiscal.</p>
                            <asp:UpdatePanel ID="upEstadoConsultaRetenciones" runat="server" UpdateMode="Conditional">
                                <ContentTemplate>
                                    <p class="ref-desc" role="status"><asp:Literal ID="litEstadoConsultaRetenciones" runat="server" Mode="Encode" /></p>
                                    <asp:Timer ID="tmrConsultaRetenciones" runat="server" Enabled="false" Interval="5000" OnTick="tmrConsultaRetenciones_Tick" />
                                </ContentTemplate>
                            </asp:UpdatePanel>
                        </div>
                        <div style="display:flex;gap:8px;align-items:center;flex-wrap:wrap;">
                            <asp:Button ID="btnConsultarRetencionesSri" runat="server" Text="Consultar retenciones del SRI"
                                CssClass="ref-btn" CausesValidation="false" OnClick="btnConsultarRetencionesSri_Click" />
                            <asp:Button ID="btnLimpiarRetenciones21" runat="server" Text="Limpiar retenciones"
                                CssClass="ref-btn ref-btn-danger" CausesValidation="false"
                                OnClientClick="return confirmarLimpiezaRetencionesRef(this);"
                                OnClick="btnLimpiarRetenciones21_Click" />
                            <asp:HyperLink ID="hlGenerarExcelRet21" runat="server" Text="Generar Excel" Target="_blank"
                                CssClass="ref-btn ref-btn-pri" />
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
                                        <asp:FileUpload ID="fuRetXmlZip21" runat="server" AllowMultiple="true" accept=".xml,.zip" CssClass="ref-input" style="flex:1;min-width:170px;" />
                                        <asp:Button ID="btnImportarRetXmlZip21" runat="server" Text="Importar XML / ZIP" CssClass="ref-btn ref-btn-pri" CausesValidation="false" OnClick="btnImportarRetXmlZip21_Click" />
                                    </div>
                                </div>
                                <div style="border:1px solid #e2e8f0;border-radius:8px;padding:10px 12px;background:#f8fafc;">
                                    <div style="font-size:11px;font-weight:700;color:#0c4a6e;margin-bottom:6px;text-transform:uppercase;">Listado (Excel / CSV / TXT)</div>
                                    <div style="display:flex;gap:8px;align-items:center;flex-wrap:wrap;">
                                        <asp:FileUpload ID="fuRetListado21" runat="server" accept=".xlsx,.xls,.csv,.txt" CssClass="ref-input" style="flex:1;min-width:170px;" />
                                        <asp:Button ID="btnImportarRetListado21" runat="server" Text="Importar listado" CssClass="ref-btn" CausesValidation="false" OnClick="btnImportarRetListado21_Click" />
                                    </div>
                                </div>
                            </div>
                            <asp:Literal ID="litResumenImportacionRet21" runat="server" />
                        </div>
                    </div>

                    <asp:Repeater ID="rptRetencionesTab21" runat="server" OnItemCommand="rptRetencionesTab21_ItemCommand">
                        <ItemTemplate>
                            <div class="h4-card" style="border-top:3px solid #0c4a6e;margin-bottom:16px;">
                                <div class="h4-card-head" style="display:flex;justify-content:space-between;align-items:center;flex-wrap:wrap;gap:8px;">
                                    <div>
                                        <h4 class="h4-card-title">EJERCICIO FISCAL <%# Eval("AnioFiscal") %> — <%#: Eval("RazonSocial") %> (RUC <%#: Eval("Ruc") %>)</h4>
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
                                    <div class="h4-table-wrap" style="margin-bottom:10px;">
                                        <%# Eval("TablaComprobantesHtml") %>
                                    </div>
                                    <div style="display:flex;justify-content:space-between;align-items:center;flex-wrap:wrap;gap:10px;padding:10px 12px;background:#f8fafc;border:1px solid #e2e8f0;border-radius:8px;margin-bottom:10px;">
                                        <div style="font-size:12px;color:#1e293b;">
                                            <%# Eval("ConfirmacionInfoHtml") %>
                                        </div>
                                        <asp:Button ID="btnConfirmarRet21" runat="server" Text="CONFIRMAR RETENCIONES DEL EJERCICIO" CommandName="CONFIRMAR" CommandArgument='<%# Eval("AnioFiscal") %>' Enabled='<%# (bool)Eval("PuedeConfirmar") %>' CssClass="ref-btn ref-btn-ok" CausesValidation="false" />
                                    </div>
                                    <div style="display:flex;justify-content:space-between;align-items:center;flex-wrap:wrap;gap:10px;padding:10px 12px;background:#ffffff;border:1px solid #cbd5e1;border-radius:8px;">
                                        <div style="display:flex;gap:8px;flex-wrap:wrap;align-items:center;">
                                            <asp:HyperLink ID="hlDescargarExcelRet21" runat="server" Target="_blank" Visible='<%# (bool)Eval("TieneArchivo") %>' NavigateUrl='<%# Eval("UrlDescarga") %>' CssClass="ref-btn" Text='<%# "Descargar Excel (" + Server.HtmlEncode(Convert.ToString(Eval("NombreArchivo"))) + ")" %>' />
                                        </div>
                                        <div style="display:flex;gap:8px;flex-wrap:wrap;align-items:center;">
                                            <asp:FileUpload ID="fuRetEditado21" runat="server" CssClass="ref-input" style="max-width:260px;" />
                                            <asp:Button ID="btnSubirRetEdit21" runat="server" Text="Cargar versión editada" CommandName="SUBIR_EDITADO" CommandArgument='<%# Eval("AnioFiscal") %>' CssClass="ref-btn" CausesValidation="false" />
                                        </div>
                                    </div>
                                </div>
                            </div>
                        </ItemTemplate>
                    </asp:Repeater>
                </asp:Panel>

                <!-- HOJA 5: TABLAS DE CONCILIACIÓN Y ANÁLISIS TRIBUTARIO -->
                <asp:Panel ID="pnlHoja5" runat="server" Visible="false">
                    <asp:Literal ID="litCalculosOrganizadosTab3" runat="server" />
                    <div class="ref-sec-head"><span>Matriz de conciliación documental y tributaria por ejercicio</span></div>
                    <div class="h4-table-wrap" style="margin-bottom:14px;"><asp:Literal ID="litMatrizConciliacionDocs" runat="server" /></div>
                    <div class="ref-sec-head"><span>Detalle contable y comprobantes extraídos</span></div>
                    <div class="ref-table-wrap" style="margin-bottom:14px;"><asp:Literal ID="litRegistrosContables" runat="server" /></div>
                </asp:Panel>

                <!-- HOJA 6: TABLAS COMPARATIVAS -->
                <asp:Panel ID="pnlHoja6" runat="server" Visible="false">
                    <div class="ref-sec-head"><span>Comparativo: Declarado vs Contable vs Sustentado</span></div>
                    <div class="ref-table-wrap"><asp:Literal ID="litTablaHoja6" runat="server" /></div>
                </asp:Panel>

                <!-- HOJA 8: DECLARACIÓN RECALCULADA Y DOCUMENTOS RELACIONADOS -->
                <asp:Panel ID="pnlHoja8" runat="server" Visible="false">
                    <div class="ref-sec-head"><span>Declaración recalculada y ajustes del analista</span></div>
                    <p class="ref-desc">Los valores originales extraídos del SRI permanecen inmutables. Registre ajustes justificados cuando corresponda.</p>
                    <div class="ref-table-wrap"><asp:Literal ID="litTablaHoja8" runat="server" /></div>
                    <div style="text-align:right;margin-bottom:14px;">
                        <asp:Button ID="btnGuardarAjustesHoja8" runat="server" Text="Guardar análisis y ajustes" CssClass="ref-btn ref-btn-pri" CausesValidation="false" OnClick="btnGuardarAjustesHoja8_Click" />
                    </div>

                    <div class="h4-card" style="border-top:3px solid #0c4a6e;margin-bottom:14px;">
                        <div class="h4-card-head">
                            <h4 class="h4-card-title">DOCUMENTOS RECIBIDOS Y RESULTADOS DE LECTURA DEL ANÁLISIS</h4>
                            <span class="h4-card-sub">Documentos contables/tributarios del expediente organizados por ejercicio fiscal (única fuente compartida con Documentación y Validación).</span>
                        </div>
                        <div class="h4-card-body">
                            <div class="h4-table-wrap"><asp:Literal ID="litFuentesDocumentalesTab3" runat="server" /></div>
                        </div>
                    </div>
                </asp:Panel>

                <!-- HOJA 7: RESUMEN CONSOLIDADO Y CÁLCULO DEL VALOR RECUPERABLE -->
                <asp:Panel ID="pnlHoja7" runat="server" Visible="false">
                    <div class="ref-sec-head"><span>Resumen consolidado por ejercicio fiscal</span></div>
                    <div class="ref-table-wrap" style="margin-bottom:14px;"><asp:Literal ID="litTablaHoja5" runat="server" /></div>
                    <div class="ref-sec-head"><span>Cálculo del valor recuperable sustentado</span></div>
                    <div class="ref-table-wrap"><asp:Literal ID="litTablaHoja7" runat="server" /></div>
                </asp:Panel>

                <!-- APARTADO 4: RESULTADO Y CIERRE -->
                <asp:Panel ID="pnlHoja9" runat="server" Visible="false">
                    <h3 class="ref-title">Preparación Documental Definitiva y Cierre SRI</h3>
                    <p class="ref-desc">Generación de Escrito Inicial, Carta CD con códigos MD5 reales, Listado Excel MD5, control de integridad y paquete final para ingreso ante el SRI.</p>

                    <asp:Literal ID="litResumenEjecutivo" runat="server" />

                    <div class="h4-subgrid" style="margin-bottom:14px;">
                        <div class="h4-subblock h4-col-6">
                            <div class="h4-subblock-title" style="display:flex;justify-content:space-between;align-items:center;">
                                <span>A. Escrito inicial de reclamo de renta</span>
                                <asp:Label ID="lblEstadoEscritoInicial" runat="server" CssClass="ref-badge ref-badge-warn" Text="Pendiente" />
                            </div>
                            <div class="h4-inline-2">
                                <div class="ref-field">
                                    <label>Ejercicio fiscal</label>
                                    <asp:DropDownList ID="ddlAnioEscrito" runat="server" CssClass="ref-input" />
                                </div>
                                <div class="ref-field">
                                    <label>Tipo de reclamo</label>
                                    <asp:DropDownList ID="ddlTipoPagoEscrito" runat="server" CssClass="ref-input">
                                        <asp:ListItem Value="EXCESO" Text="Pago en Exceso (Art. 123 CT)" />
                                        <asp:ListItem Value="INDEBIDO" Text="Pago Indebido (Art. 122 CT)" />
                                    </asp:DropDownList>
                                </div>
                            </div>
                            <div class="h4-inline-2">
                                <div class="ref-field">
                                    <label>Cédula Rep. Legal</label>
                                    <asp:TextBox ID="txtCedulaRepEscrito" runat="server" CssClass="ref-input" MaxLength="20" placeholder="Ej. 0200061766" />
                                </div>
                                <div class="ref-field">
                                    <label>Correo de notificación</label>
                                    <asp:TextBox ID="txtCorreoEscrito" runat="server" CssClass="ref-input" MaxLength="150" placeholder="correo@empresa.com" />
                                </div>
                            </div>
                            <div class="ref-field">
                                <label>Domicilio de notificación</label>
                                <asp:TextBox ID="txtDomicilioNotifEscrito" runat="server" CssClass="ref-input" MaxLength="300" />
                            </div>
                            <div style="display:flex;gap:8px;flex-wrap:wrap;align-items:center;">
                                <asp:Button ID="btnGenerarEscritoInicial" runat="server" Text="Generar Escrito Inicial" CssClass="ref-btn ref-btn-pri" CausesValidation="false" OnClick="btnGenerarEscritoInicial_Click" />
                                <asp:HyperLink ID="hlDescargarEscritoInicial" runat="server" Target="_blank" Visible="false" CssClass="ref-btn" Text="Descargar Word (.docx)" />
                            </div>
                            <div style="display:flex;gap:8px;flex-wrap:wrap;align-items:center;border-top:1px dashed #cbd5e1;padding-top:8px;margin-top:4px;">
                                <asp:FileUpload ID="fuEscritoFirmado" runat="server" accept=".pdf,.docx" CssClass="ref-input" style="flex:1;min-width:160px;" />
                                <asp:Button ID="btnSubirEscritoFirmado" runat="server" Text="Subir escrito firmado" CssClass="ref-btn" CausesValidation="false" OnClick="btnSubirEscritoFirmado_Click" />
                            </div>
                        </div>

                        <div class="h4-subblock h4-col-6">
                            <div class="h4-subblock-title" style="display:flex;justify-content:space-between;align-items:center;">
                                <span>B. Carta CD — Certificación de documentación digital</span>
                                <asp:Label ID="lblEstadoCartaCd" runat="server" CssClass="ref-badge ref-badge-warn" Text="Pendiente" />
                            </div>
                            <div class="h4-inline-2">
                                <div class="ref-field">
                                    <label>Canal de presentación SRI</label>
                                    <asp:DropDownList ID="ddlCanalPresentacionCd" runat="server" CssClass="ref-input">
                                        <asp:ListItem Value="VENTANILLA" Text="Presentación por ventanilla (CD)" />
                                        <asp:ListItem Value="CANAL_ELECTRONICO" Text="Canales electrónicos SRI" />
                                    </asp:DropDownList>
                                </div>
                                <div class="ref-field">
                                    <label>N.º Requerimiento SRI (si aplica)</label>
                                    <asp:TextBox ID="txtNumReqSriCd" runat="server" CssClass="ref-input" MaxLength="80" placeholder="Opcional / N/A" />
                                </div>
                            </div>
                            <div style="display:grid;grid-template-columns:repeat(3,minmax(0,1fr));gap:8px;">
                                <div class="ref-field">
                                    <label>Marca medio</label>
                                    <asp:TextBox ID="txtMarcaMedioCd" runat="server" CssClass="ref-input" Text="VERBATIM" />
                                </div>
                                <div class="ref-field">
                                    <label>Tipo medio</label>
                                    <asp:TextBox ID="txtTipoMedioCd" runat="server" CssClass="ref-input" Text="CD" />
                                </div>
                                <div class="ref-field">
                                    <label>N.º / Serie</label>
                                    <asp:TextBox ID="txtSerieMedioCd" runat="server" CssClass="ref-input" placeholder="S/N" />
                                </div>
                            </div>
                            <div style="display:flex;gap:8px;flex-wrap:wrap;align-items:center;">
                                <asp:Button ID="btnGenerarCartaCd" runat="server" Text="Generar Carta CD" CssClass="ref-btn ref-btn-pri" CausesValidation="false" OnClick="btnGenerarCartaCd_Click" />
                                <asp:HyperLink ID="hlDescargarCartaCd" runat="server" Target="_blank" Visible="false" CssClass="ref-btn" Text="Descargar Carta CD (.docx)" />
                            </div>

                            <div class="h4-subblock-title" style="display:flex;justify-content:space-between;align-items:center;border-top:1px dashed #cbd5e1;padding-top:10px;margin-top:6px;">
                                <span>C. Listado de documentos y códigos MD5 (Excel)</span>
                                <asp:Label ID="lblEstadoListadoMd5" runat="server" CssClass="ref-badge ref-badge-warn" Text="Pendiente" />
                            </div>
                            <div style="display:flex;gap:8px;flex-wrap:wrap;align-items:center;">
                                <asp:Button ID="btnGenerarListadoMd5" runat="server" Text="Generar Listado MD5" CssClass="ref-btn ref-btn-pri" CausesValidation="false" OnClick="btnGenerarListadoMd5_Click" />
                                <asp:HyperLink ID="hlDescargarListadoMd5" runat="server" Target="_blank" Visible="false" CssClass="ref-btn" Text="Descargar Excel MD5 (.xlsx)" />
                            </div>
                        </div>
                    </div>

                    <div class="h4-card" style="border-top:3px solid #0c4a6e;margin-bottom:14px;">
                        <div class="h4-card-head">
                            <h4 class="h4-card-title">D. Control de integridad del expediente</h4>
                            <span class="h4-card-sub">Verificación streaming MD5 sobre archivos originales almacenados.</span>
                        </div>
                        <div class="h4-card-body">
                            <asp:Literal ID="litKpisIntegridadTab4" runat="server" />
                            <div class="h4-table-wrap"><asp:Literal ID="litTablaIntegridadTab4" runat="server" /></div>
                        </div>
                    </div>

                    <div class="h4-card" style="border-top:3px solid #059669;margin-bottom:14px;">
                        <div class="h4-card-head">
                            <h4 class="h4-card-title">E. Preparación del paquete final para el SRI</h4>
                            <span class="h4-card-sub">Empaquetado ZIP con nombres normalizados, Carta CD, Excel MD5 y manifiesto externo.</span>
                        </div>
                        <div class="h4-card-body" style="display:flex;justify-content:space-between;align-items:center;flex-wrap:wrap;gap:10px;">
                            <asp:Literal ID="litEstadoPaqueteFinal" runat="server" />
                            <asp:Button ID="btnPrepararPaqueteSri" runat="server" Text="Preparar y descargar paquete ZIP SRI" CssClass="ref-btn ref-btn-ok" CausesValidation="false" OnClick="btnPrepararPaqueteSri_Click" />
                        </div>
                    </div>

                    <div class="ref-toolbar" style="flex-direction:column;align-items:stretch;">
                        <div style="display:flex;gap:12px;flex-wrap:wrap;">
                            <div class="ref-field" style="min-width:220px;">
                                <label>Valor recuperable definitivo (USD)</label>
                                <asp:TextBox ID="txtValorFinalCierre" runat="server" CssClass="ref-input" />
                            </div>
                            <div class="ref-field" style="flex:1;min-width:260px;">
                                <label>Observaciones de cierre / devolución</label>
                                <asp:TextBox ID="txtObsCierre" runat="server" CssClass="ref-input" MaxLength="900" />
                            </div>
                        </div>
                        <div style="display:flex;justify-content:space-between;flex-wrap:wrap;gap:10px;margin-top:6px;">
                            <asp:Button ID="btnDevolverComercial" runat="server" Text="Devolver a Comercial por falta de documentos" CssClass="ref-btn ref-btn-warn" CausesValidation="false" OnClick="btnDevolverComercial_Click" />
                            <asp:Button ID="btnCerrarYAvanzar" runat="server" Text="Validar, Cerrar Análisis y Continuar a Trámite SRI" CssClass="ref-btn ref-btn-ok" CausesValidation="false" OnClick="btnCerrarYAvanzar_Click" />
                        </div>
                    </div>
                </asp:Panel>

                <div id="modalDetalleDocAnalisis" style="display:none;position:fixed;inset:0;background:rgba(15,23,42,.55);z-index:10050;align-items:center;justify-content:center;padding:16px;">
                    <div style="background:#ffffff;border-radius:12px;max-width:760px;width:100%;max-height:85vh;display:flex;flex-direction:column;box-shadow:0 20px 50px rgba(0,0,0,.25);border:1px solid #cbd5e1;">
                        <div style="padding:12px 16px;border-bottom:1px solid #e2e8f0;display:flex;justify-content:space-between;align-items:center;background:#f8fafc;border-radius:12px 12px 0 0;">
                            <strong id="mdlDocTitulo" style="color:#0c4a6e;font-size:14px;">Detalle de lectura y validación</strong>
                            <button type="button" onclick="document.getElementById('modalDetalleDocAnalisis').style.display='none';" style="border:1px solid #cbd5e1;background:#fff;border-radius:6px;padding:4px 10px;cursor:pointer;font-weight:700;">Cerrar</button>
                        </div>
                        <div id="mdlDocBody" style="padding:14px 16px;overflow-y:auto;font-size:12.5px;line-height:1.5;color:#1e293b;"></div>
                    </div>
                </div>
                <script type="text/javascript">
                    function escHtmlDoc(v) {
                        return String(v == null ? '' : v).replace(/&/g, '&amp;').replace(/</g, '&lt;').replace(/>/g, '&gt;').replace(/"/g, '&quot;');
                    }
                    function abrirDetalleDocRenta(btn) {
                        var raw = btn.getAttribute('data-det');
                        if (!raw) return;
                        try {
                            var d = JSON.parse(raw);
                            document.getElementById('mdlDocTitulo').textContent = d.titulo || 'Detalle documental';
                            var h = '';
                            // A. IDENTIFICACION DEL DOCUMENTO
                            h += '<div style="margin-bottom:10px;background:#f8fafc;border:1px solid #e2e8f0;border-radius:8px;padding:10px 12px;">';
                            h += '<div style="font-size:11.5px;font-weight:700;color:#0c4a6e;margin-bottom:6px;text-transform:uppercase;">A. Identificación del documento</div>';
                            h += '<div style="display:grid;grid-template-columns:repeat(2,minmax(0,1fr));gap:6px 12px;">';
                            h += '<div><strong>Nombre del archivo:</strong> ' + escHtmlDoc(d.archivo || '—') + (d.version ? ' (v' + escHtmlDoc(d.version) + ')' : '') + '</div>';
                            h += '<div><strong>Tipo documental esperado:</strong> ' + escHtmlDoc(d.tipoNombre || '—') + '</div>';
                            h += '<div><strong>Ejercicio fiscal:</strong> ' + escHtmlDoc(d.ejercicioTexto || 'General') + '</div>';
                            h += '<div><strong>Fecha de carga:</strong> ' + escHtmlDoc(d.fechaCarga || '—') + '</div>';
                            h += '<div><strong>Responsable de carga:</strong> ' + escHtmlDoc(d.responsableCarga || '—') + '</div>';
                            h += '</div></div>';

                            // B. RESULTADO DE LECTURA
                            h += '<div style="margin-bottom:10px;background:#ffffff;border:1px solid #e2e8f0;border-radius:8px;padding:10px 12px;">';
                            h += '<div style="font-size:11.5px;font-weight:700;color:#0c4a6e;margin-bottom:6px;text-transform:uppercase;">B. Resultado de lectura</div>';
                            h += '<div style="margin-bottom:6px;"><strong>Estado de lectura:</strong> <span class="ref-badge h4-badge-load">' + escHtmlDoc(d.lecturaHumana || 'Sin lectura automática') + '</span></div>';
                            if (d.sinDatosMsg) {
                                h += '<div style="padding:7px 9px;background:#f8fafc;border:1px solid #e2e8f0;border-radius:6px;color:#475569;font-size:12px;">' + escHtmlDoc(d.sinDatosMsg) + '</div>';
                            } else {
                                h += '<div style="display:grid;grid-template-columns:repeat(2,minmax(0,1fr));gap:6px 12px;">';
                                if (d.razon) h += '<div><strong>Razón social identificada:</strong> ' + escHtmlDoc(d.razon) + '</div>';
                                if (d.ruc) h += '<div><strong>RUC identificado:</strong> ' + escHtmlDoc(d.ruc) + '</div>';
                                if (d.cuenta) h += '<div><strong>Número / cuenta identificada:</strong> ' + escHtmlDoc(d.cuenta) + '</div>';
                                if (d.ejercicioDet) h += '<div><strong>Ejercicio fiscal identificado:</strong> ' + escHtmlDoc(d.ejercicioDet) + '</div>';
                                if (d.reqMonto && d.monto) h += '<div><strong>Importe sustentado:</strong> ' + escHtmlDoc(d.monto) + '</div>';
                                h += '</div>';
                                if (d.balances) h += '<div style="margin-top:6px;"><strong>Importes identificados:</strong> ' + escHtmlDoc(d.balances) + '</div>';
                            }
                            h += '</div>';

                            // C. VALIDACION DOCUMENTAL
                            h += '<div style="margin-bottom:10px;background:#ffffff;border:1px solid #e2e8f0;border-radius:8px;padding:10px 12px;">';
                            h += '<div style="font-size:11.5px;font-weight:700;color:#0c4a6e;margin-bottom:6px;text-transform:uppercase;">C. Validación documental</div>';
                            h += '<div style="display:grid;grid-template-columns:repeat(2,minmax(0,1fr));gap:6px 12px;">';
                            h += '<div><strong>Integridad del archivo:</strong> ' + escHtmlDoc(d.integridad || '—') + '</div>';
                            h += '<div><strong>Correspondencia con el cliente:</strong> ' + escHtmlDoc(d.corrCliente || '—') + '</div>';
                            h += '<div><strong>Correspondencia con tipo documental:</strong> ' + escHtmlDoc(d.corrTipo || '—') + '</div>';
                            h += '<div><strong>Correspondencia del ejercicio fiscal:</strong> ' + escHtmlDoc(d.corrEjercicio || '—') + '</div>';
                            h += '<div style="grid-column:1 / -1;"><strong>Resultado de validación del analista:</strong> <span class="ref-badge ' + (d.resultadoAnalista === 'VALIDADO' || d.resultadoAnalista === 'FIRMA_ELECTRONICA_VALIDA' || d.resultadoAnalista === 'VALIDADO_MANUALMENTE' ? 'ref-badge-ok' : (d.resultadoAnalista === 'OBSERVADO' ? 'ref-badge-err' : 'h4-badge-rev')) + '">' + escHtmlDoc(d.resultadoAnalista || 'PENDIENTE') + '</span></div>';
                            h += '</div></div>';

                            // D. OBSERVACIONES Y ACCIONES
                            h += '<div style="background:#f8fafc;border:1px solid #e2e8f0;border-radius:8px;padding:10px 12px;">';
                            h += '<div style="font-size:11.5px;font-weight:700;color:#0c4a6e;margin-bottom:6px;text-transform:uppercase;">D. Observaciones y acciones</div>';
                            if (d.alertas && d.alertas.length) {
                                h += '<div style="margin-bottom:8px;background:#fffbeb;border:1px solid #fde68a;border-radius:6px;padding:8px;"><strong style="color:#92400e;">Alertas encontradas:</strong><ul style="margin:4px 0 0 18px;color:#92400e;">' + d.alertas.map(function (x) { return '<li>' + escHtmlDoc(x) + '</li>'; }).join('') + '</ul></div>';
                            }
                            if (d.errores) {
                                h += '<div style="margin-bottom:8px;background:#fef2f2;border:1px solid #fecaca;border-radius:6px;padding:8px;color:#991b1b;"><strong>Error técnico de lectura:</strong> ' + escHtmlDoc(d.errores) + '</div>';
                            }
                            h += '<div style="margin-bottom:4px;"><strong>Observaciones del analista:</strong> ' + escHtmlDoc(d.obs || 'Sin observaciones registradas.') + '</div>';
                            h += '<div style="margin-bottom:8px;"><strong>Qué debe corregirse:</strong> ' + escHtmlDoc(d.queCorregir || 'Sin correcciones pendientes.') + '</div>';
                            h += '<div style="display:flex;gap:8px;flex-wrap:wrap;margin-top:8px;">';
                            if (d.urlDescarga) h += '<a class="ref-btn" target="_blank" href="' + escHtmlDoc(d.urlDescarga) + '">Descargar archivo</a>';
                            if (d.puedeRevisar) {
                                h += '<button type="button" class="ref-btn ref-btn-pri" onclick="irARevisionDocRenta(\'' + escHtmlDoc(d.codigoTipo || '') + '\',\'' + escHtmlDoc(d.anioFiscal != null ? d.anioFiscal : 0) + '\')">Revisar / cambiar estado</button>';
                            }
                            h += '</div></div>';

                            document.getElementById('mdlDocBody').innerHTML = h;
                            document.getElementById('modalDetalleDocAnalisis').style.display = 'flex';
                        } catch (e) { }
                    }
                    function irARevisionDocRenta(codigo, anio) {
                        document.getElementById('modalDetalleDocAnalisis').style.display = 'none';
                        var ddlT = document.getElementById('<%= ddlRevTipoDoc.ClientID %>');
                        var ddlA = document.getElementById('<%= ddlRevAnioDoc.ClientID %>');
                        if (ddlT && codigo) {
                            ddlT.value = codigo;
                            ddlT.dispatchEvent(new Event('change'));
                        }
                        if (ddlA && anio !== '') ddlA.value = anio;
                        var detRev = ddlT ? ddlT.closest('details') : null;
                        if (detRev) {
                            detRev.setAttribute('open', 'open');
                            detRev.scrollIntoView({ behavior: 'smooth', block: 'center' });
                        }
                    }
                </script>
            </div>
        </asp:Panel>
    </div>
    <script type="text/javascript">
        (function () {
            var fu = document.getElementById('<%= fuDocContable.ClientID %>');
            var lbl = document.getElementById('h4ArchivoSeleccionado');
            if (fu && lbl) {
                fu.addEventListener('change', function () {
                    lbl.textContent = (fu.files && fu.files.length > 0)
                        ? 'Archivo seleccionado: ' + fu.files[0].name
                        : 'Ningún archivo seleccionado';
                });
            }
            var tiposConMonto = {
                'MAYOR_RETENCIONES_IR': true,
                'MAYOR_CREDITO_ANT': true,
                'ESTADO_SITUACION': true,
                'ESTADO_RESULTADOS': true,
                'ASIENTO_COMPENSACION': true,
                'COMPROBANTES_RETENCION': true,
                'MAYOR_ISD': true,
                'COMPROBANTES_ISD': true,
                'SOPORTES_CREDITO_ARRASTRE': true
            };
            function vincularVisibilidadMonto(ddlId, wrapId) {
                var ddl = document.getElementById(ddlId);
                var wrap = document.getElementById(wrapId);
                if (!ddl || !wrap) return;
                function sync() {
                    var val = (ddl.value || '').toUpperCase();
                    wrap.style.display = tiposConMonto[val] ? '' : 'none';
                }
                ddl.addEventListener('change', sync);
                sync();
            }
            vincularVisibilidadMonto('<%= ddlTipoDocContable.ClientID %>', 'divMontoDocContable');
            vincularVisibilidadMonto('<%= ddlRevTipoDoc.ClientID %>', 'divRevMontoDoc');
            vincularVisibilidadMonto('<%= ddlTipoDocTab3.ClientID %>', 'divMontoDocTab3');

            // Paginacion ligera cliente para tablas extensas de retenciones 2.1 (manteniendo total general visible)
            document.querySelectorAll('table.tbl-ret-21').forEach(function (tbl) {
                var tbody = tbl.querySelector('tbody');
                if (!tbody) return;
                var rows = Array.prototype.slice.call(tbody.querySelectorAll('tr.ret-data-row'));
                var pageSize = 25;
                if (rows.length <= pageSize) return;
                var page = 1;
                var totalPages = Math.ceil(rows.length / pageSize);
                var pager = document.createElement('div');
                pager.style.cssText = 'display:flex;justify-content:space-between;align-items:center;padding:6px 4px;font-size:11.5px;color:#475569;';
                var info = document.createElement('span');
                var btns = document.createElement('div');
                btns.style.cssText = 'display:flex;gap:6px;';
                var prev = document.createElement('button');
                prev.type = 'button'; prev.className = 'ref-btn'; prev.textContent = 'Anterior';
                var next = document.createElement('button');
                next.type = 'button'; next.className = 'ref-btn'; next.textContent = 'Siguiente';
                btns.appendChild(prev); btns.appendChild(next);
                pager.appendChild(info); pager.appendChild(btns);
                tbl.parentNode.appendChild(pager);
                function renderPage() {
                    var start = (page - 1) * pageSize;
                    var end = start + pageSize;
                    rows.forEach(function (r, idx) { r.style.display = (idx >= start && idx < end) ? '' : 'none'; });
                    info.textContent = 'Mostrando ' + (start + 1) + '–' + Math.min(end, rows.length) + ' de ' + rows.length + ' líneas (Página ' + page + '/' + totalPages + ')';
                    prev.disabled = page <= 1;
                    next.disabled = page >= totalPages;
                }
                prev.addEventListener('click', function () { if (page > 1) { page--; renderPage(); } });
                next.addEventListener('click', function () { if (page < totalPages) { page++; renderPage(); } });
                renderPage();
            });
        })();
    </script>
    <script type="text/javascript">
        function confirmarLimpiezaRetencionesRef(btn) {
            if (!btn) return true;
            if (btn.getAttribute('data-swal-ok') === '1') return true;
            if (!window.Swal) return true;
            Swal.fire({
                icon: 'warning',
                title: '¿Limpiar retenciones cargadas?',
                text: 'Se eliminarán las retenciones cargadas (SRI XML e importadas) y las confirmaciones de esta orden para volver a cargarlas.',
                showCancelButton: true,
                confirmButtonText: 'Sí, limpiar',
                cancelButtonText: 'Cancelar',
                confirmButtonColor: '#b91c1c'
            }).then(function (r) {
                if (r.isConfirmed) {
                    btn.setAttribute('data-swal-ok', '1');
                    btn.click();
                }
            });
            return false;
        }
        (function () {
            var btnSri = document.getElementById('<%= btnConsultarRetencionesSri.ClientID %>');
            if (btnSri && !btnSri.getAttribute('data-sri-busy-bound')) {
                btnSri.setAttribute('data-sri-busy-bound', '1');
                btnSri.addEventListener('click', function (ev) {
                    if (btnSri.getAttribute('data-sri-busy') === '1' || btnSri.disabled) {
                        ev.preventDefault();
                        return false;
                    }
                    btnSri.setAttribute('data-sri-busy', '1');
                    setTimeout(function () {
                        btnSri.disabled = true;
                        btnSri.value = 'Consultando SRI…';
                    }, 10);
                });
            }
        })();
    </script>
</asp:Content>
