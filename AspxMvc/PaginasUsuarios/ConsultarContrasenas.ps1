<#
.SYNOPSIS
Consulta las contrasenas de usuarios junto con su perfil, sin modificar datos.
.DESCRIPTION
Usa la conexion de Web.config y el cifrado existente del sistema.
Ejecutar localmente con una cuenta autorizada para consultar la base de datos.
Los resultados se muestran en consola; no se guardan en archivos.
.EXAMPLE
.\ConsultarContrasenas.ps1
.EXAMPLE
.\ConsultarContrasenas.ps1 -PerfilId 4 -SoloActivos
.EXAMPLE
.\ConsultarContrasenas.ps1 -Usuario COORDINACIONANALISIS
#>
[CmdletBinding()]
param(
    [ValidateRange(0, [int]::MaxValue)]
    [int]$PerfilId = 0,
    [string]$Usuario = '',
    [switch]$SoloActivos,
    [string]$Configuracion = (Join-Path $PSScriptRoot '..\Web.config')
)

$ErrorActionPreference = 'Stop'
$conexion = $null
$comando = $null
$lector = $null
$etapa = 'leer la configuracion local'

function Convertir-Contrasena {
    param([string]$Cifrado, [string]$Clave)

    $md5 = [System.Security.Cryptography.MD5]::Create()
    $des = [System.Security.Cryptography.TripleDES]::Create()
    $transformacion = $null
    try {
        # Replica CrearDES: MD5 sobre UTF-16, TripleDES CBC, IV cero y PKCS7.
        $des.Key = $md5.ComputeHash([System.Text.Encoding]::Unicode.GetBytes($Clave))
        $des.IV = New-Object byte[] ($des.BlockSize / 8)
        $transformacion = $des.CreateDecryptor()
        $bytes = [Convert]::FromBase64String($Cifrado)
        $texto = $transformacion.TransformFinalBlock($bytes, 0, $bytes.Length)
        return [System.Text.Encoding]::Unicode.GetString($texto)
    }
    finally {
        if ($null -ne $transformacion) { $transformacion.Dispose() }
        $des.Dispose()
        $md5.Dispose()
    }
}

try {
    [xml]$config = Get-Content -LiteralPath $Configuracion -Raw
    $entrada = @($config.configuration.connectionStrings.add) |
        Where-Object { $_.name -eq 'DB_9AE444_facturacionAvConnectionString' } |
        Select-Object -First 1
    if ($null -eq $entrada -or [string]::IsNullOrWhiteSpace($entrada.connectionString)) {
        throw 'No se encontro la conexion requerida.'
    }

    # Lee la clave que ya usa la aplicacion, sin duplicarla ni mostrarla.
    $origen = Get-Content -LiteralPath (Join-Path $PSScriptRoot '..\Clases\Administracion.cs') -Raw
    $coincidencia = [regex]::Match($origen, 'EncriptarCadenaDeCaracteres\(pass,\s*"([^"\r\n]+)"\)')
    if (-not $coincidencia.Success) { throw 'No se pudo identificar el cifrado del sistema.' }
    $clave = $coincidencia.Groups[1].Value

    $etapa = 'consultar los usuarios'
    $conexion = New-Object System.Data.SqlClient.SqlConnection ([string]$entrada.connectionString)
    $comando = $conexion.CreateCommand()
    $comando.CommandText = @'
SELECT U.usu_secuencial, U.usu_userName, U.usu_nombre, U.tipoUsuario,
       T.descripcion AS Perfil, U.usu_estado, U.usu_usuPassword
FROM Usuario AS U
LEFT JOIN USUARIOTIPO AS T ON T.idTipoUsuario = U.tipoUsuario
WHERE (@PerfilId = 0 OR U.tipoUsuario = @PerfilId)
  AND (@Usuario = '' OR U.usu_userName = @Usuario)
  AND (@SoloActivos = 0 OR U.usu_estado = 'A')
ORDER BY T.descripcion, U.usu_userName, U.usu_secuencial;
'@
    [void]$comando.Parameters.Add('@PerfilId', [System.Data.SqlDbType]::Int)
    $comando.Parameters['@PerfilId'].Value = $PerfilId
    [void]$comando.Parameters.Add('@Usuario', [System.Data.SqlDbType]::NVarChar, -1)
    $comando.Parameters['@Usuario'].Value = $Usuario.Trim()
    [void]$comando.Parameters.Add('@SoloActivos', [System.Data.SqlDbType]::Bit)
    $comando.Parameters['@SoloActivos'].Value = [bool]$SoloActivos
    $conexion.Open()
    $lector = $comando.ExecuteReader()
    $resultados = New-Object 'System.Collections.Generic.List[object]'
    while ($lector.Read()) {
        $cifrado = [string]$lector['usu_usuPassword']
        $contrasena = '[Sin contrasena registrada]'
        if (-not [string]::IsNullOrEmpty($cifrado)) {
            try { $contrasena = Convertir-Contrasena -Cifrado $cifrado -Clave $clave }
            catch { $contrasena = '[No se pudo descifrar este registro]' }
        }
        $resultados.Add([pscustomobject]@{
            IdUsuario = $lector['usu_secuencial']
            Usuario = [string]$lector['usu_userName']
            Nombre = [string]$lector['usu_nombre']
            PerfilId = $lector['tipoUsuario']
            Perfil = [string]$lector['Perfil']
            Estado = [string]$lector['usu_estado']
            Contrasena = $contrasena
        })
    }
    if ($resultados.Count -eq 0) { Write-Warning 'No hay usuarios con esos filtros.' }
    $resultados
}
catch {
    # Evita incluir credenciales o cadenas de conexion en mensajes de error.
    throw "No fue posible $etapa. Revise los archivos locales, el acceso SQL y los permisos de lectura."
}
finally {
    if ($null -ne $lector) { $lector.Dispose() }
    if ($null -ne $comando) { $comando.Dispose() }
    if ($null -ne $conexion) { $conexion.Dispose() }
    $clave = $null
    $contrasena = $null
    $cifrado = $null
}
