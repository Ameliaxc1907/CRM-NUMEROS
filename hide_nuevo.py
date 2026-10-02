with open('c:\\sistemas\\CRM\\AspxMvc\\GestionTributaria\\ServicioClienteCRM.aspx.cs', 'r', encoding='utf-8') as f:
    text = f.read()

import re

# Replace pnlDetalleNuevo.Visible
text = re.sub(r'if \(pnlDetalleNuevo != null\) pnlDetalleNuevo\.Visible = indice >= 0;', 
              r'if (pnlDetalleNuevo != null) pnlDetalleNuevo.Visible = false; // Oculto por peticion del usuario', 
              text)

# Replace btnAvanzar.Visible
text = re.sub(r'btnAvanzar\.Visible = guardada && \(etapa == "NUEVO" \|\| etapa == "EN_ATENCION" \|\| etapa == "REUNION"\);', 
              r'btnAvanzar.Visible = false; // Oculto por peticion del usuario', 
              text)

with open('c:\\sistemas\\CRM\\AspxMvc\\GestionTributaria\\ServicioClienteCRM.aspx.cs', 'w', encoding='utf-8') as f:
    f.write(text)