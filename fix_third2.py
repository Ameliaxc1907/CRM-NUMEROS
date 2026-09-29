with open('c:\\sistemas\\CRM\\AspxMvc\\GestionTributaria\\ServicioClienteCRM.aspx', 'r', encoding='utf-8') as f:
    lines = f.readlines()

for i in range(len(lines)):
    if 'pnlDetalleReunion' in lines[i] and i+1 < len(lines):
        lines[i+1] = '                        <div class="op-section-title" style="background:#e0f2fe; color:#0369a1;">Etapa Actual: Reuni&oacute;n / Gesti&oacute;n</div>\n'

with open('c:\\sistemas\\CRM\\AspxMvc\\GestionTributaria\\ServicioClienteCRM.aspx', 'w', encoding='utf-8') as f:
    f.writelines(lines)