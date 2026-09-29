with open('c:\\sistemas\\CRM\\AspxMvc\\Site1.Master.cs', 'r', encoding='utf-8') as f:
    text = f.read()

# Modify NormalizarMenuLateral
old_normalizar = '''        private void NormalizarMenuLateral()
        {
            // PromoverHijosPorTexto(RadMenu1.Items, "CRM Comercial");'''
new_normalizar = '''        private void NormalizarMenuLateral()
        {
            AgregarItemSiNoExiste(RadMenu1.Items, "ATENCI\u00D3N CLIENTE", "~/GestionTributaria/ServicioClienteCRM.aspx");
            // PromoverHijosPorTexto(RadMenu1.Items, "CRM Comercial");'''
text = text.replace(old_normalizar, new_normalizar)

# Modify ConservarSoloMenuComercial
old_permitidos = 'string[] permitidos = { "VENTAS", "CLIENTES", "SERVICIOS", "COTIZACIONES", "NOVEDADES", "CLIENTE 360", "XPERTICIA 360", "CRM", "GESTIONES", "PENDIENTES COORDINADOR" };'
new_permitidos = 'string[] permitidos = { "VENTAS", "CLIENTES", "SERVICIOS", "COTIZACIONES", "NOVEDADES", "CLIENTE 360", "XPERTICIA 360", "CRM", "GESTIONES", "PENDIENTES COORDINADOR", "ATENCI\u00D3N CLIENTE" };'
text = text.replace(old_permitidos, new_permitidos)

with open('c:\\sistemas\\CRM\\AspxMvc\\Site1.Master.cs', 'w', encoding='utf-8') as f:
    f.write(text)