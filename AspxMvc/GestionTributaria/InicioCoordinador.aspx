<%@ Page Title="Pendientes" Language="C#" MasterPageFile="~/Site1.Master" AutoEventWireup="true" CodeBehind="InicioCoordinador.aspx.cs" Inherits="AspxMvc.GestionTributaria.InicioCoordinador" %>

<asp:Content ID="Content1" ContentPlaceHolderID="head" runat="server">
    <style>
        .coord-repository {
            width: 100%;
            box-sizing: border-box;
            padding: 14px 16px 28px;
            font-family: 'Segoe UI', Arial, sans-serif;
            color: #17324a;
        }

        .coord-header {
            display: flex;
            align-items: center;
            justify-content: space-between;
            gap: 18px;
            padding: 18px 20px;
            margin-bottom: 14px;
            border: 1px solid #cfe2ef;
            border-top: 3px solid #087aa5;
            border-radius: 10px;
            background: #ffffff;
            box-shadow: 0 5px 16px rgba(15, 76, 110, 0.06);
        }

        .coord-header-copy {
            min-width: 0;
        }

        .coord-kicker {
            display: block;
            margin-bottom: 4px;
            color: #087aa5;
            font-size: 11px;
            font-weight: 800;
            letter-spacing: .07em;
            text-transform: uppercase;
        }

        .coord-header h1 {
            margin: 0;
            color: #0c3550;
            font-size: 24px;
            font-weight: 850;
            line-height: 1.15;
        }

        .coord-header p {
            max-width: 760px;
            margin: 6px 0 0;
            color: #667f91;
            font-size: 12.5px;
            line-height: 1.45;
        }

        .coord-pending {
            flex: 0 0 auto;
            min-width: 118px;
            padding: 10px 14px;
            border: 1px solid #bcddeb;
            border-radius: 9px;
            background: #f3faff;
            text-align: center;
        }

        .coord-pending strong {
            display: block;
            color: #0a6f9b;
            font-size: 25px;
            font-weight: 850;
            line-height: 1;
        }

        .coord-pending span {
            display: block;
            margin-top: 5px;
            color: #61798b;
            font-size: 10.5px;
            font-weight: 800;
            letter-spacing: .04em;
            text-transform: uppercase;
        }

        .coord-info {
            display: flex;
            align-items: flex-start;
            gap: 9px;
            margin-bottom: 14px;
            padding: 9px 12px;
            border: 1px solid #d5e6f0;
            border-left: 3px solid #38a3d1;
            border-radius: 8px;
            background: #f8fcfe;
            color: #466779;
            font-size: 11.5px;
            line-height: 1.45;
        }

        .coord-info-icon {
            display: inline-flex;
            align-items: center;
            justify-content: center;
            flex: 0 0 20px;
            width: 20px;
            height: 20px;
            border-radius: 50%;
            background: #e0f2fe;
            color: #0369a1;
            font-size: 11px;
            font-weight: 850;
        }

        .coord-card {
            overflow: hidden;
            border: 1px solid #cfe2ef;
            border-radius: 10px;
            background: #ffffff;
            box-shadow: 0 5px 16px rgba(15, 76, 110, 0.05);
        }

        .coord-card-header {
            display: flex;
            align-items: center;
            justify-content: space-between;
            gap: 12px;
            min-height: 44px;
            padding: 9px 14px;
            border-bottom: 1px solid #d6e7f1;
            background: linear-gradient(135deg, #edf8fd 0%, #f9fcfe 100%);
        }

        .coord-card-header h2 {
            margin: 0;
            color: #0c4a6e;
            font-size: 14px;
            font-weight: 800;
        }

        .coord-card-header span {
            color: #71899a;
            font-size: 10.5px;
            font-weight: 650;
        }

        .coord-grid-wrap {
            width: 100%;
            overflow-x: auto;
            padding: 10px;
            box-sizing: border-box;
        }

        .coord-grid {
            width: 100% !important;
            border: 0 !important;
            background: #ffffff !important;
        }

        .coord-grid .rgMasterTable {
            width: 100% !important;
            table-layout: fixed !important;
        }

        .coord-grid .rgHeader {
            padding: 8px 7px !important;
            border: 0 !important;
            border-bottom: 2px solid #c6dfed !important;
            background: #edf7fc !important;
            color: #0b5f86 !important;
            font-size: 10px !important;
            font-weight: 800 !important;
            letter-spacing: .025em !important;
            text-transform: uppercase !important;
        }

        .coord-grid .rgRow td,
        .coord-grid .rgAltRow td {
            padding: 9px 7px !important;
            border: 0 !important;
            border-bottom: 1px solid #eaf1f5 !important;
            vertical-align: middle !important;
            color: #294457 !important;
            font-size: 11px !important;
            line-height: 1.35 !important;
            word-break: break-word;
        }

        .coord-grid .rgAltRow td {
            background: #fbfdfe !important;
        }

        .coord-grid .rgRow:hover td,
        .coord-grid .rgAltRow:hover td {
            background: #f4faff !important;
        }

        .coord-process {
            color: #075985;
            font-family: ui-monospace, Consolas, monospace;
            font-weight: 800;
        }

        .coord-client {
            color: #17324a;
            font-weight: 750;
        }

        .coord-service {
            color: #087aa5;
            font-weight: 750;
        }

        .coord-detail {
            display: block;
            max-height: 52px;
            overflow: hidden;
            color: #5d7485;
            line-height: 1.45;
        }

        .coord-total {
            color: #17324a;
            font-size: 12px;
            font-weight: 850;
            white-space: nowrap;
        }

        .coord-condition {
            display: inline-flex;
            align-items: center;
            min-height: 24px;
            padding: 3px 8px;
            border: 1px solid #f1d69b;
            border-radius: 999px;
            background: #fffaf0;
            color: #9a6505;
            font-size: 9.5px;
            font-weight: 850;
            letter-spacing: .025em;
            text-transform: uppercase;
            white-space: nowrap;
        }

        .coord-reason {
            width: 100%;
            min-height: 56px;
            box-sizing: border-box;
            resize: vertical;
            padding: 7px 8px;
            border: 1px solid #cadce8;
            border-radius: 7px;
            background: #ffffff;
            color: #294457;
            font: inherit;
            font-size: 10.5px;
            outline: none;
        }

        .coord-reason:focus {
            border-color: #2695c5;
            box-shadow: 0 0 0 3px rgba(14, 165, 233, .08);
        }

        .coord-actions {
            display: flex;
            flex-direction: column;
            gap: 6px;
            min-width: 88px;
        }

        .coord-btn {
            display: inline-flex;
            align-items: center;
            justify-content: center;
            min-height: 30px;
            box-sizing: border-box;
            padding: 5px 10px;
            border-radius: 6px;
            font-size: 10.5px;
            font-weight: 800;
            text-decoration: none !important;
            transition: background .15s ease, border-color .15s ease, box-shadow .15s ease;
            white-space: nowrap;
        }

        .coord-btn-approve {
            border: 1px solid #086f99;
            background: #087aa5;
            color: #ffffff !important;
        }

        .coord-btn-approve:hover {
            border-color: #075985;
            background: #075985;
            color: #ffffff !important;
        }

        .coord-btn-reject {
            border: 1px solid #e3a8ad;
            background: #ffffff;
            color: #b4232f !important;
        }

        .coord-btn-reject:hover {
            border-color: #d77880;
            background: #fff5f5;
            color: #981b27 !important;
        }

        .coord-btn-secondary {
            border: 1px solid #cbd5e1;
            background: #ffffff;
            color: #086f99 !important;
        }

        .coord-btn-secondary:hover {
            border-color: #087aa5;
            background: #f0f9ff;
            color: #075985 !important;
        }

        .coord-gestion-wrap {
            display: flex;
            flex-direction: column;
            gap: 6px;
            align-items: flex-start;
        }

        .coord-gestion-actions {
            display: flex;
            gap: 6px;
            flex-wrap: wrap;
            align-items: center;
        }

        .coord-status-badge {
            display: inline-flex;
            align-items: center;
            gap: 5px;
            padding: 3px 9px;
            border-radius: 999px;
            font-size: 11px;
            font-weight: 800;
            line-height: 1.25;
            white-space: nowrap;
        }

        .coord-status-badge.is-pending {
            background: #fef3c7;
            color: #92400e;
            border: 1px solid #fcd34d;
        }

        .coord-status-badge.is-validating {
            background: #e0f2fe;
            color: #0369a1;
            border: 1px solid #7dd3fc;
        }

        .coord-status-sub {
            display: block;
            font-size: 10.5px;
            color: #64748b;
            line-height: 1.25;
        }

        .coord-status-sub-title {
            display: block;
            font-size: 11px;
            font-weight: 700;
            color: #0369a1;
            line-height: 1.25;
        }

        .coord-doc-menu {
            position: relative;
            display: inline-flex;
        }

        .coord-btn-doc-trigger {
            border: 1px solid #cbd5e1;
            background: #ffffff;
            color: #334155 !important;
            padding: 5px 8px;
            min-width: 32px;
            cursor: pointer;
        }

        .coord-btn-doc-trigger:hover,
        .coord-btn-doc-trigger.is-open {
            border-color: #087aa5;
            background: #f0f9ff;
            color: #075985 !important;
        }

        .coord-doc-dropdown {
            display: none;
            position: fixed;
            z-index: 10060;
            min-width: 225px;
            padding: 5px;
            background: #ffffff;
            border: 1px solid #cbd5e1;
            border-radius: 8px;
            box-shadow: 0 10px 25px rgba(15, 23, 42, 0.14);
        }

        .coord-doc-dropdown.is-open {
            display: flex;
            flex-direction: column;
            gap: 2px;
        }

        .coord-doc-item {
            display: flex;
            align-items: center;
            gap: 8px;
            padding: 7px 10px;
            border-radius: 6px;
            color: #1e293b !important;
            font-size: 12px;
            font-weight: 650;
            text-decoration: none !important;
            white-space: nowrap;
            transition: background .12s ease, color .12s ease;
        }

        .coord-doc-item:hover {
            background: #f0f9ff;
            color: #0369a1 !important;
        }

        .coord-empty {
            margin: 8px 0;
            padding: 20px 14px;
            border: 1px dashed #c9dce8;
            border-radius: 8px;
            background: #f9fcfe;
            color: #60798a;
            text-align: center;
            font-size: 12px;
            font-weight: 650;
        }

        .coord-grid .rgPager {
            border: 0 !important;
            border-top: 1px solid #e2edf3 !important;
            background: #f8fbfd !important;
            color: #587184 !important;
            font-size: 10.5px !important;
        }

        .coord-tabs, .coord-search {
            display: flex;
            align-items: center;
            flex-wrap: wrap;
            gap: 8px;
            margin-bottom: 14px;
        }

        .coord-tab {
            padding: 8px 12px;
            border: 1px solid #cfe2ef;
            border-radius: 7px;
            background: #fff;
            color: #0c3550;
            font-weight: 700;
        }

        .coord-tab.is-active {
            background: #087aa5;
            color: #fff;
        }

        .coord-search { padding: 0 14px; }
        .coord-search .coord-reason { width: min(100%, 300px); min-height: 34px; }
        .coord-grid.coord-cobros .rgMasterTable { min-width: 730px !important; }
        .coord-error { display: block; margin: 10px 14px; color: #981b27; }

        @media (max-width: 900px) {
            .coord-header {
                align-items: flex-start;
                flex-direction: column;
            }

            .coord-pending {
                min-width: 100px;
            }

            .coord-grid .rgMasterTable {
                min-width: 1050px !important;
            }
        }
    </style>
</asp:Content>

<asp:Content ID="Content2" ContentPlaceHolderID="MainContent" runat="server">
    <telerik:RadAjaxLoadingPanel ID="RadAjaxLoadingPanel1" runat="server" Skin="Default"></telerik:RadAjaxLoadingPanel>
    <telerik:RadAjaxPanel ID="RadAjaxPanel1" runat="server" Width="100%" LoadingPanelID="RadAjaxLoadingPanel1">
        <main class="coord-repository">
            <nav class="coord-tabs" aria-label="Pendientes de Comercial">
                <asp:HyperLink ID="lnkCobros" runat="server" CssClass="coord-tab" NavigateUrl="~/GestionTributaria/InicioCoordinador.aspx">Cobros pendientes</asp:HyperLink>
                <asp:HyperLink ID="lnkSeguimientoComercial" runat="server" CssClass="coord-tab" NavigateUrl="~/GestionTributaria/InicioCoordinador.aspx?vista=seguimiento">Finalizadas y pagadas</asp:HyperLink>
                <asp:HyperLink ID="lnkVentasSinAnticipo" runat="server" CssClass="coord-tab" Visible="false" NavigateUrl="~/GestionTributaria/InicioCoordinador.aspx?vista=sin-anticipo">Ventas sin anticipo</asp:HyperLink>
            </nav>

            <asp:Panel ID="pnlCobros" runat="server" DefaultButton="btnBuscarCobros">
                <section class="coord-header">
                    <div class="coord-header-copy">
                        <span class="coord-kicker">Comercial</span>
                        <h1>Cobros pendientes</h1>
                        <p>Servicios de Ventas finalizados en Análisis con saldo en el plazo comercial de 10 días.</p>
                    </div>
                    <asp:HyperLink ID="lnkAsignacionPagos" runat="server" CssClass="coord-btn coord-btn-approve" Visible="false" NavigateUrl="~/GestionTributaria/Cobranza/AsignacionPagos.aspx">Asignación de pagos</asp:HyperLink>
                </section>

                <section class="coord-card">
                    <div class="coord-card-header"><h2>Servicios por cobrar</h2></div>
                    <div class="coord-search">
                        <asp:Label runat="server" AssociatedControlID="txtBuscarCobros" Text="Buscar" />
                        <asp:TextBox ID="txtBuscarCobros" runat="server" CssClass="coord-reason" MaxLength="100" placeholder="Cliente, proceso o servicio" />
                        <asp:Button ID="btnBuscarCobros" runat="server" CssClass="coord-btn coord-btn-approve" Text="Buscar" OnClick="btnBuscarCobros_Click" />
                    </div>
                    <asp:Label ID="lblErrorCobros" runat="server" CssClass="coord-error" role="alert" Visible="false" />
                    <div class="coord-grid-wrap">
                        <telerik:RadGrid ID="RadGridCobros" runat="server" CssClass="coord-grid coord-cobros" RenderMode="Lightweight" GridLines="None"
                            AllowPaging="true" AllowCustomPaging="true" PageSize="25" OnNeedDataSource="RadGridCobros_NeedDataSource">
                            <MasterTableView AutoGenerateColumns="false">
                                <PagerStyle Mode="NextPrevAndNumeric" />
                                <NoRecordsTemplate><div class="coord-empty">No hay cobros para mostrar.</div></NoRecordsTemplate>
                                <Columns>
                                    <telerik:GridBoundColumn DataField="NumeroDocumento" HeaderText="Nº Proceso" HtmlEncode="true" />
                                    <telerik:GridBoundColumn DataField="Cliente" HeaderText="Cliente" HtmlEncode="true" />
                                    <telerik:GridBoundColumn DataField="Servicio" HeaderText="Servicio" HtmlEncode="true" />
                                    <telerik:GridBoundColumn DataField="FechaLimite" HeaderText="Fecha límite" DataFormatString="{0:dd/MM/yyyy HH:mm}" />
                                    <telerik:GridBoundColumn DataField="SaldoPendiente" HeaderText="Disponible ($)" DataFormatString="{0:N2}" />
                                    <telerik:GridBoundColumn DataField="MontoEnValidacion" HeaderText="En validación ($)" DataFormatString="{0:N2}" />
                                    <telerik:GridTemplateColumn HeaderText="Gestión" HeaderStyle-Width="195px">
                                        <ItemTemplate>
                                            <div class="coord-gestion-wrap">
                                                <asp:PlaceHolder runat="server" Visible='<%# Convert.ToDecimal(Eval("SaldoPendiente")) > 0m && Convert.ToDecimal(Eval("MontoEnValidacion")) <= 0m %>'>
                                                    <span class="coord-status-badge is-pending">
                                                        <svg viewBox="0 0 24 24" width="12" height="12" fill="none" stroke="currentColor" stroke-width="2.2" aria-hidden="true"><circle cx="12" cy="12" r="9"></circle><path d="M12 7v5l3 2"></path></svg>
                                                        Pendiente de pago
                                                    </span>
                                                    <div class="coord-gestion-actions">
                                                        <asp:HyperLink runat="server" CssClass="coord-btn coord-btn-approve"
                                                            NavigateUrl='<%# string.Format("~/GestionTributaria/Cobranza/RegistroPago.aspx?origen=pendientes&idCli={0}&idDoc={1}", Eval("IdCliente"), Eval("IdDocumentoCartera")) %>'>Registrar cobro</asp:HyperLink>
                                                        <div class="coord-doc-menu">
                                                            <button type="button" class="coord-btn coord-btn-doc-trigger" title="Opciones de estado de cuenta" aria-haspopup="true" aria-expanded="false" onclick="return toggleDocMenu(this, event);">
                                                                <svg viewBox="0 0 24 24" width="14" height="14" fill="none" stroke="currentColor" stroke-width="2.1" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true"><path d="M14 2H6a2 2 0 0 0-2 2v16a2 2 0 0 0 2 2h12a2 2 0 0 0 2-2V8z"></path><polyline points="14 2 14 8 20 8"></polyline><line x1="16" y1="13" x2="8" y2="13"></line><line x1="16" y1="17" x2="8" y2="17"></line></svg>
                                                            </button>
                                                            <div class="coord-doc-dropdown" role="menu">
                                                                <asp:HyperLink runat="server" CssClass="coord-doc-item" Target="_blank"
                                                                    NavigateUrl='<%# string.Format("~/GestionTributaria/Cobranza/EstadoCuenta.aspx?origen=pendientes&idCli={0}&idDoc={1}", Eval("IdCliente"), Eval("IdDocumentoCartera")) %>'>
                                                                    <svg viewBox="0 0 24 24" width="14" height="14" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true"><path d="M1 12s4-8 11-8 11 8 11 8-4 8-11 8-11-8-11-8z"></path><circle cx="12" cy="12" r="3"></circle></svg>
                                                                    <span>Previsualizar estado de cuenta</span>
                                                                </asp:HyperLink>
                                                                <asp:HyperLink runat="server" CssClass="coord-doc-item" Target="_blank"
                                                                    NavigateUrl='<%# string.Format("~/GestionTributaria/InicioCoordinador.aspx?estadoCuentaDoc={0}&idCli={1}", Eval("IdDocumentoCartera"), Eval("IdCliente")) %>'>
                                                                    <svg viewBox="0 0 24 24" width="14" height="14" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true"><path d="M21 15v4a2 2 0 0 1-2 2H5a2 2 0 0 1-2-2v-4"></path><polyline points="7 10 12 15 17 10"></polyline><line x1="12" y1="15" x2="12" y2="3"></line></svg>
                                                                    <span>Descargar estado de cuenta</span>
                                                                </asp:HyperLink>
                                                            </div>
                                                        </div>
                                                    </div>
                                                </asp:PlaceHolder>
                                                <asp:PlaceHolder runat="server" Visible='<%# Convert.ToDecimal(Eval("MontoEnValidacion")) > 0m || Convert.ToDecimal(Eval("SaldoPendiente")) <= 0m %>'>
                                                    <span class="coord-status-badge is-validating" title="El pago ya fue registrado y el servicio se encuentra en validación de Cobranza. La asignación del pago será gestionada por el área de Cobranza.">
                                                        <svg viewBox="0 0 24 24" width="12" height="12" fill="none" stroke="currentColor" stroke-width="2.2" aria-hidden="true"><path d="M12 22s8-4 8-10V5l-8-3-8 3v7c0 6 8 10 8 10z"></path><path d="m9 12 2 2 4-4"></path></svg>
                                                        Pago registrado
                                                    </span>
                                                    <span class="coord-status-sub-title">En validación por Cobranza</span>
                                                    <small class="coord-status-sub">Pendiente de asignación por Cobranza</small>
                                                </asp:PlaceHolder>
                                            </div>
                                        </ItemTemplate>
                                    </telerik:GridTemplateColumn>
                                </Columns>
                            </MasterTableView>
                        </telerik:RadGrid>
                    </div>
                </section>
            </asp:Panel>

            <asp:Panel ID="pnlSeguimientoComercial" runat="server" Visible="false" DefaultButton="btnBuscarSeguimiento">
                <section class="coord-header">
                    <div class="coord-header-copy">
                        <span class="coord-kicker">Comercial</span>
                        <h1>Finalizadas y pagadas</h1>
                        <p>Servicios finalizados en Análisis o Facturación Electrónica sin saldo pendiente dentro del plazo comercial de 10 días.</p>
                    </div>
                </section>

                <section class="coord-card">
                    <div class="coord-card-header"><h2>Seguimiento comercial</h2></div>
                    <div class="coord-search">
                        <asp:Label runat="server" AssociatedControlID="txtBuscarSeguimiento" Text="Buscar" />
                        <asp:TextBox ID="txtBuscarSeguimiento" runat="server" CssClass="coord-reason" MaxLength="100" placeholder="Cliente, proceso o servicio" />
                        <asp:Button ID="btnBuscarSeguimiento" runat="server" CssClass="coord-btn coord-btn-approve" Text="Buscar" OnClick="btnBuscarSeguimiento_Click" />
                    </div>
                    <asp:Label ID="lblErrorSeguimiento" runat="server" CssClass="coord-error" role="alert" Visible="false" />
                    <div class="coord-grid-wrap">
                        <telerik:RadGrid ID="RadGridSeguimiento" runat="server" CssClass="coord-grid coord-cobros" RenderMode="Lightweight" GridLines="None"
                            AllowPaging="true" AllowCustomPaging="true" PageSize="25" OnNeedDataSource="RadGridSeguimiento_NeedDataSource">
                            <MasterTableView AutoGenerateColumns="false">
                                <PagerStyle Mode="NextPrevAndNumeric" />
                                <NoRecordsTemplate><div class="coord-empty">No hay ventas finalizadas y pagadas en el plazo reciente.</div></NoRecordsTemplate>
                                <Columns>
                                    <telerik:GridBoundColumn DataField="NumeroDocumento" HeaderText="Nº Proceso" HtmlEncode="true" />
                                    <telerik:GridBoundColumn DataField="Cliente" HeaderText="Cliente" HtmlEncode="true" />
                                    <telerik:GridBoundColumn DataField="Servicio" HeaderText="Servicio" HtmlEncode="true" />
                                    <telerik:GridBoundColumn DataField="FechaFinalizacionAnalisis" HeaderText="Finalización" DataFormatString="{0:dd/MM/yyyy HH:mm}" />
                                    <telerik:GridBoundColumn DataField="TotalVenta" HeaderText="Total ($)" DataFormatString="{0:N2}" />
                                    <telerik:GridBoundColumn DataField="EstadoPago" HeaderText="Estado pago" HtmlEncode="true" />
                                    <telerik:GridTemplateColumn HeaderText="Seguimiento">
                                        <ItemTemplate>
                                            <asp:HyperLink runat="server" CssClass="coord-btn coord-btn-approve"
                                                NavigateUrl='<%# string.Format("~/GestionTributaria/Cliente360.aspx?clienteId={0}&ventaId={1}", Eval("IdCliente"), Eval("VentaId")) %>'>Ver en Cliente 360</asp:HyperLink>
                                        </ItemTemplate>
                                    </telerik:GridTemplateColumn>
                                </Columns>
                            </MasterTableView>
                        </telerik:RadGrid>
                    </div>
                </section>
            </asp:Panel>

            <asp:Panel ID="pnlVentasSinAnticipo" runat="server" Visible="false">
            <section class="coord-header">
                <div class="coord-header-copy">
                    <span class="coord-kicker">Coordinación Comercial</span>
                    <h1>Ventas sin anticipo</h1>
                    <p>Repositorio exclusivo de ventas enviadas sin anticipo. El coordinador comercial debe aprobarlas para que continúen al flujo correspondiente o rechazarlas indicando el motivo.</p>
                </div>
                <div class="coord-pending" aria-label="Ventas pendientes">
                    <strong><asp:Label ID="lblPendientes" runat="server" Text="0"></asp:Label></strong>
                    <span>Pendientes</span>
                </div>
            </section>

            

            <section class="coord-card">
                <div class="coord-card-header">
                    <h2>Pendientes de decisión</h2>
                    <span>Condición de pago: Sin anticipo</span>
                </div>

                <div class="coord-grid-wrap">
                    <telerik:RadGrid ID="RadGridVentas" runat="server"
                        CssClass="coord-grid"
                        RenderMode="Lightweight"
                        GridLines="None"
                        AllowPaging="True"
                        AllowSorting="True"
                        PageSize="20"
                        OnNeedDataSource="RadGridVentas_NeedDataSource"
                        OnItemCommand="RadGridVentas_ItemCommand">
                        <GroupingSettings CollapseAllTooltip="Contraer todos los grupos" />
                        <MasterTableView DataKeyNames="COD" AutoGenerateColumns="False" TableLayout="Fixed">
                            <PagerStyle Mode="NextPrevAndNumeric" PageButtonCount="5"
                                AlwaysVisible="true"
                                PagerTextFormat="{4} página {0} de {1}, registros {2} al {3} de {5}" />
                            <NoRecordsTemplate>
                                <div class="coord-empty">No hay ventas sin anticipo pendientes de aprobación.</div>
                            </NoRecordsTemplate>
                            <Columns>
                                <telerik:GridTemplateColumn HeaderText="Nº Proceso" SortExpression="PROCESO" HeaderStyle-Width="8%">
                                    <ItemTemplate>
                                        <span class="coord-process"><%# Eval("PROCESO") %></span>
                                    </ItemTemplate>
                                </telerik:GridTemplateColumn>

                                <telerik:GridBoundColumn DataField="FECHAINGRESO" HeaderText="Ingreso" SortExpression="FECHAINGRESO" HeaderStyle-Width="8%" ItemStyle-Wrap="false"></telerik:GridBoundColumn>

                                <telerik:GridBoundColumn DataField="VENDEDOR" HeaderText="Vendedor" SortExpression="VENDEDOR" HeaderStyle-Width="10%"></telerik:GridBoundColumn>

                                <telerik:GridTemplateColumn HeaderText="Cliente" SortExpression="CLIENTE" HeaderStyle-Width="15%">
                                    <ItemTemplate>
                                        <span class="coord-client"><%# Eval("CLIENTE") %></span>
                                    </ItemTemplate>
                                </telerik:GridTemplateColumn>

                                <telerik:GridTemplateColumn HeaderText="Servicio" SortExpression="SERVICIO" HeaderStyle-Width="12%">
                                    <ItemTemplate>
                                        <span class="coord-service"><%# Eval("SERVICIO") %></span>
                                    </ItemTemplate>
                                </telerik:GridTemplateColumn>

                                <telerik:GridTemplateColumn HeaderText="Detalle" HeaderStyle-Width="16%">
                                    <ItemTemplate>
                                        <span class="coord-detail" title='<%# Eval("DETALLE") %>'><%# Eval("DETALLE") %></span>
                                    </ItemTemplate>
                                </telerik:GridTemplateColumn>

                                <telerik:GridTemplateColumn HeaderText="Total" SortExpression="TOTAL" HeaderStyle-Width="8%">
                                    <ItemTemplate>
                                        <span class="coord-total">$<%# Eval("TOTAL", "{0:N2}") %></span>
                                    </ItemTemplate>
                                </telerik:GridTemplateColumn>

                                <telerik:GridTemplateColumn HeaderText="Condición" HeaderStyle-Width="9%">
                                    <ItemTemplate>
                                        <span class="coord-condition">Sin anticipo</span>
                                    </ItemTemplate>
                                </telerik:GridTemplateColumn>

                                <telerik:GridTemplateColumn HeaderText="Motivo / observación" HeaderStyle-Width="15%">
                                    <ItemTemplate>
                                        <asp:TextBox ID="txtMotivo" runat="server"
                                            CssClass="coord-reason"
                                            TextMode="MultiLine"
                                            MaxLength="500"
                                            placeholder="Obligatorio si rechaza"></asp:TextBox>
                                    </ItemTemplate>
                                </telerik:GridTemplateColumn>

                                <telerik:GridTemplateColumn HeaderText="Decisión" HeaderStyle-Width="10%">
                                    <ItemTemplate>
                                        <div class="coord-actions">
                                            <asp:LinkButton ID="btnAprobar" runat="server"
                                                CssClass="coord-btn coord-btn-approve"
                                                CommandName="AprobarVenta"
                                                CausesValidation="false"
                                                OnClientClick="return confirm('¿Aprobar esta venta sin anticipo?');">Aprobar</asp:LinkButton>
                                            <asp:LinkButton ID="btnRechazar" runat="server"
                                                CssClass="coord-btn coord-btn-reject"
                                                CommandName="RechazarVenta"
                                                CausesValidation="false"
                                                OnClientClick="return confirm('¿Rechazar esta venta sin anticipo?');">Rechazar</asp:LinkButton>
                                        </div>
                                    </ItemTemplate>
                                </telerik:GridTemplateColumn>
                            </Columns>
                        </MasterTableView>
                    </telerik:RadGrid>
                </div>
            </section>
            </asp:Panel>
        </main>
    </telerik:RadAjaxPanel>
    <script type="text/javascript">
        (function () {
            function cerrarMenusDoc(exceptoMenu) {
                var abiertos = document.querySelectorAll('.coord-doc-dropdown.is-open');
                for (var i = 0; i < abiertos.length; i++) {
                    if (abiertos[i] !== exceptoMenu) {
                        abiertos[i].classList.remove('is-open');
                        var btn = abiertos[i].previousElementSibling;
                        if (btn) {
                            btn.classList.remove('is-open');
                            btn.setAttribute('aria-expanded', 'false');
                        }
                    }
                }
            }

            window.toggleDocMenu = function (btn, ev) {
                if (ev) {
                    ev.preventDefault();
                    ev.stopPropagation();
                }
                var menu = btn.nextElementSibling;
                if (!menu) return false;
                var estabaAbierto = menu.classList.contains('is-open');
                cerrarMenusDoc(null);
                if (!estabaAbierto) {
                    menu.classList.add('is-open');
                    btn.classList.add('is-open');
                    btn.setAttribute('aria-expanded', 'true');
                    var rect = btn.getBoundingClientRect();
                    var menuW = menu.offsetWidth || 225;
                    var menuH = menu.offsetHeight || 82;
                    var left = Math.max(8, Math.min(rect.right - menuW, window.innerWidth - menuW - 8));
                    var top = rect.bottom + 4;
                    if (top + menuH > window.innerHeight - 8) {
                        top = Math.max(8, rect.top - menuH - 4);
                    }
                    menu.style.left = left + 'px';
                    menu.style.top = top + 'px';
                }
                return false;
            };

            document.addEventListener('click', function (ev) {
                if (!ev.target.closest || !ev.target.closest('.coord-doc-menu')) {
                    cerrarMenusDoc(null);
                }
            });
            document.addEventListener('keydown', function (ev) {
                if (ev.key === 'Escape') cerrarMenusDoc(null);
            });
            window.addEventListener('scroll', function () { cerrarMenusDoc(null); }, true);
        }());
    </script>
</asp:Content>
