using System;
using System.Configuration;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Web;
using System.Web.Security;
using System.Web.SessionState;
using AspxMvc.Clases;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace AspxMvc.GestionTributaria
{
    public sealed class EfactEvidenciaDescarga : HttpTaskAsyncHandler, IReadOnlySessionState
    {
        private const string Proposito = "CRM.Efact.Evidencia.v1";
        internal static string CrearToken(int usuarioId, EfactOperacionSolicitud solicitud)
        {
            if (usuarioId <= 0) throw new InvalidOperationException("Se requiere una sesión autorizada.");
            EfactOperacionValidacion.Solicitud(solicitud);
            var datos = new JObject { { "cliente", solicitud.ClienteId }, { "tipo", solicitud.Tipo },
                { "clave", solicitud.ClaveOperacion }, { "request", solicitud.RequestId }, { "ambiente", solicitud.Ambiente },
                { "venta", solicitud.VentaId },
                { "vence", DateTime.UtcNow.AddMinutes(10).Ticks } };
            return HttpServerUtility.UrlTokenEncode(MachineKey.Protect(Encoding.UTF8.GetBytes(datos.ToString(Formatting.None)),
                Proposito, usuarioId.ToString(CultureInfo.InvariantCulture)));
        }

        internal static JObject LeerToken(string token, int usuarioId)
        {
            if (usuarioId <= 0 || string.IsNullOrWhiteSpace(token) || token.Length > 4096)
                throw new InvalidOperationException("Enlace de evidencia inválido.");
            try
            {
                var bytes = HttpServerUtility.UrlTokenDecode(token);
                var claro = bytes == null ? null : MachineKey.Unprotect(bytes, Proposito, usuarioId.ToString(CultureInfo.InvariantCulture));
                var datos = claro == null ? null : JObject.Parse(Encoding.UTF8.GetString(claro));
                if (datos == null || datos["vence"] == null || datos["vence"].Type != JTokenType.Integer
                    || (long)datos["vence"] <= DateTime.UtcNow.Ticks)
                    throw new InvalidOperationException("Enlace de evidencia vencido o inválido.");
                return datos;
            }
            catch { throw new InvalidOperationException("Enlace de evidencia vencido o inválido."); }
        }

        public override async Task ProcessRequestAsync(HttpContext context)
        {
            context.Response.Cache.SetCacheability(HttpCacheability.NoCache); context.Response.Cache.SetNoStore();
            try
            {
                int usuario;
                var transporte = EfactApiFabrica.CrearSoloLecturaLocal(context);
                if (!transporte.PermiteLecturas || !int.TryParse(Convert.ToString(context.Session["userId"]), out usuario))
                { context.Response.StatusCode = 403; return; }
                var token = LeerToken(context.Request.QueryString["t"], usuario);
                int clienteId = (int)token["cliente"];
                int ventaId = (int)token["venta"];
                string ambiente = EfactApiFabrica.LeerConfiguracion("EfactAmbiente") ?? "PRODUCCION";
                if (!string.Equals((string)token["ambiente"], ambiente, StringComparison.Ordinal))
                { context.Response.StatusCode = 403; return; }
                string cadena = ConfigurationManager.ConnectionStrings["DB_9AE444_facturacionAvConnectionString"].ConnectionString;
                string modo = ((string)token["tipo"] ?? "").StartsWith("FIRMA_", StringComparison.Ordinal) ? "FIRMA" : "DOCUMENTOS";
                if (!EfactPermisosConsulta.PuedeConsultar(cadena, usuario, clienteId, ventaId, modo))
                { context.Response.StatusCode = 403; return; }
                var vinculo = new EfactVinculoRepositorio(cadena).Consultar(clienteId, "Efact", ambiente);
                if (vinculo == null || !vinculo.IdUsuario.HasValue || !vinculo.IdVendedor.HasValue
                    || (vinculo.Estado != "REGISTRO_CONFIRMADO" && vinculo.Estado != "USUARIO_EXISTENTE_VERIFICADO"))
                { context.Response.StatusCode = 403; return; }
                var repositorio = new EfactOperacionRepositorio(cadena);
                if (!repositorio.Disponible) { context.Response.StatusCode = 503; return; }
                var operacion = repositorio.ListarPorCliente(clienteId, "Efact", ambiente).SingleOrDefault(o =>
                    o.Solicitud.Tipo == (string)token["tipo"] && o.Solicitud.ClaveOperacion == (string)token["clave"]
                    && o.Solicitud.VentaId == ventaId && o.Solicitud.RequestId == (string)token["request"] && o.Solicitud.IdUsuario == vinculo.IdUsuario.Value);
                if (operacion == null) { context.Response.StatusCode = 404; return; }
                EfactEvidenciaResultado evidencia = null;
                if (operacion.Solicitud.Tipo == "RECARGA_DOCUMENTOS" && operacion.Resultado.PurchaseId != null)
                    evidencia = (await new EfactDocumentosService(transporte).ConsultarRecargaAsync(operacion.Resultado.PurchaseId, vinculo.IdUsuario.Value)).Evidencia;
                else if (operacion.Solicitud.Tipo.StartsWith("FIRMA_", StringComparison.Ordinal) && operacion.Resultado.SolicitudId.HasValue)
                    evidencia = (await new EfactFirmaService(transporte).ConsultarPagoAsync(operacion.Resultado.SolicitudId.Value, vinculo.IdUsuario.Value)).Evidencia;
                if (evidencia == null || !evidencia.Valida) { context.Response.StatusCode = 404; return; }
                context.Response.ContentType = "application/octet-stream";
                context.Response.AddHeader("X-Content-Type-Options", "nosniff");
                context.Response.AddHeader("Content-Security-Policy", "sandbox; default-src 'none'");
                context.Response.AddHeader("Content-Disposition", "attachment; filename=\"efact-evidencia" + evidencia.Extension + "\"");
                context.Response.OutputStream.Write(evidencia.Datos, 0, evidencia.Datos.Length);
            }
            catch { context.Response.StatusCode = 400; }
        }
    }
}
