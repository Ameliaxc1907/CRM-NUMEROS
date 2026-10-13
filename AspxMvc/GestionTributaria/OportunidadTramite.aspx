<%@ Page Title="Repositorio de trámites" Language="C#" MasterPageFile="~/Site1.Master" AutoEventWireup="true" CodeBehind="OportunidadTramite.aspx.cs" Inherits="AspxMvc.GestionTributaria.OportunidadTramite" Culture="es-EC" UICulture="es-EC" %>

<asp:Content ID="RepositorioTramitesHead" ContentPlaceHolderID="head" runat="server">
    <style>
        .rt-page{max-width:1360px;margin:0 auto;padding:30px;font-family:Segoe UI,Arial,sans-serif;color:#17324d}.rt-header{padding:25px 28px;border:1px solid #d8e8f6;border-radius:18px;background:linear-gradient(110deg,#fff,#eef7ff);box-shadow:0 12px 28px rgba(29,78,124,.07)}.rt-kicker{display:block;color:#1c64d8;font-size:11px;font-weight:800;letter-spacing:.09em;text-transform:uppercase}.rt-header h1{margin:6px 0;color:#083b68;font-size:30px}.rt-header p{margin:0;color:#52708f}.rt-card{margin-top:25px;border:1px solid #d8e7f5;border-radius:15px;background:#fff;box-shadow:0 14px 30px rgba(29,78,124,.08);overflow:hidden}.rt-card-head{padding:21px 25px;border-bottom:1px solid #dfebf6;background:#f7fbff}.rt-card-head h2{margin:0;color:#0c477c;font-size:19px}.rt-card-head p{margin:6px 0 0;color:#5e7893;font-size:13px}.rt-filter{padding:18px 25px}.rt-filter label{display:block;margin-bottom:6px;color:#355b7d;font-size:12px;font-weight:800;letter-spacing:.04em;text-transform:uppercase}.rt-filter-row{display:flex;gap:10px}.rt-input{width:100%;height:44px;box-sizing:border-box;padding:0 12px;border:1px solid #bdd4e9;border-radius:9px;background:#fcfeff;color:#17324d;font:inherit}.rt-input:focus{border-color:#1d69d8;box-shadow:0 0 0 3px rgba(29,105,216,.12);outline:0}.rt-btn{border:1px solid #1d61bc;border-radius:9px;padding:10px 15px;background:#1f69df;color:#fff;font-weight:800;cursor:pointer;white-space:nowrap}.rt-btn:hover{background:#1759bd}.rt-btn-secondary{border-color:#bed1e4;background:#fff;color:#1b568f}.rt-count{display:block;margin-top:10px;color:#5c7897;font-size:12px;font-weight:600}.rt-table-wrap{overflow:auto}.rt-table{width:100%;border-collapse:collapse;font-size:13px}.rt-table th{padding:14px 12px;background:#edf5fc;color:#385d7d;font-size:11px;text-align:left;letter-spacing:.04em;text-transform:uppercase}.rt-table td{padding:14px 12px;border-top:1px solid #e0ebf5;vertical-align:middle}.rt-table tbody tr:hover{background:#f8fbff}.rt-empty{padding:28px;text-align:center;color:#68819b}.rt-message{display:block;margin-top:18px;padding:12px 14px;border-radius:9px;font-size:13px}.rt-message.ok{border:1px solid #bce5ca;background:#edfcf3;color:#157447}.rt-message.error{border:1px solid #fecaca;background:#fff4f4;color:#b42318}@media(max-width:700px){.rt-page{padding:14px}.rt-header,.rt-card-head,.rt-filter{padding-left:17px;padding-right:17px}.rt-filter-row{display:block}.rt-btn{margin-top:8px}}
    </style>
</asp:Content>

<asp:Content ID="RepositorioTramitesBody" ContentPlaceHolderID="MainContent" runat="server">
    <div class="rt-page">
        <header class="rt-header"><span class="rt-kicker">Análisis · Gestión de trámites</span><h1>Repositorio de trámites</h1><p>Ventas de trámites recibidas desde Comercial, pendientes de ser tomadas para análisis.</p></header>
        <asp:Label ID="lblMensaje" runat="server" Visible="false" />
        <section class="rt-card">
            <div class="rt-card-head"><h2>Trámites recibidos</h2><p>La información proviene de la venta registrada. Tome un caso para enviarlo a Trámites en análisis.</p></div>
            <div class="rt-filter"><label>Buscar</label><div class="rt-filter-row" data-filtros-auto="1"><asp:TextBox ID="txtBuscar" runat="server" CssClass="rt-input" placeholder="Cliente, servicio, proceso o período" /><asp:Button ID="btnBuscar" runat="server" Text="Buscar" CssClass="rt-btn" CausesValidation="false" OnClick="btnBuscar_Click"  data-consultar-auto="1"/><asp:Button ID="btnLimpiarBusqueda" runat="server" Text="Limpiar" CssClass="rt-btn rt-btn-secondary" CausesValidation="false" OnClick="btnLimpiarBusqueda_Click" /></div><asp:Label ID="lblResultados" runat="server" CssClass="rt-count" /></div>
            <div class="rt-table-wrap"><asp:GridView ID="gvTramites" runat="server" CssClass="rt-table" AutoGenerateColumns="false" DataKeyNames="Id" OnRowCommand="gvTramites_RowCommand" EmptyDataText="No hay trámites pendientes en el repositorio."><Columns>
                <asp:BoundField DataField="NumeroProceso" HeaderText="Proceso" />
                <asp:BoundField DataField="Cliente" HeaderText="Razón social" />
                <asp:BoundField DataField="Servicio" HeaderText="Servicio" />
                <asp:BoundField DataField="Periodo" HeaderText="Período" />
                <asp:BoundField DataField="FechaIngreso" HeaderText="Ingreso" />
                <asp:BoundField DataField="FechaEntrega" HeaderText="Entrega" />
                <asp:TemplateField HeaderText="Acciones"><ItemTemplate><asp:Button ID="btnTomarCaso" runat="server" Text="Tomar caso" CssClass="rt-btn" CommandName="TomarCaso" CommandArgument='<%# Eval("Id") %>' CausesValidation="false" /></ItemTemplate></asp:TemplateField>
            </Columns></asp:GridView></div>
        </section>
    </div>
</asp:Content>
