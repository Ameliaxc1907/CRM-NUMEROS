<%@ Page Title="" Language="C#" MasterPageFile="~/Site1.Master" AutoEventWireup="true" CodeBehind="Renovacion.aspx.cs" Inherits="AspxMvc.GestionTributaria.Renovacion" %>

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
</asp:Content>
<asp:Content ID="Content2" ContentPlaceHolderID="MainContent" runat="server">
    <telerik:RadAjaxManager ID="RadAjaxManager1" runat="server">
    </telerik:RadAjaxManager>
    <telerik:RadAjaxLoadingPanel ID="RadAjaxLoadingPanel1" runat="server" Skin="Default"></telerik:RadAjaxLoadingPanel>
    <telerik:RadAjaxPanel ID="RadAjaxPanel1" runat="server" Width="100%" LoadingPanelID="RadAjaxLoadingPanel1">
        <div class="main-container-modern commercial-workflow crm-reference-layout commercial-workflow--renewal">
            <div class="crm-stage-flow" role="list" aria-label="Etapas de renovación de servicios">
                <div class="crm-stage-item" role="listitem"><strong>1 Buscar</strong><span>Cliente y servicio</span></div>
                <div class="crm-stage-item" role="listitem"><strong>2 Seleccionar</strong><span>Periodo pendiente</span></div>
                <div class="crm-stage-item" role="listitem"><strong>3 Actualizar</strong><span>Valores y requisitos</span></div>
                <div class="crm-stage-item" role="listitem"><strong>4 Confirmar</strong><span>Renovar servicio</span></div>
            </div>
            <div class="main-card-service" role="region" aria-labelledby="renovacionTitulo" style="margin-top: 20px;">
                <div class="section-header-modern" style="background-color: #4B6D80;">
                    <h2 id="renovacionTitulo" style="color: white; margin: 0; font-size: 1.5rem;">RENOVACIÓN SERVICIOS</h2>
                </div>

                <div class="crm-section-body" style="padding: 20px;">
                    <div class="search-section-modern" role="search" aria-label="Filtros de renovación" style="display: grid; grid-template-columns: minmax(220px, 1fr) minmax(220px, 1fr); align-items: end; gap: 20px; margin-bottom: 25px; padding: 15px; background-color: #f8fafc; border-radius: 8px;">
                        <div class="form-group">
                            <span class="label-modern" style="font-weight: 600; display: block; margin-bottom: 8px;">Filtro de búsqueda por nombre:</span>
                            <telerik:RadAutoCompleteBox ID="txtNombreC" runat="server" AutoPostBack="True" AllowCustomEntry="False" InputType="Token" OnClientEntryAdding="commercialSingleClientEntryAdding"
                                Culture="es-ES"
                                DataSourceID="SqlDataSource1"
                                DataTextField="nombreRazonSocial"
                                DataValueField="codCliente"
                                EmptyMessage="Escriba el nombre del cliente para buscar..."
                                OnEntryAdded="txtNombreC_EntryAdded1"
                                Width="100%"
                                Skin="Silk">
                            </telerik:RadAutoCompleteBox>
                            <asp:SqlDataSource ID="SqlDataSource1" runat="server"
                                ConnectionString="<%$ ConnectionStrings:DB_9AE444_facturacionAvConnectionString %>"
                                SelectCommand="SELECT [codCliente], [nombreRazonSocial] FROM [CLIENTES]"></asp:SqlDataSource>
                        </div>
                        <div class="form-group">
                            <span class="label-modern" style="font-weight: 600; display: block; margin-bottom: 8px;">Filtro por servicio:</span>
                            <asp:DropDownList ID="ddlFiltroServicio" runat="server"
                                AutoPostBack="True"
                                OnSelectedIndexChanged="ddlFiltroServicio_SelectedIndexChanged"
                                Width="100%"
                                CssClass="input-modern-full"
                                aria-label="Filtrar por servicio">
                            </asp:DropDownList>
                        </div>
                    </div>

                    <div class="grid-container-modern" role="region" aria-label="Servicios disponibles para renovación">
                        <telerik:RadGrid ID="RadGrid3" runat="server"
                            AllowPaging="True"
                            AllowSorting="True"
                            Culture="es-ES"
                            OnItemCommand="RadGrid3_ItemCommand"
                            PageSize="50"
                            Width="100%"
                            CssClass="modern-radgrid">

                            <GroupingSettings CollapseAllTooltip="Collapse all groups" />

                            <MasterTableView AutoGenerateColumns="False" DataKeyNames="IdServCli" TableLayout="Fixed">
                                <Columns>
                                    <telerik:GridBoundColumn DataField="IdServCli" DataType="System.Int32" Display="false" ReadOnly="True" UniqueName="IdServCli"></telerik:GridBoundColumn>
                                    <telerik:GridBoundColumn DataField="IdCli" DataType="System.Int32" Display="false" ReadOnly="True" UniqueName="IdCli"></telerik:GridBoundColumn>

                                    <telerik:GridBoundColumn DataField="Asesor" HeaderText="Asesor" SortExpression="Asesor" UniqueName="Asesor" HeaderStyle-Width="120px"></telerik:GridBoundColumn>
                                    <telerik:GridBoundColumn DataField="Nombre" HeaderText="Nombre" SortExpression="Nombre" UniqueName="Nombre" HeaderStyle-Width="200px"></telerik:GridBoundColumn>
                                    <telerik:GridBoundColumn DataField="Periodicidad" HeaderText="Periodicidad" SortExpression="Periodicidad" UniqueName="Periodicidad" HeaderStyle-Width="100px"></telerik:GridBoundColumn>

                                    <telerik:GridBoundColumn DataField="TipoServ" Display="false" UniqueName="TipoServ"></telerik:GridBoundColumn>

                                    <telerik:GridBoundColumn DataField="Servicio" HeaderText="Servicio" SortExpression="Servicio" UniqueName="Servicio"></telerik:GridBoundColumn>
                                    <telerik:GridBoundColumn DataField="PreServicio" HeaderText="Fecha Gestión" SortExpression="PreServicio" UniqueName="PreServicio" HeaderStyle-Width="110px"></telerik:GridBoundColumn>
                                    <telerik:GridBoundColumn DataField="Deuda" HeaderText="Deuda Actual" SortExpression="Deuda" UniqueName="Deuda" HeaderStyle-Width="100px"></telerik:GridBoundColumn>
                                    <telerik:GridBoundColumn DataField="TiempoVencimiento" HeaderText="Vencimiento" SortExpression="TiempoVencimiento" UniqueName="TiempoVencimiento" HeaderStyle-Width="120px"></telerik:GridBoundColumn>

                                    <telerik:GridButtonColumn ButtonType="LinkButton" Text="Generar" CommandName="generar" UniqueName="columnGenerar"
                                        HeaderStyle-Width="80px" ItemStyle-Font-Bold="true" ItemStyle-ForeColor="#2980b9">
                                    </telerik:GridButtonColumn>
                                </Columns>
                            </MasterTableView>

                            <PagerStyle Mode="NextPrevAndNumeric" />
                        </telerik:RadGrid>
                    </div>
                </div>
            </div>
        </div>


        <telerik:RadWindow RenderMode="Lightweight" ID="RadWindow1" runat="server" OpenerElementID="imprime"
            Width="1200px" Height="700px" Modal="true" Title="Registrar renovación de servicio">
            <ContentTemplate>
                <div style="margin: 0 auto; background-color: white" class="auto-style8 commercial-workflow commercial-workflow--sales crm-renewal-dialog" role="document">
                    <div class="main-card-service" aria-labelledby="renovacionRegistroTitulo" style="margin-top: 20px; border: 1px solid #e0e0e0; border-radius: 8px; overflow: hidden;">

                        <div class="section-header-modern" style="background-color: #4B6D80; color: white; padding: 15px; text-align: center;">
                            <h2 id="renovacionRegistroTitulo" style="margin: 0; font-size: 1.4rem;">REGISTRO DE RENOVACIÓN</h2>
                        </div>

                        <div class="crm-dialog-body" style="padding: 20px; background-color: #ffffff;">

                            <div class="service-grid-layout crm-renewal-context" style="display: grid; grid-template-columns: 1fr 1fr; gap: 20px; margin-bottom: 25px;">
                                <div style="display: flex; flex-direction: column; gap: 10px;">
                                    <div>
                                        <span style="font-weight: bold; color: #34495e;">Cliente:</span><br />
                                        <asp:Label ID="lblNombre" runat="server" CssClass="label-data" Style="font-size: 1.1rem; color: #2c3e50;"></asp:Label>
                                    </div>
                                    <div>
                                        <span style="font-weight: bold; color: #34495e;">Nº Cotización:</span>
                                        <asp:TextBox ID="txtCotizacion" runat="server" CssClass="controlPersonalizado" Width="100%"></asp:TextBox>
                                        <asp:Label ID="lblNumProceso" runat="server" Visible="False"></asp:Label>
                                    </div>
                                </div>

                                <div style="background-color: #f9f9f9; padding: 10px; border-radius: 5px;">
                                    <span style="font-weight: bold; display: block; margin-bottom: 5px;">Servicios con periodicidad:</span>
                                    <telerik:RadGrid ID="rdgServiciosPeriodicos" runat="server" AllowPaging="True" AllowSorting="True"
                                        Culture="es-ES" OnItemCommand="RadGrid3_ItemCommand" PageSize="50" ShowHeader="false" Skin="Simple">
                                        <MasterTableView AutoGenerateColumns="False" DataKeyNames="sec">
                                            <Columns>
                                                <telerik:GridBoundColumn DataField="sec" DataType="System.Int32" Display="false" UniqueName="sec"></telerik:GridBoundColumn>
                                                <telerik:GridBoundColumn DataField="Servicio" UniqueName="Servicio"></telerik:GridBoundColumn>
                                                <telerik:GridBoundColumn DataField="Periodicidad" UniqueName="Periodicidad"></telerik:GridBoundColumn>
                                                <telerik:GridBoundColumn DataField="ServicioTipo" Display="false" UniqueName="ServicioTipo"></telerik:GridBoundColumn>
                                            </Columns>
                                        </MasterTableView>
                                    </telerik:RadGrid>
                                </div>
                            </div>

                            <table class="crm-form-table" style="width: 100%; border-collapse: collapse; margin-bottom: 25px;">
                                <tr>
                                    <td style="width: 20%; padding: 8px; font-weight: bold;">Fecha de venta:</td>
                                    <td style="width: 30%; padding: 8px;">
                                        <telerik:RadDatePicker ID="txtFechaVenta" runat="server" DateInput-DateFormat="dd/MM/yyyy"></telerik:RadDatePicker>
                                    </td>
                                    <td style="width: 20%; padding: 8px; font-weight: bold;">
                                        <asp:Label ID="lblIdServicio" runat="server" Visible="False"></asp:Label>
                                        Ejecutivo de Cuenta:
                                    </td>
                                    <td style="width: 30%; padding: 8px;">
                                        <asp:DropDownList ID="ddlEjecutivoCuenta" runat="server" Width="100%" CssClass="input-modern-full" aria-label="Ejecutivo de cuenta"></asp:DropDownList>
                                    </td>
                                </tr>
                                <tr>
                                    <td style="padding: 8px; font-weight: bold;">Vendedor:</td>
                                    <td style="padding: 8px;">
                                        <asp:DropDownList ID="cbxVendedor" runat="server" Width="100%" Visible="False"></asp:DropDownList>
                                        <asp:Label ID="lblVendedor" runat="server" Font-Bold="true"></asp:Label>
                                        <asp:Label ID="lblIdCliente" runat="server" Visible="False"></asp:Label>
                                        <asp:Label ID="lblIdVendedor" runat="server" Visible="False"></asp:Label>
                                        <asp:Label ID="lblIdPeriodo" runat="server" Visible="False"></asp:Label>
                                        <asp:Label ID="lblIdVenta" runat="server" Visible="False"></asp:Label>
                                        <asp:Label ID="lblServCli" runat="server" Visible="False"></asp:Label>
                                    </td>
                                    <td style="padding: 8px; font-weight: bold;">Vendedor compartido:</td>
                                    <td style="padding: 8px;">
                                        <asp:DropDownList ID="cbxVendedor2" runat="server" Width="100%" CssClass="input-modern-full" aria-label="Vendedor compartido"></asp:DropDownList>
                                        <br />
                                        <small style="color: #e74c3c;">*Sujeto a autorización</small>
                                    </td>
                                </tr>
                            </table>

                            <div class="section-header-modern" style="background-color: #4B6D80; color: white; padding: 10px; text-align: center; margin-bottom: 15px;">
                                <h3 id="renovacionServicioTitulo" style="margin: 0; font-size: 1.1rem; color: white;">TIPO DE SERVICIO</h3>
                            </div>

                            <div class="service-grid-layout crm-service-details" role="group" aria-labelledby="renovacionServicioTitulo" style="display: grid; grid-template-columns: 1fr 1fr; gap: 20px;">
                                <div class="crm-service-column" style="display: flex; flex-direction: column; gap: 12px;">
                                    <div class="form-group">
                                        <label style="font-weight: bold;">Línea de servicio:</label>
                                        <asp:DropDownList ID="ddlServicioLinea" runat="server" AutoPostBack="True" OnSelectedIndexChanged="ddlServicio_SelectedIndexChanged" Width="100%" CssClass="input-modern-full" aria-label="Línea de servicio"></asp:DropDownList>
                                        <asp:Label ID="lblAprobado" runat="server" Visible="False"></asp:Label>
                                        <asp:DropDownList ID="ddlPeriodicidad" runat="server" AutoPostBack="True" Visible="False" Width="100%"></asp:DropDownList>
                                    </div>
                                    <div class="form-group">
                                        <label style="font-weight: bold;">Servicio a realizar:</label>
                                        <asp:DropDownList ID="ddlServicios" runat="server" OnSelectedIndexChanged="cbxServicios_SelectedIndexChanged" Width="100%" AutoPostBack="True" CssClass="input-modern-full" aria-label="Servicio a realizar"></asp:DropDownList>
                                    </div>
                                    <div style="background-color: #f1f4f6; padding: 10px; border-radius: 4px;">
                                        <asp:Label ID="lblPeriodo" runat="server" Text="Periodo:" Visible="False" Font-Bold="true"></asp:Label>
                                        <div style="display: flex; flex-wrap: wrap; gap: 5px; align-items: center;">
                                            <asp:Label ID="lblDesde" runat="server" Text="Desde:" Visible="False"></asp:Label>
                                            <asp:Label ID="lblAnioInicio" runat="server" Text="Año:" Visible="False"></asp:Label>
                                            <asp:TextBox ID="txtAnioInicio" runat="server" CssClass="controlPersonalizado" Width="50px" Visible="False"></asp:TextBox>
                                            <asp:Label ID="lblMesInicio" runat="server" Text="Mes:" Visible="False"></asp:Label>
                                            <asp:DropDownList ID="ddlMesInicio" runat="server" Visible="False"></asp:DropDownList>

                                            <asp:Label ID="lblHasta" runat="server" Text="Hasta:" Visible="False" Style="margin-left: 10px;"></asp:Label>
                                            <asp:Label ID="lblAnioHasta" runat="server" Text="Año:" Visible="False"></asp:Label>
                                            <asp:TextBox ID="txtAnioFinal" runat="server" Visible="False" Width="50px"></asp:TextBox>
                                            <asp:Label ID="lblMesHasta" runat="server" Text="Mes:" Visible="False"></asp:Label>
                                            <asp:DropDownList ID="ddlMesFinal" runat="server" Visible="False"></asp:DropDownList>
                                        </div>
                                    </div>
                                </div>

                                <div class="crm-service-column" style="display: flex; flex-direction: column; gap: 12px;">
                                    <div class="form-group">
                                        <label style="font-weight: bold;">Detalle:</label>
                                        <asp:TextBox ID="txtDetalle" runat="server" CssClass="controlPersonalizado" Width="100%"></asp:TextBox>
                                    </div>
                                    <div class="form-group">
                                        <label style="font-weight: bold;">Especificaciones del caso:</label>
                                        <asp:TextBox ID="txtEspecificaciones" runat="server" CssClass="controlPersonalizado" Width="100%"></asp:TextBox>
                                    </div>
                                    <div class="form-group">
                                        <label style="font-weight: bold;">Fecha Entrega:</label><br />
                                        <telerik:RadDatePicker ID="txtFechaEntrega" runat="server" DateInput-DateFormat="dd/MM/yyyy"></telerik:RadDatePicker>
                                    </div>
                                </div>
                            </div>

                            <asp:Panel ID="pnlRequisitos" runat="server" Visible="False" CssClass="crm-requirements-card" Style="margin-top: 20px; border: 1px border #d9edf7;">
                                <div class="section-header-modern" style="background-color: #d9edf7; padding: 8px; text-align: center; font-weight: bold; color: #31708f; border-radius: 4px 4px 0 0;">
                                    REQUISITOS DEL SERVICIO
                                </div>
                                <div class="grid-container-modern" role="region" aria-label="Requisitos del servicio" style="padding: 15px; border: 1px solid #d9edf7; border-top: none;">
                                    <telerik:RadGrid ID="rdgRequisitos" runat="server" AllowPaging="True" AllowSorting="True" Culture="es-ES" PageSize="50" Skin="Bootstrap">
                                        <MasterTableView AutoGenerateColumns="False" DataKeyNames="Id">
                                            <Columns>
                                                <telerik:GridTemplateColumn HeaderText="SI" UniqueName="SI" HeaderStyle-Width="50px">
                                                    <ItemTemplate>
                                                        <asp:RadioButton ID="rdgSI" runat="server" GroupName="grid" />
                                                    </ItemTemplate>
                                                </telerik:GridTemplateColumn>
                                                <telerik:GridTemplateColumn HeaderText="N/A" UniqueName="NA" HeaderStyle-Width="50px">
                                                    <ItemTemplate>
                                                        <asp:RadioButton ID="rdgNA" runat="server" GroupName="grid" />
                                                    </ItemTemplate>
                                                </telerik:GridTemplateColumn>
                                                <telerik:GridBoundColumn DataField="Id" Display="false" UniqueName="Id"></telerik:GridBoundColumn>
                                                <telerik:GridBoundColumn DataField="Descripcion" HeaderText="Descripción" UniqueName="Descripcion"></telerik:GridBoundColumn>
                                            </Columns>
                                        </MasterTableView>
                                    </telerik:RadGrid>
                                    <asp:CheckBoxList ID="chkRequisitos" runat="server" RepeatColumns="2" Style="width: 100%; margin-top: 10px;"></asp:CheckBoxList>
                                </div>
                            </asp:Panel>

                            <div class="summary-container-modern service-grid-layout crm-financial-summary" role="group" aria-label="Valores y condiciones de pago" style="margin-top: 25px; border-top: 2px solid #eee; padding-top: 20px; display: grid; grid-template-columns: 1fr 1fr; gap: 40px;">
                                <table class="crm-value-table" style="width: 100%;">
                                    <tr>
                                        <td style="padding: 5px; font-weight: bold; width: 40%;">
                                            <asp:Label ID="lblTasa" runat="server" Text="Tasa:" Visible="False"></asp:Label>
                                        </td>
                                        <td style="padding: 5px;">
                                            <asp:TextBox ID="txtTasa" runat="server" AutoPostBack="True" CssClass="controlPersonalizado" OnTextChanged="txtTasa_TextChanged" ReadOnly="True" Visible="False" Width="80px"></asp:TextBox>
                                        </td>
                                    </tr>
                                    <tr>
                                        <td style="padding: 5px; font-weight: bold;">
                                            <asp:Label ID="lblValor" runat="server" Text="Precio:"></asp:Label></td>
                                        <td style="padding: 5px;">
                                            <asp:TextBox ID="txtValorSolicitar" runat="server" AutoPostBack="True" CssClass="controlPersonalizado" OnTextChanged="txtValorSolicitar_TextChanged" Width="120px"></asp:TextBox>
                                        </td>
                                    </tr>
                                    <tr>
                                        <td style="padding: 5px; font-weight: bold;">Cargo extra:</td>
                                        <td style="padding: 5px;">
                                            <asp:TextBox ID="txtExtra" runat="server" AutoPostBack="True" CssClass="controlPersonalizado" OnTextChanged="txtExtra_TextChanged" Width="120px"></asp:TextBox>
                                        </td>
                                    </tr>
                                    <tr>
                                        <td style="padding: 5px; font-weight: bold;">Iva %: 
                        <asp:DropDownList ID="ddlIva" runat="server" AutoPostBack="True" OnSelectedIndexChanged="ddlIva_SelectedIndexChanged" Width="60px"></asp:DropDownList>
                                        </td>
                                        <td style="padding: 5px;">
                                            <asp:Label ID="lblValorIva" runat="server" Font-Bold="true"></asp:Label></td>
                                    </tr>
                                    <tr style="background-color: #f8fafc;">
                                        <td style="padding: 10px; font-weight: bold; font-size: 1.2rem;">TOTAL:</td>
                                        <td style="padding: 10px;">
                                            <asp:Label ID="lblTotal" runat="server" Font-Bold="true" ForeColor="#2c3e50"></asp:Label></td>
                                    </tr>
                                </table>

                                <table class="crm-payment-table" style="width: 100%;">
                                    <tr>
                                        <td style="padding: 5px; font-weight: bold; width: 40%;">Condiciones de Pago:</td>
                                        <td style="padding: 5px;">
                                            <asp:DropDownList ID="ddlCondiciones" runat="server" AutoPostBack="True" OnSelectedIndexChanged="ddlCondiciones_SelectedIndexChanged" Width="100%"></asp:DropDownList>
                                            <asp:Label ID="lblEstado" runat="server" Style="font-size: 0.8rem; color: #7f8c8d;"></asp:Label>
                                        </td>
                                    </tr>
                                    <tr>
                                        <td style="padding: 5px; font-weight: bold;">Anticipo:</td>
                                        <td style="padding: 5px;">
                                            <asp:TextBox ID="txtAnticipo" runat="server" CssClass="controlPersonalizado" Width="120px" AutoPostBack="True" OnTextChanged="txtAnticipo_TextChanged"></asp:TextBox>
                                        </td>
                                    </tr>
                                    <tr>
                                        <td style="padding: 10px; font-weight: bold; border-top: 1px solid #ddd;">Saldo a pagar:</td>
                                        <td style="padding: 10px; border-top: 1px solid #ddd;">
                                            <asp:Label ID="lblSaldo" runat="server" Font-Bold="true" ForeColor="#c0392b"></asp:Label>
                                        </td>
                                    </tr>
                                </table>
                            </div>
                        </div>
                    </div>
                    <table class="nav-justified crm-hidden-grid-summary" style="width: 100%; border-collapse: separate; border-spacing: 10px;display:none">
                        <tr>
                            <td colspan="2" style="text-align: center; background-color: #0078D7; color: white; padding: 15px; font-size: 18px; font-weight: bold; border-radius: 8px;">RESUMEN DE SERVICIOS ALMACENADOS
                            </td>
                        </tr>
                        <tr>
                            <td style="text-align: center; vertical-align: top; width: 50%;">
                                <div style="background: #ffffff; padding: 15px; border-radius: 8px; border: 1px solid #ddd;">
                                    <telerik:RadGrid ID="RadGrid1" runat="server" OnItemCommand="RadGrid1_ItemCommand" Width="100%" Style="margin: 0 auto" CssClass="modern-radgrid">
                                        <GroupingSettings CollapseAllTooltip="Collapse all groups" />
                                        <MasterTableView AutoGenerateColumns="False" DataKeyNames="COD">
                                            <Columns>
                                                <telerik:GridBoundColumn DataField="PROCESO" Display="false" FilterControlAltText="Filter PROCESO column" HeaderText="PROCESO" SortExpression="PROCESO" UniqueName="PROCESO" />
                                                <telerik:GridBoundColumn DataField="VENDEDOR" Display="false" FilterControlAltText="Filter VENDEDOR column" HeaderText="VENDEDOR SERVICIO" SortExpression="VENDEDOR" UniqueName="VENDEDOR" />
                                                <telerik:GridBoundColumn DataField="fechaVenta" Display="false" FilterControlAltText="Filter fechaVenta column" HeaderText="FECHA INGRESO" SortExpression="fechaVenta" UniqueName="fechaVenta" />
                                                <telerik:GridBoundColumn DataField="DIASTRANSCURRIDOS" Display="false" FilterControlAltText="Filter DIASTRANSCURRIDOS column" HeaderText="DIAS TRANSCURRIDOS" SortExpression="DIASTRANSCURRIDOS" UniqueName="DIASTRANSCURRIDOS" />
                                                <telerik:GridBoundColumn DataField="COD" Display="false" FilterControlAltText="Filter COD column" HeaderText="COD" SortExpression="COD" UniqueName="COD" />
                                                <telerik:GridBoundColumn DataField="CLIENTE" Display="false" FilterControlAltText="Filter CLIENTE column" HeaderText="CLIENTE" SortExpression="CLIENTE" UniqueName="CLIENTE" />
                                                <telerik:GridBoundColumn DataField="SERVICIO" FilterControlAltText="Filter SERVICIO column" HeaderText="SERVICIO" SortExpression="SERVICIO" UniqueName="SERVICIO" />
                                                <telerik:GridBoundColumn DataField="DETALLE" Display="false" FilterControlAltText="Filter DETALLE column" HeaderText="DETALLE" SortExpression="DETALLE" UniqueName="DETALLE" />
                                                <telerik:GridTemplateColumn DataField="ASIGNACION" Display="false" HeaderText="ASIGNACIÓN" SortExpression="ASIGNACION">
                                                    <ItemTemplate>
                                                        <asp:DropDownList ID="ddlAsignacion" runat="server" DataSourceID="SqlAsignacion" DataTextField="usu_nombre" DataValueField="usu_secuencial" Style="width: 100%; border-radius: 4px; border: 1px solid #ccc;" />
                                                    </ItemTemplate>
                                                </telerik:GridTemplateColumn>
                                                <telerik:GridBoundColumn DataField="ESPECIFICACIONES" Display="false" FilterControlAltText="Filter ESPECIFICACIONES column" HeaderText="ESPECIFICACIONES DEL CASO" SortExpression="ESPECIFICACIONES" UniqueName="ESPECIFICACIONES" />
                                                <telerik:GridBoundColumn DataField="OBSERVACION" Display="false" FilterControlAltText="Filter OBSERVACION column" HeaderText="OBSERVACIONES ADICIONALES" SortExpression="OBSERVACION" UniqueName="OBSERVACION" />
                                                <telerik:GridBoundColumn DataField="serviciotipo" FilterControlAltText="Filter serviciotipo column" HeaderText="Tipo" SortExpression="serviciotipo" UniqueName="serviciotipo" />
                                                <telerik:GridBoundColumn DataField="periodicidad" FilterControlAltText="Filter periodicidad column" HeaderText="Periodicidad" SortExpression="periodicidad" UniqueName="periodicidad" />
                                                <telerik:GridBoundColumn DataField="tiempo" FilterControlAltText="Filter tiempo column" HeaderText="Detalle" SortExpression="tiempo" UniqueName="tiempo" />
                                                <telerik:GridTemplateColumn DataField="ESTADOPROC" Display="false" HeaderText="ESTADO PROCESO" SortExpression="ESTADOPROC">
                                                    <ItemTemplate>
                                                        <asp:DropDownList ID="ddlEstadoProc" runat="server" DataSourceID="sqlEstadoProc" DataTextField="descripcion" DataValueField="idEstadoProc" />
                                                    </ItemTemplate>
                                                </telerik:GridTemplateColumn>
                                                <telerik:GridTemplateColumn DataField="OBSANALISIS" Display="false" HeaderText="OBSERVACIONES ANALISIS" SortExpression="OBSANALISIS">
                                                    <ItemTemplate>
                                                        <asp:TextBox ID="txtObsAnalisis" runat="server" TextMode="MultiLine" Style="width: 100%; border-radius: 4px;" />
                                                    </ItemTemplate>
                                                </telerik:GridTemplateColumn>
                                                <telerik:GridTemplateColumn DataField="fechaObs" Display="false" HeaderText="FECHA OBSERVACIONES" SortExpression="fechaObs">
                                                    <ItemTemplate>
                                                        <telerik:RadDatePicker ID="txtFechaObs" runat="server" DateInput-DateFormat="dd/MM/yyyy" DateInput-DisplayDateFormat="dd/MM/yyyy" />
                                                    </ItemTemplate>
                                                </telerik:GridTemplateColumn>
                                                <telerik:GridBoundColumn DataField="fechaEntrega" FilterControlAltText="Filter fechaEntrega column" HeaderText="Fecha de Entrega" SortExpression="fechaEntrega" UniqueName="fechaEntrega" />
                                                <telerik:GridBoundColumn DataField="ESTADOAPROBADO" FilterControlAltText="Filter ESTADOAPROBADO column" HeaderText="ESTADO SERVICIO" SortExpression="ESTADOAPROBADO" UniqueName="ESTADOAPROBADO" />
                                                <telerik:GridButtonColumn ButtonType="ImageButton" CommandName="Editar" ImageUrl="~/imagenes/editar.png" Text="Editar" UniqueName="Editar" />
                                                <telerik:GridButtonColumn ButtonType="ImageButton" CommandName="Aprobar" ImageUrl="~/imagenes/Ok.ico" Text="Aprobar" UniqueName="Aprobar" />
                                                <telerik:GridButtonColumn ButtonType="ImageButton" CommandName="Eliminar" ConfirmText="Eliminar registro?" FilterControlAltText="Filter DeleteColumn column" ImageUrl="~/imagenes/delete.png" Resizable="false" Text="Eliminar" UniqueName="DeleteColumn">
                                                    <HeaderStyle CssClass="rgHeader ButtonColumnHeader" />
                                                    <ItemStyle CssClass="ButtonColumn" />
                                                </telerik:GridButtonColumn>
                                            </Columns>
                                        </MasterTableView>
                                    </telerik:RadGrid>
                                </div>
                            </td>
                            <td style="text-align: center; vertical-align: top; width: 50%;">
                                <div style="background: #ffffff; padding: 15px; border-radius: 8px; border: 1px solid #ddd;">
                                    <telerik:RadGrid ID="RadGrid2" runat="server" OnItemCommand="RadGrid2_ItemCommand" Width="100%" Style="margin: 0 auto" Visible="False" CssClass="modern-radgrid">
                                        <GroupingSettings CollapseAllTooltip="Collapse all groups" />
                                        <MasterTableView AutoGenerateColumns="False" DataKeyNames="COD">
                                            <Columns>
                                                <%-- SE REPITEN TODOS LOS MISMOS CAMPOS SIN ELIMINAR NADA --%>
                                                <telerik:GridBoundColumn DataField="PROCESO" Display="false" UniqueName="PROCESO" />
                                                <telerik:GridBoundColumn DataField="VENDEDOR" Display="false" UniqueName="VENDEDOR" />
                                                <telerik:GridBoundColumn DataField="fechaVenta" Display="false" UniqueName="fechaVenta" />
                                                <telerik:GridBoundColumn DataField="DIASTRANSCURRIDOS" Display="false" UniqueName="DIASTRANSCURRIDOS" />
                                                <telerik:GridBoundColumn DataField="COD" Display="false" UniqueName="COD" />
                                                <telerik:GridBoundColumn DataField="CLIENTE" Display="false" UniqueName="CLIENTE" />
                                                <telerik:GridBoundColumn DataField="SERVICIO" HeaderText="SERVICIO" UniqueName="SERVICIO" />
                                                <telerik:GridBoundColumn DataField="DETALLE" Display="false" UniqueName="DETALLE" />
                                                <telerik:GridTemplateColumn DataField="ASIGNACION" Display="false" HeaderText="ASIGNACIÓN">
                                                    <ItemTemplate>
                                                        <asp:DropDownList ID="ddlAsignacion" runat="server" DataSourceID="SqlAsignacion" DataTextField="usu_nombre" DataValueField="usu_secuencial" />
                                                    </ItemTemplate>
                                                </telerik:GridTemplateColumn>
                                                <telerik:GridBoundColumn DataField="ESPECIFICACIONES" Display="false" UniqueName="ESPECIFICACIONES" />
                                                <telerik:GridBoundColumn DataField="OBSERVACION" Display="false" UniqueName="OBSERVACION" />
                                                <telerik:GridBoundColumn DataField="serviciotipo" HeaderText="Tipo" UniqueName="serviciotipo" />
                                                <telerik:GridBoundColumn DataField="periodicidad" HeaderText="Periodicidad" UniqueName="periodicidad" />
                                                <telerik:GridBoundColumn DataField="tiempo" HeaderText="Detalle" UniqueName="tiempo" />
                                                <telerik:GridTemplateColumn DataField="ESTADOPROC" Display="false" HeaderText="ESTADO PROCESO">
                                                    <ItemTemplate>
                                                        <asp:DropDownList ID="ddlEstadoProc" runat="server" DataSourceID="sqlEstadoProc" DataTextField="descripcion" DataValueField="idEstadoProc" />
                                                    </ItemTemplate>
                                                </telerik:GridTemplateColumn>
                                                <telerik:GridTemplateColumn DataField="OBSANALISIS" Display="false" HeaderText="OBSERVACIONES ANALISIS">
                                                    <ItemTemplate>
                                                        <asp:TextBox ID="txtObsAnalisis" runat="server" TextMode="MultiLine" />
                                                    </ItemTemplate>
                                                </telerik:GridTemplateColumn>
                                                <telerik:GridTemplateColumn DataField="fechaObs" Display="false" HeaderText="FECHA OBSERVACIONES">
                                                    <ItemTemplate>
                                                        <telerik:RadDatePicker ID="txtFechaObs" runat="server" />
                                                    </ItemTemplate>
                                                </telerik:GridTemplateColumn>
                                                <telerik:GridBoundColumn DataField="fechaEntrega" HeaderText="Fecha de Entrega" UniqueName="fechaEntrega" />
                                                <telerik:GridBoundColumn DataField="ESTADOAPROBADO" HeaderText="ESTADO SERVICIO" UniqueName="ESTADOAPROBADO" />
                                                <telerik:GridButtonColumn ButtonType="ImageButton" CommandName="Editar" ImageUrl="~/imagenes/editar.png" Text="Editar" UniqueName="Editar" />
                                                <telerik:GridButtonColumn ButtonType="ImageButton" CommandName="Desaprobar" ImageUrl="~/imagenes/retorno.png" Text="Desaprobar" UniqueName="Desaprobar" />
                                                <telerik:GridButtonColumn ButtonType="ImageButton" CommandName="Eliminar" ConfirmText="Eliminar registro?" ImageUrl="~/imagenes/delete.png" UniqueName="DeleteColumn" />
                                            </Columns>
                                        </MasterTableView>
                                    </telerik:RadGrid>
                                </div>
                            </td>
                        </tr>
                    </table>
                    <table class="nav-justified crm-actions-table" style="width: 100%; border-collapse: separate; border-spacing: 10px;">
                        <tr>
                            <td colspan="2" style="text-align: center; padding: 20px;">
                                <div class="crm-action-bar" role="group" aria-label="Acciones de renovación">
                                    <asp:Button ID="Button1" runat="server" OnClick="Button1_Click" Text="Enviar Orden" Visible="False" CssClass="btn btn-primary" Style="background-color: #0078D7; color: white; border: none; padding: 10px 20px; border-radius: 4px; cursor: pointer;" />
                                    <asp:Button ID="Button2" runat="server" OnClick="Button2_Click" Text="Espera" CssClass="btn btn-warning" Style="background-color: #ffc107; color: black; border: none; padding: 10px 20px; border-radius: 4px; cursor: pointer; margin-left: 10px;" />
                                    <asp:Button ID="Button4" runat="server" OnClick="Button4_Click" Text="Enviar al flujo" CssClass="btn btn-success" style="background-color: #e8f2ff; color: #1e527a; border: none; padding: 10px 20px; border-radius: 4px; cursor: pointer; margin-left: 10px;" />
                                    <asp:Button ID="Button3" runat="server" OnClick="Button3_Click" Text="Actualizar" Visible="False" CssClass="btn btn-info" Style="background-color: #17a2b8; color: white; border: none; padding: 10px 20px; border-radius: 4px; cursor: pointer; margin-left: 10px;" />
                                    <asp:Button ID="nuevo" runat="server" Text="Cancelar" OnClick="nuevo_Click1" CssClass="btn btn-danger" Style="background-color: #dc3545; color: white; border: none; padding: 10px 20px; border-radius: 4px; cursor: pointer; margin-left: 10px;" />
                                </div>
                            </td>
                        </tr>
                    </table>

                    <%-- DATASOURCES ORIGINALES MANTENIDOS --%>
                    <asp:SqlDataSource ID="SqlAsignacion" runat="server" ConnectionString="<%$ ConnectionStrings:DB_9AE444_facturacionAvConnectionString %>" SelectCommand="SELECT [usu_secuencial], [usu_nombre] FROM [Usuario] where usu_estado = 'A'"></asp:SqlDataSource>
                    <asp:SqlDataSource ID="sqlEstadoProc" runat="server" ConnectionString="<%$ ConnectionStrings:DB_9AE444_facturacionAvConnectionString %>" SelectCommand="SELECT [idEstadoProc], [descripcion] FROM [gtestadoproceso] where estado = 'true' ORDER BY idEstadoProc"></asp:SqlDataSource>
                    <asp:SqlDataSource ID="SqlDataSource3" runat="server" ConnectionString="<%$ ConnectionStrings:DB_9AE444_facturacionAvConnectionString %>" SelectCommand="SELECT [usu_secuencial], [usu_nombre] FROM [Usuario] where usu_estado = 'A'"></asp:SqlDataSource>
                    <asp:SqlDataSource ID="SqlDataSource4" runat="server" ConnectionString="<%$ ConnectionStrings:DB_9AE444_facturacionAvConnectionString %>" SelectCommand="SELECT [idEstadoProc], [descripcion] FROM [gtestadoproceso] where estado = 'true' ORDER BY idEstadoProc"></asp:SqlDataSource>
                </div>
            </ContentTemplate>
        </telerik:RadWindow>

    </telerik:RadAjaxPanel>
</asp:Content>
