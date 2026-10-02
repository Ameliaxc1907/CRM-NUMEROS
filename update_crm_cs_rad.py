with open('c:\\sistemas\\CRM\\AspxMvc\\GestionTributaria\\ServicioClienteCRM.aspx.designer.cs', 'r', encoding='utf-8') as f:
    text = f.read()

text = text.replace('global::System.Web.UI.WebControls.DropDownList ddlClienteTelefonos;', 'global::Telerik.Web.UI.RadComboBox ddlClienteTelefonos;')
text = text.replace('global::System.Web.UI.WebControls.DropDownList ddlClienteCorreos;', 'global::Telerik.Web.UI.RadComboBox ddlClienteCorreos;')

with open('c:\\sistemas\\CRM\\AspxMvc\\GestionTributaria\\ServicioClienteCRM.aspx.designer.cs', 'w', encoding='utf-8') as f:
    f.write(text)

# Now update the code behind to use RadComboBoxItem instead of ListItem
with open('c:\\sistemas\\CRM\\AspxMvc\\GestionTributaria\\ServicioClienteCRM.aspx.cs', 'r', encoding='utf-8') as f:
    text = f.read()

import re

# In CargarContactosCliente, we need to change ListItem to RadComboBoxItem
def replace_listitem(m):
    return m.group(0).replace('ListItem(', 'Telerik.Web.UI.RadComboBoxItem(')

text = re.sub(r'ddlClienteTelefonos\.Items\.Add\(new ListItem\(.*?\)\);', replace_listitem, text)
text = re.sub(r'ddlClienteTelefonos\.Items\.Insert\(0, new ListItem\(.*?\)\);', replace_listitem, text)
text = re.sub(r'ddlClienteCorreos\.Items\.Add\(new ListItem\(.*?\)\);', replace_listitem, text)
text = re.sub(r'ddlClienteCorreos\.Items\.Insert\(0, new ListItem\(.*?\)\);', replace_listitem, text)

# We also need to add the logic in btnGuardar_Click to save new phones and emails if they don't exist
# We will do this via a small helper function CheckAndSaveNewContactos(int clienteId) called in btnGuardar_Click
helper = '''
        private void CheckAndSaveNewContactos(int clienteId)
        {
            if (clienteId <= 0) return;
            string newTel = ddlClienteTelefonos.Text.Trim();
            if (!string.IsNullOrEmpty(newTel) && ddlClienteTelefonos.FindItemByText(newTel) == null)
            {
                // Verify it doesn't already exist in GTTELEFONOSPARAM for this client
                DataTable dt = Consultar("SELECT idParam FROM GTTELEFONOSPARAM WHERE idCliente=@id AND descripcion=@desc", new SqlParameter("@id", clienteId), new SqlParameter("@desc", newTel));
                if (dt.Rows.Count == 0)
                {
                    EjecutarComando("INSERT INTO GTTELEFONOSPARAM (idCliente, descripcion, tipo, estado, idUsuarioMod) VALUES (@id, @desc, 'movil', 'true', @usu)", 
                                    new SqlParameter("@id", clienteId), new SqlParameter("@desc", newTel), new SqlParameter("@usu", UsuarioActual));
                }
            }
            
            string newMail = ddlClienteCorreos.Text.Trim();
            if (!string.IsNullOrEmpty(newMail) && ddlClienteCorreos.FindItemByText(newMail) == null)
            {
                DataTable dt = Consultar("SELECT idParam FROM GTEMAILPARAM WHERE idCliente=@id AND descripcion=@desc", new SqlParameter("@id", clienteId), new SqlParameter("@desc", newMail));
                if (dt.Rows.Count == 0)
                {
                    EjecutarComando("INSERT INTO GTEMAILPARAM (idCliente, descripcion, estado, idUsuarioMod) VALUES (@id, @desc, 'true', @usu)", 
                                    new SqlParameter("@id", clienteId), new SqlParameter("@desc", newMail), new SqlParameter("@usu", UsuarioActual));
                }
            }
        }
'''
if 'CheckAndSaveNewContactos' not in text:
    text = text.replace('private void CargarContactosCliente', helper + '\n        private void CargarContactosCliente')

# Find btnGuardar_Click and insert a call to CheckAndSaveNewContactos(clienteId);
# int clienteId = ... wait, we need to know the clienteId when saving.
# It's saved as:
# if (SeguimientoActual == 0) { ... cmd.Parameters.AddWithValue("@cli", hdnClienteId.Value); ... }
# So we can just read hdnClienteId.Value
call_save = r'''
            if (!string.IsNullOrEmpty(hdnClienteId.Value))
            {
                int cliId = 0;
                if (int.TryParse(hdnClienteId.Value, out cliId))
                {
                    CheckAndSaveNewContactos(cliId);
                }
            }
'''
# Actually wait, btnGuardar_Click is already saving data.
if 'CheckAndSaveNewContactos' not in text:
    pass # Wait, it IS in text now.
# We will insert it at the end of btnGuardar_Click
# I will just write a simpler regex to insert it before CargarTimelineCrm(SeguimientoActual); in btnGuardar_Click
if 'CheckAndSaveNewContactos' in helper: # just checking
    if 'CheckAndSaveNewContactos(cliId);' not in text:
        text = text.replace('CargarTimelineCrm(SeguimientoActual);', call_save + '\n            CargarTimelineCrm(SeguimientoActual);')

with open('c:\\sistemas\\CRM\\AspxMvc\\GestionTributaria\\ServicioClienteCRM.aspx.cs', 'w', encoding='utf-8') as f:
    f.write(text)