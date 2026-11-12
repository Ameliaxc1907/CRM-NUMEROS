using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Xml.Linq;
using AspxMvc.GestionTributaria;

namespace AspxMvc.Tests
{
    public class TestCartaCdGeneration
    {
        public static void Main()
        {
            var con = new ArrastreConsolidacionDto
            {
                OrdenId = 9999,
                VentaId = 8888,
                ServicioId = 67,
                RazonSocialContribuyente = "JUAN PEREZ",
                RucContribuyente = "0999999003001",
                PeriodoDesde = "01/2024",
                PeriodoHasta = "06/2024"
            };

            var cliente = new Datos.CLIENTES
            {
                nombreRazonSocial = "JUAN PEREZ",
                numeroIdentificacion = "0999999003001",
                personaNatural = "SI",
                direccion = "Guayaquil"
            };

            var param = new ArrastreCartaCdParametrosDto
            {
                RazonSocial = "JUAN PEREZ",
                RucSujetoPasivo = "0999999003001",
                NombreRepresentante = "JUAN PEREZ",
                CedulaRepresentante = "0999999003",
                Ciudad = "Guayaquil"
            };

            var archivos = ArrastreIvaRepository.ObtenerInventarioArchivosCd(1025, 3151, false);

            byte[] bytes = ArrastreIvaExportService.GenerarCartaCdDocx(con, cliente, param, archivos);
            Console.WriteLine("Bytes: " + (bytes != null ? bytes.Length : 0));

            using (var ms = new MemoryStream(bytes))
            using (var zip = new ZipArchive(ms))
            {
                var entry = zip.GetEntry("word/document.xml");
                using (var reader = new StreamReader(entry.Open()))
                {
                    XDocument xdoc = XDocument.Parse(reader.ReadToEnd());
                    XNamespace w = "http://schemas.openxmlformats.org/wordprocessingml/2006/main";
                    int i = 0;
                    foreach (var p in xdoc.Descendants(w + "p"))
                    {
                        string t = string.Concat(p.Descendants(w + "t").Select(x => x.Value));
                        if (!string.IsNullOrWhiteSpace(t))
                            Console.WriteLine(string.Format("[P{0}] {1}", ++i, t));
                    }
                }
            }
        }
    }
}
