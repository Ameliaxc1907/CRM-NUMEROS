using System;
using System.Collections.Generic;
using System.Data;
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
            public int Id, ServicioId, ClienteId;
            public string Servicio, Cliente, Periodo;
            public bool Finalizado;
        }

        internal sealed class Archivo
        {
            public string Id { get; set; }
            public string Nombre { get; set; }
            public string Origen { get; set; }
            public string Estado { get; set; }
            public DateTime? FechaUtc { get; set; }
            public long? Tamano { get; set; }
            internal string Ruta;
            internal string Hash;
            public bool Disponible { get { return Estado == "Disponible"; } }
        }

        private static readonly string[] Extensiones = {
            ".pdf", ".xml", ".zip", ".xlsx", ".xls", ".csv", ".txt", ".docx", ".doc", ".jpg", ".jpeg", ".png"
        };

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
                return new Caso { Id = id, ClienteId = cliente.codCliente, ServicioId = servicio.idServicio, Servicio = servicio.descripcion,
                    Cliente = cliente.nombreRazonSocial, Periodo = venta.anio + " " + venta.mes,
                    Finalizado = venta.estadoProceso == 1 };
            }
        }

        private static string Directorio(int id)
        {
            if (id <= 0) throw new ArgumentOutOfRangeException("id");
            return HttpContext.Current.Server.MapPath("~/App_Data/ArchivosServicios/" + id.ToString(CultureInfo.InvariantCulture));
        }

        public static List<Archivo> Listar(int id)
        {
            var caso = ValidarAcceso(id);
            string ruta = Directorio(id);
            var archivos = new List<Archivo>();
            if (Directory.Exists(ruta))
                foreach (var f in new DirectoryInfo(ruta).GetFiles().Where(f => Extensiones.Contains(f.Extension.ToLowerInvariant())))
                    archivos.Add(new Archivo { Id = f.Name, Nombre = NombreDocumento(f.Name), Ruta = f.FullName,
                        Origen = f.Name.StartsWith("Adjunto_", StringComparison.Ordinal) ? "Adjunto externo" : "Generado en el servicio",
                        FechaUtc = f.CreationTimeUtc, Tamano = f.Length, Estado = "Disponible" });
            int usuario = Convert.ToInt32(HttpContext.Current.Session["userId"]);
            var vinculados = Cliente360DocumentosService.ListarParaVenta(caso.ClienteId, usuario, id);
            foreach (DataRow row in vinculados.Rows)
            {
                string origen = Convert.ToString(row["Origen"]);
                string nombre = Convert.ToString(row["Nombre"]);
                string relativa = Convert.ToString(row["Ruta"]);
                if (!string.IsNullOrWhiteSpace(nombre) && string.IsNullOrWhiteSpace(Path.GetExtension(nombre)))
                    nombre += Path.GetExtension(relativa);
                var archivo = new Archivo { Id = "vinculado:" + origen + ":" + Convert.ToString(row["DocumentoId"], CultureInfo.InvariantCulture),
                    Nombre = string.IsNullOrWhiteSpace(nombre) ? Path.GetFileName(relativa) : nombre,
                    Origen = Convert.ToString(row["Tipo"]), Hash = Convert.ToString(row["Hash"]), Estado = "Archivo no encontrado" };
                try
                {
                    archivo.Ruta = Cliente360DocumentosService.ResolverRuta(relativa, Cliente360DocumentosService.RaizAplicacion);
                    var info = new FileInfo(archivo.Ruta);
                    if (info.Exists)
                    {
                        archivo.Estado = "Disponible";
                        archivo.Tamano = info.Length;
                        archivo.FechaUtc = info.CreationTimeUtc;
                    }
                }
                catch (Exception ex) when (ex is InvalidOperationException || ex is ArgumentException || ex is NotSupportedException || ex is PathTooLongException)
                { archivo.Estado = "Referencia sin archivo local permitido"; }
                archivos.Add(archivo);
            }
            return archivos.GroupBy(a => a.Id, StringComparer.Ordinal).Select(g => g.First())
                .OrderByDescending(a => a.FechaUtc).ThenBy(a => a.Nombre).ToList();
        }

        private static string NombreDocumento(string nombre)
        {
            string sinHash = Regex.Replace(Path.GetFileNameWithoutExtension(nombre), @"_[A-F0-9]{64}$", "");
            return sinHash.Replace('_', ' ') + Path.GetExtension(nombre);
        }

        public static string Guardar(int id, string nombre, byte[] contenido)
        {
            ValidarAcceso(id);
            string archivo = GuardarEnDirectorio(Directorio(id), nombre, contenido);
            if (nombre == "Anexo_patrimonial_DIMM.zip" || nombre == "RDEP_DIMM.zip")
                ArchivarXmlDelZip(id, contenido, Path.ChangeExtension(nombre, ".xml"));
            return archivo;
        }

        public static void Adjuntar(int id, string nombre, byte[] contenido)
        {
            ValidarAcceso(id);
            ValidarAdjunto(nombre, contenido);
            GuardarEnDirectorio(Directorio(id), "Adjunto_" + Path.GetFileName(nombre), contenido);
        }

        private static void ValidarAdjunto(string nombre, byte[] contenido)
        {
            if (contenido == null || contenido.Length == 0 || contenido.Length > 8 * 1024 * 1024)
                throw new InvalidOperationException("Seleccione un archivo de hasta 8 MB.");
            string extension = Path.GetExtension(nombre ?? "").ToLowerInvariant();
            if (!Extensiones.Contains(extension)) throw new InvalidOperationException("Formato de adjunto no permitido.");
            if (extension == ".pdf") DevolucionDocumentalService.ValidarArchivo(nombre, contenido);
            else if (extension == ".zip" || extension == ".docx" || extension == ".xlsx")
            {
                try
                {
                    using (var stream = new MemoryStream(contenido))
                    using (var zip = new ZipArchive(stream, ZipArchiveMode.Read))
                    {
                        if (extension == ".docx" && zip.GetEntry("word/document.xml") == null ||
                            extension == ".xlsx" && zip.GetEntry("xl/workbook.xml") == null)
                            throw new InvalidOperationException("El contenido no corresponde al formato del archivo.");
                        if (zip.Entries.Count == 0) throw new InvalidOperationException("El archivo comprimido está vacío.");
                    }
                }
                catch (InvalidDataException) { throw new InvalidOperationException("El archivo comprimido está dañado o su formato no corresponde."); }
            }
            else if (extension == ".png" || extension == ".jpg" || extension == ".jpeg" || extension == ".xls" || extension == ".doc")
            {
                byte[] firma = extension == ".png" ? new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 } :
                    extension == ".jpg" || extension == ".jpeg" ? new byte[] { 255, 216, 255 } :
                    new byte[] { 208, 207, 17, 224, 161, 177, 26, 225 };
                if (!contenido.Take(firma.Length).SequenceEqual(firma))
                    throw new InvalidOperationException("El contenido no corresponde al formato del archivo.");
            }
            else if (extension == ".xml")
            {
                try
                {
                    using (var stream = new MemoryStream(contenido))
                    using (var xml = System.Xml.XmlReader.Create(stream, new System.Xml.XmlReaderSettings {
                        DtdProcessing = System.Xml.DtdProcessing.Prohibit, XmlResolver = null, MaxCharactersInDocument = 8 * 1024 * 1024 }))
                        while (xml.Read()) { }
                }
                catch (System.Xml.XmlException) { throw new InvalidOperationException("El XML está dañado o contiene una estructura no permitida."); }
            }
            else if (contenido.Contains((byte)0)) throw new InvalidOperationException("El archivo de texto contiene datos binarios.");
        }

        private static string GuardarEnDirectorio(string directorio, string nombre, byte[] contenido)
        {
            if (contenido == null || contenido.Length == 0) throw new InvalidOperationException("El archivo está vacío.");
            string extension = Path.GetExtension(nombre).ToLowerInvariant();
            if (!Extensiones.Contains(extension))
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

        public static byte[] Leer(int id, string nombre, out string nombreArchivo)
        {
            var archivo = Listar(id).FirstOrDefault(f => string.Equals(f.Id, nombre, StringComparison.Ordinal));
            if (archivo == null) throw new InvalidOperationException("El archivo no existe en este servicio.");
            if (!archivo.Disponible) throw new InvalidOperationException("El documento está registrado, pero su archivo no está disponible. Adjunte nuevamente el original.");
            nombreArchivo = archivo.Nombre;
            using (var origen = AbrirArchivo(archivo))
            using (var salida = new MemoryStream()) { origen.CopyTo(salida); return salida.ToArray(); }
        }

        public static byte[] CrearZip(int id)
        {
            var archivos = Listar(id);
            return Empaquetar(archivos);
        }

        private static byte[] Empaquetar(List<Archivo> archivos)
        {
            if (archivos.Count == 0) throw new InvalidOperationException("Todavía no hay archivos para descargar.");
            using (var salida = new MemoryStream())
            {
                using (var zip = new ZipArchive(salida, ZipArchiveMode.Create, true))
                {
                    for (int i = 0; i < archivos.Count; i++)
                    {
                        if (!archivos[i].Disponible) continue;
                        string nombre = Regex.Replace(Path.GetFileName(archivos[i].Nombre), "[<>:\"/\\\\|?*\\x00-\\x1F]", "_");
                        using (var origen = AbrirArchivo(archivos[i]))
                        using (var destino = zip.CreateEntry((i + 1).ToString("D4") + "_" + nombre, CompressionLevel.Optimal).Open()) origen.CopyTo(destino);
                    }
                    var faltantes = archivos.Where(a => !a.Disponible).ToList();
                    if (faltantes.Count > 0)
                        using (var aviso = new StreamWriter(zip.CreateEntry("Archivos_no_disponibles.txt").Open(), Encoding.UTF8))
                        {
                            aviso.WriteLine("Referencias registradas cuyo archivo original no está disponible. Deben adjuntarse nuevamente:");
                            foreach (var f in faltantes) aviso.WriteLine(f.Nombre + " | " + f.Origen + " | " + f.Estado);
                        }
                }
                return salida.ToArray();
            }
        }

        private static FileStream AbrirArchivo(Archivo archivo)
        {
            var stream = File.OpenRead(archivo.Ruta);
            try
            {
                if (!string.IsNullOrWhiteSpace(archivo.Hash))
                {
                    using (var sha = SHA256.Create())
                        if (!string.Equals(BitConverter.ToString(sha.ComputeHash(stream)).Replace("-", ""), archivo.Hash, StringComparison.OrdinalIgnoreCase))
                            throw new InvalidOperationException("El archivo no coincide con la integridad registrada: " + archivo.Nombre);
                    stream.Position = 0;
                }
                return stream;
            }
            catch { stream.Dispose(); throw; }
        }

        public static void Generar(int id)
        {
            var caso = ValidarAcceso(id);
            string error;
            if (caso.ServicioId == 52)
            {
                string json = AnexoPatrimonialStore.Cargar(id, out error);
                if (!string.IsNullOrEmpty(error)) throw new InvalidOperationException(error);
                var datos = JToken.Parse(json);
                if (!datos.HasValues) throw new InvalidOperationException("Guarde primero los datos patrimoniales.");
                Informe(caso, "Anexo_patrimonial", datos);
                var estado = AnexoPatrimonialStore.ObtenerEstadoAnalisis(id);
                if (estado.ArchivoGenerado)
                {
                    string nombre; byte[] bytes;
                    if (!AnexoPatrimonialStore.GenerarZipDecPat(id, out nombre, out bytes, out error)) throw new InvalidOperationException(error);
                    GuardarEnDirectorio(Directorio(id), "Anexo_patrimonial_DIMM.zip", bytes);
                    ArchivarXmlDelZip(id, bytes);
                }
            }
            else if (caso.ServicioId == 53)
            {
                RdepCabecera cab; List<RdepRegistro> trabajadores;
                if (!RdepStore.CargarExistente(id, out cab, out trabajadores, out error)) throw new InvalidOperationException(error);
                if (cab == null || trabajadores.Count == 0) throw new InvalidOperationException("Guarde primero los datos del servicio.");
                Informe(caso, "Anexo_RDEP", JToken.FromObject(new { Empleador = cab, Trabajadores = trabajadores }));
                if (RdepStore.ValidarRdep(cab, trabajadores).Count == 0)
                {
                    byte[] bytes = RdepStore.GenerarZipRdep(cab, trabajadores);
                    GuardarEnDirectorio(Directorio(id), "RDEP_DIMM.zip", bytes);
                    ArchivarXmlDelZip(id, bytes, "RDEP_DIMM.xml");
                }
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
                Informe(caso, "Decimo_cuarto", JToken.FromObject(doc.Trabajadores.Where(t => t.Cuarto != null && t.Cuarto.Count > 0)
                    .Select(t => new { doc.Anio, doc.RegionCuarto, t.Nombres, t.Apellidos, t.Identificacion, DecimoCuarto = t.Cuarto })));
                Informe(caso, "Decimo_tercero", JToken.FromObject(doc.Trabajadores.Where(t => t.Tercero != null && t.Tercero.Count > 0)
                    .Select(t => new { doc.Anio, t.Nombres, t.Apellidos, t.Identificacion, DecimoTercero = t.Tercero })));
                Informe(caso, "Decimos_RDEP", JToken.FromObject(doc.Trabajadores.Where(t => t.Rdep != null && t.Rdep.Count > 0)
                    .Select(t => new { doc.Anio, t.Nombres, t.Apellidos, t.Identificacion, RDEP = t.Rdep })));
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
                var venta = NominaStore.ObtenerVenta(id);
                var roles = NominaStore.ObtenerRoles(id);
                var novedades = NominaStore.ObtenerNovedadesVenta(id);
                var lista = NominaStore.ObtenerListaMensual(venta, roles.Count > 0);
                if (roles.Count == 0 && novedades.Count == 0 && lista.Count == 0)
                    throw new InvalidOperationException("Guarde primero los datos de Nómina.");
                if (roles.Count > 0)
                {
                    Informe(caso, "Rol_general", JToken.FromObject(roles));
                    foreach (var rol in roles) Informe(caso, "Rol_individual_" + rol.Identificacion, JToken.FromObject(rol));
                }
                if (novedades.Count > 0) Informe(caso, "Novedades_nomina", JToken.FromObject(novedades));
                if (lista.Count > 0) Informe(caso, "Lista_mensual", JToken.FromObject(lista));
                var anual = NominaStore.ObtenerListaAnual(venta.ClienteId, venta.Anio);
                if (anual.Count > 0) Informe(caso, "Lista_anual_" + venta.Anio, JToken.FromObject(anual));
                var horas = NominaStore.ObtenerHorasIessAnual(venta.ClienteId, venta.Anio).Where(h => h.VentaId == id && h.Mes == venta.Mes).ToList();
                if (horas.Count > 0) Informe(caso, "Valores_a_reportar_IESS", JToken.FromObject(new {
                    Valores = horas, Horas = novedades.Where(n => n.Concepto == "HORA_50" || n.Concepto == "HORA_100") }));
            }
        }

        private static void ArchivarXmlDelZip(int id, byte[] bytes, string nombre = "Anexo_patrimonial_DIMM.xml")
        {
            using (var stream = new MemoryStream(bytes))
            using (var zip = new ZipArchive(stream, ZipArchiveMode.Read))
                foreach (var entry in zip.Entries.Where(e => e.Name.EndsWith(".xml", StringComparison.OrdinalIgnoreCase)))
                    using (var entrada = entry.Open())
                    using (var xml = new MemoryStream())
                    {
                        entrada.CopyTo(xml);
                        GuardarEnDirectorio(Directorio(id), nombre, xml.ToArray());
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
