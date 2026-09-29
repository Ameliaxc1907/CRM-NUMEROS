<%@ Page Title="Venta devoluciones" Language="C#" MasterPageFile="~/Site1.Master" AutoEventWireup="true" CodeBehind="ventadevoluciones.aspx.cs" Inherits="AspxMvc.GestionTributaria.VentaDevoluciones" %>
<%@ Register Assembly="Telerik.Web.UI, Version=2021.2.616.40, Culture=neutral, PublicKeyToken=121fae78165ba3d4" Namespace="Telerik.Web.UI" TagPrefix="telerik" %>

<asp:Content ID="ContentHead" ContentPlaceHolderID="head" runat="server">
    <style>
        #vdPage{max-width:1460px;margin:10px auto 38px;padding:0 16px;color:#0f172a;font-family:'Segoe UI',sans-serif;text-align:left}#vdPage *{box-sizing:border-box}
        .vd-card{background:#fff;border:1px solid #cce4f5;border-radius:11px;box-shadow:0 3px 14px rgba(2,132,199,.06)}
        .vd-header{padding:20px 24px;margin-bottom:14px;border-top:4px solid #0284c7}.vd-kicker{font-size:.72rem;font-weight:800;letter-spacing:.09em;color:#0284c7;text-transform:uppercase}
        .vd-header h1{margin:4px 0;color:#0c4a6e;font-size:1.7rem}.vd-header p{margin:0;color:#64748b;font-size:.88rem}
        .vd-form{padding:0 0 20px;overflow:hidden}.vd-section-title{padding:13px 20px;background:#eaf6ff;border-bottom:1px solid #cce4f5;color:#075985;font-weight:800;font-size:.86rem;text-transform:uppercase;letter-spacing:.04em}
        .vd-grid{display:grid;grid-template-columns:repeat(12,minmax(0,1fr));gap:14px;padding:18px 20px}.vd-field{grid-column:span 4;min-width:0}.vd-field--6{grid-column:span 6}.vd-field--12{grid-column:span 12}
        .vd-field label{display:block;margin:0 0 6px;color:#334155;font-size:.73rem;font-weight:800;text-transform:uppercase}.vd-control,.vd-field input,.vd-field select,.vd-field textarea{width:100%;min-height:42px;border:1px solid #b8d3e6;border-radius:7px;background:#fff;padding:9px 11px;color:#0f172a;font-size:.86rem}
        .vd-field textarea{min-height:92px;resize:vertical}.vd-readonly{background:#f8fafc!important;color:#475569!important}.vd-help{display:block;margin-top:5px;color:#64748b;font-size:.72rem}
        .vd-actions{display:flex;justify-content:flex-end;gap:10px;padding:18px 20px 0;border-top:1px solid #e2e8f0}.vd-btn{min-width:126px;padding:10px 18px;border-radius:7px;border:1px solid #93c5dd;font-weight:800;cursor:pointer}.vd-btn--secondary{background:#fff;color:#334155}.vd-btn--pre{background:#e0f2fe;color:#075985;border-color:#7dd3fc}.vd-btn--primary{background:#0565c7;color:#fff;border-color:#0565c7}
        .vd-message{margin:0 20px 16px;padding:11px 14px;border-radius:7px;font-size:.84rem;font-weight:700}.vd-message.ok{background:#ecfdf5;border:1px solid #86efac;color:#166534}.vd-message.error{background:#fef2f2;border:1px solid #fecaca;color:#991b1b}
        #vdPage .RadAutoCompleteBox{width:100%!important;min-height:42px!important;border:1px solid #b8d3e6!important;border-radius:7px!important;background:#fff!important;padding:3px 5px!important}
        @media(max-width:900px){.vd-field,.vd-field--6{grid-column:span 12}.vd-actions{flex-wrap:wrap}.vd-btn{flex:1}}
    </style>
    <script>
        function vdClienteUnico(sender,args){if(sender.get_entries().get_count()>0){sender.get_entries().clear();}}
    </script>
</asp:Content>

<asp:Content ID="ContentMain" ContentPlaceHolderID="MainContent" runat="server">
    <div id="vdPage">
        <header class="vd-card vd-header">
            <div class="vd-kicker">Comercial · Ventas</div>
            <h1>Venta devoluciones</h1>
            <p>Registre solicitudes tributarias que serán gestionadas en la bandeja exclusiva de Análisis.</p>
        </header>

        <section class="vd-card vd-form">
            <asp:Panel ID="pnlMensaje" runat="server" Visible="false" CssClass="vd-message"><asp:Label ID="lblMensaje" runat="server" /></asp:Panel>
            <div class="vd-section-title">Cliente y referencia</div>
            <div class="vd-grid">
                <div class="vd-field vd-field--6">
                    <label>Cliente / razón social *</label>
                    <telerik:RadAutoCompleteBox ID="txtCliente" runat="server" AutoPostBack="true" AllowCustomEntry="false" InputType="Token" Culture="es-ES" DataSourceID="dsClientes" DataTextField="nombreRazonSocial" DataValueField="codCliente" EmptyMessage="Buscar cliente..." OnClientEntryAdding="vdClienteUnico" OnDataSourceSelect="txtCliente_DataSourceSelect" OnEntryAdded="txtCliente_EntryAdded" Width="100%" />
                    <asp:SqlDataSource ID="dsClientes" runat="server" ConnectionString="<%$ ConnectionStrings:DB_9AE444_facturacionAvConnectionString %>" SelectCommand="SELECT TOP 20 codCliente,nombreRazonSocial FROM CLIENTES WHERE estado='A' ORDER BY nombreRazonSocial" />
                </div>
                <div class="vd-field">
                    <label>Número del proceso *</label>
                    <asp:TextBox ID="txtProceso" runat="server" CssClass="vd-control" MaxLength="50" />
                </div>
                <div class="vd-field">
                    <label>Número de cotización</label>
                    <asp:TextBox ID="txtCotizacion" runat="server" CssClass="vd-control" MaxLength="50" />
                    <span class="vd-help">Si lo deja vacío, se generará automáticamente.</span>
                </div>
            </div>

            <div class="vd-section-title">Servicio y especificaciones</div>
            <div class="vd-grid">
                <div class="vd-field vd-field--6"><label>Línea tributaria</label><asp:TextBox ID="txtLinea" runat="server" Text="TRIBUTARIA" ReadOnly="true" CssClass="vd-control vd-readonly" /></div>
                <div class="vd-field vd-field--6"><label>Servicio *</label><asp:DropDownList ID="ddlServicio" runat="server" CssClass="vd-control" AutoPostBack="true" OnSelectedIndexChanged="ddlServicio_SelectedIndexChanged" /></div>
                <div class="vd-field vd-field--12"><label>Detalle del servicio</label><asp:TextBox ID="txtDetalle" runat="server" CssClass="vd-control" MaxLength="500" /><span class="vd-help">Se completa con el servicio seleccionado y puede editarse.</span></div>
                <div class="vd-field vd-field--12"><label>Especificaciones del servicio</label><asp:TextBox ID="txtEspecificaciones" runat="server" TextMode="MultiLine" MaxLength="500" placeholder="Ingrese las especificaciones particulares de la solicitud..." /></div>
                <div class="vd-field vd-field--6"><label>Periodo desde (mes y año) *</label><asp:TextBox ID="txtDesde" runat="server" TextMode="Month" CssClass="vd-control" /></div>
                <div class="vd-field vd-field--6"><label>Periodo hasta (mes y año) *</label><asp:TextBox ID="txtHasta" runat="server" TextMode="Month" CssClass="vd-control" /></div>
            </div>

            <div class="vd-section-title">Asignación y fechas</div>
            <div class="vd-grid">
                <div class="vd-field"><label>Vendedor</label><asp:TextBox ID="txtVendedor" runat="server" ReadOnly="true" CssClass="vd-control vd-readonly" Text="Seleccione un cliente" /></div>
                <div class="vd-field"><label>Fecha de venta</label><asp:TextBox ID="txtFechaVenta" runat="server" TextMode="Date" ReadOnly="true" CssClass="vd-control vd-readonly" /></div>
                <div class="vd-field"><label>Fecha de entrega *</label><asp:TextBox ID="txtFechaEntrega" runat="server" TextMode="Date" CssClass="vd-control" /><span class="vd-help">Se calcula automáticamente y puede editarse.</span></div>
            </div>

            <div class="vd-actions">
                <asp:Button ID="btnCancelar" runat="server" Text="CANCELAR" CssClass="vd-btn vd-btn--secondary" OnClick="btnCancelar_Click" CausesValidation="false" />
                <asp:Button ID="btnPreanalisis" runat="server" Text="PREANÁLISIS" CssClass="vd-btn vd-btn--pre" OnClick="btnPreanalisis_Click" />
                <asp:Button ID="btnProcesar" runat="server" Text="PROCESAR" CssClass="vd-btn vd-btn--primary" OnClick="btnProcesar_Click" />
            </div>
        </section>
    </div>
</asp:Content>
