import re

with open('c:\\sistemas\\CRM\\AspxMvc\\GestionTributaria\\Oportunidades.aspx', 'r', encoding='utf-8') as f:
    text = f.read()

text = text.replace('&iquest;&iquest;Eliminar', 'Eliminar')
text = text.replace('btn&iquest;Eliminar', 'btnEliminar')

with open('c:\\sistemas\\CRM\\AspxMvc\\GestionTributaria\\Oportunidades.aspx', 'w', encoding='utf-8') as f:
    f.write(text)

with open('c:\\sistemas\\CRM\\AspxMvc\\GestionTributaria\\ServicioClienteCRM.aspx', 'r', encoding='utf-8') as f:
    text = f.read()

text = text.replace('&iquest;&iquest;Eliminar', 'Eliminar')
text = text.replace('btn&iquest;Eliminar', 'btnEliminar')

with open('c:\\sistemas\\CRM\\AspxMvc\\GestionTributaria\\ServicioClienteCRM.aspx', 'w', encoding='utf-8') as f:
    f.write(text)