using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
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

    private static object Archivo(string nombre, string ruta, string estado = "Disponible", string hash = "")
    {
        Type tipo = servicio.GetNestedType("Archivo", BindingFlags.NonPublic);
        object archivo = Activator.CreateInstance(tipo, true);
        tipo.GetProperty("Nombre").SetValue(archivo, nombre, null);
        tipo.GetProperty("Estado").SetValue(archivo, estado, null);
        tipo.GetProperty("Origen").SetValue(archivo, "Prueba", null);
        tipo.GetField("Ruta", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(archivo, ruta);
        tipo.GetField("Hash", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(archivo, hash);
        return archivo;
    }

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

            Invocar("ValidarAdjunto", "comprobante.pdf", pdf);
            Invocar("ValidarAdjunto", "anexo.xml", Encoding.UTF8.GetBytes("<anexo><valor>1</valor></anexo>"));
            Invocar("ValidarAdjunto", "detalle.csv", Encoding.UTF8.GetBytes("concepto,valor\nprueba,1"));
            Check(true, "Adjuntos PDF, XML y CSV válidos aceptados");
            foreach (var invalido in new[] {
                new { Nombre = "falso.pdf", Bytes = datos },
                new { Nombre = "falso.xlsx", Bytes = datos },
                new { Nombre = "externo.xml", Bytes = Encoding.UTF8.GetBytes("<!DOCTYPE x [<!ENTITY f SYSTEM 'file:///no-leer'>]><x>&f;</x>") },
                new { Nombre = "archivo.aspx", Bytes = datos } })
            {
                try { Invocar("ValidarAdjunto", invalido.Nombre, invalido.Bytes); throw new Exception("Adjunto inválido aceptado: " + invalido.Nombre); }
                catch (InvalidOperationException) { Console.WriteLine("OK: Rechazado adjunto inválido " + invalido.Nombre); }
            }
            var tipoArchivo = servicio.GetNestedType("Archivo", BindingFlags.NonPublic);
            var inventario = (System.Collections.IList)Activator.CreateInstance(typeof(List<>).MakeGenericType(tipoArchivo));
            inventario.Add(Archivo("reporte.pdf", args[1]));
            inventario.Add(Archivo("reporte.pdf", args[1]));
            inventario.Add(Archivo("anexo.xml", Path.Combine(temporal, nombre)));
            inventario.Add(Archivo("comprobante-faltante.pdf", "", "Archivo no encontrado"));
            byte[] paquete = (byte[])Invocar("Empaquetar", inventario);
            using (var stream = new MemoryStream(paquete))
            using (var zip = new ZipArchive(stream, ZipArchiveMode.Read))
            {
                Check(zip.Entries.Count == 4 && zip.Entries.Select(e => e.FullName).Distinct().Count() == 4,
                    "ZIP incluye todos los disponibles, conserva nombres repetidos y agrega aviso de faltantes");
                using (var texto = new StreamReader(zip.GetEntry("Archivos_no_disponibles.txt").Open()))
                    Check(texto.ReadToEnd().Contains("comprobante-faltante.pdf"), "ZIP identifica la referencia cuyo original falta");
                using (var entrada = zip.GetEntry("0003_anexo.xml").Open())
                using (var bytes = new MemoryStream())
                { entrada.CopyTo(bytes); Check(bytes.ToArray().SequenceEqual(datos), "ZIP conserva los bytes originales de adjuntos vinculados"); }
            }
            try { Invocar("AbrirArchivo", Archivo("alterado.pdf", args[1], "Disponible", new string('0', 64))); throw new Exception("Integridad alterada aceptada"); }
            catch (InvalidOperationException) { Console.WriteLine("OK: Se rechaza un documento que no coincide con el hash registrado"); }
            string legible = (string)Invocar("NombreDocumento", nombre);
            Check(!legible.Contains(new string('A', 64)) && legible.EndsWith(".pdf"), "Listado conserva la extensión del documento");

            var cabType = assembly.GetType("AspxMvc.GestionTributaria.RdepCabecera", true);
            var cab = Activator.CreateInstance(cabType);
            cabType.GetProperty("numRuc").SetValue(cab, "1790000000001", null);
            cabType.GetProperty("anio").SetValue(cab, 2026, null);
            var trabajadores = Activator.CreateInstance(typeof(List<>).MakeGenericType(assembly.GetType("AspxMvc.GestionTributaria.RdepRegistro", true)));
            var rdep = assembly.GetType("AspxMvc.GestionTributaria.RdepStore", true);
            var argumentosRdep = new[] { cab, trabajadores };
            byte[] zipRdep = (byte[])rdep.GetMethod("GenerarZipRdep").Invoke(null, argumentosRdep);
            byte[] zipRdep2 = (byte[])rdep.GetMethod("GenerarZipRdep").Invoke(null, argumentosRdep);
            Check(zipRdep.SequenceEqual(zipRdep2), "RDEP no duplica versiones por la hora de descarga");
            using (var stream = new MemoryStream(zipRdep))
            using (var zip = new ZipArchive(stream, ZipArchiveMode.Read))
            using (var xml = new StreamReader(zip.GetEntry("RDEP_1790000000001_2026.xml").Open(), Encoding.UTF8))
                Check(xml.ReadToEnd() == (string)rdep.GetMethod("GenerarXmlRdep").Invoke(null, argumentosRdep),
                    "ZIP de RDEP conserva exactamente el XML del generador original");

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
