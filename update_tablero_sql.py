with open('c:\\sistemas\\CRM\\AspxMvc\\GestionTributaria\\ServicioClienteCRM.aspx.cs', 'r', encoding='utf-8') as f:
    text = f.read()

import re

old_sql = '''ISNULL(NULLIF(c.celular, ''), ISNULL((SELECT TOP 1 descripcion FROM GTTELEFONOSPARAM WHERE idCliente = c.codCliente AND estado = 'true' AND tipo = 'movil' ORDER BY sec DESC), (SELECT TOP 1 descripcion FROM GTTELEFONOSPARAM WHERE idCliente = c.codCliente AND estado = 'true' ORDER BY sec DESC))) AS Telefono,s.descripcion AS Servicio,u.usu_nombre
                  FROM ServicioClienteSeguimiento o'''

new_sql = '''ISNULL(NULLIF(c.celular, ''), ISNULL((SELECT TOP 1 descripcion FROM GTTELEFONOSPARAM WHERE idCliente = c.codCliente AND estado = 'true' AND tipo = 'movil' ORDER BY sec DESC), (SELECT TOP 1 descripcion FROM GTTELEFONOSPARAM WHERE idCliente = c.codCliente AND estado = 'true' ORDER BY sec DESC))) AS Telefono,s.descripcion AS Servicio,u.usu_nombre,
                      (SELECT TOP 1 TipoInteraccion + ' [' + ISNULL(EstadoEnvio, '') + ']' FROM ServicioClienteInteracciones WHERE IdSeguimiento = o.Id ORDER BY FechaRegistro DESC) AS UltimoTimeline
                  FROM ServicioClienteSeguimiento o'''

text = text.replace(old_sql, new_sql)

with open('c:\\sistemas\\CRM\\AspxMvc\\GestionTributaria\\ServicioClienteCRM.aspx.cs', 'w', encoding='utf-8') as f:
    f.write(text)