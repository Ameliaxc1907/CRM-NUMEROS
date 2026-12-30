<%@ Page Title="Contabilidad – Pagos de Liquidaciones" MasterPageFile="~/Site1.Master" Language="C#" AutoEventWireup="true" CodeBehind="ContabilidadPagosLiquidaciones.aspx.cs" Inherits="AspxMvc.GestionTributaria.ContabilidadPagosLiquidaciones" %>

<asp:Content ID="HeadContent" ContentPlaceHolderID="head" runat="server">
    <style>
        .conta-liq-wrap { max-width: 1380px; margin: 0 auto; padding: 14px 16px 48px; font-family: 'Segoe UI', -apple-system, BlinkMacSystemFont, sans-serif; color: #0f172a; }
        .cl-card { background: #ffffff; border: 1px solid #e2e8f0; border-radius: 12px; padding: 20px 24px; margin-bottom: 18px; box-shadow: 0 1px 4px rgba(15, 23, 42, 0.04); }

        /* Encabezado */
        .cl-header-card { padding: 16px 22px; }
        .cl-header { display: flex; justify-content: space-between; align-items: center; flex-wrap: nowrap; gap: 20px; }
        .cl-header-title-wrap { display: flex; align-items: center; gap: 12px; min-width: 0; }
        .cl-header-icon { width: 40px; height: 40px; border-radius: 10px; background: #eff6ff; border: 1px solid #dbeafe; color: #1e3a8a; display: inline-flex; align-items: center; justify-content: center; flex-shrink: 0; }
        .cl-header h1 { margin: 0; font-size: 19px; font-weight: 700; color: #1e3a8a; letter-spacing: -0.01em; line-height: 1.25; }
        .cl-header-desc { margin: 3px 0 0; color: #64748b; font-size: 12.5px; line-height: 1.4; }
        .cl-header-actions { display: flex; flex-direction: row; gap: 12px; align-items: flex-end; flex-wrap: nowrap; flex-shrink: 0; }
        .cl-filter-field { display: flex; flex-direction: column; gap: 5px; margin: 0; }
        .cl-filter-label { display: block; font-size: 12px; font-weight: 600; color: #475569; text-transform: none !important; letter-spacing: normal !important; line-height: 1.2; margin: 0 !important; padding: 0 !important; }
        .cl-filter-select { width: 230px !important; height: 38px !important; min-height: 38px !important; padding: 6px 12px !important; margin: 0 !important; border: 1px solid #cbd5e1 !important; border-radius: 8px !important; background-color: #ffffff !important; font-size: 13px; font-weight: 500; color: #0f172a; box-shadow: 0 1px 2px rgba(15, 23, 42, 0.04) !important; box-sizing: border-box; cursor: pointer; transition: border-color .15s, box-shadow .15s; }
        .cl-filter-select:hover { border-color: #94a3b8 !important; }
        .cl-filter-select:focus { outline: none; border-color: #1d4ed8 !important; box-shadow: 0 0 0 3px rgba(29, 78, 216, 0.12) !important; }

        /* Botones */
        .cl-btn { padding: 8px 14px; border-radius: 8px; border: 1px solid #cbd5e1; background: #ffffff; color: #1e293b; font-weight: 600; font-size: 12.5px; cursor: pointer; text-decoration: none; display: inline-flex; align-items: center; justify-content: center; gap: 6px; line-height: 1.2; min-height: 36px; transition: background-color .15s, border-color .15s, box-shadow .15s; box-sizing: border-box; }
        .cl-btn:hover { background: #f8fafc; border-color: #94a3b8; }
        .cl-btn-refresh { width: auto !important; height: 38px !important; min-height: 38px !important; margin: 0 !important; padding: 0 16px 0 36px !important; white-space: nowrap; background-image: url("data:image/svg+xml,%3Csvg xmlns='http://www.w3.org/2000/svg' width='15' height='15' viewBox='0 0 24 24' fill='none' stroke='%231e3a8a' stroke-width='2.2' stroke-linecap='round' stroke-linejoin='round'%3E%3Cpolyline points='23 4 23 10 17 10'/%3E%3Cpolyline points='1 20 1 14 7 14'/%3E%3Cpath d='M3.51 9a9 9 0 0 1 14.85-3.36L23 10M1 14l4.64 4.36A9 9 0 0 0 20.49 15'/%3E%3C/svg%3E"); background-repeat: no-repeat; background-position: 12px center; color: #1e3a8a; border: 1px solid #bfdbfe !important; background-color: #f8fafc; box-shadow: 0 1px 2px rgba(15, 23, 42, 0.04); }
        .cl-btn-refresh:hover { background-color: #eff6ff; border-color: #93c5fd !important; }
        .cl-btn-refresh:focus { outline: none; box-shadow: 0 0 0 3px rgba(29, 78, 216, 0.14); }
        .cl-btn-primary { background: #1d4ed8; border-color: #1d4ed8; color: #ffffff; }
        .cl-btn-primary:hover { background: #1e40af; border-color: #1e40af; }
        .cl-btn-success { background: #0f766e; border-color: #0f766e; color: #ffffff; }
        .cl-btn-success:hover { background: #115e59; border-color: #115e59; }
        .cl-btn-warn { background: #b45309; border-color: #b45309; color: #ffffff; }
        .cl-btn-warn:hover { background: #92400e; border-color: #92400e; }
        .cl-btn-danger { background: #dc2626; border-color: #dc2626; color: #ffffff; }
        .cl-btn-danger:hover { background: #b91c1c; border-color: #b91c1c; }

        /* Avisos */
        .cl-notice { display: flex; align-items: flex-start; gap: 12px; background: #fffbeb; border: 1px solid #fde68a; border-left: 4px solid #d97706; color: #78350f; padding: 12px 16px; border-radius: 10px; margin-bottom: 18px; font-size: 12.5px; line-height: 1.5; }
        .cl-notice-icon { color: #d97706; flex-shrink: 0; margin-top: 2px; }
        .cl-notice code { background: rgba(217, 119, 6, 0.12); color: #92400e; padding: 1px 5px; border-radius: 4px; font-size: 11.5px; font-weight: 600; }
        .cl-notice-highlight { font-weight: 700; color: #92400e; }
        .cl-msg-ok { display: block; background: #ecfdf5; border: 1px solid #86efac; border-left: 4px solid #16a34a; color: #166534; padding: 11px 16px; border-radius: 10px; font-weight: 600; font-size: 13px; margin-bottom: 16px; }
        .cl-msg-err { display: block; background: #fef2f2; border: 1px solid #fca5a5; border-left: 4px solid #dc2626; color: #991b1b; padding: 11px 16px; border-radius: 10px; font-weight: 600; font-size: 13px; margin-bottom: 16px; }
        .cl-msg-warn { background: #fffbeb; border: 1px solid #fde68a; border-left: 4px solid #d97706; color: #78350f; padding: 11px 16px; border-radius: 10px; font-weight: 600; font-size: 13px; margin-bottom: 16px; }

        /* Tabla ERP */
        .cl-table-card { padding: 0; overflow: hidden; }
        .cl-table-scroll { overflow-x: auto; width: 100%; }
        .cl-grid { width: 100%; border-collapse: collapse; font-size: 12.5px; min-width: 980px; }
        .cl-grid th { background: #f1f5f9; color: #334155; text-transform: uppercase; font-size: 11px; font-weight: 700; letter-spacing: 0.03em; padding: 12px 12px; text-align: left; border-bottom: 1px solid #cbd5e1; white-space: nowrap; }
        .cl-grid td { padding: 12px 12px; border-bottom: 1px solid #f1f5f9; vertical-align: middle; color: #1e293b; }
        .cl-grid tbody tr:hover { background-color: #f8fafc; }
        .cl-grid tbody tr:last-child td { border-bottom: none; }
        .cl-col-num { text-align: right !important; font-variant-numeric: tabular-nums; white-space: nowrap; }
        .cl-col-center { text-align: center !important; white-space: nowrap; }
        .cl-id-pill { display: inline-block; padding: 2px 8px; border-radius: 6px; background: #f1f5f9; color: #334155; font-weight: 700; font-size: 12px; font-variant-numeric: tabular-nums; }
        .cl-proc-code { display: inline-block; padding: 2px 8px; border-radius: 6px; background: #eff6ff; color: #1e40af; font-weight: 600; font-size: 11.5px; white-space: nowrap; }
        .cl-benef-name { font-weight: 600; color: #0f172a; max-width: 240px; white-space: normal; word-break: normal; overflow-wrap: break-word; line-height: 1.35; }
        .cl-ruc { font-variant-numeric: tabular-nums; color: #475569; white-space: nowrap; }
        .cl-srv-wrap { max-width: 220px; }
        .cl-srv-id { display: inline-block; padding: 1px 6px; border-radius: 5px; background: #e2e8f0; color: #1e293b; font-weight: 700; font-size: 11px; margin-right: 4px; }
        .cl-srv-desc { font-size: 11.5px; color: #475569; line-height: 1.35; display: inline; }
        .cl-ver-pill { display: inline-block; padding: 2px 7px; border-radius: 6px; background: #f8fafc; border: 1px solid #e2e8f0; color: #475569; font-weight: 600; font-size: 11px; }
        .cl-monto-val { font-weight: 700; color: #0f172a; font-size: 13px; font-variant-numeric: tabular-nums; white-space: nowrap; }
        .cl-bank-name { font-weight: 600; color: #0f172a; font-size: 12px; white-space: nowrap; }
        .cl-bank-sub { font-size: 11.5px; color: #64748b; margin-top: 2px; font-variant-numeric: tabular-nums; white-space: nowrap; }

        /* Badges de Estado Contabilidad */
        .cl-badge { display: inline-flex; align-items: center; padding: 3px 9px; border-radius: 999px; font-size: 11px; font-weight: 700; letter-spacing: 0.02em; background: #e0f2fe; color: #0369a1; border: 1px solid #bae6fd; white-space: nowrap; }
        .cl-badge[data-estado="PAGO_PENDIENTE"] { background: #fef3c7; color: #92400e; border-color: #fde68a; }
        .cl-badge[data-estado="PAGO_EN_REVISION"] { background: #e0f2fe; color: #0369a1; border-color: #bae6fd; }
        .cl-badge[data-estado="PAGO_OBSERVADO"] { background: #ffedd5; color: #9a3412; border-color: #fed7aa; }
        .cl-badge[data-estado="PAGO_AUTORIZADO"] { background: #dbeafe; color: #1e40af; border-color: #bfdbfe; }
        .cl-badge[data-estado="TRANSFERENCIA_EN_PROCESO"] { background: #ede9fe; color: #5b21b6; border-color: #ddd6fe; }
        .cl-badge[data-estado="TRANSFERENCIA_FALLIDA"] { background: #fee2e2; color: #991b1b; border-color: #fecaca; }
        .cl-badge[data-estado="TRANSFERENCIA_REALIZADA"] { background: #dcfce7; color: #166534; border-color: #bbf7d0; }
        .cl-flow-sub { font-size: 11px; color: #64748b; margin-top: 4px; }

        /* Panel de Detalle */
        .cl-detail-card { border-top: 3px solid #1e3a8a; }
        .cl-detail-header { display: flex; justify-content: space-between; align-items: flex-start; flex-wrap: wrap; gap: 14px; border-bottom: 1px solid #e2e8f0; padding-bottom: 16px; margin-bottom: 18px; }
        .cl-detail-title { margin: 0; font-size: 17px; font-weight: 700; color: #1e3a8a; line-height: 1.35; }
        .cl-detail-bank-box { display: inline-flex; align-items: center; gap: 8px; margin-top: 10px; padding: 8px 12px; background: #f8fafc; border: 1px solid #e2e8f0; border-radius: 8px; font-size: 12.5px; color: #334155; font-weight: 500; }
        .cl-detail-actions { display: flex; gap: 8px; flex-wrap: wrap; align-items: center; }

        .cl-input { width: 100%; padding: 8px 11px; border: 1px solid #cbd5e1; border-radius: 8px; font-size: 13px; box-sizing: border-box; color: #0f172a; background: #fff; min-height: 38px; transition: border-color .15s, box-shadow .15s; }
        .cl-input:focus { outline: none; border-color: #1d4ed8; box-shadow: 0 0 0 3px rgba(29, 78, 216, 0.12); }
        .cl-obs-section { background: #f8fafc; border: 1px solid #e2e8f0; border-radius: 10px; padding: 14px 16px; margin-bottom: 18px; }
        .cl-field-label { display: block; font-weight: 600; font-size: 12px; color: #334155; margin-bottom: 6px; }
        .cl-obs-row { display: grid; grid-template-columns: minmax(280px, 1.3fr) auto; gap: 12px; align-items: end; }
        .cl-obs-buttons { display: flex; gap: 8px; flex-wrap: wrap; }

        .cl-transfer-box { background: #f0fdfa; border: 1px solid #99f6e4; border-radius: 10px; padding: 16px 18px; margin-bottom: 18px; }
        .cl-transfer-title { margin: 0 0 12px; font-size: 14px; font-weight: 700; color: #0f766e; display: flex; align-items: center; gap: 8px; }
        .cl-form-grid { display: grid; grid-template-columns: repeat(3, minmax(0, 1fr)); gap: 14px; }

        /* Historial de Intentos */
        .cl-history-wrap { margin-top: 20px; border-top: 1px solid #e2e8f0; padding-top: 16px; }
        .cl-history-title { margin: 0 0 10px; font-size: 13.5px; font-weight: 700; color: #334155; display: flex; align-items: center; gap: 7px; }
        .cl-empty-state { display: flex; flex-direction: column; align-items: center; justify-content: center; gap: 8px; padding: 26px 16px; background: #f8fafc; border: 1px dashed #cbd5e1; border-radius: 10px; color: #64748b; font-size: 13px; font-weight: 500; text-align: center; }
        .cl-res-badge { display: inline-block; padding: 2px 8px; border-radius: 999px; font-size: 11px; font-weight: 700; background: #f1f5f9; color: #334155; }
        .cl-res-badge[data-resultado="EXITOSA"] { background: #dcfce7; color: #166534; }
        .cl-res-badge[data-resultado="FALLIDA"] { background: #fee2e2; color: #991b1b; }
        .cl-res-badge[data-resultado="EN_PROCESO"] { background: #e0f2fe; color: #0369a1; }

        @media (max-width: 980px) {
            .cl-header { flex-wrap: wrap; }
            .cl-header-actions { width: 100%; justify-content: flex-start; flex-wrap: wrap; }
            .cl-obs-row { grid-template-columns: 1fr; }
            .cl-form-grid { grid-template-columns: repeat(2, minmax(0, 1fr)); }
        }
        @media (max-width: 640px) {
            .conta-liq-wrap { padding: 10px 8px 32px; }
            .cl-card { padding: 14px 14px; }
            .cl-form-grid { grid-template-columns: 1fr; }
            .cl-filter-field { width: 100%; }
            .cl-filter-select { width: 100% !important; }
        }
    </style>
</asp:Content>

<asp:Content ID="BodyContent" ContentPlaceHolderID="MainContent" runat="server">
    <div class="conta-liq-wrap">
        <div class="cl-card cl-header-card">
            <div class="cl-header">
                <div class="cl-header-title-wrap">
                    <span class="cl-header-icon" aria-hidden="true">
                        <svg width="20" height="20" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round">
                            <rect x="2" y="5" width="20" height="14" rx="2"></rect>
                            <line x1="2" y1="10" x2="22" y2="10"></line>
                        </svg>
                    </span>
                    <div>
                        <h1>Contabilidad – Pagos de Liquidaciones</h1>
                        <p class="cl-header-desc">Gestión y seguimiento de instrucciones de pago provenientes de liquidaciones aprobadas.</p>
                    </div>
                </div>
                <div class="cl-header-actions">
                    <div class="cl-filter-field">
                        <label class="cl-filter-label" for="<%= ddlFiltroEstado.ClientID %>">Filtrar por estado</label>
                        <asp:DropDownList ID="ddlFiltroEstado" runat="server" CssClass="cl-filter-select" AutoPostBack="true" OnSelectedIndexChanged="ddlFiltroEstado_SelectedIndexChanged">
                            <asp:ListItem Text="Todos los estados" Value="" />
                            <asp:ListItem Text="Pago Pendiente" Value="PAGO_PENDIENTE" />
                            <asp:ListItem Text="En Revisión" Value="PAGO_EN_REVISION" />
                            <asp:ListItem Text="Pago Observado" Value="PAGO_OBSERVADO" />
                            <asp:ListItem Text="Pago Autorizado" Value="PAGO_AUTORIZADO" />
                            <asp:ListItem Text="Transferencia Fallida" Value="TRANSFERENCIA_FALLIDA" />
                            <asp:ListItem Text="Transferencia Realizada" Value="TRANSFERENCIA_REALIZADA" />
                        </asp:DropDownList>
                    </div>
                    <asp:Button ID="btnActualizar" runat="server" Text="Actualizar" CssClass="cl-btn cl-btn-refresh" CausesValidation="false" OnClick="btnActualizar_Click" />
                </div>
            </div>
        </div>

        <asp:Panel ID="pnlAlertaContableConfig" runat="server" CssClass="cl-notice">
            <span class="cl-notice-icon" aria-hidden="true">
                <svg width="18" height="18" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round">
                    <circle cx="12" cy="12" r="10"></circle>
                    <line x1="12" y1="16" x2="12" y2="12"></line>
                    <line x1="12" y1="8" x2="12.01" y2="8"></line>
                </svg>
            </span>
            <div>
                <span class="cl-notice-highlight">Aviso contable:</span> Al confirmar la transferencia se valida la regla <code>DEVOLUCION_IVA_PAGO_CLIENTE</code> en <code>CONTCONFIGASIENTOS</code> antes de cerrar el flujo como <strong>FINALIZADO</strong> y almacenar el comprobante en Cliente 360. <asp:Label ID="lblDetalleConfigContable" runat="server" />
            </div>
        </asp:Panel>

        <asp:Panel ID="pnlEsquemaFaltante" runat="server" Visible="false" CssClass="cl-msg-warn">
            Las tablas del flujo post-liquidación aún no han sido creadas. Solicite al DBA ejecutar <code>db/20261126_004_flujo_post_liquidacion_iva.sql</code>.
        </asp:Panel>

        <asp:Label ID="lblMensaje" runat="server" Visible="false" />

        <div class="cl-card cl-table-card">
            <div class="cl-table-scroll">
                <asp:GridView ID="gvInstrucciones" runat="server" CssClass="cl-grid" AutoGenerateColumns="false" GridLines="None"
                    OnRowCommand="gvInstrucciones_RowCommand">
                    <EmptyDataTemplate>
                        <div class="cl-empty-state" style="margin:16px;">
                            <svg width="26" height="26" viewBox="0 0 24 24" fill="none" stroke="#94a3b8" stroke-width="1.8" stroke-linecap="round" stroke-linejoin="round">
                                <path d="M14 2H6a2 2 0 0 0-2 2v16a2 2 0 0 0 2 2h12a2 2 0 0 0 2-2V8z"></path>
                                <polyline points="14 2 14 8 20 8"></polyline>
                            </svg>
                            <span>No existen instrucciones de pago pendientes o registradas.</span>
                        </div>
                    </EmptyDataTemplate>
                    <Columns>
                        <asp:TemplateField HeaderText="N.º">
                            <ItemTemplate>
                                <span class="cl-id-pill">#<%# Eval("InstruccionId") %></span>
                            </ItemTemplate>
                        </asp:TemplateField>
                        <asp:TemplateField HeaderText="Referencia">
                            <ItemTemplate>
                                <span class="cl-proc-code"><%# Eval("Proceso") %></span>
                            </ItemTemplate>
                        </asp:TemplateField>
                        <asp:TemplateField HeaderText="Cliente / Beneficiario">
                            <ItemTemplate>
                                <div class="cl-benef-name"><%# Eval("BeneficiarioNombre") %></div>
                            </ItemTemplate>
                        </asp:TemplateField>
                        <asp:TemplateField HeaderText="Identificación">
                            <ItemTemplate>
                                <span class="cl-ruc"><%# Eval("BeneficiarioRucCedula") %></span>
                            </ItemTemplate>
                        </asp:TemplateField>
                        <asp:TemplateField HeaderText="Servicio">
                            <ItemTemplate>
                                <div class="cl-srv-wrap">
                                    <span class="cl-srv-id"><%# Eval("ServicioId") %></span>
                                    <span class="cl-srv-desc"><%# Eval("ServicioDescripcion") %></span>
                                </div>
                            </ItemTemplate>
                        </asp:TemplateField>
                        <asp:TemplateField HeaderText="Valor a Pagar" HeaderStyle-CssClass="cl-col-num" ItemStyle-CssClass="cl-col-num">
                            <ItemTemplate>
                                <span class="cl-monto-val">USD <%# Eval("MontoNetoTransferir", "{0:N2}") %></span>
                            </ItemTemplate>
                        </asp:TemplateField>
                        <asp:TemplateField HeaderText="Cuenta Bancaria">
                            <ItemTemplate>
                                <div class="cl-bank-name"><%# Eval("BancoDestino") %></div>
                                <div class="cl-bank-sub"><%# Eval("TipoCuentaDestino") %> · <%# Eval("NumeroCuentaDestino") %></div>
                            </ItemTemplate>
                        </asp:TemplateField>
                        <asp:TemplateField HeaderText="Estado del Pago">
                            <ItemTemplate>
                                <span class="cl-badge" data-estado='<%# Eval("EstadoContabilidad") %>'><%# FormatearEstadoPago(Eval("EstadoContabilidad")) %></span>
                                <div class="cl-flow-sub"><%# FormatearEstadoFlujo(Eval("EstadoLiquidacion")) %></div>
                            </ItemTemplate>
                        </asp:TemplateField>
                        <asp:TemplateField HeaderText="Asiento Contable">
                            <ItemTemplate>
                                <%# Convert.ToInt32(Eval("IdAsientoContable")) > 0
                                    ? "<span class='cl-badge' data-estado='TRANSFERENCIA_REALIZADA'>Contabilizado #" + Server.HtmlEncode(Convert.ToString(Eval("IdAsientoContable"))) + "</span>"
                                    : "<span class='cl-badge' data-estado='PAGO_PENDIENTE'>Sin asiento</span>" %>
                            </ItemTemplate>
                        </asp:TemplateField>
                        <asp:TemplateField HeaderText="Acciones" HeaderStyle-CssClass="cl-col-center" ItemStyle-CssClass="cl-col-center">
                            <ItemTemplate>
                                <asp:LinkButton runat="server" Text="Gestionar Pago" CssClass="cl-btn cl-btn-primary" CausesValidation="false"
                                    CommandName="GestionarPago" CommandArgument='<%# Eval("InstruccionId") %>' />
                            </ItemTemplate>
                        </asp:TemplateField>
                    </Columns>
                </asp:GridView>
            </div>
        </div>

        <asp:Panel ID="pnlDetalleInstruccion" runat="server" Visible="false" CssClass="cl-card cl-detail-card">
            <asp:HiddenField ID="hfInstruccionId" runat="server" />
            <asp:HiddenField ID="hfFlujoId" runat="server" />
            <div class="cl-detail-header">
                <div>
                    <h2 class="cl-detail-title"><asp:Label ID="lblDetalleTitulo" runat="server" /></h2>
                    <div class="cl-detail-bank-box">
                        <svg width="15" height="15" viewBox="0 0 24 24" fill="none" stroke="#1e3a8a" stroke-width="2" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true">
                            <path d="M3 21h18"></path>
                            <path d="M3 10h18"></path>
                            <path d="M5 6l7-3 7 3"></path>
                            <path d="M4 10v11"></path>
                            <path d="M20 10v11"></path>
                            <path d="M8 14v3"></path>
                            <path d="M12 14v3"></path>
                            <path d="M16 14v3"></path>
                        </svg>
                        <asp:Label ID="lblDetalleCuenta" runat="server" />
                    </div>
                </div>
                <div class="cl-detail-actions">
                    <asp:HyperLink ID="hlVerPdfLiq" runat="server" Target="_blank" CssClass="cl-btn" Text="Ver PDF Liquidación" />
                    <asp:Button ID="btnCerrarDetalle" runat="server" Text="Cerrar" CssClass="cl-btn" CausesValidation="false" OnClick="btnCerrarDetalle_Click" />
                </div>
            </div>

            <div class="cl-obs-section">
                <div class="cl-obs-row">
                    <div>
                        <label class="cl-field-label" for="<%= txtObservacionContable.ClientID %>">Observación / Motivo (para Revisión, Observado o Fallo)</label>
                        <asp:TextBox ID="txtObservacionContable" runat="server" CssClass="cl-input" MaxLength="900" placeholder="Detalle validación, inconsistencia bancaria o motivo de fallo" />
                    </div>
                    <div class="cl-obs-buttons">
                        <asp:Button ID="btnMarcarRevision" runat="server" Text="Poner en Revisión" CssClass="cl-btn" CausesValidation="false" OnClick="btnMarcarRevision_Click" />
                        <asp:Button ID="btnObservarPago" runat="server" Text="Observar Pago" CssClass="cl-btn cl-btn-warn" CausesValidation="false" OnClick="btnObservarPago_Click" />
                        <asp:Button ID="btnAutorizarPago" runat="server" Text="Autorizar Pago" CssClass="cl-btn cl-btn-primary" CausesValidation="false" OnClick="btnAutorizarPago_Click" />
                        <asp:Button ID="btnRegistrarFallo" runat="server" Text="Registrar Transferencia Fallida" CssClass="cl-btn cl-btn-danger" CausesValidation="false" OnClick="btnRegistrarFallo_Click" />
                    </div>
                </div>
            </div>

            <asp:Panel ID="pnlConfirmarTransferencia" runat="server" CssClass="cl-transfer-box">
                <h3 class="cl-transfer-title">
                    <svg width="17" height="17" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2.2" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true">
                        <polyline points="20 6 9 17 4 12"></polyline>
                    </svg>
                    Confirmar Transferencia Realizada y Cerrar Proceso (FINALIZADO)
                </h3>
                <div class="cl-form-grid">
                    <div>
                        <label class="cl-field-label">Banco pagador (Números):</label>
                        <asp:DropDownList ID="ddlBancoPagador" runat="server" CssClass="cl-input" />
                    </div>
                    <div>
                        <label class="cl-field-label">Referencia / Comprobante:</label>
                        <asp:TextBox ID="txtReferenciaTransferencia" runat="server" CssClass="cl-input" MaxLength="100" />
                    </div>
                    <div>
                        <label class="cl-field-label">Fecha transferencia:</label>
                        <asp:TextBox ID="txtFechaTransferencia" runat="server" CssClass="cl-input" TextMode="Date" />
                    </div>
                    <div>
                        <label class="cl-field-label">Monto transferido (USD exacto):</label>
                        <asp:TextBox ID="txtMontoConfirmado" runat="server" CssClass="cl-input" />
                    </div>
                    <div style="grid-column:span 2;">
                        <label class="cl-field-label">Comprobante bancario obligatorio:</label>
                        <asp:FileUpload ID="fuComprobanteTransferencia" runat="server" CssClass="cl-input" />
                    </div>
                </div>
                <div style="margin-top:14px;">
                    <asp:Button ID="btnConfirmarTransferencia" runat="server" Text="Confirmar Transferencia Realizada y Finalizar" CssClass="cl-btn cl-btn-success" CausesValidation="false" OnClick="btnConfirmarTransferencia_Click" />
                </div>
            </asp:Panel>

            <div class="cl-history-wrap">
                <h4 class="cl-history-title">
                    <svg width="15" height="15" viewBox="0 0 24 24" fill="none" stroke="#475569" stroke-width="2" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true">
                        <circle cx="12" cy="12" r="10"></circle>
                        <polyline points="12 6 12 12 16 14"></polyline>
                    </svg>
                    Intentos de Transferencia
                </h4>
                <div class="cl-table-scroll">
                    <asp:GridView ID="gvIntentos" runat="server" CssClass="cl-grid" AutoGenerateColumns="false" GridLines="None">
                        <EmptyDataTemplate>
                            <div class="cl-empty-state">
                                <svg width="24" height="24" viewBox="0 0 24 24" fill="none" stroke="#94a3b8" stroke-width="1.8" stroke-linecap="round" stroke-linejoin="round">
                                    <circle cx="12" cy="12" r="10"></circle>
                                    <polyline points="12 6 12 12 16 14"></polyline>
                                </svg>
                                <span>No hay intentos de transferencia registrados.</span>
                            </div>
                        </EmptyDataTemplate>
                        <Columns>
                            <asp:BoundField DataField="NumeroIntento" HeaderText="Intento #" />
                            <asp:TemplateField HeaderText="Resultado">
                                <ItemTemplate>
                                    <span class="cl-res-badge" data-resultado='<%# Eval("Resultado") %>'><%# Eval("Resultado") %></span>
                                </ItemTemplate>
                            </asp:TemplateField>
                            <asp:BoundField DataField="BancoPagador" HeaderText="Banco Pagador" />
                            <asp:BoundField DataField="Referencia" HeaderText="Referencia" />
                            <asp:BoundField DataField="MontoIntentado" HeaderText="Monto" DataFormatString="{0:N2}" HeaderStyle-CssClass="cl-col-num" ItemStyle-CssClass="cl-col-num" />
                            <asp:BoundField DataField="FechaOperacion" HeaderText="Fecha" DataFormatString="{0:dd/MM/yyyy HH:mm}" />
                            <asp:BoundField DataField="MotivoFallo" HeaderText="Detalle / Motivo" />
                            <asp:BoundField DataField="UsuarioNombre" HeaderText="Usuario" />
                        </Columns>
                    </asp:GridView>
                </div>
            </div>
        </asp:Panel>
    </div>
    <script runat="server">
        protected string FormatearEstadoPago(object estadoObj)
        {
            string estado = Convert.ToString(estadoObj ?? string.Empty).Trim().ToUpperInvariant();
            switch (estado)
            {
                case "PAGO_PENDIENTE": return "Pago pendiente";
                case "PAGO_AUTORIZADO": return "Pago autorizado";
                case "PAGO_EN_REVISION":
                case "EN_REVISION": return "En revisión";
                case "PAGO_OBSERVADO":
                case "OBSERVADO": return "Pago observado";
                case "TRANSFERENCIA_EN_PROCESO": return "Transferencia en proceso";
                case "TRANSFERENCIA_FALLIDA": return "Transferencia fallida";
                case "TRANSFERENCIA_REALIZADA": return "Transferencia realizada";
                case "FINALIZADO": return "Proceso finalizado";
                default: return Convert.ToString(estadoObj ?? string.Empty);
            }
        }

        protected string FormatearEstadoFlujo(object estadoObj)
        {
            string estado = Convert.ToString(estadoObj ?? string.Empty).Trim().ToUpperInvariant();
            switch (estado)
            {
                case "CRUCE_AUTORIZADO": return "Cruce de saldos autorizado";
                case "FINALIZADO": return "Proceso finalizado";
                case "ACEPTADA_CLIENTE": return "Aceptada por cliente";
                default: return Convert.ToString(estadoObj ?? string.Empty);
            }
        }
    </script>
</asp:Content>
