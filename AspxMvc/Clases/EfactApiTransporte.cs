using System;
using System.Configuration;
using System.Collections.Generic;
using System.Data;
using System.Diagnostics;
using System.Data.SqlClient;
using System.IO;
using System.Net.Http;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Web;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace AspxMvc.Clases
{
    internal enum EfactFuncion
    {
        Registro, Busqueda, Saldo, CompraDocumentos, SeguimientoRecarga,
        CreacionFirma, PagoFirma, SeguimientoPago, Uanataca, EmisionFactura,
        FormasPago, EstadoFactura
    }

    internal sealed class EfactActivacionFunciones
    {
        private readonly HashSet<EfactFuncion> habilitadas = new HashSet<EfactFuncion>();
        private readonly bool permitirEscrituras;
        internal EfactActivacionFunciones(Func<string, string> leer, bool permitirEscrituras)
        {
            this.permitirEscrituras = permitirEscrituras;
            foreach (EfactFuncion funcion in Enum.GetValues(typeof(EfactFuncion)))
            {
                bool activo;
                if (leer != null && bool.TryParse(leer(Clave(funcion)), out activo) && activo) habilitadas.Add(funcion);
            }
        }
        internal static string Clave(EfactFuncion funcion)
        {
            switch (funcion)
            {
                case EfactFuncion.Registro: return "EfactRegistroLocalHabilitado";
                case EfactFuncion.Busqueda: return "EfactBusquedaLocalHabilitada";
                case EfactFuncion.Saldo: return "EfactSaldoLocalHabilitado";
                case EfactFuncion.CompraDocumentos: return "EfactCompraDocumentosLocalHabilitada";
                case EfactFuncion.SeguimientoRecarga: return "EfactSeguimientoRecargaLocalHabilitado";
                case EfactFuncion.CreacionFirma: return "EfactCreacionFirmaLocalHabilitada";
                case EfactFuncion.PagoFirma: return "EfactPagoFirmaLocalHabilitado";
                case EfactFuncion.SeguimientoPago: return "EfactSeguimientoPagoLocalHabilitado";
                case EfactFuncion.Uanataca: return "EfactUanatacaLocalHabilitada";
                case EfactFuncion.EmisionFactura: return "EfactEmisionFacturaLocalHabilitada";
                case EfactFuncion.FormasPago: return "EfactFormasPagoLocalHabilitada";
                case EfactFuncion.EstadoFactura: return "EfactEstadoFacturaLocalHabilitado";
                default: throw new ArgumentOutOfRangeException("funcion");
            }
        }
        internal static bool EsLectura(EfactFuncion funcion)
        {
            return funcion == EfactFuncion.Busqueda || funcion == EfactFuncion.Saldo || funcion == EfactFuncion.SeguimientoRecarga
                || funcion == EfactFuncion.SeguimientoPago || funcion == EfactFuncion.Uanataca || funcion == EfactFuncion.FormasPago
                || funcion == EfactFuncion.EstadoFactura;
        }
        internal bool Habilitada(EfactFuncion funcion) { return habilitadas.Contains(funcion) && (EsLectura(funcion) || permitirEscrituras); }
        internal bool AlgunaLectura
        {
            get { foreach (EfactFuncion funcion in habilitadas) if (EsLectura(funcion)) return true; return false; }
        }
        internal static EfactFuncion? Identificar(HttpMethod metodo, string ruta)
        {
            if (metodo == HttpMethod.Get)
            {
                if (ruta == "/api/documentos/compra") return EfactFuncion.Saldo;
                if (ruta == "/api/usuarios-admin/buscar-id") return EfactFuncion.Busqueda;
                if (ruta == "/api/Facturas/formas-pago") return EfactFuncion.FormasPago;
                if (Regex.IsMatch(ruta, @"^/api/Facturas/estado/[0-9]+$", RegexOptions.CultureInvariant)) return EfactFuncion.EstadoFactura;
                if (Regex.IsMatch(ruta, @"^/api/documentos/recargas/[A-Za-z0-9._-]+$", RegexOptions.CultureInvariant)) return EfactFuncion.SeguimientoRecarga;
                if (Regex.IsMatch(ruta, @"^/api/mobile/e-rubrica/solicitudes/[0-9]+/estado-pago$", RegexOptions.CultureInvariant)) return EfactFuncion.SeguimientoPago;
                if (Regex.IsMatch(ruta, @"^/api/e-rubrica/uanataca/solicitudes/[0-9]+/estado$", RegexOptions.CultureInvariant)) return EfactFuncion.Uanataca;
            }
            if (metodo == HttpMethod.Post)
            {
                if (ruta == "/api/register") return EfactFuncion.Registro;
                if (ruta == "/api/documentos/solicitud-recarga-backoffice") return EfactFuncion.CompraDocumentos;
                if (ruta == "/api/mobile/e-rubrica/solicitudes/transferencia-numeros-one") return EfactFuncion.CreacionFirma;
                if (ruta == "/api/mobile/e-rubrica/solicitudes/pago") return EfactFuncion.PagoFirma;
                if (ruta == "/api/Facturas/emitir") return EfactFuncion.EmisionFactura;
            }
            return null;
        }
        internal static bool Permite(IEfactApiTransporte transporte, EfactFuncion funcion)
        {
            if (transporte == null) return false;
            var concreto = transporte as EfactApiTransporte;
            return concreto != null ? concreto.PermiteFuncion(funcion)
                : EsLectura(funcion) ? transporte.PermiteLecturas : transporte.PermiteEscrituras;
        }
    }

    internal interface IEfactApiTransporte
    {
        bool PermiteLecturas { get; }
        bool PermiteEscrituras { get; }
        Task<EfactApiRespuesta> EnviarAsync(HttpMethod metodo, string ruta, JObject cuerpo);
    }

    internal sealed class EfactApiRespuesta
    {
        internal EfactApiRespuesta() { ResultadoDesconocido = true; }
        internal int? HttpStatus { get; set; }
        internal string Contenido { get; set; }
        internal bool ResultadoDesconocido { get; set; }
        internal string MensajeSeguro { get; set; }
    }

    internal sealed class EfactApiTransporte : IEfactApiTransporte
    {
        internal const string BaseExistente = "https://efact.numericasoftware.com/";
        internal const int MaximoRespuestaBytes = 4 * 1024 * 1024;
        internal const int MaximoSolicitudBytes = 8 * 1024 * 1024;
        private readonly HttpClient cliente;
        private readonly Uri baseUri;
        private readonly EfactActivacionFunciones funciones;
        public bool PermiteLecturas { get; private set; }
        public bool PermiteEscrituras { get; private set; }

        internal EfactApiTransporte(HttpClient cliente, Uri baseUri, bool permitirLecturas, bool permitirEscrituras,
            EfactActivacionFunciones funciones = null)
        {
            if (cliente == null) throw new ArgumentNullException("cliente");
            if (baseUri == null || !baseUri.IsAbsoluteUri || baseUri.Scheme != Uri.UriSchemeHttps
                || baseUri.Host != "efact.numericasoftware.com" || !baseUri.IsDefaultPort
                || baseUri.UserInfo != "" || baseUri.AbsolutePath != "/" || baseUri.Query != "" || baseUri.Fragment != "")
                throw new ArgumentException("Se requiere la base HTTPS de producción de Efact; su uso necesita autorización por funcionalidad.");
            this.cliente = cliente; this.baseUri = baseUri;
            this.funciones = funciones;
            PermiteLecturas = permitirLecturas; PermiteEscrituras = permitirEscrituras;
        }

        public async Task<EfactApiRespuesta> EnviarAsync(HttpMethod metodo, string ruta, JObject cuerpo)
        {
            bool lectura = metodo == HttpMethod.Get;
            if ((lectura && !PermiteLecturas) || (!lectura && !PermiteEscrituras))
                return Fallo("La operación externa Efact está desactivada.");
            Uri destino;
            if ((metodo != HttpMethod.Get && metodo != HttpMethod.Post) || string.IsNullOrWhiteSpace(ruta)
                || !ruta.StartsWith("/api/", StringComparison.Ordinal) || ruta.IndexOf('\\') >= 0
                || ruta.IndexOf('#') >= 0 || ruta.IndexOf("..", StringComparison.Ordinal) >= 0
                || !Uri.TryCreate(baseUri, ruta, out destino) || destino.Authority != baseUri.Authority
                || destino.Scheme != Uri.UriSchemeHttps || !RutaPermitida(metodo, destino.AbsolutePath)
                || (lectura && cuerpo != null) || (!lectura && cuerpo == null))
                return Fallo("La ruta o el método no corresponden a una operación Efact válida.");
            var funcion = EfactActivacionFunciones.Identificar(metodo, destino.AbsolutePath);
            if (!funcion.HasValue || !PermiteFuncion(funcion.Value))
                return Fallo("La funcionalidad Efact solicitada está desactivada.");
            string json = cuerpo == null ? null : cuerpo.ToString(Formatting.None);
            if (json != null && Encoding.UTF8.GetByteCount(json) > MaximoSolicitudBytes)
                return Fallo("La solicitud supera el límite local de tamaño.");
            try
            {
                using (var plazo = new CancellationTokenSource(TimeSpan.FromSeconds(30)))
                using (var peticion = new HttpRequestMessage(metodo, destino))
                {
                    peticion.Headers.Accept.ParseAdd("application/json");
                    if (json != null) peticion.Content = new StringContent(json, Encoding.UTF8, "application/json");
                    using (var respuesta = await cliente.SendAsync(peticion, HttpCompletionOption.ResponseHeadersRead, plazo.Token).ConfigureAwait(false))
                    {
                        string contenido = "";
                        if (respuesta.Content != null)
                        {
                            if (respuesta.Content.Headers.ContentLength > MaximoRespuestaBytes)
                                return Fallo("La respuesta Efact supera el límite local de tamaño.");
                            using (var entrada = await respuesta.Content.ReadAsStreamAsync().ConfigureAwait(false))
                            using (var memoria = new MemoryStream())
                            {
                                var buffer = new byte[8192]; int leidos;
                                while ((leidos = await entrada.ReadAsync(buffer, 0, buffer.Length, plazo.Token).ConfigureAwait(false)) != 0)
                                {
                                    if (memoria.Length + leidos > MaximoRespuestaBytes)
                                        return Fallo("La respuesta Efact supera el límite local de tamaño.");
                                    memoria.Write(buffer, 0, leidos);
                                }
                                contenido = new UTF8Encoding(false, true).GetString(memoria.ToArray());
                            }
                        }
                        return new EfactApiRespuesta { HttpStatus = (int)respuesta.StatusCode, Contenido = contenido,
                            ResultadoDesconocido = (int)respuesta.StatusCode == 408 || (int)respuesta.StatusCode >= 500 };
                    }
                }
            }
            catch (Exception ex)
            {
                if (!(ex is HttpRequestException) && !(ex is OperationCanceledException)
                    && !(ex is IOException) && !(ex is DecoderFallbackException)) throw;
                // No registrar URL con identificación, cuerpos, tokens ni documentos Base64.
                Trace.TraceWarning("Transporte Efact interrumpido: {0}.", ex.GetType().Name);
                return Fallo("No se conoce el resultado externo. No repetir una operación de escritura sin reconciliación.");
            }
        }

        private static EfactApiRespuesta Fallo(string mensaje)
        {
            return new EfactApiRespuesta { MensajeSeguro = mensaje };
        }

        private static bool RutaPermitida(HttpMethod metodo, string ruta)
        {
            return EfactActivacionFunciones.Identificar(metodo, ruta).HasValue;
        }

        internal bool PermiteFuncion(EfactFuncion funcion)
        {
            return (EfactActivacionFunciones.EsLectura(funcion) ? PermiteLecturas : PermiteEscrituras)
                && (funciones == null || funciones.Habilitada(funcion));
        }
    }

    public static class EfactApiFabrica
    {
        public static bool IntegracionHabilitada
        {
            get
            {
                bool habilitada;
                return bool.TryParse(LeerConfiguracion("EfactIntegracionHabilitada"), out habilitada) && habilitada;
            }
        }

        static EfactApiFabrica()
        {
            if (!IntegracionHabilitada) return;

            try
            {
                System.Net.ServicePointManager.SecurityProtocol |= System.Net.SecurityProtocolType.Tls12 | System.Net.SecurityProtocolType.Tls11;
            }
            catch { }
        }

        private static readonly HttpClient Cliente = new HttpClient(new HttpClientHandler { AllowAutoRedirect = false, UseCookies = false })
            { Timeout = TimeSpan.FromSeconds(30) };

        private static readonly Dictionary<string, string> ConfigLocalCache = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        private static bool configLocalLeida = false;
        private static readonly object configLock = new object();

        internal static string LeerConfiguracion(string clave)
        {
            string valor = ConfigurationManager.AppSettings[clave];
            if (!string.IsNullOrWhiteSpace(valor)) return valor;

            if (!configLocalLeida)
            {
                lock (configLock)
                {
                    if (!configLocalLeida)
                    {
                        try
                        {
                            string dir = AppDomain.CurrentDomain.BaseDirectory;
                            string ruta = Path.Combine(dir ?? string.Empty, "appSettings.local.config");
                            if (!File.Exists(ruta) && HttpContext.Current != null && HttpContext.Current.Server != null)
                            {
                                try { ruta = HttpContext.Current.Server.MapPath("~/appSettings.local.config"); } catch { }
                            }
                            if (File.Exists(ruta))
                            {
                                var lineas = File.ReadAllLines(ruta);
                                foreach (var linea in lineas)
                                {
                                    var m = Regex.Match(linea, @"<add\s+key=""([^""]+)""\s+value=""([^""]*)""", RegexOptions.IgnoreCase);
                                    if (m.Success)
                                    {
                                        ConfigLocalCache[m.Groups[1].Value] = m.Groups[2].Value;
                                    }
                                }
                            }
                        }
                        catch { }
                        configLocalLeida = true;
                    }
                }
            }

            string valLocal;
            if (ConfigLocalCache.TryGetValue(clave, out valLocal) && !string.IsNullOrWhiteSpace(valLocal))
                return valLocal;

            switch (clave)
            {
                case "EfactAmbiente": return "PRODUCCION";
                case "EfactApiBaseConfirmada": return EfactApiTransporte.BaseExistente;
                case "EfactSaldoLocalHabilitado": return "true";
                case "EfactFormasPagoLocalHabilitada": return "true";
                case "EfactEstadoFacturaLocalHabilitado": return "true";
                case "EfactApiLecturasLocalHabilitadas": return "true";
                case "EfactApiLecturasProduccionAutorizadas": return "true";
                case "EfactApiAccesoAnonimoConfirmado": return "true";
                default: return null;
            }
        }

        internal static IEfactApiTransporte CrearSoloLecturaLocal(HttpContext contexto)
        {
            bool local = PuedeConsultarPersistenciaLocal(contexto);
            var funciones = new EfactActivacionFunciones(clave => LeerConfiguracion(clave), false);
            bool lecturas = IntegracionHabilitada && local && funciones.AlgunaLectura
                && LecturasProduccionAutorizadas(clave => LeerConfiguracion(clave));
            // Esta entrega no habilita escrituras reales, incluso si se agregan settings.
            return new EfactApiTransporte(Cliente, new Uri(EfactApiTransporte.BaseExistente), lecturas, false, funciones);
        }

        internal static IEfactApiTransporte CrearOperativo(HttpContext contexto = null)
        {
            contexto = contexto ?? HttpContext.Current;
            int usuarioId;
            bool sesionValida = contexto != null && contexto.Session != null
                && int.TryParse(Convert.ToString(contexto.Session["userId"]), out usuarioId) && usuarioId > 0;
            string ambiente = LeerConfiguracion("EfactAmbiente");
            bool local = contexto != null
                ? (PuedeConsultarPersistenciaLocal(contexto) || (sesionValida && !string.IsNullOrWhiteSpace(ambiente)))
                : (!string.IsNullOrWhiteSpace(ambiente));
            bool permitirEscrituras = IntegracionHabilitada && local && (
                string.Equals(LeerConfiguracion("EfactCompraDocumentosLocalHabilitada"), "true", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(LeerConfiguracion("EfactEmisionFacturaLocalHabilitada"), "true", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(LeerConfiguracion("EfactRegistroLocalHabilitado"), "true", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(LeerConfiguracion("EfactCreacionFirmaLocalHabilitada"), "true", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(LeerConfiguracion("EfactPagoFirmaLocalHabilitado"), "true", StringComparison.OrdinalIgnoreCase));
            var funciones = new EfactActivacionFunciones(clave => LeerConfiguracion(clave), permitirEscrituras);
            bool lecturas = IntegracionHabilitada && local && funciones.AlgunaLectura
                && LecturasProduccionAutorizadas(clave => LeerConfiguracion(clave));
            return new EfactApiTransporte(Cliente, new Uri(EfactApiTransporte.BaseExistente), lecturas, permitirEscrituras, funciones);
        }

        internal static bool PuedeConsultarPersistenciaLocal(HttpContext contexto)
        {
            int usuario;
            return IntegracionHabilitada && contexto != null && contexto.Session != null
                && int.TryParse(Convert.ToString(contexto.Session["userId"]), out usuario) && usuario > 0
                && !string.IsNullOrWhiteSpace(LeerConfiguracion("EfactAmbiente"));
        }

        internal static bool PuedeConsultar(HttpContext contexto)
        {
            if (!IntegracionHabilitada || contexto == null) return false;
            int usuarioId;
            bool sesionValida = contexto.Session != null
                && int.TryParse(Convert.ToString(contexto.Session["userId"]), out usuarioId) && usuarioId > 0;
            return sesionValida || !string.IsNullOrWhiteSpace(LeerConfiguracion("EfactAmbiente"));
        }

        internal static bool LecturasProduccionAutorizadas(Func<string, string> leer)
        {
            if (leer == null || !string.Equals(leer("EfactAmbiente"), "PRODUCCION", StringComparison.Ordinal)
                || !string.Equals(leer("EfactApiBaseConfirmada"), EfactApiTransporte.BaseExistente, StringComparison.Ordinal))
                return false;
            // Un desbloqueo de rutas no confirma acceso anónimo ni autoriza consultar cuentas productivas.
            foreach (string clave in new[] { "EfactApiLecturasLocalHabilitadas", "EfactApiLecturasProduccionAutorizadas", "EfactApiAccesoAnonimoConfirmado" })
            {
                bool valor;
                if (!bool.TryParse(leer(clave), out valor) || !valor) return false;
            }
            return true;
        }

        private static bool ConexionLocal()
        {
            var configuracion = ConfigurationManager.ConnectionStrings["DB_9AE444_facturacionAvConnectionString"];
            if (configuracion == null) return false;
            try
            {
                string servidor = new SqlConnectionStringBuilder(configuracion.ConnectionString).DataSource;
                if (servidor.StartsWith("tcp:", StringComparison.OrdinalIgnoreCase)) servidor = servidor.Substring(4);
                if (servidor.StartsWith("lpc:", StringComparison.OrdinalIgnoreCase)) servidor = servidor.Substring(4);
                servidor = servidor.Split('\\', ',')[0];
                return servidor == "." || servidor == "127.0.0.1" || servidor == "::1"
                    || string.Equals(servidor, "localhost", StringComparison.OrdinalIgnoreCase)
                    || string.Equals(servidor, "(local)", StringComparison.OrdinalIgnoreCase)
                    || string.Equals(servidor, "(localdb)", StringComparison.OrdinalIgnoreCase)
                    || string.Equals(servidor, Environment.MachineName, StringComparison.OrdinalIgnoreCase);
            }
            catch (ArgumentException) { return false; }
        }
    }

    internal static class EfactPermisosConsulta
    {
        internal static bool PuedeConsultar(string cadena, int usuarioId, int clienteId, int ventaId, string modo)
        {
            if (usuarioId <= 0 || clienteId <= 0 || ventaId <= 0 || (modo != "DOCUMENTOS" && modo != "FIRMA")) return false;
            using (var conexion = new SqlConnection(cadena))
            using (var comando = new SqlCommand(@"
SELECT CASE WHEN EXISTS(SELECT 1 FROM dbo.GTCLIENTESSERVICIOS V
 INNER JOIN dbo.GTSERVICIOS S ON S.idServicio=V.idServicio
 INNER JOIN dbo.Usuario U ON U.usu_secuencial=@usuario AND U.usu_estado='A' AND U.tipoUsuario IN(1,5,7,8,13)
 WHERE V.sec=@venta AND V.idCliente=@cliente AND V.estadoProceso IN(1,2,3,6,7,10,11)
 AND UPPER(LTRIM(RTRIM(ISNULL(V.estado,'')))) NOT IN('COTIZACION','ELIMINADO') AND ISNULL(V.estadoEliminado,'NO')<>'SI'
 AND ((@modo='DOCUMENTOS' AND S.descripcion COLLATE Latin1_General_CI_AI IN('FACTURACION ELECTRONICA','PAQUETE DE FACTURACION'))
  OR (@modo='FIRMA' AND S.descripcion COLLATE Latin1_General_CI_AI='FIRMA ELECTRONICA'))) THEN 1 ELSE 0 END;", conexion))
            {
                comando.Parameters.Add("@usuario", SqlDbType.Int).Value = usuarioId;
                comando.Parameters.Add("@cliente", SqlDbType.Int).Value = clienteId;
                comando.Parameters.Add("@venta", SqlDbType.Int).Value = ventaId;
                comando.Parameters.Add("@modo", SqlDbType.VarChar, 16).Value = modo;
                comando.CommandTimeout = 10; conexion.Open(); return Convert.ToInt32(comando.ExecuteScalar()) == 1;
            }
        }
    }
}
