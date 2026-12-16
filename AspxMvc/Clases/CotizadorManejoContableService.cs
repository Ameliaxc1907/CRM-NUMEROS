using System;
using System.Collections.Generic;
using System.Linq;

namespace AspxMvc.Clases
{
    public sealed class CotizadorManejoContableService
    {
        private readonly CotizadorManejoContableRepository _repo;

        public CotizadorManejoContableService() : this(new CotizadorManejoContableRepository()) { }

        public CotizadorManejoContableService(CotizadorManejoContableRepository repo)
        {
            _repo = repo ?? throw new ArgumentNullException(nameof(repo));
        }

        public static PermisosMcDto ObtenerPermisos(int tipoUsuario)
        {
            bool esAdmin = tipoUsuario == AccesoAdministrador.TipoUsuarioAdministrador;
            bool esGerencia = tipoUsuario == AccesoAdministrador.TipoUsuarioGerenciaGeneral;
            bool esContabilidad = tipoUsuario == 6;
            bool esAsistenteContable = tipoUsuario == 16;
            bool esComercial = tipoUsuario == 2 || tipoUsuario == 3;

            return new PermisosMcDto
            {
                PuedeCrear = esAdmin || esGerencia || esComercial || esContabilidad || esAsistenteContable,
                PuedeConsultar = esAdmin || esGerencia || esComercial || esContabilidad || esAsistenteContable,
                PuedeAdministrarEstandares = esAdmin || esGerencia || esContabilidad,
                PuedeModificarCostos = esAdmin || esGerencia || esContabilidad,
                PuedeModificarMargenes = esAdmin || esGerencia || esContabilidad,
                PuedeVerDesgloseInterno = esAdmin || esGerencia || esContabilidad || tipoUsuario == 2 // Coordinador Comercial también puede supervisar rentabilidad; Asesor Comercial (3) solo ve resumen comercial
            };
        }

        public bool TablasInstaladas() => _repo.TablasInstaladas();

        public List<ClienteMcDto> BuscarClientes(string termino) => _repo.BuscarClientes(termino);

        public ClienteMcDto ObtenerClientePorId(int codCliente) => _repo.ObtenerClientePorId(codCliente);

        public List<ParametroMcDto> ObtenerParametros() => _repo.ObtenerParametros();

        public List<OperacionMcDto> ObtenerOperaciones() => _repo.ObtenerOperaciones();

        public List<ServicioAdicionalMcDto> ObtenerServiciosAdicionales() => _repo.ObtenerServiciosAdicionales();

        public CotizacionMcResultadoDto Calcular(CotizacionMcSolicitudDto solicitud, int tipoUsuario)
        {
            var permisos = ObtenerPermisos(tipoUsuario);
            if (!permisos.PuedeModificarMargenes)
                solicitud.MargenPersonalizado = null;

            var parametros = _repo.ObtenerParametros();
            var operaciones = _repo.ObtenerOperaciones();
            var servicios = _repo.ObtenerServiciosAdicionales();
            return CotizadorManejoContableEngine.Calcular(solicitud, parametros, operaciones, servicios);
        }

        public CotizacionMcHistoricoDto Guardar(CotizacionMcSolicitudDto solicitud, int usuarioId, string usuarioNombre, int tipoUsuario)
        {
            var permisos = ObtenerPermisos(tipoUsuario);
            if (!permisos.PuedeCrear)
                throw new UnauthorizedAccessException("No tiene permisos para crear cotizaciones de Manejo Contable.");

            if (solicitud == null) throw new ArgumentNullException(nameof(solicitud));
            if (string.IsNullOrWhiteSpace(solicitud.NombreCliente))
                throw new InvalidOperationException("Debe ingresar o seleccionar el nombre o razón social del cliente.");

            if (solicitud.EsClienteRegistrado && solicitud.IdCliente > 0)
            {
                var clienteDb = _repo.ObtenerClientePorId(solicitud.IdCliente);
                if (clienteDb == null)
                    throw new InvalidOperationException("El cliente seleccionado ya no existe o no está disponible.");

                solicitud.NombreCliente = clienteDb.NombreRazonSocial;
                if (string.IsNullOrWhiteSpace(solicitud.Ruc))
                    solicitud.Ruc = clienteDb.NumeroIdentificacion;
            }
            else
            {
                solicitud.EsClienteRegistrado = false;
                solicitud.IdCliente = 0;
                if (string.IsNullOrWhiteSpace(solicitud.Ruc) || solicitud.Ruc.Trim().Length < 10)
                    throw new InvalidOperationException("Para una cotización sin registro de cliente, debe ingresar un RUC o identificación válida (mínimo 10 caracteres).");
            }

            var resultado = Calcular(solicitud, tipoUsuario);
            return _repo.GuardarCotizacion(solicitud, resultado, usuarioId, usuarioNombre);
        }

        public List<CotizacionMcHistoricoDto> ListarHistorial(int usuarioId, int tipoUsuario)
        {
            var permisos = ObtenerPermisos(tipoUsuario);
            if (!permisos.PuedeConsultar)
                throw new UnauthorizedAccessException("No tiene permisos para consultar cotizaciones.");
            return _repo.ListarCotizaciones(usuarioId, tipoUsuario);
        }

        public Tuple<CotizacionMcSolicitudDto, CotizacionMcResultadoDto> ObtenerSnapshot(int idCotizacion, int tipoUsuario)
        {
            var permisos = ObtenerPermisos(tipoUsuario);
            if (!permisos.PuedeConsultar)
                throw new UnauthorizedAccessException("No tiene permisos para consultar cotizaciones.");
            return _repo.ObtenerCotizacionSnapshot(idCotizacion);
        }

        public CotizacionMcDetalleGuardadoDto ObtenerDetalleGuardadoPorRepositorio(int cotizacionServicioSec, string numCotizacion, int tipoUsuario)
        {
            var permisos = ObtenerPermisos(tipoUsuario);
            if (!permisos.PuedeConsultar && !permisos.PuedeCrear)
                throw new UnauthorizedAccessException("No tiene permisos para consultar cotizaciones.");
            return _repo.ObtenerDetallePorServicioSecONumero(cotizacionServicioSec, numCotizacion);
        }

        public void ActualizarParametro(string codigo, decimal nuevoValor, int usuarioId, string usuarioNombre, int tipoUsuario)
        {
            var permisos = ObtenerPermisos(tipoUsuario);
            bool esMargen = string.Equals(codigo, "MARGEN_OBJETIVO_PCT", StringComparison.OrdinalIgnoreCase);
            if (esMargen && !permisos.PuedeModificarMargenes)
                throw new UnauthorizedAccessException("No tiene permisos para modificar márgenes.");
            if (!esMargen && !permisos.PuedeModificarCostos)
                throw new UnauthorizedAccessException("No tiene permisos para modificar parámetros de costos.");

            if (nuevoValor < 0m)
                throw new InvalidOperationException("El valor del parámetro no puede ser negativo.");
            if (esMargen && nuevoValor >= 1m)
                throw new InvalidOperationException("El margen debe ser menor al 100% (ejemplo: 0.30 para 30%).");

            _repo.ActualizarParametro(codigo, nuevoValor, usuarioId, usuarioNombre);
        }

        public void ActualizarTiempoOperacion(string codigoOperacion, decimal? tiempoMin, bool aprobado, int usuarioId, string usuarioNombre, int tipoUsuario)
        {
            var permisos = ObtenerPermisos(tipoUsuario);
            if (!permisos.PuedeAdministrarEstandares)
                throw new UnauthorizedAccessException("No tiene permisos para administrar tiempos estándar.");

            if (tiempoMin.HasValue && tiempoMin.Value < 0m)
                throw new InvalidOperationException("El tiempo estándar no puede ser negativo.");

            _repo.ActualizarTiempoOperacion(codigoOperacion, tiempoMin, aprobado, usuarioId, usuarioNombre);
        }
    }
}
