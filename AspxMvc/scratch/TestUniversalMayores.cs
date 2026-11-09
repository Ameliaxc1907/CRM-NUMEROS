using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using AspxMvc.GestionTributaria;
using OfficeOpenXml;

namespace TestSuite
{
    class Program
    {
        static void Main(string[] args)
        {
            Console.WriteLine("========================================================================");
            Console.WriteLine("SUITE DE PRUEBAS AUTOMATIZADA: SOPORTE MULTIFORMATO MAYORES CONTABLES");
            Console.WriteLine("========================================================================");

            var extractor = new ArrastreIvaExtractorService();
            int ordenId = 999;
            int usuarioId = 1;
            Func<int, int, bool> enRango = (anio, mes) => anio == 2026 && mes >= 1 && mes <= 3;

            int testsPasados = 0;
            int totalTests = 0;

            // ------------------------------------------------------------------------
            // TEST 1: Excel Moderno (.xlsx) con encabezado en fila no 1 y varias cuentas
            // ------------------------------------------------------------------------
            totalTests++;
            Console.WriteLine("\n[TEST 1] Formato .xlsx (OpenXML) con cabecera en fila 4 y múltiples cuentas...");
            byte[] xlsxBytes = CrearXlsxPrueba();
            using (var ms = new MemoryStream(xlsxBytes))
            {
                var preview = extractor.GenerarVistaPreviaMayor(ms, "Mayor_Enero2026.xlsx", ordenId, usuarioId, "AUTO", "", "", enRango);
                Console.WriteLine("  Formato detectado: " + preview.FormatoDetectado + " | Confianza: " + preview.NivelConfianzaExtraccion + "%");
                Console.WriteLine("  Cuentas detectadas: " + preview.CuentasDetectadas.Count);
                foreach (var c in preview.CuentasDetectadas)
                {
                    Console.WriteLine(string.Format("    - Cta: {0} ({1}) | Rubro: {2} | Certeza: {3} | Movs: {4} | Debe: {5:N2} | Haber: {6:N2}",
                        c.CodigoCuenta, c.NombreCuenta, c.RubroSugerido, c.NivelCerteza, c.CantidadMovimientos, c.TotalDebitos, c.TotalCreditos));
                }

                if (preview.EsExitoso && preview.CuentasDetectadas.Count >= 2 && preview.FormatoDetectado == "XLSX")
                {
                    Console.WriteLine("  -> PASADO");
                    testsPasados++;
                }
                else Console.WriteLine("  -> FALLIDO");
            }

            // ------------------------------------------------------------------------
            // TEST 2: Excel con macros (.xlsm)
            // ------------------------------------------------------------------------
            totalTests++;
            Console.WriteLine("\n[TEST 2] Formato .xlsm (Excel con Macros - Lectura segura sin ejecución)...");
            using (var ms = new MemoryStream(xlsxBytes))
            {
                var preview = extractor.GenerarVistaPreviaMayor(ms, "Mayor_Contable_Macros.xlsm", ordenId, usuarioId, "AUTO", "", "", enRango);
                Console.WriteLine("  Formato detectado: " + preview.FormatoDetectado + " | Detalle: " + preview.TipoDocumentoDetalle);
                if (preview.EsExitoso && preview.FormatoDetectado == "XLSM" && preview.TipoDocumentoDetalle.Contains("sin ejecución"))
                {
                    Console.WriteLine("  -> PASADO");
                    testsPasados++;
                }
                else Console.WriteLine("  -> FALLIDO");
            }

            // ------------------------------------------------------------------------
            // TEST 3: CSV Delimitado por punto y coma (ISO-8859-1 y números latinos)
            // ------------------------------------------------------------------------
            totalTests++;
            Console.WriteLine("\n[TEST 3] Formato .csv (Delimitador ';', codificación ANSI/Latin-1)...");
            string csvContent = "Fecha;Detalle;Debito;Credito;Saldo;CodigoCuenta;NombreCuenta\r\n" +
                                "15/01/2026;Retención IVA 100% Factura 102;1663,92;0,00;1663,92;1.1.04.02;RETENCIONES EN LA FUENTE DE IVA\r\n" +
                                "20/01/2026;Retención IVA 30% Factura 105;978,46;0,00;2642,38;1.1.04.02;RETENCIONES EN LA FUENTE DE IVA\r\n";
            byte[] csvBytes = Encoding.GetEncoding("iso-8859-1").GetBytes(csvContent);
            using (var ms = new MemoryStream(csvBytes))
            {
                var preview = extractor.GenerarVistaPreviaMayor(ms, "Mayor_Retenciones.csv", ordenId, usuarioId, "AUTO", "", "", enRango);
                Console.WriteLine("  Formato detectado: " + preview.FormatoDetectado + " | Cuentas: " + preview.CuentasDetectadas.Count);
                if (preview.EsExitoso && preview.CuentasDetectadas.Count > 0 && preview.CuentasDetectadas[0].RubroSugerido == TipoMayorContable.RetencionesIva)
                {
                    Console.WriteLine("  Rubro sugerido: " + preview.CuentasDetectadas[0].RubroSugerido + " (Fila 15)");
                    Console.WriteLine("  Total retenciones: " + preview.CuentasDetectadas[0].TotalDebitos);
                    Console.WriteLine("  -> PASADO");
                    testsPasados++;
                }
                else Console.WriteLine("  -> FALLIDO");
            }

            // ------------------------------------------------------------------------
            // TEST 4: Tabla HTML guardada con extensión .xls
            // ------------------------------------------------------------------------
            totalTests++;
            Console.WriteLine("\n[TEST 4] Formato .xls basado en Tabla HTML...");
            string htmlContent = @"<html><body><table>
                <tr><td colspan='5'>CUENTA: 1.01.05.01 - CREDITO TRIBUTARIO IVA COMPRAS</td></tr>
                <tr><th>Fecha</th><th>Detalle</th><th>Debe</th><th>Haber</th><th>Saldo</th></tr>
                <tr><td>15/01/2026</td><td>Factura Proveedor 001</td><td>224.59</td><td>0.00</td><td>224.59</td></tr>
                <tr><td>18/02/2026</td><td>Factura Proveedor 002</td><td>278.06</td><td>0.00</td><td>502.65</td></tr>
            </table></body></html>";
            byte[] htmlBytes = Encoding.UTF8.GetBytes(htmlContent);
            using (var ms = new MemoryStream(htmlBytes))
            {
                var preview = extractor.GenerarVistaPreviaMayor(ms, "Mayor_Exportado_ERP.xls", ordenId, usuarioId, "AUTO", "", "", enRango);
                Console.WriteLine("  Formato detectado: " + preview.FormatoDetectado + " | Detalle: " + preview.TipoDocumentoDetalle);
                if (preview.EsExitoso && preview.FormatoDetectado == "XLS_HTML" && preview.CuentasDetectadas.Count > 0)
                {
                    Console.WriteLine("  Cuenta: " + preview.CuentasDetectadas[0].NombreCuenta + " | Rubro: " + preview.CuentasDetectadas[0].RubroSugerido);
                    Console.WriteLine("  -> PASADO");
                    testsPasados++;
                }
                else Console.WriteLine("  -> FALLIDO");
            }

            // ------------------------------------------------------------------------
            // TEST 5: XML Spreadsheet 2003 con extensión .xls
            // ------------------------------------------------------------------------
            totalTests++;
            Console.WriteLine("\n[TEST 5] Formato .xls basado en XML Spreadsheet 2003...");
            string xmlContent = @"<?xml version=""1.0""?>
            <Workbook xmlns=""urn:schemas-microsoft-com:office:spreadsheet"" xmlns:ss=""urn:schemas-microsoft-com:office:spreadsheet"">
             <Worksheet ss:Name=""VentasIVA"">
              <Table>
               <Row><Cell><Data ss:Type=""String"">CUENTA: 2.01.07.01 - TOTAL IMPUESTO A LIQUIDAR EN ESTE MES IVA VENTAS</Data></Cell></Row>
               <Row>
                <Cell><Data ss:Type=""String"">FECHA</Data></Cell>
                <Cell><Data ss:Type=""String"">DETALLE</Data></Cell>
                <Cell><Data ss:Type=""String"">DEBE</Data></Cell>
                <Cell><Data ss:Type=""String"">HABER</Data></Cell>
                <Cell><Data ss:Type=""String"">SALDO</Data></Cell>
               </Row>
               <Row>
                <Cell><Data ss:Type=""String"">2026-01-31</Data></Cell>
                <Cell><Data ss:Type=""String"">Ventas mes Enero</Data></Cell>
                <Cell><Data ss:Type=""Number"">0</Data></Cell>
                <Cell><Data ss:Type=""Number"">6732.18</Data></Cell>
                <Cell><Data ss:Type=""Number"">6732.18</Data></Cell>
               </Row>
              </Table>
             </Worksheet>
            </Workbook>";
            byte[] xmlBytes = Encoding.UTF8.GetBytes(xmlContent);
            using (var ms = new MemoryStream(xmlBytes))
            {
                var preview = extractor.GenerarVistaPreviaMayor(ms, "Mayor_XML_Ventas.xls", ordenId, usuarioId, "AUTO", "", "", enRango);
                Console.WriteLine("  Formato detectado: " + preview.FormatoDetectado + " | Detalle: " + preview.TipoDocumentoDetalle);
                if (preview.EsExitoso && preview.FormatoDetectado == "XLS_XML2003" && preview.CuentasDetectadas.Count > 0)
                {
                    Console.WriteLine("  Cuenta: " + preview.CuentasDetectadas[0].NombreCuenta + " | Rubro: " + preview.CuentasDetectadas[0].RubroSugerido);
                    Console.WriteLine("  Créditos/Haber detectados: " + preview.CuentasDetectadas[0].TotalCreditos);
                    Console.WriteLine("  -> PASADO");
                    testsPasados++;
                }
                else Console.WriteLine("  -> FALLIDO");
            }

            // ------------------------------------------------------------------------
            // TEST 6: Excel 97-2003 Binario (.xls BIFF8 nativo)
            // ------------------------------------------------------------------------
            totalTests++;
            Console.WriteLine("\n[TEST 6] Formato .xls Binario BIFF8 (Excel 97-2003)...");
            byte[] biff8Bytes = CrearBiff8Prueba();
            using (var ms = new MemoryStream(biff8Bytes))
            {
                var preview = extractor.GenerarVistaPreviaMayor(ms, "Mayor_Legacy_1997_2003.xls", ordenId, usuarioId, "AUTO", "", "", enRango);
                Console.WriteLine("  Formato detectado: " + preview.FormatoDetectado + " | Detalle: " + preview.TipoDocumentoDetalle);
                if (preview.EsExitoso && preview.FormatoDetectado == "XLS_LEGACY" && preview.CuentasDetectadas.Count > 0)
                {
                    Console.WriteLine("  Cuentas extraídas de BIFF8: " + preview.CuentasDetectadas.Count);
                    Console.WriteLine("  Total débito: " + preview.CuentasDetectadas[0].TotalDebitos);
                    Console.WriteLine("  -> PASADO");
                    testsPasados++;
                }
                else Console.WriteLine("  -> FALLIDO");
            }

            // ------------------------------------------------------------------------
            // TEST 7: PDF Escaneado (Detección segura sin librerías nativas OCR)
            // ------------------------------------------------------------------------
            totalTests++;
            Console.WriteLine("\n[TEST 7] PDF Escaneado (Imagen rasterizada sin capa vectorial de texto)...");
            byte[] pdfEscaneado = CrearPdfMinimo("<< /Type /XObject /Subtype /Image >>", false);
            using (var ms = new MemoryStream(pdfEscaneado))
            {
                var preview = extractor.GenerarVistaPreviaMayor(ms, "Mayor_Escaneado_Notaria.pdf", ordenId, usuarioId, "AUTO", "", "", enRango);
                Console.WriteLine("  Formato: " + preview.FormatoDetectado + " | Confianza: " + preview.NivelConfianzaExtraccion + "% | EsPdfEscaneado: " + preview.EsPdfEscaneado);
                Console.WriteLine("  Diagnóstico: " + preview.MensajeValidacion);
                if (!preview.EsExitoso && preview.EsPdfEscaneado && preview.NivelConfianzaExtraccion == 0m)
                {
                    Console.WriteLine("  -> PASADO (Diagnóstico seguro y confiable sin dependencias nativas)");
                    testsPasados++;
                }
                else Console.WriteLine("  -> FALLIDO");
            }

            // ------------------------------------------------------------------------
            // TEST 8: PDF Digital con texto vectorial seleccionable
            // ------------------------------------------------------------------------
            totalTests++;
            Console.WriteLine("\n[TEST 8] PDF Digital (Texto vectorial con movimientos contables)...");
            string pdfDigitalStream = @"
BT
/F1 12 Tf
(EMPRESA MODELO S.A.) Tj
(CUENTA: 1.01.05.02 RETENCIONES EN LA FUENTE DE IVA) Tj
(15/01/2026 AS-001 RETENCION IVA EN COMPRAS 1663.92 0.00 1663.92) Tj
(18/02/2026 AS-002 RETENCION IVA EN COMPRAS 978.46 0.00 2642.38) Tj
ET";
            byte[] pdfDigital = CrearPdfMinimo(pdfDigitalStream, true);
            using (var ms = new MemoryStream(pdfDigital))
            {
                var preview = extractor.GenerarVistaPreviaMayor(ms, "Mayor_Digital_SRI.pdf", ordenId, usuarioId, "AUTO", "", "", enRango);
                Console.WriteLine("  Formato: " + preview.FormatoDetectado + " | Confianza: " + preview.NivelConfianzaExtraccion + "%");
                if (preview.EsExitoso && preview.FormatoDetectado == "PDF_DIGITAL" && preview.CuentasDetectadas.Count > 0)
                {
                    Console.WriteLine("  Cuenta extraída del PDF: " + preview.CuentasDetectadas[0].NombreCuenta);
                    Console.WriteLine("  Rubro asignado: " + preview.CuentasDetectadas[0].RubroSugerido);
                    Console.WriteLine("  Total Débitos: " + preview.CuentasDetectadas[0].TotalDebitos);
                    Console.WriteLine("  -> PASADO");
                    testsPasados++;
                }
                else Console.WriteLine("  -> FALLIDO");
            }

            // ------------------------------------------------------------------------
            // TEST 9: Mapeo manual de columnas (Override)
            // ------------------------------------------------------------------------
            totalTests++;
            Console.WriteLine("\n[TEST 9] Mapeo manual de columnas (Override por el asesor)...");
            // Archivo CSV con columnas desordenadas: [Col 0: Glosa, Col 1: Saldo, Col 2: Fecha, Col 3: Debe, Col 4: Haber]
            string csvDesordenado = "Pago proveedor;500.00;12/01/2026;500.00;0.00\r\n" +
                                   "Compra repuestos;700.00;15/01/2026;200.00;0.00\r\n";
            byte[] csvDesBytes = Encoding.UTF8.GetBytes(csvDesordenado);
            using (var ms = new MemoryStream(csvDesBytes))
            {
                // Override manual: Col Fecha = 2, Col Detalle = 0, Col Debe = 3, Col Haber = 4, Col Saldo = 1
                var preview = extractor.GenerarVistaPreviaMayor(
                    ms, "Mayor_Columnas_Especiales.csv", ordenId, usuarioId, TipoMayorContable.IvaCompras, "1.01.05", "IVA Compras Especial", enRango,
                    overrideColFecha: 2, overrideColDetalle: 0, overrideColDebe: 3, overrideColHaber: 4, overrideColSaldo: 1);

                if (preview.EsExitoso && preview.CuentasDetectadas.Count > 0 && preview.CuentasDetectadas[0].TotalDebitos == 700.00m)
                {
                    Console.WriteLine("  Total débito con mapeo manual: " + preview.CuentasDetectadas[0].TotalDebitos);
                    Console.WriteLine("  -> PASADO");
                    testsPasados++;
                }
                else Console.WriteLine("  -> FALLIDO");
            }

            // ------------------------------------------------------------------------
            // TEST 10: Separación estricta Retenciones (Fila 15) vs Crédito Acumulado (Fila 16)
            // ------------------------------------------------------------------------
            totalTests++;
            Console.WriteLine("\n[TEST 10] Separación estricta Fila 15 (Retenciones del período) vs Fila 16 (Crédito Acumulado)...");
            var ctaRet = new ArrastreMayorCuentaDetectadaDto { CodigoCuenta = "1.1.04.02", NombreCuenta = "RETENCIONES EN LA FUENTE IVA 100%" };
            var ctaCred = new ArrastreMayorCuentaDetectadaDto { CodigoCuenta = "1.1.04.05", NombreCuenta = "CREDITO TRIBUTARIO RETENCIONES IVA AÑOS ANTERIORES" };
            
            string cert1, just1, cert2, just2;
            string rubroRet = ArrastreIvaExtractorService.DetectarRubroContableDetallado(ctaRet.CodigoCuenta, ctaRet.NombreCuenta, "Mayor.xlsx", "Retencion cliente", out cert1, out just1);
            string rubroCred = ArrastreIvaExtractorService.DetectarRubroContableDetallado(ctaCred.CodigoCuenta, ctaCred.NombreCuenta, "Mayor.xlsx", "Saldo acumulado credito", out cert2, out just2);

            Console.WriteLine("  Rubro detectado para retenciones periódicas: " + rubroRet + " (esperado: RETENCIONES_IVA -> Fila 15)");
            Console.WriteLine("  Rubro detectado para saldo acumulado: " + rubroCred + " (esperado: CREDITO_RETENCIONES -> Fila 16)");

            if (rubroRet == TipoMayorContable.RetencionesIva && rubroCred == TipoMayorContable.CreditoRetenciones)
            {
                Console.WriteLine("  -> PASADO (No se mezclan ni suman indebidamente en la Fila 15)");
                testsPasados++;
            }
            else Console.WriteLine("  -> FALLIDO");

            // ------------------------------------------------------------------------
            // RESUMEN
            // ------------------------------------------------------------------------
            Console.WriteLine("\n========================================================================");
            Console.WriteLine(string.Format("RESULTADO GLOBAL: {0} de {1} pruebas superadas ({2:N1}%)",
                testsPasados, totalTests, ((double)testsPasados / totalTests) * 100.0));
            Console.WriteLine("========================================================================");
        }

        static byte[] CrearXlsxPrueba()
        {
            using (var pkg = new ExcelPackage())
            {
                var ws = pkg.Workbook.Worksheets.Add("Mayores");
                ws.Cells[1, 1].Value = "EMPRESA EJEMPLO S.A.";
                ws.Cells[2, 1].Value = "LIBRO MAYOR GENERAL";
                // Cuenta 1
                ws.Cells[4, 1].Value = "CUENTA: 1.01.05.01 - CREDITO TRIBUTARIO IVA COMPRAS";
                ws.Cells[5, 1].Value = "Fecha";
                ws.Cells[5, 2].Value = "Detalle";
                ws.Cells[5, 3].Value = "Debe";
                ws.Cells[5, 4].Value = "Haber";
                ws.Cells[5, 5].Value = "Saldo";
                ws.Cells[6, 1].Value = new DateTime(2026, 1, 15);
                ws.Cells[6, 2].Value = "Factura Compra 001";
                ws.Cells[6, 3].Value = 224.59;
                ws.Cells[6, 4].Value = 0.0;
                ws.Cells[6, 5].Value = 224.59;
                ws.Cells[7, 1].Value = new DateTime(2026, 2, 20);
                ws.Cells[7, 2].Value = "Factura Compra 002";
                ws.Cells[7, 3].Value = 278.06;
                ws.Cells[7, 4].Value = 0.0;
                ws.Cells[7, 5].Value = 502.65;

                // Cuenta 2
                ws.Cells[9, 1].Value = "CUENTA: 1.01.05.02 - RETENCIONES EN LA FUENTE DE IVA";
                ws.Cells[10, 1].Value = "Fecha";
                ws.Cells[10, 2].Value = "Detalle";
                ws.Cells[10, 3].Value = "Debe";
                ws.Cells[10, 4].Value = "Haber";
                ws.Cells[10, 5].Value = "Saldo";
                ws.Cells[11, 1].Value = new DateTime(2026, 1, 18);
                ws.Cells[11, 2].Value = "Retencion Cliente 104";
                ws.Cells[11, 3].Value = 1663.92;
                ws.Cells[11, 4].Value = 0.0;
                ws.Cells[11, 5].Value = 1663.92;

                return pkg.GetAsByteArray();
            }
        }

        static byte[] CrearBiff8Prueba()
        {
            var wb = new MemoryStream();
            using (var bw = new BinaryWriter(wb))
            {
                // BOF Workbook
                bw.Write((ushort)0x0809);
                bw.Write((ushort)16);
                bw.Write((ushort)0x0600);
                bw.Write((ushort)0x0005);
                bw.Write((ushort)0x0DBB);
                bw.Write((ushort)0x07CC);
                bw.Write(0);
                bw.Write(0);

                // SST
                var sstData = new MemoryStream();
                using (var sstW = new BinaryWriter(sstData))
                {
                    sstW.Write((int)3);
                    sstW.Write((int)3);
                    // Str 0: Fecha
                    sstW.Write((ushort)5);
                    sstW.Write((byte)0);
                    sstW.Write(Encoding.Default.GetBytes("Fecha"));
                    // Str 1: Debe
                    sstW.Write((ushort)4);
                    sstW.Write((byte)0);
                    sstW.Write(Encoding.Default.GetBytes("Debe"));
                    // Str 2: Saldo
                    sstW.Write((ushort)5);
                    sstW.Write((byte)0);
                    sstW.Write(Encoding.Default.GetBytes("Saldo"));
                }
                byte[] sstBytes = sstData.ToArray();
                bw.Write((ushort)0x00FC);
                bw.Write((ushort)sstBytes.Length);
                bw.Write(sstBytes);

                // BOUNDSHEET
                bw.Write((ushort)0x0085);
                bw.Write((ushort)(8 + 15));
                bw.Write((uint)0); // Posición temporal BOF
                bw.Write((byte)0);
                bw.Write((byte)0);
                bw.Write((byte)15);
                bw.Write((byte)0);
                bw.Write(Encoding.Default.GetBytes("RETENCIONES_IVA"));

                // EOF globals
                bw.Write((ushort)0x000A);
                bw.Write((ushort)0);

                long sheetBofPos = wb.Position;
                wb.Seek(28 + sstBytes.Length, SeekOrigin.Begin);
                bw.Write((uint)sheetBofPos);
                wb.Seek(sheetBofPos, SeekOrigin.Begin);

                // BOF Worksheet
                bw.Write((ushort)0x0809);
                bw.Write((ushort)16);
                bw.Write((ushort)0x0600);
                bw.Write((ushort)0x0010);
                bw.Write((ushort)0x0DBB);
                bw.Write((ushort)0x07CC);
                bw.Write(0);
                bw.Write(0);

                // Row 0 Col 0: "Fecha"
                bw.Write((ushort)0x00FD); bw.Write((ushort)10);
                bw.Write((ushort)0); bw.Write((ushort)0); bw.Write((ushort)0); bw.Write((uint)0);

                // Row 0 Col 1: "Debe"
                bw.Write((ushort)0x00FD); bw.Write((ushort)10);
                bw.Write((ushort)0); bw.Write((ushort)1); bw.Write((ushort)0); bw.Write((uint)1);

                // Row 1 Col 0: 15/01/2026 (OADate 46037)
                bw.Write((ushort)0x0203); bw.Write((ushort)14);
                bw.Write((ushort)1); bw.Write((ushort)0); bw.Write((ushort)0); bw.Write((double)46037.0);

                // Row 1 Col 1: 1663.92
                bw.Write((ushort)0x0203); bw.Write((ushort)14);
                bw.Write((ushort)1); bw.Write((ushort)1); bw.Write((ushort)0); bw.Write((double)1663.92);

                // EOF Worksheet
                bw.Write((ushort)0x000A);
                bw.Write((ushort)0);
            }

            return EmpaquetarEnOle2("Workbook", wb.ToArray());
        }

        static byte[] EmpaquetarEnOle2(string streamName, byte[] streamBytes)
        {
            int sectorSize = 512;
            int numDataSectors = (streamBytes.Length + sectorSize - 1) / sectorSize;
            if (numDataSectors == 0) numDataSectors = 1;

            var ms = new MemoryStream();
            using (var bw = new BinaryWriter(ms))
            {
                bw.Write(new byte[] { 0xD0, 0xCF, 0x11, 0xE0, 0xA1, 0xB1, 0x1A, 0xE1 });
                bw.Write(new byte[16]);
                bw.Write((ushort)0x003E);
                bw.Write((ushort)0x0003);
                bw.Write((ushort)0xFFFE);
                bw.Write((ushort)9);
                bw.Write((ushort)6);
                bw.Write(new byte[6]);
                bw.Write((int)0);
                bw.Write((int)1);
                bw.Write((int)numDataSectors);
                bw.Write((int)0);
                bw.Write((int)4096);
                bw.Write((int)-2);
                bw.Write((int)0);
                bw.Write((int)-2);
                bw.Write((int)0);

                int fatSectorIdx = numDataSectors + 1;
                bw.Write(fatSectorIdx);
                for (int i = 1; i < 109; i++) bw.Write((int)-1);

                bw.Write(streamBytes);
                int pad = (numDataSectors * sectorSize) - streamBytes.Length;
                if (pad > 0) bw.Write(new byte[pad]);

                bw.Write(CrearDirEntry("Root Entry", 5, -2, 0));
                bw.Write(CrearDirEntry(streamName, 2, 0, streamBytes.Length));
                bw.Write(new byte[128 * 2]);

                for (int i = 0; i < numDataSectors - 1; i++) bw.Write(i + 1);
                bw.Write((int)-2);
                bw.Write((int)-2);
                bw.Write((int)-3);
                int fatRemaining = (sectorSize / 4) - (numDataSectors + 2);
                for (int i = 0; i < fatRemaining; i++) bw.Write((int)-1);
            }

            return ms.ToArray();
        }

        static byte[] CrearDirEntry(string name, byte type, int startSector, int size)
        {
            byte[] entry = new byte[128];
            byte[] nameBytes = Encoding.Unicode.GetBytes(name + "\0");
            Array.Copy(nameBytes, 0, entry, 0, Math.Min(64, nameBytes.Length));
            entry[64] = (byte)nameBytes.Length;
            entry[66] = type;
            BitConverter.GetBytes(startSector).CopyTo(entry, 116);
            BitConverter.GetBytes((long)size).CopyTo(entry, 120);
            return entry;
        }

        static byte[] CrearPdfMinimo(string contenidoStream, bool conTexto)
        {
            var sb = new StringBuilder();
            sb.Append("%PDF-1.4\r\n");
            sb.Append("1 0 obj << /Type /Catalog /Pages 2 0 R >> endobj\r\n");
            sb.Append("2 0 obj << /Type /Pages /Kids [3 0 R] /Count 1 >> endobj\r\n");
            sb.Append("3 0 obj << /Type /Page /Parent 2 0 R /MediaBox [0 0 612 792] /Contents 4 0 R");
            if (conTexto) sb.Append(" /Resources << /Font << /F1 << /Type /Font /Subtype /Type1 /BaseFont /Helvetica >> >> >>");
            sb.Append(" >> endobj\r\n");
            sb.Append("4 0 obj << /Length " + Encoding.ASCII.GetByteCount(contenidoStream) + " >>\r\nstream\r\n");
            sb.Append(contenidoStream);
            sb.Append("\r\nendstream\r\nendobj\r\n");
            sb.Append("xref\r\n0 5\r\n0000000000 65535 f\r\n0000000010 00000 n\r\n0000000060 00000 n\r\n0000000117 00000 n\r\n0000000250 00000 n\r\n");
            sb.Append("trailer << /Size 5 /Root 1 0 R >>\r\nstartxref\r\n400\r\n%%EOF\r\n");
            return Encoding.GetEncoding("iso-8859-1").GetBytes(sb.ToString());
        }
    }
}
