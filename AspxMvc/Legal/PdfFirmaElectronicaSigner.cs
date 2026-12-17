using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using Org.BouncyCastle.Asn1.X509;
using Org.BouncyCastle.Cms;
using Org.BouncyCastle.Crypto;
using Org.BouncyCastle.Crypto.Operators;
using Org.BouncyCastle.Pkcs;
using Org.BouncyCastle.Security;
using Org.BouncyCastle.Utilities.Collections;
using Org.BouncyCastle.X509;
using Org.BouncyCastle.X509.Store;
using UglyToad.PdfPig;
using UglyToad.PdfPig.Core;
using UglyToad.PdfPig.Tokens;
using BcX509 = Org.BouncyCastle.X509.X509Certificate;

namespace AspxMvc.Legal
{
    public sealed class ZonaFirmaPdfDto
    {
        public int page { get; set; }
        public double x { get; set; }
        public double y { get; set; }
        public string label { get; set; }
    }

    public sealed class ResultadoFirmadoPdfDto
    {
        public byte[] PdfBytes { get; set; }
        public string FirmanteNombre { get; set; }
        public string FirmanteIdentificacion { get; set; }
        public string EntidadCertificadora { get; set; }
        public DateTime FechaFirma { get; set; }
    }

    /// <summary>
    /// Firmador PDF PAdES (adbe.pkcs7.detached) usando BouncyCastle + PdfPig mediante actualización incremental.
    /// Compatible con FirmaEC, Adobe Reader y PdfFirmaElectronicaValidator.
    /// </summary>
    public static class PdfFirmaElectronicaSigner
    {
        private const int ContentsHexLength = 16384; // 8192 bytes DER

        public static ResultadoFirmadoPdfDto FirmarPdf(
            byte[] pdfBytes,
            byte[] p12Bytes,
            string p12Password,
            string razon,
            string ubicacion,
            List<ZonaFirmaPdfDto> zonas)
        {
            if (pdfBytes == null || pdfBytes.Length < 100)
                throw new InvalidOperationException("El documento PDF está vacío o no es válido.");
            if (p12Bytes == null || p12Bytes.Length < 50)
                throw new InvalidOperationException("El archivo de certificado (.p12 / .pfx) está vacío o no es válido.");
            if (string.IsNullOrEmpty(p12Password))
                throw new InvalidOperationException("Ingresa la contraseña (PIN) del certificado .p12.");

            // 1. Leer .p12 en memoria (nunca se persiste)
            Pkcs12Store store;
            try
            {
                store = new Pkcs12StoreBuilder().Build();
                using (var msP12 = new MemoryStream(p12Bytes))
                    store.Load(msP12, p12Password.ToCharArray());
            }
            catch (Exception)
            {
                throw new InvalidOperationException("No se pudo abrir el certificado .p12/.pfx. Verifica que el archivo sea válido y que la contraseña (PIN) sea correcta.");
            }

            string keyAlias = store.Aliases.FirstOrDefault(a => store.IsKeyEntry(a));
            if (string.IsNullOrEmpty(keyAlias))
                throw new InvalidOperationException("El archivo .p12/.pfx no contiene una clave privada para firmar.");

            AsymmetricKeyParameter privateKey = store.GetKey(keyAlias).Key;
            X509CertificateEntry[] chainEntries = store.GetCertificateChain(keyAlias);
            if (chainEntries == null || chainEntries.Length == 0)
                throw new InvalidOperationException("El archivo .p12/.pfx no contiene certificados.");

            var certChain = chainEntries.Select(c => c.Certificate).ToList();
            BcX509 signingCert = certChain[0];

            DateTime ahoraUtc = DateTime.UtcNow;
            DateTime ahoraEc = ahoraUtc.AddHours(-5);
            if (ahoraUtc < signingCert.NotBefore.ToUniversalTime() || ahoraUtc > signingCert.NotAfter.ToUniversalTime())
                throw new InvalidOperationException(string.Format(
                    "El certificado electrónico está fuera de vigencia ({0:dd/MM/yyyy} - {1:dd/MM/yyyy}).",
                    signingCert.NotBefore.ToLocalTime(), signingCert.NotAfter.ToLocalTime()));

            string firmanteNombre = ExtraerCn(signingCert.SubjectDN) ?? "Firmante Electrónico";
            string firmanteId = ExtraerIdentificacion(signingCert) ?? "";
            string entidadCa = ExtraerCn(signingCert.IssuerDN) ?? "";

            // 2. Inspeccionar estructura del PDF original con PdfPig
            int numPages;
            var pageBoxes = new Dictionary<int, double[]>();
            var pageRefs = new Dictionary<int, IndirectReference>();
            var pageExistingAnnots = new Dictionary<int, List<IToken>>();
            IndirectReference? rootRef = null;
            DictionaryToken rootDict = null;
            long prevXrefOffset;
            int maxObjNum = 0;
            bool esXrefStream = false;

            using (var doc = PdfDocument.Open(pdfBytes))
            {
                numPages = doc.NumberOfPages;
                if (numPages <= 0)
                    throw new InvalidOperationException("El PDF no contiene páginas.");

                // Obtener referencias indirectas de páginas desde el árbol /Pages
                var catalog = doc.Structure.Catalog;
                rootDict = catalog.CatalogDictionary;

                for (int p = 1; p <= numPages; p++)
                {
                    var page = doc.GetPage(p);
                    pageBoxes[p] = new[] { page.MediaBox.Bounds.Left, page.MediaBox.Bounds.Bottom, page.MediaBox.Bounds.Width, page.MediaBox.Bounds.Height };
                }

                // Recolectar referencias de páginas desde /Pages
                CollectPageRefs(r => doc.Structure.GetObject(r)?.Data, rootDict, pageRefs, pageExistingAnnots);
            }

            // Buscar startxref, Root ref, Info ref y maxObjNum en bytes crudos
            prevXrefOffset = BuscarUltimoStartXref(pdfBytes);
            if (prevXrefOffset <= 0)
                throw new InvalidOperationException("No se encontró tabla xref válida en el PDF.");

            string tailText = Encoding.ASCII.GetString(pdfBytes, (int)Math.Max(0, pdfBytes.Length - 8192), (int)Math.Min(8192, pdfBytes.Length));
            esXrefStream = DetectarXrefStream(pdfBytes, prevXrefOffset);
            int sizeOriginal = ExtraerSizeTrailer(pdfBytes, prevXrefOffset);
            rootRef = ExtraerRefTrailer(pdfBytes, prevXrefOffset, "/Root") ?? new IndirectReference(1, 0);
            IndirectReference? infoRef = ExtraerRefTrailer(pdfBytes, prevXrefOffset, "/Info");
            maxObjNum = Math.Max(sizeOriginal - 1, CalcularMaxObjNum(pdfBytes));

            // Normalizar zonas (si no mandan ninguna, poner 1 por defecto abajo izquierda)
            var zonasLimpias = (zonas != null && zonas.Count > 0)
                ? zonas.Take(3).ToList()
                : new List<ZonaFirmaPdfDto> { new ZonaFirmaPdfDto { page = 1, x = 8, y = 74, label = "Firma 1" } };

            foreach (var z in zonasLimpias)
            {
                if (z.page < 1) z.page = 1;
                if (z.page > numPages) z.page = numPages;
                z.x = Math.Max(1, Math.Min(72, z.x));
                z.y = Math.Max(1, Math.Min(85, z.y));
            }

            // 3. Construir actualización incremental
            // Objetos nuevos:
            //   sigObjNum: Diccionario /Type /Sig
            //   apObjNum: XObject Form de apariencia visual
            //   widgetObjNums[i]: Widget/Stamp por cada zona (hasta 3; el primero es /Widget /FT /Sig, los adicionales /Stamp)
            //   acroFormObjNum (si no existe o actualizamos Root)
            int nextObj = maxObjNum + 1;
            int sigObjNum = nextObj++;
            int apObjNum = nextObj++;
            var widgetObjNums = new List<int>();
            for (int i = 0; i < zonasLimpias.Count; i++) widgetObjNums.Add(nextObj++);

            string pdfFecha = ahoraEc.ToString("yyyyMMddHHmmss", CultureInfo.InvariantCulture) + "-05'00'";
            string razonLimpia = string.IsNullOrWhiteSpace(razon) ? "Firma Electrónica de Contrato" : razon.Trim();
            string ubicLimpia = string.IsNullOrWhiteSpace(ubicacion) ? "Ecuador" : ubicacion.Trim();

            var newObjects = new Dictionary<int, byte[]>();

            // A) Apariencia visual (XObject Form 200x58 pt)
            string apStream = ConstruirAparienciaStream(firmanteNombre, firmanteId, ahoraEc, razonLimpia);
            byte[] apStreamBytes = Encoding.GetEncoding(1252).GetBytes(apStream);
            string apHeader = string.Format(CultureInfo.InvariantCulture,
                "{0} 0 obj\n<< /Type /XObject /Subtype /Form /BBox [0 0 200 58] /Resources << /Font << /F1 << /Type /Font /Subtype /Type1 /BaseFont /Helvetica >> /F2 << /Type /Font /Subtype /Type1 /BaseFont /Helvetica-Bold >> >> >> /Length {1} >>\nstream\n",
                apObjNum, apStreamBytes.Length);
            newObjects[apObjNum] = ConcatBytes(
                Encoding.ASCII.GetBytes(apHeader),
                apStreamBytes,
                Encoding.ASCII.GetBytes("\nendstream\nendobj\n"));

            // B) Widgets / Anotaciones por cada zona
            var annotsPorPagina = new Dictionary<int, List<int>>();
            for (int i = 0; i < zonasLimpias.Count; i++)
            {
                var z = zonasLimpias[i];
                double[] box = pageBoxes.ContainsKey(z.page) ? pageBoxes[z.page] : new[] { 0.0, 0.0, 595.0, 842.0 };
                double pw = box[2], ph = box[3];
                double wPt = Math.Min(195.0, pw * 0.28);
                double hPt = wPt * (58.0 / 200.0);
                double llx = box[0] + (z.x / 100.0) * pw;
                double ury = box[1] + ph - (z.y / 100.0) * ph;
                double lly = Math.Max(box[1] + 6, ury - hPt);
                double urx = Math.Min(box[0] + pw - 6, llx + wPt);

                int wObj = widgetObjNums[i];
                string pageRefStr = pageRefs.ContainsKey(z.page) ? (pageRefs[z.page].ObjectNumber + " " + pageRefs[z.page].Generation + " R") : "";
                string pLine = string.IsNullOrEmpty(pageRefStr) ? "" : ("/P " + pageRefStr + " ");

                string wDict;
                if (i == 0)
                {
                    // Campo de firma criptográfica principal
                    string fieldName = "Signature_" + ahoraEc.ToString("yyyyMMddHHmmss", CultureInfo.InvariantCulture);
                    wDict = string.Format(CultureInfo.InvariantCulture,
                        "{0} 0 obj\n<< /Type /Annot /Subtype /Widget /FT /Sig /F 132 /T ({1}) /V {2} 0 R {3}/Rect [{4:0.##} {5:0.##} {6:0.##} {7:0.##}] /AP << /N {8} 0 R >> >>\nendobj\n",
                        wObj, EscPdf(fieldName), sigObjNum, pLine, llx, lly, urx, ury, apObjNum);
                }
                else
                {
                    // Estampas visuales adicionales (hasta 3 ubicaciones cubiertas por el mismo hash)
                    wDict = string.Format(CultureInfo.InvariantCulture,
                        "{0} 0 obj\n<< /Type /Annot /Subtype /Stamp /F 4 {1}/Rect [{2:0.##} {3:0.##} {4:0.##} {5:0.##}] /AP << /N {6} 0 R >> >>\nendobj\n",
                        wObj, pLine, llx, lly, urx, ury, apObjNum);
                }
                newObjects[wObj] = Encoding.ASCII.GetBytes(wDict);

                if (!annotsPorPagina.ContainsKey(z.page)) annotsPorPagina[z.page] = new List<int>();
                annotsPorPagina[z.page].Add(wObj);
            }

            // C) Actualizar páginas afectadas con /Annots
            foreach (var kv in annotsPorPagina)
            {
                int pNum = kv.Key;
                if (!pageRefs.ContainsKey(pNum)) continue;
                IndirectReference pRef = pageRefs[pNum];
                string rawPageDict = ExtraerObjetoCrudo(pdfBytes, (int)pRef.ObjectNumber);
                if (string.IsNullOrEmpty(rawPageDict)) continue;

                var refsList = new List<string>();
                if (pageExistingAnnots.ContainsKey(pNum))
                {
                    foreach (var tok in pageExistingAnnots[pNum])
                    {
                        if (tok is IndirectReferenceToken ir)
                            refsList.Add(ir.Data.ObjectNumber + " " + ir.Data.Generation + " R");
                    }
                }
                foreach (int wObj in kv.Value) refsList.Add(wObj + " 0 R");
                string annotsArr = "/Annots [" + string.Join(" ", refsList) + "]";
                string updatedPage = ReemplazarOInsertarEntradaDict(rawPageDict, "/Annots", annotsArr);
                newObjects[(int)pRef.ObjectNumber] = Encoding.ASCII.GetBytes(pRef.ObjectNumber + " " + pRef.Generation + " obj\n" + updatedPage + "\nendobj\n");
            }

            // D) Actualizar Root (/AcroForm << /Fields [...] /SigFlags 3 >>)
            string rawRootDict = ExtraerObjetoCrudo(pdfBytes, (int)rootRef.Value.ObjectNumber);
            if (!string.IsNullOrEmpty(rawRootDict))
            {
                var existingFields = new List<string>();
                if (rootDict != null && rootDict.TryGet(NameToken.AcroForm, out IToken afTok) && afTok is DictionaryToken afDict)
                {
                    if (afDict.TryGet(NameToken.Fields, out IToken fTok) && fTok is ArrayToken fArr)
                    {
                        foreach (var item in fArr.Data)
                            if (item is IndirectReferenceToken ir)
                                existingFields.Add(ir.Data.ObjectNumber + " " + ir.Data.Generation + " R");
                    }
                }
                existingFields.Add(widgetObjNums[0] + " 0 R");
                string acroFormEntry = "/AcroForm << /Fields [" + string.Join(" ", existingFields) + "] /SigFlags 3 >>";
                string updatedRoot = ReemplazarOInsertarEntradaDict(rawRootDict, "/AcroForm", acroFormEntry);
                newObjects[(int)rootRef.Value.ObjectNumber] = Encoding.ASCII.GetBytes(rootRef.Value.ObjectNumber + " " + rootRef.Value.Generation + " obj\n" + updatedRoot + "\nendobj\n");
            }

            // E) Objeto /Sig con placeholders exactos para /ByteRange y /Contents
            string byteRangePlaceholder = "[0 0000000000 0000000000 0000000000]";
            string contentsPlaceholder = "<" + new string('0', ContentsHexLength) + ">";
            string sigDictStr = string.Format(CultureInfo.InvariantCulture,
                "{0} 0 obj\n<< /Type /Sig /Filter /Adobe.PPKLite /SubFilter /adbe.pkcs7.detached /Name ({1}) /M (D:{2}) /Reason ({3}) /Location ({4}) /ByteRange {5} /Contents {6} >>\nendobj\n",
                sigObjNum, EscPdf(firmanteNombre), pdfFecha, EscPdf(razonLimpia), EscPdf(ubicLimpia), byteRangePlaceholder, contentsPlaceholder);
            newObjects[sigObjNum] = Encoding.ASCII.GetBytes(sigDictStr);

            // 4. Ensamblar PDF con actualización incremental
            byte[] assembled;
            int sigObjOffsetInFile = 0;
            using (var ms = new MemoryStream())
            {
                ms.Write(pdfBytes, 0, pdfBytes.Length);
                if (pdfBytes[pdfBytes.Length - 1] != (byte)'\n')
                    ms.WriteByte((byte)'\n');

                var offsets = new SortedDictionary<int, long>();
                foreach (var kv in newObjects.OrderBy(k => k.Key))
                {
                    offsets[kv.Key] = ms.Position;
                    if (kv.Key == sigObjNum) sigObjOffsetInFile = (int)ms.Position;
                    ms.Write(kv.Value, 0, kv.Value.Length);
                }

                int newSize = Math.Max(sizeOriginal, newObjects.Keys.Max() + 1);
                if (esXrefStream)
                {
                    int xrefStreamObjNum = newSize;
                    newSize++;
                    long xrefOffset = ms.Position;
                    offsets[xrefStreamObjNum] = xrefOffset;
                    byte[] xrefStreamBytes = ConstruirXrefStream(xrefStreamObjNum, newSize, prevXrefOffset, rootRef.Value, infoRef, offsets);
                    ms.Write(xrefStreamBytes, 0, xrefStreamBytes.Length);
                    byte[] trailerEnd = Encoding.ASCII.GetBytes("startxref\n" + xrefOffset + "\n%%EOF\n");
                    ms.Write(trailerEnd, 0, trailerEnd.Length);
                }
                else
                {
                    long xrefOffset = ms.Position;
                    var sbXref = new StringBuilder();
                    sbXref.Append("xref\n");
                    foreach (var kv in offsets)
                    {
                        sbXref.AppendFormat(CultureInfo.InvariantCulture, "{0} 1\n{1:0000000000} 00000 n \n", kv.Key, kv.Value);
                    }
                    sbXref.Append("trailer\n<< /Size ").Append(newSize)
                          .Append(" /Root ").Append(rootRef.Value.ObjectNumber).Append(" ").Append(rootRef.Value.Generation).Append(" R")
                          .Append(" /Prev ").Append(prevXrefOffset);
                    if (infoRef.HasValue)
                        sbXref.Append(" /Info ").Append(infoRef.Value.ObjectNumber).Append(" ").Append(infoRef.Value.Generation).Append(" R");
                    sbXref.Append(" >>\nstartxref\n").Append(xrefOffset).Append("\n%%EOF\n");
                    byte[] xrefBytes = Encoding.ASCII.GetBytes(sbXref.ToString());
                    ms.Write(xrefBytes, 0, xrefBytes.Length);
                }

                assembled = ms.ToArray();
            }

            // 5. Localizar /ByteRange y /Contents dentro de sigObj y calcular firma CMS real
            int brPos = IndexOfBytes(assembled, Encoding.ASCII.GetBytes(byteRangePlaceholder), sigObjOffsetInFile);
            int ctPos = IndexOfBytes(assembled, Encoding.ASCII.GetBytes(contentsPlaceholder), sigObjOffsetInFile);
            if (brPos < 0 || ctPos < 0)
                throw new InvalidOperationException("Error interno al preparar la estructura de firma PDF.");

            int contentsStart = ctPos; // '<'
            int contentsEnd = ctPos + contentsPlaceholder.Length; // después de '>'
            string actualBr = string.Format(CultureInfo.InvariantCulture, "[0 {0} {1} {2}]", contentsStart, contentsEnd, assembled.Length - contentsEnd);
            if (actualBr.Length > byteRangePlaceholder.Length)
                throw new InvalidOperationException("ByteRange excede longitud reservada.");
            string paddedBr = actualBr.PadRight(byteRangePlaceholder.Length, ' ');
            byte[] brBytes = Encoding.ASCII.GetBytes(paddedBr);
            Buffer.BlockCopy(brBytes, 0, assembled, brPos, brBytes.Length);

            // Bytes cubiertos por ByteRange
            byte[] signedDataInput = new byte[contentsStart + (assembled.Length - contentsEnd)];
            Buffer.BlockCopy(assembled, 0, signedDataInput, 0, contentsStart);
            Buffer.BlockCopy(assembled, contentsEnd, signedDataInput, contentsStart, assembled.Length - contentsEnd);

            // Generar CMS/PKCS#7 detached con cadena completa
            var gen = new CmsSignedDataGenerator();
            var signerInfoGen = new SignerInfoGeneratorBuilder()
                .Build(new Asn1SignatureFactory("SHA256withRSA", privateKey, new SecureRandom()), signingCert);
            gen.AddSignerInfoGenerator(signerInfoGen);
            var certStore = CollectionUtilities.CreateStore(certChain);
            gen.AddCertificates(certStore);

            CmsSignedData cms = gen.Generate(new CmsProcessableByteArray(signedDataInput), false);
            byte[] derCms = cms.GetEncoded();
            if (derCms.Length * 2 > ContentsHexLength)
                throw new InvalidOperationException("La firma PKCS#7 excede el espacio reservado en el PDF.");

            string hexCms = BitConverter.ToString(derCms).Replace("-", "").PadRight(ContentsHexLength, '0');
            byte[] hexBytes = Encoding.ASCII.GetBytes(hexCms);
            Buffer.BlockCopy(hexBytes, 0, assembled, contentsStart + 1, hexBytes.Length);

            return new ResultadoFirmadoPdfDto
            {
                PdfBytes = assembled,
                FirmanteNombre = firmanteNombre,
                FirmanteIdentificacion = firmanteId,
                EntidadCertificadora = entidadCa,
                FechaFirma = ahoraEc
            };
        }

        private static string ConstruirAparienciaStream(string nombre, string id, DateTime fechaEc, string razon)
        {
            string l1 = "FIRMADO ELECTRONICAMENTE";
            string l2 = Truncar(nombre, 34);
            string l3 = (!string.IsNullOrEmpty(id) ? "ID: " + id + " | " : "") + fechaEc.ToString("dd/MM/yyyy HH:mm", CultureInfo.InvariantCulture);
            string l4 = "Razon: " + Truncar(razon, 30);

            var sb = new StringBuilder();
            sb.Append("q\n");
            sb.Append("0.97 0.98 1.0 rg 0 0 200 58 re f\n");
            sb.Append("0.04 0.33 0.66 RG 1.2 w 0.6 0.6 198.8 56.8 re S\n");
            sb.Append("0.04 0.33 0.66 rg 6 6 24 46 re f\n");
            sb.Append("1 1 1 rg BT /F2 7 Tf 10 26 Td (EC) Tj ET\n");
            sb.Append("0.06 0.19 0.37 rg BT /F2 6.8 Tf 36 44 Td (").Append(EscPdf(l1)).Append(") Tj ET\n");
            sb.Append("0.08 0.11 0.16 rg BT /F2 7.2 Tf 36 33 Td (").Append(EscPdf(l2)).Append(") Tj ET\n");
            sb.Append("0.28 0.33 0.41 rg BT /F1 6.3 Tf 36 22 Td (").Append(EscPdf(l3)).Append(") Tj ET\n");
            sb.Append("0.28 0.33 0.41 rg BT /F1 6.0 Tf 36 11 Td (").Append(EscPdf(l4)).Append(") Tj ET\n");
            sb.Append("Q\n");
            return sb.ToString();
        }

        private static byte[] ConstruirXrefStream(
            int objNum, int size, long prevOffset, IndirectReference rootRef, IndirectReference? infoRef,
            SortedDictionary<int, long> offsets)
        {
            // Construir entradas /Index [id1 1 id2 1 ...] y datos binarios W=[1 4 1] (6 bytes por entrada)
            var indexSb = new StringBuilder();
            var binMs = new MemoryStream();
            foreach (var kv in offsets)
            {
                indexSb.Append(kv.Key).Append(" 1 ");
                binMs.WriteByte(1); // type 1: in-use
                uint off = (uint)kv.Value;
                binMs.WriteByte((byte)((off >> 24) & 0xFF));
                binMs.WriteByte((byte)((off >> 16) & 0xFF));
                binMs.WriteByte((byte)((off >> 8) & 0xFF));
                binMs.WriteByte((byte)(off & 0xFF));
                binMs.WriteByte(0); // generation 0
            }
            byte[] streamData = binMs.ToArray();
            var hdr = new StringBuilder();
            hdr.AppendFormat(CultureInfo.InvariantCulture,
                "{0} 0 obj\n<< /Type /XRef /Size {1} /Prev {2} /Root {3} {4} R ",
                objNum, size, prevOffset, rootRef.ObjectNumber, rootRef.Generation);
            if (infoRef.HasValue)
                hdr.AppendFormat(CultureInfo.InvariantCulture, "/Info {0} {1} R ", infoRef.Value.ObjectNumber, infoRef.Value.Generation);
            hdr.AppendFormat(CultureInfo.InvariantCulture,
                "/W [1 4 1] /Index [{0}] /Length {1} >>\nstream\n",
                indexSb.ToString().Trim(), streamData.Length);

            return ConcatBytes(
                Encoding.ASCII.GetBytes(hdr.ToString()),
                streamData,
                Encoding.ASCII.GetBytes("\nendstream\nendobj\n"));
        }

        private static void CollectPageRefs(
            Func<IndirectReference, IToken> resolver,
            DictionaryToken rootDict,
            Dictionary<int, IndirectReference> pageRefs,
            Dictionary<int, List<IToken>> pageAnnots)
        {
            if (rootDict == null || !rootDict.TryGet(NameToken.Pages, out IToken pagesTok)) return;
            int idx = 1;
            WalkPagesNode(resolver, pagesTok, ref idx, pageRefs, pageAnnots);
        }

        private static void WalkPagesNode(
            Func<IndirectReference, IToken> resolver,
            IToken nodeTok,
            ref int pageIdx,
            Dictionary<int, IndirectReference> pageRefs,
            Dictionary<int, List<IToken>> pageAnnots)
        {
            IndirectReference? nodeRef = (nodeTok as IndirectReferenceToken)?.Data;
            DictionaryToken dict = nodeTok as DictionaryToken;
            if (dict == null && nodeRef.HasValue)
                dict = resolver(nodeRef.Value) as DictionaryToken;
            if (dict == null) return;

            string typeName = (dict.TryGet(NameToken.Type, out IToken tTok) && tTok is NameToken nt) ? nt.Data : "";
            if (typeName == "Page")
            {
                if (nodeRef.HasValue) pageRefs[pageIdx] = nodeRef.Value;
                if (dict.TryGet(NameToken.Annots, out IToken aTok))
                {
                    var arr = aTok as ArrayToken;
                    if (arr == null && aTok is IndirectReferenceToken aRef)
                        arr = resolver(aRef.Data) as ArrayToken;
                    if (arr != null)
                        pageAnnots[pageIdx] = arr.Data.ToList();
                }
                pageIdx++;
                return;
            }

            if (dict.TryGet(NameToken.Kids, out IToken kTok))
            {
                var arr = kTok as ArrayToken;
                if (arr == null && kTok is IndirectReferenceToken kRef)
                    arr = resolver(kRef.Data) as ArrayToken;
                if (arr != null)
                {
                    foreach (var kid in arr.Data)
                        WalkPagesNode(resolver, kid, ref pageIdx, pageRefs, pageAnnots);
                }
            }
        }

        private static string ExtraerObjetoCrudo(byte[] pdfBytes, int objNum)
        {
            string pattern = objNum + " 0 obj";
            byte[] patBytes = Encoding.ASCII.GetBytes(pattern);
            int idx = IndexOfBytes(pdfBytes, patBytes, 0);
            while (idx >= 0)
            {
                if (idx == 0 || pdfBytes[idx - 1] == '\n' || pdfBytes[idx - 1] == '\r' || pdfBytes[idx - 1] == ' ')
                {
                    int start = idx + patBytes.Length;
                    int end = IndexOfBytes(pdfBytes, Encoding.ASCII.GetBytes("endobj"), start);
                    if (end > start)
                    {
                        string raw = Encoding.ASCII.GetString(pdfBytes, start, end - start).Trim();
                        int dictStart = raw.IndexOf("<<", StringComparison.Ordinal);
                        int dictEnd = raw.LastIndexOf(">>", StringComparison.Ordinal);
                        if (dictStart >= 0 && dictEnd > dictStart)
                            return raw.Substring(dictStart, dictEnd - dictStart + 2);
                    }
                }
                idx = IndexOfBytes(pdfBytes, patBytes, idx + patBytes.Length);
            }
            return null;
        }

        private static string ReemplazarOInsertarEntradaDict(string dict, string key, string newEntry)
        {
            int kIdx = dict.IndexOf(key, StringComparison.Ordinal);
            if (kIdx >= 0)
            {
                int valStart = kIdx + key.Length;
                while (valStart < dict.Length && char.IsWhiteSpace(dict[valStart])) valStart++;
                int valEnd = valStart;
                if (valStart < dict.Length && dict[valStart] == '[')
                {
                    int depth = 0;
                    while (valEnd < dict.Length)
                    {
                        if (dict[valEnd] == '[') depth++;
                        else if (dict[valEnd] == ']') { depth--; if (depth == 0) { valEnd++; break; } }
                        valEnd++;
                    }
                }
                else if (valStart + 1 < dict.Length && dict[valStart] == '<' && dict[valStart + 1] == '<')
                {
                    int depth = 0;
                    while (valEnd + 1 < dict.Length)
                    {
                        if (dict[valEnd] == '<' && dict[valEnd + 1] == '<') { depth++; valEnd += 2; continue; }
                        if (dict[valEnd] == '>' && dict[valEnd + 1] == '>') { depth--; valEnd += 2; if (depth == 0) break; continue; }
                        valEnd++;
                    }
                }
                else
                {
                    // Indirect reference like "12 0 R"
                    int rIdx = dict.IndexOf(" R", valStart, StringComparison.Ordinal);
                    if (rIdx > valStart && rIdx - valStart < 20) valEnd = rIdx + 2;
                }
                return dict.Substring(0, kIdx) + newEntry + dict.Substring(valEnd);
            }
            int lastClose = dict.LastIndexOf(">>", StringComparison.Ordinal);
            return dict.Substring(0, lastClose) + " " + newEntry + " >>";
        }

        private static long BuscarUltimoStartXref(byte[] pdfBytes)
        {
            int scanLen = Math.Min(pdfBytes.Length, 4096);
            string tail = Encoding.ASCII.GetString(pdfBytes, pdfBytes.Length - scanLen, scanLen);
            int idx = tail.LastIndexOf("startxref", StringComparison.Ordinal);
            if (idx < 0) return -1;
            string after = tail.Substring(idx + 9).Trim();
            var sb = new StringBuilder();
            foreach (char ch in after)
            {
                if (char.IsDigit(ch)) sb.Append(ch);
                else if (sb.Length > 0) break;
            }
            long val;
            return long.TryParse(sb.ToString(), out val) ? val : -1;
        }

        private static bool DetectarXrefStream(byte[] pdfBytes, long offset)
        {
            if (offset < 0 || offset >= pdfBytes.Length) return false;
            int len = (int)Math.Min(256, pdfBytes.Length - offset);
            string s = Encoding.ASCII.GetString(pdfBytes, (int)offset, len);
            return !s.TrimStart().StartsWith("xref", StringComparison.Ordinal) && s.Contains("/XRef");
        }

        private static int ExtraerSizeTrailer(byte[] pdfBytes, long xrefOffset)
        {
            int start = (int)Math.Max(0, xrefOffset);
            int len = (int)Math.Min(4096, pdfBytes.Length - start);
            string s = Encoding.ASCII.GetString(pdfBytes, start, len);
            int idx = s.IndexOf("/Size", StringComparison.Ordinal);
            if (idx < 0) return 1;
            string sub = s.Substring(idx + 5).Trim();
            var sb = new StringBuilder();
            foreach (char ch in sub)
            {
                if (char.IsDigit(ch)) sb.Append(ch);
                else if (sb.Length > 0) break;
            }
            int size;
            return int.TryParse(sb.ToString(), out size) ? size : 1;
        }

        private static IndirectReference? ExtraerRefTrailer(byte[] pdfBytes, long xrefOffset, string key)
        {
            int start = (int)Math.Max(0, xrefOffset);
            int len = (int)Math.Min(4096, pdfBytes.Length - start);
            string s = Encoding.ASCII.GetString(pdfBytes, start, len);
            int idx = s.IndexOf(key, StringComparison.Ordinal);
            if (idx < 0) return null;
            string sub = s.Substring(idx + key.Length).Trim();
            var parts = sub.Split(new[] { ' ', '\r', '\n', '\t' }, StringSplitOptions.RemoveEmptyEntries);
            int o, g;
            if (parts.Length >= 3 && parts[2].StartsWith("R", StringComparison.Ordinal) && int.TryParse(parts[0], out o) && int.TryParse(parts[1], out g))
                return new IndirectReference(o, g);
            return null;
        }

        private static int CalcularMaxObjNum(byte[] pdfBytes)
        {
            string s = Encoding.ASCII.GetString(pdfBytes);
            int max = 0;
            int idx = 0;
            while ((idx = s.IndexOf(" 0 obj", idx, StringComparison.Ordinal)) > 0)
            {
                int p = idx - 1;
                while (p >= 0 && char.IsDigit(s[p])) p--;
                int val;
                if (p + 1 < idx && int.TryParse(s.Substring(p + 1, idx - p - 1), out val) && val > max && val < 500000)
                    max = val;
                idx += 6;
            }
            return max;
        }

        private static int IndexOfBytes(byte[] haystack, byte[] needle, int startIndex)
        {
            for (int i = startIndex; i <= haystack.Length - needle.Length; i++)
            {
                bool match = true;
                for (int j = 0; j < needle.Length; j++)
                {
                    if (haystack[i + j] != needle[j]) { match = false; break; }
                }
                if (match) return i;
            }
            return -1;
        }

        private static byte[] ConcatBytes(params byte[][] arrays)
        {
            int total = arrays.Sum(a => a.Length);
            byte[] res = new byte[total];
            int pos = 0;
            foreach (var a in arrays) { Buffer.BlockCopy(a, 0, res, pos, a.Length); pos += a.Length; }
            return res;
        }

        private static string EscPdf(string s)
        {
            if (string.IsNullOrEmpty(s)) return "";
            return s.Replace("\\", "\\\\").Replace("(", "\\(").Replace(")", "\\)");
        }

        private static string Truncar(string s, int max)
        {
            if (string.IsNullOrEmpty(s)) return "";
            return s.Length <= max ? s : s.Substring(0, max - 2) + "..";
        }

        private static string ExtraerCn(X509Name dn)
        {
            if (dn == null) return null;
            var vals = dn.GetValueList(X509Name.CN);
            return (vals != null && vals.Count > 0) ? Convert.ToString(vals[0]) : null;
        }

        private static string ExtraerIdentificacion(BcX509 cert)
        {
            if (cert?.SubjectDN == null) return null;
            var sn = cert.SubjectDN.GetValueList(X509Name.SerialNumber);
            if (sn != null && sn.Count > 0) return Convert.ToString(sn[0]);
            return null;
        }
    }
}
