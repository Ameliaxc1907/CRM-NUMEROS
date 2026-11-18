<%@ Page Title="Promesas de pago" Language="C#" MasterPageFile="~/Site1.Master" AutoEventWireup="true" CodeBehind="PromesasPago.aspx.cs" Inherits="AspxMvc.GestionTributaria.Cobranza.PromesasPago" %>

<asp:Content ID="Content1" ContentPlaceHolderID="head" runat="server">
    <link rel="stylesheet" type="text/css" href="<%= ResolveUrl("~/Content/cobranza-operaciones.css?v=20261118c") %>" />
    <style>
        .comp-kpis { display: grid; grid-template-columns: repeat(5, minmax(0, 1fr)); gap: 12px; margin-bottom: 14px; }
        .comp-kpi { position: relative; padding: 13px 15px; border: 1px solid #dce6f2; border-top: 3.5px solid #075ccf; border-radius: 10px; background: #fff; box-shadow: 0 2px 10px rgba(16,43,88,.04); }
        .comp-kpi.kpi-soon { border-top-color: #f59e0b; }
        .comp-kpi.kpi-warn { border-top-color: #dc2626; }
        .comp-kpi.kpi-purple { border-top-color: #7c3aed; }
        .comp-kpi.kpi-green { border-top-color: #159957; }
        .comp-kpi-head { display: flex; align-items: center; justify-content: space-between; gap: 8px; }
        .comp-kpi-icon { display: inline-flex; align-items: center; justify-content: center; width: 24px; height: 24px; border-radius: 7px; background: #fef3c7; color: #b45309; flex-shrink: 0; }
        .comp-kpi-btn { display: block; text-decoration: none !important; cursor: pointer; transition: transform .15s ease, box-shadow .15s ease, border-color .15s ease; }
        .comp-kpi-btn:hover { transform: translateY(-1px); box-shadow: 0 6px 14px rgba(245, 158, 11, .16); border-color: #f59e0b; }
        .comp-kpi-btn.is-active { background: #fffbeb; border-color: #d97706; box-shadow: 0 0 0 2px rgba(245, 158, 11, .22); }
        .comp-kpi-hit { position: absolute; inset: 0; z-index: 2; display: block; background: transparent !important; border: 0 !important; text-decoration: none !important; cursor: pointer; }
        .comp-kpi-hint { display: block; margin-top: 4px; color: #92400e; font-size: 10.5px; font-weight: 700; text-transform: none; letter-spacing: 0; }
        .comp-kpi span { display: block; color: #516782; font-size: 11px; font-weight: 800; text-transform: uppercase; letter-spacing: .03em; }
        .comp-kpi strong { display: block; margin-top: 6px; color: #102b58; font-size: 24px; font-weight: 900; line-height: 1.1; }

        .comp-type-switch { display: inline-flex; gap: 6px; padding: 4px; border: 1px solid #d5e2f1; border-radius: 9px; background: #f4f8fd; }
        .comp-type-btn { padding: 7px 14px; border: 1px solid transparent; border-radius: 7px; background: transparent; color: #475569; font-size: 12.5px; font-weight: 800; text-decoration: none !important; cursor: pointer; }
        .comp-type-btn.is-active { border-color: #c5d9f6; background: #fff; color: #075ccf; box-shadow: 0 2px 6px rgba(7,92,207,.1); }

        .comp-tabs { display: flex; flex-wrap: wrap; align-items: center; justify-content: space-between; gap: 10px; margin-bottom: 14px; padding-bottom: 12px; border-bottom: 1px solid #e6edf6; }
        .comp-tab-list { display: inline-flex; gap: 6px; flex-wrap: wrap; }
        .comp-tab { display: inline-flex; align-items: center; gap: 6px; padding: 7px 14px; border: 1px solid #cbd9ea; border-radius: 8px; background: #fff; color: #355675; font-size: 12.5px; font-weight: 800; text-decoration: none !important; cursor: pointer; }
        .comp-tab:hover { background: #f2f7ff; border-color: #9dbbe0; }
        .comp-tab.is-active { border-color: #075ccf; background: #075ccf; color: #fff !important; }

        .comp-filter-row { display: grid; grid-template-columns: repeat(4, minmax(0, 1fr)) auto; gap: 10px; align-items: end; margin-bottom: 14px; padding: 12px 14px; border: 1px solid #e2ebf5; border-radius: 9px; background: #f8fbff; }
        .comp-badge { display: inline-block; padding: 3px 8px; border-radius: 999px; font-size: 10.5px; font-weight: 900; letter-spacing: .02em; white-space: nowrap; }
        .comp-badge-promesa { background: #e0f2fe; color: #0369a1; }
        .comp-badge-acuerdo { background: #ede9fe; color: #6d28d9; }
        .comp-state { display: inline-block; padding: 3px 8px; border-radius: 6px; font-size: 10.5px; font-weight: 900; background: #f1f5f9; color: #334155; white-space: nowrap; }
        .comp-state.ok { background: #dcfce7; color: #166534; }
        .comp-state.bad { background: #fee2e2; color: #991b1b; }
        .comp-state.active { background: #dbeafe; color: #1d4ed8; }
        .comp-state.muted { background: #f1f5f9; color: #64748b; }

        .comp-row-actions { display: flex; flex-wrap: wrap; gap: 5px; }
        .comp-act-btn { display: inline-flex; align-items: center; gap: 4px; padding: 5px 9px !important; min-height: 28px !important; border: 1px solid #cbd9ea !important; border-radius: 6px !important; background: #fff !important; color: #185eb7 !important; font-size: 11px !important; font-weight: 800 !important; text-decoration: none !important; cursor: pointer; }
        .comp-act-btn:hover { background: #eef5ff !important; border-color: #78acec !important; }
        .comp-act-btn.ok { color: #166534 !important; border-color: #bbf7d0 !important; background: #f0fdf4 !important; }
        .comp-act-btn.bad { color: #991b1b !important; border-color: #fecaca !important; background: #fef2f2 !important; }

        .comp-agreement-meta { display: grid; grid-template-columns: repeat(4, minmax(0, 1fr)); gap: 10px; margin-bottom: 12px; padding: 12px; border: 1px solid #e2ebf5; border-radius: 9px; background: #f8fbff; }
        .comp-agreement-meta div small { display: block; color: #64748b; font-size: 10px; font-weight: 800; text-transform: uppercase; }
        .comp-agreement-meta div strong { color: #102b58; font-size: 13px; font-weight: 900; }

        .comp-subtext { font-size: 11px; color: #64748b; }

        @media (max-width: 1180px) { .comp-kpis { grid-template-columns: repeat(3, minmax(0, 1fr)); } }
        @media (max-width: 980px) { .comp-kpis, .comp-filter-row, .comp-agreement-meta { grid-template-columns: repeat(2, minmax(0, 1fr)); } }
        @media (max-width: 640px) { .comp-kpis, .comp-filter-row, .comp-agreement-meta { grid-template-columns: 1fr; } }

        html[data-theme="dark"] .comp-kpi { background: var(--crm-bg-card, #202C3A); border-right-color: var(--crm-border, #3A4859); border-bottom-color: var(--crm-border, #3A4859); border-left-color: var(--crm-border, #3A4859); border-top-color: #4D9BE8; box-shadow: 0 2px 10px rgba(0,0,0,.25); }
        html[data-theme="dark"] .comp-kpi.kpi-soon { border-top-color: #F59E0B; }
        html[data-theme="dark"] .comp-kpi.kpi-warn { border-top-color: #E66B73; }
        html[data-theme="dark"] .comp-kpi.kpi-purple { border-top-color: #A78BFA; }
        html[data-theme="dark"] .comp-kpi.kpi-green { border-top-color: #43B581; }
        html[data-theme="dark"] .comp-kpi-icon { background: rgba(245, 158, 11, .18); color: #FBBF24; }
        html[data-theme="dark"] .comp-kpi-btn:hover { border-color: #F59E0B; box-shadow: 0 6px 14px rgba(0,0,0,.35); }
        html[data-theme="dark"] .comp-kpi-btn.is-active { background: rgba(245, 158, 11, .14); border-color: #F59E0B; box-shadow: 0 0 0 2px rgba(245, 158, 11, .28); }
        html[data-theme="dark"] .comp-kpi-hint { color: #FCD34D; }
        html[data-theme="dark"] .comp-kpi span { color: var(--crm-text-secondary, #B8C4D3); }
        html[data-theme="dark"] .comp-kpi strong { color: var(--crm-text-primary, #F1F5F9); }

        html[data-theme="dark"] .cob-simple-page .cob-card-tag { background: rgba(77, 155, 232, .18); color: #93C5FD; border: 1px solid rgba(77, 155, 232, .35); }
        html[data-theme="dark"] .cob-simple-page .cob-btn-secondary { background: var(--crm-bg-surface-2, #273547) !important; border-color: var(--crm-border, #3A4859) !important; color: var(--crm-text-primary, #F1F5F9) !important; }
        html[data-theme="dark"] .cob-simple-page .cob-btn-secondary:hover { background: var(--crm-bg-elevated, #2C3C50) !important; border-color: var(--crm-border-strong, #52657C) !important; }
        html[data-theme="dark"] .cob-simple-page .cob-input::placeholder { color: var(--crm-text-placeholder, #8291A3); opacity: 1; }
        html[data-theme="dark"] .cob-simple-page .cob-input:focus { border-color: var(--crm-brand-blue, #4D9BE8); box-shadow: 0 0 0 3px rgba(77, 155, 232, .22); }
        html[data-theme="dark"] .cob-simple-page .cob-note { background: rgba(233, 180, 76, .16); border-color: rgba(233, 180, 76, .45); color: #FDE68A; }
        html[data-theme="dark"] .cob-simple-page .cob-message { background: rgba(67, 181, 129, .16); border-color: rgba(67, 181, 129, .45); color: #A7F3D0; }
        html[data-theme="dark"] .cob-simple-page .cob-table-wrap { border-color: var(--crm-border, #3A4859); }
        html[data-theme="dark"] .cob-simple-page .cob-grid th { background: var(--crm-bg-surface-2, #273547); color: var(--crm-text-secondary, #B8C4D3); border-bottom-color: var(--crm-border, #3A4859); }
        html[data-theme="dark"] .cob-simple-page .cob-grid td { color: var(--crm-text-table, #E2EAF3); border-bottom-color: var(--crm-border, #3A4859); }
        html[data-theme="dark"] .cob-simple-page .cob-grid tr:nth-child(even) td { background-color: rgba(255, 255, 255, .02); }
        html[data-theme="dark"] .cob-simple-page .cob-grid tr:hover td { background-color: var(--crm-bg-surface-2, #273547); }
        html[data-theme="dark"] .cob-simple-page .cob-grid input[type="submit"] { background: var(--crm-bg-surface-2, #273547) !important; border-color: var(--crm-border, #3A4859) !important; color: var(--crm-text-link, #70B1F0) !important; }
        html[data-theme="dark"] .cob-simple-page .cob-grid input[type="submit"]:hover { background: var(--crm-bg-elevated, #2C3C50) !important; border-color: var(--crm-brand-blue, #4D9BE8) !important; }
        html[data-theme="dark"] .comp-subtext { color: var(--crm-text-aux, #AAB8C8); }

        html[data-theme="dark"] .comp-type-switch { background: var(--crm-bg-input, #16202C); border-color: var(--crm-border, #3A4859); }
        html[data-theme="dark"] .comp-type-btn { color: var(--crm-text-secondary, #B8C4D3); }
        html[data-theme="dark"] .comp-type-btn:hover { color: var(--crm-text-primary, #F1F5F9); }
        html[data-theme="dark"] .comp-type-btn.is-active { background: var(--crm-bg-elevated, #2C3C50); border-color: var(--crm-brand-blue, #4D9BE8); color: var(--crm-text-primary, #F1F5F9); box-shadow: 0 2px 6px rgba(0,0,0,.25); }

        html[data-theme="dark"] .comp-tabs { border-bottom-color: var(--crm-border, #3A4859); }
        html[data-theme="dark"] .comp-tab { background: var(--crm-bg-surface-2, #273547); border-color: var(--crm-border, #3A4859); color: var(--crm-text-secondary, #B8C4D3); }
        html[data-theme="dark"] .comp-tab:hover { background: var(--crm-bg-elevated, #2C3C50); border-color: var(--crm-border-strong, #52657C); color: var(--crm-text-primary, #F1F5F9); }
        html[data-theme="dark"] .comp-tab.is-active { background: var(--crm-brand-blue, #4D9BE8); border-color: var(--crm-brand-blue, #4D9BE8); color: #fff !important; }

        html[data-theme="dark"] .comp-filter-row,
        html[data-theme="dark"] .comp-agreement-meta { background: var(--crm-bg-surface-2, #273547); border-color: var(--crm-border, #3A4859); }
        html[data-theme="dark"] .comp-agreement-meta div small { color: var(--crm-text-secondary, #B8C4D3); }
        html[data-theme="dark"] .comp-agreement-meta div strong { color: var(--crm-text-primary, #F1F5F9); }

        html[data-theme="dark"] .comp-badge-promesa { background: rgba(77, 155, 232, .2); color: #93c5fd; }
        html[data-theme="dark"] .comp-badge-acuerdo { background: rgba(167, 139, 250, .2); color: #c4b5fd; }
        html[data-theme="dark"] .comp-state { background: var(--crm-bg-elevated, #2C3C50); color: var(--crm-text-secondary, #B8C4D3); }
        html[data-theme="dark"] .comp-state.ok { background: rgba(67, 181, 129, .2); color: #6ee7b7; }
        html[data-theme="dark"] .comp-state.bad { background: rgba(230, 107, 115, .2); color: #fca5a5; }
        html[data-theme="dark"] .comp-state.active { background: rgba(77, 155, 232, .2); color: #93c5fd; }
        html[data-theme="dark"] .comp-state.muted { background: var(--crm-bg-elevated, #2C3C50); color: var(--crm-text-aux, #AAB8C8); }

        html[data-theme="dark"] .comp-act-btn { background: var(--crm-bg-surface-2, #273547) !important; border-color: var(--crm-border, #3A4859) !important; color: var(--crm-text-link, #70B1F0) !important; }
        html[data-theme="dark"] .comp-act-btn:hover { background: var(--crm-bg-elevated, #2C3C50) !important; border-color: var(--crm-brand-blue, #4D9BE8) !important; }
        html[data-theme="dark"] .comp-act-btn.ok { background: rgba(67, 181, 129, .18) !important; border-color: rgba(67, 181, 129, .45) !important; color: #6ee7b7 !important; }
        html[data-theme="dark"] .comp-act-btn.bad { background: rgba(230, 107, 115, .18) !important; border-color: rgba(230, 107, 115, .45) !important; color: #fca5a5 !important; }
    </style>
</asp:Content>

<asp:Content ID="Content2" ContentPlaceHolderID="MainContent" runat="server">
    <div class="cob-simple-page">
        <div class="cob-page-head">
            <div class="cob-page-icon" aria-hidden="true">
                <svg viewBox="0 0 24 24" width="20" height="20" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round"><rect width="18" height="18" x="3" y="4" rx="2" fill="none"></rect><line x1="16" x2="16" y1="2" y2="6"></line><line x1="8" x2="8" y1="2" y2="6"></line><line x1="3" x2="21" y1="10" y2="10"></line><path d="m9 16 2 2 4-4" fill="none"></path></svg>
            </div>
            <div>
                <div class="cob-breadcrumb">Cobranzas / Compromisos</div>
                <h1>Promesas de pago</h1>
                <p class="cob-page-subtitle">Gestión y seguimiento de promesas y acuerdos de pago.</p>
            </div>
        </div>

        <asp:Label ID="lblSchemaWarning" runat="server" CssClass="cob-note" Visible="false"></asp:Label>
        <asp:Label ID="lblMessage" runat="server" CssClass="cob-message" Visible="false"></asp:Label>

        <section class="comp-kpis" aria-label="Resumen de compromisos">
            <div class="comp-kpi">
                <span>Promesas vigentes</span>
                <strong><asp:Label ID="lblKpiPromesasVigentes" runat="server" Text="0" /></strong>
            </div>
            <asp:Panel ID="pnlKpiPorVencer" runat="server" CssClass="comp-kpi kpi-soon comp-kpi-btn">
                <asp:LinkButton ID="lnkKpiPorVencer" runat="server" CssClass="comp-kpi-hit" OnClick="lnkKpiPorVencer_Click" CausesValidation="false" ToolTip="Filtrar promesas que vencen en los próximos 3 días calendario" aria-label="Filtrar promesas por vencer" />
                <div class="comp-kpi-head">
                    <span>Promesas por vencer</span>
                    <span class="comp-kpi-icon" aria-hidden="true">
                        <svg viewBox="0 0 24 24" width="14" height="14" fill="none" stroke="currentColor" stroke-width="2.2" stroke-linecap="round" stroke-linejoin="round"><circle cx="12" cy="12" r="9"></circle><polyline points="12 7 12 12 15.5 14"></polyline></svg>
                    </span>
                </div>
                <strong><asp:Label ID="lblKpiPromesasPorVencer" runat="server" Text="0" /></strong>
                <span class="comp-kpi-hint">Próximos 3 días calendario</span>
            </asp:Panel>
            <div class="comp-kpi kpi-warn">
                <span>Promesas vencidas / incumplidas</span>
                <strong><asp:Label ID="lblKpiPromesasVencidas" runat="server" Text="0" /></strong>
            </div>
            <div class="comp-kpi kpi-purple">
                <span>Acuerdos activos</span>
                <strong><asp:Label ID="lblKpiAcuerdosActivos" runat="server" Text="0" /></strong>
            </div>
            <div class="comp-kpi kpi-green">
                <span>Compromisos cumplidos</span>
                <strong><asp:Label ID="lblKpiCompromisosCumplidos" runat="server" Text="0" /></strong>
            </div>
        </section>

        <div class="cob-simple-card">
            <div class="cob-card-head">
                <div>
                    <h2 class="cob-card-title"><asp:Label ID="lblTituloFormulario" runat="server" Text="Nuevo compromiso" /></h2>
                    <p class="cob-card-subtitle">Selecciona el tipo de compromiso y completa únicamente los campos requeridos.</p>
                </div>
                <asp:HiddenField ID="hfTipoFormulario" runat="server" Value="PROMESA" />
                <div class="comp-type-switch" role="tablist" aria-label="Tipo de compromiso a registrar">
                    <asp:LinkButton ID="lnkTipoPromesa" runat="server" CssClass="comp-type-btn is-active" OnClick="lnkTipoCompromiso_Click" CommandArgument="PROMESA" CausesValidation="false">Promesa de pago</asp:LinkButton>
                    <asp:LinkButton ID="lnkTipoAcuerdo" runat="server" CssClass="comp-type-btn" OnClick="lnkTipoCompromiso_Click" CommandArgument="ACUERDO" CausesValidation="false">Acuerdo de pago</asp:LinkButton>
                </div>
            </div>

            <div class="cob-form-grid">
                <div class="cob-half">
                    <label class="cob-label" for="<%= txtCliente.ClientID %>">Cliente</label>
                    <asp:TextBox ID="txtCliente" runat="server" CssClass="cob-input" AutoPostBack="true" OnTextChanged="txtCliente_TextChanged" placeholder="Escriba para ver sugerencias y filtrar por cliente"></asp:TextBox>
                    <asp:HiddenField ID="hfClienteId" runat="server" />
                    <asp:Literal ID="litClientesDatalist" runat="server"></asp:Literal>
                    <div class="cob-help">Seleccione un cliente para cargar sus documentos y filtrar sus compromisos.</div>
                </div>
                <div class="cob-half">
                    <label class="cob-label" for="<%= ddlDocumento.ClientID %>">Documento</label>
                    <asp:DropDownList ID="ddlDocumento" runat="server" CssClass="cob-input"></asp:DropDownList>
                    <div class="cob-help">Muestra saldo pendiente, vencimiento y estado de cobranza.</div>
                </div>

                <asp:Panel ID="pnlCamposPromesa" runat="server" CssClass="cob-full">
                    <div class="cob-form-grid">
                        <div>
                            <label class="cob-label" for="<%= txtFechaPromesa.ClientID %>">Fecha de promesa</label>
                            <asp:TextBox ID="txtFechaPromesa" runat="server" TextMode="Date" CssClass="cob-input"></asp:TextBox>
                        </div>
                        <div>
                            <label class="cob-label" for="<%= txtMonto.ClientID %>">Monto prometido</label>
                            <asp:TextBox ID="txtMonto" runat="server" CssClass="cob-input" placeholder="0.00"></asp:TextBox>
                        </div>
                        <div>
                            <label class="cob-label" for="<%= ddlEstado.ClientID %>">Estado</label>
                            <asp:DropDownList ID="ddlEstado" runat="server" CssClass="cob-input">
                                <asp:ListItem Value="VIGENTE">VIGENTE</asp:ListItem>
                                <asp:ListItem Value="PENDIENTE">PENDIENTE</asp:ListItem>
                                <asp:ListItem Value="CUMPLIDA">CUMPLIDA</asp:ListItem>
                                <asp:ListItem Value="INCUMPLIDA">INCUMPLIDA</asp:ListItem>
                            </asp:DropDownList>
                        </div>
                    </div>
                </asp:Panel>

                <asp:Panel ID="pnlCamposAcuerdo" runat="server" CssClass="cob-full" Visible="false">
                    <div class="cob-form-grid">
                        <div>
                            <label class="cob-label" for="<%= txtMontoTotalAcuerdo.ClientID %>">Monto total</label>
                            <asp:TextBox ID="txtMontoTotalAcuerdo" runat="server" CssClass="cob-input" placeholder="Con documento usa saldo pendiente"></asp:TextBox>
                        </div>
                        <div>
                            <label class="cob-label" for="<%= txtMontoInicialAcuerdo.ClientID %>">Monto inicial (anticipo)</label>
                            <asp:TextBox ID="txtMontoInicialAcuerdo" runat="server" CssClass="cob-input" placeholder="0.00"></asp:TextBox>
                        </div>
                        <div>
                            <label class="cob-label" for="<%= txtNumeroCuotas.ClientID %>">Número de cuotas</label>
                            <asp:TextBox ID="txtNumeroCuotas" runat="server" CssClass="cob-input" Text="3"></asp:TextBox>
                        </div>
                        <div>
                            <label class="cob-label" for="<%= txtFechaInicioAcuerdo.ClientID %>">Fecha de inicio</label>
                            <asp:TextBox ID="txtFechaInicioAcuerdo" runat="server" TextMode="Date" CssClass="cob-input"></asp:TextBox>
                        </div>
                    </div>
                </asp:Panel>

                <div class="cob-full">
                    <label class="cob-label" for="<%= txtObservacion.ClientID %>">Observación</label>
                    <asp:TextBox ID="txtObservacion" runat="server" TextMode="MultiLine" CssClass="cob-input" Rows="2" placeholder="Detalle del compromiso o condiciones acordadas"></asp:TextBox>
                </div>

                <div class="cob-full" style="display:flex;gap:10px;flex-wrap:wrap;align-items:center;">
                    <asp:Button ID="btnGuardar" runat="server" Text="Guardar promesa" CssClass="cob-btn" OnClick="btnGuardar_Click" />
                    <asp:Button ID="btnGuardarAcuerdo" runat="server" Text="Guardar acuerdo" CssClass="cob-btn" Visible="false" OnClick="btnGuardarAcuerdo_Click" />
                    <asp:Button ID="btnCancelarReprogramacion" runat="server" Text="Cancelar reprogramación" CssClass="cob-btn cob-btn-secondary" Visible="false" OnClick="btnCancelarReprogramacion_Click" CausesValidation="false" />
                    <asp:HiddenField ID="hfPromesaAnteriorId" runat="server" />
                </div>
            </div>
        </div>

        <div class="cob-simple-card">
            <asp:HiddenField ID="hfVistaCompromisos" runat="server" Value="TODAS" />
            <asp:HiddenField ID="hfFiltroPorVencer" runat="server" Value="" />
            <div class="comp-tabs">
                <div class="comp-tab-list" role="tablist" aria-label="Vistas de compromisos">
                    <asp:LinkButton ID="lnkVistaTodas" runat="server" CssClass="comp-tab is-active" CommandArgument="TODAS" OnClick="lnkVistaCompromisos_Click" CausesValidation="false">Todas</asp:LinkButton>
                    <asp:LinkButton ID="lnkVistaPromesas" runat="server" CssClass="comp-tab" CommandArgument="PROMESAS" OnClick="lnkVistaCompromisos_Click" CausesValidation="false">Promesas</asp:LinkButton>
                    <asp:LinkButton ID="lnkVistaAcuerdos" runat="server" CssClass="comp-tab" CommandArgument="ACUERDOS" OnClick="lnkVistaCompromisos_Click" CausesValidation="false">Acuerdos</asp:LinkButton>
                </div>
                <asp:Label ID="lblConteoRegistros" runat="server" CssClass="cob-card-tag" Text="0 registros" />
            </div>

            <div class="comp-filter-row" data-filtros-auto="1">
                <div>
                    <label class="cob-label" for="<%= ddlFiltroEstado.ClientID %>">Estado</label>
                    <asp:DropDownList ID="ddlFiltroEstado" runat="server" CssClass="cob-input">
                        <asp:ListItem Value="">Todos</asp:ListItem>
                        <asp:ListItem Value="VIGENTE">VIGENTE</asp:ListItem>
                        <asp:ListItem Value="PENDIENTE">PENDIENTE</asp:ListItem>
                        <asp:ListItem Value="ACTIVO">ACTIVO</asp:ListItem>
                        <asp:ListItem Value="CUMPLIDA">CUMPLIDA (Promesa)</asp:ListItem>
                        <asp:ListItem Value="CUMPLIDO">CUMPLIDO (Acuerdo)</asp:ListItem>
                        <asp:ListItem Value="INCUMPLIDA">INCUMPLIDA (Promesa)</asp:ListItem>
                        <asp:ListItem Value="INCUMPLIDO">INCUMPLIDO (Acuerdo)</asp:ListItem>
                        <asp:ListItem Value="REPROGRAMADA">REPROGRAMADA</asp:ListItem>
                    </asp:DropDownList>
                </div>
                <div>
                    <label class="cob-label" for="<%= txtFiltroDesde.ClientID %>">Fecha desde</label>
                    <asp:TextBox ID="txtFiltroDesde" runat="server" TextMode="Date" CssClass="cob-input"></asp:TextBox>
                </div>
                <div>
                    <label class="cob-label" for="<%= txtFiltroHasta.ClientID %>">Fecha hasta</label>
                    <asp:TextBox ID="txtFiltroHasta" runat="server" TextMode="Date" CssClass="cob-input"></asp:TextBox>
                </div>
                <div>
                    <asp:Button ID="btnFiltrarCompromisos" runat="server" Text="Filtrar" CssClass="cob-btn" OnClick="btnFiltrarCompromisos_Click" data-consultar-auto="1" CausesValidation="false" />
                </div>
                <div>
                    <asp:Button ID="btnLimpiarFiltros" runat="server" Text="Limpiar" CssClass="cob-btn cob-btn-secondary" OnClick="btnLimpiarFiltros_Click" CausesValidation="false" />
                </div>
            </div>

            <asp:Panel ID="pnlVistaTodas" runat="server">
                <div class="cob-table-wrap">
                    <asp:GridView ID="gvCompromisosTodos" runat="server" AutoGenerateColumns="False" CssClass="cob-grid" EmptyDataText="No existen compromisos con los filtros seleccionados." OnRowCommand="gvCompromisosTodos_RowCommand">
                        <Columns>
                            <asp:BoundField DataField="Cliente" HeaderText="Cliente" />
                            <asp:TemplateField HeaderText="Tipo">
                                <ItemTemplate>
                                    <span class='<%# Convert.ToString(Eval("TipoCompromiso")) == "ACUERDO" ? "comp-badge comp-badge-acuerdo" : "comp-badge comp-badge-promesa" %>'>
                                        <%# Convert.ToString(Eval("TipoCompromiso")) == "ACUERDO" ? "Acuerdo" : "Promesa" %>
                                    </span>
                                </ItemTemplate>
                            </asp:TemplateField>
                            <asp:BoundField DataField="NumeroDocumento" HeaderText="Documento" />
                            <asp:TemplateField HeaderText="Monto">
                                <ItemTemplate>
                                    <strong>$ <%# Convert.ToDecimal(Eval("Monto")).ToString("N2") %></strong>
                                    <%# string.IsNullOrEmpty(Convert.ToString(Eval("DetalleMonto"))) ? "" : "<div class='comp-subtext'>" + System.Web.HttpUtility.HtmlEncode(Convert.ToString(Eval("DetalleMonto"))) + "</div>" %>
                                </ItemTemplate>
                            </asp:TemplateField>
                            <asp:BoundField DataField="FechaCompromiso" HeaderText="Fecha / Inicio" DataFormatString="{0:dd/MM/yyyy}" />
                            <asp:TemplateField HeaderText="Estado">
                                <ItemTemplate>
                                    <span class='<%# ClaseEstadoCompromiso(Eval("Estado")) %>'><%# System.Web.HttpUtility.HtmlEncode(Convert.ToString(Eval("Estado"))) %></span>
                                </ItemTemplate>
                            </asp:TemplateField>
                            <asp:BoundField DataField="Observacion" HeaderText="Observación" />
                            <asp:TemplateField HeaderText="Acciones">
                                <ItemTemplate>
                                    <div class="comp-row-actions">
                                        <asp:LinkButton ID="lnkCumplidaTodo" runat="server" CssClass="comp-act-btn ok" Visible='<%# Convert.ToString(Eval("TipoCompromiso")) == "PROMESA" %>' CommandName="PromesaCumplida" CommandArgument='<%# Eval("IdOrigen") %>' ToolTip="Marcar promesa como cumplida" OnClientClick="return confirm('¿Confirmas marcar esta promesa como CUMPLIDA?');" CausesValidation="false">Cumplida</asp:LinkButton>
                                        <asp:LinkButton ID="lnkIncumplidaTodo" runat="server" CssClass="comp-act-btn bad" Visible='<%# Convert.ToString(Eval("TipoCompromiso")) == "PROMESA" %>' CommandName="PromesaIncumplida" CommandArgument='<%# Eval("IdOrigen") %>' ToolTip="Marcar promesa como incumplida" OnClientClick="return confirm('¿Confirmas marcar esta promesa como INCUMPLIDA?');" CausesValidation="false">Incumplida</asp:LinkButton>
                                        <asp:LinkButton ID="lnkReprogramarTodo" runat="server" CssClass="comp-act-btn" Visible='<%# Convert.ToString(Eval("TipoCompromiso")) == "PROMESA" %>' CommandName="PromesaReprogramar" CommandArgument='<%# Eval("IdOrigen") %>' ToolTip="Reprogramar promesa" CausesValidation="false">Reprogramar</asp:LinkButton>
                                        <asp:LinkButton ID="lnkVerCuotasTodo" runat="server" CssClass="comp-act-btn" Visible='<%# Convert.ToString(Eval("TipoCompromiso")) == "ACUERDO" %>' CommandName="AcuerdoVerCuotas" CommandArgument='<%# Eval("IdOrigen") %>' ToolTip="Consultar detalle y cuotas del acuerdo" CausesValidation="false">Ver cuotas</asp:LinkButton>
                                    </div>
                                </ItemTemplate>
                            </asp:TemplateField>
                        </Columns>
                    </asp:GridView>
                </div>
            </asp:Panel>

            <asp:Panel ID="pnlVistaPromesas" runat="server" Visible="false">
                <div class="cob-table-wrap">
                    <asp:GridView ID="gvPromesas" runat="server" AutoGenerateColumns="False" DataKeyNames="IdPromesa" CssClass="cob-grid" EmptyDataText="No hay promesas registradas." OnRowCommand="gvPromesas_RowCommand">
                        <Columns>
                            <asp:BoundField DataField="Cliente" HeaderText="Cliente" />
                            <asp:BoundField DataField="NumeroDocumento" HeaderText="Documento" />
                            <asp:BoundField DataField="FechaPromesa" HeaderText="Fecha promesa" DataFormatString="{0:dd/MM/yyyy}" />
                            <asp:BoundField DataField="MontoPrometido" HeaderText="Monto" DataFormatString="{0:N2}" />
                            <asp:TemplateField HeaderText="Estado">
                                <ItemTemplate>
                                    <span class='<%# ClaseEstadoCompromiso(Eval("Estado")) %>'><%# System.Web.HttpUtility.HtmlEncode(Convert.ToString(Eval("Estado"))) %></span>
                                </ItemTemplate>
                            </asp:TemplateField>
                            <asp:BoundField DataField="Observacion" HeaderText="Observación" />
                            <asp:ButtonField ButtonType="Button" CommandName="Cumplida" Text="Cumplida" />
                            <asp:ButtonField ButtonType="Button" CommandName="Incumplida" Text="Incumplida" />
                            <asp:ButtonField ButtonType="Button" CommandName="Reprogramar" Text="Reprogramar" />
                        </Columns>
                    </asp:GridView>
                </div>
            </asp:Panel>

            <asp:Panel ID="pnlVistaAcuerdos" runat="server" Visible="false">
                <div class="cob-table-wrap">
                    <asp:GridView ID="gvAcuerdos" runat="server" AutoGenerateColumns="False" DataKeyNames="IdAcuerdo" CssClass="cob-grid" EmptyDataText="No hay acuerdos registrados." OnRowCommand="gvAcuerdos_RowCommand">
                        <Columns>
                            <asp:BoundField DataField="Cliente" HeaderText="Cliente" />
                            <asp:BoundField DataField="NumeroDocumento" HeaderText="Documento" />
                            <asp:BoundField DataField="MontoTotal" HeaderText="Monto total" DataFormatString="{0:N2}" />
                            <asp:BoundField DataField="MontoInicial" HeaderText="Inicial" DataFormatString="{0:N2}" />
                            <asp:BoundField DataField="NumeroCuotas" HeaderText="Cuotas" />
                            <asp:BoundField DataField="FechaInicio" HeaderText="Inicio" DataFormatString="{0:dd/MM/yyyy}" />
                            <asp:TemplateField HeaderText="Estado">
                                <ItemTemplate>
                                    <span class='<%# ClaseEstadoCompromiso(Eval("Estado")) %>'><%# System.Web.HttpUtility.HtmlEncode(Convert.ToString(Eval("Estado"))) %></span>
                                </ItemTemplate>
                            </asp:TemplateField>
                            <asp:BoundField DataField="Observacion" HeaderText="Observación" />
                            <asp:ButtonField ButtonType="Button" CommandName="VerCuotas" Text="Ver cuotas" />
                        </Columns>
                    </asp:GridView>
                </div>
            </asp:Panel>
        </div>

        <asp:Panel ID="pnlDetalleAcuerdo" runat="server" CssClass="cob-simple-card" Visible="false">
            <div class="cob-card-head">
                <div>
                    <h2 class="cob-card-title"><asp:Label ID="lblCuotasTitulo" runat="server" Text="Cuotas del acuerdo seleccionado" /></h2>
                    <p class="cob-card-subtitle">Detalle del convenio, calendario de vencimientos y pagos aplicados.</p>
                </div>
                <asp:Button ID="btnCerrarDetalleAcuerdo" runat="server" Text="Cerrar detalle" CssClass="cob-btn cob-btn-secondary" OnClick="btnCerrarDetalleAcuerdo_Click" CausesValidation="false" />
            </div>
            <div class="comp-agreement-meta">
                <div><small>Cliente</small><strong><asp:Label ID="lblDetAcuerdoCliente" runat="server" Text="-" /></strong></div>
                <div><small>Documento / Monto total</small><strong><asp:Label ID="lblDetAcuerdoMonto" runat="server" Text="-" /></strong></div>
                <div><small>Anticipo / Cuotas</small><strong><asp:Label ID="lblDetAcuerdoCondicion" runat="server" Text="-" /></strong></div>
                <div><small>Estado / Observación</small><strong><asp:Label ID="lblDetAcuerdoEstado" runat="server" Text="-" /></strong></div>
            </div>
            <div class="cob-table-wrap">
                <asp:GridView ID="gvCuotas" runat="server" AutoGenerateColumns="False" CssClass="cob-grid" EmptyDataText="No existen cuotas registradas para este acuerdo.">
                    <Columns>
                        <asp:BoundField DataField="NumeroCuota" HeaderText="Cuota" />
                        <asp:BoundField DataField="FechaVencimiento" HeaderText="Vencimiento" DataFormatString="{0:dd/MM/yyyy}" />
                        <asp:BoundField DataField="MontoCuota" HeaderText="Valor cuota" DataFormatString="{0:N2}" />
                        <asp:BoundField DataField="PagoRecibido" HeaderText="Pago recibido" DataFormatString="{0:N2}" />
                        <asp:TemplateField HeaderText="Estado">
                            <ItemTemplate>
                                <span class='<%# ClaseEstadoCompromiso(Eval("Estado")) %>'><%# System.Web.HttpUtility.HtmlEncode(Convert.ToString(Eval("Estado"))) %></span>
                            </ItemTemplate>
                        </asp:TemplateField>
                        <asp:BoundField DataField="FechaPago" HeaderText="Fecha pago" DataFormatString="{0:dd/MM/yyyy}" NullDisplayText="-" />
                    </Columns>
                </asp:GridView>
            </div>
        </asp:Panel>
    </div>
</asp:Content>
