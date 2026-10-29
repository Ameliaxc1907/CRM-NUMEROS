<%@ Page Title="Notas y Negociaciones" Language="C#" MasterPageFile="~/Site1.Master" AutoEventWireup="true" CodeBehind="NotasNegociaciones.aspx.cs" Inherits="AspxMvc.GestionTributaria.NotasNegociaciones" %>

<asp:Content ID="Content1" ContentPlaceHolderID="head" runat="server">
    <link rel="stylesheet" href="https://cdn.jsdelivr.net/npm/bootstrap-icons@1.11.3/font/bootstrap-icons.min.css" />
    <style>
        .nn-container {
            width: 100% !important;
            max-width: 100% !important;
            margin: 0 !important;
            padding: 10px 14px !important;
            box-sizing: border-box !important;
            font-family: -apple-system, BlinkMacSystemFont, "Segoe UI", Roboto, "Helvetica Neue", Arial, sans-serif;
            color: #1e293b;
        }
        .nn-header {
            display: flex;
            justify-content: space-between;
            align-items: center;
            background: #ffffff;
            padding: 14px 20px;
            border-radius: 12px;
            border: 1px solid #e2e8f0;
            box-shadow: 0 1px 3px rgba(0,0,0,0.05);
            margin-bottom: 14px;
            width: 100%;
            box-sizing: border-box;
        }
        .nn-title h1 {
            margin: 0;
            font-size: 22px;
            font-weight: 700;
            color: #1e40af;
            letter-spacing: -0.02em;
        }
        .nn-title p {
            margin: 4px 0 0;
            font-size: 13px;
            color: #64748b;
        }
        .nn-badge-admin {
            display: inline-flex;
            align-items: center;
            gap: 6px;
            padding: 6px 14px;
            background: #eff6ff;
            color: #1d4ed8;
            font-size: 12px;
            font-weight: 700;
            border-radius: 20px;
            border: 1px solid #bfdbfe;
            text-transform: uppercase;
        }
        .nn-tabs {
            display: flex;
            gap: 8px;
            border-bottom: 2px solid #e2e8f0;
            margin-bottom: 20px;
        }
        .nn-tab-btn {
            padding: 10px 20px;
            font-size: 14px;
            font-weight: 600;
            border: none;
            background: none;
            color: #64748b;
            cursor: pointer;
            border-bottom: 3px solid transparent;
            margin-bottom: -2px;
            transition: all 0.2s ease;
        }
        .nn-tab-btn:hover {
            color: #1e40af;
        }
        .nn-tab-btn.active {
            color: #1e40af;
            border-bottom-color: #2563eb;
            background: #ffffff;
            border-top-left-radius: 8px;
            border-top-right-radius: 8px;
        }
        .nn-card {
            background: #ffffff;
            border: 1px solid #e2e8f0;
            border-radius: 12px;
            padding: 18px 20px;
            box-shadow: 0 1px 3px rgba(0,0,0,0.04);
            margin-bottom: 16px;
            width: 100%;
            box-sizing: border-box;
        }
        .nn-card-title {
            margin: 0 0 16px;
            font-size: 15px;
            font-weight: 700;
            color: #1e40af;
            display: flex;
            align-items: center;
            gap: 8px;
            border-bottom: 1px solid #f1f5f9;
            padding-bottom: 10px;
        }
        .nn-filters {
            display: flex;
            gap: 12px;
            flex-wrap: wrap;
            align-items: flex-end;
            margin-bottom: 16px;
            width: 100%;
            box-sizing: border-box;
        }
        .nn-field {
            display: flex;
            flex-direction: column;
            gap: 4px;
        }
        .nn-field label {
            font-size: 12px;
            font-weight: 600;
            color: #475569;
        }
        .nn-input {
            padding: 7px 12px;
            border: 1px solid #cbd5e1;
            border-radius: 6px;
            font-size: 13px;
            color: #1e293b;
            background: #ffffff;
            box-sizing: border-box;
            transition: border-color 0.15s ease;
        }
        .nn-input:focus {
            outline: none;
            border-color: #2563eb;
            box-shadow: 0 0 0 3px rgba(37,99,235,0.1);
        }
        .nn-input[readonly] {
            background: #f8fafc;
            color: #64748b;
        }
        .nn-grid {
            width: 100%;
            min-width: 100%;
            border-collapse: collapse;
            font-size: 13px;
            table-layout: auto;
        }
        .nn-grid th {
            background: #f8fafc;
            color: #475569;
            font-weight: 700;
            text-align: left;
            padding: 9px 10px;
            border-bottom: 2px solid #e2e8f0;
            white-space: nowrap;
        }
        .nn-grid td {
            padding: 8px 10px;
            border-bottom: 1px solid #f1f5f9;
            vertical-align: middle;
        }
        .nn-grid tr:hover td {
            background: #f8fafc;
        }
        .nn-grid tfoot tr td {
            background: #f8fafc;
            font-weight: 700;
            color: #0f172a;
            border-top: 2px solid #cbd5e1;
            border-bottom: 2px solid #cbd5e1;
            padding: 9px 10px;
        }
        .nn-btn {
            display: inline-flex;
            align-items: center;
            justify-content: center;
            padding: 8px 16px;
            border-radius: 6px;
            font-size: 13px;
            font-weight: 600;
            cursor: pointer;
            border: 1px solid transparent;
            text-decoration: none;
            transition: all 0.15s ease;
        }
        .nn-btn-primary {
            background: #2563eb;
            color: #ffffff;
        }
        .nn-btn-primary:hover {
            background: #1d4ed8;
        }
        .nn-btn-secondary {
            background: #f1f5f9;
            color: #475569;
            border-color: #cbd5e1;
        }
        .nn-btn-secondary:hover {
            background: #e2e8f0;
            color: #1e293b;
        }
        .nn-btn-success {
            background: #10b981;
            color: #ffffff;
        }
        .nn-btn-success:hover {
            background: #059669;
        }
        .nn-btn-sm {
            padding: 4px 10px;
            font-size: 12px;
        }
        .nn-badge {
            display: inline-block;
            padding: 3px 8px;
            border-radius: 12px;
            font-size: 11px;
            font-weight: 700;
            text-align: center;
        }
        .nn-badge-ok {
            background: #dcfce7;
            color: #15803d;
        }
        .nn-badge-pending {
            background: #fef3c7;
            color: #b45309;
        }
        .nn-alert {
            padding: 12px 16px;
            border-radius: 8px;
            margin-bottom: 16px;
            font-size: 13px;
            line-height: 1.4;
        }
        .nn-alert-success {
            background: #f0fdf4;
            color: #166534;
            border: 1px solid #bbf7d0;
        }
        .nn-alert-error {
            background: #fef2f2;
            color: #991b1b;
            border: 1px solid #fecaca;
        }
        .nn-form-grid {
            display: grid;
            grid-template-columns: repeat(4, 1fr);
            gap: 14px 18px;
            align-items: start;
        }
        @media (max-width: 1024px) {
            .nn-form-grid {
                grid-template-columns: repeat(2, 1fr);
            }
        }
        @media (max-width: 640px) {
            .nn-form-grid {
                grid-template-columns: 1fr;
            }
        }
        .nn-field {
            display: flex;
            flex-direction: column;
            min-width: 0;
        }
        .nn-field label {
            display: block;
            font-size: 11px;
            font-weight: 700;
            color: #1e3a8a;
            text-transform: uppercase;
            letter-spacing: 0.035em;
            margin-bottom: 5px;
            min-height: 16px;
            line-height: 16px;
            white-space: nowrap;
            overflow: hidden;
            text-overflow: ellipsis;
        }
        .nn-input {
            width: 100%;
            height: 38px;
            padding: 8px 12px;
            border: 1px solid #cbd5e1;
            border-radius: 8px;
            font-size: 13px;
            box-sizing: border-box;
            background: #fff;
            color: #0f172a;
            transition: border-color 0.15s ease, box-shadow 0.15s ease;
        }
        .nn-input:focus {
            border-color: #2563eb;
            box-shadow: 0 0 0 3px rgba(37, 99, 235, 0.15);
            outline: none;
        }
        .nn-calc-hint {
            display: block;
            font-size: 11px;
            color: #64748b;
            margin-top: 4px;
            min-height: 14px;
            line-height: 14px;
            font-style: italic;
            white-space: nowrap;
            overflow: hidden;
            text-overflow: ellipsis;
        }
        .nn-calc-hint.nn-empty-hint {
            visibility: hidden;
        }
        .nn-section-box {
            background: #f8fafc;
            border: 1px solid #e2e8f0;
            border-radius: 12px;
            padding: 20px;
            margin-bottom: 20px;
        }
        .nn-section-head {
            font-size: 13.5px;
            font-weight: 700;
            color: #1e40af;
            margin-bottom: 16px;
            display: flex;
            align-items: center;
            justify-content: space-between;
            border-bottom: 1px solid #e2e8f0;
            padding-bottom: 8px;
        }
        .nn-btn-outline {
            background: #ffffff;
            color: #64748b;
            border-color: #cbd5e1;
        }
        .nn-btn-outline:hover {
            background: #f8fafc;
            color: #334155;
            border-color: #94a3b8;
        }
        .nn-actions {
            display: flex;
            justify-content: flex-end;
            gap: 12px;
            margin-top: 24px;
            padding-top: 18px;
            border-top: 1px solid #e2e8f0;
            align-items: center;
        }
        /* Mejoras visuales de botones */
        .nn-btn { gap: 6px; padding: 8px 18px; letter-spacing: 0.01em; }
        .nn-btn-primary { box-shadow: 0 2px 6px rgba(37,99,235,0.18); }
        .nn-btn-primary:hover { box-shadow: 0 4px 12px rgba(37,99,235,0.28); transform: translateY(-1px); }
        /* Iconos Bootstrap Icons via ::before para botones ASP.NET (input[type=submit]) */
        .nn-btn-cancel::before  { font-family: "bootstrap-icons"; content: "\F62A"; margin-right: 5px; font-size: 13px; }
        .nn-btn-draft::before   { font-family: "bootstrap-icons"; content: "\F4C3"; margin-right: 5px; font-size: 13px; }
        .nn-btn-save::before    { font-family: "bootstrap-icons"; content: "\F26E"; margin-right: 5px; font-size: 13px; }
        .nn-btn-search::before  { font-family: "bootstrap-icons"; content: "\F52A"; margin-right: 5px; font-size: 13px; }
        .nn-btn-clear::before   { font-family: "bootstrap-icons"; content: "\F659"; margin-right: 5px; font-size: 13px; }
        .nn-btn-manage::before  { font-family: "bootstrap-icons"; content: "\F4CA"; margin-right: 5px; font-size: 12px; }
        .nn-btn-bolsa::before   { font-family: "bootstrap-icons"; content: "\F7EF"; margin-right: 5px; font-size: 13px; }
    </style>
</asp:Content>

<asp:Content ID="Content2" ContentPlaceHolderID="MainContent" runat="server">
<div class="nn-container">
    <div class="nn-header">
        <div class="nn-title">
            <h1>Manejo de Notas de Crédito y Negociaciones</h1>
            <p>Auditoría, liquidación y cierre de notas de crédito provenientes de reclamos SRI y mercado bursátil.</p>
        </div>
        <div class="nn-badge-admin">
            <i class="bi bi-shield-fill-check"></i> Exclusivo Administrador
        </div>
    </div>

    <asp:UpdatePanel ID="upGeneral" runat="server" UpdateMode="Conditional">
        <ContentTemplate>
    <asp:Panel ID="pnlMensaje" runat="server" Visible="false">
        <div id="divAlert" runat="server" class="nn-alert">
            <asp:Literal ID="litMensaje" runat="server" />
        </div>
    </asp:Panel>

    <div class="nn-tabs">
        <button type="button" id="tabBtnNotas" class="nn-tab-btn active" onclick="cambiarPestana('notas')"><i class="bi bi-file-earmark-text"></i> Notas y Liquidaciones de Crédito</button>
        <button type="button" id="tabBtnBolsa" class="nn-tab-btn" onclick="cambiarPestana('bolsa')"><i class="bi bi-graph-up"></i> Bolsa de Negociación (Casas de Valores)</button>
        <asp:HiddenField ID="hfTabActiva" runat="server" Value="notas" />
    </div>

    <!-- PANEL TAB 1: NOTAS DE CRÉDITO Y LIQUIDACIONES -->
    <asp:Panel ID="pnlTabNotas" runat="server">
        <div class="nn-card">
            <div class="nn-card-title">
                <i class="bi bi-clipboard2-data"></i> Bandeja de Trámites y Notas de Crédito SRI
            </div>
            <div class="nn-filters">
                <div class="nn-field" style="flex: 1; min-width: 250px;">
                    <label>Buscar por Cliente, RUC, Nro. Trámite o Resolución</label>
                    <asp:TextBox ID="txtFiltroTexto" runat="server" CssClass="nn-input" placeholder="Ej. AZURIAN, 117012026, 179224..." />
                </div>
                <div class="nn-field">
                    <label>Estado</label>
                    <asp:DropDownList ID="ddlFiltroEstado" runat="server" CssClass="nn-input">
                        <asp:ListItem Value="TODOS" Text="Todos los registros" />
                        <asp:ListItem Value="EN_NEGOCIACION" Text="En negociación / Pendientes" />
                        <asp:ListItem Value="F" Text="Finalizados (F)" />
                    </asp:DropDownList>
                </div>
                <div class="nn-field">
                    <label>Servicio</label>
                    <asp:DropDownList ID="ddlFiltroServicio" runat="server" CssClass="nn-input">
                        <asp:ListItem Value="" Text="Todos los servicios autorizados" />
                        <asp:ListItem Value="RECLAMO DE IVA EMPRESAS" Text="1. Reclamo de IVA Empresas" />
                        <asp:ListItem Value="RECLAMO DE IVA NATURALES" Text="2. Reclamo de IVA Naturales" />
                        <asp:ListItem Value="RECLAMO DE RENTA EMPRESAS" Text="3. Reclamo de Renta Empresas" />
                        <asp:ListItem Value="RECLAMO DE RENTA NATURALES" Text="4. Reclamo de Renta Naturales" />
                    </asp:DropDownList>
                </div>
                <div class="nn-field">
                    <asp:Button ID="btnBuscar" runat="server" Text="Filtrar" CssClass="nn-btn nn-btn-primary nn-btn-search" CausesValidation="false" OnClick="btnBuscar_Click" />
                </div>
                <div class="nn-field">
                    <asp:Button ID="btnLimpiar" runat="server" Text="Limpiar" CssClass="nn-btn nn-btn-secondary nn-btn-clear" CausesValidation="false" OnClick="btnLimpiar_Click" />
                </div>
                <div class="nn-field" style="margin-left: auto;">
                    <button type="button" id="btnToggleHistoricoFinalizados" class="nn-btn nn-btn-secondary" onclick="toggleHistoricoFinalizados();" style="display:inline-flex; align-items:center; gap:8px;">
                        <i class="bi bi-clock-history"></i> Ver Histórico de Finalizados (<span id="lblCountFinalizadosSpan"><asp:Literal ID="litCountFinalizados" runat="server">0</asp:Literal></span>)
                    </button>
                </div>
            </div>

            <!-- HISTÓRICO DE TRÁMITES FINALIZADOS (DESPLEGABLE / OCULTO POR DEFECTO) -->
            <div id="pnlHistoricoFinalizados" style="display:none; margin-bottom: 20px; border: 1.5px solid #86efac; border-radius: 10px; background: #f0fdf4; padding: 14px; box-shadow: 0 2px 6px rgba(22,101,52,0.06);">
                <div style="display:flex; justify-content:space-between; align-items:center; margin-bottom:12px; flex-wrap:wrap; gap:8px;">
                    <div style="display:flex; align-items:center; gap:8px;">
                        <i class="bi bi-clock-history" style="font-size:16px; color:#166534;"></i>
                        <strong style="color:#166534; font-size:14px;">Histórico de Trámites Guardados y Finalizados (F)</strong>
                    </div>
                    <span style="font-size:11px; color:#15803d;">Mostrando únicamente trámites con liquidación completa y finalizada</span>
                </div>
                <div style="overflow-x: auto; background: #ffffff; border-radius: 8px; border: 1px solid #dcfce7;">
                    <asp:GridView ID="gvHistoricoFinalizados" runat="server" AutoGenerateColumns="false" CssClass="nn-grid" EmptyDataText="No se registran trámites finalizados en el sistema." OnRowCommand="gvNotas_RowCommand">
                        <Columns>
                            <asp:BoundField DataField="CodigoProceso" HeaderText="Proceso" />
                            <asp:BoundField DataField="TramiteSri" HeaderText="Trámite SRI" />
                            <asp:BoundField DataField="Cliente" HeaderText="Cliente" />
                            <asp:BoundField DataField="Ruc" HeaderText="RUC / C.I." />
                            <asp:BoundField DataField="TipoTramite" HeaderText="Servicio" />
                            <asp:BoundField DataField="NroResolucion" HeaderText="Resolución SRI" />
                            <asp:BoundField DataField="CodigoEndoso" HeaderText="Cód. Endoso" />
                            <asp:BoundField DataField="LiquidacionId" HeaderText="ID Liquidación" />
                            <asp:BoundField DataField="CapitalAprobado" HeaderText="Capital ($)" DataFormatString="{0:N2}" />
                            <asp:BoundField DataField="TotalConIntereses" HeaderText="Total NC ($)" DataFormatString="{0:N2}" />
                            <asp:BoundField DataField="LiquidoATransferir" HeaderText="Líquido ($)" DataFormatString="{0:N2}" />
                            <asp:BoundField DataField="Saldo" HeaderText="Saldo ($)" DataFormatString="{0:N2}" />
                            <asp:TemplateField HeaderText="Estado">
                                <ItemTemplate>
                                    <span class="nn-badge nn-badge-ok">FINALIZADO</span>
                                </ItemTemplate>
                            </asp:TemplateField>
                            <asp:TemplateField HeaderText="Acción">
                                <ItemTemplate>
                                    <asp:Button ID="btnSeleccionarFinalizado" runat="server" Text="Gestionar" CssClass="nn-btn nn-btn-sm nn-btn-primary nn-btn-manage"
                                        CommandName="SeleccionarTramite" CommandArgument='<%# Eval("TramiteId") %>' CausesValidation="false" />
                                </ItemTemplate>
                            </asp:TemplateField>
                        </Columns>
                    </asp:GridView>
                </div>
            </div>

            <div style="overflow-x: auto;">
                <asp:GridView ID="gvNotas" runat="server" AutoGenerateColumns="false" CssClass="nn-grid" EmptyDataText="No se encontraron trámites con notas de crédito." OnRowCommand="gvNotas_RowCommand">
                    <Columns>
                        <asp:BoundField DataField="CodigoProceso" HeaderText="Proceso" />
                        <asp:BoundField DataField="TramiteSri" HeaderText="Trámite SRI" />
                        <asp:BoundField DataField="Cliente" HeaderText="Cliente" />
                        <asp:BoundField DataField="Ruc" HeaderText="RUC / C.I." />
                        <asp:BoundField DataField="TipoTramite" HeaderText="Servicio" />
                        <asp:BoundField DataField="NroResolucion" HeaderText="Resolución SRI" />
                        <asp:BoundField DataField="CodigoEndoso" HeaderText="Cód. Endoso" />
                        <asp:BoundField DataField="LiquidacionId" HeaderText="ID Liquidación" />
                        <asp:BoundField DataField="CapitalAprobado" HeaderText="Capital ($)" DataFormatString="{0:N2}" />
                        <asp:BoundField DataField="TotalConIntereses" HeaderText="Total NC ($)" DataFormatString="{0:N2}" />
                        <asp:BoundField DataField="LiquidoATransferir" HeaderText="Líquido ($)" DataFormatString="{0:N2}" />
                        <asp:BoundField DataField="Saldo" HeaderText="Saldo ($)" DataFormatString="{0:N2}" />
                        <asp:TemplateField HeaderText="Estado">
                            <ItemTemplate>
                                <span class='<%# Eval("EstadoCalculado").ToString() == "F" ? "nn-badge nn-badge-ok" : "nn-badge nn-badge-pending" %>'>
                                    <%# Eval("EstadoCalculado") %>
                                </span>
                            </ItemTemplate>
                        </asp:TemplateField>
                        <asp:TemplateField HeaderText="Acción">
                            <ItemTemplate>
                                <asp:Button ID="btnSeleccionar" runat="server" Text="Gestionar" CssClass="nn-btn nn-btn-sm nn-btn-primary nn-btn-manage"
                                    CommandName="SeleccionarTramite" CommandArgument='<%# Eval("TramiteId") %>' CausesValidation="false" />
                            </ItemTemplate>
                        </asp:TemplateField>
                    </Columns>
                </asp:GridView>
            </div>
        </div>

        <!-- PANEL DE EDICIÓN Y GESTIÓN DETALLADA (INLINE) -->
        <asp:Panel ID="pnlDetalleEdicion" runat="server" Visible="false" CssClass="nn-card" style="margin-top: 24px;">
            <div class="nn-card-title">
                <i class="bi bi-pencil-square"></i> Gestión Detallada: <asp:Label ID="lblDetalleTitulo" runat="server" Text="—" />
                <asp:HiddenField ID="hfTramiteId" runat="server" />
            </div>

            <!-- BLOQUE 1: RESOLUCIÓN DEFINITIVA SRI (OPERATIVA Y CIERRE) -->
            <div class="nn-section-box">
                <div class="nn-section-head">
                    <span>1. Resolución Definitiva SRI (Operativa y Cierre)</span>
                    <span style="font-size:11px; font-weight:normal; color:#64748b;">Datos autocompletados desde Seguimiento de Trámites</span>
                </div>
                <div class="nn-form-grid">
                    <div class="nn-field">
                        <label>Nro. Resolución SRI *</label>
                        <asp:TextBox ID="txtResNumero" runat="server" CssClass="nn-input" MaxLength="100" ReadOnly="true" style="background-color:#f1f5f9; cursor:not-allowed;" />
                        <span class="nn-calc-hint">Solo lectura</span>
                    </div>
                    <div class="nn-field">
                        <label>Fecha Notificación *</label>
                        <asp:TextBox ID="txtResFecha" runat="server" CssClass="nn-input" TextMode="Date" ReadOnly="true" style="background-color:#f1f5f9; cursor:not-allowed;" />
                        <span class="nn-calc-hint">Solo lectura</span>
                    </div>
                    <div class="nn-field">
                        <label>Valor Resolución ($)</label>
                        <asp:TextBox ID="txtResCapital" runat="server" CssClass="nn-input calc-trigger" />
                        <span class="nn-calc-hint">Capital aprobado</span>
                    </div>
                    <div class="nn-field">
                        <label>Total con Intereses / NC (+) ($)</label>
                        <asp:TextBox ID="txtResTotal" runat="server" CssClass="nn-input calc-trigger" />
                        <span class="nn-calc-hint">Nota Crédito (+)</span>
                    </div>
                    <div class="nn-field">
                        <label>Intereses Calculados ($)</label>
                        <asp:TextBox ID="txtResInteres" runat="server" CssClass="nn-input" ReadOnly="true" />
                        <span class="nn-calc-hint">Total con Intereses - Capital</span>
                    </div>
                    <div class="nn-field">
                        <label>Deuda Compensada / NC (-) ($)</label>
                        <asp:TextBox ID="txtResCompensada" runat="server" CssClass="nn-input calc-trigger" Text="0.00" />
                        <span class="nn-calc-hint">Nota Crédito (-)</span>
                    </div>
                    <div class="nn-field">
                        <label>Neto Devuelto SRI ($)</label>
                        <asp:TextBox ID="txtResNeto" runat="server" CssClass="nn-input" ReadOnly="true" />
                        <span class="nn-calc-hint">Total - Deuda Compensada</span>
                    </div>
                    <div class="nn-field">
                        <label>Forma de Pago</label>
                        <asp:DropDownList ID="ddlResFormaPago" runat="server" CssClass="nn-input">
                            <asp:ListItem Value="NOTA DE CREDITO" Text="Nota de crédito" Selected="True" />
                            <asp:ListItem Value="BANCO" Text="Banco / Transferencia" />
                            <asp:ListItem Value="NO APLICA" Text="No aplica" />
                        </asp:DropDownList>
                        <span class="nn-calc-hint nn-empty-hint">&nbsp;</span>
                    </div>
                    <div class="nn-field" style="display:none;">
                        <label>Nro. Nota de Crédito</label>
                        <asp:TextBox ID="txtResNotaCredito" runat="server" CssClass="nn-input" MaxLength="100" />
                        <span class="nn-calc-hint nn-empty-hint">&nbsp;</span>
                    </div>
                    <div class="nn-field">
                        <label>Código de Endoso / Depósito</label>
                        <asp:TextBox ID="txtCodigoEndoso" runat="server" CssClass="nn-input" MaxLength="100" />
                        <span class="nn-calc-hint">Referencia de endoso NCD</span>
                    </div>
                    <div class="nn-field" style="display:none;">
                        <label>Fecha Acreditación Final</label>
                        <asp:TextBox ID="txtFechaAcreditacionFinal" runat="server" CssClass="nn-input" TextMode="Date" />
                        <span class="nn-calc-hint">Al ingresar fecha se finaliza</span>
                    </div>
                    <div class="nn-field" style="justify-content: flex-end;">
                        <label class="nn-empty-hint">&nbsp;</label>
                        <asp:HyperLink ID="lnkIrALiquidacionComercial" runat="server" Text="Ir a Liquidación Comercial ↗" CssClass="nn-btn nn-btn-secondary" Visible="false" Target="_blank" style="height:38px; line-height:22px; box-sizing:border-box;" />
                        <span class="nn-calc-hint nn-empty-hint">&nbsp;</span>
                    </div>
                </div>
            </div>

            <!-- BLOQUE 2: NEGOCIACIÓN Y DESCUENTO (HOJAS NOTAS Y BOLSA) -->
            <div class="nn-section-box">
                <div class="nn-section-head">
                    <span>2. Negociación y Descuento en Bolsa (Hojas Notas y Bolsa)</span>
                    <span style="font-size:11px; font-weight:normal; color:#64748b;">Reproduce fórmulas verificadas del modelo Excel</span>
                </div>
                <div class="nn-form-grid">
                    <div class="nn-field">
                        <label>ID Liquidación Bolsa</label>
                        <asp:TextBox ID="txtBuscarLoteBolsa" runat="server" CssClass="nn-input" placeholder="Ej. 22769" AutoPostBack="true" OnTextChanged="txtBuscarLoteBolsa_TextChanged" />
                        <asp:Label ID="lblMensajeLoteBolsa" runat="server" CssClass="nn-calc-hint" Text="Digite ID para asociar o autocompletar" />
                    </div>
                    <div class="nn-field">
                        <label>Tasa de Descuento (%)</label>
                        <asp:TextBox ID="txtTasaDescuento" runat="server" CssClass="nn-input calc-trigger" />
                        <span class="nn-calc-hint">Tasa aplicable de la negociación</span>
                    </div>
                    <div class="nn-field">
                        <label>Fecha de Liquidación</label>
                        <asp:TextBox ID="txtFechaLiquidacion" runat="server" CssClass="nn-input calc-trigger" TextMode="Date" />
                        <span class="nn-calc-hint nn-empty-hint">&nbsp;</span>
                    </div>
                    <div class="nn-field">
                        <label>Valor Descuento ($)</label>
                        <asp:TextBox ID="txtValorDescuento" runat="server" CssClass="nn-input" ReadOnly="true" />
                        <span class="nn-calc-hint">Total NC * Tasa Descuento</span>
                    </div>
                    <div class="nn-field">
                        <label>Subtotal a Liquidar ($)</label>
                        <asp:TextBox ID="txtSubtotalALiquidar" runat="server" CssClass="nn-input" ReadOnly="true" />
                        <span class="nn-calc-hint">Total NC - Valor Descuento</span>
                    </div>
                    <div class="nn-field">
                        <label>% Comisión</label>
                        <asp:TextBox ID="txtPorcentajeComision" runat="server" CssClass="nn-input calc-trigger" Text="0.00" />
                        <span class="nn-calc-hint nn-empty-hint">&nbsp;</span>
                    </div>
                    <div class="nn-field">
                        <label>Valor Comisión ($)</label>
                        <asp:TextBox ID="txtValorComision" runat="server" CssClass="nn-input" ReadOnly="true" />
                        <span class="nn-calc-hint">Total NC * % Comisión</span>
                    </div>
                    <div class="nn-field">
                        <label>Subtotal después de Comisión ($)</label>
                        <asp:TextBox ID="txtSubtotal" runat="server" CssClass="nn-input" ReadOnly="true" />
                        <span class="nn-calc-hint">Subtotal Liq. - Comisión</span>
                    </div>
                    <div class="nn-field">
                        <label>Saldo según Sistema ($)</label>
                        <asp:TextBox ID="txtSaldoSistema" runat="server" CssClass="nn-input calc-trigger" ReadOnly="true" />
                        <span class="nn-calc-hint">Cartera consultada en CRM</span>
                    </div>
                    <div class="nn-field">
                        <label>Valor Pendiente Números ($)</label>
                        <asp:TextBox ID="txtValorPendienteNumeros" runat="server" CssClass="nn-input calc-trigger" Text="0.00" />
                        <span class="nn-calc-hint nn-empty-hint">&nbsp;</span>
                    </div>
                    <div class="nn-field">
                        <label>Días Transcurridos hasta Neg.</label>
                        <asp:TextBox ID="txtDiasHastaNeg" runat="server" CssClass="nn-input" ReadOnly="true" />
                        <span class="nn-calc-hint">Fecha Liq. - Fecha Notif.</span>
                    </div>
                    <div class="nn-field">
                        <label>Días Neg. hasta Hoy</label>
                        <asp:TextBox ID="txtDiasDesdeNeg" runat="server" CssClass="nn-input" ReadOnly="true" />
                        <span class="nn-calc-hint">Hoy - Fecha Liq. (0 si F)</span>
                    </div>
                </div>
            </div>

            <!-- BLOQUE 3: DATOS DE PAGO Y LIQUIDACIÓN AL CLIENTE -->
            <div class="nn-section-box">
                <div class="nn-section-head">
                    <span>3. Liquidación de Valores y Pagos al Cliente (Hoja Notas)</span>
                </div>
                <div class="nn-form-grid">
                    <div class="nn-field">
                        <label>Banco</label>
                        <asp:TextBox ID="txtBanco" runat="server" CssClass="nn-input" placeholder="Ej. PICHINCHA, PRODUBANCO" />
                        <span class="nn-calc-hint nn-empty-hint">&nbsp;</span>
                    </div>
                    <div class="nn-field">
                        <label>Tipo Cuenta</label>
                        <asp:DropDownList ID="ddlTipoCuenta" runat="server" CssClass="nn-input">
                            <asp:ListItem Value="ah" Text="Ahorros (ah)" />
                            <asp:ListItem Value="cte" Text="Corriente (cte)" />
                        </asp:DropDownList>
                        <span class="nn-calc-hint nn-empty-hint">&nbsp;</span>
                    </div>
                    <div class="nn-field">
                        <label>Número de Cuenta</label>
                        <asp:TextBox ID="txtNumeroCuenta" runat="server" CssClass="nn-input" />
                        <span class="nn-calc-hint nn-empty-hint">&nbsp;</span>
                    </div>
                    <div class="nn-field">
                        <label>Correo Electrónico</label>
                        <asp:TextBox ID="txtCorreo" runat="server" CssClass="nn-input" TextMode="Email" />
                        <span class="nn-calc-hint nn-empty-hint">&nbsp;</span>
                    </div>
                    <div class="nn-field">
                        <label>Pago 1 Realizado ($)</label>
                        <asp:TextBox ID="txtPago1" runat="server" CssClass="nn-input calc-trigger" Text="0.00" />
                        <span class="nn-calc-hint nn-empty-hint">&nbsp;</span>
                    </div>
                    <div class="nn-field">
                        <label>Fecha Pago 1</label>
                        <asp:TextBox ID="txtFechaPago1" runat="server" CssClass="nn-input" TextMode="Date" />
                        <span class="nn-calc-hint nn-empty-hint">&nbsp;</span>
                    </div>
                    <div class="nn-field">
                        <label>Pago 2 Realizado ($)</label>
                        <asp:TextBox ID="txtPago2" runat="server" CssClass="nn-input calc-trigger" Text="0.00" />
                        <span class="nn-calc-hint nn-empty-hint">&nbsp;</span>
                    </div>
                    <div class="nn-field">
                        <label>Fecha Pago 2</label>
                        <asp:TextBox ID="txtFechaPago2" runat="server" CssClass="nn-input" TextMode="Date" />
                        <span class="nn-calc-hint nn-empty-hint">&nbsp;</span>
                    </div>
                    <div class="nn-field">
                        <label>Líquido a Transferir ($)</label>
                        <asp:TextBox ID="txtLiquidoTransferir" runat="server" CssClass="nn-input" ReadOnly="true" style="font-weight:700; color:#1e40af;" />
                        <span class="nn-calc-hint">Subtotal - Valor Pendiente</span>
                    </div>
                    <div class="nn-field">
                        <label>Saldo Pendiente ($)</label>
                        <asp:TextBox ID="txtSaldo" runat="server" CssClass="nn-input" ReadOnly="true" style="font-weight:700;" />
                        <span class="nn-calc-hint">Líquido - Pago 1 - Pago 2</span>
                    </div>
                    <div class="nn-field">
                        <label>Indicador Pendiente ($)</label>
                        <asp:TextBox ID="txtIndicadorPendiente" runat="server" CssClass="nn-input" ReadOnly="true" />
                        <span class="nn-calc-hint">Fórmula condicional de Excel</span>
                    </div>
                    <div class="nn-field">
                        <label class="nn-empty-hint">&nbsp;</label>
                        <div style="height:38px; display:flex; align-items:center; padding:0 10px; color:#1e3a8a; font-size:12px; font-weight:700; background:#eff6ff; border-radius:8px; border:1px solid #bfdbfe;">
                            <i class="bi bi-bar-chart-line" style="margin-right:6px;"></i> Resumen Liquidación
                        </div>
                        <span class="nn-calc-hint nn-empty-hint">&nbsp;</span>
                    </div>
                    <div class="nn-field" style="grid-column: 1 / -1;">
                        <label>Observaciones</label>
                        <asp:TextBox ID="txtObservaciones" runat="server" CssClass="nn-input" TextMode="MultiLine" Rows="2" />
                    </div>
                </div>
            </div>

            <!-- HISTÓRICO DE TRÁMITES FINALIZADOS (OCULTO POR DEFECTO) -->
            <div style="margin-top: 18px; padding-top: 14px; border-top: 1px solid #e2e8f0;">
                <div style="display:flex; justify-content:space-between; align-items:center; flex-wrap:wrap; gap:10px;">
                    <button type="button" id="btnToggleHistoricoForm" class="nn-btn nn-btn-secondary" onclick="toggleHistoricoForm();" style="display:inline-flex; align-items:center; gap:8px;">
                        <i class="bi bi-clock-history"></i> Ver Histórico de Finalizados (<span id="lblCountFinalizadosFormSpan"><asp:Literal ID="litCountFinalizadosForm" runat="server">0</asp:Literal></span>)
                    </button>
                    <span style="font-size:11px; color:#64748b;">Consulte los trámites y notas guardadas previamente</span>
                </div>
                <div id="pnlHistoricoForm" style="display:none; margin-top: 12px; overflow-x:auto; background:#f0fdf4; border:1.5px solid #86efac; border-radius:10px; padding:12px; box-shadow:0 2px 6px rgba(22,101,52,0.06);">
                    <div style="font-size:13px; font-weight:700; color:#166534; margin-bottom:8px; display:flex; align-items:center; gap:6px;">
                        <i class="bi bi-check-circle-fill" style="color:#15803d;"></i> Histórico de Trámites Guardados y Finalizados (F)
                    </div>
                    <div style="overflow-x: auto; background: #ffffff; border-radius: 8px; border: 1px solid #dcfce7;">
                        <asp:GridView ID="gvHistoricoForm" runat="server" AutoGenerateColumns="false" CssClass="nn-grid" EmptyDataText="No se registran trámites finalizados aún." OnRowCommand="gvNotas_RowCommand">
                            <Columns>
                                <asp:BoundField DataField="CodigoProceso" HeaderText="Proceso" />
                                <asp:BoundField DataField="TramiteSri" HeaderText="Trámite SRI" />
                                <asp:BoundField DataField="Cliente" HeaderText="Cliente" />
                                <asp:BoundField DataField="Ruc" HeaderText="RUC / C.I." />
                                <asp:BoundField DataField="TipoTramite" HeaderText="Servicio" />
                                <asp:BoundField DataField="NroResolucion" HeaderText="Resolución SRI" />
                                <asp:BoundField DataField="CodigoEndoso" HeaderText="Cód. Endoso" />
                            <asp:BoundField DataField="LiquidacionId" HeaderText="ID Liquidación" />
                                <asp:BoundField DataField="CapitalAprobado" HeaderText="Capital ($)" DataFormatString="{0:N2}" />
                                <asp:BoundField DataField="TotalConIntereses" HeaderText="Total NC ($)" DataFormatString="{0:N2}" />
                                <asp:BoundField DataField="LiquidoATransferir" HeaderText="Líquido ($)" DataFormatString="{0:N2}" />
                                <asp:BoundField DataField="Saldo" HeaderText="Saldo ($)" DataFormatString="{0:N2}" />
                                <asp:TemplateField HeaderText="Estado">
                                    <ItemTemplate>
                                        <span class="nn-badge nn-badge-ok">FINALIZADO</span>
                                    </ItemTemplate>
                                </asp:TemplateField>
                                <asp:TemplateField HeaderText="Acción">
                                    <ItemTemplate>
                                        <asp:Button ID="btnSelFinalizadoForm" runat="server" Text="Gestionar" CssClass="nn-btn nn-btn-sm nn-btn-primary nn-btn-manage"
                                            CommandName="SeleccionarTramite" CommandArgument='<%# Eval("TramiteId") %>' CausesValidation="false" />
                                    </ItemTemplate>
                                </asp:TemplateField>
                            </Columns>
                        </asp:GridView>
                    </div>
                </div>
            </div>

            <div style="margin-top: 15px; min-height: 20px;">
                <asp:Label ID="lblDetalleMensaje" runat="server" CssClass="nn-calc-hint" style="display:block; font-size:13px; font-weight:600;" />
            </div>
            <div class="nn-actions">
                <asp:Button ID="btnCancelar" runat="server" Text="Cancelar" CssClass="nn-btn nn-btn-outline nn-btn-cancel" CausesValidation="false" OnClick="btnCancelar_Click" />
                <asp:Button ID="btnGuardarBorrador" runat="server" Text="Guardar Borrador" CssClass="nn-btn nn-btn-secondary nn-btn-draft" CausesValidation="false" OnClick="btnGuardarBorrador_Click" />
                <asp:Button ID="btnGuardarYCerrar" runat="server" Text="Guardar y Cerrar" CssClass="nn-btn nn-btn-primary nn-btn-save" CausesValidation="false" OnClick="btnGuardarYCerrar_Click" />
            </div>
        </asp:Panel>
    </asp:Panel>

    <!-- PANEL TAB 2: BOLSA DE NEGOCIACIÓN -->
    <asp:Panel ID="pnlTabBolsa" runat="server" style="display:none;">
        <div class="nn-card">
            <div class="nn-card-title">
                <i class="bi bi-graph-up-arrow"></i> Negociaciones en Casa de Valores (Hoja Bolsa)
            </div>
            <p style="font-size:13px; color:#64748b; margin-top:0;">
                Registro y trazabilidad de los paquetes bursátiles negociados. Cada liquidación define la tasa aplicable para las notas de crédito asignadas.
            </p>

            <!-- REGISTRAR NUEVA NEGOCIACIÓN EN BOLSA -->
            <div class="nn-section-box">
                <div class="nn-section-head">
                    <span><i class="bi bi-plus-circle"></i> Agregar / Actualizar Negociación en Bolsa</span>
                </div>
                <div class="nn-form-grid">
                    <div class="nn-field">
                        <label>Fecha de Negociación *</label>
                        <asp:TextBox ID="txtBolsaFecha" runat="server" CssClass="nn-input" TextMode="Date" />
                    </div>
                    <div class="nn-field">
                        <label>ID Liquidación (Lote) *</label>
                        <asp:TextBox ID="txtBolsaLiquidacionId" runat="server" CssClass="nn-input" placeholder="Ej. 25354" AutoPostBack="true" OnTextChanged="txtBolsaLiquidacionId_TextChanged" />
                        <asp:Label ID="lblMensajeBolsaId" runat="server" CssClass="nn-calc-hint" Text="Digite el ID para autocompletar" style="display:block; min-height:16px;" />
                    </div>
                    <div class="nn-field">
                        <label>Valor Negociado ($) *</label>
                        <asp:TextBox ID="txtBolsaValorNegociado" runat="server" CssClass="nn-input bolsa-trigger" />
                    </div>
                    <div class="nn-field">
                        <label>Valor Acreditado ($) *</label>
                        <asp:TextBox ID="txtBolsaValorAcreditado" runat="server" CssClass="nn-input bolsa-trigger" />
                    </div>
                    <div class="nn-field">
                        <label>Tasa Negociada (%)</label>
                        <asp:TextBox ID="txtBolsaTasaNegociada" runat="server" CssClass="nn-input" />
                        <span class="nn-calc-hint">Valor Acreditado / Valor Negociado</span>
                    </div>
                    <div class="nn-field">
                        <label>Comisión ($)</label>
                        <asp:TextBox ID="txtBolsaComision" runat="server" CssClass="nn-input" />
                        <span class="nn-calc-hint">Valor Negociado - Valor Acreditado</span>
                    </div>
                    <div class="nn-field">
                        <label>Tasa Aplicable (%)</label>
                        <asp:TextBox ID="txtBolsaTasaAplicable" runat="server" CssClass="nn-input" style="font-weight:700; color:#1e40af;" />
                        <span class="nn-calc-hint">1 - Tasa Negociada</span>
                    </div>
                </div>
                <div style="margin-top: 16px;">
                    <asp:Button ID="btnGuardarBolsa" runat="server" Text="Guardar Negociación Bolsa" CssClass="nn-btn nn-btn-primary nn-btn-bolsa" CausesValidation="false" OnClick="btnGuardarBolsa_Click" />
                </div>
            </div>

            <!-- HISTÓRICO DE NEGOCIACIONES EN BOLSA (OCULTO POR DEFECTO) -->
            <div style="margin-top: 24px; padding-top: 18px; border-top: 1px solid #e2e8f0;">
                <div style="display:flex; justify-content:space-between; align-items:center; flex-wrap:wrap; gap:10px;">
                    <button type="button" id="btnToggleHistoricoBolsa" class="nn-btn nn-btn-secondary" onclick="toggleHistoricoBolsa();" style="display:inline-flex; align-items:center; gap:8px;">
                        <i class="bi bi-clock-history"></i> Ver Histórico de Negociaciones Guardadas (<span id="lblCountBolsaSpan"><asp:Literal ID="litCountBolsa" runat="server">0</asp:Literal></span>)
                    </button>
                    <span style="font-size:12px; color:#64748b;">Consulte los lotes bursátiles previamente registrados</span>
                </div>

                <div id="pnlHistoricoBolsa" style="display:none; margin-top: 16px; overflow-x: auto;">
                    <asp:GridView ID="gvBolsa" runat="server" AutoGenerateColumns="false" CssClass="nn-grid" EmptyDataText="No se registran negociaciones previas en bolsa." ShowFooter="true" OnRowDataBound="gvBolsa_RowDataBound">
                        <Columns>
                            <asp:BoundField DataField="FechaNegociacion" HeaderText="Fecha Negociación" DataFormatString="{0:dd/MM/yyyy}" />
                            <asp:BoundField DataField="LiquidacionId" HeaderText="ID Liquidación" />
                            <asp:BoundField DataField="ValorNegociado" HeaderText="Valor Negociado ($)" DataFormatString="{0:N2}" />
                            <asp:BoundField DataField="ValorAcreditado" HeaderText="Valor Acreditado ($)" DataFormatString="{0:N2}" />
                            <asp:TemplateField HeaderText="Tasa Negociada">
                                <ItemTemplate>
                                    <%# (Convert.ToDecimal(Eval("TasaNegociada")) * 100m).ToString("F4") %>%
                                </ItemTemplate>
                            </asp:TemplateField>
                            <asp:BoundField DataField="Comision" HeaderText="Comisión ($)" DataFormatString="{0:N2}" />
                            <asp:TemplateField HeaderText="Tasa Aplicable">
                                <ItemTemplate>
                                    <strong><%# (Convert.ToDecimal(Eval("TasaAplicable")) * 100m).ToString("F2") %>%</strong>
                                </ItemTemplate>
                            </asp:TemplateField>
                        </Columns>
                    </asp:GridView>
                </div>
            </div>
        </div>
    </asp:Panel>
        </ContentTemplate>
    </asp:UpdatePanel>
</div>

<script type="text/javascript">
    function ocultarLoaderGlobal() {
        try {
            if (window.AppGlobalLoader && typeof window.AppGlobalLoader.hide === 'function') {
                window.AppGlobalLoader.hide();
            }
            var loader = document.getElementById('appGlobalLoader');
            if (loader) {
                loader.classList.remove('is-visible');
                loader.style.display = 'none';
                loader.setAttribute('aria-hidden', 'true');
            }
            var returnLoader = document.getElementById('crmReturnLoadingOverlay');
            if (returnLoader) {
                returnLoader.style.display = 'none';
            }
            if (document.body) {
                document.body.classList.remove('app-is-loading');
            }
        } catch (e) {}
    }

    function cambiarPestana(tab) {
        ocultarLoaderGlobal();
        var pnlNotas = document.getElementById('<%= pnlTabNotas.ClientID %>');
        var pnlBolsa = document.getElementById('<%= pnlTabBolsa.ClientID %>');
        var btnNotas = document.getElementById('tabBtnNotas');
        var btnBolsa = document.getElementById('tabBtnBolsa');
        var hf = document.getElementById('<%= hfTabActiva.ClientID %>');

        if (tab === 'bolsa') {
            if (pnlNotas) pnlNotas.style.display = 'none';
            if (pnlBolsa) pnlBolsa.style.display = 'block';
            if (btnNotas) btnNotas.className = 'nn-tab-btn';
            if (btnBolsa) btnBolsa.className = 'nn-tab-btn active';
            if (hf) hf.value = 'bolsa';
        } else {
            if (pnlNotas) pnlNotas.style.display = 'block';
            if (pnlBolsa) pnlBolsa.style.display = 'none';
            if (btnNotas) btnNotas.className = 'nn-tab-btn active';
            if (btnBolsa) btnBolsa.className = 'nn-tab-btn';
            if (hf) hf.value = 'notas';
        }
    }

    function toggleHistoricoBolsa() {
        var pnl = document.getElementById('pnlHistoricoBolsa');
        var btn = document.getElementById('btnToggleHistoricoBolsa');
        if (!pnl) return;
        var estaOculto = (pnl.style.display === 'none' || pnl.style.display === '');
        pnl.style.display = estaOculto ? 'block' : 'none';
        if (btn) {
            var cntEl = document.getElementById('lblCountBolsaSpan');
            var num = cntEl ? cntEl.innerText : '';
            btn.innerHTML = estaOculto ? '<i class="bi bi-x-circle"></i> Ocultar Histórico de Negociaciones' : ('<i class="bi bi-clock-history"></i> Ver Histórico de Negociaciones Guardadas (' + num + ')');
        }
    }

    function toggleHistoricoFinalizados() {
        var pnl = document.getElementById('pnlHistoricoFinalizados');
        var btn = document.getElementById('btnToggleHistoricoFinalizados');
        if (!pnl) return;
        var estaOculto = (pnl.style.display === 'none' || pnl.style.display === '');
        pnl.style.display = estaOculto ? 'block' : 'none';
        if (btn) {
            var cntEl = document.getElementById('lblCountFinalizadosSpan');
            var num = cntEl ? cntEl.innerText : '0';
            btn.innerHTML = estaOculto ? '<i class="bi bi-x-circle"></i> Ocultar Histórico de Finalizados' : ('<i class="bi bi-clock-history"></i> Ver Histórico de Finalizados (' + num + ')');
        }
    }

    function toggleHistoricoForm() {
        var pnl = document.getElementById('pnlHistoricoForm');
        var btn = document.getElementById('btnToggleHistoricoForm');
        if (!pnl) return;
        var estaOculto = (pnl.style.display === 'none' || pnl.style.display === '');
        pnl.style.display = estaOculto ? 'block' : 'none';
        if (btn) {
            var cntEl = document.getElementById('lblCountFinalizadosFormSpan');
            var num = cntEl ? cntEl.innerText : '0';
            btn.innerHTML = estaOculto ? '<i class="bi bi-x-circle"></i> Ocultar Histórico de Finalizados' : ('<i class="bi bi-clock-history"></i> Ver Histórico de Finalizados (' + num + ')');
        }
    }

    function toggleHistoricoTramite() {
        toggleHistoricoForm();
    }

    function parseNum(val) {
        if (val === null || val === undefined) return 0;
        var str = val.toString().trim().replace(/[$ %]/g, '');
        if (!str) return 0;

        var hasDot = str.indexOf('.') !== -1;
        var hasComma = str.indexOf(',') !== -1;

        if (hasDot && hasComma) {
            if (str.lastIndexOf(',') > str.lastIndexOf('.')) {
                // Formato con miles en punto y decimal en coma (ej: 25.000,00)
                str = str.replace(/\./g, '').replace(',', '.');
            } else {
                // Formato con miles en coma y decimal en punto (ej: 25,000.00)
                str = str.replace(/,/g, '');
            }
        } else if (hasComma) {
            if (str.indexOf(',') !== str.lastIndexOf(',')) {
                str = str.replace(/,/g, '');
            } else {
                str = str.replace(',', '.');
            }
        } else if (hasDot) {
            if (str.indexOf('.') !== str.lastIndexOf('.')) {
                str = str.replace(/\./g, '');
            }
        }

        var num = parseFloat(str);
        return isNaN(num) ? 0 : num;
    }

    function formatNum(val) {
        if (val === null || val === undefined || isNaN(val)) return "0.00";
        return (Number(val) || 0).toFixed(2);
    }

    function recalcularNotas() {
        var capEl = document.getElementById('<%= txtResCapital.ClientID %>');
        var totEl = document.getElementById('<%= txtResTotal.ClientID %>');
        var compEl = document.getElementById('<%= txtResCompensada.ClientID %>');
        if (!totEl) return;

        var cap = parseNum(capEl ? capEl.value : 0);
        var tot = parseNum(totEl.value);
        var comp = parseNum(compEl ? compEl.value : 0);

        var interes = tot - cap;
        if (interes < 0) interes = 0;
        var neto = tot - comp;
        if (neto < 0) neto = 0;

        var txtInteres = document.getElementById('<%= txtResInteres.ClientID %>');
        if (txtInteres) txtInteres.value = formatNum(interes);

        var txtNeto = document.getElementById('<%= txtResNeto.ClientID %>');
        if (txtNeto) txtNeto.value = formatNum(neto);

        var tasaDescEl = document.getElementById('<%= txtTasaDescuento.ClientID %>');
        var tasaDesc = parseNum(tasaDescEl ? tasaDescEl.value : 0);
        var valDesc = tot * (tasaDesc / 100);
        var txtValDesc = document.getElementById('<%= txtValorDescuento.ClientID %>');
        if (txtValDesc) txtValDesc.value = formatNum(valDesc);

        var subLiq = tot - valDesc;
        var txtSubLiq = document.getElementById('<%= txtSubtotalALiquidar.ClientID %>');
        if (txtSubLiq) txtSubLiq.value = formatNum(subLiq);

        var porcComEl = document.getElementById('<%= txtPorcentajeComision.ClientID %>');
        var porcCom = parseNum(porcComEl ? porcComEl.value : 0);
        var valCom = tot * (porcCom / 100);
        var txtValCom = document.getElementById('<%= txtValorComision.ClientID %>');
        if (txtValCom) txtValCom.value = formatNum(valCom);

        var subtotal = subLiq - valCom;
        var txtSub = document.getElementById('<%= txtSubtotal.ClientID %>');
        if (txtSub) txtSub.value = formatNum(subtotal);

        var valPendEl = document.getElementById('<%= txtValorPendienteNumeros.ClientID %>');
        var valPend = parseNum(valPendEl ? valPendEl.value : 0);
        var liquido = subtotal - valPend;
        var txtLiq = document.getElementById('<%= txtLiquidoTransferir.ClientID %>');
        if (txtLiq) txtLiq.value = formatNum(liquido);

        var p1El = document.getElementById('<%= txtPago1.ClientID %>');
        var p2El = document.getElementById('<%= txtPago2.ClientID %>');
        var p1 = parseNum(p1El ? p1El.value : 0);
        var p2 = parseNum(p2El ? p2El.value : 0);
        var saldo = liquido - p1 - p2;
        var txtSaldo = document.getElementById('<%= txtSaldo.ClientID %>');
        if (txtSaldo) txtSaldo.value = formatNum(saldo);

        var saldoSisEl = document.getElementById('<%= txtSaldoSistema.ClientID %>');
        var saldoSis = parseNum(saldoSisEl ? saldoSisEl.value : 0);
        var txtInd = document.getElementById('<%= txtIndicadorPendiente.ClientID %>');
        if (txtInd) {
            if (saldo > 0.01 && saldo > saldoSis) {
                txtInd.value = formatNum(saldo - saldoSis);
            } else {
                txtInd.value = "0.00";
            }
        }
    }

    function recalcularBolsa() {
        var negEl = document.getElementById('<%= txtBolsaValorNegociado.ClientID %>');
        var acrEl = document.getElementById('<%= txtBolsaValorAcreditado.ClientID %>');
        if (!negEl || !acrEl) return;

        var neg = parseNum(negEl.value);
        var acr = parseNum(acrEl.value);

        var txtTNeg = document.getElementById('<%= txtBolsaTasaNegociada.ClientID %>');
        var txtCom = document.getElementById('<%= txtBolsaComision.ClientID %>');
        var txtTApli = document.getElementById('<%= txtBolsaTasaAplicable.ClientID %>');

        if (neg > 0 && acr > 0) {
            var tasaNeg = (acr / neg) * 100;
            var com = neg - acr;
            if (com < 0) com = 0;
            var tasaApli = (neg > 0) ? ((com / neg) * 100) : (100 - tasaNeg);

            if (txtTNeg) txtTNeg.value = tasaNeg.toFixed(4) + "%";
            if (txtCom) txtCom.value = formatNum(com);
            if (txtTApli) txtTApli.value = tasaApli.toFixed(2) + "%";
        } else if (neg === 0 && acr === 0) {
            if (txtTNeg) txtTNeg.value = "";
            if (txtCom) txtCom.value = "";
            if (txtTApli) txtTApli.value = "";
        }
    }

    function sincronizarVistaPestanas() {
        ocultarLoaderGlobal();
        var hf = document.getElementById('<%= hfTabActiva.ClientID %>');
        var tab = (hf && hf.value === 'bolsa') ? 'bolsa' : 'notas';
        cambiarPestana(tab);

        var calcInputs = document.querySelectorAll(".calc-trigger");
        calcInputs.forEach(function (inp) {
            inp.removeEventListener("input", recalcularNotas);
            inp.addEventListener("input", recalcularNotas);
            inp.removeEventListener("change", recalcularNotas);
            inp.addEventListener("change", recalcularNotas);
            inp.removeEventListener("keyup", recalcularNotas);
            inp.addEventListener("keyup", recalcularNotas);
        });

        var bolsaInputs = document.querySelectorAll(".bolsa-trigger");
        bolsaInputs.forEach(function (inp) {
            inp.removeEventListener("input", recalcularBolsa);
            inp.addEventListener("input", recalcularBolsa);
            inp.removeEventListener("change", recalcularBolsa);
            inp.addEventListener("change", recalcularBolsa);
            inp.removeEventListener("keyup", recalcularBolsa);
            inp.addEventListener("keyup", recalcularBolsa);
        });
    }

    if (window.Sys && Sys.WebForms && Sys.WebForms.PageRequestManager) {
        Sys.WebForms.PageRequestManager.getInstance().add_endRequest(function () {
            sincronizarVistaPestanas();
        });
    }

    document.addEventListener("DOMContentLoaded", function () {
        sincronizarVistaPestanas();
    });

    window.addEventListener('load', ocultarLoaderGlobal);
    window.addEventListener('pageshow', ocultarLoaderGlobal);
    setTimeout(ocultarLoaderGlobal, 50);
    setTimeout(ocultarLoaderGlobal, 300);
    setTimeout(ocultarLoaderGlobal, 1000);
</script>
</asp:Content>
