<%@ WebHandler Language="C#" Class="GuardarPlantilla" %>

using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using System.IO;
using System.Web;
using System.Web.Script.Serialization;
using System.Web.SessionState;

public class GuardarPlantilla : IHttpHandler, IRequiresSessionState
{
    private static readonly string CadenaConexionLegal =
        @"Data Source=68.178.204.190;Initial Catalog=SistemaJuridicoLocal;User ID=numericasoft;Password=NumericaEcuador2026$;Connect Timeout=15;";

    public bool IsReusable { get { return false; } }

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

            string accion = data != null && data.ContainsKey("accion") ? Convert.ToString(data["accion"]).Trim().ToLowerInvariant() : "crear";
            int id = data != null && data.ContainsKey("plantillaId") && data["plantillaId"] != null ? Convert.ToInt32(data["plantillaId"]) : 0;
            string nombre = data != null && data.ContainsKey("nombre") && data["nombre"] != null ? Convert.ToString(data["nombre"]).Trim() : "";
            string pasosJson = data != null && data.ContainsKey("pasosJson") && data["pasosJson"] != null ? Convert.ToString(data["pasosJson"]).Trim() : "[]";

            using (SqlConnection con = new SqlConnection(CadenaConexionLegal))
            {
                con.Open();
                using (SqlCommand cmdTbl = new SqlCommand(@"
                    IF OBJECT_ID('dbo.LegalPlantillasTramite', 'U') IS NULL
                    CREATE TABLE dbo.LegalPlantillasTramite (
                        PlantillaId INT IDENTITY(1,1) PRIMARY KEY,
                        NombreTramite NVARCHAR(150) NOT NULL,
                        PasosJson NVARCHAR(MAX) NOT NULL,
                        FechaCreacion DATETIME NOT NULL DEFAULT GETDATE()
                    );", con))
                {
                    cmdTbl.ExecuteNonQuery();
                }

                if (accion == "eliminar")
                {
                    if (id <= 0) throw new InvalidOperationException("Plantilla inválida.");
                    using (SqlCommand cmd = new SqlCommand("DELETE FROM dbo.LegalPlantillasTramite WHERE PlantillaId = @Id", con))
                    {
                        cmd.Parameters.AddWithValue("@Id", id);
                        cmd.ExecuteNonQuery();
                    }
                    context.Response.Write(js.Serialize(new { success = true, plantillaId = id }));
                    return;
                }

                if (string.IsNullOrWhiteSpace(nombre))
                    throw new InvalidOperationException("El nombre del trámite es obligatorio.");

                if (accion == "editar" && id > 0)
                {
                    using (SqlCommand cmd = new SqlCommand("UPDATE dbo.LegalPlantillasTramite SET NombreTramite = @N, PasosJson = @P WHERE PlantillaId = @Id", con))
                    {
                        cmd.Parameters.AddWithValue("@N", nombre);
                        cmd.Parameters.AddWithValue("@P", pasosJson);
                        cmd.Parameters.AddWithValue("@Id", id);
                        cmd.ExecuteNonQuery();
                    }
                    context.Response.Write(js.Serialize(new { success = true, plantillaId = id }));
                    return;
                }

                using (SqlCommand cmd = new SqlCommand("INSERT INTO dbo.LegalPlantillasTramite (NombreTramite, PasosJson) OUTPUT INSERTED.PlantillaId VALUES (@N, @P)", con))
                {
                    cmd.Parameters.AddWithValue("@N", nombre);
                    cmd.Parameters.AddWithValue("@P", pasosJson);
                    int newId = Convert.ToInt32(cmd.ExecuteScalar());
                    context.Response.Write(js.Serialize(new { success = true, plantillaId = newId }));
                }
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
            context.Response.Write(js.Serialize(new { success = false, error = "Ocurrió un error al procesar la plantilla." }));
        }
    }
}
