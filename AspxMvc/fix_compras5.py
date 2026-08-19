# -*- coding: utf-8 -*-
import re

with open(r'c:\Users\franc\source\repos\CRM\AspxMvc\GestionTributaria\Compras.aspx.cs', 'r', encoding='utf-8') as f:
    content = f.read()

# 1. ddlTipoFacturacionGrid_SelectedIndexChanged
content = content.replace(
    'DropDownList dropDownList2 = (DropDownList)((Control)(object)rdgFactura.Items[itemIndex]).FindControl("ddlcasillaGrid");',
    'DropDownList dropDownList2 = (DropDownList)((Control)(object)rdgFactura.Items[itemIndex]).FindControl("ddlcasillaGrid") ?? (DropDownList)((Control)(object)rdgFactura.Items[itemIndex]).FindControl("ddlcasillaGridEdit");'
)
content = content.replace(
    'if (dropDownList2.SelectedIndex != 0 && dropDownList.SelectedIndex != 0)',
    'if (dropDownList2 != null && dropDownList != null && dropDownList2.SelectedIndex != 0 && dropDownList.SelectedIndex != 0)'
)

# 2. ddlcasillaGrid_SelectedIndexChanged
content = content.replace(
    'DropDownList dropDownList2 = (DropDownList)((Control)(object)rdgFactura.Items[itemIndex]).FindControl("ddlTipoFacturacionGrid");',
    'DropDownList dropDownList2 = (DropDownList)((Control)(object)rdgFactura.Items[itemIndex]).FindControl("ddlTipoFacturacionGrid") ?? (DropDownList)((Control)(object)rdgFactura.Items[itemIndex]).FindControl("ddlTipoFacturacionGridEdit");'
)
# Note: dropDownList2 is the TipoFacturacionGrid. dropDownList is the casillaGrid.
content = content.replace(
    'if (dropDownList2.SelectedIndex != 0 && dropDownList.SelectedIndex != 0)',
    'if (dropDownList2 != null && dropDownList != null && dropDownList2.SelectedIndex != 0 && dropDownList.SelectedIndex != 0)'
)
content = content.replace(
    'Label label = (Label)((Control)(object)rdgFactura.Items[itemIndex]).FindControl("lblCasillaGrid");',
    'Label label = (Label)((Control)(object)rdgFactura.Items[itemIndex]).FindControl("lblCasillaGrid") ?? (Label)((Control)(object)rdgFactura.Items[itemIndex]).FindControl("lblCasillaGridEdit");'
)


# 3. ddlTipoFacturacionGrid0_SelectedIndexChanged (for NC)
content = content.replace(
    'DropDownList dropDownList2 = (DropDownList)((Control)(object)rdgNC.Items[itemIndex]).FindControl("ddlcasillaGridNC");',
    'DropDownList dropDownList2 = (DropDownList)((Control)(object)rdgNC.Items[itemIndex]).FindControl("ddlcasillaGridNC") ?? (DropDownList)((Control)(object)rdgNC.Items[itemIndex]).FindControl("ddlcasillaGridEditNC");'
)
content = content.replace(
    'if (dropDownList2.SelectedIndex != 0 && dropDownList.SelectedIndex != 0)',
    'if (dropDownList2 != null && dropDownList != null && dropDownList2.SelectedIndex != 0 && dropDownList.SelectedIndex != 0)'
)

# 4. ddlcasillaGridNC_SelectedIndexChanged
content = content.replace(
    'DropDownList dropDownList2 = (DropDownList)((Control)(object)rdgNC.Items[itemIndex]).FindControl("ddlTipoFacturacionGrid");',
    'DropDownList dropDownList2 = (DropDownList)((Control)(object)rdgNC.Items[itemIndex]).FindControl("ddlTipoFacturacionGrid") ?? (DropDownList)((Control)(object)rdgNC.Items[itemIndex]).FindControl("ddlTipoFacturacionGridEdit");'
)
content = content.replace(
    'if (dropDownList2.SelectedIndex != 0 && dropDownList.SelectedIndex != 0)',
    'if (dropDownList2 != null && dropDownList != null && dropDownList2.SelectedIndex != 0 && dropDownList.SelectedIndex != 0)'
)
content = content.replace(
    'Label label = (Label)((Control)(object)rdgNC.Items[itemIndex]).FindControl("lblCasillaGridNC");',
    'Label label = (Label)((Control)(object)rdgNC.Items[itemIndex]).FindControl("lblCasillaGridNC") ?? (Label)((Control)(object)rdgNC.Items[itemIndex]).FindControl("lblCasillaGridEditNC");'
)

# Also fix the label null reference check in label.Text = ...
content = content.replace(
    'label.Text = ((IQueryable<GTCASILLAS>)dB_9AE444_facturacionAvEntities.GTCASILLAS).Single((GTCASILLAS a) => a.idCasilla == idCasilla).descripcion;',
    'if (label != null) label.Text = ((IQueryable<GTCASILLAS>)dB_9AE444_facturacionAvEntities.GTCASILLAS).Single((GTCASILLAS a) => a.idCasilla == idCasilla).descripcion;'
)
content = content.replace(
    'label.Text = "";',
    'if (label != null) label.Text = "";'
)


with open(r'c:\Users\franc\source\repos\CRM\AspxMvc\GestionTributaria\Compras.aspx.cs', 'w', encoding='utf-8') as f:
    f.write(content)
