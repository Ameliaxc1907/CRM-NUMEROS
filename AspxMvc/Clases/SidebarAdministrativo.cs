using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.Linq;
using System.Web;

namespace AspxMvc.Clases
{
    public static class SidebarAdministrativo
    {
        private static readonly object RegistroLock = new object();
        private static bool registrado;
        private const string Ruta = "rrhh/asistenciaadmin.aspx";
        private static readonly string[] Accesos =
        {
            "tab-personal", "tab-horarios/horarios-diario", "tab-horarios/horarios-reportes",
            "tab-horarios/horarios-auditoria", "tab-horarios/horarios-config", "tab-parametros",
            "tab-gerencial", "tab-vacaciones", "tab-vestimenta", "tab-eventos", "tab-multas",
            "tab-rol-pagos", "tab-reportes", "tab-ficha", "configurar-espacio"
        };

        private static SqlConnection Conexion()
        {
            var configuracion = ConfigurationManager.ConnectionStrings["DB_9AE444_facturacionAvConnectionString"]
                ?? ConfigurationManager.ConnectionStrings["TFacturacionConnectionString1"];
            if (configuracion == null) throw new ConfigurationErrorsException("No existe una conexión para el sidebar.");
            return new SqlConnection(configuracion.ConnectionString);
        }

        // Solo concede los accesos nuevos a Administrativo; no repone permisos retirados posteriormente.
        internal const string RegistroSql = @"
DECLARE @base int;
SELECT @base=ISNULL(MAX(id),0) FROM dbo.MENU WITH (UPDLOCK,HOLDLOCK);
DECLARE @menus TABLE (orden int, descripcion varchar(100), url varchar(300), horario bit);
INSERT @menus VALUES
(1,'DASHBOARD','~/rrhh/AsistenciaAdmin.aspx?tab=tab-personal',0),
(2,'CONFIGURAR ESPACIO','~/ConfigurarEspacio',0),
(3,'HORARIOS','~/rrhh/AsistenciaAdmin.aspx?tab=tab-horarios',0),
(4,'CONTROL DIARIO','~/rrhh/AsistenciaAdmin.aspx?tab=tab-horarios&subtab=horarios-diario',1),
(5,'REPORTES DE HORARIOS','~/rrhh/AsistenciaAdmin.aspx?tab=tab-horarios&subtab=horarios-reportes',1),
(6,'AUDITORÍA','~/rrhh/AsistenciaAdmin.aspx?tab=tab-horarios&subtab=horarios-auditoria',1),
(7,'HORARIO REGULAR Y ESPECIAL','~/rrhh/AsistenciaAdmin.aspx?tab=tab-horarios&subtab=horarios-config',1),
(8,'PARÁMETROS GLOBALES','~/rrhh/AsistenciaAdmin.aspx?tab=tab-parametros',1),
(9,'DASHBOARD GERENCIAL','~/rrhh/AsistenciaAdmin.aspx?tab=tab-gerencial',1),
(10,'VACACIONES','~/rrhh/AsistenciaAdmin.aspx?tab=tab-vacaciones',0),
(11,'VESTIMENTA','~/rrhh/AsistenciaAdmin.aspx?tab=tab-vestimenta',0),
(12,'EVENTOS','~/rrhh/AsistenciaAdmin.aspx?tab=tab-eventos',0),
(13,'MULTAS','~/rrhh/AsistenciaAdmin.aspx?tab=tab-multas',0),
(14,'ROL DE PAGOS','~/rrhh/AsistenciaAdmin.aspx?tab=tab-rol-pagos',0),
(15,'REPORTES','~/rrhh/AsistenciaAdmin.aspx?tab=tab-reportes',0),
(16,'FICHA PERSONAL','~/rrhh/AsistenciaAdmin.aspx?tab=tab-ficha',0);
DECLARE @horarios int;
SELECT @horarios=id FROM dbo.MENU WHERE tipo IN ('RRHH','ADMINISTRATIVO') AND LOWER(LTRIM(RTRIM(url)))='~/rrhh/asistenciaadmin.aspx?tab=tab-horarios';
IF @horarios IS NULL SET @horarios=@base+3;
DECLARE @nuevos TABLE(id int);
INSERT dbo.MENU (id,padre,descripcion,url,padreArbol,tipo)
OUTPUT inserted.id INTO @nuevos
SELECT @base+orden, CASE WHEN horario=1 THEN @horarios ELSE NULL END,
       descripcion,url,CASE WHEN horario=1 THEN @horarios ELSE 0 END,'RRHH'
FROM @menus M WHERE NOT EXISTS (SELECT 1 FROM dbo.MENU E WHERE E.tipo IN ('RRHH','ADMINISTRATIVO') AND LOWER(LTRIM(RTRIM(E.url)))=LOWER(M.url));
INSERT dbo.PERFILES(idPerfil,idMenu)
SELECT T.idTipoUsuario,N.id FROM @nuevos N CROSS JOIN dbo.USUARIOTIPO T
WHERE T.idTipoUsuario=7 AND NOT EXISTS (SELECT 1 FROM dbo.PERFILES P WHERE P.idPerfil=T.idTipoUsuario AND P.idMenu=N.id);
INSERT dbo.MENUACCESO(mac_idUser,mac_idmenu)
SELECT U.usu_secuencial,N.id FROM dbo.Usuario U CROSS JOIN @nuevos N
WHERE U.tipoUsuario=7 AND EXISTS (SELECT 1 FROM dbo.MENUACCESO A WHERE A.mac_idUser=U.usu_secuencial)
AND NOT EXISTS (SELECT 1 FROM dbo.MENUACCESO A WHERE A.mac_idUser=U.usu_secuencial AND A.mac_idmenu=N.id);";

        public static void RegistrarMenus()
        {
            lock (RegistroLock)
            {
                if (registrado) return;
                using (var conexion = Conexion())
                {
                    conexion.Open();
                    using (var transaccion = conexion.BeginTransaction(IsolationLevel.Serializable))
                    using (var comando = new SqlCommand(RegistroSql, conexion, transaccion))
                    {
                        comando.ExecuteNonQuery();
                        transaccion.Commit();
                    }
                }
                registrado = true;
            }
        }

        internal const string PermisosSql = @"SELECT M.url FROM dbo.MENU M
WHERE M.tipo IN ('RRHH','ADMINISTRATIVO')
AND (@perfil=1
 OR (EXISTS (SELECT 1 FROM dbo.MENUACCESO A WHERE A.mac_idUser=@usuario)
     AND EXISTS (SELECT 1 FROM dbo.MENUACCESO A WHERE A.mac_idUser=@usuario AND A.mac_idmenu=M.id))
 OR (NOT EXISTS (SELECT 1 FROM dbo.MENUACCESO A WHERE A.mac_idUser=@usuario)
     AND EXISTS (SELECT 1 FROM dbo.PERFILES P WHERE P.idPerfil=@perfil AND P.idMenu=M.id)))
ORDER BY M.id";

        public static HashSet<string> ObtenerAccesos(int usuario, int perfil)
        {
            RegistrarMenus();
            if (perfil == 1) return new HashSet<string>(Accesos, StringComparer.OrdinalIgnoreCase);
            var accesos = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            using (var conexion = Conexion())
            using (var comando = new SqlCommand(PermisosSql, conexion))
            {
                comando.Parameters.Add("@usuario", SqlDbType.Int).Value = usuario;
                comando.Parameters.Add("@perfil", SqlDbType.Int).Value = perfil;
                conexion.Open();
                using (var lector = comando.ExecuteReader())
                    while (lector.Read())
                    {
                        string clave = ClaveDesdeUrl(Convert.ToString(lector[0]));
                        if (clave != null) accesos.Add(clave);
                    }
            }
            return accesos;
        }

        public static string Clave(string tab, string subtab)
        {
            return tab == "tab-horarios" ? tab + "/" + (string.IsNullOrEmpty(subtab) ? "horarios-diario" : subtab) : tab;
        }

        public static string ClaveDesdeUrl(string url)
        {
            string[] partes = (url ?? string.Empty).Trim().Replace('\\', '/').Split(new[] { '?' }, 2);
            if (partes[0].TrimStart('~', '/').Equals("ConfigurarEspacio", StringComparison.OrdinalIgnoreCase))
                return "configurar-espacio";
            if (partes[0].TrimStart('~', '/').ToLowerInvariant() != Ruta) return null;
            var parametros = HttpUtility.ParseQueryString(partes.Length == 2 ? partes[1] : string.Empty);
            string clave = Clave(parametros["tab"] ?? "tab-personal", parametros["subtab"]);
            return Accesos.Contains(clave, StringComparer.OrdinalIgnoreCase) ? clave : null;
        }

        public static string PrimerAcceso(ISet<string> permitidos)
        {
            return Accesos.FirstOrDefault(permitidos.Contains);
        }

        public static void NormalizarModulo(DataTable menus)
        {
            // MENU.tipo es varchar(10); RRHH identifica el módulo sin alterar el esquema existente.
            menus.Columns["tipo"].MaxLength = -1;
            foreach (DataRow fila in menus.Rows)
                if (string.Equals(Convert.ToString(fila["tipo"]).Trim(), "RRHH", StringComparison.OrdinalIgnoreCase))
                    fila["tipo"] = "ADMINISTRATIVO";
        }
    }
}
