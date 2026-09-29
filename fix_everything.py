with open('c:\\sistemas\\CRM\\AspxMvc\\GestionTributaria\\ServicioClienteCRM.aspx', 'r', encoding='utf-8', errors='ignore') as f:
    text = f.read()

# Revert broken dashes
text = text.replace('&#9660;', '-')

# Revert broken arrows
text = text.replace('&#9650;', '-')

text = text.replace('Descripci\ufffdn', 'Descripci&oacute;n')
text = text.replace('Reuni\ufffdn', 'Reuni&oacute;n')
text = text.replace('Cotizaci\ufffdn', 'Cotizaci&oacute;n')
text = text.replace('Atenci\ufffdn', 'Atenci&oacute;n')
text = text.replace('M\u01f8todo', 'M&eacute;todo')
text = text.replace('MǸtodo', 'M&eacute;todo')
text = text.replace('TelǸfono', 'Tel&eacute;fono')
text = text.replace('telǸfono', 'tel&eacute;fono')

text = text.replace('Etapa Actual: Cita', 'Etapa Actual: Nuevo')
text = text.replace('Etapa Actual: Reuni&oacute;n', 'Etapa Actual: En Atenci&oacute;n')
text = text.replace('Etapa Actual: Cotizaci&oacute;n', 'Etapa Actual: Resuelto')

text = text.replace('Informaci\ufffdn', 'Informaci&oacute;n')

with open('c:\\sistemas\\CRM\\AspxMvc\\GestionTributaria\\ServicioClienteCRM.aspx', 'w', encoding='utf-8') as f:
    f.write(text)