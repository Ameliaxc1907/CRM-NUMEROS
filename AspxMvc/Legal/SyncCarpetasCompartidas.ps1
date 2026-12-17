param(
    [string]$RutaLocal = "\\servidor\servidor",
    [string]$UrlBase = "https://numeros.numericasoftware.com/Legal/CarpetasCompartidasOperacion.ashx",
    [string]$SyncToken = "LGL-SYNC-2026-9f4c8a1e7b3d2058"
)

$ErrorActionPreference = "Stop"
[Net.ServicePointManager]::SecurityProtocol = [Net.SecurityProtocolType]::Tls12
Add-Type -AssemblyName System.Net.Http

$LogPath = Join-Path $PSScriptRoot "sync.log"
function Write-Log([string]$Msg) {
    $line = "$(Get-Date -Format 'yyyy-MM-dd HH:mm:ss') $Msg"
    try {
        if ((Test-Path $LogPath) -and ((Get-Item $LogPath).Length -gt 1048576)) {
            Remove-Item $LogPath -Force -ErrorAction SilentlyContinue
        }
        Add-Content -Path $LogPath -Value $line -Encoding UTF8
    } catch {}
    Write-Host $line
}

$createdNew = $false
$mutex = New-Object System.Threading.Mutex($true, "Global\LegalSyncCarpetasMutex", [ref]$createdNew)
if (-not $createdNew) {
    Write-Log "Ya hay una sincronización en curso; se omite este ciclo."
    exit 0
}

$ExtensionesBloqueadas = @(".exe",".bat",".cmd",".com",".ps1",".vbs",".vbe",".js",".jse",".msi",".msp",".dll",".scr",".pif",".hta",".cpl",".aspx",".ashx",".asmx",".ascx",".cs",".vb",".config",".php",".sh")

if (-not (Test-Path -LiteralPath $RutaLocal)) {
    Write-Log "ERROR: No se encuentra la ruta compartida: $RutaLocal"
    $mutex.ReleaseMutex() | Out-Null
    $mutex.Dispose()
    exit 1
}

function Get-Sha256([string]$Path) {
    $sha = [System.Security.Cryptography.SHA256]::Create()
    try {
        $stream = [System.IO.File]::OpenRead($Path)
        try {
            $bytes = $sha.ComputeHash($stream)
            return ([BitConverter]::ToString($bytes) -replace "-", "").ToLowerInvariant()
        } finally {
            $stream.Dispose()
        }
    } finally {
        $sha.Dispose()
    }
}

function Get-RelPath([string]$Root, [string]$Full) {
    $r = $Root.TrimEnd('\')
    $f = $Full.TrimEnd('\')
    if ($f.Length -le $r.Length) { return "" }
    return $f.Substring($r.Length).TrimStart('\').Replace('\', '/')
}

$client = New-Object System.Net.Http.HttpClient
$client.DefaultRequestHeaders.Add("X-Legal-Sync-Token", $SyncToken)
$client.Timeout = [TimeSpan]::FromMinutes(5)

try {
    Write-Log "Iniciando sincronización desde $RutaLocal"
    $manifestJson = $client.GetStringAsync("${UrlBase}?accion=sync_manifest").GetAwaiter().GetResult()
    $manifest = $manifestJson | ConvertFrom-Json
    if (-not $manifest.ok) {
        throw "Error en manifest remoto: $($manifest.mensaje)"
    }

    $remotos = @{}
    foreach ($f in $manifest.archivos) {
        $remotos[$f.rutaRelativa.ToLowerInvariant()] = $f
    }

    # Crear carpetas remotas en local
    foreach ($c in $manifest.carpetas) {
        $destDir = Join-Path $RutaLocal ($c.Replace('/', '\'))
        if (-not (Test-Path -LiteralPath $destDir)) {
            New-Item -ItemType Directory -Path $destDir -Force | Out-Null
        }
    }

    # Subir archivos locales en streaming (sin esperar a escanear todo el disco primero)
    $localesVistos = @{}
    $subidos = 0
    Get-ChildItem -LiteralPath $RutaLocal -File -Recurse -ErrorAction SilentlyContinue | ForEach-Object {
        $file = $_
        if ((($file.Attributes -band [System.IO.FileAttributes]::Hidden) -ne 0) -or
            ($file.Name.StartsWith("~$")) -or
            ($ExtensionesBloqueadas -contains $file.Extension.ToLowerInvariant())) {
            return
        }

        $rel = Get-RelPath $RutaLocal $file.FullName
        if ([string]::IsNullOrWhiteSpace($rel)) { return }
        $key = $rel.ToLowerInvariant()
        $localesVistos[$key] = $file

        $subir = $false
        if (-not $remotos.ContainsKey($key)) {
            $subir = $true
        } else {
            $rem = $remotos[$key]
            $hashLocal = Get-Sha256 $file.FullName
            if ($hashLocal -ne $rem.hash) {
                $utcRem = [DateTime]::Parse($rem.ultimaModificacionUtc, [System.Globalization.CultureInfo]::InvariantCulture, [System.Globalization.DateTimeStyles]::AdjustToUniversal)
                if ($file.LastWriteTimeUtc -gt $utcRem.AddSeconds(2)) {
                    $subir = $true
                }
            }
        }

        if ($subir) {
            try {
                $mp = New-Object System.Net.Http.MultipartFormDataContent
                $mp.Add((New-Object System.Net.Http.StringContent($rel)), "rutaRelativa")
                $mp.Add((New-Object System.Net.Http.StringContent($file.LastWriteTimeUtc.ToString("o"))), "ultimaModificacionUtc")
                $fs = [System.IO.File]::OpenRead($file.FullName)
                try {
                    $sc = New-Object System.Net.Http.StreamContent($fs)
                    $mp.Add($sc, "archivo", $file.Name)
                    $resp = $client.PostAsync("${UrlBase}?accion=sync_subir", $mp).GetAwaiter().GetResult()
                    $body = $resp.Content.ReadAsStringAsync().GetAwaiter().GetResult()
                    $resp.EnsureSuccessStatusCode() | Out-Null
                    $jsonRes = $body | ConvertFrom-Json
                    if (-not $jsonRes.ok) {
                        throw $jsonRes.mensaje
                    }
                    $subidos++
                    Write-Log "Subido: $rel"
                } finally {
                    $fs.Dispose()
                    $mp.Dispose()
                }
            } catch {
                Write-Log "WARN al subir '$rel': $($_.Exception.Message)"
            }
        }
    }

    # Descargar archivos nuevos o mas recientes del servidor web hacia local
    $descargados = 0
    foreach ($rem in $manifest.archivos) {
        $rel = $rem.rutaRelativa
        $key = $rel.ToLowerInvariant()
        $destLocal = Join-Path $RutaLocal ($rel.Replace('/', '\'))
        $descargar = $false

        if (-not $localesVistos.ContainsKey($key)) {
            $descargar = $true
        } else {
            $loc = $localesVistos[$key]
            $hashLocal = Get-Sha256 $loc.FullName
            if ($hashLocal -ne $rem.hash) {
                $utcRem = [DateTime]::Parse($rem.ultimaModificacionUtc, [System.Globalization.CultureInfo]::InvariantCulture, [System.Globalization.DateTimeStyles]::AdjustToUniversal)
                if ($utcRem -gt $loc.LastWriteTimeUtc.AddSeconds(2)) {
                    $descargar = $true
                }
            }
        }

        if ($descargar) {
            try {
                $dirPadre = Split-Path -Path $destLocal -Parent
                if (-not (Test-Path -LiteralPath $dirPadre)) {
                    New-Item -ItemType Directory -Path $dirPadre -Force | Out-Null
                }
                $enc = [Uri]::EscapeDataString($rel)
                $bytes = $client.GetByteArrayAsync("${UrlBase}?accion=sync_descargar&ruta=$enc").GetAwaiter().GetResult()
                [System.IO.File]::WriteAllBytes($destLocal, $bytes)
                $utcRem = [DateTime]::Parse($rem.ultimaModificacionUtc, [System.Globalization.CultureInfo]::InvariantCulture, [System.Globalization.DateTimeStyles]::AdjustToUniversal)
                [System.IO.File]::SetLastWriteTimeUtc($destLocal, $utcRem)
                $descargados++
                Write-Log "Descargado: $rel"
            } catch {
                Write-Log "WARN al descargar '$rel': $($_.Exception.Message)"
            }
        }
    }

    Write-Log "Fin de ciclo. Subidos: $subidos | Descargados: $descargados"
} catch {
    Write-Log "ERROR: $($_.Exception.Message)"
} finally {
    $client.Dispose()
    try { $mutex.ReleaseMutex() | Out-Null } catch {}
    $mutex.Dispose()
}
