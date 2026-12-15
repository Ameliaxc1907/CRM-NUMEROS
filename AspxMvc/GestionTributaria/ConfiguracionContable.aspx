<%@ Page Title="Configuración Contable" MasterPageFile="~/Site1.Master" Language="C#" AutoEventWireup="true" CodeBehind="ConfiguracionContable.aspx.cs" Inherits="AspxMvc.GestionTributaria.ConfiguracionContable" MaintainScrollPositionOnPostback="true" ResponseEncoding="utf-8" %>

<asp:Content ID="HeadContent" ContentPlaceHolderID="head" runat="server">
    <script src="https://cdn.jsdelivr.net/npm/sweetalert2@11"></script>
    <style>
        .swal2-container { z-index: 20000 !important; }

        .cc-scope {
            max-width: 1420px;
            margin: 0 auto;
            padding: 14px 16px 48px;
            font-family: 'Segoe UI', -apple-system, BlinkMacSystemFont, sans-serif;
            color: #0f172a;
            box-sizing: border-box;
        }
        .cc-scope *, .cc-scope *::before, .cc-scope *::after { box-sizing: border-box; }
        .cc-scope button, .cc-scope input, .cc-scope select {
            background-image: none;
            box-shadow: none;
            text-shadow: none;
        }

        .cc-card {
            background: #ffffff;
            border: 1px solid #e2e8f0;
            border-radius: 12px;
            padding: 18px 22px;
            margin-bottom: 16px;
            box-shadow: 0 1px 4px rgba(15, 23, 42, 0.04);
            position: relative;
        }
        .cc-card-header { z-index: 45; }
        .cc-card-filters { z-index: 35; }
        .cc-card-table { z-index: 20; padding: 0; overflow: hidden; }
        .cc-card-log { z-index: 15; }

        /* Encabezado */
        .cc-header { display: flex; justify-content: space-between; align-items: center; gap: 16px; flex-wrap: wrap; }
        .cc-header-title-wrap { display: flex; align-items: center; gap: 12px; min-width: 0; }
        .cc-header-icon {
            width: 42px; height: 42px; border-radius: 10px;
            background: #eff6ff; border: 1px solid #dbeafe; color: #1e3a8a;
            display: inline-flex; align-items: center; justify-content: center; flex-shrink: 0;
        }
        .cc-header h1 { margin: 0; font-size: 19px; font-weight: 700; color: #1e3a8a; letter-spacing: -0.01em; line-height: 1.25; }
        .cc-header-desc { margin: 3px 0 0; color: #64748b; font-size: 12.5px; line-height: 1.4; }
        .cc-header-meta { font-size: 12px; color: #475569; background: #f8fafc; border: 1px solid #e2e8f0; border-radius: 8px; padding: 7px 12px; }

        /* KPIs */
        .cc-kpi-grid {
            display: grid;
            grid-template-columns: repeat(5, minmax(150px, 1fr));
            gap: 12px;
            margin-bottom: 16px;
        }
        .cc-kpi {
            background: #ffffff;
            border: 1px solid #e2e8f0;
            border-radius: 11px;
            padding: 14px 16px;
            border-left: 4px solid #cbd5e1;
            box-shadow: 0 1px 3px rgba(15, 23, 42, 0.04);
        }
        .cc-kpi-label { font-size: 11.5px; font-weight: 700; text-transform: uppercase; letter-spacing: 0.03em; color: #64748b; margin-bottom: 6px; }
        .cc-kpi-val { font-size: 24px; font-weight: 800; color: #0f172a; font-variant-numeric: tabular-nums; line-height: 1.1; }
        .cc-kpi-sub { font-size: 11.5px; color: #64748b; margin-top: 4px; }
        .cc-kpi-ok { border-left-color: #16a34a; }
        .cc-kpi-ok .cc-kpi-val { color: #15803d; }
        .cc-kpi-pend { border-left-color: #d97706; }
        .cc-kpi-pend .cc-kpi-val { color: #b45309; }
        .cc-kpi-rev { border-left-color: #6366f1; }
        .cc-kpi-rev .cc-kpi-val { color: #4338ca; }
        .cc-kpi-anu { border-left-color: #64748b; }
        .cc-kpi-anu .cc-kpi-val { color: #475569; }
        .cc-kpi-err { border-left-color: #dc2626; }
        .cc-kpi-err .cc-kpi-val { color: #b91c1c; }

        /* Filtros */
        .cc-filters-grid {
            display: grid;
            grid-template-columns: 1.2fr 1.1fr 0.85fr 0.85fr 1.4fr auto;
            gap: 12px;
            align-items: end;
        }
        .cc-field { display: flex; flex-direction: column; gap: 5px; margin: 0; }
        .cc-label { font-size: 12px; font-weight: 600; color: #334155; margin: 0; }
        .cc-input, .cc-select {
            width: 100% !important;
            height: 38px !important;
            min-height: 38px !important;
            padding: 6px 11px !important;
            margin: 0 !important;
            border: 1px solid #cbd5e1 !important;
            border-radius: 8px !important;
            background-color: #ffffff !important;
            color: #0f172a !important;
            font-size: 13px !important;
            transition: border-color .15s, box-shadow .15s;
        }
        .cc-input:focus, .cc-select:focus {
            outline: none !important;
            border-color: #1d4ed8 !important;
            box-shadow: 0 0 0 3px rgba(29, 78, 216, 0.12) !important;
        }
        .cc-filter-btns { display: flex; gap: 8px; align-items: center; }

        /* Botones */
        .cc-btn {
            display: inline-flex; align-items: center; justify-content: center; gap: 6px;
            padding: 0 14px !important; height: 38px !important; min-height: 38px !important;
            border-radius: 8px !important; border: 1px solid #cbd5e1 !important;
            background-color: #ffffff !important; color: #1e293b !important;
            font-size: 12.5px !important; font-weight: 600 !important;
            cursor: pointer; text-decoration: none; white-space: nowrap;
            transition: background-color .15s, border-color .15s;
        }
        .cc-btn:hover { background-color: #f8fafc !important; border-color: #94a3b8 !important; }
        .cc-btn-primary { background-color: #1d4ed8 !important; border-color: #1d4ed8 !important; color: #ffffff !important; }
        .cc-btn-primary:hover { background-color: #1e40af !important; border-color: #1e40af !important; }
        .cc-btn-gen {
            height: 31px !important; min-height: 31px !important; padding: 0 11px !important;
            font-size: 12px !important;
            background-color: #0f766e !important; border-color: #0f766e !important; color: #ffffff !important;
        }
        .cc-btn-gen:hover { background-color: #115e59 !important; border-color: #115e59 !important; }
        .cc-btn-link {
            background: #eff6ff !important; border: 1px solid #bfdbfe !important; color: #1d4ed8 !important;
            height: 28px !important; min-height: 28px !important; padding: 0 9px !important;
            border-radius: 6px !important; font-size: 12px !important; font-weight: 700 !important;
            cursor: pointer; text-decoration: none; display: inline-flex; align-items: center;
        }
        .cc-btn-link:hover { background: #dbeafe !important; }

        /* Tabla */
        .cc-table-head {
            display: flex; justify-content: space-between; align-items: center;
            padding: 14px 20px; border-bottom: 1px solid #e2e8f0; background: #f8fafc;
        }
        .cc-table-title { font-size: 14px; font-weight: 700; color: #1e293b; margin: 0; }
        .cc-table-count { font-size: 12px; color: #64748b; font-weight: 600; }
        .cc-table-scroll { overflow-x: auto; width: 100%; }
        .cc-grid { width: 100%; border-collapse: collapse; font-size: 12.5px; min-width: 1120px; }
        .cc-grid th {
            background: #f1f5f9; color: #334155; text-transform: uppercase;
            font-size: 11px; font-weight: 700; letter-spacing: 0.03em;
            padding: 11px 12px; text-align: left; border-bottom: 1px solid #cbd5e1; white-space: nowrap;
        }
        .cc-grid td { padding: 11px 12px; border-bottom: 1px solid #f1f5f9; vertical-align: middle; color: #1e293b; }
        .cc-grid tbody tr:hover { background-color: #f8fafc; }
        .cc-col-num { text-align: right !important; font-variant-numeric: tabular-nums; white-space: nowrap; }
        .cc-col-center { text-align: center !important; white-space: nowrap; }
        .cc-id-pill { display: inline-block; padding: 2px 7px; border-radius: 6px; background: #f1f5f9; color: #334155; font-weight: 700; font-size: 11.5px; }
        .cc-ref-code { font-weight: 600; color: #0f172a; white-space: nowrap; }
        .cc-entity { font-weight: 600; color: #0f172a; max-width: 220px; overflow-wrap: break-word; line-height: 1.3; }
        .cc-ruc { font-size: 11.5px; color: #64748b; font-variant-numeric: tabular-nums; }
        .cc-causa { font-size: 11.5px; color: #475569; max-width: 270px; line-height: 1.35; }
        .cc-muted { color: #94a3b8; font-size: 12px; }

        /* Badges */
        .cc-badge {
            display: inline-flex; align-items: center; padding: 3px 9px; border-radius: 999px;
            font-size: 11px; font-weight: 700; letter-spacing: 0.02em; white-space: nowrap; border: 1px solid transparent;
        }
        .cc-badge-CONTABILIZADO { background: #dcfce7; color: #166534; border-color: #bbf7d0; }
        .cc-badge-PENDIENTE { background: #fef3c7; color: #92400e; border-color: #fde68a; }
        .cc-badge-REVERSADO { background: #e0e7ff; color: #3730a3; border-color: #c7d2fe; }
        .cc-badge-ANULADO { background: #f1f5f9; color: #475569; border-color: #cbd5e1; }
        .cc-badge-ERROR { background: #fee2e2; color: #991b1b; border-color: #fecaca; }

        /* Banner mensaje */
        .cc-alert {
            padding: 12px 16px; border-radius: 10px; margin-bottom: 16px;
            font-size: 13px; font-weight: 600; border: 1px solid transparent; border-left-width: 4px;
        }
        .cc-alert-ok { background: #ecfdf5; border-color: #86efac; border-left-color: #16a34a; color: #166534; }
        .cc-alert-err { background: #fef2f2; border-color: #fca5a5; border-left-color: #dc2626; color: #991b1b; }
        .cc-alert-warn { background: #fffbeb; border-color: #fde68a; border-left-color: #d97706; color: #78350f; }

        /* Modal Detalle Asiento */
        .cc-modal-backdrop {
            position: fixed; inset: 0; background: rgba(15, 23, 42, 0.52);
            z-index: 10050; display: flex; align-items: center; justify-content: center; padding: 20px;
        }
        .cc-modal-box {
            background: #ffffff; border-radius: 14px; width: 100%; max-width: 820px;
            max-height: 88vh; overflow: hidden; display: flex; flex-direction: column;
            box-shadow: 0 20px 50px rgba(15, 23, 42, 0.28); border: 1px solid #e2e8f0;
        }
        .cc-modal-header {
            display: flex; justify-content: space-between; align-items: center;
            padding: 16px 20px; border-bottom: 1px solid #e2e8f0; background: #f8fafc;
        }
        .cc-modal-header h2 { margin: 0; font-size: 16px; font-weight: 700; color: #1e3a8a; }
        .cc-modal-body { padding: 18px 20px; overflow-y: auto; }
        .cc-modal-meta {
            display: grid; grid-template-columns: repeat(3, 1fr); gap: 10px;
            background: #f8fafc; border: 1px solid #e2e8f0; border-radius: 8px; padding: 12px; margin-bottom: 14px; font-size: 12.5px;
        }
        .cc-modal-meta strong { display: block; font-size: 11px; color: #64748b; text-transform: uppercase; margin-bottom: 2px; }
        .cc-modal-footer { padding: 12px 20px; border-top: 1px solid #e2e8f0; display: flex; justify-content: flex-end; background: #f8fafc; }

        /* Bitácora */
        .cc-log-table { width: 100%; border-collapse: collapse; font-size: 12px; margin-top: 10px; }
        .cc-log-table th { background: #f8fafc; padding: 8px 10px; text-align: left; border-bottom: 1px solid #e2e8f0; color: #475569; font-weight: 700; }
        .cc-log-table td { padding: 8px 10px; border-bottom: 1px solid #f1f5f9; color: #1e293b; }

        @media (max-width: 1180px) {
            .cc-kpi-grid { grid-template-columns: repeat(3, 1fr); }
            .cc-filters-grid { grid-template-columns: repeat(3, 1fr); }
        }
        @media (max-width: 720px) {
            .cc-kpi-grid { grid-template-columns: repeat(2, 1fr); }
            .cc-filters-grid { grid-template-columns: 1fr; }
        }
    </style>
</asp:Content>

<asp:Content ID="MainContent" ContentPlaceHolderID="MainContent" runat="server">
    <div class="cc-scope">
        <asp:HiddenField ID="hfGenTipo" runat="server" />
        <asp:HiddenField ID="hfGenSec" runat="server" />
        <asp:Button ID="btnEjecutarGeneracion" runat="server" OnClick="btnEjecutarGeneracion_Click" Style="display:none;" UseSubmitBehavior="false" />

        <!-- Encabezado -->
        <div class="cc-card cc-card-header">
            <div class="cc-header">
                <div class="cc-header-title-wrap">
                    <div class="cc-header-icon" aria-hidden="true">
                        <svg width="22" height="22" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round">
                            <path d="M12 20h9"></path>
                            <path d="M16.5 3.5a2.121 2.121 0 0 1 3 3L7 19l-4 1 1-4L16.5 3.5z"></path>
                        </svg>
                    </div>
                    <div>
                        <h1>Configuración Contable</h1>
                        <p class="cc-header-desc">Control de integridad y generación individual de asientos faltantes para documentos de Gestión Tributaria.</p>
                    </div>
                </div>
                <div class="cc-header-meta">
                    Protección activa: <strong>sin sobrescritura ni duplicados</strong> · Reversados bloqueados
                </div>
            </div>
        </div>

        <!-- Mensaje de resultado -->
        <asp:Panel ID="pnlMensaje" runat="server" Visible="false" CssClass="cc-alert">
            <asp:Label ID="lblMensaje" runat="server" />
        </asp:Panel>

        <!-- Indicadores KPI -->
        <div class="cc-kpi-grid">
            <div class="cc-kpi cc-kpi-ok">
                <div class="cc-kpi-label">Contabilizados</div>
                <div class="cc-kpi-val"><asp:Label ID="lblKpiContabilizados" runat="server" Text="0" /></div>
                <div class="cc-kpi-sub">Con asiento vigente</div>
            </div>
            <div class="cc-kpi cc-kpi-pend">
                <div class="cc-kpi-label">Pendientes</div>
                <div class="cc-kpi-val"><asp:Label ID="lblKpiPendientes" runat="server" Text="0" /></div>
                <div class="cc-kpi-sub">Elegibles sin asiento</div>
            </div>
            <div class="cc-kpi cc-kpi-rev">
                <div class="cc-kpi-label">Reversados</div>
                <div class="cc-kpi-val"><asp:Label ID="lblKpiReversados" runat="server" Text="0" /></div>
                <div class="cc-kpi-sub">Bloqueados (cerrado=1)</div>
            </div>
            <div class="cc-kpi cc-kpi-anu">
                <div class="cc-kpi-label">Anulados / No eleg.</div>
                <div class="cc-kpi-val"><asp:Label ID="lblKpiAnulados" runat="server" Text="0" /></div>
                <div class="cc-kpi-sub">Inactivos o total 0</div>
            </div>
            <div class="cc-kpi cc-kpi-err">
                <div class="cc-kpi-label">Errores</div>
                <div class="cc-kpi-val"><asp:Label ID="lblKpiErrores" runat="server" Text="0" /></div>
                <div class="cc-kpi-sub">Parametrización o datos</div>
            </div>
        </div>

        <!-- Filtros -->
        <div class="cc-card cc-card-filters">
            <div class="cc-filters-grid">
                <div class="cc-field">
                    <label class="cc-label" for="<%= ddlTipoMovimiento.ClientID %>">Tipo de movimiento</label>
                    <asp:DropDownList ID="ddlTipoMovimiento" runat="server" CssClass="cc-select">
                        <asp:ListItem Value="" Text="Todos los tipos (5)" />
                        <asp:ListItem Value="VENTAS_FACTURA" Text="Factura de venta" />
                        <asp:ListItem Value="VENTAS_NC" Text="Nota de crédito de venta" />
                        <asp:ListItem Value="VENTAS_RETENCION" Text="Retención en venta" />
                        <asp:ListItem Value="COMPRAS_FACTURA" Text="Factura de compra" />
                        <asp:ListItem Value="COMPRAS_NC" Text="Nota de crédito de compra" />
                    </asp:DropDownList>
                </div>
                <div class="cc-field">
                    <label class="cc-label" for="<%= ddlEstado.ClientID %>">Estado contable</label>
                    <asp:DropDownList ID="ddlEstado" runat="server" CssClass="cc-select">
                        <asp:ListItem Value="" Text="Todos los estados" />
                        <asp:ListItem Value="PENDIENTE" Text="Pendiente de contabilización" />
                        <asp:ListItem Value="CONTABILIZADO" Text="Contabilizado" />
                        <asp:ListItem Value="REVERSADO" Text="Reversado / No elegible" />
                        <asp:ListItem Value="ANULADO" Text="Anulado / No elegible" />
                        <asp:ListItem Value="ERROR" Text="Error" />
                    </asp:DropDownList>
                </div>
                <div class="cc-field">
                    <label class="cc-label" for="<%= txtFechaDesde.ClientID %>">Desde</label>
                    <asp:TextBox ID="txtFechaDesde" runat="server" TextMode="Date" CssClass="cc-input" />
                </div>
                <div class="cc-field">
                    <label class="cc-label" for="<%= txtFechaHasta.ClientID %>">Hasta</label>
                    <asp:TextBox ID="txtFechaHasta" runat="server" TextMode="Date" CssClass="cc-input" />
                </div>
                <div class="cc-field">
                    <label class="cc-label" for="<%= txtBusqueda.ClientID %>">Referencia / ID / RUC / Asiento</label>
                    <asp:TextBox ID="txtBusqueda" runat="server" CssClass="cc-input" placeholder="Buscar factura, sec, RUC, cliente..." />
                </div>
                <div class="cc-filter-btns">
                    <asp:Button ID="btnBuscar" runat="server" Text="Consultar" CssClass="cc-btn cc-btn-primary" OnClick="btnBuscar_Click" />
                    <asp:Button ID="btnLimpiar" runat="server" Text="Limpiar" CssClass="cc-btn" OnClick="btnLimpiar_Click" CausesValidation="false" />
                </div>
            </div>
        </div>

        <!-- Tabla de Movimientos -->
        <div class="cc-card cc-card-table">
            <div class="cc-table-head">
                <h2 class="cc-table-title">Movimientos evaluados</h2>
                <span class="cc-table-count"><asp:Label ID="lblResumenTabla" runat="server" Text="0 registros" /></span>
            </div>
            <div class="cc-table-scroll">
                <asp:GridView ID="gvMovimientos" runat="server"
                    AutoGenerateColumns="false"
                    CssClass="cc-grid"
                    GridLines="None"
                    AllowPaging="true"
                    PageSize="30"
                    OnPageIndexChanging="gvMovimientos_PageIndexChanging"
                    OnRowCommand="gvMovimientos_RowCommand"
                    EmptyDataText="No se encontraron movimientos para los filtros seleccionados.">
                    <Columns>
                        <asp:TemplateField HeaderText="Fecha">
                            <ItemTemplate>
                                <%# Eval("FechaMovimiento") != null ? string.Format("{0:dd/MM/yyyy}", Eval("FechaMovimiento")) : "-" %>
                            </ItemTemplate>
                        </asp:TemplateField>
                        <asp:TemplateField HeaderText="ID (sec)">
                            <ItemTemplate>
                                <span class="cc-id-pill">#<%# Eval("Sec") %></span>
                            </ItemTemplate>
                        </asp:TemplateField>
                        <asp:BoundField DataField="TipoNombre" HeaderText="Tipo de movimiento" />
                        <asp:TemplateField HeaderText="Referencia">
                            <ItemTemplate>
                                <span class="cc-ref-code"><%# Server.HtmlEncode(Convert.ToString(Eval("Referencia"))) %></span>
                            </ItemTemplate>
                        </asp:TemplateField>
                        <asp:TemplateField HeaderText="Cliente / Entidad">
                            <ItemTemplate>
                                <div class="cc-entity"><%# Server.HtmlEncode(Convert.ToString(Eval("EntidadRelacionada"))) %></div>
                                <div class="cc-ruc"><%# Server.HtmlEncode(Convert.ToString(Eval("Ruc"))) %></div>
                            </ItemTemplate>
                        </asp:TemplateField>
                        <asp:TemplateField HeaderText="Valor" HeaderStyle-CssClass="cc-col-num" ItemStyle-CssClass="cc-col-num">
                            <ItemTemplate>
                                <strong>USD <%# string.Format(System.Globalization.CultureInfo.GetCultureInfo("es-EC"), "{0:N2}", Eval("ValorTotal")) %></strong>
                            </ItemTemplate>
                        </asp:TemplateField>
                        <asp:TemplateField HeaderText="Estado contable">
                            <ItemTemplate>
                                <span class='cc-badge cc-badge-<%# Eval("EstadoCodigo") %>'><%# Server.HtmlEncode(Convert.ToString(Eval("EstadoEtiqueta"))) %></span>
                            </ItemTemplate>
                        </asp:TemplateField>
                        <asp:TemplateField HeaderText="N.° Asiento" HeaderStyle-CssClass="cc-col-center" ItemStyle-CssClass="cc-col-center">
                            <ItemTemplate>
                                <asp:LinkButton ID="lnkVerAsiento" runat="server"
                                    CssClass="cc-btn-link"
                                    CommandName="VerAsiento"
                                    CommandArgument='<%# Eval("NumAsiento") %>'
                                    Visible='<%# !string.IsNullOrWhiteSpace(Convert.ToString(Eval("NumAsiento"))) %>'>
                                    #<%# Server.HtmlEncode(Convert.ToString(Eval("NumAsiento"))) %>
                                </asp:LinkButton>
                                <asp:Literal ID="litSinAsiento" runat="server"
                                    Visible='<%# string.IsNullOrWhiteSpace(Convert.ToString(Eval("NumAsiento"))) %>'
                                    Text="<span class='cc-muted'>—</span>" />
                            </ItemTemplate>
                        </asp:TemplateField>
                        <asp:TemplateField HeaderText="Diagnóstico / Causa">
                            <ItemTemplate>
                                <div class="cc-causa"><%# Server.HtmlEncode(Convert.ToString(Eval("CausaDiagnostico"))) %></div>
                            </ItemTemplate>
                        </asp:TemplateField>
                        <asp:TemplateField HeaderText="Acción" HeaderStyle-CssClass="cc-col-center" ItemStyle-CssClass="cc-col-center">
                            <ItemTemplate>
                                <asp:PlaceHolder ID="phGenerar" runat="server" Visible='<%# Convert.ToBoolean(Eval("PuedeGenerar")) %>'>
                                    <button type="button" class="cc-btn cc-btn-gen"
                                        onclick="confirmarGeneracionAsiento('<%# HttpUtility.JavaScriptStringEncode(Convert.ToString(Eval("TipoCodigo"))) %>', <%# Eval("Sec") %>, '<%# HttpUtility.JavaScriptStringEncode(Convert.ToString(Eval("TipoNombre"))) %>', '<%# HttpUtility.JavaScriptStringEncode(Convert.ToString(Eval("Referencia"))) %>', '<%# string.Format(System.Globalization.CultureInfo.GetCultureInfo("es-EC"), "{0:N2}", Eval("ValorTotal")) %>');">
                                        Generar asiento
                                    </button>
                                </asp:PlaceHolder>
                                <asp:Literal ID="litSinAccion" runat="server"
                                    Visible='<%# !Convert.ToBoolean(Eval("PuedeGenerar")) %>'
                                    Text="<span class='cc-muted'>—</span>" />
                            </ItemTemplate>
                        </asp:TemplateField>
                    </Columns>
                    <PagerStyle HorizontalAlign="Right" CssClass="cc-pager" />
                </asp:GridView>
            </div>
        </div>

        <!-- Bitácora de trazabilidad de la sesión -->
        <asp:Panel ID="pnlBitacora" runat="server" Visible="false" CssClass="cc-card cc-card-log">
            <h3 class="cc-table-title">Trazabilidad de operaciones en esta sesión</h3>
            <asp:GridView ID="gvBitacora" runat="server" AutoGenerateColumns="false" CssClass="cc-log-table" GridLines="None">
                <Columns>
                    <asp:TemplateField HeaderText="Fecha / Hora">
                        <ItemTemplate><%# string.Format("{0:dd/MM/yyyy HH:mm:ss}", Eval("FechaOperacion")) %></ItemTemplate>
                    </asp:TemplateField>
                    <asp:BoundField DataField="UsuarioNombre" HeaderText="Usuario" />
                    <asp:BoundField DataField="TipoMovimiento" HeaderText="Tipo" />
                    <asp:BoundField DataField="SecMovimiento" HeaderText="ID (sec)" />
                    <asp:BoundField DataField="NumAsiento" HeaderText="Asiento" />
                    <asp:BoundField DataField="CodigoResultado" HeaderText="Resultado" />
                    <asp:BoundField DataField="Mensaje" HeaderText="Detalle" />
                </Columns>
            </asp:GridView>
        </asp:Panel>

        <!-- Modal Detalle Asiento -->
        <asp:Panel ID="pnlModalDetalle" runat="server" Visible="false" CssClass="cc-modal-backdrop">
            <div class="cc-modal-box">
                <div class="cc-modal-header">
                    <h2>Detalle de Asiento Contable #<asp:Label ID="lblDetNumAsiento" runat="server" /></h2>
                    <asp:Button ID="btnCerrarModalTop" runat="server" Text="Cerrar" CssClass="cc-btn" OnClick="btnCerrarModal_Click" CausesValidation="false" />
                </div>
                <div class="cc-modal-body">
                    <div class="cc-modal-meta">
                        <div><strong>Fecha</strong><asp:Label ID="lblDetFecha" runat="server" /></div>
                        <div><strong>Origen / Tipo</strong><asp:Label ID="lblDetOrigenTipo" runat="server" /></div>
                        <div><strong>Estado</strong><asp:Label ID="lblDetEstado" runat="server" /></div>
                        <div><strong>RUC</strong><asp:Label ID="lblDetRuc" runat="server" /></div>
                        <div style="grid-column: span 2;"><strong>Descripción</strong><asp:Label ID="lblDetDescripcion" runat="server" /></div>
                        <div style="grid-column: span 3;"><strong>Observación / Trazabilidad</strong><asp:Label ID="lblDetObservacion" runat="server" /></div>
                    </div>

                    <asp:GridView ID="gvDetalleLineas" runat="server" AutoGenerateColumns="false" CssClass="cc-log-table" GridLines="None">
                        <Columns>
                            <asp:BoundField DataField="Cuenta" HeaderText="Cuenta" />
                            <asp:BoundField DataField="MovimientoTexto" HeaderText="Nombre Cuenta" />
                            <asp:BoundField DataField="Descripcion" HeaderText="Glosa" />
                            <asp:TemplateField HeaderText="Debe" HeaderStyle-CssClass="cc-col-num" ItemStyle-CssClass="cc-col-num">
                                <ItemTemplate><%# string.Format(System.Globalization.CultureInfo.GetCultureInfo("es-EC"), "{0:N2}", Eval("Debe")) %></ItemTemplate>
                            </asp:TemplateField>
                            <asp:TemplateField HeaderText="Haber" HeaderStyle-CssClass="cc-col-num" ItemStyle-CssClass="cc-col-num">
                                <ItemTemplate><%# string.Format(System.Globalization.CultureInfo.GetCultureInfo("es-EC"), "{0:N2}", Eval("Haber")) %></ItemTemplate>
                            </asp:TemplateField>
                        </Columns>
                    </asp:GridView>

                    <div style="margin-top:12px; text-align:right; font-weight:700; font-size:13px; color:#0f172a;">
                        Total Debe: USD <asp:Label ID="lblDetTotalDebe" runat="server" /> &nbsp;|&nbsp;
                        Total Haber: USD <asp:Label ID="lblDetTotalHaber" runat="server" />
                    </div>
                </div>
                <div class="cc-modal-footer">
                    <asp:Button ID="btnCerrarModal" runat="server" Text="Cerrar" CssClass="cc-btn cc-btn-primary" OnClick="btnCerrarModal_Click" CausesValidation="false" />
                </div>
            </div>
        </asp:Panel>
    </div>

    <script type="text/javascript">
        function confirmarGeneracionAsiento(tipoCodigo, sec, tipoNombre, referencia, valor) {
            if (typeof Swal === 'undefined') {
                document.getElementById('<%= hfGenTipo.ClientID %>').value = tipoCodigo;
                document.getElementById('<%= hfGenSec.ClientID %>').value = sec;
                document.getElementById('<%= btnEjecutarGeneracion.ClientID %>').click();
                return;
            }

            Swal.fire({
                title: '¿Generar asiento contable?',
                html: '<div style="text-align:left;font-size:13.5px;line-height:1.55;">' +
                      '<div><strong>Tipo:</strong> ' + tipoNombre + '</div>' +
                      '<div><strong>ID (sec):</strong> #' + sec + '</div>' +
                      '<div><strong>Referencia:</strong> ' + referencia + '</div>' +
                      '<div><strong>Valor:</strong> USD ' + valor + '</div>' +
                      '<div style="margin-top:8px;color:#475569;font-size:12px;">Se revalidará en base de datos con bloqueo transaccional para garantizar que no exista un asiento previo ni duplicado.</div>' +
                      '</div>',
                icon: 'question',
                showCancelButton: true,
                confirmButtonColor: '#0f766e',
                cancelButtonColor: '#64748b',
                confirmButtonText: 'Sí, generar asiento',
                cancelButtonText: 'Cancelar'
            }).then(function (result) {
                if (result.isConfirmed) {
                    document.getElementById('<%= hfGenTipo.ClientID %>').value = tipoCodigo;
                    document.getElementById('<%= hfGenSec.ClientID %>').value = sec;
                    document.getElementById('<%= btnEjecutarGeneracion.ClientID %>').click();
                }
            });
        }
    </script>
</asp:Content>
