using System;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.Linq;
using System.Threading.Tasks;
using System.Web;
using System.Web.Script.Serialization;
using System.Web.SessionState;

namespace AspxMvc.GestionTributaria
{
    public sealed class RevisionVentasHandler : HttpTaskAsyncHandler, IReadOnlySessionState
    {
        public override async Task ProcessRequestAsync(HttpContext context)
        {
            context.Response.ContentType = "application/json";
            context.Response.Cache.SetCacheability(HttpCacheability.NoCache);
            context.Response.Cache.SetNoStore();
            if (context.Session == null || context.Session["userName"] == null)
            {
                context.Response.StatusCode = 401;
                context.Response.Write("{}");
                return;
            }
            int usuario = Convert.ToInt32(context.Session["userId"]);
            int perfil = Convert.ToInt32(context.Session["tipouser"]);
            var json = new JavaScriptSerializer { MaxJsonLength = int.MaxValue };
            if (context.Request.QueryString["accion"] == "historial")
            {
                int venta;
                if (!int.TryParse(context.Request.QueryString["venta"], out venta) || venta <= 0)
                { context.Response.StatusCode = 400; context.Response.Write("{}"); return; }
                if (!HistorialDevueltasService.PuedeConsultar(usuario, perfil))
                { context.Response.StatusCode = 403; context.Response.Write("{}"); return; }
                int total;
                DataTable datos = HistorialDevueltasService.Consultar(usuario, perfil == 1, "", "", null, null, 0, int.MaxValue, out total, venta);
                var filas = datos.AsEnumerable().Select(f => new {
                    Fecha = Convert.ToDateTime(f["Fecha"]).ToString("dd/MM/yyyy HH:mm:ss"),
                    Venta = Convert.ToString(f["VentaId"]), Proceso = Convert.ToString(f["Proceso"]),
                    Cliente = Convert.ToString(f["Cliente"]), Servicio = Convert.ToString(f["Servicio"]),
                    Movimiento = Convert.ToString(f["Movimiento"]), Desde = Convert.ToString(f["AreaOrigen"]),
                    Hacia = Convert.ToString(f["AreaDestino"]), Autor = Convert.ToString(f["UsuarioNombre"]),
                    Perfil = Convert.ToString(f["PerfilNombre"]), Mensaje = Convert.ToString(f["Motivo"])
                });
                context.Response.Write(json.Serialize(new { Filas = filas, Total = total }));
                return;
            }
            string version = context.Request.QueryString["version"];
            DateTime fin = DateTime.UtcNow.AddSeconds(25);
            AvisoRevision aviso;
            do
            {
                aviso = AvisosRevisionService.Consultar(context);
                if (aviso.Version != version || string.IsNullOrEmpty(version)) break;
                await Task.Delay(1000);
            } while (DateTime.UtcNow < fin && context.Response.IsClientConnected);
            context.Response.Write(json.Serialize(aviso));
        }
    }

    internal sealed class AvisoRevision
    {
        public string Version { get; set; }
        public string Html { get; set; }
        public bool PuedeHistorial { get; set; }
    }

    internal static class AvisosRevisionService
    {
        internal static AvisoRevision Consultar(HttpContext contexto)
        {
            var aviso = new AvisoRevision { Version = "0", Html = "" };
            int usuario = Convert.ToInt32(contexto.Session["userId"]);
            int perfil = Convert.ToInt32(contexto.Session["tipouser"]);
            if (contexto.Items["RevisionPuedeHistorial"] == null)
                contexto.Items["RevisionPuedeHistorial"] = HistorialDevueltasService.PuedeConsultar(usuario, perfil);
            aviso.PuedeHistorial = (bool)contexto.Items["RevisionPuedeHistorial"];
            string modulo = Convert.ToString(contexto.Session["modulo"]).ToUpperInvariant();
            int estado;
            if (modulo.Contains("ANALISIS")) estado = 6;
            else if (modulo.Contains("COMERCIAL")) estado = 7;
            else if (modulo.Contains("EXPERTICIA") || modulo.Contains("SERVICIO")) estado = 3;
            else if (modulo.Contains("COBRANZA")) estado = 11;
            else return aviso;

            var datos = new DataTable();
            using (var conexion = new SqlConnection(ConfigurationManager.ConnectionStrings["DB_9AE444_facturacionAvConnectionString"].ConnectionString))
            {
                conexion.Open();
                bool tieneGestion;
                using (var estructura = new SqlCommand("SELECT CASE WHEN OBJECT_ID('dbo.GTOrdenDevolucionGestion','U') IS NULL THEN 0 ELSE 1 END", conexion))
                    tieneGestion = Convert.ToInt32(estructura.ExecuteScalar()) == 1;
                string etapa = tieneGestion ? ",G.Etapa AS EtapaGestion" : ",CAST(NULL AS varchar(25)) AS EtapaGestion";
                string gestion = tieneGestion ? " LEFT JOIN dbo.GTORDENESDEVOLUCIONES O ON O.VentaId=V.sec LEFT JOIN dbo.GTOrdenDevolucionGestion G ON G.OrdenId=O.Id " : " ";
                using (var comando = new SqlCommand(@"SELECT V.sec,V.estadoProceso,S.descripcion,H.Id,H.Movimiento,H.Motivo,
                    H.AreaDestino,H.Proceso,H.Cliente,H.Fecha,
                    CASE WHEN EXISTS(SELECT 1 FROM GTORDENESDEVOLUCIONES O WHERE O.VentaId=V.sec) THEN 1 ELSE 0 END AS EsOrden" + etapa + @"
                FROM GTCLIENTESSERVICIOS V INNER JOIN GTSERVICIOS S ON S.idServicio=V.idServicio
                " + gestion + @"
                CROSS APPLY (SELECT TOP(1) * FROM VentasDevueltasHistorial WHERE VentaId=V.sec ORDER BY Id DESC) H
                WHERE (V.estadoProceso=@estado OR (@estado=3 AND V.estadoProceso=10) OR (@estado=6 AND V.estadoProceso=2))
                  AND V.estado='PROCESADO' AND ISNULL(V.estadoEliminado,'NO')<>'SI'
                  AND H.Movimiento IN ('DEVOLUCION','RETORNO') AND H.AreaOrigen<>H.AreaDestino
                  AND H.AreaDestino=CASE WHEN @estado=3 THEN N'Servicio al Cliente' WHEN @estado=6 THEN N'Análisis'
                      WHEN @estado=7 THEN N'Comercial' WHEN @estado=11 THEN N'Cobranza' END
                  AND (EXISTS(SELECT 1 FROM GTFLUJOESTADO F WHERE F.idServicioFlujo=V.sec
                      AND ISNULL(F.origen,'FLUJO')='FLUJO' AND F.estado='PENDIENTE' AND ISNULL(F.atendido,0)=0
                      AND (@global=1 OR F.idReceptor=@usuario))
                    OR (@estado=3 AND V.estadoProceso=10 AND H.Movimiento='RETORNO'
                        AND (@global=1 OR V.asignacionUsuario=@usuario
                            OR (ISNULL(V.asignacionUsuario,0)=0 AND @perfil IN (5,8))))) ORDER BY H.Id DESC", conexion))
                {
                    comando.Parameters.AddWithValue("@estado", estado);
                    comando.Parameters.AddWithValue("@usuario", usuario);
                    comando.Parameters.AddWithValue("@global", perfil == 1 || perfil == 7 || perfil == 13);
                    comando.Parameters.AddWithValue("@perfil", perfil);
                    new SqlDataAdapter(comando).Fill(datos);
                }
            }
            if (datos.Rows.Count == 0) return aviso;
            DataRow fila = datos.Rows[0];
            int venta = Convert.ToInt32(fila["sec"]);
            aviso.Version = string.Join(",", datos.AsEnumerable().Select(f => f["Id"] + ":" + f["sec"]));
            string ruta = RutaGestion(estado, Convert.ToInt32(fila["estadoProceso"]), Convert.ToInt32(fila["EsOrden"]) == 1,
                Convert.ToString(fila["EtapaGestion"]), Convert.ToString(fila["descripcion"]), venta);
            string url = HttpUtility.HtmlAttributeEncode(VirtualPathUtility.ToAbsolute(ruta, contexto.Request.ApplicationPath ?? "/"));
            string titulo = "Devuelto a " + Convert.ToString(fila["AreaDestino"]);
            string mensaje = HttpUtility.HtmlEncode(Convert.ToString(fila["Motivo"]));
            string historial = aviso.PuedeHistorial ? "<a href='#' class='crm-history-link' data-crm-historial='" + venta + "'>Historial</a>" : "";
            aviso.Html = "<div class='crm-return-alert' role='alert'><div><strong class='crm-devolucion-destino'>"
                + HttpUtility.HtmlEncode(titulo) + "</strong><span>" + datos.Rows.Count
                + (datos.Rows.Count == 1 ? " gestión requiere atención." : " gestiones requieren atención.") + "</span></div>"
                + "<a class='crm-return-alert__action' href='" + url + "' onclick='return crmTomarCasoDevuelto(this.href);'>Gestionar ahora</a></div>"
                + "<div id='crmReturnModal' class='crm-return-modal-overlay' role='dialog' aria-modal='true' aria-labelledby='crmReturnModalTitle' data-alert-key='"
                + HttpUtility.HtmlAttributeEncode(aviso.Version) + "' style='display:none'>"
                + "<div class='crm-return-modal-card'><div class='crm-return-modal-header'>"
                + "<span class='crm-return-heading-icon' aria-hidden='true'><svg viewBox='0 0 24 24' width='24' height='24' fill='none' stroke='currentColor' stroke-width='2' stroke-linecap='round' stroke-linejoin='round'><path d='M10 3L2 18a2 2 0 0 0 2 3h16a2 2 0 0 0 2-3L14 3a2 2 0 0 0-4 0z'/><path d='M12 9v4m0 4h.01'/></svg></span>"
                + "<div><span class='crm-return-modal-badge'>VENTA DEVUELTA · ATENCIÓN PRIORITARIA</span>"
                + "<h2 id='crmReturnModalTitle' class='crm-devolucion-destino'>" + HttpUtility.HtmlEncode(titulo) + "</h2></div>"
                + "<button type='button' class='crm-return-close' aria-label='Cerrar y recordar luego' onclick='crmCerrarAvisoDevuelto()'>&times;</button></div>"
                + "<div class='crm-return-modal-body'><dl class='crm-return-order-data'><div><dt>Proceso</dt><dd>"
                + HttpUtility.HtmlEncode(Convert.ToString(fila["Proceso"])) + "</dd></div><div><dt>Cliente</dt><dd>"
                + HttpUtility.HtmlEncode(Convert.ToString(fila["Cliente"])) + "</dd></div></dl>"
                + "<h3 class='crm-return-reason-label'>Motivo u observación</h3><p class='crm-return-modal-guidance'>"
                + mensaje + "</p>" + historial + "</div><div class='crm-return-modal-footer'>"
                + "<button type='button' class='crm-return-btn-dismiss' onclick='crmCerrarAvisoDevuelto()'>Recordar luego</button>"
                + "<a class='crm-return-btn-manage' href='"
                + url + "' onclick='return crmTomarCasoDevuelto(this.href);'>Gestionar ahora</a>"
                + "</div></div></div>";
            return aviso;
        }

        internal static string RutaGestion(int estado, int estadoProceso, bool esOrden, string etapa, string servicio, int venta)
        {
            if (esOrden && !string.IsNullOrEmpty(etapa))
            {
                if (estado == 6 && etapa == "EN_ANALISIS")
                    return "~/GestionTributaria/TramitesAnalisis.aspx";
                if (estado == 6 && etapa == "ORDENES_ACEPTADAS")
                    return "~/GestionTributaria/OrdenesDevueltas.aspx?bandeja=ACEPTADAS&area=ANALISIS";
                if ((estado == 3 || estado == 7) && (etapa == "PENDIENTE_ACEPTACION" || etapa == "RECHAZADA" || etapa == "ACEPTADA"))
                    return "~/GestionTributaria/OrdenesDevueltas.aspx?area=" + (estado == 3 ? "SERVICIO_CLIENTE" : "COMERCIAL");
                if (estado == 11 && etapa == "EN_COBRANZA")
                    return "~/GestionTributaria/Cobranza/GestionCartera.aspx";
            }
            if (estado == 3 && estadoProceso == 10)
                return "~/GestionTributaria/" + ((servicio ?? "").IndexOf("FIRMA", StringComparison.OrdinalIgnoreCase) >= 0
                    ? "firmaelectronica.aspx" : "FacturacionElectronica.aspx") + "?devueltos=1";
            if (estado == 6 && esOrden)
                return "~/GestionTributaria/ordenesdevoluciones.aspx?venta=" + venta;
            return "~/GestionTributaria/PrincipalFlujo.aspx?devueltos=1"
                + (estado == 7 ? "&gestiones=COMERCIAL" : estado == 3 ? "&gestiones=SERVICIO_CLIENTE" : estado == 11 ? "&gestiones=COBRANZA" : estado == 6 ? "&gestiones=ANALISIS" : "");
        }
    }
}
