<%@ Page Title="" Language="C#" MasterPageFile="~/Site1.Master" AutoEventWireup="true" CodeBehind="Pagos.aspx.cs" Inherits="AspxMvc.GestionTributaria.Pagos" %>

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
   <div class="tw-erp-shell">
    <div class="tw-erp-header">
        <div>
            <span class="tw-erp-kicker">Tesorería</span>
            <h1 class="tw-erp-title">Pagos por asignar</h1>
            <p class="tw-erp-subtitle">Registre ingresos, relacione el cliente correcto y deje el movimiento listo para su aplicación operativa.</p>
            <asp:TextBox ID="txtCodigo" runat="server" Visible="False"></asp:TextBox>
            <asp:TextBox ID="txtOrigen" runat="server" Visible="False"></asp:TextBox>
        </div>
        <div class="tw-erp-toolbar">
            <div class="tw-erp-metric">
                <span class="tw-erp-metric-label">Proceso</span>
                <span class="tw-erp-metric-value">Asignación de pagos</span>
            </div>
            <div class="tw-erp-metric">
                <span class="tw-erp-metric-label">Objetivo</span>
                <span class="tw-erp-metric-value">Registrar y conciliar</span>
            </div>
            <div class="tw-erp-metric">
                <span class="tw-erp-metric-label">Vista</span>
                <span class="tw-erp-metric-value">Operación diaria</span>
            </div>
        </div>
    </div>

    <div class="tw-erp-section">
    <div class="tw-erp-section-header">
        <div>
            <span class="tw-erp-section-step">Paso 1</span>
            <div class="tw-erp-section-title">Capture el pago</div>
            <div class="tw-erp-section-copy">Complete la referencia del movimiento y relacione el cliente correcto antes de registrar.</div>
        </div>
    </div>

    <div class="tw-erp-section-body" style="background-color: #f8fafc;">
        <div style="display: grid; grid-template-columns: repeat(auto-fit, minmax(200px, 1fr)); gap: 20px; align-items: flex-end;">
            
            <div class="form-group">
                <label class="label-modern" style="display:block; margin-bottom:5px; font-weight:600;">Fecha:</label>
                <telerik:RadDatePicker ID="txtFecha" runat="server" Width="95%"></telerik:RadDatePicker>
            </div>

            <div class="form-group">
                <label class="label-modern" style="display:block; margin-bottom:5px; font-weight:600;">Valor:</label>
                <asp:TextBox ID="txtValor" runat="server" CssClass="input-modern-full" placeholder="0.00" Width="95%"></asp:TextBox>
            </div>

            <div class="form-group" style="grid-column: span 1;">
                <label class="label-modern" style="display:block; margin-bottom:5px; font-weight:600;">Nombres:</label>
                <asp:SqlDataSource ID="SqlDataSource1" runat="server" ConnectionString="<%$ ConnectionStrings:DB_9AE444_facturacionAvConnectionString %>" SelectCommand="SELECT [codCliente], [nombreRazonSocial] FROM [CLIENTES]"></asp:SqlDataSource>
                <asp:Label ID="lblPago" runat="server" Visible="False"></asp:Label>
                <telerik:RadAutoCompleteBox ID="txtNombreC" runat="server" Culture="es-ES" DataSourceID="SqlDataSource1" DataTextField="nombreRazonSocial" DataValueField="codCliente" EmptyMessage="Seleccione Cliente" OnDataSourceSelect="txtNombreC_DataSourceSelect1" Width="100%">
                </telerik:RadAutoCompleteBox>
            </div>

            <div class="form-group">
                <label class="label-modern" style="display:block; margin-bottom:5px; font-weight:600;">Tipo:</label>
                <asp:TextBox ID="txtTipo" runat="server" CssClass="input-modern-full" Width="95%"></asp:TextBox>
            </div>

            <div class="form-group">
                <label class="label-modern" style="display:block; margin-bottom:5px; font-weight:600;">Documento:</label>
                <asp:TextBox ID="txtNumComp" runat="server" CssClass="input-modern-full" Width="95%"></asp:TextBox>
            </div>

            <div class="tw-erp-toolbar-actions" style="justify-content: center; padding-bottom: 5px;">
                <asp:Button ID="Button1" runat="server" OnClick="Button1_Click" Text="Nuevo" CssClass="tw-erp-btn-secondary" />
                <asp:Button ID="Button2" runat="server" OnClick="Button2_Click" Text="Registrar" CssClass="tw-erp-btn-primary" />
            </div>
        </div>
    </div>

    <div class="tw-erp-section-header" style="border-top: 1px solid #e2e8f0;">
        <div>
            <span class="tw-erp-section-step">Paso 2</span>
            <div class="tw-erp-section-title">Pagos registrados</div>
            <div class="tw-erp-section-copy">Revise, edite o elimine movimientos antes de asignarlos al proceso correspondiente.</div>
        </div>
    </div>

    <div class="tw-erp-grid-wrap">
       <telerik:RadGrid ID="rdgPagos" runat="server" 
    AllowPaging="True" 
    AllowSorting="True" 
    PageSize="50" 
    OnNeedDataSource="rdgPagos_NeedDataSource" 
    OnItemCommand="rdgPagos_ItemCommand"
    Culture="es-ES" 
    CssClass="modern-radgrid">            <GroupingSettings CollapseAllTooltip="Collapse all groups" />
            <MasterTableView AutoGenerateColumns="False" DataKeyNames="sec">
                <PagerStyle Mode="NextPrevAndNumeric" PageButtonCount="5" 
            AlwaysVisible="true" 
            PagerTextFormat="{4} página {0} de {1}, registros {2} al {3} de {5}" />
                <Columns>
                    <telerik:GridBoundColumn DataField="sec" Display="false" FilterControlAltText="Filter sec column" HeaderText="sec" ReadOnly="True" SortExpression="sec" UniqueName="sec">
                    </telerik:GridBoundColumn>
                    
                    <telerik:GridBoundColumn DataField="Fecha" FilterControlAltText="Filter Fecha column" HeaderText="Fecha" SortExpression="Fecha" UniqueName="Fecha">
                    </telerik:GridBoundColumn>
                    
                    <telerik:GridBoundColumn DataField="Valor" FilterControlAltText="Filter Valor column" HeaderText="Valor" ReadOnly="True" SortExpression="Valor" UniqueName="Valor">
                    </telerik:GridBoundColumn>
                    
                    <telerik:GridBoundColumn DataField="codigo" Visible="false" FilterControlAltText="Filter codigo column" HeaderText="codigo" ReadOnly="True" SortExpression="codigo" UniqueName="codigo">
                    </telerik:GridBoundColumn>
                    
                    <telerik:GridBoundColumn DataField="Nombre" FilterControlAltText="Filter Nombre column" HeaderText="Nombre" SortExpression="Nombre" UniqueName="Nombre">
                    </telerik:GridBoundColumn>
                    
                    <telerik:GridBoundColumn DataField="origen" Visible="false" FilterControlAltText="Filter origen column" HeaderText="Origen" SortExpression="origen" UniqueName="origen">
                    </telerik:GridBoundColumn>
                    
                    <telerik:GridBoundColumn DataField="Tipo" FilterControlAltText="Filter Tipo column" HeaderText="Tipo" SortExpression="Tipo" UniqueName="Tipo">
                    </telerik:GridBoundColumn>
                    
                    <telerik:GridBoundColumn DataField="numComprobante" FilterControlAltText="Filter numComprobante column" HeaderText="Nº Comprobante" SortExpression="numComprobante" UniqueName="numComprobante">
                    </telerik:GridBoundColumn>
                    
                    <telerik:GridButtonColumn ButtonType="ImageButton" CommandName="Editar" ImageUrl="~/imagenes/editar.png" Text="Editar" UniqueName="Editar">
                    </telerik:GridButtonColumn>
                    
                    <telerik:GridButtonColumn ButtonType="ImageButton" CommandName="Eliminar" ConfirmText="Está seguro de eiminar el registro=?" ImageUrl="~/imagenes/delete.png" Text="Eliminar" UniqueName="Eliminar">
                    </telerik:GridButtonColumn>
                    
                    <telerik:GridButtonColumn ButtonType="LinkButton" CommandName="Pagar" Text="Pagar servicios" UniqueName="Pagar" Display="false">
                    </telerik:GridButtonColumn>
                </Columns>
            </MasterTableView>
        </telerik:RadGrid>
    </div>
</div>
</asp:Content>
