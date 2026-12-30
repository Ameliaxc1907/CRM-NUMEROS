using System.Web;
using System.Web.Script.Serialization;
using System.Web.SessionState;

namespace AspxMvc.GestionTributaria
{
    /// <summary>
    /// Endpoint deshabilitado por corrección de alcance:
    /// Ventas admite exclusivamente PDF (ImportIngresosPdf.ashx).
    /// La importación XML / ZIP corresponde a Compras (ImportComprasXml.ashx).
    /// </summary>
    public class ImportIngresosXml : IHttpHandler, IRequiresSessionState
    {
        public bool IsReusable => false;

        public void ProcessRequest(HttpContext context)
        {
            context.Response.ContentType = "application/json; charset=utf-8";
            context.Response.StatusCode = 410;
            var serializer = new JavaScriptSerializer();
            context.Response.Write(serializer.Serialize(new
            {
                Exitoso = false,
                Mensaje = "La importación XML/ZIP no está habilitada en Información de ventas. Utilice Importar PDF en Ventas, o Importar XML / ZIP en Información de compras."
            }));
        }
    }
}
