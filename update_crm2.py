import re

with open('c:/sistemas/CRM/AspxMvc/GestionTributaria/CrmComunicaciones.cs', 'r', encoding='utf-8') as f:
    code = f.read()

# Update RegistrarInteraccionPublica
code = code.replace(
    'public void RegistrarInteraccionPublica(int idOportunidad, int idUsuario, string tipo, string destinatario, string asunto, string mensaje, string estado, string archivosAdjuntos = null)',
    'public void RegistrarInteraccionPublica(int idOportunidad, int idUsuario, string tipo, string destinatario, string asunto, string mensaje, string estado, string archivosAdjuntos = null, bool esServicioCliente = false)'
)
code = code.replace(
    'RegistrarInteraccion(idOportunidad, idUsuario, tipo, destinatario, asunto, mensaje, estado, archivosAdjuntos);',
    'RegistrarInteraccion(idOportunidad, idUsuario, tipo, destinatario, asunto, mensaje, estado, archivosAdjuntos, esServicioCliente);'
)

# Update RegistrarInteraccion
code = code.replace(
    'private void RegistrarInteraccion(int idOportunidad, int idUsuario, string tipo, string destinatario, string asunto, string mensaje, string estado, string archivosAdjuntos = null)',
    'private void RegistrarInteraccion(int idOportunidad, int idUsuario, string tipo, string destinatario, string asunto, string mensaje, string estado, string archivosAdjuntos = null, bool esServicioCliente = false)'
)

# Fix calls inside EnviarCorreo and EnviarWhatsApp
# We need to find RegistrarInteraccion(...) inside EnviarCorreo and pass esServicioCliente.
# Fortunately, we can just replace RegistrarInteraccion(idOportunidad, idUsuario, "CORREO", destinatario, asunto, mensaje, "ENVIADO", nombreAdjunto);
code = code.replace(
    'RegistrarInteraccion(idOportunidad, idUsuario, "CORREO", destinatario, asunto, mensaje, "ENVIADO", nombreAdjunto);',
    'RegistrarInteraccion(idOportunidad, idUsuario, "CORREO", destinatario, asunto, mensaje, "ENVIADO", nombreAdjunto, esServicioCliente);'
)
code = code.replace(
    'RegistrarInteraccion(idOportunidad, idUsuario, "CORREO", destinatario, asunto, mensaje, "ERROR", nombreAdjunto);',
    'RegistrarInteraccion(idOportunidad, idUsuario, "CORREO", destinatario, asunto, mensaje, "ERROR", nombreAdjunto, esServicioCliente);'
)

# For WHATSAPP
code = code.replace(
    'RegistrarInteraccion(idOportunidad, idUsuario, "WHATSAPP", destinatario, "", mensaje, "ENVIADO", nombreAdjunto);',
    'RegistrarInteraccion(idOportunidad, idUsuario, "WHATSAPP", destinatario, "", mensaje, "ENVIADO", nombreAdjunto, esServicioCliente);'
)
code = code.replace(
    'RegistrarInteraccion(idOportunidad, idUsuario, "WHATSAPP", destinatario, "", mensaje, "ERROR", nombreAdjunto);',
    'RegistrarInteraccion(idOportunidad, idUsuario, "WHATSAPP", destinatario, "", mensaje, "ERROR", nombreAdjunto, esServicioCliente);'
)

with open('c:/sistemas/CRM/AspxMvc/GestionTributaria/CrmComunicaciones.cs', 'w', encoding='utf-8') as f:
    f.write(code)
