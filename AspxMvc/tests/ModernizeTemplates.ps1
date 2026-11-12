Add-Type -AssemblyName System.IO.Compression
Add-Type -AssemblyName System.IO.Compression.FileSystem

function Modernize-Template($docxPath) {
    Write-Output "Modernizing $docxPath..."
    $zip = [System.IO.Compression.ZipFile]::Open($docxPath, [System.IO.Compression.ZipArchiveMode]::Update)

    # 1. document.xml
    $entryDoc = $zip.GetEntry("word/document.xml")
    if ($entryDoc) {
        $reader = New-Object System.IO.StreamReader($entryDoc.Open())
        $xml = $reader.ReadToEnd()
        $reader.Close()
        $entryDoc.Delete()

        # Replace hardcoded dark colors with auto
        $xml = $xml -replace 'w:color\s+w:val="(?:000000|231F20|211E1F)"', 'w:color w:val="auto"'

        $newEntry = $zip.CreateEntry("word/document.xml", [System.IO.Compression.CompressionLevel]::Optimal)
        $writer = New-Object System.IO.StreamWriter($newEntry.Open(), [System.Text.Encoding]::UTF8)
        $writer.Write($xml)
        $writer.Flush()
        $writer.Close()
    }

    # 2. settings.xml
    $entrySettings = $zip.GetEntry("word/settings.xml")
    if ($entrySettings) {
        $readerS = New-Object System.IO.StreamReader($entrySettings.Open())
        $sXml = $readerS.ReadToEnd()
        $readerS.Close()
        $entrySettings.Delete()

        # Update compatibilityMode to 15
        if ($sXml -match 'w:compatSetting\s+w:name="compatibilityMode"') {
            $sXml = $sXml -replace 'w:compatSetting\s+w:name="compatibilityMode"[^>]*w:val="\d+"', 'w:compatSetting w:name="compatibilityMode" w:uri="http://schemas.microsoft.com/office/word" w:val="15"'
        } elseif ($sXml -match '<w:compat>') {
            $sXml = $sXml -replace '<w:compat>', '<w:compat><w:compatSetting w:name="compatibilityMode" w:uri="http://schemas.microsoft.com/office/word" w:val="15"/>'
        }

        # Ensure w:view print
        if ($sXml -notmatch '<w:view') {
            $sXml = $sXml -replace '<w:settings([^>]*)>', '<w:settings$1><w:view w:val="print"/>'
        }

        $newEntryS = $zip.CreateEntry("word/settings.xml", [System.IO.Compression.CompressionLevel]::Optimal)
        $writerS = New-Object System.IO.StreamWriter($newEntryS.Open(), [System.Text.Encoding]::UTF8)
        $writerS.Write($sXml)
        $writerS.Flush()
        $writerS.Close()
    }

    $zip.Dispose()
    Write-Output "Done modernizing $docxPath"
}

Modernize-Template "c:\Users\ameli\source\repos\CRM\AspxMvc\baseFormato\Plantilla_Solicitud_Devolucion_SRI_PN_No_Obligados.docx"
Modernize-Template "c:\Users\ameli\source\repos\CRM\AspxMvc\baseFormato\Plantilla_Solicitud_Devolucion_SRI_Sociedades_y_Obligados.docx"
Modernize-Template "c:\Users\ameli\source\repos\CRM\AspxMvc\baseFormato\Plantilla_Carta_CD_SRI.docx"
