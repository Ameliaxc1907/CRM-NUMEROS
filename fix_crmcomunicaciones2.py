import re

with open('c:\\sistemas\\CRM\\AspxMvc\\GestionTributaria\\CrmComunicaciones.cs', 'r', encoding='utf-8') as f:
    text = f.read()

# Pattern to find RegistrarInteraccion calls that don't have esServicioCliente already appended
# We find: RegistrarInteraccion( ... )
# We know the arguments. The best way is to split by lines and replace correctly.
lines = text.split('\n')
for i in range(len(lines)):
    if 'RegistrarInteraccion(' in lines[i] and 'private void RegistrarInteraccion(' not in lines[i] and 'RegistrarInteraccionPublica' not in lines[i] and 'esServicioCliente' not in lines[i]:
        # Count the commas to see how many args it has.
        # idOportunidad, idUsuario, tipo, destinatario, asunto, mensaje, estado, adjuntos
        if ', "ENVIADO", adjuntoUrl);' in lines[i]:
            lines[i] = lines[i].replace(', adjuntoUrl);', ', adjuntoUrl, esServicioCliente);')
        elif ', "ERROR");' in lines[i]:
            lines[i] = lines[i].replace(', "ERROR");', ', "ERROR", null, esServicioCliente);')
        elif ', urlsStr);' in lines[i]:
            lines[i] = lines[i].replace(', urlsStr);', ', urlsStr, esServicioCliente);')
        elif ', "ENVIADO");' in lines[i]:
            lines[i] = lines[i].replace(', "ENVIADO");', ', "ENVIADO", null, esServicioCliente);')

text = '\n'.join(lines)

with open('c:\\sistemas\\CRM\\AspxMvc\\GestionTributaria\\CrmComunicaciones.cs', 'w', encoding='utf-8') as f:
    f.write(text)