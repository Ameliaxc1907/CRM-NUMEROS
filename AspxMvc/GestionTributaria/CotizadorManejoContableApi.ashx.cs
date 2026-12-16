using System;
using System.IO;
using System.Web;
using System.Web.Script.Serialization;
using System.Web.SessionState;
using AspxMvc.Clases;

namespace AspxMvc.GestionTributaria
{
    public sealed class CotizadorManejoContableApi : IHttpHandler, IRequiresSessionState
    {
        public bool IsReusable => false;

        public void ProcessRequest(HttpContext context)
        {
            context.Response.ContentType = "application/json; charset=utf-8";
            context.Response.Cache.SetCacheability(HttpCacheability.NoCache);

            var serializer = new JavaScriptSerializer { MaxJsonLength = int.MaxValue };

            try
            {
                if (context.Session == null || context.Session["userName"] == null || context.Session["userId"] == null || context.Session["tipouser"] == null)
                {
                    EscribirJson(context, serializer, 401, new { ok = false, mensaje = "Sesión expirada. Vuelva a iniciar sesión." });
                    return;
                }

                int userId = Convert.ToInt32(context.Session["userId"]);
                int tipoUsuario = Convert.ToInt32(context.Session["tipouser"]);
                string userName = Convert.ToString(context.Session["userName"] ?? context.Session["nombreUsuario"] ?? ("Usuario #" + userId)).Trim();
                string accion = (context.Request.QueryString["accion"] ?? string.Empty).Trim();

                string body = string.Empty;
                if (string.Equals(context.Request.HttpMethod, "POST", StringComparison.OrdinalIgnoreCase))
                {
                    using (var reader = new StreamReader(context.Request.InputStream))
                        body = reader.ReadToEnd();
                }

                var servicio = new CotizadorManejoContableService();
                var permisos = CotizadorManejoContableService.ObtenerPermisos(tipoUsuario);

                switch (accion.ToLowerInvariant())
                {
                    case "buscarclientes":
                        if (!permisos.PuedeConsultar && !permisos.PuedeCrear)
                        {
                            EscribirJson(context, serializer, 403, new { ok = false, mensaje = "Sin permisos para consultar clientes." });
                            return;
                        }
                        string termino = context.Request.QueryString["termino"];
                        if (string.IsNullOrWhiteSpace(termino) && !string.IsNullOrWhiteSpace(body))
                        {
                            var reqBuscar = serializer.Deserialize<BuscarClienteRequest>(body);
                            termino = reqBuscar != null ? reqBuscar.termino : string.Empty;
                        }
                        termino = (termino ?? string.Empty).Trim();
                        if (termino.Length < 3)
                        {
                            EscribirJson(context, serializer, 200, new { ok = true, clientes = new object[0] });
                            return;
                        }
                        var clientes = servicio.BuscarClientes(termino);
                        EscribirJson(context, serializer, 200, new { ok = true, clientes });
                        return;

                    case "calcular":
                        var reqCalc = serializer.Deserialize<SolicitudWrapper>(body);
                        var solCalc = reqCalc != null && reqCalc.solicitud != null ? reqCalc.solicitud : new CotizacionMcSolicitudDto();
                        var resCalc = servicio.Calcular(solCalc, tipoUsuario);
                        EscribirJson(context, serializer, 200, new { ok = true, resultado = FiltrarResultadoPorPermiso(resCalc, permisos) });
                        return;

                    case "guardar":
                        var reqSave = serializer.Deserialize<SolicitudWrapper>(body);
                        var guardado = servicio.Guardar(reqSave != null ? reqSave.solicitud : null, userId, userName, tipoUsuario);
                        EscribirJson(context, serializer, 200, new { ok = true, cotizacion = guardado });
                        return;

                    case "historial":
                        var historial = servicio.ListarHistorial(userId, tipoUsuario);
                        EscribirJson(context, serializer, 200, new { ok = true, historial });
                        return;

                    case "snapshot":
                        var reqSnap = serializer.Deserialize<SnapshotRequest>(body);
                        int idCot = reqSnap != null ? reqSnap.idCotizacion : 0;
                        var snap = servicio.ObtenerSnapshot(idCot, tipoUsuario);
                        if (snap == null)
                        {
                            EscribirJson(context, serializer, 404, new { ok = false, mensaje = "No se encontró la cotización solicitada." });
                            return;
                        }
                        EscribirJson(context, serializer, 200, new
                        {
                            ok = true,
                            solicitud = snap.Item1,
                            resultado = FiltrarResultadoPorPermiso(snap.Item2, permisos)
                        });
                        return;

                    case "actualizarparametro":
                        var reqPar = serializer.Deserialize<ParametroRequest>(body);
                        servicio.ActualizarParametro(reqPar.codigo, reqPar.valor, userId, userName, tipoUsuario);
                        EscribirJson(context, serializer, 200, new { ok = true, parametros = servicio.ObtenerParametros() });
                        return;

                    case "actualizarestandar":
                        var reqEst = serializer.Deserialize<EstandarRequest>(body);
                        servicio.ActualizarTiempoOperacion(reqEst.codigoOperacion, reqEst.tiempoMin, reqEst.aprobado, userId, userName, tipoUsuario);
                        EscribirJson(context, serializer, 200, new { ok = true, operaciones = servicio.ObtenerOperaciones() });
                        return;

                    default:
                        EscribirJson(context, serializer, 400, new { ok = false, mensaje = "Acción no soportada." });
                        return;
                }
            }
            catch (UnauthorizedAccessException ex)
            {
                EscribirJson(context, serializer, 403, new { ok = false, mensaje = ex.Message });
            }
            catch (InvalidOperationException ex)
            {
                EscribirJson(context, serializer, 400, new { ok = false, mensaje = ex.Message });
            }
            catch (Exception ex)
            {
                EscribirJson(context, serializer, 500, new { ok = false, mensaje = "Error interno del servidor: " + ex.Message });
            }
        }

        private static object FiltrarResultadoPorPermiso(CotizacionMcResultadoDto res, PermisosMcDto permisos)
        {
            if (res == null) return null;
            if (permisos.PuedeVerDesgloseInterno)
                return res;

            return new
            {
                res.Modalidad,
                res.TipoEmpresa,
                res.EsAgenteRetencion,
                res.NumeroSucursales,
                res.TotalMinutos,
                res.TotalHoras,
                res.HonorarioMensualSugerido,
                res.TotalServiciosMensuales,
                res.TotalServiciosAnuales,
                res.TotalServiciosPuntuales,
                res.TotalMensualConAdicionales,
                res.DiagnosticoPrecio,
                res.Alertas,
                res.Operaciones,
                Categorias = res.Categorias.ConvertAll(c => new { c.Categoria, c.HorasMensuales, c.PorcentajeTiempo }),
                res.ServiciosAdicionales
            };
        }

        private static void EscribirJson(HttpContext context, JavaScriptSerializer serializer, int statusCode, object data)
        {
            context.Response.StatusCode = statusCode;
            context.Response.TrySkipIisCustomErrors = true;
            context.Response.Write(serializer.Serialize(data));
        }

        private sealed class BuscarClienteRequest { public string termino { get; set; } }
        private sealed class SolicitudWrapper { public CotizacionMcSolicitudDto solicitud { get; set; } }
        private sealed class SnapshotRequest { public int idCotizacion { get; set; } }
        private sealed class ParametroRequest { public string codigo { get; set; } public decimal valor { get; set; } }
        private sealed class EstandarRequest { public string codigoOperacion { get; set; } public decimal? tiempoMin { get; set; } public bool aprobado { get; set; } }
    }
}
