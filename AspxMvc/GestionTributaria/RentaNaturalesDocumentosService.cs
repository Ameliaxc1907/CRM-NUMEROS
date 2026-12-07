using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text.RegularExpressions;
using System.Web.Hosting;
using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Wordprocessing;
using Newtonsoft.Json;
using OfficeOpenXml;
using OfficeOpenXml.Style;

namespace AspxMvc.GestionTributaria
{
    /// <summary>
    /// Generación independiente de documentos Word, Excel y paquete ZIP para el servicio
    /// Reclamo de Renta Personas Naturales (servicio 69), manteniendo separación total de Empresas (68).
    /// </summary>
    public static class RentaNaturalesDocumentosService
    {
        private static readonly CultureInfo EsEc = CultureInfo.GetCultureInfo("es-EC");

        private static readonly Dictionary<string, string> NombresNaturalesSri = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            { "CERTIFICADO_DOC", "Certificado de documentacion" },
            { "CERTIFICADO_DOC_FIRMADO", "Certificado de documentacion firmado" },
            { "CEDULA_PAPELETA", "Cedula y certificado de votacion" },
            { "CERT_BANCARIA", "Certificacion bancaria" },
            { "PODER_REPRESENTACION", "Autorizacion o poder de representacion" },
            { "CARNET_DISCAPACIDAD", "Documento habilitante discapacidad o tercera edad" },
            { "COMPROBANTES_RETENCION", "Detalle comprobantes de retencion en la fuente" },
            { "CERTIFICADO_RDEP", "Formulario 107 retenciones relacion de dependencia" },
            { "ANEXO_GASTOS_PERSONALES", "Anexo de gastos personales" },
            { "REGISTRO_INGRESOS_EGRESOS", "Registro de ingresos y egresos" },
            { "SOPORTES_PAGO_INDEBIDO", "Soportes de pago indebido o credito tributario" },
            { "MAYOR_RETENCIONES_IR", "Libro mayor de retenciones de Impuesto a la Renta" },
            { "MAYOR_CREDITO_ANT", "Libro mayor de credito tributario anos anteriores" },
            { "ESTADO_SITUACION", "Estado de situacion financiera" },
            { "ESTADO_RESULTADOS", "Estado de resultados" },
            { "CERTIFICACION_CONTADOR", "Certificacion de contador" },
            { "ESCRITO_INICIAL_RENTA", "Solicitud de devolucion Impuesto a la Renta" },
            { "ESCRITO_INICIAL_FIRMADO", "Solicitud de devolucion firmada" },
            { "CARTA_CD_SRI", "Carta de certificacion y responsabilidad digital" },
            { "LISTADO_MD5_EXCEL", "Listado de documentos digitales y codigos MD5" }
        };

        public static string FormatearNombreSri(string codigoTipo, int anioFiscal, string nombreOriginal)
        {
            string clave = (codigoTipo ?? string.Empty).Trim();
            if (!NombresNaturalesSri.TryGetValue(clave, out string nombreBase))
            {
                nombreBase = Regex.Replace(clave.Replace("_", " "), @"\s+", " ").Trim();
                if (string.IsNullOrEmpty(nombreBase)) nombreBase = "Documento del expediente";
            }
            string sufijoAnio = anioFiscal > 0 ? " " + anioFiscal.ToString(CultureInfo.InvariantCulture) : string.Empty;
            string ext = (Path.GetExtension(nombreOriginal ?? ".pdf") ?? ".pdf").ToLowerInvariant();
            if (string.IsNullOrEmpty(ext)) ext = ".pdf";
            return nombreBase + sufijoAnio + ext;
        }

        private static string FormatearNombreSriDependencia(RespaldoRelacionDependenciaItemDto dep)
        {
            string ext = (Path.GetExtension(dep.NombreArchivo ?? ".pdf") ?? ".pdf").ToLowerInvariant();
            if (string.IsNullOrEmpty(ext)) ext = ".pdf";
            string anio = dep.AnioFiscal.ToString(CultureInfo.InvariantCulture);
            if (dep.TipoRespaldo == RentaFormulario107Service.TipoRdepComplementario)
                return "RDEP Complementario " + anio + ext;

            string emp = !string.IsNullOrWhiteSpace(dep.NombreEmpleador)
                ? dep.NombreEmpleador
                : (!string.IsNullOrWhiteSpace(dep.RucEmpleador) ? dep.RucEmpleador : "Empleador");
            emp = Regex.Replace(emp, @"[^0-9A-Za-zÁÉÍÓÚáéíóúÑñ _\-]", string.Empty).Trim();
            if (emp.Length > 45) emp = emp.Substring(0, 45).Trim();
            return "Formulario 107 - " + emp + " " + anio + ext;
        }

        public static ControlIntegridadResumenDto ObtenerControlIntegridad(
            ContextoOrdenRentaFlujoDto ctx,
            ClasificacionContableNaturalDto clasificacion,
            string raizAplicacion = null)
        {
            string raiz = raizAplicacion ?? HostingEnvironment.MapPath("~/") ?? AppDomain.CurrentDomain.BaseDirectory;
            bool obligado = clasificacion != null && clasificacion.ObligadoContabilidad;
            var docs = RentaEmpresasFlujoService.ListarDocumentosContables(ctx.OrdenId);
            var manifiesto = LeerManifiesto(ctx.OrdenId, raiz);
            var res = new ControlIntegridadResumenDto();
            bool hayCambioVersion = false;

            foreach (var def in RentaNaturalesFlujoService.CatalogoDocumentos.Where(d => d.AplicaACondicion(obligado)))
            {
                if (def.Codigo == "CARTA_CD_SRI" || def.Codigo == "LISTADO_MD5_EXCEL") continue;
                bool esOblig = def.EsObligatorio(obligado);
                var anios = def.PorEjercicio ? ctx.Periodos : new List<int> { 0 };
                foreach (int a in anios)
                {
                    var d = docs.FirstOrDefault(x => x.CodigoTipo == def.Codigo && x.AnioFiscal == a);
                    if (esOblig) res.ObligatoriosTotal++;

                    if (d == null || string.IsNullOrEmpty(d.RutaArchivo))
                    {
                        bool esNoAplica = d != null && d.EstadoRevision == RentaEmpresasFlujoService.EstadoNoAplica;
                        if (esNoAplica)
                        {
                            if (esOblig) res.ObligatoriosCompletos++;
                            res.Items.Add(new ItemIntegridadExpedienteDto
                            {
                                CodigoTipo = def.Codigo,
                                NombreDocumento = def.Nombre,
                                TipoDocumental = def.Categoria,
                                AnioFiscal = a,
                                EsObligatorio = esOblig,
                                EstadoRecepcion = "NO_APLICA",
                                EstadoValidacion = "NO_APLICA",
                                EstadoIntegridad = "NO_APLICA"
                            });
                            continue;
                        }

                        if (esOblig)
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
                    string md5Actual = RentaExpedienteDefinitivoService.CalcularMd5Archivo(fisica);
                    long tamActual = File.Exists(fisica) ? new FileInfo(fisica).Length : 0;

                    var prevItem = manifiesto != null
                        ? manifiesto.Items.FirstOrDefault(x => x.CodigoTipo == def.Codigo && x.AnioFiscal == a)
                        : null;

                    bool modPostHash = string.IsNullOrEmpty(md5Actual)
                        || (prevItem != null && !string.IsNullOrEmpty(prevItem.Md5Calculado) &&
                            (!string.Equals(prevItem.Md5Calculado, md5Actual, StringComparison.OrdinalIgnoreCase) || prevItem.Version != d.Version));

                    if (prevItem != null && prevItem.Version != d.Version) hayCambioVersion = true;

                    string estInt = string.IsNullOrEmpty(md5Actual) ? "RECHAZADO"
                        : (modPostHash ? "MODIFICADO DESPUES DEL HASH"
                        : (d.EstadoRevision == RentaEmpresasFlujoService.EstadoObservado ? "OBSERVADO"
                        : (d.EstadoRevision == RentaEmpresasFlujoService.EstadoValidado ? "VALIDADO" : "RECIBIDO")));

                    if (d.EstadoRevision == RentaEmpresasFlujoService.EstadoObservado) res.Observados++;
                    else if (d.EstadoRevision == RentaEmpresasFlujoService.EstadoValidado) res.Validados++;

                    if (esOblig && d.EstadoRevision != RentaEmpresasFlujoService.EstadoObservado && !modPostHash)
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
                        EsObligatorio = esOblig,
                        EstadoRecepcion = d.EstadoRevision,
                        EstadoValidacion = d.EstadoRevision,
                        NombreArchivoOriginal = d.NombreArchivo,
                        NombreArchivoSri = FormatearNombreSri(def.Codigo, a, d.NombreArchivo),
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

            var depStore = RentaFormulario107Service.CargarStore(AnalisisDocumentalRentaService.OrigenOrden, ctx.OrdenId, raiz);
            foreach (var dep in depStore.Documentos.Where(x => x.EsActivo && ctx.Periodos.Contains(x.AnioFiscal)))
            {
                string fisica = Cliente360DocumentosService.ResolverRuta(dep.RutaArchivo, raiz);
                string md5Actual = RentaExpedienteDefinitivoService.CalcularMd5Archivo(fisica);
                long tamActual = File.Exists(fisica) ? new FileInfo(fisica).Length : 0;

                string codigoItem = dep.TipoRespaldo == RentaFormulario107Service.TipoRdepComplementario
                    ? "RDEP_COMPLEMENTARIO"
                    : "F107_" + (string.IsNullOrWhiteSpace(dep.RucEmpleador) ? dep.Id : dep.RucEmpleador);
                string nombreEmp = string.IsNullOrWhiteSpace(dep.NombreEmpleador) ? dep.RucEmpleador : dep.NombreEmpleador;
                string nombreDoc = dep.TipoRespaldo == RentaFormulario107Service.TipoRdepComplementario
                    ? "Respaldo RDEP Complementario"
                    : "Formulario 107" + (!string.IsNullOrWhiteSpace(nombreEmp) ? " - " + nombreEmp : string.Empty);

                string prevNombreSri = FormatearNombreSriDependencia(dep);
                var prevItem = manifiesto != null
                    ? manifiesto.Items.FirstOrDefault(x => x.AnioFiscal == dep.AnioFiscal
                        && (string.Equals(x.CodigoTipo, codigoItem, StringComparison.OrdinalIgnoreCase)
                            || string.Equals(x.NombreArchivoSri, prevNombreSri, StringComparison.OrdinalIgnoreCase)))
                    : null;

                bool modPostHash = string.IsNullOrEmpty(md5Actual)
                    || (prevItem != null && !string.IsNullOrEmpty(prevItem.Md5Calculado) &&
                        (!string.Equals(prevItem.Md5Calculado, md5Actual, StringComparison.OrdinalIgnoreCase) || prevItem.Version != dep.Version));

                if (prevItem != null && prevItem.Version != dep.Version) hayCambioVersion = true;

                string estInt = string.IsNullOrEmpty(md5Actual) ? "RECHAZADO"
                    : (modPostHash ? "MODIFICADO DESPUES DEL HASH"
                    : (dep.EstadoRevision == RentaEmpresasFlujoService.EstadoObservado ? "OBSERVADO"
                    : (dep.EstadoRevision == RentaEmpresasFlujoService.EstadoValidado ? "VALIDADO" : "RECIBIDO")));

                if (dep.EstadoRevision == RentaEmpresasFlujoService.EstadoObservado) res.Observados++;
                else if (dep.EstadoRevision == RentaEmpresasFlujoService.EstadoValidado) res.Validados++;

                if (!string.IsNullOrEmpty(md5Actual)) res.ConHashCalculado++;
                if (modPostHash) res.ModificadosPostHash++;

                bool excluible = dep.EstadoRevision == RentaEmpresasFlujoService.EstadoObservado || string.IsNullOrEmpty(md5Actual);
                res.Items.Add(new ItemIntegridadExpedienteDto
                {
                    DocumentoContableId = 0,
                    CodigoTipo = codigoItem,
                    NombreDocumento = nombreDoc,
                    TipoDocumental = "TRIBUTARIO",
                    AnioFiscal = dep.AnioFiscal,
                    EsObligatorio = false,
                    EstadoRecepcion = dep.EstadoRevision,
                    EstadoValidacion = dep.EstadoRevision,
                    NombreArchivoOriginal = dep.NombreArchivo,
                    NombreArchivoSri = prevNombreSri,
                    RutaArchivo = dep.RutaArchivo,
                    TamanoBytes = tamActual,
                    Version = dep.Version,
                    FechaCarga = dep.FechaCargaUtc,
                    Md5Calculado = md5Actual,
                    EstadoIntegridad = estInt,
                    IncluibleEnPaquete = !excluible
                });
            }

            var docCarta = docs.FirstOrDefault(x => x.CodigoTipo == "CARTA_CD_SRI");
            var docExcel = docs.FirstOrDefault(x => x.CodigoTipo == "LISTADO_MD5_EXCEL");
            res.ConsistenciaCartaExcel = manifiesto != null && docCarta != null && docExcel != null
                && !hayCambioVersion && res.ModificadosPostHash == 0
                && docCarta.EstadoRevision != RentaEmpresasFlujoService.EstadoObservado
                && docExcel.EstadoRevision != RentaEmpresasFlujoService.EstadoObservado;
            res.MensajeConsistencia = res.ConsistenciaCartaExcel
                ? "Carta CD y Listado MD5 sincronizados con las versiones vigentes del expediente."
                : "Genere o regenere la Carta CD y el Listado MD5 para reflejar las versiones actuales.";
            return res;
        }

        public static byte[] GenerarCertificadoDocumentacionWordBytes(DatosCertificadoRentaDto datos)
        {
            string ciudad = string.IsNullOrWhiteSpace(datos.Ciudad) ? "Quito" : datos.Ciudad.Trim();
            string fechaStr = DateTime.Now.ToString("dd 'de' MMMM 'de' yyyy", EsEc);
            string nombre = string.IsNullOrWhiteSpace(datos.RazonSocial) ? "CONTRIBUYENTE" : datos.RazonSocial.Trim();
            string ident = string.IsNullOrWhiteSpace(datos.Ruc) ? "N/D" : datos.Ruc.Trim();

            using (var ms = new MemoryStream())
            {
                using (var doc = WordprocessingDocument.Create(ms, WordprocessingDocumentType.Document, true))
                {
                    var mainPart = doc.AddMainDocumentPart();
                    mainPart.Document = new Document(new Body());
                    var body = mainPart.Document.Body;
                    ConfigurarPaginaA4(body);

                    AgregarParrafo(body, ciudad + ", " + fechaStr, JustificationValues.Right, false, 11, 240);
                    AgregarParrafo(body, "CERTIFICADO DE DOCUMENTACIÓN", JustificationValues.Center, true, 13, 240);
                    AgregarParrafo(body,
                        string.Format(EsEc,
                            "Yo, {0}, con documento de identificación No. {1}, por mis propios y personales derechos, certifico que toda la documentación física y en medio magnético presentada ante el Servicio de Rentas Internas guarda absoluta correspondencia con los respaldos originales que reposan en mi archivo personal.",
                            nombre, ident),
                        JustificationValues.Both, false, 11, 360);
                    AgregarParrafo(body, "Atentamente,", JustificationValues.Left, false, 11, 480);
                    AgregarParrafo(body, "________________________________________", JustificationValues.Left, false, 11, 60);
                    AgregarParrafo(body, nombre, JustificationValues.Left, true, 11, 40);
                    AgregarParrafo(body, "C.I. / RUC: " + ident, JustificationValues.Left, false, 10, 40);

                    mainPart.Document.Save();
                }
                return ms.ToArray();
            }
        }

        public static int GenerarYGuardarCertificadoWord(
            ContextoOrdenRentaFlujoDto ctx,
            int usuarioId,
            string usuarioNombre,
            string raizAplicacion)
        {
            var datos = RentaDocumentosGeneracionService.ObtenerDatosCertificadoCliente(ctx.ClienteId);
            datos.EsPersonaNatural = true;
            if (string.IsNullOrWhiteSpace(datos.RazonSocial) || string.IsNullOrWhiteSpace(datos.Ruc))
                throw new InvalidOperationException("Complete nombres completos y RUC/cédula del contribuyente antes de generar el certificado.");

            byte[] bytes = GenerarCertificadoDocumentacionWordBytes(datos);
            string rucLimpio = Regex.Replace(datos.Ruc ?? "contribuyente", @"[^0-9A-Za-z]", "");
            string nombreArchivo = "Certificado Documentacion " + rucLimpio + ".docx";

            return RentaNaturalesFlujoService.GuardarDocumentoNatural(
                ctx.OrdenId, ctx.VentaId, 0, "CERTIFICADO_DOC",
                nombreArchivo, bytes, RentaEmpresasFlujoService.EstadoCargado,
                null, "Generado automáticamente para Persona Natural.", null,
                usuarioId, usuarioNombre, raizAplicacion, RentaEmpresasFlujoService.AmbitoLegalAdmin);
        }

        public static byte[] GenerarSolicitudDevolucionWordBytes(
            DatosContribuyenteExpedienteDto contrib,
            ClasificacionContableNaturalDto clasificacion,
            ValidacionNaturalPeriodoDto resumen,
            int anioFiscal,
            decimal valorSolicitado,
            string cedula,
            string correo,
            string domicilio,
            IReadOnlyList<string> anexos)
        {
            bool obligado = clasificacion != null && clasificacion.ObligadoContabilidad;
            bool esIndebido = clasificacion != null && clasificacion.MotivoReclamo == RentaNaturalesFlujoService.MotivoPagoIndebido;
            string tipoReclamo = esIndebido ? "PAGO INDEBIDO" : "PAGO EN EXCESO";
            string ciudad = string.IsNullOrWhiteSpace(contrib.Ciudad) ? "Quito" : contrib.Ciudad.Trim();
            string nombre = string.IsNullOrWhiteSpace(contrib.RazonSocial) ? "CONTRIBUYENTE" : contrib.RazonSocial.Trim();
            string ident = string.IsNullOrWhiteSpace(contrib.Ruc) ? cedula : contrib.Ruc.Trim();
            string cedulaFinal = string.IsNullOrWhiteSpace(cedula) ? (ident.Length >= 10 ? ident.Substring(0, 10) : ident) : cedula.Trim();
            string correoFinal = string.IsNullOrWhiteSpace(correo) ? "notificaciones@contribuyente.ec" : correo.Trim();
            string domicilioFinal = string.IsNullOrWhiteSpace(domicilio) ? ciudad : domicilio.Trim();
            string condicionContable = obligado
                ? "Persona Natural Obligada a Llevar Contabilidad (Formulario 102)"
                : "Persona Natural No Obligada a Llevar Contabilidad (Formulario 102A)";

            using (var ms = new MemoryStream())
            {
                using (var doc = WordprocessingDocument.Create(ms, WordprocessingDocumentType.Document, true))
                {
                    var mainPart = doc.AddMainDocumentPart();
                    mainPart.Document = new Document(new Body());
                    var body = mainPart.Document.Body;
                    ConfigurarPaginaA4(body);

                    AgregarParrafo(body, "Señor(a) Director(a) Zonal / Distrital", JustificationValues.Left, true, 11, 40);
                    AgregarParrafo(body, "SERVICIO DE RENTAS INTERNAS", JustificationValues.Left, true, 11, 180);
                    AgregarParrafo(body, "De mis consideraciones:", JustificationValues.Left, false, 11, 160);

                    string textoIdent = (ident.Length == 13 && ident.EndsWith("001", StringComparison.Ordinal))
                        ? string.Format(EsEc, "cédula de ciudadanía / identidad No. {0} y RUC {1}", cedulaFinal, ident)
                        : string.Format(EsEc, "cédula de ciudadanía / identidad No. {0}", cedulaFinal);

                    AgregarParrafo(body,
                        string.Format(EsEc,
                            "Yo, {0}, con {1}, por mis propios y personales derechos, en mi calidad de {2}, con domicilio en la ciudad de {3}, presento ante usted la solicitud de devolución por {4} del Impuesto a la Renta correspondiente al ejercicio fiscal {5}, por el valor de USD {6:N2}, más los intereses que correspondan conforme a la ley.",
                            nombre, textoIdent, condicionContable, ciudad, tipoReclamo, anioFiscal, valorSolicitado),
                        JustificationValues.Both, false, 11, 180);

                    AgregarParrafo(body, "I. DOMICILIO PARA NOTIFICACIONES", JustificationValues.Left, true, 11, 80);
                    AgregarParrafo(body,
                        string.Format(EsEc,
                            "Solicito recibir notificaciones en {0}, ciudad de {1}, a través del buzón electrónico del portal SRI en Línea y al correo electrónico {2}.",
                            domicilioFinal, ciudad, correoFinal),
                        JustificationValues.Both, false, 11, 160);

                    AgregarParrafo(body, "II. FUNDAMENTOS DE HECHO Y LIQUIDACIÓN TRIBUTARIA", JustificationValues.Left, true, 11, 80);
                    AgregarParrafo(body,
                        string.Format(EsEc,
                            "En la declaración del Impuesto a la Renta del ejercicio fiscal {0} se registraron los siguientes valores verificados:",
                            anioFiscal),
                        JustificationValues.Both, false, 11, 100);

                    var tabla = CrearTablaResumenNatural(anioFiscal, resumen, valorSolicitado);
                    body.AppendChild(tabla);
                    AgregarParrafo(body, string.Empty, JustificationValues.Left, false, 10, 120);

                    AgregarParrafo(body, "III. FUNDAMENTOS DE DERECHO", JustificationValues.Left, true, 11, 80);
                    AgregarParrafo(body,
                        esIndebido
                            ? "Amparo la presente petición en el artículo 122 y siguientes del Código Tributario y en la Ley de Régimen Tributario Interno y su Reglamento."
                            : "Amparo la presente petición en el artículo 123 del Código Tributario y en los artículos pertinentes de la Ley de Régimen Tributario Interno y su Reglamento respecto al saldo a favor por pago en exceso.",
                        JustificationValues.Both, false, 11, 160);

                    AgregarParrafo(body, "IV. DOCUMENTOS DE RESPALDO QUE SE ADJUNTAN", JustificationValues.Left, true, 11, 80);
                    if (anexos != null && anexos.Count > 0)
                    {
                        foreach (string a in anexos)
                            AgregarParrafo(body, "• " + a, JustificationValues.Left, false, 10, 40);
                    }
                    else
                    {
                        AgregarParrafo(body, "• Declaración de Impuesto a la Renta y respaldos de retenciones del ejercicio fiscal.", JustificationValues.Left, false, 10, 60);
                    }

                    AgregarParrafo(body,
                        "Solicito que el reintegro se efectúe mediante acreditación en la cuenta bancaria registrada a mi nombre en el Servicio de Rentas Internas o nota de crédito desmaterializada, según corresponda.",
                        JustificationValues.Both, false, 11, 280);

                    AgregarParrafo(body, "Atentamente,", JustificationValues.Left, false, 11, 360);
                    AgregarParrafo(body, "________________________________________", JustificationValues.Left, false, 11, 60);
                    AgregarParrafo(body, nombre, JustificationValues.Left, true, 11, 40);
                    AgregarParrafo(body, "C.I. / RUC: " + ident, JustificationValues.Left, false, 10, 40);

                    mainPart.Document.Save();
                }
                return ms.ToArray();
            }
        }

        private static Table CrearTablaResumenNatural(int anioFiscal, ValidacionNaturalPeriodoDto r, decimal valorSolicitado)
        {
            var table = new Table(
                new TableProperties(
                    new TableBorders(
                        new TopBorder { Val = BorderValues.Single, Size = 6, Color = "94A3B8" },
                        new BottomBorder { Val = BorderValues.Single, Size = 6, Color = "94A3B8" },
                        new LeftBorder { Val = BorderValues.Single, Size = 6, Color = "94A3B8" },
                        new RightBorder { Val = BorderValues.Single, Size = 6, Color = "94A3B8" },
                        new InsideHorizontalBorder { Val = BorderValues.Single, Size = 4, Color = "CBD5E1" },
                        new InsideVerticalBorder { Val = BorderValues.Single, Size = 4, Color = "CBD5E1" }
                    ),
                    new TableWidth { Width = "5000", Type = TableWidthUnitValues.Pct }
                ));

            void AddRow(string c1, string c2, bool header = false)
            {
                var tr = new TableRow();
                tr.Append(CrearCelda(c1, header, JustificationValues.Left));
                tr.Append(CrearCelda(c2, header, JustificationValues.Right));
                table.Append(tr);
            }

            AddRow("Concepto (Ejercicio Fiscal " + anioFiscal + ")", "Valor USD", true);
            AddRow("Impuesto a la Renta causado bruto (Cas. 839 / RIMPE 063)", (r != null ? r.ImpuestoCausadoBruto : 0m).ToString("N2", EsEc));
            AddRow("(-) Rebaja por gastos personales / exoneraciones (Cas. 828 / 852)", (r != null ? r.RebajaGastosPersonales + r.ExoneracionesLeyes : 0m).ToString("N2", EsEc));
            AddRow("Impuesto a la Renta causado neto", (r != null ? r.ImpuestoCausadoNeto : 0m).ToString("N2", EsEc));
            AddRow("(-) Retenciones en la fuente actividad económica (Cas. 845)", (r != null ? r.RetencionesGenerales : 0m).ToString("N2", EsEc));
            AddRow("(-) Retenciones relación de dependencia (Cas. 846)", (r != null ? r.RetencionesDependencia : 0m).ToString("N2", EsEc));
            AddRow("(-) Crédito tributario años anteriores e ISD (Cas. 850 / 851)", (r != null ? r.CreditoAniosAntDeclarado + r.CreditoIsdDeclarado : 0m).ToString("N2", EsEc));
            AddRow("Saldo a favor reclamado", valorSolicitado.ToString("N2", EsEc), true);

            return table;
        }

        public static int GenerarYGuardarSolicitudDevolucion(
            ContextoOrdenRentaFlujoDto ctx,
            ClasificacionContableNaturalDto clasificacion,
            int anioFiscal,
            decimal valorSolicitado,
            string cedula,
            string correo,
            string domicilio,
            int usuarioId,
            string usuarioNombre,
            string raizAplicacion)
        {
            if (ctx == null || ctx.OrdenId <= 0) throw new InvalidOperationException("Contexto de orden no válido.");
            if (anioFiscal <= 0 || (ctx.Periodos != null && ctx.Periodos.Count > 0 && !ctx.Periodos.Contains(anioFiscal)))
                throw new InvalidOperationException("Seleccione un ejercicio fiscal válido perteneciente al expediente.");
            if (valorSolicitado <= 0m) throw new InvalidOperationException("El valor reclamado debe ser mayor a cero.");

            var contrib = RentaExpedienteDefinitivoService.ObtenerDatosCompletosContribuyente(ctx.ClienteId, ctx.OrdenId);
            var matriz = AnalisisDocumentalRentaService.ObtenerMatriz(AnalisisDocumentalRentaService.OrigenOrden, ctx.OrdenId, ctx.Periodos, ctx.ServicioId);
            var docs = RentaEmpresasFlujoService.ListarDocumentosContables(ctx.OrdenId);
            var validaciones = RentaNaturalesFlujoService.CalcularValidacionesYResumen(matriz, docs, clasificacion, ctx.OrdenId, raizAplicacion);
            var valAnio = validaciones.FirstOrDefault(v => v.AnioFiscal == anioFiscal);

            var anexos = docs
                .Where(d => (d.AnioFiscal == 0 || d.AnioFiscal == anioFiscal)
                            && !string.IsNullOrEmpty(d.RutaArchivo)
                            && d.CodigoTipo != "ESCRITO_INICIAL_RENTA"
                            && d.CodigoTipo != "ESCRITO_INICIAL_FIRMADO"
                            && d.CodigoTipo != "CARTA_CD_SRI"
                            && d.CodigoTipo != "LISTADO_MD5_EXCEL")
                .Select(d => d.NombreTipo + (d.AnioFiscal > 0 ? " (" + d.AnioFiscal + ")" : ""))
                .Distinct()
                .ToList();

            var depStore = RentaFormulario107Service.CargarStore(AnalisisDocumentalRentaService.OrigenOrden, ctx.OrdenId, raizAplicacion);
            foreach (var dep in depStore.Documentos.Where(x => x.EsActivo && x.AnioFiscal == anioFiscal))
            {
                string etiquetaDep = dep.TipoRespaldo == RentaFormulario107Service.TipoRdepComplementario
                    ? "Respaldo RDEP Complementario (" + anioFiscal + ")"
                    : "Formulario 107 - " + (string.IsNullOrWhiteSpace(dep.NombreEmpleador) ? dep.RucEmpleador : dep.NombreEmpleador) + " (" + anioFiscal + ")";
                if (!anexos.Contains(etiquetaDep)) anexos.Add(etiquetaDep);
            }

            byte[] bytes = GenerarSolicitudDevolucionWordBytes(contrib, clasificacion, valAnio, anioFiscal, valorSolicitado, cedula, correo, domicilio, anexos);
            if (bytes == null || bytes.Length == 0)
                throw new InvalidOperationException("No se pudo generar el contenido del archivo Word.");

            string rucLimpio = Regex.Replace(contrib.Ruc ?? "contribuyente", @"[^0-9A-Za-z]", "");
            string nombreArchivo = "Solicitud Devolucion IR " + rucLimpio + " " + anioFiscal.ToString(CultureInfo.InvariantCulture) + ".docx";

            int docId = RentaNaturalesFlujoService.GuardarDocumentoNatural(
                ctx.OrdenId, ctx.VentaId, anioFiscal, "ESCRITO_INICIAL_RENTA",
                nombreArchivo, bytes, RentaEmpresasFlujoService.EstadoCargado,
                null, "Solicitud de devolución Persona Natural generada.", valorSolicitado,
                usuarioId, usuarioNombre, raizAplicacion, RentaEmpresasFlujoService.AmbitoExpedienteFinal);

            var registrado = RentaEmpresasFlujoService.ListarDocumentosContables(ctx.OrdenId)
                .FirstOrDefault(d => d.Id == docId && !string.IsNullOrEmpty(d.RutaArchivo));
            if (registrado == null)
                throw new InvalidOperationException("El documento Word se generó pero no quedó registrado en el expediente.");

            string fisica = Cliente360DocumentosService.ResolverRuta(registrado.RutaArchivo, raizAplicacion);
            if (string.IsNullOrWhiteSpace(fisica) || !File.Exists(fisica) || new FileInfo(fisica).Length == 0)
                throw new InvalidOperationException("El archivo Word generado no pudo verificarse en el almacenamiento físico.");

            return docId;
        }

        public static byte[] GenerarCartaCdWordBytes(DatosContribuyenteExpedienteDto contrib, string cedula)
        {
            string ciudad = string.IsNullOrWhiteSpace(contrib.Ciudad) ? "Quito" : contrib.Ciudad.Trim();
            string fechaStr = DateTime.Now.ToString("dd 'de' MMMM 'de' yyyy", EsEc);
            string nombre = string.IsNullOrWhiteSpace(contrib.RazonSocial) ? "CONTRIBUYENTE" : contrib.RazonSocial.Trim();
            string ident = string.IsNullOrWhiteSpace(contrib.Ruc) ? cedula : contrib.Ruc.Trim();
            string cedulaFinal = string.IsNullOrWhiteSpace(cedula) ? (ident.Length >= 10 ? ident.Substring(0, 10) : ident) : cedula.Trim();

            using (var ms = new MemoryStream())
            {
                using (var doc = WordprocessingDocument.Create(ms, WordprocessingDocumentType.Document, true))
                {
                    var mainPart = doc.AddMainDocumentPart();
                    mainPart.Document = new Document(new Body());
                    var body = mainPart.Document.Body;
                    ConfigurarPaginaA4(body);

                    AgregarParrafo(body, "CARTA DE CERTIFICACIÓN Y RESPONSABILIDAD DE LA INFORMACIÓN DIGITAL", JustificationValues.Center, true, 12, 200);
                    AgregarParrafo(body, "Señores SERVICIO DE RENTAS INTERNAS", JustificationValues.Left, true, 11, 80);
                    AgregarParrafo(body, ciudad + ", " + fechaStr, JustificationValues.Left, false, 11, 180);

                    AgregarParrafo(body,
                        string.Format(EsEc,
                            "De conformidad con la Resolución NAC-DGERCGC16-00000152, yo, {0}, con documento de identificación No. {1} y RUC {2}, por mis propios derechos, con domicilio en {3}, entrego la información digital de soporte para el trámite de devolución de Impuesto a la Renta de Personas Naturales.",
                            nombre, cedulaFinal, ident, ciudad),
                        JustificationValues.Both, false, 11, 180);

                    AgregarParrafo(body,
                        "Certifico que la documentación digital adjunta (identificada mediante su código hash MD5 en el listado anexo) es fiel copia de los documentos originales que reposan en mis archivos personales.",
                        JustificationValues.Both, false, 11, 360);

                    AgregarParrafo(body, "Atentamente,", JustificationValues.Left, false, 11, 360);
                    AgregarParrafo(body, "________________________________________", JustificationValues.Left, false, 11, 60);
                    AgregarParrafo(body, nombre, JustificationValues.Left, true, 11, 40);
                    AgregarParrafo(body, "C.I. / RUC: " + ident, JustificationValues.Left, false, 10, 40);

                    mainPart.Document.Save();
                }
                return ms.ToArray();
            }
        }

        public static byte[] GenerarListadoMd5ExcelBytes(DatosContribuyenteExpedienteDto contrib, List<ItemIntegridadExpedienteDto> items)
        {
            using (var pkg = new ExcelPackage())
            {
                var ws = pkg.Workbook.Worksheets.Add("Listado MD5");
                ws.Cells[1, 1].Value = "LISTADO DE DOCUMENTOS DIGITALES Y CÓDIGOS MD5 — PERSONA NATURAL";
                ws.Cells[1, 1, 1, 7].Merge = true;
                ws.Cells[1, 1].Style.Font.Bold = true;
                ws.Cells[1, 1].Style.Font.Size = 12;

                ws.Cells[2, 1].Value = "Contribuyente:";
                ws.Cells[2, 2].Value = contrib.RazonSocial;
                ws.Cells[2, 5].Value = "RUC / Cédula:";
                ws.Cells[2, 6].Value = contrib.Ruc;

                string[] headers = { "#", "Documento", "Ejercicio", "Nombre archivo SRI", "Tamaño (bytes)", "Código MD5", "Estado" };
                for (int c = 0; c < headers.Length; c++)
                {
                    ws.Cells[4, c + 1].Value = headers[c];
                    ws.Cells[4, c + 1].Style.Font.Bold = true;
                    ws.Cells[4, c + 1].Style.Fill.PatternType = ExcelFillStyle.Solid;
                    ws.Cells[4, c + 1].Style.Fill.BackgroundColor.SetColor(System.Drawing.Color.FromArgb(12, 74, 110));
                    ws.Cells[4, c + 1].Style.Font.Color.SetColor(System.Drawing.Color.White);
                }

                int row = 5;
                int idx = 1;
                foreach (var it in items.Where(x => x.IncluibleEnPaquete))
                {
                    ws.Cells[row, 1].Value = idx++;
                    ws.Cells[row, 2].Value = it.NombreDocumento;
                    ws.Cells[row, 3].Value = it.AnioFiscal > 0 ? it.AnioFiscal.ToString(CultureInfo.InvariantCulture) : "General";
                    ws.Cells[row, 4].Value = it.NombreArchivoSri;
                    ws.Cells[row, 5].Value = it.TamanoBytes;
                    ws.Cells[row, 6].Value = it.Md5Calculado;
                    ws.Cells[row, 7].Value = it.EstadoIntegridad;
                    row++;
                }

                ws.Cells[ws.Dimension.Address].AutoFitColumns();
                return pkg.GetAsByteArray();
            }
        }

        public static void GenerarCartaCdYListadoMd5(
            ContextoOrdenRentaFlujoDto ctx,
            ClasificacionContableNaturalDto clasificacion,
            string cedula,
            int usuarioId,
            string usuarioNombre,
            string raizAplicacion)
        {
            var ctrl = ObtenerControlIntegridad(ctx, clasificacion, raizAplicacion);
            if (!ctrl.ListoParaCartaCd)
            {
                string msg = ctrl.FaltantesObligatorios.Count > 0
                    ? "Faltan documentos obligatorios: " + string.Join(", ", ctrl.FaltantesObligatorios)
                    : "Existen documentos observados o modificados tras el cálculo de integridad.";
                throw new InvalidOperationException(msg);
            }

            var contrib = RentaExpedienteDefinitivoService.ObtenerDatosCompletosContribuyente(ctx.ClienteId, ctx.OrdenId);
            string rucLimpio = Regex.Replace(contrib.Ruc ?? "contribuyente", @"[^0-9A-Za-z]", "");

            byte[] cartaBytes = GenerarCartaCdWordBytes(contrib, cedula);
            int idCarta = RentaNaturalesFlujoService.GuardarDocumentoNatural(
                ctx.OrdenId, ctx.VentaId, 0, "CARTA_CD_SRI",
                "Carta Certificacion Digital " + rucLimpio + ".docx", cartaBytes,
                RentaEmpresasFlujoService.EstadoCargado, null,
                "Carta CD Persona Natural generada.", null,
                usuarioId, usuarioNombre, raizAplicacion, RentaEmpresasFlujoService.AmbitoExpedienteFinal);

            byte[] excelBytes = GenerarListadoMd5ExcelBytes(contrib, ctrl.Items);
            int idExcel = RentaNaturalesFlujoService.GuardarDocumentoNatural(
                ctx.OrdenId, ctx.VentaId, 0, "LISTADO_MD5_EXCEL",
                "Listado Documentos Digitales MD5 " + rucLimpio + ".xlsx", excelBytes,
                RentaEmpresasFlujoService.EstadoCargado, null,
                "Listado MD5 Persona Natural generado.", null,
                usuarioId, usuarioNombre, raizAplicacion, RentaEmpresasFlujoService.AmbitoExpedienteFinal);

            var docsAct = RentaEmpresasFlujoService.ListarDocumentosContables(ctx.OrdenId);
            var regCarta = docsAct.FirstOrDefault(d => d.Id == idCarta && !string.IsNullOrEmpty(d.RutaArchivo));
            var regExcel = docsAct.FirstOrDefault(d => d.Id == idExcel && !string.IsNullOrEmpty(d.RutaArchivo));
            if (regCarta == null || regExcel == null)
                throw new InvalidOperationException("No se pudo confirmar el registro de la Carta CD o del Listado MD5 en el expediente.");

            string fisCarta = Cliente360DocumentosService.ResolverRuta(regCarta.RutaArchivo, raizAplicacion);
            string fisExcel = Cliente360DocumentosService.ResolverRuta(regExcel.RutaArchivo, raizAplicacion);
            if (!File.Exists(fisCarta) || new FileInfo(fisCarta).Length == 0 || !File.Exists(fisExcel) || new FileInfo(fisExcel).Length == 0)
                throw new InvalidOperationException("Los archivos de Carta CD o Listado MD5 no pudieron verificarse en el almacenamiento físico.");

            var man = new ManifiestoMd5OrdenDto
            {
                OrdenId = ctx.OrdenId,
                FechaGeneracionUtc = DateTime.UtcNow,
                VersionCartaCd = idCarta,
                VersionListadoExcel = idExcel,
                Md5CartaCd = RentaExpedienteDefinitivoService.CalcularMd5Bytes(cartaBytes),
                Md5ListadoExcel = RentaExpedienteDefinitivoService.CalcularMd5Bytes(excelBytes),
                Items = ctrl.Items.Where(x => x.IncluibleEnPaquete).ToList()
            };
            GuardarManifiesto(ctx.OrdenId, raizAplicacion, man);
        }

        public static byte[] PrepararPaqueteDefinitivoZip(
            ContextoOrdenRentaFlujoDto ctx,
            ClasificacionContableNaturalDto clasificacion,
            string raizAplicacion)
        {
            var ctrl = ObtenerControlIntegridad(ctx, clasificacion, raizAplicacion);
            if (!ctrl.ListoParaPaqueteFinal)
                throw new InvalidOperationException("El expediente no está completo o requiere regenerar Carta CD y Listado MD5.");

            var docs = RentaEmpresasFlujoService.ListarDocumentosContables(ctx.OrdenId);
            var docCarta = docs.FirstOrDefault(d => d.CodigoTipo == "CARTA_CD_SRI");
            var docExcel = docs.FirstOrDefault(d => d.CodigoTipo == "LISTADO_MD5_EXCEL");

            using (var ms = new MemoryStream())
            {
                using (var zip = new ZipArchive(ms, ZipArchiveMode.Create, true))
                {
                    var usados = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                    void AgregarArchivo(string rutaRel, string nombreEntrada)
                    {
                        if (string.IsNullOrEmpty(rutaRel)) return;
                        string fis = Cliente360DocumentosService.ResolverRuta(rutaRel, raizAplicacion);
                        if (!File.Exists(fis)) return;
                        string finalName = nombreEntrada;
                        int i = 2;
                        while (!usados.Add(finalName))
                        {
                            string b = Path.GetFileNameWithoutExtension(nombreEntrada);
                            string e = Path.GetExtension(nombreEntrada);
                            finalName = b + " (" + i++ + ")" + e;
                        }
                        var entry = zip.CreateEntry(finalName, System.IO.Compression.CompressionLevel.Optimal);
                        using (var es = entry.Open())
                        using (var fs = File.OpenRead(fis))
                            fs.CopyTo(es);
                    }

                    foreach (var it in ctrl.Items.Where(x => x.IncluibleEnPaquete))
                        AgregarArchivo(it.RutaArchivo, it.NombreArchivoSri);

                    if (docCarta != null) AgregarArchivo(docCarta.RutaArchivo, FormatearNombreSri("CARTA_CD_SRI", 0, docCarta.NombreArchivo));
                    if (docExcel != null) AgregarArchivo(docExcel.RutaArchivo, FormatearNombreSri("LISTADO_MD5_EXCEL", 0, docExcel.NombreArchivo));

                    var man = LeerManifiesto(ctx.OrdenId, raizAplicacion);
                    if (man != null)
                    {
                        var entry = zip.CreateEntry("Manifiesto Integridad MD5.json", System.IO.Compression.CompressionLevel.Optimal);
                        using (var sw = new StreamWriter(entry.Open()))
                            sw.Write(JsonConvert.SerializeObject(man, Formatting.Indented));
                    }
                }
                return ms.ToArray();
            }
        }

        private static string RutaManifiesto(int ordenId, string raiz)
        {
            string dir = Path.Combine(raiz, "Documentos", "OrdenesDevoluciones", ordenId.ToString(CultureInfo.InvariantCulture), "RENTA_NATURALES");
            if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
            return Path.Combine(dir, "manifiesto_md5.json");
        }

        private static void GuardarManifiesto(int ordenId, string raiz, ManifiestoMd5OrdenDto man)
        {
            File.WriteAllText(RutaManifiesto(ordenId, raiz), JsonConvert.SerializeObject(man, Formatting.Indented));
        }

        private static ManifiestoMd5OrdenDto LeerManifiesto(int ordenId, string raiz)
        {
            string p = RutaManifiesto(ordenId, raiz);
            if (!File.Exists(p)) return null;
            try { return JsonConvert.DeserializeObject<ManifiestoMd5OrdenDto>(File.ReadAllText(p)); }
            catch { return null; }
        }

        private static void ConfigurarPaginaA4(Body body)
        {
            body.AppendChild(new SectionProperties(
                new PageSize { Width = 11906U, Height = 16838U },
                new PageMargin { Top = 1440, Right = 1440, Bottom = 1440, Left = 1440 }));
        }

        private static void AgregarParrafo(Body body, string texto, JustificationValues align, bool bold, int pt, int afterTwips)
        {
            var rPr = new RunProperties(
                new RunFonts { Ascii = "Calibri", HighAnsi = "Calibri" },
                new DocumentFormat.OpenXml.Wordprocessing.FontSize { Val = (pt * 2).ToString(CultureInfo.InvariantCulture) });
            if (bold) rPr.Append(new Bold());

            var p = new Paragraph(
                new ParagraphProperties(
                    new Justification { Val = align },
                    new SpacingBetweenLines { After = afterTwips.ToString(CultureInfo.InvariantCulture), Line = "276", LineRule = LineSpacingRuleValues.Auto }),
                new Run(rPr, new Text(texto ?? string.Empty) { Space = SpaceProcessingModeValues.Preserve }));
            body.AppendChild(p);
        }

        private static TableCell CrearCelda(string texto, bool header, JustificationValues align)
        {
            var tcPr = new TableCellProperties(
                new TableCellMargin(
                    new TopMargin { Width = "80", Type = TableWidthUnitValues.Dxa },
                    new BottomMargin { Width = "80", Type = TableWidthUnitValues.Dxa },
                    new LeftMargin { Width = "120", Type = TableWidthUnitValues.Dxa },
                    new RightMargin { Width = "120", Type = TableWidthUnitValues.Dxa }));
            if (header)
                tcPr.Append(new Shading { Val = ShadingPatternValues.Clear, Fill = "0C4A6E" });

            var rPr = new RunProperties(
                new RunFonts { Ascii = "Calibri", HighAnsi = "Calibri" },
                new DocumentFormat.OpenXml.Wordprocessing.FontSize { Val = "20" });
            if (header)
            {
                rPr.Append(new Bold());
                rPr.Append(new Color { Val = "FFFFFF" });
            }

            return new TableCell(
                tcPr,
                new Paragraph(
                    new ParagraphProperties(new Justification { Val = align }, new SpacingBetweenLines { After = "0" }),
                    new Run(rPr, new Text(texto ?? string.Empty) { Space = SpaceProcessingModeValues.Preserve })));
        }
    }
}
