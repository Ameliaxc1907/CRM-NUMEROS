with open('c:\\sistemas\\CRM\\AspxMvc\\GestionTributaria\\ServicioClienteCRM.aspx.cs', 'r', encoding='utf-8') as f:
    text = f.read()

import re
text = re.sub(r'SELECT idParam FROM GTTELEFONOSPARAM', r'SELECT sec FROM GTTELEFONOSPARAM', text)
text = re.sub(r'SELECT idParam FROM GTEMAILPARAM', r'SELECT sec FROM GTEMAILPARAM', text)

with open('c:\\sistemas\\CRM\\AspxMvc\\GestionTributaria\\ServicioClienteCRM.aspx.cs', 'w', encoding='utf-8') as f:
    f.write(text)