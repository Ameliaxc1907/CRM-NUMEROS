using System;
using System.Globalization;
using System.Linq;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace AspxMvc.Clases
{
    internal enum EfactRegistroEstado
    {
        RegistroConfirmado,
        UsuarioExistentePendienteVerificacion,
        UsuarioExistenteVerificado,
        ResultadoDesconocido,
        Error
    }

    internal sealed class EfactRegistroResultado
    {
        internal EfactRegistroResultado()
        {
            Estado = EfactRegistroEstado.ResultadoDesconocido;
        }

        internal EfactRegistroEstado Estado { get; set; }
        internal long? IdUsuario { get; set; }
        internal long? IdVendedor { get; set; }
        internal int? HttpStatus { get; set; }
        internal string Mensaje { get; set; }
        internal bool Confirmado
        {
            get
            {
                return Estado == EfactRegistroEstado.RegistroConfirmado
                    || Estado == EfactRegistroEstado.UsuarioExistenteVerificado;
            }
        }
    }

    internal enum EfactIdentidadEstado
    {
        Vacio,
        CoincidenciaVerificada,
        Ambiguo,
        Contradictorio,
        Incompleto
    }

    internal sealed class EfactIdentidadResultado
    {
        internal EfactIdentidadEstado Estado { get; set; }
        internal long? IdUsuario { get; set; }
        internal string Mensaje { get; set; }
    }

    internal static class EfactRegistroValidacion
    {
        internal static EfactRegistroResultado InterpretarBusqueda(int httpStatus, string contenido, JObject solicitud)
        {
            if (httpStatus <= 0 || httpStatus == 408 || httpStatus >= 500)
                return Registro(EfactRegistroEstado.ResultadoDesconocido, httpStatus,
                    "No se pudo determinar el resultado de la búsqueda. No se autoriza otro registro.");
            if (httpStatus < 200 || httpStatus > 299)
                return Registro(EfactRegistroEstado.Error, httpStatus, "Efact rechazó la consulta de usuarios.");
            JArray candidatos;
            try { candidatos = JArray.Parse(contenido ?? ""); }
            catch (JsonException)
            {
                return Registro(EfactRegistroEstado.ResultadoDesconocido, httpStatus,
                    "La búsqueda no devolvió una lista JSON verificable.");
            }
            if (candidatos.Count > 1)
                return Registro(EfactRegistroEstado.Error, httpStatus,
                    "La búsqueda devolvió varios candidatos. Requiere revisión sin vinculación automática.");
            string documento = Texto(solicitud == null ? null : solicitud["identificacion"]);
            var identidad = CompararBusqueda(documento, candidatos);
            if (identidad.Estado == EfactIdentidadEstado.Contradictorio || identidad.Estado == EfactIdentidadEstado.Ambiguo)
                return Registro(EfactRegistroEstado.Error, httpStatus, identidad.Mensaje);
            if (identidad.Estado != EfactIdentidadEstado.CoincidenciaVerificada)
                return Registro(EfactRegistroEstado.ResultadoDesconocido, httpStatus,
                    identidad.Mensaje + " No se autoriza crear otra cuenta.");
            var tipada = CompararBusqueda(documento, Texto(solicitud == null ? null : solicitud["tipoDocumento"]), candidatos);
            if (tipada.Estado == EfactIdentidadEstado.Contradictorio)
                return Registro(EfactRegistroEstado.Error, httpStatus, tipada.Mensaje);
            // El contrato de buscar-id no acredita tipo documental, vendedor ni ámbito de autorización.
            return Registro(EfactRegistroEstado.UsuarioExistentePendienteVerificacion, httpStatus,
                "Coincidencia documental exacta. Falta verificar el tipo documental, idVendedor y el ámbito de la cuenta; no se guardó un vínculo.",
                identidad.IdUsuario);
        }

        internal static EfactRegistroResultado Interpretar(int httpStatus, string contenido, JObject solicitud)
        {
            if (httpStatus <= 0 || httpStatus == 408 || httpStatus >= 500)
                return Registro(EfactRegistroEstado.ResultadoDesconocido, httpStatus,
                    "No se conoce el resultado del registro. Verifique la cuenta antes de intentar otro envío.");

            bool exitoso = httpStatus >= 200 && httpStatus <= 299;
            JObject respuesta = null;
            try
            {
                if (!string.IsNullOrWhiteSpace(contenido)) respuesta = JObject.Parse(contenido);
            }
            catch (JsonException) { }

            if (httpStatus == 401 || httpStatus == 403)
                return Registro(EfactRegistroEstado.Error, httpStatus, "Efact rechazó el acceso al registro.");
            if (respuesta == null)
                return Registro(exitoso ? EfactRegistroEstado.ResultadoDesconocido : EfactRegistroEstado.Error,
                    httpStatus, exitoso ? "Efact no devolvió una confirmación verificable. No repita el registro sin comprobar la cuenta."
                        : "Efact rechazó el registro.");

            long? idUsuario = IdPositivo(respuesta["idUsuario"]);
            long? idVendedor = IdPositivo(respuesta["idVendedor"]);
            bool existente = string.Equals(Texto(respuesta["status"]), "already_registered", StringComparison.Ordinal);
            if (existente && idUsuario.HasValue && idVendedor.HasValue)
            {
                var identidad = CompararBusqueda(Texto(solicitud == null ? null : solicitud["identificacion"]),
                    Texto(solicitud == null ? null : solicitud["tipoDocumento"]), new JArray(respuesta.DeepClone()));
                if (identidad.Estado == EfactIdentidadEstado.Contradictorio)
                    return Registro(EfactRegistroEstado.Error, httpStatus,
                        "La identidad devuelta por Efact contradice los datos del cliente; requiere revisión.", idUsuario, idVendedor);
                bool verificado = exitoso && identidad.Estado == EfactIdentidadEstado.CoincidenciaVerificada
                    && !string.IsNullOrWhiteSpace(Texto(solicitud == null ? null : solicitud["tipoDocumento"]));
                return Registro(verificado ? EfactRegistroEstado.UsuarioExistenteVerificado
                    : EfactRegistroEstado.UsuarioExistentePendienteVerificacion, httpStatus,
                    verificado ? "Se verificó la cuenta existente en Efact."
                        : "Efact informa una cuenta existente. Su identidad debe verificarse antes de vincularla.", idUsuario, idVendedor);
            }

            if (!exitoso)
                return Registro(EfactRegistroEstado.Error, httpStatus, "Efact rechazó el registro.", idUsuario, idVendedor);
            JToken success = respuesta["success"];
            if (!existente && success != null && success.Type == JTokenType.Boolean && !(bool)success)
                return Registro(EfactRegistroEstado.Error, httpStatus, "Efact no aceptó el registro.", idUsuario, idVendedor);
            if (existente || success == null || success.Type != JTokenType.Boolean || !(bool)success
                || !idUsuario.HasValue || !idVendedor.HasValue)
                return Registro(EfactRegistroEstado.ResultadoDesconocido, httpStatus,
                    "La respuesta de Efact está incompleta. Compruebe la cuenta antes de intentar otro envío.", idUsuario, idVendedor);

            string identificacionDevuelta = Texto(respuesta["identificacion"]);
            string identificacionSolicitada = Texto(solicitud == null ? null : solicitud["identificacion"]);
            string tipoDevuelto = Texto(respuesta["tipoDocumento"]);
            string tipoSolicitado = Texto(solicitud == null ? null : solicitud["tipoDocumento"]);
            if ((!string.IsNullOrWhiteSpace(identificacionDevuelta) && !string.IsNullOrWhiteSpace(identificacionSolicitada)
                    && !string.Equals(identificacionDevuelta.Trim(), identificacionSolicitada.Trim(), StringComparison.Ordinal))
                || (!string.IsNullOrWhiteSpace(tipoDevuelto) && !string.IsNullOrWhiteSpace(tipoSolicitado)
                    && !string.Equals(tipoDevuelto.Trim(), tipoSolicitado.Trim(), StringComparison.OrdinalIgnoreCase)))
                return Registro(EfactRegistroEstado.Error, httpStatus,
                    "La identidad devuelta por Efact contradice los datos del cliente; requiere revisión.", idUsuario, idVendedor);
            return Registro(EfactRegistroEstado.RegistroConfirmado, httpStatus,
                "Efact confirmó el registro del cliente.", idUsuario, idVendedor);
        }

        internal static EfactIdentidadResultado CompararBusqueda(string identificacion, JArray candidatos)
        {
            return CompararBusqueda(identificacion, null, candidatos);
        }

        internal static EfactIdentidadResultado CompararBusqueda(string identificacion, string tipoDocumento, JArray candidatos)
        {
            if (candidatos == null)
                return Identidad(EfactIdentidadEstado.Incompleto, "No se recibió una lista de candidatos verificable.");
            if (candidatos.Count == 0)
                return Identidad(EfactIdentidadEstado.Vacio, "La consulta no devolvió candidatos; no acredita la inexistencia de la cuenta.");
            if (string.IsNullOrWhiteSpace(identificacion))
                return Identidad(EfactIdentidadEstado.Incompleto, "Falta la identificación completa del cliente.");

            JObject[] objetos = candidatos.OfType<JObject>().ToArray();
            if (objetos.Length != candidatos.Count)
                return Identidad(EfactIdentidadEstado.Incompleto, "La lista contiene candidatos incompletos.");
            if (objetos.Select(c => IdPositivo(c["idUsuario"])).Where(id => id.HasValue).Distinct().Count() > 1
                || objetos.Select(c => Texto(c["identificacion"])).Where(v => !string.IsNullOrWhiteSpace(v))
                    .Select(v => v.Trim()).Distinct(StringComparer.Ordinal).Count() > 1
                || objetos.Select(c => Texto(c["tipoDocumento"])).Where(v => !string.IsNullOrWhiteSpace(v))
                    .Select(v => v.Trim()).Distinct(StringComparer.OrdinalIgnoreCase).Count() > 1)
                return Identidad(EfactIdentidadEstado.Ambiguo, "La búsqueda devolvió identidades o cuentas diferentes; requiere revisión.");
            if (objetos.Any(c => !IdPositivo(c["idUsuario"]).HasValue || string.IsNullOrWhiteSpace(Texto(c["identificacion"]))))
                return Identidad(EfactIdentidadEstado.Incompleto, "Falta el identificador externo o la identificación textual completa.");
            if (objetos.Any(c => !string.Equals(Texto(c["identificacion"]).Trim(), identificacion.Trim(), StringComparison.Ordinal)))
                return Identidad(EfactIdentidadEstado.Contradictorio, "La identificación del candidato no corresponde al cliente.");
            if (!string.IsNullOrWhiteSpace(tipoDocumento))
            {
                if (objetos.Any(c => !string.IsNullOrWhiteSpace(Texto(c["tipoDocumento"]))
                    && !string.Equals(Texto(c["tipoDocumento"]).Trim(), tipoDocumento.Trim(), StringComparison.OrdinalIgnoreCase)))
                    return Identidad(EfactIdentidadEstado.Contradictorio, "El tipo de identificación del candidato no corresponde al cliente.");
                if (objetos.Any(c => string.IsNullOrWhiteSpace(Texto(c["tipoDocumento"]))))
                    return Identidad(EfactIdentidadEstado.Incompleto, "La búsqueda no acredita el tipo de identificación; la vinculación queda pendiente.");
            }
            return Identidad(EfactIdentidadEstado.CoincidenciaVerificada,
                "Coincidencia documental exacta; el ámbito y la autorización de la cuenta deben comprobarse por separado.",
                IdPositivo(objetos[0]["idUsuario"]));
        }

        private static long? IdPositivo(JToken valor)
        {
            long numero;
            return valor != null && valor.Type == JTokenType.Integer
                && long.TryParse(valor.ToString(Formatting.None), NumberStyles.None, CultureInfo.InvariantCulture, out numero)
                && numero > 0 ? (long?)numero : null;
        }

        private static string Texto(JToken valor)
        {
            return valor != null && valor.Type == JTokenType.String ? (string)valor : null;
        }

        private static EfactRegistroResultado Registro(EfactRegistroEstado estado, int httpStatus, string mensaje,
            long? idUsuario = null, long? idVendedor = null)
        {
            return new EfactRegistroResultado
            {
                Estado = estado, IdUsuario = idUsuario, IdVendedor = idVendedor,
                HttpStatus = httpStatus > 0 ? (int?)httpStatus : null, Mensaje = mensaje
            };
        }

        private static EfactIdentidadResultado Identidad(EfactIdentidadEstado estado, string mensaje, long? idUsuario = null)
        {
            return new EfactIdentidadResultado { Estado = estado, IdUsuario = idUsuario, Mensaje = mensaje };
        }
    }
}
