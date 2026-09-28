import re

with open('c:\\sistemas\\CRM\\AspxMvc\\GestionTributaria\\ServicioClienteCRM.aspx', 'r', encoding='utf-8') as f:
    html = f.read()

# Replace Oportunidades references
html = html.replace('Oportunidades', 'ServicioClienteCRM')
html = html.replace('Oportunidades.aspx', 'ServicioClienteCRM.aspx')
html = html.replace('OportunidadesHead', 'ServicioClienteCRMHead')
html = html.replace('OportunidadesBody', 'ServicioClienteCRMBody')
html = html.replace('Comercial  CRM', 'Atenci&oacute;n al Cliente &rsaquo; Seguimiento')
html = html.replace('Gestione el avance comercial desde la cita hasta el cierre.', 'Gestione el seguimiento y atenci&oacute;n de los requerimientos de clientes.')

# Texts
html = html.replace('Nueva oportunidad', 'Nuevo caso / seguimiento')
html = html.replace('&iquest;Eliminar esta oportunidad', '&iquest;Eliminar este caso')
html = html.replace('Origen de oportunidades', 'Origen de seguimientos')
html = html.replace('Forecast por etapa', 'Casos por etapa')

with open('c:\\sistemas\\CRM\\AspxMvc\\GestionTributaria\\ServicioClienteCRM.aspx', 'w', encoding='utf-8') as f:
    f.write(html)