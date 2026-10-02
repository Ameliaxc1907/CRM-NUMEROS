with open('c:\\sistemas\\CRM\\AspxMvc\\GestionTributaria\\ServicioClienteCRM.aspx', 'r', encoding='utf-8-sig') as f:
    text = f.read()

import re

# Add Filter="Contains" to ddlCrmCC
text = re.sub(r'<telerik:RadComboBox ID="ddlCrmCC" runat="server" AllowCustomText="true" MarkFirstMatch="true" Width="100%" EmptyMessage="Seleccione o escriba..." />',
              r'<telerik:RadComboBox ID="ddlCrmCC" runat="server" AllowCustomText="true" MarkFirstMatch="true" Filter="Contains" Width="100%" EmptyMessage="Seleccione o escriba..." />', text)

with open('c:\\sistemas\\CRM\\AspxMvc\\GestionTributaria\\ServicioClienteCRM.aspx', 'w', encoding='utf-8-sig') as f:
    f.write(text)