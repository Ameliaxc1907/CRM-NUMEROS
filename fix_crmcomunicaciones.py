with open('c:\\sistemas\\CRM\\AspxMvc\\GestionTributaria\\CrmComunicaciones.cs', 'r', encoding='utf-8') as f:
    text = f.read()

# EnviarCorreo
text = text.replace('RegistrarInteraccion(idOportunidad, idUsuario, "EMAIL", destinatario, asunto, msgLog, "ENVIADO", adjuntoUrl);', 'RegistrarInteraccion(idOportunidad, idUsuario, "EMAIL", destinatario, asunto, msgLog, "ENVIADO", adjuntoUrl, esServicioCliente);')
text = text.replace('RegistrarInteraccion(idOportunidad, idUsuario, "EMAIL", destinatario, asunto, mensaje + " | Error: " + ex.Message, "ERROR");', 'RegistrarInteraccion(idOportunidad, idUsuario, "EMAIL", destinatario, asunto, mensaje + " | Error: " + ex.Message, "ERROR", null, esServicioCliente);')

# SincronizarCorreosEntrantes
text = text.replace('RegistrarInteraccion(idOportunidad, idUsuario, "EMAIL_IN", sender, subject, body, "RECIBIDO", urlsStr);', 'RegistrarInteraccion(idOportunidad, idUsuario, "EMAIL_IN", sender, subject, body, "RECIBIDO", urlsStr, esServicioCliente);')

# EnviarWhatsApp
text = text.replace('RegistrarInteraccion(idOportunidad, idUsuario, "WHATSAPP", destinatario, "", f"Error Upload Media: {uploadRes.StatusCode} - {uErr}", "ERROR");', 'RegistrarInteraccion(idOportunidad, idUsuario, "WHATSAPP", destinatario, "", f"Error Upload Media: {uploadRes.StatusCode} - {uErr}", "ERROR", null, esServicioCliente);')
text = text.replace('RegistrarInteraccion(idOportunidad, idUsuario, "WHATSAPP", destinatario, "", msgLog, "ENVIADO");', 'RegistrarInteraccion(idOportunidad, idUsuario, "WHATSAPP", destinatario, "", msgLog, "ENVIADO", null, esServicioCliente);')
text = text.replace('RegistrarInteraccion(idOportunidad, idUsuario, "WHATSAPP", destinatario, "", f"Error Meta: {response.StatusCode} - {err}", "ERROR");', 'RegistrarInteraccion(idOportunidad, idUsuario, "WHATSAPP", destinatario, "", f"Error Meta: {response.StatusCode} - {err}", "ERROR", null, esServicioCliente);')
text = text.replace('RegistrarInteraccion(idOportunidad, idUsuario, "WHATSAPP", destinatario, "", mensaje + " | Exception: " + ex.Message, "ERROR");', 'RegistrarInteraccion(idOportunidad, idUsuario, "WHATSAPP", destinatario, "", mensaje + " | Exception: " + ex.Message, "ERROR", null, esServicioCliente);')

# Also fix the f-string interpolation which is Python syntax but was C# interpolated syntax!
# Let's just do a regex replace to be safe.