<%@ Page Title="Registro de pagos" Language="C#" MasterPageFile="~/Site1.Master" AutoEventWireup="true" CodeBehind="RegistroPago.aspx.cs" Inherits="AspxMvc.GestionTributaria.Cobranza.RegistroPago" %>

<asp:Content ID="Content1" ContentPlaceHolderID="head" runat="server">
    <style>
        .cob-simple-page { padding: 18px; }
        .cob-simple-card { border: 1px solid #d6e2ea; border-radius: 10px; background: #fff; padding: 16px; margin-bottom: 16px; }
        .cob-simple-page h1 { margin: 0 0 16px; color: #163447; font-size: 24px; font-weight: 900; }
        .cob-form-grid { display: grid; grid-template-columns: repeat(4, minmax(0, 1fr)); gap: 12px; }
        .cob-full { grid-column: 1 / -1; }
        .cob-half { grid-column: span 2; }
        .cob-label { display: block; margin-bottom: 4px; color: #4e6473; font-size: 12px; font-weight: 700; text-transform: uppercase; }
        .cob-input { width: 100%; min-height: 34px; border: 1px solid #cfdce5; border-radius: 6px; padding: 7px 9px; box-sizing: border-box; }
        .cob-btn { min-height: 36px; padding: 8px 14px; border: 0; border-radius: 8px; background: #0056b3; color: #fff; font-weight: 700; cursor: pointer; }
        .cob-note { padding: 10px 12px; border-radius: 8px; margin-bottom: 14px; font-size: 13px; background: #fff8db; color: #6b5a09; border: 1px solid #ecd46b; }
        .cob-message { padding: 10px 12px; border-radius: 8px; margin-bottom: 14px; font-size: 13px; background: #eaf8ef; color: #1d5d35; border: 1px solid #95d0a8; }
        .cob-transfer-request { margin-top: 10px; padding: 12px; border: 1px solid #cbdcf2; border-radius: 8px; background: #f6f9fe; }
        .cob-transfer-request textarea { width: 100%; box-sizing: border-box; margin-top: 8px; }
        .cob-help { margin-top: 4px; color: #607180; font-size: 11px; }
        .cob-grid { width: 100%; border-collapse: collapse; }
        .cob-grid th, .cob-grid td { padding: 8px 7px; border-bottom: 1px solid #e8eff4; font-size: 12px; vertical-align: top; }
        .cob-grid th { background: #f5f9fc; color: #365062; text-align: left; font-size: 11px; text-transform: uppercase; }
        .cob-detail-grid { display: grid; grid-template-columns: repeat(4, minmax(0, 1fr)); gap: 10px 14px; }
        .cob-detail-item strong { display: block; margin-bottom: 3px; color: #607180; font-size: 11px; text-transform: uppercase; }
        .cob-detail-item span { color: #102a43; font-size: 13px; font-weight: 700; }
        .cob-mode-switch { display:flex; gap:8px; margin:0 0 14px; }
        .cob-mode-switch button { min-height:34px; border:1px solid #ccc !important; border-radius:7px; background:#e9ecef !important; background-image:none !important; color:#333 !important; padding:7px 12px; font-weight:700; cursor:pointer; box-shadow: none !important; }
        .cob-mode-switch button.is-active { background:#0056b3 !important; background-image:none !important; border-color:#004494 !important; color:#fff !important; }
        .cob-payment-mode { display:none; }
        .cob-payment-mode.is-active { display:block; }
        .cob-global-summary { display:flex; gap:12px; flex-wrap:wrap; margin:12px 0; }
        .cob-global-summary span { padding:8px 11px; border-radius:7px; background:#edf4ff; color:#17488f; font-size:13px; font-weight:700; }
        @media (max-width: 980px) {
            .cob-form-grid,
            .cob-detail-grid { grid-template-columns: 1fr; }
            .cob-half { grid-column: span 1; }
        }
    </style>
    <link rel="stylesheet" type="text/css" href="<%= ResolveUrl("~/Content/cobranza-operaciones.css?v=20261118c") %>" />
</asp:Content>

<asp:Content ID="Content2" ContentPlaceHolderID="MainContent" runat="server">
    <div class="cob-simple-page">
        <div class="cob-page-head">
            <div class="cob-page-icon" aria-hidden="true"><svg viewBox="0 0 24 24" width="20" height="20" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round"><rect width="20" height="14" x="2" y="5" rx="2" fill="none"></rect><line x1="2" x2="22" y1="10" y2="10"></line></svg></div>
            <div>
                <div class="cob-breadcrumb">
                    <% if (DesdePendientes) { %>
                    <a href="<%= ResolveUrl("~/GestionTributaria/InicioCoordinador.aspx") %>">Comercial / Pendientes</a>
                    <% } else { %>
                    Cobranzas / Operaciones
                    <% } %>
                </div>
                <h1>Registro de pagos</h1><p class="cob-page-subtitle">Registra abonos, adjunta comprobantes y consulta el historial del documento.</p>
            </div>
        </div>
        <asp:Label ID="lblSchemaWarning" runat="server" CssClass="cob-note" Visible="false"></asp:Label>
        <asp:Label ID="lblMessage" runat="server" CssClass="cob-message" Visible="false"></asp:Label>

        <asp:HiddenField ID="hfModoPago" runat="server" Value="individual" />
        <div class="cob-mode-switch"><button type="button" data-cob-mode="individual" class="is-active" onclick="cobMostrarModoPago('individual',this)">Pago individual</button><button type="button" data-cob-mode="global" onclick="cobMostrarModoPago('global',this)">Pago global</button></div>
        <div id="cobPagoIndividual" class="cob-payment-mode is-active cob-simple-card cob-accent-blue">
            <div class="cob-card-head"><div><h2 class="cob-card-title">Nuevo pago</h2><p class="cob-card-subtitle">Completa los datos del abono para actualizar la cobranza.</p></div><span class="cob-card-tag">Registro</span></div>
            <div class="cob-form-grid">
                <div class="cob-full">
                    <label class="cob-label" for="<%= txtCliente.ClientID %>">Cliente</label>
                    <asp:TextBox ID="txtCliente" runat="server" CssClass="cob-input" AutoPostBack="true" OnTextChanged="txtCliente_TextChanged" placeholder="Escriba para ver sugerencias"></asp:TextBox>
                    <asp:HiddenField ID="hfClienteId" runat="server" />
                    <asp:Literal ID="litClientesDatalist" runat="server"></asp:Literal>
                    <div class="cob-help">Escriba una parte del nombre y seleccione una sugerencia.</div>
                </div>
                <div class="cob-full">
                    <label class="cob-label" for="<%= ddlDocumento.ClientID %>">Venta / número de proceso</label>
                    <asp:DropDownList ID="ddlDocumento" runat="server" CssClass="cob-input" AutoPostBack="true" OnSelectedIndexChanged="ddlDocumento_SelectedIndexChanged"></asp:DropDownList>
                    <asp:Panel ID="pnlSolicitudCobranza" runat="server" Visible="false" CssClass="cob-transfer-request">
                        <asp:Label ID="lblSolicitudCobranza" runat="server"></asp:Label>
                        <asp:TextBox ID="txtComentarioSolicitudCobranza" runat="server" TextMode="MultiLine" Rows="2" MaxLength="1500" CssClass="cob-input" Visible="false" placeholder="Comentario obligatorio para Cobranza"></asp:TextBox>
                        <asp:Button ID="btnEnviarSolicitudCobranza" runat="server" Text="Enviar solicitud a Cobranza" CssClass="cob-btn" Visible="false" OnClick="btnEnviarSolicitudCobranza_Click" />
                    </asp:Panel>
                </div>
                <div class="cob-half">
                    <label class="cob-label" for="<%= txtFechaPago.ClientID %>">Fecha de pago</label>
                    <asp:TextBox ID="txtFechaPago" runat="server" TextMode="Date" CssClass="cob-input"></asp:TextBox>
                </div>
                <div class="cob-half">
                    <label class="cob-label" for="<%= ddlMetodoPago.ClientID %>">Metodo de pago</label>
                    <asp:DropDownList ID="ddlMetodoPago" runat="server" CssClass="cob-input">
                        <asp:ListItem Value="">Seleccione</asp:ListItem>
                        <asp:ListItem Value="TRANSFERENCIA">TRANSFERENCIA</asp:ListItem>
                        <asp:ListItem Value="DEPOSITO">DEPOSITO</asp:ListItem>
                        <asp:ListItem Value="EFECTIVO">EFECTIVO</asp:ListItem>
                        <asp:ListItem Value="TARJETA">TARJETA</asp:ListItem>
                        <asp:ListItem Value="CHEQUE">CHEQUE</asp:ListItem>
                        <asp:ListItem Value="OTRO">OTRO</asp:ListItem>
                    </asp:DropDownList>
                </div>
                <div>
                    <label class="cob-label" for="<%= txtMonto.ClientID %>">Monto pagado</label>
                    <asp:TextBox ID="txtMonto" runat="server" CssClass="cob-input"></asp:TextBox>
                </div>
                <div>
                    <label class="cob-label" for="<%= txtReferencia.ClientID %>">Referencia</label>
                    <asp:TextBox ID="txtReferencia" runat="server" CssClass="cob-input"></asp:TextBox>
                </div>
                <div class="cob-half">
                    <label class="cob-label" for="<%= fuComprobante.ClientID %>">Comprobante</label>
                    <asp:FileUpload ID="fuComprobante" runat="server" CssClass="cob-input" accept=".jpg,.jpeg,.jpe,.png,.gif,.bmp,.webp,.tif,.tiff,image/jpeg,image/png,image/gif,image/bmp,image/webp,image/tiff" />
                    <div class="cob-help">Formatos permitidos: imágenes JPG, JPEG, JPE, PNG, GIF, BMP, WEBP o TIFF. Máximo 8 MB. Obligatorio para Tercera Edad Grupo 2.</div>
                </div>
                <div class="cob-full">
                    <label class="cob-label" for="<%= txtObservacion.ClientID %>">Observacion</label>
                    <asp:TextBox ID="txtObservacion" runat="server" TextMode="MultiLine" CssClass="cob-input" Rows="3"></asp:TextBox>
                </div>
                <div>
                    <asp:Button ID="btnGuardar" runat="server" Text="Registrar pago" CssClass="cob-btn" OnClick="btnGuardar_Click" />
                </div>
            </div>
        </div>

        <div id="cobPagoGlobal" class="cob-payment-mode"><div class="cob-simple-card cob-accent-blue">
            <div class="cob-card-head"><div><h2 class="cob-card-title">Pago global</h2><p class="cob-card-subtitle">Registra un pago de un cliente y distribúyelo entre varios servicios o clientes.</p></div><span class="cob-card-tag">Cartera global</span></div>
            <asp:Label ID="lblPagoGlobalWarning" runat="server" CssClass="cob-note" Visible="false"></asp:Label>
            <div class="cob-form-grid">
                                <div class="cob-full" style="margin-bottom:5px;"><label class="cob-label" for="<%= txtClienteGlobal.ClientID %>">Cliente de pago global</label><asp:TextBox ID="txtClienteGlobal" runat="server" CssClass="cob-input" AutoPostBack="true" OnTextChanged="txtClienteGlobal_TextChanged" placeholder="Cliente que realiza el pago"></asp:TextBox><asp:HiddenField ID="hfClienteGlobalId" runat="server"/><asp:Literal ID="litClientesGlobalDatalist" runat="server"/><div class="cob-help">El saldo que no se distribuya quedar como cartera a favor de este cliente.</div></div>
                <div><label class="cob-label" for="<%= txtMontoGlobal.ClientID %>">Monto global</label><asp:TextBox ID="txtMontoGlobal" runat="server" CssClass="cob-input" AutoPostBack="true" OnTextChanged="txtMontoGlobal_TextChanged"></asp:TextBox></div>
                <div><label class="cob-label" for="<%= txtFechaPagoGlobal.ClientID %>">Fecha de pago</label><asp:TextBox ID="txtFechaPagoGlobal" runat="server" TextMode="Date" CssClass="cob-input"></asp:TextBox></div>
                <div><label class="cob-label" for="<%= ddlMetodoPagoGlobal.ClientID %>">Método de pago</label><asp:DropDownList ID="ddlMetodoPagoGlobal" runat="server" CssClass="cob-input"><asp:ListItem Value="">Seleccione</asp:ListItem><asp:ListItem Value="TRANSFERENCIA">TRANSFERENCIA</asp:ListItem><asp:ListItem Value="DEPOSITO">DEPOSITO</asp:ListItem><asp:ListItem Value="EFECTIVO">EFECTIVO</asp:ListItem><asp:ListItem Value="TARJETA">TARJETA</asp:ListItem><asp:ListItem Value="CHEQUE">CHEQUE</asp:ListItem><asp:ListItem Value="OTRO">OTRO</asp:ListItem></asp:DropDownList></div>
                <div><label class="cob-label" for="<%= txtReferenciaGlobal.ClientID %>">Referencia</label><asp:TextBox ID="txtReferenciaGlobal" runat="server" CssClass="cob-input"></asp:TextBox></div>
                <div class="cob-full" style="padding:15px; border-radius:6px; margin-bottom:15px; border:1px solid #dcdcdc; margin-top:20px;">
                    <div style="font-size:13px; font-weight:600; color:#2c3e50; margin-bottom:10px;">Pago de servicios propios (Opcional)</div>
                    <div style="display:grid; grid-template-columns:1fr 150px auto; gap:10px; align-items:end;">
                        <div>
                            <label class="cob-label" for="<%= ddlServicioPropio.ClientID %>">Servicio / n&#250;mero de proceso</label>
                            <asp:DropDownList ID="ddlServicioPropio" runat="server" CssClass="cob-input"></asp:DropDownList>
                        </div>
                        <div>
                            <label class="cob-label" for="<%= txtMontoServicioPropio.ClientID %>">Valor a aplicar</label>
                            <asp:TextBox ID="txtMontoServicioPropio" runat="server" CssClass="cob-input"></asp:TextBox>
                        </div>
                        <div>
                            <asp:Button ID="btnAgregarServicioPropio" runat="server" Text="Agregar a la lista" CssClass="cob-btn" OnClick="btnAgregarServicioPropio_Click"/>
                        </div>
                    </div>
                </div>
                <div class="cob-half"><label class="cob-label" for="<%= fuComprobanteGlobal.ClientID %>">Comprobante</label><asp:FileUpload ID="fuComprobanteGlobal" runat="server" CssClass="cob-input" accept=".jpg,.jpeg,.jpe,.png,.gif,.bmp,.webp,.tif,.tiff,image/jpeg,image/png,image/gif,image/bmp,image/webp,image/tiff"/><div class="cob-help">Solo imágenes. Máximo 8 MB. Obligatorio para Tercera Edad Grupo 2.</div></div>
                <div class="cob-full"><label class="cob-label" for="<%= txtObservacionGlobal.ClientID %>">Observación</label><asp:TextBox ID="txtObservacionGlobal" runat="server" TextMode="MultiLine" CssClass="cob-input" Rows="2"></asp:TextBox></div>
            </div>
        </div>

        <div class="cob-simple-card cob-accent-orange" style="margin-top:20px;">
            <div class="cob-card-head"><div><h2 class="cob-card-title">Distribuci&#243;n de fondos</h2><p class="cob-card-subtitle">Asigna el pago a m&#250;ltiples servicios o clientes.</p></div><span class="cob-card-tag">Distribuci&#243;n</span></div>
            <div class="cob-global-summary" style="margin-bottom:15px;"><span>Saldo disponible registrado: <strong>$<asp:Label ID="lblSaldoGlobal" runat="server" Text="0.00"/></strong></span><span>Distribuido: <strong>$<asp:Label ID="lblTotalDistribuido" runat="server" Text="0.00"/></strong></span><span>Saldo por asignar: <strong>$<asp:Label ID="lblSaldoPorAsignar" runat="server" Text="0.00"/></strong></span></div>
            
            <div class="cob-form-grid">
                <div class="cob-half">
                    <div style="display:flex; justify-content:space-between; align-items:baseline;">
                        <label class="cob-label" for="<%= txtClienteDestinoGlobal.ClientID %>">Cliente destino</label>
                        <asp:LinkButton ID="btnUsarClienteGlobal" runat="server" Text="Usar cliente global" OnClick="btnUsarClienteGlobal_Click" CausesValidation="false" style="font-size:12px; text-decoration:none; color:#0056b3;"></asp:LinkButton>
                    </div>
                    <asp:TextBox ID="txtClienteDestinoGlobal" runat="server" CssClass="cob-input" AutoPostBack="true" OnTextChanged="txtClienteDestinoGlobal_TextChanged" placeholder="Cliente del servicio a pagar"></asp:TextBox>
                    <asp:HiddenField ID="hfClienteDestinoGlobalId" runat="server"/>
                    <asp:Literal ID="litClientesDestinoDatalist" runat="server"/>
                </div>
                <div class="cob-half"><label class="cob-label" for="<%= ddlDocumentoDestinoGlobal.ClientID %>">Servicio / número de proceso</label><asp:DropDownList ID="ddlDocumentoDestinoGlobal" runat="server" CssClass="cob-input"></asp:DropDownList></div>
                <div><label class="cob-label" for="<%= txtMontoDistribucionGlobal.ClientID %>">Valor a aplicar</label><asp:TextBox ID="txtMontoDistribucionGlobal" runat="server" CssClass="cob-input"></asp:TextBox></div>
                <div><asp:Button ID="btnAgregarDistribucionGlobal" runat="server" Text="Agregar distribución" CssClass="cob-btn" OnClick="btnAgregarDistribucionGlobal_Click" /></div>
            </div>
            <div class="cob-table-wrap" style="margin-top:12px"><asp:GridView ID="gvDistribucionesGlobales" runat="server" AutoGenerateColumns="False" CssClass="cob-grid" OnRowCommand="gvDistribucionesGlobales_RowCommand"><Columns><asp:BoundField DataField="Cliente" HeaderText="Cliente destino"/><asp:BoundField DataField="Documento" HeaderText="Servicio / proceso"/><asp:BoundField DataField="Monto" HeaderText="Valor aplicado" DataFormatString="{0:N2}"/><asp:ButtonField ButtonType="Button" Text="Quitar" CommandName="Quitar"/></Columns></asp:GridView></div>
            <div style="margin-top:12px"><asp:Button ID="btnRegistrarPagoGlobal" runat="server" Text="Registrar pago global" CssClass="cob-btn" OnClick="btnRegistrarPagoGlobal_Click" /></div>
        </div>

        </div>
        <div class="cob-simple-card cob-accent-green">
            <div class="cob-card-head"><div><h2 class="cob-card-title">Resumen del documento</h2><p class="cob-card-subtitle">Consulta rápidamente el estado antes de registrar un pago.</p></div><span class="cob-card-tag">Cartera</span></div>
            <div class="cob-detail-grid">
                <div class="cob-detail-item"><strong>Cliente</strong><span><asp:Label ID="lblCliente" runat="server" Text="-"></asp:Label></span></div>
                <div class="cob-detail-item"><strong>N.º proceso</strong><span><asp:Label ID="lblDocumento" runat="server" Text="-"></asp:Label></span></div>
                <div class="cob-detail-item"><strong>Saldo total</strong><span><asp:Label ID="lblMontoOriginal" runat="server" Text="0.00"></asp:Label></span></div>
                <div class="cob-detail-item"><strong>Saldo pendiente</strong><span><asp:Label ID="lblSaldoPendiente" runat="server" Text="0.00"></asp:Label></span></div>
                <div class="cob-detail-item"><strong>Estado</strong><span><asp:Label ID="lblEstadoDocumento" runat="server" Text="-"></asp:Label></span></div>
                <div class="cob-detail-item"><strong>Vencimiento</strong><span><asp:Label ID="lblFechaVencimiento" runat="server" Text="-"></asp:Label></span></div>
                <div class="cob-detail-item"><strong>Dias mora</strong><span><asp:Label ID="lblDiasMora" runat="server" Text="0"></asp:Label></span></div>
            </div>
        </div>

        <div class="cob-simple-card cob-accent-orange">
            <div class="cob-card-head"><div><h2 class="cob-card-title">Pagos registrados</h2><p class="cob-card-subtitle">Historial de pagos y comprobantes del documento seleccionado.</p></div><span class="cob-card-tag">Historial</span></div>
            <div style="display:flex; gap:10px; align-items:end; margin-bottom:12px;">
                <div style="flex:1;">
                    <label class="cob-label" for="<%= txtMotivoAnulacion.ClientID %>">Motivo para anular un pago</label>
                    <asp:TextBox ID="txtMotivoAnulacion" runat="server" CssClass="cob-input" placeholder="Obligatorio al anular"></asp:TextBox>
                </div>
            </div>
            <div class="cob-table-wrap"><asp:GridView ID="gvPagos" runat="server" AutoGenerateColumns="False" DataKeyNames="IdPago" CssClass="cob-grid" OnRowCommand="gvPagos_RowCommand">
                <Columns>
                    <asp:BoundField DataField="FechaPago" HeaderText="Fecha pago" DataFormatString="{0:dd/MM/yyyy}" />
                    <asp:BoundField DataField="MontoPagado" HeaderText="Monto" DataFormatString="{0:N2}" />
                    <asp:BoundField DataField="MetodoPago" HeaderText="Metodo" />
                    <asp:BoundField DataField="Referencia" HeaderText="Referencia" />
                    <asp:BoundField DataField="UsuarioRegistroNombre" HeaderText="Registrado por" />
                    <asp:TemplateField HeaderText="Comprobante">
                        <ItemTemplate>
                            <asp:HyperLink ID="hlComprobante" runat="server" NavigateUrl='<%# Eval("RutaArchivo") %>' Target="_blank" Text='<%# string.IsNullOrWhiteSpace(Convert.ToString(Eval("RutaArchivo"))) ? "-" : "Ver archivo" %>'></asp:HyperLink>
                        </ItemTemplate>
                    </asp:TemplateField>
                    <asp:ButtonField ButtonType="Button" CommandName="AnularPago" Text="Anular" />
                </Columns>
            </asp:GridView></div>
        </div>

        <div class="cob-simple-card cob-accent-blue">
            <div class="cob-card-head"><div><h2 class="cob-card-title">Pagos ingresados pendientes</h2><p class="cob-card-subtitle">Registros enviados a Stand By. Puede corregirlos o eliminarlos antes de su aprobación.</p></div><span class="cob-card-tag">Stand By</span></div>
            <div class="cob-table-wrap">
                <asp:GridView ID="gvPendientesIngresados" runat="server" AutoGenerateColumns="False" DataKeyNames="IdValidacion" CssClass="cob-grid"
                    OnRowEditing="gvPendientesIngresados_RowEditing" OnRowCancelingEdit="gvPendientesIngresados_RowCancelingEdit"
                    OnRowUpdating="gvPendientesIngresados_RowUpdating" OnRowCommand="gvPendientesIngresados_RowCommand">
                    <EmptyDataTemplate><div style="padding:20px;text-align:center;color:#64748b;">No hay pagos pendientes de asignación.</div></EmptyDataTemplate>
                    <Columns>
                        <asp:BoundField DataField="IdValidacion" HeaderText="ID" ReadOnly="true" />
                        <asp:BoundField DataField="Cliente" HeaderText="Cliente" ReadOnly="true" />
                        <asp:CheckBoxField DataField="EsGlobal" HeaderText="Global" ReadOnly="true" />
                        <asp:TemplateField HeaderText="Fecha pago"><ItemTemplate><%# Eval("FechaPago", "{0:dd/MM/yyyy}") %></ItemTemplate><EditItemTemplate><asp:TextBox ID="txtEditFecha" runat="server" TextMode="Date" CssClass="cob-input" Text='<%# Bind("FechaPago", "{0:yyyy-MM-dd}") %>' /></EditItemTemplate></asp:TemplateField>
                        <asp:TemplateField HeaderText="Monto"><ItemTemplate><%# Eval("MontoPagado", "{0:N2}") %></ItemTemplate><EditItemTemplate><asp:TextBox ID="txtEditMonto" runat="server" CssClass="cob-input" Text='<%# Bind("MontoPagado", "{0:0.00}") %>' /></EditItemTemplate></asp:TemplateField>
                        <asp:TemplateField HeaderText="Método"><ItemTemplate><%# Eval("MetodoPago") %></ItemTemplate><EditItemTemplate><asp:DropDownList ID="ddlEditMetodo" runat="server" CssClass="cob-input" SelectedValue='<%# Bind("MetodoPago") %>'><asp:ListItem Value="TRANSFERENCIA">TRANSFERENCIA</asp:ListItem><asp:ListItem Value="DEPOSITO">DEPOSITO</asp:ListItem><asp:ListItem Value="EFECTIVO">EFECTIVO</asp:ListItem><asp:ListItem Value="TARJETA">TARJETA</asp:ListItem><asp:ListItem Value="CHEQUE">CHEQUE</asp:ListItem><asp:ListItem Value="OTRO">OTRO</asp:ListItem></asp:DropDownList></EditItemTemplate></asp:TemplateField>
                        <asp:TemplateField HeaderText="Referencia"><ItemTemplate><%# Eval("Referencia") %></ItemTemplate><EditItemTemplate><asp:TextBox ID="txtEditReferencia" runat="server" CssClass="cob-input" Text='<%# Bind("Referencia") %>' /></EditItemTemplate></asp:TemplateField>
                        <asp:TemplateField HeaderText="Observación"><ItemTemplate><%# Eval("Observacion") %></ItemTemplate><EditItemTemplate><asp:TextBox ID="txtEditObservacion" runat="server" CssClass="cob-input" Text='<%# Bind("Observacion") %>' /></EditItemTemplate></asp:TemplateField>
                        <asp:BoundField DataField="UsuarioRegistroNombre" HeaderText="Registrado por" ReadOnly="true" />
                        <asp:CommandField ShowEditButton="true" EditText="Editar" UpdateText="Guardar" CancelText="Cancelar" />
                        <asp:TemplateField HeaderText="Eliminar"><ItemTemplate><asp:LinkButton ID="btnEliminarPendiente" runat="server" CommandName="EliminarPendiente" CommandArgument='<%# Eval("IdValidacion") %>' Text="Eliminar" OnClientClick="return confirm('¿Desea eliminar este pago pendiente?');" /></ItemTemplate></asp:TemplateField>
                    </Columns>
                </asp:GridView>
            </div>
        </div>
    </div>
    <script type="text/javascript">
        function cobMostrarModoPago(modo, boton) { 
    var individual=document.getElementById('cobPagoIndividual'), global=document.getElementById('cobPagoGlobal'); 
    if(individual) individual.classList.toggle('is-active',modo==='individual'); 
    if(global) global.classList.toggle('is-active',modo==='global'); 
    var botones=document.querySelectorAll('.cob-mode-switch button'); 
    for(var i=0;i<botones.length;i++) {
        botones[i].classList.remove('is-active'); 
        botones[i].setAttribute('style', 'background-color: #e9ecef !important; background-image: none !important; border: 1px solid #ccc !important; color: #333 !important; min-height:34px; border-radius:7px; padding:7px 12px; font-weight:700; cursor:pointer; box-shadow:none !important;');
    }
    if(!boton) boton=document.querySelector('.cob-mode-switch button[data-cob-mode="' + modo + '"]'); 
    if(boton) {
        boton.classList.add('is-active'); 
        boton.setAttribute('style', 'background-color: #0056b3 !important; background-image: none !important; border: 1px solid #004494 !important; color: #fff !important; min-height:34px; border-radius:7px; padding:7px 12px; font-weight:700; cursor:pointer; box-shadow:none !important;');
    }
    var modoPago=document.getElementById('<%= hfModoPago.ClientID %>'); 
    if(modoPago) modoPago.value=modo; 
}
        document.addEventListener('DOMContentLoaded', function () { var modoPago=document.getElementById('<%= hfModoPago.ClientID %>'); cobMostrarModoPago(modoPago && modoPago.value === 'global' ? 'global' : 'individual', null); });
    </script>
</asp:Content>
