with open('c:\\sistemas\\CRM\\AspxMvc\\GestionTributaria\\Inicio.aspx', 'r', encoding='utf-8-sig') as f:
    text = f.read()

import re
text = re.sub(
    r'(<telerik:RadPageView runat="server" ID="RESUMEN_IVA" CssClass="fixed-page-height" ContentUrl="ResumenDeclaracionIva\.aspx"></telerik:RadPageView>\s*<telerik:RadPageView runat="server" ID="REPORTE_IRG" CssClass="fixed-page-height" ContentUrl="ReporteIngresosRetencionesGastos\.aspx"></telerik:RadPageView>\s*)+',
    r'<telerik:RadPageView runat="server" ID="RESUMEN_IVA" CssClass="fixed-page-height" ContentUrl="ResumenDeclaracionIva.aspx"></telerik:RadPageView>\n\n        <telerik:RadPageView runat="server" ID="REPORTE_IRG" CssClass="fixed-page-height" ContentUrl="ReporteIngresosRetencionesGastos.aspx"></telerik:RadPageView>\n',
    text
)

with open('c:\\sistemas\\CRM\\AspxMvc\\GestionTributaria\\Inicio.aspx', 'w', encoding='utf-8-sig') as f:
    f.write(text)