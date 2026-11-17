using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Linq;
using System.Web;
using System.Web.Script.Serialization;

namespace AspxMvc.GestionTributaria
{
    internal sealed class FiltroRenovacion
    {
        public FiltroRenovacion() { }
        public int ServicioId { get; set; }
        public string Servicio { get; set; }
        public int ResponsableId { get; set; }
        public string Responsable { get; set; }
    }

    internal static partial class RenovacionesService
    {
        internal static void ExigirGestion(int usuario)
        {
            if (!ModuloPermitido(HttpContext.Current) || !Permitido(usuario, "GESTIONAR"))
                throw new InvalidOperationException("No tiene permiso para gestionar renovaciones.");
        }

        private static string CategoriasAutorizadas(int usuario)
        {
            var categorias = new[] { "GENERAL", "IVA", "RENTA", "NOMINA", "IVA_TERCERA_EDAD", "IVA_DISCAPACIDAD" }.Where(c => Permitido(usuario, c)).ToArray();
            if (categorias.Length == 0) throw new InvalidOperationException("No tiene servicios autorizados en Renovaciones.");
            return "('" + string.Join("','", categorias) + "')";
        }

        internal static bool SeleccionDisponible()
        {
            using (var db = new Datos.DB_9AE444_facturacionAvEntities())
                return db.Database.SqlQuery<int>("SELECT CASE WHEN OBJECT_ID('dbo.SC_RenovacionSeleccion','U') IS NULL THEN 0 ELSE 1 END").Single() == 1;
        }

        internal static List<FiltroRenovacion> ConsultarFiltros(int usuario, bool gestionar)
        {
            if (!Permitido(usuario, gestionar ? "GESTIONAR" : "CONSULTAR")) throw new InvalidOperationException("Sin permiso para esta vista de Renovaciones.");
            string categorias = CategoriasAutorizadas(usuario);
            using (var db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                db.Database.CommandTimeout = 120;
                return db.Database.SqlQuery<FiltroRenovacion>(@"SELECT DISTINCT E.ServicioId,S.descripcion AS Servicio,
                    ISNULL(U.usu_secuencial,0) AS ResponsableId,ISNULL(U.usu_nombre,'Sin responsable') AS Responsable
                    FROM dbo.SC_Renovacion R JOIN dbo.SC_RenovacionSerie E ON E.Id=R.SerieId
                    JOIN dbo.GTCLIENTESSERVICIOS V ON V.sec=E.VentaOriginalId
                    JOIN dbo.CLIENTES C ON C.codCliente=E.ClienteId JOIN dbo.GTSERVICIOS S ON S.idServicio=E.ServicioId
                    LEFT JOIN dbo.Usuario U ON U.usu_secuencial=COALESCE(V.asignacionUsuario,V.idUser)
                    WHERE (@gestionar=0 OR R.VentaNuevaId IS NULL) AND " + CategoriaSql + " IN " + categorias,
                    new SqlParameter("@gestionar", gestionar)).ToList();
            }
        }

        internal static List<RenovacionPendiente> ConsultarVista(int usuario, bool gestionar, string cliente, string proceso, int servicio, DateTime? mes, int periodicidad, string estado, int responsable)
        {
            if (!Permitido(usuario, gestionar ? "GESTIONAR" : "CONSULTAR")) throw new InvalidOperationException("Sin permiso para esta vista de Renovaciones.");
            string categorias = CategoriasAutorizadas(usuario);
            using (var db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                db.Database.CommandTimeout = 120;
                return db.Database.SqlQuery<RenovacionPendiente>(Consulta(false) + " WHERE " + CategoriaSql + " IN " + categorias + @"
                    AND (@cliente='' OR C.nombreRazonSocial COLLATE Latin1_General_CI_AI LIKE @cliente OR C.numeroIdentificacion COLLATE Latin1_General_CI_AI LIKE @cliente)
                    AND (@proceso='' OR V.proceso COLLATE Latin1_General_CI_AI LIKE @proceso) AND (@servicio=0 OR E.ServicioId=@servicio)
                    AND (@mes IS NULL OR R.Periodo=@mes) AND (@periodicidad=0 OR COALESCE(Renovada.periodicidad,E.Periodicidad)=@periodicidad)
                    AND (@estado='' OR (@estado='BORRADOR' AND E.Activa=1 AND R.Estado='PENDIENTE' AND NULLIF(R.Borrador,'') IS NOT NULL)
                        OR (@estado='PENDIENTE' AND E.Activa=1 AND R.Estado='PENDIENTE' AND NULLIF(R.Borrador,'') IS NULL)
                        OR (@estado='INACTIVA' AND (R.Estado='INACTIVA' OR E.Activa=0)) OR (@estado='CONFIRMADA' AND E.Activa=1 AND R.Estado=@estado)
                        OR (@estado='RENOVADA' AND R.Estado=@estado))
                    AND (@responsable=0 OR U.usu_secuencial=@responsable)
                    AND (@gestionar=0 OR R.VentaNuevaId IS NULL)
                    ORDER BY C.nombreRazonSocial,E.ClienteId,R.Periodo,S.descripcion,R.Id",
                    new SqlParameter("@cliente", string.IsNullOrWhiteSpace(cliente) ? "" : "%" + cliente.Trim() + "%"),
                    new SqlParameter("@proceso", string.IsNullOrWhiteSpace(proceso) ? "" : "%" + proceso.Trim() + "%"),
                    new SqlParameter("@servicio", servicio), new SqlParameter("@mes", (object)mes ?? DBNull.Value),
                    new SqlParameter("@periodicidad", periodicidad), new SqlParameter("@estado", estado ?? ""),
                    new SqlParameter("@responsable", responsable), new SqlParameter("@gestionar", gestionar)).ToList();
            }
        }

        internal static HashSet<int> Seleccionados(int usuario)
        {
            ExigirGestion(usuario);
            using (var db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                db.Database.CommandTimeout = 120;
                return new HashSet<int>(db.Database.SqlQuery<int>(@"SELECT X.RenovacionId FROM dbo.SC_RenovacionSeleccion X
                    JOIN dbo.SC_Renovacion R ON R.Id=X.RenovacionId JOIN dbo.SC_RenovacionSerie E ON E.Id=R.SerieId
                    WHERE UsuarioId=@usuario AND Seleccionada=1 AND E.Activa=1 AND R.Estado='CONFIRMADA'
                        AND R.Aceptada=1 AND NULLIF(R.Borrador,'') IS NOT NULL AND R.VentaNuevaId IS NULL", new SqlParameter("@usuario", usuario)));
            }
        }

        internal static HashSet<int> Deseleccionados(int usuario)
        {
            ExigirGestion(usuario);
            using (var db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                db.Database.CommandTimeout = 120;
                return new HashSet<int>(db.Database.SqlQuery<int>(@"SELECT X.RenovacionId FROM dbo.SC_RenovacionSeleccion X
                    WHERE UsuarioId=@usuario AND Seleccionada=0", new SqlParameter("@usuario", usuario)));
            }
        }

        internal static void GuardarSeleccion(int usuario, IDictionary<int, bool> seleccion)
        {
            ExigirGestion(usuario);
            if (seleccion.Count == 0) return;
            string categorias = CategoriasAutorizadas(usuario);
            using (var db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                db.Database.CommandTimeout = 120;
                // IDs enteros obtenidos de las filas del servidor; las categorías proceden de la lista cerrada.
                string ids = string.Join(",", seleccion.Keys.OrderBy(id => id));
                string marcados = string.Join(",", seleccion.Where(c => c.Value).Select(c => c.Key).DefaultIfEmpty(0));
                int autorizados = db.Database.SqlQuery<int>(@"SELECT COUNT(*) FROM dbo.SC_Renovacion R
                    JOIN dbo.SC_RenovacionSerie E ON E.Id=R.SerieId JOIN dbo.GTSERVICIOS S ON S.idServicio=E.ServicioId
                    WHERE R.Id IN(" + ids + ") AND " + CategoriaSql + " IN " + categorias
                    + " AND (R.Id NOT IN(" + marcados + @") OR (E.Activa=1 AND R.Estado='CONFIRMADA' AND R.Aceptada=1
                        AND NULLIF(R.Borrador,'') IS NOT NULL AND R.VentaNuevaId IS NULL))").Single();
                if (autorizados != seleccion.Count) throw new InvalidOperationException("Solo puede seleccionar renovaciones autorizadas en estado Gestionado, revisadas y aceptadas por el cliente.");
                // No retener bloqueos de lectura sobre la renovación al escribir la selección:
                // la generación de ventas bloquea primero la renovación y después esta tabla.
                using (var tx = db.Database.BeginTransaction(IsolationLevel.Serializable))
                {
                    foreach (var cambio in seleccion.OrderBy(c => c.Key))
                        db.Database.ExecuteSqlCommand(@"UPDATE dbo.SC_RenovacionSeleccion WITH(UPDLOCK,HOLDLOCK)
                            SET Seleccionada=@seleccionada,FechaModificacion=SYSUTCDATETIME() WHERE UsuarioId=@usuario AND RenovacionId=@id;
                            IF @@ROWCOUNT=0 INSERT dbo.SC_RenovacionSeleccion(UsuarioId,RenovacionId,Seleccionada) VALUES(@usuario,@id,@seleccionada);",
                            new SqlParameter("@usuario", usuario), new SqlParameter("@id", cambio.Key), new SqlParameter("@seleccionada", cambio.Value));
                    tx.Commit();
                }
            }
        }

        internal static int ContarPendientesMes(int usuario, DateTime hoy)
        {
            if (!Permitido(usuario, "GESTIONAR")) return 0;
            string categorias = CategoriasAutorizadas(usuario);
            using (var db = new Datos.DB_9AE444_facturacionAvEntities())
                return db.Database.SqlQuery<int>(@"SELECT COUNT(*) FROM dbo.SC_Renovacion R
                    JOIN dbo.SC_RenovacionSerie E ON E.Id=R.SerieId JOIN dbo.GTSERVICIOS S ON S.idServicio=E.ServicioId
                    WHERE E.Activa=1 AND R.VentaNuevaId IS NULL AND R.Estado IN('PENDIENTE','CONFIRMADA')
                    AND R.Periodo=@mes AND " + CategoriaSql + " IN " + categorias,
                    new SqlParameter("@mes", RenovacionesReglas.Mes(hoy))).Single();
        }

        internal static DataTable LeerSerieHistorial(RenovacionPendiente fila, int usuario)
        {
            Obtener(fila.Id, usuario);
            using (var db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                var registros = db.Database.SqlQuery<FilaHistorialSerie>(@"SELECT R.Id,R.Periodo,R.Estado,R.Aceptada,
                    R.FechaRevision,R.FechaConfirmacion,R.VentaNuevaId,V.proceso AS ProcesoVenta,
                    ISNULL(U.usu_nombre,'Sin gestión') AS Usuario FROM dbo.SC_Renovacion R
                    LEFT JOIN dbo.GTCLIENTESSERVICIOS V ON V.sec=R.VentaNuevaId
                    LEFT JOIN dbo.Usuario U ON U.usu_secuencial=COALESCE(R.ConfirmadoPor,R.RevisadoPor)
                    WHERE R.SerieId=@serie ORDER BY R.Periodo,R.Id", new SqlParameter("@serie", fila.SerieId)).ToList();
                var tabla = new DataTable();
                tabla.Columns.Add("Período"); tabla.Columns.Add("Estado"); tabla.Columns.Add("Revisión"); tabla.Columns.Add("Confirmación"); tabla.Columns.Add("Venta"); tabla.Columns.Add("Proceso venta"); tabla.Columns.Add("Responsable");
                foreach (var r in registros) tabla.Rows.Add(r.Periodo.ToString("MM/yyyy"), r.Estado == "CONFIRMADA" ? "GESTIONADO" : r.Estado,
                    r.FechaRevision.HasValue ? r.FechaRevision.Value.ToString("dd/MM/yyyy HH:mm") : "", r.FechaConfirmacion.HasValue ? r.FechaConfirmacion.Value.ToString("dd/MM/yyyy HH:mm") : "",
                    r.VentaNuevaId.HasValue ? r.VentaNuevaId.ToString() : "", r.ProcesoVenta, r.Usuario);
                return tabla;
            }
        }

        internal static string ObservacionesBorrador(string json)
        {
            if (string.IsNullOrWhiteSpace(json)) return "Sin observaciones guardadas.";
            try
            {
                var borrador = new JavaScriptSerializer { MaxJsonLength = 1024 * 1024 }.Deserialize<GTVENTAS.BorradorRenovacion>(json);
                var observaciones = ((borrador == null ? null : borrador.Campos) ?? new Dictionary<string, string>()).Where(c =>
                    new[] { "txtDetalle", "txtEspecificaciones", "txtObservacion", "txtObservaciones" }.Any(k => c.Key.EndsWith(k, StringComparison.Ordinal))
                    && !string.IsNullOrWhiteSpace(c.Value)).Select(c => c.Value).Distinct().ToArray();
                return observaciones.Length == 0 ? "Sin observaciones guardadas." : string.Join(" · ", observaciones);
            }
            catch (ArgumentException) { return "Observaciones del borrador anterior no disponibles."; }
            catch (InvalidOperationException) { return "Observaciones del borrador anterior no disponibles."; }
        }

        private sealed class FilaHistorialSerie
        {
            public FilaHistorialSerie() { }
            public int Id { get; set; }
            public DateTime Periodo { get; set; }
            public string Estado { get; set; }
            public bool Aceptada { get; set; }
            public DateTime? FechaRevision { get; set; }
            public DateTime? FechaConfirmacion { get; set; }
            public int? VentaNuevaId { get; set; }
            public string ProcesoVenta { get; set; }
            public string Usuario { get; set; }
        }
    }
}
