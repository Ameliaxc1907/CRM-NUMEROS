<%@ WebHandler Language="C#" Class="GuardarComentario" %>

using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using System.IO;
using System.Web;
using System.Web.Script.Serialization;
using System.Web.SessionState;

public class GuardarComentario : IHttpHandler, IRequiresSessionState
{
    private static readonly string CadenaConexionLegal =
        @"Data Source=68.178.204.190;Initial Catalog=SistemaJuridicoLocal;User ID=numericasoft;Password=NumericaEcuador2026$;Connect Timeout=15;";

    public bool IsReusable { get { return false; } }

    private static string UsuarioActual(HttpContext c)
    {
        if (c.Session != null)
        {
            if (c.Session["userName"] != null) return Convert.ToString(c.Session["userName"]);
            if (c.Session["usuario"] != null) return Convert.ToString(c.Session["usuario"]);
        }
        if (c.User != null && c.User.Identity != null && c.User.Identity.IsAuthenticated) return c.User.Identity.Name;
        return "Sistema";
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
            using (var r = new StreamReader(context.Request.InputStream)) body = r.ReadToEnd();
            var data = js.Deserialize<Dictionary<string, object>>(body);

            string accion = data != null && data.ContainsKey("accion") ? Convert.ToString(data["accion"]).Trim().ToLowerInvariant() : "listar";
            int tareaId = data != null && data.ContainsKey("tareaId") && data["tareaId"] != null ? Convert.ToInt32(data["tareaId"]) : 0;
            string texto = data != null && data.ContainsKey("texto") && data["texto"] != null ? Convert.ToString(data["texto"]).Trim() : "";
            if (tareaId <= 0) throw new InvalidOperationException("Tarea inválida.");

            using (SqlConnection con = new SqlConnection(CadenaConexionLegal))
            {
                con.Open();
                using (SqlCommand cmdTbl = new SqlCommand(@"
                    IF OBJECT_ID('dbo.LegalTareaComentarios', 'U') IS NULL
                    BEGIN
                        CREATE TABLE dbo.LegalTareaComentarios (
                            ComentarioId INT IDENTITY(1,1) PRIMARY KEY,
                            TareaId INT NOT NULL,
                            Usuario NVARCHAR(100) NOT NULL,
                            Texto NVARCHAR(1000) NOT NULL,
                            FechaCreacion DATETIME NOT NULL DEFAULT GETDATE()
                        );
                        CREATE INDEX IX_LegalTareaComentarios_TareaId ON dbo.LegalTareaComentarios (TareaId);
                    END", con))
                {
                    cmdTbl.ExecuteNonQuery();
                }

                if (accion == "crear")
                {
                    if (string.IsNullOrWhiteSpace(texto)) throw new InvalidOperationException("Escribe un comentario.");
                    if (texto.Length > 1000) texto = texto.Substring(0, 1000);
                    using (SqlCommand cmd = new SqlCommand("INSERT INTO dbo.LegalTareaComentarios (TareaId, Usuario, Texto, FechaCreacion) VALUES (@T, @U, @X, DATEADD(hour, -5, GETUTCDATE()))", con))
                    {
                        cmd.Parameters.AddWithValue("@T", tareaId);
                        cmd.Parameters.AddWithValue("@U", UsuarioActual(context));
                        cmd.Parameters.AddWithValue("@X", texto);
                        cmd.ExecuteNonQuery();
                    }
                }

                var items = new List<object>();
                using (SqlCommand cmd = new SqlCommand("SELECT Usuario, Texto, FechaCreacion FROM dbo.LegalTareaComentarios WHERE TareaId = @T ORDER BY FechaCreacion DESC, ComentarioId DESC", con))
                {
                    cmd.Parameters.AddWithValue("@T", tareaId);
                    using (SqlDataReader rd = cmd.ExecuteReader())
                    {
                        while (rd.Read())
                            items.Add(new { usuario = Convert.ToString(rd["Usuario"]), texto = Convert.ToString(rd["Texto"]), fecha = Convert.ToDateTime(rd["FechaCreacion"]).ToString("dd/MM/yyyy HH:mm") });
                    }
                }
                context.Response.Write(js.Serialize(new { success = true, items = items, total = items.Count }));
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
            context.Response.Write(js.Serialize(new { success = false, error = "Ocurrió un error al procesar el comentario." }));
        }
    }
}
