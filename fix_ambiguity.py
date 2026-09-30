with open('c:\\sistemas\\CRM\\AspxMvc\\GestionTributaria\\InicioSri.partial.cs', 'r', encoding='utf-8') as f:
    text = f.read()

text = text.replace('        protected TextBox txtIva;\n', '')

with open('c:\\sistemas\\CRM\\AspxMvc\\GestionTributaria\\InicioSri.partial.cs', 'w', encoding='utf-8') as f:
    f.write(text)