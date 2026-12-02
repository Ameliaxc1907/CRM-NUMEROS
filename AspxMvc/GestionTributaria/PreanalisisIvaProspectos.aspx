<%@ Page Title="Preanálisis de IVA de prospectos" Language="C#" MasterPageFile="~/Site1.Master" AutoEventWireup="true" CodeBehind="PreanalisisIvaProspectos.aspx.cs" Inherits="AspxMvc.GestionTributaria.PreanalisisIvaProspectos" Culture="es-EC" UICulture="es-EC" %>

<asp:Content ID="EstilosPreanalisis" ContentPlaceHolderID="head" runat="server">
    <link href="<%= ResolveUrl("~/Content/crm-preanalisis.css") %>" rel="stylesheet" />
</asp:Content>
<asp:Content ID="Contenido" ContentPlaceHolderID="MainContent" runat="server">
    <div class="crm-flow pa-page">
        <header class="crm-flow-header">
            <h1>Preanálisis de IVA</h1>
            <nav class="crm-flow-actions" aria-label="Preanálisis de IVA">
                <asp:HyperLink ID="lnkBandeja" runat="server" CssClass="crm-flow-button" NavigateUrl="~/GestionTributaria/PreanalisisIvaProspectos.aspx">Volver a la bandeja</asp:HyperLink>
                <asp:HyperLink ID="lnkProspectos" runat="server" CssClass="crm-flow-button" NavigateUrl="~/GestionTributaria/CrmProspectos.aspx">Ir a Prospectos</asp:HyperLink>
            </nav>
        </header>

        <asp:Label ID="lblMensaje" runat="server" Visible="false" role="alert" />
        <asp:Panel ID="pnlBandeja" runat="server" Visible="false" CssClass="crm-flow-card pa-queue">
            <div class="pa-section-head"><h2>Solicitudes de preanálisis</h2></div>
            <asp:Label ID="lblVacia" runat="server" CssClass="pa-empty" Text="No hay solicitudes para mostrar." />
            <asp:Repeater ID="rptSolicitudes" runat="server">
                <HeaderTemplate>
                    <div class="crm-flow-scroll" role="region" aria-label="Solicitudes de preanálisis" tabindex="0">
                        <table class="pa-table">
                            <thead><tr><th scope="col">Prospecto</th><th scope="col">Tipo</th><th scope="col">Estado</th><th scope="col">Solicitante</th><th scope="col">Analista</th><th scope="col">Acción</th></tr></thead>
                            <tbody>
                </HeaderTemplate>
                <ItemTemplate>
                    <tr>
                        <th scope="row">
                            <%#: Identificacion(Eval("ruc"), Eval("nombre")) %>
                            <asp:Label runat="server" CssClass="crm-flow-help" Visible='<%# Eval("OportunidadId") != DBNull.Value %>'
                                Text='<%# Eval("OportunidadId", " · Oportunidad #{0}") %>' />
                        </th>
                        <td><%# EtiquetaTipo(Eval("TipoProspecto")) %></td>
                        <td>
                            <span class="pa-status" data-estado="<%#: Eval("Estado") %>"><%# EtiquetaEstado(Eval("Estado")) %></span>
                            <asp:Label runat="server" CssClass="pa-unread" Text="Resultado nuevo"
                                Visible='<%# VerAviso(Eval("ResultadoPendienteLectura")) %>' />
                        </td>
                        <td><%#: Eval("Solicitante") %></td>
                        <td><%#: Eval("Analista") %></td>
                        <td><a class="crm-flow-button" href="<%# Ruta("solicitud", Eval("Id")) %>">Abrir solicitud</a></td>
                    </tr>
                </ItemTemplate>
                <FooterTemplate></tbody></table></div></FooterTemplate>
            </asp:Repeater>
            <div class="pa-pagination crm-flow-actions">
                <asp:HyperLink ID="lnkAnterior" runat="server" CssClass="crm-flow-button">Anterior</asp:HyperLink>
                <asp:HyperLink ID="lnkSiguiente" runat="server" CssClass="crm-flow-button">Siguiente</asp:HyperLink>
            </div>
        </asp:Panel>

        <asp:Panel ID="pnlDetalle" runat="server" Visible="false" CssClass="pa-detail">
            <div class="crm-flow-card pa-summary">
                <div>
                    <h2><asp:Literal ID="litProspecto" runat="server" Mode="Encode" /></h2>
                    <p class="pa-summary-type"><asp:Literal ID="litTipo" runat="server" Mode="Encode" /></p>
                </div>
                <span class="pa-status"><asp:Literal ID="litEstado" runat="server" Mode="Encode" /></span>
            </div>

            <asp:Panel ID="pnlResultado" runat="server" Visible="false" CssClass="crm-flow-card pa-section pa-result">
                <h2><asp:Literal ID="litTituloResultado" runat="server" Text="Resultado del preanálisis" /></h2>
                <asp:Panel ID="pnlEstimacion" runat="server" CssClass="pa-fields pa-fields-two">
                    <div class="pa-metric"><span>Valor tentativo</span><strong><asp:Literal ID="litValor" runat="server" Mode="Encode" /></strong></div>
                    <div class="pa-metric"><span>Período</span><strong><asp:Literal ID="litPeriodo" runat="server" Mode="Encode" /></strong></div>
                </asp:Panel>
                <p class="pa-notes"><asp:Literal ID="litObservaciones" runat="server" Mode="Encode" /></p>
                <div class="crm-flow-actions pa-footer">
                    <asp:Button ID="btnMarcarLeido" runat="server" Text="Marcar resultado como leído" OnClick="MarcarLeido_Click" CssClass="crm-flow-button" />
                    <asp:Button ID="btnCrearClienteContinuar" runat="server" Text="Crear cliente y continuar"
                        OnClick="CrearClienteContinuar_Click" CssClass="crm-flow-button crm-flow-primary" Visible="false" CausesValidation="false" />
                </div>
            </asp:Panel>

            <asp:Repeater ID="rptAdjuntos" runat="server">
                <HeaderTemplate>
                    <section class="crm-flow-card pa-section">
                        <h2>Documentos adjuntos</h2>
                        <ul class="pa-document-list">
                </HeaderTemplate>
                <ItemTemplate>
                    <li>
                        <div><strong><%#: Eval("Nombre") %></strong><span><%# (bool)Eval("Declaracion") ? (EsRentaSolicitud ? "Declaración de Renta" : "Declaración de IVA") : "Documento adicional" %></span></div>
                        <div class="crm-flow-actions">
                            <a class="crm-flow-button" href="<%# Ruta("archivo", Eval("Id")) + "&ver=1" %>" target="_blank" rel="noopener noreferrer"
                                style="<%# EsPrevisualizable(Eval("Nombre")) ? "" : "display:none;" %>"
                                aria-label='<%#: Eval("Nombre", "Ver {0}") %>'>Ver</a>
                            <a class="crm-flow-button" href="<%# Ruta("archivo", Eval("Id")) %>"
                                aria-label='<%#: Eval("Nombre", "Descargar {0}") %>'>Descargar</a>
                        </div>
                    </li>
                </ItemTemplate>
                <FooterTemplate></ul></section></FooterTemplate>
            </asp:Repeater>

            <asp:Panel ID="pnlEnvio" runat="server" Visible="false" CssClass="crm-flow-card pa-section pa-form">
                <h2>Datos de la solicitud</h2>
                <div class="crm-flow-field pa-compact">
                    <asp:Label runat="server" AssociatedControlID="ddlTipo" Text="Tipo de prospecto" />
                    <asp:DropDownList ID="ddlTipo" runat="server" CssClass="crm-flow-control">
                        <asp:ListItem Value="">Seleccione el tipo</asp:ListItem>
                        <asp:ListItem Value="NATURAL">Persona natural</asp:ListItem>
                        <asp:ListItem Value="EMPRESA">Empresa</asp:ListItem>
                    </asp:DropDownList>
                </div>

                <asp:Panel ID="pnlCapturaSri" runat="server" CssClass="pa-sri">
                    <h3>Acceso al SRI</h3>
                    <asp:CheckBox ID="chkSri" runat="server" CssClass="pa-check" Text="El prospecto proporcionó acceso al SRI" />
                    <div class="pa-sri-fields">
                        <p class="crm-flow-help"><asp:Literal ID="litAyudaSri" runat="server"
                            Text="Ingrese las credenciales que compartió el prospecto." /></p>
                        <div class="pa-fields pa-fields-two">
                            <div class="crm-flow-field">
                                <asp:Label runat="server" AssociatedControlID="txtUsuarioSri" Text="Usuario del SRI" />
                                <asp:TextBox ID="txtUsuarioSri" runat="server" EnableViewState="false" MaxLength="50" autocomplete="off" CssClass="crm-flow-control" />
                            </div>
                            <div class="crm-flow-field">
                                <asp:Label runat="server" AssociatedControlID="txtClaveSri" Text="Contraseña del SRI" />
                                <asp:TextBox ID="txtClaveSri" runat="server" EnableViewState="false" ValidateRequestMode="Disabled"
                                    MaxLength="50" TextMode="Password" autocomplete="new-password" CssClass="crm-flow-control" />
                            </div>
                        </div>
                    </div>
                </asp:Panel>
                <asp:Label ID="lblConectarHttps" runat="server" Visible="false" CssClass="crm-flow-help"
                    Text="Para utilizar credenciales del SRI, abra el CRM mediante HTTPS." />

                <asp:Panel ID="pnlRentaPeriodosEnvio" runat="server" Visible="false" style="margin:10px 0;padding:10px;border:1px solid #bfdbfe;border-radius:8px;background:#f8fafc;">
                    <div style="font-size:12px;font-weight:700;color:#0c4a6e;margin-bottom:6px;">Ejercicios fiscales solicitados *</div>
                    <asp:CheckBoxList ID="cblRentaPeriodosEnvio" runat="server" RepeatDirection="Horizontal" RepeatLayout="Flow" />
                    <p class="crm-flow-help" style="margin:4px 0 0 0;">Seleccione uno o varios años dentro de los últimos 3 años y el año actual.</p>
                </asp:Panel>

                <div class="pa-uploads">
                    <div class="pa-upload-head"><h3>Documentos para revisión</h3><p class="crm-flow-help">Hasta 8 MB en total por envío</p></div>
                    <div class="pa-fields pa-fields-two">
                        <div class="crm-flow-field pa-upload">
                            <label for="<%= fuDeclaraciones.ClientID %>"><%= EsRentaSolicitud ? "Declaraciones de Impuesto a la Renta" : "Tres últimas declaraciones de IVA" %></label>
                            <p class="crm-flow-help"><%= EsRentaSolicitud ? "PDF de los ejercicios seleccionados, si están disponibles." : "PDF. Requeridas si el prospecto no proporciona acceso al SRI." %></p>
                            <asp:FileUpload ID="fuDeclaraciones" runat="server" AllowMultiple="true" accept=".pdf" />
                        </div>
                        <div class="crm-flow-field pa-upload">
                            <asp:Label runat="server" AssociatedControlID="fuAdicionales" Text="Documentos adicionales" />
                            <p class="crm-flow-help">Opcionales. PDF, PNG, JPG, Excel (.xlsx), Word (.docx), XML o CSV.</p>
                            <asp:FileUpload ID="fuAdicionales" runat="server" AllowMultiple="true" accept=".pdf,.png,.jpg,.jpeg,.xlsx,.docx,.xml,.csv" />
                        </div>
                    </div>
                </div>

                <div class="crm-flow-actions pa-footer">
                    <asp:Button ID="btnEnviar" runat="server" Text="Enviar a Análisis" CssClass="crm-flow-button crm-flow-primary" OnClick="Enviar_Click" />
                </div>
            </asp:Panel>

            <asp:Panel ID="pnlAsignacion" runat="server" Visible="false" CssClass="crm-flow-card pa-section">
                <h2>Asignación</h2>
                <div class="pa-assignment">
                    <div class="crm-flow-field pa-compact">
                        <asp:Label runat="server" AssociatedControlID="ddlAnalista" Text="Analista responsable" />
                        <asp:DropDownList ID="ddlAnalista" runat="server" CssClass="crm-flow-control" />
                    </div>
                    <div class="crm-flow-actions">
                        <asp:Button ID="btnAsignar" runat="server" Text="Asignar" CssClass="crm-flow-button crm-flow-primary" OnClick="Asignar_Click" />
                        <asp:Button ID="btnTomar" runat="server" Text="Tomar solicitud" CssClass="crm-flow-button" OnClick="Tomar_Click" />
                    </div>
                </div>
            </asp:Panel>

            <asp:Panel ID="pnlAccesoSri" runat="server" Visible="false" CssClass="crm-flow-card pa-section">
                <div class="pa-upload-head">
                    <h2>Acceso al SRI</h2>
                    <asp:Button ID="btnVerSri" runat="server" Text="Ver credenciales" CssClass="crm-flow-button" OnClick="VerSri_Click" />
                </div>
                <asp:Panel ID="pnlDatosSri" runat="server" EnableViewState="false" Visible="false" CssClass="pa-fields pa-fields-two">
                    <div class="pa-metric"><span>Usuario</span><strong><asp:Literal ID="litUsuarioSri" runat="server" Mode="Encode" /></strong></div>
                    <div class="pa-metric"><span>Contraseña</span><strong><asp:Literal ID="litClaveSri" runat="server" Mode="Encode" /></strong></div>
                </asp:Panel>
            </asp:Panel>

            <asp:Panel ID="pnlAccesoAnalisisRentaPre" runat="server" Visible="false" CssClass="crm-flow-card pa-section" style="background:#f0f9ff;border-color:#7dd3fc;">
                <div style="display:flex;justify-content:space-between;align-items:center;flex-wrap:wrap;gap:12px;">
                    <div>
                        <h2 style="margin:0 0 4px 0;color:#0c4a6e;">Análisis documental de renta</h2>
                        <p class="crm-flow-help" style="margin:0;"><asp:Literal ID="litResumenRentaPre" runat="server" Mode="Encode" /></p>
                    </div>
                    <asp:HyperLink ID="hlAbrirAnalisisRentaPre" runat="server" CssClass="crm-flow-button crm-flow-primary" Text="Abrir análisis de Renta" />
                </div>
            </asp:Panel>

            <asp:Panel ID="pnlRegistroResultado" runat="server" Visible="false" CssClass="crm-flow-card pa-section pa-review">
                <h2>Registrar resultado</h2>
                <p class="crm-flow-help">Revise la casilla 617 de la última declaración de IVA y, cuando corresponda, las declaraciones anteriores.</p>
                <div class="crm-flow-field pa-compact pa-outcome">
                    <asp:Label runat="server" AssociatedControlID="ddlResultado" Text="Resultado" />
                    <asp:DropDownList ID="ddlResultado" runat="server" CssClass="crm-flow-control">
                        <asp:ListItem Value="">Seleccione el resultado</asp:ListItem>
                        <asp:ListItem Value="FAVORABLE">Preanálisis favorable</asp:ListItem>
                        <asp:ListItem Value="INCOMPLETO">Información incompleta</asp:ListItem>
                        <asp:ListItem Value="SIN_CREDITO">Sin crédito tributario identificado</asp:ListItem>
                    </asp:DropDownList>
                </div>
                <div class="pa-fields pa-fields-three pa-estimate-inputs">
                    <div class="crm-flow-field">
                        <asp:Label runat="server" AssociatedControlID="txtValor" Text="Valor tentativo (USD)" />
                        <asp:TextBox ID="txtValor" runat="server" TextMode="Number" min="0.01" step="0.01" CssClass="crm-flow-control" />
                    </div>
                    <div class="crm-flow-field">
                        <asp:Label runat="server" AssociatedControlID="txtInicio" Text="Período inicial" />
                        <asp:TextBox ID="txtInicio" runat="server" TextMode="Month" CssClass="crm-flow-control" />
                    </div>
                    <div class="crm-flow-field">
                        <asp:Label runat="server" AssociatedControlID="txtFin" Text="Período final" />
                        <asp:TextBox ID="txtFin" runat="server" TextMode="Month" CssClass="crm-flow-control" />
                    </div>
                </div>
                <div class="crm-flow-field">
                    <asp:Label runat="server" AssociatedControlID="txtObservaciones" Text="Observaciones" />
                    <asp:TextBox ID="txtObservaciones" runat="server" TextMode="MultiLine" Rows="4" maxlength="2000" CssClass="crm-flow-control" />
                    <p class="crm-flow-help">Si falta información, indique qué debe solicitar Comercial al prospecto.</p>
                </div>
                <div class="crm-flow-actions pa-footer">
                    <asp:Button ID="btnGuardarResultado" runat="server" Text="Guardar y notificar a Comercial"
                        CssClass="crm-flow-button crm-flow-primary" OnClick="GuardarResultado_Click" formnovalidate="formnovalidate" />
                </div>
            </asp:Panel>
        </asp:Panel>
    </div>
</asp:Content>
