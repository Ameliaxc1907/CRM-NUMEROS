<%@ WebHandler Language="C#" Class="GuardarBitacoraHandler" %>

using System;
using System.Data.SqlClient;
using System.IO;
using System.Web;
using System.Web.Script.Serialization;
using System.Web.SessionState;

public class GuardarBitacoraHandler : IHttpHandler, IRequiresSessionState
{
    private static readonly string CadenaConexionLegal =
        @"Data Source=68.178.204.190;Initial Catalog=SistemaJuridicoLocal;User ID=numericasoft;Password=NumericaEcuador2026$;Connect Timeout=15;";

    public void ProcessRequest(HttpContext context)
    {
        context.Response.ContentType = "application/json; charset=utf-8";
        var js = new JavaScriptSerializer();

        bool autenticado = (context.User != null && context.User.Identity != null && context.User.Identity.IsAuthenticated) ||
                           (context.Session != null && (context.Session["userName"] != null || context.Session["usuario"] != null));
        if (!autenticado)
        {
            context.Response.StatusCode = 401;
            context.Response.Write(js.Serialize(new { success = false, mensaje = "Sesión no iniciada o expirada." }));
            return;
        }

        try
        {
            string body;
            using (var reader = new StreamReader(context.Request.InputStream))
            {
                body = reader.ReadToEnd();
            }

            var data = js.Deserialize<System.Collections.Generic.Dictionary<string, object>>(body);
            string accion = data != null && data.ContainsKey("accion") ? Convert.ToString(data["accion"]).ToLowerInvariant() : "crear";
            int bitacoraIdParam = 0;
            if (data != null && data.ContainsKey("bitacoraId") && data["bitacoraId"] != null)
                int.TryParse(Convert.ToString(data["bitacoraId"]), out bitacoraIdParam);

            string expedienteKey = data != null && data.ContainsKey("expedienteKey") ? Convert.ToString(data["expedienteKey"]) : "EXP-1";
            string tipoActuacion = data != null && data.ContainsKey("tipoActuacion") ? Convert.ToString(data["tipoActuacion"]) : "GESTION";
            string descripcion = data != null && data.ContainsKey("descripcion") ? Convert.ToString(data["descripcion"]) : "";
            bool esNotaInterna = data != null && data.ContainsKey("esNotaInterna") && Convert.ToBoolean(data["esNotaInterna"]);
            string usuario = data != null && data.ContainsKey("usuario") ? Convert.ToString(data["usuario"]) : "";

            if (string.IsNullOrWhiteSpace(usuario) && context.Session != null && context.Session["userName"] != null)
            {
                usuario = Convert.ToString(context.Session["userName"]);
            }
            if (string.IsNullOrWhiteSpace(usuario))
            {
                usuario = "Abogada Actuante";
            }

            int expId = 1;
            if (!string.IsNullOrEmpty(expedienteKey))
            {
                string cleanId = expedienteKey.Replace("EXP-", "").Replace("A-00", "").Replace("A-0", "").Replace("A-", "");
                int parsed;
                if (int.TryParse(cleanId, out parsed))
                    expId = parsed;
            }

            using (SqlConnection con = new SqlConnection(CadenaConexionLegal))
            {
                con.Open();
                if (accion == "editar")
                {
                    if (bitacoraIdParam <= 0)
                        throw new Exception("BitacoraId inválido.");

                    string sqlUpd = @"
                        UPDATE LegalBitacora
                        SET TipoActuacion = @TipoActuacion,
                            Descripcion = @Descripcion,
                            EsNotaInterna = @EsNotaInterna
                        WHERE BitacoraId = @BitacoraId";
                    using (SqlCommand cmd = new SqlCommand(sqlUpd, con))
                    {
                        cmd.Parameters.AddWithValue("@BitacoraId", bitacoraIdParam);
                        cmd.Parameters.AddWithValue("@TipoActuacion", (tipoActuacion ?? "GESTION").ToUpperInvariant());
                        cmd.Parameters.AddWithValue("@Descripcion", descripcion ?? "");
                        cmd.Parameters.AddWithValue("@EsNotaInterna", esNotaInterna);
                        int rows = cmd.ExecuteNonQuery();
                        context.Response.Write(js.Serialize(new { success = rows > 0, bitacoraId = bitacoraIdParam }));
                        return;
                    }
                }
                else if (accion == "eliminar")
                {
                    if (bitacoraIdParam <= 0)
                        throw new Exception("BitacoraId inválido.");

                    string sqlDel = "DELETE FROM LegalBitacora WHERE BitacoraId = @BitacoraId";
                    using (SqlCommand cmd = new SqlCommand(sqlDel, con))
                    {
                        cmd.Parameters.AddWithValue("@BitacoraId", bitacoraIdParam);
                        int rows = cmd.ExecuteNonQuery();
                        context.Response.Write(js.Serialize(new { success = rows > 0, bitacoraId = bitacoraIdParam }));
                        return;
                    }
                }

                string sql = @"
                    INSERT INTO LegalBitacora (ExpedienteId, TipoActuacion, Descripcion, EsNotaInterna, UsuarioResponsable, FechaActuacion, FechaRegistro)
                    VALUES (@ExpedienteId, @TipoActuacion, @Descripcion, @EsNotaInterna, @UsuarioResponsable, GETDATE(), GETDATE());
                    SELECT SCOPE_IDENTITY();";

                object newId = null;
                using (SqlCommand cmd = new SqlCommand(sql, con))
                {
                    cmd.Parameters.AddWithValue("@ExpedienteId", expId);
                    cmd.Parameters.AddWithValue("@TipoActuacion", (tipoActuacion ?? "GESTION").ToUpperInvariant());
                    cmd.Parameters.AddWithValue("@Descripcion", descripcion ?? "");
                    cmd.Parameters.AddWithValue("@EsNotaInterna", esNotaInterna);
                    cmd.Parameters.AddWithValue("@UsuarioResponsable", usuario);
                    newId = cmd.ExecuteScalar();
                }

                context.Response.Write(js.Serialize(new { success = true, bitacoraId = newId, expedienteId = expId }));
            }
        }
        catch (InvalidOperationException ex)
        {
            context.Response.StatusCode = 400;
            context.Response.Write(js.Serialize(new { success = false, mensaje = ex.Message }));
        }
        catch (Exception)
        {
            context.Response.StatusCode = 500;
            context.Response.Write(js.Serialize(new { success = false, mensaje = "Ocurrió un error al procesar la solicitud." }));
        }
    }

    public bool IsReusable { get { return false; } }
}
