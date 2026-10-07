using System;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.Linq;
using System.Web.Configuration;
using System.Web.Hosting;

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
                bool activo;
                return bool.TryParse(ajuste == null ? null : ajuste.Value, out activo) && activo;
            }
        }

        internal static bool Pendiente(int usuarioId)
        {
            using (var db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                // Los ingresos existentes siguen funcionando hasta instalar la migración manual.
                return db.Database.SqlQuery<bool>(@"
                DECLARE @pendiente bit = 0;
                IF COL_LENGTH('dbo.Usuario', 'CambioPasswordPendiente') IS NOT NULL
                    EXEC sys.sp_executesql
                        N'SELECT @pendiente = CambioPasswordPendiente FROM dbo.Usuario WHERE usu_secuencial = @usuario AND usu_estado = ''A''',
                        N'@usuario int, @pendiente bit OUTPUT', @usuario, @pendiente OUTPUT;
                SELECT @pendiente;", new SqlParameter("@usuario", usuarioId)).Single();
            }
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
                UPDATE dbo.Usuario
                   SET usu_usuPassword = @nueva, CambioPasswordPendiente = 0
                 WHERE usu_secuencial = @usuario AND usu_estado = 'A'
                   AND usu_usuPassword = @actual AND CambioPasswordPendiente = 1;",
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
