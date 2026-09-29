import re

with open('c:\\sistemas\\CRM\\AspxMvc\\GestionTributaria\\CrmComunicaciones.cs', 'r', encoding='utf-8') as f:
    text = f.read()

text = text.replace('} catch (Exception ex) { throw new Exception("Error insertando interaccion: " + ex.Message + "\\nSQL: " + sql, ex); }', '} catch (Exception ex) { throw new Exception("Error insertando interaccion: " + ex.Message, ex); }')

with open('c:\\sistemas\\CRM\\AspxMvc\\GestionTributaria\\CrmComunicaciones.cs', 'w', encoding='utf-8') as f:
    f.write(text)