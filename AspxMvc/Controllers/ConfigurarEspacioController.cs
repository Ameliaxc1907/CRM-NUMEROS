using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using System.Linq;
using System.Web.Mvc;
using AspxMvc.Clases;
using AspxMvc.Models;

namespace AspxMvc.Controllers
{
    public class ConfigurarEspacioController : Controller
    {
        private const string SessionKey = "userId";

        private static readonly HashSet<string> TiposContenido = new HashSet<string>(
            new[]
            {
                "DOCUMENTO", "COMUNICADO", "CAPACITACION", "CURSO",
                "EVENTO", "VIDEO", "EVALUACION", "CERTIFICADO"
            },
            StringComparer.OrdinalIgnoreCase);

        private static readonly HashSet<string> TiposSeguimiento = new HashSet<string>(
            new[] { "NINGUNO", "APERTURA", "CONFIRMACION", "REVISION" },
            StringComparer.OrdinalIgnoreCase);

        [HttpGet]
        public ActionResult Index(string seccion, int? usuarioId, string estado, string tipo)
        {
            int administradorId;
            ActionResult acceso = ValidarAcceso(out administradorId);
            if (acceso != null)
                return acceso;

            ConfigurarEspacioViewModel modelo = new ConfigurarEspacioViewModel
            {
                SeccionActiva = NormalizarSeccion(seccion),
                FiltroUsuarioId = usuarioId,
                FiltroEstado = (estado ?? string.Empty).Trim().ToUpperInvariant(),
                FiltroTipo = (tipo ?? string.Empty).Trim().ToUpperInvariant()
            };

            try
            {
                bool disponible = ConfigurarEspacio_DataAccess.EstructuraDisponible();
                ViewBag.EstructuraDisponible = disponible;
                ViewBag.MensajeExito = TempData["ConfigurarEspacioExito"];
                ViewBag.MensajeError = TempData["ConfigurarEspacioError"];

                if (!disponible)
                    return View(modelo);

                CargarCatalogos(modelo);
                CargarContenido(modelo, ConfigurarEspacio_DataAccess.ObtenerContenidos(modelo.FiltroTipo, usuarioId));
                CargarVacaciones(modelo, ConfigurarEspacio_DataAccess.ObtenerVacaciones(usuarioId, modelo.FiltroEstado));
                CargarSolicitudes(modelo, ConfigurarEspacio_DataAccess.ObtenerSolicitudes(usuarioId, modelo.FiltroEstado, modelo.FiltroTipo));
                CargarCumplimientos(modelo, ConfigurarEspacio_DataAccess.ObtenerCumplimientos(usuarioId, modelo.FiltroEstado, modelo.FiltroTipo));

                modelo.TotalContenidosActivos = modelo.Contenidos.Count(item => item.Activo);
                modelo.TotalVacacionesPendientes = modelo.Vacaciones.Count(
                    item => string.Equals(item.Estado, "PENDIENTE", StringComparison.OrdinalIgnoreCase));
                modelo.TotalSolicitudesPendientes = modelo.Solicitudes.Count(
                    item => string.Equals(item.Estado, "PENDIENTE", StringComparison.OrdinalIgnoreCase));
                modelo.TotalCumplimientosPendientes = modelo.Cumplimientos.Count(
                    item => string.Equals(item.Estado, "PENDIENTE", StringComparison.OrdinalIgnoreCase)
                            || string.Equals(item.Estado, "EN_PROGRESO", StringComparison.OrdinalIgnoreCase)
                            || string.Equals(item.Estado, "PENDIENTE_REVISION", StringComparison.OrdinalIgnoreCase));

                return View(modelo);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine("Error al cargar Configurar Espacio: " + ex);
                ViewBag.EstructuraDisponible = false;
                ViewBag.MensajeError = "No fue posible cargar la consola. Verifica que la migración de Configurar Espacio esté aplicada.";
                return View(modelo);
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult GuardarContenido(
            int? idContenido,
            string tipoContenido,
            string categoria,
            string titulo,
            string descripcion,
            string url,
            string ambito,
            string area,
            int? tipoUsuarioId,
            int? usuarioId,
            DateTime? fechaPublicacion,
            DateTime? fechaEvento,
            DateTime? fechaLimite,
            string tipoSeguimiento,
            bool? obligatorio)
        {
            int administradorId;
            ActionResult acceso = ValidarAcceso(out administradorId);
            if (acceso != null)
                return acceso;

            string tipo = (tipoContenido ?? string.Empty).Trim().ToUpperInvariant();
            string seguimiento = (tipoSeguimiento ?? "NINGUNO").Trim().ToUpperInvariant();
            string tituloLimpio = (titulo ?? string.Empty).Trim();
            string urlLimpia = (url ?? string.Empty).Trim();

            if (!TiposContenido.Contains(tipo))
                return VolverConError("Selecciona un tipo de contenido válido.", "contenidos");
            if (!TiposSeguimiento.Contains(seguimiento))
                return VolverConError("Selecciona una forma de seguimiento válida.", "contenidos");
            if (tituloLimpio.Length < 3 || tituloLimpio.Length > 180)
                return VolverConError("El título debe tener entre 3 y 180 caracteres.", "contenidos");
            if (!UrlPermitida(urlLimpia))
                return VolverConError("La URL debe ser web (http/https) o una ruta interna que comience por ~/ o /.", "contenidos");

            string ambitoNormalizado = (ambito ?? "GLOBAL").Trim().ToUpperInvariant();
            string areaDestino = null;
            int? perfilDestino = null;
            int? usuarioDestino = null;
            switch (ambitoNormalizado)
            {
                case "AREA":
                    areaDestino = (area ?? string.Empty).Trim();
                    if (string.IsNullOrWhiteSpace(areaDestino))
                        return VolverConError("Selecciona el área que recibirá el contenido.", "contenidos");
                    break;
                case "PERFIL":
                    if (!tipoUsuarioId.HasValue || tipoUsuarioId.Value <= 0)
                        return VolverConError("Selecciona el perfil que recibirá el contenido.", "contenidos");
                    perfilDestino = tipoUsuarioId;
                    break;
                case "USUARIO":
                    if (!usuarioId.HasValue || usuarioId.Value <= 0)
                        return VolverConError("Selecciona el colaborador que recibirá el contenido.", "contenidos");
                    usuarioDestino = usuarioId;
                    break;
                case "GLOBAL":
                    break;
                default:
                    return VolverConError("Selecciona una audiencia válida.", "contenidos");
            }

            if (fechaLimite.HasValue && fechaPublicacion.HasValue && fechaLimite.Value < fechaPublicacion.Value)
                return VolverConError("La fecha límite no puede ser anterior a la publicación.", "contenidos");

            try
            {
                ConfigurarEspacio_DataAccess.GuardarContenido(
                    idContenido,
                    tipo,
                    Limitar(categoria, 100),
                    tituloLimpio,
                    Limitar(descripcion, 1000),
                    Limitar(urlLimpia, 700),
                    areaDestino,
                    perfilDestino,
                    usuarioDestino,
                    fechaPublicacion ?? DateTime.Now,
                    fechaEvento,
                    fechaLimite,
                    seguimiento,
                    obligatorio ?? false,
                    administradorId);

                TempData["ConfigurarEspacioExito"] = idContenido.HasValue
                    ? "El contenido se actualizó correctamente."
                    : "El contenido se publicó correctamente.";
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine("Error al guardar contenido de Mi Espacio: " + ex);
                TempData["ConfigurarEspacioError"] = "No fue posible guardar el contenido.";
            }

            return RedirectToAction("Index", new { seccion = "contenidos" });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult CambiarEstadoContenido(int idContenido, bool activo)
        {
            int administradorId;
            ActionResult acceso = ValidarAcceso(out administradorId);
            if (acceso != null)
                return acceso;

            try
            {
                ConfigurarEspacio_DataAccess.CambiarEstadoContenido(idContenido, activo, administradorId);
                TempData["ConfigurarEspacioExito"] = activo
                    ? "El contenido volvió a estar visible."
                    : "El contenido se archivó sin eliminar su historial.";
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine("Error al cambiar contenido de Mi Espacio: " + ex);
                TempData["ConfigurarEspacioError"] = "No fue posible cambiar el estado del contenido.";
            }

            return RedirectToAction("Index", new { seccion = "contenidos" });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult ActualizarVacacion(
            int idVacacion,
            DateTime? fechaInicio,
            DateTime? fechaRetorno,
            string dias,
            string horas,
            string estado,
            string comentarioRevision,
            int? usuarioFiltro)
        {
            int administradorId;
            ActionResult acceso = ValidarAcceso(out administradorId);
            if (acceso != null)
                return acceso;

            string estadoNormalizado = (estado ?? string.Empty).Trim().ToUpperInvariant();
            if (!new[] { "PENDIENTE", "APROBADA", "RECHAZADA", "ANULADA" }.Contains(estadoNormalizado))
                return VolverConError("Selecciona un estado válido para las vacaciones.", "vacaciones");
            if (!fechaInicio.HasValue || !fechaRetorno.HasValue || fechaRetorno.Value.Date < fechaInicio.Value.Date)
                return VolverConError("Revisa las fechas de inicio y retorno.", "vacaciones");
            if (estadoNormalizado == "RECHAZADA" && string.IsNullOrWhiteSpace(comentarioRevision))
                return VolverConError("Indica el motivo del rechazo de vacaciones.", "vacaciones");

            decimal diasValor = Math.Max(0m, DecimalFormulario(dias));
            decimal horasValor = Math.Max(0m, DecimalFormulario(horas));
            if (diasValor <= 0m && horasValor <= 0m)
                return VolverConError("La vacación debe registrar días u horas.", "vacaciones");

            try
            {
                ConfigurarEspacio_DataAccess.ActualizarVacacion(
                    idVacacion,
                    fechaInicio.Value,
                    fechaRetorno.Value,
                    diasValor,
                    horasValor,
                    estadoNormalizado,
                    Limitar(comentarioRevision, 600),
                    administradorId);
                TempData["ConfigurarEspacioExito"] = "La solicitud de vacaciones se actualizó.";
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine("Error al actualizar vacaciones: " + ex);
                TempData["ConfigurarEspacioError"] = "No fue posible actualizar las vacaciones.";
            }

            return RedirectToAction("Index", new { seccion = "vacaciones", usuarioId = usuarioFiltro });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult RevisarSolicitud(
            int idNovedad,
            string estado,
            int? minutosAprobados,
            string comentarioRevision,
            int? usuarioFiltro)
        {
            int administradorId;
            ActionResult acceso = ValidarAcceso(out administradorId);
            if (acceso != null)
                return acceso;

            string estadoNormalizado = (estado ?? string.Empty).Trim().ToUpperInvariant();
            if (estadoNormalizado != "APROBADO" && estadoNormalizado != "RECHAZADO")
                return VolverConError("La solicitud solo puede aprobarse o rechazarse.", "solicitudes");
            if (estadoNormalizado == "RECHAZADO" && string.IsNullOrWhiteSpace(comentarioRevision))
                return VolverConError("Indica el motivo del rechazo.", "solicitudes");

            try
            {
                ConfigurarEspacio_DataAccess.RevisarSolicitud(
                    idNovedad,
                    estadoNormalizado,
                    Math.Max(0, minutosAprobados ?? 0),
                    Limitar(comentarioRevision, 600),
                    administradorId);
                TempData["ConfigurarEspacioExito"] = "La solicitud fue revisada.";
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine("Error al revisar solicitud de Mi Espacio: " + ex);
                TempData["ConfigurarEspacioError"] = ex is InvalidOperationException
                    ? ex.Message
                    : "No fue posible revisar la solicitud.";
            }

            return RedirectToAction("Index", new { seccion = "solicitudes", usuarioId = usuarioFiltro });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult RevisarCumplimiento(
            int contenidoId,
            int usuarioId,
            string estado,
            string comentarioRevision,
            int? usuarioFiltro)
        {
            int administradorId;
            ActionResult acceso = ValidarAcceso(out administradorId);
            if (acceso != null)
                return acceso;

            string estadoNormalizado = (estado ?? string.Empty).Trim().ToUpperInvariant();
            if (estadoNormalizado != "COMPLETADO" && estadoNormalizado != "RECHAZADO")
                return VolverConError("La revisión solo puede aprobarse o devolverse.", "cumplimiento");
            if (estadoNormalizado == "RECHAZADO" && string.IsNullOrWhiteSpace(comentarioRevision))
                return VolverConError("Indica qué debe corregir el colaborador.", "cumplimiento");

            try
            {
                ConfigurarEspacio_DataAccess.RevisarCumplimiento(
                    contenidoId,
                    usuarioId,
                    estadoNormalizado,
                    Limitar(comentarioRevision, 600),
                    administradorId);
                TempData["ConfigurarEspacioExito"] = estadoNormalizado == "COMPLETADO"
                    ? "El cumplimiento quedó aprobado."
                    : "La acción fue devuelta al colaborador.";
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine("Error al revisar cumplimiento: " + ex);
                TempData["ConfigurarEspacioError"] = ex is InvalidOperationException
                    ? ex.Message
                    : "No fue posible revisar el cumplimiento.";
            }

            return RedirectToAction("Index", new { seccion = "cumplimiento", usuarioId = usuarioFiltro });
        }

        private ActionResult ValidarAcceso(out int usuarioId)
        {
            usuarioId = 0;
            if (Session[SessionKey] == null
                || !int.TryParse(Convert.ToString(Session[SessionKey]), out usuarioId)
                || usuarioId <= 0)
            {
                return Redirect("~/PaginasUsuarios/IngresoSistema.aspx");
            }

            string modulo = Convert.ToString(Session["modulo"] ?? string.Empty).Trim().ToUpperInvariant();
            bool autorizado = modulo == "ADMINISRTADOR"
                              || modulo == "ADMINISTRATIVO"
                              || modulo == "RRHH"
                              || modulo == "RECURSOS HUMANOS"
                              || modulo == "TALENTO HUMANO";
            return autorizado ? null : RedirectToAction("Index", "Home");
        }

        private static void CargarCatalogos(ConfigurarEspacioViewModel modelo)
        {
            foreach (DataRow fila in ConfigurarEspacio_DataAccess.ObtenerColaboradores().Rows)
            {
                modelo.Colaboradores.Add(new ConfigurarEspacioOpcionViewModel
                {
                    Id = Entero(fila, "Id"),
                    Nombre = Texto(fila, "Nombre", "Colaborador"),
                    Detalle = Texto(fila, "Detalle", string.Empty)
                });
            }

            foreach (DataRow fila in ConfigurarEspacio_DataAccess.ObtenerPerfiles().Rows)
            {
                modelo.Perfiles.Add(new ConfigurarEspacioOpcionViewModel
                {
                    Id = Entero(fila, "Id"),
                    Nombre = Texto(fila, "Nombre", "Perfil")
                });
            }

            foreach (DataRow fila in ConfigurarEspacio_DataAccess.ObtenerAreas().Rows)
            {
                string area = Texto(fila, "Area", string.Empty);
                if (!string.IsNullOrWhiteSpace(area))
                    modelo.Areas.Add(area);
            }
        }

        private static void CargarContenido(ConfigurarEspacioViewModel modelo, DataTable tabla)
        {
            foreach (DataRow fila in tabla.Rows)
            {
                modelo.Contenidos.Add(new ConfigurarEspacioContenidoViewModel
                {
                    Id = Entero(fila, "IdContenido"),
                    Tipo = Texto(fila, "TipoContenido", string.Empty),
                    Categoria = Texto(fila, "Categoria", string.Empty),
                    Titulo = Texto(fila, "Titulo", "Contenido"),
                    Descripcion = Texto(fila, "Descripcion", string.Empty),
                    Url = Texto(fila, "Url", string.Empty),
                    Area = Texto(fila, "Area", string.Empty),
                    TipoUsuarioId = EnteroNullable(fila, "TipoUsuarioId"),
                    UsuarioId = EnteroNullable(fila, "UsuarioId"),
                    Audiencia = Texto(fila, "Audiencia", "Toda la empresa"),
                    FechaPublicacion = FechaNullable(fila, "FechaPublicacion"),
                    FechaEvento = FechaNullable(fila, "FechaEvento"),
                    FechaLimite = FechaNullable(fila, "FechaLimite"),
                    TipoSeguimiento = Texto(fila, "TipoSeguimiento", "NINGUNO"),
                    Obligatorio = Booleano(fila, "Obligatorio"),
                    Activo = Booleano(fila, "Activo"),
                    Asignados = Entero(fila, "Asignados"),
                    Iniciados = Entero(fila, "Iniciados"),
                    Completados = Entero(fila, "Completados")
                });
            }
        }

        private static void CargarVacaciones(ConfigurarEspacioViewModel modelo, DataTable tabla)
        {
            foreach (DataRow fila in tabla.Rows)
            {
                DateTime? fechaInicio = FechaNullable(fila, "FechaInicio");
                if (!fechaInicio.HasValue)
                    continue;

                modelo.Vacaciones.Add(new ConfigurarEspacioVacacionViewModel
                {
                    Id = Entero(fila, "IdVacacion"),
                    UsuarioId = Entero(fila, "UsuarioId"),
                    Colaborador = Texto(fila, "Colaborador", "Colaborador"),
                    FechaInicio = fechaInicio.Value,
                    FechaRetorno = FechaNullable(fila, "FechaRetorno"),
                    Dias = Decimal(fila, "DiasSolicitados"),
                    Horas = Decimal(fila, "HorasSolicitadas"),
                    Estado = Texto(fila, "EstadoSolicitud", "APROBADA"),
                    Observacion = Texto(fila, "Observacion", string.Empty),
                    ComentarioRevision = Texto(fila, "ComentarioRevision", string.Empty),
                    Origen = Texto(fila, "Origen", "ADMINISTRATIVO"),
                    FechaRegistro = FechaNullable(fila, "FechaRegistro") ?? fechaInicio.Value
                });
            }
        }

        private static void CargarSolicitudes(ConfigurarEspacioViewModel modelo, DataTable tabla)
        {
            foreach (DataRow fila in tabla.Rows)
            {
                modelo.Solicitudes.Add(new ConfigurarEspacioSolicitudViewModel
                {
                    Id = Entero(fila, "IdNovedad"),
                    UsuarioId = Entero(fila, "UsuarioId"),
                    Colaborador = Texto(fila, "Colaborador", "Colaborador"),
                    Tipo = Texto(fila, "TipoNovedad", "SOLICITUD"),
                    Subtipo = Texto(fila, "SubTipo", string.Empty),
                    FechaInicio = FechaNullable(fila, "FechaInicio") ?? DateTime.Today,
                    FechaFin = FechaNullable(fila, "FechaFin"),
                    Detalle = Texto(fila, "Observacion", string.Empty),
                    Estado = Texto(fila, "Estado", "PENDIENTE"),
                    MinutosSolicitados = Entero(fila, "MinutosSolicitados"),
                    MinutosAprobados = Entero(fila, "MinutosAprobados"),
                    ComentarioRevision = Texto(fila, "ComentarioRevision", string.Empty),
                    FechaRegistro = FechaNullable(fila, "FechaRegistro") ?? DateTime.Today
                });
            }
        }

        private static void CargarCumplimientos(ConfigurarEspacioViewModel modelo, DataTable tabla)
        {
            foreach (DataRow fila in tabla.Rows)
            {
                modelo.Cumplimientos.Add(new ConfigurarEspacioCumplimientoViewModel
                {
                    ContenidoId = Entero(fila, "IdContenido"),
                    UsuarioId = Entero(fila, "UsuarioId"),
                    Colaborador = Texto(fila, "Colaborador", "Colaborador"),
                    Contenido = Texto(fila, "Contenido", "Contenido"),
                    TipoContenido = Texto(fila, "TipoContenido", string.Empty),
                    TipoSeguimiento = Texto(fila, "TipoSeguimiento", "NINGUNO"),
                    Estado = Texto(fila, "Estado", "PENDIENTE"),
                    FechaPrimeraApertura = FechaNullable(fila, "FechaPrimeraApertura"),
                    FechaCumplimiento = FechaNullable(fila, "FechaCumplimiento"),
                    FechaLimite = FechaNullable(fila, "FechaLimite"),
                    ComentarioColaborador = Texto(fila, "ComentarioColaborador", string.Empty),
                    ComentarioRevision = Texto(fila, "ComentarioRevision", string.Empty)
                });
            }
        }

        private ActionResult VolverConError(string mensaje, string seccion)
        {
            TempData["ConfigurarEspacioError"] = mensaje;
            return RedirectToAction("Index", new { seccion });
        }

        private static string NormalizarSeccion(string seccion)
        {
            string valor = (seccion ?? "contenidos").Trim().ToLowerInvariant();
            return new[] { "contenidos", "vacaciones", "solicitudes", "cumplimiento" }.Contains(valor)
                ? valor
                : "contenidos";
        }

        private static bool UrlPermitida(string url)
        {
            if (string.IsNullOrWhiteSpace(url))
                return true;

            return url.StartsWith("~/", StringComparison.Ordinal)
                   || url.StartsWith("/", StringComparison.Ordinal)
                   || Uri.IsWellFormedUriString(url, UriKind.Absolute)
                      && (url.StartsWith("https://", StringComparison.OrdinalIgnoreCase)
                          || url.StartsWith("http://", StringComparison.OrdinalIgnoreCase));
        }

        private static string Limitar(string valor, int longitud)
        {
            string limpio = (valor ?? string.Empty).Trim();
            return limpio.Length <= longitud ? limpio : limpio.Substring(0, longitud);
        }

        private static decimal DecimalFormulario(string valor)
        {
            decimal numero;
            string normalizado = (valor ?? string.Empty).Trim().Replace(",", ".");
            return decimal.TryParse(
                normalizado,
                NumberStyles.Number,
                CultureInfo.InvariantCulture,
                out numero)
                ? numero
                : 0m;
        }

        private static string Texto(DataRow fila, string columna, string valorDefecto)
        {
            if (fila == null || !fila.Table.Columns.Contains(columna) || fila[columna] == DBNull.Value)
                return valorDefecto;

            string valor = Convert.ToString(fila[columna], CultureInfo.CurrentCulture).Trim();
            return string.IsNullOrWhiteSpace(valor) ? valorDefecto : valor;
        }

        private static int Entero(DataRow fila, string columna)
        {
            int? valor = EnteroNullable(fila, columna);
            return valor ?? 0;
        }

        private static int? EnteroNullable(DataRow fila, string columna)
        {
            if (fila == null || !fila.Table.Columns.Contains(columna) || fila[columna] == DBNull.Value)
                return null;

            int valor;
            return int.TryParse(Convert.ToString(fila[columna], CultureInfo.InvariantCulture), out valor)
                ? valor
                : (int?)null;
        }

        private static decimal Decimal(DataRow fila, string columna)
        {
            if (fila == null || !fila.Table.Columns.Contains(columna) || fila[columna] == DBNull.Value)
                return 0m;

            decimal valor;
            return decimal.TryParse(
                Convert.ToString(fila[columna], CultureInfo.InvariantCulture),
                NumberStyles.Any,
                CultureInfo.InvariantCulture,
                out valor)
                ? valor
                : 0m;
        }

        private static bool Booleano(DataRow fila, string columna)
        {
            if (fila == null || !fila.Table.Columns.Contains(columna) || fila[columna] == DBNull.Value)
                return false;
            return Convert.ToBoolean(fila[columna], CultureInfo.InvariantCulture);
        }

        private static DateTime? FechaNullable(DataRow fila, string columna)
        {
            if (fila == null || !fila.Table.Columns.Contains(columna) || fila[columna] == DBNull.Value)
                return null;

            DateTime valor;
            return DateTime.TryParse(
                Convert.ToString(fila[columna], CultureInfo.CurrentCulture),
                CultureInfo.CurrentCulture,
                DateTimeStyles.None,
                out valor)
                ? valor
                : (DateTime?)null;
        }
    }
}
