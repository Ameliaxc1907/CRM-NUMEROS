<%@ Page Title="" Language="C#" MasterPageFile="~/Site1.Master" AutoEventWireup="true" CodeBehind="permisos.aspx.cs" Inherits="AspxMvc.PaginasUsuarios.permisos" %>
<asp:Content ID="Content1" ContentPlaceHolderID="MainContent" runat="server">
    <table class="nav-justified">
        <tr>
            <td colspan="2">PERMISOS
                <asp:Label ID="NombreUsuario" runat="server" Text="Label"></asp:Label>
                <asp:Label ID="idUsuario" runat="server" Visible="False"></asp:Label>
            </td>
        </tr>
        <tr>
            <td>
                <asp:CheckBox ID="usu" runat="server" Text="USUARIOS" />
            </td>
            <td>
                <asp:CheckBox ID="fac" runat="server" Text="FACTURAS" />
            </td>
        </tr>
        <tr>
            <td>
                <asp:CheckBox ID="pro" runat="server" Text="PRODUCTOS" />
            </td>
            <td>
                <asp:CheckBox ID="notcre" runat="server" Text="NOTAS DE CRÉDITO" />
            </td>
        </tr>
        <tr>
            <td>
                <asp:CheckBox ID="emi" runat="server" Text="EMISOR" />
            </td>
            <td>
                <asp:CheckBox ID="ret" runat="server" Text="RETENCIONES" />
            </td>
        </tr>
        <tr>
            <td>
                <asp:CheckBox ID="cli" runat="server" Text="CLIENTES" />
            </td>
            <td>
                <asp:CheckBox ID="notdeb" runat="server" Text="NOTAS DE DÉBITO" />
            </td>
        </tr>
        <tr>
            <td>&nbsp;</td>
            <td>
                <asp:CheckBox ID="guia" runat="server" Text="GUIAS DE REMISIÓN" />
            </td>
        </tr>
        <tr>
            <td colspan="2" style ="text-align:center">
                <asp:Button ID="Button1" runat="server" Text="Grabar" OnClick="Button1_Click" />
            </td>
        </tr>
    </table>
</asp:Content>
