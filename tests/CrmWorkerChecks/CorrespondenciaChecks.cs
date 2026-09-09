using ApiTramites.Services;
using UglyToad.PdfPig;
using UglyToad.PdfPig.DocumentLayoutAnalysis.TextExtractor;

internal static class CorrespondenciaChecks
{
    public static void Run()
    {
        const string actual = "1170120260497826", reclamo = "1170120260157678", anterior = "1170120250991105";
        void Check(bool ok, string caso) { if (!ok) throw new Exception(caso); Console.WriteLine("OK: " + caso); }
        var texto = $"TRÁMITE No. {actual}\nCONSIDERANDO: Antecedente {reclamo} y solicitud {anterior}";
        Check(SriDocumentoTramite.Corresponde(texto, actual), "Reconoce el trámite titular");
        Check(!SriDocumentoTramite.Corresponde(texto, reclamo), "Rechaza el reclamo citado como antecedente");
        Check(!SriDocumentoTramite.Corresponde(texto, anterior), "Rechaza la solicitud original citada");
        Check(!SriDocumentoTramite.Corresponde($"Referencia {actual} y {reclamo}", actual), "Sin encabezado y con varias referencias: ambiguo");
        Check(SriDocumentoTramite.Corresponde($"Contestación del trámite {actual}", actual), "Formato simple con referencia única");

        var directorio = "AspxMvc/Documentos/SeguimientoTramites/1170120260157678/AZURIANECUADOR S.A.S";
        var leer = typeof(SriService).Assembly.GetType("ApiTramites.CrmWorker.ValorAprobadoPdf")!.GetMethod("Leer")!;
        foreach (var caso in new[] { ("117012026RDEV0885176.pdf", actual, 51403.52m), ("117012026RREC0639048.pdf", reclamo, 31153.45m) })
        {
            var ruta = Path.Combine(directorio, caso.Item1);
            if (!File.Exists(ruta)) throw new FileNotFoundException("Falta PDF local de regresión", ruta);
            using var pdf = PdfDocument.Open(ruta);
            var contenido = string.Join("\n", pdf.GetPages().Select(p => ContentOrderTextExtractor.GetText(p)));
            foreach (var tramite in new[] { actual, reclamo, anterior })
            {
                Check(SriDocumentoTramite.Corresponde(contenido, tramite) == (tramite == caso.Item2), caso.Item1 + " propietario " + tramite);
                var importe = (decimal?)leer.Invoke(null, new object?[] { ruta, tramite, caso.Item3 });
                Check(importe == (tramite == caso.Item2 ? caso.Item3 : null), caso.Item1 + " valor aislado " + tramite + ": " + importe);
            }
        }
    }
}
