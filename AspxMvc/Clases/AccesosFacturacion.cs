using System;
using System.Collections.Generic;

namespace AspxMvc.Clases
{
    public static class AccesosFacturacion
    {
        public const string Efact = "https://efact.numericasoftware.com/";
        private static readonly Dictionary<string, string> Enlaces = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            { "Efact", Efact },
            { "Iconta", "https://sistema.iconta.ec/login" },
            { "Contifico", "https://app.contifico.com/sistema/" },
            { "Perseo", "https://perseo.app/sistema" },
            { "Fenix", "https://fenixcorp.fenixerp.com/web/login" }
        };

        public static string Json { get { return Newtonsoft.Json.JsonConvert.SerializeObject(Enlaces); } }

        public static string Url(string proveedor)
        {
            string url;
            return Enlaces.TryGetValue((proveedor ?? string.Empty).Trim(), out url) ? url : string.Empty;
        }

        public static string DatosAcceso(string proveedor, string actual)
        {
            string url = Url(proveedor);
            return string.IsNullOrEmpty(url) ? (actual ?? string.Empty).Trim() : url;
        }
    }
}
