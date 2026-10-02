with open('c:\\sistemas\\CRM\\AspxMvc\\GestionTributaria\\ServicioClienteCRM.aspx.cs', 'r', encoding='utf-8') as f:
    text = f.read()

import re
match = re.search(r'private void CargarOportunidad\(int id\).*?private string NumeroFormato', text, re.DOTALL)
if match:
    print(match.group(0)[:2000])