using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using System.Xml;
using AspxMvc.Clases;

namespace AspxMvc.GestionTributaria
{
    public sealed class SriXmlImpuestoLinea
    {
        public string CodigoImpuesto { get; set; }
        public string CodigoPorcentaje { get; set; }
        public int Tarifa { get; set; }
        public decimal BaseImponible { get; set; }
        public decimal Valor { get; set; }
    }

    public sealed class SriXmlImportItemResult
    {
        public string ArchivoOrigen { get; set; }
        public string TipoDocumento { get; set; }
        public string VersionXml { get; set; }
        public bool EsAutorizacion { get; set; }
        public string EstadoAutorizacion { get; set; }
        public string RucEmisor { get; set; }
        public string RazonSocialEmisor { get; set; }
        public string IdentificacionComprador { get; set; }
        public string RazonSocial { get; set; }
        public string FechaEmision { get; set; }
        public string Serie { get; set; }
        public string NumFactura { get; set; }
        public string NumeroFactura { get; set; }
        public string ClaveAcceso { get; set; }
        public decimal BaseImponible { get; set; }
        public decimal Iva { get; set; }
        public decimal Total { get; set; }
        public string Estado { get; set; }
        public string Detalle { get; set; }
        public int FilasIncorporadas { get; set; }
        public List<SriXmlImpuestoLinea> Impuestos { get; set; } = new List<SriXmlImpuestoLinea>();
        internal DateTime? FechaEmisionDt { get; set; }
        internal string ConceptoPrincipal { get; set; }
        internal List<string> DetallesDescripcion { get; set; } = new List<string>();
        internal List<SriXmlImpuestoLinea> ImpuestosParaGuardar { get; set; } = new List<SriXmlImpuestoLinea>();
    }

    public sealed class SriXmlImportResumen
    {
        public int ArchivosSeleccionados { get; set; }
        public int XmlIdentificados { get; set; }
        public int FacturasValidas { get; set; }
        public int FacturasIncorporadas { get; set; }
        public int Duplicados { get; set; }
        public int Rechazados { get; set; }
        public int ErroresLectura { get; set; }
        public int NoAutorizados { get; set; }
        public int TiposNoAdmitidos { get; set; }
        public int FilasCreadas { get; set; }
    }

    public sealed class SriXmlImportBatchResult
    {
        public bool Exitoso { get; set; }
        public string Modo { get; set; }
        public string Mensaje { get; set; }
        public SriXmlImportResumen Resumen { get; set; } = new SriXmlImportResumen();
        public List<SriXmlImportItemResult> Items { get; set; } = new List<SriXmlImportItemResult>();
    }

    public sealed class SriXmlArchivoEntrada
    {
        public string NombreArchivo { get; set; }
        public byte[] Contenido { get; set; }
    }

    /// <summary>
    /// Servicio independiente y seguro para importación de facturas electrónicas XML / ZIP del SRI
    /// hacia la tabla existente gtingresos / gtIngresoDetalle.
    /// No modifica ningún componente de automatización SRI.
    /// </summary>
    public class SriFacturaXmlImportService
    {
        public const int MaxXmlBytes = 5 * 1024 * 1024;           // 5 MB por XML
        public const int MaxZipBytes = 25 * 1024 * 1024;          // 25 MB por ZIP
        public const int MaxTotalUncompressedBytes = 50 * 1024 * 1024; // 50 MB total descomprimido
        public const int MaxZipEntries = 200;                     // Máx. archivos por ZIP
        public const int MaxZipDepth = 5;                         // Máx. profundidad de carpetas
        public const double MaxCompressionRatio = 100.0;          // Protección contra ZIP bombs

        private static readonly HashSet<string> ExtensionesPeligrosas = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            ".exe", ".dll", ".bat", ".cmd", ".ps1", ".vbs", ".js", ".msi", ".scr", ".com", ".jar", ".sh", ".aspx", ".ashx", ".cs", ".config"
        };

        public SriXmlImportBatchResult ProcesarLote(
            IEnumerable<SriXmlArchivoEntrada> archivos,
            string connStr,
            int idMovimiento,
            int idServicio,
            int idCliente,
            int idUser,
            bool confirmarPersistencia)
        {
            var result = new SriXmlImportBatchResult
            {
                Exitoso = true,
                Modo = confirmarPersistencia ? "confirm" : "preview"
            };

            var listaArchivos = (archivos ?? Enumerable.Empty<SriXmlArchivoEntrada>()).ToList();
            result.Resumen.ArchivosSeleccionados = listaArchivos.Count;

            if (listaArchivos.Count == 0)
            {
                result.Exitoso = false;
                result.Mensaje = "No se seleccionaron archivos.";
                return result;
            }

            // Obtener RUC/cédula del contribuyente dueño del movimiento
            string rucContribuyente = string.Empty;
            using (var connInfo = new SqlConnection(connStr))
            {
                connInfo.Open();
                using (var cmd = new SqlCommand("SELECT numeroIdentificacion FROM CLIENTES WHERE codCliente = @idCli", connInfo))
                {
                    cmd.Parameters.AddWithValue("@idCli", idCliente);
                    object val = cmd.ExecuteScalar();
                    if (val != null && val != DBNull.Value)
                        rucContribuyente = val.ToString().Trim();
                }
            }

            // 1. Expandir entradas (XML individuales o ZIPs) de forma segura en memoria
            var xmlEntries = new List<SriXmlArchivoEntrada>();
            foreach (var archivo in listaArchivos)
            {
                string nombre = Path.GetFileName(archivo.NombreArchivo ?? string.Empty);
                string ext = Path.GetExtension(nombre).ToLowerInvariant();

                if (archivo.Contenido == null || archivo.Contenido.Length == 0)
                {
                    result.Items.Add(CrearError(nombre, "ERROR DE LECTURA", "El archivo está vacío."));
                    result.Resumen.ErroresLectura++;
                    continue;
                }

                if (ext == ".zip")
                {
                    if (archivo.Contenido.Length > MaxZipBytes)
                    {
                        result.Items.Add(CrearError(nombre, "RECHAZADO", "El archivo ZIP excede el tamaño máximo permitido (25 MB)."));
                        result.Resumen.Rechazados++;
                        continue;
                    }
                    ExtraerZipSeguro(archivo, xmlEntries, result);
                }
                else if (ext == ".xml")
                {
                    if (archivo.Contenido.Length > MaxXmlBytes)
                    {
                        result.Items.Add(CrearError(nombre, "RECHAZADO", "El archivo XML excede el tamaño máximo permitido (5 MB)."));
                        result.Resumen.Rechazados++;
                        continue;
                    }
                    xmlEntries.Add(archivo);
                }
                else
                {
                    result.Items.Add(CrearError(nombre, "TIPO NO ADMITIDO", "Extensión no permitida (" + ext + "). Solo se admiten archivos .xml y .zip."));
                    result.Resumen.TiposNoAdmitidos++;
                }
            }

            result.Resumen.XmlIdentificados = xmlEntries.Count;

            // 2. Parsear y validar cada XML independientemente
            var clavesVistasLote = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var slicesVistosLote = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            foreach (var entry in xmlEntries)
            {
                var item = ParsearYValidarXml(entry, rucContribuyente);
                result.Items.Add(item);

                if (item.Estado != "VALIDO")
                {
                    ContabilizarEstado(result.Resumen, item.Estado);
                    continue;
                }

                // Verificar duplicado dentro del mismo lote por clave de acceso
                if (!string.IsNullOrEmpty(item.ClaveAcceso) && !clavesVistasLote.Add(item.ClaveAcceso))
                {
                    item.Estado = "DUPLICADO";
                    item.Detalle = "Clave de acceso duplicada dentro del mismo lote.";
                    result.Resumen.Duplicados++;
                    continue;
                }

                // Verificar duplicado dentro del mismo lote por (serie, numFactura, ruc, tarifa)
                bool todasDuplicadasLote = true;
                var nuevasImp = new List<SriXmlImpuestoLinea>();
                foreach (var imp in item.ImpuestosParaGuardar)
                {
                    string sliceKey = $"{item.Serie}|{item.NumFactura}|{item.IdentificacionComprador}|{imp.Tarifa}";
                    if (slicesVistosLote.Add(sliceKey))
                    {
                        nuevasImp.Add(imp);
                        todasDuplicadasLote = false;
                    }
                }
                if (todasDuplicadasLote)
                {
                    item.Estado = "DUPLICADO";
                    item.Detalle = "Factura duplicada dentro del mismo lote (serie/número/comprador/tarifa).";
                    result.Resumen.Duplicados++;
                    continue;
                }
                item.ImpuestosParaGuardar = nuevasImp;
            }

            // 3. Verificar duplicados contra la BD y (si confirmarPersistencia) persistir
            int totalImportadosFacturas = 0;
            int totalFilasInsertadas = 0;

            using (var conn = new SqlConnection(connStr))
            {
                conn.Open();

                foreach (var item in result.Items.Where(i => i.Estado == "VALIDO"))
                {
                    var pendientes = new List<SriXmlImpuestoLinea>();
                    int duplicadasBd = 0;

                    foreach (var imp in item.ImpuestosParaGuardar)
                    {
                        if (ExisteEnBaseDatos(conn, null, idMovimiento, item.Serie, item.NumFactura, item.IdentificacionComprador, imp.Tarifa))
                        {
                            duplicadasBd++;
                        }
                        else
                        {
                            pendientes.Add(imp);
                        }
                    }

                    if (pendientes.Count == 0)
                    {
                        item.Estado = "DUPLICADO";
                        item.Detalle = "Ya existe registrada en este período (manual, Excel o SRI).";
                        result.Resumen.Duplicados++;
                        continue;
                    }

                    item.ImpuestosParaGuardar = pendientes;
                    result.Resumen.FacturasValidas++;

                    if (!confirmarPersistencia)
                    {
                        item.Estado = "PENDIENTE DE VALIDACIÓN";
                        item.Detalle = duplicadasBd > 0
                            ? $"Lista para importar ({pendientes.Count} tarifa(s) nueva(s); {duplicadasBd} ya existente(s))."
                            : $"Lista para importar ({pendientes.Count} tarifa(s) IVA).";
                        continue;
                    }

                    // Persistir una factura en su propia transacción para aislar errores individuales
                    using (var tx = conn.BeginTransaction())
                    {
                        try
                        {
                            int filasDoc = 0;
                            var insertedIds = new List<int>();
                            foreach (var imp in item.ImpuestosParaGuardar)
                            {
                                // Re-validación dentro de transacción para evitar duplicados concurrentes
                                if (ExisteEnBaseDatos(conn, tx, idMovimiento, item.Serie, item.NumFactura, item.IdentificacionComprador, imp.Tarifa))
                                    continue;

                                int newId = InsertarFacturaSlice(conn, tx, item, imp, idMovimiento, idServicio, idCliente, idUser);
                                if (newId > 0)
                                {
                                    filasDoc++;
                                    insertedIds.Add(newId);
                                    InsertarDetalles(conn, tx, newId, item.DetallesDescripcion);
                                }
                            }

                            tx.Commit();

                            if (filasDoc > 0)
                            {
                                item.FilasIncorporadas = filasDoc;
                                item.Estado = "PROCESADO";
                                item.Detalle = $"Incorporada correctamente ({filasDoc} registro(s) por tarifa IVA).";
                                totalImportadosFacturas++;
                                totalFilasInsertadas += filasDoc;

                                // Hook contable existente (mismo patrón que ImportIngresosExcel.ashx.cs)
                                foreach (var secId in insertedIds)
                                {
                                    try { ContabilidadTributariaService.ContabilizarFacturaVenta(secId, idUser); } catch { }
                                }
                            }
                            else
                            {
                                item.Estado = "DUPLICADO";
                                item.Detalle = "Ya existe registrada (detectada en verificación transaccional).";
                                result.Resumen.Duplicados++;
                                result.Resumen.FacturasValidas--;
                            }
                        }
                        catch (Exception ex)
                        {
                            try { tx.Rollback(); } catch { }
                            item.Estado = "ERROR DE LECTURA";
                            item.Detalle = "Error al guardar en base de datos: " + ex.Message;
                            result.Resumen.ErroresLectura++;
                            result.Resumen.FacturasValidas--;
                        }
                    }
                }

                if (confirmarPersistencia && totalImportadosFacturas > 0)
                {
                    try
                    {
                        Cliente360ActividadService.Registrar(
                            conn,
                            null,
                            idCliente,
                            idUser,
                            "Facturas XML/ZIP importadas",
                            $"{totalImportadosFacturas} factura(s) ({totalFilasInsertadas} registro(s) por tarifa) incorporadas desde XML/ZIP.");
                    }
                    catch { }
                }
            }

            result.Resumen.FacturasIncorporadas = totalImportadosFacturas;
            result.Resumen.FilasCreadas = totalFilasInsertadas;
            result.Mensaje = confirmarPersistencia
                ? $"Importación finalizada: {totalImportadosFacturas} factura(s) incorporada(s), {result.Resumen.Duplicados} duplicada(s), {result.Resumen.Rechazados + result.Resumen.ErroresLectura + result.Resumen.NoAutorizados + result.Resumen.TiposNoAdmitidos} no importada(s)."
                : $"Vista previa generada: {result.Resumen.FacturasValidas} factura(s) válida(s) lista(s) para importar.";

            return result;
        }

        private void ExtraerZipSeguro(SriXmlArchivoEntrada zipArchivo, List<SriXmlArchivoEntrada> xmlEntries, SriXmlImportBatchResult result)
        {
            string nombreZip = Path.GetFileName(zipArchivo.NombreArchivo ?? "archivo.zip");
            try
            {
                using (var ms = new MemoryStream(zipArchivo.Contenido, false))
                using (var archive = new ZipArchive(ms, ZipArchiveMode.Read))
                {
                    if (archive.Entries.Count > MaxZipEntries)
                    {
                        result.Items.Add(CrearError(nombreZip, "RECHAZADO", $"El ZIP contiene demasiados archivos ({archive.Entries.Count}). Máximo permitido: {MaxZipEntries}."));
                        result.Resumen.Rechazados++;
                        return;
                    }

                    long totalBytesDescomprimidos = 0;

                    foreach (var entry in archive.Entries)
                    {
                        // Ignorar carpetas vacías
                        if (string.IsNullOrEmpty(entry.Name) && (entry.FullName.EndsWith("/") || entry.FullName.EndsWith("\\")))
                            continue;

                        string normalizedPath = (entry.FullName ?? string.Empty).Replace('\\', '/');
                        string displayName = $"{nombreZip} -> {normalizedPath}";

                        // Protección contra Zip Slip / rutas absolutas
                        if (normalizedPath.Contains("..") || normalizedPath.StartsWith("/") || Path.IsPathRooted(normalizedPath))
                        {
                            result.Items.Add(CrearError(displayName, "RECHAZADO", "Ruta insegura detectada dentro del ZIP (Zip Slip bloqueado)."));
                            result.Resumen.Rechazados++;
                            continue;
                        }

                        // Control de profundidad de carpetas
                        int depth = normalizedPath.Count(c => c == '/');
                        if (depth > MaxZipDepth)
                        {
                            result.Items.Add(CrearError(displayName, "RECHAZADO", $"Profundidad de carpetas excesiva (máximo {MaxZipDepth})."));
                            result.Resumen.Rechazados++;
                            continue;
                        }

                        string ext = Path.GetExtension(entry.Name).ToLowerInvariant();
                        if (ExtensionesPeligrosas.Contains(ext))
                        {
                            result.Items.Add(CrearError(displayName, "TIPO NO ADMITIDO", "Archivo ejecutable/peligroso omitido por seguridad."));
                            result.Resumen.TiposNoAdmitidos++;
                            continue;
                        }

                        if (ext != ".xml")
                        {
                            result.Items.Add(CrearError(displayName, "TIPO NO ADMITIDO", $"Se omitió archivo no XML ({(string.IsNullOrEmpty(ext) ? "sin extensión" : ext)})."));
                            result.Resumen.TiposNoAdmitidos++;
                            continue;
                        }

                        // Protección contra ZIP bombs (tamaño y ratio)
                        if (entry.Length > MaxXmlBytes)
                        {
                            result.Items.Add(CrearError(displayName, "RECHAZADO", "El XML dentro del ZIP excede el límite de 5 MB."));
                            result.Resumen.Rechazados++;
                            continue;
                        }

                        if (entry.CompressedLength > 0 && (entry.Length / (double)entry.CompressedLength) > MaxCompressionRatio)
                        {
                            result.Items.Add(CrearError(displayName, "RECHAZADO", "Posible ZIP bomb detectado (ratio de compresión excesivo)."));
                            result.Resumen.Rechazados++;
                            continue;
                        }

                        byte[] entryBytes;
                        using (var entryStream = entry.Open())
                        using (var outMs = new MemoryStream())
                        {
                            var buffer = new byte[8192];
                            int read;
                            long written = 0;
                            while ((read = entryStream.Read(buffer, 0, buffer.Length)) > 0)
                            {
                                written += read;
                                totalBytesDescomprimidos += read;
                                if (written > MaxXmlBytes || totalBytesDescomprimidos > MaxTotalUncompressedBytes)
                                {
                                    throw new InvalidDataException("El contenido descomprimido del ZIP excede el límite de seguridad permitido.");
                                }
                                outMs.Write(buffer, 0, read);
                            }
                            entryBytes = outMs.ToArray();
                        }

                        xmlEntries.Add(new SriXmlArchivoEntrada
                        {
                            NombreArchivo = displayName,
                            Contenido = entryBytes
                        });
                    }
                }
            }
            catch (InvalidDataException ex)
            {
                result.Items.Add(CrearError(nombreZip, "ERROR DE LECTURA", "Archivo ZIP dañado o no válido: " + ex.Message));
                result.Resumen.ErroresLectura++;
            }
            catch (Exception ex)
            {
                result.Items.Add(CrearError(nombreZip, "ERROR DE LECTURA", "No se pudo leer el archivo ZIP: " + ex.Message));
                result.Resumen.ErroresLectura++;
            }
        }

        private SriXmlImportItemResult ParsearYValidarXml(SriXmlArchivoEntrada entry, string rucContribuyente)
        {
            var item = new SriXmlImportItemResult
            {
                ArchivoOrigen = entry.NombreArchivo,
                Estado = "ERROR DE LECTURA"
            };

            try
            {
                string rawXml = LeerTextoXml(entry.Contenido);
                if (string.IsNullOrWhiteSpace(rawXml) || !rawXml.TrimStart().StartsWith("<"))
                {
                    item.Detalle = "El contenido del archivo no corresponde a un XML válido.";
                    return item;
                }

                var doc = CargarXmlSeguro(rawXml);
                XmlElement root = doc.DocumentElement;
                if (root == null)
                {
                    item.Detalle = "XML sin nodo raíz.";
                    return item;
                }

                XmlDocument facturaDoc = doc;
                string rootName = root.LocalName;

                // Detectar envoltorio <autorizacion>
                if (string.Equals(rootName, "autorizacion", StringComparison.OrdinalIgnoreCase))
                {
                    item.EsAutorizacion = true;
                    item.EstadoAutorizacion = ObtenerTextoNodo(doc, "estado");
                    string numAut = ObtenerTextoNodo(doc, "numeroAutorizacion");

                    if (!string.IsNullOrWhiteSpace(item.EstadoAutorizacion) &&
                        !string.Equals(item.EstadoAutorizacion.Trim(), "AUTORIZADO", StringComparison.OrdinalIgnoreCase))
                    {
                        item.Estado = "NO AUTORIZADO";
                        item.ClaveAcceso = numAut;
                        item.Detalle = $"Comprobante con estado SRI '{item.EstadoAutorizacion}'. Solo se importan comprobantes AUTORIZADOS.";
                        return item;
                    }

                    string comprobanteInner = ObtenerTextoNodo(doc, "comprobante");
                    if (string.IsNullOrWhiteSpace(comprobanteInner))
                    {
                        item.Estado = "RECHAZADO";
                        item.Detalle = "El XML de autorización no contiene el nodo <comprobante> con el documento interno.";
                        return item;
                    }

                    facturaDoc = CargarXmlSeguro(comprobanteInner);
                    if (facturaDoc.DocumentElement == null)
                    {
                        item.Estado = "RECHAZADO";
                        item.Detalle = "El nodo <comprobante> interno no contiene un XML válido.";
                        return item;
                    }
                    rootName = facturaDoc.DocumentElement.LocalName;
                }

                item.TipoDocumento = rootName;
                item.VersionXml = facturaDoc.DocumentElement.GetAttribute("version");

                // Validar tipo de documento: solo <factura> (codDoc 01)
                if (!string.Equals(rootName, "factura", StringComparison.OrdinalIgnoreCase))
                {
                    item.Estado = "TIPO NO ADMITIDO";
                    item.Detalle = TraducirTipoNoAdmitido(rootName);
                    return item;
                }

                XmlNode infoTrib = BuscarNodoLocal(facturaDoc, "infoTributaria");
                XmlNode infoFac = BuscarNodoLocal(facturaDoc, "infoFactura");
                if (infoTrib == null || infoFac == null)
                {
                    item.Estado = "RECHAZADO";
                    item.Detalle = "Estructura incompleta: faltan nodos obligatorios infoTributaria o infoFactura.";
                    return item;
                }

                string codDoc = ObtenerTextoHijo(infoTrib, "codDoc");
                if (!string.IsNullOrEmpty(codDoc) && codDoc != "01")
                {
                    item.Estado = "TIPO NO ADMITIDO";
                    item.Detalle = $"Código de documento SRI '{codDoc}' no corresponde a Factura (01).";
                    return item;
                }

                item.RucEmisor = ObtenerTextoHijo(infoTrib, "ruc");
                item.RazonSocialEmisor = ObtenerTextoHijo(infoTrib, "razonSocial");
                item.ClaveAcceso = ObtenerTextoHijo(infoTrib, "claveAcceso");
                string estab = ObtenerTextoHijo(infoTrib, "estab");
                string ptoEmi = ObtenerTextoHijo(infoTrib, "ptoEmi");
                string secuencial = ObtenerTextoHijo(infoTrib, "secuencial");

                if (string.IsNullOrWhiteSpace(item.RucEmisor) || item.RucEmisor.Length != 13 || !item.RucEmisor.All(char.IsDigit))
                {
                    item.Estado = "RECHAZADO";
                    item.Detalle = "RUC del emisor ausente o con formato inválido.";
                    return item;
                }

                if (!string.IsNullOrEmpty(item.ClaveAcceso) && (item.ClaveAcceso.Length != 49 || !item.ClaveAcceso.All(char.IsDigit)))
                {
                    item.Estado = "RECHAZADO";
                    item.Detalle = "La clave de acceso no tiene el formato válido de 49 dígitos.";
                    return item;
                }

                if (string.IsNullOrWhiteSpace(estab) || estab.Length != 3 || !estab.All(char.IsDigit) ||
                    string.IsNullOrWhiteSpace(ptoEmi) || ptoEmi.Length != 3 || !ptoEmi.All(char.IsDigit) ||
                    string.IsNullOrWhiteSpace(secuencial) || !secuencial.All(char.IsDigit))
                {
                    item.Estado = "RECHAZADO";
                    item.Detalle = "Establecimiento, punto de emisión o secuencial inválidos.";
                    return item;
                }

                // Validar que la factura emitida pertenezca al contribuyente seleccionado en el CRM
                if (!string.IsNullOrEmpty(rucContribuyente) && rucContribuyente.Length >= 10)
                {
                    if (!string.Equals(rucContribuyente.Substring(0, 10), item.RucEmisor.Substring(0, 10), StringComparison.Ordinal))
                    {
                        item.Estado = "RECHAZADO";
                        item.Detalle = $"El RUC emisor ({item.RucEmisor}) no coincide con el contribuyente del período ({rucContribuyente}).";
                        return item;
                    }
                }

                item.Serie = estab + ptoEmi;
                item.NumFactura = secuencial.PadLeft(9, '0');
                item.NumeroFactura = $"{estab}-{ptoEmi}-{item.NumFactura}";

                string fechaTexto = ObtenerTextoHijo(infoFac, "fechaEmision");
                if (!DateTime.TryParseExact(fechaTexto, "dd/MM/yyyy", CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime fechaEmision))
                {
                    item.Estado = "RECHAZADO";
                    item.Detalle = $"Fecha de emisión inválida o ausente ('{fechaTexto}'). Formato esperado: dd/MM/yyyy.";
                    return item;
                }
                item.FechaEmisionDt = fechaEmision;
                item.FechaEmision = fechaEmision.ToString("dd/MM/yyyy");

                item.IdentificacionComprador = ObtenerTextoHijo(infoFac, "identificacionComprador");
                item.RazonSocial = ObtenerTextoHijo(infoFac, "razonSocialComprador");
                if (string.IsNullOrWhiteSpace(item.IdentificacionComprador))
                {
                    item.Estado = "RECHAZADO";
                    item.Detalle = "Identificación del comprador ausente.";
                    return item;
                }
                if (string.IsNullOrWhiteSpace(item.RazonSocial))
                    item.RazonSocial = "CONSUMIDOR FINAL";

                decimal totalSinImpuestos = ParseDecimal(ObtenerTextoHijo(infoFac, "totalSinImpuestos"));
                decimal importeTotal = ParseDecimal(ObtenerTextoHijo(infoFac, "importeTotal"));
                item.Total = importeTotal;

                // Detalles de productos/servicios -> Concepto y GTINGRESODETALLE
                var detallesNode = BuscarNodoLocal(facturaDoc, "detalles");
                if (detallesNode != null)
                {
                    foreach (XmlNode det in detallesNode.ChildNodes)
                    {
                        if (!string.Equals(det.LocalName, "detalle", StringComparison.OrdinalIgnoreCase)) continue;
                        string desc = ObtenerTextoHijo(det, "descripcion");
                        if (!string.IsNullOrWhiteSpace(desc))
                        {
                            desc = desc.Trim();
                            item.DetallesDescripcion.Add(desc);
                            if (string.IsNullOrEmpty(item.ConceptoPrincipal))
                                item.ConceptoPrincipal = desc;
                        }
                    }
                }
                if (string.IsNullOrWhiteSpace(item.ConceptoPrincipal))
                    item.ConceptoPrincipal = "Sin descripción";

                // Impuestos IVA: fuente principal = infoFactura/totalConImpuestos/totalImpuesto (codigo = 2)
                var impuestosRaw = ExtraerImpuestosIva(infoFac, detallesNode);
                if (impuestosRaw.Count == 0)
                {
                    // Fallback seguro si un XML no incluye bloque totalImpuesto para IVA
                    impuestosRaw.Add(new SriXmlImpuestoLinea
                    {
                        CodigoImpuesto = "2",
                        CodigoPorcentaje = "0",
                        Tarifa = 0,
                        BaseImponible = totalSinImpuestos,
                        Valor = 0m
                    });
                }

                // Agrupar por tarifa resuelta para evitar duplicación cuando hay múltiples códigos de igual tasa
                var agrupados = impuestosRaw
                    .GroupBy(x => x.Tarifa)
                    .Select(g => new SriXmlImpuestoLinea
                    {
                        CodigoImpuesto = "2",
                        CodigoPorcentaje = g.First().CodigoPorcentaje,
                        Tarifa = g.Key,
                        BaseImponible = decimal.Round(g.Sum(x => x.BaseImponible), 2),
                        Valor = decimal.Round(g.Sum(x => x.Valor), 2)
                    })
                    .OrderByDescending(x => x.Tarifa)
                    .ToList();

                // Si existen bases > 0, descartar filas fantasma 0.00 / 0.00 (muy comunes en SRI v2.1.0)
                var noCero = agrupados.Where(x => x.BaseImponible != 0m || x.Valor != 0m).ToList();
                var finales = noCero.Count > 0 ? noCero : agrupados;

                item.Impuestos = finales;
                item.ImpuestosParaGuardar = finales.ToList();
                item.BaseImponible = decimal.Round(finales.Sum(x => x.BaseImponible), 2);
                item.Iva = decimal.Round(finales.Sum(x => x.Valor), 2);

                item.Estado = "VALIDO";
                item.Detalle = $"Factura válida (v{(string.IsNullOrEmpty(item.VersionXml) ? "?" : item.VersionXml)}).";
                return item;
            }
            catch (XmlException ex)
            {
                item.Estado = "ERROR DE LECTURA";
                item.Detalle = "XML malformado o rechazado por seguridad: " + ex.Message;
                return item;
            }
            catch (Exception ex)
            {
                item.Estado = "ERROR DE LECTURA";
                item.Detalle = "Error al procesar el documento: " + ex.Message;
                return item;
            }
        }

        private List<SriXmlImpuestoLinea> ExtraerImpuestosIva(XmlNode infoFac, XmlNode detallesNode)
        {
            var result = new List<SriXmlImpuestoLinea>();
            var totalConImp = BuscarHijoLocal(infoFac, "totalConImpuestos");

            if (totalConImp != null)
            {
                foreach (XmlNode imp in totalConImp.ChildNodes)
                {
                    if (!string.Equals(imp.LocalName, "totalImpuesto", StringComparison.OrdinalIgnoreCase)) continue;
                    string codigo = ObtenerTextoHijo(imp, "codigo");
                    // 2 = IVA (ignorar 3=ICE, 5=IRBPNR)
                    if (codigo != "2") continue;

                    string codPorc = ObtenerTextoHijo(imp, "codigoPorcentaje");
                    string tarifaTxt = ObtenerTextoHijo(imp, "tarifa");
                    decimal baseImp = ParseDecimal(ObtenerTextoHijo(imp, "baseImponible"));
                    decimal valor = ParseDecimal(ObtenerTextoHijo(imp, "valor"));

                    result.Add(new SriXmlImpuestoLinea
                    {
                        CodigoImpuesto = codigo,
                        CodigoPorcentaje = codPorc,
                        Tarifa = ResolverTarifaIva(codPorc, tarifaTxt),
                        BaseImponible = baseImp,
                        Valor = valor
                    });
                }
            }

            // Solo usar impuestos por línea como fallback si no existe totalConImpuestos con IVA
            if (result.Count == 0 && detallesNode != null)
            {
                foreach (XmlNode det in detallesNode.ChildNodes)
                {
                    if (!string.Equals(det.LocalName, "detalle", StringComparison.OrdinalIgnoreCase)) continue;
                    var impsNode = BuscarHijoLocal(det, "impuestos");
                    if (impsNode == null) continue;

                    foreach (XmlNode imp in impsNode.ChildNodes)
                    {
                        if (!string.Equals(imp.LocalName, "impuesto", StringComparison.OrdinalIgnoreCase)) continue;
                        string codigo = ObtenerTextoHijo(imp, "codigo");
                        if (codigo != "2") continue;

                        string codPorc = ObtenerTextoHijo(imp, "codigoPorcentaje");
                        string tarifaTxt = ObtenerTextoHijo(imp, "tarifa");
                        decimal baseImp = ParseDecimal(ObtenerTextoHijo(imp, "baseImponible"));
                        decimal valor = ParseDecimal(ObtenerTextoHijo(imp, "valor"));

                        result.Add(new SriXmlImpuestoLinea
                        {
                            CodigoImpuesto = codigo,
                            CodigoPorcentaje = codPorc,
                            Tarifa = ResolverTarifaIva(codPorc, tarifaTxt),
                            BaseImponible = baseImp,
                            Valor = valor
                        });
                    }
                }
            }

            return result;
        }

        private static int ResolverTarifaIva(string codigoPorcentaje, string tarifaTexto)
        {
            if (!string.IsNullOrWhiteSpace(tarifaTexto))
            {
                decimal parsed = ParseDecimal(tarifaTexto);
                if (parsed >= 0m && parsed <= 100m)
                    return (int)Math.Round(parsed, 0, MidpointRounding.AwayFromZero);
            }

            switch ((codigoPorcentaje ?? string.Empty).Trim())
            {
                case "0": return 0;
                case "2": return 12;
                case "3": return 14;
                case "4": return 15;
                case "5": return 5;
                case "6": return 0; // No objeto de IVA
                case "7": return 0; // Exento de IVA
                case "8": return 8;
                case "10": return 13;
                default: return 0;
            }
        }

        private static bool ExisteEnBaseDatos(SqlConnection conn, SqlTransaction tx, int idMovimiento, string serie, string numFactura, string ruc, int tarifa)
        {
            const string sql = @"SELECT COUNT(1)
                                 FROM gtingresos
                                 WHERE idMovimiento = @idMov
                                   AND serie = @serie
                                   AND numFactura = @numFactura
                                   AND ruc = @ruc
                                   AND tarifa = @tarifa
                                   AND estado = 1";
            using (var cmd = new SqlCommand(sql, conn, tx))
            {
                cmd.Parameters.AddWithValue("@idMov", idMovimiento);
                cmd.Parameters.AddWithValue("@serie", serie ?? string.Empty);
                cmd.Parameters.AddWithValue("@numFactura", numFactura ?? string.Empty);
                cmd.Parameters.AddWithValue("@ruc", ruc ?? string.Empty);
                cmd.Parameters.AddWithValue("@tarifa", tarifa);
                return Convert.ToInt32(cmd.ExecuteScalar()) > 0;
            }
        }

        private static int InsertarFacturaSlice(
            SqlConnection conn,
            SqlTransaction tx,
            SriXmlImportItemResult item,
            SriXmlImpuestoLinea imp,
            int idMovimiento,
            int idServicio,
            int idCliente,
            int idUser)
        {
            int numDocumento = 0;
            int.TryParse(item.NumFactura, out numDocumento);

            string concepto = Truncar(item.ConceptoPrincipal, 500);
            string razonSocial = Truncar(item.RazonSocial, 150);
            string rucComprador = Truncar(item.IdentificacionComprador, 15);

            const string sql = @"INSERT INTO gtingresos
                (idMovimiento, idServicio, idCliente, serie, numFactura, fechaEmision, ruc, razonSocial,
                 concepto, casilla, tarifa, base, valorAlIva, ventasCredIva, valorIva, anulados,
                 estado, idUserIngreso, numDocumento, tipo, credito)
                VALUES
                (@idMovimiento, @idServicio, @idCliente, @serie, @numFactura, @fechaEmision, @ruc, @razonSocial,
                 @concepto, @casilla, @tarifa, @base, @valorAlIva, @ventasCredIva, @valorIva, @anulados,
                 @estado, @idUserIngreso, @numDocumento, @tipo, @credito);
                SELECT CAST(SCOPE_IDENTITY() AS INT);";

            using (var cmd = new SqlCommand(sql, conn, tx))
            {
                cmd.Parameters.AddWithValue("@idMovimiento", idMovimiento);
                cmd.Parameters.AddWithValue("@idServicio", idServicio);
                cmd.Parameters.AddWithValue("@idCliente", idCliente);
                cmd.Parameters.AddWithValue("@serie", item.Serie);
                cmd.Parameters.AddWithValue("@numFactura", item.NumFactura);
                cmd.Parameters.AddWithValue("@fechaEmision", item.FechaEmisionDt.HasValue ? (object)item.FechaEmisionDt.Value : DBNull.Value);
                cmd.Parameters.AddWithValue("@ruc", rucComprador);
                cmd.Parameters.AddWithValue("@razonSocial", razonSocial);
                cmd.Parameters.AddWithValue("@concepto", concepto);
                cmd.Parameters.AddWithValue("@casilla", string.Empty);
                cmd.Parameters.AddWithValue("@tarifa", imp.Tarifa);
                cmd.Parameters.AddWithValue("@base", imp.BaseImponible);
                cmd.Parameters.AddWithValue("@valorAlIva", imp.Valor);
                cmd.Parameters.AddWithValue("@ventasCredIva", 0m);
                cmd.Parameters.AddWithValue("@valorIva", 0m);
                cmd.Parameters.AddWithValue("@anulados", false);
                cmd.Parameters.AddWithValue("@estado", true);
                cmd.Parameters.AddWithValue("@idUserIngreso", idUser);
                cmd.Parameters.AddWithValue("@numDocumento", numDocumento);
                cmd.Parameters.AddWithValue("@tipo", "IVA");
                cmd.Parameters.AddWithValue("@credito", false);

                object idObj = cmd.ExecuteScalar();
                return idObj != null && idObj != DBNull.Value ? Convert.ToInt32(idObj) : 0;
            }
        }

        private static void InsertarDetalles(SqlConnection conn, SqlTransaction tx, int idFactura, List<string> detalles)
        {
            if (detalles == null || detalles.Count == 0) return;
            const string sql = "INSERT INTO gtIngresoDetalle (idFactura, detalle) VALUES (@idFactura, @detalle)";
            foreach (var det in detalles.Take(50))
            {
                using (var cmd = new SqlCommand(sql, conn, tx))
                {
                    cmd.Parameters.AddWithValue("@idFactura", idFactura);
                    cmd.Parameters.AddWithValue("@detalle", Truncar(det, 250));
                    cmd.ExecuteNonQuery();
                }
            }
        }

        private static XmlDocument CargarXmlSeguro(string xml)
        {
            var settings = new XmlReaderSettings
            {
                DtdProcessing = DtdProcessing.Prohibit,
                XmlResolver = null,
                MaxCharactersInDocument = MaxXmlBytes,
                MaxCharactersFromEntities = 0,
                IgnoreComments = true,
                IgnoreProcessingInstructions = true
            };

            var doc = new XmlDocument { XmlResolver = null };
            using (var sr = new StringReader(xml))
            using (var xr = XmlReader.Create(sr, settings))
            {
                doc.Load(xr);
            }
            return doc;
        }

        private static string LeerTextoXml(byte[] bytes)
        {
            using (var ms = new MemoryStream(bytes))
            using (var sr = new StreamReader(ms, Encoding.UTF8, true))
            {
                return sr.ReadToEnd();
            }
        }

        private static XmlNode BuscarNodoLocal(XmlDocument doc, string localName)
        {
            var nodes = doc.GetElementsByTagName(localName);
            return nodes.Count > 0 ? nodes[0] : null;
        }

        private static XmlNode BuscarHijoLocal(XmlNode parent, string localName)
        {
            if (parent == null) return null;
            foreach (XmlNode child in parent.ChildNodes)
            {
                if (string.Equals(child.LocalName, localName, StringComparison.OrdinalIgnoreCase))
                    return child;
            }
            return null;
        }

        private static string ObtenerTextoNodo(XmlDocument doc, string localName)
        {
            var node = BuscarNodoLocal(doc, localName);
            return node != null ? (node.InnerText ?? string.Empty).Trim() : string.Empty;
        }

        private static string ObtenerTextoHijo(XmlNode parent, string localName)
        {
            var node = BuscarHijoLocal(parent, localName);
            return node != null ? (node.InnerText ?? string.Empty).Trim() : string.Empty;
        }

        private static decimal ParseDecimal(string text)
        {
            if (string.IsNullOrWhiteSpace(text)) return 0m;
            string clean = text.Trim().Replace(',', '.');
            if (decimal.TryParse(clean, NumberStyles.Any, CultureInfo.InvariantCulture, out decimal val))
                return val;
            return 0m;
        }

        private static string Truncar(string value, int maxLen)
        {
            if (string.IsNullOrEmpty(value)) return string.Empty;
            return value.Length <= maxLen ? value : value.Substring(0, maxLen);
        }

        private static string TraducirTipoNoAdmitido(string rootName)
        {
            switch ((rootName ?? string.Empty).ToLowerInvariant())
            {
                case "notacredito":
                    return "Nota de crédito detectada. Esta importación admite únicamente facturas de venta (codDoc 01).";
                case "comprobanteretencion":
                    return "Comprobante de retención detectado. Esta importación admite únicamente facturas de venta (codDoc 01).";
                case "notadebito":
                    return "Nota de débito detectada. No admitida en esta importación.";
                case "guiaremision":
                    return "Guía de remisión detectada. No admitida en esta importación.";
                case "liquidacioncompra":
                    return "Liquidación de compra detectada. No admitida en esta importación.";
                default:
                    return $"Tipo de documento XML no admitido ('{rootName}'). Se esperaba <factura>.";
            }
        }

        private static SriXmlImportItemResult CrearError(string archivo, string estado, string detalle)
        {
            return new SriXmlImportItemResult
            {
                ArchivoOrigen = archivo,
                Estado = estado,
                Detalle = detalle
            };
        }

        private static void ContabilizarEstado(SriXmlImportResumen resumen, string estado)
        {
            switch (estado)
            {
                case "DUPLICADO": resumen.Duplicados++; break;
                case "RECHAZADO": resumen.Rechazados++; break;
                case "NO AUTORIZADO": resumen.NoAutorizados++; break;
                case "TIPO NO ADMITIDO": resumen.TiposNoAdmitidos++; break;
                default: resumen.ErroresLectura++; break;
            }
        }
    }
}
