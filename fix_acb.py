with open('c:\\sistemas\\CRM\\AspxMvc\\GestionTributaria\\ServicioClienteCRM.aspx.cs', 'r', encoding='utf-8') as f:
    text = f.read()

search = '''            lblResponsable.Text = Convert.ToString(fila["usu_nombre"]);
            txtClientePotencialNombre.Text = Convert.ToString(fila["NombreCliente"]);'''

replace = '''            lblResponsable.Text = Convert.ToString(fila["usu_nombre"]);
            
            acbCliente.Entries.Clear();
            if (ClienteActual > 0)
            {
                acbCliente.Entries.Add(new Telerik.Web.UI.AutoCompleteBoxEntry(Convert.ToString(fila["NombreCliente"]), ClienteActual.ToString()));
                hdnClienteId.Value = ClienteActual.ToString();
                lblClienteSeleccionado.Text = "Cliente seleccionado: " + Convert.ToString(fila["NombreCliente"]);
            }
            
            txtClientePotencialNombre.Text = Convert.ToString(fila["NombreCliente"]);'''

text = text.replace(search, replace)

with open('c:\\sistemas\\CRM\\AspxMvc\\GestionTributaria\\ServicioClienteCRM.aspx.cs', 'w', encoding='utf-8') as f:
    f.write(text)