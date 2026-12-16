using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.Globalization;
using System.Linq;
using System.Threading;

namespace AspxMvc.Clases
{
    public sealed class CotizadorManejoContableRepository
    {
        private static readonly ConcurrentDictionary<string, SemaphoreSlim> _idempotenciaLocks =
            new ConcurrentDictionary<string, SemaphoreSlim>(StringComparer.OrdinalIgnoreCase);

        private readonly string _connectionString;

        public CotizadorManejoContableRepository()
            : this(ConfigurationManager.ConnectionStrings["DB_9AE444_facturacionAvConnectionString"]?.ConnectionString)
        {
        }

        public CotizadorManejoContableRepository(string connectionString)
        {
            if (string.IsNullOrWhiteSpace(connectionString))
                throw new InvalidOperationException("No se encontró la cadena de conexión DB_9AE444_facturacionAvConnectionString.");
            _connectionString = connectionString;
        }

        public bool TablasInstaladas()
        {
            using (var conn = new SqlConnection(_connectionString))
            using (var cmd = new SqlCommand(
                "SELECT CASE WHEN OBJECT_ID('dbo.GTCOTIZACION_MANEJO_CONTABLE', 'U') IS NOT NULL " +
                "AND OBJECT_ID('dbo.GTCOTIZACION_MC_PARAMETROS', 'U') IS NOT NULL " +
                "AND OBJECT_ID('dbo.GTCOTIZACION_MC_OPERACIONES', 'U') IS NOT NULL " +
                "AND OBJECT_ID('dbo.GTCOTIZACION_MC_SERVICIOS_ADICIONALES', 'U') IS NOT NULL " +
                "THEN 1 ELSE 0 END", conn))
            {
                conn.Open();
                return Convert.ToInt32(cmd.ExecuteScalar()) == 1;
            }
        }

        public List<ClienteMcDto> BuscarClientes(string termino)
        {
            var lista = new List<ClienteMcDto>();
            string q = (termino ?? string.Empty).Trim();
            if (q.Length < 2) return lista;

            using (var conn = new SqlConnection(_connectionString))
            using (var cmd = new SqlCommand(@"
                SELECT TOP (20)
                    codCliente,
                    ISNULL(nombreRazonSocial, '') AS nombreRazonSocial,
                    ISNULL(numeroIdentificacion, '') AS numeroIdentificacion,
                    ISNULL(tipo_cliente, '') AS tipo_cliente,
                    ISNULL(correo, '') AS correo,
                    ISNULL(NULLIF(LTRIM(RTRIM(celular)), ''), ISNULL(telefonoConvencional, '')) AS telefono,
                    ISNULL(actividadEconomica, '') AS actividadEconomica,
                    ISNULL(retenciones, '') AS retenciones,
                    ISNULL(retIva, '') AS retIva,
                    ISNULL(retFuente, '') AS retFuente,
                    ISNULL(nomina, 0) AS nomina
                FROM dbo.CLIENTES WITH (NOLOCK)
                WHERE ISNULL(estado, 'A') <> 'E'
                  AND (nombreRazonSocial LIKE @q OR numeroIdentificacion LIKE @q)
                ORDER BY nombreRazonSocial;", conn))
            {
                cmd.Parameters.Add("@q", SqlDbType.NVarChar, 150).Value = "%" + q + "%";
                conn.Open();
                using (var rd = cmd.ExecuteReader())
                {
                    while (rd.Read())
                    {
                        string ret = (Convert.ToString(rd["retenciones"]) + " " + Convert.ToString(rd["retIva"]) + " " + Convert.ToString(rd["retFuente"])).ToUpperInvariant();
                        bool esAgente = ret.Contains("SI") || ret.Contains("AGENTE") || ret.Contains("1");
                        lista.Add(new ClienteMcDto
                        {
                            CodCliente = Convert.ToInt32(rd["codCliente"]),
                            NombreRazonSocial = Convert.ToString(rd["nombreRazonSocial"]).Trim(),
                            NumeroIdentificacion = Convert.ToString(rd["numeroIdentificacion"]).Trim(),
                            TipoCliente = Convert.ToString(rd["tipo_cliente"]).Trim(),
                            Correo = Convert.ToString(rd["correo"]).Trim(),
                            Telefono = Convert.ToString(rd["telefono"]).Trim(),
                            ActividadEconomica = Convert.ToString(rd["actividadEconomica"]).Trim(),
                            EsAgenteRetencion = esAgente,
                            NumeroEmpleados = Convert.ToInt32(rd["nomina"])
                        });
                    }
                }
            }
            return lista;
        }

        public ClienteMcDto ObtenerClientePorId(int codCliente)
        {
            if (codCliente <= 0) return null;
            using (var conn = new SqlConnection(_connectionString))
            using (var cmd = new SqlCommand(@"
                SELECT TOP (1)
                    codCliente,
                    ISNULL(nombreRazonSocial, '') AS nombreRazonSocial,
                    ISNULL(numeroIdentificacion, '') AS numeroIdentificacion,
                    ISNULL(tipo_cliente, '') AS tipo_cliente,
                    ISNULL(retenciones, '') AS retenciones,
                    ISNULL(retIva, '') AS retIva,
                    ISNULL(retFuente, '') AS retFuente,
                    ISNULL(nomina, 0) AS nomina
                FROM dbo.CLIENTES WITH (NOLOCK)
                WHERE codCliente = @id;", conn))
            {
                cmd.Parameters.Add("@id", SqlDbType.Int).Value = codCliente;
                conn.Open();
                using (var rd = cmd.ExecuteReader())
                {
                    if (!rd.Read()) return null;
                    string ret = (Convert.ToString(rd["retenciones"]) + " " + Convert.ToString(rd["retIva"]) + " " + Convert.ToString(rd["retFuente"])).ToUpperInvariant();
                    return new ClienteMcDto
                    {
                        CodCliente = Convert.ToInt32(rd["codCliente"]),
                        NombreRazonSocial = Convert.ToString(rd["nombreRazonSocial"]).Trim(),
                        NumeroIdentificacion = Convert.ToString(rd["numeroIdentificacion"]).Trim(),
                        TipoCliente = Convert.ToString(rd["tipo_cliente"]).Trim(),
                        EsAgenteRetencion = ret.Contains("SI") || ret.Contains("AGENTE") || ret.Contains("1"),
                        NumeroEmpleados = Convert.ToInt32(rd["nomina"])
                    };
                }
            }
        }

        public List<ParametroMcDto> ObtenerParametros()
        {
            if (!TablasInstaladas())
                return ParametrosRespaldoExcel();

            var lista = new List<ParametroMcDto>();
            using (var conn = new SqlConnection(_connectionString))
            using (var cmd = new SqlCommand(@"
                SELECT Id, Codigo, Nombre, ValorDecimal, ValorTexto, Unidad, Grupo, PendienteValidacion, Observacion
                FROM dbo.GTCOTIZACION_MC_PARAMETROS
                WHERE Activo = 1
                ORDER BY Id;", conn))
            {
                conn.Open();
                using (var rd = cmd.ExecuteReader())
                {
                    while (rd.Read())
                    {
                        lista.Add(new ParametroMcDto
                        {
                            Id = Convert.ToInt32(rd["Id"]),
                            Codigo = Convert.ToString(rd["Codigo"]),
                            Nombre = Convert.ToString(rd["Nombre"]),
                            ValorDecimal = Convert.ToDecimal(rd["ValorDecimal"]),
                            ValorTexto = rd["ValorTexto"] == DBNull.Value ? null : Convert.ToString(rd["ValorTexto"]),
                            Unidad = Convert.ToString(rd["Unidad"]),
                            Grupo = Convert.ToString(rd["Grupo"]),
                            PendienteValidacion = Convert.ToBoolean(rd["PendienteValidacion"]),
                            Observacion = rd["Observacion"] == DBNull.Value ? null : Convert.ToString(rd["Observacion"])
                        });
                    }
                }
            }
            return lista.Count > 0 ? lista : ParametrosRespaldoExcel();
        }

        public List<OperacionMcDto> ObtenerOperaciones()
        {
            if (!TablasInstaladas())
                return OperacionesRespaldoExcel();

            var lista = new List<OperacionMcDto>();
            using (var conn = new SqlConnection(_connectionString))
            using (var cmd = new SqlCommand(@"
                SELECT Id, Codigo, Modalidad, Categoria, Nombre, TiempoEstandarMin, TieneEstandarAprobado, PendienteAprobacion, Observacion, Orden
                FROM dbo.GTCOTIZACION_MC_OPERACIONES
                WHERE Activo = 1
                ORDER BY Modalidad, Orden, Id;", conn))
            {
                conn.Open();
                using (var rd = cmd.ExecuteReader())
                {
                    while (rd.Read())
                    {
                        string cod = Convert.ToString(rd["Codigo"]);
                        string codU = (cod ?? string.Empty).Trim().ToUpperInvariant();
                        string origen = codU == "INT_VTA_REGISTRO_COBROS" ? "INT_VTA_EMISION_FACT"
                            : (codU == "INT_COM_REGISTRO_PAGOS" ? "INT_COM_INGRESO_FACT"
                            : (codU == "SUP_RET_REVISION" ? "SUP_COM_REVISION_FACT" : null));
                        lista.Add(new OperacionMcDto
                        {
                            Id = Convert.ToInt32(rd["Id"]),
                            Codigo = cod,
                            Modalidad = Convert.ToString(rd["Modalidad"]),
                            Categoria = Convert.ToString(rd["Categoria"]),
                            Nombre = Convert.ToString(rd["Nombre"]),
                            TiempoEstandarMin = rd["TiempoEstandarMin"] == DBNull.Value ? (decimal?)null : Convert.ToDecimal(rd["TiempoEstandarMin"]),
                            TieneEstandarAprobado = Convert.ToBoolean(rd["TieneEstandarAprobado"]),
                            PendienteAprobacion = Convert.ToBoolean(rd["PendienteAprobacion"]),
                            EsAutomatica = origen != null,
                            CodigoOrigen = origen,
                            Observacion = rd["Observacion"] == DBNull.Value ? null : Convert.ToString(rd["Observacion"]),
                            Orden = Convert.ToInt32(rd["Orden"])
                        });
                    }
                }
            }
            return lista.Count > 0 ? lista : OperacionesRespaldoExcel();
        }

        public List<ServicioAdicionalMcDto> ObtenerServiciosAdicionales()
        {
            if (!TablasInstaladas())
                return ServiciosAdicionalesRespaldoExcel();

            var lista = new List<ServicioAdicionalMcDto>();
            using (var conn = new SqlConnection(_connectionString))
            using (var cmd = new SqlCommand(@"
                SELECT Id, Codigo, Nombre, Periodicidad, TipoCalculo, TarifaBase, Observacion, Orden
                FROM dbo.GTCOTIZACION_MC_SERVICIOS_ADICIONALES
                WHERE Activo = 1
                ORDER BY Orden, Id;", conn))
            {
                conn.Open();
                using (var rd = cmd.ExecuteReader())
                {
                    while (rd.Read())
                    {
                        lista.Add(new ServicioAdicionalMcDto
                        {
                            Id = Convert.ToInt32(rd["Id"]),
                            Codigo = Convert.ToString(rd["Codigo"]),
                            Nombre = Convert.ToString(rd["Nombre"]),
                            Periodicidad = Convert.ToString(rd["Periodicidad"]),
                            TipoCalculo = Convert.ToString(rd["TipoCalculo"]),
                            TarifaBase = Convert.ToDecimal(rd["TarifaBase"]),
                            Observacion = rd["Observacion"] == DBNull.Value ? null : Convert.ToString(rd["Observacion"]),
                            Orden = Convert.ToInt32(rd["Orden"])
                        });
                    }
                }
            }
            return lista.Count > 0 ? lista : ServiciosAdicionalesRespaldoExcel();
        }

        public void ActualizarParametro(string codigo, decimal nuevoValor, int usuarioId, string usuarioNombre)
        {
            if (!TablasInstaladas())
                throw new InvalidOperationException("Las tablas del Cotizador de Manejo Contable aún no han sido creadas en la base de datos.");

            using (var conn = new SqlConnection(_connectionString))
            {
                conn.Open();
                using (var tx = conn.BeginTransaction())
                {
                    int idParam = 0;
                    decimal valorAnterior = 0m;
                    using (var getCmd = new SqlCommand("SELECT Id, ValorDecimal FROM dbo.GTCOTIZACION_MC_PARAMETROS WHERE Codigo = @c", conn, tx))
                    {
                        getCmd.Parameters.Add("@c", SqlDbType.VarChar, 60).Value = codigo;
                        using (var rd = getCmd.ExecuteReader())
                        {
                            if (!rd.Read()) throw new InvalidOperationException("Parámetro no encontrado: " + codigo);
                            idParam = Convert.ToInt32(rd["Id"]);
                            valorAnterior = Convert.ToDecimal(rd["ValorDecimal"]);
                        }
                    }

                    using (var upd = new SqlCommand(@"
                        UPDATE dbo.GTCOTIZACION_MC_PARAMETROS
                        SET ValorDecimal = @v, FechaModificacion = SYSDATETIME(), UsuarioModificacion = @u
                        WHERE Id = @id;", conn, tx))
                    {
                        upd.Parameters.Add("@v", SqlDbType.Decimal).Value = nuevoValor;
                        upd.Parameters.Add("@u", SqlDbType.Int).Value = usuarioId;
                        upd.Parameters.Add("@id", SqlDbType.Int).Value = idParam;
                        upd.ExecuteNonQuery();
                    }

                    RegistrarHistorial(conn, tx, "PARAMETRO", idParam, "ACTUALIZACION",
                        string.Format(CultureInfo.InvariantCulture, "{0}: {1:0.######} -> {2:0.######}", codigo, valorAnterior, nuevoValor),
                        usuarioId, usuarioNombre);

                    tx.Commit();
                }
            }
        }

        public void ActualizarTiempoOperacion(string codigoOperacion, decimal? tiempoMin, bool aprobado, int usuarioId, string usuarioNombre)
        {
            if (!TablasInstaladas())
                throw new InvalidOperationException("Las tablas del Cotizador de Manejo Contable aún no han sido creadas en la base de datos.");

            using (var conn = new SqlConnection(_connectionString))
            {
                conn.Open();
                using (var tx = conn.BeginTransaction())
                {
                    int idOp = 0;
                    string anterior = "NULL";
                    using (var getCmd = new SqlCommand("SELECT Id, TiempoEstandarMin FROM dbo.GTCOTIZACION_MC_OPERACIONES WHERE Codigo = @c", conn, tx))
                    {
                        getCmd.Parameters.Add("@c", SqlDbType.VarChar, 60).Value = codigoOperacion;
                        using (var rd = getCmd.ExecuteReader())
                        {
                            if (!rd.Read()) throw new InvalidOperationException("Operación no encontrada: " + codigoOperacion);
                            idOp = Convert.ToInt32(rd["Id"]);
                            if (rd["TiempoEstandarMin"] != DBNull.Value)
                                anterior = Convert.ToDecimal(rd["TiempoEstandarMin"]).ToString("0.##", CultureInfo.InvariantCulture);
                        }
                    }

                    using (var upd = new SqlCommand(@"
                        UPDATE dbo.GTCOTIZACION_MC_OPERACIONES
                        SET TiempoEstandarMin = @t,
                            TieneEstandarAprobado = @a,
                            PendienteAprobacion = CASE WHEN @a = 1 THEN 0 ELSE 1 END,
                            FechaModificacion = SYSDATETIME(),
                            UsuarioModificacion = @u
                        WHERE Id = @id;", conn, tx))
                    {
                        upd.Parameters.Add("@t", SqlDbType.Decimal).Value = (object)tiempoMin ?? DBNull.Value;
                        upd.Parameters.Add("@a", SqlDbType.Bit).Value = aprobado && tiempoMin.HasValue;
                        upd.Parameters.Add("@u", SqlDbType.Int).Value = usuarioId;
                        upd.Parameters.Add("@id", SqlDbType.Int).Value = idOp;
                        upd.ExecuteNonQuery();
                    }

                    RegistrarHistorial(conn, tx, "OPERACION", idOp, "ACTUALIZACION_ESTANDAR",
                        string.Format(CultureInfo.InvariantCulture, "{0}: {1} -> {2} min (Aprobado={3})",
                            codigoOperacion, anterior, tiempoMin.HasValue ? tiempoMin.Value.ToString("0.##", CultureInfo.InvariantCulture) : "NULL", aprobado),
                        usuarioId, usuarioNombre);

                    tx.Commit();
                }
            }
        }

        public CotizacionMcHistoricoDto GuardarCotizacion(
            CotizacionMcSolicitudDto solicitud,
            CotizacionMcResultadoDto res,
            int usuarioId,
            string usuarioNombre)
        {
            if (!TablasInstaladas())
                throw new InvalidOperationException("Las tablas del Cotizador de Manejo Contable aún no han sido creadas. Ejecute el script db/20261216_001_cotizador_manejo_contable.sql.");

            string claveIdemp = NormalizarClaveIdempotencia(solicitud != null ? solicitud.ClaveIdempotencia : null);
            string lockKey = !string.IsNullOrEmpty(claveIdemp)
                ? "KEY:" + claveIdemp
                : (solicitud != null && solicitud.IdCotizacion.GetValueOrDefault() > 0
                    ? "ID:" + solicitud.IdCotizacion.Value.ToString(CultureInfo.InvariantCulture)
                    : null);

            SemaphoreSlim semaforo = lockKey != null
                ? _idempotenciaLocks.GetOrAdd(lockKey, _ => new SemaphoreSlim(1, 1))
                : null;

            if (semaforo != null)
                semaforo.Wait();

            try
            {
                using (var conn = new SqlConnection(_connectionString))
                {
                    conn.Open();
                    using (var tx = conn.BeginTransaction())
                    {
                        var existente = BuscarCotizacionPorIdOIdempotencia(conn, tx, solicitud != null ? (solicitud.IdCotizacion ?? 0) : 0, claveIdemp);
                        if (existente != null)
                        {
                            tx.Commit();
                            return existente;
                        }

                        string numCot = GenerarNumeroCotizacion(conn, tx);

                    // Registrar resumen en GTCLIENTESSERVICIOS para visibilidad en Repositorio de Cotizaciones
                    int? cotServicioSec = InsertarResumenEnRepositorio(conn, tx, numCot, solicitud, res, usuarioId);

                    int idCotizacion;
                    using (var cmd = new SqlCommand(@"
                        INSERT INTO dbo.GTCOTIZACION_MANEJO_CONTABLE
                        (
                            NumCotizacion, CotizacionServicioSec, IdCliente, EsClienteRegistrado, NombreClienteSnapshot, RucSnapshot,
                            Modalidad, TipoEmpresa, EsAgenteRetencion, NumeroEmpleados, NumeroCuentasBancarias, NumeroSucursales, PeriodoCotizacion,
                            TotalMinutos, TotalHoras, CostoHoraLaboralSnapshot, CostoHoraFijoVariableSnapshot,
                            CostoLaboralTotal, CostoFijoVariableTotal, CostoOperativo,
                            PorcentajeRecargoBienesSnapshot, RecargoBienes, PorcentajeRecargoRetencionSnapshot, RecargoRetencion,
                            MargenObjetivoSnapshot, HonorarioMensualSugerido,
                            TotalServiciosAdicionalesMensual, TotalServiciosAdicionalesAnual, TotalServiciosAdicionalesPuntual,
                            GananciaEstimada, MargenReal, TarifaImplicitaHora, DiagnosticoPrecio,
                            TieneAlertas, AlertasResumen, Observaciones, Estado, IdUsuarioRegistro, NombreUsuarioRegistro
                        )
                        OUTPUT INSERTED.Id
                        VALUES
                        (
                            @NumCotizacion, @CotizacionServicioSec, @IdCliente, @EsClienteRegistrado, @NombreClienteSnapshot, @RucSnapshot,
                            @Modalidad, @TipoEmpresa, @EsAgenteRetencion, @NumeroEmpleados, @NumeroCuentasBancarias, @NumeroSucursales, @PeriodoCotizacion,
                            @TotalMinutos, @TotalHoras, @CostoHoraLaboralSnapshot, @CostoHoraFijoVariableSnapshot,
                            @CostoLaboralTotal, @CostoFijoVariableTotal, @CostoOperativo,
                            @PorcentajeRecargoBienesSnapshot, @RecargoBienes, @PorcentajeRecargoRetencionSnapshot, @RecargoRetencion,
                            @MargenObjetivoSnapshot, @HonorarioMensualSugerido,
                            @TotalServMen, @TotalServAnu, @TotalServPun,
                            @GananciaEstimada, @MargenReal, @TarifaImplicitaHora, @DiagnosticoPrecio,
                            @TieneAlertas, @AlertasResumen, @Observaciones, 'REGISTRADA', @IdUsuario, @NombreUsuario
                        );", conn, tx))
                    {
                        cmd.Parameters.Add("@NumCotizacion", SqlDbType.VarChar, 40).Value = numCot;
                        cmd.Parameters.Add("@CotizacionServicioSec", SqlDbType.Int).Value = (object)cotServicioSec ?? DBNull.Value;
                        cmd.Parameters.Add("@IdCliente", SqlDbType.Int).Value = (solicitud.EsClienteRegistrado && solicitud.IdCliente > 0) ? (object)solicitud.IdCliente : DBNull.Value;
                        cmd.Parameters.Add("@EsClienteRegistrado", SqlDbType.Bit).Value = solicitud.EsClienteRegistrado && solicitud.IdCliente > 0;
                        cmd.Parameters.Add("@NombreClienteSnapshot", SqlDbType.NVarChar, 250).Value = solicitud.NombreCliente ?? string.Empty;
                        cmd.Parameters.Add("@RucSnapshot", SqlDbType.VarChar, 30).Value = (object)(solicitud.Ruc ?? "").Trim() ?? DBNull.Value;
                        cmd.Parameters.Add("@Modalidad", SqlDbType.VarChar, 20).Value = res.Modalidad;
                        cmd.Parameters.Add("@TipoEmpresa", SqlDbType.VarChar, 20).Value = res.TipoEmpresa;
                        cmd.Parameters.Add("@EsAgenteRetencion", SqlDbType.Bit).Value = res.EsAgenteRetencion;
                        cmd.Parameters.Add("@NumeroEmpleados", SqlDbType.Int).Value = Math.Max(0, solicitud.NumeroEmpleados);
                        cmd.Parameters.Add("@NumeroCuentasBancarias", SqlDbType.Int).Value = Math.Max(0, solicitud.NumeroCuentasBancarias);
                        cmd.Parameters.Add("@NumeroSucursales", SqlDbType.Int).Value = Math.Max(0, solicitud.NumeroSucursales);
                        cmd.Parameters.Add("@PeriodoCotizacion", SqlDbType.NVarChar, 60).Value = string.IsNullOrWhiteSpace(solicitud.PeriodoCotizacion) ? (object)DBNull.Value : solicitud.PeriodoCotizacion.Trim();

                        cmd.Parameters.Add("@TotalMinutos", SqlDbType.Decimal).Value = res.TotalMinutos;
                        cmd.Parameters.Add("@TotalHoras", SqlDbType.Decimal).Value = res.TotalHoras;
                        cmd.Parameters.Add("@CostoHoraLaboralSnapshot", SqlDbType.Decimal).Value = res.CostoHoraLaboral;
                        cmd.Parameters.Add("@CostoHoraFijoVariableSnapshot", SqlDbType.Decimal).Value = res.CostoHoraFijoVariable;
                        cmd.Parameters.Add("@CostoLaboralTotal", SqlDbType.Decimal).Value = res.CostoLaboralTotal;
                        cmd.Parameters.Add("@CostoFijoVariableTotal", SqlDbType.Decimal).Value = res.CostoFijoVariableTotal;
                        cmd.Parameters.Add("@CostoOperativo", SqlDbType.Decimal).Value = res.CostoOperativo;

                        cmd.Parameters.Add("@PorcentajeRecargoBienesSnapshot", SqlDbType.Decimal).Value = res.PorcentajeRecargoBienes;
                        cmd.Parameters.Add("@RecargoBienes", SqlDbType.Decimal).Value = res.RecargoBienes;
                        cmd.Parameters.Add("@PorcentajeRecargoRetencionSnapshot", SqlDbType.Decimal).Value = res.PorcentajeRecargoRetencion;
                        cmd.Parameters.Add("@RecargoRetencion", SqlDbType.Decimal).Value = res.RecargoRetencion;
                        cmd.Parameters.Add("@MargenObjetivoSnapshot", SqlDbType.Decimal).Value = res.MargenObjetivo;
                        cmd.Parameters.Add("@HonorarioMensualSugerido", SqlDbType.Decimal).Value = res.HonorarioMensualSugerido;

                        cmd.Parameters.Add("@TotalServMen", SqlDbType.Decimal).Value = res.TotalServiciosMensuales;
                        cmd.Parameters.Add("@TotalServAnu", SqlDbType.Decimal).Value = res.TotalServiciosAnuales;
                        cmd.Parameters.Add("@TotalServPun", SqlDbType.Decimal).Value = res.TotalServiciosPuntuales;
                        cmd.Parameters.Add("@GananciaEstimada", SqlDbType.Decimal).Value = res.GananciaEstimada;
                        cmd.Parameters.Add("@MargenReal", SqlDbType.Decimal).Value = res.MargenReal;
                        cmd.Parameters.Add("@TarifaImplicitaHora", SqlDbType.Decimal).Value = res.TarifaImplicitaHora;
                        cmd.Parameters.Add("@DiagnosticoPrecio", SqlDbType.NVarChar, 120).Value = res.DiagnosticoPrecio;
                        cmd.Parameters.Add("@TieneAlertas", SqlDbType.Bit).Value = res.Alertas.Count > 0;
                        cmd.Parameters.Add("@AlertasResumen", SqlDbType.NVarChar, 1000).Value = res.Alertas.Count > 0 ? (object)string.Join(" | ", res.Alertas) : DBNull.Value;
                        cmd.Parameters.Add("@Observaciones", SqlDbType.NVarChar, 1000).Value = string.IsNullOrWhiteSpace(solicitud.Observaciones) ? (object)DBNull.Value : solicitud.Observaciones.Trim();
                        cmd.Parameters.Add("@IdUsuario", SqlDbType.Int).Value = usuarioId;
                        cmd.Parameters.Add("@NombreUsuario", SqlDbType.NVarChar, 150).Value = usuarioNombre ?? string.Empty;

                        idCotizacion = Convert.ToInt32(cmd.ExecuteScalar());
                    }

                    foreach (var op in res.Operaciones)
                    {
                        using (var opCmd = new SqlCommand(@"
                            INSERT INTO dbo.GTCOTIZACION_MC_DETALLE_OPERACIONES
                            (IdCotizacion, CodigoOperacion, CategoriaSnapshot, NombreOperacionSnapshot, CantidadMensual, TiempoEstandarMinSnapshot, TieneEstandarAprobadoSnapshot, MinutosTotales, HorasTotales)
                            VALUES (@IdCot, @Cod, @Cat, @Nom, @Cant, @Tiem, @Aprob, @Min, @Hor);", conn, tx))
                        {
                            opCmd.Parameters.Add("@IdCot", SqlDbType.Int).Value = idCotizacion;
                            opCmd.Parameters.Add("@Cod", SqlDbType.VarChar, 60).Value = op.CodigoOperacion;
                            opCmd.Parameters.Add("@Cat", SqlDbType.NVarChar, 60).Value = op.Categoria;
                            opCmd.Parameters.Add("@Nom", SqlDbType.NVarChar, 160).Value = op.Nombre;
                            opCmd.Parameters.Add("@Cant", SqlDbType.Int).Value = op.CantidadMensual;
                            opCmd.Parameters.Add("@Tiem", SqlDbType.Decimal).Value = (object)op.TiempoEstandarMin ?? DBNull.Value;
                            opCmd.Parameters.Add("@Aprob", SqlDbType.Bit).Value = op.TieneEstandarAprobado;
                            opCmd.Parameters.Add("@Min", SqlDbType.Decimal).Value = op.MinutosTotales;
                            opCmd.Parameters.Add("@Hor", SqlDbType.Decimal).Value = op.HorasTotales;
                            opCmd.ExecuteNonQuery();
                        }
                    }

                    foreach (var srv in res.ServiciosAdicionales)
                    {
                        using (var sCmd = new SqlCommand(@"
                            INSERT INTO dbo.GTCOTIZACION_MC_DETALLE_SERVICIOS
                            (IdCotizacion, CodigoServicio, NombreServicioSnapshot, PeriodicidadSnapshot, ParametroEntrada, Cantidad, ValorUnitario, ValorTotal, Observacion)
                            VALUES (@IdCot, @Cod, @Nom, @Per, @Par, @Cant, @ValU, @ValT, @Obs);", conn, tx))
                        {
                            sCmd.Parameters.Add("@IdCot", SqlDbType.Int).Value = idCotizacion;
                            sCmd.Parameters.Add("@Cod", SqlDbType.VarChar, 50).Value = srv.CodigoServicio;
                            sCmd.Parameters.Add("@Nom", SqlDbType.NVarChar, 180).Value = srv.Nombre;
                            sCmd.Parameters.Add("@Per", SqlDbType.VarChar, 20).Value = srv.Periodicidad;
                            sCmd.Parameters.Add("@Par", SqlDbType.NVarChar, 80).Value = (object)srv.ParametroEntrada ?? DBNull.Value;
                            sCmd.Parameters.Add("@Cant", SqlDbType.Int).Value = srv.Cantidad;
                            sCmd.Parameters.Add("@ValU", SqlDbType.Decimal).Value = srv.ValorUnitario;
                            sCmd.Parameters.Add("@ValT", SqlDbType.Decimal).Value = srv.ValorTotal;
                            sCmd.Parameters.Add("@Obs", SqlDbType.NVarChar, 300).Value = (object)srv.Observacion ?? DBNull.Value;
                            sCmd.ExecuteNonQuery();
                        }
                    }

                    string detalleCreacion = string.Format(
                        CultureInfo.InvariantCulture,
                        "Cotización {0} ({1}) para {2}. Honorario ${3:0.00}",
                        numCot, res.Modalidad, solicitud.NombreCliente, res.HonorarioMensualSugerido);
                    if (!string.IsNullOrEmpty(claveIdemp))
                    {
                        string sufijoIdemp = " [IDEMP:" + claveIdemp + "]";
                        int maxPrefijo = 1000 - sufijoIdemp.Length;
                        if (detalleCreacion.Length > maxPrefijo)
                            detalleCreacion = detalleCreacion.Substring(0, maxPrefijo);
                        detalleCreacion += sufijoIdemp;
                    }

                    RegistrarHistorial(conn, tx, "COTIZACION", idCotizacion, "CREACION",
                        detalleCreacion,
                        usuarioId, usuarioNombre);

                    tx.Commit();

                    return new CotizacionMcHistoricoDto
                    {
                        Id = idCotizacion,
                        NumCotizacion = numCot,
                        CotizacionServicioSec = cotServicioSec,
                        IdCliente = (solicitud.EsClienteRegistrado && solicitud.IdCliente > 0) ? (int?)solicitud.IdCliente : null,
                        EsClienteRegistrado = solicitud.EsClienteRegistrado && solicitud.IdCliente > 0,
                        NombreCliente = solicitud.NombreCliente,
                        Ruc = solicitud.Ruc,
                        Modalidad = res.Modalidad,
                        TipoEmpresa = res.TipoEmpresa,
                        EsAgenteRetencion = res.EsAgenteRetencion,
                        TotalHoras = res.TotalHoras,
                        HonorarioMensualSugerido = res.HonorarioMensualSugerido,
                        TotalServiciosMensuales = res.TotalServiciosMensuales,
                        TotalServiciosAnuales = res.TotalServiciosAnuales,
                        TotalServiciosPuntuales = res.TotalServiciosPuntuales,
                        MargenReal = res.MargenReal,
                        DiagnosticoPrecio = res.DiagnosticoPrecio,
                        Estado = "REGISTRADA",
                        UsuarioRegistro = usuarioNombre,
                        FechaRegistro = DateTime.Now
                    };
                }
            }
            }
            finally
            {
                if (semaforo != null)
                    semaforo.Release();
            }
        }

        public List<CotizacionMcHistoricoDto> ListarCotizaciones(int? idUsuarioFiltro, int tipoUsuario)
        {
            var lista = new List<CotizacionMcHistoricoDto>();
            if (!TablasInstaladas()) return lista;

            bool verTodo = tipoUsuario == 1 || tipoUsuario == 13 || tipoUsuario == 6 || tipoUsuario == 16 || tipoUsuario == 2;
            string where = verTodo ? "" : "WHERE IdUsuarioRegistro = @u";

            using (var conn = new SqlConnection(_connectionString))
            using (var cmd = new SqlCommand(@"
                SELECT TOP (100)
                    Id, NumCotizacion, CotizacionServicioSec, IdCliente, ISNULL(EsClienteRegistrado, CASE WHEN ISNULL(IdCliente,0) > 0 THEN 1 ELSE 0 END) AS EsClienteRegistrado, NombreClienteSnapshot, RucSnapshot,
                    Modalidad, TipoEmpresa, EsAgenteRetencion, NumeroEmpleados, NumeroCuentasBancarias, NumeroSucursales,
                    PeriodoCotizacion, TotalHoras, HonorarioMensualSugerido,
                    TotalServiciosAdicionalesMensual, TotalServiciosAdicionalesAnual, TotalServiciosAdicionalesPuntual,
                    MargenReal, DiagnosticoPrecio, Estado, NombreUsuarioRegistro, FechaRegistro
                FROM dbo.GTCOTIZACION_MANEJO_CONTABLE " + where + @"
                ORDER BY Id DESC;", conn))
            {
                if (!verTodo)
                    cmd.Parameters.Add("@u", SqlDbType.Int).Value = idUsuarioFiltro ?? 0;

                conn.Open();
                using (var rd = cmd.ExecuteReader())
                {
                    while (rd.Read())
                    {
                        lista.Add(new CotizacionMcHistoricoDto
                        {
                            Id = Convert.ToInt32(rd["Id"]),
                            NumCotizacion = Convert.ToString(rd["NumCotizacion"]),
                            CotizacionServicioSec = rd["CotizacionServicioSec"] == DBNull.Value ? (int?)null : Convert.ToInt32(rd["CotizacionServicioSec"]),
                            IdCliente = rd["IdCliente"] == DBNull.Value ? (int?)null : Convert.ToInt32(rd["IdCliente"]),
                            EsClienteRegistrado = Convert.ToBoolean(rd["EsClienteRegistrado"]),
                            NombreCliente = Convert.ToString(rd["NombreClienteSnapshot"]),
                            Ruc = rd["RucSnapshot"] == DBNull.Value ? "" : Convert.ToString(rd["RucSnapshot"]),
                            Modalidad = Convert.ToString(rd["Modalidad"]),
                            TipoEmpresa = Convert.ToString(rd["TipoEmpresa"]),
                            EsAgenteRetencion = Convert.ToBoolean(rd["EsAgenteRetencion"]),
                            NumeroEmpleados = Convert.ToInt32(rd["NumeroEmpleados"]),
                            NumeroCuentasBancarias = Convert.ToInt32(rd["NumeroCuentasBancarias"]),
                            NumeroSucursales = Convert.ToInt32(rd["NumeroSucursales"]),
                            PeriodoCotizacion = rd["PeriodoCotizacion"] == DBNull.Value ? "" : Convert.ToString(rd["PeriodoCotizacion"]),
                            TotalHoras = Convert.ToDecimal(rd["TotalHoras"]),
                            HonorarioMensualSugerido = Convert.ToDecimal(rd["HonorarioMensualSugerido"]),
                            TotalServiciosMensuales = Convert.ToDecimal(rd["TotalServiciosAdicionalesMensual"]),
                            TotalServiciosAnuales = Convert.ToDecimal(rd["TotalServiciosAdicionalesAnual"]),
                            TotalServiciosPuntuales = Convert.ToDecimal(rd["TotalServiciosAdicionalesPuntual"]),
                            MargenReal = Convert.ToDecimal(rd["MargenReal"]),
                            DiagnosticoPrecio = Convert.ToString(rd["DiagnosticoPrecio"]),
                            Estado = Convert.ToString(rd["Estado"]),
                            UsuarioRegistro = Convert.ToString(rd["NombreUsuarioRegistro"]),
                            FechaRegistro = Convert.ToDateTime(rd["FechaRegistro"])
                        });
                    }
                }
            }
            return lista;
        }

        public Tuple<CotizacionMcSolicitudDto, CotizacionMcResultadoDto> ObtenerCotizacionSnapshot(int idCotizacion)
        {
            if (!TablasInstaladas() || idCotizacion <= 0) return null;

            using (var conn = new SqlConnection(_connectionString))
            {
                conn.Open();
                var sol = new CotizacionMcSolicitudDto { IdCotizacion = idCotizacion };
                var res = new CotizacionMcResultadoDto();

                using (var cmd = new SqlCommand("SELECT * FROM dbo.GTCOTIZACION_MANEJO_CONTABLE WHERE Id = @id;", conn))
                {
                    cmd.Parameters.Add("@id", SqlDbType.Int).Value = idCotizacion;
                    using (var rd = cmd.ExecuteReader())
                    {
                        if (!rd.Read()) return null;

                        sol.IdCliente = rd["IdCliente"] == DBNull.Value ? 0 : Convert.ToInt32(rd["IdCliente"]);
                        sol.EsClienteRegistrado = sol.IdCliente > 0;
                        sol.NombreCliente = Convert.ToString(rd["NombreClienteSnapshot"]);
                        sol.Ruc = rd["RucSnapshot"] == DBNull.Value ? "" : Convert.ToString(rd["RucSnapshot"]);
                        sol.Modalidad = Convert.ToString(rd["Modalidad"]);
                        sol.TipoEmpresa = Convert.ToString(rd["TipoEmpresa"]);
                        sol.EsAgenteRetencion = Convert.ToBoolean(rd["EsAgenteRetencion"]);
                        sol.NumeroEmpleados = Convert.ToInt32(rd["NumeroEmpleados"]);
                        sol.NumeroCuentasBancarias = Convert.ToInt32(rd["NumeroCuentasBancarias"]);
                        sol.NumeroSucursales = Convert.ToInt32(rd["NumeroSucursales"]);
                        sol.PeriodoCotizacion = rd["PeriodoCotizacion"] == DBNull.Value ? "" : Convert.ToString(rd["PeriodoCotizacion"]);
                        sol.Observaciones = rd["Observaciones"] == DBNull.Value ? "" : Convert.ToString(rd["Observaciones"]);
                        sol.MargenPersonalizado = Convert.ToDecimal(rd["MargenObjetivoSnapshot"]);

                        res.Modalidad = sol.Modalidad;
                        res.TipoEmpresa = sol.TipoEmpresa;
                        res.EsAgenteRetencion = sol.EsAgenteRetencion;
                        res.NumeroSucursales = sol.NumeroSucursales;
                        res.TotalMinutos = Convert.ToDecimal(rd["TotalMinutos"]);
                        res.TotalHoras = Convert.ToDecimal(rd["TotalHoras"]);
                        res.CostoHoraLaboral = Convert.ToDecimal(rd["CostoHoraLaboralSnapshot"]);
                        res.CostoHoraFijoVariable = Convert.ToDecimal(rd["CostoHoraFijoVariableSnapshot"]);
                        res.CostoOperativoPorHora = res.CostoHoraLaboral + res.CostoHoraFijoVariable;
                        res.CostoLaboralTotal = Convert.ToDecimal(rd["CostoLaboralTotal"]);
                        res.CostoFijoVariableTotal = Convert.ToDecimal(rd["CostoFijoVariableTotal"]);
                        res.CostoOperativo = Convert.ToDecimal(rd["CostoOperativo"]);
                        res.PorcentajeRecargoBienes = Convert.ToDecimal(rd["PorcentajeRecargoBienesSnapshot"]);
                        res.RecargoBienes = Convert.ToDecimal(rd["RecargoBienes"]);
                        res.PorcentajeRecargoRetencion = Convert.ToDecimal(rd["PorcentajeRecargoRetencionSnapshot"]);
                        res.RecargoRetencion = Convert.ToDecimal(rd["RecargoRetencion"]);
                        res.TotalRecargos = res.RecargoBienes + res.RecargoRetencion;
                        res.MargenObjetivo = Convert.ToDecimal(rd["MargenObjetivoSnapshot"]);
                        res.HonorarioMensualSugerido = Convert.ToDecimal(rd["HonorarioMensualSugerido"]);
                        res.TotalServiciosMensuales = Convert.ToDecimal(rd["TotalServiciosAdicionalesMensual"]);
                        res.TotalServiciosAnuales = Convert.ToDecimal(rd["TotalServiciosAdicionalesAnual"]);
                        res.TotalServiciosPuntuales = Convert.ToDecimal(rd["TotalServiciosAdicionalesPuntual"]);
                        res.TotalMensualConAdicionales = res.HonorarioMensualSugerido + res.TotalServiciosMensuales;
                        res.GananciaEstimada = Convert.ToDecimal(rd["GananciaEstimada"]);
                        res.MargenReal = Convert.ToDecimal(rd["MargenReal"]);
                        res.TarifaImplicitaHora = Convert.ToDecimal(rd["TarifaImplicitaHora"]);
                        res.DiagnosticoPrecio = Convert.ToString(rd["DiagnosticoPrecio"]);

                        if (rd["AlertasResumen"] != DBNull.Value)
                        {
                            string alertas = Convert.ToString(rd["AlertasResumen"]);
                            if (!string.IsNullOrWhiteSpace(alertas))
                                res.Alertas.AddRange(alertas.Split(new[] { " | " }, StringSplitOptions.RemoveEmptyEntries));
                        }
                    }
                }

                using (var cmdOp = new SqlCommand("SELECT * FROM dbo.GTCOTIZACION_MC_DETALLE_OPERACIONES WHERE IdCotizacion = @id ORDER BY Id;", conn))
                {
                    cmdOp.Parameters.Add("@id", SqlDbType.Int).Value = idCotizacion;
                    using (var rd = cmdOp.ExecuteReader())
                    {
                        while (rd.Read())
                        {
                            string cod = Convert.ToString(rd["CodigoOperacion"]);
                            int cant = Convert.ToInt32(rd["CantidadMensual"]);
                            sol.Operaciones.Add(new OperacionCantidadInputDto { CodigoOperacion = cod, CantidadMensual = cant });
                            res.Operaciones.Add(new OperacionCalculadaMcDto
                            {
                                CodigoOperacion = cod,
                                Categoria = Convert.ToString(rd["CategoriaSnapshot"]),
                                Nombre = Convert.ToString(rd["NombreOperacionSnapshot"]),
                                CantidadMensual = cant,
                                TiempoEstandarMin = rd["TiempoEstandarMinSnapshot"] == DBNull.Value ? (decimal?)null : Convert.ToDecimal(rd["TiempoEstandarMinSnapshot"]),
                                TieneEstandarAprobado = Convert.ToBoolean(rd["TieneEstandarAprobadoSnapshot"]),
                                MinutosTotales = Convert.ToDecimal(rd["MinutosTotales"]),
                                HorasTotales = Convert.ToDecimal(rd["HorasTotales"])
                            });
                        }
                    }
                }

                using (var cmdSrv = new SqlCommand("SELECT * FROM dbo.GTCOTIZACION_MC_DETALLE_SERVICIOS WHERE IdCotizacion = @id ORDER BY Id;", conn))
                {
                    cmdSrv.Parameters.Add("@id", SqlDbType.Int).Value = idCotizacion;
                    using (var rd = cmdSrv.ExecuteReader())
                    {
                        while (rd.Read())
                        {
                            string cod = Convert.ToString(rd["CodigoServicio"]);
                            string par = rd["ParametroEntrada"] == DBNull.Value ? "" : Convert.ToString(rd["ParametroEntrada"]);
                            int cant = Convert.ToInt32(rd["Cantidad"]);
                            sol.ServiciosAdicionales.Add(new ServicioAdicionalInputDto
                            {
                                CodigoServicio = cod,
                                Seleccionado = true,
                                ParametroEntrada = par,
                                Cantidad = cant
                            });
                            res.ServiciosAdicionales.Add(new ServicioAdicionalCalculadoDto
                            {
                                CodigoServicio = cod,
                                Nombre = Convert.ToString(rd["NombreServicioSnapshot"]),
                                Periodicidad = Convert.ToString(rd["PeriodicidadSnapshot"]),
                                ParametroEntrada = par,
                                Cantidad = cant,
                                ValorUnitario = Convert.ToDecimal(rd["ValorUnitario"]),
                                ValorTotal = Convert.ToDecimal(rd["ValorTotal"]),
                                Observacion = rd["Observacion"] == DBNull.Value ? "" : Convert.ToString(rd["Observacion"])
                            });
                        }
                    }
                }

                return Tuple.Create(sol, res);
            }
        }

        public CotizacionMcDetalleGuardadoDto ObtenerDetallePorServicioSecONumero(int cotizacionServicioSec, string numCotizacion)
        {
            if (!TablasInstaladas()) return null;
            string num = (numCotizacion ?? string.Empty).Trim();
            int idMcDirecto = cotizacionServicioSec < 0 ? -cotizacionServicioSec : 0;
            if (cotizacionServicioSec == 0 && string.IsNullOrEmpty(num)) return null;

            int idMc = 0;
            string numReal = string.Empty;
            int? secReal = null;
            DateTime fechaReg = DateTime.Now;
            string estado = string.Empty;
            string usuarioReg = string.Empty;

            using (var conn = new SqlConnection(_connectionString))
            {
                conn.Open();
                using (var cmd = new SqlCommand(@"
                    SELECT TOP (1) Id, NumCotizacion, CotizacionServicioSec, FechaRegistro, Estado, NombreUsuarioRegistro
                    FROM dbo.GTCOTIZACION_MANEJO_CONTABLE
                    WHERE (@idMcDirecto > 0 AND Id = @idMcDirecto)
                       OR (@sec > 0 AND CotizacionServicioSec = @sec)
                       OR (@num <> '' AND NumCotizacion = @num)
                    ORDER BY CASE WHEN @idMcDirecto > 0 AND Id = @idMcDirecto THEN 0 WHEN @sec > 0 AND CotizacionServicioSec = @sec THEN 1 ELSE 2 END, Id DESC;", conn))
                {
                    cmd.Parameters.Add("@idMcDirecto", SqlDbType.Int).Value = idMcDirecto;
                    cmd.Parameters.Add("@sec", SqlDbType.Int).Value = cotizacionServicioSec > 0 ? cotizacionServicioSec : 0;
                    cmd.Parameters.Add("@num", SqlDbType.VarChar, 40).Value = num;
                    using (var rd = cmd.ExecuteReader())
                    {
                        if (!rd.Read()) return null;
                        idMc = Convert.ToInt32(rd["Id"]);
                        numReal = Convert.ToString(rd["NumCotizacion"]);
                        secReal = rd["CotizacionServicioSec"] == DBNull.Value ? (int?)null : Convert.ToInt32(rd["CotizacionServicioSec"]);
                        fechaReg = Convert.ToDateTime(rd["FechaRegistro"]);
                        estado = Convert.ToString(rd["Estado"]);
                        usuarioReg = rd["NombreUsuarioRegistro"] == DBNull.Value ? string.Empty : Convert.ToString(rd["NombreUsuarioRegistro"]);
                    }
                }
            }

            var snapshot = ObtenerCotizacionSnapshot(idMc);
            if (snapshot == null) return null;

            return new CotizacionMcDetalleGuardadoDto
            {
                IdCotizacionMc = idMc,
                CotizacionServicioSec = secReal,
                NumCotizacion = numReal,
                FechaRegistro = fechaReg,
                Estado = estado,
                UsuarioRegistro = usuarioReg,
                Solicitud = snapshot.Item1,
                Resultado = snapshot.Item2
            };
        }

        public void VincularClienteACotizacion(int idCotizacionMc, int idCliente, int usuarioId, string usuarioNombre)
        {
            if (!TablasInstaladas() || idCotizacionMc <= 0 || idCliente <= 0)
                return;

            using (var conn = new SqlConnection(_connectionString))
            {
                conn.Open();
                using (var tx = conn.BeginTransaction())
                {
                    string numCot = string.Empty;
                    int? cotServicioSec = null;
                    string modalidad = string.Empty;
                    string tipoEmpresa = string.Empty;
                    decimal totalHoras = 0m;
                    decimal honorario = 0m;
                    int idUsuarioReg = usuarioId;
                    DateTime fechaReg = DateTime.Now;

                    using (var cmd = new SqlCommand(@"
                        SELECT TOP (1) NumCotizacion, CotizacionServicioSec, Modalidad, TipoEmpresa, TotalHoras, HonorarioMensualSugerido, IdUsuarioRegistro, FechaRegistro
                        FROM dbo.GTCOTIZACION_MANEJO_CONTABLE WITH (UPDLOCK, HOLDLOCK)
                        WHERE Id = @id;", conn, tx))
                    {
                        cmd.Parameters.Add("@id", SqlDbType.Int).Value = idCotizacionMc;
                        using (var rd = cmd.ExecuteReader())
                        {
                            if (!rd.Read())
                            {
                                tx.Commit();
                                return;
                            }
                            numCot = Convert.ToString(rd["NumCotizacion"]);
                            cotServicioSec = rd["CotizacionServicioSec"] == DBNull.Value ? (int?)null : Convert.ToInt32(rd["CotizacionServicioSec"]);
                            modalidad = Convert.ToString(rd["Modalidad"]);
                            tipoEmpresa = Convert.ToString(rd["TipoEmpresa"]);
                            totalHoras = Convert.ToDecimal(rd["TotalHoras"]);
                            honorario = Convert.ToDecimal(rd["HonorarioMensualSugerido"]);
                            idUsuarioReg = Convert.ToInt32(rd["IdUsuarioRegistro"]);
                            fechaReg = Convert.ToDateTime(rd["FechaRegistro"]);
                        }
                    }

                    if (!cotServicioSec.HasValue || cotServicioSec.Value <= 0)
                    {
                        int idServicioContabilidad = 0;
                        using (var srvCmd = new SqlCommand("SELECT TOP (1) idServicio FROM dbo.GTSERVICIOS WHERE idServicio = 88 OR UPPER(descripcion) = 'CONTABILIDAD' ORDER BY CASE WHEN idServicio = 88 THEN 0 ELSE 1 END;", conn, tx))
                        {
                            object v = srvCmd.ExecuteScalar();
                            if (v != null && v != DBNull.Value) idServicioContabilidad = Convert.ToInt32(v);
                        }
                        if (idServicioContabilidad > 0)
                        {
                            string detalle = string.Format(
                                CultureInfo.InvariantCulture,
                                "Manejo Contable ({0}) | {1} | {2:0.00} h/mes | Honorario: ${3:0.00}",
                                modalidad, tipoEmpresa, totalHoras, honorario);
                            using (var ins = new SqlCommand(@"
                                INSERT INTO dbo.GTCLIENTESSERVICIOS
                                (
                                    idCliente, idServicio, NumCotizacion, fechaRegistro, Detalle,
                                    valor, iva, total, estado, estadoEliminado, estadoAprobado, idUser, idVendedor1, cantidad, lineaServicio
                                )
                                OUTPUT INSERTED.sec
                                VALUES
                                (
                                    @idCliente, @idServicio, @numCot, @fechaReg, @detalle,
                                    @valor, 0, @total, 'COTIZACION', 'NO', 'REGISTRADA', @idUser, @idUser, 1, 'CONTABLE'
                                );", conn, tx))
                            {
                                ins.Parameters.Add("@idCliente", SqlDbType.Int).Value = idCliente;
                                ins.Parameters.Add("@idServicio", SqlDbType.Int).Value = idServicioContabilidad;
                                ins.Parameters.Add("@numCot", SqlDbType.VarChar, 50).Value = numCot;
                                ins.Parameters.Add("@fechaReg", SqlDbType.DateTime2).Value = fechaReg;
                                ins.Parameters.Add("@detalle", SqlDbType.NVarChar, 500).Value = detalle;
                                ins.Parameters.Add("@valor", SqlDbType.Decimal).Value = honorario;
                                ins.Parameters.Add("@total", SqlDbType.Decimal).Value = honorario;
                                ins.Parameters.Add("@idUser", SqlDbType.Int).Value = idUsuarioReg;
                                cotServicioSec = Convert.ToInt32(ins.ExecuteScalar());
                            }
                        }
                    }
                    else
                    {
                        using (var updServ = new SqlCommand(@"
                            UPDATE dbo.GTCLIENTESSERVICIOS
                            SET idCliente = @idCliente
                            WHERE sec = @sec AND (idCliente IS NULL OR idCliente <= 0);", conn, tx))
                        {
                            updServ.Parameters.Add("@idCliente", SqlDbType.Int).Value = idCliente;
                            updServ.Parameters.Add("@sec", SqlDbType.Int).Value = cotServicioSec.Value;
                            updServ.ExecuteNonQuery();
                        }
                    }

                    using (var updMc = new SqlCommand(@"
                        UPDATE dbo.GTCOTIZACION_MANEJO_CONTABLE
                        SET IdCliente = @idCliente,
                            EsClienteRegistrado = 1,
                            CotizacionServicioSec = ISNULL(CotizacionServicioSec, @sec),
                            FechaModificacion = SYSDATETIME()
                        WHERE Id = @id;", conn, tx))
                    {
                        updMc.Parameters.Add("@idCliente", SqlDbType.Int).Value = idCliente;
                        updMc.Parameters.Add("@sec", SqlDbType.Int).Value = (object)cotServicioSec ?? DBNull.Value;
                        updMc.Parameters.Add("@id", SqlDbType.Int).Value = idCotizacionMc;
                        updMc.ExecuteNonQuery();
                    }

                    RegistrarHistorial(conn, tx, "COTIZACION", idCotizacionMc, "VINCULACION_CLIENTE",
                        string.Format(CultureInfo.InvariantCulture, "Cliente maestro #{0} vinculado a cotización {1}.", idCliente, numCot),
                        usuarioId, usuarioNombre);

                    tx.Commit();
                }
            }
        }

        private static string GenerarNumeroCotizacion(SqlConnection conn, SqlTransaction tx)
        {
            string prefijo = "MC-" + DateTime.Now.ToString("yyyy", CultureInfo.InvariantCulture) + "-";
            using (var cmd = new SqlCommand("SELECT ISNULL(MAX(Id), 0) + 1 FROM dbo.GTCOTIZACION_MANEJO_CONTABLE WITH (UPDLOCK, HOLDLOCK);", conn, tx))
            {
                int siguiente = Convert.ToInt32(cmd.ExecuteScalar());
                return prefijo + siguiente.ToString("D4", CultureInfo.InvariantCulture);
            }
        }

        public static string NormalizarClaveIdempotencia(string clave)
        {
            if (string.IsNullOrWhiteSpace(clave)) return string.Empty;
            var sb = new System.Text.StringBuilder();
            foreach (char ch in clave.Trim())
            {
                if (char.IsLetterOrDigit(ch) || ch == '-' || ch == '_')
                    sb.Append(ch);
            }
            string limpia = sb.ToString();
            return limpia.Length > 64 ? limpia.Substring(0, 64) : limpia;
        }

        private static CotizacionMcHistoricoDto BuscarCotizacionPorIdOIdempotencia(
            SqlConnection conn,
            SqlTransaction tx,
            int idCotizacion,
            string claveIdempotencia)
        {
            if (idCotizacion <= 0 && string.IsNullOrEmpty(claveIdempotencia))
                return null;

            string marcador = string.IsNullOrEmpty(claveIdempotencia) ? string.Empty : "%[IDEMP:" + claveIdempotencia + "]%";

            using (var cmd = new SqlCommand(@"
                SELECT TOP (1)
                    c.Id, c.NumCotizacion, c.CotizacionServicioSec, c.IdCliente, c.EsClienteRegistrado,
                    c.NombreClienteSnapshot, c.RucSnapshot, c.Modalidad, c.TipoEmpresa, c.EsAgenteRetencion,
                    c.TotalHoras, c.HonorarioMensualSugerido,
                    c.TotalServiciosAdicionalesMensual, c.TotalServiciosAdicionalesAnual, c.TotalServiciosAdicionalesPuntual,
                    c.MargenReal, c.DiagnosticoPrecio, c.Estado, c.NombreUsuarioRegistro, c.FechaRegistro
                FROM dbo.GTCOTIZACION_MANEJO_CONTABLE c WITH (UPDLOCK, HOLDLOCK)
                WHERE (@idCot > 0 AND c.Id = @idCot)
                   OR (
                        @marcador <> ''
                        AND EXISTS (
                            SELECT 1
                            FROM dbo.GTCOTIZACION_MC_HISTORIAL h WITH (UPDLOCK, HOLDLOCK)
                            WHERE h.Entidad = 'COTIZACION'
                              AND h.Accion = 'CREACION'
                              AND h.EntidadId = c.Id
                              AND h.DetalleCambio LIKE @marcador
                        )
                   )
                ORDER BY c.Id DESC;", conn, tx))
            {
                cmd.Parameters.Add("@idCot", SqlDbType.Int).Value = idCotizacion;
                cmd.Parameters.Add("@marcador", SqlDbType.NVarChar, 120).Value = marcador;

                using (var rd = cmd.ExecuteReader())
                {
                    if (!rd.Read()) return null;
                    return new CotizacionMcHistoricoDto
                    {
                        Id = Convert.ToInt32(rd["Id"]),
                        NumCotizacion = Convert.ToString(rd["NumCotizacion"]),
                        CotizacionServicioSec = rd["CotizacionServicioSec"] == DBNull.Value ? (int?)null : Convert.ToInt32(rd["CotizacionServicioSec"]),
                        IdCliente = rd["IdCliente"] == DBNull.Value ? (int?)null : Convert.ToInt32(rd["IdCliente"]),
                        EsClienteRegistrado = Convert.ToBoolean(rd["EsClienteRegistrado"]),
                        NombreCliente = Convert.ToString(rd["NombreClienteSnapshot"]),
                        Ruc = rd["RucSnapshot"] == DBNull.Value ? "" : Convert.ToString(rd["RucSnapshot"]),
                        Modalidad = Convert.ToString(rd["Modalidad"]),
                        TipoEmpresa = Convert.ToString(rd["TipoEmpresa"]),
                        EsAgenteRetencion = Convert.ToBoolean(rd["EsAgenteRetencion"]),
                        TotalHoras = Convert.ToDecimal(rd["TotalHoras"]),
                        HonorarioMensualSugerido = Convert.ToDecimal(rd["HonorarioMensualSugerido"]),
                        TotalServiciosMensuales = Convert.ToDecimal(rd["TotalServiciosAdicionalesMensual"]),
                        TotalServiciosAnuales = Convert.ToDecimal(rd["TotalServiciosAdicionalesAnual"]),
                        TotalServiciosPuntuales = Convert.ToDecimal(rd["TotalServiciosAdicionalesPuntual"]),
                        MargenReal = Convert.ToDecimal(rd["MargenReal"]),
                        DiagnosticoPrecio = Convert.ToString(rd["DiagnosticoPrecio"]),
                        Estado = Convert.ToString(rd["Estado"]),
                        UsuarioRegistro = Convert.ToString(rd["NombreUsuarioRegistro"]),
                        FechaRegistro = Convert.ToDateTime(rd["FechaRegistro"])
                    };
                }
            }
        }

        private static int? InsertarResumenEnRepositorio(
            SqlConnection conn,
            SqlTransaction tx,
            string numCot,
            CotizacionMcSolicitudDto solicitud,
            CotizacionMcResultadoDto res,
            int usuarioId)
        {
            // Buscar servicio base CONTABILIDAD en GTSERVICIOS (88) para compatibilidad con RepositorioCotizaciones
            int idServicioContabilidad = 0;
            using (var srvCmd = new SqlCommand("SELECT TOP (1) idServicio FROM dbo.GTSERVICIOS WHERE idServicio = 88 OR UPPER(descripcion) = 'CONTABILIDAD' ORDER BY CASE WHEN idServicio = 88 THEN 0 ELSE 1 END;", conn, tx))
            {
                object v = srvCmd.ExecuteScalar();
                if (v != null && v != DBNull.Value) idServicioContabilidad = Convert.ToInt32(v);
            }
            if (idServicioContabilidad <= 0) return null;

            string detalle = string.Format(
                CultureInfo.InvariantCulture,
                "Manejo Contable ({0}) | {1} | {2:0.00} h/mes | Honorario: ${3:0.00}",
                res.Modalidad, res.TipoEmpresa, res.TotalHoras, res.HonorarioMensualSugerido);

            using (var ins = new SqlCommand(@"
                INSERT INTO dbo.GTCLIENTESSERVICIOS
                (
                    idCliente, idServicio, NumCotizacion, fechaRegistro, Detalle,
                    valor, iva, total, estado, estadoEliminado, estadoAprobado, idUser, idVendedor1, cantidad, lineaServicio
                )
                OUTPUT INSERTED.sec
                VALUES
                (
                    @idCliente, @idServicio, @numCot, SYSDATETIME(), @detalle,
                    @valor, 0, @total, 'COTIZACION', 'NO', 'REGISTRADA', @idUser, @idUser, 1, 'CONTABLE'
                );", conn, tx))
            {
                ins.Parameters.Add("@idCliente", SqlDbType.Int).Value = solicitud.IdCliente > 0 ? (object)solicitud.IdCliente : DBNull.Value;
                ins.Parameters.Add("@idServicio", SqlDbType.Int).Value = idServicioContabilidad;
                ins.Parameters.Add("@numCot", SqlDbType.VarChar, 50).Value = numCot;
                ins.Parameters.Add("@detalle", SqlDbType.NVarChar, 500).Value = detalle;
                ins.Parameters.Add("@valor", SqlDbType.Decimal).Value = res.HonorarioMensualSugerido;
                ins.Parameters.Add("@total", SqlDbType.Decimal).Value = res.HonorarioMensualSugerido;
                ins.Parameters.Add("@idUser", SqlDbType.Int).Value = usuarioId;
                return Convert.ToInt32(ins.ExecuteScalar());
            }
        }

        private static void RegistrarHistorial(
            SqlConnection conn,
            SqlTransaction tx,
            string entidad,
            int entidadId,
            string accion,
            string detalle,
            int usuarioId,
            string usuarioNombre)
        {
            using (var cmd = new SqlCommand(@"
                INSERT INTO dbo.GTCOTIZACION_MC_HISTORIAL (Entidad, EntidadId, Accion, DetalleCambio, UsuarioId, UsuarioNombre)
                VALUES (@e, @eid, @a, @d, @u, @un);", conn, tx))
            {
                cmd.Parameters.Add("@e", SqlDbType.VarChar, 40).Value = entidad;
                cmd.Parameters.Add("@eid", SqlDbType.Int).Value = entidadId;
                cmd.Parameters.Add("@a", SqlDbType.VarChar, 40).Value = accion;
                cmd.Parameters.Add("@d", SqlDbType.NVarChar, 1000).Value = detalle;
                cmd.Parameters.Add("@u", SqlDbType.Int).Value = usuarioId;
                cmd.Parameters.Add("@un", SqlDbType.NVarChar, 150).Value = usuarioNombre ?? string.Empty;
                cmd.ExecuteNonQuery();
            }
        }

        public static List<ParametroMcDto> ParametrosRespaldoExcel()
        {
            return new List<ParametroMcDto>
            {
                new ParametroMcDto { Codigo = "SUELDO_BASE_COLABORADOR", Nombre = "Sueldo base colaborador referencia", ValorDecimal = 600m, Unidad = "USD", Grupo = "COSTO_LABORAL" },
                new ParametroMcDto { Codigo = "APORTE_PATRONAL_PCT", Nombre = "Aporte patronal IESS", ValorDecimal = 0.1215m, Unidad = "PCT", Grupo = "COSTO_LABORAL" },
                new ParametroMcDto { Codigo = "DECIMO_TERCERO_MES", Nombre = "Décimo tercero mensual", ValorDecimal = 50m, Unidad = "USD", Grupo = "COSTO_LABORAL" },
                new ParametroMcDto { Codigo = "DECIMO_CUARTO_MES", Nombre = "Décimo cuarto mensual", ValorDecimal = 40.17m, Unidad = "USD", Grupo = "COSTO_LABORAL" },
                new ParametroMcDto { Codigo = "VACACIONES_MES", Nombre = "Vacaciones mensuales", ValorDecimal = 25m, Unidad = "USD", Grupo = "COSTO_LABORAL" },
                new ParametroMcDto { Codigo = "FONDOS_RESERVA_PCT", Nombre = "Fondos de reserva", ValorDecimal = 0.0833m, Unidad = "PCT", Grupo = "COSTO_LABORAL" },
                new ParametroMcDto { Codigo = "HORAS_MES_BASE", Nombre = "Horas mensuales base divisor", ValorDecimal = 240m, Unidad = "HORAS", Grupo = "COSTO_LABORAL" },
                new ParametroMcDto { Codigo = "COSTOS_FIJOS_VARIABLES_MES", Nombre = "Costos fijos y variables mensuales", ValorDecimal = 2500m, Unidad = "USD", Grupo = "COSTO_FIJO" },
                new ParametroMcDto { Codigo = "MARGEN_OBJETIVO_PCT", Nombre = "Margen esperado sobre honorario", ValorDecimal = 0.30m, Unidad = "PCT", Grupo = "RENTABILIDAD" },
                new ParametroMcDto { Codigo = "RECARGO_BIENES_PCT", Nombre = "Recargo por tipo de empresa Bienes", ValorDecimal = 0.20m, Unidad = "PCT", Grupo = "RECARGOS" },
                new ParametroMcDto { Codigo = "RECARGO_AGENTE_RETENCION_PCT", Nombre = "Recargo por Agente de Retención", ValorDecimal = 0.10m, Unidad = "PCT", Grupo = "RECARGOS" }
            };
        }

        public static List<OperacionMcDto> OperacionesRespaldoExcel()
        {
            return new List<OperacionMcDto>
            {
                new OperacionMcDto { Codigo = "INT_VTA_EMISION_FACT", Modalidad = "INTEGRAL", Categoria = "VENTAS", Nombre = "Emisión de facturas de venta", TiempoEstandarMin = 3.0m, TieneEstandarAprobado = true, Orden = 10 },
                new OperacionMcDto { Codigo = "INT_VTA_REGISTRO_COBROS", Modalidad = "INTEGRAL", Categoria = "VENTAS", Nombre = "Registro de cobros de clientes", TiempoEstandarMin = 2.0m, TieneEstandarAprobado = true, EsAutomatica = true, CodigoOrigen = "INT_VTA_EMISION_FACT", Orden = 20 },
                new OperacionMcDto { Codigo = "INT_COM_INGRESO_FACT", Modalidad = "INTEGRAL", Categoria = "COMPRAS", Nombre = "Ingreso de facturas de compra", TiempoEstandarMin = 3.0m, TieneEstandarAprobado = true, Orden = 30 },
                new OperacionMcDto { Codigo = "INT_COM_REGISTRO_PAGOS", Modalidad = "INTEGRAL", Categoria = "COMPRAS", Nombre = "Registro de pagos", TiempoEstandarMin = 5.0m, TieneEstandarAprobado = true, EsAutomatica = true, CodigoOrigen = "INT_COM_INGRESO_FACT", Orden = 40 },
                new OperacionMcDto { Codigo = "INT_COM_LIQ_EXTERIOR", Modalidad = "INTEGRAL", Categoria = "COMPRAS", Nombre = "Elaboración Liquidación de compras exterior", TiempoEstandarMin = 5.0m, TieneEstandarAprobado = true, Orden = 50 },
                new OperacionMcDto { Codigo = "INT_RET_INGRESO", Modalidad = "INTEGRAL", Categoria = "RETENCIONES", Nombre = "Ingreso de retenciones", TiempoEstandarMin = 2.0m, TieneEstandarAprobado = true, Orden = 60 },
                new OperacionMcDto { Codigo = "INT_RET_EMISION", Modalidad = "INTEGRAL", Categoria = "RETENCIONES", Nombre = "Emisión de retenciones", TiempoEstandarMin = 4.0m, TieneEstandarAprobado = true, Orden = 70 },
                new OperacionMcDto { Codigo = "INT_CTL_CONC_BANCARIA", Modalidad = "INTEGRAL", Categoria = "CONCILIACIÓN BANCARIA", Nombre = "Conciliación de movimiento bancario", TiempoEstandarMin = 60.0m, TieneEstandarAprobado = true, PendienteAprobacion = true, Orden = 80 },
                new OperacionMcDto { Codigo = "INT_CTL_CONC_TARJETAS", Modalidad = "INTEGRAL", Categoria = "CONCILIACIÓN BANCARIA TARJETA", Nombre = "Conciliación tarjeta de crédito", TiempoEstandarMin = 60.0m, TieneEstandarAprobado = true, PendienteAprobacion = true, Orden = 90 },
                new OperacionMcDto { Codigo = "INT_CTL_PROCESO_NOMINA", Modalidad = "INTEGRAL", Categoria = "NÓMINA", Nombre = "Proceso de nómina por empleado", TiempoEstandarMin = 60.0m, TieneEstandarAprobado = true, PendienteAprobacion = true, Orden = 100 },
                new OperacionMcDto { Codigo = "INT_TRI_DECLARACIONES", Modalidad = "INTEGRAL", Categoria = "DECLARACIONES TRIBUTARIAS", Nombre = "Elaboración de declaración tributaria", TiempoEstandarMin = 60.0m, TieneEstandarAprobado = true, PendienteAprobacion = true, Orden = 110 },
                new OperacionMcDto { Codigo = "INT_GES_REUNION_MENSUAL", Modalidad = "INTEGRAL", Categoria = "REUNION MENSUAL", Nombre = "Reunión mensual", TiempoEstandarMin = 60.0m, TieneEstandarAprobado = true, PendienteAprobacion = true, Orden = 120 },
                new OperacionMcDto { Codigo = "INT_CTL_ELAB_BALANCES", Modalidad = "INTEGRAL", Categoria = "GENERACION DE BALANCES", Nombre = "Elaboracion de balances", TiempoEstandarMin = 60.0m, TieneEstandarAprobado = true, PendienteAprobacion = true, Orden = 130 },
                new OperacionMcDto { Codigo = "INT_CTL_LIQ_VIAJES", Modalidad = "INTEGRAL", Categoria = "LIQUIDACION DE VIAJES", Nombre = "Ingreso de comprobantes", TiempoEstandarMin = 60.0m, TieneEstandarAprobado = true, Orden = 140 },
                new OperacionMcDto { Codigo = "INT_CTL_ORDENES_PAGO", Modalidad = "INTEGRAL", Categoria = "PAGOS Cash Management Produbanco", Nombre = "Ingreso de ordenes de pago", TiempoEstandarMin = 3.0m, TieneEstandarAprobado = true, PendienteAprobacion = true, Orden = 150 },
                new OperacionMcDto { Codigo = "INT_CTL_DEPRECIACION_AF", Modalidad = "INTEGRAL", Categoria = "ACTIVOS FIJOS", Nombre = "Control de la depreciación", TiempoEstandarMin = 4.0m, TieneEstandarAprobado = true, Orden = 160 },
                new OperacionMcDto { Codigo = "INT_CTL_CAJA_CHICA", Modalidad = "INTEGRAL", Categoria = "CAJA CHICA", Nombre = "Registro contable caja Chica", TiempoEstandarMin = 30.0m, TieneEstandarAprobado = true, Orden = 170 },

                new OperacionMcDto { Codigo = "SUP_VTA_REVISION_FACT", Modalidad = "SUPERVISION", Categoria = "VENTAS", Nombre = "Revisión de Facturas de venta", TiempoEstandarMin = 2.0m, TieneEstandarAprobado = true, Orden = 10 },
                new OperacionMcDto { Codigo = "SUP_COM_REVISION_FACT", Modalidad = "SUPERVISION", Categoria = "COMPRAS", Nombre = "Revisión de facturas de compra", TiempoEstandarMin = 2.0m, TieneEstandarAprobado = true, Orden = 20 },
                new OperacionMcDto { Codigo = "SUP_RET_REVISION", Modalidad = "SUPERVISION", Categoria = "RETENCIONES", Nombre = "Revisión de las retenciones", TiempoEstandarMin = 2.0m, TieneEstandarAprobado = true, EsAutomatica = true, CodigoOrigen = "SUP_COM_REVISION_FACT", Orden = 30 },
                new OperacionMcDto { Codigo = "SUP_CTL_CONC_BANCARIA", Modalidad = "SUPERVISION", Categoria = "CONCILIACIÓN BANCARIA", Nombre = "Conciliación de movimiento bancario", TiempoEstandarMin = 60.0m, TieneEstandarAprobado = true, PendienteAprobacion = true, Orden = 40 },
                new OperacionMcDto { Codigo = "SUP_CTL_CONC_TARJETAS", Modalidad = "SUPERVISION", Categoria = "CONCILIACIÓN BANCARIA TARJETA", Nombre = "Conciliación tarjeta de crédito", TiempoEstandarMin = 60.0m, TieneEstandarAprobado = true, PendienteAprobacion = true, Orden = 50 },
                new OperacionMcDto { Codigo = "SUP_CTL_PROCESO_NOMINA", Modalidad = "SUPERVISION", Categoria = "NÓMINA", Nombre = "Proceso de nómina por empleado", TiempoEstandarMin = 60.0m, TieneEstandarAprobado = true, PendienteAprobacion = true, Orden = 60 },
                new OperacionMcDto { Codigo = "SUP_TRI_DECLARACIONES", Modalidad = "SUPERVISION", Categoria = "DECLARACIONES TRIBUTARIAS", Nombre = "Elaboración de declaración tributaria", TiempoEstandarMin = 60.0m, TieneEstandarAprobado = true, PendienteAprobacion = true, Orden = 70 },
                new OperacionMcDto { Codigo = "SUP_GES_REUNION_MENSUAL", Modalidad = "SUPERVISION", Categoria = "REUNION MENSUAL", Nombre = "Reunión mensual", TiempoEstandarMin = 60.0m, TieneEstandarAprobado = true, PendienteAprobacion = true, Orden = 80 },
                new OperacionMcDto { Codigo = "SUP_CTL_ELAB_BALANCES", Modalidad = "SUPERVISION", Categoria = "GENERACION DE BALANCES", Nombre = "Elaboracion de balances", TiempoEstandarMin = 60.0m, TieneEstandarAprobado = true, PendienteAprobacion = true, Orden = 90 },
                new OperacionMcDto { Codigo = "SUP_CTL_LIQ_VIAJES", Modalidad = "SUPERVISION", Categoria = "LIQUIDACION DE VIAJES", Nombre = "Ingreso de comprobantes", TiempoEstandarMin = 60.0m, TieneEstandarAprobado = true, PendienteAprobacion = true, Orden = 100 },
                new OperacionMcDto { Codigo = "SUP_CTL_ORDENES_PAGO", Modalidad = "SUPERVISION", Categoria = "PAGOS Cash Management Produbanco", Nombre = "Ingreso de ordenes de pago", TiempoEstandarMin = 3.0m, TieneEstandarAprobado = true, PendienteAprobacion = true, Orden = 110 },
                new OperacionMcDto { Codigo = "SUP_CTL_DEPRECIACION_AF", Modalidad = "SUPERVISION", Categoria = "ACTIVOS FIJOS", Nombre = "Control de la depreciación", TiempoEstandarMin = 4.0m, TieneEstandarAprobado = true, Orden = 120 },
                new OperacionMcDto { Codigo = "SUP_CTL_CAJA_CHICA", Modalidad = "SUPERVISION", Categoria = "CAJA CHICA", Nombre = "Registro contable caja Chica", TiempoEstandarMin = 30.0m, TieneEstandarAprobado = true, Orden = 130 }
            };
        }

        public static List<ServicioAdicionalMcDto> ServiciosAdicionalesRespaldoExcel()
        {
            return new List<ServicioAdicionalMcDto>
            {
                new ServicioAdicionalMcDto { Codigo = "SRV_ATS", Nombre = "Anexo Transaccional Simplificado (ATS)", Periodicidad = "MENSUAL", TipoCalculo = "FORMULA_ATS", TarifaBase = 20m, Orden = 10, Observacion = "<=10 mov: $20 | >10: ((mov-10)*0.8)+20" },
                new ServicioAdicionalMcDto { Codigo = "SRV_RET_FUENTE", Nombre = "Declaración de retenciones en la fuente", Periodicidad = "MENSUAL", TipoCalculo = "FORMULA_RETENCION", TarifaBase = 20m, Orden = 20, Observacion = "0 o <10: $20 | >=10: mov*0.5" },
                new ServicioAdicionalMcDto { Codigo = "SRV_REBEFICS", Nombre = "REBEFICS (Beneficiarios Finales)", Periodicidad = "ANUAL", TipoCalculo = "RANGO_SOCIOS_REBEFICS", TarifaBase = 30m, Orden = 30, Observacion = "Por rango de socios/accionistas" },
                new ServicioAdicionalMcDto { Codigo = "SRV_ADI_DIVIDENDOS", Nombre = "Anexo de Dividendos, Utilidades o Beneficios (ADI)", Periodicidad = "MENSUAL", TipoCalculo = "RANGO_SOCIOS_ADI", TarifaBase = 20m, Orden = 40, Observacion = "Excel clasifica como Mensual; validar periodicidad con Contabilidad" },
                new ServicioAdicionalMcDto { Codigo = "SRV_CIERRE_ANIO", Nombre = "Cierre de año contable", Periodicidad = "PUNTUAL", TipoCalculo = "CIERRE_ANIO", TarifaBase = 150m, Orden = 50, Observacion = "En cero $150 | Con movimiento $200 o tarifa mensual si >$200" },
                new ServicioAdicionalMcDto { Codigo = "SRV_MUNICIPIO_QUITO", Nombre = "Municipio de Quito (Patente y 1.5 x mil)", Periodicidad = "ANUAL", TipoCalculo = "FIJO", TarifaBase = 50m, Orden = 60, Observacion = "$50.00 por cada año" }
            };
        }
    }
}
