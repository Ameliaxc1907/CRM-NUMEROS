using System;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;

namespace AspxMvc.Clases
{
    /// <summary>
    /// Servicio de negocio para la gestion integral de beneficios por referidos (5% sobre venta antes de IVA,
    /// vigencia anual, eleccion de modalidad Descuento vs Credito/Saldo y control de consumos).
    /// </summary>
    public static class ReferidosBeneficiosService
    {
        public const decimal PorcentajeBeneficioDefecto = 5.00m;
        public const string ModalidadDescuento = "DESCUENTO";
        public const string ModalidadCreditoSaldo = "CREDITO_SALDO";
        public const string EstadoPendienteAcreditacion = "PENDIENTE_ACREDITACION";

        public static bool TieneSoporteBeneficioExterno()
        {
            using (var cn = new SqlConnection(CadenaConexion))
            using (var cmd = new SqlCommand(
                "SELECT CASE WHEN COL_LENGTH('dbo.GTReferidoBeneficio','ReferenteExternoId') IS NOT NULL AND COL_LENGTH('dbo.GTReferidoBeneficio','TipoReferente') IS NOT NULL THEN 1 ELSE 0 END", cn))
            {
                cn.Open();
                return Convert.ToInt32(cmd.ExecuteScalar()) == 1;
            }
        }

        /// <summary>
        /// Valida si un tipo de referente es elegible para el beneficio economico del 5%.
        /// CLIENTE: elegible (DESCUENTO / CREDITO_SALDO).
        /// EXTERNO: elegible solo como beneficio potencial (PENDIENTE_ACREDITACION).
        /// ASESOR:  NO elegible automaticamente (no mezclar con comisiones).
        /// </summary>
        public static bool EsTipoReferenteElegibleBeneficio(string tipoReferente, out string motivo)
        {
            string t = (tipoReferente ?? string.Empty).Trim().ToUpperInvariant();
            if (t == "CLIENTE" || t == "EXTERNO") { motivo = string.Empty; return true; }
            if (t == "ASESOR")
            {
                motivo = "Los asesores pueden registrarse como referentes, pero no generan automáticamente el beneficio económico del 5%.";
                return false;
            }
            motivo = "Tipo de referente no válido para generar beneficio económico.";
            return false;
        }

        private static string CadenaConexion
        {
            get { return ConfigurationManager.ConnectionStrings["DB_9AE444_facturacionAvConnectionString"].ConnectionString; }
        }

        public static bool EstructuraDisponible()
        {
            using (var cn = new SqlConnection(CadenaConexion))
            using (var cmd = new SqlCommand(
                "SELECT CASE WHEN OBJECT_ID('dbo.GTReferidoBeneficio','U') IS NOT NULL AND OBJECT_ID('dbo.GTReferidoBeneficioConsumo','U') IS NOT NULL THEN 1 ELSE 0 END", cn))
            {
                cn.Open();
                return Convert.ToInt32(cmd.ExecuteScalar()) == 1;
            }
        }

        public static int SincronizarCaducados()
        {
            if (!EstructuraDisponible()) return 0;
            using (var cn = new SqlConnection(CadenaConexion))
            using (var cmd = new SqlCommand(@"
                UPDATE dbo.GTReferidoBeneficio
                SET Estado = 'CADUCADO', FechaActualizacion = GETDATE()
                WHERE Estado IN ('PENDIENTE_ELECCION', 'VIGENTE')
                  AND FechaVencimiento < CAST(GETDATE() AS date);", cn))
            {
                cn.Open();
                return cmd.ExecuteNonQuery();
            }
        }

        public static DataTable ConsultarBeneficios(int? clienteId, string estadoFiltro)
        {
            var dt = new DataTable();
            if (!EstructuraDisponible()) return dt;

            SincronizarCaducados();
            using (var cn = new SqlConnection(CadenaConexion))
            using (var cmd = new SqlCommand(@"
                SELECT b.Id, b.ClienteReferenteId, refe.nombreRazonSocial AS ClienteReferente,
                       b.ClienteReferidoId, refd.nombreRazonSocial AS ClienteReferido,
                       b.VentaOrigenId, v.proceso AS ProcesoOrigen, s.descripcion AS ServicioOrigen,
                       b.FechaGeneracion, b.BaseSinIva, b.PorcentajeAplicado, b.MontoGenerado,
                       b.FechaVencimiento, b.ModalidadElegida, b.MontoConsumido, b.SaldoDisponible,
                       b.Estado, b.Observacion, b.MotivoAnulacion, b.FechaRegistro
                FROM dbo.GTReferidoBeneficio b
                INNER JOIN dbo.CLIENTES refe ON refe.codCliente = b.ClienteReferenteId
                INNER JOIN dbo.CLIENTES refd ON refd.codCliente = b.ClienteReferidoId
                INNER JOIN dbo.GTCLIENTESSERVICIOS v ON v.sec = b.VentaOrigenId
                LEFT JOIN dbo.GTSERVICIOS s ON s.idServicio = v.idServicio
                WHERE (@clienteId IS NULL OR b.ClienteReferenteId = @clienteId OR b.ClienteReferidoId = @clienteId)
                  AND (@estado = '' OR b.Estado = @estado)
                ORDER BY b.FechaGeneracion DESC, b.Id DESC;", cn))
            {
                cmd.Parameters.Add("@clienteId", SqlDbType.Int).Value = (object)clienteId ?? DBNull.Value;
                cmd.Parameters.Add("@estado", SqlDbType.VarChar, 25).Value = (estadoFiltro ?? string.Empty).Trim().ToUpperInvariant();
                using (var da = new SqlDataAdapter(cmd))
                {
                    da.Fill(dt);
                }
            }
            return dt;
        }

        public static DataTable ConsultarConsumos(int? clienteId, int? beneficioId)
        {
            var dt = new DataTable();
            if (!EstructuraDisponible()) return dt;

            using (var cn = new SqlConnection(CadenaConexion))
            using (var cmd = new SqlCommand(@"
                SELECT c.Id, c.BeneficioId, b.ClienteReferenteId, refe.nombreRazonSocial AS ClienteReferente,
                       c.VentaAplicadaId, va.proceso AS ProcesoAplicado,
                       c.ServicioId, ISNULL(s.descripcion, 'N/A') AS ServicioAplicado,
                       c.ModalidadAplicada, c.MontoAplicado, c.FechaAplicacion,
                       ISNULL(u.usu_nombre, 'Sistema') AS UsuarioNombre, c.Observacion, c.Estado
                FROM dbo.GTReferidoBeneficioConsumo c
                INNER JOIN dbo.GTReferidoBeneficio b ON b.Id = c.BeneficioId
                INNER JOIN dbo.CLIENTES refe ON refe.codCliente = b.ClienteReferenteId
                LEFT JOIN dbo.GTCLIENTESSERVICIOS va ON va.sec = c.VentaAplicadaId
                LEFT JOIN dbo.GTSERVICIOS s ON s.idServicio = c.ServicioId
                LEFT JOIN dbo.Usuario u ON u.usu_secuencial = c.UsuarioId
                WHERE (@clienteId IS NULL OR b.ClienteReferenteId = @clienteId)
                  AND (@beneficioId IS NULL OR c.BeneficioId = @beneficioId)
                ORDER BY c.FechaAplicacion DESC, c.Id DESC;", cn))
            {
                cmd.Parameters.Add("@clienteId", SqlDbType.Int).Value = (object)clienteId ?? DBNull.Value;
                cmd.Parameters.Add("@beneficioId", SqlDbType.Int).Value = (object)beneficioId ?? DBNull.Value;
                using (var da = new SqlDataAdapter(cmd))
                {
                    da.Fill(dt);
                }
            }
            return dt;
        }

        public static DataTable ListarVentasElegibles(int clienteReferidoId)
        {
            var dt = new DataTable();
            using (var cn = new SqlConnection(CadenaConexion))
            using (var cmd = new SqlCommand(@"
                SELECT v.sec AS VentaId, v.proceso, ISNULL(s.descripcion, 'Servicio') AS Servicio,
                       v.FechaVenta, ISNULL(v.valor, 0) AS BaseSinIva,
                       ROUND(ISNULL(v.valor, 0) * 0.05, 2) AS BeneficioEstimado,
                       v.total, v.EstadoPago
                FROM dbo.GTCLIENTESSERVICIOS v
                LEFT JOIN dbo.GTSERVICIOS s ON s.idServicio = v.idServicio
                WHERE v.idCliente = @clienteId
                  AND UPPER(LTRIM(RTRIM(ISNULL(v.estado,'')))) = 'PROCESADO'
                  AND ISNULL(v.estadoEliminado, 'NO') <> 'SI'
                  AND UPPER(LTRIM(RTRIM(ISNULL(v.EstadoPago,'')))) IN ('PAGADA', 'PAGADO')
                  AND ISNULL(v.valor, 0) > 0
                  AND NOT EXISTS (
                      SELECT 1 FROM dbo.BajaServicioSolicitud b
                      WHERE b.VentaId = v.sec AND b.Estado = 'EJECUTADA'
                  )
                  AND (OBJECT_ID('dbo.GTReferidoBeneficio','U') IS NULL OR NOT EXISTS (
                      SELECT 1 FROM dbo.GTReferidoBeneficio rb WHERE rb.VentaOrigenId = v.sec
                  ))
                ORDER BY v.sec DESC;", cn))
            {
                cmd.Parameters.Add("@clienteId", SqlDbType.Int).Value = clienteReferidoId;
                using (var da = new SqlDataAdapter(cmd))
                {
                    da.Fill(dt);
                }
            }
            return dt;
        }

        public static bool GenerarBeneficio(int clienteReferenteId, int clienteReferidoId, int ventaOrigenId, int usuarioId, string observacion, out string mensaje)
        {
            mensaje = string.Empty;
            if (!EstructuraDisponible())
            {
                mensaje = "Debe ejecutar primero el script SQL db/20261224_002_referidos_beneficios.sql en la base de datos.";
                return false;
            }
            if (usuarioId <= 0)
            {
                mensaje = "Se requiere una sesión de usuario válida para registrar beneficios.";
                return false;
            }
            if (clienteReferenteId <= 0 || clienteReferidoId <= 0 || ventaOrigenId <= 0)
            {
                mensaje = "Seleccione el cliente referente, el cliente referido y la venta origen.";
                return false;
            }
            if (clienteReferenteId == clienteReferidoId)
            {
                mensaje = "Un cliente no puede referirse a sí mismo.";
                return false;
            }

            using (var cn = new SqlConnection(CadenaConexion))
            {
                cn.Open();
                using (var tx = cn.BeginTransaction(IsolationLevel.Serializable))
                {
                    // Validar venta firme, pagada al 100%, no eliminada y sin baja ejecutada
                    decimal baseSinIva = 0m;
                    DateTime fechaBase = DateTime.Today;
                    using (var cmdV = new SqlCommand(@"
                        SELECT v.idCliente, ISNULL(v.valor, 0) AS BaseSinIva, v.FechaVenta,
                               UPPER(LTRIM(RTRIM(ISNULL(v.estado,'')))) AS Estado,
                               ISNULL(v.estadoEliminado, 'NO') AS EstadoEliminado,
                               UPPER(LTRIM(RTRIM(ISNULL(v.EstadoPago,'')))) AS EstadoPago,
                               CASE WHEN EXISTS (SELECT 1 FROM dbo.BajaServicioSolicitud b WHERE b.VentaId = v.sec AND b.Estado = 'EJECUTADA') THEN 1 ELSE 0 END AS TieneBaja
                        FROM dbo.GTCLIENTESSERVICIOS v WITH (UPDLOCK, HOLDLOCK)
                        WHERE v.sec = @ventaId;", cn, tx))
                    {
                        cmdV.Parameters.Add("@ventaId", SqlDbType.Int).Value = ventaOrigenId;
                        using (var rd = cmdV.ExecuteReader())
                        {
                            if (!rd.Read())
                            {
                                mensaje = "La venta origen seleccionada no existe.";
                                return false;
                            }
                            if (Convert.ToInt32(rd["idCliente"]) != clienteReferidoId)
                            {
                                mensaje = "La venta origen no pertenece al cliente referido.";
                                return false;
                            }
                            if (Convert.ToString(rd["Estado"]) != "PROCESADO" || Convert.ToString(rd["EstadoEliminado"]) == "SI" || Convert.ToInt32(rd["TieneBaja"]) == 1)
                            {
                                mensaje = "Solo las ventas procesadas vigentes (no anuladas ni dadas de baja) pueden generar beneficio.";
                                return false;
                            }
                            string estPago = Convert.ToString(rd["EstadoPago"]);
                            if (estPago != "PAGADA" && estPago != "PAGADO")
                            {
                                mensaje = "La venta debe estar pagada al 100% para generar el beneficio del 5%.";
                                return false;
                            }
                            baseSinIva = Convert.ToDecimal(rd["BaseSinIva"]);
                            if (baseSinIva <= 0m)
                            {
                                mensaje = "La venta origen no tiene un valor antes de IVA mayor a cero.";
                                return false;
                            }
                            if (rd["FechaVenta"] != DBNull.Value)
                                fechaBase = Convert.ToDateTime(rd["FechaVenta"]).Date;
                        }
                    }

                    using (var cmdDup = new SqlCommand("SELECT COUNT(1) FROM dbo.GTReferidoBeneficio WITH (UPDLOCK, HOLDLOCK) WHERE VentaOrigenId = @ventaId;", cn, tx))
                    {
                        cmdDup.Parameters.Add("@ventaId", SqlDbType.Int).Value = ventaOrigenId;
                        if (Convert.ToInt32(cmdDup.ExecuteScalar()) > 0)
                        {
                            mensaje = "Ya existe un beneficio registrado para esta venta.";
                            return false;
                        }
                    }

                    decimal montoGenerado = Math.Round(baseSinIva * (PorcentajeBeneficioDefecto / 100m), 2, MidpointRounding.AwayFromZero);
                    if (montoGenerado <= 0m)
                    {
                        mensaje = "El monto calculado del 5% es cero.";
                        return false;
                    }

                    DateTime fechaVencimiento = fechaBase.AddYears(1);
                    string estadoInicial = fechaVencimiento < DateTime.Today ? "CADUCADO" : "PENDIENTE_ELECCION";

                    using (var cmdIns = new SqlCommand(@"
                        INSERT INTO dbo.GTReferidoBeneficio (
                            ClienteReferenteId, ClienteReferidoId, VentaOrigenId, FechaGeneracion,
                            BaseSinIva, PorcentajeAplicado, MontoGenerado, FechaVencimiento,
                            ModalidadElegida, MontoConsumido, Estado, Observacion, UsuarioRegistroId
                        ) VALUES (
                            @refe, @refd, @venta, @fgen,
                            @base, @pct, @monto, @fvenc,
                            NULL, 0, @est, @obs, @usr
                        );", cn, tx))
                    {
                        cmdIns.Parameters.Add("@refe", SqlDbType.Int).Value = clienteReferenteId;
                        cmdIns.Parameters.Add("@refd", SqlDbType.Int).Value = clienteReferidoId;
                        cmdIns.Parameters.Add("@venta", SqlDbType.Int).Value = ventaOrigenId;
                        cmdIns.Parameters.Add("@fgen", SqlDbType.Date).Value = fechaBase;
                        cmdIns.Parameters.Add("@base", SqlDbType.Decimal).Value = baseSinIva;
                        cmdIns.Parameters.Add("@pct", SqlDbType.Decimal).Value = PorcentajeBeneficioDefecto;
                        cmdIns.Parameters.Add("@monto", SqlDbType.Decimal).Value = montoGenerado;
                        cmdIns.Parameters.Add("@fvenc", SqlDbType.Date).Value = fechaVencimiento;
                        cmdIns.Parameters.Add("@est", SqlDbType.VarChar, 25).Value = estadoInicial;
                        cmdIns.Parameters.Add("@obs", SqlDbType.VarChar, 500).Value = string.IsNullOrWhiteSpace(observacion) ? (object)DBNull.Value : observacion.Trim();
                        cmdIns.Parameters.Add("@usr", SqlDbType.Int).Value = usuarioId > 0 ? (object)usuarioId : DBNull.Value;
                        cmdIns.ExecuteNonQuery();
                    }

                    tx.Commit();
                    mensaje = string.Format("Beneficio generado correctamente por ${0:0.00} (vigencia hasta {1:dd/MM/yyyy}).", montoGenerado, fechaVencimiento);
                    return true;
                }
            }
        }

        public static bool ElegirModalidad(int beneficioId, string modalidad, int usuarioId, out string mensaje)
        {
            mensaje = string.Empty;
            if (!EstructuraDisponible()) { mensaje = "Estructura SQL no disponible."; return false; }
            if (usuarioId <= 0) { mensaje = "Se requiere una sesión de usuario válida."; return false; }
            modalidad = (modalidad ?? string.Empty).Trim().ToUpperInvariant();
            if (modalidad != ModalidadDescuento && modalidad != ModalidadCreditoSaldo)
            {
                mensaje = "Modalidad inválida. Seleccione DESCUENTO o CREDITO_SALDO.";
                return false;
            }

            using (var cn = new SqlConnection(CadenaConexion))
            {
                cn.Open();
                using (var tx = cn.BeginTransaction(IsolationLevel.Serializable))
                using (var cmd = new SqlCommand(@"
                    UPDATE dbo.GTReferidoBeneficio
                    SET ModalidadElegida = @mod,
                        Estado = CASE WHEN FechaVencimiento < CAST(GETDATE() AS date) THEN 'CADUCADO'
                                      WHEN MontoConsumido >= MontoGenerado THEN 'CONSUMIDO'
                                      ELSE 'VIGENTE' END,
                        UsuarioActualizacionId = @usr,
                        FechaActualizacion = GETDATE()
                    WHERE Id = @id
                      AND Estado IN ('PENDIENTE_ELECCION', 'VIGENTE')
                      AND Estado <> 'PENDIENTE_ACREDITACION'
                      AND MontoConsumido = 0
                      AND FechaVencimiento >= CAST(GETDATE() AS date);", cn, tx))
                {
                    cmd.Parameters.Add("@mod", SqlDbType.VarChar, 20).Value = modalidad;
                    cmd.Parameters.Add("@usr", SqlDbType.Int).Value = usuarioId > 0 ? (object)usuarioId : DBNull.Value;
                    cmd.Parameters.Add("@id", SqlDbType.Int).Value = beneficioId;
                    int rows = cmd.ExecuteNonQuery();
                    if (rows == 0)
                    {
                        mensaje = "No es posible cambiar la modalidad (beneficio vencido, anulado o con consumos previos).";
                        return false;
                    }
                    tx.Commit();
                    mensaje = "Modalidad registrada correctamente.";
                    return true;
                }
            }
        }

        public static bool RegistrarConsumo(int beneficioId, int? ventaAplicadaId, int? servicioId, decimal montoAplicado, int usuarioId, string observacion, out string mensaje)
        {
            mensaje = string.Empty;
            if (!EstructuraDisponible()) { mensaje = "Estructura SQL no disponible."; return false; }
            if (usuarioId <= 0) { mensaje = "Se requiere una sesión de usuario válida."; return false; }
            if (montoAplicado <= 0m) { mensaje = "El monto a aplicar debe ser mayor a cero."; return false; }

            using (var cn = new SqlConnection(CadenaConexion))
            {
                cn.Open();
                using (var tx = cn.BeginTransaction(IsolationLevel.Serializable))
                {
                    string modalidad = string.Empty;
                    decimal saldoDisp = 0m;
                    using (var cmd = new SqlCommand(@"
                        SELECT b.Estado, b.FechaVencimiento, b.ModalidadElegida, b.SaldoDisponible,
                               UPPER(LTRIM(RTRIM(ISNULL(v.estado,'')))) AS VentaEstado,
                               ISNULL(v.estadoEliminado, 'NO') AS VentaEliminada,
                               CASE WHEN EXISTS (SELECT 1 FROM dbo.BajaServicioSolicitud bs WHERE bs.VentaId = v.sec AND bs.Estado = 'EJECUTADA') THEN 1 ELSE 0 END AS TieneBaja
                        FROM dbo.GTReferidoBeneficio b WITH (UPDLOCK, HOLDLOCK)
                        INNER JOIN dbo.GTCLIENTESSERVICIOS v ON v.sec = b.VentaOrigenId
                        WHERE b.Id = @id;", cn, tx))
                    {
                        cmd.Parameters.Add("@id", SqlDbType.Int).Value = beneficioId;
                        using (var rd = cmd.ExecuteReader())
                        {
                            if (!rd.Read()) { mensaje = "Beneficio no encontrado."; return false; }
                            if (Convert.ToString(rd["VentaEstado"]) != "PROCESADO" || Convert.ToString(rd["VentaEliminada"]) == "SI" || Convert.ToInt32(rd["TieneBaja"]) == 1)
                            {
                                mensaje = "La venta origen fue anulada o dada de baja; el beneficio no puede consumirse.";
                                return false;
                            }
                            string est = Convert.ToString(rd["Estado"]);
                            DateTime fvenc = Convert.ToDateTime(rd["FechaVencimiento"]).Date;
                            if (est == EstadoPendienteAcreditacion) { mensaje = "Beneficio potencial de referente externo: pendiente de mecanismo aprobado de pago o acreditación; no puede consumirse mediante DESCUENTO ni CREDITO_SALDO."; return false; }
                            if (est == "ANULADO") { mensaje = "El beneficio se encuentra anulado."; return false; }
                            if (fvenc < DateTime.Today || est == "CADUCADO") { mensaje = "El beneficio está vencido y no puede utilizarse."; return false; }
                            modalidad = Convert.ToString(rd["ModalidadElegida"] ?? string.Empty).Trim();
                            if (string.IsNullOrEmpty(modalidad)) { mensaje = "El cliente debe elegir primero la modalidad (Descuento o Crédito/Saldo)."; return false; }
                            saldoDisp = Convert.ToDecimal(rd["SaldoDisponible"]);
                            if (montoAplicado > saldoDisp)
                            {
                                mensaje = string.Format("El monto (${0:0.00}) supera el saldo disponible (${1:0.00}).", montoAplicado, saldoDisp);
                                return false;
                            }
                        }
                    }

                    using (var cmdIns = new SqlCommand(@"
                        INSERT INTO dbo.GTReferidoBeneficioConsumo (
                            BeneficioId, VentaAplicadaId, ServicioId, ModalidadAplicada, MontoAplicado, UsuarioId, Observacion, Estado
                        ) VALUES (@bid, @va, @sid, @mod, @monto, @usr, @obs, 'APLICADO');", cn, tx))
                    {
                        cmdIns.Parameters.Add("@bid", SqlDbType.Int).Value = beneficioId;
                        cmdIns.Parameters.Add("@va", SqlDbType.Int).Value = (object)ventaAplicadaId ?? DBNull.Value;
                        cmdIns.Parameters.Add("@sid", SqlDbType.Int).Value = (object)servicioId ?? DBNull.Value;
                        cmdIns.Parameters.Add("@mod", SqlDbType.VarChar, 20).Value = modalidad;
                        cmdIns.Parameters.Add("@monto", SqlDbType.Decimal).Value = montoAplicado;
                        cmdIns.Parameters.Add("@usr", SqlDbType.Int).Value = usuarioId > 0 ? (object)usuarioId : DBNull.Value;
                        cmdIns.Parameters.Add("@obs", SqlDbType.VarChar, 500).Value = string.IsNullOrWhiteSpace(observacion) ? (object)DBNull.Value : observacion.Trim();
                        cmdIns.ExecuteNonQuery();
                    }

                    using (var cmdUpd = new SqlCommand(@"
                        UPDATE dbo.GTReferidoBeneficio
                        SET MontoConsumido = MontoConsumido + @monto,
                            Estado = CASE WHEN (MontoGenerado - (MontoConsumido + @monto)) <= 0 THEN 'CONSUMIDO' ELSE 'VIGENTE' END,
                            UsuarioActualizacionId = @usr,
                            FechaActualizacion = GETDATE()
                        WHERE Id = @id;", cn, tx))
                    {
                        cmdUpd.Parameters.Add("@monto", SqlDbType.Decimal).Value = montoAplicado;
                        cmdUpd.Parameters.Add("@usr", SqlDbType.Int).Value = usuarioId > 0 ? (object)usuarioId : DBNull.Value;
                        cmdUpd.Parameters.Add("@id", SqlDbType.Int).Value = beneficioId;
                        cmdUpd.ExecuteNonQuery();
                    }

                    tx.Commit();
                    mensaje = string.Format("Consumo de ${0:0.00} aplicado bajo modalidad {1}.", montoAplicado, modalidad);
                    return true;
                }
            }
        }

        /// <summary>
        /// Identifica beneficios cuya venta origen fue anulada, eliminada o dada de baja posteriormente.
        /// No altera ventas ni crea deudas automaticas; permite regularizacion manual por Finanzas/Gerencia.
        /// </summary>
        public static DataTable ConsultarAlertasVentaAnulada(int? clienteId)
        {
            var dt = new DataTable();
            if (!EstructuraDisponible()) return dt;

            using (var cn = new SqlConnection(CadenaConexion))
            using (var cmd = new SqlCommand(@"
                SELECT b.Id, b.ClienteReferenteId, refe.nombreRazonSocial AS ClienteReferente,
                       b.VentaOrigenId, v.proceso AS ProcesoOrigen,
                       b.MontoGenerado, b.MontoConsumido, b.SaldoDisponible, b.Estado,
                       CASE WHEN b.MontoConsumido > 0 THEN 'INCONSISTENTE_CON_CONSUMO' ELSE 'SIN_CONSUMO_ANULABLE' END AS TipoAlerta
                FROM dbo.GTReferidoBeneficio b
                INNER JOIN dbo.CLIENTES refe ON refe.codCliente = b.ClienteReferenteId
                INNER JOIN dbo.GTCLIENTESSERVICIOS v ON v.sec = b.VentaOrigenId
                WHERE b.Estado <> 'ANULADO'
                  AND (@clienteId IS NULL OR b.ClienteReferenteId = @clienteId OR b.ClienteReferidoId = @clienteId)
                  AND (
                      UPPER(LTRIM(RTRIM(ISNULL(v.estado, '')))) <> 'PROCESADO'
                      OR ISNULL(v.estadoEliminado, 'NO') = 'SI'
                      OR EXISTS (SELECT 1 FROM dbo.BajaServicioSolicitud bs WHERE bs.VentaId = v.sec AND bs.Estado = 'EJECUTADA')
                  )
                ORDER BY b.MontoConsumido DESC, b.Id DESC;", cn))
            {
                cmd.Parameters.Add("@clienteId", SqlDbType.Int).Value = (object)clienteId ?? DBNull.Value;
                using (var da = new SqlDataAdapter(cmd))
                {
                    da.Fill(dt);
                }
            }
            return dt;
        }

        /// <summary>
        /// Anula de forma controlada un beneficio cuya venta origen fue invalidada,
        /// solo si aun no registra consumos (MontoConsumido = 0).
        /// </summary>
        public static bool AnularBeneficioSinConsumos(int beneficioId, int usuarioId, string motivo, out string mensaje)
        {
            mensaje = string.Empty;
            if (!EstructuraDisponible()) { mensaje = "Estructura SQL no disponible."; return false; }
            if (usuarioId <= 0) { mensaje = "Se requiere una sesión de usuario válida."; return false; }
            if (string.IsNullOrWhiteSpace(motivo)) { mensaje = "Indique el motivo de anulación."; return false; }

            using (var cn = new SqlConnection(CadenaConexion))
            {
                cn.Open();
                using (var tx = cn.BeginTransaction(IsolationLevel.Serializable))
                using (var cmd = new SqlCommand(@"
                    UPDATE dbo.GTReferidoBeneficio
                    SET Estado = 'ANULADO',
                        MotivoAnulacion = @motivo,
                        UsuarioActualizacionId = @usr,
                        FechaActualizacion = GETDATE()
                    WHERE Id = @id
                      AND Estado <> 'ANULADO'
                      AND MontoConsumido = 0;", cn, tx))
                {
                    cmd.Parameters.Add("@motivo", SqlDbType.VarChar, 300).Value = motivo.Trim();
                    cmd.Parameters.Add("@usr", SqlDbType.Int).Value = usuarioId;
                    cmd.Parameters.Add("@id", SqlDbType.Int).Value = beneficioId;
                    int rows = cmd.ExecuteNonQuery();
                    if (rows == 0)
                    {
                        mensaje = "El beneficio no puede anularse automáticamente (ya está anulado o registra consumos previos; requiere regularización manual).";
                        return false;
                    }
                    tx.Commit();
                    mensaje = "Beneficio anulado correctamente (sin consumos previos).";
                    return true;
                }
            }
        }

        /// <summary>
        /// Registra un beneficio potencial del 5% sin IVA para un referente EXTERNO (NO cliente).
        /// Queda en estado PENDIENTE_ACREDITACION y bloqueado para consumo hasta aprobar medio de pago.
        /// </summary>
        public static bool GenerarBeneficioReferenteExterno(int referenteExternoId, int clienteReferidoId, int ventaOrigenId, int usuarioId, string observacion, out string mensaje)
        {
            mensaje = string.Empty;
            if (!EstructuraDisponible())
            {
                mensaje = "Debe ejecutar primero db/20261224_002_referidos_beneficios.sql.";
                return false;
            }
            if (!TieneSoporteBeneficioExterno())
            {
                mensaje = "Debe ejecutar primero el script SQL db/20261224_006_beneficio_referente_externo.sql para registrar beneficios potenciales de referentes externos.";
                return false;
            }
            if (usuarioId <= 0) { mensaje = "Se requiere una sesión de usuario válida."; return false; }
            if (referenteExternoId <= 0 || clienteReferidoId <= 0 || ventaOrigenId <= 0)
            {
                mensaje = "Seleccione el referente externo, el cliente referido y la venta origen.";
                return false;
            }

            using (var cn = new SqlConnection(CadenaConexion))
            {
                cn.Open();
                using (var tx = cn.BeginTransaction(IsolationLevel.Serializable))
                {
                    decimal baseSinIva = 0m;
                    DateTime fechaBase = DateTime.Today;
                    using (var cmdV = new SqlCommand(@"
                        SELECT v.idCliente, ISNULL(v.valor, 0) AS BaseSinIva, v.FechaVenta,
                               UPPER(LTRIM(RTRIM(ISNULL(v.estado,'')))) AS Estado,
                               ISNULL(v.estadoEliminado, 'NO') AS EstadoEliminado,
                               UPPER(LTRIM(RTRIM(ISNULL(v.EstadoPago,'')))) AS EstadoPago,
                               CASE WHEN EXISTS (SELECT 1 FROM dbo.BajaServicioSolicitud b WHERE b.VentaId = v.sec AND b.Estado = 'EJECUTADA') THEN 1 ELSE 0 END AS TieneBaja
                        FROM dbo.GTCLIENTESSERVICIOS v WITH (UPDLOCK, HOLDLOCK)
                        WHERE v.sec = @ventaId;", cn, tx))
                    {
                        cmdV.Parameters.Add("@ventaId", SqlDbType.Int).Value = ventaOrigenId;
                        using (var rd = cmdV.ExecuteReader())
                        {
                            if (!rd.Read()) { mensaje = "La venta origen seleccionada no existe."; return false; }
                            if (Convert.ToInt32(rd["idCliente"]) != clienteReferidoId) { mensaje = "La venta origen no pertenece al cliente referido."; return false; }
                            if (Convert.ToString(rd["Estado"]) != "PROCESADO" || Convert.ToString(rd["EstadoEliminado"]) == "SI" || Convert.ToInt32(rd["TieneBaja"]) == 1)
                            { mensaje = "Solo las ventas procesadas vigentes pueden generar beneficio potencial."; return false; }
                            string estPago = Convert.ToString(rd["EstadoPago"]);
                            if (estPago != "PAGADA" && estPago != "PAGADO") { mensaje = "La venta debe estar pagada al 100%."; return false; }
                            baseSinIva = Convert.ToDecimal(rd["BaseSinIva"]);
                            if (baseSinIva <= 0m) { mensaje = "La venta origen no tiene base antes de IVA mayor a cero."; return false; }
                            if (rd["FechaVenta"] != DBNull.Value) fechaBase = Convert.ToDateTime(rd["FechaVenta"]).Date;
                        }
                    }

                    using (var cmdDup = new SqlCommand("SELECT COUNT(1) FROM dbo.GTReferidoBeneficio WITH (UPDLOCK, HOLDLOCK) WHERE VentaOrigenId = @ventaId;", cn, tx))
                    {
                        cmdDup.Parameters.Add("@ventaId", SqlDbType.Int).Value = ventaOrigenId;
                        if (Convert.ToInt32(cmdDup.ExecuteScalar()) > 0) { mensaje = "Ya existe un beneficio registrado para esta venta."; return false; }
                    }

                    decimal monto = Math.Round(baseSinIva * (PorcentajeBeneficioDefecto / 100m), 2, MidpointRounding.AwayFromZero);
                    if (monto <= 0m) { mensaje = "El monto del 5% es cero."; return false; }

                    DateTime fvenc = fechaBase.AddYears(1);
                    string estado = fvenc < DateTime.Today ? "CADUCADO" : EstadoPendienteAcreditacion;

                    using (var cmdIns = new SqlCommand(@"
                        INSERT INTO dbo.GTReferidoBeneficio (
                            TipoReferente, ClienteReferenteId, ReferenteExternoId, ClienteReferidoId, VentaOrigenId,
                            FechaGeneracion, BaseSinIva, PorcentajeAplicado, MontoGenerado, FechaVencimiento,
                            ModalidadElegida, MontoConsumido, Estado, Observacion, UsuarioRegistroId
                        ) VALUES (
                            'EXTERNO', NULL, @extId, @refd, @venta,
                            @fgen, @base, @pct, @monto, @fvenc,
                            NULL, 0, @est, @obs, @usr
                        );", cn, tx))
                    {
                        cmdIns.Parameters.Add("@extId", SqlDbType.Int).Value = referenteExternoId;
                        cmdIns.Parameters.Add("@refd", SqlDbType.Int).Value = clienteReferidoId;
                        cmdIns.Parameters.Add("@venta", SqlDbType.Int).Value = ventaOrigenId;
                        cmdIns.Parameters.Add("@fgen", SqlDbType.Date).Value = fechaBase;
                        cmdIns.Parameters.Add("@base", SqlDbType.Decimal).Value = baseSinIva;
                        cmdIns.Parameters.Add("@pct", SqlDbType.Decimal).Value = PorcentajeBeneficioDefecto;
                        cmdIns.Parameters.Add("@monto", SqlDbType.Decimal).Value = monto;
                        cmdIns.Parameters.Add("@fvenc", SqlDbType.Date).Value = fvenc;
                        cmdIns.Parameters.Add("@est", SqlDbType.VarChar, 25).Value = estado;
                        cmdIns.Parameters.Add("@obs", SqlDbType.VarChar, 500).Value = string.IsNullOrWhiteSpace(observacion) ? (object)DBNull.Value : observacion.Trim();
                        cmdIns.Parameters.Add("@usr", SqlDbType.Int).Value = usuarioId;
                        cmdIns.ExecuteNonQuery();
                    }

                    tx.Commit();
                    mensaje = string.Format("Beneficio potencial de ${0:0.00} registrado para referente externo (PENDIENTE_ACREDITACION, no consumible).", monto);
                    return true;
                }
            }
        }
    }
}
