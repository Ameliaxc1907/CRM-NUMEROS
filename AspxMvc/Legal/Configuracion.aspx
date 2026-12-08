<%@ Page Title="CONFIGURACIÓN LEGAL - Área Legal" Language="C#" MasterPageFile="~/Site1.Master" AutoEventWireup="true" %>
<%@ Import Namespace="System.Data.SqlClient" %>
<%@ Import Namespace="System.Text" %>
<script runat="server">
    private static readonly string CadenaConexionLegal =
        @"Data Source=68.178.204.190;Initial Catalog=SistemaJuridicoLocal;User ID=numericasoft;Password=NumericaEcuador2026$;Connect Timeout=15;";

    protected string HtmlFilasResponsables = "";
    protected string ResponsablesActivosJson = "[]";
    protected string HtmlFilasAuditoria = "";
    protected string CfgZoomAccountId = "", CfgZoomClientId = "", CfgZoomClientSecret = "";
    protected string CfgTeamsTenantId = "", CfgTeamsClientId = "", CfgTeamsClientSecret = "", CfgTeamsOrg = "";

    protected override void OnPreInit(EventArgs e)
    {
        Session["modulo"] = "LEGAL";
        base.OnPreInit(e);
    }

    protected void Page_Load(object sender, EventArgs e)
    {
        string op = (Request["op"] ?? "").Trim().ToLowerInvariant();
        if (op == "guardar_integraciones")
        {
            GuardarIntegracionesVideo();
            return;
        }
        CargarResponsables();
        CargarIntegracionesVideo();
        CargarAuditoria();
    }

    private void AsegurarTablaVideo(SqlConnection con)
    {
        using (SqlCommand cmd = new SqlCommand(@"
            IF OBJECT_ID('dbo.LegalConfigVideo', 'U') IS NULL
            BEGIN
                CREATE TABLE dbo.LegalConfigVideo (
                    ConfigId INT PRIMARY KEY,
                    ZoomAccountId NVARCHAR(150) NULL,
                    ZoomClientId NVARCHAR(150) NULL,
                    ZoomClientSecret NVARCHAR(250) NULL,
                    TeamsTenantId NVARCHAR(150) NULL,
                    TeamsClientId NVARCHAR(150) NULL,
                    TeamsClientSecret NVARCHAR(250) NULL,
                    TeamsOrganizerUser NVARCHAR(150) NULL,
                    FechaActualizacion DATETIME NOT NULL DEFAULT GETDATE()
                );
            END", con))
            cmd.ExecuteNonQuery();
    }

    private void CargarIntegracionesVideo()
    {
        try
        {
            using (SqlConnection con = new SqlConnection(CadenaConexionLegal))
            {
                con.Open();
                AsegurarTablaVideo(con);
                using (SqlCommand cmd = new SqlCommand("SELECT TOP 1 * FROM dbo.LegalConfigVideo WHERE ConfigId = 1", con))
                using (SqlDataReader r = cmd.ExecuteReader())
                {
                    if (r.Read())
                    {
                        CfgZoomAccountId = Convert.ToString(r["ZoomAccountId"] ?? "");
                        CfgZoomClientId = Convert.ToString(r["ZoomClientId"] ?? "");
                        CfgZoomClientSecret = Convert.ToString(r["ZoomClientSecret"] ?? "");
                        CfgTeamsTenantId = Convert.ToString(r["TeamsTenantId"] ?? "");
                        CfgTeamsClientId = Convert.ToString(r["TeamsClientId"] ?? "");
                        CfgTeamsClientSecret = Convert.ToString(r["TeamsClientSecret"] ?? "");
                        CfgTeamsOrg = Convert.ToString(r["TeamsOrganizerUser"] ?? "");
                    }
                }
            }
        }
        catch { }
    }

    private void GuardarIntegracionesVideo()
    {
        var js = new System.Web.Script.Serialization.JavaScriptSerializer();
        Response.Clear();
        Response.ContentType = "application/json; charset=utf-8";
        try
        {
            using (SqlConnection con = new SqlConnection(CadenaConexionLegal))
            {
                con.Open();
                AsegurarTablaVideo(con);
                string sql = @"
                    IF EXISTS (SELECT 1 FROM dbo.LegalConfigVideo WHERE ConfigId = 1)
                        UPDATE dbo.LegalConfigVideo
                        SET ZoomAccountId=@ZA, ZoomClientId=@ZC, ZoomClientSecret=@ZS,
                            TeamsTenantId=@TT, TeamsClientId=@TC, TeamsClientSecret=@TS, TeamsOrganizerUser=@TO,
                            FechaActualizacion=GETDATE()
                        WHERE ConfigId = 1;
                    ELSE
                        INSERT INTO dbo.LegalConfigVideo (ConfigId, ZoomAccountId, ZoomClientId, ZoomClientSecret, TeamsTenantId, TeamsClientId, TeamsClientSecret, TeamsOrganizerUser)
                        VALUES (1, @ZA, @ZC, @ZS, @TT, @TC, @TS, @TO);";
                using (SqlCommand cmd = new SqlCommand(sql, con))
                {
                    Func<string, object> p = k => { string v = (Request.Form[k] ?? "").Trim(); return string.IsNullOrEmpty(v) ? (object)DBNull.Value : v; };
                    cmd.Parameters.AddWithValue("@ZA", p("zoomAccountId"));
                    cmd.Parameters.AddWithValue("@ZC", p("zoomClientId"));
                    cmd.Parameters.AddWithValue("@ZS", p("zoomClientSecret"));
                    cmd.Parameters.AddWithValue("@TT", p("teamsTenantId"));
                    cmd.Parameters.AddWithValue("@TC", p("teamsClientId"));
                    cmd.Parameters.AddWithValue("@TS", p("teamsClientSecret"));
                    cmd.Parameters.AddWithValue("@TO", p("teamsOrganizerUser"));
                    cmd.ExecuteNonQuery();
                }
            }
            Response.Write(js.Serialize(new { success = true }));
        }
        catch (Exception ex)
        {
            Response.Write(js.Serialize(new { success = false, error = ex.Message }));
        }
        Response.End();
    }

    private void CargarResponsables()
    {
        var sb = new StringBuilder();
        var activosList = new System.Collections.Generic.List<object>();
        try
        {
            using (SqlConnection con = new SqlConnection(CadenaConexionLegal))
            {
                con.Open();
                using (SqlCommand cmdCol = new SqlCommand("IF COL_LENGTH('dbo.LegalResponsables','FotoBase64') IS NULL ALTER TABLE dbo.LegalResponsables ADD FotoBase64 NVARCHAR(MAX) NULL;", con))
                    cmdCol.ExecuteNonQuery();
                string sql = "SELECT ResponsableId, Nombre, ISNULL(Cargo,'Abogada / Responsable') AS Cargo, Activo, ISNULL(FotoBase64,'') AS FotoBase64 FROM dbo.LegalResponsables ORDER BY Activo DESC, Nombre ASC";
                using (SqlCommand cmd = new SqlCommand(sql, con))
                using (SqlDataReader r = cmd.ExecuteReader())
                {
                    while (r.Read())
                    {
                        int id = Convert.ToInt32(r["ResponsableId"]);
                        string nombre = Convert.ToString(r["Nombre"]);
                        string cargo = Convert.ToString(r["Cargo"]);
                        bool activo = Convert.ToBoolean(r["Activo"]);
                        if (activo) activosList.Add(new { id = id, nombre = nombre });
                        string foto = Convert.ToString(r["FotoBase64"]);
                        string[] pts = nombre.Trim().Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                        string ini = pts.Length >= 2 ? (pts[0].Substring(0, 1) + pts[1].Substring(0, 1)).ToUpper() : (nombre.Length >= 2 ? nombre.Substring(0, 2).ToUpper() : "RL");
                        string avatarHtml = !string.IsNullOrEmpty(foto)
                            ? "<img id='respImg_" + id + "' src='" + HttpUtility.HtmlAttributeEncode(foto) + "' alt='' style='width:32px;height:32px;border-radius:9999px;object-fit:cover;border:1.5px solid #cbd5e1;flex-shrink:0;' />"
                            : "<span style='width:32px;height:32px;border-radius:9999px;background:#0f2744;color:#fff;font-size:11px;font-weight:800;display:inline-flex;align-items:center;justify-content:center;flex-shrink:0;'>" + Server.HtmlEncode(ini) + "</span>";
                        string badge = activo
                            ? "<span class='resp-badge resp-badge--on'>ACTIVO</span>"
                            : "<span class='resp-badge resp-badge--off'>INACTIVO</span>";

                        sb.Append("<tr>")
                          .Append("<td><div style='display:flex;align-items:center;gap:10px;'>" + avatarHtml + "<strong>" + Server.HtmlEncode(nombre) + "</strong></div></td>")
                          .Append("<td>" + Server.HtmlEncode(cargo) + "</td>")
                          .Append("<td>" + badge + "</td>")
                          .Append("<td style='text-align:right;white-space:nowrap;'>")
                          .Append("<span role='button' tabindex='0' class='btn-row-edit' onclick=\"reasignarCargaResp(" + id + ", '" + HttpUtility.JavaScriptStringEncode(nombre) + "')\">🔄 Reasignar carga</span> ")
                          .Append("<span role='button' tabindex='0' class='btn-row-edit' onclick=\"abrirModalResp(" + id + ", '" + HttpUtility.JavaScriptStringEncode(nombre) + "', '" + HttpUtility.JavaScriptStringEncode(cargo) + "', " + (activo ? "true" : "false") + ")\">✏️ Editar</span> ")
                          .Append("<span role='button' tabindex='0' class='btn-row-del' onclick=\"eliminarResp(" + id + ", '" + HttpUtility.JavaScriptStringEncode(nombre) + "')\">🗑️ Eliminar</span>")
                          .Append("</td>")
                          .Append("</tr>");
                    }
                }
            }
        }
        catch (Exception)
        {
            sb.Append("<tr><td colspan='4' style='color:#dc2626;'>No se pudieron cargar los responsables. Inténtalo nuevamente.</td></tr>");
        }

        if (sb.Length == 0)
            sb.Append("<tr><td colspan='4' style='text-align:center;color:#64748b;padding:24px;'>No hay responsables registrados.</td></tr>");

        HtmlFilasResponsables = sb.ToString();
        ResponsablesActivosJson = new System.Web.Script.Serialization.JavaScriptSerializer().Serialize(activosList);
    }

    private void CargarAuditoria()
    {
        var sb = new StringBuilder();
        try
        {
            using (SqlConnection con = new SqlConnection(CadenaConexionLegal))
            {
                con.Open();
                string sql = "SELECT TOP 25 Usuario, Accion, Entidad, RegistroId, ISNULL(Detalle,'') AS Detalle, ISNULL(IpCliente,'') AS IpCliente, FechaEvento FROM dbo.LegalAuditoria ORDER BY FechaEvento DESC, AuditoriaId DESC";
                using (SqlCommand cmd = new SqlCommand(sql, con))
                using (SqlDataReader r = cmd.ExecuteReader())
                {
                    while (r.Read())
                    {
                        string usr = Convert.ToString(r["Usuario"]);
                        string rawAcc = Convert.ToString(r["Accion"]).ToUpperInvariant();
                        string rawEnt = Convert.ToString(r["Entidad"]);
                        int regId = r["RegistroId"] != DBNull.Value ? Convert.ToInt32(r["RegistroId"]) : 0;
                        string reg = regId > 0 ? ("#" + regId) : "";
                        string det = Convert.ToString(r["Detalle"]);
                        string ip = Convert.ToString(r["IpCliente"]);
                        DateTime f = Convert.ToDateTime(r["FechaEvento"]);

                        string ent = rawEnt;
                        if (ent.Equals("LegalTareas", StringComparison.OrdinalIgnoreCase)) ent = "Tarea";
                        else if (ent.Equals("LegalExpedientes", StringComparison.OrdinalIgnoreCase)) ent = "Expediente";
                        else if (ent.Equals("LegalContratos", StringComparison.OrdinalIgnoreCase)) ent = "Contrato";
                        else if (ent.Equals("Legal_IaAnalisis", StringComparison.OrdinalIgnoreCase)) ent = "Consulta Themis IA";
                        else if (ent.Equals("LegalAuditoria", StringComparison.OrdinalIgnoreCase)) ent = "Auditoría de seguridad";
                        else if (ent.Equals("LegalTokensAgendaMovil", StringComparison.OrdinalIgnoreCase)) ent = "Agenda móvil";
                        else if (ent.Equals("LegalCuentasOAuth", StringComparison.OrdinalIgnoreCase)) ent = "Cuenta vinculada";
                        else if (ent.Equals("LegalResponsables", StringComparison.OrdinalIgnoreCase)) ent = "Responsable";
                        else if (ent.Equals("LegalBitacora", StringComparison.OrdinalIgnoreCase)) ent = "Bitácora";
                        else if (ent.Equals("LegalPerfilesUsuario", StringComparison.OrdinalIgnoreCase)) ent = "Perfil de usuario";
                        else if (ent.Equals("LegalNotificacionesLeidas", StringComparison.OrdinalIgnoreCase)) ent = "Notificaciones";
                        else if (ent.StartsWith("Legal_", StringComparison.OrdinalIgnoreCase)) ent = ent.Substring(6);
                        else if (ent.StartsWith("Legal", StringComparison.OrdinalIgnoreCase) && ent.Length > 5) ent = ent.Substring(5);

                        string acc = rawAcc == "CAMBIAR_ESTADO" ? "Cambio de estado"
                            : (rawAcc == "CREAR" ? "Creación"
                            : (rawAcc == "ELIMINAR" ? "Eliminación"
                            : (rawAcc == "ACTUALIZAR" || rawAcc == "EDITAR" ? "Actualización"
                            : (rawAcc == "EXPORTAR_ZIP" ? "Exportación de expediente (ZIP)"
                            : (rawAcc == "EXPORTAR_AUDITORIA" ? "Exportación de auditoría"
                            : (rawAcc == "REGENERAR_TOKEN_ICS" ? "Regeneración de enlace móvil"
                            : (rawAcc == "IA_CREAR_TAREA" ? "Tarea creada con Themis IA"
                            : (rawAcc == "IA_ELIMINAR_CHAT" ? "Eliminación de chat Themis IA"
                            : (rawAcc == "IA_ACTUALIZAR_CONTRATO" ? "Contrato actualizado con Themis IA"
                            : rawAcc.Replace("_", " "))))))))));

                        if (rawAcc == "CAMBIAR_ESTADO" && !string.IsNullOrEmpty(det))
                            det = "Estado actualizado a " + det.Replace("EN_PROGRESO", "En progreso").Replace("BLOQUEADA", "Bloqueada").Replace("PENDIENTE", "Pendiente").Replace("COMPLETADA", "Completada");
                        else if (rawAcc == "IA_ELIMINAR_CHAT" && !string.IsNullOrEmpty(det))
                            det = "Se eliminó la conversación de Themis IA (ref. " + (det.Length > 8 ? det.Substring(0, 8) : det) + ")";
                        else if (rawAcc == "CREAR" && !string.IsNullOrEmpty(det))
                            det = "Nuevo registro en " + ent.ToLowerInvariant() + ": \"" + det + "\"";
                        else if (rawAcc == "ELIMINAR" && regId > 0)
                            det = "Se eliminó " + ent.ToLowerInvariant() + " #" + regId;

                        string cls = rawAcc == "CREAR" ? "aud-add" : (rawAcc == "ELIMINAR" ? "aud-del" : (rawAcc.StartsWith("CONVERTIR") ? "aud-conv" : "aud-upd"));

                        sb.Append("<tr>")
                          .Append("<td style='white-space:nowrap;color:#64748B;font-size:12px;'>" + f.ToString("dd/MM/yyyy HH:mm") + "</td>")
                          .Append("<td><strong>" + Server.HtmlEncode(usr) + "</strong></td>")
                          .Append("<td><span class='aud-pill " + cls + "'>" + Server.HtmlEncode(acc) + "</span></td>")
                          .Append("<td>" + Server.HtmlEncode(ent + " " + reg) + "</td>")
                          .Append("<td>" + Server.HtmlEncode(det) + "</td>")
                          .Append("<td style='color:#64748B;font-size:12px;'>" + Server.HtmlEncode(ip) + "</td>")
                          .Append("</tr>");
                    }
                }
            }
        }
        catch (Exception)
        {
            sb.Append("<tr><td colspan='6' style='color:#dc2626;'>No se pudo cargar la auditoría. Inténtalo nuevamente.</td></tr>");
        }

        if (sb.Length == 0)
            sb.Append("<tr><td colspan='6' style='text-align:center;color:#64748b;padding:24px;'>Aún no hay eventos de auditoría registrados.</td></tr>");

        HtmlFilasAuditoria = sb.ToString();
    }
</script>

<asp:Content ID="Content1" ContentPlaceHolderID="head" runat="server">
    <link href="LegalTypography.css" rel="stylesheet" />
    <script src="LegalSwalFix.js"></script>
    <style>
        .legal-page-container { width: 100%; margin: 0; padding: 18px 22px 26px; box-sizing: border-box; font-family: 'Segoe UI', system-ui, sans-serif; }
        .x-dashboard-hero {
            display: flex; align-items: center; justify-content: space-between; gap: 16px;
            padding: 18px 20px; margin-bottom: 16px; border-radius: 16px;
            border: 1px solid #dbeafe; border-top: 4px solid #1d4ed8;
            background: radial-gradient(circle at top right, rgba(29, 78, 216, .13), transparent 30%), linear-gradient(135deg, #ffffff 0%, #f8fbff 62%, #eef6ff 100%);
            box-shadow: 0 12px 30px rgba(15, 23, 42, .07);
        }
        .x-dashboard-hero h1 { margin: 0; color: #0b3352; font-size: clamp(1.35rem, 2vw, 1.8rem); font-weight: 900; letter-spacing: -.03em; }
        .x-dashboard-hero p { margin: 6px 0 0; color: #64748b; font-size: .88rem; }
        .btn-primary-legal {
            display: inline-flex; align-items: center; justify-content: center; gap: 6px;
            background: linear-gradient(135deg, #1d4ed8, #2563eb); color: #fff; border: none; border-radius: 10px;
            padding: 10px 18px; font-size: 13px; font-weight: 700; cursor: pointer;
            box-shadow: 0 6px 16px rgba(37, 99, 235, .25); user-select: none; transition: transform .12s, filter .15s;
        }
        .btn-primary-legal:hover { filter: brightness(1.07); transform: translateY(-1px); }
        .resp-card {
            background: #fff; border: 1px solid #e2e8f0; border-radius: 16px;
            box-shadow: 0 6px 20px rgba(15, 23, 42, .05); overflow: hidden;
        }
        .resp-card-header {
            display: flex; align-items: center; justify-content: space-between;
            padding: 16px 20px; border-bottom: 1px solid #f1f5f9;
        }
        .resp-card-header h2 { margin: 0; font-size: 16px; font-weight: 800; color: #0f172a; }
        .aud-card-header {
            display: flex; flex-direction: column; gap: 12px;
            padding: 16px 20px; border-bottom: 1px solid #f1f5f9;
        }
        .aud-card-header h2 { margin: 0; font-size: 16px; font-weight: 800; color: #0f172a; }
        .aud-toolbar {
            display: flex; flex-wrap: wrap; align-items: flex-end; gap: 8px; width: 100%;
        }
        .aud-field { display: flex; flex-direction: column; gap: 4px; }
        .aud-field--q { flex: 1 1 260px; min-width: 200px; }
        .aud-field--date { flex: 0 0 144px; width: 144px; }
        .aud-lbl {
            font-size: 11px; font-weight: 700; color: #64748b;
            text-transform: uppercase; letter-spacing: .04em; margin: 0; line-height: 1.1;
        }
        .aud-inp {
            height: 36px !important; min-height: 36px !important; max-width: none !important; width: 100% !important;
            padding: 6px 11px !important; border: 1px solid #cbd5e1 !important;
            border-radius: 8px !important; font-size: 13px !important;
            background: #fff !important; color: #0f172a !important;
            box-shadow: none !important; margin: 0 !important; box-sizing: border-box !important;
        }
        .aud-btn {
            display: inline-flex !important; align-items: center; justify-content: center; gap: 5px;
            height: 36px !important; padding: 0 14px !important; border-radius: 8px !important;
            font-size: 13px !important; font-weight: 700 !important; cursor: pointer; white-space: nowrap;
            text-decoration: none !important; box-sizing: border-box !important;
        }
        .aud-btn--pri { background: #0f172a !important; color: #fff !important; border: 1px solid #0f172a !important; }
        .aud-btn--sec { background: #f8fafc !important; color: #334155 !important; border: 1px solid #cbd5e1 !important; }
        .aud-pager {
            display: flex; flex-wrap: wrap; align-items: center; justify-content: space-between;
            gap: 10px; padding: 12px 20px; border-top: 1px solid #f1f5f9; background: #f8fafc;
        }
        .aud-pager-info { font-size: 12.5px; color: #64748b; font-weight: 600; }
        .aud-pager-btns { display: flex; flex-wrap: wrap; align-items: center; gap: 4px; }
        .aud-pg-btn {
            min-width: 32px; height: 32px; padding: 0 8px !important;
            border: 1px solid #cbd5e1 !important; border-radius: 7px !important;
            background: #fff !important; color: #334155 !important;
            font-size: 12.5px !important; font-weight: 700 !important; cursor: pointer;
            display: inline-flex !important; align-items: center; justify-content: center;
        }
        .aud-pg-btn:hover:not(:disabled) { border-color: #0f172a !important; color: #0f172a !important; }
        .aud-pg-btn.active { background: #0f172a !important; color: #fff !important; border-color: #0f172a !important; }
        .aud-pg-btn:disabled { opacity: .45; cursor: default; }
        .aud-pg-dots { padding: 0 4px; color: #94a3b8; font-size: 12.5px; font-weight: 700; }
        .resp-table { width: 100%; border-collapse: collapse; font-size: 13.5px; }
        .resp-table th {
            text-align: left; padding: 11px 20px; font-size: 11px; text-transform: uppercase;
            letter-spacing: .05em; color: #64748b; background: #f8fafc; border-bottom: 1px solid #e2e8f0;
        }
        .resp-table td { padding: 13px 20px; border-bottom: 1px solid #f1f5f9; color: #1e293b; }
        .resp-table tr:last-child td { border-bottom: none; }
        .resp-badge { display: inline-block; padding: 3px 10px; border-radius: 999px; font-size: 11px; font-weight: 700; }
        .resp-badge--on { background: #dcfce7; color: #15803d; }
        .resp-badge--off { background: #f1f5f9; color: #64748b; }
        .btn-row-edit, .btn-row-del {
            display: inline-flex; align-items: center; gap: 4px;
            border: 1px solid #e2e8f0; background: #fff; border-radius: 8px; padding: 5px 12px;
            font-size: 12px; font-weight: 600; cursor: pointer; color: #334155; user-select: none;
            transition: background .15s, border-color .15s, color .15s;
        }
        .btn-row-edit:hover { background: #eff6ff; border-color: #bfdbfe; color: #1d4ed8; }
        .btn-row-del:hover { background: #fef2f2; border-color: #fecaca; color: #dc2626; }
        .resp-modal-backdrop {
            display: none; position: fixed; top: 0; left: 0; right: 0; bottom: 0; width: 100%; height: 100%;
            background: linear-gradient(135deg, rgba(15, 23, 42, .58) 0%, rgba(11, 51, 82, .72) 100%);
            backdrop-filter: blur(4px); -webkit-backdrop-filter: blur(4px);
            z-index: 99999; align-items: center; justify-content: center;
        }
        .resp-modal-backdrop.open { display: flex; }
        .resp-modal {
            background: #fff; border-radius: 16px; width: 92%; max-width: 440px; padding: 24px 26px;
            box-shadow: 0 24px 48px rgba(15, 23, 42, .32); border: 1px solid #e2e8f0;
        }
        .resp-modal h3 { margin: 0 0 16px; font-size: 17px; font-weight: 800; color: #0b3352; }
        .resp-field { margin-bottom: 13px; }
        .resp-field label { display: block; font-size: 12px; font-weight: 700; color: #475569; margin-bottom: 5px; }
        .resp-input {
            width: 100% !important; box-sizing: border-box !important; padding: 9px 12px !important;
            border: 1px solid #cbd5e1 !important; border-radius: 9px !important; font-size: 13.5px !important;
            outline: none !important; background: #fff !important; color: #0f172a !important;
            box-shadow: none !important; font-family: inherit !important;
        }
        .resp-input:focus { border-color: #2563eb !important; box-shadow: 0 0 0 3px rgba(37,99,235,.14) !important; }
        .resp-toggle-row {
            display: flex; align-items: center; gap: 10px; margin-top: 12px; cursor: pointer; user-select: none;
            font-size: 13px; font-weight: 600; color: #334155;
        }
        .resp-toggle-box {
            width: 18px; height: 18px; border-radius: 5px; border: 1.5px solid #cbd5e1;
            display: inline-flex; align-items: center; justify-content: center;
            background: #fff; color: #fff; font-size: 12px; font-weight: 800; transition: all .15s;
        }
        .resp-toggle-box.checked { background: #1d4ed8; border-color: #1d4ed8; }
        .resp-modal-actions { display: flex; justify-content: flex-end; gap: 8px; margin-top: 20px; }
        .btn-cancel-legal {
            display: inline-flex; align-items: center; justify-content: center;
            background: #f1f5f9; color: #475569; border: 1px solid #e2e8f0; border-radius: 10px;
            padding: 9px 16px; font-size: 13px; font-weight: 600; cursor: pointer; user-select: none;
        }
        .btn-cancel-legal:hover { background: #e2e8f0; color: #0f172a; }
        .legal-cselect { position: relative; width: 100%; user-select: none; }
        .legal-cselect-btn {
            display: flex; align-items: center; justify-content: space-between;
            width: 100%; box-sizing: border-box; padding: 9px 12px;
            border: 1px solid #cbd5e1; border-radius: 9px; font-size: 13.5px;
            background: #fff; color: #0f172a; cursor: pointer; font-weight: 500;
        }
        .legal-cselect-btn:hover { border-color: #94a3b8; }
        .legal-cselect-list {
            display: none; position: absolute; left: 0; right: 0; top: calc(100% + 4px);
            background: #fff; border: 1px solid #cbd5e1; border-radius: 10px;
            box-shadow: 0 12px 28px rgba(15, 23, 42, .16); z-index: 100001;
            max-height: 210px; overflow-y: auto; padding: 4px;
        }
        .legal-cselect.open .legal-cselect-list { display: block; }
        .legal-cselect-opt { padding: 8px 10px; border-radius: 7px; font-size: 13px; color: #1e293b; cursor: pointer; }
        .legal-cselect-opt:hover { background: #eff6ff; color: #1d4ed8; }
        .legal-cselect-opt.active { background: #dbeafe; color: #1d4ed8; font-weight: 700; }
        .aud-pill { display: inline-block; padding: 3px 9px; border-radius: 9999px; font-size: 11px; font-weight: 700; }
        .aud-add { background: #DCFCE7; color: #15803D; }
        .aud-upd { background: #DBEAFE; color: #0A54A9; }
        .aud-del { background: #FEE2E2; color: #B91C1C; }
        .aud-conv { background: #F3E8FF; color: #7E22CE; }
        .swal2-container { z-index: 200000 !important; }
    </style>
</asp:Content>

<asp:Content ID="Content2" ContentPlaceHolderID="MainContent" runat="server">
    <div class="legal-page-container">
        <div class="x-dashboard-hero">
            <div>
                <h1>CONFIGURACIÓN LEGAL</h1>
                <p>Gestión de responsables / abogadas del área legal</p>
            </div>
            <span role="button" tabindex="0" class="btn-primary-legal" onclick="abrirModalResp(0, '', '', true)">＋ Nuevo responsable</span>
        </div>

        <div class="resp-card">
            <div class="resp-card-header">
                <h2>Responsables y abogadas</h2>
            </div>
            <table class="resp-table">
                <thead>
                    <tr>
                        <th>Nombre</th>
                        <th>Cargo / Rol</th>
                        <th>Estado</th>
                        <th style="text-align:right;">Acciones</th>
                    </tr>
                </thead>
                <tbody>
                    <%= HtmlFilasResponsables %>
                </tbody>
            </table>
        </div>

        <div class="resp-card" style="margin-top:18px;">
            <div class="aud-card-header">
                <h2>Auditoría de seguridad</h2>
                <div class="aud-toolbar">
                    <div class="aud-field aud-field--q">
                        <label class="aud-lbl" for="audQ">Buscar</label>
                        <input type="search" id="audQ" class="aud-inp" maxlength="120" placeholder="Usuario, acción, detalle o entidad..." />
                    </div>
                    <div class="aud-field aud-field--date">
                        <label class="aud-lbl" for="audDesde">Desde</label>
                        <input type="date" id="audDesde" class="aud-inp" min="2000-01-01" title="Fecha inicial" />
                    </div>
                    <div class="aud-field aud-field--date">
                        <label class="aud-lbl" for="audHasta">Hasta</label>
                        <input type="date" id="audHasta" class="aud-inp" min="2000-01-01" title="Fecha final" />
                    </div>
                    <span role="button" tabindex="0" class="aud-btn aud-btn--pri" onclick="filtrarAuditoriaLegal()">Filtrar</span>
                    <span role="button" tabindex="0" class="aud-btn aud-btn--sec" onclick="limpiarFiltrosAuditoria()" title="Limpiar filtros">Limpiar</span>
                    <span role="button" tabindex="0" class="aud-btn aud-btn--sec" onclick="exportarAuditoriaCsv()">⬇ Excel</span>
                </div>
            </div>
            <table class="resp-table">
                <thead>
                    <tr>
                        <th>Fecha / Hora</th>
                        <th>Usuario</th>
                        <th>Acción</th>
                        <th>Entidad</th>
                        <th>Detalle</th>
                        <th>IP</th>
                    </tr>
                </thead>
                <tbody id="tbodyAuditoriaLegal">
                    <%= HtmlFilasAuditoria %>
                </tbody>
            </table>
            <div id="audPager" class="aud-pager" style="display:none;"></div>
        </div>
        <script>
            function escAudHtml(s) {
                return String(s || '').replace(/&/g, '&amp;').replace(/</g, '&lt;').replace(/>/g, '&gt;').replace(/"/g, '&quot;');
            }
            function hoyIsoAuditoria() {
                var d = new Date();
                var m = String(d.getMonth() + 1).padStart(2, '0');
                var day = String(d.getDate()).padStart(2, '0');
                return d.getFullYear() + '-' + m + '-' + day;
            }
            function esFechaIsoValida(iso) {
                if (!/^\d{4}-\d{2}-\d{2}$/.test(iso)) return false;
                var p = iso.split('-');
                var y = parseInt(p[0], 10), m = parseInt(p[1], 10), d = parseInt(p[2], 10);
                if (y < 2000 || m < 1 || m > 12 || d < 1 || d > 31) return false;
                var dt = new Date(y, m - 1, d);
                return dt.getFullYear() === y && dt.getMonth() === (m - 1) && dt.getDate() === d;
            }
            function avisarAuditoria(msg) {
                if (window.Swal) Swal.fire({ icon: 'warning', title: 'Filtro inválido', text: msg });
            }
            function validarFiltrosAuditoria() {
                var q = (document.getElementById('audQ').value || '').trim();
                var d1 = (document.getElementById('audDesde').value || '').trim();
                var d2 = (document.getElementById('audHasta').value || '').trim();
                var hoy = hoyIsoAuditoria();

                if (q.length > 120) { avisarAuditoria('El texto de búsqueda no puede superar 120 caracteres.'); return false; }
                if (d1) {
                    if (!esFechaIsoValida(d1)) { avisarAuditoria('La fecha "Desde" no es válida.'); return false; }
                    if (d1 > hoy) { avisarAuditoria('La fecha "Desde" no puede ser futura (mayor a hoy).'); return false; }
                }
                if (d2) {
                    if (!esFechaIsoValida(d2)) { avisarAuditoria('La fecha "Hasta" no es válida.'); return false; }
                    if (d2 > hoy) { avisarAuditoria('La fecha "Hasta" no puede ser futura (mayor a hoy).'); return false; }
                }
                if (d1 && d2 && d1 > d2) {
                    avisarAuditoria('La fecha "Desde" no puede ser mayor que la fecha "Hasta".');
                    return false;
                }
                return true;
            }
            (function initLimitesFechaAuditoria() {
                var hoy = hoyIsoAuditoria();
                var f1 = document.getElementById('audDesde');
                var f2 = document.getElementById('audHasta');
                if (f1) f1.max = hoy;
                if (f2) f2.max = hoy;
                if (f1 && f2) {
                    f1.addEventListener('change', function () {
                        f2.min = f1.value || '2000-01-01';
                    });
                    f2.addEventListener('change', function () {
                        f1.max = (f2.value && f2.value < hoy) ? f2.value : hoy;
                    });
                }
                ['audQ', 'audDesde', 'audHasta'].forEach(function (id) {
                    var el = document.getElementById(id);
                    if (el) el.addEventListener('keydown', function (e) { if (e.key === 'Enter') { e.preventDefault(); filtrarAuditoriaLegal(); } });
                });
            })();
            function limpiarFiltrosAuditoria() {
                var hoy = hoyIsoAuditoria();
                document.getElementById('audQ').value = '';
                var f1 = document.getElementById('audDesde');
                var f2 = document.getElementById('audHasta');
                f1.value = ''; f1.max = hoy;
                f2.value = ''; f2.min = '2000-01-01'; f2.max = hoy;
                filtrarAuditoriaLegal();
            }
            function construirParamsAuditoria() {
                var p = new URLSearchParams();
                var q = (document.getElementById('audQ').value || '').trim();
                var d1 = document.getElementById('audDesde').value || '';
                var d2 = document.getElementById('audHasta').value || '';
                if (q) p.set('q', q);
                if (d1) p.set('desde', d1);
                if (d2) p.set('hasta', d2);
                return p.toString();
            }
            function filtrarAuditoriaLegal() {
                if (!validarFiltrosAuditoria()) return;
                var tb = document.getElementById('tbodyAuditoriaLegal');
                var pager = document.getElementById('audPager');
                if (!tb) return;
                if (pager) pager.style.display = 'none';
                tb.innerHTML = '<tr><td colspan="6" style="text-align:center;color:#64748b;padding:12px;">Consultando auditoría...</td></tr>';
                var qs = construirParamsAuditoria();
                fetch('TransversalOperacion.ashx?op=auditoria' + (qs ? ('&' + qs) : ''), { credentials: 'same-origin' })
                    .then(function (r) { return r.json(); })
                    .then(function (res) {
                        if (!res || !res.success) {
                            tb.innerHTML = '<tr><td colspan="6" style="color:#dc2626;">No se pudo consultar la auditoría.</td></tr>';
                            return;
                        }
                        var rows = res.registros || [];
                        if (!rows.length) {
                            tb.innerHTML = '<tr><td colspan="6" style="text-align:center;color:#64748b;padding:14px;">Sin eventos para los filtros aplicados.</td></tr>';
                            return;
                        }
                        tb.innerHTML = rows.map(function (x) {
                            return '<tr><td>' + escAudHtml(x.fecha) + '</td><td><strong>' + escAudHtml(x.usuario) + '</strong></td>' +
                                '<td><span style="font-size:11.5px;font-weight:700;padding:2px 8px;border-radius:999px;background:#eff6ff;color:#1d4ed8;">' + escAudHtml(x.accion) + '</span></td>' +
                                '<td>' + escAudHtml(x.entidad) + (x.registroId ? (' #' + x.registroId) : '') + '</td>' +
                                '<td>' + escAudHtml(x.detalle) + '</td><td>' + escAudHtml(x.ip) + '</td></tr>';
                        }).join('');
                        paginarAuditoriaLegal(1);
                    })
                    .catch(function () {
                        tb.innerHTML = '<tr><td colspan="6" style="color:#dc2626;text-align:center;padding:12px;">Error de conexión al consultar la auditoría.</td></tr>';
                    });
            }
            var AUD_PAGE_SIZE = 15;
            function paginarAuditoriaLegal(pagina) {
                var tb = document.getElementById('tbodyAuditoriaLegal');
                var pager = document.getElementById('audPager');
                if (!tb || !pager) return;
                var trs = Array.prototype.filter.call(tb.querySelectorAll('tr'), function (tr) {
                    var td = tr.querySelector('td');
                    return td && !td.hasAttribute('colspan');
                });
                var total = trs.length;
                if (total <= 0) { pager.style.display = 'none'; pager.innerHTML = ''; return; }
                var totalPags = Math.max(1, Math.ceil(total / AUD_PAGE_SIZE));
                var pag = Math.min(Math.max(1, parseInt(pagina, 10) || 1), totalPags);
                var ini = (pag - 1) * AUD_PAGE_SIZE;
                var fin = Math.min(ini + AUD_PAGE_SIZE, total);

                trs.forEach(function (tr, idx) {
                    tr.style.display = (idx >= ini && idx < fin) ? '' : 'none';
                });

                var pags = [];
                for (var i = 1; i <= totalPags; i++) {
                    if (i === 1 || i === totalPags || (i >= pag - 1 && i <= pag + 1)) pags.push(i);
                    else if (pags[pags.length - 1] !== '...') pags.push('...');
                }

                var htmlBtns = '<button type="button" class="aud-pg-btn" ' + (pag <= 1 ? 'disabled' : '') + ' onclick="paginarAuditoriaLegal(' + (pag - 1) + ')" title="Anterior">&lsaquo;</button>';
                pags.forEach(function (p) {
                    if (p === '...') htmlBtns += '<span class="aud-pg-dots">&hellip;</span>';
                    else htmlBtns += '<button type="button" class="aud-pg-btn' + (p === pag ? ' active' : '') + '" onclick="paginarAuditoriaLegal(' + p + ')">' + p + '</button>';
                });
                htmlBtns += '<button type="button" class="aud-pg-btn" ' + (pag >= totalPags ? 'disabled' : '') + ' onclick="paginarAuditoriaLegal(' + (pag + 1) + ')" title="Siguiente">&rsaquo;</button>';

                pager.innerHTML = '<span class="aud-pager-info">Mostrando ' + (ini + 1) + '–' + fin + ' de ' + total + ' registros</span>' +
                    '<div class="aud-pager-btns">' + htmlBtns + '</div>';
                pager.style.display = 'flex';
            }
            paginarAuditoriaLegal(1);
            function exportarAuditoriaCsv() {
                if (!validarFiltrosAuditoria()) return;
                var qs = construirParamsAuditoria();
                window.location.href = 'TransversalOperacion.ashx?op=auditoria_csv' + (qs ? ('&' + qs) : '');
            }
        </script>
    </div>

    <div id="modalResp" class="resp-modal-backdrop" onclick="if(event.target===this){cerrarModalResp();}else{var cs=document.getElementById('cselectRespCargo');if(cs&&!cs.contains(event.target))cs.classList.remove('open');}">
        <div class="resp-modal">
            <h3 id="modalRespTitulo">Nuevo responsable</h3>
            <input type="hidden" id="hdRespId" value="0" />
            <div class="resp-field" style="display:flex;align-items:center;gap:14px;">
                <div id="respFotoPreview" style="width:52px;height:52px;border-radius:9999px;background:#0f2744;color:#fff;font-size:16px;font-weight:800;display:flex;align-items:center;justify-content:center;overflow:hidden;border:2px solid #cbd5e1;flex-shrink:0;">RL</div>
                <div style="display:flex;flex-direction:column;gap:4px;">
                    <label style="margin:0;">Foto de perfil (opcional)</label>
                    <div style="display:flex;gap:8px;align-items:center;">
                        <input type="file" id="inpRespFoto" accept="image/*" style="display:none;" onchange="procesarFotoResp(this)" />
                        <span role="button" tabindex="0" class="btn-cancel-legal" style="padding:5px 12px;font-size:12px;" onclick="document.getElementById('inpRespFoto').click()">📷 Subir imagen</span>
                        <span id="btnQuitarFotoResp" role="button" tabindex="0" style="display:none;font-size:12px;color:#dc2626;cursor:pointer;font-weight:600;" onclick="quitarFotoResp()">Quitar</span>
                    </div>
                </div>
            </div>
            <div class="resp-field">
                <label for="txtRespNombre">Nombre completo</label>
                <input type="text" id="txtRespNombre" class="resp-input" placeholder="Ej. Dra. Sofía Mendoza" />
            </div>
            <div class="resp-field">
                <label for="txtRespCargo">Cargo / Rol</label>
                <input type="text" id="txtRespCargo" class="resp-input" autocomplete="off" placeholder="Ej. Abogada Senior" />
            </div>
            <div class="resp-toggle-row" role="checkbox" aria-checked="true" tabindex="0" onclick="toggleRespActivo()">
                <span id="chkRespBox" class="resp-toggle-box checked">✓</span>
                <span>Activo</span>
            </div>
            <div class="resp-modal-actions">
                <span role="button" tabindex="0" class="btn-cancel-legal" onclick="cerrarModalResp()">Cancelar</span>
                <span role="button" tabindex="0" class="btn-primary-legal" onclick="guardarResp()">Guardar</span>
            </div>
        </div>
    </div>

    <script>
        var respActivoState = true;
        var tempRespCargo = 'Abogada / Responsable';

        function toggleRespCargoDropdown(ev) {
            if (ev) ev.stopPropagation();
            var wrap = document.getElementById('cselectRespCargo');
            if (wrap) wrap.classList.toggle('open');
        }

        function seleccionarRespCargo(val, ev) {
            if (ev) ev.stopPropagation();
            tempRespCargo = val || 'Abogada / Responsable';
            document.getElementById('lblRespCargoSel').textContent = tempRespCargo;
            var opts = document.querySelectorAll('#cselectRespCargo .legal-cselect-opt');
            for (var i = 0; i < opts.length; i++) {
                opts[i].classList.toggle('active', opts[i].getAttribute('data-val') === tempRespCargo);
            }
            var wrap = document.getElementById('cselectRespCargo');
            if (wrap) wrap.classList.remove('open');
        }

        function syncToggleActivo() {
            var box = document.getElementById('chkRespBox');
            if (!box) return;
            box.classList.toggle('checked', respActivoState);
            box.textContent = respActivoState ? '✓' : '';
            box.parentElement.setAttribute('aria-checked', respActivoState ? 'true' : 'false');
        }

        function toggleRespActivo() {
            respActivoState = !respActivoState;
            syncToggleActivo();
        }

        var respFotoBase64 = '';

        function renderPreviewFotoResp(nombre) {
            var prev = document.getElementById('respFotoPreview');
            var btnQ = document.getElementById('btnQuitarFotoResp');
            if (!prev) return;
            if (respFotoBase64) {
                prev.innerHTML = '<img src="' + respFotoBase64 + '" style="width:100%;height:100%;object-fit:cover;" />';
                if (btnQ) btnQ.style.display = 'inline';
            } else {
                var pts = (nombre || '').trim().split(/\s+/);
                var ini = pts.length >= 2 ? (pts[0][0] + pts[1][0]).toUpperCase() : ((nombre || 'RL').substring(0, 2).toUpperCase());
                prev.innerHTML = '';
                prev.textContent = ini || 'RL';
                if (btnQ) btnQ.style.display = 'none';
            }
        }

        function procesarFotoResp(input) {
            var file = input && input.files && input.files[0];
            if (!file) return;
            var reader = new FileReader();
            reader.onload = function (ev) {
                var img = new Image();
                img.onload = function () {
                    var size = 160;
                    var canvas = document.createElement('canvas');
                    canvas.width = size;
                    canvas.height = size;
                    var ctx = canvas.getContext('2d');
                    var minDim = Math.min(img.width, img.height);
                    var sx = (img.width - minDim) / 2;
                    var sy = (img.height - minDim) / 2;
                    ctx.drawImage(img, sx, sy, minDim, minDim, 0, 0, size, size);
                    respFotoBase64 = canvas.toDataURL('image/jpeg', 0.82);
                    renderPreviewFotoResp(document.getElementById('txtRespNombre').value);
                };
                img.src = ev.target.result;
            };
            reader.readAsDataURL(file);
        }

        function quitarFotoResp() {
            respFotoBase64 = '';
            var inp = document.getElementById('inpRespFoto');
            if (inp) inp.value = '';
            renderPreviewFotoResp(document.getElementById('txtRespNombre').value);
        }

        function guardarIntegracionesVideo() {
            var body = new URLSearchParams({
                zoomAccountId: (document.getElementById('cfgZoomAcc').value || '').trim(),
                zoomClientId: (document.getElementById('cfgZoomCli').value || '').trim(),
                zoomClientSecret: (document.getElementById('cfgZoomSec').value || '').trim(),
                teamsTenantId: (document.getElementById('cfgTeamsTen').value || '').trim(),
                teamsClientId: (document.getElementById('cfgTeamsCli').value || '').trim(),
                teamsClientSecret: (document.getElementById('cfgTeamsSec').value || '').trim(),
                teamsOrganizerUser: (document.getElementById('cfgTeamsOrg').value || '').trim()
            });
            fetch('Configuracion?op=guardar_integraciones', {
                method: 'POST',
                headers: { 'Content-Type': 'application/x-www-form-urlencoded; charset=UTF-8' },
                body: body.toString()
            }).then(function (r) { return r.json(); }).then(function (res) {
                if (res && res.success) {
                    Swal.fire({ icon: 'success', title: 'Integraciones guardadas', text: 'Las credenciales corporativas quedaron registradas.', timer: 1600, showConfirmButton: false });
                } else {
                    Swal.fire({ icon: 'error', title: 'Error', text: (res && res.error) ? res.error : 'No se pudo guardar.' });
                }
            }).catch(function () {
                Swal.fire({ icon: 'error', title: 'Sin conexión', text: 'No se pudo guardar en este momento.' });
            });
        }

        function abrirModalResp(id, nombre, cargo, activo) {
            var row = id > 0 ? document.getElementById('respImg_' + id) : null;
            respFotoBase64 = row ? (row.getAttribute('src') || '') : '';
            var inp = document.getElementById('inpRespFoto');
            if (inp) inp.value = '';
            renderPreviewFotoResp(nombre);
            document.getElementById('hdRespId').value = id || 0;
            document.getElementById('txtRespNombre').value = nombre || '';
            document.getElementById('txtRespCargo').value = cargo || '';
            respActivoState = (activo !== false);
            syncToggleActivo();
            document.getElementById('modalRespTitulo').textContent = id > 0 ? 'Editar responsable' : 'Nuevo responsable';
            document.getElementById('modalResp').classList.add('open');
            setTimeout(function () { document.getElementById('txtRespNombre').focus(); }, 60);
        }

        function cerrarModalResp() {
            document.getElementById('modalResp').classList.remove('open');
        }

        function guardarResp() {
            var id = parseInt(document.getElementById('hdRespId').value, 10) || 0;
            var nombre = (document.getElementById('txtRespNombre').value || '').trim();
            var cargo = (document.getElementById('txtRespCargo').value || '').trim() || 'Abogada / Responsable';

            if (!nombre) {
                Swal.fire({ icon: 'warning', title: 'Campo requerido', text: 'Ingresa el nombre del responsable.', confirmButtonColor: '#0f2744' });
                return;
            }

            fetch('GuardarResponsable.ashx', {
                method: 'POST',
                headers: { 'Content-Type': 'application/json' },
                body: JSON.stringify({
                    accion: id > 0 ? 'editar' : 'crear',
                    responsableId: id,
                    nombre: nombre,
                    cargo: cargo,
                    activo: respActivoState,
                    fotoBase64: respFotoBase64
                })
            })
            .then(function (r) { return r.json(); })
            .then(function (res) {
                if (res && res.success) {
                    window.location.reload();
                } else {
                    Swal.fire({ icon: 'error', title: 'Error', text: (res && res.error) ? res.error : 'No se pudo guardar.', confirmButtonColor: '#0f2744' });
                }
            })
            .catch(function () { Swal.fire({ icon: 'error', title: 'Error de conexión', text: 'Error de conexión al guardar.', confirmButtonColor: '#0f2744' }); });
        }

        function eliminarResp(id, nombre) {
            Swal.fire({
                icon: 'warning',
                title: '¿Eliminar responsable?',
                text: 'Se eliminará a "' + nombre + '" de la lista de responsables.',
                showCancelButton: true,
                confirmButtonText: 'Sí, eliminar',
                cancelButtonText: 'Cancelar',
                confirmButtonColor: '#dc2626',
                cancelButtonColor: '#64748b'
            }).then(function (result) {
                if (!result.isConfirmed) return;
                fetch('GuardarResponsable.ashx', {
                    method: 'POST',
                    headers: { 'Content-Type': 'application/json' },
                    body: JSON.stringify({ accion: 'eliminar', responsableId: id })
                })
                .then(function (r) { return r.json(); })
                .then(function (res) {
                    if (res && res.success) {
                        window.location.reload();
                    } else {
                        Swal.fire({ icon: 'error', title: 'Error', text: (res && res.error) ? res.error : 'No se pudo eliminar.', confirmButtonColor: '#0f2744' });
                    }
                })
                .catch(function () { Swal.fire({ icon: 'error', title: 'Error de conexión', text: 'Error de conexión al eliminar.', confirmButtonColor: '#0f2744' }); });
            });
        }

        function reasignarCargaResp(origenId, origenNombre) {
            var activos = <%= ResponsablesActivosJson %>.filter(function (x) { return x.id !== origenId; });
            if (!activos.length) {
                Swal.fire({ icon: 'warning', title: 'Sin destinatarios', text: 'No hay otro responsable activo disponible para recibir la carga.', confirmButtonColor: '#0f2744' });
                return;
            }
            var opts = activos.map(function (x) {
                return '<option value="' + x.id + '">' + x.nombre.replace(/</g, '&lt;') + '</option>';
            }).join('');
            Swal.fire({
                title: 'Reasignar carga',
                html: '<div style="text-align:left;font-size:13px;color:#334155;">' +
                      '<p style="margin:0 0 10px;">Transferir asuntos activos, tareas pendientes y solicitudes abiertas de <strong>' + origenNombre.replace(/</g, '&lt;') + '</strong> hacia:</p>' +
                      '<select id="swReasigDest" style="width:100%;padding:9px 11px;border:1px solid #cbd5e1;border-radius:9px;font-size:13px;">' + opts + '</select>' +
                      '</div>',
                showCancelButton: true,
                confirmButtonText: 'Reasignar ahora',
                cancelButtonText: 'Cancelar',
                confirmButtonColor: '#0f4c81',
                preConfirm: function () {
                    return parseInt(document.getElementById('swReasigDest').value, 10) || 0;
                }
            }).then(function (r) {
                if (!r.isConfirmed || !r.value) return;
                fetch('GuardarResponsable.ashx', {
                    method: 'POST',
                    headers: { 'Content-Type': 'application/json' },
                    body: JSON.stringify({ accion: 'reasignar', responsableId: origenId, destinoId: r.value })
                })
                .then(function (resp) { return resp.json(); })
                .then(function (res) {
                    if (res && res.success) {
                        Swal.fire({
                            icon: 'success',
                            title: 'Carga reasignada',
                            text: 'Transferidos a ' + res.destino + ': ' + res.asuntos + ' asunto(s), ' + res.tareas + ' tarea(s) y ' + res.solicitudes + ' solicitud(es).',
                            confirmButtonColor: '#0f4c81'
                        });
                    } else {
                        Swal.fire({ icon: 'error', title: 'Error', text: (res && res.error) ? res.error : 'No se pudo reasignar.', confirmButtonColor: '#0f2744' });
                    }
                })
                .catch(function () { Swal.fire({ icon: 'error', title: 'Error de conexión', text: 'No se pudo completar la reasignación.', confirmButtonColor: '#0f2744' }); });
            });
        }
    </script>
    <script src="https://cdn.jsdelivr.net/npm/sweetalert2@11"></script>
</asp:Content>
