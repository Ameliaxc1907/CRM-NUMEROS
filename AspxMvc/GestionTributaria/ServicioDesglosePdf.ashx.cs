using System;
using System.Globalization;
using System.Web;
using System.Web.Script.Serialization;
using System.Web.SessionState;

namespace AspxMvc.GestionTributaria
{
    public sealed class ServicioDesglosePdf : IHttpHandler, IReadOnlySessionState
    {
        public bool IsReusable { get { return false; } }

        private sealed class RequestPayload
        {
            public string Accion { get; set; }
            public int IdClienteServicio { get; set; }
            public int IdCliente { get; set; }
            public string ClienteNombre { get; set; }
            public string ClienteIdentificacion { get; set; }
            public int IdServicio { get; set; }
            public string ServicioNombre { get; set; }
            public string LineaServicio { get; set; }
            public string TipoRegistro { get; set; }
            public string NumeroDocumento { get; set; }
            public decimal PrecioPrincipal { get; set; }
            public decimal DescuentoPorcentaje { get; set; }
            public decimal CargoExtra { get; set; }
            public decimal PorcentajeIva { get; set; }
            public decimal RecargoLegalPorcentaje { get; set; }
            public string PayloadDesgloseJson { get; set; }
        }

        public void ProcessRequest(HttpContext context)
        {
            context.Response.Cache.SetCacheability(HttpCacheability.NoCache);
            context.Response.Cache.SetNoStore();

            if (context.Session == null || context.Session["userId"] == null)
            {
                ResponderErrorJson(context, 401, "Sesión expirada. Inicie sesión nuevamente.");
                return;
            }

            int usuarioId = 0;
            int.TryParse(Convert.ToString(context.Session["userId"]), out usuarioId);

            try
            {
                RequestPayload req = LeerPayload(context);
                if (req == null || !ServicioDesgloseService.EsServicioAplicableRapido(req.IdServicio))
                {
                    ResponderErrorJson(context, 400, "El servicio seleccionado no corresponde a un servicio autorizado para desglose.");
                    return;
                }

                ServicioDesgloseCabeceraDto desglose = ServicioDesgloseService.DeserializarYRecalcular(
                    req.PayloadDesgloseJson, req.IdServicio, req.PrecioPrincipal);

                decimal baseSub = desglose.TotalServicio;
                decimal descVal = decimal.Round(baseSub * Math.Max(0m, req.DescuentoPorcentaje) / 100m, 2, MidpointRounding.AwayFromZero);
                decimal baseImponible = Math.Max(0m, baseSub - descVal + Math.Max(0m, req.CargoExtra));
                decimal valorIva = decimal.Round(baseImponible * Math.Max(0m, req.PorcentajeIva) / 100m, 2, MidpointRounding.AwayFromZero);
                decimal totalBase = decimal.Round(baseImponible + valorIva, 2, MidpointRounding.AwayFromZero);
                decimal recargoLegal = req.RecargoLegalPorcentaje > 0m
                    ? decimal.Round(totalBase * req.RecargoLegalPorcentaje / 100m, 2, MidpointRounding.AwayFromZero)
                    : 0m;
                decimal totalFinal = decimal.Round(totalBase + recargoLegal, 2, MidpointRounding.AwayFromZero);

                string accion = (req.Accion ?? "preview").Trim().ToLowerInvariant();
                bool esDocumentoInterno = accion == "guardar360" || accion == "preview_interno" || accion == "descargar_interno";

                byte[] pdfBytes = ServicioDesglosePdfService.GenerarPdf(new ServicioDesgloseDocumentoInput
                {
                    EmpresaEmisora = "NÚMEROS ONE",
                    TipoRegistro = string.IsNullOrWhiteSpace(req.TipoRegistro) ? "COTIZACION" : req.TipoRegistro,
                    NumeroDocumento = req.NumeroDocumento,
                    IdClienteServicio = req.IdClienteServicio,
                    FechaEmision = DateTime.Today,
                    ClienteNombre = req.ClienteNombre,
                    ClienteIdentificacion = req.ClienteIdentificacion,
                    ServicioNombre = req.ServicioNombre,
                    LineaServicio = req.LineaServicio,
                    DescuentoPorcentaje = req.DescuentoPorcentaje,
                    CargoExtra = req.CargoExtra,
                    PorcentajeIva = req.PorcentajeIva,
                    ValorIva = valorIva,
                    RecargoLegal = recargoLegal,
                    TotalFinal = totalFinal,
                    LogoPathFisico = context.Server.MapPath("~/imagenes/numeros-logo.png"),
                    EsDocumentoInterno = esDocumentoInterno,
                    Desglose = desglose
                });

                if (accion == "guardar360")
                {
                    if (req.IdClienteServicio <= 0)
                    {
                        ResponderErrorJson(context, 400, "Primero guarde la cotización o venta para poder almacenarla en Cliente 360.");
                        return;
                    }
                    if (req.IdCliente <= 0)
                    {
                        ResponderErrorJson(context, 400, "Seleccione un cliente válido antes de guardar en Cliente 360.");
                        return;
                    }

                    ServicioDesgloseService.Guardar(req.IdClienteServicio, req.IdServicio, desglose, usuarioId);
                    ServicioDesgloseDocumentoGuardadoDto guardado = ServicioDesgloseService.GuardarDocumentoEnCliente360(
                        req.IdClienteServicio,
                        req.IdCliente,
                        usuarioId,
                        req.TipoRegistro,
                        req.NumeroDocumento,
                        req.ServicioNombre,
                        pdfBytes);

                    context.Response.ContentType = "application/json; charset=utf-8";
                    context.Response.Write(new JavaScriptSerializer().Serialize(new
                    {
                        ok = true,
                        atencionId = guardado.AtencionId,
                        version = guardado.Version,
                        archivoNombre = guardado.ArchivoNombre
                    }));
                    return;
                }

                string disposicion = (accion == "descargar" || accion == "descargar_interno") ? "attachment" : "inline";
                string prefijo = esDocumentoInterno ? "DesgloseInterno_" : "Propuesta_";
                string nombrePdf = string.Format(
                    CultureInfo.InvariantCulture,
                    "{0}{1}.pdf",
                    prefijo,
                    req.IdClienteServicio > 0 ? req.IdClienteServicio.ToString(CultureInfo.InvariantCulture) : "VistaPrevia");

                context.Response.ContentType = "application/pdf";
                context.Response.AddHeader("Content-Disposition", disposicion + "; filename=\"" + nombrePdf + "\"");
                context.Response.BinaryWrite(pdfBytes);
            }
            catch (Exception ex)
            {
                ResponderErrorJson(context, 500, ex.Message);
            }
        }

        private static RequestPayload LeerPayload(HttpContext context)
        {
            if (string.Equals(context.Request.HttpMethod, "GET", StringComparison.OrdinalIgnoreCase))
            {
                int sec;
                int.TryParse(context.Request.QueryString["sec"], out sec);
                if (sec <= 0) return null;
                var cab = ServicioDesgloseService.CargarPorClienteServicio(sec);
                if (cab == null) return null;
                return new RequestPayload
                {
                    Accion = context.Request.QueryString["accion"] ?? "preview",
                    IdClienteServicio = sec,
                    IdServicio = cab.IdServicio,
                    ServicioNombre = cab.NombreServicio,
                    LineaServicio = cab.LineaServicio,
                    PrecioPrincipal = cab.PrecioPrincipal,
                    PayloadDesgloseJson = ServicioDesgloseService.Serializar(cab)
                };
            }

            string jsonBody = context.Request.Form["payload"];
            if (!string.IsNullOrWhiteSpace(jsonBody))
                return new JavaScriptSerializer { MaxJsonLength = 2097152 }.Deserialize<RequestPayload>(jsonBody);

            using (var reader = new System.IO.StreamReader(context.Request.InputStream))
            {
                string raw = reader.ReadToEnd();
                if (string.IsNullOrWhiteSpace(raw)) return null;
                return new JavaScriptSerializer { MaxJsonLength = 2097152 }.Deserialize<RequestPayload>(raw);
            }
        }

        private static void ResponderErrorJson(HttpContext context, int status, string mensaje)
        {
            context.Response.StatusCode = status;
            context.Response.ContentType = "application/json; charset=utf-8";
            context.Response.Write(new JavaScriptSerializer().Serialize(new { ok = false, mensaje = mensaje }));
        }
    }
}
