using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Web;
using Newtonsoft.Json.Linq;

namespace AspxMvc.GestionTributaria
{
    // Archivos privados por venta. No depende de Session para conservar los entregables.
    internal static class ServicioArchivos
    {
        internal sealed class Caso
        {
            public int Id, ServicioId;
            public string Servicio, Cliente, Periodo;
            public bool Finalizado;
        }

        public static bool EsCompatible(int id)
        { return id == 52 || id == 53 || id == 56 || id == 82 || id == 97 || (id >= 85 && id <= 87); }

        public static Caso ValidarAcceso(int id)
        {
            var session = HttpContext.Current.Session;
            int usuario, perfil;
            if (session == null || !int.TryParse(Convert.ToString(session["userId"]), out usuario) || usuario <= 0 ||
                !int.TryParse(Convert.ToString(session["tipouser"]), out perfil))
                throw new InvalidOperationException("Inicie sesión para consultar los archivos.");
            using (var db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                var venta = db.GTCLIENTESSERVICIOS.FirstOrDefault(v => v.sec == id);
                if (venta == null || !EsCompatible(venta.idServicio ?? 0) ||
                    string.Equals((venta.estado ?? "").Trim(), "COTIZACION", StringComparison.OrdinalIgnoreCase) ||
                    string.Equals((venta.estado ?? "").Trim(), "ELIMINADO", StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(venta.estadoEliminado, "SI", StringComparison.OrdinalIgnoreCase))
                    throw new InvalidOperationException("La venta no está disponible para consultar archivos.");
                bool global = perfil == 1 || perfil == 7 || perfil == 13;
                if (!global && !((perfil == 4 || perfil == 10) && venta.asignacionUsuario == usuario))
                    throw new InvalidOperationException("No tiene acceso a los archivos de esta venta.");
                var servicio = db.GTSERVICIOS.First(s => s.idServicio == venta.idServicio);
                var cliente = db.CLIENTES.First(c => c.codCliente == venta.idCliente);
                return new Caso { Id = id, ServicioId = servicio.idServicio, Servicio = servicio.descripcion,
                    Cliente = cliente.nombreRazonSocial, Periodo = venta.anio + " " + venta.mes,
                    Finalizado = venta.estadoProceso == 1 };
            }
        }

        private static string Directorio(int id)
        {
            if (id <= 0) throw new ArgumentOutOfRangeException("id");
            return HttpContext.Current.Server.MapPath("~/App_Data/ArchivosServicios/" + id.ToString(CultureInfo.InvariantCulture));
        }

        public static List<FileInfo> Listar(int id)
        {
            ValidarAcceso(id);
            string ruta = Directorio(id);
            return Directory.Exists(ruta) ? new DirectoryInfo(ruta).GetFiles()
                .Where(f => f.Extension == ".pdf" || f.Extension == ".xml" || f.Extension == ".zip")
                .OrderByDescending(f => f.CreationTimeUtc).ThenBy(f => f.Name).ToList() : new List<FileInfo>();
        }

        public static string Guardar(int id, string nombre, byte[] contenido)
        {
            ValidarAcceso(id);
            return GuardarEnDirectorio(Directorio(id), nombre, contenido);
        }

        private static string GuardarEnDirectorio(string directorio, string nombre, byte[] contenido)
        {
            if (contenido == null || contenido.Length == 0) throw new InvalidOperationException("El archivo está vacío.");
            string extension = Path.GetExtension(nombre).ToLowerInvariant();
            if (extension != ".pdf" && extension != ".xml" && extension != ".zip")
                throw new InvalidOperationException("Formato de archivo no permitido.");
            string prefijo = Regex.Replace(Path.GetFileNameWithoutExtension(nombre), "[^a-zA-Z0-9_-]", "_");
            if (prefijo.Length > 80) prefijo = prefijo.Substring(0, 80);
            string hash;
            using (var sha = SHA256.Create()) hash = BitConverter.ToString(sha.ComputeHash(contenido)).Replace("-", "");
            string archivo = prefijo + "_" + hash + extension;
            Directory.CreateDirectory(directorio);
            string destino = Path.Combine(directorio, archivo);
            if (File.Exists(destino)) return archivo;
            string temporal = Path.Combine(directorio, Guid.NewGuid().ToString("N") + ".tmp");
            // Publicar únicamente archivos completos; Move nunca sobrescribe una versión.
            try
            {
                using (var stream = new FileStream(temporal, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                    stream.Write(contenido, 0, contenido.Length);
                try { File.Move(temporal, destino); }
                catch (IOException) { if (!File.Exists(destino)) throw; }
            }
            finally { if (File.Exists(temporal)) File.Delete(temporal); }
            return archivo;
        }

        public static byte[] Leer(int id, string nombre)
        {
            var archivo = Listar(id).FirstOrDefault(f => string.Equals(f.Name, nombre, StringComparison.Ordinal));
            if (archivo == null) throw new InvalidOperationException("El archivo no existe en este servicio.");
            return File.ReadAllBytes(archivo.FullName);
        }

        public static byte[] CrearZip(int id)
        {
            var archivos = Listar(id);
            if (archivos.Count == 0) throw new InvalidOperationException("Todavía no hay archivos para descargar.");
            using (var salida = new MemoryStream())
            {
                using (var zip = new ZipArchive(salida, ZipArchiveMode.Create, true))
                    foreach (var archivo in archivos)
                        using (var origen = archivo.OpenRead())
                        using (var destino = zip.CreateEntry(archivo.Name, CompressionLevel.Optimal).Open()) origen.CopyTo(destino);
                return salida.ToArray();
            }
        }

        public static void Generar(int id)
        {
            var caso = ValidarAcceso(id);
            string error;
            if (caso.ServicioId == 52)
            {
                string json = AnexoPatrimonialStore.Cargar(id, out error);
                if (!string.IsNullOrEmpty(error)) throw new InvalidOperationException(error);
                Informe(caso, "Anexo_patrimonial", JToken.Parse(json));
                var estado = AnexoPatrimonialStore.ObtenerEstadoAnalisis(id);
                if (estado.ArchivoGenerado)
                {
                    string nombre; byte[] bytes;
                    if (!AnexoPatrimonialStore.GenerarZipDecPat(id, out nombre, out bytes, out error)) throw new InvalidOperationException(error);
                    GuardarEnDirectorio(Directorio(id), "Anexo_patrimonial_DIMM.zip", bytes);
                }
            }
            else if (caso.ServicioId == 53)
            {
                RdepCabecera cab; List<RdepRegistro> trabajadores;
                if (!RdepStore.Cargar(id, out cab, out trabajadores, out error)) throw new InvalidOperationException(error);
                if (cab == null) throw new InvalidOperationException("Guarde primero los datos del servicio.");
                Informe(caso, "Anexo_RDEP", JToken.FromObject(new { Empleador = cab, Trabajadores = trabajadores }));
                if (RdepStore.ValidarRdep(cab, trabajadores).Count == 0)
                    GuardarEnDirectorio(Directorio(id), "RDEP_DIMM.xml", new UTF8Encoding(false).GetBytes(RdepStore.GenerarXmlRdep(cab, trabajadores)));
            }
            else if (caso.ServicioId == 56)
            {
                HerenciaDocumento doc;
                if (!HerenciaStore.Cargar(id, out doc, out error)) throw new InvalidOperationException(error);
                if (doc == null) throw new InvalidOperationException("Guarde primero los datos del servicio.");
                Informe(caso, "Declaracion_herencias", JToken.FromObject(doc));
            }
            else if (caso.ServicioId == 82)
            {
                DecimosDocumento doc;
                if (!LegalizacionDecimosStore.Cargar(id, out doc, out error)) throw new InvalidOperationException(error);
                if (doc == null) throw new InvalidOperationException("Guarde primero los datos del servicio.");
                Informe(caso, "Legalizacion_decimos", JToken.FromObject(doc));
                foreach (var t in doc.Trabajadores)
                    Informe(caso, "Decimos_" + t.Identificacion, JToken.FromObject(new { doc.Anio, doc.RegionCuarto, Trabajador = t }));
            }
            else if (caso.ServicioId == 97)
            {
                var cab = ProyeccionGastosStore.ObtenerCabecera(id);
                var trabajadores = ProyeccionGastosStore.Listar(id);
                if (cab == null || trabajadores.Count == 0) throw new InvalidOperationException("Guarde primero los formularios del servicio.");
                Informe(caso, "Proyeccion_gastos", JToken.FromObject(new { Empleador = cab, Trabajadores = trabajadores }));
                foreach (var t in trabajadores)
                    Informe(caso, "Formulario_" + t.Identificacion, JToken.FromObject(new { Empleador = cab, Trabajador = t }));
            }
            else
            {
                var roles = NominaStore.ObtenerRoles(id);
                if (roles.Count == 0) throw new InvalidOperationException("Calcule y guarde primero la nómina.");
                Informe(caso, "Rol_general", JToken.FromObject(roles));
                foreach (var rol in roles) Informe(caso, "Rol_individual_" + rol.Identificacion, JToken.FromObject(rol));
                Informe(caso, "Novedades_nomina", JToken.FromObject(NominaStore.ObtenerNovedadesVenta(id)));
            }
        }

        private static void Informe(Caso caso, string nombre, JToken datos)
        {
            var lineas = new List<string> { caso.Servicio, "Cliente: " + caso.Cliente,
                "Venta: " + caso.Id + " | Periodo: " + caso.Periodo, nombre.Replace('_', ' '),
                "Reporte de datos guardados en el servicio.", "" };
            Describir(datos, lineas);
            var envueltas = new List<string>();
            foreach (string linea in lineas)
            {
                string texto = Regex.Replace(linea ?? "", @"[\x00-\x1F]", " ");
                while (texto.Length > 90)
                {
                    int corte = texto.LastIndexOf(' ', 90);
                    if (corte < 1) corte = 90;
                    envueltas.Add(texto.Substring(0, corte)); texto = texto.Substring(corte).TrimStart();
                }
                envueltas.Add(texto);
            }
            GuardarEnDirectorio(Directorio(caso.Id), nombre + ".pdf", ServicioPdfTexto.Crear(envueltas));
        }

        private static void Describir(JToken token, List<string> lineas)
        {
            var obj = token as JObject;
            if (obj != null)
            {
                foreach (var p in obj.Properties())
                {
                    // Credenciales nunca forman parte de un entregable.
                    if (Regex.IsMatch(p.Name, "clave|password|contras|token|secreto", RegexOptions.IgnoreCase)) continue;
                    if (p.Value.Type == JTokenType.Null) continue;
                    string etiqueta = Regex.Replace(p.Name, "([a-záéíóúñ])([A-ZÁÉÍÓÚÑ])", "$1 $2");
                    lineas.Add(etiqueta + (p.Value is JValue ? ": " + Convert.ToString(((JValue)p.Value).Value, CultureInfo.InvariantCulture) : ":"));
                    if (!(p.Value is JValue)) Describir(p.Value, lineas);
                }
            }
            else if (token is JArray)
            {
                int i = 0;
                foreach (var item in token) { lineas.Add("Registro " + (++i)); Describir(item, lineas); lineas.Add(""); }
            }
            else if (token is JValue) lineas.Add(Convert.ToString(((JValue)token).Value, CultureInfo.InvariantCulture));
        }
    }
}
