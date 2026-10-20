$files = @(
    'GestionTributaria/DeclaracionRenta.aspx.cs',
    'GestionTributaria/DeclaracionIva.aspx.cs',
    'GestionTributaria/Renta1.aspx.cs',
    'GestionTributaria/Renta2.aspx.cs'
)
foreach ($f in $files) {
    if (Test-Path $f) {
        $h = (Get-FileHash -Path $f -Algorithm SHA256).Hash
        Write-Output "$f : $h"
    } else {
        Write-Output "$f : NO ENCONTRADO"
    }
}
