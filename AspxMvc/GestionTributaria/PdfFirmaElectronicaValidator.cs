using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using System.Text.RegularExpressions;
using Org.BouncyCastle.Asn1;
using Org.BouncyCastle.Asn1.Cms;
using Org.BouncyCastle.Asn1.Pkcs;
using Org.BouncyCastle.Asn1.X509;
using Org.BouncyCastle.Cms;
using Org.BouncyCastle.Ocsp;
using Org.BouncyCastle.Security;
using Org.BouncyCastle.Tsp;
using Org.BouncyCastle.X509;
using UglyToad.PdfPig;
using UglyToad.PdfPig.Tokens;
using BcX509 = Org.BouncyCastle.X509.X509Certificate;
using BcX509Extension = Org.BouncyCastle.Asn1.X509.X509Extension;

namespace AspxMvc.GestionTributaria
{
    public sealed class DetalleFirmaPdfDto
    {
        public int Indice { get; set; }
        public string NombreCampo { get; set; }
        public string SubFilter { get; set; }
        public bool IntegridadValida { get; set; }
        public bool CadenaConfianzaValida { get; set; }
        public bool VigenciaEnFirmaValida { get; set; }
        public string EstadoRevocacion { get; set; }
        public bool CoincideIdentidadCliente { get; set; }
        public string FirmanteNombre { get; set; }
        public string FirmanteIdentificacion { get; set; }
        public string EntidadCertificadora { get; set; }
        public string NumeroSerie { get; set; }
        public string HuellaSha1 { get; set; }
        public DateTime? FechaFirma { get; set; }
        public DateTime? FechaSelloTiempo { get; set; }
        public bool TieneSelloTiempo { get; set; }
        public DateTime? ValidoDesde { get; set; }
        public DateTime? ValidoHasta { get; set; }
        public string Motivo { get; set; }
    }

    public sealed class ResultadoValidacionFirmaPdfDto
    {
        public string EstadoClasificacion { get; set; }
        public bool TieneFirmaDigital { get; set; }
        public bool IntegridadValida { get; set; }
        public bool CadenaConfianzaValida { get; set; }
        public bool VigenciaEnFirmaValida { get; set; }
        public string EstadoRevocacion { get; set; }
        public bool CoincideIdentidadCliente { get; set; }
        public int CantidadFirmas { get; set; }
        public bool EsPdfEscaneado { get; set; }
        public bool TieneImagenesIncrustadas { get; set; }
        public bool SinFirmaDetectable { get; set; }
        public string FirmanteNombre { get; set; }
        public string FirmanteIdentificacion { get; set; }
        public string EntidadCertificadora { get; set; }
        public string NumeroSerieCertificado { get; set; }
        public DateTime? FechaFirma { get; set; }
        public DateTime? FechaSelloTiempo { get; set; }
        public string MotivoInvalidez { get; set; }
        public string ResumenValidacion { get; set; }
        public string HashSha256 { get; set; }
        public long TamanoBytes { get; set; }
        public List<DetalleFirmaPdfDto> Firmas { get; set; } = new List<DetalleFirmaPdfDto>();
    }

    internal sealed class PdfSigRaw
    {
        public string FieldName { get; set; }
        public string SubFilter { get; set; }
        public long[] ByteRange { get; set; }
        public byte[] Contents { get; set; }
        public DateTime? PdfDateM { get; set; }
        public string PdfName { get; set; }
        public string PdfReason { get; set; }
    }

    /// <summary>
    /// Validador criptográfico PAdES/PKCS#7 para PDF firmados electrónicamente (referencia FirmaEC / ARCOTEL).
    /// Opera en modo estrictamente de solo lectura sobre los bytes recibidos, sin modificar el PDF original.
    /// </summary>
    public static class PdfFirmaElectronicaValidator
    {
        public const int TamanoMaximoBytes = 15 * 1024 * 1024;

        public const string EstadoPendienteRecepcion = "PENDIENTE_RECEPCION";
        public const string EstadoRecibidoPendienteValidacion = "RECIBIDO_PENDIENTE_VALIDACION";
        public const string EstadoFirmaElectronicaValida = "FIRMA_ELECTRONICA_VALIDA";
        public const string EstadoFirmaElectronicaInvalida = "FIRMA_ELECTRONICA_INVALIDA";
        public const string EstadoFirmaManuscritaPendiente = "FIRMA_MANUSCRITA_PENDIENTE_REVISION";
        public const string EstadoObservado = "OBSERVADO";
        public const string EstadoValidadoManualmente = "VALIDADO_MANUALMENTE";

        public static ResultadoValidacionFirmaPdfDto Validar(
            string nombreArchivo,
            byte[] pdfBytes,
            string nombreRepresentanteEsperado,
            string rucClienteEsperado,
            string carpetaRaizApp = null)
        {
            if (pdfBytes == null || pdfBytes.Length == 0)
                throw new InvalidOperationException("El archivo PDF está vacío.");
            if (pdfBytes.Length > TamanoMaximoBytes)
                throw new InvalidOperationException("El archivo supera el límite máximo permitido de 15 MB.");

            string ext = (Path.GetExtension(nombreArchivo ?? string.Empty) ?? string.Empty).Trim().ToLowerInvariant();
            if (ext != ".pdf")
                throw new InvalidOperationException("Solo se admite archivo en formato PDF (.pdf) para el certificado firmado.");
            if (!EsPdfValidoPorCabecera(pdfBytes))
                throw new InvalidOperationException("El contenido binario del archivo no corresponde a un documento PDF válido (%PDF-).");

            string hashSha256;
            using (var sha = SHA256.Create())
                hashSha256 = BitConverter.ToString(sha.ComputeHash(pdfBytes)).Replace("-", "");

            var resultado = new ResultadoValidacionFirmaPdfDto
            {
                HashSha256 = hashSha256,
                TamanoBytes = pdfBytes.Length,
                EstadoRevocacion = "NO_APLICA"
            };

            List<PdfSigRaw> firmasRaw;
            int totalPaginas = 0;
            int totalImagenes = 0;
            int totalCaracteresTexto = 0;

            try
            {
                using (var doc = PdfDocument.Open(pdfBytes))
                {
                    totalPaginas = doc.NumberOfPages;
                    for (int p = 1; p <= doc.NumberOfPages; p++)
                    {
                        var page = doc.GetPage(p);
                        totalCaracteresTexto += (page.Text ?? string.Empty).Trim().Length;
                        try { totalImagenes += page.GetImages().Count(); } catch { }
                    }
                    firmasRaw = ExtraerFirmasPdf(doc);
                }
            }
            catch (Exception ex)
            {
                throw new InvalidOperationException("No se pudo analizar la estructura interna del PDF: " + ex.Message);
            }

            resultado.TieneImagenesIncrustadas = totalImagenes > 0;
            resultado.EsPdfEscaneado = totalPaginas > 0 && totalImagenes > 0 && totalCaracteresTexto < 80;

            if (firmasRaw.Count == 0)
            {
                resultado.TieneFirmaDigital = false;
                resultado.CantidadFirmas = 0;
                if (resultado.EsPdfEscaneado)
                {
                    resultado.EstadoClasificacion = EstadoFirmaManuscritaPendiente;
                    resultado.ResumenValidacion = "PDF escaneado sin firma electrónica criptográfica (posible firma manuscrita). Enviado a revisión manual del analista.";
                }
                else if (resultado.TieneImagenesIncrustadas)
                {
                    resultado.EstadoClasificacion = EstadoObservado;
                    resultado.SinFirmaDetectable = true;
                    resultado.MotivoInvalidez = "El PDF contiene imagen(es) incrustadas pero NO posee firma electrónica criptográfica (/Sig). Una imagen pegada no constituye firma electrónica válida.";
                    resultado.ResumenValidacion = resultado.MotivoInvalidez;
                }
                else
                {
                    resultado.EstadoClasificacion = EstadoObservado;
                    resultado.SinFirmaDetectable = true;
                    resultado.MotivoInvalidez = "Documento PDF sin firma electrónica ni evidencia de firma escaneada detectable.";
                    resultado.ResumenValidacion = resultado.MotivoInvalidez;
                }
                return resultado;
            }

            resultado.TieneFirmaDigital = true;
            resultado.CantidadFirmas = firmasRaw.Count;

            string raizEfectiva = string.IsNullOrWhiteSpace(carpetaRaizApp)
                ? (System.Web.Hosting.HostingEnvironment.MapPath("~/") ?? AppDomain.CurrentDomain.BaseDirectory)
                : carpetaRaizApp;
            var certsLocales = CargarCertificadosArcotelLocales(raizEfectiva);
            long maxEndByte = firmasRaw.Where(f => f.ByteRange != null && f.ByteRange.Length == 4)
                                       .Select(f => f.ByteRange[2] + f.ByteRange[3])
                                       .DefaultIfEmpty(0)
                                       .Max();
            bool hayBytesNoCubiertosAlFinal = HayModificacionPosteriorUltimaFirma(pdfBytes, maxEndByte);

            for (int i = 0; i < firmasRaw.Count; i++)
            {
                var det = ValidarUnaFirma(i + 1, firmasRaw[i], pdfBytes, hayBytesNoCubiertosAlFinal, nombreRepresentanteEsperado, rucClienteEsperado, certsLocales);
                resultado.Firmas.Add(det);
            }

            // Consolidación de resultados (soporta múltiples firmas)
            var principal = resultado.Firmas.FirstOrDefault(f => f.CoincideIdentidadCliente) ?? resultado.Firmas[0];
            resultado.FirmanteNombre = string.Join(" | ", resultado.Firmas.Select(f => f.FirmanteNombre).Where(s => !string.IsNullOrWhiteSpace(s)).Distinct());
            resultado.FirmanteIdentificacion = string.Join(" | ", resultado.Firmas.Select(f => f.FirmanteIdentificacion).Where(s => !string.IsNullOrWhiteSpace(s)).Distinct());
            resultado.EntidadCertificadora = string.Join(" | ", resultado.Firmas.Select(f => f.EntidadCertificadora).Where(s => !string.IsNullOrWhiteSpace(s)).Distinct());
            resultado.NumeroSerieCertificado = principal.NumeroSerie;
            resultado.FechaFirma = principal.FechaFirma;
            resultado.FechaSelloTiempo = principal.FechaSelloTiempo;

            resultado.IntegridadValida = resultado.Firmas.All(f => f.IntegridadValida);
            resultado.CadenaConfianzaValida = resultado.Firmas.All(f => f.CadenaConfianzaValida);
            resultado.VigenciaEnFirmaValida = resultado.Firmas.All(f => f.VigenciaEnFirmaValida);
            resultado.CoincideIdentidadCliente = resultado.Firmas.Any(f => f.CoincideIdentidadCliente);

            if (resultado.Firmas.Any(f => f.EstadoRevocacion == "REVOCADO"))
                resultado.EstadoRevocacion = "REVOCADO";
            else if (resultado.Firmas.Any(f => f.EstadoRevocacion == "ERROR_CONSULTA"))
                resultado.EstadoRevocacion = "ERROR_CONSULTA";
            else if (resultado.Firmas.Any(f => f.EstadoRevocacion == "ESTADO_DESCONOCIDO" || f.EstadoRevocacion == "NO_VERIFICABLE"))
                resultado.EstadoRevocacion = "ESTADO_DESCONOCIDO";
            else if (resultado.Firmas.All(f => f.EstadoRevocacion == "NO_REVOCADO"))
                resultado.EstadoRevocacion = "NO_REVOCADO";
            else
                resultado.EstadoRevocacion = "NO_APLICA";

            var motivosInvalidos = resultado.Firmas
                .Where(f => !f.IntegridadValida || !f.VigenciaEnFirmaValida || f.EstadoRevocacion == "REVOCADO" || !string.IsNullOrWhiteSpace(f.Motivo))
                .Select(f => f.Motivo)
                .Where(m => !string.IsNullOrWhiteSpace(m))
                .Distinct()
                .ToList();

            if (motivosInvalidos.Count > 0)
            {
                resultado.EstadoClasificacion = EstadoFirmaElectronicaInvalida;
                resultado.MotivoInvalidez = string.Join(" ", motivosInvalidos);
                resultado.ResumenValidacion = resultado.MotivoInvalidez;
                return resultado;
            }

            if (!resultado.CadenaConfianzaValida)
            {
                resultado.EstadoClasificacion = EstadoObservado;
                resultado.MotivoInvalidez = "Firma criptográficamente válida e íntegra, pero no se pudo confirmar la cadena de confianza del certificado emisor hasta una autoridad certificadora confiable.";
                resultado.ResumenValidacion = resultado.MotivoInvalidez;
                return resultado;
            }

            if (resultado.EstadoRevocacion == "ESTADO_DESCONOCIDO" || resultado.EstadoRevocacion == "ERROR_CONSULTA")
            {
                resultado.EstadoClasificacion = EstadoObservado;
                resultado.MotivoInvalidez = resultado.EstadoRevocacion == "ERROR_CONSULTA"
                    ? "Validación incompleta: error de conectividad al consultar el estado de revocación (OCSP/CRL)."
                    : "Validación incompleta: no se pudo obtener una respuesta concluyente de revocación (OCSP/CRL).";
                resultado.ResumenValidacion = resultado.MotivoInvalidez;
                return resultado;
            }

            if (!resultado.CoincideIdentidadCliente)
            {
                resultado.EstadoClasificacion = EstadoObservado;
                resultado.MotivoInvalidez = "Firma electrónica válida, pero el titular del certificado no coincide con el representante legal registrado. Requiere revisión de autorización por el analista.";
                resultado.ResumenValidacion = resultado.MotivoInvalidez;
                return resultado;
            }

            resultado.EstadoClasificacion = EstadoFirmaElectronicaValida;
            resultado.ResumenValidacion = string.Format(
                CultureInfo.InvariantCulture,
                "Firma electrónica válida ({0} firma(s)). Firmante: {1}. Emisor: {2}.",
                resultado.CantidadFirmas,
                string.IsNullOrWhiteSpace(resultado.FirmanteNombre) ? "N/D" : resultado.FirmanteNombre,
                string.IsNullOrWhiteSpace(resultado.EntidadCertificadora) ? "N/D" : resultado.EntidadCertificadora);
            return resultado;
        }

        private static DetalleFirmaPdfDto ValidarUnaFirma(
            int indice,
            PdfSigRaw raw,
            byte[] pdfBytes,
            bool hayModificacionPosterior,
            string nombreRepEsperado,
            string rucEsperado,
            List<X509Certificate2> certsLocales)
        {
            var det = new DetalleFirmaPdfDto
            {
                Indice = indice,
                NombreCampo = raw.FieldName ?? ("Firma #" + indice),
                SubFilter = raw.SubFilter ?? string.Empty,
                EstadoRevocacion = "NO_APLICA"
            };

            if (raw.ByteRange == null || raw.ByteRange.Length != 4 || raw.Contents == null || raw.Contents.Length == 0)
            {
                det.Motivo = "Diccionario de firma incompleto (/ByteRange o /Contents ausente).";
                return det;
            }

            long o1 = raw.ByteRange[0], l1 = raw.ByteRange[1], o2 = raw.ByteRange[2], l2 = raw.ByteRange[3];
            if (o1 != 0 || l1 <= 0 || o2 <= o1 + l1 || l2 <= 0 || o2 + l2 > pdfBytes.Length)
            {
                det.Motivo = "Rango de bytes (/ByteRange) inválido o fuera de los límites del PDF.";
                return det;
            }

            byte[] signedBytes = new byte[l1 + l2];
            Buffer.BlockCopy(pdfBytes, (int)o1, signedBytes, 0, (int)l1);
            Buffer.BlockCopy(pdfBytes, (int)o2, signedBytes, (int)l1, (int)l2);

            try
            {
                byte[] cmsBytes = RecortarRellenoCeroCms(raw.Contents);
                CmsSignedData cms;
                if (string.Equals(det.SubFilter, "adbe.pkcs7.sha1", StringComparison.OrdinalIgnoreCase))
                {
                    cms = new CmsSignedData(cmsBytes);
                }
                else
                {
                    cms = new CmsSignedData(new CmsProcessableByteArray(signedBytes), cmsBytes);
                }

                var certStore = cms.GetCertificates();
                var signers = cms.GetSignerInfos().GetSigners().Cast<SignerInformation>().ToList();
                if (signers.Count == 0)
                {
                    det.Motivo = "El bloque CMS/PKCS#7 no contiene información de firmante.";
                    return det;
                }

                var signer = signers[0];
                var matches = certStore.EnumerateMatches(signer.SignerID).Cast<BcX509>().ToList();
                if (matches.Count == 0)
                    matches = certStore.EnumerateMatches(null).Cast<BcX509>().ToList();

                if (matches.Count == 0)
                {
                    det.Motivo = "No se encontró el certificado X.509 del firmante dentro de la firma.";
                    return det;
                }

                BcX509 bcCert = matches[0];
                det.FirmanteNombre = ExtraerNombreComun(bcCert);
                det.FirmanteIdentificacion = ExtraerIdentificacionEcuador(bcCert);
                det.EntidadCertificadora = ExtraerEmisorNombre(bcCert);
                det.NumeroSerie = bcCert.SerialNumber.ToString(16).ToUpperInvariant();
                det.ValidoDesde = bcCert.NotBefore.ToUniversalTime();
                det.ValidoHasta = bcCert.NotAfter.ToUniversalTime();

                bool sigValida;
                if (string.Equals(det.SubFilter, "adbe.pkcs7.sha1", StringComparison.OrdinalIgnoreCase))
                {
                    byte[] encap;
                    using (var msEnc = new MemoryStream()) { cms.SignedContent.Write(msEnc); encap = msEnc.ToArray(); }
                    byte[] actualSha1;
                    using (var sha1 = SHA1.Create()) actualSha1 = sha1.ComputeHash(signedBytes);
                    sigValida = encap != null && encap.SequenceEqual(actualSha1) && signer.Verify(bcCert);
                }
                else
                {
                    sigValida = signer.Verify(bcCert);
                }

                if (!sigValida)
                {
                    det.IntegridadValida = false;
                    det.Motivo = "La firma criptográfica no coincide con el contenido del PDF (documento alterado o firma corrupta).";
                    return det;
                }

                if (hayModificacionPosterior)
                {
                    det.IntegridadValida = false;
                    det.Motivo = "El PDF contiene modificaciones agregadas después de la última firma digital.";
                    return det;
                }

                det.IntegridadValida = true;

                // Fecha de firma / Sello de tiempo RFC 3161
                DateTime? tsaTime = ExtraerTimestampTsa(signer);
                DateTime? cmsTime = ExtraerSigningTimeCms(signer);
                det.TieneSelloTiempo = tsaTime.HasValue;
                det.FechaSelloTiempo = tsaTime;
                det.FechaFirma = tsaTime ?? cmsTime ?? raw.PdfDateM;

                DateTime fechaRef = (det.FechaFirma ?? DateTime.UtcNow).ToUniversalTime();
                det.VigenciaEnFirmaValida = fechaRef >= bcCert.NotBefore.ToUniversalTime() && fechaRef <= bcCert.NotAfter.ToUniversalTime();
                if (!det.VigenciaEnFirmaValida)
                {
                    det.Motivo = string.Format(CultureInfo.InvariantCulture,
                        "El certificado estaba vencido o fuera de vigencia en la fecha de firma ({0:dd/MM/yyyy}; vigencia {1:dd/MM/yyyy} - {2:dd/MM/yyyy}).",
                        fechaRef.ToLocalTime(), bcCert.NotBefore.ToLocalTime(), bcCert.NotAfter.ToLocalTime());
                }

                // Verificar uso compatible con firma digital (KeyUsage)
                bool[] ku = bcCert.GetKeyUsage();
                if (ku != null && ku.Length > 1 && !ku[0] && !ku[1])
                {
                    det.Motivo = "El uso del certificado (KeyUsage) no habilita firma digital ni no repudio.";
                }

                // Cadena de confianza
                var allCmsCerts = certStore.EnumerateMatches(null).Cast<BcX509>().ToList();
                var netCert = new X509Certificate2(bcCert.GetEncoded());
                det.HuellaSha1 = netCert.Thumbprint;
                det.CadenaConfianzaValida = ValidarCadenaConfianza(netCert, allCmsCerts, certsLocales, fechaRef);

                // Revocación (OCSP / CRL) incluyendo emisores locales confiables
                var allPoolCerts = new List<BcX509>(allCmsCerts);
                foreach (var lc in certsLocales)
                {
                    try { allPoolCerts.Add(new X509CertificateParser().ReadCertificate(lc.RawData)); } catch { }
                }
                det.EstadoRevocacion = VerificarRevocacion(bcCert, allPoolCerts, fechaRef, det.CadenaConfianzaValida);
                if (det.EstadoRevocacion == "REVOCADO")
                    det.Motivo = "El certificado digital del firmante figura como REVOCADO ante su autoridad certificadora.";

                // Identidad contra representante legal / cliente
                det.CoincideIdentidadCliente = CoincideIdentidad(det.FirmanteNombre, det.FirmanteIdentificacion, nombreRepEsperado, rucEsperado);

                return det;
            }
            catch (Exception ex)
            {
                det.IntegridadValida = false;
                det.Motivo = "Error al verificar la estructura criptográfica PKCS#7/CMS: " + ex.Message;
                return det;
            }
        }

        private static bool ValidarCadenaConfianza(X509Certificate2 leaf, List<BcX509> cmsCerts, List<X509Certificate2> locales, DateTime fechaRefUtc)
        {
            using (var chain = new X509Chain())
            {
                chain.ChainPolicy.RevocationMode = X509RevocationMode.NoCheck;
                chain.ChainPolicy.VerificationTime = fechaRefUtc.ToLocalTime();
                chain.ChainPolicy.VerificationFlags = X509VerificationFlags.NoFlag;

                foreach (var c in cmsCerts)
                {
                    try { chain.ChainPolicy.ExtraStore.Add(new X509Certificate2(c.GetEncoded())); } catch { }
                }
                foreach (var c in locales)
                {
                    chain.ChainPolicy.ExtraStore.Add(c);
                }

                bool ok = chain.Build(leaf);
                if (ok) return true;

                var huellasLocales = new HashSet<string>(locales.Select(x => x.Thumbprint), StringComparer.OrdinalIgnoreCase);
                bool soloUntrustedRoot = chain.ChainStatus.Length > 0 && chain.ChainStatus.All(st =>
                    st.Status == X509ChainStatusFlags.NoError ||
                    st.Status == X509ChainStatusFlags.RevocationStatusUnknown ||
                    st.Status == X509ChainStatusFlags.OfflineRevocation ||
                    st.Status == X509ChainStatusFlags.UntrustedRoot);
                if (soloUntrustedRoot && huellasLocales.Count > 0 && chain.ChainElements.Count > 0)
                {
                    var rootEl = chain.ChainElements[chain.ChainElements.Count - 1].Certificate;
                    if (huellasLocales.Contains(rootEl.Thumbprint))
                    {
                        try
                        {
                            var bcRoot = new X509CertificateParser().ReadCertificate(rootEl.RawData);
                            bcRoot.Verify(bcRoot.GetPublicKey());
                            bool esCa = bcRoot.GetBasicConstraints() >= 0;
                            bool[] kuRoot = bcRoot.GetKeyUsage();
                            bool puedeFirmarCert = kuRoot == null || (kuRoot.Length > 5 && kuRoot[5]);
                            if (esCa && puedeFirmarCert)
                                return true;
                        }
                        catch { }
                    }
                }

                // Permitir únicamente si el único flag fuera RevocationStatusUnknown; UntrustedRoot/PartialChain siempre falla
                foreach (var st in chain.ChainStatus)
                {
                    if (st.Status != X509ChainStatusFlags.NoError &&
                        st.Status != X509ChainStatusFlags.RevocationStatusUnknown &&
                        st.Status != X509ChainStatusFlags.OfflineRevocation)
                    {
                        return false;
                    }
                }
                return true;
            }
        }

        private static string VerificarRevocacion(BcX509 cert, List<BcX509> allCerts, DateTime fechaRefUtc, bool cadenaConfianzaOk)
        {
            var issuer = allCerts.FirstOrDefault(c => !c.SerialNumber.Equals(cert.SerialNumber) && c.SubjectDN.Equivalent(cert.IssuerDN));
            bool huboErrorConexion = false;

            // 1. Intentar OCSP si existe AIA + issuer
            if (issuer != null)
            {
                foreach (string ocspUrl in ExtraerUrlsOcsp(cert))
                {
                    string resOcsp = ConsultarOcsp(cert, issuer, ocspUrl);
                    if (resOcsp == "REVOCADO" || resOcsp == "NO_REVOCADO")
                        return resOcsp;
                    if (resOcsp == "ERROR_CONSULTA")
                        huboErrorConexion = true;
                }
            }

            // 2. Intentar CRL Distribution Points (http/https/file)
            foreach (string crlUrl in ExtraerUrlsCrl(cert))
            {
                string resCrl = ConsultarCrl(cert, issuer, crlUrl, fechaRefUtc);
                if (resCrl == "REVOCADO" || resCrl == "NO_REVOCADO")
                    return resCrl;
                if (resCrl == "ERROR_CONSULTA")
                    huboErrorConexion = true;
            }

            // 3. Fallback a Windows CryptoAPI Online solo si la cadena de confianza es válida
            if (cadenaConfianzaOk)
            {
                try
                {
                    var netCert = new X509Certificate2(cert.GetEncoded());
                    using (var chain = new X509Chain())
                    {
                        chain.ChainPolicy.RevocationMode = X509RevocationMode.Online;
                        chain.ChainPolicy.RevocationFlag = X509RevocationFlag.EndCertificateOnly;
                        chain.ChainPolicy.UrlRetrievalTimeout = TimeSpan.FromSeconds(4);
                        foreach (var c in allCerts)
                        {
                            try { chain.ChainPolicy.ExtraStore.Add(new X509Certificate2(c.GetEncoded())); } catch { }
                        }
                        bool built = chain.Build(netCert);
                        if (chain.ChainStatus.Any(s => s.Status == X509ChainStatusFlags.Revoked))
                            return "REVOCADO";
                        if (built && !chain.ChainStatus.Any(s => s.Status == X509ChainStatusFlags.RevocationStatusUnknown || s.Status == X509ChainStatusFlags.OfflineRevocation))
                            return "NO_REVOCADO";
                    }
                }
                catch { huboErrorConexion = true; }
            }

            return huboErrorConexion ? "ERROR_CONSULTA" : "ESTADO_DESCONOCIDO";
        }

        private static string ConsultarOcsp(BcX509 cert, BcX509 issuer, string ocspUrl)
        {
            try
            {
                var gen = new OcspReqGenerator();
                var certId = new CertificateID(CertificateID.HashSha1, issuer, cert.SerialNumber);
                gen.AddRequest(certId);
                byte[] reqBytes = gen.Generate().GetEncoded();

                var req = (HttpWebRequest)WebRequest.Create(ocspUrl);
                req.Method = "POST";
                req.ContentType = "application/ocsp-request";
                req.Accept = "application/ocsp-response";
                req.Timeout = 5000;
                req.ContentLength = reqBytes.Length;
                using (var rs = req.GetRequestStream()) rs.Write(reqBytes, 0, reqBytes.Length);

                using (var resp = (HttpWebResponse)req.GetResponse())
                using (var ms = new MemoryStream())
                {
                    resp.GetResponseStream().CopyTo(ms);
                    var ocspResp = new OcspResp(ms.ToArray());
                    if (ocspResp.Status != OcspRespStatus.Successful) return "ESTADO_DESCONOCIDO";
                    var basic = ocspResp.GetResponseObject() as BasicOcspResp;
                    if (basic == null) return "ESTADO_DESCONOCIDO";

                    // Verificar firma de la respuesta OCSP contra el emisor o su delegado OCSP
                    bool firmaOcspOk = false;
                    try { firmaOcspOk = basic.Verify(issuer.GetPublicKey()); } catch { }
                    if (!firmaOcspOk)
                    {
                        foreach (var rc in basic.GetCerts())
                        {
                            try
                            {
                                rc.Verify(issuer.GetPublicKey());
                                if (basic.Verify(rc.GetPublicKey())) { firmaOcspOk = true; break; }
                            }
                            catch { }
                        }
                    }
                    if (!firmaOcspOk) return "ESTADO_DESCONOCIDO";

                    DateTime ahoraUtc = DateTime.UtcNow;
                    foreach (var single in basic.Responses)
                    {
                        if (single.ThisUpdate.ToUniversalTime() > ahoraUtc.AddMinutes(5)) continue;
                        if (single.NextUpdate != null && single.NextUpdate.Value.ToUniversalTime() < ahoraUtc) continue;

                        var st = single.GetCertStatus();
                        if (st == CertificateStatus.Good) return "NO_REVOCADO";
                        if (st is RevokedStatus) return "REVOCADO";
                    }
                    return "ESTADO_DESCONOCIDO";
                }
            }
            catch { return "ERROR_CONSULTA"; }
        }

        private static string ConsultarCrl(BcX509 cert, BcX509 issuer, string crlUrl, DateTime fechaRefUtc)
        {
            try
            {
                byte[] crlBytes = null;
                if (crlUrl.StartsWith("file://", StringComparison.OrdinalIgnoreCase))
                {
                    string path = new Uri(crlUrl).LocalPath;
                    if (File.Exists(path)) crlBytes = File.ReadAllBytes(path);
                }
                else if (crlUrl.StartsWith("http://", StringComparison.OrdinalIgnoreCase) || crlUrl.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
                {
                    var req = (HttpWebRequest)WebRequest.Create(crlUrl);
                    req.Method = "GET";
                    req.Timeout = 5000;
                    using (var resp = (HttpWebResponse)req.GetResponse())
                    using (var ms = new MemoryStream())
                    {
                        resp.GetResponseStream().CopyTo(ms);
                        crlBytes = ms.ToArray();
                    }
                }

                if (crlBytes == null || crlBytes.Length == 0) return "ERROR_CONSULTA";
                var crl = new X509CrlParser().ReadCrl(crlBytes);
                if (issuer != null)
                {
                    try { crl.Verify(issuer.GetPublicKey()); }
                    catch { return "ESTADO_DESCONOCIDO"; }
                }

                DateTime ahoraUtc = DateTime.UtcNow;
                if (crl.ThisUpdate.ToUniversalTime() > ahoraUtc.AddMinutes(5)) return "ESTADO_DESCONOCIDO";
                if (crl.NextUpdate != null && crl.NextUpdate.Value.ToUniversalTime() < ahoraUtc) return "ESTADO_DESCONOCIDO";

                var entry = crl.GetRevokedCertificate(cert.SerialNumber);
                if (entry != null) return "REVOCADO";
                return "NO_REVOCADO";
            }
            catch { return "ERROR_CONSULTA"; }
        }

        private static List<string> ExtraerUrlsOcsp(BcX509 cert)
        {
            var urls = new List<string>();
            try
            {
                Asn1OctetString ext = cert.GetExtensionValue(X509Extensions.AuthorityInfoAccess);
                if (ext == null) return urls;
                var seq = Asn1Sequence.GetInstance(Asn1Object.FromByteArray(ext.GetOctets()));
                foreach (Asn1Encodable item in seq)
                {
                    var ad = AccessDescription.GetInstance(item);
                    if (ad.AccessMethod.Equals(AccessDescription.IdADOcsp) && ad.AccessLocation.TagNo == GeneralName.UniformResourceIdentifier)
                    {
                        string u = DerIA5String.GetInstance(ad.AccessLocation.Name).GetString();
                        if (!string.IsNullOrWhiteSpace(u)) urls.Add(u.Trim());
                    }
                }
            }
            catch { }
            return urls;
        }

        private static List<string> ExtraerUrlsCrl(BcX509 cert)
        {
            var urls = new List<string>();
            try
            {
                Asn1OctetString ext = cert.GetExtensionValue(X509Extensions.CrlDistributionPoints);
                if (ext == null) return urls;
                var cdp = CrlDistPoint.GetInstance(Asn1Object.FromByteArray(ext.GetOctets()));
                foreach (var dp in cdp.GetDistributionPoints())
                {
                    var dpn = dp.DistributionPointName;
                    if (dpn != null && dpn.PointType == DistributionPointName.FullName)
                    {
                        var gns = GeneralNames.GetInstance(dpn.Name);
                        foreach (var gn in gns.GetNames())
                        {
                            if (gn.TagNo == GeneralName.UniformResourceIdentifier)
                            {
                                string u = DerIA5String.GetInstance(gn.Name).GetString();
                                if (!string.IsNullOrWhiteSpace(u)) urls.Add(u.Trim());
                            }
                        }
                    }
                }
            }
            catch { }
            return urls;
        }

        private static DateTime? ExtraerTimestampTsa(SignerInformation signer)
        {
            try
            {
                if (signer.UnsignedAttributes == null) return null;
                var attr = signer.UnsignedAttributes[PkcsObjectIdentifiers.IdAASignatureTimeStampToken];
                if (attr == null || attr.AttrValues.Count == 0) return null;
                var cmsTsa = new CmsSignedData(attr.AttrValues[0].GetDerEncoded());
                var tst = new TimeStampToken(cmsTsa);
                var tsaCerts = tst.GetCertificates().EnumerateMatches(tst.SignerID).Cast<BcX509>().ToList();
                if (tsaCerts.Count > 0)
                    tst.Validate(tsaCerts[0]);
                return tst.TimeStampInfo.GenTime.ToUniversalTime();
            }
            catch { return null; }
        }

        private static DateTime? ExtraerSigningTimeCms(SignerInformation signer)
        {
            try
            {
                if (signer.SignedAttributes == null) return null;
                var attr = signer.SignedAttributes[PkcsObjectIdentifiers.Pkcs9AtSigningTime];
                if (attr == null || attr.AttrValues.Count == 0) return null;
                var time = Org.BouncyCastle.Asn1.Cms.Time.GetInstance(attr.AttrValues[0]);
                return time.ToDateTime().ToUniversalTime();
            }
            catch { return null; }
        }

        private static List<PdfSigRaw> ExtraerFirmasPdf(PdfDocument doc)
        {
            var res = new List<PdfSigRaw>();
            var vistos = new HashSet<string>(StringComparer.Ordinal);

            if (doc.Structure != null && doc.Structure.Catalog != null && doc.Structure.Catalog.CatalogDictionary != null)
            {
                var cat = doc.Structure.Catalog.CatalogDictionary;
                if (cat.TryGet(NameToken.Create("AcroForm"), out IToken afTok) && ResolverDiccionario(doc, afTok, out DictionaryToken acroForm))
                {
                    if (acroForm.TryGet(NameToken.Create("Fields"), out IToken fieldsTok) && ResolverArray(doc, fieldsTok, out ArrayToken fields))
                    {
                        foreach (var f in fields.Data)
                            RecorrerCampoFirma(doc, f, res, vistos);
                    }
                }
            }

            // Respaldo: revisar anotaciones Widget en cada página
            for (int p = 1; p <= doc.NumberOfPages; p++)
            {
                var page = doc.GetPage(p);
                if (page.Dictionary != null && page.Dictionary.TryGet(NameToken.Create("Annots"), out IToken annTok) && ResolverArray(doc, annTok, out ArrayToken annots))
                {
                    foreach (var a in annots.Data)
                        RecorrerCampoFirma(doc, a, res, vistos);
                }
            }

            return res;
        }

        private static void RecorrerCampoFirma(PdfDocument doc, IToken token, List<PdfSigRaw> res, HashSet<string> vistos)
        {
            if (!ResolverDiccionario(doc, token, out DictionaryToken dict)) return;

            if (dict.TryGet(NameToken.Create("Kids"), out IToken kidsTok) && ResolverArray(doc, kidsTok, out ArrayToken kids))
            {
                foreach (var k in kids.Data)
                    RecorrerCampoFirma(doc, k, res, vistos);
            }

            string ft = dict.TryGet(NameToken.Create("FT"), out IToken ftTok) && ftTok is NameToken nt ? nt.Data : string.Empty;
            if (!string.Equals(ft, "Sig", StringComparison.Ordinal)) return;

            if (!dict.TryGet(NameToken.Create("V"), out IToken vTok) || !ResolverDiccionario(doc, vTok, out DictionaryToken vDict))
                return;

            long[] byteRange = null;
            if (vDict.TryGet(NameToken.Create("ByteRange"), out IToken brTok) && ResolverArray(doc, brTok, out ArrayToken brArr) && brArr.Length == 4)
            {
                byteRange = brArr.Data.OfType<NumericToken>().Select(x => x.Long).ToArray();
            }

            byte[] contents = null;
            if (vDict.TryGet(NameToken.Create("Contents"), out IToken cTok))
            {
                if (cTok is HexToken ht)
                    contents = ht.Bytes.ToArray();
                else if (cTok is StringToken st)
                    contents = Encoding.GetEncoding("ISO-8859-1").GetBytes(st.Data);
            }

            string key = byteRange != null && byteRange.Length == 4
                ? string.Join(",", byteRange)
                : (contents != null ? BitConverter.ToString(contents.Take(16).ToArray()) : Guid.NewGuid().ToString("N"));
            if (!vistos.Add(key)) return;

            string fieldName = dict.TryGet(NameToken.Create("T"), out IToken tTok) && tTok is StringToken tst ? tst.Data : null;
            string subFilter = vDict.TryGet(NameToken.Create("SubFilter"), out IToken sfTok) && sfTok is NameToken sfNt ? sfNt.Data : null;
            string mStr = vDict.TryGet(NameToken.Create("M"), out IToken mTok) && mTok is StringToken mst ? mst.Data : null;
            string pName = vDict.TryGet(NameToken.Create("Name"), out IToken nTok) && nTok is StringToken nst ? nst.Data : null;
            string pReason = vDict.TryGet(NameToken.Create("Reason"), out IToken rTok) && rTok is StringToken rst ? rst.Data : null;

            res.Add(new PdfSigRaw
            {
                FieldName = fieldName,
                SubFilter = subFilter,
                ByteRange = byteRange,
                Contents = contents,
                PdfDateM = ParsearFechaPdf(mStr),
                PdfName = pName,
                PdfReason = pReason
            });
        }

        private static bool ResolverDiccionario(PdfDocument doc, IToken tok, out DictionaryToken dict)
        {
            dict = tok as DictionaryToken;
            if (dict != null) return true;
            if (tok is IndirectReferenceToken iref)
            {
                var obj = doc.Structure.GetObject(iref.Data);
                dict = obj != null ? obj.Data as DictionaryToken : null;
                return dict != null;
            }
            return false;
        }

        private static bool ResolverArray(PdfDocument doc, IToken tok, out ArrayToken arr)
        {
            arr = tok as ArrayToken;
            if (arr != null) return true;
            if (tok is IndirectReferenceToken iref)
            {
                var obj = doc.Structure.GetObject(iref.Data);
                arr = obj != null ? obj.Data as ArrayToken : null;
                return arr != null;
            }
            return false;
        }

        private static byte[] RecortarRellenoCeroCms(byte[] contents)
        {
            // Muchos firmadores PDF rellenan /Contents con ceros al final; validar longitud ASN.1 real
            try
            {
                using (var asn = new Asn1InputStream(contents))
                {
                    var obj = asn.ReadObject();
                    if (obj != null) return obj.GetEncoded();
                }
            }
            catch { }

            int end = contents.Length;
            while (end > 0 && contents[end - 1] == 0) end--;
            byte[] trimmed = new byte[end];
            Buffer.BlockCopy(contents, 0, trimmed, 0, end);
            return trimmed;
        }

        private static bool HayModificacionPosteriorUltimaFirma(byte[] pdfBytes, long maxEndByte)
        {
            if (maxEndByte <= 0 || maxEndByte > pdfBytes.Length) return false;
            for (long i = maxEndByte; i < pdfBytes.Length; i++)
            {
                byte b = pdfBytes[i];
                if (b != 0x20 && b != 0x0A && b != 0x0D && b != 0x09)
                    return true;
            }
            return false;
        }

        private static bool EsPdfValidoPorCabecera(byte[] bytes)
        {
            if (bytes == null || bytes.Length < 5) return false;
            int max = Math.Min(bytes.Length - 5, 16);
            for (int i = 0; i <= max; i++)
            {
                if (bytes[i] == 0x25 && bytes[i + 1] == 0x50 && bytes[i + 2] == 0x44 && bytes[i + 3] == 0x46 && bytes[i + 4] == 0x2D)
                    return true;
            }
            return false;
        }

        private static DateTime? ParsearFechaPdf(string s)
        {
            if (string.IsNullOrWhiteSpace(s)) return null;
            string clean = s.Trim();
            if (clean.StartsWith("D:", StringComparison.OrdinalIgnoreCase)) clean = clean.Substring(2);
            var m = Regex.Match(clean, @"^(\d{4})(\d{2})(\d{2})(\d{2})(\d{2})(\d{2})([+-Z])?(\d{2})?'?(\d{2})?'?");
            if (!m.Success) return null;
            try
            {
                int yr = int.Parse(m.Groups[1].Value, CultureInfo.InvariantCulture);
                int mo = int.Parse(m.Groups[2].Value, CultureInfo.InvariantCulture);
                int dy = int.Parse(m.Groups[3].Value, CultureInfo.InvariantCulture);
                int hr = int.Parse(m.Groups[4].Value, CultureInfo.InvariantCulture);
                int mn = int.Parse(m.Groups[5].Value, CultureInfo.InvariantCulture);
                int sc = int.Parse(m.Groups[6].Value, CultureInfo.InvariantCulture);
                var dt = new DateTime(yr, mo, dy, hr, mn, sc, DateTimeKind.Unspecified);
                string tz = m.Groups[7].Value;
                if (tz == "Z") return DateTime.SpecifyKind(dt, DateTimeKind.Utc);
                if ((tz == "+" || tz == "-") && int.TryParse(m.Groups[8].Value, out int th))
                {
                    int tm = int.TryParse(m.Groups[9].Value, out int tmv) ? tmv : 0;
                    var offset = new TimeSpan(tz == "-" ? -th : th, tz == "-" ? -tm : tm, 0);
                    return new DateTimeOffset(dt, offset).UtcDateTime;
                }
                return DateTime.SpecifyKind(dt, DateTimeKind.Local).ToUniversalTime();
            }
            catch { return null; }
        }

        private static string ExtraerNombreComun(BcX509 cert)
        {
            var cn = cert.SubjectDN.GetValueList(X509Name.CN);
            if (cn != null && cn.Count > 0) return Convert.ToString(cn[0]);
            return cert.SubjectDN.ToString();
        }

        private static string ExtraerEmisorNombre(BcX509 cert)
        {
            var o = cert.IssuerDN.GetValueList(X509Name.O);
            var cn = cert.IssuerDN.GetValueList(X509Name.CN);
            string org = o != null && o.Count > 0 ? Convert.ToString(o[0]) : string.Empty;
            string common = cn != null && cn.Count > 0 ? Convert.ToString(cn[0]) : string.Empty;
            if (!string.IsNullOrWhiteSpace(org) && !string.IsNullOrWhiteSpace(common) && !string.Equals(org, common, StringComparison.OrdinalIgnoreCase))
                return org + " (" + common + ")";
            return !string.IsNullOrWhiteSpace(common) ? common : cert.IssuerDN.ToString();
        }

        private static string ExtraerIdentificacionEcuador(BcX509 cert)
        {
            try
            {
                var sn = cert.SubjectDN.GetValueList(X509Name.SerialNumber);
                if (sn != null && sn.Count > 0)
                {
                    string v = Regex.Replace(Convert.ToString(sn[0]) ?? string.Empty, "[^0-9]", "");
                    if (v.Length >= 10) return v;
                }
                string dn = cert.SubjectDN.ToString();
                var m = Regex.Match(dn, @"\b(\d{10}|\d{13})\b");
                if (m.Success) return m.Groups[1].Value;
            }
            catch { }
            return string.Empty;
        }

        internal static bool CoincideIdentidad(string firmanteNombre, string firmanteId, string repEsperado, string rucEsperado)
        {
            string idF = Regex.Replace(firmanteId ?? string.Empty, "[^0-9]", "");
            string rucE = Regex.Replace(rucEsperado ?? string.Empty, "[^0-9]", "");
            if (!string.IsNullOrEmpty(idF) && !string.IsNullOrEmpty(rucE))
            {
                if (idF == rucE) return true;
                if (rucE.Length == 13 && rucE.EndsWith("001", StringComparison.Ordinal) && idF == rucE.Substring(0, 10))
                    return true;
            }

            var tokensF = TokenizarNombre(firmanteNombre);
            var tokensR = TokenizarNombre(repEsperado);
            if (tokensF.Count >= 2 && tokensR.Count >= 2)
            {
                int comunes = tokensR.Count(t => tokensF.Contains(t));
                int minimo = Math.Min(tokensF.Count, tokensR.Count);
                if (comunes >= Math.Max(2, minimo - 1) && comunes * 2 >= tokensR.Count)
                    return true;
            }
            return false;
        }

        private static HashSet<string> TokenizarNombre(string texto)
        {
            var set = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            if (string.IsNullOrWhiteSpace(texto)) return set;
            string norm = texto.Normalize(NormalizationForm.FormD);
            var sb = new StringBuilder();
            foreach (char ch in norm)
            {
                if (CharUnicodeInfo.GetUnicodeCategory(ch) != UnicodeCategory.NonSpacingMark)
                    sb.Append(char.IsLetterOrDigit(ch) ? char.ToUpperInvariant(ch) : ' ');
            }
            foreach (string tok in sb.ToString().Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries))
            {
                if (tok.Length >= 2) set.Add(tok);
            }
            return set;
        }

        private static List<X509Certificate2> CargarCertificadosArcotelLocales(string raiz)
        {
            var list = new List<X509Certificate2>();
            if (string.IsNullOrWhiteSpace(raiz)) return list;
            string dir = Path.Combine(raiz, "App_Data", "CertificadosARCOTEL");
            if (!Directory.Exists(dir)) return list;
            foreach (string f in Directory.GetFiles(dir, "*.*").Where(x => x.EndsWith(".cer", StringComparison.OrdinalIgnoreCase) || x.EndsWith(".crt", StringComparison.OrdinalIgnoreCase)))
            {
                try { list.Add(new X509Certificate2(f)); } catch { }
            }
            return list;
        }
    }
}
