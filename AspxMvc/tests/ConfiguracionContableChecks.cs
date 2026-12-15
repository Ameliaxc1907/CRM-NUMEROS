using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Linq;
using System.Threading.Tasks;
using AspxMvc.Clases;
using AspxMvc.GestionTributaria;

namespace ConfiguracionContableTests
{
    internal static class Program
    {
        private static int _checks = 0;

        private static void Check(bool cond, string msg)
        {
            if (!cond) throw new Exception("FALLO CHECK: " + msg);
            _checks++;
            Console.WriteLine("  [OK] " + msg);
        }

        private static void ExecSql(string cs, string sql)
        {
            using (var cn = new SqlConnection(cs))
            {
                cn.Open();
                using (var cmd = new SqlCommand(sql, cn))
                {
                    cmd.ExecuteNonQuery();
                }
            }
        }

        private static object ScalarSql(string cs, string sql)
        {
            using (var cn = new SqlConnection(cs))
            {
                cn.Open();
                using (var cmd = new SqlCommand(sql, cn))
                {
                    return cmd.ExecuteScalar();
                }
            }
        }

        private static int Main(string[] args)
        {
            if (args != null && args.Any(a => string.Equals(a, "--unit", StringComparison.OrdinalIgnoreCase)))
            {
                return RunUnitChecks();
            }

            string server = (args != null && args.Length > 0 && !string.IsNullOrWhiteSpace(args[0]))
                ? args[0]
                : @"(localdb)\MSSQLLocalDB";
            string dbName = "TestConfigContable_" + Guid.NewGuid().ToString("N").Substring(0, 10);
            string masterCs = "Server=" + server + ";Database=master;Integrated Security=True;TrustServerCertificate=True;";
            string testCs = "Server=" + server + ";Database=" + dbName + ";Integrated Security=True;TrustServerCertificate=True;";

            try
            {
                Console.WriteLine("=== Pruebas locales aisladas de Configuración Contable (LocalDB) ===");
                ExecSql(masterCs, "CREATE DATABASE [" + dbName + "];");

                ExecSql(testCs, @"
CREATE TABLE dbo.CONTNUMASIENTO (numAsiento INT NOT NULL);
INSERT INTO dbo.CONTNUMASIENTO (numAsiento) VALUES (100);

CREATE TABLE dbo.CONTPLANCUENTAS (
    codigo NVARCHAR(50) NOT NULL,
    cuenta NVARCHAR(250) NOT NULL,
    fuente NVARCHAR(50) NULL,
    estado BIT NULL
);
INSERT INTO dbo.CONTPLANCUENTAS (codigo, cuenta, fuente, estado) VALUES
('1.1.2.5.1', 'CLIENTES COMERCIALES', 'PLAN_NUMEROS', 1),
('4.1.2.1', 'VENTAS SERVICIOS', 'PLAN_NUMEROS', 1),
('2.1.7.4.1', 'IVA EN VENTAS', 'PLAN_NUMEROS', 1),
('4.1.12', 'DEVOLUCIONES EN VENTAS', 'PLAN_NUMEROS', 1),
('1.1.5.3', 'RETENCION RENTA', 'PLAN_NUMEROS', 1),
('1.1.5.2', 'RETENCION IVA', 'PLAN_NUMEROS', 1),
('5.1', 'COSTOS Y GASTOS COMPRAS', 'PLAN_NUMEROS', 1),
('1.1.5.1.1', 'IVA EN COMPRAS', 'PLAN_NUMEROS', 1),
('2.1.3.1.1', 'PROVEEDORES POR PAGAR', 'PLAN_NUMEROS', 1);

CREATE TABLE dbo.CONTCONFIGASIENTOS (
    id INT IDENTITY(1,1) PRIMARY KEY,
    transaccion NVARCHAR(50) NOT NULL,
    rol NVARCHAR(50) NOT NULL,
    descripcion NVARCHAR(200) NOT NULL,
    codigoCuenta NVARCHAR(50) NOT NULL,
    naturaleza NVARCHAR(10) NOT NULL,
    activo BIT NOT NULL DEFAULT(1)
);
INSERT INTO dbo.CONTCONFIGASIENTOS (transaccion, rol, descripcion, codigoCuenta, naturaleza, activo) VALUES
('VENTAS_FACTURA', 'CLIENTES', 'Clientes', '1.1.2.5.1', 'DEBE', 1),
('VENTAS_FACTURA', 'VENTAS_BASE', 'Ventas Base', '4.1.2.1', 'HABER', 1),
('VENTAS_FACTURA', 'IVA_VENTAS', 'IVA Ventas', '2.1.7.4.1', 'HABER', 1),
('VENTAS_NC', 'DEV_VENTAS', 'Dev Ventas', '4.1.12', 'DEBE', 1),
('VENTAS_NC', 'IVA_VENTAS', 'IVA Ventas', '2.1.7.4.1', 'DEBE', 1),
('VENTAS_NC', 'CLIENTES', 'Clientes', '1.1.2.5.1', 'HABER', 1),
('VENTAS_RETENCION', 'RET_RENTA', 'Ret Renta', '1.1.5.3', 'DEBE', 1),
('VENTAS_RETENCION', 'RET_IVA', 'Ret IVA', '1.1.5.2', 'DEBE', 1),
('VENTAS_RETENCION', 'CLIENTES', 'Clientes', '1.1.2.5.1', 'HABER', 1),
('COMPRAS_FACTURA', 'COMPRAS_BASE', 'Compras Base', '5.1', 'DEBE', 1),
('COMPRAS_FACTURA', 'IVA_COMPRAS', 'IVA Compras', '1.1.5.1.1', 'DEBE', 1),
('COMPRAS_FACTURA', 'PROVEEDORES', 'Proveedores', '2.1.3.1.1', 'HABER', 1),
('COMPRAS_NC', 'PROVEEDORES', 'Proveedores', '2.1.3.1.1', 'DEBE', 1),
('COMPRAS_NC', 'COMPRAS_BASE', 'Compras Base', '5.1', 'HABER', 1),
('COMPRAS_NC', 'IVA_COMPRAS', 'IVA Compras', '1.1.5.1.1', 'HABER', 1);

CREATE TABLE dbo.CONTASIENTOS (
    sec INT IDENTITY(1,1) PRIMARY KEY,
    fecha DATETIME NULL,
    cuenta NVARCHAR(50) NULL,
    movimientoTexto NVARCHAR(250) NULL,
    numAsiento NVARCHAR(50) NULL,
    descripcion NVARCHAR(500) NULL,
    debe DECIMAL(18,2) NULL DEFAULT(0),
    haber DECIMAL(18,2) NULL DEFAULT(0),
    idCLi INT NULL,
    idMovimiento INT NULL,
    estado BIT NULL DEFAULT(1),
    observacion NVARCHAR(500) NULL,
    asientoInicial BIT NULL DEFAULT(0),
    tipo NVARCHAR(50) NULL,
    ruc NVARCHAR(20) NULL,
    origen NVARCHAR(50) NULL,
    cerrado BIT NULL DEFAULT(0),
    [base] DECIMAL(18,2) NULL DEFAULT(0),
    idRet INT NULL,
    idEmpresa INT NULL DEFAULT(1),
    idTrs INT NULL DEFAULT(1),
    idUser INT NULL,
    fechaRegistro DATETIME NULL DEFAULT(GETDATE()),
    idClasificacion INT NULL,
    formaPago NVARCHAR(50) NULL,
    tipoRelacion INT NULL
);

CREATE TABLE dbo.GTINGRESOS (
    sec INT IDENTITY(1,1) PRIMARY KEY,
    idMovimiento INT NULL,
    idCliente INT NULL,
    serie NVARCHAR(20) NULL,
    numFactura NVARCHAR(50) NULL,
    fechaEmision DATETIME NULL,
    ruc NVARCHAR(20) NULL,
    razonSocial NVARCHAR(200) NULL,
    concepto NVARCHAR(200) NULL,
    [base] DECIMAL(18,2) NULL,
    valorAlIva DECIMAL(18,2) NULL,
    valorIva DECIMAL(18,2) NULL,
    estado BIT NULL,
    anulados BIT NULL
);

CREATE TABLE dbo.gtNotasCredito (
    sec INT IDENTITY(1,1) PRIMARY KEY,
    idMovimiento INT NULL,
    idCliente INT NULL,
    serie NVARCHAR(20) NULL,
    numNotaCred NVARCHAR(50) NULL,
    numFactura NVARCHAR(50) NULL,
    serieFac NVARCHAR(20) NULL,
    fechaEmision DATETIME NULL,
    ruc NVARCHAR(20) NULL,
    razonSocial NVARCHAR(200) NULL,
    concepto NVARCHAR(200) NULL,
    [base] DECIMAL(18,2) NULL,
    valorIva DECIMAL(18,2) NULL,
    estado BIT NULL
);

CREATE TABLE dbo.gtIngresoRete (
    sec INT IDENTITY(1,1) PRIMARY KEY,
    idMovimiento INT NULL,
    idCliente INT NULL,
    serie NVARCHAR(20) NULL,
    numFactura NVARCHAR(50) NULL,
    serieFac NVARCHAR(20) NULL,
    ruc NVARCHAR(20) NULL,
    razonSocial NVARCHAR(200) NULL,
    numComprobRetencion NVARCHAR(50) NULL,
    fechaEmision DATETIME NULL,
    valorRetRenta DECIMAL(18,2) NULL,
    valorRetIva DECIMAL(18,2) NULL,
    estado BIT NULL
);

CREATE TABLE dbo.GTCOMPRAS (
    sec INT IDENTITY(1,1) PRIMARY KEY,
    idMovimiento INT NULL,
    idCliente INT NULL,
    serie NVARCHAR(20) NULL,
    numFactura NVARCHAR(50) NULL,
    fechaEmision DATETIME NULL,
    ruc NVARCHAR(20) NULL,
    razonSocial NVARCHAR(200) NULL,
    concepto NVARCHAR(200) NULL,
    [base] DECIMAL(18,2) NULL,
    valorAlIva DECIMAL(18,2) NULL,
    valorIva DECIMAL(18,2) NULL,
    estado BIT NULL,
    anulados BIT NULL
);

CREATE TABLE dbo.GTNOTASCREDITOCOMPRAS (
    sec INT IDENTITY(1,1) PRIMARY KEY,
    idMovimiento INT NULL,
    idCliente INT NULL,
    serie NVARCHAR(20) NULL,
    numNotaCred NVARCHAR(50) NULL,
    numFactura NVARCHAR(50) NULL,
    serieFac NVARCHAR(20) NULL,
    fechaEmision DATETIME NULL,
    ruc NVARCHAR(20) NULL,
    razonSocial NVARCHAR(200) NULL,
    concepto NVARCHAR(200) NULL,
    [base] DECIMAL(18,2) NULL,
    valorIva DECIMAL(18,2) NULL,
    estado BIT NULL
);

INSERT INTO dbo.GTINGRESOS (idMovimiento, idCliente, serie, numFactura, fechaEmision, ruc, razonSocial, concepto, [base], valorAlIva, valorIva, estado, anulados) VALUES
(9001, 10, '001-001', '000001', '2026-12-01', '1790010010001', 'CLIENTE PENDIENTE SA', 'Servicios', 100.00, 15.00, 15.00, 1, 0),
(9002, 11, '001-001', '000002', '2026-12-02', '1790010020001', 'CLIENTE CONTABILIZADO SA', 'Servicios', 200.00, 30.00, 30.00, 1, 0),
(9003, 12, '001-001', '000003', '2026-12-03', '1790010030001', 'CLIENTE ANULADO SA', 'Servicios', 50.00, 7.50, 7.50, 1, 1),
(9004, 13, '001-001', '000004', '2026-12-04', '1790010040001', 'CLIENTE REVERSADO SA', 'Servicios', 300.00, 45.00, 45.00, 1, 0),
(9005, 14, '001-001', '000005', '2026-12-05', '1790010050001', 'CLIENTE CONCURRENCIA SA', 'Servicios', 400.00, 60.00, 60.00, 1, 0),
(9006, 15, '001-001', '000006', '2026-12-06', '1790010060001', 'CLIENTE REGRESION SA', 'Servicios', 120.00, 18.00, 18.00, 1, 0);

INSERT INTO dbo.CONTASIENTOS (fecha, cuenta, movimientoTexto, numAsiento, descripcion, debe, haber, idCLi, idMovimiento, estado, observacion, asientoInicial, tipo, ruc, origen, cerrado, [base], idUser)
VALUES
('2026-12-02', '1.1.2.5.1', 'CLIENTES COMERCIALES', '50', 'Venta Fac 2', 230.00, 0.00, 11, 2, 1, '', 0, 'Factura', '1790010020001', 'Ventas', 0, 200.00, 1),
('2026-12-02', '4.1.2.1', 'VENTAS SERVICIOS', '50', 'Venta Fac 2', 0.00, 200.00, 11, 2, 1, '', 0, 'Factura', '1790010020001', 'Ventas', 0, 200.00, 1),
('2026-12-02', '2.1.7.4.1', 'IVA EN VENTAS', '50', 'Venta Fac 2', 0.00, 30.00, 11, 2, 1, '', 0, 'Factura', '1790010020001', 'Ventas', 0, 30.00, 1);

INSERT INTO dbo.CONTASIENTOS (fecha, cuenta, movimientoTexto, numAsiento, descripcion, debe, haber, idCLi, idMovimiento, estado, observacion, asientoInicial, tipo, ruc, origen, cerrado, [base], idUser)
VALUES
('2026-12-04', '1.1.2.5.1', 'CLIENTES COMERCIALES', '51', 'Venta Fac 4', 345.00, 0.00, 13, 4, 1, 'Reversado por Asiento #52', 0, 'Factura', '1790010040001', 'Ventas', 1, 300.00, 1),
('2026-12-04', '4.1.2.1', 'VENTAS SERVICIOS', '51', 'Venta Fac 4', 0.00, 345.00, 13, 4, 1, 'Reversado por Asiento #52', 0, 'Factura', '1790010040001', 'Ventas', 1, 300.00, 1);

INSERT INTO dbo.gtNotasCredito (idMovimiento, idCliente, serie, numNotaCred, numFactura, serieFac, fechaEmision, ruc, razonSocial, concepto, [base], valorIva, estado)
VALUES (9101, 20, '001-001', 'NC-001', '000001', '001-001', '2026-12-07', '1790020010001', 'CLIENTE NC SA', 'Descuento', 50.00, 7.50, 1);

INSERT INTO dbo.gtIngresoRete (idMovimiento, idCliente, serie, numFactura, serieFac, ruc, razonSocial, numComprobRetencion, fechaEmision, valorRetRenta, valorRetIva, estado)
VALUES (9201, 21, '001-001', '000001', '001-001', '1790030010001', 'AGENTE RET SA', 'RET-001', '2026-12-08', 10.00, 5.00, 1);

INSERT INTO dbo.GTCOMPRAS (idMovimiento, idCliente, serie, numFactura, fechaEmision, ruc, razonSocial, concepto, [base], valorAlIva, valorIva, estado, anulados)
VALUES (9301, 30, '002-001', 'C-0001', '2026-12-09', '1790040010001', 'PROVEEDOR UNO SA', 'Compra insumos', 150.00, 22.50, 22.50, 1, 0);

INSERT INTO dbo.GTNOTASCREDITOCOMPRAS (idMovimiento, idCliente, serie, numNotaCred, numFactura, serieFac, fechaEmision, ruc, razonSocial, concepto, [base], valorIva, estado)
VALUES (9401, 31, '002-001', 'NCC-001', 'C-0001', '002-001', '2026-12-10', '1790040020001', 'PROVEEDOR DOS SA', 'Devolución compra', 40.00, 6.00, 1);
");

                ContabilidadTributariaService.CadenaConexionPersonalizada = testCs;

                // Consulta inicial y clasificación
                var resumen = ConfiguracionContableService.ConsultarMovimientos(new FiltroMovimientosContables());
                Check(resumen.TotalContabilizados == 1, "Escenario 2: Detecta 1 movimiento contabilizado (Factura venta sec=2)");
                Check(resumen.TotalReversados == 1, "Escenario 8: Detecta 1 movimiento reversado (Factura venta sec=4)");
                Check(resumen.TotalAnulados == 1, "Escenario 7: Detecta 1 movimiento anulado (Factura venta sec=3)");
                Check(resumen.TotalPendientes == 7, "Escenarios 1,3,4,5,6: Detecta 7 movimientos pendientes elegibles");

                var mRev = resumen.Movimientos.First(m => m.TipoCodigo == TiposMovimientoContable.VentasFactura && m.Sec == 4);
                Check(mRev.EstadoCodigo == "REVERSADO" && !mRev.PuedeGenerar, "Escenario 8: Reversado no permite generación");

                var mAnu = resumen.Movimientos.First(m => m.TipoCodigo == TiposMovimientoContable.VentasFactura && m.Sec == 3);
                Check(mAnu.EstadoCodigo == "ANULADO" && !mAnu.PuedeGenerar, "Escenario 7: Anulado no permite generación");

                // 1, 3, 4, 5, 6: Generación individual de los 5 tipos
                var r1 = ConfiguracionContableService.GenerarAsientoFaltanteSeguro(TiposMovimientoContable.VentasFactura, 1, 77, "contador.test");
                Check(r1.Exito && r1.LineasInsertadas == 3 && r1.TotalDebe == 115.00m && r1.TotalHaber == 115.00m, "Escenario 1 & 13: Factura venta generada y cuadrada (USD 115.00)");

                var r3 = ConfiguracionContableService.GenerarAsientoFaltanteSeguro(TiposMovimientoContable.VentasNotaCredito, 1, 77, "contador.test");
                Check(r3.Exito && r3.LineasInsertadas == 3 && r3.TotalDebe == 57.50m && r3.TotalHaber == 57.50m, "Escenario 3: Nota crédito venta generada (USD 57.50)");

                var r4 = ConfiguracionContableService.GenerarAsientoFaltanteSeguro(TiposMovimientoContable.VentasRetencion, 1, 77, "contador.test");
                Check(r4.Exito && r4.LineasInsertadas == 3 && r4.TotalDebe == 15.00m && r4.TotalHaber == 15.00m, "Escenario 4: Retención venta generada (USD 15.00)");

                var r5 = ConfiguracionContableService.GenerarAsientoFaltanteSeguro(TiposMovimientoContable.ComprasFactura, 1, 77, "contador.test");
                Check(r5.Exito && r5.LineasInsertadas == 3 && r5.TotalDebe == 172.50m && r5.TotalHaber == 172.50m, "Escenario 5: Factura compra generada (USD 172.50)");

                var r6 = ConfiguracionContableService.GenerarAsientoFaltanteSeguro(TiposMovimientoContable.ComprasNotaCredito, 1, 77, "contador.test");
                Check(r6.Exito && r6.LineasInsertadas == 3 && r6.TotalDebe == 46.00m && r6.TotalHaber == 46.00m, "Escenario 6: Nota crédito compra generada (USD 46.00)");

                // 14: Usuario, fechaRegistro y trazabilidad
                int userSaved = Convert.ToInt32(ScalarSql(testCs, "SELECT TOP 1 idUser FROM dbo.CONTASIENTOS WHERE numAsiento = '" + r1.NumAsiento + "'"));
                string obsSaved = Convert.ToString(ScalarSql(testCs, "SELECT TOP 1 observacion FROM dbo.CONTASIENTOS WHERE numAsiento = '" + r1.NumAsiento + "'"));
                object fechaSaved = ScalarSql(testCs, "SELECT TOP 1 fechaRegistro FROM dbo.CONTASIENTOS WHERE numAsiento = '" + r1.NumAsiento + "'");
                Check(userSaved == 77 && obsSaved.Contains("Configuración Contable") && fechaSaved != DBNull.Value, "Escenario 14: idUser=77, fechaRegistro y trazabilidad guardados");

                // 12: Prevención de duplicados
                var rDup1 = ConfiguracionContableService.GenerarAsientoFaltanteSeguro(TiposMovimientoContable.VentasFactura, 1, 77, "contador.test");
                Check(!rDup1.Exito && rDup1.BloqueadoPorDuplicado && rDup1.CodigoResultado == "YA_CONTABILIZADO", "Escenario 12: Bloqueo de duplicado en reintento");

                var rDup2 = ConfiguracionContableService.GenerarAsientoFaltanteSeguro(TiposMovimientoContable.VentasFactura, 2, 77, "contador.test");
                Check(!rDup2.Exito && rDup2.BloqueadoPorDuplicado && rDup2.NumAsiento == "50", "Escenario 2 & 12: No sobrescribe ni duplica asiento existente #50");

                // 8b y 7b: Bloqueo directo en reversado y anulado
                var rRevTry = ConfiguracionContableService.GenerarAsientoFaltanteSeguro(TiposMovimientoContable.VentasFactura, 4, 77, "contador.test");
                Check(!rRevTry.Exito && rRevTry.BloqueadoPorReverso && rRevTry.CodigoResultado == "REVERSADO_BLOQUEADO", "Escenario 8: Intento directo sobre reversado bloqueado");

                var rAnuTry = ConfiguracionContableService.GenerarAsientoFaltanteSeguro(TiposMovimientoContable.VentasFactura, 3, 77, "contador.test");
                Check(!rAnuTry.Exito && rAnuTry.CodigoResultado == "NO_ELEGIBLE_ANULADO", "Escenario 7: Intento directo sobre anulado rechazado");

                // 11: Concurrencia (5 hilos simultáneos sobre sec=5)
                var tasks = new List<Task<ResultadoGeneracionAsiento>>();
                for (int i = 0; i < 5; i++)
                {
                    tasks.Add(Task.Run(() => ConfiguracionContableService.GenerarAsientoFaltanteSeguro(TiposMovimientoContable.VentasFactura, 5, 88, "paralelo")));
                }
                Task.WaitAll(tasks.ToArray());
                int exitosos = tasks.Count(t => t.Result.Exito);
                int asientosSec5 = Convert.ToInt32(ScalarSql(testCs, "SELECT COUNT(DISTINCT numAsiento) FROM dbo.CONTASIENTOS WHERE idMovimiento = 5 AND origen = 'Ventas' AND tipo = 'Factura' AND estado = 1"));
                Check(exitosos == 1 && asientosSec5 == 1, "Escenario 11: Concurrencia (5 hilos) -> exactamente 1 asiento generado, 0 duplicados");

                // 9: Parametrización incompleta
                ExecSql(testCs, "UPDATE dbo.CONTCONFIGASIENTOS SET activo = 0 WHERE transaccion = 'COMPRAS_FACTURA' AND rol = 'PROVEEDORES';");
                ExecSql(testCs, "INSERT INTO dbo.GTCOMPRAS (idMovimiento, idCliente, serie, numFactura, fechaEmision, ruc, razonSocial, concepto, [base], valorAlIva, valorIva, estado, anulados) VALUES (9302, 32, '002-001', 'C-0002', '2026-12-11', '1790040030001', 'PROV SIN CONFIG', 'Prueba', 80.00, 12.00, 12.00, 1, 0);");
                var rSinCfg = ConfiguracionContableService.GenerarAsientoFaltanteSeguro(TiposMovimientoContable.ComprasFactura, 2, 77, "contador.test");
                int asientosSinCfg = Convert.ToInt32(ScalarSql(testCs, "SELECT COUNT(*) FROM dbo.CONTASIENTOS WHERE idMovimiento = 2 AND origen = 'Compras' AND tipo = 'Factura'"));
                Check(!rSinCfg.Exito && rSinCfg.CodigoResultado == "PARAMETRIZACION_INCOMPLETA" && asientosSinCfg == 0, "Escenario 9: Parametrización incompleta bloqueada sin registros parciales");

                // 10: Error durante la generación -> rollback completo
                ExecSql(testCs, "UPDATE dbo.CONTCONFIGASIENTOS SET activo = 1 WHERE transaccion = 'COMPRAS_FACTURA' AND rol = 'PROVEEDORES';");
                ExecSql(testCs, "CREATE TRIGGER dbo.TR_TEST_FAIL_ASIENTO ON dbo.CONTASIENTOS AFTER INSERT AS BEGIN IF EXISTS (SELECT 1 FROM inserted WHERE idMovimiento = 2 AND origen = 'Compras') RAISERROR('Fallo simulado de BD', 16, 1); END;");
                var rErr = ConfiguracionContableService.GenerarAsientoFaltanteSeguro(TiposMovimientoContable.ComprasFactura, 2, 77, "contador.test");
                int asientosErr = Convert.ToInt32(ScalarSql(testCs, "SELECT COUNT(*) FROM dbo.CONTASIENTOS WHERE idMovimiento = 2 AND origen = 'Compras' AND tipo = 'Factura'"));
                Check(!rErr.Exito && rErr.CodigoResultado == "ERROR_EXCEPCION" && asientosErr == 0, "Escenario 10: Error en BD ejecuta rollback y no deja registros parciales");
                ExecSql(testCs, "DROP TRIGGER dbo.TR_TEST_FAIL_ASIENTO;");

                // 15: Menú (SidebarOrden)
                Check(SidebarOrden.EsRutaContable("~/GestionTributaria/ConfiguracionContable.aspx"), "Escenario 15: SidebarOrden.EsRutaContable reconoce ConfiguracionContable.aspx");
                var dtMenu = new DataTable();
                dtMenu.Columns.Add("id");
                dtMenu.Columns.Add("padre");
                dtMenu.Columns.Add("descripcion");
                dtMenu.Columns.Add("url");
                dtMenu.Columns.Add("tipo");
                var rowMenu = dtMenu.NewRow();
                rowMenu["id"] = "999";
                rowMenu["padre"] = "102";
                rowMenu["descripcion"] = "CONFIGURACIÓN CONTABLE";
                rowMenu["url"] = "~/GestionTributaria/ConfiguracionContable.aspx";
                rowMenu["tipo"] = "CONTA";
                dtMenu.Rows.Add(rowMenu);
                Check(SidebarOrden.EsMenuContable(rowMenu), "Escenario 15: SidebarOrden.EsMenuContable reconoce el nuevo submenú");

                // 16: Permisos
                Check(PostLiquidacionIvaService.EsRolContabilidad(6), "Escenario 16: Perfil 6 autorizado");
                Check(PostLiquidacionIvaService.EsRolContabilidad(16), "Escenario 16: Perfil 16 autorizado");
                Check(!PostLiquidacionIvaService.EsRolContabilidad(2), "Escenario 16: Perfil Comercial (2) denegado");
                Check(!PostLiquidacionIvaService.EsRolContabilidad(14), "Escenario 16: Perfil Cobranzas (14) denegado");

                // Regresión: proceso automático original intacto
                ContabilidadTributariaService.ContabilizarFacturaVenta(6, 77);
                int regLineas = Convert.ToInt32(ScalarSql(testCs, "SELECT COUNT(*) FROM dbo.CONTASIENTOS WHERE idMovimiento = 6 AND origen = 'Ventas' AND tipo = 'Factura' AND estado = 1"));
                Check(regLineas == 3, "Regresión: ContabilidadTributariaService.ContabilizarFacturaVenta intacto (3 líneas)");

                Console.WriteLine();
                Console.WriteLine("TODOS LOS CHECKS PASARON EXITOSAMENTE (" + _checks + " / " + _checks + ").");
                return 0;
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine("ERROR: " + ex);
                return 1;
            }
            finally
            {
                try
                {
                    ExecSql(masterCs, "IF DB_ID('" + dbName + "') IS NOT NULL BEGIN ALTER DATABASE [" + dbName + "] SET SINGLE_USER WITH ROLLBACK IMMEDIATE; DROP DATABASE [" + dbName + "]; END");
                }
                catch { }
            }
        }

        private static int RunUnitChecks()
        {
            try
            {
                Console.WriteLine("=== Pruebas unitarias en memoria de Configuración Contable ===");

                // 1. Catálogo cerrado de 5 tipos
                Check(TiposMovimientoContable.Todos.Count == 5, "Catálogo contiene exactamente los 5 tipos aprobados");
                Check(TiposMovimientoContable.Obtener("VENTAS_FACTURA").TablaOrigen == "GTINGRESOS"
                    && TiposMovimientoContable.Obtener("VENTAS_FACTURA").Origen == "Ventas"
                    && TiposMovimientoContable.Obtener("VENTAS_FACTURA").Tipo == "Factura", "Mapeo GTINGRESOS -> (Ventas, Factura)");
                Check(TiposMovimientoContable.Obtener("VENTAS_NC").TablaOrigen == "gtNotasCredito"
                    && TiposMovimientoContable.Obtener("VENTAS_NC").Origen == "Ventas"
                    && TiposMovimientoContable.Obtener("VENTAS_NC").Tipo == "NCRED", "Mapeo gtNotasCredito -> (Ventas, NCRED)");
                Check(TiposMovimientoContable.Obtener("VENTAS_RETENCION").TablaOrigen == "gtIngresoRete"
                    && TiposMovimientoContable.Obtener("VENTAS_RETENCION").Origen == "Ventas"
                    && TiposMovimientoContable.Obtener("VENTAS_RETENCION").Tipo == "RETENCION", "Mapeo gtIngresoRete -> (Ventas, RETENCION)");
                Check(TiposMovimientoContable.Obtener("COMPRAS_FACTURA").TablaOrigen == "GTCOMPRAS"
                    && TiposMovimientoContable.Obtener("COMPRAS_FACTURA").Origen == "Compras"
                    && TiposMovimientoContable.Obtener("COMPRAS_FACTURA").Tipo == "Factura", "Mapeo GTCOMPRAS -> (Compras, Factura)");
                Check(TiposMovimientoContable.Obtener("COMPRAS_NC").TablaOrigen == "GTNOTASCREDITOCOMPRAS"
                    && TiposMovimientoContable.Obtener("COMPRAS_NC").Origen == "Compras"
                    && TiposMovimientoContable.Obtener("COMPRAS_NC").Tipo == "NCRED", "Mapeo GTNOTASCREDITOCOMPRAS -> (Compras, NCRED)");
                Check(TiposMovimientoContable.Obtener("COMPRAS_LEGADO") == null, "Tipos excluidos no son aceptados");

                // 2. Validación de rechazo inmediato de parámetros inválidos en GenerarAsientoFaltanteSeguro
                var rInvTipo = ConfiguracionContableService.GenerarAsientoFaltanteSeguro("PAGO_LIQUIDACION", 1, 77);
                Check(!rInvTipo.Exito && rInvTipo.CodigoResultado == "TIPO_INVALIDO", "Rechaza tipos fuera del alcance aprobado");

                var rInvId = ConfiguracionContableService.GenerarAsientoFaltanteSeguro(TiposMovimientoContable.VentasFactura, 0, 77);
                Check(!rInvId.Exito && rInvId.CodigoResultado == "ID_INVALIDO", "Rechaza sec <= 0");

                // 3. Validación SQL generada y reglas de evaluación vía reflexión
                var flags = System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic;
                var mSql = typeof(ConfiguracionContableService).GetMethod("ConstruirSqlConsultaTipo", flags);
                foreach (var def in TiposMovimientoContable.Todos)
                {
                    string sql = (string)mSql.Invoke(null, new object[] { def, new FiltroMovimientosContables(), 100 });
                    Check(sql.Contains("a.idMovimiento = m.sec") && sql.Contains("a.origen = @origen") && sql.Contains("a.tipo = @tipo"),
                        "SQL de " + def.Codigo + " enlaza por (a.idMovimiento = m.sec, origen, tipo)");
                }

                // 4. Menú (SidebarOrden)
                Check(SidebarOrden.EsRutaContable("~/GestionTributaria/ConfiguracionContable.aspx"), "SidebarOrden.EsRutaContable reconoce ConfiguracionContable.aspx");
                Check(!SidebarOrden.EsRutaContable("~/GestionTributaria/OtraPantalla.aspx"), "SidebarOrden.EsRutaContable no marca rutas ajenas");

                var dtMenu = new DataTable();
                dtMenu.Columns.Add("id"); dtMenu.Columns.Add("padre"); dtMenu.Columns.Add("descripcion"); dtMenu.Columns.Add("url"); dtMenu.Columns.Add("tipo");
                var rowMenu = dtMenu.NewRow();
                rowMenu["id"] = "999"; rowMenu["padre"] = "102"; rowMenu["descripcion"] = "CONFIGURACIÓN CONTABLE";
                rowMenu["url"] = "~/GestionTributaria/ConfiguracionContable.aspx"; rowMenu["tipo"] = "CONTA";
                dtMenu.Rows.Add(rowMenu);
                Check(SidebarOrden.EsMenuContable(rowMenu), "SidebarOrden.EsMenuContable reconoce Configuración Contable");

                // 5. Permisos
                Check(PostLiquidacionIvaService.EsRolContabilidad(6), "Perfil 6 (Contabilidad) autorizado");
                Check(PostLiquidacionIvaService.EsRolContabilidad(16), "Perfil 16 (Contabilidad) autorizado");
                Check(!PostLiquidacionIvaService.EsRolContabilidad(2), "Perfil 2 (Comercial) denegado");
                Check(!PostLiquidacionIvaService.EsRolContabilidad(14), "Perfil 14 (Cobranzas) denegado");

                // 6. Reglas de UI (cero Telerik, SweetAlert2)
                string aspx = System.IO.File.ReadAllText(@"GestionTributaria\ConfiguracionContable.aspx");
                Check(!aspx.Contains("telerik:") && !aspx.Contains("RadGrid") && !aspx.Contains("RadComboBox"), "ConfiguracionContable.aspx tiene cero controles Telerik");
                Check(aspx.Contains("sweetalert2@11") && aspx.Contains("Swal.fire"), "ConfiguracionContable.aspx usa SweetAlert2");

                Console.WriteLine();
                Console.WriteLine("TODOS LOS CHECKS UNITARIOS PASARON (" + _checks + " / " + _checks + ").");
                return 0;
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine("ERROR: " + ex);
                return 1;
            }
        }
    }
}
