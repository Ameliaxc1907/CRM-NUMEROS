with open('c:\\sistemas\\CRM\\AspxMvc\\GestionTributaria\\ServicioClienteCRM.aspx.cs', 'r', encoding='utf-8') as f:
    text = f.read()

import re

# Update CargarOportunidad
text = re.sub(r'ddlClienteCorreos\.Text = Convert\.ToString\(fila\["CorreoCliente"\]\);\s*ddlClienteTelefonos\.Text = Convert\.ToString\(fila\["TelefonoCliente"\]\);',
              r'ddlClienteCorreos.Text = Convert.ToString(fila["CorreoCliente"]);\n            ddlClienteTelefonos.Text = Convert.ToString(fila["TelefonoCliente"]);\n            txtCrmDestinatario.Text = Convert.ToString(fila["CorreoCliente"]);', text)

# Update CargarContactosCliente
old_cargar_contactos_end = r'''                if(!string.IsNullOrEmpty(cor) && ddlClienteCorreos.Items.FindItemByValue(cor) == null)
                    ddlClienteCorreos.Items.Insert(0, new Telerik.Web.UI.RadComboBoxItem(cor, cor));
            }
        }'''

new_cargar_contactos_end = r'''                if(!string.IsNullOrEmpty(cor) && ddlClienteCorreos.Items.FindItemByValue(cor) == null)
                    ddlClienteCorreos.Items.Insert(0, new Telerik.Web.UI.RadComboBoxItem(cor, cor));
            }
            
            if (ddlClienteCorreos.Items.Count > 0)
            {
                ddlClienteCorreos.SelectedIndex = 0;
                ddlClienteCorreos.Text = ddlClienteCorreos.Items[0].Text;
                txtCrmDestinatario.Text = ddlClienteCorreos.Text;
            }
            if (ddlClienteTelefonos.Items.Count > 0)
            {
                ddlClienteTelefonos.SelectedIndex = 0;
                ddlClienteTelefonos.Text = ddlClienteTelefonos.Items[0].Text;
            }
        }'''

text = text.replace(old_cargar_contactos_end, new_cargar_contactos_end)

with open('c:\\sistemas\\CRM\\AspxMvc\\GestionTributaria\\ServicioClienteCRM.aspx.cs', 'w', encoding='utf-8') as f:
    f.write(text)