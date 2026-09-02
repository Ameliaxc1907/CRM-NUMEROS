<%@ Page Title="Trámites en análisis" Language="C#" MasterPageFile="~/Site1.Master" AutoEventWireup="true" CodeBehind="TramitesAnalisis.aspx.cs" Inherits="AspxMvc.GestionTributaria.TramitesAnalisis" Culture="es-EC" UICulture="es-EC" %>

<asp:Content ID="TramitesAnalisisHead" ContentPlaceHolderID="head" runat="server">
    <style>
        .ta-page{max-width:1360px;margin:0 auto;padding:30px;font-family:Segoe UI,Arial,sans-serif;color:#17324d}.ta-header{padding:25px 28px;border:1px solid #d8e8f6;border-radius:18px;background:linear-gradient(110deg,#fff,#eef7ff);box-shadow:0 12px 28px rgba(29,78,124,.07)}.ta-kicker{display:block;color:#1c64d8;font-size:11px;font-weight:800;letter-spacing:.09em;text-transform:uppercase}.ta-header h1{margin:6px 0;color:#083b68;font-size:30px}.ta-header p{margin:0;color:#52708f}.ta-card{margin-top:25px;border:1px solid #d8e7f5;border-radius:15px;background:#fff;box-shadow:0 14px 30px rgba(29,78,124,.08);overflow:hidden}.ta-card-head{padding:21px 25px;border-bottom:1px solid #dfebf6;background:#f7fbff}.ta-card-head h2{margin:0;color:#0c477c;font-size:19px}.ta-card-head p{margin:6px 0 0;color:#5e7893;font-size:13px}.ta-filter{padding:18px 25px}.ta-filter label{display:block;margin-bottom:6px;color:#355b7d;font-size:12px;font-weight:800;letter-spacing:.04em;text-transform:uppercase}.ta-filter-row{display:flex;gap:10px}.ta-input,.ta-observacion{width:100%;box-sizing:border-box;padding:10px 12px;border:1px solid #bdd4e9;border-radius:9px;background:#fcfeff;color:#17324d;font:inherit}.ta-input{height:44px}.ta-observacion{min-height:76px;resize:vertical}.ta-input:focus,.ta-observacion:focus{border-color:#1d69d8;box-shadow:0 0 0 3px rgba(29,105,216,.12);outline:0}.ta-btn{border:1px solid #1d61bc;border-radius:9px;padding:10px 15px;background:#1f69df;color:#fff;font-weight:800;cursor:pointer;white-space:nowrap}.ta-btn:hover{background:#1759bd}.ta-btn-secondary{border-color:#bed1e4;background:#fff;color:#1b568f}.ta-count{display:block;margin-top:10px;color:#5c7897;font-size:12px;font-weight:600}.ta-table-wrap{overflow:auto}.ta-table{width:100%;border-collapse:collapse;font-size:13px}.ta-table th{padding:14px 12px;background:#edf5fc;color:#385d7d;font-size:11px;text-align:left;letter-spacing:.04em;text-transform:uppercase}.ta-table td{padding:14px 12px;border-top:1px solid #e0ebf5;vertical-align:top}.ta-table tbody tr:hover{background:#f8fbff}.ta-action{min-width:240px}.ta-action label{display:block;margin-bottom:6px;color:#43698b;font-size:11px;font-weight:800;text-transform:uppercase}.ta-empty{padding:28px;text-align:center;color:#68819b}.ta-message{display:block;margin-top:18px;padding:12px 14px;border-radius:9px;font-size:13px}.ta-message.ok{border:1px solid #bce5ca;background:#edfcf3;color:#157447}.ta-message.error{border:1px solid #fecaca;background:#fff4f4;color:#b42318}@media(max-width:700px){.ta-page{padding:14px}.ta-header,.ta-card-head,.ta-filter{padding-left:17px;padding-right:17px}.ta-filter-row{display:block}.ta-btn{margin-top:8px}}
    </style>
</asp:Content>

<asp:Content ID="TramitesAnalisisBody" ContentPlaceHolderID="MainContent" runat="server">
    <div class="ta-page">
        <header class="ta-header"><span class="ta-kicker">Análisis · Gestión de trámites</span><h1>Trámites en análisis</h1><p>Casos tomados desde el repositorio para registrar su gestión.</p></header>
        <asp:Label ID="lblMensaje" runat="server" Visible="false" />
        <section class="ta-card">
            <div class="ta-card-head"><h2>Casos asignados a análisis</h2><p>La tasa y el valor a solicitar se toman de la venta original.</p></div>
            <div class="ta-filter"><label>Buscar</label><div class="ta-filter-row"><asp:TextBox ID="txtBuscar" runat="server" CssClass="ta-input" placeholder="Cliente, servicio, proceso o período" /><asp:Button ID="btnBuscar" runat="server" Text="Buscar" CssClass="ta-btn" CausesValidation="false" OnClick="btnBuscar_Click" /><asp:Button ID="btnLimpiarBusqueda" runat="server" Text="Limpiar" CssClass="ta-btn ta-btn-secondary" CausesValidation="false" OnClick="btnLimpiarBusqueda_Click" /></div><asp:Label ID="lblResultados" runat="server" CssClass="ta-count" /></div>
            <div class="ta-table-wrap"><asp:GridView ID="gvTramites" runat="server" CssClass="ta-table" AutoGenerateColumns="false" DataKeyNames="Id" OnRowCommand="gvTramites_RowCommand" EmptyDataText="No hay trámites en análisis."><Columns>
                <asp:BoundField DataField="NumeroProceso" HeaderText="Proceso" />
                <asp:BoundField DataField="Cliente" HeaderText="Razón social" />
                <asp:BoundField DataField="Servicio" HeaderText="Servicio" />
                <asp:BoundField DataField="Periodo" HeaderText="Período" />
                <asp:BoundField DataField="FechaIngreso" HeaderText="Ingreso" />
                <asp:BoundField DataField="FechaEntrega" HeaderText="Entrega" />
                <asp:BoundField DataField="ValorSolicitado" HeaderText="Valor a solicitar" DataFormatString="{0:N2}" />
                <asp:BoundField DataField="Tasa" HeaderText="Tasa" DataFormatString="{0:N2}%" />
                <asp:TemplateField HeaderText="Gestión"><ItemTemplate><div class="ta-action"><label>Observación</label><asp:TextBox ID="txtObservacion" runat="server" CssClass="ta-observacion" TextMode="MultiLine" MaxLength="2000" /><asp:Button ID="btnGestionar" runat="server" Text="Gestionar" CssClass="ta-btn" CommandName="Gestionar" CommandArgument='<%# Eval("Id") %>' /></div></ItemTemplate></asp:TemplateField>
            </Columns></asp:GridView></div>
        </section>
    </div>
</asp:Content>
