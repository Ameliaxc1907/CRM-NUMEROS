using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.Linq;

namespace AspxMvc.Clases
{
    public class ContabilidadTributariaService
    {
        private const string NombreCadenaPrincipal = "DB_9AE444_facturacionAvConnectionString";
        private const string NombreCadenaAlterna = "TFacturacionConnectionString1";

        public static string CadenaConexionPersonalizada { get; set; }

        public static string ObtenerCadenaConexion()
        {
            if (!string.IsNullOrWhiteSpace(CadenaConexionPersonalizada))
            {
                return CadenaConexionPersonalizada;
            }
            var setting = ConfigurationManager.ConnectionStrings[NombreCadenaPrincipal]
                ?? ConfigurationManager.ConnectionStrings[NombreCadenaAlterna];
            if (setting == null || string.IsNullOrWhiteSpace(setting.ConnectionString))
            {
                throw new ConfigurationErrorsException("No se encontró la cadena de conexión configurada.");
            }
            return setting.ConnectionString;
        }

        private static SqlConnection CrearConexion()
        {
            return new SqlConnection(ObtenerCadenaConexion());
        }

        #region Configuración de Cuentas Automáticas

        public static Dictionary<string, string> ObtenerCuentasConfiguradas(string transaccion)
        {
            var resultado = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            using (var cn = CrearConexion())
            {
                cn.Open();
                string sql = "SELECT rol, codigoCuenta FROM CONTCONFIGASIENTOS WHERE transaccion = @transaccion AND activo = 1";
                using (var cmd = new SqlCommand(sql, cn))
                {
                    cmd.Parameters.AddWithValue("@transaccion", transaccion);
                    using (var dr = cmd.ExecuteReader())
                    {
                        while (dr.Read())
                        {
                            string rol = dr["rol"].ToString().Trim();
                            string cta = dr["codigoCuenta"].ToString().Trim();
                            resultado[rol] = cta;
                        }
                    }
                }
            }
            return resultado;
        }

        public static string ObtenerCuenta(string transaccion, string rol, string defaultCuenta)
        {
            try
            {
                using (var cn = CrearConexion())
                {
                    cn.Open();
                    string sql = "SELECT TOP 1 codigoCuenta FROM CONTCONFIGASIENTOS WHERE transaccion = @transaccion AND rol = @rol AND activo = 1";
                    using (var cmd = new SqlCommand(sql, cn))
                    {
                        cmd.Parameters.AddWithValue("@transaccion", transaccion);
                        cmd.Parameters.AddWithValue("@rol", rol);
                        object val = cmd.ExecuteScalar();
                        if (val != null && val != DBNull.Value && !string.IsNullOrWhiteSpace(val.ToString()))
                        {
                            return val.ToString().Trim();
                        }
                    }
                }
            }
            catch { }
            return defaultCuenta;
        }

        public static string ObtenerNombreCuenta(string codigoCuenta, SqlConnection cn = null, SqlTransaction tr = null)
        {
            if (string.IsNullOrWhiteSpace(codigoCuenta)) return "";
            bool localConn = false;
            if (cn == null)
            {
                cn = CrearConexion();
                cn.Open();
                localConn = true;
            }
            try
            {
                string sql = "SELECT TOP 1 cuenta FROM CONTPLANCUENTAS WHERE codigo = @codigo ORDER BY CASE WHEN fuente = 'PLAN_NUMEROS' THEN 0 ELSE 1 END";
                using (var cmd = new SqlCommand(sql, cn, tr))
                {
                    cmd.Parameters.AddWithValue("@codigo", codigoCuenta.Trim());
                    object res = cmd.ExecuteScalar();
                    return res != null && res != DBNull.Value ? res.ToString().Trim() : "";
                }
            }
            finally
            {
                if (localConn) cn.Dispose();
            }
        }

        #endregion

        #region Numeración Correlativa de Asientos

        private static readonly object _lockNumAsiento = new object();

        public static int SiguienteNumAsiento(SqlConnection cn, SqlTransaction tr)
        {
            lock (_lockNumAsiento)
            {
                int maxNum = 0;
                string sqlMax1 = "SELECT ISNULL(MAX(numAsiento), 0) FROM CONTNUMASIENTO";
                using (var cmd1 = new SqlCommand(sqlMax1, cn, tr))
                {
                    object o1 = cmd1.ExecuteScalar();
                    if (o1 != null && o1 != DBNull.Value) int.TryParse(o1.ToString(), out maxNum);
                }

                int maxNumAsientos = 0;
                string sqlMax2 = "SELECT ISNULL(MAX(TRY_CAST(numAsiento AS int)), 0) FROM CONTASIENTOS";
                using (var cmd2 = new SqlCommand(sqlMax2, cn, tr))
                {
                    object o2 = cmd2.ExecuteScalar();
                    if (o2 != null && o2 != DBNull.Value) int.TryParse(o2.ToString(), out maxNumAsientos);
                }

                int nuevoNum = Math.Max(maxNum, maxNumAsientos) + 1;

                string sqlIns = "INSERT INTO CONTNUMASIENTO (numAsiento) VALUES (@num)";
                using (var cmdIns = new SqlCommand(sqlIns, cn, tr))
                {
                    cmdIns.Parameters.AddWithValue("@num", nuevoNum);
                    cmdIns.ExecuteNonQuery();
                }

                return nuevoNum;
            }
        }

        #endregion

        #region Eliminación y Limpieza de Asientos Previos de una Transacción

        public static void EliminarAsientoTransaccion(int idMovimiento, string origen, string tipo, SqlConnection cn = null, SqlTransaction tr = null)
        {
            bool localConn = false;
            if (cn == null)
            {
                cn = CrearConexion();
                cn.Open();
                localConn = true;
            }
            try
            {
                string sql = "DELETE FROM CONTASIENTOS WHERE idMovimiento = @idMovimiento AND origen = @origen AND tipo = @tipo";
                using (var cmd = new SqlCommand(sql, cn, tr))
                {
                    cmd.Parameters.AddWithValue("@idMovimiento", idMovimiento);
                    cmd.Parameters.AddWithValue("@origen", origen);
                    cmd.Parameters.AddWithValue("@tipo", tipo);
                    cmd.ExecuteNonQuery();
                }
            }
            finally
            {
                if (localConn) cn.Dispose();
            }
        }

        #endregion

        #region Generación Automática: Facturas de Venta (Ingresos)

        public static void ContabilizarFacturaVenta(int idIngreso, int? idUser = null)
        {
            if (idIngreso <= 0) return;
            try
            {
                using (var cn = CrearConexion())
                {
                    cn.Open();
                    using (var tr = cn.BeginTransaction())
                    {
                        try
                        {
                            // Excluir facturas marcadas como reembolso de Bolsa cuando la columna esReembolso exista en BD.
                            using (var cmdCheckReemb = new SqlCommand(@"
IF COL_LENGTH('dbo.GTINGRESOS', 'esReembolso') IS NOT NULL
    SELECT CAST(ISNULL(esReembolso, 0) AS bit) FROM dbo.GTINGRESOS WHERE sec = @sec;
ELSE
    SELECT CAST(0 AS bit);", cn, tr))
                            {
                                cmdCheckReemb.Parameters.AddWithValue("@sec", idIngreso);
                                object oReemb = cmdCheckReemb.ExecuteScalar();
                                if (oReemb != null && oReemb != DBNull.Value && Convert.ToBoolean(oReemb))
                                {
                                    tr.Commit();
                                    return;
                                }
                            }

                            string sqlSel = @"SELECT sec, idMovimiento, idCliente, serie, numFactura, fechaEmision, ruc, razonSocial, concepto,
                                                     ISNULL(base, 0) as baseImp, ISNULL(valorAlIva, ISNULL(valorIva, 0)) as valIva, estado, anulados
                                              FROM GTINGRESOS WHERE sec = @sec";
                            DataTable dt = new DataTable();
                            using (var cmdSel = new SqlCommand(sqlSel, cn, tr))
                            {
                                cmdSel.Parameters.AddWithValue("@sec", idIngreso);
                                using (var da = new SqlDataAdapter(cmdSel))
                                {
                                    da.Fill(dt);
                                }
                            }

                            EliminarAsientoTransaccion(idIngreso, "Ventas", "Factura", cn, tr);

                            if (dt.Rows.Count == 0)
                            {
                                tr.Commit();
                                return;
                            }

                            var row = dt.Rows[0];
                            bool estado = row["estado"] != DBNull.Value && Convert.ToBoolean(row["estado"]);
                            bool anulado = row["anulados"] != DBNull.Value && Convert.ToBoolean(row["anulados"]);
                            if (!estado || anulado)
                            {
                                tr.Commit();
                                return;
                            }

                            decimal baseImp = Convert.ToDecimal(row["baseImp"]);
                            decimal valIva = Convert.ToDecimal(row["valIva"]);
                            decimal total = Math.Round(baseImp + valIva, 2);

                            if (total <= 0)
                            {
                                tr.Commit();
                                return;
                            }

                            string ruc = row["ruc"] != DBNull.Value ? row["ruc"].ToString().Trim() : "";
                            string razonSocial = row["razonSocial"] != DBNull.Value ? row["razonSocial"].ToString().Trim() : "";
                            string serie = row["serie"] != DBNull.Value ? row["serie"].ToString().Trim() : "";
                            string numFac = row["numFactura"] != DBNull.Value ? row["numFactura"].ToString().Trim() : "";
                            DateTime fecha = row["fechaEmision"] != DBNull.Value ? Convert.ToDateTime(row["fechaEmision"]) : DateTime.Today;
                            int idCli = row["idCliente"] != DBNull.Value ? Convert.ToInt32(row["idCliente"]) : 0;

                            string ctaClientes = ObtenerCuenta("VENTAS_FACTURA", "CLIENTES", "1.1.2.5.1");
                            string ctaIvaVentas = ObtenerCuenta("VENTAS_FACTURA", "IVA_VENTAS", "2.1.7.4.1");
                            string ctaVentasBase = ObtenerCuenta("VENTAS_FACTURA", "VENTAS_BASE", "4.1.2.1");

                            string descAsiento = string.Format("Venta Fac: {0}-{1} Cliente: {2}", serie, numFac, razonSocial);
                            if (descAsiento.Length > 480) descAsiento = descAsiento.Substring(0, 480);

                            int numAsiento = SiguienteNumAsiento(cn, tr);

                            // 1. Debe: Clientes Comerciales (Total)
                            InsertarLineaAsiento(cn, tr, fecha, ctaClientes, descAsiento, total, 0, idCli, idIngreso, "Factura", ruc, "Ventas", baseImp, idUser, numAsiento);

                            // 2. Haber: Venta Base (Base Imponible)
                            InsertarLineaAsiento(cn, tr, fecha, ctaVentasBase, descAsiento, 0, baseImp, idCli, idIngreso, "Factura", ruc, "Ventas", baseImp, idUser, numAsiento);

                            // 3. Haber: IVA en Ventas (Monto IVA)
                            if (valIva > 0)
                            {
                                InsertarLineaAsiento(cn, tr, fecha, ctaIvaVentas, descAsiento, 0, valIva, idCli, idIngreso, "Factura", ruc, "Ventas", valIva, idUser, numAsiento);
                            }

                            tr.Commit();
                        }
                        catch
                        {
                            tr.Rollback();
                            throw;
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine("Error ContabilizarFacturaVenta: " + ex.Message);
            }
        }

        #endregion

        #region Generación Automática: Notas de Crédito de Venta

        public static void ContabilizarNotaCreditoVenta(int idNC, int? idUser = null)
        {
            if (idNC <= 0) return;
            try
            {
                using (var cn = CrearConexion())
                {
                    cn.Open();
                    using (var tr = cn.BeginTransaction())
                    {
                        try
                        {
                            string sqlSel = @"SELECT sec, idMovimiento, idCliente, serie, numNotaCred, numFactura, fechaEmision, ruc, razonSocial, concepto,
                                                     ISNULL(base, 0) as baseImp, ISNULL(valorIva, 0) as valIva, estado
                                              FROM gtNotasCredito WHERE sec = @sec";
                            DataTable dt = new DataTable();
                            using (var cmdSel = new SqlCommand(sqlSel, cn, tr))
                            {
                                cmdSel.Parameters.AddWithValue("@sec", idNC);
                                using (var da = new SqlDataAdapter(cmdSel))
                                {
                                    da.Fill(dt);
                                }
                            }

                            EliminarAsientoTransaccion(idNC, "Ventas", "NCRED", cn, tr);

                            if (dt.Rows.Count == 0)
                            {
                                tr.Commit();
                                return;
                            }

                            var row = dt.Rows[0];
                            bool estado = row["estado"] != DBNull.Value && Convert.ToBoolean(row["estado"]);
                            if (!estado)
                            {
                                tr.Commit();
                                return;
                            }

                            decimal baseImp = Convert.ToDecimal(row["baseImp"]);
                            decimal valIva = Convert.ToDecimal(row["valIva"]);
                            decimal total = Math.Round(baseImp + valIva, 2);

                            if (total <= 0)
                            {
                                tr.Commit();
                                return;
                            }

                            string ruc = row["ruc"] != DBNull.Value ? row["ruc"].ToString().Trim() : "";
                            string razonSocial = row["razonSocial"] != DBNull.Value ? row["razonSocial"].ToString().Trim() : "";
                            string serie = row["serie"] != DBNull.Value ? row["serie"].ToString().Trim() : "";
                            string numNC = row["numNotaCred"] != DBNull.Value ? row["numNotaCred"].ToString().Trim() : "";
                            string numFac = row["numFactura"] != DBNull.Value ? row["numFactura"].ToString().Trim() : "";
                            DateTime fecha = row["fechaEmision"] != DBNull.Value ? Convert.ToDateTime(row["fechaEmision"]) : DateTime.Today;
                            int idCli = row["idCliente"] != DBNull.Value ? Convert.ToInt32(row["idCliente"]) : 0;

                            string ctaDevVentas = ObtenerCuenta("VENTAS_NC", "DEV_VENTAS", "4.1.12");
                            string ctaIvaVentas = ObtenerCuenta("VENTAS_NC", "IVA_VENTAS", "2.1.7.4.1");
                            string ctaClientes = ObtenerCuenta("VENTAS_NC", "CLIENTES", "1.1.2.5.1");

                            string descAsiento = string.Format("NC Venta: {0}-{1} Fac: {2} Cliente: {3}", serie, numNC, numFac, razonSocial);
                            if (descAsiento.Length > 480) descAsiento = descAsiento.Substring(0, 480);

                            int numAsiento = SiguienteNumAsiento(cn, tr);

                            // 1. Debe: Devoluciones sobre Ventas (Base)
                            InsertarLineaAsiento(cn, tr, fecha, ctaDevVentas, descAsiento, baseImp, 0, idCli, idNC, "NCRED", ruc, "Ventas", baseImp, idUser, numAsiento);

                            // 2. Debe: IVA sobre Ventas (reverso débito fiscal)
                            if (valIva > 0)
                            {
                                InsertarLineaAsiento(cn, tr, fecha, ctaIvaVentas, descAsiento, valIva, 0, idCli, idNC, "NCRED", ruc, "Ventas", valIva, idUser, numAsiento);
                            }

                            // 3. Haber: Clientes Comerciales (Total)
                            InsertarLineaAsiento(cn, tr, fecha, ctaClientes, descAsiento, 0, total, idCli, idNC, "NCRED", ruc, "Ventas", baseImp, idUser, numAsiento);

                            tr.Commit();
                        }
                        catch
                        {
                            tr.Rollback();
                            throw;
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine("Error ContabilizarNotaCreditoVenta: " + ex.Message);
            }
        }

        #endregion

        #region Generación Automática: Retenciones en Venta

        public static void ContabilizarRetencionVenta(int idRet, int? idUser = null)
        {
            if (idRet <= 0) return;
            try
            {
                using (var cn = CrearConexion())
                {
                    cn.Open();
                    using (var tr = cn.BeginTransaction())
                    {
                        try
                        {
                            string sqlSel = @"SELECT sec, idMovimiento, idCliente, serie, numFactura, ruc, razonSocial, numComprobRetencion, serieFac,
                                                     fechaEmision, ISNULL(valorRetRenta, 0) as valRenta, ISNULL(valorRetIva, 0) as valIva, estado
                                              FROM gtIngresoRete WHERE sec = @sec";
                            DataTable dt = new DataTable();
                            using (var cmdSel = new SqlCommand(sqlSel, cn, tr))
                            {
                                cmdSel.Parameters.AddWithValue("@sec", idRet);
                                using (var da = new SqlDataAdapter(cmdSel))
                                {
                                    da.Fill(dt);
                                }
                            }

                            EliminarAsientoTransaccion(idRet, "Ventas", "RETENCION", cn, tr);

                            if (dt.Rows.Count == 0)
                            {
                                tr.Commit();
                                return;
                            }

                            var row = dt.Rows[0];
                            bool estado = row["estado"] != DBNull.Value && Convert.ToBoolean(row["estado"]);
                            if (!estado)
                            {
                                tr.Commit();
                                return;
                            }

                            decimal valRenta = Convert.ToDecimal(row["valRenta"]);
                            decimal valIva = Convert.ToDecimal(row["valIva"]);
                            decimal totalRet = Math.Round(valRenta + valIva, 2);

                            if (totalRet <= 0)
                            {
                                tr.Commit();
                                return;
                            }

                            string ruc = row["ruc"] != DBNull.Value ? row["ruc"].ToString().Trim() : "";
                            string razonSocial = row["razonSocial"] != DBNull.Value ? row["razonSocial"].ToString().Trim() : "";
                            string numRet = row["numComprobRetencion"] != DBNull.Value ? row["numComprobRetencion"].ToString().Trim() : "";
                            string numFac = row["numFactura"] != DBNull.Value ? row["numFactura"].ToString().Trim() : "";
                            string serieFac = row["serieFac"] != DBNull.Value ? row["serieFac"].ToString().Trim() : "";
                            DateTime fecha = row["fechaEmision"] != DBNull.Value ? Convert.ToDateTime(row["fechaEmision"]) : DateTime.Today;
                            int idCli = row["idCliente"] != DBNull.Value ? Convert.ToInt32(row["idCliente"]) : 0;

                            string ctaRetRenta = ObtenerCuenta("VENTAS_RETENCION", "RET_RENTA", "1.1.5.3");
                            string ctaRetIva = ObtenerCuenta("VENTAS_RETENCION", "RET_IVA", "1.1.5.2");
                            string ctaClientes = ObtenerCuenta("VENTAS_RETENCION", "CLIENTES", "1.1.2.5.1");

                            string descAsiento = string.Format("Retención Venta Comp: {0} Fac: {1}-{2} Agente: {3}", numRet, serieFac, numFac, razonSocial);
                            if (descAsiento.Length > 480) descAsiento = descAsiento.Substring(0, 480);

                            int numAsiento = SiguienteNumAsiento(cn, tr);

                            // 1. Debe: Retención Renta
                            if (valRenta > 0)
                            {
                                InsertarLineaAsiento(cn, tr, fecha, ctaRetRenta, descAsiento, valRenta, 0, idCli, idRet, "RETENCION", ruc, "Ventas", valRenta, idUser, numAsiento);
                            }

                            // 2. Debe: Retención IVA
                            if (valIva > 0)
                            {
                                InsertarLineaAsiento(cn, tr, fecha, ctaRetIva, descAsiento, valIva, 0, idCli, idRet, "RETENCION", ruc, "Ventas", valIva, idUser, numAsiento);
                            }

                            // 3. Haber: Clientes Comerciales (Total Retenido)
                            InsertarLineaAsiento(cn, tr, fecha, ctaClientes, descAsiento, 0, totalRet, idCli, idRet, "RETENCION", ruc, "Ventas", totalRet, idUser, numAsiento);

                            tr.Commit();
                        }
                        catch
                        {
                            tr.Rollback();
                            throw;
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine("Error ContabilizarRetencionVenta: " + ex.Message);
            }
        }

        #endregion

        #region Generación Automática: Facturas de Compra

        public static void ContabilizarFacturaCompra(int idCompra, int? idUser = null)
        {
            if (idCompra <= 0) return;
            try
            {
                using (var cn = CrearConexion())
                {
                    cn.Open();
                    using (var tr = cn.BeginTransaction())
                    {
                        try
                        {
                            string sqlSel = @"SELECT sec, idMovimiento, idCliente, serie, numFactura, fechaEmision, ruc, razonSocial, concepto,
                                                     ISNULL(base, 0) as baseImp, ISNULL(valorAlIva, ISNULL(valorIva, 0)) as valIva, estado, anulados
                                              FROM GTCOMPRAS WHERE sec = @sec";
                            DataTable dt = new DataTable();
                            using (var cmdSel = new SqlCommand(sqlSel, cn, tr))
                            {
                                cmdSel.Parameters.AddWithValue("@sec", idCompra);
                                using (var da = new SqlDataAdapter(cmdSel))
                                {
                                    da.Fill(dt);
                                }
                            }

                            EliminarAsientoTransaccion(idCompra, "Compras", "Factura", cn, tr);

                            if (dt.Rows.Count == 0)
                            {
                                tr.Commit();
                                return;
                            }

                            var row = dt.Rows[0];
                            bool estado = row["estado"] != DBNull.Value && Convert.ToBoolean(row["estado"]);
                            bool anulado = row["anulados"] != DBNull.Value && Convert.ToBoolean(row["anulados"]);
                            if (!estado || anulado)
                            {
                                tr.Commit();
                                return;
                            }

                            decimal baseImp = Convert.ToDecimal(row["baseImp"]);
                            decimal valIva = Convert.ToDecimal(row["valIva"]);
                            decimal total = Math.Round(baseImp + valIva, 2);

                            if (total <= 0)
                            {
                                tr.Commit();
                                return;
                            }

                            string ruc = row["ruc"] != DBNull.Value ? row["ruc"].ToString().Trim() : "";
                            string razonSocial = row["razonSocial"] != DBNull.Value ? row["razonSocial"].ToString().Trim() : "";
                            string serie = row["serie"] != DBNull.Value ? row["serie"].ToString().Trim() : "";
                            string numFac = row["numFactura"] != DBNull.Value ? row["numFactura"].ToString().Trim() : "";
                            DateTime fecha = row["fechaEmision"] != DBNull.Value ? Convert.ToDateTime(row["fechaEmision"]) : DateTime.Today;
                            int idCli = row["idCliente"] != DBNull.Value ? Convert.ToInt32(row["idCliente"]) : 0;

                            string ctaComprasBase = ObtenerCuenta("COMPRAS_FACTURA", "COMPRAS_BASE", "5.1");
                            string ctaIvaCompras = ObtenerCuenta("COMPRAS_FACTURA", "IVA_COMPRAS", "1.1.5.1.1");
                            string ctaProveedores = ObtenerCuenta("COMPRAS_FACTURA", "PROVEEDORES", "2.1.3.1.1");

                            string descAsiento = string.Format("Compra Fac: {0}-{1} Prov: {2}", serie, numFac, razonSocial);
                            if (descAsiento.Length > 480) descAsiento = descAsiento.Substring(0, 480);

                            int numAsiento = SiguienteNumAsiento(cn, tr);

                            // 1. Debe: Gasto/Costo Compras (Base)
                            InsertarLineaAsiento(cn, tr, fecha, ctaComprasBase, descAsiento, baseImp, 0, idCli, idCompra, "Factura", ruc, "Compras", baseImp, idUser, numAsiento);

                            // 2. Debe: IVA sobre Compras (Monto IVA)
                            if (valIva > 0)
                            {
                                InsertarLineaAsiento(cn, tr, fecha, ctaIvaCompras, descAsiento, valIva, 0, idCli, idCompra, "Factura", ruc, "Compras", valIva, idUser, numAsiento);
                            }

                            // 3. Haber: Proveedores por Pagar (Total)
                            InsertarLineaAsiento(cn, tr, fecha, ctaProveedores, descAsiento, 0, total, idCli, idCompra, "Factura", ruc, "Compras", baseImp, idUser, numAsiento);

                            tr.Commit();
                        }
                        catch
                        {
                            tr.Rollback();
                            throw;
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine("Error ContabilizarFacturaCompra: " + ex.Message);
            }
        }

        #endregion

        #region Generación Automática: Notas de Crédito de Compra

        public static void ContabilizarNotaCreditoCompra(int idNC, int? idUser = null)
        {
            if (idNC <= 0) return;
            try
            {
                using (var cn = CrearConexion())
                {
                    cn.Open();
                    using (var tr = cn.BeginTransaction())
                    {
                        try
                        {
                            string sqlSel = @"SELECT sec, idMovimiento, idCliente, serie, numNotaCred, numFactura, fechaEmision, ruc, razonSocial, concepto,
                                                     ISNULL(base, 0) as baseImp, ISNULL(valorIva, 0) as valIva, estado
                                              FROM GTNOTASCREDITOCOMPRAS WHERE sec = @sec";
                            DataTable dt = new DataTable();
                            using (var cmdSel = new SqlCommand(sqlSel, cn, tr))
                            {
                                cmdSel.Parameters.AddWithValue("@sec", idNC);
                                using (var da = new SqlDataAdapter(cmdSel))
                                {
                                    da.Fill(dt);
                                }
                            }

                            EliminarAsientoTransaccion(idNC, "Compras", "NCRED", cn, tr);

                            if (dt.Rows.Count == 0)
                            {
                                tr.Commit();
                                return;
                            }

                            var row = dt.Rows[0];
                            bool estado = row["estado"] != DBNull.Value && Convert.ToBoolean(row["estado"]);
                            if (!estado)
                            {
                                tr.Commit();
                                return;
                            }

                            decimal baseImp = Convert.ToDecimal(row["baseImp"]);
                            decimal valIva = Convert.ToDecimal(row["valIva"]);
                            decimal total = Math.Round(baseImp + valIva, 2);

                            if (total <= 0)
                            {
                                tr.Commit();
                                return;
                            }

                            string ruc = row["ruc"] != DBNull.Value ? row["ruc"].ToString().Trim() : "";
                            string razonSocial = row["razonSocial"] != DBNull.Value ? row["razonSocial"].ToString().Trim() : "";
                            string serie = row["serie"] != DBNull.Value ? row["serie"].ToString().Trim() : "";
                            string numNC = row["numNotaCred"] != DBNull.Value ? row["numNotaCred"].ToString().Trim() : "";
                            string numFac = row["numFactura"] != DBNull.Value ? row["numFactura"].ToString().Trim() : "";
                            DateTime fecha = row["fechaEmision"] != DBNull.Value ? Convert.ToDateTime(row["fechaEmision"]) : DateTime.Today;
                            int idCli = row["idCliente"] != DBNull.Value ? Convert.ToInt32(row["idCliente"]) : 0;

                            string ctaProveedores = ObtenerCuenta("COMPRAS_NC", "PROVEEDORES", "2.1.3.1.1");
                            string ctaComprasBase = ObtenerCuenta("COMPRAS_NC", "COMPRAS_BASE", "5.1");
                            string ctaIvaCompras = ObtenerCuenta("COMPRAS_NC", "IVA_COMPRAS", "1.1.5.1.1");

                            string descAsiento = string.Format("NC Compra: {0}-{1} Fac: {2} Prov: {3}", serie, numNC, numFac, razonSocial);
                            if (descAsiento.Length > 480) descAsiento = descAsiento.Substring(0, 480);

                            int numAsiento = SiguienteNumAsiento(cn, tr);

                            // 1. Debe: Proveedores por Pagar (Total)
                            InsertarLineaAsiento(cn, tr, fecha, ctaProveedores, descAsiento, total, 0, idCli, idNC, "NCRED", ruc, "Compras", baseImp, idUser, numAsiento);

                            // 2. Haber: Gasto/Costo Compras (Base)
                            InsertarLineaAsiento(cn, tr, fecha, ctaComprasBase, descAsiento, 0, baseImp, idCli, idNC, "NCRED", ruc, "Compras", baseImp, idUser, numAsiento);

                            // 3. Haber: IVA sobre Compras (reverso crédito fiscal)
                            if (valIva > 0)
                            {
                                InsertarLineaAsiento(cn, tr, fecha, ctaIvaCompras, descAsiento, 0, valIva, idCli, idNC, "NCRED", ruc, "Compras", valIva, idUser, numAsiento);
                            }

                            tr.Commit();
                        }
                        catch
                        {
                            tr.Rollback();
                            throw;
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine("Error ContabilizarNotaCreditoCompra: " + ex.Message);
            }
        }

        #endregion

        #region Helper de Inserción de Línea

        private static void InsertarLineaAsiento(SqlConnection cn, SqlTransaction tr, DateTime fecha, string cuenta, string descripcion,
            decimal debe, decimal haber, int idCli, int idMovimiento, string tipo, string ruc, string origen, decimal baseVal, int? idUser, int numAsiento)
        {
            string nombreCuenta = ObtenerNombreCuenta(cuenta, cn, tr);
            string sql = @"INSERT INTO CONTASIENTOS 
                            (fecha, cuenta, movimientoTexto, numAsiento, descripcion, debe, haber, idCLi, idMovimiento, 
                             estado, observacion, asientoInicial, tipo, ruc, origen, cerrado, base, idRet, idEmpresa, idTrs, idUser, fechaRegistro)
                           VALUES
                            (@fecha, @cuenta, @movimientoTexto, @numAsiento, @descripcion, @debe, @haber, @idCLi, @idMovimiento,
                             1, '', 0, @tipo, @ruc, @origen, 0, @base, 0, 1, 1, @idUser, GETDATE())";

            using (var cmd = new SqlCommand(sql, cn, tr))
            {
                cmd.Parameters.AddWithValue("@fecha", fecha.Date);
                cmd.Parameters.AddWithValue("@cuenta", (object)cuenta ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@movimientoTexto", (object)nombreCuenta ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@numAsiento", numAsiento.ToString());
                cmd.Parameters.AddWithValue("@descripcion", (object)descripcion ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@debe", debe);
                cmd.Parameters.AddWithValue("@haber", haber);
                cmd.Parameters.AddWithValue("@idCLi", idCli > 0 ? (object)idCli : DBNull.Value);
                cmd.Parameters.AddWithValue("@idMovimiento", idMovimiento > 0 ? (object)idMovimiento : DBNull.Value);
                cmd.Parameters.AddWithValue("@tipo", (object)tipo ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@ruc", (object)ruc ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@origen", (object)origen ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@base", baseVal);
                cmd.Parameters.AddWithValue("@idUser", idUser.HasValue ? (object)idUser.Value : DBNull.Value);
                cmd.ExecuteNonQuery();
            }
        }

        #endregion

        #region Gestión de Asientos Contables (CRUD + Reversar)

        public static string ReversarAsiento(string numAsiento, int idUser, string motivo)
        {
            if (string.IsNullOrWhiteSpace(numAsiento)) return "Número de asiento no válido.";
            using (var cn = CrearConexion())
            {
                cn.Open();
                using (var tr = cn.BeginTransaction(IsolationLevel.Serializable))
                {
                    try
                    {
                        string res = ReversarAsientoEnTransaccion(cn, tr, numAsiento, idUser, motivo);
                        if (!res.StartsWith("OK:"))
                        {
                            tr.Rollback();
                            return res;
                        }
                        tr.Commit();
                        return res;
                    }
                    catch (Exception ex)
                    {
                        try { tr.Rollback(); } catch { }
                        return "Error al reversar asiento: " + ex.Message;
                    }
                }
            }
        }

        public static string ReversarAsientoEnTransaccion(SqlConnection cn, SqlTransaction tr, string numAsiento, int idUser, string motivo)
        {
            if (cn == null) throw new ArgumentNullException(nameof(cn));
            if (tr == null) throw new ArgumentNullException(nameof(tr));
            if (string.IsNullOrWhiteSpace(numAsiento)) return "Número de asiento no válido.";

            string sqlSel = @"SELECT * FROM CONTASIENTOS WITH (UPDLOCK, HOLDLOCK) WHERE numAsiento = @num AND estado = 1 AND ISNULL(cerrado, 0) = 0";
            DataTable dt = new DataTable();
            using (var cmd = new SqlCommand(sqlSel, cn, tr))
            {
                cmd.Parameters.AddWithValue("@num", numAsiento.Trim());
                using (var da = new SqlDataAdapter(cmd)) da.Fill(dt);
            }

            if (dt.Rows.Count == 0)
            {
                return "El asiento no existe o ya está inactivo/reversado.";
            }

            int nuevoNum = SiguienteNumAsiento(cn, tr);
            DateTime fechaHoy = DateTime.Today;

            foreach (DataRow r in dt.Rows)
            {
                string cta = r["cuenta"] != DBNull.Value ? r["cuenta"].ToString() : "";
                string desc = "REVERSO Asiento #" + numAsiento + (!string.IsNullOrWhiteSpace(motivo) ? " - " + motivo : "");
                if (desc.Length > 480) desc = desc.Substring(0, 480);
                decimal d = r["debe"] != DBNull.Value ? Convert.ToDecimal(r["debe"]) : 0m;
                decimal h = r["haber"] != DBNull.Value ? Convert.ToDecimal(r["haber"]) : 0m;
                int idCli = r["idCLi"] != DBNull.Value ? Convert.ToInt32(r["idCLi"]) : 0;
                int idMov = r["idMovimiento"] != DBNull.Value ? Convert.ToInt32(r["idMovimiento"]) : 0;
                string ruc = r["ruc"] != DBNull.Value ? r["ruc"].ToString() : "";
                string orig = r["origen"] != DBNull.Value ? r["origen"].ToString() : "Ajuste";
                decimal b = r["base"] != DBNull.Value ? Convert.ToDecimal(r["base"]) : 0m;

                // Invertir Debe y Haber
                InsertarLineaAsiento(cn, tr, fechaHoy, cta, desc, h, d, idCli, idMov, "Reverso", ruc, orig, b, idUser, nuevoNum);
            }

            // Marcar original como cerrado / reversado únicamente cuando ya se insertó el contra-asiento
            string sqlUpd = "UPDATE CONTASIENTOS SET cerrado = 1, observacion = @obs WHERE numAsiento = @num AND estado = 1 AND ISNULL(cerrado, 0) = 0";
            using (var cmdUpd = new SqlCommand(sqlUpd, cn, tr))
            {
                cmdUpd.Parameters.AddWithValue("@obs", "Reversado por Asiento #" + nuevoNum);
                cmdUpd.Parameters.AddWithValue("@num", numAsiento.Trim());
                if (cmdUpd.ExecuteNonQuery() != dt.Rows.Count)
                    throw new InvalidOperationException("El asiento original cambió durante la reversión.");
            }

            return "OK:" + nuevoNum;
        }

        public static string EliminarAsiento(string numAsiento)
        {
            if (string.IsNullOrWhiteSpace(numAsiento)) return "Número de asiento no válido.";
            try
            {
                using (var cn = CrearConexion())
                {
                    cn.Open();
                    string sql = "UPDATE CONTASIENTOS SET estado = 0, observacion = 'Eliminado el ' + CONVERT(varchar, GETDATE(), 120) WHERE numAsiento = @num";
                    using (var cmd = new SqlCommand(sql, cn))
                    {
                        cmd.Parameters.AddWithValue("@num", numAsiento.Trim());
                        int rows = cmd.ExecuteNonQuery();
                        if (rows > 0) return "OK";
                        return "No se encontró el asiento especificado.";
                    }
                }
            }
            catch (Exception ex)
            {
                return "Error al eliminar asiento: " + ex.Message;
            }
        }

        public static string GuardarAsientoManual(string numAsientoExistente, DateTime fecha, string concepto, string ruc, List<LineaAsientoDto> lineas, int? idUser)
        {
            if (lineas == null || lineas.Count < 2)
            {
                return "Un asiento contable debe tener al menos dos líneas.";
            }

            decimal sumDebe = Math.Round(lineas.Sum(l => l.Debe), 2);
            decimal sumHaber = Math.Round(lineas.Sum(l => l.Haber), 2);

            if (Math.Abs(sumDebe - sumHaber) > 0.01m)
            {
                return string.Format("El asiento no está cuadrado. Total Debe: {0:N2}, Total Haber: {1:N2}, Diferencia: {2:N2}", sumDebe, sumHaber, Math.Abs(sumDebe - sumHaber));
            }

            using (var cn = CrearConexion())
            {
                cn.Open();
                using (var tr = cn.BeginTransaction())
                {
                    try
                    {
                        int num = 0;
                        if (!string.IsNullOrWhiteSpace(numAsientoExistente) && int.TryParse(numAsientoExistente, out int nParsed) && nParsed > 0)
                        {
                            num = nParsed;
                            string sqlDel = "DELETE FROM CONTASIENTOS WHERE numAsiento = @num";
                            using (var cmdDel = new SqlCommand(sqlDel, cn, tr))
                            {
                                cmdDel.Parameters.AddWithValue("@num", num.ToString());
                                cmdDel.ExecuteNonQuery();
                            }
                        }
                        else
                        {
                            num = SiguienteNumAsiento(cn, tr);
                        }

                        foreach (var l in lineas)
                        {
                            if (string.IsNullOrWhiteSpace(l.Cuenta)) continue;
                            if (l.Debe == 0 && l.Haber == 0) continue;

                            string desc = !string.IsNullOrWhiteSpace(l.Descripcion) ? l.Descripcion : concepto;
                            if (desc.Length > 480) desc = desc.Substring(0, 480);

                            InsertarLineaAsiento(cn, tr, fecha, l.Cuenta.Trim(), desc, l.Debe, l.Haber, 0, 0, "Manual", ruc, "Ajuste", 0, idUser, num);
                        }

                        tr.Commit();
                        return "OK:" + num;
                    }
                    catch (Exception ex)
                    {
                        tr.Rollback();
                        return "Error al guardar asiento manual: " + ex.Message;
                    }
                }
            }
        }

        #endregion

        #region Procesamiento / Regeneración Masiva de Asientos Automáticos

        public static int ProcesarAsientosAutomaticosPeriodo(int? idMovimiento, DateTime? desde, DateTime? hasta, string modulo, int? idUser = null)
        {
            int procesados = 0;
            using (var cn = CrearConexion())
            {
                cn.Open();

                // 1. Facturas de Venta (excluye reembolsos de Bolsa cuando exista la columna esReembolso)
                if (string.IsNullOrWhiteSpace(modulo) || modulo.Equals("VENTAS", StringComparison.OrdinalIgnoreCase) || modulo.Equals("TODOS", StringComparison.OrdinalIgnoreCase))
                {
                    bool tieneEsReembolso = false;
                    using (var cmdCol = new SqlCommand("SELECT CASE WHEN COL_LENGTH('dbo.GTINGRESOS', 'esReembolso') IS NOT NULL THEN 1 ELSE 0 END;", cn))
                    {
                        tieneEsReembolso = Convert.ToInt32(cmdCol.ExecuteScalar()) == 1;
                    }
                    string sqlFac = "SELECT sec FROM GTINGRESOS WHERE estado = 1 AND ISNULL(anulados, 0) = 0"
                        + (tieneEsReembolso ? " AND ISNULL(esReembolso, 0) = 0" : "");
                    if (idMovimiento.HasValue && idMovimiento.Value > 0) sqlFac += " AND idMovimiento = " + idMovimiento.Value;
                    if (desde.HasValue) sqlFac += " AND fechaEmision >= '" + desde.Value.ToString("yyyy-MM-dd") + "'";
                    if (hasta.HasValue) sqlFac += " AND fechaEmision <= '" + hasta.Value.ToString("yyyy-MM-dd") + "'";

                    List<int> ids = new List<int>();
                    using (var cmd = new SqlCommand(sqlFac, cn))
                    using (var dr = cmd.ExecuteReader())
                    {
                        while (dr.Read()) ids.Add(Convert.ToInt32(dr[0]));
                    }
                    foreach (int id in ids)
                    {
                        ContabilizarFacturaVenta(id, idUser);
                        procesados++;
                    }

                    // 2. Notas de crédito venta
                    string sqlNC = "SELECT sec FROM gtNotasCredito WHERE estado = 1";
                    if (idMovimiento.HasValue && idMovimiento.Value > 0) sqlNC += " AND idMovimiento = " + idMovimiento.Value;
                    if (desde.HasValue) sqlNC += " AND fechaEmision >= '" + desde.Value.ToString("yyyy-MM-dd") + "'";
                    if (hasta.HasValue) sqlNC += " AND fechaEmision <= '" + hasta.Value.ToString("yyyy-MM-dd") + "'";

                    List<int> idsNC = new List<int>();
                    using (var cmd = new SqlCommand(sqlNC, cn))
                    using (var dr = cmd.ExecuteReader())
                    {
                        while (dr.Read()) idsNC.Add(Convert.ToInt32(dr[0]));
                    }
                    foreach (int id in idsNC)
                    {
                        ContabilizarNotaCreditoVenta(id, idUser);
                        procesados++;
                    }

                    // 3. Retenciones venta
                    string sqlRet = "SELECT sec FROM gtIngresoRete WHERE estado = 1";
                    if (idMovimiento.HasValue && idMovimiento.Value > 0) sqlRet += " AND idMovimiento = " + idMovimiento.Value;
                    if (desde.HasValue) sqlRet += " AND fechaEmision >= '" + desde.Value.ToString("yyyy-MM-dd") + "'";
                    if (hasta.HasValue) sqlRet += " AND fechaEmision <= '" + hasta.Value.ToString("yyyy-MM-dd") + "'";

                    List<int> idsRet = new List<int>();
                    using (var cmd = new SqlCommand(sqlRet, cn))
                    using (var dr = cmd.ExecuteReader())
                    {
                        while (dr.Read()) idsRet.Add(Convert.ToInt32(dr[0]));
                    }
                    foreach (int id in idsRet)
                    {
                        ContabilizarRetencionVenta(id, idUser);
                        procesados++;
                    }
                }

                // 4. Facturas de Compra
                if (string.IsNullOrWhiteSpace(modulo) || modulo.Equals("COMPRAS", StringComparison.OrdinalIgnoreCase) || modulo.Equals("TODOS", StringComparison.OrdinalIgnoreCase))
                {
                    string sqlCom = "SELECT sec FROM GTCOMPRAS WHERE estado = 1 AND ISNULL(anulados, 0) = 0";
                    if (idMovimiento.HasValue && idMovimiento.Value > 0) sqlCom += " AND idMovimiento = " + idMovimiento.Value;
                    if (desde.HasValue) sqlCom += " AND fechaEmision >= '" + desde.Value.ToString("yyyy-MM-dd") + "'";
                    if (hasta.HasValue) sqlCom += " AND fechaEmision <= '" + hasta.Value.ToString("yyyy-MM-dd") + "'";

                    List<int> idsCom = new List<int>();
                    using (var cmd = new SqlCommand(sqlCom, cn))
                    using (var dr = cmd.ExecuteReader())
                    {
                        while (dr.Read()) idsCom.Add(Convert.ToInt32(dr[0]));
                    }
                    foreach (int id in idsCom)
                    {
                        ContabilizarFacturaCompra(id, idUser);
                        procesados++;
                    }

                    // 5. Notas de crédito compra
                    string sqlNCC = "SELECT sec FROM GTNOTASCREDITOCOMPRAS WHERE estado = 1";
                    if (idMovimiento.HasValue && idMovimiento.Value > 0) sqlNCC += " AND idMovimiento = " + idMovimiento.Value;
                    if (desde.HasValue) sqlNCC += " AND fechaEmision >= '" + desde.Value.ToString("yyyy-MM-dd") + "'";
                    if (hasta.HasValue) sqlNCC += " AND fechaEmision <= '" + hasta.Value.ToString("yyyy-MM-dd") + "'";

                    List<int> idsNCC = new List<int>();
                    using (var cmd = new SqlCommand(sqlNCC, cn))
                    using (var dr = cmd.ExecuteReader())
                    {
                        while (dr.Read()) idsNCC.Add(Convert.ToInt32(dr[0]));
                    }
                    foreach (int id in idsNCC)
                    {
                        ContabilizarNotaCreditoCompra(id, idUser);
                        procesados++;
                    }
                }
            }
            return procesados;
        }

        #endregion
    }

    [Serializable]
    public class LineaAsientoDto
    {
        public int Sec { get; set; }
        public string Cuenta { get; set; }
        public string MovimientoTexto { get; set; }
        public string Descripcion { get; set; }
        public decimal Debe { get; set; }
        public decimal Haber { get; set; }
    }
}
