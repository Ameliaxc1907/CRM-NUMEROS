<%@ WebHandler Language="C#" Class="GuardarFichaRelacionHandler" %>

using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using System.IO;
using System.Web;
using System.Web.Script.Serialization;
using System.Web.SessionState;

public class GuardarFichaRelacionHandler : IHttpHandler, IRequiresSessionState
{
    private static readonly string CadenaConexionLegal =
        @"Data Source=68.178.204.190;Initial Catalog=SistemaJuridicoLocal;User ID=numericasoft;Password=NumericaEcuador2026$;Connect Timeout=15;";

    private static int ParseExpId(string key)
    {
        if (string.IsNullOrWhiteSpace(key)) return 0;
        string clean = key.Replace("EXP-", "").Replace("A-00", "").Replace("A-0", "").Replace("A-", "");
        int id;
        return int.TryParse(clean, out id) ? id : 0;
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
            context.Response.Write(js.Serialize(new { success = false, mensaje = "Sesión no iniciada o expirada." }));
            return;
        }

        try
        {
            string body;
            using (var reader = new StreamReader(context.Request.InputStream))
                body = reader.ReadToEnd();

            var data = js.Deserialize<Dictionary<string, object>>(body);
            if (data == null)
                throw new Exception("Datos vacíos.");

            string accion = data.ContainsKey("accion") ? Convert.ToString(data["accion"]).Trim().ToLowerInvariant() : "";
            int expId = ParseExpId(data.ContainsKey("expedienteKey") ? Convert.ToString(data["expedienteKey"]) : "");
            if (expId <= 0)
                throw new Exception("Expediente inválido.");

            using (SqlConnection con = new SqlConnection(CadenaConexionLegal))
            {
                con.Open();

                if (accion == "contraparte")
                {
                    string nombre = data.ContainsKey("nombre") ? Convert.ToString(data["nombre"]).Trim() : "";
                    if (string.IsNullOrWhiteSpace(nombre))
                        throw new Exception("El nombre de la contraparte es obligatorio.");

                    string ident = data.ContainsKey("identificacion") ? Convert.ToString(data["identificacion"]).Trim() : "";
                    string abogado = data.ContainsKey("abogado") ? Convert.ToString(data["abogado"]).Trim() : "";
                    string contacto = data.ContainsKey("contacto") ? Convert.ToString(data["contacto"]).Trim() : "";

                    string sqlIns = @"
                        INSERT INTO dbo.LegalContrapartes (Nombre, Identificacion, AbogadoPatrocinador, ContactoAbogado, Activo)
                        VALUES (@Nombre, @Ident, @Abogado, @Contacto, 1);
                        SELECT CAST(SCOPE_IDENTITY() AS INT);";

                    int contraparteId;
                    using (SqlCommand cmd = new SqlCommand(sqlIns, con))
                    {
                        cmd.Parameters.AddWithValue("@Nombre", nombre);
                        cmd.Parameters.AddWithValue("@Ident", string.IsNullOrWhiteSpace(ident) ? (object)DBNull.Value : ident);
                        cmd.Parameters.AddWithValue("@Abogado", string.IsNullOrWhiteSpace(abogado) ? (object)DBNull.Value : abogado);
                        cmd.Parameters.AddWithValue("@Contacto", string.IsNullOrWhiteSpace(contacto) ? (object)DBNull.Value : contacto);
                        contraparteId = Convert.ToInt32(cmd.ExecuteScalar());
                    }

                    using (SqlCommand cmdUpd = new SqlCommand("UPDATE dbo.LegalExpedientes SET ContraparteId = @Cid WHERE ExpedienteId = @Eid", con))
                    {
                        cmdUpd.Parameters.AddWithValue("@Cid", contraparteId);
                        cmdUpd.Parameters.AddWithValue("@Eid", expId);
                        cmdUpd.ExecuteNonQuery();
                    }

                    context.Response.Write(js.Serialize(new
                    {
                        success = true,
                        contraparteId = contraparteId,
                        nombre = nombre,
                        abogado = abogado,
                        contacto = contacto
                    }));
                    return;
                }

                if (accion == "vincular")
                {
                    int destinoId = ParseExpId(data.ContainsKey("destinoKey") ? Convert.ToString(data["destinoKey"]) : "");
                    if (destinoId <= 0 || destinoId == expId)
                        throw new Exception("Seleccione un asunto destino válido.");

                    using (SqlCommand cmdUpd = new SqlCommand("UPDATE dbo.LegalExpedientes SET ExpedientePadreId = @PadreId WHERE ExpedienteId = @HijoId", con))
                    {
                        cmdUpd.Parameters.AddWithValue("@PadreId", expId);
                        cmdUpd.Parameters.AddWithValue("@HijoId", destinoId);
                        cmdUpd.ExecuteNonQuery();
                    }

                    context.Response.Write(js.Serialize(new
                    {
                        success = true,
                        expedienteId = expId,
                        destinoId = destinoId
                    }));
                    return;
                }

                throw new Exception("Acción no soportada.");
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
