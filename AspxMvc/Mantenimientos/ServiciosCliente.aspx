<%@ Page Title="Servicios Cliente" Language="C#" MasterPageFile="~/Site1.Master" AutoEventWireup="true" CodeBehind="ServiciosCliente.aspx.cs" Inherits="AspxMvc.Mantenimientos.ServiciosCliente" %>
<%@ Register Assembly="Telerik.Web.UI" Namespace="Telerik.Web.UI" TagPrefix="telerik" %>

<asp:Content ID="Content1" ContentPlaceHolderID="head" runat="server">
    <link rel="stylesheet" href="../Content/commercial-workflow.css" />
    <style>
        .service-page-wrapper { padding: 30px; background-color: #f8fafc; min-height: calc(100vh - 60px); }
        .service-header { margin-bottom: 25px; }
        .service-header h1 { font-size: 24px; color: #1a237e; font-weight: bold; margin: 0; }
        .service-header p { color: #5f6368; margin: 5px 0 0 0; }
        .client-selector-box { background: white; padding: 20px; border-radius: 8px; box-shadow: 0 2px 10px rgba(0,0,0,0.05); margin-bottom: 25px; border: 1px solid #e2e8f0; }
    </style>
    <script>
        function commercialSingleClientEntryAdding(sender, args) {
            sender.get_entries().clear();
        }
    </script>
</asp:Content>

<asp:Content ID="Content2" ContentPlaceHolderID="MainContent" runat="server">
    <div class="service-page-wrapper">
        <div class="service-header">
            <h1>Gestión de Servicios</h1>
            <p>Agregue o administre los servicios asociados a un cliente específico.</p>
        </div>

        <asp:UpdatePanel ID="updMain" runat="server">
            <ContentTemplate>
                
                <div class="main-container-modern tw-admin-shell commercial-section commercial-section--filters crm-section crm-filter-panel" style="margin-bottom: 25px;" data-filtros-auto="1">
                    <div class="section-divider crm-section-header">
                        <asp:Label ID="lblTituloBusqueda" runat="server" Text="PARÁMETROS DE BÚSQUEDA"></asp:Label>
                    </div>

                    <div class="report-filter-grid crm-form-grid crm-section-body">
                        <div class="form-group commercial-filter-primary crm-field-wide">
                            <label class="label-modern">Búsqueda por cédula/RUC:</label>
                            <telerik:RadAutoCompleteBox ID="txtIdentificacion" runat="server" EmptyMessage="Escriba la cédula o RUC del cliente..."
                                InputType="Text" Filter="Contains" Width="100%" DropDownWidth="400"
                                DataSourceID="SqlDataSourceCedula" DataTextField="numeroIdentificacion" DataValueField="codCliente"
                                OnClientEntryAdding="commercialSingleClientEntryAdding">
                            </telerik:RadAutoCompleteBox>
                            <asp:SqlDataSource ID="SqlDataSourceCedula" runat="server"
                                ConnectionString="<%$ ConnectionStrings:DB_9AE444_facturacionAvConnectionString %>"
                                SelectCommand="SELECT [codCliente], [numeroIdentificacion] FROM [CLIENTES] WHERE [estado] = 'A' AND ISNULL([numeroIdentificacion], '') &lt;&gt; ''"></asp:SqlDataSource>
                        </div>
                        <div class="form-group commercial-filter-primary crm-field-wide">
                            <label class="label-modern">Filtro de búsqueda por nombre:</label>
                            <telerik:RadAutoCompleteBox ID="txtNombreC" runat="server" EmptyMessage="Escriba el nombre del cliente para filtrar..."
                                InputType="Text" Width="100%" DropDownWidth="400"
                                DataSourceID="SqlDataSource1" DataTextField="nombreRazonSocial" DataValueField="codCliente"
                                OnClientEntryAdding="commercialSingleClientEntryAdding">
                            </telerik:RadAutoCompleteBox>
                            <asp:SqlDataSource ID="SqlDataSource1" runat="server"
                                ConnectionString="<%$ ConnectionStrings:DB_9AE444_facturacionAvConnectionString %>"
                                SelectCommand="SELECT [codCliente], [nombreRazonSocial] FROM [CLIENTES]"></asp:SqlDataSource>
                        </div>
                    </div>
                    <div class="report-actions" style="display: flex; justify-content: center; margin-top: 15px;">
                        <asp:Button ID="btnBuscarCliente" runat="server" Text="CONSULTAR" CssClass="btn-modern btn-primary tw-report-submit" Style="min-width: 250px; text-align: center; padding: 12px; font-size: 1rem;" OnClick="btnBuscarCliente_Click"  data-consultar-auto="1" CausesValidation="false"/>
                    </div>
                </div>

                <div style="margin-bottom: 25px; display:flex; justify-content:space-between; align-items:center;">
                    <div>
                        <asp:Label ID="lblNombreCliente" runat="server" Font-Bold="true" Font-Size="18px" ForeColor="#137333"></asp:Label>
                        <asp:Label ID="lblIdCliente" runat="server" Visible="false"></asp:Label>
                    </div>
                    <asp:Label ID="lblMensajeError" runat="server" ForeColor="#d34d5d" Font-Bold="true"></asp:Label>
                </div>

                <telerik:RadGrid ID="RadGridClientesBusqueda" runat="server" CssClass="modern-radgrid" Visible="false" AutoGenerateColumns="false" OnItemCommand="RadGridClientesBusqueda_ItemCommand" RenderMode="Lightweight">
                    <MasterTableView DataKeyNames="codCliente">
                        <Columns>
                            <telerik:GridBoundColumn DataField="numeroIdentificacion" HeaderText="IDENTIFICACIÓN" />
                            <telerik:GridBoundColumn DataField="nombreRazonSocial" HeaderText="CLIENTE" />
                            <telerik:GridBoundColumn DataField="celular" HeaderText="TELÉFONO" />
                            <telerik:GridTemplateColumn HeaderText="ACCIONES">
                                <ItemTemplate>
                                    <asp:Button ID="btnSeleccionar" runat="server" Text="Seleccionar" CommandName="SeleccionarCliente" CommandArgument='<%# Eval("codCliente") %>' CssClass="btn-modern btn-outline" />
                                </ItemTemplate>
                            </telerik:GridTemplateColumn>
                        </Columns>
                    </MasterTableView>
                </telerik:RadGrid>

                <asp:Panel ID="pnlServicios" runat="server" Visible="false">
                    <div class="main-card-service commercial-section-card crm-section-body" style="border: 1px solid #e2e8f0; border-radius: 8px; background: white; padding-bottom: 20px;">
                        <div class="section-divider crm-section-header">
                            <span>TIPO DE SERVICIO</span>
                        </div>

                        <div style="padding: 20px;">
                            <div class="service-grid-layout crm-form-grid" style="display: flex; gap: 15px; align-items: flex-end; flex-wrap: wrap;">
                                
                                <div class="form-group" style="flex: 1; min-width: 200px;">
                                    <asp:Label ID="lblPeriodicidad" runat="server" Text="Agregar periodicidad:" CssClass="label-modern"></asp:Label>
                                    <asp:DropDownList ID="ddlPeriodicidad" runat="server" CssClass="input-modern-full">
                                    </asp:DropDownList>
                                </div>

                                <div class="form-group" style="flex: 1; min-width: 200px;">
                                    <label class="label-modern">Línea de servicio:</label>
                                    <asp:DropDownList ID="ddlLineaServicio" runat="server" CssClass="input-modern-full" AutoPostBack="True" OnSelectedIndexChanged="ddlLineaServicio_SelectedIndexChanged">
                                        <asp:ListItem Text="Seleccione Línea" Value="" />
                                        <asp:ListItem Text="Tributaria" Value="Tributaria" />
                                        <asp:ListItem Text="Municipal" Value="Municipal" />
                                        <asp:ListItem Text="Laboral" Value="Laboral" />
                                        <asp:ListItem Text="Contable" Value="Contable" />
                                        <asp:ListItem Text="Legal" Value="Legal" />
                                        <asp:ListItem Text="Otros" Value="Otros" />
                                    </asp:DropDownList>
                                </div>

                                <div class="form-group" style="flex: 1; min-width: 200px;">
                                    <label class="label-modern">Servicio Solicitado:</label>
                                    <asp:DropDownList ID="cbxServicios" runat="server" CssClass="input-modern-full">
                                    </asp:DropDownList>
                                </div>
                                
                                <div class="form-group" style="flex: 1; min-width: 150px;">
                                    <label class="label-modern">Fecha inicio servicio:</label>
                                    <telerik:RadDatePicker ID="txtInicioServicio" runat="server" Culture="es-ES" DateInput-DateFormat="dd/MM/yyyy" MinDate="1920-01-01" Width="100%">
                                    </telerik:RadDatePicker>
                                </div>

                                <div style="text-align: right; padding-bottom: 2px;">
                                    <asp:ImageButton ID="btnAgregarServicio" runat="server" ImageUrl="~/imagenes/agregarAzul.png" OnClick="btnAgregarServicio_Click" Width="38px" CssClass="icon-action-button" AlternateText="Agregar servicio" ToolTip="Agregar servicio" style="border: 1px solid #ccc; border-radius: 4px; padding: 5px; box-shadow: 0 1px 3px rgba(0,0,0,0.1);" />
                                </div>
                            </div>

                            <div class="form-group" style="margin-top: 20px;">
                                <label class="label-modern">Observacion:</label>
                                <asp:TextBox ID="txtObs" runat="server" CssClass="input-modern-full" Width="100%"></asp:TextBox>
                            </div>

                            <div class="grid-box crm-scroll-region" style="margin-top: 20px; border: 1px solid #e2e8f0; border-radius: 4px; overflow: hidden;">
                                <telerik:RadGrid ID="RadGridServicios" runat="server" AllowPaging="True" AllowSorting="True" Culture="es-ES" OnItemCommand="RadGridServicios_ItemCommand" OnNeedDataSource="RadGridServicios_NeedDataSource" PageSize="10" CssClass="modern-radgrid">
                                    <GroupingSettings CollapseAllTooltip="Collapse all groups" />
                                    <MasterTableView AutoGenerateColumns="False" DataKeyNames="sec" NoMasterRecordsText="NO RECORDS TO DISPLAY.">
                                        <Columns>
                                            <telerik:GridBoundColumn DataField="sec" DataType="System.Int32" Display="false" UniqueName="sec"></telerik:GridBoundColumn>
                                            <telerik:GridBoundColumn DataField="periodicidad" HeaderText="PERIODICIDAD" UniqueName="periodicidad">
                                                <HeaderStyle Font-Bold="true" ForeColor="#5f6368" Font-Size="11px" />
                                            </telerik:GridBoundColumn>
                                            <telerik:GridBoundColumn DataField="Servicio" HeaderText="SERVICIO" UniqueName="Servicio">
                                                <HeaderStyle Font-Bold="true" ForeColor="#5f6368" Font-Size="11px" />
                                            </telerik:GridBoundColumn>
                                            <telerik:GridBoundColumn DataField="fechaInicioServicio" HeaderText="FECHA INICIO SERVICIO" UniqueName="FechaInicioServicio" DataFormatString="{0:dd/MM/yyyy}">
                                                <HeaderStyle Font-Bold="true" ForeColor="#5f6368" Font-Size="11px" />
                                            </telerik:GridBoundColumn>
                                            <telerik:GridBoundColumn DataField="observacion" HeaderText="OBSERVACION" UniqueName="observacion">
                                                <HeaderStyle Font-Bold="true" ForeColor="#5f6368" Font-Size="11px" />
                                            </telerik:GridBoundColumn>
                                            
                                            <telerik:GridButtonColumn ButtonType="ImageButton" CommandName="Eliminar" ConfirmText="¿Eliminar registro?" ImageUrl="~/imagenes/delete.png" Text="Eliminar" UniqueName="DeleteColumn">
                                                <HeaderStyle Width="50px" />
                                            </telerik:GridButtonColumn>
                                        </Columns>
                                    </MasterTableView>
                                </telerik:RadGrid>
                            </div>
                            
                            <div style="margin-top: 20px; padding: 15px; border: 1px solid #e2e8f0; border-radius: 8px; display: flex; justify-content: flex-end; align-items: center; gap: 15px; background-color: #ffffff;">
                                <asp:Button ID="btnRegresar" runat="server" Text="← Regresar" CssClass="btn-modern" style="background-color: white; border: 1px solid #ccc; color: #333; padding: 8px 16px; border-radius: 4px; font-weight: bold; cursor: pointer;" OnClientClick="history.back(); return false;" />
                                <asp:ImageButton ID="btnGuardar" runat="server" ImageUrl="~/imagenes/GRABAR.png" Width="38px" AlternateText="Guardar" ToolTip="Guardar" style="border: 1px solid #a3b8cc; border-radius: 4px; padding: 5px; box-shadow: 0 1px 3px rgba(0,0,0,0.1); background-color: #f0f8ff;" OnClick="btnGuardar_Click" />
                            </div>
                        </div>
                    </div>
                </asp:Panel>
            </ContentTemplate>
        </asp:UpdatePanel>
        
        <asp:UpdateProgress ID="UpdateProgress1" runat="server" AssociatedUpdatePanelID="updMain">
            <ProgressTemplate>
                <div style="position: fixed; text-align: center; height: 100%; width: 100%; top: 0; right: 0; left: 0; z-index: 9999; background-color: rgba(0,0,0,0.5);">
                    <div style="position: relative; top: 45%; padding: 20px; background-color: #ffffff; border-radius: 10px; display: inline-block; box-shadow: 0 4px 15px rgba(0,0,0,0.2);">
                        <img src="https://i.gifer.com/ZKZg.gif" alt="Cargando..." style="width: 40px; vertical-align: middle; margin-right: 10px;" />
                        <span style="font-family: 'Inter', sans-serif; font-weight: 600; color: #4B6D80;">Cargando...</span>
                    </div>
                </div>
            </ProgressTemplate>
        </asp:UpdateProgress>
    </div>
</asp:Content>
