using System;
using System.IO;
using System.Linq;
using AspxMvc.GestionTributaria;

namespace TestIntegration
{
    class Program
    {
        static void Main(string[] args)
        {
            string dir = @"C:\Users\ameli\Desktop\Mayores_Abril_2026_Formato_Alternativo";
            var files = Directory.GetFiles(dir, "*.csv").OrderBy(f => f).ToList();
            var extractor = new ArrastreIvaExtractorService();

            Console.WriteLine("INICIANDO PRUEBAS DE INTEGRACION CSV REALES");
            Console.WriteLine("Directorio: " + dir);
            Console.WriteLine("Total archivos: " + files.Count);

            bool todoExitoso = true;

            foreach (var f in files)
            {
                string fileName = Path.GetFileName(f);
                Console.WriteLine("\n-------------------------------------------------------------");
                Console.WriteLine("PROBANDO: " + fileName);
                Console.WriteLine("-------------------------------------------------------------");

                using (var fs = File.OpenRead(f))
                {
                    var preview = extractor.GenerarVistaPreviaMayor(
                        fs, fileName, 1, 1, "AUTO", "", "", (anio, mes) => anio == 2026 && mes == 4);

                    Console.WriteLine("EsExitoso: " + preview.EsExitoso);
                    Console.WriteLine("Formato: " + preview.FormatoDetectado + " | Detalle: " + preview.TipoDocumentoDetalle);
                    Console.WriteLine("Mensaje: " + preview.MensajeValidacion);
                    Console.WriteLine("Filas Leidas: " + preview.TotalFilasLeidas + " | Rechazadas: " + preview.TotalFilasRechazadas);
                    Console.WriteLine("Columnas Mapeadas: " + string.Join(" ; ", preview.ColumnasMapeadas));
                    Console.WriteLine("Cuentas Detectadas: " + preview.CuentasDetectadas.Count);

                    if (!preview.EsExitoso || preview.TotalFilasRechazadas > 0 || preview.CuentasDetectadas.Count == 0)
                    {
                        todoExitoso = false;
                        Console.WriteLine("--> FALLO EN: " + fileName);
                    }

                    foreach (var cta in preview.CuentasDetectadas)
                    {
                        Console.WriteLine(string.Format("   * Cta {0}: [{1}] {2} => Rubro: {3} (Certeza: {4}, EnRango: {5}, Movs: {6})",
                            cta.Indice, cta.CodigoCuenta, cta.NombreCuenta, cta.RubroConfirmado, cta.NivelCerteza, cta.EstaEnRangoOrden, cta.CantidadMovimientos));
                        Console.WriteLine(string.Format("     Totales: Deb={0:N2}, Cred={1:N2}, Saldo={2:N2}", cta.TotalDebitos, cta.TotalCreditos, cta.SaldoFinal));
                    }
                }
            }

            Console.WriteLine("\n=============================================================");
            Console.WriteLine("RESULTADO GLOBAL: " + (todoExitoso ? "TODAS LAS PRUEBAS PASARON EXITOSAMENTE (100%)" : "EXISTIERON FALLOS"));
            Console.WriteLine("=============================================================");
        }
    }
}
