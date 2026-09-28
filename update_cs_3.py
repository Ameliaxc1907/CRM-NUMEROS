import re

with open('c:/sistemas/CRM/AspxMvc/GestionTributaria/ServicioClienteCRM.aspx.cs', 'r', encoding='utf-8') as f:
    code = f.read()

code = code.replace('@clientePotencial', '@clienteId')
code = re.sub(r'ActualizarClienteProvisional\(.*?\);', '', code)
code = re.sub(r'private void ActualizarClienteProvisional.*?\s+return;\s+}', '', code, flags=re.DOTALL)
code = code.replace('Oportunidades.aspx?vista=crear', 'ServicioClienteCRM.aspx?vista=crear')
code = code.replace('Oportunidades.aspx', 'ServicioClienteCRM.aspx')

with open('c:/sistemas/CRM/AspxMvc/GestionTributaria/ServicioClienteCRM.aspx.cs', 'w', encoding='utf-8') as f:
    f.write(code)
