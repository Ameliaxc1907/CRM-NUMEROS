<%@ Page Title="HISTORIAL DEVUELTAS" Language="C#" MasterPageFile="~/Site1.Master" AutoEventWireup="true" CodeBehind="HistorialDevueltas.aspx.cs" Inherits="AspxMvc.GestionTributaria.HistorialDevueltas" %>
<asp:Content ID="Head" ContentPlaceHolderID="head" runat="server">
    <style>
        .hist-page { padding: 20px; }
        .hist-card { background: #fff; border: 1px solid #dbe5ef; border-radius: 12px; padding: 20px; margin-bottom: 16px; }
        .hist-card h1 { color: #12395b; margin-top: 0; }
        .hist-filters { display: flex; flex-wrap: wrap; align-items: end; gap: 14px; }
        .hist-filters label { display: block; font-weight: 600; margin-bottom: 6px; }
        .hist-filters input, .hist-filters select { padding: 8px; border: 1px solid #cbd5e1; border-radius: 5px; }
        .hist-table { overflow-x: auto; }
        .hist-message { white-space: pre-wrap; overflow-wrap: anywhere; min-width: 260px; }
        .hist-status { display: block; margin: 12px 0; }
    </style>
</asp:Content>
<asp:Content ID="Body" ContentPlaceHolderID="MainContent" runat="server">
    <div class="hist-page">
        <section class="hist-card">
            <h1>HISTORIAL DEVUELTAS</h1>
            <p>Consulte cada devolución y retorno con su motivo o gestión realizada, área de origen, destino, autor y fecha y hora.</p>
            <asp:Label ID="Alcance" runat="server" CssClass="hist-status" />
            <div class="hist-filters">
                <div><asp:Label runat="server" AssociatedControlID="Busqueda" Text="Venta, proceso, cliente o servicio" /><asp:TextBox ID="Busqueda" runat="server" MaxLength="200" /></div>
                <div><asp:Label runat="server" AssociatedControlID="Movimiento" Text="Movimiento" /><asp:DropDownList ID="Movimiento" runat="server"><asp:ListItem Value="">Todos</asp:ListItem><asp:ListItem Value="DEVOLUCION">Devolución</asp:ListItem><asp:ListItem Value="RETORNO">Retorno</asp:ListItem></asp:DropDownList></div>
                <div><asp:Label runat="server" AssociatedControlID="Desde" Text="Desde" /><asp:TextBox ID="Desde" runat="server" TextMode="Date" /></div>
                <div><asp:Label runat="server" AssociatedControlID="Hasta" Text="Hasta" /><asp:TextBox ID="Hasta" runat="server" TextMode="Date" /></div>
                <asp:Button ID="Consultar" runat="server" Text="Consultar" OnClick="Consultar_Click" />
                <asp:Button ID="Limpiar" runat="server" Text="Limpiar" OnClick="Limpiar_Click" />
            </div>
            <asp:Label ID="Mensaje" runat="server" CssClass="hist-status" role="status" />
        </section>
        <section class="hist-card hist-table">
            <telerik:RadGrid ID="Historial" runat="server" AutoGenerateColumns="false" AllowPaging="true" AllowCustomPaging="true" PageSize="30" OnNeedDataSource="Historial_NeedDataSource">
                <MasterTableView NoMasterRecordsText="No hay devoluciones ni retornos para los filtros seleccionados.">
                    <Columns>
                        <telerik:GridBoundColumn DataField="Fecha" HeaderText="Fecha y hora" DataFormatString="{0:dd/MM/yyyy HH:mm:ss}" HtmlEncode="true" />
                        <telerik:GridBoundColumn DataField="VentaId" HeaderText="Venta" HtmlEncode="true" />
                        <telerik:GridBoundColumn DataField="Proceso" HeaderText="Proceso" HtmlEncode="true" />
                        <telerik:GridBoundColumn DataField="Cliente" HeaderText="Cliente" HtmlEncode="true" />
                        <telerik:GridBoundColumn DataField="Servicio" HeaderText="Servicio" HtmlEncode="true" />
                        <telerik:GridBoundColumn DataField="Movimiento" HeaderText="Movimiento" HtmlEncode="true" />
                        <telerik:GridBoundColumn DataField="AreaOrigen" HeaderText="Desde" HtmlEncode="true" />
                        <telerik:GridBoundColumn DataField="AreaDestino" HeaderText="Hacia" HtmlEncode="true" />
                        <telerik:GridBoundColumn DataField="UsuarioNombre" HeaderText="Realizado por" HtmlEncode="true" />
                        <telerik:GridBoundColumn DataField="PerfilNombre" HeaderText="Perfil" HtmlEncode="true" />
                        <telerik:GridBoundColumn DataField="Motivo" HeaderText="Motivo / gestión realizada" HtmlEncode="true"><ItemStyle CssClass="hist-message" /></telerik:GridBoundColumn>
                    </Columns>
                </MasterTableView>
                <PagerStyle Mode="NextPrevAndNumeric" AlwaysVisible="true" />
            </telerik:RadGrid>
        </section>
    </div>
</asp:Content>
