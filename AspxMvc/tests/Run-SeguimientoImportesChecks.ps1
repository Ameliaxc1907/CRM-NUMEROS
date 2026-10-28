$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Web
$pagina = [IO.File]::ReadAllText((Join-Path (Split-Path $PSScriptRoot -Parent) 'GestionTributaria/Seguimiento.aspx'))
# Ejecuta los mismos helpers de la vista, sin iniciar la aplicación ni acceder a SQL.
$inicio = $pagina.IndexOf('    protected bool TieneValor(')
$fin = $pagina.IndexOf('    protected bool TieneProvidencia(', $inicio)
if ($inicio -lt 0 -or $fin -le $inicio) { throw 'No se encontraron los helpers de seguimiento.' }
$helpers = $pagina.Substring($inicio, $fin - $inicio)
Add-Type -ReferencedAssemblies System.Web -TypeDefinition (@'
using System;
using System.Collections.Generic;
public class SeguimientoImportesChecks {
'@ + $helpers + @'
public string Aviso(object total, object compensacion, object neto, object revision, object error) {
    return AvisoImportes(total, compensacion, neto, revision, error);
}
}
'@)
$vista = New-Object SeguimientoImportesChecks
$revision = [DateTime]::Now
$vacio = [DBNull]::Value
$checks = 0
function Check($ok, $mensaje) { if (-not $ok) { throw $mensaje }; $script:checks++ }
Check ($vista.Aviso(100,0,100,$revision,$vacio) -eq '') 'Cero confirmado es un dato completo.'
Check ($vista.Aviso(0,0,0,$revision,$vacio) -eq '') 'Todos los importes en cero siguen siendo datos válidos.'
Check ($vista.Aviso($vacio,$vacio,$vacio,$vacio,$vacio) -eq '') 'Una revisión todavía no ejecutada no se presenta como fallo.'
$parcial = [Web.HttpUtility]::HtmlDecode($vista.Aviso(100,$vacio,$null,$revision,$vacio))
Check ($parcial.Contains('Compensación SRI, Neto devuelto') -and -not $parcial.Contains('Valor + intereses')) 'Indica exactamente los dos campos pendientes.'
Check ($parcial.Contains('manualmente en el SRI') -and $parcial.Contains('Detalle')) 'Explica cómo completar los campos pendientes.'
$ninguno = [Web.HttpUtility]::HtmlDecode($vista.Aviso($vacio,$vacio,$vacio,$revision,$vacio))
Check ($ninguno.Contains('Valor + intereses, Compensación SRI, Neto devuelto')) 'Indica los tres campos cuando no se recuperó ninguno.'
$inseguro = $vista.Aviso(100,$vacio,$vacio,$revision,"'><script>alert(1)</script>")
Check (-not $inseguro.Contains('<script>') -and $inseguro.Contains('&lt;script&gt;')) 'Codifica el diagnóstico del SRI y evita inyección HTML.'
Check ($pagina.Contains('dr["valorDeudaCompensada"] == DBNull.Value ? string.Empty') -and -not $pagina.Contains('ID="txtResValorDeudaCompensada" runat="server" Text="0.00"')) 'No convierte compensación desconocida en cero al editar.'
Write-Output "$checks comprobaciones de avisos e importes desconocidos correctas. Sin SQL."
