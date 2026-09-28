import re

with open('c:/sistemas/CRM/AspxMvc/GestionTributaria/ServicioClienteCRM.aspx.cs', 'r', encoding='utf-8') as f:
    code = f.read()

code = code.replace(
    'exito = await crm.EnviarWhatsApp(UsuarioActual, SeguimientoActual, txtCrmDestinatario.Text, txtCrmMensaje.Text, fileBytes, fileName);',
    'exito = await crm.EnviarWhatsApp(UsuarioActual, SeguimientoActual, txtCrmDestinatario.Text, txtCrmMensaje.Text, fileBytes, fileName, true);'
)
code = code.replace(
    'exito = crm.EnviarCorreo(UsuarioActual, SeguimientoActual, txtCrmDestinatario.Text, txtCrmAsunto.Text, txtCrmMensaje.Text, fileBytes, fileName);',
    'exito = crm.EnviarCorreo(UsuarioActual, SeguimientoActual, txtCrmDestinatario.Text, txtCrmAsunto.Text, txtCrmMensaje.Text, fileBytes, fileName, true);'
)

with open('c:/sistemas/CRM/AspxMvc/GestionTributaria/ServicioClienteCRM.aspx.cs', 'w', encoding='utf-8') as f:
    f.write(code)
