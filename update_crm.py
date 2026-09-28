import re

with open('c:/sistemas/CRM/AspxMvc/GestionTributaria/CrmComunicaciones.cs', 'r', encoding='utf-8') as f:
    code = f.read()

# Replace the INSERT query in EnviarCorreo
code = re.sub(
    r'INSERT INTO GTCrmInteracciones \(IdOportunidad',
    '" + (esServicioCliente ? "INSERT INTO ServicioClienteInteracciones (IdSeguimiento" : "INSERT INTO GTCrmInteracciones (IdOportunidad") + "',
    code
)

# Replace the method signature to include an optional parameter ool esServicioCliente = false
code = code.replace(
    'public bool EnviarCorreo(int idUsuario, int idOportunidad, string destinatario, string asunto, string mensaje, byte[] adjunto, string nombreAdjunto)',
    'public bool EnviarCorreo(int idUsuario, int idOportunidad, string destinatario, string asunto, string mensaje, byte[] adjunto, string nombreAdjunto, bool esServicioCliente = false)'
)
code = code.replace(
    'public async Task<bool> EnviarWhatsApp(int idUsuario, int idOportunidad, string destinatario, string mensaje, byte[] adjunto, string nombreAdjunto)',
    'public async Task<bool> EnviarWhatsApp(int idUsuario, int idOportunidad, string destinatario, string mensaje, byte[] adjunto, string nombreAdjunto, bool esServicioCliente = false)'
)

with open('c:/sistemas/CRM/AspxMvc/GestionTributaria/CrmComunicaciones.cs', 'w', encoding='utf-8') as f:
    f.write(code)
