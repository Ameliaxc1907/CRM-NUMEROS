<%@ Page Title="Repositorio de cotizaciones" Language="C#" MasterPageFile="~/Site1.Master" AutoEventWireup="true" CodeBehind="RepositorioCotizaciones.aspx.cs" Inherits="AspxMvc.GestionTributaria.RepositorioCotizaciones" ResponseEncoding="utf-8" %>
<asp:Content ID="RepositorioHead" ContentPlaceHolderID="head" runat="server">
    <script src="https://cdn.jsdelivr.net/npm/sweetalert2@11"></script>
    <script>
        function confirmarVentaCotizada(enlace) {
            if (enlace.dataset.procesando === '1') return false;
            Swal.fire({
                icon: 'question',
                text: 'Confirme que el cliente aceptó la cotización. Podrá revisar todos los servicios pendientes antes de generar la venta.',
                showCancelButton: true,
                confirmButtonText: 'Revisar cotización',
                cancelButtonText: 'Cancelar'
            }).then(function (resultado) {
                if (!resultado.isConfirmed) return;
                enlace.dataset.procesando = '1';
                enlace.style.pointerEvents = 'none';
                enlace.classList.add('disabled');
                enlace.textContent = 'Abriendo...';
                enlace.onclick = null;
                enlace.click();
            });
            return false;
        }
    </script>
    <style>
        .swal2-container { z-index: 20000 !important; }
        .quotes-page {
            container-type: inline-size;
            min-width: 0;
            color: var(--crm-text, var(--corp-text));
        }
        .quotes-page .quotes-title { margin: 0; }
        .app-content .quotes-page .quote-button {
            display: inline-flex;
            align-items: center;
            justify-content: center;
            gap: 7px;
            white-space: nowrap;
            background-image: none !important;
            box-shadow: none !important;
        }
        .app-content .quotes-page .quote-button.btn-default {
            border-color: var(--crm-border-strong, var(--corp-border-strong)) !important;
            background-color: var(--crm-surface, var(--corp-surface)) !important;
            color: var(--crm-primary-dark, var(--corp-primary-dark)) !important;
        }
        .app-content .quotes-page .quote-button.btn-primary {
            border-color: var(--ref-primary, var(--corp-primary)) !important;
            background-color: var(--ref-primary, var(--corp-primary)) !important;
            color: #fff !important;
        }
        .app-content .quotes-page .quote-row-actions .btn-primary {
            border-color: var(--crm-border-strong, var(--corp-border-strong)) !important;
            background-color: var(--crm-primary-soft, var(--corp-primary-soft)) !important;
            color: var(--crm-primary-dark, var(--corp-primary-dark)) !important;
        }
        .app-content .quotes-page .quote-button:hover { filter: brightness(.94); }
        .app-content .quotes-page .crm-section-header h2 {
            padding-bottom: 0;
            border-bottom: 0;
        }

        .quotes-page .quotes-summary {
            display: grid;
            grid-template-columns: repeat(3, minmax(0, 1fr));
            gap: 12px;
            margin: 0 0 16px;
        }
        .quotes-page .quotes-stat {
            display: flex;
            flex-direction: column;
            justify-content: space-between;
            gap: 3px;
            margin: 0;
            padding: 12px 15px;
            border: 1px solid var(--crm-border, var(--corp-border));
            border-radius: var(--crm-radius, 12px);
            background: var(--crm-surface, var(--corp-surface));
        }
        .quotes-page .quotes-stat dt { color: var(--crm-muted, var(--corp-muted)); font-size: 12px; font-weight: 700; }
        .quotes-page .quotes-stat dd {
            margin: 3px 0 0;
            color: var(--crm-primary-dark, var(--corp-primary-dark));
            font-size: 24px;
            font-weight: 800;
            font-variant-numeric: tabular-nums;
            line-height: 1.1;
        }

        .quotes-page .quotes-filters {
            display: grid;
            grid-template-columns: minmax(190px, 1.55fr) minmax(130px, .95fr) minmax(155px, 1.15fr) repeat(2, minmax(132px, .8fr)) auto;
            gap: 12px;
            align-items: end;
        }
        .quotes-page .quote-field { display: grid; gap: 5px; min-width: 0; }
        .quotes-page .quote-field > label { margin: 0; }
        .quotes-page .quote-field > :is(input, select) {
            box-sizing: border-box;
            width: 100%;
            min-width: 0;
            margin: 0 !important;
            padding-inline: 10px;
        }
        .quotes-page .quotes-actions, .quotes-page .quote-row-actions {
            display: flex;
            flex-wrap: wrap;
            align-items: center;
            gap: 6px;
        }
        .quotes-page .quotes-actions .quote-button { min-height: 40px; }

        .quotes-page .quotes-scroll {
            overflow-x: auto;
            scrollbar-gutter: auto;
            border-radius: 0 0 var(--crm-radius, 12px) var(--crm-radius, 12px);
        }
        .quotes-page .quote-table {
            width: 100%;
            min-width: 770px;
            margin: 0;
            border-spacing: 0;
            border-collapse: separate;
            color: var(--crm-text, var(--corp-text));
            font-size: 13px;
        }
        .quotes-page .quote-table :is(th, td) {
            padding: 10px 13px;
            border: 0;
            border-bottom: 1px solid var(--crm-border, var(--corp-border));
            text-align: left;
            vertical-align: middle;
        }
        .quotes-page .quote-table th { white-space: nowrap; }
        .quotes-page .quote-table:not(:has(th)) { min-width: 0; }
        .quotes-page .quote-table tbody tr:last-child td { border-bottom: 0; }
        .quotes-page .quote-table tbody tr:hover > td { background: var(--crm-surface-soft, var(--corp-surface-soft)); }
        .quotes-page .quote-table .quote-code { color: var(--crm-primary-dark, var(--corp-primary-dark)) !important; }
        .quotes-page .quote-table .quote-client { font-weight: 700; }
        .quotes-page .quote-table .quote-money { text-align: right; font-weight: 750; }
        .quotes-page .quote-money, .quotes-page .quote-date {
            white-space: nowrap;
            font-variant-numeric: tabular-nums;
        }
        .quotes-page .quote-row-actions { flex-wrap: nowrap; }
        .quotes-page .quote-row-actions .quote-button { min-height: 32px; padding: 5px 8px !important; font-size: 12px !important; }
        .quotes-page .quote-state {
            display: inline-block;
            padding: 4px 9px;
            border-radius: 999px;
            background: var(--crm-primary-soft, var(--corp-primary-soft));
            color: var(--crm-primary-dark, var(--corp-primary-dark));
            font-size: 11px;
            font-weight: 800;
            white-space: nowrap;
        }
        .quotes-page .quote-state--converted {
            color: var(--crm-success, #1b684d);
            background: var(--crm-success-soft, #e5f5ee);
        }
        .quotes-page .quote-state--rejected {
            color: var(--crm-danger, #9a2e32);
            background: var(--crm-danger-soft, #fcebee);
        }
        .quotes-page .quote-pager td { text-align: right; }
        .quotes-page .quote-pager table { margin-inline-start: auto; }
        .quotes-page .quote-pager table td { padding: 2px 3px !important; border: 0; }
        .quotes-page .quote-pager :is(a, span) {
            display: inline-grid;
            min-width: 30px;
            min-height: 30px;
            place-items: center;
            border-radius: 6px;
        }
        .quotes-page .quote-pager span { background: var(--crm-primary-soft, var(--corp-primary-soft)); font-weight: 800; }
        .quotes-page .quotes-empty { margin: 0; text-align: center !important; }

        .quotes-page .quote-detail summary { cursor: pointer; list-style: none; }
        .quotes-page .quote-detail summary::-webkit-details-marker { display: none; }
        .quotes-page .quote-detail summary .quote-caret { margin-inline-start: auto; }
        .quotes-page .quote-detail[open] summary .quote-caret { transform: rotate(180deg); }
        .quotes-page .quote-detail-grid {
            display: grid;
            grid-template-columns: repeat(auto-fit, minmax(150px, 1fr));
            gap: 12px;
            margin: 0;
        }
        .quotes-page .quote-detail-grid div { min-width: 0; }
        .quotes-page .quote-detail-grid dt { font-size: 12px; }
        .quotes-page .quote-detail-grid dd { margin: 3px 0 0; overflow-wrap: anywhere; }
        .quotes-page .quote-description { grid-column: 1 / -1; }
        .quotes-page .quote-description dd { white-space: pre-wrap; }

        .quotes-page .mc-detail-card {
            border: 1px solid var(--crm-border, var(--corp-border));
            border-radius: var(--crm-radius, 12px);
            background: var(--crm-surface, var(--corp-surface));
            overflow: hidden;
        }
        .quotes-page .mc-detail-topbar {
            display: flex;
            flex-wrap: wrap;
            align-items: center;
            justify-content: space-between;
            gap: 12px;
            padding: 14px 18px;
            border-bottom: 1px solid var(--crm-border, var(--corp-border));
            background: var(--crm-surface-soft, #f7f9fc);
        }
        .quotes-page .mc-detail-heading {
            display: flex;
            flex-wrap: wrap;
            align-items: center;
            gap: 10px;
            min-width: 0;
        }
        .quotes-page .mc-detail-heading h2 {
            margin: 0;
            padding: 0;
            border: 0;
            font-size: 16px;
            font-weight: 800;
            color: var(--crm-primary-dark, #173b5c);
        }
        .quotes-page .mc-detail-actions {
            display: flex;
            flex-wrap: wrap;
            align-items: center;
            gap: 8px;
        }
        .quotes-page .mc-detail-body {
            display: grid;
            gap: 16px;
            padding: 18px;
        }
        .quotes-page .mc-detail-columns {
            display: grid;
            grid-template-columns: repeat(2, minmax(0, 1fr));
            gap: 14px;
        }
        .quotes-page .mc-subcard {
            border: 1px solid var(--crm-border, var(--corp-border));
            border-radius: 10px;
            background: #fff;
            padding: 14px 16px;
        }
        .quotes-page .mc-subcard-title {
            margin: 0 0 10px;
            padding-bottom: 8px;
            border-bottom: 1px solid var(--crm-border, var(--corp-border));
            font-size: 12px;
            font-weight: 800;
            letter-spacing: .04em;
            text-transform: uppercase;
            color: var(--crm-primary-dark, #173b5c);
        }
        .quotes-page .mc-kv-grid {
            display: grid;
            grid-template-columns: repeat(2, minmax(0, 1fr));
            gap: 10px 14px;
            margin: 0;
        }
        .quotes-page .mc-kv-grid dt {
            font-size: 11px;
            font-weight: 700;
            color: var(--crm-muted, var(--corp-muted));
            text-transform: uppercase;
            letter-spacing: .02em;
        }
        .quotes-page .mc-kv-grid dd {
            margin: 2px 0 0;
            font-size: 13px;
            font-weight: 600;
            color: var(--crm-text, var(--corp-text));
            overflow-wrap: anywhere;
        }
        .quotes-page .mc-kv-full { grid-column: 1 / -1; }
        .quotes-page .mc-econ-strip {
            display: grid;
            grid-template-columns: repeat(3, minmax(0, 1fr));
            gap: 12px;
        }
        .quotes-page .mc-econ-box {
            border: 1px solid var(--crm-border, var(--corp-border));
            border-radius: 10px;
            padding: 12px 14px;
            background: var(--crm-surface-soft, #f8fafc);
        }
        .quotes-page .mc-econ-box--highlight {
            border-color: var(--ref-primary, #173b5c);
            background: #eef4fb;
        }
        .quotes-page .mc-econ-label {
            display: block;
            font-size: 11px;
            font-weight: 700;
            text-transform: uppercase;
            color: var(--crm-muted, var(--corp-muted));
        }
        .quotes-page .mc-econ-value {
            display: block;
            margin-top: 4px;
            font-size: 20px;
            font-weight: 800;
            font-variant-numeric: tabular-nums;
            color: var(--crm-primary-dark, #173b5c);
        }
        .quotes-page .mc-ops-table {
            width: 100%;
            border-collapse: collapse;
            font-size: 13px;
        }
        .quotes-page .mc-ops-table th {
            padding: 8px 10px;
            border-bottom: 1px solid var(--crm-border, var(--corp-border));
            background: var(--crm-surface-soft, #f7f9fc);
            font-size: 11px;
            font-weight: 800;
            text-transform: uppercase;
            color: var(--crm-primary-dark, #173b5c);
            text-align: left;
        }
        .quotes-page .mc-ops-table td {
            padding: 8px 10px;
            border-bottom: 1px solid var(--crm-border, var(--corp-border));
            vertical-align: middle;
        }
        .quotes-page .mc-ops-table tbody tr:last-child td { border-bottom: 0; }
        .quotes-page .mc-num { text-align: right !important; font-variant-numeric: tabular-nums; white-space: nowrap; }
        .quotes-page .mc-obs-text {
            margin: 0;
            font-size: 13px;
            line-height: 1.5;
            white-space: pre-wrap;
            color: var(--crm-text, var(--corp-text));
        }
        .quotes-page .mc-empty-note {
            margin: 0;
            font-size: 13px;
            color: var(--crm-muted, var(--corp-muted));
        }
        @container (max-width: 820px) {
            .quotes-page .mc-detail-columns,
            .quotes-page .mc-econ-strip { grid-template-columns: minmax(0, 1fr); }
        }
        @container (max-width: 520px) {
            .quotes-page .mc-kv-grid { grid-template-columns: minmax(0, 1fr); }
        }

        @container (max-width: 1080px) {
            .quotes-page .quotes-filters { grid-template-columns: repeat(3, minmax(0, 1fr)); }
        }
        @container (max-width: 640px) {
            .quotes-page .quotes-filters { grid-template-columns: repeat(2, minmax(0, 1fr)); }
            .quotes-page .quote-search { grid-column: 1 / -1; }
            .quotes-page .quotes-summary { gap: 6px; }
            .quotes-page .quotes-stat { padding: 9px 8px; }
            .quotes-page .quotes-stat dd { font-size: 20px; }
            .quotes-page .crm-page-header { flex-wrap: wrap; }
        }
        @container (max-width: 340px) {
            .quotes-page .quotes-filters { grid-template-columns: minmax(0, 1fr); }
        }
    </style>
</asp:Content>
<asp:Content ID="RepositorioBody" ContentPlaceHolderID="MainContent" runat="server">
    <div class="commercial-workflow crm-reference-layout quotes-page">
        <header class="crm-page-header">
            <h1 class="main-title quotes-title">Repositorio de cotizaciones</h1>
            <asp:HyperLink ID="lnkNuevaCotizacion" runat="server" CssClass="btn btn-primary quote-button" NavigateUrl="~/GestionTributaria/GTVENTAS.aspx?modo=COTIZACION">
                <i class="fas fa-plus" aria-hidden="true"></i> Nueva cotización
            </asp:HyperLink>
        </header>

        <dl class="quotes-summary" aria-label="Resumen de los resultados">
            <div class="quotes-stat"><dt>Generadas</dt><dd><asp:Label ID="lblTotal" runat="server" /></dd></div>
            <div class="quotes-stat"><dt>Disponibles para venta</dt><dd><asp:Label ID="lblBorrador" runat="server" /></dd></div>
            <div class="quotes-stat"><dt>Convertidas</dt><dd><asp:Label ID="lblConvertida" runat="server" /></dd></div>
        </dl>

        <section class="crm-section" aria-labelledby="tituloFiltrosCotizaciones">
            <div class="crm-section-header"><h2 id="tituloFiltrosCotizaciones">Filtros</h2></div>
            <div class="crm-section-body quotes-filters" data-filtros-auto="1">
                <div class="quote-field quote-search">
                    <asp:Label runat="server" AssociatedControlID="txtBuscar" Text="Buscar" />
                    <asp:TextBox ID="txtBuscar" runat="server" CssClass="input-modern" placeholder="N.º, cliente o servicio" />
                </div>
                <div class="quote-field">
                    <asp:Label runat="server" AssociatedControlID="ddlEstado" Text="Estado" />
                    <asp:DropDownList ID="ddlEstado" runat="server" CssClass="input-modern">
                        <asp:ListItem Value="">Todos los estados</asp:ListItem>
                        <asp:ListItem Value="REGISTRADA">Registrada</asp:ListItem>
                        <asp:ListItem Value="CONVERTIDA">Convertida a venta</asp:ListItem>
                    </asp:DropDownList>
                </div>
                <div class="quote-field">
                    <asp:Label runat="server" AssociatedControlID="ddlServicio" Text="Servicio" />
                    <asp:DropDownList ID="ddlServicio" runat="server" CssClass="input-modern" />
                </div>
                <div class="quote-field">
                    <asp:Label runat="server" AssociatedControlID="txtDesde" Text="Desde" />
                    <asp:TextBox ID="txtDesde" runat="server" CssClass="input-modern" TextMode="Date" />
                </div>
                <div class="quote-field">
                    <asp:Label runat="server" AssociatedControlID="txtHasta" Text="Hasta" />
                    <asp:TextBox ID="txtHasta" runat="server" CssClass="input-modern" TextMode="Date" />
                </div>
                <div class="quotes-actions">
                    <asp:LinkButton ID="btnBuscar" runat="server" data-consultar-auto="1" CausesValidation="false" CssClass="btn btn-primary quote-button" OnClick="btnBuscar_Click">Buscar</asp:LinkButton>
                    <asp:LinkButton ID="btnLimpiar" runat="server" CausesValidation="false" CssClass="btn btn-default quote-button" OnClick="btnLimpiar_Click">Limpiar filtros</asp:LinkButton>
                </div>
            </div>
        </section>

        <asp:Panel ID="pnlDetalle" runat="server" CssClass="crm-section" Visible="false">
            <details open class="quote-detail">
                <summary class="crm-section-header">
                    <strong>Detalle de <asp:Label ID="lblDetalleNumero" runat="server" /></strong>
                    <span class="quote-caret" aria-hidden="true">⌄</span>
                </summary>
                <div class="crm-section-body">
                    <dl class="quote-detail-grid">
                        <div><dt>Cliente</dt><dd><asp:Label ID="lblDetalleCliente" runat="server" /></dd></div>
                        <div><dt>Servicio</dt><dd><asp:Label ID="lblDetalleServicio" runat="server" /></dd></div>
                        <div><dt>Estado</dt><dd><asp:Label ID="lblDetalleEstado" runat="server" /></dd></div>
                        <div><dt>Vendedor</dt><dd><asp:Label ID="lblDetalleVendedor" runat="server" /></dd></div>
                        <div><dt>Fecha de registro</dt><dd><asp:Label ID="lblDetalleFecha" runat="server" /></dd></div>
                        <div><dt>Total</dt><dd class="quote-money"><asp:Label ID="lblDetalleTotal" runat="server" /></dd></div>
                        <div class="quote-description"><dt>Detalle</dt><dd><asp:Label ID="lblDetalleDescripcion" runat="server" /></dd></div>
                    </dl>
                </div>
            </details>
        </asp:Panel>

        <asp:Panel ID="pnlDetalleMc" runat="server" CssClass="crm-section mc-detail-card" Visible="false">
            <div class="mc-detail-topbar">
                <div class="mc-detail-heading">
                    <h2>Cotización de Manejo Contable · <asp:Label ID="lblMcNumeroHeader" runat="server" /></h2>
                    <asp:Label ID="lblMcEstadoHeader" runat="server" CssClass="quote-state" />
                </div>
                <div class="mc-detail-actions">
                    <asp:HyperLink ID="lnkDescargarPdfMc" runat="server" CssClass="btn btn-primary quote-button" Target="_blank">
                        <i class="fas fa-file-pdf" aria-hidden="true"></i> Descargar PDF
                    </asp:HyperLink>
                    <asp:LinkButton ID="btnVolverRepositorio" runat="server" CausesValidation="false" CssClass="btn btn-default quote-button" OnClick="btnVolverRepositorio_Click">
                        Volver al repositorio
                    </asp:LinkButton>
                </div>
            </div>

            <div class="mc-detail-body">
                <div class="mc-detail-columns">
                    <section class="mc-subcard" aria-label="Información de la cotización">
                        <h3 class="mc-subcard-title">Información de la cotización</h3>
                        <dl class="mc-kv-grid">
                            <div><dt>Número de cotización</dt><dd><asp:Label ID="lblMcNumero" runat="server" /></dd></div>
                            <div><dt>Fecha de registro</dt><dd><asp:Label ID="lblMcFecha" runat="server" /></dd></div>
                            <div><dt>Estado actual</dt><dd><asp:Label ID="lblMcEstadoTexto" runat="server" /></dd></div>
                            <div><dt>Vendedor responsable</dt><dd><asp:Label ID="lblMcVendedor" runat="server" /></dd></div>
                            <div><dt>Período del servicio</dt><dd><asp:Label ID="lblMcPeriodo" runat="server" /></dd></div>
                            <div><dt>Modalidad contratada</dt><dd><asp:Label ID="lblMcModalidad" runat="server" /></dd></div>
                        </dl>
                    </section>

                    <section class="mc-subcard" aria-label="Datos del cliente">
                        <h3 class="mc-subcard-title">Datos del cliente</h3>
                        <dl class="mc-kv-grid">
                            <div class="mc-kv-full"><dt>Cliente o razón social</dt><dd><asp:Label ID="lblMcCliente" runat="server" /></dd></div>
                            <div><dt>RUC / Identificación</dt><dd><asp:Label ID="lblMcRuc" runat="server" /></dd></div>
                            <div><dt>Tipo de empresa</dt><dd><asp:Label ID="lblMcTipoEmpresa" runat="server" /></dd></div>
                            <div><dt>Agente de retención</dt><dd><asp:Label ID="lblMcAgenteRetencion" runat="server" /></dd></div>
                            <div><dt>Parámetros operativos</dt><dd><asp:Label ID="lblMcParametrosOperativos" runat="server" /></dd></div>
                        </dl>
                    </section>
                </div>

                <section class="mc-subcard" aria-label="Resumen económico">
                    <h3 class="mc-subcard-title">Resumen económico</h3>
                    <div class="mc-econ-strip">
                        <div class="mc-econ-box mc-econ-box--highlight">
                            <span class="mc-econ-label">Honorario mensual sugerido</span>
                            <span class="mc-econ-value"><asp:Label ID="lblMcHonorario" runat="server" /></span>
                        </div>
                        <div class="mc-econ-box">
                            <span class="mc-econ-label">Total de horas mensuales</span>
                            <span class="mc-econ-value"><asp:Label ID="lblMcTotalHoras" runat="server" /></span>
                        </div>
                        <div class="mc-econ-box">
                            <span class="mc-econ-label">Total de la cotización</span>
                            <span class="mc-econ-value"><asp:Label ID="lblMcTotalCotizacion" runat="server" /></span>
                        </div>
                    </div>
                </section>

                <section class="mc-subcard" aria-label="Servicios y alcance">
                    <h3 class="mc-subcard-title">Servicios y alcance</h3>
                    <div class="crm-scroll-region">
                        <asp:Repeater ID="rptMcOperaciones" runat="server">
                            <HeaderTemplate>
                                <table class="mc-ops-table">
                                    <thead>
                                        <tr>
                                            <th>Categoría</th>
                                            <th>Servicio / Operación</th>
                                            <th class="mc-num">Cantidad mensual</th>
                                            <th class="mc-num">Estándar (min/u)</th>
                                            <th class="mc-num">Horas estimadas</th>
                                        </tr>
                                    </thead>
                                    <tbody>
                            </HeaderTemplate>
                            <ItemTemplate>
                                        <tr>
                                            <td><%# Server.HtmlEncode(Convert.ToString(Eval("Categoria"))) %></td>
                                            <td><%# Server.HtmlEncode(Convert.ToString(Eval("Nombre"))) %></td>
                                            <td class="mc-num"><%# Eval("CantidadMensual") %></td>
                                            <td class="mc-num"><%# Eval("TiempoEstandarMin") != null ? string.Format("{0:0.##}", Eval("TiempoEstandarMin")) : "-" %></td>
                                            <td class="mc-num"><%# string.Format("{0:0.00} h", Eval("HorasTotales")) %></td>
                                        </tr>
                            </ItemTemplate>
                            <FooterTemplate>
                                    </tbody>
                                </table>
                            </FooterTemplate>
                        </asp:Repeater>
                        <asp:Panel ID="pnlMcSinOperaciones" runat="server" Visible="false">
                            <p class="mc-empty-note">No se registraron operaciones mensuales con cantidad mayor a cero en esta cotización.</p>
                        </asp:Panel>
                    </div>
                </section>

                <section class="mc-subcard" aria-label="Observaciones">
                    <h3 class="mc-subcard-title">Observaciones y alcance comercial</h3>
                    <p class="mc-obs-text"><asp:Label ID="lblMcObservaciones" runat="server" /></p>
                </section>
            </div>
        </asp:Panel>

        <section class="crm-section" aria-labelledby="tituloResultadosCotizaciones">
            <div class="crm-section-header"><h2 id="tituloResultadosCotizaciones">Cotizaciones</h2></div>
            <div class="crm-scroll-region quotes-scroll" role="region" aria-labelledby="tituloResultadosCotizaciones" tabindex="0">
                <asp:GridView ID="grdCotizaciones" runat="server" AutoGenerateColumns="False" CssClass="crm-data-table quote-table" GridLines="None" DataKeyNames="Id" AllowPaging="True" PageSize="15" OnPageIndexChanging="grdCotizaciones_PageIndexChanging" OnRowCommand="grdCotizaciones_RowCommand" EmptyDataText="No se encontraron cotizaciones con los filtros seleccionados.">
                    <Columns>
                        <asp:BoundField DataField="NumCotizacion" HeaderText="N.º cotización" ItemStyle-CssClass="quote-code" />
                        <asp:BoundField DataField="Cliente" HeaderText="Cliente" ItemStyle-CssClass="quote-client" />
                        <asp:BoundField DataField="Servicio" HeaderText="Servicio" />
                        <asp:TemplateField HeaderText="Estado">
                            <ItemTemplate><span class='<%# EstadoCss(Eval("Estado")) %>'><%# EstadoLegible(Eval("Estado")) %></span></ItemTemplate>
                        </asp:TemplateField>
                        <asp:TemplateField HeaderText="Total" HeaderStyle-CssClass="quote-money" ItemStyle-CssClass="quote-money">
                            <ItemTemplate><%# FormatearValor(Eval("Total")) %></ItemTemplate>
                        </asp:TemplateField>
                        <asp:BoundField DataField="Vendedor" HeaderText="Vendedor" />
                        <asp:BoundField DataField="Fecha" HeaderText="Fecha" ItemStyle-CssClass="quote-date" />
                        <asp:TemplateField HeaderText="Acciones">
                            <ItemTemplate>
                                <div class="quote-row-actions">
                                    <asp:LinkButton ID="btnDetalle" runat="server" CssClass="btn btn-default quote-button" CommandName="Detalle" CommandArgument='<%# Eval("Id") %>' ToolTip="Ver detalle">Ver</asp:LinkButton>
                                    <asp:LinkButton ID="btnCrearVenta" runat="server" CssClass="btn btn-primary quote-button" CommandName="CrearVenta" CommandArgument='<%# Eval("Id") %>' Visible='<%# PuedeConvertir(Eval("Estado")) %>' OnClientClick="return confirmarVentaCotizada(this);">Generar venta</asp:LinkButton>
                                </div>
                            </ItemTemplate>
                        </asp:TemplateField>
                    </Columns>
                    <PagerStyle CssClass="quote-pager" />
                    <EmptyDataRowStyle CssClass="quotes-empty" />
                </asp:GridView>
            </div>
        </section>
    </div>
</asp:Content>
