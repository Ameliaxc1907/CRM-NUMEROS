with open('c:\\sistemas\\CRM\\AspxMvc\\GestionTributaria\\ServicioClienteCRM.aspx.cs', 'r', encoding='utf-8') as f:
    text = f.read()

import re

# Fix query
text = re.sub(r'UPDATE ServicioClienteSeguimiento SET Etapa = @etapa WHERE SeguimientoId = @id',
              r'UPDATE ServicioClienteSeguimiento SET Etapa = @etapa WHERE Id = @id', text)

with open('c:\\sistemas\\CRM\\AspxMvc\\GestionTributaria\\ServicioClienteCRM.aspx.cs', 'w', encoding='utf-8') as f:
    f.write(text)