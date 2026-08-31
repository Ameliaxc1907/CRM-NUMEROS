namespace ApiTramites.Models;

public sealed record ResultadoDocumentoPublico(
    bool Encontrado,
    bool Descargado,
    string NumeroDocumento,
    string? RutaPdf = null,
    string? Mensaje = null,
    string? DetalleFila = null);
