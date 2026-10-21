using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Threading.Tasks;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace AspxMvc.Clases
{
    internal sealed class EfactFirmaPreparacion
    {
        internal bool Preparada { get; set; }
        internal bool ListaParaEnviar { get { return false; } }
        internal JObject Cuerpo { get; set; }
        internal string Ruta { get; set; }
        internal EfactOperacionSolicitud Operacion { get; set; }
        internal string Mensaje { get; set; }
    }

    internal sealed class EfactFirmaEstadoResultado
    {
        internal bool Disponible { get; set; }
        internal long? SolicitudId { get; set; }
        internal long? IdUsuario { get; set; }
        internal long? IdReporte { get; set; }
        internal int? HttpStatus { get; set; }
        internal string Estado { get; set; }
        internal bool? PagoAprobado { get; set; }
        internal string EstadoBackOffice { get; set; }
        internal string ProviderStatus { get; set; }
        internal string ProviderStatusText { get; set; }
        internal bool? Created { get; set; }
        internal string FechaSolicitud { get; set; }
        internal string FechaPago { get; set; }
        internal string Mensaje { get; set; }
        internal EfactEvidenciaResultado Evidencia { get; set; }
    }

    internal sealed class EfactFirmaService
    {
        internal const string RutaSolicitud = "/api/mobile/e-rubrica/solicitudes/transferencia-numeros-one";
        internal const string RutaPago = "/api/mobile/e-rubrica/solicitudes/pago";
        private readonly IEfactApiTransporte transporte;
        private readonly IEfactOperacionRepositorio repositorio;
        private static readonly HashSet<string> Campos = new HashSet<string>(StringComparer.Ordinal)
        {
            "solFormatoFirma", "solVigencia", "solTipoPersona", "solTipoIdentificacion", "solIdentificacion", "solCodigoDactilar",
            "solTieneRuc", "solNroRuc", "solNombres", "solPrimerApellido", "solSegundoApellido", "solFechaNacimiento", "solSexo",
            "solNacionalidad", "solTelefono1", "solTelefono2", "solCorreo1", "solCorreo2", "solProvincia", "solCanton", "solDireccion",
            "solCompanyName", "solDepartment", "solPosition", "solReason", "solIdentificationTypeManager", "solIdentificationManager",
            "solNamesManager", "solLastNameManager", "cedulaFrontalBase64", "cedulaPosteriorBase64", "selfieCedulaBase64",
            "videoAceptacionBase64", "rucFileBase64", "nombramientoBase64", "constitucionBase64", "cedulaRepresentanteBase64",
            "autorizacionBase64", "aceptacionNombramientoBase64", "archivoAdicionalBase64"
        };

        internal EfactFirmaService(IEfactApiTransporte transporte) : this(transporte, null) { }
        internal EfactFirmaService(IEfactApiTransporte transporte, IEfactOperacionRepositorio repositorio)
        {
            this.transporte = transporte; this.repositorio = repositorio;
        }

        internal static EfactFirmaPreparacion PrepararSolicitud(JObject datos)
        {
            if (datos == null) return PreparacionError("Faltan los datos de la solicitud de firma.");
            var cuerpo = new JObject(); long longitud = 0;
            foreach (var campo in datos.Properties())
            {
                if (!Campos.Contains(campo.Name)) return PreparacionError("La solicitud contiene un campo ajeno al contrato de firma disponible.");
                JToken valor = campo.Value;
                if (valor == null || (valor.Type != JTokenType.String && valor.Type != JTokenType.Integer
                    && valor.Type != JTokenType.Boolean && valor.Type != JTokenType.Float && valor.Type != JTokenType.Null))
                    return PreparacionError("La solicitud contiene un campo con estructura no documentada.");
                if (campo.Name.EndsWith("Base64", StringComparison.Ordinal) && valor.Type != JTokenType.Null)
                {
                    string strVal = valor.Type == JTokenType.String ? (string)valor : null;
                    if (!string.IsNullOrEmpty(strVal) && !Base64Documento(strVal))
                        return PreparacionError("Un documento no tiene Base64 válido o supera la cota defensiva local.");
                }
                if (valor.Type == JTokenType.String)
                {
                    longitud += ((string)valor).Length;
                    if (longitud > 70 * 1024 * 1024) return PreparacionError("Los datos superan la cota defensiva local de preparación.");
                }
                cuerpo[campo.Name] = valor.DeepClone();
            }
            // No completar datos personales, representación ni documentos faltantes mediante suposiciones.
            return new EfactFirmaPreparacion { Preparada = true, Cuerpo = cuerpo,
                Mensaje = "JSON preparado sin inventar campos. Envío bloqueado: faltan tipos y catálogos, obligatoriedad por solicitante y formatos/tamaños documentales confirmados." };
        }

        internal Task<EfactOperacionResultado> CrearSolicitudAsync(EfactOperacionSolicitud operacion, JObject datos)
        {
            var preparada = PrepararSolicitud(operacion, datos);
            // La ruta está documentada; la matriz de campos y documentos aún no permite autorizar un POST seguro.
            return Task.FromResult(Bloqueada(preparada.Mensaje));
        }

        internal static EfactFirmaPreparacion PrepararSolicitud(EfactOperacionSolicitud operacion, JObject datos)
        {
            var preparada = PrepararSolicitud(datos);
            if (!preparada.Preparada) return preparada;
            operacion = EfactOperacionValidacion.Copiar(operacion);
            try { EfactOperacionValidacion.Solicitud(operacion); }
            catch (InvalidOperationException) { return PreparacionError("Falta una operación de firma con identidad y referencias locales válidas."); }
            if (operacion.Tipo != "FIRMA_SOLICITUD" || !string.Equals(operacion.HuellaSolicitud,
                EfactOperacionValidacion.Huella(preparada.Cuerpo), StringComparison.OrdinalIgnoreCase))
                return PreparacionError("La operación local no corresponde al JSON de la solicitud de firma.");
            // Descriptor local: el repositorio deberá verificar vínculo y reserva antes de un futuro envío autorizado.
            preparada.Operacion = operacion;
            preparada.Ruta = RutaSolicitud + "?idUsuario=" + operacion.IdUsuario.ToString(CultureInfo.InvariantCulture);
            preparada.Mensaje = "Preparación local completada con ruta, cuenta y huella del JSON. Envío bloqueado: faltan tipos y catálogos, obligatoriedad por solicitante y formatos/tamaños documentales confirmados.";
            return preparada;
        }

        internal Task<EfactOperacionResultado> SolicitarPagoAsync(EfactOperacionSolicitud operacion, long solicitudId)
        {
            return Task.FromResult(Bloqueada("El pago requiere comprobar la solicitud de firma de origen y su asociación SQL al cliente."));
        }

        internal async Task<EfactOperacionResultado> SolicitarPagoAsync(EfactOperacionSolicitud operacion, long solicitudId,
            EfactOperacionSolicitud origenFirma)
        {
            if (!EfactActivacionFunciones.Permite(transporte, EfactFuncion.PagoFirma))
                return Bloqueada("Los pagos Efact están desactivados. No se creó una reserva ni se envió una solicitud.");
            operacion = EfactOperacionValidacion.Copiar(operacion);
            origenFirma = EfactOperacionValidacion.Copiar(origenFirma);
            if (solicitudId <= 0 || operacion == null || operacion.IdUsuario <= 0 || operacion.Tipo != "FIRMA_PAGO"
                || operacion.ClaveOperacion != solicitudId.ToString(CultureInfo.InvariantCulture))
                return Bloqueada("La operación de pago no corresponde a la solicitud de firma indicada.");
            var cuerpo = new JObject { { "solicitudId", solicitudId } };
            if (!string.Equals(operacion.HuellaSolicitud, EfactOperacionValidacion.Huella(cuerpo), StringComparison.Ordinal))
                return Bloqueada("La operación persistente no corresponde al JSON de pago revisado.");
            if (repositorio == null)
                return Bloqueada("El pago requiere una reserva SQL durable antes de cualquier POST.");
            if (origenFirma == null || origenFirma.Tipo != "FIRMA_SOLICITUD" || origenFirma.ClienteId != operacion.ClienteId
                || origenFirma.IdUsuario != operacion.IdUsuario || origenFirma.Proveedor != operacion.Proveedor
                || origenFirma.Ambiente != operacion.Ambiente || origenFirma.VentaId != operacion.VentaId)
                return Bloqueada("La solicitud de firma no está asociada al mismo cliente, cuenta y venta del pago.");
            var coordinador = new EfactOperacionCoordinador(repositorio);
            var previa = coordinador.ConsultarExistente(origenFirma);
            if (previa == null || previa.SolicitudId != solicitudId || previa.IdUsuario != operacion.IdUsuario
                || (previa.Estado != "CONFIRMADA" && previa.Estado != "PENDIENTE"))
                return Bloqueada("No existe una solicitud de firma durable y verificable que autorice preparar este pago.");
            return await coordinador.EjecutarAsync(operacion,
                () => transporte.EnviarAsync(HttpMethod.Post, RutaPago, cuerpo),
                respuesta => InterpretarSolicitudPago(respuesta, solicitudId)).ConfigureAwait(false);
        }

        internal async Task<EfactFirmaEstadoResultado> ConsultarPagoAsync(long solicitudId, long idUsuario)
        {
            if (solicitudId <= 0 || idUsuario <= 0) return EstadoError("Falta la solicitud o el usuario externo válido.");
            if (!EfactActivacionFunciones.Permite(transporte, EfactFuncion.SeguimientoPago)) return EstadoError("La consulta de pago está desactivada hasta confirmar ambiente y acceso.");
            try
            {
                var respuesta = await transporte.EnviarAsync(HttpMethod.Get,
                    "/api/mobile/e-rubrica/solicitudes/" + solicitudId.ToString(CultureInfo.InvariantCulture)
                    + "/estado-pago?idUsuario=" + idUsuario.ToString(CultureInfo.InvariantCulture), null).ConfigureAwait(false);
                return InterpretarEstadoPago(respuesta, solicitudId, idUsuario);
            }
            catch (TaskCanceledException) { return EstadoError("La consulta excedió el tiempo de espera; el pago sigue sin determinarse."); }
            catch (HttpRequestException) { return EstadoError("No se pudo consultar el pago; no se modifica su estado."); }
        }

        internal async Task<EfactFirmaEstadoResultado> ConsultarUanatacaAsync(long solicitudId)
        {
            if (solicitudId <= 0) return EstadoError("Falta una solicitud de firma válida.");
            if (!EfactActivacionFunciones.Permite(transporte, EfactFuncion.Uanataca)) return EstadoError("La consulta Uanataca está desactivada hasta confirmar ambiente y acceso.");
            try
            {
                var respuesta = await transporte.EnviarAsync(HttpMethod.Get,
                    "/api/e-rubrica/uanataca/solicitudes/" + solicitudId.ToString(CultureInfo.InvariantCulture) + "/estado", null).ConfigureAwait(false);
                return InterpretarUanataca(respuesta, solicitudId);
            }
            catch (TaskCanceledException) { return EstadoError("La consulta del proveedor excedió el tiempo de espera."); }
            catch (HttpRequestException) { return EstadoError("No se pudo consultar el estado del proveedor."); }
        }

        internal static EfactOperacionResultado InterpretarSolicitudFirma(EfactApiRespuesta respuesta, long idUsuario)
        {
            EfactOperacionResultado error; JObject json = LeerObjeto(respuesta, out error);
            if (json == null) return error;
            long? solicitud = Id(json["solicitudId"]), reporte = Id(json["idReporte"]);
            decimal subtotal, iva, total;
            if (idUsuario <= 0 || !solicitud.HasValue || !reporte.HasValue || Id(json["idUsuario"]) != idUsuario
                || string.IsNullOrWhiteSpace(Texto(json["status"])) || !Monto(json["subtotal"], out subtotal)
                || !Monto(json["iva"], out iva) || !Monto(json["total"], out total) || subtotal > decimal.MaxValue - iva
                || subtotal + iva != total)
                return Desconocido(respuesta, "La respuesta de firma no acredita los identificadores, estados e importes correspondientes.");
            return new EfactOperacionResultado { Estado = "PENDIENTE", HttpStatus = respuesta.HttpStatus,
                SolicitudId = solicitud, IdReporte = reporte, IdUsuario = idUsuario, EstadoFirma = Texto(json["status"]),
                Mensaje = "Solicitud de firma recibida; no equivale a pago aprobado ni a firma emitida." };
        }

        internal static EfactOperacionResultado InterpretarSolicitudPago(EfactApiRespuesta respuesta, long solicitudId)
        {
            EfactOperacionResultado error; JObject json = LeerObjeto(respuesta, out error);
            if (json == null) return error;
            if (solicitudId <= 0 || Id(json["solicitudId"]) != solicitudId || string.IsNullOrWhiteSpace(Texto(json["status"])))
                return Desconocido(respuesta, "La respuesta no corresponde a la solicitud de pago indicada.");
            string pago = Texto(json["paymentUrl"]), checkout = Texto(json["checkoutUrl"]);
            if ((string.IsNullOrWhiteSpace(pago) && string.IsNullOrWhiteSpace(checkout))
                || (pago != null && !EnlacePagoSeguro(pago)) || (checkout != null && !EnlacePagoSeguro(checkout)))
                return Desconocido(respuesta, "La respuesta no incluye un enlace de pago permitido y verificable.");
            return new EfactOperacionResultado { Estado = "PENDIENTE", HttpStatus = respuesta.HttpStatus,
                SolicitudId = solicitudId, EstadoPago = Texto(json["status"]), PaymentUrl = pago, CheckoutUrl = checkout,
                Mensaje = "Solicitud de pago preparada. Abrir el enlace requiere una acción expresa; no se ha efectuado un pago." };
        }

        internal static EfactFirmaEstadoResultado InterpretarEstadoPago(EfactApiRespuesta respuesta, long solicitudId, long idUsuario)
        {
            EfactOperacionResultado error; JObject json = LeerObjeto(respuesta, out error);
            if (json == null) return EstadoError(error.Mensaje, error.HttpStatus);
            string estado = Texto(json["estado"]), backOffice = Texto(json["estadoBackOffice"]);
            JToken aprobado = json["pagoAprobado"];
            JToken reporte = json["idReporte"];
            if (solicitudId <= 0 || idUsuario <= 0 || Id(json["solicitudId"]) != solicitudId || Id(json["idUsuario"]) != idUsuario
                || string.IsNullOrWhiteSpace(estado) || string.IsNullOrWhiteSpace(backOffice)
                || (reporte != null && reporte.Type != JTokenType.Null && !Id(reporte).HasValue)
                || aprobado == null || aprobado.Type != JTokenType.Boolean)
                return EstadoError("La respuesta no acredita el pago de esta solicitud y usuario.", respuesta.HttpStatus);
            return new EfactFirmaEstadoResultado { Disponible = true, HttpStatus = respuesta.HttpStatus,
                SolicitudId = solicitudId, IdUsuario = idUsuario, IdReporte = Id(reporte), Estado = estado, PagoAprobado = (bool)aprobado,
                EstadoBackOffice = backOffice, FechaSolicitud = Texto(json["fechaSolicitud"]), FechaPago = Texto(json["fechaPago"]),
                Evidencia = Evidencia(json), Mensaje = "Estado del pago consultado. No registra abonos ni modifica Cobranzas." };
        }

        internal static EfactFirmaEstadoResultado InterpretarUanataca(EfactApiRespuesta respuesta, long solicitudId)
        {
            EfactOperacionResultado error; JObject json = LeerObjeto(respuesta, out error);
            if (json == null) return EstadoError(error.Mensaje, error.HttpStatus);
            string estado = Texto(json["providerStatus"]);
            long? codigo = Id(json["statusCode"]);
            JToken created = json["created"], textoEstado = json["providerStatusText"];
            if (solicitudId <= 0 || json["success"] == null || json["success"].Type != JTokenType.Boolean
                || !(bool)json["success"] || !codigo.HasValue || codigo < 200 || codigo > 299 || string.IsNullOrWhiteSpace(estado)
                || (created != null && created.Type != JTokenType.Null && created.Type != JTokenType.Boolean)
                || (textoEstado != null && textoEstado.Type != JTokenType.Null && textoEstado.Type != JTokenType.String))
                return EstadoError("El proveedor no devolvió un estado verificable de la firma.", respuesta.HttpStatus);
            return new EfactFirmaEstadoResultado { Disponible = true, HttpStatus = respuesta.HttpStatus,
                SolicitudId = solicitudId, ProviderStatus = estado, ProviderStatusText = Texto(textoEstado),
                Created = created == null || created.Type == JTokenType.Null ? (bool?)null : (bool)created,
                Mensaje = "Estado Uanataca consultado. APPROVED no acredita pago ni aprobación de BackOffice." };
        }

        internal static bool EnlacePagoSeguro(string valor)
        {
            Uri uri;
            return !string.IsNullOrWhiteSpace(valor) && valor.Length <= 1024 && valor == valor.Trim() && !valor.Any(char.IsControl)
                && Uri.TryCreate(valor, UriKind.Absolute, out uri)
                && uri.Scheme == Uri.UriSchemeHttps && string.Equals(uri.IdnHost, "pagomedios.com", StringComparison.OrdinalIgnoreCase)
                && uri.IsDefaultPort && uri.UserInfo.Length == 0 && uri.Fragment.Length == 0
                && uri.AbsolutePath.StartsWith("/checkout/", StringComparison.Ordinal) && uri.AbsolutePath.Length > "/checkout/".Length;
        }

        private static JObject LeerObjeto(EfactApiRespuesta respuesta, out EfactOperacionResultado error)
        {
            error = null;
            if (respuesta == null || respuesta.ResultadoDesconocido || !respuesta.HttpStatus.HasValue
                || respuesta.HttpStatus <= 0 || respuesta.HttpStatus == 408 || respuesta.HttpStatus >= 500)
            { error = Desconocido(respuesta, "No se conoce el resultado externo; no repetir la operación."); return null; }
            if (respuesta.HttpStatus < 200 || respuesta.HttpStatus >= 300)
            { error = new EfactOperacionResultado { Estado = "RECHAZADA", HttpStatus = respuesta.HttpStatus, Mensaje = "Efact rechazó la operación; requiere revisión." }; return null; }
            if (string.IsNullOrWhiteSpace(respuesta.Contenido) || respuesta.Contenido.Length > 4 * 1024 * 1024)
            { error = Desconocido(respuesta, "La respuesta externa está vacía o supera la cota local."); return null; }
            try
            {
                using (var reader = new JsonTextReader(new StringReader(respuesta.Contenido)) { DateParseHandling = DateParseHandling.None, MaxDepth = 32 })
                {
                    var objeto = JObject.Load(reader, new JsonLoadSettings { DuplicatePropertyNameHandling = DuplicatePropertyNameHandling.Error });
                    if (reader.Read()) throw new JsonReaderException("Contenido adicional.");
                    JToken exito = objeto["success"];
                    if (exito != null && (exito.Type != JTokenType.Boolean || !(bool)exito))
                    {
                        error = Desconocido(respuesta, "Efact no confirmó el éxito de la operación; sus identificadores o estados no acreditan el resultado.");
                        return null;
                    }
                    return objeto;
                }
            }
            catch (JsonException) { error = Desconocido(respuesta, "La respuesta externa no contiene un objeto JSON verificable."); return null; }
        }

        private static EfactEvidenciaResultado Evidencia(JObject objeto)
        {
            return objeto["imagenBase64"] == null ? null : EfactEvidenciaValidacion.ValidarImagen(Texto(objeto["imagenBase64"]));
        }
        private static bool Monto(JToken valor, out decimal monto)
        {
            monto = 0;
            return valor != null && (valor.Type == JTokenType.Integer || valor.Type == JTokenType.Float)
                && decimal.TryParse(valor.ToString(Formatting.None), NumberStyles.Float, CultureInfo.InvariantCulture, out monto) && monto >= 0;
        }
        private static long? Id(JToken valor)
        {
            long numero;
            return valor != null && valor.Type == JTokenType.Integer && long.TryParse(valor.ToString(Formatting.None),
                NumberStyles.None, CultureInfo.InvariantCulture, out numero) && numero > 0 ? (long?)numero : null;
        }
        private static string Texto(JToken valor) { return valor != null && valor.Type == JTokenType.String ? (string)valor : null; }
        private static bool Base64Documento(string valor)
        {
            if (string.IsNullOrEmpty(valor) || valor.Length > 20 * 1024 * 1024 || valor.Any(char.IsWhiteSpace)) return false;
            int coma = valor.IndexOf(',');
            if (coma >= 0)
            {
                if (!valor.StartsWith("data:", StringComparison.Ordinal) || !valor.Substring(0, coma).EndsWith(";base64", StringComparison.Ordinal)) return false;
                valor = valor.Substring(coma + 1);
            }
            if (valor.Length == 0 || valor.Length % 4 != 0) return false;
            try { byte[] datos = Convert.FromBase64String(valor); return datos.Length > 0 && Convert.ToBase64String(datos) == valor; }
            catch (FormatException) { return false; }
        }
        private static EfactFirmaPreparacion PreparacionError(string mensaje) { return new EfactFirmaPreparacion { Mensaje = mensaje }; }
        private static EfactOperacionResultado Bloqueada(string mensaje) { return new EfactOperacionResultado { Estado = "RECHAZADA", Mensaje = mensaje }; }
        private static EfactOperacionResultado Desconocido(EfactApiRespuesta respuesta, string mensaje)
        { return new EfactOperacionResultado { Estado = "RESULTADO_DESCONOCIDO", HttpStatus = respuesta == null ? null : respuesta.HttpStatus, Mensaje = mensaje }; }
        private static EfactFirmaEstadoResultado EstadoError(string mensaje, int? http = null)
        { return new EfactFirmaEstadoResultado { Mensaje = mensaje, HttpStatus = http }; }
    }
}
