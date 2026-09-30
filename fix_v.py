with open('c:\\sistemas\\CRM\\AspxMvc\\GestionTributaria\\Inicio.aspx.cs', 'r', encoding='latin-1') as f:
    text = f.read()

text = text.replace('Clases.v.validaNumInt(lblIdMovimiento.Text)', 'v.validaNumInt(lblIdMovimiento.Text)')

with open('c:\\sistemas\\CRM\\AspxMvc\\GestionTributaria\\Inicio.aspx.cs', 'w', encoding='latin-1') as f:
    f.write(text)