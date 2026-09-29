with open('c:\\sistemas\\CRM\\AspxMvc\\GestionTributaria\\Oportunidades.aspx', 'r', encoding='utf-8') as f:
    text = f.read()

text = text.replace("var url = 'https://wa.me/' + num + '?text=' + encodeURIComponent(msg.value);", "var url = 'https://api.whatsapp.com/send?phone=' + num + '&text=' + encodeURIComponent(msg.value);")

with open('c:\\sistemas\\CRM\\AspxMvc\\GestionTributaria\\Oportunidades.aspx', 'w', encoding='utf-8') as f:
    f.write(text)