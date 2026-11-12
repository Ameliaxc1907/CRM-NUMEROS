using System;
using System.IO;
using System.Web;
using System.Web.SessionState;

namespace AspxMvc.GestionTributaria
{
    public class AutorizacionNegociacionPdf : IHttpHandler, IRequiresSessionState
    {
        public void ProcessRequest(HttpContext context)
        {
            if (context.Session == null || context.Session["userName"] == null)
            {
                context.Response.StatusCode = 401;
                context.Response.ContentType = "text/plain";
                context.Response.Write("Sesión no iniciada o expirada.");
                return;
            }

            int idCliente;
            int idVenta;
            int.TryParse(context.Request.QueryString["cliente"], out idCliente);
            int.TryParse(context.Request.QueryString["venta"], out idVenta);
            bool esInline = string.Equals(context.Request.QueryString["inline"], "1", StringComparison.OrdinalIgnoreCase);

            try
            {
                byte[] pdfBytes = null;
                string nombreArchivo = null;

                // 1. Revisar si ya está en caché de sesión para este cliente/venta
                string sessionKey = "AutorizacionPdf_" + idCliente + "_" + idVenta;
                string sessionNameKey = "AutorizacionPdfNombre_" + idCliente + "_" + idVenta;

                if (context.Session[sessionKey] is byte[] cachedBytes && context.Session[sessionNameKey] is string cachedName)
                {
                    pdfBytes = cachedBytes;
                    nombreArchivo = cachedName;
                }
                else
                {
                    // 2. Generar a partir de los datos reales del cliente/venta
                    var datos = AutorizacionNegociacionPdfService.ObtenerDatosCliente(idCliente, idVenta);
                    pdfBytes = AutorizacionNegociacionPdfService.GenerarPdf(datos);
                    nombreArchivo = AutorizacionNegociacionPdfService.GenerarNombreArchivo(datos.Ruc ?? datos.Cedula);

                    context.Session[sessionKey] = pdfBytes;
                    context.Session[sessionNameKey] = nombreArchivo;
                }

                context.Response.Clear();
                context.Response.ContentType = "application/pdf";
                string disposition = esInline ? "inline" : "attachment";
                context.Response.AddHeader("Content-Disposition", string.Format("{0}; filename=\"{1}\"", disposition, nombreArchivo));
                context.Response.AddHeader("Content-Length", pdfBytes.Length.ToString());
                context.Response.BinaryWrite(pdfBytes);
                context.ApplicationInstance.CompleteRequest();
            }
            catch (Exception ex)
            {
                context.Response.StatusCode = 400;
                context.Response.ContentType = "text/plain; charset=utf-8";
                context.Response.Write("Error al generar la Autorización de Negociación: " + ex.Message);
            }
        }

        public bool IsReusable
        {
            get { return false; }
        }
    }
}
