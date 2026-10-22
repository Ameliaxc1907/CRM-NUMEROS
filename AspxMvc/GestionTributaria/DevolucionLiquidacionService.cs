using System;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;

namespace AspxMvc.GestionTributaria
{
    /// <summary>
    /// Servicio de liquidación comercial, cálculo auditado de honorarios y aceptación de cliente (Fase 6).
    /// </summary>
    public static class DevolucionLiquidacionService
    {
        public static string CadenaConexion
        {
            get
            {
                return ConfigurationManager.ConnectionStrings["DB_9AE444_facturacionAvConnectionString"].ConnectionString;
            }
        }

        /// <summary>
        /// Calcula honorarios de forma pura: (montoBase * (porcentaje / 100)) - descuentoFinanciero (T-6.1, T-6.2, T-6.4).
        /// </summary>
        public static decimal CalcularHonorarios(decimal montoBase, decimal porcentaje, decimal descuentoFinanciero)
        {
            if (montoBase < 0)
            {
                throw new InvalidOperationException("El monto base para cálculo de honorarios no puede ser negativo.");
            }

            if (porcentaje < 0 || porcentaje > 100)
            {
                throw new InvalidOperationException("El porcentaje de honorarios debe estar comprendido entre 0 y 100.");
            }

            if (descuentoFinanciero < 0)
            {
                throw new InvalidOperationException("El descuento financiero no puede ser negativo.");
            }

            decimal honorarios = (montoBase * (porcentaje / 100m)) - descuentoFinanciero;
            if (honorarios < 0) honorarios = 0m;
            return Math.Round(honorarios, 2, MidpointRounding.AwayFromZero);
        }

        /// <summary>
        /// Valida las reglas de tope y justificación obligatoria ante ajustes de honorarios (T-6.3, T-6.5).
        /// </summary>
        public static void ValidarLiquidacion(decimal honorariosCalculados, decimal honorariosFinal, decimal netoDevueltoSri, string motivoAjuste)
        {
            if (honorariosFinal < 0)
            {
                throw new InvalidOperationException("El valor final de honorarios no puede ser negativo.");
            }

            if (honorariosFinal > netoDevueltoSri)
            {
                throw new InvalidOperationException("Los honorarios finales no pueden superar el valor neto devuelto por el SRI.");
            }

            if (honorariosFinal != honorariosCalculados)
            {
                motivoAjuste = (motivoAjuste ?? string.Empty).Trim();
                if (motivoAjuste.Length < 10)
                {
                    throw new InvalidOperationException("Si modifica los honorarios calculados, debe ingresar un motivo de ajuste válido (mínimo 10 caracteres).");
                }
            }
        }

        /// <summary>
        /// Valida la forma de pago NCD y exigencia del código de endoso (T-6.6).
        /// </summary>
        public static void ValidarEndosoNotaCredito(string formaPago, string codigoEndoso)
        {
            formaPago = (formaPago ?? string.Empty).Trim().ToUpperInvariant();
            if (formaPago == "NOTA DE CREDITO" || formaPago == "NOTA_CREDITO" || formaPago == "NOTA_CREDITO_DESMATERIALIZADA")
            {
                codigoEndoso = (codigoEndoso ?? string.Empty).Trim();
                if (codigoEndoso.Length < 3)
                {
                    throw new InvalidOperationException("Para devoluciones en Nota de Crédito, el código de endoso es obligatorio (mínimo 3 caracteres).");
                }
            }
        }

        /// <summary>
        /// Valida el estado del trámite y la confirmación de la resolución antes de permitir liquidar (T-6.7).
        /// </summary>
        public static void ValidarEstadoTramiteParaLiquidacion(int idTramite)
        {
            if (idTramite <= 0)
                throw new InvalidOperationException("Identificador de trámite no válido.");

            using (var cn = new SqlConnection(CadenaConexion))
            using (var cmd = new SqlCommand(@"
SELECT estadoCrm, estadoSri, ISNULL(resolucionValidada, 0) AS resolucionValidada, activo
FROM dbo.GTSEGUIMIENTOTRAMITES
WHERE sec = @sec;", cn))
            {
                cmd.Parameters.AddWithValue("@sec", idTramite);
                cn.Open();
                using (var dr = cmd.ExecuteReader())
                {
                    if (!dr.Read())
                        throw new InvalidOperationException("El trámite no fue encontrado.");

                    int activo = Convert.ToInt32(dr["activo"]);
                    if (activo != 1)
                        throw new InvalidOperationException("El trámite no se encuentra activo.");

                    string estadoCrm = Convert.ToString(dr["estadoCrm"]);
                    string estadoSri = Convert.ToString(dr["estadoSri"]);
                    bool validada = Convert.ToBoolean(dr["resolucionValidada"]);

                    bool esContestacion = string.Equals(estadoCrm, "CONTESTACION", StringComparison.OrdinalIgnoreCase) ||
                                          string.Equals(estadoSri, "CONTESTACION", StringComparison.OrdinalIgnoreCase);

                    if (!esContestacion || !validada)
                    {
                        throw new InvalidOperationException("No se puede registrar la liquidación: el trámite debe encontrarse en estado CONTESTACION con resolución definitiva validada.");
                    }
                }
            }
        }

        /// <summary>
        /// Registra la liquidación comercial en estado PENDIENTE con AceptadaPorCliente = 0 (T-6.7).
        /// </summary>
        public static int RegistrarLiquidacion(
            int idTramite,
            int idOrden,
            int idVenta,
            string baseCalculo,
            decimal porcentajePactado,
            decimal descuentoFinanciero,
            decimal honorariosCalculados,
            decimal honorariosFinal,
            string motivoAjuste,
            string formaPago,
            string numeroNotaCredito,
            string codigoEndoso,
            int usuario)
        {
            // 1. Guard clause: Trámite en CONTESTACION y resolución validada
            ValidarEstadoTramiteParaLiquidacion(idTramite);

            // 2. Guard clause: Código de endoso si aplica NCD
            ValidarEndosoNotaCredito(formaPago, codigoEndoso);

            // 3. Obtener valores oficiales notificados por el SRI
            decimal capitalAprobado = 0m;
            decimal interesesAprobado = 0m;
            decimal compensacionOficio = 0m;
            decimal netoDevueltoSri = 0m;
            string nroResolucion = string.Empty;
            DateTime fechaResolucion = DateTime.Now;

            using (var cn = new SqlConnection(CadenaConexion))
            {
                cn.Open();
                using (var cmdTramite = new SqlCommand(@"
SELECT valorAprobado, valorAprobadoIntereses, valorDeudaCompensada, valorDevolucionCompensada,
       nroContestacion, fechaContestacion
FROM dbo.GTSEGUIMIENTOTRAMITES
WHERE sec = @sec;", cn))
                {
                    cmdTramite.Parameters.AddWithValue("@sec", idTramite);
                    using (var dr = cmdTramite.ExecuteReader())
                    {
                        if (dr.Read())
                        {
                            capitalAprobado = dr["valorAprobado"] != DBNull.Value ? Convert.ToDecimal(dr["valorAprobado"]) : 0m;
                            decimal totalConInt = dr["valorAprobadoIntereses"] != DBNull.Value ? Convert.ToDecimal(dr["valorAprobadoIntereses"]) : capitalAprobado;
                            interesesAprobado = Math.Max(0m, totalConInt - capitalAprobado);
                            compensacionOficio = dr["valorDeudaCompensada"] != DBNull.Value ? Convert.ToDecimal(dr["valorDeudaCompensada"]) : 0m;
                            netoDevueltoSri = dr["valorDevolucionCompensada"] != DBNull.Value ? Convert.ToDecimal(dr["valorDevolucionCompensada"]) : (totalConInt - compensacionOficio);
                            nroResolucion = dr["nroContestacion"] != DBNull.Value ? Convert.ToString(dr["nroContestacion"]) : "S/N";
                            fechaResolucion = dr["fechaContestacion"] != DBNull.Value ? Convert.ToDateTime(dr["fechaContestacion"]) : DateTime.Now;
                        }
                    }
                }

                // 4. Validar reglas de tope y justificación
                ValidarLiquidacion(honorariosCalculados, honorariosFinal, netoDevueltoSri, motivoAjuste);

                decimal diferencia = honorariosFinal - honorariosCalculados;
                decimal subtotalCliente = Math.Max(0m, netoDevueltoSri - honorariosFinal);

                // 5. Verificar duplicidad de liquidación para la orden
                using (var cmdSelect = new SqlCommand("SELECT Id FROM dbo.GTLiquidacionDevolucion WHERE OrdenId = @ordenId;", cn))
                {
                    cmdSelect.Parameters.AddWithValue("@ordenId", idOrden);
                    object val = cmdSelect.ExecuteScalar();
                    if (val != null && val != DBNull.Value)
                    {
                        throw new InvalidOperationException("Ya existe un registro de liquidación comercial para esta orden de devolución.");
                    }
                }

                // 6. Inserción de Liquidación en estado PENDIENTE
                using (var cmdInsert = new SqlCommand(@"
INSERT INTO dbo.GTLiquidacionDevolucion
(OrdenId, TramiteId, VentaId, NumeroResolucionSRI, FechaResolucionSRI,
 ValorCapitalAprobado, ValorInteresesAprobado, ValorCompensacionOficioSRI, ValorNetoDevueltoSRI,
 ModalidadDevolucion, NumeroNotaCredito, CodigoEndoso,
 BaseCalculoHonorarios, ValorDescuentoFinanciero, PorcentajePactado, ValorHonorariosCalculado,
 ValorHonorariosFinal, DiferenciaHonorarios, MotivoAjusteHonorarios,
 SubtotalCliente, ValorNetoTransferirCliente, Estado, AceptadaPorCliente, FechaRegistro, UsuarioRegistro)
VALUES
(@ordenId, @tramiteId, @ventaId, @numeroRes, @fechaRes,
 @cap, @intereses, @comp, @netoSri,
 @modalidad, @numeroNC, @codigoEndoso,
 @baseCalculo, @descFin, @porcentaje, @honCalc,
 @honFin, @diferencia, @motivo,
 @subtotalCli, @subtotalCli, 'PENDIENTE', 0, GETDATE(), @usuario);
SELECT SCOPE_IDENTITY();", cn))
                {
                    cmdInsert.Parameters.AddWithValue("@ordenId", idOrden);
                    cmdInsert.Parameters.AddWithValue("@tramiteId", idTramite);
                    cmdInsert.Parameters.AddWithValue("@ventaId", idVenta);
                    cmdInsert.Parameters.AddWithValue("@numeroRes", nroResolucion);
                    cmdInsert.Parameters.AddWithValue("@fechaRes", fechaResolucion);
                    cmdInsert.Parameters.AddWithValue("@cap", capitalAprobado);
                    cmdInsert.Parameters.AddWithValue("@intereses", interesesAprobado);
                    cmdInsert.Parameters.AddWithValue("@comp", compensacionOficio);
                    cmdInsert.Parameters.AddWithValue("@netoSri", netoDevueltoSri);
                    cmdInsert.Parameters.AddWithValue("@modalidad", string.IsNullOrWhiteSpace(formaPago) ? "BANCO" : formaPago);
                    cmdInsert.Parameters.AddWithValue("@numeroNC", (object)(numeroNotaCredito ?? string.Empty).Trim());
                    cmdInsert.Parameters.AddWithValue("@codigoEndoso", (object)(codigoEndoso ?? string.Empty).Trim());
                    cmdInsert.Parameters.AddWithValue("@baseCalculo", string.IsNullOrWhiteSpace(baseCalculo) ? "CAPITAL" : baseCalculo);
                    cmdInsert.Parameters.AddWithValue("@descFin", descuentoFinanciero);
                    cmdInsert.Parameters.AddWithValue("@porcentaje", porcentajePactado);
                    cmdInsert.Parameters.AddWithValue("@honCalc", honorariosCalculados);
                    cmdInsert.Parameters.AddWithValue("@honFin", honorariosFinal);
                    cmdInsert.Parameters.AddWithValue("@diferencia", diferencia);
                    cmdInsert.Parameters.AddWithValue("@motivo", (object)(motivoAjuste ?? string.Empty).Trim());
                    cmdInsert.Parameters.AddWithValue("@subtotalCli", subtotalCliente);
                    cmdInsert.Parameters.AddWithValue("@usuario", usuario);

                    object id = cmdInsert.ExecuteScalar();
                    return Convert.ToInt32(id);
                }
            }
        }

        /// <summary>
        /// Registra la aceptación formal de la liquidación por parte del cliente (T-6.8).
        /// </summary>
        public static void RegistrarAceptacionCliente(int liquidacionId, DateTime fechaAceptacion, int usuario)
        {
            if (liquidacionId <= 0)
                throw new InvalidOperationException("Identificador de liquidación no válido.");

            if (fechaAceptacion == DateTime.MinValue || fechaAceptacion > DateTime.Now.AddDays(1))
                throw new InvalidOperationException("Ingrese una fecha de aceptación válida.");

            using (var cn = new SqlConnection(CadenaConexion))
            using (var cmd = new SqlCommand(@"
UPDATE dbo.GTLiquidacionDevolucion
SET Estado = 'ACEPTADA',
    AceptadaPorCliente = 1,
    FechaAceptacionCliente = @fecha,
    FechaModificacion = GETDATE(),
    UsuarioModificacion = @usuario
WHERE Id = @id;", cn))
            {
                cmd.Parameters.AddWithValue("@id", liquidacionId);
                cmd.Parameters.AddWithValue("@fecha", fechaAceptacion);
                cmd.Parameters.AddWithValue("@usuario", usuario);
                cn.Open();
                int filas = cmd.ExecuteNonQuery();
                if (filas == 0)
                    throw new InvalidOperationException("No se encontró la liquidación especificada.");
            }
        }

        /// <summary>
        /// Obtiene el porcentaje sugerido para el trámite leyendo tasa pactada o parámetros globales sin hardcoding (D-2).
        /// </summary>
        public static decimal ObtenerPorcentajeSugerido(int idTramite)
        {
            decimal tasa = 0m;
            using (var cn = new SqlConnection(CadenaConexion))
            {
                cn.Open();
                using (var cmdTasa = new SqlCommand("SELECT tasa FROM dbo.GTSEGUIMIENTOTRAMITES WHERE sec = @sec;", cn))
                {
                    cmdTasa.Parameters.AddWithValue("@sec", idTramite);
                    object val = cmdTasa.ExecuteScalar();
                    if (val != null && val != DBNull.Value)
                    {
                        tasa = Convert.ToDecimal(val);
                        if (tasa > 0 && tasa <= 1) tasa = tasa * 100m;
                        if (tasa > 0) return Math.Round(tasa, 2);
                    }
                }

                // Fallback a tabla de parámetros si existe
                try
                {
                    using (var cmdParam = new SqlCommand("SELECT Valor FROM dbo.GTParametrosLiquidacion WHERE Clave = 'PORCENTAJE_HONORARIO_DEFAULT';", cn))
                    {
                        object val = cmdParam.ExecuteScalar();
                        if (val != null && val != DBNull.Value && decimal.TryParse(val.ToString(), out decimal p))
                        {
                            return Math.Round(p, 2);
                        }
                    }
                }
                catch { }
            }

            return 0.00m; // Retorna 0 si no hay parámetro definido para requerir ingreso manual por el usuario
        }

        /// <summary>
        /// Aplica compensación de cartera cruzada contra el saldo a favor del cliente post-aceptación (T-7.1 a T-7.6).
        /// </summary>
        public static void AplicarCompensacionCartera(int liquidacionId, System.Collections.Generic.List<CompensacionCarteraDto> deudas, int usuario)
        {
            if (liquidacionId <= 0)
                throw new InvalidOperationException("Identificador de liquidación no válido.");

            if (deudas == null || deudas.Count == 0)
                throw new InvalidOperationException("Debe seleccionar al menos una deuda para aplicar compensación.");

            decimal subtotalCliente = 0m;
            decimal totalDeudaConsultada = 0m;
            int ventaId = 0;
            string estadoLiq = string.Empty;
            bool aceptada = false;

            using (var cn = new SqlConnection(CadenaConexion))
            {
                cn.Open();
                using (var cmd = new SqlCommand(@"
SELECT Estado, AceptadaPorCliente, SubtotalCliente, VentaId, TotalDeudaCarteraConsultada
FROM dbo.GTLiquidacionDevolucion
WHERE Id = @id;", cn))
                {
                    cmd.Parameters.AddWithValue("@id", liquidacionId);
                    using (var dr = cmd.ExecuteReader())
                    {
                        if (!dr.Read())
                            throw new InvalidOperationException("No se encontró la liquidación especificada.");

                        estadoLiq = Convert.ToString(dr["Estado"]);
                        aceptada = Convert.ToBoolean(dr["AceptadaPorCliente"]);
                        subtotalCliente = dr["SubtotalCliente"] != DBNull.Value ? Convert.ToDecimal(dr["SubtotalCliente"]) : 0m;
                        ventaId = Convert.ToInt32(dr["VentaId"]);
                        totalDeudaConsultada = dr["TotalDeudaCarteraConsultada"] != DBNull.Value ? Convert.ToDecimal(dr["TotalDeudaCarteraConsultada"]) : 0m;
                    }
                }

                // T-7.1: Bloqueo si liquidación no está ACEPTADA
                if (estadoLiq != "ACEPTADA" || !aceptada)
                {
                    throw new InvalidOperationException("La liquidación debe encontrarse en estado ACEPTADA para aplicar compensación de cartera.");
                }

                // T-7.4: Unicidad - validar que no existan registros previos en GTLiquidacionDevolucionDetalleDeuda
                using (var cmdPrevio = new SqlCommand("SELECT COUNT(1) FROM dbo.GTLiquidacionDevolucionDetalleDeuda WHERE LiquidacionId = @id;", cn))
                {
                    cmdPrevio.Parameters.AddWithValue("@id", liquidacionId);
                    int countPrevio = Convert.ToInt32(cmdPrevio.ExecuteScalar());
                    if (countPrevio > 0)
                    {
                        throw new InvalidOperationException("Ya se ha registrado una compensación de cartera para esta liquidación comercial.");
                    }
                }

                // Obtener idCliente
                int idCliente = 0;
                using (var cmdCli = new SqlCommand("SELECT idCliente FROM dbo.GTCLIENTESSERVICIOS WHERE sec = @ventaId;", cn))
                {
                    cmdCli.Parameters.AddWithValue("@ventaId", ventaId);
                    object oCli = cmdCli.ExecuteScalar();
                    if (oCli != null && oCli != DBNull.Value)
                        idCliente = Convert.ToInt32(oCli);
                }

                // Validaciones de montos
                decimal totalAplicado = 0m;
                decimal totalCondonado = 0m;

                foreach (var item in deudas)
                {
                    if (item.IdDocumentoCartera <= 0)
                        throw new InvalidOperationException("Identificador de documento de cartera no válido.");

                    if (item.MontoAplicado < 0 || item.MontoCondonado < 0)
                        throw new InvalidOperationException("Los montos a aplicar y condonar no pueden ser negativos.");

                    if (item.MontoAplicado == 0 && item.MontoCondonado == 0)
                        throw new InvalidOperationException("Debe ingresar un monto a aplicar o condonar mayor a cero.");

                    if (item.MontoCondonado > 0)
                    {
                        string motivo = (item.MotivoCondonacion ?? string.Empty).Trim();
                        if (motivo.Length < 5)
                        {
                            throw new InvalidOperationException("Debe ingresar un motivo para la condonación de saldo (mínimo 5 caracteres).");
                        }
                    }

                    totalAplicado += item.MontoAplicado;
                    totalCondonado += item.MontoCondonado;
                }

                // T-7.2: Bloqueo si MontoAplicado + MontoCondonado > SubtotalCliente
                if ((totalAplicado + totalCondonado) > subtotalCliente)
                {
                    throw new InvalidOperationException("El monto total de compensación y condonación no puede superar el saldo a favor del cliente.");
                }

                // Aplicación y persistencia transaccional
                decimal sumaSaldosRestantes = 0m;
                using (var tx = cn.BeginTransaction())
                {
                    try
                    {
                        foreach (var item in deudas)
                        {
                            decimal saldoAnterior = 0m;
                            decimal montoOriginal = 0m;
                            string nroDoc = string.Empty;

                            using (var cmdDoc = new SqlCommand(@"
SELECT NumeroDocumento, MontoOriginal, SaldoPendiente
FROM dbo.CobranzaDocumento WITH (UPDLOCK, ROWLOCK)
WHERE IdDocumentoCartera = @idDoc;", cn, tx))
                            {
                                cmdDoc.Parameters.AddWithValue("@idDoc", item.IdDocumentoCartera);
                                using (var drDoc = cmdDoc.ExecuteReader())
                                {
                                    if (!drDoc.Read())
                                        throw new InvalidOperationException("No se encontró el documento de cartera " + item.IdDocumentoCartera);

                                    nroDoc = drDoc["NumeroDocumento"] != DBNull.Value ? Convert.ToString(drDoc["NumeroDocumento"]) : string.Empty;
                                    montoOriginal = Convert.ToDecimal(drDoc["MontoOriginal"]);
                                    saldoAnterior = Convert.ToDecimal(drDoc["SaldoPendiente"]);
                                }
                            }

                            if ((item.MontoAplicado + item.MontoCondonado) > saldoAnterior)
                            {
                                throw new InvalidOperationException("El monto compensado (" + (item.MontoAplicado + item.MontoCondonado).ToString("C2") + ") supera el saldo pendiente del documento " + nroDoc);
                            }

                            // T-7.10: SaldoRestante exacto = SaldoAnteriorDocumento - MontoAplicado - MontoCondonado
                            decimal saldoRestante = saldoAnterior - item.MontoAplicado - item.MontoCondonado;
                            sumaSaldosRestantes += saldoRestante;

                            // Registrar pago en Cartera si aplica monto efectivo (T-7.3)
                            int idPagoGenerado = 0;
                            if (item.MontoAplicado > 0)
                            {
                                using (var cmdPago = new SqlCommand(@"
INSERT INTO dbo.CobranzaPago (IdDocumentoCartera, IdCliente, FechaPago, MontoPagado, MetodoPago, Referencia, Observacion, Estado, UsuarioRegistro, FechaRegistro)
VALUES (@idDoc, @idCli, GETDATE(), @monto, 'COMPENSACION_DEVOLUCION', @ref, @obs, 'REGISTRADO', @usuario, GETDATE());
SELECT CAST(SCOPE_IDENTITY() AS INT);", cn, tx))
                                {
                                    cmdPago.Parameters.AddWithValue("@idDoc", item.IdDocumentoCartera);
                                    cmdPago.Parameters.AddWithValue("@idCli", idCliente);
                                    cmdPago.Parameters.AddWithValue("@monto", item.MontoAplicado);
                                    cmdPago.Parameters.AddWithValue("@ref", "LIQ-" + liquidacionId);
                                    cmdPago.Parameters.AddWithValue("@obs", "Compensación cruzada con saldo a favor de devolución. Liquidación #" + liquidacionId);
                                    cmdPago.Parameters.AddWithValue("@usuario", usuario);
                                    idPagoGenerado = Convert.ToInt32(cmdPago.ExecuteScalar());
                                }

                                using (var cmdUpdDoc = new SqlCommand(@"
UPDATE dbo.CobranzaDocumento
SET MontoPagado = MontoPagado + @monto,
    SaldoPendiente = @saldoRestante,
    EstadoCobranza = CASE WHEN @saldoRestante <= 0 THEN 'COBRADO_TOTAL' ELSE 'COBRADO_PARCIAL' END,
    FechaUltimaGestion = GETDATE(),
    FechaActualizacion = GETDATE(),
    UsuarioActualizacion = @usuario
WHERE IdDocumentoCartera = @idDoc;", cn, tx))
                                {
                                    cmdUpdDoc.Parameters.AddWithValue("@monto", item.MontoAplicado);
                                    cmdUpdDoc.Parameters.AddWithValue("@saldoRestante", saldoRestante);
                                    cmdUpdDoc.Parameters.AddWithValue("@usuario", usuario);
                                    cmdUpdDoc.Parameters.AddWithValue("@idDoc", item.IdDocumentoCartera);
                                    cmdUpdDoc.ExecuteNonQuery();
                                }
                            }
                            else if (item.MontoCondonado > 0)
                            {
                                using (var cmdUpdDoc = new SqlCommand(@"
UPDATE dbo.CobranzaDocumento
SET SaldoPendiente = @saldoRestante,
    EstadoCobranza = CASE WHEN @saldoRestante <= 0 THEN 'COBRADO_TOTAL' ELSE EstadoCobranza END,
    FechaUltimaGestion = GETDATE(),
    FechaActualizacion = GETDATE(),
    UsuarioActualizacion = @usuario
WHERE IdDocumentoCartera = @idDoc;", cn, tx))
                                {
                                    cmdUpdDoc.Parameters.AddWithValue("@saldoRestante", saldoRestante);
                                    cmdUpdDoc.Parameters.AddWithValue("@usuario", usuario);
                                    cmdUpdDoc.Parameters.AddWithValue("@idDoc", item.IdDocumentoCartera);
                                    cmdUpdDoc.ExecuteNonQuery();
                                }
                            }

                            // T-7.4 y T-7.10: Inserción en GTLiquidacionDevolucionDetalleDeuda con SaldoRestante real
                            using (var cmdDet = new SqlCommand(@"
INSERT INTO dbo.GTLiquidacionDevolucionDetalleDeuda
(LiquidacionId, IdDocumentoCartera, NumeroDocumento, MontoOriginalDocumento, SaldoAnterior,
 MontoAplicado, MontoCondonado, MotivoCondonacion, SaldoRestante, FechaAplicacion, UsuarioAplicacion, IdCobranzaPagoGenerado)
VALUES
(@liqId, @idDoc, @nroDoc, @montoOrig, @saldoAnt,
 @montoApli, @montoCond, @motivo, @saldoRest, GETDATE(), @usuario, @idPago);", cn, tx))
                            {
                                cmdDet.Parameters.AddWithValue("@liqId", liquidacionId);
                                cmdDet.Parameters.AddWithValue("@idDoc", item.IdDocumentoCartera);
                                cmdDet.Parameters.AddWithValue("@nroDoc", (object)(nroDoc ?? string.Empty));
                                cmdDet.Parameters.AddWithValue("@montoOrig", montoOriginal);
                                cmdDet.Parameters.AddWithValue("@saldoAnt", saldoAnterior);
                                cmdDet.Parameters.AddWithValue("@montoApli", item.MontoAplicado);
                                cmdDet.Parameters.AddWithValue("@montoCond", item.MontoCondonado);
                                cmdDet.Parameters.AddWithValue("@motivo", (object)(item.MotivoCondonacion ?? string.Empty));
                                cmdDet.Parameters.AddWithValue("@saldoRest", saldoRestante);
                                cmdDet.Parameters.AddWithValue("@usuario", usuario);
                                cmdDet.Parameters.AddWithValue("@idPago", idPagoGenerado > 0 ? (object)idPagoGenerado : DBNull.Value);
                                cmdDet.ExecuteNonQuery();
                            }
                        }

                        // T-7.5, T-7.6 y T-7.10: Actualizar GTLiquidacionDevolucion con saldo acumulado restante
                        decimal netoFinalTransferir = Math.Max(0m, subtotalCliente - totalAplicado - totalCondonado);

                        using (var cmdLiqUpd = new SqlCommand(@"
UPDATE dbo.GTLiquidacionDevolucion
SET MontoDeudaCarteraAplicado = @totalApli,
    SaldoDeudaCarteraRestante = @saldoDeudaRestante,
    ValorNetoTransferirCliente = @netoFinal,
    Estado = 'PAGADA',
    FechaModificacion = GETDATE(),
    UsuarioModificacion = @usuario
WHERE Id = @liqId;", cn, tx))
                        {
                            cmdLiqUpd.Parameters.AddWithValue("@totalApli", totalAplicado + totalCondonado);
                            cmdLiqUpd.Parameters.AddWithValue("@saldoDeudaRestante", sumaSaldosRestantes);
                            cmdLiqUpd.Parameters.AddWithValue("@netoFinal", netoFinalTransferir);
                            cmdLiqUpd.Parameters.AddWithValue("@usuario", usuario);
                            cmdLiqUpd.Parameters.AddWithValue("@liqId", liquidacionId);
                            cmdLiqUpd.ExecuteNonQuery();
                        }

                        tx.Commit();
                    }
                    catch
                    {
                        tx.Rollback();
                        throw;
                    }
                }
            }
        }

        /// <summary>
        /// Registra el número, fecha y monto de factura manual/externa de honorarios comerciales (T-7.7 y T-7.8 / Decisión D-5).
        /// Si el cliente no registra deudas de cartera por compensar, formaliza la liquidación directamente a PAGADA.
        /// </summary>
        public static void RegistrarFacturaHonorarios(int liquidacionId, string nroFactura, DateTime fechaFactura, decimal montoFacturado, int usuario)
        {
            if (liquidacionId <= 0)
                throw new InvalidOperationException("Identificador de liquidación no válido.");

            nroFactura = (nroFactura ?? string.Empty).Trim();
            if (nroFactura.Length < 3)
                throw new InvalidOperationException("Debe ingresar un número de factura válido (mínimo 3 caracteres).");

            if (fechaFactura == DateTime.MinValue || fechaFactura > DateTime.Now.AddDays(1))
                throw new InvalidOperationException("Ingrese una fecha de factura válida.");

            if (montoFacturado < 0m)
                throw new InvalidOperationException("El monto facturado no puede ser negativo.");

            using (var cn = new SqlConnection(CadenaConexion))
            {
                cn.Open();

                string estadoActual = string.Empty;
                int ventaId = 0;
                decimal subtotalCliente = 0m;
                using (var cmdLiq = new SqlCommand("SELECT Estado, VentaId, SubtotalCliente FROM dbo.GTLiquidacionDevolucion WHERE Id = @id;", cn))
                {
                    cmdLiq.Parameters.AddWithValue("@id", liquidacionId);
                    using (var dr = cmdLiq.ExecuteReader())
                    {
                        if (!dr.Read())
                            throw new InvalidOperationException("No se encontró la liquidación especificada.");
                        estadoActual = Convert.ToString(dr["Estado"]);
                        ventaId = Convert.ToInt32(dr["VentaId"]);
                        subtotalCliente = dr["SubtotalCliente"] != DBNull.Value ? Convert.ToDecimal(dr["SubtotalCliente"]) : 0m;
                    }
                }

                int idCliente = 0;
                using (var cmdCli = new SqlCommand("SELECT idCliente FROM dbo.GTCLIENTESSERVICIOS WHERE sec = @ventaId;", cn))
                {
                    cmdCli.Parameters.AddWithValue("@ventaId", ventaId);
                    object oCli = cmdCli.ExecuteScalar();
                    if (oCli != null && oCli != DBNull.Value)
                        idCliente = Convert.ToInt32(oCli);
                }

                int deudasPendientes = 0;
                if (idCliente > 0)
                {
                    using (var cmdDeudas = new SqlCommand(@"
SELECT COUNT(1) 
FROM dbo.CobranzaDocumento 
WHERE IdCliente = @idCliente 
  AND SaldoPendiente > 0 
  AND EstadoCobranza NOT IN ('COBRADO_TOTAL', 'ANULADO');", cn))
                    {
                        cmdDeudas.Parameters.AddWithValue("@idCliente", idCliente);
                        deudasPendientes = Convert.ToInt32(cmdDeudas.ExecuteScalar());
                    }
                }

                bool tieneColMonto = false;
                using (var cmdCol = new SqlCommand("SELECT COL_LENGTH('dbo.GTLiquidacionDevolucion', 'MontoFacturaHonorarios');", cn))
                {
                    object o = cmdCol.ExecuteScalar();
                    tieneColMonto = (o != null && o != DBNull.Value);
                }

                bool pasaAPagada = (deudasPendientes == 0 && estadoActual == "ACEPTADA");
                string setMonto = tieneColMonto ? "MontoFacturaHonorarios = @montoFactura," : "";
                string setTransicion = pasaAPagada ? "Estado = 'PAGADA', ValorNetoTransferirCliente = SubtotalCliente, SaldoDeudaCarteraRestante = 0.00, MontoDeudaCarteraAplicado = 0.00," : "";

                string sql = @"
UPDATE dbo.GTLiquidacionDevolucion
SET NumeroFacturaHonorarios = @nroFactura,
    FechaFacturaHonorarios = @fechaFactura,
    " + setMonto + @"
    " + setTransicion + @"
    FechaModificacion = GETDATE(),
    UsuarioModificacion = @usuario
WHERE Id = @id;";

                using (var cmd = new SqlCommand(sql, cn))
                {
                    cmd.Parameters.AddWithValue("@id", liquidacionId);
                    cmd.Parameters.AddWithValue("@nroFactura", nroFactura);
                    cmd.Parameters.AddWithValue("@fechaFactura", fechaFactura);
                    if (tieneColMonto)
                        cmd.Parameters.AddWithValue("@montoFactura", montoFacturado);
                    cmd.Parameters.AddWithValue("@usuario", usuario);
                    int filas = cmd.ExecuteNonQuery();
                    if (filas == 0)
                        throw new InvalidOperationException("No se encontró la liquidación especificada.");
                }
            }
        }

        /// <summary>
        /// Cierra la liquidación comercial y realiza la transición a PAGADA cuando no hay deudas en cartera pendientes (T-7.9).
        /// </summary>
        public static void CerrarLiquidacionSinCartera(int liquidacionId, int usuario)
        {
            if (liquidacionId <= 0)
                throw new InvalidOperationException("Identificador de liquidación no válido.");

            using (var cn = new SqlConnection(CadenaConexion))
            {
                cn.Open();
                string estado = null;
                decimal subtotalCli = 0m;
                using (var cmdSel = new SqlCommand("SELECT Estado, SubtotalCliente FROM dbo.GTLiquidacionDevolucion WHERE Id = @id;", cn))
                {
                    cmdSel.Parameters.AddWithValue("@id", liquidacionId);
                    using (var dr = cmdSel.ExecuteReader())
                    {
                        if (!dr.Read())
                            throw new InvalidOperationException("No se encontró la liquidación especificada.");
                        estado = Convert.ToString(dr["Estado"]);
                        subtotalCli = dr["SubtotalCliente"] != DBNull.Value ? Convert.ToDecimal(dr["SubtotalCliente"]) : 0m;
                    }
                }

                if (estado != "ACEPTADA")
                    throw new InvalidOperationException("Solo se puede cerrar una liquidación en estado ACEPTADA.");

                using (var cmdUpd = new SqlCommand(@"
UPDATE dbo.GTLiquidacionDevolucion
SET Estado = 'PAGADA',
    MontoDeudaCarteraAplicado = 0.00,
    SaldoDeudaCarteraRestante = 0.00,
    ValorNetoTransferirCliente = @neto,
    FechaModificacion = GETDATE(),
    UsuarioModificacion = @usuario
WHERE Id = @id;", cn))
                {
                    cmdUpd.Parameters.AddWithValue("@neto", subtotalCli);
                    cmdUpd.Parameters.AddWithValue("@usuario", usuario);
                    cmdUpd.Parameters.AddWithValue("@id", liquidacionId);
                    cmdUpd.ExecuteNonQuery();
                }
            }
        }

        /// <summary>
        /// Obtiene el detalle de deudas compensadas registradas para una liquidación.
        /// </summary>
        public static DataTable ObtenerDetalleDeudaLiquidacion(int liquidacionId)
        {
            DataTable dt = new DataTable();
            using (var cn = new SqlConnection(CadenaConexion))
            using (var cmd = new SqlCommand(@"
SELECT Id, IdDocumentoCartera, NumeroDocumento, MontoOriginalDocumento, SaldoAnterior,
       MontoAplicado, MontoCondonado, MotivoCondonacion, SaldoRestante, FechaAplicacion
FROM dbo.GTLiquidacionDevolucionDetalleDeuda
WHERE LiquidacionId = @liqId
ORDER BY Id ASC;", cn))
            {
                cmd.Parameters.AddWithValue("@liqId", liquidacionId);
                using (var da = new SqlDataAdapter(cmd))
                {
                    da.Fill(dt);
                }
            }
            return dt;
        }
    }

    /// <summary>
    /// DTO para transferencia de datos en compensación de cartera y condonaciones (Fase 7).
    /// </summary>
    public class CompensacionCarteraDto
    {
        public int IdDocumentoCartera { get; set; }
        public decimal MontoAplicado { get; set; }
        public decimal MontoCondonado { get; set; }
        public string MotivoCondonacion { get; set; }
    }
}
