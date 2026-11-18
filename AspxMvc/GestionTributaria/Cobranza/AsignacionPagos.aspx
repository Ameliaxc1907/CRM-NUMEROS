<%@ Page Title="Asignación de Pagos" Language="C#" MasterPageFile="~/Site1.Master" AutoEventWireup="true" CodeBehind="AsignacionPagos.aspx.cs" Inherits="AspxMvc.GestionTributaria.Cobranza.AsignacionPagos" %>

<asp:Content ID="Content1" ContentPlaceHolderID="head" runat="server">
    <style>
        .cob-simple-page { padding: 18px; }
        .cob-simple-card { border: 1px solid #d6e2ea; border-radius: 10px; background: #fff; padding: 18px; margin-bottom: 18px; box-shadow: 0 1px 3px rgba(0,0,0,0.03); }
        .cob-simple-page h1 { margin: 0 0 16px; color: #163447; font-size: 24px; font-weight: 900; }
        .cob-btn { min-height: 36px; padding: 8px 18px; border: 0; border-radius: 8px; background: #0056b3; color: #fff; font-weight: 700; cursor: pointer; text-decoration: none; display: inline-block; font-size: 13px; }
        .cob-btn:hover { background: #004494; }
        .cob-btn-secondary { background: #6c757d; }
        .cob-btn-secondary:hover { background: #5a6268; }
        .cob-form-grid { display: grid; grid-template-columns: repeat(2, minmax(0, 1fr)); gap: 14px 16px; }
        .cob-full { grid-column: 1 / -1; }
        .cob-half { grid-column: span 1; }
        .cob-label { display: block; margin-bottom: 6px; color: #4e6473; font-size: 11px; font-weight: 700; text-transform: uppercase; letter-spacing: .03em; }
        .cob-input { width: 100%; box-sizing: border-box; min-height: 38px; border: 1px solid #cfdce5; border-radius: 7px; padding: 8px 12px; font-size: 13px; color: #102a43; background: #fff; }
        .cob-input:focus { border-color: #0056b3; outline: none; box-shadow: 0 0 0 2px rgba(0,86,179,0.15); }
        .cob-input-readonly { background: #f8fafc !important; color: #1e293b !important; cursor: default; font-weight: 600; border-color: #e2e8f0; }
        .cob-message { padding: 12px 16px; border-radius: 8px; margin-bottom: 16px; font-size: 13px; background: #eaf8ef; color: #1d5d35; border: 1px solid #95d0a8; }
        .cob-error { padding: 12px 16px; border-radius: 8px; margin-bottom: 16px; font-size: 13px; background: #fde8e8; color: #851c1c; border: 1px solid #eba4a4; }
        
        .cob-mode-switch { display: flex; gap: 10px; margin: 0 0 16px; }
        .cob-mode-switch .cob-tab-btn { min-height: 38px; border: 1px solid #cbd5e1 !important; border-radius: 8px; background: #f1f5f9 !important; color: #475569 !important; padding: 8px 20px; font-weight: 700; cursor: pointer; font-size: 13px; transition: all .2s; }
        .cob-mode-switch .cob-tab-btn:hover { background: #e2e8f0 !important; }
        .cob-mode-switch .is-active { background: #0056b3 !important; border-color: #004494 !important; color: #fff !important; }
        
        .cob-grid { width: 100%; border-collapse: collapse; margin-top: 10px; }
        .cob-grid th, .cob-grid td { padding: 11px 12px; border-bottom: 1px solid #e8eff4; font-size: 13px; vertical-align: middle; text-align: left; }
        .cob-grid th { background: #f8fafc; color: #475569; font-size: 11px; text-transform: uppercase; font-weight: bold; letter-spacing: 0.04em; }
        
        .badge { padding: 6px 14px; border-radius: 20px; font-size: 11px; font-weight: 800; letter-spacing: 0.05em; display: inline-flex; align-items: center; gap: 6px; text-transform: uppercase; }
        .badge-standby { background: #d97706 !important; color: #ffffff !important; border: 1px solid #b45309 !important; box-shadow: 0 2px 4px rgba(217, 119, 6, 0.25); }
        .badge-asignado { background: #16a34a !important; color: #ffffff !important; border: 1px solid #15803d !important; box-shadow: 0 2px 4px rgba(22, 163, 74, 0.25); }
        .badge-info { background: #0284c7 !important; color: #ffffff !important; border: 1px solid #0369a1; }
        .badge-warning { background: #d97706 !important; color: #ffffff !important; border: 1px solid #b45309; }

        .cob-card-head { display: flex; justify-content: space-between; align-items: center; margin-bottom: 16px; border-bottom: 1px solid #edf2f7; padding-bottom: 14px; }
        .cob-card-title { margin: 0 0 4px; font-size: 19px; color: #0f172a; font-weight: 800; }
        .cob-card-subtitle { margin: 0; color: #64748b; font-size: 12.5px; }
        
        .cob-search-card { background: #f8fafc; border: 1px solid #e2e8f0; border-radius: 9px; padding: 16px; margin-bottom: 16px; box-shadow: inset 0 1px 2px rgba(0,0,0,0.02); }
        .cob-preview-box { border: 1px solid #cbd5e1; border-radius: 8px; background: #f8fafc; padding: 14px; text-align: center; min-height: 140px; display: flex; flex-direction: column; align-items: center; justify-content: center; }
        .cob-preview-img { max-height: 320px; max-width: 100%; border-radius: 6px; border: 1px solid #cbd5e1; object-fit: contain; margin-bottom: 10px; box-shadow: 0 2px 4px rgba(0,0,0,0.06); }
        .cob-empty-state { padding: 40px 20px; text-align: center; color: #64748b; background: #f8fafc; border-radius: 8px; border: 1px dashed #cbd5e1; margin-top: 10px; }
        .cob-empty-state svg { width: 42px; height: 42px; fill: #94a3b8; margin-bottom: 10px; display: block; margin-left: auto; margin-right: auto; }
    </style>
    <link rel="stylesheet" type="text/css" href="<%= ResolveUrl("~/Content/cobranza-operaciones.css?v=20261118c") %>" />
</asp:Content>

<asp:Content ID="Content2" ContentPlaceHolderID="MainContent" runat="server">
    <div class="cob-simple-page">
        <div class="cob-page-head">
            <div class="cob-page-icon" aria-hidden="true"><svg viewBox="0 0 24 24" width="20" height="20" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round"><path d="M8 3 4 7l4 4" fill="none"></path><path d="M4 7h16" fill="none"></path><path d="m16 21 4-4-4-4" fill="none"></path><path d="M20 17H4" fill="none"></path></svg></div>
            <div>
                <div class="cob-breadcrumb">Cobranzas / Validaciones</div>
                <h1>Asignaci&oacute;n de pagos</h1>
                <p class="cob-page-subtitle">Valida el comprobante y aprueba el débito de los pagos registrados en el sistema.</p>
            </div>
        </div>

        <asp:Label ID="lblMensaje" runat="server" Visible="false" EnableViewState="false"></asp:Label>

        <!-- Pestañas de Vista (Stand By vs Asignados) -->
        <div class="cob-mode-switch">
            <asp:Button ID="btnTabStandBy" runat="server" Text="Pagos registrados (Stand By)" CssClass="cob-tab-btn is-active" OnClick="btnTabStandBy_Click" CausesValidation="false" />
            <asp:Button ID="btnTabAsignados" runat="server" Text="Pagos asignados (Validados)" CssClass="cob-tab-btn" OnClick="btnTabAsignados_Click" CausesValidation="false" />
        </div>

        <!-- Tarjeta Principal: Búsqueda y Verificación -->
        <div class="cob-simple-card cob-accent-blue">
            <div class="cob-card-head">
                <div>
                    <h2 class="cob-card-title"><asp:Label ID="lblTituloPanel" runat="server" Text="Información del pago en Stand By"></asp:Label></h2>
                    <p class="cob-card-subtitle">Busque el cliente o seleccione un pago para cargar su información y revisar el comprobante.</p>
                </div>
                <asp:Label ID="lblEstadoBadge" runat="server" CssClass="badge badge-standby" Text="EN STAND BY"></asp:Label>
            </div>

            <!-- Bloque de Búsqueda y Selección -->
            <div class="cob-search-card">
                <div style="display:grid; grid-template-columns: 1fr 1fr; gap:14px; align-items:end;">
                    <div>
                        <label class="cob-label">Buscar cliente</label>
                        <asp:TextBox ID="txtBuscarCliente" runat="server" CssClass="cob-input" AutoPostBack="true" OnTextChanged="txtBuscarCliente_TextChanged" placeholder="Escriba el nombre del cliente para buscar"></asp:TextBox>
                        <asp:Literal ID="litClientesDatalist" runat="server"></asp:Literal>
                    </div>
                    <div>
                        <label class="cob-label">Pagos encontrados</label>
                        <asp:DropDownList ID="ddlPagos" runat="server" CssClass="cob-input" AutoPostBack="true" OnSelectedIndexChanged="ddlPagos_SelectedIndexChanged">
                        </asp:DropDownList>
                    </div>
                </div>
            </div>

            <!-- Estado Inicial Vacío: Solo se muestra si NO se ha seleccionado ningún pago -->
            <div id="pnlSinSeleccion" runat="server" class="cob-empty-state">
                <svg viewBox="0 0 24 24" aria-hidden="true" style="width:34px;height:34px;stroke:#64748b;fill:none;stroke-width:2;stroke-linecap:round;stroke-linejoin:round;margin:0 auto 8px;display:block;"><circle cx="11" cy="11" r="8"></circle><path d="m21 21-4.3-4.3"></path></svg>
                <div style="font-weight: 700; color: #334155; font-size: 15px; margin-bottom: 4px;">Ningún pago seleccionado</div>
                <div style="font-size: 13px; color: #64748b;">Escriba un nombre en el buscador o elija un registro de la lista de pagos para desplegar los detalles.</div>
            </div>

            <!-- Formulario Desplegable No Editable: Se muestra únicamente al seleccionar un pago -->
            <div id="pnlFormularioDetalle" runat="server" visible="false">
                <asp:HiddenField ID="hfIdValidacion" runat="server" Value="0" />

                <div class="cob-form-grid" style="margin-top: 10px;">
                    <div class="cob-full">
                        <label class="cob-label">Cliente</label>
                        <asp:TextBox ID="txtCliente" runat="server" CssClass="cob-input cob-input-readonly" ReadOnly="true"></asp:TextBox>
                    </div>

                    <div class="cob-full" id="divDocumento" runat="server">
                        <asp:Label runat="server" CssClass="cob-label" AssociatedControlID="txtDocumento" Text="Servicio / número de proceso" />
                        <asp:TextBox ID="txtDocumento" runat="server" CssClass="cob-input cob-input-readonly" ReadOnly="true"></asp:TextBox>
                    </div>

                    <div class="cob-half">
                        <label class="cob-label">Fecha de pago</label>
                        <asp:TextBox ID="txtFechaPago" runat="server" CssClass="cob-input cob-input-readonly" ReadOnly="true"></asp:TextBox>
                    </div>

                    <div class="cob-half">
                        <label class="cob-label">Método de pago</label>
                        <asp:TextBox ID="txtMetodoPago" runat="server" CssClass="cob-input cob-input-readonly" ReadOnly="true"></asp:TextBox>
                    </div>

                    <div class="cob-half">
                        <label class="cob-label">Monto pagado</label>
                        <asp:TextBox ID="txtMonto" runat="server" CssClass="cob-input cob-input-readonly" ReadOnly="true" Font-Bold="true" ForeColor="#0056b3"></asp:TextBox>
                    </div>

                    <div class="cob-half">
                        <label class="cob-label">Referencia</label>
                        <asp:TextBox ID="txtReferencia" runat="server" CssClass="cob-input cob-input-readonly" ReadOnly="true"></asp:TextBox>
                    </div>

                    <!-- Comprobante visual integrado -->
                    <div class="cob-full">
                        <label class="cob-label">Comprobante de pago adjunto</label>
                        <div class="cob-preview-box">
                            <asp:Image ID="imgComprobante" runat="server" CssClass="cob-preview-img" Visible="false" />
                            <div>
                                <asp:HyperLink ID="lnkComprobante" runat="server" Target="_blank" CssClass="cob-btn" style="font-size:12px; padding:7px 14px;" Visible="false">Abrir comprobante completo en pestaña nueva</asp:HyperLink>
                                <asp:Label ID="lblSinComprobante" runat="server" Text="No se adjuntó comprobante de pago." ForeColor="#64748b" Visible="false"></asp:Label>
                            </div>
                        </div>
                    </div>

                    <div class="cob-full">
                        <label class="cob-label">Observación</label>
                        <asp:TextBox ID="txtObservacion" runat="server" TextMode="MultiLine" Rows="2" CssClass="cob-input cob-input-readonly" ReadOnly="true"></asp:TextBox>
                    </div>

                    <!-- Distribución global si aplica -->
                    <div class="cob-full" id="pnlDistribuciones" runat="server" visible="false">
                        <label class="cob-label">Servicios y procesos del pago global</label>
                        <asp:GridView ID="gvDistribuciones" runat="server" AutoGenerateColumns="False" CssClass="cob-grid">
                            <Columns>
                                <asp:BoundField DataField="ClienteDestino" HeaderText="Cliente destino" />
                                <asp:TemplateField HeaderText="Servicio / proceso">
                                    <ItemTemplate><%#: DescribirDestinoPago(false, Eval("NumeroProceso"), Eval("Servicio"), Eval("DocumentoExterno")) %></ItemTemplate>
                                </asp:TemplateField>
                                <asp:BoundField DataField="MontoPagado" HeaderText="Valor aplicado" DataFormatString="{0:C}" />
                            </Columns>
                        </asp:GridView>
                    </div>

                    <!-- Botón de Aprobación Final -->
                    <div class="cob-full" style="margin-top:12px; padding-top:14px; border-top:1px solid #edf2f7; display:flex; gap:10px; align-items:center;">
                        <asp:Button ID="btnAprobarPago" runat="server" Text="Aprobar asignación de pago" CssClass="cob-btn" OnClick="btnAprobarPago_Click" OnClientClick="return confirm('¿Está seguro de validar este comprobante y aprobar el pago? Una vez aprobado, se debitará el saldo en el sistema.');" />
                        <asp:Button ID="btnCerrarDetalle" runat="server" Text="Cerrar vista detallada" CssClass="cob-btn cob-btn-secondary" OnClick="btnCerrarDetalle_Click" CausesValidation="false" />
                    </div>
                </div>
            </div>
        </div>

        <!-- Tabla Resumen con todos los pagos en la categoría actual -->
        <div class="cob-simple-card">
            <div class="cob-card-head">
                <div>
                    <h2 class="cob-card-title"><asp:Label ID="lblTituloTabla" runat="server" Text="Listado de pagos"></asp:Label></h2>
                    <p class="cob-card-subtitle">Haga clic en 'Ver datos' para cargar cualquier pago directamente en el panel superior.</p>
                </div>
            </div>
            <div class="cob-table-wrap">
                <asp:GridView ID="gvPagos" runat="server" AutoGenerateColumns="False" CssClass="cob-grid" GridLines="None"
                    DataKeyNames="IdValidacion" OnRowCommand="gvPagos_RowCommand" OnRowEditing="gvPagos_RowEditing"
                    OnRowCancelingEdit="gvPagos_RowCancelingEdit" OnRowUpdating="gvPagos_RowUpdating">
                    <EmptyDataTemplate>
                        <div style="padding: 24px; text-align: center; color: #64748b;">No hay pagos registrados en esta categoría.</div>
                    </EmptyDataTemplate>
                    <Columns>
                        <asp:BoundField DataField="IdValidacion" HeaderText="Nº de pago" />
                        <asp:BoundField DataField="FechaRegistro" HeaderText="F. Registro" DataFormatString="{0:dd/MM/yyyy HH:mm}" />
                        <asp:BoundField DataField="Cliente" HeaderText="Cliente" />
                        <asp:TemplateField HeaderText="Servicio / proceso">
                            <ItemTemplate><%#: DescribirDestinoPago(Eval("EsGlobal"), Eval("NumeroProceso"), Eval("Servicio"), Eval("DocumentoExterno")) %></ItemTemplate>
                        </asp:TemplateField>
                        <asp:TemplateField HeaderText="Tipo">
                            <ItemTemplate>
                                <span class='<%# Convert.ToBoolean(Eval("EsGlobal")) ? "badge badge-info" : "badge badge-warning" %>'>
                                    <%# Convert.ToBoolean(Eval("EsGlobal")) ? "GLOBAL" : "INDIVIDUAL" %>
                                </span>
                            </ItemTemplate>
                        </asp:TemplateField>
                        <asp:TemplateField HeaderText="Fecha pago"><ItemTemplate><%# Eval("FechaPago", "{0:dd/MM/yyyy}") %></ItemTemplate><EditItemTemplate><asp:TextBox ID="txtEditFecha" runat="server" TextMode="Date" CssClass="cob-input" Text='<%# Bind("FechaPago", "{0:yyyy-MM-dd}") %>' /></EditItemTemplate></asp:TemplateField>
                        <asp:TemplateField HeaderText="Monto"><ItemTemplate><%# Eval("MontoPagado", "{0:C}") %></ItemTemplate><EditItemTemplate><asp:TextBox ID="txtEditMonto" runat="server" CssClass="cob-input" Text='<%# Bind("MontoPagado", "{0:0.00}") %>' /></EditItemTemplate></asp:TemplateField>
                        <asp:TemplateField HeaderText="Método"><ItemTemplate><%# Eval("MetodoPago") %></ItemTemplate><EditItemTemplate><asp:DropDownList ID="ddlEditMetodo" runat="server" CssClass="cob-input" SelectedValue='<%# Bind("MetodoPago") %>'><asp:ListItem Value="TRANSFERENCIA">TRANSFERENCIA</asp:ListItem><asp:ListItem Value="DEPOSITO">DEPOSITO</asp:ListItem><asp:ListItem Value="EFECTIVO">EFECTIVO</asp:ListItem><asp:ListItem Value="TARJETA">TARJETA</asp:ListItem><asp:ListItem Value="CHEQUE">CHEQUE</asp:ListItem><asp:ListItem Value="OTRO">OTRO</asp:ListItem></asp:DropDownList></EditItemTemplate></asp:TemplateField>
                        <asp:TemplateField HeaderText="Referencia"><ItemTemplate><%# Eval("Referencia") %></ItemTemplate><EditItemTemplate><asp:TextBox ID="txtEditReferencia" runat="server" CssClass="cob-input" Text='<%# Bind("Referencia") %>' /></EditItemTemplate></asp:TemplateField>
                        <asp:TemplateField HeaderText="Observación"><ItemTemplate><%# Eval("Observacion") %></ItemTemplate><EditItemTemplate><asp:TextBox ID="txtEditObservacion" runat="server" CssClass="cob-input" Text='<%# Bind("Observacion") %>' /></EditItemTemplate></asp:TemplateField>
                        <asp:TemplateField HeaderText="Acción">
                            <ItemTemplate>
                                <asp:Button ID="btnCargar" runat="server" CommandName="CargarPago" CommandArgument='<%# Eval("IdValidacion") %>' Text="Ver datos" CssClass="cob-btn" style="padding: 4px 10px; font-size: 11px; min-height: 26px;" />
                                <asp:LinkButton ID="btnEditar" runat="server" CommandName="Edit" Text="Editar" Visible='<%# Convert.ToString(Eval("Estado")) == "STAND_BY" %>' />
                                <asp:LinkButton ID="btnEliminar" runat="server" CommandName="EliminarPendiente" CommandArgument='<%# Eval("IdValidacion") %>' Text="Eliminar" Visible='<%# Convert.ToString(Eval("Estado")) == "STAND_BY" %>' OnClientClick="return confirm('¿Desea eliminar este pago pendiente?');" />
                            </ItemTemplate>
                            <EditItemTemplate><asp:LinkButton ID="btnGuardar" runat="server" CommandName="Update" Text="Guardar" /> <asp:LinkButton ID="btnCancelar" runat="server" CommandName="Cancel" Text="Cancelar" /></EditItemTemplate>
                        </asp:TemplateField>
                    </Columns>
                </asp:GridView>
            </div>
        </div>
    </div>
</asp:Content>
