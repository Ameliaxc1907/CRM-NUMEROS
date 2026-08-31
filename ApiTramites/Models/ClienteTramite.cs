namespace ApiTramites.Models;

public sealed class ClienteTramite
{
    public int FilaOrigen { get; set; }
    public string Proceso { get; set; } = string.Empty;
    public string Cliente { get; set; } = string.Empty;
    public string TipoTramite { get; set; } = string.Empty;
    public string Detalle { get; set; } = string.Empty;
    public string NumeroTramite { get; set; } = string.Empty;
    public string ProvidenciaNumero { get; set; } = string.Empty;
    public DateTime? FechaLimite { get; set; }
    public string EstadoAnterior { get; set; } = string.Empty;
    public string EstadoActual { get; set; } = string.Empty;
    public string EstadoSri { get; set; } = string.Empty;
    public DateTime? FechaConsulta { get; set; }
    public bool Cambio { get; set; }
    public bool ActivoConsulta { get; set; } = true;
    public bool RequiereGestionManual { get; set; }
    public bool ProvidenciaDescargada { get; set; }
    public string RutaProvidenciaPdf { get; set; } = string.Empty;
    public DateTime? FechaNotificacionProvidencia { get; set; }
    public string Error { get; set; } = string.Empty;
}
