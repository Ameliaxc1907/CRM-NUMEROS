<%@ Page Title="Servicios con Saldo a Favor" Language="C#" MasterPageFile="~/Site1.Master" AutoEventWireup="true" CodeBehind="ServiciosSaldoFavor.aspx.cs" Inherits="AspxMvc.GestionTributaria.ServiciosSaldoFavor" %>

<asp:Content ID="Content1" ContentPlaceHolderID="head" runat="server">
    <style>
        #saldoFavorPage {
            width: 100%;
            max-width: 1560px;
            margin: 12px auto 40px;
            padding: 0 16px;
            box-sizing: border-box;
            font-family: 'Segoe UI', -apple-system, BlinkMacSystemFont, Roboto, sans-serif;
            color: #0f172a;
        }

        .sf-header {
            display: flex;
            align-items: center;
            justify-content: space-between;
            padding: 14px 20px;
            background: #fff;
            border: 1px solid #cce4f5;
            border-radius: 8px;
            margin-bottom: 16px;
            box-shadow: 0 2px 6px rgba(2, 132, 199, 0.05);
        }

        .sf-header-title {
            display: flex;
            align-items: center;
            gap: 12px;
        }

        .sf-header-icon {
            display: flex;
            align-items: center;
            justify-content: center;
            width: 40px;
            height: 40px;
            border-radius: 8px;
            background: #e0f2fe;
            color: #0284c7;
        }

        .sf-header-title h1 {
            font-size: 1.25rem;
            font-weight: 700;
            margin: 0;
            color: #0284c7;
            letter-spacing: -0.01em;
        }

        .sf-header-title p {
            font-size: 0.82rem;
            color: #64748b;
            margin: 2px 0 0 0;
        }

        .sf-header-actions {
            display: flex;
            align-items: center;
            gap: 10px;
        }

        .sf-btn {
            display: inline-flex;
            align-items: center;
            gap: 6px;
            padding: 7px 14px;
            font-size: 0.82rem;
            font-weight: 600;
            border-radius: 6px;
            border: 1px solid transparent;
            cursor: pointer;
            text-decoration: none;
            transition: all 0.15s ease;
        }

        .sf-btn--secondary {
            background: #f1f5f9;
            color: #334155;
            border-color: #cbd5e1;
        }
        .sf-btn--secondary:hover {
            background: #e2e8f0;
            color: #0f172a;
        }

        .sf-btn--primary {
            background: #0284c7;
            color: #fff;
        }
        .sf-btn--primary:hover {
            background: #0369a1;
            color: #fff;
        }

        .sf-btn--success {
            background: #16a34a;
            color: #fff;
        }
        .sf-btn--success:hover {
            background: #15803d;
            color: #fff;
        }

        .sf-btn--danger {
            background: #ef4444;
            color: #fff;
        }
        .sf-btn--danger:hover {
            background: #dc2626;
            color: #fff;
        }

        .sf-alert-msg {
            padding: 10px 16px;
            border-radius: 8px;
            margin-bottom: 14px;
            font-size: 0.84rem;
            font-weight: 600;
        }
        .sf-alert-msg--success {
            background: #dcfce7;
            border: 1px solid #86efac;
            color: #166534;
        }
        .sf-alert-msg--error {
            background: #fee2e2;
            border: 1px solid #fca5a5;
            color: #991b1b;
        }

        .sf-filter-bar {
            display: flex;
            align-items: center;
            justify-content: space-between;
            background: #fff;
            padding: 8px 16px;
            border: 1px solid #cce4f5;
            border-radius: 8px;
            margin-bottom: 14px;
        }

        .sf-filter-pills {
            display: flex;
            align-items: center;
            gap: 8px;
        }

        #saldoFavorPage .radPreventDecorate,
        #saldoFavorPage .sf-pill,
        .sf-pill {
            display: inline-flex !important;
            align-items: center !important;
            gap: 7px !important;
            padding: 6px 14px !important;
            font-size: 0.82rem !important;
            font-weight: 600 !important;
            border-radius: 20px !important;
            border: 1px solid #cbd5e1 !important;
            background: #fff !important;
            color: #475569 !important;
            cursor: pointer !important;
            text-decoration: none !important;
            white-space: nowrap !important;
            line-height: 1.4 !important;
            box-shadow: 0 1px 2px rgba(0, 0, 0, 0.03) !important;
            appearance: none !important;
            -webkit-appearance: none !important;
            background-image: none !important;
            text-indent: 0 !important;
            height: auto !important;
            min-height: 32px !important;
        }

        #saldoFavorPage .sf-pill svg {
            flex-shrink: 0 !important;
            display: inline-block !important;
        }

        #saldoFavorPage .sf-pill:hover:not(.active),
        .sf-pill:hover:not(.active) {
            background: #f1f5f9 !important;
            border-color: #94a3b8 !important;
            color: #1e293b !important;
        }

        #saldoFavorPage .sf-pill.active,
        .sf-pill.active {
            background: #0284c7 !important;
            border-color: #0284c7 !important;
            color: #fff !important;
            box-shadow: 0 2px 6px rgba(2, 132, 199, 0.25) !important;
        }

        .sf-pill-count {
            display: inline-block !important;
            padding: 1px 7px !important;
            font-size: 0.74rem !important;
            font-weight: 700 !important;
            border-radius: 10px !important;
            background: #e2e8f0 !important;
            color: #334155 !important;
            line-height: 1.2 !important;
        }

        #saldoFavorPage .sf-pill.active .sf-pill-count,
        .sf-pill.active .sf-pill-count {
            background: rgba(255, 255, 255, 0.28) !important;
            color: #fff !important;
        }

        .sf-client-phone {
            font-size: 0.77rem;
            color: #475569;
            display: flex;
            align-items: center;
            gap: 4px;
            margin-top: 3px;
        }

        /* TABLA DE CASOS */
        .sf-card-table {
            background: #fff;
            border: 1px solid #cce4f5;
            border-radius: 8px;
            box-shadow: 0 2px 8px rgba(2, 132, 199, 0.04);
            overflow: hidden;
        }

        .sf-table {
            width: 100%;
            border-collapse: collapse;
            font-size: 0.84rem;
        }

        .sf-table th {
            background: #f8fafc;
            color: #475569;
            font-weight: 600;
            text-transform: uppercase;
            font-size: 0.74rem;
            letter-spacing: 0.03em;
            padding: 12px 14px;
            border-bottom: 1px solid #e2e8f0;
            text-align: left;
        }

        .sf-table td {
            padding: 14px;
            border-bottom: 1px solid #f1f5f9;
            vertical-align: middle;
        }

        .sf-table tr:hover td {
            background: #f8fafc;
        }

        .sf-client-box {
            display: flex;
            flex-direction: column;
            gap: 2px;
        }
        .sf-client-name {
            font-weight: 600;
            color: #0f172a;
        }
        .sf-client-id {
            font-size: 0.76rem;
            color: #64748b;
            display: flex;
            align-items: center;
            gap: 6px;
        }

        .sf-badge {
            display: inline-flex;
            align-items: center;
            padding: 3px 8px;
            font-size: 0.72rem;
            font-weight: 600;
            border-radius: 12px;
            line-height: 1;
        }
        .sf-badge--natural { background: #e0f2fe; color: #0284c7; }
        .sf-badge--sociedad { background: #fae8ff; color: #a21caf; }
        .sf-badge--pending { background: #fef3c7; color: #92400e; }
        .sf-badge--accepted { background: #dcfce7; color: #166534; }
        .sf-badge--rejected { background: #fee2e2; color: #991b1b; }
        .sf-badge--done { background: #e2e8f0; color: #334155; }

        .sf-amount {
            font-size: 1.05rem;
            font-weight: 700;
            color: #16a34a;
            white-space: nowrap;
        }

        .sf-actions {
            display: flex;
            align-items: center;
            gap: 6px;
            flex-wrap: wrap;
        }

        .sf-empty {
            padding: 48px 16px;
            text-align: center;
            color: #64748b;
        }
        .sf-empty-icon {
            margin-bottom: 12px;
            color: #94a3b8;
        }
        .sf-empty h3 {
            font-size: 1.05rem;
            font-weight: 600;
            color: #334155;
            margin: 0 0 4px 0;
        }
        .sf-empty p {
            font-size: 0.82rem;
            margin: 0;
        }

        /* MODAL POPUP PARA VENTA DEVOLUCIONES */
        .sc-modal-overlay {
            position: fixed;
            top: 0;
            left: 0;
            right: 0;
            bottom: 0;
            background: rgba(15, 23, 42, 0.65);
            display: flex;
            align-items: center;
            justify-content: center;
            z-index: 100000;
            backdrop-filter: blur(2px);
        }

        .sc-modal-window {
            background: #fff;
            width: 95%;
            max-width: 1380px;
            height: 90vh;
            border-radius: 10px;
            box-shadow: 0 20px 40px rgba(0, 0, 0, 0.25);
            display: flex;
            flex-direction: column;
            overflow: hidden;
            animation: scModalFadeIn 0.2s ease-out;
        }

        @keyframes scModalFadeIn {
            from { opacity: 0; transform: scale(0.97); }
            to { opacity: 1; transform: scale(1); }
        }

        .sc-modal-header {
            display: flex;
            align-items: center;
            justify-content: space-between;
            padding: 12px 20px;
            background: #0284c7;
            color: #fff;
            border-bottom: 1px solid #0369a1;
        }

        .sc-modal-header h3 {
            margin: 0;
            font-size: 1.05rem;
            font-weight: 600;
            display: flex;
            align-items: center;
            gap: 8px;
        }

        .sc-modal-close-btn {
            background: transparent;
            border: none;
            color: #fff;
            font-size: 1.5rem;
            line-height: 1;
            cursor: pointer;
            padding: 2px 6px;
            border-radius: 4px;
        }
        .sc-modal-close-btn:hover {
            background: rgba(255, 255, 255, 0.2);
        }

        .sc-modal-body {
            flex: 1 1 auto;
            background: #f8fafc;
            position: relative;
            overflow: hidden;
        }

        .sc-modal-iframe {
            width: 100%;
            height: 100%;
            border: none;
            display: block;
        }
    </style>

    <script type="text/javascript">
        function abrirModalVenta(idCli, origenId, anio, saldoFavor) {
            var url = '<%= ResolveUrl("~/GestionTributaria/GTVENTAS.aspx") %>?modo=DEVOLUCIONES&idCli=' + idCli +
                '&origenDeclaracionId=' + origenId +
                '&anio=' + encodeURIComponent(anio) +
                '&saldoFavor=' + encodeURIComponent(saldoFavor) +
                '&popup=1&embedded=1';

            var iframe = document.getElementById('iframeVentaDevolucion');
            if (iframe) {
                iframe.src = url;
            }
            var modal = document.getElementById('modalVenta');
            if (modal) {
                modal.style.display = 'flex';
            }
        }

        function cerrarModalVenta() {
            var modal = document.getElementById('modalVenta');
            if (modal) {
                modal.style.display = 'none';
            }
            var iframe = document.getElementById('iframeVentaDevolucion');
            if (iframe) {
                iframe.src = 'about:blank';
            }
        }

        // Callback disparado desde el iframe de GTVENTAS al completar la venta
        window.onVentaDevolucionGenerada = function (nuevaVentaId) {
            cerrarModalVenta();
            alert('Venta de Reclamo #' + nuevaVentaId + ' generada y vinculada exitosamente.');
            window.location.reload();
        };
    </script>
</asp:Content>

<asp:Content ID="Content2" ContentPlaceHolderID="MainContent" runat="server">
    <div id="saldoFavorPage">
        <!-- HEADER CORPORATIVO -->
        <header class="sf-header">
            <div class="sf-header-title">
                <div class="sf-header-icon">
                    <svg width="22" height="22" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2.2" stroke-linecap="round" stroke-linejoin="round">
                        <circle cx="12" cy="12" r="10"></circle>
                        <path d="M16 8h-6a2 2 0 1 0 0 4h4a2 2 0 1 1 0 4H8"></path>
                        <path d="M12 18V6"></path>
                    </svg>
                </div>
                <div>
                    <h1>Servicios con Saldo a Favor</h1>
                    <p>Clientes con Declaraci&oacute;n de Renta finalizada y saldo a favor pendiente de gesti&oacute;n comercial</p>
                </div>
            </div>
            <div class="sf-header-actions">
                <a href="<%= ResolveUrl("~/GestionTributaria/InicioServicioCliente.aspx") %>" class="sf-btn sf-btn--secondary">
                    &larr; Volver al Dashboard
                </a>
                
            </div>
        </header>

        <!-- AVISO DE RESULTADO / MENSAJES -->
        <asp:Panel ID="pnlMensaje" runat="server" Visible="false" CssClass="sf-alert-msg sf-alert-msg--success" role="alert">
            <asp:Label ID="lblMensaje" runat="server"></asp:Label>
        </asp:Panel>

        <!-- BARRA DE FILTRO POR ESTADO -->
        <div class="sf-filter-bar">
            <div class="sf-filter-pills">
                <asp:LinkButton ID="btnFiltroPendientes" runat="server" CssClass="radPreventDecorate sf-pill active" OnClick="btnFiltroPendientes_Click">
                    <svg width="15" height="15" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round">
                        <polyline points="22 12 16 12 14 15 10 15 8 12 2 12"></polyline>
                        <path d="M5.45 5.11L2 12v6a2 2 0 0 0 2 2h16a2 2 0 0 0 2-2v-6l-3.45-6.89A2 2 0 0 0 16.76 4H7.24a2 2 0 0 0-1.79 1.11z"></path>
                    </svg>
                    <span>Pendientes de gesti&oacute;n</span>
                    <span class="sf-pill-count"><asp:Literal ID="litCountPendientes" runat="server" Text="0"></asp:Literal></span>
                </asp:LinkButton>
                <asp:LinkButton ID="btnFiltroTodos" runat="server" CssClass="radPreventDecorate sf-pill" OnClick="btnFiltroTodos_Click">
                    <svg width="15" height="15" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round">
                        <circle cx="12" cy="12" r="10"></circle>
                        <polyline points="12 6 12 12 16 14"></polyline>
                    </svg>
                    <span>Historial completo</span>
                    <span class="sf-pill-count"><asp:Literal ID="litCountTodos" runat="server" Text="0"></asp:Literal></span>
                </asp:LinkButton>
            </div>
            <div style="font-size:0.80rem; color:#64748b;">
                <asp:Label ID="lblInfoFiltro" runat="server"></asp:Label>
            </div>
        </div>

        <!-- LISTADO DE CASOS -->
        <div class="sf-card-table">
            <asp:Repeater ID="rptCasos" runat="server" OnItemCommand="rptCasos_ItemCommand">
                <HeaderTemplate>
                    <table class="sf-table">
                        <thead>
                            <tr>
                                <th>Cliente / Identificaci&oacute;n</th>
                                <th>Tipo</th>
                                <th>Servicio Origen</th>
                                <th>Saldo a Favor</th>
                                <th>Estado Decisi&oacute;n</th>
                                <th>Opciones de Gesti&oacute;n</th>
                            </tr>
                        </thead>
                        <tbody>
                </HeaderTemplate>
                <ItemTemplate>
                    <tr>
                        <td>
                            <div class="sf-client-box">
                                <span class="sf-client-name"><%# Server.HtmlEncode(Convert.ToString(Eval("NombreCliente"))) %></span>
                                <div class="sf-client-id">
                                    <span>Identificaci&oacute;n: <strong><%# Server.HtmlEncode(Convert.ToString(Eval("NumeroIdentificacion"))) %></strong></span>
                                    <span>&middot; Cliente #<%# Eval("ClienteId") %></span>
                                </div>
                                <div class="sf-client-phone">
                                    <svg width="13" height="13" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2.2" stroke-linecap="round" stroke-linejoin="round" style="color:#0284c7; flex-shrink:0;">
                                        <path d="M22 16.92v3a2 2 0 0 1-2.18 2 19.79 19.79 0 0 1-8.63-3.07 19.5 19.5 0 0 1-6-6 19.79 19.79 0 0 1-3.07-8.67A2 2 0 0 1 4.11 2h3a2 2 0 0 1 2 1.72 12.84 12.84 0 0 0 .7 2.81 2 2 0 0 1-.45 2.11L8.09 9.91a16 16 0 0 0 6 6l1.27-1.27a2 2 0 0 1 2.11-.45 12.84 12.84 0 0 0 2.81.7A2 2 0 0 1 22 16.92z"></path>
                                    </svg>
                                    <%# GetCelularHtml(Eval("Celular")) %>
                                </div>
                            </div>
                        </td>
                        <td>
                            <span class='<%# (bool)Eval("EsSociedad") ? "sf-badge sf-badge--sociedad" : "sf-badge sf-badge--natural" %>'>
                                <%# (bool)Eval("EsSociedad") ? "Sociedad / Empresa" : "Persona Natural" %>
                            </span>
                        </td>
                        <td>
                            <div style="font-weight:600; color:#334155;"><%# Server.HtmlEncode(Convert.ToString(Eval("NombreServicio"))) %></div>
                            <div style="font-size:0.76rem; color:#64748b;">Ejercicio: <%# Server.HtmlEncode(Convert.ToString(Eval("AnioFiscal"))) %></div>
                        </td>
                        <td>
                            <span class="sf-amount">$ <%# Convert.ToDecimal(Eval("SaldoFavor")).ToString("N2") %></span>
                        </td>
                        <td>
                            <span class='<%# GetBadgeCssClass(Convert.ToString(Eval("Estado"))) %>'>
                                <%# GetEstadoNombre(Convert.ToString(Eval("Estado"))) %>
                            </span>
                        </td>
                        <td>
                            <div class="sf-actions">
                                <!-- CASO EN ESTADO PENDIENTE -->
                                <asp:Panel ID="pnlAccionesPendiente" runat="server" Visible='<%# Convert.ToString(Eval("Estado")) == "PENDIENTE" %>'>
                                    <asp:Button ID="btnAceptar" runat="server" Text="Cliente acept&oacute;" CssClass="sf-btn sf-btn--success"
                                        CommandName="Aceptar" CommandArgument='<%# Eval("TareaId") %>' />
                                    <asp:Button ID="btnRechazar" runat="server" Text="Cliente no acept&oacute;" CssClass="sf-btn sf-btn--danger"
                                        CommandName="Rechazar" CommandArgument='<%# Eval("TareaId") %>'
                                        OnClientClick="return confirm('¿Registrar que el cliente NO desea realizar el reclamo de renta? El caso saldrá de pendientes.');" />
                                </asp:Panel>

                                <!-- CASO EN ESTADO ACEPTADO (HABILITAR GENERAR VENTA) -->
                                <asp:Panel ID="pnlAccionesAceptado" runat="server" Visible='<%# (bool)Eval("PuedeGenerarVenta") %>'>
                                    <button type="button" class="sf-btn sf-btn--primary"
                                        onclick='abrirModalVenta(<%# Eval("ClienteId") %>, <%# Eval("VentaDeclaracionId") %>, "<%# Eval("AnioFiscal") %>", <%# Convert.ToDecimal(Eval("SaldoFavor")).ToString(System.Globalization.CultureInfo.InvariantCulture) %>);'>
                                        Generar venta &rarr;
                                    </button>
                                </asp:Panel>

                                <!-- CASO VENTA YA GENERADA -->
                                <asp:Panel ID="pnlVentaGenerada" runat="server" Visible='<%# Convert.ToString(Eval("Estado")) == "VENTA_GENERADA" %>'>
                                    <span style="font-size:0.78rem; color:#16a34a; font-weight:600;">
                                        ✓ Venta de Reclamo generada
                                    </span>
                                </asp:Panel>

                                <!-- CASO RECHAZADO -->
                                <asp:Panel ID="pnlRechazado" runat="server" Visible='<%# Convert.ToString(Eval("Estado")) == "RECHAZADO" %>'>
                                    <span style="font-size:0.78rem; color:#991b1b; font-weight:600;">
                                        ✗ Rechazado por cliente
                                    </span>
                                </asp:Panel>
                            </div>
                        </td>
                    </tr>
                </ItemTemplate>
                <FooterTemplate>
                        </tbody>
                    </table>
                </FooterTemplate>
            </asp:Repeater>

            <asp:Panel ID="pnlSinCasos" runat="server" Visible="false" CssClass="sf-empty">
                <div class="sf-empty-icon">
                    <svg width="44" height="44" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.8" stroke-linecap="round" stroke-linejoin="round">
                        <circle cx="12" cy="12" r="10"></circle>
                        <path d="m9 12 2 2 4-4"></path>
                    </svg>
                </div>
                <h3>No hay casos de saldo a favor pendientes de gesti&oacute;n</h3>
                <p>Todas las declaraciones de renta con saldo a favor se encuentran gestionadas.</p>
            </asp:Panel>
        </div>
    </div>

    <!-- MODAL POPUP PARA VENTA DEVOLUCIONES -->
    <div id="modalVenta" class="sc-modal-overlay" style="display:none;" onclick="if(event.target===this) cerrarModalVenta();">
        <div class="sc-modal-window" role="dialog" aria-modal="true" aria-labelledby="modalTitulo">
            <div class="sc-modal-header">
                <h3 id="modalTitulo">
                    <svg width="18" height="18" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round">
                        <rect x="2" y="3" width="20" height="14" rx="2" ry="2"></rect>
                        <line x1="8" y1="21" x2="16" y2="21"></line>
                        <line x1="12" y1="17" x2="12" y2="21"></line>
                    </svg>
                    Generar Venta de Reclamo de Renta &middot; Servicio al Cliente
                </h3>
                <button type="button" class="sc-modal-close-btn" onclick="cerrarModalVenta();" title="Cerrar ventana">&times;</button>
            </div>
            <div class="sc-modal-body">
                <iframe id="iframeVentaDevolucion" class="sc-modal-iframe" src="about:blank"></iframe>
            </div>
        </div>
    </div>
</asp:Content>
