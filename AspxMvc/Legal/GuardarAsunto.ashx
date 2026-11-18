<%@ WebHandler Language="C#" Class="GuardarAsuntoHandler" %>

using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using System.IO;
using System.Web;
using System.Web.Script.Serialization;
using System.Web.SessionState;

public class GuardarAsuntoHandler : IHttpHandler, IRequiresSessionState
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
                body = reader.ReadToEnd();

            var data = js.Deserialize<Dictionary<string, object>>(body);
            if (data == null)
                throw new Exception("Datos vacíos.");

            string accion = data.ContainsKey("accion") ? Convert.ToString(data["accion"]).Trim().ToLowerInvariant() : "crear";

            string titulo = data.ContainsKey("titulo") ? Convert.ToString(data["titulo"]).Trim() : "";
            if (string.IsNullOrWhiteSpace(titulo))
                throw new Exception("El título del asunto es obligatorio.");

            int clienteId = data.ContainsKey("clienteId") ? Convert.ToInt32(data["clienteId"]) : 1;
            int paisId = data.ContainsKey("paisId") ? Convert.ToInt32(data["paisId"]) : 1;
            string ambito = (data.ContainsKey("ambito") ? Convert.ToString(data["ambito"]) : "LOCAL").Trim().ToUpperInvariant();
            if (ambito != "INTERNACIONAL") ambito = "LOCAL";
            string materia = data.ContainsKey("materia") ? Convert.ToString(data["materia"]).Trim() : "General";
            if (string.IsNullOrWhiteSpace(materia)) materia = "General";
            string estado = (data.ContainsKey("estado") ? Convert.ToString(data["estado"]) : "ACTIVO").Trim().ToUpperInvariant();
            if (string.IsNullOrWhiteSpace(estado)) estado = "ACTIVO";
            string responsable = data.ContainsKey("responsable") ? Convert.ToString(data["responsable"]).Trim() : "Abogada 1";
            if (string.IsNullOrWhiteSpace(responsable)) responsable = "Abogada 1";
            string entidad = data.ContainsKey("entidad") ? Convert.ToString(data["entidad"]).Trim() : "";
            string proceso = data.ContainsKey("proceso") ? Convert.ToString(data["proceso"]).Trim() : "";
            string fechaCierreStr = data.ContainsKey("fechaCierre") ? Convert.ToString(data["fechaCierre"]).Trim() : "";

            DateTime? fechaCierre = null;
            DateTime parsedDate;
            if (!string.IsNullOrWhiteSpace(fechaCierreStr) && DateTime.TryParse(fechaCierreStr, out parsedDate))
                fechaCierre = parsedDate;

            using (SqlConnection con = new SqlConnection(CadenaConexionLegal))
            {
                con.Open();

                if (accion == "editar")
                {
                    string expKey = data.ContainsKey("expedienteKey") ? Convert.ToString(data["expedienteKey"]).Trim() : "";
                    string cleanId = expKey.Replace("EXP-", "").Replace("A-00", "").Replace("A-0", "").Replace("A-", "");
                    int expId;
                    if (!int.TryParse(cleanId, out expId) || expId <= 0)
                        throw new Exception("Expediente inválido.");

                    string sqlUpd = @"
                        UPDATE dbo.LegalExpedientes
                        SET Titulo = @Titulo,
                            Materia = @Materia,
                            Estado = @Estado,
                            AbogadaResponsable = @Responsable,
                            EntidadJudicatura = @Entidad,
                            NumeroProceso = @Proceso,
                            FechaCierre = @FechaCierre
                        WHERE ExpedienteId = @ExpedienteId";

                    using (SqlCommand cmd = new SqlCommand(sqlUpd, con))
                    {
                        cmd.Parameters.AddWithValue("@ExpedienteId", expId);
                        cmd.Parameters.AddWithValue("@Titulo", titulo);
                        cmd.Parameters.AddWithValue("@Materia", materia);
                        cmd.Parameters.AddWithValue("@Estado", estado);
                        cmd.Parameters.AddWithValue("@Responsable", responsable);
                        cmd.Parameters.AddWithValue("@Entidad", string.IsNullOrWhiteSpace(entidad) ? (object)DBNull.Value : entidad);
                        cmd.Parameters.AddWithValue("@Proceso", string.IsNullOrWhiteSpace(proceso) ? (object)DBNull.Value : proceso);
                        cmd.Parameters.AddWithValue("@FechaCierre", fechaCierre.HasValue ? (object)fechaCierre.Value : DBNull.Value);
                        int rows = cmd.ExecuteNonQuery();
                        if (rows <= 0) throw new Exception("No se encontró el expediente.");
                    }

                    context.Response.Write(js.Serialize(new
                    {
                        success = true,
                        expedienteId = expId,
                        titulo = titulo,
                        materia = materia,
                        estado = estado,
                        responsable = responsable,
                        entidad = string.IsNullOrWhiteSpace(entidad) ? "Por definir" : entidad,
                        proceso = proceso,
                        vence = fechaCierre.HasValue ? fechaCierre.Value.ToString("dd/MM/yyyy") : "Por definir"
                    }));
                    return;
                }

                int nextNum = 1;
                using (SqlCommand cmdMax = new SqlCommand("SELECT ISNULL(MAX(ExpedienteId), 0) + 1 FROM dbo.LegalExpedientes", con))
                    nextNum = Convert.ToInt32(cmdMax.ExecuteScalar());

                string prefijo = ambito == "INTERNACIONAL" ? "EXP-INT" : "EXP-EC";
                string codigo = string.Format("{0}-{1}-{2:000}", prefijo, DateTime.Now.Year, nextNum);

                string sqlInsert = @"
                    INSERT INTO dbo.LegalExpedientes
                        (CodigoIdentificador, Titulo, ClienteId, PaisId, Ambito, Materia, Estado, AbogadaResponsable, FechaApertura, FechaCierre)
                    VALUES
                        (@Codigo, @Titulo, @ClienteId, @PaisId, @Ambito, @Materia, @Estado, @Responsable, GETDATE(), @FechaCierre);
                    SELECT CAST(SCOPE_IDENTITY() AS INT);";

                int newExpId;
                using (SqlCommand cmd = new SqlCommand(sqlInsert, con))
                {
                    cmd.Parameters.AddWithValue("@Codigo", codigo);
                    cmd.Parameters.AddWithValue("@Titulo", titulo);
                    cmd.Parameters.AddWithValue("@ClienteId", clienteId);
                    cmd.Parameters.AddWithValue("@PaisId", paisId);
                    cmd.Parameters.AddWithValue("@Ambito", ambito);
                    cmd.Parameters.AddWithValue("@Materia", materia);
                    cmd.Parameters.AddWithValue("@Estado", estado);
                    cmd.Parameters.AddWithValue("@Responsable", responsable);
                    cmd.Parameters.AddWithValue("@FechaCierre", fechaCierre.HasValue ? (object)fechaCierre.Value : DBNull.Value);
                    newExpId = Convert.ToInt32(cmd.ExecuteScalar());
                }

                string clienteNombre = "Cliente";
                using (SqlCommand cmdC = new SqlCommand("SELECT NombreRazonSocial FROM dbo.LegalClientes WHERE ClienteId = @Id", con))
                {
                    cmdC.Parameters.AddWithValue("@Id", clienteId);
                    object o = cmdC.ExecuteScalar();
                    if (o != null && o != DBNull.Value) clienteNombre = Convert.ToString(o);
                }

                string paisNombre = "Ecuador";
                using (SqlCommand cmdP = new SqlCommand("SELECT Nombre FROM dbo.LegalPaises WHERE PaisId = @Id", con))
                {
                    cmdP.Parameters.AddWithValue("@Id", paisId);
                    object o = cmdP.ExecuteScalar();
                    if (o != null && o != DBNull.Value) paisNombre = Convert.ToString(o);
                }

                context.Response.Write(js.Serialize(new
                {
                    success = true,
                    expedienteId = newExpId,
                    codigoIdentificador = codigo,
                    titulo = titulo,
                    cliente = clienteNombre,
                    pais = paisNombre,
                    ambito = ambito,
                    materia = materia,
                    estado = estado,
                    responsable = responsable,
                    vence = fechaCierre.HasValue ? fechaCierre.Value.ToString("dd/MM/yyyy") : "Por definir"
                }));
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
