with open('c:\\sistemas\\CRM\\AspxMvc\\GestionTributaria\\ServicioClienteCRM.aspx.cs', 'r', encoding='utf-8') as f:
    text = f.read()

import re

old_head = '''<div class='op-new-leads-head'><h3>Nuevas oportunidades recibidas</h3><span>Registros recientes</span></div><div class='op-new-table-wrap'><table class='op-new-table'><thead><tr><th>Fecha / hora</th><th>Prospecto</th><th>Origen</th><th>Servicio</th><th>Tel&#233;fono</th><th>Correo</th><th>Estado</th><th>Responsable</th><th>Acci&#243;n</th></tr></thead><tbody>'''
new_head = '''<div class='op-new-leads-head'><h3>Nuevas oportunidades recibidas</h3><span>Registros recientes</span></div><div class='op-new-table-wrap'><table class='op-new-table'><thead><tr><th>Fecha / hora</th><th>Prospecto</th><th>Origen</th><th>Servicio</th><th>Tel&#233;fono</th><th>Correo</th><th>Estado</th><th>&#218;ltima interacci&#243;n</th><th>Responsable</th><th>Acci&#243;n</th></tr></thead><tbody>'''

old_row = '''.Append(Encode(NombreEtapaActual(Convert.ToString(fila["Etapa"])))).Append("</span></td><td>")
                    .Append(Encode(Convert.ToString(fila["usu_nombre"]))).Append("</td><td><a class='op-new-view' href='ServicioClienteCRM.aspx?vista=crear&amp;id=").Append(fila["Id"]).Append("'>Ver</a></td></tr>");'''
new_row = '''.Append(Encode(NombreEtapaActual(Convert.ToString(fila["Etapa"])))).Append("</span></td><td>")
                    .Append(Encode(Convert.ToString(fila["UltimoTimeline"]))).Append("</td><td>")
                    .Append(Encode(Convert.ToString(fila["usu_nombre"]))).Append("</td><td><a class='op-new-view' href='ServicioClienteCRM.aspx?vista=crear&amp;id=").Append(fila["Id"]).Append("'>Ver</a></td></tr>");'''

text = text.replace(old_head, new_head)
text = text.replace(old_row, new_row)

old_empty = '''html.Append("<tr><td colspan='9' class='op-empty'>No hay oportunidades para mostrar.</td></tr>");'''
new_empty = '''html.Append("<tr><td colspan='10' class='op-empty'>No hay oportunidades para mostrar.</td></tr>");'''
text = text.replace(old_empty, new_empty)

with open('c:\\sistemas\\CRM\\AspxMvc\\GestionTributaria\\ServicioClienteCRM.aspx.cs', 'w', encoding='utf-8') as f:
    f.write(text)