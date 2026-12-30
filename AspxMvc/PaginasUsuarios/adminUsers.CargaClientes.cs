using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Web;
using System.Web.Script.Serialization;
using System.Web.UI;
using System.Xml.Linq;
using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using OpenXmlCell = DocumentFormat.OpenXml.Spreadsheet.Cell;
using OpenXmlCellValues = DocumentFormat.OpenXml.Spreadsheet.CellValues;
using OpenXmlRow = DocumentFormat.OpenXml.Spreadsheet.Row;
using OpenXmlSheet = DocumentFormat.OpenXml.Spreadsheet.Sheet;
using OpenXmlSharedStringItem = DocumentFormat.OpenXml.Spreadsheet.SharedStringItem;

namespace AspxMvc.PaginasUsuarios
{
    public partial class adminUsers
    {
        private static readonly object CargaClientesLock = new object();
        private static bool _cargaClientesEnCurso = false;
        private static readonly HashSet<string> _tokensConsumidosEnProceso = new HashSet<string>(StringComparer.Ordinal);

        public static void LiberarEjecucionCargaEnProceso()
        {
            lock (CargaClientesLock)
            {
                _cargaClientesEnCurso = false;
            }
        }

        /// <summary>
        /// Reserva atomicamente la ejecucion de un token dentro del mismo proceso (AppDomain).
        /// NO garantiza exclusion entre procesos IIS independientes (web garden) ni entre servidores.
        /// </summary>
        public static bool TryReservarEjecucionToken(EstadoPlanCargaClientes plan, string tokenConfirmado, DateTime ahoraUtc, out string error)
        {
            lock (CargaClientesLock)
            {
                if (_cargaClientesEnCurso)
                {
                    error = "Ya existe una importación de clientes en ejecución. Espere a que finalice.";
                    return false;
                }
                if (plan == null || string.IsNullOrEmpty(tokenConfirmado) || !string.Equals(plan.Token, tokenConfirmado, StringComparison.Ordinal))
                {
                    error = "No existe una previsualización válida o el token ya fue utilizado.";
                    return false;
                }
                if (plan.TokenConsumido || _tokensConsumidosEnProceso.Contains(plan.Token))
                {
                    error = "El token de confirmación ya fue consumido. Genere una nueva previsualización.";
                    return false;
                }
                if (plan.EjecucionParcial)
                {
                    error = "Una ejecución anterior quedó parcialmente completada. Genere una nueva previsualización antes de continuar.";
                    return false;
                }
                if (ahoraUtc > plan.ExpiraUtc)
                {
                    error = "La previsualización ha expirado (15 min). Vuelva a validar el archivo.";
                    return false;
                }
                plan.TokenConsumido = true;
                _tokensConsumidosEnProceso.Add(plan.Token);
                _cargaClientesEnCurso = true;
                error = string.Empty;
                return true;
            }
        }

        public sealed class CambioCampoCliente
        {
            public string Campo { get; set; }
            public string ValorActual { get; set; }
            public string ValorNuevo { get; set; }
        }

        public sealed class OperacionClientePlan
        {
            public string Tipo { get; set; } // UPDATE | INSERT
            public int FilaExcel { get; set; }
            public string CodExcel { get; set; }
            public int CodCliente { get; set; }
            public string NumeroIdentificacion { get; set; }
            public string TipoIdentificacion { get; set; }
            public string NombreRazonSocial { get; set; }
            public string ApellidoPaterno { get; set; }
            public string ApellidoMaterno { get; set; }
            public string Nombre1 { get; set; }
            public string Nombre2 { get; set; }
            public string TipoCliente { get; set; }
            public string PersonaNatural { get; set; }
            public string Estado { get; set; }
            public string Grupo { get; set; }
            public string Representante { get; set; }
            public string Direccion { get; set; }
            public string Telefono { get; set; }
            public string Correo { get; set; }
            public string Actividad { get; set; }
            public string FechaDecSri { get; set; }
            public string FechaDecMun { get; set; }
            public DateTime? FechaIngreso { get; set; }
            public string Discapacidad { get; set; }
            public string TerceraEdad { get; set; }
            public string CategoriaComercial { get; set; }
            public decimal? TarifaNomina { get; set; }
            public decimal? TarifaDevIva1 { get; set; }
            public decimal? TarifaDevIva2 { get; set; }
            public decimal? TarifaReporte { get; set; }
            public decimal? TarifaConta { get; set; }
            public List<CambioCampoCliente> Cambios { get; set; }
        }

        public sealed class EstadoPlanCargaClientes
        {
            public string Token { get; set; }
            public string Sha256 { get; set; }
            public string RutaExcel { get; set; }
            public string RutaPlanJson { get; set; }
            public string RutaCsvReporte { get; set; }
            public string RutaCsvExclusivos { get; set; }
            public DateTime ExpiraUtc { get; set; }
            public bool EjecucionParcial { get; set; }
            public bool TokenConsumido { get; set; }
            public bool CanalMatrizExiste { get; set; }
            public int? IdCanalMatriz { get; set; }
            public int TotalLeidos { get; set; }
            public int TotalCoincidencias { get; set; }
            public int TotalConCambios { get; set; }
            public int TotalNuevos { get; set; }
            public int TotalInactivosExcluidosNuevo { get; set; }
            public int TotalInactivosExcluidosSinId { get; set; }
            public int TotalEstadoDesconocido { get; set; }
            public int TotalDiferenciasEstadoCrm { get; set; }
            public int TotalDuplicadosExcel { get; set; }
            public int TotalDuplicadosCrm { get; set; }
            public int TotalSinId { get; set; }
            public int TotalIdMultiples { get; set; }
            public int TotalExcepcionesAm { get; set; }
            public int TotalTarifasInvalidas { get; set; }
            public int TotalTerceraEdadSinGrupo { get; set; }
            public int TotalPendientesConciliacionId { get; set; }
            public int TotalSoloEnCrm { get; set; }
        }

        private sealed class ClienteCrmSnapshot
        {
            public int CodCliente { get; set; }
            public string IdRaw { get; set; }
            public string IdNorm { get; set; }
            public string Nombre { get; set; }
            public string Estado { get; set; }
            public string TipoCliente { get; set; }
            public string Grupo { get; set; }
            public string Representante { get; set; }
            public string Direccion { get; set; }
            public string Telefono { get; set; }
            public string Correo { get; set; }
            public string Actividad { get; set; }
            public string FechaDecSri { get; set; }
            public string FechaDecMun { get; set; }
            public string CategoriaComercial { get; set; }
            public decimal? TarifaNomina { get; set; }
            public decimal? TarifaDevIva1 { get; set; }
            public decimal? TarifaDevIva2 { get; set; }
            public decimal? TarifaReporte { get; set; }
            public decimal? TarifaConta { get; set; }
        }

        public sealed class ResultadoEjecucionLotes
        {
            public int LoteTamano { get; set; }
            public int LotesCompletados { get; set; }
            public int Actualizados { get; set; }
            public int Insertados { get; set; }
            public int OmitidosSinMatriz { get; set; }
            public long DuracionMs { get; set; }
            public List<string> TiemposPorLote { get; set; }
            public List<string> Detalles { get; set; }

            public ResultadoEjecucionLotes()
            {
                TiemposPorLote = new List<string>();
                Detalles = new List<string>();
            }
        }

        private const string SessionKeyPlanCarga = "PlanCargaClientes2026";

        bool UsuarioAdminCargaClientes()
        {
            return Clases.AccesoAdministrador.Actual
                || string.Equals((Session["userName"] ?? "").ToString().Trim(), "ADMIN", StringComparison.OrdinalIgnoreCase);
        }

        static string CortarCargaClientes(string valor, int maximo)
        {
            valor = (valor ?? "").Trim();
            if (maximo > 0 && valor.Length > maximo)
                return valor.Substring(0, maximo);
            return valor;
        }

        public const int MaxLongitudNumeroIdentificacion = 15;

        /// <summary>
        /// Detecta identificaciones multiples o ambiguas ANTES de eliminar separadores.
        /// Cubre "/", ":", etiquetas como PASAPORTE/RUC/CEDULA y valores cuya normalizacion supera 15 caracteres.
        /// </summary>
        public static bool EsIdentificacionMultipleOAmbigua(string identificacion, out string motivo)
        {
            motivo = string.Empty;
            string s = (identificacion ?? string.Empty).Trim();
            if (s.Length == 0) return false;

            if (s.IndexOf('/') >= 0 || s.IndexOf('\\') >= 0 || s.IndexOf(';') >= 0 || s.IndexOf('|') >= 0 || s.IndexOf(',') >= 0)
            {
                motivo = "Contiene separador de multiples identificaciones (ej. '/').";
                return true;
            }
            if (s.IndexOf(':') >= 0)
            {
                motivo = "Contiene ':' en expresion de identificacion.";
                return true;
            }
            if (Regex.IsMatch(s, @"\b(PASAPORTE|PASS|RUC|CEDULA|CÉDULA|CI)\b", RegexOptions.IgnoreCase))
            {
                motivo = "Contiene etiqueta de tipo de documento (posible identificacion multiple o ambigua).";
                return true;
            }
            string limpio = Regex.IsMatch(s, @"^\d+\.0+$") ? s.Substring(0, s.IndexOf('.')) : s;
            limpio = Regex.Replace(limpio, @"[^0-9A-Za-z]", string.Empty).ToUpperInvariant();
            if (limpio.Length > MaxLongitudNumeroIdentificacion)
            {
                motivo = "La longitud normalizada (" + limpio.Length + ") supera el maximo permitido de " + MaxLongitudNumeroIdentificacion + " caracteres.";
                return true;
            }
            return false;
        }

        /// <summary>
        /// Valida y normaliza una identificacion simple sin truncar ni fusionar multiples identificaciones.
        /// Clasificaciones: VALIDA | EXCEPCION_ID_MULTIPLE | SIN_IDENTIFICACION.
        /// </summary>
        public static string ValidarIdentificacionSimple(string identificacion, out string clasificacion, out string motivo)
        {
            string s = (identificacion ?? string.Empty).Trim();
            if (s.Length == 0)
            {
                clasificacion = "SIN_IDENTIFICACION";
                motivo = "Identificacion vacia.";
                return string.Empty;
            }
            if (EsIdentificacionMultipleOAmbigua(s, out motivo))
            {
                clasificacion = "EXCEPCION_ID_MULTIPLE";
                return string.Empty;
            }
            string limpio = Regex.IsMatch(s, @"^\d+\.0+$") ? s.Substring(0, s.IndexOf('.')) : s;
            limpio = Regex.Replace(limpio, @"[^0-9A-Za-z]", string.Empty).ToUpperInvariant();
            if (limpio == "X" || limpio == "0" || limpio.Length < 4)
            {
                clasificacion = "SIN_IDENTIFICACION";
                motivo = "Valor no valido o insuficiente para identificacion.";
                return string.Empty;
            }
            clasificacion = "VALIDA";
            motivo = string.Empty;
            return limpio;
        }

        /// <summary>
        /// Normaliza identificaciones simples conservando ceros a la izquierda y admitiendo pasaportes alfanumericos (<= 15 chars).
        /// Nunca fusiona identificaciones multiples: ante separadores, etiquetas o longitud > 15 devuelve cadena vacia.
        /// </summary>
        public static string NormalizarIdentificacion(string identificacion)
        {
            string clasificacion;
            string motivo;
            string idNorm = ValidarIdentificacionSimple(identificacion, out clasificacion, out motivo);
            return clasificacion == "VALIDA" ? idNorm : string.Empty;
        }

        public static string TipoIdentificacionPorNumero(string identificacion)
        {
            if (string.IsNullOrEmpty(identificacion)) return "06";
            bool soloDigitos = identificacion.All(char.IsDigit);
            if (soloDigitos && identificacion.Length == 10) return "05";
            if (soloDigitos && identificacion.Length == 13) return "04";
            return "06";
        }

        static bool EsSociedadExcel(string nombre, string tipoTexto, string identificacion)
        {
            string tipoUp = (tipoTexto ?? "").Trim().ToUpperInvariant();
            if (tipoUp.Contains("SOCIEDAD") || tipoUp.Contains("JURIDICA") || tipoUp.Contains("COMPANIA"))
                return true;
            if (tipoUp.Contains("NATURAL"))
                return false;
            string mayuscula = (nombre ?? "").ToUpperInvariant();
            return (identificacion.All(char.IsDigit) && identificacion.Length == 13 && identificacion.Length >= 3 && identificacion[2] == '9')
                || mayuscula.Contains(" S.A")
                || mayuscula.Contains(" CIA")
                || mayuscula.Contains(" CÍA")
                || mayuscula.Contains(" LTDA")
                || mayuscula.Contains(" S.A.S")
                || mayuscula.Contains(" SAS");
        }

        public enum ClasificacionEstadoExcel
        {
            Activo,
            Inactivo,
            PendienteValidacion
        }

        /// <summary>
        /// Clasificacion explicita del estado en Excel (Etapa 2.5).
        /// No asume ACTIVO ante valores vacios o desconocidos ni corrige silenciosamente typos como ACTVO.
        /// </summary>
        public static ClasificacionEstadoExcel ClasificarEstadoExcel(string estadoRaw, out string estadoSql, out string motivo)
        {
            string e = (estadoRaw ?? string.Empty).Trim().ToUpperInvariant();
            if (e == "ACTIVO")
            {
                estadoSql = "A";
                motivo = string.Empty;
                return ClasificacionEstadoExcel.Activo;
            }
            if (e == "INACTIVO")
            {
                estadoSql = "I";
                motivo = "Cliente con estado INACTIVO en Excel; excluido de insercion.";
                return ClasificacionEstadoExcel.Inactivo;
            }
            estadoSql = string.Empty;
            motivo = e.Length == 0
                ? "Estado vacio en Excel; requiere validacion de negocio (no se asume ACTIVO)."
                : ("Estado desconocido en Excel ('" + (estadoRaw ?? string.Empty).Trim() + "'); requiere validacion de negocio (no se corrige silenciosamente).");
            return ClasificacionEstadoExcel.PendienteValidacion;
        }

        static string EstadoExcel(string estado)
        {
            string estadoSql;
            string motivo;
            var clas = ClasificarEstadoExcel(estado, out estadoSql, out motivo);
            return clas == ClasificacionEstadoExcel.Activo || clas == ClasificacionEstadoExcel.Inactivo ? estadoSql : string.Empty;
        }

        static DateTime? FechaExcel(string texto)
        {
            texto = (texto ?? "").Trim();
            if (texto == "") return null;
            DateTime fecha;
            if (DateTime.TryParse(texto, new CultureInfo("es-EC"), DateTimeStyles.None, out fecha)) return fecha;
            if (DateTime.TryParse(texto, CultureInfo.InvariantCulture, DateTimeStyles.None, out fecha)) return fecha;
            double oa;
            if (double.TryParse(texto, NumberStyles.Any, CultureInfo.InvariantCulture, out oa) && oa > 1 && oa < 100000)
                return DateTime.FromOADate(oa);
            return null;
        }

        public const decimal MaxTarifaSql = 9999999999999999.99m;

        public enum EstadoParseoDecimal
        {
            Vacio,
            Valido,
            Ambiguo,
            Invalido,
            FueraDeRango
        }

        /// <summary>
        /// Parseo seguro e independiente de la cultura del SO para importes de Excel (D-06).
        /// Distingue valores numericos reales de OpenXML vs texto formateado (ecuatoriano/internacional).
        /// No convierte errores en cero, no trunca decimales y marca casos ambiguos como "1,200" o "1.200".
        /// </summary>
        public static EstadoParseoDecimal TryParseDecimalExcel(string texto, bool esValorNumericoXml, out decimal? valor, out string motivo)
        {
            valor = null;
            motivo = string.Empty;
            string s = (texto ?? string.Empty).Trim();
            if (s.Length == 0 || s.Equals("X", StringComparison.OrdinalIgnoreCase))
                return EstadoParseoDecimal.Vacio;

            decimal parsed;
            if (esValorNumericoXml)
            {
                if (!decimal.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out parsed))
                {
                    motivo = "Valor numerico OpenXML invalido o fuera de rango decimal.";
                    return EstadoParseoDecimal.Invalido;
                }
                if (Math.Abs(parsed) > MaxTarifaSql)
                {
                    motivo = "Valor fuera del rango permitido por SQL Server decimal(18,2).";
                    return EstadoParseoDecimal.FueraDeRango;
                }
                if (decimal.Round(parsed, 2) != parsed)
                {
                    motivo = "El importe tiene mas de 2 decimales significativos (incompatible con decimal(18,2)); no se redondea automaticamente.";
                    return EstadoParseoDecimal.Invalido;
                }
                valor = parsed;
                return EstadoParseoDecimal.Valido;
            }

            if (s.StartsWith("$", StringComparison.Ordinal))
                s = s.Substring(1).Trim();
            if (s.Length == 0)
                return EstadoParseoDecimal.Vacio;

            if (Regex.IsMatch(s, @"[^0-9.,+\-]"))
            {
                motivo = "Contiene caracteres o simbolos no numericos no admitidos.";
                return EstadoParseoDecimal.Invalido;
            }

            bool tienePunto = s.IndexOf('.') >= 0;
            bool tieneComa = s.IndexOf(',') >= 0;
            string normalizado;

            if (tienePunto && tieneComa)
            {
                int ultPunto = s.LastIndexOf('.');
                int ultComa = s.LastIndexOf(',');
                if (ultPunto > ultComa && Regex.IsMatch(s, @"^[+\-]?\d{1,3}(,\d{3})+\.\d+$"))
                {
                    normalizado = s.Replace(",", string.Empty);
                }
                else if (ultComa > ultPunto && Regex.IsMatch(s, @"^[+\-]?\d{1,3}(\.\d{3})+,\d+$"))
                {
                    normalizado = s.Replace(".", string.Empty).Replace(',', '.');
                }
                else
                {
                    motivo = "Patron mixto de separadores de miles y decimales invalido.";
                    return EstadoParseoDecimal.Invalido;
                }
            }
            else if (tieneComa)
            {
                if (Regex.IsMatch(s, @"^[+\-]?\d{1,3}(,\d{3})+$"))
                {
                    motivo = "Formato ambiguo (posible separador de miles o decimal de 3 digitos).";
                    return EstadoParseoDecimal.Ambiguo;
                }
                if (Regex.IsMatch(s, @"^[+\-]?\d+,\d+$"))
                {
                    normalizado = s.Replace(',', '.');
                }
                else
                {
                    motivo = "Patron con coma invalido.";
                    return EstadoParseoDecimal.Invalido;
                }
            }
            else if (tienePunto)
            {
                if (Regex.IsMatch(s, @"^[+\-]?\d{1,3}(\.\d{3})+$"))
                {
                    motivo = "Formato ambiguo (posible separador de miles o decimal de 3 digitos).";
                    return EstadoParseoDecimal.Ambiguo;
                }
                if (Regex.IsMatch(s, @"^[+\-]?\d+\.\d+$"))
                {
                    normalizado = s;
                }
                else
                {
                    motivo = "Patron con punto invalido.";
                    return EstadoParseoDecimal.Invalido;
                }
            }
            else if (Regex.IsMatch(s, @"^[+\-]?\d+$"))
            {
                normalizado = s;
            }
            else
            {
                motivo = "Formato numerico invalido.";
                return EstadoParseoDecimal.Invalido;
            }

            try
            {
                if (!decimal.TryParse(normalizado, NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out parsed))
                {
                    motivo = "No se pudo convertir el valor decimal.";
                    return EstadoParseoDecimal.Invalido;
                }
            }
            catch (OverflowException)
            {
                motivo = "Valor fuera del rango permitido por SQL Server decimal(18,2).";
                return EstadoParseoDecimal.FueraDeRango;
            }

            if (Math.Abs(parsed) > MaxTarifaSql)
            {
                motivo = "Valor fuera del rango permitido por SQL Server decimal(18,2).";
                return EstadoParseoDecimal.FueraDeRango;
            }
            if (decimal.Round(parsed, 2) != parsed)
            {
                motivo = "El importe tiene mas de 2 decimales significativos (incompatible con decimal(18,2)); no se redondea automaticamente.";
                return EstadoParseoDecimal.Invalido;
            }
            valor = parsed;
            return EstadoParseoDecimal.Valido;
        }

        static decimal? DecimalExcelOpcional(string texto)
        {
            decimal? valor;
            string motivo;
            var estado = TryParseDecimalExcel(texto, false, out valor, out motivo);
            if (estado == EstadoParseoDecimal.Valido && valor.HasValue && valor.Value >= 0m)
                return valor.Value;
            return null;
        }

        static decimal? LeerTarifaExcelConValidacion(int filaExcel, string codExcel, string idMostrar, string nom, string nombreColumna, string texto, bool esValorNumericoXml, StringBuilder csv, EstadoPlanCargaClientes plan)
        {
            decimal? valor;
            string motivo;
            var estado = TryParseDecimalExcel(texto, esValorNumericoXml, out valor, out motivo);
            if (estado == EstadoParseoDecimal.Vacio)
                return null;
            if (estado == EstadoParseoDecimal.Valido && valor.HasValue && valor.Value >= 0m)
                return valor.Value;

            if (estado == EstadoParseoDecimal.Valido && valor.HasValue && valor.Value < 0m)
                motivo = "Las tarifas no permiten valores negativos.";

            plan.TotalTarifasInvalidas++;
            csv.AppendLine(CsvRow("EXCEPCION_TARIFA_INVALIDA", filaExcel, codExcel, idMostrar, "", nom, nombreColumna, "", texto ?? "", motivo));
            return null;
        }

        static bool TieneMarcaSi(string valor)
        {
            string vUp = (valor ?? "").Trim().ToUpperInvariant();
            return vUp != "" && vUp != "0" && vUp != "NO" && vUp != "N";
        }

        static void AsignarNombresNaturales(OperacionClientePlan op, string nombreCompleto)
        {
            string[] partes = Regex.Split((nombreCompleto ?? "").Trim(), @"\s+").Where(a => a != "").ToArray();
            op.ApellidoPaterno = CortarCargaClientes(partes.Length > 0 ? partes[0] : "", 50);
            op.ApellidoMaterno = CortarCargaClientes(partes.Length > 1 ? partes[1] : "", 50);
            op.Nombre1 = CortarCargaClientes(partes.Length > 2 ? partes[2] : "", 50);
            op.Nombre2 = CortarCargaClientes(partes.Length > 3 ? string.Join(" ", partes.Skip(3).ToArray()) : "", 50);
        }

        static int ColumnaDesdeReferencia(string referencia)
        {
            if (string.IsNullOrEmpty(referencia)) return 0;
            int columna = 0;
            foreach (char c in referencia)
            {
                if (!char.IsLetter(c)) break;
                columna = (columna * 26) + (char.ToUpperInvariant(c) - 'A' + 1);
            }
            return columna;
        }

        static string CalcularSha256Archivo(string rutaArchivo)
        {
            using (var sha = SHA256.Create())
            using (var fs = File.OpenRead(rutaArchivo))
            {
                byte[] hash = sha.ComputeHash(fs);
                var sb = new StringBuilder(hash.Length * 2);
                foreach (byte b in hash) sb.Append(b.ToString("x2"));
                return sb.ToString();
            }
        }

        public const long MaxTamanoExcelComprimidoBytes = 31457280L; // 30 MB (alineado con Web.config)
        public const long MaxTamanoExcelDescomprimidoBytes = 262144000L; // 250 MB (~3.4x archivo real 72.76 MB)
        public const long MaxTamanoEntradaZipBytes = 104857600L; // 100 MB (~4.4x sheet4.xml 22.55 MB)
        public const int MaxEntradasZip = 500; // (~4.7x archivo real 105 entradas)
        public const double MaxRatioEntradaZip = 100.0;
        public const double MaxRatioTotalZip = 50.0;

        /// <summary>
        /// Valida firma magica PKZIP, integridad del directorio central, limites anti-ZIP-bomb
        /// y estructura minima OpenXML (sin ejecutar macros, sin XXE y sin abrir enlaces externos).
        /// </summary>
        public static bool ValidarPaqueteOpenXmlSeguro(string rutaArchivo, out string error)
        {
            error = string.Empty;
            if (string.IsNullOrWhiteSpace(rutaArchivo) || !File.Exists(rutaArchivo))
            {
                error = "El archivo no existe o no es accesible.";
                return false;
            }

            try
            {
                var fi = new FileInfo(rutaArchivo);
                if (fi.Length < 4)
                {
                    error = "El archivo esta vacio o truncado.";
                    return false;
                }
                if (fi.Length > MaxTamanoExcelComprimidoBytes)
                {
                    error = "El archivo excede el tamano maximo permitido (30 MB).";
                    return false;
                }

                // Firma magica PKZIP local file header: 50 4B 03 04
                byte[] header = new byte[4];
                using (var fs = new FileStream(rutaArchivo, FileMode.Open, FileAccess.Read, FileShare.Read))
                {
                    if (fs.Read(header, 0, 4) != 4 || header[0] != 0x50 || header[1] != 0x4B || header[2] != 0x03 || header[3] != 0x04)
                    {
                        error = "El archivo no tiene una firma ZIP/OpenXML valida (posible archivo renombrado o corrupto).";
                        return false;
                    }
                }

                var xmlSettings = new System.Xml.XmlReaderSettings
                {
                    DtdProcessing = System.Xml.DtdProcessing.Prohibit,
                    XmlResolver = null
                };

                using (ZipArchive zip = ZipFile.OpenRead(rutaArchivo))
                {
                    if (zip.Entries.Count == 0)
                    {
                        error = "El paquete ZIP no contiene entradas.";
                        return false;
                    }
                    if (zip.Entries.Count > MaxEntradasZip)
                    {
                        error = "El paquete ZIP excede el numero maximo de entradas permitido (" + MaxEntradasZip + ").";
                        return false;
                    }

                    long totalDescomprimido = 0;
                    var entradasVistas = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

                    foreach (ZipArchiveEntry entry in zip.Entries)
                    {
                        string nombre = (entry.FullName ?? string.Empty).Replace('\\', '/');
                        if (string.IsNullOrWhiteSpace(nombre)
                            || nombre.StartsWith("/", StringComparison.Ordinal)
                            || nombre.IndexOf(':') >= 0
                            || nombre.Any(char.IsControl)
                            || nombre.Split('/').Any(seg => seg == ".."))
                        {
                            error = "El paquete ZIP contiene una entrada con nombre sospechoso o no permitido.";
                            return false;
                        }

                        if (!entradasVistas.Add(nombre))
                        {
                            error = "El paquete ZIP contiene entradas duplicadas.";
                            return false;
                        }

                        if (entry.Length < 0 || entry.Length > MaxTamanoEntradaZipBytes)
                        {
                            error = "Una entrada del paquete ZIP excede el tamano maximo descomprimido permitido.";
                            return false;
                        }

                        if (entry.Length >= 102400L)
                        {
                            if (entry.CompressedLength <= 0 || ((double)entry.Length / entry.CompressedLength) > MaxRatioEntradaZip)
                            {
                                error = "El paquete ZIP presenta un ratio de compresion sospechoso (posible ZIP bomb).";
                                return false;
                            }
                        }

                        totalDescomprimido += entry.Length;
                        if (totalDescomprimido > MaxTamanoExcelDescomprimidoBytes)
                        {
                            error = "El tamano total descomprimido excede el limite permitido (250 MB).";
                            return false;
                        }
                    }

                    if (totalDescomprimido >= 102400L && ((double)totalDescomprimido / fi.Length) > MaxRatioTotalZip)
                    {
                        error = "El ratio global de compresion del paquete ZIP es sospechoso (posible ZIP bomb).";
                        return false;
                    }

                    // Verificar entradas obligatorias OpenXML
                    ZipArchiveEntry contentTypes = zip.GetEntry("[Content_Types].xml");
                    ZipArchiveEntry rootRels = zip.GetEntry("_rels/.rels");
                    ZipArchiveEntry workbook = zip.GetEntry("xl/workbook.xml");
                    if (contentTypes == null || rootRels == null || workbook == null)
                    {
                        error = "El paquete no cumple la estructura minima OpenXML de un libro Excel ([Content_Types].xml, _rels/.rels y xl/workbook.xml).";
                        return false;
                    }

                    // Validar XML sin DTD ni entidades externas
                    XDocument docCt;
                    XDocument docRels;
                    using (var s = contentTypes.Open())
                    using (var xr = System.Xml.XmlReader.Create(s, xmlSettings))
                        docCt = XDocument.Load(xr);

                    using (var s = rootRels.Open())
                    using (var xr = System.Xml.XmlReader.Create(s, xmlSettings))
                        docRels = XDocument.Load(xr);

                    using (var s = workbook.Open())
                    using (var xr = System.Xml.XmlReader.Create(s, xmlSettings))
                        XDocument.Load(xr);

                    // Verificar tipo de contenido SpreadsheetML (acepta .xlsm sin proyecto VBA y .xlsx)
                    XNamespace ctNs = "http://schemas.openxmlformats.org/package/2006/content-types";
                    bool tieneWorkbookCt = docCt.Descendants(ctNs + "Override").Any(el =>
                    {
                        string ct = ((string)el.Attribute("ContentType") ?? string.Empty).ToLowerInvariant();
                        return ct == "application/vnd.ms-excel.sheet.macroenabled.main+xml"
                            || ct == "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet.main+xml";
                    });
                    if (!tieneWorkbookCt)
                    {
                        error = "El archivo no declara un tipo de contenido valido de libro Excel OpenXML.";
                        return false;
                    }

                    // Verificar relacion interna al workbook
                    XNamespace relNs = "http://schemas.openxmlformats.org/package/2006/relationships";
                    bool tieneRelWorkbook = false;
                    foreach (XElement rel in docRels.Descendants(relNs + "Relationship"))
                    {
                        string tipo = ((string)rel.Attribute("Type") ?? string.Empty).ToLowerInvariant();
                        string target = ((string)rel.Attribute("Target") ?? string.Empty).Replace('\\', '/').TrimStart('/');
                        string mode = ((string)rel.Attribute("TargetMode") ?? string.Empty).ToLowerInvariant();
                        if (tipo.Contains("/officedocument"))
                        {
                            if (mode == "external" || !entradasVistas.Contains(target))
                            {
                                error = "La relacion interna al libro principal de Excel es invalida o externa.";
                                return false;
                            }
                            tieneRelWorkbook = true;
                        }
                    }
                    if (!tieneRelWorkbook)
                    {
                        error = "El paquete OpenXML no contiene una relacion valida hacia xl/workbook.xml.";
                        return false;
                    }
                }

                return true;
            }
            catch (InvalidDataException)
            {
                error = "El paquete ZIP/OpenXML esta malformado o truncado.";
                return false;
            }
            catch (System.Xml.XmlException)
            {
                error = "La estructura XML interna del libro Excel esta malformada.";
                return false;
            }
            catch (Exception)
            {
                error = "No se pudo validar la estructura interna del archivo Excel.";
                return false;
            }
        }

        void SanitizarExcelParaLectura(string origen, string destino)
        {
            XNamespace relNs = "http://schemas.openxmlformats.org/package/2006/relationships";
            using (ZipArchive entrada = ZipFile.OpenRead(origen))
            using (ZipArchive salida = ZipFile.Open(destino, ZipArchiveMode.Create))
            {
                foreach (ZipArchiveEntry entry in entrada.Entries)
                {
                    ZipArchiveEntry nuevo = salida.CreateEntry(entry.FullName, CompressionLevel.Optimal);
                    using (Stream origenStream = entry.Open())
                    using (Stream destinoStream = nuevo.Open())
                    {
                        if (entry.FullName.EndsWith(".rels", StringComparison.OrdinalIgnoreCase))
                        {
                            try
                            {
                                XDocument rels = XDocument.Load(origenStream, LoadOptions.PreserveWhitespace);
                                List<XElement> invalidos = rels.Root.Elements(relNs + "Relationship")
                                    .Where(a =>
                                    {
                                        string tipo = ((string)a.Attribute("Type") ?? "").ToLowerInvariant();
                                        string target = (string)a.Attribute("Target") ?? "";
                                        string targetMode = ((string)a.Attribute("TargetMode") ?? "").ToLowerInvariant();
                                        if (tipo.Contains("/hyperlink")) return true;
                                        return targetMode == "external" && !Uri.IsWellFormedUriString(target, UriKind.Absolute);
                                    })
                                    .ToList();
                                foreach (XElement invalido in invalidos) invalido.Remove();
                                rels.Save(destinoStream, SaveOptions.DisableFormatting);
                            }
                            catch
                            {
                                origenStream.Position = 0;
                                origenStream.CopyTo(destinoStream);
                            }
                        }
                        else
                        {
                            origenStream.CopyTo(destinoStream);
                        }
                    }
                }
            }
        }

        /// <summary>
        /// Lee en streaming (OpenXmlReader) la hoja Inicio sin cargar todo el libro ni las columnas J..N (credenciales) en memoria.
        /// </summary>
        private void LeerInicioStreaming(string rutaArchivo, Action<int, Dictionary<int, string>> onRow)
        {
            using (SpreadsheetDocument doc = SpreadsheetDocument.Open(rutaArchivo, false))
            {
                WorkbookPart wbPart = doc.WorkbookPart;
                if (wbPart == null) throw new Exception("Archivo Excel inválido o sin WorkbookPart.");

                OpenXmlSheet hoja = wbPart.Workbook.Sheets.Elements<OpenXmlSheet>()
                    .FirstOrDefault(a => string.Equals(a.Name, "Inicio", StringComparison.OrdinalIgnoreCase));
                if (hoja == null)
                    throw new Exception("No se encontró la hoja 'Inicio' en el archivo Excel.");

                var sharedStrings = new List<string>();
                if (wbPart.SharedStringTablePart != null && wbPart.SharedStringTablePart.SharedStringTable != null)
                {
                    foreach (OpenXmlSharedStringItem item in wbPart.SharedStringTablePart.SharedStringTable.Elements<OpenXmlSharedStringItem>())
                        sharedStrings.Add(item.InnerText ?? string.Empty);
                }

                // Solo columnas permitidas (J..N = 10..14 EXCLUIDAS por seguridad)
                var colsPermitidas = new HashSet<int> { 1, 2, 3, 7, 8, 9, 15, 16, 17, 18, 20, 21, 22, 23, 31, 32, 33, 34, 35, 36, 37, 38, 39, 42 };
                WorksheetPart wsPart = (WorksheetPart)wbPart.GetPartById(hoja.Id);

                int vaciasConsecutivas = 0;
                using (OpenXmlReader reader = OpenXmlReader.Create(wsPart))
                {
                    while (reader.Read())
                    {
                        if (reader.ElementType != typeof(OpenXmlRow) || !reader.IsStartElement) continue;
                        var row = (OpenXmlRow)reader.LoadCurrentElement();
                        int rn = row.RowIndex != null ? Convert.ToInt32(row.RowIndex.Value) : 0;
                        if (rn <= 0) continue;

                        var celdas = new Dictionary<int, string>();
                        foreach (OpenXmlCell cell in row.Elements<OpenXmlCell>())
                        {
                            int col = ColumnaDesdeReferencia(cell.CellReference);
                            if (!colsPermitidas.Contains(col)) continue;

                            string raw = cell.CellValue != null ? (cell.CellValue.InnerText ?? "") : (cell.InnerText ?? "");
                            if (cell.DataType != null && cell.DataType.Value == OpenXmlCellValues.SharedString)
                            {
                                int idx;
                                if (int.TryParse(raw, out idx) && idx >= 0 && idx < sharedStrings.Count)
                                    raw = sharedStrings[idx];
                                else
                                    raw = string.Empty;
                            }
                            else if (cell.DataType != null && cell.DataType.Value == OpenXmlCellValues.InlineString)
                            {
                                raw = cell.InnerText ?? string.Empty;
                            }
                            celdas[col] = (raw ?? string.Empty).Trim();
                            if (col >= 34 && col <= 38 && (cell.DataType == null || cell.DataType.Value == OpenXmlCellValues.Number))
                                celdas[col + 1000] = "N";
                        }

                        if (rn >= 4)
                        {
                            string cA = celdas.ContainsKey(1) ? celdas[1] : "";
                            string cB = celdas.ContainsKey(2) ? celdas[2] : "";
                            string cI = celdas.ContainsKey(9) ? celdas[9] : "";
                            if (cA == "" && cB == "" && cI == "")
                            {
                                vaciasConsecutivas++;
                                if (vaciasConsecutivas > 150) break;
                                continue;
                            }
                            vaciasConsecutivas = 0;
                        }

                        onRow(rn, celdas);
                    }
                }
            }
        }

        private string GetCol(Dictionary<int, string> c, int idx)
        {
            string v;
            return c.TryGetValue(idx, out v) ? v : string.Empty;
        }

        /// <summary>
        /// Previsualizacion 100% solo lectura de BASE CLIENTES 2026.xlsm contra dbo.CLIENTES.
        /// Genera token de un solo uso, hash SHA-256, expiracion y reporte CSV descargable sin credenciales.
        /// </summary>
        public EstadoPlanCargaClientes SimularCargaClientes(string rutaExcelOriginal, string rutaExcelLectura)
        {
            string sha256 = CalcularSha256Archivo(rutaExcelOriginal);
            bool headerValidado = false;

            var filasExcel = new List<Dictionary<int, string>>();
            LeerInicioStreaming(rutaExcelLectura, (rn, cols) =>
            {
                if (rn == 3)
                {
                    string hB = GetCol(cols, 2).ToUpperInvariant();
                    string hC = GetCol(cols, 3).ToUpperInvariant();
                    string hI = GetCol(cols, 9).ToUpperInvariant();
                    if (hB != "NOMBRE CLIENTE" || (!hI.Contains("CEDULA") && !hI.Contains("RUC")) || hC != "CATEGORIA")
                        throw new Exception("La hoja Inicio no coincide con la estructura de BASE CLIENTES 2026 (fila 3 debe tener NOMBRE CLIENTE, CATEGORIA y CEDULA/ RUC en col I).");
                    headerValidado = true;
                }
                else if (rn >= 4)
                {
                    cols[0] = rn.ToString(CultureInfo.InvariantCulture);
                    filasExcel.Add(cols);
                }
            });

            if (!headerValidado)
                throw new Exception("No se encontró la fila 3 de encabezados en la hoja Inicio.");

            // Cargar mapa actual de dbo.CLIENTES (solo lectura) y verificar canal MATRIZ
            var crmPorId = new Dictionary<string, List<ClienteCrmSnapshot>>(StringComparer.OrdinalIgnoreCase);
            var crmSinIdList = new List<ClienteCrmSnapshot>();
            int totalCrmSinId = 0;
            int? idCanalMatriz = null;

            string cs = ConfigurationManager.ConnectionStrings["DB_9AE444_facturacionAvConnectionString"].ConnectionString;
            using (var cn = new SqlConnection(cs))
            {
                cn.Open();
                using (var cmdCan = new SqlCommand("SELECT TOP 1 idCanal FROM dbo.GTCANAL WHERE UPPER(LTRIM(RTRIM(descripcion)))='MATRIZ' AND estado=1;", cn))
                {
                    object rCan = cmdCan.ExecuteScalar();
                    if (rCan != null && rCan != DBNull.Value) idCanalMatriz = Convert.ToInt32(rCan);
                }

                using (var cmd = new SqlCommand(@"
                    SELECT codCliente, numeroIdentificacion, nombreRazonSocial, estado, tipo_cliente, grupo,
                           representante, direccion, telefonoConvencional, correo, actividadContribuyente,
                           fechaDeclaracionSRI, fechaDeclaracionMun, categoriaComercial,
                           tarifaNomina, tarifaDevIva1, tarifaDevIva2, tarifaReporte, tarifaConta
                    FROM dbo.CLIENTES;", cn))
                using (var rd = cmd.ExecuteReader())
                {
                    while (rd.Read())
                    {
                        string idNorm = NormalizarIdentificacion(Convert.ToString(rd["numeroIdentificacion"]));
                        var snap = new ClienteCrmSnapshot
                        {
                            CodCliente = Convert.ToInt32(rd["codCliente"]),
                            IdRaw = Convert.ToString(rd["numeroIdentificacion"] ?? "").Trim(),
                            IdNorm = idNorm,
                            Nombre = Convert.ToString(rd["nombreRazonSocial"] ?? "").Trim(),
                            Estado = Convert.ToString(rd["estado"] ?? "").Trim(),
                            TipoCliente = Convert.ToString(rd["tipo_cliente"] ?? "").Trim(),
                            Grupo = Convert.ToString(rd["grupo"] ?? "").Trim(),
                            Representante = Convert.ToString(rd["representante"] ?? "").Trim(),
                            Direccion = Convert.ToString(rd["direccion"] ?? "").Trim(),
                            Telefono = Convert.ToString(rd["telefonoConvencional"] ?? "").Trim(),
                            Correo = Convert.ToString(rd["correo"] ?? "").Trim(),
                            Actividad = Convert.ToString(rd["actividadContribuyente"] ?? "").Trim(),
                            FechaDecSri = Convert.ToString(rd["fechaDeclaracionSRI"] ?? "").Trim(),
                            FechaDecMun = Convert.ToString(rd["fechaDeclaracionMun"] ?? "").Trim(),
                            CategoriaComercial = rd["categoriaComercial"] == DBNull.Value ? "" : Convert.ToString(rd["categoriaComercial"]).Trim(),
                            TarifaNomina = rd["tarifaNomina"] == DBNull.Value ? (decimal?)null : Convert.ToDecimal(rd["tarifaNomina"]),
                            TarifaDevIva1 = rd["tarifaDevIva1"] == DBNull.Value ? (decimal?)null : Convert.ToDecimal(rd["tarifaDevIva1"]),
                            TarifaDevIva2 = rd["tarifaDevIva2"] == DBNull.Value ? (decimal?)null : Convert.ToDecimal(rd["tarifaDevIva2"]),
                            TarifaReporte = rd["tarifaReporte"] == DBNull.Value ? (decimal?)null : Convert.ToDecimal(rd["tarifaReporte"]),
                            TarifaConta = rd["tarifaConta"] == DBNull.Value ? (decimal?)null : Convert.ToDecimal(rd["tarifaConta"])
                        };
                        if (idNorm == "") { totalCrmSinId++; crmSinIdList.Add(snap); continue; }
                        List<ClienteCrmSnapshot> lst;
                        if (!crmPorId.TryGetValue(idNorm, out lst))
                        {
                            lst = new List<ClienteCrmSnapshot>();
                            crmPorId[idNorm] = lst;
                        }
                        lst.Add(snap);
                    }
                }
            }

            // Contar frecuencias en Excel para detectar duplicados en el archivo
            var conteoExcelPorId = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            foreach (var f in filasExcel)
            {
                string cod = GetCol(f, 1);
                string nom = GetCol(f, 2);
                if (nom == "" || (cod.Equals("X", StringComparison.OrdinalIgnoreCase) && nom.Equals("X", StringComparison.OrdinalIgnoreCase)))
                    continue;
                string clasTmp;
                string motTmp;
                string idN = ValidarIdentificacionSimple(GetCol(f, 9), out clasTmp, out motTmp);
                if (clasTmp == "VALIDA" && idN != "") conteoExcelPorId[idN] = (conteoExcelPorId.ContainsKey(idN) ? conteoExcelPorId[idN] : 0) + 1;
            }

            var plan = new EstadoPlanCargaClientes
            {
                Token = Guid.NewGuid().ToString("N"),
                Sha256 = sha256,
                RutaExcel = rutaExcelOriginal,
                ExpiraUtc = DateTime.UtcNow.AddMinutes(15),
                EjecucionParcial = false,
                CanalMatrizExiste = idCanalMatriz.HasValue,
                IdCanalMatriz = idCanalMatriz
            };

            var operaciones = new List<OperacionClientePlan>();
            var csv = new StringBuilder();
            csv.AppendLine("Clasificacion,FilaExcel,CodExcel,Identificacion,CodCliente,Nombre,Campo,ValorCRM,ValorExcel,Observacion");
            var idsVistosExcel = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var excepcionesIdMultiple = new List<Tuple<int, string, string, string>>();

            foreach (var f in filasExcel)
            {
                int rn = Convert.ToInt32(f[0]);
                string cod = CortarCargaClientes(GetCol(f, 1), 30);
                string nom = CortarCargaClientes(GetCol(f, 2), 150);
                if (nom == "" || (cod.Equals("X", StringComparison.OrdinalIgnoreCase) && nom.Equals("X", StringComparison.OrdinalIgnoreCase)))
                    continue;

                plan.TotalLeidos++;
                string idRaw = GetCol(f, 9);
                string estadoRaw = GetCol(f, 8);
                string estadoSql;
                string motivoEstado;
                ClasificacionEstadoExcel clasEstado = ClasificarEstadoExcel(estadoRaw, out estadoSql, out motivoEstado);
                string clasId;
                string motivoId;
                string idN = ValidarIdentificacionSimple(idRaw, out clasId, out motivoId);
                string amRaw = GetCol(f, 39);
                bool tieneAm = amRaw != "";
                if (tieneAm) plan.TotalExcepcionesAm++;

                bool terceraSinGrupo = TieneMarcaSi(GetCol(f, 32)) && string.IsNullOrWhiteSpace(GetCol(f, 33));
                if (terceraSinGrupo) plan.TotalTerceraEdadSinGrupo++;

                string notaAm = tieneAm ? ("EXCEPCION_AM:" + amRaw.Replace(",", ";")) : "";

                if (clasId == "EXCEPCION_ID_MULTIPLE")
                {
                    plan.TotalIdMultiples++;
                    excepcionesIdMultiple.Add(Tuple.Create(rn, cod, nom, idRaw));
                    string obs = string.IsNullOrEmpty(notaAm) ? motivoId : (motivoId + " " + notaAm);
                    csv.AppendLine(CsvRow("EXCEPCION_ID_MULTIPLE", rn, cod, idRaw, "", nom, "numeroIdentificacion", "", idRaw, obs));
                    continue;
                }
                if (clasId != "VALIDA" || idN == "")
                {
                    if (clasEstado == ClasificacionEstadoExcel.Inactivo)
                    {
                        plan.TotalInactivosExcluidosSinId++;
                        string obsIn = string.IsNullOrEmpty(notaAm) ? "INACTIVO sin identificacion en Excel; excluido de insercion." : ("INACTIVO sin identificacion en Excel. " + notaAm);
                        csv.AppendLine(CsvRow("CLIENTE_INACTIVO_EXCLUIDO", rn, cod, idRaw, "", nom, "estado", "", estadoRaw, obsIn));
                        continue;
                    }
                    if (clasEstado == ClasificacionEstadoExcel.PendienteValidacion)
                    {
                        plan.TotalEstadoDesconocido++;
                        string obsUnk = string.IsNullOrEmpty(notaAm) ? motivoEstado : (motivoEstado + " " + notaAm);
                        csv.AppendLine(CsvRow("PENDIENTE_VALIDACION_ESTADO", rn, cod, idRaw, "", nom, "estado", "", estadoRaw, obsUnk));
                        continue;
                    }
                    plan.TotalSinId++;
                    csv.AppendLine(CsvRow("SIN_IDENTIFICACION", rn, cod, "", "", nom, "", "", "", notaAm));
                    continue;
                }
                if (conteoExcelPorId[idN] > 1)
                {
                    plan.TotalDuplicadosExcel++;
                    csv.AppendLine(CsvRow("DUPLICADO_EXCEL", rn, cod, idN, "", nom, "", "", "", notaAm));
                    continue;
                }

                idsVistosExcel.Add(idN);
                List<ClienteCrmSnapshot> matches;
                if (crmPorId.TryGetValue(idN, out matches))
                {
                    if (matches.Count > 1)
                    {
                        plan.TotalDuplicadosCrm++;
                        string cids = string.Join("|", matches.Select(m => m.CodCliente));
                        csv.AppendLine(CsvRow("DUPLICADO_CRM", rn, cod, idN, cids, nom, "", "", "", "Multiples registros en CRM; no se fusionan automaticamente. " + notaAm));
                        continue;
                    }

                    plan.TotalCoincidencias++;
                    ClienteCrmSnapshot cur = matches[0];
                    string estCrmNorm = (cur.Estado ?? "").Trim().ToUpperInvariant();
                    if (clasEstado == ClasificacionEstadoExcel.PendienteValidacion)
                    {
                        plan.TotalEstadoDesconocido++;
                        string obsPend = string.IsNullOrEmpty(estCrmNorm)
                            ? (motivoEstado + " No se modifica estado CRM.")
                            : (motivoEstado + " Diferencia informativa con CRM (estado actual: " + estCrmNorm + "); no se modifica estado CRM.");
                        csv.AppendLine(CsvRow("PENDIENTE_VALIDACION_ESTADO", rn, cod, idN, cur.CodCliente.ToString(), nom, "estado", estCrmNorm, estadoRaw, obsPend));
                        continue;
                    }
                    if (!string.Equals(estCrmNorm, estadoSql, StringComparison.OrdinalIgnoreCase))
                    {
                        plan.TotalDiferenciasEstadoCrm++;
                        csv.AppendLine(CsvRow("DIFERENCIA_ESTADO_CRM", rn, cod, idN, cur.CodCliente.ToString(), nom, "estado", estCrmNorm, estadoRaw, "Solo informativo; no se modifica estado de cliente existente."));
                    }
                    var op = ConstruirOperacionBase(rn, cod, cur.CodCliente, "UPDATE", idN, nom, f);
                    ValidarTarifasOperacion(op, rn, cod, idN, nom, f, csv, plan);
                    EvaluarDiferenciasUpdate(op, cur);
                    if (op.Cambios.Count > 0)
                    {
                        plan.TotalConCambios++;
                        operaciones.Add(op);
                        foreach (var cam in op.Cambios)
                            csv.AppendLine(CsvRow("UPDATE_PROPUESTO", rn, cod, idN, cur.CodCliente.ToString(), nom, cam.Campo, cam.ValorActual, cam.ValorNuevo, notaAm));
                    }
                    else if (tieneAm)
                    {
                        csv.AppendLine(CsvRow("EXCEPCION_AM", rn, cod, idN, cur.CodCliente.ToString(), nom, "AM", "", amRaw, "Requiere decision de negocio"));
                    }
                }
                else
                {
                    if (clasEstado == ClasificacionEstadoExcel.Inactivo)
                    {
                        plan.TotalInactivosExcluidosNuevo++;
                        string obsIn = string.IsNullOrEmpty(notaAm) ? motivoEstado : (motivoEstado + " " + notaAm);
                        csv.AppendLine(CsvRow("CLIENTE_INACTIVO_EXCLUIDO", rn, cod, idN, "", nom, "estado", "", estadoRaw, obsIn));
                        continue;
                    }
                    if (clasEstado == ClasificacionEstadoExcel.PendienteValidacion)
                    {
                        plan.TotalEstadoDesconocido++;
                        string obsUnk = string.IsNullOrEmpty(notaAm) ? motivoEstado : (motivoEstado + " " + notaAm);
                        csv.AppendLine(CsvRow("PENDIENTE_VALIDACION_ESTADO", rn, cod, idN, "", nom, "estado", "", estadoRaw, obsUnk));
                        continue;
                    }
                    plan.TotalNuevos++;
                    var op = ConstruirOperacionBase(rn, cod, 0, "INSERT", idN, nom, f);
                    ValidarTarifasOperacion(op, rn, cod, idN, nom, f, csv, plan);
                    operaciones.Add(op);
                    csv.AppendLine(CsvRow("CLIENTE_NUEVO", rn, cod, idN, "(NUEVO)", nom, "canal", "", idCanalMatriz.HasValue ? "MATRIZ" : "PENDIENTE_SCRIPT_MATRIZ", notaAm));
                }
            }

            // Clasificar exclusivos del CRM sin modificar ni eliminar registros.
            // Excluir de la clasificacion automatica de exclusivos a clientes posiblemente vinculados a una EXCEPCION_ID_MULTIPLE.
            var csvExclusivos = new StringBuilder();
            csvExclusivos.AppendLine("Clasificacion,CodCliente,NumeroIdentificacion,NombreRazonSocial,Estado,MotivoClasificacion,ObservacionesAuditoria");
            var candidatosExclusivos = new List<ClienteCrmSnapshot>(crmSinIdList);
            foreach (var kv in crmPorId)
            {
                if (!idsVistosExcel.Contains(kv.Key))
                    candidatosExclusivos.AddRange(kv.Value);
            }

            int exclusivosConfirmados = 0;
            int pendientesConciliacion = 0;
            foreach (var cli in candidatosExclusivos.OrderBy(x => x.CodCliente))
            {
                List<Tuple<int, string, string, string>> candidatos = BuscarExcepcionesIdMultiplePorFragmento(cli.IdNorm, excepcionesIdMultiple);
                if (candidatos.Count > 0)
                {
                    pendientesConciliacion++;
                    string motivoPend = candidatos.Count == 1
                        ? "Coincidencia unica candidata con identificacion multiple en Excel; excluido de exclusivos hasta confirmacion de negocio."
                        : ("Multiples coincidencias candidatas (" + candidatos.Count + ") con identificaciones multiples en Excel; excluido de exclusivos por ambiguedad hasta confirmacion de negocio.");
                    string detalleCand = string.Join(" | ", candidatos.Select(c => string.Format("Excel fila {0} COD={1} RAW='{2}'", c.Item1, c.Item2, c.Item4)));
                    csvExclusivos.AppendLine(CsvRow(
                        "PENDIENTE_CONCILIACION_IDENTIDAD",
                        cli.CodCliente,
                        cli.IdRaw,
                        cli.Nombre,
                        cli.Estado,
                        motivoPend,
                        detalleCand));
                }
                else
                {
                    exclusivosConfirmados++;
                    string motivoEx = string.IsNullOrEmpty(cli.IdNorm)
                        ? "Cliente sin identificacion valida en CRM y ausente en Excel Inicio."
                        : "Identificacion no encontrada entre los registros validos del Excel Inicio.";
                    csvExclusivos.AppendLine(CsvRow(
                        "EXCLUSIVO_CRM",
                        cli.CodCliente,
                        cli.IdRaw,
                        cli.Nombre,
                        cli.Estado,
                        motivoEx,
                        "Solo informativo. No se elimina ni modifica durante la importacion."));
                }
            }
            plan.TotalSoloEnCrm = exclusivosConfirmados;
            plan.TotalPendientesConciliacionId = pendientesConciliacion;

            string dirPlanes = Server.MapPath("~/temporales");
            if (!Directory.Exists(dirPlanes)) Directory.CreateDirectory(dirPlanes);
            plan.RutaPlanJson = Path.Combine(dirPlanes, "plan_" + plan.Token + ".json");
            plan.RutaCsvReporte = Path.Combine(dirPlanes, "reporte_" + plan.Token + ".csv");
            plan.RutaCsvExclusivos = Path.Combine(dirPlanes, "exclusivos_" + plan.Token + ".csv");

            var ser = new JavaScriptSerializer { MaxJsonLength = int.MaxValue };
            File.WriteAllText(plan.RutaPlanJson, ser.Serialize(operaciones), Encoding.UTF8);
            File.WriteAllText(plan.RutaCsvReporte, csv.ToString(), Encoding.UTF8);
            File.WriteAllText(plan.RutaCsvExclusivos, csvExclusivos.ToString(), Encoding.UTF8);

            Session[SessionKeyPlanCarga] = plan;
            return plan;
        }

        private OperacionClientePlan ConstruirOperacionBase(int rn, string cod, int codCli, string tipoOp, string idN, string nom, Dictionary<int, string> f)
        {
            string tipoTxt = GetCol(f, 7);
            bool soc = EsSociedadExcel(nom, tipoTxt, idN);
            string cat = GetCol(f, 3).ToUpperInvariant();
            if (cat != "A" && cat != "B" && cat != "C" && cat != "D") cat = "";

            var op = new OperacionClientePlan
            {
                Tipo = tipoOp,
                FilaExcel = rn,
                CodExcel = cod,
                CodCliente = codCli,
                NumeroIdentificacion = idN,
                TipoIdentificacion = TipoIdentificacionPorNumero(idN),
                NombreRazonSocial = nom,
                TipoCliente = soc ? "2" : "1",
                PersonaNatural = soc ? "N" : "S",
                Estado = EstadoExcel(GetCol(f, 8)),
                FechaDecSri = CortarCargaClientes(GetCol(f, 15), 5),
                FechaDecMun = CortarCargaClientes(GetCol(f, 16), 5),
                Grupo = CortarCargaClientes(GetCol(f, 17), 150),
                Representante = CortarCargaClientes(GetCol(f, 18), 150),
                Direccion = CortarCargaClientes(GetCol(f, 20), 500),
                Telefono = CortarCargaClientes(GetCol(f, 21), 50),
                Correo = CortarCargaClientes(GetCol(f, 22).Replace("\n", "/"), 150),
                Actividad = GetCol(f, 23),
                Discapacidad = TieneMarcaSi(GetCol(f, 31)) ? "SI" : "NO",
                TerceraEdad = TieneMarcaSi(GetCol(f, 32)) ? "SI" : "NO",
                TarifaNomina = null,
                TarifaDevIva1 = null,
                TarifaDevIva2 = null,
                TarifaReporte = null,
                TarifaConta = null,
                FechaIngreso = FechaExcel(GetCol(f, 42)),
                CategoriaComercial = cat,
                Cambios = new List<CambioCampoCliente>()
            };
            if (!soc) AsignarNombresNaturales(op, nom);
            return op;
        }

        private void ValidarTarifasOperacion(OperacionClientePlan op, int rn, string cod, string idN, string nom, Dictionary<int, string> f, StringBuilder csv, EstadoPlanCargaClientes plan)
        {
            op.TarifaNomina = LeerTarifaExcelConValidacion(rn, cod, idN, nom, "AH (tarifaNomina)", GetCol(f, 34), GetCol(f, 1034) == "N", csv, plan);
            op.TarifaDevIva1 = LeerTarifaExcelConValidacion(rn, cod, idN, nom, "AI (tarifaDevIva1)", GetCol(f, 35), GetCol(f, 1035) == "N", csv, plan);
            op.TarifaDevIva2 = LeerTarifaExcelConValidacion(rn, cod, idN, nom, "AJ (tarifaDevIva2)", GetCol(f, 36), GetCol(f, 1036) == "N", csv, plan);
            op.TarifaReporte = LeerTarifaExcelConValidacion(rn, cod, idN, nom, "AK (tarifaReporte)", GetCol(f, 37), GetCol(f, 1037) == "N", csv, plan);
            op.TarifaConta = LeerTarifaExcelConValidacion(rn, cod, idN, nom, "AL (tarifaConta)", GetCol(f, 38), GetCol(f, 1038) == "N", csv, plan);
        }

        private void EvaluarDiferenciasUpdate(OperacionClientePlan op, ClienteCrmSnapshot cur)
        {
            CompararTexto(op, "nombreRazonSocial", cur.Nombre, op.NombreRazonSocial);
            CompararTexto(op, "grupo", cur.Grupo, op.Grupo);
            CompararTexto(op, "representante", cur.Representante, op.Representante);
            CompararTexto(op, "direccion", cur.Direccion, op.Direccion);
            CompararTexto(op, "telefonoConvencional", cur.Telefono, op.Telefono);
            CompararTexto(op, "correo", cur.Correo, op.Correo);
            CompararTexto(op, "actividadContribuyente", cur.Actividad, op.Actividad);
            CompararTexto(op, "fechaDeclaracionSRI", cur.FechaDecSri, op.FechaDecSri);
            CompararTexto(op, "fechaDeclaracionMun", cur.FechaDecMun, op.FechaDecMun);
            CompararCategoriaComercial(op, cur.CategoriaComercial, op.CategoriaComercial);
            CompararTarifa(op, "tarifaNomina", cur.TarifaNomina, op.TarifaNomina);
            CompararTarifa(op, "tarifaDevIva1", cur.TarifaDevIva1, op.TarifaDevIva1);
            CompararTarifa(op, "tarifaDevIva2", cur.TarifaDevIva2, op.TarifaDevIva2);
            CompararTarifa(op, "tarifaReporte", cur.TarifaReporte, op.TarifaReporte);
            CompararTarifa(op, "tarifaConta", cur.TarifaConta, op.TarifaConta);
        }

        private void CompararTexto(OperacionClientePlan op, string campo, string actual, string nuevo)
        {
            // Regla obligatoria: si Excel viene vacio, NO sobrescribir datos existentes en CRM
            if (string.IsNullOrWhiteSpace(nuevo)) return;
            if (!string.Equals((actual ?? "").Trim(), nuevo.Trim(), StringComparison.OrdinalIgnoreCase))
                op.Cambios.Add(new CambioCampoCliente { Campo = campo, ValorActual = actual ?? "", ValorNuevo = nuevo.Trim() });
        }

        public static bool EsCategoriaComercialValida(string valor, out string normalizada)
        {
            normalizada = (valor ?? string.Empty).Trim().ToUpperInvariant();
            if (normalizada == "A" || normalizada == "B" || normalizada == "C" || normalizada == "D")
                return true;
            normalizada = string.Empty;
            return false;
        }

        private void CompararCategoriaComercial(OperacionClientePlan op, string actual, string nuevo)
        {
            // Solo actualizar si Excel trae una categoria valida (A, B, C, D), no vacia y diferente a la actual.
            string catNueva;
            if (!EsCategoriaComercialValida(nuevo, out catNueva)) return;
            string catActual = (actual ?? string.Empty).Trim().ToUpperInvariant();
            if (!string.Equals(catActual, catNueva, StringComparison.OrdinalIgnoreCase))
                op.Cambios.Add(new CambioCampoCliente { Campo = "categoriaComercial", ValorActual = catActual, ValorNuevo = catNueva });
        }

        private void CompararTarifa(OperacionClientePlan op, string campo, decimal? actual, decimal? nuevo)
        {
            // Regla obligatoria: tarifa vacia en Excel NO borra la tarifa historica en CRM
            if (!nuevo.HasValue) return;
            if (!actual.HasValue || actual.Value != nuevo.Value)
                op.Cambios.Add(new CambioCampoCliente { Campo = campo, ValorActual = actual.HasValue ? actual.Value.ToString("0.00", CultureInfo.InvariantCulture) : "", ValorNuevo = nuevo.Value.ToString("0.00", CultureInfo.InvariantCulture) });
        }

        private static readonly HashSet<string> EtiquetasDocumentoGenericas = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "PASAPORTE", "PASS", "PASSPORT", "RUC", "CEDULA", "CÉDULA", "CI", "IDENTIFICACION", "IDENTIFICACIÓN"
        };

        /// <summary>
        /// Busca TODAS las excepciones EXCEPCION_ID_MULTIPLE candidatas compatibles con un identificador CRM
        /// (sin detenerse en la primera, sin usar nombres y excluyendo etiquetas genericas de documento).
        /// Deduplica candidatos por (filaExcel, codExcel, valorOriginal).
        /// </summary>
        public static List<Tuple<int, string, string, string>> BuscarExcepcionesIdMultiplePorFragmento(string idNormCrm, List<Tuple<int, string, string, string>> excepciones)
        {
            var resultados = new List<Tuple<int, string, string, string>>();
            if (string.IsNullOrEmpty(idNormCrm) || idNormCrm.Length < 10 || excepciones == null || excepciones.Count == 0)
                return resultados;

            var vistos = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var ex in excepciones)
            {
                if (ex == null) continue;
                string raw = ex.Item4 ?? string.Empty;
                var tokens = Regex.Split(raw, @"[/\\;|:,\s]+")
                    .Select(t => Regex.Replace(t ?? string.Empty, @"[^0-9A-Za-z]", string.Empty).ToUpperInvariant())
                    .Where(t => t.Length >= 8 && !EtiquetasDocumentoGenericas.Contains(t))
                    .Distinct(StringComparer.OrdinalIgnoreCase)
                    .ToList();

                bool coincide = false;
                foreach (var tk in tokens)
                {
                    if (idNormCrm.StartsWith(tk, StringComparison.OrdinalIgnoreCase) || tk.StartsWith(idNormCrm, StringComparison.OrdinalIgnoreCase))
                    {
                        coincide = true;
                        break;
                    }
                }
                if (coincide)
                {
                    string clave = ex.Item1 + "|" + (ex.Item2 ?? "") + "|" + raw.Trim();
                    if (vistos.Add(clave))
                        resultados.Add(ex);
                }
            }
            return resultados;
        }

        /// <summary>
        /// Retorna el candidato unicamente cuando existe una coincidencia inequivoca (exactamente 1 candidato).
        /// Ante 0 o multiples candidatos retorna null; para conciliacion completa usar BuscarExcepcionesIdMultiplePorFragmento.
        /// </summary>
        public static Tuple<int, string, string, string> BuscarExcepcionIdMultiplePorFragmento(string idNormCrm, List<Tuple<int, string, string, string>> excepciones)
        {
            var candidatos = BuscarExcepcionesIdMultiplePorFragmento(idNormCrm, excepciones);
            return candidatos.Count == 1 ? candidatos[0] : null;
        }

        /// <summary>
        /// Proteccion contra CSV Formula Injection (D-03).
        /// Neutraliza valores que, tras espacios o controles iniciales, comiencen con =, +, -, @, TAB o CR.
        /// No introduce doble neutralizacion si ya inicia con apostrofe.
        /// </summary>
        public static string NeutralizarFormulaCsv(string valor)
        {
            string s = valor ?? string.Empty;
            if (s.Length == 0) return s;
            if (s[0] == '\'') return s;

            char c0 = s[0];
            if (c0 == '\t' || c0 == '\r' || c0 == '=' || c0 == '+' || c0 == '-' || c0 == '@')
                return "'" + s;

            int idx = 0;
            while (idx < s.Length && (s[idx] == ' ' || s[idx] == '\t' || s[idx] == '\r' || s[idx] == '\n' || char.IsControl(s[idx])))
                idx++;
            if (idx < s.Length)
            {
                char sig = s[idx];
                if (sig == '=' || sig == '+' || sig == '-' || sig == '@')
                    return "'" + s;
            }
            return s;
        }

        public static string CsvRow(params object[] cols)
        {
            return string.Join(",", cols.Select(c =>
            {
                string s = NeutralizarFormulaCsv(Convert.ToString(c ?? string.Empty));
                if (s.Contains(",") || s.Contains("\"") || s.Contains("\n") || s.Contains("\r"))
                    return "\"" + s.Replace("\"", "\"\"") + "\"";
                return s;
            }));
        }

        /// <summary>
        /// Valida autorizacion administrativa, contencion canonica dentro de ~/temporales, extension .csv y existencia.
        /// Entrega la ruta canonica exacta que debe usarse para leer el archivo (D-04).
        /// </summary>
        public static bool TryObtenerRutaReporteCsvSegura(bool esAdmin, string rutaReporte, string carpetaTemporales, out string rutaCanonicaValidada)
        {
            rutaCanonicaValidada = string.Empty;
            if (!esAdmin) return false;
            if (string.IsNullOrWhiteSpace(rutaReporte) || string.IsNullOrWhiteSpace(carpetaTemporales)) return false;
            try
            {
                string baseFull = Path.GetFullPath(carpetaTemporales).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar) + Path.DirectorySeparatorChar;
                string fileFull = Path.GetFullPath(rutaReporte);
                if (!fileFull.StartsWith(baseFull, StringComparison.OrdinalIgnoreCase)) return false;
                if (!string.Equals(Path.GetExtension(fileFull), ".csv", StringComparison.OrdinalIgnoreCase)) return false;
                if (!File.Exists(fileFull)) return false;
                rutaCanonicaValidada = fileFull;
                return true;
            }
            catch
            {
                rutaCanonicaValidada = string.Empty;
                return false;
            }
        }

        public static bool PuedeDescargarReporteCarga(bool esAdmin, string rutaReporte, string carpetaTemporales)
        {
            string canonica;
            return TryObtenerRutaReporteCsvSegura(esAdmin, rutaReporte, carpetaTemporales, out canonica);
        }

        /// <summary>
        /// Ejecucion controlada por lotes usando exclusivamente el plan validado previamente (token + SHA-256 + expiracion).
        /// Nunca ejecuta DELETE, TRUNCATE ni modifica GTCLIENTEPERIODSERV, ventas, pagos, cobranza o PRIORIDADVALOR.
        /// </summary>
        public ResultadoEjecucionLotes EjecutarCargaClientesPorLotes(string tokenConfirmado, int tamanoLote)
        {
            if (tamanoLote != 100 && tamanoLote != 250 && tamanoLote != 500)
                tamanoLote = 250;

            var plan = Session[SessionKeyPlanCarga] as EstadoPlanCargaClientes;
            if (plan == null || string.IsNullOrEmpty(tokenConfirmado) || !string.Equals(plan.Token, tokenConfirmado, StringComparison.Ordinal))
                throw new Exception("No existe una previsualización válida o el token ya fue utilizado.");
            if (plan.TokenConsumido)
                throw new Exception("El token de confirmación ya fue consumido. Genere una nueva previsualización.");
            if (plan.EjecucionParcial)
                throw new Exception("Una ejecución anterior quedó parcialmente completada. Genere una nueva previsualización antes de continuar.");
            if (DateTime.UtcNow > plan.ExpiraUtc)
                throw new Exception("La previsualización ha expirado (15 min). Vuelva a validar el archivo.");
            if (string.IsNullOrEmpty(plan.RutaExcel) || !File.Exists(plan.RutaExcel) || string.IsNullOrEmpty(plan.RutaPlanJson) || !File.Exists(plan.RutaPlanJson))
                throw new Exception("Los archivos temporales de la previsualización ya no existen.");

            // Verificar integridad del archivo respecto al previsualizado
            string hashActual = CalcularSha256Archivo(plan.RutaExcel);
            if (!string.Equals(hashActual, plan.Sha256, StringComparison.OrdinalIgnoreCase))
                throw new Exception("El archivo Excel fue modificado después de la previsualización. Operación cancelada.");

            // Reserva atomica de token y exclusión dentro del proceso (D-07).
            // Nota: no sustituye bloqueo distribuido en escenarios web garden o multi-servidor.
            string errorReserva;
            if (!TryReservarEjecucionToken(plan, tokenConfirmado, DateTime.UtcNow, out errorReserva))
                throw new Exception(errorReserva);

            var res = new ResultadoEjecucionLotes { LoteTamano = tamanoLote };
            var swTotal = Stopwatch.StartNew();
            try
            {
                var ser = new JavaScriptSerializer { MaxJsonLength = int.MaxValue };
                var ops = ser.Deserialize<List<OperacionClientePlan>>(File.ReadAllText(plan.RutaPlanJson, Encoding.UTF8)) ?? new List<OperacionClientePlan>();

                string cs = ConfigurationManager.ConnectionStrings["DB_9AE444_facturacionAvConnectionString"].ConnectionString;
                using (var cn = new SqlConnection(cs))
                {
                    cn.Open();
                    int? idCanalMatriz = null;
                    using (var cmdCan = new SqlCommand("SELECT TOP 1 idCanal FROM dbo.GTCANAL WHERE UPPER(LTRIM(RTRIM(descripcion)))='MATRIZ' AND estado=1;", cn))
                    {
                        object o = cmdCan.ExecuteScalar();
                        if (o != null && o != DBNull.Value) idCanalMatriz = Convert.ToInt32(o);
                    }

                    int numLote = 0;
                    for (int i = 0; i < ops.Count; i += tamanoLote)
                    {
                        numLote++;
                        var slice = ops.Skip(i).Take(tamanoLote).ToList();
                        var swLote = Stopwatch.StartNew();

                        using (var tx = cn.BeginTransaction(IsolationLevel.ReadCommitted))
                        {
                            try
                            {
                                foreach (var op in slice)
                                {
                                    if (op.Tipo == "UPDATE")
                                    {
                                        if (EjecutarUpdateClienteSeguro(cn, tx, op))
                                            res.Actualizados++;
                                    }
                                    else if (op.Tipo == "INSERT")
                                    {
                                        if (!idCanalMatriz.HasValue)
                                        {
                                            res.OmitidosSinMatriz++;
                                            if (res.Detalles.Count < 100)
                                                res.Detalles.Add("Fila " + op.FilaExcel + " (" + op.NumeroIdentificacion + "): cliente nuevo omitido porque falta el canal MATRIZ en GTCANAL.");
                                            continue;
                                        }
                                        EjecutarInsertClienteSeguro(cn, tx, op, idCanalMatriz.Value);
                                        res.Insertados++;
                                    }
                                }
                                tx.Commit();
                                res.LotesCompletados++;
                            }
                            catch
                            {
                                tx.Rollback();
                                plan.EjecucionParcial = true;
                                throw;
                            }
                        }

                        swLote.Stop();
                        res.TiemposPorLote.Add(string.Format("Lote {0} ({1} ops): {2} ms", numLote, slice.Count, swLote.ElapsedMilliseconds));
                    }
                }

                // Consumir token tras exito total y limpiar Excel/plan temporales
                Session.Remove(SessionKeyPlanCarga);
                LimpiarArchivoSeguro(plan.RutaExcel);
                LimpiarArchivoSeguro(plan.RutaPlanJson);
                swTotal.Stop();
                res.DuracionMs = swTotal.ElapsedMilliseconds;
                return res;
            }
            finally
            {
                // El token ya fue consumido atomicamente antes de ejecutar; se retira de Session siempre.
                Session.Remove(SessionKeyPlanCarga);
                LiberarEjecucionCargaEnProceso();
            }
        }

        public static SqlParameter CrearParametroDecimalTarifa(string nombre, decimal? valor)
        {
            var p = new SqlParameter(nombre, SqlDbType.Decimal)
            {
                Precision = 18,
                Scale = 2,
                Value = valor.HasValue ? (object)valor.Value : DBNull.Value
            };
            return p;
        }

        private bool EjecutarUpdateClienteSeguro(SqlConnection cn, SqlTransaction tx, OperacionClientePlan op)
        {
            if (op.Cambios == null || op.Cambios.Count == 0 || op.CodCliente <= 0) return false;
            var sets = new List<string>();
            using (var cmd = new SqlCommand { Connection = cn, Transaction = tx })
            {
                int idx = 0;
                foreach (var c in op.Cambios)
                {
                    string p = "@p" + (idx++);
                    switch (c.Campo)
                    {
                        case "nombreRazonSocial": sets.Add("nombreRazonSocial=" + p); cmd.Parameters.Add(p, SqlDbType.NVarChar, 150).Value = c.ValorNuevo; break;
                        case "grupo": sets.Add("grupo=" + p); cmd.Parameters.Add(p, SqlDbType.VarChar, 150).Value = c.ValorNuevo; break;
                        case "representante": sets.Add("representante=" + p); cmd.Parameters.Add(p, SqlDbType.VarChar, 150).Value = c.ValorNuevo; break;
                        case "direccion": sets.Add("direccion=" + p); cmd.Parameters.Add(p, SqlDbType.NVarChar, 500).Value = c.ValorNuevo; break;
                        case "telefonoConvencional": sets.Add("telefonoConvencional=" + p); cmd.Parameters.Add(p, SqlDbType.NVarChar, 50).Value = c.ValorNuevo; break;
                        case "correo": sets.Add("correo=" + p); cmd.Parameters.Add(p, SqlDbType.NVarChar, 150).Value = c.ValorNuevo; break;
                        case "actividadContribuyente": sets.Add("actividadContribuyente=" + p); cmd.Parameters.Add(p, SqlDbType.VarChar, -1).Value = c.ValorNuevo; break;
                        case "fechaDeclaracionSRI": sets.Add("fechaDeclaracionSRI=" + p); cmd.Parameters.Add(p, SqlDbType.VarChar, 5).Value = c.ValorNuevo; break;
                        case "fechaDeclaracionMun": sets.Add("fechaDeclaracionMun=" + p); cmd.Parameters.Add(p, SqlDbType.VarChar, 5).Value = c.ValorNuevo; break;
                        case "categoriaComercial":
                            string catUpd;
                            if (EsCategoriaComercialValida(c.ValorNuevo, out catUpd))
                            {
                                sets.Add("categoriaComercial=" + p);
                                cmd.Parameters.Add(p, SqlDbType.VarChar, 10).Value = catUpd;
                            }
                            break;
                        case "tarifaNomina": sets.Add("tarifaNomina=" + p); cmd.Parameters.Add(CrearParametroDecimalTarifa(p, decimal.Parse(c.ValorNuevo, CultureInfo.InvariantCulture))); break;
                        case "tarifaDevIva1": sets.Add("tarifaDevIva1=" + p); cmd.Parameters.Add(CrearParametroDecimalTarifa(p, decimal.Parse(c.ValorNuevo, CultureInfo.InvariantCulture))); break;
                        case "tarifaDevIva2": sets.Add("tarifaDevIva2=" + p); cmd.Parameters.Add(CrearParametroDecimalTarifa(p, decimal.Parse(c.ValorNuevo, CultureInfo.InvariantCulture))); break;
                        case "tarifaReporte": sets.Add("tarifaReporte=" + p); cmd.Parameters.Add(CrearParametroDecimalTarifa(p, decimal.Parse(c.ValorNuevo, CultureInfo.InvariantCulture))); break;
                        case "tarifaConta": sets.Add("tarifaConta=" + p); cmd.Parameters.Add(CrearParametroDecimalTarifa(p, decimal.Parse(c.ValorNuevo, CultureInfo.InvariantCulture))); break;
                    }
                }
                if (sets.Count == 0) return false;
                cmd.Parameters.Add("@codCli", SqlDbType.Int).Value = op.CodCliente;
                cmd.CommandText = "UPDATE dbo.CLIENTES SET " + string.Join(", ", sets) + " WHERE codCliente = @codCli;";
                return cmd.ExecuteNonQuery() > 0;
            }
        }

        private void EjecutarInsertClienteSeguro(SqlConnection cn, SqlTransaction tx, OperacionClientePlan op, int idCanalMatriz)
        {
            string clasId;
            string motivoId;
            string idValidado = ValidarIdentificacionSimple(op.NumeroIdentificacion, out clasId, out motivoId);
            if (clasId != "VALIDA" || string.IsNullOrEmpty(idValidado) || idValidado.Length > MaxLongitudNumeroIdentificacion)
                throw new InvalidOperationException("No se permite insertar una identificacion invalida, multiple o mayor a " + MaxLongitudNumeroIdentificacion + " caracteres (Fila " + op.FilaExcel + "): " + motivoId);
            if (!string.Equals((op.Estado ?? string.Empty).Trim(), "A", StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("No se permite insertar un cliente nuevo cuyo estado no sea ACTIVO (Fila " + op.FilaExcel + ").");

            using (var cmd = new SqlCommand(@"
                INSERT INTO dbo.CLIENTES (
                    nombreRazonSocial, tipoIdentificacion, numeroIdentificacion, tipo_cliente, personaNatural,
                    estado, canal, fechaIngreso, fechaDeclaracionSRI, fechaDeclaracionMun, grupo, representante,
                    direccion, telefonoConvencional, correo, actividadContribuyente, discapacidad, terceraEdad,
                    apellidoPaterno, apellidoMaterno, nombre1, nombre2,
                    tarifaNomina, tarifaDevIva1, tarifaDevIva2, tarifaReporte, tarifaConta, categoriaComercial
                ) VALUES (
                    @nom, @tId, @numId, @tCli, @nat,
                    @est, @canal, @fIng, @fSri, @fMun, @grp, @rep,
                    @dir, @tel, @cor, @act, @disc, @ter,
                    @apP, @apM, @n1, @n2,
                    @tNom, @tIva1, @tIva2, @tRep, @tCon, @cat
                );", cn, tx))
            {
                cmd.Parameters.Add("@nom", SqlDbType.NVarChar, 150).Value = op.NombreRazonSocial;
                cmd.Parameters.Add("@tId", SqlDbType.NVarChar, 2).Value = op.TipoIdentificacion;
                cmd.Parameters.Add("@numId", SqlDbType.NVarChar, MaxLongitudNumeroIdentificacion).Value = idValidado;
                cmd.Parameters.Add("@tCli", SqlDbType.NVarChar, 1).Value = op.TipoCliente;
                cmd.Parameters.Add("@nat", SqlDbType.VarChar, 50).Value = op.PersonaNatural;
                cmd.Parameters.Add("@est", SqlDbType.Char, 1).Value = op.Estado;
                cmd.Parameters.Add("@canal", SqlDbType.VarChar, 100).Value = idCanalMatriz.ToString(CultureInfo.InvariantCulture);
                cmd.Parameters.Add("@fIng", SqlDbType.Date).Value = (object)op.FechaIngreso ?? DateTime.Today;
                cmd.Parameters.Add("@fSri", SqlDbType.VarChar, 5).Value = string.IsNullOrEmpty(op.FechaDecSri) ? (object)DBNull.Value : op.FechaDecSri;
                cmd.Parameters.Add("@fMun", SqlDbType.VarChar, 5).Value = string.IsNullOrEmpty(op.FechaDecMun) ? (object)DBNull.Value : op.FechaDecMun;
                cmd.Parameters.Add("@grp", SqlDbType.VarChar, 150).Value = string.IsNullOrEmpty(op.Grupo) ? (object)DBNull.Value : op.Grupo;
                cmd.Parameters.Add("@rep", SqlDbType.VarChar, 150).Value = string.IsNullOrEmpty(op.Representante) ? (object)DBNull.Value : op.Representante;
                cmd.Parameters.Add("@dir", SqlDbType.NVarChar, 500).Value = string.IsNullOrEmpty(op.Direccion) ? (object)DBNull.Value : op.Direccion;
                cmd.Parameters.Add("@tel", SqlDbType.NVarChar, 50).Value = string.IsNullOrEmpty(op.Telefono) ? (object)DBNull.Value : op.Telefono;
                cmd.Parameters.Add("@cor", SqlDbType.NVarChar, 150).Value = string.IsNullOrEmpty(op.Correo) ? (object)DBNull.Value : op.Correo;
                cmd.Parameters.Add("@act", SqlDbType.VarChar, -1).Value = string.IsNullOrEmpty(op.Actividad) ? (object)DBNull.Value : op.Actividad;
                cmd.Parameters.Add("@disc", SqlDbType.VarChar, 50).Value = op.Discapacidad;
                cmd.Parameters.Add("@ter", SqlDbType.VarChar, 50).Value = op.TerceraEdad;
                cmd.Parameters.Add("@apP", SqlDbType.VarChar, 50).Value = (object)op.ApellidoPaterno ?? DBNull.Value;
                cmd.Parameters.Add("@apM", SqlDbType.VarChar, 50).Value = (object)op.ApellidoMaterno ?? DBNull.Value;
                cmd.Parameters.Add("@n1", SqlDbType.VarChar, 50).Value = (object)op.Nombre1 ?? DBNull.Value;
                cmd.Parameters.Add("@n2", SqlDbType.VarChar, 50).Value = (object)op.Nombre2 ?? DBNull.Value;
                cmd.Parameters.Add(CrearParametroDecimalTarifa("@tNom", op.TarifaNomina));
                cmd.Parameters.Add(CrearParametroDecimalTarifa("@tIva1", op.TarifaDevIva1));
                cmd.Parameters.Add(CrearParametroDecimalTarifa("@tIva2", op.TarifaDevIva2));
                cmd.Parameters.Add(CrearParametroDecimalTarifa("@tRep", op.TarifaReporte));
                cmd.Parameters.Add(CrearParametroDecimalTarifa("@tCon", op.TarifaConta));
                cmd.Parameters.Add("@cat", SqlDbType.VarChar, 10).Value = string.IsNullOrEmpty(op.CategoriaComercial) ? (object)DBNull.Value : op.CategoriaComercial;
                cmd.ExecuteNonQuery();
            }
        }

        static void LimpiarArchivoSeguro(string ruta)
        {
            try { if (!string.IsNullOrEmpty(ruta) && File.Exists(ruta)) File.Delete(ruta); } catch { }
        }

        void MensajeCargaClientesSwal(string icono, string titulo, string texto)
        {
            string js = string.Format("Swal.fire({{icon:'{0}',title:'{1}',text:'{2}'}});",
                HttpUtility.JavaScriptStringEncode(icono ?? "info"),
                HttpUtility.JavaScriptStringEncode(titulo ?? "Carga de clientes"),
                HttpUtility.JavaScriptStringEncode(texto ?? ""));
            ScriptManager.RegisterStartupScript(Page, GetType(), "swalCargaClientes", js, true);
        }

        protected void btnCargarClientesExcel_Click(object sender, EventArgs e)
        {
            // Paso 1: Validar y Previsualizar (100% solo lectura)
            Server.ScriptTimeout = 900;
            txtResultadoCargaClientes.Text = "";
            btnConfirmarCargaClientes.Visible = false;
            btnConfirmarReconstruccion2027.Visible = false;
            btnDescargarReporteCarga.Visible = false;
            btnDescargarExclusivosCarga.Visible = false;
            hfTokenCargaClientes.Value = "";
            hfTokenReconstruccion2027.Value = "";
            hfResumenReconstruccion2027.Value = "";
            Session[SessionKeyPlanReconstruccion2027] = null;

            if (!UsuarioAdminCargaClientes())
            {
                MensajeCargaClientesSwal("error", "Acceso denegado", "No tiene permisos para ejecutar la carga de clientes.");
                return;
            }
            if (!fuClientesExcel.HasFile)
            {
                MensajeCargaClientesSwal("warning", "Archivo requerido", "Seleccione el archivo Excel BASE CLIENTES 2026 (.xlsm o .xlsx).");
                return;
            }

            string extension = Path.GetExtension(fuClientesExcel.FileName).ToLowerInvariant();
            if (extension != ".xlsm" && extension != ".xlsx")
            {
                MensajeCargaClientesSwal("warning", "Formato no compatible", "Solo se permiten archivos OpenXML .xlsm o .xlsx.");
                return;
            }

            string carpeta = Server.MapPath("~/temporales");
            if (!Directory.Exists(carpeta)) Directory.CreateDirectory(carpeta);
            string ruta = Path.Combine(carpeta, "clientes_" + Guid.NewGuid().ToString("N") + extension);
            string rutaLectura = Path.Combine(carpeta, "clientes_limpio_" + Guid.NewGuid().ToString("N") + extension);

            try
            {
                fuClientesExcel.SaveAs(ruta);
                string errorPaquete;
                if (!ValidarPaqueteOpenXmlSeguro(ruta, out errorPaquete))
                {
                    LimpiarArchivoSeguro(ruta);
                    txtResultadoCargaClientes.Text = "Archivo rechazado: " + errorPaquete;
                    MensajeCargaClientesSwal("error", "Archivo inválido", errorPaquete);
                    return;
                }
                SanitizarExcelParaLectura(ruta, rutaLectura);
                EstadoPlanCargaClientes plan = SimularCargaClientes(ruta, rutaLectura);
                Clases.ResumenSimulacionSelectiva2027 sim2027;
                string resumen2027 = ValidarHojasYEstadoMigracion2027(rutaLectura, out sim2027);

                hfTokenCargaClientes.Value = plan.Token;
                btnDescargarReporteCarga.Visible = true;
                btnDescargarReporteCarga.Enabled = true;
                btnDescargarExclusivosCarga.Visible = true;
                btnDescargarExclusivosCarga.Enabled = true;
                btnConfirmarCargaClientes.Visible = (plan.TotalConCambios + plan.TotalNuevos) > 0;
                btnConfirmarCargaClientes.Enabled = btnConfirmarCargaClientes.Visible;

                var sb = new StringBuilder();
                sb.AppendLine("=== PREVISUALIZACION CONTROLADA (SIN ESCRITURA EN BD) ===");
                sb.AppendLine("Archivo SHA-256: " + plan.Sha256);
                sb.AppendLine("Registros leidos (Inicio): " + plan.TotalLeidos);
                sb.AppendLine("Coincidencias unicas en CRM: " + plan.TotalCoincidencias + " (con cambios autorizados: " + plan.TotalConCambios + ")");
                sb.AppendLine("Clientes nuevos elegibles (ACTIVO): " + plan.TotalNuevos + (plan.CanalMatrizExiste ? " (Canal: MATRIZ)" : " (ATENCION: falta ejecutar script 001 de canal MATRIZ)"));
                sb.AppendLine("Clientes nuevos INACTIVOS excluidos: " + plan.TotalInactivosExcluidosNuevo);
                sb.AppendLine("Sin identificacion INACTIVOS excluidos: " + plan.TotalInactivosExcluidosSinId);
                sb.AppendLine("Pendientes validacion de estado (bloqueados): " + plan.TotalEstadoDesconocido);
                sb.AppendLine("Diferencias de estado Excel vs CRM (solo informe): " + plan.TotalDiferenciasEstadoCrm);
                sb.AppendLine("Duplicados en Excel (omitidos): " + plan.TotalDuplicadosExcel);
                sb.AppendLine("Duplicados en CRM (omitidos): " + plan.TotalDuplicadosCrm);
                sb.AppendLine("Sin identificacion (omitidos): " + plan.TotalSinId);
                sb.AppendLine("Identificaciones multiples (excepcion): " + plan.TotalIdMultiples);
                sb.AppendLine("Excepciones AM (no importadas): " + plan.TotalExcepcionesAm);
                sb.AppendLine("Tarifas invalidas/ambiguas (omitidas): " + plan.TotalTarifasInvalidas);
                sb.AppendLine("Tercera edad sin grupo: " + plan.TotalTerceraEdadSinGrupo);
                sb.AppendLine("Pendientes conciliacion identidad (excluidos de exclusivos): " + plan.TotalPendientesConciliacionId);
                sb.AppendLine("Clientes exclusivos CRM (solo reporte, intactos): " + plan.TotalSoloEnCrm);
                sb.AppendLine("Nota: GTCLIENTEPERIODSERV y credenciales J..N NO se modifican en esta etapa.");
                sb.AppendLine(resumen2027);
                bool hayMantenimiento = sim2027 != null && sim2027.Mantenimiento != null && sim2027.Mantenimiento.HayRetiroPendiente;
                if (sim2027 != null && (sim2027.VentasHabilitadasCount > 0 || sim2027.VentasActualizarExistentesCount > 0 || sim2027.PagosHabilitadosCount > 0 || sim2027.PagosActualizarExistentesCount > 0 || sim2027.CredencialesInsertarFase1 > 0 || hayMantenimiento))
                {
                    var plan2027 = new EstadoPlanReconstruccion2027
                    {
                        Token = Guid.NewGuid().ToString("N"),
                        Sha256 = plan.Sha256,
                        ServidorDestino = sim2027.Servidor,
                        BaseDatosDestino = sim2027.BaseDatos,
                        ExpiraUtc = DateTime.UtcNow.AddMinutes(15),
                        Simulacion = sim2027
                    };
                    Session[SessionKeyPlanReconstruccion2027] = plan2027;
                    hfTokenReconstruccion2027.Value = plan2027.Token;
                    var ciEc = CultureInfo.GetCultureInfo("es-EC");
                    string avisoDestino = sim2027.EsBaseEnsayo
                        ? "Entorno: ENSAYO."
                        : "ADVERTENCIA: DESTINO NO ES ENSAYO.";
                    hfResumenReconstruccion2027.Value = string.Format(
                        ciEc,
                        "Destino: {0} | {1} ({2}) Hojas Excel: {3} | Clientes (cambios: {4}, nuevos: {5}) | Ventas nuevas: {6} (${7:N2}) | Actualizar YA_NO_340: {25} (exactas: {26}, pagos: {27} por ${28:N2}) | Pagos nuevos: {8} (${9:N2}) | Saldo esperado nuevas: ${10:N2} | Protegidas (60/61/68/69): {11} | Sin homologación: {12} | Pend. identidad: {13} | Credenciales J-M (nuevas: {14}, idénticas: {15}, conflictos: {16}, Col. N excluida: {17}) | Retiro prueba (simulación): vencidos={18}, no venc.={19}, flujos pend.={20}, flujos huérf.={21}, docs act. no prot.={22}, pagos no prot.={23}, cred. huérf.={24}.",
                        sim2027.Servidor, sim2027.BaseDatos, avisoDestino, sim2027.TotalHojasExcel,
                        plan.TotalConCambios, plan.TotalNuevos,
                        sim2027.VentasHabilitadasCount, sim2027.VentasHabilitadasTotal,
                        sim2027.PagosHabilitadosCount, sim2027.PagosHabilitadosMonto,
                        sim2027.VentasHabilitadasSaldo,
                        sim2027.VentasProtegidasCount, sim2027.VentasExcluidasSinMatchCount, sim2027.VentasPendienteIdentidadCount,
                        sim2027.CredencialesInsertarFase1, sim2027.CredencialesIdenticas, sim2027.CredencialesConflictos, sim2027.CredencialesExcluidasOtros,
                        sim2027.Mantenimiento != null ? sim2027.Mantenimiento.ServiciosVencidosCandidatosCierreLogico : 0,
                        sim2027.Mantenimiento != null ? sim2027.Mantenimiento.ServiciosNoVencidosSinDepsCandidatos : 0,
                        sim2027.Mantenimiento != null ? sim2027.Mantenimiento.FlujosPendientesNoProtegidosCount : 0,
                        sim2027.Mantenimiento != null ? sim2027.Mantenimiento.FlujosHuerfanosTotalCount : 0,
                        sim2027.Mantenimiento != null ? sim2027.Mantenimiento.DocsPreviosActivosNoProtegidosCount : 0,
                        sim2027.Mantenimiento != null ? sim2027.Mantenimiento.PagosPruebaNoProtegidosCount : 0,
                        sim2027.Mantenimiento != null ? sim2027.Mantenimiento.CredencialesHuerfanasCount : 0,
                        sim2027.VentasActualizarExistentesCount, sim2027.VentasYaExistenCorrectasCount,
                        sim2027.PagosActualizarExistentesCount, sim2027.PagosActualizarExistentesMonto);
                    btnConfirmarReconstruccion2027.Visible = true;
                    btnConfirmarReconstruccion2027.Enabled = true;
                }
                txtResultadoCargaClientes.Text = sb.ToString();

                MensajeCargaClientesSwal("info", "Previsualización lista", "Revise el resumen y descargue el reporte CSV antes de confirmar la importación controlada.");
            }
            catch (Exception ex)
            {
                LimpiarArchivoSeguro(ruta);
                txtResultadoCargaClientes.Text = "No se pudo validar el archivo." + Environment.NewLine + ex.Message;
                MensajeCargaClientesSwal("error", "Error de validación", ex.Message);
            }
            finally
            {
                LimpiarArchivoSeguro(rutaLectura);
            }
        }

        /// <summary>
        /// Valida via OpenXML (sin ejecutar VBA ni ActiveX) que el archivo .xlsm/.xlsx contenga las hojas requeridas
        /// para la migracion selectiva 2027 (Inicio, Venta, Pagos, Saldo) y reporta las guardas activas.
        /// </summary>
        public static string ValidarHojasYEstadoMigracion2027(string rutaExcel)
        {
            Clases.ResumenSimulacionSelectiva2027 simIgnorada;
            return ValidarHojasYEstadoMigracion2027(rutaExcel, out simIgnorada);
        }

        public static string ValidarHojasYEstadoMigracion2027(string rutaExcel, out Clases.ResumenSimulacionSelectiva2027 sim2027)
        {
            sim2027 = null;
            var requeridas = new[] { "Inicio", "Venta", "Pagos", "Saldo" };
            var encontradas = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            using (var doc = DocumentFormat.OpenXml.Packaging.SpreadsheetDocument.Open(rutaExcel, false))
            {
                if (doc.WorkbookPart != null && doc.WorkbookPart.Workbook != null && doc.WorkbookPart.Workbook.Sheets != null)
                {
                    foreach (var sh in doc.WorkbookPart.Workbook.Sheets.Elements<DocumentFormat.OpenXml.Spreadsheet.Sheet>())
                    {
                        if (sh != null && !string.IsNullOrWhiteSpace(sh.Name))
                            encontradas.Add(sh.Name.Value.Trim());
                    }
                }
            }
            var faltantes = requeridas.Where(h => !encontradas.Contains(h)).ToList();
            var sb = new StringBuilder();
            sb.AppendLine("=== CONTROL MIGRACION SELECTIVA 2027 (SOLO OPENXML, SIN MACROS VBA/ACTIVEX) ===");
            sb.AppendLine("Hojas requeridas (Inicio, Venta, Pagos, Saldo): " + (faltantes.Count == 0 ? "COMPLETAS (" + encontradas.Count + " hojas en libro)" : "FALTAN: " + string.Join(", ", faltantes)));
            sb.AppendLine("Motor ReconstruccionSelectiva2027Service — Modo escritura ventas/pagos/depuracion: " + (Clases.ReconstruccionSelectiva2027Service.ModoEscrituraHabilitado ? "HABILITADO" : "DESHABILITADO (solo simulacion; ejecucion UI requiere confirmacion expresa)"));
            sb.AppendLine("Servicios protegidos: " + string.Join(", ", Clases.ReconstruccionSelectiva2027Service.ServiciosProtegidos.OrderBy(x => x)) + " | sec protegida: " + Clases.ReconstruccionSelectiva2027Service.SecProtegidaUnica);
            sb.AppendLine("Candidatos depuracion (no ejecutados automaticamente): " + string.Join(", ", Clases.ReconstruccionSelectiva2027Service.CandidatosDepuracionConfirmados.OrderBy(x => x)));
            sb.AppendLine("Referencia segmentada 2027 (1.979 ventas / 160 pagos): 1.757 habilitadas ($48.548,39 | 124 pagos $2.478,85 | saldo $46.069,54) | 186 protegidas ($19.798,46 | 25 pagos $8.725,60) | 36 sin match ($23.612,83 | 11 pagos $2.913,63).");
            if (faltantes.Count == 0)
            {
                try
                {
                    string cs = ConfigurationManager.ConnectionStrings["DB_9AE444_facturacionAvConnectionString"].ConnectionString;
                    sim2027 = Clases.ReconstruccionSelectiva2027Service.SimularVentasYPagosDesdeExcel(rutaExcel, cs);
                    sb.AppendLine(sim2027.GenerarResumenTexto());
                }
                catch (Exception exSim)
                {
                    sb.AppendLine("Simulacion ventas/pagos 2027 omitida: " + exSim.Message);
                }
            }
            return sb.ToString();
        }

        private void ServirReporteCsvSeguro(string rutaReporte, string nombreDescarga)
        {
            if (!UsuarioAdminCargaClientes())
            {
                MensajeCargaClientesSwal("error", "Acceso denegado", "No tiene permisos para descargar reportes de carga.");
                return;
            }
            string carpeta = Server.MapPath("~/temporales");
            string rutaCanonica;
            if (!TryObtenerRutaReporteCsvSegura(true, rutaReporte, carpeta, out rutaCanonica))
            {
                MensajeCargaClientesSwal("warning", "Sin reporte", "Primero ejecute la validación y previsualización.");
                return;
            }
            byte[] bytes = File.ReadAllBytes(rutaCanonica);
            Response.Clear();
            Response.ContentType = "text/csv; charset=utf-8";
            Response.AddHeader("Content-Disposition", "attachment; filename=" + nombreDescarga);
            Response.BinaryWrite(Encoding.UTF8.GetPreamble());
            Response.BinaryWrite(bytes);
            Response.End();
        }

        protected void btnDescargarReporteCarga_Click(object sender, EventArgs e)
        {
            if (!UsuarioAdminCargaClientes())
            {
                MensajeCargaClientesSwal("error", "Acceso denegado", "No tiene permisos para descargar reportes de carga.");
                return;
            }
            var plan = Session[SessionKeyPlanCarga] as EstadoPlanCargaClientes;
            ServirReporteCsvSeguro(plan == null ? null : plan.RutaCsvReporte, "previsualizacion_clientes_2026.csv");
        }

        protected void btnDescargarExclusivosCarga_Click(object sender, EventArgs e)
        {
            if (!UsuarioAdminCargaClientes())
            {
                MensajeCargaClientesSwal("error", "Acceso denegado", "No tiene permisos para descargar reportes de carga.");
                return;
            }
            var plan = Session[SessionKeyPlanCarga] as EstadoPlanCargaClientes;
            ServirReporteCsvSeguro(plan == null ? null : plan.RutaCsvExclusivos, "ClientesExclusivosCRM_PendientesDepuracion.csv");
        }

        protected void btnConfirmarCargaClientes_Click(object sender, EventArgs e)
        {
            Server.ScriptTimeout = 900;
            if (!UsuarioAdminCargaClientes())
            {
                MensajeCargaClientesSwal("error", "Acceso denegado", "No tiene permisos para confirmar la importación.");
                return;
            }
            int tamLote = 250;
            int.TryParse(ddlTamanoLoteCarga.SelectedValue, out tamLote);

            try
            {
                ResultadoEjecucionLotes res = EjecutarCargaClientesPorLotes(hfTokenCargaClientes.Value, tamLote);
                btnConfirmarCargaClientes.Visible = false;
                hfTokenCargaClientes.Value = "";

                var sb = new StringBuilder();
                sb.AppendLine("=== IMPORTACION CONTROLADA COMPLETADA ===");
                sb.AppendLine("Tamaño de lote: " + res.LoteTamano + " | Lotes confirmados: " + res.LotesCompletados);
                sb.AppendLine("Clientes actualizados (conservando codCliente): " + res.Actualizados);
                sb.AppendLine("Clientes nuevos insertados (Canal MATRIZ): " + res.Insertados);
                sb.AppendLine("Clientes nuevos omitidos por falta de MATRIZ: " + res.OmitidosSinMatriz);
                sb.AppendLine("Duración total: " + res.DuracionMs + " ms");
                if (res.TiemposPorLote.Count > 0)
                {
                    sb.AppendLine("Tiempos por lote:");
                    foreach (var t in res.TiemposPorLote) sb.AppendLine("  - " + t);
                }
                if (res.Detalles.Count > 0)
                {
                    sb.AppendLine("Observaciones:");
                    foreach (var d in res.Detalles) sb.AppendLine("  - " + d);
                }
                txtResultadoCargaClientes.Text = sb.ToString();
                MensajeCargaClientesSwal("success", "Importación completada", string.Format("Actualizados: {0}, Insertados: {1}.", res.Actualizados, res.Insertados));
            }
            catch (Exception ex)
            {
                txtResultadoCargaClientes.Text += Environment.NewLine + "ERROR EN EJECUCION: " + ex.Message;
                MensajeCargaClientesSwal("error", "Error en importación", ex.Message);
            }
        }

        private const string SessionKeyPlanReconstruccion2027 = "PlanReconstruccionSelectiva2027";
        private static readonly object Reconstruccion2027Lock = new object();
        private static bool _reconstruccion2027EnCurso = false;
        private static readonly HashSet<string> _tokensReconstruccionConsumidos = new HashSet<string>(StringComparer.Ordinal);

        public sealed class EstadoPlanReconstruccion2027
        {
            public string Token { get; set; }
            public string Sha256 { get; set; }
            public string ServidorDestino { get; set; }
            public string BaseDatosDestino { get; set; }
            public DateTime ExpiraUtc { get; set; }
            public bool TokenConsumido { get; set; }
            public Clases.ResumenSimulacionSelectiva2027 Simulacion { get; set; }
        }

        public static bool TryReservarEjecucionReconstruccion2027(EstadoPlanReconstruccion2027 plan, string tokenConfirmado, DateTime ahoraUtc, out string error)
        {
            lock (Reconstruccion2027Lock)
            {
                if (_reconstruccion2027EnCurso)
                {
                    error = "Ya existe una reconstrucción 2027 en ejecución. Espere a que finalice.";
                    return false;
                }
                if (plan == null || plan.Simulacion == null || string.IsNullOrEmpty(tokenConfirmado) || !string.Equals(plan.Token, tokenConfirmado, StringComparison.Ordinal))
                {
                    error = "La sesión de simulación expiró o no existe una previsualización válida. Vuelva a validar el Excel.";
                    return false;
                }
                if (plan.TokenConsumido || _tokensReconstruccionConsumidos.Contains(plan.Token))
                {
                    error = "El token de confirmación ya fue utilizado (protección contra doble clic). Genere una nueva previsualización.";
                    return false;
                }
                if (ahoraUtc > plan.ExpiraUtc)
                {
                    error = "La simulación ha expirado (15 min). Vuelva a validar el archivo Excel.";
                    return false;
                }
                plan.TokenConsumido = true;
                _tokensReconstruccionConsumidos.Add(plan.Token);
                _reconstruccion2027EnCurso = true;
                error = string.Empty;
                return true;
            }
        }

        public static void LiberarEjecucionReconstruccion2027()
        {
            lock (Reconstruccion2027Lock)
            {
                _reconstruccion2027EnCurso = false;
            }
        }

        protected void btnConfirmarReconstruccion2027_Click(object sender, EventArgs e)
        {
            Server.ScriptTimeout = 900;
            if (!UsuarioAdminCargaClientes())
            {
                MensajeCargaClientesSwal("error", "Acceso denegado", "No tiene permisos para ejecutar la reconstrucción selectiva 2027.");
                return;
            }

            var plan = Session[SessionKeyPlanReconstruccion2027] as EstadoPlanReconstruccion2027;
            string token = hfTokenReconstruccion2027.Value;
            string errorReserva;
            if (!TryReservarEjecucionReconstruccion2027(plan, token, DateTime.UtcNow, out errorReserva))
            {
                MensajeCargaClientesSwal("warning", "Ejecución bloqueada", errorReserva);
                return;
            }

            try
            {
                string cs = ConfigurationManager.ConnectionStrings["DB_9AE444_facturacionAvConnectionString"].ConnectionString;
                using (var cnChk = new SqlConnection(cs))
                {
                    cnChk.Open();
                    Clases.ReconstruccionSelectiva2027Service.ValidarDestinoCoincideConSimulacion(
                        cnChk, null, plan.ServidorDestino, plan.BaseDatosDestino);
                }
                int usrId = 1;
                if (Session["idUser"] != null) int.TryParse(Session["idUser"].ToString(), out usrId);

                var res = Clases.ReconstruccionSelectiva2027Service.EjecutarLoteHabilitadoDesdeUiConfirmada(
                    plan.Simulacion, cs, usrId, true, token, plan.Sha256, "BASE CLIENTES 2026.xlsm", true);

                btnConfirmarReconstruccion2027.Visible = false;
                hfTokenReconstruccion2027.Value = "";
                hfResumenReconstruccion2027.Value = "";
                Session[SessionKeyPlanReconstruccion2027] = null;

                var ciEc = CultureInfo.GetCultureInfo("es-EC");
                var sb = new StringBuilder();
                sb.AppendLine("=== RECONSTRUCCION SELECTIVA 2027 COMPLETADA ===");
                sb.AppendLine("Base de datos verificada: " + res.BaseDatos);
                sb.AppendLine("Archivo SHA-256: " + plan.Sha256);
                sb.AppendLine(string.Format(ciEc, "Ventas insertadas (GTCLIENTESSERVICIOS): {0} | Total: ${1:N2}", res.VentasInsertadas, res.TotalVentasInsertadas));
                sb.AppendLine(string.Format(ciEc, "Ventas actualizadas YA_NO_340: {0} | Exactas reconocidas: {1} | Docs actualizados: {2} | Pagos actualizados: {3}",
                    res.VentasActualizadas, res.VentasYaExactasReconocidas, res.DocsActualizados, res.PagosActualizados));
                sb.AppendLine(string.Format(ciEc, "Documentos insertados (CobranzaDocumento): {0}", res.DocumentosInsertados));
                sb.AppendLine(string.Format(ciEc, "Pagos insertados (CobranzaPago): {0} | Total: ${1:N2}", res.PagosInsertados, res.TotalPagosInsertados));
                sb.AppendLine(string.Format(ciEc, "Saldo resultante del lote: ${0:N2}", res.SaldoResultanteDocumentos));
                sb.AppendLine("Omitidos por ya existir en CRM (idempotencia): " + res.OmitidosExistentes);
                sb.AppendLine("Omitidos por proteccion (60/61/68/69), sin homologacion o sin cliente: " + res.OmitidosProtegidosOSinMatch);
                sb.AppendLine(string.Format(ciEc, "Credenciales J-M (CLIENTEPASSWORD): insertadas={0} | omitidas/existentes={1} | excluidas={2} (sin valores expuestos).",
                    res.CredencialesInsertadas, res.CredencialesOmitidasExistentes, res.CredencialesExcluidas));
                sb.AppendLine(string.Format(ciEc,
                    "Retiro operativo de prueba (misma transaccion): servicios cerrados={0} | flujos pend. cerrados={1} | flujos huerf. elim.={2} | pagos prueba elim.={3} | docs prueba inact.={4} | cred. huerf. elim.={5} | tareas prueba elim.={6}.",
                    res.ServiciosCerradosLogicamente, res.FlujosPendientesCerrados, res.FlujosHuerfanosEliminados,
                    res.PagosPruebaEliminados, res.DocsPruebaInactivados, res.CredencialesHuerfanasEliminadas,
                    res.TareasPruebaEliminadas));
                sb.AppendLine(string.Format(ciEc, "Control de lotes: {0} | Estado: {1} | Verificacion post-lote: {2} ({3}).",
                    res.ControlLotesActivo ? ("Lote #" + res.IdLote + ", propiedades=" + res.RegistrosPropiedadRegistrados) : "DDL pendiente de ejecucion",
                    res.EstadoLote ?? "COMPLETADO",
                    res.VerificacionPostLoteOk ? "PASS" : "OBSERVADA",
                    res.ResumenVerificacionPostLote ?? "N/D"));
                sb.AppendLine("Integridad: transaccion confirmada, sin sobrepagos, GTPAGOSERVICIOS y sec 4392 intactos.");
                txtResultadoCargaClientes.Text = sb.ToString();

                MensajeCargaClientesSwal(
                    "success",
                    "Reconstrucción 2027 completada",
                    string.Format(ciEc, "Ventas: {0} | Pagos: {1} | Omitidos existentes: {2}.", res.VentasInsertadas, res.PagosInsertados, res.OmitidosExistentes));
            }
            catch (Exception ex)
            {
                txtResultadoCargaClientes.Text += Environment.NewLine + "ERROR RECONSTRUCCION 2027 (ROLLBACK APLICADO): " + ex.Message;
                MensajeCargaClientesSwal("error", "Error en reconstrucción 2027", ex.Message);
            }
            finally
            {
                LiberarEjecucionReconstruccion2027();
            }
        }
    }
}
