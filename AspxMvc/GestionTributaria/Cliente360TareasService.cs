using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Web.SessionState;
using AspxMvc.Clases;

namespace AspxMvc.GestionTributaria
{
    internal static class Cliente360TareasService
    {
        internal static DataRow CrearDesdeInteraccion(HttpSessionState sesion, int clienteId, int atencionId,
            string asunto, string descripcion, int responsableId, DateTime inicioLocal, DateTime vencimientoLocal, Guid operacionId)
        {
            if (operacionId == Guid.Empty)
                throw new InvalidOperationException("La operación no es válida. Vuelva a abrir el formulario de tarea.");

            asunto = Texto(asunto, 500, true, "asunto de la tarea");
            descripcion = Texto(descripcion, 2000, true, "descripción de la tarea");
            if (responsableId <= 0)
                throw new InvalidOperationException("Seleccione un responsable activo para la tarea.");
            if (vencimientoLocal < inicioLocal)
                throw new InvalidOperationException("La fecha de vencimiento no puede ser anterior a la fecha de inicio.");

            return Cliente360Autorizacion.Ejecutar(sesion, clienteId, (cn, tx, usuario, perfil) => {
                ExigirTabla(cn, tx);
                DataRow repetida = Reintento(cn, tx, clienteId, atencionId, usuario, operacionId);
                if (repetida != null) return repetida;

                int? ventaId = ExigirInteraccion(cn, tx, clienteId, atencionId);
                ExigirResponsableActivo(cn, tx, responsableId);

                string descripcionFinal = String.Format("[Cliente 360 · Cliente #{0} · Atención #{1}{2}]\r\n{3}",
                    clienteId, atencionId, ventaId.HasValue ? (" · Venta #" + ventaId.Value) : "", descripcion);
                if (descripcionFinal.Length > 2000) descripcionFinal = descripcionFinal.Substring(0, 2000);

                int tareaId;
                using (var cmd = new SqlCommand(@"INSERT INTO dbo.Tarea
(tar_asunto, tar_descripcion, tar_inicio, tar_fin, usu_secuencial, usu_asignado, tar_alerta_enviada, tar_estado)
VALUES(@asunto, @descripcion, @inicio, @fin, @creador, @asignado, 0, N'Pendiente');
SELECT CONVERT(int, SCOPE_IDENTITY());", cn, tx))
                {
                    cmd.Parameters.Add("@asunto", SqlDbType.NVarChar, 500).Value = asunto;
                    cmd.Parameters.Add("@descripcion", SqlDbType.NVarChar, -1).Value = descripcionFinal;
                    cmd.Parameters.Add("@inicio", SqlDbType.DateTime).Value = inicioLocal;
                    cmd.Parameters.Add("@fin", SqlDbType.DateTime).Value = vencimientoLocal;
                    cmd.Parameters.Add("@creador", SqlDbType.Int).Value = usuario;
                    cmd.Parameters.Add("@asignado", SqlDbType.Int).Value = responsableId;
                    tareaId = Convert.ToInt32(cmd.ExecuteScalar());
                }

                InsertarVinculo(cn, tx, atencionId, clienteId, ventaId, tareaId, usuario, operacionId);
                return LeerTareaVinculada(cn, tx, clienteId, atencionId, tareaId);
            });
        }

        internal static DataRow VincularExistente(HttpSessionState sesion, int clienteId, int atencionId, int tareaId, Guid operacionId)
        {
            if (operacionId == Guid.Empty)
                throw new InvalidOperationException("La operación no es válida. Vuelva a abrir el formulario de tarea.");
            if (tareaId <= 0)
                throw new InvalidOperationException("Seleccione una tarea existente válida.");

            return Cliente360Autorizacion.Ejecutar(sesion, clienteId, (cn, tx, usuario, perfil) => {
                ExigirTabla(cn, tx);
                DataRow repetida = Reintento(cn, tx, clienteId, atencionId, usuario, operacionId);
                if (repetida != null) return repetida;

                int? ventaId = ExigirInteraccion(cn, tx, clienteId, atencionId);
                bool esAdmin = perfil == AccesoAdministrador.TipoUsuarioAdministrador;
                using (var cmd = new SqlCommand(@"SELECT COUNT(*) FROM dbo.Tarea WITH(HOLDLOCK)
WHERE tar_secuencial=@id AND ISNULL(tar_estado, N'') <> N'Eliminado'
  AND (usu_secuencial=@usuario OR usu_asignado=@usuario OR @admin=1)", cn, tx))
                {
                    cmd.Parameters.Add("@id", SqlDbType.Int).Value = tareaId;
                    cmd.Parameters.Add("@usuario", SqlDbType.Int).Value = usuario;
                    cmd.Parameters.Add("@admin", SqlDbType.Bit).Value = esAdmin;
                    if (Convert.ToInt32(cmd.ExecuteScalar()) != 1)
                        throw new UnauthorizedAccessException(Cliente360Autorizacion.Denegado);
                }

                using (var cmd = new SqlCommand(@"SELECT COUNT(*) FROM dbo.Xperticia360InteraccionTarea WITH(HOLDLOCK)
WHERE TareaId=@tarea AND ClienteId<>@cliente", cn, tx))
                {
                    cmd.Parameters.Add("@tarea", SqlDbType.Int).Value = tareaId;
                    cmd.Parameters.Add("@cliente", SqlDbType.Int).Value = clienteId;
                    if (Convert.ToInt32(cmd.ExecuteScalar()) > 0)
                        throw new UnauthorizedAccessException("La tarea seleccionada ya pertenece a otro cliente.");
                }

                using (var cmd = new SqlCommand(@"SELECT COUNT(*) FROM dbo.Xperticia360InteraccionTarea WITH(HOLDLOCK)
WHERE AtencionId=@atencion AND TareaId=@tarea", cn, tx))
                {
                    cmd.Parameters.Add("@atencion", SqlDbType.Int).Value = atencionId;
                    cmd.Parameters.Add("@tarea", SqlDbType.Int).Value = tareaId;
                    if (Convert.ToInt32(cmd.ExecuteScalar()) == 0)
                        InsertarVinculo(cn, tx, atencionId, clienteId, ventaId, tareaId, usuario, operacionId);
                }

                return LeerTareaVinculada(cn, tx, clienteId, atencionId, tareaId);
            });
        }

        internal static DataTable ListarVinculables(HttpSessionState sesion, int clienteId)
        {
            return Cliente360Autorizacion.Ejecutar(sesion, clienteId, (cn, tx, usuario, perfil) => {
                bool esAdmin = perfil == AccesoAdministrador.TipoUsuarioAdministrador;
                bool conTabla = TablaExiste(cn, tx);
                string sql = @"SELECT TOP 100 T.tar_secuencial, T.tar_asunto, T.tar_fin, ISNULL(NULLIF(T.tar_estado, N''), N'Pendiente') AS tar_estado,
    ISNULL(NULLIF(U.usu_nombre, N''), N'Sin asignar') AS ResponsableNombre
FROM dbo.Tarea T
LEFT JOIN dbo.Usuario U ON U.usu_secuencial = T.usu_asignado
WHERE ISNULL(T.tar_estado, N'') <> N'Eliminado'
  AND (T.usu_secuencial=@usuario OR T.usu_asignado=@usuario OR @admin=1)"
+ (conTabla ? @"
  AND NOT EXISTS (SELECT 1 FROM dbo.Xperticia360InteraccionTarea IT WHERE IT.TareaId=T.tar_secuencial AND IT.ClienteId<>@cliente)" : "")
+ @"
ORDER BY T.tar_fin ASC, T.tar_secuencial DESC";
                using (var cmd = new SqlCommand(sql, cn, tx))
                using (var da = new SqlDataAdapter(cmd))
                {
                    cmd.Parameters.Add("@usuario", SqlDbType.Int).Value = usuario;
                    cmd.Parameters.Add("@admin", SqlDbType.Bit).Value = esAdmin;
                    cmd.Parameters.Add("@cliente", SqlDbType.Int).Value = clienteId;
                    var dt = new DataTable();
                    da.Fill(dt);
                    return dt;
                }
            });
        }

        internal static void RegistrarCambioSiVinculada(int tareaId, int actorId,
            string estadoAntes, string estadoDespues, int? respAntes, int? respDespues,
            DateTime? finAntes, DateTime? finDespues, string motivo = null)
        {
            if (tareaId <= 0 || actorId <= 0) return;
            bool cambioEstado = !string.Equals(estadoAntes ?? "", estadoDespues ?? "", StringComparison.OrdinalIgnoreCase);
            bool cambioResp = respAntes != respDespues;
            bool cambioFin = finAntes.HasValue != finDespues.HasValue
                || (finAntes.HasValue && Math.Abs((finAntes.Value - finDespues.Value).TotalMinutes) >= 1);
            if (!cambioEstado && !cambioResp && !cambioFin) return;

            string accion = "ACTUALIZACION";
            if (cambioEstado && string.Equals(estadoDespues, "Eliminado", StringComparison.OrdinalIgnoreCase)) accion = "RETIRO";
            else if (cambioEstado && string.Equals(estadoDespues, "Completada", StringComparison.OrdinalIgnoreCase)) accion = "FINALIZACION";
            else if (cambioEstado && string.Equals(estadoAntes, "Completada", StringComparison.OrdinalIgnoreCase)) accion = "REAPERTURA";
            else if (cambioResp) accion = "REASIGNACION";
            else if (cambioFin) accion = "REPROGRAMACION";

            try
            {
                using (var cn = new SqlConnection(Cliente360Autorizacion.Cadena))
                {
                    cn.Open();
                    using (var cmd = new SqlCommand(@"IF OBJECT_ID(N'dbo.Xperticia360InteraccionTarea', N'U') IS NOT NULL
   AND OBJECT_ID(N'dbo.Xperticia360TareaCambio', N'U') IS NOT NULL
BEGIN
    INSERT INTO dbo.Xperticia360TareaCambio
        (TareaId, ClienteId, AtencionId, ActorId, Accion, EstadoAnterior, EstadoNuevo,
         ResponsableAnteriorId, ResponsableNuevoId, VencimientoAnterior, VencimientoNuevo, Motivo)
    SELECT TOP 1 IT.TareaId, IT.ClienteId, IT.AtencionId, @actor, @accion, @estAntes, @estDesp,
        @respAntes, @respDesp, @finAntes, @finDesp, @motivo
    FROM dbo.Xperticia360InteraccionTarea IT
    WHERE IT.TareaId = @tarea
    ORDER BY IT.Id ASC;
END;", cn))
                    {
                        cmd.Parameters.Add("@tarea", SqlDbType.Int).Value = tareaId;
                        cmd.Parameters.Add("@actor", SqlDbType.Int).Value = actorId;
                        cmd.Parameters.Add("@accion", SqlDbType.VarChar, 30).Value = accion;
                        cmd.Parameters.Add("@estAntes", SqlDbType.NVarChar, 20).Value = (object)estadoAntes ?? DBNull.Value;
                        cmd.Parameters.Add("@estDesp", SqlDbType.NVarChar, 20).Value = (object)estadoDespues ?? DBNull.Value;
                        cmd.Parameters.Add("@respAntes", SqlDbType.Int).Value = (object)respAntes ?? DBNull.Value;
                        cmd.Parameters.Add("@respDesp", SqlDbType.Int).Value = (object)respDespues ?? DBNull.Value;
                        cmd.Parameters.Add("@finAntes", SqlDbType.DateTime).Value = (object)finAntes ?? DBNull.Value;
                        cmd.Parameters.Add("@finDesp", SqlDbType.DateTime).Value = (object)finDespues ?? DBNull.Value;
                        cmd.Parameters.Add("@motivo", SqlDbType.NVarChar, 500).Value = string.IsNullOrWhiteSpace(motivo) ? (object)DBNull.Value : motivo.Trim();
                        cmd.ExecuteNonQuery();
                    }
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.TraceWarning("Cliente 360: no se pudo registrar cambio de tarea ({0}).", ex.GetType().Name);
            }
        }

        internal static DataTable ListarProximasYVencidas(int clienteId)
        {
            var dt = new DataTable();
            if (clienteId <= 0) return dt;
            using (var cn = new SqlConnection(Cliente360Autorizacion.Cadena))
            {
                cn.Open();
                using (var chk = new SqlCommand("SELECT CASE WHEN OBJECT_ID(N'dbo.Xperticia360InteraccionTarea', N'U') IS NOT NULL THEN 1 ELSE 0 END", cn))
                    if (Convert.ToInt32(chk.ExecuteScalar()) != 1) return dt;

                bool conCambios;
                using (var chkC = new SqlCommand("SELECT CASE WHEN OBJECT_ID(N'dbo.Xperticia360TareaCambio', N'U') IS NOT NULL THEN 1 ELSE 0 END", cn))
                    conCambios = Convert.ToInt32(chkC.ExecuteScalar()) == 1;

                string sql = @"SELECT IT.TareaId, IT.AtencionId, IT.VentaId, T.tar_asunto, T.tar_fin,
    ISNULL(NULLIF(T.tar_estado, N''), N'Pendiente') AS tar_estado,
    ISNULL(NULLIF(U.usu_nombre, N''), N'Sin asignar') AS ResponsableNombre,
    " + (conCambios ? "(SELECT COUNT(*) FROM dbo.Xperticia360TareaCambio C WHERE C.TareaId=IT.TareaId AND C.ClienteId=IT.ClienteId)" : "0") + @" AS CantidadCambios
FROM dbo.Xperticia360InteraccionTarea IT
JOIN dbo.Tarea T ON T.tar_secuencial = IT.TareaId
LEFT JOIN dbo.Usuario U ON U.usu_secuencial = T.usu_asignado
WHERE IT.ClienteId=@cliente
  AND ISNULL(T.tar_estado, N'') NOT IN (N'Completada', N'Eliminado')
ORDER BY T.tar_fin ASC, IT.Id DESC;";
                using (var cmd = new SqlCommand(sql, cn))
                using (var da = new SqlDataAdapter(cmd))
                {
                    cmd.Parameters.Add("@cliente", SqlDbType.Int).Value = clienteId;
                    da.Fill(dt);
                }
            }
            return dt;
        }

        internal static DataTable ListarCambiosTarea(HttpSessionState sesion, int clienteId, int tareaId)
        {
            return Cliente360Autorizacion.Ejecutar(sesion, clienteId, (cn, tx, usuario, perfil) => {
                using (var chk = new SqlCommand("SELECT CASE WHEN OBJECT_ID(N'dbo.Xperticia360TareaCambio', N'U') IS NOT NULL THEN 1 ELSE 0 END", cn, tx))
                    if (Convert.ToInt32(chk.ExecuteScalar()) != 1) return new DataTable();

                using (var cmd = new SqlCommand(@"SELECT C.Id, C.Accion, C.FechaUtc, C.EstadoAnterior, C.EstadoNuevo,
    C.VencimientoAnterior, C.VencimientoNuevo, C.Motivo,
    ISNULL(NULLIF(UA.usu_nombre, N''), N'Usuario') AS ActorNombre,
    ISNULL(NULLIF(UR1.usu_nombre, N''), N'') AS RespAntesNombre,
    ISNULL(NULLIF(UR2.usu_nombre, N''), N'') AS RespDespNombre
FROM dbo.Xperticia360TareaCambio C
LEFT JOIN dbo.Usuario UA ON UA.usu_secuencial = C.ActorId
LEFT JOIN dbo.Usuario UR1 ON UR1.usu_secuencial = C.ResponsableAnteriorId
LEFT JOIN dbo.Usuario UR2 ON UR2.usu_secuencial = C.ResponsableNuevoId
WHERE C.ClienteId=@cliente AND C.TareaId=@tarea
ORDER BY C.Id DESC", cn, tx))
                using (var da = new SqlDataAdapter(cmd))
                {
                    cmd.Parameters.Add("@cliente", SqlDbType.Int).Value = clienteId;
                    cmd.Parameters.Add("@tarea", SqlDbType.Int).Value = tareaId;
                    var dt = new DataTable();
                    da.Fill(dt);
                    return dt;
                }
            });
        }

        private static bool TablaExiste(SqlConnection cn, SqlTransaction tx)
        {
            using (var cmd = new SqlCommand("SELECT CASE WHEN OBJECT_ID(N'dbo.Xperticia360InteraccionTarea', N'U') IS NOT NULL THEN 1 ELSE 0 END", cn, tx))
                return Convert.ToInt32(cmd.ExecuteScalar()) == 1;
        }

        private static void ExigirTabla(SqlConnection cn, SqlTransaction tx)
        {
            if (!TablaExiste(cn, tx))
                throw new InvalidOperationException("Falta instalar la tabla de tareas vinculadas (script 010) en la base de datos.");
        }

        private static int? ExigirInteraccion(SqlConnection cn, SqlTransaction tx, int clienteId, int atencionId)
        {
            using (var cmd = new SqlCommand("SELECT VentaId FROM dbo.Xperticia360Interaccion WITH(HOLDLOCK) WHERE AtencionId=@atencion AND ClienteId=@cliente", cn, tx))
            {
                cmd.Parameters.Add("@atencion", SqlDbType.Int).Value = atencionId;
                cmd.Parameters.Add("@cliente", SqlDbType.Int).Value = clienteId;
                object res = cmd.ExecuteScalar();
                if (res == null) throw new UnauthorizedAccessException(Cliente360Autorizacion.Denegado);
                return res == DBNull.Value ? (int?)null : Convert.ToInt32(res);
            }
        }

        private static void ExigirResponsableActivo(SqlConnection cn, SqlTransaction tx, int responsableId)
        {
            using (var cmd = new SqlCommand("SELECT COUNT(*) FROM dbo.Usuario WITH(HOLDLOCK) WHERE usu_secuencial=@id AND usu_estado='A'", cn, tx))
            {
                cmd.Parameters.Add("@id", SqlDbType.Int).Value = responsableId;
                if (Convert.ToInt32(cmd.ExecuteScalar()) != 1)
                    throw new InvalidOperationException("El responsable seleccionado no existe o está inactivo.");
            }
        }

        private static DataRow Reintento(SqlConnection cn, SqlTransaction tx, int clienteId, int atencionId, int usuario, Guid operacionId)
        {
            int tareaId;
            using (var cmd = new SqlCommand("SELECT AtencionId, ClienteId, UsuarioId, TareaId FROM dbo.Xperticia360InteraccionTarea WITH(UPDLOCK, HOLDLOCK) WHERE OperacionId=@op", cn, tx))
            {
                cmd.Parameters.Add("@op", SqlDbType.UniqueIdentifier).Value = operacionId;
                using (var rd = cmd.ExecuteReader())
                {
                    if (!rd.Read()) return null;
                    if (rd.GetInt32(0) != atencionId || rd.GetInt32(1) != clienteId || rd.GetInt32(2) != usuario)
                        throw new UnauthorizedAccessException(Cliente360Autorizacion.Denegado);
                    tareaId = rd.GetInt32(3);
                }
            }
            return LeerTareaVinculada(cn, tx, clienteId, atencionId, tareaId);
        }

        private static void InsertarVinculo(SqlConnection cn, SqlTransaction tx, int atencionId, int clienteId, int? ventaId, int tareaId, int usuarioId, Guid operacionId)
        {
            using (var cmd = new SqlCommand(@"INSERT INTO dbo.Xperticia360InteraccionTarea
(AtencionId, ClienteId, VentaId, TareaId, UsuarioId, OperacionId)
VALUES(@atencion, @cliente, @venta, @tarea, @usuario, @operacion);", cn, tx))
            {
                cmd.Parameters.Add("@atencion", SqlDbType.Int).Value = atencionId;
                cmd.Parameters.Add("@cliente", SqlDbType.Int).Value = clienteId;
                cmd.Parameters.Add("@venta", SqlDbType.Int).Value = (object)ventaId ?? DBNull.Value;
                cmd.Parameters.Add("@tarea", SqlDbType.Int).Value = tareaId;
                cmd.Parameters.Add("@usuario", SqlDbType.Int).Value = usuarioId;
                cmd.Parameters.Add("@operacion", SqlDbType.UniqueIdentifier).Value = operacionId;
                cmd.ExecuteNonQuery();
            }
        }

        private static DataRow LeerTareaVinculada(SqlConnection cn, SqlTransaction tx, int clienteId, int atencionId, int tareaId)
        {
            using (var cmd = new SqlCommand(@"SELECT IT.Id AS VinculoId, IT.AtencionId, IT.ClienteId, IT.VentaId, IT.TareaId,
    T.tar_asunto, T.tar_inicio, T.tar_fin, ISNULL(NULLIF(T.tar_estado, N''), N'Pendiente') AS tar_estado,
    T.usu_asignado, ISNULL(NULLIF(U.usu_nombre, N''), N'Sin asignar') AS ResponsableNombre
FROM dbo.Xperticia360InteraccionTarea IT
JOIN dbo.Tarea T ON T.tar_secuencial = IT.TareaId
LEFT JOIN dbo.Usuario U ON U.usu_secuencial = T.usu_asignado
WHERE IT.ClienteId=@cliente AND IT.AtencionId=@atencion AND IT.TareaId=@tarea;", cn, tx))
            using (var da = new SqlDataAdapter(cmd))
            {
                cmd.Parameters.Add("@cliente", SqlDbType.Int).Value = clienteId;
                cmd.Parameters.Add("@atencion", SqlDbType.Int).Value = atencionId;
                cmd.Parameters.Add("@tarea", SqlDbType.Int).Value = tareaId;
                var dt = new DataTable();
                da.Fill(dt);
                if (dt.Rows.Count != 1) throw new UnauthorizedAccessException(Cliente360Autorizacion.Denegado);
                return dt.Rows[0];
            }
        }

        private static string Texto(string valor, int maximo, bool requerido, string campo)
        {
            valor = string.IsNullOrWhiteSpace(valor) ? null : valor.Trim();
            if ((requerido && valor == null) || (valor != null && valor.Length > maximo))
                throw new InvalidOperationException("Revise el campo " + campo + ". Límite: " + maximo + " caracteres.");
            return valor;
        }
    }
}
