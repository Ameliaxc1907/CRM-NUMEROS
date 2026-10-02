with open('c:\\sistemas\\CRM\\AspxMvc\\GestionTributaria\\Oportunidades.aspx.cs', 'r', encoding='utf-8') as f:
    text = f.read()

import re

if 'CargarContactosCliente' not in text:
    contactos_method = '''
        private void CargarContactosCliente(int clienteId)
        {
            ddlClienteTelefonos.Items.Clear();
            ddlClienteCorreos.Items.Clear();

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


acb_select = r'txtClientePotencialTelefono\.Text = Convert\.ToString\(dt\.Rows\[0\]\["celular"\]\);\s*txtClientePotencialCorreo\.Text = Convert\.ToString\(dt\.Rows\[0\]\["correo"\]\);'
acb_rep = r'CargarContactosCliente(Convert.ToInt32(entrada.Value));'
text = re.sub(acb_select, acb_rep, text)

cargar_op_select = r'txtClientePotencialTelefono\.Text = Convert\.ToString\(fila\["TelefonoCliente"\]\);\s*txtClientePotencialCorreo\.Text = Convert\.ToString\(fila\["CorreoCliente"\]\);'
cargar_op_rep = r'CargarContactosCliente(Convert.ToInt32(fila["ClienteId"]));'
text = re.sub(cargar_op_select, cargar_op_rep, text)


text = text.replace('txtClientePotencialTelefono.Text', 'ddlClienteTelefonos.SelectedValue')
text = text.replace('txtClientePotencialCorreo.Text', 'ddlClienteCorreos.SelectedValue')

old_call = r'exito = crm.EnviarCorreo(UsuarioActual, OportunidadActual, ddlClienteCorreos.SelectedValue, txtCrmAsunto.Text, txtCrmMensaje.Text, fileBytes, fileName, false);'
new_call = r'exito = crm.EnviarCorreo(UsuarioActual, OportunidadActual, ddlClienteCorreos.SelectedValue, txtCrmAsunto.Text, txtCrmMensaje.Text, fileBytes, fileName, false, true, txtCrmCC.Text);'
text = text.replace(old_call, new_call)

carga_op = r'(txtDescripcion\.Text = Convert\.ToString\(fila\["DescripcionNecesidad"\]\);\s*)'
replacement = r'\1pnlInteracciones.Visible = true;\n                ddlEstadoTimeline.SelectedValue = Convert.ToString(fila["Etapa"]);\n                '
if 'pnlInteracciones.Visible = true' not in text:
    text = re.sub(carga_op, replacement, text)

btn_nueva = r'(pnlFormulario\.Visible = true;\s*)'
replacement2 = r'\1pnlInteracciones.Visible = false;\n            '
if 'pnlInteracciones.Visible = false' not in text:
    text = re.sub(btn_nueva, replacement2, text)

handler = '''
        protected void ddlEstadoTimeline_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (OportunidadActual <= 0) return;
            string nuevoEstado = ddlEstadoTimeline.SelectedValue;
            
            try
            {
                using (SqlConnection conexion = new SqlConnection(connectionString))
                {
                    conexion.Open();
                    using (SqlTransaction transaccion = conexion.BeginTransaction())
                    {
                        SqlCommand cmd = CrearComando(conexion, transaccion, "UPDATE GTCrmOportunidades SET Etapa = @etapa WHERE Id = @id");
                        cmd.Parameters.AddWithValue("@etapa", nuevoEstado);
                        cmd.Parameters.AddWithValue("@id", OportunidadActual);
                        cmd.ExecuteNonQuery();
                        transaccion.Commit();
                    }
                }
                
                string nombreEstado = ddlEstadoTimeline.SelectedItem.Text;
                CrmComunicaciones crm = new CrmComunicaciones();
                crm.RegistrarInteraccionPublica(OportunidadActual, UsuarioActual, "ESTADO", "", "Cambio de Estado", "El estado general cambió a: " + nombreEstado, "COMPLETADO", esServicioCliente: false);
                
                ddlEtapa.SelectedValue = nuevoEstado;
                
                CargarTimelineCrm(OportunidadActual);
                CargarTablero();
            }
            catch (Exception ex)
            {
                MostrarMensaje("Error al cambiar estado: " + ex.Message, true);
            }
        }
'''
if 'ddlEstadoTimeline_SelectedIndexChanged' not in text:
    text = text.replace('private void CargarTablero()', handler + '\n        private void CargarTablero()')

with open('c:\\sistemas\\CRM\\AspxMvc\\GestionTributaria\\Oportunidades.aspx.cs', 'w', encoding='utf-8') as f:
    f.write(text)