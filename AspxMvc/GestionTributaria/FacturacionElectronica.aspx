<%@ Page Title="Facturación electrónica" Language="C#" MasterPageFile="~/Site1.Master" AutoEventWireup="true" CodeBehind="FacturacionElectronica.aspx.cs" Inherits="AspxMvc.GestionTributaria.FacturacionElectronica" %>

<asp:Content ID="ContentHead" ContentPlaceHolderID="head" runat="server">
    <style>
        #fePage {
            width: 100%;
            max-width: 1560px;
            margin: 10px auto 40px;
            padding: 0 16px;
            box-sizing: border-box;
            color: #0f172a;
            font-family: 'Segoe UI', -apple-system, BlinkMacSystemFont, Roboto, sans-serif;
            text-align: left;
        }

        #fePage * { box-sizing: border-box; }

        #fePage .fe-header,
        #fePage .fe-panel {
            background: #fff;
            border: 1px solid #cce4f5;
            border-radius: 10px;
            box-shadow: 0 3px 12px rgba(2, 132, 199, 0.06);
        }

        #fePage .fe-header {
            border-top: 4px solid #0284c7;
            padding: 18px 22px;
            margin-bottom: 14px;
            display: flex;
            align-items: center;
            justify-content: space-between;
            gap: 18px;
            flex-wrap: wrap;
        }

        #fePage .fe-kicker {
            color: #0284c7;
            font-size: .72rem;
            font-weight: 800;
            letter-spacing: .09em;
            text-transform: uppercase;
        }

        #fePage h1 {
            margin: 3px 0 4px;
            color: #0c4a6e;
            font-size: 1.55rem;
            line-height: 1.2;
        }

        #fePage .fe-subtitle {
            margin: 0;
            color: #64748b;
            font-size: .88rem;
        }

        #fePage .fe-system {
            display: inline-flex;
            align-items: center;
            gap: 8px;
            padding: 8px 12px;
            border: 1px solid #bae6fd;
            border-radius: 999px;
            background: #f0f9ff;
            color: #0369a1;
            font-size: .8rem;
            font-weight: 800;
        }

        #fePage .fe-system-dot {
            width: 8px;
            height: 8px;
            border-radius: 50%;
            background: #0ea5e9;
            box-shadow: 0 0 0 4px rgba(14, 165, 233, .12);
        }

        #fePage .fe-metrics {
            display: grid;
            grid-template-columns: repeat(3, minmax(0, 1fr));
            gap: 12px;
            margin-bottom: 14px;
        }

        #fePage .fe-metric {
            padding: 14px 16px;
            border: 1px solid #dbeafe;
            border-radius: 9px;
            background: #fff;
            box-shadow: 0 2px 8px rgba(15, 23, 42, .04);
        }

        #fePage .fe-metric-label {
            color: #64748b;
            font-size: .75rem;
            font-weight: 700;
            text-transform: uppercase;
            letter-spacing: .04em;
        }

        #fePage .fe-metric-value {
            display: block;
            margin-top: 5px;
            color: #075985;
            font-size: 1.45rem;
            font-weight: 850;
        }

        #fePage .fe-panel { overflow: hidden; }

        #fePage .fe-provider-link {
            margin-left: 12px;
            color: #0369a1;
            font-size: .82rem;
            font-weight: 750;
            text-decoration: underline;
        }

        #fePage .fe-panel-title {
            padding: 14px 18px;
            border-bottom: 1px solid #cce4f5;
            background: #f8fcff;
            color: #0c4a6e;
            font-size: .95rem;
            font-weight: 800;
        }

        #fePage .fe-table-wrap { overflow-x: auto; }

        #fePage table {
            width: 100%;
            min-width: 900px;
            border-collapse: collapse;
        }

        #fePage th {
            padding: 11px 14px;
            background: #eaf6fc;
            color: #075985;
            font-size: .72rem;
            font-weight: 800;
            text-align: left;
            text-transform: uppercase;
            letter-spacing: .03em;
        }

        #fePage .fe-empty {
            padding: 42px 18px 46px;
            text-align: center;
        }

        #fePage .fe-empty-icon {
            width: 46px;
            height: 46px;
            margin: 0 auto 12px;
            display: flex;
            align-items: center;
            justify-content: center;
            border-radius: 14px;
            background: #e0f2fe;
            color: #0284c7;
            font-size: 1.35rem;
            font-weight: 900;
        }

        #fePage .fe-empty strong {
            display: block;
            margin-bottom: 5px;
            color: #0c4a6e;
            font-size: .95rem;
        }

        #fePage .fe-empty span {
            color: #64748b;
            font-size: .82rem;
        }

        #fePage .fe-filters {
            display: grid;
            grid-template-columns: minmax(220px, 1.6fr) repeat(4, minmax(150px, 1fr)) auto;
            gap: 12px;
            align-items: end;
            padding: 15px 18px;
            margin-bottom: 14px;
        }

        #fePage .fe-field label {
            display: block;
            margin-bottom: 6px;
            color: #334155;
            font-size: .7rem;
            font-weight: 800;
            text-transform: uppercase;
        }

        #fePage .fe-input,
        #fePage .fe-select {
            width: 100%;
            min-height: 39px;
            padding: 8px 11px;
            border: 1px solid #bfd5e5;
            border-radius: 7px;
            background: #fff;
            color: #0f172a;
            font: inherit;
            font-size: .82rem;
        }

        #fePage .fe-input:focus,
        #fePage .fe-select:focus {
            outline: 2px solid rgba(14, 165, 233, .18);
            border-color: #0284c7;
        }

        #fePage .fe-actions {
            display: flex;
            gap: 8px;
        }

        #fePage .fe-btn {
            min-height: 39px;
            padding: 8px 14px;
            border: 1px solid #0284c7;
            border-radius: 7px;
            background: #0284c7;
            color: #fff;
            font-size: .8rem;
            font-weight: 800;
            cursor: pointer;
        }

        #fePage .fe-btn--secondary {
            background: #fff;
            color: #0369a1;
            border-color: #bfd5e5;
        }

        #fePage .fe-panel-heading {
            display: flex;
            align-items: center;
            justify-content: space-between;
            gap: 12px;
            padding: 14px 18px;
            border-bottom: 1px solid #cce4f5;
            background: #f8fcff;
        }

        #fePage .fe-panel-heading .fe-panel-title { padding: 0; border: 0; background: transparent; }

        #fePage .fe-heading-group {
            display: inline-flex;
            align-items: center;
            gap: 14px;
            flex-wrap: wrap;
        }

        #fePage .fe-credentials-card {
            margin-bottom: 16px;
            padding: 14px 18px;
            border: 1px solid #bae6fd;
            border-radius: 9px;
            background: #f8fcff;
            box-shadow: 0 1px 4px rgba(14, 165, 233, .06);
        }

        #fePage .fe-credentials-header {
            margin-bottom: 12px;
            padding-bottom: 8px;
            border-bottom: 1px solid #e0f2fe;
        }

        #fePage .fe-credentials-title {
            color: #0369a1;
            font-size: .8rem;
            font-weight: 800;
            text-transform: uppercase;
            letter-spacing: .05em;
        }

        #fePage .fe-credentials-grid {
            display: grid;
            grid-template-columns: repeat(3, minmax(0, 1fr));
            gap: 16px;
            align-items: start;
        }

        @media (max-width: 768px) {
            #fePage .fe-credentials-grid {
                grid-template-columns: 1fr;
            }
        }

        #fePage .fe-credential-col {
            display: flex;
            flex-direction: column;
            gap: 4px;
        }

        #fePage .fe-credential-label {
            color: #64748b;
            font-size: .74rem;
            font-weight: 700;
            text-transform: uppercase;
            letter-spacing: .03em;
        }

        #fePage .fe-credential-val-row {
            display: inline-flex;
            align-items: center;
            gap: 8px;
            min-height: 28px;
        }

        #fePage .fe-credential-value {
            color: #0f172a;
            font-size: .88rem;
            font-weight: 600;
            word-break: break-all;
        }

        #fePage .fe-btn-toggle-pass {
            padding: 3px 9px;
            border: 1px solid #7dd3fc;
            border-radius: 5px;
            background: #ffffff;
            color: #0369a1;
            font-size: .75rem;
            font-weight: 700;
            cursor: pointer;
            line-height: 1.2;
            transition: all .15s ease;
        }

        #fePage .fe-btn-toggle-pass:hover {
            background: #e0f2fe;
            border-color: #0284c7;
        }

        #fePage .fe-credential-link {
            display: inline-flex;
            align-items: center;
            color: #0284c7;
            font-size: .88rem;
            font-weight: 700;
            text-decoration: underline;
            min-height: 28px;
        }

        #fePage .fe-credential-link:hover {
            color: #0369a1;
        }

        #fePage .fe-credentials-empty {
            color: #64748b;
            font-size: .85rem;
            font-style: italic;
            padding: 4px 0;
        }

        #fePage .fe-count {
            padding: 4px 9px;
            border-radius: 999px;
            background: #e0f2fe;
            color: #0369a1;
            font-size: .72rem;
            font-weight: 800;
        }

        #fePage .fe-grid {
            width: 100%;
            min-width: 1440px;
            border-collapse: collapse;
            table-layout: fixed;
        }

        #fePage .fe-grid th {
            white-space: nowrap;
        }

        #fePage .fe-grid td {
            padding: 11px 14px;
            border-bottom: 1px solid #e2e8f0;
            color: #334155;
            font-size: .78rem;
            line-height: 1.4;
            vertical-align: top;
            overflow-wrap: anywhere;
        }

        #fePage .fe-grid tr:hover td { background: #f8fcff; }
        #fePage .fe-grid .fe-process { color: #0369a1; font-weight: 800; white-space: nowrap; }
        #fePage .fe-grid .fe-client { color: #0f172a; font-weight: 700; }
        #fePage .fe-grid .fe-detail { white-space: normal; }
        #fePage .fe-grid .fe-money { white-space: nowrap; font-weight: 800; color: #0f766e; }

        #fePage .fe-grid th:nth-child(1), #fePage .fe-grid td:nth-child(1) { width: 90px; }
        #fePage .fe-grid th:nth-child(2), #fePage .fe-grid td:nth-child(2) { width: 220px; }
        #fePage .fe-grid th:nth-child(3), #fePage .fe-grid td:nth-child(3) { width: 125px; }
        #fePage .fe-grid th:nth-child(4), #fePage .fe-grid td:nth-child(4) { width: 150px; }
        #fePage .fe-grid th:nth-child(5), #fePage .fe-grid td:nth-child(5) { width: 210px; }
        #fePage .fe-grid th:nth-child(6), #fePage .fe-grid td:nth-child(6),
        #fePage .fe-grid th:nth-child(7), #fePage .fe-grid td:nth-child(7) { width: 90px; }
        #fePage .fe-grid th:nth-child(8), #fePage .fe-grid td:nth-child(8) { width: 145px; }
        #fePage .fe-grid th:nth-child(9), #fePage .fe-grid td:nth-child(9) { width: 110px; }
        #fePage .fe-grid th:nth-child(10), #fePage .fe-grid td:nth-child(10) { width: 90px; }
        #fePage .fe-grid th:nth-child(11), #fePage .fe-grid td:nth-child(11) { width: 130px; }

        #fePage .fe-status {
            display: inline-flex;
            padding: 4px 8px;
            border: 1px solid #bae6fd;
            border-radius: 999px;
            background: #f0f9ff;
            color: #0369a1;
            font-size: .68rem;
            font-weight: 800;
            white-space: nowrap;
        }

        #fePage .fe-status--done { border-color: #bbf7d0; background: #f0fdf4; color: #15803d; }
        #fePage .fe-status--returned { border-color: #fed7aa; background: #fff7ed; color: #c2410c; }

        #fePage .fe-row-action {
            display: inline-flex;
            align-items: center;
            justify-content: center;
            min-height: 30px;
            padding: 5px 9px;
            border: 1px solid #7dd3fc;
            border-radius: 6px;
            background: #f0f9ff;
            color: #0369a1;
            font-size: .72rem;
            font-weight: 800;
            text-decoration: none;
        }

        #fePage .fe-message {
            display: block;
            margin-bottom: 14px;
            padding: 11px 14px;
            border: 1px solid #bae6fd;
            border-radius: 8px;
            background: #f0f9ff;
            color: #075985;
            font-size: .82rem;
            font-weight: 700;
        }

        #fePage .fe-message--error { border-color: #fecaca; background: #fef2f2; color: #b91c1c; }
        #fePage .fe-message--ok { border-color: #bbf7d0; background: #f0fdf4; color: #15803d; }

        #fePage .fe-management { margin-bottom: 14px; }
        #fePage .fe-management-body { padding: 18px; }
        #fePage .fe-management-context { margin: 0 0 15px; color: #475569; font-size: .84rem; }
        #fePage .fe-management-grid {
            display: grid;
            grid-template-columns: repeat(3, minmax(0, 1fr));
            gap: 14px;
        }
        #fePage .fe-field--wide { grid-column: span 2; }
        #fePage .fe-textarea { min-height: 86px; resize: vertical; }
        #fePage .fe-help { display: block; margin-top: 5px; color: #64748b; font-size: .72rem; }
        #fePage .fe-management-actions {
            display: flex;
            justify-content: flex-end;
            gap: 8px;
            margin-top: 16px;
            padding-top: 14px;
            border-top: 1px solid #e2e8f0;
        }
        #fePage .fe-btn--danger { border-color: #dc2626; background: #fff; color: #b91c1c; }
        #fePage .fe-btn--success { border-color: #15803d; background: #16a34a; }

        #fePage .fe-grid .pagination td {
            padding: 12px;
            text-align: center;
        }

        #fePage .fe-grid .pagination a,
        #fePage .fe-grid .pagination span {
            display: inline-flex;
            min-width: 30px;
            min-height: 30px;
            margin: 0 2px;
            align-items: center;
            justify-content: center;
            border: 1px solid #bae6fd;
            border-radius: 6px;
            color: #0369a1;
            text-decoration: none;
        }

        #fePage .fe-grid .pagination span { background: #0284c7; color: #fff; }

        @media (max-width: 800px) {
            #fePage { padding: 0 8px; }
            #fePage .fe-metrics { grid-template-columns: 1fr; }
            #fePage .fe-header { padding: 15px; }
            #fePage .fe-filters { grid-template-columns: 1fr; }
            #fePage .fe-management-grid { grid-template-columns: 1fr; }
            #fePage .fe-field--wide { grid-column: auto; }
            #fePage .fe-actions { justify-content: stretch; }
            #fePage .fe-btn { flex: 1; }
        }

        @media (min-width: 801px) and (max-width: 1280px) {
            #fePage .fe-filters { grid-template-columns: repeat(2, minmax(0, 1fr)); }
        }
    </style>
</asp:Content>

<asp:Content ID="ContentMain" ContentPlaceHolderID="MainContent" runat="server">
    <main id="fePage">
        <header class="fe-header">
            <div>
                <div class="fe-kicker">Servicio al Cliente</div>
                <h1><asp:Label ID="lblTituloPagina" runat="server" Text="Facturación electrónica"></asp:Label></h1>
                <p class="fe-subtitle">Bandeja exclusiva para ventas de facturación y firma electrónica.</p>
            </div>
            <div class="fe-system"><span class="fe-system-dot"></span>Facturación y Firma electrónica</div>
        </header>

        <section class="fe-panel fe-filters" aria-label="Filtros de búsqueda">
            <div class="fe-field">
                <label for="<%= txtBuscar.ClientID %>">Cliente, identificación o proceso</label>
                <asp:TextBox ID="txtBuscar" runat="server" CssClass="fe-input" placeholder="Buscar venta..."></asp:TextBox>
            </div>
            <div class="fe-field">
                <label for="<%= ddlServicio.ClientID %>">Servicio</label>
                <asp:DropDownList ID="ddlServicio" runat="server" CssClass="fe-select">
                    <asp:ListItem Value="">Todos</asp:ListItem>
                    <asp:ListItem Value="FACTURACION ELECTRONICA">Facturación electrónica</asp:ListItem>
                    <asp:ListItem Value="FIRMA ELECTRONICA">Firma electrónica</asp:ListItem>
                </asp:DropDownList>
            </div>
            <div class="fe-field">
                <label for="<%= ddlEstado.ClientID %>">Estado</label>
                <asp:DropDownList ID="ddlEstado" runat="server" CssClass="fe-select">
                    <asp:ListItem Value="10" Selected="True">Activas</asp:ListItem>
                    <asp:ListItem Value="1">Finalizadas</asp:ListItem>
                    <asp:ListItem Value="7">Devueltas a Comercial</asp:ListItem>
                    <asp:ListItem Value="">Todas</asp:ListItem>
                </asp:DropDownList>
            </div>
            <div class="fe-field">
                <label for="<%= txtFechaDesde.ClientID %>">Desde</label>
                <asp:TextBox ID="txtFechaDesde" runat="server" TextMode="Date" CssClass="fe-input"></asp:TextBox>
            </div>
            <div class="fe-field">
                <label for="<%= txtFechaHasta.ClientID %>">Hasta</label>
                <asp:TextBox ID="txtFechaHasta" runat="server" TextMode="Date" CssClass="fe-input"></asp:TextBox>
            </div>
            <div class="fe-actions">
                <asp:Button ID="btnLimpiar" runat="server" Text="Limpiar" CssClass="fe-btn fe-btn--secondary" OnClick="btnLimpiar_Click" />
                <asp:Button ID="btnConsultar" runat="server" Text="Consultar" CssClass="fe-btn" OnClick="btnConsultar_Click" />
            </div>
        </section>

        <section class="fe-metrics" aria-label="Resumen de ventas">
            <article class="fe-metric">
                <span class="fe-metric-label">Pendientes</span>
                <asp:Label ID="lblPendientes" runat="server" Text="0" CssClass="fe-metric-value"></asp:Label>
            </article>
            <article class="fe-metric">
                <span class="fe-metric-label">En gestión</span>
                <asp:Label ID="lblEnGestion" runat="server" Text="0" CssClass="fe-metric-value"></asp:Label>
            </article>
            <article class="fe-metric">
                <span class="fe-metric-label">Finalizadas</span>
                <asp:Label ID="lblFinalizadas" runat="server" Text="0" CssClass="fe-metric-value"></asp:Label>
            </article>
        </section>

        <asp:Panel ID="pnlMensaje" runat="server" Visible="False">
            <asp:Label ID="lblMensaje" runat="server"></asp:Label>
        </asp:Panel>

        <asp:Panel ID="pnlGestion" runat="server" CssClass="fe-panel fe-management" Visible="False">
            <div class="fe-panel-heading">
                <div class="fe-heading-group">
                    <asp:Label ID="lblGestionTitulo" runat="server" Text="Gestionar Orden" CssClass="fe-panel-title"></asp:Label>
                    <asp:HyperLink ID="lnkAccesoProveedor" runat="server" CssClass="fe-provider-link" Target="_blank" rel="noopener noreferrer" Visible="False"></asp:HyperLink>
                </div>
            </div>
            <div class="fe-management-body">
                <asp:HiddenField ID="hfVentaId" runat="server" />
                <asp:Label ID="lblGestionContexto" runat="server" CssClass="fe-management-context"></asp:Label>

                <asp:Panel ID="pnlCredencialesProveedor" runat="server" CssClass="fe-credentials-card" Visible="False">
                    <div class="fe-credentials-header">
                        <asp:Label ID="lblCredTitulo" runat="server" CssClass="fe-credentials-title" Text="ACCESO AL SERVICIO"></asp:Label>
                    </div>
                    <div class="fe-credentials-grid">
                        <div class="fe-credential-col">
                            <span class="fe-credential-label">Usuario</span>
                            <asp:Label ID="lblCredUsuario" runat="server" CssClass="fe-credential-value"></asp:Label>
                        </div>
                        <div class="fe-credential-col">
                            <span class="fe-credential-label">Contraseña</span>
                            <div class="fe-credential-val-row">
                                <asp:Label ID="lblCredPassDisplay" runat="server" CssClass="fe-credential-value" data-masked="1" Text="••••••••"></asp:Label>
                                <button type="button" id="btnToggleCredPass" runat="server" class="fe-btn-toggle-pass" onclick="toggleCredPassword(this);">Ver</button>
                            </div>
                        </div>
                        <div class="fe-credential-col">
                            <span class="fe-credential-label">Link</span>
                            <asp:HyperLink ID="lnkCredUrl" runat="server" CssClass="fe-credential-link" Target="_blank" rel="noopener noreferrer" Visible="False"></asp:HyperLink>
                            <asp:Label ID="lblCredUrlNoRegistrado" runat="server" CssClass="fe-credentials-empty" Text="Link de acceso no registrado." Visible="False"></asp:Label>
                        </div>
                    </div>
                </asp:Panel>

                <asp:Panel ID="pnlCredencialesVacio" runat="server" CssClass="fe-credentials-card" Visible="False">
                    <div class="fe-credentials-header">
                        <asp:Label ID="lblCredVacioTitulo" runat="server" CssClass="fe-credentials-title" Text="ACCESO AL SERVICIO"></asp:Label>
                    </div>
                    <div class="fe-credentials-empty">
                        No existen credenciales registradas para este servicio.
                    </div>
                </asp:Panel>

                <div class="fe-management-grid">
                    <div class="fe-field">
                        <label for="<%= txtReferenciaEfact.ClientID %>">Referencia u orden de E-fact *</label>
                        <asp:TextBox ID="txtReferenciaEfact" runat="server" CssClass="fe-input" MaxLength="100"></asp:TextBox>
                    </div>
                    <div class="fe-field">
                        <label for="<%= txtFechaFinalizacion.ClientID %>">Fecha de finalización *</label>
                        <asp:TextBox ID="txtFechaFinalizacion" runat="server" TextMode="Date" CssClass="fe-input"></asp:TextBox>
                    </div>
                    <div class="fe-field">
                        <label for="<%= txtFechaVencimiento.ClientID %>">Fecha de vencimiento</label>
                        <asp:TextBox ID="txtFechaVencimiento" runat="server" TextMode="Date" CssClass="fe-input"></asp:TextBox>
                        <span class="fe-help">Úsela principalmente para firmas electrónicas.</span>
                    </div>
                    <div class="fe-field fe-field--wide">
                        <label for="<%= txtResultado.ClientID %>">Resultado del trabajo realizado *</label>
                        <asp:TextBox ID="txtResultado" runat="server" TextMode="MultiLine" CssClass="fe-input fe-textarea" MaxLength="1000"></asp:TextBox>
                    </div>
                    <div class="fe-field">
                        <label for="<%= fuEvidencia.ClientID %>">Evidencia de finalización *</label>
                        <asp:FileUpload ID="fuEvidencia" runat="server" CssClass="fe-input" accept=".pdf,.jpg,.jpeg,.png,application/pdf,image/jpeg,image/png" />
                        <span class="fe-help">PDF, JPG o PNG. Máximo 8 MB.</span>
                        <asp:Label ID="lblEvidenciaActual" runat="server" CssClass="fe-help"></asp:Label>
                        <asp:LinkButton ID="btnDescargarEvidencia" runat="server" Text="Descargar evidencia" CssClass="fe-row-action" Visible="False" OnClick="btnDescargarEvidencia_Click" CausesValidation="False"></asp:LinkButton>
                    </div>
                    <div class="fe-field fe-field--wide">
                        <label for="<%= txtObservacionGestion.ClientID %>">Observaciones / motivo de devolución</label>
                        <asp:TextBox ID="txtObservacionGestion" runat="server" TextMode="MultiLine" CssClass="fe-input fe-textarea" MaxLength="1000"></asp:TextBox>
                    </div>
                </div>
                <div class="fe-management-actions">
                    <asp:Button ID="btnCancelarGestion" runat="server" Text="Cerrar" CssClass="fe-btn fe-btn--secondary" CausesValidation="False" OnClick="btnCancelarGestion_Click" />
                    <asp:Button ID="btnDevolverComercial" runat="server" Text="Devolver a Comercial" CssClass="fe-btn fe-btn--danger" CausesValidation="False" OnClick="btnDevolverComercial_Click" OnClientClick="return confirm('¿Desea devolver esta orden a Comercial?');" />
                    <asp:Button ID="btnFinalizarGestion" runat="server" Text="Finalizar con evidencia" CssClass="fe-btn fe-btn--success" CausesValidation="False" OnClick="btnFinalizarGestion_Click" OnClientClick="return confirm('¿Confirma que el trabajo fue completado en E-fact?');" />
                </div>
            </div>
        </asp:Panel>

        <section class="fe-panel" aria-labelledby="feBandejaTitulo">
            <div class="fe-panel-heading">
                <div id="feBandejaTitulo" class="fe-panel-title">Bandeja de facturación y firma electrónica</div>
                <asp:Label ID="lblResultados" runat="server" Text="0 ventas" CssClass="fe-count"></asp:Label>
            </div>
            <div class="fe-table-wrap">
                <asp:GridView ID="gvVentas" runat="server" AutoGenerateColumns="False" CssClass="fe-grid"
                    GridLines="None" AllowPaging="True" PageSize="25" DataKeyNames="sec"
                    OnPageIndexChanging="gvVentas_PageIndexChanging" OnRowCommand="gvVentas_RowCommand">
                    <Columns>
                        <asp:BoundField DataField="Proceso" HeaderText="N.º proceso" ItemStyle-CssClass="fe-process" />
                        <asp:BoundField DataField="Cliente" HeaderText="Cliente" ItemStyle-CssClass="fe-client" />
                        <asp:BoundField DataField="Identificacion" HeaderText="Identificación" />
                        <asp:BoundField DataField="Servicio" HeaderText="Servicio" />
                        <asp:BoundField DataField="Detalle" HeaderText="Detalle / Plan" ItemStyle-CssClass="fe-detail" />
                        <asp:BoundField DataField="FechaIngreso" HeaderText="Ingreso" DataFormatString="{0:dd/MM/yyyy}" />
                        <asp:BoundField DataField="FechaEntrega" HeaderText="Entrega" DataFormatString="{0:dd/MM/yyyy}" />
                        <asp:BoundField DataField="Responsable" HeaderText="Responsable" />
                        <asp:TemplateField HeaderText="Estado">
                            <ItemTemplate><span class='<%# ObtenerClaseEstado(Eval("EstadoProceso")) %>'><%# Eval("EstadoFlujo") %></span></ItemTemplate>
                        </asp:TemplateField>
                        <asp:BoundField DataField="Total" HeaderText="Total" DataFormatString="{0:C2}" ItemStyle-CssClass="fe-money" />
                        <asp:TemplateField HeaderText="Acciones">
                            <ItemTemplate>
                                <asp:LinkButton ID="btnAccion" runat="server" CssClass="fe-row-action"
                                    CommandName='<%# ObtenerComandoAccion(Eval("EstadoProceso"), Eval("AsignacionUsuario"), Eval("TieneGestion")) %>'
                                    CommandArgument='<%# Eval("sec") %>'
                                    Text='<%# ObtenerTextoAccion(Eval("EstadoProceso"), Eval("AsignacionUsuario"), Eval("TieneGestion")) %>'
                                    Visible='<%# PuedeMostrarAccion(Eval("EstadoProceso"), Eval("AsignacionUsuario"), Eval("TieneGestion")) %>' CausesValidation="False"></asp:LinkButton>
                            </ItemTemplate>
                        </asp:TemplateField>
                    </Columns>
                    <PagerStyle CssClass="pagination" />
                </asp:GridView>
            </div>
            <asp:Panel ID="pnlVacio" runat="server" CssClass="fe-empty" Visible="False">
                <div class="fe-empty-icon">FE</div>
                <strong>No hay ventas que coincidan con los filtros.</strong>
                <span>Las nuevas ventas de facturación o firma electrónica aparecerán automáticamente.</span>
            </asp:Panel>
        </section>
    </main>

    <script type="text/javascript">
        function toggleCredPassword(btn) {
            if (!btn) return;
            var wrap = btn.closest('.fe-credential-val-row');
            if (!wrap) return;
            var span = wrap.querySelector('.fe-credential-value');
            if (!span) return;
            var pass = span.getAttribute('data-pass') || '';
            var isMasked = span.getAttribute('data-masked') === '1';
            if (isMasked) {
                span.textContent = pass;
                span.setAttribute('data-masked', '0');
                btn.textContent = 'Ocultar';
            } else {
                span.textContent = '••••••••';
                span.setAttribute('data-masked', '1');
                btn.textContent = 'Ver';
            }
        }
    </script>
</asp:Content>
