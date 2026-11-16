using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Globalization;
using System.Web.SessionState;
using AspxMvc.Clases;

namespace AspxMvc.GestionTributaria
{
    internal static class Cliente360AlertasService
    {
        internal static DataTable CalcularAutomaticas(int clienteId, string nombreCliente, DataTable servicios, CobranzaDataAccess cobranza)
        {
            var dt = new DataTable();
            foreach (string col in new[] { "ClaveCausa", "ModuloOrigen", "Clase", "Icono", "Titulo", "Detalle", "Accion", "TipoGestion", "Destino", "VendedorNombre", "Mensaje" })
                dt.Columns.Add(col, typeof(string));
            foreach (string col in new[] { "ClienteId", "VendedorId", "DocumentoId" })
                dt.Columns.Add(col, typeof(int));

            if (clienteId <= 0) return dt;
            var claves = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            Action<string, string, string, string, string, string, string, string, string, int, int, string, string> agregar =
                (clave, modulo, clase, icono, titulo, detalle, accion, tipoGestion, destino, cliId, vendId, vendNombre, msg) => {
                    if (!claves.Add(clave)) return;
                    DataRow row = dt.NewRow();
                    row["ClaveCausa"] = clave;
                    row["ModuloOrigen"] = modulo;
                    row["Clase"] = clase;
                    row["Icono"] = icono;
                    row["Titulo"] = titulo;
                    row["Detalle"] = detalle;
                    row["Accion"] = accion;
                    row["TipoGestion"] = tipoGestion;
                    row["Destino"] = destino ?? String.Empty;
                    row["ClienteId"] = cliId;
                    row["VendedorId"] = vendId;
                    row["VendedorNombre"] = vendNombre ?? String.Empty;
                    row["Mensaje"] = msg ?? String.Empty;
                    dt.Rows.Add(row);
                };

            // 1. Cobranza: respeta momento autorizado en CobranzaDataAccess (soloPendientesAutorizados = true)
            if (cobranza != null)
            {
                DataTable documentos = cobranza.ObtenerDocumentosPendientesPago(clienteId, true);
                foreach (DataRow doc in documentos.Rows)
                {
                    int docId = Convert.ToInt32(doc["IdDocumentoCartera"]);
                    string saldo = Convert.ToDecimal(doc["SaldoPendiente"]).ToString("C2", new CultureInfo("es-EC"));
                    string detalle = Convert.ToString(doc["Servicio"]) + " · Proceso " + Convert.ToString(doc["NumeroDocumento"]);
                    DataRow r = dt.NewRow();
                    string clave = "COBRO:" + docId.ToString(CultureInfo.InvariantCulture);
                    if (!claves.Add(clave)) continue;
                    r["ClaveCausa"] = clave;
                    r["ModuloOrigen"] = "Cobranza";
                    r["Clase"] = "x360-summary-alert-warning";
                    r["Icono"] = "fa-money";
                    r["Titulo"] = "Cobro pendiente por " + saldo;
                    r["Detalle"] = detalle;
                    r["Accion"] = "Registrar cobro";
                    r["TipoGestion"] = "Seguimiento de cobranza";
                    r["Destino"] = "registro-pagos";
                    r["ClienteId"] = clienteId;
                    r["VendedorId"] = 0;
                    r["VendedorNombre"] = String.Empty;
                    r["Mensaje"] = String.Empty;
                    r["DocumentoId"] = docId;
                    dt.Rows.Add(r);
                }
            }

            // 2. Trámites activos sin actualización (>= 8 días)
            if (servicios != null)
            {
                foreach (DataRow servicio in servicios.Rows)
                {
                    DateTime fecha;
                    string estado = Convert.ToString(servicio["Estado"]);
                    string estadoUp = estado.Trim().ToUpperInvariant();
                    if (estadoUp == "FINALIZADO" || estadoUp == "COMPLETADO" || estadoUp == "ENTREGADO" || estadoUp == "CERRADO"
                        || !DateTime.TryParse(Convert.ToString(servicio["Fecha"]), out fecha))
                        continue;
                    int dias = (DateTime.Today - fecha.Date).Days;
                    if (dias < 8) continue;
                    string nombreServicio = Convert.ToString(servicio["Servicio"]);
                    string proc = Convert.ToString(servicio["NumeroProceso"]);
                    int vendedorId;
                    Int32.TryParse(Convert.ToString(servicio["VendedorId"]), out vendedorId);
                    string vendedorNombre = Convert.ToString(servicio["VendedorNombre"]);
                    string mensaje = "Por favor, verifique el estado del trámite " + nombreServicio + " del cliente " + (nombreCliente ?? "") + ".";
                    string clave = "TRAMITE:" + (String.IsNullOrWhiteSpace(proc) ? nombreServicio : proc);
                    agregar(clave, "Servicios y trámites", "x360-summary-alert-warning", "fa-clock-o",
                        "Trámite sin actualización",
                        nombreServicio + " requiere revisión; última actualización hace " + dias + " días.",
                        "Informar a cobranza", "Revisión de servicios activos", "informar-cobranza",
                        clienteId, vendedorId, vendedorNombre, mensaje);
                    break;
                }
            }

            // 3. Seguimientos abiertos (>= 3 días) y Tareas vencidas en Agenda
            using (var cn = new SqlConnection(Cliente360Autorizacion.Cadena))
            {
                cn.Open();
                using (var cmd = new SqlCommand(@"SELECT TOP 3 Id, TipoAtencion, FechaAtencion
FROM dbo.Xperticia360Atencion
WHERE ClienteId=@cliente AND ISNULL(Estado,'EN_SEGUIMIENTO')='EN_SEGUIMIENTO'
  AND FechaAtencion <= DATEADD(DAY, -3, GETDATE())
ORDER BY FechaAtencion ASC;", cn))
                {
                    cmd.Parameters.Add("@cliente", SqlDbType.Int).Value = clienteId;
                    using (var rd = cmd.ExecuteReader())
                    {
                        while (rd.Read())
                        {
                            int atId = rd.GetInt32(0);
                            string tipo = Convert.ToString(rd["TipoAtencion"]);
                            agregar("SEGUIMIENTO:" + atId.ToString(CultureInfo.InvariantCulture),
                                "Gestiones", "x360-summary-alert-info", "fa-refresh",
                                "Seguimiento pendiente",
                                tipo + " (#" + atId + ") requiere una nueva gestión.",
                                "Registrar gestión", "Llamada de seguimiento", String.Empty,
                                clienteId, 0, String.Empty, String.Empty);
                        }
                    }
                }

                using (var chk = new SqlCommand("SELECT CASE WHEN OBJECT_ID(N'dbo.Xperticia360InteraccionTarea', N'U') IS NOT NULL THEN 1 ELSE 0 END", cn))
                {
                    if (Convert.ToInt32(chk.ExecuteScalar()) == 1)
                    {
                        DateTime ahoraLocal = TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, TimeZoneInfo.FindSystemTimeZoneById("SA Pacific Standard Time"));
                        using (var cmd = new SqlCommand(@"SELECT T.tar_secuencial, T.tar_asunto, T.tar_fin,
    ISNULL(NULLIF(U.usu_nombre, N''), N'Sin asignar') AS Responsable
FROM dbo.Xperticia360InteraccionTarea IT
JOIN dbo.Tarea T ON T.tar_secuencial = IT.TareaId
LEFT JOIN dbo.Usuario U ON U.usu_secuencial = T.usu_asignado
WHERE IT.ClienteId=@cliente
  AND ISNULL(T.tar_estado, N'') NOT IN (N'Completada', N'Eliminado')
  AND T.tar_fin < @ahora
ORDER BY T.tar_fin ASC;", cn))
                        {
                            cmd.Parameters.Add("@cliente", SqlDbType.Int).Value = clienteId;
                            cmd.Parameters.Add("@ahora", SqlDbType.DateTime).Value = ahoraLocal;
                            using (var rd = cmd.ExecuteReader())
                            {
                                while (rd.Read())
                                {
                                    int tId = rd.GetInt32(0);
                                    string asunto = Convert.ToString(rd["tar_asunto"]);
                                    string resp = Convert.ToString(rd["Responsable"]);
                                    DateTime fin = Convert.ToDateTime(rd["tar_fin"]);
                                    agregar("TAREA_VENCIDA:" + tId.ToString(CultureInfo.InvariantCulture),
                                        "Agenda / ToDo", "x360-summary-alert-warning", "fa-clock-o",
                                        "Tarea vencida en Agenda",
                                        asunto + " · Resp: " + resp + " · Venció " + fin.ToString("dd/MM/yyyy HH:mm"),
                                        "Ir a Agenda", "", "agenda-todo",
                                        clienteId, 0, String.Empty, String.Empty);
                                }
                            }
                        }
                    }
                }
            }

            return dt;
        }

        internal static DataRow CrearManual(HttpSessionState sesion, int clienteId, int? atencionId, int? ventaId,
            string titulo, string motivo, string prioridad, int responsableId, DateTime? fechaObjetivo)
        {
            titulo = Texto(titulo, 120, true, "título de la alerta");
            motivo = Texto(motivo, 1000, true, "motivo de la alerta");
            prioridad = Texto(prioridad, 15, true, "prioridad").ToUpperInvariant();
            if (prioridad != "ALTA" && prioridad != "MEDIA" && prioridad != "BAJA")
                throw new InvalidOperationException("La prioridad debe ser Alta, Media o Baja.");
            if (responsableId <= 0)
                throw new InvalidOperationException("Seleccione un responsable activo para la alerta.");

            return Cliente360Autorizacion.Ejecutar(sesion, clienteId, (cn, tx, usuario, perfil) => {
                ExigirTablas(cn, tx);
                if (atencionId.HasValue)
                {
                    using (var cmd = new SqlCommand("SELECT VentaId FROM dbo.Xperticia360Interaccion WITH(HOLDLOCK) WHERE AtencionId=@a AND ClienteId=@c", cn, tx))
                    {
                        cmd.Parameters.Add("@a", SqlDbType.Int).Value = atencionId.Value;
                        cmd.Parameters.Add("@c", SqlDbType.Int).Value = clienteId;
                        object v = cmd.ExecuteScalar();
                        if (v == null) throw new UnauthorizedAccessException(Cliente360Autorizacion.Denegado);
                        if (!ventaId.HasValue && v != DBNull.Value) ventaId = Convert.ToInt32(v);
                    }
                }
                Cliente360Autorizacion.ExigirVinculos(cn, tx, clienteId, ventaId, null);

                using (var cmd = new SqlCommand("SELECT COUNT(*) FROM dbo.Usuario WITH(HOLDLOCK) WHERE usu_secuencial=@id AND usu_estado='A'", cn, tx))
                {
                    cmd.Parameters.Add("@id", SqlDbType.Int).Value = responsableId;
                    if (Convert.ToInt32(cmd.ExecuteScalar()) != 1)
                        throw new InvalidOperationException("El responsable seleccionado no existe o está inactivo.");
                }

                int id;
                using (var cmd = new SqlCommand(@"INSERT INTO dbo.Xperticia360AlertaManual
(ClienteId, AtencionId, VentaId, Titulo, Motivo, Prioridad, ResponsableId, FechaObjetivo, Estado, UsuarioRegistroId)
VALUES(@cliente, @atencion, @venta, @titulo, @motivo, @prioridad, @responsable, @fechaObj, 'ABIERTA', @usuario);
SELECT CONVERT(int, SCOPE_IDENTITY());", cn, tx))
                {
                    cmd.Parameters.Add("@cliente", SqlDbType.Int).Value = clienteId;
                    cmd.Parameters.Add("@atencion", SqlDbType.Int).Value = (object)atencionId ?? DBNull.Value;
                    cmd.Parameters.Add("@venta", SqlDbType.Int).Value = (object)ventaId ?? DBNull.Value;
                    cmd.Parameters.Add("@titulo", SqlDbType.NVarChar, 120).Value = titulo;
                    cmd.Parameters.Add("@motivo", SqlDbType.NVarChar, 1000).Value = motivo;
                    cmd.Parameters.Add("@prioridad", SqlDbType.VarChar, 15).Value = prioridad;
                    cmd.Parameters.Add("@responsable", SqlDbType.Int).Value = responsableId;
                    cmd.Parameters.Add("@fechaObj", SqlDbType.Date).Value = fechaObjetivo.HasValue ? (object)fechaObjetivo.Value.Date : DBNull.Value;
                    cmd.Parameters.Add("@usuario", SqlDbType.Int).Value = usuario;
                    id = Convert.ToInt32(cmd.ExecuteScalar());
                }

                InsertarCambio(cn, tx, id, usuario, "ALTA", null, "ABIERTA", motivo);
                return LeerPorId(cn, tx, clienteId, id);
            });
        }

        internal static DataRow CambiarEstado(HttpSessionState sesion, int clienteId, int alertaId, string nuevoEstado, string detalle)
        {
            nuevoEstado = Texto(nuevoEstado, 20, true, "estado").ToUpperInvariant();
            if (nuevoEstado != "ATENDIDA" && nuevoEstado != "RESUELTA" && nuevoEstado != "ABIERTA")
                throw new InvalidOperationException("Estado de alerta no válido.");

            bool requiereDetalle = nuevoEstado == "RESUELTA" || nuevoEstado == "ABIERTA";
            detalle = Texto(detalle, 1000, requiereDetalle, nuevoEstado == "RESUELTA" ? "explicación de resolución" : "motivo de reapertura");

            return Cliente360Autorizacion.Ejecutar(sesion, clienteId, (cn, tx, usuario, perfil) => {
                ExigirTablas(cn, tx);
                DataRow actual = LeerPorId(cn, tx, clienteId, alertaId);
                string estadoActual = Convert.ToString(actual["Estado"]).ToUpperInvariant();
                int autorId = Convert.ToInt32(actual["UsuarioRegistroId"]);
                int respId = Convert.ToInt32(actual["ResponsableId"]);
                bool esAdmin = perfil == AccesoAdministrador.TipoUsuarioAdministrador;

                if (nuevoEstado == "ABIERTA")
                {
                    if (estadoActual != "RESUELTA")
                        throw new InvalidOperationException("Solo se puede reabrir una alerta resuelta.");
                    if (usuario != autorId && !esAdmin)
                        throw new UnauthorizedAccessException(Cliente360Autorizacion.Denegado);
                }
                else
                {
                    if (estadoActual == "RESUELTA")
                        throw new InvalidOperationException("La alerta ya está resuelta; reábrala si requiere nueva atención.");
                    if (usuario != respId && usuario != autorId && !esAdmin)
                        throw new UnauthorizedAccessException(Cliente360Autorizacion.Denegado);
                }

                string accion = nuevoEstado == "ATENDIDA" ? "ATENCION" : (nuevoEstado == "RESUELTA" ? "RESOLUCION" : "REAPERTURA");
                using (var cmd = new SqlCommand(@"UPDATE dbo.Xperticia360AlertaManual
SET Estado=@estado,
    ExplicacionResolucion=CASE WHEN @estado='RESUELTA' THEN @detalle ELSE ExplicacionResolucion END,
    UsuarioUltimoCambioId=@usuario, FechaUltimoCambioUtc=SYSUTCDATETIME()
WHERE Id=@id AND ClienteId=@cliente;", cn, tx))
                {
                    cmd.Parameters.Add("@estado", SqlDbType.VarChar, 20).Value = nuevoEstado;
                    cmd.Parameters.Add("@detalle", SqlDbType.NVarChar, 1000).Value = (object)detalle ?? DBNull.Value;
                    cmd.Parameters.Add("@usuario", SqlDbType.Int).Value = usuario;
                    cmd.Parameters.Add("@id", SqlDbType.Int).Value = alertaId;
                    cmd.Parameters.Add("@cliente", SqlDbType.Int).Value = clienteId;
                    cmd.ExecuteNonQuery();
                }

                InsertarCambio(cn, tx, alertaId, usuario, accion, estadoActual, nuevoEstado, detalle);
                return LeerPorId(cn, tx, clienteId, alertaId);
            });
        }

        internal static DataTable ListarManuales(int clienteId, bool incluirResueltas)
        {
            var dt = new DataTable();
            if (clienteId <= 0) return dt;
            using (var cn = new SqlConnection(Cliente360Autorizacion.Cadena))
            {
                cn.Open();
                using (var chk = new SqlCommand("SELECT CASE WHEN OBJECT_ID(N'dbo.Xperticia360AlertaManual', N'U') IS NOT NULL THEN 1 ELSE 0 END", cn))
                    if (Convert.ToInt32(chk.ExecuteScalar()) != 1) return dt;

                string sql = @"SELECT A.*,
    ISNULL(NULLIF(UR.usu_nombre, N''), N'Sin asignar') AS ResponsableNombre,
    ISNULL(NULLIF(UC.usu_nombre, N''), N'Usuario') AS AutorNombre,
    (SELECT COUNT(*) FROM dbo.Xperticia360AlertaManualCambio C WHERE C.AlertaId = A.Id) AS CantidadCambios
FROM dbo.Xperticia360AlertaManual A
LEFT JOIN dbo.Usuario UR ON UR.usu_secuencial = A.ResponsableId
LEFT JOIN dbo.Usuario UC ON UC.usu_secuencial = A.UsuarioRegistroId
WHERE A.ClienteId=@cliente" + (incluirResueltas ? "" : " AND A.Estado <> 'RESUELTA'") + @"
ORDER BY CASE A.Estado WHEN 'ABIERTA' THEN 0 WHEN 'ATENDIDA' THEN 1 ELSE 2 END,
         CASE A.Prioridad WHEN 'ALTA' THEN 0 WHEN 'MEDIA' THEN 1 ELSE 2 END,
         A.Id DESC;";
                using (var cmd = new SqlCommand(sql, cn))
                using (var da = new SqlDataAdapter(cmd))
                {
                    cmd.Parameters.Add("@cliente", SqlDbType.Int).Value = clienteId;
                    da.Fill(dt);
                }
            }
            return dt;
        }

        internal static DataTable ListarCambiosAlerta(HttpSessionState sesion, int clienteId, int alertaId)
        {
            return Cliente360Autorizacion.Ejecutar(sesion, clienteId, (cn, tx, usuario, perfil) => {
                ExigirTablas(cn, tx);
                LeerPorId(cn, tx, clienteId, alertaId);
                using (var cmd = new SqlCommand(@"SELECT C.Id, C.Accion, C.FechaUtc, C.EstadoAnterior, C.EstadoNuevo, C.Detalle,
    ISNULL(NULLIF(U.usu_nombre, N''), N'Usuario') AS ActorNombre
FROM dbo.Xperticia360AlertaManualCambio C
LEFT JOIN dbo.Usuario U ON U.usu_secuencial = C.ActorId
WHERE C.AlertaId=@id
ORDER BY C.Id DESC;", cn, tx))
                using (var da = new SqlDataAdapter(cmd))
                {
                    cmd.Parameters.Add("@id", SqlDbType.Int).Value = alertaId;
                    var dt = new DataTable();
                    da.Fill(dt);
                    return dt;
                }
            });
        }

        private static void ExigirTablas(SqlConnection cn, SqlTransaction tx)
        {
            using (var cmd = new SqlCommand("SELECT CASE WHEN OBJECT_ID(N'dbo.Xperticia360AlertaManual',N'U') IS NOT NULL AND OBJECT_ID(N'dbo.Xperticia360AlertaManualCambio',N'U') IS NOT NULL THEN 1 ELSE 0 END", cn, tx))
                if (Convert.ToInt32(cmd.ExecuteScalar()) != 1)
                    throw new InvalidOperationException("Falta instalar las tablas de alertas manuales (script 019) en la base de datos.");
        }

        private static DataRow LeerPorId(SqlConnection cn, SqlTransaction tx, int clienteId, int id)
        {
            using (var cmd = new SqlCommand("SELECT * FROM dbo.Xperticia360AlertaManual WITH(UPDLOCK) WHERE Id=@id AND ClienteId=@cliente", cn, tx))
            using (var da = new SqlDataAdapter(cmd))
            {
                cmd.Parameters.Add("@id", SqlDbType.Int).Value = id;
                cmd.Parameters.Add("@cliente", SqlDbType.Int).Value = clienteId;
                var dt = new DataTable();
                da.Fill(dt);
                if (dt.Rows.Count != 1) throw new UnauthorizedAccessException(Cliente360Autorizacion.Denegado);
                return dt.Rows[0];
            }
        }

        private static void InsertarCambio(SqlConnection cn, SqlTransaction tx, int alertaId, int actorId, string accion, string estAntes, string estDesp, string detalle)
        {
            using (var cmd = new SqlCommand(@"INSERT INTO dbo.Xperticia360AlertaManualCambio
(AlertaId, ActorId, Accion, EstadoAnterior, EstadoNuevo, Detalle)
VALUES(@alerta, @actor, @accion, @antes, @despues, @detalle);", cn, tx))
            {
                cmd.Parameters.Add("@alerta", SqlDbType.Int).Value = alertaId;
                cmd.Parameters.Add("@actor", SqlDbType.Int).Value = actorId;
                cmd.Parameters.Add("@accion", SqlDbType.VarChar, 20).Value = accion;
                cmd.Parameters.Add("@antes", SqlDbType.VarChar, 20).Value = (object)estAntes ?? DBNull.Value;
                cmd.Parameters.Add("@despues", SqlDbType.VarChar, 20).Value = estDesp;
                cmd.Parameters.Add("@detalle", SqlDbType.NVarChar, 1000).Value = (object)detalle ?? DBNull.Value;
                cmd.ExecuteNonQuery();
            }
        }

        private static string Texto(string valor, int maximo, bool requerido, string campo)
        {
            valor = string.IsNullOrWhiteSpace(valor) ? null : valor.Trim();
            if ((requerido && valor == null) || (valor != null && valor.Length > maximo))
                throw new InvalidOperationException("Revise el campo " + campo + ". Límite: " + maximo + " caracteres.");
            return valor;
        }
    }
}
