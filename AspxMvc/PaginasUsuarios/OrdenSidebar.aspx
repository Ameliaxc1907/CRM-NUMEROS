<%@ Page Title="Orden del sidebar" Language="C#" MasterPageFile="~/Site1.Master" AutoEventWireup="true" CodeBehind="OrdenSidebar.aspx.cs" Inherits="AspxMvc.PaginasUsuarios.OrdenSidebar" %>
<asp:Content ID="Head" ContentPlaceHolderID="head" runat="server">
    <style>
        .sidebar-order { max-width: 800px; margin: 24px auto; padding: 24px; background: white; border-radius: 12px; }
        .sidebar-order label { display: block; margin: 16px 0 6px; font-weight: 600; }
        .sidebar-order select { width: 100%; padding: 10px; }
        .sidebar-order-actions { display: flex; flex-wrap: wrap; gap: 12px; margin-top: 16px; }
        .sidebar-order-actions input { padding: 10px 16px; }
        .sidebar-order-message { display: block; margin-top: 16px; }
    </style>
</asp:Content>
<asp:Content ID="Body" ContentPlaceHolderID="MainContent" runat="server">
    <div class="sidebar-order">
        <h2>Orden del sidebar por perfil</h2>
        <asp:Label runat="server" AssociatedControlID="Perfil" Text="Perfil" />
        <asp:DropDownList ID="Perfil" runat="server" AutoPostBack="true" OnSelectedIndexChanged="CambiarPerfil" />
        <asp:Label runat="server" AssociatedControlID="Modulo" Text="Módulo" />
        <asp:DropDownList ID="Modulo" runat="server" AutoPostBack="true" OnSelectedIndexChanged="CambiarModulo" />
        <asp:Label runat="server" AssociatedControlID="Grupo" Text="Grupo" />
        <asp:DropDownList ID="Grupo" runat="server" AutoPostBack="true" OnSelectedIndexChanged="CambiarGrupo" />
        <asp:Label runat="server" AssociatedControlID="Elementos" Text="Elementos (orden de arriba hacia abajo)" />
        <asp:ListBox ID="Elementos" runat="server" Rows="12" />
        <div class="sidebar-order-actions">
            <asp:Button ID="Subir" runat="server" Text="↑ Subir" OnClick="Mover" CommandArgument="-1" />
            <asp:Button ID="Bajar" runat="server" Text="↓ Bajar" OnClick="Mover" CommandArgument="1" />
            <asp:Button ID="Guardar" runat="server" Text="Guardar orden del grupo" OnClick="GuardarOrden" />
            <asp:Button ID="Restaurar" runat="server" Text="Restaurar orden del grupo" OnClick="RestaurarOrden" />
        </div>
        <asp:Label ID="Mensaje" runat="server" CssClass="sidebar-order-message" role="status" />
        <p><a href="Perfiles.aspx">Volver a permisos por perfil</a></p>
    </div>
</asp:Content>
