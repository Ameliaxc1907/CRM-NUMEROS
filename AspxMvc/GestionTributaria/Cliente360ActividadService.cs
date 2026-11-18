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

        internal static void RegistrarInteraccionCobranza(SqlConnection conexion, int clienteId, int usuarioId, int? ventaId,
            string canal, string canalOtro, string titulo, string resumen, string acuerdos, string estado, Guid operacionId)
        {
            if (usuarioId <= 0) usuarioId = UsuarioActual();
            if (conexion == null || clienteId <= 0 || operacionId == Guid.Empty) return;
            string tituloLimpio = (titulo ?? string.Empty).Trim();
            string resumenLimpio = (resumen ?? string.Empty).Trim();
            if (string.IsNullOrWhiteSpace(tituloLimpio) || string.IsNullOrWhiteSpace(resumenLimpio)) return;
            if (tituloLimpio.Length > 120) tituloLimpio = tituloLimpio.Substring(0, 120).TrimEnd();
            if (resumenLimpio.Length > 2000) resumenLimpio = resumenLimpio.Substring(0, 2000).TrimEnd();

            string canalFinal = string.IsNullOrWhiteSpace(canal) ? "OTRO" : canal.Trim().ToUpperInvariant();
            string canalOtroFinal = canalFinal == "OTRO"
                ? (string.IsNullOrWhiteSpace(canalOtro) ? "Cobranza" : canalOtro.Trim())
                : null;
            if (canalOtroFinal != null && canalOtroFinal.Length > 100)
                canalOtroFinal = canalOtroFinal.Substring(0, 100).TrimEnd();

            string acuerdosLimpios = string.IsNullOrWhiteSpace(acuerdos) ? null : acuerdos.Trim();
            if (acuerdosLimpios != null && acuerdosLimpios.Length > 1000)
                acuerdosLimpios = acuerdosLimpios.Substring(0, 1000).TrimEnd();
            string estadoFinal = string.Equals(estado, "EN_SEGUIMIENTO", StringComparison.OrdinalIgnoreCase) && acuerdosLimpios != null
                ? "EN_SEGUIMIENTO"
                : "RESUELTO";

            try
            {
                if (conexion.State != ConnectionState.Open) conexion.Open();
                bool tieneInteraccion;
                using (var chk = new SqlCommand("SELECT CASE WHEN OBJECT_ID(N'dbo.Xperticia360Interaccion',N'U') IS NOT NULL THEN 1 ELSE 0 END", conexion))
                    tieneInteraccion = Convert.ToInt32(chk.ExecuteScalar(), CultureInfo.InvariantCulture) == 1;

                if (!tieneInteraccion)
                    return;

                using (var tx = conexion.BeginTransaction(IsolationLevel.Serializable))
                {
                    using (var dup = new SqlCommand("SELECT TOP(1) AtencionId FROM dbo.Xperticia360Interaccion WITH (UPDLOCK, HOLDLOCK) WHERE OperacionId=@op", conexion, tx))
                    {
                        dup.Parameters.Add("@op", SqlDbType.UniqueIdentifier).Value = operacionId;
                        if (dup.ExecuteScalar() != null)
                        {
                            tx.Commit();
                            return;
                        }
                    }

                    if (usuarioId <= 0)
                    {
                        using (var uCmd = new SqlCommand("SELECT TOP(1) usu_secuencial FROM dbo.Usuario WHERE usu_estado='A' ORDER BY CASE WHEN tipoUsuario=1 THEN 0 ELSE 1 END, usu_secuencial", conexion, tx))
                        {
                            object uRes = uCmd.ExecuteScalar();
                            if (uRes != null && uRes != DBNull.Value)
                                usuarioId = Convert.ToInt32(uRes, CultureInfo.InvariantCulture);
                        }
                    }

                    bool actorYClienteActivos;
                    using (var val = new SqlCommand("SELECT CASE WHEN EXISTS(SELECT 1 FROM dbo.CLIENTES WHERE codCliente=@cli AND estado='A') AND EXISTS(SELECT 1 FROM dbo.Usuario WHERE usu_secuencial=@usr AND usu_estado='A') THEN 1 ELSE 0 END", conexion, tx))
                    {
                        val.Parameters.Add("@cli", SqlDbType.Int).Value = clienteId;
                        val.Parameters.Add("@usr", SqlDbType.Int).Value = usuarioId;
                        actorYClienteActivos = Convert.ToInt32(val.ExecuteScalar(), CultureInfo.InvariantCulture) == 1;
                    }
                    if (!actorYClienteActivos)
                    {
                        tx.Rollback();
                        return;
                    }

                    int? ventaValida = null;
                    if (ventaId.HasValue && ventaId.Value > 0)
                    {
                        using (var vCmd = new SqlCommand("SELECT TOP(1) sec FROM dbo.GTCLIENTESSERVICIOS WHERE sec=@v AND idCliente=@cli", conexion, tx))
                        {
                            vCmd.Parameters.Add("@v", SqlDbType.Int).Value = ventaId.Value;
                            vCmd.Parameters.Add("@cli", SqlDbType.Int).Value = clienteId;
                            object vRes = vCmd.ExecuteScalar();
                            if (vRes != null && vRes != DBNull.Value)
                                ventaValida = Convert.ToInt32(vRes, CultureInfo.InvariantCulture);
                        }
                    }

                    DateTime ahoraUtc;
                    using (var utcCmd = new SqlCommand("SELECT CONVERT(datetime2(3),SYSUTCDATETIME())", conexion, tx))
                        ahoraUtc = DateTime.SpecifyKind((DateTime)utcCmd.ExecuteScalar(), DateTimeKind.Utc);
                    DateTime fechaLocal = TimeZoneInfo.ConvertTimeFromUtc(ahoraUtc, TimeZoneInfo.FindSystemTimeZoneById("SA Pacific Standard Time"));
                    var fechaConvUtc = new DateTimeOffset(ahoraUtc, TimeSpan.Zero);

                    int atencionId;
                    using (var insAt = new SqlCommand(@"INSERT dbo.Xperticia360Atencion
(ClienteId,UsuarioId,FechaAtencion,TipoAtencion,Estado,Comentario)
VALUES(@cli,@usr,@fecha,N'Interacción',@estado,@comentario); SELECT CONVERT(int,SCOPE_IDENTITY());", conexion, tx))
                    {
                        insAt.Parameters.Add("@cli", SqlDbType.Int).Value = clienteId;
                        insAt.Parameters.Add("@usr", SqlDbType.Int).Value = usuarioId;
                        insAt.Parameters.Add("@fecha", SqlDbType.DateTime).Value = fechaLocal;
                        insAt.Parameters.Add("@estado", SqlDbType.NVarChar, 30).Value = estadoFinal;
                        insAt.Parameters.Add("@comentario", SqlDbType.NVarChar, 2000).Value = resumenLimpio;
                        atencionId = Convert.ToInt32(insAt.ExecuteScalar(), CultureInfo.InvariantCulture);
                    }

                    using (var insInt = new SqlCommand(@"INSERT dbo.Xperticia360Interaccion
(AtencionId,ClienteId,VentaId,ContactoId,Canal,CanalOtro,Motivo,MotivoOtro,Titulo,Acuerdos,FechaConversacionUtc,FechaRegistroUtc,AreaRegistro,OperacionId)
VALUES(@atencion,@cli,@venta,NULL,@canal,@canalOtro,'COBRANZA',NULL,@titulo,@acuerdos,@fechaConv,@fechaReg,N'Cobranza',@op);", conexion, tx))
                    {
                        insInt.Parameters.Add("@atencion", SqlDbType.Int).Value = atencionId;
                        insInt.Parameters.Add("@cli", SqlDbType.Int).Value = clienteId;
                        insInt.Parameters.Add("@venta", SqlDbType.Int).Value = (object)ventaValida ?? DBNull.Value;
                        insInt.Parameters.Add("@canal", SqlDbType.VarChar, 20).Value = canalFinal;
                        insInt.Parameters.Add("@canalOtro", SqlDbType.NVarChar, 100).Value = (object)canalOtroFinal ?? DBNull.Value;
                        insInt.Parameters.Add("@titulo", SqlDbType.NVarChar, 120).Value = tituloLimpio;
                        insInt.Parameters.Add("@acuerdos", SqlDbType.NVarChar, 1000).Value = (object)acuerdosLimpios ?? DBNull.Value;
                        insInt.Parameters.Add("@fechaConv", SqlDbType.DateTimeOffset).Value = fechaConvUtc;
                        insInt.Parameters.Add("@fechaReg", SqlDbType.DateTime2).Value = ahoraUtc;
                        insInt.Parameters.Add("@op", SqlDbType.UniqueIdentifier).Value = operacionId;
                        insInt.ExecuteNonQuery();
                    }

                    tx.Commit();
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.TraceWarning("Cliente 360: no se pudo registrar la interacción de cobranza ({0}).", ex.GetType().Name);
            }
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
