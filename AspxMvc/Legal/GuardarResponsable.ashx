<%@ WebHandler Language="C#" Class="GuardarResponsableHandler" %>

using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using System.IO;
using System.Web;
using System.Web.Script.Serialization;
using System.Web.SessionState;

public class GuardarResponsableHandler : IHttpHandler, IRequiresSessionState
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
            context.Response.Write(js.Serialize(new { success = false, error = "Sesión no iniciada o expirada." }));
            return;
        }

        try
        {
            if (string.Equals(context.Request.HttpMethod, "GET", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(context.Request.QueryString["accion"], "listar", StringComparison.OrdinalIgnoreCase))
            {
                var lista = new List<string>();
                var detalles = new List<object>();
                using (SqlConnection con = new SqlConnection(CadenaConexionLegal))
                {
                    con.Open();
                    using (SqlCommand cmd = new SqlCommand("SELECT Nombre, ISNULL(Cargo,'') AS Cargo FROM dbo.LegalResponsables WHERE Activo = 1 ORDER BY Nombre", con))
                    using (SqlDataReader r = cmd.ExecuteReader())
                    {
                        while (r.Read())
                        {
                            string nom = Convert.ToString(r["Nombre"]);
                            string car = Convert.ToString(r["Cargo"]);
                            lista.Add(nom);
                            detalles.Add(new { nombre = nom, cargo = car });
                        }
                    }
                }
                context.Response.Write(js.Serialize(new { success = true, responsables = lista, detalles = detalles }));
                return;
            }

            string body;
            using (var reader = new StreamReader(context.Request.InputStream))
                body = reader.ReadToEnd();

            var data = js.Deserialize<Dictionary<string, object>>(body);
            string accion = data != null && data.ContainsKey("accion") ? Convert.ToString(data["accion"]).Trim().ToLowerInvariant() : "crear";

            int responsableId = 0;
            if (data != null && data.ContainsKey("responsableId") && data["responsableId"] != null)
                int.TryParse(Convert.ToString(data["responsableId"]), out responsableId);

            string nombre = data != null && data.ContainsKey("nombre") ? Convert.ToString(data["nombre"] ?? "").Trim() : "";
            string cargo = data != null && data.ContainsKey("cargo") ? Convert.ToString(data["cargo"] ?? "").Trim() : "Abogada / Responsable";
            if (string.IsNullOrWhiteSpace(cargo)) cargo = "Abogada / Responsable";
            bool activo = data == null || !data.ContainsKey("activo") || data["activo"] == null || Convert.ToBoolean(data["activo"]);

            if (accion != "eliminar" && string.IsNullOrWhiteSpace(nombre))
                throw new InvalidOperationException("El nombre del responsable es obligatorio.");

            using (SqlConnection con = new SqlConnection(CadenaConexionLegal))
            {
                con.Open();

                if (accion == "eliminar")
                {
                    if (responsableId <= 0) throw new InvalidOperationException("ResponsableId inválido.");
                    using (SqlCommand cmd = new SqlCommand("DELETE FROM dbo.LegalResponsables WHERE ResponsableId = @Id", con))
                    {
                        cmd.Parameters.AddWithValue("@Id", responsableId);
                        if (cmd.ExecuteNonQuery() == 0)
                            throw new InvalidOperationException("No se encontró el responsable a eliminar.");
                    }
                    context.Response.Write(js.Serialize(new { success = true, responsableId = responsableId }));
                    return;
                }

                if (accion == "editar")
                {
                    if (responsableId <= 0) throw new InvalidOperationException("ResponsableId inválido.");

                    string nombreAnterior = "";
                    using (SqlCommand cmdOld = new SqlCommand("SELECT Nombre FROM dbo.LegalResponsables WHERE ResponsableId = @Id", con))
                    {
                        cmdOld.Parameters.AddWithValue("@Id", responsableId);
                        object o = cmdOld.ExecuteScalar();
                        if (o == null) throw new InvalidOperationException("No se encontró el responsable a editar.");
                        nombreAnterior = Convert.ToString(o);
                    }

                    using (SqlCommand cmdDup = new SqlCommand("SELECT COUNT(*) FROM dbo.LegalResponsables WHERE UPPER(Nombre) = UPPER(@Nombre) AND ResponsableId <> @Id", con))
                    {
                        cmdDup.Parameters.AddWithValue("@Nombre", nombre);
                        cmdDup.Parameters.AddWithValue("@Id", responsableId);
                        if (Convert.ToInt32(cmdDup.ExecuteScalar()) > 0)
                            throw new InvalidOperationException("Ya existe otro responsable con ese nombre.");
                    }

                    using (SqlCommand cmdCol = new SqlCommand("IF COL_LENGTH('dbo.LegalResponsables','FotoBase64') IS NULL ALTER TABLE dbo.LegalResponsables ADD FotoBase64 NVARCHAR(MAX) NULL;", con))
                        cmdCol.ExecuteNonQuery();
                    using (SqlCommand cmdUpd = new SqlCommand(
                        "UPDATE dbo.LegalResponsables SET Nombre = @Nombre, Cargo = @Cargo, Activo = @Activo, FotoBase64 = @Foto WHERE ResponsableId = @Id", con))
                    {
                        cmdUpd.Parameters.AddWithValue("@Nombre", nombre);
                        cmdUpd.Parameters.AddWithValue("@Cargo", cargo);
                        cmdUpd.Parameters.AddWithValue("@Activo", activo);
                        string fotoBase64 = data != null && data.ContainsKey("fotoBase64") && data["fotoBase64"] != null ? Convert.ToString(data["fotoBase64"]).Trim() : "";
                        cmdUpd.Parameters.AddWithValue("@Foto", string.IsNullOrEmpty(fotoBase64) ? (object)DBNull.Value : fotoBase64);
                        cmdUpd.Parameters.AddWithValue("@Id", responsableId);
                        cmdUpd.ExecuteNonQuery();
                    }

                    if (!string.Equals(nombreAnterior, nombre, StringComparison.Ordinal))
                    {
                        using (SqlCommand cmdSync = new SqlCommand(
                            "UPDATE dbo.LegalExpedientes SET AbogadaResponsable = @Nuevo WHERE AbogadaResponsable = @Anterior", con))
                        {
                            cmdSync.Parameters.AddWithValue("@Nuevo", nombre);
                            cmdSync.Parameters.AddWithValue("@Anterior", nombreAnterior);
                            cmdSync.ExecuteNonQuery();
                        }
                    }

                    context.Response.Write(js.Serialize(new { success = true, responsableId = responsableId, nombre = nombre, cargo = cargo, activo = activo }));
                    return;
                }

                // crear
                using (SqlCommand cmdDup = new SqlCommand("SELECT COUNT(*) FROM dbo.LegalResponsables WHERE UPPER(Nombre) = UPPER(@Nombre)", con))
                {
                    cmdDup.Parameters.AddWithValue("@Nombre", nombre);
                    if (Convert.ToInt32(cmdDup.ExecuteScalar()) > 0)
                        throw new InvalidOperationException("Ya existe un responsable con ese nombre.");
                }

                using (SqlCommand cmdIns = new SqlCommand(
                    "INSERT INTO dbo.LegalResponsables (Nombre, Cargo, Activo) VALUES (@Nombre, @Cargo, @Activo); SELECT CAST(SCOPE_IDENTITY() AS INT);", con))
                {
                    cmdIns.Parameters.AddWithValue("@Nombre", nombre);
                    cmdIns.Parameters.AddWithValue("@Cargo", cargo);
                    cmdIns.Parameters.AddWithValue("@Activo", activo);
                    responsableId = Convert.ToInt32(cmdIns.ExecuteScalar());
                }

                context.Response.Write(js.Serialize(new { success = true, responsableId = responsableId, nombre = nombre, cargo = cargo, activo = activo }));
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
