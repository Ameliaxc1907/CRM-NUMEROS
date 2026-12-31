using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Linq;
using System.Web;

namespace AspxMvc.GestionTributaria
{
    public sealed class RenovacionPendiente
    {
        public int Id { get; set; }
        public int SerieId { get; set; }
        public int VentaOriginalId { get; set; }
        public int VentaPlantillaId { get; set; }
        public DateTime MesPlantilla { get; set; }
        public int ClienteId { get; set; }
        public int ServicioId { get; set; }
        public int PeriodicidadId { get; set; }
        public string Cliente { get; set; }
        public string Proceso { get; set; }
        public string Servicio { get; set; }
        public string Periodicidad { get; set; }
        public DateTime FechaInicio { get; set; }
        public DateTime Periodo { get; set; }
        public DateTime? ProximaRenovacion { get; set; }
        public string Responsable { get; set; }
        public string Estado { get; set; }
        public bool Activa { get; set; }
        public bool Aceptada { get; set; }
        public string Borrador { get; set; }
        public bool TieneBorrador { get; set; }
        public string AccionVenta { get; set; }
        public int Version { get; set; }
        public int? VentaNuevaId { get; set; }
        public string Categoria { get; set; }
        public bool EsClienteAntiguoTerceraEdad { get; set; }
        public bool Devolucion { get { return OrdenesDevolucionesService.EsServicioDevolucionId(ServicioId); } }
        public bool Elegible { get { return Activa && Estado == "CONFIRMADA" && Aceptada && TieneBorrador && !VentaNuevaId.HasValue; } }
        public string EstadoVisible { get { return Estado == "INACTIVA" || !Activa ? "INACTIVO" : Estado == "CONFIRMADA" ? "GESTIONADO" : Estado == "PENDIENTE" && TieneBorrador ? "BORRADOR" : Estado; } }
        public int ResponsableId { get; set; }
        public string MotivoNoProcesable { get { return !Activa || Estado == "INACTIVA" ? "Renovación inactiva." : VentaNuevaId.HasValue || Estado == "RENOVADA" ? "La venta ya fue generada." : !TieneBorrador ? "Falta guardar el formulario del servicio." : !Aceptada ? "Falta la aceptación del cliente." : Estado != "CONFIRMADA" ? "Falta completar la revisión." : null; } }
        public string RutaEditar { get { return RenovacionesReglas.RutaVenta(Id, Devolucion); } }
    }

    internal static partial class RenovacionesService
    {
        private const string CategoriaSql = @"CASE
            WHEN S.descripcion COLLATE Latin1_General_CI_AI IN ('DECLARACION IVA','DECLARACIONES DE IVA','DECLARACION DE IVA') THEN 'IVA'
            WHEN S.descripcion COLLATE Latin1_General_CI_AI IN ('DECLARACION RENTA','DECLARACION DE RENTA') THEN 'RENTA'
            WHEN S.descripcion COLLATE Latin1_General_CI_AI IN ('NOMINA','ELABORACION DE NOMINA') OR S.descripcion COLLATE Latin1_General_CI_AI LIKE 'NOMINA %' THEN 'NOMINA'
            WHEN S.descripcion COLLATE Latin1_General_CI_AI IN ('DEVOLUCION IVA TERCERA EDAD','DEVOLUCION DE IVA TERCERA EDAD') THEN 'IVA_TERCERA_EDAD'
            WHEN S.descripcion COLLATE Latin1_General_CI_AI IN ('DEVOLUCION IVA DISCAPACITADOS','DEVOLUCION IVA DISCAPACIDAD','DEVOLUCION DE IVA DISCAPACIDAD') THEN 'IVA_DISCAPACIDAD'
            ELSE 'GENERAL' END";

        internal static bool ModuloPermitido(HttpContext contexto)
        {
            return contexto != null && contexto.Session != null && contexto.Session["userName"] != null
                && string.Equals(Convert.ToString(contexto.Session["modulo"]), "EXPERTICIA", StringComparison.OrdinalIgnoreCase);
        }

        internal static bool Disponible()
        {
            var contexto = HttpContext.Current;
            const string clave = "SC_Renovaciones.Disponible";
            if (contexto != null && contexto.Items[clave] is bool) return (bool)contexto.Items[clave];
            using (var db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                bool disponible = db.Database.SqlQuery<int>(@"SELECT CASE WHEN OBJECT_ID('dbo.SC_Renovacion','U') IS NOT NULL
                    AND OBJECT_ID('dbo.SC_RenovacionSerie','U') IS NOT NULL
                    AND OBJECT_ID('dbo.SC_RenovacionHistorial','U') IS NOT NULL
                    AND OBJECT_ID('dbo.SC_RenovacionControl','U') IS NOT NULL THEN 1 ELSE 0 END").Single() == 1;
                if (contexto != null) contexto.Items[clave] = disponible;
                return disponible;
            }
        }

        internal static bool Permitido(int usuario, string categoria)
        {
            var contexto = HttpContext.Current;
            string clave = "SC_Renovaciones.Permiso|" + usuario + "|" + categoria;
            if (contexto != null && contexto.Items[clave] is bool) return (bool)contexto.Items[clave];
            using (var db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                bool permitido = Permitido(db, usuario, categoria);
                if (contexto != null) contexto.Items[clave] = permitido;
                return permitido;
            }
        }

        private static bool Permitido(Datos.DB_9AE444_facturacionAvEntities db, int usuario, string categoria)
        {
            bool vista = categoria == "CONSULTAR" || categoria == "GESTIONAR";
            string ruta = "gestiontributaria/renovaciones.aspx?" + (vista ? "vista=" : "categoria=") + categoria;
            return db.Database.SqlQuery<int>(@"SELECT COUNT(*) FROM dbo.Usuario U
                WHERE U.usu_secuencial=@usuario AND U.usu_estado='A' AND EXISTS (
                    SELECT 1 FROM dbo.MENU M WHERE (M.tipo='EXPERTICIA' OR (@vista=0 AND M.tipo='RENOLD'))
                    AND LOWER(REPLACE(LTRIM(RTRIM(M.url)),'~/',''))=LOWER(@ruta)
                    AND (U.tipoUsuario=1
                     OR (EXISTS(SELECT 1 FROM dbo.MENUACCESO A WHERE A.mac_idUser=U.usu_secuencial)
                         AND EXISTS(SELECT 1 FROM dbo.MENUACCESO A WHERE A.mac_idUser=U.usu_secuencial AND A.mac_idmenu=M.id))
                     OR (NOT EXISTS(SELECT 1 FROM dbo.MENUACCESO A WHERE A.mac_idUser=U.usu_secuencial)
                         AND EXISTS(SELECT 1 FROM dbo.PERFILES P WHERE P.idPerfil=U.tipoUsuario AND P.idMenu=M.id))))",
                new SqlParameter("@usuario", usuario), new SqlParameter("@ruta", ruta), new SqlParameter("@vista", vista)).Single() > 0;
        }

        // Detección por ciclo: genera únicamente el siguiente período pendiente por serie activa cuando corresponde.
        // FechaVenta es la fecha inicial persistida en la venta, sin sustituirla por fechaRegistro/hoy.
        internal static void Sincronizar(int usuario, DateTime hoy)
        {
            if (!new[] { "GENERAL", "IVA", "RENTA", "NOMINA", "IVA_TERCERA_EDAD", "IVA_DISCAPACIDAD" }.Any(c => Permitido(usuario, c))) return;
            DateTime mes = RenovacionesReglas.Mes(hoy);
            using (var db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                db.Database.CommandTimeout = 120;
                DateTime? ultimo = db.Database.SqlQuery<DateTime?>("SELECT UltimoMes FROM dbo.SC_RenovacionControl WHERE Id=1").SingleOrDefault();
                if (ultimo >= mes) return;

                using (var tx = db.Database.BeginTransaction(IsolationLevel.Serializable))
                {
                    ultimo = db.Database.SqlQuery<DateTime?>(
                        "SELECT UltimoMes FROM dbo.SC_RenovacionControl WITH(UPDLOCK,HOLDLOCK) WHERE Id=1").Single();
                    if (ultimo >= mes) { tx.Commit(); return; }
                    db.Database.ExecuteSqlCommand(@";WITH NuevasSeries AS (
                        SELECT V.sec, V.idCliente, V.idServicio, V.periodicidad, CONVERT(date, V.FechaVenta) AS FechaInicio,
                               ROW_NUMBER() OVER (PARTITION BY V.idCliente, V.idServicio ORDER BY CONVERT(date, V.FechaVenta) DESC, V.sec DESC) AS rn
                        FROM dbo.GTCLIENTESSERVICIOS V JOIN dbo.CLIENTES C ON C.codCliente = V.idCliente
                        WHERE V.periodicidad IN (1,2,6,7) AND V.FechaVenta IS NOT NULL AND V.FechaVenta <= @mes
                          AND C.estado = 'A' AND ISNULL(V.estado,'') NOT IN ('COTIZACION','ELIMINADO','INCOMPLETA')
                          AND ISNULL(V.estadoEliminado,'NO') <> 'SI'
                          AND NOT EXISTS (SELECT 1 FROM dbo.SC_Renovacion R WHERE R.VentaNuevaId = V.sec)
                          AND NOT EXISTS (SELECT 1 FROM dbo.SC_RenovacionSerie E WHERE E.VentaOriginalId = V.sec)
                          AND NOT EXISTS (SELECT 1 FROM dbo.SC_RenovacionSerie EA WHERE EA.ClienteId = V.idCliente AND EA.ServicioId = V.idServicio AND EA.Activa = 1)
                    )
                    INSERT dbo.SC_RenovacionSerie(VentaOriginalId, ClienteId, ServicioId, Periodicidad, FechaInicio)
                    SELECT sec, idCliente, idServicio, periodicidad, FechaInicio
                    FROM NuevasSeries
                    WHERE rn = 1;",
                        new SqlParameter("@mes", mes.AddMonths(1).AddDays(-1)));
                    db.Database.ExecuteSqlCommand(@"
                        DECLARE @PendientesCiclo TABLE (Id int NOT NULL, ClienteId int NOT NULL, ServicioId int NOT NULL, Periodo date NOT NULL);
                        ;WITH BaseCiclo AS (
                            SELECT E.Id, E.ClienteId, E.ServicioId,
                                   CASE E.Periodicidad WHEN 1 THEN 1 WHEN 2 THEN 3 WHEN 6 THEN 6 WHEN 7 THEN 12 ELSE 0 END AS Intervalo,
                                   COALESCE(Completada.Periodo, DATEFROMPARTS(YEAR(E.FechaInicio), MONTH(E.FechaInicio), 1)) AS FechaBase
                            FROM dbo.SC_RenovacionSerie E
                            JOIN dbo.CLIENTES C ON C.codCliente = E.ClienteId
                            OUTER APPLY (
                                SELECT MAX(R.Periodo) AS Periodo
                                FROM dbo.SC_Renovacion R
                                WHERE R.SerieId = E.Id AND R.Estado = 'RENOVADA'
                            ) Completada
                            WHERE E.Activa = 1
                              AND C.estado = 'A'
                              AND E.Periodicidad IN (1, 2, 6, 7)
                              AND NOT EXISTS (
                                  SELECT 1
                                  FROM dbo.SC_Renovacion RAbierta
                                  JOIN dbo.SC_RenovacionSerie EAbierta ON EAbierta.Id = RAbierta.SerieId
                                  WHERE EAbierta.ClienteId = E.ClienteId
                                    AND EAbierta.ServicioId = E.ServicioId
                                    AND RAbierta.Estado IN ('PENDIENTE', 'CONFIRMADA')
                                    AND RAbierta.VentaNuevaId IS NULL
                                    AND (
                                        RAbierta.Periodo >= @mes
                                        OR RAbierta.Estado = 'CONFIRMADA'
                                        OR RAbierta.Aceptada = 1
                                        OR RAbierta.ConfirmadoPor IS NOT NULL
                                        OR NULLIF(RAbierta.Borrador, '') IS NOT NULL
                                    )
                              )
                        )
                        INSERT INTO @PendientesCiclo (Id, ClienteId, ServicioId, Periodo)
                        SELECT B.Id, B.ClienteId, B.ServicioId,
                               CASE
                                   WHEN DATEDIFF(month, B.FechaBase, @mes) < B.Intervalo
                                       THEN DATEADD(month, B.Intervalo, B.FechaBase)
                                   WHEN DATEDIFF(month, B.FechaBase, @mes) % B.Intervalo = 0
                                       THEN @mes
                                   ELSE DATEADD(month, ((DATEDIFF(month, B.FechaBase, @mes) / B.Intervalo) + 1) * B.Intervalo, B.FechaBase)
                               END AS Periodo
                        FROM BaseCiclo B
                        WHERE B.Intervalo > 0;

                        -- Reactivar únicamente el período vigente si fue depurado por acumulación (nunca períodos pasados ni inactivados manualmente)
                        DECLARE @Reactivados TABLE (Id int NOT NULL, SerieId int NOT NULL);
                        UPDATE R
                           SET R.EstadoAnterior = R.Estado,
                               R.Estado = 'PENDIENTE',
                               R.Version = R.Version + 1
                        OUTPUT INSERTED.Id, INSERTED.SerieId INTO @Reactivados (Id, SerieId)
                        FROM dbo.SC_Renovacion R
                        INNER JOIN @PendientesCiclo P ON P.Id = R.SerieId AND P.Periodo = R.Periodo
                        OUTER APPLY (
                            SELECT TOP (1) H.Accion
                            FROM dbo.SC_RenovacionHistorial H
                            WHERE H.RenovacionId = R.Id
                            ORDER BY H.Id DESC
                        ) Ultima
                        WHERE P.Periodo = @mes
                          AND R.Estado = 'INACTIVA'
                          AND R.VentaNuevaId IS NULL
                          AND R.Aceptada = 0
                          AND R.ConfirmadoPor IS NULL
                          AND NULLIF(R.Borrador, '') IS NULL
                          AND Ultima.Accion = 'DEPURACION_ACUMULADA'
                          AND NOT EXISTS (
                              SELECT 1
                              FROM dbo.SC_Renovacion R2
                              JOIN dbo.SC_RenovacionSerie E2 ON E2.Id = R2.SerieId
                              WHERE E2.ClienteId = P.ClienteId AND E2.ServicioId = P.ServicioId
                                AND R2.Periodo = P.Periodo AND R2.Estado IN ('PENDIENTE', 'CONFIRMADA', 'RENOVADA')
                          );

                        INSERT dbo.SC_RenovacionHistorial (RenovacionId, UsuarioId, Accion, Detalle, SerieId, EstadoAnterior, EstadoNuevo)
                        SELECT Id, @usuario, 'REACTIVACION', N'Período vigente reactivado al corresponder en el calendario.', SerieId, 'INACTIVA', 'PENDIENTE'
                        FROM @Reactivados;

                        INSERT dbo.SC_Renovacion(SerieId, Periodo)
                        SELECT P.Id, P.Periodo
                        FROM @PendientesCiclo P
                        WHERE P.Periodo = @mes
                          AND NOT EXISTS (
                              SELECT 1
                              FROM dbo.SC_Renovacion R
                              WHERE R.SerieId = P.Id AND R.Periodo = P.Periodo
                          )
                          AND NOT EXISTS (
                              SELECT 1
                              FROM dbo.SC_Renovacion R2
                              JOIN dbo.SC_RenovacionSerie E2 ON E2.Id = R2.SerieId
                              WHERE E2.ClienteId = P.ClienteId AND E2.ServicioId = P.ServicioId
                                AND R2.Periodo = P.Periodo AND R2.Estado IN ('PENDIENTE', 'CONFIRMADA', 'RENOVADA')
                          );
                        UPDATE dbo.SC_RenovacionControl SET UltimoMes=@mes WHERE Id=1;",
                        new SqlParameter("@mes", mes), new SqlParameter("@usuario", usuario));
                    tx.Commit();
                }
            }
        }

        private static string Consulta(bool incluirBorrador = true)
        {
            return @"SELECT R.Id,R.SerieId,E.VentaOriginalId,COALESCE(Anterior.VentaNuevaId,E.VentaOriginalId) AS VentaPlantillaId,
                COALESCE(Anterior.Periodo,DATEFROMPARTS(YEAR(E.FechaInicio),MONTH(E.FechaInicio),1)) AS MesPlantilla,
                E.ClienteId,E.ServicioId,COALESCE(Renovada.periodicidad,E.Periodicidad) AS PeriodicidadId,
                C.nombreRazonSocial AS Cliente,V.proceso AS Proceso,S.descripcion AS Servicio,P.descripcion AS Periodicidad,
                E.FechaInicio,R.Periodo,CASE WHEN COALESCE(Renovada.periodicidad,E.Periodicidad) IN(1,2,6,7)
                    THEN DATEADD(month,CASE COALESCE(Renovada.periodicidad,E.Periodicidad) WHEN 1 THEN 1 WHEN 2 THEN 3 WHEN 6 THEN 6 ELSE 12 END,R.Periodo) END AS ProximaRenovacion,
                ISNULL(U.usu_nombre,'Sin responsable') AS Responsable,ISNULL(U.usu_secuencial,0) AS ResponsableId,R.Estado,E.Activa,R.Aceptada,"
                + (incluirBorrador ? "R.Borrador" : "CAST(NULL AS nvarchar(max))") + @" AS Borrador,R.AccionVenta,R.Version,R.VentaNuevaId,
                CONVERT(bit,CASE WHEN NULLIF(R.Borrador,'') IS NULL THEN 0 ELSE 1 END) AS TieneBorrador,
                CONVERT(bit,CASE WHEN E.ServicioId=61 AND EXISTS(SELECT 1 FROM dbo.GTCLIENTEGRUPOTERCERAEDAD GT WHERE GT.ClienteId=E.ClienteId AND GT.Grupo=1) THEN 1 ELSE 0 END) AS EsClienteAntiguoTerceraEdad,
                " + CategoriaSql + @" AS Categoria FROM dbo.SC_Renovacion R
                JOIN dbo.SC_RenovacionSerie E ON E.Id=R.SerieId
                JOIN dbo.GTCLIENTESSERVICIOS V ON V.sec=E.VentaOriginalId
                LEFT JOIN dbo.GTCLIENTESSERVICIOS Renovada ON Renovada.sec=R.VentaNuevaId
                JOIN dbo.CLIENTES C ON C.codCliente=E.ClienteId JOIN dbo.GTSERVICIOS S ON S.idServicio=E.ServicioId
                LEFT JOIN dbo.GTIVAPERIODICIDAD P ON P.idPeriodicidad=COALESCE(Renovada.periodicidad,E.Periodicidad)
                LEFT JOIN dbo.Usuario U ON U.usu_secuencial=COALESCE(V.asignacionUsuario,V.idUser)
                OUTER APPLY(SELECT TOP(1) H.VentaNuevaId,H.Periodo FROM dbo.SC_Renovacion H
                    JOIN dbo.GTCLIENTESSERVICIOS VH ON VH.sec=H.VentaNuevaId
                    WHERE H.SerieId=E.Id AND H.Periodo<R.Periodo AND H.Estado='RENOVADA'
                     AND ISNULL(VH.estado,'')<>'ELIMINADO' AND ISNULL(VH.estadoEliminado,'NO')<>'SI'
                    ORDER BY H.Periodo DESC) Anterior ";
        }

        internal static List<RenovacionPendiente> Consultar(int usuario, string categoria, string cliente, int servicio, DateTime? mes, int periodicidad, string estado)
        {
            if (!Permitido(usuario, categoria)) throw new InvalidOperationException("No tiene acceso a esta bandeja de renovaciones.");
            using (var db = new Datos.DB_9AE444_facturacionAvEntities())
                return db.Database.SqlQuery<RenovacionPendiente>(Consulta(false) + @" WHERE " + CategoriaSql + @"=@categoria
                    AND (@cliente='' OR C.nombreRazonSocial COLLATE Latin1_General_CI_AI LIKE @cliente OR V.proceso COLLATE Latin1_General_CI_AI LIKE @cliente)
                    AND (@servicio=0 OR E.ServicioId=@servicio) AND (@mes IS NULL OR R.Periodo=@mes)
                    AND (@periodicidad=0 OR COALESCE(Renovada.periodicidad,E.Periodicidad)=@periodicidad) AND (@estado='' OR R.Estado=@estado)
                    ORDER BY R.Periodo,C.nombreRazonSocial,R.Id",
                    new SqlParameter("@categoria", categoria), new SqlParameter("@cliente", string.IsNullOrWhiteSpace(cliente) ? "" : "%" + cliente.Trim() + "%"),
                    new SqlParameter("@servicio", servicio), new SqlParameter("@mes", (object)mes ?? DBNull.Value),
                    new SqlParameter("@periodicidad", periodicidad), new SqlParameter("@estado", estado ?? "")).ToList();
        }

        internal static RenovacionPendiente Obtener(int id, int usuario)
        {
            using (var db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                var fila = db.Database.SqlQuery<RenovacionPendiente>(Consulta() + " WHERE R.Id=@id", new SqlParameter("@id", id)).SingleOrDefault();
                if (fila == null || !Permitido(db, usuario, fila.Categoria)) throw new InvalidOperationException("Renovación no disponible o sin permiso.");
                return fila;
            }
        }

        internal static RenovacionPendiente PrimeraAlerta(int usuario, out int cantidad)
        {
            cantidad = 0;
            var categorias = new[] { "GENERAL", "IVA", "RENTA", "NOMINA", "IVA_TERCERA_EDAD", "IVA_DISCAPACIDAD" }.Where(c => Permitido(usuario, c)).ToList();
            if (categorias.Count == 0) return null;
            using (var db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                // Los valores pertenecen a la lista cerrada anterior, nunca a la petición.
                string filtro = " WHERE E.Activa=1 AND R.Estado IN('PENDIENTE','CONFIRMADA') AND " + CategoriaSql
                    + " IN ('" + string.Join("','", categorias) + "')";
                cantidad = db.Database.SqlQuery<int>(@"SELECT COUNT(*) FROM dbo.SC_Renovacion R
                    JOIN dbo.SC_RenovacionSerie E ON E.Id=R.SerieId JOIN dbo.GTSERVICIOS S ON S.idServicio=E.ServicioId" + filtro).Single();
                return cantidad == 0 ? null : db.Database.SqlQuery<RenovacionPendiente>(Consulta(false).Replace("SELECT R.Id", "SELECT TOP(1) R.Id")
                    + filtro + " ORDER BY R.Periodo,R.Id").SingleOrDefault();
            }
        }

        internal static void Historial(Datos.DB_9AE444_facturacionAvEntities db, int id, int usuario, string accion, string detalle)
        {
            db.Database.ExecuteSqlCommand(@"INSERT dbo.SC_RenovacionHistorial(RenovacionId,UsuarioId,Accion,Detalle)
                VALUES(@id,@usuario,@accion,@detalle)", new SqlParameter("@id", id), new SqlParameter("@usuario", usuario),
                new SqlParameter("@accion", accion), new SqlParameter("@detalle", (object)detalle ?? DBNull.Value));
            int cliente = db.Database.SqlQuery<int>(@"SELECT E.ClienteId FROM dbo.SC_Renovacion R
                INNER JOIN dbo.SC_RenovacionSerie E ON E.Id=R.SerieId WHERE R.Id=@id", new SqlParameter("@id", id)).FirstOrDefault();
            Cliente360ActividadService.Registrar(db, cliente, usuario, "Renovación: " + accion, "Renovación #" + id + ".");
        }

        internal static void GuardarBorrador(RenovacionPendiente fila, int usuario, string json, bool aceptada, string accion)
        {
            using (var db = new Datos.DB_9AE444_facturacionAvEntities())
            using (var tx = db.Database.BeginTransaction(IsolationLevel.Serializable))
            {
                Bloquear(db, fila, usuario);
                db.Database.ExecuteSqlCommand(@"UPDATE dbo.SC_Renovacion SET Borrador=@json,Aceptada=@aceptada,
                    RevisadoPor=@usuario,FechaRevision=SYSUTCDATETIME(),AccionVenta=@accion,Version=Version+1,
                    Estado=CASE WHEN @aceptada=1 THEN 'CONFIRMADA' ELSE 'PENDIENTE' END,
                    ConfirmadoPor=CASE WHEN @aceptada=1 THEN @usuario ELSE NULL END,
                    FechaConfirmacion=CASE WHEN @aceptada=1 THEN SYSUTCDATETIME() ELSE NULL END WHERE Id=@id",
                    new SqlParameter("@json", json), new SqlParameter("@aceptada", aceptada), new SqlParameter("@usuario", usuario),
                    new SqlParameter("@accion", accion), new SqlParameter("@id", fila.Id));
                Historial(db, fila.Id, usuario, "EDICION", json);
                if (aceptada) Historial(db, fila.Id, usuario, "CONFIRMADA", "Datos revisados y aceptación del cliente registrada; venta pendiente de generación.");
                tx.Commit();
            }
        }

        // El bloqueo dura hasta el commit del guardado NORMAL de la venta.
        internal static void Bloquear(Datos.DB_9AE444_facturacionAvEntities db, RenovacionPendiente fila, int usuario, int? periodicidad = null)
        {
            ExigirGestion(usuario);
            if (!Permitido(db, usuario, fila.Categoria)) throw new InvalidOperationException("Sin permiso para confirmar esta renovación.");
            // La sincronización toma este bloqueo antes del de la serie; se conserva ese orden al reprogramar.
            if (periodicidad.HasValue && periodicidad.Value != fila.PeriodicidadId)
                db.Database.SqlQuery<int>("SELECT Id FROM dbo.SC_RenovacionControl WITH(UPDLOCK,HOLDLOCK) WHERE Id=1").Single();
            var activa = db.Database.SqlQuery<bool>("SELECT Activa FROM dbo.SC_RenovacionSerie WITH(UPDLOCK,HOLDLOCK) WHERE Id=@id",
                new SqlParameter("@id", fila.SerieId)).Single();
            int disponible = db.Database.SqlQuery<int>(@"SELECT COUNT(*) FROM dbo.SC_Renovacion WITH(UPDLOCK,HOLDLOCK)
                WHERE Id=@id AND Version=@version AND Estado IN('PENDIENTE','CONFIRMADA') AND VentaNuevaId IS NULL",
                new SqlParameter("@id", fila.Id), new SqlParameter("@version", fila.Version)).Single();
            if (!activa || disponible != 1) throw new InvalidOperationException("La renovación cambió, está inactiva o ya fue gestionada. Actualice la bandeja.");
            if (periodicidad.HasValue && db.Database.SqlQuery<int>(@"SELECT COUNT(*) FROM dbo.SC_RenovacionSeleccion WITH(UPDLOCK,HOLDLOCK)
                WHERE UsuarioId=@usuario AND RenovacionId=@id AND Seleccionada=1", new SqlParameter("@usuario", usuario), new SqlParameter("@id", fila.Id)).Single() != 1)
                throw new InvalidOperationException("La renovación ya no está seleccionada para gestionar.");
        }

        internal static void VincularVenta(Datos.DB_9AE444_facturacionAvEntities db, RenovacionPendiente fila, int usuario, int venta, int periodicidad)
        {
            db.Database.ExecuteSqlCommand(@"UPDATE dbo.SC_Renovacion SET Estado='CONFIRMADA',Aceptada=1,
                ConfirmadoPor=@usuario,FechaConfirmacion=SYSUTCDATETIME() WHERE Id=@id",
                new SqlParameter("@usuario", usuario), new SqlParameter("@id", fila.Id));
            Historial(db, fila.Id, usuario, "CONFIRMADA", "Aceptación y revisión confirmadas.");
            db.Database.ExecuteSqlCommand(@"UPDATE dbo.SC_Renovacion SET Estado='RENOVADA',VentaNuevaId=@venta,Version=Version+1 WHERE Id=@id",
                new SqlParameter("@venta", venta), new SqlParameter("@id", fila.Id));
            Historial(db, fila.Id, usuario, "RENOVADA", "Nueva venta #" + venta + "; venta original #" + fila.VentaOriginalId);
            db.Database.ExecuteSqlCommand(@"UPDATE dbo.SC_RenovacionSeleccion SET Seleccionada=0,FechaModificacion=SYSUTCDATETIME()
                WHERE UsuarioId=@usuario AND RenovacionId=@id", new SqlParameter("@usuario", usuario), new SqlParameter("@id", fila.Id));
            if (periodicidad != fila.PeriodicidadId) ReprogramarCalendario(db, fila, usuario, periodicidad);
        }

        private static void ReprogramarCalendario(Datos.DB_9AE444_facturacionAvEntities db, RenovacionPendiente fila, int usuario, int periodicidad)
        {
            int meses = RenovacionesReglas.Meses(periodicidad);
            if (meses == 0 && periodicidad != 4) throw new InvalidOperationException("Periodicidad no válida para reprogramar renovaciones.");
            string detalle = "Periodicidad futura: " + AspxMvc.Clases.PeriodicidadComercialServicio.Nombre(periodicidad)
                + ". Calendario contado desde el último período renovado; borradores e historial conservados.";
            db.Database.ExecuteSqlCommand(@"DECLARE @desde date=(SELECT MAX(Periodo) FROM dbo.SC_Renovacion
                    WHERE SerieId=@serie AND Estado='RENOVADA');
                DECLARE @afectados TABLE(Id int NOT NULL);
                UPDATE dbo.SC_RenovacionSerie SET Periodicidad=CASE WHEN @meses>0 THEN @periodicidad ELSE Periodicidad END,
                    Activa=CASE WHEN @meses>0 THEN 1 ELSE 0 END WHERE Id=@serie;
                UPDATE R SET EstadoAnterior=R.Estado,
                    Estado=CASE WHEN @meses>0 AND DATEDIFF(month,@desde,R.Periodo)%NULLIF(@meses,0)=0 THEN 'PENDIENTE' ELSE 'INACTIVA' END,
                    Aceptada=0,ConfirmadoPor=NULL,FechaConfirmacion=NULL,Version=R.Version+1
                    OUTPUT INSERTED.Id INTO @afectados
                    FROM dbo.SC_Renovacion R
                    OUTER APPLY(SELECT TOP(1) H.Accion FROM dbo.SC_RenovacionHistorial H
                        WHERE H.RenovacionId=R.Id ORDER BY H.Id DESC) Ultima
                    WHERE R.SerieId=@serie AND R.Periodo>@desde AND R.VentaNuevaId IS NULL
                     AND (R.Estado IN('PENDIENTE','CONFIRMADA') OR (R.Estado='INACTIVA' AND Ultima.Accion='REPROGRAMACION'));
                INSERT dbo.SC_RenovacionHistorial(RenovacionId,UsuarioId,Accion,Detalle)
                    SELECT Id,@usuario,'REPROGRAMACION',@detalle FROM @afectados;
                UPDATE dbo.SC_RenovacionControl SET UltimoMes=NULL WHERE Id=1;",
                new SqlParameter("@serie", fila.SerieId), new SqlParameter("@periodicidad", periodicidad),
                new SqlParameter("@meses", meses), new SqlParameter("@usuario", usuario), new SqlParameter("@detalle", detalle));
            Historial(db, fila.Id, usuario, "PERIODICIDAD", detalle);
        }

        internal static void CambiarActividad(int id, int usuario, bool activar, bool serie)
        {
            ExigirGestion(usuario);
            var fila = Obtener(id, usuario);
            using (var db = new Datos.DB_9AE444_facturacionAvEntities())
            using (var tx = db.Database.BeginTransaction(IsolationLevel.Serializable))
            {
                if (serie) db.Database.SqlQuery<int>("SELECT Id FROM dbo.SC_RenovacionControl WITH(UPDLOCK,HOLDLOCK) WHERE Id=1").Single();
                bool activaActual = db.Database.SqlQuery<bool>("SELECT Activa FROM dbo.SC_RenovacionSerie WITH(UPDLOCK,HOLDLOCK) WHERE Id=@id",
                    new SqlParameter("@id", fila.SerieId)).Single();
                if (serie && activaActual == activar) throw new InvalidOperationException("La recurrencia ya cambió de estado. Actualice la bandeja.");
                if (serie && activar)
                {
                    int otraActiva = db.Database.SqlQuery<int>(@"SELECT COUNT(*) FROM dbo.SC_RenovacionSerie WITH(UPDLOCK,HOLDLOCK)
                        WHERE ClienteId=@cli AND ServicioId=@srv AND Activa=1 AND Id<>@id",
                        new SqlParameter("@cli", fila.ClienteId), new SqlParameter("@srv", fila.ServicioId), new SqlParameter("@id", fila.SerieId)).Single();
                    if (otraActiva > 0)
                        throw new InvalidOperationException("Ya existe otra serie activa para el mismo cliente y servicio. No se permite duplicar recurrencias.");
                }
                if (serie)
                    db.Database.ExecuteSqlCommand("UPDATE dbo.SC_RenovacionSerie SET Activa=@activa WHERE Id=@id",
                        new SqlParameter("@activa", activar), new SqlParameter("@id", fila.SerieId));
                var afectados = db.Database.SqlQuery<int>(@"SELECT Id FROM dbo.SC_Renovacion WITH(UPDLOCK,HOLDLOCK)
                    WHERE VentaNuevaId IS NULL AND ((@serie=1 AND SerieId=@serieId) OR (@serie=0 AND Id=@id))
                    AND ((@activar=1 AND Estado='INACTIVA') OR (@activar=0 AND Estado IN('PENDIENTE','CONFIRMADA')))",
                    new SqlParameter("@serie", serie), new SqlParameter("@serieId", fila.SerieId),
                    new SqlParameter("@id", id), new SqlParameter("@activar", activar)).ToList();
                if (!serie && afectados.Count == 0) throw new InvalidOperationException("La renovación ya cambió de estado. Actualice la bandeja.");
                foreach (int afectado in afectados)
                {
                    db.Database.ExecuteSqlCommand(@"UPDATE dbo.SC_Renovacion SET EstadoAnterior=Estado,Estado=@estado,Aceptada=0,Version=Version+1 WHERE Id=@id",
                        new SqlParameter("@estado", activar ? "PENDIENTE" : "INACTIVA"), new SqlParameter("@id", afectado));
                    Historial(db, afectado, usuario, activar ? "REACTIVACION" : "INACTIVACION", serie ? "Recurrencia y pendientes" : "Solo este período");
                }
                if (serie)
                {
                    Historial(db, id, usuario, activar ? "SERIE_ACTIVADA" : "SERIE_INACTIVADA", "Recurrencia futura.");
                    db.Database.ExecuteSqlCommand("UPDATE dbo.SC_RenovacionControl SET UltimoMes=NULL WHERE Id=1");
                }
                tx.Commit();
            }
        }

        internal static DataTable LeerHistorial(int id, int usuario)
        {
            var fila = Obtener(id, usuario);
            using (var db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                var lista = db.Database.SqlQuery<RegistroHistorial>(@"SELECT H.Fecha,ISNULL(U.usu_nombre,'Usuario') AS Usuario,H.Accion,
                    H.Detalle
                    FROM dbo.SC_RenovacionHistorial H LEFT JOIN dbo.Usuario U ON U.usu_secuencial=H.UsuarioId
                    WHERE H.RenovacionId IN(SELECT Id FROM dbo.SC_Renovacion WHERE SerieId=@serie)
                    ORDER BY H.Id DESC", new SqlParameter("@serie", fila.SerieId)).ToList();
                var tabla = new DataTable();
                tabla.Columns.Add("Fecha UTC", typeof(DateTime)); tabla.Columns.Add("Usuario"); tabla.Columns.Add("Acción"); tabla.Columns.Add("Detalle");
                foreach (var item in lista) tabla.Rows.Add(item.Fecha, item.Usuario, item.Accion,
                    item.Accion == "EDICION" ? "Borrador actualizado. " + ObservacionesBorrador(item.Detalle) : item.Detalle);
                return tabla;
            }
        }

        private sealed class RegistroHistorial
        {
            public RegistroHistorial() { }
            public DateTime Fecha { get; set; }
            public string Usuario { get; set; }
            public string Accion { get; set; }
            public string Detalle { get; set; }
        }
    }
}
