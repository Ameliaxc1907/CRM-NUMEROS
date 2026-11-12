Add-Type -AssemblyName System.IO.Compression
Add-Type -AssemblyName System.IO.Compression.FileSystem

$templatePath = "c:\Users\ameli\source\repos\CRM\AspxMvc\baseFormato\Plantilla_Carta_CD_SRI.docx"
$zip = [System.IO.Compression.ZipFile]::Open($templatePath, [System.IO.Compression.ZipArchiveMode]::Update)

# 1. Remove recipientData.xml
$entryRecipient = $zip.GetEntry("word/recipientData.xml")
if ($entryRecipient) {
    $entryRecipient.Delete()
    Write-Host "Deleted recipientData.xml from base template"
}

# 2. Fix settings.xml.rels
$entrySettingsRels = $zip.GetEntry("word/_rels/settings.xml.rels")
if ($entrySettingsRels) {
    $sr = New-Object System.IO.StreamReader($entrySettingsRels.Open())
    $relsXml = $sr.ReadToEnd()
    $sr.Close()
    $entrySettingsRels.Delete()
    
    [xml]$rx = $relsXml
    $ns = New-Object System.Xml.XmlNamespaceManager($rx.NameTable)
    $ns.AddNamespace("r", "http://schemas.openxmlformats.org/package/2006/relationships")
    
    $toRemove = @()
    foreach ($node in $rx.SelectNodes("//r:Relationship", $ns)) {
        if ($node.GetAttribute("Target") -match "recipientData" -or $node.GetAttribute("Type") -match "mailMerge") {
            $toRemove += $node
        }
    }
    foreach ($node in $toRemove) {
        $node.ParentNode.RemoveChild($node) | Out-Null
        Write-Host "Removed rel: $($node.GetAttribute('Id')) from base template"
    }
    
    $newEntryRels = $zip.CreateEntry("word/_rels/settings.xml.rels", [System.IO.Compression.CompressionLevel]::Optimal)
    $sw = New-Object System.IO.StreamWriter($newEntryRels.Open(), [System.Text.Encoding]::UTF8)
    $rx.Save($sw)
    $sw.Close()
}

# 3. Fix settings.xml (remove w:mailMerge)
$entrySettings = $zip.GetEntry("word/settings.xml")
if ($entrySettings) {
    $sr = New-Object System.IO.StreamReader($entrySettings.Open())
    $sXml = $sr.ReadToEnd()
    $sr.Close()
    $entrySettings.Delete()
    
    [xml]$sx = $sXml
    $ns = New-Object System.Xml.XmlNamespaceManager($sx.NameTable)
    $ns.AddNamespace("w", "http://schemas.openxmlformats.org/wordprocessingml/2006/main")
    
    $mm = $sx.SelectSingleNode("//w:mailMerge", $ns)
    if ($mm) {
        $mm.ParentNode.RemoveChild($mm) | Out-Null
        Write-Host "Removed w:mailMerge node from base template settings.xml"
    }
    
    $newEntryS = $zip.CreateEntry("word/settings.xml", [System.IO.Compression.CompressionLevel]::Optimal)
    $sw = New-Object System.IO.StreamWriter($newEntryS.Open(), [System.Text.Encoding]::UTF8)
    $sx.Save($sw)
    $sw.Close()
}

$zip.Dispose()
Write-Host "Base template Plantilla_Carta_CD_SRI.docx updated and clean!"
