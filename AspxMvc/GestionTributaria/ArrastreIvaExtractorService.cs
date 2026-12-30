using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using ExcelDataReader;
using OfficeOpenXml;

namespace AspxMvc.GestionTributaria
{
    public class ArrastreIvaExtractorService
    {
        private static readonly CultureInfo UsCulture = new CultureInfo("en-US");

        private class ItemRetencionIva
        {
            public string CodigoRetencion { get; set; }
            public decimal BaseImponible { get; set; }
            public decimal PorcentajeRetener { get; set; }
            public decimal ValorRetenido { get; set; }
            public string CodDocSustento { get; set; }
            public string NumDocSustento { get; set; }
            public DateTime FechaEmisionDocSustento { get; set; }
        }

        /// <summary>
        /// Extrae comprobantes de retención desde un archivo XML nativo del SRI (comprobanteRetencion v1.0.0 o v2.0.0).
        /// Mantiene compatibilidad total con la firma histórica.
        /// </summary>
        public List<ArrastreComprobanteDto> ExtraerDesdeXml(string xmlContent, int ordenId, int? expedienteDocumentoId, int usuarioId)
        {
            string msg, ver;
            bool inc;
            return ExtraerDesdeXmlInterno(xmlContent, ordenId, expedienteDocumentoId, usuarioId, out msg, out ver, out inc);
        }

        /// <summary>
        /// Extracción detallada con reporte de versión, mensajes y detección de datos obligatorios incompletos.
        /// Soporta esquemas v1.0.0 y v2.0.0, namespaces y consolidación de conceptos IVA.
        /// </summary>
        public List<ArrastreComprobanteDto> ExtraerDesdeXmlInterno(
            string xmlContent,
            int ordenId,
            int? expedienteDocumentoId,
            int usuarioId,
            out string mensajeExtraccion,
            out string versionEsquema,
            out bool esIncompleto)
        {
            mensajeExtraccion = null;
            versionEsquema = "1.0.0";
            esIncompleto = false;

            var comprobantes = new List<ArrastreComprobanteDto>();
            if (string.IsNullOrWhiteSpace(xmlContent))
            {
                mensajeExtraccion = "Contenido XML vacío.";
                return comprobantes;
            }

            try
            {
                // Calcular hash SHA256 del contenido
                string sha256;
                using (var sha = SHA256.Create())
                {
                    byte[] bytes = sha.ComputeHash(Encoding.UTF8.GetBytes(xmlContent));
                    var sb = new StringBuilder();
                    foreach (byte b in bytes)
                        sb.Append(b.ToString("x2"));
                    sha256 = sb.ToString();
                }

                // Parsear XML
                XDocument doc = AspxMvc.Clases.XmlLecturaSegura.CargarXDocumentSeguro(xmlContent);
                XElement root = doc.Root;
                if (root == null)
                {
                    mensajeExtraccion = "Documento XML sin elemento raíz.";
                    return comprobantes;
                }

                var nodosRetencion = new List<XElement>();

                if (string.Equals(root.Name.LocalName, "comprobanteRetencion", StringComparison.OrdinalIgnoreCase))
                {
                    nodosRetencion.Add(root);
                }
                else
                {
                    var nodosAutorizacion = string.Equals(root.Name.LocalName, "autorizacion", StringComparison.OrdinalIgnoreCase)
                        ? new List<XElement> { root }
                        : ObtenerDescendientes(root, "autorizacion").ToList();

                    if (nodosAutorizacion.Count > 0)
                    {
                        foreach (var aut in nodosAutorizacion)
                        {
                            var compElem = ObtenerElemento(aut, "comprobante");
                            if (compElem != null && !string.IsNullOrWhiteSpace(compElem.Value))
                            {
                                string innerXml = compElem.Value.Trim();
                                if (innerXml.StartsWith("&lt;"))
                                    innerXml = System.Web.HttpUtility.HtmlDecode(innerXml);

                                XDocument innerDoc = AspxMvc.Clases.XmlLecturaSegura.CargarXDocumentSeguro(innerXml);
                                if (innerDoc.Root != null)
                                {
                                    if (string.Equals(innerDoc.Root.Name.LocalName, "comprobanteRetencion", StringComparison.OrdinalIgnoreCase))
                                        nodosRetencion.Add(innerDoc.Root);
                                    else
                                        nodosRetencion.AddRange(ObtenerDescendientes(innerDoc.Root, "comprobanteRetencion"));
                                }
                            }
                        }
                    }

                    if (nodosRetencion.Count == 0)
                    {
                        var compsDesc = ObtenerDescendientes(root, "comprobanteRetencion").ToList();
                        if (compsDesc.Count > 0)
                        {
                            nodosRetencion.AddRange(compsDesc);
                        }
                        else
                        {
                            var infoTrib = ObtenerElemento(root, "infoTributaria");
                            string codDoc = infoTrib != null ? ObtenerValorNodo(infoTrib, "codDoc") : null;
                            if (!string.IsNullOrEmpty(codDoc) && codDoc != "07")
                            {
                                mensajeExtraccion = string.Format("El documento corresponde a tipo '{0}', no a comprobante de retención (07).", codDoc);
                                return comprobantes;
                            }
                        }
                    }
                }

                if (nodosRetencion.Count == 0)
                {
                    mensajeExtraccion = "No se localizó ningún nodo de comprobanteRetencion en el XML.";
                    return comprobantes;
                }

                foreach (var comprobanteNodo in nodosRetencion)
                {
                    var infoTributaria = ObtenerElemento(comprobanteNodo, "infoTributaria");
                    var infoCompRetencion = ObtenerElemento(comprobanteNodo, "infoCompRetencion");

                    if (infoTributaria == null || infoCompRetencion == null)
                    {
                        esIncompleto = true;
                        mensajeExtraccion = "XML no contiene infoTributaria o infoCompRetencion.";
                        continue;
                    }

                    string codDoc = ObtenerValorNodo(infoTributaria, "codDoc");
                    if (!string.IsNullOrEmpty(codDoc) && codDoc != "07")
                    {
                        mensajeExtraccion = string.Format("El tipo de documento es {0}, no 07 (Retención).", codDoc);
                        continue;
                    }

                    var versionAttr = comprobanteNodo.Attribute("version");
                    if (versionAttr != null && !string.IsNullOrWhiteSpace(versionAttr.Value))
                    {
                        versionEsquema = versionAttr.Value.Trim();
                    }

                    string rucEmisor = ObtenerValorNodo(infoTributaria, "ruc");
                    string razonSocialEmisor = ObtenerValorNodo(infoTributaria, "razonSocial");
                    string claveAcceso = ObtenerValorNodo(infoTributaria, "claveAcceso");
                    string estab = ObtenerValorNodo(infoTributaria, "estab");
                    string ptoEmi = ObtenerValorNodo(infoTributaria, "ptoEmi");
                    string secuencial = ObtenerValorNodo(infoTributaria, "secuencial");

                    DateTime fechaEmisionRetencion = DateTime.MinValue;
                    string fechaStr = ObtenerValorNodo(infoCompRetencion, "fechaEmision");
                    DateTime dt;
                    if (!string.IsNullOrEmpty(fechaStr))
                    {
                        if (DateTime.TryParseExact(fechaStr, new[] { "dd/MM/yyyy", "d/M/yyyy", "yyyy-MM-dd" }, CultureInfo.InvariantCulture, DateTimeStyles.None, out dt))
                            fechaEmisionRetencion = dt;
                        else if (DateTime.TryParse(fechaStr, out dt))
                            fechaEmisionRetencion = dt;
                    }

                    string periodoFiscalStr = ObtenerValorNodo(infoCompRetencion, "periodoFiscal");
                    int fiscalMes = 0;
                    int fiscalAnio = 0;
                    bool periodoPorVerificar = false;

                    if (!string.IsNullOrEmpty(periodoFiscalStr) && periodoFiscalStr.Contains("/"))
                    {
                        string[] parts = periodoFiscalStr.Split('/');
                        int m, a;
                        if (parts.Length == 2 && int.TryParse(parts[0], out m) && int.TryParse(parts[1], out a) && m >= 1 && m <= 12 && a >= 2000 && a <= 2100)
                        {
                            fiscalMes = m;
                            fiscalAnio = a;
                        }
                    }

                    if (fiscalMes == 0 || fiscalAnio == 0)
                    {
                        // CP11: No inventar período fiscal; marcar para verificación del asesor
                        periodoPorVerificar = true;
                        if (fechaEmisionRetencion > DateTime.MinValue)
                        {
                            fiscalAnio = fechaEmisionRetencion.Year;
                            fiscalMes = fechaEmisionRetencion.Month;
                        }
                        else
                        {
                            fiscalAnio = DateTime.Today.Year;
                            fiscalMes = DateTime.Today.Month;
                        }
                    }

                    var listaItemsIva = new List<ItemRetencionIva>();
                    int retencionesRentaOmitidas = 0;
                    var codigosNoReconocidos = new List<string>();

                    // 1. Esquema v1.0.0 (<impuestos><impuesto>...)
                    var nodoImpuestos = ObtenerElemento(comprobanteNodo, "impuestos");
                    if (nodoImpuestos != null)
                    {
                        var impuestos = nodoImpuestos.Elements().Where(e => string.Equals(e.Name.LocalName, "impuesto", StringComparison.OrdinalIgnoreCase));
                        foreach (var imp in impuestos)
                        {
                            string codImp = ObtenerValorNodo(imp, "codigo");
                            if (!EsImpuestoIvaXml(codImp, claveAcceso, ref retencionesRentaOmitidas, codigosNoReconocidos))
                                continue;

                            var item = new ItemRetencionIva
                            {
                                CodigoRetencion = ObtenerValorNodo(imp, "codigoRetencion"),
                                BaseImponible = ParseDecimal(ObtenerValorNodo(imp, "baseImponible")),
                                PorcentajeRetener = ResolverPorcentajeRetencionIva(
                                    ParseDecimal(ObtenerValorNodo(imp, "porcentajeRetener")),
                                    ObtenerValorNodo(imp, "codigoRetencion")),
                                ValorRetenido = ParseDecimal(ObtenerValorNodo(imp, "valorRetenido")),
                                CodDocSustento = ObtenerValorNodo(imp, "codDocSustento"),
                                NumDocSustento = ObtenerValorNodo(imp, "numDocSustento")
                            };

                            string fSusStr = ObtenerValorNodo(imp, "fechaEmisionDocSustento");
                            DateTime dtSust;
                            if (!string.IsNullOrEmpty(fSusStr) && DateTime.TryParseExact(fSusStr, new[] { "dd/MM/yyyy", "d/M/yyyy", "yyyy-MM-dd" }, CultureInfo.InvariantCulture, DateTimeStyles.None, out dtSust))
                                item.FechaEmisionDocSustento = dtSust;
                            else
                                item.FechaEmisionDocSustento = fechaEmisionRetencion;

                            listaItemsIva.Add(item);
                        }
                    }

                    // 2. Esquema v2.0.0 (<docsSustento><docSustento><retenciones><retencion>...)
                    var nodoDocsSustento = ObtenerElemento(comprobanteNodo, "docsSustento");
                    if (nodoDocsSustento != null)
                    {
                        var docs = nodoDocsSustento.Elements().Where(e => string.Equals(e.Name.LocalName, "docSustento", StringComparison.OrdinalIgnoreCase));
                        foreach (var docSus in docs)
                        {
                            string codDocSus = ObtenerValorNodo(docSus, "codDocSustento");
                            string numDocSus = ObtenerValorNodo(docSus, "numDocSustento");
                            DateTime fEmisionSus = fechaEmisionRetencion;
                            string fSusStr = ObtenerValorNodo(docSus, "fechaEmisionDocSustento");
                            DateTime dtSust;
                            if (!string.IsNullOrEmpty(fSusStr) && DateTime.TryParseExact(fSusStr, new[] { "dd/MM/yyyy", "d/M/yyyy", "yyyy-MM-dd" }, CultureInfo.InvariantCulture, DateTimeStyles.None, out dtSust))
                                fEmisionSus = dtSust;

                            var nodoRetenciones = ObtenerElemento(docSus, "retenciones");
                            if (nodoRetenciones != null)
                            {
                                var retenciones = nodoRetenciones.Elements().Where(e => string.Equals(e.Name.LocalName, "retencion", StringComparison.OrdinalIgnoreCase));
                                foreach (var ret in retenciones)
                                {
                                    string codImp = ObtenerValorNodo(ret, "codigo");
                                    if (!EsImpuestoIvaXml(codImp, claveAcceso, ref retencionesRentaOmitidas, codigosNoReconocidos))
                                        continue;

                                    var item = new ItemRetencionIva
                                    {
                                        CodigoRetencion = ObtenerValorNodo(ret, "codigoRetencion"),
                                        BaseImponible = ParseDecimal(ObtenerValorNodo(ret, "baseImponible")),
                                        PorcentajeRetener = ResolverPorcentajeRetencionIva(
                                            ParseDecimal(ObtenerValorNodo(ret, "porcentajeRetener")),
                                            ObtenerValorNodo(ret, "codigoRetencion")),
                                        ValorRetenido = ParseDecimal(ObtenerValorNodo(ret, "valorRetenido")),
                                        CodDocSustento = codDocSus,
                                        NumDocSustento = numDocSus,
                                        FechaEmisionDocSustento = fEmisionSus
                                    };
                                    listaItemsIva.Add(item);
                                }
                            }
                        }
                    }

                    if (listaItemsIva.Count == 0)
                    {
                        if (codigosNoReconocidos.Count > 0)
                        {
                            mensajeExtraccion = string.Format(
                                "El comprobante no contiene retenciones de IVA (código 2). Se omitieron códigos no reconocidos ({0}) para revisión sin incorporarlos como IVA.",
                                string.Join(", ", codigosNoReconocidos.Distinct()));
                        }
                        else if (retencionesRentaOmitidas > 0)
                        {
                            mensajeExtraccion = string.Format(
                                "El comprobante contiene únicamente {0} retención(es) de Impuesto a la Renta (código 1) y no registra retenciones de IVA aplicables al módulo.",
                                retencionesRentaOmitidas);
                        }
                        else
                        {
                            mensajeExtraccion = "El comprobante no contiene retenciones de IVA (código de impuesto 2). Se omitieron otros conceptos.";
                        }
                        continue;
                    }

                    // Consolidación de totales del comprobante y conservación de cada detalle IVA real (Res. NAC-DGERCGC20-00000061)
                    decimal baseTotal = listaItemsIva.Sum(i => i.BaseImponible);
                    decimal retencionTotal = listaItemsIva.Sum(i => i.ValorRetenido);

                    decimal porcentajeRet = 0m;
                    var distinctPorcentajes = listaItemsIva.Select(i => i.PorcentajeRetener).Distinct().ToList();
                    if (distinctPorcentajes.Count == 1)
                    {
                        porcentajeRet = distinctPorcentajes[0];
                    }
                    else if (listaItemsIva.Count > 0)
                    {
                        // No calcular promedio ponderado (evita porcentajes falsos como 31%); usar el porcentaje del detalle principal y preservar todos los detalles
                        porcentajeRet = listaItemsIva.OrderByDescending(i => i.ValorRetenido).First().PorcentajeRetener;
                    }

                    var sustentoPrincipal = listaItemsIva.FirstOrDefault(i => !string.IsNullOrEmpty(i.NumDocSustento)) ?? listaItemsIva[0];
                    string codDocSustento = !string.IsNullOrEmpty(sustentoPrincipal.CodDocSustento) ? sustentoPrincipal.CodDocSustento : "01";
                    string numDocSustento = sustentoPrincipal.NumDocSustento ?? "";
                    DateTime fechaEmisionDocSustento = sustentoPrincipal.FechaEmisionDocSustento > DateTime.MinValue ? sustentoPrincipal.FechaEmisionDocSustento : fechaEmisionRetencion;

                    string estabFac = "001";
                    string ptoFac = "001";
                    string secFac = "000000001";
                    if (!string.IsNullOrEmpty(numDocSustento))
                    {
                        string cleanDoc = numDocSustento.Replace("-", "").Trim();
                        if (cleanDoc.Length >= 15)
                        {
                            estabFac = cleanDoc.Substring(0, 3);
                            ptoFac = cleanDoc.Substring(3, 3);
                            secFac = cleanDoc.Substring(6, 9);
                        }
                    }

                    // Validación estricta de campos obligatorios (CP09 - Datos incompletos)
                    if (string.IsNullOrWhiteSpace(rucEmisor) || rucEmisor.Trim().Length < 10)
                    {
                        esIncompleto = true;
                        mensajeExtraccion = "RUC del emisor inválido o ausente.";
                        continue;
                    }
                    if (string.IsNullOrWhiteSpace(claveAcceso) || claveAcceso.Trim().Length != 49)
                    {
                        esIncompleto = true;
                        mensajeExtraccion = "Clave de acceso inválida (debe tener exactamente 49 dígitos).";
                        continue;
                    }
                    if (string.IsNullOrWhiteSpace(secuencial))
                    {
                        esIncompleto = true;
                        mensajeExtraccion = "Secuencial de retención ausente.";
                        continue;
                    }
                    if (fechaEmisionRetencion == DateTime.MinValue)
                    {
                        esIncompleto = true;
                        mensajeExtraccion = "Fecha de emisión de retención inválida.";
                        continue;
                    }
                    if (retencionTotal <= 0)
                    {
                        bool soloIvaCeroInformativo = listaItemsIva.Count > 0 && listaItemsIva.All(i =>
                            i.ValorRetenido == 0m
                            && i.PorcentajeRetener == 0m
                            && (string.Equals((i.CodigoRetencion ?? string.Empty).Trim(), "7", StringComparison.Ordinal)
                                || string.Equals((i.CodigoRetencion ?? string.Empty).Trim(), "8", StringComparison.Ordinal)
                                || string.Equals((i.CodigoRetencion ?? string.Empty).Trim(), "11", StringComparison.Ordinal)));
                        if (soloIvaCeroInformativo)
                        {
                            mensajeExtraccion = "Comprobante con retención informativa de IVA 0% (código 7/8/11, valor retenido $0.00). No aplica devolución de IVA.";
                            continue;
                        }

                        esIncompleto = true;
                        mensajeExtraccion = "Valor retenido de IVA es cero o no válido.";
                        continue;
                    }

                    var dto = new ArrastreComprobanteDto
                    {
                        OrdenId = ordenId,
                        ExpedienteDocumentoId = expedienteDocumentoId,
                        RucEmisor = rucEmisor.Trim(),
                        RazonSocialEmisor = !string.IsNullOrEmpty(razonSocialEmisor) ? razonSocialEmisor.Trim() : "EMISOR NO ESPECIFICADO",
                        TipoComprobanteRetenido = codDocSustento,
                        EstablecimientoFactura = estabFac,
                        PuntoEmisionFactura = ptoFac,
                        SecuencialFactura = secFac,
                        FechaEmisionFactura = fechaEmisionDocSustento,

                        EsElectronico = true,
                        ExisteEnXml = true,
                        OrigenDato = "XML",
                        ClaveAccesoSRI = claveAcceso.Trim(),
                        EstablecimientoRetencion = !string.IsNullOrEmpty(estab) ? estab.PadLeft(3, '0') : "001",
                        PuntoEmisionRetencion = !string.IsNullOrEmpty(ptoEmi) ? ptoEmi.PadLeft(3, '0') : "001",
                        SecuencialRetencion = !string.IsNullOrEmpty(secuencial) ? secuencial.PadLeft(9, '0') : "000000001",
                        FechaEmisionRetencion = fechaEmisionRetencion,
                        FechaPagoEfectiva = fechaEmisionRetencion,

                        BaseImponible = baseTotal,
                        PorcentajeRetencion = porcentajeRet,
                        ValorRetenidoTotal = retencionTotal,

                        PeriodoFiscalAnio = fiscalAnio,
                        PeriodoFiscalMes = fiscalMes,
                        EstadoAuditoria = EstadoAprobacionComprobante.Pendiente, // SIEMPRE PENDIENTE INICIALMENTE
                        EstadoConciliacion = periodoPorVerificar
                            ? EstadoConciliacionComprobante.PeriodoPorVerificar
                            : EstadoConciliacionComprobante.PendienteRevision,
                        ObservacionConciliacion = periodoPorVerificar
                            ? "Período fiscal no determinado con certeza en XML. Requiere verificación del asesor."
                            : "Extracción XML inicial pendiente de cotejo contra fuentes",
                        HashSha256Documento = sha256,
                        UsuarioCarga = usuarioId,
                        FechaCarga = DateTime.Now,
                        DetallesRetencionIva = listaItemsIva.Select(i => new ArrastreDetalleRetencionIvaDto
                        {
                            CodigoRetencion = i.CodigoRetencion,
                            BaseImponible = i.BaseImponible,
                            PorcentajeRetencion = i.PorcentajeRetener,
                            ValorRetenido = i.ValorRetenido
                        }).ToList()
                    };

                    if (listaItemsIva.Count > 1)
                    {
                        string detSerial = string.Join(";", listaItemsIva.Select(i =>
                            string.Format(CultureInfo.InvariantCulture, "{0:0.00}|{1:0.##}|{2:0.00}",
                                i.BaseImponible, i.PorcentajeRetener, i.ValorRetenido)));
                        string nota = string.Format("Retención consolidada de {0} conceptos IVA (v{1}). [DET_IVA:{2}]",
                            listaItemsIva.Count, versionEsquema, detSerial);
                        dto.ObservacionesAuditoria = nota.Length > 490 ? nota.Substring(0, 490) : nota;
                    }

                    comprobantes.Add(dto);
                }
            }
            catch (System.Xml.XmlException xmlEx)
            {
                mensajeExtraccion = "XML malformado: " + xmlEx.Message;
                throw;
            }
            catch (Exception ex)
            {
                mensajeExtraccion = "Error al procesar XML: " + ex.Message;
                System.Diagnostics.Trace.TraceError("Error al extraer comprobante desde XML: {0}", ex);
            }

            return comprobantes;
        }

        /// <summary>
        /// Procesa un lote masivo de archivos XML y ZIP con control estricto de seguridad, deduplicación y persistencia relacional.
        /// </summary>
        public ResultadoLoteProcesamientoXmlDto ProcesarLoteArchivos(
            IEnumerable<Tuple<string, Stream>> archivos,
            int ordenId,
            int usuarioId)
        {
            var resultado = new ResultadoLoteProcesamientoXmlDto();
            if (archivos == null || ordenId <= 0) return resultado;

            var repo = new ArrastreIvaRepository();
            var clavesEnLote = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            foreach (var item in archivos)
            {
                string nombreArchivo = item.Item1;
                Stream stream = item.Item2;
                resultado.TotalArchivosRecibidos++;

                if (string.IsNullOrWhiteSpace(nombreArchivo) || stream == null)
                {
                    resultado.ArchivosInvalidos++;
                    resultado.Detalles.Add(new DetalleArchivoLoteDto
                    {
                        NombreArchivo = nombreArchivo ?? "Desconocido",
                        Exitoso = false,
                        Mensaje = "Archivo nulo o stream vacío."
                    });
                    continue;
                }

                string ext = Path.GetExtension(nombreArchivo).ToLowerInvariant();

                if (ext == ".zip")
                {
                    ProcesarEntradaZip(stream, nombreArchivo, ordenId, usuarioId, repo, clavesEnLote, resultado);
                }
                else if (ext == ".xml")
                {
                    ProcesarEntradaXml(stream, nombreArchivo, ordenId, usuarioId, repo, clavesEnLote, resultado);
                }
                else
                {
                    resultado.ArchivosInvalidos++;
                    resultado.Detalles.Add(new DetalleArchivoLoteDto
                    {
                        NombreArchivo = nombreArchivo,
                        Exitoso = false,
                        Mensaje = "Extensión no permitida. Solo se admiten archivos .xml y .zip."
                    });
                }
            }

            return resultado;
        }

        private void ProcesarEntradaZip(
            Stream zipStream,
            string nombreZip,
            int ordenId,
            int usuarioId,
            ArrastreIvaRepository repo,
            HashSet<string> clavesEnLote,
            ResultadoLoteProcesamientoXmlDto resultado)
        {
            try
            {
                using (var archive = new ZipArchive(zipStream, ZipArchiveMode.Read, leaveOpen: true))
                {
                    const int MAX_ARCHIVOS_POR_ZIP = 500;
                    const long MAX_TAMANIO_DESCOMPRIMIDO = 100 * 1024 * 1024; // 100 MB

                    if (archive.Entries.Count > MAX_ARCHIVOS_POR_ZIP)
                    {
                        resultado.ArchivosInvalidos++;
                        resultado.ErroresProcesamiento++;
                        resultado.Detalles.Add(new DetalleArchivoLoteDto
                        {
                            NombreArchivo = nombreZip,
                            Exitoso = false,
                            Mensaje = string.Format("El archivo ZIP contiene demasiadas entradas ({0}). Máximo permitido: {1}.", archive.Entries.Count, MAX_ARCHIVOS_POR_ZIP)
                        });
                        return;
                    }

                    long totalBytes = 0;
                    int xmlsEnZip = 0;

                    foreach (var entry in archive.Entries)
                    {
                        if (entry.FullName.EndsWith("/") || entry.FullName.EndsWith("\\"))
                            continue;

                        totalBytes += entry.Length;
                        if (totalBytes > MAX_TAMANIO_DESCOMPRIMIDO)
                        {
                            resultado.ErroresProcesamiento++;
                            resultado.Detalles.Add(new DetalleArchivoLoteDto
                            {
                                NombreArchivo = nombreZip + " - " + entry.Name,
                                Exitoso = false,
                                Mensaje = "Se excedió el tamaño máximo descompromido permitido (100 MB)."
                            });
                            break;
                        }

                        if (!entry.Name.EndsWith(".xml", StringComparison.OrdinalIgnoreCase))
                            continue;

                        xmlsEnZip++;
                        // Seguridad Zip Slip: se lee en memoria directamente con entry.Open()
                        using (var entryStream = entry.Open())
                        {
                            string entryFileName = Path.GetFileName(entry.Name);
                            string idArchivo = string.Format("{0}/{1}", nombreZip, entryFileName);
                            ProcesarEntradaXml(entryStream, idArchivo, ordenId, usuarioId, repo, clavesEnLote, resultado);
                        }
                    }

                    if (xmlsEnZip > 0)
                    {
                        resultado.ArchivosProcesadosCorrectamente++;
                    }
                    else
                    {
                        resultado.ArchivosInvalidos++;
                        resultado.Detalles.Add(new DetalleArchivoLoteDto
                        {
                            NombreArchivo = nombreZip,
                            Exitoso = false,
                            Mensaje = "El archivo ZIP no contiene comprobantes con extensión .xml."
                        });
                    }
                }
            }
            catch (InvalidDataException exZip)
            {
                resultado.ArchivosInvalidos++;
                resultado.ErroresProcesamiento++;
                resultado.Detalles.Add(new DetalleArchivoLoteDto
                {
                    NombreArchivo = nombreZip,
                    Exitoso = false,
                    Mensaje = "Archivo ZIP corrupto o formato no válido: " + exZip.Message
                });
            }
            catch (Exception ex)
            {
                resultado.ErroresProcesamiento++;
                resultado.Detalles.Add(new DetalleArchivoLoteDto
                {
                    NombreArchivo = nombreZip,
                    Exitoso = false,
                    Mensaje = "Error al descomprimir archivo ZIP: " + ex.Message
                });
            }
        }

        private void ProcesarEntradaXml(
            Stream xmlStream,
            string nombreArchivo,
            int ordenId,
            int usuarioId,
            ArrastreIvaRepository repo,
            HashSet<string> clavesEnLote,
            ResultadoLoteProcesamientoXmlDto resultado)
        {
            string xmlContent;
            try
            {
                using (var reader = new StreamReader(xmlStream, Encoding.UTF8, true, 4096, leaveOpen: true))
                {
                    xmlContent = reader.ReadToEnd();
                }
            }
            catch (Exception exRead)
            {
                resultado.ArchivosInvalidos++;
                resultado.ErroresProcesamiento++;
                resultado.Detalles.Add(new DetalleArchivoLoteDto
                {
                    NombreArchivo = nombreArchivo,
                    Exitoso = false,
                    Mensaje = "Error de lectura de archivo: " + exRead.Message
                });
                return;
            }

            if (string.IsNullOrWhiteSpace(xmlContent))
            {
                resultado.ArchivosInvalidos++;
                resultado.Detalles.Add(new DetalleArchivoLoteDto
                {
                    NombreArchivo = nombreArchivo,
                    Exitoso = false,
                    Mensaje = "El archivo XML está vacío."
                });
                return;
            }

            var detalle = new DetalleArchivoLoteDto
            {
                NombreArchivo = nombreArchivo
            };

            try
            {
                string mensajeExtraccion;
                string versionEsquema;
                bool esIncompleto;
                var comprobantes = ExtraerDesdeXmlInterno(xmlContent, ordenId, null, usuarioId, out mensajeExtraccion, out versionEsquema, out esIncompleto);

                detalle.VersionEsquema = versionEsquema;

                if (esIncompleto)
                {
                    resultado.ComprobantesIncompletos++;
                    resultado.RegistrosRequierenRevision++;
                    detalle.Exitoso = false;
                    detalle.Incompletos = 1;
                    detalle.Mensaje = "Comprobante con datos obligatorios incompletos: " + mensajeExtraccion;
                    resultado.Detalles.Add(detalle);
                    return;
                }

                if (comprobantes == null || comprobantes.Count == 0)
                {
                    resultado.ArchivosInvalidos++;
                    detalle.Exitoso = false;
                    detalle.Mensaje = !string.IsNullOrEmpty(mensajeExtraccion)
                        ? mensajeExtraccion
                        : "No se identificaron comprobantes de retención IVA válidos.";
                    resultado.Detalles.Add(detalle);
                    return;
                }

                detalle.ComprobantesExtraidos = comprobantes.Count;
                resultado.ComprobantesExtraidos += comprobantes.Count;

                foreach (var comp in comprobantes)
                {
                    detalle.ClaveAcceso = comp.ClaveAccesoSRI;
                    detalle.TotalRetenidoIva = comp.ValorRetenidoTotal;

                    // 1. Control de duplicados en el lote actual
                    if (!string.IsNullOrEmpty(comp.ClaveAccesoSRI) && clavesEnLote.Contains(comp.ClaveAccesoSRI))
                    {
                        resultado.DuplicadosDetectados++;
                        detalle.Duplicados++;
                        detalle.Mensaje = string.Format("Comprobante duplicado en el mismo lote (Clave: {0}). Se omitió segundo registro.", comp.ClaveAccesoSRI);
                        continue;
                    }

                    // 3. Persistencia en SQL Server
                    try
                    {
                        if (comp.FechaEmisionRetencion > DateTime.MinValue)
                        {
                            detalle.Anio = comp.FechaEmisionRetencion.Year;
                            detalle.Mes = comp.FechaEmisionRetencion.Month;
                        }
                        comp.EstadoAuditoria = EstadoAprobacionComprobante.Pendiente;
                        if (string.IsNullOrEmpty(comp.EstadoConciliacion))
                            comp.EstadoConciliacion = EstadoConciliacionComprobante.PendienteRevision;

                        bool actualizado;
                        int nuevoId = repo.IncorporarComprobante(ordenId, comp, usuarioId, out actualizado);
                        if (nuevoId > 0)
                        {
                            if (actualizado)
                            {
                                resultado.DuplicadosDetectados++;
                                detalle.Duplicados++;
                            }
                            else
                            {
                                resultado.ComprobantesPersistidos++;
                                detalle.ComprobantesPersistidos++;
                            }

                            if (!string.IsNullOrEmpty(comp.ClaveAccesoSRI))
                                clavesEnLote.Add(comp.ClaveAccesoSRI);

                            detalle.Exitoso = true;
                            detalle.Mensaje = actualizado
                                ? string.Format("Actualizado sin duplicar en SQL Server (ID #{0}, Estado: {1}).", nuevoId, comp.EstadoAuditoria)
                                : string.Format("Persistido en SQL Server (ID #{0}, Estado: {1}).", nuevoId, comp.EstadoAuditoria);
                        }
                    }
                    catch (Exception exPersist)
                    {
                        resultado.ErroresProcesamiento++;
                        detalle.Exitoso = false;
                        detalle.Mensaje = "Error al persistir en SQL Server: " + exPersist.Message;
                    }
                }

                if (detalle.ComprobantesPersistidos > 0)
                    resultado.ArchivosProcesadosCorrectamente++;

                resultado.Detalles.Add(detalle);
            }
            catch (System.Xml.XmlException xmlEx)
            {
                resultado.ArchivosInvalidos++;
                resultado.ErroresProcesamiento++;
                detalle.Exitoso = false;
                detalle.Mensaje = "XML malformado: " + xmlEx.Message;
                resultado.Detalles.Add(detalle);
            }
            catch (Exception ex)
            {
                resultado.ErroresProcesamiento++;
                detalle.Exitoso = false;
                detalle.Mensaje = "Error procesando XML: " + ex.Message;
                resultado.Detalles.Add(detalle);
            }
        }

        private static decimal ResolverPorcentajeRetencionIva(decimal porcentajeXml, string codigoRetencion)
        {
            // Res. NAC-DGERCGC20-00000061: respetar porcentajeRetener del detalle IVA (escala 0..100).
            if (porcentajeXml > 0m)
            {
                if (porcentajeXml < 1m) return Math.Round(porcentajeXml * 100m, 2);
                return Math.Round(porcentajeXml, 2);
            }

            // Respaldo solo cuando porcentajeRetener viene vacío/0: catálogo oficial IVA SRI
            string cod = (codigoRetencion ?? string.Empty).Trim();
            switch (cod)
            {
                case "9":
                case "721": return 10m;
                case "10":
                case "723": return 20m;
                case "1":
                case "725": return 30m;
                case "727": return 50m;
                case "2":
                case "729": return 70m;
                case "3":
                case "731": return 100m;
                case "11": return 0m;
                default: return 0m;
            }
        }

        private static bool EsImpuestoIvaXml(string codigoImpuesto, string claveAcceso, ref int retencionesRentaOmitidas, List<string> codigosNoReconocidos)
        {
            string cod = (codigoImpuesto ?? string.Empty).Trim();
            if (cod == "2")
                return true;

            if (cod == "1")
            {
                retencionesRentaOmitidas++;
                return false;
            }

            if (cod == "6")
            {
                // Impuesto a la Salida de Divisas (ISD): excluido del módulo IVA
                return false;
            }

            string etiqueta = string.IsNullOrEmpty(cod) ? "(vacío)" : cod;
            if (!codigosNoReconocidos.Contains(etiqueta))
                codigosNoReconocidos.Add(etiqueta);

            System.Diagnostics.Trace.TraceWarning(
                "ArrastreIvaExtractorService: código de impuesto no reconocido '{0}' en clave de acceso '{1}'. Se omite sin asumir IVA.",
                etiqueta,
                claveAcceso ?? string.Empty);

            return false;
        }

        private static string ObtenerValorNodo(XElement contenedor, string nombreNodo)
        {
            if (contenedor == null) return string.Empty;
            var el = contenedor.Elements().FirstOrDefault(e => string.Equals(e.Name.LocalName, nombreNodo, StringComparison.OrdinalIgnoreCase));
            return el != null ? el.Value.Trim() : string.Empty;
        }

        private static XElement ObtenerElemento(XElement contenedor, string nombreNodo)
        {
            if (contenedor == null) return null;
            return contenedor.Elements().FirstOrDefault(e => string.Equals(e.Name.LocalName, nombreNodo, StringComparison.OrdinalIgnoreCase));
        }

        private static IEnumerable<XElement> ObtenerDescendientes(XElement contenedor, string nombreNodo)
        {
            if (contenedor == null) return Enumerable.Empty<XElement>();
            return contenedor.Descendants().Where(e => string.Equals(e.Name.LocalName, nombreNodo, StringComparison.OrdinalIgnoreCase));
        }

        private static decimal ParseDecimal(string texto)
        {
            if (string.IsNullOrWhiteSpace(texto)) return 0;
            string limpio = texto.Replace("$", "").Replace(" ", "").Trim();
            if (limpio == "-" || limpio == "") return 0;

            int lastDot = limpio.LastIndexOf('.');
            int lastComma = limpio.LastIndexOf(',');
            if (lastDot >= 0 && lastComma >= 0)
            {
                if (lastComma > lastDot)
                    limpio = limpio.Replace(".", "").Replace(',', '.');
                else
                    limpio = limpio.Replace(",", "");
            }
            else if (lastComma >= 0 && lastDot < 0)
            {
                limpio = limpio.Replace(',', '.');
            }

            if (decimal.TryParse(limpio, NumberStyles.Any, CultureInfo.InvariantCulture, out decimal res))
                return res;

            return 0;
        }

        private static decimal ObtenerValorCeldaDecimal(ExcelRange cell)
        {
            if (cell == null || cell.Value == null) return 0;
            if (cell.Value is double d) return Convert.ToDecimal(d);
            if (cell.Value is decimal m) return m;
            if (cell.Value is int i) return i;
            if (cell.Value is long l) return l;
            if (cell.Value is float f) return Convert.ToDecimal(f);
            return ParseDecimal(cell.Text ?? cell.Value.ToString());
        }

        private static bool EsFilaImpuestoNoIva(string valorImpuesto)
        {
            if (string.IsNullOrWhiteSpace(valorImpuesto)) return false;
            string v = valorImpuesto.Trim().ToUpperInvariant();
            if (v == "1" || v == "6" || v.Contains("RENTA") || v == "IR" || v.Contains("ISD") || v.Contains("SALIDA DE DIVISAS"))
                return true;
            if (v == "2" || v.Contains("IVA"))
                return false;
            return false;
        }

        /// <summary>
        /// Extrae comprobantes de retención desde el archivo Excel descargado del SRI (Levantamiento digital de comprobantes).
        /// Reconoce encabezados reales: RUC Agente, Razón Social, Serie, Secuencial, Fecha Emisión, Autorización, Base, Porcentaje y Valor.
        /// </summary>
        public List<ArrastreComprobanteDto> ExtraerDesdeExcelSri(Stream stream, int ordenId, int usuarioId, string nombreArchivo)
        {
            var detallado = ExtraerListadoSriDetallado(stream, ordenId, usuarioId, nombreArchivo);
            return detallado != null ? detallado.Comprobantes : new List<ArrastreComprobanteDto>();
        }

        public ResultadoExtraccionListadoSriDto ExtraerListadoSriDetallado(Stream stream, int ordenId, int usuarioId, string nombreArchivo)
        {
            var resultado = new ResultadoExtraccionListadoSriDto();
            if (stream == null || stream.Length == 0) return resultado;

            string ext = Path.GetExtension(nombreArchivo ?? "").ToLowerInvariant();

            // 1. Si es archivo de texto delimitado (CSV / TXT / TSV)
            if (ext == ".csv" || ext == ".txt" || ext == ".tsv")
            {
                byte[] buffer;
                if (stream is MemoryStream ms)
                {
                    buffer = ms.ToArray();
                }
                else
                {
                    using (var mem = new MemoryStream())
                    {
                        stream.CopyTo(mem);
                        buffer = mem.ToArray();
                    }
                }
                return ExtraerListadoSriDesdeTexto(buffer, ordenId, usuarioId, nombreArchivo);
            }

            // 2. Archivo Excel (.xlsx, .xlsm, .xls)
            byte[] excelBuffer;
            if (stream is MemoryStream msExcel)
            {
                excelBuffer = msExcel.ToArray();
            }
            else
            {
                using (var memExcel = new MemoryStream())
                {
                    stream.CopyTo(memExcel);
                    excelBuffer = memExcel.ToArray();
                }
            }
            if (excelBuffer.Length == 0) return resultado;

            bool esFirmaOle2 = excelBuffer.Length >= 4
                && excelBuffer[0] == 0xD0 && excelBuffer[1] == 0xCF
                && excelBuffer[2] == 0x11 && excelBuffer[3] == 0xE0;
            bool esFirmaZip = excelBuffer.Length >= 4
                && excelBuffer[0] == 0x50 && excelBuffer[1] == 0x4B
                && excelBuffer[2] == 0x03 && excelBuffer[3] == 0x04;

            if (esFirmaOle2 || (ext == ".xls" && !esFirmaZip))
            {
                try
                {
                    return ExtraerListadoSriDesdeExcelBinario(excelBuffer, ordenId, usuarioId, nombreArchivo, resultado);
                }
                catch (InvalidOperationException)
                {
                    throw;
                }
                catch (Exception exBin)
                {
                    if (esFirmaOle2)
                    {
                        System.Diagnostics.Trace.TraceError("Error al leer Excel binario (.xls) SRI: {0}", exBin);
                        throw new InvalidOperationException("No se pudo abrir el archivo Excel binario (.xls): " + exBin.Message, exBin);
                    }
                    // Si es .xls pero no es binario OLE2 (ej. CSV/TSV renombrado a .xls), intentar texto delimitado
                    return ExtraerListadoSriDesdeTexto(excelBuffer, ordenId, usuarioId, nombreArchivo);
                }
            }

            try
            {
                using (var msOpen = new MemoryStream(excelBuffer, false))
                using (var pkg = new ExcelPackage(msOpen))
                {
                    if (pkg.Workbook.Worksheets.Count == 0) return resultado;

                    // Buscar la primera hoja que contenga datos o la hoja Levantamiento / Retenciones / XML_TO_XLS
                    ExcelWorksheet ws = pkg.Workbook.Worksheets.FirstOrDefault(w =>
                        w.Name.IndexOf("Levantamiento", StringComparison.OrdinalIgnoreCase) >= 0 ||
                        w.Name.IndexOf("Retenci", StringComparison.OrdinalIgnoreCase) >= 0 ||
                        w.Name.IndexOf("XML_TO_XLS", StringComparison.OrdinalIgnoreCase) >= 0) ?? pkg.Workbook.Worksheets[1];

                    if (ws == null || ws.Dimension == null) return resultado;

                    int totalRows = ws.Dimension.Rows;
                    int totalCols = ws.Dimension.Columns;
                    var filas = new List<string[]>(totalRows);
                    for (int r = 1; r <= totalRows; r++)
                    {
                        var fila = new string[totalCols];
                        bool tieneDato = false;
                        for (int c = 1; c <= totalCols; c++)
                        {
                            string txt = (ws.Cells[r, c].Text ?? string.Empty).Trim();
                            fila[c - 1] = txt;
                            if (!string.IsNullOrEmpty(txt)) tieneDato = true;
                        }
                        if (tieneDato) filas.Add(fila);
                    }
                    if (filas.Count < 2) return resultado;
                    return ExtraerListadoSriDesdeFilas(filas, ordenId, usuarioId, nombreArchivo, esTextoDelimitado: false, resultado: resultado);
                }
            }
            catch (InvalidOperationException)
            {
                throw;
            }
            catch (Exception ex)
            {
                // Fallback a texto delimitado si no es un paquete OpenXML válido
                try
                {
                    return ExtraerListadoSriDesdeTexto(excelBuffer, ordenId, usuarioId, nombreArchivo);
                }
                catch
                {
                    System.Diagnostics.Trace.TraceError("Error al extraer comprobantes desde Excel SRI: {0}", ex);
                    throw;
                }
            }
        }

        private ResultadoExtraccionListadoSriDto ExtraerListadoSriDesdeExcelBinario(
            byte[] buffer, int ordenId, int usuarioId, string nombreArchivo, ResultadoExtraccionListadoSriDto resultado)
        {
            var hojas = new List<Tuple<string, List<string[]>>>();
            var config = new ExcelReaderConfiguration { FallbackEncoding = Encoding.GetEncoding(1252) };
            using (var ms = new MemoryStream(buffer, false))
            using (var reader = ExcelReaderFactory.CreateReader(ms, config))
            {
                do
                {
                    string nombreHoja = reader.Name ?? "Hoja";
                    var filas = new List<string[]>();
                    int rowLimit = 0;
                    while (reader.Read() && rowLimit < 50000)
                    {
                        rowLimit++;
                        int fieldCount = reader.FieldCount;
                        if (fieldCount <= 0) continue;
                        var fila = new string[fieldCount];
                        bool tieneDato = false;
                        for (int c = 0; c < fieldCount; c++)
                        {
                            string txt = FormatearCeldaExcelDataReader(reader.GetValue(c));
                            fila[c] = txt;
                            if (!string.IsNullOrEmpty(txt)) tieneDato = true;
                        }
                        if (tieneDato) filas.Add(fila);
                    }
                    if (filas.Count >= 2)
                        hojas.Add(Tuple.Create(nombreHoja, filas));
                }
                while (reader.NextResult());
            }

            if (hojas.Count == 0)
                throw new InvalidOperationException("El archivo Excel (.xls) no contiene hojas con encabezados y filas de comprobantes.");

            var ordenadas = hojas
                .OrderByDescending(h =>
                    h.Item1.IndexOf("Levantamiento", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    h.Item1.IndexOf("Retenci", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    h.Item1.IndexOf("XML_TO_XLS", StringComparison.OrdinalIgnoreCase) >= 0)
                .ToList();

            Exception ultimoError = null;
            foreach (var hoja in ordenadas)
            {
                try
                {
                    var resHoja = new ResultadoExtraccionListadoSriDto();
                    return ExtraerListadoSriDesdeFilas(hoja.Item2, ordenId, usuarioId, nombreArchivo, esTextoDelimitado: false, resultado: resHoja);
                }
                catch (InvalidOperationException exHoja)
                {
                    ultimoError = exHoja;
                }
            }

            if (ultimoError != null)
                throw ultimoError;

            return resultado;
        }

        private static string FormatearCeldaExcelDataReader(object valor)
        {
            if (valor == null || valor == DBNull.Value) return string.Empty;
            if (valor is DateTime dt)
                return dt.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture);
            if (valor is double d)
            {
                if (double.IsNaN(d) || double.IsInfinity(d)) return string.Empty;
                if (Math.Truncate(d) == d && Math.Abs(d) >= 1000000000d)
                    return d.ToString("0", CultureInfo.InvariantCulture);
                return d.ToString(CultureInfo.InvariantCulture).Trim();
            }
            if (valor is float f)
                return f.ToString(CultureInfo.InvariantCulture).Trim();
            if (valor is decimal dec)
                return dec.ToString(CultureInfo.InvariantCulture).Trim();
            return Convert.ToString(valor, CultureInfo.InvariantCulture).Trim();
        }

        private List<ArrastreComprobanteDto> ExtraerListadoSriDesdeCsv(byte[] buffer, int ordenId, int usuarioId, string nombreArchivo)
        {
            return ExtraerListadoSriDesdeTexto(buffer, ordenId, usuarioId, nombreArchivo).Comprobantes;
        }

        private static string DecodificarTextoSri(byte[] buffer, out string codificacion)
        {
            codificacion = "UTF-8";
            if (buffer == null || buffer.Length == 0) return string.Empty;

            if (buffer.Length >= 3 && buffer[0] == 0xEF && buffer[1] == 0xBB && buffer[2] == 0xBF)
            {
                codificacion = "UTF-8-BOM";
                return Encoding.UTF8.GetString(buffer, 3, buffer.Length - 3);
            }
            if (buffer.Length >= 2 && buffer[0] == 0xFF && buffer[1] == 0xFE)
            {
                codificacion = "UTF-16LE";
                return Encoding.Unicode.GetString(buffer, 2, buffer.Length - 2);
            }
            if (buffer.Length >= 2 && buffer[0] == 0xFE && buffer[1] == 0xFF)
            {
                codificacion = "UTF-16BE";
                return Encoding.BigEndianUnicode.GetString(buffer, 2, buffer.Length - 2);
            }

            try
            {
                var utf8Strict = new UTF8Encoding(false, true);
                return utf8Strict.GetString(buffer);
            }
            catch (DecoderFallbackException)
            {
                codificacion = "Windows-1252";
                return Encoding.GetEncoding(1252).GetString(buffer);
            }
        }

        private static string NormalizarEncabezadoSri(string texto)
        {
            if (string.IsNullOrWhiteSpace(texto)) return string.Empty;
            string clean = texto.Trim().TrimStart('\uFEFF').Normalize(NormalizationForm.FormD);
            var sb = new StringBuilder(clean.Length);
            bool prevUnderscore = false;
            foreach (char ch in clean)
            {
                UnicodeCategory cat = CharUnicodeInfo.GetUnicodeCategory(ch);
                if (cat == UnicodeCategory.NonSpacingMark) continue;
                char up = char.ToUpperInvariant(ch);
                if (char.IsLetterOrDigit(up))
                {
                    sb.Append(up);
                    prevUnderscore = false;
                }
                else if (up == '%')
                {
                    sb.Append('%');
                    prevUnderscore = false;
                }
                else if (!prevUnderscore && sb.Length > 0)
                {
                    sb.Append('_');
                    prevUnderscore = true;
                }
            }
            return sb.ToString().Trim('_');
        }

        private static char DetectarDelimitadorListadoSri(string[] lineas, string nombreArchivo)
        {
            string ext = Path.GetExtension(nombreArchivo ?? "").ToLowerInvariant();
            char[] candidatos = (ext == ".txt" || ext == ".tsv")
                ? new[] { '\t', ';', '|', ',' }
                : new[] { ';', '\t', ',', '|' };

            int muestras = Math.Min(lineas.Length, 12);
            char mejor = candidatos[0];
            int maxCols = 0;

            foreach (char d in candidatos)
            {
                int c0 = ParsearLineaCsv(lineas[0], d).Length;
                if (c0 < 2) continue;
                bool consistente = true;
                for (int i = 1; i < muestras; i++)
                {
                    if (ParsearLineaCsv(lineas[i], d).Length != c0)
                    {
                        consistente = false;
                        break;
                    }
                }
                if (consistente && c0 > maxCols)
                {
                    maxCols = c0;
                    mejor = d;
                }
            }
            if (maxCols >= 2) return mejor;

            string l0 = lineas[0];
            int tabs = l0.Count(c => c == '\t');
            int semis = l0.Count(c => c == ';');
            int commas = l0.Count(c => c == ',');
            int pipes = l0.Count(c => c == '|');
            if ((ext == ".txt" || ext == ".tsv") && tabs > 0) return '\t';
            if (tabs >= semis && tabs >= commas && tabs >= pipes && tabs > 0) return '\t';
            if (pipes >= semis && pipes >= commas && pipes > 0) return '|';
            if (semis >= commas && semis > 0) return ';';
            if (commas > 0) return ',';
            return (ext == ".txt" || ext == ".tsv") ? '\t' : ';';
        }

        private static bool IntentarParsearFechaSri(string texto, out DateTime fecha)
        {
            fecha = DateTime.MinValue;
            if (string.IsNullOrWhiteSpace(texto)) return false;
            string s = texto.Trim();
            string[] formatos =
            {
                "dd/MM/yyyy", "d/M/yyyy", "dd/MM/yyyy HH:mm:ss", "d/M/yyyy H:mm:ss", "dd/MM/yyyy HH:mm",
                "dd-MM-yyyy", "d-M-yyyy", "dd-MM-yyyy HH:mm:ss", "yyyy-MM-dd", "yyyy-MM-dd HH:mm:ss",
                "yyyy/MM/dd", "yyyy/MM/dd HH:mm:ss"
            };
            if (DateTime.TryParseExact(s, formatos, CultureInfo.InvariantCulture, DateTimeStyles.None, out fecha))
                return fecha.Year >= 1990 && fecha.Year <= 2100;
            if (DateTime.TryParse(s, CultureInfo.GetCultureInfo("es-EC"), DateTimeStyles.None, out fecha))
                return fecha.Year >= 1990 && fecha.Year <= 2100;
            return false;
        }

        private static bool EsComprobanteRetencionTipo(string tipo)
        {
            if (string.IsNullOrWhiteSpace(tipo)) return false;
            string norm = NormalizarEncabezadoSri(tipo);
            if (norm == "07" || norm == "7") return true;
            if (norm.Contains("FACTURA") || norm.Contains("NOTA_DE_CR") || norm.Contains("NOTA_DE_DEB")
                || norm.Contains("LIQUIDACION") || norm.Contains("GUIA"))
                return false;
            return norm.Contains("RETENCION");
        }

        private static bool ParsearSerieComprobanteSri(string compNum, string secNum, out string estab, out string pto, out string secuencial)
        {
            estab = "001";
            pto = "001";
            secuencial = "000000001";
            string raw = (compNum ?? "").Trim();
            if (!string.IsNullOrEmpty(raw) && raw.Contains("-"))
            {
                var parts = raw.Split('-');
                if (parts.Length < 3) return false;
                string e = Regex.Replace(parts[0], @"[^0-9]", "");
                string p = Regex.Replace(parts[1], @"[^0-9]", "");
                string s = Regex.Replace(parts[2], @"[^0-9]", "");
                if (e.Length == 0 || p.Length == 0 || s.Length == 0) return false;
                estab = e.PadLeft(3, '0');
                if (estab.Length > 3) estab = estab.Substring(estab.Length - 3);
                pto = p.PadLeft(3, '0');
                if (pto.Length > 3) pto = pto.Substring(pto.Length - 3);
                secuencial = s.PadLeft(9, '0');
                if (secuencial.Length > 9) secuencial = secuencial.Substring(secuencial.Length - 9);
                return true;
            }
            string soloDigs = Regex.Replace(raw, @"[^0-9]", "");
            if (soloDigs.Length == 15)
            {
                estab = soloDigs.Substring(0, 3);
                pto = soloDigs.Substring(3, 3);
                secuencial = soloDigs.Substring(6, 9);
                return true;
            }
            if (!string.IsNullOrWhiteSpace(secNum))
            {
                string sd = Regex.Replace(secNum, @"[^0-9]", "");
                if (sd.Length > 0)
                {
                    secuencial = sd.PadLeft(9, '0');
                    if (secuencial.Length > 9) secuencial = secuencial.Substring(secuencial.Length - 9);
                    return true;
                }
            }
            return false;
        }

        private static List<string> FormatearPeriodosIdentificados(IEnumerable<ArrastreComprobanteDto> comps)
        {
            var esEc = CultureInfo.GetCultureInfo("es-EC");
            return (comps ?? Enumerable.Empty<ArrastreComprobanteDto>())
                .Where(c => c.PeriodoFiscalAnio > 0 && c.PeriodoFiscalMes >= 1 && c.PeriodoFiscalMes <= 12)
                .Select(c => new { c.PeriodoFiscalAnio, c.PeriodoFiscalMes })
                .Distinct()
                .OrderBy(p => p.PeriodoFiscalAnio)
                .ThenBy(p => p.PeriodoFiscalMes)
                .Select(p =>
                {
                    string mes = esEc.DateTimeFormat.GetMonthName(p.PeriodoFiscalMes);
                    return (char.ToUpperInvariant(mes[0]) + mes.Substring(1)) + " " + p.PeriodoFiscalAnio;
                })
                .ToList();
        }

        public ResultadoExtraccionListadoSriDto ExtraerListadoSriDesdeTexto(byte[] buffer, int ordenId, int usuarioId, string nombreArchivo)
        {
            var resultado = new ResultadoExtraccionListadoSriDto();
            string enc;
            string texto = DecodificarTextoSri(buffer, out enc);
            resultado.CodificacionDetectada = enc;
            if (string.IsNullOrWhiteSpace(texto))
                throw new InvalidOperationException("El archivo listado SRI está vacío.");

            string[] lineas = texto
                .Split(new[] { "\r\n", "\r", "\n" }, StringSplitOptions.RemoveEmptyEntries)
                .Where(l => !string.IsNullOrWhiteSpace(l))
                .ToArray();
            if (lineas.Length < 2)
                throw new InvalidOperationException("El archivo listado SRI no contiene encabezado ni filas de comprobantes.");

            char delimitador = DetectarDelimitadorListadoSri(lineas, nombreArchivo);
            resultado.DelimitadorDetectado = delimitador == '\t' ? "TAB" : delimitador.ToString();

            var filas = new List<string[]>(lineas.Length);
            for (int r = 0; r < lineas.Length; r++)
                filas.Add(ParsearLineaCsv(lineas[r], delimitador));

            return ExtraerListadoSriDesdeFilas(filas, ordenId, usuarioId, nombreArchivo, esTextoDelimitado: true, resultado: resultado);
        }

        private ResultadoExtraccionListadoSriDto ExtraerListadoSriDesdeFilas(
            List<string[]> filas, int ordenId, int usuarioId, string nombreArchivo,
            bool esTextoDelimitado, ResultadoExtraccionListadoSriDto resultado)
        {
            int headerRow = -1;
            int colRuc = -1, colRazon = -1, colTipo = -1, colSerie = -1, colSec = -1,
                colClave = -1, colAutFecha = -1, colFechaEmision = -1, colReceptor = -1,
                colValSinImp = -1, colIva = -1, colImporteTotal = -1, colDocMod = -1,
                colBase = -1, colPorc = -1, colValorRet = -1, colImpuesto = -1,
                colEstab = -1, colPtoEmi = -1, colNumDoc = -1, colAutorizacion = -1;
            int[] colCodRetBloque = new[] { -1, -1, -1, -1 };
            int[] colBaseBloque = new[] { -1, -1, -1, -1 };
            int[] colPorcBloque = new[] { -1, -1, -1, -1 };
            int[] colValRetBloque = new[] { -1, -1, -1, -1 };
            int[] colDocSustBloque = new[] { -1, -1, -1, -1 };
            string[] encabezadosNormalizados = null;

            for (int r = 0; r < Math.Min(filas.Count, 25); r++)
            {
                string[] celdas = filas[r];
                int ruc = -1, razon = -1, tipo = -1, serie = -1, sec = -1, clave = -1,
                    autFecha = -1, fecEmis = -1, receptor = -1, valSinImp = -1, iva = -1,
                    impTotal = -1, docMod = -1, baseCol = -1, porcCol = -1, valRet = -1, impCol = -1,
                    estabCol = -1, ptoEmiCol = -1, numDocCol = -1, autorizCol = -1;
                var codB = new[] { -1, -1, -1, -1 };
                var baseB = new[] { -1, -1, -1, -1 };
                var porcB = new[] { -1, -1, -1, -1 };
                var valB = new[] { -1, -1, -1, -1 };
                var sustB = new[] { -1, -1, -1, -1 };
                var norms = new string[celdas.Length];

                for (int c = 0; c < celdas.Length; c++)
                {
                    string norm = NormalizarEncabezadoSri(celdas[c]);
                    norms[c] = norm;
                    if (string.IsNullOrEmpty(norm)) continue;

                    // Bloques de retención XML_TO_XLS (Codigo1..4, BaseImponible1..4, PorRet1..4, ValorRet1..4, NumDocSustento1..4)
                    if (norm == "CODIGO1" || norm == "CODIGO2" || norm == "CODIGO3" || norm == "CODIGO4") { codB[norm[norm.Length - 1] - '1'] = c; continue; }
                    if (norm == "BASEIMPONIBLE1" || norm == "BASEIMPONIBLE2" || norm == "BASEIMPONIBLE3" || norm == "BASEIMPONIBLE4") { baseB[norm[norm.Length - 1] - '1'] = c; continue; }
                    if (norm == "PORRET1" || norm == "PORRET2" || norm == "PORRET3" || norm == "PORRET4") { porcB[norm[norm.Length - 1] - '1'] = c; continue; }
                    if (norm == "VALORRET1" || norm == "VALORRET2" || norm == "VALORRET3" || norm == "VALORRET4") { valB[norm[norm.Length - 1] - '1'] = c; continue; }
                    if (norm == "NUMDOCSUSTENTO1" || norm == "NUMDOCSUSTENTO2" || norm == "NUMDOCSUSTENTO3" || norm == "NUMDOCSUSTENTO4") { sustB[norm[norm.Length - 1] - '1'] = c; continue; }

                    // Encabezados oficiales SRI TXT/TSV y XML_TO_XLS
                    if (norm == "RUC_EMISOR" || norm == "RUCEMISOR" || norm == "RUC_AGENTE" || norm == "RUC") ruc = c;
                    else if (norm == "RAZON_SOCIAL_EMISOR" || norm == "RAZONSOCIALEMISOR" || norm == "RAZON_SOCIAL" || norm == "EMISOR" || norm == "NOMBRE" || norm == "PROVEEDOR") razon = c;
                    else if (norm == "TIPO_COMPROBANTE" || norm == "TIPOCOMPROB" || norm == "TIPO") tipo = c;
                    else if (norm == "ESTAB") estabCol = c;
                    else if (norm == "PUNTOEMISION" || norm == "PUNTO_EMISION") ptoEmiCol = c;
                    else if (norm == "NUMERODOCUMENTO" || norm == "NUMERO_DOCUMENTO") numDocCol = c;
                    else if (norm == "SERIE_COMPROBANTE" || norm.Contains("SERIE")) serie = c;
                    else if (norm == "CLAVE_ACCESO" || norm == "CLAVEACCESO" || norm.Contains("CLAVE_DE_ACCESO")) clave = c;
                    else if (norm == "AUTORIZACION") autorizCol = c;
                    else if (norm == "FECHA_AUTORIZACION" || norm == "FECHAAUTORIZACION") autFecha = c;
                    else if (norm == "FECHA_EMISION" || norm == "FECHAEMISION" || norm == "FECHA") fecEmis = c;
                    else if (norm == "IDENTIFICACION_RECEPTOR" || norm == "RUC_RECEPTOR" || norm == "RUCRECEPTOR" || norm == "IDENTIFICACIONSUJETORET") { if (receptor < 0) receptor = c; }
                    else if (norm == "VALOR_SIN_IMPUESTOS") valSinImp = c;
                    else if (norm == "IVA" || norm == "IVA_TOTAL") iva = c;
                    else if (norm == "IMPORTE_TOTAL" || norm == "TOTAL") impTotal = c;
                    else if (norm == "NUMERO_DOCUMENTO_MODIFICADO" || norm == "DOCUMENTO_MODIFICADO" || norm == "NUMDOCMODIFICADO") docMod = c;
                    // Alias de listados Excel/CSV tradicionales
                    else if (norm.Contains("IMPUESTO") || norm.Contains("TRIBUTO")) impCol = c;
                    else if (norm.Contains("SECUENCIAL") || norm == "COMPROBANTE" || norm == "NUMERO" || norm == "NRO")
                    {
                        if (serie < 0) serie = c;
                        else if (sec < 0) sec = c;
                    }
                    else if (norm.Contains("AUTORIZA") && autFecha < 0 && clave < 0) clave = c;
                    else if (norm.Contains("BASE") && !norm.StartsWith("BASENOOBJ") && !norm.StartsWith("BASECERO") && !norm.StartsWith("BASEIVA") && !norm.StartsWith("BASE_NETA"))
                    {
                        if (baseCol < 0) baseCol = c;
                    }
                    else if (norm.Contains("%") || norm.Contains("PORCENT")) porcCol = c;
                    else if (norm.Contains("RETENIDO") || norm == "VALOR_RET" || norm == "VAL_RET" || norm == "VALOR" || norm == "MONTO")
                    {
                        if (valRet < 0) valRet = c;
                    }
                    else if (norm.Contains("RAZON") && !norm.Contains("RECEPTOR") && !norm.Contains("SUJETORET") && razon < 0) razon = c;
                    else if (norm.Contains("RUC") && !norm.Contains("RECEPTOR") && ruc < 0) ruc = c;
                    else if (norm.Contains("FECHA") && !norm.Contains("SUSTENTO") && autFecha != c && fecEmis < 0) fecEmis = c;
                }

                bool esXmlToXls = ruc >= 0 && fecEmis >= 0 && (clave >= 0 || autorizCol >= 0)
                    && (valB[0] >= 0 || codB[0] >= 0) && estabCol >= 0 && ptoEmiCol >= 0 && numDocCol >= 0;
                bool esSriTxt = ruc >= 0 && clave >= 0 && fecEmis >= 0 && serie >= 0;
                bool esSriLegacy = ruc >= 0 && valRet >= 0;
                if (esXmlToXls || esSriTxt || esSriLegacy)
                {
                    headerRow = r;
                    colRuc = ruc; colRazon = razon; colTipo = tipo; colSerie = serie; colSec = sec;
                    colClave = clave >= 0 ? clave : autorizCol; colAutFecha = autFecha; colFechaEmision = fecEmis; colReceptor = receptor;
                    colValSinImp = valSinImp; colIva = iva; colImporteTotal = impTotal; colDocMod = docMod;
                    colBase = baseCol; colPorc = porcCol; colValorRet = valRet; colImpuesto = impCol;
                    colEstab = estabCol; colPtoEmi = ptoEmiCol; colNumDoc = numDocCol; colAutorizacion = autorizCol;
                    colCodRetBloque = codB; colBaseBloque = baseB; colPorcBloque = porcB; colValRetBloque = valB; colDocSustBloque = sustB;
                    encabezadosNormalizados = norms;
                    break;
                }
            }

            string ext = Path.GetExtension(nombreArchivo ?? "").ToLowerInvariant();
            bool formatoXmlToXls = colValRetBloque[0] >= 0 && colEstab >= 0 && colPtoEmi >= 0 && colNumDoc >= 0;
            bool modoTxtRecibidos = !formatoXmlToXls && colClave >= 0 && (colTipo >= 0 || colReceptor >= 0 || ext == ".txt" || ext == ".tsv") && esTextoDelimitado;

            if (headerRow < 0)
            {
                throw new InvalidOperationException(
                    "No se reconoció la estructura ni los encabezados obligatorios del listado SRI (se requiere RUC_EMISOR, SERIE_COMPROBANTE, CLAVE_ACCESO y FECHA_EMISION, o un listado Excel/CSV válido con RUC y Valor Retenido).");
            }

            if (modoTxtRecibidos)
            {
                var faltantes = new List<string>();
                if (colRuc < 0) faltantes.Add("RUC_EMISOR");
                if (colTipo < 0) faltantes.Add("TIPO_COMPROBANTE");
                if (colSerie < 0) faltantes.Add("SERIE_COMPROBANTE");
                if (colClave < 0) faltantes.Add("CLAVE_ACCESO");
                if (colFechaEmision < 0) faltantes.Add("FECHA_EMISION");
                if (colReceptor < 0) faltantes.Add("IDENTIFICACION_RECEPTOR");
                if (faltantes.Count > 0)
                {
                    throw new InvalidOperationException(
                        "Faltan columnas obligatorias en el listado TXT del SRI: " + string.Join(", ", faltantes) + ".");
                }
            }
            else if (!formatoXmlToXls && (colRuc < 0 || colValorRet < 0))
            {
                throw new InvalidOperationException(
                    "No se pudieron identificar las columnas obligatorias en el archivo de listado SRI (se requiere RUC y Valor Retenido). Formato no reconocido.");
            }

            if (encabezadosNormalizados != null)
                resultado.ColumnasDetectadas.AddRange(encabezadosNormalizados.Where(x => !string.IsNullOrEmpty(x)));

            var clavesArchivo = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            for (int r = headerRow + 1; r < filas.Count; r++)
            {
                resultado.TotalFilasDetectadas++;
                int numFila = r + 1;
                string[] celdas = filas[r];

                int indiceMaxOblig = new[] { colRuc, colTipo, colSerie, colClave, colFechaEmision, colReceptor, colValorRet, colEstab, colPtoEmi, colNumDoc }.Where(i => i >= 0).Max();
                if (celdas.Length <= indiceMaxOblig)
                {
                    resultado.RegistrosConErrores++;
                    resultado.Errores.Add("Fila " + numFila + ": fila incompleta (columnas insuficientes).");
                    continue;
                }

                string rucRaw = (colRuc >= 0 ? celdas[colRuc] : "").Trim();
                string ruc = Regex.Replace(rucRaw, @"[^0-9]", "");
                if (string.IsNullOrEmpty(ruc) || ruc.Length != 13)
                {
                    resultado.RegistrosConErrores++;
                    resultado.Errores.Add("Fila " + numFila + ": RUC_EMISOR inválido (\"" + rucRaw + "\").");
                    continue;
                }

                string tipoDoc = (colTipo >= 0 && colTipo < celdas.Length) ? celdas[colTipo].Trim() : "";
                if (colTipo >= 0 && !string.IsNullOrEmpty(tipoDoc) && !EsComprobanteRetencionTipo(tipoDoc))
                {
                    resultado.RegistrosConErrores++;
                    resultado.Errores.Add("Fila " + numFila + ": TIPO_COMPROBANTE no corresponde a retención (\"" + tipoDoc + "\").");
                    continue;
                }
                if (modoTxtRecibidos && string.IsNullOrWhiteSpace(tipoDoc))
                {
                    resultado.RegistrosConErrores++;
                    resultado.Errores.Add("Fila " + numFila + ": TIPO_COMPROBANTE vacío.");
                    continue;
                }

                if (!formatoXmlToXls && colImpuesto >= 0 && colImpuesto < celdas.Length && EsFilaImpuestoNoIva(celdas[colImpuesto]))
                    continue;

                string receptorRaw = (colReceptor >= 0 && colReceptor < celdas.Length) ? celdas[colReceptor].Trim() : "";
                string receptor = Regex.Replace(receptorRaw, @"[^0-9]", "");
                if (modoTxtRecibidos && (receptor.Length != 10 && receptor.Length != 13))
                {
                    resultado.RegistrosConErrores++;
                    resultado.Errores.Add("Fila " + numFila + ": IDENTIFICACION_RECEPTOR inválida (\"" + receptorRaw + "\").");
                    continue;
                }

                string autRaw = (colClave >= 0 && colClave < celdas.Length) ? celdas[colClave].Trim() : "";
                if (string.IsNullOrEmpty(autRaw) && colAutorizacion >= 0 && colAutorizacion < celdas.Length)
                    autRaw = celdas[colAutorizacion].Trim();
                string claveSoloDigitos = Regex.Replace(autRaw, @"[^0-9]", "");
                if (modoTxtRecibidos || (formatoXmlToXls && !string.IsNullOrEmpty(claveSoloDigitos)))
                {
                    if (claveSoloDigitos.Length != 49)
                    {
                        resultado.RegistrosConErrores++;
                        resultado.Errores.Add("Fila " + numFila + ": CLAVE_ACCESO inválida (debe tener 49 dígitos numéricos).");
                        continue;
                    }
                    string tipoEnClave = claveSoloDigitos.Substring(8, 2);
                    if (tipoEnClave != "07")
                    {
                        resultado.RegistrosConErrores++;
                        resultado.Errores.Add("Fila " + numFila + ": CLAVE_ACCESO no corresponde a código 07 de retención.");
                        continue;
                    }
                }

                string estab, pto, secuencial;
                if (formatoXmlToXls)
                {
                    string eRaw = Regex.Replace(celdas[colEstab] ?? "", @"[^0-9]", "");
                    string pRaw = Regex.Replace(celdas[colPtoEmi] ?? "", @"[^0-9]", "");
                    string sRaw = Regex.Replace(celdas[colNumDoc] ?? "", @"[^0-9]", "");
                    if (string.IsNullOrEmpty(eRaw) || string.IsNullOrEmpty(pRaw) || string.IsNullOrEmpty(sRaw))
                    {
                        resultado.RegistrosConErrores++;
                        resultado.Errores.Add("Fila " + numFila + ": Estab / PuntoEmision / NumeroDocumento incompletos.");
                        continue;
                    }
                    estab = eRaw.Length > 3 ? eRaw.Substring(eRaw.Length - 3) : eRaw.PadLeft(3, '0');
                    pto = pRaw.Length > 3 ? pRaw.Substring(pRaw.Length - 3) : pRaw.PadLeft(3, '0');
                    secuencial = sRaw.Length > 9 ? sRaw.Substring(sRaw.Length - 9) : sRaw.PadLeft(9, '0');
                }
                else
                {
                    string compNum = (colSerie >= 0 && colSerie < celdas.Length) ? celdas[colSerie].Trim() : "";
                    string secNum = (colSec >= 0 && colSec < celdas.Length) ? celdas[colSec].Trim() : "";
                    if (!ParsearSerieComprobanteSri(compNum, secNum, out estab, out pto, out secuencial))
                    {
                        resultado.RegistrosConErrores++;
                        resultado.Errores.Add("Fila " + numFila + ": SERIE_COMPROBANTE inválida (\"" + compNum + "\").");
                        continue;
                    }
                }

                string fechaEmisionText = (colFechaEmision >= 0 && colFechaEmision < celdas.Length) ? celdas[colFechaEmision].Trim() : "";
                DateTime fechaEmision;
                if (!IntentarParsearFechaSri(fechaEmisionText, out fechaEmision))
                {
                    resultado.RegistrosConErrores++;
                    resultado.Errores.Add("Fila " + numFila + ": FECHA_EMISION inválida (\"" + fechaEmisionText + "\").");
                    continue;
                }

                if (colAutFecha >= 0 && colAutFecha < celdas.Length && !string.IsNullOrWhiteSpace(celdas[colAutFecha]))
                {
                    DateTime fechaAutTmp;
                    if (!IntentarParsearFechaSri(celdas[colAutFecha], out fechaAutTmp))
                    {
                        resultado.RegistrosConErrores++;
                        resultado.Errores.Add("Fila " + numFila + ": FECHA_AUTORIZACION inválida (\"" + celdas[colAutFecha].Trim() + "\").");
                        continue;
                    }
                }

                string autParaClave = !string.IsNullOrEmpty(claveSoloDigitos) && claveSoloDigitos.Length == 49 ? claveSoloDigitos : autRaw;
                string llaveDup = !string.IsNullOrEmpty(claveSoloDigitos) && claveSoloDigitos.Length == 49
                    ? claveSoloDigitos
                    : string.Format("{0}|{1}-{2}-{3}", ruc, estab, pto, secuencial);
                if (!clavesArchivo.Add(llaveDup))
                {
                    resultado.DuplicadosEnArchivo++;
                    continue;
                }

                string razon = (colRazon >= 0 && colRazon < celdas.Length) ? celdas[colRazon].Trim() : "";
                string docModificado = (colDocMod >= 0 && colDocMod < celdas.Length) ? celdas[colDocMod].Trim() : "";
                string valSinImpRaw = (colValSinImp >= 0 && colValSinImp < celdas.Length) ? celdas[colValSinImp].Trim() : "";
                string ivaRaw = (colIva >= 0 && colIva < celdas.Length) ? celdas[colIva].Trim() : "";
                string impTotRaw = (colImporteTotal >= 0 && colImporteTotal < celdas.Length) ? celdas[colImporteTotal].Trim() : "";

                decimal baseImp = 0m;
                decimal porc = 0m;
                decimal valRet = 0m;
                decimal? valRetSriNullable = null;

                if (formatoXmlToXls)
                {
                    bool tieneBloqueIva = false;
                    for (int b = 0; b < 4; b++)
                    {
                        int idxCod = colCodRetBloque[b];
                        int idxBase = colBaseBloque[b];
                        int idxPorc = colPorcBloque[b];
                        int idxVal = colValRetBloque[b];
                        if (idxCod < 0 && idxVal < 0) continue;

                        string codVal = (idxCod >= 0 && idxCod < celdas.Length) ? (celdas[idxCod] ?? "").Trim() : "";
                        decimal bVal = (idxBase >= 0 && idxBase < celdas.Length) ? ParseDecimal(celdas[idxBase]) : 0m;
                        decimal pVal = (idxPorc >= 0 && idxPorc < celdas.Length) ? ParseDecimal(celdas[idxPorc]) : 0m;
                        decimal vVal = (idxVal >= 0 && idxVal < celdas.Length) ? ParseDecimal(celdas[idxVal]) : 0m;
                        if (string.IsNullOrEmpty(codVal) && bVal <= 0m && vVal <= 0m) continue;

                        if (!string.IsNullOrEmpty(codVal))
                        {
                            string codNorm = codVal.Trim().ToUpperInvariant();
                            if (codNorm == "1.0" || codNorm == "6.0") codNorm = codNorm.Substring(0, 1);
                            else if (codNorm == "2.0") codNorm = "2";
                            if (EsFilaImpuestoNoIva(codNorm) || (codNorm != "2" && !codNorm.Contains("IVA")))
                                continue;
                        }

                        tieneBloqueIva = true;
                        baseImp += bVal;
                        valRet += vVal;
                        if (porc <= 0m && pVal > 0m) porc = pVal;
                        if (string.IsNullOrEmpty(docModificado) && colDocSustBloque[b] >= 0 && colDocSustBloque[b] < celdas.Length)
                            docModificado = (celdas[colDocSustBloque[b]] ?? "").Trim();
                    }

                    if (!tieneBloqueIva || (valRet <= 0m && baseImp <= 0m))
                        continue;

                    valRetSriNullable = valRet;
                }
                else
                {
                    baseImp = (colBase >= 0 && colBase < celdas.Length) ? ParseDecimal(celdas[colBase]) : 0m;
                    porc = (colPorc >= 0 && colPorc < celdas.Length) ? ParseDecimal(celdas[colPorc]) : 0m;
                    valRet = (colValorRet >= 0 && colValorRet < celdas.Length) ? ParseDecimal(celdas[colValorRet]) : 0m;

                    if (!modoTxtRecibidos)
                    {
                        if (valRet <= 0 && baseImp <= 0)
                        {
                            resultado.RegistrosConErrores++;
                            resultado.Errores.Add("Fila " + numFila + ": sin valor retenido ni base imponible.");
                            continue;
                        }
                        valRetSriNullable = valRet;
                    }
                    else
                    {
                        // En formato TXT Recibidos del SRI, si las columnas económicas vienen vacías no se inventa ningún valor ($0.00 inventado).
                        // Solo se toma valor retenido si existe explícitamente una columna de retención con importe válido > 0.
                        if (colValorRet >= 0 && valRet > 0m)
                            valRetSriNullable = valRet;
                        else
                            valRet = 0m;
                    }
                }

                bool sinImportesTxt = modoTxtRecibidos
                    && !valRetSriNullable.HasValue
                    && string.IsNullOrWhiteSpace(valSinImpRaw)
                    && string.IsNullOrWhiteSpace(ivaRaw)
                    && string.IsNullOrWhiteSpace(impTotRaw);

                string obsConcil = sinImportesTxt
                    ? "Importado desde listado TXT del SRI (sin importes económicos; pendiente XML/PDF de sustento)."
                    : "Importado desde listado digital SRI sin XML de sustento inicial";

                var dto = new ArrastreComprobanteDto
                {
                    OrdenId = ordenId,
                    RucEmisor = ruc,
                    RazonSocialEmisor = !string.IsNullOrEmpty(razon) ? razon : "Agente SRI",
                    IdentificacionReceptor = receptor,
                    NumeroDocumentoModificado = docModificado,
                    TipoComprobanteRetenido = "01",
                    EstablecimientoRetencion = estab,
                    PuntoEmisionRetencion = pto,
                    SecuencialRetencion = secuencial,
                    FechaEmisionRetencion = fechaEmision,
                    FechaPagoEfectiva = fechaEmision,
                    PeriodoFiscalAnio = fechaEmision.Year,
                    PeriodoFiscalMes = fechaEmision.Month,
                    EsElectronico = autParaClave.Length == 49,
                    ClaveAccesoSRI = autParaClave.Length == 49 ? autParaClave : null,
                    NumeroAutorizacionFisica = autParaClave.Length != 49 ? autParaClave : null,
                    BaseImponible = baseImp,
                    PorcentajeRetencion = porc > 0 ? porc : (baseImp > 0 && valRet > 0 ? Math.Round((valRet / baseImp) * 100m, 2) : 0),
                    ValorRetenidoSri = valRetSriNullable,
                    ValorRetenidoTotal = valRetSriNullable ?? 0m,
                    ExisteEnLevantamientoSri = true,
                    ExisteEnXml = false,
                    OrigenDato = modoTxtRecibidos ? "SRI_TXT" : "SRI_EXCEL",
                    EstadoAuditoria = EstadoAprobacionComprobante.Pendiente,
                    EstadoConciliacion = EstadoConciliacionComprobante.SinRespaldo,
                    ObservacionConciliacion = obsConcil,
                    ObservacionesAuditoria = !string.IsNullOrWhiteSpace(docModificado) ? "Doc.Modif.SRI:" + docModificado : null,
                    UsuarioCarga = usuarioId,
                    FechaCarga = DateTime.Now
                };

                resultado.Comprobantes.Add(dto);
                resultado.ComprobantesValidos++;
            }

            resultado.PeriodosIdentificados = FormatearPeriodosIdentificados(resultado.Comprobantes);
            return resultado;
        }

        /// <summary>
        /// Extrae declaraciones de Formulario 104 tanto desde XML oficial del SRI como desde Excel (plantilla Cadena de IVA o exportaciones tabulares).
        /// </summary>
        public List<ArrastrePeriodoDto> ExtraerFormularios104(Stream stream, string fileName, int ordenId, int usuarioId)
        {
            var periodos = new List<ArrastrePeriodoDto>();
            if (stream == null || string.IsNullOrWhiteSpace(fileName)) return periodos;

            string ext = Path.GetExtension(fileName).ToLowerInvariant();
            if (ext == ".xml")
            {
                using (var reader = new StreamReader(stream, Encoding.UTF8))
                {
                    string xml = reader.ReadToEnd();
                    periodos = ExtraerFormularios104DesdeXml(xml, ordenId, usuarioId);
                }
            }
            else if (ext == ".xlsx" || ext == ".xlsm" || ext == ".xls")
            {
                periodos = ExtraerFormularios104DesdeExcel(stream, ordenId, usuarioId, fileName);
            }
            else if (ext == ".pdf")
            {
                var pdfService = new ArrastreIvaPdfExtractorService();
                periodos = pdfService.ExtraerFormularios104DesdePdf(stream, ordenId, usuarioId, fileName);
            }

            return periodos;
        }

        /// <summary>
        /// Extrae declaraciones mensuales de Formulario 104 desde archivo XML nativo del SRI (individual o múltiple).
        /// </summary>
        public List<ArrastrePeriodoDto> ExtraerFormularios104DesdeXml(string xmlContent, int ordenId, int usuarioId)
        {
            var lista = new List<ArrastrePeriodoDto>();
            if (string.IsNullOrWhiteSpace(xmlContent)) return lista;

            try
            {
                XDocument doc = AspxMvc.Clases.XmlLecturaSegura.CargarXDocumentSeguro(xmlContent);
                var root = doc.Root;
                if (root == null) return lista;

                var declElements = root.DescendantsAndSelf()
                    .Where(e => e.Name.LocalName.Equals("declaracion", StringComparison.OrdinalIgnoreCase))
                    .ToList();

                if (declElements.Count == 0)
                {
                    declElements.Add(root);
                }

                foreach (var decl in declElements)
                {
                    var p = ProcesarNodoDeclaracionXml(decl, ordenId, usuarioId);
                    if (p != null && p.Mes > 0 && p.Anio > 0)
                    {
                        lista.Add(p);
                    }
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.TraceError("Error al extraer Formulario 104 desde XML: {0}", ex);
            }

            return lista;
        }

        /// <summary>
        /// Sobrecarga heredada para compatibilidad: extrae la primera declaración disponible del XML.
        /// </summary>
        public ArrastrePeriodoDto ExtraerFormulario104DesdeXml(string xmlContent, int ordenId, int usuarioId)
        {
            var lista = ExtraerFormularios104DesdeXml(xmlContent, ordenId, usuarioId);
            return lista != null && lista.Count > 0 ? lista[0] : null;
        }

        private ArrastrePeriodoDto ProcesarNodoDeclaracionXml(XElement root, int ordenId, int usuarioId)
        {
            if (root == null) return null;

            var periodo = new ArrastrePeriodoDto
            {
                OrdenId = ordenId,
                UsuarioModifica = usuarioId,
                FechaModificacion = DateTime.Now,
                TipoDeclaracion = "ORIGINAL",
                NumeroFormularioSRI = "Declarado"
            };

            var nodoMes = root.Descendants().FirstOrDefault(e => e.Name.LocalName.Equals("mes", StringComparison.OrdinalIgnoreCase) || e.Name.LocalName.Equals("mesFiscal", StringComparison.OrdinalIgnoreCase));
            var nodoAnio = root.Descendants().FirstOrDefault(e => e.Name.LocalName.Equals("anio", StringComparison.OrdinalIgnoreCase) || e.Name.LocalName.Equals("anioFiscal", StringComparison.OrdinalIgnoreCase) || e.Name.LocalName.Equals("ejercicioFiscal", StringComparison.OrdinalIgnoreCase));

            if (nodoMes != null && int.TryParse(nodoMes.Value, out int mes)) periodo.Mes = mes;
            if (nodoAnio != null && int.TryParse(nodoAnio.Value, out int anio)) periodo.Anio = anio;

            var nodoNumForm = root.Descendants().FirstOrDefault(e => e.Name.LocalName.Equals("numeroAdhesivo", StringComparison.OrdinalIgnoreCase) || e.Name.LocalName.Equals("numeroFormulario", StringComparison.OrdinalIgnoreCase) || e.Name.LocalName.Equals("secuencial", StringComparison.OrdinalIgnoreCase));
            if (nodoNumForm != null && !string.IsNullOrWhiteSpace(nodoNumForm.Value)) periodo.NumeroFormularioSRI = nodoNumForm.Value.Trim();

            var nodoTipo = root.Descendants().FirstOrDefault(e => e.Name.LocalName.Equals("tipoDeclaracion", StringComparison.OrdinalIgnoreCase) || e.Name.LocalName.Equals("descripcion", StringComparison.OrdinalIgnoreCase));
            if (nodoTipo != null && !string.IsNullOrWhiteSpace(nodoTipo.Value))
            {
                string t = nodoTipo.Value.ToUpperInvariant();
                periodo.TipoDeclaracion = t.Contains("SUST") ? "SUSTITUTIVA" : "ORIGINAL";
            }

            // Detección exhaustiva de periodicidad semestral por metadatos explícitos en XML
            var nodoPeriodicidad = root.Descendants().FirstOrDefault(e =>
                e.Name.LocalName.Equals("periodicidad", StringComparison.OrdinalIgnoreCase) ||
                e.Name.LocalName.Equals("tipoPeriodo", StringComparison.OrdinalIgnoreCase));

            if (nodoPeriodicidad != null && nodoPeriodicidad.Value.IndexOf("SEMEST", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                periodo.EsPeriodicidadSemestral = true;
                string v = (nodoPeriodicidad.Value ?? "").Trim().ToUpperInvariant();
                if (v == "1" || v == "I" || v.Contains("PRIMER") || v.Contains("1ER"))
                    periodo.Semestre = 1;
                else if (v == "2" || v == "II" || v.Contains("SEGUND") || v.Contains("2DO"))
                    periodo.Semestre = 2;
                periodo.DetallePeriodicidad = string.Format("Periodicidad semestral identificada en etiqueta <{0}>: '{1}'", nodoPeriodicidad.Name.LocalName, nodoPeriodicidad.Value.Trim());
            }

            var nodoSemestre = root.Descendants().FirstOrDefault(e =>
                e.Name.LocalName.Equals("semestre", StringComparison.OrdinalIgnoreCase));
            if (nodoSemestre != null && !string.IsNullOrWhiteSpace(nodoSemestre.Value))
            {
                periodo.EsPeriodicidadSemestral = true;
                string vs = nodoSemestre.Value.Trim().ToUpperInvariant();
                if (vs == "1" || vs == "I" || vs.Contains("PRIMER") || vs.Contains("1ER"))
                    periodo.Semestre = 1;
                else if (vs == "2" || vs == "II" || vs.Contains("SEGUND") || vs.Contains("2DO"))
                    periodo.Semestre = 2;
                periodo.DetallePeriodicidad = string.Format("Periodicidad semestral identificada en etiqueta <{0}>: '{1}'", nodoSemestre.Name.LocalName, nodoSemestre.Value.Trim());
            }

            var nodoPeriodoTexto = root.Descendants().FirstOrDefault(e => e.Name.LocalName.Equals("periodoFiscal", StringComparison.OrdinalIgnoreCase));
            if (nodoPeriodoTexto != null && nodoPeriodoTexto.Value.IndexOf("SEMEST", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                periodo.EsPeriodicidadSemestral = true;
                string pt = nodoPeriodoTexto.Value.Trim().ToUpperInvariant();
                if (periodo.Semestre == 0)
                {
                    if (pt.Contains("PRIMER") || pt.Contains("1ER") || System.Text.RegularExpressions.Regex.IsMatch(pt, @"\b(1|I)\b"))
                        periodo.Semestre = 1;
                    else if (pt.Contains("SEGUND") || pt.Contains("2DO") || System.Text.RegularExpressions.Regex.IsMatch(pt, @"\b(2|II)\b"))
                        periodo.Semestre = 2;
                }
                periodo.DetallePeriodicidad = string.Format("Periodicidad semestral en período fiscal XML: '{0}'", nodoPeriodoTexto.Value.Trim());
            }

            if (periodo.EsPeriodicidadSemestral)
            {
                if (periodo.Semestre == 0 && periodo.Mes >= 1 && periodo.Mes <= 12)
                    periodo.Semestre = periodo.Mes <= 6 ? (byte)1 : (byte)2;
                if (periodo.Semestre == 1)
                {
                    periodo.Mes = 1;
                    periodo.MesInicio = 1;
                    periodo.MesFin = 6;
                }
                else if (periodo.Semestre == 2)
                {
                    periodo.Mes = 7;
                    periodo.MesInicio = 7;
                    periodo.MesFin = 12;
                }
                periodo.NombrePeriodo = (periodo.Anio >= 1990 && (periodo.Semestre == 1 || periodo.Semestre == 2))
                    ? (periodo.Semestre == 1 ? string.Format("Primer semestre {0}", periodo.Anio) : string.Format("Segundo semestre {0}", periodo.Anio))
                    : "PERIODO SEMESTRAL NO IDENTIFICABLE";
            }
            else if (periodo.Anio >= 1990 && periodo.Mes >= 1 && periodo.Mes <= 12)
            {
                periodo.Semestre = 0;
                periodo.MesInicio = (byte)periodo.Mes;
                periodo.MesFin = (byte)periodo.Mes;
                periodo.NombrePeriodo = string.Format("{0} {1}", new CultureInfo("es-EC").DateTimeFormat.GetMonthName(periodo.Mes), periodo.Anio);
            }
            else
            {
                periodo.NombrePeriodo = "PERIODO NO IDENTIFICABLE";
            }

            var casillas = root.Descendants().Where(e =>
                e.Name.LocalName.Equals("casilla", StringComparison.OrdinalIgnoreCase) ||
                e.Name.LocalName.Equals("campo", StringComparison.OrdinalIgnoreCase) ||
                e.Name.LocalName.Equals("detalle", StringComparison.OrdinalIgnoreCase));

            foreach (var c in casillas)
            {
                string codigo = (c.Attribute("id")?.Value ?? c.Attribute("numero")?.Value ?? c.Attribute("codigo")?.Value ?? c.Element("codigo")?.Value ?? c.Element("casilla")?.Value ?? c.Element("campo")?.Value ?? "").Trim();
                string valorStr = (c.Attribute("valor")?.Value ?? c.Element("valor")?.Value ?? c.Value ?? "").Trim();
                decimal val = ParseDecimal(valorStr);
                AsignarCasillaPeriodo(periodo, codigo, val);
            }

            return periodo;
        }

        /// <summary>
        /// Extrae declaraciones mensuales de Formulario 104 desde un libro Excel (formato matricial horizontal o tabular vertical).
        /// </summary>
        public List<ArrastrePeriodoDto> ExtraerFormularios104DesdeExcel(Stream stream, int ordenId, int usuarioId, string fileName)
        {
            var periodos = new List<ArrastrePeriodoDto>();
            if (stream == null || stream.Length == 0) return periodos;

            try
            {
                using (var pkg = new ExcelPackage(stream))
                {
                    if (pkg.Workbook.Worksheets.Count == 0) return periodos;

                    ExcelWorksheet ws = null;
                    foreach (var s in pkg.Workbook.Worksheets)
                    {
                        string nameClean = s.Name.Trim().ToLowerInvariant();
                        if (nameClean.Contains("ingreso") || nameClean.Contains("declaracion") || nameClean.Contains("104"))
                        {
                            ws = s;
                            break;
                        }
                    }
                    if (ws == null) ws = pkg.Workbook.Worksheets[1];
                    if (ws == null || ws.Dimension == null) return periodos;

                    int totalRows = ws.Dimension.Rows;
                    int totalCols = ws.Dimension.Columns;

                    var mesesDict = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase)
                    {
                        { "ENERO", 1 }, { "FEBRERO", 2 }, { "MARZO", 3 }, { "ABRIL", 4 },
                        { "MAYO", 5 }, { "JUNIO", 6 }, { "JULIO", 7 }, { "AGOSTO", 8 },
                        { "SEPTIEMBRE", 9 }, { "OCTUBRE", 10 }, { "NOVIEMBRE", 11 }, { "DICIEMBRE", 12 }
                    };

                    // Patrón A: Matriz Horizontal (plantilla oficial CADENA DE IVA CONTABILIDAD)
                    int filaMeses = 0;
                    var colMeses = new List<Tuple<int, int, string>>();

                    for (int r = 1; r <= Math.Min(totalRows, 15); r++)
                    {
                        var encontrados = new List<Tuple<int, int, string>>();
                        for (int c = 1; c <= totalCols; c++)
                        {
                            string cellVal = (ws.Cells[r, c].Text ?? "").Trim();
                            if (mesesDict.ContainsKey(cellVal))
                            {
                                encontrados.Add(Tuple.Create(c, mesesDict[cellVal], cellVal));
                            }
                        }

                        if (encontrados.Count >= 2)
                        {
                            filaMeses = r;
                            colMeses = encontrados;
                            break;
                        }
                    }

                    if (filaMeses > 0 && colMeses.Count > 0)
                    {
                        foreach (var mInfo in colMeses)
                        {
                            int colBase = mInfo.Item1;
                            int mesNum = mInfo.Item2;

                            int anio = 0;
                            for (int r = Math.Max(1, filaMeses - 3); r <= filaMeses; r++)
                            {
                                for (int cOffset = -2; cOffset <= 2; cOffset++)
                                {
                                    int colCheck = colBase + cOffset;
                                    if (colCheck >= 1 && colCheck <= totalCols)
                                    {
                                        string t = (ws.Cells[r, colCheck].Text ?? "").Trim();
                                        if (int.TryParse(t, out int aParsed) && aParsed >= 2000 && aParsed <= 2050)
                                        {
                                            anio = aParsed;
                                            break;
                                        }
                                    }
                                }
                                if (anio > 0) break;
                            }
                            if (anio == 0) anio = DateTime.Today.Year;

                            var p = new ArrastrePeriodoDto
                            {
                                OrdenId = ordenId,
                                Anio = anio,
                                Mes = mesNum,
                                NombrePeriodo = string.Format("{0} {1}", new CultureInfo("es-EC").DateTimeFormat.GetMonthName(mesNum), anio),
                                TipoDeclaracion = "ORIGINAL",
                                NumeroFormularioSRI = "Declarado",
                                UsuarioModifica = usuarioId,
                                FechaModificacion = DateTime.Now
                            };

                            for (int r = filaMeses + 1; r <= Math.Min(totalRows, filaMeses + 75); r++)
                            {
                                string cCode1 = (ws.Cells[r, colBase].Text ?? "").Trim();
                                string cCode2 = colBase + 2 <= totalCols ? (ws.Cells[r, colBase + 2].Text ?? "").Trim() : "";

                                if (!string.IsNullOrEmpty(cCode1))
                                {
                                    decimal val1 = colBase + 1 <= totalCols ? ObtenerValorCeldaDecimal(ws.Cells[r, colBase + 1]) : 0;
                                    AsignarCasillaPeriodo(p, cCode1, val1);
                                }
                                if (!string.IsNullOrEmpty(cCode2))
                                {
                                    decimal val2 = colBase + 3 <= totalCols ? ObtenerValorCeldaDecimal(ws.Cells[r, colBase + 3]) : 0;
                                    AsignarCasillaPeriodo(p, cCode2, val2);
                                }
                            }

                            if (p.Dec411 == 0 && filaMeses == 7)
                            {
                                p.Dec411 = ObtenerValorCeldaDecimal(ws.Cells[10, colBase + 1]);
                                p.Dec419 = ObtenerValorCeldaDecimal(ws.Cells[16, colBase + 1]);
                                p.Dec482 = ObtenerValorCeldaDecimal(ws.Cells[21, colBase + 3]);
                                p.Dec499 = ObtenerValorCeldaDecimal(ws.Cells[26, colBase + 3]);
                                p.Dec510 = ObtenerValorCeldaDecimal(ws.Cells[29, colBase + 1]);
                                p.Dec519 = ObtenerValorCeldaDecimal(ws.Cells[41, colBase + 1]);
                                p.Dec563 = ObtenerValorCeldaDecimal(ws.Cells[47, colBase + 3]);
                                p.Dec564 = ObtenerValorCeldaDecimal(ws.Cells[48, colBase + 3]);
                                p.Dec601 = ObtenerValorCeldaDecimal(ws.Cells[51, colBase + 3]);
                                p.Dec602 = ObtenerValorCeldaDecimal(ws.Cells[52, colBase + 3]);
                                p.Dec605 = ObtenerValorCeldaDecimal(ws.Cells[54, colBase + 3]);
                                p.Dec606 = ObtenerValorCeldaDecimal(ws.Cells[55, colBase + 3]);
                                p.Dec609 = ObtenerValorCeldaDecimal(ws.Cells[56, colBase + 3]);
                                p.Dec613 = ObtenerValorCeldaDecimal(ws.Cells[57, colBase + 3]);
                                p.Dec615 = ObtenerValorCeldaDecimal(ws.Cells[59, colBase + 3]);
                                p.Dec617 = ObtenerValorCeldaDecimal(ws.Cells[60, colBase + 3]);
                                p.Dec620 = ObtenerValorCeldaDecimal(ws.Cells[62, colBase + 3]);
                            }

                            periodos.Add(p);
                        }
                    }
                    else
                    {
                        // Patrón B: Formato Tabular / Filas como Períodos
                        int colPeriodo = 0, colAnio = 0, colMes = 0;
                        var colCasillas = new Dictionary<int, string>();

                        for (int c = 1; c <= totalCols; c++)
                        {
                            string h = (ws.Cells[1, c].Text ?? ws.Cells[2, c].Text ?? "").Trim();
                            if (h.IndexOf("periodo", StringComparison.OrdinalIgnoreCase) >= 0) colPeriodo = c;
                            else if (h.IndexOf("año", StringComparison.OrdinalIgnoreCase) >= 0 || h.IndexOf("anio", StringComparison.OrdinalIgnoreCase) >= 0) colAnio = c;
                            else if (h.IndexOf("mes", StringComparison.OrdinalIgnoreCase) >= 0) colMes = c;
                            else
                            {
                                var mMatch = System.Text.RegularExpressions.Regex.Match(h, @"\b(411|419|482|499|510|519|563|564|601|602|605|606|609|613|615|617|620)\b");
                                if (mMatch.Success)
                                {
                                    colCasillas[c] = mMatch.Value;
                                }
                            }
                        }

                        if (colCasillas.Count >= 3)
                        {
                            int startRow = ws.Cells[1, 1].Text.IndexOf("periodo", StringComparison.OrdinalIgnoreCase) >= 0 ? 2 : 3;
                            for (int r = startRow; r <= totalRows; r++)
                            {
                                int anio = 0, mes = 0;
                                if (colAnio > 0) int.TryParse(ws.Cells[r, colAnio].Text, out anio);
                                if (colMes > 0)
                                {
                                    string mStr = (ws.Cells[r, colMes].Text ?? "").Trim();
                                    if (mesesDict.ContainsKey(mStr)) mes = mesesDict[mStr];
                                    else int.TryParse(mStr, out mes);
                                }
                                if (colPeriodo > 0 && (anio == 0 || mes == 0))
                                {
                                    string pStr = (ws.Cells[r, colPeriodo].Text ?? "").Trim();
                                    foreach (var kvp in mesesDict)
                                    {
                                        if (pStr.IndexOf(kvp.Key, StringComparison.OrdinalIgnoreCase) >= 0)
                                        {
                                            mes = kvp.Value;
                                            break;
                                        }
                                    }
                                    var yMatch = System.Text.RegularExpressions.Regex.Match(pStr, @"\b(20\d{2})\b");
                                    if (yMatch.Success) int.TryParse(yMatch.Value, out anio);
                                }

                                if (mes > 0)
                                {
                                    if (anio == 0) anio = DateTime.Today.Year;
                                    var p = new ArrastrePeriodoDto
                                    {
                                        OrdenId = ordenId,
                                        Anio = anio,
                                        Mes = mes,
                                        NombrePeriodo = string.Format("{0} {1}", new CultureInfo("es-EC").DateTimeFormat.GetMonthName(mes), anio),
                                        TipoDeclaracion = "ORIGINAL",
                                        NumeroFormularioSRI = "Declarado",
                                        UsuarioModifica = usuarioId,
                                        FechaModificacion = DateTime.Now
                                    };

                                    foreach (var cKvp in colCasillas)
                                    {
                                        decimal val = ObtenerValorCeldaDecimal(ws.Cells[r, cKvp.Key]);
                                        AsignarCasillaPeriodo(p, cKvp.Value, val);
                                    }

                                    periodos.Add(p);
                                }
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.TraceError("Error al extraer declaraciones de Formulario 104 desde Excel: {0}", ex);
            }

            return periodos;
        }

        private static void AsignarCasillaPeriodo(ArrastrePeriodoDto p, string codigo, decimal val)
        {
            if (p == null || string.IsNullOrEmpty(codigo)) return;
            switch (codigo.Trim())
            {
                case "411": p.Dec411 = val; break;
                case "419": p.Dec419 = val; break;
                case "482": p.Dec482 = val; break;
                case "499": p.Dec499 = val; break;
                case "510": p.Dec510 = val; break;
                case "519": p.Dec519 = val; break;
                case "563": p.Dec563 = val; break;
                case "564": p.Dec564 = val; break;
                case "601": p.Dec601 = val; break;
                case "602": p.Dec602 = val; break;
                case "605": p.Dec605 = val; break;
                case "606": p.Dec606 = val; break;
                case "609": p.Dec609 = val; break;
                case "613": p.Dec613 = val; break;
                case "615": p.Dec615 = val; break;
                case "617": p.Dec617 = val; break;
                case "620": p.Dec620 = val; break;
            }
        }

        /// <summary>
        /// Detecta el rubro contable correspondiente entre los 5 rubros del Análisis de Arrastre IVA:
        /// 1. RETENCIONES_IVA (Activo - Requisito Formal SRI)
        /// 2. IVA_VENTAS (Débito Fiscal - Conciliación Interna)
        /// 3. IVA_COMPRAS (Crédito Adquisiciones - Conciliación Interna)
        /// 4. CREDITO_ADQUISICIONES (Saldo Adquisiciones Casilla 615 - Conciliación Interna)
        /// 5. CREDITO_RETENCIONES (Saldo Retenciones Casilla 617 - Requisito Formal SRI)
        /// Aplica una jerarquía estricta de 4 capas: Código > Nombre de Cuenta > Archivo > Glosa.
        /// Garantiza que menciones de comprobantes de retención en glosas de compras no desvíen la cuenta de Compras.
        /// No realiza defaulting ciego: si no coincide retorna null.
        /// </summary>
        public static string DetectarRubroContableDetallado(
            string codCuenta, string nomCuenta, string nombreArchivo, string muestraDetalle,
            out string nivelCerteza, out string justificacion)
        {
            string normalizar(string s)
            {
                if (string.IsNullOrEmpty(s)) return "";
                string texto = s.ToUpperInvariant().Trim();
                texto = texto.Replace('Á', 'A').Replace('É', 'E').Replace('Í', 'I').Replace('Ó', 'O').Replace('Ú', 'U');
                return texto;
            }

            string cod = normalizar(codCuenta);
            string nom = normalizar(nomCuenta);
            string arch = normalizar(nombreArchivo);
            string det = normalizar(muestraDetalle);

            // =========================================================================
            // CAPA 0: CÓDIGOS REALES IDENTIFICADOS DEL PLAN CONTABLE (Prioridad absoluta)
            // =========================================================================
            if (!string.IsNullOrEmpty(cod) && cod != "S/C")
            {
                if (cod == "1.1.2.4.004")
                {
                    nivelCerteza = "INEQUIVOCA";
                    justificacion = "Cuenta 1.1.2.4.004 (Retenciones IVA realizadas a la empresa): sustento contable de retenciones de IVA recibidas (Fila 15).";
                    return TipoMayorContable.RetencionesIva;
                }
                if (cod == "1.1.2.4.001" || cod == "1.1.2.4.002")
                {
                    nivelCerteza = "INEQUIVOCA";
                    justificacion = string.Format("Cuenta {0} ({1}): IVA en compras; clasificada por separado y excluida de retenciones recibidas.", codCuenta, nomCuenta);
                    return TipoMayorContable.IvaCompras;
                }
                if (cod == "2.1.4.3.001")
                {
                    nivelCerteza = "INEQUIVOCA";
                    justificacion = "Cuenta 2.1.4.3.001 (IVA en ventas por pagar): cuenta separada de débito fiscal, no alimenta retenciones recibidas.";
                    return TipoMayorContable.IvaVentas;
                }
                if (cod == "2.1.4.2.003" || cod.StartsWith("2.1.4.2."))
                {
                    nivelCerteza = "INEQUIVOCA";
                    justificacion = string.Format("Cuenta {0} (Retención del IVA practicada por la empresa - Pasivo): excluida de retenciones IVA recibidas.", codCuenta);
                    return "IGNORAR";
                }
                if (cod == "5.1.1.1.022" || cod == "5.1.2.1.014" || cod == "5.1.1.1.029" ||
                    (cod.StartsWith("5.") && (nom.Contains("IVA") || nom.Contains("CREDITO"))))
                {
                    nivelCerteza = "INEQUIVOCA";
                    justificacion = string.Format("Cuenta de gasto {0} ({1}): no corresponde a retenciones ni crédito tributario recuperable.", codCuenta, nomCuenta);
                    return "IGNORAR";
                }
            }

            // =========================================================================
            // CAPA 1: NOMBRE DE CUENTA CONTABLE (sin homologar por palabras ambiguas)
            // =========================================================================
            bool esCuentaGastoONoRecuperable =
                cod.StartsWith("5.") || cod.StartsWith("2.1.4.2") ||
                nom.Contains("NO CONSIDERADO") || nom.Contains("NO COMPENSADO") ||
                nom.Contains("RETENCION DEL IVA 100");

            if (!string.IsNullOrEmpty(nom) && esCuentaGastoONoRecuperable)
            {
                nivelCerteza = "INEQUIVOCA";
                justificacion = "Cuenta identificada como gasto de IVA no recuperable o retención practicada (pasivo). Excluida de retenciones de IVA.";
                return "IGNORAR";
            }

            if (!string.IsNullOrEmpty(nom))
            {
                // Crédito Tributario por Retenciones (Saldo Acumulado - Fila 16)
                if (nom.Contains("CREDITO") && (nom.Contains("RETENC") || nom.Contains("RF IVA") || nom.Contains("ACUMULADO")) && !nom.Contains("NO "))
                {
                    nivelCerteza = "INEQUIVOCA";
                    justificacion = "Nombre de cuenta indica Crédito Tributario por Retenciones (Saldo Fila 16).";
                    return TipoMayorContable.CreditoRetenciones;
                }

                // Retenciones de IVA recibidas (del período - Fila 15)
                if (nom.Contains("RETENCIONES IVA REALIZADAS A LA EMPRESA") || nom.Contains("RETENCIONES EN LA FUENTE") ||
                    nom.Contains("RETENCION IVA EFECTUADA") || nom.Contains("RETENCIONES IVA RECIBIDAS") ||
                    nom.Contains("RETENCIONES IVA A FAVOR") || nom.Contains("RETENCIONES IVA DEL PERIODO") ||
                    nom.Contains("RETENCION EN LA FUENTE") || nom.Contains("RETENCIONES EN LA FUENTE IVA"))
                {
                    nivelCerteza = "INEQUIVOCA";
                    justificacion = "Nombre de cuenta indica Retenciones de IVA recibidas en el período (Fila 15).";
                    return TipoMayorContable.RetencionesIva;
                }

                // Crédito Tributario por Adquisiciones (Saldo Acumulado - Fila 16)
                if (nom.Contains("CREDITO") && (nom.Contains("ADQUISIC") || (nom.Contains("COMPRA") && nom.Contains("SALDO"))) && !nom.Contains("NO "))
                {
                    nivelCerteza = "INEQUIVOCA";
                    justificacion = "Nombre de cuenta indica Crédito Tributario por Adquisiciones (Saldo Fila 16).";
                    return TipoMayorContable.CreditoAdquisiciones;
                }

                // IVA Compras mensual (Fila 11)
                if (nom.Contains("IVA EN COMPRA") || nom.Contains("IVA COMPRA") || nom.Contains("IVA PAGADO") || (nom.Contains("IVA") && nom.Contains("CREDITO FISCAL") && !nom.Contains("RETENC")))
                {
                    nivelCerteza = "INEQUIVOCA";
                    justificacion = "Nombre de cuenta indica IVA Compras del período (Fila 11), excluido de retenciones recibidas.";
                    return TipoMayorContable.IvaCompras;
                }

                // IVA Ventas mensual (Fila 10)
                if (nom.Contains("IVA EN VENTA") || nom.Contains("IVA VENTA") || nom.Contains("IVA COBRADO") || nom.Contains("DEBITO FISCAL") || nom.Contains("IVA GENERADO"))
                {
                    nivelCerteza = "INEQUIVOCA";
                    justificacion = "Nombre de cuenta indica IVA Ventas del período (Fila 10), cuenta separada de retenciones.";
                    return TipoMayorContable.IvaVentas;
                }
            }

            // =========================================================================
            // CAPA 2: CÓDIGO CONTABLE (Certeza técnica por Plan de Cuentas)
            // =========================================================================
            if (!string.IsNullOrEmpty(cod))
            {
                if (cod.StartsWith("1.1.03.04") || cod.StartsWith("1.01.03.04") || cod.StartsWith("1.1.3.4") || cod.StartsWith("1.1.04.05") || cod.StartsWith("1.01.04.05"))
                {
                    nivelCerteza = "INEQUIVOCA";
                    justificacion = "Código de cuenta corresponde a Crédito Tributario por Retenciones (Fila 16 Saldo).";
                    return TipoMayorContable.CreditoRetenciones;
                }
                if (cod.StartsWith("1.1.03.03") || cod.StartsWith("1.01.03.03") || cod.StartsWith("1.1.3.3") || cod.StartsWith("1.1.04.04") || cod.StartsWith("1.01.04.04"))
                {
                    nivelCerteza = "INEQUIVOCA";
                    justificacion = "Código de cuenta corresponde a Crédito Tributario por Adquisiciones (Fila 16 Saldo).";
                    return TipoMayorContable.CreditoAdquisiciones;
                }
                if (cod.StartsWith("2.1.01.05") || cod.StartsWith("2.01.01.05") || cod.StartsWith("1.1.02.05") || cod.StartsWith("1.01.02.05") || cod.StartsWith("1.1.04.02") || cod.StartsWith("1.01.04.02"))
                {
                    nivelCerteza = "INEQUIVOCA";
                    justificacion = "Código de cuenta corresponde a Retenciones en la Fuente de IVA del período (Fila 15).";
                    return TipoMayorContable.RetencionesIva;
                }
                if (cod.StartsWith("1.1.03.02") || cod.StartsWith("1.01.03.02") || cod.StartsWith("1.1.04.01") || cod.StartsWith("1.01.04.01") || cod.StartsWith("1.1.04") || cod.StartsWith("1.01.04") || cod.StartsWith("1.1.4"))
                {
                    nivelCerteza = "INEQUIVOCA";
                    justificacion = "Código de cuenta corresponde a IVA Compras del período (Fila 11).";
                    return TipoMayorContable.IvaCompras;
                }
                if (cod.StartsWith("2.1.01.01") || cod.StartsWith("2.01.01.01") || cod.StartsWith("2.1.07") || cod.StartsWith("2.01.07") || cod.StartsWith("2.1.7"))
                {
                    nivelCerteza = "INEQUIVOCA";
                    justificacion = "Código de cuenta corresponde a IVA Ventas del período (Fila 10).";
                    return TipoMayorContable.IvaVentas;
                }
            }

            // Si el código luce como código de retención SRI (ej. 312, 343, 3440, 303A) y no tiene nombre contable de cuenta,
            // no debe homologarse ciegamente por nombre de archivo.
            bool esCodigoCortoAuxiliar = !string.IsNullOrEmpty(cod) &&
                (Regex.IsMatch(cod, @"^\d{1,4}[A-Z]?$") && !cod.Contains("."));

            // =========================================================================
            // CAPA 3: NOMBRE DEL ARCHIVO (Solo si no existe código contable real ni es código corto auxiliar)
            // =========================================================================
            bool tieneCodigoContable = !string.IsNullOrEmpty(cod) && cod != "S/C";
            if (!string.IsNullOrEmpty(arch) && !esCodigoCortoAuxiliar && !tieneCodigoContable)
            {
                if (arch.Contains("CREDITO") && (arch.Contains("RETENC") || arch.Contains("RF")))
                {
                    nivelCerteza = "AMBIGUA";
                    justificacion = "Detectado únicamente por el nombre del archivo. Requiere confirmación.";
                    return TipoMayorContable.CreditoRetenciones;
                }
                if (arch.Contains("CREDITO") && arch.Contains("ADQ"))
                {
                    nivelCerteza = "AMBIGUA";
                    justificacion = "Detectado únicamente por el nombre del archivo. Requiere confirmación.";
                    return TipoMayorContable.CreditoAdquisiciones;
                }
                if (arch.Contains("RETENC") || arch.Contains("RF_IVA") || arch.Contains("RF IVA"))
                {
                    nivelCerteza = "AMBIGUA";
                    justificacion = "Detectado únicamente por el nombre del archivo. Requiere confirmación.";
                    return TipoMayorContable.RetencionesIva;
                }
                if (arch.Contains("VENTA") || arch.Contains("DEBITO"))
                {
                    nivelCerteza = "AMBIGUA";
                    justificacion = "Detectado únicamente por el nombre del archivo. Requiere confirmación.";
                    return TipoMayorContable.IvaVentas;
                }
                if (arch.Contains("COMPRA"))
                {
                    nivelCerteza = "AMBIGUA";
                    justificacion = "Detectado únicamente por el nombre del archivo. Requiere confirmación.";
                    return TipoMayorContable.IvaCompras;
                }
            }

            // =========================================================================
            // CAPA 4: ANÁLISIS DE GLOSA O DETALLE
            // =========================================================================
            if (!string.IsNullOrEmpty(det) && !esCodigoCortoAuxiliar)
            {
                if ((det.Contains("FACTURA CLIENTE") || det.Contains("VENTA") || det.Contains("DEBITO FISCAL")) && !det.Contains("COMPRA"))
                {
                    nivelCerteza = "AMBIGUA";
                    justificacion = "Glosas sugieren operaciones de venta. Requiere confirmación.";
                    return TipoMayorContable.IvaVentas;
                }

                if (det.Contains("RETENCION IVA RECIBIDA") || det.Contains("COMPROBANTE RETENCION RECIBIDO"))
                {
                    nivelCerteza = "AMBIGUA";
                    justificacion = "Glosas sugieren retenciones recibidas. Requiere confirmación.";
                    return TipoMayorContable.RetencionesIva;
                }
            }

            nivelCerteza = "NO_IDENTIFICADA";
            justificacion = esCodigoCortoAuxiliar
                ? "Código auxiliar o de retención sin cuenta contable clara. Seleccione el rubro manualmente o ignore si no corresponde a IVA."
                : "No se encontraron patrones concluyentes. El asesor debe seleccionar el rubro manualmente.";
            return null;
        }

        public static string DetectarRubroContable(string codCuenta, string nomCuenta, string nombreArchivo, string muestraDetalle)
        {
            string certeza;
            string just;
            return DetectarRubroContableDetallado(codCuenta, nomCuenta, nombreArchivo, muestraDetalle, out certeza, out just);
        }

        public static string ObtenerNombreRubro(string tipoMayor)
        {
            if (string.IsNullOrEmpty(tipoMayor)) return "No especificado";
            switch (tipoMayor.Trim().ToUpperInvariant())
            {
                case TipoMayorContable.RetencionesIva:
                    return "1. Retenciones en la Fuente de IVA (Activo - Fila 15)";
                case TipoMayorContable.IvaVentas:
                    return "2. IVA Ventas (Débito Fiscal - Fila 10)";
                case TipoMayorContable.IvaCompras:
                    return "3. IVA Compras (Crédito Adquisiciones - Fila 11)";
                case TipoMayorContable.CreditoAdquisiciones:
                    return "4. Crédito Tributario Adquisiciones (Saldo Fila 16)";
                case TipoMayorContable.CreditoRetenciones:
                    return "5. Crédito Tributario Retenciones (Saldo Fila 16)";
                default:
                    return tipoMayor;
            }
        }

        /// <summary>
        /// Parsea fechas de manera flexible soportando objetos DateTime nativos, números de serie OADate de Excel
        /// y cadenas en formatos ecuatorianos, ISO e internacionales.
        /// </summary>
        public static bool TryParseFechaContable(object rawValue, string textValue, out DateTime fecha)
        {
            fecha = DateTime.MinValue;
            if (rawValue is DateTime dt)
            {
                fecha = dt;
                return true;
            }

            if (rawValue is double dbl && dbl > 30000 && dbl < 75000)
            {
                try { fecha = DateTime.FromOADate(dbl); return true; } catch { }
            }
            if (rawValue is int intVal && intVal > 30000 && intVal < 75000)
            {
                try { fecha = DateTime.FromOADate(intVal); return true; } catch { }
            }

            string s = (textValue ?? "").Trim();
            if (string.IsNullOrEmpty(s)) return false;

            double sNum;
            if (double.TryParse(s, NumberStyles.Any, CultureInfo.InvariantCulture, out sNum) && sNum > 30000 && sNum < 75000)
            {
                try { fecha = DateTime.FromOADate(sNum); return true; } catch { }
            }

            string[] formatos = {
                "dd/MM/yyyy", "d/M/yyyy", "dd-MM-yyyy", "d-M-yyyy",
                "yyyy-MM-dd", "yyyy/MM/dd", "yyyy.MM.dd", "dd.MM.yyyy",
                "dd/MM/yy", "d/M/yy", "yyyyMMdd", "MM/dd/yyyy", "M/d/yyyy"
            };

            if (DateTime.TryParseExact(s, formatos, CultureInfo.InvariantCulture, DateTimeStyles.None, out fecha))
                return true;

            if (DateTime.TryParse(s, new CultureInfo("es-EC"), DateTimeStyles.None, out fecha))
                return true;

            if (DateTime.TryParse(s, CultureInfo.InvariantCulture, DateTimeStyles.None, out fecha))
                return true;

            return false;
        }

        /// <summary>
        /// Genera la vista previa y homologación completa de un archivo de mayor contable (XLSX, CSV, PDF).
        /// Identifica cuentas múltiples, columnas de movimiento, períodos y calcula totales con nivel de certeza.
        /// </summary>
        /// <summary>
        /// Genera una vista previa estructurada y homologación de cuentas del mayor contable cargado.
        /// Soporte multiformato universal: XLSX, XLSM (seguro sin macros), XLS binario (BIFF8), XLS tabla HTML, 
        /// XLS XML Spreadsheet 2003, CSV/TXT/TSV, y PDF Digital con detección de documentos escaneados.
        /// </summary>
        public ArrastreMayorPreviewResultadoDto GenerarVistaPreviaMayor(
            Stream stream, 
            string nombreArchivo, 
            int ordenId, 
            int usuarioId, 
            string tipoMayorManual, 
            string codManual, 
            string nomManual,
            Func<int, int, bool> esPeriodoEnRango,
            int? overrideColFecha = null,
            int? overrideColDetalle = null,
            int? overrideColDebe = null,
            int? overrideColHaber = null,
            int? overrideColSaldo = null,
            int? overrideColCodigo = null,
            int? overrideColNombre = null)
        {
            var resultado = new ArrastreMayorPreviewResultadoDto
            {
                NombreArchivo = nombreArchivo ?? "Mayor_Contable"
            };

            if (stream == null || stream.Length == 0)
            {
                resultado.EsExitoso = false;
                resultado.MensajeValidacion = "El archivo recibido está vacío o no contiene datos legibles.";
                return resultado;
            }

            byte[] buffer;
            using (var ms = new MemoryStream())
            {
                stream.CopyTo(ms);
                buffer = ms.ToArray();
            }

            string ext = Path.GetExtension(nombreArchivo ?? "").ToLowerInvariant();

            // 1. Archivos PDF
            if (ext == ".pdf")
            {
                ProcesarMayorPdf(buffer, nombreArchivo, ordenId, usuarioId, tipoMayorManual, codManual, nomManual, esPeriodoEnRango, resultado,
                    overrideColFecha, overrideColDetalle, overrideColDebe, overrideColHaber, overrideColSaldo, overrideColCodigo, overrideColNombre);
                return resultado;
            }

            // 2. Archivos CSV / Texto delimitado (.csv, .txt, .tsv)
            if (ext == ".csv" || ext == ".txt" || ext == ".tsv")
            {
                resultado.FormatoDetectado = "CSV";
                resultado.TipoDocumentoDetalle = "Archivo de texto delimitado (" + ext.ToUpperInvariant() + ")";
                resultado.NivelConfianzaExtraccion = 100m;
                ProcesarMayorCsv(buffer, nombreArchivo, ordenId, usuarioId, tipoMayorManual, codManual, nomManual, esPeriodoEnRango, resultado,
                    overrideColFecha, overrideColDetalle, overrideColDebe, overrideColHaber, overrideColSaldo, overrideColCodigo, overrideColNombre);
                return resultado;
            }

            // 3. Archivos Excel con macros (.xlsm)
            if (ext == ".xlsm")
            {
                resultado.FormatoDetectado = "XLSM";
                resultado.TipoDocumentoDetalle = "Excel con macros (.xlsm) - Lectura segura de celdas sin ejecución de código";
                resultado.NivelConfianzaExtraccion = 100m;
                using (var msExcel = new MemoryStream(buffer))
                {
                    ProcesarMayorExcel(msExcel, nombreArchivo, ordenId, usuarioId, tipoMayorManual, codManual, nomManual, esPeriodoEnRango, resultado,
                        overrideColFecha, overrideColDetalle, overrideColDebe, overrideColHaber, overrideColSaldo, overrideColCodigo, overrideColNombre);
                }
                return resultado;
            }

            // 4. Verificación de firma binaria y formatos especiales en .xls o sin extensión
            // A. Archivo binario antiguo XLS (Excel 97-2003 BIFF8 nativo)
            if (buffer.Length >= 8 && buffer[0] == 0xD0 && buffer[1] == 0xCF && buffer[2] == 0x11 && buffer[3] == 0xE0)
            {
                resultado.FormatoDetectado = "XLS_LEGACY";
                resultado.TipoDocumentoDetalle = "Excel 97-2003 Binario (.xls BIFF8 nativo)";
                resultado.NivelConfianzaExtraccion = 100m;
                ProcesarMayorBiff8(buffer, nombreArchivo, ordenId, usuarioId, tipoMayorManual, codManual, nomManual, esPeriodoEnRango, resultado,
                    overrideColFecha, overrideColDetalle, overrideColDebe, overrideColHaber, overrideColSaldo, overrideColCodigo, overrideColNombre);
                return resultado;
            }

            // B. OpenXML empaquetado (PK\x03\x04) con extensión .xls
            if (buffer.Length >= 4 && buffer[0] == 0x50 && buffer[1] == 0x4B && buffer[2] == 0x03 && buffer[3] == 0x04)
            {
                resultado.FormatoDetectado = "XLSX";
                resultado.TipoDocumentoDetalle = "Libro OpenXML estándar (.xlsx)";
                resultado.NivelConfianzaExtraccion = 100m;
                using (var msExcel = new MemoryStream(buffer))
                {
                    ProcesarMayorExcel(msExcel, nombreArchivo, ordenId, usuarioId, tipoMayorManual, codManual, nomManual, esPeriodoEnRango, resultado,
                        overrideColFecha, overrideColDetalle, overrideColDebe, overrideColHaber, overrideColSaldo, overrideColCodigo, overrideColNombre);
                }
                return resultado;
            }

            // C. Inspección de contenido de texto preliminar (XML Spreadsheet o HTML Table)
            string textoInicio = "";
            try
            {
                int lenMuestra = Math.Min(buffer.Length, 2048);
                textoInicio = Encoding.UTF8.GetString(buffer, 0, lenMuestra);
            }
            catch { }

            // 1) XML Spreadsheet 2003 (debe evaluarse ANTES de <table porque contiene etiquetas <Table>)
            if (textoInicio.IndexOf("urn:schemas-microsoft-com:office:spreadsheet", StringComparison.OrdinalIgnoreCase) >= 0 ||
                (textoInicio.IndexOf("<?xml", StringComparison.OrdinalIgnoreCase) >= 0 && textoInicio.IndexOf("<Workbook", StringComparison.OrdinalIgnoreCase) >= 0))
            {
                resultado.FormatoDetectado = "XLS_XML2003";
                resultado.TipoDocumentoDetalle = "XML Spreadsheet 2003 (.xls)";
                resultado.NivelConfianzaExtraccion = 100m;
                ProcesarMayorXmlSpreadsheet(buffer, nombreArchivo, ordenId, usuarioId, tipoMayorManual, codManual, nomManual, esPeriodoEnRango, resultado,
                    overrideColFecha, overrideColDetalle, overrideColDebe, overrideColHaber, overrideColSaldo, overrideColCodigo, overrideColNombre);
                return resultado;
            }

            // 2) Tabla HTML
            if (textoInicio.IndexOf("<table", StringComparison.OrdinalIgnoreCase) >= 0 ||
                textoInicio.IndexOf("<html", StringComparison.OrdinalIgnoreCase) >= 0 ||
                textoInicio.IndexOf("<!DOCTYPE html", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                resultado.FormatoDetectado = "XLS_HTML";
                resultado.TipoDocumentoDetalle = "Tabla HTML exportada con extensión .xls";
                resultado.NivelConfianzaExtraccion = 98m;
                ProcesarMayorHtmlTable(buffer, nombreArchivo, ordenId, usuarioId, tipoMayorManual, codManual, nomManual, esPeriodoEnRango, resultado,
                    overrideColFecha, overrideColDetalle, overrideColDebe, overrideColHaber, overrideColSaldo, overrideColCodigo, overrideColNombre);
                return resultado;
            }

            // 5. Intento estándar con ExcelPackage (.xlsx)
            resultado.FormatoDetectado = "XLSX";
            resultado.TipoDocumentoDetalle = "Libro de cálculo Excel (.xlsx)";
            resultado.NivelConfianzaExtraccion = 100m;
            try
            {
                using (var msExcel = new MemoryStream(buffer))
                {
                    ProcesarMayorExcel(msExcel, nombreArchivo, ordenId, usuarioId, tipoMayorManual, codManual, nomManual, esPeriodoEnRango, resultado,
                        overrideColFecha, overrideColDetalle, overrideColDebe, overrideColHaber, overrideColSaldo, overrideColCodigo, overrideColNombre);
                }
            }
            catch (Exception ex)
            {
                // Fallback a texto delimitado
                try
                {
                    resultado.FormatoDetectado = "CSV";
                    resultado.TipoDocumentoDetalle = "Texto delimitado (Fallback)";
                    ProcesarMayorCsv(buffer, nombreArchivo, ordenId, usuarioId, tipoMayorManual, codManual, nomManual, esPeriodoEnRango, resultado,
                        overrideColFecha, overrideColDetalle, overrideColDebe, overrideColHaber, overrideColSaldo, overrideColCodigo, overrideColNombre);
                }
                catch
                {
                    resultado.EsExitoso = false;
                    resultado.MensajeValidacion = "Error al leer el archivo contable: " + ex.Message;
                }
            }

            return resultado;
        }

        private void ProcesarMayorExcel(
            Stream stream, string nombreArchivo, int ordenId, int usuarioId, 
            string tipoMayorManual, string codManual, string nomManual, 
            Func<int, int, bool> esPeriodoEnRango, ArrastreMayorPreviewResultadoDto resultado,
            int? overrideColFecha, int? overrideColDetalle, int? overrideColDebe, int? overrideColHaber,
            int? overrideColSaldo, int? overrideColCodigo, int? overrideColNombre)
        {
            using (var pkg = new ExcelPackage(stream))
            {
                if (pkg.Workbook.Worksheets.Count == 0)
                {
                    resultado.EsExitoso = false;
                    resultado.MensajeValidacion = "El libro de Excel no contiene hojas de cálculo.";
                    return;
                }

                int cuentaIndex = 0;
                foreach (var ws in pkg.Workbook.Worksheets)
                {
                    if (ws == null || ws.Dimension == null) continue;

                    int startRow = ws.Dimension.Start.Row;
                    int endRow = ws.Dimension.End.Row;
                    int startCol = ws.Dimension.Start.Column;
                    int endCol = ws.Dimension.End.Column;
                    int totalRows = endRow - startRow + 1;
                    int totalCols = endCol - startCol + 1;
                    if (totalRows < 2 || totalCols < 2) continue;

                    resultado.HojasDetectadas.Add(ws.Name);

                    var matriz = new List<string[]>();
                    for (int r = startRow; r <= endRow; r++)
                    {
                        var fila = new string[totalCols];
                        for (int c = startCol; c <= endCol; c++)
                        {
                            fila[c - startCol] = ObtenerTextoOValorCelda(ws.Cells[r, c]);
                        }
                        matriz.Add(fila);
                    }

                    ProcesarMayorDesdeMatriz(matriz, ws.Name, nombreArchivo, ordenId, usuarioId, tipoMayorManual,
                        codManual, nomManual, esPeriodoEnRango, resultado, ref cuentaIndex,
                        overrideColFecha, overrideColDetalle, overrideColDebe, overrideColHaber, overrideColSaldo,
                        overrideColCodigo, overrideColNombre);
                }

                resultado.EsExitoso = (resultado.CuentasDetectadas.Count > 0);
                if (!resultado.EsExitoso && string.IsNullOrEmpty(resultado.MensajeValidacion))
                {
                    resultado.MensajeValidacion = "ERROR DE LECTURA: No se pudieron identificar movimientos contables con columnas monetarias válidas (Debe/Haber/Saldo o Valor Retenido) en el archivo Excel.";
                }
            }
        }

        private static string ObtenerTextoOValorCelda(ExcelRange cell)
        {
            if (cell == null) return "";
            object val = cell.Value;
            if (val == null) return cell.Text ?? "";

            if (val is DateTime dt)
            {
                return dt.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            }

            if (val is double || val is decimal || val is int || val is long || val is float)
            {
                decimal dec = Convert.ToDecimal(val, CultureInfo.InvariantCulture);
                string fmt = (cell.Style != null && cell.Style.Numberformat != null) ? (cell.Style.Numberformat.Format ?? "") : "";
                string fmtLower = fmt.ToLowerInvariant();
                if ((fmtLower.Contains("yy") || fmtLower.Contains("dd") || fmtLower.Contains("mm/")) &&
                    !fmtLower.Contains("#") && !fmtLower.Contains("0.00") &&
                    dec > 30000m && dec < 75000m)
                {
                    try
                    {
                        return DateTime.FromOADate((double)dec).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
                    }
                    catch { }
                }
                return dec.ToString(CultureInfo.InvariantCulture);
            }

            string text = cell.Text;
            if (!string.IsNullOrWhiteSpace(text)) return text;
            return val.ToString() ?? "";
        }

        private static bool TryParsePeriodoDesdeTextoHoja(string texto, out DateTime fechaPeriodo)
        {
            fechaPeriodo = DateTime.MinValue;
            if (string.IsNullOrWhiteSpace(texto)) return false;

            string norm = texto.Trim().ToUpperInvariant()
                .Replace("Á", "A").Replace("É", "E").Replace("Í", "I").Replace("Ó", "O").Replace("Ú", "U");

            var meses = new Dictionary<string, int>
            {
                { "ENERO", 1 }, { "ENE", 1 },
                { "FEBRERO", 2 }, { "FEB", 2 },
                { "MARZO", 3 }, { "MAR", 3 },
                { "ABRIL", 4 }, { "ABR", 4 },
                { "MAYO", 5 }, { "MAY", 5 },
                { "JUNIO", 6 }, { "JUN", 6 },
                { "JULIO", 7 }, { "JUL", 7 },
                { "AGOSTO", 8 }, { "AGO", 8 },
                { "SEPTIEMBRE", 9 }, { "SETIEMBRE", 9 }, { "SEP", 9 }, { "SET", 9 },
                { "OCTUBRE", 10 }, { "OCT", 10 },
                { "NOVIEMBRE", 11 }, { "NOV", 11 },
                { "DICIEMBRE", 12 }, { "DIC", 12 }
            };

            var mAnio = Regex.Match(norm, @"\b(20\d{2}|19\d{2})\b");
            if (mAnio.Success)
            {
                int anio = int.Parse(mAnio.Groups[1].Value, CultureInfo.InvariantCulture);
                foreach (var kvp in meses)
                {
                    if (Regex.IsMatch(norm, @"\b" + kvp.Key + @"\b"))
                    {
                        fechaPeriodo = new DateTime(anio, kvp.Value, 1);
                        return true;
                    }
                }
                var mMesNum = Regex.Match(norm, @"\b(0?[1-9]|1[0-2])\b");
                if (mMesNum.Success)
                {
                    int mes = int.Parse(mMesNum.Groups[1].Value, CultureInfo.InvariantCulture);
                    fechaPeriodo = new DateTime(anio, mes, 1);
                    return true;
                }
            }
            return false;
        }

        private void ProcesarMayorCsv(
            byte[] buffer, string nombreArchivo, int ordenId, int usuarioId, 
            string tipoMayorManual, string codManual, string nomManual, 
            Func<int, int, bool> esPeriodoEnRango, ArrastreMayorPreviewResultadoDto resultado,
            int? overrideColFecha, int? overrideColDetalle, int? overrideColDebe, int? overrideColHaber,
            int? overrideColSaldo, int? overrideColCodigo, int? overrideColNombre)
        {
            var lineas = new List<string>();
            string codificacion = "UTF-8";
            int offset = 0;

            // Detección y salto de BOM UTF-8 (0xEF, 0xBB, 0xBF)
            if (buffer != null && buffer.Length >= 3 && buffer[0] == 0xEF && buffer[1] == 0xBB && buffer[2] == 0xBF)
            {
                offset = 3;
                codificacion = "UTF-8 con BOM";
            }

            using (var ms = new MemoryStream(buffer, offset, buffer.Length - offset))
            using (var reader = new StreamReader(ms, Encoding.UTF8, true))
            {
                string l;
                while ((l = reader.ReadLine()) != null)
                {
                    if (!string.IsNullOrWhiteSpace(l))
                    {
                        if (lineas.Count == 0 && l.Length > 0 && l[0] == '\uFEFF')
                            l = l.Substring(1);
                        lineas.Add(l.TrimEnd());
                    }
                }
            }

            if (lineas.Count < 2)
            {
                // Reintentar con Windows-1252 / ISO-8859-1 si con UTF-8 no hubo líneas
                codificacion = "Windows-1252 / ISO-8859-1";
                using (var ms = new MemoryStream(buffer))
                using (var reader = new StreamReader(ms, Encoding.GetEncoding("iso-8859-1")))
                {
                    string l;
                    while ((l = reader.ReadLine()) != null)
                    {
                        if (!string.IsNullOrWhiteSpace(l)) lineas.Add(l.TrimEnd());
                    }
                }
            }

            if (lineas.Count < 2)
            {
                resultado.EsExitoso = false;
                resultado.MensajeValidacion = "El archivo CSV está vacío o contiene menos de dos líneas.";
                return;
            }

            char delim = DetectarDelimitadorCsv(lineas);
            resultado.TipoDocumentoDetalle = string.Format("Archivo delimitado [{0}, Separador '{1}']", codificacion, delim);

            var matriz = new List<string[]>();
            foreach (var linea in lineas)
            {
                matriz.Add(ParsearLineaCsv(linea, delim));
            }

            resultado.HojasDetectadas.Add("CSV (" + delim + ")");
            int cuentaIndex = 0;
            ProcesarMayorDesdeMatriz(matriz, "CSV", nombreArchivo, ordenId, usuarioId, tipoMayorManual,
                codManual, nomManual, esPeriodoEnRango, resultado, ref cuentaIndex,
                overrideColFecha, overrideColDetalle, overrideColDebe, overrideColHaber, overrideColSaldo,
                overrideColCodigo, overrideColNombre);

            resultado.EsExitoso = (resultado.CuentasDetectadas.Count > 0);
            if (!resultado.EsExitoso && string.IsNullOrEmpty(resultado.MensajeValidacion))
            {
                resultado.MensajeValidacion = string.Format(
                    "No se pudieron identificar movimientos contables válidos en el archivo CSV ({0} líneas leídas, delimitador '{1}', {2} filas procesadas).{3}",
                    lineas.Count, delim, matriz.Count,
                    !string.IsNullOrEmpty(resultado.MotivoRechazoFilas) ? " Motivo: " + resultado.MotivoRechazoFilas : " Verifique los encabezados o el formato de fecha.");
            }
        }

        private static char DetectarDelimitadorCsv(List<string> lineas)
        {
            if (lineas == null || lineas.Count == 0) return ';';
            char[] candidatos = { ';', '\t', '|', ',' };
            int filasVerificar = Math.Min(lineas.Count, 6);

            char mejorDelim = ';';
            int maxColsConsistentes = 0;

            foreach (char c in candidatos)
            {
                int colsFila0 = ParsearLineaCsv(lineas[0], c).Length;
                if (colsFila0 <= 1) continue;

                bool consistente = true;
                for (int i = 1; i < filasVerificar; i++)
                {
                    int cols = ParsearLineaCsv(lineas[i], c).Length;
                    if (cols != colsFila0)
                    {
                        consistente = false;
                        break;
                    }
                }

                if (consistente && colsFila0 > maxColsConsistentes)
                {
                    maxColsConsistentes = colsFila0;
                    mejorDelim = c;
                }
            }

            if (maxColsConsistentes > 1) return mejorDelim;

            int cntPuntoComa = lineas[0].Count(c => c == ';');
            int cntTab = lineas[0].Count(c => c == '\t');
            int cntPipe = lineas[0].Count(c => c == '|');
            int cntComa = lineas[0].Count(c => c == ',');

            if (cntTab > cntPuntoComa && cntTab > cntComa) return '\t';
            if (cntPipe > cntPuntoComa && cntPipe > cntComa) return '|';
            if (cntPuntoComa >= cntComa) return ';';
            return ',';
        }

        private void ProcesarMayorBiff8(
            byte[] buffer, string nombreArchivo, int ordenId, int usuarioId, 
            string tipoMayorManual, string codManual, string nomManual, 
            Func<int, int, bool> esPeriodoEnRango, ArrastreMayorPreviewResultadoDto resultado,
            int? overrideColFecha, int? overrideColDetalle, int? overrideColDebe, int? overrideColHaber,
            int? overrideColSaldo, int? overrideColCodigo, int? overrideColNombre)
        {
            try
            {
                List<string> nombresHojas;
                var celdasPorHoja = ParsearBiff8Completo(buffer, out nombresHojas);

                if (celdasPorHoja.Count == 0)
                {
                    resultado.EsExitoso = false;
                    resultado.MensajeValidacion = "No se pudieron extraer datos del libro binario antiguo .xls (Excel 97-2003).";
                    return;
                }

                int cuentaIndex = 0;
                foreach (var kvp in celdasPorHoja)
                {
                    string sheetName = kvp.Key;
                    var matriz = kvp.Value;
                    if (matriz == null || matriz.Count < 2) continue;

                    resultado.HojasDetectadas.Add(sheetName);
                    ProcesarMayorDesdeMatriz(matriz, sheetName, nombreArchivo, ordenId, usuarioId, tipoMayorManual,
                        codManual, nomManual, esPeriodoEnRango, resultado, ref cuentaIndex,
                        overrideColFecha, overrideColDetalle, overrideColDebe, overrideColHaber, overrideColSaldo,
                        overrideColCodigo, overrideColNombre);
                }

                resultado.EsExitoso = (resultado.CuentasDetectadas.Count > 0);
                if (!resultado.EsExitoso && string.IsNullOrEmpty(resultado.MensajeValidacion))
                {
                    resultado.MensajeValidacion = "No se encontraron movimientos contables en las hojas del archivo binario .xls.";
                }
            }
            catch (Exception ex)
            {
                resultado.EsExitoso = false;
                resultado.MensajeValidacion = "Error al procesar el archivo binario Excel 97-2003 (.xls): " + ex.Message;
            }
        }

        private void ProcesarMayorHtmlTable(
            byte[] buffer, string nombreArchivo, int ordenId, int usuarioId, 
            string tipoMayorManual, string codManual, string nomManual, 
            Func<int, int, bool> esPeriodoEnRango, ArrastreMayorPreviewResultadoDto resultado,
            int? overrideColFecha, int? overrideColDetalle, int? overrideColDebe, int? overrideColHaber,
            int? overrideColSaldo, int? overrideColCodigo, int? overrideColNombre)
        {
            try
            {
                string html = Encoding.UTF8.GetString(buffer);
                if (html.IndexOf("<table", StringComparison.OrdinalIgnoreCase) < 0)
                {
                    html = Encoding.GetEncoding("iso-8859-1").GetString(buffer);
                }

                var matriz = ParsearHtmlTabla(html);
                if (matriz == null || matriz.Count < 2)
                {
                    resultado.EsExitoso = false;
                    resultado.MensajeValidacion = "El archivo HTML .xls no contiene tablas estructuradas con filas y columnas.";
                    return;
                }

                resultado.HojasDetectadas.Add("Tabla HTML");
                int cuentaIndex = 0;
                ProcesarMayorDesdeMatriz(matriz, "Tabla HTML", nombreArchivo, ordenId, usuarioId, tipoMayorManual,
                    codManual, nomManual, esPeriodoEnRango, resultado, ref cuentaIndex,
                    overrideColFecha, overrideColDetalle, overrideColDebe, overrideColHaber, overrideColSaldo,
                    overrideColCodigo, overrideColNombre);

                resultado.EsExitoso = (resultado.CuentasDetectadas.Count > 0);
                if (!resultado.EsExitoso && string.IsNullOrEmpty(resultado.MensajeValidacion))
                {
                    resultado.MensajeValidacion = "No se pudieron extraer cuentas y movimientos de la tabla HTML contable.";
                }
            }
            catch (Exception ex)
            {
                resultado.EsExitoso = false;
                resultado.MensajeValidacion = "Error al leer tabla HTML .xls: " + ex.Message;
            }
        }

        private void ProcesarMayorXmlSpreadsheet(
            byte[] buffer, string nombreArchivo, int ordenId, int usuarioId, 
            string tipoMayorManual, string codManual, string nomManual, 
            Func<int, int, bool> esPeriodoEnRango, ArrastreMayorPreviewResultadoDto resultado,
            int? overrideColFecha, int? overrideColDetalle, int? overrideColDebe, int? overrideColHaber,
            int? overrideColSaldo, int? overrideColCodigo, int? overrideColNombre)
        {
            try
            {
                string xml = Encoding.UTF8.GetString(buffer);
                var hojas = ParsearXmlSpreadsheet(xml);
                if (hojas == null || hojas.Count == 0)
                {
                    resultado.EsExitoso = false;
                    resultado.MensajeValidacion = "No se encontraron hojas de cálculo en el archivo XML Spreadsheet 2003.";
                    return;
                }

                int cuentaIndex = 0;
                foreach (var kvp in hojas)
                {
                    string sheetName = kvp.Key;
                    var matriz = kvp.Value;
                    if (matriz == null || matriz.Count < 2) continue;

                    resultado.HojasDetectadas.Add(sheetName);
                    ProcesarMayorDesdeMatriz(matriz, sheetName, nombreArchivo, ordenId, usuarioId, tipoMayorManual,
                        codManual, nomManual, esPeriodoEnRango, resultado, ref cuentaIndex,
                        overrideColFecha, overrideColDetalle, overrideColDebe, overrideColHaber, overrideColSaldo,
                        overrideColCodigo, overrideColNombre);
                }

                resultado.EsExitoso = (resultado.CuentasDetectadas.Count > 0);
                if (!resultado.EsExitoso && string.IsNullOrEmpty(resultado.MensajeValidacion))
                {
                    resultado.MensajeValidacion = "No se identificaron movimientos contables en el XML Spreadsheet 2003.";
                }
            }
            catch (Exception ex)
            {
                resultado.EsExitoso = false;
                resultado.MensajeValidacion = "Error al leer archivo XML Spreadsheet 2003: " + ex.Message;
            }
        }

        private void ProcesarMayorPdf(
            byte[] buffer, string nombreArchivo, int ordenId, int usuarioId, 
            string tipoMayorManual, string codManual, string nomManual, 
            Func<int, int, bool> esPeriodoEnRango, ArrastreMayorPreviewResultadoDto resultado,
            int? overrideColFecha, int? overrideColDetalle, int? overrideColDebe, int? overrideColHaber,
            int? overrideColSaldo, int? overrideColCodigo, int? overrideColNombre)
        {
            try
            {
                // Extraer líneas tabulares preservando coordenadas (X, Y) y con fallback a texto plano
                string textoLineas = ArrastreIvaPdfExtractorService.ExtraerLineasMayorDesdePdf(buffer);
                string textoCompleto = !string.IsNullOrWhiteSpace(textoLineas)
                    ? textoLineas
                    : ArrastreIvaPdfExtractorService.ExtraerTextoDePdf(buffer);

                // Determinar si es texto vectorial o imagen escaneada
                bool esEscaneado = string.IsNullOrWhiteSpace(textoCompleto) || textoCompleto.Trim().Length < 35;

                if (esEscaneado)
                {
                    resultado.FormatoDetectado = "PDF_ESCANEADO";
                    resultado.TipoDocumentoDetalle = "Documento PDF Escaneado (Imagen rasterizada sin capa de texto)";
                    resultado.NivelConfianzaExtraccion = 0m;
                    resultado.EsPdfEscaneado = true;
                    resultado.EsExitoso = false;
                    resultado.MensajeValidacion = string.Format(
                        "El archivo '{0}' es un documento PDF escaneado (imagen rasterizada) sin capa vectorial de texto seleccionable. " +
                        "El sistema opera bajo .NET Framework 4.7.2 administrado sin librerías nativas de OCR no autorizadas (como Tesseract o Ghostscript). " +
                        "Para garantizar una conciliación con 100% de exactitud en los centavos, suba el archivo contable original emitido por el sistema en Excel (.xlsx, .xls, .xlsm), CSV o un PDF con texto digital seleccionable.",
                        nombreArchivo);
                    return;
                }

                resultado.FormatoDetectado = "PDF_DIGITAL";
                resultado.TipoDocumentoDetalle = "Documento PDF Digital con capa vectorial de texto";
                resultado.NivelConfianzaExtraccion = 90m;

                var matriz = ParsearTextoPdfMayor(textoCompleto, out string detalleErrorPdf);
                if (matriz == null || matriz.Count < 2)
                {
                    resultado.EsExitoso = false;
                    resultado.MensajeValidacion = !string.IsNullOrEmpty(detalleErrorPdf)
                        ? detalleErrorPdf
                        : "El PDF digital contiene texto pero no se reconocieron líneas tabulares de movimientos contables (fechas y débitos/créditos).";
                    return;
                }

                resultado.HojasDetectadas.Add("PDF Digital");
                int cuentaIndex = 0;
                ProcesarMayorDesdeMatriz(matriz, "PDF Digital", nombreArchivo, ordenId, usuarioId, tipoMayorManual,
                    codManual, nomManual, esPeriodoEnRango, resultado, ref cuentaIndex,
                    overrideColFecha, overrideColDetalle, overrideColDebe, overrideColHaber, overrideColSaldo,
                    overrideColCodigo, overrideColNombre);

                resultado.EsExitoso = (resultado.CuentasDetectadas.Count > 0);
                if (!resultado.EsExitoso && string.IsNullOrEmpty(resultado.MensajeValidacion))
                {
                    resultado.MensajeValidacion = "No se pudieron clasificar los movimientos contables del PDF digital.";
                }
            }
            catch (Exception ex)
            {
                resultado.EsExitoso = false;
                resultado.MensajeValidacion = "Error al procesar el archivo PDF: " + ex.Message;
            }
        }

        /// <summary>
        /// Núcleo unificado de detección, homologación y procesamiento contable a partir de una matriz 2D de texto.
        /// Aplica separación estricta entre Retenciones efectuadas en el período (Fila 15) y Saldo Acumulado (Fila 16).
        /// </summary>
        private void ProcesarMayorDesdeMatriz(
            List<string[]> matriz,
            string nombreHoja,
            string nombreArchivo,
            int ordenId,
            int usuarioId,
            string tipoMayorManual,
            string codManual,
            string nomManual,
            Func<int, int, bool> esPeriodoEnRango,
            ArrastreMayorPreviewResultadoDto resultado,
            ref int cuentaIndex,
            int? overrideColFecha,
            int? overrideColDetalle,
            int? overrideColDebe,
            int? overrideColHaber,
            int? overrideColSaldo,
            int? overrideColCodigo,
            int? overrideColNombre)
        {
            if (matriz == null || matriz.Count < 2) return;

            int totalRows = matriz.Count;
            int totalCols = matriz.Max(f => f != null ? f.Length : 0);
            if (totalCols < 2) return;

            int headerRow = -1;
            int colFecha = -1, colCodigoCuenta = -1, colNombreCuenta = -1;
            int colDetalle = -1, colDebe = -1, colHaber = -1, colSaldo = -1;
            int colAsiento = -1, colReferencia = -1;
            int colRubroSugerido = -1;
            int colValorRetenido = -1, colCodigoRetencion = -1, colCodigoImpuesto = -1, colPorcentaje = -1, colAutorizacion = -1;

            DateTime fechaHoja;
            bool tieneFechaHoja = TryParsePeriodoDesdeTextoHoja(nombreHoja, out fechaHoja);

            if (overrideColFecha.HasValue && overrideColFecha.Value >= 0)
            {
                colFecha = overrideColFecha.Value;
                colDetalle = overrideColDetalle ?? -1;
                colDebe = overrideColDebe ?? -1;
                colHaber = overrideColHaber ?? -1;
                colSaldo = overrideColSaldo ?? -1;
                colCodigoCuenta = overrideColCodigo ?? -1;
                colNombreCuenta = overrideColNombre ?? -1;
                headerRow = -1; // Permite leer desde fila 0 si contiene datos contables
            }
            else
            {
                for (int r = 0; r < Math.Min(totalRows, 30); r++)
                {
                    var fila = matriz[r];
                    if (fila == null) continue;

                    int cFecha = -1, cCodCta = -1, cNomCta = -1, cDet = -1, cDebe = -1, cHaber = -1, cSaldo = -1, cRubro = -1;
                    int cAsiento = -1, cReferencia = -1;
                    int cValRet = -1, cCodRet = -1, cCodImp = -1, cPorc = -1, cAut = -1;

                    for (int c = 0; c < fila.Length; c++)
                    {
                        string rawHeader = (fila[c] ?? "").Trim().ToUpperInvariant();
                        if (string.IsNullOrEmpty(rawHeader)) continue;
                        string hNorm = rawHeader
                            .Replace("Á", "A").Replace("É", "E").Replace("Í", "I").Replace("Ó", "O").Replace("Ú", "U")
                            .Replace(".", "");

                        // Fecha: acepta FECHA, FEC, F MOVIMIENTO, MOVIMIENTO, F OPERACION, F EMIS, etc.
                        if (hNorm.Contains("FECHA") || hNorm == "FEC" || hNorm.Contains("F MOVIMIENTO") ||
                            hNorm.Contains("F MOV") || hNorm.Contains("F OPERACION") ||
                            hNorm.Contains("F EMIS") || hNorm.Contains("F AS"))
                        {
                            cFecha = c;
                        }
                        // Auxiliar de retenciones: codigoRetencion / valorRetenido / porcentajeRetener / Autorizacion
                        else if (hNorm.Contains("CODIGORETENCION") || hNorm.Contains("CODIGO RETENCION") ||
                                 hNorm.Contains("COD RET") || hNorm.Contains("COD_RET"))
                        {
                            cCodRet = c;
                        }
                        else if (hNorm.Contains("VALORRETENIDO") || hNorm.Contains("VALOR RETENIDO") ||
                                 hNorm == "RETENIDO" || hNorm == "VAL RETENIDO")
                        {
                            cValRet = c;
                        }
                        else if (hNorm.Contains("PORCENTAJERETENER") || hNorm.Contains("PORCENTAJE"))
                        {
                            cPorc = c;
                        }
                        else if (hNorm.Contains("AUTORIZACION") || hNorm.Contains("CLAVE ACCESO") || hNorm.Contains("CLAVE DE ACCESO"))
                        {
                            cAut = c;
                        }
                        else if (hNorm == "CODIGO" || hNorm == "COD_IMP" || hNorm == "CODIGO IMPUESTO")
                        {
                            cCodImp = c;
                        }
                        // Código de cuenta contable (sin confundir con codigoRetencion ni porcentaje)
                        else if (hNorm.Contains("COD AUXILIAR") || hNorm.Contains("CODAUXILIAR") ||
                                 hNorm.Contains("COD_CUENTA") || hNorm.Contains("CODIGO CUENTA") || hNorm.Contains("CODIGOCUENTA") || hNorm.Contains("COD CUENTA") ||
                                 (hNorm.Contains("CODIGO") && hNorm.Contains("CUENTA")) ||
                                 (hNorm.StartsWith("COD") && hNorm.Contains("CTA")))
                        {
                            cCodCta = c;
                        }
                        // Denominación / Nombre cuenta
                        else if (hNorm.Contains("DENOMINACION") || hNorm.Contains("NOMBRE CUENTA") || hNorm.Contains("NOMBRECUENTA") || hNorm.Contains("NOMBRE_CUENTA") ||
                                 hNorm.Contains("DESCRIPCION CUENTA") || hNorm.Contains("CUENTA CONTABLE") ||
                                 (hNorm.Contains("DESCRIPCION") && hNorm.Contains("CUENTA")) ||
                                 (hNorm.Contains("NOMBRE") && hNorm.Contains("CTA")))
                        {
                            cNomCta = c;
                        }
                        // Asiento / Comprobante contable
                        else if (hNorm == "ASIENTO" || hNorm.Contains("NUM ASIENTO") || hNorm.Contains("NUMERO ASIENTO") || hNorm == "ASIENTO CONTABLE")
                        {
                            cAsiento = c;
                        }
                        // Referencia / Documento
                        else if (hNorm == "REFERENCIA" || hNorm == "REF" || hNorm.Contains("NUM DOC") || hNorm == "DOCUMENTO")
                        {
                            cReferencia = c;
                        }
                        // Rubro sugerido / Grupo
                        else if (hNorm.Contains("GRUPO") || hNorm.Contains("RUBRO"))
                        {
                            cRubro = c;
                        }
                        // Detalle / Glosa / Concepto
                        else if (hNorm.Contains("GLOSA") || hNorm.Contains("CONCEPTO") || hNorm.Contains("DETALLE") ||
                                 (hNorm.Contains("DESCRIPCION") && !hNorm.Contains("CUENTA")))
                        {
                            cDet = c;
                        }
                        // Débito / Cargo
                        else if (hNorm.Contains("DEBE") || hNorm.Contains("DEBIT") || hNorm.Contains("CARGO"))
                        {
                            cDebe = c;
                        }
                        // Crédito / Abono (sin confundir con 'CREDITO TRIBUTARIO' o 'FISCAL')
                        else if ((hNorm.Contains("HABER") || hNorm.Contains("CREDIT") || hNorm.Contains("ABONO")) &&
                                 !hNorm.Contains("TRIBUTARIO") && !hNorm.Contains("FISCAL"))
                        {
                            cHaber = c;
                        }
                        // Saldo
                        else if (hNorm.Contains("SALDO"))
                        {
                            cSaldo = c;
                        }
                    }

                    bool esHeaderMayor = (cFecha >= 0 && (cDebe >= 0 || cHaber >= 0));
                    bool esHeaderAuxRet = (cValRet >= 0 && (cCodRet >= 0 || cPorc >= 0 || cAut >= 0));

                    if (esHeaderMayor || esHeaderAuxRet)
                    {
                        headerRow = r;
                        colFecha = cFecha;
                        // Si cCodImp era "CODIGO" en un mayor tradicional (sin cValRet/cCodRet), usarlo como colCodigoCuenta
                        colCodigoCuenta = (esHeaderAuxRet ? cCodCta : (cCodCta >= 0 ? cCodCta : cCodImp));
                        colNombreCuenta = cNomCta;
                        colDetalle = cDet;
                        colDebe = cDebe;
                        colHaber = cHaber;
                        colSaldo = cSaldo;
                        colAsiento = cAsiento;
                        colReferencia = cReferencia;
                        colRubroSugerido = cRubro;
                        colValorRetenido = cValRet;
                        colCodigoRetencion = cCodRet;
                        colCodigoImpuesto = esHeaderAuxRet ? cCodImp : -1;
                        colPorcentaje = cPorc;
                        colAutorizacion = cAut;
                        break;
                    }
                }

                if (headerRow < 0)
                {
                    if (string.IsNullOrEmpty(resultado.MensajeValidacion))
                    {
                        resultado.MensajeValidacion = string.Format(
                            "ERROR DE LECTURA en hoja '{0}': No se encontraron columnas monetarias reconocibles (Debe/Haber/Saldo o Valor Retenido). Use 'Ajuste Manual de Columnas' si el archivo tiene un formato personalizado.",
                            nombreHoja);
                    }
                    return;
                }
            }

            bool esAuxiliarRetenciones = (colValorRetenido >= 0 && colDebe < 0 && colHaber < 0);

            resultado.ColumnasMapeadas.Add(esAuxiliarRetenciones
                ? string.Format("Hoja '{0}' [Fila {1} - Auxiliar Retenciones]: ValorRetenido=Col {2}, CodRet=Col {3}, Porc=Col {4}, Aut=Col {5}",
                    nombreHoja, headerRow + 1, colValorRetenido + 1, colCodigoRetencion + 1, colPorcentaje + 1, colAutorizacion + 1)
                : string.Format("Hoja '{0}' [Fila {1}]: Fecha=Col {2}, Debe=Col {3}, Haber=Col {4}, Saldo=Col {5}{6}",
                    nombreHoja, headerRow + 1, colFecha + 1, colDebe + 1, colHaber + 1, colSaldo + 1,
                    colCodigoCuenta >= 0 ? string.Format(", Cod=Col {0}, Nom=Col {1}", colCodigoCuenta + 1, colNombreCuenta + 1) : ""));

            string codDetectadoHoja = (codManual ?? "").Trim();
            string nomDetectadoHoja = (nomManual ?? "").Trim();

            if (string.IsNullOrEmpty(codDetectadoHoja) || string.IsNullOrEmpty(nomDetectadoHoja))
            {
                for (int r = 0; r < headerRow; r++)
                {
                    var fila = matriz[r];
                    if (fila == null) continue;

                    for (int c = 0; c < fila.Length; c++)
                    {
                        string text = (fila[c] ?? "").Trim();
                        if (string.IsNullOrEmpty(text)) continue;

                        string textUpper = text.ToUpperInvariant();
                        if (string.IsNullOrEmpty(codDetectadoHoja) && (textUpper.StartsWith("CUENTA:") || textUpper.StartsWith("CODIGO:") || textUpper.StartsWith("CÓDIGO:")))
                        {
                            string val = text.Substring(text.IndexOf(':') + 1).Trim();
                            if (!string.IsNullOrEmpty(val)) codDetectadoHoja = val;
                            else if (c + 1 < fila.Length) codDetectadoHoja = (fila[c + 1] ?? "").Trim();
                        }
                        else if (string.IsNullOrEmpty(nomDetectadoHoja) && (textUpper.StartsWith("NOMBRE:") || textUpper.StartsWith("DESCRIPCION:") || textUpper.StartsWith("DESCRIPCIÓN:")))
                        {
                            string val = text.Substring(text.IndexOf(':') + 1).Trim();
                            if (!string.IsNullOrEmpty(val)) nomDetectadoHoja = val;
                            else if (c + 1 < fila.Length) nomDetectadoHoja = (fila[c + 1] ?? "").Trim();
                        }
                    }
                }
            }

            if (string.IsNullOrEmpty(nomDetectadoHoja) && !string.Equals(nombreHoja, "Hoja1", StringComparison.OrdinalIgnoreCase) && !string.Equals(nombreHoja, "Sheet1", StringComparison.OrdinalIgnoreCase) && !string.Equals(nombreHoja, "CSV", StringComparison.OrdinalIgnoreCase))
            {
                nomDetectadoHoja = nombreHoja;
            }

            var movimientosPorCuenta = new Dictionary<string, List<Tuple<DateTime, decimal, decimal, decimal, string, string, string>>>();
            var rubrosSugeridosPorCuenta = new Dictionary<string, string>();
            string cuentaActualClave = string.Format("{0}|{1}", string.IsNullOrEmpty(codDetectadoHoja) ? "S/C" : codDetectadoHoja, string.IsNullOrEmpty(nomDetectadoHoja) ? nombreHoja : nomDetectadoHoja);

            for (int r = headerRow + 1; r < totalRows; r++)
            {
                var fila = matriz[r];
                if (fila == null || fila.Length == 0) continue;

                string celda1 = (fila.Length > 0 ? (fila[0] ?? "") : "").Trim();
                string celda2 = (fila.Length > 1 ? (fila[1] ?? "") : "").Trim();
                string rowTextUpper = (celda1 + " " + celda2).ToUpperInvariant();
                string filaCompletaUpper = string.Join(" ", fila.Where(c => !string.IsNullOrWhiteSpace(c))).ToUpperInvariant();

                // Reconocer cabeceras reales de cuenta: "Código de la Cuenta: | 1.1.2.4.001 | Descripción de la Cuenta: | IVA..."
                if (filaCompletaUpper.Contains("CODIGO DE LA CUENTA") || filaCompletaUpper.Contains("CÓDIGO DE LA CUENTA"))
                {
                    string nuevoCod = "";
                    string nuevoNom = "";
                    for (int cIdx = 0; cIdx < fila.Length; cIdx++)
                    {
                        string valCelda = (fila[cIdx] ?? "").Trim();
                        if (string.IsNullOrEmpty(valCelda)) continue;
                        string valUpper = valCelda.ToUpperInvariant();

                        if (string.IsNullOrEmpty(nuevoCod) && Regex.IsMatch(valCelda, @"^\d+(?:\.\d+){1,6}$"))
                        {
                            nuevoCod = valCelda;
                        }
                        else if ((valUpper.Contains("DESCRIPCION DE LA CUENTA") || valUpper.Contains("DESCRIPCIÓN DE LA CUENTA")) && string.IsNullOrEmpty(nuevoNom))
                        {
                            for (int k = cIdx + 1; k < fila.Length; k++)
                            {
                                string candNom = (fila[k] ?? "").Trim();
                                if (!string.IsNullOrEmpty(candNom))
                                {
                                    nuevoNom = candNom;
                                    break;
                                }
                            }
                        }
                    }

                    if (!string.IsNullOrEmpty(nuevoCod) || !string.IsNullOrEmpty(nuevoNom))
                    {
                        cuentaActualClave = string.Format("{0}|{1}", string.IsNullOrEmpty(nuevoCod) ? "S/C" : nuevoCod, string.IsNullOrEmpty(nuevoNom) ? "Cuenta " + (movimientosPorCuenta.Count + 1) : nuevoNom);
                    }
                    continue;
                }

                if (rowTextUpper.StartsWith("CUENTA:") || rowTextUpper.StartsWith("CODIGO:") || rowTextUpper.StartsWith("CÓDIGO:") || rowTextUpper.StartsWith("PLAN:"))
                {
                    string nuevoCod = "";
                    string nuevoNom = "";
                    var matchCod = Regex.Match(rowTextUpper, @"(?:CUENTA|CODIGO|CÓDIGO|PLAN)[\s:]*([0-9\.\-_]{3,30})");
                    if (matchCod.Success) nuevoCod = matchCod.Groups[1].Value.Trim();
                    int idxSep = rowTextUpper.IndexOf('-');
                    if (idxSep > 0 && idxSep < rowTextUpper.Length - 1)
                        nuevoNom = rowTextUpper.Substring(idxSep + 1).Trim();
                    else
                        nuevoNom = celda2;

                    if (!string.IsNullOrEmpty(nuevoCod) || !string.IsNullOrEmpty(nuevoNom))
                    {
                        cuentaActualClave = string.Format("{0}|{1}", string.IsNullOrEmpty(nuevoCod) ? "S/C" : nuevoCod, string.IsNullOrEmpty(nuevoNom) ? "Cuenta " + (movimientosPorCuenta.Count + 1) : nuevoNom);
                    }
                    continue;
                }

                // Ignorar encabezados repetidos o pies administrativos sin contabilizarlos como filas rechazadas
                if (string.IsNullOrWhiteSpace(filaCompletaUpper) ||
                    filaCompletaUpper.StartsWith("FECHA ASIENTO") ||
                    filaCompletaUpper.StartsWith("TOTALES") ||
                    filaCompletaUpper.StartsWith("REVISADO POR") ||
                    filaCompletaUpper.StartsWith("AUTORIZADO"))
                {
                    continue;
                }

                if (colCodigoCuenta >= 0 && colCodigoCuenta < fila.Length)
                {
                    string codFila = (fila[colCodigoCuenta] ?? "").Trim();
                    string nomFila = (colNombreCuenta >= 0 && colNombreCuenta < fila.Length) ? (fila[colNombreCuenta] ?? "").Trim() : nomDetectadoHoja;
                    if (!string.IsNullOrEmpty(codFila) && !codFila.Equals("TOTAL", StringComparison.OrdinalIgnoreCase))
                    {
                        cuentaActualClave = string.Format("{0}|{1}", codFila, string.IsNullOrEmpty(nomFila) ? nomDetectadoHoja : nomFila);
                    }
                }

                if (colRubroSugerido >= 0 && colRubroSugerido < fila.Length)
                {
                    string rubroFila = (fila[colRubroSugerido] ?? "").Trim();
                    if (!string.IsNullOrEmpty(rubroFila) && !rubrosSugeridosPorCuenta.ContainsKey(cuentaActualClave))
                    {
                        rubrosSugeridosPorCuenta[cuentaActualClave] = rubroFila;
                    }
                }

                DateTime fecha = DateTime.MinValue;
                bool fechaValida = false;
                if (colFecha >= 0 && colFecha < fila.Length)
                {
                    string textFecha = fila[colFecha];
                    fechaValida = TryParseFechaContable(null, textFecha, out fecha);
                }
                if (!fechaValida && esAuxiliarRetenciones && colAutorizacion >= 0 && colAutorizacion < fila.Length)
                {
                    string aut = (fila[colAutorizacion] ?? "").Trim();
                    if (aut.Length >= 8 && DateTime.TryParseExact(aut.Substring(0, 8), "ddMMyyyy", CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime fAut))
                    {
                        fecha = fAut;
                        fechaValida = true;
                    }
                }
                if (!fechaValida && esAuxiliarRetenciones && tieneFechaHoja)
                {
                    fecha = fechaHoja;
                    fechaValida = true;
                }

                if (!fechaValida)
                {
                    resultado.TotalFilasRechazadas++;
                    if (string.IsNullOrEmpty(resultado.MotivoRechazoFilas) && colFecha >= 0 && colFecha < fila.Length && !string.IsNullOrWhiteSpace(fila[colFecha]))
                    {
                        resultado.MotivoRechazoFilas = string.Format("Fila {0}: fecha inválida '{1}' en columna {2}", r + 1, fila[colFecha], colFecha + 1);
                    }
                    continue;
                }

                string detalleFila = (colDetalle >= 0 && colDetalle < fila.Length ? fila[colDetalle] : "").Trim();
                string detalleUpper = detalleFila.ToUpperInvariant();
                if (detalleUpper.StartsWith("TOTAL ") || detalleUpper.Equals("TOTAL") || detalleUpper.StartsWith("VAN ") || detalleUpper.StartsWith("VIENEN "))
                {
                    continue;
                }

                decimal debe = 0m;
                decimal haber = 0m;
                decimal saldo = 0m;
                string claveCuentaFila = cuentaActualClave;

                if (esAuxiliarRetenciones)
                {
                    decimal valRet = (colValorRetenido >= 0 && colValorRetenido < fila.Length) ? ParseDecimal(fila[colValorRetenido]) : 0m;
                    string codImp = (colCodigoImpuesto >= 0 && colCodigoImpuesto < fila.Length) ? (fila[colCodigoImpuesto] ?? "").Trim().ToUpperInvariant() : "";
                    string codRet = (colCodigoRetencion >= 0 && colCodigoRetencion < fila.Length) ? (fila[colCodigoRetencion] ?? "").Trim().ToUpperInvariant() : "";

                    if (valRet == 0m && string.IsNullOrEmpty(codRet) && string.IsNullOrEmpty(codImp))
                        continue;

                    bool esRentaOIsd = false;
                    bool esIva = false;
                    if (!string.IsNullOrEmpty(codImp))
                    {
                        if (codImp == "2" || codImp.Contains("IVA")) esIva = true;
                        else if (codImp == "1" || codImp == "6" || codImp.Contains("RENTA") || codImp.Contains("ISD")) esRentaOIsd = true;
                    }
                    if (!esIva && !esRentaOIsd && !string.IsNullOrEmpty(codRet))
                    {
                        if (codRet == "1" || codRet == "2" || codRet == "3" || codRet == "7" || codRet == "8" || codRet == "9" || codRet == "10" || codRet == "11")
                            esIva = true;
                        else if (Regex.IsMatch(codRet, @"^[345]\d{2}"))
                            esRentaOIsd = true;
                    }

                    debe = valRet;
                    saldo = valRet;
                    if (esIva)
                    {
                        claveCuentaFila = string.Format("RET-IVA|Retenciones IVA ({0})", nombreHoja);
                    }
                    else if (esRentaOIsd)
                    {
                        claveCuentaFila = string.Format("RET-RENTA|Retenciones Renta / Otros ({0})", nombreHoja);
                    }
                    else
                    {
                        claveCuentaFila = string.Format("RET-OTROS|Retenciones Sin Clasificar ({0})", nombreHoja);
                    }
                }
                else
                {
                    debe = (colDebe >= 0 && colDebe < fila.Length) ? ParseDecimal(fila[colDebe]) : 0m;
                    haber = (colHaber >= 0 && colHaber < fila.Length) ? ParseDecimal(fila[colHaber]) : 0m;
                    saldo = (colSaldo >= 0 && colSaldo < fila.Length) ? ParseDecimal(fila[colSaldo]) : 0m;
                }

                resultado.TotalFilasLeidas++;

                string asientoFila = (colAsiento >= 0 && colAsiento < fila.Length) ? (fila[colAsiento] ?? "").Trim() : "";
                string refFila = (colReferencia >= 0 && colReferencia < fila.Length) ? (fila[colReferencia] ?? "").Trim() : "";
                if (esAuxiliarRetenciones && string.IsNullOrEmpty(refFila) && colAutorizacion >= 0 && colAutorizacion < fila.Length)
                {
                    refFila = (fila[colAutorizacion] ?? "").Trim();
                }

                if (!movimientosPorCuenta.ContainsKey(claveCuentaFila))
                {
                    movimientosPorCuenta[claveCuentaFila] = new List<Tuple<DateTime, decimal, decimal, decimal, string, string, string>>();
                }
                movimientosPorCuenta[claveCuentaFila].Add(Tuple.Create(fecha, debe, haber, saldo, detalleFila, asientoFila, refFila));
            }

            foreach (var kvpCuenta in movimientosPorCuenta)
            {
                var movs = kvpCuenta.Value;
                if (movs.Count == 0) continue;

                cuentaIndex++;
                string[] partesCuenta = kvpCuenta.Key.Split('|');
                string cCod = partesCuenta.Length > 0 ? partesCuenta[0] : "S/C";
                string cNom = partesCuenta.Length > 1 ? partesCuenta[1] : nombreHoja;

                string muestraDetalle = string.Join(" ", movs.Take(10).Select(m => m.Item5));
                if (rubrosSugeridosPorCuenta.TryGetValue(kvpCuenta.Key, out string rubroColSugerido) && !string.IsNullOrEmpty(rubroColSugerido))
                {
                    muestraDetalle += " " + rubroColSugerido;
                }

                string nivelCerteza;
                string justificacion;
                string rubroSugerido;
                if (esAuxiliarRetenciones && cCod == "RET-IVA")
                {
                    rubroSugerido = TipoMayorContable.RetencionesIva;
                    nivelCerteza = "PROBABLE";
                    justificacion = "Auxiliar de retenciones IVA detectado por columna valorRetenido y códigos SRI de IVA.";
                }
                else if (esAuxiliarRetenciones && (cCod == "RET-RENTA" || cCod == "RET-OTROS"))
                {
                    rubroSugerido = "IGNORAR";
                    nivelCerteza = "NO_IDENTIFICADA";
                    justificacion = cCod == "RET-RENTA"
                        ? "Corresponde a retenciones de Impuesto a la Renta / ISD (no IVA). Excluido de Fila 15."
                        : "Código auxiliar de retención no identificado como IVA. Revise manualmente antes de incorporar.";
                }
                else
                {
                    rubroSugerido = DetectarRubroContableDetallado(cCod, cNom, nombreArchivo, muestraDetalle, out nivelCerteza, out justificacion);
                }

                if (nivelCerteza != "INEQUIVOCA" && rubrosSugeridosPorCuenta.TryGetValue(kvpCuenta.Key, out string rubroCol) && !string.IsNullOrWhiteSpace(rubroCol))
                {
                    string rcsUpper = rubroCol.ToUpperInvariant().Trim();
                    if (rcsUpper.Contains("RETENCIONES_IVA") || (rcsUpper.Contains("RETENCION") && !rcsUpper.Contains("CREDITO")))
                    {
                        rubroSugerido = TipoMayorContable.RetencionesIva;
                        nivelCerteza = "INEQUIVOCA";
                        justificacion = "Homologado inequívocamente por columna de grupo: " + rubroCol;
                    }
                    else if (rcsUpper.Contains("IVA_VENTAS") || rcsUpper.Contains("VENTA"))
                    {
                        rubroSugerido = TipoMayorContable.IvaVentas;
                        nivelCerteza = "INEQUIVOCA";
                        justificacion = "Homologado inequívocamente por columna de grupo: " + rubroCol;
                    }
                    else if (rcsUpper.Contains("IVA_COMPRAS") || rcsUpper.Contains("COMPRA"))
                    {
                        rubroSugerido = TipoMayorContable.IvaCompras;
                        nivelCerteza = "INEQUIVOCA";
                        justificacion = "Homologado inequívocamente por columna de grupo: " + rubroCol;
                    }
                    else if (rcsUpper.Contains("CREDITO_ADQUISICIONES") || rcsUpper.Contains("ADQUISIC"))
                    {
                        rubroSugerido = TipoMayorContable.CreditoAdquisiciones;
                        nivelCerteza = "INEQUIVOCA";
                        justificacion = "Homologado inequívocamente por columna de grupo: " + rubroCol;
                    }
                    else if (rcsUpper.Contains("CREDITO_RETENCIONES") || (rcsUpper.Contains("CREDITO") && rcsUpper.Contains("RETENC")))
                    {
                        rubroSugerido = TipoMayorContable.CreditoRetenciones;
                        nivelCerteza = "INEQUIVOCA";
                        justificacion = "Homologado inequívocamente por columna de grupo: " + rubroCol;
                    }
                }

                string rubroFinal = rubroSugerido;
                if (!string.IsNullOrEmpty(tipoMayorManual) && tipoMayorManual != "AUTO")
                {
                    rubroFinal = tipoMayorManual;
                    nivelCerteza = "CONFIRMADA_USUARIO";
                    justificacion = "Rubro confirmado directamente por el asesor (" + ObtenerNombreRubro(rubroFinal) + ").";
                }

                var movsClasificadosCuenta = new List<ArrastreMayorMovimientoClasificadoDto>();
                decimal totDebOperativo = 0m;
                decimal totCredOperativo = 0m;
                decimal totNcIvaCompras = 0m;

                for (int idxMov = 0; idxMov < movs.Count; idxMov++)
                {
                    var mv = movs[idxMov];
                    var clasif = ClasificarMovimientoMayor(cCod, rubroFinal, mv.Item5, mv.Item2, mv.Item3, mv.Item4, idxMov <= 1);
                    clasif.OrdenId = ordenId;
                    clasif.Anio = mv.Item1.Year;
                    clasif.Mes = mv.Item1.Month;
                    clasif.TipoMayor = rubroFinal ?? "";
                    clasif.CodigoCuenta = cCod;
                    clasif.NombreCuenta = cNom;
                    clasif.Fecha = mv.Item1;
                    clasif.Asiento = mv.Item6 ?? "";
                    clasif.Referencia = mv.Item7 ?? "";
                    clasif.ArchivoOrigen = nombreArchivo ?? "";
                    clasif.EstadoRevision = "VALIDO";
                    clasif.HashMovimiento = CalcularHashMovimientoMayor(cCod, mv.Item1, clasif.Asiento, clasif.Referencia, mv.Item5, mv.Item2, mv.Item3);
                    movsClasificadosCuenta.Add(clasif);

                    if (!EsMovimientoExcluidoDeAcumulados(clasif))
                    {
                        if (rubroFinal != TipoMayorContable.RetencionesIva || clasif.IncluidoEnRetencionesIva)
                            totDebOperativo += mv.Item2;
                        totCredOperativo += mv.Item3;
                    }
                    else if (rubroFinal == TipoMayorContable.IvaCompras && clasif.Clasificacion == "NOTA_CREDITO_DEVOLUCION")
                    {
                        totNcIvaCompras += mv.Item3;
                    }
                }
                if (rubroFinal == TipoMayorContable.IvaCompras && totNcIvaCompras > 0m)
                {
                    totDebOperativo = Math.Max(0m, totDebOperativo - totNcIvaCompras);
                }

                int cntExcluidos = movsClasificadosCuenta.Count(x => !x.IncluidoEnRetencionesIva && x.Clasificacion != "SALDO_INICIAL");
                int cntLiq = movsClasificadosCuenta.Count(x => x.Clasificacion == "LIQUIDACION_MENSUAL");
                int cntNc = movsClasificadosCuenta.Count(x => x.Clasificacion == "NOTA_CREDITO_DEVOLUCION");
                int cntIni = movsClasificadosCuenta.Count(x => x.Clasificacion == "SALDO_INICIAL");
                var obsParts = new List<string>();
                if (rubroFinal == TipoMayorContable.RetencionesIva)
                    obsParts.Add(string.Format("Retenciones IVA válidas: {0} (${1:N2})", movsClasificadosCuenta.Count(x => x.IncluidoEnRetencionesIva), totDebOperativo));
                else
                    obsParts.Add(string.Format("Excluida de retenciones IVA ({0})", rubroFinal == "IGNORAR" ? "cuenta no recuperable" : rubroFinal));
                if (cntIni > 0) obsParts.Add(string.Format("Saldo inicial separado: {0}", cntIni));
                if (cntLiq > 0) obsParts.Add(string.Format("Liquidaciones mensuales (cierre/aplicación): {0}", cntLiq));
                if (cntNc > 0) obsParts.Add(string.Format("Notas de crédito/devoluciones: {0}", cntNc));

                var ctaDto = new ArrastreMayorCuentaDetectadaDto
                {
                    Indice = cuentaIndex,
                    HojaOrigen = nombreHoja,
                    CodigoCuenta = cCod,
                    NombreCuenta = cNom,
                    RubroSugerido = rubroSugerido,
                    RubroConfirmado = rubroFinal,
                    NivelCerteza = nivelCerteza,
                    JustificacionCerteza = justificacion,
                    ObservacionesAuditoria = string.Join(" | ", obsParts),
                    CantidadMovimientos = movs.Count,
                    TotalDebitos = totDebOperativo,
                    TotalCreditos = totCredOperativo,
                    SaldoFinal = esAuxiliarRetenciones
                        ? Math.Abs(totDebOperativo - totCredOperativo)
                        : (colSaldo >= 0 ? movs.Last().Item4 : Math.Abs(totDebOperativo - totCredOperativo)),
                    ConfirmadaPorAsesor = (nivelCerteza == "INEQUIVOCA" || nivelCerteza == "CONFIRMADA_USUARIO"),
                    EsAuxiliarRetenciones = esAuxiliarRetenciones,
                    ArchivoOrigen = nombreArchivo,
                    MovimientosClasificados = movsClasificadosCuenta
                };

                var movsPorPeriodo = movsClasificadosCuenta
                    .GroupBy(x => x.Anio * 100 + x.Mes)
                    .OrderBy(g => g.Key);

                var periodosDesc = new List<string>();

                foreach (var g in movsPorPeriodo)
                {
                    int anio = g.Key / 100;
                    int mes = g.Key % 100;

                    var cuentaMes = ConsolidarMovimientosMesCuenta(
                        ordenId, anio, mes, cCod, cNom, rubroFinal,
                        nombreArchivo, usuarioId, g.ToList(),
                        esAuxiliarRetenciones, colSaldo >= 0);

                    ctaDto.MovimientosMensuales.Add(cuentaMes);
                    periodosDesc.Add(string.Format("{0}/{1}", mes.ToString("D2"), anio));
                }

                ctaDto.CantidadPeriodos = ctaDto.MovimientosMensuales.Count;
                ctaDto.PeriodosResumen = periodosDesc.Count > 0 
                    ? (periodosDesc.Count == 1 ? periodosDesc[0] : string.Format("{0} a {1} ({2} meses)", periodosDesc.First(), periodosDesc.Last(), periodosDesc.Count))
                    : "Sin períodos";

                ctaDto.EstaEnRangoOrden = esPeriodoEnRango != null 
                    && ctaDto.MovimientosMensuales.Any(m => esPeriodoEnRango(m.Anio, m.Mes));

                foreach (var sample in movs.Take(3))
                {
                    ctaDto.MuestraFilas.Add(string.Format("{0:dd/MM/yyyy} | Debe: {1:N2} | Haber: {2:N2} | Saldo: {3:N2} | {4}",
                        sample.Item1, sample.Item2, sample.Item3, sample.Item4, sample.Item5));
                }

                resultado.CuentasDetectadas.Add(ctaDto);
            }
        }

        public static bool EsMovimientoExcluidoDeAcumulados(ArrastreMayorMovimientoClasificadoDto cl)
        {
            if (cl == null) return true;
            return cl.Clasificacion == "SALDO_INICIAL" ||
                   cl.Clasificacion == "LIQUIDACION_MENSUAL" ||
                   cl.Clasificacion == "NOTA_CREDITO_DEVOLUCION" ||
                   cl.Clasificacion == "AJUSTE_APLICACION_SRI";
        }

        public static string CalcularHashMovimientoMayor(
            string codigoCuenta,
            DateTime fecha,
            string asiento,
            string referencia,
            string descripcion,
            decimal debito,
            decimal credito)
        {
            string descNorm = Regex.Replace((descripcion ?? "").Trim().ToUpperInvariant(), @"\s+", " ");
            string raw = string.Format(
                CultureInfo.InvariantCulture,
                "{0}|{1:yyyy-MM-dd}|{2}|{3}|{4}|{5:F2}|{6:F2}",
                (codigoCuenta ?? "S/C").Trim().ToUpperInvariant(),
                fecha.Date,
                (asiento ?? "").Trim().ToUpperInvariant(),
                (referencia ?? "").Trim().ToUpperInvariant(),
                descNorm,
                debito,
                credito);
            using (var sha = System.Security.Cryptography.SHA256.Create())
            {
                byte[] bytes = sha.ComputeHash(Encoding.UTF8.GetBytes(raw));
                var sb = new StringBuilder(64);
                foreach (byte b in bytes) sb.Append(b.ToString("x2"));
                return sb.ToString();
            }
        }

        public static ArrastreCuentaMayorDto ConsolidarMovimientosMesCuenta(
            int ordenId,
            int anio,
            int mes,
            string codigoCuenta,
            string nombreCuenta,
            string tipoMayor,
            string archivoFallback,
            int usuarioId,
            IEnumerable<ArrastreMayorMovimientoClasificadoDto> movimientosMes,
            bool esAuxiliarRetenciones,
            bool tieneColumnaSaldo,
            int cntDuplicadosOmitidos = 0,
            int cntEnRevision = 0)
        {
            var delMes = (movimientosMes ?? Enumerable.Empty<ArrastreMayorMovimientoClasificadoDto>())
                .OrderBy(x => x.Fecha)
                .ThenBy(x => x.Id)
                .ToList();

            var operativosMes = delMes.Where(x => !EsMovimientoExcluidoDeAcumulados(x)).ToList();

            decimal mesDeb = operativosMes
                .Where(x => tipoMayor != TipoMayorContable.RetencionesIva || x.IncluidoEnRetencionesIva)
                .Sum(x => x.Debito);
            decimal mesCred = operativosMes.Sum(x => x.Credito);

            decimal mesNcMonto = (tipoMayor == TipoMayorContable.IvaCompras)
                ? delMes.Where(x => x.Clasificacion == "NOTA_CREDITO_DEVOLUCION").Sum(x => x.Credito)
                : 0m;
            if (mesNcMonto > 0m)
            {
                // En IVA en Compras, las NC/devoluciones reducen el crédito tributario de compras del período.
                mesDeb = Math.Max(0m, mesDeb - mesNcMonto);
            }

            decimal saldoIni = 0m;
            if (!esAuxiliarRetenciones && delMes.Count > 0)
            {
                var primero = delMes.First();
                if (primero.Clasificacion == "SALDO_INICIAL")
                    saldoIni = primero.SaldoPosterior != 0m ? primero.SaldoPosterior : primero.Debito;
                else
                    saldoIni = primero.SaldoPosterior - primero.Debito + primero.Credito;
            }

            decimal saldoFin = esAuxiliarRetenciones
                ? (mesDeb - mesCred)
                : (tieneColumnaSaldo && delMes.Count > 0 ? delMes.Last().SaldoPosterior : (saldoIni + mesDeb - mesCred));

            var archivosUnicos = delMes
                .Select(x => (x.ArchivoOrigen ?? "").Trim())
                .Where(a => !string.IsNullOrEmpty(a))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();
            if (archivosUnicos.Count == 0 && !string.IsNullOrWhiteSpace(archivoFallback))
                archivosUnicos.Add(archivoFallback.Trim());

            string archivosConcat = string.Join(" | ", archivosUnicos);
            if (archivosConcat.Length > 250)
                archivosConcat = archivosConcat.Substring(0, 238) + string.Format(" (+{0})", archivosUnicos.Count);

            int mesLiq = delMes.Count(x => x.Clasificacion == "LIQUIDACION_MENSUAL");
            int mesNc = delMes.Count(x => x.Clasificacion == "NOTA_CREDITO_DEVOLUCION");
            int mesIni = delMes.Count(x => x.Clasificacion == "SALDO_INICIAL");
            int mesValidosOp = operativosMes.Count;

            var obsMes = new List<string>();
            obsMes.Add(string.Format("{0} mov. válidos", mesValidosOp));
            if (archivosUnicos.Count > 1) obsMes.Add(string.Format("{0} archivos", archivosUnicos.Count));
            if (mesIni > 0) obsMes.Add(string.Format("Saldo inicial=${0:N2}", saldoIni));
            if (mesLiq > 0) obsMes.Add(string.Format("{0} liq. cierre", mesLiq));
            if (mesNc > 0) obsMes.Add(mesNcMonto > 0m ? string.Format("{0} NC/devol. (-${1:N2})", mesNc, mesNcMonto) : string.Format("{0} NC/devol.", mesNc));
            if (cntDuplicadosOmitidos > 0) obsMes.Add(string.Format("{0} dup. omitido(s)", cntDuplicadosOmitidos));
            if (cntEnRevision > 0) obsMes.Add(string.Format("{0} en revisión", cntEnRevision));
            if (tipoMayor != TipoMayorContable.RetencionesIva) obsMes.Add("No suma a retenciones IVA");

            return new ArrastreCuentaMayorDto
            {
                OrdenId = ordenId,
                Anio = anio,
                Mes = mes,
                TipoMayor = tipoMayor ?? "",
                CodigoCuenta = codigoCuenta ?? "S/C",
                NombreCuenta = nombreCuenta ?? "",
                SaldoInicial = saldoIni,
                Debitos = mesDeb,
                Creditos = mesCred,
                SaldoFinal = saldoFin,
                ArchivoOrigen = archivosConcat,
                UsuarioCarga = usuarioId,
                FechaCarga = DateTime.Now,
                Observaciones = string.Join("; ", obsMes)
            };
        }

        public static ArrastreMayorMovimientoClasificadoDto ClasificarMovimientoMayor(
            string codCuenta,
            string tipoMayorCuenta,
            string concepto,
            decimal debe,
            decimal haber,
            decimal saldoPosterior,
            bool esInicioCuenta)
        {
            string c = (concepto ?? "").Trim().ToUpperInvariant()
                .Replace('Á', 'A').Replace('É', 'E').Replace('Í', 'I').Replace('Ó', 'O').Replace('Ú', 'U');
            string cod = (codCuenta ?? "").Trim().ToUpperInvariant();

            var dto = new ArrastreMayorMovimientoClasificadoDto
            {
                Concepto = concepto ?? "",
                Debito = debe,
                Credito = haber,
                SaldoPosterior = saldoPosterior,
                IncluidoEnRetencionesIva = false
            };

            if (c.Contains("SALDO ANTERIOR") || c.Contains("SALDO INICIAL") || c.Contains("SALDOS INICIALES") ||
                (esInicioCuenta && c.Contains("APERTURA")))
            {
                dto.Clasificacion = "SALDO_INICIAL";
                dto.Motivo = "Saldo de apertura/arrastre inicial; no corresponde a retenciones del período mensual.";
                return dto;
            }

            bool esConceptoLiquidacion = c.Contains("LIQUIDACION") && (c.Contains("IVA") || Regex.IsMatch(c, @"\b(ENERO|FEBRERO|MARZO|ABRIL|MAYO|JUNIO|JULIO|AGOSTO|SEPTIEMBRE|OCTUBRE|NOVIEMBRE|DICIEMBRE)\b"));
            bool esConceptoCierreContable = (c.StartsWith("CIERRE ") || c.Contains("CIERRE IMP") || c.Contains("CIERRE CONTABLE") || Regex.IsMatch(c, @"\bCIERRE\b.*\b(20\d{2}|19\d{2}|S\.I\.|IMP|MES|ENERO|FEBRERO|MARZO|ABRIL|MAYO|JUNIO|JULIO|AGOSTO|SEPTIEMBRE|OCTUBRE|NOVIEMBRE|DICIEMBRE)\b"))
                && !c.Contains("INGRESOS A CAJA");
            if ((esConceptoLiquidacion && ((haber > 0m && debe == 0m) || (tipoMayorCuenta == TipoMayorContable.IvaVentas && debe > 0m && haber == 0m) || Math.Abs(saldoPosterior) < 0.01m)) || esConceptoCierreContable)
            {
                dto.Clasificacion = "LIQUIDACION_MENSUAL";
                dto.Motivo = esConceptoCierreContable && !esConceptoLiquidacion
                    ? "Asiento de cierre contable; conservado en auditoría y excluido de retenciones para evitar doble contabilización."
                    : "Asiento mensual de liquidación/cierre de IVA; conservado en auditoría y excluido de retenciones para evitar doble contabilización.";
                return dto;
            }

            if (cod == "2.1.4.2.003" || cod.StartsWith("2.1.4.2."))
            {
                dto.Clasificacion = "RETENCION_PRACTICADA";
                dto.Motivo = "Retención de IVA practicada por la empresa (pasivo); no es retención recibida recuperable.";
                return dto;
            }

            if (cod.StartsWith("5.") || tipoMayorCuenta == "IGNORAR")
            {
                dto.Clasificacion = "GASTO_IVA_NO_CREDITO";
                dto.Motivo = "Cuenta de gasto / no recuperable; excluida del cálculo de retenciones de IVA.";
                return dto;
            }

            if (tipoMayorCuenta == TipoMayorContable.RetencionesIva)
            {
                if (debe > 0m && haber == 0m)
                {
                    dto.Clasificacion = "RETENCION_IVA_RECIBIDA";
                    dto.IncluidoEnRetencionesIva = true;
                    dto.Motivo = "Débito en cuenta de retenciones de IVA recibidas; incluido como sustento contable.";
                    return dto;
                }
                if (haber > 0m)
                {
                    dto.Clasificacion = "AJUSTE_APLICACION_SRI";
                    dto.Motivo = "Aplicación/ajuste o devolución SRI en haber; no suma como nueva retención recibida.";
                    return dto;
                }
            }

            if (tipoMayorCuenta == TipoMayorContable.IvaCompras)
            {
                if (haber > 0m && debe == 0m)
                {
                    dto.Clasificacion = "NOTA_CREDITO_DEVOLUCION";
                    dto.Motivo = "Nota de crédito o devolución en IVA en compras; conservada con su naturaleza y excluida de retenciones de IVA.";
                    return dto;
                }
                if (debe > 0m)
                {
                    dto.Clasificacion = "COMPRA_IVA";
                    dto.Motivo = "Movimiento de IVA en compras; no corresponde a retenciones de IVA recibidas.";
                    return dto;
                }
            }

            if (tipoMayorCuenta == TipoMayorContable.IvaVentas)
            {
                if (debe > 0m && haber == 0m)
                {
                    dto.Clasificacion = "NOTA_CREDITO_DEVOLUCION";
                    dto.Motivo = "Nota de crédito / devolución sobre IVA en ventas; excluida de retenciones de IVA.";
                    return dto;
                }
                if (haber > 0m)
                {
                    dto.Clasificacion = "VENTA_IVA";
                    dto.Motivo = "IVA generado en ventas (pasivo); cuenta separada de retenciones recibidas.";
                    return dto;
                }
            }

            dto.Clasificacion = "NO_IDENTIFICADO";
            dto.Motivo = "Movimiento sin clasificación contable concluyente para retenciones de IVA; requiere revisión del asesor.";
            return dto;
        }

        #region Utilitarios de Lectura Multiformato (BIFF8, HTML Table, XML Spreadsheet, PDF Text)

        private static string[] ParsearLineaCsv(string linea, char delimitador)
        {
            var celdas = new List<string>();
            bool dentroComillas = false;
            var actual = new StringBuilder();

            for (int i = 0; i < linea.Length; i++)
            {
                char c = linea[i];
                if (c == '"')
                {
                    if (dentroComillas && i + 1 < linea.Length && linea[i + 1] == '"')
                    {
                        actual.Append('"');
                        i++;
                    }
                    else
                    {
                        dentroComillas = !dentroComillas;
                    }
                }
                else if (c == delimitador && !dentroComillas)
                {
                    celdas.Add(actual.ToString().Trim());
                    actual.Clear();
                }
                else
                {
                    actual.Append(c);
                }
            }
            celdas.Add(actual.ToString().Trim());
            return celdas.ToArray();
        }

        private static List<string[]> ParsearHtmlTabla(string html)
        {
            var filas = new List<string[]>();
            if (string.IsNullOrWhiteSpace(html)) return filas;

            var trMatches = Regex.Matches(html, @"<tr[^>]*>(.*?)</tr>", RegexOptions.Singleline | RegexOptions.IgnoreCase);
            foreach (Match tr in trMatches)
            {
                var tdMatches = Regex.Matches(tr.Groups[1].Value, @"<(?:td|th)[^>]*>(.*?)</(?:td|th)>", RegexOptions.Singleline | RegexOptions.IgnoreCase);
                var celdas = new List<string>();
                foreach (Match td in tdMatches)
                {
                    string raw = td.Groups[1].Value;
                    string limpio = Regex.Replace(raw, @"<[^>]+>", " ");
                    limpio = System.Net.WebUtility.HtmlDecode(limpio).Trim();
                    limpio = Regex.Replace(limpio, @"\s+", " ");
                    celdas.Add(limpio);
                }
                if (celdas.Count > 0) filas.Add(celdas.ToArray());
            }
            return filas;
        }

        private static Dictionary<string, List<string[]>> ParsearXmlSpreadsheet(string xml)
        {
            var resultado = new Dictionary<string, List<string[]>>();
            if (string.IsNullOrWhiteSpace(xml)) return resultado;

            try
            {
                var doc = AspxMvc.Clases.XmlLecturaSegura.CargarXDocumentSeguro(xml);
                XNamespace ss = "urn:schemas-microsoft-com:office:spreadsheet";

                var worksheets = doc.Descendants(ss + "Worksheet").ToList();
                foreach (var ws in worksheets)
                {
                    var nameAttr = ws.Attribute(ss + "Name");
                    string wsName = nameAttr != null ? nameAttr.Value : "Hoja1";

                    var filas = new List<string[]>();
                    var table = ws.Element(ss + "Table");
                    if (table == null) continue;

                    foreach (var rowElem in table.Elements(ss + "Row"))
                    {
                        var celdas = new List<string>();
                        foreach (var cellElem in rowElem.Elements(ss + "Cell"))
                        {
                            var idxAttr = cellElem.Attribute(ss + "Index");
                            int explicitIdx;
                            if (idxAttr != null && int.TryParse(idxAttr.Value, out explicitIdx))
                            {
                                while (celdas.Count < explicitIdx - 1) celdas.Add("");
                            }

                            var dataElem = cellElem.Element(ss + "Data");
                            string val = dataElem != null ? dataElem.Value : "";
                            celdas.Add((val ?? "").Trim());
                        }
                        if (celdas.Count > 0) filas.Add(celdas.ToArray());
                    }

                    resultado[wsName] = filas;
                }
            }
            catch { }

            return resultado;
        }

        private static readonly Dictionary<string, int> MesesAbrevPdf = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase)
        {
            { "ENE", 1 }, { "FEB", 2 }, { "MAR", 3 }, { "ABR", 4 }, { "MAY", 5 }, { "JUN", 6 },
            { "JUL", 7 }, { "AGO", 8 }, { "SEP", 9 }, { "SET", 9 }, { "OCT", 10 }, { "NOV", 11 }, { "DIC", 12 }
        };

        private static int DetectarAnioDocumentoPdf(IEnumerable<string> lineas)
        {
            var lst = lineas.ToList();
            foreach (var raw in lst)
            {
                string norm = Regex.Replace((raw ?? "").Replace("|", " "), @"\s+", " ").Trim();
                var mTit = Regex.Match(norm, @"(?:AUXILIAR\s*[-–—]?\s*)?LIBRO\s+MAYOR\s*(?:DE\s+|A[ÑN]O\s+)?(19\d{2}|20\d{2})\b", RegexOptions.IgnoreCase);
                if (mTit.Success && int.TryParse(mTit.Groups[1].Value, out int yTit)) return yTit;

                var mPer = Regex.Match(norm, @"(?:PERIODO|EJERCICIO|A[ÑN]O)\s*(?:FISCAL|CONTABLE)?\s*[:\-]?\s*(?:DEL\s+)?(?:[A-ZÁÉÍÓÚÑ\s]{0,20})?(19\d{2}|20\d{2})\b", RegexOptions.IgnoreCase);
                if (mPer.Success && int.TryParse(mPer.Groups[1].Value, out int yPer)) return yPer;
            }

            // Respaldo solo si existe mención explícita de mes+año en movimientos (evitar fecha de impresión junto a PAG.)
            foreach (var raw in lst)
            {
                string norm = Regex.Replace((raw ?? "").Replace("|", " "), @"\s+", " ").Trim();
                if (Regex.IsMatch(norm, @"\bPAG\.?\s*\d+", RegexOptions.IgnoreCase)) continue;
                var mMesAnio = Regex.Match(norm, @"\b(?:ENERO|FEBRERO|MARZO|ABRIL|MAYO|JUNIO|JULIO|AGOSTO|SEPTIEMBRE|OCTUBRE|NOVIEMBRE|DICIEMBRE)\s*(19\d{2}|20\d{2})\b", RegexOptions.IgnoreCase);
                if (mMesAnio.Success && int.TryParse(mMesAnio.Groups[1].Value, out int yMa)) return yMa;
            }
            return 0;
        }

        private static List<string[]> ParsearTextoPdfMayor(string textoPdf)
        {
            return ParsearTextoPdfMayor(textoPdf, out _);
        }

        private static List<string[]> ParsearTextoPdfMayor(string textoPdf, out string detalleError)
        {
            detalleError = null;
            var filas = new List<string[]>();
            if (string.IsNullOrWhiteSpace(textoPdf))
            {
                detalleError = "El PDF digital no contiene texto legible.";
                return filas;
            }

            // Si proviene de ExtraerLineasMayorDesdePdf, contiene saltos de línea reales por fila
            if (textoPdf.IndexOf('\n') >= 0)
            {
                var lineas = textoPdf.Split(new[] { "\r\n", "\n" }, StringSplitOptions.RemoveEmptyEntries);
                filas.Add(new[] { "Fecha", "Asiento", "Referencia", "Descripción", "DEBE", "HABER", "Saldo", "CodigoCuenta", "NombreCuenta" });

                int anioDocumento = DetectarAnioDocumentoPdf(lineas);
                string codCuentaActual = "";
                string nomCuentaActual = "";
                decimal saldoPrevio = 0m;
                bool tieneSaldoPrevio = false;
                bool vioFechasAbreviadasSinAnio = false;

                var regexFechaAsiento = new Regex(@"^(\d{2}[/-]\d{2}[/-]\d{4})\s*([A-Z]\d+)?\s*(.*)$", RegexOptions.IgnoreCase);
                var regexFechaMesAbrev = new Regex(@"^(ENE|FEB|MAR|ABR|MAY|JUN|JUL|AGO|SEP|SET|OCT|NOV|DIC)\s+(\d{1,2})(?:\s+(19\d{2}|20\d{2}))?(?:\s+(.*))?$", RegexOptions.IgnoreCase);
                var regexCodigoNombrePipe = new Regex(@"^(\d+(?:\.\d+){1,6})\s*\|\s*(.+)$");
                var regexCodigoNombreEsp = new Regex(@"^(\d+(?:\.\d+){1,6})\s+([A-Za-zÁÉÍÓÚÑáéíóúñ].+)$");
                var regexCuentaDesde = new Regex(@"Cuenta\s+Desde:\s*\|\s*(\d+(?:\.\d+){1,6})", RegexOptions.IgnoreCase);
                var regexMonto = new Regex(@"^-?\$?(?:\d{1,3}(?:\.\d{3})*|\d+),\d{2}$|^-?\$?(?:\d{1,3}(?:,\d{3})*|\d+)\.\d{2}$");

                foreach (var rawLinea in lineas)
                {
                    string linea = (rawLinea ?? "").Trim();
                    if (string.IsNullOrEmpty(linea)) continue;

                    string lineaSinPipes = Regex.Replace(linea.Replace("|", " "), @"\s+", " ").Trim();
                    string compactaSinEsp = Regex.Replace(lineaSinPipes, @"\s+", "").ToUpperInvariant();

                    // Ignorar encabezados de página, cabeceras de columnas y filas SUMAN / TOTALES
                    if (compactaSinEsp.StartsWith("SUMAN") || compactaSinEsp.StartsWith("TOTAL") ||
                        compactaSinEsp.StartsWith("SUBTOTAL") ||
                        (compactaSinEsp.Contains("FECHA") && compactaSinEsp.Contains("DEBITO") && compactaSinEsp.Contains("CREDITO")) ||
                        (compactaSinEsp.Contains("FECHA") && compactaSinEsp.Contains("DEBE") && compactaSinEsp.Contains("HABER")))
                    {
                        continue;
                    }

                    var mCtaDesde = regexCuentaDesde.Match(linea);
                    if (mCtaDesde.Success)
                    {
                        string nuevoCod = mCtaDesde.Groups[1].Value.Trim();
                        if (!string.Equals(nuevoCod, codCuentaActual, StringComparison.OrdinalIgnoreCase))
                        {
                            codCuentaActual = nuevoCod;
                            saldoPrevio = 0m;
                            tieneSaldoPrevio = false;
                        }
                        continue;
                    }

                    var mCodNom = regexCodigoNombrePipe.Match(linea);
                    if (!mCodNom.Success && linea.IndexOf('|') < 0)
                        mCodNom = regexCodigoNombreEsp.Match(lineaSinPipes);
                    if (mCodNom.Success)
                    {
                        string nuevoCod = mCodNom.Groups[1].Value.Trim();
                        string nuevoNom = mCodNom.Groups[2].Value.Replace("|", " ").Trim();
                        if (!Regex.IsMatch(nuevoNom, @"^[0-9,\.\-\s]+$") &&
                            !Regex.IsMatch(nuevoNom, @"^PAG\.?\s*\d+", RegexOptions.IgnoreCase))
                        {
                            if (!string.Equals(nuevoCod, codCuentaActual, StringComparison.OrdinalIgnoreCase))
                            {
                                saldoPrevio = 0m;
                                tieneSaldoPrevio = false;
                            }
                            codCuentaActual = nuevoCod;
                            nomCuentaActual = Regex.Replace(nuevoNom, @"\s+", " ").Trim();
                            continue;
                        }
                    }

                    // Detectar línea de Saldo Inicial sin fecha (ej. "Saldo Inicial | 0.00")
                    if (lineaSinPipes.ToUpperInvariant().StartsWith("SALDO INICIAL") ||
                        lineaSinPipes.ToUpperInvariant().StartsWith("SALDO ANTERIOR"))
                    {
                        var tkSal = lineaSinPipes.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                        decimal salIni = (tkSal.Length > 0 && regexMonto.IsMatch(tkSal[tkSal.Length - 1])) ? ParseDecimal(tkSal[tkSal.Length - 1]) : 0m;
                        saldoPrevio = salIni;
                        tieneSaldoPrevio = true;
                        if (anioDocumento > 0)
                        {
                            filas.Add(new[] { "01/01/" + anioDocumento, "", "", "SALDO INICIAL", "0", "0", salIni.ToString(CultureInfo.InvariantCulture), codCuentaActual, nomCuentaActual });
                        }
                        continue;
                    }

                    // Descomponer fila respetando pipes '|' y extrayendo también múltiples tokens separados por espacios en cada bloque
                    var rawPartes = linea.Split('|').Select(p => p.Trim()).Where(p => p.Length > 0).ToArray();
                    if (rawPartes.Length == 0) continue;

                    string fechaTxt = "";
                    string asientoTxt = "";
                    string restoPrimeraParte = "";

                    var mFecha = regexFechaAsiento.Match(rawPartes[0]);
                    if (mFecha.Success)
                    {
                        fechaTxt = mFecha.Groups[1].Value;
                        asientoTxt = mFecha.Groups[2].Success ? mFecha.Groups[2].Value : "";
                        restoPrimeraParte = mFecha.Groups[3].Success ? mFecha.Groups[3].Value.Trim() : "";
                    }
                    else
                    {
                        var mFechaAbr = regexFechaMesAbrev.Match(rawPartes[0]);
                        if (!mFechaAbr.Success) continue;

                        string mesAbrev = mFechaAbr.Groups[1].Value.ToUpperInvariant();
                        int diaMov = int.Parse(mFechaAbr.Groups[2].Value);
                        int anioMov = mFechaAbr.Groups[3].Success ? int.Parse(mFechaAbr.Groups[3].Value) : anioDocumento;
                        if (anioMov <= 0)
                        {
                            vioFechasAbreviadasSinAnio = true;
                            continue;
                        }
                        int mesMov = MesesAbrevPdf[mesAbrev];
                        if (diaMov < 1 || diaMov > 31) continue;
                        fechaTxt = string.Format("{0:D2}/{1:D2}/{2}", diaMov, mesMov, anioMov);
                        restoPrimeraParte = mFechaAbr.Groups[4].Success ? mFechaAbr.Groups[4].Value.Trim() : "";
                    }

                    // Reconstruir lista de segmentos posteriores a la fecha (expandiendo montos finales si vienen con espacio sin '|')
                    var segmentos = new List<string>();
                    if (!string.IsNullOrEmpty(restoPrimeraParte))
                        segmentos.Add(restoPrimeraParte);
                    for (int pi = 1; pi < rawPartes.Length; pi++)
                        segmentos.Add(rawPartes[pi]);

                    var tokensExpandidos = new List<string>();
                    for (int si = 0; si < segmentos.Count; si++)
                    {
                        string seg = segmentos[si];
                        var palabras = seg.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                        if (palabras.Length > 1 && regexMonto.IsMatch(palabras[palabras.Length - 1]))
                        {
                            // Separar posibles múltiples montos pegados al final del segmento
                            var montosFinales = new List<string>();
                            int cut = palabras.Length - 1;
                            while (cut >= 0 && regexMonto.IsMatch(palabras[cut]))
                            {
                                montosFinales.Insert(0, palabras[cut]);
                                cut--;
                            }
                            if (cut >= 0)
                                tokensExpandidos.Add(string.Join(" ", palabras.Take(cut + 1)));
                            tokensExpandidos.AddRange(montosFinales);
                        }
                        else
                        {
                            tokensExpandidos.Add(seg);
                        }
                    }

                    string lineaUpper = lineaSinPipes.ToUpperInvariant();
                    if (lineaUpper.Contains("SALDO ANTERIOR") || lineaUpper.Contains("SALDO INICIAL"))
                    {
                        decimal salIni = (tokensExpandidos.Count > 0 && regexMonto.IsMatch(tokensExpandidos.Last())) ? ParseDecimal(tokensExpandidos.Last()) : 0m;
                        saldoPrevio = salIni;
                        tieneSaldoPrevio = true;
                        filas.Add(new[] { fechaTxt, asientoTxt, "", "SALDO ANTERIOR", "0", "0", salIni.ToString(CultureInfo.InvariantCulture), codCuentaActual, nomCuentaActual });
                        continue;
                    }

                    var montos = new List<decimal>();
                    int idxFinConcepto = tokensExpandidos.Count - 1;
                    while (idxFinConcepto >= 0 && regexMonto.IsMatch(tokensExpandidos[idxFinConcepto]))
                    {
                        montos.Insert(0, ParseDecimal(tokensExpandidos[idxFinConcepto]));
                        idxFinConcepto--;
                    }
                    if (montos.Count == 0) continue;

                    string refTxt = "";
                    string descTxt = "";
                    if (idxFinConcepto >= 0)
                    {
                        var restosTexto = tokensExpandidos.Take(idxFinConcepto + 1).Where(x => !string.IsNullOrWhiteSpace(x)).ToList();
                        if (restosTexto.Count >= 2)
                        {
                            if (string.IsNullOrEmpty(asientoTxt))
                            {
                                asientoTxt = restosTexto[0];
                                if (restosTexto.Count >= 3)
                                {
                                    refTxt = restosTexto[1];
                                    descTxt = string.Join(" ", restosTexto.Skip(2));
                                }
                                else
                                {
                                    descTxt = restosTexto[1];
                                }
                            }
                            else
                            {
                                refTxt = restosTexto[0];
                                descTxt = string.Join(" ", restosTexto.Skip(1));
                            }
                        }
                        else if (restosTexto.Count == 1)
                        {
                            // En formato sin pipe entre DOCUMENTO y DETALLE (ej. "AJU 220001 AJUSTE IVA..."), extraer documento inicial
                            var mDocDet = Regex.Match(restosTexto[0], @"^([A-Z/]{2,5}\s+[A-Z0-9\-]{4,14})\s+(.+)$", RegexOptions.IgnoreCase);
                            if (mDocDet.Success && string.IsNullOrEmpty(asientoTxt))
                            {
                                asientoTxt = mDocDet.Groups[1].Value.Trim();
                                descTxt = mDocDet.Groups[2].Value.Trim();
                            }
                            else
                            {
                                descTxt = restosTexto[0];
                            }
                        }
                    }

                    decimal debe = 0m, haber = 0m, saldo = 0m;
                    if (montos.Count >= 3)
                    {
                        debe = montos[montos.Count - 3];
                        haber = montos[montos.Count - 2];
                        saldo = montos[montos.Count - 1];
                        saldoPrevio = saldo;
                        tieneSaldoPrevio = true;
                    }
                    else if (montos.Count == 2)
                    {
                        decimal importe = montos[0];
                        saldo = montos[1];

                        if (!tieneSaldoPrevio)
                        {
                            if (Math.Abs(saldo + importe) <= 0.02m && importe > 0m)
                                haber = importe;
                            else
                                debe = importe;
                            tieneSaldoPrevio = true;
                        }
                        else
                        {
                            decimal diffDebe = Math.Abs((saldoPrevio + importe) - saldo);
                            decimal diffHaber = Math.Abs((saldoPrevio - importe) - saldo);
                            if (diffHaber < diffDebe && diffHaber <= 0.05m)
                                haber = importe;
                            else if (diffDebe <= 0.05m)
                                debe = importe;
                            else if (diffHaber <= diffDebe)
                                haber = importe;
                            else
                                debe = importe;
                        }
                        saldoPrevio = saldo;
                    }
                    else
                    {
                        debe = montos[0];
                        saldo = tieneSaldoPrevio ? (saldoPrevio + debe) : debe;
                        saldoPrevio = saldo;
                        tieneSaldoPrevio = true;
                    }

                    filas.Add(new[]
                    {
                        fechaTxt,
                        asientoTxt,
                        refTxt,
                        descTxt,
                        debe.ToString(CultureInfo.InvariantCulture),
                        haber.ToString(CultureInfo.InvariantCulture),
                        saldo.ToString(CultureInfo.InvariantCulture),
                        codCuentaActual,
                        nomCuentaActual
                    });
                }

                if (filas.Count > 1) return filas;
                if (vioFechasAbreviadasSinAnio)
                {
                    detalleError = "El PDF digital contiene fechas abreviadas (ENE/FEB/etc.) pero no pudo determinarse con certeza el año fiscal en las cabeceras del documento. Verifique o cargue el archivo Excel original.";
                }
                filas.Clear();
            }

            // Fallback para PDFs de texto continuo sin estructura por líneas
            string texto = Regex.Replace(textoPdf, @"\s+", " ");
            var regexCuenta = new Regex(@"(?:CUENTA|CODIGO|CÓDIGO|CTA)[\s:]*([0-9\.\-_]{3,30})(?:\s*[-:]*\s*([^0-9\.,]+?))?(?=\s+\d{2}[/-]\d{2}[/-]\d{4}|\s*CUENTA:|$)", RegexOptions.IgnoreCase);
            var regexMov = new Regex(@"(\d{2}[/-]\d{2}[/-]\d{4})\s*([A-Z]\d+)?\s+(.+?)\s+([-\(]?[0-9\.,]+[\)]?)(?:\s+([-\(]?[0-9\.,]+[\)]?))?(?:\s+([-\(]?[0-9\.,]+[\)]?))?(?=\s+\d{2}[/-]\d{2}[/-]\d{4}|\s*CUENTA:|\s*TOTAL|$)", RegexOptions.IgnoreCase);

            string codActual = "";
            string nomActual = "";
            decimal salPrev = 0m;
            bool tieneSalPrev = false;

            int pos = 0;
            while (pos < texto.Length)
            {
                var matchCta = regexCuenta.Match(texto, pos);
                var matchMov = regexMov.Match(texto, pos);

                if (!matchCta.Success && !matchMov.Success) break;

                if (matchCta.Success && (!matchMov.Success || matchCta.Index <= matchMov.Index))
                {
                    codActual = matchCta.Groups[1].Value.Trim();
                    nomActual = matchCta.Groups[2].Success ? matchCta.Groups[2].Value.Trim() : "";
                    salPrev = 0m;
                    tieneSalPrev = false;
                    filas.Add(new[] { "CUENTA: " + codActual + " - " + nomActual });
                    pos = matchCta.Index + matchCta.Length;
                }
                else if (matchMov.Success)
                {
                    string f = matchMov.Groups[1].Value;
                    string det = matchMov.Groups[3].Value.Trim();
                    string m1 = matchMov.Groups[4].Value.Trim();
                    string m2 = matchMov.Groups[5].Success ? matchMov.Groups[5].Value.Trim() : "";
                    string m3 = matchMov.Groups[6].Success ? matchMov.Groups[6].Value.Trim() : "";

                    string debe = "0", haber = "0", saldo = "0";
                    if (!string.IsNullOrEmpty(m3))
                    {
                        debe = m1; haber = m2; saldo = m3;
                        salPrev = ParseDecimal(saldo);
                        tieneSalPrev = true;
                    }
                    else if (!string.IsNullOrEmpty(m2))
                    {
                        decimal imp = ParseDecimal(m1);
                        decimal sal = ParseDecimal(m2);
                        saldo = m2;
                        if (tieneSalPrev && Math.Abs((salPrev - imp) - sal) <= 0.05m && Math.Abs((salPrev - imp) - sal) < Math.Abs((salPrev + imp) - sal))
                            haber = m1;
                        else
                            debe = m1;
                        salPrev = sal;
                        tieneSalPrev = true;
                    }
                    else
                    {
                        debe = m1;
                    }

                    filas.Add(new[] { f, det, debe, haber, saldo, codActual, nomActual });
                    pos = matchMov.Index + matchMov.Length;
                }
            }

            return filas;
        }

        private static Dictionary<string, List<string[]>> ParsearBiff8Completo(byte[] fileBytes, out List<string> nombresHojas)
        {
            nombresHojas = new List<string>();
            var resultado = new Dictionary<string, List<string[]>>();

            if (fileBytes == null || fileBytes.Length < 512) return resultado;

            byte[] wbBytes = ExtraerStreamOle2(fileBytes, "Workbook") ?? ExtraerStreamOle2(fileBytes, "Book");
            if (wbBytes == null || wbBytes.Length == 0) return resultado;

            var sst = new List<string>();
            var hojas = new List<Tuple<string, uint>>();

            int offset = 0;
            while (offset + 4 <= wbBytes.Length)
            {
                ushort recType = BitConverter.ToUInt16(wbBytes, offset);
                ushort recLen = BitConverter.ToUInt16(wbBytes, offset + 2);
                offset += 4;
                if (offset + recLen > wbBytes.Length) break;

                if (recType == 0x00FC) // SST (+ CONTINUE 0x003C)
                {
                    var sstSegments = new List<Tuple<int, int>> { Tuple.Create(offset, (int)recLen) };
                    while (offset + recLen + 4 <= wbBytes.Length)
                    {
                        ushort nextType = BitConverter.ToUInt16(wbBytes, offset + recLen);
                        if (nextType != 0x003C) break;
                        ushort contLen = BitConverter.ToUInt16(wbBytes, offset + recLen + 2);
                        offset += recLen + 4;
                        recLen = contLen;
                        if (offset + recLen > wbBytes.Length) break;
                        sstSegments.Add(Tuple.Create(offset, (int)recLen));
                    }
                    ParsearSst(wbBytes, sstSegments, sst);
                }
                else if (recType == 0x0085 && recLen >= 8) // BOUNDSHEET
                {
                    uint bofOffset = BitConverter.ToUInt32(wbBytes, offset);
                    byte nameLen = wbBytes[offset + 6];
                    byte flags = wbBytes[offset + 7];
                    string sheetName = (flags & 1) == 0
                        ? Encoding.Default.GetString(wbBytes, offset + 8, nameLen)
                        : Encoding.Unicode.GetString(wbBytes, offset + 8, nameLen * 2);
                    hojas.Add(Tuple.Create(sheetName, bofOffset));
                    nombresHojas.Add(sheetName);
                }

                offset += recLen;
            }

            foreach (var h in hojas)
            {
                var celdas = new Dictionary<int, Dictionary<int, string>>();
                int cur = (int)h.Item2;
                bool enHoja = false;

                while (cur + 4 <= wbBytes.Length)
                {
                    ushort rType = BitConverter.ToUInt16(wbBytes, cur);
                    ushort rLen = BitConverter.ToUInt16(wbBytes, cur + 2);
                    cur += 4;
                    if (cur + rLen > wbBytes.Length) break;

                    if (rType == 0x0809) // BOF
                    {
                        enHoja = true;
                    }
                    else if (rType == 0x000A) // EOF
                    {
                        if (enHoja) break;
                    }
                    else if (enHoja)
                    {
                        if (rType == 0x00FD && rLen >= 10) // LABELSST
                        {
                            ushort row = BitConverter.ToUInt16(wbBytes, cur);
                            ushort col = BitConverter.ToUInt16(wbBytes, cur + 2);
                            uint sstIdx = BitConverter.ToUInt32(wbBytes, cur + 6);
                            string txt = (sstIdx < sst.Count) ? sst[(int)sstIdx] : "";
                            SetCeldaBiff8(celdas, row, col, txt);
                        }
                        else if (rType == 0x0204 && rLen >= 8) // LABEL
                        {
                            ushort row = BitConverter.ToUInt16(wbBytes, cur);
                            ushort col = BitConverter.ToUInt16(wbBytes, cur + 2);
                            ushort strLen = BitConverter.ToUInt16(wbBytes, cur + 6);
                            byte flag = (rLen > 8) ? wbBytes[cur + 8] : (byte)0;
                            string txt = (flag & 1) == 0
                                ? Encoding.Default.GetString(wbBytes, cur + 9, Math.Min((int)strLen, rLen - 9))
                                : Encoding.Unicode.GetString(wbBytes, cur + 9, Math.Min((int)strLen * 2, rLen - 9));
                            SetCeldaBiff8(celdas, row, col, txt);
                        }
                        else if (rType == 0x0203 && rLen >= 14) // NUMBER
                        {
                            ushort row = BitConverter.ToUInt16(wbBytes, cur);
                            ushort col = BitConverter.ToUInt16(wbBytes, cur + 2);
                            double val = BitConverter.ToDouble(wbBytes, cur + 6);
                            SetCeldaBiff8(celdas, row, col, FormatearValorNumericoBiff8(val));
                        }
                        else if (rType == 0x027E && rLen >= 10) // RK
                        {
                            ushort row = BitConverter.ToUInt16(wbBytes, cur);
                            ushort col = BitConverter.ToUInt16(wbBytes, cur + 2);
                            uint rk = BitConverter.ToUInt32(wbBytes, cur + 6);
                            double val = DecodeRkBiff8(rk);
                            SetCeldaBiff8(celdas, row, col, FormatearValorNumericoBiff8(val));
                        }
                        else if (rType == 0x00BD && rLen >= 6) // MULRK
                        {
                            ushort row = BitConverter.ToUInt16(wbBytes, cur);
                            ushort firstCol = BitConverter.ToUInt16(wbBytes, cur + 2);
                            int numRk = (rLen - 6) / 6;
                            for (int i = 0; i < numRk; i++)
                            {
                                uint rk = BitConverter.ToUInt32(wbBytes, cur + 6 + (i * 6));
                                double val = DecodeRkBiff8(rk);
                                SetCeldaBiff8(celdas, row, firstCol + i, FormatearValorNumericoBiff8(val));
                            }
                        }
                    }

                    cur += rLen;
                }

                var matrizHoja = new List<string[]>();
                if (celdas.Count > 0)
                {
                    int maxRow = celdas.Keys.Max();
                    int maxCol = celdas.Values.Max(r => r.Keys.Count > 0 ? r.Keys.Max() : 0);

                    for (int r = 0; r <= maxRow; r++)
                    {
                        var fila = new string[maxCol + 1];
                        if (celdas.ContainsKey(r))
                        {
                            foreach (var kvp in celdas[r]) fila[kvp.Key] = kvp.Value ?? "";
                        }
                        for (int c = 0; c <= maxCol; c++) if (fila[c] == null) fila[c] = "";
                        matrizHoja.Add(fila);
                    }
                }

                resultado[h.Item1] = matrizHoja;
            }

            return resultado;
        }

        private static void SetCeldaBiff8(Dictionary<int, Dictionary<int, string>> celdas, int row, int col, string val)
        {
            if (!celdas.ContainsKey(row)) celdas[row] = new Dictionary<int, string>();
            celdas[row][col] = val ?? "";
        }

        private static string FormatearValorNumericoBiff8(double val)
        {
            if (val >= 36526 && val <= 50000 && Math.Abs(val - Math.Floor(val)) < 0.0001)
            {
                try
                {
                    DateTime dt = DateTime.FromOADate(val);
                    return dt.ToString("dd/MM/yyyy");
                }
                catch { }
            }
            return val.ToString(CultureInfo.InvariantCulture);
        }

        private static double DecodeRkBiff8(uint rk)
        {
            bool isInt = (rk & 0x02) != 0;
            bool div100 = (rk & 0x01) != 0;
            double val;
            if (isInt)
            {
                int intVal = (int)(rk >> 2);
                if ((rk & 0x80000000) != 0) intVal |= unchecked((int)0xC0000000);
                val = intVal;
            }
            else
            {
                long rawBits = ((long)(rk & 0xFFFFFFFC)) << 32;
                val = BitConverter.Int64BitsToDouble(rawBits);
            }
            if (div100) val /= 100.0;
            return val;
        }

        private static void ParsearSst(byte[] bytes, List<Tuple<int, int>> segments, List<string> sst)
        {
            if (segments == null || segments.Count == 0) return;
            int segIdx = 0;
            int cur = segments[0].Item1;
            int end = cur + segments[0].Item2;
            if (end - cur < 8) return;

            int uniqueStr = BitConverter.ToInt32(bytes, cur + 4);
            cur += 8;

            Func<bool> asegurarSegmento = () =>
            {
                while (cur >= end)
                {
                    segIdx++;
                    if (segIdx >= segments.Count) return false;
                    cur = segments[segIdx].Item1;
                    end = cur + segments[segIdx].Item2;
                }
                return true;
            };

            Func<int, byte[]> leerBytes = count =>
            {
                var buf = new byte[count];
                int pos = 0;
                while (pos < count)
                {
                    if (!asegurarSegmento()) return null;
                    int take = Math.Min(count - pos, end - cur);
                    Buffer.BlockCopy(bytes, cur, buf, pos, take);
                    cur += take;
                    pos += take;
                }
                return buf;
            };

            for (int i = 0; i < uniqueStr; i++)
            {
                byte[] hdr = leerBytes(3);
                if (hdr == null) break;
                ushort charCount = BitConverter.ToUInt16(hdr, 0);
                byte flags = hdr[2];

                bool isUnicode = (flags & 0x01) != 0;
                bool hasRichText = (flags & 0x08) != 0;
                bool hasExt = (flags & 0x04) != 0;

                ushort rtRuns = 0;
                if (hasRichText)
                {
                    byte[] rtBuf = leerBytes(2);
                    if (rtBuf == null) break;
                    rtRuns = BitConverter.ToUInt16(rtBuf, 0);
                }

                int extLen = 0;
                if (hasExt)
                {
                    byte[] extBuf = leerBytes(4);
                    if (extBuf == null) break;
                    extLen = BitConverter.ToInt32(extBuf, 0);
                }

                var sbStr = new StringBuilder(charCount);
                int charsRemaining = charCount;
                while (charsRemaining > 0)
                {
                    if (cur >= end)
                    {
                        if (!asegurarSegmento()) break;
                        // En BIFF8, todo CONTINUE que continúa una cadena inicia con 1 byte grbit
                        byte contFlags = bytes[cur++];
                        isUnicode = (contFlags & 0x01) != 0;
                    }
                    int bpc = isUnicode ? 2 : 1;
                    int availChars = (end - cur) / bpc;
                    if (availChars <= 0)
                    {
                        cur = end;
                        continue;
                    }
                    int takeChars = Math.Min(charsRemaining, availChars);
                    int takeBytes = takeChars * bpc;
                    sbStr.Append(isUnicode
                        ? Encoding.Unicode.GetString(bytes, cur, takeBytes)
                        : Encoding.Default.GetString(bytes, cur, takeBytes));
                    cur += takeBytes;
                    charsRemaining -= takeChars;
                }

                sst.Add(sbStr.ToString());

                int skipBytes = (rtRuns * 4) + extLen;
                while (skipBytes > 0)
                {
                    if (!asegurarSegmento()) break;
                    int skip = Math.Min(skipBytes, end - cur);
                    cur += skip;
                    skipBytes -= skip;
                }
            }
        }

        private static byte[] ExtraerStreamOle2(byte[] bytes, string targetName)
        {
            if (bytes == null || bytes.Length < 512) return null;
            ushort sectorShift = BitConverter.ToUInt16(bytes, 30);
            int sectorSize = 1 << sectorShift;
            int numFatSectors = BitConverter.ToInt32(bytes, 44);
            int firstDirSector = BitConverter.ToInt32(bytes, 48);

            var fatSectors = new List<int>();
            for (int i = 0; i < Math.Min(109, numFatSectors); i++)
            {
                int sec = BitConverter.ToInt32(bytes, 76 + (i * 4));
                if (sec >= 0) fatSectors.Add(sec);
            }

            int intsPerSector = sectorSize / 4;
            var fat = new List<int>();
            foreach (var sec in fatSectors)
            {
                int secOffset = 512 + (sec * sectorSize);
                if (secOffset + sectorSize > bytes.Length) break;
                for (int j = 0; j < intsPerSector; j++)
                {
                    fat.Add(BitConverter.ToInt32(bytes, secOffset + (j * 4)));
                }
            }

            var dirBytes = new List<byte>();
            int curDirSec = firstDirSector;
            while (curDirSec >= 0 && curDirSec < fat.Count && curDirSec != -2)
            {
                int secOffset = 512 + (curDirSec * sectorSize);
                if (secOffset + sectorSize > bytes.Length) break;
                byte[] chunk = new byte[sectorSize];
                Array.Copy(bytes, secOffset, chunk, 0, sectorSize);
                dirBytes.AddRange(chunk);
                curDirSec = fat[curDirSec];
            }

            int numEntries = dirBytes.Count / 128;
            for (int e = 0; e < numEntries; e++)
            {
                int eOffset = e * 128;
                ushort nameLen = BitConverter.ToUInt16(dirBytes.ToArray(), eOffset + 64);
                if (nameLen < 2) continue;

                string entryName = Encoding.Unicode.GetString(dirBytes.ToArray(), eOffset, Math.Min(64, nameLen - 2)).TrimEnd('\0');
                if (string.Equals(entryName, targetName, StringComparison.OrdinalIgnoreCase))
                {
                    int startSec = BitConverter.ToInt32(dirBytes.ToArray(), eOffset + 116);
                    long streamLen = BitConverter.ToInt64(dirBytes.ToArray(), eOffset + 120);

                    var streamBytes = new List<byte>();
                    int curStreamSec = startSec;
                    while (curStreamSec >= 0 && curStreamSec < fat.Count && curStreamSec != -2 && streamBytes.Count < streamLen)
                    {
                        int secOffset = 512 + (curStreamSec * sectorSize);
                        if (secOffset + sectorSize > bytes.Length) break;
                        byte[] chunk = new byte[sectorSize];
                        Array.Copy(bytes, secOffset, chunk, 0, sectorSize);
                        streamBytes.AddRange(chunk);
                        curStreamSec = fat[curStreamSec];
                    }

                    if (streamBytes.Count > streamLen) streamBytes.RemoveRange((int)streamLen, (int)(streamBytes.Count - streamLen));
                    return streamBytes.ToArray();
                }
            }

            return null;
        }

        #endregion

        /// <summary>
        /// Método de compatibilidad que extrae y consolida todos los mayores de todas las cuentas detectadas en el archivo.
        /// </summary>
        public List<ArrastreCuentaMayorDto> ExtraerMayorContableDesdeExcel(
            Stream stream, 
            string tipoMayorManual, 
            string codigoCuentaManual, 
            string nombreCuentaManual, 
            int ordenId, 
            int usuarioId, 
            string nombreArchivo)
        {
            var preview = GenerarVistaPreviaMayor(stream, nombreArchivo, ordenId, usuarioId, tipoMayorManual, codigoCuentaManual, nombreCuentaManual, null);
            var lista = new List<ArrastreCuentaMayorDto>();

            if (preview != null && preview.CuentasDetectadas != null)
            {
                foreach (var cta in preview.CuentasDetectadas)
                {
                    if (cta.MovimientosMensuales != null)
                    {
                        lista.AddRange(cta.MovimientosMensuales);
                    }
                }
            }

            return lista;
        }
    }
}
