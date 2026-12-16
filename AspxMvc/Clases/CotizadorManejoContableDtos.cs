using System;
using System.Collections.Generic;

namespace AspxMvc.Clases
{
    public static class ModalidadesManejoContable
    {
        public const string Integral = "INTEGRAL";
        public const string Supervision = "SUPERVISION";
    }

    [Serializable]
    public sealed class ParametroMcDto
    {
        public int Id { get; set; }
        public string Codigo { get; set; }
        public string Nombre { get; set; }
        public decimal ValorDecimal { get; set; }
        public string ValorTexto { get; set; }
        public string Unidad { get; set; }
        public string Grupo { get; set; }
        public bool PendienteValidacion { get; set; }
        public string Observacion { get; set; }
    }

    [Serializable]
    public sealed class OperacionMcDto
    {
        public int Id { get; set; }
        public string Codigo { get; set; }
        public string Modalidad { get; set; }
        public string Categoria { get; set; }
        public string Nombre { get; set; }
        public decimal? TiempoEstandarMin { get; set; }
        public bool TieneEstandarAprobado { get; set; }
        public bool PendienteAprobacion { get; set; }
        public bool EsAutomatica { get; set; }
        public string CodigoOrigen { get; set; }
        public string Observacion { get; set; }
        public int Orden { get; set; }
    }

    [Serializable]
    public sealed class ServicioAdicionalMcDto
    {
        public int Id { get; set; }
        public string Codigo { get; set; }
        public string Nombre { get; set; }
        public string Periodicidad { get; set; }
        public string TipoCalculo { get; set; }
        public decimal TarifaBase { get; set; }
        public string Observacion { get; set; }
        public int Orden { get; set; }
    }

    [Serializable]
    public sealed class ClienteMcDto
    {
        public int CodCliente { get; set; }
        public string NombreRazonSocial { get; set; }
        public string NumeroIdentificacion { get; set; }
        public string TipoCliente { get; set; }
        public string Correo { get; set; }
        public string Telefono { get; set; }
        public string ActividadEconomica { get; set; }
        public bool EsAgenteRetencion { get; set; }
        public int NumeroEmpleados { get; set; }
    }

    [Serializable]
    public sealed class OperacionCantidadInputDto
    {
        public string CodigoOperacion { get; set; }
        public int CantidadMensual { get; set; }
    }

    [Serializable]
    public sealed class ServicioAdicionalInputDto
    {
        public string CodigoServicio { get; set; }
        public bool Seleccionado { get; set; }
        public string ParametroEntrada { get; set; }
        public int Cantidad { get; set; }
    }

    [Serializable]
    public sealed class CotizacionMcSolicitudDto
    {
        public int? IdCotizacion { get; set; }
        public int IdCliente { get; set; }
        public bool EsClienteRegistrado { get; set; }
        public string NombreCliente { get; set; }
        public string Ruc { get; set; }
        public string Modalidad { get; set; }
        public string TipoEmpresa { get; set; }
        public bool EsAgenteRetencion { get; set; }
        public int NumeroEmpleados { get; set; }
        public int NumeroCuentasBancarias { get; set; }
        public int NumeroSucursales { get; set; }
        public string PeriodoCotizacion { get; set; }
        public string Observaciones { get; set; }
        public decimal? MargenPersonalizado { get; set; }
        public string ClaveIdempotencia { get; set; }
        public List<OperacionCantidadInputDto> Operaciones { get; set; } = new List<OperacionCantidadInputDto>();
        public List<ServicioAdicionalInputDto> ServiciosAdicionales { get; set; } = new List<ServicioAdicionalInputDto>();
    }

    [Serializable]
    public sealed class OperacionCalculadaMcDto
    {
        public string CodigoOperacion { get; set; }
        public string Categoria { get; set; }
        public string Nombre { get; set; }
        public int CantidadMensual { get; set; }
        public decimal? TiempoEstandarMin { get; set; }
        public bool TieneEstandarAprobado { get; set; }
        public bool PendienteAprobacion { get; set; }
        public bool EsAutomatica { get; set; }
        public string CodigoOrigen { get; set; }
        public decimal MinutosTotales { get; set; }
        public decimal HorasTotales { get; set; }
        public decimal PorcentajeTiempo { get; set; }
    }

    [Serializable]
    public sealed class CategoriaResumenMcDto
    {
        public string Categoria { get; set; }
        public decimal HorasMensuales { get; set; }
        public decimal PorcentajeTiempo { get; set; }
        public decimal CostoAsociado { get; set; }
    }

    [Serializable]
    public sealed class ServicioAdicionalCalculadoDto
    {
        public string CodigoServicio { get; set; }
        public string Nombre { get; set; }
        public string Periodicidad { get; set; }
        public string ParametroEntrada { get; set; }
        public int Cantidad { get; set; }
        public decimal ValorUnitario { get; set; }
        public decimal ValorTotal { get; set; }
        public string Observacion { get; set; }
    }

    [Serializable]
    public sealed class CotizacionMcResultadoDto
    {
        public string Modalidad { get; set; }
        public string TipoEmpresa { get; set; }
        public bool EsAgenteRetencion { get; set; }
        public int NumeroSucursales { get; set; }
        public decimal TotalMinutos { get; set; }
        public decimal TotalHoras { get; set; }

        public decimal CostoHoraLaboral { get; set; }
        public decimal CostoHoraFijoVariable { get; set; }
        public decimal CostoOperativoPorHora { get; set; }
        public decimal CostoLaboralTotal { get; set; }
        public decimal CostoFijoVariableTotal { get; set; }
        public decimal CostoOperativo { get; set; }

        public decimal PorcentajeRecargoBienes { get; set; }
        public decimal RecargoBienes { get; set; }
        public decimal PorcentajeRecargoRetencion { get; set; }
        public decimal RecargoRetencion { get; set; }
        public decimal TotalRecargos { get; set; }

        public decimal MargenObjetivo { get; set; }
        public decimal HonorarioMensualSugerido { get; set; }
        public decimal GananciaEstimada { get; set; }
        public decimal MargenReal { get; set; }
        public decimal TarifaImplicitaHora { get; set; }

        public decimal TotalServiciosMensuales { get; set; }
        public decimal TotalServiciosAnuales { get; set; }
        public decimal TotalServiciosPuntuales { get; set; }
        public decimal TotalMensualConAdicionales { get; set; }

        public string DiagnosticoPrecio { get; set; }
        public List<string> Alertas { get; set; } = new List<string>();
        public List<OperacionCalculadaMcDto> Operaciones { get; set; } = new List<OperacionCalculadaMcDto>();
        public List<CategoriaResumenMcDto> Categorias { get; set; } = new List<CategoriaResumenMcDto>();
        public List<ServicioAdicionalCalculadoDto> ServiciosAdicionales { get; set; } = new List<ServicioAdicionalCalculadoDto>();
    }

    [Serializable]
    public sealed class CotizacionMcHistoricoDto
    {
        public int Id { get; set; }
        public string NumCotizacion { get; set; }
        public int? CotizacionServicioSec { get; set; }
        public int? IdCliente { get; set; }
        public bool EsClienteRegistrado { get; set; }
        public string NombreCliente { get; set; }
        public string Ruc { get; set; }
        public string Modalidad { get; set; }
        public string TipoEmpresa { get; set; }
        public bool EsAgenteRetencion { get; set; }
        public int NumeroEmpleados { get; set; }
        public int NumeroCuentasBancarias { get; set; }
        public int NumeroSucursales { get; set; }
        public string PeriodoCotizacion { get; set; }
        public decimal TotalHoras { get; set; }
        public decimal HonorarioMensualSugerido { get; set; }
        public decimal TotalServiciosMensuales { get; set; }
        public decimal TotalServiciosAnuales { get; set; }
        public decimal TotalServiciosPuntuales { get; set; }
        public decimal MargenReal { get; set; }
        public string DiagnosticoPrecio { get; set; }
        public string Estado { get; set; }
        public string UsuarioRegistro { get; set; }
        public DateTime FechaRegistro { get; set; }
    }

    [Serializable]
    public sealed class PermisosMcDto
    {
        public bool PuedeCrear { get; set; }
        public bool PuedeConsultar { get; set; }
        public bool PuedeAdministrarEstandares { get; set; }
        public bool PuedeModificarCostos { get; set; }
        public bool PuedeModificarMargenes { get; set; }
        public bool PuedeVerDesgloseInterno { get; set; }
    }

    [Serializable]
    public sealed class CotizacionMcDetalleGuardadoDto
    {
        public int IdCotizacionMc { get; set; }
        public int? CotizacionServicioSec { get; set; }
        public string NumCotizacion { get; set; }
        public DateTime FechaRegistro { get; set; }
        public string Estado { get; set; }
        public string UsuarioRegistro { get; set; }
        public CotizacionMcSolicitudDto Solicitud { get; set; }
        public CotizacionMcResultadoDto Resultado { get; set; }
    }
}
