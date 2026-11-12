Add-Type -AssemblyName System.IO.Compression
Add-Type -AssemblyName System.IO.Compression.FileSystem

$orig = "c:\Users\ameli\source\repos\CRM\AspxMvc\tests\orig_template.docx"
$zip = [System.IO.Compression.ZipFile]::OpenRead($orig)
$entry = $zip.GetEntry("word/settings.xml")
if ($entry) {
    $sr = New-Object System.IO.StreamReader($entry.Open())
    Write-Host "Original settings.xml: $($sr.ReadToEnd())"
    $sr.Close()
}
$zip.Dispose()
