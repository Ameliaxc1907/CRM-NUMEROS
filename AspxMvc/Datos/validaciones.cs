using System;
using System.Linq;

namespace AspxMvc.Datos
{
    public class validaciones
    {
        DB_9AE444_facturacionAvEntities db = new DB_9AE444_facturacionAvEntities();
        public int validaExistenciaIdentificacion(string numId)
        {
            try
            {
                CLIENTES cl = new CLIENTES();
                cl = db.CLIENTES.Single(a => a.numeroIdentificacion == numId && a.estado == "A");
                return cl.codCliente;

            }
            catch (Exception)
            {
                return 0;
            }
        }

        public int validaExistenciCedula(string numId)
        {
            return validaExistenciaIdentificacion(numId);
        }

        public int validaExistenciaRuc(string numId)
        {
            return validaExistenciaIdentificacion(numId);
        }

    }
}
