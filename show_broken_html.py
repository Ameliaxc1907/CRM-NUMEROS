with open('c:\\sistemas\\CRM\\AspxMvc\\GestionTributaria\\ServicioClienteCRM.aspx', 'r', encoding='utf-8-sig') as f:
    text = f.read()

import re
match = re.search(r'<div id="tabLlamada".*?<asp:Panel ID="pnlTablero"', text, re.DOTALL)
if match:
    print(match.group(0))