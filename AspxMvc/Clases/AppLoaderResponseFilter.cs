using System;
using System.IO;
using System.Text;
using System.Web;
using System.Web.Mvc;
using System.Web.UI;

namespace AspxMvc.Clases
{
    public sealed class AppLoaderResponseFilter : Stream
    {
        private const string AssetVersion = "20260518a";
        private readonly Stream responseStream;
        private readonly MemoryStream buffer;
        private readonly string applicationPath;
        private bool closed;
        private bool? passthrough;

        private AppLoaderResponseFilter(Stream responseStream, string applicationPath)
        {
            this.responseStream = responseStream;
            this.applicationPath = string.IsNullOrEmpty(applicationPath) || applicationPath == "/" ? string.Empty : applicationPath.TrimEnd('/');
            buffer = new MemoryStream();
        }

        public static void Attach(HttpContext context)
        {
            if (context == null || context.Response.Filter is AppLoaderResponseFilter)
            {
                return;
            }

            var handler = context.CurrentHandler;
            if (!(handler is Page) && !(handler is MvcHandler))
            {
                return;
            }

            var page = handler as Page;
            if (page != null)
            {
                var masterPageFile = (page.MasterPageFile ?? string.Empty).Replace('\\', '/');
                if (masterPageFile.EndsWith("/Site.Master", StringComparison.OrdinalIgnoreCase)
                    || masterPageFile.EndsWith("/Site1.Master", StringComparison.OrdinalIgnoreCase)
                    || masterPageFile.EndsWith("/SiteConfiguracion.Master", StringComparison.OrdinalIgnoreCase)
                    || masterPageFile.EndsWith("/Site.Mobile.Master", StringComparison.OrdinalIgnoreCase))
                {
                    return;
                }
            }

            if (handler is MvcHandler)
            {
                return;
            }

            context.Response.Filter = new AppLoaderResponseFilter(context.Response.Filter, context.Request.ApplicationPath);
        }

        public override bool CanRead
        {
            get { return false; }
        }

        public override bool CanSeek
        {
            get { return false; }
        }

        public override bool CanWrite
        {
            get { return true; }
        }

        public override long Length
        {
            get { throw new NotSupportedException(); }
        }

        public override long Position
        {
            get { throw new NotSupportedException(); }
            set { throw new NotSupportedException(); }
        }

        public override void Flush()
        {
            // Respuestas no HTML (descargas): reenviar de inmediato; HTML se sigue reteniendo hasta Close().
            if (passthrough == true)
            {
                responseStream.Flush();
            }
        }

        public override int Read(byte[] buffer, int offset, int count)
        {
            throw new NotSupportedException();
        }

        public override long Seek(long offset, SeekOrigin origin)
        {
            throw new NotSupportedException();
        }

        public override void SetLength(long value)
        {
            throw new NotSupportedException();
        }

        public override void Write(byte[] buffer, int offset, int count)
        {
            // La primera escritura ocurre con el Content-Type ya definido: si no es HTML
            // (p. ej. DOCX/XLSX/ZIP de descarga) no se retiene; si se reteniera, Flush()+SuppressContent
            // dejaba el cuerpo en el buffer y el navegador recibia 0 bytes.
            if (!passthrough.HasValue)
            {
                passthrough = !ShouldInject(HttpContext.Current);
            }

            if (passthrough.Value)
            {
                responseStream.Write(buffer, offset, count);
                return;
            }

            this.buffer.Write(buffer, offset, count);
        }

        public override void Close()
        {
            if (!closed)
            {
                closed = true;
                try
                {
                    WriteBufferedResponse();
                }
                finally
                {
                    buffer.Dispose();
                }
            }

            responseStream.Close();
            base.Close();
        }

        private void WriteBufferedResponse()
        {
            var bytes = buffer.GetBuffer();
            var length = checked((int)buffer.Length);
            var context = HttpContext.Current;

            if (!ShouldInject(context))
            {
                responseStream.Write(bytes, 0, length);
                responseStream.Flush();
                return;
            }

            var encoding = context.Response.ContentEncoding ?? Encoding.UTF8;
            var html = encoding.GetString(bytes, 0, length);
            var injectedHtml = InjectAssets(html);
            var injectedBytes = encoding.GetBytes(injectedHtml);

            responseStream.Write(injectedBytes, 0, injectedBytes.Length);
            responseStream.Flush();
        }

        private static bool ShouldInject(HttpContext context)
        {
            if (context == null || context.Response == null)
            {
                return false;
            }

            if (!string.IsNullOrWhiteSpace(context.Request.QueryString["auditExport"]))
            {
                return false;
            }

            var contentType = context.Response.ContentType;
            return !string.IsNullOrEmpty(contentType)
                && contentType.StartsWith("text/html", StringComparison.OrdinalIgnoreCase);
        }

        private string InjectAssets(string html)
        {
            if (string.IsNullOrEmpty(html) || IndexOfOrdinalIgnoreCase(html, "app-loader.js") >= 0)
            {
                return html;
            }

            var css = Environment.NewLine
                + "<link href=\"" + AssetUrl("/Content/app-loader.css") + "\" rel=\"stylesheet\" />"
                + Environment.NewLine;
            var script = Environment.NewLine
                + "<script src=\"" + AssetUrl("/Scripts/app-loader.js") + "\"></script>"
                + Environment.NewLine;

            html = InsertBeforeTag(html, "</head>", css);
            html = InsertBeforeTag(html, "</body>", script);

            if (IndexOfOrdinalIgnoreCase(html, "app-loader.js") < 0)
            {
                html = InsertBeforeTag(html, "</form>", script);
            }

            return html;
        }

        private string AssetUrl(string virtualPath)
        {
            return applicationPath + virtualPath + "?v=" + AssetVersion;
        }

        private static string InsertBeforeTag(string html, string tag, string value)
        {
            var index = LastIndexOfOrdinalIgnoreCase(html, tag);
            return index < 0 ? html : html.Insert(index, value);
        }

        private static int IndexOfOrdinalIgnoreCase(string value, string search)
        {
            return value.IndexOf(search, StringComparison.OrdinalIgnoreCase);
        }

        private static int LastIndexOfOrdinalIgnoreCase(string value, string search)
        {
            return value.LastIndexOf(search, StringComparison.OrdinalIgnoreCase);
        }
    }
}
