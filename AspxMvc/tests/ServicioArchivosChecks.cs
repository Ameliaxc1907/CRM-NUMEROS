using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using System.Web;
using Newtonsoft.Json.Linq;

// Ejecutar contra bin/AspxMvc.dll; no conecta ni modifica la base de datos.
internal static class ServicioArchivosChecks
{
    private static Type servicio;
    private static object Invocar(string metodo, params object[] args)
    {
        try { return servicio.GetMethod(metodo, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static).Invoke(null, args); }
        catch (TargetInvocationException ex) { System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(ex.InnerException).Throw(); throw; }
    }
    private static void Check(bool condicion, string mensaje)
    { if (!condicion) throw new Exception(mensaje); Console.WriteLine("OK: " + mensaje); }

    public static int Main(string[] args)
    {
        string bin = Path.GetDirectoryName(Path.GetFullPath(args[0]));
        AppDomain.CurrentDomain.AssemblyResolve += (s, e) => {
            string ruta = Path.Combine(bin, new AssemblyName(e.Name).Name + ".dll");
            return File.Exists(ruta) ? Assembly.LoadFrom(ruta) : null;
        };
        return Ejecutar(args);
    }

    private static int Ejecutar(string[] args)
    {
        string temporal = Path.Combine(Path.GetDirectoryName(Path.GetFullPath(args[1])), "servicio-archivos-check-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(temporal);
        try
        {
            var assembly = Assembly.LoadFrom(Path.GetFullPath(args[0]));
            servicio = assembly.GetType("AspxMvc.GestionTributaria.ServicioArchivos", true);
            byte[] datos = Encoding.UTF8.GetBytes("contenido uno");
            string nombre = (string)Invocar("GuardarEnDirectorio", temporal, "../../rol (individual).pdf", datos);
            Check(Path.GetDirectoryName(Path.Combine(temporal, nombre)) == temporal, "El nombre queda dentro del directorio del servicio");
            string repetido = (string)Invocar("GuardarEnDirectorio", temporal, "../../rol (individual).pdf", datos);
            Check(nombre == repetido && Directory.GetFiles(temporal).Length == 1, "Contenido idéntico no duplica archivos");
            Invocar("GuardarEnDirectorio", temporal, "../../rol (individual).pdf", Encoding.UTF8.GetBytes("contenido dos"));
            Check(Directory.GetFiles(temporal).Length == 2 && File.ReadAllBytes(Path.Combine(temporal, nombre)).SequenceEqual(datos), "Una nueva versión conserva la anterior intacta");
            Parallel.For(0, 12, i => Invocar("GuardarEnDirectorio", temporal, "concurrente.pdf", datos));
            Check(Directory.GetFiles(temporal, "concurrente*.pdf").Length == 1 && Directory.GetFiles(temporal, "*.tmp").Length == 0,
                "Publicación simultánea conserva una copia completa y elimina temporales");
            try { Invocar("GuardarEnDirectorio", temporal, "archivo.aspx", datos); throw new Exception("Se aceptó ASPX"); }
            catch (InvalidOperationException) { Console.WriteLine("OK: Formatos ejecutables rechazados"); }
            try { Invocar("GuardarEnDirectorio", temporal, "vacio.pdf", new byte[0]); throw new Exception("Se aceptó vacío"); }
            catch (InvalidOperationException) { Console.WriteLine("OK: Archivos vacíos rechazados"); }

            var lineas = new List<string>();
            Invocar("Describir", JObject.Parse("{\"Nombre\":\"Muñoz (prueba)\",\"ClaveIessComplemento\":\"secreto1\",\"Trabajadores\":[{\"Password\":\"secreto2\",\"Liquido\":123.45}]}"), lineas);
            Check(!string.Join(" ", lineas).Contains("secreto") && lineas.Any(l => l.Contains("123.45")), "PDF excluye credenciales anidadas y conserva importes");
            for (int i = 0; i < 110; i++) lineas.Add("Registro de prueba " + i);
            byte[] pdf = (byte[])assembly.GetType("AspxMvc.GestionTributaria.ServicioPdfTexto", true).GetMethod("Crear").Invoke(null, new object[] { lineas });
            string textoPdf = Encoding.GetEncoding(1252).GetString(pdf);
            Check(textoPdf.StartsWith("%PDF-1.4") && textoPdf.Contains("/Count 3") && textoPdf.Contains("Muñoz \\(prueba\\)"), "PDF multipágina con acentos y caracteres escapados");
            File.WriteAllBytes(args[1], pdf);

            HttpContext.Current = new HttpContext(new HttpRequest("", "http://localhost/", ""), new HttpResponse(new StringWriter()));
            foreach (string metodo in new[] { "ValidarAcceso", "Listar" })
            {
                try { Invocar(metodo, 123); throw new Exception("Acceso sin sesión permitido"); }
                catch (InvalidOperationException) { Console.WriteLine("OK: " + metodo + " rechaza usuarios sin sesión antes de leer archivos"); }
            }
            Console.WriteLine("Todas las comprobaciones pasaron.");
            return 0;
        }
        catch (Exception ex) { Console.Error.WriteLine(ex); return 1; }
        finally { Directory.Delete(temporal, true); }
    }
}
