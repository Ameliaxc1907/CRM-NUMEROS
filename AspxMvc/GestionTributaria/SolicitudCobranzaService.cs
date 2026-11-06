using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;

namespace AspxMvc
{
    internal static class SolicitudCobranzaService
    {
        internal const string PendienteComercial = "PENDIENTE_COMERCIAL";
        internal const string EnviadaCobranza = "ENVIADA_COBRANZA";
        internal const string DevueltaComercial = "DEVUELTA_COMERCIAL";
        internal const string Aceptada = "ACEPTADA";
        private const string OrigenNotificacion = "AUTO_FLUJO";
        private static readonly string Cadena = ConfigurationManager.ConnectionStrings["DB_9AE444_facturacionAvConnectionString"].ConnectionString;

        internal static bool EsquemaDisponible()
        {
            using (SqlConnection conexion = new SqlConnection(Cadena))
            using (SqlCommand comando = new SqlCommand("SELECT CASE WHEN OBJECT_ID('dbo.ComercialSolicitudCobranza','U') IS NULL THEN 0 ELSE 1 END", conexion))
            {
                conexion.Open();
                return Convert.ToInt32(comando.ExecuteScalar()) == 1;
            }
        }

        internal static void ProcesarVencimientos()
        {
            if (!EsquemaDisponible()) return;

            using (SqlConnection conexion = new SqlConnection(Cadena))
            {
                conexion.Open();
                bool esquemaOrdenes = Convert.ToInt32(Escalar(conexion, null, @"
                    SELECT CASE WHEN OBJECT_ID('dbo.GTORDENESDEVOLUCIONES','U') IS NOT NULL
                                 AND OBJECT_ID('dbo.GTOrdenDevolucionGestion','U') IS NOT NULL THEN 1 ELSE 0 END")) == 1;
                string ordenGestionada = esquemaOrdenes ? GestionTributaria.OrdenesDevolucionesGestionService.OrdenGestionadaSql : "1 = 0";
                const string saldoSql = @"ISNULL(s.total,0)-ISNULL(s.anticipo,0)
                    -ISNULL((SELECT SUM(p.pago) FROM GTPAGOSERVICIOS p
                             WHERE p.idServicio=s.sec AND ISNULL(p.estado,'')<>'ELIMINADO'),0)
                    -ISNULL((SELECT SUM(p.MontoPagado) FROM dbo.CobranzaDocumento d
                             INNER JOIN dbo.CobranzaPago p ON p.IdDocumentoCartera=d.IdDocumentoCartera
                             WHERE d.OrigenDocumento='GTCLIENTESSERVICIOS' AND d.IdOrigen=s.sec
                               AND ISNULL(p.Estado,'REGISTRADO') NOT IN ('ANULADO','ELIMINADO')),0)";
                const string ventaFinalizada = @"s.estadoProceso=1 AND s.FechaFinalizacionAnalisis IS NOT NULL
                    AND ISNULL(s.EstadoPago,'PENDIENTE')<>'PAGADA'
                    AND ISNULL(s.estadoEliminado,'NO')<>'SI'
                    AND UPPER(LTRIM(RTRIM(ISNULL(s.estado,'')))) NOT IN ('ELIMINADO','COTIZACION')";
                const string limiteSql = "COALESCE(s.FechaLimiteCobroComercial, DATEADD(DAY, 10, s.FechaFinalizacionAnalisis))";
                DataTable ventas = Consultar(conexion, null, @"
                    SELECT s.sec AS VentaId,s.idCliente,s.idUser,s.idVendedor1,s.proceso,c.nombreRazonSocial,
                           sv.descripcion AS Servicio," + saldoSql + @" AS Saldo,
                           CASE WHEN GETDATE() >= " + limiteSql + @" THEN 1 ELSE 0 END AS Vencida,
                           CASE WHEN " + ordenGestionada + @" THEN 1 ELSE 0 END AS OrdenGestionada
                    FROM GTCLIENTESSERVICIOS s
                    INNER JOIN CLIENTES c ON c.codCliente=s.idCliente
                    LEFT JOIN GTSERVICIOS sv ON sv.idServicio=s.idServicio
                    WHERE " + ventaFinalizada + @"
                      AND GETDATE() >= DATEADD(DAY, -2, " + limiteSql + @")
                      AND NOT EXISTS (SELECT 1 FROM ComercialSolicitudCobranza q WHERE q.VentaId=s.sec
                        AND (q.Estado IN ('ENVIADA_COBRANZA','DEVUELTA_COMERCIAL','ACEPTADA')
                          OR (q.Estado='PENDIENTE_COMERCIAL' AND " + ordenGestionada + ")))");

                foreach (DataRow venta in ventas.Rows)
                {
                    decimal saldo = Convert.ToDecimal(venta["Saldo"]);
                    if (saldo <= 0) continue;

                    int ventaId = Convert.ToInt32(venta["VentaId"]);
                    if (Convert.ToInt32(venta["Vencida"]) == 0)
                    {
                        foreach (int receptor in ObtenerComerciales(conexion, null, venta))
                            InsertarMensaje(conexion, null, ventaId, receptor, "COBRO_COMERCIAL_DIA_8",
                                "La venta está por vencer en Comercial. Quedan 2 días para cobrar. " + Contexto(venta, saldo));
                        continue;
                    }

                    bool enviarAutomaticamente = Convert.ToInt32(venta["OrdenGestionada"]) == 0;
                    using (SqlTransaction transaccion = conexion.BeginTransaction(IsolationLevel.Serializable))
                    {
                        saldo = Convert.ToDecimal(Escalar(conexion, transaccion, @"
                            SELECT " + saldoSql + @" FROM GTCLIENTESSERVICIOS s WHERE s.sec=@venta AND "
                            + ventaFinalizada + " AND GETDATE() >= " + limiteSql,
                            new SqlParameter("@venta", ventaId)));
                        if (saldo <= 0) continue;

                        DataTable solicitudes = Consultar(conexion, transaccion, @"
                            SELECT TOP 1 IdSolicitud,Estado FROM ComercialSolicitudCobranza WITH (UPDLOCK,HOLDLOCK)
                            WHERE VentaId=@venta AND Estado IN ('PENDIENTE_COMERCIAL','ENVIADA_COBRANZA','DEVUELTA_COMERCIAL','ACEPTADA')
                            ORDER BY IdSolicitud DESC", new SqlParameter("@venta", ventaId));
                        DataRow solicitud = solicitudes.Rows.Count == 0 ? null : solicitudes.Rows[0];
                        if (solicitud != null && (!enviarAutomaticamente || Convert.ToString(solicitud["Estado"]) != PendienteComercial))
                            continue;

                        string destino = enviarAutomaticamente ? EnviadaCobranza : PendienteComercial;
                        string comentario = enviarAutomaticamente
                            ? "Envío automático a Cobranza al vencer el plazo comercial."
                            : "Solicitud generada automáticamente al cumplirse el plazo comercial.";
                        int solicitudId;
                        if (solicitud == null)
                        {
                            solicitudId = Convert.ToInt32(Escalar(conexion, transaccion, @"
                                INSERT INTO ComercialSolicitudCobranza
                                    (VentaId,Estado,SaldoAlGenerar,GeneradaAutomaticamente,FechaEnvio,ComentarioComercial)
                                OUTPUT INSERTED.IdSolicitud VALUES (@venta,@estado,@saldo,1,
                                    CASE WHEN @enviar=1 THEN GETDATE() END, CASE WHEN @enviar=1 THEN @comentario END)",
                                new SqlParameter("@venta", ventaId), new SqlParameter("@estado", destino), new SqlParameter("@saldo", saldo),
                                new SqlParameter("@enviar", enviarAutomaticamente), new SqlParameter("@comentario", comentario)));
                        }
                        else
                        {
                            solicitudId = Convert.ToInt32(solicitud["IdSolicitud"]);
                            Ejecutar(conexion, transaccion, @"
                                UPDATE ComercialSolicitudCobranza SET Estado=@estado,SaldoAlGenerar=@saldo,FechaEnvio=GETDATE(),
                                    ComentarioComercial=@comentario,FechaActualizacion=GETDATE() WHERE IdSolicitud=@id",
                                new SqlParameter("@id", solicitudId), new SqlParameter("@estado", destino),
                                new SqlParameter("@saldo", saldo), new SqlParameter("@comentario", comentario));
                        }
                        Ejecutar(conexion, transaccion, @"
                            INSERT INTO ComercialSolicitudCobranzaHistorial (SolicitudId,EstadoOrigen,EstadoDestino,Comentario)
                            VALUES (@id,@origen,@estado,@comentario)", new SqlParameter("@id", solicitudId),
                            new SqlParameter("@origen", solicitud == null ? (object)DBNull.Value : PendienteComercial),
                            new SqlParameter("@estado", destino), new SqlParameter("@comentario", comentario));

                        if (enviarAutomaticamente)
                        {
                            foreach (int receptor in ObtenerUsuariosPorTipo(conexion, transaccion, 14))
                                InsertarMensaje(conexion, transaccion, ventaId, receptor, "SOLICITUD_COBRANZA_ENVIADA",
                                    comentario + " " + Contexto(venta, saldo));
                        }
                        else
                        {
                            foreach (int receptor in ObtenerComerciales(conexion, transaccion, venta))
                                InsertarMensaje(conexion, transaccion, ventaId, receptor, "SOLICITUD_COBRANZA_GENERADA",
                                    "Se generó la solicitud automática para enviar la venta a Cobranza. Agregue un comentario y envíela. " + Contexto(venta, saldo));
                        }

                        Cliente360ActividadService.RegistrarVenta(conexion, transaccion, ventaId, 0, comentario);
                        transaccion.Commit();
                    }
                }
            }
        }

        internal static DataTable ObtenerBandejaComercial(int usuarioId, bool puedeVerTodo, int clienteId = 0)
        {
            if (!EsquemaDisponible()) return new DataTable();
            using (SqlConnection conexion = new SqlConnection(Cadena))
            {
                conexion.Open();
                string asignacion = puedeVerTodo ? "" : @" AND (s.idUser=@usuario OR s.idVendedor1=@usuario OR EXISTS
                    (SELECT 1 FROM VENDEDOR v WHERE (v.sec=s.idVendedor1 OR v.idUsuario=s.idVendedor1) AND v.idUsuario=@usuario))";
                string filtroCliente = clienteId > 0 ? " AND s.idCliente=@cliente" : string.Empty;
                return Consultar(conexion, null, @"
                    SELECT ISNULL(q.IdSolicitud,0) AS IdSolicitud,s.sec AS VentaId,
                           COALESCE(NULLIF(LTRIM(RTRIM(s.proceso)),''),CONCAT('VENTA-',s.sec)) AS Proceso,
                           c.nombreRazonSocial AS Cliente,ISNULL(sv.descripcion,'') AS Servicio,
                           s.FechaLimiteCobroComercial,
                           CASE WHEN ISNULL(s.total,0)-ISNULL(s.anticipo,0)
                              -ISNULL((SELECT SUM(p.pago) FROM GTPAGOSERVICIOS p WHERE p.idServicio=s.sec AND ISNULL(p.estado,'')<>'ELIMINADO'),0)<0 THEN 0
                            ELSE ISNULL(s.total,0)-ISNULL(s.anticipo,0)
                              -ISNULL((SELECT SUM(p.pago) FROM GTPAGOSERVICIOS p WHERE p.idServicio=s.sec AND ISNULL(p.estado,'')<>'ELIMINADO'),0) END AS Saldo,
                           CASE
                               WHEN q.IdSolicitud IS NOT NULL THEN q.Estado
                               WHEN GETDATE() >= DATEADD(DAY,-2,s.FechaLimiteCobroComercial) THEN 'POR_VENCER'
                               ELSE 'PENDIENTE_COBRO'
                           END AS Estado,
                           q.ComentarioComercial,q.ComentarioCobranza,q.FechaGeneracion,q.FechaRespuesta
                    FROM GTCLIENTESSERVICIOS s
                    INNER JOIN CLIENTES c ON c.codCliente=s.idCliente
                    LEFT JOIN GTSERVICIOS sv ON sv.idServicio=s.idServicio
                    LEFT JOIN ComercialSolicitudCobranza q ON q.VentaId=s.sec
                      AND q.Estado IN ('PENDIENTE_COMERCIAL','ENVIADA_COBRANZA','DEVUELTA_COMERCIAL','ACEPTADA')
                    WHERE s.estadoProceso=1 AND s.FechaLimiteCobroComercial IS NOT NULL
                      AND ISNULL(s.EstadoPago,'PENDIENTE')<>'PAGADA'
                      " + asignacion + filtroCliente + " ORDER BY s.FechaLimiteCobroComercial,q.IdSolicitud",
                    new SqlParameter("@usuario", usuarioId), new SqlParameter("@cliente", clienteId));
            }
        }

        internal static DataTable ObtenerBandejaCobranza()
        {
            if (!EsquemaDisponible()) return new DataTable();
            using (SqlConnection conexion = new SqlConnection(Cadena))
            {
                conexion.Open();
                return Consultar(conexion, null, @"
                    SELECT q.IdSolicitud,q.VentaId,COALESCE(NULLIF(LTRIM(RTRIM(s.proceso)),''),CONCAT('VENTA-',s.sec)) AS Proceso,
                           c.nombreRazonSocial AS Cliente,ISNULL(sv.descripcion,'') AS Servicio,
                           q.SaldoAlGenerar AS Saldo,s.FechaLimiteCobroComercial,q.FechaEnvio,q.ComentarioComercial
                    FROM ComercialSolicitudCobranza q
                    INNER JOIN GTCLIENTESSERVICIOS s ON s.sec=q.VentaId
                    INNER JOIN CLIENTES c ON c.codCliente=s.idCliente
                    LEFT JOIN GTSERVICIOS sv ON sv.idServicio=s.idServicio
                    WHERE q.Estado='ENVIADA_COBRANZA'
                    ORDER BY q.FechaEnvio,q.IdSolicitud");
            }
        }

        internal static DataRow ObtenerSolicitudPorDocumento(int idDocumentoCartera)
        {
            if (!EsquemaDisponible() || idDocumentoCartera <= 0)
                return null;
            using (SqlConnection conexion = new SqlConnection(Cadena))
            {
                conexion.Open();
                DataTable tabla = Consultar(conexion, null, @"
                    SELECT TOP 1 q.IdSolicitud,q.Estado,q.ComentarioComercial,q.ComentarioCobranza,q.FechaRespuesta
                    FROM ComercialSolicitudCobranza q
                    INNER JOIN CobranzaDocumento d ON d.OrigenDocumento='GTCLIENTESSERVICIOS' AND d.IdOrigen=q.VentaId
                    WHERE d.IdDocumentoCartera=@documento
                    ORDER BY q.IdSolicitud DESC", new SqlParameter("@documento", idDocumentoCartera));
                return tabla.Rows.Count > 0 ? tabla.Rows[0] : null;
            }
        }

        internal static bool EnviarACobranza(int solicitudId, int usuarioId, bool puedeVerTodo, string comentario)
        {
            if (!EsquemaDisponible() || solicitudId <= 0 || string.IsNullOrWhiteSpace(comentario)) return false;
            using (SqlConnection conexion = new SqlConnection(Cadena))
            {
                conexion.Open();
                SqlTransaction transaccion = conexion.BeginTransaction(IsolationLevel.Serializable);
                try
                {
                    string seguridad = puedeVerTodo ? "" : @" AND EXISTS (SELECT 1 FROM GTCLIENTESSERVICIOS s WHERE s.sec=ComercialSolicitudCobranza.VentaId
                        AND (s.idUser=@usuario OR s.idVendedor1=@usuario OR EXISTS (SELECT 1 FROM VENDEDOR v
                        WHERE (v.sec=s.idVendedor1 OR v.idUsuario=s.idVendedor1) AND v.idUsuario=@usuario)))";
                    string estadoOrigen = Convert.ToString(Escalar(conexion, transaccion, @"
                        SELECT Estado FROM ComercialSolicitudCobranza WITH (UPDLOCK,HOLDLOCK)
                        WHERE IdSolicitud=@id", new SqlParameter("@id", solicitudId)));
                    if (estadoOrigen != PendienteComercial && estadoOrigen != DevueltaComercial)
                    {
                        transaccion.Rollback();
                        return false;
                    }
                    int actualizados = Ejecutar(conexion, transaccion, @"
                        UPDATE ComercialSolicitudCobranza SET Estado='ENVIADA_COBRANZA',ComentarioComercial=@comentario,
                               UsuarioComercialId=@usuario,FechaEnvio=GETDATE(),FechaActualizacion=GETDATE()
                        WHERE IdSolicitud=@id AND Estado IN ('PENDIENTE_COMERCIAL','DEVUELTA_COMERCIAL')" + seguridad,
                        new SqlParameter("@id", solicitudId), new SqlParameter("@usuario", usuarioId),
                        new SqlParameter("@comentario", comentario.Trim()));
                    if (actualizados != 1) { transaccion.Rollback(); return false; }
                    int ventaId = Convert.ToInt32(Escalar(conexion, transaccion, "SELECT VentaId FROM ComercialSolicitudCobranza WHERE IdSolicitud=@id", new SqlParameter("@id", solicitudId)));
                    Ejecutar(conexion, transaccion, @"
                        INSERT INTO ComercialSolicitudCobranzaHistorial (SolicitudId,EstadoOrigen,EstadoDestino,UsuarioId,Comentario)
                        VALUES (@id,@origen,'ENVIADA_COBRANZA',@usuario,@comentario)",
                        new SqlParameter("@id", solicitudId), new SqlParameter("@origen", estadoOrigen),
                        new SqlParameter("@usuario", usuarioId), new SqlParameter("@comentario", comentario.Trim()));
                    foreach (int receptor in ObtenerUsuariosPorTipo(conexion, transaccion, 14))
                        InsertarMensaje(conexion, transaccion, ventaId, receptor, "SOLICITUD_COBRANZA_ENVIADA",
                            "Comercial envió una solicitud de traspaso a Cobranza. Comentario: " + comentario.Trim() + ". Venta #" + ventaId + ".", false);
                    Cliente360ActividadService.RegistrarVenta(conexion, transaccion, ventaId, usuarioId, "Solicitud enviada a Cobranza");
                    transaccion.Commit();
                    return true;
                }
                catch { transaccion.Rollback(); throw; }
            }
        }

        internal static bool ResponderDesdeCobranza(int solicitudId, int usuarioId, bool aceptar, string comentario)
        {
            if (!EsquemaDisponible() || solicitudId <= 0 || (!aceptar && string.IsNullOrWhiteSpace(comentario))) return false;
            int ventaId;
            using (SqlConnection conexion = new SqlConnection(Cadena))
            {
                conexion.Open();
                SqlTransaction transaccion = conexion.BeginTransaction(IsolationLevel.Serializable);
                try
                {
                    string destino = aceptar ? Aceptada : DevueltaComercial;
                    int actualizados = Ejecutar(conexion, transaccion, @"
                        UPDATE ComercialSolicitudCobranza SET Estado=@estado,ComentarioCobranza=@comentario,
                               UsuarioCobranzaId=@usuario,FechaRespuesta=GETDATE(),FechaActualizacion=GETDATE()
                        WHERE IdSolicitud=@id AND Estado='ENVIADA_COBRANZA'",
                        new SqlParameter("@estado", destino), new SqlParameter("@comentario", TextoDb(comentario)),
                        new SqlParameter("@usuario", usuarioId), new SqlParameter("@id", solicitudId));
                    if (actualizados != 1) { transaccion.Rollback(); return false; }
                    ventaId = Convert.ToInt32(Escalar(conexion, transaccion, "SELECT VentaId FROM ComercialSolicitudCobranza WHERE IdSolicitud=@id", new SqlParameter("@id", solicitudId)));
                    Ejecutar(conexion, transaccion, @"
                        INSERT INTO ComercialSolicitudCobranzaHistorial (SolicitudId,EstadoOrigen,EstadoDestino,UsuarioId,Comentario)
                        VALUES (@id,'ENVIADA_COBRANZA',@estado,@usuario,@comentario)",
                        new SqlParameter("@id", solicitudId), new SqlParameter("@estado", destino),
                        new SqlParameter("@usuario", usuarioId), new SqlParameter("@comentario", TextoDb(comentario)));
                    DataTable venta = Consultar(conexion, transaccion, "SELECT idUser,idVendedor1,proceso FROM GTCLIENTESSERVICIOS WHERE sec=@id", new SqlParameter("@id", ventaId));
                    if (venta.Rows.Count > 0)
                    {
                        foreach (int receptor in ObtenerComerciales(conexion, transaccion, venta.Rows[0]))
                            InsertarMensaje(conexion, transaccion, ventaId, receptor,
                                aceptar ? "SOLICITUD_COBRANZA_ACEPTADA" : "SOLICITUD_COBRANZA_DEVUELTA",
                                aceptar ? "Cobranza aceptó la solicitud y asumió la gestión de la venta #" + ventaId + "."
                                    : "Cobranza devolvió la solicitud de la venta #" + ventaId + ". Comentario: " + comentario.Trim() + ".", false);
                    }
                    Cliente360ActividadService.RegistrarVenta(conexion, transaccion, ventaId, usuarioId,
                        aceptar ? "Solicitud aceptada por Cobranza" : "Solicitud devuelta por Cobranza");
                    transaccion.Commit();
                }
                catch { transaccion.Rollback(); throw; }
            }

            if (aceptar)
            {
                new Clases.CobranzaDataAccess().SincronizarDocumentos(true);
                using (SqlConnection conexion = new SqlConnection(Cadena))
                using (SqlCommand comando = new SqlCommand(@"UPDATE CobranzaDocumento SET ResponsableCobranzaId=@usuario,
                    FechaActualizacion=GETDATE() WHERE OrigenDocumento='GTCLIENTESSERVICIOS' AND IdOrigen=@venta", conexion))
                {
                    comando.Parameters.AddWithValue("@usuario", usuarioId);
                    comando.Parameters.AddWithValue("@venta", ventaId);
                    conexion.Open();
                    comando.ExecuteNonQuery();
                }
            }
            return true;
        }

        private static List<int> ObtenerComerciales(SqlConnection conexion, SqlTransaction transaccion, DataRow venta)
        {
            int idUser = venta.Table.Columns.Contains("idUser") && venta["idUser"] != DBNull.Value ? Convert.ToInt32(venta["idUser"]) : 0;
            int vendedor = venta.Table.Columns.Contains("idVendedor1") && venta["idVendedor1"] != DBNull.Value ? Convert.ToInt32(venta["idVendedor1"]) : 0;
            DataTable tabla = Consultar(conexion, transaccion, @"
                SELECT DISTINCT u.usu_secuencial FROM Usuario u WHERE u.usu_estado='A' AND
                  (u.usu_secuencial=@idUser OR u.usu_secuencial=@vendedor OR EXISTS
                   (SELECT 1 FROM VENDEDOR v WHERE (v.sec=@vendedor OR v.idUsuario=@vendedor) AND v.idUsuario=u.usu_secuencial))",
                new SqlParameter("@idUser", idUser), new SqlParameter("@vendedor", vendedor));
            List<int> ids = new List<int>();
            foreach (DataRow fila in tabla.Rows) ids.Add(Convert.ToInt32(fila[0]));
            if (ids.Count == 0) ids.AddRange(ObtenerUsuariosPorTipos(conexion, transaccion, new[] { 2, 3 }));
            return ids;
        }

        private static List<int> ObtenerUsuariosPorTipo(SqlConnection conexion, SqlTransaction transaccion, int tipo)
        {
            return ObtenerUsuariosPorTipos(conexion, transaccion, new[] { tipo });
        }

        private static List<int> ObtenerUsuariosPorTipos(SqlConnection conexion, SqlTransaction transaccion, int[] tipos)
        {
            List<int> ids = new List<int>();
            string lista = string.Join(",", tipos);
            DataTable tabla = Consultar(conexion, transaccion, "SELECT usu_secuencial FROM Usuario WHERE usu_estado='A' AND tipoUsuario IN (" + lista + ")");
            foreach (DataRow fila in tabla.Rows) ids.Add(Convert.ToInt32(fila[0]));
            return ids;
        }

        private static void InsertarMensaje(SqlConnection conexion, SqlTransaction transaccion, int ventaId, int receptor,
            string evento, string mensaje, bool unica = true)
        {
            int remitente = Convert.ToInt32(Escalar(conexion, transaccion, @"SELECT ISNULL((SELECT TOP 1 usu_secuencial FROM Usuario
                WHERE usu_estado='A' AND tipoUsuario=1 ORDER BY usu_secuencial),(SELECT TOP 1 usu_secuencial FROM Usuario WHERE usu_estado='A' ORDER BY usu_secuencial))"));
            if (remitente <= 0 || receptor <= 0) return;
            Ejecutar(conexion, transaccion, @"
                IF @unica=0 OR NOT EXISTS (SELECT 1 FROM Mensajes WHERE idServicio=@venta AND DestinatarioID=@receptor AND origen=@origen AND estado=@evento)
                    INSERT INTO Mensajes (RemitenteID,DestinatarioID,Mensaje,FechaEnvio,Leido,origen,estado,idServicio)
                    VALUES (@remitente,@receptor,@mensaje,GETDATE(),0,@origen,@evento,@venta)",
                new SqlParameter("@venta", ventaId), new SqlParameter("@receptor", receptor),
                new SqlParameter("@origen", OrigenNotificacion), new SqlParameter("@evento", evento),
                new SqlParameter("@remitente", remitente), new SqlParameter("@mensaje", mensaje),
                new SqlParameter("@unica", unica));
        }

        private static string Contexto(DataRow venta, decimal saldo)
        {
            string proceso = Convert.ToString(venta["proceso"]);
            if (string.IsNullOrWhiteSpace(proceso)) proceso = "VENTA-" + venta["VentaId"];
            return "Proceso: " + proceso + ". Cliente: " + Convert.ToString(venta["nombreRazonSocial"])
                + ". Servicio: " + Convert.ToString(venta["Servicio"]) + ". Saldo: $" + saldo.ToString("N2") + ".";
        }

        private static object TextoDb(string texto) { return string.IsNullOrWhiteSpace(texto) ? (object)DBNull.Value : texto.Trim(); }

        private static DataTable Consultar(SqlConnection conexion, SqlTransaction transaccion, string sql, params SqlParameter[] parametros)
        {
            DataTable tabla = new DataTable();
            using (SqlCommand comando = new SqlCommand(sql, conexion, transaccion))
            using (SqlDataAdapter adaptador = new SqlDataAdapter(comando))
            {
                if (parametros != null) comando.Parameters.AddRange(parametros);
                adaptador.Fill(tabla);
            }
            return tabla;
        }

        private static object Escalar(SqlConnection conexion, SqlTransaction transaccion, string sql, params SqlParameter[] parametros)
        {
            using (SqlCommand comando = new SqlCommand(sql, conexion, transaccion))
            {
                if (parametros != null) comando.Parameters.AddRange(parametros);
                return comando.ExecuteScalar();
            }
        }

        private static int Ejecutar(SqlConnection conexion, SqlTransaction transaccion, string sql, params SqlParameter[] parametros)
        {
            using (SqlCommand comando = new SqlCommand(sql, conexion, transaccion))
            {
                if (parametros != null) comando.Parameters.AddRange(parametros);
                return comando.ExecuteNonQuery();
            }
        }
    }
}
