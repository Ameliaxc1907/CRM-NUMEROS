using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Web.Hosting;
using AspxMvc.Clases;

namespace AspxMvc.GestionTributaria
{
    public static class PostLiquidacionIvaEstados
    {
        public const string LiqPreparada = "LIQUIDACION_PREPARADA";
        public const string PendienteComercial = "PENDIENTE_COMERCIAL";
        public const string PendienteEnvioCliente = "PENDIENTE_ENVIO_CLIENTE";
        public const string EnviadaCliente = "ENVIADA_CLIENTE";
        public const string CorreccionSolicitada = "CORRECCION_SOLICITADA";
        public const string EnCorreccionCobranzas = "EN_CORRECCION_COBRANZAS";
        public const string LiquidacionCorregida = "LIQUIDACION_CORREGIDA";
        public const string AceptadaCliente = "ACEPTADA_CLIENTE";
        public const string CruceAutorizado = "CRUCE_AUTORIZADO";
        public const string Finalizado = "FINALIZADO";

        public const string CompPendiente = "PENDIENTE_COMPENSACION";
        public const string CompEnProceso = "COMPENSACION_EN_PROCESO";
        public const string CompAplicada = "COMPENSACION_APLICADA";
        public const string CompError = "COMPENSACION_ERROR";

        public const string ContaPendiente = "PAGO_PENDIENTE";
        public const string ContaEnRevision = "PAGO_EN_REVISION";
        public const string ContaObservado = "PAGO_OBSERVADO";
        public const string ContaAutorizado = "PAGO_AUTORIZADO";
        public const string ContaTransferenciaEnProceso = "TRANSFERENCIA_EN_PROCESO";
        public const string ContaTransferenciaFallida = "TRANSFERENCIA_FALLIDA";
        public const string ContaTransferenciaRealizada = "TRANSFERENCIA_REALIZADA";
        public const string ContaAnulada = "ANULADA";
    }

    public sealed class LiquidacionDeudaValidacionItem
    {
        public int IdDocumentoCartera { get; set; }
        public string NumeroDocumento { get; set; }
        public decimal MontoAplicar { get; set; }
        public decimal SaldoActualCartera { get; set; }
        public bool EsPrincipal { get; set; }
    }

    public sealed class FlujoPostLiquidacionResumenDto
    {
        public int FlujoId { get; set; }
        public int TramiteId { get; set; }
        public int OrdenId { get; set; }
        public int VentaId { get; set; }
        public int ClienteId { get; set; }
        public int ServicioId { get; set; }
        public int VersionActual { get; set; }
        public string EstadoLiquidacion { get; set; }
        public string EstadoCompensacion { get; set; }
        public string EstadoContabilidad { get; set; }
        public int AtencionPdfId { get; set; }
        public int AtencionRespaldoAceptacionId { get; set; }
        public int AtencionComprobantePagoId { get; set; }
        public string MotivoCorreccion { get; set; }
        public string ObservacionContabilidad { get; set; }
        public decimal ValorNetoTransferir { get; set; }
        public string BancoBeneficiario { get; set; }
        public string TipoCuentaBeneficiario { get; set; }
        public string NumeroCuentaBeneficiario { get; set; }
        public bool AceptadaCliente { get; set; }
        public int InstruccionPagoId { get; set; }
    }

    /// <summary>
    /// Orquesta el flujo post-liquidación para Servicios 66 y 67:
    /// Cobranzas -> Comercial -> Compensación de Cartera -> Contabilidad -> Cierre FINALIZADO.
    /// </summary>
    public static class PostLiquidacionIvaService
    {
        private static readonly CultureInfo CulturaEs = CultureInfo.GetCultureInfo("es-EC");

        private static string CadenaConexion
        {
            get { return ConfigurationManager.ConnectionStrings["DB_9AE444_facturacionAvConnectionString"].ConnectionString; }
        }

        // ====================================================================
        // ROLES Y AUTORIZACIÓN SERVER-SIDE
        // ====================================================================
        public static bool EsAdmin(int tipoUsuario) { return tipoUsuario == 1 || tipoUsuario == 17; }
        public static bool EsRolCobranzas(int tipoUsuario) { return tipoUsuario == 14 || EsAdmin(tipoUsuario); }
        public static bool EsRolComercial(int tipoUsuario) { return tipoUsuario == 2 || tipoUsuario == 3 || EsAdmin(tipoUsuario); }
        public static bool EsRolContabilidad(int tipoUsuario) { return tipoUsuario == 6 || tipoUsuario == 16 || EsAdmin(tipoUsuario); }

        public static void ValidarPermisoCobranzas(int tipoUsuario)
        {
            if (!EsRolCobranzas(tipoUsuario))
                throw new UnauthorizedAccessException("Solo el área de Cobranzas (o Administrador) puede ejecutar esta acción.");
        }

        public static void ValidarPermisoComercial(int tipoUsuario)
        {
            if (!EsRolComercial(tipoUsuario))
                throw new UnauthorizedAccessException("Solo el área Comercial (o Administrador) puede ejecutar esta acción.");
        }

        public static void ValidarPermisoContabilidad(int tipoUsuario)
        {
            if (!EsRolContabilidad(tipoUsuario))
                throw new UnauthorizedAccessException("Solo el área de Contabilidad (o Administrador) puede ejecutar esta acción.");
        }

        private static int ObtenerTipoUsuarioActivo(SqlConnection cn, SqlTransaction tx, int usuarioId)
        {
            if (usuarioId <= 0)
                throw new UnauthorizedAccessException("Usuario no autenticado.");
            using (var cmd = new SqlCommand(
                "SELECT TOP 1 tipoUsuario FROM dbo.Usuario WHERE usu_secuencial = @u AND usu_estado = 'A';", cn, tx))
            {
                cmd.Parameters.Add("@u", SqlDbType.Int).Value = usuarioId;
                object res = cmd.ExecuteScalar();
                if (res == null || res == DBNull.Value)
                    throw new UnauthorizedAccessException("El usuario no existe o se encuentra inactivo.");
                return Convert.ToInt32(res, CultureInfo.InvariantCulture);
            }
        }

        private static int ObtenerTipoUsuarioActivo(int usuarioId)
        {
            using (var cn = new SqlConnection(CadenaConexion))
            {
                cn.Open();
                return ObtenerTipoUsuarioActivo(cn, null, usuarioId);
            }
        }

        // ====================================================================
        // VALIDADORES PUROS DE DOMINIO Y MÁQUINA DE ESTADOS
        // ====================================================================
        public static void ValidarEsServicioIva(int servicioId)
        {
            if (servicioId != 66 && servicioId != 67)
                throw new InvalidOperationException("Este flujo aplica exclusivamente para devoluciones de IVA (Servicios 66 y 67).");
        }

        public static void ValidarServicioPostLiquidacion(int servicioId, bool? negociacionConNumeros)
        {
            if (servicioId == 66 || servicioId == 67)
                return;
            if (servicioId == 68 || servicioId == 69)
            {
                if (negociacionConNumeros != true)
                    throw new InvalidOperationException("Para Reclamo de Renta (Servicios 68 y 69), el flujo post-liquidación aplica únicamente cuando Negociación con Números está habilitada.");
                return;
            }
            throw new InvalidOperationException("Este flujo aplica exclusivamente para servicios habilitados (66, 67, 68 y 69).");
        }

        public static void ValidarDatosBancariosBeneficiario(string banco, string tipoCuenta, string numeroCuenta)
        {
            string b = (banco ?? string.Empty).Trim();
            string t = (tipoCuenta ?? string.Empty).Trim().ToUpperInvariant();
            string n = (numeroCuenta ?? string.Empty).Trim();

            if (string.IsNullOrWhiteSpace(b) || b.Length < 2)
                throw new InvalidOperationException("El banco beneficiario es obligatorio.");
            if (t != "AHORROS" && t != "CORRIENTE")
                throw new InvalidOperationException("El tipo de cuenta beneficiaria debe ser AHORROS o CORRIENTE.");

            string soloDigitos = Regex.Replace(n, @"[^0-9]", string.Empty);
            if (string.IsNullOrWhiteSpace(n) || soloDigitos.Length < 4)
                throw new InvalidOperationException("El número de cuenta beneficiaria es obligatorio y debe contener al menos 4 dígitos.");
        }

        public static decimal ValidarCalculoNetoTransferir(decimal valorNetoSri, decimal saldoHonorarioBase, decimal totalDeudasCompensar)
        {
            if (valorNetoSri < 0m)
                throw new InvalidOperationException("El valor neto acreditado por SRI no puede ser negativo.");
            decimal neto = Math.Round(valorNetoSri - saldoHonorarioBase - totalDeudasCompensar, 2, MidpointRounding.AwayFromZero);
            if (neto < 0m)
                throw new InvalidOperationException("El saldo neto a transferir al cliente no puede ser negativo.");
            return neto;
        }

        public static void ValidarRemision(
            string estadoActual,
            int servicioId,
            bool liquidacionPreparada,
            string estadoCrm,
            string banco,
            string tipoCuenta,
            string numeroCuenta,
            decimal valorNetoTransferir,
            bool? negociacionConNumeros = null)
        {
            ValidarServicioPostLiquidacion(servicioId, negociacionConNumeros);
            if (string.Equals(estadoCrm, PostLiquidacionIvaEstados.Finalizado, StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("El trámite ya se encuentra FINALIZADO.");
            if (!liquidacionPreparada)
                throw new InvalidOperationException("Guarde y marque como preparada la liquidación antes de remitirla a Comercial.");
            if (valorNetoTransferir < 0m)
                throw new InvalidOperationException("El neto a transferir debe ser mayor o igual a cero.");

            ValidarDatosBancariosBeneficiario(banco, tipoCuenta, numeroCuenta);

            if (!string.IsNullOrWhiteSpace(estadoActual))
            {
                if (estadoActual == PostLiquidacionIvaEstados.Finalizado
                    || estadoActual == PostLiquidacionIvaEstados.CruceAutorizado
                    || estadoActual == PostLiquidacionIvaEstados.AceptadaCliente)
                {
                    throw new InvalidOperationException("No es posible remitir ni reemitir una liquidación ya aceptada, cruzada o finalizada.");
                }
                if (estadoActual != PostLiquidacionIvaEstados.CorreccionSolicitada
                    && estadoActual != PostLiquidacionIvaEstados.EnCorreccionCobranzas
                    && estadoActual != PostLiquidacionIvaEstados.LiqPreparada)
                {
                    throw new InvalidOperationException("La liquidación ya fue remitida a Comercial (estado actual: " + estadoActual + "). Solo puede reemitirse si Comercial la devuelve para corrección.");
                }
            }
        }

        public static void ValidarEnvioCliente(string estadoActual, string correoDestino)
        {
            if (estadoActual != PostLiquidacionIvaEstados.PendienteComercial
                && estadoActual != PostLiquidacionIvaEstados.PendienteEnvioCliente
                && estadoActual != PostLiquidacionIvaEstados.EnviadaCliente
                && estadoActual != PostLiquidacionIvaEstados.LiquidacionCorregida)
            {
                throw new InvalidOperationException("Solo puede enviarse al cliente cuando la liquidación está vigente para gestión Comercial.");
            }
            string email = (correoDestino ?? string.Empty).Trim();
            if (string.IsNullOrWhiteSpace(email) || !email.Contains("@") || !email.Contains("."))
                throw new InvalidOperationException("Ingrese un correo electrónico válido para enviar la liquidación al cliente.");
        }

        public static void ValidarDevolucionACobranzas(string estadoActual, string motivo)
        {
            if (estadoActual != PostLiquidacionIvaEstados.PendienteComercial
                && estadoActual != PostLiquidacionIvaEstados.PendienteEnvioCliente
                && estadoActual != PostLiquidacionIvaEstados.EnviadaCliente
                && estadoActual != PostLiquidacionIvaEstados.LiquidacionCorregida)
            {
                throw new InvalidOperationException("No se puede devolver a Cobranzas una liquidación en estado " + estadoActual + ".");
            }
            if (string.IsNullOrWhiteSpace(motivo) || motivo.Trim().Length < 5)
                throw new InvalidOperationException("Debe indicar un motivo detallado (mínimo 5 caracteres) para devolver la liquidación a Cobranzas.");
        }

        public static void ValidarAceptacionCliente(
            string estadoActual,
            bool versionEsVigente,
            bool yaAceptada,
            string nombreArchivo,
            byte[] archivoBytes)
        {
            if (!versionEsVigente)
                throw new InvalidOperationException("No se puede aceptar una versión obsoleta o reemplazada.");
            if (yaAceptada || estadoActual == PostLiquidacionIvaEstados.AceptadaCliente
                || estadoActual == PostLiquidacionIvaEstados.CruceAutorizado
                || estadoActual == PostLiquidacionIvaEstados.Finalizado)
            {
                throw new InvalidOperationException("La versión vigente ya cuenta con aceptación registrada.");
            }
            if (estadoActual == PostLiquidacionIvaEstados.CorreccionSolicitada
                || estadoActual == PostLiquidacionIvaEstados.EnCorreccionCobranzas)
            {
                throw new InvalidOperationException("La liquidación está devuelta en Cobranzas para corrección; debe emitirse una nueva versión antes de registrarse aceptación.");
            }
            if (estadoActual != PostLiquidacionIvaEstados.PendienteComercial
                && estadoActual != PostLiquidacionIvaEstados.PendienteEnvioCliente
                && estadoActual != PostLiquidacionIvaEstados.EnviadaCliente
                && estadoActual != PostLiquidacionIvaEstados.LiquidacionCorregida)
            {
                throw new InvalidOperationException("Estado inválido para registrar aceptación del cliente: " + estadoActual);
            }
            if (string.IsNullOrWhiteSpace(nombreArchivo) || archivoBytes == null || archivoBytes.Length == 0)
                throw new InvalidOperationException("Debe adjuntar obligatoriamente el archivo de respaldo de aceptación del cliente.");
        }

        public static void ValidarAutorizacionCruce(
            string estadoActual,
            string estadoCompensacion,
            bool versionAceptada,
            bool versionEsVigente,
            string banco,
            string tipoCuenta,
            string numeroCuenta,
            decimal valorNetoTransferir,
            IList<LiquidacionDeudaValidacionItem> deudas)
        {
            if (!versionEsVigente)
                throw new InvalidOperationException("La versión no es vigente; no puede ejecutarse la compensación.");
            if (!versionAceptada || estadoActual != PostLiquidacionIvaEstados.AceptadaCliente)
                throw new InvalidOperationException("Solo se puede autorizar el cruce después de registrar la aceptación del cliente (ACEPTADA_CLIENTE).");
            if (estadoCompensacion == PostLiquidacionIvaEstados.CompAplicada)
                throw new InvalidOperationException("La compensación de cartera ya fue aplicada; se bloquea doble compensación.");
            if (estadoCompensacion == PostLiquidacionIvaEstados.CompEnProceso)
                throw new InvalidOperationException("Existe un proceso de compensación en curso para esta liquidación.");

            if (valorNetoTransferir > 0m)
                ValidarDatosBancariosBeneficiario(banco, tipoCuenta, numeroCuenta);
            else if (valorNetoTransferir < 0m)
                throw new InvalidOperationException("El valor neto a transferir no puede ser negativo.");

            if (deudas != null && deudas.Count > 0)
            {
                var idsVistos = new HashSet<int>();
                foreach (var d in deudas)
                {
                    if (d.IdDocumentoCartera <= 0)
                        throw new InvalidOperationException("Documento de cartera inválido en el detalle de compensación.");
                    if (!idsVistos.Add(d.IdDocumentoCartera))
                        throw new InvalidOperationException("Documento de cartera duplicado en la compensación (Doc #" + d.IdDocumentoCartera + ").");
                    if (d.MontoAplicar <= 0m) continue;
                    if (d.MontoAplicar > d.SaldoActualCartera)
                    {
                        throw new InvalidOperationException(string.Format(
                            CulturaEs,
                            "El monto a compensar (USD {0:N2}) supera el saldo actual pendiente (USD {1:N2}) del documento {2}. Solicite corrección a Cobranzas.",
                            d.MontoAplicar,
                            d.SaldoActualCartera,
                            string.IsNullOrWhiteSpace(d.NumeroDocumento) ? ("#" + d.IdDocumentoCartera) : d.NumeroDocumento));
                    }
                }
            }
        }

        public static void ValidarTransicionContabilidad(string estadoContabilidadActual, string nuevoEstado, string observacion)
        {
            if (estadoContabilidadActual == PostLiquidacionIvaEstados.ContaTransferenciaRealizada)
                throw new InvalidOperationException("La instrucción ya fue confirmada como TRANSFERENCIA_REALIZADA.");

            var permitidas = new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase)
            {
                { PostLiquidacionIvaEstados.ContaPendiente, new[] { PostLiquidacionIvaEstados.ContaEnRevision, PostLiquidacionIvaEstados.ContaObservado, PostLiquidacionIvaEstados.ContaAutorizado } },
                { PostLiquidacionIvaEstados.ContaEnRevision, new[] { PostLiquidacionIvaEstados.ContaObservado, PostLiquidacionIvaEstados.ContaAutorizado } },
                { PostLiquidacionIvaEstados.ContaObservado, new[] { PostLiquidacionIvaEstados.ContaEnRevision, PostLiquidacionIvaEstados.ContaAutorizado } },
                { PostLiquidacionIvaEstados.ContaAutorizado, new[] { PostLiquidacionIvaEstados.ContaObservado, PostLiquidacionIvaEstados.ContaTransferenciaEnProceso, PostLiquidacionIvaEstados.ContaTransferenciaFallida, PostLiquidacionIvaEstados.ContaTransferenciaRealizada } },
                { PostLiquidacionIvaEstados.ContaTransferenciaEnProceso, new[] { PostLiquidacionIvaEstados.ContaTransferenciaFallida, PostLiquidacionIvaEstados.ContaTransferenciaRealizada } },
                { PostLiquidacionIvaEstados.ContaTransferenciaFallida, new[] { PostLiquidacionIvaEstados.ContaAutorizado, PostLiquidacionIvaEstados.ContaTransferenciaEnProceso, PostLiquidacionIvaEstados.ContaTransferenciaRealizada, PostLiquidacionIvaEstados.ContaObservado } }
            };

            string[] destinos;
            if (!permitidas.TryGetValue(estadoContabilidadActual ?? string.Empty, out destinos)
                || !destinos.Contains(nuevoEstado, StringComparer.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException("Transición contable no permitida: " + estadoContabilidadActual + " -> " + nuevoEstado);
            }

            if ((nuevoEstado == PostLiquidacionIvaEstados.ContaObservado || nuevoEstado == PostLiquidacionIvaEstados.ContaTransferenciaFallida)
                && string.IsNullOrWhiteSpace(observacion))
            {
                throw new InvalidOperationException("Debe especificar el motivo u observación para registrar este estado.");
            }
        }

        public static void ValidarConfirmacionTransferencia(
            string estadoContabilidadActual,
            decimal montoInstruccion,
            decimal montoConfirmado,
            int entidadBancariaCodigo,
            string referencia,
            DateTime? fechaTransferencia,
            string nombreComprobante,
            byte[] comprobanteBytes)
        {
            if (estadoContabilidadActual == PostLiquidacionIvaEstados.ContaTransferenciaRealizada)
                throw new InvalidOperationException("La transferencia ya fue confirmada anteriormente.");

            if (estadoContabilidadActual != PostLiquidacionIvaEstados.ContaAutorizado
                && estadoContabilidadActual != PostLiquidacionIvaEstados.ContaTransferenciaEnProceso
                && estadoContabilidadActual != PostLiquidacionIvaEstados.ContaTransferenciaFallida)
            {
                throw new InvalidOperationException("Debe autorizar el pago antes de confirmar la transferencia (estado actual: " + estadoContabilidadActual + ").");
            }

            if (montoInstruccion > 0m && Math.Abs(Math.Round(montoInstruccion, 2) - Math.Round(montoConfirmado, 2)) > 0.00m)
            {
                throw new InvalidOperationException(string.Format(
                    CulturaEs,
                    "El monto confirmado (USD {0:N2}) debe coincidir exactamente con el monto autorizado a transferir (USD {1:N2}).",
                    montoConfirmado,
                    montoInstruccion));
            }
            if (entidadBancariaCodigo <= 0)
                throw new InvalidOperationException("Seleccione el banco pagador de Números.");
            if (string.IsNullOrWhiteSpace(referencia))
                throw new InvalidOperationException("Ingrese la referencia o número de comprobante bancario.");
            if (!fechaTransferencia.HasValue)
                throw new InvalidOperationException("Ingrese la fecha de la transferencia.");
            if (string.IsNullOrWhiteSpace(nombreComprobante) || comprobanteBytes == null || comprobanteBytes.Length == 0)
                throw new InvalidOperationException("Debe adjuntar obligatoriamente el comprobante de transferencia.");
        }

        // ====================================================================
        // VERIFICACIÓN DE ESQUEMA EN BD (NO EJECUTA DDL EN VIVO)
        // ====================================================================
        public static bool EsquemaDisponible()
        {
            try
            {
                using (var cn = new SqlConnection(CadenaConexion))
                using (var cmd = new SqlCommand(@"
SELECT CASE WHEN
    OBJECT_ID('dbo.GTLiquidacionIvaFlujo', 'U') IS NOT NULL AND
    OBJECT_ID('dbo.GTLiquidacionIvaVersion', 'U') IS NOT NULL AND
    OBJECT_ID('dbo.GTLiquidacionIvaCompensacionDetalle', 'U') IS NOT NULL AND
    OBJECT_ID('dbo.GTLiquidacionIvaInstruccionPago', 'U') IS NOT NULL AND
    OBJECT_ID('dbo.GTLiquidacionIvaIntentoTransferencia', 'U') IS NOT NULL AND
    OBJECT_ID('dbo.GTLiquidacionIvaHistorial', 'U') IS NOT NULL
THEN 1 ELSE 0 END;", cn))
                {
                    cn.Open();
                    return Convert.ToInt32(cmd.ExecuteScalar(), CultureInfo.InvariantCulture) == 1;
                }
            }
            catch
            {
                return false;
            }
        }

        public static void ExigirEsquemaDisponible()
        {
            if (!EsquemaDisponible())
            {
                throw new InvalidOperationException(
                    "Las tablas del flujo post-liquidación aún no existen en la base de datos. Solicite al DBA ejecutar db/20261126_004_flujo_post_liquidacion_iva.sql antes de operar.");
            }
        }

        // ====================================================================
        // CONSTRUCCIÓN DE DTO PDF Y LECTURA DE ESTADO
        // ====================================================================
        public static LiquidacionIvaPdfDto ConstruirPdfDtoDesdeTramite(int tramiteId, int usuarioId, int versionNumero = 1)
        {
            var detalle = NotasNegociacionesService.ObtenerDetalle(tramiteId);
            if (detalle == null)
                throw new InvalidOperationException("No se encontró el trámite de liquidación #" + tramiteId + ".");

            ValidarServicioPostLiquidacion(detalle.ServicioId, detalle.NegociacionConNumeros);

            string identificacion = string.Empty;
            string clienteNombre = detalle.Cliente ?? string.Empty;
            string servicioDesc = "Servicio " + detalle.ServicioId;
            string proceso = detalle.VentaId > 0 ? detalle.VentaId.ToString(CultureInfo.InvariantCulture) : detalle.TramiteId.ToString(CultureInfo.InvariantCulture);
            string preparadoPor = "Cobranzas CRM";
            var saldosActuales = new Dictionary<int, decimal>();

            using (var cn = new SqlConnection(CadenaConexion))
            {
                cn.Open();
                using (var cmd = new SqlCommand(@"
SELECT TOP 1
    ISNULL(C.numeroIdentificacion, '') AS Identificacion,
    ISNULL(C.nombreRazonSocial, '') AS NombreCliente,
    ISNULL(S.descripcion, '') AS ServicioDescripcion,
    ISNULL(NULLIF(LTRIM(RTRIM(V.proceso)), ''), CAST(ISNULL(V.sec, 0) AS NVARCHAR(20))) AS Proceso
FROM dbo.CLIENTES C
LEFT JOIN dbo.GTCLIENTESSERVICIOS V ON V.sec = @v
LEFT JOIN dbo.GTSERVICIOS S ON S.idServicio = @s
WHERE C.codCliente = @c;", cn))
                {
                    cmd.Parameters.Add("@c", SqlDbType.Int).Value = detalle.ClienteId;
                    cmd.Parameters.Add("@v", SqlDbType.Int).Value = detalle.VentaId;
                    cmd.Parameters.Add("@s", SqlDbType.Int).Value = detalle.ServicioId;
                    using (var rd = cmd.ExecuteReader())
                    {
                        if (rd.Read())
                        {
                            identificacion = Convert.ToString(rd["Identificacion"]).Trim();
                            if (string.IsNullOrWhiteSpace(clienteNombre))
                                clienteNombre = Convert.ToString(rd["NombreCliente"]).Trim();
                            string sd = Convert.ToString(rd["ServicioDescripcion"]).Trim();
                            if (!string.IsNullOrWhiteSpace(sd)) servicioDesc = sd;
                            string pr = Convert.ToString(rd["Proceso"]).Trim();
                            if (!string.IsNullOrWhiteSpace(pr) && pr != "0") proceso = pr;
                        }
                    }
                }
                if (usuarioId > 0)
                {
                    using (var cmdU = new SqlCommand(
                        "SELECT TOP 1 usu_nombre FROM dbo.Usuario WHERE usu_secuencial = @u;", cn))
                    {
                        cmdU.Parameters.Add("@u", SqlDbType.Int).Value = usuarioId;
                        object nom = cmdU.ExecuteScalar();
                        if (nom != null && nom != DBNull.Value && !string.IsNullOrWhiteSpace(Convert.ToString(nom)))
                            preparadoPor = Convert.ToString(nom).Trim();
                    }
                }
                using (var cmdSaldos = new SqlCommand(
                    "SELECT IdDocumentoCartera, ISNULL(SaldoPendiente, 0) AS Saldo FROM dbo.CobranzaDocumento WHERE IdCliente = @c AND Activo = 1;", cn))
                {
                    cmdSaldos.Parameters.Add("@c", SqlDbType.Int).Value = detalle.ClienteId;
                    using (var rdS = cmdSaldos.ExecuteReader())
                    {
                        while (rdS.Read())
                            saldosActuales[Convert.ToInt32(rdS["IdDocumentoCartera"])] = Convert.ToDecimal(rdS["Saldo"]);
                    }
                }
            }

            var pdfDto = new LiquidacionIvaPdfDto
            {
                TramiteId = detalle.TramiteId,
                OrdenId = detalle.OrdenId,
                VentaId = detalle.VentaId,
                ClienteId = detalle.ClienteId,
                ServicioId = detalle.ServicioId,
                ServicioDescripcion = servicioDesc,
                Proceso = proceso,
                ClienteNombre = clienteNombre,
                ClienteIdentificacion = identificacion,
                VersionNumero = Math.Max(1, versionNumero),
                ValorSolicitadoSri = detalle.ValorSolicitado,
                ValorAprobadoSri = detalle.ValorResolucion,
                ValorNetoSri = detalle.NetoSri,
                PorcentajeHonorarios = detalle.PorcentajeComision,
                HonorariosTotales = detalle.EsLiquidacionIva ? detalle.ValorServicio : detalle.ValorComision,
                DescuentoMonto = detalle.ValorDescuento,
                PagosPrevios = detalle.PagosServicio,
                SaldoHonorarioBase = detalle.EsLiquidacionIva ? detalle.SaldoServicio : detalle.ValorComision,
                TotalDeudasCompensar = detalle.ValorPendienteNumeros,
                ValorNetoTransferir = detalle.LiquidoATransferir,
                BancoBeneficiario = detalle.Banco,
                TipoCuentaBeneficiario = detalle.TipoCuenta,
                NumeroCuentaBeneficiario = detalle.NumeroCuenta,
                PreparadoPorNombre = preparadoPor,
                ObservacionCobranza = detalle.Observaciones,
                FechaGeneracion = DateTime.Now
            };

            if (detalle.DeudasCartera != null)
            {
                foreach (var d in detalle.DeudasCartera)
                {
                    decimal saldoPrevio;
                    if (!saldosActuales.TryGetValue(d.IdDocumentoCartera, out saldoPrevio))
                        saldoPrevio = d.Monto;
                    pdfDto.Deudas.Add(new LiquidacionIvaDeudaPdfItem
                    {
                        IdDocumentoCartera = d.IdDocumentoCartera,
                        NumeroDocumento = d.NumeroDocumento,
                        Concepto = d.Servicio,
                        EsDeudaPrincipal = false,
                        SaldoAntes = saldoPrevio,
                        MontoACompensar = d.Monto,
                        SaldoDespues = Math.Max(0m, Math.Round(saldoPrevio - d.Monto, 2, MidpointRounding.AwayFromZero))
                    });
                }
            }

            return pdfDto;
        }

        public static FlujoPostLiquidacionResumenDto ObtenerEstadoFlujoPorTramite(int tramiteId)
        {
            if (tramiteId <= 0 || !EsquemaDisponible()) return null;

            using (var cn = new SqlConnection(CadenaConexion))
            using (var cmd = new SqlCommand(@"
SELECT TOP 1
    F.Id AS FlujoId, F.TramiteId, F.OrdenId, F.VentaId, F.ClienteId, F.ServicioId,
    F.VersionActual, F.EstadoLiquidacion, F.EstadoCompensacion, ISNULL(F.EstadoContabilidad, '') AS EstadoContabilidad,
    ISNULL(V.AtencionPdfId, 0) AS AtencionPdfId,
    ISNULL(V.AtencionRespaldoAceptacionId, 0) AS AtencionRespaldoAceptacionId,
    ISNULL(V.MotivoCorreccion, '') AS MotivoCorreccion,
    V.ValorNetoTransferir,
    V.BancoBeneficiario, V.TipoCuentaBeneficiario, V.NumeroCuentaBeneficiario,
    V.AceptadaCliente,
    ISNULL(IP.Id, 0) AS InstruccionPagoId,
    ISNULL(IP.AtencionComprobantePagoId, 0) AS AtencionComprobantePagoId,
    ISNULL(IP.ObservacionContabilidad, '') AS ObservacionContabilidad
FROM dbo.GTLiquidacionIvaFlujo F
LEFT JOIN dbo.GTLiquidacionIvaVersion V ON V.FlujoId = F.Id AND V.VersionNumero = F.VersionActual
LEFT JOIN dbo.GTLiquidacionIvaInstruccionPago IP ON IP.FlujoId = F.Id AND IP.Estado <> 'ANULADA'
WHERE F.TramiteId = @t;", cn))
            {
                cmd.Parameters.Add("@t", SqlDbType.Int).Value = tramiteId;
                cn.Open();
                using (var rd = cmd.ExecuteReader())
                {
                    if (!rd.Read()) return null;
                    return MapearResumen(rd);
                }
            }
        }

        public static FlujoPostLiquidacionResumenDto ObtenerEstadoFlujoPorId(int flujoId)
        {
            if (flujoId <= 0 || !EsquemaDisponible()) return null;
            using (var cn = new SqlConnection(CadenaConexion))
            using (var cmd = new SqlCommand(@"
SELECT TOP 1
    F.Id AS FlujoId, F.TramiteId, F.OrdenId, F.VentaId, F.ClienteId, F.ServicioId,
    F.VersionActual, F.EstadoLiquidacion, F.EstadoCompensacion, ISNULL(F.EstadoContabilidad, '') AS EstadoContabilidad,
    ISNULL(V.AtencionPdfId, 0) AS AtencionPdfId,
    ISNULL(V.AtencionRespaldoAceptacionId, 0) AS AtencionRespaldoAceptacionId,
    ISNULL(V.MotivoCorreccion, '') AS MotivoCorreccion,
    V.ValorNetoTransferir,
    V.BancoBeneficiario, V.TipoCuentaBeneficiario, V.NumeroCuentaBeneficiario,
    V.AceptadaCliente,
    ISNULL(IP.Id, 0) AS InstruccionPagoId,
    ISNULL(IP.AtencionComprobantePagoId, 0) AS AtencionComprobantePagoId,
    ISNULL(IP.ObservacionContabilidad, '') AS ObservacionContabilidad
FROM dbo.GTLiquidacionIvaFlujo F
LEFT JOIN dbo.GTLiquidacionIvaVersion V ON V.FlujoId = F.Id AND V.VersionNumero = F.VersionActual
LEFT JOIN dbo.GTLiquidacionIvaInstruccionPago IP ON IP.FlujoId = F.Id AND IP.Estado <> 'ANULADA'
WHERE F.Id = @id;", cn))
            {
                cmd.Parameters.Add("@id", SqlDbType.Int).Value = flujoId;
                cn.Open();
                using (var rd = cmd.ExecuteReader())
                {
                    if (!rd.Read()) return null;
                    return MapearResumen(rd);
                }
            }
        }

        // ====================================================================
        // 1. COBRANZAS -> COMERCIAL (REMISIÓN Y CORRECCIÓN / NUEVA VERSIÓN)
        // ====================================================================
        public static FlujoPostLiquidacionResumenDto RemitirAComercial(int tramiteId, int usuarioId, string observacion = null)
        {
            ExigirEsquemaDisponible();
            int tipoUsuario = ObtenerTipoUsuarioActivo(usuarioId);
            ValidarPermisoCobranzas(tipoUsuario);

            var detalle = NotasNegociacionesService.ObtenerDetalle(tramiteId);
            if (detalle == null)
                throw new InvalidOperationException("No se encontró el trámite #" + tramiteId + ".");

            int siguienteVersion = 1;
            string estadoAnterior = null;
            int flujoId = 0;

            using (var cn = new SqlConnection(CadenaConexion))
            {
                cn.Open();
                using (var tx = cn.BeginTransaction(IsolationLevel.Serializable))
                {
                    using (var cmdFlujo = new SqlCommand(@"
SELECT TOP 1 Id, VersionActual, EstadoLiquidacion
FROM dbo.GTLiquidacionIvaFlujo WITH (UPDLOCK, HOLDLOCK)
WHERE TramiteId = @t;", cn, tx))
                    {
                        cmdFlujo.Parameters.Add("@t", SqlDbType.Int).Value = tramiteId;
                        using (var rd = cmdFlujo.ExecuteReader())
                        {
                            if (rd.Read())
                            {
                                flujoId = Convert.ToInt32(rd["Id"]);
                                siguienteVersion = Convert.ToInt32(rd["VersionActual"]) + 1;
                                estadoAnterior = Convert.ToString(rd["EstadoLiquidacion"]);
                            }
                        }
                    }

                    ValidarRemision(
                        estadoAnterior,
                        detalle.ServicioId,
                        detalle.LiquidacionPreparada,
                        detalle.EstadoCrm,
                        detalle.Banco,
                        detalle.TipoCuenta,
                        detalle.NumeroCuenta,
                        detalle.LiquidoATransferir,
                        detalle.NegociacionConNumeros);

                    var pdfDto = ConstruirPdfDtoDesdeTramite(tramiteId, usuarioId, siguienteVersion);
                    if (!string.IsNullOrWhiteSpace(observacion))
                        pdfDto.ObservacionCobranza = observacion.Trim();

                    var pdfAlmacenado = LiquidacionIvaPdfService.GuardarPdfEnCliente360(cn, tx, pdfDto, usuarioId);
                    int vendedorId = ResolverVendedorAsignado(cn, tx, detalle.VentaId);
                    string nuevoEstado = string.IsNullOrEmpty(estadoAnterior)
                        ? PostLiquidacionIvaEstados.PendienteComercial
                        : PostLiquidacionIvaEstados.LiquidacionCorregida;

                    if (flujoId == 0)
                    {
                        using (var cmdIns = new SqlCommand(@"
INSERT INTO dbo.GTLiquidacionIvaFlujo
    (TramiteId, OrdenId, VentaId, ClienteId, ServicioId, VersionActual, EstadoLiquidacion, EstadoCompensacion,
     VendedorAsignadoId, UsuarioRemitenteCobranzaId, FechaPrimeraRemision, FechaUltimaRemision)
VALUES
    (@t, @o, @v, @c, @s, 1, @estado, @estComp, @vend, @u, GETDATE(), GETDATE());
SELECT CAST(SCOPE_IDENTITY() AS INT);", cn, tx))
                        {
                            cmdIns.Parameters.Add("@t", SqlDbType.Int).Value = detalle.TramiteId;
                            cmdIns.Parameters.Add("@o", SqlDbType.Int).Value = detalle.OrdenId;
                            cmdIns.Parameters.Add("@v", SqlDbType.Int).Value = detalle.VentaId;
                            cmdIns.Parameters.Add("@c", SqlDbType.Int).Value = detalle.ClienteId;
                            cmdIns.Parameters.Add("@s", SqlDbType.Int).Value = detalle.ServicioId;
                            cmdIns.Parameters.Add("@estado", SqlDbType.NVarChar, 40).Value = nuevoEstado;
                            cmdIns.Parameters.Add("@estComp", SqlDbType.NVarChar, 40).Value = PostLiquidacionIvaEstados.CompPendiente;
                            cmdIns.Parameters.Add("@vend", SqlDbType.Int).Value = vendedorId > 0 ? (object)vendedorId : DBNull.Value;
                            cmdIns.Parameters.Add("@u", SqlDbType.Int).Value = usuarioId;
                            flujoId = Convert.ToInt32(cmdIns.ExecuteScalar(), CultureInfo.InvariantCulture);
                        }
                    }
                    else
                    {
                        using (var cmdObs = new SqlCommand(@"
UPDATE dbo.GTLiquidacionIvaVersion
SET EsVigente = 0,
    EstadoVersion = CASE WHEN EstadoVersion = 'RECHAZADA_CORRECCION' THEN 'RECHAZADA_CORRECCION' ELSE 'OBSOLETA' END
WHERE FlujoId = @f AND EsVigente = 1;

UPDATE dbo.GTLiquidacionIvaFlujo
SET VersionActual = @ver,
    EstadoLiquidacion = @estado,
    VendedorAsignadoId = COALESCE(@vend, VendedorAsignadoId),
    UsuarioRemitenteCobranzaId = @u,
    FechaUltimaRemision = GETDATE(),
    FechaAceptacionCliente = NULL,
    UsuarioAceptacionId = NULL,
    FechaActualizacion = GETDATE()
WHERE Id = @f;", cn, tx))
                        {
                            cmdObs.Parameters.Add("@f", SqlDbType.Int).Value = flujoId;
                            cmdObs.Parameters.Add("@ver", SqlDbType.Int).Value = siguienteVersion;
                            cmdObs.Parameters.Add("@estado", SqlDbType.NVarChar, 40).Value = nuevoEstado;
                            cmdObs.Parameters.Add("@vend", SqlDbType.Int).Value = vendedorId > 0 ? (object)vendedorId : DBNull.Value;
                            cmdObs.Parameters.Add("@u", SqlDbType.Int).Value = usuarioId;
                            cmdObs.ExecuteNonQuery();
                        }
                    }

                    using (var cmdVer = new SqlCommand(@"
INSERT INTO dbo.GTLiquidacionIvaVersion
    (FlujoId, VersionNumero, EsVigente, EstadoVersion, ValorSolicitadoSri, ValorAprobadoSri, ValorNetoSri,
     PorcentajeHonorarios, HonorariosTotales, DescuentoMonto, PagosPrevios, SaldoHonorarioBase,
     TotalDeudasCompensar, ValorNetoTransferir, BancoBeneficiario, TipoCuentaBeneficiario, NumeroCuentaBeneficiario,
     BeneficiarioTitular, BeneficiarioDocumento, RutaPdf, AtencionPdfId, HashPdfSha256, ObservacionCobranza, UsuarioCreadorId)
VALUES
    (@f, @ver, 1, 'VIGENTE', @sol, @apr, @netSri, @pct, @hon, @desc, @pagos, @saldoHon,
     @deudas, @netTransf, @banco, @tipoCta, @numCta, @titular, @doc, @rutaPdf, @atId, @hash, @obs, @u);", cn, tx))
                    {
                        cmdVer.Parameters.Add("@f", SqlDbType.Int).Value = flujoId;
                        cmdVer.Parameters.Add("@ver", SqlDbType.Int).Value = siguienteVersion;
                        cmdVer.Parameters.Add("@sol", SqlDbType.Decimal).Value = pdfDto.ValorSolicitadoSri;
                        cmdVer.Parameters.Add("@apr", SqlDbType.Decimal).Value = pdfDto.ValorAprobadoSri;
                        cmdVer.Parameters.Add("@netSri", SqlDbType.Decimal).Value = pdfDto.ValorNetoSri;
                        cmdVer.Parameters.Add("@pct", SqlDbType.Decimal).Value = pdfDto.PorcentajeHonorarios;
                        cmdVer.Parameters.Add("@hon", SqlDbType.Decimal).Value = pdfDto.HonorariosTotales;
                        cmdVer.Parameters.Add("@desc", SqlDbType.Decimal).Value = pdfDto.DescuentoMonto;
                        cmdVer.Parameters.Add("@pagos", SqlDbType.Decimal).Value = pdfDto.PagosPrevios;
                        cmdVer.Parameters.Add("@saldoHon", SqlDbType.Decimal).Value = pdfDto.SaldoHonorarioBase;
                        cmdVer.Parameters.Add("@deudas", SqlDbType.Decimal).Value = pdfDto.TotalDeudasCompensar;
                        cmdVer.Parameters.Add("@netTransf", SqlDbType.Decimal).Value = pdfDto.ValorNetoTransferir;
                        cmdVer.Parameters.Add("@banco", SqlDbType.NVarChar, 120).Value = (pdfDto.BancoBeneficiario ?? "").Trim();
                        cmdVer.Parameters.Add("@tipoCta", SqlDbType.NVarChar, 30).Value = (pdfDto.TipoCuentaBeneficiario ?? "").Trim();
                        cmdVer.Parameters.Add("@numCta", SqlDbType.NVarChar, 60).Value = (pdfDto.NumeroCuentaBeneficiario ?? "").Trim();
                        cmdVer.Parameters.Add("@titular", SqlDbType.NVarChar, 200).Value = (pdfDto.ClienteNombre ?? "").Trim();
                        cmdVer.Parameters.Add("@doc", SqlDbType.NVarChar, 30).Value = (pdfDto.ClienteIdentificacion ?? "").Trim();
                        cmdVer.Parameters.Add("@rutaPdf", SqlDbType.NVarChar, 400).Value = pdfAlmacenado.RutaRelativa;
                        cmdVer.Parameters.Add("@atId", SqlDbType.Int).Value = pdfAlmacenado.AtencionId;
                        cmdVer.Parameters.Add("@hash", SqlDbType.NVarChar, 128).Value = pdfAlmacenado.HashSha256;
                        cmdVer.Parameters.Add("@obs", SqlDbType.NVarChar, 1000).Value = (object)(observacion ?? string.Empty).Trim();
                        cmdVer.Parameters.Add("@u", SqlDbType.Int).Value = usuarioId;
                        cmdVer.ExecuteNonQuery();
                    }

                    InsertarHistorial(
                        cn, tx, flujoId, siguienteVersion, "COBRANZAS",
                        siguienteVersion == 1 ? "REMITIR_A_COMERCIAL" : "REMITIR_NUEVA_VERSION",
                        estadoAnterior, nuevoEstado,
                        string.Format(CulturaEs, "Liquidación v{0} generada (PDF Cliente 360 #{1}) y remitida a Comercial. Neto a transferir: USD {2:N2}.",
                            siguienteVersion, pdfAlmacenado.AtencionId, pdfDto.ValorNetoTransferir),
                        usuarioId);

                    RegistrarBitacoraTramite(cn, tx, detalle.TramiteId, "LIQ_IVA_REMITIDA",
                        "Liquidación IVA v" + siguienteVersion + " remitida a Comercial.");

                    tx.Commit();
                }
            }

            NotificacionesAutomaticasService.NotificarLiquidacionIvaRemitida(
                detalle.VentaId, usuarioId, detalle.TramiteId, siguienteVersion, siguienteVersion > 1);

            return ObtenerEstadoFlujoPorId(flujoId);
        }

        // ====================================================================
        // 2. COMERCIAL (BANDEJA, ENVÍO EMAIL, DEVOLUCIÓN, ACEPTACIÓN, CRUCE)
        // ====================================================================
        public static DataTable ListarParaComercial(int usuarioId, string filtroEstado = "", bool soloMisClientes = false, string filtroTexto = "")
        {
            if (!EsquemaDisponible()) return new DataTable();
            int tipoUsuario = ObtenerTipoUsuarioActivo(usuarioId);
            ValidarPermisoComercial(tipoUsuario);
            string texto = (filtroTexto ?? string.Empty).Trim();

            using (var cn = new SqlConnection(CadenaConexion))
            using (var cmd = new SqlCommand(@"
SELECT
    F.Id AS FlujoId, F.TramiteId, F.OrdenId, F.VentaId, F.ClienteId, F.ServicioId,
    S.descripcion AS ServicioDescripcion,
    ISNULL(NULLIF(LTRIM(RTRIM(SV.proceso)), ''), CAST(F.VentaId AS NVARCHAR(20))) AS Proceso,
    C.nombreRazonSocial AS ClienteNombre,
    C.numeroIdentificacion AS Identificacion,
    ISNULL(C.correo, '') AS CorreoCliente,
    F.VersionActual, F.EstadoLiquidacion, F.EstadoCompensacion,
    ISNULL(F.EstadoContabilidad, '') AS EstadoContabilidad,
    V.ValorAprobadoSri, V.ValorNetoSri, V.SaldoHonorarioBase, V.TotalDeudasCompensar, V.ValorNetoTransferir,
    V.BancoBeneficiario, V.TipoCuentaBeneficiario, V.NumeroCuentaBeneficiario,
    ISNULL(V.AtencionPdfId, 0) AS AtencionPdfId,
    ISNULL(V.AtencionRespaldoAceptacionId, 0) AS AtencionRespaldoAceptacionId,
    V.AceptadaCliente,
    ISNULL(V.MotivoCorreccion, '') AS MotivoCorreccion,
    F.FechaUltimaRemision,
    ISNULL(UV.usu_nombre, '') AS AsesorComercial
FROM dbo.GTLiquidacionIvaFlujo F
INNER JOIN dbo.GTLiquidacionIvaVersion V ON V.FlujoId = F.Id AND V.VersionNumero = F.VersionActual
INNER JOIN dbo.CLIENTES C ON C.codCliente = F.ClienteId
INNER JOIN dbo.GTSERVICIOS S ON S.idServicio = F.ServicioId
LEFT JOIN dbo.GTCLIENTESSERVICIOS SV ON SV.sec = F.VentaId
LEFT JOIN dbo.Usuario UV ON UV.usu_secuencial = F.VendedorAsignadoId
WHERE (
    @est = ''
    OR (@est = 'PENDIENTES_COMERCIAL' AND F.EstadoLiquidacion IN ('PENDIENTE_COMERCIAL', 'LIQUIDACION_CORREGIDA', 'ENVIADA_CLIENTE', 'ACEPTADA_CLIENTE'))
    OR (@est <> 'PENDIENTES_COMERCIAL' AND F.EstadoLiquidacion = @est)
)
  AND (@soloMios = 0 OR F.VendedorAsignadoId = @u OR @esAdmin = 1)
  AND (@txt = '' OR C.nombreRazonSocial LIKE @patron
       OR ISNULL(C.numeroIdentificacion, '') LIKE @patron
       OR ISNULL(SV.proceso, '') LIKE @patron
       OR CAST(F.VentaId AS NVARCHAR(20)) LIKE @patron
       OR S.descripcion LIKE @patron
       OR CAST(F.ServicioId AS NVARCHAR(20)) LIKE @patron
       OR ISNULL(UV.usu_nombre, '') LIKE @patron)
ORDER BY F.FechaActualizacion DESC, F.Id DESC;", cn))
            {
                cmd.Parameters.Add("@est", SqlDbType.NVarChar, 40).Value = (filtroEstado ?? string.Empty).Trim();
                cmd.Parameters.Add("@soloMios", SqlDbType.Bit).Value = soloMisClientes;
                cmd.Parameters.Add("@u", SqlDbType.Int).Value = usuarioId;
                cmd.Parameters.Add("@esAdmin", SqlDbType.Bit).Value = EsAdmin(tipoUsuario);
                cmd.Parameters.Add("@txt", SqlDbType.NVarChar, 120).Value = texto;
                cmd.Parameters.Add("@patron", SqlDbType.NVarChar, 130).Value = "%" + texto + "%";
                var dt = new DataTable();
                new SqlDataAdapter(cmd).Fill(dt);
                return dt;
            }
        }

        public static DataTable ListarHistorial(int flujoId)
        {
            if (flujoId <= 0 || !EsquemaDisponible()) return new DataTable();
            using (var cn = new SqlConnection(CadenaConexion))
            using (var cmd = new SqlCommand(@"
SELECT H.Id, H.VersionNumero, H.AreaActor, H.Accion, H.EstadoAnterior, H.EstadoNuevo, H.Detalle, H.Fecha,
       ISNULL(U.usu_nombre, 'Sistema') AS UsuarioNombre
FROM dbo.GTLiquidacionIvaHistorial H
LEFT JOIN dbo.Usuario U ON U.usu_secuencial = H.UsuarioId
WHERE H.FlujoId = @f
ORDER BY H.Fecha DESC, H.Id DESC;", cn))
            {
                cmd.Parameters.Add("@f", SqlDbType.Int).Value = flujoId;
                var dt = new DataTable();
                new SqlDataAdapter(cmd).Fill(dt);
                return dt;
            }
        }

        public static void EnviarLiquidacionACliente(int flujoId, int usuarioId, string correoDestino, string asunto, string cuerpoHtml, string cc = null)
        {
            ExigirEsquemaDisponible();
            int tipoUsuario = ObtenerTipoUsuarioActivo(usuarioId);
            ValidarPermisoComercial(tipoUsuario);

            var flujo = ObtenerEstadoFlujoPorId(flujoId);
            if (flujo == null)
                throw new InvalidOperationException("No se encontró el registro de liquidación #" + flujoId + ".");

            ValidarEnvioCliente(flujo.EstadoLiquidacion, correoDestino);
            if (flujo.AtencionPdfId <= 0)
                throw new InvalidOperationException("La versión vigente no tiene un PDF almacenado en Cliente 360.");

            string nombreArchivo;
            int cliId, venId;
            byte[] pdfBytes = LiquidacionIvaPdfService.LeerArchivoAlmacenado(flujo.AtencionPdfId, out nombreArchivo, out cliId, out venId);

            string asuntoFinal = string.IsNullOrWhiteSpace(asunto)
                ? "Liquidación de Devolución de IVA v" + flujo.VersionActual + " — Números Asesoría Legal y Tributaria"
                : asunto.Trim();

            string cuerpoParaCorreo = FormatearCuerpoCorreoHtml(cuerpoHtml);

            var comunicaciones = new CrmComunicaciones();
            bool enviado = comunicaciones.EnviarCorreo(
                usuarioId,
                flujo.VentaId,
                correoDestino.Trim(),
                asuntoFinal,
                cuerpoParaCorreo,
                pdfBytes,
                nombreArchivo,
                esServicioCliente: true,
                registrarInteraccion: true,
                cc: cc,
                registrarCorreoCliente: true);

            if (!enviado)
                throw new InvalidOperationException("No se pudo enviar el correo. Verifique que su usuario tenga configurada una cuenta SMTP activa en el CRM.");

            using (var cn = new SqlConnection(CadenaConexion))
            {
                cn.Open();
                using (var tx = cn.BeginTransaction())
                {
                    using (var cmd = new SqlCommand(@"
UPDATE dbo.GTLiquidacionIvaFlujo
SET EstadoLiquidacion = @nuevo,
    FechaActualizacion = GETDATE()
WHERE Id = @f;", cn, tx))
                    {
                        cmd.Parameters.Add("@f", SqlDbType.Int).Value = flujoId;
                        cmd.Parameters.Add("@nuevo", SqlDbType.NVarChar, 40).Value = PostLiquidacionIvaEstados.EnviadaCliente;
                        cmd.ExecuteNonQuery();
                    }

                    InsertarHistorial(cn, tx, flujoId, flujo.VersionActual, "COMERCIAL", "ENVIAR_CORREO_CLIENTE",
                        flujo.EstadoLiquidacion, PostLiquidacionIvaEstados.EnviadaCliente,
                        "PDF " + nombreArchivo + " enviado a " + correoDestino.Trim() + " (pendiente aceptación expresa).", usuarioId);
                    tx.Commit();
                }
            }
        }

        public static void DevolverACobranzasParaCorreccion(int flujoId, int usuarioId, string motivo)
        {
            ExigirEsquemaDisponible();
            int tipoUsuario = ObtenerTipoUsuarioActivo(usuarioId);
            ValidarPermisoComercial(tipoUsuario);

            int ventaId = 0, tramiteId = 0, versionActual = 1;
            using (var cn = new SqlConnection(CadenaConexion))
            {
                cn.Open();
                using (var tx = cn.BeginTransaction(IsolationLevel.Serializable))
                {
                    string estadoActual;
                    using (var cmd = new SqlCommand(@"
SELECT TOP 1 TramiteId, VentaId, VersionActual, EstadoLiquidacion
FROM dbo.GTLiquidacionIvaFlujo WITH (UPDLOCK, HOLDLOCK)
WHERE Id = @f;", cn, tx))
                    {
                        cmd.Parameters.Add("@f", SqlDbType.Int).Value = flujoId;
                        using (var rd = cmd.ExecuteReader())
                        {
                            if (!rd.Read()) throw new InvalidOperationException("Liquidación no encontrada.");
                            tramiteId = Convert.ToInt32(rd["TramiteId"]);
                            ventaId = Convert.ToInt32(rd["VentaId"]);
                            versionActual = Convert.ToInt32(rd["VersionActual"]);
                            estadoActual = Convert.ToString(rd["EstadoLiquidacion"]);
                        }
                    }

                    ValidarDevolucionACobranzas(estadoActual, motivo);

                    using (var cmdUpd = new SqlCommand(@"
UPDATE dbo.GTLiquidacionIvaVersion
SET EstadoVersion = 'RECHAZADA_CORRECCION',
    MotivoCorreccion = @motivo,
    AceptadaCliente = 0
WHERE FlujoId = @f AND VersionNumero = @ver;

UPDATE dbo.GTLiquidacionIvaFlujo
SET EstadoLiquidacion = @nuevo,
    FechaActualizacion = GETDATE()
WHERE Id = @f;", cn, tx))
                    {
                        cmdUpd.Parameters.Add("@f", SqlDbType.Int).Value = flujoId;
                        cmdUpd.Parameters.Add("@ver", SqlDbType.Int).Value = versionActual;
                        cmdUpd.Parameters.Add("@motivo", SqlDbType.NVarChar, 1000).Value = motivo.Trim();
                        cmdUpd.Parameters.Add("@nuevo", SqlDbType.NVarChar, 40).Value = PostLiquidacionIvaEstados.CorreccionSolicitada;
                        cmdUpd.ExecuteNonQuery();
                    }

                    InsertarHistorial(cn, tx, flujoId, versionActual, "COMERCIAL", "DEVOLVER_A_COBRANZAS",
                        estadoActual, PostLiquidacionIvaEstados.CorreccionSolicitada,
                        "Devuelta a Cobranzas. Motivo: " + motivo.Trim(), usuarioId);
                    RegistrarBitacoraTramite(cn, tx, tramiteId, "LIQ_IVA_DEVUELTA",
                        "Devuelta por Comercial (v" + versionActual + "): " + motivo.Trim());

                    tx.Commit();
                }
            }

            NotificacionesAutomaticasService.NotificarLiquidacionIvaDevuelta(ventaId, usuarioId, tramiteId, versionActual, motivo.Trim());
        }

        public static int RegistrarAceptacionCliente(int flujoId, int usuarioId, string nombreArchivo, byte[] archivoBytes, string observacion)
        {
            ExigirEsquemaDisponible();
            int tipoUsuario = ObtenerTipoUsuarioActivo(usuarioId);
            ValidarPermisoComercial(tipoUsuario);

            int atencionRespaldoId = 0, ventaId = 0, tramiteId = 0, versionActual = 1;
            using (var cn = new SqlConnection(CadenaConexion))
            {
                cn.Open();
                using (var tx = cn.BeginTransaction(IsolationLevel.Serializable))
                {
                    int clienteId = 0, ordenId = 0;
                    string estadoActual;
                    bool esVigente = false, aceptada = false;

                    using (var cmd = new SqlCommand(@"
SELECT TOP 1 F.TramiteId, F.OrdenId, F.VentaId, F.ClienteId, F.VersionActual, F.EstadoLiquidacion,
       V.EsVigente, V.AceptadaCliente
FROM dbo.GTLiquidacionIvaFlujo F WITH (UPDLOCK, HOLDLOCK)
INNER JOIN dbo.GTLiquidacionIvaVersion V WITH (UPDLOCK, HOLDLOCK)
    ON V.FlujoId = F.Id AND V.VersionNumero = F.VersionActual
WHERE F.Id = @f;", cn, tx))
                    {
                        cmd.Parameters.Add("@f", SqlDbType.Int).Value = flujoId;
                        using (var rd = cmd.ExecuteReader())
                        {
                            if (!rd.Read()) throw new InvalidOperationException("Liquidación no encontrada.");
                            tramiteId = Convert.ToInt32(rd["TramiteId"]);
                            ordenId = Convert.ToInt32(rd["OrdenId"]);
                            ventaId = Convert.ToInt32(rd["VentaId"]);
                            clienteId = Convert.ToInt32(rd["ClienteId"]);
                            versionActual = Convert.ToInt32(rd["VersionActual"]);
                            estadoActual = Convert.ToString(rd["EstadoLiquidacion"]);
                            esVigente = Convert.ToBoolean(rd["EsVigente"]);
                            aceptada = Convert.ToBoolean(rd["AceptadaCliente"]);
                        }
                    }

                    ValidarAceptacionCliente(estadoActual, esVigente, aceptada, nombreArchivo, archivoBytes);

                    string rutaRelativa = GuardarArchivoEnUploadsXperticia(
                        clienteId,
                        "RespaldoAcep_T" + tramiteId + "_V" + versionActual + "_" + SanitizarNombreArchivo(nombreArchivo),
                        archivoBytes);

                    atencionRespaldoId = InsertarXperticia360Atencion(
                        cn, tx, clienteId, ventaId, ordenId, usuarioId,
                        "Respaldo aceptación liquidación IVA",
                        nombreArchivo, rutaRelativa,
                        string.IsNullOrWhiteSpace(observacion)
                            ? "Respaldo de aceptación expresa del cliente sobre liquidación v" + versionActual
                            : observacion.Trim());

                    using (var cmdUpd = new SqlCommand(@"
UPDATE dbo.GTLiquidacionIvaVersion
SET AceptadaCliente = 1,
    EstadoVersion = 'ACEPTADA',
    FechaAceptacion = GETDATE(),
    UsuarioAceptacionId = @u,
    AtencionRespaldoAceptacionId = @atId,
    RutaRespaldoAceptacion = @ruta,
    ObservacionAceptacion = @obs
WHERE FlujoId = @f AND VersionNumero = @ver;

UPDATE dbo.GTLiquidacionIvaFlujo
SET EstadoLiquidacion = @nuevo,
    FechaAceptacionCliente = GETDATE(),
    UsuarioAceptacionId = @u,
    FechaActualizacion = GETDATE()
WHERE Id = @f;", cn, tx))
                    {
                        cmdUpd.Parameters.Add("@f", SqlDbType.Int).Value = flujoId;
                        cmdUpd.Parameters.Add("@ver", SqlDbType.Int).Value = versionActual;
                        cmdUpd.Parameters.Add("@u", SqlDbType.Int).Value = usuarioId;
                        cmdUpd.Parameters.Add("@atId", SqlDbType.Int).Value = atencionRespaldoId;
                        cmdUpd.Parameters.Add("@ruta", SqlDbType.NVarChar, 400).Value = rutaRelativa;
                        cmdUpd.Parameters.Add("@obs", SqlDbType.NVarChar, 1000).Value = (observacion ?? string.Empty).Trim();
                        cmdUpd.Parameters.Add("@nuevo", SqlDbType.NVarChar, 40).Value = PostLiquidacionIvaEstados.AceptadaCliente;
                        cmdUpd.ExecuteNonQuery();
                    }

                    InsertarHistorial(cn, tx, flujoId, versionActual, "COMERCIAL", "REGISTRAR_ACEPTACION_CLIENTE",
                        estadoActual, PostLiquidacionIvaEstados.AceptadaCliente,
                        "Aceptación del cliente registrada (Respaldo Cliente 360 #" + atencionRespaldoId + "). Listo para autorizar cruce.",
                        usuarioId);
                    RegistrarBitacoraTramite(cn, tx, tramiteId, "LIQ_IVA_ACEPTADA",
                        "Cliente aceptó liquidación v" + versionActual + ". Respaldo #" + atencionRespaldoId);

                    tx.Commit();
                }
            }

            NotificacionesAutomaticasService.NotificarLiquidacionIvaAceptada(ventaId, usuarioId, tramiteId, versionActual);
            return atencionRespaldoId;
        }

        // ====================================================================
        // 3. AUTORIZACIÓN DE CRUCE + COMPENSACIÓN REAL DE CARTERA + INSTRUCCIÓN DE PAGO
        // ====================================================================
        public static int AutorizarCruceYAplicarCompensacion(int flujoId, int usuarioId)
        {
            ExigirEsquemaDisponible();
            int tipoUsuario = ObtenerTipoUsuarioActivo(usuarioId);
            ValidarPermisoComercial(tipoUsuario);

            int instruccionId = 0, tramiteId = 0, ventaId = 0, versionActual = 1;
            decimal montoNetoTransferir = 0m;

            using (var cn = new SqlConnection(CadenaConexion))
            {
                cn.Open();
                using (var tx = cn.BeginTransaction(IsolationLevel.Serializable))
                {
                    int ordenId = 0, clienteId = 0, servicioId = 0;
                    string estadoLiq, estadoComp, banco, tipoCuenta, numCuenta, titular, titularDoc;
                    bool esVigente, aceptada;

                    using (var cmd = new SqlCommand(@"
SELECT TOP 1
    F.TramiteId, F.OrdenId, F.VentaId, F.ClienteId, F.ServicioId, F.VersionActual,
    F.EstadoLiquidacion, F.EstadoCompensacion,
    V.EsVigente, V.AceptadaCliente, V.ValorNetoTransferir,
    V.BancoBeneficiario, V.TipoCuentaBeneficiario, V.NumeroCuentaBeneficiario,
    ISNULL(V.BeneficiarioTitular, C.nombreRazonSocial) AS Titular,
    ISNULL(V.BeneficiarioDocumento, C.numeroIdentificacion) AS Documento
FROM dbo.GTLiquidacionIvaFlujo F WITH (UPDLOCK, HOLDLOCK)
INNER JOIN dbo.GTLiquidacionIvaVersion V WITH (UPDLOCK, HOLDLOCK)
    ON V.FlujoId = F.Id AND V.VersionNumero = F.VersionActual
INNER JOIN dbo.CLIENTES C ON C.codCliente = F.ClienteId
WHERE F.Id = @f;", cn, tx))
                    {
                        cmd.Parameters.Add("@f", SqlDbType.Int).Value = flujoId;
                        using (var rd = cmd.ExecuteReader())
                        {
                            if (!rd.Read()) throw new InvalidOperationException("No se encontró el flujo de liquidación.");
                            tramiteId = Convert.ToInt32(rd["TramiteId"]);
                            ordenId = Convert.ToInt32(rd["OrdenId"]);
                            ventaId = Convert.ToInt32(rd["VentaId"]);
                            clienteId = Convert.ToInt32(rd["ClienteId"]);
                            servicioId = Convert.ToInt32(rd["ServicioId"]);
                            versionActual = Convert.ToInt32(rd["VersionActual"]);
                            estadoLiq = Convert.ToString(rd["EstadoLiquidacion"]);
                            estadoComp = Convert.ToString(rd["EstadoCompensacion"]);
                            esVigente = Convert.ToBoolean(rd["EsVigente"]);
                            aceptada = Convert.ToBoolean(rd["AceptadaCliente"]);
                            montoNetoTransferir = Convert.ToDecimal(rd["ValorNetoTransferir"]);
                            banco = Convert.ToString(rd["BancoBeneficiario"]);
                            tipoCuenta = Convert.ToString(rd["TipoCuentaBeneficiario"]);
                            numCuenta = Convert.ToString(rd["NumeroCuentaBeneficiario"]);
                            titular = Convert.ToString(rd["Titular"]);
                            titularDoc = Convert.ToString(rd["Documento"]);
                        }
                    }

                    // Verificar que no exista ya instrucción activa
                    using (var cmdInst = new SqlCommand(
                        "SELECT COUNT(1) FROM dbo.GTLiquidacionIvaInstruccionPago WITH (UPDLOCK, HOLDLOCK) WHERE FlujoId = @f AND Estado <> 'ANULADA';", cn, tx))
                    {
                        cmdInst.Parameters.Add("@f", SqlDbType.Int).Value = flujoId;
                        if (Convert.ToInt32(cmdInst.ExecuteScalar(), CultureInfo.InvariantCulture) > 0)
                            throw new InvalidOperationException("Ya existe una instrucción de pago activa para esta liquidación.");
                    }

                    var detalle = NotasNegociacionesService.ObtenerDetalle(tramiteId);
                    var listaValidacion = new List<LiquidacionDeudaValidacionItem>();
                    var deudasAplicar = detalle != null && detalle.DeudasCartera != null
                        ? detalle.DeudasCartera.Where(d => d.Monto > 0m).ToList()
                        : new List<DeudaCarteraItem>();

                    foreach (var d in deudasAplicar)
                    {
                        if (d.IdDocumentoCartera <= 0)
                            throw new InvalidOperationException("La deuda \"" + (d.Servicio ?? "") + "\" no está vinculada a un documento de cartera válido (IdDocumentoCartera <= 0). Solicite corrección a Cobranzas.");
                        decimal saldoReal = ObtenerSaldoActualDocumentoBloqueado(cn, tx, d.IdDocumentoCartera, clienteId);
                        listaValidacion.Add(new LiquidacionDeudaValidacionItem
                        {
                            IdDocumentoCartera = d.IdDocumentoCartera,
                            NumeroDocumento = d.NumeroDocumento,
                            MontoAplicar = d.Monto,
                            SaldoActualCartera = saldoReal,
                            EsPrincipal = false
                        });
                    }

                    ValidarAutorizacionCruce(
                        estadoLiq, estadoComp, aceptada, esVigente,
                        banco, tipoCuenta, numCuenta, montoNetoTransferir, listaValidacion);

                    // Marcar en proceso dentro de la transacción atómica
                    using (var cmdProc = new SqlCommand(
                        "UPDATE dbo.GTLiquidacionIvaFlujo SET EstadoCompensacion = @est WHERE Id = @f;", cn, tx))
                    {
                        cmdProc.Parameters.Add("@f", SqlDbType.Int).Value = flujoId;
                        cmdProc.Parameters.Add("@est", SqlDbType.NVarChar, 40).Value = PostLiquidacionIvaEstados.CompEnProceso;
                        cmdProc.ExecuteNonQuery();
                    }

                    var cobranza = new CobranzaDataAccess();
                    foreach (var item in listaValidacion)
                    {
                        int idVentaOrigen;
                        int idPago = cobranza.RegistrarPago(cn, tx, new CobranzaPagoInput
                        {
                            IdDocumentoCartera = item.IdDocumentoCartera,
                            IdCliente = clienteId,
                            FechaPago = DateTime.Today,
                            MontoPagado = item.MontoAplicar,
                            MetodoPago = "COMPENSACION_DEVOLUCION",
                            Referencia = "LIQ-IVA-T" + tramiteId + "-V" + versionActual,
                            Observacion = "Compensación automática de liquidación IVA v" + versionActual + " autorizada por Comercial.",
                            UsuarioRegistro = usuarioId
                        }, out idVentaOrigen);

                        decimal saldoDespues = Math.Max(0m, Math.Round(item.SaldoActualCartera - item.MontoAplicar, 2, MidpointRounding.AwayFromZero));

                        int compDetalleId;
                        using (var cmdComp = new SqlCommand(@"
INSERT INTO dbo.GTLiquidacionIvaCompensacionDetalle
    (FlujoId, VersionNumero, IdDocumentoCartera, IdVentaOrigen, NumeroDocumento, EsDeudaPrincipal,
     SaldoAntes, MontoAplicado, SaldoDespues, IdCobranzaPago, Estado, UsuarioAplicacionId)
VALUES
    (@f, @ver, @docId, @ventaOrig, @numDoc, @princ, @antes, @aplicado, @despues, @idPago, 'APLICADA', @u);
SELECT CAST(SCOPE_IDENTITY() AS INT);", cn, tx))
                        {
                            cmdComp.Parameters.Add("@f", SqlDbType.Int).Value = flujoId;
                            cmdComp.Parameters.Add("@ver", SqlDbType.Int).Value = versionActual;
                            cmdComp.Parameters.Add("@docId", SqlDbType.Int).Value = item.IdDocumentoCartera;
                            cmdComp.Parameters.Add("@ventaOrig", SqlDbType.Int).Value = idVentaOrigen > 0 ? (object)idVentaOrigen : DBNull.Value;
                            cmdComp.Parameters.Add("@numDoc", SqlDbType.NVarChar, 100).Value = (object)item.NumeroDocumento ?? DBNull.Value;
                            cmdComp.Parameters.Add("@princ", SqlDbType.Bit).Value = item.EsPrincipal;
                            cmdComp.Parameters.Add("@antes", SqlDbType.Decimal).Value = item.SaldoActualCartera;
                            cmdComp.Parameters.Add("@aplicado", SqlDbType.Decimal).Value = item.MontoAplicar;
                            cmdComp.Parameters.Add("@despues", SqlDbType.Decimal).Value = saldoDespues;
                            cmdComp.Parameters.Add("@idPago", SqlDbType.Int).Value = idPago;
                            cmdComp.Parameters.Add("@u", SqlDbType.Int).Value = usuarioId;
                            compDetalleId = Convert.ToInt32(cmdComp.ExecuteScalar(), CultureInfo.InvariantCulture);
                        }

                        ConfiguracionContableService.ContabilizarPagoFacturaConNcEnTransaccion(
                            cn, tx, compDetalleId, clienteId, titularDoc, DateTime.Today,
                            item.MontoAplicar,
                            string.Format(CulturaEs, "Pago con NC Liq IVA T{0} V{1} Doc {2}", tramiteId, versionActual, item.NumeroDocumento ?? ("#" + item.IdDocumentoCartera)),
                            usuarioId);
                    }

                    // Crear instrucción única para Contabilidad
                    using (var cmdInsPago = new SqlCommand(@"
INSERT INTO dbo.GTLiquidacionIvaInstruccionPago
    (FlujoId, VersionAceptada, ClienteId, VentaId, OrdenId, TramiteId, ServicioId,
     MontoNetoTransferir, BancoDestino, TipoCuentaDestino, NumeroCuentaDestino, BeneficiarioNombre, BeneficiarioRucCedula,
     Estado, UsuarioGeneraId)
VALUES
    (@f, @ver, @cli, @v, @o, @t, @s, @monto, @banco, @tipo, @num, @nom, @ruc, @estConta, @u);
SELECT CAST(SCOPE_IDENTITY() AS INT);", cn, tx))
                    {
                        cmdInsPago.Parameters.Add("@f", SqlDbType.Int).Value = flujoId;
                        cmdInsPago.Parameters.Add("@ver", SqlDbType.Int).Value = versionActual;
                        cmdInsPago.Parameters.Add("@cli", SqlDbType.Int).Value = clienteId;
                        cmdInsPago.Parameters.Add("@v", SqlDbType.Int).Value = ventaId;
                        cmdInsPago.Parameters.Add("@o", SqlDbType.Int).Value = ordenId;
                        cmdInsPago.Parameters.Add("@t", SqlDbType.Int).Value = tramiteId;
                        cmdInsPago.Parameters.Add("@s", SqlDbType.Int).Value = servicioId;
                        cmdInsPago.Parameters.Add("@monto", SqlDbType.Decimal).Value = montoNetoTransferir;
                        cmdInsPago.Parameters.Add("@banco", SqlDbType.NVarChar, 120).Value = (banco ?? "").Trim();
                        cmdInsPago.Parameters.Add("@tipo", SqlDbType.NVarChar, 30).Value = (tipoCuenta ?? "").Trim();
                        cmdInsPago.Parameters.Add("@num", SqlDbType.NVarChar, 60).Value = (numCuenta ?? "").Trim();
                        cmdInsPago.Parameters.Add("@nom", SqlDbType.NVarChar, 200).Value = (titular ?? "").Trim();
                        cmdInsPago.Parameters.Add("@ruc", SqlDbType.NVarChar, 30).Value = (titularDoc ?? "").Trim();
                        cmdInsPago.Parameters.Add("@estConta", SqlDbType.NVarChar, 30).Value = PostLiquidacionIvaEstados.ContaPendiente;
                        cmdInsPago.Parameters.Add("@u", SqlDbType.Int).Value = usuarioId;
                        instruccionId = Convert.ToInt32(cmdInsPago.ExecuteScalar(), CultureInfo.InvariantCulture);
                    }

                    using (var cmdDone = new SqlCommand(@"
UPDATE dbo.GTLiquidacionIvaFlujo
SET EstadoLiquidacion = @estLiq,
    EstadoCompensacion = @estComp,
    EstadoContabilidad = @estConta,
    FechaAutorizacionCruce = GETDATE(),
    UsuarioAutorizaCruceId = @u,
    FechaActualizacion = GETDATE()
WHERE Id = @f;", cn, tx))
                    {
                        cmdDone.Parameters.Add("@f", SqlDbType.Int).Value = flujoId;
                        cmdDone.Parameters.Add("@estLiq", SqlDbType.NVarChar, 40).Value = PostLiquidacionIvaEstados.CruceAutorizado;
                        cmdDone.Parameters.Add("@estComp", SqlDbType.NVarChar, 40).Value = PostLiquidacionIvaEstados.CompAplicada;
                        cmdDone.Parameters.Add("@estConta", SqlDbType.NVarChar, 40).Value = PostLiquidacionIvaEstados.ContaPendiente;
                        cmdDone.Parameters.Add("@u", SqlDbType.Int).Value = usuarioId;
                        cmdDone.ExecuteNonQuery();
                    }

                    InsertarHistorial(cn, tx, flujoId, versionActual, "COMERCIAL", "AUTORIZAR_CRUCE_Y_COMPENSAR",
                        estadoLiq, PostLiquidacionIvaEstados.CruceAutorizado,
                        string.Format(CulturaEs, "Cruce autorizado. Documentos compensados: {0}. Instrucción de pago #{1} generada para Contabilidad por USD {2:N2}.",
                            listaValidacion.Count, instruccionId, montoNetoTransferir),
                        usuarioId);

                    RegistrarBitacoraTramite(cn, tx, tramiteId, "LIQ_IVA_CRUCE",
                        "Cruce de cartera aplicado (" + listaValidacion.Count + " doc). Instrucción Contabilidad #" + instruccionId + ".");

                    tx.Commit();
                }
            }

            NotificacionesAutomaticasService.NotificarInstruccionPagoContabilidad(
                ventaId, usuarioId, tramiteId, instruccionId, montoNetoTransferir);

            return instruccionId;
        }

        // ====================================================================
        // 4. CONTABILIDAD (BANDEJA DE PAGOS, OBSERVACIONES, REINTENTOS, FINALIZACIÓN)
        // ====================================================================
        public static DataTable ListarParaContabilidad(int usuarioId, string filtroEstado = "")
        {
            if (!EsquemaDisponible()) return new DataTable();
            int tipoUsuario = ObtenerTipoUsuarioActivo(usuarioId);
            ValidarPermisoContabilidad(tipoUsuario);

            using (var cn = new SqlConnection(CadenaConexion))
            using (var cmd = new SqlCommand(@"
SELECT
    IP.Id AS InstruccionId, IP.FlujoId, IP.VersionAceptada,
    IP.ClienteId, IP.VentaId, IP.OrdenId, IP.TramiteId, IP.ServicioId,
    S.descripcion AS ServicioDescripcion,
    ISNULL(NULLIF(LTRIM(RTRIM(SV.proceso)), ''), CAST(IP.VentaId AS NVARCHAR(20))) AS Proceso,
    IP.BeneficiarioNombre, IP.BeneficiarioRucCedula,
    IP.MontoNetoTransferir, IP.BancoDestino, IP.TipoCuentaDestino, IP.NumeroCuentaDestino,
    IP.Estado AS EstadoContabilidad,
    F.EstadoLiquidacion, F.EstadoCompensacion,
    IP.FechaGeneracion, IP.ObservacionContabilidad,
    IP.EntidadBancariaPagoCodigo, IP.ReferenciaTransferencia, IP.FechaTransferencia, IP.MontoTransferidoConfirmado,
    ISNULL(IP.IdAsientoContable, 0) AS IdAsientoContable,
    ISNULL(V.AtencionPdfId, 0) AS AtencionPdfId,
    ISNULL(V.AtencionRespaldoAceptacionId, 0) AS AtencionRespaldoAceptacionId,
    ISNULL(IP.AtencionComprobantePagoId, 0) AS AtencionComprobantePagoId
FROM dbo.GTLiquidacionIvaInstruccionPago IP
INNER JOIN dbo.GTLiquidacionIvaFlujo F ON F.Id = IP.FlujoId
INNER JOIN dbo.GTLiquidacionIvaVersion V ON V.FlujoId = F.Id AND V.VersionNumero = IP.VersionAceptada
INNER JOIN dbo.GTSERVICIOS S ON S.idServicio = IP.ServicioId
LEFT JOIN dbo.GTCLIENTESSERVICIOS SV ON SV.sec = IP.VentaId
WHERE IP.Estado <> 'ANULADA'
  AND (@est = '' OR IP.Estado = @est)
ORDER BY CASE WHEN IP.Estado IN ('PAGO_PENDIENTE','PAGO_AUTORIZADO','TRANSFERENCIA_FALLIDA') THEN 0 ELSE 1 END,
         IP.FechaGeneracion DESC, IP.Id DESC;", cn))
            {
                cmd.Parameters.Add("@est", SqlDbType.NVarChar, 30).Value = (filtroEstado ?? string.Empty).Trim();
                var dt = new DataTable();
                new SqlDataAdapter(cmd).Fill(dt);
                return dt;
            }
        }

        public static DataTable ListarBancosPagadores()
        {
            using (var cn = new SqlConnection(CadenaConexion))
            using (var cmd = new SqlCommand(@"
SELECT codigo, descripcion + ' - ' + ISNULL(numCuenta, '') AS NombreBanco, ISNULL(cuentaContable, '') AS CuentaContable
FROM dbo.ENTIDADESBANCARIAS
WHERE ISNULL(estado, 1) = 1
  AND UPPER(ISNULL(descripcion, '')) NOT LIKE '%TARJETA%'
  AND UPPER(ISNULL(descripcion, '')) NOT LIKE '%CXP%'
  AND UPPER(ISNULL(descripcion, '')) NOT LIKE '%CRUCE%'
ORDER BY descripcion;", cn))
            {
                var dt = new DataTable();
                new SqlDataAdapter(cmd).Fill(dt);
                return dt;
            }
        }

        public static DataTable ListarIntentosTransferencia(int instruccionId)
        {
            if (instruccionId <= 0 || !EsquemaDisponible()) return new DataTable();
            using (var cn = new SqlConnection(CadenaConexion))
            using (var cmd = new SqlCommand(@"
SELECT I.NumeroIntento, I.Resultado, ISNULL(E.descripcion, '') AS BancoPagador,
       I.Referencia, I.FechaOperacion, I.MontoIntentado, I.MotivoFallo,
       ISNULL(U.usu_nombre, 'Sistema') AS UsuarioNombre
FROM dbo.GTLiquidacionIvaIntentoTransferencia I
LEFT JOIN dbo.ENTIDADESBANCARIAS E ON E.codigo = I.EntidadBancariaCodigo
LEFT JOIN dbo.Usuario U ON U.usu_secuencial = I.UsuarioId
WHERE I.InstruccionPagoId = @id
ORDER BY I.NumeroIntento DESC, I.Id DESC;", cn))
            {
                cmd.Parameters.Add("@id", SqlDbType.Int).Value = instruccionId;
                var dt = new DataTable();
                new SqlDataAdapter(cmd).Fill(dt);
                return dt;
            }
        }

        public static void CambiarEstadoContabilidad(int instruccionId, int usuarioId, string nuevoEstado, string observacion)
        {
            ExigirEsquemaDisponible();
            int tipoUsuario = ObtenerTipoUsuarioActivo(usuarioId);
            ValidarPermisoContabilidad(tipoUsuario);

            int ventaId = 0, tramiteId = 0;
            using (var cn = new SqlConnection(CadenaConexion))
            {
                cn.Open();
                using (var tx = cn.BeginTransaction(IsolationLevel.Serializable))
                {
                    int flujoId, version;
                    string estadoActual;
                    using (var cmd = new SqlCommand(@"
SELECT TOP 1 FlujoId, VersionAceptada, VentaId, TramiteId, Estado
FROM dbo.GTLiquidacionIvaInstruccionPago WITH (UPDLOCK, HOLDLOCK)
WHERE Id = @id AND Estado <> 'ANULADA';", cn, tx))
                    {
                        cmd.Parameters.Add("@id", SqlDbType.Int).Value = instruccionId;
                        using (var rd = cmd.ExecuteReader())
                        {
                            if (!rd.Read()) throw new InvalidOperationException("Instrucción de pago no encontrada.");
                            flujoId = Convert.ToInt32(rd["FlujoId"]);
                            version = Convert.ToInt32(rd["VersionAceptada"]);
                            ventaId = Convert.ToInt32(rd["VentaId"]);
                            tramiteId = Convert.ToInt32(rd["TramiteId"]);
                            estadoActual = Convert.ToString(rd["Estado"]);
                        }
                    }

                    ValidarTransicionContabilidad(estadoActual, nuevoEstado, observacion);

                    using (var cmdUpd = new SqlCommand(@"
UPDATE dbo.GTLiquidacionIvaInstruccionPago
SET Estado = @nuevo,
    ObservacionContabilidad = @obs,
    UsuarioRevisaContabilidadId = @u,
    FechaRevisionContabilidad = GETDATE(),
    UsuarioAutorizaPagoId = CASE WHEN @nuevo = 'PAGO_AUTORIZADO' THEN @u ELSE UsuarioAutorizaPagoId END,
    FechaAutorizacionPago = CASE WHEN @nuevo = 'PAGO_AUTORIZADO' THEN GETDATE() ELSE FechaAutorizacionPago END
WHERE Id = @id;

UPDATE dbo.GTLiquidacionIvaFlujo
SET EstadoContabilidad = @nuevo,
    FechaActualizacion = GETDATE()
WHERE Id = @f;", cn, tx))
                    {
                        cmdUpd.Parameters.Add("@id", SqlDbType.Int).Value = instruccionId;
                        cmdUpd.Parameters.Add("@f", SqlDbType.Int).Value = flujoId;
                        cmdUpd.Parameters.Add("@nuevo", SqlDbType.NVarChar, 30).Value = nuevoEstado;
                        cmdUpd.Parameters.Add("@obs", SqlDbType.NVarChar, 1000).Value = (observacion ?? string.Empty).Trim();
                        cmdUpd.Parameters.Add("@u", SqlDbType.Int).Value = usuarioId;
                        cmdUpd.ExecuteNonQuery();
                    }

                    InsertarHistorial(cn, tx, flujoId, version, "CONTABILIDAD", "CAMBIO_ESTADO_" + nuevoEstado,
                        estadoActual, nuevoEstado, string.IsNullOrWhiteSpace(observacion) ? nuevoEstado : observacion.Trim(), usuarioId);
                    tx.Commit();
                }
            }

            if (nuevoEstado == PostLiquidacionIvaEstados.ContaObservado)
                NotificacionesAutomaticasService.NotificarPagoLiquidacionObservado(ventaId, usuarioId, tramiteId, instruccionId, observacion);
        }

        public static void RegistrarIntentoTransferenciaFallida(int instruccionId, int usuarioId, int? entidadBancariaCodigo, string motivo)
        {
            ExigirEsquemaDisponible();
            int tipoUsuario = ObtenerTipoUsuarioActivo(usuarioId);
            ValidarPermisoContabilidad(tipoUsuario);
            if (string.IsNullOrWhiteSpace(motivo))
                throw new InvalidOperationException("Indique el motivo del fallo de la transferencia.");

            int ventaId = 0, tramiteId = 0;
            using (var cn = new SqlConnection(CadenaConexion))
            {
                cn.Open();
                using (var tx = cn.BeginTransaction(IsolationLevel.Serializable))
                {
                    int flujoId, version;
                    decimal monto;
                    string estadoActual;

                    using (var cmd = new SqlCommand(@"
SELECT TOP 1 FlujoId, VersionAceptada, VentaId, TramiteId, MontoNetoTransferir, Estado
FROM dbo.GTLiquidacionIvaInstruccionPago WITH (UPDLOCK, HOLDLOCK)
WHERE Id = @id AND Estado <> 'ANULADA';", cn, tx))
                    {
                        cmd.Parameters.Add("@id", SqlDbType.Int).Value = instruccionId;
                        using (var rd = cmd.ExecuteReader())
                        {
                            if (!rd.Read()) throw new InvalidOperationException("Instrucción de pago no encontrada.");
                            flujoId = Convert.ToInt32(rd["FlujoId"]);
                            version = Convert.ToInt32(rd["VersionAceptada"]);
                            ventaId = Convert.ToInt32(rd["VentaId"]);
                            tramiteId = Convert.ToInt32(rd["TramiteId"]);
                            monto = Convert.ToDecimal(rd["MontoNetoTransferir"]);
                            estadoActual = Convert.ToString(rd["Estado"]);
                        }
                    }

                    ValidarTransicionContabilidad(estadoActual, PostLiquidacionIvaEstados.ContaTransferenciaFallida, motivo);

                    int siguienteIntento = ObtenerSiguienteNumeroIntento(cn, tx, instruccionId);
                    using (var cmdInt = new SqlCommand(@"
INSERT INTO dbo.GTLiquidacionIvaIntentoTransferencia
    (InstruccionPagoId, NumeroIntento, Resultado, EntidadBancariaCodigo, MontoIntentado, MotivoFallo, UsuarioId)
VALUES
    (@id, @num, 'FALLIDA', @banco, @monto, @motivo, @u);

UPDATE dbo.GTLiquidacionIvaInstruccionPago
SET Estado = 'TRANSFERENCIA_FALLIDA',
    ObservacionContabilidad = @motivo
WHERE Id = @id;

UPDATE dbo.GTLiquidacionIvaFlujo
SET EstadoContabilidad = 'TRANSFERENCIA_FALLIDA',
    FechaActualizacion = GETDATE()
WHERE Id = @f;", cn, tx))
                    {
                        cmdInt.Parameters.Add("@id", SqlDbType.Int).Value = instruccionId;
                        cmdInt.Parameters.Add("@f", SqlDbType.Int).Value = flujoId;
                        cmdInt.Parameters.Add("@num", SqlDbType.Int).Value = siguienteIntento;
                        cmdInt.Parameters.Add("@banco", SqlDbType.Int).Value = entidadBancariaCodigo.HasValue && entidadBancariaCodigo.Value > 0 ? (object)entidadBancariaCodigo.Value : DBNull.Value;
                        cmdInt.Parameters.Add("@monto", SqlDbType.Decimal).Value = monto;
                        cmdInt.Parameters.Add("@motivo", SqlDbType.NVarChar, 1000).Value = motivo.Trim();
                        cmdInt.Parameters.Add("@u", SqlDbType.Int).Value = usuarioId;
                        cmdInt.ExecuteNonQuery();
                    }

                    InsertarHistorial(cn, tx, flujoId, version, "CONTABILIDAD", "TRANSFERENCIA_FALLIDA",
                        estadoActual, PostLiquidacionIvaEstados.ContaTransferenciaFallida,
                        "Intento #" + siguienteIntento + " fallido (sin re-compensar cartera): " + motivo.Trim(), usuarioId);

                    tx.Commit();
                }
            }

            NotificacionesAutomaticasService.NotificarPagoLiquidacionObservado(ventaId, usuarioId, tramiteId, instruccionId, "Transferencia fallida: " + motivo.Trim());
        }

        public static int ConfirmarTransferenciaRealizada(
            int instruccionId,
            int usuarioId,
            int entidadBancariaCodigo,
            string referencia,
            DateTime fechaTransferencia,
            decimal montoConfirmado,
            string nombreComprobante,
            byte[] comprobanteBytes,
            string observacion)
        {
            ExigirEsquemaDisponible();
            int tipoUsuario = ObtenerTipoUsuarioActivo(usuarioId);
            ValidarPermisoContabilidad(tipoUsuario);

            int atencionComprobanteId = 0, ventaId = 0, tramiteId = 0, versionActual = 1;
            using (var cn = new SqlConnection(CadenaConexion))
            {
                cn.Open();
                using (var tx = cn.BeginTransaction(IsolationLevel.Serializable))
                {
                    int flujoId, clienteId, ordenId, idAsientoExistente = 0;
                    decimal montoInstruccion;
                    string estadoActual, rucBeneficiario = "", modalidadDevolucion = "";

                    using (var cmd = new SqlCommand(@"
SELECT TOP 1
    IP.FlujoId, IP.VersionAceptada, IP.ClienteId, IP.VentaId, IP.OrdenId, IP.TramiteId,
    IP.MontoNetoTransferir, IP.Estado, ISNULL(IP.BeneficiarioRucCedula, '') AS BeneficiarioRucCedula,
    ISNULL(IP.IdAsientoContable, 0) AS IdAsientoContable,
    ISNULL((
        SELECT TOP 1 L.ModalidadDevolucion
        FROM dbo.GTLiquidacionDevolucion L
        WHERE L.OrdenId = IP.OrdenId AND L.Estado IN ('ACEPTADA', 'CERRADA')
        ORDER BY L.Id DESC
    ), '') AS ModalidadDevolucion
FROM dbo.GTLiquidacionIvaInstruccionPago IP WITH (UPDLOCK, HOLDLOCK)
WHERE IP.Id = @id AND IP.Estado <> 'ANULADA';", cn, tx))
                    {
                        cmd.Parameters.Add("@id", SqlDbType.Int).Value = instruccionId;
                        using (var rd = cmd.ExecuteReader())
                        {
                            if (!rd.Read()) throw new InvalidOperationException("Instrucción de pago no encontrada.");
                            flujoId = Convert.ToInt32(rd["FlujoId"]);
                            versionActual = Convert.ToInt32(rd["VersionAceptada"]);
                            clienteId = Convert.ToInt32(rd["ClienteId"]);
                            ventaId = Convert.ToInt32(rd["VentaId"]);
                            ordenId = Convert.ToInt32(rd["OrdenId"]);
                            tramiteId = Convert.ToInt32(rd["TramiteId"]);
                            montoInstruccion = Convert.ToDecimal(rd["MontoNetoTransferir"]);
                            estadoActual = Convert.ToString(rd["Estado"]);
                            rucBeneficiario = Convert.ToString(rd["BeneficiarioRucCedula"]);
                            idAsientoExistente = Convert.ToInt32(rd["IdAsientoContable"]);
                            modalidadDevolucion = Convert.ToString(rd["ModalidadDevolucion"]);
                        }
                    }

                    ValidarConfirmacionTransferencia(
                        estadoActual, montoInstruccion, montoConfirmado,
                        entidadBancariaCodigo, referencia, fechaTransferencia,
                        nombreComprobante, comprobanteBytes);

                    // Contabilización atómica ANTES de subir el comprobante a OneDrive:
                    // si falta configuración, cuenta oficial o la modalidad no tiene pasivo previo,
                    // se revierte la transacción sin dejar archivos huérfanos.
                    var resAsiento = AspxMvc.Clases.ConfiguracionContableService.ContabilizarPagoClienteEnTransaccion(
                        cn, tx,
                        instruccionId,
                        clienteId,
                        rucBeneficiario,
                        fechaTransferencia,
                        montoInstruccion,
                        entidadBancariaCodigo,
                        modalidadDevolucion,
                        referencia.Trim(),
                        usuarioId,
                        "Usuario #" + usuarioId);

                    if (!resAsiento.Exito)
                        throw new InvalidOperationException(resAsiento.Mensaje);

                    int idAsientoContable = 0;
                    if (!int.TryParse(resAsiento.NumAsiento, out idAsientoContable) || idAsientoContable <= 0)
                        idAsientoContable = idAsientoExistente;

                    if (idAsientoContable <= 0)
                        throw new InvalidOperationException("No se pudo obtener un identificador válido de asiento contable.");

                    string rutaRelativa = GuardarArchivoEnUploadsXperticia(
                        clienteId,
                        "ComprobantePago_T" + tramiteId + "_Inst" + instruccionId + "_" + SanitizarNombreArchivo(nombreComprobante),
                        comprobanteBytes);

                    atencionComprobanteId = InsertarXperticia360Atencion(
                        cn, tx, clienteId, ventaId, ordenId, usuarioId,
                        "Comprobante transferencia liquidación IVA",
                        nombreComprobante, rutaRelativa,
                        string.IsNullOrWhiteSpace(observacion)
                            ? string.Format(CulturaEs, "Transferencia bancaria Ref. {0} por USD {1:N2} ({2:dd/MM/yyyy}).", referencia.Trim(), montoConfirmado, fechaTransferencia)
                            : observacion.Trim());

                    int intento = ObtenerSiguienteNumeroIntento(cn, tx, instruccionId);
                    using (var cmdClose = new SqlCommand(@"
INSERT INTO dbo.GTLiquidacionIvaIntentoTransferencia
    (InstruccionPagoId, NumeroIntento, Resultado, EntidadBancariaCodigo, Referencia, FechaOperacion, MontoIntentado, RutaComprobante, AtencionComprobanteId, UsuarioId)
VALUES
    (@id, @intento, 'EXITOSA', @banco, @ref, @fechaOp, @monto, @ruta, @atId, @u);

UPDATE dbo.GTLiquidacionIvaInstruccionPago
SET Estado = 'TRANSFERENCIA_REALIZADA',
    EntidadBancariaPagoCodigo = @banco,
    ReferenciaTransferencia = @ref,
    FechaTransferencia = @fechaTrf,
    MontoTransferidoConfirmado = @monto,
    AtencionComprobantePagoId = @atId,
    RutaComprobantePago = @ruta,
    UsuarioConfirmaTransferenciaId = @u,
    FechaConfirmacionTransferencia = GETDATE(),
    ObservacionContabilidad = @obs,
    IdAsientoContable = @idAsiento
WHERE Id = @id;

UPDATE dbo.GTLiquidacionIvaFlujo
SET EstadoContabilidad = 'TRANSFERENCIA_REALIZADA',
    EstadoLiquidacion = 'FINALIZADO',
    FechaFinalizacion = GETDATE(),
    UsuarioFinalizacionId = @u,
    FechaActualizacion = GETDATE()
WHERE Id = @f;

UPDATE dbo.GTSEGUIMIENTOTRAMITES
SET estadoCrm = 'FINALIZADO',
    activo = 0,
    fechaAcreditacionFinal = COALESCE(fechaAcreditacionFinal, @fechaTrf),
    fechaActualizacion = GETDATE()
WHERE sec = @t;

UPDATE dbo.GTORDENESDEVOLUCIONES
SET Estado = 'FINALIZADO',
    ActualizadoPor = @u,
    FechaActualizacion = GETDATE()
WHERE Id = @o OR VentaId = @v;", cn, tx))
                    {
                        cmdClose.Parameters.Add("@id", SqlDbType.Int).Value = instruccionId;
                        cmdClose.Parameters.Add("@f", SqlDbType.Int).Value = flujoId;
                        cmdClose.Parameters.Add("@intento", SqlDbType.Int).Value = intento;
                        cmdClose.Parameters.Add("@banco", SqlDbType.Int).Value = entidadBancariaCodigo;
                        cmdClose.Parameters.Add("@ref", SqlDbType.NVarChar, 120).Value = referencia.Trim();
                        cmdClose.Parameters.Add("@fechaOp", SqlDbType.DateTime).Value = fechaTransferencia;
                        cmdClose.Parameters.Add("@fechaTrf", SqlDbType.Date).Value = fechaTransferencia.Date;
                        cmdClose.Parameters.Add("@monto", SqlDbType.Decimal).Value = montoConfirmado;
                        cmdClose.Parameters.Add("@ruta", SqlDbType.NVarChar, 400).Value = rutaRelativa;
                        cmdClose.Parameters.Add("@atId", SqlDbType.Int).Value = atencionComprobanteId;
                        cmdClose.Parameters.Add("@u", SqlDbType.Int).Value = usuarioId;
                        cmdClose.Parameters.Add("@obs", SqlDbType.NVarChar, 1000).Value = (observacion ?? string.Empty).Trim();
                        cmdClose.Parameters.Add("@idAsiento", SqlDbType.Int).Value = idAsientoContable;
                        cmdClose.Parameters.Add("@t", SqlDbType.Int).Value = tramiteId;
                        cmdClose.Parameters.Add("@o", SqlDbType.Int).Value = ordenId;
                        cmdClose.Parameters.Add("@v", SqlDbType.Int).Value = ventaId;
                        cmdClose.ExecuteNonQuery();
                    }

                    InsertarHistorial(cn, tx, flujoId, versionActual, "CONTABILIDAD", "CONFIRMAR_TRANSFERENCIA_Y_FINALIZAR",
                        estadoActual, PostLiquidacionIvaEstados.Finalizado,
                        string.Format(CulturaEs, "Transferencia confirmada Ref. {0} por USD {1:N2} (Comprobante #{2}, Asiento #{3}). Flujo cerrado como FINALIZADO.",
                            referencia.Trim(), montoConfirmado, atencionComprobanteId, idAsientoContable),
                        usuarioId);

                    RegistrarBitacoraTramite(cn, tx, tramiteId, "LIQ_IVA_FINALIZADA",
                        "Pago confirmado por Contabilidad Ref. " + referencia.Trim() + ". Trámite FINALIZADO.");

                    tx.Commit();
                }
            }

            NotificacionesAutomaticasService.NotificarTransferenciaFinalizada(ventaId, usuarioId, tramiteId, instruccionId, referencia.Trim());
            return atencionComprobanteId;
        }

        // ====================================================================
        // HELPERS PRIVADOS
        // ====================================================================
        private static decimal ObtenerSaldoActualDocumentoBloqueado(SqlConnection cn, SqlTransaction tx, int idDocumentoCartera, int clienteId)
        {
            using (var cmd = new SqlCommand(@"
SELECT TOP 1 ISNULL(SaldoPendiente, 0)
FROM dbo.CobranzaDocumento WITH (UPDLOCK, ROWLOCK)
WHERE IdDocumentoCartera = @doc AND IdCliente = @cli;", cn, tx))
            {
                cmd.Parameters.Add("@doc", SqlDbType.Int).Value = idDocumentoCartera;
                cmd.Parameters.Add("@cli", SqlDbType.Int).Value = clienteId;
                object res = cmd.ExecuteScalar();
                if (res == null || res == DBNull.Value)
                    throw new InvalidOperationException("El documento de cartera #" + idDocumentoCartera + " no existe o no pertenece al cliente.");
                return Convert.ToDecimal(res, CultureInfo.InvariantCulture);
            }
        }

        private static int ObtenerSiguienteNumeroIntento(SqlConnection cn, SqlTransaction tx, int instruccionId)
        {
            using (var cmd = new SqlCommand(
                "SELECT ISNULL(MAX(NumeroIntento), 0) + 1 FROM dbo.GTLiquidacionIvaIntentoTransferencia WHERE InstruccionPagoId = @id;", cn, tx))
            {
                cmd.Parameters.Add("@id", SqlDbType.Int).Value = instruccionId;
                return Convert.ToInt32(cmd.ExecuteScalar(), CultureInfo.InvariantCulture);
            }
        }

        private static int ResolverVendedorAsignado(SqlConnection cn, SqlTransaction tx, int ventaId)
        {
            if (ventaId <= 0) return 0;
            using (var cmd = new SqlCommand(@"
SELECT TOP 1 COALESCE(U1.usu_secuencial, U2.usu_secuencial, 0)
FROM dbo.GTCLIENTESSERVICIOS S
LEFT JOIN dbo.VENDEDOR VE ON VE.idUsuario = S.idVendedor1 OR VE.sec = S.idVendedor1
LEFT JOIN dbo.Usuario U1 ON U1.usu_secuencial = ISNULL(VE.idUsuario, S.idVendedor1) AND U1.usu_estado = 'A'
LEFT JOIN dbo.Usuario U2 ON U2.usu_secuencial = S.idUser AND U2.usu_estado = 'A'
WHERE S.sec = @v;", cn, tx))
            {
                cmd.Parameters.Add("@v", SqlDbType.Int).Value = ventaId;
                object res = cmd.ExecuteScalar();
                return res == null || res == DBNull.Value ? 0 : Convert.ToInt32(res, CultureInfo.InvariantCulture);
            }
        }

        private static string GuardarArchivoEnUploadsXperticia(int clienteId, string nombreSeguro, byte[] contenido)
        {
            string archivoUnico = DateTime.Now.ToString("yyyyMMddHHmmssfff", CultureInfo.InvariantCulture) + "_" + nombreSeguro;
            return AspxMvc.Clases.OneDriveStorageService.SubirBytesCliente(clienteId, "DEVOLUCIONES", archivoUnico, contenido);
        }

        private static int InsertarXperticia360Atencion(
            SqlConnection cn, SqlTransaction tx, int clienteId, int ventaId, int ordenId, int usuarioId,
            string tipoAtencion, string nombreOriginal, string rutaRelativa, string comentario)
        {
            string nombreSeg = Path.GetFileName(nombreOriginal ?? "archivo.pdf");
            using (var cmd = new SqlCommand(@"
INSERT INTO dbo.Xperticia360Atencion
    (ClienteId, UsuarioId, FechaAtencion, TipoAtencion, Estado, Comentario, ArchivoNombre, ArchivoRuta, ArchivoTipo)
VALUES
    (@cli, @u, GETDATE(), @tipo, 'RESUELTO', @com, @nom, @ruta, @mime);
SELECT CAST(SCOPE_IDENTITY() AS INT);", cn, tx))
            {
                cmd.Parameters.Add("@cli", SqlDbType.Int).Value = clienteId;
                cmd.Parameters.Add("@u", SqlDbType.Int).Value = usuarioId;
                cmd.Parameters.Add("@tipo", SqlDbType.NVarChar, 100).Value = (tipoAtencion ?? "Atención liquidación IVA").Length > 100
                    ? tipoAtencion.Substring(0, 100)
                    : (tipoAtencion ?? "Atención liquidación IVA");
                cmd.Parameters.Add("@com", SqlDbType.NVarChar, 2000).Value = comentario ?? string.Empty;
                cmd.Parameters.Add("@nom", SqlDbType.NVarChar, 260).Value = nombreSeg;
                cmd.Parameters.Add("@ruta", SqlDbType.NVarChar, 500).Value = rutaRelativa ?? string.Empty;
                cmd.Parameters.Add("@mime", SqlDbType.NVarChar, 100).Value = System.Web.MimeMapping.GetMimeMapping(nombreSeg);
                return Convert.ToInt32(cmd.ExecuteScalar(), CultureInfo.InvariantCulture);
            }
        }

        private static void InsertarHistorial(
            SqlConnection cn, SqlTransaction tx, int flujoId, int versionNumero, string areaActor,
            string accion, string estadoAnterior, string estadoNuevo, string detalle, int usuarioId)
        {
            using (var cmd = new SqlCommand(@"
INSERT INTO dbo.GTLiquidacionIvaHistorial
    (FlujoId, VersionNumero, AreaActor, Accion, EstadoAnterior, EstadoNuevo, Detalle, UsuarioId)
VALUES
    (@f, @ver, @area, @acc, @ant, @nvo, @det, @u);", cn, tx))
            {
                cmd.Parameters.Add("@f", SqlDbType.Int).Value = flujoId;
                cmd.Parameters.Add("@ver", SqlDbType.Int).Value = versionNumero;
                cmd.Parameters.Add("@area", SqlDbType.NVarChar, 30).Value = areaActor;
                cmd.Parameters.Add("@acc", SqlDbType.NVarChar, 60).Value = accion;
                cmd.Parameters.Add("@ant", SqlDbType.NVarChar, 60).Value = (object)estadoAnterior ?? DBNull.Value;
                cmd.Parameters.Add("@nvo", SqlDbType.NVarChar, 60).Value = (object)estadoNuevo ?? DBNull.Value;
                cmd.Parameters.Add("@det", SqlDbType.NVarChar, 2000).Value = detalle ?? string.Empty;
                cmd.Parameters.Add("@u", SqlDbType.Int).Value = usuarioId;
                cmd.ExecuteNonQuery();
            }
        }

        private static void RegistrarBitacoraTramite(SqlConnection cn, SqlTransaction tx, int tramiteId, string tipo, string mensaje)
        {
            using (var cmd = new SqlCommand(@"
IF OBJECT_ID('dbo.GTSEGUIMIENTOTRAMITESLOG', 'U') IS NOT NULL
    INSERT INTO dbo.GTSEGUIMIENTOTRAMITESLOG (idSeguimiento, tipo, mensaje) VALUES (@t, @tipo, @msg);", cn, tx))
            {
                cmd.Parameters.Add("@t", SqlDbType.Int).Value = tramiteId;
                cmd.Parameters.Add("@tipo", SqlDbType.NVarChar, 50).Value = tipo;
                cmd.Parameters.Add("@msg", SqlDbType.NVarChar, 1500).Value = mensaje ?? string.Empty;
                cmd.ExecuteNonQuery();
            }
        }

        private static string FormatearCuerpoCorreoHtml(string texto)
        {
            if (string.IsNullOrWhiteSpace(texto))
                return "<p>Estimado/a cliente,</p><p>Adjuntamos el detalle formal de liquidación correspondiente a su trámite de devolución de IVA para su revisión y aceptación.</p><p>Quedamos atentos a su confirmación.</p>";

            string limpio = texto.Trim();
            if (limpio.IndexOf('<') >= 0 && limpio.IndexOf('>') > limpio.IndexOf('<'))
                return limpio;

            var sb = new System.Text.StringBuilder();
            string[] lineas = limpio.Replace("\r\n", "\n").Split('\n');
            foreach (string linea in lineas)
            {
                string l = (linea ?? string.Empty).Trim();
                if (l.Length == 0) continue;
                sb.Append("<p>").Append(System.Web.HttpUtility.HtmlEncode(l)).Append("</p>");
            }
            return sb.Length > 0 ? sb.ToString() : ("<p>" + System.Web.HttpUtility.HtmlEncode(limpio) + "</p>");
        }

        private static string SanitizarNombreArchivo(string nombre)
        {
            string baseNom = Path.GetFileName(nombre ?? "archivo.dat");
            return Regex.Replace(baseNom, @"[^A-Za-z0-9._-]", "_");
        }

        private static FlujoPostLiquidacionResumenDto MapearResumen(IDataRecord rd)
        {
            return new FlujoPostLiquidacionResumenDto
            {
                FlujoId = Convert.ToInt32(rd["FlujoId"]),
                TramiteId = Convert.ToInt32(rd["TramiteId"]),
                OrdenId = Convert.ToInt32(rd["OrdenId"]),
                VentaId = Convert.ToInt32(rd["VentaId"]),
                ClienteId = Convert.ToInt32(rd["ClienteId"]),
                ServicioId = Convert.ToInt32(rd["ServicioId"]),
                VersionActual = Convert.ToInt32(rd["VersionActual"]),
                EstadoLiquidacion = Convert.ToString(rd["EstadoLiquidacion"]),
                EstadoCompensacion = Convert.ToString(rd["EstadoCompensacion"]),
                EstadoContabilidad = Convert.ToString(rd["EstadoContabilidad"]),
                AtencionPdfId = Convert.ToInt32(rd["AtencionPdfId"]),
                AtencionRespaldoAceptacionId = Convert.ToInt32(rd["AtencionRespaldoAceptacionId"]),
                AtencionComprobantePagoId = Convert.ToInt32(rd["AtencionComprobantePagoId"]),
                MotivoCorreccion = Convert.ToString(rd["MotivoCorreccion"]),
                ObservacionContabilidad = Convert.ToString(rd["ObservacionContabilidad"]),
                ValorNetoTransferir = rd["ValorNetoTransferir"] == DBNull.Value ? 0m : Convert.ToDecimal(rd["ValorNetoTransferir"]),
                BancoBeneficiario = Convert.ToString(rd["BancoBeneficiario"]),
                TipoCuentaBeneficiario = Convert.ToString(rd["TipoCuentaBeneficiario"]),
                NumeroCuentaBeneficiario = Convert.ToString(rd["NumeroCuentaBeneficiario"]),
                AceptadaCliente = rd["AceptadaCliente"] != DBNull.Value && Convert.ToBoolean(rd["AceptadaCliente"]),
                InstruccionPagoId = Convert.ToInt32(rd["InstruccionPagoId"])
            };
        }
    }
}
