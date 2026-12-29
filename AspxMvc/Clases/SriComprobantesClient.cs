using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading;
using System.Web;

namespace AspxMvc.Clases
{
    public static class SriComprobantesClient
    {
        public const string SessionResultadosKey = "SriConsultaResultadosInicio";
        public const string SessionPrefillKey = "SriDocumentoPrefill";
        public static SriConsultaRespuesta ConsultarRecibidos(SriConsultaPeticion peticion)
        {
            return ConsultarRecibidos(peticion, CancellationToken.None);
        }

        internal static SriConsultaRespuesta ConsultarRecibidos(SriConsultaPeticion peticion, CancellationToken cancelacion,
            Action<DateTime> informarFecha = null, bool detenerSiServicioNoDisponible = false)
        {
            DateTime fechaInicial;
            DateTime fechaFinal;
            if (!ObtenerRangoConsulta(peticion, out fechaInicial, out fechaFinal))
            {
                return new SriConsultaRespuesta
                {
                    listaComprobantes = new List<SriComprobante>(),
                    Mensaje = "El periodo consultado todavia no tiene dias transcurridos.",
                    NumeroComprobantes = "Total Comprobantes: 0"
                };
            }

            if (peticion != null
                && peticion.TipoComprobante == 6
                && GestionTributaria.ArrastreIvaSriService.EsModoAgenteHabilitado())
            {
                return ConsultarRetencionesAgenteDeclaracionIva(peticion, cancelacion);
            }

            List<string> errores = new List<string>();
            string ruc = string.Empty;
            string razonSocial = string.Empty;
            List<SriComprobante> comprobantesConsultados = new List<SriComprobante>();
            HashSet<string> autorizacionesConsultadas = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            SriConsultaResumen resumen = new SriConsultaResumen
            {
                ErroresPorDia = new List<SriConsultaErrorDia>()
            };

            SriComprobantesApiClient client = null;
            try
            {
                client = new SriComprobantesApiClient();
            }
            catch (Exception ex)
            {
                RegistrarLogSri("Configuracion SRI API", ex);
                errores.Add(ex.Message);
            }

            if (client != null)
            {
                foreach (var mes in ObtenerMesesEnRango(fechaInicial, fechaFinal))
                {
                    cancelacion.ThrowIfCancellationRequested();
                    SriApiConsultaMesResultado respuestaMes;
                    try
                    {
                        respuestaMes = client.ConsultarMesAsync(
                            peticion.Usuario,
                            peticion.UsuarioAdicional,
                            peticion.Password,
                            mes.Key,
                            mes.Value,
                            peticion.TipoComprobante,
                            peticion.DescargarXml,
                            peticion.DescargarPdf,
                            cancelacion,
                            informarFecha,
                            detenerSiServicioNoDisponible).GetAwaiter().GetResult();
                    }
                    catch (Exception ex) when (!cancelacion.IsCancellationRequested)
                    {
                        RegistrarLogSri("Error consultando " + mes.Value.ToString("00", CultureInfo.InvariantCulture) + "/" + mes.Key.ToString(CultureInfo.InvariantCulture), ex);
                        errores.Add(mes.Value.ToString("00", CultureInfo.InvariantCulture) + "/" + mes.Key.ToString(CultureInfo.InvariantCulture) + ": " + ex.Message);
                        continue;
                    }

                    if (!string.IsNullOrWhiteSpace(respuestaMes.RUC))
                        ruc = respuestaMes.RUC;
                    if (!string.IsNullOrWhiteSpace(respuestaMes.RazonSocial))
                        razonSocial = respuestaMes.RazonSocial;

                    SincronizarArchivosApiEnCache(peticion.Usuario, respuestaMes.Comprobantes);
                    AgregarComprobantesSinDuplicar(comprobantesConsultados, autorizacionesConsultadas, respuestaMes.Comprobantes);
                    AcumularResumen(resumen, respuestaMes);

                    if (!string.IsNullOrWhiteSpace(respuestaMes.Mensaje))
                        errores.Add(mes.Value.ToString("00", CultureInfo.InvariantCulture) + "/" + mes.Key.ToString(CultureInfo.InvariantCulture) + ": " + respuestaMes.Mensaje);

                    if (respuestaMes.DetenerPorCredenciales)
                    {
                        resumen.CredencialesRechazadas = true;
                        break;
                    }
                    if (respuestaMes.RequiereVerificacionManual)
                    {
                        resumen.RequiereVerificacionManual = true;
                        break;
                    }
                    if (respuestaMes.ServicioNoDisponible)
                    {
                        resumen.ServicioNoDisponible = true;
                        resumen.PortalSinRespuesta = respuestaMes.PortalSinRespuesta;
                        break;
                    }
                }
            }

            SriConsultaRespuesta final2 = ConsultarRecibidosDesdeArchivos(peticion);
            if (comprobantesConsultados.Count > 0)
            {
                final2 = CombinarRespuestas(
                    final2,
                    new SriConsultaRespuesta
                    {
                        RUC = ruc,
                        RazonSocial = razonSocial,
                        listaComprobantes = comprobantesConsultados
                    });
            }

            final2.RUC = string.IsNullOrWhiteSpace(final2.RUC) ? ruc : final2.RUC;
            final2.RazonSocial = string.IsNullOrWhiteSpace(final2.RazonSocial) ? razonSocial : final2.RazonSocial;
            final2.NumeroComprobantes = "Total Comprobantes: " + final2.listaComprobantes.Count.ToString(CultureInfo.InvariantCulture);
            final2.ResumenConsulta = resumen;
            final2.Mensaje = ConstruirMensajeResumen(final2, resumen, errores);

            return final2;
        }

        static List<KeyValuePair<int, int>> ObtenerMesesEnRango(DateTime fechaInicial, DateTime fechaFinal)
        {
            List<KeyValuePair<int, int>> meses = new List<KeyValuePair<int, int>>();
            DateTime cursor = new DateTime(fechaInicial.Year, fechaInicial.Month, 1);
            DateTime limite = new DateTime(fechaFinal.Year, fechaFinal.Month, 1);
            while (cursor <= limite)
            {
                meses.Add(new KeyValuePair<int, int>(cursor.Year, cursor.Month));
                cursor = cursor.AddMonths(1);
            }
            return meses;
        }

        static bool ExisteMarcaMesConsultadoPublic(string usuario, int anio, int mes, int tipoComprobante)
        {
            if (!EsMesCerrado(anio, mes))
                return false;

            string archivo = ObtenerArchivoMarcaMesConsultadoPublic(usuario, anio, mes, tipoComprobante);
            if (!File.Exists(archivo))
                return false;

            if (TieneComprobantesEnCachePorMes(usuario, anio, mes, tipoComprobante))
                return true;

            try
            {
                File.Delete(archivo);
            }
            catch
            {
            }

            return false;
        }

        static void MarcarMesConsultadoPublic(string usuario, int anio, int mes, int tipoComprobante)
        {
            if (!EsMesCerrado(anio, mes))
                return;

            try
            {
                string archivo = ObtenerArchivoMarcaMesConsultadoPublic(usuario, anio, mes, tipoComprobante);
                if (!File.Exists(archivo))
                    File.WriteAllText(archivo, "ok");
            }
            catch
            {
            }
        }

        static void LimpiarMarcaMesConsultadoPublic(string usuario, int anio, int mes, int tipoComprobante)
        {
            try
            {
                string archivo = ObtenerArchivoMarcaMesConsultadoPublic(usuario, anio, mes, tipoComprobante);
                if (File.Exists(archivo))
                    File.Delete(archivo);
            }
            catch
            {
            }
        }

        static string ObtenerArchivoMarcaMesConsultadoPublic(string usuario, int anio, int mes, int tipoComprobante)
        {
            string nombreSeguro = new string((usuario ?? string.Empty)
                .Where(c => char.IsLetterOrDigit(c) || c == '_' || c == '-')
                .ToArray());
            string basePath = System.Web.HttpRuntime.AppDomainAppPath ?? AppDomain.CurrentDomain.BaseDirectory;
            string directorio = Path.Combine(basePath, "App_Data", "SriRecibidos", nombreSeguro, "_empty");
            if (!Directory.Exists(directorio))
                Directory.CreateDirectory(directorio);

            return Path.Combine(directorio,
                anio.ToString(CultureInfo.InvariantCulture) +
                mes.ToString("00", CultureInfo.InvariantCulture) +
                "_" + tipoComprobante.ToString(CultureInfo.InvariantCulture) + ".monthflag");
        }

        static bool EsMesCerrado(int anio, int mes)
        {
            DateTime actual = DateTime.Today;
            return anio < actual.Year || (anio == actual.Year && mes < actual.Month);
        }

        static bool TieneComprobantesEnCachePorMes(string usuario, int anio, int mes, int tipoComprobante)
        {
            string directorio = SriComprobantesXmlCache.ObtenerDirectorioTrabajo(usuario);
            if (!Directory.Exists(directorio))
                return false;

            foreach (string archivo in Directory.GetFiles(directorio, "*.xml", SearchOption.TopDirectoryOnly))
            {
                try
                {
                    string autorizacion = Path.GetFileNameWithoutExtension(archivo);
                    if (string.IsNullOrWhiteSpace(autorizacion) || autorizacion.Length < 8)
                        continue;

                    DateTime fechaArchivo;
                    if (!DateTime.TryParseExact(autorizacion.Substring(0, 8), "ddMMyyyy", CultureInfo.InvariantCulture, DateTimeStyles.None, out fechaArchivo))
                        continue;

                    if (fechaArchivo.Year != anio || fechaArchivo.Month != mes)
                        continue;

                    if (tipoComprobante <= 0)
                        return true;

                    SriComprobante comprobante = SriComprobantesXmlCache.ConstruirComprobanteDesdeArchivo(archivo);
                    if (comprobante != null && CoincideTipo(tipoComprobante, comprobante.TipoDocumento))
                        return true;
                }
                catch
                {
                }
            }

            return false;
        }

        static bool ObtenerFechaComprobante(SriComprobante comprobante, out DateTime fecha)
        {
            fecha = DateTime.MinValue;
            string autorizacion = comprobante == null ? string.Empty : comprobante.NumeroAutorizacion;
            if (!string.IsNullOrWhiteSpace(autorizacion) &&
                autorizacion.Length >= 8 &&
                DateTime.TryParseExact(autorizacion.Substring(0, 8), "ddMMyyyy", CultureInfo.InvariantCulture, DateTimeStyles.None, out fecha))
                return true;

            if (DateTime.TryParse((comprobante == null ? string.Empty : comprobante.FechaEmision) ?? string.Empty, out fecha))
                return true;

            return false;
        }

        static void AgregarComprobantesSinDuplicar(List<SriComprobante> destino, HashSet<string> autorizaciones, IEnumerable<SriComprobante> origen)
        {
            foreach (SriComprobante comprobante in origen ?? new List<SriComprobante>())
            {
                if (comprobante == null)
                    continue;

                string clave = string.IsNullOrWhiteSpace(comprobante.NumeroAutorizacion)
                    ? Guid.NewGuid().ToString("N")
                    : comprobante.NumeroAutorizacion.Trim();

                if (!autorizaciones.Add(clave))
                    continue;

                destino.Add(comprobante);
            }
        }

        static void SincronizarArchivosApiEnCache(string usuario, IEnumerable<SriComprobante> comprobantes)
        {
            string directorioDestino = SriComprobantesXmlCache.ObtenerDirectorioTrabajo(usuario);
            foreach (SriComprobante comprobante in comprobantes ?? new List<SriComprobante>())
            {
                try
                {
                    string origen = (comprobante == null ? string.Empty : comprobante.XmlLink) ?? string.Empty;
                    if (Uri.TryCreate(origen, UriKind.Absolute, out Uri referencia) && referencia.IsFile)
                        origen = referencia.LocalPath;
                    if (string.IsNullOrWhiteSpace(origen) || !File.Exists(origen) || !origen.EndsWith(".xml", StringComparison.OrdinalIgnoreCase))
                        continue;

                    string destino = Path.Combine(directorioDestino, Path.GetFileName(origen));
                    if (!File.Exists(destino))
                        File.Copy(origen, destino, false);

                    comprobante.XmlLink = destino;
                }
                catch
                {
                }
            }
        }

        static void AcumularResumen(SriConsultaResumen acumulado, SriApiConsultaMesResultado respuestaMes)
        {
            if (acumulado == null || respuestaMes == null)
                return;

            acumulado.TotalDiasConsultados += respuestaMes.TotalDiasConsultados;
            acumulado.DiasExitosos += respuestaMes.DiasExitosos;
            acumulado.DiasSinDatos += respuestaMes.DiasSinDatos;
            acumulado.DiasConError += respuestaMes.DiasConError;
            acumulado.TotalComprobantesEncontrados += respuestaMes.TotalComprobantesEncontrados;
            acumulado.TotalXmlProcesados += respuestaMes.TotalXmlProcesados;
            acumulado.TotalPdfProcesados += respuestaMes.TotalPdfProcesados;

            foreach (SriApiErrorDia error in respuestaMes.ErroresPorDia ?? new List<SriApiErrorDia>())
            {
                acumulado.ErroresPorDia.Add(new SriConsultaErrorDia
                {
                    Fecha = error.Fecha,
                    Mensaje = error.Mensaje
                });
            }
        }

        static string ConstruirMensajeResumen(SriConsultaRespuesta respuesta, SriConsultaResumen resumen, List<string> erroresMes)
        {
            List<string> partes = new List<string>();
            bool tieneResumen = resumen != null && resumen.TotalDiasConsultados > 0;

            if (tieneResumen)
            {
                partes.Add(
                    "Dias consultados: " + resumen.TotalDiasConsultados.ToString(CultureInfo.InvariantCulture) +
                    ". Exitosos: " + resumen.DiasExitosos.ToString(CultureInfo.InvariantCulture) +
                    ". Sin datos: " + resumen.DiasSinDatos.ToString(CultureInfo.InvariantCulture) +
                    ". Con error: " + resumen.DiasConError.ToString(CultureInfo.InvariantCulture) +
                    ". XML: " + resumen.TotalXmlProcesados.ToString(CultureInfo.InvariantCulture) + ".");
            }

            if (respuesta != null && respuesta.listaComprobantes != null)
                partes.Add("Comprobantes disponibles: " + respuesta.listaComprobantes.Count.ToString(CultureInfo.InvariantCulture) + ".");

            List<string> errores = new List<string>();
            foreach (SriConsultaErrorDia errorDia in (resumen == null ? null : resumen.ErroresPorDia) ?? new List<SriConsultaErrorDia>())
            {
                errores.Add(errorDia.Fecha.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture) + ": " + errorDia.Mensaje);
                if (errores.Count >= 3)
                    break;
            }

            foreach (string errorMes in erroresMes ?? new List<string>())
            {
                if (string.IsNullOrWhiteSpace(errorMes) || errores.Contains(errorMes))
                    continue;
                errores.Add(errorMes);
                if (errores.Count >= 3)
                    break;
            }

            if (errores.Count > 0)
                partes.Add("Errores: " + string.Join(" | ", errores.ToArray()));

            return string.Join(" ", partes.Where(a => !string.IsNullOrWhiteSpace(a)).ToArray()).Trim();
        }

        private static SriConsultaRespuesta ConsultarRetencionesAgenteDeclaracionIva(
            SriConsultaPeticion peticion,
            CancellationToken cancelacion)
        {
            DateTime fechaInicial;
            DateTime fechaFinal;
            if (!ObtenerRangoConsulta(peticion, out fechaInicial, out fechaFinal))
            {
                return new SriConsultaRespuesta
                {
                    listaComprobantes = new List<SriComprobante>(),
                    Mensaje = "El periodo consultado todavia no tiene dias transcurridos.",
                    NumeroComprobantes = "Total Comprobantes: 0"
                };
            }

            var periodos = ObtenerMesesEnRango(fechaInicial, fechaFinal)
                .Select(m => Tuple.Create(m.Key, m.Value))
                .ToList();
            if (periodos.Count == 0)
            {
                return new SriConsultaRespuesta
                {
                    listaComprobantes = new List<SriComprobante>(),
                    Mensaje = "No hay periodos validos para consultar.",
                    NumeroComprobantes = "Total Comprobantes: 0"
                };
            }

            if (peticion.ClienteId <= 0)
                throw new InvalidOperationException("ClienteId es obligatorio para consultar retenciones de Declaración de IVA mediante agente.");

            int dia = string.Equals(peticion.TipoPeriodo, "DIARIO", StringComparison.OrdinalIgnoreCase)
                ? peticion.DiaConsulta
                : 0;
            string idempotencyKey = string.Format(
                CultureInfo.InvariantCulture,
                "crm-decl-iva-c{0}-m{1}-{2}-d{3}",
                peticion.ClienteId,
                peticion.MovimientoId,
                string.Join("_", periodos.Select(p => p.Item1.ToString(CultureInfo.InvariantCulture) + p.Item2.ToString("00", CultureInfo.InvariantCulture))),
                dia);

            var enq = SriComprobantesApiClient.EncolarTrabajoAgenteAsync(
                0,
                peticion.MovimientoId,
                peticion.ClienteId,
                peticion.UsuarioSolicitanteId,
                peticion,
                periodos,
                cancelacion,
                idempotencyKey,
                dia).GetAwaiter().GetResult();

            if (!enq.Aceptado || string.IsNullOrWhiteSpace(enq.JobId))
                throw new InvalidOperationException("No se pudo encolar la consulta de retenciones en el agente SRI: " + enq.Mensaje);

            DateTime limite = DateTime.UtcNow.AddMinutes(15);
            SriAgentCrmJobStatusResultado ultimoEstado = null;
            while (DateTime.UtcNow < limite && !cancelacion.IsCancellationRequested)
            {
                System.Threading.Tasks.Task.Delay(TimeSpan.FromSeconds(4), cancelacion).GetAwaiter().GetResult();
                ultimoEstado = SriComprobantesApiClient.ConsultarEstadoTrabajoAgenteAsync(enq.JobId, cancelacion).GetAwaiter().GetResult();
                if (!ultimoEstado.Ok) continue;

                if (string.Equals(ultimoEstado.Estado, "COMPLETADO", StringComparison.OrdinalIgnoreCase)
                    || string.Equals(ultimoEstado.Estado, "FALLIDO", StringComparison.OrdinalIgnoreCase)
                    || string.Equals(ultimoEstado.Estado, "EXPIRADO", StringComparison.OrdinalIgnoreCase)
                    || string.Equals(ultimoEstado.Estado, "CANCELADO", StringComparison.OrdinalIgnoreCase))
                {
                    break;
                }
            }

            bool esCompletado = ultimoEstado != null && string.Equals(ultimoEstado.Estado, "COMPLETADO", StringComparison.OrdinalIgnoreCase);
            bool esFallidoConDocs = ultimoEstado != null
                && string.Equals(ultimoEstado.Estado, "FALLIDO", StringComparison.OrdinalIgnoreCase)
                && ultimoEstado.DocumentReferences != null
                && ultimoEstado.DocumentReferences.Count > 0;

            if (!esCompletado && !esFallidoConDocs)
            {
                string det = ultimoEstado != null && !string.IsNullOrWhiteSpace(ultimoEstado.ErrorMessage)
                    ? ultimoEstado.ErrorMessage
                    : "El agente SRI no completó la consulta de retenciones dentro del tiempo esperado.";
                throw new InvalidOperationException(det);
            }

            string basePath = HttpRuntime.AppDomainAppPath ?? AppDomain.CurrentDomain.BaseDirectory;
            string carpetaAppData = Path.Combine(basePath, "App_Data", "SriRecibidos");
            var sync = SriComprobantesApiClient.SincronizarDocumentosTrabajoAgenteAsync(
                enq.JobId, peticion.Usuario, ultimoEstado.DocumentReferences, carpetaAppData, cancelacion).GetAwaiter().GetResult();

            SriConsultaRespuesta respuesta = ConsultarRecibidosDesdeArchivos(peticion);
            if (!esCompletado && ultimoEstado != null && !string.IsNullOrWhiteSpace(ultimoEstado.ErrorMessage))
                respuesta.Mensaje = (respuesta.Mensaje ?? string.Empty) + " (" + ultimoEstado.ErrorMessage + ")";
            else if (string.IsNullOrWhiteSpace(respuesta.Mensaje))
                respuesta.Mensaje = string.Format(CultureInfo.InvariantCulture,
                    "Agente SRI: {0} XML nuevo(s), {1} existente(s).", sync.Sincronizados, sync.DuplicadosOmitidos);

            return respuesta;
        }

        public static SriConsultaRespuesta ConsultarRecibidosDesdeArchivos(SriConsultaPeticion peticion)
        {
            SriConsultaRespuesta respuesta = new SriConsultaRespuesta
            {
                listaComprobantes = new List<SriComprobante>()
            };

            DateTime fechaInicial;
            DateTime fechaFinal;
            if (!ObtenerRangoConsulta(peticion, out fechaInicial, out fechaFinal))
            {
                respuesta.NumeroComprobantes = "Total Comprobantes: 0";
                return respuesta;
            }

            HashSet<string> autorizaciones = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            AgregarComprobantesDesdeArchivos(peticion.Usuario, fechaInicial, fechaFinal, peticion.TipoComprobante, respuesta.listaComprobantes, autorizaciones);
            respuesta.listaComprobantes = OrdenarComprobantes(respuesta.listaComprobantes);
            respuesta.NumeroComprobantes = "Total Comprobantes: " + respuesta.listaComprobantes.Count.ToString(CultureInfo.InvariantCulture);
            return respuesta;
        }

        static bool ObtenerRangoConsulta(SriConsultaPeticion peticion, out DateTime fechaInicial, out DateTime fechaFinal)
        {
            fechaInicial = peticion == null ? DateTime.MinValue : peticion.Fecha.Date;
            fechaFinal = peticion == null
                ? DateTime.MinValue
                : (peticion.FechaHasta == DateTime.MinValue ? peticion.Fecha : peticion.FechaHasta).Date;

            if (fechaFinal < fechaInicial)
                throw new InvalidOperationException("La fecha final no puede ser menor a la fecha inicial.");

            DateTime hoy = DateTime.Today;
            if (fechaInicial > hoy)
                return false;

            if (fechaFinal > hoy)
                fechaFinal = hoy;

            return fechaFinal >= fechaInicial;
        }

        public static SriConsultaRespuesta CombinarRespuestas(SriConsultaRespuesta principal, SriConsultaRespuesta respaldo)
        {
            SriConsultaRespuesta combinada = new SriConsultaRespuesta
            {
                RUC = string.IsNullOrWhiteSpace(principal == null ? string.Empty : principal.RUC) ? (respaldo == null ? string.Empty : respaldo.RUC) : principal.RUC,
                RazonSocial = string.IsNullOrWhiteSpace(principal == null ? string.Empty : principal.RazonSocial) ? (respaldo == null ? string.Empty : respaldo.RazonSocial) : principal.RazonSocial,
                Mensaje = string.IsNullOrWhiteSpace(principal == null ? string.Empty : principal.Mensaje) ? (respaldo == null ? string.Empty : respaldo.Mensaje) : principal.Mensaje,
                ResumenConsulta = principal == null ? null : principal.ResumenConsulta,
                listaComprobantes = new List<SriComprobante>()
            };

            HashSet<string> autorizaciones = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (SriComprobante comprobante in (principal == null ? null : principal.listaComprobantes) ?? new List<SriComprobante>())
            {
                string clave = string.IsNullOrWhiteSpace(comprobante.NumeroAutorizacion) ? Guid.NewGuid().ToString("N") : comprobante.NumeroAutorizacion.Trim();
                if (autorizaciones.Add(clave))
                    combinada.listaComprobantes.Add(comprobante);
            }

            foreach (SriComprobante comprobante in (respaldo == null ? null : respaldo.listaComprobantes) ?? new List<SriComprobante>())
            {
                string clave = string.IsNullOrWhiteSpace(comprobante.NumeroAutorizacion) ? Guid.NewGuid().ToString("N") : comprobante.NumeroAutorizacion.Trim();
                if (autorizaciones.Add(clave))
                    combinada.listaComprobantes.Add(comprobante);
            }

            combinada.listaComprobantes = OrdenarComprobantes(combinada.listaComprobantes);
            combinada.NumeroComprobantes = "Total Comprobantes: " + combinada.listaComprobantes.Count.ToString(CultureInfo.InvariantCulture);
            return combinada;
        }

        static HashSet<DateTime> ObtenerFechasConDocumentos(List<SriComprobante> comprobantes)
        {
            HashSet<DateTime> fechas = new HashSet<DateTime>();
            foreach (SriComprobante comprobante in comprobantes ?? new List<SriComprobante>())
            {
                string autorizacion = comprobante == null ? string.Empty : comprobante.NumeroAutorizacion;
                if (string.IsNullOrWhiteSpace(autorizacion) || autorizacion.Length < 8)
                    continue;

                DateTime fecha;
                if (!DateTime.TryParseExact(autorizacion.Substring(0, 8), "ddMMyyyy", CultureInfo.InvariantCulture, DateTimeStyles.None, out fecha))
                    continue;

                fechas.Add(fecha.Date);
            }

            return fechas;
        }

        static string ObtenerDirectorioMarcasSinDocumentos(string usuario)
        {
            string basePath = HttpRuntime.AppDomainAppPath ?? AppDomain.CurrentDomain.BaseDirectory;
            string nombreSeguro = new string((usuario ?? string.Empty)
                .Where(c => char.IsLetterOrDigit(c) || c == '_' || c == '-')
                .ToArray());
            string directorio = Path.Combine(basePath, "App_Data", "SriRecibidos", nombreSeguro, "_empty");
            if (!Directory.Exists(directorio))
                Directory.CreateDirectory(directorio);
            return directorio;
        }

        static string ObtenerArchivoMarcaSinDocumentos(string usuario, DateTime fecha, int tipoComprobante)
        {
            return Path.Combine(
                ObtenerDirectorioMarcasSinDocumentos(usuario),
                fecha.ToString("yyyyMMdd", CultureInfo.InvariantCulture) + "_" + tipoComprobante.ToString(CultureInfo.InvariantCulture) + ".flag");
        }

        static bool ExisteMarcaDiaSinDocumentos(string usuario, DateTime fecha, int tipoComprobante)
        {
            return File.Exists(ObtenerArchivoMarcaSinDocumentos(usuario, fecha, tipoComprobante));
        }

        static void MarcarDiaSinDocumentos(string usuario, DateTime fecha, int tipoComprobante)
        {
            try
            {
                string archivo = ObtenerArchivoMarcaSinDocumentos(usuario, fecha, tipoComprobante);
                if (!File.Exists(archivo))
                    File.WriteAllText(archivo, "empty");
            }
            catch
            {
            }
        }

        static void LimpiarMarcaDiaSinDocumentos(string usuario, DateTime fecha, int tipoComprobante)
        {
            try
            {
                string archivo = ObtenerArchivoMarcaSinDocumentos(usuario, fecha, tipoComprobante);
                if (File.Exists(archivo))
                    File.Delete(archivo);
            }
            catch
            {
            }
        }

        internal static void RegistrarLogPlaywrightSri(string detalle, Exception ex)
        {
            RegistrarLogSri(detalle, ex);
        }

        static void RegistrarLogSri(string detalle, Exception ex)
        {
            try
            {
                string basePath = HttpRuntime.AppDomainAppPath ?? AppDomain.CurrentDomain.BaseDirectory;
                string directorio = Path.Combine(basePath, "App_Data", "SriRecibidos", "logs");
                if (!Directory.Exists(directorio))
                    Directory.CreateDirectory(directorio);

                string archivo = Path.Combine(directorio, "sri-" + DateTime.Now.ToString("yyyyMMdd", CultureInfo.InvariantCulture) + ".log");
                string contenido = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture) +
                                   " | " + detalle + Environment.NewLine +
                                   ex + Environment.NewLine +
                                   "--------------------------------------------------" + Environment.NewLine;
                File.AppendAllText(archivo, contenido);
            }
            catch
            {
            }
        }

        static void AgregarComprobantesDesdeArchivos(string usuario, DateTime fechaInicial, DateTime fechaFinal, int tipoComprobante, List<SriComprobante> destino, HashSet<string> autorizaciones)
        {
            string directorio = SriComprobantesXmlCache.ObtenerDirectorioTrabajo(usuario);
            if (!Directory.Exists(directorio))
                return;

            foreach (string archivo in Directory.GetFiles(directorio, "*.xml", SearchOption.TopDirectoryOnly))
            {
                try
                {
                    string autorizacion = Path.GetFileNameWithoutExtension(archivo);
                    if (string.IsNullOrWhiteSpace(autorizacion) || autorizacion.Length < 8)
                        continue;

                    DateTime fechaArchivo;
                    if (!DateTime.TryParseExact(autorizacion.Substring(0, 8), "ddMMyyyy", CultureInfo.InvariantCulture, DateTimeStyles.None, out fechaArchivo))
                        continue;

                    if (fechaArchivo.Date < fechaInicial || fechaArchivo.Date > fechaFinal)
                        continue;

                    if (!autorizaciones.Add(autorizacion))
                        continue;

                    SriComprobante comprobante = SriComprobantesXmlCache.ConstruirComprobanteDesdeArchivo(archivo);
                    if (comprobante == null)
                        continue;

                    if (tipoComprobante > 0 && !CoincideTipo(tipoComprobante, comprobante.TipoDocumento))
                        continue;

                    destino.Add(comprobante);
                }
                catch
                {
                }
            }
        }

        static bool CoincideTipo(int tipoComprobante, string tipoDocumento)
        {
            string tipo = (tipoDocumento ?? string.Empty).Trim().ToLowerInvariant();
            switch (tipoComprobante)
            {
                case 1: return tipo.Contains("factura");
                case 2: return tipo.Contains("liquid");
                case 3: return tipo.Contains("nota") && tipo.Contains("credito");
                case 4: return tipo.Contains("nota") && tipo.Contains("debito");
                case 5: return tipo.Contains("guia");
                case 6: return tipo.Contains("retencion");
                default: return true;
            }
        }

        static DateTime ParsearFechaOrden(string fecha)
        {
            DateTime valor;
            if (DateTime.TryParse(fecha, CultureInfo.InvariantCulture, DateTimeStyles.None, out valor))
                return valor;
            if (DateTime.TryParse(fecha, new CultureInfo("es-EC"), DateTimeStyles.None, out valor))
                return valor;
            return DateTime.MinValue;
        }

        static List<SriComprobante> OrdenarComprobantes(List<SriComprobante> comprobantes)
        {
            return (comprobantes ?? new List<SriComprobante>())
                .OrderBy(a => ObtenerPrioridadIdentificacion(a))
                .ThenByDescending(a => ParsearFechaOrden(a.FechaEmision))
                .ThenByDescending(a => a.NumeroAutorizacion)
                .ToList();
        }



        static int ObtenerPrioridadIdentificacion(SriComprobante comprobante)
        {
            string identificacion = LimpiarNumeroDocumento((comprobante == null ? string.Empty : comprobante.Identificacion) ?? string.Empty);
            if (string.IsNullOrWhiteSpace(identificacion))
                identificacion = LimpiarNumeroDocumento((comprobante == null ? string.Empty : comprobante.RucEmisor) ?? string.Empty);

            if (identificacion.Length >= 13)
                return 0;
            if (identificacion.Length == 10)
                return 1;
            return 2;
        }

        public static string ObtenerNombreComprobante(int tipoComprobante)
        {
            switch (tipoComprobante)
            {
                case 1: return "Factura";
                case 2: return "Liquidacion de compra";
                case 3: return "Nota de credito";
                case 4: return "Nota de debito";
                case 5: return "Guia de remision";
                case 6: return "Comprobante de retencion";
                default: return "Documento";
            }
        }

        public static SriDocumentoPrefill CrearPrefill(SriComprobante comprobante, int tipoComprobante)
        {
            switch (tipoComprobante)
            {
                case 1:
                    return CrearPrefillFactura(comprobante, tipoComprobante);
                case 3:
                    return CrearPrefillNotaCredito(comprobante, tipoComprobante);
                case 6:
                    return CrearPrefillRetencion(comprobante, tipoComprobante);
                default:
                    return null;
            }
        }

        public static string ObtenerDestinoInterno(int tipoComprobante)
        {
            switch (tipoComprobante)
            {
                case 1:
                case 3:
                    return "compras";
                case 6:
                    return "ventas";
                default:
                    return string.Empty;
            }
        }

        private static SriDocumentoPrefill CrearPrefillFactura(SriComprobante comprobante, int tipoComprobante)
        {
            var factura = comprobante.FacturaCabezera;
            if (factura == null || factura.InfoTributariaFactura == null || factura.InfoFactura == null)
                return null;

            var impuesto = factura.InfoFactura.TotalConImpuestos == null ? null : factura.InfoFactura.TotalConImpuestos.TotalImpuesto;
            var detalle = factura.DetallesFactura == null || factura.DetallesFactura.DetalleFacturas == null
                ? null
                : factura.DetallesFactura.DetalleFacturas.FirstOrDefault();

            return new SriDocumentoPrefill
            {
                TipoComprobante = tipoComprobante,
                TipoNombre = ObtenerNombreComprobante(tipoComprobante),
                NumeroAutorizacion = comprobante.NumeroAutorizacion,
                FechaEmision = factura.InfoFactura.FechaEmision,
                Serie = (factura.InfoTributariaFactura.Estab ?? string.Empty) + (factura.InfoTributariaFactura.PtoEmi ?? string.Empty),
                NumeroDocumento = factura.InfoTributariaFactura.Secuencial,
                Ruc = factura.InfoTributariaFactura.Ruc,
                RazonSocial = factura.InfoTributariaFactura.RazonSocial,
                Concepto = detalle == null ? string.Empty : detalle.Descripcion,
                BaseImponible = impuesto != null && !string.IsNullOrWhiteSpace(impuesto.BaseImponible)
                    ? impuesto.BaseImponible
                    : factura.InfoFactura.TotalSinImpuestos,
                Tarifa = impuesto == null ? string.Empty : impuesto.Tarifa,
                ValorImpuesto = impuesto == null ? "0" : impuesto.Valor
            };
        }

        private static SriDocumentoPrefill CrearPrefillNotaCredito(SriComprobante comprobante, int tipoComprobante)
        {
            var nota = comprobante.comNotaCredito;
            if (nota == null || nota.InfoTributaria == null || nota.InfoNotaCredito == null)
                return null;

            var impuesto = nota.InfoNotaCredito.TotalConImpuestos == null || nota.InfoNotaCredito.TotalConImpuestos.TotalImpuesto == null
                ? null
                : nota.InfoNotaCredito.TotalConImpuestos.TotalImpuesto.FirstOrDefault();
            var detalle = nota.Detalles == null || nota.Detalles.Detalle == null
                ? null
                : nota.Detalles.Detalle.FirstOrDefault();
            string numDocModificado = LimpiarNumeroDocumento(nota.InfoNotaCredito.NumDocModificado);

            return new SriDocumentoPrefill
            {
                TipoComprobante = tipoComprobante,
                TipoNombre = ObtenerNombreComprobante(tipoComprobante),
                NumeroAutorizacion = comprobante.NumeroAutorizacion,
                FechaEmision = nota.InfoNotaCredito.FechaEmision,
                Serie = (nota.InfoTributaria.Estab ?? string.Empty) + (nota.InfoTributaria.PtoEmi ?? string.Empty),
                NumeroDocumento = nota.InfoTributaria.Secuencial,
                Ruc = nota.InfoTributaria.Ruc,
                RazonSocial = nota.InfoTributaria.RazonSocial,
                Concepto = string.IsNullOrWhiteSpace(nota.InfoNotaCredito.Motivo) ? (detalle == null ? string.Empty : detalle.Descripcion) : nota.InfoNotaCredito.Motivo,
                BaseImponible = impuesto == null ? nota.InfoNotaCredito.TotalSinImpuestos : impuesto.BaseImponible,
                Tarifa = impuesto == null ? "0" : impuesto.Valor == "0" ? "0" : impuesto.Valor == null ? "0" : ObtenerTarifaNotaCredito(impuesto),
                ValorImpuesto = impuesto == null ? "0" : impuesto.Valor,
                SerieDocumentoRelacionado = numDocModificado.Length >= 6 ? numDocModificado.Substring(0, 6) : string.Empty,
                NumeroDocumentoRelacionado = numDocModificado.Length >= 15 ? numDocModificado.Substring(numDocModificado.Length - 9) : string.Empty
            };
        }

        private static SriDocumentoPrefill CrearPrefillRetencion(SriComprobante comprobante, int tipoComprobante)
        {
            var ret = comprobante.comRetencion;
            if (ret == null || ret.InfoTributaria == null || ret.InfoCompRetencion == null || ret.Impuestos == null || ret.Impuestos.Impuesto == null)
                return null;

            var impRenta = ret.Impuestos.Impuesto.FirstOrDefault(a => a != null && a.Codigo == "1");
            var impIva = ret.Impuestos.Impuesto.FirstOrDefault(a => a != null && a.Codigo == "2");
            var baseDoc = impIva ?? impRenta ?? ret.Impuestos.Impuesto.FirstOrDefault();
            string numDocSustento = LimpiarNumeroDocumento(baseDoc == null ? string.Empty : baseDoc.NumDocSustento);

            return new SriDocumentoPrefill
            {
                TipoComprobante = tipoComprobante,
                TipoNombre = ObtenerNombreComprobante(tipoComprobante),
                NumeroAutorizacion = comprobante.NumeroAutorizacion,
                FechaEmision = ret.InfoCompRetencion.FechaEmision,
                Serie = (ret.InfoTributaria.Estab ?? string.Empty) + (ret.InfoTributaria.PtoEmi ?? string.Empty),
                NumeroDocumento = ret.InfoTributaria.Secuencial,
                Ruc = ret.InfoTributaria.Ruc,
                RazonSocial = string.IsNullOrWhiteSpace(ret.InfoTributaria.RazonSocial) ? ret.InfoTributaria.NombreComercial : ret.InfoTributaria.RazonSocial,
                SerieDocumentoRelacionado = numDocSustento.Length >= 6 ? numDocSustento.Substring(0, 6) : string.Empty,
                NumeroDocumentoRelacionado = numDocSustento.Length >= 15 ? numDocSustento.Substring(numDocSustento.Length - 9) : string.Empty,
                BaseRetRenta = impRenta == null ? "0" : impRenta.BaseImponible,
                PorcentajeRetRenta = impRenta == null ? "0" : impRenta.PorcentajeRetener,
                ValorRetRenta = impRenta == null ? "0" : impRenta.ValorRetenido,
                BaseIva = impIva == null ? "0" : impIva.BaseImponible,
                PorcentajeRetIva = impIva == null ? "0" : impIva.PorcentajeRetener,
                ValorRetIva = impIva == null ? "0" : impIva.ValorRetenido
            };
        }

        private static string ObtenerTarifaNotaCredito(SriTotalImpuestoNotaCredito impuesto)
        {
            decimal valor;
            decimal baseImponible;
            if (!decimal.TryParse((impuesto == null ? string.Empty : impuesto.Valor) ?? "0", NumberStyles.Any, CultureInfo.InvariantCulture, out valor))
                return "0";
            if (!decimal.TryParse((impuesto == null ? string.Empty : impuesto.BaseImponible) ?? "0", NumberStyles.Any, CultureInfo.InvariantCulture, out baseImponible))
                return "0";
            if (baseImponible == 0)
                return "0";
            return Math.Round((valor / baseImponible) * 100m, 2).ToString(CultureInfo.InvariantCulture);
        }

        public static string LimpiarNumeroDocumento(string valor)
        {
            if (string.IsNullOrWhiteSpace(valor))
                return string.Empty;

            return new string(valor.Where(char.IsDigit).ToArray());
        }
    }

    [Serializable]
    public class SriConsultaPeticion
    {
        public string Usuario { get; set; }
        public string UsuarioAdicional { get; set; }
        public string Password { get; set; }
        public DateTime Fecha { get; set; }
        public DateTime FechaHasta { get; set; }
        public int TipoComprobante { get; set; }
        public int AnioConsulta { get; set; }
        public string TipoPeriodo { get; set; }
        public int MesConsulta { get; set; }
        public int DiaConsulta { get; set; }
        public int SemestreConsulta { get; set; }
        public int MesFiltro { get; set; }
        public bool DescargarXml { get; set; }
        public bool DescargarPdf { get; set; }
        public int ClienteId { get; set; }
        public int MovimientoId { get; set; }
        public int UsuarioSolicitanteId { get; set; }
    }

    [Serializable]
    public class SriConsultaRespuesta
    {
        public string RUC { get; set; }
        public string RazonSocial { get; set; }
        public string NumeroComprobantes { get; set; }
        public string Mensaje { get; set; }
        public SriConsultaResumen ResumenConsulta { get; set; }
        public List<SriComprobante> listaComprobantes { get; set; }
    }

    [Serializable]
    public class SriConsultaResumen
    {
        public bool CredencialesRechazadas { get; set; }
        public bool RequiereVerificacionManual { get; set; }
        public bool ServicioNoDisponible { get; set; }
        public bool PortalSinRespuesta { get; set; }
        public int TotalDiasConsultados { get; set; }
        public int DiasExitosos { get; set; }
        public int DiasSinDatos { get; set; }
        public int DiasConError { get; set; }
        public int TotalComprobantesEncontrados { get; set; }
        public int TotalXmlProcesados { get; set; }
        public int TotalPdfProcesados { get; set; }
        public List<SriConsultaErrorDia> ErroresPorDia { get; set; }
    }

    [Serializable]
    public class SriConsultaErrorDia
    {
        public DateTime Fecha { get; set; }
        public string Mensaje { get; set; }
    }

    [Serializable]
    public class SriComprobante
    {
        public string RucEmisor { get; set; }
        public string RazonSocial { get; set; }
        public string Identificacion { get; set; }
        public string TipoDocumento { get; set; }
        public string Serie { get; set; }
        public string NumeroDocumento { get; set; }
        public string NumeroFacturaVisible { get; set; }
        public string NumeroAutorizacion { get; set; }
        public string FechaEmision { get; set; }
        public string FechaAutorizacion { get; set; }
        public decimal BaseCero { get; set; }
        public decimal BaseIva { get; set; }
        public decimal Iva { get; set; }
        public string Concepto { get; set; }
        public decimal ImporteTotal { get; set; }
        public decimal Impuestos { get; set; }
        public decimal Total { get; set; }
        public string XmlLink { get; set; }
        public string PdfLink { get; set; }
        public string idDetalle { get; set; }
        public List<SriImpuestoDocumento> ImpuestosDocumento { get; set; }
        public List<string> ConceptosDetalle { get; set; }
        public SriFacturaXml FacturaCabezera { get; set; }
        public SriComprobanteRetencion comRetencion { get; set; }
        public SriNotaCredito comNotaCredito { get; set; }
    }

    [Serializable]
    public class SriImpuestoDocumento
    {
        public string CodigoPorcentaje { get; set; }
        public decimal BaseImponible { get; set; }
        public decimal Valor { get; set; }
        public decimal Tarifa { get; set; }
    }

    [Serializable]
    public class SriFacturaXml
    {
        public SriInfoTributariaFactura InfoTributariaFactura { get; set; }
        public SriInfoFactura InfoFactura { get; set; }
        public SriDetallesFactura DetallesFactura { get; set; }
    }

    [Serializable]
    public class SriInfoTributariaFactura
    {
        public string RazonSocial { get; set; }
        public string Ruc { get; set; }
        public string Estab { get; set; }
        public string PtoEmi { get; set; }
        public string Secuencial { get; set; }
    }

    [Serializable]
    public class SriInfoFactura
    {
        public string FechaEmision { get; set; }
        public string TotalSinImpuestos { get; set; }
        public SriTotalConImpuestosFactura TotalConImpuestos { get; set; }
    }

    [Serializable]
    public class SriTotalConImpuestosFactura
    {
        public SriTotalImpuestoFactura TotalImpuesto { get; set; }
    }

    [Serializable]
    public class SriTotalImpuestoFactura
    {
        public string BaseImponible { get; set; }
        public string Tarifa { get; set; }
        public string Valor { get; set; }
    }

    [Serializable]
    public class SriDetallesFactura
    {
        public List<SriDetalleFactura> DetalleFacturas { get; set; }
    }

    [Serializable]
    public class SriDetalleFactura
    {
        public string Descripcion { get; set; }
    }

    [Serializable]
    public class SriNotaCredito
    {
        public SriInfoTributariaNotaCredito InfoTributaria { get; set; }
        public SriInfoNotaCredito InfoNotaCredito { get; set; }
        public SriDetallesNotaCredito Detalles { get; set; }
    }

    [Serializable]
    public class SriInfoTributariaNotaCredito
    {
        public string RazonSocial { get; set; }
        public string Ruc { get; set; }
        public string Estab { get; set; }
        public string PtoEmi { get; set; }
        public string Secuencial { get; set; }
    }

    [Serializable]
    public class SriInfoNotaCredito
    {
        public string FechaEmision { get; set; }
        public string NumDocModificado { get; set; }
        public string TotalSinImpuestos { get; set; }
        public string Motivo { get; set; }
        public SriTotalConImpuestosNotaCredito TotalConImpuestos { get; set; }
    }

    [Serializable]
    public class SriTotalConImpuestosNotaCredito
    {
        public List<SriTotalImpuestoNotaCredito> TotalImpuesto { get; set; }
    }

    [Serializable]
    public class SriTotalImpuestoNotaCredito
    {
        public string BaseImponible { get; set; }
        public string Valor { get; set; }
    }

    [Serializable]
    public class SriDetallesNotaCredito
    {
        public List<SriDetalleNotaCredito> Detalle { get; set; }
    }

    [Serializable]
    public class SriDetalleNotaCredito
    {
        public string Descripcion { get; set; }
    }

    [Serializable]
    public class SriComprobanteRetencion
    {
        public SriInfoTributariaRetencion InfoTributaria { get; set; }
        public SriInfoCompRetencion InfoCompRetencion { get; set; }
        public SriImpuestosRetencion Impuestos { get; set; }
    }

    [Serializable]
    public class SriInfoTributariaRetencion
    {
        public string RazonSocial { get; set; }
        public string NombreComercial { get; set; }
        public string Ruc { get; set; }
        public string Estab { get; set; }
        public string PtoEmi { get; set; }
        public string Secuencial { get; set; }
    }

    [Serializable]
    public class SriInfoCompRetencion
    {
        public string FechaEmision { get; set; }
    }

    [Serializable]
    public class SriImpuestosRetencion
    {
        public List<SriImpuestoRetencion> Impuesto { get; set; }
    }

    [Serializable]
    public class SriImpuestoRetencion
    {
        public string Codigo { get; set; }
        public string BaseImponible { get; set; }
        public string PorcentajeRetener { get; set; }
        public string ValorRetenido { get; set; }
        public string NumDocSustento { get; set; }
    }

    [Serializable]
    public class SriDocumentoPrefill
    {
        public int TipoComprobante { get; set; }
        public string TipoNombre { get; set; }
        public string NumeroAutorizacion { get; set; }
        public string FechaEmision { get; set; }
        public string Serie { get; set; }
        public string NumeroDocumento { get; set; }
        public string Ruc { get; set; }
        public string RazonSocial { get; set; }
        public string Concepto { get; set; }
        public string BaseImponible { get; set; }
        public string Tarifa { get; set; }
        public string ValorImpuesto { get; set; }
        public string SerieDocumentoRelacionado { get; set; }
        public string NumeroDocumentoRelacionado { get; set; }
        public string BaseRetRenta { get; set; }
        public string PorcentajeRetRenta { get; set; }
        public string ValorRetRenta { get; set; }
        public string BaseIva { get; set; }
        public string PorcentajeRetIva { get; set; }
        public string ValorRetIva { get; set; }
    }
}
