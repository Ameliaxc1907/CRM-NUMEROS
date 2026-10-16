using System.Linq;

namespace AspxMvc.Clases
{

    public class validaAccesos
    {
        Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities();
        public bool acceso(string pagina, int idUsuario)
        {
            if (AccesoAdministrador.EsAdministrador(db, idUsuario))
                return true;
            Datos.PERMISO p = new Datos.PERMISO();
            try
            {
                p = db.PERMISO.Single(a => a.userId == idUsuario);
            }
            catch
            {
                return false;

            }

            switch (pagina)
            {
                case "Factura":
                    if (p.Factura == "S")
                        return true;
                    break;
                case "NotaCredito":
                    if (p.NotaCredito == "S")
                        return true;
                    break;
                case "NotaDebito":
                    if (p.NotaDebito == "S")
                        return true;
                    break;
                case "Retencion":
                    if (p.Retencion == "S")
                        return true;
                    break;
                case "GuiaRemisión":
                    if (p.GuiaRemisión == "S")
                        return true;
                    break;
                case "Emisor":
                    if (p.Emisor == "S")
                        return true;
                    break;
                case "Productos":
                    if (p.Productos == "S")
                        return true;
                    break;
                case "Clientes":
                    if (p.Clientes == "S")
                        return true;
                    break;
                case "usuarios":
                    if (p.usuarios == "S")
                        return true;
                    break;

            }
            return false;
        }
    }
}
