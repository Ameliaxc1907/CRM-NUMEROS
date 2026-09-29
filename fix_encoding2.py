import re
import io

with open('c:\\sistemas\\CRM\\AspxMvc\\GestionTributaria\\ServicioClienteCRM.aspx', 'r', encoding='utf-8') as f:
    text = f.read()

replacements = {
    'Comercial  CRM': 'Comercial &rsaquo; CRM',
    'fidelizacin': 'fidelizaci&oacute;n',
    'cotizacinn': 'cotizaci&oacute;n',
    'cotizacin': 'cotizaci&oacute;n',
    'Eliminar': '&iquest;Eliminar',
    'INFORMACI"N': 'INFORMACI&Oacute;N',
    'Informacin': 'Informaci&oacute;n',
    'Descripcin': 'Descripci&oacute;n',
    'Atencionn': 'Atenci&oacute;n',
    'MǸtodo': 'M&eacute;todo',
    'Reunin': 'Reuni&oacute;n',
    'Resuelton': 'Resuelto',
    'GESTI"N': 'GESTI&Oacute;N',
    'Y''': '&#128241;',
    'Y"': '&#9993;',
    'Y"?': '&#128221;',
    'Y"z': '&#128222;',
    'Y".': '&#128197;',
    'Lnea': 'L&iacute;nea',
    'Y""': '&#8635;',
    'orgenes': 'or&iacute;genes',
    'Conversin': 'Conversi&oacute;n',
    'telǸfono': 'tel&eacute;fono',
    'telfono': 'tel&eacute;fono',
    '-': '&#9660;',
    'btn&iquest;Eliminar': 'btnEliminar',
    'Y': '&#128241;'
}

for k, v in replacements.items():
    text = text.replace(k, v)

# Fix double fixes
text = text.replace('btn&iquest;Eliminar', 'btnEliminar')
text = text.replace('&iquest;&iquest;', '&iquest;')
text = text.replace('&iquest;Eliminar este seguimiento?&iquest;', '&iquest;Eliminar este seguimiento?')
text = text.replace('&iquest;Eliminar_Click', 'Eliminar_Click')

with open('c:\\sistemas\\CRM\\AspxMvc\\GestionTributaria\\ServicioClienteCRM.aspx', 'w', encoding='utf-8') as f:
    f.write(text)