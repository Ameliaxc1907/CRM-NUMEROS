<%@ Page Language="C#" Title="" AutoEventWireup="true" MasterPageFile="~/Site1.Master" CodeBehind="PrincipalFlujo.aspx.cs" Inherits="AspxMvc.GestionTributaria.PrincipalFlujo" %>

<asp:Content ID="Content1" ContentPlaceHolderID="head" runat="server">
    <style>
        .header-minimalist {
            background-color: #ffffff;
            padding: 20px 10px;
            border-radius: 12px;
            border: 1px solid #e2e8f0; /* Un borde gris muy suave */
            box-shadow: 0 4px 6px -1px rgba(0, 0, 0, 0.05); /* Sombra casi imperceptible */
            width: 100%;
            max-width: 1200px;
            display: flex;
            justify-content: center;
            align-items: center;
            box-sizing: border-box;
            margin-bottom: 30px;
            margin: 0 auto;
        }

        .header-content {
            text-align: center;
        }

        .header-subtitle {
            display: block;
            color: #64748b; /* Gris azulado suave */
            font-size: 0.85rem;
            font-weight: 600;
            text-transform: uppercase;
            letter-spacing: 0.1em;
            margin-bottom: 4px;
        }

        .main-title {
            color: #0f172a; /* Azul muy oscuro, casi negro */
            font-family: 'Inter', 'Segoe UI', sans-serif;
            font-weight: 800;
            font-size: 2.2rem;
            margin: 0;
            letter-spacing: -0.02em;
        }

        .status-badge {
            display: inline-block;
            margin-top: 15px;
            padding: 4px 12px;
            background-color: #f1f5f9;
            color: #475569;
            border-radius: 9999px;
            font-size: 0.75rem;
            font-weight: 500;
            border: 1px solid #e2e8f0;
        }
    </style>
    <style>
        .main-container-modern {
            width: 100%;
            max-width: 90%;
            margin: 0 auto;
            padding: 20px;
            background: #ffffff;
            border-radius: 12px;
            box-shadow: 0 5px 15px rgba(0,0,0,0.05);
        }

        .row-grid {
            display: grid;
            grid-template-columns: 1fr 350px; /* Columna principal y lateral fija */
            gap: 30px;
            margin-bottom: 20px;
        }

        .row-flex {
            display: flex;
            margin-bottom: 20px;
        }

        .form-group {
            margin-bottom: 15px;
        }

        .label-modern {
            display: block;
            font-weight: 600;
            color: #475569;
            font-size: 0.85rem;
            margin-bottom: 5px;
        }

        .input-modern {
            border: 1px solid #e2e8f0;
            border-radius: 6px;
            padding: 8px;
            color: #1e293b;
        }

        .section-divider {
            border-bottom: 1px solid #f1f5f9;
            margin: 25px 0;
            position: relative;
        }

            .section-divider span {
                background: #fff;
                padding-right: 15px;
                color: #64748b;
                font-weight: 700;
                text-transform: uppercase;
                font-size: 0.8rem;
            }

        .btn-modern-action {
            background: #f1f5f9;
            padding: 10px 20px;
            border-radius: 8px;
            text-decoration: none;
            color: #475569;
            font-weight: 600;
            display: inline-block;
            transition: 0.3s;
        }

            .btn-modern-action:hover {
                background: #e2e8f0;
            }

        .text-help {
            font-size: 0.75rem;
            color: #94a3b8;
            font-style: italic;
        }

        /* Ajuste para pantallas pequeñas */
        @media (max-width: 900px) {
            .row-grid {
                grid-template-columns: 1fr;
            }
        }
    </style>
    <style>
        .main-card-service {
            background: #fff;
            border-radius: 15px;
            box-shadow: 0 10px 25px rgba(0,0,0,0.05);
            border: 1px solid #edf2f7;
            overflow: hidden;
            margin-top: 25px;
        }

        .section-header-modern {
            background-color: #4B6D80;
            padding: 12px;
            text-align: center;
        }

            .section-header-modern h3 {
                color: white !important;
                margin: 0;
                font-size: 1.1rem;
                letter-spacing: 1px;
            }

        .service-grid-layout {
            display: grid;
            grid-template-columns: 1fr 1fr;
            gap: 25px;
            padding: 25px;
        }

        .label-modern {
            display: block;
            font-size: 0.8rem;
            font-weight: 700;
            color: #4a5568;
            margin-bottom: 6px;
            text-transform: uppercase;
        }

        .input-modern-full {
            width: 100%;
            padding: 8px 12px;
            border: 1px solid #e2e8f0;
            border-radius: 6px;
            outline: none;
        }

        .price-summary-card {
            background: #f8fafc;
            padding: 15px;
            border-radius: 10px;
            margin-top: 20px;
            border-left: 4px solid #4B6D80;
        }

        .price-row {
            display: flex;
            justify-content: space-between;
            align-items: center;
            margin-bottom: 8px;
        }

        .total-row {
            border-top: 2px solid #e2e8f0;
            margin-top: 10px;
            padding-top: 10px;
        }

        .total-amount {
            font-size: 1.4rem;
            font-weight: 800;
            color: #1a202c;
        }

        .requirements-panel {
            background: antiquewhite;
            border-radius: 8px;
            margin-top: 15px;
            padding: 10px;
        }

        .req-title {
            text-align: center;
            font-weight: bold;
            background: #17a2b8;
            color: white;
            border-radius: 4px;
            margin-bottom: 10px;
            padding: 5px;
        }

        .flex-row-wrap {
            display: flex;
            flex-wrap: wrap;
            gap: 8px;
            align-items: center;
        }

        .input-modern-small {
            width: 60px;
            border-radius: 4px;
            border: 1px solid #ccc;
            padding: 4px;
        }

        .input-modern-mid {
            border-radius: 4px;
            border: 1px solid #ccc;
            padding: 4px;
        }

        .input-price {
            width: 100px;
            text-align: right;
            border-radius: 6px;
            border: 1px solid #cbd5e0;
            padding: 5px;
        }

        .textarea-style {
            font-family: sans-serif;
            resize: vertical;
        }

        @media (max-width: 850px) {
            .service-grid-layout {
                grid-template-columns: 1fr;
            }
        }
    </style>
    <style>
        .summary-container-modern {
            margin-top: 30px;
            padding: 20px;
            background: #fdfdfd;
            border-radius: 15px;
        }

        .section-divider-center {
            text-align: center;
            border-bottom: 2px solid #eef2f7;
            line-height: 0.1em;
            margin: 20px 0 30px;
        }

            .section-divider-center span {
                background: #fdfdfd;
                padding: 0 20px;
                color: #4B6D80;
                font-weight: bold;
                text-transform: uppercase;
                letter-spacing: 1.5px;
            }

        .grids-layout {
            display: flex;
            flex-direction: column;
            gap: 20px;
            align-items: center;
        }

        .grid-box {
            width: 100%;
            max-width: 1000px;
            overflow-x: auto;
        }

        .modern-radgrid {
            border: none !important;
            box-shadow: 0 4px 12px rgba(0,0,0,0.05);
            border-radius: 8px;
        }

        /* Estilos de Botones */
        .actions-footer {
            display: flex;
            justify-content: center;
            gap: 15px;
            margin-top: 40px;
            padding: 20px;
            border-top: 1px solid #eee;
        }

        .btn-modern {
            padding: 10px 25px;
            border: none;
            border-radius: 6px;
            font-weight: 600;
            cursor: pointer;
            transition: all 0.3s ease;
        }

        .btn-primary {
            background: #4B6D80;
            color: white;
        }

        .btn-wait {
            background: #cbd5e0;
            color: #2d3748;
        }

        .btn-flow {
            background: #38a169;
            color: white;
        }

        .btn-update {
            background: #3182ce;
            color: white;
        }

        .btn-cancel {
            background: #e53e3e;
            color: white;
        }

        .btn-modern:hover {
            transform: translateY(-2px);
            box-shadow: 0 4px 8px rgba(0,0,0,0.15);
            filter: brightness(1.1);
        }

        .grid-select {
            padding: 4px;
            border-radius: 4px;
            font-size: 11px;
        }
    </style>
    <style>
        .window-content-wrapper {
            padding: 20px;
            background-color: #ffffff;
        }

        .modal-footer-actions {
            margin-top: 20px;
            text-align: center;
            padding: 15px;
            border-top: 1px solid #eee;
        }

        .grid-textarea-light {
            width: 100%;
            min-width: 200px;
            border: 1px solid #dcdfe6;
            border-radius: 4px;
            padding: 5px;
            font-family: inherit;
            font-size: 12px;
            resize: vertical;
        }

        .checkbox-wrapper {
            text-align: center;
            transform: scale(1.2);
        }

        .select-link {
            color: #3182ce !important;
            font-weight: bold;
            text-decoration: none;
        }

            .select-link:hover {
                text-decoration: underline;
            }

        .id-label-hidden {
            display: none;
        }

        .flow-control-select {
            min-width: 145px !important;
            width: 100% !important;
            max-width: none !important;
            min-height: 38px !important;
            padding: 7px 10px !important;
            white-space: normal;
        }

        .flow-assignment-select {
            min-width: 175px !important;
        }

        .flow-grid-shell {
            width: 100%;
            overflow-x: auto;
            overflow-y: hidden;
        }

        .flow-grid-shell .modern-radgrid {
            min-width: 1280px;
        }
    </style>
    <style>
        .password-mask {
            /* Esto pone los puntos pero permite copiar el valor real */
            -webkit-text-security: disc;
            -moz-text-security: disc; /* Soporte limitado, pero útil */
            font-family: monospace;
            user-select: all; /* Facilita que el usuario seleccione todo al hacer clic */
        }

        .password-visible {
            -webkit-text-security: none !important;
        }
    </style>
    <style>
        /* Ocultamos el checkbox */
        .toggle-checkbox {
            display: none;
        }

        /* El Label que actúa como botón */
        .label-trigger {
            display: inline-flex;
            align-items: center;
            gap: 8px;
            margin-top: 5px;
            font-size: 0.85rem;
            color: #2563eb; /* Azul moderno */
            cursor: pointer;
            transition: all 0.2s ease;
            user-select: none;
        }

            .label-trigger:hover {
                color: #1d4ed8;
                text-decoration: underline;
            }

        /* Icono de flecha minimalista con CSS puro */
        .arrow-icon {
            width: 8px;
            height: 8px;
            border-right: 2px solid currentColor;
            border-bottom: 2px solid currentColor;
            transform: rotate(45deg);
            transition: transform 0.3s cubic-bezier(0.4, 0, 0.2, 1);
            display: inline-block;
            margin-bottom: 3px;
        }

        /* Panel de contenido */
        .content-panel {
            max-height: 0;
            overflow: hidden;
            transition: max-height 0.4s ease-out, opacity 0.3s ease;
            opacity: 0;
            background: #fdfdfd;
            border-left: 3px solid #2563eb;
            margin-top: 5px;
        }

        .inner-content {
            padding: 10px 15px;
            font-size: 0.9rem;
            color: #4b5563;
            line-height: 1.5;
        }

        /* Lógica de apertura */
        .toggle-checkbox:checked ~ .content-panel {
            max-height: 500px; /* Suficiente para el texto */
            opacity: 1;
        }

        .toggle-checkbox:checked ~ .label-trigger .arrow-icon {
            transform: rotate(-135deg); /* Gira la flecha hacia arriba */
            margin-bottom: -2px;
        }

        .quote-approval-box { display: flex; min-width: 118px; flex-direction: column; gap: 5px; align-items: stretch; }
        .quote-approval-label { color: #9a6505; font-size: 10px; font-weight: 800; letter-spacing: .04em; text-transform: uppercase; }
        .quote-approval-actions { display: flex; gap: 5px; }
        .quote-approval-action { display: inline-flex; align-items: center; justify-content: center; min-height: 28px; border-radius: 5px; padding: 0 8px; color: #fff !important; font-size: 11px; font-weight: 750; text-decoration: none !important; }
        .quote-approval-action.approve { background: #176b4c; }
        .quote-approval-action.approve:hover { background: #10583e; }
        .quote-approval-action.reject { background: #ad3d43; }
        .quote-approval-action.reject:hover { background: #913238; }
        .quote-process-badge,
        .quote-decision-badge { display: inline-flex; align-items: center; min-height: 28px; border-radius: 999px; padding: 4px 9px; font-size: 10px; font-weight: 800; line-height: 1.2; text-align: center; }
        .quote-process-badge { border: 1px solid #b9cce5; background: #eef5fd; color: #245078; }
        .quote-decision-badge { border: 1px solid #d2dce8; background: #f7f9fc; color: #52677d; }
        .quote-decision-badge.pending { border-color: #e8c887; background: #fff8e8; color: #865d0c; }
        .quote-decision-badge.approved { border-color: #9dbfe8; background: #edf5ff; color: #174f91; }
        .quote-decision-badge.rejected { border-color: #e3adb0; background: #fff1f2; color: #98343a; }
        .quote-decision-badge.converted { border-color: #b8c6d5; background: #edf1f5; color: #3f5266; }
        .analysis-state-guide { margin: 0 0 14px; border: 1px solid #d7e2ee; border-radius: 9px; background: #f8fbff; color: #29445f; }
        .analysis-state-guide summary { cursor: pointer; list-style: none; padding: 10px 13px; font-size: 12px; font-weight: 800; }
        .analysis-state-guide summary::-webkit-details-marker { display: none; }
        .analysis-state-guide summary::before { content: "\f05a"; margin-right: 8px; color: #1f66b3; font-family: "Font Awesome 5 Free"; font-weight: 900; }
        .analysis-state-guide[open] summary { border-bottom: 1px solid #d7e2ee; }
        .analysis-state-grid { display: grid; grid-template-columns: repeat(auto-fit, minmax(235px, 1fr)); gap: 8px 14px; padding: 12px 14px 8px; font-size: 11px; line-height: 1.35; }
        .analysis-state-grid strong { color: #173c63; }
        .analysis-state-note { margin: 0; padding: 2px 14px 12px; color: #60758b; font-size: 11px; }
        .analysis-lock-status { display: inline-block; margin-top: 5px; color: #9a6700; font-size: 11px; font-weight: 600; }
        .analysis-lock-release { display: inline-block; margin-left: 8px; color: #1f66b3; font-size: 11px; font-weight: 600; }
        .management-return-note { max-width: 1200px; margin: 14px auto 0; border: 1px solid #bcd4ef; border-left: 4px solid #1f66b3; border-radius: 9px; padding: 11px 14px; background: #eef6ff; color: #294b70; font-size: 12px; line-height: 1.45; }
        .management-request { min-width: 220px; white-space: normal; color: #334e68; font-size: 11px; line-height: 1.4; }
        .management-request-date { display: block; margin-top: 5px; color: #7a8da3; font-size: 10px; font-weight: 700; }
        .management-grid { min-width: 0 !important; }
        .management-response-input {
            display: block;
            box-sizing: border-box;
            width: 100%;
            min-width: 220px;
            margin-bottom: 7px;
            border: 1px solid #9eb4c8;
            background: #fff;
            resize: vertical;
        }
        .management-return-action {
            display: flex;
            width: 100%;
            min-width: 180px;
            padding: 7px 12px;
            white-space: nowrap;
            box-sizing: border-box;
        }
        .collection-request-panel { margin: 0 auto 20px; max-width: 1450px; padding: 18px; border: 1px solid #c9d9ea; border-radius: 12px; background: #fff; box-shadow: 0 5px 18px rgba(16,43,88,.07); }
        .collection-request-panel h2 { margin: 0 0 5px; color: #17365f; font-size: 19px; }
        .collection-request-panel p { margin: 0 0 12px; color: #657993; font-size: 13px; }
        .collection-request-grid-wrap { overflow-x: auto; }
        .collection-request-grid { width: 100%; min-width: 1050px; border-collapse: collapse; }
        .collection-request-grid th,.collection-request-grid td { padding: 10px; border-bottom: 1px solid #e1eaf4; text-align: left; vertical-align: top; font-size: 12px; }
        .collection-request-grid th { background: #f3f7fc; color: #4e6683; font-size: 11px; text-transform: uppercase; }
        .collection-request-comment { width: 100%; min-width: 220px; box-sizing: border-box; padding: 8px; border: 1px solid #b8c9dd; border-radius: 6px; resize: vertical; }
        .collection-request-action { display: inline-block; margin-top: 6px; padding: 8px 12px; border-radius: 6px; background: #075ccf; color: #fff !important; font-weight: 800; text-decoration: none !important; }
        .collection-request-message { display: block; margin-bottom: 10px; color: #17633c; font-size: 12px; font-weight: 700; }
    </style>
</asp:Content>
<asp:Content ID="Content2" ContentPlaceHolderID="MainContent" runat="server">

    <telerik:RadAjaxLoadingPanel ID="RadAjaxLoadingPanel1" runat="server" Skin="Default"></telerik:RadAjaxLoadingPanel>
    <telerik:RadAjaxPanel ID="RadAjaxPanel1" runat="server" Width="100%" LoadingPanelID="RadAjaxLoadingPanel1">
        <div style="height: 30px"></div>
        <div class="header-minimalist">
            <div class="header-content">
                <asp:Label ID="lblFlujoSubtitulo" runat="server" CssClass="header-subtitle" Text="Gestión de Procesos"></asp:Label>
                <h1 class="main-title"><asp:Label ID="lblFlujoTitulo" runat="server" Text="FLUJO"></asp:Label></h1>
                <asp:Label ID="lblFlujoEstado" runat="server" CssClass="status-badge" Text="Monitoreo Activo"></asp:Label>
            </div>
        </div>

        <asp:Panel ID="pnlAvisoGestiones" runat="server" Visible="False" CssClass="management-return-note" role="note">
            <asp:Label ID="lblAvisoGestiones" runat="server"></asp:Label>
        </asp:Panel>

        <asp:Panel ID="pnlSolicitudesCobranzaComercial" runat="server" Visible="False" CssClass="collection-request-panel">
            <h2>Ventas próximas a transferirse a Cobranza</h2>
            <p>Al día 8 se muestra la alerta. Al día 10 se habilita la solicitud; escriba el comentario y envíela para aceptación.</p>
            <asp:Label ID="lblSolicitudesCobranzaComercial" runat="server" CssClass="collection-request-message"></asp:Label>
            <div class="collection-request-grid-wrap">
                <asp:GridView ID="gvSolicitudesCobranzaComercial" runat="server" AutoGenerateColumns="False"
                    DataKeyNames="IdSolicitud" CssClass="collection-request-grid" EmptyDataText="No hay ventas próximas a vencer ni solicitudes pendientes."
                    OnRowCommand="gvSolicitudesCobranzaComercial_RowCommand">
                    <Columns>
                        <asp:BoundField DataField="Proceso" HeaderText="Proceso" />
                        <asp:BoundField DataField="Cliente" HeaderText="Cliente" />
                        <asp:BoundField DataField="Servicio" HeaderText="Servicio" />
                        <asp:BoundField DataField="Saldo" HeaderText="Saldo" DataFormatString="{0:C2}" />
                        <asp:BoundField DataField="FechaLimiteCobroComercial" HeaderText="Fecha límite" DataFormatString="{0:dd/MM/yyyy HH:mm}" />
                        <asp:TemplateField HeaderText="Estado"><ItemTemplate><%# TextoEstadoSolicitudCobranza(Eval("Estado")) %></ItemTemplate></asp:TemplateField>
                        <asp:BoundField DataField="ComentarioCobranza" HeaderText="Respuesta de Cobranza" NullDisplayText="-" />
                        <asp:TemplateField HeaderText="Acción">
                            <ItemTemplate>
                                <asp:Panel ID="pnlEnviarCobranza" runat="server" Visible='<%# PuedeEnviarSolicitudCobranza(Eval("Estado")) %>'>
                                    <asp:TextBox ID="txtComentarioSolicitudCobranza" runat="server" TextMode="MultiLine" Rows="2" MaxLength="1500" CssClass="collection-request-comment" placeholder="Comentario obligatorio para Cobranza"></asp:TextBox>
                                    <asp:LinkButton ID="btnEnviarSolicitudCobranza" runat="server" CommandName="EnviarCobranza" CommandArgument='<%# Eval("IdSolicitud") %>' Text="Enviar a Cobranza" CssClass="collection-request-action" CausesValidation="false"></asp:LinkButton>
                                </asp:Panel>
                            </ItemTemplate>
                        </asp:TemplateField>
                    </Columns>
                </asp:GridView>
            </div>
        </asp:Panel>

        <div class="main-container-modern">
            <div class="main-container-modern" style="margin-bottom: 20px; padding: 15px;">
                <div style="display: grid; grid-template-columns: repeat(auto-fit, minmax(200px, 1fr)); gap: 15px; align-items: end;">
                    
                    <div class="form-group" style="margin: 0;">
                        <label class="label-modern">Cliente / Razón Social</label>
                        <telerik:RadAutoCompleteBox ID="txtNombreC" runat="server" Width="100%" Culture="es-ES" DataSourceID="SqlDataSource1" DataTextField="nombreRazonSocial" DataValueField="codCliente" EmptyMessage="Buscar cliente..." OnDataSourceSelect="txtNombreC_DataSourceSelect1" OnEntryAdded="txtNombreC_EntryAdded1" OnEntryRemoved="txtNombreC_EntryRemoved" RenderMode="Lightweight" AutoPostBack="true"></telerik:RadAutoCompleteBox>
                        <asp:SqlDataSource ID="SqlDataSource1" runat="server" ConnectionString="<%$ ConnectionStrings:DB_9AE444_facturacionAvConnectionString %>" SelectCommand="SELECT [codCliente], [nombreRazonSocial] FROM [CLIENTES]"></asp:SqlDataSource>
                        <asp:DropDownList ID="cbx_opcion" runat="server" Visible="false">
                            <asp:ListItem Value="N">NOMBRE</asp:ListItem>
                            <asp:ListItem Value="C">CEDULA/RUC</asp:ListItem>
                        </asp:DropDownList>
                    </div>

                    <div class="form-group" style="margin: 0;">
                        <label class="label-modern">Nº Proceso</label>
                        <asp:TextBox ID="txtFiltroProceso" runat="server" CssClass="input-modern-full" placeholder="Ej. 10243"></asp:TextBox>
                    </div>

                    <div id="filtroEstadoContainer" runat="server" class="form-group" style="margin: 0;">
                        <label class="label-modern">Estado de Proceso</label>
                        <asp:DropDownList ID="ddlFiltroEstado" runat="server" CssClass="input-modern-full" DataSourceID="sqlEstadoProcFiltro" DataTextField="descripcion" DataValueField="idEstadoProc" AppendDataBoundItems="true">
                            <asp:ListItem Value="0">-- Todos --</asp:ListItem>
                        </asp:DropDownList>
                    </div>

                    <div class="form-group" style="margin: 0;">
                        <label class="label-modern">Gestión tomada por</label>
                        <asp:DropDownList ID="ddlFiltroResponsable" runat="server" CssClass="input-modern-full" DataSourceID="SqlAsignacion" DataTextField="usu_nombre" DataValueField="usu_secuencial" AppendDataBoundItems="true">
                            <asp:ListItem Value="0">-- Todos --</asp:ListItem>
                        </asp:DropDownList>
                    </div>

                    <div class="form-group" style="margin: 0;">
                        <label class="label-modern">Servicio</label>
                        <asp:DropDownList ID="ddlFiltroServicio" runat="server" CssClass="input-modern-full" DataSourceID="sqlServicios" DataTextField="descripcion" DataValueField="idServicio" AppendDataBoundItems="true">
                            <asp:ListItem Value="0">-- Todos --</asp:ListItem>
                        </asp:DropDownList>
                    </div>

                    <div class="form-group" style="margin: 0;">
                        <label class="label-modern">Fecha Ingreso Desde</label>
                        <telerik:RadDatePicker ID="dtpFechaDesde" runat="server" Width="100%" RenderMode="Lightweight">
                            <DateInput DateFormat="dd/MM/yyyy" DisplayDateFormat="dd/MM/yyyy"></DateInput>
                        </telerik:RadDatePicker>
                    </div>

                    <div class="form-group" style="margin: 0;">
                        <label class="label-modern">Fecha Ingreso Hasta</label>
                        <telerik:RadDatePicker ID="dtpFechaHasta" runat="server" Width="100%" RenderMode="Lightweight">
                            <DateInput DateFormat="dd/MM/yyyy" DisplayDateFormat="dd/MM/yyyy"></DateInput>
                        </telerik:RadDatePicker>
                    </div>

                    <div style="grid-column: span 1; text-align: right; display: flex; gap: 10px; justify-content: flex-end;">
                        <asp:Button ID="btnLimpiarFiltros" runat="server" Text="Limpiar" CssClass="btn-modern btn-wait" OnClick="btnLimpiarFiltros_Click" CausesValidation="False" />
                        <asp:Button ID="btnConsultar" runat="server" Text="Consultar" CssClass="btn-modern btn-primary" OnClick="btnConsultar_Click" CausesValidation="False" />
                    </div>

                </div>
            </div>

            <details class="analysis-state-guide">
                <summary>Guía rápida de estados del servicio</summary>
                <div class="analysis-state-grid">
                    <span><strong>Pendiente:</strong> el servicio está en cola o espera continuar.</span>
                    <span><strong>Análisis:</strong> el trabajo se encuentra en revisión o ejecución del área de Análisis.</span>
                    <span><strong>Vendedor:</strong> requiere revisión o información del área Comercial.</span>
                    <span><strong>Servicio Cliente:</strong> requiere seguimiento del área de Servicio al Cliente.</span>
                    <span><strong>Baja Servicio:</strong> identifica una gestión de cancelación o baja.</span>
                    <span><strong>Pre finalizado:</strong> el trabajo terminó, pero aún necesita una revisión final.</span>
                    <span><strong>Finalizado:</strong> cierra el servicio y lo retira del flujo activo.</span>
                </div>
                <p class="analysis-state-note"><strong>Importante:</strong> aquí solo aparecen ventas listas para gestionar. Las finalizadas se ocultan por defecto y pueden consultarse con el filtro Estado de Proceso. Al abrir un servicio, la gestión queda reservada para ese analista hasta liberarla, devolverla o finalizarla.</p>
                <p class="analysis-state-note"><strong>Flujo:</strong> Análisis puede devolver el caso con una observación a Comercial o Servicio al Cliente. Al finalizar, Comercial recibe la notificación y comienza su plazo de cobro de 10 días.</p>
            </details>

            <div class="main-container-modern">
                <div class="flow-grid-shell">
                    <telerik:RadGrid ID="RadGrid1" runat="server" AllowPaging="True"
                        AllowSorting="True"
                        Culture="es-ES"
                        OnItemCommand="RadGrid1_ItemCommand" CssClass="modern-radgrid" Font-Size="Small" GridLines="None" RenderMode="Lightweight" 
                        OnPageIndexChanged="RadGrid1_PageIndexChanged" OnPageSizeChanged="RadGrid1_PageSizeChanged" OnSortCommand="RadGrid1_SortCommand"
                        OnNeedDataSource="RadGrid1_NeedDataSource" OnItemDataBound="RadGrid1_ItemDataBound">
                    <GroupingSettings CollapseAllTooltip="Collapse all groups" />
                    <MasterTableView DataKeyNames="COD" AutoGenerateColumns="False" HeaderStyle-Font-Bold="true" HeaderStyle-ForeColor="#475569">
                        <PagerStyle Mode="NextPrevAndNumeric" PageButtonCount="5"
                             AlwaysVisible="true"
                             PagerTextFormat="{4} página {0} de {1}, registros {2} al {3} de {5}" />
                        <NoRecordsTemplate>
                            <div class="management-return-note">No hay ventas pendientes para gestionar en esta bandeja.</div>
                        </NoRecordsTemplate>
                        <Columns>
                            <telerik:GridBoundColumn DataField="PROCESO" HeaderText="Nº PROCESO" SortExpression="PROCESO" UniqueName="PROCESO"></telerik:GridBoundColumn>
                            <telerik:GridBoundColumn DataField="VENDEDOR" HeaderText="VENDEDOR" SortExpression="VENDEDOR" UniqueName="VENDEDOR"></telerik:GridBoundColumn>
                            <telerik:GridBoundColumn DataField="ejecutivoCuenta" HeaderText="EJECUTIVO" SortExpression="ejecutivoCuenta" UniqueName="ejecutivoCuenta"></telerik:GridBoundColumn>
                            <telerik:GridBoundColumn DataField="fechaVenta" HeaderText="INGRESO" SortExpression="fechaVenta" UniqueName="fechaVenta"></telerik:GridBoundColumn>
                            <telerik:GridBoundColumn DataField="fechaEntrega" HeaderText="ENTREGA MÁX." SortExpression="fechaEntrega" UniqueName="fechaEntrega"></telerik:GridBoundColumn>
                            <telerik:GridBoundColumn DataField="DIASTRANSCURRIDOS" HeaderText="D. TRANS" SortExpression="DIASTRANSCURRIDOS" UniqueName="DIASTRANSCURRIDOS" Display="false"></telerik:GridBoundColumn>

                            <telerik:GridTemplateColumn DataField="FECHAANALISIS" HeaderText="FECHA ANALISIS" Display="false" UniqueName="FECHAANALISIS">
                                <ItemTemplate>
                                    <telerik:RadDatePicker ID="txtFechaAnalisis" runat="server" AutoPostBack="True" ToolTip='<%# DataBinder.Eval(Container, "DataItem.COD") %>' OnSelectedDateChanged="txtFechaAnalisis_SelectedDateChanged">
                                        <DateInput DateFormat="dd/MM/yyyy" DisplayDateFormat="dd/MM/yyyy"></DateInput>
                                    </telerik:RadDatePicker>
                                </ItemTemplate>
                            </telerik:GridTemplateColumn>

                            <telerik:GridBoundColumn DataField="COD" Display="false" UniqueName="COD"></telerik:GridBoundColumn>
                            <telerik:GridBoundColumn DataField="IDCLIENTE" HeaderText="COD" UniqueName="IDCLIENTE" Display="false"></telerik:GridBoundColumn>

                            <telerik:GridTemplateColumn DataField="CLIENTE" HeaderText="CLIENTE" SortExpression="CLIENTE" UniqueName="CLIENTE">
                                <ItemTemplate>
                                    <asp:Label ID="lblCliente" runat="server" Text='<%# DataBinder.Eval(Container, "DataItem.CLIENTE") %>' Style="font-weight: 600; color: #1e293b;"></asp:Label>
                                    <div>
                                        <asp:LinkButton ID="lnkClaves" runat="server" Font-Underline="false" CommandName="Claves" Style="color: darkgoldenrod; font-size: 14px">Ver claves...</asp:LinkButton>
                                    </div>
                                </ItemTemplate>
                            </telerik:GridTemplateColumn>

                            <telerik:GridTemplateColumn DataField="SERVICIO" HeaderText="SERVICIO" SortExpression="SERVICIO" UniqueName="SERVICIO">
                                <ItemTemplate>
                                    <asp:LinkButton ID="lnkServicio" runat="server" CommandName="Ingresar" CssClass="select-link" Font-Bold="true"><%# DataBinder.Eval(Container, "DataItem.SERVICIO") %></asp:LinkButton>
                                    <div>
                                        <asp:Label ID="lblBloqueoAnalista" runat="server" CssClass="analysis-lock-status"></asp:Label>
                                        <asp:LinkButton ID="btnLiberarGestion" runat="server" CommandName="LiberarGestion" CssClass="analysis-lock-release" Text="Liberar gestión" CausesValidation="False"></asp:LinkButton>
                                    </div>
                                    <div class="modern-container">
                                        <input type="checkbox" id='toggle-<%# Container.ItemIndex %>' class="toggle-checkbox">

                                        <label for='toggle-<%# Container.ItemIndex %>' class="label-trigger">
                                            <span style="color: darkgoldenrod">Ver especificaciones</span>
                                            <i style="color: darkgoldenrod" class="arrow-icon"></i>
                                        </label>

                                        <div class="content-panel">
                                            <div class="inner-content">
                                                <%# DataBinder.Eval(Container, "DataItem.ESPECIFICACIONES") %>
                                            </div>
                                        </div>
                                    </div>
                                </ItemTemplate>
                            </telerik:GridTemplateColumn>

                            <telerik:GridTemplateColumn DataField="PERIODO" HeaderText="PERIODO" UniqueName="PERIODO">
                                <ItemTemplate>
                                    <div style="font-size: 12px; line-height: 1.2; color: #64748b;">
                                        <asp:Label ID="lblAnioDesde" runat="server" Text="Desde:" Visible="false"></asp:Label>
                                        <asp:Label ID="lblAnio" runat="server" Text='<%# DataBinder.Eval(Container, "DataItem.anio") %>' Visible="false"></asp:Label>
                                        <asp:Label ID="lblMes" runat="server" Text='<%# DataBinder.Eval(Container, "DataItem.mes") %>' Visible="false"></asp:Label>
                                        <br />
                                        <asp:Label ID="lblAnioHasta" runat="server" Text="Hasta:" Visible="false"></asp:Label>
                                        <asp:Label ID="lblAnio2" runat="server" Text='<%# DataBinder.Eval(Container, "DataItem.anioHasta") %>' Visible="false"></asp:Label>
                                        <asp:Label ID="lblMes2" runat="server" Text='<%# DataBinder.Eval(Container, "DataItem.mesHasta") %>' Visible="false"></asp:Label>
                                    </div>
                                </ItemTemplate>
                            </telerik:GridTemplateColumn>

                            <telerik:GridBoundColumn DataField="DETALLE" HeaderText="DETALLE" UniqueName="DETALLE"></telerik:GridBoundColumn>

                            <telerik:GridTemplateColumn DataField="ESTADOPROC" HeaderText="ESTADO" UniqueName="ESTADOPROC">
                                <HeaderStyle Width="155px" />
                                <ItemStyle Width="155px" />
                                <ItemTemplate>
                                    <asp:DropDownList ID="ddlEstadoProc" runat="server" DataSourceID="sqlEstadoProc" DataTextField="descripcion" DataValueField="idEstadoProc" AutoPostBack="true" OnSelectedIndexChanged="ddlEstadoProc_SelectedIndexChanged" CssClass="grid-select flow-control-select" Visible='<%# !EsRegistroCotizacion(Eval("ESTADOREGISTRO")) %>'></asp:DropDownList>
                                    <asp:Label ID="lblEstadoRegistroCotizacion" runat="server" CssClass="quote-process-badge" Text="COTIZACIÓN" Visible='<%# EsRegistroCotizacion(Eval("ESTADOREGISTRO")) %>' ToolTip="La venta se crea desde el repositorio cuando el cliente acepta la cotización."></asp:Label>
                                </ItemTemplate>
                            </telerik:GridTemplateColumn>

                            <telerik:GridBoundColumn DataField="ESPECIFICACIONES" HeaderText="ESPECIFICACIONES" UniqueName="ESPECIFICACIONES" Display="false"></telerik:GridBoundColumn>
                            <telerik:GridBoundColumn DataField="OBSERVACION" HeaderText="OBSERVACIONES" UniqueName="OBSERVACION" Display="false"></telerik:GridBoundColumn>

                            <telerik:GridTemplateColumn DataField="RESPONSABLE" Display="false" UniqueName="RESPONSABLE">
                                <ItemTemplate>
                                    <asp:DropDownList ID="ddlNovedades" runat="server" DataSourceID="SqlAsignacion" DataTextField="usu_nombre" DataValueField="usu_secuencial" OnSelectedIndexChanged="ddlNovedades_SelectedIndexChanged" AutoPostBack="true"></asp:DropDownList>
                                </ItemTemplate>
                            </telerik:GridTemplateColumn>

                            <telerik:GridButtonColumn ButtonType="ImageButton" CommandName="Editar" Display="false" ImageUrl="~/imagenes/GRABAR.png" UniqueName="Editar"></telerik:GridButtonColumn>

                            <telerik:GridBoundColumn DataField="Id" Display="false" UniqueName="Id"></telerik:GridBoundColumn>
                            <telerik:GridBoundColumn DataField="IdServicio" Display="false" UniqueName="IdServicio"></telerik:GridBoundColumn>
                            <telerik:GridBoundColumn DataField="asignacionUsuario" Display="false" UniqueName="asignacionUsuario"></telerik:GridBoundColumn>
                            <telerik:GridBoundColumn DataField="asignacionNovedades" Display="false" UniqueName="asignacionNovedades"></telerik:GridBoundColumn>
                            <telerik:GridBoundColumn DataField="estadoProceso" Display="false" UniqueName="estadoProceso"></telerik:GridBoundColumn>
                            <telerik:GridBoundColumn DataField="fechaObsAnalisis" Display="false" UniqueName="fechaObsAnalisis"></telerik:GridBoundColumn>
                            <telerik:GridBoundColumn DataField="ESTADOREGISTRO" Display="false" UniqueName="ESTADOREGISTRO"></telerik:GridBoundColumn>
                            <telerik:GridBoundColumn DataField="ESTADOAPROBACION" Display="false" UniqueName="ESTADOAPROBACION"></telerik:GridBoundColumn>
                            <telerik:GridBoundColumn DataField="APROBACIONREGISTRO" Display="false" UniqueName="APROBACIONREGISTRO"></telerik:GridBoundColumn>
                            <telerik:GridBoundColumn DataField="VENDIDO" Display="false" UniqueName="VENDIDO"></telerik:GridBoundColumn>
                            <telerik:GridBoundColumn DataField="NUMCOTIZACION" Display="false" UniqueName="NUMCOTIZACION"></telerik:GridBoundColumn>

                            <telerik:GridTemplateColumn HeaderText="ESTADO VENTA" UniqueName="aprobacionCotizacion">
                                <ItemTemplate>
                                    <asp:Label ID="lblEstadoAprobacionVenta" runat="server"
                                        Text='<%# TextoEstadoAprobacionVenta(Eval("ESTADOAPROBACION")) %>'
                                        CssClass='<%# CssDecisionCotizacion(Eval("ESTADOAPROBACION")) %>'></asp:Label>
                                </ItemTemplate>
                            </telerik:GridTemplateColumn>

                            <telerik:GridTemplateColumn DataField="envio" HeaderText="MENSAJE" Display="false" UniqueName="envio">
                                <ItemTemplate>
                                    <asp:LinkButton ID="txtObsAnalisis" runat="server" Text='<%# DataBinder.Eval(Container, "DataItem.MENSAJE") %>' CommandName="mensajes" Style="color: #64748b;"></asp:LinkButton>
                                </ItemTemplate>
                            </telerik:GridTemplateColumn>

                            <telerik:GridBoundColumn DataField="fechaMensajeEnvio" HeaderText="F. ENVÍO" UniqueName="fechaMensajeEnvio" Display="false"></telerik:GridBoundColumn>
                            <telerik:GridBoundColumn DataField="MENSAJERECEPTOR" HeaderText="RESPUESTA" UniqueName="MENSAJERECEPTOR" Display="false"></telerik:GridBoundColumn>
                            <telerik:GridBoundColumn DataField="fechaMensajeReceptor" HeaderText="F. RECP." UniqueName="fechaMensajeReceptor" Display="false"></telerik:GridBoundColumn>

                            <telerik:GridTemplateColumn UniqueName="btnMensaje" HeaderText="COMENTARIOS" Display="false">
                                <ItemTemplate>
                                    <asp:Button ID="Button1" runat="server" Text="Enviar" CommandName="MensajeEmisor" CssClass="btn-modern btn-primary" Style="padding: 4px 8px;" />
                                </ItemTemplate>
                            </telerik:GridTemplateColumn>

                            <telerik:GridTemplateColumn DataField="SOLICITUDGESTION" HeaderText="SOLICITUD DE ANÁLISIS" UniqueName="SOLICITUDGESTION">
                                <ItemTemplate>
                                    <div class="management-request">
                                        <%# Server.HtmlEncode(Convert.ToString(Eval("SOLICITUDGESTION"))) %>
                                        <span class="management-request-date"><%# Eval("fechaObsAnalisis", "{0:dd/MM/yyyy HH:mm}") %></span>
                                    </div>
                                </ItemTemplate>
                            </telerik:GridTemplateColumn>

                            <telerik:GridTemplateColumn HeaderText="GESTIÓN / RESPUESTA" UniqueName="devolucionGestion">
                                <ItemTemplate>
                                    <asp:TextBox ID="txtGestionRetorno" runat="server" TextMode="MultiLine" Rows="2" CssClass="grid-select management-response-input" placeholder="Observación o respuesta"></asp:TextBox>
                                    <div class="quote-approval-actions" runat="server" visible='<%# PuedeDevolverDesdeAnalisis(Eval("estadoProceso")) %>'>
                                        <asp:LinkButton ID="btnDevolverComercial" runat="server" CommandName="DevolverComercial" CssClass="quote-approval-action reject">Comercial</asp:LinkButton>
                                        <asp:LinkButton ID="btnDevolverServicio" runat="server" CommandName="DevolverServicioCliente" CssClass="quote-approval-action reject">Servicio cliente</asp:LinkButton>
                                    </div>
                                    <asp:LinkButton ID="btnRetornarAnalisis" runat="server" CommandName="RetornarAnalisis" CssClass="quote-approval-action approve management-return-action" Visible='<%# PuedeRetornarAAnalisis(Eval("estadoProceso")) %>'>Retornar a Análisis</asp:LinkButton>
                                </ItemTemplate>
                            </telerik:GridTemplateColumn>

                            <telerik:GridTemplateColumn DataField="ASIGNACION" HeaderText="ASIGNACIÓN" UniqueName="ASIGNACION">
                                <HeaderStyle Width="190px" />
                                <ItemStyle Width="190px" />
                                <ItemTemplate>
                                    <asp:DropDownList ID="ddlAsignacion" runat="server" DataSourceID="SqlAsignacion" DataTextField="usu_nombre" DataValueField="usu_secuencial" OnSelectedIndexChanged="ddlAsignacion_SelectedIndexChanged" AutoPostBack="true" CssClass="grid-select flow-control-select flow-assignment-select"></asp:DropDownList>
                                </ItemTemplate>
                            </telerik:GridTemplateColumn>

                            <telerik:GridBoundColumn DataField="idEjecutivoCuenta" Display="false" UniqueName="idEjecutivoCuenta"></telerik:GridBoundColumn>
                            <telerik:GridButtonColumn ButtonType="LinkButton" CommandName="tramite" Text="Trámite" HeaderStyle-Width="60px" UniqueName="tramiteCol">
                                <HeaderStyle Width="60px" />
                            </telerik:GridButtonColumn>
                        </Columns>
                        <HeaderStyle Font-Bold="True" ForeColor="#475569" />
                    </MasterTableView>
                    <HeaderStyle BackColor="#f8fafc" Height="40px" />
                    <ItemStyle Height="45px" />
                    <FilterMenu RenderMode="Lightweight">
                    </FilterMenu>
                    <HeaderContextMenu RenderMode="Lightweight">
                    </HeaderContextMenu>
                    </telerik:RadGrid>
                </div>

            </div>

            <%-- Resto del código (DataSources, Windows y Script) exactamente igual a tu actualización --%>
        </div>

        <telerik:RadWindow ID="RadWindow1" runat="server" Width="800px" Height="700px" Modal="true" RenderMode="Lightweight" Title="Redactar Mensaje">
            <ContentTemplate>
                <div class="window-content-wrapper" style="padding: 20px;">
                    <h3 style="color: #334155; border-left: 4px solid #4B6D80; padding-left: 10px; margin-bottom: 20px; font-size: 1.1rem; font-weight: bold;">REDACTAR NUEVO MENSAJE MULTI-ÁREA
                    </h3>

                    <div style="background-color: #ffffff; border: 1px solid #e2e8f0; border-radius: 8px; overflow: hidden; box-shadow: 0 2px 4px rgba(0,0,0,0.02);">

                        <div style="padding: 15px; background-color: #f8fafc; border-bottom: 1px solid #e2e8f0;">
                            <span style="display: block; font-weight: 700; color: #64748b; font-size: 0.85rem; margin-bottom: 10px;">PARA (Seleccione una o varias áreas):</span>

                            <div style="max-height: 120px; overflow-y: auto; background: #ffffff; border: 1px solid #e2e8f0; border-radius: 6px; padding: 10px;">
                                <div class="multiselect-container">
                                    <div class="select-box" onclick="toggleCheckboxArea()">
                                        <span id="selectedText">Seleccionar usuarios...</span>
                                        <div class="over-select"></div>
                                    </div>

                                    <div id="checkboxesArea" class="checkboxes-wrapper">
                                        <asp:CheckBoxList ID="chkAreasDestino" runat="server"
                                            RepeatColumns="1"
                                            RepeatDirection="Vertical"
                                            Width="100%"
                                            CssClass="text-help custom-cbl"
                                            Style="font-size: 11px; color: #334155;"
                                            DataSourceID="SqlDataAreas"
                                            DataTextField="usu_nombre"
                                            DataValueField="usu_secuencial">
                                        </asp:CheckBoxList>
                                    </div>
                                </div>
                                <asp:SqlDataSource ID="SqlDataAreas" runat="server" ConnectionString="<%$ ConnectionStrings:DB_9AE444_facturacionAvConnectionString %>" SelectCommand="SELECT [usu_secuencial], [usu_nombre] FROM [USUARIO] WHERE ([usu_estado] = 'A') ORDER BY [usu_nombre]">
                                    <%-- <SelectParameters>
                                        <asp:Parameter DefaultValue="true" Name="estado" Type="Boolean" />
                                    </SelectParameters>--%>
                                </asp:SqlDataSource>
                            </div>
                        </div>

                        <div style="padding: 10px 15px; border-bottom: 1px solid #f1f5f9; display: flex; align-items: center;">
                            <span style="width: 65px; font-weight: 700; color: #64748b; font-size: 0.85rem;">ASUNTO:</span>
                            <asp:TextBox ID="txtAsunto" runat="server" CssClass="input-modern" Width="100%" placeholder="Indique el motivo del mensaje..." Style="border: none; background: transparent; font-weight: 600;"></asp:TextBox>
                        </div>

                        <div style="padding: 15px;">
                            <asp:Label ID="lblIndexGrid" runat="server" Visible="false"></asp:Label>
                            <asp:TextBox ID="txtEnvio" runat="server" TextMode="MultiLine" Height="180px" Width="100%"
                                CssClass="grid-textarea-light"
                                Style="border: none; outline: none; font-size: 14px; line-height: 1.5; resize: none;"
                                placeholder="Escriba aquí su mensaje detallado...">
                            </asp:TextBox>
                        </div>

                        <div class="modal-footer-actions" style="background-color: #f8fafc; margin-top: 0; border-top: 1px solid #e2e8f0; display: flex; justify-content: space-between; align-items: center;">
                            <div style="font-size: 11px; color: #94a3b8;">
                                <i class="fa fa-info-circle"></i>Se enviará una copia a cada área seleccionada.
                            </div>
                            <div>
                                <asp:Label ID="lblIdMensaje" runat="server" Visible="False"></asp:Label>
                                <asp:Button ID="Button1" runat="server" Text="Enviar Mensaje" OnClick="Button1_Click" CssClass="btn-modern btn-flow" Style="padding: 8px 30px;" />
                            </div>
                        </div>
                    </div>
                </div>
            </ContentTemplate>
        </telerik:RadWindow>

        <telerik:RadWindow ID="RadWindow2" runat="server" Width="800px" Height="500px" Modal="true" RenderMode="Lightweight" Title="Historial de Mensajes">
            <ContentTemplate>
                <div class="window-content-wrapper" style="padding: 20px;">
                    <h3 style="color: #334155; border-left: 4px solid #4B6D80; padding-left: 10px; margin-bottom: 15px; font-size: 1.1rem; font-weight: bold;">HISTORIAL DE MENSAJES</h3>

                    <telerik:RadGrid ID="rdgMensajes" runat="server" RenderMode="Lightweight" CssClass="modern-radgrid" GridLines="None">
                        <MasterTableView DataKeyNames="sec" AutoGenerateColumns="False">
                            <Columns>
                                <telerik:GridBoundColumn DataField="sec" Display="false" UniqueName="sec"></telerik:GridBoundColumn>
                                <telerik:GridBoundColumn DataField="fechaEmisor" HeaderText="Fecha Envío" UniqueName="fechaEmisor"></telerik:GridBoundColumn>
                                <telerik:GridBoundColumn DataField="mensajeEmisor" HeaderText="Mensaje Enviado" UniqueName="mensajeEmisor"></telerik:GridBoundColumn>
                                <telerik:GridBoundColumn DataField="fechareceptor" HeaderText="Fecha Respuesta" UniqueName="fechareceptor"></telerik:GridBoundColumn>
                                <telerik:GridBoundColumn DataField="mensajeReceptor" HeaderText="Respuesta" UniqueName="mensajeReceptor"></telerik:GridBoundColumn>
                            </Columns>
                        </MasterTableView>
                    </telerik:RadGrid>

                    <div class="modal-footer-actions" style="text-align: right; margin-top: 15px;">
                        <asp:Button ID="Button2" runat="server" Text="Nuevo Mensaje" OnClick="Button1_Click" CssClass="btn-modern btn-update" />
                    </div>
                </div>
            </ContentTemplate>
        </telerik:RadWindow>

        <telerik:RadWindow ID="RadWindow3" runat="server" Width="800px" Height="500px" Modal="true" RenderMode="Lightweight" Title="Credenciales de Cliente">
            <ContentTemplate>
                <div class="window-content-wrapper" style="padding: 20px;">
                    <h3 style="color: #334155; border-left: 4px solid #f59e0b; padding-left: 10px; margin-bottom: 15px; font-size: 1.1rem; font-weight: bold;">CLAVES DE ACCESO</h3>

                    <telerik:RadGrid ID="rdgClaves" runat="server" RenderMode="Lightweight" CssClass="modern-radgrid" GridLines="None">
                        <MasterTableView DataKeyNames="sec" AutoGenerateColumns="False">
                            <Columns>
                                <telerik:GridBoundColumn DataField="sec" Display="false" UniqueName="sec"></telerik:GridBoundColumn>
                                <telerik:GridBoundColumn DataField="Institucion" HeaderText="Institución" UniqueName="Institucion"></telerik:GridBoundColumn>
                                <telerik:GridBoundColumn DataField="NombreUsuario" HeaderText="Usuario" UniqueName="NombreUsuario"></telerik:GridBoundColumn>

                                <telerik:GridTemplateColumn HeaderText="Contraseña" UniqueName="Password">
                                    <ItemTemplate>
                                        <div style="display: flex; align-items: center; gap: 8px;">
                                            <span class="password-text" style="-webkit-text-security: disc;"><%# Eval("Password") %></span>

                                            <asp:LinkButton ID="btnToggle" runat="server"
                                                OnClientClick="togglePassword(this); return false;"
                                                Style="text-decoration: none; font-size: 1.1rem;">
                                        👁️
                                            </asp:LinkButton>

                                            <button type="button" class="btn-modern"
                                                onclick="copyToClipboard('<%# Eval("Password") %>', this); return false;"
                                                style="padding: 2px 8px; font-size: 0.75rem; background: #f1f5f9; color: #64748b; border: 1px solid #e2e8f0; cursor: pointer;">
                                                📋 Copiar
                                            </button>
                                        </div>
                                    </ItemTemplate>
                                </telerik:GridTemplateColumn>
                            </Columns>
                        </MasterTableView>
                    </telerik:RadGrid>
                </div>
            </ContentTemplate>
        </telerik:RadWindow>

        <%-- Script y DataSources se mantienen igual --%>
        <asp:SqlDataSource ID="SqlAsignacion" runat="server" ConnectionString="<%$ ConnectionStrings:DB_9AE444_facturacionAvConnectionString %>" SelectCommand="SELECT [usu_secuencial], [usu_nombre] FROM [Usuario] where usu_estado = 'A' and tipoUsuario in(10, 4)"></asp:SqlDataSource>
        <asp:SqlDataSource ID="sqlEstadoProc" runat="server" ConnectionString="<%$ ConnectionStrings:DB_9AE444_facturacionAvConnectionString %>" SelectCommand="SELECT [idEstadoProc], [descripcion] FROM [gtestadoproceso] WHERE estado = 'true' AND UPPER(LTRIM(RTRIM(descripcion))) IN ('ANALISIS','FINALIZADO','PENDIENTE') ORDER BY idEstadoProc"></asp:SqlDataSource>
        <asp:SqlDataSource ID="sqlEstadoProcFiltro" runat="server" ConnectionString="<%$ ConnectionStrings:DB_9AE444_facturacionAvConnectionString %>" SelectCommand="SELECT [idEstadoProc], [descripcion] FROM [gtestadoproceso] WHERE estado = 'true' AND UPPER(LTRIM(RTRIM(descripcion))) IN ('ANALISIS','FINALIZADO','PENDIENTE') ORDER BY idEstadoProc"></asp:SqlDataSource>
        <asp:SqlDataSource ID="sqlServicios" runat="server" ConnectionString="<%$ ConnectionStrings:DB_9AE444_facturacionAvConnectionString %>" SelectCommand="SELECT [idServicio], [descripcion] FROM [GTSERVICIOS] ORDER BY [descripcion]"></asp:SqlDataSource>

        <script>
            function togglePassword(btn) {
                var container = btn.parentElement;
                var span = container.querySelector('.password-text');
                if (span.style.webkitTextSecurity === 'disc') {
                    span.style.webkitTextSecurity = 'none';
                    btn.innerHTML = '🙈';
                } else {
                    span.style.webkitTextSecurity = 'disc';
                    btn.innerHTML = '👁️';
                }
            }

            function copyToClipboard(text, btn) {
                navigator.clipboard.writeText(text).then(function () {
                    var originalText = btn.innerHTML;
                    btn.innerHTML = "✅ ¡Copiado!";
                    btn.style.color = "#10b981";
                    setTimeout(function () {
                        btn.innerHTML = originalText;
                        btn.style.color = "#64748b";
                    }, 2000);
                }).catch(function (err) {
                    console.error('Error al copiar: ', err);
                });
            }


        </script>
    </telerik:RadAjaxPanel>
    <script>
        function toggleAccordion() {
            const item = document.querySelector('.accordion-item');
            item.classList.toggle('active');
        }
    </script>
</asp:Content>
