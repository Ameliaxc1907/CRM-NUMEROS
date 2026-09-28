with open('c:\\sistemas\\CRM\\AspxMvc\\GestionTributaria\\ServicioClienteCRM.aspx', 'r', encoding='utf-8') as f:
    html = f.read()

import re

# Find the autocomplete div
acb_match = re.search(r'<div class="op-field" style="grid-column: span 1 !important;"><label>Buscar Cliente.*?</div>', html, re.DOTALL)
if acb_match:
    acb_div = acb_match.group(0)
    # Remove it from its current position
    html = html.replace(acb_div, '')
    
    # Insert it right after <div id="opClientePotencial"...>
    insert_point = r'<div id="opClientePotencial" class="op-form-grid" style="padding-top:10px;">'
    html = html.replace(insert_point, insert_point + '\n                              ' + acb_div)

# Fix read-only of telefono while we are at it and the spelling
html = html.replace('<div class="op-field"><label>TelǸfono</label><asp:TextBox ID="txtClientePotencialTelefono" runat="server" CssClass="op-input" /></div>', '<div class="op-field"><label>Tel&eacute;fono</label><asp:TextBox ID="txtClientePotencialTelefono" runat="server" CssClass="op-input" ReadOnly="true" /></div>')

with open('c:\\sistemas\\CRM\\AspxMvc\\GestionTributaria\\ServicioClienteCRM.aspx', 'w', encoding='utf-8') as f:
    f.write(html)