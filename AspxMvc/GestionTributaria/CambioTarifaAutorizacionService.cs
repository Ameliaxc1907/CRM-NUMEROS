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
    public sealed class BorradorVentaTarifaDto
    {
        public string CondicionPago { get; set; }
        public decimal DescuentoPorcentaje { get; set; }
        public decimal CargoExtra { get; set; }
        public decimal PorcentajeIva { get; set; }
        public bool NegociacionConNumeros { get; set; }
        public string Detalle { get; set; }
        public string Especificaciones { get; set; }
        public string FechaVentaIso { get; set; }
    }

    public sealed class SolicitudCambioTarifaDto
    {
        public int SolicitudId { get; set; }
        public int VentaId { get; set; }
        public int OrdenId { get; set; }
        public int ClienteId { get; set; }
        public string ClienteNombre { get; set; }
        public string ClienteIdentificacion { get; set; }
        public int ServicioId { get; set; }
        public string ServicioNombre { get; set; }
        public string PeriodoFiscal { get; set; }
        public decimal ValorRecuperableBase { get; set; }
        public decimal ValorRecuperableActualOrden { get; set; }
        public decimal TarifaOriginal { get; set; }
        public decimal PorcentajeIva { get; set; }
        public decimal HonorariosOriginalesBase { get; set; }
        public decimal HonorariosOriginalesIva { get; set; }
        public decimal HonorariosOriginalesTotal { get; set; }
        public decimal TarifaSolicitada { get; set; }
        public decimal HonorariosSolicitadosBase { get; set; }
        public decimal HonorariosSolicitadosIva { get; set; }
        public decimal HonorariosSolicitadosTotal { get; set; }
        public decimal DiferenciaTotal { get; set; }
        public string MotivoSolicitud { get; set; }
        public int UsuarioSolicitanteId { get; set; }
        public string UsuarioSolicitanteNombre { get; set; }
        public DateTime FechaSolicitud { get; set; }
        public string FechaSolicitudTexto { get; set; }
        public string Estado { get; set; }
        public int? UsuarioResolucionId { get; set; }
        public string UsuarioResolucionNombre { get; set; }
        public DateTime? FechaResolucion { get; set; }
        public string FechaResolucionTexto { get; set; }
        public string MotivoRechazo { get; set; }
        public decimal? TarifaAutorizada { get; set; }
        public int Ronda { get; set; }
        public int? SolicitudAnteriorId { get; set; }
        public decimal? TarifaContrapropuesta { get; set; }
        public decimal? HonorariosContrapropuestaBase { get; set; }
        public decimal? HonorariosContrapropuestaIva { get; set; }
        public decimal? HonorariosContrapropuestaTotal { get; set; }
        public string MotivoContrapropuesta { get; set; }
        public int? UsuarioContrapropuestaId { get; set; }
        public string UsuarioContrapropuestaNombre { get; set; }
        public DateTime? FechaContrapropuesta { get; set; }
        public string FechaContrapropuestaTexto { get; set; }
        public string RespuestaCliente { get; set; }
        public int? UsuarioRespuestaClienteId { get; set; }
        public string UsuarioRespuestaClienteNombre { get; set; }
        public DateTime? FechaRespuestaCliente { get; set; }
        public string FechaRespuestaClienteTexto { get; set; }
        public string MotivoRespuestaCliente { get; set; }
        public BorradorVentaTarifaDto Borrador { get; set; }
        public bool PuedeResolverUsuarioActual { get; set; }
        public string MotivoBloqueoResolucion { get; set; }
        [System.Web.Script.Serialization.ScriptIgnore]
        public List<SolicitudCambioTarifaDto> HistorialRondas { get; set; }
    }

    public sealed class ResumenEstadoTarifaVentaDto
    {
        public decimal TarifaOriginalTabla { get; set; }
        public decimal TarifaAplicable { get; set; }
        public bool TieneTarifaAutorizada { get; set; }
        public bool TieneSolicitudPendiente { get; set; }
        public bool TieneContrapropuestaPendiente { get; set; }
        public bool EstaCerradaSinVenta { get; set; }
        public SolicitudCambioTarifaDto UltimaSolicitud { get; set; }
        public List<SolicitudCambioTarifaDto> HistorialRondas { get; set; }
    }

    /// <summary>
    /// Gestiona solicitudes formales, autorización concurrente segura y trazabilidad para cambios
    /// de tarifa en reclamos de IVA y Renta. Reutiliza Xperticia360Atencion (TipoAtencion='Autorización cambio tarifa'),
    /// GTOrdenDevolucionHistorial y Mensajes sin alterar el esquema de base de datos.
    /// Perfiles autorizados verificados en USUARIOTIPO: 1 = ADMINISTRADOR, 13 = GERENCIA GENERAL.
    /// </summary>
    public static class CambioTarifaAutorizacionService
    {
        public const string TipoAtencionSolicitud = "Autorización cambio tarifa";
        public const string OrigenMensajeSolicitud = "AUTORIZACION_TARIFA";
        public const string OrigenMensajeNotificacion = "NOTIF_TARIFA";
        public const string EstadoPendiente = "PENDIENTE";
        public const string EstadoAprobada = "APROBADA";
        public const string EstadoContrapropuesta = "CONTRAPROPUESTA";
        public const string EstadoAceptadaCliente = "ACEPTADA_CLIENTE";
        public const string EstadoNoAceptadaCliente = "NO_ACEPTADA_CLIENTE";
        public const string EstadoCerradaSinVenta = "CERRADA_SIN_VENTA";
        public const string EstadoRechazada = "RECHAZADA";

        public const string AccionAprobar = "APROBAR";
        public const string AccionContrapropuesta = "CONTRAPROPUESTA";
        public const string AccionRechazar = "RECHAZAR";

        public const int PerfilAdministradorId = 1;
        public const int PerfilGerenciaGeneralId = 13;

        private static string CadenaConexion
        {
            get { return ConfigurationManager.ConnectionStrings["DB_9AE444_facturacionAvConnectionString"].ConnectionString; }
        }

        public static bool EsPerfilAutorizado(int tipoUsuario)
        {
            return tipoUsuario == PerfilAdministradorId || tipoUsuario == PerfilGerenciaGeneralId;
        }

        public static bool UsuarioPuedeResolver(int usuarioId)
        {
            if (usuarioId <= 0) return false;
            using (var cn = new SqlConnection(CadenaConexion))
            {
                cn.Open();
                return EsUsuarioAutorizadoEnConexion(cn, null, usuarioId);
            }
        }

        private static bool EsUsuarioAutorizadoEnConexion(SqlConnection cn, SqlTransaction tx, int usuarioId)
        {
            if (usuarioId <= 0) return false;
            const string sql = @"
                SELECT COUNT(1)
                FROM dbo.Usuario U
                INNER JOIN dbo.USUARIOTIPO UT ON UT.idTipoUsuario = U.tipoUsuario AND ISNULL(UT.estado, 0) = 1
                WHERE U.usu_secuencial = @u
                  AND U.usu_estado = 'A'
                  AND U.tipoUsuario IN (1, 13)
                  AND UPPER(LTRIM(RTRIM(UT.descripcion))) IN (N'ADMINISTRADOR', N'GERENCIA GENERAL');";
            using (var cmd = new SqlCommand(sql, cn, tx))
            {
                cmd.Parameters.Add("@u", SqlDbType.Int).Value = usuarioId;
                return Convert.ToInt32(cmd.ExecuteScalar()) > 0;
            }
        }

        public static SolicitudCambioTarifaDto CrearSolicitudCambioTarifa(
            int ventaId,
            decimal tarifaSolicitada,
            string motivoSolicitud,
            int usuarioSolicitanteId,
            BorradorVentaTarifaDto borrador)
        {
            int solicitudId;
            using (var cn = new SqlConnection(CadenaConexion))
            {
                cn.Open();
                using (var tx = cn.BeginTransaction(IsolationLevel.Serializable))
                {
                    try
                    {
                        solicitudId = CrearSolicitudEnConexion(cn, tx, ventaId, tarifaSolicitada, motivoSolicitud, usuarioSolicitanteId, borrador, null, 1);
                        tx.Commit();
                    }
                    catch
                    {
                        try { tx.Rollback(); } catch { }
                        throw;
                    }
                }
            }
            return ObtenerSolicitudPorId(solicitudId, usuarioSolicitanteId);
        }

        private static int CrearSolicitudEnConexion(
            SqlConnection cn,
            SqlTransaction tx,
            int ventaId,
            decimal tarifaSolicitada,
            string motivoSolicitud,
            int usuarioSolicitanteId,
            BorradorVentaTarifaDto borrador,
            int? solicitudAnteriorId,
            int ronda)
        {
            if (ventaId <= 0)
                throw new InvalidOperationException("Identificador de venta inválido.");
            if (usuarioSolicitanteId <= 0)
                throw new InvalidOperationException("Sesión de usuario no válida.");

            decimal tarifaSol = decimal.Round(tarifaSolicitada, 2, MidpointRounding.AwayFromZero);
            if (tarifaSol <= 0m || tarifaSol > 100m)
                throw new InvalidOperationException("La tarifa solicitada debe ser mayor a 0% y no superar el 100%.");

            string motivoLimpio = (motivoSolicitud ?? string.Empty).Trim();
            if (motivoLimpio.Length < 5)
                throw new InvalidOperationException("Debe ingresar un motivo válido (mínimo 5 caracteres) para solicitar el cambio de tarifa.");
            if (motivoLimpio.Length > 400)
                motivoLimpio = motivoLimpio.Substring(0, 400);

            string nombreSolicitante;
            using (var cmdU = new SqlCommand("SELECT TOP 1 LTRIM(RTRIM(usu_nombre)) FROM dbo.Usuario WHERE usu_secuencial=@u AND usu_estado='A'", cn, tx))
            {
                cmdU.Parameters.Add("@u", SqlDbType.Int).Value = usuarioSolicitanteId;
                object valU = cmdU.ExecuteScalar();
                if (valU == null || valU == DBNull.Value)
                    throw new InvalidOperationException("El usuario solicitante no está activo en el sistema.");
                nombreSolicitante = Convert.ToString(valU).Trim();
            }

            int ordenId, clienteId, servicioId;
            string clienteNombre, identificacion, servicioNombre, estadoOrden, etapa, departamento;
            decimal valorRecuperable, ivaPct;
            string anioIni, mesIni, anioFin, mesFin;
            DateTime? fDesde, fHasta;
            bool vendido;

            const string sqlInfo = @"
                SELECT TOP 1
                    O.Id AS OrdenId,
                    V.idCliente AS ClienteId,
                    V.idServicio AS ServicioId,
                    ISNULL(V.vendido, 0) AS Vendido,
                    ISNULL(O.Estado, '') AS EstadoOrden,
                    ISNULL(G.Etapa, '') AS Etapa,
                    ISNULL(G.Departamento, '') AS Departamento,
                    ISNULL(O.ValorRecuperable, 0) AS ValorRecuperable,
                    ISNULL(V.porcentajeIva, 15) AS PorcentajeIva,
                    ISNULL(C.nombreRazonSocial, N'') AS ClienteNombre,
                    ISNULL(C.numeroIdentificacion, N'') AS Identificacion,
                    ISNULL(S.descripcion, N'') AS ServicioNombre,
                    O.FechaDesde, O.FechaHasta,
                    ISNULL(V.anio, '') AS Anio, ISNULL(V.mes, '') AS Mes,
                    ISNULL(V.anioHasta, '') AS AnioHasta, ISNULL(V.mesHasta, '') AS MesHasta
                FROM dbo.GTCLIENTESSERVICIOS V WITH (UPDLOCK, HOLDLOCK)
                INNER JOIN dbo.GTORDENESDEVOLUCIONES O WITH (UPDLOCK, HOLDLOCK) ON O.VentaId = V.sec
                INNER JOIN dbo.CLIENTES C ON C.codCliente = V.idCliente
                INNER JOIN dbo.GTSERVICIOS S ON S.idServicio = V.idServicio
                LEFT JOIN dbo.GTOrdenDevolucionGestion G WITH (UPDLOCK, HOLDLOCK) ON G.OrdenId = O.Id
                WHERE V.sec = @ventaId
                  AND ISNULL(V.estadoEliminado, 'NO') <> 'SI'
                  AND ISNULL(V.estado, '') NOT IN ('ELIMINADO', 'COTIZACION');";

            using (var cmd = new SqlCommand(sqlInfo, cn, tx))
            {
                cmd.Parameters.Add("@ventaId", SqlDbType.Int).Value = ventaId;
                using (var rd = cmd.ExecuteReader())
                {
                    if (!rd.Read())
                        throw new InvalidOperationException("No se encontró una orden activa asociada a la venta #" + ventaId + ".");

                    servicioId = Convert.ToInt32(rd["ServicioId"]);
                    if (!OrdenesDevolucionesService.EsServicioReclamoId(servicioId))
                        throw new InvalidOperationException("La solicitud de autorización de tarifa aplica a los reclamos de IVA y Renta.");

                    vendido = Convert.ToBoolean(rd["Vendido"]);
                    estadoOrden = Convert.ToString(rd["EstadoOrden"]).Trim().ToUpperInvariant();
                    etapa = Convert.ToString(rd["Etapa"]).Trim().ToUpperInvariant();
                    departamento = Convert.ToString(rd["Departamento"]).Trim().ToUpperInvariant();

                    if (vendido || estadoOrden != OrdenesDevolucionesService.EstadoPreanalisis || etapa != "ACEPTADA")
                        throw new InvalidOperationException("La orden ya cerró la etapa comercial o no está habilitada para cambios de tarifa.");

                    ordenId = Convert.ToInt32(rd["OrdenId"]);
                    clienteId = Convert.ToInt32(rd["ClienteId"]);
                    valorRecuperable = Convert.ToDecimal(rd["ValorRecuperable"]);
                    ivaPct = Convert.ToDecimal(rd["PorcentajeIva"]);
                    bool esRenta = OrdenesDevolucionesService.EsServicioReclamoRentaId(servicioId);
                    if (borrador != null && (esRenta || borrador.PorcentajeIva > 0m))
                        ivaPct = borrador.PorcentajeIva;
                    if (!esRenta && ivaPct <= 0m) ivaPct = 15m;
                    clienteNombre = Convert.ToString(rd["ClienteNombre"]).Trim();
                    identificacion = Convert.ToString(rd["Identificacion"]).Trim();
                    servicioNombre = Convert.ToString(rd["ServicioNombre"]).Trim();
                    fDesde = rd["FechaDesde"] == DBNull.Value ? (DateTime?)null : Convert.ToDateTime(rd["FechaDesde"]);
                    fHasta = rd["FechaHasta"] == DBNull.Value ? (DateTime?)null : Convert.ToDateTime(rd["FechaHasta"]);
                    anioIni = Convert.ToString(rd["Anio"]);
                    mesIni = Convert.ToString(rd["Mes"]);
                    anioFin = Convert.ToString(rd["AnioHasta"]);
                    mesFin = Convert.ToString(rd["MesHasta"]);
                }
            }

            if (valorRecuperable <= 0m)
                throw new InvalidOperationException("No existe un valor recuperable confirmado por Análisis para calcular la tarifa.");

            var ultima = BuscarUltimaSolicitudEnConexion(cn, tx, ventaId, null);
            if (ultima != null)
            {
                if (string.Equals(ultima.Estado, EstadoPendiente, StringComparison.OrdinalIgnoreCase))
                    throw new InvalidOperationException("Ya existe una solicitud de cambio de tarifa pendiente (#" + ultima.SolicitudId + ") para esta orden.");
                if (string.Equals(ultima.Estado, EstadoContrapropuesta, StringComparison.OrdinalIgnoreCase))
                    throw new InvalidOperationException("Existe una contrapropuesta (#" + ultima.SolicitudId + ") pendiente de respuesta del cliente.");
                if (string.Equals(ultima.Estado, EstadoCerradaSinVenta, StringComparison.OrdinalIgnoreCase))
                    throw new InvalidOperationException("La oportunidad comercial fue cerrada sin venta en una negociación previa.");
                if (string.Equals(ultima.Estado, EstadoAprobada, StringComparison.OrdinalIgnoreCase)
                    || string.Equals(ultima.Estado, EstadoAceptadaCliente, StringComparison.OrdinalIgnoreCase))
                    throw new InvalidOperationException("La tarifa autorizada ya fue confirmada y permanece bloqueada.");
            }

            decimal tarifaOriginal = ObtenerTarifaTabla(servicioId, valorRecuperable);
            if (tarifaOriginal <= 0m || tarifaOriginal > 100m)
                throw new InvalidOperationException("No se pudo determinar la tarifa original vigente para USD " + valorRecuperable.ToString("N2") + ".");
            if (tarifaSol == tarifaOriginal && !solicitudAnteriorId.HasValue)
                throw new InvalidOperationException("La tarifa solicitada (" + tarifaSol.ToString("0.##") + "%) es igual a la tarifa calculada automáticamente.");

            decimal honOrigBase, honOrigIva, honOrigTotal;
            CalcularHonorariosConDescuentoYCargo(servicioId, valorRecuperable, tarifaOriginal, ivaPct, borrador, out honOrigBase, out honOrigIva, out honOrigTotal);

            decimal honSolBase, honSolIva, honSolTotal;
            CalcularHonorariosConDescuentoYCargo(servicioId, valorRecuperable, tarifaSol, ivaPct, borrador, out honSolBase, out honSolIva, out honSolTotal);

            string periodoFiscal = ConstruirPeriodoTexto(fDesde, fHasta, anioIni, mesIni, anioFin, mesFin);
            DateTime ahora = DateTime.Now;

            var dto = new SolicitudCambioTarifaDto
            {
                VentaId = ventaId,
                OrdenId = ordenId,
                ClienteId = clienteId,
                ClienteNombre = clienteNombre,
                ClienteIdentificacion = identificacion,
                ServicioId = servicioId,
                ServicioNombre = servicioNombre,
                PeriodoFiscal = periodoFiscal,
                ValorRecuperableBase = decimal.Round(valorRecuperable, 2, MidpointRounding.AwayFromZero),
                ValorRecuperableActualOrden = decimal.Round(valorRecuperable, 2, MidpointRounding.AwayFromZero),
                TarifaOriginal = tarifaOriginal,
                PorcentajeIva = ivaPct,
                HonorariosOriginalesBase = honOrigBase,
                HonorariosOriginalesIva = honOrigIva,
                HonorariosOriginalesTotal = honOrigTotal,
                TarifaSolicitada = tarifaSol,
                HonorariosSolicitadosBase = honSolBase,
                HonorariosSolicitadosIva = honSolIva,
                HonorariosSolicitadosTotal = honSolTotal,
                DiferenciaTotal = decimal.Round(honSolTotal - honOrigTotal, 2, MidpointRounding.AwayFromZero),
                MotivoSolicitud = motivoLimpio,
                UsuarioSolicitanteId = usuarioSolicitanteId,
                UsuarioSolicitanteNombre = nombreSolicitante,
                FechaSolicitud = ahora,
                FechaSolicitudTexto = ahora.ToString("dd/MM/yyyy HH:mm"),
                Estado = EstadoPendiente,
                Ronda = ronda < 1 ? 1 : ronda,
                SolicitudAnteriorId = solicitudAnteriorId,
                Borrador = borrador ?? new BorradorVentaTarifaDto()
            };

            string json = SerializarSolicitud(dto);
            int solicitudId;
            using (var cmdIns = new SqlCommand(@"
                INSERT INTO dbo.Xperticia360Atencion
                    (ClienteId, UsuarioId, FechaAtencion, TipoAtencion, Comentario,
                     ArchivoNombre, ArchivoRuta, ArchivoTipo, ArchivoTamanoBytes, Estado)
                VALUES
                    (@clienteId, @usuarioId, @fecha, @tipo, @comentario,
                     NULL, NULL, NULL, NULL, @estado);
                SELECT CAST(SCOPE_IDENTITY() AS INT);", cn, tx))
            {
                cmdIns.Parameters.Add("@clienteId", SqlDbType.Int).Value = clienteId;
                cmdIns.Parameters.Add("@usuarioId", SqlDbType.Int).Value = usuarioSolicitanteId;
                cmdIns.Parameters.Add("@fecha", SqlDbType.DateTime).Value = ahora;
                cmdIns.Parameters.Add("@tipo", SqlDbType.NVarChar, 100).Value = TipoAtencionSolicitud;
                cmdIns.Parameters.Add("@comentario", SqlDbType.NVarChar, 2000).Value = json;
                cmdIns.Parameters.Add("@estado", SqlDbType.NVarChar, 30).Value = EstadoPendiente;
                solicitudId = Convert.ToInt32(cmdIns.ExecuteScalar());
            }

            dto.SolicitudId = solicitudId;
            ActualizarComentarioSolicitud(cn, tx, solicitudId, EstadoPendiente, dto);

            RegistrarHistorialOrden(cn, tx, ordenId, etapa, departamento,
                string.Format(CultureInfo.GetCultureInfo("es-EC"),
                    "Solicitud cambio de tarifa #{0} (Ronda {1}): {2:0.##}% -> {3:0.##}% sobre recuperable USD {4:N2}. Motivo: {5}",
                    solicitudId, dto.Ronda, tarifaOriginal, tarifaSol, valorRecuperable, motivoLimpio),
                usuarioSolicitanteId);

            var destinatarios = ObtenerDestinatariosAutorizadores(cn, tx, usuarioSolicitanteId);
            if (destinatarios.Count == 0)
                throw new InvalidOperationException("No existen usuarios activos con perfil ADMINISTRADOR o GERENCIA GENERAL disponibles para autorizar la solicitud.");

            string msgTexto = string.Format(CultureInfo.GetCultureInfo("es-EC"),
                "Comercial ha solicitado autorización de cambio de tarifa (Ronda {0}) para el servicio {1}. Requiere revisión de Administrador o Gerencia General. [Solicitud #{2} | Cliente: {3} | Recuperable: USD {4:N2} | Tarifa: {5:0.##}% → {6:0.##}% | Motivo: {7}]",
                dto.Ronda, servicioId, solicitudId, clienteNombre, valorRecuperable, tarifaOriginal, tarifaSol, motivoLimpio);

            InsertarMensajesBandeja(cn, tx, usuarioSolicitanteId, destinatarios, msgTexto,
                solicitudId, OrigenMensajeSolicitud, EstadoPendiente, ventaId);

            return solicitudId;
        }

        public static SolicitudCambioTarifaDto ResolverSolicitud(
            int solicitudId,
            int usuarioResolutorId,
            bool aprobar,
            string motivoRechazo)
        {
            return ResolverSolicitudConAccion(solicitudId, usuarioResolutorId, aprobar ? AccionAprobar : AccionRechazar, null, motivoRechazo);
        }

        public static SolicitudCambioTarifaDto ResolverSolicitudConAccion(
            int solicitudId,
            int usuarioResolutorId,
            string accion,
            decimal? tarifaAlternativa,
            string motivo)
        {
            if (solicitudId <= 0)
                throw new InvalidOperationException("Identificador de solicitud no válido.");
            if (usuarioResolutorId <= 0)
                throw new InvalidOperationException("Sesión de usuario no válida.");

            string accionNorm = (accion ?? string.Empty).Trim().ToUpperInvariant();
            if (accionNorm != AccionAprobar && accionNorm != AccionContrapropuesta && accionNorm != AccionRechazar)
                throw new InvalidOperationException("Acción de resolución no válida.");

            bool aprobar = accionNorm == AccionAprobar;
            bool contrapropuesta = accionNorm == AccionContrapropuesta;
            bool rechazar = accionNorm == AccionRechazar;

            string motivoLimpio = (motivo ?? string.Empty).Trim();
            if ((contrapropuesta || rechazar) && motivoLimpio.Length < 5)
                throw new InvalidOperationException(contrapropuesta
                    ? "Debe ingresar el motivo obligatorio de la contrapropuesta (mínimo 5 caracteres)."
                    : "Debe ingresar un motivo de rechazo definitivo obligatorio (mínimo 5 caracteres).");
            if (motivoLimpio.Length > 350)
                motivoLimpio = motivoLimpio.Substring(0, 350);

            decimal tarifaAlt = 0m;
            if (contrapropuesta)
            {
                if (!tarifaAlternativa.HasValue)
                    throw new InvalidOperationException("Debe ingresar la tarifa alternativa propuesta.");
                tarifaAlt = decimal.Round(tarifaAlternativa.Value, 2, MidpointRounding.AwayFromZero);
                if (tarifaAlt <= 0m || tarifaAlt > 100m)
                    throw new InvalidOperationException("La tarifa alternativa debe ser mayor a 0% y no superar el 100%.");
            }

            int ventaIdParaRegenerarPropuesta = 0;

            using (var cn = new SqlConnection(CadenaConexion))
            {
                cn.Open();
                using (var tx = cn.BeginTransaction(IsolationLevel.Serializable))
                {
                    try
                    {
                        if (!EsUsuarioAutorizadoEnConexion(cn, tx, usuarioResolutorId))
                            throw new InvalidOperationException("No tiene permisos para resolver solicitudes de cambio de tarifa (solo ADMINISTRADOR o GERENCIA GENERAL activos).");

                        string nombreResolutor;
                        using (var cmdNom = new SqlCommand("SELECT TOP 1 LTRIM(RTRIM(usu_nombre)) FROM dbo.Usuario WHERE usu_secuencial=@u", cn, tx))
                        {
                            cmdNom.Parameters.Add("@u", SqlDbType.Int).Value = usuarioResolutorId;
                            nombreResolutor = Convert.ToString(cmdNom.ExecuteScalar()).Trim();
                        }

                        SolicitudCambioTarifaDto sol = null;
                        using (var cmdRead = new SqlCommand(@"
                            SELECT TOP 1 Id, Estado, Comentario
                            FROM dbo.Xperticia360Atencion WITH (UPDLOCK, HOLDLOCK)
                            WHERE Id = @id AND TipoAtencion = @tipo;", cn, tx))
                        {
                            cmdRead.Parameters.Add("@id", SqlDbType.Int).Value = solicitudId;
                            cmdRead.Parameters.Add("@tipo", SqlDbType.NVarChar, 100).Value = TipoAtencionSolicitud;
                            using (var rd = cmdRead.ExecuteReader())
                            {
                                if (!rd.Read())
                                    throw new InvalidOperationException("No se encontró la solicitud de cambio de tarifa #" + solicitudId + ".");
                                sol = DeserializarSolicitud(Convert.ToString(rd["Comentario"]), solicitudId, Convert.ToString(rd["Estado"]));
                            }
                        }

                        if (sol == null || sol.VentaId <= 0)
                            throw new InvalidOperationException("La solicitud #" + solicitudId + " tiene datos corruptos o incompletos.");

                        if (!string.Equals(sol.Estado, EstadoPendiente, StringComparison.OrdinalIgnoreCase))
                        {
                            throw new InvalidOperationException(string.Format(
                                "La solicitud #{0} ya fue {1} anteriormente por {2} el {3}. No puede volver a resolverse.",
                                solicitudId, sol.Estado, sol.UsuarioResolucionNombre ?? "otro usuario", sol.FechaResolucionTexto ?? ""));
                        }

                        if (sol.UsuarioSolicitanteId == usuarioResolutorId)
                            throw new InvalidOperationException("El usuario solicitante no puede resolver su propia solicitud.");

                        decimal valorRecuperableActual = 0m;
                        decimal ivaActual = 15m;
                        string etapaActual = "ACEPTADA", deptoActual = "COMERCIAL";
                        using (var cmdOrden = new SqlCommand(@"
                            SELECT TOP 1
                                O.Id AS OrdenId,
                                ISNULL(O.Estado, '') AS EstadoOrden,
                                ISNULL(G.Etapa, 'ACEPTADA') AS Etapa,
                                ISNULL(G.Departamento, 'COMERCIAL') AS Departamento,
                                ISNULL(O.ValorRecuperable, 0) AS ValorRecuperable,
                                ISNULL(V.porcentajeIva, 15) AS PorcentajeIva,
                                ISNULL(V.vendido, 0) AS Vendido
                            FROM dbo.GTORDENESDEVOLUCIONES O WITH (UPDLOCK, HOLDLOCK)
                            INNER JOIN dbo.GTCLIENTESSERVICIOS V WITH (UPDLOCK, HOLDLOCK) ON V.sec = O.VentaId
                            LEFT JOIN dbo.GTOrdenDevolucionGestion G ON G.OrdenId = O.Id
                            WHERE V.sec = @ventaId;", cn, tx))
                        {
                            cmdOrden.Parameters.Add("@ventaId", SqlDbType.Int).Value = sol.VentaId;
                            using (var rd = cmdOrden.ExecuteReader())
                            {
                                if (!rd.Read())
                                    throw new InvalidOperationException("No se encontró la venta #" + sol.VentaId + " asociada a la solicitud.");
                                if (Convert.ToBoolean(rd["Vendido"]) || !string.Equals(Convert.ToString(rd["EstadoOrden"]).Trim(), "PREANALISIS", StringComparison.OrdinalIgnoreCase))
                                    throw new InvalidOperationException("La venta asociada ya fue cerrada o cambió de estado.");
                                valorRecuperableActual = decimal.Round(Convert.ToDecimal(rd["ValorRecuperable"]), 2, MidpointRounding.AwayFromZero);
                                ivaActual = Convert.ToDecimal(rd["PorcentajeIva"]);
                                if (ivaActual <= 0m) ivaActual = 15m;
                                etapaActual = Convert.ToString(rd["Etapa"]);
                                deptoActual = Convert.ToString(rd["Departamento"]);
                            }
                        }

                        if ((aprobar || contrapropuesta) && valorRecuperableActual != sol.ValorRecuperableBase)
                        {
                            throw new InvalidOperationException(string.Format(CultureInfo.GetCultureInfo("es-EC"),
                                "El valor recuperable de la orden cambió (Base solicitud: USD {0:N2} vs. Valor actual en Análisis: USD {1:N2}). Rechace la solicitud para que Comercial genere una nueva con el valor actualizado.",
                                sol.ValorRecuperableBase, valorRecuperableActual));
                        }

                        if (contrapropuesta && tarifaAlt == sol.TarifaSolicitada)
                            throw new InvalidOperationException("La tarifa alternativa debe ser distinta a la tarifa solicitada por Comercial (" + sol.TarifaSolicitada.ToString("0.##") + "%).");

                        string nuevoEstado = aprobar ? EstadoAprobada : (contrapropuesta ? EstadoContrapropuesta : EstadoRechazada);
                        DateTime ahora = DateTime.Now;
                        sol.Estado = nuevoEstado;
                        sol.UsuarioResolucionId = usuarioResolutorId;
                        sol.UsuarioResolucionNombre = nombreResolutor;
                        sol.FechaResolucion = ahora;
                        sol.FechaResolucionTexto = ahora.ToString("dd/MM/yyyy HH:mm");

                        decimal ivaCalc = (OrdenesDevolucionesService.EsServicioReclamoRentaId(sol.ServicioId) || sol.PorcentajeIva > 0m) ? sol.PorcentajeIva : ivaActual;

                        if (aprobar)
                        {
                            sol.MotivoRechazo = null;
                            sol.TarifaAutorizada = sol.TarifaSolicitada;
                        }
                        else if (contrapropuesta)
                        {
                            decimal honAltBase, honAltIva, honAltTotal;
                            CalcularHonorariosConDescuentoYCargo(sol.ServicioId, sol.ValorRecuperableBase, tarifaAlt, ivaCalc, sol.Borrador, out honAltBase, out honAltIva, out honAltTotal);
                            sol.TarifaAutorizada = null;
                            sol.MotivoRechazo = null;
                            sol.TarifaContrapropuesta = tarifaAlt;
                            sol.HonorariosContrapropuestaBase = honAltBase;
                            sol.HonorariosContrapropuestaIva = honAltIva;
                            sol.HonorariosContrapropuestaTotal = honAltTotal;
                            sol.MotivoContrapropuesta = motivoLimpio;
                            sol.UsuarioContrapropuestaId = usuarioResolutorId;
                            sol.UsuarioContrapropuestaNombre = nombreResolutor;
                            sol.FechaContrapropuesta = ahora;
                            sol.FechaContrapropuestaTexto = sol.FechaResolucionTexto;
                        }
                        else
                        {
                            sol.TarifaAutorizada = null;
                            sol.MotivoRechazo = motivoLimpio;
                        }

                        string jsonActualizado = SerializarSolicitud(sol);
                        int filas;
                        using (var cmdUpd = new SqlCommand(@"
                            UPDATE dbo.Xperticia360Atencion
                               SET Estado = @nuevoEstado,
                                   Comentario = @comentario
                             WHERE Id = @id
                               AND TipoAtencion = @tipo
                               AND Estado = @estadoPendiente;", cn, tx))
                        {
                            cmdUpd.Parameters.Add("@nuevoEstado", SqlDbType.NVarChar, 30).Value = nuevoEstado;
                            cmdUpd.Parameters.Add("@comentario", SqlDbType.NVarChar, 2000).Value = jsonActualizado;
                            cmdUpd.Parameters.Add("@id", SqlDbType.Int).Value = solicitudId;
                            cmdUpd.Parameters.Add("@tipo", SqlDbType.NVarChar, 100).Value = TipoAtencionSolicitud;
                            cmdUpd.Parameters.Add("@estadoPendiente", SqlDbType.NVarChar, 30).Value = EstadoPendiente;
                            filas = cmdUpd.ExecuteNonQuery();
                        }

                        if (filas != 1)
                            throw new InvalidOperationException("No se pudo resolver la solicitud por conflicto de concurrencia; otro usuario ya tomó una decisión.");

                        using (var cmdMsgUpd = new SqlCommand(@"
                            UPDATE dbo.Mensajes
                               SET estado = @nuevoEstado,
                                   Leido = 1
                             WHERE origen = @origen
                               AND MensajePadreID = @solicitudId;", cn, tx))
                        {
                            cmdMsgUpd.Parameters.Add("@nuevoEstado", SqlDbType.VarChar, 50).Value = nuevoEstado;
                            cmdMsgUpd.Parameters.Add("@origen", SqlDbType.VarChar, 50).Value = OrigenMensajeSolicitud;
                            cmdMsgUpd.Parameters.Add("@solicitudId", SqlDbType.Int).Value = solicitudId;
                            cmdMsgUpd.ExecuteNonQuery();
                        }

                        string msgNotif;
                        if (aprobar)
                        {
                            decimal honBase, honIva, honTotal;
                            CalcularHonorariosConDescuentoYCargo(sol.ServicioId, sol.ValorRecuperableBase, sol.TarifaSolicitada, ivaCalc, sol.Borrador, out honBase, out honIva, out honTotal);

                            using (var cmdVta = new SqlCommand(@"
                                UPDATE dbo.GTCLIENTESSERVICIOS
                                   SET TasaDevolucion = @tasa,
                                       valor = @valor,
                                       iva = @iva,
                                       total = @total
                                 WHERE sec = @ventaId AND ISNULL(vendido, 0) = 0;
                                UPDATE dbo.GTORDENESDEVOLUCIONES
                                   SET ValorServicioPropuesto = @total,
                                       FechaActualizacion = GETDATE(),
                                       ActualizadoPor = @usuario
                                 WHERE Id = @ordenId;", cn, tx))
                            {
                                cmdVta.Parameters.Add("@tasa", SqlDbType.Decimal).Value = sol.TarifaSolicitada;
                                cmdVta.Parameters.Add("@valor", SqlDbType.Decimal).Value = honBase;
                                cmdVta.Parameters.Add("@iva", SqlDbType.Decimal).Value = honIva;
                                cmdVta.Parameters.Add("@total", SqlDbType.Decimal).Value = honTotal;
                                cmdVta.Parameters.Add("@ventaId", SqlDbType.Int).Value = sol.VentaId;
                                cmdVta.Parameters.Add("@ordenId", SqlDbType.Int).Value = sol.OrdenId;
                                cmdVta.Parameters.Add("@usuario", SqlDbType.Int).Value = usuarioResolutorId;
                                cmdVta.ExecuteNonQuery();
                            }

                            RegistrarHistorialOrden(cn, tx, sol.OrdenId, etapaActual, deptoActual,
                                string.Format(CultureInfo.GetCultureInfo("es-EC"),
                                    "Solicitud cambio de tarifa #{0} (Ronda {1}) APROBADA por {2}: tarifa autorizada {3:0.##}% (antes {4:0.##}%). Honorarios actualizados en borrador: USD {5:N2}.",
                                    solicitudId, sol.Ronda < 1 ? 1 : sol.Ronda, nombreResolutor, sol.TarifaSolicitada, sol.TarifaOriginal, honTotal),
                                usuarioResolutorId);

                            ventaIdParaRegenerarPropuesta = PropuestaComercialRetencionIvaService.EsServicioAplicable(sol.ServicioId) ? sol.VentaId : 0;
                            msgNotif = string.Format(CultureInfo.GetCultureInfo("es-EC"),
                                "La solicitud de cambio de tarifa fue aprobada. Puede continuar con la venta utilizando la tarifa autorizada ({0:0.##}%). [Solicitud #{1} | Cliente: {2} | Autorizado por: {3}]",
                                sol.TarifaSolicitada, solicitudId, sol.ClienteNombre, nombreResolutor);
                        }
                        else if (contrapropuesta)
                        {
                            RegistrarHistorialOrden(cn, tx, sol.OrdenId, etapaActual, deptoActual,
                                string.Format(CultureInfo.GetCultureInfo("es-EC"),
                                    "CONTRAPROPUESTA de tarifa #{0} (Ronda {1}) por {2}: solicita Comercial {3:0.##}% -> alternativa propuesta {4:0.##}% (Honorarios c/IVA: USD {5:N2}). Motivo: {6}",
                                    solicitudId, sol.Ronda < 1 ? 1 : sol.Ronda, nombreResolutor, sol.TarifaSolicitada, tarifaAlt, sol.HonorariosContrapropuestaTotal ?? 0m, motivoLimpio),
                                usuarioResolutorId);

                            msgNotif = string.Format(CultureInfo.GetCultureInfo("es-EC"),
                                "Se envió una CONTRAPROPUESTA de tarifa ({0:0.##}% · Honorarios c/IVA: USD {1:N2}). Negocie con el cliente y registre su respuesta en Venta Devoluciones. [Solicitud #{2} | Cliente: {3} | Propuesto por: {4} | Motivo: {5}]",
                                tarifaAlt, sol.HonorariosContrapropuestaTotal ?? 0m, solicitudId, sol.ClienteNombre, nombreResolutor, motivoLimpio);
                        }
                        else
                        {
                            RegistrarHistorialOrden(cn, tx, sol.OrdenId, etapaActual, deptoActual,
                                string.Format(CultureInfo.GetCultureInfo("es-EC"),
                                    "Solicitud cambio de tarifa #{0} (Ronda {1}) RECHAZADA DEFINITIVAMENTE por {2}. Se mantiene tarifa original {3:0.##}%. Motivo: {4}",
                                    solicitudId, sol.Ronda < 1 ? 1 : sol.Ronda, nombreResolutor, sol.TarifaOriginal, motivoLimpio),
                                usuarioResolutorId);

                            msgNotif = string.Format(CultureInfo.GetCultureInfo("es-EC"),
                                "La solicitud de cambio de tarifa fue rechazada definitivamente. Se mantiene la tarifa calculada originalmente ({0:0.##}%). [Solicitud #{1} | Cliente: {2} | Rechazado por: {3} | Motivo: {4}]",
                                sol.TarifaOriginal, solicitudId, sol.ClienteNombre, nombreResolutor, motivoLimpio);
                        }

                        InsertarMensajesBandeja(cn, tx, usuarioResolutorId, new List<int> { sol.UsuarioSolicitanteId },
                            msgNotif, solicitudId, OrigenMensajeNotificacion, nuevoEstado, sol.VentaId);

                        tx.Commit();
                    }
                    catch
                    {
                        try { tx.Rollback(); } catch { }
                        throw;
                    }
                }
            }

            if (aprobar && ventaIdParaRegenerarPropuesta > 0)
            {
                try
                {
                    if (PropuestaComercialRetencionIvaService.TienePropuestaAlmacenadaEnCliente360(ventaIdParaRegenerarPropuesta))
                    {
                        PropuestaComercialRetencionIvaService.GenerarYAlmacenarEnCliente360(ventaIdParaRegenerarPropuesta, usuarioResolutorId, true);
                    }
                }
                catch (Exception exProp)
                {
                    System.Diagnostics.Trace.TraceWarning("Regenerar nueva versión de propuesta tras autorización: " + exProp.Message);
                }
            }

            return ObtenerSolicitudPorId(solicitudId, usuarioResolutorId);
        }

        public static SolicitudCambioTarifaDto AceptarContrapropuestaCliente(int solicitudId, int usuarioComercialId, string observacion = null)
        {
            if (solicitudId <= 0) throw new InvalidOperationException("Identificador de solicitud no válido.");
            if (usuarioComercialId <= 0) throw new InvalidOperationException("Sesión de usuario no válida.");

            int ventaIdParaPropuesta = 0;
            using (var cn = new SqlConnection(CadenaConexion))
            {
                cn.Open();
                using (var tx = cn.BeginTransaction(IsolationLevel.Serializable))
                {
                    try
                    {
                        string nombreUsuario;
                        using (var cmdU = new SqlCommand("SELECT TOP 1 LTRIM(RTRIM(usu_nombre)) FROM dbo.Usuario WHERE usu_secuencial=@u AND usu_estado='A'", cn, tx))
                        {
                            cmdU.Parameters.Add("@u", SqlDbType.Int).Value = usuarioComercialId;
                            object valU = cmdU.ExecuteScalar();
                            if (valU == null || valU == DBNull.Value)
                                throw new InvalidOperationException("El usuario no está activo en el sistema.");
                            nombreUsuario = Convert.ToString(valU).Trim();
                        }

                        SolicitudCambioTarifaDto sol = null;
                        using (var cmdRead = new SqlCommand("SELECT TOP 1 Id, Estado, Comentario FROM dbo.Xperticia360Atencion WITH (UPDLOCK, HOLDLOCK) WHERE Id=@id AND TipoAtencion=@tipo;", cn, tx))
                        {
                            cmdRead.Parameters.Add("@id", SqlDbType.Int).Value = solicitudId;
                            cmdRead.Parameters.Add("@tipo", SqlDbType.NVarChar, 100).Value = TipoAtencionSolicitud;
                            using (var rd = cmdRead.ExecuteReader())
                            {
                                if (!rd.Read()) throw new InvalidOperationException("No se encontró la solicitud #" + solicitudId + ".");
                                sol = DeserializarSolicitud(Convert.ToString(rd["Comentario"]), solicitudId, Convert.ToString(rd["Estado"]));
                            }
                        }

                        if (sol == null || sol.VentaId <= 0)
                            throw new InvalidOperationException("La solicitud #" + solicitudId + " tiene datos incompletos.");
                        if (!string.Equals(sol.Estado, EstadoContrapropuesta, StringComparison.OrdinalIgnoreCase))
                            throw new InvalidOperationException("La solicitud #" + solicitudId + " no se encuentra en estado CONTRAPROPUESTA.");
                        if (!sol.TarifaContrapropuesta.HasValue || sol.TarifaContrapropuesta.Value <= 0m)
                            throw new InvalidOperationException("La contrapropuesta no tiene una tarifa alternativa válida.");

                        decimal valorRecuperableActual = 0m, ivaActual = 15m;
                        string etapaActual = "ACEPTADA", deptoActual = "COMERCIAL";
                        using (var cmdOrden = new SqlCommand(@"
                            SELECT TOP 1 ISNULL(O.Estado,'') AS EstadoOrden, ISNULL(G.Etapa,'ACEPTADA') AS Etapa,
                                ISNULL(G.Departamento,'COMERCIAL') AS Departamento, ISNULL(O.ValorRecuperable,0) AS ValorRecuperable,
                                ISNULL(V.porcentajeIva,15) AS PorcentajeIva, ISNULL(V.vendido,0) AS Vendido
                            FROM dbo.GTORDENESDEVOLUCIONES O WITH (UPDLOCK, HOLDLOCK)
                            INNER JOIN dbo.GTCLIENTESSERVICIOS V WITH (UPDLOCK, HOLDLOCK) ON V.sec = O.VentaId
                            LEFT JOIN dbo.GTOrdenDevolucionGestion G ON G.OrdenId = O.Id
                            WHERE V.sec = @ventaId;", cn, tx))
                        {
                            cmdOrden.Parameters.Add("@ventaId", SqlDbType.Int).Value = sol.VentaId;
                            using (var rd = cmdOrden.ExecuteReader())
                            {
                                if (!rd.Read()) throw new InvalidOperationException("No se encontró la venta #" + sol.VentaId + ".");
                                if (Convert.ToBoolean(rd["Vendido"]) || !string.Equals(Convert.ToString(rd["EstadoOrden"]).Trim(), "PREANALISIS", StringComparison.OrdinalIgnoreCase))
                                    throw new InvalidOperationException("La venta asociada ya fue cerrada o cambió de estado.");
                                valorRecuperableActual = decimal.Round(Convert.ToDecimal(rd["ValorRecuperable"]), 2, MidpointRounding.AwayFromZero);
                                ivaActual = Convert.ToDecimal(rd["PorcentajeIva"]);
                                if (ivaActual <= 0m) ivaActual = 15m;
                                etapaActual = Convert.ToString(rd["Etapa"]);
                                deptoActual = Convert.ToString(rd["Departamento"]);
                            }
                        }

                        if (valorRecuperableActual != sol.ValorRecuperableBase)
                            throw new InvalidOperationException("El valor recuperable de la orden cambió; inicie una nueva negociación con el valor vigente.");

                        decimal tarifaDef = sol.TarifaContrapropuesta.Value;
                        decimal ivaCalc = (OrdenesDevolucionesService.EsServicioReclamoRentaId(sol.ServicioId) || sol.PorcentajeIva > 0m) ? sol.PorcentajeIva : ivaActual;
                        decimal honBase, honIva, honTotal;
                        CalcularHonorariosConDescuentoYCargo(sol.ServicioId, sol.ValorRecuperableBase, tarifaDef, ivaCalc, sol.Borrador, out honBase, out honIva, out honTotal);

                        DateTime ahora = DateTime.Now;
                        sol.Estado = EstadoAceptadaCliente;
                        sol.TarifaAutorizada = tarifaDef;
                        sol.RespuestaCliente = "ACEPTADA";
                        sol.UsuarioRespuestaClienteId = usuarioComercialId;
                        sol.UsuarioRespuestaClienteNombre = nombreUsuario;
                        sol.FechaRespuestaCliente = ahora;
                        sol.FechaRespuestaClienteTexto = ahora.ToString("dd/MM/yyyy HH:mm");
                        sol.MotivoRespuestaCliente = string.IsNullOrWhiteSpace(observacion) ? "Cliente acepta la tarifa alternativa propuesta." : observacion.Trim();
                        if (sol.MotivoRespuestaCliente.Length > 300) sol.MotivoRespuestaCliente = sol.MotivoRespuestaCliente.Substring(0, 300);

                        string jsonActualizado = SerializarSolicitud(sol);
                        int filas;
                        using (var cmdUpd = new SqlCommand(@"
                            UPDATE dbo.Xperticia360Atencion
                               SET Estado = @nuevoEstado,
                                   Comentario = @comentario
                             WHERE Id = @id AND TipoAtencion = @tipo AND Estado = @estadoActual;", cn, tx))
                        {
                            cmdUpd.Parameters.Add("@nuevoEstado", SqlDbType.NVarChar, 30).Value = EstadoAceptadaCliente;
                            cmdUpd.Parameters.Add("@comentario", SqlDbType.NVarChar, 2000).Value = jsonActualizado;
                            cmdUpd.Parameters.Add("@id", SqlDbType.Int).Value = solicitudId;
                            cmdUpd.Parameters.Add("@tipo", SqlDbType.NVarChar, 100).Value = TipoAtencionSolicitud;
                            cmdUpd.Parameters.Add("@estadoActual", SqlDbType.NVarChar, 30).Value = EstadoContrapropuesta;
                            filas = cmdUpd.ExecuteNonQuery();
                        }
                        if (filas != 1)
                            throw new InvalidOperationException("La contrapropuesta ya fue respondida por otro usuario.");

                        using (var cmdVta = new SqlCommand(@"
                            UPDATE dbo.GTCLIENTESSERVICIOS
                               SET TasaDevolucion = @tasa, valor = @valor, iva = @iva, total = @total
                             WHERE sec = @ventaId AND ISNULL(vendido, 0) = 0;
                            UPDATE dbo.GTORDENESDEVOLUCIONES
                               SET ValorServicioPropuesto = @total, FechaActualizacion = GETDATE(), ActualizadoPor = @usuario
                             WHERE Id = @ordenId;", cn, tx))
                        {
                            cmdVta.Parameters.Add("@tasa", SqlDbType.Decimal).Value = tarifaDef;
                            cmdVta.Parameters.Add("@valor", SqlDbType.Decimal).Value = honBase;
                            cmdVta.Parameters.Add("@iva", SqlDbType.Decimal).Value = honIva;
                            cmdVta.Parameters.Add("@total", SqlDbType.Decimal).Value = honTotal;
                            cmdVta.Parameters.Add("@ventaId", SqlDbType.Int).Value = sol.VentaId;
                            cmdVta.Parameters.Add("@ordenId", SqlDbType.Int).Value = sol.OrdenId;
                            cmdVta.Parameters.Add("@usuario", SqlDbType.Int).Value = usuarioComercialId;
                            cmdVta.ExecuteNonQuery();
                        }

                        RegistrarHistorialOrden(cn, tx, sol.OrdenId, etapaActual, deptoActual,
                            string.Format(CultureInfo.GetCultureInfo("es-EC"),
                                "Contrapropuesta #{0} (Ronda {1}) ACEPTADA POR EL CLIENTE (registrado por {2}): tarifa definitiva {3:0.##}% bloqueada. Honorarios c/IVA: USD {4:N2}.",
                                solicitudId, sol.Ronda < 1 ? 1 : sol.Ronda, nombreUsuario, tarifaDef, honTotal),
                            usuarioComercialId);

                        ventaIdParaPropuesta = PropuestaComercialRetencionIvaService.EsServicioAplicable(sol.ServicioId) ? sol.VentaId : 0;
                        tx.Commit();
                    }
                    catch
                    {
                        try { tx.Rollback(); } catch { }
                        throw;
                    }
                }
            }

            if (ventaIdParaPropuesta > 0)
            {
                try
                {
                    bool yaTeniaPropuesta = PropuestaComercialRetencionIvaService.TienePropuestaAlmacenadaEnCliente360(ventaIdParaPropuesta);
                    PropuestaComercialRetencionIvaService.GenerarYAlmacenarEnCliente360(ventaIdParaPropuesta, usuarioComercialId, yaTeniaPropuesta);
                }
                catch (Exception exProp)
                {
                    System.Diagnostics.Trace.TraceWarning("Regenerar propuesta tras aceptación de contrapropuesta: " + exProp.Message);
                }
            }

            return ObtenerSolicitudPorId(solicitudId, usuarioComercialId);
        }

        public static SolicitudCambioTarifaDto ContinuarNegociacionDesdeContrapropuesta(
            int solicitudIdAnterior,
            decimal nuevaTarifaSolicitada,
            string nuevoMotivo,
            int usuarioComercialId,
            BorradorVentaTarifaDto borrador)
        {
            if (solicitudIdAnterior <= 0) throw new InvalidOperationException("Identificador de solicitud anterior no válido.");
            if (usuarioComercialId <= 0) throw new InvalidOperationException("Sesión de usuario no válida.");

            decimal nuevaTarifa = decimal.Round(nuevaTarifaSolicitada, 2, MidpointRounding.AwayFromZero);
            if (nuevaTarifa <= 0m || nuevaTarifa > 100m)
                throw new InvalidOperationException("La nueva tarifa solicitada debe ser mayor a 0% y no superar el 100%.");

            string motivoLimpio = (nuevoMotivo ?? string.Empty).Trim();
            if (motivoLimpio.Length < 5)
                throw new InvalidOperationException("Debe ingresar una justificación válida (mínimo 5 caracteres) para la nueva solicitud.");
            if (motivoLimpio.Length > 350)
                motivoLimpio = motivoLimpio.Substring(0, 350);

            int nuevaSolicitudId;
            using (var cn = new SqlConnection(CadenaConexion))
            {
                cn.Open();
                using (var tx = cn.BeginTransaction(IsolationLevel.Serializable))
                {
                    try
                    {
                        string nombreUsuario;
                        using (var cmdU = new SqlCommand("SELECT TOP 1 LTRIM(RTRIM(usu_nombre)) FROM dbo.Usuario WHERE usu_secuencial=@u AND usu_estado='A'", cn, tx))
                        {
                            cmdU.Parameters.Add("@u", SqlDbType.Int).Value = usuarioComercialId;
                            object valU = cmdU.ExecuteScalar();
                            if (valU == null || valU == DBNull.Value)
                                throw new InvalidOperationException("El usuario no está activo en el sistema.");
                            nombreUsuario = Convert.ToString(valU).Trim();
                        }

                        SolicitudCambioTarifaDto solAnt = null;
                        using (var cmdRead = new SqlCommand("SELECT TOP 1 Id, Estado, Comentario FROM dbo.Xperticia360Atencion WITH (UPDLOCK, HOLDLOCK) WHERE Id=@id AND TipoAtencion=@tipo;", cn, tx))
                        {
                            cmdRead.Parameters.Add("@id", SqlDbType.Int).Value = solicitudIdAnterior;
                            cmdRead.Parameters.Add("@tipo", SqlDbType.NVarChar, 100).Value = TipoAtencionSolicitud;
                            using (var rd = cmdRead.ExecuteReader())
                            {
                                if (!rd.Read()) throw new InvalidOperationException("No se encontró la contrapropuesta #" + solicitudIdAnterior + ".");
                                solAnt = DeserializarSolicitud(Convert.ToString(rd["Comentario"]), solicitudIdAnterior, Convert.ToString(rd["Estado"]));
                            }
                        }

                        if (solAnt == null || solAnt.VentaId <= 0)
                            throw new InvalidOperationException("Datos de contrapropuesta incompletos.");
                        if (!string.Equals(solAnt.Estado, EstadoContrapropuesta, StringComparison.OrdinalIgnoreCase))
                            throw new InvalidOperationException("La contrapropuesta #" + solicitudIdAnterior + " ya fue respondida.");
                        if (solAnt.TarifaContrapropuesta.HasValue && nuevaTarifa == solAnt.TarifaContrapropuesta.Value)
                            throw new InvalidOperationException("La nueva tarifa solicitada debe ser distinta a la contrapropuesta no aceptada (" + nuevaTarifa.ToString("0.##") + "%).");

                        DateTime ahora = DateTime.Now;
                        solAnt.Estado = EstadoNoAceptadaCliente;
                        solAnt.RespuestaCliente = "NO_ACEPTADA_NEGOCIANDO";
                        solAnt.UsuarioRespuestaClienteId = usuarioComercialId;
                        solAnt.UsuarioRespuestaClienteNombre = nombreUsuario;
                        solAnt.FechaRespuestaCliente = ahora;
                        solAnt.FechaRespuestaClienteTexto = ahora.ToString("dd/MM/yyyy HH:mm");
                        solAnt.MotivoRespuestaCliente = "Cliente no acepta contrapropuesta; continúa negociación: " + motivoLimpio;
                        if (solAnt.MotivoRespuestaCliente.Length > 350) solAnt.MotivoRespuestaCliente = solAnt.MotivoRespuestaCliente.Substring(0, 350);

                        string jsonAnt = SerializarSolicitud(solAnt);
                        int filas;
                        using (var cmdUpd = new SqlCommand(@"
                            UPDATE dbo.Xperticia360Atencion
                               SET Estado = @nuevoEstado, Comentario = @comentario
                             WHERE Id = @id AND TipoAtencion = @tipo AND Estado = @estadoActual;", cn, tx))
                        {
                            cmdUpd.Parameters.Add("@nuevoEstado", SqlDbType.NVarChar, 30).Value = EstadoNoAceptadaCliente;
                            cmdUpd.Parameters.Add("@comentario", SqlDbType.NVarChar, 2000).Value = jsonAnt;
                            cmdUpd.Parameters.Add("@id", SqlDbType.Int).Value = solicitudIdAnterior;
                            cmdUpd.Parameters.Add("@tipo", SqlDbType.NVarChar, 100).Value = TipoAtencionSolicitud;
                            cmdUpd.Parameters.Add("@estadoActual", SqlDbType.NVarChar, 30).Value = EstadoContrapropuesta;
                            filas = cmdUpd.ExecuteNonQuery();
                        }
                        if (filas != 1)
                            throw new InvalidOperationException("La contrapropuesta ya fue actualizada por otro usuario.");

                        RegistrarHistorialOrden(cn, tx, solAnt.OrdenId, "ACEPTADA", "COMERCIAL",
                            string.Format(CultureInfo.GetCultureInfo("es-EC"),
                                "Contrapropuesta #{0} (Ronda {1}) NO ACEPTADA por el cliente. Comercial inicia nueva negociación. Motivo: {2}",
                                solicitudIdAnterior, solAnt.Ronda < 1 ? 1 : solAnt.Ronda, motivoLimpio),
                            usuarioComercialId);

                        int siguienteRonda = (solAnt.Ronda < 1 ? 1 : solAnt.Ronda) + 1;
                        nuevaSolicitudId = CrearSolicitudEnConexion(cn, tx, solAnt.VentaId, nuevaTarifa, motivoLimpio, usuarioComercialId,
                            borrador ?? solAnt.Borrador, solicitudIdAnterior, siguienteRonda);

                        tx.Commit();
                    }
                    catch
                    {
                        try { tx.Rollback(); } catch { }
                        throw;
                    }
                }
            }
            return ObtenerSolicitudPorId(nuevaSolicitudId, usuarioComercialId);
        }

        public static SolicitudCambioTarifaDto FinalizarOportunidadPorTarifa(int solicitudId, string motivoCierre, int usuarioComercialId)
        {
            if (solicitudId <= 0) throw new InvalidOperationException("Identificador de solicitud no válido.");
            if (usuarioComercialId <= 0) throw new InvalidOperationException("Sesión de usuario no válida.");

            string motivoLimpio = (motivoCierre ?? string.Empty).Trim();
            if (motivoLimpio.Length < 5)
                throw new InvalidOperationException("Ingrese el motivo por el cual el cliente no aceptó la contrapropuesta y se finaliza la oportunidad (mínimo 5 caracteres).");
            if (motivoLimpio.Length > 350)
                motivoLimpio = motivoLimpio.Substring(0, 350);

            using (var cn = new SqlConnection(CadenaConexion))
            {
                cn.Open();
                using (var tx = cn.BeginTransaction(IsolationLevel.Serializable))
                {
                    try
                    {
                        string nombreUsuario;
                        using (var cmdU = new SqlCommand("SELECT TOP 1 LTRIM(RTRIM(usu_nombre)) FROM dbo.Usuario WHERE usu_secuencial=@u AND usu_estado='A'", cn, tx))
                        {
                            cmdU.Parameters.Add("@u", SqlDbType.Int).Value = usuarioComercialId;
                            object valU = cmdU.ExecuteScalar();
                            if (valU == null || valU == DBNull.Value)
                                throw new InvalidOperationException("El usuario no está activo en el sistema.");
                            nombreUsuario = Convert.ToString(valU).Trim();
                        }

                        SolicitudCambioTarifaDto sol = null;
                        using (var cmdRead = new SqlCommand("SELECT TOP 1 Id, Estado, Comentario FROM dbo.Xperticia360Atencion WITH (UPDLOCK, HOLDLOCK) WHERE Id=@id AND TipoAtencion=@tipo;", cn, tx))
                        {
                            cmdRead.Parameters.Add("@id", SqlDbType.Int).Value = solicitudId;
                            cmdRead.Parameters.Add("@tipo", SqlDbType.NVarChar, 100).Value = TipoAtencionSolicitud;
                            using (var rd = cmdRead.ExecuteReader())
                            {
                                if (!rd.Read()) throw new InvalidOperationException("No se encontró la solicitud #" + solicitudId + ".");
                                sol = DeserializarSolicitud(Convert.ToString(rd["Comentario"]), solicitudId, Convert.ToString(rd["Estado"]));
                            }
                        }

                        if (sol == null || sol.VentaId <= 0)
                            throw new InvalidOperationException("Datos de solicitud incompletos.");
                        if (!string.Equals(sol.Estado, EstadoContrapropuesta, StringComparison.OrdinalIgnoreCase))
                            throw new InvalidOperationException("La oportunidad solo puede cerrarse desde una contrapropuesta pendiente de respuesta del cliente.");

                        DateTime ahora = DateTime.Now;
                        sol.Estado = EstadoCerradaSinVenta;
                        sol.RespuestaCliente = "NO_ACEPTADA_CERRADA";
                        sol.UsuarioRespuestaClienteId = usuarioComercialId;
                        sol.UsuarioRespuestaClienteNombre = nombreUsuario;
                        sol.FechaRespuestaCliente = ahora;
                        sol.FechaRespuestaClienteTexto = ahora.ToString("dd/MM/yyyy HH:mm");
                        sol.MotivoRespuestaCliente = motivoLimpio;
                        sol.TarifaAutorizada = null;

                        string jsonCerrada = SerializarSolicitud(sol);
                        int filas;
                        using (var cmdUpd = new SqlCommand(@"
                            UPDATE dbo.Xperticia360Atencion
                               SET Estado = @nuevoEstado, Comentario = @comentario
                             WHERE Id = @id AND TipoAtencion = @tipo AND Estado = @estadoActual;", cn, tx))
                        {
                            cmdUpd.Parameters.Add("@nuevoEstado", SqlDbType.NVarChar, 30).Value = EstadoCerradaSinVenta;
                            cmdUpd.Parameters.Add("@comentario", SqlDbType.NVarChar, 2000).Value = jsonCerrada;
                            cmdUpd.Parameters.Add("@id", SqlDbType.Int).Value = solicitudId;
                            cmdUpd.Parameters.Add("@tipo", SqlDbType.NVarChar, 100).Value = TipoAtencionSolicitud;
                            cmdUpd.Parameters.Add("@estadoActual", SqlDbType.NVarChar, 30).Value = EstadoContrapropuesta;
                            filas = cmdUpd.ExecuteNonQuery();
                        }
                        if (filas != 1)
                            throw new InvalidOperationException("La contrapropuesta ya fue resuelta por otro usuario.");

                        using (var cmdCerrar = new SqlCommand(@"
                            UPDATE dbo.GTORDENESDEVOLUCIONES
                               SET Estado = 'CANCELAR', FechaActualizacion = GETDATE(), ActualizadoPor = @usuario
                             WHERE VentaId = @ventaId AND Estado = 'PREANALISIS';
                            UPDATE dbo.GTOrdenDevolucionGestion
                               SET Etapa = 'RECHAZADA', Aceptacion = 'RECHAZADA', Observaciones = @obs,
                                   UsuarioActualiza = @usuario, FechaActualizacion = GETDATE()
                             WHERE OrdenId = @ordenId;
                            UPDATE dbo.GTCLIENTESSERVICIOS
                               SET vendido = 0, valor = 0, iva = 0, total = 0, anticipo = 0,
                                   estado = 'CANCELADA', observacion = @obs
                             WHERE sec = @ventaId AND ISNULL(vendido, 0) = 0;", cn, tx))
                        {
                            string obsCierre = "Oportunidad cerrada sin venta tras no aceptación de contrapropuesta #" + solicitudId + ": " + motivoLimpio;
                            if (obsCierre.Length > 500) obsCierre = obsCierre.Substring(0, 500);
                            cmdCerrar.Parameters.Add("@usuario", SqlDbType.Int).Value = usuarioComercialId;
                            cmdCerrar.Parameters.Add("@ventaId", SqlDbType.Int).Value = sol.VentaId;
                            cmdCerrar.Parameters.Add("@ordenId", SqlDbType.Int).Value = sol.OrdenId;
                            cmdCerrar.Parameters.Add("@obs", SqlDbType.NVarChar, 500).Value = obsCierre;
                            cmdCerrar.ExecuteNonQuery();
                        }

                        RegistrarHistorialOrden(cn, tx, sol.OrdenId, "RECHAZADA", "COMERCIAL",
                            string.Format(CultureInfo.GetCultureInfo("es-EC"),
                                "CERRADA SIN VENTA (Contrapropuesta #{0}, Ronda {1}): Cliente no aceptó condiciones. Cerrado por {2}. Motivo: {3}",
                                solicitudId, sol.Ronda < 1 ? 1 : sol.Ronda, nombreUsuario, motivoLimpio),
                            usuarioComercialId);

                        tx.Commit();
                    }
                    catch
                    {
                        try { tx.Rollback(); } catch { }
                        throw;
                    }
                }
            }
            return ObtenerSolicitudPorId(solicitudId, usuarioComercialId);
        }

        public static ResumenEstadoTarifaVentaDto ObtenerEstadoTarifaParaVenta(int ventaId, decimal valorRecuperableActual, int usuarioActual = 0)
        {
            return ObtenerEstadoTarifaParaVenta(null, OrdenesDevolucionesService.ServicioRetencionIvaEmpresasId, ventaId, valorRecuperableActual);
        }

        private static decimal ObtenerTarifaTabla(int servicioId, decimal valorRecuperable, Datos.DB_9AE444_facturacionAvEntities db = null)
        {
            if (valorRecuperable <= 0m) return 0m;
            if (OrdenesDevolucionesService.EsServicioRetencionIvaId(servicioId))
                return GTVENTAS.CalcularTasaIvaRetencionPorMonto(valorRecuperable);

            if (db == null)
            {
                using (var consulta = new Datos.DB_9AE444_facturacionAvEntities())
                    return ObtenerTarifaTabla(servicioId, valorRecuperable, consulta);
            }

            var servicio = db.GTSERVICIOS.Find(servicioId);
            if (servicio == null)
                throw new InvalidOperationException("No se encontró el servicio del reclamo para determinar su tarifa.");
            return OrdenesDevolucionesGestionService.ObtenerTasaReclamoRenta(db, servicio, valorRecuperable);
        }

        private static List<SolicitudCambioTarifaDto> LeerHistorialVenta(int ventaId, SqlTransaction tx)
        {
            if (tx != null)
                return BuscarHistorialSolicitudesEnConexion(tx.Connection, tx, ventaId);

            using (var cn = new SqlConnection(CadenaConexion))
            {
                cn.Open();
                return BuscarHistorialSolicitudesEnConexion(cn, null, ventaId);
            }
        }

        internal static ResumenEstadoTarifaVentaDto ObtenerEstadoTarifaParaVenta(Datos.DB_9AE444_facturacionAvEntities db,
            int servicioId, int ventaId, decimal valorRecuperableActual)
        {
            decimal tarifaTabla = ObtenerTarifaTabla(servicioId, valorRecuperableActual, db);
            var resumen = new ResumenEstadoTarifaVentaDto
            {
                TarifaOriginalTabla = tarifaTabla,
                TarifaAplicable = tarifaTabla,
                TieneTarifaAutorizada = false,
                TieneSolicitudPendiente = false,
                TieneContrapropuestaPendiente = false,
                EstaCerradaSinVenta = false,
                HistorialRondas = new List<SolicitudCambioTarifaDto>()
            };

            if (ventaId <= 0) return resumen;

            var tx = (SqlTransaction)db?.Database.CurrentTransaction?.UnderlyingTransaction;
            var historial = LeerHistorialVenta(ventaId, tx);
            resumen.HistorialRondas = historial;
            var ultima = historial.Count > 0 ? historial[historial.Count - 1] : null;
            resumen.UltimaSolicitud = ultima;
            if (ultima != null)
            {
                ultima.ValorRecuperableActualOrden = valorRecuperableActual;
                if (string.Equals(ultima.Estado, EstadoPendiente, StringComparison.OrdinalIgnoreCase))
                {
                    resumen.TieneSolicitudPendiente = true;
                }
                else if (string.Equals(ultima.Estado, EstadoContrapropuesta, StringComparison.OrdinalIgnoreCase))
                {
                    resumen.TieneContrapropuestaPendiente = true;
                }
                else if (string.Equals(ultima.Estado, EstadoCerradaSinVenta, StringComparison.OrdinalIgnoreCase))
                {
                    resumen.EstaCerradaSinVenta = true;
                }
                else if ((string.Equals(ultima.Estado, EstadoAprobada, StringComparison.OrdinalIgnoreCase)
                        || string.Equals(ultima.Estado, EstadoAceptadaCliente, StringComparison.OrdinalIgnoreCase))
                    && ultima.TarifaAutorizada.HasValue
                    && ultima.TarifaAutorizada.Value > 0m
                    && decimal.Round(valorRecuperableActual, 2, MidpointRounding.AwayFromZero) == decimal.Round(ultima.ValorRecuperableBase, 2, MidpointRounding.AwayFromZero))
                {
                    resumen.TieneTarifaAutorizada = true;
                    resumen.TarifaAplicable = ultima.TarifaAutorizada.Value;
                }
            }

            return resumen;
        }

        public static void ValidarPuedeCerrarVentaDefinitiva(int ventaId, decimal valorRecuperableActual, decimal tasaRecibida, out decimal tarifaOficial)
        {
            tarifaOficial = ValidarPuedeCerrarVentaDefinitiva(null, OrdenesDevolucionesService.ServicioRetencionIvaEmpresasId,
                ventaId, valorRecuperableActual, tasaRecibida);
        }

        internal static decimal ValidarPuedeCerrarVentaDefinitiva(Datos.DB_9AE444_facturacionAvEntities db,
            int servicioId, int ventaId, decimal valorRecuperableActual, decimal tasaRecibida)
        {
            var estado = ObtenerEstadoTarifaParaVenta(db, servicioId, ventaId, valorRecuperableActual);
            ValidarSinBloqueoTarifario(estado);
            decimal tarifaOficial = estado.TarifaAplicable;
            if (tarifaOficial <= 0m || tarifaOficial > 100m)
                throw new InvalidOperationException("No se pudo determinar una tarifa válida para el valor recuperable confirmado.");

            decimal tasaNorm = decimal.Round(tasaRecibida, 2, MidpointRounding.AwayFromZero);
            if (tasaNorm != decimal.Round(tarifaOficial, 2, MidpointRounding.AwayFromZero))
            {
                throw new InvalidOperationException(string.Format(CultureInfo.GetCultureInfo("es-EC"),
                    "La tarifa enviada ({0:0.##}%) no coincide con la tarifa autorizada/vigente ({1:0.##}%). Para aplicar otra tarifa debe enviar una solicitud de cambio de tarifa.",
                    tasaNorm, tarifaOficial));
            }
            return tarifaOficial;
        }

        internal static void ValidarSinBloqueoTarifario(ResumenEstadoTarifaVentaDto estado)
        {
            if (estado.TieneSolicitudPendiente)
                throw new InvalidOperationException("No se puede finalizar la venta definitiva ni enviar a Análisis/Anticipo mientras exista una solicitud de cambio de tarifa (#"
                    + estado.UltimaSolicitud.SolicitudId + ") pendiente de autorización por Administrador o Gerencia General.");
            if (estado.TieneContrapropuestaPendiente)
                throw new InvalidOperationException("No se puede finalizar la venta definitiva ni enviar a Análisis/Anticipo mientras exista una contrapropuesta de tarifa (#"
                    + estado.UltimaSolicitud.SolicitudId + ") pendiente de respuesta del cliente.");
            if (estado.EstaCerradaSinVenta)
                throw new InvalidOperationException("La oportunidad fue cerrada sin venta por no aceptación de las condiciones tarifarias (#"
                    + estado.UltimaSolicitud.SolicitudId + ").");
        }

        public static SolicitudCambioTarifaDto ObtenerSolicitudPorId(int solicitudId, int usuarioActualId)
        {
            if (solicitudId <= 0) return null;
            using (var cn = new SqlConnection(CadenaConexion))
            {
                cn.Open();
                const string sql = @"
                    SELECT TOP 1
                        A.Id, A.Estado, A.Comentario,
                        ISNULL(O.ValorRecuperable, 0) AS ValorRecuperableActual
                    FROM dbo.Xperticia360Atencion A
                    LEFT JOIN dbo.GTORDENESDEVOLUCIONES O ON O.VentaId = TRY_CAST(SUBSTRING(A.Comentario, 1, 0) AS INT)
                    WHERE A.Id = @id AND A.TipoAtencion = @tipo;";
                // Consultar Xperticia360Atencion directamente y enriquecer ValorRecuperable actual
                SolicitudCambioTarifaDto dto = null;
                using (var cmd = new SqlCommand("SELECT TOP 1 Id, Estado, Comentario FROM dbo.Xperticia360Atencion WHERE Id=@id AND TipoAtencion=@tipo", cn))
                {
                    cmd.Parameters.Add("@id", SqlDbType.Int).Value = solicitudId;
                    cmd.Parameters.Add("@tipo", SqlDbType.NVarChar, 100).Value = TipoAtencionSolicitud;
                    using (var rd = cmd.ExecuteReader())
                    {
                        if (!rd.Read()) return null;
                        dto = DeserializarSolicitud(Convert.ToString(rd["Comentario"]), Convert.ToInt32(rd["Id"]), Convert.ToString(rd["Estado"]));
                    }
                }
                if (dto == null) return null;

                using (var cmdVal = new SqlCommand("SELECT TOP 1 ISNULL(ValorRecuperable, 0) FROM dbo.GTORDENESDEVOLUCIONES WHERE VentaId = @v", cn))
                {
                    cmdVal.Parameters.Add("@v", SqlDbType.Int).Value = dto.VentaId;
                    object val = cmdVal.ExecuteScalar();
                    dto.ValorRecuperableActualOrden = (val == null || val == DBNull.Value) ? 0m : decimal.Round(Convert.ToDecimal(val), 2, MidpointRounding.AwayFromZero);
                }

                EvaluarPermisoResolucion(cn, dto, usuarioActualId);
                dto.HistorialRondas = BuscarHistorialSolicitudesEnConexion(cn, null, dto.VentaId);
                return dto;
            }
        }

        public static List<SolicitudCambioTarifaDto> ListarSolicitudesParaUsuario(int usuarioActualId, string filtroEstado = null)
        {
            var lista = new List<SolicitudCambioTarifaDto>();
            if (usuarioActualId <= 0) return lista;

            using (var cn = new SqlConnection(CadenaConexion))
            {
                cn.Open();
                bool esAutorizador = EsUsuarioAutorizadoEnConexion(cn, null, usuarioActualId);

                string sql = @"
                    SELECT A.Id, A.Estado, A.Comentario
                    FROM dbo.Xperticia360Atencion A
                    WHERE A.TipoAtencion = @tipo
                      AND (@filtro IS NULL OR A.Estado = @filtro)
                      AND (@esAutorizador = 1 OR A.UsuarioId = @usuario)
                    ORDER BY CASE WHEN A.Estado = N'PENDIENTE' THEN 0 WHEN A.Estado = N'CONTRAPROPUESTA' THEN 1 ELSE 2 END, A.Id DESC;";

                using (var cmd = new SqlCommand(sql, cn))
                {
                    cmd.Parameters.Add("@tipo", SqlDbType.NVarChar, 100).Value = TipoAtencionSolicitud;
                    cmd.Parameters.Add("@filtro", SqlDbType.NVarChar, 30).Value = string.IsNullOrWhiteSpace(filtroEstado) ? (object)DBNull.Value : filtroEstado.Trim().ToUpperInvariant();
                    cmd.Parameters.Add("@esAutorizador", SqlDbType.Int).Value = esAutorizador ? 1 : 0;
                    cmd.Parameters.Add("@usuario", SqlDbType.Int).Value = usuarioActualId;

                    using (var rd = cmd.ExecuteReader())
                    {
                        while (rd.Read())
                        {
                            var dto = DeserializarSolicitud(Convert.ToString(rd["Comentario"]), Convert.ToInt32(rd["Id"]), Convert.ToString(rd["Estado"]));
                            if (dto != null) lista.Add(dto);
                        }
                    }
                }

                foreach (var dto in lista)
                {
                    EvaluarPermisoResolucion(cn, dto, usuarioActualId);
                }
            }
            return lista;
        }

        private static void EvaluarPermisoResolucion(SqlConnection cn, SolicitudCambioTarifaDto dto, int usuarioActualId)
        {
            if (dto == null) return;
            if (!string.Equals(dto.Estado, EstadoPendiente, StringComparison.OrdinalIgnoreCase))
            {
                dto.PuedeResolverUsuarioActual = false;
                dto.MotivoBloqueoResolucion = "La solicitud no se encuentra pendiente de resolución interna (" + dto.Estado + ").";
                return;
            }
            if (dto.UsuarioSolicitanteId == usuarioActualId)
            {
                dto.PuedeResolverUsuarioActual = false;
                dto.MotivoBloqueoResolucion = "El solicitante no puede aprobar, contraproponer ni rechazar su propia solicitud.";
                return;
            }
            if (!EsUsuarioAutorizadoEnConexion(cn, null, usuarioActualId))
            {
                dto.PuedeResolverUsuarioActual = false;
                dto.MotivoBloqueoResolucion = "Solo usuarios activos con perfil ADMINISTRADOR o GERENCIA GENERAL pueden resolver esta solicitud.";
                return;
            }
            dto.PuedeResolverUsuarioActual = true;
            dto.MotivoBloqueoResolucion = string.Empty;
        }

        private static List<SolicitudCambioTarifaDto> BuscarHistorialSolicitudesEnConexion(SqlConnection cn, SqlTransaction tx, int ventaId)
        {
            var historial = new List<SolicitudCambioTarifaDto>();
            if (ventaId <= 0) return historial;
            string patronVenta = "\"VentaId\":" + ventaId.ToString(CultureInfo.InvariantCulture);
            const string sql = @"
                SELECT Id, Estado, Comentario
                FROM dbo.Xperticia360Atencion WITH (HOLDLOCK)
                WHERE TipoAtencion = @tipo
                  AND CHARINDEX(@patron, Comentario) > 0
                ORDER BY Id ASC;";

            using (var cmd = new SqlCommand(sql, cn, tx))
            {
                cmd.Parameters.Add("@tipo", SqlDbType.NVarChar, 100).Value = TipoAtencionSolicitud;
                cmd.Parameters.Add("@patron", SqlDbType.NVarChar, 100).Value = patronVenta;
                using (var rd = cmd.ExecuteReader())
                {
                    while (rd.Read())
                    {
                        var dto = DeserializarSolicitud(Convert.ToString(rd["Comentario"]), Convert.ToInt32(rd["Id"]), Convert.ToString(rd["Estado"]));
                        if (dto != null && dto.VentaId == ventaId)
                            historial.Add(dto);
                    }
                }
            }
            return historial;
        }

        private static SolicitudCambioTarifaDto BuscarUltimaSolicitudEnConexion(SqlConnection cn, SqlTransaction tx, int ventaId, string estadoFiltro)
        {
            string patronVenta = "\"VentaId\":" + ventaId.ToString(CultureInfo.InvariantCulture);
            const string sql = @"
                SELECT TOP 20 Id, Estado, Comentario
                FROM dbo.Xperticia360Atencion WITH (HOLDLOCK)
                WHERE TipoAtencion = @tipo
                  AND CHARINDEX(@patron, Comentario) > 0
                  AND (@estado IS NULL OR Estado = @estado)
                ORDER BY Id DESC;";

            using (var cmd = new SqlCommand(sql, cn, tx))
            {
                cmd.Parameters.Add("@tipo", SqlDbType.NVarChar, 100).Value = TipoAtencionSolicitud;
                cmd.Parameters.Add("@patron", SqlDbType.NVarChar, 100).Value = patronVenta;
                cmd.Parameters.Add("@estado", SqlDbType.NVarChar, 30).Value = string.IsNullOrWhiteSpace(estadoFiltro) ? (object)DBNull.Value : estadoFiltro;
                using (var rd = cmd.ExecuteReader())
                {
                    while (rd.Read())
                    {
                        var dto = DeserializarSolicitud(Convert.ToString(rd["Comentario"]), Convert.ToInt32(rd["Id"]), Convert.ToString(rd["Estado"]));
                        if (dto != null && dto.VentaId == ventaId)
                            return dto;
                    }
                }
            }
            return null;
        }

        private static List<int> ObtenerDestinatariosAutorizadores(SqlConnection cn, SqlTransaction tx, int usuarioExcluir)
        {
            var ids = new List<int>();
            const string sql = @"
                SELECT U.usu_secuencial
                FROM dbo.Usuario U
                INNER JOIN dbo.USUARIOTIPO UT ON UT.idTipoUsuario = U.tipoUsuario AND ISNULL(UT.estado, 0) = 1
                WHERE U.usu_estado = 'A'
                  AND U.tipoUsuario IN (1, 13)
                  AND UPPER(LTRIM(RTRIM(UT.descripcion))) IN (N'ADMINISTRADOR', N'GERENCIA GENERAL')
                  AND U.usu_secuencial <> @excluir
                ORDER BY U.usu_secuencial;";
            using (var cmd = new SqlCommand(sql, cn, tx))
            {
                cmd.Parameters.Add("@excluir", SqlDbType.Int).Value = usuarioExcluir;
                using (var rd = cmd.ExecuteReader())
                {
                    while (rd.Read()) ids.Add(rd.GetInt32(0));
                }
            }
            return ids;
        }

        private static void InsertarMensajesBandeja(SqlConnection cn, SqlTransaction tx, int remitenteId,
            List<int> destinatarios, string mensaje, int solicitudId, string origen, string estado, int ventaId)
        {
            const string sql = @"
                INSERT INTO dbo.Mensajes
                    (RemitenteID, DestinatarioID, Mensaje, FechaEnvio, Leido, MensajePadreID, origen, estado, idServicio)
                VALUES
                    (@rem, @dest, @msg, GETDATE(), 0, @solId, @origen, @estado, @ventaId);";
            using (var cmd = new SqlCommand(sql, cn, tx))
            {
                cmd.Parameters.Add("@rem", SqlDbType.Int).Value = remitenteId;
                var pDest = cmd.Parameters.Add("@dest", SqlDbType.Int);
                cmd.Parameters.Add("@msg", SqlDbType.NVarChar, -1).Value = mensaje;
                cmd.Parameters.Add("@solId", SqlDbType.Int).Value = solicitudId;
                cmd.Parameters.Add("@origen", SqlDbType.VarChar, 50).Value = origen;
                cmd.Parameters.Add("@estado", SqlDbType.VarChar, 50).Value = estado;
                cmd.Parameters.Add("@ventaId", SqlDbType.Int).Value = ventaId;
                foreach (int d in destinatarios.Distinct())
                {
                    pDest.Value = d;
                    cmd.ExecuteNonQuery();
                }
            }
        }

        private static void RegistrarHistorialOrden(SqlConnection cn, SqlTransaction tx, int ordenId,
            string etapa, string departamento, string observacion, int usuarioId)
        {
            const string sql = @"
                IF OBJECT_ID('dbo.GTOrdenDevolucionHistorial','U') IS NOT NULL
                BEGIN
                    INSERT INTO dbo.GTOrdenDevolucionHistorial
                        (OrdenId, Etapa, Departamento, Aceptacion, Observaciones, Evidencia, UsuarioId, Fecha)
                    VALUES
                        (@ordenId, @etapa, @depto, 'ACEPTADA', @obs, NULL, @usuario, GETDATE());
                END";
            using (var cmd = new SqlCommand(sql, cn, tx))
            {
                cmd.Parameters.Add("@ordenId", SqlDbType.Int).Value = ordenId;
                cmd.Parameters.Add("@etapa", SqlDbType.VarChar, 25).Value = string.IsNullOrWhiteSpace(etapa) ? "ACEPTADA" : etapa;
                cmd.Parameters.Add("@depto", SqlDbType.VarChar, 20).Value = string.IsNullOrWhiteSpace(departamento) ? "COMERCIAL" : departamento;
                cmd.Parameters.Add("@obs", SqlDbType.NVarChar, 2000).Value = observacion.Length > 2000 ? observacion.Substring(0, 2000) : observacion;
                cmd.Parameters.Add("@usuario", SqlDbType.Int).Value = usuarioId;
                cmd.ExecuteNonQuery();
            }
        }

        private static void ActualizarComentarioSolicitud(SqlConnection cn, SqlTransaction tx, int solicitudId, string estado, SolicitudCambioTarifaDto dto)
        {
            string json = SerializarSolicitud(dto);
            using (var cmd = new SqlCommand("UPDATE dbo.Xperticia360Atencion SET Comentario=@c, Estado=@e WHERE Id=@id", cn, tx))
            {
                cmd.Parameters.Add("@c", SqlDbType.NVarChar, 2000).Value = json;
                cmd.Parameters.Add("@e", SqlDbType.NVarChar, 30).Value = estado;
                cmd.Parameters.Add("@id", SqlDbType.Int).Value = solicitudId;
                cmd.ExecuteNonQuery();
            }
        }

        private static void CalcularHonorariosConDescuentoYCargo(
            int servicioId, decimal valorRecuperable, decimal tasa, decimal ivaPct, BorradorVentaTarifaDto borrador,
            out decimal baseImp, out decimal valorIva, out decimal total)
        {
            decimal cargo = borrador != null && borrador.CargoExtra > 0m ? borrador.CargoExtra : 0m;
            decimal descPct = borrador != null && borrador.DescuentoPorcentaje > 0m ? borrador.DescuentoPorcentaje : 0m;
            if (OrdenesDevolucionesService.EsServicioReclamoRentaId(servicioId))
            {
                var resumen = OrdenesDevolucionesGestionService.CalcularResumenDevolucion(valorRecuperable, tasa, descPct, cargo, ivaPct);
                baseImp = resumen.BaseImponible;
                valorIva = resumen.ValorIva;
                total = resumen.Total;
                return;
            }

            decimal precioBase = decimal.Round(valorRecuperable * tasa / 100m, 2, MidpointRounding.AwayFromZero);
            decimal subtotal = precioBase + cargo;
            decimal desc = decimal.Round(subtotal * descPct / 100m, 2, MidpointRounding.AwayFromZero);
            baseImp = decimal.Round(Math.Max(0m, subtotal - desc), 2, MidpointRounding.AwayFromZero);
            valorIva = decimal.Round(baseImp * ivaPct / 100m, 2, MidpointRounding.AwayFromZero);
            total = decimal.Round(baseImp + valorIva, 2, MidpointRounding.AwayFromZero);
        }

        private static string ConstruirPeriodoTexto(DateTime? desde, DateTime? hasta, string anio, string mes, string anioHasta, string mesHasta)
        {
            var es = new CultureInfo("es-EC");
            if (desde.HasValue && hasta.HasValue)
                return string.Format(es, "{0:MMMM yyyy} A {1:MMMM yyyy}", desde.Value, hasta.Value).ToUpperInvariant();
            string ini = ((mes ?? "") + " " + (anio ?? "")).Trim();
            string fin = ((mesHasta ?? "") + " " + (anioHasta ?? "")).Trim();
            return (ini + " A " + fin).Trim().ToUpperInvariant();
        }

        private static string RecortarTexto(string valor, int maxLen)
        {
            if (string.IsNullOrEmpty(valor) || valor.Length <= maxLen) return valor;
            return valor.Substring(0, maxLen);
        }

        private static string SerializarSolicitud(SolicitudCambioTarifaDto dto)
        {
            var ser = new JavaScriptSerializer { MaxJsonLength = 8192 };
            string json = ser.Serialize(dto);
            if (json.Length <= 2000) return json;

            if (dto.Borrador != null)
            {
                dto.Borrador.Especificaciones = RecortarTexto(dto.Borrador.Especificaciones, 120);
                dto.Borrador.Detalle = RecortarTexto(dto.Borrador.Detalle, 120);
                json = ser.Serialize(dto);
            }
            if (json.Length <= 2000) return json;

            dto.MotivoSolicitud = RecortarTexto(dto.MotivoSolicitud, 220);
            dto.MotivoRechazo = RecortarTexto(dto.MotivoRechazo, 220);
            dto.MotivoContrapropuesta = RecortarTexto(dto.MotivoContrapropuesta, 220);
            dto.MotivoRespuestaCliente = RecortarTexto(dto.MotivoRespuestaCliente, 220);
            dto.ClienteNombre = RecortarTexto(dto.ClienteNombre, 80);
            dto.PeriodoFiscal = RecortarTexto(dto.PeriodoFiscal, 60);
            json = ser.Serialize(dto);
            if (json.Length <= 2000) return json;

            if (dto.Borrador != null)
            {
                dto.Borrador.Especificaciones = null;
                dto.Borrador.Detalle = null;
            }
            dto.MotivoSolicitud = RecortarTexto(dto.MotivoSolicitud, 120);
            dto.MotivoRechazo = RecortarTexto(dto.MotivoRechazo, 120);
            dto.MotivoContrapropuesta = RecortarTexto(dto.MotivoContrapropuesta, 120);
            dto.MotivoRespuestaCliente = RecortarTexto(dto.MotivoRespuestaCliente, 120);
            json = ser.Serialize(dto);
            if (json.Length <= 2000) return json;

            throw new InvalidOperationException("Los datos de la solicitud exceden el límite de almacenamiento permitido (2000 caracteres). Resuma los motivos ingresados.");
        }

        private static SolicitudCambioTarifaDto DeserializarSolicitud(string json, int idFallback, string estadoFallback)
        {
            if (string.IsNullOrWhiteSpace(json)) return null;
            try
            {
                var ser = new JavaScriptSerializer();
                var dto = ser.Deserialize<SolicitudCambioTarifaDto>(json);
                if (dto != null)
                {
                    if (dto.SolicitudId <= 0) dto.SolicitudId = idFallback;
                    if (!string.IsNullOrWhiteSpace(estadoFallback)) dto.Estado = estadoFallback.Trim().ToUpperInvariant();
                }
                return dto;
            }
            catch
            {
                return null;
            }
        }
    }
}
