<%@ WebHandler Language="C#" Class="AgendaMovilIcs" %>
<%@ Assembly Name="AspxMvc" %>

using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data.SqlClient;
using System.Security.Cryptography;
using System.Text;
using System.Web;
using System.Web.Script.Serialization;
using System.Web.SessionState;

public class AgendaMovilIcs : IHttpHandler, IReadOnlySessionState
{
    private static readonly string CadenaConexionLegal =
        @"Data Source=68.178.204.190;Initial Catalog=SistemaJuridicoLocal;User ID=numericasoft;Password=NumericaEcuador2026$;Connect Timeout=15;";

    public bool IsReusable { get { return false; } }

    public void ProcessRequest(HttpContext context)
    {
        var js = new JavaScriptSerializer();
        string op = (context.Request["op"] ?? "").Trim().ToLowerInvariant();
        if (string.IsNullOrEmpty(op) && !string.IsNullOrEmpty(context.Request["token"]))
            op = "feed";
        if (string.IsNullOrEmpty(op))
            op = "obtener_link";

        try
        {
            using (var con = new SqlConnection(CadenaConexionLegal))
            {
                con.Open();
                AsegurarTablaTokens(con);

                if (op == "feed")
                {
                    string token = (context.Request["token"] ?? "").Trim();
                    string usuarioToken = ValidarYActualizarToken(con, token);
                    if (string.IsNullOrEmpty(usuarioToken))
                    {
                        context.Response.StatusCode = 403;
                        context.Response.ContentType = "text/plain; charset=utf-8";
                        context.Response.Write("Enlace inválido o revocado.");
                        return;
                    }

                    UsuarioFeedCtx uCtx = ResolverYValidarUsuarioLegal(con, usuarioToken);
                    if (!uCtx.Autorizado)
                    {
                        context.Response.StatusCode = 403;
                        context.Response.ContentType = "text/plain; charset=utf-8";
                        context.Response.Write("Acceso revocado o usuario sin permisos vigentes en el módulo Legal.");
                        return;
                    }

                    string ics = ConstruirFeedIcs(con, uCtx);
                    context.Response.ContentType = "text/calendar; charset=utf-8";
                    context.Response.AddHeader("Content-Disposition", "inline; filename=Agenda_Legal_Numeros.ics");
                    context.Response.AddHeader("Cache-Control", "no-cache, no-store, must-revalidate");
                    context.Response.Write(ics);
                    return;
                }

                // Operaciones privadas requieren sesión activa
                context.Response.ContentType = "application/json; charset=utf-8";
                string usuario = context.Session != null
                    ? Convert.ToString(context.Session["userName"] ?? context.Session["usuario"] ?? context.Session["userId"] ?? "").Trim()
                    : "";

                if (string.IsNullOrEmpty(usuario))
                {
                    context.Response.StatusCode = 401;
                    context.Response.Write(js.Serialize(new { success = false, error = "Sesión expirada." }));
                    return;
                }

                UsuarioFeedCtx sesCtx = ResolverYValidarUsuarioLegal(con, usuario);
                if (!sesCtx.Autorizado)
                {
                    context.Response.StatusCode = 403;
                    context.Response.Write(js.Serialize(new { success = false, error = "Tu usuario no tiene permisos vigentes en el módulo Legal." }));
                    return;
                }

                if (op == "revocar_link")
                {
                    if (!string.Equals(context.Request.HttpMethod, "POST", StringComparison.OrdinalIgnoreCase))
                    {
                        context.Response.StatusCode = 405;
                        context.Response.Write(js.Serialize(new { success = false, error = "Método no permitido." }));
                        return;
                    }
                    RevocarToken(con, usuario);
                    RegistrarAuditoria(con, context, usuario, "REVOCAR_TOKEN_ICS", "Revocación de suscripción agenda móvil sin regenerar");
                    context.Response.Write(js.Serialize(new { success = true, revocado = true, activo = false }));
                    return;
                }

                bool regenerar = op == "regenerar_link";
                if (regenerar && !string.Equals(context.Request.HttpMethod, "POST", StringComparison.OrdinalIgnoreCase))
                {
                    context.Response.StatusCode = 405;
                    context.Response.Write(js.Serialize(new { success = false, error = "Método no permitido." }));
                    return;
                }

                string tok = ObtenerOCrearToken(con, usuario, regenerar);
                if (regenerar) RegistrarAuditoria(con, context, usuario, "REGENERAR_TOKEN_ICS", "Regeneración enlace agenda móvil");

                Uri req = context.Request.Url;
                string appPath = context.Request.ApplicationPath ?? "/";
                if (!appPath.EndsWith("/")) appPath += "/";

                string feedUrl = req.Scheme + "://" + req.Authority + appPath + "Legal/AgendaMovilIcs.ashx?op=feed&token=" + Uri.EscapeDataString(tok);
                string webcalUrl = "webcal://" + req.Authority + appPath + "Legal/AgendaMovilIcs.ashx?op=feed&token=" + Uri.EscapeDataString(tok);
                string googleUrl = "https://calendar.google.com/calendar/r?cid=" + Uri.EscapeDataString(webcalUrl);
                string qrUrl = "https://api.qrserver.com/v1/create-qr-code/?size=200x200&data=" + Uri.EscapeDataString(webcalUrl);

                context.Response.Write(js.Serialize(new
                {
                    success = true,
                    usuario = usuario,
                    feedUrl = feedUrl,
                    webcalUrl = webcalUrl,
                    googleUrl = googleUrl,
                    qrUrl = qrUrl
                }));
            }
        }
        catch (Exception ex)
        {
            context.Response.ContentType = "application/json; charset=utf-8";
            context.Response.StatusCode = 500;
            context.Response.Write(js.Serialize(new { success = false, error = ex.Message }));
        }
    }

    private static void AsegurarTablaTokens(SqlConnection con)
    {
        using (var cmd = new SqlCommand(@"
            IF OBJECT_ID('dbo.LegalTokensAgendaMovil', 'U') IS NULL
            BEGIN
                CREATE TABLE dbo.LegalTokensAgendaMovil (
                    TokenId INT IDENTITY(1,1) PRIMARY KEY,
                    UsuarioLogin NVARCHAR(120) NOT NULL,
                    Token NVARCHAR(80) NOT NULL,
                    FechaCreacion DATETIME NOT NULL DEFAULT GETUTCDATE(),
                    UltimoAcceso DATETIME NULL,
                    Activo BIT NOT NULL DEFAULT 1
                );
                CREATE UNIQUE INDEX UX_LegalTokensAgendaMovil_Usu ON dbo.LegalTokensAgendaMovil(UsuarioLogin);
                CREATE UNIQUE INDEX UX_LegalTokensAgendaMovil_Tok ON dbo.LegalTokensAgendaMovil(Token);
            END", con))
        {
            cmd.ExecuteNonQuery();
        }
    }

    private static string GenerarTokenSeguro()
    {
        byte[] b = new byte[16];
        using (var rng = RandomNumberGenerator.Create()) rng.GetBytes(b);
        var sb = new StringBuilder(32);
        foreach (byte x in b) sb.Append(x.ToString("x2"));
        return sb.ToString();
    }

    private static string ObtenerOCrearToken(SqlConnection con, string usuario, bool regenerar)
    {
        if (!regenerar)
        {
            using (var cmd = new SqlCommand("SELECT TOP 1 Token FROM dbo.LegalTokensAgendaMovil WHERE UsuarioLogin = @U AND Activo = 1", con))
            {
                cmd.Parameters.AddWithValue("@U", usuario);
                object val = cmd.ExecuteScalar();
                if (val != null && val != DBNull.Value && !string.IsNullOrWhiteSpace(Convert.ToString(val)))
                    return Convert.ToString(val).Trim();
            }
        }

        string nuevo = GenerarTokenSeguro();
        using (var cmd = new SqlCommand(@"
            IF EXISTS (SELECT 1 FROM dbo.LegalTokensAgendaMovil WHERE UsuarioLogin = @U)
                UPDATE dbo.LegalTokensAgendaMovil SET Token = @T, Activo = 1, FechaCreacion = GETUTCDATE() WHERE UsuarioLogin = @U
            ELSE
                INSERT INTO dbo.LegalTokensAgendaMovil (UsuarioLogin, Token, Activo) VALUES (@U, @T, 1)", con))
        {
            cmd.Parameters.AddWithValue("@U", usuario);
            cmd.Parameters.AddWithValue("@T", nuevo);
            cmd.ExecuteNonQuery();
        }
        return nuevo;
    }

    private static string ValidarYActualizarToken(SqlConnection con, string token)
    {
        if (string.IsNullOrWhiteSpace(token) || token.Length < 16) return "";
        using (var cmd = new SqlCommand(@"
            SELECT TOP 1 UsuarioLogin FROM dbo.LegalTokensAgendaMovil WHERE Token = @T AND Activo = 1;
            UPDATE dbo.LegalTokensAgendaMovil SET UltimoAcceso = GETUTCDATE() WHERE Token = @T AND Activo = 1;", con))
        {
            cmd.Parameters.AddWithValue("@T", token);
            object val = cmd.ExecuteScalar();
            return val != null && val != DBNull.Value ? Convert.ToString(val).Trim() : "";
        }
    }

    private sealed class UsuarioFeedCtx
    {
        public string UsuarioLogin = "";
        public bool Autorizado = false;
        public bool EsAdmin = false;
        public List<int> ResponsableIds = new List<int>();
        public List<string> Nombres = new List<string>();
        public List<string> Correos = new List<string>();
    }

    private static void RevocarToken(SqlConnection con, string usuario)
    {
        using (var cmd = new SqlCommand("UPDATE dbo.LegalTokensAgendaMovil SET Activo = 0 WHERE UsuarioLogin = @U", con))
        {
            cmd.Parameters.AddWithValue("@U", usuario);
            cmd.ExecuteNonQuery();
        }
    }

    private static UsuarioFeedCtx ResolverYValidarUsuarioLegal(SqlConnection con, string usuarioLogin)
    {
        var ctx = new UsuarioFeedCtx { UsuarioLogin = (usuarioLogin ?? "").Trim() };
        if (string.IsNullOrEmpty(ctx.UsuarioLogin)) return ctx;

        var nombresSet = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var correosSet = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var respIdsSet = new HashSet<int>();
        nombresSet.Add(ctx.UsuarioLogin);

        bool crmEncontrado = false;
        bool crmActivo = false;
        bool crmTieneAccesoLegal = false;
        int idTipo = 0;
        string tipoDesc = "";

        var csCrm = ConfigurationManager.ConnectionStrings["TFacturacionConnectionString1"];
        if (csCrm != null && !string.IsNullOrWhiteSpace(csCrm.ConnectionString))
        {
            try
            {
                using (var conCrm = new SqlConnection(csCrm.ConnectionString))
                {
                    conCrm.Open();
                    using (var cmdU = new SqlCommand(@"
                        SELECT TOP 1 ISNULL(u.usu_estado,''), ISNULL(u.usu_nombre,''), ISNULL(u.idTipoUsuario,0),
                               ISNULL(t.descripcion,''), ISNULL(t.estado,'true')
                        FROM dbo.Usuario u
                        LEFT JOIN dbo.USUARIOTIPO t ON t.idTipoUsuario = u.idTipoUsuario
                        WHERE UPPER(LTRIM(RTRIM(u.usu_userName))) = UPPER(@U)", conCrm))
                    {
                        cmdU.Parameters.AddWithValue("@U", ctx.UsuarioLogin);
                        using (var r = cmdU.ExecuteReader())
                        {
                            if (r.Read())
                            {
                                crmEncontrado = true;
                                string est = Convert.ToString(r[0]).Trim().ToUpperInvariant();
                                string nom = Convert.ToString(r[1]).Trim();
                                idTipo = Convert.ToInt32(r[2]);
                                tipoDesc = Convert.ToString(r[3]).Trim().ToUpperInvariant();
                                string tipoEst = Convert.ToString(r[4]).Trim().ToUpperInvariant();
                                crmActivo = (est == "A") && (tipoEst != "FALSE" && tipoEst != "0");
                                if (!string.IsNullOrEmpty(nom)) nombresSet.Add(nom);
                                if (tipoDesc.Contains("ADMIN")) ctx.EsAdmin = true;
                            }
                        }
                    }

                    if (crmEncontrado && crmActivo)
                    {
                        if (ctx.EsAdmin || string.Equals(ctx.UsuarioLogin, "ADMIN", StringComparison.OrdinalIgnoreCase))
                        {
                            crmTieneAccesoLegal = true;
                        }
                        else if (idTipo > 0)
                        {
                            using (var cmdP = new SqlCommand(@"
                                IF OBJECT_ID('dbo.MENU','U') IS NOT NULL AND OBJECT_ID('dbo.PERFILES','U') IS NOT NULL
                                BEGIN
                                    IF EXISTS (SELECT 1 FROM dbo.MENU WHERE UPPER(ISNULL(url,'')) LIKE '%/LEGAL/%' OR UPPER(ISNULL(descripcion,'')) LIKE '%LEGAL%')
                                        SELECT CASE WHEN EXISTS (
                                            SELECT 1 FROM dbo.PERFILES p
                                            INNER JOIN dbo.MENU m ON m.idMenu = p.idMenu
                                            WHERE p.idPerfil = @P AND (UPPER(ISNULL(m.url,'')) LIKE '%/LEGAL/%' OR UPPER(ISNULL(m.descripcion,'')) LIKE '%LEGAL%')
                                        ) THEN 1 ELSE 0 END
                                    ELSE SELECT 1
                                END
                                ELSE SELECT 1", conCrm))
                            {
                                cmdP.Parameters.AddWithValue("@P", idTipo);
                                crmTieneAccesoLegal = Convert.ToInt32(cmdP.ExecuteScalar()) == 1;
                            }
                        }
                    }
                }
            }
            catch
            {
                // Si la BD CRM externa no responde temporalmente, no otorgar acceso sin validar si ya se sabe que está bloqueado.
                crmEncontrado = false;
            }
        }

        if (crmEncontrado && (!crmActivo || !crmTieneAccesoLegal))
            return ctx;

        if (string.Equals(ctx.UsuarioLogin, "ADMIN", StringComparison.OrdinalIgnoreCase))
            ctx.EsAdmin = true;

        try
        {
            using (var cmdPerf = new SqlCommand(@"
                IF OBJECT_ID('dbo.LegalPerfilesUsuario','U') IS NOT NULL
                    SELECT TOP 1 ISNULL(NombreVisible,'') FROM dbo.LegalPerfilesUsuario WHERE UsuarioLogin = @U", con))
            {
                cmdPerf.Parameters.AddWithValue("@U", ctx.UsuarioLogin);
                object v = cmdPerf.ExecuteScalar();
                string nv = v != null && v != DBNull.Value ? Convert.ToString(v).Trim() : "";
                if (!string.IsNullOrEmpty(nv)) nombresSet.Add(nv);
            }
        }
        catch { }

        try
        {
            using (var cmdOa = new SqlCommand(@"
                IF OBJECT_ID('dbo.LegalCuentasOAuth','U') IS NOT NULL
                    SELECT ISNULL(CorreoVinculado,''), ISNULL(NombreVinculado,'')
                    FROM dbo.LegalCuentasOAuth
                    WHERE UsuarioLogin = @U AND ISNULL(Activo,0) = 1", con))
            {
                cmdOa.Parameters.AddWithValue("@U", ctx.UsuarioLogin);
                using (var r = cmdOa.ExecuteReader())
                {
                    while (r.Read())
                    {
                        string c = Convert.ToString(r[0]).Trim();
                        string n = Convert.ToString(r[1]).Trim();
                        if (!string.IsNullOrEmpty(c)) correosSet.Add(c);
                        if (!string.IsNullOrEmpty(n)) nombresSet.Add(n);
                    }
                }
            }
        }
        catch { }

        bool tieneRespInactivoSinActivo = false;
        try
        {
            using (var cmdR = new SqlCommand(@"
                IF OBJECT_ID('dbo.LegalResponsables','U') IS NOT NULL
                    SELECT ResponsableId, LTRIM(RTRIM(ISNULL(Nombre,''))), LTRIM(RTRIM(ISNULL(Correo,''))), ISNULL(Activo,1)
                    FROM dbo.LegalResponsables", con))
            using (var r = cmdR.ExecuteReader())
            {
                while (r.Read())
                {
                    int rid = r.GetInt32(0);
                    string rnom = r.GetString(1);
                    string rcor = r.GetString(2);
                    bool ract = Convert.ToBoolean(r[3]);
                    bool coincide = (!string.IsNullOrEmpty(rnom) && nombresSet.Contains(rnom))
                                 || (!string.IsNullOrEmpty(rcor) && correosSet.Contains(rcor));
                    if (!coincide) continue;
                    if (ract)
                    {
                        respIdsSet.Add(rid);
                        if (!string.IsNullOrEmpty(rnom)) nombresSet.Add(rnom);
                        if (!string.IsNullOrEmpty(rcor)) correosSet.Add(rcor);
                    }
                    else
                    {
                        tieneRespInactivoSinActivo = true;
                    }
                }
            }
        }
        catch { }

        if (tieneRespInactivoSinActivo && respIdsSet.Count == 0 && !ctx.EsAdmin)
            return ctx;

        ctx.Autorizado = !crmEncontrado || (crmActivo && crmTieneAccesoLegal);
        ctx.ResponsableIds.AddRange(respIdsSet);
        ctx.Nombres.AddRange(nombresSet);
        ctx.Correos.AddRange(correosSet);
        return ctx;
    }

    private static bool CoincideListaCorreos(string lista, List<string> correosUsuario)
    {
        if (string.IsNullOrWhiteSpace(lista) || correosUsuario == null || correosUsuario.Count == 0) return false;
        string lower = lista.ToLowerInvariant();
        foreach (string c in correosUsuario)
        {
            if (!string.IsNullOrWhiteSpace(c) && lower.Contains(c.Trim().ToLowerInvariant()))
                return true;
        }
        return false;
    }

    private static bool CoincideNombre(string valor, List<string> nombresUsuario)
    {
        if (string.IsNullOrWhiteSpace(valor) || nombresUsuario == null || nombresUsuario.Count == 0) return false;
        string v = valor.Trim();
        foreach (string n in nombresUsuario)
        {
            if (!string.IsNullOrWhiteSpace(n) && string.Equals(v, n.Trim(), StringComparison.OrdinalIgnoreCase))
                return true;
        }
        return false;
    }

    private static string ConstruirFeedIcs(SqlConnection con, UsuarioFeedCtx uCtx)
    {
        var sb = new StringBuilder();
        sb.Append("BEGIN:VCALENDAR\r\n");
        sb.Append("VERSION:2.0\r\n");
        sb.Append("PRODID:-//Numeros - Asesoria Legal y Tributaria//Area Legal//ES\r\n");
        sb.Append("CALSCALE:GREGORIAN\r\n");
        sb.Append("METHOD:PUBLISH\r\n");
        sb.Append("X-WR-CALNAME:Números - Asesoría Legal y Tributaria\r\n");
        sb.Append("X-WR-CALDESC:Audiencias, plazos, vencimientos y tareas legales\r\n");
        sb.Append("REFRESH-INTERVAL;VALUE=DURATION:PT30M\r\n");
        sb.Append("X-PUBLISHED-TTL:PT30M\r\n");

        bool tieneColUsuRegEv = false;
        using (var cmdC = new SqlCommand("SELECT CASE WHEN COL_LENGTH('dbo.Legal_CalendarioEventos','UsuarioRegistro') IS NOT NULL THEN 1 ELSE 0 END", con))
            tieneColUsuRegEv = Convert.ToInt32(cmdC.ExecuteScalar()) == 1;

        // 1. Eventos del Calendario Legal (filtrados por propietario, titular/suplente asignado o compartido autorizado)
        string sqlEv = @"
            SELECT IdEvento, ISNULL(Titulo,''), ISNULL(CodigoExpediente,''), ISNULL(TipoActuacion,''),
                   FechaEvento, ISNULL(HoraInicio,9), ISNULL(HoraFin,10),
                   ISNULL(HoraInicioTexto,''), ISNULL(HoraFinTexto,''),
                   ISNULL(Modalidad,''), ISNULL(EnlaceODireccion,''),
                   ISNULL(IdResponsableTitular,0), ISNULL(IdResponsableSuplente,0),
                   ISNULL(CorreosInvitados,''), " + (tieneColUsuRegEv ? "ISNULL(UsuarioRegistro,'')" : "''") + @"
            FROM dbo.Legal_CalendarioEventos
            WHERE FechaEvento >= DATEADD(DAY, -30, GETDATE()) AND FechaEvento <= DATEADD(DAY, 365, GETDATE())
            ORDER BY FechaEvento ASC";

        using (var cmd = new SqlCommand(sqlEv, con))
        using (var r = cmd.ExecuteReader())
        {
            while (r.Read())
            {
                int idTit = r.GetInt32(11);
                int idSup = r.GetInt32(12);
                string invitados = r.GetString(13);
                string usuReg = r.GetString(14);

                bool permitido = uCtx.EsAdmin
                    || uCtx.ResponsableIds.Contains(idTit)
                    || uCtx.ResponsableIds.Contains(idSup)
                    || string.Equals(usuReg.Trim(), uCtx.UsuarioLogin, StringComparison.OrdinalIgnoreCase)
                    || CoincideListaCorreos(invitados, uCtx.Correos);

                if (!permitido) continue;

                int id = r.GetInt32(0);
                string titulo = r.GetString(1);
                string codExp = r.GetString(2);
                string tipoAct = r.GetString(3);
                DateTime fec = r.GetDateTime(4).Date;
                string hIni = !string.IsNullOrWhiteSpace(r.GetString(7)) ? r.GetString(7) : (r.GetInt32(5).ToString("00") + ":00");
                string hFin = !string.IsNullOrWhiteSpace(r.GetString(8)) ? r.GetString(8) : (r.GetInt32(6).ToString("00") + ":00");
                string mod = r.GetString(9);
                string lugar = r.GetString(10);

                DateTime dtIni = CombinarFechaHora(fec, hIni);
                DateTime dtFin = CombinarFechaHora(fec, hFin);
                if (dtFin <= dtIni) dtFin = dtIni.AddHours(1);

                sb.Append("BEGIN:VEVENT\r\n");
                sb.Append("UID:legal-ev-" + id + "@numerosone.local\r\n");
                sb.Append("DTSTAMP:" + DateTime.UtcNow.ToString("yyyyMMddTHHmmssZ") + "\r\n");
                sb.Append("DTSTART:" + dtIni.ToString("yyyyMMddTHHmmss") + "\r\n");
                sb.Append("DTEND:" + dtFin.ToString("yyyyMMddTHHmmss") + "\r\n");
                sb.Append("SUMMARY:" + EscIcs((string.IsNullOrEmpty(codExp) ? "" : "[" + codExp + "] ") + titulo) + "\r\n");
                sb.Append("DESCRIPTION:" + EscIcs("Tipo: " + tipoAct + (string.IsNullOrEmpty(mod) ? "" : " · Modalidad: " + mod)) + "\r\n");
                if (!string.IsNullOrEmpty(lugar))
                    sb.Append("LOCATION:" + EscIcs(lugar) + "\r\n");
                sb.Append("BEGIN:VALARM\r\nACTION:DISPLAY\r\nDESCRIPTION:Recordatorio Área Legal\r\nTRIGGER:-PT30M\r\nEND:VALARM\r\n");
                sb.Append("END:VEVENT\r\n");
            }
        }

        bool tieneColUsuRegTar = false;
        using (var cmdCt = new SqlCommand("SELECT CASE WHEN COL_LENGTH('dbo.LegalTareas','UsuarioRegistro') IS NOT NULL THEN 1 ELSE 0 END", con))
            tieneColUsuRegTar = Convert.ToInt32(cmdCt.ExecuteScalar()) == 1;

        // 2. Tareas pendientes con fecha límite (filtradas por responsable, creador o expediente asignado)
        string sqlTar = @"
            SELECT t.TareaId, ISNULL(t.Titulo,''), ISNULL(t.Responsable,''), ISNULL(t.Prioridad,''),
                   ISNULL(t.Estado,''), t.FechaLimite, ISNULL(e.CodigoIdentificador,''),
                   ISNULL(e.AbogadaResponsable,''), " + (tieneColUsuRegTar ? "ISNULL(t.UsuarioRegistro,'')" : "''") + @"
            FROM dbo.LegalTareas t
            LEFT JOIN dbo.LegalExpedientes e ON e.ExpedienteId = t.ExpedienteId
            WHERE t.FechaLimite IS NOT NULL
              AND UPPER(ISNULL(t.Estado,'')) NOT IN ('COMPLETADA','CERRADA','CANCELADA')
              AND t.FechaLimite >= DATEADD(DAY, -15, CAST(GETDATE() AS DATE))
            ORDER BY t.FechaLimite ASC";

        using (var cmd = new SqlCommand(sqlTar, con))
        using (var r = cmd.ExecuteReader())
        {
            while (r.Read())
            {
                string resp = r.GetString(2);
                string abogExp = r.GetString(7);
                string usuRegT = r.GetString(8);

                bool permitidoT = uCtx.EsAdmin
                    || CoincideNombre(resp, uCtx.Nombres)
                    || CoincideNombre(abogExp, uCtx.Nombres)
                    || string.Equals(usuRegT.Trim(), uCtx.UsuarioLogin, StringComparison.OrdinalIgnoreCase);

                if (!permitidoT) continue;

                int id = r.GetInt32(0);
                string titulo = r.GetString(1);
                string prio = r.GetString(3);
                string est = r.GetString(4);
                DateTime fl = r.GetDateTime(5).Date;
                string cod = r.GetString(6);

                sb.Append("BEGIN:VEVENT\r\n");
                sb.Append("UID:legal-tar-" + id + "@numerosone.local\r\n");
                sb.Append("DTSTAMP:" + DateTime.UtcNow.ToString("yyyyMMddTHHmmssZ") + "\r\n");
                sb.Append("DTSTART;VALUE=DATE:" + fl.ToString("yyyyMMdd") + "\r\n");
                sb.Append("DTEND;VALUE=DATE:" + fl.AddDays(1).ToString("yyyyMMdd") + "\r\n");
                sb.Append("SUMMARY:" + EscIcs("Tarea: " + titulo + (string.IsNullOrEmpty(cod) ? "" : " (" + cod + ")")) + "\r\n");
                sb.Append("DESCRIPTION:" + EscIcs("Responsable: " + resp + " · Prioridad: " + prio + " · Estado: " + est) + "\r\n");
                sb.Append("BEGIN:VALARM\r\nACTION:DISPLAY\r\nDESCRIPTION:Vencimiento de tarea legal\r\nTRIGGER:-PT60M\r\nEND:VALARM\r\n");
                sb.Append("END:VEVENT\r\n");
            }
        }

        sb.Append("END:VCALENDAR\r\n");
        return sb.ToString();
    }

    private static DateTime CombinarFechaHora(DateTime f, string hhmm)
    {
        int h = 9, m = 0;
        var p = (hhmm ?? "").Split(':');
        if (p.Length >= 1) int.TryParse(p[0], out h);
        if (p.Length >= 2) int.TryParse(p[1], out m);
        h = Math.Max(0, Math.Min(23, h));
        m = Math.Max(0, Math.Min(59, m));
        return new DateTime(f.Year, f.Month, f.Day, h, m, 0);
    }

    private static string EscIcs(string s)
    {
        return (s ?? "").Replace("\\", "\\\\").Replace("\r\n", "\\n").Replace("\n", "\\n").Replace(";", "\\;").Replace(",", "\\,");
    }

    private static void RegistrarAuditoria(SqlConnection con, HttpContext ctx, string usuario, string accion, string detalle)
    {
        try
        {
            using (var cmd = new SqlCommand(@"
                IF OBJECT_ID('dbo.LegalAuditoria', 'U') IS NOT NULL
                    INSERT INTO dbo.LegalAuditoria (Usuario, Modulo, Accion, Entidad, RegistroId, Detalle, IpCliente)
                    VALUES (@U, 'LEGAL', @A, 'LegalTokensAgendaMovil', 0, @D, @Ip)", con))
            {
                cmd.Parameters.AddWithValue("@U", usuario);
                cmd.Parameters.AddWithValue("@A", accion);
                cmd.Parameters.AddWithValue("@D", detalle ?? "");
                cmd.Parameters.AddWithValue("@Ip", ctx.Request.UserHostAddress ?? "");
                cmd.ExecuteNonQuery();
            }
        }
        catch { }
    }
}
