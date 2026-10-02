with open('c:\\sistemas\\CRM\\AspxMvc\\GestionTributaria\\ServicioClienteCRM.aspx', 'r', encoding='utf-8-sig') as f:
    text = f.read()

import re
print("op-right found:", 'op-right' in text)
match = re.search(r'<div class="op-right">(.*?)</asp:Panel>', text, re.DOTALL)
if match:
    print("Found op-right block!")
else:
    print("Not found regex!")