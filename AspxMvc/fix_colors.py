# -*- coding: utf-8 -*-
import re

with open(r'c:\Users\franc\source\repos\CRM\AspxMvc\GestionTributaria\Compras.aspx.cs', 'r', encoding='utf-8') as f:
    content = f.read()

# Define the new method bodies with Color logic added
new_rdgFactura = '''protected void rdgFactura_ItemDataBound(object sender, GridItemEventArgs e)
		{
			if (e.Item is GridDataItem)
			{
				GridDataItem dataItem = (GridDataItem)e.Item;
				if (!(dataItem.DataItem is System.Data.DataRowView dataRowView)) return;

				string idCasilla = dataRowView["casilla"].ToString();
				string idTipoFactura = dataRowView["tipoFacturacion"].ToString();
				string concepto = dataRowView["concepto"].ToString();

				if (e.Item.IsInEditMode)
				{
					DropDownList ddlcasillaGridEdit = (DropDownList)dataItem.FindControl("ddlcasillaGridEdit");
					if (ddlcasillaGridEdit != null)
					{
						try { ddlcasillaGridEdit.SelectedValue = idCasilla; } catch { }
					}
				}
				else
				{
					Label label = (Label)dataItem.FindControl("lblCasillaGrid");
					if (label != null && !string.IsNullOrEmpty(idCasilla))
					{
						using (DB_9AE444_facturacionAvEntities db = new DB_9AE444_facturacionAvEntities())
						{
							try
							{
								label.Text = db.GTCASILLAS.FirstOrDefault(a => a.idCasilla == idCasilla)?.descripcion ?? "";
							}
							catch { label.Text = ""; }
						}
					}
				}

				DropDownList ddlTipoFacturacionGrid = (DropDownList)dataItem.FindControl("ddlTipoFacturacionGrid");
				if (ddlTipoFacturacionGrid != null)
				{
					try { ddlTipoFacturacionGrid.SelectedValue = idTipoFactura; } catch { }
				}

				DropDownList ddlcasillaGrid = (DropDownList)dataItem.FindControl("ddlcasillaGrid");
				if (ddlcasillaGrid != null)
				{
					try { ddlcasillaGrid.SelectedValue = idCasilla; } catch { }
				}

				// Set BackColor logic
				if (concepto == "Sin registros")
				{
					dataItem.BackColor = System.Drawing.Color.LightPink;
				}
				else if ((ddlTipoFacturacionGrid != null && ddlTipoFacturacionGrid.SelectedIndex <= 0) || (ddlcasillaGrid != null && ddlcasillaGrid.SelectedIndex <= 0))
				{
					dataItem.BackColor = System.Drawing.Color.LightBlue;
				}
				else
				{
					dataItem.BackColor = System.Drawing.Color.White;
				}
			}
		}'''

new_rdgNC = '''protected void rdgNC_ItemDataBound(object sender, GridItemEventArgs e)
		{
			if (e.Item is GridDataItem)
			{
				GridDataItem dataItem = (GridDataItem)e.Item;
				if (!(dataItem.DataItem is System.Data.DataRowView dataRowView)) return;

				string idCasilla = dataRowView["casilla"].ToString();
				string idTipoFactura = dataRowView["tipoFacturacion"].ToString();
				string concepto = dataRowView["concepto"].ToString();

				if (e.Item.IsInEditMode)
				{
					DropDownList ddlcasillaGridEditNC = (DropDownList)dataItem.FindControl("ddlcasillaGridEditNC");
					if (ddlcasillaGridEditNC != null)
					{
						try { ddlcasillaGridEditNC.SelectedValue = idCasilla; } catch { }
					}
				}
				else
				{
					Label label = (Label)dataItem.FindControl("lblCasillaGridNC");
					if (label != null && !string.IsNullOrEmpty(idCasilla))
					{
						using (DB_9AE444_facturacionAvEntities db = new DB_9AE444_facturacionAvEntities())
						{
							try
							{
								label.Text = db.GTCASILLAS.FirstOrDefault(a => a.idCasilla == idCasilla)?.descripcion ?? "";
							}
							catch { label.Text = ""; }
						}
					}
				}

				DropDownList ddlTipoFacturacionGrid = (DropDownList)dataItem.FindControl("ddlTipoFacturacionGrid");
				if (ddlTipoFacturacionGrid != null)
				{
					try { ddlTipoFacturacionGrid.SelectedValue = idTipoFactura; } catch { }
				}

				DropDownList ddlcasillaGridNC = (DropDownList)dataItem.FindControl("ddlcasillaGridNC");
				if (ddlcasillaGridNC != null)
				{
					try { ddlcasillaGridNC.SelectedValue = idCasilla; } catch { }
				}

				// Set BackColor logic
				if (concepto == "Sin registros")
				{
					dataItem.BackColor = System.Drawing.Color.LightPink;
				}
				else if ((ddlTipoFacturacionGrid != null && ddlTipoFacturacionGrid.SelectedIndex <= 0) || (ddlcasillaGridNC != null && ddlcasillaGridNC.SelectedIndex <= 0))
				{
					dataItem.BackColor = System.Drawing.Color.LightBlue;
				}
				else
				{
					dataItem.BackColor = System.Drawing.Color.White;
				}
			}
		}'''

def replace_method(text, sig_pattern, new_method_body):
    match = re.search(sig_pattern, text)
    if not match: return text
    start = match.start()
    brace_start = text.find('{', start)
    if brace_start == -1: return text
    depth = 0
    end = -1
    for i in range(brace_start, len(text)):
        if text[i] == '{': depth += 1
        elif text[i] == '}':
            depth -= 1
            if depth == 0:
                end = i + 1
                break
    if end != -1:
        return text[:start] + new_method_body + text[end:]
    return text

content = replace_method(content, r'protected void rdgFactura_ItemDataBound\(object sender, GridItemEventArgs e\)', new_rdgFactura)
content = replace_method(content, r'protected void rdgNC_ItemDataBound\(object sender, GridItemEventArgs e\)', new_rdgNC)

with open(r'c:\Users\franc\source\repos\CRM\AspxMvc\GestionTributaria\Compras.aspx.cs', 'w', encoding='utf-8') as f:
    f.write(content)
