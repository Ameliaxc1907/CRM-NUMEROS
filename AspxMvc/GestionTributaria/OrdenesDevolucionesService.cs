using System;
using System.Collections.Generic;
using System.Linq;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.Globalization;

namespace AspxMvc.GestionTributaria
{
    internal static class OrdenesDevolucionesService
    {
        internal const string EstadoPreanalisis = "PREANALISIS";
        internal const string EstadoProcesar = "PROCESAR";
        internal const string EstadoCancelar = "CANCELAR";
        internal const string EstadoFinalizado = "FINALIZADO";
        internal const int ServicioIvaDiscapacitadosId = 60;
        internal const int ServicioIvaTerceraEdadId = 61;

        internal const int ServicioRetencionIvaEmpresasId = 66;
        internal const int ServicioRetencionIvaNaturalesId = 67;
        internal const int ServicioReclamoRentaEmpresasId = 68;
        internal const int ServicioReclamoRentaNaturalesId = 69;

        internal static bool EsServicioRetencionIvaId(int servicioId)
        {
            return servicioId == ServicioRetencionIvaEmpresasId || servicioId == ServicioRetencionIvaNaturalesId;
        }

        internal static bool EsServicioReclamoRentaId(int servicioId)
        {
            return servicioId == ServicioReclamoRentaEmpresasId || servicioId == ServicioReclamoRentaNaturalesId;
        }

        internal static bool EsServicioIvaEspecialSinPrecioVenta(int servicioId)
        {
            return servicioId == ServicioIvaDiscapacitadosId || servicioId == ServicioIvaTerceraEdadId;
        }

        internal static bool EsTerceraEdad(string servicio)
        {
            return Normalizar(servicio) == "DEVOLUCION IVA TERCERA EDAD";
        }

        internal static int ObtenerGrupoTerceraEdad(int clienteId)
        {
            DataTable grupo = Consultar("SELECT Grupo FROM GTCLIENTEGRUPOTERCERAEDAD WHERE ClienteId=@cliente",
                new SqlParameter("@cliente", clienteId));
            return grupo.Rows.Count == 0 ? 2 : Convert.ToInt32(grupo.Rows[0]["Grupo"], CultureInfo.InvariantCulture);
        }

        internal static void RegistrarGrupoTerceraEdad(Datos.DB_9AE444_facturacionAvEntities contexto,
            int clienteId, int usuarioId)
        {
            contexto.Database.ExecuteSqlCommand(@"
IF NOT EXISTS (SELECT 1 FROM GTCLIENTEGRUPOTERCERAEDAD WITH (UPDLOCK, HOLDLOCK) WHERE ClienteId=@cliente)
    INSERT INTO GTCLIENTEGRUPOTERCERAEDAD (ClienteId, Grupo, FechaAsignacion, AsignadoPor)
    VALUES (@cliente, 2, GETDATE(), @usuario);",
                new SqlParameter("@cliente", clienteId), new SqlParameter("@usuario", usuarioId));
        }

        internal sealed class ResultadoSincronizacionGrupoTerceraEdad
        {
            public int TotalRecibidos { get; set; }
            public int DuplicadosEnLista { get; set; }
            public int InsertadosGrupo1 { get; set; }
            public int ActualizadosAGrupo1 { get; set; }
            public int YaEranGrupo1 { get; set; }
            public List<string> NoEncontrados { get; private set; }
            public List<string> Inconsistencias { get; private set; }

            public ResultadoSincronizacionGrupoTerceraEdad()
            {
                NoEncontrados = new List<string>();
                Inconsistencias = new List<string>();
            }
        }

        // Preparado para incorporar la lista oficial de clientes antiguos (Grupo 1) del servicio 61.
        // No se invoca automáticamente; requiere confirmación/carga explícita de la lista oficial.
        internal static ResultadoSincronizacionGrupoTerceraEdad SincronizarListaOficialTerceraEdad(
            IEnumerable<string> identificaciones, int usuarioId, bool soloValidar = false)
        {
            var resultado = new ResultadoSincronizacionGrupoTerceraEdad();
            if (identificaciones == null) return resultado;

            var unicos = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (string raw in identificaciones)
            {
                resultado.TotalRecibidos++;
                string valor = (raw ?? string.Empty).Trim();
                if (string.IsNullOrEmpty(valor))
                {
                    resultado.Inconsistencias.Add("Identificación vacía en la lista oficial.");
                    continue;
                }
                if (!unicos.Add(valor))
                    resultado.DuplicadosEnLista++;
            }

            if (unicos.Count == 0) return resultado;

            using (var db = new Datos.DB_9AE444_facturacionAvEntities())
            using (var tx = db.Database.BeginTransaction(IsolationLevel.Serializable))
            {
                foreach (string ident in unicos)
                {
                    var clientes = db.CLIENTES
                        .Where(c => c.numeroIdentificacion != null && c.numeroIdentificacion.Trim() == ident)
                        .Select(c => new { c.codCliente, c.estado })
                        .ToList();

                    if (clientes.Count == 0)
                    {
                        resultado.NoEncontrados.Add(ident);
                        continue;
                    }
                    if (clientes.Count > 1)
                    {
                        resultado.Inconsistencias.Add("Identificación duplicada en CLIENTES: " + ident + " (" + clientes.Count + " registros).");
                        continue;
                    }

                    int clienteId = clientes[0].codCliente;
                    if (!string.Equals((clientes[0].estado ?? string.Empty).Trim(), "A", StringComparison.OrdinalIgnoreCase))
                        resultado.Inconsistencias.Add("Cliente inactivo en CLIENTES: " + ident + " (codCliente=" + clienteId + ").");

                    var grupoActual = db.Database.SqlQuery<byte?>(
                        "SELECT CAST(Grupo AS tinyint) FROM dbo.GTCLIENTEGRUPOTERCERAEDAD WITH (UPDLOCK, HOLDLOCK) WHERE ClienteId=@cliente",
                        new SqlParameter("@cliente", clienteId)).FirstOrDefault();

                    if (!grupoActual.HasValue)
                    {
                        resultado.InsertadosGrupo1++;
                        if (!soloValidar)
                            db.Database.ExecuteSqlCommand(
                                "INSERT INTO dbo.GTCLIENTEGRUPOTERCERAEDAD (ClienteId, Grupo, FechaAsignacion, AsignadoPor) VALUES (@cliente, 1, GETDATE(), @usuario)",
                                new SqlParameter("@cliente", clienteId),
                                new SqlParameter("@usuario", usuarioId > 0 ? (object)usuarioId : DBNull.Value));
                    }
                    else if (grupoActual.Value != 1)
                    {
                        resultado.ActualizadosAGrupo1++;
                        if (!soloValidar)
                            db.Database.ExecuteSqlCommand(
                                "UPDATE dbo.GTCLIENTEGRUPOTERCERAEDAD SET Grupo = 1, FechaAsignacion = GETDATE(), AsignadoPor = @usuario WHERE ClienteId = @cliente",
                                new SqlParameter("@cliente", clienteId),
                                new SqlParameter("@usuario", usuarioId > 0 ? (object)usuarioId : DBNull.Value));
                    }
                    else
                    {
                        resultado.YaEranGrupo1++;
                    }
                }

                if (!soloValidar)
                    tx.Commit();
            }

            return resultado;
        }

        private static string CadenaConexion
        {
            get
            {
                var conn = ConfigurationManager.ConnectionStrings["DB_9AE444_facturacionAvConnectionString"];
                if (conn != null && !string.IsNullOrWhiteSpace(conn.ConnectionString)) return conn.ConnectionString;
                return "Server=localhost;Database=db_aab800_numerosacesores;Trusted_Connection=True;";
            }
        }
        internal static DataTable ObtenerServiciosPermitidos()
        {
            const string consulta = @"
SELECT idServicio, descripcion
FROM GTSERVICIOS WITH (NOLOCK)
WHERE UPPER(LTRIM(RTRIM(descripcion))) IN (
    'DEVOLUCION IVA DISCAPACITADOS',
    'DEVOLUCION IVA TERCERA EDAD',
    'DEVOLUCION DE RETENCION EN LA FUENTE DE IVA EMPRESAS',
    'DEVOLUCION DE RETENCION EN LA FUENTE DE IVA NATURALES',
    'RECLAMO DE IVA EMPRESAS',
    'RECLAMO DE IVA NATURALES',
    'RECLAMO DE RENTA EMPRESAS',
    'RECLAMO DE RENTA NATURALES')
ORDER BY descripcion;";
            return Consultar(consulta);
        }

        internal static DataRow ObtenerCliente(int clienteId)
        {
            DataTable tabla = Consultar(@"
SELECT TOP (1) C.codCliente, C.nombreRazonSocial, C.idVendedor, C.idEjecutivoCuenta,
       COALESCE(NULLIF(V.nombre,''), NULLIF(U.usu_nombre,''), 'Sin vendedor asignado') AS Vendedor
FROM CLIENTES C
LEFT JOIN VENDEDOR V ON V.idUsuario=C.idVendedor
LEFT JOIN Usuario U ON U.usu_secuencial=C.idVendedor
WHERE C.codCliente=@cliente AND C.estado='A';",
                new SqlParameter("@cliente", clienteId));
            return tabla.Rows.Count == 0 ? null : tabla.Rows[0];
        }

        internal static DateTime CalcularFechaEntrega(string servicio, DateTime fechaVenta)
        {
            string nombre = Normalizar(servicio);
            int dias = nombre == "DEVOLUCION IVA DISCAPACITADOS" || nombre == "DEVOLUCION IVA TERCERA EDAD"
                ? 2
                : nombre == "DEVOLUCION DE RETENCION EN LA FUENTE DE IVA EMPRESAS" || nombre == "RECLAMO DE IVA EMPRESAS" || nombre == "RECLAMO DE RENTA EMPRESAS" ? 10 : 5;
            return SumarDiasHabiles(fechaVenta.Date, dias);
        }

        internal static bool EsServicioRentaPorDescripcion(string servicio)
        {
            if (string.IsNullOrWhiteSpace(servicio)) return false;
            string normalizado = Normalizar(servicio).ToUpperInvariant();
            return normalizado == "RECLAMO DE RENTA NATURALES"
                || normalizado == "RECLAMO RENTA NATURALES"
                || normalizado == "RECLAMO DE RENTA EMPRESAS"
                || normalizado == "RECLAMO RENTA EMPRESAS";
        }

        internal static bool EsServicioRentaId(int servicioId)
        {
            return EsReclamoRentaId(servicioId) || servicioId == 97 || servicioId == 98;
        }

        internal static bool EsReclamoRentaId(int servicioId)
        {
            return servicioId == 68 || servicioId == 69;
        }

        internal static bool EsServicioReclamoId(int servicioId)
        {
            return EsServicioRetencionIvaId(servicioId) || EsReclamoRentaId(servicioId);
        }

        internal static void ValidarOrdenNoDuplicada(int clienteId, int servicioId, string anioFiscal)
        {
            using (SqlConnection conexion = new SqlConnection(CadenaConexion))
            {
                conexion.Open();
                using (SqlTransaction transaccion = conexion.BeginTransaction(IsolationLevel.ReadCommitted))
                {
                    ValidarOrdenNoDuplicada(conexion, transaccion, clienteId, servicioId, anioFiscal);
                    transaccion.Commit();
                }
            }
        }

        internal static void ValidarOrdenNoDuplicada(SqlConnection conexion, SqlTransaction transaccion, int clienteId, int servicioId, string anioFiscal)
        {
            const string sql = @"
SELECT TOP (1)
    O.Id,
    ISNULL(G.Etapa, O.Estado) AS EstadoEfectivo
FROM dbo.GTORDENESDEVOLUCIONES O WITH (UPDLOCK, HOLDLOCK)
INNER JOIN dbo.GTCLIENTESSERVICIOS CS WITH (UPDLOCK, HOLDLOCK) ON CS.sec = O.VentaId
LEFT JOIN dbo.GTOrdenDevolucionGestion G WITH (UPDLOCK, HOLDLOCK) ON G.OrdenId = O.Id
WHERE CS.idCliente = @clienteId
  AND CS.idServicio = @servicioId
  AND (
        (NULLIF(LTRIM(RTRIM(CS.anio)), '') IS NOT NULL AND CS.anio = @anioFiscal)
        OR
        (NULLIF(LTRIM(RTRIM(CS.anio)), '') IS NULL AND YEAR(O.FechaDesde) = TRY_CAST(@anioFiscal AS INT))
      )
  AND ISNULL(CS.estadoEliminado, 'NO') <> 'SI'
  AND ISNULL(G.Etapa, O.Estado) NOT IN ('FINALIZADO', 'FINALIZADA', 'CLIENTE_RECHAZO', 'CLIENTE_RECHAZA', 'RECHAZADA', 'CANCELAR', 'CANCELADO', 'CANCELADA')
ORDER BY O.Id DESC;";

            using (SqlCommand cmd = new SqlCommand(sql, conexion, transaccion))
            {
                cmd.Parameters.Add(new SqlParameter("@clienteId", SqlDbType.Int) { Value = clienteId });
                cmd.Parameters.Add(new SqlParameter("@servicioId", SqlDbType.Int) { Value = servicioId });
                cmd.Parameters.Add(new SqlParameter("@anioFiscal", SqlDbType.VarChar, 10) { Value = anioFiscal ?? string.Empty });

                using (SqlDataReader reader = cmd.ExecuteReader())
                {
                    if (reader.Read())
                    {
                        int ordenExistenteId = reader.GetInt32(0);
                        string estadoEfectivo = reader.IsDBNull(1) ? "EN CURSO" : reader.GetString(1);

                        string estadoAmigable;
                        switch (estadoEfectivo.Trim().ToUpperInvariant())
                        {
                            case "PREANALISIS":
                            case "PROCESAR":
                            case "DOCUMENTACION_PENDIENTE":
                                estadoAmigable = "DOCUMENTACION PENDIENTE";
                                break;
                            case "ANALISIS":
                            case "EN_ANALISIS":
                                estadoAmigable = "EN ANALISIS";
                                break;
                            case "ACEPTADA":
                            case "ORDENES_ACEPTADAS":
                            case "EN_SEGUIMIENTO":
                            case "EN_TRAMITE":
                                estadoAmigable = "EN TRAMITE";
                                break;
                            case "COBRANZA":
                            case "EN_COBRANZA":
                                estadoAmigable = "EN COBRANZA";
                                break;
                            default:
                                estadoAmigable = estadoEfectivo;
                                break;
                        }

                        throw new InvalidOperationException(string.Format(
                            CultureInfo.InvariantCulture,
                            "Ya existe una orden en curso (Orden #{0}, Estado: {1}) para este cliente en el ejercicio fiscal {2}.",
                            ordenExistenteId,
                            estadoAmigable,
                            anioFiscal));
                    }
                }
            }
        }

        internal static bool ExisteOrdenActivaRenta(int clienteId, string anioFiscal, out int ordenId, out int ventaId, out string estadoAmigable)
        {
            ordenId = 0;
            ventaId = 0;
            estadoAmigable = string.Empty;

            if (clienteId <= 0 || string.IsNullOrWhiteSpace(anioFiscal))
                return false;

            const string sql = @"
SELECT TOP (1)
    O.Id,
    O.VentaId,
    ISNULL(G.Etapa, O.Estado) AS EstadoEfectivo
FROM dbo.GTORDENESDEVOLUCIONES O WITH (NOLOCK)
INNER JOIN dbo.GTCLIENTESSERVICIOS CS WITH (NOLOCK) ON CS.sec = O.VentaId
INNER JOIN dbo.GTSERVICIOS S WITH (NOLOCK) ON S.idServicio = CS.idServicio
LEFT JOIN dbo.GTOrdenDevolucionGestion G WITH (NOLOCK) ON G.OrdenId = O.Id
WHERE CS.idCliente = @clienteId
  AND UPPER(LTRIM(RTRIM(S.descripcion))) IN ('RECLAMO DE RENTA NATURALES', 'RECLAMO DE RENTA EMPRESAS')
  AND (
        (NULLIF(LTRIM(RTRIM(CS.anio)), '') IS NOT NULL AND CS.anio = @anioFiscal)
        OR
        (NULLIF(LTRIM(RTRIM(CS.anio)), '') IS NULL AND YEAR(O.FechaDesde) = TRY_CAST(@anioFiscal AS INT))
      )
  AND ISNULL(CS.estadoEliminado, 'NO') <> 'SI'
  AND ISNULL(G.Etapa, O.Estado) NOT IN ('FINALIZADO', 'FINALIZADA', 'CLIENTE_RECHAZO', 'CLIENTE_RECHAZA', 'RECHAZADA', 'CANCELAR', 'CANCELADO', 'CANCELADA')
ORDER BY O.Id DESC;";

            using (SqlConnection conexion = new SqlConnection(CadenaConexion))
            {
                conexion.Open();
                using (SqlCommand cmd = new SqlCommand(sql, conexion))
                {
                    cmd.Parameters.Add(new SqlParameter("@clienteId", SqlDbType.Int) { Value = clienteId });
                    cmd.Parameters.Add(new SqlParameter("@anioFiscal", SqlDbType.VarChar, 10) { Value = anioFiscal.Trim() });

                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            ordenId = reader.GetInt32(0);
                            ventaId = reader.GetInt32(1);
                            string estadoEfectivo = reader.IsDBNull(2) ? "EN CURSO" : reader.GetString(2);
                            estadoAmigable = ObtenerEstadoAmigable(estadoEfectivo);
                            return true;
                        }
                    }
                }
            }

            return false;
        }

        internal static string ObtenerEstadoAmigable(string estadoEfectivo)
        {
            if (string.IsNullOrWhiteSpace(estadoEfectivo)) return "EN CURSO";
            switch (estadoEfectivo.Trim().ToUpperInvariant())
            {
                case "PREANALISIS":
                case "PROCESAR":
                case "DOCUMENTACION_PENDIENTE":
                    return "DOCUMENTACION PENDIENTE";
                case "ANALISIS":
                case "EN_ANALISIS":
                    return "EN ANALISIS";
                case "ACEPTADA":
                case "ORDENES_ACEPTADAS":
                case "EN_SEGUIMIENTO":
                case "EN_TRAMITE":
                    return "EN TRAMITE";
                case "COBRANZA":
                case "EN_COBRANZA":
                    return "EN COBRANZA";
                default:
                    return estadoEfectivo.Trim();
            }
        }

        internal static string GenerarNumeroProcesoUnico(SqlConnection conexion, SqlTransaction transaccion, int anio)
        {
            int cont = 0;
            while (cont < 10)
            {
                cont++;
                object maxProcObj = Escalar(conexion, transaccion,
                    "SELECT MAX(numproceso) FROM gtnumproceso WITH (UPDLOCK, HOLDLOCK) WHERE anio = @anio",
                    new SqlParameter("@anio", anio));

                int siguiente = 1;
                if (maxProcObj != null && maxProcObj != DBNull.Value)
                {
                    int maxVal;
                    if (int.TryParse(Convert.ToString(maxProcObj), out maxVal) && maxVal > 0)
                        siguiente = maxVal + 1;
                }

                Ejecutar(conexion, transaccion,
                    "INSERT INTO gtnumproceso (numproceso, anio) VALUES (@num, @anio)",
                    new SqlParameter("@num", siguiente),
                    new SqlParameter("@anio", anio));

                string candidato = anio.ToString(CultureInfo.InvariantCulture) + "-" + siguiente.ToString(CultureInfo.InvariantCulture);

                int repetidos = Convert.ToInt32(Escalar(conexion, transaccion,
                    "SELECT COUNT(1) FROM GTCLIENTESSERVICIOS WITH (UPDLOCK, HOLDLOCK) WHERE proceso = @proceso AND ISNULL(estadoEliminado, 'NO') <> 'SI'",
                    new SqlParameter("@proceso", candidato)), CultureInfo.InvariantCulture);

                if (repetidos == 0)
                    return candidato;
            }

            return anio.ToString(CultureInfo.InvariantCulture) + "-" + DateTime.Now.Ticks.ToString().Substring(10);
        }

        internal static int IniciarReclamoDesdeDeclaracion(int idMovimiento, int usuarioId, decimal saldoFavor,
            out int ordenIdGenerada, out string numeroCotizacionGenerado, out string mensajeResultado)
        {
            ordenIdGenerada = 0;
            numeroCotizacionGenerado = string.Empty;
            mensajeResultado = string.Empty;

            if (idMovimiento <= 0)
                throw new InvalidOperationException("Identificador de movimiento invalido.");
            if (saldoFavor <= 0)
                throw new InvalidOperationException("El saldo a favor debe ser mayor a cero para iniciar el reclamo.");

            int clienteId;
            string anioFiscal;
            int? idServicioDeclaracion;
            using (var db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                var ini = db.GTINICIAL.FirstOrDefault(a => a.sec == idMovimiento);
                if (ini == null)
                    throw new InvalidOperationException("No se encontro el registro de declaracion correspondiente.");
                clienteId = ini.idCli.GetValueOrDefault();
                anioFiscal = ini.anio.HasValue ? ini.anio.Value.ToString() : string.Empty;
                idServicioDeclaracion = ini.idServicio;
            }

            if (clienteId <= 0 || string.IsNullOrWhiteSpace(anioFiscal))
                throw new InvalidOperationException("La declaracion no contiene informacion valida de cliente o anio fiscal.");

            // Idempotencia: Verificar si ya existe una orden activa
            int ordenExistenteId;
            int ventaExistenteId;
            string estadoExistente;
            if (ExisteOrdenActivaRenta(clienteId, anioFiscal, out ordenExistenteId, out ventaExistenteId, out estadoExistente))
            {
                ordenIdGenerada = ordenExistenteId;
                mensajeResultado = string.Format(
                    "Ya existe un tramite de devolucion activo para este cliente y ejercicio fiscal (Orden #{0}, Estado: {1}).",
                    ordenExistenteId, estadoExistente);
                return ventaExistenteId;
            }

            // Resolver si el cliente es Juridica/Sociedad (tipo_cliente == '2') o Persona Natural
            string targetServicioNombre = "RECLAMO DE RENTA NATURALES";
            using (var db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                var cli = db.CLIENTES.FirstOrDefault(a => a.codCliente == clienteId);
                if (cli != null && cli.tipo_cliente == "2")
                {
                    targetServicioNombre = "RECLAMO DE RENTA EMPRESAS";
                }
            }

            // Obtener el ID del servicio de reclamo de renta correspondiente
            int servicioIdDevolucion = 0;
            using (SqlConnection conexion = new SqlConnection(CadenaConexion))
            {
                conexion.Open();
                using (SqlCommand cmd = new SqlCommand(
                    "SELECT TOP 1 idServicio FROM GTSERVICIOS WITH (NOLOCK) WHERE UPPER(LTRIM(RTRIM(descripcion))) = @desc", conexion))
                {
                    cmd.Parameters.Add(new SqlParameter("@desc", targetServicioNombre));
                    object res = cmd.ExecuteScalar();
                    if (res != null && res != DBNull.Value)
                        servicioIdDevolucion = Convert.ToInt32(res, CultureInfo.InvariantCulture);
                }
            }

            if (servicioIdDevolucion <= 0)
                throw new InvalidOperationException("No se encontro en el catalogo el servicio autorizado: " + targetServicioNombre);

            int anioNum = int.Parse(anioFiscal);
            DateTime fechaDesde = new DateTime(anioNum, 1, 1);
            DateTime fechaHasta = new DateTime(anioNum, 12, 31);
            DateTime fechaEntrega = CalcularFechaEntrega(targetServicioNombre, DateTime.Today);

            string procesoGenerado;
            using (SqlConnection conexion = new SqlConnection(CadenaConexion))
            {
                conexion.Open();
                using (SqlTransaction trans = conexion.BeginTransaction(IsolationLevel.Serializable))
                {
                    procesoGenerado = GenerarNumeroProcesoUnico(conexion, trans, DateTime.Today.Year);
                    trans.Commit();
                }
            }

            string detalle = targetServicioNombre + " - EJERCICIO " + anioFiscal;
            string especificaciones = string.Format(
                "Iniciado desde Declaracion de Renta (Movimiento #{0}, Venta Origen #{1}). Saldo a favor c869: ",
                idMovimiento, idServicioDeclaracion.GetValueOrDefault(), saldoFavor.ToString("N2", CultureInfo.InvariantCulture));

            int ventaId = CrearOrden(
                clienteId: clienteId,
                servicioId: servicioIdDevolucion,
                proceso: procesoGenerado,
                numeroCotizacion: null,
                detalle: detalle,
                especificaciones: especificaciones,
                fechaDesde: fechaDesde,
                fechaHasta: fechaHasta,
                fechaEntrega: fechaEntrega,
                estadoOrden: EstadoPreanalisis,
                usuarioId: usuarioId,
                valorReclamo: saldoFavor,
                tasa: 0m,
                valor: 0m,
                iva: 0m,
                total: 0m,
                anioFiscal: anioFiscal,
                valorSaldoFavorEstimado: saldoFavor,
                ordenOrigenId: null,
                numeroCotizacionGenerado: out numeroCotizacionGenerado
            );

            // Obtener el ID de la orden generada
            using (SqlConnection conexion = new SqlConnection(CadenaConexion))
            {
                conexion.Open();
                using (SqlCommand cmd = new SqlCommand(
                    "SELECT TOP (1) Id FROM dbo.GTORDENESDEVOLUCIONES WITH (NOLOCK) WHERE VentaId = @ventaId ORDER BY Id DESC", conexion))
                {
                    cmd.Parameters.Add(new SqlParameter("@ventaId", SqlDbType.Int) { Value = ventaId });
                    object ordRes = cmd.ExecuteScalar();
                    if (ordRes != null && ordRes != DBNull.Value)
                        ordenIdGenerada = Convert.ToInt32(ordRes, CultureInfo.InvariantCulture);
                }
            }

            mensajeResultado = string.Format(
                "Se registró la solicitud de preanálisis del reclamo (Orden #{0}, Referencia #{1}, Cotización: {2}).",
                ordenIdGenerada, ventaId, numeroCotizacionGenerado);

            return ventaId;
        }

        internal static bool ObtenerOCrearAlertaServicioCliente(
            int idMovimiento,
            int clienteId,
            string anioFiscal,
            decimal saldoFavor,
            int usuarioEmisor,
            out int tareaId,
            out string estadoDecision,
            out int responsableId,
            out string responsableNombre,
            out string mensaje)
        {
            tareaId = 0;
            estadoDecision = "Pendiente";
            responsableId = 0;
            responsableNombre = string.Empty;
            mensaje = string.Empty;

            if (clienteId <= 0 || string.IsNullOrWhiteSpace(anioFiscal) || saldoFavor <= 0)
                return false;

            anioFiscal = anioFiscal.Trim();

            // 1. Verificar si ya existe una orden activa en GTORDENESDEVOLUCIONES
            int ordenExistenteId;
            int ventaExistenteId;
            string estadoExistente;
            if (ExisteOrdenActivaRenta(clienteId, anioFiscal, out ordenExistenteId, out ventaExistenteId, out estadoExistente))
            {
                estadoDecision = "CON_ORDEN_ACTIVA";
                mensaje = string.Format(CultureInfo.InvariantCulture,
                    "Existe una orden de reclamo activa (Orden #{0}, Venta #{1}, Estado: {2}).",
                    ordenExistenteId, ventaExistenteId, estadoExistente);
                return true;
            }

            // 2. Verificar si ya existe la tarea en dbo.Tarea para este cliente y ejercicio fiscal
            string patronDescripcion = string.Format(CultureInfo.InvariantCulture,
                "[RENTA_SALDO_FAVOR | Cliente: {0} | Ejercicio: {1}", clienteId, anioFiscal);

            using (SqlConnection conexion = new SqlConnection(CadenaConexion))
            {
                conexion.Open();

                int ejecutivoId;
                string ejecutivoNombre;
                using (SqlTransaction transaccion = conexion.BeginTransaction())
                {
                    using (var bloqueo = new SqlCommand(@"
DECLARE @resultado int;
EXEC @resultado = sys.sp_getapplock @Resource = @recurso, @LockMode = 'Exclusive',
    @LockOwner = 'Transaction', @LockTimeout = 10000;
SELECT @resultado;", conexion, transaccion))
                    {
                        bloqueo.Parameters.Add(new SqlParameter("@recurso", SqlDbType.NVarChar, 255) { Value = patronDescripcion });
                        if (Convert.ToInt32(bloqueo.ExecuteScalar(), CultureInfo.InvariantCulture) < 0)
                            throw new InvalidOperationException("No se pudo bloquear el registro del saldo a favor para este ejercicio.");
                    }

                    using (SqlCommand cmd = new SqlCommand(@"
SELECT TOP (1)
    T.tar_secuencial,
    ISNULL(T.tar_estado, 'Pendiente') AS Estado,
    ISNULL(T.usu_asignado, 0) AS ResponsableId,
    ISNULL(U.usu_nombre, '') AS ResponsableNombre,
    ISNULL(T.tar_descripcion, '') AS Descripcion
FROM dbo.Tarea T
LEFT JOIN dbo.Usuario U WITH (NOLOCK) ON U.usu_secuencial = T.usu_asignado
WHERE ISNULL(T.tar_estado, '') NOT IN ('Eliminado')
  AND CHARINDEX(@patron, T.tar_descripcion) > 0
ORDER BY T.tar_secuencial DESC;", conexion, transaccion))
                    {
                        cmd.Parameters.Add(new SqlParameter("@patron", SqlDbType.VarChar, 200) { Value = patronDescripcion });

                        using (SqlDataReader reader = cmd.ExecuteReader())
                        {
                            if (reader.Read())
                            {
                                tareaId = reader.GetInt32(0);
                                estadoDecision = reader.GetString(1);
                                responsableId = reader.GetInt32(2);
                                responsableNombre = reader.GetString(3);
                                mensaje = "Tarea de seguimiento existente.";
                                return true;
                            }
                        }
                    }

                    // 3. Si no existe, resolver el ejecutivo de Servicio al Cliente para el cliente
                    ejecutivoId = 0;
                    ejecutivoNombre = string.Empty;
                    string clienteNombre = string.Empty;
                    string ruc = string.Empty;

                    using (SqlCommand cmdCli = new SqlCommand(@"
SELECT TOP (1)
    C.nombreRazonSocial,
    C.numeroIdentificacion,
    ISNULL(C.idEjecutivoCuenta, 0) AS EjecutivoId,
    ISNULL(UE.usu_nombre, '') AS EjecutivoNombre,
    UE.tipoUsuario AS TipoUsuarioEjecutivo,
    UE.usu_estado AS EstadoEjecutivo
FROM dbo.CLIENTES C WITH (NOLOCK)
LEFT JOIN dbo.Usuario UE WITH (NOLOCK) ON UE.usu_secuencial = C.idEjecutivoCuenta
WHERE C.codCliente = @clienteId;", conexion, transaccion))
                    {
                        cmdCli.Parameters.Add(new SqlParameter("@clienteId", SqlDbType.Int) { Value = clienteId });
                        using (SqlDataReader rCli = cmdCli.ExecuteReader())
                        {
                            if (rCli.Read())
                            {
                                clienteNombre = rCli.IsDBNull(0) ? "Cliente #" + clienteId : rCli.GetString(0).Trim();
                                ruc = rCli.IsDBNull(1) ? string.Empty : rCli.GetString(1).Trim();
                                int idEj = rCli.GetInt32(2);
                                string nomEj = rCli.GetString(3);
                                int tipoEj = rCli.IsDBNull(4) ? 0 : Convert.ToInt32(rCli.GetValue(4), CultureInfo.InvariantCulture);
                                string estEj = rCli.IsDBNull(5) ? "" : rCli.GetString(5).Trim();

                                if (idEj > 0 && estEj == "A" && (tipoEj == 5 || tipoEj == 8))
                                {
                                    ejecutivoId = idEj;
                                    ejecutivoNombre = nomEj;
                                }
                            }
                        }
                    }

                    // Si no tiene ejecutivo de Servicio al Cliente asignado, buscar el primer ejecutivo activo de Servicio al Cliente (tipoUsuario 5 o 8)
                    if (ejecutivoId <= 0)
                    {
                        using (SqlCommand cmdSc = new SqlCommand(@"
SELECT TOP (1) usu_secuencial, usu_nombre
FROM dbo.Usuario WITH (NOLOCK)
WHERE tipoUsuario IN (5, 8) AND usu_estado = 'A'
ORDER BY usu_secuencial ASC;", conexion, transaccion))
                        {
                            using (SqlDataReader rSc = cmdSc.ExecuteReader())
                            {
                                if (rSc.Read())
                                {
                                    ejecutivoId = rSc.GetInt32(0);
                                    ejecutivoNombre = rSc.GetString(1);
                                }
                            }
                        }
                    }

                    int emisorValido = 0;
                    if (usuarioEmisor > 0)
                    {
                        using (SqlCommand cmdVal = new SqlCommand("SELECT TOP 1 usu_secuencial FROM dbo.Usuario WITH (NOLOCK) WHERE usu_secuencial = @u AND usu_estado = 'A'", conexion, transaccion))
                        {
                            cmdVal.Parameters.Add(new SqlParameter("@u", usuarioEmisor));
                            object resU = cmdVal.ExecuteScalar();
                            if (resU != null && resU != DBNull.Value) emisorValido = Convert.ToInt32(resU, CultureInfo.InvariantCulture);
                        }
                    }
                    if (emisorValido <= 0)
                    {
                        using (SqlCommand cmdDef = new SqlCommand("SELECT TOP 1 usu_secuencial FROM dbo.Usuario WITH (NOLOCK) WHERE usu_estado = 'A' ORDER BY CASE WHEN tipoUsuario IN (5, 8) THEN 1 WHEN usu_secuencial = 54 THEN 2 ELSE 3 END, usu_secuencial ASC", conexion, transaccion))
                        {
                            object resDef = cmdDef.ExecuteScalar();
                            if (resDef != null && resDef != DBNull.Value) emisorValido = Convert.ToInt32(resDef, CultureInfo.InvariantCulture);
                        }
                    }

                    if (ejecutivoId <= 0)
                    {
                        ejecutivoId = emisorValido;
                        ejecutivoNombre = "Servicio al Cliente";
                    }

                    // 4. Crear la tarea en dbo.Tarea
                    string asunto = string.Format(CultureInfo.InvariantCulture,
                        "Llamada Renta: Saldo a favor c869 ${0} - {1}",
                        saldoFavor.ToString("N2", CultureInfo.InvariantCulture), clienteNombre);

                    string descripcion = string.Format(CultureInfo.InvariantCulture,
                        "[RENTA_SALDO_FAVOR | Cliente: {0} | Ejercicio: {1} | Declaracion: {2}] Cliente: {3} (RUC: {4}). Ejercicio fiscal: {1}. Saldo a favor estimado Casilla 869: ${5}. Se requiere llamada de validacion para proceso de devolucion SRI.",
                        clienteId, anioFiscal, idMovimiento, clienteNombre, ruc, saldoFavor.ToString("N2", CultureInfo.InvariantCulture));

                    DateTime ahora = DateTime.Now;
                    DateTime fin = ahora.AddDays(2);

                    using (SqlCommand cmdInsert = new SqlCommand(@"
INSERT INTO dbo.Tarea
    (tar_asunto, tar_descripcion, tar_inicio, tar_fin, usu_secuencial, usu_asignado, tar_estado, tar_alerta_enviada)
OUTPUT INSERTED.tar_secuencial
VALUES
    (@asunto, @descripcion, @inicio, @fin, @usuarioEmisor, @usuAsignado, 'Pendiente', 0);", conexion, transaccion))
                    {
                        cmdInsert.Parameters.Add(new SqlParameter("@asunto", SqlDbType.VarChar, 255) { Value = asunto });
                        cmdInsert.Parameters.Add(new SqlParameter("@descripcion", SqlDbType.VarChar, -1) { Value = descripcion });
                        cmdInsert.Parameters.Add(new SqlParameter("@inicio", SqlDbType.DateTime) { Value = ahora });
                        cmdInsert.Parameters.Add(new SqlParameter("@fin", SqlDbType.DateTime) { Value = fin });
                        cmdInsert.Parameters.Add(new SqlParameter("@usuarioEmisor", SqlDbType.Int) { Value = emisorValido });
                        cmdInsert.Parameters.Add(new SqlParameter("@usuAsignado", SqlDbType.Int) { Value = ejecutivoId });

                        object res = cmdInsert.ExecuteScalar();
                        if (res != null && res != DBNull.Value)
                        {
                            tareaId = Convert.ToInt32(res, CultureInfo.InvariantCulture);
                        }
                    }

                    // 5. Crear notificacion en dbo.Mensajes para el responsable
                    if (ejecutivoId > 0 && tareaId > 0)
                    {
                        string mensajeAlerta = string.Format(CultureInfo.InvariantCulture,
                            "Alerta Servicio al Cliente: Saldo a favor detectado en Declaracion de Renta {0} para {1} (). Se asigno la tarea #{3} para llamada comercial.",
                            anioFiscal, clienteNombre, saldoFavor.ToString("N2", CultureInfo.InvariantCulture), tareaId);

                        using (SqlCommand cmdMsg = new SqlCommand(@"
INSERT INTO dbo.Mensajes
    (RemitenteID, DestinatarioID, Mensaje, FechaEnvio, Leido, origen, estado)
VALUES
    (@remitente, @destinatario, @mensaje, GETDATE(), 0, 'AUTO_FLUJO', 'ALERTA_SALDO_FAVOR_RENTA');", conexion, transaccion))
                        {
                            cmdMsg.Parameters.Add(new SqlParameter("@remitente", SqlDbType.Int) { Value = usuarioEmisor > 0 ? usuarioEmisor : 1 });
                            cmdMsg.Parameters.Add(new SqlParameter("@destinatario", SqlDbType.Int) { Value = ejecutivoId });
                            cmdMsg.Parameters.Add(new SqlParameter("@mensaje", SqlDbType.VarChar, -1) { Value = mensajeAlerta });
                            cmdMsg.ExecuteNonQuery();
                        }
                    }

                    transaccion.Commit();
                }

                // 6. Registrar en Cliente360ActividadService
                try
                {
                    Cliente360ActividadService.Registrar(clienteId, usuarioEmisor > 0 ? usuarioEmisor : 1,
                        "Alerta Saldo a Favor Renta",
                        string.Format(CultureInfo.InvariantCulture,
                            "Tarea de llamada #{0} asignada a {1} para el ejercicio fiscal {2}.",
                            tareaId, ejecutivoNombre, anioFiscal));
                }
                catch
                {
                    // No bloquear el flujo si la tabla de actividad no esta disponible
                }

                responsableId = ejecutivoId;
                responsableNombre = ejecutivoNombre;
                estadoDecision = "Pendiente";
                mensaje = "Se genero la tarea de llamada para Servicio al Cliente.";
                return true;
            }
        }

        internal static bool RegistrarDecisionLlamadaServicioCliente(
            int idMovimiento,
            int clienteId,
            string anioFiscal,
            decimal saldoFavor,
            int usuarioId,
            string decision,
            string observaciones,
            out int ventaIdGenerada,
            out int ordenIdGenerada,
            out string cotizacionGenerada,
            out string mensajeResultado)
        {
            ventaIdGenerada = 0;
            ordenIdGenerada = 0;
            cotizacionGenerada = string.Empty;
            mensajeResultado = string.Empty;

            if (clienteId <= 0 || string.IsNullOrWhiteSpace(anioFiscal) || string.IsNullOrWhiteSpace(decision))
            {
                mensajeResultado = "Datos incompletos para registrar la gestion.";
                return false;
            }

            anioFiscal = anioFiscal.Trim();
            decision = decision.Trim().ToUpperInvariant();
            observaciones = (observaciones ?? string.Empty).Trim();

            // Buscar la tarea activa asociada a este cliente y anio fiscal
            int tareaId = 0;
            string patronDescripcion = string.Format(CultureInfo.InvariantCulture,
                "[RENTA_SALDO_FAVOR | Cliente: {0} | Ejercicio: {1}", clienteId, anioFiscal);

            using (SqlConnection conexion = new SqlConnection(CadenaConexion))
            {
                conexion.Open();
                using (SqlCommand cmd = new SqlCommand(@"
SELECT TOP (1) tar_secuencial, tar_estado
FROM dbo.Tarea WITH (NOLOCK)
WHERE ISNULL(tar_estado, '') NOT IN ('Eliminado')
  AND CHARINDEX(@patron, tar_descripcion) > 0
ORDER BY tar_secuencial DESC;", conexion))
                {
                    cmd.Parameters.Add(new SqlParameter("@patron", SqlDbType.VarChar, 200) { Value = patronDescripcion });
                    object tidObj = cmd.ExecuteScalar();
                    if (tidObj != null && tidObj != DBNull.Value)
                    {
                        tareaId = Convert.ToInt32(tidObj, CultureInfo.InvariantCulture);
                    }
                }
            }

            string nombreUsuario = "Usuario #" + usuarioId;
            using (SqlConnection conexion = new SqlConnection(CadenaConexion))
            {
                conexion.Open();
                using (SqlCommand cmdU = new SqlCommand("SELECT TOP 1 usu_nombre FROM dbo.Usuario WITH (NOLOCK) WHERE usu_secuencial = @u;", conexion))
                {
                    cmdU.Parameters.Add(new SqlParameter("@u", usuarioId));
                    object unom = cmdU.ExecuteScalar();
                    if (unom != null && unom != DBNull.Value) nombreUsuario = unom.ToString().Trim();
                }
            }

            if (decision == "RECHAZA")
            {
                // Cliente rechaza el reclamo
                if (tareaId > 0)
                {
                    string apendice = string.Format(CultureInfo.InvariantCulture,
                        " | [GESTION: RECHAZA] Cliente rechazo tramite. Obs: {0} (Registrado por: {1} el {2})",
                        string.IsNullOrWhiteSpace(observaciones) ? "Sin observaciones" : observaciones,
                        nombreUsuario,
                        DateTime.Now.ToString("dd/MM/yyyy HH:mm"));

                    using (SqlConnection conexion = new SqlConnection(CadenaConexion))
                    {
                        conexion.Open();
                        using (SqlCommand cmdUpd = new SqlCommand(@"
UPDATE dbo.Tarea
SET tar_estado = 'Rechazada',
    tar_descripcion = tar_descripcion + @apendice
WHERE tar_secuencial = @tid;", conexion))
                        {
                            cmdUpd.Parameters.Add(new SqlParameter("@apendice", SqlDbType.VarChar, -1) { Value = apendice });
                            cmdUpd.Parameters.Add(new SqlParameter("@tid", SqlDbType.Int) { Value = tareaId });
                            cmdUpd.ExecuteNonQuery();
                        }
                    }
                }

                try
                {
                    Cliente360ActividadService.Registrar(clienteId, usuarioId,
                        "Reclamo Renta Rechazado",
                        string.Format(CultureInfo.InvariantCulture,
                            "Cliente rechazo iniciar reclamo de devolucion de renta para ejercicio {0}. Obs: {1}",
                            anioFiscal, observaciones));
                }
                catch { }

                mensajeResultado = "Se registro la decision del cliente: No desea iniciar el reclamo de devolucion de renta. No se genero venta ni orden comercial.";
                return true;
            }
            else if (decision == "PENDIENTE_CONTACTO")
            {
                // Pendiente de contacto / volver a llamar
                if (tareaId > 0)
                {
                    string apendice = string.Format(CultureInfo.InvariantCulture,
                        " | [GESTION: PENDIENTE] Contacto pendiente. Obs: {0} (Registrado por: {1} el {2})",
                        string.IsNullOrWhiteSpace(observaciones) ? "Sin observaciones" : observaciones,
                        nombreUsuario,
                        DateTime.Now.ToString("dd/MM/yyyy HH:mm"));

                    using (SqlConnection conexion = new SqlConnection(CadenaConexion))
                    {
                        conexion.Open();
                        using (SqlCommand cmdUpd = new SqlCommand(@"
UPDATE dbo.Tarea
SET tar_estado = 'Pendiente',
    tar_descripcion = tar_descripcion + @apendice
WHERE tar_secuencial = @tid;", conexion))
                        {
                            cmdUpd.Parameters.Add(new SqlParameter("@apendice", SqlDbType.VarChar, -1) { Value = apendice });
                            cmdUpd.Parameters.Add(new SqlParameter("@tid", SqlDbType.Int) { Value = tareaId });
                            cmdUpd.ExecuteNonQuery();
                        }
                    }
                }

                try
                {
                    Cliente360ActividadService.Registrar(clienteId, usuarioId,
                        "Contacto Pendiente Reclamo Renta",
                        string.Format(CultureInfo.InvariantCulture,
                            "Seguimiento comercial pendiente de contacto para ejercicio {0}. Obs: {1}",
                            anioFiscal, observaciones));
                }
                catch { }

                mensajeResultado = "Se registro el estado pendiente de contacto. La tarea de llamada permanece activa en la bandeja de Servicio al Cliente.";
                return true;
            }
            else if (decision == "ACEPTA")
            {
                // Cliente acepta: iniciar el flujo existente y generar la venta y orden de reclamo
                int ventaId = IniciarReclamoDesdeDeclaracion(
                    idMovimiento, usuarioId, saldoFavor,
                    out ordenIdGenerada, out cotizacionGenerada, out mensajeResultado);

                ventaIdGenerada = ventaId;

                if (tareaId > 0)
                {
                    string apendice = string.Format(CultureInfo.InvariantCulture,
                        " | [GESTION: ACEPTA] Cliente acepto iniciar reclamo. Venta #{0}, Orden #{1}, Cotizacion: {2}. Obs: {3} (Registrado por: {4} el {5})",
                        ventaId, ordenIdGenerada, cotizacionGenerada,
                        string.IsNullOrWhiteSpace(observaciones) ? "Sin observaciones" : observaciones,
                        nombreUsuario,
                        DateTime.Now.ToString("dd/MM/yyyy HH:mm"));

                    using (SqlConnection conexion = new SqlConnection(CadenaConexion))
                    {
                        conexion.Open();
                        using (SqlCommand cmdUpd = new SqlCommand(@"
UPDATE dbo.Tarea
SET tar_estado = 'Completada',
    tar_descripcion = tar_descripcion + @apendice
WHERE tar_secuencial = @tid;", conexion))
                        {
                            cmdUpd.Parameters.Add(new SqlParameter("@apendice", SqlDbType.VarChar, -1) { Value = apendice });
                            cmdUpd.Parameters.Add(new SqlParameter("@tid", SqlDbType.Int) { Value = tareaId });
                            cmdUpd.ExecuteNonQuery();
                        }
                    }
                }

                try
                {
                    Cliente360ActividadService.Registrar(clienteId, usuarioId,
                        "Reclamo Renta Aceptado",
                        string.Format(CultureInfo.InvariantCulture,
                            "Cliente acepto iniciar tramite de devolucion de renta {0}. Venta #{1} y Orden #{2} generadas en estado pendiente/borrador.",
                            anioFiscal, ventaId, ordenIdGenerada));
                }
                catch { }

                return true;
            }
            else
            {
                mensajeResultado = "Decision comercial no valida.";
                return false;
            }
        }

        internal static int CrearOrden(int clienteId, int servicioId, string proceso, string numeroCotizacion,
            string detalle, string especificaciones, DateTime fechaDesde, DateTime fechaHasta, DateTime fechaEntrega,
            string estadoOrden, int usuarioId, out string numeroCotizacionGenerado)
        {
            return CrearOrden(clienteId, servicioId, proceso, numeroCotizacion, detalle, especificaciones,
                fechaDesde, fechaHasta, fechaEntrega, estadoOrden, usuarioId, 0m, 0m, 0m, 0m, 0m, null, null, null, out numeroCotizacionGenerado);
        }

        internal static int CrearOrden(int clienteId, int servicioId, string proceso, string numeroCotizacion,
            string detalle, string especificaciones, DateTime fechaDesde, DateTime fechaHasta, DateTime fechaEntrega,
            string estadoOrden, int usuarioId, decimal valorReclamo, decimal tasa, decimal valor, decimal iva, decimal total,
            string anioFiscal, out string numeroCotizacionGenerado)
        {
            return CrearOrden(clienteId, servicioId, proceso, numeroCotizacion, detalle, especificaciones,
                fechaDesde, fechaHasta, fechaEntrega, estadoOrden, usuarioId, valorReclamo, tasa, valor, iva, total,
                anioFiscal, null, null, out numeroCotizacionGenerado);
        }

        internal static int CrearOrden(int clienteId, int servicioId, string proceso, string numeroCotizacion,
            string detalle, string especificaciones, DateTime fechaDesde, DateTime fechaHasta, DateTime fechaEntrega,
            string estadoOrden, int usuarioId, decimal valorReclamo, decimal tasa, decimal valor, decimal iva, decimal total,
            string anioFiscal, decimal? valorSaldoFavorEstimado, int? ordenOrigenId, out string numeroCotizacionGenerado)
        {
            numeroCotizacionGenerado = string.Empty;
            if (estadoOrden != EstadoPreanalisis && estadoOrden != EstadoProcesar)
                throw new InvalidOperationException("El tipo de orden no es valido.");
            if (fechaDesde.Date > fechaHasta.Date)
                throw new InvalidOperationException("La fecha desde no puede ser posterior a la fecha hasta.");
            if (fechaEntrega.Date < DateTime.Today)
                throw new InvalidOperationException("La fecha de entrega no puede ser anterior a la fecha de venta.");
            if (valorSaldoFavorEstimado.HasValue && valorSaldoFavorEstimado.Value <= 0)
                throw new InvalidOperationException("El valor del saldo a favor estimado (casilla 869) debe ser mayor a cero.");

            using (SqlConnection conexion = new SqlConnection(CadenaConexion))
            {
                conexion.Open();
                using (SqlTransaction transaccion = conexion.BeginTransaction(IsolationLevel.Serializable))
                {
                    try
                    {
                        DataTable cliente = Consultar(conexion, transaccion, @"
SELECT TOP (1) codCliente,idVendedor,idEjecutivoCuenta
FROM CLIENTES WITH (UPDLOCK,HOLDLOCK)
WHERE codCliente=@cliente AND estado='A';", new SqlParameter("@cliente", clienteId));
                        if (cliente.Rows.Count == 0)
                            throw new InvalidOperationException("Seleccione un cliente activo.");

                        DataTable servicio = Consultar(conexion, transaccion, @"
SELECT TOP (1) idServicio,descripcion
FROM GTSERVICIOS WITH (NOLOCK)
WHERE idServicio=@servicio AND UPPER(LTRIM(RTRIM(descripcion))) IN (
    'DEVOLUCION IVA DISCAPACITADOS','DEVOLUCION IVA TERCERA EDAD',
    'DEVOLUCION DE RETENCION EN LA FUENTE DE IVA EMPRESAS','DEVOLUCION DE RETENCION EN LA FUENTE DE IVA NATURALES',
    'RECLAMO DE IVA EMPRESAS','RECLAMO DE IVA NATURALES',
    'RECLAMO DE RENTA EMPRESAS','RECLAMO DE RENTA NATURALES');",
                            new SqlParameter("@servicio", servicioId));
                        if (servicio.Rows.Count == 0)
                            throw new InvalidOperationException("Seleccione un servicio de devolucion valido.");

                        string nombreServicio = Convert.ToString(servicio.Rows[0]["descripcion"]);
                        bool esRenta = EsServicioRentaPorDescripcion(nombreServicio);
                        if (esRenta || valorSaldoFavorEstimado.HasValue)
                        {
                            if (!esRenta)
                                throw new InvalidOperationException("El servicio seleccionado no corresponde a un servicio autorizado de devolucion de renta (RECLAMO DE RENTA NATURALES o RECLAMO DE RENTA EMPRESAS).");
                            if (valorSaldoFavorEstimado == null || valorSaldoFavorEstimado.Value <= 0)
                                throw new InvalidOperationException("El valor del saldo a favor estimado (casilla 869) debe ser mayor a cero.");

                            string anioCalculado = !string.IsNullOrWhiteSpace(anioFiscal) ? anioFiscal.Trim() : fechaDesde.Year.ToString(CultureInfo.InvariantCulture);
                            ValidarOrdenNoDuplicada(conexion, transaccion, clienteId, servicioId, anioCalculado);
                        }

                        if (ordenOrigenId.HasValue && ordenOrigenId.Value > 0)
                        {
                            object ordenOrigenObj = Escalar(conexion, transaccion, @"
SELECT TOP (1) ISNULL(G.Etapa, O.Estado)
FROM dbo.GTORDENESDEVOLUCIONES O WITH (UPDLOCK, HOLDLOCK)
LEFT JOIN dbo.GTOrdenDevolucionGestion G WITH (UPDLOCK, HOLDLOCK) ON G.OrdenId = O.Id
WHERE O.Id = @ordenOrigenId;", new SqlParameter("@ordenOrigenId", ordenOrigenId.Value));
                            string estadoOrigen = ordenOrigenObj != null ? Convert.ToString(ordenOrigenObj).Trim().ToUpperInvariant() : string.Empty;
                            if (estadoOrigen != "FINALIZADO" && estadoOrigen != "FINALIZADA")
                                throw new InvalidOperationException("La orden de origen para reliquidacion debe encontrarse en estado FINALIZADO.");
                        }

                        proceso = (proceso ?? string.Empty).Trim();
                        if (proceso.Length == 0)
                            throw new InvalidOperationException("Ingrese el numero del proceso.");

                        int repetidos = Convert.ToInt32(Escalar(conexion, transaccion,
                            "SELECT COUNT(1) FROM GTCLIENTESSERVICIOS WITH (UPDLOCK,HOLDLOCK) WHERE proceso=@proceso AND ISNULL(estadoEliminado,'NO')<>'SI'",
                            new SqlParameter("@proceso", proceso)), CultureInfo.InvariantCulture);
                        if (repetidos > 0)
                            throw new InvalidOperationException("Ya existe una venta con ese numero de proceso.");

                        int vendedor = cliente.Rows[0]["idVendedor"] == DBNull.Value ? 0 : Convert.ToInt32(cliente.Rows[0]["idVendedor"]);
                        object ejecutivo = cliente.Rows[0]["idEjecutivoCuenta"] == DBNull.Value
                            ? (object)DBNull.Value : cliente.Rows[0]["idEjecutivoCuenta"];
                        DateTime hoy = DateTime.Today;

                        using (SqlCommand comando = new SqlCommand(@"
INSERT INTO GTCLIENTESSERVICIOS
    (idCliente,idServicio,NumCotizacion,fechaRegistro,idVendedor1,FechaVenta,Detalle,
     Especificaciones,FechaEntrega,valor,iva,total,proceso,anticipo,aprobacion,
     estadoProceso,asignacionUsuario,idUser,estadoAprobado,rebaja,anio,mes,
     estado,porcentajeIva,anioHasta,mesHasta,idEjecutivoCuenta,lineaServicio,
     vendido,cantidad,ContratoFirmado,EstadoPago,estadoEliminado,TasaDevolucion,valorReclamo)
OUTPUT INSERTED.sec
VALUES
    (@cliente,@servicio,@cotizacion,@registro,@vendedor,@venta,@detalle,
     @especificaciones,@entrega,@valor,@iva,@total,@proceso,0,'NO REQUIERE APROBACION',
     6,NULL,@usuario,'APROBADO','0',@anio,@mes,
     'PROCESADO',15,@anioHasta,@mesHasta,@ejecutivo,'TRIBUTARIA',
     0,1,0,'PENDIENTE','NO',@tasa,@valorReclamo);", conexion, transaccion))
                        {
                            comando.Parameters.AddWithValue("@cliente", clienteId);
                            comando.Parameters.AddWithValue("@servicio", servicioId);
                            comando.Parameters.AddWithValue("@cotizacion", string.IsNullOrWhiteSpace(numeroCotizacion) ? (object)DBNull.Value : numeroCotizacion.Trim());
                            comando.Parameters.AddWithValue("@registro", DateTime.Now);
                            comando.Parameters.AddWithValue("@vendedor", vendedor > 0 ? (object)vendedor : DBNull.Value);
                            comando.Parameters.AddWithValue("@venta", hoy);
                            comando.Parameters.AddWithValue("@detalle", string.IsNullOrWhiteSpace(detalle) ? nombreServicio : detalle.Trim());
                            comando.Parameters.AddWithValue("@especificaciones", (especificaciones ?? string.Empty).Trim());
                            comando.Parameters.AddWithValue("@entrega", fechaEntrega.Date);
                            comando.Parameters.AddWithValue("@valor", valor);
                            comando.Parameters.AddWithValue("@iva", iva);
                            comando.Parameters.AddWithValue("@total", total);
                            comando.Parameters.AddWithValue("@proceso", proceso);
                            comando.Parameters.AddWithValue("@usuario", usuarioId);
                            if (!string.IsNullOrWhiteSpace(anioFiscal))
                            {
                                comando.Parameters.AddWithValue("@anio", anioFiscal.Trim());
                                comando.Parameters.AddWithValue("@mes", DBNull.Value);
                                comando.Parameters.AddWithValue("@anioHasta", DBNull.Value);
                                comando.Parameters.AddWithValue("@mesHasta", DBNull.Value);
                            }
                            else
                            {
                                comando.Parameters.AddWithValue("@anio", fechaDesde.Year.ToString(CultureInfo.InvariantCulture));
                                comando.Parameters.AddWithValue("@mes", NombreMes(fechaDesde.Month));
                                comando.Parameters.AddWithValue("@anioHasta", fechaHasta.Year.ToString(CultureInfo.InvariantCulture));
                                comando.Parameters.AddWithValue("@mesHasta", NombreMes(fechaHasta.Month));
                            }
                            comando.Parameters.AddWithValue("@ejecutivo", ejecutivo);
                            comando.Parameters.AddWithValue("@tasa", tasa > 0 ? (object)tasa : DBNull.Value);
                            comando.Parameters.AddWithValue("@valorReclamo", valorReclamo > 0 ? (object)valorReclamo : DBNull.Value);
                            int ventaId = Convert.ToInt32(comando.ExecuteScalar(), CultureInfo.InvariantCulture);

                            numeroCotizacionGenerado = string.IsNullOrWhiteSpace(numeroCotizacion)
                                ? "DEV-" + hoy.Year.ToString(CultureInfo.InvariantCulture) + "-" + ventaId.ToString("D6", CultureInfo.InvariantCulture)
                                : numeroCotizacion.Trim();

                            Ejecutar(conexion, transaccion,
                                "UPDATE GTCLIENTESSERVICIOS SET NumCotizacion=@cotizacion WHERE sec=@venta",
                                new SqlParameter("@cotizacion", numeroCotizacionGenerado), new SqlParameter("@venta", ventaId));

                            int ordenId = Convert.ToInt32(Escalar(conexion, transaccion, @"
INSERT INTO GTORDENESDEVOLUCIONES
    (VentaId,Estado,FechaDesde,FechaHasta,FechaCreacion,CreadoPor,FechaActualizacion,ActualizadoPor,ValorSaldoFavorEstimado,OrdenOrigenId)
VALUES (@venta,@estado,@desde,@hasta,GETDATE(),@usuario,GETDATE(),@usuario,@valorSaldoFavorEstimado,@ordenOrigenId);
SELECT CAST(SCOPE_IDENTITY() AS int);",
                                new SqlParameter("@venta", ventaId), new SqlParameter("@estado", estadoOrden),
                                new SqlParameter("@desde", fechaDesde.Date), new SqlParameter("@hasta", fechaHasta.Date),
                                new SqlParameter("@usuario", usuarioId),
                                new SqlParameter("@valorSaldoFavorEstimado", valorSaldoFavorEstimado.HasValue && valorSaldoFavorEstimado.Value > 0 ? (object)valorSaldoFavorEstimado.Value : DBNull.Value),
                                new SqlParameter("@ordenOrigenId", ordenOrigenId.HasValue && ordenOrigenId.Value > 0 ? (object)ordenOrigenId.Value : DBNull.Value)), CultureInfo.InvariantCulture);

                            string obsHistorial = "Creacion de orden comercial. Servicio: " + nombreServicio + ". Ejercicio: " + (!string.IsNullOrWhiteSpace(anioFiscal) ? anioFiscal.Trim() : fechaDesde.Year.ToString(CultureInfo.InvariantCulture))
                                + (valorSaldoFavorEstimado.HasValue ? ". Saldo Estimado c869: $" + valorSaldoFavorEstimado.Value.ToString("N2", CultureInfo.InvariantCulture) : "")
                                + (ordenOrigenId.HasValue ? ". Reliquidacion de Orden Origen #" + ordenOrigenId.Value : "");

                            Ejecutar(conexion, transaccion, @"
IF OBJECT_ID('dbo.GTOrdenDevolucionHistorial', 'U') IS NOT NULL
BEGIN
    INSERT INTO dbo.GTOrdenDevolucionHistorial
        (OrdenId, Etapa, Departamento, Aceptacion, ValorRecuperable, ValorServicioPropuesto, Observaciones, Evidencia, UsuarioId)
    VALUES
        (@ordenId, @estado, 'COMERCIAL', 'REGISTRADA', @valorSaldoFavorEstimado, NULL, @observaciones, NULL, @usuario);
END",
                                new SqlParameter("@ordenId", ordenId), new SqlParameter("@estado", estadoOrden),
                                new SqlParameter("@valorSaldoFavorEstimado", valorSaldoFavorEstimado.HasValue && valorSaldoFavorEstimado.Value > 0 ? (object)valorSaldoFavorEstimado.Value : DBNull.Value),
                                new SqlParameter("@observaciones", obsHistorial), new SqlParameter("@usuario", usuarioId));

                            Cliente360ActividadService.RegistrarVenta(conexion, transaccion, ventaId, usuarioId, "Orden de devolucion creada");
                            transaccion.Commit();

                            if (esRenta)
                            {
                                try
                                {
                                    NotificacionesAutomaticasService.NotificarVendedorAsignado(ventaId, usuarioId,
                                        "Nueva orden de devolucion de renta registrada para el proceso " + proceso + ".");
                                }
                                catch (Exception exNotif)
                                {
                                    System.Diagnostics.Trace.TraceWarning("Notificacion al vendedor fallo para venta {0}: {1}", ventaId, exNotif);
                                }
                            }
                            return ventaId;
                        }
                    }
                    catch (SqlException ex) when (ex.Number == 51301)
                    {
                        if (transaccion != null && transaccion.Connection != null)
                        {
                            try { transaccion.Rollback(); } catch { }
                        }
                        throw new InvalidOperationException("Operacion rechazada por el motor de base de datos: Ya existe una orden activa para este cliente, servicio y ejercicio fiscal.", ex);
                    }
                    catch
                    {
                        if (transaccion != null && transaccion.Connection != null)
                        {
                            try { transaccion.Rollback(); } catch { }
                        }
                        throw;
                    }
                }
            }
        }
        internal static DataTable ConsultarOrdenes(string cliente, string proceso, string estado, int servicioId,
            DateTime? desde, DateTime? hasta, int clienteId = 0, int perfil = 0, int usuario = 0)
        {
            List<SqlParameter> parametros = new List<SqlParameter>();
            string filtro = string.Empty;
            // Solo el coordinador de Análisis (y administradores) ven todas las ventas devueltas;
            // los analistas solo ven las que tienen asignadas, como en Flujo.
            if (perfil == 10 && usuario > 0)
            {
                filtro += " AND V.asignacionUsuario=@usuarioActual";
                parametros.Add(new SqlParameter("@usuarioActual", usuario));
            }
            if (clienteId > 0)
            {
                filtro += " AND V.idCliente=@clienteId";
                parametros.Add(new SqlParameter("@clienteId", clienteId));
            }
            else if (!string.IsNullOrWhiteSpace(cliente))
            {
                filtro += " AND C.nombreRazonSocial LIKE @cliente";
                parametros.Add(new SqlParameter("@cliente", "%" + cliente.Trim() + "%"));
            }
            if (!string.IsNullOrWhiteSpace(proceso))
            {
                filtro += " AND V.proceso LIKE @proceso";
                parametros.Add(new SqlParameter("@proceso", "%" + proceso.Trim() + "%"));
            }
            if (!string.IsNullOrWhiteSpace(estado))
            {
                filtro += " AND O.Estado=@estado";
                parametros.Add(new SqlParameter("@estado", estado));
            }
            else
                filtro += " AND O.Estado IN ('PREANALISIS','PROCESAR') AND ISNULL(V.estadoProceso,0) IN (2,6)";
            if (servicioId > 0)
            {
                filtro += " AND V.idServicio=@servicio";
                parametros.Add(new SqlParameter("@servicio", servicioId));
            }
            if (desde.HasValue)
            {
                filtro += " AND V.FechaVenta>=@desde";
                parametros.Add(new SqlParameter("@desde", desde.Value.Date));
            }
            if (hasta.HasValue)
            {
                filtro += " AND V.FechaVenta<DATEADD(DAY,1,@hasta)";
                parametros.Add(new SqlParameter("@hasta", hasta.Value.Date));
            }

            bool gestionDisponible = OrdenesDevolucionesGestionService.EstructuraDisponible();
            if (gestionDisponible && string.IsNullOrWhiteSpace(estado))
                filtro += " AND G.OrdenId IS NULL AND (V.idServicio NOT IN (66,67) OR O.Estado='PREANALISIS')";
            return Consultar(@"
SELECT O.Id AS OrdenId,V.sec AS VentaId,V.idServicio AS ServicioId,V.proceso AS Proceso,V.NumCotizacion,
       ISNULL(Vendedor.Nombre,'Sin asignar') AS Vendedor,
       ISNULL(Ejecutivo.usu_nombre,'Sin asignar') AS Ejecutivo,
       V.FechaVenta AS Ingreso,V.FechaEntrega AS EntregaMax,
       ISNULL(C.codigo,'') AS Codigo,C.nombreRazonSocial AS Cliente,
       S.descripcion AS Servicio,V.Detalle,V.Especificaciones,ISNULL(V.valorReclamo,0) AS ValorSolicitado,
       O.FechaDesde,O.FechaHasta,O.Estado,V.estadoProceso,V.asignacionUsuario,
       ISNULL(Analista.usu_nombre,'Sin asignar') AS Analista," + (gestionDisponible ? "ISNULL(G.Etapa,'')" : "CAST('' AS varchar(25))")
       + " AS EtapaGestion,CAST(" + (gestionDisponible ? "1" : "0") + @" AS bit) AS GestionDisponible
FROM GTORDENESDEVOLUCIONES O WITH (NOLOCK) " + (gestionDisponible ? "LEFT JOIN dbo.GTOrdenDevolucionGestion G WITH (NOLOCK) ON G.OrdenId=O.Id " : "") + @"
INNER JOIN GTCLIENTESSERVICIOS V WITH (NOLOCK) ON V.sec=O.VentaId
INNER JOIN CLIENTES C WITH (NOLOCK) ON C.codCliente=V.idCliente
INNER JOIN GTSERVICIOS S WITH (NOLOCK) ON S.idServicio=V.idServicio
OUTER APPLY (SELECT TOP (1) VE.nombre FROM VENDEDOR VE
             WHERE VE.idUsuario=V.idVendedor1 OR VE.sec=V.idVendedor1
             ORDER BY CASE WHEN VE.idUsuario=V.idVendedor1 THEN 0 ELSE 1 END) Vendedor
LEFT JOIN Usuario Ejecutivo ON Ejecutivo.usu_secuencial=V.idEjecutivoCuenta
LEFT JOIN Usuario Analista ON Analista.usu_secuencial=V.asignacionUsuario
WHERE ISNULL(V.estadoEliminado,'NO')<>'SI'
  AND (LTRIM(RTRIM(ISNULL(V.condicionesPago,'')))<>'3'
       OR UPPER(LTRIM(RTRIM(ISNULL(V.aprobacion,'')))) LIKE 'AUTORIZADO%')" + filtro + @"
ORDER BY CASE O.Estado WHEN 'PROCESAR' THEN 1 WHEN 'PREANALISIS' THEN 2 WHEN 'CANCELAR' THEN 3 ELSE 4 END,
         O.FechaCreacion DESC;", parametros.ToArray());
        }

        internal static DataTable ObtenerAnalistas()
        {
            return Clases.AccesoAdministrador.UsuariosActivos(4, 10);
        }

        private static DataRow AutorizarGestionAnalisis(SqlConnection conexion, SqlTransaction transaccion, int ordenId, int usuarioId)
        {
            DataTable datos = Consultar(conexion, transaccion, @"DECLARE @venta int=(SELECT VentaId FROM dbo.GTORDENESDEVOLUCIONES WHERE Id=@orden);
                DECLARE @responsable int;
                SELECT @responsable=asignacionUsuario FROM dbo.GTCLIENTESSERVICIOS WITH(UPDLOCK,HOLDLOCK) WHERE sec=@venta;
                SELECT V.sec AS VentaId,V.idServicio,V.asignacionUsuario,V.estadoProceso,V.estado,V.estadoEliminado,
                    V.condicionesPago,V.aprobacion,O.Estado AS EstadoOrden,ISNULL(U.tipoUsuario,0) AS Perfil
                FROM dbo.GTCLIENTESSERVICIOS V
                JOIN dbo.GTORDENESDEVOLUCIONES O WITH(UPDLOCK,HOLDLOCK) ON O.VentaId=V.sec
                LEFT JOIN dbo.Usuario U WITH(HOLDLOCK) ON U.usu_secuencial=@usuario AND U.usu_estado='A'
                WHERE O.Id=@orden;", new SqlParameter("@orden", ordenId), new SqlParameter("@usuario", usuarioId));
            if (datos.Rows.Count != 1) throw new InvalidOperationException("No existe la orden.");
            DataRow orden = datos.Rows[0];
            int? responsable = orden["asignacionUsuario"] == DBNull.Value ? (int?)null : Convert.ToInt32(orden["asignacionUsuario"]);
            if (!OrdenesDevolucionesGestionService.PuedeGestionarAnalisis(Convert.ToInt32(orden["Perfil"]), usuarioId, responsable))
                throw new InvalidOperationException("Su perfil o asignación no permite modificar esta orden de Análisis.");
            string estado = Convert.ToString(orden["EstadoOrden"]);
            int proceso = orden["estadoProceso"] == DBNull.Value ? 0 : Convert.ToInt32(orden["estadoProceso"]);
            if (!EsServicioDevolucionId(orden["idServicio"] == DBNull.Value ? 0 : Convert.ToInt32(orden["idServicio"]))
                || (proceso != 2 && proceso != 6) || (estado != EstadoPreanalisis && estado != EstadoProcesar)
                || Normalizar(Convert.ToString(orden["estado"])) == "ELIMINADO" || Normalizar(Convert.ToString(orden["estado"])) == "COTIZACION"
                || Normalizar(Convert.ToString(orden["estadoEliminado"])) == "SI")
                throw new InvalidOperationException("La orden ya no está activa en Análisis.");
            if (Convert.ToString(orden["condicionesPago"]).Trim() == "3"
                && !Normalizar(Convert.ToString(orden["aprobacion"])).StartsWith("AUTORIZADO", StringComparison.Ordinal))
                throw new InvalidOperationException("La venta sin anticipo requiere aprobación del coordinador comercial antes de gestionar la orden.");
            return orden;
        }

        internal static void ActualizarEstado(int ordenId, string estado, int usuarioId)
        {
            if (estado != EstadoPreanalisis && estado != EstadoProcesar && estado != EstadoCancelar && estado != EstadoFinalizado)
                throw new InvalidOperationException("El estado seleccionado no es válido.");

            using (SqlConnection conexion = new SqlConnection(CadenaConexion))
            {
                conexion.Open();
                using (SqlTransaction transaccion = conexion.BeginTransaction())
                {
                    DataRow orden = AutorizarGestionAnalisis(conexion, transaccion, ordenId, usuarioId);
                    int ventaId = Convert.ToInt32(orden["VentaId"]);
                    if (estado == EstadoProcesar && Convert.ToString(orden["EstadoOrden"]) == EstadoPreanalisis
                        && EsServicioReclamoId(Convert.ToInt32(orden["idServicio"])))
                        throw new InvalidOperationException("Complete el preanálisis y registre la aceptación del cliente desde Comercial o Servicio al Cliente antes de procesar.");
                    object gestion = Escalar(conexion, transaccion, @"IF OBJECT_ID('dbo.GTOrdenDevolucionGestion','U') IS NULL SELECT 0;
                        ELSE SELECT COUNT(*) FROM dbo.GTORDENESDEVOLUCIONES O JOIN dbo.GTCLIENTESSERVICIOS V ON V.sec=O.VentaId
                        WHERE O.Id=@orden AND (EXISTS(SELECT 1 FROM dbo.GTOrdenDevolucionGestion G WHERE G.OrdenId=O.Id)
                            OR (@estado='FINALIZADO' AND ISNULL(V.EsVentaDevoluciones,0)=1))",
                        new SqlParameter("@orden", ordenId), new SqlParameter("@estado", estado));
                    if (Convert.ToInt32(gestion) > 0)
                        throw new InvalidOperationException("Esta orden tiene una gestión en curso. Continúe desde su bandeja; solo se finaliza manualmente después de CONTESTACIÓN.");
                    if (estado == EstadoProcesar) ExigirPreanalisisTerceraEdadGrupo2(conexion, transaccion, ventaId);
                    Ejecutar(conexion, transaccion, @"
UPDATE GTORDENESDEVOLUCIONES
SET Estado=@estado,FechaActualizacion=GETDATE(),ActualizadoPor=@usuario
WHERE Id=@orden;",
                        new SqlParameter("@estado", estado), new SqlParameter("@usuario", usuarioId), new SqlParameter("@orden", ordenId));
                    Ejecutar(conexion, transaccion, @"
UPDATE V SET estadoProceso=CASE WHEN @estado IN ('CANCELAR','FINALIZADO') THEN 1 ELSE 6 END,
             estado=CASE WHEN @estado='CANCELAR' THEN 'ORDEN_DEVOLUCION_CANCELADA'
                         WHEN @estado='FINALIZADO' THEN 'ORDEN_DEVOLUCION_FINALIZADA'
                         ELSE 'PROCESADO' END,
             FechaFinalizacionAnalisis=CASE WHEN @estado='FINALIZADO' THEN GETDATE() ELSE NULL END
FROM GTCLIENTESSERVICIOS V
INNER JOIN GTORDENESDEVOLUCIONES O ON O.VentaId=V.sec
WHERE O.Id=@orden;", new SqlParameter("@estado", estado), new SqlParameter("@orden", ordenId));
                    Cliente360ActividadService.RegistrarVenta(conexion, transaccion, ventaId, usuarioId, "Estado de devolución actualizado"); transaccion.Commit();
                }
            }
        }

        internal static void Asignar(int ordenId, int? analistaId, int usuarioId)
        {
            // Asignacion opcional: permite desasignar o asignar
            // throw new InvalidOperationException("Es obligatorio seleccionar a alguien en asignacion.");

            using (SqlConnection conexion = new SqlConnection(CadenaConexion))
            {
                conexion.Open();
                using (SqlTransaction transaccion = conexion.BeginTransaction())
                {
                    DataRow orden = AutorizarGestionAnalisis(conexion, transaccion, ordenId, usuarioId);
                    if (analistaId.HasValue)
                    {
                        int existe = Convert.ToInt32(Escalar(conexion, transaccion,
                            @"SELECT COUNT(1) FROM Usuario WHERE usu_secuencial=@usuario AND usu_estado='A'
                                AND (tipoUsuario IN (4,10) OR EXISTS(SELECT 1 FROM Usuario A
                                    WHERE A.usu_secuencial=@actor AND A.usu_estado='A' AND A.tipoUsuario=1))",
                            new SqlParameter("@usuario", analistaId.Value), new SqlParameter("@actor", usuarioId)), CultureInfo.InvariantCulture);
                        if (existe == 0)
                            throw new InvalidOperationException("El analista seleccionado no está disponible.");
                    }
                    Ejecutar(conexion, transaccion, @"
UPDATE V SET asignacionUsuario=@analista
FROM GTCLIENTESSERVICIOS V INNER JOIN GTORDENESDEVOLUCIONES O ON O.VentaId=V.sec
WHERE O.Id=@orden;
UPDATE GTORDENESDEVOLUCIONES SET FechaActualizacion=GETDATE(),ActualizadoPor=@usuario WHERE Id=@orden;
IF OBJECT_ID('dbo.GTOrdenDevolucionGestion','U') IS NOT NULL
BEGIN
    UPDATE dbo.GTOrdenDevolucionGestion SET ResponsableAnalisisId=@analista,UsuarioActualiza=@usuario,FechaActualizacion=GETDATE() WHERE OrdenId=@orden;
    INSERT dbo.GTOrdenDevolucionHistorial(OrdenId,Etapa,Departamento,Aceptacion,ValorRecuperable,ValorServicioPropuesto,Observaciones,Evidencia,UsuarioId)
        SELECT O.Id,G.Etapa,G.Departamento,G.Aceptacion,O.ValorRecuperable,O.ValorServicioPropuesto,'Asignación de Análisis actualizada.',G.Evidencia,@usuario
        FROM dbo.GTORDENESDEVOLUCIONES O JOIN dbo.GTOrdenDevolucionGestion G ON G.OrdenId=O.Id WHERE O.Id=@orden;
END;",
                        new SqlParameter("@analista", analistaId.HasValue ? (object)analistaId.Value : DBNull.Value),
                        new SqlParameter("@orden", ordenId), new SqlParameter("@usuario", usuarioId));
                    Cliente360ActividadService.RegistrarVenta(conexion, transaccion, Convert.ToInt32(orden["VentaId"]), usuarioId, "Analista de devolución asignado"); transaccion.Commit();
                }
            }
        }

        internal const string InstitucionSri = "Servicio de Rentas Internas (SRI)";

        internal static readonly int[] ServiciosDevolucionIds = { 60, 61, 66, 67, 68, 69 };

        internal static bool EsServicioDevolucionId(int servicioId)
        {
            return ServiciosDevolucionIds.Contains(servicioId);
        }

        internal static bool CrearOrdenDesdeVentaRegistrada(int ventaId, int usuarioId)
        {
            return CrearOrdenDesdeVentaRegistrada(ventaId, usuarioId, null, null, null);
        }

        internal static bool CrearOrdenDesdeVentaRegistrada(int ventaId, int usuarioId, string estadoOrden)
        {
            return CrearOrdenDesdeVentaRegistrada(ventaId, usuarioId, estadoOrden, null, null);
        }

        internal static bool CrearOrdenDesdeVentaRegistrada(int ventaId, int usuarioId, string estadoOrden,
            decimal? valorSaldoFavorEstimado, int? ordenOrigenId = null)
        {
            if (ventaId <= 0) return false;
            using (SqlConnection conexion = new SqlConnection(CadenaConexion))
            {
                conexion.Open();
                using (SqlTransaction transaccion = conexion.BeginTransaction())
                {
                    try
                    {
                        bool esRentaNotif;
                        bool ok = CrearOrdenDesdeVentaRegistradaInterno(
                            conexion, transaccion, ventaId, usuarioId, estadoOrden,
                            valorSaldoFavorEstimado, ordenOrigenId, out esRentaNotif);
                        transaccion.Commit();

                        if (ok && esRentaNotif)
                        {
                            try
                            {
                                NotificacionesAutomaticasService.NotificarVendedorAsignado(ventaId, usuarioId,
                                    "Nueva orden de devolucion de renta registrada para la venta #" + ventaId + ".");
                            }
                            catch (Exception exNotif)
                            {
                                System.Diagnostics.Trace.TraceWarning("Notificacion al vendedor fallo para venta {0}: {1}", ventaId, exNotif);
                            }
                        }
                        return ok;
                    }
                    catch (SqlException ex) when (ex.Number == 51301)
                    {
                        if (transaccion != null && transaccion.Connection != null)
                        {
                            try { transaccion.Rollback(); } catch { }
                        }
                        throw new InvalidOperationException("Operacion rechazada por el motor de base de datos: Ya existe una orden activa para este cliente, servicio y ejercicio fiscal.", ex);
                    }
                    catch
                    {
                        if (transaccion != null && transaccion.Connection != null)
                        {
                            try { transaccion.Rollback(); } catch { }
                        }
                        throw;
                    }
                }
            }
        }

        internal static bool CrearOrdenDesdeVentaRegistrada(SqlConnection conexion, SqlTransaction transaccion,
            int ventaId, int usuarioId, string estadoOrden, decimal? valorSaldoFavorEstimado, int? ordenOrigenId = null)
        {
            if (ventaId <= 0) return false;
            try
            {
                bool esRentaNotif;
                return CrearOrdenDesdeVentaRegistradaInterno(
                    conexion, transaccion, ventaId, usuarioId, estadoOrden,
                    valorSaldoFavorEstimado, ordenOrigenId, out esRentaNotif);
            }
            catch (SqlException ex) when (ex.Number == 51301)
            {
                throw new InvalidOperationException("Operacion rechazada por el motor de base de datos: Ya existe una orden activa para este cliente, servicio y ejercicio fiscal.", ex);
            }
        }

        private static bool CrearOrdenDesdeVentaRegistradaInterno(SqlConnection conexion, SqlTransaction transaccion,
            int ventaId, int usuarioId, string estadoOrden, decimal? valorSaldoFavorEstimado, int? ordenOrigenId, out bool esRentaNotif)
        {
            esRentaNotif = false;
            if (ventaId <= 0) return false;
            if (string.IsNullOrEmpty(estadoOrden)) estadoOrden = EstadoPreanalisis;
            if (estadoOrden != EstadoPreanalisis && estadoOrden != EstadoProcesar)
                throw new InvalidOperationException("El tipo de orden no es valido.");
            if (valorSaldoFavorEstimado.HasValue && valorSaldoFavorEstimado.Value <= 0)
                throw new InvalidOperationException("El valor del saldo a favor estimado (casilla 869) debe ser mayor a cero.");
                        DataTable venta = Consultar(conexion, transaccion, @"
SELECT TOP (1) sec, idCliente, idServicio, NumCotizacion, anio, mes, anioHasta, mesHasta,
       valorReclamo, TasaDevolucion, valor, iva, total, estado, estadoProceso,condicionesPago,aprobacion,
       ISNULL(EsVentaDevoluciones,0) AS EsVentaDevoluciones
FROM GTCLIENTESSERVICIOS WITH (UPDLOCK, HOLDLOCK)
WHERE sec = @venta AND ISNULL(estadoEliminado, 'NO') <> 'SI';",
                            new SqlParameter("@venta", ventaId));

                        if (venta.Rows.Count == 0)
                            return false;

                        int idServicio = venta.Rows[0]["idServicio"] == DBNull.Value ? 0 : Convert.ToInt32(venta.Rows[0]["idServicio"]);
                        if (!EsServicioDevolucionId(idServicio))
                            return false;

                        object descObj = Escalar(conexion, transaccion, "SELECT descripcion FROM GTSERVICIOS WITH (NOLOCK) WHERE idServicio = @servicio", new SqlParameter("@servicio", idServicio));
                        string nombreServicio = Convert.ToString(descObj);
                        bool esRenta = EsServicioRentaPorDescripcion(nombreServicio);
                        esRentaNotif = esRenta;

                        string anio = Convert.ToString(venta.Rows[0]["anio"]);
                        string mes = Convert.ToString(venta.Rows[0]["mes"]);
                        string anioHasta = Convert.ToString(venta.Rows[0]["anioHasta"]);
                        string mesHasta = Convert.ToString(venta.Rows[0]["mesHasta"]);

                        DateTime hoy = DateTime.Today;
                        DateTime fechaDesde = new DateTime(hoy.Year, 1, 1);
                        DateTime fechaHasta = hoy;

                        int aDesde, aHasta;
                        bool tieneAnioDesde = int.TryParse(anio, out aDesde) && aDesde >= 2000 && aDesde <= 2100;
                        bool tieneAnioHasta = int.TryParse(anioHasta, out aHasta) && aHasta >= 2000 && aHasta <= 2100;
                        int mDesde = NumeroMes(mes);
                        int mHasta = NumeroMes(mesHasta);

                        if (EsServicioRetencionIvaId(idServicio))
                        {
                            bool esPreanalisisInicial = estadoOrden == EstadoPreanalisis;
                            bool tienePeriodoCompleto = tieneAnioDesde && tieneAnioHasta && mDesde > 0 && mHasta > 0;
                            bool tienePeriodoParcial = !string.IsNullOrWhiteSpace(anio) || !string.IsNullOrWhiteSpace(mes)
                                || !string.IsNullOrWhiteSpace(anioHasta) || !string.IsNullOrWhiteSpace(mesHasta);

                            if (!esPreanalisisInicial && !tienePeriodoCompleto)
                                throw new InvalidOperationException("La solicitud de devolución de IVA (Servicios 66 y 67) debe registrar año y mes inicial y final válidos; no se permite asignar un período por defecto.");

                            if (tienePeriodoCompleto)
                            {
                                fechaDesde = new DateTime(aDesde, mDesde, 1);
                                fechaHasta = new DateTime(aHasta, mHasta, DateTime.DaysInMonth(aHasta, mHasta));
                                if (fechaDesde > fechaHasta)
                                    throw new InvalidOperationException("El período inicial no puede ser posterior al período final.");
                            }
                            else if (tienePeriodoParcial)
                            {
                                throw new InvalidOperationException("El período fiscal ingresado está incompleto. Ingrese año y mes inicial y final válidos.");
                            }
                            else
                            {
                                // Solicitud inicial de preanálisis: Análisis registrará el período fiscal en Gestionar orden.
                                // FechaDesde/FechaHasta son NOT NULL en GTORDENESDEVOLUCIONES; 1900-01-01 marca pendiente mientras GTCLIENTESSERVICIOS.anio/mes permanecen NULL.
                                fechaDesde = new DateTime(1900, 1, 1);
                                fechaHasta = new DateTime(1900, 1, 1);
                            }
                        }
                        else
                        {
                            if (tieneAnioDesde)
                                fechaDesde = new DateTime(aDesde, mDesde > 0 ? mDesde : 1, 1);

                            if (tieneAnioHasta)
                            {
                                int mesH = mHasta > 0 ? mHasta : 12;
                                fechaHasta = new DateTime(aHasta, mesH, DateTime.DaysInMonth(aHasta, mesH));
                            }
                            else if (tieneAnioDesde)
                            {
                                if (mDesde > 0)
                                    fechaHasta = new DateTime(aDesde, mDesde, DateTime.DaysInMonth(aDesde, mDesde));
                                else
                                    fechaHasta = new DateTime(aDesde, 12, 31);
                            }

                            if (fechaDesde > fechaHasta)
                                fechaHasta = fechaDesde;
                        }

                        if (esRenta || valorSaldoFavorEstimado.HasValue)
                        {
                            if (!esRenta)
                                throw new InvalidOperationException("El servicio seleccionado no corresponde a un servicio autorizado de devolucion de renta (RECLAMO DE RENTA NATURALES o RECLAMO DE RENTA EMPRESAS).");

                            decimal? saldoEstimadoEfectivo = valorSaldoFavorEstimado;
                            if ((!saldoEstimadoEfectivo.HasValue || saldoEstimadoEfectivo.Value <= 0m) && estadoOrden == EstadoPreanalisis)
                            {
                                decimal valorReclamoVenta = venta.Rows[0]["valorReclamo"] == DBNull.Value ? 0m : Convert.ToDecimal(venta.Rows[0]["valorReclamo"]);
                                if (valorReclamoVenta > 0m)
                                    saldoEstimadoEfectivo = valorReclamoVenta;
                            }
                            if (saldoEstimadoEfectivo == null || saldoEstimadoEfectivo.Value <= 0)
                                throw new InvalidOperationException("El valor del saldo a favor estimado (casilla 869) debe ser mayor a cero.");

                            valorSaldoFavorEstimado = saldoEstimadoEfectivo;
                            string anioCalculado = !string.IsNullOrWhiteSpace(anio) ? anio.Trim() : fechaDesde.Year.ToString(CultureInfo.InvariantCulture);
                            ValidarOrdenNoDuplicada(conexion, transaccion, Convert.ToInt32(venta.Rows[0]["idCliente"]), idServicio, anioCalculado);
                        }

                        if (ordenOrigenId.HasValue && ordenOrigenId.Value > 0)
                        {
                            object ordenOrigenObj = Escalar(conexion, transaccion, @"
SELECT TOP (1) ISNULL(G.Etapa, O.Estado)
FROM dbo.GTORDENESDEVOLUCIONES O WITH (UPDLOCK, HOLDLOCK)
LEFT JOIN dbo.GTOrdenDevolucionGestion G WITH (UPDLOCK, HOLDLOCK) ON G.OrdenId = O.Id
WHERE O.Id = @ordenOrigenId;", new SqlParameter("@ordenOrigenId", ordenOrigenId.Value));
                            string estadoOrigen = ordenOrigenObj != null ? Convert.ToString(ordenOrigenObj).Trim().ToUpperInvariant() : string.Empty;
                            if (estadoOrigen != "FINALIZADO" && estadoOrigen != "FINALIZADA")
                                throw new InvalidOperationException("La orden de origen para reliquidacion debe encontrarse en estado FINALIZADO.");
                        }

                        bool pendienteCoordinador = Convert.ToString(venta.Rows[0]["condicionesPago"]).Trim() == "3"
                            && !Convert.ToString(venta.Rows[0]["aprobacion"]).Trim().StartsWith("AUTORIZADO", StringComparison.OrdinalIgnoreCase);
                        const string activarVentaSql = @"UPDATE GTCLIENTESSERVICIOS
                            SET estadoProceso=6,estado='PROCESADO',
                                estadoAprobado=CASE WHEN estado='COORDINADORC' THEN 'PENDIENTE' ELSE estadoAprobado END
                            WHERE sec=@venta;";

                        if (esRenta)
                        {
                            Ejecutar(conexion, transaccion, @"UPDATE GTCLIENTESSERVICIOS
                                SET anticipo = 0
                                WHERE sec = @venta AND ISNULL(anticipo, 0) > 0;",
                                new SqlParameter("@venta", ventaId));
                        }

                        if (estadoOrden == EstadoProcesar)
                        {
                            if (idServicio == ServicioIvaDiscapacitadosId)
                                throw new InvalidOperationException("Devolución IVA Discapacitados requiere preanálisis y aceptación del cliente antes de procesar.");
                            ExigirPreanalisisTerceraEdadGrupo2(conexion, transaccion, ventaId);
                        }

                        decimal? vRecuperable = null;
                        decimal? vPropuesto = null;
                        if (estadoOrden == EstadoProcesar)
                        {
                            decimal saldoEstimado = valorSaldoFavorEstimado.HasValue && valorSaldoFavorEstimado.Value > 0
                                ? valorSaldoFavorEstimado.Value
                                : (venta.Rows[0]["valorReclamo"] == DBNull.Value ? 0m : Convert.ToDecimal(venta.Rows[0]["valorReclamo"]));
                            if (saldoEstimado > 0)
                                vRecuperable = saldoEstimado;

                            decimal totalCobrar = venta.Rows[0]["total"] == DBNull.Value ? 0m : Convert.ToDecimal(venta.Rows[0]["total"]);
                            if (totalCobrar > 0)
                                vPropuesto = totalCobrar;
                        }

                        int yaExiste = Convert.ToInt32(Escalar(conexion, transaccion,
                            "SELECT COUNT(1) FROM GTORDENESDEVOLUCIONES WITH (UPDLOCK, HOLDLOCK) WHERE VentaId = @venta;",
                            new SqlParameter("@venta", ventaId)), CultureInfo.InvariantCulture);

                        if (yaExiste > 0)
                        {
                            if (estadoOrden == EstadoProcesar && (vRecuperable.HasValue || vPropuesto.HasValue))
                            {
                                Ejecutar(conexion, transaccion, @"UPDATE GTORDENESDEVOLUCIONES
                                    SET ValorRecuperable = COALESCE(ValorRecuperable, @valorRecuperable),
                                        ValorServicioPropuesto = COALESCE(ValorServicioPropuesto, @valorServicioPropuesto),
                                        FechaActualizacion = GETDATE(), ActualizadoPor = @usuario
                                    WHERE VentaId = @venta;",
                                    new SqlParameter("@valorRecuperable", vRecuperable.HasValue ? (object)vRecuperable.Value : DBNull.Value),
                                    new SqlParameter("@valorServicioPropuesto", vPropuesto.HasValue ? (object)vPropuesto.Value : DBNull.Value),
                                    new SqlParameter("@usuario", usuarioId),
                                    new SqlParameter("@venta", ventaId));
                            }
                            if (!pendienteCoordinador && string.Equals(Convert.ToString(venta.Rows[0]["estado"]), "COORDINADORC", StringComparison.OrdinalIgnoreCase))
                                Ejecutar(conexion, transaccion, activarVentaSql, new SqlParameter("@venta", ventaId));
                            return true;
                        }

                        string cotizacion = Convert.ToString(venta.Rows[0]["NumCotizacion"]);
                        if (string.IsNullOrWhiteSpace(cotizacion))
                        {
                            cotizacion = "DEV-" + hoy.Year.ToString(CultureInfo.InvariantCulture) + "-" + ventaId.ToString("D6", CultureInfo.InvariantCulture);
                            Ejecutar(conexion, transaccion,
                                "UPDATE GTCLIENTESSERVICIOS SET NumCotizacion = @cotizacion WHERE sec = @venta;",
                                new SqlParameter("@cotizacion", cotizacion), new SqlParameter("@venta", ventaId));
                        }

                        int ordenId = Convert.ToInt32(Escalar(conexion, transaccion, @"
INSERT INTO GTORDENESDEVOLUCIONES
    (VentaId, Estado, FechaDesde, FechaHasta, FechaCreacion, CreadoPor, FechaActualizacion, ActualizadoPor, ValorSaldoFavorEstimado, OrdenOrigenId, ValorRecuperable, ValorServicioPropuesto)
VALUES (@venta, @estado, @desde, @hasta, GETDATE(), @usuario, GETDATE(), @usuario, @valorSaldoFavorEstimado, @ordenOrigenId, @valorRecuperable, @valorServicioPropuesto);
SELECT CAST(SCOPE_IDENTITY() AS int);",
                            new SqlParameter("@venta", ventaId),
                            new SqlParameter("@estado", estadoOrden),
                            new SqlParameter("@desde", fechaDesde.Date),
                            new SqlParameter("@hasta", fechaHasta.Date),
                            new SqlParameter("@usuario", usuarioId),
                            new SqlParameter("@valorSaldoFavorEstimado", valorSaldoFavorEstimado.HasValue && valorSaldoFavorEstimado.Value > 0 ? (object)valorSaldoFavorEstimado.Value : DBNull.Value),
                            new SqlParameter("@ordenOrigenId", ordenOrigenId.HasValue && ordenOrigenId.Value > 0 ? (object)ordenOrigenId.Value : DBNull.Value),
                            new SqlParameter("@valorRecuperable", vRecuperable.HasValue ? (object)vRecuperable.Value : DBNull.Value),
                            new SqlParameter("@valorServicioPropuesto", vPropuesto.HasValue ? (object)vPropuesto.Value : DBNull.Value)), CultureInfo.InvariantCulture);

                        string obsHistorial = "Creacion de orden comercial. Servicio: " + nombreServicio + ". Ejercicio: " + (fechaDesde.Year <= 1900 ? "PENDIENTE DE REGISTRO EN PREANALISIS" : (!string.IsNullOrWhiteSpace(anio) ? anio.Trim() : fechaDesde.Year.ToString(CultureInfo.InvariantCulture)))
                            + (vRecuperable.HasValue ? ". Recuperable: $" + vRecuperable.Value.ToString("N2", CultureInfo.InvariantCulture) : (valorSaldoFavorEstimado.HasValue ? ". Saldo Estimado c869: $" + valorSaldoFavorEstimado.Value.ToString("N2", CultureInfo.InvariantCulture) : ""))
                            + (vPropuesto.HasValue ? ". Total a cobrar: $" + vPropuesto.Value.ToString("N2", CultureInfo.InvariantCulture) : "")
                            + (ordenOrigenId.HasValue ? ". Reliquidacion de Orden Origen #" + ordenOrigenId.Value : "");

                        Ejecutar(conexion, transaccion, @"
IF OBJECT_ID('dbo.GTOrdenDevolucionHistorial', 'U') IS NOT NULL
BEGIN
    INSERT INTO dbo.GTOrdenDevolucionHistorial
        (OrdenId, Etapa, Departamento, Aceptacion, ValorRecuperable, ValorServicioPropuesto, Observaciones, Evidencia, UsuarioId)
    VALUES
        (@ordenId, @estado, 'COMERCIAL', 'REGISTRADA', @recuperableHistorial, @propuestoHistorial, @observaciones, NULL, @usuario);
END",
                            new SqlParameter("@ordenId", ordenId), new SqlParameter("@estado", estadoOrden),
                            new SqlParameter("@recuperableHistorial", vRecuperable.HasValue ? (object)vRecuperable.Value : (valorSaldoFavorEstimado.HasValue && valorSaldoFavorEstimado.Value > 0 ? (object)valorSaldoFavorEstimado.Value : DBNull.Value)),
                            new SqlParameter("@propuestoHistorial", vPropuesto.HasValue ? (object)vPropuesto.Value : DBNull.Value),
                            new SqlParameter("@observaciones", obsHistorial), new SqlParameter("@usuario", usuarioId));

                        // Conserva PREANALISIS/PROCESAR mientras Coordinador decide; aÃºn no entra a AnÃ¡lisis.
                        if (!pendienteCoordinador)
                            Ejecutar(conexion, transaccion, activarVentaSql, new SqlParameter("@venta", ventaId));

                        Cliente360ActividadService.RegistrarVenta(conexion, transaccion, ventaId, usuarioId, "Orden de devolucion incorporada desde venta");
                        return true;
        }
        private static void ExigirPreanalisisTerceraEdadGrupo2(SqlConnection conexion, SqlTransaction transaccion, int ventaId)
        {
            int pendientes = Convert.ToInt32(Escalar(conexion, transaccion, @"
SELECT COUNT(*) FROM dbo.GTCLIENTESSERVICIOS V
LEFT JOIN dbo.GTCLIENTEGRUPOTERCERAEDAD C ON C.ClienteId=V.idCliente
WHERE V.sec=@venta AND V.idServicio=61 AND ISNULL(C.Grupo,2)=2
    AND NOT EXISTS(SELECT 1 FROM dbo.GTORDENESDEVOLUCIONES O
        JOIN dbo.GTOrdenDevolucionGestion G ON G.OrdenId=O.Id
        WHERE O.VentaId=V.sec AND G.Aceptacion='ACEPTADA' AND G.Etapa IN ('ORDENES_ACEPTADAS','EN_SEGUIMIENTO'));", new SqlParameter("@venta", ventaId)));
            if (pendientes > 0)
                throw new InvalidOperationException("Tercera Edad Grupo 2 requiere preanálisis, aceptación del cliente y pago confirmado antes de avanzar al trámite SRI.");
        }

        internal static int NumeroMes(string mes)
        {
            if (string.IsNullOrWhiteSpace(mes)) return 0;
            string m = mes.Trim().ToUpperInvariant();
            switch (m)
            {
                case "ENERO": case "01": case "1": return 1;
                case "FEBRERO": case "02": case "2": return 2;
                case "MARZO": case "03": case "3": return 3;
                case "ABRIL": case "04": case "4": return 4;
                case "MAYO": case "05": case "5": return 5;
                case "JUNIO": case "06": case "6": return 6;
                case "JULIO": case "07": case "7": return 7;
                case "AGOSTO": case "08": case "8": return 8;
                case "SEPTIEMBRE": case "09": case "9": return 9;
                case "OCTUBRE": case "10": return 10;
                case "NOVIEMBRE": case "11": return 11;
                case "DICIEMBRE": case "12": return 12;
                default:
                    int num;
                    return int.TryParse(m, out num) && num >= 1 && num <= 12 ? num : 0;
            }
        }

        private static DateTime SumarDiasHabiles(DateTime fecha, int dias)
        {
            DateTime resultado = fecha;
            int agregados = 0;
            while (agregados < dias)
            {
                resultado = resultado.AddDays(1);
                if (resultado.DayOfWeek != DayOfWeek.Saturday && resultado.DayOfWeek != DayOfWeek.Sunday)
                    agregados++;
            }
            return resultado;
        }

        private static string NombreMes(int mes)
        {
            return CultureInfo.GetCultureInfo("es-EC").DateTimeFormat.GetMonthName(mes).ToUpperInvariant();
        }

        internal static string Normalizar(string texto)
        {
            string valor = (texto ?? string.Empty).Trim().ToUpperInvariant();
            return valor.Replace("Á", "A").Replace("É", "E").Replace("Í", "I").Replace("Ó", "O").Replace("Ú", "U");
        }

        private static DataTable Consultar(string consulta, params SqlParameter[] parametros)
        {
            using (SqlConnection conexion = new SqlConnection(CadenaConexion))
            using (SqlCommand comando = new SqlCommand(consulta, conexion))
            using (SqlDataAdapter adaptador = new SqlDataAdapter(comando))
            {
                if (parametros != null)
                    comando.Parameters.AddRange(parametros);
                DataTable tabla = new DataTable();
                adaptador.Fill(tabla);
                return tabla;
            }
        }

        private static DataTable Consultar(SqlConnection conexion, SqlTransaction transaccion, string consulta, params SqlParameter[] parametros)
        {
            using (SqlCommand comando = new SqlCommand(consulta, conexion, transaccion))
            using (SqlDataAdapter adaptador = new SqlDataAdapter(comando))
            {
                if (parametros != null)
                    comando.Parameters.AddRange(parametros);
                DataTable tabla = new DataTable();
                adaptador.Fill(tabla);
                return tabla;
            }
        }

        private static object Escalar(SqlConnection conexion, SqlTransaction transaccion, string consulta, params SqlParameter[] parametros)
        {
            using (SqlCommand comando = new SqlCommand(consulta, conexion, transaccion))
            {
                if (parametros != null)
                    comando.Parameters.AddRange(parametros);
                return comando.ExecuteScalar();
            }
        }

        private static void Ejecutar(SqlConnection conexion, SqlTransaction transaccion, string consulta, params SqlParameter[] parametros)
        {
            using (SqlCommand comando = new SqlCommand(consulta, conexion, transaccion))
            {
                if (parametros != null)
                    comando.Parameters.AddRange(parametros);
                comando.ExecuteNonQuery();
            }
        }
    }
}
