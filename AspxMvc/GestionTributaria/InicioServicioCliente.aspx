<%@ Page Title="Servicio al Cliente" Language="C#" MasterPageFile="~/Site1.Master" AutoEventWireup="true" CodeBehind="InicioServicioCliente.aspx.cs" Inherits="AspxMvc.GestionTributaria.InicioServicioCliente" %>

<asp:Content ID="ContentHead" ContentPlaceHolderID="head" runat="server">
    <style>
        :root {
            --sc-blue: #1556b8;
            --sc-blue-dark: #0b3b86;
            --sc-blue-soft: #edf4ff;
            --sc-ink: #152748;
            --sc-muted: #718096;
            --sc-line: #e2e9f2;
            --sc-bg: #f8fafc;
            --sc-green: #279264;
            --sc-orange: #d98218;
            --sc-red: #d34d5d;
            --sc-purple: #7957d5;
            --sc-cyan: #3185c8;
        }

        .sc-dashboard {
            min-width: 0;
            padding: 14px 16px 22px;
            color: var(--sc-ink);
            background: var(--sc-bg);
            font-family: Inter, "Segoe UI", Arial, sans-serif;
        }

        .sc-page-head {
            display: flex;
            align-items: flex-start;
            justify-content: space-between;
            gap: 20px;
            padding: 3px 2px 14px;
        }

        .sc-page-head h1 {
            margin: 0;
            color: var(--sc-ink);
            font-size: clamp(23px, 2vw, 31px);
            font-weight: 850;
            letter-spacing: -.035em;
        }

        .sc-page-head p {
            margin: 5px 0 0;
            color: var(--sc-muted);
            font-size: 11px;
        }

        .sc-head-meta {
            display: flex;
            align-items: center;
            gap: 9px;
            color: var(--sc-muted);
            font-size: 10px;
        }

        .sc-scope {
            display: inline-flex;
            align-items: center;
            min-height: 30px;
            padding: 5px 10px;
            border: 1px solid #cbd9ed;
            border-radius: 7px;
            color: var(--sc-blue-dark);
            background: #fff;
            font-size: 10px;
            font-weight: 800;
        }

        .sc-card {
            border: 1px solid var(--sc-line);
            border-radius: 9px;
            background: #fff;
            box-shadow: 0 4px 14px rgba(21, 39, 72, .035);
        }

        .sc-command-row {
            display: grid;
            grid-template-columns: minmax(340px, 1fr) minmax(460px, 1.2fr);
            gap: 12px;
            margin-bottom: 9px;
        }

        .sc-search-card,
        .sc-actions-card {
            min-height: 66px;
            padding: 11px;
        }

        .sc-search {
            display: grid;
            grid-template-columns: minmax(0, 1fr) auto;
            gap: 8px;
        }

        .sc-search-input {
            width: 100%;
            min-height: 41px;
            padding: 9px 12px 9px 36px;
            border: 1px solid #d7e1ee;
            border-radius: 7px;
            outline: none;
            color: var(--sc-ink);
            background-color: #fff;
            background-image: radial-gradient(circle, #8291a7 0 2px, transparent 2.5px), linear-gradient(45deg, transparent 45%, #8291a7 46% 54%, transparent 55%);
            background-position: 17px 17px, 20px 22px;
            background-repeat: no-repeat;
            background-size: 8px 8px, 7px 7px;
            font-size: 11px;
        }

        .sc-search-input:focus,
        .sc-control:focus {
            border-color: var(--sc-blue);
            box-shadow: 0 0 0 3px rgba(21, 86, 184, .1);
        }

        .sc-btn {
            display: inline-flex;
            align-items: center;
            justify-content: center;
            min-height: 36px;
            padding: 8px 14px;
            border: 1px solid var(--sc-blue);
            border-radius: 7px;
            font-size: 10px;
            font-weight: 850;
            text-decoration: none;
            cursor: pointer;
        }

        .sc-btn-primary { color: #fff; background: var(--sc-blue); }
        .sc-btn-primary:hover { border-color: var(--sc-blue-dark); color: #fff; background: var(--sc-blue-dark); }
        .sc-btn-outline { color: var(--sc-blue-dark); background: #fff; }
        .sc-btn-outline:hover { color: var(--sc-blue-dark); background: var(--sc-blue-soft); }

        .sc-actions-title {
            margin-bottom: 7px;
            color: #405373;
            font-size: 9px;
            font-weight: 850;
        }

        .sc-quick-actions {
            display: grid;
            grid-template-columns: repeat(4, minmax(0, 1fr));
            gap: 6px;
        }

        .sc-quick-link {
            display: flex;
            align-items: center;
            justify-content: center;
            min-height: 31px;
            padding: 5px 7px;
            border: 1px solid #dbe4f0;
            border-radius: 6px;
            color: #354c73;
            background: #fff;
            font-size: 9px;
            font-weight: 750;
            text-align: center;
            text-decoration: none;
        }

        .sc-quick-link::before {
            display: inline-flex;
            align-items: center;
            justify-content: center;
            width: 18px;
            height: 18px;
            margin-right: 5px;
            border-radius: 5px;
            color: var(--sc-blue);
            background: var(--sc-blue-soft);
            content: "+";
            font-size: 13px;
            font-weight: 800;
        }

        .sc-quick-link:hover { border-color: #b8cae3; color: var(--sc-blue-dark); background: #f8fbff; }

        .sc-advanced {
            margin-bottom: 11px;
            padding: 0 11px;
        }

        .sc-advanced summary {
            padding: 8px 0;
            color: #4f6382;
            font-size: 9px;
            font-weight: 800;
            cursor: pointer;
        }

        .sc-filter-grid {
            display: grid;
            grid-template-columns: repeat(5, minmax(125px, 1fr)) auto;
            gap: 8px;
            padding: 0 0 11px;
        }

        .sc-field label {
            display: block;
            margin-bottom: 4px;
            color: #536681;
            font-size: 8px;
            font-weight: 850;
            text-transform: uppercase;
        }

        .sc-control {
            width: 100%;
            min-height: 34px;
            padding: 7px 9px;
            border: 1px solid #d3dfec;
            border-radius: 6px;
            outline: none;
            color: #263d5e;
            background: #fff;
            font-size: 10px;
        }

        .sc-filter-actions {
            display: flex;
            align-items: end;
            gap: 6px;
        }

        .sc-alert {
            margin-bottom: 11px;
            padding: 10px 12px;
            border: 1px solid #efbdc3;
            border-radius: 7px;
            color: #8e2e39;
            background: #fff3f4;
            font-size: 10px;
        }

        .sc-kpi-grid {
            display: grid;
            grid-template-columns: repeat(6, minmax(130px, 1fr));
            gap: 8px;
            margin-bottom: 11px;
        }

        .sc-kpi {
            min-height: 105px;
            padding: 12px;
        }

        .sc-kpi-top {
            display: flex;
            align-items: flex-start;
            gap: 9px;
        }

        .sc-kpi-icon {
            display: inline-flex;
            flex: 0 0 35px;
            align-items: center;
            justify-content: center;
            width: 35px;
            height: 35px;
            border-radius: 50%;
            font-size: 9px;
            font-weight: 900;
        }

        .is-purple { color: var(--sc-purple); background: #f1edff; }
        .is-blue { color: var(--sc-blue); background: #eaf2ff; }
        .is-orange { color: var(--sc-orange); background: #fff3df; }
        .is-green { color: var(--sc-green); background: #e8f7ef; }
        .is-cyan { color: var(--sc-cyan); background: #e9f5fd; }
        .is-red { color: var(--sc-red); background: #ffebee; }

        .sc-kpi-label {
            min-height: 25px;
            color: #344963;
            font-size: 9px;
            font-weight: 800;
            line-height: 1.3;
        }

        .sc-kpi-value {
            display: block;
            margin-top: 4px;
            color: var(--sc-ink);
            font-size: 23px;
            font-weight: 850;
            line-height: 1;
        }

        .sc-kpi-link {
            display: inline-block;
            margin: 9px 0 0 44px;
            color: var(--sc-blue);
            font-size: 8px;
            font-weight: 800;
            text-decoration: none;
        }

        .sc-kpi-link:hover { text-decoration: underline; }

        .sc-main-grid {
            display: grid;
            grid-template-columns: 1.05fr .88fr 1fr;
            gap: 9px;
            margin-bottom: 10px;
        }

        .sc-panel {
            min-width: 0;
            overflow: hidden;
        }

        .sc-panel-head {
            display: flex;
            align-items: center;
            justify-content: space-between;
            min-height: 43px;
            padding: 10px 12px;
            border-bottom: 1px solid var(--sc-line);
        }

        .sc-panel-title {
            margin: 0;
            color: #263b5a;
            font-size: 10px;
            font-weight: 850;
        }

        .sc-panel-link {
            color: var(--sc-blue);
            font-size: 8px;
            font-weight: 800;
            text-decoration: none;
        }

        .sc-panel-link:hover { text-decoration: underline; }

        .sc-attention-list,
        .sc-agenda-list,
        .sc-pending-list {
            padding: 3px 12px 7px;
        }

        .sc-attention-item {
            display: grid;
            grid-template-columns: 31px minmax(0, 1fr) auto 11px;
            gap: 8px;
            align-items: center;
            min-height: 52px;
            border-bottom: 1px solid #edf1f6;
        }

        .sc-attention-item:last-child,
        .sc-agenda-item:last-child { border-bottom: 0; }

        .sc-avatar {
            display: inline-flex;
            align-items: center;
            justify-content: center;
            width: 30px;
            height: 30px;
            border-radius: 50%;
            color: var(--sc-blue-dark);
            background: #e8f0fd;
            font-size: 9px;
            font-weight: 850;
        }

        .sc-item-title {
            overflow: hidden;
            color: #253b5d;
            font-size: 9px;
            font-weight: 850;
            text-overflow: ellipsis;
            white-space: nowrap;
        }

        .sc-item-subtitle {
            margin-top: 3px;
            overflow: hidden;
            color: var(--sc-muted);
            font-size: 8px;
            text-overflow: ellipsis;
            white-space: nowrap;
        }

        .sc-item-meta {
            color: #526783;
            font-size: 8px;
            font-weight: 750;
            text-align: right;
            white-space: nowrap;
        }

        .sc-chevron { color: #94a3b8; font-size: 14px; text-decoration: none; }

        .sc-badge {
            display: inline-flex;
            align-items: center;
            padding: 3px 6px;
            border-radius: 999px;
            font-size: 7px;
            font-weight: 850;
            white-space: nowrap;
        }

        .sc-badge--danger { color: #ad3946; background: #ffe8eb; }
        .sc-badge--warning, .sc-badge--today { color: #9b5c00; background: #fff0d6; }
        .sc-badge--ok { color: #24734c; background: #e4f6eb; }
        .sc-badge--muted { color: #586c86; background: #edf2f7; }
        .sc-badge--blue { color: #245ba5; background: #e8f1ff; }

        .sc-agenda-item {
            display: grid;
            grid-template-columns: 38px 9px minmax(0, 1fr) auto;
            gap: 7px;
            align-items: center;
            min-height: 52px;
            border-bottom: 1px solid #edf1f6;
        }

        .sc-agenda-time {
            color: #334c70;
            font-size: 9px;
            font-weight: 850;
        }

        .sc-agenda-dot {
            width: 6px;
            height: 6px;
            border-radius: 50%;
            background: var(--sc-blue);
            box-shadow: 0 0 0 3px var(--sc-blue-soft);
        }

        .sc-pending-card {
            margin: 8px 0;
            padding: 9px;
            border: 1px solid #e1e9f2;
            border-radius: 7px;
            background: #fbfdff;
        }

        .sc-pending-head {
            display: flex;
            align-items: center;
            justify-content: space-between;
            gap: 8px;
        }

        .sc-pending-progress {
            height: 5px;
            margin: 7px 0;
            overflow: hidden;
            border-radius: 999px;
            background: #e8edf3;
        }

        .sc-pending-progress > span {
            display: block;
            height: 100%;
            border-radius: inherit;
            background: var(--sc-blue);
        }

        .sc-pending-detail {
            display: flex;
            justify-content: space-between;
            gap: 10px;
            color: var(--sc-muted);
            font-size: 8px;
        }

        .sc-bottom-grid {
            display: grid;
            grid-template-columns: 1.4fr 1fr;
            gap: 9px;
        }

        .sc-table-wrap { overflow-x: auto; }

        .sc-table {
            width: 100%;
            min-width: 650px;
            border-collapse: collapse;
        }

        .sc-table th {
            padding: 8px 10px;
            border-bottom: 1px solid var(--sc-line);
            color: #6a7b91;
            background: #fbfcfe;
            font-size: 7px;
            font-weight: 850;
            text-align: left;
            text-transform: uppercase;
            white-space: nowrap;
        }

        .sc-table td {
            padding: 8px 10px;
            border-bottom: 1px solid #edf1f6;
            color: #3e526f;
            font-size: 8px;
            vertical-align: middle;
        }

        .sc-table tbody tr:last-child td { border-bottom: 0; }
        .sc-table tbody tr:hover td { background: #f8fbff; }

        .sc-indicator-grid {
            display: grid;
            grid-template-columns: repeat(3, minmax(0, 1fr));
        }

        .sc-indicator {
            min-height: 95px;
            padding: 11px;
            border-right: 1px solid var(--sc-line);
            border-bottom: 1px solid var(--sc-line);
        }

        .sc-indicator:nth-child(3n) { border-right: 0; }
        .sc-indicator:nth-last-child(-n+3) { border-bottom: 0; }

        .sc-indicator-label {
            min-height: 25px;
            color: #5f7088;
            font-size: 8px;
            font-weight: 750;
            line-height: 1.35;
        }

        .sc-indicator-value {
            display: block;
            margin: 5px 0 3px;
            color: var(--sc-ink);
            font-size: 21px;
            font-weight: 850;
            line-height: 1;
        }

        .sc-indicator-trend {
            color: var(--sc-green);
            font-size: 7px;
            font-weight: 800;
        }

        .sc-level-bar {
            height: 5px;
            margin-top: 7px;
            overflow: hidden;
            border-radius: 999px;
            background: #e7edf4;
        }

        .sc-level-bar > span {
            display: block;
            height: 100%;
            border-radius: inherit;
            background: var(--sc-green);
        }

        .sc-empty {
            padding: 24px 12px;
            color: var(--sc-muted);
            font-size: 9px;
            text-align: center;
        }

        .sc-full-queue {
            margin-top: 10px;
            overflow: hidden;
        }

        .sc-full-queue > summary {
            display: flex;
            align-items: center;
            justify-content: space-between;
            min-height: 42px;
            padding: 10px 12px;
            color: #263b5a;
            font-size: 10px;
            font-weight: 850;
            cursor: pointer;
            list-style: none;
        }

        .sc-full-queue > summary::-webkit-details-marker { display: none; }
        .sc-full-queue > summary::after { color: var(--sc-blue); content: "Abrir bandeja ↓"; font-size: 8px; }
        .sc-full-queue[open] > summary { border-bottom: 1px solid var(--sc-line); }
        .sc-full-queue[open] > summary::after { content: "Cerrar bandeja ↑"; }

        @media (max-width: 1320px) {
            .sc-kpi-grid { grid-template-columns: repeat(3, minmax(150px, 1fr)); }
            .sc-main-grid { grid-template-columns: repeat(2, minmax(0, 1fr)); }
            .sc-main-grid .sc-panel:last-child { grid-column: 1 / -1; }
        }

        @media (max-width: 1050px) {
            .sc-command-row,
            .sc-bottom-grid { grid-template-columns: 1fr; }
            .sc-filter-grid { grid-template-columns: repeat(3, minmax(145px, 1fr)); }
        }

        @media (max-width: 760px) {
            .sc-dashboard { padding: 10px; }
            .sc-page-head { flex-direction: column; }
            .sc-command-row,
            .sc-main-grid,
            .sc-kpi-grid,
            .sc-filter-grid { grid-template-columns: 1fr; }
            .sc-main-grid .sc-panel:last-child { grid-column: auto; }
            .sc-quick-actions { grid-template-columns: repeat(2, minmax(0, 1fr)); }
            .sc-indicator-grid { grid-template-columns: repeat(2, minmax(0, 1fr)); }
            .sc-indicator:nth-child(n) { border-right: 1px solid var(--sc-line); border-bottom: 1px solid var(--sc-line); }
            .sc-indicator:nth-child(2n) { border-right: 0; }
            .sc-indicator:nth-last-child(-n+2) { border-bottom: 0; }
        }
    </style>
</asp:Content>

<asp:Content ID="ContentMain" ContentPlaceHolderID="MainContent" runat="server">
    <div class="sc-dashboard">
        <header class="sc-page-head">
            <div>
                <h1>Servicio al Cliente</h1>
                <p>Atiende, gestiona y da seguimiento a las solicitudes y casos de tus clientes.</p>
            </div>
            <div class="sc-head-meta">
                <asp:Label ID="lblActualizacion" runat="server"></asp:Label>
                <asp:Label ID="lblAlcance" runat="server" CssClass="sc-scope"></asp:Label>
            </div>
        </header>

        <asp:Panel ID="pnlError" runat="server" CssClass="sc-alert" Visible="false" role="alert">
            <asp:Label ID="lblError" runat="server"></asp:Label>
        </asp:Panel>

        <section class="sc-command-row">
            <div class="sc-card sc-search-card">
                <div class="sc-search">
                    <asp:TextBox ID="txtBusqueda" runat="server" CssClass="sc-search-input" MaxLength="120" placeholder="Buscar cliente por nombre, RUC, cédula, proceso o servicio..."></asp:TextBox>
                    <asp:Button ID="btnFiltrar" runat="server" Text="Buscar" CssClass="sc-btn sc-btn-primary" OnClick="btnFiltrar_Click" CausesValidation="false" />
                </div>
            </div>
            <div class="sc-card sc-actions-card">
                <div class="sc-actions-title">Acciones rápidas</div>
                <div class="sc-quick-actions">
                    <a class="sc-quick-link" href="<%= ResolveUrl("~/GestionTributaria/PrincipalFlujo.aspx?gestiones=SERVICIO_CLIENTE") %>">Gestiones devueltas</a>
                    <a class="sc-quick-link" href="<%= ResolveUrl("~/GestionTributaria/PrincipalFlujo.aspx") %>">Bandeja de casos</a>
                    <a class="sc-quick-link" href="<%= ResolveUrl("~/GestionTributaria/gtToDo.aspx") %>">Nueva tarea</a>
                    <a class="sc-quick-link" href="<%= ResolveUrl("~/Mantenimientos/Clientes.aspx") %>">Nuevo cliente</a>
                    <a class="sc-quick-link" href="<%= ResolveUrl("~/GestionTributaria/GTVENTAS.aspx") %>">Nueva venta</a>
                </div>
            </div>
        </section>

        <details class="sc-card sc-advanced">
            <summary>Filtros avanzados</summary>
            <div class="sc-filter-grid">
                <div class="sc-field">
                    <label for="<%= ddlEstado.ClientID %>">Estado</label>
                    <asp:DropDownList ID="ddlEstado" runat="server" CssClass="sc-control"></asp:DropDownList>
                </div>
                <div class="sc-field">
                    <label for="<%= ddlServicio.ClientID %>">Servicio</label>
                    <asp:DropDownList ID="ddlServicio" runat="server" CssClass="sc-control"></asp:DropDownList>
                </div>
                <div class="sc-field">
                    <label for="<%= ddlResponsable.ClientID %>">Responsable</label>
                    <asp:DropDownList ID="ddlResponsable" runat="server" CssClass="sc-control"></asp:DropDownList>
                </div>
                <div class="sc-field">
                    <label for="<%= txtFechaDesde.ClientID %>">Desde</label>
                    <asp:TextBox ID="txtFechaDesde" runat="server" CssClass="sc-control" TextMode="Date"></asp:TextBox>
                </div>
                <div class="sc-field">
                    <label for="<%= txtFechaHasta.ClientID %>">Hasta</label>
                    <asp:TextBox ID="txtFechaHasta" runat="server" CssClass="sc-control" TextMode="Date"></asp:TextBox>
                </div>
                <div class="sc-filter-actions">
                    <asp:Button ID="btnLimpiar" runat="server" Text="Limpiar" CssClass="sc-btn sc-btn-outline" OnClick="btnLimpiar_Click" CausesValidation="false" />
                    <asp:Button ID="btnFiltrarAvanzado" runat="server" Text="Aplicar" CssClass="sc-btn sc-btn-primary" OnClick="btnFiltrar_Click" CausesValidation="false" />
                </div>
            </div>
        </details>

        <section class="sc-kpi-grid" aria-label="Resumen operativo">
            <article class="sc-card sc-kpi">
                <div class="sc-kpi-top"><span class="sc-kpi-icon is-purple">CA</span><div><div class="sc-kpi-label">Clientes que requieren atención</div><asp:Label ID="lblCasosActivos" runat="server" Text="0" CssClass="sc-kpi-value"></asp:Label></div></div>
                <a class="sc-kpi-link" href="#clientes-atencion">Ver detalle →</a>
            </article>
            <article class="sc-card sc-kpi">
                <div class="sc-kpi-top"><span class="sc-kpi-icon is-blue">SP</span><div><div class="sc-kpi-label">Solicitudes pendientes</div><asp:Label ID="lblNovedades" runat="server" Text="0" CssClass="sc-kpi-value"></asp:Label></div></div>
                <a class="sc-kpi-link" href="#bandeja-prioritaria">Ver detalle →</a>
            </article>
            <article class="sc-card sc-kpi">
                <div class="sc-kpi-top"><span class="sc-kpi-icon is-orange">VE</span><div><div class="sc-kpi-label">Casos vencidos</div><asp:Label ID="lblVencidos" runat="server" Text="0" CssClass="sc-kpi-value"></asp:Label></div></div>
                <a class="sc-kpi-link" href="#clientes-atencion">Ver detalle →</a>
            </article>
            <article class="sc-card sc-kpi">
                <div class="sc-kpi-top"><span class="sc-kpi-icon is-green">VP</span><div><div class="sc-kpi-label">Vencimientos próximos</div><asp:Label ID="lblProximos" runat="server" Text="0" CssClass="sc-kpi-value"></asp:Label></div></div>
                <a class="sc-kpi-link" href="#agenda-dia">Ver detalle →</a>
            </article>
            <article class="sc-card sc-kpi">
                <div class="sc-kpi-top"><span class="sc-kpi-icon is-cyan">MS</span><div><div class="sc-kpi-label">Mensajes sin atender</div><asp:Label ID="lblMensajes" runat="server" Text="0" CssClass="sc-kpi-value"></asp:Label></div></div>
                <a class="sc-kpi-link" href="#conversaciones">Ver detalle →</a>
            </article>
            <article class="sc-card sc-kpi">
                <div class="sc-kpi-top"><span class="sc-kpi-icon is-red">PR</span><div><div class="sc-kpi-label">Servicios periódicos activos</div><asp:Label ID="lblPeriodicos" runat="server" Text="0" CssClass="sc-kpi-value"></asp:Label></div></div>
                <a class="sc-kpi-link" href="#pendientes-cliente">Ver detalle →</a>
            </article>
        </section>

        <section class="sc-main-grid">
            <article id="clientes-atencion" class="sc-card sc-panel">
                <div class="sc-panel-head"><h2 class="sc-panel-title">Clientes que necesitan atención</h2><a class="sc-panel-link" href="<%= ResolveUrl("~/GestionTributaria/PrincipalFlujo.aspx") %>">Ver todos</a></div>
                <div class="sc-attention-list">
                    <asp:Repeater ID="rptClientesAtencion" runat="server">
                        <ItemTemplate>
                            <div class="sc-attention-item">
                                <span class="sc-avatar"><%# Server.HtmlEncode(GetInitials(Eval("Cliente"))) %></span>
                                <div><div class="sc-item-title"><%# Server.HtmlEncode(Convert.ToString(Eval("Cliente"))) %> <span class='<%# GetRiskCss(Eval("Riesgo")) %>'><%# Server.HtmlEncode(Convert.ToString(Eval("Riesgo"))) %></span></div><div class="sc-item-subtitle"><%# Server.HtmlEncode(Convert.ToString(Eval("Servicio"))) %></div></div>
                                <div class="sc-item-meta"><%# Server.HtmlEncode(Convert.ToString(Eval("Proceso"))) %><br /><%# Eval("FechaLimite", "{0:dd/MM/yyyy}") %></div>
                                <a class="sc-chevron" href='<%# ResolveUrl("~/GestionTributaria/PrincipalFlujo.aspx?servicio=" + Eval("COD")) %>'>›</a>
                            </div>
                        </ItemTemplate>
                        <FooterTemplate><asp:Label ID="lblSinAtencion" runat="server" Visible='<%# rptClientesAtencion.Items.Count == 0 %>' CssClass="sc-empty" Text="No hay clientes pendientes con los filtros actuales."></asp:Label></FooterTemplate>
                    </asp:Repeater>
                </div>
            </article>

            <article id="agenda-dia" class="sc-card sc-panel">
                <div class="sc-panel-head"><h2 class="sc-panel-title">Agenda de la semana</h2><a class="sc-panel-link" href="<%= ResolveUrl("~/GestionTributaria/gtToDo.aspx") %>">Ver agenda completa</a></div>
                <asp:UpdatePanel ID="upAgenda" runat="server" UpdateMode="Conditional">
                    <ContentTemplate>
                    <asp:Timer ID="tmrAgenda" runat="server" Interval="10000" OnTick="tmrAgenda_Tick" />
                <div class="sc-agenda-list">
                    <asp:Repeater ID="rptTareas" runat="server">
                        <ItemTemplate>
                            <div class="sc-agenda-item">
                                <div class="sc-agenda-time" title='<%# Eval("FechaAgenda", "{0:dd/MM/yyyy HH:mm}") %>'><%# Eval("FechaAgenda", "{0:dd/MM}") %><br /><%# Eval("FechaAgenda", "{0:HH:mm}") %></div><span class="sc-agenda-dot"></span>
                                <div><div class="sc-item-title"><%# Server.HtmlEncode(Convert.ToString(Eval("Asunto"))) %></div><div class="sc-item-subtitle"><%# Server.HtmlEncode(Convert.ToString(Eval("Detalle"))) %></div></div>
                                <span class='<%# GetStatusCss(Eval("Estado")) %>'><%# Server.HtmlEncode(Convert.ToString(Eval("Estado"))) %></span>
                            </div>
                        </ItemTemplate>
                        <FooterTemplate><asp:Label ID="lblSinAgenda" runat="server" Visible='<%# rptTareas.Items.Count == 0 %>' CssClass="sc-empty" Text="No tienes actividades pendientes para esta semana."></asp:Label></FooterTemplate>
                    </asp:Repeater>
                </div>
                    </ContentTemplate>
                </asp:UpdatePanel>
            </article>

            <article id="pendientes-cliente" class="sc-card sc-panel">
                <div class="sc-panel-head"><h2 class="sc-panel-title">Pendientes del cliente</h2><a class="sc-panel-link" href="<%= ResolveUrl("~/GestionTributaria/PrincipalFlujo.aspx") %>">Ver todos</a></div>
                <div class="sc-pending-list">
                    <asp:Repeater ID="rptPendientesCliente" runat="server">
                        <ItemTemplate>
                            <div class="sc-pending-card">
                                <div class="sc-pending-head"><div class="sc-item-title"><%# Server.HtmlEncode(Convert.ToString(Eval("Cliente"))) %></div><div class="sc-item-meta"><%# Eval("Porcentaje") %>% en plazo</div></div>
                                <div class="sc-pending-progress"><span style='<%# "width:" + Eval("Porcentaje") + "%;" %>'></span></div>
                                <div class="sc-pending-detail"><span><%# Server.HtmlEncode(Convert.ToString(Eval("Servicios"))) %></span><span><%# Eval("Total") %> pendientes · <%# Eval("Vencidos") %> vencidos</span></div>
                            </div>
                        </ItemTemplate>
                        <FooterTemplate><asp:Label ID="lblSinPendientes" runat="server" Visible='<%# rptPendientesCliente.Items.Count == 0 %>' CssClass="sc-empty" Text="No hay pendientes agrupados por cliente."></asp:Label></FooterTemplate>
                    </asp:Repeater>
                </div>
            </article>
        </section>

        <section class="sc-bottom-grid">
            <article id="conversaciones" class="sc-card sc-panel">
                <div class="sc-panel-head"><h2 class="sc-panel-title">Últimas conversaciones</h2><a class="sc-panel-link" href="<%= ResolveUrl("~/GestionTributaria/PrincipalFlujo.aspx") %>">Ver todas</a></div>
                <div class="sc-table-wrap">
                    <table class="sc-table">
                        <thead><tr><th>Fecha / hora</th><th>Cliente</th><th>Canal</th><th>Último mensaje</th><th>Responsable</th><th>Estado</th></tr></thead>
                        <tbody>
                            <asp:Repeater ID="rptMensajes" runat="server">
                                <ItemTemplate><tr><td><%# Eval("Fecha", "{0:dd/MM/yyyy HH:mm}") %></td><td><%# Server.HtmlEncode(Convert.ToString(Eval("Cliente"))) %></td><td>Flujo</td><td><%# Server.HtmlEncode(Convert.ToString(Eval("Mensaje"))) %></td><td><%# Server.HtmlEncode(Convert.ToString(Eval("Responsable"))) %></td><td><span class='<%# GetStatusCss(Eval("Estado")) %>'><%# Server.HtmlEncode(Convert.ToString(Eval("Estado"))) %></span></td></tr></ItemTemplate>
                                <FooterTemplate><asp:Literal ID="litSinConversaciones" runat="server" Visible='<%# rptMensajes.Items.Count == 0 %>' Text='<tr><td colspan="6" class="sc-empty">No hay conversaciones registradas.</td></tr>'></asp:Literal></FooterTemplate>
                            </asp:Repeater>
                        </tbody>
                    </table>
                </div>
            </article>

            <article class="sc-card sc-panel">
                <div class="sc-panel-head"><h2 class="sc-panel-title">Indicadores del área</h2><span class="sc-panel-link">Resumen actual</span></div>
                <div class="sc-indicator-grid">
                    <div class="sc-indicator"><div class="sc-indicator-label">Casos ingresados hoy</div><asp:Label ID="lblCasosHoy" runat="server" Text="0" CssClass="sc-indicator-value"></asp:Label><span class="sc-indicator-trend">Actividad del día</span></div>
                    <div class="sc-indicator"><div class="sc-indicator-label">Conversaciones atendidas hoy</div><asp:Label ID="lblAtendidosHoy" runat="server" Text="0" CssClass="sc-indicator-value"></asp:Label><span class="sc-indicator-trend">Respuestas registradas</span></div>
                    <div class="sc-indicator"><div class="sc-indicator-label">Tiempo promedio de respuesta</div><asp:Label ID="lblTiempoRespuesta" runat="server" Text="-" CssClass="sc-indicator-value"></asp:Label><span class="sc-indicator-trend">Últimos 90 días</span></div>
                    <div class="sc-indicator"><div class="sc-indicator-label">Casos sin asignar</div><asp:Label ID="lblSinAsignar" runat="server" Text="0" CssClass="sc-indicator-value"></asp:Label><span class="sc-indicator-trend">Requieren responsable</span></div>
                    <div class="sc-indicator"><div class="sc-indicator-label">Clientes con casos activos</div><asp:Label ID="lblClientesActivos" runat="server" Text="0" CssClass="sc-indicator-value"></asp:Label><span class="sc-indicator-trend">Cartera en atención</span></div>
                    <div class="sc-indicator"><div class="sc-indicator-label">Nivel de servicio</div><asp:Label ID="lblNivelServicio" runat="server" Text="0%" CssClass="sc-indicator-value"></asp:Label><div class="sc-level-bar"><span id="barNivelServicio" runat="server"></span></div></div>
                </div>
            </article>
        </section>

        <details id="bandeja-prioritaria" class="sc-card sc-full-queue">
            <summary>Bandeja prioritaria completa · <asp:Label ID="lblResultados" runat="server"></asp:Label></summary>
            <div class="sc-table-wrap">
                <asp:GridView ID="gvCasos" runat="server" AutoGenerateColumns="false" CssClass="sc-table" GridLines="None" AllowPaging="true" PageSize="15" OnPageIndexChanging="gvCasos_PageIndexChanging">
                    <Columns>
                        <asp:TemplateField HeaderText="Proceso"><ItemTemplate><asp:HyperLink ID="lnkProceso" runat="server" Text='<%# Eval("Proceso") %>' NavigateUrl='<%# "~/GestionTributaria/PrincipalFlujo.aspx?servicio=" + Eval("COD") %>'></asp:HyperLink></ItemTemplate></asp:TemplateField>
                        <asp:BoundField DataField="Cliente" HeaderText="Cliente" />
                        <asp:BoundField DataField="Servicio" HeaderText="Servicio" />
                        <asp:BoundField DataField="EstadoProceso" HeaderText="Estado" />
                        <asp:BoundField DataField="Responsable" HeaderText="Responsable" />
                        <asp:BoundField DataField="FechaLimite" HeaderText="Fecha límite" DataFormatString="{0:dd/MM/yyyy}" HtmlEncode="false" />
                        <asp:TemplateField HeaderText="Riesgo"><ItemTemplate><span class='<%# GetRiskCss(Eval("Riesgo")) %>'><%# Server.HtmlEncode(Convert.ToString(Eval("Riesgo"))) %></span></ItemTemplate></asp:TemplateField>
                        <asp:TemplateField HeaderText="Acción"><ItemTemplate><asp:HyperLink ID="lnkAbrir" runat="server" Text="Abrir caso" NavigateUrl='<%# "~/GestionTributaria/PrincipalFlujo.aspx?servicio=" + Eval("COD") %>'></asp:HyperLink></ItemTemplate></asp:TemplateField>
                    </Columns>
                    <EmptyDataTemplate><div class="sc-empty">No hay casos que coincidan con los filtros seleccionados.</div></EmptyDataTemplate>
                </asp:GridView>
            </div>
        </details>
    </div>
    <script>
        (function () {
            function actualizarAgenda() {
                if (document.hidden || typeof __doPostBack !== 'function') return;
                if (typeof Sys !== 'undefined' && Sys.WebForms &&
                    Sys.WebForms.PageRequestManager.getInstance().get_isInAsyncPostBack()) return;
                __doPostBack('<%= tmrAgenda.UniqueID %>', '');
            }
            window.addEventListener('focus', actualizarAgenda);
            document.addEventListener('visibilitychange', actualizarAgenda);
        })();
    </script>
</asp:Content>
