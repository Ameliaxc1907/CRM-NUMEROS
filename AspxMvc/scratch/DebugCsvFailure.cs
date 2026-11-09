using System;
using System.IO;
using System.Text;
using AspxMvc.GestionTributaria;

namespace TestScript
{
    class Program
    {
        static void Main(string[] args)
        {
            string path = @"C:\Users\ameli\Desktop\Mayores_Abril_2026_Formato_Alternativo\01_Libro_Mayor_Multicuenta_Abril_2026.csv";
            byte[] bytes = File.ReadAllBytes(path);

            var extractor = new ArrastreIvaExtractorService();
            using (var ms = new MemoryStream(bytes))
            {
                var preview = extractor.GenerarVistaPreviaMayor(
                    ms,
                    "01_Libro_Mayor_Multicuenta_Abril_2026.csv",
                    1,
                    1,
                    "AUTO",
                    "",
                    "",
                    (a, m) => a == 2026 && m == 4);

                Console.WriteLine("EsExitoso: " + preview.EsExitoso);
                Console.WriteLine("FormatoDetectado: " + preview.FormatoDetectado);
                Console.WriteLine("TipoDocumentoDetalle: " + preview.TipoDocumentoDetalle);
                Console.WriteLine("TotalFilasLeidas: " + preview.TotalFilasLeidas);
                Console.WriteLine("TotalFilasRechazadas: " + preview.TotalFilasRechazadas);
                Console.WriteLine("MensajeValidacion: " + preview.MensajeValidacion);
                Console.WriteLine("CuentasDetectadas: " + (preview.CuentasDetectadas != null ? preview.CuentasDetectadas.Count : 0));
                if (preview.ColumnasMapeadas != null)
                {
                    foreach (var col in preview.ColumnasMapeadas)
                    {
                        Console.WriteLine("Columna mapeada: " + col);
                    }
                }
            }
        }
    }
}
