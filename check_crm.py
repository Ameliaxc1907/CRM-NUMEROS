with open('c:\\sistemas\\CRM\\AspxMvc\\GestionTributaria\\ServicioClienteCRM.aspx', 'r', encoding='utf-8-sig') as f:
    text = f.read()

# Check if we can find the relevant sections
print("op-left found:", 'class="op-left"' in text)
print("btnGuardar found:", 'ID="btnGuardar"' in text)
print("pnlDetalleNuevo found:", 'ID="pnlDetalleNuevo"' in text)