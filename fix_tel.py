with open('c:\\sistemas\\CRM\\AspxMvc\\GestionTributaria\\ServicioClienteCRM.aspx', 'r', encoding='utf-8') as f:
    html = f.read()

import re
html = re.sub(r'<div class="op-field"><label>.*?fono</label><asp:TextBox ID="txtClientePotencialTelefono".*?/></div>', '<div class="op-field"><label>Tel&eacute;fono</label><asp:TextBox ID="txtClientePotencialTelefono" runat="server" CssClass="op-input" ReadOnly="true" /></div>', html)

with open('c:\\sistemas\\CRM\\AspxMvc\\GestionTributaria\\ServicioClienteCRM.aspx', 'w', encoding='utf-8') as f:
    f.write(html)