with open('c:\\sistemas\\CRM\\AspxMvc\\GestionTributaria\\ServicioClienteCRM.aspx.cs', 'r', encoding='utf-8') as f:
    text = f.read()

# Fix FindByValue to FindItemByValue
text = text.replace('FindByValue', 'FindItemByValue')

# Fix EjecutarComando
old_exec_tel = r'EjecutarComando\("INSERT INTO GTTELEFONOSPARAM \(idCliente, descripcion, tipo, estado, idUsuarioMod\) VALUES \(@id, @desc, \'movil\', \'true\', @usu\)",\s*new SqlParameter\("@id", clienteId\), new SqlParameter\("@desc", newTel\), new SqlParameter\("@usu", UsuarioActual\)\);'
new_exec_tel = r'''
                    using (SqlConnection conn = new SqlConnection(connectionString))
                    {
                        conn.Open();
                        using (SqlCommand cmd = new SqlCommand("INSERT INTO GTTELEFONOSPARAM (idCliente, descripcion, tipo, estado, idUsuarioMod) VALUES (@id, @desc, 'movil', 'true', @usu)", conn))
                        {
                            cmd.Parameters.AddWithValue("@id", clienteId);
                            cmd.Parameters.AddWithValue("@desc", newTel);
                            cmd.Parameters.AddWithValue("@usu", UsuarioActual);
                            cmd.ExecuteNonQuery();
                        }
                    }
'''
import re
text = re.sub(old_exec_tel, new_exec_tel, text)

old_exec_mail = r'EjecutarComando\("INSERT INTO GTEMAILPARAM \(idCliente, descripcion, estado, idUsuarioMod\) VALUES \(@id, @desc, \'true\', @usu\)",\s*new SqlParameter\("@id", clienteId\), new SqlParameter\("@desc", newMail\), new SqlParameter\("@usu", UsuarioActual\)\);'
new_exec_mail = r'''
                    using (SqlConnection conn = new SqlConnection(connectionString))
                    {
                        conn.Open();
                        using (SqlCommand cmd = new SqlCommand("INSERT INTO GTEMAILPARAM (idCliente, descripcion, estado, idUsuarioMod) VALUES (@id, @desc, 'true', @usu)", conn))
                        {
                            cmd.Parameters.AddWithValue("@id", clienteId);
                            cmd.Parameters.AddWithValue("@desc", newMail);
                            cmd.Parameters.AddWithValue("@usu", UsuarioActual);
                            cmd.ExecuteNonQuery();
                        }
                    }
'''
text = re.sub(old_exec_mail, new_exec_mail, text)


# Wait, when does btnGuardar_Click call CheckAndSaveNewContactos(cliId)?
# Earlier I added CheckAndSaveNewContactos before CargarTimelineCrm(SeguimientoActual) but let me check if it's there.
with open('c:\\sistemas\\CRM\\AspxMvc\\GestionTributaria\\ServicioClienteCRM.aspx.cs', 'w', encoding='utf-8') as f:
    f.write(text)