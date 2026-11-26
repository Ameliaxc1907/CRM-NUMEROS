<%@ Page Title="" Language="C#" MasterPageFile="~/Site1.Master" AutoEventWireup="true" CodeBehind="Renta1.aspx.cs" Inherits="AspxMvc.GestionTributaria.Renta1" %>

<%@ Register Src="~/Controls/BorradoresDeclaracionPanel.ascx" TagPrefix="uc" TagName="BorradoresDeclaracion" %>
<asp:Content ID="Content1" ContentPlaceHolderID="head" runat="server">

    <script>
        function mostrarOcultarDiv1() {
            let seleccion = document.getElementById("ContentPlaceHolder1_ddl784").value;
            let div = document.getElementById("miDiv1");

            if (seleccion === "Persona con discapacidad") {
                div.style.display = "none";  // Mostrar el div
            } else {
                div.style.display = "block";   // Ocultar el div
            }
        }
    </script>
    <script>
        function mostrarOcultarDiv() {

            let seleccion = document.getElementById("ContentPlaceHolder1_opciones").value;
            let div = document.getElementById("miDiv");

            if (seleccion === "SI") {
                div.style.display = "block";  // Mostrar el div
            } else {
                div.style.display = "none";   // Ocultar el div
            }
        }
    </script>
    <script>
        function toggleActividadEconomica() {
            var pnl = document.getElementById("pnlActividadEconomica");
            var btn = document.getElementById("btnToggleActividad");
            if (!pnl || !btn) return;
            if (pnl.style.display === "none" || pnl.style.display === "") {
                pnl.style.display = "block";
                btn.innerText = "Ocultar actividad econ\u00f3mica";
            } else {
                pnl.style.display = "none";
                btn.innerText = "Mostrar actividad econ\u00f3mica";
            }
        }
    </script>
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
            max-width: 1200px;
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
            background: #e8f2ff;
            color: #1e527a;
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
    </style>
    <style>
        .medical-container {
            display: flex !important;
            flex-direction: column !important;
            align-items: stretch !important;
            gap: 14px !important;
            background-color: #f8f9fa;
            padding: 0 0 18px;
            font-family: 'Segoe UI', Tahoma, Geneva, Verdana, sans-serif;
        }

        .section-tabs-wrap {
            position: sticky !important;
            top: 0 !important;
            z-index: 1000 !important;
            background: #f8f9fa !important;
            padding-top: 4px !important;
            padding-bottom: 4px !important;
            width: 100%;
            min-width: 0;
        }

        .section-top-tabs,
        .section-top-tabs.RadTabStrip {
            width: 100% !important;
            border: 1px solid #d5e0ea !important;
            border-radius: 8px !important;
            background: #ffffff !important;
            box-shadow: 0 8px 22px rgba(13, 37, 56, 0.07);
            padding: 8px !important;
            box-sizing: border-box;
        }

        .section-top-tabs .rtsLevel,
        .section-top-tabs .rtsUL {
            width: 100% !important;
            background: transparent !important;
            border: 0 !important;
        }

        .section-top-tabs .rtsUL {
            display: flex !important;
            flex-wrap: wrap !important;
            gap: 8px !important;
        }

        .section-top-tabs .rtsLI {
            flex: 0 1 170px !important;
            margin: 0 !important;
        }

        .section-top-tabs .rtsLink {
            display: flex !important;
            align-items: center !important;
            justify-content: center !important;
            width: 100% !important;
            min-height: 40px !important;
            margin: 0 !important;
            border: 1px solid #d6e3ec !important;
            border-radius: 7px !important;
            background: #f7fafc !important;
            color: #334155 !important;
            box-shadow: none !important;
            transition: background 0.15s ease, border-color 0.15s ease, color 0.15s ease;
        }

        .section-top-tabs .rtsTxt {
            display: block !important;
            padding: 0 12px !important;
            color: inherit !important;
            font-size: 12px !important;
            font-weight: 850 !important;
            letter-spacing: 0;
            text-align: center;
            text-transform: uppercase;
            white-space: nowrap;
        }

        .section-top-tabs .rtsSelected .rtsLink,
        .section-top-tabs .rtsLink:hover {
            border-color: #125b7c !important;
            background: #125b7c !important;
            color: #ffffff !important;
        }
        /* ====== MULTIPAGE (DERECHA) ====== */
        .innerMultiPage {
            flex-grow: 1 !important;
            background: #ffffff !important;
            border: 2px solid #3498db !important;
            border-radius: 0 15px 15px 15px !important;
            min-height: 80vh;
            padding: 20px;
            box-shadow: 5px 5px 20px rgba(0,0,0,0.05);
        }

        .RadPageView {
            overflow: visible !important;
        }

        /* Contenedor del iframe */
        .iframe-wrapper {
            width: 100%;
            overflow: visible !important;
        }

        iframe {
            width: 100%;
            height: 80vh;
            border: none;
            overflow: auto;
        }
    </style>
    <style>
        /* 1. QUITAMOS EL SCROLL DEL NAVEGADOR (El de más afuera) */
        html, body {
            overflow: auto !important;
            min-height: 100%;
            margin: 0;
        }

        /* 2. AJUSTE DEL CONTENEDOR PRINCIPAL */
        .medical-container {
            display: flex !important;
            flex-direction: column !important;
            gap: 14px !important;
            min-height: calc(100vh - 120px) !important;
            overflow: visible !important;
            padding: 0 0 18px !important;
            box-sizing: border-box;
        }

        /* 3. EL ÚNICO SCROLL (Contenedor de la derecha) */
        .iframe-scroll-container {
            flex: 1 !important;
            width: 100% !important;
            min-width: 0 !important;
            height: calc(100vh - 235px) !important; /* Pantalla menos cabecera fija y tabs */
            overflow-y: auto !important; /* AQUÍ está tu único scroll */
            overflow-x: hidden;
            border: 1px solid #d5e0ea;
            border-top: 4px solid #125b7c;
            border-radius: 8px;
            background: #fff;
            position: relative;
        }

        /* 4. ELIMINAMOS EL SCROLL DEL IFRAME Y DEL MULTIPAGE */
        /* Forzamos que el contenido interno sea muy largo para que el scroll de arriba lo maneje */
        .fixed-page-height {
            height: 3000px !important; /* Si tus páginas son muy largas, sube este valor */
            width: 100% !important;
            overflow: hidden !important;
        }

        /* Matamos el scroll del iframe que Telerik inyecta */
        .innerMultiPage iframe,
        .RadPageView iframe {
            height: 100% !important;
            width: 100% !important;
            overflow: hidden !important; /* Bloquea el scroll interno del iframe */
            border: none !important;
        }

        /* Aseguramos que Telerik no cree scrolls intermedios */
        .RadMultiPage, .rmpView {
            overflow: hidden !important;
        }

        /* =========================================================
           ESTILOS ACTIVIDAD ECONOMICA EN INICIO
           ========================================================= */
        .card-actividad-economica {
            background: #ffffff;
            border: 1px solid #d5e0ea;
            border-radius: 8px;
            box-shadow: 0 2px 8px rgba(18, 91, 124, 0.06);
            margin: 6px 0 16px 0;
            overflow: hidden;
        }

        .card-actividad-header {
            display: flex;
            justify-content: space-between;
            align-items: center;
            padding: 10px 18px;
            background: #ffffff;
            gap: 12px;
            flex-wrap: wrap;
        }

        .card-actividad-title-wrap {
            display: flex;
            align-items: center;
            gap: 10px;
        }

        .badge-actividad {
            background: #eaf3f8;
            color: #125b7c;
            border-radius: 6px;
            padding: 4px 10px;
            font-size: 0.75rem;
            font-weight: 700;
            text-transform: uppercase;
            letter-spacing: 0.05em;
        }

        .card-actividad-title {
            color: #1e293b;
            font-size: 0.85rem;
            font-weight: 700;
            text-transform: uppercase;
            letter-spacing: 0.03em;
        }

        .btn-actividad-toggle {
            background-color: #125b7c;
            color: #ffffff;
            border: 1px solid #0e4863;
            border-radius: 6px;
            padding: 7px 18px;
            font-size: 0.82rem;
            font-weight: 700;
            cursor: pointer;
            letter-spacing: 0.03em;
            transition: all 0.2s ease;
            box-shadow: 0 2px 5px rgba(18, 91, 124, 0.18);
        }

        .btn-actividad-toggle:hover {
            background-color: #0e4863;
            box-shadow: 0 4px 10px rgba(18, 91, 124, 0.28);
            transform: translateY(-1px);
        }

        .card-actividad-body {
            padding: 14px 18px 16px;
            background: #f8fafc;
            border-top: 1px solid #e2e8f0;
        }

        .actividad-content-box {
            background: #ffffff;
            border: 1px solid #cbd5e1;
            border-left: 4px solid #125b7c;
            border-radius: 6px;
            padding: 12px 16px;
            font-size: 0.9rem;
            line-height: 1.5;
            color: #1e293b;
            word-break: break-word;
        }

        .actividad-economica-texto {
            color: #0f172a;
            font-weight: 600;
        }

        .actividad-economica-vacia {
            color: #64748b;
            font-style: italic;
            font-weight: 500;
        }
    </style>
</asp:Content>
<asp:Content ID="Content2" ContentPlaceHolderID="MainContent" runat="server">
    <telerik:RadAjaxLoadingPanel ID="RadAjaxLoadingPanel1" runat="server" Skin="Default"></telerik:RadAjaxLoadingPanel>
    <div style="height: 12px"></div>
    <div class="medical-container">
        <div class="section-tabs-wrap">
            <div class="client-fixed-header-bar" style="display: flex; flex-wrap: wrap; gap: 8px; justify-content: space-between; align-items: center; background: #ffffff; border: 1px solid #d5e0ea; border-left: 5px solid #125b7c; border-radius: 8px; padding: 10px 18px; margin-bottom: 10px; box-shadow: 0 4px 14px rgba(18,91,124,0.08);">
                <div style="display: flex; align-items: center; gap: 12px;">
                    <span style="background: #eaf3f8; color: #125b7c; border-radius: 6px; padding: 4px 10px; font-size: 0.75rem; font-weight: 700; text-transform: uppercase; letter-spacing: 0.05em;">
                        CLIENTE SELECCIONADO
                    </span>
                    <h2 style="margin: 0; color: #0f172a; font-size: 1.25rem; font-weight: 800; font-family: 'Segoe UI', Tahoma, Geneva, Verdana, sans-serif;">
                        <asp:Label ID="lblNombreHeader" runat="server"></asp:Label>
                    </h2>
                </div>
                <div style="display: flex; flex-wrap: wrap; align-items: center; gap: 8px;">
                    <span style="color: #64748b; font-size: 0.8rem; font-weight: 600; text-transform: uppercase;">SERVICIO:</span>
                    <span style="color: #125b7c; font-size: 0.95rem; font-weight: 700;">DECLARACIÓN RENTA</span>
                    <uc:BorradoresDeclaracion ID="panelBorradoresDeclaracion" runat="server" DesdeAnalisis="true" />
                </div>
            </div>
            <telerik:RadTabStrip RenderMode="Lightweight" runat="server" ID="RadTabStrip1"
                MultiPageID="paginas" Skin="Bootstrap" SelectedIndex="1"
                CausesValidation="False" OnTabClick="RadTabStrip1_TabClick1"
                Orientation="HorizontalTop" Width="100%" CssClass="section-top-tabs">
                <Tabs>
                    <telerik:RadTab Height="40px" Text="INICIO" Width="170px" Selected="True"></telerik:RadTab>
                    <telerik:RadTab Text="VENTAS/GASTOS" Width="170px" Height="40px"></telerik:RadTab>
                    <telerik:RadTab Text="DECLARACIÓN" Width="170px" Height="40px"></telerik:RadTab>
                    <telerik:RadTab Text="REPORTES" Width="170px" Height="40px"></telerik:RadTab>
                </Tabs>
            </telerik:RadTabStrip>
        </div>
        <div class="iframe-scroll-container">
            <telerik:RadMultiPage runat="server" ID="paginas" CssClass="innerMultiPage" SelectedIndex="0">
                <telerik:RadPageView ID="INICIO" runat="server" CssClass="fixed-page-height" Selected="true">

                    <telerik:RadAjaxPanel ID="RadAjaxPanel1" runat="server" Width="100%" LoadingPanelID="RadAjaxLoadingPanel1">
                        <div class="main-container-modern">
                            <div class="header-minimalist" style="display: none;">
                                <div class="header-content">
                                    <span class="header-subtitle">Gestión de Servicio</span>
                                    <h1 class="main-title">
                                        <asp:Label ID="lblServicio" runat="server"></asp:Label>
                                    </h1>
                                    <div class="status-badge">Configuración de Requerimientos</div>
                                </div>
                            </div>

                            <div class="main-card-service" style="display: none;">
                                <div class="section-header-modern">
                                    <h3>DATOS DEL CLIENTE</h3>
                                </div>
                                <div class="service-grid-layout">
                                    <div>
                                        <label class="label-modern">Cliente Seleccionado:</label>
                                        <div style="display: flex; align-items: center; gap: 10px;">
                                            <h2 class="main-title" style="font-size: 1.5rem;">
                                                <asp:Label ID="lblNombre" runat="server"></asp:Label>
                                            </h2>
                                            <asp:Label ID="lblIdCli" runat="server" Visible="False"></asp:Label>
                                            <asp:Label ID="lblIdServicio" runat="server" Visible="False"></asp:Label>
                                            <asp:Label ID="lblIdMovimiento" runat="server" Visible="false"></asp:Label>
                                            <asp:Label ID="lblAnio" runat="server" Visible="False"></asp:Label>
                                        </div>
                                    </div>
                                    <div>
                                        <asp:DropDownList ID="cbx_opcion" runat="server" AutoPostBack="True" CssClass="input-modern-full" Visible="False">
                                            <asp:ListItem Value="N">NOMBRE</asp:ListItem>
                                            <asp:ListItem Value="C">CEDULA/RUC</asp:ListItem>
                                        </asp:DropDownList>
                                        <telerik:RadAutoCompleteBox ID="txtNombreC" runat="server" Culture="es-ES" DataSourceID="SqlDataSource1" DataTextField="nombreRazonSocial" DataValueField="codCliente" EmptyMessage="Seleccione Cliente" OnDataSourceSelect="txtNombreC_DataSourceSelect1" OnEntryAdded="txtNombreC_EntryAdded1" Visible="False" Width="100%"></telerik:RadAutoCompleteBox>
                                        <asp:SqlDataSource ID="SqlDataSource1" runat="server" ConnectionString="<%$ ConnectionStrings:DB_9AE444_facturacionAvConnectionString %>" SelectCommand="SELECT [codCliente], [nombreRazonSocial] FROM [CLIENTES]"></asp:SqlDataSource>
                                    </div>
                                </div>
                            </div>

                            <!-- BLOQUE ACTIVIDAD ECONOMICA (SOLO EN INICIO) -->
                            <div class="card-actividad-economica">
                                <div class="card-actividad-header">
                                    <div class="card-actividad-title-wrap">
                                        <span class="badge-actividad">Perfil del Contribuyente</span>
                                        <span class="card-actividad-title">Actividad Econ&oacute;mica Registrada</span>
                                    </div>
                                    <button type="button" id="btnToggleActividad" class="btn-actividad-toggle" onclick="toggleActividadEconomica();">
                                        Mostrar actividad econ&oacute;mica
                                    </button>
                                </div>
                                <div id="pnlActividadEconomica" class="card-actividad-body" style="display: none;">
                                    <label class="label-modern" style="margin-bottom: 6px; color: #475569;">Actividad Econ&oacute;mica Registrada en el Perfil del Cliente:</label>
                                    <div class="actividad-content-box">
                                        <asp:Label ID="lblActividadEconomica" runat="server"></asp:Label>
                                    </div>
                                </div>
                            </div>

                            <div class="main-card-service">
                                <div class="section-header-modern">
                                    <h3>REQUERIMIENTO PREVIO</h3>
                                </div>
                                <div class="window-content-wrapper">
                                    <div class="form-group">
                                        <label class="label-modern">Meses de Declaración:</label>
                                        <asp:CheckBoxList ID="chkListaDecIva" runat="server" Enabled="False" RepeatColumns="6" CssClass="checkbox-wrapper" Width="80%" style="margin:0 auto">
                                            <asp:ListItem Value="1">Enero</asp:ListItem>
                                            <asp:ListItem Value="2">Febrero</asp:ListItem>
                                            <asp:ListItem Value="3">Marzo</asp:ListItem>
                                            <asp:ListItem Value="4">Abril</asp:ListItem>
                                            <asp:ListItem Value="5">Mayo</asp:ListItem>
                                            <asp:ListItem Value="6">Junio</asp:ListItem>
                                            <asp:ListItem Value="7">Julio</asp:ListItem>
                                            <asp:ListItem Value="8">Agosto</asp:ListItem>
                                            <asp:ListItem Value="9">Septiembre</asp:ListItem>
                                            <asp:ListItem Value="10">Octubre</asp:ListItem>
                                            <asp:ListItem Value="11">Noviembre</asp:ListItem>
                                            <asp:ListItem Value="12">Diciembre</asp:ListItem>
                                        </asp:CheckBoxList>
                                        <asp:Panel ID="pnlIvaMensaje" runat="server" Visible="false">
                                            <div class="crm-info-card-inline" style="background: #f8fafc; border: 1px solid #cbd5e1; border-left: 4px solid #125b7c; border-radius: 6px; padding: 12px 18px; margin: 8px auto; width: 80%; display: flex; align-items: center; gap: 10px;">
                                                <span style="color: #125b7c; font-weight: bold; font-size: 18px;">&#9432;</span>
                                                <span style="color: #1e293b; font-size: 0.92rem; font-weight: 500;">No existe informaci&oacute;n de IVA para este cliente y per&iacute;odo. Puede ingresar la informaci&oacute;n manualmente.</span>
                                            </div>
                                        </asp:Panel>
                                    </div>

                                    <div class="section-divider"><span>Configuración General</span></div>

                                    <div class="service-grid-layout">
                                        <div class="form-group">
                                            <label class="label-modern">Fuente de Información:</label>
                                            <asp:DropDownList ID="ddlTipo" runat="server" AutoPostBack="True" OnSelectedIndexChanged="ddlTipo_SelectedIndexChanged" CssClass="input-modern-full">
                                                <asp:ListItem>Manejo mensual</asp:ListItem>
                                                <asp:ListItem>Declaraciones</asp:ListItem>
                                                <asp:ListItem>Detallado</asp:ListItem>
                                                <asp:ListItem>Solo valores</asp:ListItem>
                                            </asp:DropDownList>
                                        </div>

                                        <div class="form-group">
                                            <label class="label-modern">
                                                <asp:Label ID="Label1" runat="server" Text="Periodo a declarar:"></asp:Label></label>
                                            <div class="flex-row-wrap">
                                                <asp:Label ID="lblDesde" runat="server" Text="Desde:" Visible="False" CssClass="text-help"></asp:Label>
                                                <asp:Label ID="lblAnioInicio" runat="server" Text="Año:" Visible="False" CssClass="text-help"></asp:Label>
                                                <asp:TextBox ID="txtAnioInicio" runat="server" CssClass="input-modern-small" Enabled="False"></asp:TextBox>

                                                <asp:Label ID="lblMesInicio" runat="server" Text="Mes:" Visible="False" CssClass="text-help"></asp:Label>
                                                <asp:DropDownList ID="ddlMesInicio" runat="server" Enabled="False" Visible="False" CssClass="input-modern-mid"></asp:DropDownList>

                                                <asp:Label ID="lblHasta" runat="server" Text="Hasta:" Visible="False" CssClass="text-help"></asp:Label>
                                                <asp:TextBox ID="txtAnioFinal" runat="server" Enabled="False" Visible="False" CssClass="input-modern-small"></asp:TextBox>
                                                <asp:DropDownList ID="ddlMesFinal" runat="server" Enabled="False" Visible="False" CssClass="input-modern-mid"></asp:DropDownList>
                                            </div>
                                        </div>

                                        <div class="form-group">
                                            <label class="label-modern">Régimen:</label>
                                            <asp:DropDownList ID="ddlRegimen" runat="server" AutoPostBack="True" OnSelectedIndexChanged="ddlRegimen_SelectedIndexChanged" CssClass="input-modern-full"></asp:DropDownList>
                                            <asp:Label ID="lblValidaRegimen" runat="server" ForeColor="Red"></asp:Label>
                                            <asp:Label ID="lblValidaRegimenValor" runat="server" ForeColor="Red"></asp:Label>
                                        </div>

                                        <div class="form-group">
                                            <label class="label-modern">Actividad:</label>
                                            <div style="display: flex; gap: 5px;">
                                                <asp:DropDownList ID="ddlActividad1" runat="server" CssClass="input-modern-full"></asp:DropDownList>
                                                <asp:ImageButton ID="ImageButton2" runat="server" Height="30px" ImageUrl="~/imagenes/agregar.png" OnClick="ImageButton2_Click" />
                                            </div>
                                        </div>
                                    </div>

                                    <div class="grids-layout">
                                        <telerik:RadGrid ID="rdgActividad" runat="server" ShowHeader="false" OnItemCommand="rdgActividad_ItemCommand" CssClass="modern-radgrid" Width="100%">
                                            <MasterTableView AutoGenerateColumns="False" DataKeyNames="sec" NoMasterRecordsText="">
                                                <Columns>
                                                    <telerik:GridBoundColumn DataField="sec" Display="false" UniqueName="sec"></telerik:GridBoundColumn>
                                                    <telerik:GridBoundColumn DataField="descripcion" HeaderText="Actividad" UniqueName="descripcion"></telerik:GridBoundColumn>
                                                    <telerik:GridBoundColumn DataField="tipo" HeaderText="Tipo" UniqueName="tipo"></telerik:GridBoundColumn>
                                                    <telerik:GridButtonColumn ButtonType="ImageButton" CommandName="Eliminar" ConfirmText="¿Eliminar registro?" ImageUrl="~/imagenes/delete.png" UniqueName="DeleteColumn"></telerik:GridButtonColumn>
                                                </Columns>
                                            </MasterTableView>
                                        </telerik:RadGrid>
                                        <asp:Label ID="lblMensajeTipoAct" runat="server" ForeColor="Red"></asp:Label>
                                    </div>

                                    <div class="price-summary-card">
                                        <div class="service-grid-layout">
                                            <div>
                                                <asp:Label ID="Label3" runat="server" Text="Cajas Vendidas" Visible="False" CssClass="label-modern"></asp:Label>
                                                <asp:TextBox ID="txtCajas" runat="server" Visible="False" CssClass="input-modern-full"></asp:TextBox>

                                                <asp:Label ID="Label4" runat="server" Text="Certificado BMP Agrocalidad" Visible="False" CssClass="label-modern"></asp:Label>
                                                <asp:DropDownList ID="ddlBMP" runat="server" AutoPostBack="True" OnSelectedIndexChanged="ddlTerceraEdad_SelectedIndexChanged" Visible="False" CssClass="input-modern-full">
                                                    <asp:ListItem>NO</asp:ListItem>
                                                    <asp:ListItem>SI</asp:ListItem>
                                                </asp:DropDownList>
                                            </div>

                                            <div>
                                                <label class="label-modern">¿Tiene empleados?</label>
                                                <div class="flex-row-wrap">
                                                    <asp:DropDownList ID="opciones" runat="server" OnSelectedIndexChanged="ddlTerceraEdad_SelectedIndexChanged" onchange="mostrarOcultarDiv()" CssClass="input-modern-mid">
                                                        <asp:ListItem>NO</asp:ListItem>
                                                        <asp:ListItem>SI</asp:ListItem>
                                                    </asp:DropDownList>
                                                    <div id="miDiv" style="display: none" class="requirements-panel">
                                                        <span class="text-help">Número de empleados (IESS):</span>
                                                        <asp:TextBox ID="txtNumEmp" runat="server" CssClass="input-modern-small"></asp:TextBox>
                                                    </div>
                                                </div>
                                            </div>
                                        </div>

                                        <div class="section-divider"><span>Beneficios de Ley</span></div>

                                        <div class="service-grid-layout">
                                            <div>
                                                <label class="label-modern">Tercera Edad:</label>
                                                <asp:DropDownList ID="ddlTerceraEdad" runat="server" AutoPostBack="True" OnSelectedIndexChanged="ddlTerceraEdad_SelectedIndexChanged" CssClass="input-modern-full">
                                                    <asp:ListItem>NO</asp:ListItem>
                                                    <asp:ListItem>SI</asp:ListItem>
                                                </asp:DropDownList>
                                                <asp:Label ID="lblTerceraEdad" runat="server" CssClass="text-help"></asp:Label>
                                                <asp:Label ID="lblEdad" runat="server" Visible="False"></asp:Label>

                                                <asp:Label ID="lblRebaja" runat="server" CssClass="label-modern" Style="margin-top: 10px;" Text="Actividad aplica rebaja:"></asp:Label>
                                                <asp:DropDownList ID="ddlRebaja" runat="server" CssClass="input-modern-full">
                                                    <asp:ListItem Value="0">Seleccione actividad</asp:ListItem>
                                                    <asp:ListItem Value="7831">Exoneración actividad bananera</asp:ListItem>
                                                    <asp:ListItem Value="7832">Exoneración actividad agropecuaria</asp:ListItem>
                                                    <asp:ListItem Value="7833">Exoneración Microempresas/RIMPE</asp:ListItem>
                                                    <asp:ListItem Value="7834">Exoneración Régimen General</asp:ListItem>
                                                </asp:DropDownList>
                                            </div>

                                            <div>
                                                <label class="label-modern">Discapacidad:</label>
                                                <asp:DropDownList ID="ddlDiscapacidad" runat="server" AutoPostBack="True" OnSelectedIndexChanged="ddlDiscapacidad_SelectedIndexChanged" CssClass="input-modern-full">
                                                    <asp:ListItem>NO</asp:ListItem>
                                                    <asp:ListItem>SI</asp:ListItem>
                                                </asp:DropDownList>

                                                <asp:Label ID="lblPorcDis" runat="server" CssClass="label-modern" Style="margin-top: 10px;" Text="Actividad aplica rebaja:" Visible="False"></asp:Label>
                                                <asp:DropDownList ID="ddlRebajaDis" runat="server" Visible="False" CssClass="input-modern-full">
                                                    <asp:ListItem Value="0">Seleccione actividad</asp:ListItem>
                                                    <asp:ListItem Value="7911">Exoneración actividad bananera</asp:ListItem>
                                                    <asp:ListItem Value="7914">Exoneración Régimen General</asp:ListItem>
                                                </asp:DropDownList>
                                            </div>
                                        </div>

                                        <asp:Panel ID="pnlBene" runat="server" CssClass="requirements-panel" Style="background: #f1f5f9;">
                                            <div class="service-grid-layout" style="padding: 10px;">
                                                <div>
                                                    <label class="label-modern">Tipo Beneficiario</label>
                                                    <asp:DropDownList ID="ddl784" runat="server" onchange="mostrarOcultarDiv1()" CssClass="input-modern-full">
                                                        <asp:ListItem>Persona con discapacidad</asp:ListItem>
                                                        <asp:ListItem>Sustituto por solidaridad</asp:ListItem>
                                                        <asp:ListItem>Sustituto familiar</asp:ListItem>
                                                    </asp:DropDownList>
                                                </div>
                                                <div>
                                                    <label class="label-modern">Porcentaje / Carnet</label>
                                                    <div class="flex-row-wrap">
                                                        <asp:TextBox ID="txt790" runat="server" placeholder="%" CssClass="input-modern-small"></asp:TextBox>
                                                        <asp:TextBox ID="txt788" runat="server" placeholder="N° Carnet" CssClass="input-modern-mid"></asp:TextBox>
                                                    </div>
                                                </div>
                                                <div>
                                                    <label class="label-modern">Vigencia Carnet</label>
                                                    <telerik:RadDatePicker ID="txt789" runat="server" DateInput-DateFormat="dd/MM/yyyy"></telerik:RadDatePicker>
                                                </div>
                                            </div>

                                            <div id="miDiv1" style="display: none; padding: 10px; border-top: 1px solid #cbd5e0;">
                                                <div class="service-grid-layout">
                                                    <div class="form-group">
                                                        <asp:Label ID="Label2" runat="server" Text="ID Sustituto" CssClass="label-modern"></asp:Label>
                                                        <asp:TextBox ID="txt785" runat="server" CssClass="input-modern-full"></asp:TextBox>
                                                    </div>
                                                    <div class="form-group">
                                                        <asp:Label ID="Label5" runat="server" Text="Parentesco" CssClass="label-modern"></asp:Label>
                                                        <asp:DropDownList ID="ddl786" runat="server" CssClass="input-modern-full">
                                                            <asp:ListItem>Hijo</asp:ListItem>
                                                            <asp:ListItem>Padre</asp:ListItem>
                                                            <asp:ListItem>Otro</asp:ListItem>
                                                        </asp:DropDownList>
                                                    </div>
                                                    <div class="form-group">
                                                        <asp:Label ID="Label6" runat="server" Text="Inicio Calificación" CssClass="label-modern"></asp:Label>
                                                        <telerik:RadDatePicker ID="txt787" runat="server" DateInput-DateFormat="dd/MM/yyyy"></telerik:RadDatePicker>
                                                    </div>
                                                </div>
                                            </div>
                                        </asp:Panel>
                                    </div>

                                    <div class="main-card-service" style="box-shadow: none; border: 1px solid #e2e8f0;">
                                        <div class="service-grid-layout">
                                            <div>
                                                <label class="label-modern">50% Utilidad Sociedad Conyugal</label>
                                                <asp:DropDownList ID="ddlAplicaDed" runat="server" AutoPostBack="true" OnSelectedIndexChanged="DropDownList1_SelectedIndexChanged" CssClass="input-modern-mid">
                                                    <asp:ListItem>NO</asp:ListItem>
                                                    <asp:ListItem>SI</asp:ListItem>
                                                </asp:DropDownList>
                                            </div>
                                            <div>
                                                <asp:Label ID="lblNumIden" runat="server" Text="ID Cónyuge" CssClass="label-modern"></asp:Label>
                                                <asp:TextBox ID="txtNumIde" runat="server" CssClass="input-modern-full"></asp:TextBox>
                                            </div>
                                            <div style="grid-column: span 2;">
                                                <asp:Label ID="lblApel" runat="server" Text="Nombres Completos Cónyuge" CssClass="label-modern"></asp:Label>
                                                <asp:TextBox ID="txtApel" runat="server" CssClass="input-modern-full"></asp:TextBox>
                                            </div>
                                        </div>
                                    </div>
                                </div>
                            </div>

                            <div class="main-card-service">
                                <div class="section-header-modern">
                                    <h3>CRÉDITO TRIBUTARIO</h3>
                                </div>
                                <div class="window-content-wrapper">
                                    <div class="service-grid-layout">
                                        <div>
                                            <label class="label-modern">Años Anteriores:</label>
                                            <div class="flex-row-wrap">
                                                <span class="text-help">$</span>
                                                <asp:TextBox ID="txtValorAnteriores" runat="server" CssClass="input-modern-mid"></asp:TextBox>
                                                <span class="text-help">Año:</span>
                                                <asp:TextBox ID="txtAnioAnteriores" runat="server" CssClass="input-modern-small"></asp:TextBox>
                                                <asp:ImageButton ID="ImageButton3" runat="server" Height="30px" ImageUrl="~/imagenes/agregar.png" OnClick="ImageButton3_Click" />
                                            </div>
                                            <div style="margin-top: 10px;">
                                                <telerik:RadGrid ID="rdgAniosAnteriores" runat="server" OnItemCommand="rdgAniosAnteriores_ItemCommand" ShowHeader="false" CssClass="modern-radgrid">
                                                    <MasterTableView AutoGenerateColumns="False" DataKeyNames="sec" NoMasterRecordsText="">
                                                        <Columns>
                                                            <telerik:GridBoundColumn DataField="sec" Display="false" UniqueName="sec"></telerik:GridBoundColumn>
                                                            <telerik:GridBoundColumn DataField="valor" HeaderText="Valor" UniqueName="valor"></telerik:GridBoundColumn>
                                                            <telerik:GridBoundColumn DataField="anio" HeaderText="Año" UniqueName="anio"></telerik:GridBoundColumn>
                                                            <telerik:GridButtonColumn ButtonType="ImageButton" CommandName="Eliminar" ConfirmText="¿Eliminar registro?" ImageUrl="~/imagenes/delete.png" UniqueName="DeleteColumn"></telerik:GridButtonColumn>
                                                        </Columns>
                                                    </MasterTableView>
                                                </telerik:RadGrid>
                                            </div>
                                        </div>

                                        <div class="price-summary-card" style="margin-top: 0;">
                                            <div class="price-row">
                                                <span class="label-modern">ISD Anterior:</span>
                                                <div class="flex-row-wrap">
                                                    <span class="text-help">$</span>
                                                    <asp:TextBox ID="txtIsdAnterior" runat="server" CssClass="input-price"></asp:TextBox>
                                                </div>
                                            </div>
                                            <div class="price-row">
                                                <span class="label-modern">Anticipo Pagado:</span>
                                                <div class="flex-row-wrap">
                                                    <span class="text-help">$</span>
                                                    <asp:TextBox ID="txtAnticipoPagado" runat="server" CssClass="input-price"></asp:TextBox>
                                                    <asp:TextBox ID="txtFactor" runat="server" Visible="False"></asp:TextBox>
                                                </div>
                                            </div>
                                            <div class="price-row">
                                                <span class="label-modern">Aporte Patronal:</span>
                                                <div class="flex-row-wrap">
                                                    <span class="text-help">$</span>
                                                    <asp:TextBox ID="txtCreditoTributario" runat="server" CssClass="input-price"></asp:TextBox>
                                                </div>
                                            </div>
                                            <div class="price-row">
                                                <span class="label-modern">Enajenación Derechos:</span>
                                                <div class="flex-row-wrap">
                                                    <span class="text-help">$</span>
                                                    <asp:TextBox ID="txtEnagenación" runat="server" CssClass="input-price"></asp:TextBox>
                                                </div>
                                            </div>
                                        </div>
                                    </div>
                                </div>
                            </div>

                            <div class="main-card-service" style="margin-bottom: 30px;">
                                <div class="section-header-modern">
                                    <h3>PAGO PREVIO</h3>
                                </div>
                                <div class="window-content-wrapper">
                                    <div class="service-grid-layout">
                                        <div class="price-row">
                                            <span class="label-modern">Valor Interés:</span>
                                            <div class="flex-row-wrap">
                                                <span class="text-help">$</span>
                                                <asp:TextBox ID="txtInteres" runat="server" CssClass="input-price"></asp:TextBox>
                                            </div>
                                        </div>
                                        <div class="price-row">
                                            <span class="label-modern">Valor Impuestos:</span>
                                            <div class="flex-row-wrap">
                                                <span class="text-help">$</span>
                                                <asp:TextBox ID="txtImpuesto" runat="server" CssClass="input-price"></asp:TextBox>
                                            </div>
                                        </div>
                                        <div class="price-row">
                                            <span class="label-modern">Valor Multas:</span>
                                            <div class="flex-row-wrap">
                                                <span class="text-help">$</span>
                                                <asp:TextBox ID="txtMulta" runat="server" CssClass="input-price"></asp:TextBox>
                                            </div>
                                        </div>
                                    </div>
                                </div>
                            </div>
                        </div>
                    </telerik:RadAjaxPanel>
                    <table style="width: 100%">
                        <tr>
                            <td style="text-align: center">
                                <asp:ImageButton ID="ImageButton1" runat="server" ImageUrl="~/imagenes/GRABAR.png" OnClick="ImageButton1_Click" Width="45px" /></td>
                        </tr>
                    </table>
                </telerik:RadPageView>
                <telerik:RadPageView runat="server" ID="VENTAS" CssClass="fixed-page-height">
                    <asp:Literal ID="ltrVentas" runat="server"></asp:Literal>
                </telerik:RadPageView>
                <telerik:RadPageView runat="server" ID="DECLARACION" CssClass="fixed-page-height">
                    <asp:Literal ID="ltrDeclaracion" runat="server"></asp:Literal>
                </telerik:RadPageView>
                <telerik:RadPageView runat="server" ID="REPORTES" CssClass="fixed-page-height" ContentUrl="ReporteClientesRenta.aspx"></telerik:RadPageView>
            </telerik:RadMultiPage>
        </div>
    </div>
</asp:Content>

