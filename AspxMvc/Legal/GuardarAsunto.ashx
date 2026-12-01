<%@ WebHandler Language="C#" Class="GuardarAsuntoHandler" %>
<%@ Assembly Name="AspxMvc" %>

using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using System.IO;
using System.Web;
using System.Web.Script.Serialization;
using System.Web.SessionState;
using AspxMvc.Legal.Datos;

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
            string qsAccion = (context.Request["accion"] ?? "").Trim().ToLowerInvariant();
            if (qsAccion == "exportar_excel")
            {
                ExportarCatalogoExcel(context);
                return;
            }

            string body;
            using (var reader = new StreamReader(context.Request.InputStream))
                body = reader.ReadToEnd();

            var data = js.Deserialize<Dictionary<string, object>>(body);
            if (data == null)
                throw new Exception("Datos vacíos.");

            string accion = data.ContainsKey("accion") ? Convert.ToString(data["accion"]).Trim().ToLowerInvariant() : "crear";

            if (accion == "reasignar_masivo")
            {
                string origen = data.ContainsKey("origen") && data["origen"] != null ? Convert.ToString(data["origen"]).Trim() : "";
                string destino = data.ContainsKey("destino") && data["destino"] != null ? Convert.ToString(data["destino"]).Trim() : "";
                if (string.IsNullOrWhiteSpace(origen) || string.IsNullOrWhiteSpace(destino))
                    throw new Exception("Selecciona el responsable actual y la nueva abogada responsable.");
                if (origen.Equals(destino, StringComparison.OrdinalIgnoreCase))
                    throw new Exception("El responsable origen y destino deben ser distintos.");

                int actualizados = 0;
                using (SqlConnection con = new SqlConnection(CadenaConexionLegal))
                {
                    con.Open();
                    using (SqlCommand cmdChk = new SqlCommand("SELECT COUNT(*) FROM dbo.LegalResponsables WHERE Activo = 1 AND LTRIM(RTRIM(Nombre)) = @Dest", con))
                    {
                        cmdChk.Parameters.AddWithValue("@Dest", destino);
                        if (Convert.ToInt32(cmdChk.ExecuteScalar()) == 0)
                            throw new Exception("La responsable de destino no está activa en Configuración Legal.");
                    }
                    using (SqlCommand cmdReasig = new SqlCommand(@"
                        UPDATE dbo.LegalExpedientes
                        SET AbogadaResponsable = @Dest
                        WHERE LTRIM(RTRIM(ISNULL(AbogadaResponsable, ''))) = @Orig", con))
                    {
                        cmdReasig.Parameters.AddWithValue("@Dest", destino);
                        cmdReasig.Parameters.AddWithValue("@Orig", origen);
                        actualizados = cmdReasig.ExecuteNonQuery();
                    }
                }
                context.Response.Write(js.Serialize(new { success = true, actualizados = actualizados }));
                return;
            }

            string titulo = data.ContainsKey("titulo") ? Convert.ToString(data["titulo"]).Trim() : "";
            if (string.IsNullOrWhiteSpace(titulo))
                throw new Exception("El título del asunto es obligatorio.");

            int clienteId = (data.ContainsKey("clienteId") && data["clienteId"] != null) ? Convert.ToInt32(data["clienteId"]) : 0;
            int paisId = (data.ContainsKey("paisId") && data["paisId"] != null) ? Convert.ToInt32(data["paisId"]) : 0;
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

                    string paisNombreEd = "";
                    if (paisId > 0)
                    {
                        using (SqlCommand cmdP = new SqlCommand("SELECT TOP 1 Nombre FROM dbo.LegalPaises WHERE PaisId = @P", con))
                        {
                            cmdP.Parameters.AddWithValue("@P", paisId);
                            object op = cmdP.ExecuteScalar();
                            if (op != null && op != DBNull.Value) paisNombreEd = Convert.ToString(op).Trim();
                        }
                        if (!string.IsNullOrEmpty(paisNombreEd))
                            ambito = paisNombreEd.Equals("Ecuador", StringComparison.OrdinalIgnoreCase) ? "LOCAL" : "INTERNACIONAL";
                    }
                    string clienteNombreEd = "";
                    if (clienteId > 0)
                    {
                        using (SqlCommand cmdC = new SqlCommand("SELECT TOP 1 NombreRazonSocial FROM dbo.LegalClientes WHERE ClienteId = @C", con))
                        {
                            cmdC.Parameters.AddWithValue("@C", clienteId);
                            object oc = cmdC.ExecuteScalar();
                            if (oc != null && oc != DBNull.Value) clienteNombreEd = Convert.ToString(oc).Trim();
                        }
                    }

                    string sqlUpd = @"
                        UPDATE dbo.LegalExpedientes
                        SET Titulo = @Titulo,
                            ClienteId = CASE WHEN @ClienteId > 0 THEN @ClienteId ELSE ClienteId END,
                            PaisId = CASE WHEN @PaisId > 0 THEN @PaisId ELSE PaisId END,
                            Ambito = CASE WHEN @PaisId > 0 THEN @Ambito ELSE Ambito END,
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
                        cmd.Parameters.AddWithValue("@ClienteId", clienteId);
                        cmd.Parameters.AddWithValue("@PaisId", paisId);
                        cmd.Parameters.AddWithValue("@Ambito", ambito);
                        cmd.Parameters.AddWithValue("@Materia", materia);
                        cmd.Parameters.AddWithValue("@Estado", estado);
                        cmd.Parameters.AddWithValue("@Responsable", responsable);
                        cmd.Parameters.AddWithValue("@Entidad", string.IsNullOrWhiteSpace(entidad) ? (object)DBNull.Value : entidad);
                        cmd.Parameters.AddWithValue("@Proceso", string.IsNullOrWhiteSpace(proceso) ? (object)DBNull.Value : proceso);
                        cmd.Parameters.AddWithValue("@FechaCierre", fechaCierre.HasValue ? (object)fechaCierre.Value : DBNull.Value);
                        int rows = cmd.ExecuteNonQuery();
                        if (rows <= 0) throw new Exception("No se encontró el expediente.");
                    }

                    NotionSyncService.SincronizarAsuntoAsync(expId, "", titulo, estado, responsable, fechaCierre);

                    context.Response.Write(js.Serialize(new
                    {
                        success = true,
                        expedienteId = expId,
                        titulo = titulo,
                        clienteId = clienteId,
                        cliente = clienteNombreEd,
                        paisId = paisId,
                        pais = paisNombreEd,
                        ambito = ambito,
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

                NotionSyncService.SincronizarAsuntoAsync(newExpId, codigo, titulo, estado, responsable, fechaCierre);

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

    private static void ExportarCatalogoExcel(HttpContext context)
    {
        string rawIds = (context.Request["ids"] ?? "").Trim();
        var idList = new List<int>();
        if (!string.IsNullOrEmpty(rawIds))
        {
            foreach (string part in rawIds.Split(','))
            {
                int idVal;
                if (int.TryParse(part.Replace("EXP-", "").Trim(), out idVal) && idVal > 0)
                    idList.Add(idVal);
            }
        }

        context.Response.Clear();
        context.Response.ContentType = "application/vnd.ms-excel";
        context.Response.ContentEncoding = System.Text.Encoding.UTF8;
        context.Response.Charset = "utf-8";
        context.Response.AddHeader("Content-Disposition", "attachment; filename=Catalogo_Asuntos_Legal.xls");

        var sb = new System.Text.StringBuilder();
        sb.AppendLine("<html><head><meta http-equiv=\"Content-Type\" content=\"text/html; charset=utf-8\" />");
        sb.AppendLine("<style>");
        sb.AppendLine("body{font-family:Calibri,Arial,sans-serif;font-size:11pt;color:#1E293B;}");
        sb.AppendLine("table{border-collapse:collapse;width:100%;}");
        sb.AppendLine("th{background-color:#0F294A;color:#FFFFFF;font-weight:bold;border:1px solid #D1D5DB;padding:8px 10px;text-align:left;font-size:10.5pt;}");
        sb.AppendLine("td{border:1px solid #D1D5DB;padding:7px 10px;vertical-align:middle;font-size:10pt;}");
        sb.AppendLine("</style></head><body>");

        string fechaGen = DateTime.UtcNow.AddHours(-5).ToString("dd/MM/yyyy HH:mm");
        sb.AppendLine("<table>");
        sb.AppendLine("<tr><td colspan=\"8\" style=\"background:#0F294A;color:#FFFFFF;font-size:13pt;font-weight:bold;padding:12px 10px;border:1px solid #0F294A;\">CATÁLOGO DE ASUNTOS LEGALES — Numeros-Asesoría Legal y Tributaria</td></tr>");
        sb.AppendLine("<tr><td colspan=\"8\" style=\"background:#EFF6FF;color:#334155;font-size:9.5pt;padding:6px 10px;border:1px solid #D1D5DB;\">Generado el: " + HttpUtility.HtmlEncode(fechaGen) + "</td></tr>");
        sb.AppendLine("<tr>");
        sb.AppendLine("<th style=\"width:110px;\">Código</th>");
        sb.AppendLine("<th style=\"width:280px;\">Asunto</th>");
        sb.AppendLine("<th style=\"width:200px;\">Cliente</th>");
        sb.AppendLine("<th style=\"width:110px;\">País</th>");
        sb.AppendLine("<th style=\"width:130px;\">Tipo / Materia</th>");
        sb.AppendLine("<th style=\"width:120px;\">Estado</th>");
        sb.AppendLine("<th style=\"width:170px;\">Responsable</th>");
        sb.AppendLine("<th style=\"width:130px;\">Fecha Vencimiento</th>");
        sb.AppendLine("</tr>");

        using (SqlConnection con = new SqlConnection(CadenaConexionLegal))
        {
            con.Open();
            string whereClause = idList.Count > 0 ? "WHERE e.ExpedienteId IN (" + string.Join(",", idList) + ")" : "";
            string sql = @"
                SELECT e.ExpedienteId, e.CodigoIdentificador, e.Titulo,
                       ISNULL(c.NombreRazonSocial, 'Sin cliente') AS Cliente,
                       ISNULL(p.Nombre, 'Ecuador') AS Pais,
                       ISNULL(e.Materia, 'General') AS Materia,
                       ISNULL(e.Estado, 'ACTIVO') AS Estado,
                       ISNULL(NULLIF(LTRIM(RTRIM(e.AbogadaResponsable)), ''), 'Sin asignar') AS Responsable,
                       e.FechaCierre
                FROM dbo.LegalExpedientes e
                LEFT JOIN dbo.LegalClientes c ON e.ClienteId = c.ClienteId
                LEFT JOIN dbo.LegalPaises p ON e.PaisId = p.PaisId
                " + whereClause + @"
                ORDER BY e.ExpedienteId DESC";

            using (SqlCommand cmd = new SqlCommand(sql, con))
            using (SqlDataReader r = cmd.ExecuteReader())
            {
                int idx = 0;
                while (r.Read())
                {
                    string bg = (idx % 2 == 1) ? "#F8FAFC" : "#FFFFFF";
                    idx++;
                    string cod = Convert.ToString(r["CodigoIdentificador"] ?? "");
                    if (string.IsNullOrWhiteSpace(cod)) cod = "EXP-" + r["ExpedienteId"];
                    string tit = Convert.ToString(r["Titulo"] ?? "");
                    string cli = Convert.ToString(r["Cliente"] ?? "");
                    string pais = Convert.ToString(r["Pais"] ?? "");
                    string mat = Convert.ToString(r["Materia"] ?? "");
                    string est = Convert.ToString(r["Estado"] ?? "");
                    string resp = Convert.ToString(r["Responsable"] ?? "");
                    string vence = r["FechaCierre"] == DBNull.Value ? "Por definir" : Convert.ToDateTime(r["FechaCierre"]).ToString("dd/MM/yyyy");

                    sb.Append("<tr style=\"background-color:").Append(bg).Append(";\">")
                      .Append("<td style=\"font-weight:bold;\">").Append(HttpUtility.HtmlEncode(cod)).Append("</td>")
                      .Append("<td>").Append(HttpUtility.HtmlEncode(tit)).Append("</td>")
                      .Append("<td>").Append(HttpUtility.HtmlEncode(cli)).Append("</td>")
                      .Append("<td>").Append(HttpUtility.HtmlEncode(pais)).Append("</td>")
                      .Append("<td>").Append(HttpUtility.HtmlEncode(mat)).Append("</td>")
                      .Append("<td>").Append(HttpUtility.HtmlEncode(est)).Append("</td>")
                      .Append("<td>").Append(HttpUtility.HtmlEncode(resp)).Append("</td>")
                      .Append("<td>").Append(HttpUtility.HtmlEncode(vence)).Append("</td>")
                      .AppendLine("</tr>");
                }
            }
        }

        sb.AppendLine("</table></body></html>");
        context.Response.Write(sb.ToString());
    }

    public bool IsReusable { get { return false; } }
}
