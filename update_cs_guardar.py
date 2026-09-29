import re

with open('c:/sistemas/CRM/AspxMvc/GestionTributaria/ServicioClienteCRM.aspx.cs', 'r', encoding='utf-8') as f:
    code = f.read()

# Fix the INSERT query (remove ClientePotencialId, use ClienteId)
code = code.replace(
    '(ClienteId,ClienteId,ResponsableUsuarioId,OrigenContacto,ServicioPrincipalId,ServiciosAdicionales,DescripcionNecesidad,ValorEstimado,Moneda,ProbabilidadCierre,Etapa,FechaEstimadaCierre,Prioridad)',
    '(ClienteId,ResponsableUsuarioId,OrigenContacto,ServicioPrincipalId,ServiciosAdicionales,DescripcionNecesidad,ValorEstimado,Moneda,ProbabilidadCierre,Etapa,FechaEstimadaCierre,Prioridad)'
)
code = code.replace(
    'VALUES (NULL,@clientePotencial',
    'VALUES (@clienteId'
)
code = code.replace('ClienteId=@clientePotencial', 'ClienteId=@clienteId')

code = re.sub(r'int clientePotencialId = GuardarClientePotencial.*?;', '', code)
code = code.replace('AgregarParametrosOportunidad(insertar, clientePotencialId,', 'AgregarParametrosOportunidad(insertar, clienteId,')
code = code.replace('AgregarParametrosOportunidad(actualizar, clientePotencialId,', 'AgregarParametrosOportunidad(actualizar, clienteId,')

# Add definition for clienteId inside btnGuardar_Click
code = re.sub(r'string nombreCliente = \(txtClientePotencialNombre\.Text \?\? ""\)\.Trim\(\);', r'''
            int clienteId = 0;
            if (!int.TryParse(hdnClienteId.Value, out clienteId) || clienteId <= 0)
            {
                MostrarMensaje("Debe seleccionar un cliente.", true);
                return;
            }
''', code)

# Remove GuardarClientePotencial method
code = re.sub(r'private int GuardarClientePotencial.*?\s+return id;\s+}', '', code, flags=re.DOTALL)

with open('c:/sistemas/CRM/AspxMvc/GestionTributaria/ServicioClienteCRM.aspx.cs', 'w', encoding='utf-8') as f:
    f.write(code)
