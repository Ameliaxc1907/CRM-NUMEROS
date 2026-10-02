with open('c:\\sistemas\\CRM\\AspxMvc\\GestionTributaria\\ServicioClienteCRM.aspx', 'r', encoding='utf-8-sig') as f:
    text = f.read()

import re

# Replace the header to add the checkbox
old_header = '''                        <div class="crm-timeline-header">
                            <span class="crm-section-header" style="margin:0; padding:0;">L&iacute;nea de Tiempo</span>
                            <asp:LinkButton ID="btnSincronizarCorreos" runat="server" CssClass="op-btn op-btn-light" style="font-size:12px; padding:4px 10px;" OnClick="btnSincronizarCorreos_Click" CausesValidation="false">&#128260; Sincronizar Correos</asp:LinkButton>
                        </div>
                        <asp:Literal ID="litCrmTimeline" runat="server" />'''

new_header = '''                        <div class="crm-timeline-header">
                            <span class="crm-section-header" style="margin:0; padding:0;">L&iacute;nea de Tiempo</span>
                            <div style="display:flex; align-items:center; gap: 15px;">
                                <label style="font-size:12px; cursor:pointer; color:#475569;"><input type="checkbox" id="chkTimelineShowAll" checked="checked" onchange="filterTimeline()" style="vertical-align:middle; margin:0;" /> Mostrar todo</label>
                                <asp:LinkButton ID="btnSincronizarCorreos" runat="server" CssClass="op-btn op-btn-light" style="font-size:12px; padding:4px 10px;" OnClick="btnSincronizarCorreos_Click" CausesValidation="false">&#128260; Sincronizar Correos</asp:LinkButton>
                            </div>
                        </div>
                        <div id="timelineContainer">
                            <asp:Literal ID="litCrmTimeline" runat="server" />
                        </div>'''

text = text.replace(old_header, new_header)

# Update Javascript
old_js = '''          function onCorreoChanged(sender, args) {
              var dest = document.querySelector('[id$=txtCrmDestinatario]');
              if (dest) dest.value = sender.get_text();
          }
          
          function openHubTab(tabName, elmnt) {'''

new_js = '''          function onCorreoChanged(sender, args) {
              var dest = document.querySelector('[id$=txtCrmDestinatario]');
              if (dest) dest.value = sender.get_text();
          }
          
          var currentTimelineTab = 'WHATSAPP';
          function filterTimeline() {
              var showAll = document.getElementById('chkTimelineShowAll');
              if (!showAll) return;
              
              var items = document.querySelectorAll('#timelineContainer li');
              for (var i = 0; i < items.length; i++) {
                  if (showAll.checked) {
                      items[i].style.display = 'block';
                  } else {
                      var type = items[i].getAttribute('data-type') || '';
                      if (type.indexOf(currentTimelineTab) !== -1) {
                          items[i].style.display = 'block';
                      } else {
                          items[i].style.display = 'none';
                      }
                  }
              }
          }
          
          function openHubTab(tabName, elmnt) {
              if (tabName === 'tabWhatsapp') currentTimelineTab = 'WHATSAPP';
              else if (tabName === 'tabCorreo') currentTimelineTab = 'EMAIL';
              else if (tabName === 'tabNota') currentTimelineTab = 'NOTA';
              else if (tabName === 'tabLlamada') currentTimelineTab = 'LLAMADA';
              else if (tabName === 'tabActividad') currentTimelineTab = 'ACTIVIDAD';
              filterTimeline();
'''

text = text.replace(old_js, new_js)

with open('c:\\sistemas\\CRM\\AspxMvc\\GestionTributaria\\ServicioClienteCRM.aspx', 'w', encoding='utf-8-sig') as f:
    f.write(text)