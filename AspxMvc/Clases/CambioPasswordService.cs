using System;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.IO;
using System.Linq;
using System.Web.Configuration;
using System.Web.Hosting;
using System.Xml.Linq;

namespace AspxMvc.Clases
{
    internal static class CambioPasswordService
    {
        internal const string Ruta = "~/PaginasUsuarios/CambiarPassword.aspx";
        internal const string RetornoSesion = "CambioPasswordRetorno";

        internal static bool Activo
        {
            get
            {
                // Abrir la configuración relee appSettings.file sin reciclar la aplicación.
                var configuracion = HostingEnvironment.IsHosted
                    ? WebConfigurationManager.OpenWebConfiguration(HostingEnvironment.ApplicationVirtualPath)
                    : ConfigurationManager.OpenExeConfiguration(ConfigurationUserLevel.None);
                var ajuste = configuracion.AppSettings.Settings["CambioPasswordObligatorioActivo"];
                string valor = ajuste == null ? null : ajuste.Value;
                if (string.IsNullOrWhiteSpace(valor) && HostingEnvironment.IsHosted)
                    valor = LeerValorArchivoExterno();
                bool activo;
                return bool.TryParse(valor, out activo) && activo;
            }
        }

        private static string LeerValorArchivoExterno()
        {
            try
            {
                string ruta = HostingEnvironment.MapPath("~/App_Data/CambioPasswordObligatorio.config");
                if (string.IsNullOrEmpty(ruta) || !File.Exists(ruta))
                    return null;
                XDocument doc = XDocument.Load(ruta);
                XElement nodo = doc.Descendants("add")
                    .FirstOrDefault(e => string.Equals((string)e.Attribute("key"), "CambioPasswordObligatorioActivo", StringComparison.OrdinalIgnoreCase));
                return nodo == null ? null : (string)nodo.Attribute("value");
            }
            catch
            {
                return null;
            }
        }

        internal static bool Pendiente(int usuarioId)
        {
            if (usuarioId <= 0)
                return false;

            using (var db = new Datos.DB_9AE444_facturacionAvEntities())
            using (var cn = new SqlConnection(db.Database.Connection.ConnectionString))
            {
                cn.Open();
                using (var cmd = new SqlCommand(@"
                DECLARE @pendiente bit = 0;
                DECLARE @userName varchar(100) = NULL;
                DECLARE @passwordActual varchar(100) = NULL;
                SELECT @userName = usu_userName, @passwordActual = usu_usuPassword
                  FROM dbo.Usuario
                 WHERE usu_secuencial = @usuario AND usu_estado = 'A';
                IF @userName IS NOT NULL AND COL_LENGTH('dbo.Usuario', 'CambioPasswordPendiente') IS NOT NULL
                    EXEC sys.sp_executesql
                        N'SELECT @pendiente = CambioPasswordPendiente FROM dbo.Usuario WHERE usu_secuencial = @usuario AND usu_estado = ''A''',
                        N'@usuario int, @pendiente bit OUTPUT', @usuario, @pendiente OUTPUT;
                SELECT @pendiente AS Pendiente, @userName AS UserName, @passwordActual AS PasswordActual;", cn))
                {
                    cmd.Parameters.Add("@usuario", SqlDbType.Int).Value = usuarioId;
                    using (var rd = cmd.ExecuteReader())
                    {
                        if (!rd.Read())
                            return false;

                        bool pendiente = !rd.IsDBNull(0) && Convert.ToBoolean(rd.GetValue(0));
                        string userName = rd.IsDBNull(1) ? null : rd.GetString(1);
                        string passwordActual = rd.IsDBNull(2) ? null : rd.GetString(2);
                        if (string.IsNullOrEmpty(userName))
                            return false;
                        if (pendiente)
                            return true;

                        return PasswordIgualAUsuario(userName, passwordActual);
                    }
                }
            }
        }

        private static bool PasswordIgualAUsuario(string userName, string passwordCifrada)
        {
            string usuarioLimpio = (userName ?? string.Empty).Trim();
            if (string.IsNullOrEmpty(usuarioLimpio) || string.IsNullOrEmpty(passwordCifrada))
                return false;

            try
            {
                var en = new Encriptar();
                string clavePlana = (en.DesencriptarCadenaDeCaracteres(passwordCifrada, "perishairport") ?? string.Empty).Trim();
                if (string.Equals(clavePlana, usuarioLimpio, StringComparison.OrdinalIgnoreCase))
                    return true;
            }
            catch
            {
            }

            var administracion = new Administracion();
            return string.Equals(passwordCifrada, administracion.devuelvePass(usuarioLimpio), StringComparison.Ordinal)
                || string.Equals(passwordCifrada, administracion.devuelvePass(usuarioLimpio.ToLowerInvariant()), StringComparison.Ordinal)
                || string.Equals(passwordCifrada, administracion.devuelvePass(usuarioLimpio.ToUpperInvariant()), StringComparison.Ordinal);
        }

        internal static void MarcarPendiente(Datos.DB_9AE444_facturacionAvEntities db, int usuarioId)
        {
            if (!Activo) return;
            if (db.Database.CurrentTransaction == null)
                throw new InvalidOperationException("La contraseña y su estado pendiente deben guardarse en la misma transacción.");
            if (db.Database.ExecuteSqlCommand(@"
                UPDATE dbo.Usuario SET CambioPasswordPendiente = 1 WHERE usu_secuencial = @usuario;",
                new SqlParameter("@usuario", usuarioId)) != 1)
                throw new InvalidOperationException("No se pudo registrar el cambio obligatorio de contraseña.");
        }

        internal static bool CambiarSinActual(int usuarioId, string nueva, string confirmacion, out string error)
        {
            error = string.Empty;
            if (!Activo)
            {
                error = "El cambio obligatorio de contraseña aún no está activado.";
                return false;
            }
            if (usuarioId <= 0)
                error = "Usuario no válido.";
            else if (string.IsNullOrWhiteSpace(nueva) || nueva.Length < 8)
                error = "La clave debe tener mínimo 8 caracteres.";
            else if (!string.Equals(nueva, confirmacion, StringComparison.Ordinal))
                error = "Las contraseñas nuevas no coinciden.";
            if (error.Length > 0) return false;

            var administracion = new Administracion();
            string nuevaCifrada = administracion.devuelvePass(nueva);
            if (nuevaCifrada.Length > 80)
            {
                error = "La contraseña supera el tamaño permitido por el sistema.";
                return false;
            }

            using (var db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                string userName = null;
                string passwordActual = null;
                using (var cn = new SqlConnection(db.Database.Connection.ConnectionString))
                {
                    cn.Open();
                    using (var cmd = new SqlCommand(
                        "SELECT usu_userName, usu_usuPassword FROM dbo.Usuario WHERE usu_secuencial = @usuario AND usu_estado = 'A';", cn))
                    {
                        cmd.Parameters.Add("@usuario", SqlDbType.Int).Value = usuarioId;
                        using (var rd = cmd.ExecuteReader())
                        {
                            if (rd.Read())
                            {
                                userName = rd.IsDBNull(0) ? null : rd.GetString(0);
                                passwordActual = rd.IsDBNull(1) ? null : rd.GetString(1);
                            }
                        }
                    }
                }

                if (string.IsNullOrEmpty(userName))
                {
                    error = "No se pudo cambiar la contraseña. Inténtalo nuevamente.";
                    return false;
                }
                if (string.Equals(nuevaCifrada, passwordActual, StringComparison.Ordinal)
                    || PasswordIgualAUsuario(userName, nuevaCifrada))
                {
                    error = "La nueva contraseña debe ser diferente de la contraseña actual y de tu usuario.";
                    return false;
                }

                int actualizadas = db.Database.ExecuteSqlCommand(@"
                IF COL_LENGTH('dbo.Usuario', 'CambioPasswordPendiente') IS NOT NULL
                    UPDATE dbo.Usuario
                       SET usu_usuPassword = @nueva, CambioPasswordPendiente = 0
                     WHERE usu_secuencial = @usuario AND usu_estado = 'A';
                ELSE
                    UPDATE dbo.Usuario
                       SET usu_usuPassword = @nueva
                     WHERE usu_secuencial = @usuario AND usu_estado = 'A';",
                    new SqlParameter("@usuario", usuarioId),
                    new SqlParameter("@nueva", SqlDbType.VarChar, 80) { Value = nuevaCifrada });

                if (actualizadas != 1)
                {
                    error = "No se pudo cambiar la contraseña. Inténtalo nuevamente.";
                    return false;
                }
            }
            return true;
        }

        internal static bool Cambiar(int usuarioId, string actual, string nueva, string confirmacion, out string error)
        {
            if (!Activo)
            {
                error = "El cambio obligatorio de contraseña aún no está activado.";
                return false;
            }
            return Cambiar(usuarioId, actual, nueva, confirmacion, GuardarCambio, out error);
        }

        internal static bool Cambiar(int usuarioId, string actual, string nueva, string confirmacion,
            Func<int, string, string, int> guardar, out string error)
        {
            error = string.Empty;
            if (usuarioId <= 0 || string.IsNullOrWhiteSpace(actual))
                error = "Ingresa tu contraseña actual.";
            else if (string.IsNullOrWhiteSpace(nueva) || nueva.Length < 8)
                error = "La clave debe tener mínimo 8 caracteres.";
            else if (!string.Equals(nueva, confirmacion, StringComparison.Ordinal))
                error = "Las contraseñas nuevas no coinciden.";
            else if (string.Equals(actual, nueva, StringComparison.Ordinal))
                error = "La nueva contraseña debe ser diferente de la contraseña temporal.";
            if (error.Length > 0) return false;

            var administracion = new Administracion();
            string actualCifrada = administracion.devuelvePass(actual);
            string nuevaCifrada = administracion.devuelvePass(nueva);
            if (nuevaCifrada.Length > 80 || actualCifrada.Length > 80)
            {
                error = "La contraseña supera el tamaño permitido por el sistema.";
                return false;
            }

            if (guardar(usuarioId, actualCifrada, nuevaCifrada) != 1)
            {
                error = "No se pudo cambiar la contraseña. Verifica la contraseña actual e inténtalo nuevamente.";
                return false;
            }
            return true;
        }

        private static int GuardarCambio(int usuarioId, string actualCifrada, string nuevaCifrada)
        {
            using (var db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                return db.Database.ExecuteSqlCommand(@"
                IF COL_LENGTH('dbo.Usuario', 'CambioPasswordPendiente') IS NOT NULL
                    UPDATE dbo.Usuario
                       SET usu_usuPassword = @nueva, CambioPasswordPendiente = 0
                     WHERE usu_secuencial = @usuario AND usu_estado = 'A'
                       AND usu_usuPassword = @actual;
                ELSE
                    UPDATE dbo.Usuario
                       SET usu_usuPassword = @nueva
                     WHERE usu_secuencial = @usuario AND usu_estado = 'A'
                       AND usu_usuPassword = @actual;",
                    new SqlParameter("@usuario", usuarioId),
                    new SqlParameter("@actual", SqlDbType.VarChar, 80) { Value = actualCifrada },
                    new SqlParameter("@nueva", SqlDbType.VarChar, 80) { Value = nuevaCifrada });
            }
        }

        internal static bool EsRutaPermitida(string ruta)
        {
            ruta = (ruta ?? string.Empty).TrimEnd('/');
            if (ruta.EndsWith(".aspx", StringComparison.OrdinalIgnoreCase))
                ruta = ruta.Substring(0, ruta.Length - 5);
            return new[] { "~/PaginasUsuarios/CambiarPassword", "~/PaginasUsuarios/IngresoSistema",
                "~/PaginasUsuarios/IngresoSistema2", "~/Cuenta/Salir", "~/Cuenta/CerrarSesion",
                "~/WebResource.axd", "~/ScriptResource.axd", "~/Telerik.Web.UI.WebResource.axd" }
                .Contains(ruta, StringComparer.OrdinalIgnoreCase);
        }

        internal static bool EsRetornoLocal(string ruta)
        {
            return !string.IsNullOrEmpty(ruta) && ruta.StartsWith("/", StringComparison.Ordinal)
                && !ruta.StartsWith("//", StringComparison.Ordinal) && ruta.IndexOf('\\') < 0
                && !ruta.Any(char.IsControl);
        }
    }
}
