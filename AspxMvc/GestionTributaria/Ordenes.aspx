<%@ Page Title="" Language="C#" MasterPageFile="~/Site1.Master" AutoEventWireup="true" CodeBehind="Ordenes.aspx.cs" Inherits="AspxMvc.GestionTributaria.Ordenes" %>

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
            max-width: 1500px;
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
 <div class="tw-erp-shell commercial-workflow commercial-workflow--orders">
    <div class="tw-erp-header crm-page-header" aria-labelledby="ordenesTitulo">
        <div>
            <span class="tw-erp-kicker">Operación Comercial</span>
            <h1 id="ordenesTitulo" class="tw-erp-title">Registro de órdenes</h1>
            <p class="tw-erp-subtitle">Cargue la solicitud, asigne asesor y deje seguimiento operativo sobre cada orden desde una vista única.</p>
            <asp:TextBox ID="txtCodigo" runat="server" Visible="False"></asp:TextBox>
            <asp:TextBox ID="txtOrigen" runat="server" Visible="False"></asp:TextBox>
        </div>
        <div class="tw-erp-toolbar">
            <div class="tw-erp-metric">
                <span class="tw-erp-metric-label">Proceso</span>
                <span class="tw-erp-metric-value">Registro</span>
            </div>
            <div class="tw-erp-metric">
                <span class="tw-erp-metric-label">Área</span>
                <span class="tw-erp-metric-value">Gestión administrativa</span>
            </div>
            <div class="tw-erp-metric">
                <span class="tw-erp-metric-label">Resultado</span>
                <span class="tw-erp-metric-value">Orden operativa</span>
            </div>
        </div>
    </div>

    <div class="crm-stage-flow" role="list" aria-label="Etapas del registro de órdenes">
        <div class="crm-stage-item" role="listitem"><strong>1 Registrar</strong><span>Datos de la solicitud</span></div>
        <div class="crm-stage-item" role="listitem"><strong>2 Dar seguimiento</strong><span>Estado y observaciones</span></div>
    </div>

    <div class="tw-erp-section" role="region" aria-labelledby="ordenesDatosTitulo">
    <div class="tw-erp-section-header">
        <div>
            <span class="tw-erp-section-step">Paso 1</span>
            <div id="ordenesDatosTitulo" class="tw-erp-section-title">Datos principales</div>
            <div class="tw-erp-section-copy">Defina agencia, asesor, identidad del cliente y trámite solicitado antes de registrar la orden.</div>
        </div>
    </div>

    <div class="service-grid-layout tw-erp-section-body">
        <div class="form-group">
            <label class="label-modern">Fecha</label>
            <telerik:RadDatePicker ID="txtFecha" runat="server" Width="100%" Skin="Bootstrap" ToolTip="Fecha de la orden"></telerik:RadDatePicker>
        </div>
        <div class="form-group">
            <label class="label-modern">Agencia</label>
            <asp:DropDownList ID="ddlPuntoVenta" runat="server" CssClass="input-modern-full" aria-label="Agencia"></asp:DropDownList>
        </div>
        <div class="form-group">
            <label class="label-modern">Asesor</label>
            <asp:DropDownList ID="ddlAsesor" runat="server" CssClass="input-modern-full" aria-label="Asesor"></asp:DropDownList>
        </div>
        
        <div class="form-group">
            <label class="label-modern">Apellido Paterno</label>
            <asp:TextBox ID="txtAp1" runat="server" CssClass="input-modern-full" aria-label="Apellido paterno"></asp:TextBox>
        </div>
        <div class="form-group">
            <label class="label-modern">Apellido Materno</label>
            <asp:TextBox ID="txtAp2" runat="server" CssClass="input-modern-full" aria-label="Apellido materno"></asp:TextBox>
        </div>
        <div class="form-group">
            <label class="label-modern">Primer Nombre</label>
            <asp:TextBox ID="txtNom1" runat="server" CssClass="input-modern-full" aria-label="Primer nombre"></asp:TextBox>
        </div>

        <div class="form-group">
            <label class="label-modern">Segundo Nombre</label>
            <asp:TextBox ID="txtNom2" runat="server" CssClass="input-modern-full" aria-label="Segundo nombre"></asp:TextBox>
        </div>
        <div class="form-group">
            <label class="label-modern">Trámite</label>
            <asp:DropDownList ID="ddlServicio" runat="server" CssClass="input-modern-full" aria-label="Trámite"></asp:DropDownList>
        </div>
        <div class="form-group">
            <label class="label-modern">Periodos</label>
            <asp:TextBox ID="txtPeriodos" runat="server" CssClass="input-modern-full" placeholder="Ej: 2023-2024" aria-label="Periodos"></asp:TextBox>
        </div>
    </div>

    <div class="tw-erp-toolbar-actions crm-action-bar" role="group" aria-label="Acciones de la orden" style="justify-content: center; padding: 0 20px 20px;">
        <asp:LinkButton ID="Button1" runat="server" OnClick="Button1_Click" CssClass="tw-erp-btn-secondary">
            <i class="fa fa-file-o" aria-hidden="true"></i> Nuevo
        </asp:LinkButton>
        <asp:LinkButton ID="Button2" runat="server" OnClick="Button2_Click" CssClass="tw-erp-btn-primary">
            <i class="fa fa-save" aria-hidden="true"></i> Registrar Orden
        </asp:LinkButton>
    </div>
    </div>

    <div class="tw-erp-section" role="region" aria-labelledby="ordenesSeguimientoTitulo">
        <div class="tw-erp-section-header">
            <div>
                <span class="tw-erp-section-step">Paso 2</span>
                <div id="ordenesSeguimientoTitulo" class="tw-erp-section-title">Seguimiento y observaciones</div>
                <div class="tw-erp-section-copy">Actualice valores, estado, observaciones y carga al SRI directamente desde el listado.</div>
            </div>
        </div>
        <div class="tw-erp-grid-wrap grid-container-modern" role="region" aria-label="Órdenes registradas y seguimiento">
            <telerik:RadGrid ID="rdgPagos" runat="server" AllowPaging="True" AllowSorting="True" 
                Culture="es-ES" OnItemCommand="rdgPagos_ItemCommand" PageSize="50" 
                CssClass="modern-radgrid" Skin="Bootstrap">
                <GroupingSettings CollapseAllTooltip="Collapse all groups" />
                <MasterTableView AutoGenerateColumns="False" DataKeyNames="sec">
                    <Columns>
                        <telerik:GridBoundColumn DataField="sec" Display="false" HeaderText="sec" UniqueName="sec"></telerik:GridBoundColumn>
                        <telerik:GridBoundColumn DataField="Fecha" HeaderText="Fecha" UniqueName="Fecha"></telerik:GridBoundColumn>
                        <telerik:GridBoundColumn DataField="agencia" HeaderText="Agencia" UniqueName="agencia"></telerik:GridBoundColumn>
                        <telerik:GridBoundColumn DataField="asesor" HeaderText="Asesor" UniqueName="asesor"></telerik:GridBoundColumn>
                        <telerik:GridBoundColumn DataField="Nombre" HeaderText="Nombre" UniqueName="Nombre"></telerik:GridBoundColumn>
                        <telerik:GridBoundColumn DataField="tramite" HeaderText="Trámite" UniqueName="tramite"></telerik:GridBoundColumn>
                        <telerik:GridBoundColumn DataField="periodos" HeaderText="Periodos" UniqueName="periodos"></telerik:GridBoundColumn>
                        
                        <telerik:GridTemplateColumn HeaderText="Valor">
                            <ItemTemplate>
                                <asp:TextBox ID="txtValor" runat="server" CssClass="input-price" type="number" step="0.01" placeholder="0.00" onblur="this.value = parseFloat(this.value).toFixed(2);"></asp:TextBox>
                            </ItemTemplate>
                        </telerik:GridTemplateColumn>

                        <telerik:GridTemplateColumn HeaderText="Estado">
                            <ItemTemplate>
                                <asp:DropDownList ID="ddlEstado" runat="server" CssClass="grid-select">
                                    <asp:ListItem Text="PENDIENTE" Value="PENDIENTE"></asp:ListItem>
                                    <asp:ListItem Text="ENVIADO" Value="ENVIADO"></asp:ListItem>
                                </asp:DropDownList>
                            </ItemTemplate>
                        </telerik:GridTemplateColumn>

                        <telerik:GridTemplateColumn HeaderText="Obs">
                            <ItemTemplate>
                                <asp:TextBox ID="txtObs" runat="server" CssClass="grid-textarea-light"></asp:TextBox>
                            </ItemTemplate>
                        </telerik:GridTemplateColumn>

                        <telerik:GridTemplateColumn HeaderText="Fecha Obs">
                            <ItemTemplate>
                                <telerik:RadDatePicker ID="txtfechaObs" runat="server" Width="120px" Skin="Bootstrap"></telerik:RadDatePicker>
                            </ItemTemplate>
                        </telerik:GridTemplateColumn>

                        <telerik:GridTemplateColumn HeaderText="Hora Obs">
                            <ItemTemplate>
                                <telerik:RadTimePicker ID="txtHoraObs" runat="server" Width="100px" Skin="Bootstrap"></telerik:RadTimePicker>
                            </ItemTemplate>
                        </telerik:GridTemplateColumn>

                        <telerik:GridTemplateColumn HeaderText="Cargado SRI">
                            <ItemTemplate>
                                <asp:DropDownList ID="ddlcargadoSRI" runat="server" CssClass="grid-select">
                                    <asp:ListItem Text="NO" Value="NO"></asp:ListItem>
                                    <asp:ListItem Text="SI" Value="SI"></asp:ListItem>
                                </asp:DropDownList>
                            </ItemTemplate>
                        </telerik:GridTemplateColumn>

                        <telerik:GridButtonColumn ButtonType="ImageButton" CommandName="Grabar" ImageUrl="~/imagenes/GRABAR.png" UniqueName="Grabar">
                        </telerik:GridButtonColumn>
                    </Columns>
                </MasterTableView>
            </telerik:RadGrid>
        </div>
    </div>

    <asp:SqlDataSource ID="SqlAsignacion" runat="server" 
        ConnectionString="<%$ ConnectionStrings:DB_9AE444_facturacionAvConnectionString %>" 
        SelectCommand="SELECT [usu_secuencial], [usu_nombre] FROM [Usuario] where usu_estado = 'A'">
    </asp:SqlDataSource>
</div>
</asp:Content>
