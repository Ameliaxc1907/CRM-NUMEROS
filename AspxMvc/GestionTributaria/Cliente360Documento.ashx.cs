using System;
using System.Data;
using System.Data.SqlClient;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Web;
using System.Web.SessionState;
using System.Xml;
using System.Xml.Linq;
using OfficeOpenXml;

namespace AspxMvc.GestionTributaria
{
    public sealed class Cliente360Documento : IHttpHandler, IReadOnlySessionState
    {
        public bool IsReusable { get { return false; } }

        public void ProcessRequest(HttpContext context)
        {
            context.Response.Cache.SetCacheability(HttpCacheability.NoCache);
            context.Response.Cache.SetNoStore();
            context.Response.AddHeader("X-Content-Type-Options", "nosniff");
            context.Response.AddHeader("X-Frame-Options", "SAMEORIGIN");
            context.Response.AddHeader("Content-Security-Policy", "default-src 'none'; style-src 'unsafe-inline'; img-src 'self' data:; frame-ancestors 'self'; base-uri 'none'; form-action 'none'");
            int usuario;
            try { usuario = Cliente360Autorizacion.UsuarioSesion(context.Session); }
            catch (UnauthorizedAccessException) { Error(context, 401, "Inicie sesión para consultar documentos."); return; }
            if (context.Request.HttpMethod != "GET")
            { Error(context, 405, "Solo se permite consultar documentos."); return; }
            try
            {
                string[] enlace = Cliente360DocumentosService.LeerEnlace(context.Request.QueryString["t"], usuario);
                int cliente = int.Parse(enlace[0], CultureInfo.InvariantCulture);
                string origen = enlace[1];
                long id = long.Parse(enlace[2], CultureInfo.InvariantCulture);
                DataRow documento = Cliente360Autorizacion.ObtenerDocumento(context.Session, cliente, origen, id);
                string ruta = Convert.ToString(documento["Ruta"]);
                string nombre = Convert.ToString(documento["Nombre"]);
                if (origen == "CRM" || origen == "SERVICIO_CLIENTE")
                {
                    string[] archivos = ruta.Split(new[] { '|' }, StringSplitOptions.RemoveEmptyEntries);
                    if (string.IsNullOrEmpty(enlace[4]))
                    {
                        var lista = new StringBuilder("<h1>Adjuntos de comunicación</h1><ul>");
                        for (int n = 0; n < archivos.Length; n++)
                        {
                            string url = VirtualPathUtility.ToAbsolute(Cliente360DocumentosService.CrearEnlace(cliente, usuario, origen, id, n.ToString(CultureInfo.InvariantCulture)));
                            lista.Append("<li><a href=\"").Append(HttpUtility.HtmlAttributeEncode(url)).Append("\">")
                                .Append(HttpUtility.HtmlEncode(Path.GetFileName(archivos[n]))).Append("</a></li>");
                        }
                        Html(context, lista.Append("</ul>").ToString());
                        return;
                    }
                    int indice;
                    if (!int.TryParse(enlace[4], out indice) || indice < 0 || indice >= archivos.Length)
                        throw new InvalidOperationException("Adjunto no válido.");
                    ruta = archivos[indice];
                    nombre = Path.GetFileName(ruta);
                }
                if (origen == "ARRASTRE")
                {
                    string carpeta = Cliente360DocumentosService.ResolverRuta(ruta, Cliente360DocumentosService.RaizAplicacion);
                    if (!Directory.Exists(carpeta))
                    {
                        Html(context, "<h1>Entregables del análisis</h1><p>Todavía no se han guardado entregables de esta orden.</p>");
                        return;
                    }
                    if (string.IsNullOrEmpty(enlace[4]))
                    {
                        var lista = new StringBuilder("<h1>Entregables del análisis</h1><p>Venta #" + documento["VentaId"] + ". Archivos conservados en el expediente.</p><ul>");
                        foreach (string archivo in Directory.EnumerateFiles(carpeta).OrderBy(Path.GetFileName))
                        {
                            string baseNombre = Path.GetFileName(archivo);
                            string url = VirtualPathUtility.ToAbsolute(Cliente360DocumentosService.CrearEnlace(cliente, usuario, origen, id, baseNombre));
                            lista.Append("<li><a href=\"").Append(HttpUtility.HtmlAttributeEncode(url)).Append("\">")
                                .Append(HttpUtility.HtmlEncode(baseNombre)).Append("</a></li>");
                        }
                        lista.Append("</ul><p>Si la lista está vacía, todavía no se han guardado entregables de este análisis.</p>");
                        Html(context, lista.ToString());
                        return;
                    }
                    if (enlace[4] != Path.GetFileName(enlace[4]) || enlace[4].IndexOfAny(new[] { '/', '\\', ':' }) >= 0)
                        throw new InvalidOperationException("Archivo de análisis no válido.");
                    ruta += enlace[4];
                    nombre = enlace[4];
                }

                byte[] contenido = null;
                string fisica = null;
                if (origen == "PAQUETE")
                {
                    var archivo = VentaElectronicaDatosService.Documento(Convert.ToInt32(documento["VentaId"]), usuario);
                    if (archivo == null || archivo.Contenido == null) throw new FileNotFoundException();
                    contenido = archivo.Contenido;
                    nombre = string.IsNullOrEmpty(archivo.Nombre) ? "documento.pdf" : archivo.Nombre;
                }
                else if (origen == "COTIZACION_MC")
                {
                    long idMc = Convert.ToInt64(documento["DocumentoId"], CultureInfo.InvariantCulture);
                    var repoMc = new AspxMvc.Clases.CotizadorManejoContableRepository();
                    var detalleMc = repoMc.ObtenerDetallePorServicioSecONumero(-(int)idMc, null);
                    if (detalleMc == null || detalleMc.Solicitud == null || detalleMc.Resultado == null)
                        throw new FileNotFoundException();
                    string logoPath = context.Server.MapPath("~/imagenes/numeros-logo.png");
                    string numero = string.IsNullOrWhiteSpace(detalleMc.NumCotizacion) ? "COTIZACION" : detalleMc.NumCotizacion.Trim();
                    contenido = AspxMvc.Clases.CotizadorManejoContablePdfService.GenerarPdf(
                        detalleMc.Solicitud, detalleMc.Resultado, numero, detalleMc.FechaRegistro, "NÚMEROS", logoPath);
                    nombre = AspxMvc.Clases.CotizadorManejoContablePdfService.ConstruirNombreArchivo(
                        detalleMc.Solicitud.NombreCliente, numero);
                }
                else if (Cliente360CloudStorage.EsReferencia(ruta))
                {
                    if (string.IsNullOrEmpty(nombre)) nombre = Path.GetFileName(ruta.Substring(Cliente360CloudStorage.Prefijo.Length));
                    string extCloud = Path.GetExtension(nombre ?? "").ToLowerInvariant();
                    string dispCloud = context.Request.QueryString["descargar"] == "1" ? "attachment" : "inline";
                    if (dispCloud == "inline" && !new[] { ".pdf", ".png", ".jpg", ".jpeg" }.Contains(extCloud))
                    {
                        Html(context, "<h1>" + HttpUtility.HtmlEncode(nombre) + "</h1><p>Este formato se consulta descargándolo en su aplicación correspondiente.</p>" + EnlaceDescarga(context.Request.RawUrl));
                        return;
                    }
                    Cliente360CloudStorage.TransmitirRespuesta(context, ruta, nombre, dispCloud);
                    return;
                }
                else
                {
                    fisica = Cliente360DocumentosService.ResolverRuta(ruta, Cliente360DocumentosService.RaizAplicacion);
                    if (!File.Exists(fisica)) throw new FileNotFoundException();
                    string hash = Convert.ToString(documento["Hash"]);
                    if (!string.IsNullOrEmpty(hash))
                        using (var sha = SHA256.Create())
                        using (var stream = File.OpenRead(fisica))
                            if (!string.Equals(BitConverter.ToString(sha.ComputeHash(stream)).Replace("-", ""), hash, StringComparison.OrdinalIgnoreCase))
                                throw new InvalidOperationException("El archivo difiere del respaldo registrado. Requiere revisión.");
                    if (string.IsNullOrEmpty(nombre)) nombre = Path.GetFileName(fisica);
                }
                string extension = Path.GetExtension(nombre ?? "").ToLowerInvariant();
                string disposicion = context.Request.QueryString["descargar"] == "1" ? "attachment" : "inline";
                if (disposicion == "inline" && fisica != null && new[] { ".docx", ".xlsx", ".xlsm", ".csv", ".xml", ".txt", ".html" }.Contains(extension))
                {
                    if (new FileInfo(fisica).Length > 30 * 1024 * 1024)
                        throw new InvalidOperationException("Este archivo supera el tamaño permitido para previsualizar.");
                    Html(context, CrearVista(fisica, extension, origen, nombre, context.Request.RawUrl));
                    return;
                }
                string tipo = extension == ".pdf" ? "application/pdf" : extension == ".png" ? "image/png"
                    : extension == ".jpg" || extension == ".jpeg" ? "image/jpeg" : "application/octet-stream";
                if (tipo == "application/octet-stream" && disposicion == "inline")
                {
                    Html(context, "<h1>" + HttpUtility.HtmlEncode(nombre) + "</h1><p>Este formato se consulta con su aplicación correspondiente.</p>" + EnlaceDescarga(context.Request.RawUrl));
                    return;
                }
                context.Response.ContentType = tipo;
                context.Response.AddHeader("Content-Disposition", disposicion + "; filename=\"documento" +
                    (new[] { ".pdf", ".png", ".jpg", ".jpeg" }.Contains(extension) ? extension : ".bin") + "\"; filename*=UTF-8''" + Uri.EscapeDataString(Path.GetFileName(nombre)));
                if (contenido != null) context.Response.BinaryWrite(contenido);
                else context.Response.TransmitFile(fisica);
            }
            catch (FileNotFoundException) { Error(context, 404, "El registro existe, pero su archivo no está disponible en este servidor."); }
            catch (DirectoryNotFoundException) { Error(context, 404, "El archivo no está disponible en este servidor."); }
            catch (UnauthorizedAccessException) { Error(context, 403, Cliente360Autorizacion.Denegado); }
            catch (Cliente360PersistenciaException ex) { Error(context, 503, ex.Message); }
            catch (InvalidOperationException ex) { Error(context, 403, ex.Message); }
            catch (SqlException ex)
            {
                System.Diagnostics.Trace.TraceError("Cliente 360 documentos: error SQL {0}.", ex.Number);
                Error(context, 503, "No se pudo consultar el respaldo documental. Inténtelo nuevamente.");
            }
            catch (Exception ex) when (ex is IOException || ex is XmlException)
            {
                System.Diagnostics.Trace.TraceWarning("Cliente 360 documentos: no se pudo previsualizar ({0}).", ex.GetType().Name);
                Error(context, 400, "No se pudo leer este archivo. Requiere revisión del respaldo.");
            }
            finally { context.ApplicationInstance.CompleteRequest(); }
        }

        private static string CrearVista(string ruta, string extension, string origen, string nombre, string url)
        {
            var html = new StringBuilder("<h1>" + HttpUtility.HtmlEncode(nombre) + "</h1>" + EnlaceDescarga(url));
            if (extension == ".docx" || extension == ".xlsx" || extension == ".xlsm")
            {
                using (var zip = ZipFile.OpenRead(ruta))
                    if (zip.Entries.Sum(e => e.Length) > 100 * 1024 * 1024)
                        throw new InvalidOperationException("El contenido expandido supera el límite de previsualización.");
            }
            if (extension == ".docx")
            {
                using (var zip = ZipFile.OpenRead(ruta))
                {
                    var entry = zip.GetEntry("word/document.xml");
                    if (entry == null) throw new InvalidDataException();
                    using (var stream = entry.Open())
                    using (var reader = XmlReader.Create(stream, new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null, MaxCharactersInDocument = 10000000 }))
                    {
                        XNamespace w = "http://schemas.openxmlformats.org/wordprocessingml/2006/main";
                        foreach (var parrafo in XDocument.Load(reader).Descendants(w + "p").Take(500))
                            html.Append("<p>").Append(HttpUtility.HtmlEncode(string.Concat(parrafo.Descendants(w + "t").Select(t => t.Value)))).Append("</p>");
                    }
                }
                html.Append("<p>Vista de texto: hasta 500 párrafos. Consulte el archivo completo para ver su formato original.</p>");
            }
            else if (extension == ".xlsx" || extension == ".xlsm")
            {
                using (var excel = new ExcelPackage(new FileInfo(ruta)))
                    foreach (var hoja in excel.Workbook.Worksheets.Take(10))
                    {
                        html.Append("<h2>").Append(HttpUtility.HtmlEncode(hoja.Name)).Append("</h2><table>");
                        if (hoja.Dimension != null)
                            for (int fila = 1; fila <= Math.Min(hoja.Dimension.End.Row, 100); fila++)
                            {
                                html.Append("<tr>");
                                for (int col = 1; col <= Math.Min(hoja.Dimension.End.Column, 20); col++)
                                    html.Append("<td>").Append(HttpUtility.HtmlEncode(hoja.Cells[fila, col].Text)).Append("</td>");
                                html.Append("</tr>");
                            }
                        html.Append("</table>");
                    }
                html.Append("<p>Vista de hasta 10 hojas, 100 filas y 20 columnas por hoja. El archivo completo conserva todos los datos.</p>");
            }
            else if (extension == ".html" && origen == "LIQUIDACION")
                html.Append(File.ReadAllText(ruta)); // Hoja generada por el servidor; CSP bloquea scripts y formularios.
            else
            {
                using (var reader = File.OpenText(ruta))
                {
                    var texto = new char[200000];
                    int cantidad = reader.ReadBlock(texto, 0, texto.Length);
                    html.Append("<pre>").Append(HttpUtility.HtmlEncode(new string(texto, 0, cantidad))).Append("</pre>");
                    if (!reader.EndOfStream) html.Append("<p>Vista parcial. Consulte el archivo completo para ver todos los datos.</p>");
                }
            }
            return html.ToString();
        }

        private static string EnlaceDescarga(string url)
        {
            return "<p><a href=\"" + HttpUtility.HtmlAttributeEncode(url + "&descargar=1") + "\">Abrir archivo completo</a></p>";
        }

        private static void Html(HttpContext context, string cuerpo)
        {
            context.Response.AddHeader("Content-Security-Policy", "sandbox allow-downloads");
            context.Response.ContentType = "text/html; charset=utf-8";
            context.Response.Write("<!doctype html><html lang=\"es\"><meta charset=\"utf-8\"><meta name=\"viewport\" content=\"width=device-width\"><title>Documento · Cliente 360</title>" +
                "<style>body{font:14px Segoe UI,Arial;padding:24px;color:#18324b;background:#fff}h1{font-size:20px}table{border-collapse:collapse}td{border:1px solid #dce3eb;padding:6px}pre{white-space:pre-wrap;overflow-wrap:anywhere}a{color:#164fe3}li{margin:12px 0}</style><body>" + cuerpo + "</body></html>");
        }

        private static void Error(HttpContext context, int estado, string mensaje)
        {
            context.Response.StatusCode = estado;
            context.Response.TrySkipIisCustomErrors = true;
            Html(context, "<p>" + HttpUtility.HtmlEncode(mensaje) + "</p>");
        }
    }
}
