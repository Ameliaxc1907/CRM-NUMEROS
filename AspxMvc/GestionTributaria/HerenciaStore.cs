using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.Globalization;
using System.Linq;
using System.Web.Script.Serialization;

namespace AspxMvc.GestionTributaria
{
    public sealed class HerenciaDocumento
    {
        public string Modalidad { get; set; } = "HERENCIA";
        public int PasoActual { get; set; } = 1;
        public Dictionary<string, string> Datos { get; set; } = new Dictionary<string, string>();
        public Dictionary<string, List<HerenciaFila>> Tablas { get; set; } = new Dictionary<string, List<HerenciaFila>>();
        public Dictionary<string, decimal> Totales { get; set; } = new Dictionary<string, decimal>();
        public decimal BaseGravada { get; set; }
        public decimal? ImpuestoCalculado { get; set; }
        public decimal? Reduccion { get; set; }
        public decimal? ImpuestoCausado { get; set; }
        public string AvisoCalculo { get; set; }
        public bool DeclaradoSri { get; set; }
        public string FechaSri { get; set; }
        public string ComprobanteSri { get; set; }
    }

    public sealed class HerenciaFila
    {
        public Dictionary<string, string> Campos { get; set; } = new Dictionary<string, string>();
        public decimal ValorTotal { get; set; }
        public decimal Cuota { get; set; } = 100m;
        public decimal Porcion { get; set; }
    }

    public sealed class HerenciaCampo
    {
        public string Nombre { get; set; }
        public string Etiqueta { get; set; }
        public string Tipo { get; set; }
        public string Condicion { get; set; }
        public string[] Opciones { get; set; }
        public bool Multiple { get; set; }
        public HerenciaCampo(string nombre, string etiqueta, string tipo = "text", string condicion = "")
        { Nombre = nombre; Etiqueta = etiqueta; Tipo = tipo; Condicion = condicion; }
    }

    public sealed class HerenciaTabla
    {
        public string Codigo { get; set; }
        public string Titulo { get; set; }
        public string EtiquetaValor { get; set; }
        public HerenciaCampo[] Campos { get; set; }
        public HerenciaTabla(string codigo, string titulo, string valor, params HerenciaCampo[] campos)
        { Codigo = codigo; Titulo = titulo; EtiquetaValor = valor; Campos = campos; }
    }

    public static class HerenciaStore
    {
        // Fuente: INFORMACION PARA DECLARAR HERENCIAS.xlsx, hojas Lista y Tabla.
        public static readonly Dictionary<string, string[]> Catalogos = new Dictionary<string, string[]> {
            { "A", new[] { "Cedula", "Pasaporte", "Identificacion del exterior" } },
            { "B", new[] { "Hijo", "Padre", "Madre", "Cónyuge", "Hermano", "Sobrino", "Otros", "Ninguno" } },
            { "D", new[] { "Cedula", "Pasaporte", "Identificacion del exterior", "RUC" } },
            { "E", new[] { "Soltero", "Casado", "Divorciado", "Viudo", "Unión libre" } },
            { "F", new[] { "Ecuador", "Exterior" } },
            { "G", new[] { "Casa", "Departamento", "Terreno", "Oficina", "Local comercial", "Almacenera o bodega", "Propiedad rural", "Otros" } },
            { "H", new[] { "Vehículo motorizado terrestre", "Naves", "Aeronaves" } },
            { "I", new[] { "Efectivo y equivalentes al efectivo", "Cuenta de ahorros", "Cuenta corriente", "Certificado de depósito a plazo", "Bonos, obligaciones y otros instrumentos de deuda", "Carta de crédito", "Acreencias por obligaciones civiles", "Otros" } },
            { "J", new[] { "Acciones y participaciones", "Derechos en sociedades", "Fondos de inversión", "Fideicomisos", "Otros derechos representativos de capital" } },
            { "K", new[] { "Muebles y enseres", "Obras de arte y joyas", "Maquinaria y equipo", "Activo biológico (incluye semovientes)", "Plusvalía o goodwill, marcas, patentes, otros", "Otros no especificados" } },
            { "L", new[] { "Gastos de última enfermedad", "Gastos funerales", "Derechos de Albacea", "Apertura sucesión", "Publicación de testamento" } },
            { "M", new[] { "Deuda hipotecaria (sin seguro de desgravamen)", "Deuda prendaria", "Letra de cambio", "Pagaré", "Deuda testamentaria", "Impuestos", "Otros" } }
        };

        // Columnas: fracción básica, exceso hasta, impuesto fracción básica, tasa excedente.
        public static readonly Dictionary<int, decimal[][]> Tarifas = new Dictionary<int, decimal[][]> {
            { 2023, new[] {
                new[] { 0m, 75402m, 0m, 0m }, new[] { 75402m, 150803m, 0m, .05m },
                new[] { 150803m, 301607m, 3770m, .10m }, new[] { 301607m, 452442m, 18850m, .15m },
                new[] { 452442m, 603266m, 41476m, .20m }, new[] { 603266m, 754069m, 71641m, .25m },
                new[] { 754069m, 904852m, 109341m, .30m }, new[] { 904852m, decimal.MaxValue, 154576m, .35m } } },
            { 2025, new[] {
                new[] { 0m, 77708m, 0m, 0m }, new[] { 77708m, 155416m, 0m, .05m },
                new[] { 155416m, 310833m, 3885.39m, .10m }, new[] { 310833m, 466281m, 19427.08m, .15m },
                new[] { 466281m, 621718m, 42744.33m, .20m }, new[] { 621718m, 777134m, 73831.83m, .25m },
                new[] { 777134m, 932529m, 112685.76m, .30m }, new[] { 932529m, decimal.MaxValue, 159304.28m, .35m } } }
        };

        public static decimal? CalcularImpuesto(int anio, decimal baseGravada, out string aviso)
        {
            aviso = "";
            if (baseGravada < 0) throw new InvalidOperationException("Base gravada inválida.");
            if (anio == 2024)
            {
                // Tabla!A5:C8 contiene sólo cuatro rangos y no incluye impuesto de fracción básica.
                if (baseGravada <= 76558m) return 0m;
                aviso = "La tabla 2024 del Excel está incompleta: faltan impuestos de fracción básica y rangos superiores.";
                return null;
            }
            decimal[][] rangos;
            if (!Tarifas.TryGetValue(anio, out rangos)) { aviso = "Ejercicio " + anio + " sin tabla tributaria soportada."; return null; }
            var rango = rangos.First(r => baseGravada <= r[1]);
            return rango[2] + (baseGravada - rango[0]) * rango[3];
        }
        public static readonly HerenciaCampo[] CamposDatos = {
            new HerenciaCampo("TipoId", "Tipo de identificación"), new HerenciaCampo("NumeroId", "Número de identificación"),
            new HerenciaCampo("Nombres", "Nombres"), new HerenciaCampo("EstadoCivil", "Estado civil"),
            new HerenciaCampo("FechaDefuncion", "Fecha de defunción", "date", "HERENCIA"),
            new HerenciaCampo("FechaAceptacion", "Fecha de posesión efectiva / aceptación de herencia o legado", "date", "HERENCIA"),
            new HerenciaCampo("FechaDonacion", "Fecha de celebración del contrato de donación", "date", "DONACION"),
            new HerenciaCampo("Parentesco", "Parentesco"), new HerenciaCampo("Discapacidad", "Discapacidad", "sino"),
            new HerenciaCampo("PorcentajeDiscapacidad", "Porcentaje de discapacidad", "percent", "Discapacidad"),
            new HerenciaCampo("Testamento", "Testamento", "sino", "HERENCIA"),
            new HerenciaCampo("FechaTestamento", "Fecha de testamento", "date", "Testamento"),
            new HerenciaCampo("TotalHerederos", "Total herederos / legatarios", "integer", "HERENCIA"),
            new HerenciaCampo("Representante", "Representante", "representante"),
            new HerenciaCampo("TipoIdRepresentante", "Tipo identificación representante", "text", "Representante"),
            new HerenciaCampo("NumeroIdRepresentante", "Número identificación representante", "text", "Representante"),
            new HerenciaCampo("NombresRepresentante", "Razón social / nombres representante", "text", "Representante"),
            new HerenciaCampo("BienesExterior", "Bienes o derechos del exterior", "sino"),
            new HerenciaCampo("SucesionIndivisa", "Sucesión indivisa", "sino", "HERENCIA"),
            new HerenciaCampo("RucSucesion", "RUC sucesión indivisa", "text", "SucesionIndivisa"),
            new HerenciaCampo("PrimerGrado", "Primer grado de consanguinidad", "sino")
        };

        public static readonly HerenciaTabla[] Tablas = {
            new HerenciaTabla("331", "Negocios unipersonales", "Patrimonio neto total",
                new HerenciaCampo("TipoId", "Tipo ID"), new HerenciaCampo("NumeroId", "Número ID"), new HerenciaCampo("Nombres", "Razón social / nombres"),
                new HerenciaCampo("Ubicacion", "Ubicación"), new HerenciaCampo("Pais", "País")),
            new HerenciaTabla("332", "Bienes inmuebles", "Avalúo comercial",
                new HerenciaCampo("Tipo", "Tipo inmueble"), new HerenciaCampo("Predio", "Clave catastral / número predio"), new HerenciaCampo("Ubicacion", "Ubicación"),
                new HerenciaCampo("Pais", "País"), new HerenciaCampo("Provincia", "Provincia"), new HerenciaCampo("Canton", "Cantón")),
            new HerenciaTabla("333", "Vehículos", "Total avalúos comerciales",
                new HerenciaCampo("Tipo", "Tipo"), new HerenciaCampo("Ubicacion", "Ubicación"), new HerenciaCampo("Pais", "País"),
                new HerenciaCampo("Identificacion", "Placa / RAMV / CPN / identificación exterior")),
            new HerenciaTabla("334", "Dinero en efectivo y acreencias", "Valor total",
                new HerenciaCampo("Tipo", "Tipo"), new HerenciaCampo("Ubicacion", "Ubicación"), new HerenciaCampo("Pais", "País"),
                new HerenciaCampo("Identificacion", "RUC / identificación exterior"), new HerenciaCampo("Institucion", "Razón social institución financiera"), new HerenciaCampo("Documento", "Número cuenta / documento")),
            new HerenciaTabla("335", "Derechos representativos de capital", "Valor total",
                new HerenciaCampo("Tipo", "Tipo"), new HerenciaCampo("Ubicacion", "Ubicación"), new HerenciaCampo("Pais", "País"),
                new HerenciaCampo("Identificacion", "RUC / identificación exterior"), new HerenciaCampo("Institucion", "Razón social / institución"), new HerenciaCampo("Cantidad", "Número de derechos", "integer")),
            new HerenciaTabla("336", "Otros muebles y derechos", "Avalúo comercial total",
                new HerenciaCampo("Tipo", "Tipo"), new HerenciaCampo("Ubicacion", "Ubicación"), new HerenciaCampo("Pais", "País"), new HerenciaCampo("Cantidad", "Cantidad", "integer")),
            new HerenciaTabla("431", "Gastos no cubiertos por seguros", "Base imponible",
                new HerenciaCampo("Tipo", "Tipo gasto"), new HerenciaCampo("Ruc", "RUC"), new HerenciaCampo("Emisor", "Razón social emisor"), new HerenciaCampo("Comprobantes", "Número comprobantes", "integer")),
            new HerenciaTabla("432", "Deudas hereditarias", "Monto total pagado",
                new HerenciaCampo("Tipo", "Tipo deuda"), new HerenciaCampo("TipoId", "Tipo ID"), new HerenciaCampo("NumeroId", "Número ID"),
                new HerenciaCampo("Acreedor", "Razón social / nombres acreedor"), new HerenciaCampo("Ubicacion", "Ubicación"), new HerenciaCampo("Pais", "País")),
            new HerenciaTabla("EX", "Otras exoneraciones por leyes especiales", "Valor exoneración",
                new HerenciaCampo("BaseLegal", "Base legal"), new HerenciaCampo("Articulos", "Número de artículos"), new HerenciaCampo("RegistroOficial", "Número de Registro Oficial"), new HerenciaCampo("FechaPublicacion", "Fecha de publicación", "date"))
        };

        static HerenciaStore()
        {
            foreach (var campo in CamposDatos)
            {
                string clave = campo.Nombre == "TipoId" ? "A" : campo.Nombre == "TipoIdRepresentante" ? "D" :
                    campo.Nombre == "Parentesco" ? "B" : campo.Nombre == "EstadoCivil" ? "E" : null;
                if (clave != null) campo.Opciones = Catalogos[clave];
            }
            var tipos = new Dictionary<string, string> { { "332", "G" }, { "333", "H" }, { "334", "I" }, { "335", "J" }, { "336", "K" }, { "431", "L" }, { "432", "M" } };
            foreach (var tabla in Tablas)
                foreach (var campo in tabla.Campos)
                {
                    string clave;
                    if (campo.Nombre == "TipoId") campo.Opciones = Catalogos["D"];
                    if (campo.Nombre == "Ubicacion") campo.Opciones = Catalogos["F"];
                    if (campo.Nombre == "Tipo" && tipos.TryGetValue(tabla.Codigo, out clave))
                    { campo.Opciones = Catalogos[clave]; campo.Multiple = true; }
                }
        }

        public static JavaScriptSerializer Serializador()
        { return new JavaScriptSerializer { MaxJsonLength = 2000000, RecursionLimit = 32 }; }

        public static bool EsHerencia(int idServicio, string descripcion = null)
        {
            string desc = (descripcion ?? "").Trim().ToUpperInvariant().Replace("Ó", "O");
            return idServicio == 56 || desc == "DECLARACION DE HERENCIAS" || desc == "DECLARACION DE HERENCIA";
        }

        public static string Valor(Dictionary<string, string> datos, string clave)
        { string valor; return datos != null && datos.TryGetValue(clave, out valor) ? (valor ?? "").Trim() : ""; }

        public static bool Visible(HerenciaCampo campo, HerenciaDocumento doc)
        {
            if (campo.Condicion == "") return true;
            if (campo.Condicion == "HERENCIA") return doc.Modalidad == "HERENCIA";
            if (campo.Condicion == "DONACION") return doc.Modalidad == "DONACION";
            if (campo.Condicion == "Representante") return Valor(doc.Datos, "Representante") != "" && Valor(doc.Datos, "Representante") != "NINGUNO";
            if ((campo.Condicion == "Testamento" || campo.Condicion == "SucesionIndivisa") && doc.Modalidad != "HERENCIA") return false;
            return Valor(doc.Datos, campo.Condicion) == "SI";
        }

        private static void ValidarCampo(HerenciaCampo campo, Dictionary<string, string> datos, bool requerido)
        {
            string valor = Valor(datos, campo.Nombre);
            if (valor.Length > 500) throw new InvalidOperationException(campo.Etiqueta + ": máximo 500 caracteres.");
            if (valor == "") { if (requerido) throw new InvalidOperationException("Complete " + campo.Etiqueta + "."); return; }
            if (campo.Opciones != null)
            {
                // Se conservan las opciones individuales guardadas; solo los tipos admiten una lista.
                string[] seleccion = new[] { valor };
                if (campo.Multiple && valor.StartsWith("[", StringComparison.Ordinal))
                {
                    try
                    {
                        var lista = Serializador().DeserializeObject(valor) as object[];
                        seleccion = lista != null && lista.All(opcion => opcion is string) ? lista.Cast<string>().ToArray() : null;
                    }
                    catch (ArgumentException) { throw new InvalidOperationException(campo.Etiqueta + ": opciones inválidas."); }
                    catch (InvalidOperationException) { throw new InvalidOperationException(campo.Etiqueta + ": opciones inválidas."); }
                }
                if (seleccion == null || seleccion.Length == 0 || seleccion.Length > campo.Opciones.Length ||
                    seleccion.Distinct().Count() != seleccion.Length || seleccion.Any(opcion => !campo.Opciones.Contains(opcion)))
                    throw new InvalidOperationException(campo.Etiqueta + ": opción inválida.");
            }
            DateTime fecha; decimal numero;
            if (campo.Tipo == "date" && (!DateTime.TryParseExact(valor, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out fecha) || fecha > DateTime.Today))
                throw new InvalidOperationException(campo.Etiqueta + ": ingrese una fecha válida que no sea futura.");
            if (campo.Tipo == "percent" || campo.Tipo == "integer" || campo.Tipo == "money")
            {
                if (!decimal.TryParse(valor, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out numero) || numero < 0 || numero > 999999999999m ||
                    (campo.Tipo == "percent" && numero > 100) || (campo.Tipo == "integer" && numero != decimal.Truncate(numero)))
                    throw new InvalidOperationException(campo.Etiqueta + ": valor numérico inválido.");
            }
            if (campo.Tipo == "sino" && valor != "SI" && valor != "NO") throw new InvalidOperationException(campo.Etiqueta + ": seleccione Sí o No.");
            if (campo.Tipo == "representante" && !new[] { "NINGUNO", "TUTOR", "CURADOR", "APODERADO" }.Contains(valor))
                throw new InvalidOperationException("Representante inválido.");
        }

        public static void RecalcularYValidar(HerenciaDocumento doc, bool finalizar)
        {
            if (doc == null || doc.Datos == null || doc.Tablas == null) throw new InvalidOperationException("Información incompleta.");
            if (doc.Modalidad != "HERENCIA" && doc.Modalidad != "DONACION") throw new InvalidOperationException("Seleccione Herencia o Donación.");
            foreach (var campo in CamposDatos)
            {
                if (!Visible(campo, doc)) { doc.Datos.Remove(campo.Nombre); continue; }
                bool requerido = finalizar && (
                    (doc.Modalidad == "HERENCIA" && new[] { "TipoId", "NumeroId", "Nombres", "EstadoCivil", "FechaDefuncion", "FechaAceptacion", "Parentesco", "Discapacidad", "Testamento", "TotalHerederos", "Representante", "BienesExterior", "SucesionIndivisa", "PrimerGrado" }.Contains(campo.Nombre))
                    || (doc.Modalidad == "DONACION" && new[] { "TipoId", "NumeroId", "Nombres", "EstadoCivil", "FechaDonacion", "Parentesco", "Discapacidad", "Representante", "BienesExterior", "PrimerGrado" }.Contains(campo.Nombre))
                    || campo.Condicion != "");
                ValidarCampo(campo, doc.Datos, requerido);
            }
            if (Valor(doc.Datos, "Discapacidad") == "SI" && Valor(doc.Datos, "PorcentajeDiscapacidad") != "" && decimal.Parse(Valor(doc.Datos, "PorcentajeDiscapacidad"), CultureInfo.InvariantCulture) == 0)
                throw new InvalidOperationException("El porcentaje de discapacidad debe ser mayor a cero.");
            if (finalizar && doc.Modalidad == "HERENCIA" && decimal.Parse(Valor(doc.Datos, "TotalHerederos"), CultureInfo.InvariantCulture) < 1)
                throw new InvalidOperationException("Debe existir al menos un heredero / legatario.");
            string ruc = Valor(doc.Datos, "RucSucesion");
            if (ruc != "" && (ruc.Length != 13 || !ruc.All(char.IsDigit))) throw new InvalidOperationException("El RUC de sucesión indivisa debe contener 13 dígitos.");
            doc.Totales = new Dictionary<string, decimal>();
            if (doc.Tablas.Keys.Any(k => !Tablas.Any(t => t.Codigo == k))) throw new InvalidOperationException("Tabla de herencias desconocida.");
            foreach (var tabla in Tablas)
            {
                List<HerenciaFila> filas;
                if (!doc.Tablas.TryGetValue(tabla.Codigo, out filas)) filas = new List<HerenciaFila>();
                if (filas == null || filas.Count > 1000) throw new InvalidOperationException("Cantidad de filas inválida en " + tabla.Codigo + ".");
                foreach (var fila in filas)
                {
                    if (fila == null || fila.Campos == null) throw new InvalidOperationException("Fila incompleta en " + tabla.Codigo + ".");
                    foreach (var campo in tabla.Campos) ValidarCampo(campo, fila.Campos, true);
                    if (fila.ValorTotal < 0 || fila.ValorTotal > 999999999999m || fila.Cuota < 0 || fila.Cuota > 100)
                        throw new InvalidOperationException("Monto o porcentaje inválido en " + tabla.Codigo + ".");
                    // El Excel multiplica/suma sin ROUND en porciones y totales: se conserva precisión decimal.
                    fila.Porcion = tabla.Codigo == "EX" ? fila.ValorTotal : fila.ValorTotal * fila.Cuota / 100m;
                    if (tabla.Codigo == "EX") fila.Cuota = 100m;
                }
                doc.Tablas[tabla.Codigo] = filas;
                doc.Totales[tabla.Codigo] = filas.Sum(f => f.Porcion);
            }
            ValidarCampo(new HerenciaCampo("PorcionExterior", "Porción proveniente del exterior", "money"), doc.Datos, false);
            ValidarCampo(new HerenciaCampo("DeudaExterior", "Deudas heredadas provenientes del exterior", "money"), doc.Datos, false);
            decimal ingresos = Tablas.Where(t => t.Codigo.StartsWith("3")).Sum(t => doc.Totales[t.Codigo]);
            decimal deducibles = doc.Modalidad == "HERENCIA" ? (doc.Totales["431"] + doc.Totales["432"]) : 0m;
            doc.Totales["Ingresos"] = ingresos; doc.Totales["Deducibles"] = deducibles;
            doc.BaseGravada = Math.Max(0m, ingresos - deducibles - doc.Totales["EX"]);
            doc.ImpuestoCalculado = null; doc.Reduccion = null; doc.ImpuestoCausado = null;
            string fechaHecho = doc.Modalidad == "HERENCIA" ? Valor(doc.Datos, "FechaDefuncion") : Valor(doc.Datos, "FechaDonacion");
            doc.AvisoCalculo = doc.Modalidad == "HERENCIA"
                ? "Ingrese la fecha de defunción para determinar el ejercicio tributario."
                : "Ingrese la fecha de donación para determinar el ejercicio tributario.";
            if (fechaHecho != "")
            {
                int anio = DateTime.ParseExact(fechaHecho, "yyyy-MM-dd", CultureInfo.InvariantCulture).Year;
                string aviso;
                doc.ImpuestoCalculado = CalcularImpuesto(anio, doc.BaseGravada, out aviso);
                doc.AvisoCalculo = aviso;
                if (doc.ImpuestoCalculado.HasValue)
                {
                    doc.Reduccion = Valor(doc.Datos, "PrimerGrado") == "SI" ? doc.ImpuestoCalculado.Value / 2m : 0m;
                    doc.ImpuestoCausado = doc.ImpuestoCalculado.Value - doc.Reduccion.Value;
                }
            }
            if (doc.DeclaradoSri)
            {
                var datosSri = new Dictionary<string, string> { { "FechaSri", doc.FechaSri }, { "ComprobanteSri", doc.ComprobanteSri } };
                ValidarCampo(new HerenciaCampo("FechaSri", "Fecha de declaración SRI", "date"), datosSri, true);
                ValidarCampo(new HerenciaCampo("ComprobanteSri", "Número de declaración / comprobante SRI"), datosSri, true);
            }
            else { doc.FechaSri = ""; doc.ComprobanteSri = ""; }
            if (finalizar && !doc.DeclaradoSri) throw new InvalidOperationException("El caso permanece abierto hasta registrar la declaración realizada en el SRI.");
        }

        private static SqlConnection Conexion()
        {
            var config = ConfigurationManager.ConnectionStrings["DB_9AE444_facturacionAvConnectionString"];
            if (config == null) throw new InvalidOperationException("No se encontró la conexión del sistema.");
            return new SqlConnection(config.ConnectionString);
        }

        private static string Error(Exception ex)
        {
            var sql = ex as SqlException;
            if (sql != null && sql.Number == 208) return "No existe dbo.GTHERENCIADETALLE. Ejecute manualmente GTHERENCIADETALLE.sql antes de guardar avance.";
            return "No fue posible acceder a la información de Herencias. Revise la conexión y la estructura de GTHERENCIADETALLE.";
        }

        public static bool Cargar(int idClienteServicio, out HerenciaDocumento doc, out string error)
        {
            doc = null; error = "";
            try
            {
                using (var cn = Conexion())
                using (var cmd = new SqlCommand("SELECT DatosJson FROM dbo.GTHERENCIADETALLE WHERE IdClienteServicio=@id", cn))
                {
                    cmd.Parameters.Add("@id", SqlDbType.Int).Value = idClienteServicio;
                    cn.Open(); var json = cmd.ExecuteScalar();
                    if (json != null && json != DBNull.Value) doc = Serializador().Deserialize<HerenciaDocumento>((string)json);
                    return true;
                }
            }
            catch (Exception ex) { error = Error(ex); return false; }
        }

        public static bool PuedeFinalizar(int idClienteServicio, out string error)
        {
            HerenciaDocumento doc;
            if (!Cargar(idClienteServicio, out doc, out error)) return false;
            try
            {
                RecalcularYValidar(doc, true); return true;
            }
            catch (Exception ex) { error = ex.Message; return false; }
        }

        public static bool Guardar(int idClienteServicio, int idUsuario, HerenciaDocumento doc, out string error)
        {
            error = "";
            try
            {
                RecalcularYValidar(doc, false);
                using (var cn = Conexion())
                {
                    cn.Open();
                    using (var tx = cn.BeginTransaction(IsolationLevel.Serializable))
                    using (var cmd = new SqlCommand(@"
UPDATE dbo.GTHERENCIADETALLE WITH (UPDLOCK, HOLDLOCK)
SET DatosJson=@json, DeclaradoSri=@declarado, FechaDeclaracionSri=@fecha,
    ComprobanteSri=@comprobante, IdUsuario=@usuario, FechaModificacion=GETDATE()
WHERE IdClienteServicio=@id;
IF @@ROWCOUNT=0
    INSERT INTO dbo.GTHERENCIADETALLE
    (IdClienteServicio,DatosJson,DeclaradoSri,FechaDeclaracionSri,ComprobanteSri,IdUsuario)
    VALUES (@id,@json,@declarado,@fecha,@comprobante,@usuario);", cn, tx))
                    {
                        cmd.Parameters.Add("@id", SqlDbType.Int).Value = idClienteServicio;
                        cmd.Parameters.Add("@usuario", SqlDbType.Int).Value = idUsuario;
                        cmd.Parameters.Add("@json", SqlDbType.NVarChar, -1).Value = Serializador().Serialize(doc);
                        cmd.Parameters.Add("@declarado", SqlDbType.Bit).Value = doc.DeclaradoSri;
                        cmd.Parameters.Add("@fecha", SqlDbType.Date).Value = doc.DeclaradoSri ? (object)DateTime.ParseExact(doc.FechaSri, "yyyy-MM-dd", CultureInfo.InvariantCulture) : DBNull.Value;
                        cmd.Parameters.Add("@comprobante", SqlDbType.NVarChar, 500).Value = doc.ComprobanteSri ?? "";
                        cmd.ExecuteNonQuery(); tx.Commit(); return true;
                    }
                }
            }
            catch (InvalidOperationException ex) { error = ex.Message; return false; }
            catch (Exception ex) { error = Error(ex); return false; }
        }
    }
}
