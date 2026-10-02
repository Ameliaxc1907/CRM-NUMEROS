with open('c:\\sistemas\\CRM\\AspxMvc\\GestionTributaria\\ServicioClienteCRM.aspx.cs', 'r', encoding='utf-8') as f:
    text = f.read()

import re

# 1. Update CargarOportunidad to show pnlInteracciones and set ddlEstadoTimeline
carga_op = r'(txtDescripcion\.Text = Convert\.ToString\(fila\["DescripcionNecesidad"\]\);\s*)'
replacement = r'\1pnlInteracciones.Visible = true;\n                ddlEstadoTimeline.SelectedValue = Convert.ToString(fila["Etapa"]);\n                '
if 'pnlInteracciones.Visible = true' not in text:
    text = re.sub(carga_op, replacement, text)

# 2. Update btnNueva_Click to hide pnlInteracciones
btn_nueva = r'(pnlFormulario\.Visible = true;\s*)'
replacement2 = r'\1pnlInteracciones.Visible = false;\n            '
if 'pnlInteracciones.Visible = false' not in text:
    text = re.sub(btn_nueva, replacement2, text)

# 3. Add ddlEstadoTimeline_SelectedIndexChanged
handler = '''
        protected void ddlEstadoTimeline_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (SeguimientoActual <= 0) return;
            string nuevoEstado = ddlEstadoTimeline.SelectedValue;
            
            try
            {
                using (SqlConnection conexion = new SqlConnection(connectionString))
                {
                    conexion.Open();
                    using (SqlTransaction transaccion = conexion.BeginTransaction())
                    {
                        SqlCommand cmd = CrearComando(conexion, transaccion, "UPDATE ServicioClienteSeguimiento SET Etapa = @etapa WHERE SeguimientoId = @id");
                        cmd.Parameters.AddWithValue("@etapa", nuevoEstado);
                        cmd.Parameters.AddWithValue("@id", SeguimientoActual);
                        cmd.ExecuteNonQuery();
                        transaccion.Commit();
                    }
                }
                
                // Register in timeline
                string nombreEstado = ddlEstadoTimeline.SelectedItem.Text;
                CrmComunicaciones crm = new CrmComunicaciones();
                crm.RegistrarInteraccionPublica(SeguimientoActual, UsuarioActual, "ESTADO", "", "Cambio de Estado", "El estado general cambió a: " + nombreEstado, "COMPLETADO", esServicioCliente: true);
                
                // Also update the left panel ddlEtapa to match
                ddlEtapa.SelectedValue = nuevoEstado;
                
                CargarTimelineCrm(SeguimientoActual);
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

with open('c:\\sistemas\\CRM\\AspxMvc\\GestionTributaria\\ServicioClienteCRM.aspx.cs', 'w', encoding='utf-8') as f:
    f.write(text)