# -*- coding: utf-8 -*-
import re

# FIX COMPRAS
with open(r'c:\Users\franc\source\repos\CRM\AspxMvc\GestionTributaria\Compras.aspx.cs', 'r', encoding='utf-8') as f:
    content = f.read()

content = content.replace(
    'GridDataItem val = (GridDataItem)(object)((item is GridDataItem) ? item : null);\n\t\t\tlblIdIngreso.Text =',
    'GridDataItem val = (GridDataItem)(object)((item is GridDataItem) ? item : null);\n\t\t\tif (val == null) return;\n\t\t\tlblIdIngreso.Text ='
)

with open(r'c:\Users\franc\source\repos\CRM\AspxMvc\GestionTributaria\Compras.aspx.cs', 'w', encoding='utf-8') as f:
    f.write(content)

# FIX INGRESOS
with open(r'c:\Users\franc\source\repos\CRM\AspxMvc\GestionTributaria\Ingresos.aspx.cs', 'r', encoding='utf-8') as f:
    content = f.read()

content = content.replace(
    'GridDataItem item = e.Item as GridDataItem;\n            lblIdIngreso.Text = item["sec"].Text;',
    'GridDataItem item = e.Item as GridDataItem;\n            if (item == null) return;\n            lblIdIngreso.Text = item["sec"].Text;'
)

content = content.replace(
    'GridDataItem item = e.Item as GridDataItem;\n            int idSec = v.validaNumInt(item["sec"].Text);',
    'GridDataItem item = e.Item as GridDataItem;\n            if (item == null) return;\n            int idSec = v.validaNumInt(item["sec"].Text);'
)

with open(r'c:\Users\franc\source\repos\CRM\AspxMvc\GestionTributaria\Ingresos.aspx.cs', 'w', encoding='utf-8') as f:
    f.write(content)
