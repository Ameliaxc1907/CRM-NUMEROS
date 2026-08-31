namespace ApiTramites.Models;

public sealed record ResultadoBusquedaProvidencia(
    bool LoginCorrecto,
    bool Encontrada,
    string NumeroTramite,
    string? NumeroProvidencia = null,
    string? RutaPdf = null,
    DateTime? FechaNotificacion = null,
    string? Mensaje = null)
{
    public IReadOnlyList<DocumentoTramiteDescargado> Documentos { get; init; } =
        Array.Empty<DocumentoTramiteDescargado>();
}

public sealed record DocumentoTramiteDescargado(
    string Tipo,
    string NumeroDocumento,
    string RutaPdf,
    DateTime? FechaNotificacion);
