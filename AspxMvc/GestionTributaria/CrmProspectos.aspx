<%@ Page Title="Descubrimiento de Prospectos" Language="C#" MasterPageFile="~/Site1.Master" AutoEventWireup="true" CodeBehind="CrmProspectos.aspx.cs" Inherits="AspxMvc.GestionTributaria.CrmProspectos" %>
<%@ Register Assembly="Telerik.Web.UI" Namespace="Telerik.Web.UI" TagPrefix="telerik" %>

<asp:Content ID="Content1" ContentPlaceHolderID="MainContent" runat="server">
    <style>
        .semaforo-verde { background-color: #dcfce7; color: #166534; padding: 4px 8px; border-radius: 12px; font-weight: bold; font-size: 11px; }
        .semaforo-amarillo { background-color: #fef08a; color: #854d0e; padding: 4px 8px; border-radius: 12px; font-weight: bold; font-size: 11px; }
        .semaforo-rojo { background-color: #fee2e2; color: #991b1b; padding: 4px 8px; border-radius: 12px; font-weight: bold; font-size: 11px; }
        .crm-filter-bar { background: #f8fafc; padding: 15px; border-radius: 8px; margin-bottom: 20px; display: flex; gap: 15px; align-items: flex-end; }
        .op-btn-convert { background: #4f46e5; color: white; border: none; padding: 4px 10px; border-radius: 4px; font-size: 12px; cursor: pointer; }
        .op-btn-later { background: #f59e0b; color: white; border: none; padding: 4px 10px; border-radius: 4px; font-size: 12px; cursor: pointer; margin-left: 5px; }
        .op-btn-discard { background: #ef4444; color: white; border: none; padding: 4px 10px; border-radius: 4px; font-size: 12px; cursor: pointer; margin-left: 5px; }
    </style>

<%--    <telerik:RadAjaxManager ID="RadAjaxManager1" runat="server">
        <AjaxSettings>
            <telerik:AjaxSetting AjaxControlID="btnFiltrar">
                <UpdatedControls>
                    <telerik:AjaxUpdatedControl ControlID="pnlGridProspectos" LoadingPanelID="RadAjaxLoadingPanel1" />
                </UpdatedControls>
            </telerik:AjaxSetting>
            <telerik:AjaxSetting AjaxControlID="btnGuardarGestion">
                <UpdatedControls>
                    <telerik:AjaxUpdatedControl ControlID="pnlModalGestion" />
                    <telerik:AjaxUpdatedControl ControlID="pnlGridProspectos" LoadingPanelID="RadAjaxLoadingPanel1" />
                </UpdatedControls>
            </telerik:AjaxSetting>
            <telerik:AjaxSetting AjaxControlID="rgProspectos">
                <UpdatedControls>
                                        <telerik:AjaxUpdatedControl ControlID="pnlGridProspectos" LoadingPanelID="RadAjaxLoadingPanel1" />
                    <telerik:AjaxUpdatedControl ControlID="pnlModalOportunidad" />
                    <telerik:AjaxUpdatedControl ControlID="pnlModalGestion" />
                </UpdatedControls>
            </telerik:AjaxSetting>
            <telerik:AjaxSetting AjaxControlID="btnGuardarOportunidad">
                <UpdatedControls>
                    <telerik:AjaxUpdatedControl ControlID="pnlModalOportunidad" />
                    <telerik:AjaxUpdatedControl ControlID="pnlGridProspectos" LoadingPanelID="RadAjaxLoadingPanel1" />
                </UpdatedControls>
            </telerik:AjaxSetting>
        </AjaxSettings>
    </telerik:RadAjaxManager>
   
    <telerik:RadAjaxLoadingPanel ID="RadAjaxLoadingPanel1" runat="server" Skin="Bootstrap"></telerik:RadAjaxLoadingPanel>
--%> 
     <asp:UpdatePanel ID="UpdatePanel1" runat="server">
     <ContentTemplate>
    <div class="row">
        <div class="col-md-12">
            <h2>Descubrimiento de Prospectos</h2>
            <p>Convierta los registros de la Superintendencia en oportunidades de venta basándose en sus indicadores financieros.</p>
        </div>
    </div>

    <div class="crm-filter-bar" data-filtros-auto="1">
        <div>
            <label>Estado del Prospecto:</label><br />
            <asp:DropDownList ID="ddlEstadoFiltro" runat="server" CssClass="form-control" Width="180px">
                <asp:ListItem Value="TODOS">Todas</asp:ListItem>
                <asp:ListItem Value="NUEVO">Nuevos</asp:ListItem>
                <asp:ListItem Value="CONTACTAR_LUEGO">Reagendadas</asp:ListItem>
                <asp:ListItem Value="CONVERTIDO">Convertidos</asp:ListItem>
                <asp:ListItem Value="DESCARTADO">Descartados</asp:ListItem>
            </asp:DropDownList>
        </div>
        <div>
            <label>RUC o Nombre:</label><br />
            <asp:TextBox ID="txtBusqueda" runat="server" CssClass="form-control" Width="250px" placeholder="Buscar..."></asp:TextBox>
        </div>
        <div>
            <asp:Button ID="btnFiltrar" runat="server" Text="Buscar" CssClass="btn btn-primary" OnClick="btnFiltrar_Click"   data-consultar-auto="1" CausesValidation="false"/>
        </div>
    </div>

    <asp:Panel ID="pnlGridProspectos" runat="server">
        <telerik:RadGrid ID="rgProspectos" runat="server" AutoGenerateColumns="False" AllowPaging="True" PageSize="20"
            OnNeedDataSource="rgProspectos_NeedDataSource" OnItemCommand="rgProspectos_ItemCommand" Skin="Bootstrap" OnItemDataBound="rgProspectos_ItemDataBound">
            <MasterTableView DataKeyNames="idClienteSuperintendencia, ruc, nombre, email1, telf1" CommandItemDisplay="None">
            <Columns>
                <telerik:GridBoundColumn DataField="ruc" HeaderText="RUC" UniqueName="ruc"></telerik:GridBoundColumn>
                <telerik:GridBoundColumn DataField="nombre" HeaderText="Razón Social" UniqueName="nombre"></telerik:GridBoundColumn>
                <telerik:GridBoundColumn DataField="Telefonos" HeaderText="Teléfonos" UniqueName="Telefonos"></telerik:GridBoundColumn>
                <telerik:GridBoundColumn DataField="situacionLegal" HeaderText="Estado Legal" UniqueName="situacionLegal"></telerik:GridBoundColumn>
                <telerik:GridNumericColumn DataField="creditoTributarioIva" HeaderText="Crédito IVA" DataFormatString="{0:C}" UniqueName="creditoTributarioIva"></telerik:GridNumericColumn>
                <telerik:GridNumericColumn DataField="creditoTributarioRenta" HeaderText="Crédito Renta" DataFormatString="{0:C}" UniqueName="creditoTributarioRenta"></telerik:GridNumericColumn>
                                <telerik:GridTemplateColumn HeaderText="Indicador" UniqueName="Indicador">
                    <ItemTemplate>
                        <asp:Label ID="lblSemaforo" runat="server"></asp:Label>
                    </ItemTemplate>
                </telerik:GridTemplateColumn>
                <telerik:GridBoundColumn DataField="CrmIndicador" HeaderText="Resultado Llamada" UniqueName="CrmIndicador"></telerik:GridBoundColumn>
                <telerik:GridBoundColumn DataField="CrmObservacion" HeaderText="Observación" UniqueName="CrmObservacion"></telerik:GridBoundColumn>
                <telerik:GridTemplateColumn HeaderText="Acciones" UniqueName="Acciones">
                    <ItemTemplate>
                        <asp:Button ID="btnGestionar" runat="server" CommandName="Gestionar" Text="Gestionar Llamada" CssClass="op-btn-later" />
                        <asp:Button ID="btnConvert" runat="server" CommandName="Convertir" Text="Convertir a Oport." CssClass="op-btn-convert" />
                    </ItemTemplate>
                </telerik:GridTemplateColumn>
            </Columns>
        </MasterTableView>
    </telerik:RadGrid>
    </asp:Panel>

        <!-- Modal de Gestion de Llamada -->
    <asp:Panel ID="pnlModalGestion" runat="server" Visible="false" style="position:fixed; top:0; left:0; width:100%; height:100%; background:rgba(0,0,0,0.5); z-index:9999; display:flex; justify-content:center; align-items:center;">
        <div style="background:white; padding:20px; border-radius:8px; width:500px; max-width:90%; box-shadow:0 4px 6px rgba(0,0,0,0.1);">
            <h4 style="margin-top:0;">Gestionar Llamada</h4>
            <p>Registre el resultado del contacto telefónico con este prospecto.</p>
            
            <asp:HiddenField ID="hfGestionId" runat="server" />

            <div class="form-group">
                <label>Prospecto:</label>
                <asp:TextBox ID="txtGestionProspecto" runat="server" CssClass="form-control" ReadOnly="true"></asp:TextBox>
            </div>
            
            <div class="form-group">
                <label>Resultado de la llamada:</label>
                <asp:DropDownList ID="ddlIndicador" runat="server" CssClass="form-control" onchange="toggleProximaLlamada(this.value)">
                    <asp:ListItem Value="">Seleccione un resultado...</asp:ListItem>
                    <asp:ListItem Value="No Contesta">No Contesta</asp:ListItem>
                    <asp:ListItem Value="Volver a Llamar">Volver a Llamar</asp:ListItem>
                    <asp:ListItem Value="Equivocado / No Existe">Equivocado / No Existe</asp:ListItem>
                    <asp:ListItem Value="Interesado">Interesado</asp:ListItem>
                    <asp:ListItem Value="Rechazado / No Interesado">Rechazado / No Interesado</asp:ListItem>
                </asp:DropDownList>
            </div>

            <div class="form-group">
                <label>Observación (Opcional):</label>
                <asp:TextBox ID="txtObservacion" runat="server" CssClass="form-control" TextMode="MultiLine" Rows="3" placeholder="Detalles de la llamada..."></asp:TextBox>
            </div>

            <div class="form-group" id="divProximaLlamada">
                <label>Programar Siguiente Llamada (Si aplica):</label>
                <div style="display:flex; gap:10px;">
                    <asp:TextBox ID="txtFechaProximaLlamada" runat="server" CssClass="form-control" TextMode="Date"></asp:TextBox>
                    <asp:TextBox ID="txtHoraProximaLlamada" runat="server" CssClass="form-control" TextMode="Time"></asp:TextBox>
                </div>
            </div>

            <div style="text-align:right; margin-top:20px;">
                <asp:Button ID="btnCancelarGestion" runat="server" Text="Cancelar" CssClass="btn btn-default" OnClick="btnCancelarGestion_Click" CausesValidation="false" />
                <asp:Button ID="btnGuardarGestion" runat="server" Text="Grabar" CssClass="btn btn-primary" OnClick="btnGuardarGestion_Click" />
            </div>
        </div>
    </asp:Panel>
    
    <script type="text/javascript">
        function toggleProximaLlamada(indicador) {
            var divDate = document.getElementById('divProximaLlamada');
            if (!divDate) return;
            if (indicador === 'Equivocado / No Existe' || indicador === 'Rechazado / No Interesado') {
                divDate.style.display = 'none';
            } else {
                divDate.style.display = 'block';
            }
        }
    </script>

    <!-- Modal de Conversión (Simulado con Panel) -->
    <asp:Panel ID="pnlModalOportunidad" runat="server" Visible="false" style="position:fixed; top:0; left:0; width:100%; height:100%; background:rgba(0,0,0,0.5); z-index:9999; display:flex; justify-content:center; align-items:center;">
        <div style="background:white; padding:20px; border-radius:8px; width:500px; max-width:90%; box-shadow:0 4px 6px rgba(0,0,0,0.1);">
            <h4 style="margin-top:0;">Convertir Prospecto en Oportunidad</h4>
            <p>Se crearáá el cliente potencial y su oportunidad de negocio asociada.</p>
            
            <asp:HiddenField ID="hfProspectoId" runat="server" />
            <asp:HiddenField ID="hfRuc" runat="server" />
            <asp:HiddenField ID="hfNombre" runat="server" />
            <asp:HiddenField ID="hfEmail" runat="server" />
            <asp:HiddenField ID="hfTelf" runat="server" />

            <div class="form-group">
                <label>Prospecto:</label>
                <asp:TextBox ID="txtProspectoNombre" runat="server" CssClass="form-control" ReadOnly="true"></asp:TextBox>
            </div>
            
            <div class="form-group">
                <label>Servicio de Interés Principal:</label>
                <asp:DropDownList ID="ddlServicio" runat="server" CssClass="form-control" AppendDataBoundItems="true">
                    <asp:ListItem Value="">Seleccione un servicio...</asp:ListItem>
                </asp:DropDownList>
            </div>

            <div class="form-group">
                <label>Valor Estimado ($):</label>
                <asp:TextBox ID="txtValorEstimado" runat="server" CssClass="form-control" TextMode="Number" step="0.01"></asp:TextBox>
            </div>

            <div class="form-group">
                <label>Necesidad del cliente (Opcional):</label>
                <asp:TextBox ID="txtNecesidad" runat="server" CssClass="form-control" TextMode="MultiLine" Rows="2"></asp:TextBox>
            </div>

            <div style="text-align:right; margin-top:20px;">
                <asp:Button ID="btnCancelarOportunidad" runat="server" Text="Cancelar" CssClass="btn btn-default" OnClick="btnCancelarOportunidad_Click" CausesValidation="false" />
                <asp:Button ID="btnGuardarOportunidad" runat="server" Text="Crear Oportunidad" CssClass="btn btn-primary" OnClick="btnGuardarOportunidad_Click" />
            </div>
        </div>
    </asp:Panel>
         </ContentTemplate>
</asp:UpdatePanel>
</asp:Content>