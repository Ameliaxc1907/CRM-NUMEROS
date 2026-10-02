with open('c:\\sistemas\\CRM\\AspxMvc\\GestionTributaria\\ServicioClienteCRM.aspx', 'r', encoding='utf-8-sig') as f:
    text = f.read()

import re

# Find the start of hub-tabs and the start of pnlTablero
match = re.search(r'(<ul class="hub-tabs">.*?)(\s*</asp:Panel>\s*</asp:Panel>\s*</div>\s*</asp:Panel>\s*<asp:Panel ID="pnlTablero")', text, re.DOTALL)
if match:
    tabs_content = match.group(1)
    
    # We will reconstruct everything correctly.
    # We know that we need to extract tabWhatsapp, tabCorreo, tabNota, tabLlamada, and tabActividad.
    # Actually, tabActividad seems to be missing in my current file?! Let me check.