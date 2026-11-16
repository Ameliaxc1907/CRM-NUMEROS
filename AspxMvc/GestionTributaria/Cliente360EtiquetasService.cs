using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Linq;
using System.Web.SessionState;
using AspxMvc.Clases;

namespace AspxMvc.GestionTributaria
{
    internal static class Cliente360EtiquetasService
    {
        internal static DataTable ListarCatalogoActivas()
        {
            var dt = new DataTable();
            using (var cn = new SqlConnection(Cliente360Autorizacion.Cadena))
            {
                cn.Open();
                using (var chk = new SqlCommand("SELECT CASE WHEN OBJECT_ID(N'dbo.Xperticia360Etiqueta', N'U') IS NOT NULL THEN 1 ELSE 0 END", cn))
                    if (Convert.ToInt32(chk.ExecuteScalar()) != 1) return dt;

                using (var cmd = new SqlCommand("SELECT Id, Codigo, Nombre FROM dbo.Xperticia360Etiqueta WHERE Activo=1 ORDER BY Nombre ASC", cn))
                using (var da = new SqlDataAdapter(cmd))
                    da.Fill(dt);
            }
            return dt;
        }

        internal static void AsignarAInteraccion(HttpSessionState sesion, int clienteId, int atencionId, IEnumerable<int> etiquetaIds)
        {
            var unicas = (etiquetaIds ?? Enumerable.Empty<int>()).Where(id => id > 0).Distinct().ToList();
            if (unicas.Count == 0) return;

            Cliente360Autorizacion.Ejecutar(sesion, clienteId, (cn, tx, usuario, perfil) => {
                using (var chk = new SqlCommand("SELECT CASE WHEN OBJECT_ID(N'dbo.Xperticia360InteraccionEtiqueta', N'U') IS NOT NULL THEN 1 ELSE 0 END", cn, tx))
                    if (Convert.ToInt32(chk.ExecuteScalar()) != 1)
                        throw new InvalidOperationException("Falta instalar las tablas de etiquetas (script 022).");

                using (var cmd = new SqlCommand("SELECT COUNT(*) FROM dbo.Xperticia360Interaccion WITH(HOLDLOCK) WHERE AtencionId=@a AND ClienteId=@c", cn, tx))
                {
                    cmd.Parameters.Add("@a", SqlDbType.Int).Value = atencionId;
                    cmd.Parameters.Add("@c", SqlDbType.Int).Value = clienteId;
                    if (Convert.ToInt32(cmd.ExecuteScalar()) != 1)
                        throw new UnauthorizedAccessException(Cliente360Autorizacion.Denegado);
                }

                foreach (int etiquetaId in unicas)
                {
                    using (var cmd = new SqlCommand("SELECT COUNT(*) FROM dbo.Xperticia360Etiqueta WHERE Id=@e AND Activo=1", cn, tx))
                    {
                        cmd.Parameters.Add("@e", SqlDbType.Int).Value = etiquetaId;
                        if (Convert.ToInt32(cmd.ExecuteScalar()) != 1)
                            throw new InvalidOperationException("Una etiqueta seleccionada no existe o está inactiva.");
                    }
                    using (var cmd = new SqlCommand(@"IF NOT EXISTS(SELECT 1 FROM dbo.Xperticia360InteraccionEtiqueta WHERE AtencionId=@a AND EtiquetaId=@e)
INSERT INTO dbo.Xperticia360InteraccionEtiqueta(AtencionId, ClienteId, EtiquetaId, UsuarioId)
VALUES(@a, @c, @e, @u);", cn, tx))
                    {
                        cmd.Parameters.Add("@a", SqlDbType.Int).Value = atencionId;
                        cmd.Parameters.Add("@c", SqlDbType.Int).Value = clienteId;
                        cmd.Parameters.Add("@e", SqlDbType.Int).Value = etiquetaId;
                        cmd.Parameters.Add("@u", SqlDbType.Int).Value = usuario;
                        cmd.ExecuteNonQuery();
                    }
                }
                return true;
            });
        }

        internal static DataRow CrearEtiquetaCatalogo(HttpSessionState sesion, string nombre)
        {
            nombre = string.IsNullOrWhiteSpace(nombre) ? null : nombre.Trim();
            if (nombre == null || nombre.Length > 80)
                throw new InvalidOperationException("El nombre de la etiqueta es obligatorio (máx. 80 caracteres).");

            string codigo = new string(nombre.ToUpperInvariant().Where(c => char.IsLetterOrDigit(c) || c == ' ').ToArray()).Replace(' ', '_');
            if (codigo.Length > 40) codigo = codigo.Substring(0, 40);
            if (string.IsNullOrWhiteSpace(codigo))
                throw new InvalidOperationException("El nombre de la etiqueta no es válido.");

            return Cliente360Autorizacion.Ejecutar(sesion, 1, (cn, tx, usuario, perfil) => {
                if (perfil != AccesoAdministrador.TipoUsuarioAdministrador)
                    throw new UnauthorizedAccessException("Solo administración puede agregar etiquetas al catálogo.");

                int id;
                using (var cmd = new SqlCommand(@"IF EXISTS(SELECT 1 FROM dbo.Xperticia360Etiqueta WHERE Codigo=@cod)
    SELECT Id FROM dbo.Xperticia360Etiqueta WHERE Codigo=@cod;
ELSE BEGIN
    INSERT INTO dbo.Xperticia360Etiqueta(Codigo, Nombre) VALUES(@cod, @nom);
    SELECT CONVERT(int, SCOPE_IDENTITY());
END;", cn, tx))
                {
                    cmd.Parameters.Add("@cod", SqlDbType.VarChar, 40).Value = codigo;
                    cmd.Parameters.Add("@nom", SqlDbType.NVarChar, 80).Value = nombre;
                    id = Convert.ToInt32(cmd.ExecuteScalar());
                }

                using (var cmd = new SqlCommand("SELECT Id, Codigo, Nombre FROM dbo.Xperticia360Etiqueta WHERE Id=@id", cn, tx))
                using (var da = new SqlDataAdapter(cmd))
                {
                    cmd.Parameters.Add("@id", SqlDbType.Int).Value = id;
                    var dt = new DataTable();
                    da.Fill(dt);
                    return dt.Rows[0];
                }
            });
        }
    }
}
