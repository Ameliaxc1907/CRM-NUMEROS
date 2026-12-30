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
                    AND (
                        (@estado = '' AND NOT (
                            R.Estado = 'INACTIVA'
                            AND R.VentaNuevaId IS NULL
                            AND EXISTS (
                                SELECT 1
                                FROM dbo.SC_RenovacionHistorial HD
                                WHERE HD.RenovacionId = R.Id
                                  AND HD.Id = (SELECT MAX(HD2.Id) FROM dbo.SC_RenovacionHistorial HD2 WHERE HD2.RenovacionId = R.Id)
                                  AND HD.Accion = 'DEPURACION_ACUMULADA'
                            )
                        ))
                        OR (@estado='BORRADOR' AND E.Activa=1 AND R.Estado='PENDIENTE' AND NULLIF(R.Borrador,'') IS NOT NULL)
                        OR (@estado='PENDIENTE' AND E.Activa=1 AND R.Estado='PENDIENTE' AND NULLIF(R.Borrador,'') IS NULL)
                        OR (@estado='INACTIVA' AND (R.Estado='INACTIVA' OR E.Activa=0)) OR (@estado='CONFIRMADA' AND E.Activa=1 AND R.Estado=@estado)
                        OR (@estado='RENOVADA' AND R.Estado=@estado))
                    AND (@responsable=0 OR U.usu_secuencial=@responsable)
                    AND (@gestionar=0 OR R.VentaNuevaId IS NULL)
                    AND NOT (
                        @mes IS NULL
                        AND R.Periodo < @mesActual
                        AND R.Estado = 'PENDIENTE'
                        AND R.VentaNuevaId IS NULL
                        AND R.Aceptada = 0
                        AND R.ConfirmadoPor IS NULL
                        AND NULLIF(R.Borrador, '') IS NULL
                    )
                    ORDER BY C.nombreRazonSocial,E.ClienteId,R.Periodo,S.descripcion,R.Id",
                    new SqlParameter("@cliente", string.IsNullOrWhiteSpace(cliente) ? "" : "%" + cliente.Trim() + "%"),
                    new SqlParameter("@proceso", string.IsNullOrWhiteSpace(proceso) ? "" : "%" + proceso.Trim() + "%"),
                    new SqlParameter("@servicio", servicio), new SqlParameter("@mes", (object)mes ?? DBNull.Value),
                    new SqlParameter("@mesActual", RenovacionesReglas.Mes(DateTime.Today)),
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

        internal sealed class RecurrenciaGrupo1Item
        {
            public int? SerieId { get; set; }
            public int ServicioId { get; set; }
            public string Servicio { get; set; }
            public int PeriodicidadId { get; set; }
            public string Periodicidad { get; set; }
            public DateTime? FechaInicio { get; set; }
            public DateTime? UltimoPeriodoAtendido { get; set; }
            public int? UltimaVentaId { get; set; }
            public string UltimaVentaProceso { get; set; }
            public DateTime? ProximoPeriodoHabilitado { get; set; }
            public int? RenovacionPendienteId { get; set; }
            public string RenovacionesPendientesTexto { get; set; }
            public bool Activa { get; set; }
            public bool CorrespondeAtencion { get; set; }
            public string EstadoTexto { get; set; }
        }

        internal sealed class RecurrenciaGrupo1Resumen
        {
            public List<RecurrenciaGrupo1Item> Items { get; private set; }
            public bool TieneRecurrencias { get { return Items.Count > 0; } }
            public bool PermiteProcesar { get; set; }
            public string MensajeBloqueo { get; set; }
            public int? RenovacionPendienteId { get; set; }

            public RecurrenciaGrupo1Resumen()
            {
                Items = new List<RecurrenciaGrupo1Item>();
                PermiteProcesar = true;
            }
        }

        private sealed class SerieGrupo1Row
        {
            public SerieGrupo1Row() { }
            public int SerieId { get; set; }
            public int ServicioId { get; set; }
            public string Servicio { get; set; }
            public int PeriodicidadId { get; set; }
            public string Periodicidad { get; set; }
            public DateTime FechaInicio { get; set; }
            public bool Activa { get; set; }
            public int VentaOriginalId { get; set; }
            public string ProcesoOriginal { get; set; }
            public DateTime? UltimoPeriodoRenovado { get; set; }
            public int? UltimaVentaRenovadaId { get; set; }
            public string UltimoProcesoRenovado { get; set; }
        }

        private sealed class RenovacionPendienteRow
        {
            public RenovacionPendienteRow() { }
            public int Id { get; set; }
            public int SerieId { get; set; }
            public DateTime Periodo { get; set; }
            public string Estado { get; set; }
            public int? VentaNuevaId { get; set; }
        }

        private sealed class LegacyPeriodServRow
        {
            public LegacyPeriodServRow() { }
            public int ServicioId { get; set; }
            public string Servicio { get; set; }
            public int PeriodicidadId { get; set; }
            public string Periodicidad { get; set; }
            public string Estado { get; set; }
            public int? UltimaVentaId { get; set; }
            public string UltimoProceso { get; set; }
            public DateTime? UltimaFechaVenta { get; set; }
            public string UltimoAnio { get; set; }
            public string UltimoMes { get; set; }
        }

        internal static RecurrenciaGrupo1Resumen ConsultarRecurrenciaGrupo1(int clienteId, DateTime hoy)
        {
            var resumen = new RecurrenciaGrupo1Resumen();
            if (clienteId <= 0) return resumen;

            DateTime mesActual = RenovacionesReglas.Mes(hoy);
            using (var db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                bool tieneTablasRenovacion = Disponible();
                var serviciosEnSerie = new HashSet<int>();

                if (tieneTablasRenovacion)
                {
                    var series = db.Database.SqlQuery<SerieGrupo1Row>(@"
                        SELECT E.Id AS SerieId, E.ServicioId, S.descripcion AS Servicio,
                               E.Periodicidad AS PeriodicidadId, ISNULL(P.descripcion, '') AS Periodicidad,
                               E.FechaInicio, E.Activa, E.VentaOriginalId, ISNULL(VO.proceso, '') AS ProcesoOriginal,
                               Ult.Periodo AS UltimoPeriodoRenovado, Ult.VentaNuevaId AS UltimaVentaRenovadaId,
                               ISNULL(Ult.Proceso, '') AS UltimoProcesoRenovado
                        FROM dbo.SC_RenovacionSerie E
                        JOIN dbo.GTSERVICIOS S ON S.idServicio = E.ServicioId
                        LEFT JOIN dbo.GTIVAPERIODICIDAD P ON P.idPeriodicidad = E.Periodicidad
                        LEFT JOIN dbo.GTCLIENTESSERVICIOS VO ON VO.sec = E.VentaOriginalId
                        OUTER APPLY (
                            SELECT TOP (1) R.Periodo, R.VentaNuevaId, VH.proceso AS Proceso
                            FROM dbo.SC_Renovacion R
                            LEFT JOIN dbo.GTCLIENTESSERVICIOS VH ON VH.sec = R.VentaNuevaId
                            WHERE R.SerieId = E.Id AND R.Estado = 'RENOVADA'
                              AND (VH.sec IS NULL OR (ISNULL(VH.estado,'') <> 'ELIMINADO' AND ISNULL(VH.estadoEliminado,'NO') <> 'SI'))
                            ORDER BY R.Periodo DESC, R.Id DESC
                        ) Ult
                        WHERE E.ClienteId = @cliente
                        ORDER BY CASE WHEN E.ServicioId = 61 THEN 0 ELSE 1 END, E.Activa DESC, E.Id DESC",
                        new SqlParameter("@cliente", clienteId)).ToList();

                    var serieIds = series.Select(s => s.SerieId).ToList();
                    var pendientesPorSerie = new Dictionary<int, List<RenovacionPendienteRow>>();
                    if (serieIds.Count > 0)
                    {
                        string inIds = string.Join(",", serieIds);
                        var pendientes = db.Database.SqlQuery<RenovacionPendienteRow>(@"
                            SELECT Id, SerieId, Periodo, Estado, VentaNuevaId
                            FROM dbo.SC_Renovacion
                            WHERE SerieId IN (" + inIds + @") AND Estado IN ('PENDIENTE','CONFIRMADA') AND VentaNuevaId IS NULL
                            ORDER BY Periodo ASC, Id ASC").ToList();
                        foreach (var p in pendientes)
                        {
                            List<RenovacionPendienteRow> lista;
                            if (!pendientesPorSerie.TryGetValue(p.SerieId, out lista))
                            {
                                lista = new List<RenovacionPendienteRow>();
                                pendientesPorSerie[p.SerieId] = lista;
                            }
                            lista.Add(p);
                        }
                    }

                    foreach (var s in series)
                    {
                        serviciosEnSerie.Add(s.ServicioId);
                        int meses = RenovacionesReglas.Meses(s.PeriodicidadId);
                        DateTime basePeriodo = s.UltimoPeriodoRenovado ?? RenovacionesReglas.Mes(s.FechaInicio);
                        DateTime? proximo = meses > 0 ? (DateTime?)basePeriodo.AddMonths(meses) : null;
                        List<RenovacionPendienteRow> pendList;
                        pendientesPorSerie.TryGetValue(s.SerieId, out pendList);
                        pendList = pendList ?? new List<RenovacionPendienteRow>();

                        bool corresponde = !s.Activa || pendList.Count > 0 || (proximo.HasValue && proximo.Value <= mesActual);
                        string pendTexto = pendList.Count > 0
                            ? string.Join(", ", pendList.Select(p => p.Periodo.ToString("MM/yyyy")))
                            : "Ninguna";
                        DateTime? proximoMostrado = pendList.Count > 0 ? pendList[0].Periodo : proximo;

                        var item = new RecurrenciaGrupo1Item
                        {
                            SerieId = s.SerieId,
                            ServicioId = s.ServicioId,
                            Servicio = s.Servicio,
                            PeriodicidadId = s.PeriodicidadId,
                            Periodicidad = string.IsNullOrWhiteSpace(s.Periodicidad) ? AspxMvc.Clases.PeriodicidadComercialServicio.Nombre(s.PeriodicidadId) : s.Periodicidad,
                            FechaInicio = s.FechaInicio,
                            UltimoPeriodoAtendido = s.UltimoPeriodoRenovado ?? RenovacionesReglas.Mes(s.FechaInicio),
                            UltimaVentaId = s.UltimaVentaRenovadaId ?? s.VentaOriginalId,
                            UltimaVentaProceso = !string.IsNullOrWhiteSpace(s.UltimoProcesoRenovado) ? s.UltimoProcesoRenovado : s.ProcesoOriginal,
                            ProximoPeriodoHabilitado = proximoMostrado,
                            RenovacionPendienteId = pendList.Count > 0 ? (int?)pendList[0].Id : null,
                            RenovacionesPendientesTexto = pendTexto,
                            Activa = s.Activa,
                            CorrespondeAtencion = corresponde,
                            EstadoTexto = !s.Activa ? "Inactiva" : (pendList.Count > 0 ? "Pendiente (" + pendList.Count + ")" : (corresponde ? "Activa - Habilitada" : "Activa - En espera"))
                        };
                        resumen.Items.Add(item);

                        if (s.ServicioId == OrdenesDevolucionesService.ServicioIvaTerceraEdadId && s.Activa)
                        {
                            if (item.RenovacionPendienteId.HasValue && !resumen.RenovacionPendienteId.HasValue)
                                resumen.RenovacionPendienteId = item.RenovacionPendienteId;
                            if (!corresponde)
                            {
                                resumen.PermiteProcesar = false;
                                resumen.MensajeBloqueo = "Todavía no corresponde una nueva atención para " + item.Servicio
                                    + " (" + item.Periodicidad + "). Último período atendido: "
                                    + (item.UltimoPeriodoAtendido.HasValue ? item.UltimoPeriodoAtendido.Value.ToString("MM/yyyy") : "No registrado")
                                    + ". Próximo período habilitado: "
                                    + (item.ProximoPeriodoHabilitado.HasValue ? item.ProximoPeriodoHabilitado.Value.ToString("MM/yyyy") : "No registrado") + ".";
                            }
                        }
                    }
                }

                // Complementar con configuraciones en dbo.GTCLIENTEPERIODSERV si no tienen serie registrada en SC_RenovacionSerie
                bool tienePeriodServ = db.Database.SqlQuery<int>(
                    "SELECT CASE WHEN OBJECT_ID('dbo.GTCLIENTEPERIODSERV','U') IS NOT NULL THEN 1 ELSE 0 END").Single() == 1;
                if (tienePeriodServ)
                {
                    var legacy = db.Database.SqlQuery<LegacyPeriodServRow>(@"
                        SELECT GP.idServicio AS ServicioId, S.descripcion AS Servicio,
                               ISNULL(GP.idPeriodicidad, 0) AS PeriodicidadId, ISNULL(P.descripcion, '') AS Periodicidad,
                               ISNULL(GP.estado, 'false') AS Estado,
                               Ult.sec AS UltimaVentaId, ISNULL(Ult.proceso, '') AS UltimoProceso,
                               Ult.FechaVenta AS UltimaFechaVenta, Ult.anio AS UltimoAnio, Ult.mes AS UltimoMes
                        FROM dbo.GTCLIENTEPERIODSERV GP
                        JOIN dbo.GTSERVICIOS S ON S.idServicio = GP.idServicio
                        LEFT JOIN dbo.GTIVAPERIODICIDAD P ON P.idPeriodicidad = GP.idPeriodicidad
                        OUTER APPLY (
                            SELECT TOP (1) V.sec, V.proceso, V.FechaVenta, V.anio, V.mes
                            FROM dbo.GTCLIENTESSERVICIOS V
                            WHERE V.idCliente = GP.idCliente AND V.idServicio = GP.idServicio
                              AND ISNULL(V.estado, '') NOT IN ('ELIMINADO','COTIZACION','INCOMPLETA')
                              AND ISNULL(V.estadoEliminado, 'NO') <> 'SI'
                            ORDER BY V.sec DESC
                        ) Ult
                        WHERE GP.idCliente = @cliente",
                        new SqlParameter("@cliente", clienteId)).ToList();

                    foreach (var l in legacy)
                    {
                        if (serviciosEnSerie.Contains(l.ServicioId)) continue;
                        bool activa = string.Equals((l.Estado ?? "").Trim(), "true", StringComparison.OrdinalIgnoreCase);
                        int meses = RenovacionesReglas.Meses(l.PeriodicidadId);
                        DateTime? ultPeriodo = ResolverPeriodoVenta(l.UltimoAnio, l.UltimoMes, l.UltimaFechaVenta);
                        DateTime? proximo = (activa && meses > 0 && ultPeriodo.HasValue) ? (DateTime?)ultPeriodo.Value.AddMonths(meses) : null;
                        bool corresponde = !activa || meses == 0 || !proximo.HasValue || proximo.Value <= mesActual;

                        var item = new RecurrenciaGrupo1Item
                        {
                            SerieId = null,
                            ServicioId = l.ServicioId,
                            Servicio = l.Servicio,
                            PeriodicidadId = l.PeriodicidadId,
                            Periodicidad = string.IsNullOrWhiteSpace(l.Periodicidad) ? AspxMvc.Clases.PeriodicidadComercialServicio.Nombre(l.PeriodicidadId) : l.Periodicidad,
                            FechaInicio = null,
                            UltimoPeriodoAtendido = ultPeriodo,
                            UltimaVentaId = l.UltimaVentaId,
                            UltimaVentaProceso = l.UltimoProceso,
                            ProximoPeriodoHabilitado = proximo,
                            RenovacionPendienteId = null,
                            RenovacionesPendientesTexto = "No registrado",
                            Activa = activa,
                            CorrespondeAtencion = corresponde,
                            EstadoTexto = !activa ? "Inactiva" : (corresponde ? "Activa - Habilitada" : "Activa - En espera")
                        };
                        resumen.Items.Add(item);

                        if (l.ServicioId == OrdenesDevolucionesService.ServicioIvaTerceraEdadId && activa && !corresponde && resumen.PermiteProcesar)
                        {
                            resumen.PermiteProcesar = false;
                            resumen.MensajeBloqueo = "Todavía no corresponde una nueva atención para " + item.Servicio
                                + " (" + item.Periodicidad + "). Último período atendido: "
                                + ultPeriodo.Value.ToString("MM/yyyy") + ". Próximo período habilitado: "
                                + proximo.Value.ToString("MM/yyyy") + ".";
                        }
                    }
                }
            }
            return resumen;
        }

        private static DateTime? ResolverPeriodoVenta(string anio, string mes, DateTime? fechaVenta)
        {
            int a;
            if (int.TryParse((anio ?? "").Trim(), out a) && a >= 2000 && a <= 2100)
            {
                int m = OrdenesDevolucionesService.NumeroMes(mes);
                if (m > 0) return new DateTime(a, m, 1);
                if (fechaVenta.HasValue) return new DateTime(a, fechaVenta.Value.Month, 1);
                return new DateTime(a, 1, 1);
            }
            return fechaVenta.HasValue ? (DateTime?)RenovacionesReglas.Mes(fechaVenta.Value) : null;
        }

        internal static int? ValidarRecurrenciaGrupo1EnTransaccion(Datos.DB_9AE444_facturacionAvEntities db,
            int clienteId, int servicioId, string anio, string mes, DateTime fechaVenta, int? renovacionIdExplicita)
        {
            if (servicioId != OrdenesDevolucionesService.ServicioIvaTerceraEdadId) return null;
            if (OrdenesDevolucionesService.ObtenerGrupoTerceraEdad(clienteId) != 1) return null;
            if (!Disponible()) return null;

            DateTime mesActual = RenovacionesReglas.Mes(DateTime.Today);
            var seriesActivas = db.Database.SqlQuery<SerieGrupo1Row>(@"
                SELECT E.Id AS SerieId, E.ServicioId, S.descripcion AS Servicio,
                       E.Periodicidad AS PeriodicidadId, ISNULL(P.descripcion, '') AS Periodicidad,
                       E.FechaInicio, E.Activa, E.VentaOriginalId, ISNULL(VO.proceso, '') AS ProcesoOriginal,
                       Ult.Periodo AS UltimoPeriodoRenovado, Ult.VentaNuevaId AS UltimaVentaRenovadaId,
                       ISNULL(Ult.Proceso, '') AS UltimoProcesoRenovado
                FROM dbo.SC_RenovacionSerie E WITH (UPDLOCK, HOLDLOCK)
                JOIN dbo.GTSERVICIOS S ON S.idServicio = E.ServicioId
                LEFT JOIN dbo.GTIVAPERIODICIDAD P ON P.idPeriodicidad = E.Periodicidad
                LEFT JOIN dbo.GTCLIENTESSERVICIOS VO ON VO.sec = E.VentaOriginalId
                OUTER APPLY (
                    SELECT TOP (1) R.Periodo, R.VentaNuevaId, VH.proceso AS Proceso
                    FROM dbo.SC_Renovacion R WITH (UPDLOCK, HOLDLOCK)
                    LEFT JOIN dbo.GTCLIENTESSERVICIOS VH ON VH.sec = R.VentaNuevaId
                    WHERE R.SerieId = E.Id AND R.Estado = 'RENOVADA'
                      AND (VH.sec IS NULL OR (ISNULL(VH.estado,'') <> 'ELIMINADO' AND ISNULL(VH.estadoEliminado,'NO') <> 'SI'))
                    ORDER BY R.Periodo DESC, R.Id DESC
                ) Ult
                WHERE E.ClienteId = @cliente AND E.ServicioId = 61 AND E.Activa = 1
                ORDER BY E.Id DESC",
                new SqlParameter("@cliente", clienteId)).ToList();

            if (seriesActivas.Count == 0)
            {
                var resumenLegacy = ConsultarRecurrenciaGrupo1(clienteId, DateTime.Today);
                if (!resumenLegacy.PermiteProcesar)
                    throw new InvalidOperationException(resumenLegacy.MensajeBloqueo);
                return null;
            }

            var serie = seriesActivas[0];
            var pendientes = db.Database.SqlQuery<RenovacionPendienteRow>(@"
                SELECT Id, SerieId, Periodo, Estado, VentaNuevaId
                FROM dbo.SC_Renovacion WITH (UPDLOCK, HOLDLOCK)
                WHERE SerieId = @serie AND Estado IN ('PENDIENTE','CONFIRMADA') AND VentaNuevaId IS NULL
                ORDER BY Periodo ASC, Id ASC",
                new SqlParameter("@serie", serie.SerieId)).ToList();

            int meses = RenovacionesReglas.Meses(serie.PeriodicidadId);
            DateTime basePeriodo = serie.UltimoPeriodoRenovado ?? RenovacionesReglas.Mes(serie.FechaInicio);
            DateTime? proximoHabilitado = meses > 0 ? (DateTime?)basePeriodo.AddMonths(meses) : null;

            if (!renovacionIdExplicita.HasValue && pendientes.Count == 0 && proximoHabilitado.HasValue && proximoHabilitado.Value > mesActual)
            {
                throw new InvalidOperationException("Todavía no corresponde una nueva atención para Tercera Edad Grupo 1 ("
                    + (string.IsNullOrWhiteSpace(serie.Periodicidad) ? AspxMvc.Clases.PeriodicidadComercialServicio.Nombre(serie.PeriodicidadId) : serie.Periodicidad)
                    + "). Último período atendido: " + basePeriodo.ToString("MM/yyyy")
                    + ". Próximo período habilitado: " + proximoHabilitado.Value.ToString("MM/yyyy") + ".");
            }

            if (renovacionIdExplicita.HasValue) return renovacionIdExplicita;

            DateTime? periodoSolicitado = ResolverPeriodoVenta(anio, mes, fechaVenta);
            if (periodoSolicitado.HasValue)
            {
                int yaRenovado = db.Database.SqlQuery<int>(@"
                    SELECT COUNT(*) FROM dbo.SC_Renovacion WITH (UPDLOCK, HOLDLOCK)
                    WHERE SerieId = @serie AND Estado = 'RENOVADA'
                      AND (Periodo = @periodo OR (@anual = 1 AND YEAR(Periodo) = @anio))",
                    new SqlParameter("@serie", serie.SerieId),
                    new SqlParameter("@periodo", periodoSolicitado.Value),
                    new SqlParameter("@anual", serie.PeriodicidadId == 7 ? 1 : 0),
                    new SqlParameter("@anio", periodoSolicitado.Value.Year)).Single();
                if (yaRenovado > 0)
                    throw new InvalidOperationException("El período " + periodoSolicitado.Value.ToString("MM/yyyy") + " ya fue renovado/procesado para esta recurrencia.");

                var coincidente = pendientes.FirstOrDefault(p => p.Periodo == periodoSolicitado.Value)
                    ?? (serie.PeriodicidadId == 7 ? pendientes.FirstOrDefault(p => p.Periodo.Year == periodoSolicitado.Value.Year) : null);
                if (coincidente != null) return coincidente.Id;
            }

            return pendientes.Count > 0 ? (int?)pendientes[0].Id : null;
        }

        internal static void VincularVentaManualGrupo1(int ventaId, int renovacionId, int usuario, int periodicidad)
        {
            if (ventaId <= 0 || renovacionId <= 0) return;
            using (var db = new Datos.DB_9AE444_facturacionAvEntities())
            using (var tx = db.Database.BeginTransaction(IsolationLevel.Serializable))
            {
                int ordenExiste = db.Database.SqlQuery<int>(
                    "SELECT COUNT(*) FROM dbo.GTORDENESDEVOLUCIONES WITH (UPDLOCK, HOLDLOCK) WHERE VentaId = @venta",
                    new SqlParameter("@venta", ventaId)).Single();
                if (ordenExiste == 0)
                    throw new InvalidOperationException("No se encontró la orden generada para vincular la renovación.");

                var fila = db.Database.SqlQuery<RenovacionPendiente>(Consulta() + " WHERE R.Id = @id",
                    new SqlParameter("@id", renovacionId)).SingleOrDefault();
                if (fila == null || fila.VentaNuevaId.HasValue || fila.Estado == "RENOVADA")
                    throw new InvalidOperationException("La renovación #" + renovacionId + " ya fue procesada por otro movimiento.");

                db.Database.ExecuteSqlCommand(@"
                    UPDATE dbo.SC_Renovacion WITH (UPDLOCK, HOLDLOCK)
                    SET Estado = 'CONFIRMADA', Aceptada = 1, RevisadoPor = COALESCE(RevisadoPor, @usuario),
                        FechaRevision = COALESCE(FechaRevision, SYSUTCDATETIME()),
                        ConfirmadoPor = @usuario, FechaConfirmacion = SYSUTCDATETIME(),
                        AccionVenta = 'PROCESAR'
                    WHERE Id = @id AND VentaNuevaId IS NULL AND Estado IN ('PENDIENTE','CONFIRMADA');",
                    new SqlParameter("@usuario", usuario), new SqlParameter("@id", renovacionId));

                Historial(db, fila.Id, usuario, "CONFIRMADA", "Confirmada automáticamente desde Venta Devoluciones (Grupo 1).");
                db.Database.ExecuteSqlCommand(
                    "UPDATE dbo.SC_Renovacion SET Estado='RENOVADA',VentaNuevaId=@venta,Version=Version+1 WHERE Id=@id AND VentaNuevaId IS NULL",
                    new SqlParameter("@venta", ventaId), new SqlParameter("@id", fila.Id));
                Historial(db, fila.Id, usuario, "RENOVADA", "Nueva venta #" + ventaId + "; venta original #" + fila.VentaOriginalId);
                db.Database.ExecuteSqlCommand(
                    "UPDATE dbo.SC_RenovacionSeleccion SET Seleccionada=0,FechaModificacion=SYSUTCDATETIME() WHERE RenovacionId=@id",
                    new SqlParameter("@id", fila.Id));
                if (periodicidad > 0 && periodicidad != fila.PeriodicidadId && RenovacionesReglas.Meses(periodicidad) > 0)
                    ReprogramarCalendario(db, fila, usuario, periodicidad);
                tx.Commit();
            }
        }
    }
}
