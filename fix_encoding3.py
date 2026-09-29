# -*- coding: utf-8 -*-
import re

with open('c:/sistemas/CRM/AspxMvc/GestionTributaria/ServicioClienteCRM.aspx', 'r', encoding='utf-8') as f:
    html = f.read()

# Replace Oportunidades references
html = html.replace('Oportunidades', 'ServicioClienteCRM')
html = html.replace('Oportunidades.aspx', 'ServicioClienteCRM.aspx')
html = html.replace('OportunidadesHead', 'ServicioClienteCRMHead')
html = html.replace('OportunidadesBody', 'ServicioClienteCRMBody')
html = html.replace('Comercial &rsaquo; CRM', 'Atenci&oacute;n al Cliente &rsaquo; Seguimiento')
html = html.replace('Gestione el embudo de ventas y prospectos comerciales.', 'Gestione el seguimiento y atenci&oacute;n de los requerimientos de clientes.')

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

html = html.replace('Etapa Actual: Cita', 'Etapa Actual: Nuevo')
html = html.replace('Etapa Actual: Reunin', 'Etapa Actual: En Atenci&oacute;n')
html = html.replace('Etapa Actual: Propuesta', 'Etapa Actual: Reuni&oacute;n / Gesti&oacute;n')
html = html.replace('Etapa Actual: Cotizacin', 'Etapa Actual: Resuelto')

html = html.replace('txtCitaFecha', 'txtNuevoFecha')
html = html.replace('txtCitaLugar', 'txtNuevoDetalle')
html = html.replace('txtPropuestaFecha', 'txtReunionFecha2')
html = html.replace('txtCotizacionFecha', 'txtResueltoFecha')
html = html.replace('txtCotizacionValor', 'txtResueltoValor')

# Analytics
html = html.replace('Origen de oportunidades', 'Origen de seguimientos')
html = html.replace('Forecast por etapa', 'Casos por etapa')

# Button
html = html.replace('Generar cotizacin', 'Generar resoluci&oacute;n')

# General Fixes
html = html.replace('', '&oacute;')
html = html.replace('', '&iacute;')
html = html.replace('', '&eacute;')
html = html.replace('', '&aacute;')
html = html.replace('', '&ntilde;')
html = html.replace('', '&Ntilde;')
html = html.replace('', '&iquest;')
html = html.replace('', '&Oacute;')
html = html.replace('', '&Iacute;')
html = html.replace('', '&Eacute;')
html = html.replace('', '&Aacute;')

with open('c:/sistemas/CRM/AspxMvc/GestionTributaria/ServicioClienteCRM.aspx', 'w', encoding='utf-8') as f:
    f.write(html)