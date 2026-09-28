with open('c:\\sistemas\\CRM\\AspxMvc\\GestionTributaria\\ServicioClienteCRM.aspx.cs', 'r', encoding='utf-8') as f:
    text = f.read()

# CargarOportunidad
search1 = 'c.correo AS CorreoCliente, c.celular AS TelefonoCliente,'
replace1 = "ISNULL(NULLIF(c.correo, ''), (SELECT TOP 1 descripcion FROM GTEMAILPARAM WHERE idCliente = c.codCliente AND estado = 'true' ORDER BY sec DESC)) AS CorreoCliente, ISNULL(NULLIF(c.celular, ''), ISNULL((SELECT TOP 1 descripcion FROM GTTELEFONOSPARAM WHERE idCliente = c.codCliente AND estado = 'true' AND tipo = 'movil' ORDER BY sec DESC), (SELECT TOP 1 descripcion FROM GTTELEFONOSPARAM WHERE idCliente = c.codCliente AND estado = 'true' ORDER BY sec DESC))) AS TelefonoCliente,"
text = text.replace(search1, replace1)

# CargarTablero
search2 = "c.nombreRazonSocial AS NombreCliente,ISNULL(c.correo,'') AS Correo,ISNULL(c.celular, \nISNULL(c.telefonoConvencional,'')) AS Telefono,"
# wait, the string might have newlines or different spaces. Let's use regex.
import re
pattern2 = r"c\.nombreRazonSocial AS NombreCliente,\s*ISNULL\(c\.correo,''?\) AS Correo,\s*ISNULL\(c\.celular,\s*ISNULL\(c\.telefonoConvencional,''?\)\) AS Telefono,"
replace2 = "c.nombreRazonSocial AS NombreCliente, ISNULL(NULLIF(c.correo, ''), (SELECT TOP 1 descripcion FROM GTEMAILPARAM WHERE idCliente = c.codCliente AND estado = 'true' ORDER BY sec DESC)) AS Correo, ISNULL(NULLIF(c.celular, ''), ISNULL((SELECT TOP 1 descripcion FROM GTTELEFONOSPARAM WHERE idCliente = c.codCliente AND estado = 'true' AND tipo = 'movil' ORDER BY sec DESC), (SELECT TOP 1 descripcion FROM GTTELEFONOSPARAM WHERE idCliente = c.codCliente AND estado = 'true' ORDER BY sec DESC))) AS Telefono,"
text = re.sub(pattern2, replace2, text)

with open('c:\\sistemas\\CRM\\AspxMvc\\GestionTributaria\\ServicioClienteCRM.aspx.cs', 'w', encoding='utf-8') as f:
    f.write(text)