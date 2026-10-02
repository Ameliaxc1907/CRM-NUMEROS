with open('c:\\sistemas\\CRM\\AspxMvc\\GestionTributaria\\ServicioClienteCRM.aspx', 'r', encoding='utf-8-sig') as f:
    text = f.read()

import re

# Replace txtCrmCC with RadComboBox
text = text.replace('<asp:TextBox ID="txtCrmCC" runat="server" CssClass="op-input" placeholder="ejemplo@correo.com" />',
                    '<telerik:RadComboBox ID="ddlCrmCC" runat="server" AllowCustomText="true" MarkFirstMatch="true" Width="100%" EmptyMessage="Seleccione o escriba..." />')

# Modify openHubTab
old_js = '''          function openHubTab(tabName, elmnt) {
              var i, tabcontent, tablinks;
              tabcontent = document.getElementsByClassName('hub-content');
              for (i = 0; i < tabcontent.length; i++) {
                  tabcontent[i].style.display = 'none';
              }
              tablinks = document.getElementsByClassName('hub-tab');
              for (i = 0; i < tablinks.length; i++) {
                  tablinks[i].className = tablinks[i].className.replace(' active', '');
              }
              document.getElementById(tabName).style.display = 'block';
              elmnt.className += ' active';
          }'''
          
new_js = '''          function openHubTab(tabName, elmnt) {
              var i, tabcontent, tablinks;
              tabcontent = document.getElementsByClassName('hub-content');
              for (i = 0; i < tabcontent.length; i++) {
                  tabcontent[i].style.display = 'none';
              }
              tablinks = document.getElementsByClassName('hub-tab');
              for (i = 0; i < tablinks.length; i++) {
                  tablinks[i].className = tablinks[i].className.replace(' active', '');
              }
              document.getElementById(tabName).style.display = 'block';
              elmnt.className += ' active';
              
              if (tabName === 'tabCorreo') {
                  var dest = document.querySelector('[id$=txtCrmDestinatario]');
                  var comboInput = document.querySelector('[id$=ddlClienteCorreos_Input]');
                  if (comboInput && dest && dest.value === '') {
                      dest.value = comboInput.value;
                  }
              }
          }'''

text = text.replace(old_js, new_js)

with open('c:\\sistemas\\CRM\\AspxMvc\\GestionTributaria\\ServicioClienteCRM.aspx', 'w', encoding='utf-8-sig') as f:
    f.write(text)