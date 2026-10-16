using System;
using System.Data.SqlClient;
using System.Diagnostics;
using System.Threading.Tasks;
using Newtonsoft.Json.Linq;

namespace AspxMvc.Clases
{
    internal sealed class EfactRegistroCoordinador
    {
        private readonly IEfactVinculoRepositorio repositorio;
        private readonly Func<JObject, Task<EfactRegistroResultado>> enviar;
        private readonly string ambiente;
        private readonly bool habilitado;
        private const string Proveedor = "Efact";

        internal EfactRegistroCoordinador(IEfactVinculoRepositorio repositorio,
            Func<JObject, Task<EfactRegistroResultado>> enviar, string ambiente, bool habilitado)
        {
            this.repositorio = repositorio;
            this.enviar = enviar;
            this.ambiente = (ambiente ?? "").Trim();
            this.habilitado = habilitado;
        }

        internal async Task<EfactRegistroResultado> RegistrarAsync(int clienteId, JObject solicitud, string referencia)
        {
            if (clienteId <= 0 || solicitud == null || string.IsNullOrWhiteSpace(referencia))
                return Detener(EfactRegistroEstado.Error, "No se puede identificar el cliente o la solicitud de Efact.");
            string documento = (string)solicitud["identificacion"];
            string tipo = (string)solicitud["tipoDocumento"];
            if (string.IsNullOrWhiteSpace(documento) || string.IsNullOrWhiteSpace(tipo))
                return Detener(EfactRegistroEstado.Error, "Falta la identidad completa del cliente para Efact.");
            if (string.IsNullOrWhiteSpace(ambiente))
                return Detener(EfactRegistroEstado.Error, "El ambiente externo de Efact no está confirmado. No se envió el registro.");
            try
            {
                if (repositorio == null || !repositorio.Disponible)
                    return Detener(EfactRegistroEstado.Error,
                        "Falta la estructura de vinculación Efact. Revise y aplique manualmente el script de Fase 1; no se envió el registro.");
                EfactVinculo existente = repositorio.Consultar(clienteId, Proveedor, ambiente);
                if (existente != null) return Recuperar(existente, tipo, documento);
                if (!habilitado || enviar == null)
                    return Detener(EfactRegistroEstado.Error,
                        "El envío local seguro a Efact está desactivado hasta confirmar el ambiente y el acceso externo. No se envió el registro.");

                if (!repositorio.IntentarIniciar(clienteId, Proveedor, ambiente, tipo.Trim(), documento.Trim(), referencia))
                {
                    existente = repositorio.Consultar(clienteId, Proveedor, ambiente);
                    return existente == null
                        ? Detener(EfactRegistroEstado.ResultadoDesconocido, "Otra solicitud está gestionando este vínculo; no se repetirá el POST.")
                        : Recuperar(existente, tipo, documento);
                }
            }
            catch (Exception ex)
            {
                RegistrarFallo(referencia, "RESERVA", ex);
                return Detener(EfactRegistroEstado.ResultadoDesconocido,
                    "No se pudo comprobar o reservar el vínculo persistente. No se envió el registro; revise la conexión y el esquema.");
            }

            EfactRegistroResultado resultado;
            try
            {
                resultado = await enviar(solicitud).ConfigureAwait(false)
                    ?? Detener(EfactRegistroEstado.ResultadoDesconocido, "Efact no devolvió una respuesta verificable.");
                if (resultado.Confirmado && (!resultado.IdUsuario.HasValue || resultado.IdUsuario <= 0
                    || !resultado.IdVendedor.HasValue || resultado.IdVendedor <= 0))
                    resultado = Detener(EfactRegistroEstado.ResultadoDesconocido, "La confirmación de Efact no contiene identificadores válidos.");
            }
            catch (Exception ex)
            {
                RegistrarFallo(referencia, "ENVIO", ex);
                resultado = Detener(EfactRegistroEstado.ResultadoDesconocido,
                    "Se interrumpió el envío a Efact. El resultado debe verificarse antes de intentar otro POST.");
            }
            try
            {
                repositorio.Completar(clienteId, Proveedor, ambiente, referencia, resultado);
            }
            catch (Exception ex)
            {
                RegistrarFallo(referencia, "RESPUESTA_PERSISTENCIA", ex);
                // ENVIANDO permanece reservado cuando no se pudo guardar la respuesta.
                return Detener(EfactRegistroEstado.ResultadoDesconocido,
                    "No se pudo conservar la respuesta de Efact. El vínculo requiere revisión y no se repetirá el POST.");
            }
            return resultado;
        }

        internal async Task<EfactRegistroResultado> RevisarVinculoAsync(int clienteId, JObject solicitud, string referencia,
            Func<JObject, Task<EfactRegistroResultado>> buscar, bool consultaHabilitada)
        {
            string documento = solicitud == null || solicitud["identificacion"] == null
                || solicitud["identificacion"].Type != JTokenType.String ? null : (string)solicitud["identificacion"];
            string tipo = solicitud == null || solicitud["tipoDocumento"] == null
                || solicitud["tipoDocumento"].Type != JTokenType.String ? null : (string)solicitud["tipoDocumento"];
            if (clienteId <= 0 || string.IsNullOrWhiteSpace(documento) || string.IsNullOrWhiteSpace(tipo)
                || string.IsNullOrWhiteSpace(referencia) || string.IsNullOrWhiteSpace(ambiente))
                return Detener(EfactRegistroEstado.Error, "Falta el cliente, su identidad completa o el ambiente confirmado para revisar Efact.");
            try
            {
                if (repositorio == null || !repositorio.Disponible)
                    return Detener(EfactRegistroEstado.Error, "No se puede comprobar el vínculo persistente. No se consultó Efact.");
                var existente = repositorio.Consultar(clienteId, Proveedor, ambiente);
                if (existente != null) return Recuperar(existente, tipo, documento);
                if (!consultaHabilitada || buscar == null)
                    return Detener(EfactRegistroEstado.ResultadoDesconocido,
                        "La búsqueda Efact está desactivada hasta confirmar ambiente y acceso. No se envió ninguna solicitud.");
                var identidadBusqueda = new JObject();
                identidadBusqueda["identificacion"] = documento.Trim();
                identidadBusqueda["tipoDocumento"] = tipo.Trim();
                var resultado = await buscar(identidadBusqueda).ConfigureAwait(false);
                if (resultado == null)
                    return Detener(EfactRegistroEstado.ResultadoDesconocido, "La consulta no produjo un resultado verificable. No se autoriza otro registro.");
                // Una consulta nunca reserva ni confirma una asociación con el contrato actual de búsqueda.
                if (resultado.Confirmado)
                    return new EfactRegistroResultado { Estado = EfactRegistroEstado.UsuarioExistentePendienteVerificacion,
                        IdUsuario = resultado.IdUsuario, HttpStatus = resultado.HttpStatus,
                        Mensaje = "El resultado de búsqueda requiere verificar su titularidad y vendedor. No se guardó el vínculo." };
                return resultado;
            }
            catch (Exception ex)
            {
                RegistrarFallo(referencia, "CONSULTA", ex);
                return Detener(EfactRegistroEstado.ResultadoDesconocido,
                    "No se pudo verificar el vínculo o la búsqueda. No se autoriza otro registro.");
            }
        }

        private static EfactRegistroResultado Recuperar(EfactVinculo vinculo, string tipo, string documento)
        {
            if (!string.Equals(vinculo.TipoDocumento, tipo.Trim(), StringComparison.OrdinalIgnoreCase)
                || !string.Equals(vinculo.Identificacion, documento.Trim(), StringComparison.Ordinal))
                return Detener(EfactRegistroEstado.Error,
                    "La identidad del cliente difiere de la registrada en el vínculo Efact. No se sustituirá la cuenta ni se enviará otro POST.");
            EfactRegistroEstado estado;
            switch (vinculo.Estado)
            {
                case "REGISTRO_CONFIRMADO": estado = EfactRegistroEstado.RegistroConfirmado; break;
                case "USUARIO_EXISTENTE_VERIFICADO": estado = EfactRegistroEstado.UsuarioExistenteVerificado; break;
                case "USUARIO_EXISTENTE_PENDIENTE_VERIFICACION": estado = EfactRegistroEstado.UsuarioExistentePendienteVerificacion; break;
                case "ERROR": estado = EfactRegistroEstado.Error; break;
                default: estado = EfactRegistroEstado.ResultadoDesconocido; break;
            }
            if ((estado == EfactRegistroEstado.RegistroConfirmado || estado == EfactRegistroEstado.UsuarioExistenteVerificado)
                && (!vinculo.IdUsuario.HasValue || vinculo.IdUsuario <= 0 || !vinculo.IdVendedor.HasValue || vinculo.IdVendedor <= 0))
                return Detener(EfactRegistroEstado.ResultadoDesconocido, "El vínculo guardado no tiene identificadores completos; requiere revisión.");
            return new EfactRegistroResultado
            {
                Estado = estado, IdUsuario = vinculo.IdUsuario, IdVendedor = vinculo.IdVendedor,
                Mensaje = estado == EfactRegistroEstado.RegistroConfirmado || estado == EfactRegistroEstado.UsuarioExistenteVerificado
                    ? "Se reutilizó el vínculo Efact confirmado; no se envió otro registro."
                    : "Existe un intento de registro Efact que requiere revisión (" + vinculo.Estado + "). No se repetirá el POST."
            };
        }

        private static EfactRegistroResultado Detener(EfactRegistroEstado estado, string mensaje)
        {
            return new EfactRegistroResultado { Estado = estado, Mensaje = mensaje };
        }

        private static void RegistrarFallo(string referencia, string etapa, Exception error)
        {
            Exception causa = error.GetBaseException();
            var sql = causa as SqlException;
            Trace.TraceError("Efact referencia {0}, etapa {1}, tipo {2}, SQL {3}.", referencia, etapa,
                causa.GetType().FullName, sql == null ? "no aplica" : sql.Number.ToString());
        }
    }
}
