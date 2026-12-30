using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using System.IO;
using System.Linq;
using AspxMvc.Clases;

namespace AspxMvc.GestionTributaria
{
    /// <summary>
    /// Orquestador independiente para:
    /// - Importación de VENTAS exclusivamente PDF -> gtingresos / gtIngresoDetalle.
    /// - Importación de COMPRAS PDF, XML y ZIP -> GTCOMPRAS / GTCOMPRASDETALLE.
    /// No modifica ningún proceso existente ni la automatización SRI.
    /// </summary>
    public class SriDeclaracionImportService
    {
        private readonly SriFacturaXmlImportService _xmlService = new SriFacturaXmlImportService();

        public SriXmlImportBatchResult ProcesarVentasPdf(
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

            var lista = (archivos ?? Enumerable.Empty<SriXmlArchivoEntrada>()).ToList();
            result.Resumen.ArchivosSeleccionados = lista.Count;
            if (lista.Count == 0)
            {
                result.Exitoso = false;
                result.Mensaje = "No se seleccionaron archivos PDF.";
                return result;
            }

            string rucContribuyente = ObtenerRucContribuyente(connStr, idCliente);
            var clavesVistas = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var slicesVistos = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            foreach (var arch in lista)
            {
                string nombre = Path.GetFileName(arch.NombreArchivo ?? string.Empty);
                string ext = Path.GetExtension(nombre).ToLowerInvariant();
                if (ext != ".pdf")
                {
                    result.Items.Add(new SriXmlImportItemResult
                    {
                        ArchivoOrigen = nombre,
                        TipoDocumento = ext,
                        Estado = "TIPO NO ADMITIDO",
                        Detalle = "Ventas admite exclusivamente archivos .pdf. No se admiten XML ni ZIP."
                    });
                    result.Resumen.TiposNoAdmitidos++;
                    continue;
                }

                var item = SriFacturaPdfParser.ParsearFacturaPdf(nombre, arch.Contenido, rucContribuyente, esCompra: false);
                result.Items.Add(item);

                if (item.Estado != "VALIDO")
                {
                    Contabilizar(result.Resumen, item.Estado);
                    continue;
                }

                if (!string.IsNullOrEmpty(item.ClaveAcceso) && !clavesVistas.Add(item.ClaveAcceso))
                {
                    item.Estado = "DUPLICADO";
                    item.Detalle = "Clave de acceso duplicada dentro del mismo lote.";
                    result.Resumen.Duplicados++;
                    continue;
                }

                var nuevos = new List<SriXmlImpuestoLinea>();
                foreach (var imp in item.ImpuestosParaGuardar)
                {
                    string key = $"{item.Serie}|{item.NumFactura}|{item.IdentificacionComprador}|{imp.Tarifa}";
                    if (slicesVistos.Add(key)) nuevos.Add(imp);
                }
                if (nuevos.Count == 0)
                {
                    item.Estado = "DUPLICADO";
                    item.Detalle = "Factura duplicada dentro del mismo lote.";
                    result.Resumen.Duplicados++;
                    continue;
                }
                item.ImpuestosParaGuardar = nuevos;
            }

            PersistirLoteVentas(result, connStr, idMovimiento, idServicio, idCliente, idUser, confirmarPersistencia);
            return result;
        }

        public SriXmlImportBatchResult ProcesarComprasPdf(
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

            var lista = (archivos ?? Enumerable.Empty<SriXmlArchivoEntrada>()).ToList();
            result.Resumen.ArchivosSeleccionados = lista.Count;
            if (lista.Count == 0)
            {
                result.Exitoso = false;
                result.Mensaje = "No se seleccionaron archivos PDF.";
                return result;
            }

            string rucContribuyente = ObtenerRucContribuyente(connStr, idCliente);
            var clavesVistas = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var slicesVistos = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            foreach (var arch in lista)
            {
                string nombre = Path.GetFileName(arch.NombreArchivo ?? string.Empty);
                string ext = Path.GetExtension(nombre).ToLowerInvariant();
                if (ext != ".pdf")
                {
                    result.Items.Add(new SriXmlImportItemResult
                    {
                        ArchivoOrigen = nombre,
                        TipoDocumento = ext,
                        Estado = "TIPO NO ADMITIDO",
                        Detalle = "Esta opción admite exclusivamente archivos .pdf."
                    });
                    result.Resumen.TiposNoAdmitidos++;
                    continue;
                }

                var item = SriFacturaPdfParser.ParsearFacturaPdf(nombre, arch.Contenido, rucContribuyente, esCompra: true);
                result.Items.Add(item);

                if (item.Estado != "VALIDO")
                {
                    Contabilizar(result.Resumen, item.Estado);
                    continue;
                }

                if (!string.IsNullOrEmpty(item.ClaveAcceso) && !clavesVistas.Add(item.ClaveAcceso))
                {
                    item.Estado = "DUPLICADO";
                    item.Detalle = "Clave de acceso duplicada dentro del mismo lote.";
                    result.Resumen.Duplicados++;
                    continue;
                }

                var nuevos = new List<SriXmlImpuestoLinea>();
                foreach (var imp in item.ImpuestosParaGuardar)
                {
                    string key = $"{item.Serie}|{item.NumFactura}|{item.RucEmisor}|{imp.Tarifa}";
                    if (slicesVistos.Add(key)) nuevos.Add(imp);
                }
                if (nuevos.Count == 0)
                {
                    item.Estado = "DUPLICADO";
                    item.Detalle = "Factura duplicada dentro del mismo lote.";
                    result.Resumen.Duplicados++;
                    continue;
                }
                item.ImpuestosParaGuardar = nuevos;
            }

            PersistirLoteCompras(result, connStr, idMovimiento, idServicio, idCliente, idUser, confirmarPersistencia, "PDF");
            return result;
        }

        public SriXmlImportBatchResult ProcesarComprasXmlZip(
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

            var lista = (archivos ?? Enumerable.Empty<SriXmlArchivoEntrada>()).ToList();
            result.Resumen.ArchivosSeleccionados = lista.Count;
            if (lista.Count == 0)
            {
                result.Exitoso = false;
                result.Mensaje = "No se seleccionaron archivos XML o ZIP.";
                return result;
            }

            string rucContribuyente = ObtenerRucContribuyente(connStr, idCliente);

            // Reutilizar expansión segura ZIP y parser XML seguro (DTD prohibida, Zip Slip, ZIP bomb)
            var miZip = typeof(SriFacturaXmlImportService).GetMethod("ExtraerZipSeguro", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            var miParse = typeof(SriFacturaXmlImportService).GetMethod("ParsearYValidarXml", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);

            var xmlEntries = new List<SriXmlArchivoEntrada>();
            foreach (var arch in lista)
            {
                string nombre = Path.GetFileName(arch.NombreArchivo ?? string.Empty);
                string ext = Path.GetExtension(nombre).ToLowerInvariant();
                if (arch.Contenido == null || arch.Contenido.Length == 0)
                {
                    result.Items.Add(new SriXmlImportItemResult { ArchivoOrigen = nombre, Estado = "ERROR DE LECTURA", Detalle = "El archivo está vacío." });
                    result.Resumen.ErroresLectura++;
                    continue;
                }
                if (ext == ".zip")
                {
                    if (arch.Contenido.Length > SriFacturaXmlImportService.MaxZipBytes)
                    {
                        result.Items.Add(new SriXmlImportItemResult { ArchivoOrigen = nombre, Estado = "RECHAZADO", Detalle = "El archivo ZIP excede el límite permitido (25 MB)." });
                        result.Resumen.Rechazados++;
                        continue;
                    }
                    miZip.Invoke(_xmlService, new object[] { arch, xmlEntries, result });
                }
                else if (ext == ".xml")
                {
                    if (arch.Contenido.Length > SriFacturaXmlImportService.MaxXmlBytes)
                    {
                        result.Items.Add(new SriXmlImportItemResult { ArchivoOrigen = nombre, Estado = "RECHAZADO", Detalle = "El archivo XML excede el límite permitido (5 MB)." });
                        result.Resumen.Rechazados++;
                        continue;
                    }
                    xmlEntries.Add(arch);
                }
                else
                {
                    result.Items.Add(new SriXmlImportItemResult { ArchivoOrigen = nombre, Estado = "TIPO NO ADMITIDO", Detalle = $"Extensión no admitida ({ext}). Solo .xml y .zip." });
                    result.Resumen.TiposNoAdmitidos++;
                }
            }

            result.Resumen.XmlIdentificados = xmlEntries.Count;
            var clavesVistas = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var slicesVistos = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            foreach (var entry in xmlEntries)
            {
                // En COMPRAS se pasa string.Empty como rucEmisor esperado para validar luego que el COMPRADOR sea el contribuyente
                var item = (SriXmlImportItemResult)miParse.Invoke(_xmlService, new object[] { entry, string.Empty });
                result.Items.Add(item);

                if (item.Estado != "VALIDO")
                {
                    Contabilizar(result.Resumen, item.Estado);
                    continue;
                }

                // Validar rol de COMPRAS: el comprador/receptor debe coincidir con el contribuyente del período
                if (!string.IsNullOrEmpty(rucContribuyente) && rucContribuyente.Length >= 10)
                {
                    string prefijoContrib = rucContribuyente.Substring(0, 10);
                    if (string.IsNullOrEmpty(item.IdentificacionComprador) || item.IdentificacionComprador.Length < 10 ||
                        !string.Equals(prefijoContrib, item.IdentificacionComprador.Substring(0, 10), StringComparison.Ordinal))
                    {
                        item.Estado = "RECHAZADO";
                        item.Detalle = $"El RUC/ID comprador ({item.IdentificacionComprador}) no coincide con el contribuyente ({rucContribuyente}).";
                        result.Resumen.Rechazados++;
                        continue;
                    }
                }

                if (!string.IsNullOrEmpty(item.ClaveAcceso) && !clavesVistas.Add(item.ClaveAcceso))
                {
                    item.Estado = "DUPLICADO";
                    item.Detalle = "Clave de acceso duplicada dentro del mismo lote.";
                    result.Resumen.Duplicados++;
                    continue;
                }

                var nuevos = new List<SriXmlImpuestoLinea>();
                foreach (var imp in item.ImpuestosParaGuardar)
                {
                    string key = $"{item.Serie}|{item.NumFactura}|{item.RucEmisor}|{imp.Tarifa}";
                    if (slicesVistos.Add(key)) nuevos.Add(imp);
                }
                if (nuevos.Count == 0)
                {
                    item.Estado = "DUPLICADO";
                    item.Detalle = "Factura de compra duplicada dentro del mismo lote.";
                    result.Resumen.Duplicados++;
                    continue;
                }
                item.ImpuestosParaGuardar = nuevos;
            }

            PersistirLoteCompras(result, connStr, idMovimiento, idServicio, idCliente, idUser, confirmarPersistencia, "XML/ZIP");
            return result;
        }

        private void PersistirLoteVentas(
            SriXmlImportBatchResult result,
            string connStr,
            int idMovimiento,
            int idServicio,
            int idCliente,
            int idUser,
            bool confirmarPersistencia)
        {
            int facturasInc = 0, filasInc = 0;
            using (var conn = new SqlConnection(connStr))
            {
                conn.Open();
                foreach (var item in result.Items.Where(i => i.Estado == "VALIDO"))
                {
                    string rucComp = Truncar(item.IdentificacionComprador, 15);
                    var pendientes = item.ImpuestosParaGuardar
                        .Where(imp => !ExisteRegistro(conn, null, "gtingresos", idMovimiento, item.Serie, item.NumFactura, rucComp, imp.Tarifa))
                        .ToList();

                    if (pendientes.Count == 0)
                    {
                        item.Estado = "DUPLICADO";
                        item.Detalle = "Ya existe registrada en Ventas (manual, Excel, PDF o SRI).";
                        result.Resumen.Duplicados++;
                        continue;
                    }

                    item.ImpuestosParaGuardar = pendientes;
                    result.Resumen.FacturasValidas++;
                    if (!confirmarPersistencia)
                    {
                        item.Estado = "PENDIENTE DE VALIDACIÓN";
                        item.Detalle = $"Lista para importar a Ventas ({pendientes.Count} tarifa(s) IVA).";
                        continue;
                    }

                    using (var tx = conn.BeginTransaction())
                    {
                        try
                        {
                            var ids = new List<int>();
                            foreach (var imp in pendientes)
                            {
                                if (ExisteRegistro(conn, tx, "gtingresos", idMovimiento, item.Serie, item.NumFactura, rucComp, imp.Tarifa))
                                    continue;
                                int id = InsertarIngresoSlice(conn, tx, item, imp, rucComp, idMovimiento, idServicio, idCliente, idUser);
                                if (id > 0)
                                {
                                    ids.Add(id);
                                    InsertarDetalles(conn, tx, "gtIngresoDetalle", id, item.DetallesDescripcion);
                                }
                            }
                            tx.Commit();
                            if (ids.Count > 0)
                            {
                                item.FilasIncorporadas = ids.Count;
                                item.Estado = "PROCESADO";
                                item.Detalle = $"Incorporada a Ventas ({ids.Count} registro(s)).";
                                facturasInc++;
                                filasInc += ids.Count;
                                foreach (var sid in ids)
                                    try { ContabilidadTributariaService.ContabilizarFacturaVenta(sid, idUser); } catch { }
                            }
                            else
                            {
                                item.Estado = "DUPLICADO";
                                result.Resumen.Duplicados++;
                                result.Resumen.FacturasValidas--;
                            }
                        }
                        catch (Exception ex)
                        {
                            try { tx.Rollback(); } catch { }
                            item.Estado = "ERROR DE LECTURA";
                            item.Detalle = "Error al guardar venta: " + ex.Message;
                            result.Resumen.ErroresLectura++;
                            result.Resumen.FacturasValidas--;
                        }
                    }
                }
                if (confirmarPersistencia && facturasInc > 0)
                {
                    try { Cliente360ActividadService.Registrar(conn, null, idCliente, idUser, "Facturas de venta importadas desde PDF", $"{facturasInc} factura(s) ({filasInc} fila(s)) incorporadas."); } catch { }
                }
            }
            result.Resumen.FacturasIncorporadas = facturasInc;
            result.Resumen.FilasCreadas = filasInc;
            result.Mensaje = confirmarPersistencia
                ? $"Ventas PDF finalizada: {facturasInc} incorporada(s), {result.Resumen.Duplicados} duplicada(s)."
                : $"Vista previa Ventas PDF: {result.Resumen.FacturasValidas} válida(s) lista(s) para importar.";
        }

        private void PersistirLoteCompras(
            SriXmlImportBatchResult result,
            string connStr,
            int idMovimiento,
            int idServicio,
            int idCliente,
            int idUser,
            bool confirmarPersistencia,
            string origen)
        {
            int facturasInc = 0, filasInc = 0;
            using (var conn = new SqlConnection(connStr))
            {
                conn.Open();
                foreach (var item in result.Items.Where(i => i.Estado == "VALIDO"))
                {
                    string rucProv = Truncar(item.RucEmisor, 15);
                    var pendientes = item.ImpuestosParaGuardar
                        .Where(imp => !ExisteRegistro(conn, null, "GTCOMPRAS", idMovimiento, item.Serie, item.NumFactura, rucProv, imp.Tarifa))
                        .ToList();

                    if (pendientes.Count == 0)
                    {
                        item.Estado = "DUPLICADO";
                        item.Detalle = "Ya existe registrada en Compras (manual, Excel, PDF, XML o SRI).";
                        result.Resumen.Duplicados++;
                        continue;
                    }

                    item.ImpuestosParaGuardar = pendientes;
                    result.Resumen.FacturasValidas++;
                    if (!confirmarPersistencia)
                    {
                        item.Estado = "PENDIENTE DE VALIDACIÓN";
                        item.Detalle = $"Lista para importar a Compras ({pendientes.Count} tarifa(s) IVA).";
                        continue;
                    }

                    using (var tx = conn.BeginTransaction())
                    {
                        try
                        {
                            var ids = new List<int>();
                            foreach (var imp in pendientes)
                            {
                                if (ExisteRegistro(conn, tx, "GTCOMPRAS", idMovimiento, item.Serie, item.NumFactura, rucProv, imp.Tarifa))
                                    continue;
                                int id = InsertarCompraSlice(conn, tx, item, imp, rucProv, idMovimiento, idServicio, idCliente, idUser);
                                if (id > 0)
                                {
                                    ids.Add(id);
                                    InsertarDetalles(conn, tx, "GTCOMPRASDETALLE", id, item.DetallesDescripcion);
                                }
                            }
                            tx.Commit();
                            if (ids.Count > 0)
                            {
                                item.FilasIncorporadas = ids.Count;
                                item.Estado = "PROCESADO";
                                item.Detalle = $"Incorporada a Compras ({ids.Count} registro(s)).";
                                facturasInc++;
                                filasInc += ids.Count;
                                foreach (var sid in ids)
                                    try { ContabilidadTributariaService.ContabilizarFacturaCompra(sid, idUser); } catch { }
                            }
                            else
                            {
                                item.Estado = "DUPLICADO";
                                result.Resumen.Duplicados++;
                                result.Resumen.FacturasValidas--;
                            }
                        }
                        catch (Exception ex)
                        {
                            try { tx.Rollback(); } catch { }
                            item.Estado = "ERROR DE LECTURA";
                            item.Detalle = "Error al guardar compra: " + ex.Message;
                            result.Resumen.ErroresLectura++;
                            result.Resumen.FacturasValidas--;
                        }
                    }
                }
                if (confirmarPersistencia && facturasInc > 0)
                {
                    try { Cliente360ActividadService.Registrar(conn, null, idCliente, idUser, $"Facturas de compra importadas ({origen})", $"{facturasInc} factura(s) ({filasInc} fila(s)) incorporadas."); } catch { }
                }
            }
            result.Resumen.FacturasIncorporadas = facturasInc;
            result.Resumen.FilasCreadas = filasInc;
            result.Mensaje = confirmarPersistencia
                ? $"Compras {origen} finalizada: {facturasInc} incorporada(s), {result.Resumen.Duplicados} duplicada(s)."
                : $"Vista previa Compras {origen}: {result.Resumen.FacturasValidas} válida(s) lista(s) para importar.";
        }

        private static string ObtenerRucContribuyente(string connStr, int idCliente)
        {
            using (var conn = new SqlConnection(connStr))
            {
                conn.Open();
                using (var cmd = new SqlCommand("SELECT numeroIdentificacion FROM CLIENTES WHERE codCliente = @idCli", conn))
                {
                    cmd.Parameters.AddWithValue("@idCli", idCliente);
                    object val = cmd.ExecuteScalar();
                    return val != null && val != DBNull.Value ? val.ToString().Trim() : string.Empty;
                }
            }
        }

        private static bool ExisteRegistro(SqlConnection conn, SqlTransaction tx, string tabla, int idMovimiento, string serie, string numFactura, string ruc, int tarifa)
        {
            string sql = $"SELECT COUNT(1) FROM {tabla} WHERE idMovimiento = @idMov AND serie = @serie AND numFactura = @numFactura AND ruc = @ruc AND tarifa = @tarifa AND estado = 1";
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

        private static int InsertarIngresoSlice(SqlConnection conn, SqlTransaction tx, SriXmlImportItemResult item, SriXmlImpuestoLinea imp, string rucComprador, int idMovimiento, int idServicio, int idCliente, int idUser)
        {
            int numDocumento = 0; int.TryParse(item.NumFactura, out numDocumento);
            const string sql = @"INSERT INTO gtingresos
                (idMovimiento, idServicio, idCliente, serie, numFactura, fechaEmision, ruc, razonSocial,
                 concepto, casilla, tarifa, base, valorAlIva, ventasCredIva, valorIva, anulados,
                 estado, idUserIngreso, numDocumento, tipo, credito)
                VALUES
                (@idMovimiento, @idServicio, @idCliente, @serie, @numFactura, @fechaEmision, @ruc, @razonSocial,
                 @concepto, '', @tarifa, @base, @valorAlIva, 0, 0, 0,
                 1, @idUserIngreso, @numDocumento, 'IVA', 0);
                SELECT CAST(SCOPE_IDENTITY() AS INT);";
            using (var cmd = new SqlCommand(sql, conn, tx))
            {
                cmd.Parameters.AddWithValue("@idMovimiento", idMovimiento);
                cmd.Parameters.AddWithValue("@idServicio", idServicio);
                cmd.Parameters.AddWithValue("@idCliente", idCliente);
                cmd.Parameters.AddWithValue("@serie", Truncar(item.Serie, 10));
                cmd.Parameters.AddWithValue("@numFactura", Truncar(item.NumFactura, 50));
                cmd.Parameters.AddWithValue("@fechaEmision", item.FechaEmisionDt.HasValue ? (object)item.FechaEmisionDt.Value : DBNull.Value);
                cmd.Parameters.AddWithValue("@ruc", rucComprador);
                cmd.Parameters.AddWithValue("@razonSocial", Truncar(item.RazonSocial, 150));
                cmd.Parameters.AddWithValue("@concepto", Truncar(item.ConceptoPrincipal, 500));
                cmd.Parameters.AddWithValue("@tarifa", imp.Tarifa);
                cmd.Parameters.AddWithValue("@base", imp.BaseImponible);
                cmd.Parameters.AddWithValue("@valorAlIva", imp.Valor);
                cmd.Parameters.AddWithValue("@idUserIngreso", idUser);
                cmd.Parameters.AddWithValue("@numDocumento", numDocumento);
                object o = cmd.ExecuteScalar();
                return o != null && o != DBNull.Value ? Convert.ToInt32(o) : 0;
            }
        }

        private static int InsertarCompraSlice(SqlConnection conn, SqlTransaction tx, SriXmlImportItemResult item, SriXmlImpuestoLinea imp, string rucProveedor, int idMovimiento, int idServicio, int idCliente, int idUser)
        {
            int numDocumento = 0; int.TryParse(item.NumFactura, out numDocumento);
            string razonProveedor = !string.IsNullOrWhiteSpace(item.RazonSocialEmisor) ? item.RazonSocialEmisor : item.RazonSocial;
            const string sql = @"INSERT INTO GTCOMPRAS
                (idMovimiento, idServicio, idCliente, serie, numFactura, fechaEmision, ruc, razonSocial,
                 concepto, casilla, tarifa, base, valorAlIva, ventasCredIva, valorIva, anulados,
                 estado, idUserIngreso, numDocumento, tipo, identificacionComprador)
                VALUES
                (@idMovimiento, @idServicio, @idCliente, @serie, @numFactura, @fechaEmision, @ruc, @razonSocial,
                 @concepto, '', @tarifa, @base, @valorAlIva, 0, 0, 0,
                 1, @idUserIngreso, @numDocumento, 'IVA', @identificacionComprador);
                SELECT CAST(SCOPE_IDENTITY() AS INT);";
            using (var cmd = new SqlCommand(sql, conn, tx))
            {
                cmd.Parameters.AddWithValue("@idMovimiento", idMovimiento);
                cmd.Parameters.AddWithValue("@idServicio", idServicio);
                cmd.Parameters.AddWithValue("@idCliente", idCliente);
                cmd.Parameters.AddWithValue("@serie", Truncar(item.Serie, 10));
                cmd.Parameters.AddWithValue("@numFactura", Truncar(item.NumFactura, 50));
                cmd.Parameters.AddWithValue("@fechaEmision", item.FechaEmisionDt.HasValue ? (object)item.FechaEmisionDt.Value : DBNull.Value);
                cmd.Parameters.AddWithValue("@ruc", rucProveedor);
                cmd.Parameters.AddWithValue("@razonSocial", Truncar(razonProveedor, 150));
                cmd.Parameters.AddWithValue("@concepto", Truncar(item.ConceptoPrincipal, 500));
                cmd.Parameters.AddWithValue("@tarifa", imp.Tarifa);
                cmd.Parameters.AddWithValue("@base", imp.BaseImponible);
                cmd.Parameters.AddWithValue("@valorAlIva", imp.Valor);
                cmd.Parameters.AddWithValue("@idUserIngreso", idUser);
                cmd.Parameters.AddWithValue("@numDocumento", numDocumento);
                cmd.Parameters.AddWithValue("@identificacionComprador", Truncar(item.IdentificacionComprador, 50));
                object o = cmd.ExecuteScalar();
                return o != null && o != DBNull.Value ? Convert.ToInt32(o) : 0;
            }
        }

        private static void InsertarDetalles(SqlConnection conn, SqlTransaction tx, string tablaDetalle, int idFactura, List<string> detalles)
        {
            if (detalles == null || detalles.Count == 0) return;
            string sql = $"INSERT INTO {tablaDetalle} (idFactura, detalle) VALUES (@idFactura, @detalle)";
            foreach (var det in detalles.Take(50))
            {
                using (var cmd = new SqlCommand(sql, conn, tx))
                {
                    cmd.Parameters.AddWithValue("@idFactura", idFactura);
                    cmd.Parameters.AddWithValue("@detalle", Truncar(det, 500));
                    cmd.ExecuteNonQuery();
                }
            }
        }

        private static void Contabilizar(SriXmlImportResumen r, string estado)
        {
            switch (estado)
            {
                case "DUPLICADO": r.Duplicados++; break;
                case "RECHAZADO": r.Rechazados++; break;
                case "NO AUTORIZADO": r.NoAutorizados++; break;
                case "TIPO NO ADMITIDO": r.TiposNoAdmitidos++; break;
                default: r.ErroresLectura++; break;
            }
        }

        private static string Truncar(string s, int max)
        {
            if (string.IsNullOrEmpty(s)) return string.Empty;
            return s.Length <= max ? s : s.Substring(0, max);
        }
    }
}
