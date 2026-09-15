using System;
using System.Collections.Generic;
using System.IO;
using System.Web;
using System.Web.Script.Serialization;

namespace AspxMvc.GestionTributaria
{
    public sealed class WorkerFinalizacion : IHttpHandler
    {
        public bool IsReusable { get { return false; } }

        public void ProcessRequest(HttpContext context)
        {
            context.Response.ContentType = "application/json; charset=utf-8";
            context.Response.Cache.SetCacheability(HttpCacheability.NoCache);
            context.Response.Cache.SetNoStore();
            JavaScriptSerializer json = new JavaScriptSerializer();

            string ruta = context.Server.MapPath("~/App_Data/CrmWorkerFinalizacion.json");
            if (!File.Exists(ruta))
            {
                context.Response.Write(json.Serialize(new { ok = true, id = string.Empty }));
                return;
            }

            try
            {
                string contenido;
                using (FileStream archivo = new FileStream(ruta, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
                using (StreamReader lector = new StreamReader(archivo))
                    contenido = lector.ReadToEnd();

                Dictionary<string, object> datos = json.Deserialize<Dictionary<string, object>>(contenido);
                if (datos == null)
                {
                    context.Response.Write(json.Serialize(new { ok = true, id = string.Empty }));
                    return;
                }

                object id;
                object fechaUtc;
                object mensaje;
                datos.TryGetValue("id", out id);
                datos.TryGetValue("fechaUtc", out fechaUtc);
                datos.TryGetValue("mensaje", out mensaje);

                context.Response.Write(json.Serialize(new
                {
                    ok = true,
                    id = Convert.ToString(id),
                    fechaUtc = Convert.ToString(fechaUtc),
                    mensaje = Convert.ToString(mensaje)
                }));
            }
            catch (IOException)
            {
                context.Response.Write(json.Serialize(new { ok = true, id = string.Empty }));
            }
            catch (InvalidOperationException)
            {
                context.Response.Write(json.Serialize(new { ok = true, id = string.Empty }));
            }
        }
    }
}
