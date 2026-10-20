using System;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.Globalization;
using System.Web;

namespace AspxMvc
{
    /// <summary>Registra hitos automáticos en el historial de Cliente 360 sin afectar la operación de origen.</summary>
    internal static partial class Cliente360ActividadService
    {
        private const string TipoActividadAutomatica = "Actividad automática";
        private static string Cadena
        {
            get
            {
                var configuracion = ConfigurationManager.ConnectionStrings["DB_9AE444_facturacionAvConnectionString"];
                return configuracion == null ? null : configuracion.ConnectionString;
            }
        }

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
            catch (Exception ex)
            {
                System.Diagnostics.Trace.TraceWarning("Cliente 360: no se pudo registrar la actividad ({0}).", ex.GetType().Name);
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
            catch (Exception ex)
            {
                System.Diagnostics.Trace.TraceWarning("Cliente 360: no se pudo registrar la actividad de la venta ({0}).", ex.GetType().Name);
            }
        }
        internal static void Registrar(SqlConnection conexion, SqlTransaction transaccion, int clienteId, int usuarioId, string accion, string detalle, bool unico = false)
        {
            if (clienteId <= 0 || string.IsNullOrWhiteSpace(accion)) return;
            try
            {
                string comentario = ("Acción automática: " + accion.Trim() + ". " + (detalle ?? string.Empty).Trim()).Trim();
                using (var comando = new SqlCommand(@"IF OBJECT_ID('dbo.Xperticia360Atencion','U') IS NOT NULL
                    INSERT dbo.Xperticia360Atencion(ClienteId,UsuarioId,FechaAtencion,TipoAtencion,Estado,Comentario)
                    SELECT @cliente,@usuario,GETDATE(),N'Actividad automática','RESUELTO',@comentario
                    WHERE @unico=0 OR NOT EXISTS(SELECT 1 FROM dbo.Xperticia360Atencion WITH(UPDLOCK,HOLDLOCK)
                        WHERE ClienteId=@cliente AND TipoAtencion=N'Actividad automática' AND Comentario=@comentario)", conexion, transaccion))
                {
                    comando.Parameters.Add("@cliente", SqlDbType.Int).Value = clienteId;
                    comando.Parameters.Add("@usuario", SqlDbType.Int).Value = Math.Max(0, usuarioId);
                    comando.Parameters.Add("@unico", SqlDbType.Bit).Value = unico;
                    comando.Parameters.Add("@comentario", SqlDbType.NVarChar, 2000).Value = comentario.Length > 2000 ? comentario.Substring(0, 2000) : comentario;
                    comando.ExecuteNonQuery();
                }
            }
            catch (Exception ex) { System.Diagnostics.Trace.TraceWarning("Cliente 360: no se pudo registrar la actividad SQL ({0}).", ex.GetType().Name); }
        }

        internal static void RegistrarOportunidad(SqlConnection conexion, SqlTransaction transaccion, int id, int usuario, string accion, bool servicioCliente)
        {
            try
            {
                using (var comando = new SqlCommand("SELECT ClienteId FROM dbo."
                    + (servicioCliente ? "ServicioClienteSeguimiento" : "ComercialOportunidad") + " WHERE Id=@id", conexion, transaccion))
                {
                    comando.Parameters.Add("@id", SqlDbType.Int).Value = id;
                    object cliente = comando.ExecuteScalar();
                    if (cliente != null && cliente != DBNull.Value)
                        Registrar(conexion, transaccion, Convert.ToInt32(cliente, CultureInfo.InvariantCulture), usuario, accion,
                            (servicioCliente ? "Seguimiento #" : "Oportunidad #") + id + ".");
                }
            }
            catch (Exception ex) { System.Diagnostics.Trace.TraceWarning("Cliente 360: no se pudo vincular la oportunidad ({0}).", ex.GetType().Name); }
        }

        internal static void RegistrarCobranza(SqlConnection conexion, SqlTransaction transaccion, string entidad, int id, int usuario, string accion, string detalle = "")
        {
            string columna;
            switch (entidad)
            {
                case "CobranzaPago": columna = "IdPago"; break;
                case "CobranzaPagoValidacion": columna = "IdValidacion"; break;
                case "CobranzaPromesaPago": columna = "IdPromesa"; break;
                case "CobranzaAcuerdoPago": columna = "IdAcuerdo"; break;
                case "CobranzaGestion": columna = "IdGestion"; break;
                case "CobranzaRecordatorio": columna = "IdRecordatorio"; break;
                case "CobranzaDocumento": columna = "IdDocumentoCartera"; break;
                case "GTCLIENTESSERVICIOS": columna = "sec"; break;
                default: return;
            }
            try
            {
                using (var comando = new SqlCommand("SELECT IdCliente FROM dbo." + entidad + " WHERE " + columna + "=@id", conexion, transaccion))
                {
                    comando.Parameters.Add("@id", SqlDbType.Int).Value = id;
                    Registrar(conexion, transaccion, Convert.ToInt32(comando.ExecuteScalar() ?? 0, CultureInfo.InvariantCulture), usuario,
                        "Cobranza: " + accion.Replace('_', ' ').ToLowerInvariant(),
                        (entidad == "GTCLIENTESSERVICIOS" ? "Venta" : entidad.Replace("Cobranza", "")) + " #" + id + ". " + detalle);
                }
            }
            catch (Exception ex) { System.Diagnostics.Trace.TraceWarning("Cliente 360: no se pudo vincular la gestión de cobranza ({0}).", ex.GetType().Name); }
        }

        internal static void RegistrarVenta(SqlConnection conexion, SqlTransaction transaccion, int ventaId, int usuarioId, string accion)
        {
            try
            {
                using (var comando = new SqlCommand("SELECT idCliente FROM dbo.GTCLIENTESSERVICIOS WHERE sec=@venta", conexion, transaccion))
                {
                    comando.Parameters.Add("@venta", SqlDbType.Int).Value = ventaId;
                    Registrar(conexion, transaccion, Convert.ToInt32(comando.ExecuteScalar() ?? 0, CultureInfo.InvariantCulture), usuarioId, accion, "Orden #" + ventaId.ToString(CultureInfo.InvariantCulture) + ".");
                }
            }
            catch (Exception ex) { System.Diagnostics.Trace.TraceWarning("Cliente 360: no se pudo vincular la orden SQL ({0}).", ex.GetType().Name); }
        }

        internal static int UsuarioActual()
        {
            int usuario;
            var contexto = HttpContext.Current;
            return contexto != null && contexto.Session != null
                && int.TryParse(Convert.ToString(contexto.Session["userId"], CultureInfo.InvariantCulture), out usuario)
                ? Math.Max(0, usuario) : 0;
        }

    }
}
