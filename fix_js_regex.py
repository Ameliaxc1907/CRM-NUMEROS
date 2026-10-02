with open('c:\\sistemas\\CRM\\AspxMvc\\GestionTributaria\\ServicioClienteCRM.aspx', 'r', encoding='utf-8-sig') as f:
    text = f.read()

import re

new_script = '''    <script>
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
        
        function sendWhatsApp() {
            var phone = document.querySelector('[id$=txtClientePotencialTelefono]');
            var msg = document.querySelector('[id$=txtCrmMensajeWA]');
            
            if(phone && phone.value && msg && msg.value) {
                var num = phone.value.replace(/[^0-9]/g, '');
                if(num.startsWith('0') && num.length === 10) num = '593' + num.substring(1);
                var url = 'https://api.whatsapp.com/send?phone=' + num + '&text=' + encodeURIComponent(msg.value);
                window.open(url, '_blank');
            } else {
                alert('Ingrese el tel&eacute;fono del cliente (columna izquierda) y el mensaje a enviar.');
            }
        }
    </script>'''

text = re.sub(r'<script>.*?</script>', new_script, text, flags=re.DOTALL)

with open('c:\\sistemas\\CRM\\AspxMvc\\GestionTributaria\\ServicioClienteCRM.aspx', 'w', encoding='utf-8-sig') as f:
    f.write(text)