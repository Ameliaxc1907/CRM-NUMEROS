with open('c:\\sistemas\\CRM\\AspxMvc\\GestionTributaria\\ServicioClienteCRM.aspx.cs', 'r', encoding='utf-8') as f:
    lines = f.readlines()

for i in range(len(lines)):
    if 'crm.RegistrarInteraccionPublica(SeguimientoActual' in lines[i]:
        # replace the closing parenthesis with , true)
        lines[i] = lines[i].replace(');', ', true);')

with open('c:\\sistemas\\CRM\\AspxMvc\\GestionTributaria\\ServicioClienteCRM.aspx.cs', 'w', encoding='utf-8') as f:
    f.writelines(lines)