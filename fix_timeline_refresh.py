with open('c:\\sistemas\\CRM\\AspxMvc\\GestionTributaria\\ServicioClienteCRM.aspx.cs', 'r', encoding='utf-8') as f:
    text = f.read()

import re

old_text = '''                // Also update the left panel ddlEtapa to match
                ddlEtapa.SelectedValue = nuevoEstado;
                
                
            if (!string.IsNullOrEmpty(hdnClienteId.Value))'''

new_text = '''                // Also update the left panel ddlEtapa to match
                ddlEtapa.SelectedValue = nuevoEstado;
                CargarTimelineCrm(SeguimientoActual);
                
            if (!string.IsNullOrEmpty(hdnClienteId.Value))'''

text = text.replace(old_text, new_text)

with open('c:\\sistemas\\CRM\\AspxMvc\\GestionTributaria\\ServicioClienteCRM.aspx.cs', 'w', encoding='utf-8') as f:
    f.write(text)