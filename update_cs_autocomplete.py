with open('c:\\sistemas\\CRM\\AspxMvc\\GestionTributaria\\ServicioClienteCRM.aspx.cs', 'r', encoding='utf-8') as f:
    text = f.read()

old_code = '''        protected void acbCliente_EntryAdded(object sender, AutoCompleteEntryEventArgs e)
        {
            AutoCompleteBoxEntry entrada = e == null ? null : e.Entry;
            if (entrada == null && acbCliente.Entries.Count > 0)
                entrada = acbCliente.Entries[acbCliente.Entries.Count - 1];
            if (entrada == null) return;

            acbCliente.Entries.Clear();
            acbCliente.Entries.Add(new AutoCompleteBoxEntry(entrada.Text, entrada.Value));
            hdnClienteId.Value = entrada.Value;
            lblClienteSeleccionado.Text = "Cliente seleccionado: " + entrada.Text;
            Seleccionar(ddlCliente, entrada.Value);
        }'''

new_code = '''        protected void acbCliente_EntryAdded(object sender, AutoCompleteEntryEventArgs e)
        {
            AutoCompleteBoxEntry entrada = e == null ? null : e.Entry;
            if (entrada == null && acbCliente.Entries.Count > 0)
                entrada = acbCliente.Entries[acbCliente.Entries.Count - 1];
            if (entrada == null) return;

            acbCliente.Entries.Clear();
            acbCliente.Entries.Add(new AutoCompleteBoxEntry(entrada.Text, entrada.Value));
            hdnClienteId.Value = entrada.Value;
            lblClienteSeleccionado.Text = "Cliente seleccionado: " + entrada.Text;
            Seleccionar(ddlCliente, entrada.Value);

            DataTable dt = Consultar("SELECT nombreRazonSocial, celular, correo FROM CLIENTES WHERE codCliente=@id", new SqlParameter("@id", entrada.Value));
            if (dt.Rows.Count > 0)
            {
                txtClientePotencialNombre.Text = Convert.ToString(dt.Rows[0]["nombreRazonSocial"]);
                txtClientePotencialTelefono.Text = Convert.ToString(dt.Rows[0]["celular"]);
                txtClientePotencialCorreo.Text = Convert.ToString(dt.Rows[0]["correo"]);
            }
        }'''

text = text.replace(old_code, new_code)

with open('c:\\sistemas\\CRM\\AspxMvc\\GestionTributaria\\ServicioClienteCRM.aspx.cs', 'w', encoding='utf-8') as f:
    f.write(text)