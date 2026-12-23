using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Web.Hosting;
using System.Xml.Linq;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Wordprocessing;
using OfficeOpenXml;

namespace AspxMvc.GestionTributaria
{
    public sealed class DatosCertificadoRentaDto
    {
        public string RazonSocial { get; set; }
        public string Ruc { get; set; }
        public string Ciudad { get; set; }
        public string Direccion { get; set; }
        public string NombreRepresentante { get; set; }
        public string CargoRepresentante { get; set; }
        public bool EsPersonaNatural { get; set; }
        public string OrigenDatos { get; set; }
        public string MensajeConsultaExterna { get; set; }
        public List<string> DatosFaltantes { get; private set; }
        public bool TieneDatosCompletos { get { return DatosFaltantes.Count == 0; } }

        public DatosCertificadoRentaDto()
        {
            DatosFaltantes = new List<string>();
        }
    }

    public sealed class ComprobanteRetencionRentaDto
    {
        public string NumeroComprobante { get; set; }
        public string NumeroAutorizacion { get; set; }
        public DateTime FechaEmision { get; set; }
        public string RucAgente { get; set; }
        public decimal BaseImponible { get; set; }
        public decimal PorcentajeRetencion { get; set; }
        public decimal ValorRetenido { get; set; }
        public string Origen { get; set; }
        public string RazonSocialAgente { get; set; }
        public string CodigoRetencion { get; set; }
    }

    /// <summary>
    /// Servicio independiente de solo lectura para generar el Certificado de Documentación (Word)
    /// y el Detalle de Comprobantes de Retención en la Fuente de IR por ejercicio (Excel),
    /// reutilizando sin modificar la información descargada por el módulo IVA.
    /// </summary>
    public static class RentaDocumentosGeneracionService
    {
        public const string PlantillaCertificadoRel = "~/baseFormato/2. CERTIFICADO DE DOCUMENTACION.docx";
        public const string PlantillaDetalleRetRel = "~/baseFormato/3. Detalle comprobantes.xlsx";

        public static DatosCertificadoRentaDto ObtenerDatosCertificadoCliente(int clienteId)
        {
            var dto = new DatosCertificadoRentaDto();
            if (clienteId <= 0)
            {
                dto.DatosFaltantes.Add("Cliente no asociado a la orden");
                return dto;
            }

            using (var cn = new SqlConnection(AnalisisDocumentalRentaService.CadenaConexion))
            using (var cmd = new SqlCommand(@"
                SELECT TOP (1)
                    ISNULL(nombreRazonSocial, ''),
                    ISNULL(numeroIdentificacion, ''),
                    ISNULL(representante, ''),
                    ISNULL(direccion, ''),
                    ISNULL(direccionOfi, ''),
                    ISNULL(personaNatural, '')
                FROM dbo.CLIENTES WITH (NOLOCK)
                WHERE codCliente = @cli", cn))
            {
                cmd.Parameters.Add("@cli", SqlDbType.Int).Value = clienteId;
                cn.Open();
                using (var rd = cmd.ExecuteReader())
                {
                    if (rd.Read())
                    {
                        dto.RazonSocial = rd.GetString(0).Trim();
                        dto.Ruc = rd.GetString(1).Trim();
                        string rep = rd.GetString(2).Trim();
                        string dir = rd.GetString(3).Trim();
                        string dirOfi = rd.GetString(4).Trim();
                        dto.EsPersonaNatural = string.Equals(rd.GetString(5).Trim(), "SI", StringComparison.OrdinalIgnoreCase);
                        dto.Direccion = !string.IsNullOrWhiteSpace(dirOfi) ? dirOfi : dir;

                        dto.NombreRepresentante = !string.IsNullOrWhiteSpace(rep)
                            ? rep
                            : string.Empty;
                        dto.CargoRepresentante = dto.EsPersonaNatural ? "Contribuyente" : "Representante Legal";
                        dto.Ciudad = ExtraerCiudadDesdeDireccion(dir, dirOfi);
                        dto.OrigenDatos = "CLIENTES";
                    }
                }
            }

            // Reutilizar el mecanismo existente de consulta por RUC del módulo IVA (solo lectura)
            if (ConsultaIdentificacionService.EsRucValido(dto.Ruc))
            {
                try
                {
                    var sriDto = ConsultaIdentificacionService.ConsultarRucSriDetallado(dto.Ruc, false);
                    if (sriDto != null && sriDto.ConsultaExitosa)
                    {
                        if (string.IsNullOrWhiteSpace(dto.RazonSocial) && !string.IsNullOrWhiteSpace(sriDto.RazonSocial))
                            dto.RazonSocial = sriDto.RazonSocial.Trim();

                        string repSri = !string.IsNullOrWhiteSpace(sriDto.RepresentanteLegalNombre)
                            ? sriDto.RepresentanteLegalNombre.Trim()
                            : (sriDto.RepresentantesLegales != null && sriDto.RepresentantesLegales.Count > 0
                                ? (sriDto.RepresentantesLegales[0].Nombre ?? string.Empty).Trim()
                                : string.Empty);
                        if (string.IsNullOrWhiteSpace(dto.NombreRepresentante) && !string.IsNullOrWhiteSpace(repSri))
                            dto.NombreRepresentante = repSri;

                        if (string.IsNullOrWhiteSpace(dto.Direccion) && !string.IsNullOrWhiteSpace(sriDto.DireccionEstablecimientoPrincipal))
                            dto.Direccion = sriDto.DireccionEstablecimientoPrincipal.Trim();

                        if (string.IsNullOrWhiteSpace(dto.Ciudad) && !string.IsNullOrWhiteSpace(sriDto.DireccionEstablecimientoPrincipal))
                            dto.Ciudad = ExtraerCiudadDesdeDireccion(sriDto.DireccionEstablecimientoPrincipal, string.Empty);

                        dto.OrigenDatos = "SRI (ConsultaIdentificacionService) + CLIENTES";
                    }
                    else if (sriDto != null && !string.IsNullOrWhiteSpace(sriDto.MensajeError))
                    {
                        dto.MensajeConsultaExterna = sriDto.MensajeError;
                    }
                }
                catch (Exception ex)
                {
                    dto.MensajeConsultaExterna = "Consulta externa por RUC no disponible: " + ex.Message;
                }
            }

            if (string.IsNullOrWhiteSpace(dto.NombreRepresentante) && dto.EsPersonaNatural)
                dto.NombreRepresentante = dto.RazonSocial;

            if (string.IsNullOrWhiteSpace(dto.RazonSocial)) dto.DatosFaltantes.Add("Razón social");
            if (string.IsNullOrWhiteSpace(dto.Ruc)) dto.DatosFaltantes.Add("RUC / identificación");
            if (string.IsNullOrWhiteSpace(dto.NombreRepresentante)) dto.DatosFaltantes.Add("Nombre del representante legal");
            if (string.IsNullOrWhiteSpace(dto.Ciudad)) dto.DatosFaltantes.Add("Ciudad / localidad en la dirección registrada");

            return dto;
        }

        private static string ExtraerCiudadDesdeDireccion(string dir, string dirOfi)
        {
            string fuente = ((dirOfi ?? string.Empty) + " " + (dir ?? string.Empty)).Trim();
            if (string.IsNullOrEmpty(fuente)) return string.Empty;

            var ciudades = new[]
            {
                "Quito", "Guayaquil", "Cuenca", "Santo Domingo", "Ambato", "Manta", "Portoviejo",
                "Machala", "Loja", "Ibarra", "Riobamba", "Esmeraldas", "Latacunga", "Tulcán",
                "Azogues", "Babahoyo", "Quevedo", "Milagro", "Salinas", "Santa Elena", "Otavalo",
                "Sangolquí", "Cayambe", "Daule", "Durán", "Samborondón"
            };
            foreach (var c in ciudades)
            {
                if (fuente.IndexOf(c, StringComparison.OrdinalIgnoreCase) >= 0)
                    return c;
            }
            return string.Empty;
        }

        /// <summary>
        /// Lee en modo exclusivamente de solo lectura los comprobantes de retención de Impuesto a la Renta
        /// desde dbo.GTINGRESORETE y desde el caché XML SRI (App_Data/SriRecibidos/{ruc}), sin alterar el módulo IVA.
        /// </summary>
        public static List<ComprobanteRetencionRentaDto> ObtenerRetencionesRentaPorEjercicio(
            int clienteId,
            string rucContribuyente,
            int anioFiscal,
            string raizAplicacion = null)
        {
            var lista = new List<ComprobanteRetencionRentaDto>();
            var vistos = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            string rucNorm = NormalizarDigitos(rucContribuyente);

            // El XML tiene prioridad porque conserva todas las líneas del comprobante.
            if (!string.IsNullOrEmpty(rucNorm))
            {
                string raiz = raizAplicacion ?? HostingEnvironment.MapPath("~/") ?? AppDomain.CurrentDomain.BaseDirectory;
                var carpetas = new List<string> { rucNorm };
                if (rucNorm.Length == 10)
                    carpetas.Add(rucNorm + "001");
                else if (rucNorm.Length == 13 && rucNorm.EndsWith("001", StringComparison.Ordinal))
                    carpetas.Add(rucNorm.Substring(0, 10));

                foreach (string carpeta in carpetas.Distinct(StringComparer.Ordinal))
                {
                    string dirSri = Path.Combine(raiz, "App_Data", "SriRecibidos", carpeta);
                    if (!Directory.Exists(dirSri)) continue;
                    foreach (string xmlPath in Directory.GetFiles(dirSri, "*.xml"))
                    {
                        try
                        {
                            var items = ExtraerRetencionesRentaDesdeXml(xmlPath, rucNorm, anioFiscal);
                            if (items.Count > 0 && RegistrarComprobante(vistos, items[0]))
                                lista.AddRange(items);
                        }
                        catch
                        {
                            // Ignorar XML corrupto sin afectar otros comprobantes válidos
                        }
                    }
                }
            }

            // Usar registros CRM cuando no se dispone del comprobante XML completo.
            if (clienteId > 0)
            {
                using (var cn = new SqlConnection(AnalisisDocumentalRentaService.CadenaConexion))
                using (var cmd = new SqlCommand(@"
                    SELECT
                        ISNULL(serie, '') AS Serie,
                        ISNULL(numComprobRetencion, '') AS NumRet,
                        ISNULL(numAutorizacion, '') AS Autorizacion,
                        fechaEmision,
                        ISNULL(ruc, '') AS RucAgente,
                        ISNULL(baseRet, 0) AS BaseRet,
                        ISNULL(porRete, 0) AS PorRete,
                        ISNULL(valorRetRenta, 0) AS ValorRetRenta
                    FROM dbo.GTINGRESORETE WITH (NOLOCK)
                    WHERE idCliente = @cli
                      AND YEAR(fechaEmision) = @anio
                      AND ISNULL(estado, 1) = 1
                      AND ISNULL(valorRetRenta, 0) > 0
                    ORDER BY fechaEmision ASC, sec ASC", cn))
                {
                    cmd.Parameters.Add("@cli", SqlDbType.Int).Value = clienteId;
                    cmd.Parameters.Add("@anio", SqlDbType.Int).Value = anioFiscal;
                    cn.Open();
                    using (var rd = cmd.ExecuteReader())
                    {
                        while (rd.Read())
                        {
                            string comp = FormatearComprobante(rd.GetString(0), rd.GetString(1));
                            string aut = rd.GetString(2).Trim();
                            DateTime fec = rd.IsDBNull(3) ? new DateTime(anioFiscal, 1, 1) : rd.GetDateTime(3);
                            string rucAg = rd.GetString(4).Trim();
                            decimal baseImp = decimal.Round(rd.GetDecimal(5), 2);
                            decimal pct = decimal.Round(rd.GetDecimal(6), 2);
                            decimal valRet = decimal.Round(rd.GetDecimal(7), 2);

                            var item = new ComprobanteRetencionRentaDto
                            {
                                NumeroComprobante = comp,
                                NumeroAutorizacion = aut,
                                FechaEmision = fec,
                                RucAgente = rucAg,
                                BaseImponible = baseImp,
                                PorcentajeRetencion = pct,
                                ValorRetenido = valRet,
                                Origen = "GTINGRESORETE"
                            };
                            if (RegistrarComprobante(vistos, item)) lista.Add(item);
                        }
                    }
                }
            }

            return lista.OrderBy(x => x.FechaEmision).ThenBy(x => x.NumeroComprobante).ToList();
        }

        public static List<ComprobanteRetencionRentaDto> ExtraerRetencionesRentaDesdeXml(
            string xmlPath,
            string rucContribuyente,
            int anioFiscal)
        {
            if (string.IsNullOrWhiteSpace(xmlPath) || !File.Exists(xmlPath))
                return new List<ComprobanteRetencionRentaDto>();
            return ExtraerRetencionesRentaDesdeXmlContenido(File.ReadAllText(xmlPath), Path.GetFileNameWithoutExtension(xmlPath), rucContribuyente, anioFiscal);
        }

        public static List<ComprobanteRetencionRentaDto> ExtraerRetencionesRentaDesdeXmlContenido(
            string xmlContenido,
            string autorizacionFallback,
            string rucContribuyente,
            int anioFiscal)
        {
            var res = new List<ComprobanteRetencionRentaDto>();
            if (string.IsNullOrWhiteSpace(xmlContenido)) return res;

            XDocument doc = AspxMvc.Clases.XmlLecturaSegura.CargarXDocumentSeguro(xmlContenido.TrimStart('\uFEFF', ' ', '\t', '\r', '\n'));
            XElement root = doc.Root;
            if (root == null) return res;

            string estadoAut = Texto(root, "estado");
            if (!string.IsNullOrEmpty(estadoAut) &&
                (estadoAut.IndexOf("ANULAD", StringComparison.OrdinalIgnoreCase) >= 0
                 || estadoAut.IndexOf("NO AUTORIZ", StringComparison.OrdinalIgnoreCase) >= 0))
                return res;

            string numAut = Texto(root, "numeroAutorizacion");
            XElement compRoot = root;
            if (!string.Equals(root.Name.LocalName, "comprobanteRetencion", StringComparison.OrdinalIgnoreCase))
            {
                string inner = Texto(root, "comprobante");
                if (!string.IsNullOrWhiteSpace(inner))
                {
                    string decoded = inner.Trim();
                    if (decoded.StartsWith("&lt;", StringComparison.Ordinal))
                        decoded = System.Web.HttpUtility.HtmlDecode(decoded);
                    if (decoded.TrimStart().StartsWith("<", StringComparison.Ordinal))
                        compRoot = AspxMvc.Clases.XmlLecturaSegura.CargarXDocumentSeguro(decoded).Root;
                    else
                        compRoot = root.Descendants().FirstOrDefault(e => string.Equals(e.Name.LocalName, "comprobanteRetencion", StringComparison.OrdinalIgnoreCase));
                }
                else
                {
                    compRoot = root.Descendants().FirstOrDefault(e => string.Equals(e.Name.LocalName, "comprobanteRetencion", StringComparison.OrdinalIgnoreCase));
                }
            }
            if (compRoot == null || !string.Equals(compRoot.Name.LocalName, "comprobanteRetencion", StringComparison.OrdinalIgnoreCase))
                return res;

            XElement infoTrib = compRoot.Elements().FirstOrDefault(e => string.Equals(e.Name.LocalName, "infoTributaria", StringComparison.OrdinalIgnoreCase));
            XElement infoComp = compRoot.Elements().FirstOrDefault(e => string.Equals(e.Name.LocalName, "infoCompRetencion", StringComparison.OrdinalIgnoreCase));
            if (infoTrib == null || infoComp == null) return res;

            string codDoc = Texto(infoTrib, "codDoc");
            if (!string.IsNullOrEmpty(codDoc) && codDoc != "07")
                return res;

            string rucSujeto = NormalizarDigitos(Texto(infoComp, "identificacionSujetoRetenido"));
            string rucEsperado = NormalizarDigitos(rucContribuyente);
            bool coincideIdent = string.IsNullOrEmpty(rucEsperado)
                || string.Equals(rucSujeto, rucEsperado, StringComparison.Ordinal)
                || (rucEsperado.Length == 10 && rucSujeto.Length == 13 && rucSujeto.EndsWith("001", StringComparison.Ordinal) && rucSujeto.StartsWith(rucEsperado, StringComparison.Ordinal))
                || (rucSujeto.Length == 10 && rucEsperado.Length == 13 && rucEsperado.EndsWith("001", StringComparison.Ordinal) && rucEsperado.StartsWith(rucSujeto, StringComparison.Ordinal));
            if (!coincideIdent)
                return res;

            string fechaStr = Texto(infoComp, "fechaEmision");
            DateTime fechaEmi;
            if (!DateTime.TryParseExact(fechaStr, new[] { "dd/MM/yyyy", "yyyy-MM-dd", "dd-MM-yyyy", "d/M/yyyy" }, CultureInfo.InvariantCulture, DateTimeStyles.None, out fechaEmi))
                return res;

            int anioPeriodo = ExtraerAnioDesdePeriodoFiscal(Texto(infoComp, "periodoFiscal"));
            int anioResuelto = anioPeriodo > 0 ? anioPeriodo : fechaEmi.Year;
            if (anioResuelto != anioFiscal)
                return res;

            string estab = Texto(infoTrib, "estab").PadLeft(3, '0');
            string pto = Texto(infoTrib, "ptoEmi").PadLeft(3, '0');
            string sec = Texto(infoTrib, "secuencial").PadLeft(9, '0');
            string numComp = estab + "-" + pto + "-" + sec;
            string rucAgente = Texto(infoTrib, "ruc");
            string razonAgente = Texto(infoTrib, "razonSocial");
            if (string.IsNullOrEmpty(numAut))
                numAut = Texto(infoTrib, "claveAcceso");
            if (string.IsNullOrEmpty(numAut))
                numAut = autorizacionFallback ?? string.Empty;

            // Soportar explícitamente esquema v1.0.0 (<impuestos><impuesto>) y v2.0.0 (<docsSustento><docSustento><retenciones><retencion>)
            var nodosImp = new List<XElement>();
            var nodoImpuestos = compRoot.Elements().FirstOrDefault(e => string.Equals(e.Name.LocalName, "impuestos", StringComparison.OrdinalIgnoreCase));
            if (nodoImpuestos != null)
                nodosImp.AddRange(nodoImpuestos.Elements().Where(e => string.Equals(e.Name.LocalName, "impuesto", StringComparison.OrdinalIgnoreCase)));

            var nodoDocs = compRoot.Elements().FirstOrDefault(e => string.Equals(e.Name.LocalName, "docsSustento", StringComparison.OrdinalIgnoreCase));
            if (nodoDocs != null)
            {
                foreach (var docSus in nodoDocs.Elements().Where(e => string.Equals(e.Name.LocalName, "docSustento", StringComparison.OrdinalIgnoreCase)))
                {
                    var nodoRets = docSus.Elements().FirstOrDefault(e => string.Equals(e.Name.LocalName, "retenciones", StringComparison.OrdinalIgnoreCase));
                    if (nodoRets != null)
                        nodosImp.AddRange(nodoRets.Elements().Where(e => string.Equals(e.Name.LocalName, "retencion", StringComparison.OrdinalIgnoreCase)));
                }
            }

            foreach (var imp in nodosImp)
            {
                string cod = Texto(imp, "codigo");
                if (cod != "1") continue; // Exclusivo Impuesto a la Renta (excluye 2=IVA y 6=ISD)

                decimal baseImp = ParseDecimal(Texto(imp, "baseImponible"));
                decimal pct = ParseDecimal(Texto(imp, "porcentajeRetener"));
                decimal valRet = ParseDecimal(Texto(imp, "valorRetenido"));
                if (valRet == 0m && baseImp == 0m) continue;

                res.Add(new ComprobanteRetencionRentaDto
                {
                    NumeroComprobante = numComp,
                    NumeroAutorizacion = numAut,
                    FechaEmision = fechaEmi,
                    RucAgente = rucAgente,
                    RazonSocialAgente = razonAgente,
                    BaseImponible = decimal.Round(baseImp, 2),
                    PorcentajeRetencion = decimal.Round(pct, 2),
                    ValorRetenido = decimal.Round(valRet, 2),
                    Origen = "XML_SRI",
                    CodigoRetencion = Texto(imp, "codigoRetencion")
                });
            }
            return res;
        }

        internal static int ExtraerAnioDesdePeriodoFiscal(string periodoFiscal)
        {
            if (string.IsNullOrWhiteSpace(periodoFiscal)) return 0;
            var partes = periodoFiscal.Trim().Split('/', '-');
            if (partes.Length != 2) return 0;
            int a, b;
            if (!int.TryParse(partes[0], NumberStyles.Integer, CultureInfo.InvariantCulture, out a)
                || !int.TryParse(partes[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out b))
                return 0;
            if (b >= 1900 && b <= 2100 && a >= 1 && a <= 12) return b;
            if (a >= 1900 && a <= 2100 && b >= 1 && b <= 12) return a;
            return 0;
        }

        public static byte[] GenerarCertificadoWordBytes(
            DatosCertificadoRentaDto datos,
            DateTime fechaEmision,
            string raizAplicacion = null)
        {
            if (datos == null) throw new InvalidOperationException("Datos del contribuyente requeridos.");
            var faltantes = new List<string>();
            if (string.IsNullOrWhiteSpace(datos.RazonSocial)) faltantes.Add("Razón social");
            if (string.IsNullOrWhiteSpace(datos.Ruc)) faltantes.Add("RUC / identificación");
            if (string.IsNullOrWhiteSpace(datos.NombreRepresentante)) faltantes.Add("Nombre del representante legal");
            if (string.IsNullOrWhiteSpace(datos.Ciudad)) faltantes.Add("Ciudad / localidad en la dirección registrada");
            if (faltantes.Count > 0)
                throw new InvalidOperationException("No se puede generar el certificado porque faltan datos en la ficha del cliente: " + string.Join(", ", faltantes) + ". Actualice la ficha en Clientes o Cliente 360.");

            string ciudad = datos.Ciudad.Trim();
            string cargo = string.IsNullOrWhiteSpace(datos.CargoRepresentante) ? "Representante Legal" : datos.CargoRepresentante.Trim();
            string rep = datos.NombreRepresentante.Trim();
            string empresa = datos.RazonSocial.Trim();
            string empresaConRuc = empresa + " (RUC: " + datos.Ruc.Trim() + ")";
            string fechaTexto = ciudad + ", " + fechaEmision.ToString("dd 'de' MMMM 'de' yyyy", CultureInfo.GetCultureInfo("es-EC"));

            string raiz = raizAplicacion ?? HostingEnvironment.MapPath("~/") ?? AppDomain.CurrentDomain.BaseDirectory;
            string tplPath = ResolverRutaPlantilla(PlantillaCertificadoRel, raiz);
            byte[] tplBytes = File.ReadAllBytes(tplPath);

            using (var ms = new MemoryStream())
            {
                ms.Write(tplBytes, 0, tplBytes.Length);
                ms.Position = 0;
                using (var doc = WordprocessingDocument.Open(ms, true))
                {
                    var body = doc.MainDocumentPart.Document.Body;
                    var paragraphs = body.Elements<Paragraph>().ToList();
                    foreach (var p in paragraphs)
                    {
                        LimpiarCamposMergeYReemplazar(p, rep, empresa, empresaConRuc, cargo, fechaTexto);
                    }
                    DesvincularCombinacionCorrespondencia(doc);
                    doc.MainDocumentPart.Document.Save();
                }
                return ms.ToArray();
            }
        }

        public static int GenerarYGuardarCertificadoWord(
            ContextoOrdenRentaFlujoDto ctx,
            DatosCertificadoRentaDto datos,
            int usuarioId,
            string usuarioNombre,
            string raizAplicacion = null)
        {
            ExigirNoValidado(ctx.OrdenId, 0, "CERTIFICADO_DOC");
            byte[] bytes = GenerarCertificadoWordBytes(datos, DateTime.Now, raizAplicacion);
            string nombre = "Certificado_Documentacion_" + ctx.Ruc + ".docx";
            return RentaEmpresasFlujoService.GuardarDocumentoContable(
                ctx.OrdenId, ctx.VentaId, 0, "CERTIFICADO_DOC", nombre, bytes, null,
                "Certificado de documentación generado automáticamente desde plantilla oficial.",
                usuarioId, usuarioNombre, raizAplicacion);
        }

        public static byte[] GenerarDetalleRetencionesExcelBytes(
            string razonSocial,
            string ruc,
            int anioFiscal,
            List<ComprobanteRetencionRentaDto> comprobantes,
            decimal? valorDeclarado857 = null,
            string justificacionInicial = null,
            string raizAplicacion = null)
        {
            return GenerarDetalleRetencionesOrdenExcelBytes(razonSocial, ruc,
                new Dictionary<int, List<ComprobanteRetencionRentaDto>> { { anioFiscal, comprobantes ?? new List<ComprobanteRetencionRentaDto>() } },
                new Dictionary<int, decimal?> { { anioFiscal, valorDeclarado857 } }, raizAplicacion, justificacionInicial);
        }

        internal static byte[] GenerarDetalleRetencionesOrdenExcelBytes(
            string razonSocial, string ruc, IDictionary<int, List<ComprobanteRetencionRentaDto>> retencionesPorAnio,
            IDictionary<int, decimal?> declaracionesPorAnio, string raizAplicacion, string justificacionInicial = null)
        {
            if (string.IsNullOrWhiteSpace(razonSocial) || string.IsNullOrWhiteSpace(ruc))
                throw new InvalidOperationException("Razón social y RUC son obligatorios.");

            string raiz = raizAplicacion ?? HostingEnvironment.MapPath("~/") ?? AppDomain.CurrentDomain.BaseDirectory;
            string tplPath = ResolverRutaPlantilla(PlantillaDetalleRetRel, raiz);
            byte[] tplBytes = File.ReadAllBytes(tplPath);
            using (var ms = new MemoryStream(tplBytes))
            using (var pkg = new ExcelPackage(ms))
            {
                var hojas = pkg.Workbook.Worksheets;
                var plantilla = hojas["Hoja1"] ?? hojas.First();
                var ejercicios = retencionesPorAnio.OrderByDescending(a => a.Key).ToList();
                var hojasEjercicio = new List<ExcelWorksheet> { plantilla };
                for (int i = 1; i < ejercicios.Count; i++)
                {
                    var hoja = hojas.Copy(plantilla.Name, ejercicios[i].Key.ToString(CultureInfo.InvariantCulture));
                    hojas.MoveAfter(hoja.Name, hojasEjercicio[i - 1].Name);
                    hojasEjercicio.Add(hoja);
                }
                if (ejercicios.Count > 1)
                    plantilla.Name = ejercicios[0].Key.ToString(CultureInfo.InvariantCulture);

                for (int i = 0; i < ejercicios.Count; i++)
                {
                    var ejercicio = ejercicios[i];
                    declaracionesPorAnio.TryGetValue(ejercicio.Key, out decimal? valorDeclarado);
                    LlenarHojaRetenciones(hojasEjercicio[i], razonSocial, ruc, ejercicio.Key, ejercicio.Value, valorDeclarado, justificacionInicial);
                }
                pkg.Workbook.Calculate();
                return pkg.GetAsByteArray();
            }
        }

        private static void LlenarHojaRetenciones(ExcelWorksheet ws, string razonSocial, string ruc, int anioFiscal,
            List<ComprobanteRetencionRentaDto> lista, decimal? valorDeclarado857, string justificacionInicial)
        {
            ws.Cells["B3"].Value = razonSocial.Trim();
            ws.Cells["B4"].Value = ruc.Trim();
            ws.Cells["B5"].Value = anioFiscal;

            int filasBase = 12; // Filas 9..20 en plantilla original
            int extra = Math.Max(0, lista.Count - filasBase);
            if (extra > 0)
            {
                ws.InsertRow(21, extra, 20);
                for (int r = 21; r < 21 + extra; r++)
                {
                    for (int c = 1; c <= 7; c++)
                        ws.Cells[r, c].StyleID = ws.Cells[20, c].StyleID;
                    ws.Row(r).Height = ws.Row(20).Height;
                }
            }

            int rowTotalRet = 21 + extra;
            int rowTotalDecl = 22 + extra;
            int rowDiff = 23 + extra;
            int rowJustIni = 24 + extra;
            int rowJustFin = 26 + extra;
            int ultimaFilaDatos = 20 + extra;

            for (int i = 0; i < lista.Count; i++)
            {
                int r = 9 + i;
                var item = lista[i];
                ws.Cells[r, 1].Value = item.NumeroComprobante;
                ws.Cells[r, 2].Value = item.NumeroAutorizacion;
                if (item.FechaEmision != DateTime.MinValue)
                    ws.Cells[r, 3].Value = item.FechaEmision.ToOADate();
                ws.Cells[r, 4].Value = item.RucAgente;
                ws.Cells[r, 5].Value = item.BaseImponible;
                ws.Cells[r, 6].Value = item.PorcentajeRetencion / 100m;
                ws.Cells[r, 7].Value = item.ValorRetenido;
            }

            // Reasegurar merges y fórmulas exactas de totales y diferencia
            AsegurarMerge(ws, "A" + rowTotalRet + ":F" + rowTotalRet);
            AsegurarMerge(ws, "A" + rowTotalDecl + ":F" + rowTotalDecl);
            AsegurarMerge(ws, "A" + rowDiff + ":F" + rowDiff);
            AsegurarMerge(ws, "A" + rowJustIni + ":G" + rowJustFin);

            ws.Cells[rowTotalRet, 7].Formula = "SUM(G9:G" + ultimaFilaDatos + ")";
            ws.Cells[rowTotalDecl, 7].Value = (double?)valorDeclarado857;
            ws.Cells[rowDiff, 7].Formula = "IF(ISNUMBER(G" + rowTotalDecl + "),SUM(G" + rowTotalRet + ",-G" + rowTotalDecl + "),\"\")";

            if (!string.IsNullOrWhiteSpace(justificacionInicial))
                ws.Cells[rowJustIni, 1].Value = "Justificación de diferencia: " + justificacionInicial.Trim();
        }

        public static int GenerarYGuardarDetalleRetencionesExcel(
            ContextoOrdenRentaFlujoDto ctx,
            int anioFiscal,
            decimal? valorDeclarado857,
            int usuarioId,
            string usuarioNombre,
            string raizAplicacion = null)
        {
            return GenerarYGuardarDetalleRetencionesExcel(ctx, anioFiscal,
                ObtenerRetencionesRentaPorEjercicio(ctx.ClienteId, ctx.Ruc, anioFiscal, raizAplicacion),
                valorDeclarado857, usuarioId, usuarioNombre, raizAplicacion);
        }

        internal static int GenerarYGuardarDetalleRetencionesExcel(
            ContextoOrdenRentaFlujoDto ctx,
            int anioFiscal,
            List<ComprobanteRetencionRentaDto> retenciones,
            decimal? valorDeclarado857,
            int usuarioId,
            string usuarioNombre,
            string raizAplicacion = null)
        {
            ExigirNoValidado(ctx.OrdenId, anioFiscal, "COMPROBANTES_RETENCION");
            byte[] bytes = GenerarDetalleRetencionesExcelBytes(
                ctx.RazonSocial, ctx.Ruc, anioFiscal, retenciones, valorDeclarado857, null, raizAplicacion);
            decimal totalRet = retenciones.Sum(r => r.ValorRetenido);
            string nombre = string.Format(CultureInfo.InvariantCulture, "Detalle_Retenciones_Renta_{0}.xlsx", anioFiscal);
            return RentaEmpresasFlujoService.GuardarDocumentoContable(
                ctx.OrdenId, ctx.VentaId, anioFiscal, "COMPROBANTES_RETENCION", nombre, bytes,
                totalRet > 0m ? (decimal?)totalRet : null,
                string.Format(CultureInfo.InvariantCulture, "Detalle de retenciones IR {0} generado ({1} líneas de retención).", anioFiscal, retenciones.Count),
                usuarioId, usuarioNombre, raizAplicacion);
        }

        public static int CargarVersionEditadaDocumentoGenerado(
            ContextoOrdenRentaFlujoDto ctx,
            int anioFiscal,
            string codigoTipo,
            string nombreArchivo,
            byte[] bytes,
            int usuarioId,
            string usuarioNombre,
            string raizAplicacion = null)
        {
            ExigirNoValidado(ctx.OrdenId, anioFiscal, codigoTipo);
            if (bytes == null || bytes.Length == 0)
                throw new InvalidOperationException("Seleccione un archivo válido para cargar la versión editada.");

            string ext = (Path.GetExtension(nombreArchivo ?? string.Empty) ?? string.Empty).ToLowerInvariant();
            if (codigoTipo == "CERTIFICADO_DOC")
            {
                if (ext != ".docx" && ext != ".pdf")
                    throw new InvalidOperationException("El certificado editado debe ser Word (.docx) o PDF firmado (.pdf).");
                if (ext == ".docx")
                {
                    try { using (var ms = new MemoryStream(bytes, false)) using (var d = WordprocessingDocument.Open(ms, false)) { if (d.MainDocumentPart == null) throw new Exception(); } }
                    catch { throw new InvalidOperationException("El archivo Word (.docx) está dañado o no es válido."); }
                }
            }
            else if (codigoTipo == "COMPROBANTES_RETENCION")
            {
                if (ext != ".xlsx" && ext != ".xlsm")
                    throw new InvalidOperationException("El detalle de retenciones editado debe estar en formato Excel (.xlsx o .xlsm).");
                try { using (var ms = new MemoryStream(bytes, false)) using (var p = new ExcelPackage(ms)) { if (p.Workbook.Worksheets.Count == 0) throw new Exception(); } }
                catch { throw new InvalidOperationException("El archivo Excel está dañado o no es válido."); }
            }

            int nuevoId = RentaEmpresasFlujoService.GuardarDocumentoContable(
                ctx.OrdenId, ctx.VentaId, anioFiscal, codigoTipo, nombreArchivo, bytes, null,
                "Versión editada cargada por el analista.", usuarioId, usuarioNombre, raizAplicacion);

            RentaEmpresasFlujoService.ActualizarRevisionDocumento(
                ctx.OrdenId, ctx.VentaId, anioFiscal, codigoTipo, RentaEmpresasFlujoService.EstadoEnRevision,
                string.Empty, "Versión editada cargada para revisión.", null, usuarioId, usuarioNombre);
            return nuevoId;
        }

        private static void ExigirNoValidado(int ordenId, int anioFiscal, string codigoTipo)
        {
            var docs = RentaEmpresasFlujoService.ListarDocumentosContables(ordenId);
            var actual = docs.FirstOrDefault(d => d.CodigoTipo == codigoTipo && d.AnioFiscal == anioFiscal);
            if (actual != null && actual.EstadoRevision == RentaEmpresasFlujoService.EstadoValidado)
                throw new InvalidOperationException("El documento ya se encuentra VALIDADO y no puede sobrescribirse.");
        }

        private static void LimpiarCamposMergeYReemplazar(
            Paragraph p,
            string rep,
            string empresa,
            string empresaConRuc,
            string cargo,
            string fechaTexto)
        {
            string full = p.InnerText ?? string.Empty;
            if (string.IsNullOrWhiteSpace(full)) return;

            var firstRun = p.Elements<Run>().FirstOrDefault();
            RunProperties rPr = firstRun != null && firstRun.RunProperties != null
                ? (RunProperties)firstRun.RunProperties.CloneNode(true)
                : null;

            string nuevoTexto = null;
            if (full.TrimStart().StartsWith("Quito,", StringComparison.OrdinalIgnoreCase) && full.Contains("202"))
            {
                nuevoTexto = fechaTexto;
            }
            else if (full.Contains("certifico que toda la información impresa"))
            {
                nuevoTexto = "Yo, " + rep + " en calidad de " + cargo + " de la empresa " + empresaConRuc
                    + ", certifico que toda la información impresa como la contenida en medio magnético ingresada guarda absoluta correspondencia con la documentación que reposa en los archivos de la compañía y que es fiel copia de la original.";
            }
            else if (full.Contains("MENENDEZ GUERRERO") || full.Contains("MERGEFIELD NOMBRE"))
            {
                nuevoTexto = rep;
            }
            else if (string.Equals(full.Trim(), "Representante Legal", StringComparison.OrdinalIgnoreCase))
            {
                nuevoTexto = cargo;
            }
            else if (full.Contains("VERIFICADORA DE CALIDAD") || full.Contains("MERGEFIELD EMPRESA"))
            {
                nuevoTexto = empresaConRuc;
            }

            if (nuevoTexto != null)
            {
                p.RemoveAllChildren<Run>();
                p.RemoveAllChildren<SimpleField>();
                var r = new Run();
                if (rPr != null) r.AppendChild(rPr);
                r.AppendChild(new Text(nuevoTexto) { Space = DocumentFormat.OpenXml.SpaceProcessingModeValues.Preserve });
                p.AppendChild(r);
            }
        }

        internal static void DesvincularCombinacionCorrespondencia(WordprocessingDocument doc)
        {
            if (doc == null || doc.MainDocumentPart == null) return;

            var settingsPart = doc.MainDocumentPart.DocumentSettingsPart;
            if (settingsPart != null)
            {
                if (settingsPart.Settings != null)
                {
                    foreach (var mm in settingsPart.Settings.Elements<MailMerge>().ToList())
                        mm.Remove();
                    settingsPart.Settings.Save();
                }

                var extRels = settingsPart.ExternalRelationships
                    .Where(r => r.RelationshipType != null &&
                                r.RelationshipType.IndexOf("mailMerge", StringComparison.OrdinalIgnoreCase) >= 0)
                    .Select(r => r.Id)
                    .ToList();
                foreach (string relId in extRels)
                    settingsPart.DeleteExternalRelationship(relId);
            }

            var mainExtRels = doc.MainDocumentPart.ExternalRelationships
                .Where(r => r.RelationshipType != null &&
                            r.RelationshipType.IndexOf("mailMerge", StringComparison.OrdinalIgnoreCase) >= 0)
                .Select(r => r.Id)
                .ToList();
            foreach (string relId in mainExtRels)
                doc.MainDocumentPart.DeleteExternalRelationship(relId);
        }

        private static void AsegurarMerge(ExcelWorksheet ws, string range)
        {
            if (!ws.MergedCells.Contains(range))
            {
                try { ws.Cells[range].Merge = true; } catch { }
            }
        }

        private static string ResolverRutaPlantilla(string rel, string raiz)
        {
            string clean = rel.Replace("~/", "").Replace('/', Path.DirectorySeparatorChar);
            string path = Path.Combine(raiz, clean);
            if (!File.Exists(path))
                throw new InvalidOperationException("No se encontró la plantilla oficial: " + clean);
            return path;
        }

        private static bool RegistrarComprobante(HashSet<string> vistos, ComprobanteRetencionRentaDto item)
        {
            string k1 = !string.IsNullOrEmpty(item.NumeroAutorizacion) ? "AUT|" + item.NumeroAutorizacion : string.Empty;
            string k2 = "COMP|" + NormalizarDigitos(item.RucAgente) + "|" + item.NumeroComprobante;
            if ((!string.IsNullOrEmpty(k1) && vistos.Contains(k1)) || vistos.Contains(k2))
                return false;
            if (!string.IsNullOrEmpty(k1)) vistos.Add(k1);
            vistos.Add(k2);
            return true;
        }

        private static string FormatearComprobante(string serie, string num)
        {
            string s = NormalizarDigitos(serie);
            string n = NormalizarDigitos(num);
            if (s.Length == 6) s = s.Substring(0, 3) + "-" + s.Substring(3, 3);
            else if (string.IsNullOrEmpty(s)) s = "001-001";
            if (!string.IsNullOrEmpty(n)) n = n.PadLeft(9, '0');
            return string.IsNullOrEmpty(n) ? (serie ?? string.Empty).Trim() : s + "-" + n;
        }

        private static string NormalizarDigitos(string v)
        {
            return Regex.Replace(v ?? string.Empty, "[^0-9]", "");
        }

        private static string Texto(XElement el, string localName)
        {
            if (el == null) return string.Empty;
            var child = el.Elements().FirstOrDefault(x => string.Equals(x.Name.LocalName, localName, StringComparison.OrdinalIgnoreCase));
            return child != null ? child.Value.Trim() : string.Empty;
        }

        private static decimal ParseDecimal(string v)
        {
            if (string.IsNullOrWhiteSpace(v)) return 0m;
            decimal d;
            return decimal.TryParse(v.Trim().Replace(",", "."), NumberStyles.Any, CultureInfo.InvariantCulture, out d) ? d : 0m;
        }
    }
}
