with open('c:\\sistemas\\CRM\\AspxMvc\\GestionTributaria\\ServicioClienteCRM.aspx.designer.cs', 'r', encoding='utf-8') as f:
    text = f.read()

import re
text = re.sub(r'protected global::System\.Web\.UI\.WebControls\.TextBox txtCrmCC;',
              r'protected global::Telerik.Web.UI.RadComboBox ddlCrmCC;', text)

with open('c:\\sistemas\\CRM\\AspxMvc\\GestionTributaria\\ServicioClienteCRM.aspx.designer.cs', 'w', encoding='utf-8') as f:
    f.write(text)