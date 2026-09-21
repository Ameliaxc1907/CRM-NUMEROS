namespace ApiTramites.Models;

public sealed record ResultadoHistorialTramite(
    bool LoginCorrecto,
    bool Encontrado,
    string NumeroTramite,
    string? DetalleFila = null,
    string? Mensaje = null)
{
    public DateTime? FechaIngreso { get; init; }

    public string? NumeroContestacion { get; init; }

    public DateTime? FechaNotificacion { get; init; }

    public IReadOnlyList<DocumentoHistorialTramiteDescargado> Documentos { get; init; } =
        Array.Empty<DocumentoHistorialTramiteDescargado>();
}

public sealed record DocumentoHistorialTramiteDescargado(
    string NumeroDocumento,
    string RutaPdf,
    DateTime? FechaNotificacion);
