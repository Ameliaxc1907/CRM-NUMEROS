using System;
using System.Data;
using System.Data.SqlClient;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Web;
using System.Web.Security;
using System.Web.SessionState;
using AspxMvc.Clases;

namespace AspxMvc.GestionTributaria
{
    public class LiquidacionClientePdf : IHttpHandler, IReadOnlySessionState
    {
        private const string TokenProposito = "GestionTributaria.LiquidacionClienteDocumento.v1";

        public bool IsReusable { get { return false; } }

        internal static string CrearTokenAcceso(int usuarioId, int tramiteId)
        {
            if (usuarioId <= 0 || tramiteId <= 0) return string.Empty;
            string payload = string.Join("|",
                usuarioId.ToString(CultureInfo.InvariantCulture),
                tramiteId.ToString(CultureInfo.InvariantCulture),
                DateTime.UtcNow.AddHours(4).Ticks.ToString(CultureInfo.InvariantCulture));
            byte[] protegidos = MachineKey.Protect(Encoding.UTF8.GetBytes(payload), TokenProposito);
            return HttpServerUtility.UrlTokenEncode(protegidos);
        }

        internal static string ConstruirUrlDescarga(int tramiteId, int usuarioId, bool descargar = true)
        {
            string tk = CrearTokenAcceso(usuarioId, tramiteId);
            return "~/GestionTributaria/LiquidacionClientePdf.ashx?tramiteId=" + tramiteId
                + (descargar ? "&descargar=1" : string.Empty)
                + (string.IsNullOrEmpty(tk) ? string.Empty : "&tk=" + Uri.EscapeDataString(tk));
        }

        private static bool UsuarioTokenEsActivoAutorizado(int usuarioId)
        {
            if (usuarioId <= 0) return false;
            try
            {
                using (var cn = new SqlConnection(NotasNegociacionesService.CadenaConexion))
                using (var cmd = new SqlCommand(
                    "SELECT COUNT(1) FROM dbo.Usuario WITH (NOLOCK) WHERE usu_secuencial = @u AND usu_estado = 'A' AND tipoUsuario IN (1, 14);", cn))
                {
                    cmd.Parameters.Add("@u", SqlDbType.Int).Value = usuarioId;
                    cn.Open();
                    return Convert.ToInt32(cmd.ExecuteScalar(), CultureInfo.InvariantCulture) == 1;
                }
            }
            catch
            {
                return false;
            }
        }

        internal static bool UsuarioAutorizado(HttpContext context, int tramiteId)
        {
            if (context != null && context.Session != null && context.Session["userName"] != null)
            {
                return AccesoAdministrador.Actual || CobranzaAuthorization.PuedeGestionar(context.Session);
            }

            if (context == null || context.Request == null || tramiteId <= 0) return false;
            string token = (context.Request.QueryString["tk"] ?? string.Empty).Trim();
            if (string.IsNullOrEmpty(token) || token.Length > 4096) return false;

            try
            {
                byte[] bytes = HttpServerUtility.UrlTokenDecode(token);
                byte[] claros = bytes == null ? null : MachineKey.Unprotect(bytes, TokenProposito);
                if (claros == null) return false;

                string[] partes = Encoding.UTF8.GetString(claros).Split('|');
                int tokUsuario, tokTramite;
                long expTicks;
                if (partes.Length != 3
                    || !int.TryParse(partes[0], NumberStyles.Integer, CultureInfo.InvariantCulture, out tokUsuario) || tokUsuario <= 0
                    || !int.TryParse(partes[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out tokTramite) || tokTramite != tramiteId
                    || !long.TryParse(partes[2], NumberStyles.Integer, CultureInfo.InvariantCulture, out expTicks)
                    || expTicks < DateTime.UtcNow.Ticks)
                {
                    return false;
                }

                return UsuarioTokenEsActivoAutorizado(tokUsuario);
            }
            catch (Exception ex) when (ex is FormatException || ex is CryptographicException || ex is ArgumentException)
            {
                return false;
            }
        }

        public void ProcessRequest(HttpContext context)
        {
            if (context == null) return;

            int tramiteId;
            if (!int.TryParse(context.Request.QueryString["tramiteId"], out tramiteId) || tramiteId <= 0)
            {
                ResponderError(context, 400, "Parámetro tramiteId requerido.");
                return;
            }

            if (!UsuarioAutorizado(context, tramiteId))
            {
                ResponderError(context, 401, "Sesión no válida o sin permisos para descargar la liquidación.");
                return;
            }

            bool descargar = string.Equals(context.Request.QueryString["descargar"], "1", StringComparison.Ordinal);

            try
            {
                var doc = LiquidacionClientePdfService.ConstruirDocumentoDesdeTramite(tramiteId);
                byte[] pdfBytes = LiquidacionClientePdfService.GenerarPdf(doc);
                string nombreArchivo = LiquidacionClientePdfService.GenerarNombreArchivoPdf(doc);

                context.Response.Clear();
                context.Response.ContentType = "application/pdf";
                context.Response.AddHeader("X-Content-Type-Options", "nosniff");
                context.Response.AddHeader("Cache-Control", "no-store, no-cache, must-revalidate");
                string disposicion = descargar ? "attachment" : "inline";
                context.Response.AddHeader("Content-Disposition", disposicion + "; filename=\"" + nombreArchivo.Replace("\"", "") + "\"");
                context.Response.BinaryWrite(pdfBytes);
                if (context.ApplicationInstance != null)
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
                context.Response.Write(mensaje ?? "No se pudo generar el PDF de la liquidación.");
                if (context.ApplicationInstance != null)
                    context.ApplicationInstance.CompleteRequest();
            }
            catch (HttpException)
            {
            }
        }
    }
}
