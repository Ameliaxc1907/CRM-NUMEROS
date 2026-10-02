with open('c:\\sistemas\\CRM\\AspxMvc\\GestionTributaria\\ServicioClienteCRM.aspx.cs', 'r', encoding='utf-8') as f:
    text = f.read()

import re

# Update SQL in CargarTimelineCrm
old_sql_tl = '''DataTable dt = Consultar("SELECT TipoInteraccion, FechaRegistro, Destinatario, Mensaje, EstadoEnvio, u.usu_nombre, ArchivosAdjuntos FROM ServicioClienteInteracciones i LEFT JOIN Usuario u ON i.IdUsuario=u.usu_secuencial WHERE IdSeguimiento=@id ORDER BY FechaRegistro DESC", new SqlParameter("@id", oportunidadId));'''
new_sql_tl = '''DataTable dt = Consultar("SELECT TipoInteraccion, FechaRegistro, Destinatario, Mensaje, EstadoEnvio, u.usu_nombre, ArchivosAdjuntos, EstadoGeneral FROM ServicioClienteInteracciones i LEFT JOIN Usuario u ON i.IdUsuario=u.usu_secuencial WHERE IdSeguimiento=@id ORDER BY FechaRegistro DESC", new SqlParameter("@id", oportunidadId));'''
text = text.replace(old_sql_tl, new_sql_tl)

# Update HTML generation
old_li_inner = '''sb.Append($"<div style='display:flex; justify-content:space-between; margin-bottom:4px;'><strong style='color:{color}; font-size:12px;'>{tipo} - {Convert.ToString(row["usu_nombre"])}</strong><span style='font-size:11px; color:#94a3b8;'>{fecha}</span></div>");'''
new_li_inner = '''string estadoGen = Convert.ToString(row["EstadoGeneral"]);
                string bgBadge = estadoGen == "RESUELTO" ? "#dcfce7" : "#e0f2fe";
                string colBadge = estadoGen == "RESUELTO" ? "#166534" : "#0369a1";
                string badgeHtml = string.IsNullOrEmpty(estadoGen) ? "" : $"<span style='background:{bgBadge}; color:{colBadge}; padding: 2px 6px; border-radius: 4px; font-size: 10px; margin-left: 5px; vertical-align: middle;'>{NombreEtapaActual(estadoGen)}</span>";
                sb.Append($"<div style='display:flex; justify-content:space-between; margin-bottom:4px;'><strong style='color:{color}; font-size:12px; display:flex; align-items:center;'>{tipo} - {Convert.ToString(row["usu_nombre"])} {badgeHtml}</strong><span style='font-size:11px; color:#94a3b8;'>{fecha}</span></div>");'''
text = text.replace(old_li_inner, new_li_inner)

with open('c:\\sistemas\\CRM\\AspxMvc\\GestionTributaria\\ServicioClienteCRM.aspx.cs', 'w', encoding='utf-8') as f:
    f.write(text)