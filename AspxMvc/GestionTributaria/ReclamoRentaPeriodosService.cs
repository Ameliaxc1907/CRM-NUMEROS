using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.Globalization;
using System.Linq;

namespace AspxMvc.GestionTributaria
{
    /// <summary>
    /// Gestiona la validación, normalización y persistencia de múltiples ejercicios fiscales
    /// para solicitudes y ventas de Reclamo de Renta.
    /// </summary>
    public static class ReclamoRentaPeriodosService
    {
        public const int AntiguedadMaximaAnios = 3;

        private static string CadenaConexion
        {
            get
            {
                var conn = ConfigurationManager.ConnectionStrings["DB_9AE444_facturacionAvConnectionString"];
                if (conn != null && !string.IsNullOrWhiteSpace(conn.ConnectionString))
                    return conn.ConnectionString;
                return "Data Source=localhost;Initial Catalog=db_aab800_numerosacesores;Integrated Security=True;Encrypt=False;TrustServerCertificate=True;MultipleActiveResultSets=True;";
            }
        }

        public static int AnioMinimoPermitido(DateTime? referencia = null)
        {
            return (referencia ?? DateTime.Today).Year - AntiguedadMaximaAnios;
        }

        public static int AnioMaximoPermitido(DateTime? referencia = null)
        {
            return (referencia ?? DateTime.Today).Year;
        }

        public static List<int> ObtenerAniosDisponibles(DateTime? referencia = null)
        {
            int min = AnioMinimoPermitido(referencia);
            int max = AnioMaximoPermitido(referencia);
            var lista = new List<int>();
            for (int a = max; a >= min; a--)
                lista.Add(a);
            return lista;
        }

        public static List<int> ParsearAnios(string csv)
        {
            var resultado = new List<int>();
            if (string.IsNullOrWhiteSpace(csv)) return resultado;

            string[] partes = csv.Split(new[] { ',', ';', '|', ' ' }, StringSplitOptions.RemoveEmptyEntries);
            foreach (string p in partes)
            {
                int anio;
                if (!int.TryParse(p.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out anio))
                    throw new InvalidOperationException("Ejercicio fiscal inválido: " + p.Trim() + ".");
                resultado.Add(anio);
            }
            return resultado;
        }

        public static List<int> ValidarYNormalizarPeriodos(IEnumerable<int> anios, DateTime? referencia = null)
        {
            if (anios == null)
                throw new InvalidOperationException("Seleccione al menos un ejercicio fiscal.");

            int min = AnioMinimoPermitido(referencia);
            int max = AnioMaximoPermitido(referencia);
            var unicos = new HashSet<int>();
            foreach (int anio in anios)
            {
                if (anio < min || anio > max)
                    throw new InvalidOperationException(string.Format(CultureInfo.InvariantCulture,
                        "El ejercicio fiscal {0} no está permitido. El rango operativo vigente es de {1} a {2}.",
                        anio, min, max));

                if (!unicos.Add(anio))
                    throw new InvalidOperationException(string.Format(CultureInfo.InvariantCulture,
                        "El ejercicio fiscal {0} está duplicado.", anio));
            }

            if (unicos.Count == 0)
                throw new InvalidOperationException("Seleccione al menos un ejercicio fiscal.");

            return unicos.OrderBy(a => a).ToList();
        }

        public static string FormatearResumen(IEnumerable<int> anios)
        {
            if (anios == null) return string.Empty;
            var ordenados = anios.Distinct().OrderBy(a => a).ToList();
            return ordenados.Count == 0
                ? string.Empty
                : string.Join(", ", ordenados.Select(a => a.ToString(CultureInfo.InvariantCulture)));
        }

        public static void GuardarPeriodosVenta(int ventaId, IEnumerable<int> anios, int usuarioId)
        {
            if (ventaId <= 0) return;
            var lista = ValidarYNormalizarPeriodos(anios);

            using (var cn = new SqlConnection(CadenaConexion))
            {
                cn.Open();
                using (var tx = cn.BeginTransaction())
                {
                    GuardarPeriodosVenta(cn, tx, ventaId, lista, usuarioId);
                    tx.Commit();
                }
            }
        }

        public static void GuardarPeriodosVenta(SqlConnection cn, SqlTransaction tx, int ventaId, IEnumerable<int> anios, int usuarioId)
        {
            if (ventaId <= 0) return;
            var lista = ValidarYNormalizarPeriodos(anios);

            if (!TablaExiste(cn, tx, "GTVentaPeriodoFiscal"))
                return;

            using (var del = new SqlCommand("DELETE FROM dbo.GTVentaPeriodoFiscal WHERE VentaId = @venta", cn, tx))
            {
                del.Parameters.Add("@venta", SqlDbType.Int).Value = ventaId;
                del.ExecuteNonQuery();
            }

            int orden = 1;
            foreach (int anio in lista)
            {
                using (var ins = new SqlCommand(@"
                    INSERT INTO dbo.GTVentaPeriodoFiscal (VentaId, AnioFiscal, OrdenVisual, UsuarioId)
                    VALUES (@venta, @anio, @orden, @usuario)", cn, tx))
                {
                    ins.Parameters.Add("@venta", SqlDbType.Int).Value = ventaId;
                    ins.Parameters.Add("@anio", SqlDbType.Int).Value = anio;
                    ins.Parameters.Add("@orden", SqlDbType.Int).Value = orden++;
                    ins.Parameters.Add("@usuario", SqlDbType.Int).Value = usuarioId > 0 ? (object)usuarioId : DBNull.Value;
                    ins.ExecuteNonQuery();
                }
            }
        }

        public static List<int> ObtenerPeriodosVenta(int ventaId)
        {
            var resultado = new List<int>();
            if (ventaId <= 0) return resultado;

            using (var cn = new SqlConnection(CadenaConexion))
            {
                cn.Open();
                if (TablaExiste(cn, null, "GTVentaPeriodoFiscal"))
                {
                    using (var cmd = new SqlCommand(
                        "SELECT AnioFiscal FROM dbo.GTVentaPeriodoFiscal WITH (NOLOCK) WHERE VentaId = @venta ORDER BY AnioFiscal ASC", cn))
                    {
                        cmd.Parameters.Add("@venta", SqlDbType.Int).Value = ventaId;
                        using (var rd = cmd.ExecuteReader())
                        {
                            while (rd.Read())
                                resultado.Add(rd.GetInt32(0));
                        }
                    }
                }

                if (resultado.Count == 0)
                {
                    using (var cmd = new SqlCommand(
                        "SELECT anio, anioHasta FROM dbo.GTCLIENTESSERVICIOS WITH (NOLOCK) WHERE sec = @venta", cn))
                    {
                        cmd.Parameters.Add("@venta", SqlDbType.Int).Value = ventaId;
                        using (var rd = cmd.ExecuteReader())
                        {
                            if (rd.Read())
                            {
                                int a1, a2;
                                if (!rd.IsDBNull(0) && int.TryParse(Convert.ToString(rd.GetValue(0)).Trim(), out a1) && a1 >= 2000 && a1 <= 2100)
                                    resultado.Add(a1);
                                if (!rd.IsDBNull(1) && int.TryParse(Convert.ToString(rd.GetValue(1)).Trim(), out a2) && a2 >= 2000 && a2 <= 2100 && !resultado.Contains(a2))
                                    resultado.Add(a2);
                            }
                        }
                    }
                }
            }
            return resultado.OrderBy(a => a).ToList();
        }

        public static void GuardarPeriodosPreanalisis(int solicitudId, IEnumerable<int> anios, int usuarioId)
        {
            if (solicitudId <= 0) return;
            var lista = ValidarYNormalizarPeriodos(anios);

            using (var cn = new SqlConnection(CadenaConexion))
            {
                cn.Open();
                using (var tx = cn.BeginTransaction())
                {
                    GuardarPeriodosPreanalisis(cn, tx, solicitudId, lista, usuarioId);
                    tx.Commit();
                }
            }
        }

        public static void GuardarPeriodosPreanalisis(SqlConnection cn, SqlTransaction tx, int solicitudId, IEnumerable<int> anios, int usuarioId)
        {
            if (solicitudId <= 0) return;
            var lista = ValidarYNormalizarPeriodos(anios);

            if (!TablaExiste(cn, tx, "PreanalisisRentaPeriodo"))
                return;

            using (var del = new SqlCommand("DELETE FROM dbo.PreanalisisRentaPeriodo WHERE SolicitudId = @sol", cn, tx))
            {
                del.Parameters.Add("@sol", SqlDbType.Int).Value = solicitudId;
                del.ExecuteNonQuery();
            }

            foreach (int anio in lista)
            {
                using (var ins = new SqlCommand(@"
                    INSERT INTO dbo.PreanalisisRentaPeriodo (SolicitudId, AnioFiscal, UsuarioId)
                    VALUES (@sol, @anio, @usuario)", cn, tx))
                {
                    ins.Parameters.Add("@sol", SqlDbType.Int).Value = solicitudId;
                    ins.Parameters.Add("@anio", SqlDbType.Int).Value = anio;
                    ins.Parameters.Add("@usuario", SqlDbType.Int).Value = usuarioId > 0 ? (object)usuarioId : DBNull.Value;
                    ins.ExecuteNonQuery();
                }
            }
        }

        public static List<int> ObtenerPeriodosPreanalisis(int solicitudId)
        {
            var resultado = new List<int>();
            if (solicitudId <= 0) return resultado;

            using (var cn = new SqlConnection(CadenaConexion))
            {
                cn.Open();
                if (TablaExiste(cn, null, "PreanalisisRentaPeriodo"))
                {
                    using (var cmd = new SqlCommand(
                        "SELECT AnioFiscal FROM dbo.PreanalisisRentaPeriodo WITH (NOLOCK) WHERE SolicitudId = @sol ORDER BY AnioFiscal ASC", cn))
                    {
                        cmd.Parameters.Add("@sol", SqlDbType.Int).Value = solicitudId;
                        using (var rd = cmd.ExecuteReader())
                        {
                            while (rd.Read())
                                resultado.Add(rd.GetInt32(0));
                        }
                    }
                }

                if (resultado.Count == 0)
                {
                    using (var cmd = new SqlCommand(
                        "SELECT PeriodoInicial, PeriodoFinal FROM dbo.PreanalisisIvaProspecto WITH (NOLOCK) WHERE Id = @sol", cn))
                    {
                        cmd.Parameters.Add("@sol", SqlDbType.Int).Value = solicitudId;
                        using (var rd = cmd.ExecuteReader())
                        {
                            if (rd.Read())
                            {
                                if (!rd.IsDBNull(0)) resultado.Add(rd.GetDateTime(0).Year);
                                if (!rd.IsDBNull(1))
                                {
                                    int fin = rd.GetDateTime(1).Year;
                                    if (!resultado.Contains(fin)) resultado.Add(fin);
                                }
                            }
                        }
                    }
                }
            }
            return resultado.OrderBy(a => a).ToList();
        }

        private static bool TablaExiste(SqlConnection cn, SqlTransaction tx, string nombre)
        {
            using (var cmd = new SqlCommand("SELECT CASE WHEN OBJECT_ID(N'dbo." + nombre + "', N'U') IS NOT NULL THEN 1 ELSE 0 END", cn, tx))
                return Convert.ToInt32(cmd.ExecuteScalar(), CultureInfo.InvariantCulture) == 1;
        }
    }
}
