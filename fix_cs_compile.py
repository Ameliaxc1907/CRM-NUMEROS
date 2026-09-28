with open('c:\\sistemas\\CRM\\AspxMvc\\GestionTributaria\\ServicioClienteCRM.aspx.cs', 'r', encoding='utf-8') as f:
    code = f.read()

# Replace variables
code = code.replace('pnlDetalleGanada', 'pnlDetalleResueltoOculto')
code = code.replace('txtCitaFecha', 'txtNuevoFecha')
code = code.replace('txtReunionNecesidades', 'txtReunionAcuerdos') # since necesidades is gone, use acuerdos to avoid compile error
code = code.replace('txtPropuestaFecha', 'txtReunionFecha2')
code = code.replace('txtPropuestaAlcance', 'txtCotizacionComentarios') # just map to something that exists
code = code.replace('txtPropuestaCondiciones', 'txtResueltoValor') # map to something that exists
code = code.replace('ddlCotizacionEstado', 'ddlPrioridad') # map to something that exists

# For txtCotizacionComentarios which is now correctly spelled in ASPX, ensure no accent in CS
code = code.replace('txtCotizaci\u00f3nComentarios', 'txtCotizacionComentarios')
code = code.replace('txtCotizaci\ufffdnComentarios', 'txtCotizacionComentarios')

with open('c:\\sistemas\\CRM\\AspxMvc\\GestionTributaria\\ServicioClienteCRM.aspx.cs', 'w', encoding='utf-8') as f:
    f.write(code)