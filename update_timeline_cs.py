with open('c:\\sistemas\\CRM\\AspxMvc\\GestionTributaria\\ServicioClienteCRM.aspx.cs', 'r', encoding='utf-8') as f:
    text = f.read()

import re

# Add data-type to <li>
old_li = '''sb.Append($"<li style='margin-bottom:12px; padding-bottom:12px; border-bottom:1px solid #f1f5f9;'>");'''
new_li = '''sb.Append($"<li data-type='{tipo}' style='margin-bottom:12px; padding-bottom:12px; border-bottom:1px solid #f1f5f9;'>");'''

text = text.replace(old_li, new_li)

with open('c:\\sistemas\\CRM\\AspxMvc\\GestionTributaria\\ServicioClienteCRM.aspx.cs', 'w', encoding='utf-8') as f:
    f.write(text)