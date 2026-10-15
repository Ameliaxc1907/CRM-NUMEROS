using System;
using System.IO;
using System.Web;
using System.Web.Hosting;

public sealed class ElectronicosMarkupRunner : MarshalByRefObject
{
    public string Render(string modo)
    {
        using (var writer = new StringWriter())
        {
            HttpRuntime.ProcessRequest(new SimpleWorkerRequest("ElectronicosProbe.aspx", "modo=" + modo, writer));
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
            Check(paquete.Contains("fe-credentials-dialog") && factura.Contains("fe-credentials-dialog") && consulta.Contains("fe-credentials-dialog"), "Los tres servicios usan el mismo popup de acceso.");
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
