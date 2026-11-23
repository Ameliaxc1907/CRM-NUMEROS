using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;
using System.Text;
using System.Web.Script.Serialization;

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
        internal const decimal PrecioFacturaElectronicaSinIva = 3.30m;
        private const int ErrorColumnaSqlInexistente = 207;

        internal static Dictionary<string, string> LeerConfiguracion(Datos.DB_9AE444_facturacionAvEntities db, int ventaId)
        {
            try
            {
                string json = db.Database.SqlQuery<string>(@"SELECT ConfiguracionServicio FROM dbo.GTCLIENTESSERVICIOS WHERE sec=@venta",
                    new SqlParameter("@venta", ventaId)).SingleOrDefault();
                return string.IsNullOrEmpty(json) ? new Dictionary<string, string>()
                    : new JavaScriptSerializer().Deserialize<Dictionary<string, string>>(json);
            }
            catch (SqlException ex) when (ex.Number == ErrorColumnaSqlInexistente)
            {
                return new Dictionary<string, string>();
            }
        }

        internal static void GuardarConfiguracion(Datos.DB_9AE444_facturacionAvEntities db, int ventaId, Dictionary<string, string> campos)
        {
            try
            {
                db.Database.ExecuteSqlCommand(@"UPDATE dbo.GTCLIENTESSERVICIOS SET ConfiguracionServicio=@datos WHERE sec=@venta",
                    new SqlParameter("@venta", ventaId), new SqlParameter("@datos", System.Data.SqlDbType.NVarChar, -1)
                    {
                        Value = campos.Count == 0 ? (object)DBNull.Value : new JavaScriptSerializer().Serialize(campos)
                    });
            }
            catch (SqlException ex) when (ex.Number == ErrorColumnaSqlInexistente)
            {
                if (campos.Count > 0)
                    throw new InvalidOperationException("Falta aplicar la migración de configuración de servicios (20261123_001).", ex);
            }
        }

        internal static Dictionary<int, bool> RequisitosGuardados(Datos.DB_9AE444_facturacionAvEntities db, int ventaId)
        {
            return db.GTSERVICIODEVREQ.Where(r => r.idClientesServicios == ventaId && r.idDevolucionRequisitos.HasValue && r.estado.HasValue)
                .OrderByDescending(r => r.sec).ToList().GroupBy(r => r.idDevolucionRequisitos.Value)
                .ToDictionary(g => g.Key, g => g.First().estado.Value);
        }

        internal static void GuardarRequisitos(Datos.DB_9AE444_facturacionAvEntities db, int ventaId,
            IDictionary<int, bool> requisitos, bool reemplazar)
        {
            if (reemplazar)
                db.Database.ExecuteSqlCommand("DELETE FROM dbo.GTSERVICIODEVREQ WHERE idClientesServicios=@venta",
                    new SqlParameter("@venta", ventaId));

            db.GTSERVICIODEVREQ.AddRange(requisitos.Select(requisito => new Datos.GTSERVICIODEVREQ
            {
                idClientesServicios = ventaId,
                idDevolucionRequisitos = requisito.Key,
                estado = requisito.Value
            }));
        }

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
            public int Id { get; set; }
            public string Descripcion { get; set; }
            public bool Cumplido { get; set; }
        }

        internal static System.Collections.Generic.List<RequisitoFirma> RequisitosFirma(int ventaId)
        {
            using (var db = new Datos.DB_9AE444_facturacionAvEntities())
                return RequisitosFirma(db, ventaId);
        }

        private static List<RequisitoFirma> RequisitosFirma(Datos.DB_9AE444_facturacionAvEntities db, int ventaId)
        {
                var requisitos = db.Database.SqlQuery<RequisitoFirma>(@"SELECT R.sec AS Id,
                R.requisito AS Descripcion, ISNULL(D.estado,0) AS Cumplido
                FROM GTCLIENTESSERVICIOS V
                INNER JOIN CLIENTES C ON C.codCliente=V.idCliente
                LEFT JOIN dbo.FirmaElectronicaRequisitosTipo T ON T.VentaId=V.sec
                INNER JOIN GTSERVICIOSAREAS A ON A.idServicio=V.idServicio AND A.tipo='requisito'
                INNER JOIN GTSERVICIOREQUISITOS R ON R.sec=TRY_CONVERT(int,A.area)
                    AND R.tipo=COALESCE(T.Tipo,CASE WHEN C.tipo_cliente='2' THEN 'EMPRESA' ELSE 'NATURAL' END)
                OUTER APPLY(SELECT TOP(1) estado FROM GTSERVICIODEVREQ
                    WHERE idClientesServicios=V.sec AND idDevolucionRequisitos=R.sec ORDER BY sec DESC) D
                WHERE V.sec=@venta ORDER BY A.sec", new SqlParameter("@venta", ventaId)).ToList();
            foreach (var requisito in requisitos)
                requisito.Descripcion = global::requisitoLista.ConInicialMayuscula(requisito.Descripcion);
            return requisitos;
        }

        internal static List<global::requisitoLista> RequisitosFirmaServicio(Datos.DB_9AE444_facturacionAvEntities db, int servicioId, string tipo)
        {
            return db.Database.SqlQuery<global::requisitoLista>(@"SELECT R.sec AS Id,R.requisito AS Descripcion
                FROM GTSERVICIOSAREAS A INNER JOIN GTSERVICIOREQUISITOS R ON R.sec=TRY_CONVERT(int,A.area)
                WHERE A.idServicio=@servicio AND A.tipo='requisito' AND R.tipo=@tipo ORDER BY A.sec",
                new SqlParameter("@servicio", servicioId), new SqlParameter("@tipo", tipo)).ToList();
        }

        internal static string TipoRequisitosFirma(int ventaId)
        {
            using (var db = new Datos.DB_9AE444_facturacionAvEntities())
                return db.Database.SqlQuery<string>(@"SELECT COALESCE(T.Tipo,CASE WHEN C.tipo_cliente='2'
                    THEN 'EMPRESA' ELSE 'NATURAL' END) FROM GTCLIENTESSERVICIOS V INNER JOIN CLIENTES C ON C.codCliente=V.idCliente
                    LEFT JOIN dbo.FirmaElectronicaRequisitosTipo T ON T.VentaId=V.sec WHERE V.sec=@venta",
                    new SqlParameter("@venta", ventaId)).FirstOrDefault() ?? "NATURAL";
        }

        internal static void GuardarTipoFirma(Datos.DB_9AE444_facturacionAvEntities db, int ventaId, string tipo)
        {
            if (tipo != "NATURAL" && tipo != "EMPRESA") throw new InvalidOperationException("Seleccione persona natural o persona jurídica.");
            int filas = db.Database.ExecuteSqlCommand(@"IF EXISTS(SELECT 1 FROM GTCLIENTESSERVICIOS V INNER JOIN GTSERVICIOS S ON S.idServicio=V.idServicio
                WHERE V.sec=@venta AND S.descripcion COLLATE Latin1_General_CI_AI='FIRMA ELECTRONICA')
                BEGIN
                    UPDATE dbo.FirmaElectronicaRequisitosTipo WITH(UPDLOCK,SERIALIZABLE) SET Tipo=@tipo,FechaActualizacion=GETDATE() WHERE VentaId=@venta;
                    IF @@ROWCOUNT=0 INSERT dbo.FirmaElectronicaRequisitosTipo(VentaId,Tipo) VALUES(@venta,@tipo);
                END", new SqlParameter("@venta", ventaId), new SqlParameter("@tipo", tipo));
            if (filas > 0) Cliente360ActividadService.RegistrarVenta(db, ventaId, Cliente360ActividadService.UsuarioActual(), "Tipo de firma electrónica actualizado");
        }

        internal static void GuardarRequisitosFirma(int ventaId, int usuarioId, IDictionary<int, bool> requisitos)
        {
            using (var db = new Datos.DB_9AE444_facturacionAvEntities())
            using (var transaccion = db.Database.BeginTransaction())
            {
                var venta = db.GTCLIENTESSERVICIOS.SqlQuery(@"SELECT V.* FROM GTCLIENTESSERVICIOS V WITH (UPDLOCK,HOLDLOCK)
                    INNER JOIN GTSERVICIOS S ON S.idServicio=V.idServicio
                    WHERE V.sec=@venta AND S.descripcion COLLATE Latin1_General_CI_AI='FIRMA ELECTRONICA'",
                    new SqlParameter("@venta", ventaId)).FirstOrDefault();
                if (usuarioId <= 0 || venta == null || venta.estadoProceso != FacturacionElectronicaFlujoService.EstadoProceso
                    || !FacturacionElectronicaFlujoService.PuedeGestionar(db, usuarioId))
                    throw new InvalidOperationException("La orden debe estar activa en Servicio al Cliente y el usuario debe tener permisos para modificar los requisitos.");

                var catalogo = new HashSet<int>(RequisitosFirma(db, ventaId).Select(r => r.Id));
                if (requisitos == null || catalogo.Count == 0 || !catalogo.SetEquals(requisitos.Keys))
                    throw new InvalidOperationException("Los requisitos cambiaron. Abra nuevamente la orden antes de guardar.");

                var sql = new StringBuilder();
                var parametros = new List<SqlParameter> { new SqlParameter("@venta", ventaId) };
                int indice = 0;
                foreach (var requisito in requisitos)
                {
                    string id = "@requisito" + indice, estado = "@estado" + indice;
                    sql.Append("UPDATE GTSERVICIODEVREQ SET estado=" + estado + " WHERE idClientesServicios=@venta AND idDevolucionRequisitos=" + id + "; ");
                    sql.Append("IF @@ROWCOUNT=0 INSERT GTSERVICIODEVREQ (idClientesServicios,idDevolucionRequisitos,estado) VALUES (@venta," + id + "," + estado + "); ");
                    parametros.Add(new SqlParameter(id, requisito.Key));
                    parametros.Add(new SqlParameter(estado, requisito.Value));
                    indice++;
                }
                db.Database.ExecuteSqlCommand(sql.ToString(), parametros.ToArray());
                Cliente360ActividadService.RegistrarVenta(db, ventaId, usuarioId, "Requisitos de firma electrónica actualizados");
                transaccion.Commit();
            }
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
            int filas = db.Database.ExecuteSqlCommand(@"UPDATE GTCLIENTESSERVICIOS SET
                CantidadFacturasEmitir=CASE WHEN @conservarCantidad=1 THEN CantidadFacturasEmitir ELSE @cantidad END,
                FechaVencimientoServicio=@fecha,
                EsVentaDevoluciones=CASE WHEN @devoluciones=1 THEN 1 ELSE ISNULL(EsVentaDevoluciones,0) END
                WHERE sec=@venta", new SqlParameter("@venta", ventaId),
                new SqlParameter("@cantidad", (object)cantidad ?? DBNull.Value),
                new SqlParameter("@fecha", (object)vencimiento ?? DBNull.Value),
                new SqlParameter("@conservarCantidad", esPaquete),
                new SqlParameter("@devoluciones", devoluciones));
            if (filas > 0) Cliente360ActividadService.RegistrarVenta(db, ventaId, Cliente360ActividadService.UsuarioActual(), "Datos de revisión y vencimiento del servicio actualizados");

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
