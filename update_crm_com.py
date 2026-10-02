with open('c:\\sistemas\\CRM\\AspxMvc\\GestionTributaria\\CrmComunicaciones.cs', 'r', encoding='utf-8') as f:
    text = f.read()

import re
old_sig = r'public bool EnviarCorreo\(int idUsuario, int idOportunidad, string destinatario, string asunto, string mensaje, byte\[\] adjuntoBytes = null, string adjuntoNombre = null, bool esServicioCliente = false, bool registrarInteraccion = true\)'
new_sig = r'public bool EnviarCorreo(int idUsuario, int idOportunidad, string destinatario, string asunto, string mensaje, byte[] adjuntoBytes = null, string adjuntoNombre = null, bool esServicioCliente = false, bool registrarInteraccion = true, string cc = null)'

if 'string cc = null' not in text:
    text = re.sub(old_sig, new_sig, text)
    
    old_to = r'mimeMsg\.To\.Add\(new MailboxAddress\("", destinatario\)\);'
    new_to = '''foreach(string addr in destinatario.Split(new char[] { ',', ';' }, StringSplitOptions.RemoveEmptyEntries)) {
                    mimeMsg.To.Add(new MailboxAddress("", addr.Trim()));
                }
                if (!string.IsNullOrEmpty(cc)) {
                    foreach(string addr in cc.Split(new char[] { ',', ';' }, StringSplitOptions.RemoveEmptyEntries)) {
                        mimeMsg.Cc.Add(new MailboxAddress("", addr.Trim()));
                    }
                }'''
    text = text.replace(old_to, new_to)

with open('c:\\sistemas\\CRM\\AspxMvc\\GestionTributaria\\CrmComunicaciones.cs', 'w', encoding='utf-8') as f:
    f.write(text)