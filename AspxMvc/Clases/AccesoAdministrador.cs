using System;
using System.Data;
using System.Linq;
using System.Web;

namespace AspxMvc.Clases
{
    public static class AccesoAdministrador
    {
        public const int TipoUsuarioAdministrador = 1;
        public const int TipoUsuarioGerenciaGeneral = 13;
        public const string ConsultaUsuariosActivos = "SELECT usu_nombre,usu_secuencial FROM Usuario WHERE usu_estado='A' ORDER BY usu_nombre";

        public static bool Actual
        {
            get
            {
                return TienePerfilEnSesion(TipoUsuarioAdministrador);
            }
        }

        public static bool PuedeGestionarNegociaciones
        {
            get
            {
                return TienePerfilEnSesion(TipoUsuarioAdministrador)
                    || TienePerfilEnSesion(TipoUsuarioGerenciaGeneral);
            }
        }

        private static bool TienePerfilEnSesion(int tipoPerfil)
        {
            var sesion = HttpContext.Current == null ? null : HttpContext.Current.Session;
            int usuario, perfil;
            return sesion != null && !string.IsNullOrWhiteSpace(Convert.ToString(sesion["userName"]))
                && int.TryParse(Convert.ToString(sesion["userId"]), out usuario) && usuario > 0
                && int.TryParse(Convert.ToString(sesion["tipouser"]), out perfil) && perfil == tipoPerfil;
        }

        public static bool EsAdministrador(Datos.DB_9AE444_facturacionAvEntities db, int usuario)
        {
            return usuario > 0 && db.Usuario.Any(u => u.usu_secuencial == usuario && u.usu_estado == "A" && u.tipoUsuario == TipoUsuarioAdministrador);
        }

        public static DataTable UsuariosActivos(params int[] perfiles)
        {
            using (var db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                var usuarios = db.Usuario.Where(u => u.usu_estado == "A");
                if (!Actual && perfiles != null && perfiles.Length > 0)
                    usuarios = usuarios.Where(u => perfiles.Contains(u.tipoUsuario ?? 0));
                var tabla = new DataTable();
                tabla.Columns.Add("usu_nombre", typeof(string));
                tabla.Columns.Add("usu_secuencial", typeof(int));
                foreach (var usuario in usuarios.OrderBy(u => u.usu_nombre)
                    .Select(u => new { u.usu_nombre, u.usu_secuencial }).ToList())
                    tabla.Rows.Add(usuario.usu_nombre, usuario.usu_secuencial);
                return tabla;
            }
        }
    }
}
