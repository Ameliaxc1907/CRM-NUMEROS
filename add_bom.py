with open('c:\\sistemas\\CRM\\AspxMvc\\GestionTributaria\\Inicio.aspx', 'rb') as f:
    text = f.read()

if not text.startswith(b'\xef\xbb\xbf'):
    with open('c:\\sistemas\\CRM\\AspxMvc\\GestionTributaria\\Inicio.aspx', 'wb') as f:
        f.write(b'\xef\xbb\xbf' + text)