<%@ Page Title="Configuración - Área Legal" Language="C#" MasterPageFile="~/Site1.Master" AutoEventWireup="true" %>
<%@ Import Namespace="AspxMvc.Legal.Datos" %>
<%@ Import Namespace="System.Configuration" %>
<%@ Import Namespace="System.Data.SqlClient" %>
<%@ Import Namespace="System.Text" %>
<script runat="server">
    protected string HtmlFilasResponsables = "";
    protected string ResponsablesActivosJson = "[]";
    protected string HtmlFilasAuditoria = "";
    protected bool NotionConfigurado = false, OpenAiConfigurado = false, GoogleConfigurado = false, MicrosoftConfigurado = false, SatjeConfigurado = false, ZoomConfigurado = false, TeamsConfigurado = false;
    protected string CfgSatjeCasillero = "", CfgSatjeCorreo = "";

    protected override void OnPreInit(EventArgs e)
    {
        Session["modulo"] = "LEGAL";
        base.OnPreInit(e);
    }

    protected void Page_Load(object sender, EventArgs e)
    {
        string op = (Request["op"] ?? "").Trim().ToLowerInvariant();
        if (op == "guardar_satje")
        {
            GuardarConfigSatje();
            return;
        }
        if (op == "listar_claves")
        {
            ListarClavesPortales();
            return;
        }
        if (op == "guardar_clave")
        {
            GuardarClavePortal();
            return;
        }
        if (op == "eliminar_clave")
        {
            EliminarClavePortal();
            return;
        }
        CargarEstadoAppSettings();
        CargarResponsables();
        CargarIntegracionesVideo();
        CargarConfigSatje();
        CargarAuditoria();
    }

    private string ObtenerUsuarioSesionCfg()
    {
        object ses = (Session != null) ? (Session["userName"] ?? Session["usuario"] ?? Session["userId"]) : null;
        return Convert.ToString(ses ?? "").Trim();
    }

    private bool PuedeAdministrarConfiguracion()
    {
        string u = ObtenerUsuarioSesionCfg();
        if (string.IsNullOrWhiteSpace(u)) return false;
        if (User != null && User.Identity != null && User.Identity.IsAuthenticated)
        {
            if (User.IsInRole("SoloLectura") || User.IsInRole("ReadOnly")) return false;
        }
        return true;
    }

    private void RegistrarAuditoriaCfg(SqlConnection con, string accion, string entidad, string detalle)
    {
        try
        {
            string u = ObtenerUsuarioSesionCfg();
            if (string.IsNullOrEmpty(u)) u = "SISTEMA";
            string ip = (Request != null ? (Request.UserHostAddress ?? "") : "");
            using (SqlCommand cmd = new SqlCommand("INSERT INTO dbo.LegalAuditoria (Usuario, Accion, Entidad, RegistroId, Detalle, IpCliente) VALUES (@U, @A, @E, NULL, @D, @IP);", con))
            {
                cmd.Parameters.AddWithValue("@U", u);
                cmd.Parameters.AddWithValue("@A", accion);
                cmd.Parameters.AddWithValue("@E", entidad);
                cmd.Parameters.AddWithValue("@D", detalle ?? "");
                cmd.Parameters.AddWithValue("@IP", ip);
                cmd.ExecuteNonQuery();
            }
        }
        catch { }
    }

    private void CargarEstadoAppSettings()
    {
        string nTok = (ConfigurationManager.AppSettings["Notion:ApiToken"] ?? "").Trim();
        string nDb = (ConfigurationManager.AppSettings["Notion:DatabaseId"] ?? "").Trim();
        NotionConfigurado = !string.IsNullOrEmpty(nTok) && !string.IsNullOrEmpty(nDb);

        string gId = (ConfigurationManager.AppSettings["OAuth:GoogleClientId"] ?? "").Trim();
        string gSec = (ConfigurationManager.AppSettings["OAuth:GoogleClientSecret"] ?? "").Trim();
        GoogleConfigurado = !string.IsNullOrEmpty(gId) && !string.IsNullOrEmpty(gSec);

        string mId = (ConfigurationManager.AppSettings["OAuth:MicrosoftClientId"] ?? "").Trim();
        string mSec = (ConfigurationManager.AppSettings["OAuth:MicrosoftClientSecret"] ?? "").Trim();
        MicrosoftConfigurado = !string.IsNullOrEmpty(mId) && !string.IsNullOrEmpty(mSec);

        string oKey = (ConfigurationManager.AppSettings["OpenAI:ApiKey"] ?? "").Trim();
        OpenAiConfigurado = !string.IsNullOrEmpty(oKey) && !oKey.Contains("aqui va");
    }

    private void AsegurarTablaSatje(SqlConnection con)
    {
        using (SqlCommand cmd = new SqlCommand(@"
            IF OBJECT_ID('dbo.LegalConfigSatje', 'U') IS NULL
            BEGIN
                CREATE TABLE dbo.LegalConfigSatje (
                    ConfigId INT PRIMARY KEY,
                    CasilleroNumero NVARCHAR(80) NULL,
                    CorreoNotificaciones NVARCHAR(180) NULL,
                    Activo BIT NOT NULL DEFAULT 0,
                    FechaActualizacion DATETIME NOT NULL DEFAULT GETDATE()
                );
            END", con))
            cmd.ExecuteNonQuery();
    }

    private void CargarConfigSatje()
    {
        try
        {
            using (SqlConnection con = LegalConexion.ObtenerConexion())
            {
                con.Open();
                AsegurarTablaSatje(con);
                using (SqlCommand cmd = new SqlCommand(@"
                    IF COL_LENGTH('dbo.LegalConfigSatje','AccessTokenCifrado') IS NULL ALTER TABLE dbo.LegalConfigSatje ADD AccessTokenCifrado NVARCHAR(MAX) NULL;
                    IF COL_LENGTH('dbo.LegalConfigSatje','ClaveCifradaCorp') IS NULL ALTER TABLE dbo.LegalConfigSatje ADD ClaveCifradaCorp NVARCHAR(MAX) NULL;
                    IF COL_LENGTH('dbo.LegalConfigSatje','SyncAutomatica') IS NULL ALTER TABLE dbo.LegalConfigSatje ADD SyncAutomatica BIT NOT NULL DEFAULT 1;
                    SELECT TOP 1 CasilleroNumero, CorreoNotificaciones, Activo, ISNULL(AccessTokenCifrado,'') AS Tok, ISNULL(ClaveCifradaCorp,'') AS TokCorp FROM dbo.LegalConfigSatje WHERE ConfigId = 1;", con))
                using (SqlDataReader r = cmd.ExecuteReader())
                {
                    if (r.Read())
                    {
                        CfgSatjeCasillero = Convert.ToString(r["CasilleroNumero"] ?? "");
                        CfgSatjeCorreo = Convert.ToString(r["CorreoNotificaciones"] ?? "");
                        string tok = Convert.ToString(r["Tok"] ?? "");
                        string tokCorp = Convert.ToString(r["TokCorp"] ?? "");
                        SatjeConfigurado = (!string.IsNullOrWhiteSpace(tok) || !string.IsNullOrWhiteSpace(tokCorp)) && Convert.ToBoolean(r["Activo"]);
                    }
                }
            }
        }
        catch { }
    }

    private void GuardarConfigSatje()
    {
        var js = new System.Web.Script.Serialization.JavaScriptSerializer();
        Response.Clear();
        Response.ContentType = "application/json; charset=utf-8";
        try
        {
            if (Request.HttpMethod != "POST" || !PuedeAdministrarConfiguracion())
                throw new UnauthorizedAccessException("No autorizado para modificar la configuración de SATJE.");

            string cas = (Request.Form["casillero"] ?? "").Trim();
            string cor = (Request.Form["correo"] ?? "").Trim();
            bool syncAuto = (Request.Form["syncAuto"] ?? "1") == "1";
            if (!string.IsNullOrEmpty(cor) && !cor.Contains("@"))
                throw new InvalidOperationException("Ingresa un correo electrónico válido.");

            bool tieneToken = false;
            using (SqlConnection con = LegalConexion.ObtenerConexion())
            {
                con.Open();
                AsegurarTablaSatje(con);
                using (SqlCommand cmdCol = new SqlCommand(@"
                    IF COL_LENGTH('dbo.LegalConfigSatje','AccessTokenCifrado') IS NULL ALTER TABLE dbo.LegalConfigSatje ADD AccessTokenCifrado NVARCHAR(MAX) NULL;
                    IF COL_LENGTH('dbo.LegalConfigSatje','SyncAutomatica') IS NULL ALTER TABLE dbo.LegalConfigSatje ADD SyncAutomatica BIT NOT NULL DEFAULT 1;", con))
                    cmdCol.ExecuteNonQuery();

                object tokObj = new SqlCommand("SELECT TOP 1 ISNULL(AccessTokenCifrado,'') FROM dbo.LegalConfigSatje WHERE ConfigId = 1", con).ExecuteScalar();
                tieneToken = tokObj != null && tokObj != DBNull.Value && !string.IsNullOrWhiteSpace(Convert.ToString(tokObj));

                string sql = @"
                    IF EXISTS (SELECT 1 FROM dbo.LegalConfigSatje WHERE ConfigId = 1)
                        UPDATE dbo.LegalConfigSatje SET CasilleroNumero=@C, CorreoNotificaciones=@M, SyncAutomatica=@S, Activo=@A, FechaActualizacion=GETDATE() WHERE ConfigId = 1;
                    ELSE
                        INSERT INTO dbo.LegalConfigSatje (ConfigId, CasilleroNumero, CorreoNotificaciones, SyncAutomatica, Activo) VALUES (1, @C, @M, @S, @A);";
                using (SqlCommand cmd = new SqlCommand(sql, con))
                {
                    cmd.Parameters.AddWithValue("@C", string.IsNullOrEmpty(cas) ? (object)DBNull.Value : cas);
                    cmd.Parameters.AddWithValue("@M", string.IsNullOrEmpty(cor) ? (object)DBNull.Value : cor);
                    cmd.Parameters.AddWithValue("@S", syncAuto ? 1 : 0);
                    cmd.Parameters.AddWithValue("@A", tieneToken ? 1 : 0);
                    cmd.ExecuteNonQuery();
                }
                RegistrarAuditoriaCfg(con, "ACTUALIZAR", "SATJE", "Casillero judicial actualizado");
            }
            Response.Write(js.Serialize(new { success = true, configurado = tieneToken }));
        }
        catch (Exception ex)
        {
            Response.Write(js.Serialize(new { success = false, error = ex.Message }));
        }
        Response.End();
    }

    private static void AsegurarTablaClaves(SqlConnection con)
    {
        using (SqlCommand cmd = new SqlCommand(@"
            IF OBJECT_ID('dbo.Legal_ClavesPortales', 'U') IS NULL
            BEGIN
                CREATE TABLE dbo.Legal_ClavesPortales (
                    IdClave INT IDENTITY(1,1) PRIMARY KEY,
                    NombrePagina NVARCHAR(150) NOT NULL,
                    UrlPagina NVARCHAR(500) NULL,
                    Usuario NVARCHAR(180) NOT NULL,
                    ClaveCifrada NVARCHAR(MAX) NOT NULL,
                    CreadoPor NVARCHAR(120) NULL,
                    FechaActualizacion DATETIME NOT NULL DEFAULT GETDATE()
                );
            END;", con))
        {
            cmd.ExecuteNonQuery();
        }
    }

    private static string ProtegerClavePortal(string texto)
    {
        if (string.IsNullOrEmpty(texto)) return "";
        byte[] bytes = Encoding.UTF8.GetBytes(texto);
        byte[] prot = System.Web.Security.MachineKey.Protect(bytes, "Legal.ClavesPortales");
        return HttpServerUtility.UrlTokenEncode(prot);
    }

    private static string DesprotegerClavePortal(string token)
    {
        if (string.IsNullOrWhiteSpace(token)) return "";
        try
        {
            byte[] prot = HttpServerUtility.UrlTokenDecode(token);
            if (prot == null) return "";
            byte[] bytes = System.Web.Security.MachineKey.Unprotect(prot, "Legal.ClavesPortales");
            return bytes != null ? Encoding.UTF8.GetString(bytes) : "";
        }
        catch { return ""; }
    }

    private List<object> ObtenerListaClaves(SqlConnection con)
    {
        var items = new List<object>();
        using (SqlCommand cmd = new SqlCommand(@"
            SELECT IdClave, NombrePagina, ISNULL(UrlPagina,'') AS UrlPagina, Usuario, ClaveCifrada, ISNULL(CreadoPor,'') AS CreadoPor, FechaActualizacion
            FROM dbo.Legal_ClavesPortales
            ORDER BY NombrePagina ASC, IdClave DESC;", con))
        using (SqlDataReader r = cmd.ExecuteReader())
        {
            while (r.Read())
            {
                items.Add(new
                {
                    idClave = Convert.ToInt32(r["IdClave"]),
                    nombrePagina = Convert.ToString(r["NombrePagina"]),
                    urlPagina = Convert.ToString(r["UrlPagina"]),
                    usuario = Convert.ToString(r["Usuario"]),
                    clave = DesprotegerClavePortal(Convert.ToString(r["ClaveCifrada"])),
                    creadoPor = Convert.ToString(r["CreadoPor"]),
                    fechaFmt = Convert.ToDateTime(r["FechaActualizacion"]).ToString("dd/MM/yyyy HH:mm")
                });
            }
        }
        return items;
    }

    private void ListarClavesPortales()
    {
        var js = new System.Web.Script.Serialization.JavaScriptSerializer();
        Response.Clear();
        Response.ContentType = "application/json; charset=utf-8";
        try
        {
            if (!PuedeAdministrarConfiguracion())
                throw new UnauthorizedAccessException("No autorizado para consultar claves.");
            using (SqlConnection con = LegalConexion.ObtenerConexion())
            {
                con.Open();
                AsegurarTablaClaves(con);
                Response.Write(js.Serialize(new { success = true, items = ObtenerListaClaves(con) }));
            }
        }
        catch (Exception ex)
        {
            Response.Write(js.Serialize(new { success = false, error = ex.Message }));
        }
        Response.End();
    }

    private void GuardarClavePortal()
    {
        var js = new System.Web.Script.Serialization.JavaScriptSerializer();
        Response.Clear();
        Response.ContentType = "application/json; charset=utf-8";
        try
        {
            if (Request.HttpMethod != "POST" || !PuedeAdministrarConfiguracion())
                throw new UnauthorizedAccessException("No autorizado para guardar claves.");

            int idClave = 0;
            int.TryParse(Request.Form["idClave"], out idClave);
            string nombre = (Request.Form["nombrePagina"] ?? "").Trim();
            string url = (Request.Form["urlPagina"] ?? "").Trim();
            string usuario = (Request.Form["usuario"] ?? "").Trim();
            string clave = (Request.Form["clave"] ?? "");

            if (string.IsNullOrWhiteSpace(nombre)) throw new InvalidOperationException("El nombre de la página es obligatorio.");
            if (string.IsNullOrWhiteSpace(usuario)) throw new InvalidOperationException("El usuario es obligatorio.");
            if (string.IsNullOrEmpty(clave)) throw new InvalidOperationException("La clave es obligatoria.");

            if (!string.IsNullOrEmpty(url) && !url.StartsWith("http://", StringComparison.OrdinalIgnoreCase) && !url.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
                url = "https://" + url;

            if (nombre.Length > 150) nombre = nombre.Substring(0, 150);
            if (url.Length > 500) url = url.Substring(0, 500);
            if (usuario.Length > 180) usuario = usuario.Substring(0, 180);

            string cifrada = ProtegerClavePortal(clave);
            string usrSes = ObtenerUsuarioSesionCfg();

            using (SqlConnection con = LegalConexion.ObtenerConexion())
            {
                con.Open();
                AsegurarTablaClaves(con);
                if (idClave > 0)
                {
                    using (SqlCommand cmd = new SqlCommand(@"
                        UPDATE dbo.Legal_ClavesPortales
                        SET NombrePagina = @Nom, UrlPagina = @Url, Usuario = @Usr, ClaveCifrada = @Clv, FechaActualizacion = GETDATE()
                        WHERE IdClave = @Id;", con))
                    {
                        cmd.Parameters.AddWithValue("@Nom", nombre);
                        cmd.Parameters.AddWithValue("@Url", string.IsNullOrEmpty(url) ? (object)DBNull.Value : url);
                        cmd.Parameters.AddWithValue("@Usr", usuario);
                        cmd.Parameters.AddWithValue("@Clv", cifrada);
                        cmd.Parameters.AddWithValue("@Id", idClave);
                        cmd.ExecuteNonQuery();
                    }
                    RegistrarAuditoriaCfg(con, "ACTUALIZAR", "CLAVES_PORTALES", "Clave actualizada: " + nombre);
                }
                else
                {
                    using (SqlCommand cmd = new SqlCommand(@"
                        INSERT INTO dbo.Legal_ClavesPortales (NombrePagina, UrlPagina, Usuario, ClaveCifrada, CreadoPor)
                        VALUES (@Nom, @Url, @Usr, @Clv, @Cre);", con))
                    {
                        cmd.Parameters.AddWithValue("@Nom", nombre);
                        cmd.Parameters.AddWithValue("@Url", string.IsNullOrEmpty(url) ? (object)DBNull.Value : url);
                        cmd.Parameters.AddWithValue("@Usr", usuario);
                        cmd.Parameters.AddWithValue("@Clv", cifrada);
                        cmd.Parameters.AddWithValue("@Cre", string.IsNullOrEmpty(usrSes) ? (object)DBNull.Value : usrSes);
                        cmd.ExecuteNonQuery();
                    }
                    RegistrarAuditoriaCfg(con, "CREAR", "CLAVES_PORTALES", "Clave registrada: " + nombre);
                }
                Response.Write(js.Serialize(new { success = true, items = ObtenerListaClaves(con) }));
            }
        }
        catch (Exception ex)
        {
            Response.Write(js.Serialize(new { success = false, error = ex.Message }));
        }
        Response.End();
    }

    private void EliminarClavePortal()
    {
        var js = new System.Web.Script.Serialization.JavaScriptSerializer();
        Response.Clear();
        Response.ContentType = "application/json; charset=utf-8";
        try
        {
            if (Request.HttpMethod != "POST" || !PuedeAdministrarConfiguracion())
                throw new UnauthorizedAccessException("No autorizado para eliminar claves.");

            int idClave = 0;
            int.TryParse(Request.Form["idClave"], out idClave);
            if (idClave <= 0) throw new InvalidOperationException("Registro inválido.");

            using (SqlConnection con = LegalConexion.ObtenerConexion())
            {
                con.Open();
                AsegurarTablaClaves(con);
                using (SqlCommand cmd = new SqlCommand("DELETE FROM dbo.Legal_ClavesPortales WHERE IdClave = @Id;", con))
                {
                    cmd.Parameters.AddWithValue("@Id", idClave);
                    cmd.ExecuteNonQuery();
                }
                RegistrarAuditoriaCfg(con, "ELIMINAR", "CLAVES_PORTALES", "Clave eliminada #" + idClave);
                Response.Write(js.Serialize(new { success = true, items = ObtenerListaClaves(con) }));
            }
        }
        catch (Exception ex)
        {
            Response.Write(js.Serialize(new { success = false, error = ex.Message }));
        }
        Response.End();
    }

    private void CargarIntegracionesVideo()
    {
        try
        {
            using (SqlConnection con = LegalConexion.ObtenerConexion())
            {
                con.Open();
                using (SqlCommand cmd = new SqlCommand("IF OBJECT_ID('dbo.LegalConfigVideo', 'U') IS NOT NULL SELECT TOP 1 ZoomAccountId, ZoomClientId, ZoomClientSecret, TeamsTenantId, TeamsClientId, TeamsClientSecret FROM dbo.LegalConfigVideo WHERE ConfigId = 1", con))
                using (SqlDataReader r = cmd.ExecuteReader())
                {
                    if (r.Read())
                    {
                        ZoomConfigurado = !string.IsNullOrWhiteSpace(Convert.ToString(r["ZoomAccountId"] ?? "")) &&
                                          !string.IsNullOrWhiteSpace(Convert.ToString(r["ZoomClientId"] ?? "")) &&
                                          !string.IsNullOrWhiteSpace(Convert.ToString(r["ZoomClientSecret"] ?? ""));
                        TeamsConfigurado = !string.IsNullOrWhiteSpace(Convert.ToString(r["TeamsTenantId"] ?? "")) &&
                                           !string.IsNullOrWhiteSpace(Convert.ToString(r["TeamsClientId"] ?? "")) &&
                                           !string.IsNullOrWhiteSpace(Convert.ToString(r["TeamsClientSecret"] ?? ""));
                    }
                }
            }
        }
        catch { }
    }

    private void CargarResponsables()
    {
        var sb = new StringBuilder();
        var activosList = new System.Collections.Generic.List<object>();
        try
        {
            using (SqlConnection con = LegalConexion.ObtenerConexion())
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
            using (SqlConnection con = LegalConexion.ObtenerConexion())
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
    <script src="LegalSwalFix.js?v=20261211-capa"></script>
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
        .cfg-topbar-left { display: flex; align-items: center; gap: 14px; min-width: 0; }
        .cfg-gear-circle {
            width: 46px; height: 46px; border-radius: 9999px;
            background: #E8F2FF; color: #1769C2;
            display: flex; align-items: center; justify-content: center; flex-shrink: 0;
        }
        .cfg-topbar h1 { margin: 0; font-size: 22px; font-weight: 800; color: #0B315B; letter-spacing: -.02em; line-height: 1.2; }
        .cfg-topbar p { margin: 3px 0 0; font-size: 13.5px; color: #718096; line-height: 1.35; }

        .cfg-search-wrap {
            display: flex; align-items: center; gap: 8px;
            width: 280px; max-width: 100%; height: 40px; padding: 0 12px;
            border: 1px solid #E2E8F0; border-radius: 10px;
            background: #FFFFFF; box-shadow: 0 2px 6px rgba(11, 49, 91, .03);
            transition: border-color .15s;
        }
        .cfg-search-wrap:focus-within { border-color: #1769C2; }
        .cfg-search-ico {
            color: #718096; pointer-events: none;
            display: inline-flex; align-items: center; justify-content: center; flex-shrink: 0;
        }
        .app-content .cfg-search-wrap .cfg-search-inp,
        .app-content .cfg-search-wrap .cfg-search-inp:hover,
        .app-content .cfg-search-wrap .cfg-search-inp:focus {
            flex: 1 1 auto !important; min-width: 0 !important; width: 100% !important;
            height: 100% !important; min-height: 0 !important;
            padding: 0 !important; border: none !important; border-radius: 0 !important;
            background: transparent !important; background-image: none !important;
            color: var(--legal-ink, #0B315B) !important; font-size: 13px !important; font-weight: 500 !important;
            box-shadow: none !important; margin: 0 !important; outline: none !important;
        }
        @media (max-width: 720px) { .cfg-search-wrap { width: 100%; } }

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
        .cfg-banner-copy h2 { margin: 0 0 6px; font-size: 21px; font-weight: 800; color: #FFFFFF !important; letter-spacing: -.015em; }
        .cfg-banner-copy p { margin: 0 0 16px; font-size: 13.5px; color: rgba(255, 255, 255, .9) !important; line-height: 1.45; max-width: 440px; }
        .cfg-btn-white {
            display: inline-flex; align-items: center; gap: 8px;
            background: #FFFFFF; color: #0B315B;
            padding: 9px 18px; border-radius: 9999px;
            font-size: 13px; font-weight: 700; cursor: pointer; user-select: none;
            box-shadow: 0 4px 12px rgba(0, 0, 0, .12); transition: transform .12s;
        }
        .cfg-btn-white:hover { transform: translateY(-1px); }

        /* TARJETAS Y CONEXIONES (DISEÑO CORPORATIVO EN TARJETAS AGRUPADAS) */
        .cfg-banner-compact {
            background: linear-gradient(135deg, #0D3566 0%, #144A86 100%);
            border-radius: 14px;
            padding: 18px 22px;
            color: #FFFFFF;
            display: flex;
            align-items: center;
            gap: 16px;
            margin-bottom: 20px;
            box-shadow: 0 8px 20px rgba(11, 49, 91, .14);
        }
        .cfg-banner-ico {
            width: 44px; height: 44px; border-radius: 11px;
            background: rgba(255, 255, 255, .14);
            border: 1px solid rgba(255, 255, 255, .18);
            display: flex; align-items: center; justify-content: center; flex-shrink: 0;
        }
        .cfg-banner-compact h2 { margin: 0 0 3px; font-size: 18px; font-weight: 800; color: #FFFFFF !important; letter-spacing: -.015em; }
        .cfg-banner-compact p { margin: 0; font-size: 13px; color: rgba(255, 255, 255, .9) !important; }
        .cfg-cat-title { margin: 18px 0 10px; font-size: 14px; font-weight: 800; color: #0B315B; letter-spacing: -.01em; }
        .cfg-cat-title:first-of-type { margin-top: 0; }
        .cfg-app-card {
            background: #FFFFFF;
            border: 1px solid #E2E8F0;
            border-radius: 14px;
            padding: 16px 18px;
            box-shadow: 0 2px 10px rgba(11, 49, 91, .035);
            display: flex;
            flex-direction: column;
            justify-content: space-between;
            gap: 12px;
            transition: border-color .15s, box-shadow .15s;
        }
        .cfg-app-card:hover { border-color: #CBD5E1; box-shadow: 0 4px 14px rgba(11, 49, 91, .06); }
        .cfg-app-card-top { display: flex; align-items: center; gap: 12px; }
        .cfg-app-card-ico {
            width: 36px; height: 36px; border-radius: 10px;
            background: #F1F5F9; border: 1px solid #E2E8F0;
            display: flex; align-items: center; justify-content: center; flex-shrink: 0;
        }
        .cfg-app-card-ico--blue { background: #EFF6FF; border-color: #DBEAFE; color: #1769C2; }
        .cfg-app-card-title { font-size: 14px; font-weight: 700; color: #0B315B; margin: 0; }
        .cfg-app-card-desc { font-size: 12.5px; color: #64748B; margin: 0; line-height: 1.4; }
        .cfg-app-card-foot {
            display: flex; align-items: center; justify-content: space-between; gap: 10px;
            padding-top: 10px; border-top: 1px solid #F1F5F9;
        }
        .cfg-app-card-foot--stack { flex-direction: column; align-items: stretch; gap: 8px; }
        .cfg-app-status { font-size: 12px; font-weight: 600; color: #64748B; }
        .cfg-app-status--ok { color: #15803D; }
        .cfg-app-status--warn { color: #B45309; }
        .cfg-btn-card {
            display: inline-flex; align-items: center; justify-content: center;
            height: 32px; padding: 0 14px; border-radius: 8px;
            border: 1px solid #E2E8F0; background: #FFFFFF; color: #1769C2;
            font-size: 12.5px; font-weight: 600; cursor: pointer; user-select: none;
            transition: all .15s; text-decoration: none;
        }
        .cfg-btn-card:hover { border-color: #1769C2; background: #E8F2FF; color: #0B315B; }
        .cfg-btn-link {
            font-size: 12.5px; font-weight: 600; color: #1769C2; cursor: pointer; user-select: none;
        }
        .cfg-btn-link:hover { color: #0B315B; text-decoration: underline; }
        .cfg-themis-users {
            background: #FFFFFF; border: 1px solid #E2E8F0; border-radius: 14px;
            padding: 16px 18px; margin-top: 12px; box-shadow: 0 2px 10px rgba(11, 49, 91, .035);
        }
        .cfg-themis-users-head {
            display: flex; align-items: center; justify-content: space-between; gap: 12px; flex-wrap: wrap;
            margin-bottom: 12px;
        }
        .cfg-themis-users-head h4 { margin: 0; font-size: 13.5px; font-weight: 700; color: #0B315B; }
        .cfg-themis-users-head p { margin: 2px 0 0; font-size: 12px; color: #64748B; }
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
        .app-content #formClavePortalBox input[type="text"].resp-input,
        .app-content #formClavePortalBox input[type="password"].resp-input,
        #formClavePortalBox input.resp-input {
            background: #FFFFFF !important;
            border: 1px solid #CBD5E1 !important;
            border-left-width: 1px !important;
            border-radius: 9px !important;
            box-shadow: none !important;
            -webkit-box-shadow: none !important;
            height: 38px !important;
            padding: 0 12px !important;
        }
        .app-content #formClavePortalBox input.resp-input:focus {
            border-color: var(--legal-accent, #1769C2) !important;
            box-shadow: none !important;
        }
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
                <div class="cfg-nav-item" data-sec="claves" onclick="cambiarSeccionCfg('claves', this)">
                    <span class="cfg-nav-ico"><svg width="18" height="18" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round"><path d="m21 2-2 2m-7.61 7.61a5.5 5.5 0 1 1-7.778 7.778 5.5 5.5 0 0 1 7.777-7.777zm0 0L15.5 7.5m0 0 3 3L22 7l-3-3m-3.5 3.5L19 4"/></svg></span>
                    <div><div class="cfg-nav-title">Claves</div><div class="cfg-nav-sub">Accesos a portales</div></div>
                </div>
            </aside>

            <main>
                <!-- SECCION: INTEGRACIONES (PRINCIPAL) -->
                <section id="pane-integraciones" class="cfg-pane active">
                    <div class="cfg-banner-compact">
                        <div class="cfg-banner-ico" aria-hidden="true">
                            <svg width="22" height="22" viewBox="0 0 24 24" fill="none" stroke="#FFFFFF" stroke-width="2" stroke-linecap="round" stroke-linejoin="round"><rect x="3" y="3" width="7" height="7" rx="1.5"/><rect x="14" y="3" width="7" height="7" rx="1.5"/><rect x="3" y="14" width="7" height="7" rx="1.5"/><path d="M14 17.5h7M17.5 14v7"/></svg>
                        </div>
                        <div>
                            <h2>Integraciones y servicios</h2>
                            <p>Gestiona las herramientas institucionales del equipo jurídico.</p>
                        </div>
                    </div>

                    <h3 class="cfg-cat-title">Comunicaciones y seguimiento judicial</h3>
                    <div class="cfg-grid-2">
                        <div class="cfg-app-card" data-search="correo de la firma institucional smtp alertas recordatorios">
                            <div class="cfg-app-card-top">
                                <div class="cfg-app-card-ico cfg-app-card-ico--blue">
                                    <svg width="18" height="18" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round"><rect x="2" y="4" width="20" height="16" rx="2"/><path d="m22 7-8.97 5.7a1.94 1.94 0 0 1-2.06 0L2 7"/></svg>
                                </div>
                                <div class="cfg-app-card-title">Correo de la firma</div>
                            </div>
                            <p class="cfg-app-card-desc">Alertas y recordatorios automáticos.</p>
                            <div class="cfg-app-card-foot cfg-app-card-foot--stack">
                                <span id="lblSmtpEstado" class="cfg-app-status">Verificando...</span>
                                <span role="button" tabindex="0" class="cfg-btn-card" onclick="abrirModalSmtp()">Administrar</span>
                            </div>
                        </div>

                        <div class="cfg-app-card" data-search="casillero judicial satje notificaciones">
                            <div class="cfg-app-card-top">
                                <div class="cfg-app-card-ico cfg-app-card-ico--blue">
                                    <svg width="18" height="18" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round"><path d="M3 21h18"/><path d="M5 21V10"/><path d="M19 21V10"/><path d="M9 21V10"/><path d="M15 21V10"/><path d="M2 10l10-7 10 7"/></svg>
                                </div>
                                <div class="cfg-app-card-title">Casillero judicial</div>
                            </div>
                            <p class="cfg-app-card-desc">Notificaciones judiciales SATJE.</p>
                            <div class="cfg-app-card-foot cfg-app-card-foot--stack">
                                <span id="lblSatjeEstado" class="cfg-app-status <%= SatjeConfigurado ? "cfg-app-status--ok" : "cfg-app-status--warn" %>"><%= SatjeConfigurado ? "Configurado" : "Pendiente de integración" %></span>
                                <span role="button" tabindex="0" class="cfg-btn-card" onclick="abrirModalSatje()">Administrar</span>
                            </div>
                        </div>
                    </div>

                    <h3 class="cfg-cat-title">Aplicaciones corporativas</h3>
                    <div class="cfg-grid-2">
                        <div class="cfg-app-card" data-search="google workspace gmail calendar">
                            <div class="cfg-app-card-top">
                                <div class="cfg-app-card-ico">
                                    <svg width="18" height="18" viewBox="0 0 24 24"><path fill="#EA4335" d="M12 10.2v3.9h5.5c-.24 1.25-.96 2.31-2.04 3.02l3.3 2.56c1.92-1.77 3.03-4.38 3.03-7.48 0-.72-.06-1.41-.19-2.08H12z"/><path fill="#4285F4" d="M21.8 12.2c0-.72-.06-1.41-.19-2.08H12v3.9h5.5c-.24 1.25-.96 2.31-2.04 3.02l3.3 2.56c1.92-1.77 3.04-4.3 3.04-7.4z"/><path fill="#FBBC05" d="M5.27 14.29A5.99 5.99 0 0 1 4.95 12c0-.8.14-1.57.32-2.29L1.97 7.15A9.97 9.97 0 0 0 1 12c0 1.61.39 3.14 1.07 4.49l3.2-2.2z"/><path fill="#34A853" d="M12 22c2.7 0 4.96-.9 6.62-2.42l-3.3-2.56c-.9.6-2.04.96-3.32.96-2.55 0-4.71-1.72-5.48-4.04l-3.25 2.51C4.92 19.69 8.21 22 12 22z"/></svg>
                                </div>
                                <div class="cfg-app-card-title">Google Workspace</div>
                            </div>
                            <p class="cfg-app-card-desc">Gmail y Google Calendar.</p>
                            <div class="cfg-app-card-foot">
                                <span id="lblGoogleCorpEstado" class="cfg-app-status <%= GoogleConfigurado ? "cfg-app-status--ok" : "" %>"><%= GoogleConfigurado ? "Disponible" : "Sin configurar" %></span>
                            </div>
                        </div>


                        <div class="cfg-app-card" data-search="notion documentacion bases de datos espacios" onclick="abrirModalNotion()" style="cursor:pointer;">
                            <div class="cfg-app-card-top">
                                <div class="cfg-app-card-ico">
                                    <svg width="18" height="18" viewBox="0 0 24 24" fill="none"><rect x="3" y="3" width="18" height="18" rx="3" stroke="#0B315B" stroke-width="2"/><path d="M8 17V7l8 10V7" stroke="#0B315B" stroke-width="2" stroke-linecap="round" stroke-linejoin="round"/></svg>
                                </div>
                                <div class="cfg-app-card-title">Notion</div>
                            </div>
                            <p class="cfg-app-card-desc">Conecta tu propio espacio de trabajo y tablas.</p>
                            <div class="cfg-app-card-foot">
                                <span id="lblNotionEstado" class="cfg-app-status <%= NotionConfigurado ? "cfg-app-status--ok" : "" %>"><%= NotionConfigurado ? "Disponible" : "Sin configurar" %></span>
                            </div>
                        </div>

                        <div class="cfg-app-card" data-search="zoom reuniones virtuales video">
                            <div class="cfg-app-card-top">
                                <div class="cfg-app-card-ico cfg-app-card-ico--blue">
                                    <svg width="18" height="18" viewBox="0 0 24 24" fill="none" stroke="#2D8CFF" stroke-width="2" stroke-linecap="round" stroke-linejoin="round"><polygon points="23 7 16 12 23 17 23 7"/><rect x="1" y="5" width="15" height="14" rx="2" ry="2"/></svg>
                                </div>
                                <div class="cfg-app-card-title">Zoom</div>
                            </div>
                            <p class="cfg-app-card-desc">Reuniones virtuales.</p>
                            <div class="cfg-app-card-foot">
                                <span id="badgeZoomConn" class="cfg-app-status <%= ZoomConfigurado ? "cfg-app-status--ok" : "" %>"><%= ZoomConfigurado ? "Conectado" : "Sin configurar" %></span>
                            </div>
                        </div>
                    </div>

                    <h3 class="cfg-cat-title">Inteligencia artificial · Themis</h3>
                    <div class="cfg-grid-2">
                        <div class="cfg-app-card" data-search="openai chatgpt themis ia">
                            <div class="cfg-app-card-top">
                                <div class="cfg-app-card-ico">
                                    <svg width="18" height="18" viewBox="0 0 24 24" fill="none" stroke="#0B315B" stroke-width="2" stroke-linecap="round" stroke-linejoin="round"><path d="M12 2a4 4 0 0 1 4 4v2h2a4 4 0 0 1 0 8h-2v2a4 4 0 0 1-8 0v-2H6a4 4 0 0 1 0-8h2V6a4 4 0 0 1 4-4z"/></svg>
                                </div>
                                <div class="cfg-app-card-title">OpenAI</div>
                            </div>
                            <p class="cfg-app-card-desc">Análisis y redacción jurídica.</p>
                            <div class="cfg-app-card-foot">
                                <span class="cfg-app-status <%= OpenAiConfigurado ? "cfg-app-status--ok" : "" %>"><%= OpenAiConfigurado ? "Conectado" : "Sin configurar" %></span>
                            </div>
                        </div>

                        <div class="cfg-app-card" data-search="claude anthropic themis ia" style="display:none;">
                            <div class="cfg-app-card-top">
                                <div class="cfg-app-card-ico" style="background:#FFF7ED;border-color:#FED7AA;">
                                    <svg width="18" height="18" viewBox="0 0 24 24" fill="none" stroke="#C2410C" stroke-width="2" stroke-linecap="round" stroke-linejoin="round"><path d="M12 3v18M5.6 5.6l12.8 12.8M3 12h18M5.6 18.4 18.4 5.6"/></svg>
                                </div>
                                <div class="cfg-app-card-title">Claude</div>
                            </div>
                            <p class="cfg-app-card-desc">Asistencia jurídica autorizada.</p>
                            <div class="cfg-app-card-foot">
                                <span class="cfg-app-status">No disponible</span>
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
                            <div class="cfg-grid-2 legal-theme-meta">
                                <div>
                                    <span>Espacio de trabajo</span>
                                    <strong>Números - Asesoría Legal y Tributaria</strong>
                                </div>
                                <div>
                                    <span>Zona horaria operativa</span>
                                    <strong>America/Guayaquil (UTC-05:00)</strong>
                                </div>
                            </div>
                        </div>
                    </div>

                    <div class="cfg-card legal-theme-card">
                        <div class="cfg-card-head">
                            <div>
                                <h2 id="legalThemesTitle">Temas</h2>
                                <p>Elige una paleta para cambiar los colores de Legal al instante.</p>
                            </div>
                        </div>
                        <div class="legal-theme-options rfdPreventDecorate" role="radiogroup" aria-labelledby="legalThemesTitle">
                            <label class="legal-theme-option" data-palette="atlantico">
                                <input type="radio" name="legalPalette" value="atlantico" checked />
                                <span>Azul Atlántico</span>
                                <span class="legal-theme-active" aria-hidden="true">Activo</span>
                                <span class="legal-theme-swatches" aria-hidden="true"><span></span><span></span><span></span><span></span></span>
                            </label>
                            <label class="legal-theme-option" data-palette="bosque">
                                <input type="radio" name="legalPalette" value="bosque" />
                                <span>Verde Bosque</span>
                                <span class="legal-theme-active" aria-hidden="true">Activo</span>
                                <span class="legal-theme-swatches" aria-hidden="true"><span></span><span></span><span></span><span></span></span>
                            </label>
                            <label class="legal-theme-option" data-palette="lavanda">
                                <input type="radio" name="legalPalette" value="lavanda" />
                                <span>Lavanda</span>
                                <span class="legal-theme-active" aria-hidden="true">Activo</span>
                                <span class="legal-theme-swatches" aria-hidden="true"><span></span><span></span><span></span><span></span></span>
                            </label>
                            <label class="legal-theme-option" data-palette="terracota">
                                <input type="radio" name="legalPalette" value="terracota" />
                                <span>Terracota</span>
                                <span class="legal-theme-active" aria-hidden="true">Activo</span>
                                <span class="legal-theme-swatches" aria-hidden="true"><span></span><span></span><span></span><span></span></span>
                            </label>
                            <label class="legal-theme-option" data-palette="arena">
                                <input type="radio" name="legalPalette" value="arena" />
                                <span>Arena Dorada</span>
                                <span class="legal-theme-active" aria-hidden="true">Activo</span>
                                <span class="legal-theme-swatches" aria-hidden="true"><span></span><span></span><span></span><span></span></span>
                            </label>
                            <label class="legal-theme-option" data-palette="petroleo">
                                <input type="radio" name="legalPalette" value="petroleo" />
                                <span>Petróleo</span>
                                <span class="legal-theme-active" aria-hidden="true">Activo</span>
                                <span class="legal-theme-swatches" aria-hidden="true"><span></span><span></span><span></span><span></span></span>
                            </label>
                            <label class="legal-theme-option" data-palette="ciruela">
                                <input type="radio" name="legalPalette" value="ciruela" />
                                <span>Ciruela Nocturna</span>
                                <span class="legal-theme-active" aria-hidden="true">Activo</span>
                                <span class="legal-theme-swatches" aria-hidden="true"><span></span><span></span><span></span><span></span></span>
                            </label>
                            <label class="legal-theme-option" data-palette="grafito">
                                <input type="radio" name="legalPalette" value="grafito" />
                                <span>Grafito</span>
                                <span class="legal-theme-active" aria-hidden="true">Activo</span>
                                <span class="legal-theme-swatches" aria-hidden="true"><span></span><span></span><span></span><span></span></span>
                            </label>
                        </div>
                    </div>

                    <div class="cfg-card" style="margin-top:16px;">
                        <div class="cfg-card-head">
                            <h2>Respaldo y recuperación de información</h2>
                        </div>
                        <div class="cfg-conn-row">
                            <div class="cfg-conn-left">
                                <div class="cfg-app-ico"><svg width="20" height="20" viewBox="0 0 24 24" fill="none" stroke="#1769C2" stroke-width="2" stroke-linecap="round" stroke-linejoin="round"><path d="M21 15v4a2 2 0 0 1-2 2H5a2 2 0 0 1-2-2v-4"/><polyline points="7 10 12 15 17 10"/><line x1="12" y1="15" x2="12" y2="3"/></svg></div>
                                <div>
                                    <div class="cfg-conn-name">Copia de seguridad integral del Área Legal</div>
                                    <div class="cfg-conn-desc">Descarga un paquete .ZIP con el respaldo estructurado de expedientes, contratos, tareas, sociedades, matriz de obligaciones, biblioteca y calendario.</div>
                                </div>
                            </div>
                            <div class="cfg-conn-right">
                                <span role="button" tabindex="0" class="cfg-btn-pri" onclick="window.location.href='TransversalOperacion.ashx?op=respaldo_legal';">Descargar respaldo (.ZIP)</span>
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

                <!-- SECCION: CLAVES DE PORTALES -->
                <section id="pane-claves" class="cfg-pane">
                    <div class="cfg-card">
                        <div class="cfg-card-head" style="flex-wrap:wrap;gap:10px;">
                            <div>
                                <h2>Claves de portales y páginas</h2>
                                <p style="margin:2px 0 0;font-size:12.5px;color:#64748B;">Guarda de forma cifrada el usuario y contraseña de tus portales externos.</p>
                            </div>
                            <span role="button" tabindex="0" class="cfg-btn-pri" onclick="abrirFormClavePortal(0)">+ Nueva clave</span>
                        </div>

                        <div id="formClavePortalBox" style="display:none;background:#F8FAFC;border:1px solid #CBD5E1;border-radius:12px;padding:14px 16px;margin:12px 20px;">
                            <div style="display:flex;justify-content:space-between;align-items:center;margin-bottom:10px;">
                                <strong id="lblFormClaveTit" style="font-size:13.5px;color:#0F172A;">Nueva clave de portal</strong>
                                <span role="button" tabindex="0" onclick="cerrarFormClavePortal()" style="cursor:pointer;font-size:13px;color:#64748B;font-weight:700;">✕</span>
                            </div>
                            <input type="hidden" id="hdClavePortalId" value="0" />
                            <div style="display:grid;grid-template-columns:repeat(auto-fit,minmax(210px,1fr));gap:10px;">
                                <div>
                                    <label class="aud-lbl" for="txtClaveNombre">Nombre de la página *</label>
                                    <input type="text" id="txtClaveNombre" class="resp-input" maxlength="150" placeholder="Ej. Portal SRI / Supercias" />
                                </div>
                                <div>
                                    <label class="aud-lbl" for="txtClaveUrl">URL</label>
                                    <input type="text" id="txtClaveUrl" class="resp-input" maxlength="500" placeholder="https://..." />
                                </div>
                                <div>
                                    <label class="aud-lbl" for="txtClaveUsuario">Usuario *</label>
                                    <input type="text" id="txtClaveUsuario" class="resp-input" maxlength="180" autocomplete="off" placeholder="Usuario o RUC" />
                                </div>
                                <div>
                                    <label class="aud-lbl" for="txtClavePass">Clave *</label>
                                    <div style="display:flex;gap:6px;align-items:center;">
                                        <input type="password" id="txtClavePass" class="resp-input" style="flex:1;min-width:0;width:auto !important;" autocomplete="new-password" placeholder="Contraseña" />
                                        <span role="button" tabindex="0" class="cfg-btn-outline" style="min-width:auto;height:38px;padding:0 12px;" onclick="toggleInputClaveForm()" title="Mostrar / ocultar clave">👁</span>
                                    </div>
                                </div>
                            </div>
                            <div style="display:flex;justify-content:flex-end;gap:8px;margin-top:12px;">
                                <span role="button" tabindex="0" class="cfg-btn-outline" onclick="cerrarFormClavePortal()">Cancelar</span>
                                <span role="button" tabindex="0" id="btnGuardarClavePortal" class="cfg-btn-pri" onclick="guardarClavePortal()">Guardar clave</span>
                            </div>
                        </div>

                        <div style="padding:12px 20px;">
                            <div class="cfg-search-wrap" style="width:100%;max-width:340px;">
                                <span class="cfg-search-ico">
                                    <svg width="15" height="15" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2.2" stroke-linecap="round" stroke-linejoin="round"><circle cx="11" cy="11" r="8"/><line x1="21" y1="21" x2="16.65" y2="16.65"/></svg>
                                </span>
                                <input type="search" id="txtBuscarClavePortal" class="cfg-search-inp" placeholder="Buscar por página, URL o usuario..." oninput="renderTablaClavesPortales()" />
                            </div>
                        </div>

                        <div style="overflow-x:auto;">
                            <table class="resp-table">
                                <thead>
                                    <tr>
                                        <th>Página</th>
                                        <th>URL</th>
                                        <th>Usuario</th>
                                        <th>Clave</th>
                                        <th style="text-align:right;">Acciones</th>
                                    </tr>
                                </thead>
                                <tbody id="tbodyClavesPortales">
                                    <tr><td colspan="5" style="text-align:center;color:#64748B;padding:18px;">Cargando claves...</td></tr>
                                </tbody>
                            </table>
                        </div>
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

    <!-- MODAL NOTION POR USUARIO (OAUTH) -->
    <div id="modalNotionCfg" class="resp-modal-backdrop" onclick="if(event.target===this)cerrarModalNotion();">
        <div class="resp-modal" style="max-width:490px;">
            <h3>Mi cuenta de Notion</h3>
            <p style="font-size:12.5px;color:#64748B;margin:-6px 0 14px;">Conecta tu propio espacio de Notion con tu cuenta oficial para sincronizar tus tareas y reuniones de forma independiente.</p>
            <div id="notionEstadoBox" style="padding:12px 14px;border-radius:10px;background:#F8FAFC;border:1px solid #E2E8F0;margin-bottom:14px;font-size:13px;color:#1E293B;">
                Verificando estado...
            </div>
            <div style="display:flex;gap:10px;flex-wrap:wrap;margin-bottom:14px;">
                <span role="button" tabindex="0" id="btnConectarNotion" class="cfg-btn-pri" onclick="conectarNotionOAuth()">Conectar con Notion</span>
                <span role="button" tabindex="0" id="btnDesconectarNotion" class="btn-cancel-legal" style="display:none;color:#DC2626;border-color:#FCA5A5;" onclick="desconectarNotion()">Desconectar</span>
            </div>
            <div id="notionBasesPanel" style="display:none;">
                <div class="resp-field">
                    <label for="selNotionDbTareas">Tabla de Tareas / Asuntos</label>
                    <select id="selNotionDbTareas" class="cfg-input" style="width:100%;"></select>
                </div>
                <div class="resp-field">
                    <label for="selNotionDbReuniones">Tabla de Reuniones / Calendario</label>
                    <select id="selNotionDbReuniones" class="cfg-input" style="width:100%;"></select>
                </div>
                <div class="resp-modal-actions" style="margin-top:12px;">
                    <span role="button" tabindex="0" class="btn-cancel-legal" onclick="cerrarModalNotion()">Cerrar</span>
                    <span role="button" tabindex="0" class="cfg-btn-pri" onclick="guardarBasesNotion()">Guardar tablas</span>
                </div>
            </div>
            <div id="notionSoloCerrar" class="resp-modal-actions" style="margin-top:8px;">
                <span role="button" tabindex="0" class="btn-cancel-legal" onclick="cerrarModalNotion()">Cerrar</span>
            </div>
        </div>
    </div>

    <!-- MODAL CORREO DE LA FIRMA (OAUTH) -->
    <div id="modalSmtpCfg" class="resp-modal-backdrop" onclick="if(event.target===this)cerrarModalSmtp();">
        <div class="resp-modal" style="max-width:480px;">
            <h3>Correo de la firma</h3>
            <p style="font-size:12.5px;color:#64748B;margin:-6px 0 14px;">Autoriza la cuenta de la firma para enviar alertas y recordatorios automáticos del área legal.</p>
            <div class="resp-field">
                <label for="mSmtpNombre">Nombre visible del remitente</label>
                <input id="mSmtpNombre" class="resp-input" placeholder="Números - Asesoría Legal y Tributaria" />
            </div>
            <div style="background:#F8FAFC;border:1px solid #E2E8F0;border-radius:12px;padding:12px 14px;">
                <div style="display:flex;justify-content:space-between;align-items:center;gap:8px;flex-wrap:wrap;margin-bottom:8px;">
                    <strong style="font-size:12.5px;color:#0B315B;">Cuenta conectada</strong>
                    <span id="correoOAuthBadge" class="cfg-badge cfg-badge--muted">Verificando...</span>
                </div>
                <div id="correoOAuthDetalle" style="font-size:12px;color:#64748B;margin-bottom:10px;">Vincula el correo corporativo para enviar desde los expedientes.</div>
                <div style="display:flex;gap:8px;flex-wrap:wrap;">
                    <span role="button" tabindex="0" class="cfg-btn-outline" onclick="conectarCorreoCorpInst()">Correo corporativo</span>
                    <span id="btnProbarCorreoInst" role="button" tabindex="0" class="cfg-btn-outline" style="display:none;" onclick="probarCorreoInst()">Probar conexión</span>
                    <span id="btnDesvincularCorreoInst" role="button" tabindex="0" class="cfg-btn-outline" style="display:none;color:#DC2626;border-color:#FECACA;" onclick="desvincularCorreoInst()">Desvincular</span>
                </div>
                <div id="boxInstCorpForm" style="display:none;margin-top:12px;padding-top:12px;border-top:1px solid #E2E8F0;">
                    <div class="resp-field" style="margin-bottom:8px;">
                        <label for="instCorpEmail">Correo corporativo</label>
                        <input id="instCorpEmail" name="inst_corp_email_nc" type="email" class="resp-input" autocomplete="off" placeholder="notificaciones@numerosasesores.com" />
                    </div>
                    <div class="resp-field" style="margin-bottom:10px;">
                        <label for="instCorpPass">Contraseña</label>
                        <input id="instCorpPass" name="inst_corp_pass_nc" type="password" class="resp-input" autocomplete="new-password" placeholder="Contraseña del correo" />
                    </div>
                    <div style="display:flex;gap:8px;justify-content:flex-end;">
                        <span role="button" tabindex="0" class="btn-cancel-legal" onclick="ocultarCorreoCorpInst()">Cancelar</span>
                        <span role="button" tabindex="0" class="cfg-btn-pri" onclick="enviarCorreoCorpInst()">Validar y conectar</span>
                    </div>
                </div>
            </div>
            <div class="resp-modal-actions">
                <span role="button" tabindex="0" class="btn-cancel-legal" onclick="cerrarModalSmtp()">Cerrar</span>
                <span role="button" tabindex="0" class="cfg-btn-pri" onclick="guardarSmtpConfig(true)">Guardar nombre</span>
            </div>
        </div>
    </div>

    <!-- MODAL CASILLERO JUDICIAL SATJE -->
    <div id="modalSatjeCfg" class="resp-modal-backdrop" onclick="if(event.target===this)cerrarModalSatje();">
        <div class="resp-modal" style="max-width:520px;">
            <h3>Casillero judicial (SATJE)</h3>
            <p style="font-size:12.5px;color:#64748B;margin:-6px 0 14px;">Autoriza el buzón institucional donde llegan los avisos SATJE. Esta conexión es independiente de tus cuentas personales.</p>
            <div class="cfg-grid-2">
                <div class="resp-field">
                    <label for="cfgSatjeCasillero">Número de casillero judicial</label>
                    <input type="text" id="cfgSatjeCasillero" class="resp-input" value="<%= HttpUtility.HtmlAttributeEncode(CfgSatjeCasillero) %>" placeholder="Ej. 1700123456" />
                </div>
                <div class="resp-field">
                    <label for="cfgSatjeCorreo">Correo receptor de avisos</label>
                    <input type="email" id="cfgSatjeCorreo" class="resp-input" value="<%= HttpUtility.HtmlAttributeEncode(CfgSatjeCorreo) %>" placeholder="casillero@firma.com" />
                </div>
            </div>
            <label style="display:flex;align-items:center;gap:8px;font-size:12.5px;color:#334155;font-weight:600;margin-bottom:14px;cursor:pointer;">
                <input type="checkbox" id="chkSatjeSyncAuto" checked="checked" />
                <span>Sincronización periódica automática cada 15 minutos</span>
            </label>

            <div style="background:#F8FAFC;border:1px solid #E2E8F0;border-radius:12px;padding:12px 14px;">
                <div style="display:flex;justify-content:space-between;align-items:center;gap:8px;flex-wrap:wrap;margin-bottom:10px;">
                    <strong style="font-size:12.5px;color:#0B315B;">Autorización del buzón institucional</strong>
                    <span id="satjeOAuthBadge" class="cfg-badge cfg-badge--muted">Verificando...</span>
                </div>
                <div id="satjeOAuthDetalle" style="font-size:12px;color:#64748B;margin-bottom:10px;">Conecta el buzón corporativo en modo solo lectura para detectar notificaciones SATJE.</div>
                <div style="display:flex;gap:8px;flex-wrap:wrap;">
                    <span role="button" tabindex="0" class="cfg-btn-outline" onclick="iniciarOAuthSatje('GOOGLE')">Conectar Google</span>
                    <span role="button" tabindex="0" class="cfg-btn-outline" onclick="conectarCorreoCorpSatje()">Correo corporativo</span>
                    <span id="btnProbarSatje" role="button" tabindex="0" class="cfg-btn-outline" style="display:none;" onclick="probarConexionSatje()">Probar conexión</span>
                    <span id="btnSyncSatje" role="button" tabindex="0" class="cfg-btn-outline" style="display:none;" onclick="sincronizarSatjeAhora()">Sincronizar</span>
                    <span id="btnDesvincularSatje" role="button" tabindex="0" class="cfg-btn-outline" style="display:none;color:#DC2626;border-color:#FECACA;" onclick="desvincularSatje()">Desvincular</span>
                </div>
                <div id="boxSatjeCorpForm" style="display:none;margin-top:12px;padding-top:12px;border-top:1px solid #E2E8F0;">
                    <div class="resp-field" style="margin-bottom:8px;">
                        <label for="satjeCorpEmail">Correo corporativo receptor</label>
                        <input id="satjeCorpEmail" name="satje_corp_email_nc" type="email" class="resp-input" autocomplete="off" placeholder="casillero@numerosasesores.com" />
                    </div>
                    <div class="resp-field" style="margin-bottom:10px;">
                        <label for="satjeCorpPass">Contraseña</label>
                        <input id="satjeCorpPass" name="satje_corp_pass_nc" type="password" class="resp-input" autocomplete="new-password" placeholder="Contraseña del correo" />
                    </div>
                    <div style="display:flex;gap:8px;justify-content:flex-end;">
                        <span role="button" tabindex="0" class="btn-cancel-legal" onclick="ocultarCorreoCorpSatje()">Cancelar</span>
                        <span role="button" tabindex="0" class="cfg-btn-pri" onclick="enviarCorreoCorpSatje()">Validar y conectar</span>
                    </div>
                </div>
            </div>

            <div class="resp-modal-actions">
                <span role="button" tabindex="0" class="btn-cancel-legal" onclick="cerrarModalSatje()">Cancelar</span>
                <span role="button" tabindex="0" class="cfg-btn-pri" onclick="guardarSatjeConfig()">Guardar</span>
            </div>
        </div>
    </div>

    <script src="https://cdn.jsdelivr.net/npm/sweetalert2@11"></script>
    <script>
        var OAUTH_ESTADO = { google: {}, microsoft: {} };

        function cambiarSeccionCfg(sec, el) {
            var gs = document.getElementById('cfgGlobalSearch');
            if (gs && gs.value) {
                gs.value = '';
                document.querySelectorAll('.cfg-card, .cfg-app-card, .cfg-themis-users, #tbodyRespLegal tr').forEach(function (r) { r.style.display = ''; });
                var emptyEl = document.getElementById('cfgSearchEmpty');
                if (emptyEl) emptyEl.style.display = 'none';
            }
            document.querySelectorAll('#cfgNavMenu .cfg-nav-item').forEach(function (n) {
                n.classList.toggle('active', n.getAttribute('data-sec') === sec);
            });
            document.querySelectorAll('.cfg-pane').forEach(function (p) {
                p.style.display = '';
                p.classList.toggle('active', p.id === ('pane-' + sec));
            });
            if (sec === 'claves' && !_clavesPortalesCargadas) {
                cargarClavesPortales();
            }
        }

        function normTxtCfg(s) {
            var str = String(s || '').toLowerCase();
            return str.normalize ? str.normalize('NFD').replace(/[\u0300-\u036f]/g, '') : str;
        }

        function buscarEnConfiguracion(q) {
            var raw = (q || '').trim();
            var txt = normTxtCfg(raw);
            var emptyEl = document.getElementById('cfgSearchEmpty');
            if (!emptyEl) {
                var mainCol = document.querySelector('.cfg-layout > div:last-child, .cfg-content, #pane-general');
                var host = document.getElementById('pane-general') ? document.getElementById('pane-general').parentNode : null;
                if (host) {
                    emptyEl = document.createElement('div');
                    emptyEl.id = 'cfgSearchEmpty';
                    emptyEl.className = 'cfg-card';
                    emptyEl.style.cssText = 'display:none;padding:28px;text-align:center;color:#64748B;font-size:13.5px;';
                    host.appendChild(emptyEl);
                }
            }

            if (!txt) {
                document.querySelectorAll('.cfg-pane').forEach(function (p) { p.style.display = ''; });
                document.querySelectorAll('.cfg-card, .cfg-app-card, .cfg-themis-users, #tbodyRespLegal tr').forEach(function (r) { r.style.display = ''; });
                if (emptyEl) emptyEl.style.display = 'none';
                var actNav = document.querySelector('#cfgNavMenu .cfg-nav-item.active');
                if (actNav) cambiarSeccionCfg(actNav.getAttribute('data-sec'), actNav);
                return;
            }

            var totalCoincidencias = 0;
            document.querySelectorAll('.cfg-pane').forEach(function (pane) {
                var paneHits = 0;
                if (pane.id === 'pane-integraciones') {
                    pane.querySelectorAll('.cfg-card').forEach(function (card) {
                        var subItems = card.querySelectorAll('.cfg-app-card, .cfg-themis-users');
                        if (subItems.length > 0) {
                            var subHits = 0;
                            subItems.forEach(function (it) {
                                var ds = normTxtCfg((it.getAttribute('data-search') || '') + ' ' + (it.textContent || ''));
                                var ok = ds.indexOf(txt) >= 0;
                                it.style.display = ok ? '' : 'none';
                                if (ok) subHits++;
                            });
                            card.style.display = subHits > 0 ? '' : 'none';
                            paneHits += subHits;
                        } else {
                            var okC = normTxtCfg(card.textContent || '').indexOf(txt) >= 0;
                            card.style.display = okC ? '' : 'none';
                            if (okC) paneHits++;
                        }
                    });
                } else if (pane.id === 'pane-usuarios') {
                    pane.querySelectorAll('.cfg-card').forEach(function (card) {
                        var rows = card.querySelectorAll('#tbodyRespLegal tr');
                        if (rows.length > 0) {
                            var rHits = 0;
                            rows.forEach(function (r) {
                                var ds = normTxtCfg((r.getAttribute('data-search') || '') + ' ' + (r.textContent || ''));
                                var ok = ds.indexOf(txt) >= 0;
                                r.style.display = ok ? '' : 'none';
                                if (ok) rHits++;
                            });
                            var headMatch = normTxtCfg('usuarios roles responsables abogadas').indexOf(txt) >= 0;
                            var showCard = rHits > 0 || headMatch;
                            if (headMatch && rHits === 0) rows.forEach(function (r) { r.style.display = ''; });
                            card.style.display = showCard ? '' : 'none';
                            if (showCard) paneHits++;
                        } else {
                            var okU = normTxtCfg(card.textContent || '').indexOf(txt) >= 0;
                            card.style.display = okU ? '' : 'none';
                            if (okU) paneHits++;
                        }
                    });
                } else {
                    pane.querySelectorAll('.cfg-card').forEach(function (card) {
                        var ok = normTxtCfg(card.textContent || '').indexOf(txt) >= 0;
                        card.style.display = ok ? '' : 'none';
                        if (ok) paneHits++;
                    });
                }
                pane.style.display = paneHits > 0 ? 'block' : 'none';
                totalCoincidencias += paneHits;
            });

            if (emptyEl) {
                if (totalCoincidencias === 0) {
                    emptyEl.textContent = 'No se encontraron opciones en Configuración para "' + raw + '".';
                    emptyEl.style.display = 'block';
                } else {
                    emptyEl.style.display = 'none';
                }
            }
        }

        function cargarEstadoIntegraciones() {
            cargarEstadoNotion();
            fetch('VincularCuentaOAuth.ashx?op=estado&_=' + Date.now(), { credentials: 'same-origin' })
                .then(function (r) {
                    if (!r.ok) throw new Error('HTTP ' + r.status);
                    return r.json();
                })
                .then(function (res) {
                    if (!res || !res.success) throw new Error((res && res.error) || 'Estado no disponible');
                    OAUTH_ESTADO = res;
                    pintarEstadoGoogle(res.google || {});
                    pintarEstadoMicrosoft(res.microsoft || {});
                })
                .catch(function () {
                    var lblG = document.getElementById('lblGoogleCorpEstado');
                    if (lblG) {
                        lblG.className = 'cfg-app-status cfg-app-status--warn';
                        lblG.textContent = 'No disponible';
                    }
                    pintarEstadoMicrosoft({});
                });
        }

        var NOTION_ESTADO = {};
        function cargarEstadoNotion() {
            fetch('NotionOAuth.ashx?op=estado&_=' + Date.now(), { credentials: 'same-origin' })
                .then(function (r) { return r.json(); })
                .then(function (res) {
                    NOTION_ESTADO = res || {};
                    var lbl = document.getElementById('lblNotionEstado');
                    if (lbl) {
                        if (res && res.conectado) {
                            lbl.className = 'cfg-app-status cfg-app-status--ok';
                            lbl.textContent = 'Conectado';
                        } else if (res && res.appConfigurada) {
                            lbl.className = 'cfg-app-status';
                            lbl.textContent = 'Disponible';
                        } else {
                            lbl.className = 'cfg-app-status';
                            lbl.textContent = 'Sin configurar';
                        }
                    }
                    pintarModalNotion();
                })
                .catch(function () { });
        }
        function pintarModalNotion() {
            var box = document.getElementById('notionEstadoBox');
            var btnC = document.getElementById('btnConectarNotion');
            var btnD = document.getElementById('btnDesconectarNotion');
            var pnlB = document.getElementById('notionBasesPanel');
            var pnlC = document.getElementById('notionSoloCerrar');
            if (!box) return;
            var n = NOTION_ESTADO || {};
            if (n.conectado) {
                var desc = '<strong>Conectado:</strong> ' + (n.workspaceName || 'Espacio de trabajo');
                if (n.ownerEmail) desc += ' (' + n.ownerEmail + ')';
                else if (n.ownerName) desc += ' (' + n.ownerName + ')';
                box.innerHTML = desc;
                if (btnC) btnC.textContent = 'Cambiar cuenta';
                if (btnD) btnD.style.display = 'inline-flex';
                if (pnlB) pnlB.style.display = 'block';
                if (pnlC) pnlC.style.display = 'none';
                cargarBasesNotion();
            } else {
                box.innerHTML = n.appConfigurada
                    ? 'Aún no has conectado tu cuenta personal de Notion.'
                    : 'Falta configurar las credenciales públicas de Notion en el servidor.';
                if (btnC) btnC.textContent = 'Conectar con Notion';
                if (btnD) btnD.style.display = 'none';
                if (pnlB) pnlB.style.display = 'none';
                if (pnlC) pnlC.style.display = 'flex';
            }
        }
        function abrirModalNotion() {
            cargarEstadoNotion();
            document.getElementById('modalNotionCfg').classList.add('open');
        }
        function cerrarModalNotion() {
            document.getElementById('modalNotionCfg').classList.remove('open');
        }
        function conectarNotionOAuth() {
            var w = 540, h = 680;
            var left = Math.max(0, (screen.width - w) / 2), top = Math.max(0, (screen.height - h) / 2);
            window.open('NotionOAuth.ashx?op=iniciar', 'legalNotionOAuth',
                'width=' + w + ',height=' + h + ',left=' + left + ',top=' + top + ',resizable=yes,scrollbars=yes');
        }
        function cargarBasesNotion() {
            fetch('NotionOAuth.ashx?op=bases&_=' + Date.now(), { credentials: 'same-origin' })
                .then(function (r) { return r.json(); })
                .then(function (res) {
                    if (!res || !res.success) return;
                    var bases = res.bases || [];
                    var sT = document.getElementById('selNotionDbTareas');
                    var sR = document.getElementById('selNotionDbReuniones');
                    if (!sT || !sR) return;
                    var opts = '<option value="">-- Seleccionar tabla --</option>';
                    for (var i = 0; i < bases.length; i++) {
                        var b = bases[i];
                        opts += '<option value="' + b.id + '">' + (b.title || b.id).replace(/</g, '&lt;') + '</option>';
                    }
                    sT.innerHTML = opts;
                    sR.innerHTML = opts;
                    if (res.databaseIdTareas) sT.value = res.databaseIdTareas;
                    if (res.databaseIdReuniones) sR.value = res.databaseIdReuniones;
                });
        }
        function guardarBasesNotion() {
            var sT = document.getElementById('selNotionDbTareas');
            var sR = document.getElementById('selNotionDbReuniones');
            var dt = sT ? sT.value : '';
            var nt = (sT && sT.selectedIndex > 0) ? sT.options[sT.selectedIndex].text : '';
            var dr = sR ? sR.value : '';
            var nr = (sR && sR.selectedIndex > 0) ? sR.options[sR.selectedIndex].text : '';
            var fd = new FormData();
            fd.append('op', 'guardar_bases');
            fd.append('databaseIdTareas', dt);
            fd.append('databaseNameTareas', nt);
            fd.append('databaseIdReuniones', dr);
            fd.append('databaseNameReuniones', nr);
            fetch('NotionOAuth.ashx', { method: 'POST', body: fd, credentials: 'same-origin' })
                .then(function (r) { return r.json(); })
                .then(function (res) {
                    if (res && res.success) {
                        Swal.fire({ icon: 'success', title: 'Tablas guardadas', text: 'Tus tareas y reuniones se sincronizarán en tu Notion.' });
                        cargarEstadoNotion();
                    } else {
                        Swal.fire({ icon: 'error', title: 'Error', text: (res && res.error) || 'No se pudo guardar.' });
                    }
                });
        }
        function desconectarNotion() {
            Swal.fire({
                icon: 'warning', title: '¿Desconectar tu Notion?',
                text: 'Dejarás de sincronizar con tu cuenta personal hasta volver a conectarla.',
                showCancelButton: true, confirmButtonText: 'Sí, desconectar', cancelButtonText: 'Cancelar', confirmButtonColor: '#dc2626'
            }).then(function (r) {
                if (!r.isConfirmed) return;
                fetch('NotionOAuth.ashx?op=desconectar', { method: 'POST', credentials: 'same-origin' })
                    .then(function (resp) { return resp.json(); })
                    .then(function () {
                        cargarEstadoNotion();
                        Swal.fire({ icon: 'success', title: 'Desconectado', text: 'Se desvinculó tu cuenta de Notion.' });
                    });
            });
        }
        window.addEventListener('message', function (ev) {
            if (ev.origin !== window.location.origin) return;
            var d = ev.data;
            if (!d || d.type !== 'legal-notion-oauth-done') return;
            cargarEstadoNotion();
            Swal.fire({ icon: d.ok ? 'success' : 'warning', title: d.ok ? 'Notion conectado' : 'Aviso', text: d.mensaje || '' });
        });

        function pintarEstadoGoogle(g) {
            var lbl = document.getElementById('lblGoogleCorpEstado');
            if (!lbl) return;
            if (g.conectado || g.appConfigurada) {
                lbl.className = 'cfg-app-status cfg-app-status--ok';
                lbl.textContent = g.conectado ? 'Conectado' : 'Disponible';
            } else {
                lbl.className = 'cfg-app-status';
                lbl.textContent = 'Por verificar';
            }
        }

        function pintarEstadoMicrosoft(m) {
            var lbl = document.getElementById('lblMicrosoftCorpEstado');
            if (!lbl) return;
            var teamsCorp = <%= TeamsConfigurado ? "true" : "false" %>;
            if (m.conectado || m.appConfigurada || teamsCorp) {
                lbl.className = 'cfg-app-status cfg-app-status--ok';
                lbl.textContent = (m.conectado || teamsCorp) ? 'Conectado' : 'Disponible';
            } else {
                lbl.className = 'cfg-app-status';
                lbl.textContent = 'No disponible';
            }
        }

        function abrirModalSmtp() {
            ocultarCorreoCorpInst();
            cargarSmtpConfig();
            document.getElementById('modalSmtpCfg').classList.add('open');
        }
        function cerrarModalSmtp() {
            ocultarCorreoCorpInst();
            document.getElementById('modalSmtpCfg').classList.remove('open');
        }

        function abrirModalSatje() {
            ocultarCorreoCorpSatje();
            document.getElementById('modalSatjeCfg').classList.add('open');
            cargarEstadoSatje();
        }
        function cerrarModalSatje() {
            ocultarCorreoCorpSatje();
            document.getElementById('modalSatjeCfg').classList.remove('open');
        }
        function cargarEstadoSatje() {
            fetch('SatjeOperacion.ashx?op=estado&_=' + Date.now(), { credentials: 'same-origin' })
                .then(function (r) {
                    if (!r.ok) throw new Error('HTTP ' + r.status);
                    return r.json();
                })
                .then(function (res) {
                    if (!res || !res.success) throw new Error((res && res.error) || 'Estado no disponible');
                    if (res.casillero && !document.getElementById('cfgSatjeCasillero').value) document.getElementById('cfgSatjeCasillero').value = res.casillero;
                    if (res.correoConfigurado && !document.getElementById('cfgSatjeCorreo').value) document.getElementById('cfgSatjeCorreo').value = res.correoConfigurado;
                    var chk = document.getElementById('chkSatjeSyncAuto');
                    if (chk) chk.checked = res.syncAutomatica !== false;

                    var badge = document.getElementById('satjeOAuthBadge');
                    var det = document.getElementById('satjeOAuthDetalle');
                    var lblCard = document.getElementById('lblSatjeEstado');
                    var ok = !!res.conectado;
                    if (badge) {
                        badge.className = 'cfg-badge ' + (ok ? 'cfg-badge--ok' : 'cfg-badge--warn');
                        badge.textContent = ok ? 'Conectado' : 'Pendiente de vinculación';
                    }
                    if (det) {
                        det.textContent = ok
                            ? ('Buzón vinculado (' + res.proveedor + '): ' + res.correoVinculado + (res.ultimaSincronizacion ? ' · Última sincronización: ' + res.ultimaSincronizacion : ''))
                            : 'Autoriza el buzón institucional en modo solo lectura para detectar notificaciones SATJE.';
                    }
                    if (lblCard) {
                        lblCard.className = 'cfg-app-status ' + (ok ? 'cfg-app-status--ok' : 'cfg-app-status--warn');
                        lblCard.textContent = ok ? ('Conectado · ' + res.correoVinculado) : 'Pendiente de integración';
                    }
                    ['btnProbarSatje', 'btnSyncSatje', 'btnDesvincularSatje'].forEach(function (id) {
                        var el = document.getElementById(id);
                        if (el) el.style.display = ok ? 'inline-flex' : 'none';
                    });
                }).catch(function () {
                    var badge = document.getElementById('satjeOAuthBadge');
                    var det = document.getElementById('satjeOAuthDetalle');
                    var lblCard = document.getElementById('lblSatjeEstado');
                    if (badge) { badge.className = 'cfg-badge cfg-badge--warn'; badge.textContent = 'Error al verificar'; }
                    if (det) det.textContent = 'No se pudo consultar el estado del casillero SATJE. Verifica la conexión o vuelve a intentarlo.';
                    if (lblCard) { lblCard.className = 'cfg-app-status cfg-app-status--warn'; lblCard.textContent = 'No disponible'; }
                });
        }
        function iniciarOAuthSatje(prov) {
            var w = 520, h = 640;
            var left = Math.max(0, (screen.width - w) / 2), top = Math.max(0, (screen.height - h) / 2);
            window.open('SatjeOperacion.ashx?op=iniciar&prov=' + encodeURIComponent(prov), 'legalSatjeOAuth',
                'width=' + w + ',height=' + h + ',left=' + left + ',top=' + top + ',resizable=yes,scrollbars=yes');
        }
        window.addEventListener('message', function (ev) {
            if (ev.origin !== window.location.origin) return;
            var d = ev.data;
            if (!d || d.type !== 'legal-satje-oauth-done') return;
            cargarEstadoSatje();
            Swal.fire({ icon: d.ok ? 'success' : 'warning', title: d.ok ? 'Buzón SATJE vinculado' : 'Aviso', text: d.mensaje || '' });
        });
        function probarConexionSatje() {
            fetch('SatjeOperacion.ashx?op=probar', { method: 'POST', credentials: 'same-origin' })
                .then(function (r) { return r.json(); })
                .then(function (res) {
                    Swal.fire({ icon: (res && res.success) ? 'success' : 'error', title: (res && res.success) ? 'Conexión verificada' : 'Error', text: (res && (res.mensaje || res.error)) || 'No se pudo verificar.' });
                });
        }
        function sincronizarSatjeAhora() {
            fetch('SatjeOperacion.ashx?op=sincronizar', { method: 'POST', credentials: 'same-origin' })
                .then(function (r) { return r.json(); })
                .then(function (res) {
                    cargarEstadoSatje();
                    if (res && res.success) {
                        Swal.fire({ icon: 'success', title: 'Sincronización completada', text: 'Nuevas notificaciones detectadas: ' + (res.nuevos || 0) });
                    } else {
                        Swal.fire({ icon: 'error', title: 'Error', text: (res && res.error) || 'No se pudo sincronizar.' });
                    }
                });
        }
        function desvincularSatje() {
            Swal.fire({
                icon: 'warning', title: '¿Desvincular buzón SATJE?',
                text: 'Se detendrá la lectura automática hasta volver a autorizar.',
                showCancelButton: true, confirmButtonText: 'Sí, desvincular', cancelButtonText: 'Cancelar', confirmButtonColor: '#dc2626'
            }).then(function (r) {
                if (!r.isConfirmed) return;
                fetch('SatjeOperacion.ashx?op=desvincular', { method: 'POST', credentials: 'same-origin' })
                    .then(function (resp) { return resp.json(); })
                    .then(function (res) {
                        if (res && res.success) {
                            cargarEstadoSatje();
                            Swal.fire({ icon: 'success', title: 'Desvinculado', timer: 1300, showConfirmButton: false });
                        }
                    });
            });
        }
        function guardarSatjeConfig() {
            var cas = (document.getElementById('cfgSatjeCasillero').value || '').trim();
            var cor = (document.getElementById('cfgSatjeCorreo').value || '').trim();
            var syncAuto = document.getElementById('chkSatjeSyncAuto') && document.getElementById('chkSatjeSyncAuto').checked ? '1' : '0';
            if (cor && !/^[^\s@]+@[^\s@]+\.[^\s@]{2,}$/.test(cor)) {
                Swal.fire({ icon: 'warning', title: 'Correo inválido', text: 'Ingresa un correo electrónico válido para recibir las notificaciones SATJE.' });
                return;
            }
            var body = new URLSearchParams({ casillero: cas, correo: cor, syncAuto: syncAuto });
            fetch('Configuracion?op=guardar_satje', {
                method: 'POST',
                headers: { 'Content-Type': 'application/x-www-form-urlencoded; charset=UTF-8' },
                body: body.toString(),
                credentials: 'same-origin'
            }).then(function (r) { return r.json(); }).then(function (res) {
                if (res && res.success) {
                    cerrarModalSatje();
                    cargarEstadoSatje();
                    Swal.fire({ icon: 'success', title: 'Casillero judicial guardado', timer: 1500, showConfirmButton: false });
                } else {
                    Swal.fire({ icon: 'error', title: 'Error', text: (res && res.error) || 'No se pudo guardar.' });
                }
            }).catch(function () {
                Swal.fire({ icon: 'error', title: 'Sin conexión', text: 'No se pudo guardar en este momento.' });
            });
        }

        function cargarSmtpConfig() {
            fetch('GuardarSmtp.ashx?op=estado&_=' + Date.now(), { credentials: 'same-origin' })
                .then(function (r) {
                    if (!r.ok) throw new Error('HTTP ' + r.status);
                    return r.json();
                })
                .then(function (res) {
                    if (!res || !res.success) throw new Error((res && res.error) || 'Estado no disponible');
                    if (document.getElementById('mSmtpNombre')) document.getElementById('mSmtpNombre').value = res.nombre || '';
                    var ok = !!(res.corpConectado || res.oauthConectado || res.conectado);
                    var estadoCorreo = ok ? 'Conectado' : 'Sin configurar';
                    var lbl = document.getElementById('lblSmtpEstado');
                    if (lbl) {
                        lbl.className = 'cfg-app-status ' + (ok ? 'cfg-app-status--ok' : '');
                        lbl.textContent = ok ? ('Conectado' + (res.correo ? ' · ' + res.correo : '')) : 'Sin configurar';
                    }
                    var badge = document.getElementById('correoOAuthBadge');
                    var det = document.getElementById('correoOAuthDetalle');
                    if (badge) {
                        badge.className = 'cfg-badge ' + (ok ? 'cfg-badge--ok' : 'cfg-badge--muted');
                        badge.textContent = estadoCorreo;
                    }
                    var provLbl = res.proveedorOAuth === 'GOOGLE' ? 'Google'
                        : (res.proveedorOAuth === 'MICROSOFT' ? 'Microsoft'
                        : (res.proveedorOAuth === 'CORPORATIVO_IMAP' ? 'Correo corporativo' : (res.proveedorOAuth || '')));
                    if (det) {
                        det.textContent = ok
                            ? ((provLbl ? (provLbl + ' · ') : '') + (res.correo || 'Cuenta institucional'))
                            : 'Autoriza una cuenta institucional de Google o correo corporativo para alertas y recordatorios.';
                    }
                    ['btnProbarCorreoInst', 'btnDesvincularCorreoInst'].forEach(function (id) {
                        var el = document.getElementById(id);
                        if (el) el.style.display = ok ? 'inline-flex' : 'none';
                    });
                }).catch(function () {
                    var lbl = document.getElementById('lblSmtpEstado');
                    if (lbl) {
                        lbl.className = 'cfg-app-status cfg-app-status--warn';
                        lbl.textContent = 'No disponible';
                    }
                    var badge = document.getElementById('correoOAuthBadge');
                    if (badge) {
                        badge.className = 'cfg-badge cfg-badge--warn';
                        badge.textContent = 'Error al verificar';
                    }
                    var det = document.getElementById('correoOAuthDetalle');
                    if (det) det.textContent = 'No se pudo consultar el estado del correo de la firma. Verifica la conexión o vuelve a intentarlo.';
                });
        }


        window.addEventListener('message', function (ev) {
            if (ev.origin !== window.location.origin) return;
            var d = ev.data;
            if (!d || d.type !== 'legal-correo-oauth-done') return;
            cargarSmtpConfig();
            Swal.fire({ icon: d.ok ? 'success' : 'warning', title: d.ok ? 'Correo de la firma conectado' : 'Aviso', text: d.mensaje || '' });
        });

        function probarCorreoInst() {
            fetch('GuardarSmtp.ashx?op=probar', { method: 'POST', credentials: 'same-origin' })
                .then(function (r) { return r.json(); })
                .then(function (res) {
                    Swal.fire({ icon: (res && res.success) ? 'success' : 'error', title: (res && res.success) ? 'Conexión verificada' : 'Error', text: (res && (res.mensaje || res.error)) || 'No se pudo verificar.' });
                });
        }

        function ocultarCorreoCorpInst() {
            var box = document.getElementById('boxInstCorpForm');
            var em = document.getElementById('instCorpEmail');
            var pw = document.getElementById('instCorpPass');
            if (em) em.value = '';
            if (pw) pw.value = '';
            if (box) box.style.display = 'none';
        }

        function conectarCorreoCorpInst() {
            var box = document.getElementById('boxInstCorpForm');
            var em = document.getElementById('instCorpEmail');
            var pw = document.getElementById('instCorpPass');
            if (!box) return;
            var visible = box.style.display !== 'none';
            if (visible) { ocultarCorreoCorpInst(); return; }
            if (em) { em.value = ''; em.removeAttribute('readonly'); }
            if (pw) { pw.value = ''; pw.removeAttribute('readonly'); }
            box.style.display = 'block';
            if (em) em.focus();
        }

        function enviarCorreoCorpInst() {
            var c = (document.getElementById('instCorpEmail') ? document.getElementById('instCorpEmail').value : '').trim();
            var p = (document.getElementById('instCorpPass') ? document.getElementById('instCorpPass').value : '');
            if (!c || !p) {
                Swal.fire({ icon: 'warning', title: 'Campos requeridos', text: 'Ingresa el correo corporativo y la contraseña.' });
                return;
            }
            var nom = (document.getElementById('mSmtpNombre') ? document.getElementById('mSmtpNombre').value : '').trim();
            var fd = new FormData();
            fd.append('op', 'vincular_corp');
            fd.append('correo', c);
            fd.append('clave', p);
            fd.append('nombre', nom);
            fetch('GuardarSmtp.ashx', { method: 'POST', body: fd, credentials: 'same-origin' })
                .then(function (resp) { return resp.json(); })
                .then(function (res) {
                    if (res && res.success) {
                        ocultarCorreoCorpInst();
                        cargarSmtpConfig();
                        Swal.fire({ icon: 'success', title: 'Correo corporativo conectado', timer: 1400, showConfirmButton: false });
                    } else {
                        Swal.fire({ icon: 'error', title: 'No se pudo conectar', text: (res && res.error) || 'Verifica el correo y contraseña.' });
                    }
                }).catch(function () {
                    Swal.fire({ icon: 'error', title: 'Error de conexión', text: 'No se pudo validar el correo en este momento.' });
                });
        }

        function ocultarCorreoCorpSatje() {
            var box = document.getElementById('boxSatjeCorpForm');
            var em = document.getElementById('satjeCorpEmail');
            var pw = document.getElementById('satjeCorpPass');
            if (em) em.value = '';
            if (pw) pw.value = '';
            if (box) box.style.display = 'none';
        }

        function conectarCorreoCorpSatje() {
            var box = document.getElementById('boxSatjeCorpForm');
            var em = document.getElementById('satjeCorpEmail');
            var pw = document.getElementById('satjeCorpPass');
            if (!box) return;
            var visible = box.style.display !== 'none';
            if (visible) { ocultarCorreoCorpSatje(); return; }
            if (em) { em.value = ''; em.removeAttribute('readonly'); }
            if (pw) { pw.value = ''; pw.removeAttribute('readonly'); }
            box.style.display = 'block';
            if (em) em.focus();
        }

        function enviarCorreoCorpSatje() {
            var c = (document.getElementById('satjeCorpEmail') ? document.getElementById('satjeCorpEmail').value : '').trim();
            var p = (document.getElementById('satjeCorpPass') ? document.getElementById('satjeCorpPass').value : '');
            if (!c || !p) {
                Swal.fire({ icon: 'warning', title: 'Campos requeridos', text: 'Ingresa el correo corporativo y la contraseña.' });
                return;
            }
            var fd = new FormData();
            fd.append('op', 'vincular_corp');
            fd.append('correo', c);
            fd.append('clave', p);
            fetch('SatjeOperacion.ashx', { method: 'POST', body: fd, credentials: 'same-origin' })
                .then(function (resp) { return resp.json(); })
                .then(function (res) {
                    if (res && res.success) {
                        ocultarCorreoCorpSatje();
                        cargarEstadoSatje();
                        Swal.fire({ icon: 'success', title: 'Buzón SATJE conectado', timer: 1400, showConfirmButton: false });
                    } else {
                        Swal.fire({ icon: 'error', title: 'No se pudo conectar', text: (res && res.error) || 'Verifica el correo y contraseña.' });
                    }
                }).catch(function () {
                    Swal.fire({ icon: 'error', title: 'Error de conexión', text: 'No se pudo validar el buzón en este momento.' });
                });
        }

        function desvincularCorreoInst() {
            Swal.fire({
                icon: 'warning', title: '¿Desvincular correo de la firma?',
                text: 'Se dejarán de enviar recordatorios automáticos desde esta cuenta.',
                showCancelButton: true, confirmButtonText: 'Sí, desvincular', cancelButtonText: 'Cancelar', confirmButtonColor: '#dc2626'
            }).then(function (r) {
                if (!r.isConfirmed) return;
                fetch('GuardarSmtp.ashx?op=desvincular', { method: 'POST', credentials: 'same-origin' })
                    .then(function (resp) { return resp.json(); })
                    .then(function (res) {
                        if (res && res.success) {
                            cargarSmtpConfig();
                            Swal.fire({ icon: 'success', title: 'Desvinculado', timer: 1300, showConfirmButton: false });
                        }
                    });
            });
        }

        function guardarSmtpConfig() {
            var nombre = (document.getElementById('mSmtpNombre').value || '').trim();
            fetch('GuardarSmtp.ashx?op=guardar_nombre', {
                method: 'POST',
                headers: { 'Content-Type': 'application/x-www-form-urlencoded; charset=UTF-8' },
                body: new URLSearchParams({ nombre: nombre }).toString(),
                credentials: 'same-origin'
            }).then(function (r) { return r.json(); }).then(function (res) {
                if (res && res.success) {
                    cerrarModalSmtp();
                    cargarSmtpConfig();
                    Swal.fire({ icon: 'success', title: 'Nombre actualizado', timer: 1300, showConfirmButton: false });
                } else {
                    Swal.fire({ icon: 'error', title: 'Error', text: (res && res.error) || 'No se pudo guardar.' });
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
                    (function initSecUrlCfg() {
            try {
                var sec = new URLSearchParams(window.location.search).get('sec');
                if (sec && document.getElementById('pane-' + sec)) {
                    cambiarSeccionCfg(sec);
                }
            } catch (e) { }
        })();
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
                if (res && res.success) {
                    Swal.fire({ icon: 'success', title: 'Responsable guardado', timer: 1200, showConfirmButton: false })
                        .then(function () { window.location.href = window.location.pathname + '?sec=usuarios'; });
                }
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
                    if (res && res.success) {
                        Swal.fire({ icon: 'success', title: 'Responsable eliminado', text: 'Se eliminó a "' + nombre + '" correctamente.', timer: 1400, showConfirmButton: false })
                            .then(function () { window.location.href = window.location.pathname + '?sec=usuarios'; });
                    }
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

        var _clavesPortalesCargadas = false;
        var _clavesPortalesLista = [];
        var _clavesVisibles = {};

        function escClaveHtml(s) {
            return String(s || '').replace(/&/g, '&amp;').replace(/</g, '&lt;').replace(/>/g, '&gt;').replace(/"/g, '&quot;');
        }

        function cargarClavesPortales() {
            fetch('Configuracion?op=listar_claves', { cache: 'no-store' })
                .then(function (r) { return r.json(); })
                .then(function (res) {
                    _clavesPortalesCargadas = true;
                    if (res && res.success) {
                        _clavesPortalesLista = res.items || [];
                        renderTablaClavesPortales();
                    } else {
                        document.getElementById('tbodyClavesPortales').innerHTML =
                            '<tr><td colspan="5" style="text-align:center;color:#DC2626;padding:16px;">' + escClaveHtml((res && res.error) || 'No se pudieron cargar las claves.') + '</td></tr>';
                    }
                })
                .catch(function () {
                    document.getElementById('tbodyClavesPortales').innerHTML =
                        '<tr><td colspan="5" style="text-align:center;color:#DC2626;padding:16px;">Error de conexión al cargar claves.</td></tr>';
                });
        }

        function renderTablaClavesPortales() {
            var tbody = document.getElementById('tbodyClavesPortales');
            if (!tbody) return;
            var q = normTxtCfg((document.getElementById('txtBuscarClavePortal') || {}).value || '');
            var filtrados = _clavesPortalesLista.filter(function (it) {
                if (!q) return true;
                return normTxtCfg(it.nombrePagina + ' ' + it.urlPagina + ' ' + it.usuario).indexOf(q) !== -1;
            });

            if (filtrados.length === 0) {
                tbody.innerHTML = '<tr><td colspan="5" style="text-align:center;color:#64748B;padding:18px;">' +
                    (_clavesPortalesLista.length === 0 ? 'Aún no hay claves registradas. Haz clic en "+ Nueva clave".' : 'No se encontraron coincidencias.') +
                    '</td></tr>';
                return;
            }

            tbody.innerHTML = filtrados.map(function (it) {
                var vis = !!_clavesVisibles[it.idClave];
                var urlHtml = it.urlPagina
                    ? '<a href="' + escClaveHtml(it.urlPagina) + '" target="_blank" rel="noopener" style="color:#0F4C81;text-decoration:underline;word-break:break-all;">' + escClaveHtml(it.urlPagina) + '</a>'
                    : '<span style="color:#94A3B8;">—</span>';
                var passTxt = vis ? escClaveHtml(it.clave) : '••••••••••';
                return '<tr>' +
                    '<td><strong style="color:#0F172A;">' + escClaveHtml(it.nombrePagina) + '</strong></td>' +
                    '<td style="max-width:220px;">' + urlHtml + '</td>' +
                    '<td><span style="font-family:Consolas,monospace;font-size:12.5px;">' + escClaveHtml(it.usuario) + '</span> ' +
                        '<span role="button" tabindex="0" class="cfg-btn-outline" style="min-width:auto;height:24px;padding:0 10px;font-size:11px;margin-left:4px;" onclick="copiarTextoClave(' + it.idClave + ',\'usuario\')">Copiar</span></td>' +
                    '<td><span style="font-family:Consolas,monospace;font-size:12.5px;">' + passTxt + '</span> ' +
                        '<span role="button" tabindex="0" class="cfg-btn-outline" style="min-width:auto;height:24px;padding:0 10px;font-size:11px;margin-left:4px;" onclick="toggleVerClaveFila(' + it.idClave + ')" title="Mostrar / ocultar">' + (vis ? 'Ocultar' : 'Ver') + '</span> ' +
                        '<span role="button" tabindex="0" class="cfg-btn-outline" style="min-width:auto;height:24px;padding:0 10px;font-size:11px;" onclick="copiarTextoClave(' + it.idClave + ',\'clave\')">Copiar</span></td>' +
                    '<td style="text-align:right;white-space:nowrap;">' +
                        '<span role="button" tabindex="0" class="cfg-btn-outline" style="min-width:auto;height:28px;padding:0 12px;font-size:11.5px;margin-right:4px;" onclick="abrirFormClavePortal(' + it.idClave + ')">Editar</span>' +
                        '<span role="button" tabindex="0" class="cfg-btn-outline" style="min-width:auto;height:28px;padding:0 12px;font-size:11.5px;color:#DC2626;border-color:#FECACA;" onclick="eliminarClavePortal(' + it.idClave + ')">Eliminar</span>' +
                    '</td>' +
                '</tr>';
            }).join('');
        }

        function toggleVerClaveFila(idClave) {
            _clavesVisibles[idClave] = !_clavesVisibles[idClave];
            renderTablaClavesPortales();
        }

        function copiarTextoClave(idClave, campo) {
            var it = _clavesPortalesLista.find(function (x) { return x.idClave === idClave; });
            if (!it) return;
            var val = campo === 'usuario' ? it.usuario : it.clave;
            if (navigator.clipboard && navigator.clipboard.writeText) {
                navigator.clipboard.writeText(val).then(function () {
                    Swal.fire({ icon: 'success', title: (campo === 'usuario' ? 'Usuario copiado' : 'Clave copiada'), timer: 1000, showConfirmButton: false });
                });
            }
        }

        function toggleInputClaveForm() {
            var inp = document.getElementById('txtClavePass');
            inp.type = (inp.type === 'password') ? 'text' : 'password';
        }

        function abrirFormClavePortal(idClave) {
            var box = document.getElementById('formClavePortalBox');
            var inpPass = document.getElementById('txtClavePass');
            inpPass.type = 'password';
            if (idClave > 0) {
                var it = _clavesPortalesLista.find(function (x) { return x.idClave === idClave; });
                if (!it) return;
                document.getElementById('lblFormClaveTit').textContent = 'Editar clave de portal';
                document.getElementById('hdClavePortalId').value = String(it.idClave);
                document.getElementById('txtClaveNombre').value = it.nombrePagina || '';
                document.getElementById('txtClaveUrl').value = it.urlPagina || '';
                document.getElementById('txtClaveUsuario').value = it.usuario || '';
                inpPass.value = it.clave || '';
            } else {
                document.getElementById('lblFormClaveTit').textContent = 'Nueva clave de portal';
                document.getElementById('hdClavePortalId').value = '0';
                document.getElementById('txtClaveNombre').value = '';
                document.getElementById('txtClaveUrl').value = '';
                document.getElementById('txtClaveUsuario').value = '';
                inpPass.value = '';
            }
            box.style.display = 'block';
            document.getElementById('txtClaveNombre').focus();
        }

        function cerrarFormClavePortal() {
            document.getElementById('formClavePortalBox').style.display = 'none';
        }

        function guardarClavePortal() {
            var idClave = document.getElementById('hdClavePortalId').value || '0';
            var nombre = (document.getElementById('txtClaveNombre').value || '').trim();
            var url = (document.getElementById('txtClaveUrl').value || '').trim();
            var usuario = (document.getElementById('txtClaveUsuario').value || '').trim();
            var clave = document.getElementById('txtClavePass').value || '';

            if (!nombre || !usuario || !clave) {
                Swal.fire({ icon: 'warning', title: 'Campos requeridos', text: 'Completa el nombre de la página, usuario y clave.' });
                return;
            }

            var btn = document.getElementById('btnGuardarClavePortal');
            btn.style.opacity = '0.55';
            btn.style.pointerEvents = 'none';
            fetch('Configuracion?op=guardar_clave', {
                method: 'POST',
                headers: { 'Content-Type': 'application/x-www-form-urlencoded; charset=UTF-8' },
                body: new URLSearchParams({
                    idClave: idClave,
                    nombrePagina: nombre,
                    urlPagina: url,
                    usuario: usuario,
                    clave: clave
                }).toString()
            }).then(function (r) { return r.json(); }).then(function (res) {
                btn.style.opacity = '1';
                btn.style.pointerEvents = '';
                if (res && res.success) {
                    _clavesPortalesLista = res.items || [];
                    cerrarFormClavePortal();
                    renderTablaClavesPortales();
                    Swal.fire({ icon: 'success', title: 'Clave guardada', timer: 1200, showConfirmButton: false });
                } else {
                    Swal.fire({ icon: 'error', title: 'No se pudo guardar', text: (res && res.error) ? res.error : 'Error inesperado.' });
                }
            }).catch(function () {
                btn.style.opacity = '1';
                btn.style.pointerEvents = '';
                Swal.fire({ icon: 'error', title: 'Error de conexión', text: 'No se pudo guardar la clave.' });
            });
        }

        function eliminarClavePortal(idClave) {
            var it = _clavesPortalesLista.find(function (x) { return x.idClave === idClave; });
            var nom = it ? it.nombrePagina : 'este acceso';
            Swal.fire({
                icon: 'warning',
                title: 'Eliminar clave',
                text: '¿Deseas eliminar el acceso guardado para "' + nom + '"?',
                showCancelButton: true,
                confirmButtonText: 'Sí, eliminar',
                cancelButtonText: 'Cancelar',
                confirmButtonColor: '#DC2626'
            }).then(function (r) {
                if (!r.isConfirmed) return;
                fetch('Configuracion?op=eliminar_clave', {
                    method: 'POST',
                    headers: { 'Content-Type': 'application/x-www-form-urlencoded; charset=UTF-8' },
                    body: new URLSearchParams({ idClave: String(idClave) }).toString()
                }).then(function (resp) { return resp.json(); }).then(function (res) {
                    if (res && res.success) {
                        _clavesPortalesLista = res.items || [];
                        renderTablaClavesPortales();
                        Swal.fire({ icon: 'success', title: 'Clave eliminada', timer: 1100, showConfirmButton: false });
                    } else {
                        Swal.fire({ icon: 'error', title: 'Error', text: (res && res.error) ? res.error : 'No se pudo eliminar.' });
                    }
                }).catch(function () {
                    Swal.fire({ icon: 'error', title: 'Error de conexión', text: 'No se pudo eliminar la clave.' });
                });
            });
        }

        (function initSecUrlCfg() {
            try {
                var sec = new URLSearchParams(window.location.search).get('sec');
                if (sec && document.getElementById('pane-' + sec)) {
                    cambiarSeccionCfg(sec);
                }
            } catch (e) { }
        })();
        paginarAuditoriaLegal(1);
        cargarEstadoIntegraciones();
        cargarEstadoSatje();
        cargarSmtpConfig();
    </script>
</asp:Content>
