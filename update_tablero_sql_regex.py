with open('c:\\sistemas\\CRM\\AspxMvc\\GestionTributaria\\ServicioClienteCRM.aspx.cs', 'r', encoding='utf-8') as f:
    text = f.read()

import re

# Match AS Telefono,s.descripcion AS Servicio,u.usu_nombre \s* FROM ServicioClienteSeguimiento o
text = re.sub(r'AS Telefono,s\.descripcion AS Servicio,u\.usu_nombre\s*FROM ServicioClienteSeguimiento o', 
              r'''AS Telefono,s.descripcion AS Servicio,u.usu_nombre,
                    (SELECT TOP 1 TipoInteraccion + ' [' + ISNULL(EstadoEnvio, '') + ']' FROM ServicioClienteInteracciones WHERE IdSeguimiento = o.Id ORDER BY FechaRegistro DESC) AS UltimoTimeline
                FROM ServicioClienteSeguimiento o''', text)

with open('c:\\sistemas\\CRM\\AspxMvc\\GestionTributaria\\ServicioClienteCRM.aspx.cs', 'w', encoding='utf-8') as f:
    f.write(text)