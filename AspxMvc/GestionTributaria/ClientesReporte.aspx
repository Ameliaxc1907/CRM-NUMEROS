<%@ Page Title="" Language="C#" MasterPageFile="~/Site1.Master" AutoEventWireup="true" CodeBehind="ClientesReporte.aspx.cs" Inherits="AspxMvc.GestionTributaria.ClientesReporte" %>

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

        /* Ajustes de compactación para filtros (Interfaz más limpia e intuitiva) */
        .report-filter-grid {
            display: grid !important;
            grid-template-columns: repeat(4, 1fr) !important;
            gap: 12px 16px !important;
            align-items: start;
        }

        .report-filter-grid .form-group {
            display: flex !important;
            flex-direction: column !important;
            justify-content: flex-start !important;
            gap: 4px !important; /* Espacio reducido entre label e input */
            min-height: auto !important;
            margin: 0 !important;
            grid-column: span 1 !important; /* 4 filtros por fila para aprovechar el espacio */
        }

        /* Buscadores principales ocupan el 50% cada uno */
        .report-filter-grid .commercial-filter-primary {
            grid-column: span 2 !important;
        }

        .report-filter-grid .label-modern {
            min-height: auto !important;
            margin: 0 !important;
            line-height: 1.2 !important;
            font-size: 0.8rem !important;
        }

        .report-filter-grid .RadAutoCompleteBox,
        .report-filter-grid .RadPicker,
        .report-filter-grid .RadDatePicker,
        .report-filter-grid .RadDateTimePicker {
            width: 100% !important;
            max-width: 100% !important;
            margin: 0 !important;
        }

        /* Reducción de altura en inputs para hacer el formulario menos invasivo */
        .report-filter-grid .RadPicker table,
        .report-filter-grid .RadDatePicker table,
        .report-filter-grid .RadDateTimePicker table {
            width: 100% !important;
            height: 34px !important;
            margin: 0 !important;
        }

        .report-filter-grid .input-modern-full,
        .report-filter-grid .RadAutoCompleteBox .racInput {
            min-height: 34px !important;
            height: 34px !important;
        }

        /* Responsividad: en pantallas pequeñas todo se apila a 1 columna */
        @media (max-width: 900px) {
            .report-filter-grid {
                grid-template-columns: 1fr !important;
            }
            .report-filter-grid .form-group,
            .report-filter-grid .commercial-filter-primary {
                grid-column: span 1 !important;
            }
        }

        .report-actions {
            display: flex;
            justify-content: center;
            margin: 20px 0 6px;
        }

        @media (max-width: 1000px) {
            .report-span-2,
            .report-span-3 {
                grid-column: span 3;
            }
        }

        @media (max-width: 720px) {
            .report-filter-grid {
                grid-template-columns: 1fr;
            }

            .report-span-all,
            .report-span-2,
            .report-span-3 {
                grid-column: 1 / -1;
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

        /* Ajustes de compactación para filtros avanzados (Interfaz limpia e intuitiva) */
        .report-filter-grid {
            display: grid !important;
            grid-template-columns: repeat(4, 1fr) !important;
            gap: 12px 16px !important;
            align-items: start;
        }

        .report-filter-grid .form-group {
            display: flex !important;
            flex-direction: column !important;
            justify-content: flex-start !important;
            gap: 4px !important; 
            min-height: auto !important;
            margin: 0 !important;
            grid-column: span 1 !important; 
        }

        /* Buscadores principales ocupan el 50% cada uno */
        .report-filter-grid > .commercial-filter-primary {
            grid-column: span 2 !important;
        }

        .report-filter-grid .report-span-all {
            grid-column: 1 / -1 !important;
        }

        .report-filter-grid .label-modern {
            min-height: auto !important;
            margin: 0 !important;
            line-height: 1.2 !important;
            font-size: 0.8rem !important;
        }

        .report-filter-grid .RadAutoCompleteBox,
        .report-filter-grid .RadPicker,
        .report-filter-grid .RadDatePicker,
        .report-filter-grid .RadDateTimePicker {
            width: 100% !important;
            max-width: 100% !important;
            margin: 0 !important;
        }

        .report-filter-grid .RadPicker table,
        .report-filter-grid .RadDatePicker table,
        .report-filter-grid .RadDateTimePicker table {
            width: 100% !important;
            height: 34px !important;
            margin: 0 !important;
        }

        .report-filter-grid .input-modern-full,
        .report-filter-grid .RadAutoCompleteBox .racInput {
            min-height: 34px !important;
            height: 34px !important;
        }

        /* Estilos para el panel de Filtros Avanzados */
        .advanced-filters-wrapper {
            margin-top: 5px;
            background: #f8fafc;
            border: 1px solid #e2e8f0;
            border-radius: 8px;
            padding: 15px 20px;
        }

        .advanced-filters-summary {
            font-weight: 700;
            color: #4B6D80;
            cursor: pointer;
            list-style: none;
            display: inline-flex;
            align-items: center;
            gap: 8px;
            font-size: 0.95rem;
            outline: none;
            user-select: none;
        }

        .advanced-filters-summary::-webkit-details-marker {
            display: none;
        }

        .advanced-filters-summary i {
            transition: transform 0.3s;
        }

        details[open] > .advanced-filters-summary i {
            transform: rotate(180deg);
        }

        .filter-category-title {
            font-size: 0.75rem;
            text-transform: uppercase;
            font-weight: 800;
            color: #64748b;
            margin: 15px 0 10px 0;
            letter-spacing: 0.05em;
            border-bottom: 1px dashed #cbd5e1;
            padding-bottom: 5px;
        }

        .filter-category-title:first-of-type {
            margin-top: 15px;
        }

        @media (max-width: 900px) {
            .report-filter-grid {
                grid-template-columns: 1fr !important;
            }
            .report-filter-grid .form-group,
            .report-filter-grid > .commercial-filter-primary {
                grid-column: span 1 !important;
            }
        }

        .report-actions {
            display: flex;
            justify-content: center;
            margin: 20px 0 6px;
        }

        @media (max-width: 1000px) {
            .filters-grid,
            .commercial-workflow .crm-form-grid {
                grid-template-columns: 1fr;
            }

            .main-title {
                font-size: 1.8rem;
            }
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
</asp:Content>
<asp:Content ID="Content2" ContentPlaceHolderID="MainContent" runat="server">
    <telerik:RadAjaxLoadingPanel ID="RadAjaxLoadingPanel1" runat="server" Skin="Default"></telerik:RadAjaxLoadingPanel>
    <telerik:RadAjaxPanel ID="RadAjaxPanel1" runat="server" Width="100%" LoadingPanelID="RadAjaxLoadingPanel1">
        <div class="commercial-workflow crm-reference-layout commercial-workflow--clients commercial-page commercial-page--client-report">

        <div class="header-minimalist tw-admin-header crm-page-header" role="banner" aria-labelledby="client-report-title">
            <div class="header-content">
                <nav class="commercial-breadcrumb crm-page-kicker" aria-label="Ruta de navegación">Comercial / Clientes / Consultas</nav>
                <span class="header-subtitle">Reportes y Auditoría</span>
                <h2 id="client-report-title" class="main-title">Consulta de Clientes</h2>
                <p class="commercial-page-description crm-page-description">Filtra la cartera, revisa su estado y accede a las acciones comerciales de cada cliente.</p>
                <div class="status-badge">Historial de Clientes</div>
            </div>
        </div>

        <div class="main-container-modern tw-admin-shell commercial-section commercial-section--filters crm-section crm-filter-panel" role="region" aria-labelledby="client-report-filters-title">
            <div class="section-divider crm-section-header">
                <span id="client-report-filters-title">Parámetros de Búsqueda</span>
            </div>

            <div class="report-filter-grid crm-form-grid crm-section-body">
                <div class="form-group commercial-filter-primary crm-field-wide">
                    <label class="label-modern">Búsqueda rápida:</label>
                    <asp:TextBox ID="txtBusquedaPrincipal" runat="server" AutoPostBack="True" OnTextChanged="txtBusquedaPrincipal_TextChanged"
                        CssClass="input-modern-full" placeholder="Nombre, identificación, teléfono, vendedor o ejecutivo"></asp:TextBox>
                </div>
                
                <div class="form-group commercial-filter-primary crm-field-wide">
                    <label class="label-modern">Filtro de búsqueda por nombre:</label>
                    <telerik:RadAutoCompleteBox ID="txtNombreC" runat="server" AllowCustomEntry="False" InputType="Token" OnClientEntryAdding="commercialSingleClientEntryAdding" Culture="es-ES" DataSourceID="SqlDataSource1"
                        DataTextField="nombreRazonSocial" DataValueField="codCliente" EmptyMessage="Escriba el nombre del cliente para filtrar..."
                        Width="100%" RenderMode="Lightweight">
                    </telerik:RadAutoCompleteBox>
                    <asp:SqlDataSource ID="SqlDataSource1" runat="server"
                        ConnectionString="<%$ ConnectionStrings:DB_9AE444_facturacionAvConnectionString %>"
                        SelectCommand="SELECT [codCliente], [nombreRazonSocial] FROM [CLIENTES]"></asp:SqlDataSource>
                </div>

                <details class="advanced-filters-wrapper report-span-all">
                    <summary class="advanced-filters-summary">
                        <i class="fas fa-chevron-down"></i> Filtros avanzados
                    </summary>

                    <div class="filter-category-title">Fechas</div>
                    <div class="report-filter-grid">
                        <div class="form-group report-date-group">
                            <label class="label-modern">Fecha desde:</label>
                            <telerik:RadDatePicker ID="txtDesde" runat="server" Width="100%" RenderMode="Lightweight"></telerik:RadDatePicker>
                        </div>
                        <div class="form-group report-date-group">
                            <label class="label-modern">Fecha Hasta:</label>
                            <telerik:RadDatePicker ID="txtHasta" runat="server" Width="100%" RenderMode="Lightweight"></telerik:RadDatePicker>
                        </div>
                        <div class="form-group">
                            <label class="label-modern">Fecha Declaración SRI:</label>
                            <asp:DropDownList ID="ddlDeclaracionSRI" runat="server" CssClass="input-modern-full">
                                <asp:ListItem>Seleccione fecha</asp:ListItem>
                                <asp:ListItem>10</asp:ListItem>
                                <asp:ListItem>12</asp:ListItem>
                                <asp:ListItem>14</asp:ListItem>
                                <asp:ListItem>16</asp:ListItem>
                                <asp:ListItem>18</asp:ListItem>
                                <asp:ListItem>20</asp:ListItem>
                                <asp:ListItem>22</asp:ListItem>
                                <asp:ListItem>24</asp:ListItem>
                                <asp:ListItem>26</asp:ListItem>
                                <asp:ListItem>28</asp:ListItem>
                                <asp:ListItem>30</asp:ListItem>
                            </asp:DropDownList>
                        </div>
                        <div class="form-group">
                            <label class="label-modern">Fecha Declaración Municipio:</label>
                            <asp:DropDownList ID="ddlDeclaracionMunicipio" runat="server" CssClass="input-modern-full">
                                <asp:ListItem>Seleccione fecha</asp:ListItem>
                                <asp:ListItem>10</asp:ListItem>
                                <asp:ListItem>12</asp:ListItem>
                                <asp:ListItem>14</asp:ListItem>
                                <asp:ListItem>16</asp:ListItem>
                                <asp:ListItem>18</asp:ListItem>
                                <asp:ListItem>20</asp:ListItem>
                                <asp:ListItem>22</asp:ListItem>
                                <asp:ListItem>24</asp:ListItem>
                                <asp:ListItem>26</asp:ListItem>
                                <asp:ListItem>28</asp:ListItem>
                                <asp:ListItem>30</asp:ListItem>
                            </asp:DropDownList>
                        </div>
                    </div>

                    <div class="filter-category-title">Clasificación y Comercial</div>
                    <div class="report-filter-grid">
                        <div class="form-group">
                            <label class="label-modern">Estado del cliente:</label>
                            <asp:DropDownList ID="ddlEstadoCliente" runat="server" CssClass="input-modern-full">
                                <asp:ListItem Value="">Todos</asp:ListItem>
                                <asp:ListItem Value="A">Activos</asp:ListItem>
                                <asp:ListItem Value="I">Inactivos</asp:ListItem>
                            </asp:DropDownList>
                        </div>
                        <div class="form-group">
                            <label class="label-modern">Asesor:</label>
                            <asp:DropDownList ID="ddlAsesor" runat="server" CssClass="input-modern-full"></asp:DropDownList>
                        </div>
                        <div class="form-group">
                            <label class="label-modern">Periodicidad:</label>
                            <asp:DropDownList ID="ddlPeriodicidad" runat="server" CssClass="input-modern-full"></asp:DropDownList>
                        </div>
                        <div class="form-group">
                            <label class="label-modern">Punto de venta:</label>
                            <asp:DropDownList ID="ddlPuntoVenta" runat="server" CssClass="input-modern-full"></asp:DropDownList>
                        </div>
                    </div>

                    <div class="filter-category-title">Ordenamiento</div>
                    <div class="report-filter-grid">
                        <div class="form-group">
                            <label class="label-modern">Cliente:</label>
                            <asp:DropDownList ID="ddlOrdenClienteClientes" runat="server" CssClass="input-modern-full">
                                <asp:ListItem Value="">Sin filtro</asp:ListItem>
                                <asp:ListItem Value="asc">A-Z</asp:ListItem>
                                <asp:ListItem Value="desc">Z-A</asp:ListItem>
                            </asp:DropDownList>
                        </div>
                        <div class="form-group">
                            <label class="label-modern">Registro:</label>
                            <asp:DropDownList ID="ddlOrdenRegistroClientes" runat="server" CssClass="input-modern-full">
                                <asp:ListItem Value="">Sin filtro</asp:ListItem>
                                <asp:ListItem Value="desc">Reciente</asp:ListItem>
                                <asp:ListItem Value="asc">Antiguo</asp:ListItem>
                            </asp:DropDownList>
                        </div>
                        <div class="form-group">
                            <label class="label-modern">Valor:</label>
                            <asp:DropDownList ID="ddlOrdenValorClientes" runat="server" CssClass="input-modern-full">
                                <asp:ListItem Value="">Sin filtro</asp:ListItem>
                                <asp:ListItem Value="desc">Alto</asp:ListItem>
                                <asp:ListItem Value="asc">Bajo</asp:ListItem>
                            </asp:DropDownList>
                        </div>
                    </div>
                </details>

                <div class="form-group report-span-all report-submit-group commercial-action-bar crm-action-bar" role="group" aria-label="Acciones de consulta" style="display: flex; justify-content: center; margin-top: 15px;">
                    <asp:Button ID="Button1" runat="server" OnClick="Button1_Click" Text="CONSULTAR"
                        CssClass="btn-modern btn-primary tw-report-submit" Style="min-width: 250px; text-align: center; padding: 12px; font-size: 1rem;" />
                </div>
            </div>

            <div class="summary-container-modern commercial-results crm-table-panel" role="region" aria-labelledby="client-report-results-title">
                <div class="section-divider-center crm-section-header">
                    <span id="client-report-results-title">Resultados de Clientes</span>
                </div>

                <div class="client-report-summary commercial-summary-panel crm-summary-panel" aria-label="Resumen de clientes">
                    <div class="client-report-card">
                        <strong>Total</strong>
                        <span><asp:Label ID="lblTotalClientes" runat="server" Text="0"></asp:Label></span>
                    </div>
                    <div class="client-report-card">
                        <strong>Activos</strong>
                        <span><asp:Label ID="lblClientesActivos" runat="server" Text="0"></asp:Label></span>
                    </div>
                    <div class="client-report-card">
                        <strong>Inactivos</strong>
                        <span><asp:Label ID="lblClientesInactivos" runat="server" Text="0"></asp:Label></span>
                    </div>
                    <div class="client-report-card">
                        <strong>Pendientes</strong>
                        <span><asp:Label ID="lblClientesPendientes" runat="server" Text="0"></asp:Label></span>
                    </div>
                </div>

                <div class="grid-box crm-scroll-region">
                    <telerik:RadGrid ID="RadGrid1" runat="server" CssClass="modern-radgrid" RenderMode="Lightweight" AllowPaging="True" AllowSorting="True" PageSize="20" OnPageIndexChanged="RadGrid1_PageIndexChanged" OnPageSizeChanged="RadGrid1_PageSizeChanged" OnSortCommand="RadGrid1_SortCommand">
                        <GroupingSettings CollapseAllTooltip="Collapse all groups" />

                        <%-- Configuración de Exportación --%>
                        <ExportSettings ExportOnlyData="true" IgnorePaging="true" OpenInNewWindow="true" FileName="ReporteClientes">
                            <Pdf PageHeight="210mm" PageWidth="297mm" DefaultFontFamily="Arial">
                            </Pdf>
                            <%-- Horizontal --%>
                            <Excel Format="Xlsx" />
                        </ExportSettings>

                        <MasterTableView AutoGenerateColumns="False" DataKeyNames="codCliente" CommandItemDisplay="Top">

                            <%-- Habilita los botones de exportación --%>
                            <CommandItemSettings ShowExportToExcelButton="true" ShowExportToPdfButton="true" ShowAddNewRecordButton="false" ShowRefreshButton="false" />
                            <Columns>
                                <telerik:GridBoundColumn DataField="codcliente" Display="false" FilterControlAltText="Filter codcliente column" HeaderText="codcliente" SortExpression="codcliente" UniqueName="codcliente">
                                </telerik:GridBoundColumn>
                                <telerik:GridBoundColumn DataField="CLIENTE" FilterControlAltText="Filter CLIENTE column" HeaderText="CLIENTE" SortExpression="CLIENTE" UniqueName="CLIENTE">
                                </telerik:GridBoundColumn>
                                <telerik:GridBoundColumn DataField="numeroIdentificacion" HeaderText="IDENTIFICACIÓN" SortExpression="numeroIdentificacion" UniqueName="numeroIdentificacion">
                                </telerik:GridBoundColumn>
                                <telerik:GridBoundColumn DataField="telefono" HeaderText="TELÉFONO" SortExpression="telefono" UniqueName="telefono">
                                </telerik:GridBoundColumn>
                                <telerik:GridBoundColumn DataField="descripcion" Display="false" FilterControlAltText="Filter descripcion column" HeaderText="PUNTO DE VENTA" SortExpression="descripcion" UniqueName="descripcion">
                                </telerik:GridBoundColumn>
                                <telerik:GridBoundColumn DataField="fechaIngreso" Display="false" FilterControlAltText="Filter fechaIngreso column" HeaderText="FECHA DE INGRESO" SortExpression="fechaIngreso" UniqueName="fechaIngreso">
                                </telerik:GridBoundColumn>
                                <telerik:GridTemplateColumn DataField="ESTADO" HeaderText="ESTADO" SortExpression="ESTADO">
                                    <ItemTemplate>
                                        <span class='<%# Eval("estadoCss") %>'><%# Eval("ESTADO") %></span>
                                    </ItemTemplate>
                                </telerik:GridTemplateColumn>
                                <telerik:GridTemplateColumn DataField="pendientesCliente" HeaderText="PENDIENTES" SortExpression="pendientesCliente">
                                    <ItemTemplate>
                                        <span class='<%# Convert.ToInt32(Eval("pendientesCliente")) > 0 ? "status-chip status-chip-pending" : "status-chip" %>'><%# Eval("pendientesCliente") %></span>
                                    </ItemTemplate>
                                </telerik:GridTemplateColumn>
                                <telerik:GridBoundColumn DataField="grupo" Display="false" FilterControlAltText="Filter grupo column" HeaderText="GRUPO" SortExpression="grupo" UniqueName="grupo">
                                </telerik:GridBoundColumn>
                                <telerik:GridBoundColumn DataField="VENDEDOR" Display="false" FilterControlAltText="Filter VENDEDOR column" HeaderText="VENDEDOR" SortExpression="VENDEDOR" UniqueName="VENDEDOR">
                                </telerik:GridBoundColumn>
                                <telerik:GridBoundColumn DataField="ejecutivoCuenta" Display="false" FilterControlAltText="Filter ejecutivoCuenta column" HeaderText="EJECUTIVO DE CUENTA" SortExpression="ejecutivoCuenta" UniqueName="ejecutivoCuenta">
                                </telerik:GridBoundColumn>

                                <%-- Template Column para Periodicidad --%>
                                <telerik:GridTemplateColumn DataField="PERIODICIDAD" HeaderText="PERIODICIDAD" SortExpression="PERIODICIDAD">
                                    <ItemTemplate>
                                        <asp:Label ID="lblPeriodicidad" runat="server"></asp:Label>
                                    </ItemTemplate>
                                </telerik:GridTemplateColumn>

                                <telerik:GridBoundColumn DataField="fechaDeclaracionSRI" Display="false" FilterControlAltText="Filter fechaDeclaracionSRI column" HeaderText="FECHA SRI" SortExpression="fechaDeclaracionSRI" UniqueName="fechaDeclaracionSRI">
                                </telerik:GridBoundColumn>
                                <telerik:GridBoundColumn DataField="fechaDeclaracionMun" Display="false" FilterControlAltText="Filter fechaDeclaracionMun column" HeaderText="FECHA MUNICIPIO" SortExpression="fechaDeclaracionMun" UniqueName="fechaDeclaracionMun">
                                </telerik:GridBoundColumn>
                                <telerik:GridTemplateColumn HeaderText="ACCIONES">
                                    <ItemTemplate>
                                        <div class="grid-actions-inline">
                                            <asp:HyperLink ID="lnkVer" runat="server" Text="Ver" NavigateUrl='<%# "~/GestionTributaria/GTCLIENTESEDICION.aspx?nhcl=" + Eval("codCliente") %>'></asp:HyperLink>
                                            <asp:HyperLink ID="lnkEditar" runat="server" Text="Editar" NavigateUrl='<%# "~/GestionTributaria/GTCLIENTESEDICION.aspx?nhcl=" + Eval("codCliente") %>'></asp:HyperLink>
                                            <asp:HyperLink ID="lnkVenta" runat="server" Text="Crear venta" NavigateUrl='<%# "~/GestionTributaria/GTVENTAS.aspx?idCli=" + Eval("codCliente") %>'></asp:HyperLink>
                                        </div>
                                    </ItemTemplate>
                                </telerik:GridTemplateColumn>
                            </Columns>
                            <PagerStyle PageSizes="10,20,50" AlwaysVisible="True" />
                        </MasterTableView>
                    </telerik:RadGrid>
                </div>
            </div>
        </div>
        </div>
    </telerik:RadAjaxPanel>
</asp:Content>
