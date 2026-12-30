using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Web.Hosting;

namespace AspxMvc.GestionTributaria
{
    /// <summary>
    /// Servicio desacoplado para la gestión del expediente documental inicial
    /// de devoluciones de renta (Fase 2 y Fase 3).
    /// </summary>
    public static class DevolucionDocumentalService
    {
        private static string CadenaConexion
        {
            get
            {
                return ConfigurationManager.ConnectionStrings["DB_9AE444_facturacionAvConnectionString"].ConnectionString;
            }
        }

        public static readonly string[] TiposPermitidos = new[]
        {
            "F701",
            "CARTA_AUTORIZACION",
            "CEDULA_PAPELETA",
            "CERT_BANCARIA",
            "ANEXO_SUSTENTO",
            "COMPROBANTE_SRI"
        };

        /// <summary>
        /// Comprueba que la orden de devolución exista antes de operar sobre su expediente.
        /// </summary>
        public static void ValidarOrdenExiste(int ordenId)
        {
            if (ordenId <= 0)
                throw new InvalidOperationException("Identificador de orden no válido.");

            using (var cn = new SqlConnection(CadenaConexion))
            using (var cmd = new SqlCommand("SELECT CASE WHEN EXISTS (SELECT 1 FROM dbo.GTORDENESDEVOLUCIONES WHERE Id = @ordenId) THEN 1 ELSE 0 END", cn))
            {
                cmd.Parameters.AddWithValue("@ordenId", ordenId);
                cn.Open();
                if (Convert.ToInt32(cmd.ExecuteScalar()) != 1)
                    throw new InvalidOperationException("La orden de devolución indicada no existe.");
            }
        }

        #region Verificación de Estructura DDL (Bloque 3 / T-3.7)

        /// <summary>
        /// Evalúa la bandera de existencia de la estructura y lanza la excepción documentada si no existe (T-3.7).
        /// </summary>
        public static void EvaluarEstructura(bool existe)
        {
            if (!existe)
            {
                throw new InvalidOperationException("Falta ejecutar /db/20261021_001_expediente_devolucion_documento.sql. Contacte al DBA.");
            }
        }

        /// <summary>
        /// Comprueba que la tabla dbo.GTExpedienteDevolucionDocumento exista en la base de datos.
        /// </summary>
        public static void VerificarEstructura()
        {
            using (var cn = new SqlConnection(CadenaConexion))
            using (var cmd = new SqlCommand("SELECT CASE WHEN OBJECT_ID('dbo.GTExpedienteDevolucionDocumento','U') IS NULL THEN 0 ELSE 1 END", cn))
            {
                cn.Open();
                int existe = Convert.ToInt32(cmd.ExecuteScalar());
                EvaluarEstructura(existe == 1);
            }
        }

        #endregion

        #region Reglas de Negocio Puras y Validaciones de Archivos (T-2.1 a T-2.3, T-2.13, T-2.14)

        /// <summary>
        /// Valida que el tipo de documento pertenezca al catálogo permitido antes de tocar BD (T-2.13).
        /// </summary>
        public static void ValidarTipoDocumento(string tipoDoc)
        {
            tipoDoc = (tipoDoc ?? string.Empty).Trim().ToUpperInvariant();
            if (!TiposPermitidos.Contains(tipoDoc))
                throw new InvalidOperationException("Tipo de documento no admitido: " + tipoDoc);
        }

        /// <summary>
        /// La carta de autorización validada es el respaldo registrado de la aceptación del reclamo.
        /// </summary>
        public static bool TieneAceptacionReclamoRegistrada(string estadoCartaAutorizacion)
        {
            return string.Equals((estadoCartaAutorizacion ?? string.Empty).Trim(), "VALIDADO", StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>
        /// Valida extensión, contenido no vacío, tamaño máximo (10MB) y magic bytes (%PDF).
        /// </summary>
        public static void ValidarArchivo(string nombreArchivo, byte[] contenido)
        {
            if (contenido == null || contenido.Length == 0)
                throw new InvalidOperationException("El contenido del archivo está vacío.");

            // Validación de tamaño máximo: 10 MB (10 * 1024 * 1024 bytes) (T-2.2)
            if (contenido.Length > 10 * 1024 * 1024)
                throw new InvalidOperationException("El archivo excede el tamaño máximo permitido de 10 MB.");

            // Validación de extensión
            string extension = Path.GetExtension(nombreArchivo ?? string.Empty).ToLowerInvariant();
            if (extension != ".pdf")
                throw new InvalidOperationException("Solo se permiten archivos en formato PDF (.pdf).");

            // Validación de Magic Bytes (%PDF = 0x25, 0x50, 0x44, 0x46) (T-2.3)
            if (contenido.Length < 4 ||
                contenido[0] != 0x25 ||
                contenido[1] != 0x50 ||
                contenido[2] != 0x44 ||
                contenido[3] != 0x46)
            {
                throw new InvalidOperationException("El archivo no es un documento PDF válido (cabecera corrupta o formato incompatible).");
            }
        }

        /// <summary>
        /// Valida el comprobante de presentación al SRI (PDF obligatorio, máx. 5MB, Magic Bytes %PDF) (Fase 4 / B2).
        /// </summary>
        public static void ValidarComprobanteSri(string nombreArchivo, byte[] contenido)
        {
            if (contenido == null || contenido.Length == 0)
                throw new InvalidOperationException("El contenido del comprobante está vacío.");

            if (contenido.Length > 5 * 1024 * 1024)
                throw new InvalidOperationException("El comprobante excede el tamaño máximo permitido de 5 MB.");

            ValidarArchivo(nombreArchivo, contenido);
        }

        /// <summary>
        /// Calcula el hash criptográfico SHA-256 en formato hexadecimal mayúsculas.
        /// </summary>
        public static string CalcularHashSha256(byte[] contenido)
        {
            if (contenido == null) return string.Empty;
            using (var sha = SHA256.Create())
            {
                return BitConverter.ToString(sha.ComputeHash(contenido)).Replace("-", "").ToUpperInvariant();
            }
        }

        /// <summary>
        /// Valida la validez de una transición de estado en la máquina documental (T-2.5, T-2.8, T-2.10, T-2.11, T-2.12).
        /// </summary>
        public static void ValidarTransicion(string estadoActual, string nuevoEstado, string motivo = null)
        {
            estadoActual = (estadoActual ?? string.Empty).Trim().ToUpperInvariant();
            nuevoEstado = (nuevoEstado ?? string.Empty).Trim().ToUpperInvariant();

            if (nuevoEstado == "FIRMADO")
            {
                if (estadoActual == "VALIDADO")
                    throw new InvalidOperationException("No se puede marcar como firmado un documento que ya fue validado formalmente.");
                if (estadoActual == "RECHAZADO")
                    throw new InvalidOperationException("No se puede marcar como firmado un documento que fue rechazado.");
                if (estadoActual != "PENDIENTE_FIRMA" && estadoActual != "FIRMADO")
                    throw new InvalidOperationException("Transición inválida hacia FIRMADO desde el estado " + estadoActual);
            }
            else if (nuevoEstado == "VALIDADO")
            {
                if (estadoActual == "VALIDADO")
                    throw new InvalidOperationException("El documento ya se encuentra validado.");
                if (estadoActual == "PENDIENTE_FIRMA")
                    throw new InvalidOperationException("El documento debe ser firmado antes de proceder con su validación.");
                if (estadoActual == "RECHAZADO")
                    throw new InvalidOperationException("No se puede validar un documento que fue rechazado.");
                if (estadoActual != "FIRMADO")
                    throw new InvalidOperationException("Solo se pueden validar documentos en estado FIRMADO.");
            }
            else if (nuevoEstado == "RECHAZADO")
            {
                if (estadoActual == "VALIDADO")
                    throw new InvalidOperationException("No se puede rechazar un documento que ya fue validado formalmente.");
                if (estadoActual == "RECHAZADO")
                    throw new InvalidOperationException("El documento ya se encuentra rechazado.");
                if (string.IsNullOrWhiteSpace(motivo))
                    throw new InvalidOperationException("Debe ingresar obligatoriamente un motivo para rechazar el documento.");
            }
            else
            {
                throw new InvalidOperationException("Transición de estado no admitida.");
            }
        }

        /// <summary>
        /// Comprueba la integridad física del archivo en disco respecto al hash SHA-256 en base de datos (T-2.14).
        /// </summary>
        public static bool VerificarConsistenciaArchivo(string rutaVirtual, string hashEsperado)
        {
            if (string.IsNullOrWhiteSpace(rutaVirtual) || string.IsNullOrWhiteSpace(hashEsperado)) return false;
            try
            {
                if (AspxMvc.Clases.OneDriveStorageService.EsReferencia(rutaVirtual))
                {
                    byte[] datosNube = AspxMvc.Clases.OneDriveStorageService.DescargarBytes(rutaVirtual);
                    if (datosNube == null || datosNube.Length == 0) return false;
                    using (var sha = SHA256.Create())
                    {
                        string hashActual = BitConverter.ToString(sha.ComputeHash(datosNube)).Replace("-", "");
                        return string.Equals(hashActual, hashEsperado, StringComparison.OrdinalIgnoreCase);
                    }
                }
                using (var archivo = new FileStream(MapearArchivoDocumento(rutaVirtual), FileMode.Open, FileAccess.Read, FileShare.Read))
                using (var sha = SHA256.Create())
                {
                    if (archivo.Length == 0) return false;
                    string hashActual = BitConverter.ToString(sha.ComputeHash(archivo)).Replace("-", "");
                    return string.Equals(hashActual, hashEsperado, StringComparison.OrdinalIgnoreCase);
                }
            }
            catch (IOException) { return false; }
            catch (UnauthorizedAccessException) { return false; }
        }

        private static string MapearArchivoDocumento(string ruta)
        {
            if (!HostingEnvironment.IsHosted && Path.IsPathRooted(ruta)) return Path.GetFullPath(ruta);
            string fisica = HostingEnvironment.MapPath(ruta);
            return Path.GetFullPath(string.IsNullOrEmpty(fisica)
                ? Path.Combine(AppDomain.CurrentDomain.BaseDirectory, ruta.TrimStart('~', '/', '\\')) : fisica);
        }

        internal static void ExigirRespaldoDocumento(int ordenId, string tipo, string ruta, string hash)
        {
            ValidarTipoDocumento(tipo);
            if (AspxMvc.Clases.OneDriveStorageService.EsReferencia(ruta))
            {
                if (ordenId <= 0 || !VerificarConsistenciaArchivo(ruta, hash))
                    throw new InvalidOperationException("El documento " + tipo + " no tiene un respaldo íntegro en la nube para esta orden. Revise el archivo y su hash antes de avanzar.");
                return;
            }
            string carpeta = "~/Documentos/OrdenesDevoluciones/" + ordenId + "/" + tipo + "/";
            if (ordenId <= 0 || string.IsNullOrWhiteSpace(ruta) || !ruta.StartsWith(carpeta, StringComparison.OrdinalIgnoreCase)
                || !MapearArchivoDocumento(ruta).StartsWith(MapearArchivoDocumento(carpeta).TrimEnd(Path.DirectorySeparatorChar)
                    + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase)
                || !VerificarConsistenciaArchivo(ruta, hash))
                throw new InvalidOperationException("El documento " + tipo + " no tiene un respaldo íntegro de esta orden. Revise el archivo y su hash antes de avanzar.");
        }

        internal static string NombreArchivoUnico(string tipo, string nombreSeguro)
        {
            return DateTime.Now.ToString("yyyyMMdd_HHmmss") + "_" + tipo + "_" + Guid.NewGuid().ToString("N") + "_" + nombreSeguro;
        }

        internal static void EscribirArchivoNuevo(string ruta, byte[] contenido)
        {
            bool creado = false;
            try
            {
                using (var archivo = new FileStream(ruta, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                {
                    creado = true;
                    archivo.Write(contenido, 0, contenido.Length);
                }
            }
            catch (Exception ex)
            {
                EliminarArchivoCreado(ruta, creado, ex);
                throw;
            }
        }

        internal static void EliminarArchivoCreado(string ruta, bool creadoPorOperacion, Exception errorOriginal)
        {
            if (!creadoPorOperacion) return;
            if (AspxMvc.Clases.OneDriveStorageService.EsReferencia(ruta))
            {
                AspxMvc.Clases.OneDriveStorageService.EliminarSiExiste(ruta);
                return;
            }
            try { File.Delete(ruta); }
            catch (IOException ex) { throw new IOException("Falló el registro y la limpieza del archivo nuevo; requiere revisión manual.", new AggregateException(errorOriginal, ex)); }
            catch (UnauthorizedAccessException ex) { throw new IOException("Falló el registro y la limpieza del archivo nuevo; requiere revisión manual.", new AggregateException(errorOriginal, ex)); }
        }

        /// <summary>
        /// Determina si un perfil tiene autorización para validar o rechazar según D-10 / R2.
        /// Reutiliza el catálogo nativo del CRM (Admins 1, 7, 13 o Área Análisis perfiles 4, 10).
        /// </summary>
        public static bool EsPerfilAutorizadoValidacion(int perfil)
        {
            if (perfil == 1 || perfil == 7 || perfil == 13) return true;
            return OrdenesDevolucionesGestionService.PerfilDelArea(perfil, "ANALISIS");
        }

        #endregion

        #region Carga y Almacenamiento Documental (T-2.1 a T-2.4)

        /// <summary>
        /// Sube y registra un documento en el expediente de la orden.
        /// </summary>
        public static int SubirDocumento(int ordenId, string tipoDoc, string nombreArchivo, byte[] contenido, int usuario)
        {
            // T-2.13: Validación antes de tocar BD
            ValidarTipoDocumento(tipoDoc);
            tipoDoc = tipoDoc.Trim().ToUpperInvariant();
            bool cargaObligatoriaRenta = tipoDoc == "CEDULA_PAPELETA" || tipoDoc == "F701" || tipoDoc == "CARTA_AUTORIZACION";

            VerificarEstructura();
            ValidarOrdenExiste(ordenId);
            OrdenesDevolucionesGestionService.ExigirAccesoDocumental(ordenId, usuario, tipoDoc != "COMPROBANTE_SRI", cargaObligatoriaRenta);

            if (ordenId <= 0)
                throw new InvalidOperationException("Identificador de orden no válido.");

            // Validaciones puras de archivo (tamaño, extensión y magic bytes)
            if (tipoDoc == "COMPROBANTE_SRI")
                ValidarComprobanteSri(nombreArchivo, contenido);
            else
                ValidarArchivo(nombreArchivo, contenido);

            // Cálculo de Hash SHA-256 (T-2.1)
            string hashSha256 = CalcularHashSha256(contenido);

            // Preparación de almacenamiento físico en disco (~/Documentos/OrdenesDevoluciones/{ordenId}/{tipoDoc}/)
            string nombreSeguro = Path.GetFileName(nombreArchivo ?? "documento.pdf");
            string nombreFinalArchivo = NombreArchivoUnico(tipoDoc, nombreSeguro);
            string carpetaRelativa = string.Format("~/Documentos/OrdenesDevoluciones/{0}/{1}/", ordenId, tipoDoc);
            
            string carpetaFisica = HostingEnvironment.MapPath(carpetaRelativa);
            if (string.IsNullOrEmpty(carpetaFisica))
            {
                carpetaFisica = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Documentos", "OrdenesDevoluciones", ordenId.ToString(), tipoDoc);
            }

            if (!Directory.Exists(carpetaFisica))
            {
                Directory.CreateDirectory(carpetaFisica);
            }

            string rutaFisicaArchivo = Path.Combine(carpetaFisica, nombreFinalArchivo);
            int cliExp = AspxMvc.Clases.OneDriveStorageService.ResolverClientePorOrden(ordenId);
            string rutaVirtualGuardar = null;

            bool archivoCreadoPorOperacion = false;
            bool commitIntentado = false;
            try
            {
                rutaVirtualGuardar = cliExp > 0
                    ? AspxMvc.Clases.OneDriveStorageService.SubirBytesCliente(cliExp, "DEVOLUCIONES", nombreFinalArchivo, contenido)
                    : AspxMvc.Clases.OneDriveStorageService.SubirBytesSinCliente("DEVOLUCIONES", tipoDoc, nombreFinalArchivo, contenido);
                rutaFisicaArchivo = rutaVirtualGuardar;
                archivoCreadoPorOperacion = true;
                OrdenesDevolucionesGestionService.ExigirAccesoDocumental(ordenId, usuario, tipoDoc != "COMPROBANTE_SRI", cargaObligatoriaRenta);
                using (var cn = new SqlConnection(CadenaConexion))
                {
                    cn.Open();
                    using (var tx = cn.BeginTransaction())
                    using (var cmd = new SqlCommand(@"
INSERT INTO dbo.GTExpedienteDevolucionDocumento
(OrdenId, TipoDocumento, NombreArchivo, RutaArchivo, HashSha256, EstadoDocumento, FechaCarga, UsuarioCarga, EsRequisitoBloqueante, FechaRegistro)
VALUES
(@ordenId, @tipoDoc, @nombreArchivo, @rutaArchivo, @hashSha256, 'FIRMADO', GETDATE(), @usuario, 1, GETDATE());
SELECT SCOPE_IDENTITY();", cn, tx))
                    {
                        cmd.Parameters.AddWithValue("@ordenId", ordenId);
                        cmd.Parameters.AddWithValue("@tipoDoc", tipoDoc);
                        cmd.Parameters.AddWithValue("@nombreArchivo", nombreSeguro);
                        cmd.Parameters.AddWithValue("@rutaArchivo", rutaVirtualGuardar);
                        cmd.Parameters.AddWithValue("@hashSha256", hashSha256);
                        cmd.Parameters.AddWithValue("@usuario", usuario);

                        object identity = cmd.ExecuteScalar();
                        int id = Convert.ToInt32(identity);
                        commitIntentado = true;
                        tx.Commit();
                        return id;
                    }
                }
            }
            catch (Exception ex)
            {
                if (commitIntentado)
                    throw new InvalidOperationException("El resultado del registro SQL es incierto. Se conservó el archivo nuevo; revise el expediente antes de reintentar.", ex);
                EliminarArchivoCreado(rutaFisicaArchivo, archivoCreadoPorOperacion, ex);

                // T-2.4: Captura de restricción de unicidad UQ_GTExpediente_Orden_Tipo (error 2627 o 2601)
                var sql = ex as SqlException;
                if (sql != null && (sql.Number == 2627 || sql.Number == 2601))
                {
                    throw new InvalidOperationException("Ya existe un documento del tipo " + tipoDoc + " registrado para esta orden. Elimine o sustituya el existente.", ex);
                }
                throw;
            }
        }

        #endregion

        #region Eliminación Documental

        /// <summary>
        /// Elimina un documento del expediente y su archivo físico, preservando el resto.
        /// </summary>
        public static void EliminarDocumento(int documentoId, int ordenId, int usuario)
        {
            VerificarEstructura();
            ValidarOrdenExiste(ordenId);
            OrdenesDevolucionesGestionService.ExigirAccesoDocumental(ordenId, usuario, true);

            string tipoDocumento;
            string rutaVirtual;
            string hashSha256;
            string rutaFisica;
            string rutaTemporal;
            bool archivoMovido = false;

            using (var cn = new SqlConnection(CadenaConexion))
            {
                cn.Open();
                using (var tx = cn.BeginTransaction(IsolationLevel.Serializable))
                {
                    using (var cmd = new SqlCommand(@"
SELECT TipoDocumento, RutaArchivo, HashSha256
FROM dbo.GTExpedienteDevolucionDocumento WITH (UPDLOCK, HOLDLOCK)
WHERE Id = @id AND OrdenId = @orden;", cn, tx))
                    {
                        cmd.Parameters.AddWithValue("@id", documentoId);
                        cmd.Parameters.AddWithValue("@orden", ordenId);
                        using (var dr = cmd.ExecuteReader())
                        {
                            if (!dr.Read())
                                throw new InvalidOperationException("El documento no existe o no pertenece a esta devolución.");
                            tipoDocumento = Convert.ToString(dr["TipoDocumento"]);
                            rutaVirtual = Convert.ToString(dr["RutaArchivo"]);
                            hashSha256 = Convert.ToString(dr["HashSha256"]);
                        }
                    }

                    ExigirRespaldoDocumento(ordenId, tipoDocumento, rutaVirtual, hashSha256);
                    rutaFisica = MapearArchivoDocumento(rutaVirtual);
                    rutaTemporal = rutaFisica + ".deleting-" + Guid.NewGuid().ToString("N");

                    try
                    {
                        File.Move(rutaFisica, rutaTemporal);
                        archivoMovido = true;

                        using (var cmdDelete = new SqlCommand(@"
DELETE FROM dbo.GTExpedienteDevolucionDocumento
WHERE Id = @id AND OrdenId = @orden;", cn, tx))
                        {
                            cmdDelete.Parameters.AddWithValue("@id", documentoId);
                            cmdDelete.Parameters.AddWithValue("@orden", ordenId);
                            if (cmdDelete.ExecuteNonQuery() != 1)
                                throw new InvalidOperationException("El documento no pudo eliminarse de la devolución.");
                        }

                        tx.Commit();
                    }
                    catch
                    {
                        if (archivoMovido && File.Exists(rutaTemporal))
                        {
                            try { File.Move(rutaTemporal, rutaFisica); }
                            catch { }
                        }
                        throw;
                    }
                }
            }

            if (archivoMovido && File.Exists(rutaTemporal))
            {
                try { File.Delete(rutaTemporal); }
                catch (Exception ex)
                {
                    System.Diagnostics.Trace.TraceWarning("No se pudo eliminar el archivo temporal del documento {0}: {1}", documentoId, ex.Message);
                }
            }
        }

        #endregion

        #region Ciclo de Vida y Transiciones de Estado (T-2.5 a T-2.12)

        /// <summary>
        /// Marca un documento como FIRMADO tras la recepción de la firma del cliente (T-2.5).
        /// </summary>
        public static void MarcarFirmado(int documentoId, int ordenId, int usuario)
        {
            VerificarEstructura();
            OrdenesDevolucionesGestionService.ExigirAccesoDocumental(ordenId, usuario, true);

            using (var cn = new SqlConnection(CadenaConexion))
            {
                cn.Open();
                using (var tx = cn.BeginTransaction(IsolationLevel.Serializable))
                {
                    string estadoActual = ObtenerEstadoDocumento(cn, tx, documentoId, ordenId, true);
                    if (estadoActual == "FIRMADO") { tx.Commit(); return; }
                    ValidarTransicion(estadoActual, "FIRMADO");
                    using (var cmdUpdate = new SqlCommand(@"
UPDATE dbo.GTExpedienteDevolucionDocumento
SET EstadoDocumento = 'FIRMADO',
    FechaCarga = ISNULL(FechaCarga, GETDATE()),
    UsuarioCarga = @usuario
WHERE Id = @id AND OrdenId = @orden AND EstadoDocumento = @estado;", cn, tx))
                    {
                        cmdUpdate.Parameters.AddWithValue("@id", documentoId);
                        cmdUpdate.Parameters.AddWithValue("@orden", ordenId);
                        cmdUpdate.Parameters.AddWithValue("@estado", estadoActual);
                        cmdUpdate.Parameters.AddWithValue("@usuario", usuario);
                        if (cmdUpdate.ExecuteNonQuery() != 1)
                            throw new InvalidOperationException("El documento cambió de estado o no pertenece a la orden indicada.");
                    }
                    tx.Commit();
                }
            }
        }

        /// <summary>
        /// Valida formalmente un documento por un usuario con rol autorizado (T-2.6, T-2.7, T-2.10, T-2.11).
        /// </summary>
        public static void ValidarDocumento(int documentoId, int ordenId, int usuario, string rol = "ANALISIS")
        {
            VerificarEstructura();
            VerificarPermisoValidacion(usuario, rol);
            OrdenesDevolucionesGestionService.ExigirAccesoDocumental(ordenId, usuario, true);

            using (var cn = new SqlConnection(CadenaConexion))
            {
                cn.Open();
                using (var tx = cn.BeginTransaction(IsolationLevel.Serializable))
                {
                    string estadoActual = ObtenerEstadoDocumento(cn, tx, documentoId, ordenId, true);
                    ValidarTransicion(estadoActual, "VALIDADO");
                    using (var cmdUpdate = new SqlCommand(@"
UPDATE dbo.GTExpedienteDevolucionDocumento
SET EstadoDocumento = 'VALIDADO',
    FechaValidacion = GETDATE(),
    UsuarioValido = @usuario,
    ObservacionesRechazo = NULL
WHERE Id = @id AND OrdenId = @orden AND EstadoDocumento = @estado;", cn, tx))
                    {
                        cmdUpdate.Parameters.AddWithValue("@id", documentoId);
                        cmdUpdate.Parameters.AddWithValue("@orden", ordenId);
                        cmdUpdate.Parameters.AddWithValue("@estado", estadoActual);
                        cmdUpdate.Parameters.AddWithValue("@usuario", usuario);
                        if (cmdUpdate.ExecuteNonQuery() != 1)
                            throw new InvalidOperationException("El documento cambió de estado o no pertenece a la orden indicada.");
                    }
                    tx.Commit();
                }
            }
        }

        /// <summary>
        /// Rechaza un documento exigiendo un motivo obligatorio (T-2.8, T-2.9).
        /// </summary>
        public static void RechazarDocumento(int documentoId, int ordenId, int usuario, string rol, string motivoObligatorio)
        {
            VerificarEstructura();
            VerificarPermisoValidacion(usuario, rol);
            OrdenesDevolucionesGestionService.ExigirAccesoDocumental(ordenId, usuario, true);

            if (string.IsNullOrWhiteSpace(motivoObligatorio))
                throw new InvalidOperationException("Debe ingresar obligatoriamente un motivo para rechazar el documento.");

            motivoObligatorio = motivoObligatorio.Trim();

            using (var cn = new SqlConnection(CadenaConexion))
            {
                cn.Open();
                using (var tx = cn.BeginTransaction(IsolationLevel.Serializable))
                {
                    string estadoActual = ObtenerEstadoDocumento(cn, tx, documentoId, ordenId);
                    ValidarTransicion(estadoActual, "RECHAZADO", motivoObligatorio);
                    using (var cmdUpdate = new SqlCommand(@"
UPDATE dbo.GTExpedienteDevolucionDocumento
SET EstadoDocumento = 'RECHAZADO',
    FechaValidacion = GETDATE(),
    UsuarioValido = @usuario,
    ObservacionesRechazo = @motivo
WHERE Id = @id AND OrdenId = @orden AND EstadoDocumento = @estado;", cn, tx))
                    {
                        cmdUpdate.Parameters.AddWithValue("@id", documentoId);
                        cmdUpdate.Parameters.AddWithValue("@orden", ordenId);
                        cmdUpdate.Parameters.AddWithValue("@estado", estadoActual);
                        cmdUpdate.Parameters.AddWithValue("@usuario", usuario);
                        cmdUpdate.Parameters.AddWithValue("@motivo", motivoObligatorio);
                        if (cmdUpdate.ExecuteNonQuery() != 1)
                            throw new InvalidOperationException("El documento cambió de estado o no pertenece a la orden indicada.");
                    }
                    tx.Commit();
                }
            }
        }

        /// <summary>
        /// Sobrecarga de rechazo con rol por defecto 'ANALISIS'.
        /// </summary>
        public static void RechazarDocumento(int documentoId, int ordenId, int usuario, string motivoObligatorio)
        {
            RechazarDocumento(documentoId, ordenId, usuario, "ANALISIS", motivoObligatorio);
        }

        private static string ObtenerEstadoDocumento(SqlConnection cn, SqlTransaction tx, int documentoId, int ordenId, bool verificarArchivo = false)
        {
            using (var cmd = new SqlCommand(@"SELECT OrdenId,EstadoDocumento,TipoDocumento,RutaArchivo,HashSha256
FROM dbo.GTExpedienteDevolucionDocumento WITH (UPDLOCK,HOLDLOCK)
WHERE Id=@id;", cn, tx))
            {
                cmd.Parameters.AddWithValue("@id", documentoId);
                using (var dr = cmd.ExecuteReader())
                {
                    if (!dr.Read()) throw new InvalidOperationException("Documento no encontrado.");
                    int ordenDocumento = Convert.ToInt32(dr["OrdenId"]);
                    if (!DocumentoPerteneceAOrden(ordenDocumento, ordenId))
                        throw new InvalidOperationException("El documento no pertenece a la orden indicada.");
                    if (verificarArchivo)
                        ExigirRespaldoDocumento(ordenId, Convert.ToString(dr["TipoDocumento"]), Convert.ToString(dr["RutaArchivo"]), Convert.ToString(dr["HashSha256"]));
                    return Convert.ToString(dr["EstadoDocumento"]);
                }
            }
        }

        internal static bool DocumentoPerteneceAOrden(int ordenDocumento, int ordenSolicitada)
        {
            return ordenDocumento > 0 && ordenSolicitada > 0 && ordenDocumento == ordenSolicitada;
        }

        #endregion

        #region Compuerta y Validación de Requisitos para Análisis (Fase 3 / T-3.1 a T-3.3)

        /// <summary>
        /// Estructura de resultado de validación de expediente para pase a análisis.
        /// </summary>
        public sealed class ResultadoValidacionRequisitos
        {
            public bool EsValido { get; set; }
            public List<string> Faltantes { get; set; }

            public ResultadoValidacionRequisitos()
            {
                Faltantes = new List<string>();
            }
        }

        /// <summary>
        /// Evalúa la lista de pares (TipoDocumento, EstadoDocumento) contra los requisitos bloqueantes.
        /// COMPROBANTE_SRI NO es bloqueante en fase de análisis inicial (Fase 4 / B3).
        /// </summary>
        public static ResultadoValidacionRequisitos EvaluarRequisitosAnalisis(IEnumerable<KeyValuePair<string, string>> documentos)
        {
            return EvaluarRequisitosAnalisis(documentos, true);
        }

        public static ResultadoValidacionRequisitos EvaluarRequisitosAnalisis(IEnumerable<KeyValuePair<string, string>> documentos, bool requiereDocumentosRenta)
        {
            var resultado = new ResultadoValidacionRequisitos();
            if (!requiereDocumentosRenta)
            {
                resultado.EsValido = true;
                return resultado;
            }

            bool f701Validado = false;
            bool cartaValidada = false;

            if (documentos != null)
            {
                foreach (var doc in documentos)
                {
                    // COMPROBANTE_SRI no bloquea el pase a análisis (B3)
                    if (string.Equals(doc.Key, "COMPROBANTE_SRI", StringComparison.OrdinalIgnoreCase))
                    {
                        continue;
                    }

                    if (string.Equals(doc.Key, "F701", StringComparison.OrdinalIgnoreCase) &&
                        (string.Equals(doc.Value, "VALIDADO", StringComparison.OrdinalIgnoreCase) || string.Equals(doc.Value, "FIRMADO", StringComparison.OrdinalIgnoreCase)))
                    {
                        f701Validado = true;
                    }
                    if (string.Equals(doc.Key, "CARTA_AUTORIZACION", StringComparison.OrdinalIgnoreCase) &&
                        (string.Equals(doc.Value, "VALIDADO", StringComparison.OrdinalIgnoreCase) || string.Equals(doc.Value, "FIRMADO", StringComparison.OrdinalIgnoreCase)))
                    {
                        cartaValidada = true;
                    }
                }
            }

            if (!f701Validado)
                resultado.Faltantes.Add("Formulario 701 (debe estar en estado FIRMADO o VALIDADO)");

            if (!cartaValidada)
                resultado.Faltantes.Add("Carta de Autorización (debe estar en estado FIRMADO o VALIDADO)");

            resultado.EsValido = resultado.Faltantes.Count == 0;
            return resultado;
        }

        /// <summary>
        /// Valida si una orden cuenta con todos los documentos obligatorios validados (T-3.1 a T-3.3).
        /// </summary>
        public static ResultadoValidacionRequisitos ValidarRequisitosAnalisis(int ordenId)
        {
            VerificarEstructura();

            var lista = new List<KeyValuePair<string, string>>();
            var erroresArchivo = new List<string>();

            using (var cn = new SqlConnection(CadenaConexion))
            using (var cmd = new SqlCommand(@"
SELECT TipoDocumento, CASE WHEN EstadoDocumento = 'PENDIENTE_FIRMA' THEN 'FIRMADO' ELSE EstadoDocumento END AS EstadoDocumento, RutaArchivo, HashSha256
FROM dbo.GTExpedienteDevolucionDocumento
WHERE OrdenId = @ordenId AND EsRequisitoBloqueante = 1 AND TipoDocumento <> 'COMPROBANTE_SRI';", cn))
            {
                cmd.Parameters.AddWithValue("@ordenId", ordenId);
                cn.Open();

                using (var dr = cmd.ExecuteReader())
                {
                    while (dr.Read())
                    {
                        string tipo = Convert.ToString(dr["TipoDocumento"]);
                        string estado = Convert.ToString(dr["EstadoDocumento"]);
                        lista.Add(new KeyValuePair<string, string>(tipo, estado));
                        if (estado == "VALIDADO" || estado == "FIRMADO")
                        {
                            try { ExigirRespaldoDocumento(ordenId, tipo, Convert.ToString(dr["RutaArchivo"]), Convert.ToString(dr["HashSha256"])); }
                            catch (InvalidOperationException ex) { erroresArchivo.Add(ex.Message); }
                        }
                    }
                }
            }

            var resultado = EvaluarRequisitosAnalisis(lista);
            resultado.Faltantes.AddRange(erroresArchivo);
            resultado.EsValido = resultado.EsValido && erroresArchivo.Count == 0;
            return resultado;
        }

        /// <summary>
        /// Valida los requisitos de expediente documental a partir del identificador de la venta.
        /// </summary>
        public static ResultadoValidacionRequisitos ValidarRequisitosAnalisisPorVenta(int ventaId)
        {
            int ordenId = ObtenerOrdenIdPorVenta(ventaId);
            if (ordenId <= 0)
            {
                var r = new ResultadoValidacionRequisitos();
                r.EsValido = false;
                r.Faltantes.Add("Orden de devolución no encontrada para la venta especificada");
                return r;
            }

            string servicio;
            using (var cn = new SqlConnection(CadenaConexion))
            using (var cmd = new SqlCommand(@"
SELECT TOP 1 S.descripcion
FROM dbo.GTORDENESDEVOLUCIONES O
JOIN dbo.GTCLIENTESSERVICIOS V ON V.sec = O.VentaId
JOIN dbo.GTSERVICIOS S ON S.idServicio = V.idServicio
WHERE O.Id = @ordenId;", cn))
            {
                cmd.Parameters.AddWithValue("@ordenId", ordenId);
                cn.Open();
                servicio = Convert.ToString(cmd.ExecuteScalar());
            }

            if (string.IsNullOrWhiteSpace(servicio))
            {
                var r = new ResultadoValidacionRequisitos();
                r.EsValido = false;
                r.Faltantes.Add("No se pudo determinar el servicio de la orden");
                return r;
            }

            bool requiereDocumentosRenta = OrdenesDevolucionesService.EsServicioRentaPorDescripcion(servicio);
            if (!requiereDocumentosRenta)
                return EvaluarRequisitosAnalisis(Enumerable.Empty<KeyValuePair<string, string>>(), false);

            return ValidarRequisitosAnalisis(ordenId);
        }

        #endregion

        #region Consultas y Utilidades

        /// <summary>
        /// Obtiene el ID de orden a partir del ID de venta de forma segura.
        /// </summary>
        public static int ObtenerOrdenIdPorVenta(int ventaId)
        {
            using (var cn = new SqlConnection(CadenaConexion))
            using (var cmd = new SqlCommand("SELECT TOP 1 Id FROM dbo.GTORDENESDEVOLUCIONES WHERE VentaId = @venta ORDER BY Id DESC", cn))
            {
                cmd.Parameters.AddWithValue("@venta", ventaId);
                cn.Open();
                object val = cmd.ExecuteScalar();
                return (val == null || val == DBNull.Value) ? 0 : Convert.ToInt32(val);
            }
        }

        /// <summary>
        /// Obtiene la lista de documentos registrados para una orden en un DataTable.
        /// </summary>
        private static void ActualizarPendientesFirmaAFirmado(int ordenId)
        {
            try
            {
                using (var cn = new SqlConnection(CadenaConexion))
                using (var upCmd = new SqlCommand("UPDATE dbo.GTExpedienteDevolucionDocumento SET EstadoDocumento = 'FIRMADO' WHERE OrdenId = @ordenId AND EstadoDocumento = 'PENDIENTE_FIRMA';", cn))
                {
                    upCmd.Parameters.AddWithValue("@ordenId", ordenId);
                    cn.Open();
                    upCmd.ExecuteNonQuery();
                }
            }
            catch { }
        }

        public static DataTable ObtenerDocumentosPorOrden(int ordenId)
        {
            VerificarEstructura();

            using (var cn = new SqlConnection(CadenaConexion))
            using (var cmd = new SqlCommand(@"
SELECT 
    d.Id,
    d.OrdenId,
    d.TipoDocumento,
    d.NombreArchivo,
    d.RutaArchivo,
    d.HashSha256,
    CASE WHEN d.EstadoDocumento = 'PENDIENTE_FIRMA' THEN 'FIRMADO' ELSE d.EstadoDocumento END AS EstadoDocumento,
    d.FechaCarga,
    ISNULL(uCarga.usu_nombre, 'Sistema') AS UsuarioCargaNombre,
    d.FechaValidacion,
    ISNULL(uVal.usu_nombre, '') AS UsuarioValidoNombre,
    d.ObservacionesRechazo,
    d.EsRequisitoBloqueante
FROM dbo.GTExpedienteDevolucionDocumento d
LEFT JOIN dbo.Usuario uCarga ON uCarga.usu_secuencial = d.UsuarioCarga
LEFT JOIN dbo.Usuario uVal ON uVal.usu_secuencial = d.UsuarioValido
WHERE d.OrdenId = @ordenId
ORDER BY d.Id ASC;", cn))
            {
                cmd.Parameters.AddWithValue("@ordenId", ordenId);
                using (var da = new SqlDataAdapter(cmd))
                {
                    var dt = new DataTable();
                    da.Fill(dt);
                    return dt;
                }
            }
        }

        /// <summary>
        /// Obtiene la lista de documentos registrados para una orden a partir del ID de venta.
        /// </summary>
        public static DataTable ObtenerDocumentosPorVenta(int ventaId)
        {
            int ordenId = ObtenerOrdenIdPorVenta(ventaId);
            if (ordenId <= 0)
                return new DataTable();

            ActualizarPendientesFirmaAFirmado(ordenId);
            return ObtenerDocumentosPorOrden(ordenId);
        }

        /// <summary>
        /// Verifica permisos del usuario reutilizando las reglas nativas del CRM (R2 / D-10).
        /// </summary>
        public static void VerificarPermisoValidacion(int usuario, string area = "ANALISIS")
        {
            using (var cn = new SqlConnection(CadenaConexion))
            using (var cmd = new SqlCommand("SELECT tipoUsuario FROM dbo.Usuario WHERE usu_secuencial = @usuario AND usu_estado = 'A';", cn))
            {
                cmd.Parameters.AddWithValue("@usuario", usuario);
                cn.Open();
                object resultado = cmd.ExecuteScalar();
                if (resultado == null || resultado == DBNull.Value)
                    throw new InvalidOperationException("Usuario no encontrado o inactivo.");

                int perfil = Convert.ToInt32(resultado);
                if (!EsPerfilAutorizadoValidacion(perfil))
                {
                    throw new InvalidOperationException("Su perfil no está autorizado para validar o rechazar documentos del expediente (requiere rol de Análisis o Administrador).");
                }
            }
        }

        /// <summary>
        /// Registra o actualiza el comprobante de presentación SRI en GTExpedienteDevolucionDocumento en estado VALIDADO (Fase 4 / C2.4).
        /// </summary>
        public static int GuardarComprobanteSri(int ordenId, string nombreArchivo, byte[] contenido, int usuario)
        {
            VerificarEstructura();
            ValidarOrdenExiste(ordenId);
            OrdenesDevolucionesGestionService.ExigirAccesoDocumental(ordenId, usuario, false);

            if (ordenId <= 0)
                throw new InvalidOperationException("Identificador de orden no válido.");

            ValidarComprobanteSri(nombreArchivo, contenido);

            string hashSha256 = CalcularHashSha256(contenido);
            string tipoDoc = "COMPROBANTE_SRI";
            string nombreSeguro = Path.GetFileName(nombreArchivo ?? "comprobante_sri.pdf");
            string nombreFinalArchivo = NombreArchivoUnico(tipoDoc, nombreSeguro);
            string carpetaRelativa = string.Format("~/Documentos/OrdenesDevoluciones/{0}/{1}/", ordenId, tipoDoc);

            string carpetaFisica = HostingEnvironment.MapPath(carpetaRelativa);
            if (string.IsNullOrEmpty(carpetaFisica))
            {
                carpetaFisica = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Documentos", "OrdenesDevoluciones", ordenId.ToString(), tipoDoc);
            }

            string rutaFisicaArchivo = Path.Combine(carpetaFisica, nombreFinalArchivo);
            int cliSri = AspxMvc.Clases.OneDriveStorageService.ResolverClientePorOrden(ordenId);
            string rutaVirtualGuardar = null;

            bool archivoCreadoPorOperacion = false;
            bool commitIntentado = false;
            bool commitConfirmado = false;

            try
            {
                rutaVirtualGuardar = cliSri > 0
                    ? AspxMvc.Clases.OneDriveStorageService.SubirBytesCliente(cliSri, "DEVOLUCIONES", nombreFinalArchivo, contenido)
                    : AspxMvc.Clases.OneDriveStorageService.SubirBytesSinCliente("DEVOLUCIONES", tipoDoc, nombreFinalArchivo, contenido);
                rutaFisicaArchivo = rutaVirtualGuardar;
                archivoCreadoPorOperacion = true;

                OrdenesDevolucionesGestionService.ExigirAccesoDocumental(ordenId, usuario, false);
                using (var cn = new SqlConnection(CadenaConexion))
                {
                    cn.Open();
                    using (var tx = cn.BeginTransaction())
                    {
                        int docExistenteId = 0;
                        using (var cmdSelect = new SqlCommand("SELECT Id FROM dbo.GTExpedienteDevolucionDocumento WHERE OrdenId=@ordenId AND TipoDocumento='COMPROBANTE_SRI'", cn, tx))
                        {
                            cmdSelect.Parameters.AddWithValue("@ordenId", ordenId);
                            object val = cmdSelect.ExecuteScalar();
                            if (val != null && val != DBNull.Value) docExistenteId = Convert.ToInt32(val);
                        }

                        if (docExistenteId > 0)
                        {
                            using (var cmdUpdate = new SqlCommand(@"
UPDATE dbo.GTExpedienteDevolucionDocumento
SET NombreArchivo = @nombreArchivo,
    RutaArchivo = @rutaArchivo,
    HashSha256 = @hashSha256,
    EstadoDocumento = 'VALIDADO',
    FechaCarga = GETDATE(),
    UsuarioCarga = @usuario,
    FechaValidacion = GETDATE(),
    UsuarioValido = @usuario,
    ObservacionesRechazo = NULL,
    EsRequisitoBloqueante = 0
WHERE Id = @id AND OrdenId = @ordenId AND TipoDocumento = 'COMPROBANTE_SRI';", cn, tx))
                            {
                                cmdUpdate.Parameters.AddWithValue("@id", docExistenteId);
                                cmdUpdate.Parameters.AddWithValue("@ordenId", ordenId);
                                cmdUpdate.Parameters.AddWithValue("@nombreArchivo", nombreSeguro);
                                cmdUpdate.Parameters.AddWithValue("@rutaArchivo", rutaVirtualGuardar);
                                cmdUpdate.Parameters.AddWithValue("@hashSha256", hashSha256);
                                cmdUpdate.Parameters.AddWithValue("@usuario", usuario);
                                if (cmdUpdate.ExecuteNonQuery() != 1)
                                    throw new InvalidOperationException("El comprobante cambió o dejó de pertenecer a la orden antes de actualizarse.");
                                commitIntentado = true;
                                tx.Commit();
                                commitConfirmado = true;
                                return docExistenteId;
                            }
                        }
                        else
                        {
                            using (var cmdInsert = new SqlCommand(@"
INSERT INTO dbo.GTExpedienteDevolucionDocumento
(OrdenId, TipoDocumento, NombreArchivo, RutaArchivo, HashSha256, EstadoDocumento, FechaCarga, UsuarioCarga, FechaValidacion, UsuarioValido, EsRequisitoBloqueante, FechaRegistro)
VALUES
(@ordenId, 'COMPROBANTE_SRI', @nombreArchivo, @rutaArchivo, @hashSha256, 'VALIDADO', GETDATE(), @usuario, GETDATE(), @usuario, 0, GETDATE());
SELECT SCOPE_IDENTITY();", cn, tx))
                            {
                                cmdInsert.Parameters.AddWithValue("@ordenId", ordenId);
                                cmdInsert.Parameters.AddWithValue("@nombreArchivo", nombreSeguro);
                                cmdInsert.Parameters.AddWithValue("@rutaArchivo", rutaVirtualGuardar);
                                cmdInsert.Parameters.AddWithValue("@hashSha256", hashSha256);
                                cmdInsert.Parameters.AddWithValue("@usuario", usuario);
                                object identity = cmdInsert.ExecuteScalar();
                                int nuevoId = Convert.ToInt32(identity);
                                commitIntentado = true;
                                tx.Commit();
                                commitConfirmado = true;
                                return nuevoId;
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                if (commitIntentado)
                {
                    if (!commitConfirmado)
                        throw new InvalidOperationException("El resultado del registro SQL es incierto. El archivo se conservó para evitar dejar una referencia sin archivo; verifique el comprobante antes de reintentar.", ex);
                    throw;
                }

                EliminarArchivoCreado(rutaFisicaArchivo, archivoCreadoPorOperacion, ex);

                throw;
            }
        }

        /// <summary>
        /// Comprueba si una orden cuenta con un comprobante SRI registrado en estado VALIDADO.
        /// </summary>
        public static bool TieneComprobanteSriValidado(int ordenId)
        {
            using (var cn = new SqlConnection(CadenaConexion))
            {
                cn.Open();
                return TieneComprobanteSriValidado(cn, null, ordenId);
            }
        }

        internal static bool TieneComprobanteSriValidado(SqlConnection cn, SqlTransaction tx, int ordenId)
        {
            using (var cmd = new SqlCommand(@"SELECT RutaArchivo,HashSha256 FROM dbo.GTExpedienteDevolucionDocumento WITH(HOLDLOCK)
WHERE OrdenId=@ordenId AND TipoDocumento='COMPROBANTE_SRI' AND EstadoDocumento='VALIDADO';", cn, tx))
            {
                cmd.Parameters.AddWithValue("@ordenId", ordenId);
                using (var dr = cmd.ExecuteReader())
                {
                    if (!dr.Read()) return false;
                    ExigirRespaldoDocumento(ordenId, "COMPROBANTE_SRI", Convert.ToString(dr["RutaArchivo"]), Convert.ToString(dr["HashSha256"]));
                    return true;
                }
            }
        }

        internal sealed class ComprobanteSriSnapshot
        {
            public int Id { get; set; }
            public string NombreArchivo { get; set; }
            public string RutaArchivo { get; set; }
            public string HashSha256 { get; set; }
            public string EstadoDocumento { get; set; }
            public DateTime? FechaCarga { get; set; }
            public int? UsuarioCarga { get; set; }
            public DateTime? FechaValidacion { get; set; }
            public int? UsuarioValido { get; set; }
            public string ObservacionesRechazo { get; set; }
            public bool EsRequisitoBloqueante { get; set; }
        }

        internal static ComprobanteSriSnapshot ObtenerComprobanteSri(int ordenId, int? documentoId = null)
        {
            VerificarEstructura();

            using (var cn = new SqlConnection(CadenaConexion))
            using (var cmd = new SqlCommand(@"
SELECT TOP 1 Id, NombreArchivo, RutaArchivo, HashSha256, EstadoDocumento,
       FechaCarga, UsuarioCarga, FechaValidacion, UsuarioValido,
       ObservacionesRechazo, EsRequisitoBloqueante
FROM dbo.GTExpedienteDevolucionDocumento
WHERE OrdenId = @ordenId AND TipoDocumento = 'COMPROBANTE_SRI'"
                + (documentoId.HasValue ? " AND Id = @id" : "")
                + " ORDER BY Id DESC;", cn))
            {
                cmd.Parameters.AddWithValue("@ordenId", ordenId);
                if (documentoId.HasValue)
                    cmd.Parameters.AddWithValue("@id", documentoId.Value);

                cn.Open();
                using (var dr = cmd.ExecuteReader())
                {
                    if (!dr.Read())
                        return null;

                    return new ComprobanteSriSnapshot
                    {
                        Id = Convert.ToInt32(dr["Id"]),
                        NombreArchivo = Convert.ToString(dr["NombreArchivo"]),
                        RutaArchivo = Convert.ToString(dr["RutaArchivo"]),
                        HashSha256 = dr["HashSha256"] == DBNull.Value ? null : Convert.ToString(dr["HashSha256"]),
                        EstadoDocumento = Convert.ToString(dr["EstadoDocumento"]),
                        FechaCarga = dr["FechaCarga"] == DBNull.Value ? (DateTime?)null : Convert.ToDateTime(dr["FechaCarga"]),
                        UsuarioCarga = dr["UsuarioCarga"] == DBNull.Value ? (int?)null : Convert.ToInt32(dr["UsuarioCarga"]),
                        FechaValidacion = dr["FechaValidacion"] == DBNull.Value ? (DateTime?)null : Convert.ToDateTime(dr["FechaValidacion"]),
                        UsuarioValido = dr["UsuarioValido"] == DBNull.Value ? (int?)null : Convert.ToInt32(dr["UsuarioValido"]),
                        ObservacionesRechazo = dr["ObservacionesRechazo"] == DBNull.Value ? null : Convert.ToString(dr["ObservacionesRechazo"]),
                        EsRequisitoBloqueante = Convert.ToBoolean(dr["EsRequisitoBloqueante"])
                    };
                }
            }
        }

        internal static void RestaurarComprobanteSri(int ordenId, ComprobanteSriSnapshot anterior, ComprobanteSriSnapshot nuevo)
        {
            if (nuevo == null || string.IsNullOrWhiteSpace(nuevo.RutaArchivo))
                throw new InvalidOperationException("No se dispone de la referencia del comprobante recién guardado para restaurarlo.");

            using (var cn = new SqlConnection(CadenaConexion))
            {
                cn.Open();
                using (var tx = cn.BeginTransaction())
                {
                    try
                    {
                        int filas;
                        if (anterior == null)
                        {
                            using (var cmd = new SqlCommand(@"
DELETE FROM dbo.GTExpedienteDevolucionDocumento
WHERE Id = @id AND OrdenId = @ordenId AND TipoDocumento = 'COMPROBANTE_SRI' AND RutaArchivo = @rutaNueva;", cn, tx))
                            {
                                cmd.Parameters.AddWithValue("@id", nuevo.Id);
                                cmd.Parameters.AddWithValue("@ordenId", ordenId);
                                cmd.Parameters.AddWithValue("@rutaNueva", nuevo.RutaArchivo);
                                filas = cmd.ExecuteNonQuery();
                            }
                        }
                        else
                        {
                            using (var cmd = new SqlCommand(@"
UPDATE dbo.GTExpedienteDevolucionDocumento
SET NombreArchivo = @nombre,
    RutaArchivo = @ruta,
    HashSha256 = @hash,
    EstadoDocumento = @estado,
    FechaCarga = @fechaCarga,
    UsuarioCarga = @usuarioCarga,
    FechaValidacion = @fechaValidacion,
    UsuarioValido = @usuarioValido,
    ObservacionesRechazo = @observaciones,
    EsRequisitoBloqueante = @bloqueante
WHERE Id = @id AND OrdenId = @ordenId AND TipoDocumento = 'COMPROBANTE_SRI' AND RutaArchivo = @rutaNueva;", cn, tx))
                            {
                                cmd.Parameters.AddWithValue("@nombre", anterior.NombreArchivo);
                                cmd.Parameters.AddWithValue("@ruta", anterior.RutaArchivo);
                                cmd.Parameters.AddWithValue("@hash", (object)anterior.HashSha256 ?? DBNull.Value);
                                cmd.Parameters.AddWithValue("@estado", anterior.EstadoDocumento);
                                cmd.Parameters.AddWithValue("@fechaCarga", (object)anterior.FechaCarga ?? DBNull.Value);
                                cmd.Parameters.AddWithValue("@usuarioCarga", (object)anterior.UsuarioCarga ?? DBNull.Value);
                                cmd.Parameters.AddWithValue("@fechaValidacion", (object)anterior.FechaValidacion ?? DBNull.Value);
                                cmd.Parameters.AddWithValue("@usuarioValido", (object)anterior.UsuarioValido ?? DBNull.Value);
                                cmd.Parameters.AddWithValue("@observaciones", (object)anterior.ObservacionesRechazo ?? DBNull.Value);
                                cmd.Parameters.AddWithValue("@bloqueante", anterior.EsRequisitoBloqueante);
                                cmd.Parameters.AddWithValue("@id", nuevo.Id);
                                cmd.Parameters.AddWithValue("@ordenId", ordenId);
                                cmd.Parameters.AddWithValue("@rutaNueva", nuevo.RutaArchivo);
                                filas = cmd.ExecuteNonQuery();
                            }
                        }

                        if (filas != 1)
                            throw new InvalidOperationException("El comprobante cambió durante el envío; no se restauró automáticamente.");

                        tx.Commit();
                    }
                    catch
                    {
                        tx.Rollback();
                        throw;
                    }
                }
            }

            if (anterior == null || !string.Equals(anterior.RutaArchivo, nuevo.RutaArchivo, StringComparison.OrdinalIgnoreCase))
            {
                string rutaFisica = MapearRutaFisicaComprobante(nuevo.RutaArchivo);
                if (File.Exists(rutaFisica))
                    File.Delete(rutaFisica);
            }
        }

        private static string MapearRutaFisicaComprobante(string rutaVirtual)
        {
            string ruta = HostingEnvironment.MapPath(rutaVirtual);
            if (!string.IsNullOrEmpty(ruta))
                return ruta;

            string relativa = (rutaVirtual ?? string.Empty).Replace("~/", string.Empty).Replace('/', Path.DirectorySeparatorChar);
            return Path.Combine(AppDomain.CurrentDomain.BaseDirectory, relativa);
        }

        #endregion
    }
}
