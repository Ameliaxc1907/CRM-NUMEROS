using System;
using System.IO;
using System.Web;
using System.Web.Script.Serialization;
using System.Web.SessionState;
using AspxMvc.Clases;

namespace AspxMvc.GestionTributaria
{
    public sealed class CotizadorManejoContablePdf : IHttpHandler, IReadOnlySessionState
    {
        public bool IsReusable => false;

        public void ProcessRequest(HttpContext context)
        {
            if (context == null) return;

            if (context.Session == null || context.Session["userName"] == null || context.Session["userId"] == null || context.Session["tipouser"] == null)
            {
                ResponderError(context, 401, "Sesión expirada. Vuelva a iniciar sesión.");
                return;
            }

            int tipoUsuario = Convert.ToInt32(context.Session["tipouser"]);
            var permisos = CotizadorManejoContableService.ObtenerPermisos(tipoUsuario);
            if (!permisos.PuedeConsultar && !permisos.PuedeCrear)
            {
                ResponderError(context, 403, "Sin permisos para descargar cotizaciones.");
                return;
            }

            try
            {
                var servicio = new CotizadorManejoContableService();
                string logoPath = context.Server.MapPath("~/imagenes/numeros-logo.png");
                CotizacionMcSolicitudDto sol;
                CotizacionMcResultadoDto res;
                string numero;
                DateTime fechaEmision;

                if (string.Equals(context.Request.HttpMethod, "GET", StringComparison.OrdinalIgnoreCase))
                {
                    int sec = 0;
                    int.TryParse(context.Request.QueryString["cotizacionServicioSec"], out sec);
                    int idMc = 0;
                    int.TryParse(context.Request.QueryString["idMc"], out idMc);
                    if (sec == 0 && idMc > 0) sec = -idMc;
                    string numQuery = (context.Request.QueryString["numCotizacion"] ?? string.Empty).Trim();

                    var detalle = servicio.ObtenerDetalleGuardadoPorRepositorio(sec, numQuery, tipoUsuario);
                    if (detalle == null || detalle.Solicitud == null || detalle.Resultado == null)
                    {
                        ResponderError(context, 404, "No se encontró la cotización de Manejo Contable solicitada.");
                        return;
                    }

                    sol = detalle.Solicitud;
                    res = detalle.Resultado;
                    numero = string.IsNullOrWhiteSpace(detalle.NumCotizacion) ? "BORRADOR" : detalle.NumCotizacion.Trim();
                    fechaEmision = detalle.FechaRegistro;
                }
                else
                {
                    string body = string.Empty;
                    using (var reader = new StreamReader(context.Request.InputStream))
                        body = reader.ReadToEnd();

                    var serializer = new JavaScriptSerializer { MaxJsonLength = int.MaxValue };
                    var req = string.IsNullOrWhiteSpace(body) ? null : serializer.Deserialize<PdfRequest>(body);
                    if (req == null || req.solicitud == null)
                    {
                        ResponderError(context, 400, "No se recibieron los datos de la cotización.");
                        return;
                    }

                    sol = req.solicitud;
                    if (string.IsNullOrWhiteSpace(sol.NombreCliente))
                    {
                        ResponderError(context, 400, "Debe seleccionar o ingresar un cliente antes de generar el PDF.");
                        return;
                    }

                    res = servicio.Calcular(sol, tipoUsuario);
                    numero = string.IsNullOrWhiteSpace(req.numeroCotizacion) ? "BORRADOR" : req.numeroCotizacion.Trim();
                    fechaEmision = DateTime.Now;
                }

                byte[] pdfBytes = CotizadorManejoContablePdfService.GenerarPdf(
                    sol, res, numero, fechaEmision, "NÚMEROS", logoPath);

                string nombreArchivo = CotizadorManejoContablePdfService.ConstruirNombreArchivo(sol.NombreCliente, numero);

                context.Response.Clear();
                context.Response.ContentType = "application/pdf";
                context.Response.AddHeader("X-Content-Type-Options", "nosniff");
                context.Response.AddHeader("Cache-Control", "no-store, no-cache, must-revalidate");
                context.Response.AddHeader("Content-Disposition", "attachment; filename=\"" + nombreArchivo + "\"");
                context.Response.BinaryWrite(pdfBytes);
                context.ApplicationInstance.CompleteRequest();
            }
            catch (Exception ex)
            {
                ResponderError(context, 400, ex.Message);
            }
        }

        private static void ResponderError(HttpContext context, int statusCode, string mensaje)
        {
            if (!context.Response.IsClientConnected || context.Response.HeadersWritten) return;
            context.Response.Clear();
            context.Response.StatusCode = statusCode;
            context.Response.ContentType = "text/plain; charset=utf-8";
            context.Response.Write(mensaje ?? "No se pudo generar el PDF.");
            context.ApplicationInstance.CompleteRequest();
        }

        private sealed class PdfRequest
        {
            public CotizacionMcSolicitudDto solicitud { get; set; }
            public string numeroCotizacion { get; set; }
        }
    }
}
