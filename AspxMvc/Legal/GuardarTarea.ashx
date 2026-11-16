<%@ WebHandler Language="C#" Class="GuardarTareaHandler" %>

using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using System.IO;
using System.Web;
using System.Web.Script.Serialization;
using System.Web.SessionState;

public class GuardarTareaHandler : IHttpHandler, IRequiresSessionState
{
    private static readonly string CadenaConexionLegal =
        @"Data Source=68.178.204.190;Initial Catalog=SistemaJuridicoLocal;User ID=numericasoft;Password=numericaecuador;Connect Timeout=15;";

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
                "VALUES (@U, 'LEGAL', @A, 'LegalTareas', @R, @D, @IP)", con))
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

            using (SqlConnection con = new SqlConnection(CadenaConexionLegal))
            {
                con.Open();

                if (accion == "eliminar")
                {
                    if (tareaId <= 0) throw new InvalidOperationException("Tarea inválida.");
                    using (SqlCommand cmd = new SqlCommand("DELETE FROM dbo.LegalTareas WHERE TareaId = @Id", con))
                    {
                        cmd.Parameters.AddWithValue("@Id", tareaId);
                        if (cmd.ExecuteNonQuery() == 0) throw new InvalidOperationException("No se encontró la tarea.");
                    }
                    RegistrarAuditoria(con, context, usuario, "ELIMINAR", tareaId, "Eliminación de tarea");
                    context.Response.Write(js.Serialize(new { success = true, tareaId = tareaId }));
                    return;
                }

                if (accion == "toggle")
                {
                    if (tareaId <= 0) throw new InvalidOperationException("Tarea inválida.");
                    string nuevoEst = Str(data, "estado", "COMPLETADA").ToUpperInvariant();
                    int nuevoAv = (nuevoEst == "COMPLETADA") ? 100 : IntVal(data, "avance");
                    using (SqlCommand cmd = new SqlCommand(
                        "UPDATE dbo.LegalTareas SET Estado = @E, PorcentajeAvance = @A WHERE TareaId = @Id", con))
                    {
                        cmd.Parameters.AddWithValue("@E", nuevoEst);
                        cmd.Parameters.AddWithValue("@A", nuevoAv);
                        cmd.Parameters.AddWithValue("@Id", tareaId);
                        cmd.ExecuteNonQuery();
                    }
                    RegistrarAuditoria(con, context, usuario, "CAMBIAR_ESTADO", tareaId, nuevoEst + " (" + nuevoAv + "%)");
                    context.Response.Write(js.Serialize(new { success = true, tareaId = tareaId, estado = nuevoEst, avance = nuevoAv }));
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
                object fechaLim = FechaParam(Str(data, "fechaLimite"));
                string dep = Str(data, "dependencia");
                string sig = Str(data, "siguienteAccion");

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
                    RegistrarAuditoria(con, context, usuario, "EDITAR", tareaId, titulo);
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

                RegistrarAuditoria(con, context, usuario, "CREAR", tareaId, titulo);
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
