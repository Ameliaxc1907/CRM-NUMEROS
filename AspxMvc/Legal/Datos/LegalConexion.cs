using System;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;

namespace AspxMvc.Legal.Datos
{
    /// <summary>
    /// Manejador de base de datos exclusivo y autónomo del Módulo Legal.
    /// No depende ni modifica el Web.config general del proyecto.
    /// </summary>
    public static class LegalConexion
    {
        // Conexión real al servidor SQL Server donde creaste SistemaJuridicoLocal
        private static readonly string CadenaLocal =
            @"Data Source=68.178.204.190;Initial Catalog=SistemaJuridicoLocal;User ID=numericasoft;Password=NumericaEcuador2026$;Connect Timeout=30;";

        public static SqlConnection ObtenerConexion()
        {
            return new SqlConnection(CadenaLocal);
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
    }
}
