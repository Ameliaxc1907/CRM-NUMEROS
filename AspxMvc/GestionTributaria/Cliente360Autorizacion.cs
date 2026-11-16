using System;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.Web.SessionState;
using AspxMvc.Clases;

namespace AspxMvc.GestionTributaria
{
    // Clasificación segura para que el visor conserve HTTP 503 ante fallos de datos.
    internal sealed class Cliente360PersistenciaException : InvalidOperationException
    {
        internal Cliente360PersistenciaException()
            : base("No se pudo completar la operación. No se guardaron cambios; revise los datos o inténtelo nuevamente.") { }
    }

    // Las notas comparten el acceso actual de Cliente 360: usuarios internos activos,
    // sobre clientes activos. Las restricciones documentales siguen en su repositorio.
    internal static class Cliente360Autorizacion
    {
        internal const string Denegado = "El registro no está disponible o no tiene permiso para esta operación.";
        internal static string Cadena { get { return ConfigurationManager.ConnectionStrings["DB_9AE444_facturacionAvConnectionString"].ConnectionString; } }

        internal static int UsuarioSesion(HttpSessionState sesion)
        {
            int usuario;
            if (sesion == null || string.IsNullOrWhiteSpace(Convert.ToString(sesion["userName"]))
                || !int.TryParse(Convert.ToString(sesion["userId"]), out usuario) || usuario <= 0)
                throw new UnauthorizedAccessException("La sesión venció. Inicie sesión nuevamente.");
            return usuario;
        }

        internal static T Ejecutar<T>(HttpSessionState sesion, int cliente, Func<SqlConnection, SqlTransaction, int, int, T> accion)
        {
            int usuario = UsuarioSesion(sesion);
            try
            {
                using (var cn = new SqlConnection(Cadena))
                {
                    cn.Open();
                    using (var tx = cn.BeginTransaction(IsolationLevel.Serializable))
                    {
                        int perfil = ExigirContexto(cn, tx, usuario, cliente);
                        T resultado = accion(cn, tx, usuario, perfil);
                        tx.Commit();
                        return resultado;
                    }
                }
            }
            catch (SqlException ex)
            {
                System.Diagnostics.Trace.TraceWarning("Cliente 360: error SQL {0}.", ex.Number);
                throw new Cliente360PersistenciaException();
            }
        }

        internal static int ExigirContexto(SqlConnection cn, SqlTransaction tx, int usuario, int cliente)
        {
            using (var cmd = new SqlCommand(@"SELECT ISNULL(U.tipoUsuario,0) FROM dbo.Usuario U WITH(HOLDLOCK)
JOIN dbo.CLIENTES C WITH(HOLDLOCK) ON C.codCliente=@cliente AND C.estado='A'
WHERE U.usu_secuencial=@usuario AND U.usu_estado='A'", cn, tx))
            {
                cmd.Parameters.Add("@usuario", SqlDbType.Int).Value = usuario;
                cmd.Parameters.Add("@cliente", SqlDbType.Int).Value = cliente;
                object perfil = cmd.ExecuteScalar();
                if (perfil == null) throw new UnauthorizedAccessException(Denegado);
                return Convert.ToInt32(perfil);
            }
        }

        internal static void ExigirAutor(int usuario, int perfil, int autor)
        {
            if (usuario != autor && perfil != AccesoAdministrador.TipoUsuarioAdministrador)
                throw new UnauthorizedAccessException(Denegado);
        }

        internal static void ExigirVinculos(SqlConnection cn, SqlTransaction tx, int cliente, int? venta, int? contacto)
        {
            using (var cmd = new SqlCommand(@"SELECT CASE WHEN
 (@venta IS NULL OR EXISTS(SELECT 1 FROM dbo.GTCLIENTESSERVICIOS WITH(HOLDLOCK) WHERE sec=@venta AND idCliente=@cliente))
 AND (@contacto IS NULL OR EXISTS(SELECT 1 FROM dbo.GTCONTACTOS WITH(HOLDLOCK) WHERE sec=@contacto AND idCliente=@cliente AND estado=1))
 THEN 1 ELSE 0 END", cn, tx))
            {
                cmd.Parameters.Add("@cliente", SqlDbType.Int).Value = cliente;
                cmd.Parameters.Add("@venta", SqlDbType.Int).Value = (object)venta ?? DBNull.Value;
                cmd.Parameters.Add("@contacto", SqlDbType.Int).Value = (object)contacto ?? DBNull.Value;
                if (Convert.ToInt32(cmd.ExecuteScalar()) != 1) throw new UnauthorizedAccessException(Denegado);
            }
        }

        // Límites para la integración de Agenda, sin crear/modificar tareas en esta fase.
        internal static void ExigirTarea(HttpSessionState sesion, int cliente, int tarea)
        {
            Ejecutar(sesion, cliente, (cn, tx, usuario, perfil) => {
                using (var cmd = new SqlCommand(@"SELECT COUNT(*) FROM dbo.Tarea WITH(HOLDLOCK) WHERE tar_secuencial=@id
AND (usu_secuencial=@usuario OR usu_asignado=@usuario OR @administrador=1)", cn, tx))
                {
                    cmd.Parameters.Add("@id", SqlDbType.Int).Value = tarea;
                    cmd.Parameters.Add("@usuario", SqlDbType.Int).Value = usuario;
                    cmd.Parameters.Add("@administrador", SqlDbType.Bit).Value = perfil == AccesoAdministrador.TipoUsuarioAdministrador;
                    if (Convert.ToInt32(cmd.ExecuteScalar()) != 1) throw new UnauthorizedAccessException(Denegado);
                }
                return true;
            });
        }

        internal static void ExigirResponsable(HttpSessionState sesion, int cliente, int responsable)
        {
            Ejecutar(sesion, cliente, (cn, tx, usuario, perfil) => {
                using (var cmd = new SqlCommand("SELECT COUNT(*) FROM dbo.Usuario WITH(HOLDLOCK) WHERE usu_secuencial=@id AND usu_estado='A'", cn, tx))
                {
                    cmd.Parameters.Add("@id", SqlDbType.Int).Value = responsable;
                    if (Convert.ToInt32(cmd.ExecuteScalar()) != 1) throw new UnauthorizedAccessException(Denegado);
                }
                return true;
            });
        }

        internal static DataRow ObtenerDocumento(HttpSessionState sesion, int cliente, string origen, long id)
        {
            // La misma consulta que usa el listado: sin aceptar rutas proporcionadas por el navegador.
            return Ejecutar(sesion, cliente, (cn, tx, usuario, perfil) => Cliente360DocumentosService.Obtener(cliente, usuario, origen, id));
        }
    }
}
