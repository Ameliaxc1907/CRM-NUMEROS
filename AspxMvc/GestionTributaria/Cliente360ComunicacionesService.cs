using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.Globalization;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using System.Web;

namespace AspxMvc.GestionTributaria
{
    internal static class Cliente360ComunicacionesService
    {
        private static readonly Regex RxBloquesPeligrosos = new Regex(@"<\s*(script|style|iframe|object|embed|svg|xml|noscript|template)\b[^>]*>[\s\S]*?<\s*/\s*\1\s*>", RegexOptions.IgnoreCase | RegexOptions.Compiled);
        private static readonly Regex RxSalto = new Regex(@"<\s*/\s*(p|div|h[1-6]|li|tr|blockquote)\s*>|<\s*br\s*/?\s*>", RegexOptions.IgnoreCase | RegexOptions.Compiled);
        private static readonly Regex RxEtiqueta = new Regex(@"<[^>]+>", RegexOptions.Compiled);
        private static readonly Regex RxMultiEspacios = new Regex(@"[ \t]{2,}", RegexOptions.Compiled);
        private static readonly Regex RxMultiSaltos = new Regex(@"\n{3,}", RegexOptions.Compiled);

        private static string CadenaConexion()
        {
            return ConfigurationManager.ConnectionStrings["DB_9AE444_facturacionAvConnectionString"].ConnectionString;
        }

        internal static void DetectarModulos(out bool tieneCrm, out bool tieneServ)
        {
            using (var cn = new SqlConnection(CadenaConexion()))
            {
                cn.Open();
                tieneCrm = ModuloCrmDisponible(cn, null);
                tieneServ = ModuloServicioDisponible(cn, null);
            }
        }

        internal static bool ModuloCrmDisponible(SqlConnection cn, SqlTransaction tx)
        {
            return TablaConColumnas(cn, tx, "GTCrmInteracciones", "Id,IdOportunidad,IdUsuario,TipoInteraccion,Destinatario,Asunto,Mensaje,EstadoEnvio,ArchivosAdjuntos,FechaRegistro")
                && TablaConColumnas(cn, tx, "ComercialOportunidad", "Id,ClienteId");
        }

        internal static bool ModuloServicioDisponible(SqlConnection cn, SqlTransaction tx)
        {
            return TablaConColumnas(cn, tx, "ServicioClienteInteracciones", "Id,IdSeguimiento,IdUsuario,TipoInteraccion,Destinatario,Asunto,Mensaje,EstadoEnvio,ArchivosAdjuntos,FechaRegistro")
                && TablaConColumnas(cn, tx, "ServicioClienteSeguimiento", "Id,ClienteId");
        }

        private static bool TablaConColumnas(SqlConnection cn, SqlTransaction tx, string tabla, string columnas)
        {
            using (var cmd = new SqlCommand("SELECT OBJECT_ID(N'dbo.' + @tabla, N'U')", cn, tx))
            {
                cmd.Parameters.Add("@tabla", SqlDbType.NVarChar, 128).Value = tabla;
                object id = cmd.ExecuteScalar();
                if (id == null || id == DBNull.Value) return false;
            }
            foreach (string col in columnas.Split(','))
            {
                using (var cmd = new SqlCommand("SELECT COL_LENGTH(N'dbo.' + @tabla, @col)", cn, tx))
                {
                    cmd.Parameters.Add("@tabla", SqlDbType.NVarChar, 128).Value = tabla;
                    cmd.Parameters.Add("@col", SqlDbType.NVarChar, 128).Value = col.Trim();
                    object len = cmd.ExecuteScalar();
                    if (len == null || len == DBNull.Value) return false;
                }
            }
            return true;
        }

        internal static DataTable Listar(int clienteId)
        {
            var resultado = new DataTable();
            if (clienteId <= 0) return resultado;

            using (var cn = new SqlConnection(CadenaConexion()))
            {
                cn.Open();
                bool tieneCrm = ModuloCrmDisponible(cn, null);
                bool tieneServ = ModuloServicioDisponible(cn, null);
                if (!tieneCrm && !tieneServ) return resultado;

                var partes = new List<string>();
                if (tieneCrm)
                {
                    partes.Add(@"SELECT 'CRM' AS ModuloOrigen, I.Id AS OrigenId, O.Id AS ReferenciaId,
                        I.TipoInteraccion, I.Destinatario, I.Asunto, I.Mensaje, I.EstadoEnvio,
                        I.ArchivosAdjuntos, I.FechaRegistro, I.IdUsuario,
                        ISNULL(NULLIF(U.usu_nombre, ''), 'Sistema') AS UsuarioNombre,
                        N'Oportunidad #' + CONVERT(nvarchar(20), O.Id) AS ContextoModulo
                    FROM dbo.GTCrmInteracciones I
                    JOIN dbo.ComercialOportunidad O ON O.Id = I.IdOportunidad
                    LEFT JOIN dbo.Usuario U ON U.usu_secuencial = I.IdUsuario
                    WHERE O.ClienteId = @cliente");
                }
                if (tieneServ)
                {
                    partes.Add(@"SELECT 'SERVICIO_CLIENTE' AS ModuloOrigen, I.Id AS OrigenId, S.Id AS ReferenciaId,
                        I.TipoInteraccion, I.Destinatario, I.Asunto, I.Mensaje, I.EstadoEnvio,
                        I.ArchivosAdjuntos, I.FechaRegistro, I.IdUsuario,
                        ISNULL(NULLIF(U.usu_nombre, ''), 'Sistema') AS UsuarioNombre,
                        N'Seguimiento #' + CONVERT(nvarchar(20), S.Id) AS ContextoModulo
                    FROM dbo.ServicioClienteInteracciones I
                    JOIN dbo.ServicioClienteSeguimiento S ON S.Id = I.IdSeguimiento
                    LEFT JOIN dbo.Usuario U ON U.usu_secuencial = I.IdUsuario
                    WHERE S.ClienteId = @cliente");
                }

                string sql = string.Join("\nUNION ALL\n", partes) + "\nORDER BY FechaRegistro DESC, OrigenId DESC;";
                using (var cmd = new SqlCommand(sql, cn))
                using (var da = new SqlDataAdapter(cmd))
                {
                    cmd.Parameters.Add("@cliente", SqlDbType.Int).Value = clienteId;
                    da.Fill(resultado);
                }
            }

            resultado.Columns.Add("MensajeSeguro", typeof(string));
            resultado.Columns.Add("DocumentoVisorUrl", typeof(string));
            foreach (DataRow row in resultado.Rows)
            {
                row["Asunto"] = SanearContenidoCorreo(Convert.ToString(row["Asunto"]));
                row["MensajeSeguro"] = SanearContenidoCorreo(Convert.ToString(row["Mensaje"]));
                string adj = Convert.ToString(row["ArchivosAdjuntos"]);
                if (!string.IsNullOrWhiteSpace(adj))
                {
                    string mod = Convert.ToString(row["ModuloOrigen"]);
                    string idStr = Convert.ToString(row["OrigenId"], CultureInfo.InvariantCulture);
                    row["DocumentoVisorUrl"] = "~/GestionTributaria/Cliente360Documento.ashx?origen="
                        + HttpUtility.UrlEncode(mod) + "&id=" + HttpUtility.UrlEncode(idStr);
                }
                else
                {
                    row["DocumentoVisorUrl"] = string.Empty;
                }
            }
            return resultado;
        }

        internal static string SanearContenidoCorreo(string contenido)
        {
            if (string.IsNullOrWhiteSpace(contenido)) return string.Empty;

            string texto = RxBloquesPeligrosos.Replace(contenido, string.Empty);
            texto = RxSalto.Replace(texto, "\n");
            texto = RxEtiqueta.Replace(texto, string.Empty);
            texto = WebUtility.HtmlDecode(texto);
            texto = texto.Replace('\u00A0', ' ').Replace("\r\n", "\n").Replace('\r', '\n');

            var lineas = texto.Split('\n');
            var sb = new StringBuilder(texto.Length);
            for (int i = 0; i < lineas.Length; i++)
            {
                string linea = RxMultiEspacios.Replace(lineas[i], " ").Trim();
                if (i > 0) sb.Append('\n');
                sb.Append(linea);
            }
            return RxMultiSaltos.Replace(sb.ToString(), "\n\n").Trim();
        }

        internal static bool EsReflejoDuplicado(string tipoAtencion, string comentario, bool tieneCrm, bool tieneServicio)
        {
            if (string.IsNullOrWhiteSpace(tipoAtencion) || string.IsNullOrWhiteSpace(comentario)) return false;
            if (!tipoAtencion.StartsWith("Interacción registrada:", StringComparison.OrdinalIgnoreCase)) return false;
            if (tieneCrm && comentario.StartsWith("Oportunidad #", StringComparison.OrdinalIgnoreCase)) return true;
            if (tieneServicio && comentario.StartsWith("Seguimiento #", StringComparison.OrdinalIgnoreCase)) return true;
            return false;
        }
    }
}
