<%@ Page Title="Venta Devoluciones" Language="C#" MasterPageFile="~/Site1.Master" AutoEventWireup="true" CodeBehind="ventadevoluciones.aspx.cs" Inherits="AspxMvc.GestionTributaria.VentaDevoluciones" %>

<asp:Content ID="Content1" ContentPlaceHolderID="head" runat="server">
    <script type="text/javascript">
        window.location.replace('<%= ResolveUrl("~/GestionTributaria/GTVENTAS.aspx?modo=DEVOLUCIONES") %>');
    </script>
</asp:Content>

<asp:Content ID="Content2" ContentPlaceHolderID="MainContent" runat="server">
    <div style="padding: 40px 20px; text-align: center; color: #475569; font-family: 'Segoe UI', Tahoma, Geneva, Verdana, sans-serif;">
        <i class="fa fa-spinner fa-spin fa-2x" style="color: #0284c7; margin-bottom: 12px; display: inline-block;"></i>
        <p style="font-size: 1rem; margin: 0;">Cargando Venta Devoluciones...</p>
    </div>
</asp:Content>
