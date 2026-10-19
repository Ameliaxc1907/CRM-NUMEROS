using System;
using System.IO;
using System.Web;
using System.Web.Hosting;

public sealed class ElectronicosMarkupRunner : MarshalByRefObject
{
    private sealed class BrowserRequest : SimpleWorkerRequest
    {
        private readonly byte[] body;
        public BrowserRequest(string modo, TextWriter writer, byte[] body = null) : base("ElectronicosProbe.aspx", "modo=" + modo, writer) { this.body = body; }
        public override string GetHttpVerbName() { return body == null ? "GET" : "POST"; }
        public override byte[] GetPreloadedEntityBody() { return body; }
        public override bool IsEntireEntityBodyIsPreloaded() { return body != null; }
        public override int GetTotalEntityBodyLength() { return body == null ? 0 : body.Length; }
        public override string GetKnownRequestHeader(int index)
        {
            if (body != null && index == HttpWorkerRequest.HeaderContentType) return "multipart/form-data; boundary=crmPaquetePdfCheck";
            if (body != null && index == HttpWorkerRequest.HeaderContentLength) return body.Length.ToString();
            return index == HttpWorkerRequest.HeaderUserAgent
                ? "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/130.0.0.0 Safari/537.36 Edg/130.0.0.0"
                : base.GetKnownRequestHeader(index);
        }
    }

    public string Render(string modo)
    {
        using (var writer = new StringWriter())
        {
            HttpRuntime.ProcessRequest(new BrowserRequest(modo, writer));
            return writer.ToString();
        }
    }

    public string SubirPdf()
    {
        return SubirArchivo("archivo", "cargarArchivo", "prueba.pdf", "application/pdf", "%PDF-1.4\nPrueba de subida");
    }

    public string SubirArchivo(string control, string boton, string nombre, string contenidoTipo, string contenido)
    {
        string html = Render("paquete");
        var body = new System.Text.StringBuilder();
        foreach (System.Text.RegularExpressions.Match input in System.Text.RegularExpressions.Regex.Matches(html, "<input[^>]*type=\"hidden\"[^>]*>"))
        {
            string name = System.Text.RegularExpressions.Regex.Match(input.Value, "name=\"([^\"]*)\"").Groups[1].Value;
            string value = HttpUtility.HtmlDecode(System.Text.RegularExpressions.Regex.Match(input.Value, "value=\"([^\"]*)\"").Groups[1].Value);
            body.Append("--crmPaquetePdfCheck\r\nContent-Disposition: form-data; name=\"").Append(name).Append("\"\r\n\r\n").Append(value).Append("\r\n");
        }
        string button = System.Text.RegularExpressions.Regex.Match(html, "name=\"([^\"]*"+boton+")\"").Groups[1].Value;
        string file = System.Text.RegularExpressions.Regex.Match(html, "name=\"([^\"]*\\$"+control+")\"").Groups[1].Value;
        body.Append("--crmPaquetePdfCheck\r\nContent-Disposition: form-data; name=\"").Append(button).Append("\"\r\n\r\nSubir PDF\r\n");
        body.Append("--crmPaquetePdfCheck\r\nContent-Disposition: form-data; name=\"").Append(file)
            .Append("\"; filename=\"").Append(nombre).Append("\"\r\nContent-Type: ").Append(contenidoTipo).Append("\r\n\r\n").Append(contenido).Append("\r\n--crmPaquetePdfCheck--\r\n");
        using (var writer = new StringWriter())
        {
            HttpRuntime.ProcessRequest(new BrowserRequest("paquete", writer, System.Text.Encoding.UTF8.GetBytes(body.ToString())));
            return HttpUtility.HtmlDecode(writer.ToString());
        }
    }
}

internal static class ServiciosElectronicosMarkupChecks
{
    private static void Check(bool ok, string nombre)
    {
        if (!ok) throw new Exception("FAIL: " + nombre);
        Console.WriteLine("PASS: " + nombre);
    }

    private static int Main(string[] args)
    {
        try
        {
            var host = (ElectronicosMarkupRunner)ApplicationHost.CreateApplicationHost(typeof(ElectronicosMarkupRunner), "/", args[0]);
            string paquete = host.Render("paquete"), factura = host.Render("facturacion"), consulta = host.Render("consulta");
            if (!paquete.Contains("data-modo="))
                throw new Exception("El sitio de pruebas no renderizó el control: " + System.Text.RegularExpressions.Regex.Replace(paquete, "<[^>]+>", " "));
            Check(paquete.Contains("data-modo=\"paquete\"") && paquete.Contains("paquete-requisitos-grid") && !paquete.Contains("venta-facturas"), "Paquete renderiza sus seis requisitos y excluye por completo las facturas.");
            string oculto = host.Render("oculto");
            Check(!oculto.Contains("type=\"file\"") && oculto.Contains("enctype=\"multipart/form-data\""),
                "El formulario permite subir archivos desde la carga inicial aunque los requisitos estén ocultos y se abran mediante AJAX.");
            string uploaded = host.SubirPdf();
            Check(uploaded.Contains("\"NombrePdf\":\"prueba.pdf\"")
                && System.Text.RegularExpressions.Regex.IsMatch(uploaded, "\"PdfToken\":\"[0-9a-f]{32}\""),
                "Un envío multipart real recibe el PDF y exporta su nombre y referencia para guardarlo con la venta.");
            foreach (string tipo in new[] { "Firma", "Clave" }) {
                string nombre = tipo == "Firma" ? "firma.p12" : "clave.txt";
                string adjunto = host.SubirArchivo("archivo"+tipo, "cargar"+tipo, nombre, "application/octet-stream", "Adjunto de prueba");
                Check(adjunto.Contains("\"Nombre"+tipo+"\":\""+nombre+"\"")
                    && adjunto.Contains("\""+(tipo=="Firma"?"FirmaElectronica":"Clave")+"\":true")
                    && System.Text.RegularExpressions.Regex.IsMatch(adjunto, "\""+tipo+"Token\":\"[0-9a-f]{32}\""),
                    "La carga real de "+tipo+" cumple el requisito con la casilla desmarcada.");
                string invalido = host.SubirArchivo("archivo"+tipo, "cargar"+tipo, "invalido.exe", "application/octet-stream", "Prueba");
                Check(!invalido.Contains("\"Nombre"+tipo+"\":\"invalido.exe\"") && invalido.Contains("Seleccione un archivo"),
                    "La carga de "+tipo+" rechaza extensiones no admitidas.");
            }
            Check(factura.Contains("data-modo=\"facturacion\"") && factura.Contains("venta-facturas") && !factura.Contains("paquete-requisitos-grid"), "Facturación renderiza únicamente su información de facturas.");
            Check(consulta.Contains("paquete-requisitos-grid") && !consulta.Contains("type=\"file\"") && consulta.Contains("readonly=\"readonly\"") && !consulta.Contains("venta-facturas"), "La consulta del paquete conserva su modo al abrir un panel inicialmente oculto.");
            string editable = host.Render("editar");
            Check(editable.Contains("type=\"file\"") && !editable.Contains("readonly=\"readonly\"") && !editable.Contains("disabled=\"disabled\"") && !editable.Contains("venta-facturas"), "Los seis requisitos pueden volver a editarse después de consultar otra orden.");
            Check(paquete.Contains("fe-credentials-dialog") && factura.Contains("fe-credentials-dialog") && consulta.Contains("fe-credentials-dialog"), "Los tres servicios usan el mismo popup de acceso.");
            string history = host.Render("historial"), closedHistory = host.Render("historialCerrado");
            Check(history.Contains("class=\"hc-overlay\"") && !closedHistory.Contains("class=\"hc-overlay\""), "Cerrar el historial conserva su estado cerrado en la siguiente carga del servidor.");
            Check(System.Text.RegularExpressions.Regex.Matches(history, "<button[^>]*data-hc-cerrar").Count == 1,
                "El historial renderiza una única X superior sin botón de servidor.");
            var ajax = System.Text.RegularExpressions.Regex.Match(history, @"PageRequestManager\._initialize\([^\r\n]+?\[(?<paneles>[^\]]*)\],\s*\[(?<botones>[^\]]*)\]");
            Check(ajax.Success && ajax.Groups["paneles"].Value.Contains("upHistorial") && ajax.Groups["botones"].Value.Contains("abrirHistorial"),
                "Abrir el historial usa una actualización AJAX del modal sin recargar el formulario.");
            var uploads = System.Text.RegularExpressions.Regex.Match(paquete, @"PageRequestManager\._initialize\([^\r\n]+?\[[^\]]*\],\s*\[[^\]]*\],\s*\[(?<postbacks>[^\]]*)\]");
            var downloads = System.Text.RegularExpressions.Regex.Match(host.Render("descarga"), @"PageRequestManager\._initialize\([^\r\n]+?\[[^\]]*\],\s*\[[^\]]*\],\s*\[(?<postbacks>[^\]]*)\]");
            Check(uploads.Success && uploads.Groups["postbacks"].Value.Contains("cargarArchivo")
                && uploads.Groups["postbacks"].Value.Contains("cargarFirma") && uploads.Groups["postbacks"].Value.Contains("cargarClave")
                && downloads.Success && downloads.Groups["postbacks"].Value.Contains("descargar"),
                "La subida y descarga del PDF mantienen sus envíos completos dentro del formulario con AJAX.");
            if (args.Length > 1)
            {
                File.WriteAllText(Path.Combine(args[1], "paquete.html"), paquete);
                File.WriteAllText(Path.Combine(args[1], "facturacion.html"), factura);
                File.WriteAllText(Path.Combine(args[1], "consulta.html"), consulta);
            }
            return 0;
        }
        catch (Exception ex) { Console.Error.WriteLine(ex); return 1; }
    }
}
