# -*- coding: utf-8 -*-
import re

with open(r'c:\Users\franc\source\repos\CRM\AspxMvc\GestionTributaria\Compras.aspx.cs', 'r', encoding='utf-8') as f:
    content = f.read()

# Let's completely remove the logic inside the loop in cargaInformacion
# The loop looks like:
# for (int i = 0; i < ((GridItemCollection)rdgFactura.Items).Count; i++)
# {
#     ...
# }

def remove_first_loop(method_name, content_text):
    match = re.search(r'void ' + method_name + r'\(\).*?\{', content_text, re.DOTALL)
    if not match: return content_text
    start = match.end()
    
    # find the loop
    loop_match = re.search(r'for\s*\([^)]*\)', content_text[start:])
    if not loop_match: return content_text
    
    loop_start = start + loop_match.start()
    
    # find the open brace of the loop
    brace_idx = content_text.find('{', loop_start)
    if brace_idx == -1: return content_text
    
    depth = 0
    end_brace = -1
    for i in range(brace_idx, len(content_text)):
        if content_text[i] == '{': depth += 1
        elif content_text[i] == '}':
            depth -= 1
            if depth == 0:
                end_brace = i
                break
                
    if end_brace != -1:
        # replace the loop with empty string
        return content_text[:loop_start] + content_text[end_brace + 1:]
    return content_text

new_content = remove_first_loop('cargaInformacion', content)
new_content = remove_first_loop('cargaInformacionNC', new_content)

with open(r'c:\Users\franc\source\repos\CRM\AspxMvc\GestionTributaria\Compras.aspx.cs', 'w', encoding='utf-8') as f:
    f.write(new_content)
