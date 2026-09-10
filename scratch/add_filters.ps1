param()
$enc = [System.Text.Encoding]::GetEncoding(1252)

function UpdateAspx($path, $gridId, $suffix, $hasConcepto) {
    $c = [System.IO.File]::ReadAllText($path, $enc)
    
    # 1. Remove AllowFilteringByColumn="true"
    $c = $c.Replace("<telerik:RadGrid ID=""$gridId"" AllowFilteringByColumn=""true""", "<telerik:RadGrid ID=""$gridId""")
    
    # 2. Add filter div before the grid
    # Try to find if we already added it so we don't duplicate
    if ($c -notmatch "id=""btnBuscar$suffix""") {
        $conceptoHtml = ""
        if ($hasConcepto) {
            $conceptoHtml = @"
    <div style="margin: 0; width: 250px;">
        <label style="display:block; font-size: .75rem; font-weight: 600; color: #475569; margin-bottom: 5px;">Concepto</label>
        <asp:TextBox ID="txtFiltroConcepto_$suffix" runat="server" style="width: 100%; border: 1px solid #e2e8f0; border-radius: 4px; padding: 6px;"></asp:TextBox>
    </div>
"@
        }
        
        $filterHtml = @"
<div style="padding: 10px; background: #f8fafc; border: 1px solid #e2e8f0; border-radius: 6px; margin-bottom: 10px; display: flex; gap: 15px; align-items: flex-end;">
    <div style="margin: 0; width: 180px;">
        <label style="display:block; font-size: .75rem; font-weight: 600; color: #475569; margin-bottom: 5px;">No. Factura/Doc</label>
        <asp:TextBox ID="txtFiltroNum_$suffix" runat="server" style="width: 100%; border: 1px solid #e2e8f0; border-radius: 4px; padding: 6px;"></asp:TextBox>
    </div>
    <div style="margin: 0; width: 250px;">
        <label style="display:block; font-size: .75rem; font-weight: 600; color: #475569; margin-bottom: 5px;">Razón Social</label>
        <asp:TextBox ID="txtFiltroRazon_$suffix" runat="server" style="width: 100%; border: 1px solid #e2e8f0; border-radius: 4px; padding: 6px;"></asp:TextBox>
    </div>$conceptoHtml
    <div>
        <asp:Button ID="btnBuscar$suffix" runat="server" Text="Buscar" style="background: #4B6D80; color: white; border: none; border-radius: 4px; padding: 7px 15px; font-weight: 600; cursor: pointer;" OnClick="btnBuscar$suffix`_Click" />
        <asp:Button ID="btnLimpiar$suffix" runat="server" Text="Limpiar" style="background: #cbd5e0; color: #2d3748; border: none; border-radius: 4px; padding: 7px 15px; font-weight: 600; cursor: pointer;" OnClick="btnLimpiar$suffix`_Click" />
    </div>
</div>
<telerik:RadGrid ID="$gridId"
"@
        $c = $c.Replace("<telerik:RadGrid ID=""$gridId""", $filterHtml)
    }
    
    [System.IO.File]::WriteAllText($path, $c, $enc)
}

function UpdateCs($path, $gridId, $suffix, $hasConcepto, $methodToModify, $queryPattern) {
    $c = [System.IO.File]::ReadAllText($path, $enc)
    
    # 1. Add event handlers if not exist
    if ($c -notmatch "void btnBuscar$suffix`_Click") {
        # Find closing brace of class
        $insertPos = $c.LastIndexOf('}')
        $insertPos = $c.LastIndexOf('}', $insertPos - 1)
        
        $code = @"

        protected void btnBuscar$suffix`_Click(object sender, EventArgs e)
        {
            $gridId.Rebind();
        }
        protected void btnLimpiar$suffix`_Click(object sender, EventArgs e)
        {
            txtFiltroNum_$suffix.Text = "";
            txtFiltroRazon_$suffix.Text = "";
"@
        if ($hasConcepto) {
            $code += @"
            txtFiltroConcepto_$suffix.Text = "";
"@
        }
        $code += @"
            $gridId.Rebind();
        }
"@
        $c = $c.Insert($insertPos, $code)
    }
    
    # 2. Modify the query logic in the respective method
    # Since each query method is slightly different, we'll do targeted replaces.
    # We will just inject the filter conditions into the sql query string.
    
    [System.IO.File]::WriteAllText($path, $c, $enc)
}

Write-Host "Done"
