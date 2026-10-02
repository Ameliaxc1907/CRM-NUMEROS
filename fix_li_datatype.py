with open('c:\\sistemas\\CRM\\AspxMvc\\GestionTributaria\\ServicioClienteCRM.aspx.cs', 'r', encoding='utf-8') as f:
    text = f.read()

text = text.replace(
    '''sb.Append("<li style='margin-bottom:12px; padding-bottom:12px; border-bottom:1px solid #f1f5f9;'>");''',
    '''sb.Append($"<li data-type='{tipo}' style='margin-bottom:12px; padding-bottom:12px; border-bottom:1px solid #f1f5f9;'>");'''
)

with open('c:\\sistemas\\CRM\\AspxMvc\\GestionTributaria\\ServicioClienteCRM.aspx.cs', 'w', encoding='utf-8') as f:
    f.write(text)