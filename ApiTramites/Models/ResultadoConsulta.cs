namespace ApiTramites.Models;

public sealed record ResultadoConsulta(
    bool Exitoso,
    string Estado,
    string? Error = null,
    string EstadoSri = "",
    bool RequiereGestionManual = false,
    DateTime? FechaIngreso = null);
