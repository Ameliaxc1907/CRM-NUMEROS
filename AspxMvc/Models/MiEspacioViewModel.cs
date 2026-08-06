using System;
using System.Collections.Generic;

namespace AspxMvc.Models
{
    public class MiEspacioViewModel
    {
        public MiEspacioViewModel()
        {
            Documentos = new List<MiEspacioContenidoViewModel>();
            Comunicados = new List<MiEspacioContenidoViewModel>();
            Capacitaciones = new List<MiEspacioContenidoViewModel>();
            Eventos = new List<MiEspacioContenidoViewModel>();
            Videos = new List<MiEspacioContenidoViewModel>();
            Evaluaciones = new List<MiEspacioContenidoViewModel>();
            Certificados = new List<MiEspacioContenidoViewModel>();
            AccionesPendientes = new List<MiEspacioContenidoViewModel>();
            Vacaciones = new List<MiEspacioVacacionViewModel>();
            Solicitudes = new List<MiEspacioSolicitudViewModel>();
        }

        public int UsuarioId { get; set; }
        public int? TipoUsuarioId { get; set; }
        public string NombreCompleto { get; set; }
        public string Iniciales { get; set; }
        public string NombreUsuario { get; set; }
        public string Perfil { get; set; }
        public string Area { get; set; }
        public string Cargo { get; set; }
        public string JefeInmediato { get; set; }
        public string CorreoCorporativo { get; set; }
        public string CorreoPersonal { get; set; }
        public string Telefono { get; set; }
        public string Celular { get; set; }
        public string TipoContrato { get; set; }
        public string EstadoPersonal { get; set; }
        public DateTime? FechaIngreso { get; set; }
        public string Antiguedad { get; set; }
        public bool TieneFotoPerfil { get; set; }
        public DateTime? FotoPerfilActualizada { get; set; }

        public DateTime? PeriodoVacacionesInicio { get; set; }
        public DateTime? PeriodoVacacionesFin { get; set; }
        public decimal DiasVacacionesGenerados { get; set; }
        public decimal DiasVacacionesTomados { get; set; }
        public decimal DiasVacacionesPendientes { get; set; }
        public decimal SaldoVacaciones { get; set; }
        public int SolicitudesPendientes { get; set; }

        public IList<MiEspacioContenidoViewModel> Documentos { get; private set; }
        public IList<MiEspacioContenidoViewModel> Comunicados { get; private set; }
        public IList<MiEspacioContenidoViewModel> Capacitaciones { get; private set; }
        public IList<MiEspacioContenidoViewModel> Eventos { get; private set; }
        public IList<MiEspacioContenidoViewModel> Videos { get; private set; }
        public IList<MiEspacioContenidoViewModel> Evaluaciones { get; private set; }
        public IList<MiEspacioContenidoViewModel> Certificados { get; private set; }
        public IList<MiEspacioContenidoViewModel> AccionesPendientes { get; private set; }
        public IList<MiEspacioVacacionViewModel> Vacaciones { get; private set; }
        public IList<MiEspacioSolicitudViewModel> Solicitudes { get; private set; }
    }

    public class MiEspacioContenidoViewModel
    {
        public int Id { get; set; }
        public string Tipo { get; set; }
        public string Categoria { get; set; }
        public string Titulo { get; set; }
        public string Descripcion { get; set; }
        public string Url { get; set; }
        public string ArchivoNombreOriginal { get; set; }
        public long ArchivoTamanoBytes { get; set; }
        public DateTime? Fecha { get; set; }
        public DateTime? FechaLimite { get; set; }
        public string TipoSeguimiento { get; set; }
        public string EstadoProgreso { get; set; }
        public DateTime? FechaCumplimiento { get; set; }
        public bool Obligatorio { get; set; }
        public bool Disponible { get; set; }

        public bool TieneArchivo
        {
            get { return !string.IsNullOrWhiteSpace(ArchivoNombreOriginal); }
        }

        public bool TieneSeguimiento
        {
            get
            {
                return !string.IsNullOrWhiteSpace(TipoSeguimiento)
                       && !string.Equals(TipoSeguimiento, "NINGUNO", StringComparison.OrdinalIgnoreCase);
            }
        }

        public bool EstaCompletado
        {
            get
            {
                return string.Equals(EstadoProgreso, "COMPLETADO", StringComparison.OrdinalIgnoreCase);
            }
        }

        public bool PuedeConfirmar
        {
            get
            {
                if (!TieneSeguimiento
                    || EstaCompletado
                    || string.Equals(EstadoProgreso, "PENDIENTE_REVISION", StringComparison.OrdinalIgnoreCase))
                    return false;

                return string.Equals(TipoSeguimiento, "CONFIRMACION", StringComparison.OrdinalIgnoreCase)
                       || string.Equals(TipoSeguimiento, "REVISION", StringComparison.OrdinalIgnoreCase);
            }
        }
    }

    public class MiEspacioVacacionViewModel
    {
        public int Id { get; set; }
        public DateTime FechaInicio { get; set; }
        public DateTime? FechaRetorno { get; set; }
        public decimal Dias { get; set; }
        public decimal Horas { get; set; }
        public string Estado { get; set; }
        public string Observacion { get; set; }
    }

    public class MiEspacioSolicitudViewModel
    {
        public int Id { get; set; }
        public string Tipo { get; set; }
        public string Detalle { get; set; }
        public DateTime Fecha { get; set; }
        public DateTime? FechaFin { get; set; }
        public string Estado { get; set; }
        public string Origen { get; set; }
    }
}
