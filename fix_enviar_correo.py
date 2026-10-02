# ServicioClienteCRM
with open('c:\\sistemas\\CRM\\AspxMvc\\GestionTributaria\\ServicioClienteCRM.aspx.cs', 'r', encoding='utf-8') as f:
    text = f.read()

old_call = r'exito = crm.EnviarCorreo(UsuarioActual, SeguimientoActual, txtCrmDestinatario.Text, txtCrmAsunto.Text, txtCrmMensaje.Text, fileBytes, fileName, true);'
new_call = r'exito = crm.EnviarCorreo(UsuarioActual, SeguimientoActual, txtCrmDestinatario.Text, txtCrmAsunto.Text, txtCrmMensaje.Text, fileBytes, fileName, true, true, txtCrmCC.Text);'
text = text.replace('exito = crm.EnviarCorreo(UsuarioActual, SeguimientoActual, txtCrmDestinatario.Text, txtCrmAsunto.Text, txtCrmMensaje.Text, fileBytes, fileName, true);', new_call)

with open('c:\\sistemas\\CRM\\AspxMvc\\GestionTributaria\\ServicioClienteCRM.aspx.cs', 'w', encoding='utf-8') as f:
    f.write(text)


# Oportunidades
with open('c:\\sistemas\\CRM\\AspxMvc\\GestionTributaria\\Oportunidades.aspx.cs', 'r', encoding='utf-8') as f:
    text = f.read()

old_call = r'exito = crm.EnviarCorreo(UsuarioActual, OportunidadActual, txtCrmDestinatario.Text, txtCrmAsunto.Text, txtCrmMensaje.Text, fileBytes, fileName);'
new_call = r'exito = crm.EnviarCorreo(UsuarioActual, OportunidadActual, txtCrmDestinatario.Text, txtCrmAsunto.Text, txtCrmMensaje.Text, fileBytes, fileName, false, true, txtCrmCC.Text);'
text = text.replace('exito = crm.EnviarCorreo(UsuarioActual, OportunidadActual, txtCrmDestinatario.Text, txtCrmAsunto.Text, txtCrmMensaje.Text, fileBytes, fileName);', new_call)

with open('c:\\sistemas\\CRM\\AspxMvc\\GestionTributaria\\Oportunidades.aspx.cs', 'w', encoding='utf-8') as f:
    f.write(text)