using System;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Web;
using System.Web.Security;
using System.Web.SessionState;

namespace AspxMvc.GestionTributaria
{
    public class LiquidacionIvaPdf : IHttpHandler, IReadOnlySessionState
    {
        private const string TokenProposito = "GestionTributaria.LiquidacionIvaDocumento.v1";

        public bool IsReusable { get { return false; } }

        internal static string CrearTokenAcceso(int usuarioId, int tramiteId, int atencionId)
        {
            if (usuarioId <= 0) return string.Empty;
            string payload = string.Join("|",
                usuarioId.ToString(CultureInfo.InvariantCulture),
                Math.Max(0, tramiteId).ToString(CultureInfo.InvariantCulture),
                Math.Max(0, atencionId).ToString(CultureInfo.InvariantCulture),
                DateTime.UtcNow.AddHours(4).Ticks.ToString(CultureInfo.InvariantCulture));
            byte[] protegidos = MachineKey.Protect(Encoding.UTF8.GetBytes(payload), TokenProposito);
            return HttpServerUtility.UrlTokenEncode(protegidos);
        }

        internal static string ConstruirUrlAlmacenada(int atencionId, int tramiteId, int usuarioId, bool descargar = false)
        {
            string tk = CrearTokenAcceso(usuarioId, tramiteId, atencionId);
            return "~/GestionTributaria/LiquidacionIvaPdf.ashx?modo=almacenada&atencionId=" + atencionId
                + "&tramiteId=" + tramiteId
                + (descargar ? "&descargar=1" : string.Empty)
                + (string.IsNullOrEmpty(tk) ? string.Empty : "&tk=" + Uri.EscapeDataString(tk));
        }

        internal static string ConstruirUrlPreview(int tramiteId, int usuarioId, bool descargar = false)
        {
            string tk = CrearTokenAcceso(usuarioId, tramiteId, 0);
            return "~/GestionTributaria/LiquidacionIvaPdf.ashx?modo=preview&tramiteId=" + tramiteId
                + (descargar ? "&descargar=1" : string.Empty)
                + (string.IsNullOrEmpty(tk) ? string.Empty : "&tk=" + Uri.EscapeDataString(tk));
        }

        private static int ResolverUsuario(HttpContext context, int tramiteId, int atencionId)
        {
            if (context != null && context.Session != null)
            {
                int sesionUsuarioId;
                if (int.TryParse(Convert.ToString(context.Session["userId"]), out sesionUsuarioId) && sesionUsuarioId > 0)
                    return sesionUsuarioId;
            }

            if (context == null || context.Request == null) return 0;
            string token = (context.Request.QueryString["tk"] ?? string.Empty).Trim();
            if (string.IsNullOrEmpty(token) || token.Length > 4096) return 0;

            try
            {
                byte[] bytes = HttpServerUtility.UrlTokenDecode(token);
                byte[] claros = bytes == null ? null : MachineKey.Unprotect(bytes, TokenProposito);
                if (claros == null) return 0;

                string[] partes = Encoding.UTF8.GetString(claros).Split('|');
                int tokUsuario, tokTramite, tokAtencion;
                long expTicks;
                if (partes.Length != 4
                    || !int.TryParse(partes[0], NumberStyles.Integer, CultureInfo.InvariantCulture, out tokUsuario) || tokUsuario <= 0
                    || !int.TryParse(partes[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out tokTramite)
                    || !int.TryParse(partes[2], NumberStyles.Integer, CultureInfo.InvariantCulture, out tokAtencion)
                    || !long.TryParse(partes[3], NumberStyles.Integer, CultureInfo.InvariantCulture, out expTicks)
                    || expTicks < DateTime.UtcNow.Ticks)
                {
                    return 0;
                }

                if (tokTramite > 0 && tramiteId > 0 && tokTramite != tramiteId) return 0;
                if (tokAtencion > 0 && atencionId > 0 && tokAtencion != atencionId) return 0;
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
            int tramiteId, atencionId;
            int.TryParse(context.Request.QueryString["tramiteId"], out tramiteId);
            int.TryParse(context.Request.QueryString["atencionId"], out atencionId);

            int usuarioId = ResolverUsuario(context, tramiteId, atencionId);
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

                if (modo == "almacenada" && atencionId > 0)
                {
                    int clienteId, ventaId;
                    pdfBytes = LiquidacionIvaPdfService.LeerArchivoAlmacenado(atencionId, out nombreArchivo, out clienteId, out ventaId);
                }
                else
                {
                    if (tramiteId <= 0) throw new InvalidOperationException("Parámetro tramiteId requerido.");
                    string motor;
                    var dto = PostLiquidacionIvaService.ConstruirPdfDtoDesdeTramite(tramiteId, usuarioId);
                    pdfBytes = LiquidacionIvaPdfService.GenerarPdfDesdeDto(dto, out motor);
                    nombreArchivo = "Liquidacion_IVA_S" + dto.ServicioId + "_T" + dto.TramiteId + "_v" + dto.VersionNumero + ".pdf";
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
            }
            catch (Exception ex)
            {
                ResponderError(context, 400, ex.Message);
            }
        }

        private static void ResponderError(HttpContext context, int codigo, string mensaje)
        {
            if (context == null || context.Response == null || !context.Response.IsClientConnected || context.Response.HeadersWritten)
                return;
            try
            {
                context.Response.Clear();
                context.Response.StatusCode = codigo;
                context.Response.ContentType = "text/plain; charset=utf-8";
                context.Response.Write(mensaje ?? "No se pudo generar el PDF de liquidación.");
                context.ApplicationInstance.CompleteRequest();
            }
            catch (HttpException)
            {
            }
        }
    }
}
