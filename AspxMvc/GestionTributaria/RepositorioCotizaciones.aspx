<%@ Page Title="Repositorio de cotizaciones" Language="C#" MasterPageFile="~/Site1.Master" AutoEventWireup="true" CodeBehind="RepositorioCotizaciones.aspx.cs" Inherits="AspxMvc.GestionTributaria.RepositorioCotizaciones" %>
<asp:Content ID="RepositorioHead" ContentPlaceHolderID="head" runat="server">
    <style>
        .quotes-page { max-width: 1500px; margin: 0 auto; padding: 24px; color: #17304e; }
        .quotes-header { display: flex; justify-content: space-between; gap: 20px; align-items: center; margin-bottom: 20px; }
        .quotes-header h1 { margin: 0; font-size: 30px; font-weight: 750; color: #133866; }
        .quotes-header p { margin: 5px 0 0; color: #63738a; }
        .quote-button { display: inline-block; border-radius: 7px; padding: 11px 17px; text-decoration: none; font-weight: 700; border: 1px solid #0b8058; background: #087b55; color: #fff; }
        .quote-button:hover { color: #fff; background: #056846; text-decoration: none; }
        .quote-card { background: #fff; border: 1px solid #e1e8f1; border-radius: 9px; box-shadow: 0 2px 9px rgba(18, 47, 84, .06); padding: 18px; margin-bottom: 18px; }
        .quotes-filters { display: grid; grid-template-columns: 1fr 1fr 150px 150px 1.3fr auto; gap: 14px; align-items: end; }
        .quotes-filters label { display: block; font-size: 12px; font-weight: 700; color: #52647b; margin-bottom: 6px; }
        .quotes-filters select, .quotes-filters input[type=text] { width: 100%; height: 35px; padding: 6px 9px; border: 1px solid #cfdbe8; border-radius: 5px; color: #263c56; background: #fff; }
        .filter-actions { white-space: nowrap; }
        .filter-actions a { display: inline-block; padding: 9px 13px; border-radius: 5px; text-decoration: none; font-size: 13px; font-weight: 700; }
        .filter-search { background: #1d5ed8; color: #fff; border: 1px solid #1d5ed8; }
        .filter-clear { color: #536981; border: 1px solid #cfdbe8; margin-left: 5px; background: #fff; }
        .quotes-summary { display: grid; grid-template-columns: repeat(6, minmax(115px, 1fr)); gap: 12px; margin-bottom: 18px; }
        .summary-item { border: 1px solid #e2e9f2; border-radius: 8px; padding: 12px 14px; border-top: 3px solid #2d68d8; background: #fff; }
        .summary-item.pending { border-top-color: #e89d14; }.summary-item.accepted { border-top-color: #178c5f; }.summary-item.rejected { border-top-color: #dc4d50; }.summary-item.converted { border-top-color: #1685a8; }.summary-item.total { border-top-color: #744ee8; }
        .summary-label { display: block; color: #66778e; font-size: 12px; }.summary-value { display: block; color: #1a3559; font-size: 23px; font-weight: 750; margin-top: 4px; }
        .quotes-layout { display: grid; grid-template-columns: minmax(0, 1fr) 310px; gap: 18px; align-items: start; }
        .quote-table { width: 100%; border-collapse: collapse; font-size: 12px; }
        .quote-table th { padding: 10px 8px; color: #617188; text-align: left; border-bottom: 1px solid #dbe4ee; font-weight: 700; white-space: nowrap; }
        .quote-table td { padding: 11px 8px; color: #334a65; vertical-align: middle; border-bottom: 1px solid #edf1f6; }
        .quote-table tr:hover td { background: #f7faff; }.quote-table .quote-code { color: #1c5ed4; font-weight: 700; }.quote-table .quote-client { font-weight: 700; color: #294666; }
        .state { display: inline-block; border-radius: 12px; padding: 3px 8px; font-size: 10px; font-weight: 700; white-space: nowrap; background: #edf1f5; color: #607086; }.state-accepted { background: #e1f5ea; color: #168254; }.state-pending { background: #fff4d8; color: #a66b03; }.state-rejected { background: #fde8e9; color: #c33c42; }.state-draft { background: #e8efff; color: #3560b7; }.state-converted { background: #e0f4fa; color: #13718d; }
        .detail-action { display: inline-block; color: #1c5ed4; border: 1px solid #ccdaf1; background: #fff; border-radius: 5px; padding: 5px 8px; text-decoration: none; font-weight: 700; margin: 2px; }.detail-action:hover { background: #eef4ff; text-decoration: none; }.send-action { color: #fff; background: #b86a08; border-color: #b86a08; }.send-action:hover { color: #fff; background: #965606; }.sale-action { color: #fff; background: #1d5ed8; border-color: #1d5ed8; }.sale-action:hover { color: #fff; background: #174eaf; }
        .quotes-empty { padding: 35px; text-align: center; color: #718198; }.quote-detail { min-height: 245px; }.quote-detail h3 { margin: 0 0 14px; color: #21476f; font-size: 16px; }.detail-code { color: #1d5ed8; font-size: 17px; font-weight: 750; margin-bottom: 12px; }.detail-row { border-bottom: 1px solid #edf1f6; padding: 8px 0; }.detail-label { display: block; color: #78879b; font-size: 11px; }.detail-value { color: #2b4767; font-size: 13px; font-weight: 600; word-break: break-word; }.detail-total { margin-top: 15px; padding: 11px; border-radius: 6px; background: #e9f7ef; color: #14734b; font-size: 16px; font-weight: 750; }
        .pager { padding-top: 14px; text-align: right; }.pager a, .pager span { display: inline-block; padding: 5px 9px; margin-left: 3px; border: 1px solid #d9e2ec; border-radius: 4px; color: #315f9e; text-decoration: none; }.pager span { background: #1d5ed8; color: #fff; }
        @media (max-width: 1100px) { .quotes-filters { grid-template-columns: 1fr 1fr; }.quotes-layout { grid-template-columns: 1fr; }.quotes-summary { grid-template-columns: repeat(3, 1fr); } }
        @media (max-width: 640px) { .quotes-page { padding: 14px; }.quotes-header { align-items: flex-start; flex-direction: column; }.quotes-summary { grid-template-columns: 1fr 1fr; }.quotes-filters { grid-template-columns: 1fr; }.quote-card { overflow-x: auto; } }
    </style>
</asp:Content>
<asp:Content ID="RepositorioBody" ContentPlaceHolderID="MainContent" runat="server">
    <div class="quotes-page">
        <div class="quotes-header">
            <div><h1>Repositorio de cotizaciones</h1><p>Consulta, filtra y revisa las cotizaciones generadas en el CRM.</p></div>
            <asp:HyperLink ID="lnkNuevaCotizacion" runat="server" CssClass="quote-button" NavigateUrl="~/GestionTributaria/GTVENTAS.aspx?modo=COTIZACION">+ Nueva cotización</asp:HyperLink>
        </div>
        <div class="quote-card">
            <div class="quotes-filters">
                <div><label for="ddlEstado">Estado</label><asp:DropDownList ID="ddlEstado" runat="server"><asp:ListItem Value="">Todos los estados</asp:ListItem><asp:ListItem Value="BORRADOR">Borrador</asp:ListItem><asp:ListItem Value="PENDIENTE">Pendiente</asp:ListItem><asp:ListItem Value="APROBADO">Aceptada</asp:ListItem><asp:ListItem Value="RECHAZADO">Rechazada</asp:ListItem><asp:ListItem Value="CONVERTIDA">Convertida a venta</asp:ListItem></asp:DropDownList></div>
                <div><label for="ddlServicio">Servicio</label><asp:DropDownList ID="ddlServicio" runat="server" /></div>
                <div><label for="txtDesde">Desde</label><telerik:RadDatePicker ID="txtDesde" runat="server" Width="100%" RenderMode="Lightweight" /></div>
                <div><label for="txtHasta">Hasta</label><telerik:RadDatePicker ID="txtHasta" runat="server" Width="100%" RenderMode="Lightweight" /></div>
                <div><label for="txtBuscar">Buscar</label><asp:TextBox ID="txtBuscar" runat="server" placeholder="N.º, cliente o servicio" /></div>
                <div class="filter-actions"><asp:LinkButton ID="btnBuscar" runat="server" CssClass="filter-search" OnClick="btnBuscar_Click">Buscar</asp:LinkButton><asp:LinkButton ID="btnLimpiar" runat="server" CssClass="filter-clear" OnClick="btnLimpiar_Click">Limpiar</asp:LinkButton></div>
            </div>
        </div>
        <div class="quotes-summary">
            <div class="summary-item total"><span class="summary-label">Generadas</span><asp:Label ID="lblTotal" runat="server" CssClass="summary-value" /></div>
            <div class="summary-item"><span class="summary-label">Borrador</span><asp:Label ID="lblBorrador" runat="server" CssClass="summary-value" /></div>
            <div class="summary-item pending"><span class="summary-label">Pendientes</span><asp:Label ID="lblPendiente" runat="server" CssClass="summary-value" /></div>
            <div class="summary-item accepted"><span class="summary-label">Aceptadas</span><asp:Label ID="lblAceptada" runat="server" CssClass="summary-value" /></div>
            <div class="summary-item rejected"><span class="summary-label">Rechazadas</span><asp:Label ID="lblRechazada" runat="server" CssClass="summary-value" /></div>
            <div class="summary-item converted"><span class="summary-label">Convertidas</span><asp:Label ID="lblConvertida" runat="server" CssClass="summary-value" /></div>
        </div>
        <div class="quotes-layout">
            <div class="quote-card">
                <asp:GridView ID="grdCotizaciones" runat="server" AutoGenerateColumns="False" CssClass="quote-table" GridLines="None" DataKeyNames="Id" AllowPaging="True" PageSize="15" OnPageIndexChanging="grdCotizaciones_PageIndexChanging" OnRowCommand="grdCotizaciones_RowCommand" EmptyDataText="No se encontraron cotizaciones con los filtros seleccionados.">
                    <Columns>
                        <asp:BoundField DataField="NumCotizacion" HeaderText="N.º cotización" ItemStyle-CssClass="quote-code" />
                        <asp:BoundField DataField="Cliente" HeaderText="Cliente" ItemStyle-CssClass="quote-client" />
                        <asp:BoundField DataField="Servicio" HeaderText="Servicio" />
                        <asp:TemplateField HeaderText="Estado"><ItemTemplate><span class='<%# EstadoCss(Eval("Estado")) %>'><%# EstadoLegible(Eval("Estado")) %></span></ItemTemplate></asp:TemplateField>
                        <asp:TemplateField HeaderText="Valor total"><ItemTemplate><%# FormatearValor(Eval("Total")) %></ItemTemplate></asp:TemplateField>
                        <asp:BoundField DataField="Vendedor" HeaderText="Vendedor" />
                        <asp:BoundField DataField="Fecha" HeaderText="Fecha" />
                        <asp:TemplateField HeaderText="Acciones"><ItemTemplate><asp:LinkButton ID="btnDetalle" runat="server" CssClass="detail-action" CommandName="Detalle" CommandArgument='<%# Eval("Id") %>'>Ver</asp:LinkButton><asp:LinkButton ID="btnEnviarAprobacion" runat="server" CssClass="detail-action send-action" CommandName="EnviarAprobacion" CommandArgument='<%# Eval("Id") %>' Visible='<%# PuedeEnviar(Eval("Estado")) %>' OnClientClick="return confirm('Se enviarán a Análisis todos los servicios incluidos en esta cotización. ¿Desea continuar?');">Enviar a aprobación</asp:LinkButton><asp:LinkButton ID="btnCrearVenta" runat="server" CssClass="detail-action sale-action" CommandName="CrearVenta" CommandArgument='<%# Eval("Id") %>' Visible='<%# PuedeConvertir(Eval("Estado")) %>' OnClientClick="return confirm('Se abrirá una nueva venta con los datos de esta cotización. ¿Desea continuar?');">Crear venta</asp:LinkButton></ItemTemplate></asp:TemplateField>
                    </Columns>
                    <PagerStyle CssClass="pager" />
                    <EmptyDataRowStyle CssClass="quotes-empty" />
                </asp:GridView>
            </div>
            <asp:Panel ID="pnlDetalle" runat="server" CssClass="quote-card quote-detail">
                <h3>Detalle de la cotización</h3>
                <asp:Panel ID="pnlSinDetalle" runat="server" CssClass="quotes-empty">Seleccione una cotización para consultar sus datos.</asp:Panel>
                <asp:Panel ID="pnlDatosDetalle" runat="server" Visible="false">
                    <div class="detail-code"><asp:Label ID="lblDetalleNumero" runat="server" /></div>
                    <div class="detail-row"><span class="detail-label">Cliente</span><span class="detail-value"><asp:Label ID="lblDetalleCliente" runat="server" /></span></div>
                    <div class="detail-row"><span class="detail-label">Servicio</span><span class="detail-value"><asp:Label ID="lblDetalleServicio" runat="server" /></span></div>
                    <div class="detail-row"><span class="detail-label">Estado</span><span class="detail-value"><asp:Label ID="lblDetalleEstado" runat="server" /></span></div>
                    <div class="detail-row"><span class="detail-label">Vendedor</span><span class="detail-value"><asp:Label ID="lblDetalleVendedor" runat="server" /></span></div>
                    <div class="detail-row"><span class="detail-label">Fecha de registro</span><span class="detail-value"><asp:Label ID="lblDetalleFecha" runat="server" /></span></div>
                    <div class="detail-row"><span class="detail-label">Detalle</span><span class="detail-value"><asp:Label ID="lblDetalleDescripcion" runat="server" /></span></div>
                    <div class="detail-total">Total: <asp:Label ID="lblDetalleTotal" runat="server" /></div>
                </asp:Panel>
            </asp:Panel>
        </div>
    </div>
</asp:Content>
