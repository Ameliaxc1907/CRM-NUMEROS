<%@ Control Language="C#" AutoEventWireup="false" CodeBehind="BorradoresDeclaracionPanel.ascx.cs" Inherits="AspxMvc.Controls.BorradoresDeclaracionPanel" %>
<asp:Panel ID="borradores" runat="server" Visible="false" data-declaration-drafts="true">
    <asp:PlaceHolder ID="lanzador" runat="server">
        <button type="button" class="declaration-drafts-trigger" data-draft-open aria-haspopup="dialog" aria-controls="<%= ClientID %>_dialogo">
            <i class="fas fa-file-pdf" aria-hidden="true"></i> Borradores
        </button>
    </asp:PlaceHolder>
    <input id="modalAbierto" runat="server" type="hidden" data-draft-open-state="true" value="0" />
    <dialog id="<%= ClientID %>_dialogo" class="declaration-drafts-dialog" data-draft-dialog aria-labelledby="<%= ClientID %>_titulo">
        <header class="declaration-drafts-header">
            <div class="declaration-drafts-heading">
                <span class="declaration-drafts-icon" aria-hidden="true"><i class="fas fa-file-pdf"></i></span>
                <div>
                    <h2 id="<%= ClientID %>_titulo">Borradores de declaración</h2>
                    <asp:Label ID="contexto" runat="server" CssClass="declaration-drafts-context" />
                </div>
            </div>
            <button type="button" class="declaration-drafts-close" data-draft-close aria-label="Cerrar borradores" autofocus>
                <i class="fas fa-times" aria-hidden="true"></i>
            </button>
        </header>

        <div class="declaration-drafts-body">
            <asp:Label ID="mensaje" runat="server" CssClass="declaration-drafts-feedback" role="status" />
            <asp:PlaceHolder ID="contenido" runat="server">
                <div id="distribucion" runat="server" class="declaration-drafts-layout">
                    <section aria-labelledby="<%= ClientID %>_periodos">
                        <div class="declaration-drafts-section-heading">
                            <h3 id="<%= ClientID %>_periodos">Períodos y versiones</h3>
                            <asp:Label ID="estado" runat="server" CssClass="declaration-drafts-summary" />
                        </div>
                        <asp:Repeater ID="periodos" runat="server" EnableViewState="false">
                            <ItemTemplate>
                                <article class="declaration-drafts-period">
                                    <div class="declaration-drafts-period-heading">
                                        <h4><%#: TituloPeriodo(Eval("Codigo"), Eval("Registrado")) %></h4>
                                        <span class="declaration-drafts-status" data-draft-status="<%#: Eval("Estado") %>"><%#: TextoEstado(Eval("Estado")) %></span>
                                    </div>
                                    <asp:Repeater runat="server" DataSource='<%# Eval("Documentos") %>'>
                                        <ItemTemplate>
                                            <div class="declaration-drafts-document">
                                                <div class="declaration-drafts-document-heading">
                                                    <span><i class="fas fa-file-pdf" aria-hidden="true"></i> Versión <%#: Eval("Version") %></span>
                                                    <asp:HyperLink runat="server" CssClass="declaration-drafts-download"
                                                        Text="Descargar PDF" aria-label='<%# "Descargar PDF de la versión " + Eval("Version") %>'
                                                        NavigateUrl='<%# UrlPdf(Eval("Id")) %>' />
                                                </div>
                                                <asp:Repeater runat="server" DataSource='<%# Eval("Respuestas") %>'>
                                                    <ItemTemplate>
                                                        <div class="declaration-drafts-response">
                                                            <strong><%#: TextoEstado(Eval("Estado")) %></strong>
                                                            <div class="declaration-drafts-response-meta">
                                                                <%#: Eval("Autor") %> · <%#: Eval("FechaUtc", "{0:dd/MM/yyyy HH:mm} UTC") %>
                                                                <asp:PlaceHolder runat="server" Visible='<%# Eval("FechaPrevista") != null %>'>
                                                                    · Fecha prevista: <%#: Eval("FechaPrevista", "{0:dd/MM/yyyy}") %>
                                                                </asp:PlaceHolder>
                                                            </div>
                                                            <div class="declaration-drafts-note"><%#: Eval("Motivo") %></div>
                                                        </div>
                                                    </ItemTemplate>
                                                </asp:Repeater>
                                            </div>
                                        </ItemTemplate>
                                    </asp:Repeater>
                                </article>
                            </ItemTemplate>
                        </asp:Repeater>
                    </section>

                    <asp:Panel ID="carga" runat="server" CssClass="declaration-drafts-action">
                        <h3>Enviar borrador</h3>
                        <div class="declaration-drafts-field">
                            <asp:Label runat="server" AssociatedControlID="periodo" Text="Período" />
                            <asp:DropDownList ID="periodo" runat="server" />
                        </div>
                        <div class="declaration-drafts-field">
                            <asp:Label runat="server" AssociatedControlID="archivo" Text="Archivo PDF (hasta 8 MB)" />
                            <asp:FileUpload ID="archivo" runat="server" accept=".pdf,application/pdf" />
                        </div>
                        <asp:Button ID="enviar" runat="server" Text="Enviar a Comercial" CssClass="declaration-drafts-primary"
                            CausesValidation="false" UseSubmitBehavior="false" OnClick="Enviar_Click" />
                    </asp:Panel>
                    <asp:Panel ID="revision" runat="server" CssClass="declaration-drafts-action">
                        <h3>Respuesta del cliente</h3>
                        <div class="declaration-drafts-field">
                            <asp:Label runat="server" AssociatedControlID="version" Text="Período y versión revisada" />
                            <asp:DropDownList ID="version" runat="server" AutoPostBack="true" />
                        </div>
                        <div class="declaration-drafts-field">
                            <asp:Label runat="server" AssociatedControlID="respuesta" Text="Acción" />
                            <asp:DropDownList ID="respuesta" runat="server" data-draft-response="true" />
                        </div>
                        <div class="declaration-drafts-field">
                            <asp:Label runat="server" AssociatedControlID="motivo" Text="Observación o motivo" />
                            <asp:TextBox ID="motivo" runat="server" TextMode="MultiLine" Rows="3" />
                            <small>Obligatorio para cambios o aplazamiento.</small>
                        </div>
                        <div class="declaration-drafts-field" data-draft-defer>
                            <asp:Label runat="server" AssociatedControlID="fechaPrevista" Text="Fecha prevista (opcional)" />
                            <asp:TextBox ID="fechaPrevista" runat="server" TextMode="Date" />
                        </div>
                        <asp:Button ID="registrarRespuesta" runat="server" Text="Registrar respuesta" CssClass="declaration-drafts-primary"
                            CausesValidation="false" UseSubmitBehavior="false" OnClick="Responder_Click" />
                    </asp:Panel>
                </div>
            </asp:PlaceHolder>
        </div>
    </dialog>
</asp:Panel>
