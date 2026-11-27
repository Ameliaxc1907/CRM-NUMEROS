<%@ Page Title="" Language="C#" MasterPageFile="~/Site1.Master" AutoEventWireup="true" CodeBehind="PrincipalFlujoDev.aspx.cs" Inherits="AspxMvc.GestionTributaria.PrincipalFlujoDev" %>

<asp:Content ID="Content1" ContentPlaceHolderID="head" runat="server">
    <style>
        /* PREVENCIÓN Z-INDEX (MENÚ) */
        .RadMenu, .navbar, #header {
            z-index: 9999 !important;
        }

        /* FONDO Y CONTENEDOR TIPO APP */
        .modern-app-body {
            background-color: #f0f4f8;
            padding: 30px;
            font-family: 'Inter', 'Segoe UI', sans-serif;
        }

        /* CARD DE FILTROS */
        .glass-card1 {
            background: rgba(255, 255, 255, 0.9);
            backdrop-filter: blur(10px);
            border-radius: 20px;
            padding: 25px;
            box-shadow: 0 10px 25px rgba(0,0,0,0.05);
            border: 1px solid white;
            margin-bottom: 30px;
        }

        .app-title {
            font-size: 24px;
            font-weight: 800;
            letter-spacing: -0.5px;
            color: #1e293b;
            background: linear-gradient(90deg, #3c8dbc, #6366f1);
            -webkit-background-clip: text;
            -webkit-text-fill-color: transparent;
            margin-bottom: 20px;
            display: block;
        }

        /* GRID Y TABLAS */
        .RadGrid_MetroTouch {
            border-radius: 15px !important;
            overflow: hidden !important;
            box-shadow: 0 4px 15px rgba(0,0,0,0.05) !important;
            border: none !important;
        }

        /* NESTED VIEW JUVENIL (TIPO MODAL INTEGRADO) */
        .modern-nested-view {
            background: #ffffff;
            margin: 15px;
            padding: 30px;
            border-radius: 20px;
            border: 1px solid #e2e8f0;
            box-shadow: inset 0 2px 4px rgba(0,0,0,0.02);
        }

        /* ETIQUETAS Y CAMPOS */
        .field-group {
            margin-bottom: 8px;
        }

        .field-label {
            display: block;
            font-size: 10px;
            font-weight: 700;
            color: #64748b;
            text-transform: uppercase;
            margin-bottom: 2px;
            margin-left: 2px;
        }

        .modern-input {
            background: #f8fafc !important;
            border: 2px solid #f1f5f9 !important;
            border-radius: 8px !important;
            padding: 6px 10px !important;
            transition: all 0.3s ease !important;
            width: 100% !important;
            box-sizing: border-box !important;
            color: #334155 !important;
            font-size: 12px !important;
        }

            .modern-input:focus {
                background: #fff !important;
                border-color: #6366f1 !important;
                box-shadow: 0 0 0 4px rgba(99, 102, 241, 0.1) !important;
                outline: none;
            }

        /* BOTÓN JUVENIL CON GRADIENTE */
        .btn-gradient {
            background: linear-gradient(135deg, #6366f1 0%, #a855f7 100%) !important;
            color: white !important;
            border: none !important;
            padding: 12px 25px !important;
            border-radius: 12px !important;
            font-weight: 600 !important;
            text-decoration: none !important;
            display: inline-block;
            box-shadow: 0 4px 12px rgba(99, 102, 241, 0.3);
            transition: transform 0.2s ease;
        }

            .btn-gradient:hover {
                transform: translateY(-2px);
                box-shadow: 0 6px 15px rgba(99, 102, 241, 0.4);
            }

        /* Contenedor horizontal */
        .modern-checkbox-list {
            display: flex;
            flex-wrap: wrap; /* Para que bajen si no caben en pantalla pequeña */
            gap: 10px;
            padding: 5px 0;
        }

            /* Base del botón (Pill) */
            .modern-checkbox-list label {
                cursor: pointer;
                display: inline-flex;
                align-items: center;
                background: #ffffff;
                color: #94a3b8;
                padding: 8px 16px;
                border-radius: 50px;
                font-size: 11px;
                font-weight: 700;
                text-transform: uppercase;
                transition: all 0.3s cubic-bezier(0.175, 0.885, 0.32, 1.275);
                border: 2px solid #f1f5f9;
                margin: 0 !important;
                user-select: none;
            }

            .modern-checkbox-list input[type="checkbox"] {
                display: none; /* Escondemos el check cuadrado feo */
            }

        /* Estilos individuales al estar marcados */
        /* 1. Trámite - Azul */
        .check-tramite input:checked + label {
            background: #3b82f6;
            color: white;
            border-color: #3b82f6;
            box-shadow: 0 4px 12px rgba(59, 130, 246, 0.4);
        }

        /* 2. Providencia - Naranja */
        .check-provid input:checked + label {
            background: #f59e0b;
            color: white;
            border-color: #f59e0b;
            box-shadow: 0 4px 12px rgba(245, 158, 11, 0.4);
        }

        /* 3. Contestación - Morado */
        .check-contest input:checked + label {
            background: #8b5cf6;
            color: white;
            border-color: #8b5cf6;
            box-shadow: 0 4px 12px rgba(139, 92, 246, 0.4);
        }

        /* 4. Acreditación - Verde */
        .check-acredit input:checked + label {
            background: #e8f2ff;
            color: #1e527a;
            border-color: #b7d3f2;
            box-shadow: 0 4px 12px rgba(55, 108, 170, 0.4);
        }

        /* Efecto al presionar */
        .modern-checkbox-list label:active {
            transform: scale(0.92);
        }

        /* ESTILOS DE COLUMNAS DE FLUJO KANBAN */
        .flow-col {
            background: #f8fafc;
            border-radius: 10px;
            padding: 12px 14px;
            border: 1px solid #e2e8f0;
            transition: all 0.3s ease;
        }

        .flow-column-header {
            display: flex;
            align-items: center;
            gap: 8px;
            padding-bottom: 6px;
            margin-bottom: 10px;
            border-bottom: 2px solid #e2e8f0;
        }
        .flow-column-header .step-num {
            background: #64748b;
            color: white;
            font-size: 10px;
            font-weight: 800;
            width: 18px;
            height: 18px;
            border-radius: 50%;
            display: inline-flex;
            align-items: center;
            justify-content: center;
        }
        .flow-column-header .step-title {
            font-size: 11px;
            font-weight: 700;
            text-transform: uppercase;
            color: #64748b;
        }

        /* Column 2 (Trámite) - Blue completed state */
        .flow-col.col-step-2.col-completed {
            background: #eff6ff !important;
            border-color: #bfdbfe !important;
            box-shadow: 0 4px 12px rgba(59, 130, 246, 0.06);
        }
        .flow-col.col-step-2.col-completed .flow-column-header {
            border-bottom-color: #bfdbfe;
        }
        .flow-col.col-step-2.col-completed .flow-column-header .step-num {
            background: #3b82f6 !important;
        }
        .flow-col.col-step-2.col-completed .flow-column-header .step-title {
            color: #1d4ed8 !important;
        }

        /* Column 3 (Providencia) - Orange completed state */
        .flow-col.col-step-3.col-completed {
            background: #fffbeb !important;
            border-color: #fde68a !important;
            box-shadow: 0 4px 12px rgba(245, 158, 11, 0.06);
        }
        .flow-col.col-step-3.col-completed .flow-column-header {
            border-bottom-color: #fde68a;
        }
        .flow-col.col-step-3.col-completed .flow-column-header .step-num {
            background: #f59e0b !important;
        }
        .flow-col.col-step-3.col-completed .flow-column-header .step-title {
            color: #b45309 !important;
        }

        /* Column 4 (Contestación) - Purple completed state */
        .flow-col.col-step-4.col-completed {
            background: #faf5ff !important;
            border-color: #e9d5ff !important;
            box-shadow: 0 4px 12px rgba(139, 92, 246, 0.06);
        }
        .flow-col.col-step-4.col-completed .flow-column-header {
            border-bottom-color: #e9d5ff;
        }
        .flow-col.col-step-4.col-completed .flow-column-header .step-num {
            background: #8b5cf6 !important;
        }
        .flow-col.col-step-4.col-completed .flow-column-header .step-title {
            color: #6d28d9 !important;
        }

        /* Column 5 (Acreditación) - Green completed state */
        .flow-col.col-step-5.col-completed {
            background: #f0fdf4 !important;
            border-color: #bbf7d0 !important;
            box-shadow: 0 4px 12px rgba(16, 185, 129, 0.06);
        }
        .flow-col.col-step-5.col-completed .flow-column-header {
            border-bottom-color: #bbf7d0;
        }
        .flow-col.col-step-5.col-completed .flow-column-header .step-num {
            background: #10b981 !important;
        }
        .flow-col.col-step-5.col-completed .flow-column-header .step-title {
            color: #15803d !important;
        }

        .flow-col.col-completed .modern-input {
            background: #ffffff !important;
            border-color: rgba(0,0,0,0.05) !important;
        }

        .tramites-head { display:flex; align-items:center; gap:12px; color:#123875; font-size:22px; font-weight:800; margin-bottom:20px; }
        .tramites-head:before { content:'▣'; font-size:24px; }
        .tramites-filter-grid { display:grid; grid-template-columns:minmax(260px, 2fr) minmax(160px, 1fr) auto; gap:14px; align-items:end; }
        .tramites-card { background:#fff; border:1px solid #dbe5f1; border-radius:12px; padding:18px; box-shadow:0 3px 12px rgba(15,47,86,.05); }
        .tramites-section-title { color:#123875; font-weight:800; font-size:13px; text-transform:uppercase; margin-bottom:12px; }
        .tramites-actions { display:flex; gap:8px; flex-wrap:wrap; }
        .tramites-actions .btn-action { min-width:140px; text-align:center; }
        .tramites-observaciones { display:grid; grid-template-columns:minmax(0, 1.25fr) minmax(300px, .9fr); gap:18px; margin-top:20px; }
        .observaciones-grid { width:100%; border-collapse:collapse; font-size:12px; }.observaciones-grid th { background:#edf4fb; color:#34527a; padding:9px; text-align:left; }.observaciones-grid td { padding:9px; border-bottom:1px solid #e9eff6; vertical-align:top; }.observaciones-grid tr:hover td { background:#f7faff; }
        .obs-form .field-group { margin-bottom:12px; }.obs-form textarea { min-height:95px; resize:vertical; }
        @media (max-width: 1000px) { .tramites-observaciones { grid-template-columns:1fr; }.tramites-filter-grid { grid-template-columns:1fr; } }

    </style>
</asp:Content>
<asp:Content ID="Content2" ContentPlaceHolderID="MainContent" runat="server">
    <telerik:RadAjaxLoadingPanel ID="RadAjaxLoadingPanel1" runat="server" Skin="Default" />

    <telerik:RadAjaxPanel ID="RadAjaxPanel1" runat="server" Width="100%" LoadingPanelID="RadAjaxLoadingPanel1">
        <div class="modern-app-body">

            <div class="glass-card1">
                <div class="tramites-head">Control de tramites</div>
                <a href="ComunicacionesResolucionesSri.aspx">Comunicaciones SRI</a>
                <div class="tramites-filter-grid">
                    <div><span class="field-label">Buscar cliente</span><span style="font-size:12px;color:#64748b;">Use el selector de cliente inferior para filtrar el listado.</span></div>
                    <div><span class="field-label">Estado del tramite</span><asp:DropDownList ID="ddlFiltroEstado" runat="server" CssClass="modern-input" AutoPostBack="true" OnSelectedIndexChanged="ddlFiltroEstado_SelectedIndexChanged"><asp:ListItem Value="">Activos y finalizados</asp:ListItem><asp:ListItem Value="ACTIVO">Solo activos</asp:ListItem><asp:ListItem Value="FINALIZADO">Solo finalizados</asp:ListItem></asp:DropDownList></div>
                    <div class="tramites-actions"><asp:LinkButton ID="btnLimpiarFiltros" runat="server" CssClass="btn-action" OnClick="btnLimpiarFiltros_Click">Limpiar filtros</asp:LinkButton><asp:LinkButton ID="btnExportar" runat="server" CssClass="btn-action" OnClick="btnExportar_Click">Exportar CSV</asp:LinkButton></div>
                </div>
                
                <div style="width:100%;margin: 0 auto;">
                    <table style="width:100%;text-align:center">
                        <tr>
                            <td><span class="app-title">SERVICIOS APROBADOS</span></td>
                             <td> <span class="field-label">Filtro de búsqueda por nombre</span>
                    <telerik:RadAutoCompleteBox ID="txtNombreC" runat="server" Width="100%" Culture="es-ES"
                        DataSourceID="SqlDataSource1" DataTextField="nombreRazonSocial" DataValueField="codCliente"
                        EmptyMessage="Seleccione un cliente..." OnDataSourceSelect="txtNombreC_DataSourceSelect1"
                        OnEntryAdded="txtNombreC_EntryAdded1" OnEntryRemoved="txtNombreC_EntryRemoved">
                    </telerik:RadAutoCompleteBox>                  </td>
                        </tr>
                    </table>
                    
                   
                </div>
            </div>

            <telerik:RadGrid ID="RadGrid1" runat="server" AutoGenerateColumns="False" AllowPaging="true" PageSize="10"
                OnItemDataBound="RadGrid1_ItemDataBound" OnItemCommand="RadGrid1_ItemCommand" OnPageIndexChanged="RadGrid1_PageIndexChanged" Skin="Windows7">
                <MasterTableView DataKeyNames="COD" HierarchyDefaultExpanded="false" >
                    <Columns>
                        <telerik:GridBoundColumn DataField="PROCESO" HeaderText="PROCESO" />
                        <telerik:GridBoundColumn DataField="CLIENTE" HeaderText="RAZÓN SOCIAL" />
                        <telerik:GridBoundColumn DataField="SERVICIO" HeaderText="TIPO DE TRÁMITE" />
                        <telerik:GridBoundColumn DataField="ESTADOFLUJO" HeaderText="ESTADO" />
                        <telerik:GridBoundColumn DataField="tramiteNum" HeaderText="N. TRAMITE" />
                        <telerik:GridBoundColumn DataField="Institucion" HeaderText="INSTITUCION" />
                        <telerik:GridBoundColumn DataField="valorSolicitado" HeaderText="VALOR SOLICITADO" />
                        <telerik:GridButtonColumn ButtonType="LinkButton" HeaderText="Claves" Text="Ver Claves" CommandName="Claves" />
                        <telerik:GridBoundColumn DataField="fechaIngreso" HeaderText="FECHA INGRESO" />
                        <telerik:GridTemplateColumn HeaderText="GESTION"><ItemTemplate><asp:LinkButton ID="btnSeleccionar" runat="server" CommandName="SeleccionarTramite" CommandArgument='<%# Eval("COD") %>' CssClass="detail-action">Seleccionar</asp:LinkButton></ItemTemplate></telerik:GridTemplateColumn>
                        
                    </Columns>

                    <NestedViewTemplate>
                        <div class="modern-nested-view">
                            <h4 style="margin-bottom: 25px; color: #1f2937; font-weight: 800; display: flex; align-items: center; gap: 10px;">
                                <span style="background: #6366f1; width: 8px; height: 24px; border-radius: 4px; display: inline-block;"></span>
                                Gestión de Expediente #<%# Eval("COD") %></h4>

                            <div style="display: grid; grid-template-columns: repeat(5, minmax(0, 1fr)); gap: 12px;">

                                <div class="flow-col col-12 col-step-1">
                                    <div class="flow-column-header">
                                        <span class="step-num">1</span>
                                        <span class="step-title">Origen</span>
                                    </div>
                                    <div class="field-group"><span class="field-label">Origen</span><div style="font-weight: 600; padding: 2px 0; font-size: 11px; color: #334155;"><%# Eval("origen") %></div>
                                    </div>
                                    <div class="field-group"><span class="field-label">Proceso Trámite</span><div style="font-weight: 600; padding: 2px 0; font-size: 11px; color: #334155;"><%# Eval("PROCESO") %></div>
                                    </div>
                                    <div class="field-group"><span class="field-label">Razón Social</span><div style="font-weight: 600; padding: 2px 0; font-size: 11px; color: #334155;"><%# Eval("CLIENTE") %></div>
                                    </div>
                                    <div class="field-group"><span class="field-label">Tipo de Trámite</span><div style="font-weight: 600; padding: 2px 0; font-size: 11px; color: #334155;"><%# Eval("SERVICIO") %></div>
                                    </div>
                                    <div class="field-group"><span class="field-label">Detalle</span><div style="font-weight: 600; padding: 2px 0; font-size: 11px; color: #334155;"><%# Eval("DETALLE") %></div>
                                    </div>
                                    <div class="field-group"><span class="field-label">Valor Venta</span><div style="color: #10b981; font-weight: 800; font-size: 16px;">$ <%# Eval("total") %></div>
                                    </div>
                                </div>

                                <div class="flow-col col-12 col-step-2">
                                    <div class="flow-column-header">
                                        <span class="step-num">2</span>
                                        <span class="step-title">Tasa de éxito</span>
                                    </div>
                                    <div class="field-group"><span class="field-label">Tasa de éxito</span><asp:TextBox ID="txtTasaExito" runat="server" CssClass="modern-input"></asp:TextBox></div>
                                    <div class="field-group"><span class="field-label">Valor Solicitado</span><asp:TextBox ID="txtValorSolicitado" type="number" step="0.01" runat="server" CssClass="modern-input"></asp:TextBox></div>
                                    <div class="field-group"><span class="field-label">Institución</span><asp:TextBox ID="txtInstitucion" runat="server" CssClass="modern-input"></asp:TextBox></div>
                                    <div class="field-group"><span class="field-label">Fecha de Ingreso</span><telerik:RadDatePicker ID="txtFecIngreso" runat="server" Width="100%"></telerik:RadDatePicker>
                                    </div>
                                    <div class="field-group"><span class="field-label">Trámite №</span><asp:TextBox ID="txtTramite" runat="server" CssClass="modern-input"></asp:TextBox></div>
                                </div>
                                
                                <div class="flow-col col-12 col-step-3">
                                    <div class="flow-column-header">
                                        <span class="step-num">3</span>
                                        <span class="step-title">Providencia</span>
                                    </div>
                                    <div class="field-group"><span class="field-label">Providencia</span><asp:TextBox ID="txtProvidencia" runat="server" CssClass="modern-input"></asp:TextBox></div>
                                    <div class="field-group"><span class="field-label">Fecha Límite</span><telerik:RadDatePicker ID="RadDatePicker1" runat="server" Width="100%"></telerik:RadDatePicker>
                                    </div>
                                    <div class="field-group"><span class="field-label">Ingreso Prueba SRI</span><telerik:RadDatePicker ID="RadDatePicker2" runat="server" Width="100%"></telerik:RadDatePicker>
                                    </div>                                                                     
                                </div>

                                <div class="flow-col col-12 col-step-4">
                                    <div class="flow-column-header">
                                        <span class="step-num">4</span>
                                        <span class="step-title">Contestación</span>
                                    </div>
                                    <div class="field-group"><span class="field-label">Contestación №</span><asp:TextBox ID="TextBox1" runat="server" CssClass="modern-input"></asp:TextBox></div>
                                    <div class="field-group"><span class="field-label">Fecha Contestación</span><telerik:RadDatePicker ID="RadDatePicker3" runat="server" Width="100%"></telerik:RadDatePicker>
                                    </div>
                                    <div class="field-group">
                                        <asp:Label runat="server" AssociatedControlID="txtResolucionEmision" CssClass="field-label" Text="Fecha de emisión según la resolución" />
                                        <asp:TextBox ID="txtResolucionEmision" runat="server" CssClass="modern-input" TextMode="Date" />
                                    </div>
                                    <div class="field-group"><span class="field-label">Valor Aprobado</span><asp:TextBox ID="txtValorAprobado" runat="server" CssClass="modern-input"></asp:TextBox></div>
                                    <div class="field-group"><span class="field-label">Valor Aprobado + Int.</span><asp:TextBox ID="txtValorAprobadoInt" runat="server" CssClass="modern-input"></asp:TextBox></div>
                                    <div class="field-group"><span class="field-label">Forma de Pago</span><asp:DropDownList ID="DropDownList1" runat="server" CssClass="modern-input"></asp:DropDownList></div>
                                </div>

                                <div class="flow-col col-12 col-step-5">
                                    <div class="flow-column-header">
                                        <span class="step-num">5</span>
                                        <span class="step-title">Acreditación</span>
                                    </div>
                                    <div class="field-group"><span class="field-label">Fecha Acreditación</span><telerik:RadDatePicker ID="txtFecAcreditacion" runat="server" Width="100%"></telerik:RadDatePicker>
                                    </div>
                                    <div class="field-group"><span class="field-label">Venta Registrada</span><asp:TextBox ID="TextBox3" runat="server" CssClass="modern-input"></asp:TextBox></div>
                                    <div class="field-group"><span class="field-label">Ejecutivo de Cuenta</span><asp:DropDownList ID="ddlAsignacion" runat="server" CssClass="modern-input"></asp:DropDownList></div>
                                    <div class="field-group"><span class="field-label">Fecha Máx. Respuesta</span><telerik:RadDatePicker ID="RadDatePicker4" runat="server" Width="100%"></telerik:RadDatePicker>
                                    </div>
                                    <div class="field-group"><span class="field-label">Fecha Ing. Trámite</span><telerik:RadDatePicker ID="RadDatePicker5" runat="server" Width="100%"></telerik:RadDatePicker>
                                    </div>
                                    <div class="field-group"><span class="field-label">Observaciones</span><asp:TextBox ID="TextBox4" runat="server" CssClass="modern-input" TextMode="MultiLine" Rows="3"></asp:TextBox></div>
                                </div>
                            </div>

                            <div style="margin-top: 20px; padding: 15px; background: #f8fafc; border-radius: 12px; border: 1px dashed #e2e8f0;">
                                <span class="field-label">Control de Procesos Realizados</span>
                                <div class="modern-checkbox-list">
                                    <div class="check-item check-tramite">
                                        <asp:CheckBox ID="CheckBox1" runat="server" Text="Trámite" Checked="true" onclick="toggleColumnColor(this, 2);" /></div>
                                    <div class="check-item check-provid">
                                        <asp:CheckBox ID="CheckBox2" runat="server" Text="Providencia" onclick="toggleColumnColor(this, 3);" /></div>
                                    <div class="check-item check-contest">
                                        <asp:CheckBox ID="CheckBox3" runat="server" Text="Contestación" onclick="toggleColumnColor(this, 4);" /></div>
                                    <div class="check-item check-acredit">
                                        <asp:CheckBox ID="CheckBox4" runat="server" Text="Acreditación" onclick="toggleColumnColor(this, 5);" /></div>
                                </div>
                            </div>

                            <div style="text-align: right; margin-top: 25px;">
                                <asp:LinkButton ID="btnGuardar" runat="server" CommandName="UpdateRow"
                                    CommandArgument='<%# Eval("COD") %>' CssClass="btn-action">
                <i class="fa fa-save"></i> Guardar Cambios del Servicio
                                </asp:LinkButton>
                            </div>
                        </div>
                    </NestedViewTemplate>
                </MasterTableView>
            </telerik:RadGrid>

            <asp:Panel ID="pnlGestionTramite" runat="server" CssClass="tramites-observaciones" Visible="false">
                <div class="tramites-card">
                    <div class="tramites-section-title">Observaciones / detalle del analisis <asp:Label ID="lblProcesoSeleccionado" runat="server" /></div>
                    <asp:GridView ID="grdObservaciones" runat="server" AutoGenerateColumns="false" CssClass="observaciones-grid" GridLines="None" EmptyDataText="No hay observaciones registradas para este tramite." OnRowCommand="grdObservaciones_RowCommand">
                        <Columns>
                            <asp:BoundField DataField="Proceso" HeaderText="Proceso" />
                            <asp:BoundField DataField="Observacion" HeaderText="Observacion" />
                            <asp:BoundField DataField="Vendedor" HeaderText="Vendedor" />
                            <asp:BoundField DataField="Fecha" HeaderText="Fecha / hora" />
                            <asp:TemplateField HeaderText="Accion"><ItemTemplate><asp:LinkButton ID="btnEditarObs" runat="server" CommandName="EditarObservacion" CommandArgument='<%# Eval("Id") %>'>Editar</asp:LinkButton></ItemTemplate></asp:TemplateField>
                        </Columns>
                    </asp:GridView>
                </div>
                <div class="tramites-card obs-form">
                    <div class="tramites-section-title">Agregar nueva observacion</div>
                    <asp:HiddenField ID="hfServicioSeleccionado" runat="server" /><asp:HiddenField ID="hfObservacionSeleccionada" runat="server" />
                    <div class="field-group"><span class="field-label">Responsable</span><asp:DropDownList ID="ddlVendedorObservacion" runat="server" CssClass="modern-input" /></div>
                    <div class="field-group"><span class="field-label">Observacion</span><asp:TextBox ID="txtObservacion" runat="server" CssClass="modern-input" TextMode="MultiLine" placeholder="Escriba una observacion o detalle del analisis..." /></div>
                    <div class="tramites-actions"><asp:LinkButton ID="btnGuardarObservacion" runat="server" CssClass="btn-action" OnClick="btnGuardarObservacion_Click">Guardar observacion</asp:LinkButton><asp:LinkButton ID="btnEliminarObservacion" runat="server" CssClass="btn-action" OnClick="btnEliminarObservacion_Click" OnClientClick="return confirm('Eliminar la observacion seleccionada?');">Eliminar seleccionada</asp:LinkButton><asp:LinkButton ID="btnLimpiarObservacion" runat="server" CssClass="btn-action" OnClick="btnLimpiarObservacion_Click">Cancelar</asp:LinkButton></div>
                </div>
            </asp:Panel>

            <asp:SqlDataSource ID="SqlDataSource1" runat="server" ConnectionString="<%$ ConnectionStrings:DB_9AE444_facturacionAvConnectionString %>" SelectCommand="SELECT [codCliente], [nombreRazonSocial] FROM [CLIENTES]" />
            <asp:SqlDataSource ID="SqlAsignacion" runat="server" ConnectionString="<%$ ConnectionStrings:DB_9AE444_facturacionAvConnectionString %>" SelectCommand="SELECT [usu_secuencial], [usu_nombre] FROM [Usuario] where usu_estado = 'A'" />
        </div>
     <telerik:RadWindow ID="RadWindow3" runat="server" 
    Width="800px" 
    Height="500px" 
    Top="50px" 
    Left="100px"
    KeepInScreenBounds="true">
            <ContentTemplate>
                <asp:Label ID="Label3" runat="server" Text="Label"></asp:Label>
                <table style="margin: 0 auto; width: 90%">
                    <tr>
                        <td style="text-align: center; background-color: cornflowerblue; color: white; height: 50PX">
                            <h2>CLAVES CLIENTES</h2>
                        </td>
                    </tr>
                    <tr>
                        <td style="text-align: center;">
                            <telerik:RadGrid ID="rdgClaves" runat="server">
                                <GroupingSettings CollapseAllTooltip="Collapse all groups" />
                                <MasterTableView DataKeyNames="sec" AutoGenerateColumns="False">
                                    <Columns>
                                        <telerik:GridBoundColumn DataField="sec" Display="false" FilterControlAltText="Filter sec column" HeaderText="sec" SortExpression="sec" UniqueName="sec"></telerik:GridBoundColumn>
                                        <telerik:GridBoundColumn DataField="Institucion" FilterControlAltText="Filter Institucion column" HeaderText="Institución" SortExpression="Institucion" UniqueName="Institucion"></telerik:GridBoundColumn>
                                        <telerik:GridBoundColumn DataField="NombreUsuario" FilterControlAltText="Filter NombreUsuario column" HeaderText="Nombre Usuario" SortExpression="NombreUsuario" UniqueName="NombreUsuario"></telerik:GridBoundColumn>
                                        <telerik:GridBoundColumn DataField="Password" FilterControlAltText="Filter Password column" HeaderText="Password" SortExpression="Password" UniqueName="Password"></telerik:GridBoundColumn>

                                    </Columns>
                                </MasterTableView>
                            </telerik:RadGrid>
                        </td>
                    </tr>
                </table>
            </ContentTemplate>
        </telerik:RadWindow>
    </telerik:RadAjaxPanel>

        <script>
            function toggleColumnColor(checkbox, colIndex) {
                let nestedView = checkbox.closest('.modern-nested-view');
                if (nestedView) {
                    let col = nestedView.querySelector('.col-step-' + colIndex);
                    if (col) {
                        if (checkbox.checked) {
                            col.classList.add('col-completed');
                        } else {
                            col.classList.remove('col-completed');
                        }
                    }
                }
            }

            function initColumnColors() {
                document.querySelectorAll('.modern-checkbox-list input[type="checkbox"]').forEach(function(checkbox) {
                    let colIndex = 0;
                    let parentItem = checkbox.closest('.check-item');
                    if (parentItem) {
                        if (parentItem.classList.contains('check-tramite')) colIndex = 2;
                        else if (parentItem.classList.contains('check-provid')) colIndex = 3;
                        else if (parentItem.classList.contains('check-contest')) colIndex = 4;
                        else if (parentItem.classList.contains('check-acredit')) colIndex = 5;
                    }
                    if (colIndex > 0) {
                        let nestedView = checkbox.closest('.modern-nested-view');
                        if (nestedView) {
                            let col = nestedView.querySelector('.col-step-' + colIndex);
                            if (col) {
                                if (checkbox.checked) {
                                    col.classList.add('col-completed');
                                } else {
                                    col.classList.remove('col-completed');
                                }
                            }
                        }
                    }
                });
            }

            if (typeof Sys !== 'undefined' && Sys.Application) {
                Sys.Application.add_load(function() {
                    initColumnColors();
                });
            } else {
                document.addEventListener('DOMContentLoaded', initColumnColors);
            }
        </script>
</asp:Content>
