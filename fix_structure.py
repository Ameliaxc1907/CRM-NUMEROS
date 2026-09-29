import re

with open('c:\\sistemas\\CRM\\AspxMvc\\GestionTributaria\\ServicioClienteCRM.aspx', 'r', encoding='utf-8', errors='ignore') as f:
    html = f.read()

# Etapas
html = re.sub(
    r'<asp:DropDownList ID="ddlEtapa".*?</asp:DropDownList>',
    '<asp:DropDownList ID="ddlEtapa" runat="server" CssClass="op-select"><asp:ListItem Value="NUEVO">Nuevo</asp:ListItem><asp:ListItem Value="EN_ATENCION">En Atenci&oacute;n</asp:ListItem><asp:ListItem Value="REUNION">Reuni&oacute;n / Gesti&oacute;n</asp:ListItem><asp:ListItem Value="RESUELTO">Resuelto / Cerrado</asp:ListItem></asp:DropDownList>',
    html, flags=re.DOTALL
)

html = html.replace('pnlDetalleCita', 'pnlDetalleNuevo')
html = html.replace('pnlDetalleReunion', 'pnlDetalleEnAtencion')
html = html.replace('pnlDetallePropuesta', 'pnlDetalleReunion')
html = html.replace('pnlDetalleCotizacion', 'pnlDetalleResuelto')
html = html.replace('pnlDetalleGanada', 'pnlDetalleResueltoOculto')

html = html.replace('Etapa Actual: Cita agendada', 'Etapa Actual: Nuevo')
html = html.replace('Etapa Actual: Primera reunin', 'Etapa Actual: En Atenci&oacute;n')
html = html.replace('Etapa Actual: Propuesta', 'Etapa Actual: Reuni&oacute;n / Gesti&oacute;n')
html = html.replace('Etapa Actual: Cotizacin', 'Etapa Actual: Resuelto')

html = html.replace('txtCitaFecha', 'txtNuevoFecha')
html = html.replace('txtCitaLugar', 'txtNuevoDetalle')
html = html.replace('txtPropuestaFecha', 'txtReunionFecha2')
html = html.replace('txtCotizacionFecha', 'txtResueltoFecha')
html = html.replace('txtCotizacionValor', 'txtResueltoValor')

# Buttons
html = html.replace('btnGenerarCotizacion', 'btnResolverCaso')
html = html.replace('btnGenerarVenta', 'btnCerrarCaso')

with open('c:\\sistemas\\CRM\\AspxMvc\\GestionTributaria\\ServicioClienteCRM.aspx', 'w', encoding='utf-8') as f:
    f.write(html)