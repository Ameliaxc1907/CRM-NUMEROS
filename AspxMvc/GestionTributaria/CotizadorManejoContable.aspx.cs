using System;
using System.Collections.Generic;
using System.Web;
using System.Web.Script.Serialization;
using System.Web.Services;
using System.Web.UI;
using AspxMvc.Clases;

namespace AspxMvc.GestionTributaria
{
    public partial class CotizadorManejoContable : Page
    {
        protected string InitialPayloadJson { get; private set; } = "{}";

        protected void Page_Load(object sender, EventArgs e)
        {
            if (Session["userName"] == null || Session["userId"] == null || Session["tipouser"] == null)
            {
                Response.Redirect("~/PaginasUsuarios/IngresoSistema.aspx", true);
                return;
            }

            int tipoUsuario = ObtenerTipoUsuarioSesion();
            var permisos = CotizadorManejoContableService.ObtenerPermisos(tipoUsuario);
            if (!permisos.PuedeConsultar && !permisos.PuedeCrear)
            {
                Response.Redirect("~/Principal.aspx", true);
                return;
            }

            if (!IsPostBack)
            {
                var servicio = new CotizadorManejoContableService();
                int idCotizacion;
                Tuple<CotizacionMcSolicitudDto, CotizacionMcResultadoDto> snapshot = null;
                if (int.TryParse(Request.QueryString["cotizacionId"], out idCotizacion) && idCotizacion > 0)
                {
                    snapshot = servicio.ObtenerSnapshot(idCotizacion, tipoUsuario);
                }

                var payload = new
                {
                    tablasInstaladas = servicio.TablasInstaladas(),
                    permisos,
                    parametros = servicio.ObtenerParametros(),
                    operaciones = servicio.ObtenerOperaciones(),
                    serviciosAdicionales = servicio.ObtenerServiciosAdicionales(),
                    snapshotSolicitud = snapshot != null ? snapshot.Item1 : null,
                    snapshotResultado = snapshot != null ? FiltrarResultadoPorPermiso(snapshot.Item2, permisos) : null
                };

                InitialPayloadJson = new JavaScriptSerializer().Serialize(payload);
            }
        }

        private static int ObtenerUsuarioIdSesion()
        {
            var sesion = HttpContext.Current != null ? HttpContext.Current.Session : null;
            int id;
            return sesion != null && int.TryParse(Convert.ToString(sesion["userId"]), out id) ? id : 0;
        }

        private static int ObtenerTipoUsuarioSesion()
        {
            var sesion = HttpContext.Current != null ? HttpContext.Current.Session : null;
            int tipo;
            return sesion != null && int.TryParse(Convert.ToString(sesion["tipouser"]), out tipo) ? tipo : 0;
        }

        private static string ObtenerUsuarioNombreSesion()
        {
            var sesion = HttpContext.Current != null ? HttpContext.Current.Session : null;
            string nombre = sesion != null ? Convert.ToString(sesion["userName"] ?? sesion["nombreUsuario"] ?? "") : "";
            return string.IsNullOrWhiteSpace(nombre) ? "Usuario #" + ObtenerUsuarioIdSesion() : nombre.Trim();
        }

        private static void ValidarSesionActiva()
        {
            if (ObtenerUsuarioIdSesion() <= 0 || HttpContext.Current.Session["userName"] == null)
                throw new UnauthorizedAccessException("Sesión expirada. Vuelva a iniciar sesión.");
        }

        private static object FiltrarResultadoPorPermiso(CotizacionMcResultadoDto res, PermisosMcDto permisos)
        {
            if (res == null) return null;
            if (permisos.PuedeVerDesgloseInterno)
                return res;

            // Ocultar costos internos y margen real a usuarios sin permiso
            return new
            {
                res.Modalidad,
                res.TipoEmpresa,
                res.EsAgenteRetencion,
                res.NumeroSucursales,
                res.TotalMinutos,
                res.TotalHoras,
                res.HonorarioMensualSugerido,
                res.TotalServiciosMensuales,
                res.TotalServiciosAnuales,
                res.TotalServiciosPuntuales,
                res.TotalMensualConAdicionales,
                res.DiagnosticoPrecio,
                res.Alertas,
                res.Operaciones,
                Categorias = res.Categorias.ConvertAll(c => new { c.Categoria, c.HorasMensuales, c.PorcentajeTiempo }),
                res.ServiciosAdicionales
            };
        }

        [WebMethod(EnableSession = true)]
        public static object BuscarClientes(string termino)
        {
            ValidarSesionActiva();
            var servicio = new CotizadorManejoContableService();
            return new { ok = true, clientes = servicio.BuscarClientes(termino) };
        }

        [WebMethod(EnableSession = true)]
        public static object CalcularCotizacion(CotizacionMcSolicitudDto solicitud)
        {
            ValidarSesionActiva();
            int tipoUsuario = ObtenerTipoUsuarioSesion();
            var permisos = CotizadorManejoContableService.ObtenerPermisos(tipoUsuario);
            var servicio = new CotizadorManejoContableService();
            var resultado = servicio.Calcular(solicitud ?? new CotizacionMcSolicitudDto(), tipoUsuario);
            return new { ok = true, resultado = FiltrarResultadoPorPermiso(resultado, permisos) };
        }

        [WebMethod(EnableSession = true)]
        public static object GuardarCotizacion(CotizacionMcSolicitudDto solicitud)
        {
            ValidarSesionActiva();
            int userId = ObtenerUsuarioIdSesion();
            int tipoUsuario = ObtenerTipoUsuarioSesion();
            string userName = ObtenerUsuarioNombreSesion();

            var servicio = new CotizadorManejoContableService();
            var guardado = servicio.Guardar(solicitud, userId, userName, tipoUsuario);
            return new { ok = true, cotizacion = guardado };
        }

        [WebMethod(EnableSession = true)]
        public static object ListarHistorial()
        {
            ValidarSesionActiva();
            int userId = ObtenerUsuarioIdSesion();
            int tipoUsuario = ObtenerTipoUsuarioSesion();
            var servicio = new CotizadorManejoContableService();
            return new { ok = true, historial = servicio.ListarHistorial(userId, tipoUsuario) };
        }

        [WebMethod(EnableSession = true)]
        public static object ObtenerCotizacionSnapshot(int idCotizacion)
        {
            ValidarSesionActiva();
            int tipoUsuario = ObtenerTipoUsuarioSesion();
            var permisos = CotizadorManejoContableService.ObtenerPermisos(tipoUsuario);
            var servicio = new CotizadorManejoContableService();
            var snap = servicio.ObtenerSnapshot(idCotizacion, tipoUsuario);
            if (snap == null)
                return new { ok = false, mensaje = "No se encontró la cotización solicitada." };

            return new
            {
                ok = true,
                solicitud = snap.Item1,
                resultado = FiltrarResultadoPorPermiso(snap.Item2, permisos)
            };
        }

        [WebMethod(EnableSession = true)]
        public static object ActualizarParametro(string codigo, decimal valor)
        {
            ValidarSesionActiva();
            var servicio = new CotizadorManejoContableService();
            servicio.ActualizarParametro(codigo, valor, ObtenerUsuarioIdSesion(), ObtenerUsuarioNombreSesion(), ObtenerTipoUsuarioSesion());
            return new { ok = true, parametros = servicio.ObtenerParametros() };
        }

        [WebMethod(EnableSession = true)]
        public static object ActualizarEstandarOperacion(string codigoOperacion, decimal? tiempoMin, bool aprobado)
        {
            ValidarSesionActiva();
            var servicio = new CotizadorManejoContableService();
            servicio.ActualizarTiempoOperacion(codigoOperacion, tiempoMin, aprobado, ObtenerUsuarioIdSesion(), ObtenerUsuarioNombreSesion(), ObtenerTipoUsuarioSesion());
            return new { ok = true, operaciones = servicio.ObtenerOperaciones() };
        }
    }
}
