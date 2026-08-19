# -*- coding: utf-8 -*-
import re

with open(r'c:\Users\franc\source\repos\CRM\AspxMvc\obj\Release\decompiled2\AspxMvc.GestionTributaria\Compras.cs', 'r', encoding='utf-8') as f:
    content = f.read()

# 1. Fix namespace and class
content = content.replace('namespace AspxMvc.GestionTributaria\n{\n\tpublic class Compras : Page', 'namespace AspxMvc.GestionTributaria\n{\n\tpublic partial class Compras : System.Web.UI.Page')
if 'public partial class Compras' not in content:
    content = content.replace('public class Compras : Page', 'public partial class Compras : System.Web.UI.Page')

# 2. Remove fields
content = re.sub(r'(?m)^\s*protected [a-zA-Z0-9_.]+ [a-zA-Z0-9_ñáéíóúÑÁÉÍÓÚ]+;\r?\n?', '', content)

def remove_method(text, sig_pattern):
    match = re.search(sig_pattern, text)
    if not match: return text
    start = match.start()
    brace_start = text.find('{', start)
    if brace_start == -1: return text
    depth = 0
    end = -1
    for i in range(brace_start, len(text)):
        if text[i] == '{': depth += 1
        elif text[i] == '}':
            depth -= 1
            if depth == 0:
                end = i + 1
                break
    if end != -1:
        while end < len(text) and text[end] in [' ', '\t', '\r', '\n']:
            end += 1
        return text[:start] + text[end:]
    return text

content = remove_method(content, r'protected override void OnLoad\(EventArgs [a-zA-Z0-9_]+\)')
content = remove_method(content, r'private void AplicarPrefillSriCompras\(\)')
content = remove_method(content, r'private DateTime\? ParsearFechaSri\(string [a-zA-Z0-9_]+\)')
content = remove_method(content, r'private string NormalizarNumeroSri\(string [a-zA-Z0-9_]+\)')
content = remove_method(content, r'private void SeleccionarValor\(DropDownList [a-zA-Z0-9_]+, string [a-zA-Z0-9_]+\)')

with open(r'c:\Users\franc\source\repos\CRM\AspxMvc\GestionTributaria\Compras.aspx.cs', 'w', encoding='utf-8') as f:
    f.write(content)
