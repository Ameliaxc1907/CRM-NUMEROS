using System;
using System.IO;
using System.Web;
using System.Web.Hosting;

public sealed class ElectronicosMarkupRunner : MarshalByRefObject
{
    private sealed class BrowserRequest : SimpleWorkerRequest
    {
        public BrowserRequest(string modo, TextWriter writer) : base("ElectronicosProbe.aspx", "modo=" + modo, writer) { }
        public override string GetKnownRequestHeader(int index)
        {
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
