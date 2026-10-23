using System;
using System.Web;
using System.Web.SessionState;

namespace AspxMvc.GestionTributaria
{
    public sealed class LiquidacionDocumento : IHttpHandler, IReadOnlySessionState
    {
        public bool IsReusable { get { return false; } }
        public void ProcessRequest(HttpContext context)
        {
            int usuario, documento, liquidacion;
            if (context.Session == null || context.Session["userName"] == null
                || !int.TryParse(Convert.ToString(context.Session["userId"]), out usuario) || usuario <= 0)
            { context.Response.StatusCode=401; return; }
            if (!int.TryParse(context.Request.QueryString["documento"], out documento) || documento <= 0
                || !int.TryParse(context.Request.QueryString["liquidacion"], out liquidacion) || liquidacion <= 0)
            { context.Response.StatusCode=400; return; }
            try
            {
                var archivo = LiquidacionDocumentoService.ObtenerArchivo(documento, liquidacion, usuario);
                context.Response.ContentType = archivo.EsHoja ? "text/html; charset=utf-8" : "application/pdf";
                context.Response.Cache.SetCacheability(HttpCacheability.NoCache);
                context.Response.Cache.SetNoStore();
                context.Response.AddHeader("X-Content-Type-Options", "nosniff");
                context.Response.AddHeader("Content-Security-Policy", "default-src 'none'; style-src 'unsafe-inline'; base-uri 'none'; frame-ancestors 'self'; form-action 'none'");
                context.Response.AddHeader("Content-Disposition", "inline; filename=Liquidacion-"+liquidacion+"-"+documento+(archivo.EsHoja ? ".html" : ".pdf"));
                context.Response.BinaryWrite(archivo.Contenido);
            }
            catch (InvalidOperationException) { context.Response.StatusCode=403; context.Response.Write("No se puede acceder al respaldo solicitado."); }
            context.ApplicationInstance.CompleteRequest();
        }
    }
}
