using AspxMvc.Datos;
using System;
using System.Globalization;
using System.Linq;

namespace AspxMvc.Clases
{
    public class valida
    {
        static string NormalizarNumeroDecimal(string numero)
        {
            if (string.IsNullOrWhiteSpace(numero))
                return "0";

            string limpio = numero.Trim().Replace(" ", "").Replace("\u00A0", "");
            int ultimoPunto = limpio.LastIndexOf('.');
            int ultimaComa = limpio.LastIndexOf(',');

            if (ultimoPunto >= 0 && ultimaComa >= 0)
            {
                if (ultimoPunto > ultimaComa)
                    return limpio.Replace(",", "");

                return limpio.Replace(".", "").Replace(",", ".");
            }

            if (ultimaComa >= 0)
                return limpio.Replace(",", ".");

            return limpio;
        }

        public decimal validaNum(string numero)
        {
            try
            {
                decimal num;
                num = decimal.Parse(NormalizarNumeroDecimal(numero), NumberStyles.Any, CultureInfo.InvariantCulture);
                return num;
            }
            catch (Exception)
            {
                return 0;
            }

        }
        public int validaNumInt(string numero)
        {
            try
            {
                int num;
                num = int.Parse(numero);
                return num;
            }
            catch (Exception)
            {
                return 0;
            }

        }
        public class maxMin
        {
            public int? min;
            public int? max;


        }
        public maxMin caltidadStock(int idProd)
        {
            Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities();
            maxMin m = new maxMin();
            PRODSTOCK p = new PRODSTOCK();

            p = db.PRODSTOCK.Single(a => a.idProd == idProd);
            m.min = p.stockMinimo;
            m.max = p.stockMaximo;
            return m;

        }
    }
}
