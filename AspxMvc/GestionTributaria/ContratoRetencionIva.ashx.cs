using System;
using System.Globalization;
using System.IO;
using System.Web;
using System.Web.SessionState;

namespace AspxMvc.GestionTributaria
{
    public class ContratoRetencionIva : IHttpHandler, IReadOnlySessionState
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

            string formato = (context.Request.QueryString["formato"] ?? "almacenado").Trim().ToLowerInvariant();
            bool descargar = string.Equals(context.Request.QueryString["descargar"], "1", StringComparison.Ordinal);

            try
            {
                byte[] bytes;
                string nombreArchivo;
                string contentType;

                if (formato == "docx")
                {
                    string cond = context.Request.QueryString["cond"];
                    decimal? pctAnt = ParseDecNullable(context.Request.QueryString["pctAnt"]);
                    decimal? descPct = ParseDecNullable(context.Request.QueryString["desc"]);
                    decimal? cargo = ParseDecNullable(context.Request.QueryString["extra"]);
                    decimal? ivaPct = ParseDecNullable(context.Request.QueryString["iva"]);

                    var param = new ContratoParametrosGeneracionInput
                    {
                        CondicionPago = cond,
                        PorcentajeAnticipo = pctAnt,
                        DescuentoPorcentaje = descPct,
                        CargoExtra = cargo,
                        PorcentajeIva = ivaPct
                    };
                    var datos = ContratoServiciosRetencionIvaService.ObtenerDatosContrato(ventaId, usuarioId, param);
                    bytes = ContratoServiciosRetencionIvaService.GenerarDocxDesdePlantilla(datos);
                    nombreArchivo = "Contrato_IVA_Retenciones_Venta_" + ventaId + ".docx";
                    contentType = "application/vnd.openxmlformats-officedocument.wordprocessingml.document";
                    descargar = true;
                }
                else
                {
                    int atencionId;
                    if (!int.TryParse(context.Request.QueryString["atencionId"], out atencionId) || atencionId <= 0)
                    {
                        var ultimo = ContratoServiciosRetencionIvaService.ObtenerUltimoContratoGenerado(ventaId, usuarioId);
                        if (ultimo == null)
                            throw new InvalidOperationException("No existe un contrato generado en Cliente 360 para esta venta.");
                        atencionId = ultimo.AtencionId;
                    }

                    bytes = ContratoServiciosRetencionIvaService.LeerArchivoAlmacenado(
                        atencionId, ventaId, usuarioId,
                        ContratoServiciosRetencionIvaService.TipoAtencionContratoGenerado,
                        out nombreArchivo, out contentType);
                    if (string.IsNullOrWhiteSpace(contentType))
                    {
                        contentType = string.Equals(Path.GetExtension(nombreArchivo), ".pdf", StringComparison.OrdinalIgnoreCase)
                            ? "application/pdf"
                            : "application/vnd.openxmlformats-officedocument.wordprocessingml.document";
                    }
                    if (!string.Equals(contentType, "application/pdf", StringComparison.OrdinalIgnoreCase))
                        descargar = true;
                }

                context.Response.Clear();
                context.Response.ContentType = contentType;
                context.Response.AddHeader("X-Content-Type-Options", "nosniff");
                context.Response.AddHeader("Cache-Control", "no-store, no-cache, must-revalidate");
                string disp = descargar ? "attachment" : "inline";
                context.Response.AddHeader("Content-Disposition", disp + "; filename=\"" + (nombreArchivo ?? "Contrato").Replace("\"", "") + "\"");
                context.Response.BinaryWrite(bytes);
                context.ApplicationInstance.CompleteRequest();
            }
            catch (HttpException)
            {
                if (context.Response.IsClientConnected && !context.Response.HeadersWritten)
                    ResponderError(context, 400, "No se pudo completar la descarga del contrato.");
            }
            catch (Exception ex)
            {
                ResponderError(context, 400, ex.Message);
            }
        }

        private static decimal? ParseDecNullable(string raw)
        {
            if (string.IsNullOrWhiteSpace(raw)) return null;
            decimal v;
            if (decimal.TryParse(raw.Trim().Replace(",", "."), NumberStyles.Number, CultureInfo.InvariantCulture, out v))
                return v;
            return null;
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
                context.Response.Write(mensaje ?? "No se pudo procesar el contrato.");
                context.ApplicationInstance.CompleteRequest();
            }
            catch (HttpException)
            {
            }
        }
    }
}
