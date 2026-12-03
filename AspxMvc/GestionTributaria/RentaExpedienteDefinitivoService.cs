using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Web.Hosting;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Wordprocessing;
using Newtonsoft.Json;
using OfficeOpenXml;

namespace AspxMvc.GestionTributaria
{
    public sealed class DatosContribuyenteExpedienteDto
    {
        public string RazonSocial { get; set; }
        public string Ruc { get; set; }
        public string Ciudad { get; set; }
        public string Direccion { get; set; }
        public string Correo { get; set; }
        public string NombreRepresentante { get; set; }
        public string CedulaRepresentante { get; set; }
        public string CargoRepresentante { get; set; }
    }

    public sealed class ItemIntegridadExpedienteDto
    {
        public int DocumentoContableId { get; set; }
        public string CodigoTipo { get; set; }
        public string NombreDocumento { get; set; }
        public string TipoDocumental { get; set; }
        public int AnioFiscal { get; set; }
        public bool EsObligatorio { get; set; }
        public string EstadoRecepcion { get; set; }
        public string EstadoValidacion { get; set; }
        public string NombreArchivoOriginal { get; set; }
        public string NombreArchivoSri { get; set; }
        public string RutaArchivo { get; set; }
        public long TamanoBytes { get; set; }
        public int Version { get; set; }
        public DateTime? FechaCarga { get; set; }
        public string Md5Calculado { get; set; }
        public string EstadoIntegridad { get; set; }
        public bool IncluibleEnPaquete { get; set; }
    }

    public sealed class ManifiestoMd5OrdenDto
    {
        public int OrdenId { get; set; }
        public DateTime FechaGeneracionUtc { get; set; }
        public int VersionCartaCd { get; set; }
        public int VersionListadoExcel { get; set; }
        public string Md5CartaCd { get; set; }
        public string Md5ListadoExcel { get; set; }
        public List<ItemIntegridadExpedienteDto> Items { get; set; } = new List<ItemIntegridadExpedienteDto>();
    }

    public sealed class ControlIntegridadResumenDto
    {
        public List<ItemIntegridadExpedienteDto> Items { get; set; } = new List<ItemIntegridadExpedienteDto>();
        public List<string> FaltantesObligatorios { get; set; } = new List<string>();
        public int ObligatoriosCompletos { get; set; }
        public int ObligatoriosTotal { get; set; }
        public int Pendientes { get; set; }
        public int Validados { get; set; }
        public int Observados { get; set; }
        public int ConHashCalculado { get; set; }
        public int ModificadosPostHash { get; set; }
        public bool ConsistenciaCartaExcel { get; set; }
        public string MensajeConsistencia { get; set; }
        public bool ListoParaCartaCd { get { return FaltantesObligatorios.Count == 0 && Observados == 0 && ModificadosPostHash == 0 && ConHashCalculado > 0; } }
        public bool ListoParaPaqueteFinal { get { return ListoParaCartaCd && ConsistenciaCartaExcel; } }
    }

    public static class RentaExpedienteDefinitivoService
    {
        private const string PlantillaEscritoRel = "~/baseFormato/2. ESCRITO INICIAL RECLAMO RENTA.docx";
        private const string PlantillaCartaCdRel = "~/baseFormato/2. CARTA CD.docx";

        public static string CalcularMd5Stream(Stream stream)
        {
            if (stream == null) throw new ArgumentNullException(nameof(stream));
            using (var md5 = MD5.Create())
            {
                byte[] hash = md5.ComputeHash(stream);
                return BitConverter.ToString(hash).Replace("-", "").ToLowerInvariant();
            }
        }

        public static string CalcularMd5Archivo(string rutaFisica)
        {
            if (string.IsNullOrWhiteSpace(rutaFisica) || !File.Exists(rutaFisica)) return string.Empty;
            using (var fs = new FileStream(rutaFisica, FileMode.Open, FileAccess.Read, FileShare.Read, 81920))
                return CalcularMd5Stream(fs);
        }

        public static string CalcularMd5Bytes(byte[] bytes)
        {
            if (bytes == null) return string.Empty;
            using (var ms = new MemoryStream(bytes, false))
                return CalcularMd5Stream(ms);
        }

        public static DatosContribuyenteExpedienteDto ObtenerDatosCompletosContribuyente(int clienteId, int ordenId)
        {
            var baseCert = RentaDocumentosGeneracionService.ObtenerDatosCertificadoCliente(clienteId);
            var dto = new DatosContribuyenteExpedienteDto
            {
                RazonSocial = baseCert.RazonSocial ?? string.Empty,
                Ruc = baseCert.Ruc ?? string.Empty,
                Ciudad = string.IsNullOrWhiteSpace(baseCert.Ciudad) ? "Quito" : baseCert.Ciudad.Trim(),
                Direccion = baseCert.Direccion ?? string.Empty,
                NombreRepresentante = baseCert.NombreRepresentante ?? string.Empty,
                CargoRepresentante = string.IsNullOrWhiteSpace(baseCert.CargoRepresentante) ? "Representante Legal" : baseCert.CargoRepresentante.Trim()
            };

            using (var cn = new SqlConnection(AnalisisDocumentalRentaService.CadenaConexion))
            {
                cn.Open();
                using (var cmd = new SqlCommand("SELECT TOP (1) ISNULL(correo,''), ISNULL(direccion,'') FROM dbo.CLIENTES WITH (NOLOCK) WHERE codCliente = @id", cn))
                {
                    cmd.Parameters.Add("@id", SqlDbType.Int).Value = clienteId;
                    using (var rd = cmd.ExecuteReader())
                    {
                        if (rd.Read())
                        {
                            dto.Correo = rd.GetString(0).Trim();
                            if (string.IsNullOrWhiteSpace(dto.Direccion)) dto.Direccion = rd.GetString(1).Trim();
                        }
                    }
                }

                if (ordenId > 0 && CertificadoFirmadoRentaService.TablaExiste())
                {
                    using (var cmdF = new SqlCommand(@"
                        SELECT TOP (1) ISNULL(FirmanteIdentificacion,'')
                        FROM dbo.GTRentaCertificadoFirmadoValidacion WITH (NOLOCK)
                        WHERE OrdenId = @oi AND CoincideIdentidadCliente = 1 AND NULLIF(FirmanteIdentificacion,'') IS NOT NULL
                        ORDER BY Id DESC", cn))
                    {
                        cmdF.Parameters.Add("@oi", SqlDbType.Int).Value = ordenId;
                        object val = cmdF.ExecuteScalar();
                        if (val != null && val != DBNull.Value)
                            dto.CedulaRepresentante = Convert.ToString(val, CultureInfo.InvariantCulture).Trim();
                    }
                }
            }
            return dto;
        }

        private static readonly Dictionary<string, string> NombresNaturalesSri = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            { "CERTIFICADO_DOC", "Certificado de documentación" },
            { "CERTIFICADO_DOC_FIRMADO", "Certificado de documentación firmado" },
            { "CERT_BANCARIA", "Certificación bancaria" },
            { "NOMBRAMIENTO_REP_LEGAL", "Nombramiento del representante legal" },
            { "PODER_REPRESENTACION", "Poder de representación" },
            { "MAYOR_RETENCIONES_IR", "Mayor de retenciones de Impuesto a la Renta" },
            { "MAYOR_CREDITO_ANT", "Mayor de crédito tributario de años anteriores" },
            { "ESTADO_SITUACION", "Estado de situación financiera" },
            { "ESTADO_RESULTADOS", "Estado de resultados" },
            { "ASIENTO_COMPENSACION", "Asientos de compensación" },
            { "PLAN_CUENTAS", "Plan de cuentas" },
            { "COMPROBANTES_RETENCION", "Detalle de comprobantes de retención" },
            { "MAYOR_ISD", "Mayor de retenciones de ISD" },
            { "COMPROBANTES_ISD", "Comprobantes de retención de ISD" },
            { "CARTA_EXPLICATIVA_CREDITO", "Carta explicativa de crédito tributario de años anteriores" },
            { "SOPORTES_CREDITO_ARRASTRE", "Comprobantes de respaldo de créditos tributarios arrastrados" },
            { "ESCRITO_INICIAL_RENTA", "Escrito inicial de reclamo de Impuesto a la Renta" },
            { "ESCRITO_INICIAL_FIRMADO", "Escrito inicial de reclamo de Impuesto a la Renta firmado" },
            { "CARTA_CD", "Carta CD de certificación de documentación digital" },
            { "CARTA_CD_SRI", "Carta CD de certificación de documentación digital" },
            { "LISTADO_MD5", "Listado de documentos digitales y códigos MD5" },
            { "LISTADO_MD5_EXCEL", "Listado de documentos digitales y códigos MD5" }
        };

        public static string FormatearNombreSri(string ruc, string codigoTipo, int anioFiscal, DateTime fechaRef, string nombreOriginal)
        {
            string clave = (codigoTipo ?? string.Empty).Trim();
            string nombreBase;
            if (!NombresNaturalesSri.TryGetValue(clave, out nombreBase))
            {
                nombreBase = Regex.Replace(clave.Replace("_", " "), @"\s+", " ").Trim();
                if (string.IsNullOrEmpty(nombreBase)) nombreBase = "Documento del expediente";
            }
            string sufijoAnio = anioFiscal > 0 ? " " + anioFiscal.ToString(CultureInfo.InvariantCulture) : string.Empty;
            string ext = (Path.GetExtension(nombreOriginal ?? ".pdf") ?? ".pdf").ToLowerInvariant();
            if (string.IsNullOrEmpty(ext)) ext = ".pdf";
            return nombreBase + sufijoAnio + ext;
        }

        public static ControlIntegridadResumenDto ObtenerControlIntegridad(ContextoOrdenRentaFlujoDto ctx, string raizAplicacion = null)
        {
            string raiz = raizAplicacion ?? HostingEnvironment.MapPath("~/") ?? AppDomain.CurrentDomain.BaseDirectory;
            var docs = RentaEmpresasFlujoService.ListarDocumentosContables(ctx.OrdenId);
            var manifiesto = LeerManifiesto(ctx.OrdenId, raiz);
            var res = new ControlIntegridadResumenDto();
            bool hayCambioVersion = false;

            foreach (var def in RentaEmpresasFlujoService.CatalogoDocumentos)
            {
                if (def.Codigo == "CARTA_CD_SRI" || def.Codigo == "LISTADO_MD5_EXCEL") continue;
                var anios = def.PorEjercicio ? ctx.Periodos : new List<int> { 0 };
                foreach (int a in anios)
                {
                    var d = docs.FirstOrDefault(x => x.CodigoTipo == def.Codigo && x.AnioFiscal == a);
                    if (def.ObligatorioPorDefecto) res.ObligatoriosTotal++;

                    if (d == null || string.IsNullOrEmpty(d.RutaArchivo))
                    {
                        bool esNoAplica = d != null && d.EstadoRevision == RentaEmpresasFlujoService.EstadoNoAplica;
                        if (esNoAplica)
                        {
                            if (def.ObligatorioPorDefecto) res.ObligatoriosCompletos++;
                            res.Items.Add(new ItemIntegridadExpedienteDto
                            {
                                CodigoTipo = def.Codigo,
                                NombreDocumento = def.Nombre,
                                TipoDocumental = def.Categoria,
                                AnioFiscal = a,
                                EsObligatorio = def.ObligatorioPorDefecto,
                                EstadoRecepcion = "NO_APLICA",
                                EstadoValidacion = "NO_APLICA",
                                EstadoIntegridad = "NO_APLICA"
                            });
                            continue;
                        }

                        if (def.ObligatorioPorDefecto)
                        {
                            res.FaltantesObligatorios.Add(def.Nombre + (a > 0 ? " (" + a + ")" : ""));
                            res.Pendientes++;
                            res.Items.Add(new ItemIntegridadExpedienteDto
                            {
                                CodigoTipo = def.Codigo,
                                NombreDocumento = def.Nombre,
                                TipoDocumental = def.Categoria,
                                AnioFiscal = a,
                                EsObligatorio = true,
                                EstadoRecepcion = "PENDIENTE",
                                EstadoValidacion = "PENDIENTE",
                                EstadoIntegridad = "PENDIENTE"
                            });
                        }
                        continue;
                    }

                    string fisica = Cliente360DocumentosService.ResolverRuta(d.RutaArchivo, raiz);
                    string md5Actual = CalcularMd5Archivo(fisica);
                    long tamActual = File.Exists(fisica) ? new FileInfo(fisica).Length : 0;

                    var prevItem = manifiesto != null
                        ? manifiesto.Items.FirstOrDefault(x => x.CodigoTipo == def.Codigo && x.AnioFiscal == a)
                        : null;

                    bool modPostHash = string.IsNullOrEmpty(md5Actual)
                        || (prevItem != null && !string.IsNullOrEmpty(prevItem.Md5Calculado) &&
                            (!string.Equals(prevItem.Md5Calculado, md5Actual, StringComparison.OrdinalIgnoreCase) || prevItem.Version != d.Version));

                    if (prevItem != null && prevItem.Version != d.Version) hayCambioVersion = true;

                    string estInt = string.IsNullOrEmpty(md5Actual) ? "RECHAZADO"
                        : (modPostHash ? "MODIFICADO DESPUÉS DEL HASH"
                        : (d.EstadoRevision == RentaEmpresasFlujoService.EstadoObservado ? "OBSERVADO"
                        : (d.EstadoRevision == RentaEmpresasFlujoService.EstadoValidado ? "VALIDADO" : "RECIBIDO")));

                    if (d.EstadoRevision == RentaEmpresasFlujoService.EstadoObservado) res.Observados++;
                    else if (d.EstadoRevision == RentaEmpresasFlujoService.EstadoValidado) res.Validados++;

                    if (def.ObligatorioPorDefecto && d.EstadoRevision != RentaEmpresasFlujoService.EstadoObservado && !modPostHash)
                        res.ObligatoriosCompletos++;

                    if (!string.IsNullOrEmpty(md5Actual)) res.ConHashCalculado++;
                    if (modPostHash) res.ModificadosPostHash++;

                    bool excluible = d.EstadoRevision == RentaEmpresasFlujoService.EstadoObservado || string.IsNullOrEmpty(md5Actual);
                    res.Items.Add(new ItemIntegridadExpedienteDto
                    {
                        DocumentoContableId = d.Id,
                        CodigoTipo = def.Codigo,
                        NombreDocumento = def.Nombre,
                        TipoDocumental = def.Categoria,
                        AnioFiscal = a,
                        EsObligatorio = def.ObligatorioPorDefecto,
                        EstadoRecepcion = "RECIBIDO",
                        EstadoValidacion = d.EstadoRevision,
                        NombreArchivoOriginal = d.NombreArchivo,
                        NombreArchivoSri = FormatearNombreSri(ctx.Ruc, def.Codigo, a, d.FechaCarga, d.NombreArchivo),
                        RutaArchivo = d.RutaArchivo,
                        TamanoBytes = tamActual,
                        Version = d.Version,
                        FechaCarga = d.FechaCarga,
                        Md5Calculado = md5Actual,
                        EstadoIntegridad = estInt,
                        IncluibleEnPaquete = !excluible
                    });
                }
            }

            // Invalidar Carta CD / Excel si cambió alguna versión desde su generación
            var docCarta = docs.FirstOrDefault(x => x.CodigoTipo == "CARTA_CD_SRI");
            var docExcel = docs.FirstOrDefault(x => x.CodigoTipo == "LISTADO_MD5_EXCEL");
            if (hayCambioVersion && (docCarta != null || docExcel != null))
            {
                if (docCarta != null && docCarta.EstadoRevision != RentaEmpresasFlujoService.EstadoObservado)
                    RentaEmpresasFlujoService.ActualizarRevisionDocumento(ctx.OrdenId, ctx.VentaId, 0, "CARTA_CD_SRI", RentaEmpresasFlujoService.EstadoObservado, "", "Versión documental modificada; regenerar Carta CD.", null, 0, "Sistema MD5");
                if (docExcel != null && docExcel.EstadoRevision != RentaEmpresasFlujoService.EstadoObservado)
                    RentaEmpresasFlujoService.ActualizarRevisionDocumento(ctx.OrdenId, ctx.VentaId, 0, "LISTADO_MD5_EXCEL", RentaEmpresasFlujoService.EstadoObservado, "", "Versión documental modificada; regenerar Listado MD5.", null, 0, "Sistema MD5");
                res.ConsistenciaCartaExcel = false;
                res.MensajeConsistencia = "Una versión documental cambió; debe regenerar la Carta CD y el Listado MD5.";
                return res;
            }

            if (docCarta == null || docExcel == null || manifiesto == null)
            {
                res.ConsistenciaCartaExcel = false;
                res.MensajeConsistencia = "Genere la Carta CD y el Listado MD5 Excel para verificar consistencia.";
            }
            else if (docCarta.EstadoRevision == RentaEmpresasFlujoService.EstadoObservado || docExcel.EstadoRevision == RentaEmpresasFlujoService.EstadoObservado)
            {
                res.ConsistenciaCartaExcel = false;
                res.MensajeConsistencia = "Carta CD o Listado MD5 invalidados por cambios previos; regenere ambos.";
            }
            else
            {
                var activosSet = res.Items.Where(i => i.IncluibleEnPaquete).Select(i => i.NombreArchivoSri + "|" + i.Md5Calculado).OrderBy(x => x).ToList();
                var manSet = manifiesto.Items.Select(i => i.NombreArchivoSri + "|" + i.Md5Calculado).OrderBy(x => x).ToList();
                bool iguales = activosSet.SequenceEqual(manSet, StringComparer.OrdinalIgnoreCase)
                    && manifiesto.VersionCartaCd == docCarta.Version
                    && manifiesto.VersionListadoExcel == docExcel.Version;
                res.ConsistenciaCartaExcel = iguales;
                res.MensajeConsistencia = iguales
                    ? "Consistente: Carta CD y Listado Excel contienen exactamente los mismos " + activosSet.Count + " archivos y códigos MD5."
                    : "Inconsistente: el inventario actual difiere de la última Carta CD / Listado MD5 generado.";
            }

            return res;
        }

        public static byte[] GenerarEscritoInicialWordBytes(
            DatosContribuyenteExpedienteDto cli,
            ValidacionContablePeriodoDto valAnio,
            ResumenCalculoPeriodoRentaDto resF101,
            string tipoReclamoPago,
            decimal valorSolicitado,
            string domicilioNotificacion,
            List<string> anexosReales,
            string raizAplicacion = null)
        {
            if (cli == null) throw new InvalidOperationException("Datos del contribuyente requeridos.");
            if (string.IsNullOrWhiteSpace(cli.NombreRepresentante) || string.IsNullOrWhiteSpace(cli.CedulaRepresentante))
                throw new InvalidOperationException("Complete el nombre y cédula del representante legal (no se permiten datos ficticios).");
            if (string.IsNullOrWhiteSpace(cli.RazonSocial) || string.IsNullOrWhiteSpace(cli.Ruc))
                throw new InvalidOperationException("Razón social y RUC del contribuyente son obligatorios.");
            if (valorSolicitado <= 0m)
                throw new InvalidOperationException("El valor definitivo solicitado debe ser mayor a cero.");

            string raiz = raizAplicacion ?? HostingEnvironment.MapPath("~/") ?? AppDomain.CurrentDomain.BaseDirectory;
            string tplPath = ResolverPlantilla(PlantillaEscritoRel, raiz);
            byte[] tplBytes = File.ReadAllBytes(tplPath);

            int anio = valAnio != null ? valAnio.AnioFiscal : (resF101 != null ? resF101.AnioFiscal : DateTime.Now.Year);
            decimal impCausado = resF101 != null ? resF101.ImpuestoCausadoAjustado : 0m;
            decimal impDef = impCausado;
            decimal ret = valAnio != null && valAnio.RetencionesSustentadas > 0 ? valAnio.RetencionesSustentadas : (resF101 != null ? resF101.RetencionesDeclarado : 0m);
            decimal credAnt = valAnio != null && valAnio.CreditoAniosAntSustentado > 0 ? valAnio.CreditoAniosAntSustentado : (resF101 != null ? resF101.CreditoAniosAntDeclarado : 0m);
            string pagoTxt = string.Equals(tipoReclamoPago, "INDEBIDO", StringComparison.OrdinalIgnoreCase) ? "INDEBIDO" : "EXCESO";
            string dirNotif = string.IsNullOrWhiteSpace(domicilioNotificacion) ? (string.IsNullOrWhiteSpace(cli.Direccion) ? cli.Ciudad : cli.Direccion) : domicilioNotificacion.Trim();
            string correo = string.IsNullOrWhiteSpace(cli.Correo) ? "Sin correo registrado" : cli.Correo.Trim();

            var map = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                { "«NOMBRE»", cli.NombreRepresentante.Trim() },
                { "«CEDULA»", cli.CedulaRepresentante.Trim() },
                { "«EMPRESA»", cli.RazonSocial.Trim() },
                { "«RUC»", cli.Ruc.Trim() },
                { "«PAGO»", pagoTxt },
                { "«EJERCICIO»", anio.ToString(CultureInfo.InvariantCulture) },
                { "«VALOR»", valorSolicitado.ToString("N2", CultureInfo.InvariantCulture) },
                { "«CORREO»", correo },
                { "«IMP_CAUSADO»", "$ " + impCausado.ToString("N2", CultureInfo.InvariantCulture) },
                { "«IMP_DEFINITIVO»", "$ " + impDef.ToString("N2", CultureInfo.InvariantCulture) },
                { "«RETENCIONES»", "$ " + ret.ToString("N2", CultureInfo.InvariantCulture) },
                { "«CRED_AÑOS»", "$ " + credAnt.ToString("N2", CultureInfo.InvariantCulture) },
                { "«SALDO_A_FAVOR»", "$ " + valorSolicitado.ToString("N2", CultureInfo.InvariantCulture) }
            };

            using (var ms = new MemoryStream())
            {
                ms.Write(tplBytes, 0, tplBytes.Length);
                ms.Position = 0;
                using (var doc = WordprocessingDocument.Open(ms, true))
                {
                    var body = doc.MainDocumentPart.Document.Body;
                    foreach (var p in body.Descendants<Paragraph>().ToList())
                    {
                        string txt = p.InnerText ?? string.Empty;
                        if (txt.Contains("Av. Eloy Alfaro N33-231"))
                        {
                            ReemplazarParrafoConservandoEstilo(p, "Solicito que cualquier notificación me sea enviada en " + dirNotif + ", y/o por medio de notificación electrónica a través de la página web del SRI.");
                            continue;
                        }
                        if (txt.Trim() == "1524013906500")
                        {
                            ReemplazarParrafoConservandoEstilo(p, "");
                            continue;
                        }
                        string actualizado = AplicarMapaMerge(txt, map);
                        if (txt.Contains("con domicilio en la ciudad de Quito") && !string.IsNullOrWhiteSpace(cli.Ciudad))
                            actualizado = actualizado.Replace("ciudad de Quito", "ciudad de " + cli.Ciudad.Trim());
                        if (actualizado != txt || txt.Contains("MERGEFIELD"))
                            ReemplazarParrafoConservandoEstilo(p, LimpiarResiduosMerge(actualizado));
                    }

                    // Actualizar lista de Documentación Anexa con los archivos reales del expediente
                    if (anexosReales != null && anexosReales.Count > 0)
                    {
                        var pAnexos = body.Elements<Paragraph>().ToList();
                        int idxIni = pAnexos.FindIndex(x => (x.InnerText ?? "").Contains("Documentación Anexa"));
                        int idxFin = pAnexos.FindIndex(x => (x.InnerText ?? "").Contains("Por la atención que dé al presente"));
                        if (idxIni >= 0 && idxFin > idxIni + 1)
                        {
                            Paragraph plantillaItem = pAnexos[idxIni + 1];
                            for (int k = idxIni + 2; k < idxFin; k++)
                                pAnexos[k].Remove();
                            ReemplazarParrafoConservandoEstilo(plantillaItem, "• " + anexosReales[0]);
                            Paragraph prev = plantillaItem;
                            for (int k = 1; k < anexosReales.Count; k++)
                            {
                                var nuevoP = (Paragraph)plantillaItem.CloneNode(true);
                                ReemplazarParrafoConservandoEstilo(nuevoP, "• " + anexosReales[k]);
                                prev.InsertAfterSelf(nuevoP);
                                prev = nuevoP;
                            }
                        }
                    }

                    RentaDocumentosGeneracionService.DesvincularCombinacionCorrespondencia(doc);
                    doc.MainDocumentPart.Document.Save();
                }
                return ms.ToArray();
            }
        }

        public static int GenerarYGuardarEscritoInicial(
            ContextoOrdenRentaFlujoDto ctx,
            DatosContribuyenteExpedienteDto cli,
            int anioFiscal,
            string tipoReclamoPago,
            decimal valorSolicitado,
            string domicilioNotificacion,
            int usuarioId,
            string usuarioNombre,
            string raizAplicacion = null)
        {
            var matriz = AnalisisDocumentalRentaService.ObtenerMatriz(AnalisisDocumentalRentaService.OrigenOrden, ctx.OrdenId, ctx.Periodos, 68);
            var docs = RentaEmpresasFlujoService.ListarDocumentosContables(ctx.OrdenId);
            var regs = RentaEmpresasFlujoService.ListarRegistrosContables(ctx.OrdenId);
            var vals = RentaEmpresasFlujoService.CalcularValidacionesYResumen(matriz, docs, regs);
            var valAnio = vals.FirstOrDefault(v => v.AnioFiscal == anioFiscal);
            matriz.ResumenPorAnio.TryGetValue(anioFiscal, out var resF101);

            var anexos = docs.Where(d => d.CodigoTipo != "ESCRITO_INICIAL_RENTA" && d.CodigoTipo != "CARTA_CD_SRI" && d.CodigoTipo != "LISTADO_MD5_EXCEL" && !string.IsNullOrEmpty(d.RutaArchivo))
                .Select(d => d.NombreTipo + (d.AnioFiscal > 0 ? " (" + d.AnioFiscal + ")" : "") + " - " + d.NombreArchivo)
                .ToList();

            byte[] bytes = GenerarEscritoInicialWordBytes(cli, valAnio, resF101, tipoReclamoPago, valorSolicitado, domicilioNotificacion, anexos, raizAplicacion);
            string nombre = string.Format(CultureInfo.InvariantCulture, "Escrito_Inicial_Renta_{0}_{1}.docx", ctx.Ruc, anioFiscal);
            return RentaEmpresasFlujoService.GuardarDocumentoContable(
                ctx.OrdenId, ctx.VentaId, anioFiscal, "ESCRITO_INICIAL_RENTA", nombre, bytes, valorSolicitado,
                "Escrito inicial generado automáticamente (" + tipoReclamoPago + "). Requiere revisión jurídica antes de firmar.",
                usuarioId, usuarioNombre, raizAplicacion);
        }

        public static byte[] GenerarCartaCdWordBytes(
            DatosContribuyenteExpedienteDto cli,
            List<int> periodos,
            List<ItemIntegridadExpedienteDto> itemsIncluidos,
            string canalPresentacion,
            string numRequerimientoSri,
            string marcaMedio,
            string tipoMedio,
            string serieMedio,
            DateTime fechaEmision,
            string raizAplicacion = null)
        {
            if (cli == null || string.IsNullOrWhiteSpace(cli.NombreRepresentante) || string.IsNullOrWhiteSpace(cli.CedulaRepresentante))
                throw new InvalidOperationException("Complete nombre y cédula del representante legal para generar la Carta CD.");
            if (itemsIncluidos == null || itemsIncluidos.Count == 0)
                throw new InvalidOperationException("No existen documentos digitales válidos para incluir en la Carta CD.");

            string raiz = raizAplicacion ?? HostingEnvironment.MapPath("~/") ?? AppDomain.CurrentDomain.BaseDirectory;
            string tplPath = ResolverPlantilla(PlantillaCartaCdRel, raiz);
            byte[] tplBytes = File.ReadAllBytes(tplPath);

            string fechaTxt = (string.IsNullOrWhiteSpace(cli.Ciudad) ? "Quito" : cli.Ciudad.Trim()) + ", " + fechaEmision.ToString("dd 'de' MMMM 'de' yyyy", CultureInfo.GetCultureInfo("es-EC"));
            string domicilio = string.IsNullOrWhiteSpace(cli.Ciudad) ? "QUITO" : cli.Ciudad.Trim().ToUpperInvariant();
            string tramiteTxt = "RECLAMO ADMINISTRATIVO DE IMPUESTO A LA RENTA - EJERCICIO(S) " + string.Join(", ", periodos);
            bool esCanalElectronico = string.Equals(canalPresentacion, "CANAL_ELECTRONICO", StringComparison.OrdinalIgnoreCase);

            using (var ms = new MemoryStream())
            {
                ms.Write(tplBytes, 0, tplBytes.Length);
                ms.Position = 0;
                using (var doc = WordprocessingDocument.Open(ms, true))
                {
                    var body = doc.MainDocumentPart.Document.Body;
                    foreach (var p in body.Elements<Paragraph>().ToList())
                    {
                        string txt = p.InnerText ?? string.Empty;
                        if (txt.StartsWith("Lugar y fecha:", StringComparison.OrdinalIgnoreCase))
                            ReemplazarParrafoConservandoEstilo(p, "Lugar y fecha: " + fechaTxt);
                        else if (txt.Contains("QUIÑONEZ ANGULO JORGE ORLANDO") && txt.Contains("resolución NAC-DGERCGC16-00000152"))
                            ReemplazarParrafoConservandoEstilo(p, string.Format(CultureInfo.InvariantCulture,
                                "De conformidad con lo establecido en la resolución NAC-DGERCGC16-00000152, por medio de la presente carta, yo, {0} con documento de identificación número {1} en mi calidad de representante legal de {2} con número de RUC {3} cuyo domicilio es {4} entrego información digital de soporte para revisión del Servicio de Rentas Internas. Esta entrega la realizo dentro de:",
                                cli.NombreRepresentante.Trim(), cli.CedulaRepresentante.Trim(), cli.RazonSocial.Trim(), cli.Ruc.Trim(), domicilio));
                        else if (txt.StartsWith("El trámite o anexo de", StringComparison.OrdinalIgnoreCase))
                            ReemplazarParrafoConservandoEstilo(p, "El trámite o anexo de: " + tramiteTxt);
                        else if (txt.StartsWith("El requerimiento de información No.", StringComparison.OrdinalIgnoreCase))
                            ReemplazarParrafoConservandoEstilo(p, "El requerimiento de información No. " + (string.IsNullOrWhiteSpace(numRequerimientoSri) ? "N/A" : numRequerimientoSri.Trim()) + " (En el caso de respuesta a una solicitud de información).");
                        else if (txt.StartsWith("La presentación de", StringComparison.OrdinalIgnoreCase))
                            ReemplazarParrafoConservandoEstilo(p, "La presentación de documentación digital de respaldo para reclamo de Impuesto a la Renta (" + (esCanalElectronico ? "Canales electrónicos SRI" : "Ventanilla SRI") + ").");
                        else if (txt.StartsWith("Marca medio magnético:", StringComparison.OrdinalIgnoreCase))
                            ReemplazarParrafoConservandoEstilo(p, "Marca medio magnético: " + (esCanalElectronico ? "N/A (Canal electrónico)" : (string.IsNullOrWhiteSpace(marcaMedio) ? "VERBATIM" : marcaMedio.Trim())));
                        else if (txt.StartsWith("Tipo medio magnético:", StringComparison.OrdinalIgnoreCase))
                            ReemplazarParrafoConservandoEstilo(p, "Tipo medio magnético: " + (esCanalElectronico ? "CANAL ELECTRÓNICO SRI" : (string.IsNullOrWhiteSpace(tipoMedio) ? "CD" : tipoMedio.Trim())));
                        else if (txt.StartsWith("Número/ código de serie medio magnético:", StringComparison.OrdinalIgnoreCase))
                            ReemplazarParrafoConservandoEstilo(p, "Número/ código de serie medio magnético: " + (esCanalElectronico ? "N/A" : (string.IsNullOrWhiteSpace(serieMedio) ? "S/N" : serieMedio.Trim())));
                        else if (txt.StartsWith("Cantidad de documentos digitales ingresados:", StringComparison.OrdinalIgnoreCase))
                            ReemplazarParrafoConservandoEstilo(p, "Cantidad de documentos digitales ingresados: " + itemsIncluidos.Count.ToString(CultureInfo.InvariantCulture));
                        else if (txt.Contains("MERGEFIELD NOMBRE") || txt.Trim() == "QUIÑONEZ ANGULO JORGE ORLANDO")
                            ReemplazarParrafoConservandoEstilo(p, cli.NombreRepresentante.Trim());
                        else if (txt.Contains("Representante legal de"))
                            ReemplazarParrafoConservandoEstilo(p, "Representante legal de " + cli.RazonSocial.Trim());
                    }

                    // Poblar tabla MD5 (excluyendo la propia Carta CD)
                    var tabla = body.Elements<Table>().FirstOrDefault();
                    if (tabla != null)
                    {
                        var filas = tabla.Elements<TableRow>().ToList();
                        if (filas.Count >= 3)
                        {
                            TableRow filaPlantilla = filas[2];
                            for (int i = 2; i < filas.Count; i++)
                                filas[i].Remove();

                            for (int idx = 0; idx < itemsIncluidos.Count; idx++)
                            {
                                var item = itemsIncluidos[idx];
                                var nuevaFila = (TableRow)filaPlantilla.CloneNode(true);
                                var celdas = nuevaFila.Elements<TableCell>().ToList();
                                if (celdas.Count >= 2)
                                {
                                    var p0 = celdas[0].Elements<Paragraph>().FirstOrDefault();
                                    var p1 = celdas[1].Elements<Paragraph>().FirstOrDefault();
                                    if (p0 != null) ReemplazarParrafoConservandoEstilo(p0, (idx + 1) + ". " + item.NombreArchivoSri);
                                    if (p1 != null) ReemplazarParrafoConservandoEstilo(p1, item.Md5Calculado);
                                }
                                tabla.AppendChild(nuevaFila);
                            }
                        }
                    }

                    RentaDocumentosGeneracionService.DesvincularCombinacionCorrespondencia(doc);
                    doc.MainDocumentPart.Document.Save();
                }
                return ms.ToArray();
            }
        }

        public static byte[] GenerarListadoMd5ExcelBytes(List<ItemIntegridadExpedienteDto> itemsIncluidos)
        {
            using (var pkg = new ExcelPackage())
            {
                var ws = pkg.Workbook.Worksheets.Add("Listado_MD5");
                ws.Cells[1, 1].Value = "N.º";
                ws.Cells[1, 2].Value = "Nombre del documento";
                ws.Cells[1, 3].Value = "Ejercicio";
                ws.Cells[1, 4].Value = "Código MD5";
                ws.Row(1).Style.Font.Bold = true;

                for (int i = 0; i < itemsIncluidos.Count; i++)
                {
                    int r = i + 2;
                    ws.Cells[r, 1].Value = i + 1;
                    ws.Cells[r, 2].Value = itemsIncluidos[i].NombreArchivoSri;
                    ws.Cells[r, 3].Value = itemsIncluidos[i].AnioFiscal > 0 ? itemsIncluidos[i].AnioFiscal.ToString(CultureInfo.InvariantCulture) : "General";
                    ws.Cells[r, 4].Value = itemsIncluidos[i].Md5Calculado;
                }
                ws.Cells[1, 1, Math.Max(2, itemsIncluidos.Count + 1), 4].AutoFitColumns();
                return pkg.GetAsByteArray();
            }
        }

        public static ManifiestoMd5OrdenDto GenerarCartaCdYListadoMd5(
            ContextoOrdenRentaFlujoDto ctx,
            DatosContribuyenteExpedienteDto cli,
            string canalPresentacion,
            string numRequerimientoSri,
            string marcaMedio,
            string tipoMedio,
            string serieMedio,
            int usuarioId,
            string usuarioNombre,
            string raizAplicacion = null)
        {
            string raiz = raizAplicacion ?? HostingEnvironment.MapPath("~/") ?? AppDomain.CurrentDomain.BaseDirectory;
            var control = ObtenerControlIntegridad(ctx, raiz);
            if (control.FaltantesObligatorios.Count > 0)
                throw new InvalidOperationException("No se puede generar la Carta CD porque faltan documentos obligatorios: " + string.Join(", ", control.FaltantesObligatorios));
            if (control.Observados > 0)
                throw new InvalidOperationException("No se puede generar la Carta CD mientras existan documentos en estado OBSERVADO.");

            var incluidos = control.Items.Where(i => i.IncluibleEnPaquete && !string.IsNullOrEmpty(i.Md5Calculado)).ToList();
            if (incluidos.Count == 0)
                throw new InvalidOperationException("No hay documentos digitales recibidos para incluir en la Carta CD.");

            byte[] cartaBytes = GenerarCartaCdWordBytes(cli, ctx.Periodos, incluidos, canalPresentacion, numRequerimientoSri, marcaMedio, tipoMedio, serieMedio, DateTime.Now, raiz);
            byte[] excelBytes = GenerarListadoMd5ExcelBytes(incluidos);

            RentaEmpresasFlujoService.GuardarDocumentoContable(
                ctx.OrdenId, ctx.VentaId, 0, "CARTA_CD_SRI", "Carta_CD_" + ctx.Ruc + ".docx", cartaBytes, null,
                "Carta CD generada con " + incluidos.Count + " archivo(s) y códigos MD5 verificados.", usuarioId, usuarioNombre, raiz);

            RentaEmpresasFlujoService.GuardarDocumentoContable(
                ctx.OrdenId, ctx.VentaId, 0, "LISTADO_MD5_EXCEL", "Listado_MD5_" + ctx.Ruc + ".xlsx", excelBytes, null,
                "Listado Excel MD5 sincronizado con Carta CD (" + incluidos.Count + " archivo(s)).", usuarioId, usuarioNombre, raiz);

            var docsActual = RentaEmpresasFlujoService.ListarDocumentosContables(ctx.OrdenId);
            var dCarta = docsActual.First(d => d.CodigoTipo == "CARTA_CD_SRI");
            var dExcel = docsActual.First(d => d.CodigoTipo == "LISTADO_MD5_EXCEL");

            var manifiesto = new ManifiestoMd5OrdenDto
            {
                OrdenId = ctx.OrdenId,
                FechaGeneracionUtc = DateTime.UtcNow,
                VersionCartaCd = dCarta.Version,
                VersionListadoExcel = dExcel.Version,
                Md5CartaCd = CalcularMd5Bytes(cartaBytes),
                Md5ListadoExcel = CalcularMd5Bytes(excelBytes),
                Items = incluidos
            };
            GuardarManifiesto(ctx.OrdenId, manifiesto, raiz);
            return manifiesto;
        }

        public static byte[] PrepararPaqueteDefinitivoZip(ContextoOrdenRentaFlujoDto ctx, string raizAplicacion = null)
        {
            string raiz = raizAplicacion ?? HostingEnvironment.MapPath("~/") ?? AppDomain.CurrentDomain.BaseDirectory;
            var control = ObtenerControlIntegridad(ctx, raiz);
            if (!control.ListoParaPaqueteFinal)
                throw new InvalidOperationException("No se puede preparar el paquete definitivo: " + (control.FaltantesObligatorios.Count > 0 ? "faltan documentos obligatorios. " : "") + control.MensajeConsistencia);

            var docs = RentaEmpresasFlujoService.ListarDocumentosContables(ctx.OrdenId);
            var dCarta = docs.FirstOrDefault(d => d.CodigoTipo == "CARTA_CD_SRI");
            var dExcel = docs.FirstOrDefault(d => d.CodigoTipo == "LISTADO_MD5_EXCEL");
            if (dCarta == null || dExcel == null)
                throw new InvalidOperationException("Debe generar la Carta CD y el Listado MD5 antes de preparar el paquete.");

            var manifiesto = LeerManifiesto(ctx.OrdenId, raiz);
            using (var ms = new MemoryStream())
            {
                using (var zip = new ZipArchive(ms, ZipArchiveMode.Create, true))
                {
                    foreach (var item in control.Items.Where(i => i.IncluibleEnPaquete))
                    {
                        string fisica = Cliente360DocumentosService.ResolverRuta(item.RutaArchivo, raiz);
                        if (!File.Exists(fisica)) throw new InvalidOperationException("Falta archivo físico: " + item.NombreArchivoOriginal);
                        var entry = zip.CreateEntry(item.NombreArchivoSri, System.IO.Compression.CompressionLevel.Optimal);
                        using (var es = entry.Open())
                        using (var fs = File.OpenRead(fisica))
                            fs.CopyTo(es);
                    }

                    string fisCarta = Cliente360DocumentosService.ResolverRuta(dCarta.RutaArchivo, raiz);
                    var eCarta = zip.CreateEntry(FormatearNombreSri(ctx.Ruc, "CARTA_CD", 0, dCarta.FechaCarga, dCarta.NombreArchivo), System.IO.Compression.CompressionLevel.Optimal);
                    using (var es = eCarta.Open()) using (var fs = File.OpenRead(fisCarta)) fs.CopyTo(es);

                    string fisExcel = Cliente360DocumentosService.ResolverRuta(dExcel.RutaArchivo, raiz);
                    var eExcel = zip.CreateEntry(FormatearNombreSri(ctx.Ruc, "LISTADO_MD5", 0, dExcel.FechaCarga, dExcel.NombreArchivo), System.IO.Compression.CompressionLevel.Optimal);
                    using (var es = eExcel.Open()) using (var fs = File.OpenRead(fisExcel)) fs.CopyTo(es);

                    var eMan = zip.CreateEntry("manifiesto_md5.json", System.IO.Compression.CompressionLevel.Optimal);
                    byte[] manBytes = Encoding.UTF8.GetBytes(JsonConvert.SerializeObject(manifiesto, Formatting.Indented));
                    using (var es = eMan.Open()) es.Write(manBytes, 0, manBytes.Length);
                }
                return ms.ToArray();
            }
        }

        private static string RutaManifiesto(int ordenId, string raiz)
        {
            return Path.Combine(raiz, "Documentos", "OrdenesDevoluciones", ordenId.ToString(CultureInfo.InvariantCulture), "EXPEDIENTE_SRI", "manifiesto_md5.json");
        }

        private static void GuardarManifiesto(int ordenId, ManifiestoMd5OrdenDto man, string raiz)
        {
            string p = RutaManifiesto(ordenId, raiz);
            Directory.CreateDirectory(Path.GetDirectoryName(p));
            File.WriteAllText(p, JsonConvert.SerializeObject(man, Formatting.Indented), Encoding.UTF8);
        }

        private static ManifiestoMd5OrdenDto LeerManifiesto(int ordenId, string raiz)
        {
            string p = RutaManifiesto(ordenId, raiz);
            if (!File.Exists(p)) return null;
            try { return JsonConvert.DeserializeObject<ManifiestoMd5OrdenDto>(File.ReadAllText(p, Encoding.UTF8)); }
            catch { return null; }
        }

        private static string ResolverPlantilla(string rel, string raiz)
        {
            string clean = rel.Replace("~/", "").Replace('/', Path.DirectorySeparatorChar);
            string path = Path.Combine(raiz, clean);
            if (!File.Exists(path))
                throw new InvalidOperationException("No se encontró la plantilla oficial: " + clean);
            return path;
        }

        private static string AplicarMapaMerge(string texto, Dictionary<string, string> map)
        {
            string res = texto;
            foreach (var kv in map)
                res = res.Replace(kv.Key, kv.Value);
            return res;
        }

        private static string LimpiarResiduosMerge(string texto)
        {
            return Regex.Replace(texto ?? string.Empty, @"\bMERGEFIELD\s+[A-Z0-9_Ñ]+\s*", "", RegexOptions.IgnoreCase).Trim();
        }

        private static void ReemplazarParrafoConservandoEstilo(Paragraph p, string nuevoTexto)
        {
            var firstRun = p.Elements<Run>().FirstOrDefault();
            RunProperties rPr = firstRun != null && firstRun.RunProperties != null
                ? (RunProperties)firstRun.RunProperties.CloneNode(true)
                : null;
            p.RemoveAllChildren<Run>();
            p.RemoveAllChildren<SimpleField>();
            var r = new Run();
            if (rPr != null) r.AppendChild(rPr);
            r.AppendChild(new Text(nuevoTexto ?? string.Empty) { Space = DocumentFormat.OpenXml.SpaceProcessingModeValues.Preserve });
            p.AppendChild(r);
        }
    }
}
