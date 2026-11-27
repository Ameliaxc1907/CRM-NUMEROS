<%@ Page Title="Descubrimiento de Prospectos" Language="C#" MasterPageFile="~/Site1.Master" AutoEventWireup="true" CodeBehind="CrmProspectos.aspx.cs" Inherits="AspxMvc.GestionTributaria.CrmProspectos" %>
<%@ Register Assembly="Telerik.Web.UI" Namespace="Telerik.Web.UI" TagPrefix="telerik" %>

<asp:Content ID="EstilosProspectos" ContentPlaceHolderID="head" runat="server">
    <link href="<%= ResolveUrl("~/Content/crm-preanalisis.css") %>" rel="stylesheet" />
</asp:Content>
<asp:Content ID="Content1" ContentPlaceHolderID="MainContent" runat="server">
    <asp:UpdatePanel ID="UpdatePanel1" runat="server">
        <ContentTemplate>
            <div class="crm-flow pro-page">
                <header class="crm-flow-header">
                    <div>
                        <h1>Prospectos</h1>
                        <p>Registros de la Superintendencia</p>
                    </div>
                </header>

                <div class="crm-filter-bar crm-flow-card crm-flow-actions" data-filtros-auto="1">
                    <div class="crm-flow-field">
                        <asp:Label runat="server" AssociatedControlID="ddlEstadoFiltro" Text="Estado del prospecto" />
                        <asp:DropDownList ID="ddlEstadoFiltro" runat="server" CssClass="crm-flow-control">
                            <asp:ListItem Value="TODOS">Todos</asp:ListItem>
                            <asp:ListItem Value="NUEVO">Nuevos</asp:ListItem>
                            <asp:ListItem Value="CONTACTAR_LUEGO">Reagendados</asp:ListItem>
                            <asp:ListItem Value="CONVERTIDO">Convertidos</asp:ListItem>
                            <asp:ListItem Value="DESCARTADO">Descartados</asp:ListItem>
                        </asp:DropDownList>
                    </div>
                    <div class="crm-flow-field">
                        <asp:Label runat="server" AssociatedControlID="txtBusqueda" Text="RUC o razón social" />
                        <asp:TextBox ID="txtBusqueda" runat="server" CssClass="crm-flow-control" />
                    </div>
                    <asp:Button ID="btnFiltrar" runat="server" Text="Buscar" CssClass="crm-flow-button crm-flow-primary"
                        OnClick="btnFiltrar_Click" data-consultar-auto="1" CausesValidation="false" />
                </div>

                <asp:Panel ID="pnlGridProspectos" runat="server" CssClass="crm-flow-card crm-flow-scroll pro-grid"
                    role="region" aria-label="Listado de prospectos" tabindex="0">
                    <telerik:RadGrid ID="rgProspectos" runat="server" AutoGenerateColumns="False" AllowPaging="True" PageSize="20"
                        OnNeedDataSource="rgProspectos_NeedDataSource" OnItemCommand="rgProspectos_ItemCommand"
                        OnItemDataBound="rgProspectos_ItemDataBound" Skin="Bootstrap">
                        <MasterTableView DataKeyNames="idClienteSuperintendencia, ruc, nombre, email1, telf1, CrmIndicador, CrmObservacion" CommandItemDisplay="None">
                            <Columns>
                                <telerik:GridTemplateColumn HeaderText="Prospecto" UniqueName="Prospecto">
                                    <ItemTemplate>
                                        <div class="pro-cell">
                                            <strong><%#: Eval("nombre") %></strong>
                                            <small><%#: Eval("ruc") %></small>
                                            <small><%#: Convert.ToString(Eval("Telefonos")).Trim() %></small>
                                        </div>
                                    </ItemTemplate>
                                </telerik:GridTemplateColumn>
                                <telerik:GridTemplateColumn HeaderText="Estado legal" UniqueName="Indicador">
                                    <ItemTemplate>
                                        <div class="pro-cell">
                                            <strong><%#: Eval("situacionLegal") %></strong>
                                            <asp:Label ID="lblSemaforo" runat="server" />
                                        </div>
                                    </ItemTemplate>
                                </telerik:GridTemplateColumn>
                                <telerik:GridTemplateColumn HeaderText="Crédito tributario" UniqueName="Creditos">
                                    <ItemTemplate>
                                        <div class="pro-cell pro-creditos">
                                            <span>IVA <strong><%#: Eval("creditoTributarioIva", "{0:C}") %></strong></span>
                                            <span>Renta <strong><%#: Eval("creditoTributarioRenta", "{0:C}") %></strong></span>
                                        </div>
                                    </ItemTemplate>
                                </telerik:GridTemplateColumn>
                                <telerik:GridTemplateColumn HeaderText="Seguimiento" UniqueName="Seguimiento">
                                    <ItemTemplate>
                                        <div class="pro-cell">
                                            <strong><%#: Eval("CrmIndicador") %></strong>
                                            <small><%#: Eval("CrmObservacion") %></small>
                                        </div>
                                    </ItemTemplate>
                                </telerik:GridTemplateColumn>
                                <telerik:GridTemplateColumn HeaderText="Acceso al preanálisis" UniqueName="AccesoPreanalisis">
                                    <ItemTemplate><span class="crm-preanalisis-acceso"><%#: Eval("AccesoPreanalisis") %></span></ItemTemplate>
                                </telerik:GridTemplateColumn>
                                <telerik:GridTemplateColumn HeaderText="Acciones" UniqueName="Acciones">
                                    <ItemTemplate>
                                        <div class="crm-flow-actions pro-row-actions">
                                            <asp:HyperLink runat="server" Text="Preanálisis IVA" CssClass="crm-flow-button crm-flow-primary"
                                                Visible='<%# PuedeAbrirPreanalisis %>'
                                                NavigateUrl='<%# Eval("idClienteSuperintendencia", "~/GestionTributaria/PreanalisisIvaProspectos.aspx?prospecto={0}") %>' />
                                            <asp:Button ID="btnGestionar" runat="server" CommandName="Gestionar" Text="Gestionar llamada" CssClass="crm-flow-button" />
                                            <asp:Button ID="btnConvert" runat="server" CommandName="Convertir" Text="Convertir a oportunidad" CssClass="crm-flow-button" />
                                        </div>
                                    </ItemTemplate>
                                </telerik:GridTemplateColumn>
                            </Columns>
                        </MasterTableView>
                    </telerik:RadGrid>
                </asp:Panel>

                <asp:Panel ID="pnlModalGestion" runat="server" Visible="false" CssClass="pro-modal" role="dialog"
                    aria-modal="true" aria-labelledby="pro-call-title">
                    <div class="crm-flow-card pro-modal-card">
                        <h2 id="pro-call-title">Gestionar llamada</h2>
                        <asp:HiddenField ID="hfGestionId" runat="server" />
                        <div class="crm-flow-field">
                            <asp:Label runat="server" AssociatedControlID="txtGestionProspecto" Text="Prospecto" />
                            <asp:TextBox ID="txtGestionProspecto" runat="server" CssClass="crm-flow-control" ReadOnly="true" />
                        </div>
                        <div class="crm-flow-field">
                            <asp:Label runat="server" AssociatedControlID="ddlIndicador" Text="Resultado de la llamada" />
                            <asp:DropDownList ID="ddlIndicador" runat="server" CssClass="crm-flow-control" onchange="toggleProximaLlamada(this.value)">
                                <asp:ListItem Value="">Seleccione un resultado</asp:ListItem>
                                <asp:ListItem Value="No Contesta">No Contesta</asp:ListItem>
                                <asp:ListItem Value="Volver a Llamar">Volver a Llamar</asp:ListItem>
                                <asp:ListItem Value="Equivocado / No Existe">Equivocado / No Existe</asp:ListItem>
                                <asp:ListItem Value="Interesado">Interesado</asp:ListItem>
                                <asp:ListItem Value="Rechazado / No Interesado">Rechazado / No Interesado</asp:ListItem>
                            </asp:DropDownList>
                        </div>
                        <div class="crm-flow-field">
                            <asp:Label runat="server" AssociatedControlID="txtObservacion" Text="Observación (opcional)" />
                            <asp:TextBox ID="txtObservacion" runat="server" CssClass="crm-flow-control" TextMode="MultiLine" Rows="3" />
                        </div>
                        <div class="pa-fields pa-fields-two" id="divProximaLlamada">
                            <div class="crm-flow-field">
                                <asp:Label runat="server" AssociatedControlID="txtFechaProximaLlamada" Text="Fecha de próxima llamada" />
                                <asp:TextBox ID="txtFechaProximaLlamada" runat="server" CssClass="crm-flow-control" TextMode="Date" />
                            </div>
                            <div class="crm-flow-field">
                                <asp:Label runat="server" AssociatedControlID="txtHoraProximaLlamada" Text="Hora" />
                                <asp:TextBox ID="txtHoraProximaLlamada" runat="server" CssClass="crm-flow-control" TextMode="Time" />
                            </div>
                        </div>
                        <div class="crm-flow-actions pa-footer">
                            <asp:Button ID="btnCancelarGestion" runat="server" Text="Cancelar" CssClass="crm-flow-button" OnClick="btnCancelarGestion_Click" CausesValidation="false" />
                            <asp:Button ID="btnGuardarGestion" runat="server" Text="Guardar llamada" CssClass="crm-flow-button crm-flow-primary" OnClick="btnGuardarGestion_Click" />
                        </div>
                    </div>
                </asp:Panel>

                <asp:Panel ID="pnlModalOportunidad" runat="server" Visible="false" CssClass="pro-modal" role="dialog"
                    aria-modal="true" aria-labelledby="pro-convert-title">
                    <div class="crm-flow-card pro-modal-card">
                        <h2 id="pro-convert-title">Convertir prospecto en oportunidad</h2>
                        <asp:HiddenField ID="hfProspectoId" runat="server" />
                        <asp:HiddenField ID="hfRuc" runat="server" />
                        <asp:HiddenField ID="hfNombre" runat="server" />
                        <asp:HiddenField ID="hfEmail" runat="server" />
                        <asp:HiddenField ID="hfTelf" runat="server" />

                        <div class="crm-flow-field">
                            <asp:Label runat="server" AssociatedControlID="txtProspectoNombre" Text="Prospecto" />
                            <asp:TextBox ID="txtProspectoNombre" runat="server" CssClass="crm-flow-control" ReadOnly="true" />
                        </div>
                        <div class="crm-flow-field">
                            <asp:Label runat="server" AssociatedControlID="ddlServicio" Text="Servicio de interés principal" />
                            <asp:DropDownList ID="ddlServicio" runat="server" CssClass="crm-flow-control" AppendDataBoundItems="true">
                                <asp:ListItem Value="">Seleccione un servicio</asp:ListItem>
                            </asp:DropDownList>
                        </div>
                        <div class="crm-flow-field">
                            <asp:Label runat="server" AssociatedControlID="txtValorEstimado" Text="Valor estimado (USD)" />
                            <asp:TextBox ID="txtValorEstimado" runat="server" CssClass="crm-flow-control" TextMode="Number" step="0.01" />
                        </div>
                        <div class="crm-flow-field">
                            <asp:Label runat="server" AssociatedControlID="txtNecesidad" Text="Necesidad del prospecto (opcional)" />
                            <asp:TextBox ID="txtNecesidad" runat="server" CssClass="crm-flow-control" TextMode="MultiLine" Rows="2" />
                        </div>
                        <div class="crm-flow-actions pa-footer">
                            <asp:Button ID="btnCancelarOportunidad" runat="server" Text="Cancelar" CssClass="crm-flow-button" OnClick="btnCancelarOportunidad_Click" CausesValidation="false" />
                            <asp:Button ID="btnGuardarOportunidad" runat="server" Text="Crear oportunidad" CssClass="crm-flow-button crm-flow-primary" OnClick="btnGuardarOportunidad_Click" />
                        </div>
                    </div>
                </asp:Panel>
            </div>
        </ContentTemplate>
    </asp:UpdatePanel>

    <script>
        function toggleProximaLlamada(indicador) {
            var fecha = document.getElementById('divProximaLlamada');
            if (fecha) fecha.hidden = indicador === 'Equivocado / No Existe' || indicador === 'Rechazado / No Interesado';
        }
    </script>
</asp:Content>
