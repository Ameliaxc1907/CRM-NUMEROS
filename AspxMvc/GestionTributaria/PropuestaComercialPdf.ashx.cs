using System;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Web;
using System.Web.Security;
using System.Web.SessionState;

namespace AspxMvc.GestionTributaria
{
    public class PropuestaComercialPdf : IHttpHandler, IReadOnlySessionState
    {
        private const string TokenProposito = "GestionTributaria.VentaDocumento.v1";

        public bool IsReusable { get { return false; } }

        internal static string CrearTokenAcceso(int usuarioId, int ventaId, int atencionId)
        {
            if (usuarioId <= 0 || ventaId <= 0) return string.Empty;
            string payload = string.Join("|",
                usuarioId.ToString(CultureInfo.InvariantCulture),
                ventaId.ToString(CultureInfo.InvariantCulture),
                Math.Max(0, atencionId).ToString(CultureInfo.InvariantCulture),
                DateTime.UtcNow.AddHours(4).Ticks.ToString(CultureInfo.InvariantCulture));
            byte[] protegidos = MachineKey.Protect(Encoding.UTF8.GetBytes(payload), TokenProposito);
            return HttpServerUtility.UrlTokenEncode(protegidos);
        }

        internal static string ConstruirUrlAlmacenada(int ventaId, int atencionId, int usuarioId, bool descargar = false)
        {
            string tk = CrearTokenAcceso(usuarioId, ventaId, atencionId);
            return "~/GestionTributaria/PropuestaComercialPdf.ashx?modo=almacenada&ventaId=" + ventaId
                + "&atencionId=" + atencionId
                + (descargar ? "&descargar=1" : string.Empty)
                + (string.IsNullOrEmpty(tk) ? string.Empty : "&tk=" + Uri.EscapeDataString(tk));
        }

        internal static int ResolverUsuarioAutorizado(HttpContext context, int ventaId, int atencionId)
        {
            if (context != null && context.Session != null)
            {
                int sesionUsuarioId;
                if (int.TryParse(Convert.ToString(context.Session["userId"]), out sesionUsuarioId) && sesionUsuarioId > 0)
                    return sesionUsuarioId;
            }

            if (context == null || context.Request == null || ventaId <= 0)
                return 0;

            string token = (context.Request.QueryString["tk"] ?? string.Empty).Trim();
            if (string.IsNullOrEmpty(token) || token.Length > 4096)
                return 0;

            try
            {
                byte[] bytes = HttpServerUtility.UrlTokenDecode(token);
                byte[] claros = bytes == null ? null : MachineKey.Unprotect(bytes, TokenProposito);
                if (claros == null) return 0;

                string[] partes = Encoding.UTF8.GetString(claros).Split('|');
                int tokUsuario, tokVenta, tokAtencion;
                long expTicks;
                if (partes.Length != 4
                    || !int.TryParse(partes[0], NumberStyles.Integer, CultureInfo.InvariantCulture, out tokUsuario) || tokUsuario <= 0
                    || !int.TryParse(partes[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out tokVenta) || tokVenta != ventaId
                    || !int.TryParse(partes[2], NumberStyles.Integer, CultureInfo.InvariantCulture, out tokAtencion)
                    || !long.TryParse(partes[3], NumberStyles.Integer, CultureInfo.InvariantCulture, out expTicks)
                    || expTicks < DateTime.UtcNow.Ticks)
                {
                    return 0;
                }

                if (tokAtencion > 0 && atencionId > 0 && tokAtencion != atencionId)
                    return 0;

                return tokUsuario;
            }
            catch (Exception ex) when (ex is FormatException || ex is CryptographicException || ex is ArgumentException)
            {
                return 0;
            }
        }

        public void ProcessRequest(HttpContext context)
        {
            if (context == null) return;

            int ventaId;
            if (!int.TryParse(context.Request.QueryString["ventaId"], out ventaId) || ventaId <= 0)
            {
                ResponderError(context, 400, "Parámetro ventaId requerido.");
                return;
            }

            int atencionIdQuery;
            int.TryParse(context.Request.QueryString["atencionId"], out atencionIdQuery);

            int usuarioId = ResolverUsuarioAutorizado(context, ventaId, atencionIdQuery);
            if (usuarioId <= 0)
            {
                ResponderError(context, 401, "Sesión no válida o expirada.");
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
                    int atencionId = atencionIdQuery;
                    if (atencionId <= 0)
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
