def fix_dashes(filepath):
    with open(filepath, 'r', encoding='utf-8', errors='ignore') as f:
        text = f.read()

    text = text.replace('&#9660;', '-')
    text = text.replace('&#9650;', '-')

    with open(filepath, 'w', encoding='utf-8') as f:
        f.write(text)

fix_dashes('c:\\sistemas\\CRM\\AspxMvc\\GestionTributaria\\ServicioClienteCRM.aspx')
fix_dashes('c:\\sistemas\\CRM\\AspxMvc\\GestionTributaria\\Oportunidades.aspx')

with open('c:\\sistemas\\CRM\\AspxMvc\\GestionTributaria\\ServicioClienteCRM.aspx', 'r', encoding='utf-8') as f:
    lines = f.readlines()

for i in range(len(lines)):
    if 'details.crm-details summary:after' in lines[i]:
        lines[i] = '    details.crm-details summary:after { content: "&#9660;"; font-size:10px; float:right; margin-top:2px; }\n'
    if 'details.crm-details[open] summary:after' in lines[i]:
        lines[i] = '    details.crm-details[open] summary:after { content: "&#9650;"; }\n'

with open('c:\\sistemas\\CRM\\AspxMvc\\GestionTributaria\\ServicioClienteCRM.aspx', 'w', encoding='utf-8') as f:
    f.writelines(lines)

with open('c:\\sistemas\\CRM\\AspxMvc\\GestionTributaria\\Oportunidades.aspx', 'r', encoding='utf-8') as f:
    lines = f.readlines()

for i in range(len(lines)):
    if 'details.crm-details summary:after' in lines[i]:
        lines[i] = '    details.crm-details summary:after { content: "&#9660;"; font-size:10px; float:right; margin-top:2px; }\n'
    if 'details.crm-details[open] summary:after' in lines[i]:
        lines[i] = '    details.crm-details[open] summary:after { content: "&#9650;"; }\n'

with open('c:\\sistemas\\CRM\\AspxMvc\\GestionTributaria\\Oportunidades.aspx', 'w', encoding='utf-8') as f:
    f.writelines(lines)
