<%@ Page Title="Configuracion CRM" Language="C#" MasterPageFile="~/Site.Master" AutoEventWireup="true" CodeBehind="CrmConfiguracion.aspx.cs" Inherits="AspxMvc.GestionTributaria.CrmConfiguracion" %>
<%@ Register Assembly="Telerik.Web.UI" Namespace="Telerik.Web.UI" TagPrefix="telerik" %>

<asp:Content ID="Content1" ContentPlaceHolderID="MainContent" runat="server">
    <div class="row">
        <div class="col-md-12">
            <h2>Configuracion de Cuentas CRM</h2>
            <p>Administre las cuentas de correo, WhatsApp y las firmas automáticas de cada usuario.</p>
        </div>
    </div>
    
    <telerik:RadTabStrip ID="RadTabStrip1" runat="server" MultiPageID="RadMultiPage1" SelectedIndex="0" Skin="Bootstrap">
        <Tabs>
            <telerik:RadTab Text="Cuentas de Correo (SMTP)" Value="SMTP"></telerik:RadTab>
            <telerik:RadTab Text="Cuentas WhatsApp (Meta)" Value="WA"></telerik:RadTab>
            <telerik:RadTab Text="Asignacion a Usuarios" Value="USUARIOS"></telerik:RadTab>
            <telerik:RadTab Text="Firmas y pies de correo" Value="FIRMAS"></telerik:RadTab>
        </Tabs>
    </telerik:RadTabStrip>

    <telerik:RadMultiPage ID="RadMultiPage1" runat="server" SelectedIndex="0" CssClass="mt-3">
        <telerik:RadPageView ID="pvSmtp" runat="server">
            <telerik:RadGrid ID="rgSmtp" runat="server" AutoGenerateColumns="False" AllowPaging="True" 
                OnNeedDataSource="rgSmtp_NeedDataSource" OnInsertCommand="rgSmtp_InsertCommand" OnUpdateCommand="rgSmtp_UpdateCommand" OnDeleteCommand="rgSmtp_DeleteCommand"
                AllowAutomaticDeletes="False" AllowAutomaticInserts="False" AllowAutomaticUpdates="False" Skin="Bootstrap">
                <MasterTableView DataKeyNames="Id" CommandItemDisplay="Top">
                    <Columns>
                        <telerik:GridEditCommandColumn UniqueName="EditCommandColumn" HeaderText="Editar" ButtonType="ImageButton"></telerik:GridEditCommandColumn>
                        <telerik:GridBoundColumn DataField="Servidor" HeaderText="Servidor SMTP" UniqueName="Servidor"></telerik:GridBoundColumn>
                        <telerik:GridNumericColumn DataField="Puerto" HeaderText="Puerto" UniqueName="Puerto" DataType="System.Int32"></telerik:GridNumericColumn>
                        <telerik:GridBoundColumn DataField="Usuario" HeaderText="Usuario" UniqueName="Usuario"></telerik:GridBoundColumn>
                        <telerik:GridBoundColumn DataField="Contrasena" HeaderText="Contrasea (Oculta)" UniqueName="Contrasena"></telerik:GridBoundColumn>
                        <telerik:GridCheckBoxColumn DataField="UsaSsl" HeaderText="SSL" UniqueName="UsaSsl"></telerik:GridCheckBoxColumn>
                                                <telerik:GridBoundColumn DataField="RemitenteNombre" HeaderText="Nombre Remitente" UniqueName="RemitenteNombre"></telerik:GridBoundColumn>
                        <telerik:GridBoundColumn DataField="ServidorImap" HeaderText="Servidor IMAP (Entrada)" UniqueName="ServidorImap"></telerik:GridBoundColumn>
                        <telerik:GridNumericColumn DataField="PuertoImap" HeaderText="Puerto IMAP" UniqueName="PuertoImap" DataType="System.Int32"></telerik:GridNumericColumn>
                        <telerik:GridCheckBoxColumn DataField="UsaSslImap" HeaderText="SSL IMAP" UniqueName="UsaSslImap"></telerik:GridCheckBoxColumn>
                        <telerik:GridCheckBoxColumn DataField="Activo" HeaderText="Activo" UniqueName="Activo"></telerik:GridCheckBoxColumn>
                        <telerik:GridButtonColumn CommandName="Delete" Text="Eliminar" UniqueName="DeleteColumn" ButtonType="ImageButton" ConfirmText="Esta seguro de eliminar esta cuenta?"></telerik:GridButtonColumn>
                    </Columns>
                </MasterTableView>
            </telerik:RadGrid>
        </telerik:RadPageView>
        
        <telerik:RadPageView ID="pvWa" runat="server">
            <telerik:RadGrid ID="rgWa" runat="server" AutoGenerateColumns="False" AllowPaging="True" 
                OnNeedDataSource="rgWa_NeedDataSource" OnInsertCommand="rgWa_InsertCommand" OnUpdateCommand="rgWa_UpdateCommand" OnDeleteCommand="rgWa_DeleteCommand"
                AllowAutomaticDeletes="False" AllowAutomaticInserts="False" AllowAutomaticUpdates="False" Skin="Bootstrap">
                <MasterTableView DataKeyNames="Id" CommandItemDisplay="Top">
                    <Columns>
                        <telerik:GridEditCommandColumn UniqueName="EditCommandColumn" HeaderText="Editar" ButtonType="ImageButton"></telerik:GridEditCommandColumn>
                        <telerik:GridBoundColumn DataField="NombreCuenta" HeaderText="Nombre de Cuenta" UniqueName="NombreCuenta"></telerik:GridBoundColumn>
                        <telerik:GridBoundColumn DataField="PhoneNumberId" HeaderText="Phone Number ID" UniqueName="PhoneNumberId"></telerik:GridBoundColumn>
                        <telerik:GridBoundColumn DataField="AppId" HeaderText="App ID" UniqueName="AppId"></telerik:GridBoundColumn>
                        <telerik:GridBoundColumn DataField="AccessToken" HeaderText="Access Token" UniqueName="AccessToken"></telerik:GridBoundColumn>
                        <telerik:GridCheckBoxColumn DataField="Activo" HeaderText="Activo" UniqueName="Activo"></telerik:GridCheckBoxColumn>
                        <telerik:GridButtonColumn CommandName="Delete" Text="Eliminar" UniqueName="DeleteColumn" ButtonType="ImageButton" ConfirmText="Esta seguro de eliminar esta cuenta?"></telerik:GridButtonColumn>
                    </Columns>
                </MasterTableView>
            </telerik:RadGrid>
        </telerik:RadPageView>

        <telerik:RadPageView ID="pvUsuarios" runat="server">
            <telerik:RadGrid ID="rgUsuarios" runat="server" AutoGenerateColumns="False" AllowPaging="True" 
                OnNeedDataSource="rgUsuarios_NeedDataSource" OnUpdateCommand="rgUsuarios_UpdateCommand"
                Skin="Bootstrap">
                <MasterTableView DataKeyNames="usu_secuencial" CommandItemDisplay="None" EditMode="InPlace">
                    <Columns>
                        <telerik:GridEditCommandColumn UniqueName="EditCommandColumn" HeaderText="Asignar" ButtonType="ImageButton"></telerik:GridEditCommandColumn>
                        <telerik:GridBoundColumn DataField="usu_nombre" HeaderText="Usuario" UniqueName="usu_nombre" ReadOnly="true"></telerik:GridBoundColumn>
                        <telerik:GridDropDownColumn DataField="IdConfiguracionSmtp" DataSourceID="SqlDataSourceSmtp" ListTextField="Usuario" ListValueField="Id" HeaderText="Cuenta SMTP" UniqueName="IdConfiguracionSmtp"></telerik:GridDropDownColumn>
                        <telerik:GridDropDownColumn DataField="IdConfiguracionWhatsApp" DataSourceID="SqlDataSourceWa" ListTextField="NombreCuenta" ListValueField="Id" HeaderText="Cuenta WhatsApp" UniqueName="IdConfiguracionWhatsApp"></telerik:GridDropDownColumn>
                    </Columns>
                </MasterTableView>
            </telerik:RadGrid>
            
            <asp:SqlDataSource ID="SqlDataSourceSmtp" runat="server" ConnectionString="<%$ ConnectionStrings:DB_9AE444_facturacionAvConnectionString %>" SelectCommand="SELECT Id, Usuario FROM GTCrmConfiguracionSmtp WHERE Activo=1 UNION SELECT NULL, 'Ninguna'"></asp:SqlDataSource>
            <asp:SqlDataSource ID="SqlDataSourceWa" runat="server" ConnectionString="<%$ ConnectionStrings:DB_9AE444_facturacionAvConnectionString %>" SelectCommand="SELECT Id, NombreCuenta FROM GTCrmConfiguracionWhatsApp WHERE Activo=1 UNION SELECT NULL, 'Ninguna'"></asp:SqlDataSource>
        </telerik:RadPageView>
        <telerik:RadPageView ID="pvFirmas" runat="server">
            <h3>Firma / pie automático por usuario</h3>
            <p>Pulse Editar para escribir el nombre, cargo, datos de contacto o texto de la empresa. La firma se añade al final de los correos de ese usuario, incluidos los de Atención Cliente. Deje el editor vacío y guarde para quitarla.</p>
            <asp:Label ID="MensajeFirma" runat="server" role="status" />
            <telerik:RadGrid ID="rgFirmas" runat="server" AutoGenerateColumns="false" AllowPaging="true" PageSize="20" Skin="Bootstrap"
                OnNeedDataSource="rgUsuarios_NeedDataSource" OnUpdateCommand="rgFirmas_UpdateCommand">
                <MasterTableView DataKeyNames="usu_secuencial" EditMode="InPlace" NoMasterRecordsText="No hay usuarios activos.">
                    <Columns>
                        <telerik:GridEditCommandColumn HeaderText="Configurar" EditText="Editar" UpdateText="Guardar firma" CancelText="Cancelar" ButtonType="LinkButton" />
                        <telerik:GridBoundColumn DataField="usu_nombre" UniqueName="usu_nombre" HeaderText="Usuario" ReadOnly="true" HtmlEncode="true" />
                        <telerik:GridTemplateColumn HeaderText="Firma / pie automático" UniqueName="FirmaCorreo">
                            <ItemTemplate><asp:Label runat="server" Text='<%# TextoFirma(Eval("FirmaCorreo")) %>' style="display:block;white-space:pre-wrap;overflow-wrap:anywhere;max-width:700px;" /></ItemTemplate>
                            <EditItemTemplate>
                                <telerik:RadEditor ID="EditorFirma" runat="server" Content='<%# Bind("FirmaCorreo") %>' EditModes="Design" Width="100%" Height="250px" Skin="Bootstrap">
                                    <Tools><telerik:EditorToolGroup><telerik:EditorTool Name="Undo" /><telerik:EditorTool Name="Redo" /><telerik:EditorTool Name="Bold" /><telerik:EditorTool Name="Italic" /><telerik:EditorTool Name="Underline" /><telerik:EditorTool Name="LinkManager" /><telerik:EditorTool Name="Unlink" /></telerik:EditorToolGroup></Tools>
                                </telerik:RadEditor>
                            </EditItemTemplate>
                        </telerik:GridTemplateColumn>
                    </Columns>
                </MasterTableView>
                <PagerStyle Mode="NextPrevAndNumeric" PageSizeControlType="None" />
            </telerik:RadGrid>
        </telerik:RadPageView>
    </telerik:RadMultiPage>
</asp:Content>