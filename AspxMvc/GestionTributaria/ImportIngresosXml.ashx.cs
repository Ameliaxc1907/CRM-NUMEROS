using System;
using System.Collections.Generic;
using System.Configuration;
using System.IO;
using System.Web;
using System.Web.Script.Serialization;
using System.Web.SessionState;

namespace AspxMvc.GestionTributaria
{
    public class ImportIngresosXml : IHttpHandler, IRequiresSessionState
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
                string idMovStr = context.Request.QueryString["idMov"];
                if (!int.TryParse(idMovStr, out int idMov) || idMov <= 0)
                {
                    context.Response.StatusCode = 400;
                    context.Response.Write(serializer.Serialize(new { Exitoso = false, Mensaje = "ID de movimiento inválido." }));
                    return;
                }

                string action = (context.Request.QueryString["action"] ?? "preview").Trim().ToLowerInvariant();
                bool confirmar = action == "confirm";

                if (context.Request.Files.Count == 0)
                {
                    context.Response.StatusCode = 400;
                    context.Response.Write(serializer.Serialize(new { Exitoso = false, Mensaje = "No se subió ningún archivo." }));
                    return;
                }

                var entradas = new List<SriXmlArchivoEntrada>();
                long totalBytes = 0;
                const long maxTotalRequestBytes = 35L * 1024 * 1024;

                for (int i = 0; i < context.Request.Files.Count; i++)
                {
                    HttpPostedFile file = context.Request.Files[i];
                    if (file == null || file.ContentLength <= 0) continue;

                    totalBytes += file.ContentLength;
                    if (totalBytes > maxTotalRequestBytes)
                    {
                        context.Response.StatusCode = 400;
                        context.Response.Write(serializer.Serialize(new { Exitoso = false, Mensaje = "El tamaño total de los archivos excede el límite permitido (35 MB)." }));
                        return;
                    }

                    using (var ms = new MemoryStream())
                    {
                        file.InputStream.CopyTo(ms);
                        entradas.Add(new SriXmlArchivoEntrada
                        {
                            NombreArchivo = Path.GetFileName(file.FileName ?? ("archivo_" + i)),
                            Contenido = ms.ToArray()
                        });
                    }
                }

                int idServicio = context.Session["idServicio"] != null ? Convert.ToInt32(context.Session["idServicio"]) : 0;
                int idCliente = context.Session["idCliente"] != null ? Convert.ToInt32(context.Session["idCliente"]) : 0;
                int idUser = context.Session["userId"] != null ? Convert.ToInt32(context.Session["userId"]) : 0;

                if (idCliente <= 0)
                {
                    context.Response.StatusCode = 400;
                    context.Response.Write(serializer.Serialize(new { Exitoso = false, Mensaje = "No hay cliente asociado en la sesión actual." }));
                    return;
                }

                string connStr = ConfigurationManager.ConnectionStrings["DB_9AE444_facturacionAvConnectionString"].ConnectionString;

                var service = new SriFacturaXmlImportService();
                var resultado = service.ProcesarLote(entradas, connStr, idMov, idServicio, idCliente, idUser, confirmar);

                context.Response.StatusCode = 200;
                context.Response.Write(serializer.Serialize(resultado));
            }
            catch (Exception ex)
            {
                context.Response.StatusCode = 500;
                context.Response.Write(serializer.Serialize(new { Exitoso = false, Mensaje = "Error interno al procesar los archivos: " + ex.Message }));
            }
        }
    }
}
