with open('c:\\sistemas\\CRM\\AspxMvc\\GestionTributaria\\Inicio.aspx', 'r', encoding='utf-8') as f:
    text = f.read()

import re
match = re.search(r'pantallas peque.as', text)
if match:
    print(f"UTF-8 read: {match.group(0).encode('utf-8')}")

with open('c:\\sistemas\\CRM\\AspxMvc\\GestionTributaria\\Inicio.aspx', 'r', encoding='latin-1') as f:
    text = f.read()

match = re.search(r'pantallas peque.as', text)
if match:
    print(f"Latin-1 read: {match.group(0).encode('latin-1')}")