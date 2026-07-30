using System;
using System.Collections.Generic;

namespace AspxMvc.Models
{
    public class ConfigurarEspacioViewModel
    {
        public ConfigurarEspacioViewModel()
        {
            Colaboradores = new List<ConfigurarEspacioOpcionViewModel>();
            Perfiles = new List<ConfigurarEspacioOpcionViewModel>();
            Areas = new List<string>();
            Contenidos = new List<ConfigurarEspacioContenidoViewModel>();
            Vacaciones = new List<ConfigurarEspacioVacacionViewModel>();
            Solicitudes = new List<ConfigurarEspacioSolicitudViewModel>();
            Cumplimientos = new List<ConfigurarEspacioCumplimientoViewModel>();
        }

        public string SeccionActiva { get; set; }
        public int? FiltroUsuarioId { get; set; }
        public string FiltroEstado { get; set; }
        public string FiltroTipo { get; set; }
        public string FiltroContenidoEstado { get; set; }
        public int TotalContenidosActivos { get; set; }
        public int TotalContenidosArchivados { get; set; }
        public int TotalVacacionesPendientes { get; set; }
        public int TotalSolicitudesPendientes { get; set; }
        public int TotalCumplimientosPendientes { get; set; }
        public IList<ConfigurarEspacioOpcionViewModel> Colaboradores { get; private set; }
        public IList<ConfigurarEspacioOpcionViewModel> Perfiles { get; private set; }
        public IList<string> Areas { get; private set; }
        public IList<ConfigurarEspacioContenidoViewModel> Contenidos { get; private set; }
        public IList<ConfigurarEspacioVacacionViewModel> Vacaciones { get; private set; }
        public IList<ConfigurarEspacioSolicitudViewModel> Solicitudes { get; private set; }
        public IList<ConfigurarEspacioCumplimientoViewModel> Cumplimientos { get; private set; }
    }

    public class ConfigurarEspacioOpcionViewModel
    {
        public int Id { get; set; }
        public string Nombre { get; set; }
        public string Detalle { get; set; }
    }

    public class ConfigurarEspacioContenidoViewModel
    {
        public int Id { get; set; }
        public string Tipo { get; set; }
        public string Categoria { get; set; }
        public string Titulo { get; set; }
        public string Descripcion { get; set; }
        public string Url { get; set; }
        public string ArchivoNombreOriginal { get; set; }
        public long ArchivoTamanoBytes { get; set; }
        public string Area { get; set; }
        public int? TipoUsuarioId { get; set; }
        public int? UsuarioId { get; set; }
        public string Audiencia { get; set; }
        public DateTime? FechaPublicacion { get; set; }
        public DateTime? FechaEvento { get; set; }
        public DateTime? FechaLimite { get; set; }
        public string TipoSeguimiento { get; set; }
        public bool Obligatorio { get; set; }
        public bool Activo { get; set; }
        public int Asignados { get; set; }
        public int Iniciados { get; set; }
        public int Completados { get; set; }

        public bool TieneArchivo
        {
            get { return !string.IsNullOrWhiteSpace(ArchivoNombreOriginal); }
        }
    }

    public class ConfigurarEspacioVacacionViewModel
    {
        public int Id { get; set; }
        public int UsuarioId { get; set; }
        public string Colaborador { get; set; }
        public DateTime FechaInicio { get; set; }
        public DateTime? FechaRetorno { get; set; }
        public decimal Dias { get; set; }
        public decimal Horas { get; set; }
        public string Estado { get; set; }
        public string Observacion { get; set; }
        public string ComentarioRevision { get; set; }
        public string Origen { get; set; }
        public DateTime FechaRegistro { get; set; }
    }

    public class ConfigurarEspacioSolicitudViewModel
    {
        public int Id { get; set; }
        public int UsuarioId { get; set; }
        public string Colaborador { get; set; }
        public string Tipo { get; set; }
        public string Subtipo { get; set; }
        public DateTime FechaInicio { get; set; }
        public DateTime? FechaFin { get; set; }
        public string Detalle { get; set; }
        public string Estado { get; set; }
        public int MinutosSolicitados { get; set; }
        public int MinutosAprobados { get; set; }
        public string ComentarioRevision { get; set; }
        public DateTime FechaRegistro { get; set; }
    }

    public class ConfigurarEspacioCumplimientoViewModel
    {
        public int ContenidoId { get; set; }
        public int UsuarioId { get; set; }
        public string Colaborador { get; set; }
        public string Contenido { get; set; }
        public string TipoContenido { get; set; }
        public string TipoSeguimiento { get; set; }
        public string Estado { get; set; }
        public DateTime? FechaPrimeraApertura { get; set; }
        public DateTime? FechaCumplimiento { get; set; }
        public DateTime? FechaLimite { get; set; }
        public string ComentarioColaborador { get; set; }
        public string ComentarioRevision { get; set; }
    }
}
