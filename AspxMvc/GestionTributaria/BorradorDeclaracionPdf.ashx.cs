using System;
using System.Web;
using System.Web.SessionState;

namespace AspxMvc.GestionTributaria
{
    public sealed class BorradorDeclaracionPdf : IHttpHandler, IReadOnlySessionState
    {
        public bool IsReusable { get { return false; } }

        public void ProcessRequest(HttpContext context)
        {
            var respuesta = context.Response;
            respuesta.Cache.SetNoStore();
            if (context.Session == null || !int.TryParse(Convert.ToString(context.Session["userId"]), out int usuario) || usuario <= 0)
            {
                respuesta.StatusCode = 401;
                return;
            }
            if (!int.TryParse(context.Request.QueryString["venta"], out int venta) || venta <= 0
                || !int.TryParse(context.Request.QueryString["documento"], out int documento) || documento <= 0)
            {
                respuesta.StatusCode = 400;
                return;
            }

            var pdf = BorradoresDeclaracion.Descargar(venta, documento, usuario);
            if (pdf == null)
            {
                respuesta.StatusCode = 404;
                return;
            }
            respuesta.ContentType = "application/pdf";
            respuesta.AddHeader("X-Content-Type-Options", "nosniff");
            respuesta.AddHeader("Content-Disposition", "attachment; filename=Borrador-" + venta + "-" + documento + ".pdf");
            respuesta.BinaryWrite(pdf);
        }
    }
}
