<%@ WebHandler Language="C#" Class="AspxMvc.GestionTributaria.BuscarReferidos" %>
using System;
using System.Collections.Generic;
using System.Data;
using System.Web;
using System.Web.Script.Serialization;
using System.Web.SessionState;
using AspxMvc.Clases;

namespace AspxMvc.GestionTributaria
{
    public class BuscarReferidos : IHttpHandler, IReadOnlySessionState
    {
        public void ProcessRequest(HttpContext context)
        {
            context.Response.ContentType = "application/json; charset=utf-8";
            context.Response.Cache.SetCacheability(HttpCacheability.NoCache);
            var ser = new JavaScriptSerializer();

            int userId = 0;
            if (context.Session == null || !int.TryParse(Convert.ToString(context.Session["userId"] ?? "0"), out userId) || userId <= 0)
            {
                context.Response.StatusCode = 401;
                context.Response.Write(ser.Serialize(new { ok = false, mensaje = "Sesión expirada." }));
                return;
            }

            string accion = (context.Request["accion"] ?? string.Empty).Trim().ToLowerInvariant();
            if (accion == "crearexterno")
            {
                if (!string.Equals(context.Request.HttpMethod, "POST", StringComparison.OrdinalIgnoreCase))
                {
                    context.Response.StatusCode = 405;
                    context.Response.Write(ser.Serialize(new { ok = false, mensaje = "Método no permitido." }));
                    return;
                }
                int extId;
                string nombreFinal, msg;
                bool ok = ReferidosRelacionesService.CrearReferidoExterno(
                    context.Request.Form["nombre"],
                    context.Request.Form["identificacion"],
                    context.Request.Form["telefono"],
                    context.Request.Form["correo"],
                    context.Request.Form["observacion"],
                    userId,
                    out extId,
                    out nombreFinal,
                    out msg);

                context.Response.Write(ser.Serialize(new
                {
                    ok = ok,
                    id = extId,
                    tipo = "EXTERNO",
                    tipoLabel = "Persona externa",
                    nombre = nombreFinal,
                    identificacion = (context.Request.Form["identificacion"] ?? string.Empty).Trim(),
                    mensaje = msg
                }));
                return;
            }

            string q = (context.Request["q"] ?? string.Empty).Trim();
            int excluir = 0;
            int.TryParse(context.Request["excluir"], out excluir);

            var items = new List<object>();
            var dt = ReferidosRelacionesService.BuscarCandidatosReferente(q, excluir, 20);
            foreach (DataRow r in dt.Rows)
            {
                items.Add(new
                {
                    tipo = Convert.ToString(r["Tipo"]),
                    tipoLabel = Convert.ToString(r["TipoLabel"]),
                    id = Convert.ToInt32(r["Id"]),
                    nombre = Convert.ToString(r["Nombre"]).Trim(),
                    identificacion = Convert.ToString(r["Identificacion"]).Trim()
                });
            }

            context.Response.Write(ser.Serialize(items));
        }

        public bool IsReusable { get { return false; } }
    }
}
