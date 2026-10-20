# 1. Update GTVENTAS.aspx
$aspxPath = "c:\Users\ameli\source\repos\CRM\AspxMvc\GestionTributaria\GTVENTAS.aspx"
$aspxLines = [System.IO.File]::ReadAllLines($aspxPath, [System.Text.Encoding]::UTF8)
$newAspxLines = New-Object System.Collections.Generic.List[string]

$uiBlockAdded = $false
for ($i = 0; $i -lt $aspxLines.Length; $i++) {
    $line = $aspxLines[$i]
    $newAspxLines.Add($line)
    if ($line.Contains('id="txtTasa"') -and $aspxLines[$i+1].Contains('</div>') -and -not $uiBlockAdded) {
        $newAspxLines.Add($aspxLines[$i+1])
        $i++
        $newAspxLines.Add('                                    <div class="price-row" id="divValorSaldoFavorEstimado" runat="server" visible="false">')
        $newAspxLines.Add('                                        <asp:Label ID="lblValorSaldoFavorEstimado" runat="server" Text="Valor Saldo a Favor Estimado (casilla 869):" ToolTip="Copiar de la casilla 869 de la declaración de renta. No es un valor aprobado por el SRI."></asp:Label>')
        $newAspxLines.Add('                                        <asp:TextBox ID="txtValorSaldoFavorEstimado" runat="server" CssClass="input-price" oninput="filtrarNumeroDecimal(this)" onkeypress="return permitirNumeroDecimal(event,this)" inputmode="decimal" placeholder="0.00" ToolTip="Copiar de la casilla 869 de la declaración de renta. No es un valor aprobado por el SRI."></asp:TextBox>')
        $newAspxLines.Add('                                        <small class="text-muted" style="display:block; grid-column:span 2; font-size:11px; color:#6c757d;">Copiar de la casilla 869 de la declaración de renta. No es un valor aprobado por el SRI.</small>')
        $newAspxLines.Add('                                    </div>')
        $uiBlockAdded = $true
    }
}
[System.IO.File]::WriteAllLines($aspxPath, $newAspxLines.ToArray(), [System.Text.Encoding]::UTF8)
Write-Output "GTVENTAS.aspx updated: $uiBlockAdded"

# 2. Update GTVENTAS.aspx.designer.cs
$desPath = "c:\Users\ameli\source\repos\CRM\AspxMvc\GestionTributaria\GTVENTAS.aspx.designer.cs"
$desLines = [System.IO.File]::ReadAllLines($desPath, [System.Text.Encoding]::UTF8)
$newDesLines = New-Object System.Collections.Generic.List[string]

$designerAdded = $false
for ($i = 0; $i -lt $desLines.Length; $i++) {
    $line = $desLines[$i]
    $newDesLines.Add($line)
    if ($line.Contains('protected global::System.Web.UI.WebControls.TextBox txtTasa;') -and -not $designerAdded) {
        $newDesLines.Add('')
        $newDesLines.Add('        /// <summary>')
        $newDesLines.Add('        /// Control divValorSaldoFavorEstimado.')
        $newDesLines.Add('        /// </summary>')
        $newDesLines.Add('        protected global::System.Web.UI.HtmlControls.HtmlGenericControl divValorSaldoFavorEstimado;')
        $newDesLines.Add('')
        $newDesLines.Add('        /// <summary>')
        $newDesLines.Add('        /// Control lblValorSaldoFavorEstimado.')
        $newDesLines.Add('        /// </summary>')
        $newDesLines.Add('        protected global::System.Web.UI.WebControls.Label lblValorSaldoFavorEstimado;')
        $newDesLines.Add('')
        $newDesLines.Add('        /// <summary>')
        $newDesLines.Add('        /// Control txtValorSaldoFavorEstimado.')
        $newDesLines.Add('        /// </summary>')
        $newDesLines.Add('        protected global::System.Web.UI.WebControls.TextBox txtValorSaldoFavorEstimado;')
        $designerAdded = $true
    }
}
[System.IO.File]::WriteAllLines($desPath, $newDesLines.ToArray(), [System.Text.Encoding]::UTF8)
Write-Output "GTVENTAS.aspx.designer.cs updated: $designerAdded"

# 3. Update GTVENTAS.aspx.cs
$csPath = "c:\Users\ameli\source\repos\CRM\AspxMvc\GestionTributaria\GTVENTAS.aspx.cs"
$csLines = [System.IO.File]::ReadAllLines($csPath, [System.Text.Encoding]::UTF8)
$newCsLines = New-Object System.Collections.Generic.List[string]

for ($i = 0; $i -lt $csLines.Length; $i++) {
    $line = $csLines[$i]
    $newCsLines.Add($line)
    # in AplicarModoVenta: after cargaServicios();
    if ($line.Contains('cargaServicios();') -and $csLines[$i-1].Contains('ddlServicioLinea.Enabled = false;')) {
        $newCsLines.Add('                if (divValorSaldoFavorEstimado != null) divValorSaldoFavorEstimado.Visible = true;')
    }
    # in cargaServicios: line 4225
    if ($line.Contains('query = query.Where(a => ServiciosExcluidosVentaNueva.Contains(a.idServicio));')) {
        $newCsLines.RemoveAt($newCsLines.Count - 1)
        $newCsLines.Add('                    query = query.Where(a => a.descripcion == "RECLAMO DE RENTA NATURALES" || a.descripcion == "RECLAMO DE RENTA EMPRESAS");')
    }
}
[System.IO.File]::WriteAllLines($csPath, $newCsLines.ToArray(), [System.Text.Encoding]::UTF8)
Write-Output "GTVENTAS.aspx.cs updated."

# 4. Update GTVENTAS.MultiServicio.cs
$multiPath = "c:\Users\ameli\source\repos\CRM\AspxMvc\GestionTributaria\GTVENTAS.MultiServicio.cs"
$multiLines = [System.IO.File]::ReadAllLines($multiPath, [System.Text.Encoding]::UTF8)
$newMultiLines = New-Object System.Collections.Generic.List[string]

for ($i = 0; $i -lt $multiLines.Length; $i++) {
    $line = $multiLines[$i]
    $newMultiLines.Add($line)
    # Add properties to VentaServicioPendiente
    if ($line.Contains('public decimal ValorReclamo { get; set; }')) {
        $newMultiLines.Add('            public decimal? ValorSaldoFavorEstimado { get; set; }')
        $newMultiLines.Add('            public int? OrdenOrigenId { get; set; }')
    }
    # In CapturarServicioActual: populate ValorSaldoFavorEstimado
    if ($line.Contains('ValorReclamo = v.validaNum(txtValorReclamo.Text),')) {
        $newMultiLines.Add('                ValorSaldoFavorEstimado = EsModoDevoluciones() ? (decimal?)v.validaNum(txtValorSaldoFavorEstimado.Text) : null,')
    }
    # In GuardarLoteServicios: pass to PrepararVentaNueva
    if ($line.Contains('VentasFlujoService.PrepararVentaNueva(idRegistro, idUsuario, estadoOrdenDevolucion);')) {
        $newMultiLines.RemoveAt($newMultiLines.Count - 1)
        $newMultiLines.Add('                    VentasFlujoService.PrepararVentaNueva(idRegistro, idUsuario, estadoOrdenDevolucion, item.ValorSaldoFavorEstimado, item.OrdenOrigenId);')
    }
}
[System.IO.File]::WriteAllLines($multiPath, $newMultiLines.ToArray(), [System.Text.Encoding]::UTF8)
Write-Output "GTVENTAS.MultiServicio.cs updated."
