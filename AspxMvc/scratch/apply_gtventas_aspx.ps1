$aspxPath = "c:\Users\ameli\source\repos\CRM\AspxMvc\GestionTributaria\GTVENTAS.aspx"
$aspxLines = [System.IO.File]::ReadAllLines($aspxPath, [System.Text.Encoding]::UTF8)
$newAspxLines = New-Object System.Collections.Generic.List[string]

$uiBlockAdded = $false
for ($i = 0; $i -lt $aspxLines.Length; $i++) {
    $line = $aspxLines[$i]
    $newAspxLines.Add($line)
    if ($line.Contains('ID="txtTasa"') -and $aspxLines[$i+1].Contains('</div>') -and -not $uiBlockAdded) {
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
