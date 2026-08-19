# -*- coding: utf-8 -*-
import re

with open(r'c:\Users\franc\source\repos\CRM\AspxMvc\GestionTributaria\Compras.aspx.cs', 'r', encoding='utf-8') as f:
    content = f.read()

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

content = remove_method(content, r'private DateTime\? ParsearFechaSri\(string [a-zA-Z0-9_]+\)')

with open(r'c:\Users\franc\source\repos\CRM\AspxMvc\GestionTributaria\Compras.aspx.cs', 'w', encoding='utf-8') as f:
    f.write(content)
