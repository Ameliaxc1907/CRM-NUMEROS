using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Linq;

namespace AspxMvc.GestionTributaria
{
    public static class VentaHistorialService
    {
        private static string Cadena
        {
            get
            {
                var s = System.Configuration.ConfigurationManager.ConnectionStrings["DB_9AE444_facturacionAvConnectionString"];
                return s != null ? s.ConnectionString : null;
            }
        }

        public static void Registrar(int ventaId, int? usuarioId, string estadoAnterior, string estadoNuevo, string detalle, string area)
        {
            if (ventaId <= 0 || string.IsNullOrWhiteSpace(estadoNuevo)) return;
            if (estadoAnterior == estadoNuevo) return;
            try
            {
                using (var cn = new SqlConnection(Cadena))
                using (var cmd = new SqlCommand(@"INSERT INTO dbo.GTVentaHistorial (VentaId, EstadoAnterior, EstadoNuevo, UsuarioId, Area, Detalle)
                    VALUES (@venta, @anterior, @nuevo, @usuario, @area, @detalle)", cn))
                {
                    cmd.Parameters.AddWithValue("@venta", ventaId);
                    cmd.Parameters.AddWithValue("@anterior", (object)estadoAnterior ?? DBNull.Value);
                    cmd.Parameters.AddWithValue("@nuevo", estadoNuevo);
                    cmd.Parameters.AddWithValue("@usuario", (object)usuarioId ?? DBNull.Value);
                    cmd.Parameters.AddWithValue("@area", (object)area ?? DBNull.Value);
                    cmd.Parameters.AddWithValue("@detalle", (object)detalle ?? DBNull.Value);
                    cn.Open();
                    cmd.ExecuteNonQuery();
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.TraceWarning("VentaHistorialService.Registrar: {0}", ex);
            }
        }

        public static DataTable Consultar(int ventaId)
        {
            var tabla = new DataTable();
            try
            {
                using (var cn = new SqlConnection(Cadena))
                using (var cmd = new SqlCommand(@"SELECT H.Fecha, ISNULL(U.usu_nombre,'Usuario') AS Usuario, H.EstadoAnterior, H.EstadoNuevo, H.Area, H.Detalle
                    FROM dbo.GTVentaHistorial H LEFT JOIN dbo.Usuario U ON U.usu_secuencial=H.UsuarioId
                    WHERE H.VentaId=@venta ORDER BY H.Fecha DESC, H.Id DESC", cn))
                {
                    cmd.Parameters.AddWithValue("@venta", ventaId);
                    using (var ad = new SqlDataAdapter(cmd)) ad.Fill(tabla);
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.TraceWarning("VentaHistorialService.Consultar: {0}", ex);
            }
            return tabla;
        }
    }
}