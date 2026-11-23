<%@ WebHandler Language="C#" Class="GuardarSolicitudHandler" %>

using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using System.IO;
using System.Web;
using System.Web.Script.Serialization;
using System.Web.SessionState;

public class GuardarSolicitudHandler : IHttpHandler, IRequiresSessionState
{
    private static readonly string CadenaConexionLegal =
        @"Data Source=68.178.204.190;Initial Catalog=SistemaJuridicoLocal;User ID=numericasoft;Password=NumericaEcuador2026$;Connect Timeout=15;";

    private static string Str(Dictionary<string, object> d, string key, string def = "")
    {
        return (d != null && d.ContainsKey(key) && d[key] != null) ? Convert.ToString(d[key]).Trim() : def;
    }

    private static int IntVal(Dictionary<string, object> d, string key)
    {
        int v = 0;
        if (d != null && d.ContainsKey(key) && d[key] != null) int.TryParse(Convert.ToString(d[key]), out v);
        return v;
    }

    private static object FechaParam(string iso)
    {
        DateTime dt;
        if (!string.IsNullOrWhiteSpace(iso) && DateTime.TryParse(iso, out dt)) return dt.Date;
        return DBNull.Value;
    }

    private static string UsuarioActual(HttpContext ctx)
    {
        if (ctx != null && ctx.Session != null)
        {
            string u = Convert.ToString(ctx.Session["userName"] ?? ctx.Session["usuario"] ?? "").Trim();
            if (!string.IsNullOrEmpty(u)) return u;
        }
        return "Usuario Legal";
    }

    private static void RegistrarAuditoria(SqlConnection con, HttpContext ctx, string usuario, string accion, int? regId, string detalle)
    {
        try
        {
            string ip = ctx != null && ctx.Request != null ? (ctx.Request.UserHostAddress ?? "") : "";
            using (SqlCommand cmd = new SqlCommand(
                "INSERT INTO dbo.LegalAuditoria (Usuario, Modulo, Accion, Entidad, RegistroId, Detalle, IpCliente) " +
                "VALUES (@U, 'LEGAL', @A, 'LegalSolicitudes', @R, @D, @IP)", con))
            {
                cmd.Parameters.AddWithValue("@U", usuario);
                cmd.Parameters.AddWithValue("@A", accion);
                cmd.Parameters.AddWithValue("@R", regId.HasValue ? (object)regId.Value : DBNull.Value);
                cmd.Parameters.AddWithValue("@D", string.IsNullOrEmpty(detalle) ? (object)DBNull.Value : (detalle.Length > 300 ? detalle.Substring(0, 300) : detalle));
                cmd.Parameters.AddWithValue("@IP", ip);
                cmd.ExecuteNonQuery();
            }
        }
        catch { }
    }

    public void ProcessRequest(HttpContext context)
    {
        context.Response.ContentType = "application/json; charset=utf-8";
        var js = new JavaScriptSerializer();

        bool autenticado = (context.User != null && context.User.Identity != null && context.User.Identity.IsAuthenticated) ||
                           (context.Session != null && (context.Session["userName"] != null || context.Session["usuario"] != null));
        if (!autenticado)
        {
            context.Response.StatusCode = 401;
            context.Response.Write(js.Serialize(new { success = false, error = "Sesión no iniciada o expirada." }));
            return;
        }

        try
        {
            string body;
            using (var reader = new StreamReader(context.Request.InputStream))
                body = reader.ReadToEnd();

            var data = js.Deserialize<Dictionary<string, object>>(body);
            string accion = Str(data, "accion", "crear").ToLowerInvariant();
            int solicitudId = IntVal(data, "solicitudId");
            string usuario = UsuarioActual(context);

            using (SqlConnection con = new SqlConnection(CadenaConexionLegal))
            {
                con.Open();

                if (accion == "eliminar")
                {
                    if (solicitudId <= 0) throw new InvalidOperationException("Solicitud inválida.");
                    using (SqlCommand cmd = new SqlCommand("DELETE FROM dbo.LegalSolicitudes WHERE SolicitudId = @Id", con))
                    {
                        cmd.Parameters.AddWithValue("@Id", solicitudId);
                        if (cmd.ExecuteNonQuery() == 0) throw new InvalidOperationException("No se encontró la solicitud.");
                    }
                    RegistrarAuditoria(con, context, usuario, "ELIMINAR", solicitudId, "Eliminación de solicitud");
                    context.Response.Write(js.Serialize(new { success = true, solicitudId = solicitudId }));
                    return;
                }

                if (accion == "cambiarestado")
                {
                    if (solicitudId <= 0) throw new InvalidOperationException("Solicitud inválida.");
                    string nuevoEstado = Str(data, "estado", "RECIBIDA").ToUpperInvariant();
                    string resp = Str(data, "responsable");
                    using (SqlCommand cmd = new SqlCommand(
                        "UPDATE dbo.LegalSolicitudes SET Estado = @E, ResponsableAsignado = CASE WHEN @R <> '' THEN @R ELSE ResponsableAsignado END, FechaActualizacion = GETDATE() WHERE SolicitudId = @Id", con))
                    {
                        cmd.Parameters.AddWithValue("@E", nuevoEstado);
                        cmd.Parameters.AddWithValue("@R", resp);
                        cmd.Parameters.AddWithValue("@Id", solicitudId);
                        cmd.ExecuteNonQuery();
                    }
                    RegistrarAuditoria(con, context, usuario, "CAMBIAR_ESTADO", solicitudId, "Estado -> " + nuevoEstado);
                    context.Response.Write(js.Serialize(new { success = true, solicitudId = solicitudId, estado = nuevoEstado }));
                    return;
                }

                if (accion == "convertirexpediente")
                {
                    if (solicitudId <= 0) throw new InvalidOperationException("Solicitud inválida.");
                    int clienteIdParam = IntVal(data, "clienteId");
                    string respParam = Str(data, "responsable");
                    string fechaEntregaParam = Str(data, "fechaEntrega");
                    string materiaParam = Str(data, "materia");

                    string titulo = "", ambito = "LOCAL", materia = "Asesoría", respSol = "";
                    int? paisIdDb = null;
                    int? clienteIdDb = null;
                    DateTime? fechaEntDb = null;
                    int? expYa = null;

                    using (SqlCommand cmdGet = new SqlCommand(
                        "SELECT Titulo, Ambito, Materia, PaisId, ClienteId, ResponsableAsignado, FechaEntrega, ExpedienteConvertidoId FROM dbo.LegalSolicitudes WHERE SolicitudId = @Id", con))
                    {
                        cmdGet.Parameters.AddWithValue("@Id", solicitudId);
                        using (SqlDataReader r = cmdGet.ExecuteReader())
                        {
                            if (!r.Read()) throw new InvalidOperationException("No se encontró la solicitud.");
                            titulo = Convert.ToString(r["Titulo"]);
                            ambito = Convert.ToString(r["Ambito"]);
                            materia = Convert.ToString(r["Materia"] ?? "Asesoría");
                            respSol = Convert.ToString(r["ResponsableAsignado"] ?? "");
                            if (r["PaisId"] != DBNull.Value) paisIdDb = Convert.ToInt32(r["PaisId"]);
                            if (r["ClienteId"] != DBNull.Value) clienteIdDb = Convert.ToInt32(r["ClienteId"]);
                            if (r["FechaEntrega"] != DBNull.Value) fechaEntDb = Convert.ToDateTime(r["FechaEntrega"]);
                            if (r["ExpedienteConvertidoId"] != DBNull.Value) expYa = Convert.ToInt32(r["ExpedienteConvertidoId"]);
                        }
                    }

                    if (expYa.HasValue && expYa.Value > 0)
                        throw new InvalidOperationException("Esta solicitud ya fue convertida en un expediente.");

                    int finalClienteId = clienteIdParam > 0 ? clienteIdParam : (clienteIdDb ?? 0);
                    if (finalClienteId <= 0)
                    {
                        using (SqlCommand cmdCli = new SqlCommand("SELECT TOP 1 ClienteId FROM dbo.LegalClientes ORDER BY ClienteId", con))
                        {
                            object o = cmdCli.ExecuteScalar();
                            if (o != null && o != DBNull.Value) finalClienteId = Convert.ToInt32(o);
                        }
                    }
                    if (finalClienteId <= 0) throw new InvalidOperationException("Selecciona un cliente para crear el expediente.");

                    int finalPaisId = paisIdDb ?? 0;
                    if (finalPaisId <= 0)
                    {
                        using (SqlCommand cmdPais = new SqlCommand("SELECT TOP 1 PaisId FROM dbo.LegalPaises ORDER BY PaisId", con))
                        {
                            object o = cmdPais.ExecuteScalar();
                            finalPaisId = (o != null && o != DBNull.Value) ? Convert.ToInt32(o) : 1;
                        }
                    }

                    string finalResp = !string.IsNullOrEmpty(respParam) ? respParam : (!string.IsNullOrEmpty(respSol) ? respSol : "Por asignar");
                    string finalMateria = !string.IsNullOrEmpty(materiaParam) ? materiaParam : (!string.IsNullOrEmpty(materia) ? materia : "Asesoría");
                    object finalFechaCierre = !string.IsNullOrEmpty(fechaEntregaParam) ? FechaParam(fechaEntregaParam) : (fechaEntDb.HasValue ? (object)fechaEntDb.Value : DBNull.Value);

                    string prefijo = ambito.Equals("INTERNACIONAL", StringComparison.OrdinalIgnoreCase) ? "EXP-INT" : "EXP-EC";
                    int anio = DateTime.Now.Year;
                    int nextNum = 1;
                    using (SqlCommand cmdNum = new SqlCommand("SELECT ISNULL(MAX(ExpedienteId), 0) + 1 FROM dbo.LegalExpedientes", con))
                        nextNum = Convert.ToInt32(cmdNum.ExecuteScalar());
                    string codigoExp = string.Format("{0}-{1}-{2:000}", prefijo, anio, nextNum);

                    int nuevoExpId;
                    using (SqlCommand cmdExp = new SqlCommand(@"
                        INSERT INTO dbo.LegalExpedientes
                            (CodigoIdentificador, Titulo, ClienteId, PaisId, Ambito, Materia, EntidadJudicatura, NumeroProceso, Estado, AbogadaResponsable, FechaApertura, FechaCierre)
                        VALUES
                            (@Cod, @Tit, @Cli, @Pais, @Amb, @Mat, 'Por definir', @Cod, 'ACTIVO', @Resp, GETDATE(), @Cierre);
                        SELECT CAST(SCOPE_IDENTITY() AS INT);", con))
                    {
                        cmdExp.Parameters.AddWithValue("@Cod", codigoExp);
                        cmdExp.Parameters.AddWithValue("@Tit", titulo);
                        cmdExp.Parameters.AddWithValue("@Cli", finalClienteId);
                        cmdExp.Parameters.AddWithValue("@Pais", finalPaisId);
                        cmdExp.Parameters.AddWithValue("@Amb", ambito);
                        cmdExp.Parameters.AddWithValue("@Mat", finalMateria);
                        cmdExp.Parameters.AddWithValue("@Resp", finalResp);
                        cmdExp.Parameters.AddWithValue("@Cierre", finalFechaCierre);
                        nuevoExpId = Convert.ToInt32(cmdExp.ExecuteScalar());
                    }

                    using (SqlCommand cmdUpd = new SqlCommand(
                        "UPDATE dbo.LegalSolicitudes SET ExpedienteConvertidoId = @ExpId, ClienteId = @Cli, ResponsableAsignado = @Resp, Estado = 'ASIGNADA', FechaActualizacion = GETDATE() WHERE SolicitudId = @Id", con))
                    {
                        cmdUpd.Parameters.AddWithValue("@ExpId", nuevoExpId);
                        cmdUpd.Parameters.AddWithValue("@Cli", finalClienteId);
                        cmdUpd.Parameters.AddWithValue("@Resp", finalResp);
                        cmdUpd.Parameters.AddWithValue("@Id", solicitudId);
                        cmdUpd.ExecuteNonQuery();
                    }

                    RegistrarAuditoria(con, context, usuario, "CONVERTIR_EXPEDIENTE", solicitudId, "Expediente " + codigoExp);
                    context.Response.Write(js.Serialize(new { success = true, expedienteId = nuevoExpId, codigo = codigoExp }));
                    return;
                }

                if (accion == "convertirtarea")
                {
                    if (solicitudId <= 0) throw new InvalidOperationException("Solicitud inválida.");
                    string respParam = Str(data, "responsable");
                    string fechaLimiteParam = Str(data, "fechaEntrega");

                    string titulo = "", desc = "", prio = "NORMAL", respSol = "";
                    DateTime? fechaEntDb = null;
                    int? tareaYa = null;

                    using (SqlCommand cmdGet = new SqlCommand(
                        "SELECT Titulo, ISNULL(Descripcion,'') AS Descripcion, Prioridad, ResponsableAsignado, FechaEntrega, TareaConvertidaId FROM dbo.LegalSolicitudes WHERE SolicitudId = @Id", con))
                    {
                        cmdGet.Parameters.AddWithValue("@Id", solicitudId);
                        using (SqlDataReader r = cmdGet.ExecuteReader())
                        {
                            if (!r.Read()) throw new InvalidOperationException("No se encontró la solicitud.");
                            titulo = Convert.ToString(r["Titulo"]);
                            desc = Convert.ToString(r["Descripcion"]);
                            prio = Convert.ToString(r["Prioridad"] ?? "NORMAL");
                            respSol = Convert.ToString(r["ResponsableAsignado"] ?? "");
                            if (r["FechaEntrega"] != DBNull.Value) fechaEntDb = Convert.ToDateTime(r["FechaEntrega"]);
                            if (r["TareaConvertidaId"] != DBNull.Value) tareaYa = Convert.ToInt32(r["TareaConvertidaId"]);
                        }
                    }

                    if (tareaYa.HasValue && tareaYa.Value > 0)
                        throw new InvalidOperationException("Esta solicitud ya fue convertida en una tarea.");

                    string finalResp = !string.IsNullOrEmpty(respParam) ? respParam : (!string.IsNullOrEmpty(respSol) ? respSol : "Por asignar");
                    object finalLimite = !string.IsNullOrEmpty(fechaLimiteParam) ? FechaParam(fechaLimiteParam) : (fechaEntDb.HasValue ? (object)fechaEntDb.Value : DBNull.Value);

                    int nuevaTareaId;
                    using (SqlCommand cmdTar = new SqlCommand(@"
                        INSERT INTO dbo.LegalTareas (SolicitudId, Titulo, Descripcion, Responsable, Prioridad, Estado, FechaLimite, UsuarioRegistro)
                        VALUES (@SolId, @Tit, @Desc, @Resp, @Prio, 'PENDIENTE', @Lim, @Usr);
                        SELECT CAST(SCOPE_IDENTITY() AS INT);", con))
                    {
                        cmdTar.Parameters.AddWithValue("@SolId", solicitudId);
                        cmdTar.Parameters.AddWithValue("@Tit", titulo);
                        cmdTar.Parameters.AddWithValue("@Desc", desc);
                        cmdTar.Parameters.AddWithValue("@Resp", finalResp);
                        cmdTar.Parameters.AddWithValue("@Prio", prio);
                        cmdTar.Parameters.AddWithValue("@Lim", finalLimite);
                        cmdTar.Parameters.AddWithValue("@Usr", usuario);
                        nuevaTareaId = Convert.ToInt32(cmdTar.ExecuteScalar());
                    }

                    using (SqlCommand cmdUpd = new SqlCommand(
                        "UPDATE dbo.LegalSolicitudes SET TareaConvertidaId = @TId, ResponsableAsignado = @Resp, Estado = 'ASIGNADA', FechaActualizacion = GETDATE() WHERE SolicitudId = @Id", con))
                    {
                        cmdUpd.Parameters.AddWithValue("@TId", nuevaTareaId);
                        cmdUpd.Parameters.AddWithValue("@Resp", finalResp);
                        cmdUpd.Parameters.AddWithValue("@Id", solicitudId);
                        cmdUpd.ExecuteNonQuery();
                    }

                    RegistrarAuditoria(con, context, usuario, "CONVERTIR_TAREA", solicitudId, "Tarea #" + nuevaTareaId);
                    context.Response.Write(js.Serialize(new { success = true, tareaId = nuevaTareaId }));
                    return;
                }

                // crear o editar
                string titVal = Str(data, "titulo");
                if (string.IsNullOrWhiteSpace(titVal)) throw new InvalidOperationException("El asunto / título de la solicitud es obligatorio.");

                string descVal = Str(data, "descripcion");
                string canalVal = Str(data, "canal", "CORREO").ToUpperInvariant();
                int cliVal = IntVal(data, "clienteId");
                string solTextVal = Str(data, "solicitante");
                int paisVal = IntVal(data, "paisId");
                string ambVal = Str(data, "ambito", "LOCAL").ToUpperInvariant();
                if (paisVal > 0)
                {
                    using (SqlCommand cmdPais = new SqlCommand("SELECT TOP 1 Nombre FROM dbo.LegalPaises WHERE PaisId = @P", con))
                    {
                        cmdPais.Parameters.AddWithValue("@P", paisVal);
                        object op = cmdPais.ExecuteScalar();
                        if (op != null && op != DBNull.Value)
                            ambVal = Convert.ToString(op).Trim().Equals("Ecuador", StringComparison.OrdinalIgnoreCase) ? "LOCAL" : "INTERNACIONAL";
                    }
                }
                string matVal = Str(data, "materia", "Asesoría");
                string prioVal = Str(data, "prioridad", "NORMAL").ToUpperInvariant();
                string estVal = Str(data, "estado", "RECIBIDA").ToUpperInvariant();
                string respVal = Str(data, "responsable");
                object fechaEntVal = FechaParam(Str(data, "fechaEntrega"));

                if (accion == "editar")
                {
                    if (solicitudId <= 0) throw new InvalidOperationException("Solicitud inválida.");
                    using (SqlCommand cmdUpd = new SqlCommand(@"
                        UPDATE dbo.LegalSolicitudes
                        SET Titulo = @Tit, Descripcion = @Desc, CanalOrigen = @Canal,
                            ClienteId = @Cli, SolicitanteTexto = @SolTxt, PaisId = @Pais,
                            Ambito = @Amb, Materia = @Mat, Prioridad = @Prio, Estado = @Est,
                            ResponsableAsignado = @Resp, FechaEntrega = @FEnt, FechaActualizacion = GETDATE()
                        WHERE SolicitudId = @Id", con))
                    {
                        cmdUpd.Parameters.AddWithValue("@Tit", titVal);
                        cmdUpd.Parameters.AddWithValue("@Desc", descVal);
                        cmdUpd.Parameters.AddWithValue("@Canal", canalVal);
                        cmdUpd.Parameters.AddWithValue("@Cli", cliVal > 0 ? (object)cliVal : DBNull.Value);
                        cmdUpd.Parameters.AddWithValue("@SolTxt", solTextVal);
                        cmdUpd.Parameters.AddWithValue("@Pais", paisVal > 0 ? (object)paisVal : DBNull.Value);
                        cmdUpd.Parameters.AddWithValue("@Amb", ambVal);
                        cmdUpd.Parameters.AddWithValue("@Mat", matVal);
                        cmdUpd.Parameters.AddWithValue("@Prio", prioVal);
                        cmdUpd.Parameters.AddWithValue("@Est", estVal);
                        cmdUpd.Parameters.AddWithValue("@Resp", respVal);
                        cmdUpd.Parameters.AddWithValue("@FEnt", fechaEntVal);
                        cmdUpd.Parameters.AddWithValue("@Id", solicitudId);
                        cmdUpd.ExecuteNonQuery();
                    }
                    RegistrarAuditoria(con, context, usuario, "EDITAR", solicitudId, titVal);
                    context.Response.Write(js.Serialize(new { success = true, solicitudId = solicitudId }));
                    return;
                }

                // crear
                int nextSol = 1;
                using (SqlCommand cmdNext = new SqlCommand("SELECT ISNULL(MAX(SolicitudId), 0) + 1 FROM dbo.LegalSolicitudes", con))
                    nextSol = Convert.ToInt32(cmdNext.ExecuteScalar());
                string codigoSol = string.Format("SL-{0}-{1:000}", DateTime.Now.Year, nextSol);

                if (estVal == "RECIBIDA" && !string.IsNullOrWhiteSpace(respVal))
                    estVal = "ASIGNADA";

                using (SqlCommand cmdIns = new SqlCommand(@"
                    INSERT INTO dbo.LegalSolicitudes
                        (CodigoSolicitud, Titulo, Descripcion, CanalOrigen, ClienteId, SolicitanteTexto, PaisId, Ambito, Materia, Prioridad, Estado, ResponsableAsignado, FechaEntrega, UsuarioRegistro)
                    VALUES
                        (@Cod, @Tit, @Desc, @Canal, @Cli, @SolTxt, @Pais, @Amb, @Mat, @Prio, @Est, @Resp, @FEnt, @Usr);
                    SELECT CAST(SCOPE_IDENTITY() AS INT);", con))
                {
                    cmdIns.Parameters.AddWithValue("@Cod", codigoSol);
                    cmdIns.Parameters.AddWithValue("@Tit", titVal);
                    cmdIns.Parameters.AddWithValue("@Desc", descVal);
                    cmdIns.Parameters.AddWithValue("@Canal", canalVal);
                    cmdIns.Parameters.AddWithValue("@Cli", cliVal > 0 ? (object)cliVal : DBNull.Value);
                    cmdIns.Parameters.AddWithValue("@SolTxt", solTextVal);
                    cmdIns.Parameters.AddWithValue("@Pais", paisVal > 0 ? (object)paisVal : DBNull.Value);
                    cmdIns.Parameters.AddWithValue("@Amb", ambVal);
                    cmdIns.Parameters.AddWithValue("@Mat", matVal);
                    cmdIns.Parameters.AddWithValue("@Prio", prioVal);
                    cmdIns.Parameters.AddWithValue("@Est", estVal);
                    cmdIns.Parameters.AddWithValue("@Resp", respVal);
                    cmdIns.Parameters.AddWithValue("@FEnt", fechaEntVal);
                    cmdIns.Parameters.AddWithValue("@Usr", usuario);
                    solicitudId = Convert.ToInt32(cmdIns.ExecuteScalar());
                }

                RegistrarAuditoria(con, context, usuario, "CREAR", solicitudId, codigoSol + " - " + titVal);
                context.Response.Write(js.Serialize(new { success = true, solicitudId = solicitudId, codigo = codigoSol }));
            }
        }
        catch (InvalidOperationException ex)
        {
            context.Response.StatusCode = 400;
            context.Response.Write(js.Serialize(new { success = false, error = ex.Message }));
        }
        catch (Exception)
        {
            context.Response.StatusCode = 500;
            context.Response.Write(js.Serialize(new { success = false, error = "Ocurrió un error al procesar la solicitud." }));
        }
    }

    public bool IsReusable { get { return false; } }
}
