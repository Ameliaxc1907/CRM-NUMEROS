using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Globalization;
using System.Linq;
using Newtonsoft.Json;

namespace AspxMvc.GestionTributaria
{
    public sealed class CertificadoFirmadoAuditDto
    {
        public int Id { get; set; }
        public int OrdenId { get; set; }
        public int VentaId { get; set; }
        public int? DocumentoContableId { get; set; }
        public string NombreArchivo { get; set; }
        public string RutaArchivo { get; set; }
        public string HashSha256 { get; set; }
        public long TamanoBytes { get; set; }
        public string EstadoClasificacion { get; set; }
        public bool TieneFirmaDigital { get; set; }
        public bool IntegridadValida { get; set; }
        public bool CadenaConfianzaValida { get; set; }
        public bool VigenciaEnFirmaValida { get; set; }
        public string EstadoRevocacion { get; set; }
        public bool CoincideIdentidadCliente { get; set; }
        public int CantidadFirmas { get; set; }
        public string FirmanteNombre { get; set; }
        public string FirmanteIdentificacion { get; set; }
        public string EntidadCertificadora { get; set; }
        public string NumeroSerieCertificado { get; set; }
        public DateTime? FechaFirma { get; set; }
        public DateTime? FechaSelloTiempo { get; set; }
        public string MotivoInvalidez { get; set; }
        public string DetalleTecnicoJson { get; set; }
        public int UsuarioId { get; set; }
        public string UsuarioNombre { get; set; }
        public DateTime FechaRecepcion { get; set; }
        public int? UsuarioRevisionId { get; set; }
        public string UsuarioRevisionNombre { get; set; }
        public DateTime? FechaRevision { get; set; }
        public string ObservacionRevision { get; set; }
    }

    public static class CertificadoFirmadoRentaService
    {
        public const string CodigoTipoFirmado = "CERTIFICADO_DOC_FIRMADO";

        public static bool TablaExiste()
        {
            using (var cn = new SqlConnection(AnalisisDocumentalRentaService.CadenaConexion))
            {
                cn.Open();
                using (var cmd = new SqlCommand("SELECT CASE WHEN OBJECT_ID(N'dbo.GTRentaCertificadoFirmadoValidacion', N'U') IS NOT NULL THEN 1 ELSE 0 END", cn))
                    return Convert.ToInt32(cmd.ExecuteScalar(), CultureInfo.InvariantCulture) == 1;
            }
        }

        public static CertificadoFirmadoAuditDto RecibirYValidarCertificadoFirmado(
            ContextoOrdenRentaFlujoDto ctx,
            DatosCertificadoRentaDto datosCliente,
            string nombreArchivo,
            byte[] pdfBytes,
            int usuarioId,
            string usuarioNombre,
            string raizAplicacion = null)
        {
            if (ctx == null || ctx.OrdenId <= 0 || ctx.VentaId <= 0)
                throw new InvalidOperationException("Contexto de orden o venta no válido.");

            var docActual = RentaEmpresasFlujoService.ListarDocumentosContables(ctx.OrdenId)
                .FirstOrDefault(d => d.CodigoTipo == CodigoTipoFirmado && d.AnioFiscal == 0);
            if (docActual != null && docActual.EstadoRevision == RentaEmpresasFlujoService.EstadoValidado)
                throw new InvalidOperationException("El certificado firmado ya se encuentra VALIDADO y no puede sobrescribirse.");

            string repEsperado = datosCliente != null ? datosCliente.NombreRepresentante : string.Empty;
            string rucEsperado = datosCliente != null && !string.IsNullOrWhiteSpace(datosCliente.Ruc) ? datosCliente.Ruc : ctx.Ruc;

            // 1. Validar criptográficamente el PDF SIN modificar sus bytes originales
            var val = PdfFirmaElectronicaValidator.Validar(nombreArchivo, pdfBytes, repEsperado, rucEsperado, raizAplicacion);

            // 2. Guardar archivo PDF original exacto en expediente y Cliente 360 (tipo separado de CERTIFICADO_DOC)
            int docId = RentaEmpresasFlujoService.GuardarDocumentoContable(
                ctx.OrdenId, ctx.VentaId, 0, CodigoTipoFirmado, nombreArchivo, pdfBytes, null,
                val.ResumenValidacion, usuarioId, usuarioNombre, raizAplicacion);

            string estadoDocContable = MapearEstadoDocContable(val.EstadoClasificacion);
            string obsDoc = !string.IsNullOrWhiteSpace(val.MotivoInvalidez) ? val.MotivoInvalidez : val.ResumenValidacion;
            RentaEmpresasFlujoService.ActualizarRevisionDocumento(
                ctx.OrdenId, ctx.VentaId, 0, CodigoTipoFirmado, estadoDocContable,
                string.Empty, obsDoc, null, usuarioId, usuarioNombre);

            var docGuardado = RentaEmpresasFlujoService.ListarDocumentosContables(ctx.OrdenId)
                .FirstOrDefault(d => d.CodigoTipo == CodigoTipoFirmado && d.AnioFiscal == 0);
            string rutaGuardada = docGuardado != null ? (docGuardado.RutaArchivo ?? string.Empty) : string.Empty;
            string nombreGuardado = docGuardado != null ? (docGuardado.NombreArchivo ?? nombreArchivo) : nombreArchivo;

            // 3. Registrar auditoría inmutable del intento de validación
            string jsonDet = JsonConvert.SerializeObject(val.Firmas);
            int auditId;
            using (var cn = new SqlConnection(AnalisisDocumentalRentaService.CadenaConexion))
            {
                cn.Open();
                if (!TablaExiste())
                    throw new InvalidOperationException("Falta ejecutar el script db/20261202_002_certificado_firmado_validacion.sql en SQL Server.");

                using (var cmd = new SqlCommand(@"
                    INSERT INTO dbo.GTRentaCertificadoFirmadoValidacion
                    (OrdenId, VentaId, DocumentoContableId, NombreArchivo, RutaArchivo, HashSha256, TamanoBytes,
                     EstadoClasificacion, TieneFirmaDigital, IntegridadValida, CadenaConfianzaValida, VigenciaEnFirmaValida,
                     EstadoRevocacion, CoincideIdentidadCliente, CantidadFirmas, FirmanteNombre, FirmanteIdentificacion,
                     EntidadCertificadora, NumeroSerieCertificado, FechaFirma, FechaSelloTiempo, MotivoInvalidez,
                     DetalleTecnicoJson, UsuarioId, UsuarioNombre)
                    OUTPUT inserted.Id
                    VALUES
                    (@oi, @vi, @did, @narc, @ruta, @hash, @tam,
                     @est, @tfd, @intg, @cc, @vig,
                     @rev, @idcli, @cf, @fnom, @fid,
                     @eca, @nser, @ffir, @ftsa, @mot,
                     @json, @uid, @unom)", cn))
                {
                    cmd.Parameters.Add("@oi", SqlDbType.Int).Value = ctx.OrdenId;
                    cmd.Parameters.Add("@vi", SqlDbType.Int).Value = ctx.VentaId;
                    cmd.Parameters.Add("@did", SqlDbType.Int).Value = docId;
                    cmd.Parameters.Add("@narc", SqlDbType.NVarChar, 260).Value = nombreGuardado;
                    cmd.Parameters.Add("@ruta", SqlDbType.NVarChar, 500).Value = rutaGuardada;
                    cmd.Parameters.Add("@hash", SqlDbType.Char, 64).Value = val.HashSha256;
                    cmd.Parameters.Add("@tam", SqlDbType.BigInt).Value = val.TamanoBytes;
                    cmd.Parameters.Add("@est", SqlDbType.VarChar, 45).Value = val.EstadoClasificacion;
                    cmd.Parameters.Add("@tfd", SqlDbType.Bit).Value = val.TieneFirmaDigital;
                    cmd.Parameters.Add("@intg", SqlDbType.Bit).Value = val.IntegridadValida;
                    cmd.Parameters.Add("@cc", SqlDbType.Bit).Value = val.CadenaConfianzaValida;
                    cmd.Parameters.Add("@vig", SqlDbType.Bit).Value = val.VigenciaEnFirmaValida;
                    cmd.Parameters.Add("@rev", SqlDbType.VarChar, 25).Value = val.EstadoRevocacion ?? "NO_APLICA";
                    cmd.Parameters.Add("@idcli", SqlDbType.Bit).Value = val.CoincideIdentidadCliente;
                    cmd.Parameters.Add("@cf", SqlDbType.Int).Value = val.CantidadFirmas;
                    cmd.Parameters.Add("@fnom", SqlDbType.NVarChar, 300).Value = (object)Recortar(val.FirmanteNombre, 300) ?? DBNull.Value;
                    cmd.Parameters.Add("@fid", SqlDbType.NVarChar, 60).Value = (object)Recortar(val.FirmanteIdentificacion, 60) ?? DBNull.Value;
                    cmd.Parameters.Add("@eca", SqlDbType.NVarChar, 300).Value = (object)Recortar(val.EntidadCertificadora, 300) ?? DBNull.Value;
                    cmd.Parameters.Add("@nser", SqlDbType.NVarChar, 120).Value = (object)Recortar(val.NumeroSerieCertificado, 120) ?? DBNull.Value;
                    cmd.Parameters.Add("@ffir", SqlDbType.DateTime2).Value = val.FechaFirma.HasValue ? (object)val.FechaFirma.Value : DBNull.Value;
                    cmd.Parameters.Add("@ftsa", SqlDbType.DateTime2).Value = val.FechaSelloTiempo.HasValue ? (object)val.FechaSelloTiempo.Value : DBNull.Value;
                    cmd.Parameters.Add("@mot", SqlDbType.NVarChar, 1000).Value = (object)Recortar(val.MotivoInvalidez, 1000) ?? DBNull.Value;
                    cmd.Parameters.Add("@json", SqlDbType.NVarChar, -1).Value = (object)jsonDet ?? DBNull.Value;
                    cmd.Parameters.Add("@uid", SqlDbType.Int).Value = usuarioId;
                    cmd.Parameters.Add("@unom", SqlDbType.NVarChar, 150).Value = (object)Recortar(usuarioNombre, 150) ?? DBNull.Value;
                    auditId = Convert.ToInt32(cmd.ExecuteScalar(), CultureInfo.InvariantCulture);
                }
            }

            return ListarHistorial(ctx.OrdenId).FirstOrDefault(x => x.Id == auditId);
        }

        public static void RegistrarRevisionManual(
            int ordenId,
            int ventaId,
            bool aprobarManualmente,
            string observacion,
            int usuarioId,
            string usuarioNombre)
        {
            if (ordenId <= 0) throw new InvalidOperationException("Orden no válida.");
            var ultimo = ObtenerUltimoEstado(ordenId);
            if (ultimo == null || ultimo.EstadoClasificacion == PdfFirmaElectronicaValidator.EstadoPendienteRecepcion)
                throw new InvalidOperationException("Aún no se ha recibido ningún certificado firmado para revisar.");

            if (!aprobarManualmente && string.IsNullOrWhiteSpace(observacion))
                throw new InvalidOperationException("Debe ingresar el motivo de observación.");

            string nuevoEstadoClasif = aprobarManualmente
                ? PdfFirmaElectronicaValidator.EstadoValidadoManualmente
                : PdfFirmaElectronicaValidator.EstadoObservado;

            string nuevoEstadoDoc = aprobarManualmente
                ? RentaEmpresasFlujoService.EstadoValidado
                : RentaEmpresasFlujoService.EstadoObservado;

            string obsFinal = string.IsNullOrWhiteSpace(observacion)
                ? (aprobarManualmente ? "Validado manualmente por analista." : "Observado por analista.")
                : observacion.Trim();

            var docActual = RentaEmpresasFlujoService.ListarDocumentosContables(ordenId)
                .FirstOrDefault(d => d.CodigoTipo == CodigoTipoFirmado && d.AnioFiscal == 0);
            string obsPrevia = docActual != null ? (docActual.ObservacionesAnalista ?? string.Empty).Trim() : string.Empty;
            string selloManual = string.Format(
                CultureInfo.InvariantCulture,
                "Decisión manual ({0} por {1} el {2:dd/MM/yyyy HH:mm}): {3}",
                nuevoEstadoClasif,
                string.IsNullOrWhiteSpace(usuarioNombre) ? "Analista" : usuarioNombre.Trim(),
                DateTime.Now,
                obsFinal);
            string obsCombinada = string.IsNullOrEmpty(obsPrevia) || obsPrevia.IndexOf("Decisión manual (", StringComparison.OrdinalIgnoreCase) >= 0
                ? selloManual
                : obsPrevia + " | " + selloManual;

            RentaEmpresasFlujoService.ActualizarRevisionDocumento(
                ordenId, ventaId, 0, CodigoTipoFirmado, nuevoEstadoDoc,
                string.Empty, obsCombinada, null, usuarioId, usuarioNombre);

            using (var cn = new SqlConnection(AnalisisDocumentalRentaService.CadenaConexion))
            {
                cn.Open();
                using (var cmd = new SqlCommand(@"
                    UPDATE dbo.GTRentaCertificadoFirmadoValidacion
                    SET EstadoClasificacion = @est,
                        UsuarioRevisionId = @ur,
                        UsuarioRevisionNombre = @urn,
                        FechaRevision = SYSUTCDATETIME(),
                        ObservacionRevision = @obs
                    WHERE Id = @id", cn))
                {
                    cmd.Parameters.Add("@est", SqlDbType.VarChar, 45).Value = nuevoEstadoClasif;
                    cmd.Parameters.Add("@ur", SqlDbType.Int).Value = usuarioId;
                    cmd.Parameters.Add("@urn", SqlDbType.NVarChar, 150).Value = (object)Recortar(usuarioNombre, 150) ?? DBNull.Value;
                    cmd.Parameters.Add("@obs", SqlDbType.NVarChar, 1000).Value = Recortar(obsFinal, 1000);
                    cmd.Parameters.Add("@id", SqlDbType.Int).Value = ultimo.Id;
                    cmd.ExecuteNonQuery();
                }
            }
        }

        public static CertificadoFirmadoAuditDto ObtenerUltimoEstado(int ordenId)
        {
            var hist = ListarHistorial(ordenId);
            if (hist.Count > 0) return hist[0];
            return new CertificadoFirmadoAuditDto
            {
                OrdenId = ordenId,
                EstadoClasificacion = PdfFirmaElectronicaValidator.EstadoPendienteRecepcion
            };
        }

        public static List<CertificadoFirmadoAuditDto> ListarHistorial(int ordenId)
        {
            var lista = new List<CertificadoFirmadoAuditDto>();
            if (ordenId <= 0 || !TablaExiste()) return lista;

            using (var cn = new SqlConnection(AnalisisDocumentalRentaService.CadenaConexion))
            {
                cn.Open();
                using (var cmd = new SqlCommand(@"
                    SELECT Id, OrdenId, VentaId, DocumentoContableId, NombreArchivo, RutaArchivo, HashSha256, TamanoBytes,
                           EstadoClasificacion, TieneFirmaDigital, IntegridadValida, CadenaConfianzaValida, VigenciaEnFirmaValida,
                           EstadoRevocacion, CoincideIdentidadCliente, CantidadFirmas, FirmanteNombre, FirmanteIdentificacion,
                           EntidadCertificadora, NumeroSerieCertificado, FechaFirma, FechaSelloTiempo, MotivoInvalidez,
                           DetalleTecnicoJson, UsuarioId, UsuarioNombre, FechaRecepcion,
                           UsuarioRevisionId, UsuarioRevisionNombre, FechaRevision, ObservacionRevision
                    FROM dbo.GTRentaCertificadoFirmadoValidacion WITH (NOLOCK)
                    WHERE OrdenId = @oi
                    ORDER BY FechaRecepcion DESC, Id DESC", cn))
                {
                    cmd.Parameters.Add("@oi", SqlDbType.Int).Value = ordenId;
                    using (var rd = cmd.ExecuteReader())
                    {
                        while (rd.Read())
                        {
                            lista.Add(new CertificadoFirmadoAuditDto
                            {
                                Id = rd.GetInt32(0),
                                OrdenId = rd.GetInt32(1),
                                VentaId = rd.GetInt32(2),
                                DocumentoContableId = rd.IsDBNull(3) ? (int?)null : rd.GetInt32(3),
                                NombreArchivo = rd.GetString(4),
                                RutaArchivo = rd.GetString(5),
                                HashSha256 = rd.GetString(6).Trim(),
                                TamanoBytes = rd.GetInt64(7),
                                EstadoClasificacion = rd.GetString(8),
                                TieneFirmaDigital = rd.GetBoolean(9),
                                IntegridadValida = rd.GetBoolean(10),
                                CadenaConfianzaValida = rd.GetBoolean(11),
                                VigenciaEnFirmaValida = rd.GetBoolean(12),
                                EstadoRevocacion = rd.GetString(13),
                                CoincideIdentidadCliente = rd.GetBoolean(14),
                                CantidadFirmas = rd.GetInt32(15),
                                FirmanteNombre = rd.IsDBNull(16) ? string.Empty : rd.GetString(16),
                                FirmanteIdentificacion = rd.IsDBNull(17) ? string.Empty : rd.GetString(17),
                                EntidadCertificadora = rd.IsDBNull(18) ? string.Empty : rd.GetString(18),
                                NumeroSerieCertificado = rd.IsDBNull(19) ? string.Empty : rd.GetString(19),
                                FechaFirma = rd.IsDBNull(20) ? (DateTime?)null : rd.GetDateTime(20),
                                FechaSelloTiempo = rd.IsDBNull(21) ? (DateTime?)null : rd.GetDateTime(21),
                                MotivoInvalidez = rd.IsDBNull(22) ? string.Empty : rd.GetString(22),
                                DetalleTecnicoJson = rd.IsDBNull(23) ? string.Empty : rd.GetString(23),
                                UsuarioId = rd.GetInt32(24),
                                UsuarioNombre = rd.IsDBNull(25) ? string.Empty : rd.GetString(25),
                                FechaRecepcion = rd.GetDateTime(26),
                                UsuarioRevisionId = rd.IsDBNull(27) ? (int?)null : rd.GetInt32(27),
                                UsuarioRevisionNombre = rd.IsDBNull(28) ? string.Empty : rd.GetString(28),
                                FechaRevision = rd.IsDBNull(29) ? (DateTime?)null : rd.GetDateTime(29),
                                ObservacionRevision = rd.IsDBNull(30) ? string.Empty : rd.GetString(30)
                            });
                        }
                    }
                }
            }
            return lista;
        }

        private static string MapearEstadoDocContable(string estadoClasif)
        {
            if (estadoClasif == PdfFirmaElectronicaValidator.EstadoFirmaElectronicaValida ||
                estadoClasif == PdfFirmaElectronicaValidator.EstadoValidadoManualmente)
                return RentaEmpresasFlujoService.EstadoValidado;
            if (estadoClasif == PdfFirmaElectronicaValidator.EstadoFirmaManuscritaPendiente)
                return RentaEmpresasFlujoService.EstadoEnRevision;
            return RentaEmpresasFlujoService.EstadoObservado;
        }

        private static string Recortar(string s, int max)
        {
            if (string.IsNullOrEmpty(s)) return s;
            return s.Length <= max ? s : s.Substring(0, max);
        }
    }
}
