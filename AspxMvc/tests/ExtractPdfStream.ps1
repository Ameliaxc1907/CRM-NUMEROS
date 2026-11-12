$pdfPath = 'C:\Users\ameli\.gemini\antigravity\brain\4f6b6127-9b0a-4926-8ae1-e2cc8f2970ce\.user_uploaded\media_1794506733937_318b5517.pdf'
$bytes = [System.IO.File]::ReadAllBytes($pdfPath)

# Find stream
$streamStart = $null
$streamEnd = $null
$ascii = [System.Text.Encoding]::ASCII.GetString($bytes)
$match = [regex]::Match($ascii, '(?s)<</Filter/FlateDecode/Length (\d+)>.*?stream\r?\n')
if ($match.Success) {
    $startIdx = $match.Index + $match.Length
    $len = [int]$match.Groups[1].Value
    $compressedBytes = New-Object byte[] $len
    [Array]::Copy($bytes, $startIdx, $compressedBytes, 0, $len)

    # Decompress using DeflateStream (skipping 2-byte zlib header)
    $ms = New-Object System.IO.MemoryStream($compressedBytes, 2, $len - 2)
    $deflate = New-Object System.IO.Compression.DeflateStream($ms, [System.IO.Compression.CompressionMode]::Decompress)
    $reader = New-Object System.IO.StreamReader($deflate, [System.Text.Encoding]::UTF8)
    $decompressed = $reader.ReadToEnd()
    Write-Host "Decompressed stream content length: $($decompressed.Length)"
    [System.IO.File]::WriteAllText('c:\Users\ameli\source\repos\CRM\AspxMvc\tests\ref_pdf_stream.txt', $decompressed)
    Write-Host "Saved to tests\ref_pdf_stream.txt"
} else {
    Write-Host "Stream not found"
}
