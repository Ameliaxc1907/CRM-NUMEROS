with open('c:\\sistemas\\CRM\\AspxMvc\\GestionTributaria\\ServicioClienteCRM.aspx.cs', 'r', encoding='utf-8') as f:
    text = f.read()

# Replace .SelectedValue with .Text for the RadComboBoxes
text = text.replace('ddlClienteTelefonos.SelectedValue', 'ddlClienteTelefonos.Text')
text = text.replace('ddlClienteCorreos.SelectedValue', 'ddlClienteCorreos.Text')

# We need to make sure we don't accidentally do this in places where it shouldn't be done, 
# but for these two combo boxes, .Text is exactly what we want (it gets the selected text or typed text).

with open('c:\\sistemas\\CRM\\AspxMvc\\GestionTributaria\\ServicioClienteCRM.aspx.cs', 'w', encoding='utf-8') as f:
    f.write(text)