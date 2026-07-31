using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Web;
using System.Web.Mvc;
using AspxMvc.Clases;
using AspxMvc.Models;

namespace AspxMvc.Controllers
{
    public class ConfigurarEspacioController : Controller
    {
        private const string SessionKey = "userId";
        private const int MaximoArchivoBytes = 8 * 1024 * 1024;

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

        private static readonly HashSet<string> ExtensionesPermitidas = new HashSet<string>(
            new[]
            {
                ".pdf", ".doc", ".docx", ".xls", ".xlsx", ".ppt", ".pptx",
                ".txt", ".csv", ".png", ".jpg", ".jpeg", ".webp", ".zip"
            },
            StringComparer.OrdinalIgnoreCase);

        private sealed class ArchivoGuardado
        {
            public string NombreOriginal { get; set; }
            public string RutaRelativa { get; set; }
            public string RutaCompleta { get; set; }
            public string Mime { get; set; }
            public long TamanoBytes { get; set; }
        }

        [HttpGet]
        public ActionResult Index(string seccion, int? usuarioId, string estado, string tipo, string contenidoEstado)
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
                FiltroTipo = (tipo ?? string.Empty).Trim().ToUpperInvariant(),
                FiltroContenidoEstado = NormalizarEstadoContenido(contenidoEstado)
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
                modelo.TotalContenidosArchivados = modelo.Contenidos.Count(item => !item.Activo);
                if (modelo.FiltroContenidoEstado == "ACTIVOS")
                {
                    for (int indice = modelo.Contenidos.Count - 1; indice >= 0; indice--)
                    {
                        if (!modelo.Contenidos[indice].Activo)
                            modelo.Contenidos.RemoveAt(indice);
                    }
                }
                else if (modelo.FiltroContenidoEstado == "ARCHIVADOS")
                {
                    for (int indice = modelo.Contenidos.Count - 1; indice >= 0; indice--)
                    {
                        if (modelo.Contenidos[indice].Activo)
                            modelo.Contenidos.RemoveAt(indice);
                    }
                }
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
            HttpPostedFileBase archivo,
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
                    if (!ConfigurarEspacio_DataAccess.ColaboradorExiste(usuarioId.Value))
                        return VolverConError("El colaborador seleccionado ya no existe. Actualiza la página y vuelve a seleccionarlo.", "contenidos");
                    usuarioDestino = usuarioId;
                    break;
                case "GLOBAL":
                    break;
                default:
                    return VolverConError("Selecciona una audiencia válida.", "contenidos");
            }

            if (fechaLimite.HasValue && fechaPublicacion.HasValue && fechaLimite.Value < fechaPublicacion.Value)
                return VolverConError("La fecha límite no puede ser anterior a la publicación.", "contenidos");

            ArchivoGuardado archivoGuardado = null;
            try
            {
                if (archivo != null && archivo.ContentLength > 0)
                    archivoGuardado = GuardarArchivoPrivado(archivo);

                ConfigurarEspacio_DataAccess.GuardarContenido(
                    idContenido,
                    tipo,
                    Limitar(categoria, 100),
                    tituloLimpio,
                    Limitar(descripcion, 1000),
                    Limitar(urlLimpia, 700),
                    archivoGuardado != null ? archivoGuardado.NombreOriginal : null,
                    archivoGuardado != null ? archivoGuardado.RutaRelativa : null,
                    archivoGuardado != null ? archivoGuardado.Mime : null,
                    archivoGuardado != null ? (long?)archivoGuardado.TamanoBytes : null,
                    areaDestino,
                    perfilDestino,
                    usuarioDestino,
                    fechaPublicacion,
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
                EliminarArchivoNuevo(archivoGuardado);
                System.Diagnostics.Debug.WriteLine("Error al guardar contenido de Mi Espacio: " + ex);
                TempData["ConfigurarEspacioError"] = ex is InvalidOperationException
                    ? ex.Message
                    : "No fue posible guardar el contenido.";
            }

            return RedirectToAction("Index", new { seccion = "contenidos" });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult ArchivarContenido(int idContenido)
        {
            return CambiarEstadoContenidoInterno(idContenido, false, "ACTIVOS");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult RestaurarContenido(int idContenido)
        {
            return CambiarEstadoContenidoInterno(idContenido, true, "ARCHIVADOS");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult CambiarEstadoContenido(int idContenido, bool? activo)
        {
            if (!activo.HasValue)
                return VolverConError("No se recibió el estado del contenido. Actualiza la página e inténtalo nuevamente.", "contenidos");

            return CambiarEstadoContenidoInterno(
                idContenido,
                activo.Value,
                activo.Value ? "ARCHIVADOS" : "ACTIVOS");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult EliminarContenido(int idContenido)
        {
            int administradorId;
            ActionResult acceso = ValidarAcceso(out administradorId);
            if (acceso != null)
                return acceso;

            try
            {
                string rutaArchivo = ConfigurarEspacio_DataAccess.EliminarContenidoArchivado(
                    idContenido,
                    administradorId);
                EliminarArchivoPrivado(rutaArchivo);
                TempData["ConfigurarEspacioExito"] = "El contenido archivado se eliminó definitivamente.";
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine("Error al eliminar contenido archivado de Mi Espacio: " + ex);
                TempData["ConfigurarEspacioError"] = ex is InvalidOperationException
                    ? ex.Message
                    : "No fue posible eliminar el contenido archivado.";
            }

            return RedirectToAction(
                "Index",
                new { seccion = "contenidos", contenidoEstado = "ARCHIVADOS" });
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
                bool archivado = estadoNormalizado == "COMPLETADO"
                                  && MiEspacio_DataAccess.ArchivarSiTodosCompletaron(
                                      contenidoId,
                                      administradorId);
                TempData["ConfigurarEspacioExito"] = estadoNormalizado == "COMPLETADO"
                    ? archivado
                        ? "El cumplimiento quedó aprobado y la tarea se archivó porque todos terminaron."
                        : "El cumplimiento quedó aprobado."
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
                    ArchivoNombreOriginal = Texto(fila, "ArchivoNombreOriginal", string.Empty),
                    ArchivoTamanoBytes = Largo(fila, "ArchivoTamanoBytes"),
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

        private ActionResult CambiarEstadoContenidoInterno(
            int idContenido,
            bool activo,
            string contenidoEstado)
        {
            int administradorId;
            ActionResult acceso = ValidarAcceso(out administradorId);
            if (acceso != null)
                return acceso;

            try
            {
                ConfigurarEspacio_DataAccess.CambiarEstadoContenido(idContenido, activo, administradorId);
                TempData["ConfigurarEspacioExito"] = activo
                    ? "El contenido se restauró y volvió a estar visible."
                    : "El contenido se archivó sin eliminar su historial.";
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine("Error al cambiar contenido de Mi Espacio: " + ex);
                TempData["ConfigurarEspacioError"] = ex is InvalidOperationException
                    ? ex.Message
                    : "No fue posible cambiar el estado del contenido.";
            }

            return RedirectToAction(
                "Index",
                new { seccion = "contenidos", contenidoEstado });
        }

        private static string NormalizarSeccion(string seccion)
        {
            string valor = (seccion ?? "contenidos").Trim().ToLowerInvariant();
            return new[] { "contenidos", "vacaciones", "solicitudes", "cumplimiento" }.Contains(valor)
                ? valor
                : "contenidos";
        }

        private static string NormalizarEstadoContenido(string estado)
        {
            string valor = (estado ?? "ACTIVOS").Trim().ToUpperInvariant();
            return new[] { "ACTIVOS", "ARCHIVADOS", "TODOS" }.Contains(valor)
                ? valor
                : "ACTIVOS";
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

        private ArchivoGuardado GuardarArchivoPrivado(HttpPostedFileBase archivo)
        {
            if (archivo == null || archivo.ContentLength <= 0)
                return null;
            if (archivo.ContentLength > MaximoArchivoBytes)
                throw new InvalidOperationException("El archivo supera el máximo permitido de 8 MB.");

            string nombreOriginal = SanitizarNombreArchivo(Path.GetFileName(archivo.FileName ?? string.Empty));
            string extension = Path.GetExtension(nombreOriginal);
            if (string.IsNullOrWhiteSpace(nombreOriginal) || !ExtensionesPermitidas.Contains(extension))
            {
                throw new InvalidOperationException(
                    "Formato no permitido. Usa PDF, Office, TXT, CSV, imágenes WEBP/JPG/PNG o ZIP.");
            }

            string nombreBase = Path.GetFileNameWithoutExtension(nombreOriginal);
            if (nombreBase.Length > 220)
                nombreBase = nombreBase.Substring(0, 220);
            nombreOriginal = nombreBase + extension.ToLowerInvariant();

            DateTime ahora = DateTime.Now;
            string carpetaRelativa = ahora.ToString("yyyy/MM", CultureInfo.InvariantCulture);
            string carpetaCompleta = Server.MapPath("~/App_Data/MiEspacio/" + carpetaRelativa);
            Directory.CreateDirectory(carpetaCompleta);

            string nombreInterno = Guid.NewGuid().ToString("N") + extension.ToLowerInvariant();
            string rutaCompleta = Path.Combine(carpetaCompleta, nombreInterno);
            archivo.SaveAs(rutaCompleta);

            return new ArchivoGuardado
            {
                NombreOriginal = nombreOriginal,
                RutaRelativa = carpetaRelativa + "/" + nombreInterno,
                RutaCompleta = rutaCompleta,
                Mime = ObtenerMime(extension),
                TamanoBytes = new FileInfo(rutaCompleta).Length
            };
        }

        private static void EliminarArchivoNuevo(ArchivoGuardado archivo)
        {
            if (archivo == null || string.IsNullOrWhiteSpace(archivo.RutaCompleta))
                return;

            try
            {
                if (System.IO.File.Exists(archivo.RutaCompleta))
                    System.IO.File.Delete(archivo.RutaCompleta);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine("No fue posible retirar un archivo huérfano de Mi Espacio: " + ex);
            }
        }

        private void EliminarArchivoPrivado(string rutaRelativa)
        {
            if (string.IsNullOrWhiteSpace(rutaRelativa))
                return;

            try
            {
                string raiz = Path.GetFullPath(Server.MapPath("~/App_Data/MiEspacio"));
                string relativaNormalizada = rutaRelativa
                    .Replace('/', Path.DirectorySeparatorChar)
                    .Replace('\\', Path.DirectorySeparatorChar)
                    .TrimStart(Path.DirectorySeparatorChar);
                string rutaCompleta = Path.GetFullPath(Path.Combine(raiz, relativaNormalizada));
                string prefijoPermitido = raiz.TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;

                if (!rutaCompleta.StartsWith(prefijoPermitido, StringComparison.OrdinalIgnoreCase))
                    throw new InvalidOperationException("La ruta del archivo archivado no es válida.");
                if (System.IO.File.Exists(rutaCompleta))
                    System.IO.File.Delete(rutaCompleta);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine("No fue posible eliminar el archivo físico de Mi Espacio: " + ex);
            }
        }

        private static string ObtenerMime(string extension)
        {
            switch ((extension ?? string.Empty).ToLowerInvariant())
            {
                case ".pdf": return "application/pdf";
                case ".doc": return "application/msword";
                case ".docx": return "application/vnd.openxmlformats-officedocument.wordprocessingml.document";
                case ".xls": return "application/vnd.ms-excel";
                case ".xlsx": return "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";
                case ".ppt": return "application/vnd.ms-powerpoint";
                case ".pptx": return "application/vnd.openxmlformats-officedocument.presentationml.presentation";
                case ".txt": return "text/plain";
                case ".csv": return "text/csv";
                case ".png": return "image/png";
                case ".jpg":
                case ".jpeg": return "image/jpeg";
                case ".webp": return "image/webp";
                case ".zip": return "application/zip";
                default: return "application/octet-stream";
            }
        }

        private static string SanitizarNombreArchivo(string nombre)
        {
            string limpio = (nombre ?? string.Empty).Replace("\r", string.Empty).Replace("\n", string.Empty);
            foreach (char caracter in Path.GetInvalidFileNameChars())
                limpio = limpio.Replace(caracter, '_');
            return limpio.Trim();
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

        private static long Largo(DataRow fila, string columna)
        {
            if (fila == null || !fila.Table.Columns.Contains(columna) || fila[columna] == DBNull.Value)
                return 0L;

            long valor;
            return long.TryParse(Convert.ToString(fila[columna], CultureInfo.InvariantCulture), out valor)
                ? valor
                : 0L;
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
