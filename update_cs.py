import re

with open('c:/sistemas/CRM/AspxMvc/GestionTributaria/ServicioClienteCRM.aspx.cs', 'r', encoding='utf-8') as f:
    code = f.read()

code = re.sub(r'ISNULL\(p\.Correo,\'\'\)', "ISNULL(c.email,'')", code)
code = re.sub(r'ISNULL\(p\.Telefono,\'\'\)', "ISNULL(c.telefonoMovil, ISNULL(c.telefonoCasa,''))", code)
code = re.sub(r'ClientePotencialActual', 'ClienteActual', code)

with open('c:/sistemas/CRM/AspxMvc/GestionTributaria/ServicioClienteCRM.aspx.cs', 'w', encoding='utf-8') as f:
    f.write(code)
