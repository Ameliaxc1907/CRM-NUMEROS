<%@ Page Title="Liquidaciones" Language="C#" MasterPageFile="~/Site1.Master" AutoEventWireup="true" CodeBehind="Liquidaciones.aspx.cs" Inherits="AspxMvc.GestionTributaria.Liquidaciones" %>

<asp:Content ID="Content1" ContentPlaceHolderID="head" runat="server">
    <link rel="stylesheet" href="https://cdn.jsdelivr.net/npm/bootstrap-icons@1.11.3/font/bootstrap-icons.min.css" />
    <style>
        .nn-liquidacion-resumen{width:100%;max-width:760px;border-collapse:collapse;font-size:13px}
        .nn-liquidacion-resumen td{padding:9px 12px;border-bottom:1px solid #e2e8f0}
        .nn-liquidacion-resumen td:last-child{text-align:right;white-space:nowrap;font-variant-numeric:tabular-nums}
        .nn-liquidacion-resumen tr:last-child{background:#eff6ff;font-size:17px;font-weight:800;color:#1d4ed8}
        .nn-card {
            background: #ffffff;
            border-radius: 12px;
            box-shadow: 0 4px 16px rgba(15, 23, 42, 0.06);
            border: 1px solid #e2e8f0;
            padding: 24px;
            margin-bottom: 24px;
        }
        .nn-card-title {
            font-size: 17px;
            font-weight: 700;
            color: #0f172a;
            margin-bottom: 18px;
            display: flex;
            align-items: center;
            gap: 10px;
        }
        .nn-filters {
            display: flex;
            flex-wrap: wrap;
            gap: 12px;
            align-items: flex-end;
            margin-bottom: 20px;
            padding: 16px;
            background: #f8fafc;
            border: 1px solid #e2e8f0;
            border-radius: 10px;
        }
        .nn-grid {
            width: 100%;
            border-collapse: separate;
            border-spacing: 0;
            font-size: 12.5px;
        }
        .nn-grid th {
            background: #f1f5f9;
            color: #1e293b;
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
        /* Tabla principal liquidaciones */
        .nn-grid-liq {
            min-width: 1400px;
        }
        .nn-grid-liq th {
            white-space: nowrap;
            font-size: 12px;
            padding: 9px 12px;
            vertical-align: middle;
        }
        .nn-grid-liq td {
            font-size: 12px;
            padding: 8px 12px;
            vertical-align: middle;
            white-space: nowrap;
        }
        .nn-grid-liq td.wrap-cell {
            white-space: normal;
            word-break: break-word;
        }
        .nn-btn {
            display: inline-flex;
            align-items: center;
            justify-content: center;
            padding: 8px 18px;
            border-radius: 6px;
            font-size: 13px;
            font-weight: 600;
            cursor: pointer;
            border: 1px solid transparent;
            text-decoration: none;
            transition: all 0.15s ease;
            gap: 6px;
        }
        .nn-btn-primary {
            background: #2563eb;
            color: #ffffff;
            box-shadow: 0 2px 6px rgba(37,99,235,0.18);
        }
        .nn-btn-primary:hover {
            background: #1d4ed8;
            box-shadow: 0 4px 12px rgba(37,99,235,0.28);
            transform: translateY(-1px);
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
        .nn-btn-copy {
            background: #0284c7;
            color: #ffffff;
            box-shadow: 0 2px 6px rgba(2,132,199,0.18);
        }
        .nn-btn-copy:hover {
            background: #0369a1;
            color: #ffffff;
            transform: translateY(-1px);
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
        .nn-actions {
            display: flex;
            justify-content: flex-end;
            gap: 12px;
            margin-top: 24px;
            padding-top: 18px;
            border-top: 1px solid #e2e8f0;
            align-items: center;
        }
        .nn-btn-cancel::before  { font-family: "bootstrap-icons"; content: "\F62A"; margin-right: 5px; font-size: 13px; }
        .nn-btn-draft::before   { font-family: "bootstrap-icons"; content: "\F4C3"; margin-right: 5px; font-size: 13px; }
        .nn-btn-save::before    { font-family: "bootstrap-icons"; content: "\F26E"; margin-right: 5px; font-size: 13px; }
        .nn-btn-search::before  { font-family: "bootstrap-icons"; content: "\F52A"; margin-right: 5px; font-size: 13px; }
        .nn-btn-clear::before   { font-family: "bootstrap-icons"; content: "\F659"; margin-right: 5px; font-size: 13px; }
        .nn-btn-manage::before  { font-family: "bootstrap-icons"; content: "\F4CA"; margin-right: 5px; font-size: 12px; }
    </style>
</asp:Content>

<asp:Content ID="Content2" ContentPlaceHolderID="MainContent" runat="server">
<asp:UpdatePanel ID="upLiquidaciones" runat="server" UpdateMode="Conditional">
<ContentTemplate>
    <div style="margin-bottom: 20px;">
        <h2 style="font-size: 22px; font-weight: 700; color: #1e3a8a; margin: 0 0 6px 0;">
            <i class="bi bi-cash-coin" style="color:#2563eb;"></i> Preparación de Liquidaciones al Cliente
        </h2>
        <p style="font-size: 13px; color: #64748b; margin: 0;">
            Etapa de cobranza y transferencias: Deducción de valores pendientes, registro de cuentas bancarias, control de pagos y cierre definitivo.
        </p>
    </div>

    <!-- MENSAJES DE ALERTA -->
    <asp:Panel ID="pnlMensaje" runat="server" Visible="false">
        <div id="divAlert" runat="server" class="nn-alert">
            <asp:Literal ID="litMensaje" runat="server" />
        </div>
    </asp:Panel>

    <!-- BANDEJA DE LIQUIDACIONES -->
    <div class="nn-card">
        <div class="nn-card-title">
            <i class="bi bi-wallet2"></i> Bandeja de Liquidaciones Negociadas
        </div>

        <div class="nn-filters">
            <div class="nn-field" style="flex: 1; min-width: 250px;">
                <label>Buscar por Cliente, RUC, Trámite, ID Liquidación o Resolución</label>
                <asp:TextBox ID="txtFiltroTexto" runat="server" CssClass="nn-input" placeholder="Ej. AZURIAN, 22769, 117012026..." />
            </div>
            <div class="nn-field">
                <label>Estado Liquidación</label>
                <asp:DropDownList ID="ddlFiltroEstado" runat="server" CssClass="nn-input">
                    <asp:ListItem Value="TODOS" Text="Todas las liquidaciones" />
                    <asp:ListItem Value="PENDIENTES" Text="Pendientes de transferencia" Selected="True" />
                    <asp:ListItem Value="FINALIZADOS" Text="Transferidas / Finalizadas (F)" />
                </asp:DropDownList>
            </div>
            <div class="nn-field">
                <label>Servicio</label>
                <asp:DropDownList ID="ddlFiltroServicio" runat="server" CssClass="nn-input">
                    <asp:ListItem Value="" Text="Todos los servicios autorizados" />
                    <asp:ListItem Value="DEVOLUCION DE RETENCION EN LA FUENTE DE IVA EMPRESAS" Text="1. Devolución de Retención en la Fuente de IVA Empresas" />
                    <asp:ListItem Value="DEVOLUCION DE RETENCION EN LA FUENTE DE IVA NATURALES" Text="2. Devolución de Retención en la Fuente de IVA Naturales" />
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
                    <i class="bi bi-clock-history"></i> Histórico Transferidas (<span id="lblCountFinalizadosSpan"><asp:Literal ID="litCountFinalizados" runat="server">0</asp:Literal></span>)
                </button>
            </div>
        </div>

        <!-- PANEL DESPLEGABLE HISTÓRICO FINALIZADAS -->
        <div id="pnlHistoricoFinalizados" style="display:none; margin-bottom: 20px; border: 1.5px solid #86efac; border-radius: 10px; background: #f0fdf4; padding: 14px; box-shadow: 0 2px 6px rgba(22,101,52,0.06);">
            <div style="display:flex; justify-content:space-between; align-items:center; margin-bottom:12px; flex-wrap:wrap; gap:8px;">
                <div style="display:flex; align-items:center; gap:8px;">
                    <i class="bi bi-check2-all" style="font-size:18px; color:#166534;"></i>
                    <strong style="color:#166534; font-size:14px;">Histórico de Liquidaciones Transferidas y Finalizadas</strong>
                </div>
                <span style="font-size:11px; color:#15803d;">Liquidaciones con acreditación o pagos registrados</span>
            </div>
            <div style="overflow-x: auto; background: #ffffff; border-radius: 8px; border: 1px solid #dcfce7;">
                <asp:GridView ID="gvHistoricoFinalizados" runat="server" AutoGenerateColumns="false" CssClass="nn-grid" EmptyDataText="No se registran liquidaciones finalizadas aún." OnRowCommand="gvLiquidaciones_RowCommand">
                    <Columns>
                        <asp:BoundField DataField="CodigoCliente" HeaderText="Cód. Cliente" HeaderStyle-HorizontalAlign="Center" ItemStyle-HorizontalAlign="Center" ItemStyle-Font-Bold="true" />
                        <asp:BoundField DataField="Cliente" HeaderText="Cliente" />
                        <asp:BoundField DataField="Ruc" HeaderText="RUC / C.I." />
                        <asp:BoundField DataField="TipoTramite" HeaderText="Servicio" />
                        <asp:BoundField DataField="Institucion" HeaderText="Institución" />
                        <asp:BoundField DataField="FechaIngreso" HeaderText="Fecha Ingreso" HeaderStyle-HorizontalAlign="Center" ItemStyle-HorizontalAlign="Center" />
                        <asp:BoundField DataField="Periodo" HeaderText="Periodo" />
                        <asp:BoundField DataField="Contestacion" HeaderText="Contestación" ItemStyle-Font-Bold="true" />
                        <asp:BoundField DataField="ValorAprobado" HeaderText="Valor Aprobado ($)" DataFormatString="{0:N2}" HeaderStyle-HorizontalAlign="Right" ItemStyle-HorizontalAlign="Right" />
                        <asp:BoundField DataField="ValorAprobadoIntereses" HeaderText="Total con Intereses ($)" DataFormatString="{0:N2}" HeaderStyle-HorizontalAlign="Right" ItemStyle-HorizontalAlign="Right" />
                        <asp:BoundField DataField="FormaPago" HeaderText="Forma de Pago" />
                        <asp:BoundField DataField="FechaAcreditacion" HeaderText="Fecha Acreditación" HeaderStyle-HorizontalAlign="Center" ItemStyle-HorizontalAlign="Center" />
                        <asp:BoundField DataField="LiquidoATransferir" HeaderText="Líquido a Transferir ($)" DataFormatString="{0:N2}" HeaderStyle-HorizontalAlign="Right" ItemStyle-HorizontalAlign="Right" ItemStyle-Font-Bold="true" />
                        <asp:TemplateField HeaderText="Estado" HeaderStyle-HorizontalAlign="Center" ItemStyle-HorizontalAlign="Center">
                            <ItemTemplate>
                                <span class="nn-badge nn-badge-ok">FINALIZADA</span>
                            </ItemTemplate>
                        </asp:TemplateField>
                        <asp:TemplateField HeaderText="Acción" HeaderStyle-HorizontalAlign="Center" ItemStyle-HorizontalAlign="Center">
                            <ItemTemplate>
                                <asp:Button ID="btnSeleccionarFinalizado" runat="server" Text="Gestionar" CssClass="nn-btn nn-btn-sm nn-btn-primary nn-btn-manage"
                                    CommandName="SeleccionarLiquidacion" CommandArgument='<%# Eval("TramiteId") %>' CausesValidation="false" />
                            </ItemTemplate>
                        </asp:TemplateField>
                    </Columns>
                </asp:GridView>
            </div>
        </div>

        <!-- GRILLA PRINCIPAL DE LIQUIDACIONES -->
        <div style="overflow-x: auto;">
            <asp:GridView ID="gvLiquidaciones" runat="server" AutoGenerateColumns="false"
                CssClass="nn-grid nn-grid-liq" EmptyDataText="No se encontraron liquidaciones negociadas."
                OnRowCommand="gvLiquidaciones_RowCommand"
                style="width:100%;">
                <Columns>
                    <asp:BoundField DataField="CodigoCliente" HeaderText="Cód. Cliente"
                        HeaderStyle-HorizontalAlign="Center" HeaderStyle-Width="75px"
                        ItemStyle-HorizontalAlign="Center" ItemStyle-Font-Bold="true" />
                    <asp:BoundField DataField="Cliente" HeaderText="Cliente"
                        HeaderStyle-Width="160px" />
                    <asp:BoundField DataField="Ruc" HeaderText="RUC / C.I."
                        HeaderStyle-Width="110px" />
                    <asp:BoundField DataField="TipoTramite" HeaderText="Servicio"
                        HeaderStyle-Width="150px" />
                    <asp:BoundField DataField="Institucion" HeaderText="Institución"
                        HeaderStyle-Width="90px" HeaderStyle-HorizontalAlign="Center"
                        ItemStyle-HorizontalAlign="Center" />
                    <asp:BoundField DataField="FechaIngreso" HeaderText="Fecha Ingreso"
                        HeaderStyle-Width="95px" HeaderStyle-HorizontalAlign="Center"
                        ItemStyle-HorizontalAlign="Center" />
                    <asp:BoundField DataField="Periodo" HeaderText="Periodo"
                        HeaderStyle-Width="80px" HeaderStyle-HorizontalAlign="Center"
                        ItemStyle-HorizontalAlign="Center" />
                    <asp:BoundField DataField="Contestacion" HeaderText="Contestación"
                        HeaderStyle-Width="160px" ItemStyle-Font-Bold="true" />
                    <asp:BoundField DataField="ValorAprobado" HeaderText="Val. Aprobado ($)"
                        DataFormatString="{0:N2}" HeaderStyle-Width="105px"
                        HeaderStyle-HorizontalAlign="Right" ItemStyle-HorizontalAlign="Right" />
                    <asp:BoundField DataField="ValorAprobadoIntereses" HeaderText="Total + Int. ($)"
                        DataFormatString="{0:N2}" HeaderStyle-Width="100px"
                        HeaderStyle-HorizontalAlign="Right" ItemStyle-HorizontalAlign="Right" />
                    <asp:BoundField DataField="FormaPago" HeaderText="Forma de Pago"
                        HeaderStyle-Width="100px" HeaderStyle-HorizontalAlign="Center"
                        ItemStyle-HorizontalAlign="Center" />
                    <asp:BoundField DataField="FechaAcreditacion" HeaderText="Fecha Acreditación"
                        HeaderStyle-Width="95px" HeaderStyle-HorizontalAlign="Center"
                        ItemStyle-HorizontalAlign="Center" />
                    <asp:BoundField DataField="LiquidoATransferir" HeaderText="Líquido ($)"
                        DataFormatString="{0:N2}" HeaderStyle-Width="90px"
                        HeaderStyle-HorizontalAlign="Right" ItemStyle-HorizontalAlign="Right"
                        ItemStyle-Font-Bold="true" />
                    <asp:TemplateField HeaderText="Estado" HeaderStyle-Width="95px"
                        HeaderStyle-HorizontalAlign="Center" ItemStyle-HorizontalAlign="Center">
                        <ItemTemplate>
                            <span class='<%# Eval("EstadoCalculado").ToString() == "F" ? "nn-badge nn-badge-ok" : "nn-badge nn-badge-pending" %>'>
                                <%# Eval("EstadoCalculado").ToString() == "F" ? "FINALIZADA" : "PENDIENTE" %>
                            </span>
                        </ItemTemplate>
                    </asp:TemplateField>
                    <asp:TemplateField HeaderText="Acción" HeaderStyle-Width="90px"
                        HeaderStyle-HorizontalAlign="Center" ItemStyle-HorizontalAlign="Center">
                        <ItemTemplate>
                            <asp:Button ID="btnSeleccionar" runat="server" Text="Gestionar" CssClass="nn-btn nn-btn-sm nn-btn-primary nn-btn-manage"
                                CommandName="SeleccionarLiquidacion" CommandArgument='<%# Eval("TramiteId") %>' CausesValidation="false" />
                        </ItemTemplate>
                    </asp:TemplateField>
                </Columns>
            </asp:GridView>
        </div>
    </div>

    <!-- PANEL DE DETALLE Y GESTIÓN DE LIQUIDACIÓN -->
    <asp:Panel ID="pnlDetalleLiquidacion" runat="server" Visible="false" CssClass="nn-card" style="margin-top: 24px;">
        <div class="nn-card-title">
            <span><i class="bi bi-pencil-square"></i> Gestión de Liquidación: <asp:Label ID="lblDetalleTitulo" runat="server" Text="—" /></span>
            <asp:HiddenField ID="hfTramiteId" runat="server" />
            <asp:HiddenField ID="hfIndiceDeudaEditar" runat="server" Value="-1" />
        </div>

        <asp:Panel ID="pnlResumenDevolucion" runat="server" Visible="false" CssClass="nn-section-box">
            <div class="nn-section-head">Detalle de la devolución y valor a entregar al cliente</div>
            <p><asp:Label ID="lblEstadoPreparacion" runat="server" /></p>
            <table class="nn-liquidacion-resumen">
                <tbody>
                    <tr><td>Valor solicitado al SRI</td><td>$ <asp:Label ID="lblSolicitadoSri" runat="server" /></td></tr>
                    <tr><td>Valor aprobado por el SRI</td><td>$ <asp:Label ID="lblAprobadoSri" runat="server" /></td></tr>
                    <tr><td>Neto SRI, incluidos intereses y compensaciones oficiales</td><td>$ <asp:Label ID="lblNetoSri" runat="server" /></td></tr>
                    <tr><td>Valor total del servicio</td><td>$ <asp:Label ID="lblServicioTotal" runat="server" /></td></tr>
                    <tr><td>Pagos previos del servicio reconocidos</td><td>$ <asp:Label ID="lblServicioPagado" runat="server" /></td></tr>
                    <tr><td>Saldo del servicio a descontar</td><td>− $ <asp:Label ID="lblServicioSaldo" runat="server" /></td></tr>
                    <tr><td>Descuento financiero pactado, si corresponde</td><td>− $ <asp:Label ID="lblDescuentoLiquidacion" runat="server" /></td></tr>
                    <tr><td>Otras deudas con Números, según detalle</td><td>− $ <asp:Label ID="lblOtrasDeudas" runat="server" /></td></tr>
                    <tr><td>Valor total a pagar al cliente</td><td>$ <asp:Label ID="lblResumenNeto" runat="server" /></td></tr>
                </tbody>
            </table>
            <p class="nn-calc-hint">La diferencia entre lo solicitado y lo aprobado por el SRI no es un cobro de Números. Preparar esta liquidación no confirma el ingreso del dinero ni registra pagos. La revisión y transferencia por Contable quedan pendientes.</p>
        </asp:Panel>

        <!-- 1. DESGLOSE DE DEUDAS EN CARTERA / SERVICIOS ADEUDADOS -->
        <div class="nn-section-box">
            <div class="nn-section-head">
                <span><i class="bi bi-wallet-fill"></i> Otras deudas con Números (sin repetir el servicio de esta devolución)</span>
                <span style="font-size:11px; font-weight:normal; color:#64748b;">Deudas del cliente extraídas de cartera o agregadas manualmente</span>
            </div>

            <!-- Grilla de deudas actuales -->
            <div style="overflow-x: auto; margin-bottom: 14px;">
                <asp:GridView ID="gvDeudasCliente" runat="server" AutoGenerateColumns="false" CssClass="nn-grid" EmptyDataText="El cliente no registra deudas en cartera o fueron saldadas." OnRowCommand="gvDeudasCliente_RowCommand">
                    <Columns>
                        <asp:BoundField DataField="Servicio" HeaderText="Servicio Endeudado" />
                        <asp:BoundField DataField="NumeroDocumento" HeaderText="Proceso / Documento" />
                        <asp:BoundField DataField="Monto" HeaderText="Saldo Adeudado ($)" DataFormatString="{0:N2}" HeaderStyle-HorizontalAlign="Right" ItemStyle-HorizontalAlign="Right" ItemStyle-Font-Bold="true" />
                        <asp:TemplateField HeaderText="Acción" HeaderStyle-HorizontalAlign="Center" ItemStyle-HorizontalAlign="Center" HeaderStyle-Width="150px">
                            <ItemTemplate>
                                <asp:LinkButton ID="btnEditarDeuda" runat="server" Text="<i class='bi bi-pencil-square'></i> Editar" CssClass="nn-btn nn-btn-sm nn-btn-outline"
                                    style="color:#0284c7; border-color:#7dd3fc; margin-right:4px;" CommandName="EditarDeuda" CommandArgument='<%# Container.DataItemIndex %>' CausesValidation="false" />
                                <asp:LinkButton ID="btnEliminarDeuda" runat="server" Text="<i class='bi bi-trash'></i> Quitar" CssClass="nn-btn nn-btn-sm nn-btn-outline"
                                    style="color:#dc2626; border-color:#fca5a5;" CommandName="EliminarDeuda" CommandArgument='<%# Container.DataItemIndex %>' CausesValidation="false" />
                            </ItemTemplate>
                        </asp:TemplateField>
                    </Columns>
                </asp:GridView>
            </div>

            <!-- Formulario para agregar deudas manualmente o editar servicio adeudado -->
            <div style="background: #ffffff; border: 1.5px dashed #cbd5e1; border-radius: 8px; padding: 14px;">
                <div style="font-size: 12px; font-weight: 700; color: #1e3a8a; margin-bottom: 10px;">
                    <i class="bi bi-pencil-square"></i> <asp:Label ID="lblTituloSeccionDeuda" runat="server" Text="Agregar Deuda Manualmente o Seleccionar Servicio Adeudado:" />
                </div>
                <div style="display: flex; flex-wrap: wrap; gap: 12px; align-items: flex-end;">
                    <div class="nn-field" style="flex: 2; min-width: 220px;">
                        <label style="font-size: 11px;">Servicio Endeudado:</label>
                        <asp:DropDownList ID="ddlServiciosDeuda" runat="server" CssClass="nn-input" />
                    </div>
                    <div class="nn-field" style="flex: 1.5; min-width: 150px;">
                        <label style="font-size: 11px;">Proceso / Nro. Venta / Detalle:</label>
                        <asp:TextBox ID="txtDetalleNuevaDeuda" runat="server" CssClass="nn-input" placeholder="Ej. 2026-560 / Cartera" />
                    </div>
                    <div class="nn-field" style="flex: 1; min-width: 120px;">
                        <label style="font-size: 11px;">Monto Adeudado ($):</label>
                        <asp:TextBox ID="txtMontoNuevaDeuda" runat="server" CssClass="nn-input" placeholder="0.00" />
                    </div>
                    <div class="nn-field" style="display:flex; gap:6px;">
                        <asp:Button ID="btnAgregarDeuda" runat="server" Text="+ Agregar Deuda" CssClass="nn-btn nn-btn-secondary nn-btn-sm" CausesValidation="false" OnClick="btnAgregarDeuda_Click" style="height:38px;" />
                        <asp:Button ID="btnCancelarEdicionDeuda" runat="server" Text="Cancelar" CssClass="nn-btn nn-btn-outline nn-btn-sm" CausesValidation="false" OnClick="btnCancelarEdicionDeuda_Click" Visible="false" style="height:38px;" />
                    </div>
                </div>
            </div>
        </div>

        <!-- 2. DATOS DEL CLIENTE, CUENTA BANCARIA Y LIQUIDACIÓN -->
        <div class="nn-section-box">
            <div class="nn-section-head">
                <span>Datos del Cliente, Cuenta Bancaria y Liquidación</span>
                <span style="font-size:11px; font-weight:normal; color:#64748b;">Información del cliente, valores calculados y cuenta para la transferencia</span>
            </div>
            <div class="nn-form-grid">
                <div class="nn-field">
                    <label>Banco:</label>
                    <asp:TextBox ID="txtBanco" runat="server" CssClass="nn-input" list="dlBancosEcuador" placeholder="Escriba o seleccione un banco..." autocomplete="off" />
                    <datalist id="dlBancosEcuador">
                        <option value="BANCO PICHINCHA" />
                        <option value="BANCO GUAYAQUIL" />
                        <option value="BANCO DEL PACÍFICO" />
                        <option value="PRODUBANCO - GRUPO PROMERICA" />
                        <option value="BANCO BOLIVARIANO" />
                        <option value="BANCO INTERNACIONAL" />
                        <option value="BANCO DEL AUSTRO" />
                        <option value="BANCO DE MACHALA" />
                        <option value="BANCO SOLIDARIO" />
                        <option value="BANCO PROCREDIT" />
                        <option value="BANCO GENERAL RUMIÑAHUI (BGR)" />
                        <option value="BANCO DE LOJA" />
                        <option value="BANCO D-MIRO" />
                        <option value="BANCO AMAZONAS" />
                        <option value="BANCO COOPNACIONAL" />
                        <option value="BANCO DEL LITORAL" />
                        <option value="BANCO CAPITAL" />
                        <option value="BANCO FINCA" />
                        <option value="BANCO VISIONFUND ECUADOR" />
                        <option value="BANCO DE DESARROLLO DEL ECUADOR (BDE)" />
                        <option value="BANECUADOR B.P." />
                        <option value="BIESS" />
                        <option value="MUTUALISTA PICHINCHA" />
                        <option value="MUTUALISTA AZUAY" />
                        <option value="MUTUALISTA IMBABURA" />
                        <option value="COOPERATIVA JEP" />
                        <option value="COOPERATIVA POLICÍA NACIONAL" />
                        <option value="COOPERATIVA 29 DE OCTUBRE" />
                        <option value="COOPERATIVA ALIANZA DEL VALLE" />
                        <option value="COOPERATIVA ANDALUCÍA" />
                        <option value="COOPERATIVA RIOBAMBA" />
                        <option value="COOPERATIVA CACPECO" />
                        <option value="COOPERATIVA OSCUS" />
                        <option value="COOPERATIVA SAN FRANCISCO" />
                        <option value="COOPERATIVA ATUNTAQUI" />
                        <option value="COOPERATIVA TULCÁN" />
                        <option value="COOPERATIVA PABLO MUÑOZ VEGA" />
                        <option value="COOPERATIVA 15 DE ABRIL" />
                        <option value="COOPERATIVA COOPROGRESO" />
                        <option value="COOPERATIVA CÁMARA DE COMERCIO DE AMBATO" />
                        <option value="COOPERATIVA CHIBULEO" />
                        <option value="COOPERATIVA KURIÑAN" />
                        <option value="COOPERATIVA SANTA ROSA" />
                    </datalist>
                </div>
                <div class="nn-field">
                    <label>Tipo:</label>
                    <asp:DropDownList ID="ddlTipoCuenta" runat="server" CssClass="nn-input">
                        <asp:ListItem Value="Ahorros" Text="Ahorros" />
                        <asp:ListItem Value="Corriente" Text="Corriente" />
                        <asp:ListItem Value="ah" Text="Ahorros (ah)" />
                        <asp:ListItem Value="cte" Text="Corriente (cte)" />
                    </asp:DropDownList>
                </div>
                <div class="nn-field">
                    <label>Número cuenta:</label>
                    <asp:TextBox ID="txtNumeroCuenta" runat="server" CssClass="nn-input" placeholder="Ej. 406021785209" />
                </div>
                <div class="nn-field">
                    <label>Nombre:</label>
                    <asp:TextBox ID="txtNombreCliente" runat="server" CssClass="nn-input" placeholder="Nombre / Razón Social" />
                </div>
                <div class="nn-field">
                    <label>RUC\identificación:</label>
                    <asp:TextBox ID="txtIdentificacion" runat="server" CssClass="nn-input" placeholder="RUC o Cédula" />
                </div>
                <div class="nn-field">
                    <label>Correo:</label>
                    <asp:TextBox ID="txtCorreo" runat="server" CssClass="nn-input" TextMode="Email" placeholder="cliente@correo.com" />
                </div>
                <div class="nn-field">
                    <label>Celular:</label>
                    <asp:TextBox ID="txtCelular" runat="server" CssClass="nn-input" placeholder="Ej. 0987470811" />
                </div>
                <div class="nn-field">
                    <label>Subtotal Negociado ($):</label>
                    <asp:TextBox ID="txtSubtotalRef" runat="server" CssClass="nn-input" ReadOnly="true" style="background:#f1f5f9; cursor:not-allowed;" />
                    <span class="nn-calc-hint">Base de la negociación</span>
                </div>
                <div class="nn-field">
                    <label>Fecha de acreditación:</label>
                    <asp:TextBox ID="txtFechaAcreditacionReferencia" runat="server" CssClass="nn-input" TextMode="Date" ReadOnly="true" />
                    <span class="nn-calc-hint">Registrada en Seguimiento de Trámites</span>
                </div>
                <div class="nn-field">
                    <label style="color:#b45309; font-weight:800;">VALOR PENDIENTE NÚMEROS ($):</label>
                    <asp:TextBox ID="txtValorPendienteNumeros" runat="server" ReadOnly="true" CssClass="nn-input liq-trigger" placeholder="0.00" style="border-color:#f59e0b; font-weight:700; background:#fffbeb;" />
                    <span class="nn-calc-hint">Suma del detalle de otras deudas</span>
                </div>
                <div class="nn-field">
                    <label style="color:#1d4ed8; font-weight:800;">LÍQUIDO A TRANSFERIR ($):</label>
                    <asp:TextBox ID="txtLiquidoTransferir" runat="server" CssClass="nn-input" ReadOnly="true" style="background:#eff6ff; border-color:#3b82f6; color:#1d4ed8; font-weight:700; cursor:not-allowed;" />
                    <span class="nn-calc-hint">Subtotal - Valor Pendiente</span>
                </div>
            </div>
        </div>

        <div style="margin-top: 15px; min-height: 20px;">
            <asp:Label ID="lblDetalleMensaje" runat="server" CssClass="nn-calc-hint" style="display:block; font-size:13px; font-weight:600;" />
        </div>

        <div class="nn-actions">
            <asp:Button ID="btnCancelar" runat="server" Text="Cancelar" CssClass="nn-btn nn-btn-outline nn-btn-cancel" CausesValidation="false" OnClick="btnCancelar_Click" />
            <asp:Button ID="btnGuardarBorrador" runat="server" Text="Guardar Borrador" CssClass="nn-btn nn-btn-secondary nn-btn-draft" CausesValidation="false" OnClick="btnGuardarBorrador_Click" />
            <asp:Button ID="btnGuardarLiquidacion" runat="server" Text="Preparar liquidación" CssClass="nn-btn nn-btn-primary nn-btn-save" CausesValidation="false" OnClick="btnGuardarLiquidacion_Click" />
        </div>
    </asp:Panel>

</ContentTemplate>
</asp:UpdatePanel>

<script type="text/javascript">
    function toggleHistoricoFinalizados() {
        var pnl = document.getElementById('pnlHistoricoFinalizados');
        var btn = document.getElementById('btnToggleHistoricoFinalizados');
        if (!pnl) return;
        var estaOculto = (pnl.style.display === 'none' || pnl.style.display === '');
        pnl.style.display = estaOculto ? 'block' : 'none';
        if (btn) {
            var cntEl = document.getElementById('lblCountFinalizadosSpan');
            var num = cntEl ? cntEl.innerText : '0';
            btn.innerHTML = estaOculto ? '<i class="bi bi-x-circle"></i> Ocultar Histórico' : ('<i class="bi bi-clock-history"></i> Histórico Transferidas (' + num + ')');
        }
    }

    function parseNum(val) {
        if (val === null || val === undefined) return 0;
        var str = val.toString().trim().replace(/[$ %]/g, '');
        if (!str) return 0;

        var hasDot = str.indexOf('.') !== -1;
        var hasComma = str.indexOf(',') !== -1;

        if (hasDot && hasComma) {
            if (str.lastIndexOf(',') > str.lastIndexOf('.')) {
                str = str.replace(/\./g, '').replace(',', '.');
            } else {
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

    function recalcularLiquidacion() {
        var subEl = document.getElementById('<%= txtSubtotalRef.ClientID %>');
        var pendEl = document.getElementById('<%= txtValorPendienteNumeros.ClientID %>');
        var liqEl = document.getElementById('<%= txtLiquidoTransferir.ClientID %>');
        if (!subEl || !liqEl) return;

        var sub = parseNum(subEl.value);
        var pend = parseNum(pendEl ? pendEl.value : 0);
        var liq = sub - pend;
        liqEl.value = formatNum(liq);
        var resumen = document.getElementById('<%= lblResumenNeto.ClientID %>');
        var deudas = document.getElementById('<%= lblOtrasDeudas.ClientID %>');
        if (resumen) resumen.textContent = formatNum(liq);
        if (deudas) deudas.textContent = formatNum(pend);
    }

    function initLiquidacionesEvents() {
        var triggers = document.querySelectorAll(".liq-trigger");
        triggers.forEach(function (inp) {
            inp.removeEventListener("input", recalcularLiquidacion);
            inp.addEventListener("input", recalcularLiquidacion);
            inp.removeEventListener("change", recalcularLiquidacion);
            inp.addEventListener("change", recalcularLiquidacion);
            inp.removeEventListener("keyup", recalcularLiquidacion);
            inp.addEventListener("keyup", recalcularLiquidacion);
        });
    }

    if (window.Sys && Sys.WebForms && Sys.WebForms.PageRequestManager) {
        Sys.WebForms.PageRequestManager.getInstance().add_endRequest(function () {
            initLiquidacionesEvents();
        });
    }

    document.addEventListener("DOMContentLoaded", function () {
        initLiquidacionesEvents();
    });
</script>
</asp:Content>
