with open('c:\\sistemas\\CRM\\AspxMvc\\GestionTributaria\\ServicioClienteCRM.aspx', 'r', encoding='utf-8', errors='ignore') as f:
    text = f.read()

# Replace with HTML entities using regex to be safe
import re
text = re.sub(r'INFORMACI\S*N', 'INFORMACI&Oacute;N', text)
text = re.sub(r'Informaci\S*n', 'Informaci&oacute;n', text)
text = re.sub(r'Descripci\S*n</label>', 'Descripci&oacute;n</label>', text)
text = re.sub(r'Reuni\S*n</asp:ListItem>', 'Reuni&oacute;n</asp:ListItem>', text)
text = re.sub(r'M\S*todo</label>', 'M&eacute;todo</label>', text)
text = re.sub(r'L\S*nea de Tiempo', 'L&iacute;nea de Tiempo', text)
text = re.sub(r'or\S*genes', 'or&iacute;genes', text)
text = re.sub(r'Conversi\S*n', 'Conversi&oacute;n', text)
text = re.sub(r'tel\S*fono', 'tel&eacute;fono', text)
text = re.sub(r'GESTI\S*N', 'GESTI&Oacute;N', text)
text = re.sub(r'EUR \(.*?\)', 'EUR (&euro;)', text)

with open('c:\\sistemas\\CRM\\AspxMvc\\GestionTributaria\\ServicioClienteCRM.aspx', 'w', encoding='utf-8') as f:
    f.write(text)