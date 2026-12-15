<%@ WebHandler Language="C#" Class="GuardarTareaHandler" %>
<%@ Assembly Name="AspxMvc" %>

using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using System.IO;
using System.Web;
using System.Web.Script.Serialization;
using System.Web.SessionState;
using AspxMvc.Legal.Datos;

public class GuardarTareaHandler : IHttpHandler, IRequiresSessionState
{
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
                "INSERT INTO dbo.LegalAuditoria (Usuario, Modulo, Accion, Entidad, RegistroId, Detalle, IpCliente, FechaEvento) " +
                "VALUES (@U, 'LEGAL', @A, 'LegalTareas', @R, @D, @IP, DATEADD(hour, -5, GETUTCDATE()))", con))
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
            int tareaId = IntVal(data, "tareaId");
            string usuario = UsuarioActual(context);

            using (SqlConnection con = LegalConexion.ObtenerConexion())
            {
                con.Open();

                if (accion == "eliminar")
                {
                    if (tareaId <= 0) throw new InvalidOperationException("Tarea inválida.");
                    string notionPageId = "";
                    using (SqlCommand cmdNp = new SqlCommand("IF COL_LENGTH('dbo.LegalTareas','NotionPageId') IS NOT NULL SELECT ISNULL(NotionPageId,'') FROM dbo.LegalTareas WHERE TareaId = @Id ELSE SELECT ''", con))
                    {
                        cmdNp.Parameters.AddWithValue("@Id", tareaId);
                        object oNp = cmdNp.ExecuteScalar();
                        if (oNp != null && oNp != DBNull.Value) notionPageId = Convert.ToString(oNp).Trim();
                    }
                    using (SqlCommand cmd = new SqlCommand("DELETE FROM dbo.LegalTareas WHERE TareaId = @Id", con))
                    {
                        cmd.Parameters.AddWithValue("@Id", tareaId);
                        if (cmd.ExecuteNonQuery() == 0) throw new InvalidOperationException("No se encontró la tarea.");
                    }
                    if (!string.IsNullOrEmpty(notionPageId))
                        NotionSyncService.MarcarEliminadaEnNotion(con, notionPageId);
                    RegistrarAuditoria(con, context, usuario, "ELIMINAR", tareaId, "Eliminación de tarea");
                    context.Response.Write(js.Serialize(new { success = true, tareaId = tareaId }));
                    return;
                }

                if (accion == "toggle")
                {
                    if (tareaId <= 0) throw new InvalidOperationException("Tarea inválida.");
                    string nuevoEst = Str(data, "estado", "COMPLETADA").ToUpperInvariant();
                    int nuevoAv = Math.Max(0, Math.Min(100, IntVal(data, "avance")));
                    if (nuevoEst == "COMPLETADA") nuevoAv = 100;
                    else if (nuevoAv >= 100 && (nuevoEst == "EN_PROGRESO" || nuevoEst == "PENDIENTE"))
                        nuevoAv = (nuevoEst == "PENDIENTE") ? 0 : 85;
                    using (SqlCommand cmd = new SqlCommand(
                        "UPDATE dbo.LegalTareas SET Estado = @E, PorcentajeAvance = @A WHERE TareaId = @Id", con))
                    {
                        cmd.Parameters.AddWithValue("@E", nuevoEst);
                        cmd.Parameters.AddWithValue("@A", nuevoAv);
                        cmd.Parameters.AddWithValue("@Id", tareaId);
                        cmd.ExecuteNonQuery();
                    }
                    RegistrarAuditoria(con, context, usuario, "CAMBIAR_ESTADO", tareaId, nuevoEst + " (" + nuevoAv + "%)");
                    string codExpT = "", titT = "Tarea #" + tareaId, respT = "";
                    DateTime? limT = null;
                    using (SqlCommand cmdInfo = new SqlCommand(@"
                        SELECT t.Titulo, ISNULL(t.Responsable,''), t.FechaLimite, ISNULL(e.CodigoIdentificador,'')
                        FROM dbo.LegalTareas t
                        LEFT JOIN dbo.LegalExpedientes e ON e.ExpedienteId = t.ExpedienteId
                        WHERE t.TareaId = @Id", con))
                    {
                        cmdInfo.Parameters.AddWithValue("@Id", tareaId);
                        using (SqlDataReader rInfo = cmdInfo.ExecuteReader())
                        {
                            if (rInfo.Read())
                            {
                                titT = rInfo.IsDBNull(0) ? titT : rInfo.GetString(0);
                                respT = rInfo.IsDBNull(1) ? "" : rInfo.GetString(1);
                                limT = rInfo.IsDBNull(2) ? (DateTime?)null : rInfo.GetDateTime(2);
                                codExpT = rInfo.IsDBNull(3) ? "" : rInfo.GetString(3);
                            }
                        }
                    }
                    NotionSyncService.SincronizarTareaAsync(tareaId, codExpT, titT, nuevoEst, respT, limT);
                    context.Response.Write(js.Serialize(new { success = true, tareaId = tareaId, estado = nuevoEst, avance = nuevoAv }));
                    return;
                }

                if (accion == "dependencia")
                {
                    if (tareaId <= 0) throw new InvalidOperationException("Tarea inválida.");
                    string depN = Str(data, "dependencia", "");
                    using (SqlCommand cmd = new SqlCommand("UPDATE dbo.LegalTareas SET Dependencia = @D, Estado = CASE WHEN @D = '' AND Estado = 'BLOQUEADA' THEN 'EN_PROGRESO' ELSE Estado END WHERE TareaId = @Id", con))
                    {
                        cmd.Parameters.AddWithValue("@D", depN);
                        cmd.Parameters.AddWithValue("@Id", tareaId);
                        if (cmd.ExecuteNonQuery() == 0) throw new InvalidOperationException("No se encontró la tarea.");
                    }
                    RegistrarAuditoria(con, context, usuario, string.IsNullOrEmpty(depN) ? "RESOLVER_BLOQUEO" : "EDITAR_DEPENDENCIA", tareaId, string.IsNullOrEmpty(depN) ? "Bloqueo resuelto" : depN);
                    context.Response.Write(js.Serialize(new { success = true, tareaId = tareaId }));
                    return;
                }

                if (accion == "pasos")
                {
                    if (tareaId <= 0) throw new InvalidOperationException("Tarea inválida.");
                    string pj = Str(data, "pasosJson", "[]");
                    string sigP = Str(data, "siguienteAccion", "");
                    int avP = Math.Max(0, Math.Min(100, IntVal(data, "avance")));
                    string estP = Str(data, "estado", "").ToUpperInvariant();
                    bool estOk = estP == "PENDIENTE" || estP == "EN_PROGRESO" || estP == "BLOQUEADA" || estP == "COMPLETADA";
                    using (SqlCommand cmdCol = new SqlCommand("IF COL_LENGTH('dbo.LegalTareas','PasosJson') IS NULL ALTER TABLE dbo.LegalTareas ADD PasosJson NVARCHAR(MAX) NULL;", con))
                        cmdCol.ExecuteNonQuery();
                    using (SqlCommand cmd = new SqlCommand("UPDATE dbo.LegalTareas SET PasosJson = @P, SiguienteAccion = @S, PorcentajeAvance = @A" + (estOk ? ", Estado = @E" : "") + " WHERE TareaId = @Id", con))
                    {
                        cmd.Parameters.AddWithValue("@P", pj);
                        cmd.Parameters.AddWithValue("@S", sigP);
                        cmd.Parameters.AddWithValue("@A", avP);
                        if (estOk) cmd.Parameters.AddWithValue("@E", estP);
                        cmd.Parameters.AddWithValue("@Id", tareaId);
                        if (cmd.ExecuteNonQuery() == 0) throw new InvalidOperationException("No se encontró la tarea.");
                    }
                    RegistrarAuditoria(con, context, usuario, "ACTUALIZAR_PASOS", tareaId, "Avance " + avP + "% · Siguiente: " + sigP);
                    context.Response.Write(js.Serialize(new { success = true, tareaId = tareaId, avance = avP, siguienteAccion = sigP }));
                    return;
                }

                if (accion == "reasignar")
                {
                    if (tareaId <= 0) throw new InvalidOperationException("Tarea inválida.");
                    string nuevaResp = Str(data, "responsable", "");
                    string motivo = Str(data, "motivo", "");
                    if (string.IsNullOrWhiteSpace(nuevaResp)) throw new InvalidOperationException("Selecciona una responsable.");
                    string respAnt = "";
                    using (SqlCommand cmdOld = new SqlCommand("SELECT ISNULL(Responsable,'Sin asignar') FROM dbo.LegalTareas WHERE TareaId = @Id", con))
                    {
                        cmdOld.Parameters.AddWithValue("@Id", tareaId);
                        respAnt = Convert.ToString(cmdOld.ExecuteScalar() ?? "Sin asignar");
                    }
                    using (SqlCommand cmd = new SqlCommand("UPDATE dbo.LegalTareas SET Responsable = @R WHERE TareaId = @Id", con))
                    {
                        cmd.Parameters.AddWithValue("@R", nuevaResp);
                        cmd.Parameters.AddWithValue("@Id", tareaId);
                        cmd.ExecuteNonQuery();
                    }
                    RegistrarAuditoria(con, context, usuario, "REASIGNAR", tareaId, respAnt + " -> " + nuevaResp + (string.IsNullOrEmpty(motivo) ? "" : " (" + motivo + ")"));
                    context.Response.Write(js.Serialize(new { success = true, tareaId = tareaId, responsable = nuevaResp }));
                    return;
                }

                string titulo = Str(data, "titulo");
                if (string.IsNullOrWhiteSpace(titulo))
                    throw new InvalidOperationException("El título de la tarea es obligatorio.");

                int expId = IntVal(data, "expedienteId");
                string desc = Str(data, "descripcion");
                string resp = Str(data, "responsable");
                string colab = Str(data, "colaboradoras");
                string prio = Str(data, "prioridad", "NORMAL").ToUpperInvariant();
                string est = Str(data, "estado", "PENDIENTE").ToUpperInvariant();
                int avance = IntVal(data, "avance");
                if (avance < 0) avance = 0;
                if (avance > 100) avance = 100;
                if (est == "COMPLETADA") avance = 100;
                else if (avance == 100) est = "COMPLETADA";
                else if ((est == "EN_PROGRESO" || est == "PENDIENTE") && avance >= 100) avance = (est == "PENDIENTE" ? 0 : 85);
                object fechaLim = FechaParam(Str(data, "fechaLimite"));
                string dep = Str(data, "dependencia");
                string sig = Str(data, "siguienteAccion");
                string codExp = "";
                if (expId > 0)
                {
                    using (SqlCommand cmdCod = new SqlCommand("SELECT ISNULL(CodigoIdentificador,'') FROM dbo.LegalExpedientes WHERE ExpedienteId = @E", con))
                    {
                        cmdCod.Parameters.AddWithValue("@E", expId);
                        object oCod = cmdCod.ExecuteScalar();
                        if (oCod != null && oCod != DBNull.Value) codExp = Convert.ToString(oCod);
                    }
                }

                if (accion == "editar")
                {
                    if (tareaId <= 0) throw new InvalidOperationException("Tarea inválida.");
                    using (SqlCommand cmdUpd = new SqlCommand(@"
                        UPDATE dbo.LegalTareas
                        SET ExpedienteId = @Exp, Titulo = @Tit, Descripcion = @Desc, Responsable = @Resp,
                            Colaboradoras = @Col, Prioridad = @Prio, Estado = @Est, PorcentajeAvance = @Av,
                            FechaLimite = @Lim, Dependencia = @Dep, SiguienteAccion = @Sig
                        WHERE TareaId = @Id", con))
                    {
                        cmdUpd.Parameters.AddWithValue("@Exp", expId > 0 ? (object)expId : DBNull.Value);
                        cmdUpd.Parameters.AddWithValue("@Tit", titulo);
                        cmdUpd.Parameters.AddWithValue("@Desc", desc);
                        cmdUpd.Parameters.AddWithValue("@Resp", resp);
                        cmdUpd.Parameters.AddWithValue("@Col", colab);
                        cmdUpd.Parameters.AddWithValue("@Prio", prio);
                        cmdUpd.Parameters.AddWithValue("@Est", est);
                        cmdUpd.Parameters.AddWithValue("@Av", avance);
                        cmdUpd.Parameters.AddWithValue("@Lim", fechaLim);
                        cmdUpd.Parameters.AddWithValue("@Dep", dep);
                        cmdUpd.Parameters.AddWithValue("@Sig", sig);
                        cmdUpd.Parameters.AddWithValue("@Id", tareaId);
                        if (cmdUpd.ExecuteNonQuery() == 0) throw new InvalidOperationException("No se encontró la tarea.");
                    }
                    string pasosJsonEd = Str(data, "pasosJson", "");
                    if (!string.IsNullOrEmpty(pasosJsonEd))
                    {
                        using (SqlCommand cmdCol = new SqlCommand("IF COL_LENGTH('dbo.LegalTareas','PasosJson') IS NULL ALTER TABLE dbo.LegalTareas ADD PasosJson NVARCHAR(MAX) NULL;", con))
                            cmdCol.ExecuteNonQuery();
                        using (SqlCommand cmdP = new SqlCommand("UPDATE dbo.LegalTareas SET PasosJson = @P WHERE TareaId = @Id", con))
                        {
                            cmdP.Parameters.AddWithValue("@P", pasosJsonEd);
                            cmdP.Parameters.AddWithValue("@Id", tareaId);
                            cmdP.ExecuteNonQuery();
                        }
                    }
                    RegistrarAuditoria(con, context, usuario, "EDITAR", tareaId, titulo);
                    NotionSyncService.SincronizarTareaAsync(tareaId, codExp, titulo, est, resp, fechaLim is DateTime ? (DateTime?)fechaLim : null);
                    context.Response.Write(js.Serialize(new { success = true, tareaId = tareaId }));
                    return;
                }

                // crear
                using (SqlCommand cmdIns = new SqlCommand(@"
                    INSERT INTO dbo.LegalTareas
                        (ExpedienteId, Titulo, Descripcion, Responsable, Colaboradoras, Prioridad, Estado, PorcentajeAvance, FechaLimite, Dependencia, SiguienteAccion, UsuarioRegistro)
                    VALUES
                        (@Exp, @Tit, @Desc, @Resp, @Col, @Prio, @Est, @Av, @Lim, @Dep, @Sig, @Usr);
                    SELECT CAST(SCOPE_IDENTITY() AS INT);", con))
                {
                    cmdIns.Parameters.AddWithValue("@Exp", expId > 0 ? (object)expId : DBNull.Value);
                    cmdIns.Parameters.AddWithValue("@Tit", titulo);
                    cmdIns.Parameters.AddWithValue("@Desc", desc);
                    cmdIns.Parameters.AddWithValue("@Resp", resp);
                    cmdIns.Parameters.AddWithValue("@Col", colab);
                    cmdIns.Parameters.AddWithValue("@Prio", prio);
                    cmdIns.Parameters.AddWithValue("@Est", est);
                    cmdIns.Parameters.AddWithValue("@Av", avance);
                    cmdIns.Parameters.AddWithValue("@Lim", fechaLim);
                    cmdIns.Parameters.AddWithValue("@Dep", dep);
                    cmdIns.Parameters.AddWithValue("@Sig", sig);
                    cmdIns.Parameters.AddWithValue("@Usr", usuario);
                    tareaId = Convert.ToInt32(cmdIns.ExecuteScalar());
                }

                string pasosJsonCr = Str(data, "pasosJson", "");
                if (!string.IsNullOrEmpty(pasosJsonCr))
                {
                    using (SqlCommand cmdCol = new SqlCommand("IF COL_LENGTH('dbo.LegalTareas','PasosJson') IS NULL ALTER TABLE dbo.LegalTareas ADD PasosJson NVARCHAR(MAX) NULL;", con))
                        cmdCol.ExecuteNonQuery();
                    using (SqlCommand cmdP = new SqlCommand("UPDATE dbo.LegalTareas SET PasosJson = @P WHERE TareaId = @Id", con))
                    {
                        cmdP.Parameters.AddWithValue("@P", pasosJsonCr);
                        cmdP.Parameters.AddWithValue("@Id", tareaId);
                        cmdP.ExecuteNonQuery();
                    }
                }
                RegistrarAuditoria(con, context, usuario, "CREAR", tareaId, titulo);
                NotionSyncService.SincronizarTareaAsync(tareaId, codExp, titulo, est, resp, fechaLim is DateTime ? (DateTime?)fechaLim : null);
                context.Response.Write(js.Serialize(new { success = true, tareaId = tareaId }));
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
