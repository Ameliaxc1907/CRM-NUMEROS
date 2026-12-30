using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Diagnostics;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Threading;

namespace AspxMvc.Clases
{
    public enum EstadoContabilizacionMovimiento
    {
        Contabilizado,
        Pendiente,
        Reversado,
        Anulado,
        Error
    }

    public static class TiposMovimientoContable
    {
        public const string VentasFactura = "VENTAS_FACTURA";
        public const string VentasNotaCredito = "VENTAS_NC";
        public const string VentasRetencion = "VENTAS_RETENCION";
        public const string ComprasFactura = "COMPRAS_FACTURA";
        public const string ComprasNotaCredito = "COMPRAS_NC";

        public static readonly IReadOnlyList<DefinicionTipoMovimiento> Todos = new List<DefinicionTipoMovimiento>
        {
            new DefinicionTipoMovimiento(VentasFactura, "Factura de venta", "GTINGRESOS", "Ventas", "Factura"),
            new DefinicionTipoMovimiento(VentasNotaCredito, "Nota de crédito de venta", "gtNotasCredito", "Ventas", "NCRED"),
            new DefinicionTipoMovimiento(VentasRetencion, "Retención en venta", "gtIngresoRete", "Ventas", "RETENCION"),
            new DefinicionTipoMovimiento(ComprasFactura, "Factura de compra", "GTCOMPRAS", "Compras", "Factura"),
            new DefinicionTipoMovimiento(ComprasNotaCredito, "Nota de crédito de compra", "GTNOTASCREDITOCOMPRAS", "Compras", "NCRED")
        };

        public static DefinicionTipoMovimiento Obtener(string codigo)
        {
            if (string.IsNullOrWhiteSpace(codigo)) return null;
            return Todos.FirstOrDefault(t => string.Equals(t.Codigo, codigo.Trim(), StringComparison.OrdinalIgnoreCase));
        }
    }

    public sealed class DefinicionTipoMovimiento
    {
        public DefinicionTipoMovimiento(string codigo, string nombre, string tablaOrigen, string origen, string tipo)
        {
            Codigo = codigo;
            Nombre = nombre;
            TablaOrigen = tablaOrigen;
            Origen = origen;
            Tipo = tipo;
        }

        public string Codigo { get; }
        public string Nombre { get; }
        public string TablaOrigen { get; }
        public string Origen { get; }
        public string Tipo { get; }
    }

    public sealed class FiltroMovimientosContables
    {
        public string TipoMovimiento { get; set; }
        public string Estado { get; set; }
        public DateTime? FechaDesde { get; set; }
        public DateTime? FechaHasta { get; set; }
        public string Busqueda { get; set; }
        public int MaxRegistrosPorTabla { get; set; } = 300;
    }

    [Serializable]
    public sealed class MovimientoContableItem
    {
        public int Sec { get; set; }
        public int IdTramite { get; set; }
        public int IdCliente { get; set; }
        public string TipoCodigo { get; set; }
        public string TipoNombre { get; set; }
        public string TablaOrigen { get; set; }
        public string OrigenContable { get; set; }
        public string TipoContable { get; set; }
        public DateTime? FechaMovimiento { get; set; }
        public string Referencia { get; set; }
        public string Ruc { get; set; }
        public string EntidadRelacionada { get; set; }
        public string Concepto { get; set; }
        public decimal BaseImponible { get; set; }
        public decimal ValorImpuesto { get; set; }
        public decimal ValorTotal { get; set; }
        public bool EstadoActivo { get; set; }
        public bool Anulado { get; set; }
        public EstadoContabilizacionMovimiento EstadoContabilizacion { get; set; }
        public string EstadoCodigo { get; set; }
        public string EstadoEtiqueta { get; set; }
        public string NumAsiento { get; set; }
        public string NumAsientoReversado { get; set; }
        public string NumAsientoEliminado { get; set; }
        public string CausaDiagnostico { get; set; }
        public bool PuedeGenerar { get; set; }
    }

    public sealed class ResumenConsultaMovimientos
    {
        public List<MovimientoContableItem> Movimientos { get; set; } = new List<MovimientoContableItem>();
        public int TotalEvaluados { get; set; }
        public int TotalContabilizados { get; set; }
        public int TotalPendientes { get; set; }
        public int TotalReversados { get; set; }
        public int TotalAnulados { get; set; }
        public int TotalErrores { get; set; }
    }

    [Serializable]
    public sealed class ResultadoGeneracionAsiento
    {
        public bool Exito { get; set; }
        public bool BloqueadoPorDuplicado { get; set; }
        public bool BloqueadoPorReverso { get; set; }
        public string CodigoResultado { get; set; }
        public string Mensaje { get; set; }
        public string TipoMovimiento { get; set; }
        public int SecMovimiento { get; set; }
        public string NumAsiento { get; set; }
        public int LineasInsertadas { get; set; }
        public decimal TotalDebe { get; set; }
        public decimal TotalHaber { get; set; }
        public int UsuarioId { get; set; }
        public string UsuarioNombre { get; set; }
        public DateTime FechaOperacion { get; set; }
    }

    [Serializable]
    public sealed class DetalleAsientoContable
    {
        public string NumAsiento { get; set; }
        public DateTime? Fecha { get; set; }
        public string Origen { get; set; }
        public string Tipo { get; set; }
        public string Ruc { get; set; }
        public string Descripcion { get; set; }
        public string Observacion { get; set; }
        public bool Activo { get; set; }
        public bool Cerrado { get; set; }
        public decimal TotalDebe { get; set; }
        public decimal TotalHaber { get; set; }
        public List<LineaAsientoDto> Lineas { get; set; } = new List<LineaAsientoDto>();
    }

    /// <summary>
    /// Servicio aislado para Configuración Contable (auditoría de asientos faltantes y generación segura individual).
    /// No altera los métodos existentes de ContabilidadTributariaService ni sobrescribe asientos previos.
    /// </summary>
    public static class ConfiguracionContableService
    {
        private static readonly ConcurrentDictionary<string, object> BloqueosPorMovimiento =
            new ConcurrentDictionary<string, object>(StringComparer.OrdinalIgnoreCase);

        private sealed class LineaContableCalculada
        {
            public string Rol { get; set; }
            public string Cuenta { get; set; }
            public decimal Debe { get; set; }
            public decimal Haber { get; set; }
            public decimal BaseVal { get; set; }
        }

        private sealed class DatosMovimientoOrigen
        {
            public int Sec { get; set; }
            public int IdTramite { get; set; }
            public int IdCliente { get; set; }
            public DateTime? FechaEmision { get; set; }
            public string Serie { get; set; }
            public string NumDocumento { get; set; }
            public string NumFacturaRef { get; set; }
            public string SerieFacRef { get; set; }
            public string Ruc { get; set; }
            public string RazonSocial { get; set; }
            public string Concepto { get; set; }
            public decimal MontoBase { get; set; }
            public decimal MontoSecundario { get; set; }
            public bool Estado { get; set; }
            public bool Anulado { get; set; }
            public decimal Total => Math.Round(MontoBase + MontoSecundario, 2);
        }

        private static SqlConnection CrearConexion()
        {
            return new SqlConnection(ContabilidadTributariaService.ObtenerCadenaConexion());
        }

        #region Consulta y Diagnóstico

        public static ResumenConsultaMovimientos ConsultarMovimientos(FiltroMovimientosContables filtro)
        {
            if (filtro == null) filtro = new FiltroMovimientosContables();
            int top = filtro.MaxRegistrosPorTabla > 0 ? Math.Min(filtro.MaxRegistrosPorTabla, 1000) : 300;

            var tiposAConsultar = string.IsNullOrWhiteSpace(filtro.TipoMovimiento)
                ? TiposMovimientoContable.Todos.ToList()
                : TiposMovimientoContable.Todos
                    .Where(t => string.Equals(t.Codigo, filtro.TipoMovimiento.Trim(), StringComparison.OrdinalIgnoreCase))
                    .ToList();

            var resumen = new ResumenConsultaMovimientos();
            var todos = new List<MovimientoContableItem>();

            using (var cn = CrearConexion())
            {
                cn.Open();

                var configCuentas = CargarMapaConfiguracion(cn, null);
                var cuentasValidas = CargarCuentasActivas(cn, null);

                foreach (var def in tiposAConsultar)
                {
                    var items = ConsultarPorTipo(cn, def, filtro, top, configCuentas, cuentasValidas);
                    todos.AddRange(items);
                }
            }

            // Ordenar cronológicamente descendente y por sec descendente
            todos = todos
                .OrderByDescending(m => m.FechaMovimiento ?? DateTime.MinValue)
                .ThenByDescending(m => m.Sec)
                .ToList();

            resumen.TotalEvaluados = todos.Count;
            resumen.TotalContabilizados = todos.Count(m => m.EstadoContabilizacion == EstadoContabilizacionMovimiento.Contabilizado);
            resumen.TotalPendientes = todos.Count(m => m.EstadoContabilizacion == EstadoContabilizacionMovimiento.Pendiente);
            resumen.TotalReversados = todos.Count(m => m.EstadoContabilizacion == EstadoContabilizacionMovimiento.Reversado);
            resumen.TotalAnulados = todos.Count(m => m.EstadoContabilizacion == EstadoContabilizacionMovimiento.Anulado);
            resumen.TotalErrores = todos.Count(m => m.EstadoContabilizacion == EstadoContabilizacionMovimiento.Error);

            if (!string.IsNullOrWhiteSpace(filtro.Estado))
            {
                string est = filtro.Estado.Trim().ToUpperInvariant();
                todos = todos.Where(m => string.Equals(m.EstadoCodigo, est, StringComparison.OrdinalIgnoreCase)).ToList();
            }

            resumen.Movimientos = todos;
            return resumen;
        }

        private static List<MovimientoContableItem> ConsultarPorTipo(
            SqlConnection cn,
            DefinicionTipoMovimiento def,
            FiltroMovimientosContables filtro,
            int top,
            Dictionary<string, Dictionary<string, string>> configCuentas,
            HashSet<string> cuentasValidas)
        {
            var lista = new List<MovimientoContableItem>();
            string sql = ConstruirSqlConsultaTipo(def, filtro, top);

            using (var cmd = new SqlCommand(sql, cn))
            {
                cmd.Parameters.Add("@origen", SqlDbType.NVarChar, 50).Value = def.Origen;
                cmd.Parameters.Add("@tipo", SqlDbType.NVarChar, 50).Value = def.Tipo;

                if (filtro.FechaDesde.HasValue)
                    cmd.Parameters.Add("@desde", SqlDbType.DateTime).Value = filtro.FechaDesde.Value.Date;
                if (filtro.FechaHasta.HasValue)
                    cmd.Parameters.Add("@hasta", SqlDbType.DateTime).Value = filtro.FechaHasta.Value.Date.AddDays(1).AddSeconds(-1);
                if (!string.IsNullOrWhiteSpace(filtro.Busqueda))
                    cmd.Parameters.Add("@busqueda", SqlDbType.NVarChar, 200).Value = "%" + filtro.Busqueda.Trim() + "%";

                using (var dr = cmd.ExecuteReader())
                {
                    while (dr.Read())
                    {
                        var datos = LeerDatosOrigenDesdeReader(dr, def.Codigo);
                        string numVigente = dr["numAsientoVigente"] != DBNull.Value ? dr["numAsientoVigente"].ToString().Trim() : null;
                        string numReversado = dr["numAsientoReversado"] != DBNull.Value ? dr["numAsientoReversado"].ToString().Trim() : null;
                        string numEliminado = dr["numAsientoEliminado"] != DBNull.Value ? dr["numAsientoEliminado"].ToString().Trim() : null;
                        int lineasVigentes = dr["lineasVigentes"] != DBNull.Value ? Convert.ToInt32(dr["lineasVigentes"]) : 0;
                        decimal debeVigente = dr["debeVigente"] != DBNull.Value ? Convert.ToDecimal(dr["debeVigente"]) : 0m;
                        decimal haberVigente = dr["haberVigente"] != DBNull.Value ? Convert.ToDecimal(dr["haberVigente"]) : 0m;

                        var item = EvaluarMovimiento(
                            def,
                            datos,
                            numVigente,
                            numReversado,
                            numEliminado,
                            lineasVigentes,
                            debeVigente,
                            haberVigente,
                            configCuentas,
                            cuentasValidas);

                        lista.Add(item);
                    }
                }
            }

            return lista;
        }

        private static string ConstruirSqlConsultaTipo(DefinicionTipoMovimiento def, FiltroMovimientosContables filtro, int top)
        {
            string selectOrigen;
            string tabla;
            string filtroBusquedaSql;

            switch (def.Codigo)
            {
                case TiposMovimientoContable.VentasFactura:
                    tabla = "GTINGRESOS";
                    selectOrigen = @"
                        m.sec,
                        ISNULL(m.idMovimiento, 0) AS idTramite,
                        ISNULL(m.idCliente, 0) AS idCliente,
                        m.fechaEmision,
                        ISNULL(m.serie, '') AS serie,
                        ISNULL(m.numFactura, '') AS numDocumento,
                        '' AS numFacturaRef,
                        '' AS serieFacRef,
                        ISNULL(m.ruc, '') AS ruc,
                        ISNULL(m.razonSocial, '') AS razonSocial,
                        ISNULL(m.concepto, '') AS concepto,
                        ISNULL(m.[base], 0) AS montoBase,
                        ISNULL(m.valorAlIva, ISNULL(m.valorIva, 0)) AS montoSecundario,
                        CAST(ISNULL(m.estado, 0) AS BIT) AS estado,
                        CAST(ISNULL(m.anulados, 0) AS BIT) AS anulado";
                    filtroBusquedaSql = @"(CAST(m.sec AS NVARCHAR(20)) LIKE @busqueda
                        OR ISNULL(m.serie, '') + '-' + ISNULL(m.numFactura, '') LIKE @busqueda
                        OR ISNULL(m.numFactura, '') LIKE @busqueda
                        OR ISNULL(m.ruc, '') LIKE @busqueda
                        OR ISNULL(m.razonSocial, '') LIKE @busqueda
                        OR ISNULL(av.numAsiento, '') LIKE @busqueda
                        OR ISNULL(ar.numAsiento, '') LIKE @busqueda)";
                    break;

                case TiposMovimientoContable.VentasNotaCredito:
                    tabla = "gtNotasCredito";
                    selectOrigen = @"
                        m.sec,
                        ISNULL(m.idMovimiento, 0) AS idTramite,
                        ISNULL(m.idCliente, 0) AS idCliente,
                        m.fechaEmision,
                        ISNULL(m.serie, '') AS serie,
                        ISNULL(m.numNotaCred, '') AS numDocumento,
                        ISNULL(m.numFactura, '') AS numFacturaRef,
                        ISNULL(m.serieFac, '') AS serieFacRef,
                        ISNULL(m.ruc, '') AS ruc,
                        ISNULL(m.razonSocial, '') AS razonSocial,
                        ISNULL(m.concepto, '') AS concepto,
                        ISNULL(m.[base], 0) AS montoBase,
                        ISNULL(m.valorIva, 0) AS montoSecundario,
                        CAST(ISNULL(m.estado, 0) AS BIT) AS estado,
                        CAST(0 AS BIT) AS anulado";
                    filtroBusquedaSql = @"(CAST(m.sec AS NVARCHAR(20)) LIKE @busqueda
                        OR ISNULL(m.serie, '') + '-' + ISNULL(m.numNotaCred, '') LIKE @busqueda
                        OR ISNULL(m.numNotaCred, '') LIKE @busqueda
                        OR ISNULL(m.numFactura, '') LIKE @busqueda
                        OR ISNULL(m.ruc, '') LIKE @busqueda
                        OR ISNULL(m.razonSocial, '') LIKE @busqueda
                        OR ISNULL(av.numAsiento, '') LIKE @busqueda
                        OR ISNULL(ar.numAsiento, '') LIKE @busqueda)";
                    break;

                case TiposMovimientoContable.VentasRetencion:
                    tabla = "gtIngresoRete";
                    selectOrigen = @"
                        m.sec,
                        ISNULL(m.idMovimiento, 0) AS idTramite,
                        ISNULL(m.idCliente, 0) AS idCliente,
                        m.fechaEmision,
                        ISNULL(m.serie, '') AS serie,
                        ISNULL(m.numComprobRetencion, '') AS numDocumento,
                        ISNULL(m.numFactura, '') AS numFacturaRef,
                        ISNULL(m.serieFac, '') AS serieFacRef,
                        ISNULL(m.ruc, '') AS ruc,
                        ISNULL(m.razonSocial, '') AS razonSocial,
                        '' AS concepto,
                        ISNULL(m.valorRetRenta, 0) AS montoBase,
                        ISNULL(m.valorRetIva, 0) AS montoSecundario,
                        CAST(ISNULL(m.estado, 0) AS BIT) AS estado,
                        CAST(0 AS BIT) AS anulado";
                    filtroBusquedaSql = @"(CAST(m.sec AS NVARCHAR(20)) LIKE @busqueda
                        OR ISNULL(m.numComprobRetencion, '') LIKE @busqueda
                        OR ISNULL(m.serieFac, '') + '-' + ISNULL(m.numFactura, '') LIKE @busqueda
                        OR ISNULL(m.numFactura, '') LIKE @busqueda
                        OR ISNULL(m.ruc, '') LIKE @busqueda
                        OR ISNULL(m.razonSocial, '') LIKE @busqueda
                        OR ISNULL(av.numAsiento, '') LIKE @busqueda
                        OR ISNULL(ar.numAsiento, '') LIKE @busqueda)";
                    break;

                case TiposMovimientoContable.ComprasFactura:
                    tabla = "GTCOMPRAS";
                    selectOrigen = @"
                        m.sec,
                        ISNULL(m.idMovimiento, 0) AS idTramite,
                        ISNULL(m.idCliente, 0) AS idCliente,
                        m.fechaEmision,
                        ISNULL(m.serie, '') AS serie,
                        ISNULL(m.numFactura, '') AS numDocumento,
                        '' AS numFacturaRef,
                        '' AS serieFacRef,
                        ISNULL(m.ruc, '') AS ruc,
                        ISNULL(m.razonSocial, '') AS razonSocial,
                        ISNULL(m.concepto, '') AS concepto,
                        ISNULL(m.[base], 0) AS montoBase,
                        ISNULL(m.valorAlIva, ISNULL(m.valorIva, 0)) AS montoSecundario,
                        CAST(ISNULL(m.estado, 0) AS BIT) AS estado,
                        CAST(ISNULL(m.anulados, 0) AS BIT) AS anulado";
                    filtroBusquedaSql = @"(CAST(m.sec AS NVARCHAR(20)) LIKE @busqueda
                        OR ISNULL(m.serie, '') + '-' + ISNULL(m.numFactura, '') LIKE @busqueda
                        OR ISNULL(m.numFactura, '') LIKE @busqueda
                        OR ISNULL(m.ruc, '') LIKE @busqueda
                        OR ISNULL(m.razonSocial, '') LIKE @busqueda
                        OR ISNULL(av.numAsiento, '') LIKE @busqueda
                        OR ISNULL(ar.numAsiento, '') LIKE @busqueda)";
                    break;

                case TiposMovimientoContable.ComprasNotaCredito:
                    tabla = "GTNOTASCREDITOCOMPRAS";
                    selectOrigen = @"
                        m.sec,
                        ISNULL(m.idMovimiento, 0) AS idTramite,
                        ISNULL(m.idCliente, 0) AS idCliente,
                        m.fechaEmision,
                        ISNULL(m.serie, '') AS serie,
                        ISNULL(m.numNotaCred, '') AS numDocumento,
                        ISNULL(m.numFactura, '') AS numFacturaRef,
                        ISNULL(m.serieFac, '') AS serieFacRef,
                        ISNULL(m.ruc, '') AS ruc,
                        ISNULL(m.razonSocial, '') AS razonSocial,
                        ISNULL(m.concepto, '') AS concepto,
                        ISNULL(m.[base], 0) AS montoBase,
                        ISNULL(m.valorIva, 0) AS montoSecundario,
                        CAST(ISNULL(m.estado, 0) AS BIT) AS estado,
                        CAST(0 AS BIT) AS anulado";
                    filtroBusquedaSql = @"(CAST(m.sec AS NVARCHAR(20)) LIKE @busqueda
                        OR ISNULL(m.serie, '') + '-' + ISNULL(m.numNotaCred, '') LIKE @busqueda
                        OR ISNULL(m.numNotaCred, '') LIKE @busqueda
                        OR ISNULL(m.numFactura, '') LIKE @busqueda
                        OR ISNULL(m.ruc, '') LIKE @busqueda
                        OR ISNULL(m.razonSocial, '') LIKE @busqueda
                        OR ISNULL(av.numAsiento, '') LIKE @busqueda
                        OR ISNULL(ar.numAsiento, '') LIKE @busqueda)";
                    break;

                default:
                    throw new ArgumentException("Tipo de movimiento no soportado: " + def.Codigo);
            }

            var sb = new StringBuilder();
            sb.AppendFormat(@"
                SELECT TOP ({0})
                    {1},
                    av.numAsiento AS numAsientoVigente,
                    ISNULL(av.lineas, 0) AS lineasVigentes,
                    ISNULL(av.totalDebe, 0) AS debeVigente,
                    ISNULL(av.totalHaber, 0) AS haberVigente,
                    ar.numAsiento AS numAsientoReversado,
                    ae.numAsiento AS numAsientoEliminado
                FROM dbo.{2} m
                OUTER APPLY (
                    SELECT TOP 1
                        a.numAsiento,
                        COUNT(*) AS lineas,
                        SUM(ISNULL(a.debe, 0)) AS totalDebe,
                        SUM(ISNULL(a.haber, 0)) AS totalHaber
                    FROM dbo.CONTASIENTOS a
                    WHERE a.idMovimiento = m.sec
                      AND a.origen = @origen
                      AND a.tipo = @tipo
                      AND a.estado = 1
                      AND ISNULL(a.cerrado, 0) = 0
                    GROUP BY a.numAsiento
                    ORDER BY MAX(a.sec) DESC
                ) av
                OUTER APPLY (
                    SELECT TOP 1 a.numAsiento
                    FROM dbo.CONTASIENTOS a
                    WHERE a.idMovimiento = m.sec
                      AND a.origen = @origen
                      AND a.tipo = @tipo
                      AND a.estado = 1
                      AND ISNULL(a.cerrado, 0) = 1
                    ORDER BY a.sec DESC
                ) ar
                OUTER APPLY (
                    SELECT TOP 1 a.numAsiento
                    FROM dbo.CONTASIENTOS a
                    WHERE a.idMovimiento = m.sec
                      AND a.origen = @origen
                      AND a.tipo = @tipo
                      AND ISNULL(a.estado, 0) = 0
                    ORDER BY a.sec DESC
                ) ae
                WHERE 1 = 1 ", top, selectOrigen, tabla);

            if (filtro.FechaDesde.HasValue)
                sb.Append(" AND m.fechaEmision >= @desde ");
            if (filtro.FechaHasta.HasValue)
                sb.Append(" AND m.fechaEmision <= @hasta ");
            if (!string.IsNullOrWhiteSpace(filtro.Busqueda))
                sb.Append(" AND " + filtroBusquedaSql);

            sb.Append(" ORDER BY m.fechaEmision DESC, m.sec DESC;");
            return sb.ToString();
        }

        private static MovimientoContableItem EvaluarMovimiento(
            DefinicionTipoMovimiento def,
            DatosMovimientoOrigen datos,
            string numVigente,
            string numReversado,
            string numEliminado,
            int lineasVigentes,
            decimal debeVigente,
            decimal haberVigente,
            Dictionary<string, Dictionary<string, string>> configCuentas,
            HashSet<string> cuentasValidas)
        {
            var item = new MovimientoContableItem
            {
                Sec = datos.Sec,
                IdTramite = datos.IdTramite,
                IdCliente = datos.IdCliente,
                TipoCodigo = def.Codigo,
                TipoNombre = def.Nombre,
                TablaOrigen = def.TablaOrigen,
                OrigenContable = def.Origen,
                TipoContable = def.Tipo,
                FechaMovimiento = datos.FechaEmision,
                Referencia = FormatearReferencia(def.Codigo, datos),
                Ruc = datos.Ruc,
                EntidadRelacionada = datos.RazonSocial,
                Concepto = datos.Concepto,
                BaseImponible = datos.MontoBase,
                ValorImpuesto = datos.MontoSecundario,
                ValorTotal = datos.Total,
                EstadoActivo = datos.Estado,
                Anulado = datos.Anulado,
                NumAsiento = numVigente,
                NumAsientoReversado = numReversado,
                NumAsientoEliminado = numEliminado,
                PuedeGenerar = false
            };

            // 1. Contabilizado (asiento vigente)
            if (!string.IsNullOrWhiteSpace(numVigente))
            {
                if (lineasVigentes < 2 || Math.Abs(debeVigente - haberVigente) > 0.01m)
                {
                    item.EstadoContabilizacion = EstadoContabilizacionMovimiento.Error;
                    item.EstadoCodigo = "ERROR";
                    item.EstadoEtiqueta = "Error";
                    item.CausaDiagnostico = string.Format(
                        CultureInfo.InvariantCulture,
                        "Asiento #{0} presenta inconsistencia (líneas: {1}, Debe: {2:N2}, Haber: {3:N2}). Revisar en Asientos Contables.",
                        numVigente, lineasVigentes, debeVigente, haberVigente);
                    return item;
                }

                item.EstadoContabilizacion = EstadoContabilizacionMovimiento.Contabilizado;
                item.EstadoCodigo = "CONTABILIZADO";
                item.EstadoEtiqueta = "Contabilizado";
                item.CausaDiagnostico = "Asiento contable vigente.";
                return item;
            }

            // 2. Reversado / No elegible (asiento original con cerrado = 1)
            if (!string.IsNullOrWhiteSpace(numReversado))
            {
                item.EstadoContabilizacion = EstadoContabilizacionMovimiento.Reversado;
                item.EstadoCodigo = "REVERSADO";
                item.EstadoEtiqueta = "Reversado / No elegible";
                item.NumAsiento = numReversado;
                item.CausaDiagnostico = string.Format("El asiento original #{0} fue reversado (cerrado=1). No se permite regenerar.", numReversado);
                return item;
            }

            // 3. Anulado / No elegible según reglas de negocio del origen
            if (!datos.Estado)
            {
                item.EstadoContabilizacion = EstadoContabilizacionMovimiento.Anulado;
                item.EstadoCodigo = "ANULADO";
                item.EstadoEtiqueta = "Anulado / No elegible";
                item.CausaDiagnostico = "Movimiento inactivo (estado = 0). No corresponde contabilización.";
                return item;
            }

            if (datos.Anulado)
            {
                item.EstadoContabilizacion = EstadoContabilizacionMovimiento.Anulado;
                item.EstadoCodigo = "ANULADO";
                item.EstadoEtiqueta = "Anulado / No elegible";
                item.CausaDiagnostico = "Movimiento marcado como anulado (anulados = 1). No corresponde contabilización.";
                return item;
            }

            if (datos.MontoBase < 0 || datos.MontoSecundario < 0)
            {
                item.EstadoContabilizacion = EstadoContabilizacionMovimiento.Error;
                item.EstadoCodigo = "ERROR";
                item.EstadoEtiqueta = "Error";
                item.CausaDiagnostico = "Valores negativos inconsistentes en el movimiento de origen.";
                return item;
            }

            if (datos.Total <= 0)
            {
                item.EstadoContabilizacion = EstadoContabilizacionMovimiento.Anulado;
                item.EstadoCodigo = "ANULADO";
                item.EstadoEtiqueta = "Anulado / No elegible";
                item.CausaDiagnostico = "Valor total igual a 0.00. Según las reglas vigentes no genera asiento.";
                return item;
            }

            // 4. Validar parametrización contable (CONTCONFIGASIENTOS + CONTPLANCUENTAS)
            string errorConfig;
            var lineas = ConstruirLineasAsiento(def.Codigo, datos, configCuentas, cuentasValidas, out errorConfig);
            if (!string.IsNullOrEmpty(errorConfig) || lineas.Count < 2)
            {
                item.EstadoContabilizacion = EstadoContabilizacionMovimiento.Error;
                item.EstadoCodigo = "ERROR";
                item.EstadoEtiqueta = "Error";
                item.CausaDiagnostico = errorConfig ?? "No se pudieron determinar las líneas contables para el movimiento.";
                return item;
            }

            // 5. Pendiente de contabilización (elegible)
            item.EstadoContabilizacion = EstadoContabilizacionMovimiento.Pendiente;
            item.EstadoCodigo = "PENDIENTE";
            item.EstadoEtiqueta = "Pendiente de contabilización";
            item.PuedeGenerar = true;
            item.CausaDiagnostico = !string.IsNullOrWhiteSpace(numEliminado)
                ? string.Format("El asiento previo #{0} fue anulado/eliminado (estado=0). Movimiento elegible para contabilizar.", numEliminado)
                : "Sin asiento asociado en CONTASIENTOS (posible carga masiva/SRI, registro histórico o fallo previo).";
            return item;
        }

        #endregion

        #region Generación Segura Individual (Anti-duplicados + Transaccional)

        public static ResultadoGeneracionAsiento GenerarAsientoFaltanteSeguro(string tipoMovimientoCodigo, int secMovimiento, int usuarioId, string usuarioNombre = null)
        {
            var resultado = new ResultadoGeneracionAsiento
            {
                Exito = false,
                TipoMovimiento = tipoMovimientoCodigo,
                SecMovimiento = secMovimiento,
                UsuarioId = usuarioId,
                UsuarioNombre = string.IsNullOrWhiteSpace(usuarioNombre) ? ("Usuario #" + usuarioId) : usuarioNombre.Trim(),
                FechaOperacion = DateTime.Now
            };

            var def = TiposMovimientoContable.Obtener(tipoMovimientoCodigo);
            if (def == null)
            {
                resultado.CodigoResultado = "TIPO_INVALIDO";
                resultado.Mensaje = "Tipo de movimiento no autorizado para contabilización.";
                RegistrarTraza(resultado);
                return resultado;
            }

            if (secMovimiento <= 0)
            {
                resultado.CodigoResultado = "ID_INVALIDO";
                resultado.Mensaje = "Identificador de movimiento (sec) no válido.";
                RegistrarTraza(resultado);
                return resultado;
            }

            string claveBloqueo = string.Format(CultureInfo.InvariantCulture, "{0}|{1}|{2}", def.Origen, def.Tipo, secMovimiento);
            object lockObj = BloqueosPorMovimiento.GetOrAdd(claveBloqueo, _ => new object());
            bool lockAdquirido = false;

            try
            {
                Monitor.TryEnter(lockObj, TimeSpan.FromSeconds(10), ref lockAdquirido);
                if (!lockAdquirido)
                {
                    resultado.CodigoResultado = "CONCURRENCIA";
                    resultado.Mensaje = "Ya existe una generación en curso para este movimiento. Intente nuevamente en unos segundos.";
                    RegistrarTraza(resultado);
                    return resultado;
                }

                using (var cn = CrearConexion())
                {
                    cn.Open();
                    using (var tr = cn.BeginTransaction(IsolationLevel.Serializable))
                    {
                        try
                        {
                            // 1 y 2. Bloquear y verificar en CONTASIENTOS con UPDLOCK, HOLDLOCK
                            string sqlCheck = @"
                                SELECT TOP 1 numAsiento, ISNULL(cerrado, 0) AS cerrado
                                FROM dbo.CONTASIENTOS WITH (UPDLOCK, HOLDLOCK)
                                WHERE idMovimiento = @sec
                                  AND origen = @origen
                                  AND tipo = @tipo
                                  AND estado = 1
                                ORDER BY CASE WHEN ISNULL(cerrado, 0) = 0 THEN 0 ELSE 1 END, sec DESC;";

                            string numExistente = null;
                            bool esCerrado = false;
                            using (var cmdCheck = new SqlCommand(sqlCheck, cn, tr))
                            {
                                cmdCheck.Parameters.Add("@sec", SqlDbType.Int).Value = secMovimiento;
                                cmdCheck.Parameters.Add("@origen", SqlDbType.NVarChar, 50).Value = def.Origen;
                                cmdCheck.Parameters.Add("@tipo", SqlDbType.NVarChar, 50).Value = def.Tipo;
                                using (var dr = cmdCheck.ExecuteReader())
                                {
                                    if (dr.Read())
                                    {
                                        numExistente = dr["numAsiento"] != DBNull.Value ? dr["numAsiento"].ToString().Trim() : "";
                                        esCerrado = dr["cerrado"] != DBNull.Value && Convert.ToBoolean(dr["cerrado"]);
                                    }
                                }
                            }

                            // 3. Comprobar que no exista asiento vigente
                            if (!string.IsNullOrEmpty(numExistente) && !esCerrado)
                            {
                                tr.Rollback();
                                resultado.BloqueadoPorDuplicado = true;
                                resultado.NumAsiento = numExistente;
                                resultado.CodigoResultado = "YA_CONTABILIZADO";
                                resultado.Mensaje = string.Format("Operación cancelada: el movimiento ya posee el asiento contable vigente #{0}.", numExistente);
                                RegistrarTraza(resultado);
                                return resultado;
                            }

                            // 4. Comprobar que no exista asiento reversado (cerrado = 1)
                            if (!string.IsNullOrEmpty(numExistente) && esCerrado)
                            {
                                tr.Rollback();
                                resultado.BloqueadoPorReverso = true;
                                resultado.NumAsiento = numExistente;
                                resultado.CodigoResultado = "REVERSADO_BLOQUEADO";
                                resultado.Mensaje = string.Format("Operación bloqueada: el asiento original #{0} fue reversado (cerrado=1) y no puede regenerarse.", numExistente);
                                RegistrarTraza(resultado);
                                return resultado;
                            }

                            // 5. Revalidar estado y elegibilidad del movimiento en su tabla de origen
                            var datos = CargarMovimientoOrigenPorSec(cn, tr, def, secMovimiento);
                            if (datos == null)
                            {
                                tr.Rollback();
                                resultado.CodigoResultado = "NO_ENCONTRADO";
                                resultado.Mensaje = "El movimiento ya no existe en la tabla de origen " + def.TablaOrigen + ".";
                                RegistrarTraza(resultado);
                                return resultado;
                            }

                            if (!datos.Estado || datos.Anulado)
                            {
                                tr.Rollback();
                                resultado.CodigoResultado = "NO_ELEGIBLE_ANULADO";
                                resultado.Mensaje = "El movimiento se encuentra inactivo o anulado. No es elegible para contabilización.";
                                RegistrarTraza(resultado);
                                return resultado;
                            }

                            if (datos.MontoBase < 0 || datos.MontoSecundario < 0)
                            {
                                tr.Rollback();
                                resultado.CodigoResultado = "INCONSISTENCIA_MONTOS";
                                resultado.Mensaje = "El movimiento contiene montos negativos inconsistentes.";
                                RegistrarTraza(resultado);
                                return resultado;
                            }

                            if (datos.Total <= 0)
                            {
                                tr.Rollback();
                                resultado.CodigoResultado = "NO_ELEGIBLE_TOTAL_CERO";
                                resultado.Mensaje = "El valor total del movimiento es 0.00. Según las reglas vigentes no genera asiento.";
                                RegistrarTraza(resultado);
                                return resultado;
                            }

                            // 6 y 7. Verificar parametrización en CONTCONFIGASIENTOS y disponibilidad en CONTPLANCUENTAS
                            var configCuentas = CargarMapaConfiguracion(cn, tr);
                            var cuentasValidas = CargarCuentasActivas(cn, tr);
                            string errorConfig;
                            var lineas = ConstruirLineasAsiento(def.Codigo, datos, configCuentas, cuentasValidas, out errorConfig);
                            if (!string.IsNullOrEmpty(errorConfig) || lineas.Count < 2)
                            {
                                tr.Rollback();
                                resultado.CodigoResultado = "PARAMETRIZACION_INCOMPLETA";
                                resultado.Mensaje = errorConfig ?? "Parametrización contable incompleta.";
                                RegistrarTraza(resultado);
                                return resultado;
                            }

                            decimal sumaDebe = Math.Round(lineas.Sum(l => l.Debe), 2);
                            decimal sumaHaber = Math.Round(lineas.Sum(l => l.Haber), 2);
                            if (sumaDebe <= 0 || Math.Abs(sumaDebe - sumaHaber) > 0.01m)
                            {
                                tr.Rollback();
                                resultado.CodigoResultado = "ASIENTO_DESCUADRADO";
                                resultado.Mensaje = string.Format(
                                    CultureInfo.InvariantCulture,
                                    "Asiento descuadrado previo a inserción (Debe: {0:N2}, Haber: {1:N2}).",
                                    sumaDebe, sumaHaber);
                                RegistrarTraza(resultado);
                                return resultado;
                            }

                            // 8. Generar el asiento respetando exactamente las reglas originales (sin eliminar asientos previos)
                            int numAsiento = ContabilidadTributariaService.SiguienteNumAsiento(cn, tr);
                            string numAsientoTexto = numAsiento.ToString(CultureInfo.InvariantCulture);
                            DateTime fechaAsiento = datos.FechaEmision ?? DateTime.Today;
                            string descAsiento = ConstruirDescripcionOriginal(def.Codigo, datos);
                            string observacionTraza = string.Format(
                                CultureInfo.InvariantCulture,
                                "Generado desde Configuración Contable por usuario #{0} ({1}) el {2:yyyy-MM-dd HH:mm:ss}",
                                usuarioId,
                                resultado.UsuarioNombre,
                                resultado.FechaOperacion);
                            if (observacionTraza.Length > 480) observacionTraza = observacionTraza.Substring(0, 480);

                            foreach (var linea in lineas)
                            {
                                InsertarLineaAsientoSeguro(
                                    cn,
                                    tr,
                                    fechaAsiento,
                                    linea.Cuenta,
                                    descAsiento,
                                    linea.Debe,
                                    linea.Haber,
                                    datos.IdCliente,
                                    secMovimiento,
                                    def.Tipo,
                                    datos.Ruc,
                                    def.Origen,
                                    linea.BaseVal,
                                    usuarioId > 0 ? (int?)usuarioId : null,
                                    numAsientoTexto,
                                    observacionTraza);
                            }

                            // 9 y 10. Confirmar persistencia y relación con el movimiento antes del Commit
                            string sqlVerify = @"
                                SELECT
                                    COUNT(*) AS Lineas,
                                    ISNULL(SUM(ISNULL(debe, 0)), 0) AS TotalDebe,
                                    ISNULL(SUM(ISNULL(haber, 0)), 0) AS TotalHaber
                                FROM dbo.CONTASIENTOS
                                WHERE numAsiento = @numAsiento
                                  AND idMovimiento = @sec
                                  AND origen = @origen
                                  AND tipo = @tipo
                                  AND estado = 1;";

                            int lineasPersistidas = 0;
                            decimal debePersistido = 0m;
                            decimal haberPersistido = 0m;

                            using (var cmdVerify = new SqlCommand(sqlVerify, cn, tr))
                            {
                                cmdVerify.Parameters.Add("@numAsiento", SqlDbType.NVarChar, 50).Value = numAsientoTexto;
                                cmdVerify.Parameters.Add("@sec", SqlDbType.Int).Value = secMovimiento;
                                cmdVerify.Parameters.Add("@origen", SqlDbType.NVarChar, 50).Value = def.Origen;
                                cmdVerify.Parameters.Add("@tipo", SqlDbType.NVarChar, 50).Value = def.Tipo;
                                using (var drV = cmdVerify.ExecuteReader())
                                {
                                    if (drV.Read())
                                    {
                                        lineasPersistidas = Convert.ToInt32(drV["Lineas"]);
                                        debePersistido = Convert.ToDecimal(drV["TotalDebe"]);
                                        haberPersistido = Convert.ToDecimal(drV["TotalHaber"]);
                                    }
                                }
                            }

                            if (lineasPersistidas != lineas.Count || debePersistido <= 0 || Math.Abs(debePersistido - haberPersistido) > 0.01m)
                            {
                                tr.Rollback();
                                resultado.CodigoResultado = "ERROR_VERIFICACION_PERSISTENCIA";
                                resultado.Mensaje = string.Format(
                                    CultureInfo.InvariantCulture,
                                    "Falló la verificación de persistencia del asiento #{0} (líneas esperadas: {1}, persistidas: {2}, Debe: {3:N2}, Haber: {4:N2}). Se ejecutó rollback.",
                                    numAsientoTexto, lineas.Count, lineasPersistidas, debePersistido, haberPersistido);
                                RegistrarTraza(resultado);
                                return resultado;
                            }

                            // 11. Confirmar transacción
                            tr.Commit();

                            resultado.Exito = true;
                            resultado.CodigoResultado = "OK";
                            resultado.NumAsiento = numAsientoTexto;
                            resultado.LineasInsertadas = lineasPersistidas;
                            resultado.TotalDebe = debePersistido;
                            resultado.TotalHaber = haberPersistido;
                            resultado.Mensaje = string.Format(
                                CultureInfo.InvariantCulture,
                                "Asiento contable #{0} generado y verificado correctamente ({1} líneas, USD {2:N2}).",
                                numAsientoTexto, lineasPersistidas, debePersistido);
                            RegistrarTraza(resultado);
                            return resultado;
                        }
                        catch (Exception ex)
                        {
                            try { tr.Rollback(); } catch { }
                            resultado.CodigoResultado = "ERROR_EXCEPCION";
                            resultado.Mensaje = "Error durante la generación del asiento (rollback aplicado): " + ex.Message;
                            RegistrarTraza(resultado, ex);
                            return resultado;
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                resultado.CodigoResultado = "ERROR_CONEXION";
                resultado.Mensaje = "Error de conexión o ejecución al contabilizar: " + ex.Message;
                RegistrarTraza(resultado, ex);
                return resultado;
            }
            finally
            {
                if (lockAdquirido)
                {
                    Monitor.Exit(lockObj);
                }
            }
        }

        #endregion

        #region Detalle de Asiento

        public static DetalleAsientoContable ObtenerDetalleAsiento(string numAsiento)
        {
            if (string.IsNullOrWhiteSpace(numAsiento)) return null;

            using (var cn = CrearConexion())
            {
                cn.Open();
                string sql = @"
                    SELECT sec, fecha, cuenta, movimientoTexto, descripcion, debe, haber, origen, tipo, ruc, observacion, estado, cerrado
                    FROM dbo.CONTASIENTOS
                    WHERE numAsiento = @num
                    ORDER BY sec;";

                var detalle = new DetalleAsientoContable { NumAsiento = numAsiento.Trim() };
                using (var cmd = new SqlCommand(sql, cn))
                {
                    cmd.Parameters.Add("@num", SqlDbType.NVarChar, 50).Value = numAsiento.Trim();
                    using (var dr = cmd.ExecuteReader())
                    {
                        bool primero = true;
                        while (dr.Read())
                        {
                            if (primero)
                            {
                                detalle.Fecha = dr["fecha"] != DBNull.Value ? (DateTime?)Convert.ToDateTime(dr["fecha"]) : null;
                                detalle.Origen = dr["origen"] != DBNull.Value ? dr["origen"].ToString().Trim() : "";
                                detalle.Tipo = dr["tipo"] != DBNull.Value ? dr["tipo"].ToString().Trim() : "";
                                detalle.Ruc = dr["ruc"] != DBNull.Value ? dr["ruc"].ToString().Trim() : "";
                                detalle.Descripcion = dr["descripcion"] != DBNull.Value ? dr["descripcion"].ToString().Trim() : "";
                                detalle.Observacion = dr["observacion"] != DBNull.Value ? dr["observacion"].ToString().Trim() : "";
                                detalle.Activo = dr["estado"] != DBNull.Value && Convert.ToBoolean(dr["estado"]);
                                detalle.Cerrado = dr["cerrado"] != DBNull.Value && Convert.ToBoolean(dr["cerrado"]);
                                primero = false;
                            }

                            decimal debe = dr["debe"] != DBNull.Value ? Convert.ToDecimal(dr["debe"]) : 0m;
                            decimal haber = dr["haber"] != DBNull.Value ? Convert.ToDecimal(dr["haber"]) : 0m;
                            detalle.TotalDebe += debe;
                            detalle.TotalHaber += haber;

                            detalle.Lineas.Add(new LineaAsientoDto
                            {
                                Sec = Convert.ToInt32(dr["sec"]),
                                Cuenta = dr["cuenta"] != DBNull.Value ? dr["cuenta"].ToString().Trim() : "",
                                MovimientoTexto = dr["movimientoTexto"] != DBNull.Value ? dr["movimientoTexto"].ToString().Trim() : "",
                                Descripcion = dr["descripcion"] != DBNull.Value ? dr["descripcion"].ToString().Trim() : "",
                                Debe = debe,
                                Haber = haber
                            });
                        }
                    }
                }

                return detalle.Lineas.Count > 0 ? detalle : null;
            }
        }

        #endregion

        #region Contabilización Segura de Liquidaciones (Fase A: LIQ_PAGO_FACT_NC y LIQ_TRANSF_BOLSA)

        /// <summary>
        /// Contabiliza LIQ_PAGO_FACT_NC (DEBE 2.1.3.1.4 Clientes NC / HABER 1.1.2.5.1 Clientes Comerciales)
        /// dentro de una transacción SQL existente (Serializable). Idempotente por (idMovimiento, origen='Liquidaciones', tipo='PAGO_FACT_NC').
        /// Nunca elimina ni sobrescribe asientos previos.
        /// </summary>
        public static ResultadoGeneracionAsiento ContabilizarPagoFacturaConNcEnTransaccion(
            SqlConnection cn,
            SqlTransaction tr,
            int idCompensacionDetalle,
            int idCliente,
            string ruc,
            DateTime fecha,
            decimal montoAplicado,
            string descripcion,
            int usuarioId,
            string usuarioNombre = null)
        {
            if (idCompensacionDetalle <= 0)
                throw new ArgumentException("Identificador de compensación no válido.", nameof(idCompensacionDetalle));

            decimal monto = Math.Round(montoAplicado, 2, MidpointRounding.AwayFromZero);
            if (monto <= 0m)
                throw new InvalidOperationException("El monto a contabilizar para LIQ_PAGO_FACT_NC debe ser mayor a cero.");

            var lineas = ConstruirLineasLiquidacionPagoFactNc(cn, tr, monto);
            return GenerarAsientoLiquidacionIdempotente(
                cn, tr, "LIQ_PAGO_FACT_NC", idCompensacionDetalle, "Liquidaciones", "PAGO_FACT_NC",
                fecha, descripcion, idCliente, ruc, monto, lineas, usuarioId, usuarioNombre);
        }

        /// <summary>
        /// Contabiliza LIQ_TRANSF_BOLSA (DEBE 5.2.1.9.2 Gasto negociación, DEBE 1.1.1.3.1 Banco Pichincha / HABER 1.1.2.2 Activos Financieros NC)
        /// validando que |(ValorAcreditado + Comision) - ValorNegociado| &lt;= 0.01.
        /// Idempotente por (idBolsaNegociacion, origen='Liquidaciones', tipo='TRANSF_BOLSA').
        /// IMPORTANTE: No debe invocarse desde un guardado editable; solo desde una confirmación definitiva.
        /// </summary>
        public static ResultadoGeneracionAsiento ContabilizarTransferenciaBolsaEnTransaccion(
            SqlConnection cn,
            SqlTransaction tr,
            int idBolsaNegociacion,
            DateTime fechaNegociacion,
            decimal valorNegociado,
            decimal valorAcreditado,
            decimal comision,
            string liquidacionId,
            int usuarioId,
            string usuarioNombre = null)
        {
            if (idBolsaNegociacion <= 0)
                throw new ArgumentException("Identificador de negociación Bolsa no válido.", nameof(idBolsaNegociacion));

            decimal valNeg = Math.Round(valorNegociado, 2, MidpointRounding.AwayFromZero);
            decimal valAcr = Math.Round(valorAcreditado, 2, MidpointRounding.AwayFromZero);
            decimal valCom = Math.Round(comision, 2, MidpointRounding.AwayFromZero);

            if (valNeg <= 0m || valAcr < 0m || valCom < 0m)
                throw new InvalidOperationException("Los valores de negociación Bolsa no pueden ser negativos ni el valor negociado igual a cero.");

            if (Math.Abs((valAcr + valCom) - valNeg) > 0.01m)
                throw new InvalidOperationException(string.Format(
                    CultureInfo.InvariantCulture,
                    "Descuadre en negociación Bolsa '{0}': ValorAcreditado ({1:N2}) + Comision ({2:N2}) != ValorNegociado ({3:N2}).",
                    liquidacionId, valAcr, valCom, valNeg));

            var lineas = ConstruirLineasLiquidacionTransfBolsa(cn, tr, valNeg, valAcr, valCom);
            string desc = string.Format("Transferencia Bolsa NC Liq: {0}", (liquidacionId ?? "").Trim());
            return GenerarAsientoLiquidacionIdempotente(
                cn, tr, "LIQ_TRANSF_BOLSA", idBolsaNegociacion, "Liquidaciones", "TRANSF_BOLSA",
                fechaNegociacion, desc, 0, "", valNeg, lineas, usuarioId, usuarioNombre);
        }

        /// <summary>
        /// Contabiliza LIQ_FACTURA_REEMBOLSO (DEBE 1.1.2.5.1 Clientes Comerciales / HABER 4.1.8 Ingresos por Reembolso de gastos
        /// y HABER 2.1.7.4.1 IVA sobre Ventas cuando valorIva &gt; 0).
        /// Idempotente por (idIngreso, origen='Liquidaciones', tipo='FACT_REEMBOLSO'). Nunca usa DELETE + INSERT.
        /// </summary>
        public static ResultadoGeneracionAsiento ContabilizarFacturaReembolsoEnTransaccion(
            SqlConnection cn,
            SqlTransaction tr,
            int idIngreso,
            int idCliente,
            string ruc,
            DateTime fechaEmision,
            decimal baseImponible,
            decimal valorIva,
            string descripcion,
            int usuarioId,
            string usuarioNombre = null)
        {
            if (idIngreso <= 0)
                throw new ArgumentException("Identificador de factura (GTINGRESOS.sec) no válido.", nameof(idIngreso));

            decimal baseVal = Math.Round(baseImponible, 2, MidpointRounding.AwayFromZero);
            decimal ivaVal = Math.Round(valorIva, 2, MidpointRounding.AwayFromZero);
            if (baseVal < 0m || ivaVal < 0m)
                throw new InvalidOperationException("Los valores de base imponible o IVA no pueden ser negativos.");

            decimal total = Math.Round(baseVal + ivaVal, 2, MidpointRounding.AwayFromZero);
            if (total <= 0m)
                throw new InvalidOperationException("El valor total de la factura de reembolso debe ser mayor a cero.");

            var lineas = ConstruirLineasLiquidacionFacturaReembolso(cn, tr, baseVal, ivaVal, total);
            return GenerarAsientoLiquidacionIdempotente(
                cn, tr, "LIQ_FACTURA_REEMBOLSO", idIngreso, "Liquidaciones", "FACT_REEMBOLSO",
                fechaEmision, descripcion, idCliente, ruc, baseVal, lineas, usuarioId, usuarioNombre);
        }

        private static List<LineaContableCalculada> ConstruirLineasLiquidacionFacturaReembolso(
            SqlConnection cn, SqlTransaction tr, decimal baseVal, decimal ivaVal, decimal total)
        {
            var config = CargarMapaConfiguracion(cn, tr);
            var activas = CargarCuentasActivas(cn, tr);
            string err;
            if (!ResolverCuentaRequerida("LIQ_FACTURA_REEMBOLSO", "CLIENTES", config, activas, out string ctaClientes, out err))
                throw new InvalidOperationException(err);
            if (!ResolverCuentaRequerida("LIQ_FACTURA_REEMBOLSO", "INGRESO_REEMBOLSO", config, activas, out string ctaReembolso, out err))
                throw new InvalidOperationException(err);

            var lineas = new List<LineaContableCalculada>
            {
                new LineaContableCalculada { Rol = "CLIENTES", Cuenta = ctaClientes, Debe = total, Haber = 0m, BaseVal = baseVal }
            };
            if (baseVal > 0m)
                lineas.Add(new LineaContableCalculada { Rol = "INGRESO_REEMBOLSO", Cuenta = ctaReembolso, Debe = 0m, Haber = baseVal, BaseVal = baseVal });
            if (ivaVal > 0m)
            {
                if (!ResolverCuentaRequerida("LIQ_FACTURA_REEMBOLSO", "IVA_VENTAS", config, activas, out string ctaIva, out err))
                    throw new InvalidOperationException(err);
                lineas.Add(new LineaContableCalculada { Rol = "IVA_VENTAS", Cuenta = ctaIva, Debe = 0m, Haber = ivaVal, BaseVal = ivaVal });
            }
            return lineas;
        }

        /// <summary>
        /// Contabiliza LIQ_ENDOSO_NC (DEBE 1.1.2.2 Activos Financieros - Notas de crédito / HABER 2.1.3.1.4 Clientes (nota de crédito))
        /// dentro de una transacción SQL existente. Idempotente por (idLiquidacionDevolucion, origen='Liquidaciones', tipo='ENDOSO_NC').
        /// </summary>
        public static ResultadoGeneracionAsiento ContabilizarEndosoNcEnTransaccion(
            SqlConnection cn,
            SqlTransaction tr,
            int idLiquidacionDevolucion,
            int idCliente,
            string ruc,
            DateTime fecha,
            decimal valorNotaCredito,
            string codigoEndoso,
            int usuarioId,
            string usuarioNombre = null)
        {
            if (idLiquidacionDevolucion <= 0)
                throw new ArgumentException("Identificador de liquidación no válido.", nameof(idLiquidacionDevolucion));

            decimal monto = Math.Round(valorNotaCredito, 2, MidpointRounding.AwayFromZero);
            if (monto <= 0m)
                throw new InvalidOperationException("El valor neto de la nota de crédito endosada debe ser mayor a cero.");

            var config = CargarMapaConfiguracion(cn, tr);
            var activas = CargarCuentasActivas(cn, tr);
            string err;
            if (!ResolverCuentaRequerida("LIQ_ENDOSO_NC", "NC_ACTIVO", config, activas, out string ctaNcActivo, out err))
                throw new InvalidOperationException(err);
            if (!ResolverCuentaRequerida("LIQ_ENDOSO_NC", "CLIENTES_NC", config, activas, out string ctaClientesNc, out err))
                throw new InvalidOperationException(err);

            var lineas = new List<LineaContableCalculada>
            {
                new LineaContableCalculada { Rol = "NC_ACTIVO", Cuenta = ctaNcActivo, Debe = monto, Haber = 0m, BaseVal = monto },
                new LineaContableCalculada { Rol = "CLIENTES_NC", Cuenta = ctaClientesNc, Debe = 0m, Haber = monto, BaseVal = monto }
            };
            string desc = string.Format("Endoso NC Liq #{0} Cod: {1}", idLiquidacionDevolucion, (codigoEndoso ?? "").Trim());
            return GenerarAsientoLiquidacionIdempotente(
                cn, tr, "LIQ_ENDOSO_NC", idLiquidacionDevolucion, "Liquidaciones", "ENDOSO_NC",
                fecha, desc, idCliente, ruc, monto, lineas, usuarioId, usuarioNombre);
        }

        /// <summary>
        /// Contabiliza LIQ_PAGO_FACT_NEGOCIACION (DEBE 2.1.3.1.1 Proveedores / HABER 1.1.2.2 Activos Financieros - Notas de crédito).
        /// Idempotente por (idFacturaCompra, origen='Liquidaciones', tipo='PAGO_FACT_NEG').
        /// </summary>
        public static ResultadoGeneracionAsiento ContabilizarPagoFacturaNegociacionEnTransaccion(
            SqlConnection cn,
            SqlTransaction tr,
            int idFacturaCompra,
            int idCliente,
            string ruc,
            DateTime fecha,
            decimal montoPagadoConNc,
            string descripcion,
            int usuarioId,
            string usuarioNombre = null)
        {
            if (idFacturaCompra <= 0)
                throw new ArgumentException("Identificador de factura de negociación no válido.", nameof(idFacturaCompra));

            decimal monto = Math.Round(montoPagadoConNc, 2, MidpointRounding.AwayFromZero);
            if (monto <= 0m)
                throw new InvalidOperationException("El monto pagado con nota de crédito debe ser mayor a cero.");

            var config = CargarMapaConfiguracion(cn, tr);
            var activas = CargarCuentasActivas(cn, tr);
            string err;
            if (!ResolverCuentaRequerida("LIQ_PAGO_FACT_NEGOCIACION", "PROVEEDORES", config, activas, out string ctaProv, out err))
                throw new InvalidOperationException(err);
            if (!ResolverCuentaRequerida("LIQ_PAGO_FACT_NEGOCIACION", "NC_ACTIVO", config, activas, out string ctaNcActivo, out err))
                throw new InvalidOperationException(err);

            var lineas = new List<LineaContableCalculada>
            {
                new LineaContableCalculada { Rol = "PROVEEDORES", Cuenta = ctaProv, Debe = monto, Haber = 0m, BaseVal = monto },
                new LineaContableCalculada { Rol = "NC_ACTIVO", Cuenta = ctaNcActivo, Debe = 0m, Haber = monto, BaseVal = monto }
            };
            return GenerarAsientoLiquidacionIdempotente(
                cn, tr, "LIQ_PAGO_FACT_NEGOCIACION", idFacturaCompra, "Liquidaciones", "PAGO_FACT_NEG",
                fecha, descripcion, idCliente, ruc, monto, lineas, usuarioId, usuarioNombre);
        }

        private static List<LineaContableCalculada> ConstruirLineasLiquidacionPagoFactNc(SqlConnection cn, SqlTransaction tr, decimal monto)
        {
            var config = CargarMapaConfiguracion(cn, tr);
            var activas = CargarCuentasActivas(cn, tr);
            string err;
            if (!ResolverCuentaRequerida("LIQ_PAGO_FACT_NC", "CLIENTES_NC", config, activas, out string ctaClientesNc, out err))
                throw new InvalidOperationException(err);
            if (!ResolverCuentaRequerida("LIQ_PAGO_FACT_NC", "CLIENTES", config, activas, out string ctaClientes, out err))
                throw new InvalidOperationException(err);

            return new List<LineaContableCalculada>
            {
                new LineaContableCalculada { Rol = "CLIENTES_NC", Cuenta = ctaClientesNc, Debe = monto, Haber = 0m, BaseVal = monto },
                new LineaContableCalculada { Rol = "CLIENTES", Cuenta = ctaClientes, Debe = 0m, Haber = monto, BaseVal = monto }
            };
        }

        /// <summary>
        /// Verifica en modo solo lectura si DEVOLUCION_IVA_PAGO_CLIENTE está parametrizada y con cuentas activas
        /// en PLAN_NUMEROS (rol PASIVO_CLIENTE y al menos una cuenta bancaria BANCO_{codigo}).
        /// </summary>
        public static bool PagoClienteConfigurado(out string detalle)
        {
            detalle = null;
            try
            {
                using (var cn = new SqlConnection(ContabilidadTributariaService.ObtenerCadenaConexion()))
                {
                    cn.Open();
                    var config = CargarMapaConfiguracion(cn, null);
                    var activas = CargarCuentasActivas(cn, null);
                    if (!config.TryGetValue("DEVOLUCION_IVA_PAGO_CLIENTE", out var roles) || roles == null || roles.Count == 0)
                    {
                        detalle = "No existe parametrización para DEVOLUCION_IVA_PAGO_CLIENTE en CONTCONFIGASIENTOS.";
                        return false;
                    }

                    string err;
                    if (!ResolverCuentaRequerida("DEVOLUCION_IVA_PAGO_CLIENTE", "PASIVO_CLIENTE", config, activas, out _, out err))
                    {
                        detalle = err;
                        return false;
                    }

                    bool tieneBancoValido = false;
                    foreach (var kv in roles)
                    {
                        if (kv.Key != null && kv.Key.StartsWith("BANCO_", StringComparison.OrdinalIgnoreCase)
                            && !string.IsNullOrWhiteSpace(kv.Value)
                            && activas.Contains(kv.Value.Trim()))
                        {
                            tieneBancoValido = true;
                            break;
                        }
                    }

                    if (!tieneBancoValido)
                    {
                        detalle = "Falta parametrizar al menos una cuenta bancaria pagadora (BANCO_{codigo}) activa en PLAN_NUMEROS dentro de CONTCONFIGASIENTOS.";
                        return false;
                    }

                    return true;
                }
            }
            catch (Exception ex)
            {
                detalle = "No se pudo verificar CONTCONFIGASIENTOS: " + ex.Message;
                return false;
            }
        }

        /// <summary>
        /// Contabiliza DEVOLUCION_IVA_PAGO_CLIENTE (DEBE PASIVO_CLIENTE / HABER BANCO_{entidadBancariaCodigo})
        /// estrictamente desde CONTCONFIGASIENTOS y con cuentas activas en PLAN_NUMEROS.
        /// Nunca inventa cuentas ni usa códigos legacy. Solo habilita modalidades con pasivo contable reconocido.
        /// Idempotente por (instruccionId, origen='Liquidaciones', tipo='PAGO_CLIENTE').
        /// </summary>
        public static ResultadoGeneracionAsiento ContabilizarPagoClienteEnTransaccion(
            SqlConnection cn,
            SqlTransaction tr,
            int instruccionId,
            int clienteId,
            string rucCliente,
            DateTime fechaTransferencia,
            decimal montoNetoTransferir,
            int entidadBancariaCodigo,
            string modalidadDevolucion,
            string referenciaTransferencia,
            int usuarioId,
            string usuarioNombre = null)
        {
            if (instruccionId <= 0)
                throw new ArgumentException("Identificador de instrucción de pago no válido.", nameof(instruccionId));
            if (entidadBancariaCodigo <= 0)
                throw new InvalidOperationException("Banco pagador no válido para contabilizar la transferencia.");

            decimal monto = Math.Round(montoNetoTransferir, 2, MidpointRounding.AwayFromZero);
            if (monto <= 0m)
                throw new InvalidOperationException("El importe neto a transferir debe ser mayor a cero.");

            string modalidad = (modalidadDevolucion ?? string.Empty).Trim().ToUpperInvariant();
            if (modalidad != "NOTA DE CREDITO")
                throw new InvalidOperationException(
                    "Contabilización bloqueada: la modalidad '" + (string.IsNullOrWhiteSpace(modalidad) ? "NO DEFINIDA" : modalidad)
                    + "' no tiene un asiento previo de reconocimiento de pasivo aprobado en Contabilidad.");

            var config = CargarMapaConfiguracion(cn, tr);
            var activas = CargarCuentasActivas(cn, tr);
            string err;
            if (!ResolverCuentaRequerida("DEVOLUCION_IVA_PAGO_CLIENTE", "PASIVO_CLIENTE", config, activas, out string ctaPasivo, out err))
                throw new InvalidOperationException(err);

            string rolBanco = "BANCO_" + entidadBancariaCodigo.ToString(CultureInfo.InvariantCulture);
            if (!ResolverCuentaRequerida("DEVOLUCION_IVA_PAGO_CLIENTE", rolBanco, config, activas, out string ctaBanco, out err))
                throw new InvalidOperationException(
                    "El banco pagador #" + entidadBancariaCodigo + " no tiene correspondencia oficial activa en PLAN_NUMEROS (" + rolBanco + "). " + err);

            var lineas = new List<LineaContableCalculada>
            {
                new LineaContableCalculada { Rol = "PASIVO_CLIENTE", Cuenta = ctaPasivo, Debe = monto, Haber = 0m, BaseVal = monto },
                new LineaContableCalculada { Rol = rolBanco, Cuenta = ctaBanco, Debe = 0m, Haber = monto, BaseVal = monto }
            };

            string desc = string.Format(
                CultureInfo.InvariantCulture,
                "Pago devolución IVA cliente Inst #{0} Ref. {1}",
                instruccionId,
                (referenciaTransferencia ?? string.Empty).Trim());

            return GenerarAsientoLiquidacionIdempotente(
                cn, tr, "DEVOLUCION_IVA_PAGO_CLIENTE", instruccionId, "Liquidaciones", "PAGO_CLIENTE",
                fechaTransferencia, desc, clienteId, rucCliente ?? string.Empty, monto, lineas, usuarioId, usuarioNombre);
        }

        private static List<LineaContableCalculada> ConstruirLineasLiquidacionTransfBolsa(
            SqlConnection cn, SqlTransaction tr, decimal valorNegociado, decimal valorAcreditado, decimal comision)
        {
            var config = CargarMapaConfiguracion(cn, tr);
            var activas = CargarCuentasActivas(cn, tr);
            string err;
            if (!ResolverCuentaRequerida("LIQ_TRANSF_BOLSA", "GASTO_NEGOCIACION", config, activas, out string ctaGasto, out err))
                throw new InvalidOperationException(err);
            if (!ResolverCuentaRequerida("LIQ_TRANSF_BOLSA", "BANCO_PICHINCHA", config, activas, out string ctaBanco, out err))
                throw new InvalidOperationException(err);
            if (!ResolverCuentaRequerida("LIQ_TRANSF_BOLSA", "NC_ACTIVO", config, activas, out string ctaNcActivo, out err))
                throw new InvalidOperationException(err);

            var lineas = new List<LineaContableCalculada>();
            if (comision > 0m)
                lineas.Add(new LineaContableCalculada { Rol = "GASTO_NEGOCIACION", Cuenta = ctaGasto, Debe = comision, Haber = 0m, BaseVal = comision });
            if (valorAcreditado > 0m)
                lineas.Add(new LineaContableCalculada { Rol = "BANCO_PICHINCHA", Cuenta = ctaBanco, Debe = valorAcreditado, Haber = 0m, BaseVal = valorAcreditado });
            lineas.Add(new LineaContableCalculada { Rol = "NC_ACTIVO", Cuenta = ctaNcActivo, Debe = 0m, Haber = valorNegociado, BaseVal = valorNegociado });
            return lineas;
        }

        private static ResultadoGeneracionAsiento GenerarAsientoLiquidacionIdempotente(
            SqlConnection cn,
            SqlTransaction tr,
            string codigoOperacion,
            int idMovimiento,
            string origen,
            string tipo,
            DateTime fecha,
            string descripcion,
            int idCliente,
            string ruc,
            decimal baseTotal,
            List<LineaContableCalculada> lineas,
            int usuarioId,
            string usuarioNombre)
        {
            if (cn == null) throw new ArgumentNullException(nameof(cn));
            if (tr == null) throw new ArgumentNullException(nameof(tr));

            var res = new ResultadoGeneracionAsiento
            {
                TipoMovimiento = codigoOperacion,
                SecMovimiento = idMovimiento,
                UsuarioId = usuarioId,
                UsuarioNombre = string.IsNullOrWhiteSpace(usuarioNombre) ? ("Usuario #" + usuarioId) : usuarioNombre.Trim(),
                FechaOperacion = DateTime.Now
            };

            const string sqlCheck = @"
                SELECT TOP 1 numAsiento, ISNULL(cerrado, 0) AS cerrado
                FROM dbo.CONTASIENTOS WITH (UPDLOCK, HOLDLOCK)
                WHERE idMovimiento = @idMov
                  AND origen = @origen
                  AND tipo = @tipo
                  AND estado = 1
                ORDER BY CASE WHEN ISNULL(cerrado, 0) = 0 THEN 0 ELSE 1 END, sec DESC;";

            string numExistente = null;
            bool esCerrado = false;
            using (var cmdCheck = new SqlCommand(sqlCheck, cn, tr))
            {
                cmdCheck.Parameters.Add("@idMov", SqlDbType.Int).Value = idMovimiento;
                cmdCheck.Parameters.Add("@origen", SqlDbType.NVarChar, 50).Value = origen;
                cmdCheck.Parameters.Add("@tipo", SqlDbType.NVarChar, 50).Value = tipo;
                using (var dr = cmdCheck.ExecuteReader())
                {
                    if (dr.Read())
                    {
                        numExistente = dr["numAsiento"] != DBNull.Value ? dr["numAsiento"].ToString().Trim() : "";
                        esCerrado = dr["cerrado"] != DBNull.Value && Convert.ToBoolean(dr["cerrado"]);
                    }
                }
            }

            if (!string.IsNullOrEmpty(numExistente))
            {
                res.BloqueadoPorDuplicado = !esCerrado;
                res.BloqueadoPorReverso = esCerrado;
                res.NumAsiento = numExistente;
                res.CodigoResultado = esCerrado ? "REVERSADO_BLOQUEADO" : "YA_CONTABILIZADO";
                res.Mensaje = esCerrado
                    ? string.Format("Operación bloqueada: el asiento #{0} fue reversado y no puede regenerarse.", numExistente)
                    : string.Format("El movimiento ya posee el asiento contable vigente #{0}.", numExistente);
                RegistrarTraza(res);
                return res;
            }

            if (lineas == null || lineas.Count < 2)
                throw new InvalidOperationException("Un asiento contable requiere al menos dos líneas.");

            decimal sumaDebe = Math.Round(lineas.Sum(l => l.Debe), 2, MidpointRounding.AwayFromZero);
            decimal sumaHaber = Math.Round(lineas.Sum(l => l.Haber), 2, MidpointRounding.AwayFromZero);
            if (sumaDebe <= 0m || Math.Abs(sumaDebe - sumaHaber) > 0.01m)
                throw new InvalidOperationException(string.Format(
                    CultureInfo.InvariantCulture,
                    "Asiento descuadrado para {0} (Debe: {1:N2}, Haber: {2:N2}).",
                    codigoOperacion, sumaDebe, sumaHaber));

            int numAsiento = ContabilidadTributariaService.SiguienteNumAsiento(cn, tr);
            string numAsientoTexto = numAsiento.ToString(CultureInfo.InvariantCulture);
            string descFinal = string.IsNullOrWhiteSpace(descripcion)
                ? string.Format("{0} Mov #{1}", codigoOperacion, idMovimiento)
                : descripcion.Trim();
            if (descFinal.Length > 480) descFinal = descFinal.Substring(0, 480);

            string obsTraza = string.Format(
                CultureInfo.InvariantCulture,
                "{0} contabilizado por usuario #{1} ({2}) el {3:yyyy-MM-dd HH:mm:ss}",
                codigoOperacion, usuarioId, res.UsuarioNombre, res.FechaOperacion);
            if (obsTraza.Length > 480) obsTraza = obsTraza.Substring(0, 480);

            foreach (var l in lineas)
            {
                InsertarLineaAsientoSeguro(
                    cn, tr, fecha, l.Cuenta, descFinal, l.Debe, l.Haber,
                    idCliente, idMovimiento, tipo, ruc ?? "", origen,
                    l.BaseVal, usuarioId > 0 ? (int?)usuarioId : null, numAsientoTexto, obsTraza);
            }

            const string sqlVerify = @"
                SELECT COUNT(*) AS Lineas,
                       ISNULL(SUM(ISNULL(debe, 0)), 0) AS TotalDebe,
                       ISNULL(SUM(ISNULL(haber, 0)), 0) AS TotalHaber
                FROM dbo.CONTASIENTOS
                WHERE numAsiento = @numAsiento
                  AND idMovimiento = @idMov
                  AND origen = @origen
                  AND tipo = @tipo
                  AND estado = 1;";

            int lineasPersistidas = 0;
            decimal debePersistido = 0m, haberPersistido = 0m;
            using (var cmdV = new SqlCommand(sqlVerify, cn, tr))
            {
                cmdV.Parameters.Add("@numAsiento", SqlDbType.NVarChar, 50).Value = numAsientoTexto;
                cmdV.Parameters.Add("@idMov", SqlDbType.Int).Value = idMovimiento;
                cmdV.Parameters.Add("@origen", SqlDbType.NVarChar, 50).Value = origen;
                cmdV.Parameters.Add("@tipo", SqlDbType.NVarChar, 50).Value = tipo;
                using (var drV = cmdV.ExecuteReader())
                {
                    if (drV.Read())
                    {
                        lineasPersistidas = Convert.ToInt32(drV["Lineas"]);
                        debePersistido = Convert.ToDecimal(drV["TotalDebe"]);
                        haberPersistido = Convert.ToDecimal(drV["TotalHaber"]);
                    }
                }
            }

            if (lineasPersistidas != lineas.Count || debePersistido <= 0m || Math.Abs(debePersistido - haberPersistido) > 0.01m)
                throw new InvalidOperationException(string.Format(
                    CultureInfo.InvariantCulture,
                    "Falló la verificación de persistencia del asiento #{0} ({1}): líneas {2}/{3}, Debe {4:N2}, Haber {5:N2}.",
                    numAsientoTexto, codigoOperacion, lineasPersistidas, lineas.Count, debePersistido, haberPersistido));

            res.Exito = true;
            res.CodigoResultado = "OK";
            res.NumAsiento = numAsientoTexto;
            res.LineasInsertadas = lineasPersistidas;
            res.TotalDebe = debePersistido;
            res.TotalHaber = haberPersistido;
            res.Mensaje = string.Format(
                CultureInfo.InvariantCulture,
                "Asiento #{0} ({1}) generado correctamente ({2} líneas, USD {3:N2}).",
                numAsientoTexto, codigoOperacion, lineasPersistidas, debePersistido);
            RegistrarTraza(res);
            return res;
        }

        #endregion

        #region Reglas Contables Reutilizadas y Helpers Privados

        private static DatosMovimientoOrigen CargarMovimientoOrigenPorSec(SqlConnection cn, SqlTransaction tr, DefinicionTipoMovimiento def, int sec)
        {
            string sql;
            switch (def.Codigo)
            {
                case TiposMovimientoContable.VentasFactura:
                    sql = @"SELECT sec, ISNULL(idMovimiento,0) AS idTramite, ISNULL(idCliente,0) AS idCliente, fechaEmision,
                                   ISNULL(serie,'') AS serie, ISNULL(numFactura,'') AS numDocumento, '' AS numFacturaRef, '' AS serieFacRef,
                                   ISNULL(ruc,'') AS ruc, ISNULL(razonSocial,'') AS razonSocial, ISNULL(concepto,'') AS concepto,
                                   ISNULL([base],0) AS montoBase, ISNULL(valorAlIva, ISNULL(valorIva,0)) AS montoSecundario,
                                   CAST(ISNULL(estado,0) AS BIT) AS estado, CAST(ISNULL(anulados,0) AS BIT) AS anulado
                            FROM dbo.GTINGRESOS WHERE sec = @sec;";
                    break;
                case TiposMovimientoContable.VentasNotaCredito:
                    sql = @"SELECT sec, ISNULL(idMovimiento,0) AS idTramite, ISNULL(idCliente,0) AS idCliente, fechaEmision,
                                   ISNULL(serie,'') AS serie, ISNULL(numNotaCred,'') AS numDocumento, ISNULL(numFactura,'') AS numFacturaRef, ISNULL(serieFac,'') AS serieFacRef,
                                   ISNULL(ruc,'') AS ruc, ISNULL(razonSocial,'') AS razonSocial, ISNULL(concepto,'') AS concepto,
                                   ISNULL([base],0) AS montoBase, ISNULL(valorIva,0) AS montoSecundario,
                                   CAST(ISNULL(estado,0) AS BIT) AS estado, CAST(0 AS BIT) AS anulado
                            FROM dbo.gtNotasCredito WHERE sec = @sec;";
                    break;
                case TiposMovimientoContable.VentasRetencion:
                    sql = @"SELECT sec, ISNULL(idMovimiento,0) AS idTramite, ISNULL(idCliente,0) AS idCliente, fechaEmision,
                                   ISNULL(serie,'') AS serie, ISNULL(numComprobRetencion,'') AS numDocumento, ISNULL(numFactura,'') AS numFacturaRef, ISNULL(serieFac,'') AS serieFacRef,
                                   ISNULL(ruc,'') AS ruc, ISNULL(razonSocial,'') AS razonSocial, '' AS concepto,
                                   ISNULL(valorRetRenta,0) AS montoBase, ISNULL(valorRetIva,0) AS montoSecundario,
                                   CAST(ISNULL(estado,0) AS BIT) AS estado, CAST(0 AS BIT) AS anulado
                            FROM dbo.gtIngresoRete WHERE sec = @sec;";
                    break;
                case TiposMovimientoContable.ComprasFactura:
                    sql = @"SELECT sec, ISNULL(idMovimiento,0) AS idTramite, ISNULL(idCliente,0) AS idCliente, fechaEmision,
                                   ISNULL(serie,'') AS serie, ISNULL(numFactura,'') AS numDocumento, '' AS numFacturaRef, '' AS serieFacRef,
                                   ISNULL(ruc,'') AS ruc, ISNULL(razonSocial,'') AS razonSocial, ISNULL(concepto,'') AS concepto,
                                   ISNULL([base],0) AS montoBase, ISNULL(valorAlIva, ISNULL(valorIva,0)) AS montoSecundario,
                                   CAST(ISNULL(estado,0) AS BIT) AS estado, CAST(ISNULL(anulados,0) AS BIT) AS anulado
                            FROM dbo.GTCOMPRAS WHERE sec = @sec;";
                    break;
                case TiposMovimientoContable.ComprasNotaCredito:
                    sql = @"SELECT sec, ISNULL(idMovimiento,0) AS idTramite, ISNULL(idCliente,0) AS idCliente, fechaEmision,
                                   ISNULL(serie,'') AS serie, ISNULL(numNotaCred,'') AS numDocumento, ISNULL(numFactura,'') AS numFacturaRef, ISNULL(serieFac,'') AS serieFacRef,
                                   ISNULL(ruc,'') AS ruc, ISNULL(razonSocial,'') AS razonSocial, ISNULL(concepto,'') AS concepto,
                                   ISNULL([base],0) AS montoBase, ISNULL(valorIva,0) AS montoSecundario,
                                   CAST(ISNULL(estado,0) AS BIT) AS estado, CAST(0 AS BIT) AS anulado
                            FROM dbo.GTNOTASCREDITOCOMPRAS WHERE sec = @sec;";
                    break;
                default:
                    return null;
            }

            using (var cmd = new SqlCommand(sql, cn, tr))
            {
                cmd.Parameters.Add("@sec", SqlDbType.Int).Value = sec;
                using (var dr = cmd.ExecuteReader())
                {
                    if (!dr.Read()) return null;
                    return LeerDatosOrigenDesdeReader(dr, def.Codigo);
                }
            }
        }

        private static DatosMovimientoOrigen LeerDatosOrigenDesdeReader(IDataRecord dr, string tipoCodigo)
        {
            return new DatosMovimientoOrigen
            {
                Sec = Convert.ToInt32(dr["sec"]),
                IdTramite = dr["idTramite"] != DBNull.Value ? Convert.ToInt32(dr["idTramite"]) : 0,
                IdCliente = dr["idCliente"] != DBNull.Value ? Convert.ToInt32(dr["idCliente"]) : 0,
                FechaEmision = dr["fechaEmision"] != DBNull.Value ? (DateTime?)Convert.ToDateTime(dr["fechaEmision"]) : null,
                Serie = dr["serie"] != DBNull.Value ? dr["serie"].ToString().Trim() : "",
                NumDocumento = dr["numDocumento"] != DBNull.Value ? dr["numDocumento"].ToString().Trim() : "",
                NumFacturaRef = dr["numFacturaRef"] != DBNull.Value ? dr["numFacturaRef"].ToString().Trim() : "",
                SerieFacRef = dr["serieFacRef"] != DBNull.Value ? dr["serieFacRef"].ToString().Trim() : "",
                Ruc = dr["ruc"] != DBNull.Value ? dr["ruc"].ToString().Trim() : "",
                RazonSocial = dr["razonSocial"] != DBNull.Value ? dr["razonSocial"].ToString().Trim() : "",
                Concepto = dr["concepto"] != DBNull.Value ? dr["concepto"].ToString().Trim() : "",
                MontoBase = dr["montoBase"] != DBNull.Value ? Convert.ToDecimal(dr["montoBase"]) : 0m,
                MontoSecundario = dr["montoSecundario"] != DBNull.Value ? Convert.ToDecimal(dr["montoSecundario"]) : 0m,
                Estado = dr["estado"] != DBNull.Value && Convert.ToBoolean(dr["estado"]),
                Anulado = dr["anulado"] != DBNull.Value && Convert.ToBoolean(dr["anulado"])
            };
        }

        private static Dictionary<string, Dictionary<string, string>> CargarMapaConfiguracion(SqlConnection cn, SqlTransaction tr)
        {
            var mapa = new Dictionary<string, Dictionary<string, string>>(StringComparer.OrdinalIgnoreCase);
            const string sql = "SELECT transaccion, rol, codigoCuenta FROM dbo.CONTCONFIGASIENTOS WHERE activo = 1;";
            using (var cmd = new SqlCommand(sql, cn, tr))
            using (var dr = cmd.ExecuteReader())
            {
                while (dr.Read())
                {
                    string trans = dr["transaccion"] != DBNull.Value ? dr["transaccion"].ToString().Trim() : "";
                    string rol = dr["rol"] != DBNull.Value ? dr["rol"].ToString().Trim() : "";
                    string cta = dr["codigoCuenta"] != DBNull.Value ? dr["codigoCuenta"].ToString().Trim() : "";
                    if (string.IsNullOrEmpty(trans) || string.IsNullOrEmpty(rol) || string.IsNullOrEmpty(cta)) continue;

                    if (!mapa.TryGetValue(trans, out var roles))
                    {
                        roles = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                        mapa[trans] = roles;
                    }
                    roles[rol] = cta;
                }
            }
            return mapa;
        }

        private static HashSet<string> CargarCuentasActivas(SqlConnection cn, SqlTransaction tr)
        {
            var set = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            const string sql = "SELECT DISTINCT LTRIM(RTRIM(codigo)) AS codigo FROM dbo.CONTPLANCUENTAS WHERE ISNULL(estado, 1) = 1 AND codigo IS NOT NULL;";
            using (var cmd = new SqlCommand(sql, cn, tr))
            using (var dr = cmd.ExecuteReader())
            {
                while (dr.Read())
                {
                    string cod = dr["codigo"] != DBNull.Value ? dr["codigo"].ToString().Trim() : "";
                    if (!string.IsNullOrEmpty(cod)) set.Add(cod);
                }
            }
            return set;
        }

        private static bool ResolverCuentaRequerida(
            string transaccion,
            string rol,
            Dictionary<string, Dictionary<string, string>> configCuentas,
            HashSet<string> cuentasValidas,
            out string cuenta,
            out string error)
        {
            cuenta = null;
            error = null;

            if (!configCuentas.TryGetValue(transaccion, out var roles) || !roles.TryGetValue(rol, out cuenta) || string.IsNullOrWhiteSpace(cuenta))
            {
                error = string.Format("Parametrización incompleta en CONTCONFIGASIENTOS: falta configurar ({0} / {1}).", transaccion, rol);
                return false;
            }

            if (cuentasValidas != null && cuentasValidas.Count > 0 && !cuentasValidas.Contains(cuenta))
            {
                error = string.Format("La cuenta '{0}' configurada para ({1} / {2}) no existe o está inactiva en CONTPLANCUENTAS.", cuenta, transaccion, rol);
                return false;
            }

            return true;
        }

        private static List<LineaContableCalculada> ConstruirLineasAsiento(
            string tipoCodigo,
            DatosMovimientoOrigen d,
            Dictionary<string, Dictionary<string, string>> configCuentas,
            HashSet<string> cuentasValidas,
            out string error)
        {
            error = null;
            var lineas = new List<LineaContableCalculada>();
            decimal baseVal = Math.Round(d.MontoBase, 2);
            decimal secVal = Math.Round(d.MontoSecundario, 2);
            decimal total = Math.Round(baseVal + secVal, 2);

            switch (tipoCodigo)
            {
                case TiposMovimientoContable.VentasFactura:
                {
                    if (!ResolverCuentaRequerida(tipoCodigo, "CLIENTES", configCuentas, cuentasValidas, out string ctaClientes, out error)) return lineas;
                    if (baseVal > 0 && !ResolverCuentaRequerida(tipoCodigo, "VENTAS_BASE", configCuentas, cuentasValidas, out string ctaVentasBase, out error)) return lineas;
                    else configCuentas[tipoCodigo].TryGetValue("VENTAS_BASE", out ctaVentasBase);

                    lineas.Add(new LineaContableCalculada { Rol = "CLIENTES", Cuenta = ctaClientes, Debe = total, Haber = 0, BaseVal = baseVal });
                    if (baseVal > 0 || secVal == 0)
                    {
                        if (string.IsNullOrWhiteSpace(ctaVentasBase))
                        {
                            error = "Parametrización incompleta en CONTCONFIGASIENTOS: falta configurar (VENTAS_FACTURA / VENTAS_BASE).";
                            return new List<LineaContableCalculada>();
                        }
                        lineas.Add(new LineaContableCalculada { Rol = "VENTAS_BASE", Cuenta = ctaVentasBase, Debe = 0, Haber = baseVal, BaseVal = baseVal });
                    }
                    if (secVal > 0)
                    {
                        if (!ResolverCuentaRequerida(tipoCodigo, "IVA_VENTAS", configCuentas, cuentasValidas, out string ctaIvaVentas, out error)) return new List<LineaContableCalculada>();
                        lineas.Add(new LineaContableCalculada { Rol = "IVA_VENTAS", Cuenta = ctaIvaVentas, Debe = 0, Haber = secVal, BaseVal = secVal });
                    }
                    break;
                }

                case TiposMovimientoContable.VentasNotaCredito:
                {
                    if (!ResolverCuentaRequerida(tipoCodigo, "CLIENTES", configCuentas, cuentasValidas, out string ctaClientes, out error)) return lineas;
                    if (baseVal > 0 || secVal == 0)
                    {
                        if (!ResolverCuentaRequerida(tipoCodigo, "DEV_VENTAS", configCuentas, cuentasValidas, out string ctaDevVentas, out error)) return new List<LineaContableCalculada>();
                        lineas.Add(new LineaContableCalculada { Rol = "DEV_VENTAS", Cuenta = ctaDevVentas, Debe = baseVal, Haber = 0, BaseVal = baseVal });
                    }
                    if (secVal > 0)
                    {
                        if (!ResolverCuentaRequerida(tipoCodigo, "IVA_VENTAS", configCuentas, cuentasValidas, out string ctaIvaVentas, out error)) return new List<LineaContableCalculada>();
                        lineas.Add(new LineaContableCalculada { Rol = "IVA_VENTAS", Cuenta = ctaIvaVentas, Debe = secVal, Haber = 0, BaseVal = secVal });
                    }
                    lineas.Add(new LineaContableCalculada { Rol = "CLIENTES", Cuenta = ctaClientes, Debe = 0, Haber = total, BaseVal = baseVal });
                    break;
                }

                case TiposMovimientoContable.VentasRetencion:
                {
                    if (!ResolverCuentaRequerida(tipoCodigo, "CLIENTES", configCuentas, cuentasValidas, out string ctaClientes, out error)) return lineas;
                    if (baseVal > 0)
                    {
                        if (!ResolverCuentaRequerida(tipoCodigo, "RET_RENTA", configCuentas, cuentasValidas, out string ctaRetRenta, out error)) return new List<LineaContableCalculada>();
                        lineas.Add(new LineaContableCalculada { Rol = "RET_RENTA", Cuenta = ctaRetRenta, Debe = baseVal, Haber = 0, BaseVal = baseVal });
                    }
                    if (secVal > 0)
                    {
                        if (!ResolverCuentaRequerida(tipoCodigo, "RET_IVA", configCuentas, cuentasValidas, out string ctaRetIva, out error)) return new List<LineaContableCalculada>();
                        lineas.Add(new LineaContableCalculada { Rol = "RET_IVA", Cuenta = ctaRetIva, Debe = secVal, Haber = 0, BaseVal = secVal });
                    }
                    lineas.Add(new LineaContableCalculada { Rol = "CLIENTES", Cuenta = ctaClientes, Debe = 0, Haber = total, BaseVal = total });
                    break;
                }

                case TiposMovimientoContable.ComprasFactura:
                {
                    if (!ResolverCuentaRequerida(tipoCodigo, "PROVEEDORES", configCuentas, cuentasValidas, out string ctaProveedores, out error)) return lineas;
                    if (baseVal > 0 || secVal == 0)
                    {
                        if (!ResolverCuentaRequerida(tipoCodigo, "COMPRAS_BASE", configCuentas, cuentasValidas, out string ctaComprasBase, out error)) return new List<LineaContableCalculada>();
                        lineas.Add(new LineaContableCalculada { Rol = "COMPRAS_BASE", Cuenta = ctaComprasBase, Debe = baseVal, Haber = 0, BaseVal = baseVal });
                    }
                    if (secVal > 0)
                    {
                        if (!ResolverCuentaRequerida(tipoCodigo, "IVA_COMPRAS", configCuentas, cuentasValidas, out string ctaIvaCompras, out error)) return new List<LineaContableCalculada>();
                        lineas.Add(new LineaContableCalculada { Rol = "IVA_COMPRAS", Cuenta = ctaIvaCompras, Debe = secVal, Haber = 0, BaseVal = secVal });
                    }
                    lineas.Add(new LineaContableCalculada { Rol = "PROVEEDORES", Cuenta = ctaProveedores, Debe = 0, Haber = total, BaseVal = baseVal });
                    break;
                }

                case TiposMovimientoContable.ComprasNotaCredito:
                {
                    if (!ResolverCuentaRequerida(tipoCodigo, "PROVEEDORES", configCuentas, cuentasValidas, out string ctaProveedores, out error)) return lineas;
                    lineas.Add(new LineaContableCalculada { Rol = "PROVEEDORES", Cuenta = ctaProveedores, Debe = total, Haber = 0, BaseVal = baseVal });
                    if (baseVal > 0 || secVal == 0)
                    {
                        if (!ResolverCuentaRequerida(tipoCodigo, "COMPRAS_BASE", configCuentas, cuentasValidas, out string ctaComprasBase, out error)) return new List<LineaContableCalculada>();
                        lineas.Add(new LineaContableCalculada { Rol = "COMPRAS_BASE", Cuenta = ctaComprasBase, Debe = 0, Haber = baseVal, BaseVal = baseVal });
                    }
                    if (secVal > 0)
                    {
                        if (!ResolverCuentaRequerida(tipoCodigo, "IVA_COMPRAS", configCuentas, cuentasValidas, out string ctaIvaCompras, out error)) return new List<LineaContableCalculada>();
                        lineas.Add(new LineaContableCalculada { Rol = "IVA_COMPRAS", Cuenta = ctaIvaCompras, Debe = 0, Haber = secVal, BaseVal = secVal });
                    }
                    break;
                }
            }

            return lineas;
        }

        private static string ConstruirDescripcionOriginal(string tipoCodigo, DatosMovimientoOrigen d)
        {
            string desc;
            switch (tipoCodigo)
            {
                case TiposMovimientoContable.VentasFactura:
                    desc = string.Format("Venta Fac: {0}-{1} Cliente: {2}", d.Serie, d.NumDocumento, d.RazonSocial);
                    break;
                case TiposMovimientoContable.VentasNotaCredito:
                    desc = string.Format("NC Venta: {0}-{1} Fac: {2} Cliente: {3}", d.Serie, d.NumDocumento, d.NumFacturaRef, d.RazonSocial);
                    break;
                case TiposMovimientoContable.VentasRetencion:
                    desc = string.Format("Retención Venta Comp: {0} Fac: {1}-{2} Agente: {3}", d.NumDocumento, d.SerieFacRef, d.NumFacturaRef, d.RazonSocial);
                    break;
                case TiposMovimientoContable.ComprasFactura:
                    desc = string.Format("Compra Fac: {0}-{1} Prov: {2}", d.Serie, d.NumDocumento, d.RazonSocial);
                    break;
                case TiposMovimientoContable.ComprasNotaCredito:
                    desc = string.Format("NC Compra: {0}-{1} Fac: {2} Prov: {3}", d.Serie, d.NumDocumento, d.NumFacturaRef, d.RazonSocial);
                    break;
                default:
                    desc = string.Format("Movimiento #{0}", d.Sec);
                    break;
            }
            return desc.Length > 480 ? desc.Substring(0, 480) : desc;
        }

        private static string FormatearReferencia(string tipoCodigo, DatosMovimientoOrigen d)
        {
            if (tipoCodigo == TiposMovimientoContable.VentasRetencion)
            {
                string comp = string.IsNullOrWhiteSpace(d.NumDocumento) ? ("#" + d.Sec) : d.NumDocumento;
                string fac = !string.IsNullOrWhiteSpace(d.NumFacturaRef)
                    ? (string.IsNullOrWhiteSpace(d.SerieFacRef) ? d.NumFacturaRef : d.SerieFacRef + "-" + d.NumFacturaRef)
                    : "";
                return string.IsNullOrWhiteSpace(fac) ? comp : (comp + " (Fac " + fac + ")");
            }

            if (!string.IsNullOrWhiteSpace(d.Serie) && !string.IsNullOrWhiteSpace(d.NumDocumento))
                return d.Serie + "-" + d.NumDocumento;
            if (!string.IsNullOrWhiteSpace(d.NumDocumento))
                return d.NumDocumento;
            return "#" + d.Sec;
        }

        private static void InsertarLineaAsientoSeguro(
            SqlConnection cn,
            SqlTransaction tr,
            DateTime fecha,
            string cuenta,
            string descripcion,
            decimal debe,
            decimal haber,
            int idCli,
            int idMovimiento,
            string tipo,
            string ruc,
            string origen,
            decimal baseVal,
            int? idUser,
            string numAsiento,
            string observacion)
        {
            string nombreCuenta = ContabilidadTributariaService.ObtenerNombreCuenta(cuenta, cn, tr);
            const string sql = @"
                INSERT INTO dbo.CONTASIENTOS
                    (fecha, cuenta, movimientoTexto, numAsiento, descripcion, debe, haber, idCLi, idMovimiento,
                     estado, observacion, asientoInicial, tipo, ruc, origen, cerrado, [base], idRet, idEmpresa, idTrs, idUser, fechaRegistro)
                VALUES
                    (@fecha, @cuenta, @movimientoTexto, @numAsiento, @descripcion, @debe, @haber, @idCLi, @idMovimiento,
                     1, @observacion, 0, @tipo, @ruc, @origen, 0, @base, 0, 1, 1, @idUser, GETDATE());";

            using (var cmd = new SqlCommand(sql, cn, tr))
            {
                cmd.Parameters.Add("@fecha", SqlDbType.DateTime).Value = fecha.Date;
                cmd.Parameters.Add("@cuenta", SqlDbType.NVarChar, 50).Value = (object)cuenta ?? DBNull.Value;
                cmd.Parameters.Add("@movimientoTexto", SqlDbType.NVarChar, 250).Value = (object)nombreCuenta ?? DBNull.Value;
                cmd.Parameters.Add("@numAsiento", SqlDbType.NVarChar, 50).Value = numAsiento;
                cmd.Parameters.Add("@descripcion", SqlDbType.NVarChar, 500).Value = (object)descripcion ?? DBNull.Value;
                cmd.Parameters.Add("@debe", SqlDbType.Decimal).Value = debe;
                cmd.Parameters.Add("@haber", SqlDbType.Decimal).Value = haber;
                cmd.Parameters.Add("@idCLi", SqlDbType.Int).Value = idCli > 0 ? (object)idCli : DBNull.Value;
                cmd.Parameters.Add("@idMovimiento", SqlDbType.Int).Value = idMovimiento;
                cmd.Parameters.Add("@observacion", SqlDbType.NVarChar, 500).Value = (object)observacion ?? "";
                cmd.Parameters.Add("@tipo", SqlDbType.NVarChar, 50).Value = (object)tipo ?? DBNull.Value;
                cmd.Parameters.Add("@ruc", SqlDbType.NVarChar, 20).Value = (object)ruc ?? DBNull.Value;
                cmd.Parameters.Add("@origen", SqlDbType.NVarChar, 50).Value = (object)origen ?? DBNull.Value;
                cmd.Parameters.Add("@base", SqlDbType.Decimal).Value = baseVal;
                cmd.Parameters.Add("@idUser", SqlDbType.Int).Value = idUser.HasValue ? (object)idUser.Value : DBNull.Value;
                cmd.ExecuteNonQuery();
            }
        }

        private static void RegistrarTraza(ResultadoGeneracionAsiento res, Exception ex = null)
        {
            string linea = string.Format(
                CultureInfo.InvariantCulture,
                "[ConfiguracionContable] {0:yyyy-MM-dd HH:mm:ss} | User={1} ({2}) | Tipo={3} | Sec={4} | Codigo={5} | Asiento={6} | Msg={7}",
                res.FechaOperacion,
                res.UsuarioId,
                res.UsuarioNombre,
                res.TipoMovimiento,
                res.SecMovimiento,
                res.CodigoResultado,
                string.IsNullOrWhiteSpace(res.NumAsiento) ? "-" : res.NumAsiento,
                res.Mensaje);

            if (ex != null)
                Trace.TraceError(linea + " | Ex=" + ex);
            else if (res.Exito)
                Trace.TraceInformation(linea);
            else
                Trace.TraceWarning(linea);
        }

        #endregion
    }
}
