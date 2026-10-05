<%@ Page Title="" Language="C#" MasterPageFile="~/Site1.Master" AutoEventWireup="true" CodeBehind="PrincipalConfiguracion.aspx.cs" Inherits="AspxMvc.PrincipalConfiguracion" %>
<asp:Content ID="Content1" ContentPlaceHolderID="head" runat="server">
</asp:Content>
<asp:Content ID="Content2" ContentPlaceHolderID="MainContent" runat="server">
    <div class="config-hero">
        <div>
            <span class="portal-kicker">Configuraci&oacute;n</span>
            <h1 class="portal-title">Administraci&oacute;n del sistema</h1>
            <p class="portal-copy">Gestione usuarios, permisos y par&aacute;metros de operaci&oacute;n desde un entorno unificado.</p>
            <div style="margin-top: 18px;">
                <span class="status-pill">Usuarios</span>
                <span class="status-pill">Permisos</span>
                <span class="status-pill">Par&aacute;metros</span>
            </div>
            <div style="margin-top:18px;"><asp:HyperLink ID="FirmasCorreoLink" runat="server" NavigateUrl="~/GestionTributaria/CrmConfiguracion.aspx?tab=firmas" Text="Configurar firmas y pies de correo" CssClass="btn btn-primary" /></div>
        </div>
        <img src="imagenes/principal.jpg" alt="Panel principal del sistema" />
    </div>
</asp:Content>

