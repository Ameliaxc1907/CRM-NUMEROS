with open('c:\\sistemas\\CRM\\AspxMvc\\GestionTributaria\\Oportunidades.aspx.designer.cs', 'r', encoding='utf-8') as f:
    text = f.read()

text = text.replace('global::System.Web.UI.WebControls.TextBox txtClientePotencialTelefono;', 'global::System.Web.UI.WebControls.DropDownList ddlClienteTelefonos;')
text = text.replace('global::System.Web.UI.WebControls.TextBox txtClientePotencialCorreo;', 'global::System.Web.UI.WebControls.DropDownList ddlClienteCorreos;')

import re
if 'txtCrmCC' not in text:
    text = re.sub(r'(protected global::System.Web.UI.WebControls.TextBox txtCrmDestinatario;)', r'\1\n        protected global::System.Web.UI.WebControls.TextBox txtCrmCC;', text)
if 'pnlInteracciones' not in text:
    text = re.sub(r'(public partial class Oportunidades\s*\{)', r'\1\n        protected global::System.Web.UI.WebControls.Panel pnlInteracciones;\n        protected global::System.Web.UI.WebControls.DropDownList ddlEstadoTimeline;', text)

with open('c:\\sistemas\\CRM\\AspxMvc\\GestionTributaria\\Oportunidades.aspx.designer.cs', 'w', encoding='utf-8') as f:
    f.write(text)