$enc = [System.Text.Encoding]::GetEncoding(1252)
$aspxPath = 'c:\sistemas\CRM\AspxMvc\GestionTributaria\Oportunidades.aspx'
$content = [System.IO.File]::ReadAllText($aspxPath, $enc)

# Extraer el contenido interno de pnlFormulario (desde <div class="op-form-head"> hasta antes de <div class="op-form-actions">)
$startIdx = $content.IndexOf('<div class="op-form-head"')
$endIdx = $content.IndexOf('<div class="op-form-actions">')

$innerContent = $content.Substring($startIdx, $endIdx - $startIdx)

# Dividir el contenido interno.
# Lo que queremos hacer es reemplazar TODO el interior de pnlFormulario con el nuevo layout de 3 columnas.
# Como el layout usa los MISMO controles ASP.NET, extraeremos los controles clave y los inyectaremos en el nuevo HTML.

# Sin embargo, es más fácil hacer un reemplazo basado en regex de secciones completas, o simplemente 
# leer todo y reemplazar el bloque entero. Pero para mantener todos los campos intactos, voy a leer el archivo ASPX original
# y construiré un nuevo ASPX con el layout que respeta todos los IDs de controles.

