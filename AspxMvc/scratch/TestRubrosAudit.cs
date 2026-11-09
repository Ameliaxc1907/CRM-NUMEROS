using System;
using System.IO;
using AspxMvc.GestionTributaria;

namespace TestScript
{
    class Program
    {
        static void Main(string[] args)
        {
            var cuentas = new[] {
                new { Cod = "1.1.03.01", Nom = "Retenciones de IVA recibidas", Sug = TipoMayorContable.RetencionesIva },
                new { Cod = "2.1.01.01", Nom = "IVA generado en ventas", Sug = TipoMayorContable.IvaVentas },
                new { Cod = "1.1.03.02", Nom = "IVA pagado en compras", Sug = TipoMayorContable.IvaCompras },
                new { Cod = "1.1.03.03", Nom = "Crédito tributario por adquisiciones", Sug = TipoMayorContable.CreditoAdquisiciones },
                new { Cod = "1.1.03.04", Nom = "Crédito tributario por retenciones IVA", Sug = TipoMayorContable.CreditoRetenciones }
            };

            foreach (var c in cuentas)
            {
                string certeza, just;
                string rubro = ArrastreIvaExtractorService.DetectarRubroContableDetallado(c.Cod, c.Nom, "Mayor.csv", "", out certeza, out just);
                Console.WriteLine(string.Format("Cta: {0} ({1}) => Rubro: {2} | Certeza: {3} | Esperado: {4} | Match: {5}",
                    c.Cod, c.Nom, rubro, certeza, c.Sug, rubro == c.Sug));
            }
        }
    }
}
