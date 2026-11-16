using System;
using System.Data;
using System.Data.SqlClient;
using System.Web.SessionState;

namespace AspxMvc.GestionTributaria
{
    internal static class Cliente360PreferenciasService
    {
        internal static DataRow Registrar(HttpSessionState sesion, int clienteId, int? contactoId,
            string canal, string dias, string franja, string condiciones,
            string procedencia, string confirmadoPor, DateTime fechaConfirmacionLocal, string motivoCambio = null)
        {
            canal = Texto(canal, 20, true, "canal preferido").ToUpperInvariant();
            dias = Texto(dias, 120, false, "días de atención");
            franja = Texto(franja, 120, false, "franja horaria");
            condiciones = Texto(condiciones, 500, false, "condiciones de atención");
            procedencia = Texto(procedencia, 120, true, "procedencia de confirmación");
            confirmadoPor = Texto(confirmadoPor, 150, true, "quién confirmó");
            motivoCambio = Texto(motivoCambio, 500, false, "motivo del cambio");

            return Cliente360Autorizacion.Ejecutar(sesion, clienteId, (cn, tx, usuario, perfil) => {
                ExigirTabla(cn, tx);
                Cliente360Autorizacion.ExigirVinculos(cn, tx, clienteId, null, contactoId);

                DateTime ahoraLocal = TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, TimeZoneInfo.FindSystemTimeZoneById("SA Pacific Standard Time"));
                if (fechaConfirmacionLocal > ahoraLocal.AddMinutes(5))
                    throw new InvalidOperationException("La fecha de confirmación no puede ser futura.");

                using (var cmd = new SqlCommand(@"UPDATE dbo.Xperticia360Preferencia
SET Estado='SUSTITUIDA', UsuarioCierreId=@usuario, FechaCierreUtc=SYSUTCDATETIME(),
    MotivoCambio=COALESCE(@motivo, N'Actualización de preferencia')
WHERE ClienteId=@cliente AND ISNULL(ContactoId, 0)=ISNULL(@contacto, 0) AND Estado='VIGENTE';", cn, tx))
                {
                    cmd.Parameters.Add("@usuario", SqlDbType.Int).Value = usuario;
                    cmd.Parameters.Add("@motivo", SqlDbType.NVarChar, 500).Value = (object)motivoCambio ?? DBNull.Value;
                    cmd.Parameters.Add("@cliente", SqlDbType.Int).Value = clienteId;
                    cmd.Parameters.Add("@contacto", SqlDbType.Int).Value = (object)contactoId ?? DBNull.Value;
                    cmd.ExecuteNonQuery();
                }

                int id;
                using (var cmd = new SqlCommand(@"INSERT INTO dbo.Xperticia360Preferencia
(ClienteId, ContactoId, CanalPreferido, DiasAtencion, FranjaHoraria, Condiciones, Procedencia, ConfirmadoPor, FechaConfirmacion, Estado, UsuarioRegistroId)
VALUES(@cliente, @contacto, @canal, @dias, @franja, @condiciones, @procedencia, @confirmadoPor, @fechaConf, 'VIGENTE', @usuario);
SELECT CONVERT(int, SCOPE_IDENTITY());", cn, tx))
                {
                    cmd.Parameters.Add("@cliente", SqlDbType.Int).Value = clienteId;
                    cmd.Parameters.Add("@contacto", SqlDbType.Int).Value = (object)contactoId ?? DBNull.Value;
                    cmd.Parameters.Add("@canal", SqlDbType.VarChar, 20).Value = canal;
                    cmd.Parameters.Add("@dias", SqlDbType.NVarChar, 120).Value = (object)dias ?? DBNull.Value;
                    cmd.Parameters.Add("@franja", SqlDbType.NVarChar, 120).Value = (object)franja ?? DBNull.Value;
                    cmd.Parameters.Add("@condiciones", SqlDbType.NVarChar, 500).Value = (object)condiciones ?? DBNull.Value;
                    cmd.Parameters.Add("@procedencia", SqlDbType.NVarChar, 120).Value = procedencia;
                    cmd.Parameters.Add("@confirmadoPor", SqlDbType.NVarChar, 150).Value = confirmadoPor;
                    cmd.Parameters.Add("@fechaConf", SqlDbType.DateTime2).Value = fechaConfirmacionLocal;
                    cmd.Parameters.Add("@usuario", SqlDbType.Int).Value = usuario;
                    id = Convert.ToInt32(cmd.ExecuteScalar());
                }

                return LeerPorId(cn, tx, clienteId, id);
            });
        }

        internal static void Retirar(HttpSessionState sesion, int clienteId, int preferenciaId, string motivoRetiro)
        {
            motivoRetiro = Texto(motivoRetiro, 500, true, "motivo de retiro");
            Cliente360Autorizacion.Ejecutar(sesion, clienteId, (cn, tx, usuario, perfil) => {
                ExigirTabla(cn, tx);
                DataRow actual = LeerPorId(cn, tx, clienteId, preferenciaId);
                Cliente360Autorizacion.ExigirAutor(usuario, perfil, Convert.ToInt32(actual["UsuarioRegistroId"]));
                if (!string.Equals(Convert.ToString(actual["Estado"]), "VIGENTE", StringComparison.OrdinalIgnoreCase))
                    throw new InvalidOperationException("Solo se puede retirar una preferencia vigente.");

                using (var cmd = new SqlCommand(@"UPDATE dbo.Xperticia360Preferencia
SET Estado='RETIRADA', UsuarioCierreId=@usuario, FechaCierreUtc=SYSUTCDATETIME(), MotivoCambio=@motivo
WHERE Id=@id AND ClienteId=@cliente AND Estado='VIGENTE';", cn, tx))
                {
                    cmd.Parameters.Add("@usuario", SqlDbType.Int).Value = usuario;
                    cmd.Parameters.Add("@motivo", SqlDbType.NVarChar, 500).Value = motivoRetiro;
                    cmd.Parameters.Add("@id", SqlDbType.Int).Value = preferenciaId;
                    cmd.Parameters.Add("@cliente", SqlDbType.Int).Value = clienteId;
                    cmd.ExecuteNonQuery();
                }
                return true;
            });
        }

        internal static DataTable ListarVigentes(int clienteId)
        {
            var dt = new DataTable();
            if (clienteId <= 0) return dt;
            using (var cn = new SqlConnection(Cliente360Autorizacion.Cadena))
            {
                cn.Open();
                using (var chk = new SqlCommand("SELECT CASE WHEN OBJECT_ID(N'dbo.Xperticia360Preferencia', N'U') IS NOT NULL THEN 1 ELSE 0 END", cn))
                    if (Convert.ToInt32(chk.ExecuteScalar()) != 1) return dt;

                using (var cmd = new SqlCommand(@"SELECT P.*,
    CASE WHEN P.ContactoId IS NULL THEN N'General del cliente'
         WHEN CO.sec IS NOT NULL AND CO.estado = 1 THEN CO.nombre
         WHEN CO.sec IS NOT NULL THEN CO.nombre + N' (contacto retirado)'
         ELSE N'Contacto #' + CONVERT(nvarchar(20), P.ContactoId) + N' (no vigente)' END AS AlcanceNombre,
    ISNULL(NULLIF(U.usu_nombre, N''), N'Usuario') AS UsuarioRegistroNombre
FROM dbo.Xperticia360Preferencia P
LEFT JOIN dbo.GTCONTACTOS CO ON CO.sec = P.ContactoId AND CO.idCliente = P.ClienteId
LEFT JOIN dbo.Usuario U ON U.usu_secuencial = P.UsuarioRegistroId
WHERE P.ClienteId=@cliente AND P.Estado='VIGENTE'
ORDER BY CASE WHEN P.ContactoId IS NULL THEN 0 ELSE 1 END, P.Id DESC;", cn))
                using (var da = new SqlDataAdapter(cmd))
                {
                    cmd.Parameters.Add("@cliente", SqlDbType.Int).Value = clienteId;
                    da.Fill(dt);
                }
            }
            return dt;
        }

        internal static DataTable ListarHistorial(HttpSessionState sesion, int clienteId)
        {
            return Cliente360Autorizacion.Ejecutar(sesion, clienteId, (cn, tx, usuario, perfil) => {
                if (!TablaExiste(cn, tx)) return new DataTable();
                using (var cmd = new SqlCommand(@"SELECT P.*,
    CASE WHEN P.ContactoId IS NULL THEN N'General del cliente'
         WHEN CO.sec IS NOT NULL THEN CO.nombre
         ELSE N'Contacto #' + CONVERT(nvarchar(20), P.ContactoId) END AS AlcanceNombre,
    ISNULL(NULLIF(U1.usu_nombre, N''), N'Usuario') AS UsuarioRegistroNombre,
    ISNULL(NULLIF(U2.usu_nombre, N''), N'') AS UsuarioCierreNombre
FROM dbo.Xperticia360Preferencia P
LEFT JOIN dbo.GTCONTACTOS CO ON CO.sec = P.ContactoId AND CO.idCliente = P.ClienteId
LEFT JOIN dbo.Usuario U1 ON U1.usu_secuencial = P.UsuarioRegistroId
LEFT JOIN dbo.Usuario U2 ON U2.usu_secuencial = P.UsuarioCierreId
WHERE P.ClienteId=@cliente
ORDER BY P.Id DESC;", cn, tx))
                using (var da = new SqlDataAdapter(cmd))
                {
                    cmd.Parameters.Add("@cliente", SqlDbType.Int).Value = clienteId;
                    var dt = new DataTable();
                    da.Fill(dt);
                    return dt;
                }
            });
        }

        private static bool TablaExiste(SqlConnection cn, SqlTransaction tx)
        {
            using (var cmd = new SqlCommand("SELECT CASE WHEN OBJECT_ID(N'dbo.Xperticia360Preferencia', N'U') IS NOT NULL THEN 1 ELSE 0 END", cn, tx))
                return Convert.ToInt32(cmd.ExecuteScalar()) == 1;
        }

        private static void ExigirTabla(SqlConnection cn, SqlTransaction tx)
        {
            if (!TablaExiste(cn, tx))
                throw new InvalidOperationException("Falta instalar la tabla de preferencias (script 016) en la base de datos.");
        }

        private static DataRow LeerPorId(SqlConnection cn, SqlTransaction tx, int clienteId, int id)
        {
            using (var cmd = new SqlCommand("SELECT * FROM dbo.Xperticia360Preferencia WHERE Id=@id AND ClienteId=@cliente", cn, tx))
            using (var da = new SqlDataAdapter(cmd))
            {
                cmd.Parameters.Add("@id", SqlDbType.Int).Value = id;
                cmd.Parameters.Add("@cliente", SqlDbType.Int).Value = clienteId;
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
