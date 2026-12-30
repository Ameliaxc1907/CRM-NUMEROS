using System;
using System.Collections.Generic;
using System.Configuration;
using System.IO;
using System.Web;
using System.Web.Script.Serialization;
using System.Web.SessionState;

namespace AspxMvc.GestionTributaria
{
    public class ImportComprasXml : IHttpHandler, IRequiresSessionState
    {
        public bool IsReusable => false;

        public void ProcessRequest(HttpContext context)
        {
            context.Response.ContentType = "application/json; charset=utf-8";
            var serializer = new JavaScriptSerializer { MaxJsonLength = 10 * 1024 * 1024 };

            if (context.Session == null || context.Session["userName"] == null)
            {
                context.Response.StatusCode = 401;
                context.Response.Write(serializer.Serialize(new { Exitoso = false, Mensaje = "Sesión no válida o expirada." }));
                return;
            }

            try
            {
                if (!int.TryParse(context.Request.QueryString["idMov"], out int idMov) || idMov <= 0)
                {
                    context.Response.StatusCode = 400;
                    context.Response.Write(serializer.Serialize(new { Exitoso = false, Mensaje = "ID de movimiento inválido." }));
                    return;
                }

                bool confirmar = string.Equals((context.Request.QueryString["action"] ?? "preview").Trim(), "confirm", StringComparison.OrdinalIgnoreCase);
                if (context.Request.Files.Count == 0)
                {
                    context.Response.StatusCode = 400;
                    context.Response.Write(serializer.Serialize(new { Exitoso = false, Mensaje = "No se subió ningún archivo XML o ZIP." }));
                    return;
                }

                var entradas = new List<SriXmlArchivoEntrada>();
                long totalBytes = 0;
                for (int i = 0; i < context.Request.Files.Count; i++)
                {
                    HttpPostedFile f = context.Request.Files[i];
                    if (f == null || f.ContentLength <= 0) continue;
                    totalBytes += f.ContentLength;
                    if (totalBytes > 35L * 1024 * 1024)
                    {
                        context.Response.StatusCode = 400;
                        context.Response.Write(serializer.Serialize(new { Exitoso = false, Mensaje = "El tamaño total excede 35 MB." }));
                        return;
                    }
                    using (var ms = new MemoryStream())
                    {
                        f.InputStream.CopyTo(ms);
                        entradas.Add(new SriXmlArchivoEntrada { NombreArchivo = Path.GetFileName(f.FileName ?? ("doc_" + i)), Contenido = ms.ToArray() });
                    }
                }

                int idServicio = context.Session["idServicio"] != null ? Convert.ToInt32(context.Session["idServicio"]) : 0;
                int idCliente = context.Session["idCliente"] != null ? Convert.ToInt32(context.Session["idCliente"]) : 0;
                int idUser = context.Session["userId"] != null ? Convert.ToInt32(context.Session["userId"]) : 0;
                if (idCliente <= 0)
                {
                    context.Response.StatusCode = 400;
                    context.Response.Write(serializer.Serialize(new { Exitoso = false, Mensaje = "No hay cliente asociado en la sesión." }));
                    return;
                }

                string connStr = ConfigurationManager.ConnectionStrings["DB_9AE444_facturacionAvConnectionString"].ConnectionString;
                var svc = new SriDeclaracionImportService();
                var res = svc.ProcesarComprasXmlZip(entradas, connStr, idMov, idServicio, idCliente, idUser, confirmar);

                context.Response.StatusCode = 200;
                context.Response.Write(serializer.Serialize(res));
            }
            catch (Exception ex)
            {
                context.Response.StatusCode = 500;
                context.Response.Write(serializer.Serialize(new { Exitoso = false, Mensaje = "Error interno: " + ex.Message }));
            }
        }
    }
}
