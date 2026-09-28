import re
with open('c:\\sistemas\\CRM\\AspxMvc\\GestionTributaria\\ServicioClienteCRM.aspx', 'r', encoding='utf-8', errors='ignore') as f:
    text = f.read()

# Emojis in tabs
text = re.sub(r'<li class="hub-tab active" onclick="openHubTab\(''tabWhatsapp'', this\)">.*?WhatsApp</li>', '<li class="hub-tab active" onclick="openHubTab(\'tabWhatsapp\', this)">&#128241; WhatsApp</li>', text)
text = re.sub(r'<li class="hub-tab" onclick="openHubTab\(''tabCorreo'', this\)">.*?Correo</li>', '<li class="hub-tab" onclick="openHubTab(\'tabCorreo\', this)">&#128231; Correo</li>', text)
text = re.sub(r'<li class="hub-tab" onclick="openHubTab\(''tabNota'', this\)">.*?Nota</li>', '<li class="hub-tab" onclick="openHubTab(\'tabNota\', this)">&#128221; Nota</li>', text)
text = re.sub(r'<li class="hub-tab" onclick="openHubTab\(''tabLlamada'', this\)">.*?Llamada</li>', '<li class="hub-tab" onclick="openHubTab(\'tabLlamada\', this)">&#128222; Llamada</li>', text)
text = re.sub(r'<li class="hub-tab" onclick="openHubTab\(''tabActividad'', this\)">.*?Actividad</li>', '<li class="hub-tab" onclick="openHubTab(\'tabActividad\', this)">&#128197; Actividad</li>', text)

text = re.sub(r'<asp:LinkButton ID="btnSincronizarCorreos".*?>.*?Sincronizar Correos</asp:LinkButton>', '<asp:LinkButton ID="btnSincronizarCorreos" runat="server" CssClass="op-btn op-btn-light" style="font-size:12px; padding:4px 10px;" OnClick="btnSincronizarCorreos_Click" CausesValidation="false">&#128260; Sincronizar Correos</asp:LinkButton>', text)

text = text.replace('INFORMACI"N', 'INFORMACI&Oacute;N')
text = text.replace('Lnea de Tiempo', 'L&iacute;nea de Tiempo')
text = text.replace('LǸnea de Tiempo', 'L&iacute;nea de Tiempo')
text = text.replace('LÃnea de Tiempo', 'L&iacute;nea de Tiempo')
text = text.replace('Informacin', 'Informaci&oacute;n')
text = text.replace('Reunin', 'Reuni&oacute;n')
text = text.replace('MǸtodo', 'M&eacute;todo')
text = text.replace('Cotizacin', 'Cotizaci&oacute;n')
text = text.replace('Comercial \ufffd CRM', 'Atenci&oacute;n al Cliente &rsaquo; Seguimiento')
text = text.replace('Comercial  CRM', 'Atenci&oacute;n al Cliente &rsaquo; Seguimiento')
text = text.replace('COMERCIAL  CRM', 'ATENCI&Oacute;N AL CLIENTE &rsaquo; SEGUIMIENTO')
text = text.replace('COMERCIAL Â· CRM', 'ATENCI&Oacute;N AL CLIENTE &rsaquo; SEGUIMIENTO')

with open('c:\\sistemas\\CRM\\AspxMvc\\GestionTributaria\\ServicioClienteCRM.aspx', 'w', encoding='utf-8') as f:
    f.write(text)