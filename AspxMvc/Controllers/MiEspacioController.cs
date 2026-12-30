using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Web;
using System.Web.Mvc;
using AspxMvc.Clases;
using AspxMvc.Models;

namespace AspxMvc.Controllers
{
    public class MiEspacioController : Controller
    {
        private const string SessionKey = "userId";

        [HttpGet]
        public ActionResult Index()
        {
            int usuarioId;
            if (!TryGetCurrentUserId(out usuarioId))
                return Redirect("~/PaginasUsuarios/IngresoSistema.aspx");

            try
            {
                MiEspacioViewModel modelo = ConstruirModelo(usuarioId);
                ViewBag.MensajeExito = TempData["MiEspacioExito"];
                ViewBag.MensajeError = TempData["MiEspacioError"];
                return View(modelo);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine("Error al cargar Mi Espacio: " + ex);
                TempData["MiEspacioError"] = "No fue posible cargar tu información en este momento.";
                return RedirectToAction("Index", "Home");
            }
        }

        [HttpGet]
        public ActionResult FotoPerfil()
        {
            int usuarioId;
            if (!TryGetCurrentUserId(out usuarioId))
                return new HttpStatusCodeResult(401);

            try
            {
                DataTable foto = MiEspacio_DataAccess.ObtenerFotoPerfil(usuarioId);
                if (foto.Rows.Count == 0)
                    return HttpNotFound();

                string rutaInterna = Texto(foto.Rows[0], "RutaInterna", string.Empty);
                if (string.IsNullOrWhiteSpace(rutaInterna))
                    return HttpNotFound();

                string rutaCompleta = ResolverRutaFotoPerfil(rutaInterna);
                Response.Cache.SetCacheability(HttpCacheability.Private);
                Response.Cache.SetMaxAge(TimeSpan.FromDays(30));
                Response.Cache.SetExpires(DateTime.UtcNow.AddDays(30));
                Response.Cache.SetValidUntilExpires(true);
                Response.Cache.VaryByParams["u"] = true;
                Response.Cache.VaryByParams["v"] = true;
                return File(rutaCompleta, "image/jpeg");
            }
            catch (FileNotFoundException)
            {
                return HttpNotFound();
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine("Error al obtener la foto de perfil: " + ex);
                return HttpNotFound();
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult ActualizarFotoPerfil(HttpPostedFileBase fotoPerfil)
        {
            int usuarioId;
            if (!TryGetCurrentUserId(out usuarioId))
                return Redirect("~/PaginasUsuarios/IngresoSistema.aspx");

            if (fotoPerfil == null || fotoPerfil.ContentLength <= 0)
                return VolverConError("Selecciona una imagen para tu foto de perfil.");
            if (fotoPerfil.ContentLength > 5 * 1024 * 1024)
                return VolverConError("La foto de perfil no puede superar los 5 MB.");

            string extension = Path.GetExtension(fotoPerfil.FileName ?? string.Empty).ToLowerInvariant();
            if (extension != ".jpg" && extension != ".jpeg" && extension != ".png")
                return VolverConError("Selecciona una imagen JPG o PNG.");

            string rutaRelativa = null;
            try
            {
                rutaRelativa = GuardarFotoPerfil(fotoPerfil, usuarioId);
                string rutaAnterior = MiEspacio_DataAccess.GuardarFotoPerfil(usuarioId, rutaRelativa);
                EliminarFotoPerfilAnterior(rutaAnterior, rutaRelativa);
                TempData["MiEspacioExito"] = "Tu foto de perfil fue actualizada correctamente.";
            }
            catch (ArgumentException)
            {
                EliminarFotoPerfilNuevo(rutaRelativa);
                TempData["MiEspacioError"] = "El archivo seleccionado no es una imagen vÃ¡lida.";
            }
            catch (Exception ex)
            {
                EliminarFotoPerfilNuevo(rutaRelativa);
                System.Diagnostics.Debug.WriteLine("Error al actualizar la foto de perfil: " + ex);
                TempData["MiEspacioError"] = "No fue posible actualizar tu foto de perfil.";
            }

            return RedirectToAction("Index");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult SolicitarVacaciones(
            DateTime? fechaInicio,
            DateTime? fechaRetorno,
            string diasSolicitados,
            string horasSolicitadas,
            string observacion)
        {
            int usuarioId;
            if (!TryGetCurrentUserId(out usuarioId))
                return Redirect("~/PaginasUsuarios/IngresoSistema.aspx");

            if (!fechaInicio.HasValue || !fechaRetorno.HasValue)
                return VolverConError("Selecciona la fecha de inicio y la fecha de retorno.");

            if (fechaRetorno.Value.Date < fechaInicio.Value.Date)
                return VolverConError("La fecha de retorno no puede ser anterior a la fecha de inicio.");

            decimal dias = Math.Max(0m, DecimalFormulario(diasSolicitados));
            decimal horas = Math.Max(0m, DecimalFormulario(horasSolicitadas));
            if (dias <= 0m && horas <= 0m)
                return VolverConError("Ingresa los días o las horas que deseas solicitar.");

            try
            {
                MiEspacioViewModel modelo = ConstruirModelo(usuarioId);
                decimal equivalencia = dias + Math.Round(horas / 8m, 2);

                if (modelo.FechaIngreso.HasValue && equivalencia > modelo.SaldoVacaciones)
                    return VolverConError("La solicitud supera tu saldo disponible de vacaciones.");

                MiEspacio_DataAccess.RegistrarSolicitudVacacion(
                    usuarioId,
                    fechaInicio.Value.Date,
                    fechaRetorno.Value.Date,
                    dias,
                    horas,
                    (observacion ?? string.Empty).Trim(),
                    modelo.PeriodoVacacionesInicio,
                    modelo.PeriodoVacacionesFin,
                    modelo.DiasVacacionesGenerados,
                    modelo.DiasVacacionesTomados + modelo.DiasVacacionesPendientes + equivalencia,
                    Math.Max(0m, modelo.SaldoVacaciones - equivalencia));

                TempData["MiEspacioExito"] = "Tu solicitud de vacaciones fue enviada para revisión.";
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine("Error al solicitar vacaciones: " + ex);
                TempData["MiEspacioError"] = "No fue posible registrar la solicitud de vacaciones.";
            }

            return RedirectToAction("Index");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult RegistrarSolicitud(
            string tipoSolicitud,
            string subtipo,
            DateTime? fechaInicio,
            DateTime? fechaFin,
            string detalle)
        {
            int usuarioId;
            if (!TryGetCurrentUserId(out usuarioId))
                return Redirect("~/PaginasUsuarios/IngresoSistema.aspx");

            Dictionary<string, string> tiposPermitidos = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                { "PERMISO", "PERMISO_DIA" },
                { "HORA_EXTRA", "HORA_EXTRA" },
                { "CERTIFICADO_LABORAL", "CERTIFICADO_LABORAL" }
            };

            string tipoNormalizado = (tipoSolicitud ?? string.Empty).Trim().ToUpperInvariant();
            if (!tiposPermitidos.ContainsKey(tipoNormalizado))
                return VolverConError("Selecciona un tipo de solicitud válido.");

            DateTime inicio = fechaInicio ?? DateTime.Now;
            DateTime fin = fechaFin ?? inicio;
            if (fin < inicio)
                return VolverConError("La fecha final no puede ser anterior a la fecha inicial.");

            string detalleLimpio = (detalle ?? string.Empty).Trim();
            if (tipoNormalizado != "CERTIFICADO_LABORAL" && string.IsNullOrWhiteSpace(detalleLimpio))
                return VolverConError("Describe brevemente el motivo de la solicitud.");

            if (tipoNormalizado == "CERTIFICADO_LABORAL" && string.IsNullOrWhiteSpace(detalleLimpio))
                detalleLimpio = "Solicitud de certificado laboral.";

            int minutos = Convert.ToInt32(Math.Max(0, Math.Round((fin - inicio).TotalMinutes)));

            try
            {
                MiEspacio_DataAccess.RegistrarSolicitud(
                    usuarioId,
                    tiposPermitidos[tipoNormalizado],
                    string.IsNullOrWhiteSpace(subtipo) ? EtiquetaSolicitud(tipoNormalizado) : subtipo.Trim(),
                    inicio,
                    fin,
                    detalleLimpio,
                    minutos);

                TempData["MiEspacioExito"] = "Tu solicitud fue registrada correctamente.";
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine("Error al registrar solicitud: " + ex);
                TempData["MiEspacioError"] = "No fue posible registrar la solicitud.";
            }

            return RedirectToAction("Index");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult AbrirContenido(int id)
        {
            int usuarioId;
            if (!TryGetCurrentUserId(out usuarioId))
                return Redirect("~/PaginasUsuarios/IngresoSistema.aspx");

            try
            {
                DataTable contenido = MiEspacio_DataAccess.ObtenerContenidoParaAbrir(id, usuarioId);
                if (contenido.Rows.Count == 0)
                    return VolverConError("El contenido no está disponible para tu perfil.");

                DataRow recurso = contenido.Rows[0];
                string rutaInterna = Texto(recurso, "ArchivoRutaInterna", string.Empty);
                bool esNube = AspxMvc.Clases.OneDriveStorageService.EsReferencia(rutaInterna);
                string rutaCompleta = (string.IsNullOrWhiteSpace(rutaInterna) || esNube)
                    ? null
                    : ResolverRutaArchivoPrivado(rutaInterna);

                DataTable resultado = MiEspacio_DataAccess.RegistrarApertura(id, usuarioId);
                if (resultado.Rows.Count == 0)
                    return VolverConError("El contenido no está disponible para tu perfil.");

                MiEspacio_DataAccess.ArchivarSiTodosCompletaron(id, usuarioId);

                if (esNube)
                {
                    byte[] bytesNube = AspxMvc.Clases.OneDriveStorageService.DescargarBytes(rutaInterna);
                    string nombreNube = Texto(recurso, "ArchivoNombreOriginal", Path.GetFileName(rutaInterna));
                    string mimeNube = Texto(recurso, "ArchivoMime", "application/octet-stream");
                    return File(bytesNube, string.IsNullOrWhiteSpace(mimeNube) ? "application/octet-stream" : mimeNube, nombreNube);
                }

                if (!string.IsNullOrWhiteSpace(rutaCompleta))
                    return DescargarArchivoPrivado(recurso, rutaCompleta);

                string url = NormalizarUrl(Texto(recurso, "Url", string.Empty));
                if (string.IsNullOrWhiteSpace(url))
                {
                    TempData["MiEspacioExito"] = "La lectura quedó registrada.";
                    return RedirectToAction("Index");
                }

                return Redirect(url.StartsWith("~/", StringComparison.Ordinal) ? Url.Content(url) : url);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine("Error al abrir contenido de Mi Espacio: " + ex);
                return VolverConError("No fue posible abrir el contenido.");
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult CompletarContenido(int id, string comentario)
        {
            int usuarioId;
            if (!TryGetCurrentUserId(out usuarioId))
                return Redirect("~/PaginasUsuarios/IngresoSistema.aspx");

            try
            {
                string estado = MiEspacio_DataAccess.RegistrarCumplimiento(
                    id,
                    usuarioId,
                    (comentario ?? string.Empty).Trim());
                bool archivado = string.Equals(
                                      estado,
                                      "COMPLETADO",
                                      StringComparison.OrdinalIgnoreCase)
                                  && MiEspacio_DataAccess.ArchivarSiTodosCompletaron(id, usuarioId);
                TempData["MiEspacioExito"] = string.Equals(
                    estado,
                    "PENDIENTE_REVISION",
                    StringComparison.OrdinalIgnoreCase)
                    ? "Tu acción fue enviada a Recursos Humanos para revisión."
                    : archivado
                        ? "La acción quedó completada y se archivó automáticamente."
                        : "La acción quedó completada automáticamente.";
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine("Error al completar contenido de Mi Espacio: " + ex);
                TempData["MiEspacioError"] = "No fue posible registrar el cumplimiento.";
            }

            return RedirectToAction("Index");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public JsonResult RegistrarLecturaComunicado(int id)
        {
            int usuarioId;
            if (!TryGetCurrentUserId(out usuarioId))
                return Json(new { success = false, message = "La sesión expiró." });

            try
            {
                DataTable resultado = MiEspacio_DataAccess.RegistrarApertura(id, usuarioId);
                if (resultado.Rows.Count == 0)
                    return Json(new { success = false, message = "El comunicado no está disponible." });

                bool archivado = MiEspacio_DataAccess.ArchivarSiTodosCompletaron(id, usuarioId);
                return Json(
                    new
                    {
                        success = true,
                        archived = archivado,
                        pending = MiEspacio_DataAccess.ContarPendientes(usuarioId)
                    });
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine("Error al registrar lectura de comunicado: " + ex);
                return Json(new { success = false, message = "No fue posible registrar la lectura." });
            }
        }

        private MiEspacioViewModel ConstruirModelo(int usuarioId)
        {
            MiEspacioViewModel modelo = new MiEspacioViewModel { UsuarioId = usuarioId };
            DataTable ficha = MiEspacio_DataAccess.ObtenerFichaPersonal(usuarioId);
            if (ficha.Rows.Count == 0)
                throw new InvalidOperationException("No existe el usuario solicitado.");

            DataRow fila = ficha.Rows[0];
            modelo.TipoUsuarioId = EnteroNullable(fila, "TipoUsuarioId");
            modelo.NombreCompleto = Texto(fila, "NombreCompleto", "Usuario");
            modelo.Iniciales = ObtenerIniciales(modelo.NombreCompleto);
            modelo.NombreUsuario = Texto(fila, "NombreUsuario", "Sin usuario");
            modelo.Perfil = Texto(fila, "Perfil", "Colaborador");
            modelo.Area = Texto(fila, "Area", "Sin registrar");
            modelo.Cargo = Texto(fila, "Cargo", "Sin registrar");
            modelo.JefeInmediato = Texto(fila, "JefeInmediato", "Sin registrar");
            modelo.CorreoCorporativo = Texto(fila, "CorreoCorporativo", "Sin registrar");
            modelo.CorreoPersonal = Texto(fila, "CorreoPersonal", "Sin registrar");
            modelo.Telefono = Texto(fila, "Telefono", "Sin registrar");
            modelo.Celular = Texto(fila, "Celular", "Sin registrar");
            modelo.TipoContrato = Texto(fila, "TipoContrato", "Sin registrar");
            modelo.EstadoPersonal = Texto(fila, "EstadoPersonal", "Activo");
            modelo.FechaIngreso = FechaNullable(fila, "FechaIngreso");
            modelo.Antiguedad = FormatearAntiguedad(modelo.FechaIngreso);

            modelo.TieneFotoPerfil = !string.IsNullOrWhiteSpace(Texto(fila, "RutaInterna", string.Empty));
            modelo.FotoPerfilActualizada = FechaNullable(fila, "FotoFechaActualizacion");

            CargarVacaciones(modelo, MiEspacio_DataAccess.ObtenerVacaciones(usuarioId));
            CargarSolicitudes(modelo, MiEspacio_DataAccess.ObtenerSolicitudes(usuarioId));
            CargarContenidos(modelo, MiEspacio_DataAccess.ObtenerContenido(usuarioId, modelo.TipoUsuarioId, modelo.Area));
            CargarCursosFicha(modelo, fila);
            CargarEventos(modelo, MiEspacio_DataAccess.ObtenerEventos());
            CompletarDocumentosEsperados(modelo);

            modelo.SolicitudesPendientes = modelo.Solicitudes.Count(
                item => string.Equals(item.Estado, "PENDIENTE", StringComparison.OrdinalIgnoreCase));

            return modelo;
        }

        private static void CargarVacaciones(MiEspacioViewModel modelo, DataTable tabla)
        {
            foreach (DataRow fila in tabla.Rows)
            {
                DateTime? inicio = FechaNullable(fila, "FechaInicio");
                if (!inicio.HasValue)
                    continue;

                modelo.Vacaciones.Add(new MiEspacioVacacionViewModel
                {
                    Id = Entero(fila, "IdVacacion"),
                    FechaInicio = inicio.Value,
                    FechaRetorno = FechaNullable(fila, "FechaRetorno"),
                    Dias = Decimal(fila, "DiasSolicitados"),
                    Horas = Decimal(fila, "HorasSolicitadas"),
                    Estado = Texto(fila, "EstadoSolicitud", "APROBADA"),
                    Observacion = Texto(fila, "Observacion", string.Empty)
                });
            }

            CalcularResumenVacaciones(modelo);

            foreach (MiEspacioVacacionViewModel vacacion in modelo.Vacaciones)
            {
                modelo.Solicitudes.Add(new MiEspacioSolicitudViewModel
                {
                    Id = vacacion.Id,
                    Tipo = "Vacaciones",
                    Detalle = string.IsNullOrWhiteSpace(vacacion.Observacion)
                        ? "Solicitud de vacaciones"
                        : vacacion.Observacion,
                    Fecha = vacacion.FechaInicio,
                    FechaFin = vacacion.FechaRetorno,
                    Estado = vacacion.Estado,
                    Origen = "VACACIONES"
                });
            }
        }

        private static void CalcularResumenVacaciones(MiEspacioViewModel modelo)
        {
            if (!modelo.FechaIngreso.HasValue)
            {
                modelo.SaldoVacaciones = 0m;
                return;
            }

            DateTime hoy = DateTime.Today;
            DateTime ingreso = modelo.FechaIngreso.Value.Date;
            int aniosCompletos = hoy.Year - ingreso.Year;
            if (hoy < ingreso.AddYears(Math.Max(0, aniosCompletos)))
                aniosCompletos--;
            aniosCompletos = Math.Max(0, aniosCompletos);

            DateTime periodoInicio = ingreso.AddYears(aniosCompletos);
            DateTime periodoFin = periodoInicio.AddYears(1).AddDays(-1);
            decimal diasBase = aniosCompletos >= 5 ? 15m + (aniosCompletos - 4) : 15m;
            decimal mesesPendientes = Math.Max(0m, Convert.ToDecimal((periodoFin - hoy).TotalDays) / 30m);
            decimal generados = Math.Max(0m, Math.Round(diasBase - mesesPendientes, 2));
            decimal tomados = 0m;
            decimal pendientes = 0m;

            foreach (MiEspacioVacacionViewModel vacacion in modelo.Vacaciones)
            {
                if (vacacion.FechaInicio.Date < periodoInicio || vacacion.FechaInicio.Date > periodoFin)
                    continue;

                string estado = (vacacion.Estado ?? string.Empty).Trim().ToUpperInvariant();
                if (estado.StartsWith("RECHAZ") || estado == "ANULADA")
                    continue;

                decimal equivalencia = vacacion.Dias + Math.Round(vacacion.Horas / 8m, 2);
                if (estado == "PENDIENTE")
                    pendientes += equivalencia;
                else
                    tomados += equivalencia;
            }

            modelo.PeriodoVacacionesInicio = periodoInicio;
            modelo.PeriodoVacacionesFin = periodoFin;
            modelo.DiasVacacionesGenerados = generados;
            modelo.DiasVacacionesTomados = Math.Round(tomados, 2);
            modelo.DiasVacacionesPendientes = Math.Round(pendientes, 2);
            modelo.SaldoVacaciones = Math.Max(0m, Math.Round(generados - tomados - pendientes, 2));
        }

        private static void CargarSolicitudes(MiEspacioViewModel modelo, DataTable tabla)
        {
            foreach (DataRow fila in tabla.Rows)
            {
                DateTime? fecha = FechaNullable(fila, "FechaRegistro") ?? FechaNullable(fila, "FechaInicio");
                if (!fecha.HasValue)
                    continue;

                modelo.Solicitudes.Add(new MiEspacioSolicitudViewModel
                {
                    Id = Entero(fila, "IdNovedad"),
                    Tipo = FormatearTipo(Texto(fila, "TipoNovedad", "Solicitud")),
                    Detalle = Texto(fila, "Observacion", Texto(fila, "SubTipo", "Sin detalle")),
                    Fecha = fecha.Value,
                    FechaFin = FechaNullable(fila, "FechaFin"),
                    Estado = Texto(fila, "Estado", "PENDIENTE"),
                    Origen = Texto(fila, "Origen", "NOVEDAD")
                });
            }

            List<MiEspacioSolicitudViewModel> ordenadas = modelo.Solicitudes
                .OrderByDescending(item => item.Fecha)
                .ThenByDescending(item => item.Id)
                .Take(20)
                .ToList();

            modelo.Solicitudes.Clear();
            foreach (MiEspacioSolicitudViewModel solicitud in ordenadas)
                modelo.Solicitudes.Add(solicitud);
        }

        private static void CargarContenidos(MiEspacioViewModel modelo, DataTable tabla)
        {
            foreach (DataRow fila in tabla.Rows)
            {
                string tipo = Texto(fila, "TipoContenido", string.Empty).ToUpperInvariant();
                string url = NormalizarUrl(Texto(fila, "Url", string.Empty));
                string seguimiento = Texto(fila, "TipoSeguimiento", "NINGUNO").ToUpperInvariant();
                MiEspacioContenidoViewModel item = new MiEspacioContenidoViewModel
                {
                    Id = Entero(fila, "IdContenido"),
                    Tipo = tipo,
                    Categoria = Texto(fila, "Categoria", "General"),
                    Titulo = Texto(fila, "Titulo", "Contenido"),
                    Descripcion = Texto(fila, "Descripcion", string.Empty),
                    Url = url,
                    ArchivoNombreOriginal = Texto(fila, "ArchivoNombreOriginal", string.Empty),
                    ArchivoTamanoBytes = Largo(fila, "ArchivoTamanoBytes"),
                    Fecha = FechaNullable(fila, "Fecha"),
                    FechaLimite = FechaNullable(fila, "FechaLimite"),
                    TipoSeguimiento = seguimiento,
                    EstadoProgreso = Texto(fila, "EstadoProgreso", "PENDIENTE"),
                    FechaCumplimiento = FechaNullable(fila, "FechaCumplimiento"),
                    Obligatorio = Booleano(fila, "Obligatorio"),
                    Disponible = !string.IsNullOrWhiteSpace(url)
                                 || !string.IsNullOrWhiteSpace(Texto(fila, "ArchivoNombreOriginal", string.Empty))
                                 || !string.Equals(seguimiento, "NINGUNO", StringComparison.OrdinalIgnoreCase)
                };

                AgregarContenido(modelo, item);
                if (item.TieneSeguimiento && !item.EstaCompletado)
                    modelo.AccionesPendientes.Add(item);
            }
        }

        private static void CargarCursosFicha(MiEspacioViewModel modelo, DataRow fila)
        {
            for (int indice = 1; indice <= 4; indice++)
            {
                string curso = Texto(fila, "Curso" + indice, string.Empty);
                if (string.IsNullOrWhiteSpace(curso))
                    continue;

                int? anio = EnteroNullable(fila, "Curso" + indice + "Anio");
                modelo.Capacitaciones.Add(new MiEspacioContenidoViewModel
                {
                    Tipo = "CAPACITACION",
                    Categoria = "Curso registrado",
                    Titulo = curso,
                    Descripcion = anio.HasValue ? "Registrado en " + anio.Value : "Registrado en la ficha personal",
                    Disponible = false
                });
            }
        }

        private static void CargarEventos(MiEspacioViewModel modelo, DataTable tabla)
        {
            foreach (DataRow fila in tabla.Rows)
            {
                DateTime? fecha = FechaNullable(fila, "Fecha");
                if (!fecha.HasValue)
                    continue;

                modelo.Eventos.Add(new MiEspacioContenidoViewModel
                {
                    Id = Entero(fila, "IdEvento"),
                    Tipo = "EVENTO",
                    Categoria = Texto(fila, "TipoEvento", "Evento"),
                    Titulo = Texto(fila, "Motivo", Texto(fila, "TipoEvento", "Evento corporativo")),
                    Descripcion = "Evento corporativo",
                    Fecha = fecha,
                    Disponible = false
                });
            }
        }

        private static void AgregarContenido(MiEspacioViewModel modelo, MiEspacioContenidoViewModel item)
        {
            switch (item.Tipo)
            {
                case "DOCUMENTO":
                    modelo.Documentos.Add(item);
                    break;
                case "COMUNICADO":
                    modelo.Comunicados.Add(item);
                    break;
                case "CAPACITACION":
                case "CURSO":
                    modelo.Capacitaciones.Add(item);
                    break;
                case "EVENTO":
                    modelo.Eventos.Add(item);
                    break;
                case "VIDEO":
                    modelo.Videos.Add(item);
                    break;
                case "EVALUACION":
                    modelo.Evaluaciones.Add(item);
                    break;
                case "CERTIFICADO":
                    modelo.Certificados.Add(item);
                    break;
            }
        }

        private static void CompletarDocumentosEsperados(MiEspacioViewModel modelo)
        {
            string[] documentos =
            {
                "Manual de funciones",
                "Procedimientos del área",
                "Políticas internas",
                "Código de ética",
                "Reglamento interno",
                "Formatos corporativos"
            };

            foreach (string titulo in documentos)
            {
                bool existe = modelo.Documentos.Any(
                    item => string.Equals(item.Titulo, titulo, StringComparison.OrdinalIgnoreCase)
                            || string.Equals(item.Categoria, titulo, StringComparison.OrdinalIgnoreCase));
                if (existe)
                    continue;

                modelo.Documentos.Add(new MiEspacioContenidoViewModel
                {
                    Tipo = "DOCUMENTO",
                    Categoria = titulo,
                    Titulo = titulo,
                    Descripcion = "Pendiente de publicación",
                    Disponible = false
                });
            }
        }

        private bool TryGetCurrentUserId(out int usuarioId)
        {
            usuarioId = 0;
            return Session[SessionKey] != null
                   && int.TryParse(Convert.ToString(Session[SessionKey]), out usuarioId)
                   && usuarioId > 0;
        }

        private ActionResult VolverConError(string mensaje)
        {
            TempData["MiEspacioError"] = mensaje;
            return RedirectToAction("Index");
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
                ? (int?)valor
                : null;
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
                : Convert.ToDecimal(fila[columna], CultureInfo.CurrentCulture);
        }

        private static bool Booleano(DataRow fila, string columna)
        {
            if (fila == null || !fila.Table.Columns.Contains(columna) || fila[columna] == DBNull.Value)
                return false;
            return Convert.ToBoolean(fila[columna], CultureInfo.InvariantCulture);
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

        private string ResolverRutaArchivoPrivado(string rutaRelativa)
        {
            string raiz = Path.GetFullPath(Server.MapPath("~/App_Data/MiEspacio"));
            string relativaNormalizada = (rutaRelativa ?? string.Empty)
                .Replace('/', Path.DirectorySeparatorChar)
                .Replace('\\', Path.DirectorySeparatorChar)
                .TrimStart(Path.DirectorySeparatorChar);
            string rutaCompleta = Path.GetFullPath(Path.Combine(raiz, relativaNormalizada));
            string prefijoPermitido = raiz.TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;

            if (!rutaCompleta.StartsWith(prefijoPermitido, StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("La ruta del archivo no es válida.");
            if (!System.IO.File.Exists(rutaCompleta))
                throw new FileNotFoundException("El archivo publicado ya no está disponible.");
            return rutaCompleta;
        }

        private string ResolverRutaFotoPerfil(string rutaRelativa)
        {
            string rutaNormalizada = (rutaRelativa ?? string.Empty)
                .Replace('/', '\\')
                .TrimStart('\\');
            if (!rutaNormalizada.StartsWith("FotoPerfil\\", StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("La ruta de la foto de perfil no es vÃ¡lida.");

            return ResolverRutaArchivoPrivado(rutaNormalizada);
        }

        private string GuardarFotoPerfil(HttpPostedFileBase archivo, int usuarioId)
        {
            using (Image imagenOriginal = Image.FromStream(archivo.InputStream, true, true))
            {
                if (imagenOriginal.Width <= 0 || imagenOriginal.Height <= 0
                    || imagenOriginal.Width > 4096 || imagenOriginal.Height > 4096)
                    throw new ArgumentException("Las dimensiones de la imagen no son vÃ¡lidas.");

                const int tamanoFoto = 512;
                string nombreArchivo = Guid.NewGuid().ToString("N") + ".jpg";
                string rutaRelativa = "FotoPerfil\\" + usuarioId + "\\" + nombreArchivo;
                string carpeta = Path.Combine(Server.MapPath("~/App_Data/MiEspacio/FotoPerfil"), usuarioId.ToString(CultureInfo.InvariantCulture));
                Directory.CreateDirectory(carpeta);

                string rutaCompleta = Path.Combine(carpeta, nombreArchivo);
                using (Bitmap foto = new Bitmap(tamanoFoto, tamanoFoto))
                using (Graphics grafico = Graphics.FromImage(foto))
                {
                    grafico.Clear(Color.White);
                    grafico.InterpolationMode = InterpolationMode.HighQualityBicubic;
                    grafico.PixelOffsetMode = PixelOffsetMode.HighQuality;
                    grafico.SmoothingMode = SmoothingMode.HighQuality;

                    float escala = Math.Max((float)tamanoFoto / imagenOriginal.Width, (float)tamanoFoto / imagenOriginal.Height);
                    float ancho = imagenOriginal.Width * escala;
                    float alto = imagenOriginal.Height * escala;
                    grafico.DrawImage(imagenOriginal, (tamanoFoto - ancho) / 2f, (tamanoFoto - alto) / 2f, ancho, alto);
                    foto.Save(rutaCompleta, ImageFormat.Jpeg);
                }

                return rutaRelativa;
            }
        }

        private void EliminarFotoPerfilAnterior(string rutaAnterior, string rutaNueva)
        {
            if (string.IsNullOrWhiteSpace(rutaAnterior)
                || string.Equals(rutaAnterior, rutaNueva, StringComparison.OrdinalIgnoreCase))
                return;

            try
            {
                System.IO.File.Delete(ResolverRutaFotoPerfil(rutaAnterior));
            }
            catch (FileNotFoundException)
            {
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine("No fue posible retirar la foto de perfil anterior: " + ex);
            }
        }

        private void EliminarFotoPerfilNuevo(string rutaRelativa)
        {
            if (string.IsNullOrWhiteSpace(rutaRelativa))
                return;

            try
            {
                System.IO.File.Delete(ResolverRutaFotoPerfil(rutaRelativa));
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine("No fue posible retirar la nueva foto de perfil: " + ex);
            }
        }

        private ActionResult DescargarArchivoPrivado(DataRow fila, string rutaCompleta)
        {
            string nombre = Path.GetFileName(Texto(fila, "ArchivoNombreOriginal", "archivo"))
                .Replace("\r", string.Empty)
                .Replace("\n", string.Empty);
            string mime = ObtenerMimeDescarga(Path.GetExtension(nombre));
            return File(rutaCompleta, mime, nombre);
        }

        private static string ObtenerMimeDescarga(string extension)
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

        private static DateTime? FechaNullable(DataRow fila, string columna)
        {
            if (fila == null || !fila.Table.Columns.Contains(columna) || fila[columna] == DBNull.Value)
                return null;

            DateTime valor;
            return DateTime.TryParse(Convert.ToString(fila[columna], CultureInfo.CurrentCulture), out valor)
                ? (DateTime?)valor
                : null;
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

        private static string ObtenerIniciales(string nombre)
        {
            string[] partes = (nombre ?? string.Empty)
                .Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);

            if (partes.Length == 0)
                return "U";
            if (partes.Length == 1)
                return partes[0].Substring(0, 1).ToUpperInvariant();

            return (partes[0].Substring(0, 1) + partes[partes.Length - 1].Substring(0, 1)).ToUpperInvariant();
        }

        private static string FormatearAntiguedad(DateTime? fechaIngreso)
        {
            if (!fechaIngreso.HasValue)
                return "Fecha de ingreso pendiente";

            DateTime hoy = DateTime.Today;
            DateTime ingreso = fechaIngreso.Value.Date;
            if (ingreso > hoy)
                return "Ingreso programado";

            int anios = hoy.Year - ingreso.Year;
            if (hoy < ingreso.AddYears(anios))
                anios--;

            DateTime referencia = ingreso.AddYears(Math.Max(0, anios));
            int meses = ((hoy.Year - referencia.Year) * 12) + hoy.Month - referencia.Month;
            if (hoy.Day < referencia.Day)
                meses--;
            meses = Math.Max(0, meses);

            if (anios <= 0)
                return meses + (meses == 1 ? " mes" : " meses");
            if (meses <= 0)
                return anios + (anios == 1 ? " año" : " años");

            return anios + (anios == 1 ? " año y " : " años y ")
                   + meses + (meses == 1 ? " mes" : " meses");
        }

        private static string FormatearTipo(string valor)
        {
            string limpio = (valor ?? string.Empty).Replace("_", " ").Trim().ToLowerInvariant();
            return string.IsNullOrWhiteSpace(limpio)
                ? "Solicitud"
                : CultureInfo.CurrentCulture.TextInfo.ToTitleCase(limpio);
        }

        private static string EtiquetaSolicitud(string tipo)
        {
            switch (tipo)
            {
                case "PERMISO":
                    return "Permiso";
                case "HORA_EXTRA":
                    return "Horas extras";
                case "CERTIFICADO_LABORAL":
                    return "Certificado laboral";
                default:
                    return "Solicitud";
            }
        }

        private static string NormalizarUrl(string url)
        {
            string valor = (url ?? string.Empty).Trim();
            if (valor.StartsWith("~/", StringComparison.Ordinal)
                || valor.StartsWith("/", StringComparison.Ordinal)
                || valor.StartsWith("https://", StringComparison.OrdinalIgnoreCase)
                || valor.StartsWith("http://", StringComparison.OrdinalIgnoreCase))
                return valor;

            return string.Empty;
        }
    }
}
