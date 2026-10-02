with open('c:\\sistemas\\CRM\\AspxMvc\\GestionTributaria\\ServicioClienteCRM.aspx.cs', 'r', encoding='utf-8') as f:
    text = f.read()

import re

# Replace txtCrmCC.Text with ddlCrmCC.Text
text = re.sub(r'txtCrmCC\.Text', r'ddlCrmCC.Text', text)

# Find CargarUsuarios() and add code to populate ddlCrmCC
old_cargar_usuarios = '''        private void CargarUsuarios()
        {
            DataTable usuarios = Consultar("SELECT usu_secuencial, usu_nombre FROM Usuario WHERE usu_estado='A' ORDER BY usu_nombre");
            ddlResponsableActividad.DataSource = usuarios;
            ddlResponsableActividad.DataTextField = "usu_nombre";
            ddlResponsableActividad.DataValueField = "usu_secuencial";
            ddlResponsableActividad.DataBind();
        }'''

new_cargar_usuarios = '''        private void CargarUsuarios()
        {
            DataTable usuarios = Consultar("SELECT usu_secuencial, usu_nombre FROM Usuario WHERE usu_estado='A' ORDER BY usu_nombre");
            ddlResponsableActividad.DataSource = usuarios;
            ddlResponsableActividad.DataTextField = "usu_nombre";
            ddlResponsableActividad.DataValueField = "usu_secuencial";
            ddlResponsableActividad.DataBind();
            
            DataTable correos = Consultar("SELECT usu_nombre, usu_email FROM Usuario WHERE usu_estado='A' AND usu_email IS NOT NULL AND usu_email <> '' ORDER BY usu_nombre");
            ddlCrmCC.DataSource = correos;
            ddlCrmCC.DataTextField = "usu_email";
            ddlCrmCC.DataValueField = "usu_email";
            ddlCrmCC.DataBind();
        }'''

text = text.replace(old_cargar_usuarios, new_cargar_usuarios)

with open('c:\\sistemas\\CRM\\AspxMvc\\GestionTributaria\\ServicioClienteCRM.aspx.cs', 'w', encoding='utf-8') as f:
    f.write(text)