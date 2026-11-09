using System;
using System.Configuration;
using System.Data.SqlClient;
using System.Web.SessionState;

namespace AspxMvc.Clases
{
    public static class CobranzaAuthorization
    {
        private const int TipoUsuarioAdministrador = 1;
        private const int TipoUsuarioCoordinadorComercial = 2;
        private const int TipoUsuarioComercial = 3;
        private const int TipoUsuarioCobranza = 14;
        private const string ConnectionName = "DB_9AE444_facturacionAvConnectionString";

        public static bool PuedeGestionar(HttpSessionState session)
        {
            int tipoUsuario = LeerEntero(session, "tipouser");
            return tipoUsuario == TipoUsuarioAdministrador || tipoUsuario == TipoUsuarioCobranza;
        }

        internal static bool PuedeCobrarEnComercial(HttpSessionState session)
        {
            if (session == null || session["userName"] == null || LeerEntero(session, "userId") <= 0)
                return false;

            int perfil = LeerEntero(session, "tipouser");
            return perfil == TipoUsuarioAdministrador
                || ((perfil == TipoUsuarioCoordinadorComercial || perfil == TipoUsuarioComercial)
                    && string.Equals(Convert.ToString(session["modulo"]), "COMERCIAL", StringComparison.OrdinalIgnoreCase));
        }

        public static bool PuedeVer(HttpSessionState session, string url)
        {
            if (session == null || session["userName"] == null)
                return false;

            if (PuedeGestionar(session))
                return true;

            int usuarioId = LeerEntero(session, "userId");
            if (usuarioId <= 0 || string.IsNullOrWhiteSpace(url))
                return false;

            const string sql = @"SELECT COUNT(1)
                                 FROM dbo.MENU menu
                                 INNER JOIN dbo.MENUACCESO acceso ON acceso.mac_idmenu = menu.id
                                 WHERE acceso.mac_idUser = @UsuarioId
                                   AND menu.tipo = 'COBRANZA'
                                   AND REPLACE(ISNULL(menu.url, ''), '~', '') = REPLACE(@Url, '~', '')";

            string connectionString = ConfigurationManager.ConnectionStrings[ConnectionName].ConnectionString;
            using (SqlConnection connection = new SqlConnection(connectionString))
            using (SqlCommand command = new SqlCommand(sql, connection))
            {
                command.Parameters.AddWithValue("@UsuarioId", usuarioId);
                command.Parameters.AddWithValue("@Url", url.Trim());
                connection.Open();
                return Convert.ToInt32(command.ExecuteScalar()) > 0;
            }
        }

        private static int LeerEntero(HttpSessionState session, string key)
        {
            int resultado;
            return session != null && int.TryParse(Convert.ToString(session[key]), out resultado) ? resultado : 0;
        }
    }
}
