using System;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.Collections.Generic;
using System.Globalization;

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
            foreach (decimal valor in new[] { montoBase, porcentaje, descuentoFinanciero })
                ResolucionDefinitivaService.LeerMontoResolucion(valor.ToString(System.Globalization.CultureInfo.InvariantCulture));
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
            foreach (decimal valor in new[] { honorariosCalculados, honorariosFinal, netoDevueltoSri })
                ResolucionDefinitivaService.LeerMontoResolucion(valor.ToString(System.Globalization.CultureInfo.InvariantCulture));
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
            if (idTramite <= 0) throw new InvalidOperationException("Identificador de trámite no válido.");
            using (var cn = new SqlConnection(CadenaConexion))
            {
                cn.Open();
                using (var tx = cn.BeginTransaction())
                {
                    ResolucionDefinitivaService.ObtenerResolucionFinanciera(cn, tx, idTramite);
                    tx.Commit();
                }
            }
        }

        /// <summary>
        /// Selecciona la base pactada sin volver a sumar capital al total con intereses.
        /// </summary>
        public static decimal ObtenerMontoBase(string baseCalculo, decimal capital, decimal total, decimal neto)
        {
            switch ((baseCalculo ?? "").Trim().ToUpperInvariant())
            {
                case "CAPITAL": case "CAPITAL_APROBADO": return capital;
                case "TOTAL_CON_INTERESES": return total;
                case "NETO_SRI": case "NETO_DEVUELTO": return neto;
                default: throw new InvalidOperationException("Base de cálculo de honorarios no admitida.");
            }
        }

        public static void ValidarIdentificadores(int tramite, int orden, int venta, ResolucionDefinitivaService.ResolucionFinanciera resolucion)
        {
            if (resolucion == null || tramite <= 0 || orden <= 0 || venta <= 0
                || tramite != resolucion.TramiteId || orden != resolucion.OrdenId || venta != resolucion.VentaId)
                throw new InvalidOperationException("El trámite, la orden y la venta no corresponden al mismo expediente.");
        }

        public static void ValidarRequisitosAceptacion(string estado, bool hoja, bool firma, bool notaCredito, bool endoso)
        {
            if (estado != "PENDIENTE")
                throw new InvalidOperationException("Solo puede aceptar una liquidación PENDIENTE.");
            ValidarRespaldoCompleto(hoja, firma, notaCredito, endoso);
        }

        public static void ValidarRespaldoCompleto(bool hoja, bool firma, bool notaCredito, bool endoso)
        {
            if (!hoja || !firma || (notaCredito && !endoso))
                throw new InvalidOperationException("Falta la hoja vigente, la aceptación firmada o la evidencia de endoso verificado. No puede avanzar a Cobranza.");
        }

        public static bool PuedeLiquidar(int perfil, int usuario, bool activo)
        {
            return activo && usuario > 0 && DevolucionDocumentalService.EsPerfilAutorizadoValidacion(perfil);
        }

        internal static void ExigirUsuario(SqlConnection cn, SqlTransaction tx, int usuario)
        {
            if (usuario <= 0) throw new InvalidOperationException("Usuario no válido.");
            using (var cmd = new SqlCommand("SELECT tipoUsuario,usu_estado FROM dbo.Usuario WHERE usu_secuencial=@id;", cn, tx))
            {
                cmd.Parameters.AddWithValue("@id", usuario);
                using (var dr = cmd.ExecuteReader())
                    if (!dr.Read() || dr["tipoUsuario"] == DBNull.Value
                        || !PuedeLiquidar(Convert.ToInt32(dr["tipoUsuario"]), usuario, Convert.ToString(dr["usu_estado"]) == "A"))
                        throw new InvalidOperationException("El usuario activo debe pertenecer a Análisis o Administración.");
            }
        }

        private static void ExigirEstructuraHonorarios(SqlConnection cn, SqlTransaction tx)
        {
            using (var cmd = new SqlCommand(@"SELECT CASE WHEN COL_LENGTH('dbo.GTLiquidacionDevolucion','PorcentajeIvaHonorarios') IS NOT NULL
 AND COL_LENGTH('dbo.GTLiquidacionDevolucion','ValorIvaHonorarios') IS NOT NULL
 AND COL_LENGTH('dbo.GTLiquidacionDevolucion','TotalHonorarios') IS NOT NULL THEN 1 ELSE 0 END;", cn, tx))
                if (Convert.ToInt32(cmd.ExecuteScalar()) != 1)
                    throw new InvalidOperationException("Falta la estructura de IVA de honorarios. Revisar y ejecutar manualmente db/20261023_006_liquidacion_iva_honorarios.sql.");
        }

        public static decimal CalcularIvaHonorarios(decimal baseImponible, decimal porcentajeIva)
        {
            ResolucionDefinitivaService.LeerMontoResolucion(baseImponible.ToString(CultureInfo.InvariantCulture));
            ResolucionDefinitivaService.LeerMontoResolucion(porcentajeIva.ToString(CultureInfo.InvariantCulture));
            if (porcentajeIva > 100m) throw new InvalidOperationException("El porcentaje de IVA de la venta requiere revisión.");
            // Mismo redondeo decimal de GTVENTAS al calcular IVA; no se fija ninguna tasa.
            return decimal.Round(baseImponible * porcentajeIva / 100m, 2);
        }

        private static decimal ObtenerIvaVenta(SqlConnection cn, SqlTransaction tx, int venta)
        {
            using (var cmd = new SqlCommand("SELECT porcentajeIva FROM dbo.GTCLIENTESSERVICIOS WITH(HOLDLOCK) WHERE sec=@venta;", cn, tx))
            {
                cmd.Parameters.AddWithValue("@venta", venta);
                object valor = cmd.ExecuteScalar();
                if (valor == null || valor == DBNull.Value)
                    throw new InvalidOperationException("La venta no tiene porcentaje de IVA definido; solicite revisión tributaria.");
                decimal tasa = Convert.ToDecimal(valor);
                CalcularIvaHonorarios(0m, tasa);
                return tasa;
            }
        }

        private static string ActualizarVentaHonorarios(SqlConnection cn, SqlTransaction tx, int venta, decimal baseImponible, decimal iva, decimal total)
        {
            ExigirVentaSinCobros(cn, tx, venta);
            string anteriores;
            using (var cmd = new SqlCommand(@"DECLARE @cliente int,@baseAnterior decimal(18,2),@ivaAnterior decimal(18,2),@totalAnterior decimal(18,2);
SELECT @cliente=idCliente,@baseAnterior=valor,@ivaAnterior=iva,@totalAnterior=total FROM dbo.GTCLIENTESSERVICIOS WITH(UPDLOCK,HOLDLOCK) WHERE sec=@venta;
IF ISNULL(@cliente,0)<=0 THROW 51130,'La venta no tiene un cliente valido.',1;
IF (SELECT COUNT(*) FROM dbo.CobranzaDocumento WITH(UPDLOCK,HOLDLOCK) WHERE OrigenDocumento='GTCLIENTESSERVICIOS' AND IdOrigen=@venta)>1
 THROW 51130,'Existen cuentas duplicadas para la venta; concilie Cartera.',1;
IF EXISTS(SELECT 1 FROM dbo.CobranzaDocumento WHERE OrigenDocumento='GTCLIENTESSERVICIOS' AND IdOrigen=@venta AND ISNULL(IdCliente,0)<>@cliente)
 THROW 51130,'La cuenta no corresponde al cliente de la venta.',1;
UPDATE dbo.GTCLIENTESSERVICIOS SET valor=@base,iva=@iva,total=@total WHERE sec=@venta;
IF @@ROWCOUNT<>1 THROW 51130,'La venta ya no esta disponible.',1;
SELECT CONCAT('Base anterior venta: ',COALESCE(CONVERT(varchar(40),@baseAnterior),'NULL'),', IVA anterior: ',
 COALESCE(CONVERT(varchar(40),@ivaAnterior),'NULL'),', total anterior: ',COALESCE(CONVERT(varchar(40),@totalAnterior),'NULL'));", cn, tx))
            {
                cmd.Parameters.AddWithValue("@venta", venta); cmd.Parameters.AddWithValue("@base", baseImponible);
                cmd.Parameters.AddWithValue("@iva", iva); cmd.Parameters.AddWithValue("@total", total);
                anteriores = Convert.ToString(cmd.ExecuteScalar());
            }
            new Clases.CobranzaDataAccess().RecalcularSaldoVenta(cn, tx, venta);
            VentasFlujoService.ActualizarEstadoPago(cn, tx, venta);
            return anteriores;
        }

        private static void ExigirVentaHonorarios(SqlConnection cn, SqlTransaction tx, DataRow fila)
        {
            using (var cmd = new SqlCommand(@"SELECT valor,iva,total,porcentajeIva FROM dbo.GTCLIENTESSERVICIOS WITH(UPDLOCK,HOLDLOCK) WHERE sec=@venta;", cn, tx))
            {
                cmd.Parameters.AddWithValue("@venta", fila["VentaId"]);
                using (var dr = cmd.ExecuteReader())
                    if (!dr.Read() || dr["valor"] == DBNull.Value || dr["iva"] == DBNull.Value || dr["total"] == DBNull.Value || dr["porcentajeIva"] == DBNull.Value
                        || Convert.ToDecimal(dr["valor"]) != Convert.ToDecimal(fila["ValorHonorariosFinal"])
                        || Convert.ToDecimal(dr["iva"]) != Convert.ToDecimal(fila["ValorIvaHonorarios"])
                        || Convert.ToDecimal(dr["total"]) != Convert.ToDecimal(fila["TotalHonorarios"])
                        || Convert.ToDecimal(dr["porcentajeIva"]) != Convert.ToDecimal(fila["PorcentajeIvaHonorarios"]))
                        throw new InvalidOperationException("La venta difiere de los honorarios e IVA de la liquidación. Se bloquea para revisión manual.");
            }
            ExigirVentaSinCobros(cn, tx, Convert.ToInt32(fila["VentaId"]));
        }

        private static decimal ObtenerPagosReconocidosVenta(SqlConnection cn, SqlTransaction tx, int venta)
        {
            using (var cmd = new SqlCommand(@"SELECT
ISNULL((SELECT SUM(p.pago) FROM dbo.GTPAGOSERVICIOS p WITH(UPDLOCK,HOLDLOCK) WHERE p.idServicio=v.sec AND ISNULL(p.estado,'') NOT IN ('ANULADO','ELIMINADO')),0)
+ISNULL((SELECT SUM(p.MontoPagado) FROM dbo.CobranzaPago p WITH(UPDLOCK,HOLDLOCK) JOIN dbo.CobranzaDocumento d ON d.IdDocumentoCartera=p.IdDocumentoCartera
 WHERE d.OrigenDocumento='GTCLIENTESSERVICIOS' AND d.IdOrigen=v.sec AND ISNULL(p.Estado,'REGISTRADO') NOT IN ('ANULADO','ELIMINADO')),0)
FROM dbo.GTCLIENTESSERVICIOS v WITH(UPDLOCK,HOLDLOCK) WHERE v.sec=@venta;", cn, tx))
            {
                cmd.Parameters.AddWithValue("@venta", venta);
                object val = cmd.ExecuteScalar();
                return val == null || val == DBNull.Value ? 0m : Convert.ToDecimal(val, CultureInfo.InvariantCulture);
            }
        }

        private static void ExigirVentaSinCobros(SqlConnection cn, SqlTransaction tx, int venta)
        {
            string grupo2 = OrdenesDevolucionesGestionService.Grupo2GestionadoSql.Replace("s.", "v.");
            using (var cmd = new SqlCommand(@"SELECT
    ISNULL(v.idServicio,0) AS ServicioId,
    ISNULL(v.total,0) AS TotalVenta,
    CASE WHEN " + grupo2 + @" THEN 0 ELSE ISNULL(v.anticipo,0) END AS AnticipoDirecto,
    ISNULL((SELECT SUM(p.pago) FROM dbo.GTPAGOSERVICIOS p WITH(UPDLOCK,HOLDLOCK) WHERE p.idServicio=v.sec AND ISNULL(p.estado,'') NOT IN ('ANULADO','ELIMINADO')),0)
    +ISNULL((SELECT SUM(p.MontoPagado) FROM dbo.CobranzaPago p WITH(UPDLOCK,HOLDLOCK) JOIN dbo.CobranzaDocumento d ON d.IdDocumentoCartera=p.IdDocumentoCartera
     WHERE d.OrigenDocumento='GTCLIENTESSERVICIOS' AND d.IdOrigen=v.sec AND ISNULL(p.Estado,'REGISTRADO') NOT IN ('ANULADO','ELIMINADO')),0) AS PagosReales
FROM dbo.GTCLIENTESSERVICIOS v WITH(UPDLOCK,HOLDLOCK) WHERE v.sec=@venta;", cn, tx))
            {
                cmd.Parameters.AddWithValue("@venta", venta);
                using (var dr = cmd.ExecuteReader())
                {
                    if (!dr.Read())
                        throw new InvalidOperationException("La venta no está disponible.");
                    int servicioId = Convert.ToInt32(dr["ServicioId"], CultureInfo.InvariantCulture);
                    decimal totalVenta = Convert.ToDecimal(dr["TotalVenta"], CultureInfo.InvariantCulture);
                    decimal anticipoDirecto = Convert.ToDecimal(dr["AnticipoDirecto"], CultureInfo.InvariantCulture);
                    decimal pagosReales = Convert.ToDecimal(dr["PagosReales"], CultureInfo.InvariantCulture);

                    if (OrdenesDevolucionesService.EsServicioReclamoId(servicioId))
                    {
                        if (anticipoDirecto > 0m || pagosReales > totalVenta)
                            throw new InvalidOperationException("La venta tiene anticipos directos o pagos superiores al total. Conciliar antes de retener honorarios.");
                        return;
                    }
                    if (anticipoDirecto + pagosReales > 0m)
                        throw new InvalidOperationException("La venta tiene anticipos o pagos reales. Conciliar antes de retener honorarios; no se descontarán dos veces.");
                }
            }
        }
        // Reserva operativa: no cambia saldo, EstadoPago ni genera pagos/asientos.
        internal static string VentaConRetencionSql(string ventaId)
        {
            return "EXISTS(SELECT 1 FROM dbo.GTLiquidacionDevolucion retencion WHERE retencion.VentaId=" + ventaId
                + " AND retencion.Estado IN ('ACEPTADA','PAGADA') AND retencion.AceptadaPorCliente=1)";
        }

        internal static void ExigirVentaSinRetencion(SqlConnection cn, SqlTransaction tx, int venta)
        {
            if (venta <= 0) return;
            using (var cmd = new SqlCommand(@"SELECT COUNT(*) FROM dbo.GTCLIENTESSERVICIOS V WITH(UPDLOCK,HOLDLOCK)
                WHERE V.sec=@venta AND NOT " + OrdenesDevolucionesGestionService.CobroDevolucionHabilitadoSql, cn, tx))
            {
                cmd.Parameters.AddWithValue("@venta", venta);
                if (Convert.ToInt32(cmd.ExecuteScalar()) > 0)
                    throw new InvalidOperationException("La devolución se cobra después de la acreditación del SRI. Con Negociación con Números el saldo del servicio se descuenta en Liquidaciones, sin registrar otro cobro.");
            }
            using (var cmd = new SqlCommand("SELECT OBJECT_ID('dbo.GTLiquidacionDevolucion','U');", cn, tx))
                if (cmd.ExecuteScalar() == DBNull.Value) return;
            using (var cmd = new SqlCommand(@"SELECT COUNT(*) FROM dbo.GTLiquidacionDevolucion WITH(UPDLOCK,HOLDLOCK)
WHERE VentaId=@venta AND Estado IN ('ACEPTADA','PAGADA') AND AceptadaPorCliente=1;", cn, tx))
            {
                cmd.Parameters.AddWithValue("@venta", venta);
                if (Convert.ToInt32(cmd.ExecuteScalar()) > 0)
                    throw new InvalidOperationException("Honorarios retenidos provisionalmente en una liquidación aceptada. No puede volver a cobrar esta venta; conciliación contable pendiente.");
            }
        }

        public static decimal ObtenerPorcentajeIvaHonorarios(int tramite, int usuario)
        {
            DevolucionDocumentalService.VerificarPermisoValidacion(usuario);
            using (var cn = new SqlConnection(CadenaConexion))
            {
                cn.Open();
                using (var tx = cn.BeginTransaction())
                {
                    var resolucion = ResolucionDefinitivaService.ObtenerResolucionFinanciera(cn, tx, tramite);
                    decimal tasa = ObtenerIvaVenta(cn, tx, resolucion.VentaId);
                    tx.Commit();
                    return tasa;
                }
            }
        }

        internal static string CalcularHuella(int resolucionId, string baseCalculo, decimal porcentaje, decimal descuento,
            decimal calculados, decimal finales, string motivo, string codigoEndoso, decimal tasaIva, decimal iva, decimal total)
        {
            string contenido = Newtonsoft.Json.JsonConvert.SerializeObject(new object[]
                { resolucionId, baseCalculo, porcentaje.ToString("F2",System.Globalization.CultureInfo.InvariantCulture),
                    descuento.ToString("F2",System.Globalization.CultureInfo.InvariantCulture), calculados.ToString("F2",System.Globalization.CultureInfo.InvariantCulture),
                    finales.ToString("F2",System.Globalization.CultureInfo.InvariantCulture), (motivo ?? "").Trim(), (codigoEndoso ?? "").Trim(),
                    tasaIva.ToString("F2",CultureInfo.InvariantCulture), iva.ToString("F2",CultureInfo.InvariantCulture), total.ToString("F2",CultureInfo.InvariantCulture) });
            return DevolucionDocumentalService.CalcularHashSha256(System.Text.Encoding.UTF8.GetBytes(contenido));
        }

        public static int RegistrarLiquidacion(int idTramite, int idOrden, int idVenta, string baseCalculo,
            decimal porcentajePactado, decimal descuentoFinanciero, decimal honorariosCalculados, decimal honorariosFinal,
            string motivoAjuste, string formaPago, string numeroNotaCredito, string codigoEndoso, int usuario)
        {
            // Se conserva la firma existente; el cálculo recibido no es una fuente confiable.
            return GuardarLiquidacion(0, idTramite, idOrden, idVenta, baseCalculo, porcentajePactado,
                descuentoFinanciero, honorariosFinal, motivoAjuste, formaPago, numeroNotaCredito, codigoEndoso, usuario);
        }

        public static int GuardarLiquidacion(int liquidacionId, int idTramite, int idOrden, int idVenta, string baseCalculo,
            decimal porcentajePactado, decimal descuentoFinanciero, decimal honorariosFinal, string motivoAjuste,
            string formaPago, string numeroNotaCredito, string codigoEndoso, int usuario)
        {
            using (var cn = new SqlConnection(CadenaConexion))
            {
                cn.Open();
                using (var tx = cn.BeginTransaction())
                {
                    ExigirUsuario(cn, tx, usuario);
                    ExigirEstructuraHonorarios(cn, tx);
                    var resolucion = ResolucionDefinitivaService.ObtenerResolucionFinanciera(cn, tx, idTramite);
                    ValidarIdentificadores(idTramite, idOrden, idVenta, resolucion);
                    formaPago = ResolucionDefinitivaService.ValidarFormaPago(formaPago, numeroNotaCredito);
                    if (formaPago != resolucion.FormaPago || (numeroNotaCredito ?? "").Trim() != resolucion.NumeroNotaCredito)
                        throw new InvalidOperationException("La modalidad y la nota de crédito deben corresponder a la resolución validada.");
                    baseCalculo = (baseCalculo ?? "").Trim().ToUpperInvariant();
                    decimal montoBase = ObtenerMontoBase(baseCalculo, resolucion.Capital, resolucion.TotalConIntereses, resolucion.NetoSri);
                    decimal calculados = CalcularHonorarios(montoBase, porcentajePactado, descuentoFinanciero);
                    ValidarLiquidacion(calculados, honorariosFinal, resolucion.NetoSri, motivoAjuste);
                    decimal tasaIva = ObtenerIvaVenta(cn, tx, idVenta);
                    decimal iva = CalcularIvaHonorarios(honorariosFinal, tasaIva);
                    decimal total = honorariosFinal + iva;
                    ResolucionDefinitivaService.LeerMontoResolucion(total.ToString(CultureInfo.InvariantCulture));
                    if (total > resolucion.NetoSri)
                        throw new InvalidOperationException("El total de honorarios con IVA no puede superar el neto SRI.");
                    ValidarEndosoNotaCredito(formaPago, codigoEndoso);
                    motivoAjuste = (motivoAjuste ?? "").Trim();
                    codigoEndoso = (codigoEndoso ?? "").Trim();
                    if (motivoAjuste.Length > 500 || codigoEndoso.Length > 100)
                        throw new InvalidOperationException("El motivo admite 500 caracteres y el código de endoso 100.");
                    string huella = CalcularHuella(resolucion.Id, baseCalculo, porcentajePactado, descuentoFinanciero,
                        calculados, honorariosFinal, motivoAjuste, codigoEndoso, tasaIva, iva, total);

                    decimal baseAnterior = calculados;
                    if (liquidacionId > 0)
                    {
                        DataRow anterior = CargarLiquidacion(cn, tx, liquidacionId, idTramite, usuario);
                        if (Convert.ToString(anterior["Estado"]) != "PENDIENTE")
                            throw new InvalidOperationException("Solo puede modificar una liquidación PENDIENTE.");
                        baseAnterior = Convert.ToDecimal(anterior["ValorHonorariosFinal"]);
                        if (baseAnterior != honorariosFinal && motivoAjuste.Length < 10)
                            throw new InvalidOperationException("Debe justificar el cambio de la base imponible anterior.");
                    }
                    else
                    {
                        using (var dup = new SqlCommand("SELECT COUNT(*) FROM dbo.GTLiquidacionDevolucion WITH(UPDLOCK,HOLDLOCK) WHERE OrdenId=@orden OR TramiteId=@tramite;", cn, tx))
                        {
                            dup.Parameters.AddWithValue("@orden", idOrden);
                            dup.Parameters.AddWithValue("@tramite", idTramite);
                            if (Convert.ToInt32(dup.ExecuteScalar()) != 0)
                                throw new InvalidOperationException("Ya existe una liquidación asociada al expediente.");
                        }
                    }

                    string sql = liquidacionId > 0 ? @"
UPDATE dbo.GTLiquidacionDevolucion
SET HojaLiquidacionDocumentoId=CASE WHEN HuellaFinanciera=@huella THEN HojaLiquidacionDocumentoId END,
 AceptacionFirmadaDocumentoId=CASE WHEN HuellaFinanciera=@huella THEN AceptacionFirmadaDocumentoId END,
 EvidenciaEndosoDocumentoId=CASE WHEN HuellaFinanciera=@huella THEN EvidenciaEndosoDocumentoId END,
 FechaVerificacionEndoso=CASE WHEN HuellaFinanciera=@huella THEN FechaVerificacionEndoso END,
 UsuarioVerificoEndoso=CASE WHEN HuellaFinanciera=@huella THEN UsuarioVerificoEndoso END,
 BaseCalculoHonorarios=@base, PorcentajePactado=@porcentaje, ValorDescuentoFinanciero=@descuento,
 ValorHonorariosCalculado=@calculados, ValorHonorariosFinal=@finales, DiferenciaHonorarios=@finales-@calculados,
 PorcentajeIvaHonorarios=@tasaIva,ValorIvaHonorarios=@iva,TotalHonorarios=@total,
 MotivoAjusteHonorarios=@motivo, SubtotalCliente=@subtotal, ValorNetoTransferirCliente=@subtotal,
 CodigoEndoso=@endoso, HuellaFinanciera=@huella, UsuarioModificacion=@usuario, FechaModificacion=GETDATE(),
 UsuarioModificoHonorarios=@usuario, FechaModificacionHonorarios=GETDATE()
WHERE Id=@id AND TramiteId=@tramite AND OrdenId=@orden AND VentaId=@venta AND Estado='PENDIENTE';
IF @@ROWCOUNT<>1 THROW 51121,'La liquidación cambió; vuelva a consultar.',1;
SELECT @id;" : @"
INSERT INTO dbo.GTLiquidacionDevolucion
(OrdenId,TramiteId,VentaId,ResolucionValidadaId,NumeroResolucionSRI,FechaResolucionSRI,
 ValorCapitalAprobado,ValorInteresesAprobado,ValorCompensacionOficioSRI,ValorNetoDevueltoSRI,
 ModalidadDevolucion,NumeroNotaCredito,CodigoEndoso,BaseCalculoHonorarios,PorcentajePactado,
 ValorDescuentoFinanciero,ValorHonorariosCalculado,ValorHonorariosFinal,DiferenciaHonorarios,
 MotivoAjusteHonorarios,SubtotalCliente,ValorNetoTransferirCliente,Estado,AceptadaPorCliente,
 FechaRegistro,UsuarioRegistro,UsuarioModificoHonorarios,FechaModificacionHonorarios,HuellaFinanciera,
 PorcentajeIvaHonorarios,ValorIvaHonorarios,TotalHonorarios)
VALUES(@orden,@tramite,@venta,@resolucion,@numeroRes,@fechaRes,@capital,@intereses,@compensacion,@neto,
 @forma,@nota,@endoso,@base,@porcentaje,@descuento,@calculados,@finales,@finales-@calculados,
 @motivo,@subtotal,@subtotal,'PENDIENTE',0,GETDATE(),@usuario,@usuario,GETDATE(),@huella,@tasaIva,@iva,@total);
SELECT CAST(SCOPE_IDENTITY() AS int);";
                    using (var cmd = new SqlCommand(sql, cn, tx))
                    {
                        cmd.Parameters.AddWithValue("@id", liquidacionId);
                        cmd.Parameters.AddWithValue("@orden", idOrden); cmd.Parameters.AddWithValue("@tramite", idTramite);
                        cmd.Parameters.AddWithValue("@venta", idVenta); cmd.Parameters.AddWithValue("@resolucion", resolucion.Id);
                        cmd.Parameters.AddWithValue("@numeroRes", resolucion.NumeroResolucion);
                        cmd.Parameters.AddWithValue("@fechaRes", resolucion.FechaResolucion);
                        cmd.Parameters.AddWithValue("@capital", resolucion.Capital);
                        cmd.Parameters.AddWithValue("@intereses", resolucion.TotalConIntereses-resolucion.Capital);
                        cmd.Parameters.AddWithValue("@compensacion", resolucion.CompensacionSri); cmd.Parameters.AddWithValue("@neto", resolucion.NetoSri);
                        cmd.Parameters.AddWithValue("@forma", formaPago); cmd.Parameters.AddWithValue("@nota", resolucion.NumeroNotaCredito);
                        cmd.Parameters.AddWithValue("@endoso", codigoEndoso); cmd.Parameters.AddWithValue("@base", baseCalculo);
                        cmd.Parameters.AddWithValue("@porcentaje", porcentajePactado); cmd.Parameters.AddWithValue("@descuento", descuentoFinanciero);
                        cmd.Parameters.AddWithValue("@calculados", calculados); cmd.Parameters.AddWithValue("@finales", honorariosFinal);
                        decimal pagosReconocidos = ObtenerPagosReconocidosVenta(cn, tx, idVenta);
                        decimal honorariosPendientes = Math.Max(0m, total - pagosReconocidos);
                        cmd.Parameters.AddWithValue("@motivo", motivoAjuste); cmd.Parameters.AddWithValue("@subtotal", resolucion.NetoSri - honorariosPendientes);
                        cmd.Parameters.AddWithValue("@tasaIva", tasaIva); cmd.Parameters.AddWithValue("@iva", iva); cmd.Parameters.AddWithValue("@total", total);
                        cmd.Parameters.AddWithValue("@usuario", usuario); cmd.Parameters.AddWithValue("@huella", huella);
                        liquidacionId = Convert.ToInt32(cmd.ExecuteScalar());
                    }
                    string anterioresVenta = ActualizarVentaHonorarios(cn, tx, idVenta, honorariosFinal, iva, total);
                    RegistrarEvento(cn, tx, idTramite, "LIQUIDACION_GUARDADA", "Liquidación " + liquidacionId
                        + ". Usuario " + usuario + ". Base " + baseCalculo + ". Porcentaje " + porcentajePactado.ToString(System.Globalization.CultureInfo.InvariantCulture)
                        + ". Calculados " + calculados.ToString(System.Globalization.CultureInfo.InvariantCulture)
                        + ". " + anterioresVenta + ". Base anterior borrador/sugerida " + baseAnterior.ToString(CultureInfo.InvariantCulture)
                        + ". Base nueva " + honorariosFinal.ToString(CultureInfo.InvariantCulture)
                        + ". IVA " + iva.ToString(CultureInfo.InvariantCulture) + ". Total " + total.ToString(CultureInfo.InvariantCulture) + ". Motivo: " + motivoAjuste);
                    ConfirmarOperacionFinanciera(tx);
                    return liquidacionId;
                }
            }
        }

        internal static DataRow CargarLiquidacion(SqlConnection cn, SqlTransaction tx, int liquidacionId, int tramiteEsperado, int usuario)
        {
            ExigirUsuario(cn, tx, usuario);
            ExigirEstructuraHonorarios(cn, tx);
            if (liquidacionId <= 0) throw new InvalidOperationException("Liquidación no válida.");
            int tramite;
            using (var cmd = new SqlCommand("SELECT TramiteId FROM dbo.GTLiquidacionDevolucion WHERE Id=@id;", cn, tx))
            {
                cmd.Parameters.AddWithValue("@id", liquidacionId);
                object id = cmd.ExecuteScalar();
                if (id == null) throw new InvalidOperationException("La liquidación no existe.");
                tramite = Convert.ToInt32(id);
            }
            if (tramiteEsperado > 0 && tramite != tramiteEsperado)
                throw new InvalidOperationException("La liquidación pertenece a otro trámite.");
            var resolucion = ResolucionDefinitivaService.ObtenerResolucionFinanciera(cn, tx, tramite);
            var tabla = new DataTable();
            using (var cmd = new SqlCommand("SELECT * FROM dbo.GTLiquidacionDevolucion WITH(UPDLOCK,HOLDLOCK) WHERE Id=@id;", cn, tx))
            using (var da = new SqlDataAdapter(cmd))
            {
                cmd.Parameters.AddWithValue("@id", liquidacionId);
                da.Fill(tabla);
            }
            if (tabla.Rows.Count != 1) throw new InvalidOperationException("La liquidación no existe.");
            DataRow fila = tabla.Rows[0];
            ValidarIdentificadores(tramite, Convert.ToInt32(fila["OrdenId"]), Convert.ToInt32(fila["VentaId"]), resolucion);
            if (fila["ResolucionValidadaId"] == DBNull.Value || Convert.ToInt32(fila["ResolucionValidadaId"]) != resolucion.Id
                || Convert.ToDecimal(fila["ValorCapitalAprobado"]) != resolucion.Capital
                || Convert.ToDecimal(fila["ValorInteresesAprobado"]) != resolucion.TotalConIntereses-resolucion.Capital
                || Convert.ToDecimal(fila["ValorCompensacionOficioSRI"]) != resolucion.CompensacionSri
                || Convert.ToDecimal(fila["ValorNetoDevueltoSRI"]) != resolucion.NetoSri
                || Convert.ToString(fila["NumeroResolucionSRI"]) != resolucion.NumeroResolucion
                || Convert.ToDateTime(fila["FechaResolucionSRI"]) != resolucion.FechaResolucion
                || Convert.ToString(fila["ModalidadDevolucion"]) != resolucion.FormaPago
                || Convert.ToString(fila["NumeroNotaCredito"]) != resolucion.NumeroNotaCredito)
                throw new InvalidOperationException("La liquidación no corresponde a la instantánea financiera. Solicite revisión manual.");
            decimal calculados = CalcularHonorarios(ObtenerMontoBase(Convert.ToString(fila["BaseCalculoHonorarios"]),
                resolucion.Capital, resolucion.TotalConIntereses, resolucion.NetoSri),
                Convert.ToDecimal(fila["PorcentajePactado"]), Convert.ToDecimal(fila["ValorDescuentoFinanciero"]));
            decimal finales = Convert.ToDecimal(fila["ValorHonorariosFinal"]);
            foreach (string columna in new[] { "PorcentajeIvaHonorarios", "ValorIvaHonorarios", "TotalHonorarios" })
                if (fila[columna] == DBNull.Value)
                    throw new InvalidOperationException("La liquidación histórica no tiene desglose de IVA confirmado. Se bloquea para revisión manual, sin completar datos automáticamente.");
            decimal tasaIva = Convert.ToDecimal(fila["PorcentajeIvaHonorarios"]);
            decimal iva = CalcularIvaHonorarios(finales, tasaIva);
            decimal total = finales + iva;
            if (Convert.ToDecimal(fila["ValorIvaHonorarios"]) != iva || Convert.ToDecimal(fila["TotalHonorarios"]) != total || total > resolucion.NetoSri)
                throw new InvalidOperationException("El desglose de IVA no coincide con los honorarios de la liquidación.");
            ValidarLiquidacion(calculados, finales, resolucion.NetoSri, Convert.ToString(fila["MotivoAjusteHonorarios"]));
            string huella = CalcularHuella(resolucion.Id, Convert.ToString(fila["BaseCalculoHonorarios"]),
                Convert.ToDecimal(fila["PorcentajePactado"]), Convert.ToDecimal(fila["ValorDescuentoFinanciero"]),
                calculados, finales, Convert.ToString(fila["MotivoAjusteHonorarios"]), Convert.ToString(fila["CodigoEndoso"]), tasaIva, iva, total);
            if (Convert.ToDecimal(fila["ValorHonorariosCalculado"]) != calculados || Convert.ToString(fila["HuellaFinanciera"]) != huella
                || Convert.ToDecimal(fila["SubtotalCliente"]) != resolucion.NetoSri-total
                || Convert.ToDecimal(fila["DiferenciaHonorarios"]) != finales-calculados)
                throw new InvalidOperationException("Los importes de la liquidación son inconsistentes; solicite revisión manual.");
            tabla.Columns.Add("Cliente", typeof(string)); tabla.Columns.Add("Identificacion", typeof(string));
            fila["Cliente"] = resolucion.Cliente; fila["Identificacion"] = resolucion.Identificacion;
            return fila;
        }

        internal static void ValidarDocumentos(SqlConnection cn, SqlTransaction tx, DataRow fila, bool exigirFirma)
        {
            int id = Convert.ToInt32(fila["Id"]);
            string huella = Convert.ToString(fila["HuellaFinanciera"]);
            int hoja = fila["HojaLiquidacionDocumentoId"] == DBNull.Value ? 0 : Convert.ToInt32(fila["HojaLiquidacionDocumentoId"]);
            bool nota = Convert.ToString(fila["ModalidadDevolucion"]) == "NOTA DE CREDITO";
            if (nota)
            {
                ValidarEndosoNotaCredito("NOTA DE CREDITO", Convert.ToString(fila["CodigoEndoso"]));
                if (fila["FechaVerificacionEndoso"] == DBNull.Value || fila["UsuarioVerificoEndoso"] == DBNull.Value)
                    throw new InvalidOperationException("Debe verificar el endoso con evidencia y usuario responsable.");
                LiquidacionDocumentoService.VerificarDocumento(cn, tx, fila["EvidenciaEndosoDocumentoId"], id, "EVIDENCIA_ENDOSO", huella, 0);
            }
            if (exigirFirma)
            {
                LiquidacionDocumentoService.VerificarDocumento(cn, tx, hoja, id, "HOJA_LIQUIDACION", huella, 0);
                LiquidacionDocumentoService.VerificarDocumento(cn, tx, fila["AceptacionFirmadaDocumentoId"], id, "ACEPTACION_FIRMADA", huella, hoja);
            }
        }

        internal static void AceptarLiquidacion(SqlConnection cn, SqlTransaction tx, DataRow fila, DateTime fecha, int usuario)
        {
            ExigirVentaHonorarios(cn, tx, fila);
            ValidarRequisitosAceptacion(Convert.ToString(fila["Estado"]), fila["HojaLiquidacionDocumentoId"] != DBNull.Value,
                fila["AceptacionFirmadaDocumentoId"] != DBNull.Value, Convert.ToString(fila["ModalidadDevolucion"]) == "NOTA DE CREDITO",
                fila["EvidenciaEndosoDocumentoId"] != DBNull.Value);
            ValidarDocumentos(cn, tx, fila, true);
            using (var cmd = new SqlCommand(@"UPDATE dbo.GTLiquidacionDevolucion
SET Estado='ACEPTADA',AceptadaPorCliente=1,FechaAceptacionCliente=@fecha,UsuarioModificacion=@usuario,FechaModificacion=GETDATE()
WHERE Id=@id AND Estado='PENDIENTE';
IF @@ROWCOUNT<>1 THROW 51122,'La liquidación cambió; vuelva a consultar.',1;", cn, tx))
            {
                cmd.Parameters.AddWithValue("@id", fila["Id"]); cmd.Parameters.AddWithValue("@usuario", usuario);
                cmd.Parameters.AddWithValue("@fecha", fecha); cmd.ExecuteNonQuery();
            }
            RegistrarEvento(cn, tx, Convert.ToInt32(fila["TramiteId"]), "LIQUIDACION_ACEPTADA",
                "Liquidación " + fila["Id"] + ", hoja " + fila["HojaLiquidacionDocumentoId"] + ", firma " + fila["AceptacionFirmadaDocumentoId"] + ", usuario " + usuario + ".");

            // Contabilización atómica e idempotente de LIQ_ENDOSO_NC cuando la devolución es por NOTA DE CREDITO
            // y el endoso ya fue verificado con evidencia y firma de aceptación (transición irreversible PENDIENTE -> ACEPTADA).
            if (Convert.ToString(fila["ModalidadDevolucion"]) == "NOTA DE CREDITO")
            {
                int idLiq = Convert.ToInt32(fila["Id"]);
                int idVentaLiq = Convert.ToInt32(fila["VentaId"]);
                int idClienteLiq = 0;
                using (var cmdCli = new SqlCommand("SELECT TOP 1 ISNULL(idCliente, 0) FROM dbo.GTCLIENTESSERVICIOS WHERE sec = @v;", cn, tx))
                {
                    cmdCli.Parameters.AddWithValue("@v", idVentaLiq);
                    object oCli = cmdCli.ExecuteScalar();
                    if (oCli != null && oCli != DBNull.Value) idClienteLiq = Convert.ToInt32(oCli);
                }
                decimal netoNc = Convert.ToDecimal(fila["ValorNetoDevueltoSRI"]);
                string rucCli = fila.Table.Columns.Contains("Identificacion") ? Convert.ToString(fila["Identificacion"]) : string.Empty;
                string codEndoso = Convert.ToString(fila["CodigoEndoso"]);
                AspxMvc.Clases.ConfiguracionContableService.ContabilizarEndosoNcEnTransaccion(
                    cn, tx, idLiq, idClienteLiq, rucCli, fecha, netoNc, codEndoso, usuario);
            }
        }

        public static void RegistrarAceptacionCliente(int liquidacionId, DateTime fechaAceptacion, int usuario)
        {
            if (fechaAceptacion < new DateTime(1753,1,1) || fechaAceptacion > DateTime.Now.AddDays(1))
                throw new InvalidOperationException("Fecha de aceptación no válida.");
            using (var cn = new SqlConnection(CadenaConexion))
            {
                cn.Open();
                using (var tx = cn.BeginTransaction())
                {
                    var fila = CargarLiquidacion(cn, tx, liquidacionId, 0, usuario);
                    AceptarLiquidacion(cn, tx, fila, fechaAceptacion, usuario);
                    tx.Commit();
                }
            }
        }

        internal static DataRow ExigirAceptacionValida(SqlConnection cn, SqlTransaction tx, int liquidacionId, int usuario, bool soloAceptada = false)
        {
            DataRow fila = CargarLiquidacion(cn, tx, liquidacionId, 0, usuario);
            ExigirVentaHonorarios(cn, tx, fila);
            if (!Convert.ToBoolean(fila["AceptadaPorCliente"]) || (Convert.ToString(fila["Estado"]) != "ACEPTADA" && Convert.ToString(fila["Estado"]) != "PAGADA"))
                throw new InvalidOperationException("La liquidación requiere aceptación válida antes de avanzar a Cobranza.");
            if (soloAceptada && Convert.ToString(fila["Estado"]) != "ACEPTADA")
                throw new InvalidOperationException("La liquidación ya fue pagada o cambió de estado.");
            ValidarDocumentos(cn, tx, fila, true);
            return fila;
        }

        public static DataTable ObtenerCarteraLiquidacion(int liquidacionId, int tramite, int usuario)
        {
            int cliente;
            using (var cn = new SqlConnection(CadenaConexion))
            {
                cn.Open();
                using (var tx = cn.BeginTransaction())
                {
                    DataRow fila = ExigirAceptacionValida(cn, tx, liquidacionId, usuario, true);
                    if (Convert.ToInt32(fila["TramiteId"]) != tramite)
                        throw new InvalidOperationException("La liquidación pertenece a otro trámite.");
                    cliente = ObtenerClienteLiquidacion(cn, tx, fila);
                    tx.Commit();
                }
            }
            var cartera = new Clases.CobranzaDataAccess();
            if (!cartera.EsquemaCobranzaDisponible()) throw new InvalidOperationException("Falta el esquema de Cartera.");
            return cartera.ObtenerDocumentosPendientesPago(cliente, false, false);
        }

        private static int ObtenerClienteLiquidacion(SqlConnection cn, SqlTransaction tx, DataRow fila)
        {
            using (var cmd = new SqlCommand("SELECT idCliente FROM dbo.GTCLIENTESSERVICIOS WITH(HOLDLOCK) WHERE sec=@venta;", cn, tx))
            {
                cmd.Parameters.AddWithValue("@venta", fila["VentaId"]);
                object valor = cmd.ExecuteScalar();
                int cliente = valor == null || valor == DBNull.Value ? 0 : Convert.ToInt32(valor);
                if (cliente <= 0) throw new InvalidOperationException("La venta de la liquidación no tiene un cliente válido.");
                return cliente;
            }
        }

        internal static void ConfirmarOperacionFinanciera(SqlTransaction tx)
        {
            try { tx.Commit(); }
            catch (Exception ex)
            {
                throw new InvalidOperationException("La confirmación financiera es incierta. No reintente ni restaure datos: revise la liquidación, los pagos y la bitácora antes de continuar.", ex);
            }
        }

        public static void ValidarLiquidacionExistente(int liquidacionId, int tramite, int usuario)
        {
            using (var cn = new SqlConnection(CadenaConexion))
            {
                cn.Open();
                using (var tx = cn.BeginTransaction())
                {
                    CargarLiquidacion(cn, tx, liquidacionId, tramite, usuario);
                    tx.Commit();
                }
            }
        }

        internal static void RegistrarEvento(SqlConnection cn, SqlTransaction tx, int tramite, string tipo, string mensaje)
        {
            using (var cmd = new SqlCommand("INSERT dbo.GTSEGUIMIENTOTRAMITESLOG(idSeguimiento,tipo,mensaje) VALUES(@id,@tipo,@mensaje);", cn, tx))
            {
                cmd.Parameters.AddWithValue("@id", tramite); cmd.Parameters.AddWithValue("@tipo", tipo);
                cmd.Parameters.AddWithValue("@mensaje", mensaje); cmd.ExecuteNonQuery();
            }
        }

        public static decimal ObtenerPorcentajeSugerido(int idTramite)
        {
            // La tasa pactada pertenece a la venta; el 15 % de la semilla global no acredita aprobación comercial.
            using (var cn = new SqlConnection(CadenaConexion))
            using (var cmd = new SqlCommand(@"SELECT v.TasaDevolucion FROM dbo.GTSEGUIMIENTOTRAMITES g
JOIN dbo.AnalisisOportunidadTramite o ON o.Id=g.idOportunidad
JOIN dbo.GTCLIENTESSERVICIOS v ON v.sec=o.VentaId WHERE g.sec=@id;", cn))
            {
                cmd.Parameters.AddWithValue("@id", idTramite); cn.Open();
                object valor = cmd.ExecuteScalar();
                if (valor == null || valor == DBNull.Value) return 0m;
                decimal tasa = Convert.ToDecimal(valor);
                if (tasa > 0 && tasa <= 1) tasa *= 100m;
                if (tasa < 0 || tasa > 100) throw new InvalidOperationException("La tasa pactada de la venta requiere revisión.");
                return Math.Round(tasa, 2, MidpointRounding.AwayFromZero);
            }
        }

        public static void ValidarClienteDocumentoCartera(int clienteLiquidacion, int clienteDocumento)
        {
            if (clienteLiquidacion <= 0 || clienteDocumento <= 0 || clienteLiquidacion != clienteDocumento)
                throw new InvalidOperationException("La deuda no pertenece al cliente de la liquidación.");
        }

        internal static decimal ValidarCompensaciones(IList<CompensacionCarteraDto> deudas, decimal subtotalCliente, out decimal totalCondonado)
        {
            if (deudas == null || deudas.Count == 0)
                throw new InvalidOperationException("Debe seleccionar al menos una deuda para aplicar compensación.");
            decimal totalAplicado = 0m;
            totalCondonado = 0m;
            var documentos = new HashSet<int>();

            foreach (var item in deudas)
            {
                if (item == null || !documentos.Add(item.IdDocumentoCartera))
                    throw new InvalidOperationException("La lista contiene una deuda nula o repetida.");
                ResolucionDefinitivaService.LeerMontoResolucion(item.MontoAplicado.ToString(CultureInfo.InvariantCulture));
                ResolucionDefinitivaService.LeerMontoResolucion(item.MontoCondonado.ToString(CultureInfo.InvariantCulture));
                if (item.IdDocumentoCartera <= 0)
                    throw new InvalidOperationException("Identificador de documento de cartera no válido.");

                if (item.MontoAplicado < 0 || item.MontoCondonado < 0)
                    throw new InvalidOperationException("Los montos a aplicar y condonar no pueden ser negativos.");

                if (item.MontoAplicado == 0 && item.MontoCondonado == 0)
                    throw new InvalidOperationException("Debe ingresar un monto a aplicar o condonar mayor a cero.");

                if (item.MontoCondonado > 0)
                {
                    string motivo = (item.MotivoCondonacion ?? string.Empty).Trim();
                    if (motivo.Length < 5 || motivo.Length > 300)
                    {
                        throw new InvalidOperationException("Debe ingresar un motivo para la condonación de saldo (entre 5 y 300 caracteres).");
                    }
                }

                totalAplicado += item.MontoAplicado;
                totalCondonado += item.MontoCondonado;
            }

            if (totalAplicado + totalCondonado > subtotalCliente)
                throw new InvalidOperationException("El monto total de compensación y condonación no puede superar el saldo a favor del cliente.");
            return totalAplicado;
        }
        /// <summary>
        /// Aplica compensación de cartera contra deudas del mismo cliente post-aceptación (T-7.1 a T-7.6).
        /// </summary>
        public static void AplicarCompensacionCartera(int liquidacionId, System.Collections.Generic.List<CompensacionCarteraDto> deudas, int usuario)
        {
            if (liquidacionId <= 0)
                throw new InvalidOperationException("Identificador de liquidación no válido.");

            if (deudas == null || deudas.Count == 0)
                throw new InvalidOperationException("Debe seleccionar al menos una deuda para aplicar compensación.");

            var ventasAfectadas = new HashSet<int>();

            using (var cn = new SqlConnection(CadenaConexion))
            {
                cn.Open();
                using (var tx = cn.BeginTransaction())
                {
                    DataRow liquidacion = ExigirAceptacionValida(cn, tx, liquidacionId, usuario, true);
                    decimal subtotalCliente = Convert.ToDecimal(liquidacion["SubtotalCliente"]);

                    // T-7.4: Unicidad - validar que no existan registros previos en GTLiquidacionDevolucionDetalleDeuda
                    using (var cmdPrevio = new SqlCommand("SELECT COUNT(1) FROM dbo.GTLiquidacionDevolucionDetalleDeuda WITH(UPDLOCK,HOLDLOCK) WHERE LiquidacionId = @id;", cn, tx))
                    {
                        cmdPrevio.Parameters.AddWithValue("@id", liquidacionId);
                        int countPrevio = Convert.ToInt32(cmdPrevio.ExecuteScalar());
                        if (countPrevio > 0)
                        {
                            throw new InvalidOperationException("Ya se ha registrado una compensación de cartera para esta liquidación comercial.");
                        }
                    }

                    int idCliente = ObtenerClienteLiquidacion(cn, tx, liquidacion);
                    decimal totalDeudaConsultada = ObtenerSaldoCliente(cn, tx, idCliente);

                    decimal totalCondonado;
                    decimal totalAplicado = ValidarCompensaciones(deudas, subtotalCliente, out totalCondonado);
                    // Orden estable de bloqueo para solicitudes concurrentes con varias deudas.
                    var deudasOrdenadas = new List<CompensacionCarteraDto>(deudas);
                    deudasOrdenadas.Sort((a, b) => a.IdDocumentoCartera.CompareTo(b.IdDocumentoCartera));
                    foreach (var item in deudasOrdenadas)
                    {
                        decimal saldoAnterior = 0m;
                        decimal montoOriginal = 0m;
                        int ventaDocumento = 0;
                        string nroDoc = string.Empty;

                        using (var cmdDoc = new SqlCommand(@"
SELECT IdCliente, NumeroDocumento, MontoOriginal, SaldoPendiente, Activo, EstadoCobranza,OrigenDocumento,IdOrigen
FROM dbo.CobranzaDocumento WITH (UPDLOCK, ROWLOCK)
WHERE IdDocumentoCartera = @idDoc;", cn, tx))
                        {
                            cmdDoc.Parameters.AddWithValue("@idDoc", item.IdDocumentoCartera);
                            using (var drDoc = cmdDoc.ExecuteReader())
                            {
                                if (!drDoc.Read())
                                    throw new InvalidOperationException("No se encontró el documento de cartera " + item.IdDocumentoCartera);

                                ValidarClienteDocumentoCartera(idCliente, drDoc["IdCliente"] == DBNull.Value ? 0 : Convert.ToInt32(drDoc["IdCliente"]));
                                if (Convert.ToString(drDoc["OrigenDocumento"]) == "GTCLIENTESSERVICIOS" && drDoc["IdOrigen"] != DBNull.Value)
                                {
                                    ventaDocumento = Convert.ToInt32(drDoc["IdOrigen"]);
                                    ventasAfectadas.Add(ventaDocumento);
                                }
                                if (!Convert.ToBoolean(drDoc["Activo"]) || Convert.ToString(drDoc["EstadoCobranza"]) == "ANULADO"
                                    || Convert.ToString(drDoc["EstadoCobranza"]) == "COBRADO_TOTAL")
                                    throw new InvalidOperationException("La deuda no está activa para compensación.");

                                nroDoc = drDoc["NumeroDocumento"] != DBNull.Value ? Convert.ToString(drDoc["NumeroDocumento"]) : string.Empty;
                                montoOriginal = Convert.ToDecimal(drDoc["MontoOriginal"]);
                                saldoAnterior = Convert.ToDecimal(drDoc["SaldoPendiente"]);
                            }
                        }

                        // También protege las condonaciones sin pago de cualquier venta ya retenida.
                        ExigirVentaSinRetencion(cn, tx, ventaDocumento);
                        if ((item.MontoAplicado + item.MontoCondonado) > saldoAnterior)
                        {
                            throw new InvalidOperationException("El monto compensado (" + (item.MontoAplicado + item.MontoCondonado).ToString("C2") + ") supera el saldo pendiente del documento " + nroDoc);
                        }

                        // T-7.10: SaldoRestante exacto = SaldoAnteriorDocumento - MontoAplicado - MontoCondonado
                        decimal saldoRestante = saldoAnterior - item.MontoAplicado - item.MontoCondonado;

                        // Reutiliza pagos, cuotas, gestion y bitacora nativos sin confirmar fuera de esta transaccion.
                        int idPagoGenerado = 0;
                        if (item.MontoAplicado > 0)
                        {
                            int ventaOrigen;
                            idPagoGenerado = new Clases.CobranzaDataAccess().RegistrarPago(cn, tx, new Clases.CobranzaPagoInput
                            {
                                IdDocumentoCartera = item.IdDocumentoCartera, IdCliente = idCliente,
                                FechaPago = DateTime.Now, MontoPagado = item.MontoAplicado,
                                MetodoPago = "COMPENSACION_DEVOLUCION", Referencia = "LIQ-" + liquidacionId,
                                Observacion = "Compensación de liquidación " + liquidacionId + ". Hoja " + liquidacion["HojaLiquidacionDocumentoId"]
                                    + ", aceptación " + liquidacion["AceptacionFirmadaDocumentoId"] + ".",
                                UsuarioRegistro = usuario
                            }, out ventaOrigen);
                            if (ventaOrigen > 0) ventasAfectadas.Add(ventaOrigen);
                        }
                        if (item.MontoCondonado > 0)
                        {
                            using (var cmdUpdDoc = new SqlCommand(@"
UPDATE dbo.CobranzaDocumento
SET SaldoPendiente = @saldoRestante,
    EstadoCobranza = CASE WHEN @saldoRestante <= 0 THEN 'COBRADO_TOTAL' ELSE EstadoCobranza END,
    FechaUltimaGestion = GETDATE(),FechaActualizacion = GETDATE(),UsuarioActualizacion = @usuario
WHERE IdDocumentoCartera = @idDoc AND IdCliente = @idCliente;", cn, tx))
                            {
                                cmdUpdDoc.Parameters.AddWithValue("@idCliente", idCliente);
                                cmdUpdDoc.Parameters.AddWithValue("@saldoRestante", saldoRestante);
                                cmdUpdDoc.Parameters.AddWithValue("@usuario", usuario);
                                cmdUpdDoc.Parameters.AddWithValue("@idDoc", item.IdDocumentoCartera);
                                if (cmdUpdDoc.ExecuteNonQuery() != 1)
                                    throw new InvalidOperationException("La deuda cambió de propietario o ya no está disponible.");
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
    TotalDeudaCarteraConsultada = @deudaConsultada,
    SaldoDeudaCarteraRestante = @saldoDeudaRestante,
    ValorNetoTransferirCliente = @netoFinal,
    Estado = 'PAGADA',
    FechaModificacion = GETDATE(),
    UsuarioModificacion = @usuario
WHERE Id = @liqId AND Estado='ACEPTADA' AND AceptadaPorCliente=1;", cn, tx))
                    {
                        cmdLiqUpd.Parameters.AddWithValue("@totalApli", totalAplicado + totalCondonado);
                        cmdLiqUpd.Parameters.AddWithValue("@deudaConsultada", totalDeudaConsultada);
                        cmdLiqUpd.Parameters.AddWithValue("@saldoDeudaRestante", ObtenerSaldoCliente(cn, tx, idCliente));
                        cmdLiqUpd.Parameters.AddWithValue("@netoFinal", netoFinalTransferir);
                        cmdLiqUpd.Parameters.AddWithValue("@usuario", usuario);
                        cmdLiqUpd.Parameters.AddWithValue("@liqId", liquidacionId);
                        if (cmdLiqUpd.ExecuteNonQuery() != 1)
                            throw new InvalidOperationException("La liquidación cambió antes de confirmar la compensación.");
                    }

                    RegistrarEvento(cn, tx, Convert.ToInt32(liquidacion["TramiteId"]), "COMPENSACION_CARTERA",
                        "Liquidación " + liquidacionId + ", aplicado " + totalAplicado.ToString(CultureInfo.InvariantCulture)
                        + ", condonado " + totalCondonado.ToString(CultureInfo.InvariantCulture) + ", neto " + netoFinalTransferir.ToString(CultureInfo.InvariantCulture)
                        + ", usuario " + usuario + ". Hoja " + liquidacion["HojaLiquidacionDocumentoId"] + ", firma " + liquidacion["AceptacionFirmadaDocumentoId"] + ".");
                    foreach (int venta in ventasAfectadas)
                        VentasFlujoService.ActualizarEstadoPago(cn, tx, venta);
                    ConfirmarOperacionFinanciera(tx);
                }
            }
            Clases.CobranzaDataAccess.InvalidarSincronizacionOrdenes();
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
            if (nroFactura.Length < 3 || nroFactura.Length > 100)
                throw new InvalidOperationException("Debe ingresar un número de factura válido (mínimo 3 caracteres).");

            if (fechaFactura < new DateTime(1753,1,1) || fechaFactura > DateTime.Now.AddDays(1))
                throw new InvalidOperationException("Ingrese una fecha de factura válida.");

            if (montoFacturado < 0m)
                throw new InvalidOperationException("El monto facturado no puede ser negativo.");
            ResolucionDefinitivaService.LeerMontoResolucion(montoFacturado.ToString(CultureInfo.InvariantCulture));

            using (var cn = new SqlConnection(CadenaConexion))
            {
                cn.Open();
                using (var tx = cn.BeginTransaction())
                {
                    DataRow fila = ExigirAceptacionValida(cn, tx, liquidacionId, usuario);
                    if (montoFacturado != Convert.ToDecimal(fila["TotalHonorarios"]))
                        throw new InvalidOperationException("El total facturado difiere de los honorarios con IVA aceptados. Requiere revisión.");
                    if (!fila.Table.Columns.Contains("MontoFacturaHonorarios"))
                        throw new InvalidOperationException("Falta la estructura existente de factura externa. Solicite verificación manual.");
                    if (!string.IsNullOrWhiteSpace(Convert.ToString(fila["NumeroFacturaHonorarios"])))
                    {
                        if (Convert.ToString(fila["NumeroFacturaHonorarios"]) != nroFactura
                            || fila["FechaFacturaHonorarios"] == DBNull.Value || Convert.ToDateTime(fila["FechaFacturaHonorarios"]).Date != fechaFactura.Date
                            || fila["MontoFacturaHonorarios"] == DBNull.Value || Convert.ToDecimal(fila["MontoFacturaHonorarios"]) != montoFacturado)
                            throw new InvalidOperationException("Ya existe una factura registrada. No se sobrescribe; solicite conciliación manual.");
                        return; // Reintento idéntico: no crea movimientos ni repite auditoría.
                    }
                    decimal deuda = ObtenerSaldoCliente(cn, tx, ObtenerClienteLiquidacion(cn, tx, fila));
                    bool cerrar = deuda == 0m && Convert.ToString(fila["Estado"]) == "ACEPTADA";
                    using (var cmd = new SqlCommand(@"
UPDATE dbo.GTLiquidacionDevolucion SET NumeroFacturaHonorarios=@numero,FechaFacturaHonorarios=@fecha,
MontoFacturaHonorarios=@monto,Estado=CASE WHEN @cerrar=1 THEN 'PAGADA' ELSE Estado END,
FechaModificacion=GETDATE(),UsuarioModificacion=@usuario WHERE Id=@id AND Estado IN ('ACEPTADA','PAGADA');", cn, tx))
                    {
                        cmd.Parameters.AddWithValue("@numero", nroFactura); cmd.Parameters.AddWithValue("@fecha", fechaFactura.Date);
                        cmd.Parameters.AddWithValue("@monto", montoFacturado); cmd.Parameters.AddWithValue("@cerrar", cerrar);
                        cmd.Parameters.AddWithValue("@usuario", usuario); cmd.Parameters.AddWithValue("@id", liquidacionId);
                        if (cmd.ExecuteNonQuery() != 1) throw new InvalidOperationException("La liquidación cambió antes de registrar la factura.");
                    }
                    RegistrarEvento(cn, tx, Convert.ToInt32(fila["TramiteId"]), "FACTURA_HONORARIOS",
                        "Liquidación " + liquidacionId + ", factura " + nroFactura + ", total " + montoFacturado.ToString(CultureInfo.InvariantCulture)
                        + ", usuario " + usuario + ". Hoja " + fila["HojaLiquidacionDocumentoId"] + ", firma " + fila["AceptacionFirmadaDocumentoId"] + ".");
                    ConfirmarOperacionFinanciera(tx);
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
                using (var tx = cn.BeginTransaction())
                {
                    DataRow fila = ExigirAceptacionValida(cn, tx, liquidacionId, usuario, true);
                    if (ObtenerSaldoCliente(cn, tx, ObtenerClienteLiquidacion(cn, tx, fila)) > 0m)
                        throw new InvalidOperationException("Existen deudas pendientes del cliente; no puede cerrar sin cartera.");
                    using (var cmd = new SqlCommand("SELECT COUNT(*) FROM dbo.GTLiquidacionDevolucionDetalleDeuda WITH(UPDLOCK,HOLDLOCK) WHERE LiquidacionId=@id;", cn, tx))
                    {
                        cmd.Parameters.AddWithValue("@id", liquidacionId);
                        if (Convert.ToInt32(cmd.ExecuteScalar()) != 0)
                            throw new InvalidOperationException("La liquidación ya tiene compensaciones. Solicite conciliación manual.");
                    }
                    using (var cmd = new SqlCommand(@"
UPDATE dbo.GTLiquidacionDevolucion SET Estado='PAGADA',MontoDeudaCarteraAplicado=0,
TotalDeudaCarteraConsultada=0,SaldoDeudaCarteraRestante=0,ValorNetoTransferirCliente=SubtotalCliente,
FechaModificacion=GETDATE(),UsuarioModificacion=@usuario WHERE Id=@id AND Estado='ACEPTADA' AND AceptadaPorCliente=1;", cn, tx))
                    {
                        cmd.Parameters.AddWithValue("@usuario", usuario); cmd.Parameters.AddWithValue("@id", liquidacionId);
                        if (cmd.ExecuteNonQuery() != 1) throw new InvalidOperationException("La liquidación cambió antes del cierre.");
                    }
                    RegistrarEvento(cn, tx, Convert.ToInt32(fila["TramiteId"]), "CIERRE_SIN_CARTERA",
                        "Liquidación " + liquidacionId + ", usuario " + usuario + ". Hoja " + fila["HojaLiquidacionDocumentoId"]
                        + ", firma " + fila["AceptacionFirmadaDocumentoId"] + ".");
                    ConfirmarOperacionFinanciera(tx);
                }
            }
        }

        private static decimal ObtenerSaldoCliente(SqlConnection cn, SqlTransaction tx, int cliente)
        {
            using (var cmd = new SqlCommand(@"SELECT ISNULL(SUM(SaldoPendiente),0)
FROM dbo.CobranzaDocumento WITH(UPDLOCK,HOLDLOCK)
WHERE IdCliente=@cliente AND Activo=1 AND SaldoPendiente>0
AND ISNULL(EstadoCobranza,'PENDIENTE') NOT IN ('COBRADO_TOTAL','ANULADO')
AND NOT (OrigenDocumento='GTCLIENTESSERVICIOS' AND " + VentaConRetencionSql("IdOrigen") + ");", cn, tx))
            {
                cmd.Parameters.AddWithValue("@cliente", cliente);
                return Convert.ToDecimal(cmd.ExecuteScalar());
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
