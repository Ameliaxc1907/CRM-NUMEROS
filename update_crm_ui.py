import re

with open('c:\\sistemas\\CRM\\AspxMvc\\GestionTributaria\\ServicioClienteCRM.aspx', 'r', encoding='utf-8-sig') as f:
    text = f.read()

# 1. Replace txtClientePotencialTelefono with DropDownList
txt_tel = r'<asp:TextBox ID="txtClientePotencialTelefono" runat="server" CssClass="op-input" ReadOnly="true" />'
ddl_tel = r'<asp:DropDownList ID="ddlClienteTelefonos" runat="server" CssClass="op-select" />'
text = text.replace(txt_tel, ddl_tel)

# 2. Replace txtClientePotencialCorreo with DropDownList
txt_cor = r'<asp:TextBox ID="txtClientePotencialCorreo" runat="server" CssClass="op-input" TextMode="Email" ReadOnly="true" />'
ddl_cor = r'<asp:DropDownList ID="ddlClienteCorreos" runat="server" CssClass="op-select" />'
text = text.replace(txt_cor, ddl_cor)

# 3. In the "tabCorreo" section, replace "txtCrmDestinatario"
# Wait! Instead of replacing txtCrmDestinatario, maybe the code behind already copies txtClientePotencialCorreo -> txtCrmDestinatario?
# Yes! And the user wants CC. So we can just add CC next to Asunto!
# Let's add a CC field.
# <div class="op-field" id="divCrmAsunto" runat="server"><label>Asunto</label><asp:TextBox ID="txtCrmAsunto" runat="server" CssClass="op-input" /></div>
cc_html = r'<div class="op-field"><label>Destinatario (Selec. arriba)</label><asp:TextBox ID="txtCrmDestinatario" runat="server" CssClass="op-input" /></div><div class="op-field"><label>CC (Con copia a)</label><asp:TextBox ID="txtCrmCC" runat="server" CssClass="op-input" placeholder="ejemplo@correo.com" /></div><div class="op-field" id="divCrmAsunto" runat="server"><label>Asunto</label><asp:TextBox ID="txtCrmAsunto" runat="server" CssClass="op-input" /></div>'
dest_asunto = r'<div class="op-field"><label>Destinatario</label><asp:TextBox ID="txtCrmDestinatario" runat="server" CssClass="op-input" /></div>\s*<div class="op-field" id="divCrmAsunto" runat="server"><label>Asunto</label><asp:TextBox ID="txtCrmAsunto" runat="server" CssClass="op-input" /></div>'

text = re.sub(dest_asunto, cc_html, text)

# For WhatsApp tab, we can also add a CC? No, WhatsApp doesn't have CC.

with open('c:\\sistemas\\CRM\\AspxMvc\\GestionTributaria\\ServicioClienteCRM.aspx', 'w', encoding='utf-8-sig') as f:
    f.write(text)