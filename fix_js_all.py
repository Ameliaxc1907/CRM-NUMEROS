with open('c:\\sistemas\\CRM\\AspxMvc\\GestionTributaria\\ServicioClienteCRM.aspx', 'r', encoding='utf-8-sig') as f:
    text = f.read()

import re

old_script = '''      <script>
          function openHubTab(tabName, elmnt) {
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
          }
          
          function sendWhatsApp() {'''

new_script = '''      <script>
          function onCorreoChanged(sender, args) {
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
                      if (currentTimelineTab && type.indexOf(currentTimelineTab) !== -1) {
                          items[i].style.display = 'block';
                      } else {
                          items[i].style.display = 'none';
                      }
                  }
              }
          }

          function openHubTab(tabName, elmnt) {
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
              
              if (tabName === 'tabWhatsapp') currentTimelineTab = 'WHATSAPP';
              else if (tabName === 'tabCorreo') currentTimelineTab = 'EMAIL';
              else if (tabName === 'tabNota') currentTimelineTab = 'NOTA';
              else if (tabName === 'tabLlamada') currentTimelineTab = 'LLAMADA';
              else if (tabName === 'tabActividad') currentTimelineTab = 'ACTIVIDAD';
              filterTimeline();
          }
          
          function sendWhatsApp() {'''

text = text.replace(old_script, new_script)

with open('c:\\sistemas\\CRM\\AspxMvc\\GestionTributaria\\ServicioClienteCRM.aspx', 'w', encoding='utf-8-sig') as f:
    f.write(text)