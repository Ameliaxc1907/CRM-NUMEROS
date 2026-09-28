with open('c:\\sistemas\\CRM\\AspxMvc\\GestionTributaria\\Oportunidades.aspx', 'r', encoding='utf-8') as f:
    text = f.read()

# Revert broken dashes
text = text.replace('&#9660;', '-')
text = text.replace('&#9650;', '-')
text = text.replace('es-EC', 'es-EC') # ensure standard dashes

with open('c:\\sistemas\\CRM\\AspxMvc\\GestionTributaria\\Oportunidades.aspx', 'w', encoding='utf-8') as f:
    f.write(text)

with open('c:\\sistemas\\CRM\\AspxMvc\\GestionTributaria\\Oportunidades.aspx', 'r', encoding='utf-8') as f:
    lines = f.readlines()

for i in range(len(lines)):
    if 'details.crm-details summary:after' in lines[i]:
        lines[i] = '    details.crm-details summary:after { content: "&#9660;"; font-size:10px; float:right; margin-top:2px; }\n'
    if 'details.crm-details[open] summary:after' in lines[i]:
        lines[i] = '    details.crm-details[open] summary:after { content: "&#9650;"; }\n'
    if 'ID="btn&iquest;Eliminar"' in lines[i] or 'btn&iquest;Eliminar_Click' in lines[i]:
        lines[i] = lines[i].replace('btn&iquest;Eliminar', 'btnEliminar')

with open('c:\\sistemas\\CRM\\AspxMvc\\GestionTributaria\\Oportunidades.aspx', 'w', encoding='utf-8') as f:
    f.writelines(lines)