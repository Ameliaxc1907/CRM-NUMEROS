using System;
using System.Data.SqlClient;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;

namespace AspxMvc.GestionTributaria
{
    internal sealed class DatosRevisionVenta
    {
        public int? CantidadFacturasEmitir { get; set; }
        public DateTime? FechaVencimientoServicio { get; set; }
        public bool EsVentaDevoluciones { get; set; }
    }

    internal static class VentaRevisionService
    {
        internal static string RequisitoDevolucion(string texto)
        {
            string requisito = Regex.Replace(texto ?? "", @"^\s*copia\s+(?:de\s+)?", "", RegexOptions.IgnoreCase).Trim();
            if (Regex.IsMatch(requisito, @"^c[eé]dula\s+(?:de\s+)?identidad?$", RegexOptions.IgnoreCase))
                return "Cédula de identidad";
            if (Regex.IsMatch(requisito, @"^papeleta\s+(?:de\s+)?votaci[oó]n$", RegexOptions.IgnoreCase))
                return "Papeleta de votación";
            return requisito;
        }

        internal sealed class RequisitoFirma
        {
            public string Descripcion { get; set; }
            public bool Cumplido { get; set; }
        }

        internal static System.Collections.Generic.List<RequisitoFirma> RequisitosFirma(int ventaId)
        {
            using (var db = new Datos.DB_9AE444_facturacionAvEntities())
                return db.Database.SqlQuery<RequisitoFirma>(@"SELECT
                    COALESCE(R.requisito,'Requisito sin descripción en el catálogo') AS Descripcion,
                    ISNULL(D.estado,0) AS Cumplido
                    FROM GTSERVICIODEVREQ D
                    INNER JOIN GTCLIENTESSERVICIOS V ON V.sec=D.idClientesServicios
                    INNER JOIN CLIENTES C ON C.codCliente=V.idCliente
                    OUTER APPLY(SELECT TOP(1) requisito FROM GTSERVICIOREQUISITOS
                        WHERE sec=D.idDevolucionRequisitos AND tipo=CASE WHEN C.tipo_cliente='1' THEN 'NATURAL' ELSE 'EMPRESA' END) R
                    WHERE V.sec=@venta ORDER BY D.idDevolucionRequisitos", new SqlParameter("@venta", ventaId)).ToList();
        }

        internal static DatosRevisionVenta Obtener(int ventaId)
        {
            if (ventaId <= 0) return new DatosRevisionVenta();
            using (var db = new Datos.DB_9AE444_facturacionAvEntities())
                return db.Database.SqlQuery<DatosRevisionVenta>(@"SELECT CantidadFacturasEmitir,
                    FechaVencimientoServicio, ISNULL(EsVentaDevoluciones,0) AS EsVentaDevoluciones
                    FROM GTCLIENTESSERVICIOS WHERE sec=@venta", new SqlParameter("@venta", ventaId))
                    .FirstOrDefault() ?? new DatosRevisionVenta();
        }

        internal static void Guardar(Datos.DB_9AE444_facturacionAvEntities db, int ventaId,
            int? cantidad, DateTime? vencimiento, bool devoluciones)
        {
            if (cantidad.HasValue && cantidad <= 0) throw new InvalidOperationException("Ingrese una cantidad de facturas mayor a cero.");
            var venta = (from v in db.GTCLIENTESSERVICIOS
                         join s in db.GTSERVICIOS on v.idServicio equals s.idServicio
                         where v.sec == ventaId
                         select new { v.idCliente, v.Detalle, v.estado, Servicio = s.descripcion }).FirstOrDefault();
            bool esPaquete = venta != null && FacturacionElectronicaFlujoService.EsPaqueteFacturacion(venta.Servicio);
            db.Database.ExecuteSqlCommand(@"UPDATE GTCLIENTESSERVICIOS SET
                CantidadFacturasEmitir=CASE WHEN @conservarCantidad=1 THEN CantidadFacturasEmitir ELSE @cantidad END,
                FechaVencimientoServicio=@fecha,
                EsVentaDevoluciones=CASE WHEN @devoluciones=1 THEN 1 ELSE ISNULL(EsVentaDevoluciones,0) END
                WHERE sec=@venta", new SqlParameter("@venta", ventaId),
                new SqlParameter("@cantidad", (object)cantidad ?? DBNull.Value),
                new SqlParameter("@fecha", (object)vencimiento ?? DBNull.Value),
                new SqlParameter("@conservarCantidad", esPaquete),
                new SqlParameter("@devoluciones", devoluciones));

            if (venta != null && !string.Equals(venta.estado, "COTIZACION", StringComparison.OrdinalIgnoreCase)
                && (esPaquete || FacturacionElectronicaFlujoService.EsFacturacionElectronica(venta.Servicio)))
                FacturacionElectronicaFlujoService.RegistrarProveedorPersonalizado(db, venta.idCliente ?? 0,
                    FacturacionElectronicaFlujoService.ExtraerProveedorRegistrado(venta.Detalle));
        }

        internal static DateTime VencimientoPredeterminado(DateTime fechaVenta, string servicio, string duracion)
        {
            if ((servicio ?? "").IndexOf("FIRMA", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                Match plazo = Regex.Match(duracion ?? "", @"(\d+)\s*(año|mes|día|dia)", RegexOptions.IgnoreCase);
                int cantidad;
                if (plazo.Success && int.TryParse(plazo.Groups[1].Value, out cantidad) && cantidad > 0 && cantidad <= 100)
                {
                    string unidad = plazo.Groups[2].Value.ToLowerInvariant();
                    if (unidad == "año") return fechaVenta.Date.AddYears(cantidad);
                    if (unidad == "mes") return fechaVenta.Date.AddMonths(cantidad);
                    return fechaVenta.Date.AddDays(cantidad);
                }
            }
            return fechaVenta.Date.AddDays(15);
        }

        internal static string DetallePeriodo(string anio, string mes, string anioHasta, string mesHasta)
        {
            int desde, hasta, mesDesde, mesFin;
            if (!int.TryParse(anio, out desde) || !int.TryParse(anioHasta, out hasta)
                || desde < 1900 || desde > 2200 || hasta < 1900 || hasta > 2200) return string.Empty;
            var cultura = CultureInfo.GetCultureInfo("es-EC");
            string inicio = int.TryParse(mes, out mesDesde) && mesDesde >= 1 && mesDesde <= 12
                ? cultura.DateTimeFormat.GetMonthName(mesDesde) : (mes ?? "").Trim().ToLowerInvariant();
            string fin = int.TryParse(mesHasta, out mesFin) && mesFin >= 1 && mesFin <= 12
                ? cultura.DateTimeFormat.GetMonthName(mesFin) : (mesHasta ?? "").Trim().ToLowerInvariant();
            return "Desde " + inicio + " " + desde + " hasta " + fin + " " + hasta;
        }
    }
}
