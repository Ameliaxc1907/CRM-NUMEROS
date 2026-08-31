namespace ApiTramites.Models;

public sealed class DocumentoSri
{
    public string TipoDocumento { get; set; } = string.Empty;
    public string NumeroDocumento { get; set; } = string.Empty;
    public string Identificacion { get; set; } = string.Empty;
    public string RazonSocial { get; set; } = string.Empty;
    public DateTime? FechaNotificacion { get; set; }
    public string Firmante { get; set; } = string.Empty;
    public string RutaPdf { get; set; } = string.Empty;
    public bool CoincideConTramite { get; set; }
    public string TextoPdf { get; set; } = string.Empty;
}
