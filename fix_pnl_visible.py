with open('c:\\sistemas\\CRM\\AspxMvc\\GestionTributaria\\ServicioClienteCRM.aspx.cs', 'r', encoding='utf-8') as f:
    text = f.read()

# I will carefully remove the bad pnlInteracciones.Visible = false; lines.
# In Page_Load:
old_page_load = '''                else if (VistaFormulario)
                    pnlFormulario.Visible = true;
            pnlInteracciones.Visible = false;
            }
            CargarTablero();'''
new_page_load = '''                else if (VistaFormulario)
                    pnlFormulario.Visible = true;
            }
            CargarTablero();'''
text = text.replace(old_page_load, new_page_load)

# In CargarOportunidad:
old_cargar_op = '''            ClienteActual = fila["ClienteId"] == DBNull.Value ? 0 : Convert.ToInt32(fila["ClienteId"]);
            pnlFormulario.Visible = true;
            pnlInteracciones.Visible = false;
            litTituloFormulario.Text = "Editar registro CRM #" + id;'''
new_cargar_op = '''            ClienteActual = fila["ClienteId"] == DBNull.Value ? 0 : Convert.ToInt32(fila["ClienteId"]);
            pnlFormulario.Visible = true;
            litTituloFormulario.Text = "Editar registro CRM #" + id;'''
text = text.replace(old_cargar_op, new_cargar_op)

# In MostrarMensaje:
old_mostrar_msg = '''            lblMensaje.Visible = true;
            pnlFormulario.Visible = true;
        pnlInteracciones.Visible = false;
            }'''
new_mostrar_msg = '''            lblMensaje.Visible = true;
            pnlFormulario.Visible = true;
            }'''
text = text.replace(old_mostrar_msg, new_mostrar_msg)


# But wait, where SHOULD pnlInteracciones.Visible = false be?
# In PrepararNuevaOportunidad(), which is called when clicking "Nuevo registro"!
# Let's add it there safely.
if 'pnlInteracciones.Visible = false;' not in text:
    old_prep_nueva = '''        private void PrepararNuevaOportunidad()
        {
            SeguimientoActual = 0;'''
    new_prep_nueva = '''        private void PrepararNuevaOportunidad()
        {
            pnlInteracciones.Visible = false;
            SeguimientoActual = 0;'''
    text = text.replace(old_prep_nueva, new_prep_nueva)

with open('c:\\sistemas\\CRM\\AspxMvc\\GestionTributaria\\ServicioClienteCRM.aspx.cs', 'w', encoding='utf-8') as f:
    f.write(text)