with open('c:\\sistemas\\CRM\\AspxMvc\\GestionTributaria\\ServicioClienteCRM.aspx.cs', 'r', encoding='utf-8') as f:
    text = f.read()

import re

# Insert CheckAndSaveNewContactos inside btnGuardar_Click
text = re.sub(r'GuardarActividadSiCorresponde\(conexion, transaccion, seguimientoId\);\s*transaccion\.Commit\(\);',
              r'GuardarActividadSiCorresponde(conexion, transaccion, seguimientoId);\n                    transaccion.Commit();\n                    CheckAndSaveNewContactos(clienteId);', text)

with open('c:\\sistemas\\CRM\\AspxMvc\\GestionTributaria\\ServicioClienteCRM.aspx.cs', 'w', encoding='utf-8') as f:
    f.write(text)