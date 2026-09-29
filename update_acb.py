import re

with open('c:/sistemas/CRM/AspxMvc/GestionTributaria/ServicioClienteCRM.aspx', 'r', encoding='utf-8') as f:
    html = f.read()

# Replace the opClientePotencial section
old_html = r'<div id="opClientePotencial".*?</details>'
new_html = '''<div id="opClientePotencial" class="op-form-grid" style="padding-top:10px;">
    <div class="op-field" style="grid-column:1/-1;">
        <label>Cliente (Seleccionar)</label>
        <telerik:RadAutoCompleteBox ID="acbCliente" runat="server" Width="100%" DropDownWidth="400"
            DataSourceID="SqlClientesOportunidad" DataTextField="nombreRazonSocial" DataValueField="codCliente" 
            OnDataSourceSelect="acbCliente_DataSourceSelect" OnEntryAdded="acbCliente_EntryAdded">
        </telerik:RadAutoCompleteBox>
        <asp:SqlDataSource ID="SqlClientesOportunidad" runat="server" ConnectionString="<%$ ConnectionStrings:DB_9AE444_facturacionAvConnectionString %>" SelectCommand="SELECT TOP 100 codCliente,nombreRazonSocial FROM CLIENTES WHERE estado='A' AND (nombreRazonSocial LIKE @filtro OR cedula LIKE @filtro OR ruc LIKE @filtro)">
            <SelectParameters>
                <asp:Parameter Name="filtro" DefaultValue="%" />
            </SelectParameters>
        </asp:SqlDataSource>
        <asp:HiddenField ID="hdnClienteId" runat="server" />
        <asp:Label ID="lblClienteSeleccionado" runat="server" Font-Bold="true" ForeColor="#0b2853" />
    </div>
    <div class="op-field"><label>Origen / Tipo Caso</label><asp:DropDownList ID="ddlOrigen" runat="server" CssClass="op-select"><asp:ListItem>Soporte T&eacute;cnico</asp:ListItem><asp:ListItem>Renovaci&oacute;n</asp:ListItem><asp:ListItem>Capacitaci&oacute;n</asp:ListItem><asp:ListItem>Queja</asp:ListItem><asp:ListItem>Duda Tributaria</asp:ListItem><asp:ListItem>Llamada</asp:ListItem><asp:ListItem>Otro</asp:ListItem></asp:DropDownList></div>
    <div style="display:none;">
        <asp:TextBox ID="txtClientePotencialNombre" runat="server" />
        <asp:TextBox ID="txtClientePotencialTelefono" runat="server" />
        <asp:TextBox ID="txtClientePotencialCorreo" runat="server" />
        <asp:DropDownList ID="ddlCliente" runat="server" />
    </div>
    <div style="display:flex; gap:10px; font-size:11px; color:#64748b; margin-top:5px; grid-column:1/-1;">
        <div><b>Creado:</b> <asp:Label ID="lblFechaCreacion" runat="server" /></div>
        <div><b>Resp:</b> <asp:Label ID="lblResponsable" runat="server" /></div>
    </div>
</div>
</details>'''

html = re.sub(old_html, new_html, html, flags=re.DOTALL)
with open('c:/sistemas/CRM/AspxMvc/GestionTributaria/ServicioClienteCRM.aspx', 'w', encoding='utf-8') as f:
    f.write(html)
