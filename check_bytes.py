with open('c:\\sistemas\\CRM\\AspxMvc\\GestionTributaria\\Inicio.aspx', 'rb') as f:
    text = f.read()

idx = text.find(b'peque')
if idx != -1:
    print(list(text[idx:idx+10]))