<%@ Page Title="Archivos del servicio" Language="C#" MasterPageFile="~/Site1.Master" AutoEventWireup="true" CodeBehind="ArchivosServicio.aspx.cs" Inherits="AspxMvc.GestionTributaria.ArchivosServicio" %>
<asp:Content ID="Main" ContentPlaceHolderID="MainContent" runat="server">
    <section class="panel panel-default" style="margin:24px;padding:24px">
        <h2>Archivos del servicio</h2>
        <asp:Literal ID="encabezado" runat="server" />
        <p>Consulte y descargue todas las versiones archivadas de esta gestión, incluso después de finalizarla.</p>
        <p>Los PDF son reportes de los datos guardados. Los XML para DIMM conservan su formato original.</p>
        <asp:Label ID="mensaje" runat="server" role="status" />
        <div style="display:flex;gap:12px;margin:16px 0;flex-wrap:wrap">
            <asp:Button ID="generar" runat="server" Text="Archivar PDF y archivos actuales" CssClass="btn btn-primary" OnClick="Generar_Click" />
            <asp:HyperLink ID="zip" runat="server" Text="Descargar todos en ZIP" CssClass="btn btn-success" Target="_blank" />
            <a href="VentasConsultas.aspx" class="btn btn-default">Consulta de ventas</a>
        </div>
        <div style="overflow-x:auto">
            <asp:GridView ID="archivos" runat="server" AutoGenerateColumns="false" CssClass="table table-striped" EmptyDataText="Todavía no hay archivos archivados. Use el botón para generar los documentos con los datos guardados." GridLines="None">
                <Columns>
                    <asp:BoundField DataField="Documento" HeaderText="Documento" />
                    <asp:BoundField DataField="Formato" HeaderText="Formato" />
                    <asp:BoundField DataField="Fecha" HeaderText="Archivado" />
                    <asp:BoundField DataField="Tamano" HeaderText="Tamaño" />
                    <asp:HyperLinkField DataNavigateUrlFields="Url" Text="Descargar" Target="_blank" HeaderText="Archivo" />
                </Columns>
            </asp:GridView>
        </div>
    </section>
</asp:Content>
