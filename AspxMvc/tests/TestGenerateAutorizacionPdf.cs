using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;

public class TestGenerateAutorizacionPdf
{
    public static void Main()
    {
        var datos = new DatosPrueba
        {
            NombreCompleto = "QUELAL ALARCON MIRIAN PATRICIA",
            Cedula = "1711260180",
            Ruc = "1711260180001",
            Domicilio = "Quito, Distrito Metropolitano",
            FechaGeneracion = new DateTime(2026, 3, 24),
            NombreEmpresa = "NUMEROS ASESORIA LEGAL Y TRIBUTARIA S.A.S.",
            RucEmpresa = "1793225825001",
            RepresentanteLegalEmpresa = "JARA MORILLO MERCEDES JEANNETH"
        };

        byte[] pdf = GenerarPdf(datos);
        File.WriteAllBytes(@"c:\Users\ameli\source\repos\CRM\AspxMvc\tests\test_autorizacion_generada.pdf", pdf);
        Console.WriteLine("PDF generado con exito: " + pdf.Length + " bytes");
    }

    public class DatosPrueba
    {
        public string NombreCompleto { get; set; }
        public string Cedula { get; set; }
        public string Ruc { get; set; }
        public string Domicilio { get; set; }
        public DateTime FechaGeneracion { get; set; }
        public string NombreEmpresa { get; set; }
        public string RucEmpresa { get; set; }
        public string RepresentanteLegalEmpresa { get; set; }
    }

    public class WordRun
    {
        public string Word { get; set; }
        public bool IsBold { get; set; }
        public WordRun(string word, bool isBold)
        {
            Word = word;
            IsBold = isBold;
        }
    }

    public static byte[] GenerarPdf(DatosPrueba datos)
    {
        Encoding enc = Encoding.GetEncoding(1252);

        var parrafos = new List<Tuple<List<WordRun>, bool, float>>();

        List<WordRun> ConstruirPalabras(params Tuple<string, bool>[] fragmentos)
        {
            var res = new List<WordRun>();
            foreach (var frag in fragmentos)
            {
                string text = frag.Item1;
                bool bold = frag.Item2;
                if (string.IsNullOrEmpty(text)) continue;

                // Si empieza con puntuación pegada a la palabra anterior (coma, punto, dos puntos)
                int start = 0;
                while (start < text.Length && (text[start] == ',' || text[start] == '.' || text[start] == ':' || text[start] == ';'))
                {
                    if (res.Count > 0)
                        res[res.Count - 1].Word += text[start];
                    start++;
                }

                if (start >= text.Length) continue;

                string restante = text.Substring(start);
                string[] parts = restante.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                foreach (string p in parts)
                {
                    res.Add(new WordRun(p, bold));
                }
            }
            return res;
        }

        // Párrafo 1: Intro
        parrafos.Add(Tuple.Create(ConstruirPalabras(
            Tuple.Create("Yo, ", false),
            Tuple.Create(datos.NombreCompleto, true),
            Tuple.Create(", portador(a) de la cédula de ciudadanía No. ", false),
            Tuple.Create(datos.Cedula, true),
            Tuple.Create(", con RUC No. ", false),
            Tuple.Create(datos.Ruc, true),
            Tuple.Create(", con domicilio en la ciudad de " + datos.Domicilio + ", por medio del presente documento declaro de manera expresa, voluntaria e irrevocable, que:", false)
        ), false, 14f));

        // Párrafo 2: AUTORIZO
        parrafos.Add(Tuple.Create(ConstruirPalabras(
            Tuple.Create("AUTORIZO", true),
            Tuple.Create(" a la empresa ", false),
            Tuple.Create(datos.NombreEmpresa, true),
            Tuple.Create(", con RUC No. ", false),
            Tuple.Create(datos.RucEmpresa, true),
            Tuple.Create(", por medio de su representante legal el (la) señor(a) ", false),
            Tuple.Create(datos.RepresentanteLegalEmpresa, true),
            Tuple.Create(", para que en mi nombre y representación:", false)
        ), false, 14f));

        // Bullet 1
        parrafos.Add(Tuple.Create(ConstruirPalabras(
            Tuple.Create("Efectúe el ", false),
            Tuple.Create("endoso de la Nota de Crédito desmaterializada", true),
            Tuple.Create(", a través del sistema del Servicio de Rentas Internas (SRI).", false)
        ), true, 8f));

        // Bullet 2
        parrafos.Add(Tuple.Create(ConstruirPalabras(
            Tuple.Create("Proceda a la ", false),
            Tuple.Create("negociación", true),
            Tuple.Create(" de dicha nota de crédito desmaterializada, bajo la tasa de canje más favorable disponible, procurando el mayor beneficio económico.", false)
        ), true, 8f));

        // Bullet 3
        parrafos.Add(Tuple.Create(ConstruirPalabras(
            Tuple.Create("Realice una ", false),
            Tuple.Create("liquidación detallada", true),
            Tuple.Create(", que refleje los montos efectivamente recuperados, los descuentos aplicados, los honorarios generados por dicha negociación.", false)
        ), true, 14f));

        // Párrafo 3: Honorarios
        parrafos.Add(Tuple.Create(ConstruirPalabras(
            Tuple.Create("Por medio de la presente dejo constancia que asumo los honorarios, comisión o gastos generados por la conversión de la Nota de Crédito en efectivo.", false)
        ), false, 14f));

        // Párrafo 4: Conformidad
        parrafos.Add(Tuple.Create(ConstruirPalabras(
            Tuple.Create("Declaro haber sido debidamente informada sobre el alcance de esta autorización, y manifiesto mi conformidad con todos los términos aquí establecidos, dejando constancia de que la presente autorización es otorgada de forma libre, voluntaria e informada.", false)
        ), false, 14f));

        // Párrafo 5: Suscripción
        string mesTexto = datos.FechaGeneracion.ToString("MMMM", new CultureInfo("es-EC")).ToLowerInvariant();
        string textoFecha = string.Format("En fe de lo cual, suscribo el presente documento en la ciudad de Quito, D.M., a los {0} días del mes de {1} de {2}.",
            datos.FechaGeneracion.Day, mesTexto, datos.FechaGeneracion.Year);
        parrafos.Add(Tuple.Create(ConstruirPalabras(
            Tuple.Create(textoFecha, false)
        ), false, 75f));

        StringBuilder content = new StringBuilder();

        // Título centrado
        string titulo = "AUTORIZACIÓN PARA NEGOCIACIÓN DE NOTA DE CRÉDITO";
        float anchoTitulo = MedirTexto(titulo, true, 12f);
        float xTitulo = (612f - anchoTitulo) / 2f;
        float yActual = 747.6f;

        content.Append("BT\n/F2 12 Tf\n")
               .Append(xTitulo.ToString("0.00", CultureInfo.InvariantCulture)).Append(" ")
               .Append(yActual.ToString("0.00", CultureInfo.InvariantCulture)).Append(" Td\n(")
               .Append(EscaparPdf(titulo)).Append(") Tj\nET\n");

        yActual -= 30.8f;
        float margenIzquierdo = 85.1f;
        float anchoTextoNormal = 441.8f;
        float indentBullet = 103.1f;
        float anchoTextoBullet = 405.8f;
        float leading = 16.8f;

        foreach (var parrafo in parrafos)
        {
            bool esBullet = parrafo.Item2;
            float margenX = esBullet ? 121.1f : margenIzquierdo;
            float anchoMax = esBullet ? anchoTextoBullet : anchoTextoNormal;

            // Renderizar bullet symbol • (\225)
            if (esBullet)
            {
                content.Append("BT\n/F1 12 Tf\n")
                       .Append(indentBullet.ToString("0.00", CultureInfo.InvariantCulture)).Append(" ")
                       .Append(yActual.ToString("0.00", CultureInfo.InvariantCulture)).Append(" Td\n(\\225) Tj\nET\n");
            }

            var lineas = DividirPalabrasEnLineas(parrafo.Item1, anchoMax, 12f);
            for (int lIdx = 0; lIdx < lineas.Count; lIdx++)
            {
                var linea = lineas[lIdx];
                bool esUltimaLinea = (lIdx == lineas.Count - 1);

                float sumaAnchoPalabras = 0f;
                int huecos = linea.Count - 1;
                foreach (var w in linea)
                    sumaAnchoPalabras += MedirTexto(w.Word, w.IsBold, 12f);

                float espacioEntrePalabras = 3.336f;
                if (!esUltimaLinea && huecos > 0)
                {
                    float espacioSobrante = anchoMax - sumaAnchoPalabras;
                    if (espacioSobrante > 0 && espacioSobrante / huecos <= 10f)
                    {
                        espacioEntrePalabras = espacioSobrante / huecos;
                    }
                }

                float xCursor = margenX;
                for (int wIdx = 0; wIdx < linea.Count; wIdx++)
                {
                    var w = linea[wIdx];
                    string fontName = w.IsBold ? "/F2" : "/F1";
                    content.Append("BT\n").Append(fontName).Append(" 12 Tf\n")
                           .Append(xCursor.ToString("0.00", CultureInfo.InvariantCulture)).Append(" ")
                           .Append(yActual.ToString("0.00", CultureInfo.InvariantCulture)).Append(" Td\n(")
                           .Append(EscaparPdf(w.Word)).Append(") Tj\nET\n");

                    xCursor += MedirTexto(w.Word, w.IsBold, 12f);
                    if (wIdx < linea.Count - 1)
                        xCursor += espacioEntrePalabras;
                }
                yActual -= leading;
            }

            yActual -= parrafo.Item3;
        }

        // Bloque final de firma
        content.Append("BT\n/F1 12 Tf\n")
               .Append(margenIzquierdo.ToString("0.00", CultureInfo.InvariantCulture)).Append(" ")
               .Append(yActual.ToString("0.00", CultureInfo.InvariantCulture)).Append(" Td\n(")
               .Append(EscaparPdf(datos.NombreCompleto)).Append(") Tj\nET\n");

        yActual -= leading;
        content.Append("BT\n/F1 12 Tf\n")
               .Append(margenIzquierdo.ToString("0.00", CultureInfo.InvariantCulture)).Append(" ")
               .Append(yActual.ToString("0.00", CultureInfo.InvariantCulture)).Append(" Td\n(RUC Nro. ")
               .Append(EscaparPdf(datos.Ruc)).Append(") Tj\nET\n");

        byte[] streamBytes = enc.GetBytes(content.ToString());

        List<byte[]> objetos = new List<byte[]>();
        objetos.Add(new byte[0]); // 0 dummy

        // 1: Catalog
        objetos.Add(enc.GetBytes("<< /Type /Catalog /Pages 2 0 R >>"));
        // 2: Pages
        objetos.Add(enc.GetBytes("<< /Type /Pages /Kids [3 0 R] /Count 1 >>"));
        // 3: Page
        objetos.Add(enc.GetBytes("<< /Type /Page /Parent 2 0 R /MediaBox [0 0 612 792] /Resources << /Font << /F1 4 0 R /F2 5 0 R >> >> /Contents 6 0 R >>"));
        // 4: Font F1 (Helvetica)
        objetos.Add(enc.GetBytes("<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica /Encoding /WinAnsiEncoding >>"));
        // 5: Font F2 (Helvetica-Bold)
        objetos.Add(enc.GetBytes("<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica-Bold /Encoding /WinAnsiEncoding >>"));
        // 6: Content Stream
        byte[] streamHeader = enc.GetBytes("<< /Length " + streamBytes.Length + " >>\nstream\n");
        byte[] streamFooter = enc.GetBytes("\nendstream");
        byte[] streamObj = new byte[streamHeader.Length + streamBytes.Length + streamFooter.Length];
        Buffer.BlockCopy(streamHeader, 0, streamObj, 0, streamHeader.Length);
        Buffer.BlockCopy(streamBytes, 0, streamObj, streamHeader.Length, streamBytes.Length);
        Buffer.BlockCopy(streamFooter, 0, streamObj, streamHeader.Length + streamBytes.Length, streamFooter.Length);
        objetos.Add(streamObj);

        using (MemoryStream ms = new MemoryStream())
        {
            byte[] header = enc.GetBytes("%PDF-1.4\n");
            ms.Write(header, 0, header.Length);

            long[] offsets = new long[objetos.Count];
            for (int i = 1; i < objetos.Count; i++)
            {
                offsets[i] = ms.Position;
                byte[] objHead = enc.GetBytes(i + " 0 obj\n");
                ms.Write(objHead, 0, objHead.Length);
                ms.Write(objetos[i], 0, objetos[i].Length);
                byte[] objFoot = enc.GetBytes("\nendobj\n");
                ms.Write(objFoot, 0, objFoot.Length);
            }

            long xrefOffset = ms.Position;
            byte[] xrefHead = enc.GetBytes("xref\n0 " + objetos.Count + "\n0000000000 65535 f \n");
            ms.Write(xrefHead, 0, xrefHead.Length);

            for (int i = 1; i < objetos.Count; i++)
            {
                byte[] entry = enc.GetBytes(offsets[i].ToString("D10") + " 00000 n \n");
                ms.Write(entry, 0, entry.Length);
            }

            byte[] trailer = enc.GetBytes("trailer\n<< /Size " + objetos.Count + " /Root 1 0 R >>\nstartxref\n" + xrefOffset + "\n%%EOF");
            ms.Write(trailer, 0, trailer.Length);

            return ms.ToArray();
        }
    }

    private static List<List<WordRun>> DividirPalabrasEnLineas(List<WordRun> palabras, float anchoMax, float tamanoFuente)
    {
        var lineas = new List<List<WordRun>>();
        var lineaActual = new List<WordRun>();
        float anchoLineaActual = 0f;
        float espacioBase = 3.336f;

        foreach (var pal in palabras)
        {
            float anchoPalabra = MedirTexto(pal.Word, pal.IsBold, tamanoFuente);
            float espacioNecesario = lineaActual.Count > 0 ? espacioBase : 0f;

            if (anchoLineaActual + espacioNecesario + anchoPalabra > anchoMax && lineaActual.Count > 0)
            {
                lineas.Add(lineaActual);
                lineaActual = new List<WordRun>();
                anchoLineaActual = 0f;
                espacioNecesario = 0f;
            }

            lineaActual.Add(pal);
            anchoLineaActual += espacioNecesario + anchoPalabra;
        }

        if (lineaActual.Count > 0)
            lineas.Add(lineaActual);

        return lineas;
    }

    private static float MedirTexto(string texto, bool isBold, float tamano)
    {
        if (string.IsNullOrEmpty(texto)) return 0f;
        float factor = tamano / 1000f;
        float total = 0f;
        foreach (char c in texto)
        {
            total += ObtenerAnchoGlifo(c, isBold) * factor;
        }
        return total;
    }

    private static float ObtenerAnchoGlifo(char c, bool isBold)
    {
        if (c == ' ') return 278f;
        if (c == '.' || c == ',' || c == ':' || c == ';') return 278f;
        if (c == '(' || c == ')') return 333f;
        if (c == 'i' || c == 'l' || c == 'I' || c == 'í' || c == 'Í') return 278f;
        if (c == 'f' || c == 't' || c == 'j' || c == 'r') return isBold ? 389f : 333f;
        if (c == 'm' || c == 'w' || c == 'M' || c == 'W') return isBold ? 944f : 833f;
        if (char.IsUpper(c)) return isBold ? 722f : 667f;
        if (char.IsDigit(c)) return 556f;
        if (c == 'e' || c == 'a' || c == 'o' || c == 'u' || c == 'c' || c == 's' || c == 'n' || c == 'd' || c == 'p' || c == 'q' || c == 'b' || c == 'g' || c == 'h' || c == 'v' || c == 'k' || c == 'x' || c == 'y' || c == 'z' || c == 'á' || c == 'é' || c == 'ó' || c == 'ú' || c == 'ñ')
            return isBold ? 610f : 556f;
        return isBold ? 600f : 500f;
    }

    private static string EscaparPdf(string texto)
    {
        return (texto ?? string.Empty).Replace("\\", "\\\\").Replace("(", "\\(").Replace(")", "\\)");
    }
}
