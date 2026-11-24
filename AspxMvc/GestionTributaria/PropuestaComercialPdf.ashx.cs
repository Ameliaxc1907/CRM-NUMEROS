using System;
using System.Web;
using System.Web.SessionState;

namespace AspxMvc.GestionTributaria
{
    public class PropuestaComercialPdf : IHttpHandler, IReadOnlySessionState
    {
        public bool IsReusable { get { return false; } }

        public void ProcessRequest(HttpContext context)
        {
            if (context == null) return;
            if (context.Session == null || context.Session["userId"] == null)
            {
                ResponderError(context, 401, "Sesión no válida o expirada.");
                return;
            }

            int usuarioId;
            if (!int.TryParse(Convert.ToString(context.Session["userId"]), out usuarioId) || usuarioId <= 0)
            {
                ResponderError(context, 401, "Usuario no autenticado.");
                return;
            }

            int ventaId;
            if (!int.TryParse(context.Request.QueryString["ventaId"], out ventaId) || ventaId <= 0)
            {
                ResponderError(context, 400, "Parámetro ventaId requerido.");
                return;
            }

            string modo = (context.Request.QueryString["modo"] ?? "preview").Trim().ToLowerInvariant();
            bool descargar = string.Equals(context.Request.QueryString["descargar"], "1", StringComparison.Ordinal);

            try
            {
                byte[] pdfBytes;
                string nombreArchivo;

                if (modo == "almacenada")
                {
                    int atencionId;
                    if (!int.TryParse(context.Request.QueryString["atencionId"], out atencionId) || atencionId <= 0)
                    {
                        var ultima = PropuestaComercialRetencionIvaService.ObtenerUltimaPropuestaAlmacenada(ventaId);
                        if (ultima == null)
                            throw new InvalidOperationException("No existe una propuesta almacenada en Cliente 360 para esta solicitud.");
                        atencionId = ultima.AtencionId;
                    }
                    pdfBytes = PropuestaComercialRetencionIvaService.LeerArchivoAlmacenado(atencionId, ventaId, usuarioId, out nombreArchivo);
                }
                else
                {
                    var preview = PropuestaComercialRetencionIvaService.GenerarVistaPreviaPdf(ventaId, usuarioId);
                    pdfBytes = preview.PdfBytes;
                    nombreArchivo = "VistaPrevia_Propuesta_IVA_S" + preview.Datos.ServicioId + "_Venta_" + ventaId + ".pdf";
                }

                context.Response.Clear();
                context.Response.ContentType = "application/pdf";
                context.Response.AddHeader("X-Content-Type-Options", "nosniff");
                context.Response.AddHeader("Cache-Control", "no-store, no-cache, must-revalidate");
                string disposicion = descargar ? "attachment" : "inline";
                context.Response.AddHeader("Content-Disposition", disposicion + "; filename=\"" + nombreArchivo.Replace("\"", "") + "\"");
                context.Response.BinaryWrite(pdfBytes);
                context.ApplicationInstance.CompleteRequest();
            }
            catch (HttpException)
            {
                if (context.Response.IsClientConnected && !context.Response.HeadersWritten)
                    ResponderError(context, 400, "No se pudo completar el envío del PDF.");
            }
            catch (Exception ex)
            {
                ResponderError(context, 400, ex.Message);
            }
        }

        private static void ResponderError(HttpContext context, int codigo, string mensaje)
        {
            if (context == null || context.Response == null) return;
            if (!context.Response.IsClientConnected || context.Response.HeadersWritten) return;
            try
            {
                context.Response.Clear();
                context.Response.StatusCode = codigo;
                context.Response.ContentType = "text/plain; charset=utf-8";
                context.Response.Write(mensaje ?? "No se pudo procesar la solicitud de propuesta.");
                context.ApplicationInstance.CompleteRequest();
            }
            catch (HttpException)
            {
                // Cliente desconectado o encabezados ya enviados.
            }
        }
    }
}
