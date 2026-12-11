using System;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;

namespace AspxMvc.Legal.Datos
{
    /// <summary>Conexión del módulo legal a la base de datos del CRM.</summary>
    public static class LegalConexion
    {
        public static SqlConnection ObtenerConexion()
        {
            return new SqlConnection(ConfigurationManager.ConnectionStrings["TFacturacionConnectionString1"].ConnectionString);
        }

        public static DataTable EjecutarConsulta(string querySql, SqlParameter[] parametros = null)
        {
            DataTable tabla = new DataTable();

            using (SqlConnection con = ObtenerConexion())
            {
                using (SqlCommand cmd = new SqlCommand(querySql, con))
                {
                    cmd.CommandType = CommandType.Text;
                    if (parametros != null && parametros.Length > 0)
                    {
                        cmd.Parameters.AddRange(parametros);
                    }

                    using (SqlDataAdapter da = new SqlDataAdapter(cmd))
                    {
                        da.Fill(tabla);
                    }
                }
            }

            return tabla;
        }

        public static int EjecutarComando(string querySql, SqlParameter[] parametros = null)
        {
            int filas = 0;

            using (SqlConnection con = ObtenerConexion())
            {
                using (SqlCommand cmd = new SqlCommand(querySql, con))
                {
                    cmd.CommandType = CommandType.Text;
                    if (parametros != null && parametros.Length > 0)
                    {
                        cmd.Parameters.AddRange(parametros);
                    }

                    con.Open();
                    filas = cmd.ExecuteNonQuery();
                }
            }

            return filas;
        }

        public static object EjecutarEscalar(string querySql, SqlParameter[] parametros = null)
        {
            object resultado = null;

            using (SqlConnection con = ObtenerConexion())
            {
                using (SqlCommand cmd = new SqlCommand(querySql, con))
                {
                    cmd.CommandType = CommandType.Text;
                    if (parametros != null && parametros.Length > 0)
                    {
                        cmd.Parameters.AddRange(parametros);
                    }

                    con.Open();
                    resultado = cmd.ExecuteScalar();
                }
            }

            return resultado;
        }

        /// <summary>Resuelve el servidor IMAP/SMTP según el dominio del correo, usando la configuración por defecto como respaldo.</summary>
        public static void ResolverServidorCorreo(string correo, string defaultImapHost, int defaultImapPort, string defaultSmtpHost, int defaultSmtpPort,
            out string imapHost, out int imapPort, out string smtpHost, out int smtpPort)
        {
            imapHost = (defaultImapHost ?? "").Trim();
            imapPort = defaultImapPort > 0 ? defaultImapPort : 993;
            smtpHost = string.IsNullOrWhiteSpace(defaultSmtpHost) ? imapHost : defaultSmtpHost.Trim();
            smtpPort = defaultSmtpPort > 0 ? defaultSmtpPort : 465;

            string c = (correo ?? "").Trim().ToLowerInvariant();
            int at = c.LastIndexOf('@');
            if (at < 0 || at == c.Length - 1) return;
            string dom = c.Substring(at + 1);

            if (dom == "gmail.com" || dom == "googlemail.com")
            {
                imapHost = "imap.gmail.com"; imapPort = 993;
                smtpHost = "smtp.gmail.com"; smtpPort = 465;
            }
            else if (dom == "outlook.com" || dom == "hotmail.com" || dom == "live.com" || dom == "msn.com")
            {
                imapHost = "outlook.office365.com"; imapPort = 993;
                smtpHost = "smtp-mail.outlook.com"; smtpPort = 587;
            }
            else if (dom == "yahoo.com" || dom == "yahoo.es")
            {
                imapHost = "imap.mail.yahoo.com"; imapPort = 993;
                smtpHost = "smtp.mail.yahoo.com"; smtpPort = 465;
            }
            else if (string.IsNullOrEmpty(imapHost) || !imapHost.EndsWith("." + dom, StringComparison.OrdinalIgnoreCase))
            {
                imapHost = "mail." + dom;
                smtpHost = "mail." + dom;
            }
        }
    }
}
