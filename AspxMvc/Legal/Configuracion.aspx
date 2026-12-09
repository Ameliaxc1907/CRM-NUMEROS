<%@ Page Title="Configuración - Área Legal" Language="C#" MasterPageFile="~/Site1.Master" AutoEventWireup="true" %>
<%@ Import Namespace="System.Configuration" %>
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
    protected bool NotionConfigurado = false, OpenAiConfigurado = false;
    protected string NotionDbMask = "", NotionReuMask = "", OpenAiModelo = "";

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
        CargarEstadoAppSettings();
        CargarResponsables();
        CargarIntegracionesVideo();
        CargarAuditoria();
    }

    private void CargarEstadoAppSettings()
    {
        string nTok = (ConfigurationManager.AppSettings["Notion:ApiToken"] ?? "").Trim();
        string nDb = (ConfigurationManager.AppSettings["Notion:DatabaseId"] ?? "").Trim();
        string nReu = (ConfigurationManager.AppSettings["Notion:ReunionesDatabaseId"] ?? "").Trim();
        NotionConfigurado = !string.IsNullOrEmpty(nTok) && !string.IsNullOrEmpty(nDb);
        NotionDbMask = nDb.Length > 8 ? (nDb.Substring(0, 8) + "...") : (string.IsNullOrEmpty(nDb) ? "Sin configurar" : nDb);
        NotionReuMask = nReu.Length > 8 ? (nReu.Substring(0, 8) + "...") : (string.IsNullOrEmpty(nReu) ? "Sin configurar" : nReu);

        string oKey = (ConfigurationManager.AppSettings["OpenAI:ApiKey"] ?? "").Trim();
        OpenAiConfigurado = !string.IsNullOrEmpty(oKey) && !oKey.Contains("aqui va");
        OpenAiModelo = (ConfigurationManager.AppSettings["OpenAI:Model"] ?? "gpt-4.1-mini").Trim();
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
                            ? "<img id='respImg_" + id + "' src='" + HttpUtility.HtmlAttributeEncode(foto) + "' alt='' style='width:34px;height:34px;border-radius:9999px;object-fit:cover;border:1.5px solid #cbd5e1;flex-shrink:0;' />"
                            : "<span style='width:34px;height:34px;border-radius:9999px;background:#0B315B;color:#fff;font-size:11px;font-weight:700;display:inline-flex;align-items:center;justify-content:center;flex-shrink:0;'>" + Server.HtmlEncode(ini) + "</span>";
                        string badge = activo
                            ? "<span class='cfg-badge cfg-badge--ok'>Activo</span>"
                            : "<span class='cfg-badge cfg-badge--muted'>Inactivo</span>";

                        sb.Append("<tr data-search='" + HttpUtility.HtmlAttributeEncode((nombre + " " + cargo).ToLowerInvariant()) + "'>")
                          .Append("<td><div style='display:flex;align-items:center;gap:10px;'>" + avatarHtml + "<strong>" + Server.HtmlEncode(nombre) + "</strong></div></td>")
                          .Append("<td>" + Server.HtmlEncode(cargo) + "</td>")
                          .Append("<td>" + badge + "</td>")
                          .Append("<td style='text-align:right;white-space:nowrap;'>")
                          .Append("<span role='button' tabindex='0' class='cfg-row-btn' onclick=\"reasignarCargaResp(" + id + ", '" + HttpUtility.JavaScriptStringEncode(nombre) + "')\">Reasignar</span> ")
                          .Append("<span role='button' tabindex='0' class='cfg-row-btn' onclick=\"abrirModalResp(" + id + ", '" + HttpUtility.JavaScriptStringEncode(nombre) + "', '" + HttpUtility.JavaScriptStringEncode(cargo) + "', " + (activo ? "true" : "false") + ")\">Editar</span> ")
                          .Append("<span role='button' tabindex='0' class='cfg-row-btn cfg-row-btn--del' onclick=\"eliminarResp(" + id + ", '" + HttpUtility.JavaScriptStringEncode(nombre) + "')\">Eliminar</span>")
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
            sb.Append("<tr><td colspan='4' style='text-align:center;color:#718096;padding:24px;'>No hay responsables registrados.</td></tr>");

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
                string sql = "SELECT TOP 45 Usuario, Accion, Entidad, RegistroId, ISNULL(Detalle,'') AS Detalle, ISNULL(IpCliente,'') AS IpCliente, FechaEvento FROM dbo.LegalAuditoria ORDER BY FechaEvento DESC, AuditoriaId DESC";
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
                        else if (ent.Equals("LegalReportes", StringComparison.OrdinalIgnoreCase)) ent = "Reportes";
                        else if (ent.StartsWith("Legal_", StringComparison.OrdinalIgnoreCase)) ent = ent.Substring(6);
                        else if (ent.StartsWith("Legal", StringComparison.OrdinalIgnoreCase) && ent.Length > 5) ent = ent.Substring(5);

                        string acc = rawAcc == "CAMBIAR_ESTADO" ? "Cambio de estado"
                            : (rawAcc == "CREAR" ? "Creación"
                            : (rawAcc == "ELIMINAR" ? "Eliminación"
                            : (rawAcc == "ACTUALIZAR" || rawAcc == "EDITAR" ? "Actualización"
                            : (rawAcc == "EXPORTAR_ZIP" ? "Exportación de expediente (ZIP)"
                            : (rawAcc == "EXPORTAR_AUDITORIA" ? "Exportación de auditoría"
                            : (rawAcc == "EXPORTAR_REPORTE" ? "Exportación de reporte"
                            : (rawAcc == "REGENERAR_TOKEN_ICS" ? "Regeneración de enlace móvil"
                            : (rawAcc == "IA_CREAR_TAREA" ? "Tarea creada con Themis IA"
                            : (rawAcc == "IA_ELIMINAR_CHAT" ? "Eliminación de chat Themis IA"
                            : (rawAcc == "IA_ACTUALIZAR_CONTRATO" ? "Contrato actualizado con Themis IA"
                            : rawAcc.Replace("_", " ")))))))))));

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
                          .Append("<td style='white-space:nowrap;color:#718096;font-size:12px;'>" + f.ToString("dd/MM/yyyy HH:mm") + "</td>")
                          .Append("<td><strong>" + Server.HtmlEncode(usr) + "</strong></td>")
                          .Append("<td><span class='aud-pill " + cls + "'>" + Server.HtmlEncode(acc) + "</span></td>")
                          .Append("<td>" + Server.HtmlEncode(ent + (string.IsNullOrEmpty(reg) ? "" : (" " + reg))) + "</td>")
                          .Append("<td>" + Server.HtmlEncode(det) + "</td>")
                          .Append("<td style='color:#718096;font-size:12px;'>" + Server.HtmlEncode(ip) + "</td>")
                          .Append("</tr>");
                    }
                }
            }
        }
        catch (Exception)
        {
            sb.Append("<tr><td colspan='6' style='color:#dc2626;'>No se pudo cargar la auditoría.</td></tr>");
        }
        if (sb.Length == 0)
            sb.Append("<tr><td colspan='6' style='text-align:center;color:#718096;padding:18px;'>Sin eventos de auditoría registrados aún.</td></tr>");
        HtmlFilasAuditoria = sb.ToString();
    }
</script>

<asp:Content ID="Content1" ContentPlaceHolderID="head" runat="server">
    <link rel="preconnect" href="https://fonts.googleapis.com" />
    <link rel="preconnect" href="https://fonts.gstatic.com" crossorigin />
    <link href="https://fonts.googleapis.com/css2?family=Inter:wght@400;500;600;700;800&display=swap" rel="stylesheet" />
    <link href="LegalTypography.css" rel="stylesheet" />
    <script src="LegalSwalFix.js"></script>
    <style>
        .cfg-scope {
            font-family: 'Inter', -apple-system, BlinkMacSystemFont, 'Segoe UI', sans-serif !important;
            background: #F4F7FB;
            min-height: calc(100vh - 64px);
            padding: 22px 26px 40px;
            color: #0B315B;
            box-sizing: border-box;
        }
        .cfg-scope * { box-sizing: border-box; }

        /* ENCABEZADO SUPERIOR */
        .cfg-topbar {
            display: flex;
            align-items: center;
            justify-content: space-between;
            gap: 16px;
            flex-wrap: wrap;
            margin-bottom: 22px;
        }
        .cfg-topbar-left { display: flex; align-items: center; gap: 14px; }
        .cfg-gear-circle {
            width: 46px; height: 46px; border-radius: 9999px;
            background: #E8F2FF; color: #1769C2;
            display: flex; align-items: center; justify-content: center; flex-shrink: 0;
        }
        .cfg-topbar h1 { margin: 0; font-size: 22px; font-weight: 800; color: #0B315B; letter-spacing: -.02em; }
        .cfg-topbar p { margin: 2px 0 0; font-size: 13.5px; color: #718096; }

        .cfg-search-wrap { position: relative; width: 280px; max-width: 100%; }
        .cfg-search-ico {
            position: absolute; left: 13px; top: 50%; transform: translateY(-50%);
            color: #718096; pointer-events: none; display: flex;
        }
        .cfg-search-inp {
            width: 100% !important; height: 40px !important; min-height: 40px !important;
            padding: 0 14px 0 38px !important;
            border: 1px solid #E2E8F0 !important; border-radius: 10px !important;
            background: #FFFFFF !important; background-image: none !important;
            color: #0B315B !important; font-size: 13px !important; font-weight: 500 !important;
            box-shadow: 0 2px 6px rgba(11, 49, 91, .03) !important; margin: 0 !important; outline: none !important;
        }
        .cfg-search-inp:focus { border-color: #1769C2 !important; }

        /* LAYOUT 2 COLUMNAS: MENU SECUNDARIO + PANEL DERECHO */
        .cfg-layout {
            display: grid;
            grid-template-columns: 260px 1fr;
            gap: 22px;
            align-items: start;
        }
        @media (max-width: 960px) { .cfg-layout { grid-template-columns: 1fr; } }

        .cfg-nav-card {
            background: #FFFFFF;
            border: 1px solid #E2E8F0;
            border-radius: 16px;
            padding: 10px;
            box-shadow: 0 4px 16px rgba(11, 49, 91, .04);
            display: flex;
            flex-direction: column;
            gap: 4px;
        }
        .cfg-nav-item {
            position: relative;
            display: flex;
            align-items: center;
            gap: 12px;
            padding: 12px 14px;
            border-radius: 11px;
            cursor: pointer;
            user-select: none;
            color: #4A5568;
            transition: background-color .15s, color .15s;
        }
        .cfg-nav-item:hover { background: #F8FAFC; color: #0B315B; }
        .cfg-nav-item.active {
            background: #E8F2FF;
            color: #1769C2;
        }
        .cfg-nav-item.active::before {
            content: '';
            position: absolute;
            left: 0; top: 8px; bottom: 8px;
            width: 3.5px;
            border-radius: 0 4px 4px 0;
            background: #1769C2;
        }
        .cfg-nav-ico {
            width: 20px; height: 20px; flex-shrink: 0;
            display: flex; align-items: center; justify-content: center;
            color: #718096;
        }
        .cfg-nav-item.active .cfg-nav-ico { color: #1769C2; }
        .cfg-nav-title { font-size: 13.5px; font-weight: 700; line-height: 1.2; }
        .cfg-nav-sub { font-size: 11.5px; color: #718096; margin-top: 2px; }
        .cfg-nav-item.active .cfg-nav-sub { color: #1769C2; opacity: .85; }

        /* BANNER PRINCIPAL DE INTEGRACIONES */
        .cfg-banner {
            background: linear-gradient(135deg, #0B315B 0%, #1769C2 100%);
            border-radius: 18px;
            padding: 26px 30px;
            color: #FFFFFF;
            display: flex;
            align-items: center;
            justify-content: space-between;
            gap: 24px;
            margin-bottom: 22px;
            box-shadow: 0 10px 28px rgba(11, 49, 91, .16);
            overflow: hidden;
        }
        @media (max-width: 720px) { .cfg-banner { flex-direction: column; text-align: center; } }
        .cfg-banner-illus { flex-shrink: 0; display: flex; align-items: center; justify-content: center; }
        .cfg-banner-copy { flex: 1; }
        .cfg-banner-copy h2 { margin: 0 0 6px; font-size: 21px; font-weight: 800; color: #FFFFFF; letter-spacing: -.015em; }
        .cfg-banner-copy p { margin: 0 0 16px; font-size: 13.5px; color: rgba(255, 255, 255, .88); line-height: 1.45; max-width: 440px; }
        .cfg-btn-white {
            display: inline-flex; align-items: center; gap: 8px;
            background: #FFFFFF; color: #0B315B;
            padding: 9px 18px; border-radius: 9999px;
            font-size: 13px; font-weight: 700; cursor: pointer; user-select: none;
            box-shadow: 0 4px 12px rgba(0, 0, 0, .12); transition: transform .12s;
        }
        .cfg-btn-white:hover { transform: translateY(-1px); }

        /* TARJETAS Y CONEXIONES */
        .cfg-sec-title { margin: 0 0 12px; font-size: 16px; font-weight: 800; color: #0B315B; }
        .cfg-card {
            background: #FFFFFF;
            border: 1px solid #E2E8F0;
            border-radius: 16px;
            box-shadow: 0 4px 16px rgba(11, 49, 91, .04);
            overflow: hidden;
            margin-bottom: 18px;
        }
        .cfg-conn-row {
            display: flex;
            align-items: center;
            justify-content: space-between;
            gap: 16px;
            padding: 16px 20px;
            border-bottom: 1px solid #F1F5F9;
        }
        .cfg-conn-row:last-child { border-bottom: none; }
        @media (max-width: 640px) { .cfg-conn-row { flex-wrap: wrap; } }
        .cfg-conn-left { display: flex; align-items: center; gap: 14px; min-width: 0; flex: 1; }
        .cfg-app-ico {
            width: 44px; height: 44px; border-radius: 12px;
            background: #F8FAFC; border: 1px solid #E2E8F0;
            display: flex; align-items: center; justify-content: center; flex-shrink: 0;
        }
        .cfg-conn-name { font-size: 14.5px; font-weight: 700; color: #0B315B; margin: 0; }
        .cfg-conn-desc { font-size: 12.5px; color: #718096; margin: 2px 0 0; }
        .cfg-conn-right { display: flex; align-items: center; gap: 12px; flex-shrink: 0; }

        .cfg-badge {
            display: inline-flex; align-items: center; justify-content: center;
            padding: 4px 12px; border-radius: 9999px;
            font-size: 11.5px; font-weight: 700; white-space: nowrap;
        }
        .cfg-badge--ok { background: #DDF7E7; color: #166534; }
        .cfg-badge--warn { background: #FFF3D6; color: #92400E; }
        .cfg-badge--muted { background: #F1F5F9; color: #64748B; }

        .cfg-btn-outline {
            display: inline-flex; align-items: center; justify-content: center; gap: 6px;
            min-width: 112px; height: 34px; padding: 0 14px;
            border-radius: 9999px; border: 1px solid #CBD5E1;
            background: #FFFFFF; color: #0B315B;
            font-size: 12.5px; font-weight: 600; cursor: pointer; user-select: none;
            transition: all .15s;
        }
        .cfg-btn-outline:hover { border-color: #1769C2; color: #1769C2; background: #E8F2FF; }
        .cfg-btn-pri {
            display: inline-flex; align-items: center; justify-content: center; gap: 6px;
            height: 36px; padding: 0 16px; border-radius: 9999px;
            border: 1px solid #1769C2; background: #1769C2; color: #FFFFFF;
            font-size: 12.5px; font-weight: 700; cursor: pointer; user-select: none;
            transition: background-color .15s;
        }
        .cfg-btn-pri:hover { background: #0B315B; border-color: #0B315B; }

        /* PANELES DE SECCION */
        .cfg-pane { display: none; }
        .cfg-pane.active { display: block; }

        .cfg-card-head {
            display: flex; align-items: center; justify-content: space-between;
            gap: 12px; flex-wrap: wrap;
            padding: 16px 20px; border-bottom: 1px solid #F1F5F9;
        }
        .cfg-card-head h2 { margin: 0; font-size: 16px; font-weight: 800; color: #0B315B; }
        .cfg-card-body { padding: 18px 20px; }

        .cfg-grid-2 { display: grid; grid-template-columns: repeat(2, 1fr); gap: 14px; }
        @media (max-width: 720px) { .cfg-grid-2 { grid-template-columns: 1fr; } }

        /* TABLAS Y BOTONES CONSERVADOS */
        .resp-table { width: 100%; border-collapse: collapse; font-size: 13px; }
        .resp-table th {
            text-align: left; padding: 11px 18px; font-size: 11px; text-transform: uppercase;
            letter-spacing: .05em; color: #718096; background: #F8FAFC; border-bottom: 1px solid #E2E8F0;
        }
        .resp-table td { padding: 12px 18px; border-bottom: 1px solid #F1F5F9; color: #1E293B; }
        .resp-table tr:last-child td { border-bottom: none; }
        .cfg-row-btn {
            display: inline-flex; align-items: center; gap: 4px;
            border: 1px solid #E2E8F0; background: #FFFFFF; border-radius: 8px; padding: 5px 11px;
            font-size: 12px; font-weight: 600; cursor: pointer; color: #334155; user-select: none;
        }
        .cfg-row-btn:hover { background: #E8F2FF; border-color: #BFDBFE; color: #1769C2; }
        .cfg-row-btn--del:hover { background: #FEF2F2; border-color: #FECACA; color: #DC2626; }

        /* AUDITORIA CONSERVADA */
        .aud-toolbar { display: flex; flex-wrap: wrap; align-items: flex-end; gap: 8px; width: 100%; margin-top: 12px; }
        .aud-field { display: flex; flex-direction: column; gap: 4px; }
        .aud-field--q { flex: 1 1 240px; min-width: 180px; }
        .aud-field--date { flex: 0 0 144px; width: 144px; }
        .aud-lbl { font-size: 11px; font-weight: 700; color: #718096; text-transform: uppercase; letter-spacing: .04em; margin: 0; }
        .aud-inp {
            height: 36px !important; min-height: 36px !important; width: 100% !important;
            padding: 6px 11px !important; border: 1px solid #CBD5E1 !important;
            border-radius: 8px !important; font-size: 13px !important;
            background: #FFFFFF !important; color: #0B315B !important;
            box-shadow: none !important; margin: 0 !important;
        }
        .aud-btn {
            display: inline-flex !important; align-items: center; justify-content: center; gap: 5px;
            height: 36px !important; padding: 0 14px !important; border-radius: 8px !important;
            font-size: 12.5px !important; font-weight: 700 !important; cursor: pointer; white-space: nowrap;
        }
        .aud-btn--pri { background: #0B315B !important; color: #FFFFFF !important; border: 1px solid #0B315B !important; }
        .aud-btn--sec { background: #F8FAFC !important; color: #334155 !important; border: 1px solid #CBD5E1 !important; }
        .aud-pager {
            display: flex; flex-wrap: wrap; align-items: center; justify-content: space-between;
            gap: 10px; padding: 12px 18px; border-top: 1px solid #F1F5F9; background: #F8FAFC;
        }
        .aud-pager-info { font-size: 12px; color: #718096; font-weight: 600; }
        .aud-pager-btns { display: flex; flex-wrap: wrap; align-items: center; gap: 4px; }
        .aud-pg-btn {
            min-width: 32px; height: 32px; padding: 0 8px !important;
            border: 1px solid #CBD5E1 !important; border-radius: 7px !important;
            background: #FFFFFF !important; color: #334155 !important;
            font-size: 12px !important; font-weight: 700 !important; cursor: pointer;
            display: inline-flex !important; align-items: center; justify-content: center;
        }
        .aud-pg-btn.active { background: #0B315B !important; color: #FFFFFF !important; border-color: #0B315B !important; }
        .aud-pg-btn:disabled { opacity: .45; cursor: default; }
        .aud-pg-dots { padding: 0 4px; color: #94A3B8; font-size: 12px; font-weight: 700; }
        .aud-pill { display: inline-block; padding: 3px 9px; border-radius: 9999px; font-size: 11px; font-weight: 700; }
        .aud-add { background: #DDF7E7; color: #166534; }
        .aud-upd { background: #E8F2FF; color: #1769C2; }
        .aud-del { background: #FEE2E2; color: #B91C1C; }
        .aud-conv { background: #F3E8FF; color: #7E22CE; }

        /* MODALES */
        .resp-modal-backdrop {
            display: none; position: fixed; inset: 0;
            background: rgba(11, 49, 91, .56);
            backdrop-filter: blur(4px); -webkit-backdrop-filter: blur(4px);
            z-index: 10050; align-items: center; justify-content: center;
        }
        .resp-modal-backdrop.open { display: flex; }
        .resp-modal {
            background: #FFFFFF; border-radius: 16px; width: 92%; max-width: 470px; padding: 24px 26px;
            box-shadow: 0 24px 48px rgba(11, 49, 91, .28); border: 1px solid #E2E8F0;
        }
        .resp-modal h3 { margin: 0 0 14px; font-size: 17px; font-weight: 800; color: #0B315B; }
        .resp-field { margin-bottom: 12px; }
        .resp-field label { display: block; font-size: 12px; font-weight: 700; color: #4A5568; margin-bottom: 5px; }
        .resp-input {
            width: 100% !important; height: 38px !important; padding: 0 12px !important;
            border: 1px solid #CBD5E1 !important; border-radius: 9px !important; font-size: 13px !important;
            background: #FFFFFF !important; color: #0B315B !important; box-shadow: none !important; margin: 0 !important;
        }
        .resp-input:focus { border-color: #1769C2 !important; outline: none !important; }
        .resp-toggle-row {
            display: flex; align-items: center; gap: 10px; margin-top: 10px; cursor: pointer; user-select: none;
            font-size: 13px; font-weight: 600; color: #334155;
        }
        .resp-toggle-box {
            width: 18px; height: 18px; border-radius: 5px; border: 1.5px solid #CBD5E1;
            display: inline-flex; align-items: center; justify-content: center;
            background: #FFFFFF; color: #FFFFFF; font-size: 12px; font-weight: 800;
        }
        .resp-toggle-box.checked { background: #1769C2; border-color: #1769C2; }
        .resp-modal-actions { display: flex; justify-content: flex-end; gap: 8px; margin-top: 18px; }
        .btn-cancel-legal {
            display: inline-flex; align-items: center; justify-content: center;
            background: #F1F5F9; color: #475569; border: 1px solid #E2E8F0; border-radius: 9999px;
            padding: 8px 16px; font-size: 12.5px; font-weight: 600; cursor: pointer; user-select: none;
        }
        .btn-cancel-legal:hover { background: #E2E8F0; color: #0B315B; }
        .swal2-container { z-index: 20000 !important; }
    </style>
</asp:Content>

<asp:Content ID="Content2" ContentPlaceHolderID="MainContent" runat="server">
    <div class="cfg-scope">
        <!-- ENCABEZADO SUPERIOR -->
        <div class="cfg-topbar">
            <div class="cfg-topbar-left">
                <div class="cfg-gear-circle" aria-hidden="true">
                    <svg width="22" height="22" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round"><circle cx="12" cy="12" r="3"/><path d="M19.4 15a1.65 1.65 0 0 0 .33 1.82l.06.06a2 2 0 1 1-2.83 2.83l-.06-.06a1.65 1.65 0 0 0-1.82-.33 1.65 1.65 0 0 0-1 1.51V21a2 2 0 1 1-4 0v-.09A1.65 1.65 0 0 0 9 19.4a1.65 1.65 0 0 0-1.82.33l-.06.06a2 2 0 1 1-2.83-2.83l.06-.06a1.65 1.65 0 0 0 .33-1.82 1.65 1.65 0 0 0-1.51-1H3a2 2 0 1 1 0-4h.09A1.65 1.65 0 0 0 4.6 9a1.65 1.65 0 0 0-.33-1.82l-.06-.06a2 2 0 1 1 2.83-2.83l.06.06a1.65 1.65 0 0 0 1.82.33H9a1.65 1.65 0 0 0 1-1.51V3a2 2 0 1 1 4 0v.09a1.65 1.65 0 0 0 1 1.51 1.65 1.65 0 0 0 1.82-.33l.06-.06a2 2 0 1 1 2.83 2.83l-.06.06a1.65 1.65 0 0 0-.33 1.82V9c.26.6.77 1.02 1.51 1H21a2 2 0 1 1 0 4h-.09a1.65 1.65 0 0 0-1.51 1z"/></svg>
                </div>
                <div>
                    <h1>Configuración</h1>
                    <p>Administra las preferencias y conexiones de tu espacio de trabajo.</p>
                </div>
            </div>
            <div class="cfg-search-wrap">
                <span class="cfg-search-ico">
                    <svg width="15" height="15" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2.2" stroke-linecap="round" stroke-linejoin="round"><circle cx="11" cy="11" r="8"/><line x1="21" y1="21" x2="16.65" y2="16.65"/></svg>
                </span>
                <input type="search" id="cfgGlobalSearch" class="cfg-search-inp" placeholder="Buscar en configuración..." oninput="buscarEnConfiguracion(this.value)" />
            </div>
        </div>

        <!-- CONTENIDO PRINCIPAL: MENU SECUNDARIO + AREA DERECHA -->
        <div class="cfg-layout">
            <aside class="cfg-nav-card" id="cfgNavMenu" aria-label="Secciones de configuración">
                <div class="cfg-nav-item" data-sec="general" onclick="cambiarSeccionCfg('general', this)">
                    <span class="cfg-nav-ico"><svg width="18" height="18" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round"><rect x="3" y="3" width="18" height="18" rx="2"/><path d="M3 9h18"/><path d="M9 21V9"/></svg></span>
                    <div><div class="cfg-nav-title">General</div><div class="cfg-nav-sub">Preferencias del sistema</div></div>
                </div>
                <div class="cfg-nav-item" data-sec="usuarios" onclick="cambiarSeccionCfg('usuarios', this)">
                    <span class="cfg-nav-ico"><svg width="18" height="18" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round"><path d="M17 21v-2a4 4 0 0 0-4-4H5a4 4 0 0 0-4 4v2"/><circle cx="9" cy="7" r="4"/><path d="M23 21v-2a4 4 0 0 0-3-3.87"/><path d="M16 3.13a4 4 0 0 1 0 7.75"/></svg></span>
                    <div><div class="cfg-nav-title">Usuarios y roles</div><div class="cfg-nav-sub">Gestión de acceso</div></div>
                </div>
                <div class="cfg-nav-item active" data-sec="integraciones" onclick="cambiarSeccionCfg('integraciones', this)">
                    <span class="cfg-nav-ico"><svg width="18" height="18" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round"><path d="M12 22v-5"/><path d="M9 8V2"/><path d="M15 8V2"/><path d="M18 8v5a4 4 0 0 1-4 4h-4a4 4 0 0 1-4-4V8Z"/></svg></span>
                    <div><div class="cfg-nav-title">Integraciones</div><div class="cfg-nav-sub">Conecta tus herramientas</div></div>
                </div>
                <div class="cfg-nav-item" data-sec="notificaciones" onclick="cambiarSeccionCfg('notificaciones', this)">
                    <span class="cfg-nav-ico"><svg width="18" height="18" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round"><path d="M18 8A6 6 0 0 0 6 8c0 7-3 9-3 9h18s-3-2-3-9"/><path d="M13.73 21a2 2 0 0 1-3.46 0"/></svg></span>
                    <div><div class="cfg-nav-title">Notificaciones</div><div class="cfg-nav-sub">Alertas y avisos</div></div>
                </div>
                <div class="cfg-nav-item" data-sec="seguridad" onclick="cambiarSeccionCfg('seguridad', this)">
                    <span class="cfg-nav-ico"><svg width="18" height="18" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round"><path d="M12 22s8-4 8-10V5l-8-3-8 3v7c0 6 8 10 8 10z"/></svg></span>
                    <div><div class="cfg-nav-title">Seguridad</div><div class="cfg-nav-sub">Privacidad y acceso</div></div>
                </div>
            </aside>

            <main>
                <!-- SECCION: INTEGRACIONES (PRINCIPAL) -->
                <section id="pane-integraciones" class="cfg-pane active">
                    <div class="cfg-banner">
                        <div class="cfg-banner-illus" aria-hidden="true">
                            <svg width="210" height="122" viewBox="0 0 210 122" fill="none">
                                <line x1="105" y1="84" x2="54" y2="42" stroke="rgba(255,255,255,0.35)" stroke-width="2"/>
                                <line x1="105" y1="84" x2="105" y2="28" stroke="rgba(255,255,255,0.35)" stroke-width="2"/>
                                <line x1="105" y1="84" x2="156" y2="42" stroke="rgba(255,255,255,0.35)" stroke-width="2"/>
                                <line x1="105" y1="84" x2="40" y2="88" stroke="rgba(255,255,255,0.35)" stroke-width="2"/>
                                <circle cx="105" cy="84" r="22" fill="rgba(255,255,255,0.16)" stroke="rgba(255,255,255,0.45)" stroke-width="1.5"/>
                                <path d="M98 81a8 8 0 0 1 13-3m1 9a8 8 0 0 1-13 3" stroke="#fff" stroke-width="2" stroke-linecap="round"/>
                                <rect x="87" y="10" width="36" height="36" rx="10" fill="#FFFFFF"/>
                                <text x="105" y="34" text-anchor="middle" font-size="18" font-weight="800" fill="#1769C2">G</text>
                                <rect x="34" y="24" width="34" height="34" rx="9" fill="#FFFFFF"/>
                                <rect x="42" y="32" width="18" height="18" rx="3" fill="#0078D4"/>
                                <text x="51" y="45" text-anchor="middle" font-size="11" font-weight="800" fill="#FFFFFF">O</text>
                                <rect x="140" y="24" width="36" height="36" rx="9" fill="#FFFFFF"/>
                                <text x="158" y="48" text-anchor="middle" font-size="17" font-weight="800" fill="#0B315B">N</text>
                                <rect x="20" y="70" width="34" height="34" rx="9" fill="#FFFFFF"/>
                                <rect x="27" y="79" width="20" height="16" rx="4" fill="#2D8CFF"/>
                            </svg>
                        </div>
                        <div class="cfg-banner-copy">
                            <h2>Integraciones y servicios</h2>
                            <p>Conecta tus aplicaciones favoritas y sincroniza tu trabajo en un solo lugar.</p>
                            <span role="button" tabindex="0" class="cfg-btn-white" onclick="document.getElementById('secConexiones').scrollIntoView({behavior:'smooth'});">
                                Gestionar conexiones
                                <svg width="14" height="14" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2.4" stroke-linecap="round" stroke-linejoin="round"><line x1="5" y1="12" x2="19" y2="12"/><polyline points="12 5 19 12 12 19"/></svg>
                            </span>
                        </div>
                    </div>

                    <h3 class="cfg-sec-title" id="secConexiones">Tus conexiones</h3>
                    <div class="cfg-card">
                        <!-- GOOGLE WORKSPACE -->
                        <div class="cfg-conn-row" data-search="google workspace gmail calendar">
                            <div class="cfg-conn-left">
                                <div class="cfg-app-ico">
                                    <svg width="22" height="22" viewBox="0 0 24 24"><path fill="#EA4335" d="M12 10.2v3.9h5.5c-.24 1.25-.96 2.31-2.04 3.02l3.3 2.56c1.92-1.77 3.03-4.38 3.03-7.48 0-.72-.06-1.41-.19-2.08H12z"/><path fill="#4285F4" d="M21.8 12.2c0-.72-.06-1.41-.19-2.08H12v3.9h5.5c-.24 1.25-.96 2.31-2.04 3.02l3.3 2.56c1.92-1.77 3.04-4.3 3.04-7.4z"/><path fill="#FBBC05" d="M5.27 14.29A5.99 5.99 0 0 1 4.95 12c0-.8.14-1.57.32-2.29L1.97 7.15A9.97 9.97 0 0 0 1 12c0 1.61.39 3.14 1.07 4.49l3.2-2.2z"/><path fill="#34A853" d="M12 22c2.7 0 4.96-.9 6.62-2.42l-3.3-2.56c-.9.6-2.04.96-3.32.96-2.55 0-4.71-1.72-5.48-4.04l-3.25 2.51C4.92 19.69 8.21 22 12 22z"/></svg>
                                </div>
                                <div>
                                    <div class="cfg-conn-name">Google Workspace</div>
                                    <div class="cfg-conn-desc" id="descGoogleConn">Gmail · Google Calendar</div>
                                </div>
                            </div>
                            <div class="cfg-conn-right">
                                <span id="badgeGoogleConn" class="cfg-badge cfg-badge--muted">Verificando...</span>
                                <span id="btnGoogleConn" role="button" tabindex="0" class="cfg-btn-outline" onclick="accionGoogleOAuth()">Conectar</span>
                            </div>
                        </div>

                        <!-- MICROSOFT 365 -->
                        <div class="cfg-conn-row" data-search="microsoft 365 outlook teams calendario">
                            <div class="cfg-conn-left">
                                <div class="cfg-app-ico">
                                    <svg width="22" height="22" viewBox="0 0 24 24"><rect x="2" y="2" width="9" height="9" fill="#F25022"/><rect x="13" y="2" width="9" height="9" fill="#7FBA00"/><rect x="2" y="13" width="9" height="9" fill="#00A4EF"/><rect x="13" y="13" width="9" height="9" fill="#FFB900"/></svg>
                                </div>
                                <div>
                                    <div class="cfg-conn-name">Microsoft 365</div>
                                    <div class="cfg-conn-desc" id="descMicrosoftConn">Outlook · Teams · Calendario</div>
                                </div>
                            </div>
                            <div class="cfg-conn-right">
                                <span id="badgeMicrosoftConn" class="cfg-badge cfg-badge--muted">Verificando...</span>
                                <span id="btnMicrosoftConn" role="button" tabindex="0" class="cfg-btn-outline" onclick="accionMicrosoftConn()">Conectar</span>
                            </div>
                        </div>

                        <!-- NOTION -->
                        <div class="cfg-conn-row" data-search="notion documentacion bases de datos espacios">
                            <div class="cfg-conn-left">
                                <div class="cfg-app-ico">
                                    <svg width="22" height="22" viewBox="0 0 24 24" fill="none"><rect x="3" y="3" width="18" height="18" rx="3" stroke="#0B315B" stroke-width="2"/><path d="M8 17V7l8 10V7" stroke="#0B315B" stroke-width="2" stroke-linecap="round" stroke-linejoin="round"/></svg>
                                </div>
                                <div>
                                    <div class="cfg-conn-name">Notion</div>
                                    <div class="cfg-conn-desc">Documentación · Bases de datos · Espacios de trabajo</div>
                                </div>
                            </div>
                            <div class="cfg-conn-right">
                                <span class="cfg-badge <%= NotionConfigurado ? "cfg-badge--ok" : "cfg-badge--muted" %>"><%= NotionConfigurado ? "Conectado" : "No conectado" %></span>
                                <span role="button" tabindex="0" class="cfg-btn-outline" onclick="administrarNotion()"><%= NotionConfigurado ? "Administrar ›" : "Conectar" %></span>
                            </div>
                        </div>

                        <!-- ZOOM -->
                        <div class="cfg-conn-row" data-search="zoom reuniones virtuales video">
                            <div class="cfg-conn-left">
                                <div class="cfg-app-ico" style="background:#EFF6FF;border-color:#BFDBFE;">
                                    <svg width="22" height="22" viewBox="0 0 24 24" fill="none" stroke="#2D8CFF" stroke-width="2" stroke-linecap="round" stroke-linejoin="round"><polygon points="23 7 16 12 23 17 23 7"/><rect x="1" y="5" width="15" height="14" rx="2" ry="2"/></svg>
                                </div>
                                <div>
                                    <div class="cfg-conn-name">Zoom</div>
                                    <div class="cfg-conn-desc">Reuniones virtuales</div>
                                </div>
                            </div>
                            <div class="cfg-conn-right">
                                <% bool zoomOk = !string.IsNullOrEmpty(CfgZoomAccountId) && !string.IsNullOrEmpty(CfgZoomClientId) && !string.IsNullOrEmpty(CfgZoomClientSecret); %>
                                <span id="badgeZoomConn" class="cfg-badge <%= zoomOk ? "cfg-badge--ok" : "cfg-badge--muted" %>"><%= zoomOk ? "Conectado" : "No conectado" %></span>
                                <span role="button" tabindex="0" class="cfg-btn-outline" onclick="abrirModalVideo('ZOOM')"><%= zoomOk ? "Administrar ›" : "Conectar" %></span>
                            </div>
                        </div>
                    </div>

                    <h3 class="cfg-sec-title">Asistentes de Inteligencia Artificial</h3>
                    <div class="cfg-card">
                        <div class="cfg-conn-row" data-search="openai chatgpt ia asistente">
                            <div class="cfg-conn-left">
                                <div class="cfg-app-ico"><svg width="20" height="20" viewBox="0 0 24 24" fill="none" stroke="#0B315B" stroke-width="2" stroke-linecap="round" stroke-linejoin="round"><path d="M12 2a4 4 0 0 1 4 4v2h2a4 4 0 0 1 0 8h-2v2a4 4 0 0 1-8 0v-2H6a4 4 0 0 1 0-8h2V6a4 4 0 0 1 4-4z"/></svg></div>
                                <div>
                                    <div class="cfg-conn-name">ChatGPT (OpenAI)</div>
                                    <div class="cfg-conn-desc">Modelo activo: <%= Server.HtmlEncode(OpenAiModelo) %> · Análisis y redacción en Themis IA</div>
                                </div>
                            </div>
                            <div class="cfg-conn-right">
                                <span class="cfg-badge <%= OpenAiConfigurado ? "cfg-badge--ok" : "cfg-badge--muted" %>"><%= OpenAiConfigurado ? "Conectado" : "No conectado" %></span>
                                <span role="button" tabindex="0" class="cfg-btn-outline" onclick="mostrarInfoIa('OpenAI / ChatGPT', '<%= OpenAiConfigurado ? "Conectado con modelo " + HttpUtility.JavaScriptStringEncode(OpenAiModelo) + " en Web.config." : "Sin API Key configurada en Web.config." %> La búsqueda automática se desactiva con Legal:Themis:WebHabilitada=false. Las operaciones requieren el rol configurado en Legal:Themis:RolOperaciones.')">Administrar ›</span>
                            </div>
                        </div>
                        <div class="cfg-conn-row" data-search="claude anthropic ia">
                            <div class="cfg-conn-left">
                                <div class="cfg-app-ico"><svg width="20" height="20" viewBox="0 0 24 24" fill="none" stroke="#718096" stroke-width="2" stroke-linecap="round" stroke-linejoin="round"><circle cx="12" cy="12" r="9"/><path d="M9 12h6"/></svg></div>
                                <div>
                                    <div class="cfg-conn-name">Claude (Anthropic)</div>
                                    <div class="cfg-conn-desc">Revisión avanzada de contratos (requiere API Key de Anthropic)</div>
                                </div>
                            </div>
                            <div class="cfg-conn-right">
                                <span class="cfg-badge cfg-badge--muted">No conectado</span>
                                <span role="button" tabindex="0" class="cfg-btn-outline" onclick="mostrarInfoIa('Claude (Anthropic)', 'Disponible para activar en Fase 2 agregando una API Key de Anthropic en el servidor.')">Conectar</span>
                            </div>
                        </div>
                        <div class="cfg-conn-row" data-search="gemini google ia">
                            <div class="cfg-conn-left">
                                <div class="cfg-app-ico"><svg width="20" height="20" viewBox="0 0 24 24" fill="none" stroke="#718096" stroke-width="2" stroke-linecap="round" stroke-linejoin="round"><polygon points="12 2 15 9 22 12 15 15 12 22 9 15 2 12 9 9 12 2"/></svg></div>
                                <div>
                                    <div class="cfg-conn-name">Gemini (Google AI)</div>
                                    <div class="cfg-conn-desc">Asistente documental multimodal (requiere API Key de Google AI)</div>
                                </div>
                            </div>
                            <div class="cfg-conn-right">
                                <span class="cfg-badge cfg-badge--muted">No conectado</span>
                                <span role="button" tabindex="0" class="cfg-btn-outline" onclick="mostrarInfoIa('Gemini (Google AI)', 'Disponible para activar en Fase 2 agregando una API Key de Google AI Studio en el servidor.')">Conectar</span>
                            </div>
                        </div>
                    </div>
                </section>

                <!-- SECCION: GENERAL -->
                <section id="pane-general" class="cfg-pane">
                    <div class="cfg-card">
                        <div class="cfg-card-head">
                            <h2>Preferencias generales del espacio</h2>
                        </div>
                        <div class="cfg-card-body">
                            <div class="cfg-grid-2">
                                <div>
                                    <div style="font-size:11.5px;font-weight:700;color:#718096;text-transform:uppercase;">Espacio de trabajo</div>
                                    <div style="font-size:14.5px;font-weight:700;color:#0B315B;margin-top:4px;">Números One · Área Legal</div>
                                </div>
                                <div>
                                    <div style="font-size:11.5px;font-weight:700;color:#718096;text-transform:uppercase;">Zona horaria operativa</div>
                                    <div style="font-size:14.5px;font-weight:700;color:#0B315B;margin-top:4px;">America/Guayaquil (UTC-05:00)</div>
                                </div>
                            </div>
                        </div>
                    </div>

                    <div class="cfg-card">
                        <div class="cfg-card-head">
                            <h2>Correo institucional de respaldo (SMTP)</h2>
                            <span id="badgeSmtpEstado" class="cfg-badge cfg-badge--muted">Verificando...</span>
                        </div>
                        <div class="cfg-card-body">
                            <p style="font-size:13px;color:#718096;margin:0 0 14px;">Se utiliza cuando una abogada no tiene vinculada su cuenta personal de Gmail o Microsoft 365.</p>
                            <div class="cfg-grid-2">
                                <div class="resp-field"><label for="smtpHost">Servidor SMTP</label><input id="smtpHost" class="resp-input" placeholder="smtp.gmail.com" /></div>
                                <div class="resp-field"><label for="smtpPuerto">Puerto</label><input id="smtpPuerto" type="number" class="resp-input" placeholder="587" /></div>
                                <div class="resp-field"><label for="smtpCorreo">Correo remitente</label><input id="smtpCorreo" type="email" class="resp-input" placeholder="notificaciones@firma.com" /></div>
                                <div class="resp-field"><label for="smtpNombre">Nombre visible</label><input id="smtpNombre" class="resp-input" placeholder="Números One - Área Legal" /></div>
                                <div class="resp-field" style="grid-column:1 / -1;"><label for="smtpClave">Clave de aplicación / SMTP</label><input id="smtpClave" type="password" class="resp-input" placeholder="Dejar vacío para conservar la clave actual" /></div>
                            </div>
                            <div style="display:flex;justify-content:flex-end;margin-top:8px;">
                                <span role="button" tabindex="0" class="cfg-btn-pri" onclick="guardarSmtpConfig()">Guardar configuración SMTP</span>
                            </div>
                        </div>
                    </div>
                </section>

                <!-- SECCION: USUARIOS Y ROLES (RESPONSABLES CONSERVADO) -->
                <section id="pane-usuarios" class="cfg-pane">
                    <div class="cfg-card">
                        <div class="cfg-card-head">
                            <h2>Responsables y abogadas</h2>
                            <span role="button" tabindex="0" class="cfg-btn-pri" onclick="abrirModalResp(0, '', '', true)">+ Nuevo responsable</span>
                        </div>
                        <div style="overflow-x:auto;">
                            <table class="resp-table">
                                <thead>
                                    <tr>
                                        <th>Nombre</th>
                                        <th>Cargo / Rol</th>
                                        <th>Estado</th>
                                        <th style="text-align:right;">Acciones</th>
                                    </tr>
                                </thead>
                                <tbody id="tbodyRespLegal">
                                    <%= HtmlFilasResponsables %>
                                </tbody>
                            </table>
                        </div>
                    </div>
                </section>

                <!-- SECCION: NOTIFICACIONES -->
                <section id="pane-notificaciones" class="cfg-pane">
                    <div class="cfg-card">
                        <div class="cfg-card-head">
                            <h2>Alertas y avisos del Área Legal</h2>
                        </div>
                        <div class="cfg-conn-row">
                            <div class="cfg-conn-left">
                                <div class="cfg-app-ico"><svg width="20" height="20" viewBox="0 0 24 24" fill="none" stroke="#1769C2" stroke-width="2" stroke-linecap="round" stroke-linejoin="round"><rect x="3" y="4" width="18" height="18" rx="2"/><line x1="16" y1="2" x2="16" y2="6"/><line x1="8" y1="2" x2="8" y2="6"/><line x1="3" y1="10" x2="21" y2="10"/></svg></div>
                                <div>
                                    <div class="cfg-conn-name">Resumen diario de vencimientos</div>
                                    <div class="cfg-conn-desc">Configura los correos de titular y suplente para recordatorios (30, 15, 7, 3, 1 y 90/60 días).</div>
                                </div>
                            </div>
                            <div class="cfg-conn-right">
                                <span class="cfg-badge cfg-badge--ok">Activo</span>
                                <a href="Calendario.aspx" class="cfg-btn-outline" style="text-decoration:none;">Configurar en Calendario ›</a>
                            </div>
                        </div>
                        <div class="cfg-conn-row">
                            <div class="cfg-conn-left">
                                <div class="cfg-app-ico"><svg width="20" height="20" viewBox="0 0 24 24" fill="none" stroke="#1769C2" stroke-width="2" stroke-linecap="round" stroke-linejoin="round"><path d="M18 8A6 6 0 0 0 6 8c0 7-3 9-3 9h18s-3-2-3-9"/><path d="M13.73 21a2 2 0 0 1-3.46 0"/></svg></div>
                                <div>
                                    <div class="cfg-conn-name">Campana de alertas en tiempo real</div>
                                    <div class="cfg-conn-desc">Notificaciones de tareas vencidas, documentos por insistir y asuntos sin novedad en Inicio.</div>
                                </div>
                            </div>
                            <div class="cfg-conn-right">
                                <span class="cfg-badge cfg-badge--ok">Activo</span>
                            </div>
                        </div>
                    </div>
                </section>

                <!-- SECCION: SEGURIDAD (AUDITORIA CONSERVADA) -->
                <section id="pane-seguridad" class="cfg-pane">
                    <div class="cfg-card">
                        <div class="cfg-card-head" style="flex-direction:column;align-items:stretch;">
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
                                <span role="button" tabindex="0" class="aud-btn aud-btn--sec" onclick="limpiarFiltrosAuditoria()">Limpiar</span>
                                <span role="button" tabindex="0" class="aud-btn aud-btn--sec" onclick="exportarAuditoriaCsv()">Descargar Excel</span>
                            </div>
                        </div>
                        <div style="overflow-x:auto;">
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
                        </div>
                        <div id="audPager" class="aud-pager" style="display:none;"></div>
                    </div>
                </section>
            </main>
        </div>
    </div>

    <!-- MODAL RESPONSABLE (CONSERVADO) -->
    <div id="modalResp" class="resp-modal-backdrop" onclick="if(event.target===this)cerrarModalResp();">
        <div class="resp-modal">
            <h3 id="modalRespTitulo">Nuevo responsable</h3>
            <input type="hidden" id="hdRespId" value="0" />
            <div class="resp-field" style="display:flex;align-items:center;gap:14px;">
                <div id="respFotoPreview" style="width:52px;height:52px;border-radius:9999px;background:#0B315B;color:#fff;font-size:16px;font-weight:800;display:flex;align-items:center;justify-content:center;overflow:hidden;border:2px solid #cbd5e1;flex-shrink:0;">RL</div>
                <div style="display:flex;flex-direction:column;gap:4px;">
                    <label style="margin:0;">Foto de perfil (opcional)</label>
                    <div style="display:flex;gap:8px;align-items:center;">
                        <input type="file" id="inpRespFoto" accept="image/*" style="display:none;" onchange="procesarFotoResp(this)" />
                        <span role="button" tabindex="0" class="btn-cancel-legal" style="padding:5px 12px;font-size:12px;" onclick="document.getElementById('inpRespFoto').click()">Subir imagen</span>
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
                <span role="button" tabindex="0" class="cfg-btn-pri" onclick="guardarResp()">Guardar</span>
            </div>
        </div>
    </div>

    <!-- MODAL CREDENCIALES VIDEO (ZOOM / MICROSOFT TEAMS) -->
    <div id="modalVideoCfg" class="resp-modal-backdrop" onclick="if(event.target===this)cerrarModalVideo();">
        <div class="resp-modal">
            <h3 id="modalVideoTit">Configurar integración</h3>
            <div id="grpZoomFields">
                <div class="resp-field"><label for="cfgZoomAcc">Zoom Account ID</label><input type="text" id="cfgZoomAcc" class="resp-input" value="<%= HttpUtility.HtmlAttributeEncode(CfgZoomAccountId) %>" placeholder="Account ID de Zoom Server-to-Server" /></div>
                <div class="resp-field"><label for="cfgZoomCli">Zoom Client ID</label><input type="text" id="cfgZoomCli" class="resp-input" value="<%= HttpUtility.HtmlAttributeEncode(CfgZoomClientId) %>" placeholder="Client ID" /></div>
                <div class="resp-field"><label for="cfgZoomSec">Zoom Client Secret</label><input type="password" id="cfgZoomSec" class="resp-input" value="<%= HttpUtility.HtmlAttributeEncode(CfgZoomClientSecret) %>" placeholder="Client Secret" /></div>
            </div>
            <div id="grpTeamsFields">
                <div class="resp-field"><label for="cfgTeamsTen">Tenant ID (Microsoft Entra)</label><input type="text" id="cfgTeamsTen" class="resp-input" value="<%= HttpUtility.HtmlAttributeEncode(CfgTeamsTenantId) %>" placeholder="Directory (tenant) ID" /></div>
                <div class="resp-field"><label for="cfgTeamsCli">Client ID (Application)</label><input type="text" id="cfgTeamsCli" class="resp-input" value="<%= HttpUtility.HtmlAttributeEncode(CfgTeamsClientId) %>" placeholder="Application (client) ID" /></div>
                <div class="resp-field"><label for="cfgTeamsSec">Client Secret</label><input type="password" id="cfgTeamsSec" class="resp-input" value="<%= HttpUtility.HtmlAttributeEncode(CfgTeamsClientSecret) %>" placeholder="Client Secret" /></div>
                <div class="resp-field"><label for="cfgTeamsOrg">Correo organizador Teams (opcional)</label><input type="email" id="cfgTeamsOrg" class="resp-input" value="<%= HttpUtility.HtmlAttributeEncode(CfgTeamsOrg) %>" placeholder="abogada@firma.com" /></div>
            </div>
            <div class="resp-modal-actions">
                <span role="button" tabindex="0" class="btn-cancel-legal" onclick="cerrarModalVideo()">Cancelar</span>
                <span role="button" tabindex="0" class="cfg-btn-pri" onclick="guardarIntegracionesVideo()">Guardar credenciales</span>
            </div>
        </div>
    </div>

    <script src="https://cdn.jsdelivr.net/npm/sweetalert2@11"></script>
    <script>
        var OAUTH_ESTADO = { google: {}, microsoft: {} };

        function cambiarSeccionCfg(sec, el) {
            document.querySelectorAll('#cfgNavMenu .cfg-nav-item').forEach(function (n) {
                n.classList.toggle('active', n.getAttribute('data-sec') === sec);
            });
            document.querySelectorAll('.cfg-pane').forEach(function (p) {
                p.classList.toggle('active', p.id === ('pane-' + sec));
            });
        }

        function buscarEnConfiguracion(q) {
            var txt = (q || '').trim().toLowerCase();
            if (!txt) {
                document.querySelectorAll('.cfg-conn-row, #tbodyRespLegal tr').forEach(function (r) { r.style.display = ''; });
                return;
            }
            if ('general preferencias sistema smtp correo'.indexOf(txt) >= 0) cambiarSeccionCfg('general', document.querySelector('[data-sec="general"]'));
            else if ('usuarios roles responsables abogadas'.indexOf(txt) >= 0) cambiarSeccionCfg('usuarios', document.querySelector('[data-sec="usuarios"]'));
            else if ('notificaciones alertas avisos resumen'.indexOf(txt) >= 0) cambiarSeccionCfg('notificaciones', document.querySelector('[data-sec="notificaciones"]'));
            else if ('seguridad auditoria logs excel'.indexOf(txt) >= 0) cambiarSeccionCfg('seguridad', document.querySelector('[data-sec="seguridad"]'));
            else if ('integraciones google gmail calendar microsoft outlook teams notion zoom'.indexOf(txt) >= 0) cambiarSeccionCfg('integraciones', document.querySelector('[data-sec="integraciones"]'));

            document.querySelectorAll('#pane-integraciones .cfg-conn-row').forEach(function (r) {
                var ds = (r.getAttribute('data-search') || r.textContent || '').toLowerCase();
                r.style.display = ds.indexOf(txt) >= 0 ? '' : 'none';
            });
            document.querySelectorAll('#tbodyRespLegal tr').forEach(function (r) {
                var ds = (r.getAttribute('data-search') || r.textContent || '').toLowerCase();
                r.style.display = ds.indexOf(txt) >= 0 ? '' : 'none';
            });
        }

        function cargarEstadoIntegraciones() {
            fetch('VincularCuentaOAuth.ashx?op=estado', { credentials: 'same-origin' })
                .then(function (r) { return r.json(); })
                .then(function (res) {
                    if (!res || !res.success) return;
                    OAUTH_ESTADO = res;
                    pintarEstadoGoogle(res.google || {});
                    pintarEstadoMicrosoft(res.microsoft || {});
                })
                .catch(function () {
                    pintarEstadoGoogle({});
                    pintarEstadoMicrosoft({});
                });
        }

        function pintarEstadoGoogle(g) {
            var b = document.getElementById('badgeGoogleConn');
            var btn = document.getElementById('btnGoogleConn');
            var desc = document.getElementById('descGoogleConn');
            if (!b || !btn) return;
            if (g.conectado) {
                b.className = 'cfg-badge cfg-badge--ok';
                b.textContent = 'Conectado';
                desc.textContent = 'Gmail · Google Calendar (' + (g.correo || 'Cuenta vinculada') + ')';
                btn.textContent = 'Administrar ›';
            } else if (g.appConfigurada) {
                b.className = 'cfg-badge cfg-badge--muted';
                b.textContent = 'No conectado';
                desc.textContent = 'Gmail · Google Calendar';
                btn.textContent = 'Conectar';
            } else {
                b.className = 'cfg-badge cfg-badge--warn';
                b.textContent = 'Pendiente';
                desc.textContent = 'Gmail · Google Calendar (falta Client ID / Secret)';
                btn.textContent = 'Conectar';
            }
        }

        function pintarEstadoMicrosoft(m) {
            var b = document.getElementById('badgeMicrosoftConn');
            var btn = document.getElementById('btnMicrosoftConn');
            var desc = document.getElementById('descMicrosoftConn');
            if (!b || !btn) return;
            if (m.conectado) {
                b.className = 'cfg-badge cfg-badge--ok';
                b.textContent = 'Conectado';
                desc.textContent = 'Outlook · Teams · Calendario (' + (m.correo || 'Cuenta vinculada') + ')';
                btn.textContent = 'Administrar ›';
            } else if (m.appConfigurada) {
                b.className = 'cfg-badge cfg-badge--warn';
                b.textContent = 'Pendiente';
                desc.textContent = 'Outlook · Teams · Calendario (listo para vincular)';
                btn.textContent = 'Conectar';
            } else {
                b.className = 'cfg-badge cfg-badge--warn';
                b.textContent = 'Pendiente';
                desc.textContent = 'Outlook · Teams · Calendario';
                btn.textContent = 'Conectar';
            }
        }

        function abrirPopupOAuthCfg(prov) {
            var w = 520, h = 640;
            var left = Math.max(0, (screen.width - w) / 2), top = Math.max(0, (screen.height - h) / 2);
            window.open('VincularCuentaOAuth.ashx?op=iniciar&prov=' + encodeURIComponent(prov), 'legalOAuthCfg',
                'width=' + w + ',height=' + h + ',left=' + left + ',top=' + top + ',resizable=yes,scrollbars=yes');
        }

        window.addEventListener('message', function (ev) {
            if (ev.origin !== window.location.origin) return;
            var d = ev.data;
            if (!d || d.type !== 'legal-oauth-done') return;
            cargarEstadoIntegraciones();
            Swal.fire({ icon: d.ok ? 'success' : 'warning', title: d.ok ? 'Cuenta vinculada' : 'Aviso', text: d.mensaje || '' });
        });

        function accionGoogleOAuth() {
            var g = (OAUTH_ESTADO && OAUTH_ESTADO.google) || {};
            if (!g.conectado) {
                if (!g.appConfigurada) {
                    Swal.fire({ icon: 'info', title: 'Credenciales requeridas', text: 'Configura OAuth:GoogleClientId y OAuth:GoogleClientSecret en Web.config para conectar Google Workspace.' });
                    return;
                }
                abrirPopupOAuthCfg('GOOGLE');
                return;
            }
            Swal.fire({
                title: 'Google Workspace',
                html: '<div style="text-align:left;font-size:13.5px;color:#334155;line-height:1.6;">' +
                      '<div><strong>Cuenta conectada:</strong> ' + escAudHtml(g.correo || '-') + '</div>' +
                      '<div><strong>Fecha de vinculación:</strong> ' + escAudHtml(g.fecha || '-') + '</div>' +
                      '<div><strong>Servicios autorizados:</strong> Gmail (envío/lectura) y Google Calendar</div></div>',
                showCancelButton: true,
                showDenyButton: true,
                confirmButtonText: 'Reautorizar',
                denyButtonText: 'Desconectar',
                cancelButtonText: 'Cerrar',
                confirmButtonColor: '#1769C2',
                denyButtonColor: '#dc2626'
            }).then(function (r) {
                if (r.isConfirmed) abrirPopupOAuthCfg('GOOGLE');
                else if (r.isDenied) desvincularOAuthCfg('GOOGLE');
            });
        }

        function accionMicrosoftConn() {
            var m = (OAUTH_ESTADO && OAUTH_ESTADO.microsoft) || {};
            if (m.conectado) {
                Swal.fire({
                    title: 'Microsoft 365',
                    html: '<div style="text-align:left;font-size:13.5px;color:#334155;line-height:1.6;">' +
                          '<div><strong>Cuenta conectada:</strong> ' + escAudHtml(m.correo || '-') + '</div>' +
                          '<div><strong>Fecha de vinculación:</strong> ' + escAudHtml(m.fecha || '-') + '</div>' +
                          '<div><strong>Servicios:</strong> Outlook, Microsoft Teams y Calendario</div></div>',
                    showCancelButton: true,
                    showDenyButton: true,
                    confirmButtonText: 'Configurar App M365',
                    denyButtonText: 'Desconectar',
                    cancelButtonText: 'Cerrar',
                    confirmButtonColor: '#1769C2',
                    denyButtonColor: '#dc2626'
                }).then(function (r) {
                    if (r.isConfirmed) abrirModalVideo('TEAMS');
                    else if (r.isDenied) desvincularOAuthCfg('MICROSOFT');
                });
                return;
            }
            if (m.appConfigurada) {
                abrirPopupOAuthCfg('MICROSOFT');
            } else {
                abrirModalVideo('TEAMS');
            }
        }

        function desvincularOAuthCfg(prov) {
            Swal.fire({
                icon: 'warning',
                title: '¿Desconectar integración?',
                text: 'Se revocará el enlace de esta cuenta en Números One.',
                showCancelButton: true,
                confirmButtonText: 'Sí, desconectar',
                cancelButtonText: 'Cancelar',
                confirmButtonColor: '#dc2626'
            }).then(function (r) {
                if (!r.isConfirmed) return;
                fetch('VincularCuentaOAuth.ashx?op=desvincular&prov=' + encodeURIComponent(prov), { method: 'POST', credentials: 'same-origin' })
                    .then(function (resp) { return resp.json(); })
                    .then(function (res) {
                        if (res && res.success) {
                            cargarEstadoIntegraciones();
                            Swal.fire({ icon: 'success', title: 'Desconectado', timer: 1400, showConfirmButton: false });
                        } else {
                            Swal.fire({ icon: 'error', title: 'Error', text: (res && res.error) || 'No se pudo desconectar.' });
                        }
                    });
            });
        }

        function administrarNotion() {
            var ok = <%= NotionConfigurado ? "true" : "false" %>;
            Swal.fire({
                icon: ok ? 'info' : 'warning',
                title: 'Notion',
                html: ok
                    ? '<div style="text-align:left;font-size:13.5px;color:#334155;line-height:1.6;">' +
                      '<div><strong>Estado:</strong> Conectado al espacio de la firma</div>' +
                      '<div><strong>Base Asuntos/Tareas:</strong> <%= HttpUtility.JavaScriptStringEncode(NotionDbMask) %></div>' +
                      '<div><strong>Base Reuniones:</strong> <%= HttpUtility.JavaScriptStringEncode(NotionReuMask) %></div></div>'
                    : 'Configura <code>Notion:ApiToken</code> y <code>Notion:DatabaseId</code> en Web.config para activar Notion.',
                confirmButtonColor: '#1769C2'
            });
        }

        function mostrarInfoIa(nombre, msg) {
            Swal.fire({ icon: 'info', title: nombre, text: msg, confirmButtonColor: '#1769C2' });
        }

        function abrirModalVideo(modo) {
            document.getElementById('modalVideoTit').textContent = modo === 'ZOOM' ? 'Configurar Zoom corporativo' : 'Configurar Microsoft 365 / Teams';
            document.getElementById('grpZoomFields').style.display = modo === 'ZOOM' ? 'block' : 'none';
            document.getElementById('grpTeamsFields').style.display = modo === 'TEAMS' ? 'block' : 'none';
            document.getElementById('modalVideoCfg').classList.add('open');
        }
        function cerrarModalVideo() {
            document.getElementById('modalVideoCfg').classList.remove('open');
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
                    cerrarModalVideo();
                    Swal.fire({ icon: 'success', title: 'Credenciales guardadas', text: 'La configuración se actualizó correctamente.', timer: 1600, showConfirmButton: false });
                    setTimeout(function () { window.location.reload(); }, 1000);
                } else {
                    Swal.fire({ icon: 'error', title: 'Error', text: (res && res.error) ? res.error : 'No se pudo guardar.' });
                }
            }).catch(function () {
                Swal.fire({ icon: 'error', title: 'Sin conexión', text: 'No se pudo guardar en este momento.' });
            });
        }

        function cargarSmtpConfig() {
            fetch('GuardarSmtp.ashx?accion=obtener', { credentials: 'same-origin' })
                .then(function (r) { return r.json(); })
                .then(function (res) {
                    if (!res || !res.success) return;
                    document.getElementById('smtpHost').value = res.host || 'smtp.gmail.com';
                    document.getElementById('smtpPuerto').value = res.puerto || 587;
                    document.getElementById('smtpCorreo').value = res.correo || '';
                    document.getElementById('smtpNombre').value = res.nombre || '';
                    var b = document.getElementById('badgeSmtpEstado');
                    if (b) {
                        b.className = 'cfg-badge ' + (res.correo && res.tieneClave ? 'cfg-badge--ok' : 'cfg-badge--muted');
                        b.textContent = (res.correo && res.tieneClave) ? 'Configurado' : 'Sin configurar';
                    }
                }).catch(function () { });
        }

        function guardarSmtpConfig() {
            var host = (document.getElementById('smtpHost').value || '').trim();
            var puerto = parseInt(document.getElementById('smtpPuerto').value, 10) || 587;
            var correo = (document.getElementById('smtpCorreo').value || '').trim();
            var nombre = (document.getElementById('smtpNombre').value || '').trim();
            var clave = document.getElementById('smtpClave').value || '';
            if (!host || !correo) {
                Swal.fire({ icon: 'warning', title: 'Campos requeridos', text: 'Ingresa el servidor SMTP y el correo remitente.' });
                return;
            }
            fetch('GuardarSmtp.ashx', {
                method: 'POST',
                headers: { 'Content-Type': 'application/json' },
                body: JSON.stringify({ host: host, puerto: puerto, correo: correo, nombre: nombre, clave: clave, usarSsl: true })
            }).then(function (r) { return r.json(); }).then(function (res) {
                if (res && res.success) {
                    document.getElementById('smtpClave').value = '';
                    cargarSmtpConfig();
                    Swal.fire({ icon: 'success', title: 'SMTP guardado', timer: 1500, showConfirmButton: false });
                } else {
                    Swal.fire({ icon: 'error', title: 'Error', text: (res && res.error) || 'No se pudo guardar SMTP.' });
                }
            });
        }

        /* ===== AUDITORIA (CONSERVADA) ===== */
        function escAudHtml(s) {
            return String(s || '').replace(/&/g, '&amp;').replace(/</g, '&lt;').replace(/>/g, '&gt;').replace(/"/g, '&quot;');
        }
        function hoyIsoAuditoria() {
            var d = new Date();
            return d.getFullYear() + '-' + String(d.getMonth() + 1).padStart(2, '0') + '-' + String(d.getDate()).padStart(2, '0');
        }
        function esFechaIsoValida(iso) {
            if (!/^\d{4}-\d{2}-\d{2}$/.test(iso)) return false;
            var p = iso.split('-');
            var y = parseInt(p[0], 10), m = parseInt(p[1], 10), d = parseInt(p[2], 10);
            if (y < 2000 || m < 1 || m > 12 || d < 1 || d > 31) return false;
            var dt = new Date(y, m - 1, d);
            return dt.getFullYear() === y && dt.getMonth() === (m - 1) && dt.getDate() === d;
        }
        function validarFiltrosAuditoria() {
            var q = (document.getElementById('audQ').value || '').trim();
            var d1 = (document.getElementById('audDesde').value || '').trim();
            var d2 = (document.getElementById('audHasta').value || '').trim();
            var hoy = hoyIsoAuditoria();
            if (q.length > 120) { Swal.fire({ icon: 'warning', title: 'Filtro inválido', text: 'La búsqueda no puede superar 120 caracteres.' }); return false; }
            if (d1 && (!esFechaIsoValida(d1) || d1 > hoy)) { Swal.fire({ icon: 'warning', title: 'Filtro inválido', text: 'La fecha "Desde" no es válida o es futura.' }); return false; }
            if (d2 && (!esFechaIsoValida(d2) || d2 > hoy)) { Swal.fire({ icon: 'warning', title: 'Filtro inválido', text: 'La fecha "Hasta" no es válida o es futura.' }); return false; }
            if (d1 && d2 && d1 > d2) { Swal.fire({ icon: 'warning', title: 'Filtro inválido', text: 'La fecha "Desde" no puede ser mayor que "Hasta".' }); return false; }
            return true;
        }
        (function initLimitesFechaAuditoria() {
            var hoy = hoyIsoAuditoria();
            var f1 = document.getElementById('audDesde'), f2 = document.getElementById('audHasta');
            if (f1) f1.max = hoy;
            if (f2) f2.max = hoy;
            if (f1 && f2) {
                f1.addEventListener('change', function () { f2.min = f1.value || '2000-01-01'; });
                f2.addEventListener('change', function () { f1.max = (f2.value && f2.value < hoy) ? f2.value : hoy; });
            }
            ['audQ', 'audDesde', 'audHasta'].forEach(function (id) {
                var el = document.getElementById(id);
                if (el) el.addEventListener('keydown', function (e) { if (e.key === 'Enter') { e.preventDefault(); filtrarAuditoriaLegal(); } });
            });
        })();
        function limpiarFiltrosAuditoria() {
            var hoy = hoyIsoAuditoria();
            document.getElementById('audQ').value = '';
            var f1 = document.getElementById('audDesde'), f2 = document.getElementById('audHasta');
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
            tb.innerHTML = '<tr><td colspan="6" style="text-align:center;color:#718096;padding:12px;">Consultando auditoría...</td></tr>';
            var qs = construirParamsAuditoria();
            fetch('TransversalOperacion.ashx?op=auditoria' + (qs ? ('&' + qs) : ''), { credentials: 'same-origin' })
                .then(function (r) { return r.json(); })
                .then(function (res) {
                    if (!res || !res.success) { tb.innerHTML = '<tr><td colspan="6" style="color:#dc2626;">No se pudo consultar la auditoría.</td></tr>'; return; }
                    var rows = res.registros || [];
                    if (!rows.length) { tb.innerHTML = '<tr><td colspan="6" style="text-align:center;color:#718096;padding:14px;">Sin eventos para los filtros aplicados.</td></tr>'; return; }
                    tb.innerHTML = rows.map(function (x) {
                        return '<tr><td>' + escAudHtml(x.fecha) + '</td><td><strong>' + escAudHtml(x.usuario) + '</strong></td>' +
                            '<td><span class="aud-pill aud-upd">' + escAudHtml(x.accion) + '</span></td>' +
                            '<td>' + escAudHtml(x.entidad) + (x.registroId ? (' #' + x.registroId) : '') + '</td>' +
                            '<td>' + escAudHtml(x.detalle) + '</td><td>' + escAudHtml(x.ip) + '</td></tr>';
                    }).join('');
                    paginarAuditoriaLegal(1);
                })
                .catch(function () { tb.innerHTML = '<tr><td colspan="6" style="color:#dc2626;text-align:center;padding:12px;">Error de conexión al consultar la auditoría.</td></tr>'; });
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
            var ini = (pag - 1) * AUD_PAGE_SIZE, fin = Math.min(ini + AUD_PAGE_SIZE, total);
            trs.forEach(function (tr, idx) { tr.style.display = (idx >= ini && idx < fin) ? '' : 'none'; });
            var pags = [];
            for (var i = 1; i <= totalPags; i++) {
                if (i === 1 || i === totalPags || (i >= pag - 1 && i <= pag + 1)) pags.push(i);
                else if (pags[pags.length - 1] !== '...') pags.push('...');
            }
            var htmlBtns = '<button type="button" class="aud-pg-btn" ' + (pag <= 1 ? 'disabled' : '') + ' onclick="paginarAuditoriaLegal(' + (pag - 1) + ')">&lsaquo;</button>';
            pags.forEach(function (p) {
                if (p === '...') htmlBtns += '<span class="aud-pg-dots">&hellip;</span>';
                else htmlBtns += '<button type="button" class="aud-pg-btn' + (p === pag ? ' active' : '') + '" onclick="paginarAuditoriaLegal(' + p + ')">' + p + '</button>';
            });
            htmlBtns += '<button type="button" class="aud-pg-btn" ' + (pag >= totalPags ? 'disabled' : '') + ' onclick="paginarAuditoriaLegal(' + (pag + 1) + ')">&rsaquo;</button>';
            pager.innerHTML = '<span class="aud-pager-info">Mostrando ' + (ini + 1) + '–' + fin + ' de ' + total + ' registros</span><div class="aud-pager-btns">' + htmlBtns + '</div>';
            pager.style.display = 'flex';
        }
        function exportarAuditoriaCsv() {
            if (!validarFiltrosAuditoria()) return;
            var qs = construirParamsAuditoria();
            window.location.href = 'TransversalOperacion.ashx?op=auditoria_csv' + (qs ? ('&' + qs) : '');
        }

        /* ===== RESPONSABLES (CONSERVADO) ===== */
        var respActivoState = true, respFotoBase64 = '';
        function syncToggleActivo() {
            var box = document.getElementById('chkRespBox');
            if (!box) return;
            box.classList.toggle('checked', respActivoState);
            box.textContent = respActivoState ? '✓' : '';
            box.parentElement.setAttribute('aria-checked', respActivoState ? 'true' : 'false');
        }
        function toggleRespActivo() { respActivoState = !respActivoState; syncToggleActivo(); }
        function renderPreviewFotoResp(nombre) {
            var prev = document.getElementById('respFotoPreview'), btnQ = document.getElementById('btnQuitarFotoResp');
            if (!prev) return;
            if (respFotoBase64) {
                prev.innerHTML = '<img src="' + respFotoBase64 + '" style="width:100%;height:100%;object-fit:cover;" />';
                if (btnQ) btnQ.style.display = 'inline';
            } else {
                var pts = (nombre || '').trim().split(/\s+/);
                var ini = pts.length >= 2 ? (pts[0][0] + pts[1][0]).toUpperCase() : ((nombre || 'RL').substring(0, 2).toUpperCase());
                prev.innerHTML = ''; prev.textContent = ini || 'RL';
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
                    var size = 160, canvas = document.createElement('canvas');
                    canvas.width = size; canvas.height = size;
                    var ctx = canvas.getContext('2d'), minDim = Math.min(img.width, img.height);
                    ctx.drawImage(img, (img.width - minDim) / 2, (img.height - minDim) / 2, minDim, minDim, 0, 0, size, size);
                    respFotoBase64 = canvas.toDataURL('image/jpeg', 0.82);
                    renderPreviewFotoResp(document.getElementById('txtRespNombre').value);
                };
                img.src = ev.target.result;
            };
            reader.readAsDataURL(file);
        }
        function quitarFotoResp() {
            respFotoBase64 = '';
            var inp = document.getElementById('inpRespFoto'); if (inp) inp.value = '';
            renderPreviewFotoResp(document.getElementById('txtRespNombre').value);
        }
        function abrirModalResp(id, nombre, cargo, activo) {
            var row = id > 0 ? document.getElementById('respImg_' + id) : null;
            respFotoBase64 = row ? (row.getAttribute('src') || '') : '';
            var inp = document.getElementById('inpRespFoto'); if (inp) inp.value = '';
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
        function cerrarModalResp() { document.getElementById('modalResp').classList.remove('open'); }
        function guardarResp() {
            var id = parseInt(document.getElementById('hdRespId').value, 10) || 0;
            var nombre = (document.getElementById('txtRespNombre').value || '').trim();
            var cargo = (document.getElementById('txtRespCargo').value || '').trim() || 'Abogada / Responsable';
            if (!nombre) { Swal.fire({ icon: 'warning', title: 'Campo requerido', text: 'Ingresa el nombre del responsable.' }); return; }
            fetch('GuardarResponsable.ashx', {
                method: 'POST', headers: { 'Content-Type': 'application/json' },
                body: JSON.stringify({ accion: id > 0 ? 'editar' : 'crear', responsableId: id, nombre: nombre, cargo: cargo, activo: respActivoState, fotoBase64: respFotoBase64 })
            }).then(function (r) { return r.json(); }).then(function (res) {
                if (res && res.success) window.location.reload();
                else Swal.fire({ icon: 'error', title: 'Error', text: (res && res.error) ? res.error : 'No se pudo guardar.' });
            }).catch(function () { Swal.fire({ icon: 'error', title: 'Error de conexión', text: 'Error de conexión al guardar.' }); });
        }
        function eliminarResp(id, nombre) {
            Swal.fire({
                icon: 'warning', title: '¿Eliminar responsable?',
                text: 'Se eliminará a "' + nombre + '" de la lista de responsables.',
                showCancelButton: true, confirmButtonText: 'Sí, eliminar', cancelButtonText: 'Cancelar', confirmButtonColor: '#dc2626'
            }).then(function (result) {
                if (!result.isConfirmed) return;
                fetch('GuardarResponsable.ashx', {
                    method: 'POST', headers: { 'Content-Type': 'application/json' },
                    body: JSON.stringify({ accion: 'eliminar', responsableId: id })
                }).then(function (r) { return r.json(); }).then(function (res) {
                    if (res && res.success) window.location.reload();
                    else Swal.fire({ icon: 'error', title: 'Error', text: (res && res.error) ? res.error : 'No se pudo eliminar.' });
                }).catch(function () { Swal.fire({ icon: 'error', title: 'Error de conexión', text: 'Error de conexión al eliminar.' }); });
            });
        }
        function reasignarCargaResp(origenId, origenNombre) {
            var activos = <%= ResponsablesActivosJson %>.filter(function (x) { return x.id !== origenId; });
            if (!activos.length) { Swal.fire({ icon: 'warning', title: 'Sin destinatarios', text: 'No hay otro responsable activo disponible.' }); return; }
            var opts = activos.map(function (x) { return '<option value="' + x.id + '">' + x.nombre.replace(/</g, '&lt;') + '</option>'; }).join('');
            Swal.fire({
                title: 'Reasignar carga',
                html: '<div style="text-align:left;font-size:13px;color:#334155;"><p style="margin:0 0 10px;">Transferir asuntos activos, tareas pendientes y solicitudes abiertas de <strong>' + origenNombre.replace(/</g, '&lt;') + '</strong> hacia:</p><select id="swReasigDest" style="width:100%;padding:9px 11px;border:1px solid #cbd5e1;border-radius:9px;font-size:13px;">' + opts + '</select></div>',
                showCancelButton: true, confirmButtonText: 'Reasignar ahora', cancelButtonText: 'Cancelar', confirmButtonColor: '#1769C2',
                preConfirm: function () { return parseInt(document.getElementById('swReasigDest').value, 10) || 0; }
            }).then(function (r) {
                if (!r.isConfirmed || !r.value) return;
                fetch('GuardarResponsable.ashx', {
                    method: 'POST', headers: { 'Content-Type': 'application/json' },
                    body: JSON.stringify({ accion: 'reasignar', responsableId: origenId, destinoId: r.value })
                }).then(function (resp) { return resp.json(); }).then(function (res) {
                    if (res && res.success) {
                        Swal.fire({ icon: 'success', title: 'Carga reasignada', text: 'Transferidos a ' + res.destino + ': ' + res.asuntos + ' asunto(s), ' + res.tareas + ' tarea(s) y ' + res.solicitudes + ' solicitud(es).' });
                    } else {
                        Swal.fire({ icon: 'error', title: 'Error', text: (res && res.error) ? res.error : 'No se pudo reasignar.' });
                    }
                }).catch(function () { Swal.fire({ icon: 'error', title: 'Error de conexión', text: 'No se pudo completar la reasignación.' }); });
            });
        }

        paginarAuditoriaLegal(1);
        cargarEstadoIntegraciones();
        cargarSmtpConfig();
    </script>
</asp:Content>
