with open('c:\\sistemas\\CRM\\AspxMvc\\GestionTributaria\\ServicioClienteCRM.aspx.cs', 'r', encoding='utf-8') as f:
    text = f.read()

import re

# Fix GTTELEFONOSPARAM INSERT
text = re.sub(r'INSERT INTO GTTELEFONOSPARAM \(idCliente, descripcion, tipo, estado, idUsuarioMod\) VALUES \(@id, @desc, \'movil\', \'true\', @usu\)', 
              r'INSERT INTO GTTELEFONOSPARAM (idCliente, descripcion, tipo, estado) VALUES (@id, @desc, \'movil\', \'true\')', text)

# Fix GTEMAILPARAM INSERT
text = re.sub(r'INSERT INTO GTEMAILPARAM \(idCliente, descripcion, estado, idUsuarioMod\) VALUES \(@id, @desc, \'true\', @usu\)', 
              r'INSERT INTO GTEMAILPARAM (idCliente, descripcion, estado) VALUES (@id, @desc, \'true\')', text)

with open('c:\\sistemas\\CRM\\AspxMvc\\GestionTributaria\\ServicioClienteCRM.aspx.cs', 'w', encoding='utf-8') as f:
    f.write(text)