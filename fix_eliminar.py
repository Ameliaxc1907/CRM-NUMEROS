def fix_eliminar(filepath):
    with open(filepath, 'r', encoding='utf-8', errors='ignore') as f:
        text = f.read()

    text = text.replace('&iquest;&iquest;', '&iquest;')
    text = text.replace('btn&iquest;Eliminar', 'btnEliminar')
    text = text.replace('btnEliminar_Click', 'btnEliminar_Click')
    text = text.replace('&iquest;Eliminar este', '&iquest;Eliminar este')
    
    # Let's just fix the ID and OnClick attributes manually!
    text = text.replace('ID="btn&iquest;Eliminar"', 'ID="btnEliminar"')
    text = text.replace('OnClick="btn&iquest;Eliminar_Click"', 'OnClick="btnEliminar_Click"')

    with open(filepath, 'w', encoding='utf-8') as f:
        f.write(text)

fix_eliminar('c:\\sistemas\\CRM\\AspxMvc\\GestionTributaria\\ServicioClienteCRM.aspx')
fix_eliminar('c:\\sistemas\\CRM\\AspxMvc\\GestionTributaria\\Oportunidades.aspx')
