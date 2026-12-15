<%@ Page Title="Recordatorios de cobranza" Language="C#" MasterPageFile="~/Site1.Master" AutoEventWireup="true" CodeBehind="Recordatorios.aspx.cs" Inherits="AspxMvc.GestionTributaria.Cobranza.Recordatorios" %>

<asp:Content ID="Content1" ContentPlaceHolderID="head" runat="server">
    <link rel="stylesheet" type="text/css" href="<%= ResolveUrl("~/Content/cobranza-operaciones.css?v=20261118c") %>" />
    <style>
        .rec-page {
            --rec-blue: #075ccf;
            --rec-blue-dark: #064eae;
            --rec-navy: #102b58;
            --rec-border: #dce6f2;
            --rec-input-border: #cbd5e1;
            --rec-muted: #64748b;
            --rec-bg: #f5f8fc;
            padding: 16px 20px;
            background: var(--rec-bg);
            color: #1e293b;
            min-height: calc(100vh - 130px);
        }
        .rec-page .cob-page-head { margin-bottom: 14px; }
        .rec-page .cob-simple-card {
            padding: 18px 20px;
            margin-bottom: 16px;
            border: 1px solid var(--rec-border);
            border-radius: 10px;
            background: #fff;
            box-shadow: 0 2px 8px rgba(16, 43, 88, .04);
        }
        .rec-page .cob-card-head {
            margin-bottom: 14px;
            padding-bottom: 11px;
            border-bottom: 1px solid #e6edf6;
        }
        .rec-card-title-row {
            display: flex;
            align-items: center;
            gap: 8px;
        }
        .rec-section-icon {
            display: inline-flex;
            align-items: center;
            justify-content: center;
            width: 26px;
            height: 26px;
            border-radius: 7px;
            background: #eef5ff;
            color: var(--rec-blue);
            flex-shrink: 0;
        }
        .rec-section-icon svg, .rec-section-icon svg * {
            width: 15px;
            height: 15px;
            stroke: currentColor !important;
            fill: none !important;
            stroke-width: 2;
            stroke-linecap: round;
            stroke-linejoin: round;
        }
        .rec-grid-12 {
            display: grid;
            grid-template-columns: repeat(12, minmax(0, 1fr));
            gap: 12px 14px;
            align-items: start;
        }
        .rec-col-3 { grid-column: span 3; }
        .rec-col-4 { grid-column: span 4; }
        .rec-col-6 { grid-column: span 6; }
        .rec-col-8 { grid-column: span 8; }
        .rec-col-12 { grid-column: span 12; }

        .rec-field-label {
            display: block;
            margin-bottom: 5px;
            color: #475569;
            font-size: 11px;
            font-weight: 800;
            letter-spacing: .03em;
            text-transform: uppercase;
        }
        html body .rec-page input.rec-input,
        html body .rec-page select.rec-input,
        html body .rec-page textarea.rec-input {
            width: 100% !important;
            min-height: 38px !important;
            padding: 7px 11px !important;
            border: 1px solid var(--rec-input-border) !important;
            border-radius: 7px !important;
            background: #fff !important;
            background-image: none !important;
            color: #1e293b !important;
            font-size: 13px !important;
            line-height: 1.4 !important;
            box-shadow: none !important;
            box-sizing: border-box !important;
            transition: border-color .15s ease, box-shadow .15s ease;
        }
        html body .rec-page input.rec-input:hover,
        html body .rec-page select.rec-input:hover,
        html body .rec-page textarea.rec-input:hover {
            border-color: #94a3b8 !important;
        }
        html body .rec-page input.rec-input:focus,
        html body .rec-page select.rec-input:focus,
        html body .rec-page textarea.rec-input:focus {
            outline: 0 !important;
            border-color: var(--rec-blue) !important;
            box-shadow: 0 0 0 3px rgba(7, 92, 207, .12) !important;
        }
        html body .rec-page textarea.rec-input {
            min-height: 66px !important;
            resize: vertical;
        }
        .rec-help {
            margin-top: 4px;
            color: var(--rec-muted);
            font-size: 11px;
            line-height: 1.35;
        }
        .rec-vars-hint {
            display: flex;
            flex-wrap: wrap;
            align-items: center;
            gap: 5px;
            margin-top: 6px;
            color: var(--rec-muted);
            font-size: 11px;
        }
        .rec-var-chip {
            display: inline-block;
            padding: 1px 6px;
            border: 1px solid #dce6f2;
            border-radius: 4px;
            background: #f8fafc;
            color: #334155;
            font-family: Consolas, monospace;
            font-size: 10.5px;
            font-weight: 700;
        }

        .rec-form-actions {
            display: flex;
            flex-wrap: wrap;
            align-items: center;
            justify-content: space-between;
            gap: 10px;
            margin-top: 14px;
            padding-top: 12px;
            border-top: 1px solid #edf2f8;
        }
        .rec-btn-group {
            display: flex;
            flex-wrap: wrap;
            align-items: center;
            gap: 9px;
        }
        html body .RadForm_Silk.rfdButton .rec-page input.rec-btn-primary,
        html body .rec-page input.rec-btn-primary,
        html body .rec-page .rec-btn-primary {
            min-height: 38px !important;
            padding: 8px 18px !important;
            border: 1px solid var(--rec-blue) !important;
            border-radius: 7px !important;
            background: var(--rec-blue) !important;
            background-image: none !important;
            color: #fff !important;
            font-size: 13px !important;
            font-weight: 800 !important;
            box-shadow: 0 2px 6px rgba(7, 92, 207, .18) !important;
            cursor: pointer !important;
            transition: background-color .15s ease, box-shadow .15s ease;
        }
        html body .RadForm_Silk.rfdButton .rec-page input.rec-btn-primary:hover,
        html body .rec-page input.rec-btn-primary:hover,
        html body .rec-page .rec-btn-primary:hover {
            background: var(--rec-blue-dark) !important;
            border-color: var(--rec-blue-dark) !important;
            box-shadow: 0 4px 10px rgba(7, 92, 207, .24) !important;
        }
        html body .RadForm_Silk.rfdButton .rec-page input.rec-btn-secondary,
        html body .rec-page input.rec-btn-secondary,
        html body .rec-page .rec-btn-secondary {
            min-height: 38px !important;
            padding: 8px 15px !important;
            border: 1px solid #cbd5e1 !important;
            border-radius: 7px !important;
            background: #fff !important;
            background-image: none !important;
            color: #334155 !important;
            font-size: 13px !important;
            font-weight: 700 !important;
            box-shadow: none !important;
            cursor: pointer !important;
            transition: background-color .15s ease, border-color .15s ease;
        }
        html body .RadForm_Silk.rfdButton .rec-page input.rec-btn-secondary:hover,
        html body .rec-page input.rec-btn-secondary:hover,
        html body .rec-page .rec-btn-secondary:hover {
            background: #f8fafc !important;
            border-color: #94a3b8 !important;
            color: #0f172a !important;
        }

        /* Subsecciones de configuración de alertas */
        .rec-subpanel {
            padding: 14px 16px;
            border: 1px solid #e2e8f0;
            border-radius: 9px;
            background: #fafcff;
        }
        .rec-subpanel + .rec-subpanel {
            margin-top: 14px;
        }
        .rec-subpanel-title {
            margin: 0 0 12px;
            color: #1e3a5f;
            font-size: 13px;
            font-weight: 800;
            display: flex;
            align-items: center;
            gap: 7px;
        }
        .rec-subpanel-badge {
            padding: 2px 7px;
            border-radius: 999px;
            background: #e0f2fe;
            color: #0369a1;
            font-size: 10.5px;
            font-weight: 800;
        }

        /* Checklist nativo estilizado (neutraliza Telerik RadFormDecorator) */
        .rec-check-field {
            display: flex;
            align-items: center;
            min-height: 38px;
            padding: 0 12px;
            border: 1px solid var(--rec-input-border);
            border-radius: 7px;
            background: #fff;
            box-sizing: border-box;
            transition: border-color .15s ease, background-color .15s ease, box-shadow .15s ease;
        }
        .rec-check-field:hover {
            border-color: #94a3b8;
            background: #f8fafc;
        }
        .rec-check-field:focus-within {
            border-color: var(--rec-blue);
            box-shadow: 0 0 0 3px rgba(7, 92, 207, .12);
        }
        html body .rec-page .rec-check-field .rfdToggleImage,
        html body .RadForm_Silk .rec-page .rec-check-field .rfdToggleImage {
            display: none !important;
        }
        html body .rec-page .rec-check-field .rec-check-wrap,
        html body .RadForm_Silk .rec-page .rec-check-field .rec-check-wrap,
        html body .RadForm_Silk .rec-page .rec-check-field .rfdCheckboxChecked,
        html body .RadForm_Silk .rec-page .rec-check-field .rfdCheckboxUnchecked {
            position: static !important;
            display: flex !important;
            align-items: center !important;
            gap: 10px !important;
            width: 100% !important;
            min-height: 36px !important;
            margin: 0 !important;
            padding: 0 !important;
            border: 0 !important;
            background: transparent !important;
            background-image: none !important;
            box-shadow: none !important;
            cursor: pointer !important;
        }
        html body .rec-page .rec-check-field input[type="checkbox"],
        html body .RadForm_Silk .rec-page .rec-check-field input[type="checkbox"],
        html body .RadForm_Silk .rec-page .rec-check-field input[type="checkbox"].rfdRealInput {
            position: static !important;
            left: auto !important;
            top: auto !important;
            opacity: 1 !important;
            width: 18px !important;
            height: 18px !important;
            min-width: 18px !important;
            min-height: 18px !important;
            margin: 0 !important;
            padding: 0 !important;
            flex: 0 0 18px !important;
            appearance: none !important;
            -webkit-appearance: none !important;
            border: 1.5px solid #94a3b8 !important;
            border-radius: 4px !important;
            background: #fff !important;
            background-image: none !important;
            box-shadow: none !important;
            cursor: pointer !important;
            display: inline-flex !important;
            align-items: center !important;
            justify-content: center !important;
            transition: background-color .15s ease, border-color .15s ease;
        }
        html body .rec-page .rec-check-field input[type="checkbox"]:hover,
        html body .RadForm_Silk .rec-page .rec-check-field input[type="checkbox"]:hover {
            border-color: var(--rec-blue) !important;
        }
        html body .rec-page .rec-check-field input[type="checkbox"]::before {
            content: "";
            display: block;
            width: 10px;
            height: 5px;
            border-left: 2px solid #fff;
            border-bottom: 2px solid #fff;
            transform: rotate(-45deg) scale(0);
            margin-top: -2px;
            transition: transform .12s ease;
        }
        html body .rec-page .rec-check-field input[type="checkbox"]:checked,
        html body .RadForm_Silk .rec-page .rec-check-field input[type="checkbox"]:checked {
            background: var(--rec-blue) !important;
            border-color: var(--rec-blue) !important;
        }
        html body .rec-page .rec-check-field input[type="checkbox"]:checked::before {
            transform: rotate(-45deg) scale(1);
        }
        html body .rec-page .rec-check-field input[type="checkbox"]:focus-visible {
            outline: 2px solid var(--rec-blue) !important;
            outline-offset: 2px !important;
        }
        html body .rec-page .rec-check-field label,
        html body .RadForm_Silk .rec-page .rec-check-field label,
        html body .RadForm_Silk .rec-page .rec-check-field label.rfdCheckboxChecked,
        html body .RadForm_Silk .rec-page .rec-check-field label.rfdCheckboxUnchecked {
            position: static !important;
            display: inline-flex !important;
            align-items: center !important;
            flex: 1 1 auto !important;
            min-height: 36px !important;
            background: transparent !important;
            background-image: none !important;
            border: 0 !important;
            padding: 0 !important;
            margin: 0 !important;
            color: #1e293b !important;
            font-size: 12.5px !important;
            font-weight: 800 !important;
            letter-spacing: .02em !important;
            text-transform: uppercase !important;
            line-height: 1.3 !important;
            cursor: pointer !important;
            user-select: none;
        }

        /* Tablas */
        html body .rec-page .cob-grid input[type="submit"] {
            min-height: 28px !important;
            padding: 4px 10px !important;
            border: 1px solid #cbd5e1 !important;
            border-radius: 6px !important;
            background: #fff !important;
            background-image: none !important;
            color: #075ccf !important;
            font-size: 11.5px !important;
            font-weight: 800 !important;
            cursor: pointer !important;
        }
        html body .rec-page .cob-grid input[type="submit"]:hover {
            background: #eef5ff !important;
            border-color: #78acec !important;
        }

        @media (max-width: 1024px) {
            .rec-col-3 { grid-column: span 6; }
            .rec-col-4 { grid-column: span 6; }
            .rec-col-6, .rec-col-8 { grid-column: span 12; }
        }
        @media (max-width: 640px) {
            .rec-page { padding: 12px; }
            .rec-grid-12 { grid-template-columns: 1fr; }
            .rec-col-3, .rec-col-4, .rec-col-6, .rec-col-8, .rec-col-12 { grid-column: span 1; }
        }
    </style>
</asp:Content>

<asp:Content ID="Content2" ContentPlaceHolderID="MainContent" runat="server">
    <div class="cob-simple-page rec-page">
        <div class="cob-page-head">
            <div class="cob-page-icon" aria-hidden="true"><svg viewBox="0 0 24 24" width="20" height="20" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round"><path d="M21 7.5V6a2 2 0 0 0-2-2H5a2 2 0 0 0-2 2v14a2 2 0 0 0 2 2h3.5" fill="none"></path><path d="M16 2v4" fill="none"></path><path d="M8 2v4" fill="none"></path><path d="M3 10h5" fill="none"></path><circle cx="17.5" cy="17.5" r="4.5" fill="none"></circle><path d="M17.5 15.5v2l1.5 1" fill="none"></path></svg></div>
            <div><div class="cob-breadcrumb">Cobranzas / Seguimiento</div><h1>Recordatorios</h1><p class="cob-page-subtitle">Programa seguimientos, administra alertas y mantén la cartera en movimiento.</p></div>
        </div>
        <asp:Label ID="lblSchemaWarning" runat="server" CssClass="cob-note" Visible="false"></asp:Label>
        <asp:Label ID="lblAutoWarning" runat="server" CssClass="cob-note" Visible="false"></asp:Label>
        <asp:Label ID="lblMessage" runat="server" CssClass="cob-message" Visible="false"></asp:Label>

        <div class="cob-simple-card">
            <div class="cob-card-head">
                <div class="rec-card-title-row">
                    <span class="rec-section-icon" aria-hidden="true"><svg viewBox="0 0 24 24"><rect x="3" y="4" width="18" height="18" rx="2" ry="2"></rect><line x1="16" y1="2" x2="16" y2="6"></line><line x1="8" y1="2" x2="8" y2="6"></line><line x1="3" y1="10" x2="21" y2="10"></line></svg></span>
                    <div><h2 class="cob-card-title">Nuevo recordatorio</h2><p class="cob-card-subtitle">Programa una gestión manual para un cliente y documento.</p></div>
                </div>
                <span class="cob-card-tag">Manual</span>
            </div>
            <div class="rec-grid-12">
                <div class="rec-col-6">
                    <label class="rec-field-label" for="<%= txtCliente.ClientID %>">Cliente</label>
                    <asp:TextBox ID="txtCliente" runat="server" CssClass="rec-input" AutoPostBack="true" OnTextChanged="txtCliente_TextChanged" placeholder="Escriba para ver sugerencias"></asp:TextBox>
                    <asp:HiddenField ID="hfClienteId" runat="server" />
                    <asp:Literal ID="litClientesDatalist" runat="server"></asp:Literal>
                    <div class="rec-help">Escriba una parte del nombre y seleccione una sugerencia.</div>
                </div>
                <div class="rec-col-6">
                    <label class="rec-field-label" for="<%= ddlDocumento.ClientID %>">Documento asociado</label>
                    <asp:DropDownList ID="ddlDocumento" runat="server" CssClass="rec-input"></asp:DropDownList>
                </div>
                <div class="rec-col-3">
                    <label class="rec-field-label" for="<%= txtFechaRecordatorio.ClientID %>">Fecha del recordatorio</label>
                    <asp:TextBox ID="txtFechaRecordatorio" runat="server" TextMode="DateTimeLocal" CssClass="rec-input"></asp:TextBox>
                </div>
                <div class="rec-col-3">
                    <label class="rec-field-label" for="<%= ddlResponsable.ClientID %>">Responsable</label>
                    <asp:DropDownList ID="ddlResponsable" runat="server" CssClass="rec-input"></asp:DropDownList>
                </div>
                <div class="rec-col-6">
                    <label class="rec-field-label" for="<%= txtAsunto.ClientID %>">Asunto</label>
                    <asp:TextBox ID="txtAsunto" runat="server" CssClass="rec-input" placeholder="Ej. Seguimiento de pago pendiente"></asp:TextBox>
                </div>
                <div class="rec-col-12">
                    <label class="rec-field-label" for="<%= txtDescripcion.ClientID %>">Descripción</label>
                    <asp:TextBox ID="txtDescripcion" runat="server" TextMode="MultiLine" Rows="2" CssClass="rec-input" placeholder="Detalle o instrucciones para la gestión"></asp:TextBox>
                </div>
            </div>
            <div class="rec-form-actions">
                <div class="rec-btn-group">
                    <asp:Button ID="btnGuardar" runat="server" Text="Guardar recordatorio" CssClass="rec-btn-primary" OnClick="btnGuardar_Click" />
                    <asp:Button ID="btnActualizarAlertas" runat="server" Text="Actualizar alertas automáticas" CssClass="rec-btn-secondary" OnClick="btnActualizarAlertas_Click" />
                </div>
            </div>
        </div>

        <div class="cob-simple-card">
            <div class="cob-card-head">
                <div class="rec-card-title-row">
                    <span class="rec-section-icon" aria-hidden="true"><svg viewBox="0 0 24 24"><circle cx="12" cy="12" r="3"></circle><path d="M19.4 15a1.65 1.65 0 0 0 .33 1.82l.06.06a2 2 0 0 1 0 2.83 2 2 0 0 1-2.83 0l-.06-.06a1.65 1.65 0 0 0-1.82-.33 1.65 1.65 0 0 0-1 1.51V21a2 2 0 0 1-2 2 2 2 0 0 1-2-2v-.09A1.65 1.65 0 0 0 9 19.4a1.65 1.65 0 0 0-1.82.33l-.06.06a2 2 0 0 1-2.83 0 2 2 0 0 1 0-2.83l.06-.06a1.65 1.65 0 0 0 .33-1.82 1.65 1.65 0 0 0-1.51-1H3a2 2 0 0 1-2-2 2 2 0 0 1 2-2h.09A1.65 1.65 0 0 0 4.6 9a1.65 1.65 0 0 0-.33-1.82l-.06-.06a2 2 0 0 1 0-2.83 2 2 0 0 1 2.83 0l.06.06a1.65 1.65 0 0 0 1.82.33H9a1.65 1.65 0 0 0 1-1.51V3a2 2 0 0 1 2-2 2 2 0 0 1 2 2v.09a1.65 1.65 0 0 0 1 1.51 1.65 1.65 0 0 0 1.82-.33l.06-.06a2 2 0 0 1 2.83 0 2 2 0 0 1 0 2.83l-.06.06a1.65 1.65 0 0 0-.33 1.82V9a1.65 1.65 0 0 0 1.51 1H21a2 2 0 0 1 2 2 2 2 0 0 1-2 2h-.09a1.65 1.65 0 0 0-1.51 1z"></path></svg></span>
                    <div><h2 class="cob-card-title">Configuración de alertas automáticas</h2><p class="cob-card-subtitle">Define reglas y plantillas para generar seguimientos oportunos.</p></div>
                </div>
                <span class="cob-card-tag">Automatización</span>
            </div>

            <div class="rec-subpanel">
                <h3 class="rec-subpanel-title">Parámetros de la regla <span class="rec-subpanel-badge">Disparador</span></h3>
                <div class="rec-grid-12">
                    <div class="rec-col-4">
                        <label class="rec-field-label" for="<%= ddlReglaConfiguracion.ClientID %>">Regla</label>
                        <asp:DropDownList ID="ddlReglaConfiguracion" runat="server" CssClass="rec-input" AutoPostBack="true" OnSelectedIndexChanged="ddlReglaConfiguracion_SelectedIndexChanged"></asp:DropDownList>
                    </div>
                    <div class="rec-col-8">
                        <label class="rec-field-label" for="<%= txtDescripcionRegla.ClientID %>">Descripción</label>
                        <asp:TextBox ID="txtDescripcionRegla" runat="server" CssClass="rec-input"></asp:TextBox>
                    </div>
                    <div class="rec-col-3">
                        <label class="rec-field-label" for="<%= txtDiasReferencia.ClientID %>">Días de referencia</label>
                        <asp:TextBox ID="txtDiasReferencia" runat="server" TextMode="Number" CssClass="rec-input"></asp:TextBox>
                    </div>
                    <div class="rec-col-3">
                        <label class="rec-field-label" for="<%= txtHoraRecordatorioConfiguracion.ClientID %>">Hora</label>
                        <asp:TextBox ID="txtHoraRecordatorioConfiguracion" runat="server" TextMode="Time" CssClass="rec-input"></asp:TextBox>
                    </div>
                    <div class="rec-col-3">
                        <label class="rec-field-label" for="<%= ddlPrioridadRegla.ClientID %>">Prioridad</label>
                        <asp:DropDownList ID="ddlPrioridadRegla" runat="server" CssClass="rec-input">
                            <asp:ListItem Value="MEDIA">Media</asp:ListItem>
                            <asp:ListItem Value="ALTA">Alta</asp:ListItem>
                            <asp:ListItem Value="CRITICA">Crítica</asp:ListItem>
                        </asp:DropDownList>
                    </div>
                    <div class="rec-col-3">
                        <span class="rec-field-label">Estado</span>
                        <div class="rec-check-field">
                            <asp:CheckBox ID="chkReglaActiva" runat="server" Text="Regla activa" Checked="true" CssClass="rec-check-wrap" />
                        </div>
                    </div>
                </div>
                <div class="rec-form-actions">
                    <div class="rec-btn-group">
                        <asp:Button ID="btnGuardarConfiguracion" runat="server" Text="Guardar regla" CssClass="rec-btn-primary" OnClick="btnGuardarConfiguracion_Click" />
                    </div>
                </div>
            </div>

            <div class="rec-subpanel">
                <h3 class="rec-subpanel-title">Plantilla del mensaje <span class="rec-subpanel-badge">Contenido</span></h3>
                <div class="rec-grid-12">
                    <div class="rec-col-4">
                        <label class="rec-field-label" for="<%= ddlPlantilla.ClientID %>">Plantilla</label>
                        <asp:DropDownList ID="ddlPlantilla" runat="server" CssClass="rec-input" AutoPostBack="true" OnSelectedIndexChanged="ddlPlantilla_SelectedIndexChanged"></asp:DropDownList>
                    </div>
                    <div class="rec-col-8">
                        <label class="rec-field-label" for="<%= txtAsuntoPlantilla.ClientID %>">Asunto</label>
                        <asp:TextBox ID="txtAsuntoPlantilla" runat="server" CssClass="rec-input"></asp:TextBox>
                    </div>
                    <div class="rec-col-12">
                        <label class="rec-field-label" for="<%= txtCuerpoPlantilla.ClientID %>">Contenido</label>
                        <asp:TextBox ID="txtCuerpoPlantilla" runat="server" TextMode="MultiLine" Rows="3" CssClass="rec-input"></asp:TextBox>
                        <div class="rec-vars-hint">
                            <span>Variables disponibles:</span>
                            <span class="rec-var-chip">{CLIENTE}</span>
                            <span class="rec-var-chip">{DOCUMENTO}</span>
                            <span class="rec-var-chip">{MONTO}</span>
                            <span class="rec-var-chip">{SALDO}</span>
                            <span class="rec-var-chip">{FECHA}</span>
                        </div>
                    </div>
                </div>
                <div class="rec-form-actions">
                    <div class="rec-btn-group">
                        <asp:Button ID="btnGuardarPlantilla" runat="server" Text="Guardar plantilla" CssClass="rec-btn-secondary" OnClick="btnGuardarPlantilla_Click" />
                    </div>
                </div>
            </div>
        </div>

        <div class="cob-simple-card cob-accent-green">
            <div class="cob-card-head"><div><h2 class="cob-card-title">Recordatorios manuales</h2><p class="cob-card-subtitle">Seguimientos creados directamente por el equipo de cobranza.</p></div><span class="cob-card-tag">Pendientes</span></div>
            <div class="cob-table-wrap"><asp:GridView ID="gvRecordatorios" runat="server" AutoGenerateColumns="False" CssClass="cob-grid" DataKeyNames="IdRecordatorio" OnRowCommand="gvRecordatorios_RowCommand" AllowPaging="True" PageSize="10" OnPageIndexChanging="gvRecordatorios_PageIndexChanging">
                <Columns>
                    <asp:BoundField DataField="Cliente" HeaderText="Cliente" />
                    <asp:BoundField DataField="NumeroDocumento" HeaderText="Documento" />
                    <asp:BoundField DataField="FechaRecordatorio" HeaderText="Fecha" DataFormatString="{0:dd/MM/yyyy HH:mm}" />
                    <asp:BoundField DataField="Asunto" HeaderText="Asunto" />
                    <asp:BoundField DataField="Responsable" HeaderText="Responsable" />
                    <asp:BoundField DataField="Estado" HeaderText="Estado" />
                    <asp:ButtonField ButtonType="Button" CommandName="Completar" Text="Completar" />
                </Columns>
            </asp:GridView></div>
        </div>

        <div class="cob-simple-card cob-accent-orange">
            <div class="cob-card-head"><div><h2 class="cob-card-title">Alertas automaticas</h2><p class="cob-card-subtitle"><asp:Label ID="lblResumenAutomatico" runat="server" CssClass="cob-help"></asp:Label></p></div><span class="cob-card-tag">Sistema</span></div>
            <div class="cob-table-wrap"><asp:GridView ID="gvRecordatoriosAutomaticos" runat="server" AutoGenerateColumns="False" CssClass="cob-grid" DataKeyNames="IdRecordatorio" OnRowCommand="gvRecordatoriosAutomaticos_RowCommand" AllowPaging="True" PageSize="10" OnPageIndexChanging="gvRecordatoriosAutomaticos_PageIndexChanging">
                <Columns>
                    <asp:BoundField DataField="Prioridad" HeaderText="Prioridad" />
                    <asp:BoundField DataField="Cliente" HeaderText="Cliente" />
                    <asp:BoundField DataField="NumeroDocumento" HeaderText="Documento" />
                    <asp:BoundField DataField="FechaRecordatorio" HeaderText="Fecha" DataFormatString="{0:dd/MM/yyyy HH:mm}" />
                    <asp:BoundField DataField="CodigoRegla" HeaderText="Regla" />
                    <asp:BoundField DataField="Asunto" HeaderText="Asunto" />
                    <asp:BoundField DataField="Estado" HeaderText="Estado" />
                    <asp:ButtonField ButtonType="Button" CommandName="CompletarAutomatico" Text="Completar" />
                </Columns>
            </asp:GridView></div>
        </div>
    </div>
</asp:Content>
