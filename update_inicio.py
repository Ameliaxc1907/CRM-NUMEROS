import re

with open('c:/sistemas/CRM/AspxMvc/GestionTributaria/Inicio.aspx.cs', 'r', encoding='utf-8') as f:
    code = f.read()

code = code.replace(
    'lblIdCli.Text = Session["idCliente"].ToString();',
    'lblIdCli.Text = Session["idCliente"] != null ? Session["idCliente"].ToString() : "0";'
)
code = code.replace(
    'int idServicio = v.validaNumInt(Session["idServicio"].ToString());',
    'int idServicio = v.validaNumInt(Session["idServicio"] != null ? Session["idServicio"].ToString() : "0");'
)
code = code.replace(
    'lblIdServicio.Text = Session["idServicio"].ToString();',
    'lblIdServicio.Text = Session["idServicio"] != null ? Session["idServicio"].ToString() : "0";'
)

with open('c:/sistemas/CRM/AspxMvc/GestionTributaria/Inicio.aspx.cs', 'w', encoding='utf-8') as f:
    f.write(code)
