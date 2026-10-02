with open('c:\\sistemas\\CRM\\AspxMvc\\GestionTributaria\\ServicioClienteCRM.aspx', 'r', encoding='utf-8-sig') as f:
    text = f.read()

import re

# Add OnClientTextChange and OnClientSelectedIndexChanged to ddlClienteCorreos
text = re.sub(r'<telerik:RadComboBox ID="ddlClienteCorreos" runat="server" AllowCustomText="true" MarkFirstMatch="true" Width="100%" />',
              r'<telerik:RadComboBox ID="ddlClienteCorreos" runat="server" AllowCustomText="true" MarkFirstMatch="true" Width="100%" OnClientTextChange="onCorreoChanged" OnClientSelectedIndexChanged="onCorreoChanged" />', text)

# Add onCorreoChanged JS function
js_to_add = r'''          function onCorreoChanged(sender, args) {
              var dest = document.querySelector('[id$=txtCrmDestinatario]');
              if (dest) dest.value = sender.get_text();
          }
          
          function openHubTab(tabName, elmnt) {'''

text = text.replace('          function openHubTab(tabName, elmnt) {', js_to_add)

with open('c:\\sistemas\\CRM\\AspxMvc\\GestionTributaria\\ServicioClienteCRM.aspx', 'w', encoding='utf-8-sig') as f:
    f.write(text)