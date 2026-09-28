import re

with open('c:\\sistemas\\CRM\\AspxMvc\\GestionTributaria\\ServicioClienteCRM.aspx.cs', 'r', encoding='utf-8') as f:
    text = f.read()

# For calls that don't have adjuntosSaved, the 8th parameter was passed as 'true' which is wrong.
text = text.replace('txtCrmNota.Text, "COMPLETADO", true);', 'txtCrmNota.Text, "COMPLETADO", esServicioCliente: true);')
text = text.replace('msj, "PENDIENTE", true);', 'msj, "PENDIENTE", esServicioCliente: true);')
text = text.replace('msj, "COMPLETADO", true);', 'msj, "COMPLETADO", esServicioCliente: true);')

# For calls that DO have adjuntosSaved, they now have 9 parameters, but the 9th needs to be named or just left as positional since all are provided?
# public void RegistrarInteraccionPublica(int idOportunidad, int idUsuario, string tipo, string destinatario, string asunto, string mensaje, string estado, string archivosAdjuntos = null, bool esServicioCliente = false)
# Wait, if all are provided, positional is fine! But wait... 
# Let's just name it to be completely safe:
text = text.replace('adjuntosSaved, true);', 'adjuntosSaved, esServicioCliente: true);')

with open('c:\\sistemas\\CRM\\AspxMvc\\GestionTributaria\\ServicioClienteCRM.aspx.cs', 'w', encoding='utf-8') as f:
    f.write(text)