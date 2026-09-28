with open('c:\\sistemas\\CRM\\AspxMvc\\GestionTributaria\\ServicioClienteCRM.aspx.cs', 'r', encoding='utf-8') as f:
    code = f.read()

old_query = 'SELECT nombreRazonSocial, celular, correo FROM CLIENTES WHERE codCliente=@id'
new_query = "SELECT c.nombreRazonSocial, ISNULL(NULLIF(c.celular, ''), ISNULL((SELECT TOP 1 descripcion FROM GTTELEFONOSPARAM WHERE idCliente = c.codCliente AND estado = 'true' AND tipo = 'movil' ORDER BY sec DESC), (SELECT TOP 1 descripcion FROM GTTELEFONOSPARAM WHERE idCliente = c.codCliente AND estado = 'true' ORDER BY sec DESC))) AS celular, ISNULL(NULLIF(c.correo, ''), (SELECT TOP 1 descripcion FROM GTEMAILPARAM WHERE idCliente = c.codCliente AND estado = 'true' ORDER BY sec DESC)) AS correo FROM CLIENTES c WHERE c.codCliente=@id"

code = code.replace(old_query, new_query)

with open('c:\\sistemas\\CRM\\AspxMvc\\GestionTributaria\\ServicioClienteCRM.aspx.cs', 'w', encoding='utf-8') as f:
    f.write(code)