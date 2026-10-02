with open('c:\\sistemas\\CRM\\AspxMvc\\GestionTributaria\\ServicioClienteCRM.aspx.cs', 'r', encoding='utf-8') as f:
    text = f.read()

old_call = r'exito = crm.EnviarCorreo(UsuarioActual, SeguimientoActual, ddlClienteCorreos.SelectedValue, txtCrmAsunto.Text, txtCrmMensaje.Text, fileBytes, fileName, true);'
new_call = r'exito = crm.EnviarCorreo(UsuarioActual, SeguimientoActual, ddlClienteCorreos.SelectedValue, txtCrmAsunto.Text, txtCrmMensaje.Text, fileBytes, fileName, true, true, txtCrmCC.Text);'

text = text.replace(old_call, new_call)

with open('c:\\sistemas\\CRM\\AspxMvc\\GestionTributaria\\ServicioClienteCRM.aspx.cs', 'w', encoding='utf-8') as f:
    f.write(text)