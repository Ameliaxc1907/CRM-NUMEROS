with open('c:\\sistemas\\CRM\\AspxMvc\\GestionTributaria\\ServicioClienteCRM.aspx', 'r', encoding='utf-8-sig') as f:
    text = f.read()

import re

# Change op-layout to column
old_layout = r'.op-layout \{ display: flex; flex-wrap: wrap; gap: 20px; min-height: 85vh; background: #f8fafc; padding: 15px; border-radius: 0 0 8px 8px; border: 1px solid #e2e8f0; border-top: none; align-items: stretch; \}'
new_layout = r'.op-layout { display: flex; flex-direction: column; gap: 20px; min-height: 85vh; background: #f8fafc; padding: 15px; border-radius: 0 0 8px 8px; border: 1px solid #e2e8f0; border-top: none; align-items: stretch; }'
text = re.sub(old_layout, new_layout, text)

# Change op-left
old_left = r'\.op-left \{ flex: 1 1 280px; max-width: 350px; background: #fff; padding: 15px; border-radius: 8px; box-shadow: 0 1px 3px rgba\(0,0,0,0\.1\); overflow-y:auto; max-height:83vh; \}'
new_left = r'.op-left { width: 100%; background: #fff; padding: 15px; border-radius: 8px; box-shadow: 0 1px 3px rgba(0,0,0,0.1); }'
text = re.sub(old_left, new_left, text)

# Change op-center
old_center = r'\.op-center \{ flex: 2 1 500px; min-width: 0; background: #fff; display: flex; flex-direction: column; border-radius: 8px; box-shadow: 0 1px 3px rgba\(0,0,0,0\.1\); overflow:hidden; max-height:83vh; \}'
new_center = r'.op-center { width: 100%; background: #fff; display: flex; flex-direction: column; border-radius: 8px; box-shadow: 0 1px 3px rgba(0,0,0,0.1); overflow:hidden; }'
text = re.sub(old_center, new_center, text)

# Remove the op-form-grid override
text = text.replace('.op-form-grid { grid-template-columns: 1fr !important; gap: 10px !important; }', '')


# Now, upgrade ddlClienteTelefonos and ddlClienteCorreos to RadComboBox
old_ddl_tel = r'<asp:DropDownList ID="ddlClienteTelefonos" runat="server" CssClass="op-select" />'
new_ddl_tel = r'<telerik:RadComboBox ID="ddlClienteTelefonos" runat="server" AllowCustomText="true" MarkFirstMatch="true" Width="100%" />'
text = text.replace(old_ddl_tel, new_ddl_tel)

old_ddl_cor = r'<asp:DropDownList ID="ddlClienteCorreos" runat="server" CssClass="op-select" />'
new_ddl_cor = r'<telerik:RadComboBox ID="ddlClienteCorreos" runat="server" AllowCustomText="true" MarkFirstMatch="true" Width="100%" />'
text = text.replace(old_ddl_cor, new_ddl_cor)

with open('c:\\sistemas\\CRM\\AspxMvc\\GestionTributaria\\ServicioClienteCRM.aspx', 'w', encoding='utf-8-sig') as f:
    f.write(text)