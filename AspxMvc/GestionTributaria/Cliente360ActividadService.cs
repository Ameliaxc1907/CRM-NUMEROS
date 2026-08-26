using System;
using System.Configuration;
using System.Data.SqlClient;

namespace AspxMvc
{
    /// <summary>Registra hitos automáticos en el historial de Cliente 360 sin afectar la operación de origen.</summary>
    internal static class Cliente360ActividadService
    {
        private const string TipoActividadAutomatica = "Actividad automática";
        private static readonly string Cadena = ConfigurationManager.ConnectionStrings["DB_9AE444_facturacionAvConnectionString"].ConnectionString;

        internal static void Registrar(int clienteId, int usuarioId, string accion, string detalle)
        {
            if (clienteId <= 0 || string.IsNullOrWhiteSpace(accion)) return;

            string comentario = ("Acción automática: " + accion.Trim() + ". " + (detalle ?? string.Empty).Trim()).Trim();
            if (comentario.Length > 2000) comentario = comentario.Substring(0, 2000);

            try
            {
                using (SqlConnection conexion = new SqlConnection(Cadena))
                using (SqlCommand comando = new SqlCommand(@"
                    IF OBJECT_ID('dbo.Xperticia360Atencion', 'U') IS NOT NULL
                    INSERT INTO dbo.Xperticia360Atencion
                        (ClienteId, UsuarioId, FechaAtencion, TipoAtencion, Estado, Comentario)
                    VALUES (@clienteId, @usuarioId, GETDATE(), @tipo, 'RESUELTO', @comentario);", conexion))
                {
                    comando.Parameters.AddWithValue("@clienteId", clienteId);
                    comando.Parameters.AddWithValue("@usuarioId", Math.Max(0, usuarioId));
                    comando.Parameters.AddWithValue("@tipo", TipoActividadAutomatica);
                    comando.Parameters.AddWithValue("@comentario", comentario);
                    conexion.Open();
                    comando.ExecuteNonQuery();
                }
            }
            catch
            {
                // El historial no debe impedir que se complete la operación de negocio.
            }
        }

        internal static void RegistrarVenta(int ventaId, int usuarioId, string accion)
        {
            if (ventaId <= 0) return;

            try
            {
                using (SqlConnection conexion = new SqlConnection(Cadena))
                using (SqlCommand comando = new SqlCommand(@"
                    SELECT s.idCliente, ISNULL(s.proceso, '') AS Proceso,
                           ISNULL(s.NumCotizacion, '') AS Cotizacion,
                           ISNULL(gs.descripcion, 'Sin servicio') AS Servicio
                    FROM GTCLIENTESSERVICIOS s
                    LEFT JOIN GTSERVICIOS gs ON gs.idServicio = s.idServicio
                    WHERE s.sec = @ventaId", conexion))
                {
                    comando.Parameters.AddWithValue("@ventaId", ventaId);
                    conexion.Open();
                    using (SqlDataReader lector = comando.ExecuteReader())
                    {
                        if (!lector.Read()) return;
                        int clienteId = lector["idCliente"] == DBNull.Value ? 0 : Convert.ToInt32(lector["idCliente"]);
                        string proceso = Convert.ToString(lector["Proceso"]);
                        string cotizacion = Convert.ToString(lector["Cotizacion"]);
                        string servicio = Convert.ToString(lector["Servicio"]);
                        string referencia = !string.IsNullOrWhiteSpace(cotizacion) ? "Cotización " + cotizacion : "Registro #" + ventaId;
                        Registrar(clienteId, usuarioId, accion, referencia + ", servicio: " + servicio + ". Proceso: " + (string.IsNullOrWhiteSpace(proceso) ? "sin número" : proceso) + ".");
                    }
                }
            }
            catch
            {
                // El historial no debe impedir que se complete la operación de negocio.
            }
        }
    }
}
