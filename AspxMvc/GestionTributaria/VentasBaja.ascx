<%@ Control Language="C#" AutoEventWireup="false" CodeBehind="VentasBaja.ascx.cs" Inherits="AspxMvc.GestionTributaria.VentasBaja" %>
<div style="overflow-x:auto;padding:12px">
    <p>Servicios dados de baja. La reactivación conserva el estado del proceso y sus datos.</p>
    <asp:Label ID="lblResultado" runat="server" role="status" />
    <asp:GridView ID="gridBajas" runat="server" AutoGenerateColumns="false" CssClass="cartera-grid"
        EmptyDataText="No hay servicios dados de baja con estos filtros." OnRowCommand="Reactivar_Command">
        <Columns>
            <asp:BoundField DataField="Proceso" HeaderText="Proceso" />
            <asp:BoundField DataField="Cliente" HeaderText="Cliente" />
            <asp:BoundField DataField="Servicio" HeaderText="Servicio" />
            <asp:BoundField DataField="FechaVenta" HeaderText="Fecha de venta" DataFormatString="{0:dd/MM/yyyy}" />
            <asp:TemplateField HeaderText="Acción"><ItemTemplate>
                <asp:LinkButton runat="server" Text="Reactivar" CommandName="ReactivarVenta"
                    CommandArgument='<%# Eval("VentaId") %>' CausesValidation="false"
                    OnClientClick="return confirm('¿Reactivar este servicio?');" />
            </ItemTemplate></asp:TemplateField>
        </Columns>
    </asp:GridView>
    <asp:Button ID="btnAnterior" runat="server" Text="Anterior" OnClick="Anterior_Click" CausesValidation="false" />
    <asp:Label ID="lblPagina" runat="server" />
    <asp:Button ID="btnSiguiente" runat="server" Text="Siguiente" OnClick="Siguiente_Click" CausesValidation="false" />
</div>
