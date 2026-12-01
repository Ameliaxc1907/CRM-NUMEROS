<%@ Control Language="C#" AutoEventWireup="true" CodeBehind="OrdenesDevolucionesGestion.ascx.cs" Inherits="AspxMvc.GestionTributaria.OrdenesDevolucionesGestion" %>
<style>
.odg{margin:16px 0;font:13px 'Segoe UI',sans-serif;color:#264761;text-align:left}.odg *{box-sizing:border-box}.odg-card{border:1px solid #cce2f5;border-radius:14px;background:#fff;overflow:hidden}.odg h2{font-size:19px;margin:0;padding:20px;background:#ecf7ff;color:#075985}.odg-message{display:block;margin:12px 0;white-space:normal}.odg-msg-ok{background:#ecfdf5;border:1px solid #86efac;color:#166534;padding:12px 16px;border-radius:8px;font-weight:600;font-size:13px}.odg-msg-err{background:#fef2f2;border:1px solid #fca5a5;color:#991b1b;padding:12px 16px;border-radius:8px;font-weight:600;font-size:13px}.odg-toolbar{display:flex;gap:10px;padding:15px}.odg-scroll{overflow-x:auto;overflow-y:visible}.odg table{border-collapse:collapse;width:100%;min-width:100%}.odg th{font-size:10px;line-height:1.25;text-transform:uppercase;background:#edf6fc;padding:9px 8px;text-align:left;vertical-align:middle}.odg td{padding:9px 8px;font-size:12px;line-height:1.35;border-bottom:1px solid #e3edf5;vertical-align:middle;overflow-wrap:normal;word-break:normal}.odg td:first-child,.odg td:nth-last-child(1),.odg td:nth-last-child(2),.odg td:nth-last-child(3),.odg th:first-child,.odg th:nth-last-child(1),.odg th:nth-last-child(2),.odg th:nth-last-child(3){white-space:nowrap}.odg td:nth-child(2),.odg td:nth-child(3){min-width:155px}.odg td:nth-child(4){min-width:95px}.odg td:nth-child(5),.odg td:nth-child(6),.odg td:nth-child(7),.odg td:nth-child(8){text-align:right;white-space:nowrap}.odg th:nth-child(5),.odg th:nth-child(6),.odg th:nth-child(7),.odg th:nth-child(8){text-align:right;max-width:105px}.odg .odg-btn{border:1px solid #b5d0e7;border-radius:8px;background:#fff;color:#075985;font-size:12px;font-weight:600;padding:10px 14px;cursor:pointer;display:inline-block;text-decoration:none;margin:0}.odg .odg-btn.primary{background:#1264bc;border-color:#1264bc;color:#fff}.odg .odg-input{width:100%;padding:10px 12px;border:1px solid #bfd4e7;border-radius:8px;background:#fff;min-height:40px;font:13px 'Segoe UI',sans-serif}.odg-toolbar .odg-input{max-width:420px}.odg label{display:block;font-weight:600;color:#456580;margin:0 0 7px}.odg-backdrop{position:fixed;inset:0;background:rgba(15,35,55,.55);backdrop-filter:blur(3px);z-index:999998}.odg-modal{position:fixed;top:50%;left:50%;transform:translate(-50%,-50%);z-index:999999;width:min(720px,calc(100vw - 32px));max-height:calc(100vh - 32px);display:flex;flex-direction:column;border:1px solid #bddbf1;border-radius:16px;background:#fff;box-shadow:0 24px 65px #132c5040}.odg-modal h3{padding:18px 22px;margin:0;background:#eaf6ff;font-size:18px;color:#075985}.odg-body{padding:16px;display:grid;gap:10px;overflow-y:auto;flex:1}
.odg-box{border:1px solid #bfdcf4;border-radius:10px;padding:12px;background:#f8fbfe;display:grid;gap:10px}.odg-box-title{font-size:12px;font-weight:700;text-transform:uppercase;color:#075985;letter-spacing:.04em;margin:0}.odg-grid-2{display:grid;grid-template-columns:repeat(2,minmax(0,1fr));gap:10px}.odg-grid-3{display:grid;grid-template-columns:repeat(3,minmax(0,1fr));gap:10px}.odg-dest-box{padding:10px 12px;border:1px solid #93c5fd;border-radius:8px;background:#eff6ff;color:#1e3a8a;display:grid;gap:4px}.odg-readonly-val{padding:8px 10px;border:1px solid #dbeafe;border-radius:8px;background:#fff;font-weight:700;color:#075985;min-height:40px;display:flex;align-items:center}
@media(max-width:640px){.odg-grid-2,.odg-grid-3{grid-template-columns:1fr}}.odg-body p{margin:0;font-size:12px;color:#577289}.odg-actions{display:flex;flex-wrap:wrap;gap:10px;padding:16px 20px;background:#f5faff;border-top:1px solid #deebf7}.odg-note{font-size:12px;color:#647c91}.odg-badge{display:inline-block;background:#eaf4ff;padding:5px 9px;border-radius:20px;color:#175d98;font-size:11px}.odg a{color:#075985}.odg textarea{resize:vertical}
.odg-body>*{min-width:0}.odg-body p{overflow-wrap:anywhere}.odg-modal .odg-scroll{max-width:100%}.odg .odg-payment-notice{display:block;padding:14px;border:1px solid #bfdcf4;border-radius:10px;background:#eef7ff;font-weight:600;text-decoration:none}
.odg-payment-summary{display:grid;grid-template-columns:repeat(2,minmax(0,1fr));gap:12px;padding:14px;border:1px solid #bfdcf4;border-radius:10px;background:#eef7ff}.odg-payment-summary label{font-size:12px}.odg-payment-summary strong{display:block;font-size:20px;color:#075985}
.odg .odg-manage {
    --odg-line: #d8e5ef;
    --odg-surface: #f4f8fc;
    --odg-muted: #526a80;
    width: min(1060px, calc(100vw - 32px));
    max-height: calc(100dvh - 32px);
    overflow: hidden;
}
html[data-theme="dark"] .odg .odg-manage {
    --odg-line: var(--crm-border);
    --odg-surface: var(--crm-bg-surface-2);
    --odg-muted: var(--crm-text-secondary);
}
.odg-manage .odg-heading { display: flex; align-items: center; justify-content: space-between; gap: 16px; padding: 14px 22px; border-bottom: 1px solid var(--odg-line); }
.odg-manage .odg-heading h3 { padding: 0; background: transparent; }
.odg-manage .odg-body { display: block; min-height: 0; padding: 20px 22px; }
.odg-manage .odg-workspace { display: grid; grid-template-columns: minmax(0, 2fr) minmax(240px, 1fr); gap: 20px; align-items: start; }
.odg-manage .odg-task, .odg-manage .odg-context { min-width: 0; display: grid; gap: 14px; align-content: start; }
.odg-manage .odg-task { grid-template-columns: repeat(2, minmax(0, 1fr)); }
.odg-manage .odg-task > * { min-width: 0; grid-column: 1 / -1; }
.odg-manage .odg-task > .odg-half { grid-column: auto; }
.odg-manage h4 { margin: 0 0 5px; font-size: 15px; font-weight: 700; color: inherit; }
.odg-manage .odg-task-intro p { font-size: 13px; color: var(--odg-muted); }
.odg-manage .odg-context, .odg-manage .odg-reference {
    border: 1px solid var(--odg-line); border-radius: 12px; padding: 14px; background: var(--odg-surface); overflow-wrap: anywhere;
}
.odg-manage .odg-context > div + div { border-top: 1px solid var(--odg-line); padding-top: 12px; }
.odg-manage .odg-context-title { display: block; font-weight: 700; margin-bottom: 5px; }
.odg-manage .odg-context .odg-help { margin-top: 6px; }
.odg-manage .odg-context p { font-size: 13px; color: var(--odg-muted); }
.odg-manage .odg-help { display: block; color: var(--odg-muted); margin-top: 5px; font-size: 12px; }
.odg-manage .odg-reference { margin-top: 16px; }
.odg-manage .odg-reference summary { font-weight: 700; cursor: pointer; }
.odg-manage .odg-reference[open] summary { margin-bottom: 10px; }
.odg-manage .odg-reference table { min-width: 0; }
.odg-manage .odg-reference th, .odg-manage .odg-reference td { padding: 8px; }
.odg-manage .odg-document-upload { display: flex; flex-wrap: wrap; gap: 8px; align-items: center; margin-bottom: 10px; }
.odg-manage input[type="file"] { max-width: 100%; }
.odg-manage .odg-actions { justify-content: flex-end; gap: 8px; padding: 12px 22px; }
.odg-manage .odg-actions .odg-message { flex: 0 0 100%; margin: 0; }
.odg .odg-manage .odg-actions input.odg-btn.primary:not(:disabled) {
    background: #1264bc !important; border-color: #1264bc !important; color: #fff !important;
}
.odg .odg-manage .odg-actions input.odg-btn.primary:not(:disabled):hover {
    background: #0e5098 !important; border-color: #0e5098 !important;
}
.odg .odg-card-head {
    display: flex; align-items: center; justify-content: space-between; gap: 12px; flex-wrap: wrap;
    padding: 16px 20px; background: #ecf7ff; border-bottom: 1px solid #d4e7f7;
}
.odg .odg-card-head h2 { padding: 0; margin: 0; background: transparent; border: 0; font-size: 19px; color: #075985; }
.odg .odg-card-head-sub { display: block; margin-top: 2px; font-size: 12px; color: #526a80; }
.odg .odg-count-pill {
    display: inline-flex; align-items: center; padding: 5px 11px; border-radius: 999px;
    background: #ffffff; border: 1px solid #bfdbfe; color: #0c4a6e; font-size: 12px; font-weight: 700; white-space: nowrap;
}
.odg .odg-toolbar.odg-toolbar-grid {
    display: flex; flex-wrap: wrap; align-items: flex-end; gap: 10px 12px;
    padding: 14px 20px; background: #f8fbfe; border-bottom: 1px solid #e3edf5;
}
.odg .odg-filter-field { display: flex; flex-direction: column; gap: 4px; min-width: 155px; flex: 1 1 170px; }
.odg .odg-filter-field.odg-filter-grow { flex: 2.2 1 280px; min-width: 220px; }
.odg .odg-filter-field.odg-filter-size { flex: 0 0 110px; min-width: 96px; }
.odg .odg-filter-field label { margin: 0; font-size: 11px; font-weight: 700; text-transform: uppercase; letter-spacing: .03em; color: #456580; }
.odg .odg-toolbar-grid .odg-input {
    width: 100% !important; max-width: none !important; min-width: 0; height: 38px !important; min-height: 38px !important; padding: 7px 11px !important;
}
.odg .odg-filter-actions { display: flex; align-items: center; gap: 8px; flex: 0 0 auto; flex-wrap: wrap; }
.odg .odg-filter-actions .odg-btn { min-height: 38px; padding: 8px 14px; }
.odg .odg-table-footer {
    display: flex; align-items: center; justify-content: space-between; gap: 10px; flex-wrap: wrap;
    padding: 10px 16px; background: #f8fbfe; border-top: 1px solid #e3edf5; font-size: 12px; font-weight: 600; color: #526a80;
}
.odg tr.odg-pager > td { padding: 12px 16px; background: #f8fbfe; border-bottom: 0; max-width: none; }
.odg tr.odg-pager table { width: auto; min-width: 0; margin: 0 auto; border-collapse: separate; border-spacing: 4px 0; }
.odg tr.odg-pager table td { padding: 0; border: 0; max-width: none; background: transparent !important; }
.odg tr.odg-pager a,
.odg tr.odg-pager span {
    display: inline-flex; align-items: center; justify-content: center; min-width: 32px; height: 32px; padding: 0 10px;
    border: 1px solid #bfd4e7; border-radius: 7px; background: #ffffff; color: #075985;
    font-size: 12px; font-weight: 700; text-decoration: none;
}
.odg tr.odg-pager a:hover { background: #eaf4ff; border-color: #7db4e2; }
.odg tr.odg-pager span { background: #1264bc; border-color: #1264bc; color: #ffffff; }
@media (max-width: 760px) {
    .odg-manage .odg-workspace { grid-template-columns: minmax(0, 1fr); }
    .odg-manage .odg-heading, .odg-manage .odg-body, .odg-manage .odg-actions { padding: 12px 14px; }
    .odg .odg-toolbar.odg-toolbar-grid { padding: 12px 14px; }
    .odg .odg-filter-field, .odg .odg-filter-field.odg-filter-grow { flex: 1 1 100%; min-width: 0; }
    .odg .odg-filter-field.odg-filter-size { flex: 1 1 120px; }
    .odg .odg-filter-actions { width: 100%; }
}
@media (max-width: 540px) {
    .odg-manage .odg-task { grid-template-columns: minmax(0, 1fr); }
    .odg-manage .odg-grid-3 > div { grid-column: auto !important; }
}
</style>
<section class="odg">
    <asp:Label ID="lblMensaje" runat="server" CssClass="odg-message" role="status" />
    <asp:Panel ID="pnlContenido" runat="server" CssClass="odg-card">
        <div class="odg-card-head">
            <h2><asp:Label ID="lblTitulo" runat="server" /></h2>
            <asp:Label ID="lblResumenOrdenes" runat="server" CssClass="odg-count-pill" Text="0 órdenes" />
        </div>
        <div class="odg-toolbar odg-toolbar-grid">
            <div class="odg-filter-field odg-filter-grow">
                <label for="<%= txtFiltro.ClientID %>">Buscar</label>
                <asp:TextBox ID="txtFiltro" runat="server" CssClass="odg-input" placeholder="Cliente, RUC, proceso, servicio o responsable..." aria-label="Buscar por cliente, RUC, proceso, servicio o responsable" />
            </div>
            <div class="odg-filter-field">
                <label for="<%= ddlFiltroServicio.ClientID %>">Servicio</label>
                <asp:DropDownList ID="ddlFiltroServicio" runat="server" CssClass="odg-input" AutoPostBack="true" OnSelectedIndexChanged="Buscar" />
            </div>
            <asp:Panel ID="pnlFiltroEtapa" runat="server" CssClass="odg-filter-field">
                <label for="<%= ddlFiltroEtapa.ClientID %>">Estado</label>
                <asp:DropDownList ID="ddlFiltroEtapa" runat="server" CssClass="odg-input" AutoPostBack="true" OnSelectedIndexChanged="Buscar" />
            </asp:Panel>
            <asp:Panel ID="pnlFiltroPago" runat="server" CssClass="odg-filter-field">
                <label for="<%= ddlFiltroPago.ClientID %>">Pago</label>
                <asp:DropDownList ID="ddlFiltroPago" runat="server" CssClass="odg-input" AutoPostBack="true" OnSelectedIndexChanged="Buscar">
                    <asp:ListItem Value="" Text="Todos" />
                    <asp:ListItem Value="PENDIENTE" Text="Pendiente" />
                    <asp:ListItem Value="PAGADA" Text="Pagada" />
                </asp:DropDownList>
            </asp:Panel>
            <div class="odg-filter-field odg-filter-size">
                <label for="<%= ddlPageSizeOrdenes.ClientID %>">Mostrar</label>
                <asp:DropDownList ID="ddlPageSizeOrdenes" runat="server" CssClass="odg-input" AutoPostBack="true" OnSelectedIndexChanged="CambiarTamanoPagina">
                    <asp:ListItem Value="10" Text="10" Selected="True" />
                    <asp:ListItem Value="20" Text="20" />
                    <asp:ListItem Value="50" Text="50" />
                </asp:DropDownList>
            </div>
            <div class="odg-filter-actions">
                <asp:Button ID="btnBuscarOrdenes" CausesValidation="false" UseSubmitBehavior="false" runat="server" Text="Buscar" CssClass="odg-btn primary" OnClick="Buscar" />
                <asp:Button ID="btnLimpiarFiltros" CausesValidation="false" UseSubmitBehavior="false" runat="server" Text="Limpiar" CssClass="odg-btn" OnClick="LimpiarFiltros" />
            </div>
        </div>
        <div class="odg-scroll"><asp:GridView ID="gvOrdenes" runat="server" AutoGenerateColumns="false" GridLines="None" AllowPaging="true" PageSize="10" OnPageIndexChanging="Paginar" OnRowCommand="Gestionar" EmptyDataText="No hay órdenes en esta etapa." PagerStyle-CssClass="odg-pager">
            <PagerSettings Mode="NumericFirstLast" FirstPageText="«" LastPageText="»" NextPageText="›" PreviousPageText="‹" PageButtonCount="5" />
            <Columns>
                <asp:BoundField DataField="Proceso" HeaderText="Proceso" /><asp:BoundField DataField="Cliente" HeaderText="Cliente" /><asp:BoundField DataField="Servicio" HeaderText="Servicio" /><asp:BoundField DataField="Periodo" HeaderText="Período" />
                <asp:BoundField DataField="ValorSolicitado" HeaderText="Valor solicitado (USD)" DataFormatString="{0:N2}" /><asp:BoundField DataField="ValorRecuperable" HeaderText="Recuperable estimado (USD)" DataFormatString="{0:N2}" /><asp:BoundField DataField="ValorSegunPreanalisis" HeaderText="Valor según preanálisis (USD)" DataFormatString="{0:N2}" Visible="false" /><asp:BoundField DataField="ValorServicioPropuesto" HeaderText="Total propuesto (USD)" DataFormatString="{0:N2}" />
                <asp:BoundField DataField="PagoRegistrado" HeaderText="Anticipo y pagos (USD)" DataFormatString="{0:N2}" /><asp:BoundField DataField="SaldoPendiente" HeaderText="Saldo pendiente (USD)" DataFormatString="{0:N2}" />
                <asp:BoundField DataField="FechaActualizacion" HeaderText="Última gestión" DataFormatString="{0:dd/MM/yyyy HH:mm}" /><asp:BoundField DataField="Responsable" HeaderText="Responsable" />
                <asp:BoundField DataField="EstadoPago" HeaderText="Pago" />
                <asp:TemplateField HeaderText="Estado"><ItemTemplate><span class="odg-badge"><%#: EtapaVisible(Eval("Etapa")) %></span></ItemTemplate></asp:TemplateField>
                <asp:TemplateField HeaderText="Gestión"><ItemTemplate><asp:LinkButton runat="server" CausesValidation="false" Text="Gestionar" CssClass="odg-btn" CommandName="Gestionar" CommandArgument='<%# Eval("VentaId") %>' /></ItemTemplate></asp:TemplateField>
            </Columns>
        </asp:GridView></div>
        <div class="odg-table-footer">
            <asp:Label ID="lblPiePaginacion" runat="server" />
        </div>
    </asp:Panel>
    <asp:Panel ID="pnlModal" runat="server" Visible="false">
        <div class="odg-backdrop" onclick="var b=document.getElementById('<%= btnCerrarModal.ClientID %>');if(b)b.click();" style="cursor:pointer;"></div>
        <section class="odg-modal odg-manage" role="dialog" aria-modal="true" aria-label="Gestionar orden">
            <header class="odg-heading">
                <h3>Gestionar orden</h3>
                <asp:Button ID="btnCerrarModal" runat="server" Text="×" CssClass="odg-btn app-dialog-close" OnClick="Cerrar" aria-label="Cerrar" ToolTip="Cerrar" />
            </header>
            <asp:HiddenField ID="hfVenta" runat="server" />
            <div class="odg-body">
                <div class="odg-workspace">
                    <div class="odg-task">
                        <div class="odg-task-intro">
                            <h4><%: TituloGestion %></h4>
                            <p><%: AyudaGestion %></p>
                            <asp:Panel ID="pnlPreanalisis" runat="server" CssClass="odg-help">
                                El importe es una estimación previa a la resolución del SRI.
                            </asp:Panel>
                        </div>
                        <asp:Panel ID="pnlPeriodoPreanalisis" runat="server" Visible="false" CssClass="odg-box" style="border-color:#93c5fd;background:#f0f9ff;">
                            <div class="odg-box-title">PERÍODO FISCAL DEL PREANÁLISIS *</div>
                            <p style="margin:0;color:#475569;">Selecciona el mes inicial y el final. El período se conservará en la venta definitiva.</p>
                            <div class="odg-grid-2">
                                <div style="background:#ffffff;border:1px solid #dbeafe;border-radius:8px;padding:10px;display:grid;gap:8px;">
                                    <strong style="font-size:12px;color:#075985;">Desde *</strong>
                                    <div>
                                        <label style="font-size:11.5px;margin-bottom:4px;">Año inicial</label>
                                        <asp:DropDownList ID="ddlAnioDesdePre" runat="server" CssClass="odg-input" />
                                    </div>
                                    <div>
                                        <label style="font-size:11.5px;margin-bottom:4px;">Mes inicial</label>
                                        <asp:DropDownList ID="ddlMesDesdePre" runat="server" CssClass="odg-input" />
                                    </div>
                                </div>
                                <div style="background:#ffffff;border:1px solid #dbeafe;border-radius:8px;padding:10px;display:grid;gap:8px;">
                                    <strong style="font-size:12px;color:#075985;">Hasta *</strong>
                                    <div>
                                        <label style="font-size:11.5px;margin-bottom:4px;">Año final</label>
                                        <asp:DropDownList ID="ddlAnioHastaPre" runat="server" CssClass="odg-input" />
                                    </div>
                                    <div>
                                        <label style="font-size:11.5px;margin-bottom:4px;">Mes final</label>
                                        <asp:DropDownList ID="ddlMesHastaPre" runat="server" CssClass="odg-input" />
                                    </div>
                                </div>
                            </div>
                        </asp:Panel>
                        <asp:Panel ID="pnlCuadroCalculo" runat="server" Visible="false" CssClass="odg-box">
                            <div class="odg-box-title">Determinación de valores y cálculo de honorarios</div>
                            <asp:Panel ID="pnlLectorDocIva" runat="server" Visible="false" style="padding:10px;border:1px dashed #93c5fd;border-radius:8px;background:#fff;display:grid;gap:8px;">
                                <div style="font-size:12px;font-weight:700;color:#075985;">Lector documental de comprobantes IVA (.xlsx o .pdf, máx. 10 MB)</div>
                                <div style="display:flex;gap:8px;align-items:center;flex-wrap:wrap;">
                                    <asp:FileUpload ID="fuLectorDocIva" runat="server" accept=".xlsx,.pdf" style="font-size:12px;" />
                                    <asp:Button CausesValidation="false" UseSubmitBehavior="false" ID="btnAnalizarLectorDoc" runat="server" Text="Leer documento" CssClass="odg-btn" OnClick="btnAnalizarLectorDoc_Click" />
                                </div>
                                <asp:Label ID="lblErrorLectorDoc" runat="server" CssClass="odg-msg-err" Visible="false" />
                                <asp:Panel ID="pnlResultadoLectorDoc" runat="server" Visible="false" style="display:grid;gap:8px;">
                                    <asp:Label ID="lblResumenLectorDoc" runat="server" style="font-size:12px;font-weight:600;color:#075985;" />
                                    <asp:Label ID="lblAdvertenciasLectorDoc" runat="server" Visible="false" style="font-size:12px;color:#92400e;background:#fffbeb;border:1px solid #fcd34d;padding:8px 10px;border-radius:6px;" />
                                    <div class="odg-scroll" style="max-height:190px;">
                                        <asp:GridView ID="gvComprobantesLectorDoc" runat="server" AutoGenerateColumns="false" GridLines="None" EmptyDataText="No se identificaron comprobantes." style="min-width:560px;">
                                            <Columns>
                                                <asp:BoundField DataField="OrigenHojaOPagina" HeaderText="Origen" />
                                                <asp:BoundField DataField="RucOEmisor" HeaderText="RUC / Emisor" />
                                                <asp:BoundField DataField="NumeroComprobante" HeaderText="Comprobante" />
                                                <asp:BoundField DataField="Fecha" HeaderText="Fecha" DataFormatString="{0:dd/MM/yyyy}" />
                                                <asp:BoundField DataField="IvaFacturado" HeaderText="IVA Fact." DataFormatString="{0:N2}" />
                                                <asp:BoundField DataField="IvaSolicitado" HeaderText="IVA Sol." DataFormatString="{0:N2}" />
                                                <asp:BoundField DataField="Observacion" HeaderText="Obs." />
                                            </Columns>
                                        </asp:GridView>
                                    </div>
                                    <div style="display:flex;gap:8px;align-items:end;flex-wrap:wrap;">
                                        <div style="flex:1;min-width:180px;"><label>Valor extraído a confirmar (USD)</label><asp:TextBox ID="txtValorConfirmarLectorDoc" runat="server" CssClass="odg-input" inputmode="decimal" MaxLength="19" /></div>
                                        <asp:Button CausesValidation="false" UseSubmitBehavior="false" ID="btnConfirmarLectorDoc" runat="server" Text="Confirmar valor" CssClass="odg-btn primary" OnClick="btnConfirmarLectorDoc_Click" />
                                        <asp:Button CausesValidation="false" UseSubmitBehavior="false" ID="btnCancelarLectorDoc" runat="server" Text="Cancelar" CssClass="odg-btn" OnClick="btnCancelarLectorDoc_Click" />
                                    </div>
                                </asp:Panel>
                            </asp:Panel>
                            <div class="odg-grid-2">
                                <div style="grid-column:1 / -1;"><label><asp:Label ID="lblValorRecuperableCalcTitulo" runat="server" Text="Valor según preanálisis (USD)" /></label><asp:TextBox ID="txtValorRecuperableCalc" runat="server" CssClass="odg-input" inputmode="decimal" MaxLength="19" AutoPostBack="true" OnTextChanged="RecalcularCuadro_Changed" /><asp:Label ID="lblEstadoOrigenValorCalc" runat="server" CssClass="odg-note" Visible="false" /></div>
                                <div><label>Tasa (%)</label><asp:TextBox ID="txtTasaCalc" runat="server" CssClass="odg-input" ReadOnly="true" /></div>
                                <div><label>Precio / Honorarios base (USD)</label><div class="odg-readonly-val"><asp:Label ID="lblPrecioCalc" runat="server" /></div></div>
                                <div><label>Descuento (%)</label><asp:TextBox ID="txtDescuentoCalc" runat="server" CssClass="odg-input" inputmode="decimal" MaxLength="6" AutoPostBack="true" OnTextChanged="RecalcularCuadro_Changed" /></div>
                                <div><label>Cargo extra (USD)</label><asp:TextBox ID="txtCargoExtraCalc" runat="server" CssClass="odg-input" inputmode="decimal" MaxLength="19" AutoPostBack="true" OnTextChanged="RecalcularCuadro_Changed" /></div>
                                <div><label>IVA (%)</label><asp:DropDownList ID="ddlIvaCalc" runat="server" CssClass="odg-input" AutoPostBack="true" OnSelectedIndexChanged="RecalcularCuadro_Changed" /></div>
                                <div><label>Valor IVA (USD)</label><div class="odg-readonly-val"><asp:Label ID="lblValorIvaCalc" runat="server" /></div></div>
                                <div><label>Total del servicio (USD)</label><div class="odg-readonly-val"><asp:Label ID="lblTotalCalc" runat="server" /></div></div>
                                <div><label>Saldo a pagar (USD)</label><div class="odg-readonly-val"><asp:Label ID="lblSaldoCalc" runat="server" /></div></div>
                            </div>
                            <div style="border-top:1px solid #dbeafe;padding-top:8px;">
                                <asp:CheckBox ID="chkSolicitarTasa9Calc" runat="server" Text="Solicitar autorización para aplicar tasa del 9%" AutoPostBack="true" OnCheckedChanged="chkSolicitarTasa9Calc_CheckedChanged" />
                                <asp:Panel ID="pnlTasa9ColaboradorCalc" runat="server" Visible="false" style="display:flex;gap:8px;align-items:end;flex-wrap:wrap;margin-top:8px;">
                                    <div style="flex:1;min-width:200px;"><label>Colaborador que autoriza (9%)</label><asp:DropDownList ID="ddlColaboradorTasa9Calc" runat="server" CssClass="odg-input" /></div>
                                    <asp:Button CausesValidation="false" UseSubmitBehavior="false" ID="btnAplicarTasa9Calc" runat="server" Text="Aplicar tasa 9%" CssClass="odg-btn" OnClick="btnAplicarTasa9Calc_Click" />
                                </asp:Panel>
                                <asp:Label ID="lblEstadoTasaCalc" runat="server" CssClass="odg-note" />
                            </div>
                        </asp:Panel>
                        <asp:Panel ID="pnlAccesoAnalisisRentaOrden" runat="server" Visible="false" CssClass="odg-box" style="background:#f0f9ff;border-color:#7dd3fc;">
                            <div style="display:flex;justify-content:space-between;align-items:flex-start;flex-wrap:wrap;gap:12px;">
                                <div style="flex:1;min-width:260px;">
                                    <div style="font-size:12px;color:#1e293b;line-height:1.55;">
                                        <asp:Literal ID="litResumenRentaOrden" runat="server" />
                                    </div>
                                    <asp:Label ID="lblSinInformeRentaOrden" runat="server" Visible="false" CssClass="odg-note"
                                        style="display:block;margin-top:6px;color:#92400e;font-weight:700;"
                                        Text="El informe de diagnóstico todavía no está disponible." />
                                </div>
                                <div style="display:flex;align-items:center;gap:8px;">
                                    <asp:Button ID="btnDescargarInformeRentaOrden" runat="server" CssClass="odg-btn odg-btn-primary"
                                        CausesValidation="false" Text="Descargar informe de diagnóstico" OnClick="btnDescargarInformeRentaOrden_Click" />
                                </div>
                            </div>
                        </asp:Panel>
                        <asp:Panel ID="pnlResumenCalculoReadOnly" runat="server" Visible="false" CssClass="odg-box">
                            <div class="odg-box-title">Valores confirmados por Análisis</div>
                            <div class="odg-grid-3">
                                <div><label>Valor según preanálisis (USD)</label><div class="odg-readonly-val"><asp:Label ID="lblRoRecuperable" runat="server" /></div></div>
                                <div><label>Tasa aplicada</label><div class="odg-readonly-val"><asp:Label ID="lblRoTasa" runat="server" /></div></div>
                                <div><label>Honorarios base (USD)</label><div class="odg-readonly-val"><asp:Label ID="lblRoHonorariosBase" runat="server" /></div></div>
                                <div style="grid-column:span 2;"><label>Descuento / Extra / IVA</label><div class="odg-readonly-val"><asp:Label ID="lblRoDetalleAjustes" runat="server" /></div></div>
                                <div><label>Total del servicio (USD)</label><div class="odg-readonly-val"><asp:Label ID="lblRoTotalServicio" runat="server" /></div></div>
                            </div>
                        </asp:Panel>
                        <asp:Panel ID="pnlResumenPago" runat="server" CssClass="odg-payment-summary"><div><label>Anticipo y pagos reconocidos (USD)</label><strong><asp:Label ID="lblPagoRegistrado" runat="server" /></strong></div><div><label>Saldo pendiente por cobrar (USD)</label><strong><asp:Label ID="lblSaldoPendiente" runat="server" /></strong></div></asp:Panel>
                        <asp:Panel ID="pnlPropuestaComercial" runat="server" Visible="false" CssClass="odg-box" style="border:1px solid #bae6fd;background:#f0f9ff;">
                            <div class="odg-box-title" style="color:#075985;">PROPUESTA COMERCIAL — DEVOLUCIÓN DE RETENCIÓN DE IVA</div>
                            <div class="odg-grid-2" style="margin-bottom:8px;">
                                <div><label>Estado de propuesta</label><div class="odg-readonly-val"><asp:Label ID="lblPropuestaEstado" runat="server" /></div></div>
                                <div><label>Almacenamiento Cliente 360</label><div class="odg-readonly-val"><asp:Label ID="lblPropuestaCliente360" runat="server" /></div></div>
                                <div><label>Cliente</label><div class="odg-readonly-val"><asp:Label ID="lblPropuestaCliente" runat="server" /></div></div>
                                <div><label>Servicio</label><div class="odg-readonly-val"><asp:Label ID="lblPropuestaServicio" runat="server" /></div></div>
                                <div><label>Fecha de generación</label><div class="odg-readonly-val"><asp:Label ID="lblPropuestaFecha" runat="server" /></div></div>
                                <div><label>Vigencia (30 días calendario)</label><div class="odg-readonly-val"><asp:Label ID="lblPropuestaVigencia" runat="server" /></div></div>
                            </div>
                            <p class="odg-note" style="margin:4px 0 8px 0;"><strong>Firma institucional:</strong> <asp:Label ID="lblPropuestaFirma" runat="server" /></p>
                            <asp:Label ID="lblPropuestaError" runat="server" CssClass="odg-message odg-msg-err" Visible="false" style="display:block;margin-bottom:8px;" />
                            <div style="display:flex;gap:8px;flex-wrap:wrap;align-items:center;">
                                <asp:Button CausesValidation="false" UseSubmitBehavior="false" ID="btnGenerarPropuesta" runat="server" Text="GENERAR PROPUESTA" CssClass="odg-btn primary" OnClick="PrevisualizarPropuesta_Click" />
                                <asp:Button CausesValidation="false" UseSubmitBehavior="false" ID="btnConfirmarGuardarPropuesta" runat="server" Text="Confirmar y guardar en Cliente 360" CssClass="odg-btn primary" Visible="false" OnClick="ConfirmarGuardarPropuesta_Click" />
                                <asp:Button CausesValidation="false" UseSubmitBehavior="false" ID="btnVerPropuesta360" runat="server" Text="Ver propuesta" CssClass="odg-btn" Visible="false" OnClick="VerPropuestaAlmacenada_Click" />
                                <asp:HyperLink ID="lnkDescargarPropuesta360" runat="server" Text="Descargar desde Cliente 360" CssClass="odg-btn" Target="_blank" Visible="false" />
                                <asp:Button CausesValidation="false" UseSubmitBehavior="false" ID="btnRegenerarPropuesta" runat="server" Text="Regenerar nueva versión" CssClass="odg-btn" Visible="false" OnClientClick="return confirm('¿Desea generar una nueva versión de la propuesta conservando la versión anterior en Cliente 360?');" OnClick="RegenerarPropuesta_Click" />
                                <asp:Button CausesValidation="false" UseSubmitBehavior="false" ID="btnReintentarPropuesta" runat="server" Text="Reintentar" CssClass="odg-btn" Visible="false" OnClick="ConfirmarGuardarPropuesta_Click" />
                            </div>
                        </asp:Panel>
                        <asp:Panel ID="pnlImporte" runat="server" CssClass="odg-half"><asp:Label ID="lblImporte" runat="server" AssociatedControlID="txtImporte" /><asp:TextBox ID="txtImporte" runat="server" CssClass="odg-input" inputmode="decimal" MaxLength="19" /></asp:Panel>
                        <asp:Panel ID="pnlDecision" runat="server" CssClass="odg-half"><asp:Label runat="server" AssociatedControlID="ddlDecision" Text="Respuesta del cliente" /><asp:DropDownList ID="ddlDecision" runat="server" CssClass="odg-input"><asp:ListItem Value="">Seleccione una respuesta</asp:ListItem><asp:ListItem Value="ACEPTADA">Aceptó la propuesta</asp:ListItem><asp:ListItem Value="RECHAZADA">Rechazó la propuesta</asp:ListItem><asp:ListItem Value="PENDIENTE">Pendiente de contacto</asp:ListItem></asp:DropDownList></asp:Panel>
                        <asp:Panel ID="pnlRegistroPagoCliente" runat="server" Visible="false" CssClass="odg-box">
                            <div class="odg-box-title">REGISTRO DE PAGO DEL CLIENTE</div>
                            <asp:HiddenField ID="hfPagoToken" runat="server" />
                            <p class="odg-note">Saldo disponible para registrar pago (descontando pagos en validación): <strong>USD <asp:Label ID="lblSaldoDisponiblePago" runat="server" /></strong>. Si registra el pago aquí, pasará automáticamente a Cobranza como <strong>STAND_BY</strong> para su validación.</p>
                            <div class="odg-grid-2">
                                <div><label>Monto efectivamente transferido (USD)</label><asp:TextBox ID="txtMontoPago" runat="server" CssClass="odg-input" inputmode="decimal" MaxLength="19" placeholder="0.00" /></div>
                                <div><label>Fecha de pago</label><asp:TextBox ID="txtFechaPago" runat="server" CssClass="odg-input" TextMode="Date" /></div>
                                <div><label>Método de pago</label><asp:DropDownList ID="ddlMetodoPago" runat="server" CssClass="odg-input"><asp:ListItem Value="">Seleccione</asp:ListItem><asp:ListItem Value="TRANSFERENCIA">TRANSFERENCIA</asp:ListItem><asp:ListItem Value="DEPOSITO">DEPOSITO</asp:ListItem><asp:ListItem Value="EFECTIVO">EFECTIVO</asp:ListItem><asp:ListItem Value="TARJETA">TARJETA</asp:ListItem><asp:ListItem Value="CHEQUE">CHEQUE</asp:ListItem><asp:ListItem Value="OTRO">OTRO</asp:ListItem></asp:DropDownList></div>
                                <div><label>Número de referencia / comprobante</label><asp:TextBox ID="txtReferenciaPago" runat="server" CssClass="odg-input" MaxLength="100" /></div>
                            </div>
                            <div><label>Archivo del comprobante (solo imágenes: JPG, JPEG, JPE, PNG, GIF, BMP, WEBP, TIF, TIFF · máx. 8 MB)</label><asp:FileUpload ID="fuComprobantePago" runat="server" accept=".jpg,.jpeg,.jpe,.png,.gif,.bmp,.webp,.tif,.tiff,image/jpeg,image/png,image/gif,image/bmp,image/webp,image/tiff" /></div>
                            <div><label>Observación del pago</label><asp:TextBox ID="txtObservacionPago" runat="server" CssClass="odg-input" TextMode="MultiLine" Rows="2" MaxLength="500" /></div>
                        </asp:Panel>
                        <asp:Panel ID="pnlObservaciones" runat="server"><asp:Label runat="server" AssociatedControlID="txtObservacion" Text="Observaciones" /><asp:TextBox ID="txtObservacion" runat="server" CssClass="odg-input" TextMode="MultiLine" Rows="3" MaxLength="2000" /></asp:Panel>
                        <div><asp:Label runat="server" AssociatedControlID="archivo" Text="Adjuntar evidencia (opcional)" /><asp:FileUpload ID="archivo" runat="server" accept=".pdf,.png,.jpg,.jpeg" /><span class="odg-help">PDF, PNG o JPG, hasta 4 MB.</span><asp:HyperLink ID="lnkEvidencia" runat="server" CssClass="odg-help" Text="Ver evidencia guardada" Target="_blank" /></div>
                        <asp:Panel ID="pnlMotivoRecalculo" runat="server" Visible="false">
                            <asp:Label runat="server" AssociatedControlID="txtMotivoRecalculo" Text="Motivo para solicitar recálculo" />
                            <asp:TextBox ID="txtMotivoRecalculo" runat="server" CssClass="odg-input" MaxLength="500" />
                        </asp:Panel>
                        <asp:Panel ID="pnlTramite" runat="server">
                            <label>Número de trámite SRI</label>
                            <asp:TextBox ID="txtNumero" runat="server" CssClass="odg-input" MaxLength="100" />
                            <asp:CheckBox ID="chkEnLinea" runat="server" Text="Trámite en línea" />
                            <label style="margin-top:8px;display:block;">Adjunte comprobante de presentación al SRI (PDF obligatorio, máx. 5MB)</label>
                            <asp:FileUpload ID="fuComprobanteSri" runat="server" CssClass="odg-input" accept=".pdf" />
                        </asp:Panel>
                        <asp:HyperLink ID="lnkCartera" runat="server" CssClass="odg-payment-notice" Text="Hay un pago pendiente. Ir a Registrar Pago con este cliente y proceso →" />
                        <asp:HyperLink ID="lnkLiquidacion" runat="server" CssClass="odg-payment-notice" Text="Gestionar liquidación, retención provisional y compensación de cartera →" Visible="false" />
                    </div>
                    <aside class="odg-context" aria-label="Datos de la orden">
                        <div>
                            <span class="odg-context-title">Datos de la orden</span>
                            <p><asp:Label ID="lblCaso" runat="server" /></p>
                            <p class="odg-help"><asp:Label ID="lblContacto" runat="server" /></p>
                        </div>
                        <div>
                            <span class="odg-context-title">Resumen de valores</span>
                            <p><asp:Label ID="lblImporteVenta" runat="server" /></p>
                        </div>
                        <asp:Panel ID="pnlDestino" runat="server" Visible="false" CssClass="odg-dest-box"><label>Destino del preanálisis</label><strong><asp:Label ID="lblDestinoCalculado" runat="server" /></strong></asp:Panel>
                        <asp:HyperLink ID="lnkHistorial" runat="server" Text="Ver movimientos entre departamentos" Target="_blank" />
                    </aside>
                </div>
                <asp:Panel ID="pnlExpediente" runat="server" CssClass="odg-reference">
                    <h4>Expediente documental</h4>
                    <asp:Label ID="lblAceptacionReclamo" runat="server" CssClass="odg-message" role="status" style="display:block;margin-bottom:8px;" />
                    <asp:Label ID="lblMensajeExpediente" runat="server" CssClass="odg-message" role="status" style="margin-bottom:8px;" />
                    <asp:Panel ID="pnlCargaDocumentoExpediente" runat="server">
                    <div class="odg-document-upload">
                        <asp:DropDownList ID="ddlTipoDocumento" runat="server" CssClass="odg-input" style="max-width:210px;" aria-label="Tipo de documento">
                            <asp:ListItem Value="F701">Formulario 701</asp:ListItem>
                            <asp:ListItem Value="CARTA_AUTORIZACION">Carta de Autorización</asp:ListItem>
                            <asp:ListItem Value="CEDULA_PAPELETA">Cédula / Papeleta</asp:ListItem>
                            <asp:ListItem Value="CERT_BANCARIA">Certificación Bancaria</asp:ListItem>
                            <asp:ListItem Value="ANEXO_SUSTENTO">Anexo de Sustento</asp:ListItem>
                        </asp:DropDownList>
                        <asp:FileUpload ID="fuDocumentoExpediente" runat="server" accept=".pdf" aria-label="Documento PDF" />
                        <asp:Button CausesValidation="false" UseSubmitBehavior="false" ID="btnSubirDocumento" runat="server" Text="Subir PDF" CssClass="odg-btn" OnClick="SubirDocumento_Click" />
                    </div>
                    </asp:Panel>
                    <div class="odg-scroll">
                        <asp:GridView ID="gvExpediente" runat="server" AutoGenerateColumns="false" GridLines="None" OnRowCommand="gvExpediente_RowCommand" EmptyDataText="No se han cargado documentos en el expediente.">
                            <Columns>
                                <asp:BoundField DataField="TipoDocumento" HeaderText="Tipo" />
                                <asp:TemplateField HeaderText="Documento">
                                    <ItemTemplate>
                                        <asp:HyperLink runat="server" Text='<%# Eval("NombreArchivo") %>' NavigateUrl='<%# Eval("RutaArchivo") %>' Target="_blank" />
                                    </ItemTemplate>
                                </asp:TemplateField>
                                <asp:TemplateField HeaderText="Estado">
                                    <ItemTemplate>
                                        <span class="odg-badge"><%# Convert.ToString(Eval("EstadoDocumento")) == "PENDIENTE_FIRMA" ? "FIRMADO" : Eval("EstadoDocumento") %></span>
                                        <%# !string.IsNullOrEmpty(Eval("ObservacionesRechazo") as string) ? "<div style=\"color:#c92a2a;font-size:11px;margin-top:4px;\"><b>Motivo:</b> " + Server.HtmlEncode(Eval("ObservacionesRechazo").ToString()) + "</div>" : "" %>
                                    </ItemTemplate>
                                </asp:TemplateField>
                                <asp:BoundField DataField="FechaCarga" HeaderText="Cargado" DataFormatString="{0:dd/MM/yyyy HH:mm}" />
                                <asp:BoundField DataField="UsuarioCargaNombre" HeaderText="Usuario" />
                                <asp:TemplateField HeaderText="Acciones">
                                    <ItemTemplate>
                                        <div style="display:flex;gap:4px;flex-wrap:wrap;">
                                            <asp:LinkButton runat="server" CausesValidation="false" Text="Ver" CssClass="odg-btn" CommandName="VerDoc" CommandArgument='<%# Eval("RutaArchivo") %>' />
                                            <a href='<%# ResolveUrl(Convert.ToString(Eval("RutaArchivo"))) %>' download='<%# Eval("NombreArchivo") %>' class="odg-btn" target="_blank">Descargar</a>
                                        </div>
                                    </ItemTemplate>
                                </asp:TemplateField>
                            </Columns>
                        </asp:GridView>
                    </div>
                    <asp:Panel ID="pnlRechazoMotivo" runat="server" Visible="false" style="margin-top:10px;padding:12px;background:#fff5f5;border:1px solid #ffc9c9;border-radius:8px;">
                        <asp:HiddenField ID="hfDocRechazoId" runat="server" />
                        <label style="color:#c92a2a;font-size:12px;font-weight:600;">Motivo obligatorio de rechazo:</label>
                        <asp:TextBox ID="txtMotivoRechazo" runat="server" CssClass="odg-input" TextMode="MultiLine" Rows="2" MaxLength="500" placeholder="Ingrese el motivo detallado del rechazo" />
                        <div style="margin-top:8px;display:flex;gap:8px;">
                            <asp:Button CausesValidation="false" UseSubmitBehavior="false" ID="btnConfirmarRechazo" runat="server" Text="Confirmar Rechazo" CssClass="odg-btn" style="background:#e03131;color:#fff;border-color:#e03131;" OnClick="ConfirmarRechazo_Click" />
                            <asp:Button CausesValidation="false" UseSubmitBehavior="false" ID="btnCancelarRechazo" runat="server" Text="Cancelar" CssClass="odg-btn" OnClick="CancelarRechazo_Click" />
                        </div>
                    </asp:Panel>
                </asp:Panel>
                <details class="odg-reference"><summary>Historial de valores y decisiones</summary><div class="odg-scroll"><asp:GridView ID="gvHistorial" runat="server" EmptyDataText="Aún no hay movimientos registrados." AutoGenerateColumns="false" GridLines="None">
                    <Columns><asp:BoundField DataField="Fecha" HeaderText="Fecha" DataFormatString="{0:dd/MM/yyyy HH:mm}" /><asp:BoundField DataField="Usuario" HeaderText="Usuario" /><asp:BoundField DataField="Etapa" HeaderText="Etapa" /><asp:BoundField DataField="Departamento" HeaderText="Departamento" /><asp:BoundField DataField="Aceptacion" HeaderText="Respuesta" /><asp:BoundField DataField="ValorRecuperable" HeaderText="Recuperable" DataFormatString="{0:N2}" /><asp:BoundField DataField="ValorServicioPropuesto" HeaderText="Total propuesto" DataFormatString="{0:N2}" /><asp:BoundField DataField="Observaciones" HeaderText="Observaciones" /><asp:TemplateField HeaderText="Evidencia"><ItemTemplate><asp:HyperLink runat="server" Text="Ver archivo" Target="_blank" NavigateUrl='<%# Eval("Evidencia") %>' Visible='<%# !string.IsNullOrWhiteSpace(Convert.ToString(Eval("Evidencia"))) %>' /></ItemTemplate></asp:TemplateField></Columns>
                </asp:GridView></div></details>
            </div>

            <div class="odg-actions">
                <asp:Label ID="lblMensajeModal" runat="server" CssClass="odg-message" role="status" Visible="false" />
                <asp:Button CausesValidation="false" UseSubmitBehavior="false" ID="btnGuardarCalculo" runat="server" Visible="false" Text="Guardar valores" CssClass="odg-btn" OnClick="Ejecutar" />
                <asp:Button CausesValidation="false" UseSubmitBehavior="false" ID="btnRecalculo" runat="server" Text="Solicitar recálculo" CssClass="odg-btn" OnClick="Ejecutar" Visible="false" />
                <asp:Button CausesValidation="false" UseSubmitBehavior="false" ID="btnCobranza" runat="server" Text="Enviar a Cobranza" CssClass="odg-btn" OnClick="Ejecutar" />
                <asp:Button CausesValidation="false" UseSubmitBehavior="false" ID="btnAnalisis" runat="server" Text="Enviar a Análisis" CssClass="odg-btn" OnClick="Ejecutar" />
                <asp:Button CausesValidation="false" UseSubmitBehavior="false" ID="btnGuardar" runat="server" Text="Guardar respuesta" CssClass="odg-btn primary" OnClick="Ejecutar" />
                <asp:Button CausesValidation="false" UseSubmitBehavior="false" ID="btnDevolver" runat="server" Text="Enviar preanálisis" CssClass="odg-btn primary" OnClick="Devolver" />
                <asp:Button CausesValidation="false" UseSubmitBehavior="false" ID="btnSeguimiento" runat="server" Text="Enviar a Seguimiento" CssClass="odg-btn primary" OnClick="Ejecutar" />
            </div>
        </section>
    </asp:Panel>
    <asp:Panel ID="pnlVisorModal" runat="server" Visible="false">
        <div class="odg-backdrop" style="z-index:9999990;"></div>
        <div class="odg-modal" style="z-index:9999995;width:min(900px,calc(100vw - 32px));height:min(700px,calc(100vh - 40px));display:flex;flex-direction:column;">
            <div style="display:flex;justify-content:space-between;align-items:center;gap:10px;padding:14px 20px;background:#eaf6ff;border-bottom:1px solid #bddbf1;">
                <h3 style="margin:0;padding:0;background:transparent;font-size:16px;color:#075985;">Visor de Documento</h3>
                <div style="display:flex;align-items:center;gap:8px;">
                    <asp:Button CausesValidation="false" UseSubmitBehavior="false" ID="btnConfirmarGuardarVisor" runat="server" Text="Confirmar y guardar en Cliente 360" CssClass="odg-btn primary" Visible="false" OnClick="ConfirmarGuardarPropuesta_Click" />
                    <asp:Button CausesValidation="false" UseSubmitBehavior="false" ID="btnCerrarVisor" runat="server" Text="×" CssClass="odg-btn app-dialog-close" OnClick="CerrarVisor_Click" aria-label="Cerrar visor" />
                </div>
            </div>
            <div style="flex:1;overflow:hidden;padding:0;">
                <iframe id="ifrVisor" runat="server" style="width:100%;height:100%;border:none;" />
            </div>
        </div>
    </asp:Panel>

    <asp:Panel ID="pnlLiquidacionesIvaComercial" runat="server" Visible="false" CssClass="odg-card" style="margin-top:20px;">
        <div class="odg-card-head">
            <div>
                <h2>Liquidaciones remitidas por Cobranzas — Servicios 66 y 67</h2>
                <span class="odg-card-head-sub">Envío formal al cliente, devolución por correcciones, registro de aceptación y autorización de cruce de cartera</span>
            </div>
            <div style="display:flex;gap:8px;align-items:center;flex-wrap:wrap;">
                <asp:Label ID="lblResumenLiqIva" runat="server" CssClass="odg-count-pill" Text="0 registros" />
                <asp:Button ID="btnRefrescarLiqIva" runat="server" Text="Actualizar" CssClass="odg-btn" CausesValidation="false" UseSubmitBehavior="false" OnClick="RefrescarLiqIva_Click" />
            </div>
        </div>
        <div class="odg-toolbar odg-toolbar-grid">
            <div class="odg-filter-field odg-filter-grow">
                <label for="<%= txtFiltroLiqIva.ClientID %>">Buscar</label>
                <asp:TextBox ID="txtFiltroLiqIva" runat="server" CssClass="odg-input" placeholder="Cliente, RUC, proceso, servicio o asesor..." aria-label="Buscar liquidaciones por cliente, proceso, servicio o asesor" />
            </div>
            <div class="odg-filter-field">
                <label for="<%= ddlFiltroLiqIva.ClientID %>">Estado flujo</label>
                <asp:DropDownList ID="ddlFiltroLiqIva" runat="server" CssClass="odg-input" AutoPostBack="true" OnSelectedIndexChanged="FiltroLiqIva_Changed">
                    <asp:ListItem Text="Pendientes de gestionar" Value="PENDIENTES_COMERCIAL" Selected="True" />
                    <asp:ListItem Text="Todos los estados" Value="" />
                    <asp:ListItem Text="Pendiente Comercial" Value="PENDIENTE_COMERCIAL" />
                    <asp:ListItem Text="Liquidación Corregida" Value="LIQUIDACION_CORREGIDA" />
                    <asp:ListItem Text="Enviada al Cliente" Value="ENVIADA_CLIENTE" />
                    <asp:ListItem Text="Corrección Solicitada" Value="CORRECCION_SOLICITADA" />
                    <asp:ListItem Text="Aceptada por Cliente" Value="ACEPTADA_CLIENTE" />
                    <asp:ListItem Text="Cruce Autorizado (En Contabilidad)" Value="CRUCE_AUTORIZADO" />
                    <asp:ListItem Text="Finalizado" Value="FINALIZADO" />
                </asp:DropDownList>
            </div>
            <div class="odg-filter-field odg-filter-size">
                <label for="<%= ddlPageSizeLiqIva.ClientID %>">Mostrar</label>
                <asp:DropDownList ID="ddlPageSizeLiqIva" runat="server" CssClass="odg-input" AutoPostBack="true" OnSelectedIndexChanged="CambiarTamanoPaginaLiqIva">
                    <asp:ListItem Value="10" Text="10" Selected="True" />
                    <asp:ListItem Value="20" Text="20" />
                    <asp:ListItem Value="50" Text="50" />
                </asp:DropDownList>
            </div>
            <div class="odg-filter-actions">
                <asp:Button ID="btnBuscarLiqIva" runat="server" Text="Buscar" CssClass="odg-btn primary" CausesValidation="false" UseSubmitBehavior="false" OnClick="BuscarLiqIva_Click" />
                <asp:Button ID="btnLimpiarLiqIva" runat="server" Text="Limpiar" CssClass="odg-btn" CausesValidation="false" UseSubmitBehavior="false" OnClick="LimpiarLiqIva_Click" />
            </div>
        </div>
        <asp:Panel ID="pnlAlertaEsquemaLiqIva" runat="server" Visible="false" style="margin:12px 16px;padding:10px 14px;background:#fef3c7;border:1px solid #f59e0b;border-radius:8px;color:#92400e;font-weight:600;font-size:12px;">
            Las tablas del flujo post-liquidación aún no han sido creadas. Solicite al DBA ejecutar <code>db/20261126_004_flujo_post_liquidacion_iva.sql</code>.
        </asp:Panel>
        <div class="odg-scroll">
            <asp:GridView ID="gvLiqIvaComercial" runat="server" AutoGenerateColumns="false" GridLines="None" AllowPaging="true" PageSize="10" OnPageIndexChanging="PaginarLiqIva" OnRowCommand="LiqIvaComercial_RowCommand" EmptyDataText="No hay liquidaciones de servicios 66/67 remitidas por Cobranzas." PagerStyle-CssClass="odg-pager">
                <PagerSettings Mode="NumericFirstLast" FirstPageText="«" LastPageText="»" NextPageText="›" PreviousPageText="‹" PageButtonCount="5" />
                <Columns>
                    <asp:BoundField DataField="Proceso" HeaderText="Proceso" />
                    <asp:BoundField DataField="ClienteNombre" HeaderText="Cliente" />
                    <asp:BoundField DataField="ServicioId" HeaderText="Srv." />
                    <asp:TemplateField HeaderText="Versión">
                        <ItemTemplate><span class="odg-badge">v<%# Eval("VersionActual") %></span></ItemTemplate>
                    </asp:TemplateField>
                    <asp:BoundField DataField="ValorNetoSri" HeaderText="Neto SRI" DataFormatString="{0:N2}" />
                    <asp:BoundField DataField="TotalDeudasCompensar" HeaderText="Deudas Cruce" DataFormatString="{0:N2}" />
                    <asp:BoundField DataField="ValorNetoTransferir" HeaderText="Neto Transferir" DataFormatString="{0:N2}" />
                    <asp:TemplateField HeaderText="Estado Flujo">
                        <ItemTemplate>
                            <span class="odg-badge"><%# Eval("EstadoLiquidacion") %></span>
                            <div style="font-size:11px;color:#475569;margin-top:3px;">Comp: <%# Eval("EstadoCompensacion") %><%# string.IsNullOrEmpty(Convert.ToString(Eval("EstadoContabilidad"))) ? "" : " | Conta: " + Eval("EstadoContabilidad") %></div>
                        </ItemTemplate>
                    </asp:TemplateField>
                    <asp:BoundField DataField="AsesorComercial" HeaderText="Asesor" />
                    <asp:TemplateField HeaderText="Acciones">
                        <ItemTemplate>
                            <asp:LinkButton runat="server" CausesValidation="false" Text="Gestionar Liquidación" CssClass="odg-btn primary" CommandName="GestionarLiqIva" CommandArgument='<%# Eval("FlujoId") %>' />
                        </ItemTemplate>
                    </asp:TemplateField>
                </Columns>
            </asp:GridView>
        </div>
        <div class="odg-table-footer">
            <asp:Label ID="lblPiePaginacionLiqIva" runat="server" />
        </div>
    </asp:Panel>

    <asp:Panel ID="pnlModalLiqIva" runat="server" Visible="false">
        <div class="odg-backdrop" style="z-index:9999980;"></div>
        <section class="odg-modal odg-manage" style="z-index:9999985;" role="dialog" aria-modal="true" aria-label="Gestión Comercial Liquidación IVA">
            <header class="odg-heading">
                <h3>Gestión de Liquidación IVA (Servicios 66/67)</h3>
                <asp:Button ID="btnCerrarModalLiqIva" runat="server" Text="×" CssClass="odg-btn app-dialog-close" CausesValidation="false" OnClick="CerrarModalLiqIva_Click" />
            </header>
            <asp:HiddenField ID="hfFlujoLiqId" runat="server" />
            <div class="odg-body">
                <asp:Label ID="lblMsgModalLiqIva" runat="server" Visible="false" CssClass="odg-message" />
                <div class="odg-box">
                    <div style="display:flex;justify-content:space-between;align-items:center;flex-wrap:wrap;gap:10px;">
                        <div>
                            <h4 style="margin:0;"><asp:Label ID="lblLiqIvaTitulo" runat="server" /></h4>
                            <p style="margin:4px 0 0;"><asp:Label ID="lblLiqIvaResumen" runat="server" /></p>
                        </div>
                        <div style="display:flex;gap:8px;flex-wrap:wrap;">
                            <asp:HyperLink ID="hlComercialPdfVer" runat="server" Target="_blank" CssClass="odg-btn" Text="Ver PDF Liquidación" />
                            <asp:HyperLink ID="hlComercialPdfDescargar" runat="server" Target="_blank" CssClass="odg-btn" Text="Descargar PDF" />
                        </div>
                    </div>
                </div>

                <asp:Panel ID="pnlAccionEnviarLiqCliente" runat="server" CssClass="odg-box" style="margin-top:10px;">
                    <p class="odg-box-title">1. Enviar Liquidación al Cliente por Correo (sin marcar aceptación)</p>
                    <div class="odg-grid-2">
                        <div>
                            <label>Correo destinatario:</label>
                            <asp:TextBox ID="txtCorreoLiqCliente" runat="server" CssClass="odg-input" />
                        </div>
                        <div>
                            <label>CC (opcional):</label>
                            <asp:TextBox ID="txtCorreoLiqCc" runat="server" CssClass="odg-input" />
                        </div>
                    </div>
                    <div>
                        <label>Asunto:</label>
                        <asp:TextBox ID="txtAsuntoLiqCliente" runat="server" CssClass="odg-input" />
                    </div>
                    <div>
                        <label>Mensaje para el cliente:</label>
                        <asp:TextBox ID="txtCuerpoLiqCliente" runat="server" CssClass="odg-input" TextMode="MultiLine" Rows="3" />
                    </div>
                    <div>
                        <asp:Button ID="btnEnviarLiqCliente" runat="server" Text="Enviar PDF al Cliente por Correo" CssClass="odg-btn primary" CausesValidation="false" UseSubmitBehavior="false" OnClick="EnviarLiqCliente_Click" />
                    </div>
                </asp:Panel>

                <asp:Panel ID="pnlAccionDevolverCobranzas" runat="server" CssClass="odg-box" style="margin-top:10px;border-color:#fca5a5;background:#fff5f5;">
                    <p class="odg-box-title" style="color:#991b1b;">2. Devolver a Cobranzas para Corrección</p>
                    <label>Motivo obligatorio:</label>
                    <asp:TextBox ID="txtMotivoDevLiq" runat="server" CssClass="odg-input" TextMode="MultiLine" Rows="2" MaxLength="900" placeholder="Detalle el motivo exacto por el cual Cobranzas debe corregir la liquidación" />
                    <div>
                        <asp:Button ID="btnDevolverLiqCobranzas" runat="server" Text="Devolver a Cobranzas" CssClass="odg-btn" style="background:#dc2626;border-color:#dc2626;color:#fff;" CausesValidation="false" UseSubmitBehavior="false" OnClick="DevolverLiqCobranzas_Click" />
                    </div>
                </asp:Panel>

                <asp:Panel ID="pnlAccionAceptacionCruce" runat="server" CssClass="odg-box" style="margin-top:10px;border-color:#86efac;background:#f0fdf4;">
                    <p class="odg-box-title" style="color:#166534;">3. Aceptación Expresa del Cliente y Autorización de Cruce de Saldos</p>
                    <div class="odg-grid-2">
                        <div>
                            <label>Respaldo de aceptación del cliente (obligatorio PDF/Imagen/Correo):</label>
                            <asp:FileUpload ID="fuRespaldoAceptacionLiq" runat="server" CssClass="odg-input" />
                        </div>
                        <div>
                            <label>Observación de aceptación:</label>
                            <asp:TextBox ID="txtObsAceptacionLiq" runat="server" CssClass="odg-input" MaxLength="500" placeholder="Ej. Aceptado vía correo el dd/mm/yyyy" />
                        </div>
                    </div>
                    <div style="display:flex;gap:10px;flex-wrap:wrap;">
                        <asp:Button ID="btnRegistrarAceptacionLiq" runat="server" Text="Registrar Aceptación del Cliente" CssClass="odg-btn primary" CausesValidation="false" UseSubmitBehavior="false" OnClick="RegistrarAceptacionLiq_Click" />
                        <asp:Button ID="btnAutorizarCruceLiq" runat="server" Text="Autorizar Cruce de Saldos y Enviar a Contabilidad" CssClass="odg-btn" style="background:#0f766e;border-color:#0f766e;color:#fff;" CausesValidation="false" UseSubmitBehavior="false" OnClick="AutorizarCruceLiq_Click" />
                    </div>
                </asp:Panel>

                <details class="odg-reference" style="margin-top:10px;">
                    <summary>Historial de versiones y trazabilidad</summary>
                    <div class="odg-scroll">
                        <asp:GridView ID="gvHistorialLiqIva" runat="server" AutoGenerateColumns="false" GridLines="None" EmptyDataText="Sin eventos registrados.">
                            <Columns>
                                <asp:BoundField DataField="Fecha" HeaderText="Fecha" DataFormatString="{0:dd/MM/yyyy HH:mm}" />
                                <asp:BoundField DataField="VersionNumero" HeaderText="Ver." />
                                <asp:BoundField DataField="AreaActor" HeaderText="Área" />
                                <asp:BoundField DataField="Accion" HeaderText="Acción" />
                                <asp:BoundField DataField="EstadoNuevo" HeaderText="Estado" />
                                <asp:BoundField DataField="Detalle" HeaderText="Detalle" />
                                <asp:BoundField DataField="UsuarioNombre" HeaderText="Usuario" />
                            </Columns>
                        </asp:GridView>
                    </div>
                </details>
            </div>
        </section>
    </asp:Panel>
</section>
