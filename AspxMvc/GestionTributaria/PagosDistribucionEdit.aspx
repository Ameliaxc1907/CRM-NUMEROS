<%@ Page Title="" Language="C#" MasterPageFile="~/Site1.Master" AutoEventWireup="true" CodeBehind="PagosDistribucionEdit.aspx.cs" Inherits="AspxMvc.GestionTributaria.PagosDistribucionEdit" %>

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
  <div class="modern-container" style="width: 95%; margin: 20px auto; font-family: 'Segoe UI', Tahoma, Geneva, Verdana, sans-serif;">
    
    <div style="text-align: center; margin-bottom: 25px;">
        <h2 style="color: #2c3e50; font-weight: bold; text-transform: uppercase; margin-bottom: 5px;">EDICIÓN ASIGNACIÓN</h2>
        <hr style="width: 50px; border: 2px solid #3498db; border-radius: 2px;" />
    </div>

    <div style="background: #ffffff; padding: 20px; border-radius: 8px; border: 1px solid #e0e6ed; margin-bottom: 20px; box-shadow: 0 2px 4px rgba(0,0,0,0.05);">
        <label style="font-weight: 600; color: #4b5563; margin-bottom: 8px; display: block;">Filtrar por Cliente:</label>
        <telerik:RadAutoCompleteBox ID="txtNombreC" runat="server" Culture="es-ES" DataSourceID="SqlDataSource1" DataTextField="nombreRazonSocial" DataValueField="codCliente" EmptyMessage="Escriba el nombre del cliente..." Width="100%" OnEntryAdded="txtNombreC_EntryAdded" ToolTip="Cliente">
        </telerik:RadAutoCompleteBox>
        <asp:SqlDataSource ID="SqlDataSource1" runat="server" ConnectionString="<%$ ConnectionStrings:DB_9AE444_facturacionAvConnectionString %>" SelectCommand="SELECT [codCliente], [nombreRazonSocial] FROM [CLIENTES]"></asp:SqlDataSource>
    </div>

    <div style="background: #34495e; color: white; padding: 12px; border-radius: 8px 8px 0 0; text-align: center; font-weight: 600;">
        CRUCES REALIZADOS
    </div>
    <div style="border: 1px solid #e0e6ed; border-top: none; padding: 10px; background: white; border-radius: 0 0 8px 8px; overflow-x: auto;">
        <telerik:RadGrid ID="rdgPagos" runat="server" AllowPaging="True" AllowSorting="True" Culture="es-ES" OnItemCommand="rdgPagos_ItemCommand" PageSize="50">
            <GroupingSettings CollapseAllTooltip="Collapse all groups" />
            <MasterTableView AutoGenerateColumns="False" DataKeyNames="sec">
                <Columns>
                    <telerik:GridBoundColumn DataField="sec" Display="false" UniqueName="sec"></telerik:GridBoundColumn>
                    <telerik:GridBoundColumn DataField="idMovimiento" Display="false" UniqueName="idMovimiento"></telerik:GridBoundColumn>
                    <telerik:GridBoundColumn DataField="idServicio" Display="false" UniqueName="idServicio"></telerik:GridBoundColumn>
                    <telerik:GridBoundColumn DataField="Fecha" HeaderText="Fecha Pago" UniqueName="Fecha"></telerik:GridBoundColumn>
                    <telerik:GridBoundColumn DataField="Nombre" HeaderText="Cliente" UniqueName="Nombre"></telerik:GridBoundColumn>
                    <telerik:GridBoundColumn DataField="ValorPago" HeaderText="Valor Pago" UniqueName="ValorPago"></telerik:GridBoundColumn>
                    <telerik:GridBoundColumn DataField="SaldoPago" HeaderText="Saldo Pago" UniqueName="SaldoPago"></telerik:GridBoundColumn>
                    <telerik:GridBoundColumn DataField="numComprobante" HeaderText="Nº Comp." UniqueName="numComprobante"></telerik:GridBoundColumn>
                    <telerik:GridBoundColumn DataField="proceso" HeaderText="Código del proceso" UniqueName="proceso"></telerik:GridBoundColumn>
                    <telerik:GridBoundColumn DataField="SERVICIO" HeaderText="Servicio" UniqueName="SERVICIO"></telerik:GridBoundColumn>
                    <telerik:GridBoundColumn DataField="DetalleServicio" HeaderText="Detalle" UniqueName="DetalleServicio"></telerik:GridBoundColumn>
                    <telerik:GridBoundColumn DataField="SaldoServicio" HeaderText="Saldo Servicio" UniqueName="SaldoServicio"></telerik:GridBoundColumn>
                    <telerik:GridTemplateColumn HeaderText="Valor asignado">
                        <ItemTemplate>
                            <asp:TextBox ID="txtPagoAsignado" runat="server" Width="85px" Text='<%# Eval("PagoAsignado") %>'></asp:TextBox>
                        </ItemTemplate>
                    </telerik:GridTemplateColumn>
                    <telerik:GridButtonColumn ButtonType="PushButton" CommandName="Actualizar" Text="Actualizar" UniqueName="Actualizar"></telerik:GridButtonColumn>
                    <telerik:GridButtonColumn ButtonType="ImageButton" CommandName="Eliminar" ImageUrl="~/imagenes/delete.png" Text="Eliminar cruce" UniqueName="Eliminar"></telerik:GridButtonColumn>
                </Columns>
            </MasterTableView>
        </telerik:RadGrid>
    </div>
          <div class="distribution-card">
            <h3>SERVICIOS CLIENTE</h3>
            
            <div style="margin: 15px 0;">
                <asp:SqlDataSource ID="SqlDataSource2" runat="server" ConnectionString="<%$ ConnectionStrings:DB_9AE444_facturacionAvConnectionString %>" SelectCommand="SELECT [codCliente], [nombreRazonSocial] FROM [CLIENTES]"></asp:SqlDataSource>
                <telerik:RadAutoCompleteBox ID="RadAutoCompleteBox1" runat="server" Culture="es-ES" DataSourceID="SqlDataSource1" DataTextField="nombreRazonSocial" DataValueField="codCliente" EmptyMessage="Seleccione Cliente" Width="100%" OnEntryAdded="txtNombreC_EntryAdded" ToolTip="Cliente">
                </telerik:RadAutoCompleteBox>
            </div>

            <div class="distribution-grid-scroll">
                <telerik:RadGrid ID="RadGrid1" runat="server" OnItemCommand="RadGrid1_ItemCommand" CssClass="modern-radgrid">
                    <GroupingSettings CollapseAllTooltip="Collapse all groups" />
                    <MasterTableView AutoGenerateColumns="False" DataKeyNames="COD">
                        <Columns>
                            <telerik:GridTemplateColumn HeaderText="" UniqueName="SeleccionarServicio">
                                <HeaderStyle Width="34px" />
                                <ItemStyle Width="34px" HorizontalAlign="Center" />
                                <ItemTemplate>
                                    <asp:CheckBox ID="chkServicio" runat="server" CssClass="distribution-check js-service-check" />
                                </ItemTemplate>
                            </telerik:GridTemplateColumn>
                            <telerik:GridBoundColumn DataField="COD" Display="false" UniqueName="COD"></telerik:GridBoundColumn>
                            <telerik:GridBoundColumn DataField="codcliente" Display="false" UniqueName="codcliente"></telerik:GridBoundColumn>
                            <telerik:GridBoundColumn DataField="proceso" HeaderText="Código del proceso" UniqueName="proceso" SortExpression="proceso"></telerik:GridBoundColumn>
                            <telerik:GridBoundColumn DataField="CLIENTE" Display="false" UniqueName="CLIENTE"></telerik:GridBoundColumn>
                            <telerik:GridBoundColumn DataField="SERVICIO" HeaderText="Descripción" UniqueName="SERVICIO"></telerik:GridBoundColumn>
                            <telerik:GridBoundColumn DataField="Detalle" HeaderText="Detalle" UniqueName="Detalle"></telerik:GridBoundColumn>
                            <telerik:GridBoundColumn DataField="Metodo" HeaderText="Método Pago" UniqueName="Metodo"></telerik:GridBoundColumn>
                            
                            <telerik:GridTemplateColumn DataField="ASIGNACION" Display="false" HeaderText="ASIGNACIÓN">
                                <ItemTemplate>
                                    <asp:DropDownList ID="ddlAsignacion" runat="server" DataSourceID="SqlAsignacion" DataTextField="usu_nombre" DataValueField="usu_secuencial"></asp:DropDownList>
                                </ItemTemplate>
                            </telerik:GridTemplateColumn>

                            <telerik:GridBoundColumn DataField="serviciotipo" Display="false" UniqueName="serviciotipo"></telerik:GridBoundColumn>
                            <telerik:GridBoundColumn DataField="periodicidad" Display="false" UniqueName="periodicidad"></telerik:GridBoundColumn>
                            <telerik:GridBoundColumn DataField="tiempo" Display="false" UniqueName="tiempo"></telerik:GridBoundColumn>
                            <telerik:GridBoundColumn DataField="fechaEntrega" Display="false" UniqueName="fechaEntrega"></telerik:GridBoundColumn>
                            <telerik:GridBoundColumn DataField="Valor" HeaderText="Valor" UniqueName="Valor"></telerik:GridBoundColumn>
                            <telerik:GridBoundColumn DataField="ESTADOAPROBADO" HeaderText="ESTADO VENTA" UniqueName="ESTADOAPROBADO"></telerik:GridBoundColumn>

                            <telerik:GridTemplateColumn DataField="Pago" HeaderText="Valor asignado">
                                <ItemTemplate>
                                    <asp:TextBox ID="txtPagoGrd" runat="server" Width="80px" CssClass="payment-amount-input js-service-amount"></asp:TextBox>
                                </ItemTemplate>
                            </telerik:GridTemplateColumn>

                            <telerik:GridBoundColumn DataField="Pagos_realizados" Display="false" UniqueName="Pagos_realizados"></telerik:GridBoundColumn>
                            <telerik:GridBoundColumn DataField="saldo" HeaderText="Saldo" UniqueName="saldo" ItemStyle-CssClass="js-service-balance"></telerik:GridBoundColumn>
                            
                            <telerik:GridTemplateColumn DataField="Detalle" HeaderText="Detalle" Display="false">
                                <ItemTemplate>
                                    <asp:TextBox ID="txtDetalle" runat="server" TextMode="MultiLine" Rows="2"></asp:TextBox>
                                </ItemTemplate>
                            </telerik:GridTemplateColumn>
                        </Columns>
                    </MasterTableView>
                </telerik:RadGrid>
            </div>

            <asp:SqlDataSource ID="SqlDataSource3" runat="server" ConnectionString="<%$ ConnectionStrings:DB_9AE444_facturacionAvConnectionString %>" SelectCommand="SELECT [usu_secuencial], [usu_nombre] FROM [Usuario] where usu_estado = 'A'"></asp:SqlDataSource>
            <asp:SqlDataSource ID="SqlDataSource4" runat="server" ConnectionString="<%$ ConnectionStrings:DB_9AE444_facturacionAvConnectionString %>" SelectCommand="SELECT [idEstadoProc], [descripcion] FROM [gtestadoproceso] where estado = 'true' ORDER BY idEstadoProc"></asp:SqlDataSource>
        </div>
    </div>
    <asp:SqlDataSource ID="SqlAsignacion" runat="server" ConnectionString="<%$ ConnectionStrings:DB_9AE444_facturacionAvConnectionString %>" SelectCommand="SELECT [usu_secuencial], [usu_nombre] FROM [Usuario] where usu_estado = 'A'"></asp:SqlDataSource>
    <asp:SqlDataSource ID="sqlEstadoProc" runat="server" ConnectionString="<%$ ConnectionStrings:DB_9AE444_facturacionAvConnectionString %>" SelectCommand="SELECT [idEstadoProc], [descripcion] FROM [gtestadoproceso] where estado = 'true' ORDER BY idEstadoProc"></asp:SqlDataSource>

    <div style="text-align: center; margin-top: 25px; padding: 20px; background: #fdfdfd; border-radius: 8px; border: 1px dashed #cbd5e1;">
        <asp:Button ID="Button2" runat="server" OnClick="Button2_Click" Text="Nuevo Registro" style="background-color: #7f8c8d; color: white; border: none; padding: 12px 35px; border-radius: 4px; font-weight: bold; cursor: pointer;" />
    </div>
</div>
</asp:Content>
