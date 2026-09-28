with open('c:\\sistemas\\CRM\\AspxMvc\\GestionTributaria\\ServicioClienteCRM.aspx', 'r', encoding='utf-8') as f:
    lines = f.readlines()

for i in range(len(lines)):
    if 'details.crm-details summary:after' in lines[i]:
        lines[i] = '    details.crm-details summary:after { content: "&#9660;"; font-size:10px; float:right; margin-top:2px; }\n'
    if 'details.crm-details[open] summary:after' in lines[i]:
        lines[i] = '    details.crm-details[open] summary:after { content: "&#9650;"; }\n'
    lines[i] = lines[i].replace('-', '')

with open('c:\\sistemas\\CRM\\AspxMvc\\GestionTributaria\\ServicioClienteCRM.aspx', 'w', encoding='utf-8') as f:
    f.writelines(lines)