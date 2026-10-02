with open('c:\\sistemas\\CRM\\AspxMvc\\GestionTributaria\\ServicioClienteCRM.aspx.cs', 'r', encoding='utf-8') as f:
    text = f.read()

import re

# Add CargarContactosCliente method
if 'CargarContactosCliente' not in text:
    contactos_method = '''
        private void CargarContactosCliente(int clienteId)
        {
            ddlClienteTelefonos.Items.Clear();
            ddlClienteCorreos.Items.Clear();

            // Teléfonos
            DataTable dtTel = Consultar("SELECT descripcion FROM GTTELEFONOSPARAM WHERE idCliente = @id AND estado = 'true' ORDER BY tipo DESC, sec DESC", new SqlParameter("@id", clienteId));
            foreach(DataRow row in dtTel.Rows)
            {
                string tel = Convert.ToString(row["descripcion"]).Trim();
                if(!string.IsNullOrEmpty(tel))
                {
                    string[] parts = tel.Split(new char[] { '/', '-', ',', ';' }, StringSplitOptions.RemoveEmptyEntries);
                    foreach(string p in parts)
                    {
                        string cleanP = p.Trim();
                        if(cleanP.Length > 0 && ddlClienteTelefonos.Items.FindByValue(cleanP) == null)
                            ddlClienteTelefonos.Items.Add(new ListItem(cleanP, cleanP));
                    }
                }
            }

            // Correos
            DataTable dtMail = Consultar("SELECT descripcion FROM GTEMAILPARAM WHERE idCliente = @id AND estado = 'true' ORDER BY sec DESC", new SqlParameter("@id", clienteId));
            foreach(DataRow row in dtMail.Rows)
            {
                string mail = Convert.ToString(row["descripcion"]).Trim();
                if(!string.IsNullOrEmpty(mail))
                {
                    string[] parts = mail.Split(new char[] { '/', ',', ';' }, StringSplitOptions.RemoveEmptyEntries);
                    foreach(string p in parts)
                    {
                        string cleanP = p.Trim();
                        if(cleanP.Length > 0 && ddlClienteCorreos.Items.FindByValue(cleanP) == null)
                            ddlClienteCorreos.Items.Add(new ListItem(cleanP, cleanP));
                    }
                }
            }

            // Datos tabla CLIENTES (por si no hay params)
            DataTable dtCli = Consultar("SELECT celular, correo FROM CLIENTES WHERE codCliente=@id", new SqlParameter("@id", clienteId));
            if(dtCli.Rows.Count > 0) 
            {
                string cel = Convert.ToString(dtCli.Rows[0]["celular"]).Trim();
                if(!string.IsNullOrEmpty(cel) && ddlClienteTelefonos.Items.FindByValue(cel) == null)
                    ddlClienteTelefonos.Items.Insert(0, new ListItem(cel, cel));
                    
                string cor = Convert.ToString(dtCli.Rows[0]["correo"]).Trim();
                if(!string.IsNullOrEmpty(cor) && ddlClienteCorreos.Items.FindByValue(cor) == null)
                    ddlClienteCorreos.Items.Insert(0, new ListItem(cor, cor));
            }

            if(ddlClienteTelefonos.Items.Count == 0) ddlClienteTelefonos.Items.Add(new ListItem("No registra teléfono", ""));
            if(ddlClienteCorreos.Items.Count == 0) ddlClienteCorreos.Items.Add(new ListItem("No registra correo", ""));
        }
'''
    text = text.replace('private void CargarOrigenesFiltro()', contactos_method + '\n        private void CargarOrigenesFiltro()')


# Update txtClientePotencialTelefono -> ddlClienteTelefonos
# And txtClientePotencialCorreo -> ddlClienteCorreos
# In acbCliente_DataSourceSelect:
acb_select = r'txtClientePotencialTelefono\.Text = Convert\.ToString\(dt\.Rows\[0\]\["celular"\]\);\s*txtClientePotencialCorreo\.Text = Convert\.ToString\(dt\.Rows\[0\]\["correo"\]\);'
acb_rep = r'CargarContactosCliente(Convert.ToInt32(entrada.Value));'
text = re.sub(acb_select, acb_rep, text)

# In CargarOportunidad
cargar_op_select = r'txtClientePotencialTelefono\.Text = Convert\.ToString\(fila\["TelefonoCliente"\]\);\s*txtClientePotencialCorreo\.Text = Convert\.ToString\(fila\["CorreoCliente"\]\);'
cargar_op_rep = r'CargarContactosCliente(Convert.ToInt32(fila["ClienteId"]));'
text = re.sub(cargar_op_select, cargar_op_rep, text)


# Update .Text usages in Interactions
# crm.RegistrarInteraccionPublica(SeguimientoActual, UsuarioActual, "WHATSAPP_OUT", txtClientePotencialTelefono.Text,
text = text.replace('txtClientePotencialTelefono.Text', 'ddlClienteTelefonos.SelectedValue')
text = text.replace('txtClientePotencialCorreo.Text', 'ddlClienteCorreos.SelectedValue')

# Wait, btnCrmEnviarMensaje_Click needs to include CC if it exists.
# crm.RegistrarInteraccionPublica supports destinatario. We can pass "destinatario, CC: txtCrmCC.Text".
# BUT Wait, does CrmComunicaciones actually SEND the email? Let's check btnCrmEnviarMensaje_Click!
with open('c:\\sistemas\\CRM\\AspxMvc\\GestionTributaria\\ServicioClienteCRM.aspx.cs', 'w', encoding='utf-8') as f:
    f.write(text)