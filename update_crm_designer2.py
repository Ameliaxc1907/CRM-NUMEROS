with open('c:\\sistemas\\CRM\\AspxMvc\\GestionTributaria\\ServicioClienteCRM.aspx.designer.cs', 'r', encoding='utf-8') as f:
    text = f.read()

text = text.replace('global::System.Web.UI.WebControls.TextBox txtClientePotencialTelefono;', 'global::System.Web.UI.WebControls.DropDownList ddlClienteTelefonos;')
text = text.replace('global::System.Web.UI.WebControls.TextBox txtClientePotencialCorreo;', 'global::System.Web.UI.WebControls.DropDownList ddlClienteCorreos;')

if 'txtCrmCC' not in text:
    import re
    text = re.sub(r'(protected global::System.Web.UI.WebControls.TextBox txtCrmDestinatario;)', r'\1\n        protected global::System.Web.UI.WebControls.TextBox txtCrmCC;', text)

with open('c:\\sistemas\\CRM\\AspxMvc\\GestionTributaria\\ServicioClienteCRM.aspx.designer.cs', 'w', encoding='utf-8') as f:
    f.write(text)