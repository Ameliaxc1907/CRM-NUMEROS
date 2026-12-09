<%@ Page Title="Área Legal" Language="C#" MasterPageFile="~/Site1.Master" AutoEventWireup="true" CodeBehind="DashboardLegal.aspx.cs" Inherits="AspxMvc.Legal.DashboardLegal" %>
<script runat="server">
    protected override void OnPreInit(EventArgs e)
    {
        Session["modulo"] = "LEGAL";
        base.OnPreInit(e);
    }

    private const string CadenaLegalDash = @"Data Source=68.178.204.190;Initial Catalog=SistemaJuridicoLocal;User ID=numericasoft;Password=NumericaEcuador2026$;Connect Timeout=15;";

    protected string ObtenerGaugeAvanceHtml()
    {
        int totalT = 0, compT = 0, pendT = 0;
        try
        {
            using (var con = new System.Data.SqlClient.SqlConnection(CadenaLegalDash))
            {
                con.Open();
                using (var cmd = new System.Data.SqlClient.SqlCommand(@"
                    SELECT COUNT(*),
                           SUM(CASE WHEN UPPER(ISNULL(Estado,'')) IN ('COMPLETADA','CERRADA') THEN 1 ELSE 0 END),
                           SUM(CASE WHEN UPPER(ISNULL(Estado,'')) NOT IN ('COMPLETADA','CERRADA','CANCELADA') THEN 1 ELSE 0 END)
                    FROM dbo.LegalTareas", con))
                using (var r = cmd.ExecuteReader())
                {
                    if (r.Read())
                    {
                        totalT = r[0] != DBNull.Value ? Convert.ToInt32(r[0]) : 0;
                        compT = r[1] != DBNull.Value ? Convert.ToInt32(r[1]) : 0;
                        pendT = r[2] != DBNull.Value ? Convert.ToInt32(r[2]) : 0;
                    }
                }
            }
        }
        catch { }
        int pct = totalT > 0 ? (int)Math.Round(compT * 100.0 / totalT) : 0;
        double arcLen = 220.0;
        double fillLen = Math.Round((Math.Min(100, Math.Max(0, pct)) / 100.0) * arcLen, 1);
        return
            "<div style='display:flex;flex-direction:column;align-items:center;padding:4px 0 6px;'>" +
            "<svg viewBox='0 0 180 102' style='width:180px;height:102px;'>" +
            "<path d='M 20 90 A 70 70 0 0 1 160 90' fill='none' stroke='#E2E8F0' stroke-width='14' stroke-linecap='round'/>" +
            "<path d='M 20 90 A 70 70 0 0 1 160 90' fill='none' stroke='#084298' stroke-width='14' stroke-linecap='round' stroke-dasharray='" + fillLen.ToString(System.Globalization.CultureInfo.InvariantCulture) + " 220'/>" +
            "<text x='90' y='78' text-anchor='middle' font-size='22' font-weight='800' fill='#0F172A'>" + pct + "%</text>" +
            "<text x='90' y='94' text-anchor='middle' font-size='10' font-weight='600' fill='#64748B'>Avance de tareas</text>" +
            "</svg>" +
            "<div style='display:grid;grid-template-columns:1fr 1fr;gap:8px;width:100%;margin-top:4px;'>" +
            "<div style='background:#EFF6FF;border:1px solid #BFDBFE;border-radius:10px;padding:7px 10px;text-align:center;'>" +
            "<div style='font-size:10.5px;color:#475569;font-weight:600;'>Completadas</div>" +
            "<div style='font-size:15px;font-weight:800;color:#084298;'>" + compT + "</div></div>" +
            "<div style='background:#FFFBEB;border:1px solid #FDE68A;border-radius:10px;padding:7px 10px;text-align:center;'>" +
            "<div style='font-size:10.5px;color:#475569;font-weight:600;'>Por atender</div>" +
            "<div style='font-size:15px;font-weight:800;color:#B45309;'>" + pendT + "</div></div></div></div>";
    }

    protected string ObtenerEmbudoFlujoHtml()
    {
        int sol = 0, ctrRev = 0, ctrFirma = 0, tram = 0;
        try
        {
            using (var con = new System.Data.SqlClient.SqlConnection(CadenaLegalDash))
            {
                con.Open();
                using (var cmd = new System.Data.SqlClient.SqlCommand(@"
                    SELECT
                        (SELECT COUNT(*) FROM dbo.LegalSolicitudes WHERE UPPER(ISNULL(Estado,'')) NOT IN ('FINALIZADA','RECHAZADA','CONVERTIDA')),
                        (SELECT COUNT(*) FROM dbo.LegalContratos WHERE UPPER(ISNULL(EtapaActual,'')) NOT IN ('FIRMA','ARCHIVO','FIRMADO')),
                        (SELECT COUNT(*) FROM dbo.LegalContratos WHERE UPPER(ISNULL(EtapaActual,'')) IN ('FIRMA','APROBACION')),
                        (SELECT COUNT(*) FROM dbo.LegalTramitesPublicos WHERE UPPER(ISNULL(Estado,'')) NOT IN ('FINALIZADO','CERRADO'))", con))
                using (var r = cmd.ExecuteReader())
                {
                    if (r.Read())
                    {
                        sol = Convert.ToInt32(r[0]);
                        ctrRev = Convert.ToInt32(r[1]);
                        ctrFirma = Convert.ToInt32(r[2]);
                        tram = Convert.ToInt32(r[3]);
                    }
                }
            }
        }
        catch { }
        int mx = Math.Max(1, Math.Max(Math.Max(sol, ctrRev), Math.Max(ctrFirma, tram)));
        Func<string, int, string, string, string> bar = (lbl, val, bg, fg) =>
        {
            int h = Math.Max(18, (int)Math.Round(val * 54.0 / mx));
            return "<div style='display:flex;flex-direction:column;justify-content:flex-end;align-items:center;gap:4px;'>" +
                   "<div style='font-size:15px;font-weight:800;color:#0F172A;'>" + val + "</div>" +
                   "<div style='width:100%;height:" + h + "px;border-radius:8px 8px 4px 4px;background:" + bg + ";'></div>" +
                   "<div style='font-size:10.5px;font-weight:700;color:" + fg + ";text-align:center;line-height:1.15;'>" + lbl + "</div></div>";
        };
        return "<div style='display:grid;grid-template-columns:repeat(4,1fr);gap:8px;align-items:end;height:106px;padding:4px 0 2px;'>" +
               bar("Solicitudes", sol, "#DBEAFE", "#1E40AF") +
               bar("Contratos", ctrRev, "#93C5FD", "#1E3A8A") +
               bar("En Firma", ctrFirma, "#2563EB", "#084298") +
               bar("Trámites", tram, "#0D9488", "#0F766E") +
               "</div>";
    }

    protected string ObtenerAgendaHoyHtml()
    {
        var sb = new System.Text.StringBuilder();
        try
        {
            using (var con = new System.Data.SqlClient.SqlConnection(CadenaLegalDash))
            {
                con.Open();
                string sql = @"
                    SELECT TOP 4 ev.IdEvento, ISNULL(ev.Titulo,''), ISNULL(ev.TipoActuacion,''), ISNULL(ev.CodigoExpediente,''),
                           ev.FechaEvento, ISNULL(ev.HoraInicioTexto, RIGHT('0' + CAST(ISNULL(ev.HoraInicio,9) AS VARCHAR(2)), 2) + ':00') AS HoraTxt,
                           ISNULL(ev.Modalidad,'NINGUNA') AS Modalidad, ISNULL(ev.EnlaceODireccion,'') AS Enlace
                    FROM dbo.Legal_CalendarioEventos ev
                    WHERE ev.FechaEvento >= CAST(DATEADD(HOUR, -5, GETUTCDATE()) AS DATE)
                      AND UPPER(ISNULL(ev.EstadoEvento,'')) NOT IN ('CUMPLIDO','CANCELADO')
                    ORDER BY ev.FechaEvento ASC, ISNULL(ev.HoraInicio,9) ASC";
                using (var cmd = new System.Data.SqlClient.SqlCommand(sql, con))
                using (var r = cmd.ExecuteReader())
                {
                    int n = 0;
                    while (r.Read())
                    {
                        n++;
                        string tit = Convert.ToString(r[1]);
                        string tipo = Convert.ToString(r[2]);
                        string cod = Convert.ToString(r[3]);
                        DateTime fec = Convert.ToDateTime(r[4]);
                        string hora = Convert.ToString(r[5]);
                        string mod = Convert.ToString(r[6]).ToUpperInvariant();
                        string enl = Convert.ToString(r[7]);
                        bool esVirtual = (mod == "ZOOM" || mod == "TEAMS") && enl.StartsWith("http", StringComparison.OrdinalIgnoreCase);

                        sb.Append("<div style='display:flex;justify-content:space-between;align-items:center;gap:10px;padding:9px 0;border-bottom:1px solid #F1F5F9;'>");
                        sb.Append("<div style='min-width:0;flex:1;'>");
                        sb.Append("<div style='font-size:12.5px;font-weight:700;color:#0F172A;white-space:nowrap;overflow:hidden;text-overflow:ellipsis;'>" + HttpUtility.HtmlEncode(tit) + "</div>");
                        sb.Append("<div style='font-size:11px;color:#64748B;margin-top:2px;'>" + fec.ToString("dd/MM") + " · " + HttpUtility.HtmlEncode(hora) + (string.IsNullOrEmpty(cod) ? "" : (" · " + HttpUtility.HtmlEncode(cod))) + " · " + HttpUtility.HtmlEncode(tipo) + "</div>");
                        sb.Append("</div>");
                        if (esVirtual)
                            sb.Append("<a href='" + HttpUtility.HtmlAttributeEncode(enl) + "' target='_blank' rel='noopener' style='flex-shrink:0;padding:4px 10px;border-radius:9999px;background:#EFF6FF;color:#084298;font-size:11px;font-weight:700;text-decoration:none;border:1px solid #BFDBFE;'>Unirse</a>");
                        else
                            sb.Append("<span style='flex-shrink:0;padding:3px 9px;border-radius:9999px;background:#F8FAFC;color:#475569;font-size:10.5px;font-weight:700;border:1px solid #E2E8F0;'>" + HttpUtility.HtmlEncode(mod == "NINGUNA" ? "Agenda" : mod) + "</span>");
                        sb.Append("</div>");
                    }
                    if (n == 0)
                        sb.Append("<div style='padding:14px 0;text-align:center;color:#64748B;font-size:12px;'>Sin citas o actuaciones próximas.</div>");
                }
            }
        }
        catch
        {
            sb.Append("<div style='padding:10px 0;color:#64748B;font-size:12px;'>No disponible</div>");
        }
        return sb.ToString();
    }

    protected string ObtenerSolicitudesYPapelesHtml()
    {
        var sb = new System.Text.StringBuilder();
        try
        {
            using (var con = new System.Data.SqlClient.SqlConnection(CadenaLegalDash))
            {
                con.Open();
                int totalItems = 0;
                string sqlSol = @"
                    SELECT TOP 2 CodigoSolicitud, Titulo, Estado, CanalOrigen
                    FROM dbo.LegalSolicitudes
                    WHERE UPPER(ISNULL(Estado,'')) NOT IN ('FINALIZADA','RECHAZADA','CONVERTIDA')
                    ORDER BY SolicitudId DESC";
                using (var cmd = new System.Data.SqlClient.SqlCommand(sqlSol, con))
                using (var r = cmd.ExecuteReader())
                {
                    while (r.Read())
                    {
                        totalItems++;
                        sb.Append("<a href='Solicitudes.aspx' style='display:flex;justify-content:space-between;align-items:center;gap:8px;padding:8px 0;border-bottom:1px solid #F1F5F9;text-decoration:none;'>");
                        sb.Append("<div style='min-width:0;flex:1;'><div style='font-size:12.5px;font-weight:700;color:#0F172A;white-space:nowrap;overflow:hidden;text-overflow:ellipsis;'>" + HttpUtility.HtmlEncode(Convert.ToString(r[1])) + "</div>");
                        sb.Append("<div style='font-size:11px;color:#64748B;'>Solicitud · " + HttpUtility.HtmlEncode(Convert.ToString(r[0])) + " (" + HttpUtility.HtmlEncode(Convert.ToString(r[3])) + ")</div></div>");
                        sb.Append("<span style='flex-shrink:0;padding:2px 8px;border-radius:9999px;background:#FEF3C7;color:#B45309;font-size:10.5px;font-weight:700;'>" + HttpUtility.HtmlEncode(Convert.ToString(r[2])) + "</span>");
                        sb.Append("</a>");
                    }
                }

                string sqlDoc = @"
                    SELECT TOP 3 d.AsuntoId, d.DocumentoRequerido, ISNULL(d.TerceroNombre,'Tercero'), d.FechaInsistir
                    FROM dbo.LegalDocumentosPendientes d
                    WHERE UPPER(ISNULL(d.Estado,'PENDIENTE')) = 'PENDIENTE'
                    ORDER BY ISNULL(d.FechaInsistir, '2099-12-31') ASC";
                using (var cmd = new System.Data.SqlClient.SqlCommand(sqlDoc, con))
                using (var r = cmd.ExecuteReader())
                {
                    while (r.Read())
                    {
                        totalItems++;
                        int asuId = Convert.ToInt32(r[0]);
                        string fIns = r[3] != DBNull.Value ? Convert.ToDateTime(r[3]).ToString("dd/MM") : "Pronto";
                        sb.Append("<a href='FichaAsunto.aspx?id=EXP-" + asuId + "' style='display:flex;justify-content:space-between;align-items:center;gap:8px;padding:8px 0;border-bottom:1px solid #F1F5F9;text-decoration:none;'>");
                        sb.Append("<div style='min-width:0;flex:1;'><div style='font-size:12.5px;font-weight:700;color:#0F172A;white-space:nowrap;overflow:hidden;text-overflow:ellipsis;'>" + HttpUtility.HtmlEncode(Convert.ToString(r[1])) + "</div>");
                        sb.Append("<div style='font-size:11px;color:#64748B;'>Por recibir de " + HttpUtility.HtmlEncode(Convert.ToString(r[2])) + "</div></div>");
                        sb.Append("<span style='flex-shrink:0;padding:2px 8px;border-radius:9999px;background:#EFF6FF;color:#1D4ED8;font-size:10.5px;font-weight:700;'>Insistir " + fIns + "</span>");
                        sb.Append("</a>");
                    }
                }

                if (totalItems == 0)
                    sb.Append("<div style='padding:14px 0;text-align:center;color:#64748B;font-size:12px;'>Sin solicitudes ni papeles pendientes por insistir.</div>");
            }
        }
        catch
        {
            sb.Append("<div style='padding:10px 0;color:#64748B;font-size:12px;'>No disponible</div>");
        }
        return sb.ToString();
    }
</script>

<asp:Content ID="Content1" ContentPlaceHolderID="head" runat="server">
    <link href="LegalTypography.css" rel="stylesheet" />
    <script src="https://cdn.jsdelivr.net/npm/sweetalert2@11"></script>
    <script src="LegalSwalFix.js"></script>
    <script src="https://cdn.jsdelivr.net/npm/chart.js"></script>
    <style>
        .legal-container {
            padding: 16px 20px 22px;
            background: #F8FAFC;
            max-width: 100%;
            margin: 0 auto;
            font-family: 'Segoe UI', system-ui, -apple-system, sans-serif;
        }

        
        .legal-container .rfdSelect,
        .legal-container select {
            width: auto !important;
            min-width: 140px;
            display: inline-flex !important;
        }

        /* ===== TOPBAR  */
        .legal-topbar {
            display: flex;
            justify-content: space-between;
            align-items: center;
            margin-bottom: 20px;
            flex-wrap: wrap;
            gap: 14px;
        }
        .legal-topbar-left h1 {
            font-size: 1.65rem;
            font-weight: 800;
            color: #0F315F;
            margin: 0 0 2px 0;
            letter-spacing: -0.02em;
        }
        .legal-topbar-left p {
            font-size: 0.86rem;
            color: #64748b;
            margin: 0;
            font-weight: 500;
        }
        .legal-topbar-right {
            display: flex;
            align-items: center;
            gap: 12px;
        }
        .select-filter {
            border: 1px solid #cbd5e1;
            border-radius: 9999px;
            padding: 8px 16px;
            font-size: 0.84rem;
            color: #0F315F;
            background: #ffffff;
            cursor: pointer;
            font-weight: 700;
            box-shadow: 0 2px 6px rgba(15, 49, 95, 0.05);
            outline: none;
        }
        .legal-bell-btn {
            position: relative;
            width: 40px;
            height: 40px;
            border-radius: 9999px;
            border: 1px solid #cbd5e1;
            background: #ffffff;
            display: inline-flex;
            align-items: center;
            justify-content: center;
            color: #0F315F;
            cursor: pointer;
            box-shadow: 0 2px 6px rgba(15, 49, 95, 0.05);
        }
        .legal-bell-dot {
            position: absolute;
            top: 6px;
            right: 7px;
            width: 8px;
            height: 8px;
            background: #ef4444;
            border-radius: 50%;
            border: 1.5px solid #ffffff;
        }
        @keyframes legalBellPulse {
            0% { transform: scale(1); box-shadow: 0 0 0 0 rgba(239, 68, 68, 0.7); }
            70% { transform: scale(1.08); box-shadow: 0 0 0 7px rgba(239, 68, 68, 0); }
            100% { transform: scale(1); box-shadow: 0 0 0 0 rgba(239, 68, 68, 0); }
        }
        .legal-bell-badge {
            position: absolute;
            top: -6px;
            right: -6px;
            min-width: 19px;
            height: 19px;
            padding: 0 5px;
            border-radius: 999px;
            background: #ef4444;
            color: #ffffff;
            font-size: 11px;
            font-weight: 800;
            line-height: 19px;
            text-align: center;
            border: 2px solid #ffffff;
            box-sizing: border-box;
            animation: legalBellPulse 1.6s infinite;
        }
        .legal-bell-badge.is-seen {
            animation: none;
            background: #94a3b8;
        }
        .legal-profile-chip {
            display: inline-flex;
            align-items: center;
            gap: 12px;
        }
        .legal-profile-avatar {
            width: 46px;
            height: 46px;
            min-width: 46px;
            min-height: 46px;
            flex-shrink: 0;
            border-radius: 50%;
            border: 2px solid #ffffff;
            background: linear-gradient(135deg, #2563eb, #1d4ed8);
            color: #ffffff;
            font-weight: 700;
            font-size: 0.92rem;
            display: inline-flex;
            align-items: center;
            justify-content: center;
            box-shadow: 0 3px 10px rgba(37, 99, 235, 0.22);
        }
        .legal-profile-info {
            display: flex;
            flex-direction: column;
            line-height: 1.25;
            white-space: nowrap;
        }
        .legal-profile-name {
            font-size: 0.88rem;
            font-weight: 700;
            color: #0f172a;
        }
        .legal-profile-role {
            font-size: 0.75rem;
            color: #64748b;
            font-weight: 500;
        }
        .legal-dropdown-wrap {
            position: relative;
            display: inline-flex;
            align-items: center;
        }
        .legal-bell-btn:hover {
            background: #f8fafc;
            border-color: #cbd5e1;
        }
        .legal-profile-chip {
            cursor: pointer;
            padding: 5px 14px 5px 6px;
            border-radius: 999px;
            border: 1px solid transparent;
            transition: background .15s, border-color .15s;
            user-select: none;
        }
        .legal-profile-chip:hover,
        .legal-profile-chip.is-open {
            background: #ffffff;
            border-color: #e2e8f0;
            box-shadow: 0 2px 8px rgba(15, 23, 42, 0.06);
        }
        .legal-profile-caret {
            color: #64748b;
            font-size: 11px;
            margin-left: 2px;
        }
        .legal-popover {
            display: none;
            position: absolute;
            top: calc(100% + 10px);
            right: 0;
            width: 265px;
            background: #ffffff;
            border: 1px solid #e2e8f0;
            border-radius: 14px;
            box-shadow: 0 18px 40px rgba(15, 23, 42, 0.14);
            z-index: 9990;
            overflow: hidden;
        }
        .legal-popover.open { display: block; }
        .legal-popover-head {
            padding: 13px 15px;
            background: linear-gradient(135deg, #f8fbff, #eff6ff);
            border-bottom: 1px solid #e2e8f0;
            display: flex;
            align-items: center;
            gap: 10px;
        }
        .legal-popover-title {
            font-size: 13px;
            font-weight: 800;
            color: #0b3352;
        }
        .legal-popover-sub {
            font-size: 11.5px;
            color: #16a34a;
            font-weight: 600;
        }
        .legal-popover-list {
            padding: 6px;
        }
        .legal-menu-item {
            display: flex;
            align-items: center;
            gap: 10px;
            padding: 9px 11px;
            border-radius: 9px;
            font-size: 13px;
            font-weight: 600;
            color: #1e293b;
            cursor: pointer;
            text-decoration: none;
            transition: background .12s, color .12s;
            user-select: none;
        }
        .legal-menu-item:hover {
            background: #eff6ff;
            color: #1d4ed8;
        }
        .legal-menu-sep {
            height: 1px;
            background: #f1f5f9;
            margin: 5px 8px;
        }
        .legal-notif-item {
            display: flex;
            align-items: flex-start;
            gap: 9px;
            padding: 10px 12px;
            margin-bottom: 6px;
            border-radius: 10px;
            border: 1px solid #cbd5e1;
            background: #e2e8f0;
            font-size: 12.5px;
            color: #1e293b;
            cursor: pointer;
            transition: background .15s, border-color .15s;
        }
        .legal-notif-item:hover { background: #cbd5e1; border-color: #94a3b8; }
        .legal-notif-item.is-read { background: #ffffff; border-color: #f1f5f9; color: #475569; }
        .legal-notif-item.is-read:hover { background: #f8fafc; }
        .legal-notif-dot {
            width: 8px;
            height: 8px;
            border-radius: 50%;
            margin-top: 5px;
            flex-shrink: 0;
        }
        .legal-notif-close {
            width: 20px; height: 20px; border-radius: 999px; flex-shrink: 0;
            display: inline-flex; align-items: center; justify-content: center;
            font-size: 11px; font-weight: 700; color: #64748b; cursor: pointer;
            transition: background .12s, color .12s;
        }
        .legal-notif-close:hover { background: #cbd5e1; color: #0f172a; }
        .legal-notif-actions {
            display: flex; justify-content: space-between; align-items: center; gap: 8px;
            padding: 9px 14px; background: #F8FAFC; border-bottom: 1px solid #E2E8F0;
        }
        .legal-notif-act-btn {
            font-size: 11.5px; font-weight: 700; color: #0A54A9; cursor: pointer;
            padding: 4px 10px; border-radius: 9999px; user-select: none; transition: background .12s;
        }
        .legal-notif-act-btn:hover { background: #E0F2FE; }
        .legal-notif-act-btn--muted { color: #64748B; }
        .legal-notif-act-btn--muted:hover { background: #E2E8F0; color: #0F172A; }
        .legal-notif-empty {
            text-align: center; padding: 26px 18px;
        }
        .legal-notif-empty-ic {
            width: 40px; height: 40px; border-radius: 9999px; margin: 0 auto 10px;
            background: #ECFDF5; border: 1px solid #A7F3D0; color: #059669;
            display: inline-flex; align-items: center; justify-content: center;
        }
        .legal-notif-empty-tit { font-size: 13.5px; font-weight: 800; color: #0F172A; }
        .legal-notif-empty-sub { font-size: 12px; color: #64748B; margin-top: 3px; }
        .legal-notif-footer-btn {
            display: flex; align-items: center; justify-content: center; gap: 6px;
            margin: 6px 8px 8px; padding: 9px 12px; border-radius: 10px;
            background: #F8FAFC; border: 1px solid #E2E8F0; color: #0A54A9;
            font-size: 12.5px; font-weight: 700; cursor: pointer; transition: all .14s;
        }
        .legal-notif-footer-btn:hover { background: #0A54A9; border-color: #0A54A9; color: #FFFFFF; }
        .legal-profile-modal-bg {
            display: none;
            position: fixed;
            top: 0; left: 0; right: 0; bottom: 0;
            background: linear-gradient(135deg, rgba(15, 23, 42, .58) 0%, rgba(11, 51, 82, .72) 100%);
            backdrop-filter: blur(4px);
            -webkit-backdrop-filter: blur(4px);
            z-index: 99999;
            align-items: center;
            justify-content: center;
        }
        .legal-profile-modal-bg.open { display: flex; }
        .legal-profile-modal {
            background: #fff;
            border-radius: 16px;
            width: 92%;
            max-width: 390px;
            padding: 22px 24px;
            box-shadow: 0 24px 48px rgba(15, 23, 42, .3);
            border: 1px solid #e2e8f0;
        }
        .legal-profile-modal h3 { margin: 0 0 14px; font-size: 16px; font-weight: 800; color: #0b3352; }
        .legal-profile-modal label { display: block; font-size: 12px; font-weight: 700; color: #475569; margin: 10px 0 4px; }
        .legal-profile-modal input {
            width: 100% !important; box-sizing: border-box !important; padding: 9px 11px !important;
            border: 1px solid #cbd5e1 !important; border-radius: 9px !important; font-size: 13px !important;
            background: #fff !important; color: #0f172a !important; box-shadow: none !important;
            font-family: inherit !important;
        }
        .legal-cselect { position: relative; width: 100%; user-select: none; }
        .legal-cselect-btn {
            display: flex; align-items: center; justify-content: space-between;
            width: 100%; box-sizing: border-box; padding: 9px 12px;
            border: 1px solid #cbd5e1; border-radius: 9px; font-size: 13px;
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
        .legal-cselect-opt {
            padding: 8px 10px; border-radius: 7px; font-size: 13px; color: #1e293b; cursor: pointer;
        }
        .legal-cselect-opt:hover { background: #eff6ff; color: #1d4ed8; }
        .legal-cselect-opt.active { background: #dbeafe; color: #1d4ed8; font-weight: 700; }
        .legal-pm-actions { display: flex; justify-content: flex-end; gap: 8px; margin-top: 18px; }
        .legal-pm-btn {
            display: inline-flex; align-items: center; justify-content: center;
            padding: 8px 15px; border-radius: 9px; font-size: 13px; font-weight: 700; cursor: pointer; user-select: none;
        }
        .legal-pm-btn--cancel { background: #f1f5f9; color: #475569; border: 1px solid #e2e8f0; }
        .legal-pm-btn--save { background: linear-gradient(135deg, #1d4ed8, #2563eb); color: #fff; }

        /* ===== TARJETAS KPI ===== */
        .kpi-row {
            display: grid;
            grid-template-columns: repeat(4, 1fr);
            gap: 16px;
            margin-bottom: 20px;
        }
        .kpi-card {
            background: #ffffff;
            border-radius: 16px;
            padding: 18px 20px;
            border: 1.5px solid #e2e8f0;
            box-shadow: 0 4px 14px rgba(15, 23, 42, 0.04);
            display: flex;
            justify-content: space-between;
            align-items: flex-start;
            gap: 12px;
            transition: transform 0.15s ease, box-shadow 0.15s ease;
        }
        .kpi-card--green {
            background: linear-gradient(135deg, #0F315F 0%, #0A54A9 100%);
            border-color: #0A54A9;
            box-shadow: 0 10px 24px rgba(15, 49, 95, 0.22);
        }
        .kpi-card--green .kpi-label { color: #BAE6FD !important; }
        .kpi-card--green .kpi-value { color: #FFFFFF !important; }
        .kpi-card--green .kpi-sub,
        .kpi-card--green .kpi-sub.success { color: #E0F2FE !important; }
        .kpi-card--green .kpi-icon.green {
            background: rgba(255, 255, 255, 0.16);
            border: 1px solid rgba(255, 255, 255, 0.28);
            color: #FFFFFF;
            box-shadow: none;
        }
        .kpi-card--amber { border-color: #FDE68A; }
        .kpi-card--amber .kpi-value { color: #B45309; }
        .kpi-card--red { border-color: #FECACA; }
        .kpi-card--blue { border-color: #BFDBFE; }
        .kpi-card--blue .kpi-value { color: #0A54A9; }
        .kpi-card:hover {
            transform: translateY(-2px);
            box-shadow: 0 10px 24px rgba(15, 49, 95, 0.10);
        }
        .kpi-icon {
            width: 40px;
            height: 40px;
            border-radius: 9999px;
            display: inline-flex;
            align-items: center;
            justify-content: center;
            flex-shrink: 0;
        }
        .kpi-icon svg {
            width: 19px;
            height: 19px;
            stroke: currentColor;
            stroke-width: 2;
            fill: none;
            stroke-linecap: round;
            stroke-linejoin: round;
        }
        .kpi-icon.green { background: #dcfce7; color: #15803d; }
        .kpi-icon.amber { background: #FFFBEB; color: #D97706; }
        .kpi-icon.red { background: #FEF2F2; color: #DC2626; }
        .kpi-icon.blue { background: #EFF6FF; color: #0A54A9; }
        .kpi-card .kpi-label {
            font-size: 0.7rem;
            color: #64748b;
            font-weight: 800;
            text-transform: uppercase;
            letter-spacing: 0.06em;
            margin-bottom: 6px;
        }
        .kpi-card .kpi-value {
            font-size: 2.05rem;
            font-weight: 800;
            color: #0f172a;
            line-height: 1.05;
        }
        .kpi-card .kpi-value.danger { color: #dc2626; }
        .kpi-card .kpi-sub {
            font-size: 0.76rem;
            color: #64748b;
            margin-top: 6px;
            font-weight: 600;
            display: flex;
            align-items: center;
            gap: 4px;
        }
        .kpi-card .kpi-sub.success { color: #16a34a; }
        .kpi-card .kpi-sub.danger { color: #dc2626; }

        /* ===== GRILLA PRINCIPAL  */
        .legal-main-grid {
            display: grid;
            grid-template-columns: 1.55fr 1fr;
            gap: 16px;
            align-items: stretch;
        }
        .legal-right-stack {
            display: flex;
            flex-direction: column;
            gap: 14px;
        }
        .legal-right-stack > .panel-card .panel-card-body {
            justify-content: center;
            padding: 10px 18px 14px;
        }
        .panel-card-pending {
            display: flex;
            flex-direction: column;
        }
        .panel-card-pending .panel-card-body {
            flex: 1;
        }
        .panel-card-footer {
            display: flex;
            justify-content: space-between;
            align-items: center;
            padding: 11px 20px;
            border-top: 1px solid #f1f5f9;
            background: #f8fafc;
            border-radius: 0 0 12px 12px;
            font-size: 0.78rem;
            color: #64748b;
            font-weight: 500;
        }
        .panel-card-footer a {
            color: #2563eb;
            font-weight: 700;
            text-decoration: none;
        }
        .panel-card-footer a:hover {
            text-decoration: underline;
        }

        /* ===== PANEL CARD ===== */
        .panel-card {
            background: #ffffff;
            border-radius: 16px;
            border: 2px solid rgba(15, 49, 95, 0.13);
            box-shadow: 0 10px 28px rgba(15, 49, 95, 0.055);
            overflow: hidden; display: flex; flex-direction: column;
        }
        .panel-card-header {
            padding: 16px 20px 12px;
            display: flex;
            justify-content: space-between;
            align-items: center;
            border-bottom: 1px solid #f1f5f9;
        }
        .panel-card-header h2 {
            font-size: 1rem;
            font-weight: 800;
            color: #0F315F;
            margin: 0;
        }
        .btn-ver-todos {
            font-size: 0.76rem;
            color: #0A54A9;
            background: #EFF6FF;
            border: 1px solid #BFDBFE;
            padding: 5px 12px;
            border-radius: 9999px;
            text-decoration: none;
            font-weight: 700;
            transition: all .14s;
        }
        .btn-ver-todos:hover { background: #0A54A9; border-color: #0A54A9; color: #FFFFFF; text-decoration: none; }
        .panel-card-body { padding: 8px 20px 18px; flex: 1; display: flex; flex-direction: column; }

        /* ===== TABLA PENDIENTES DE ESTA SEMANA ===== */
        .pending-table { width: 100%; border-collapse: collapse; height: auto; }
        .pending-table tbody tr { cursor: pointer; transition: background 0.14s; }
        .pending-table tbody tr:hover td { background: #F4F8FF; }
        .pending-table th {
            font-size: 11px;
            font-weight: 800;
            text-transform: uppercase;
            letter-spacing: .04em;
            color: #64748b;
            padding: 9px 8px 9px 0;
            text-align: left;
            border-bottom: 1px solid #e2e8f0;
        }
        .pending-table td {
            padding: 10px 8px 10px 0;
            font-size: 0.83rem;
            color: #1e293b;
            border-bottom: 1px solid #f1f5f9;
            vertical-align: middle;
        }
        .pending-table tr:last-child td { border-bottom: none; }
        .fecha-dot {
            display: inline-flex;
            align-items: center;
            gap: 7px;
            font-size: 0.8rem;
            color: #334155;
            font-weight: 500;
            white-space: nowrap;
        }
        .dot { width: 8px; height: 8px; border-radius: 50%; display: inline-block; flex-shrink: 0; }
        .dot-red { background: #ea580c; }
        .dot-amber { background: #f59e0b; }
        .dot-crimson { background: #be123c; }
        .dot-green { background: #16a34a; }

        .asunto-title { font-weight: 600; color: #0f172a; line-height: 1.3; }
        .asunto-sub { font-size: 0.76rem; color: #475569; margin-top: 2px; }

        /* ===== BADGES ESTADO ===== */
        .badge-estado {
            display: inline-block;
            padding: 4px 10px;
            border-radius: 6px;
            font-size: 0.74rem;
            font-weight: 600;
            white-space: nowrap;
        }
        .badge-urgente { background: #fee2e2; color: #dc2626; }
        .badge-proceso { background: #fef3c7; color: #b45309; }
        .badge-programado { background: #dbeafe; color: #1d4ed8; }
        .badge-pendiente { background: #f1f5f9; color: #475569; }
        .badge-revision { background: #e0f2fe; color: #0369a1; }
        .badge-activo { background: #dcfce7; color: #15803d; }

        /* ===== ASUNTOS POR PAÍS ===== */
        .country-panel-flex {
            display: flex;
            align-items: center;
            justify-content: space-between;
            gap: 18px;
            padding-top: 6px;
        }
        .chart-donut-wrap {
            position: relative;
            width: 130px;
            height: 130px;
            flex-shrink: 0;
        }
        .chart-donut-center {
            position: absolute;
            top: 50%; left: 50%;
            transform: translate(-50%, -50%);
            text-align: center;
            pointer-events: none;
        }
        .chart-donut-center .num { font-size: 1.65rem; font-weight: 800; color: #0f172a; line-height: 1; }
        .chart-donut-center .lbl { font-size: 0.72rem; color: #64748b; margin-top: 2px; }
        .country-legend { flex: 1; }
        .country-row {
            display: flex;
            justify-content: space-between;
            align-items: center;
            padding: 4px 0;
            font-size: 0.82rem;
        }
        .country-name { display: flex; align-items: center; gap: 8px; color: #334155; }
        .country-num { font-weight: 700; color: #0f172a; }
        .cc { width: 9px; height: 9px; border-radius: 50%; display: inline-block; }

        /* ===== CARGA DE TRABAJO POR ABOGADA ===== */
        .workload-row {
            display: flex;
            align-items: center;
            gap: 12px;
            padding: 5px 0;
        }
        .workload-avatar {
            width: 28px; height: 28px;
            border-radius: 50%;
            display: flex; align-items: center; justify-content: center;
            font-size: 0.7rem;
            font-weight: 700;
            color: #fff;
            flex-shrink: 0;
        }
        .av1 { background: #1e3a8a; }
        .av2 { background: #d97706; }
        .av3 { background: #0f766e; }
        .workload-name { font-size: 0.82rem; color: #1e293b; font-weight: 500; width: 105px; flex-shrink: 0; }
        .workload-bar-wrap { flex: 1; height: 8px; background: #f1f5f9; border-radius: 999px; overflow: hidden; }
        .workload-bar { height: 100%; border-radius: 999px; background: #3b82f6; }
        .workload-num { font-size: 0.82rem; font-weight: 700; color: #0f172a; min-width: 18px; text-align: right; }

        @media (max-width: 768px) {
            .kpi-row { grid-template-columns: repeat(2, 1fr); }
            .legal-main-grid { grid-template-columns: 1fr; }
        }
    </style>
</asp:Content>

<asp:Content ID="Content2" ContentPlaceHolderID="MainContent" runat="server">
<div class="legal-container">

    
    <div class="legal-topbar">
        <div class="legal-topbar-left">
            <h1>Área Legal</h1>
            <p>Resumen general de la firma</p>
        </div>
        <div class="legal-topbar-right">
            <span role="button" tabindex="0" class="select-filter" style="display:inline-flex;align-items:center;gap:6px;cursor:pointer;color:#64748b;font-weight:500;padding:8px 14px;min-width:190px;justify-content:flex-start;" onclick="abrirBuscadorGlobal()" title="Buscar expediente, documento o tarea (Ctrl+K)">🔍 Buscar expediente...</span>
            <a href="Cumplimiento.aspx" class="select-filter" style="display:inline-flex;align-items:center;gap:6px;text-decoration:none;color:#0F315F;font-weight:700;padding:8px 14px;" title="Matriz de Obligaciones y Trámites Públicos">Cumplimiento y Trámites</a>
            <div class="legal-dropdown-wrap">
                <span role="button" tabindex="0" id="btnLegalPeriodo" class="select-filter" style="display:inline-flex;align-items:center;gap:8px;cursor:pointer;user-select:none;padding:8px 14px;" onclick="toggleLegalPopover('popLegalPeriodo', event)">
                    <span><%= HttpUtility.HtmlEncode(PeriodoEtiqueta) %></span>
                    <span style="color:#64748b;font-size:11px;">▾</span>
                </span>
                <div id="popLegalPeriodo" class="legal-popover" style="width:170px;">
                    <div class="legal-popover-list">
                        <div class="legal-menu-item" style="<%= PeriodoActual == "semana" ? "background:#eff6ff;color:#1d4ed8;font-weight:700;" : "" %>" onclick="window.location.href='DashboardLegal.aspx?periodo=semana'">Esta semana</div>
                        <div class="legal-menu-item" style="<%= PeriodoActual == "mes" ? "background:#eff6ff;color:#1d4ed8;font-weight:700;" : "" %>" onclick="window.location.href='DashboardLegal.aspx?periodo=mes'">Este mes</div>
                        <div class="legal-menu-item" style="<%= PeriodoActual == "anio" ? "background:#eff6ff;color:#1d4ed8;font-weight:700;" : "" %>" onclick="window.location.href='DashboardLegal.aspx?periodo=anio'">Este año</div>
                    </div>
                </div>
            </div>
            <div class="legal-dropdown-wrap">
                <span role="button" tabindex="0" id="btnLegalBell" class="legal-bell-btn" title="Notificaciones" onclick="toggleLegalPopover('popLegalNotif', event)">
                    <svg width="18" height="18" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round">
                        <path d="M18 8A6 6 0 0 0 6 8c0 7-3 9-3 9h18s-3-2-3-9"></path>
                        <path d="M13.73 21a2 2 0 0 1-3.46 0"></path>
                    </svg>
                    <% if (TotalNotifSinLeer > 0) { %>
                    <span id="bellBadgeNum" class="legal-bell-badge"><%= TotalNotifSinLeer %></span>
                    <% } %>
                </span>
                <div id="popLegalNotif" class="legal-popover" style="width:350px;border-radius:16px;">
                    <div class="legal-popover-head" style="justify-content:space-between;padding:15px 18px;background:linear-gradient(135deg,#0F315F 0%,#0A54A9 100%);border-bottom:none;">
                        <div>
                            <div class="legal-popover-title" style="color:#FFFFFF;font-size:14px;">Alertas del Área Legal</div>
                            <div class="legal-popover-sub" style="color:#BAE6FD;font-weight:500;">Resumen actual del estudio</div>
                        </div>
                        <span id="lblNotifUnreadCount" style="background:<%= TotalNotifSinLeer > 0 ? "#FFFFFF" : "rgba(255,255,255,0.18)" %>;color:<%= TotalNotifSinLeer > 0 ? "#0F315F" : "#E0F2FE" %>;font-size:11px;font-weight:800;padding:4px 10px;border-radius:9999px;"><%= TotalNotifSinLeer %> sin leer</span>
                    </div>
                    <div class="legal-notif-actions">
                        <span role="button" tabindex="0" class="legal-notif-act-btn" onclick="marcarTodasLeidas(event)">✓ Marcar todas como leídas</span>
                        <span role="button" tabindex="0" class="legal-notif-act-btn legal-notif-act-btn--muted" onclick="limpiarNotifsLeidas(event)">Limpiar leídas</span>
                    </div>
                    <div class="legal-popover-list" id="listNotifItems" style="padding:10px 10px 4px;">
                        <%= HtmlNotifSolicitudes %>
                        <% if (!string.IsNullOrEmpty(HtmlNotifSolicitudes) && (!NotifUrgDiscarded || !NotifVenDiscarded)) { %><div class="legal-menu-sep"></div><% } %>
                        <% if (!NotifUrgDiscarded) { %>
                        <div class="legal-notif-item<%= NotifUrgRead ? " is-read" : "" %>" data-notif-key="<%= HttpUtility.HtmlEncode(NotifUrgKey) %>" onclick="marcarNotifLeida(this, 'Asuntos.aspx')">
                            <span class="legal-notif-dot" style="background:#ef4444;"></span>
                            <div style="flex:1;min-width:0;"><strong><%= KpiUrgentes %> asunto(s) urgentes</strong><br /><span style="color:#64748b;font-size:11.5px;">Prioridad alta en seguimiento</span></div>
                            <span class="legal-notif-close" title="Ocultar alerta" onclick="descartarNotif(this, event)">✕</span>
                        </div>
                        <% } %>
                        <% if (!NotifVenDiscarded) { %>
                        <div class="legal-notif-item<%= NotifVenRead ? " is-read" : "" %>" data-notif-key="<%= HttpUtility.HtmlEncode(NotifVenKey) %>" onclick="marcarNotifLeida(this, 'Asuntos.aspx')">
                            <span class="legal-notif-dot" style="background:#f59e0b;"></span>
                            <div style="flex:1;min-width:0;"><strong><%= KpiVencidas %> vencida(s) · <%= KpiPendientes %> pendientes</strong><br /><span style="color:#64748b;font-size:11.5px;">Revisar fechas límite</span></div>
                            <span class="legal-notif-close" title="Ocultar alerta" onclick="descartarNotif(this, event)">✕</span>
                        </div>
                        <% } %>
                        <div id="lblNotifEmpty" class="legal-notif-empty" style="<%= (string.IsNullOrEmpty(HtmlNotifSolicitudes) && NotifUrgDiscarded && NotifVenDiscarded) ? "" : "display:none;" %>">
                            <span class="legal-notif-empty-ic">
                                <svg width="20" height="20" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2.4" stroke-linecap="round" stroke-linejoin="round"><polyline points="20 6 9 17 4 12"/></svg>
                            </span>
                            <div class="legal-notif-empty-tit">Todo al día</div>
                            <div class="legal-notif-empty-sub">No tienes alertas pendientes por revisar</div>
                        </div>
                    </div>
                    <div class="legal-notif-footer-btn" onclick="window.location.href='Solicitudes.aspx'">
                        <span>Ir a Bandeja de Solicitudes</span>
                        <span>→</span>
                    </div>
                </div>
            </div>

            <div class="legal-dropdown-wrap">
                <div role="button" tabindex="0" id="btnLegalProfile" class="legal-profile-chip" onclick="toggleLegalPopover('popLegalProfile', event)">
                    <span id="lblProfileAvatar" class="legal-profile-avatar"><%= HttpUtility.HtmlEncode(PerfilIniciales) %></span>
                    <div class="legal-profile-info">
                        <span id="lblProfileName" class="legal-profile-name"><%= HttpUtility.HtmlEncode(PerfilNombre) %></span>
                        <span id="lblProfileRole" class="legal-profile-role"><%= HttpUtility.HtmlEncode(PerfilCargo) %></span>
                    </div>
                    <span class="legal-profile-caret">▾</span>
                </div>
                <div id="popLegalProfile" class="legal-popover">
                    <div class="legal-popover-head">
                        <span id="lblPopoverAvatar" class="legal-profile-avatar" style="width:40px;height:40px;min-width:40px;min-height:40px;font-size:.82rem;"><%= HttpUtility.HtmlEncode(PerfilIniciales) %></span>
                        <div>
                            <div id="lblPopoverName" class="legal-popover-title"><%= HttpUtility.HtmlEncode(PerfilNombre) %></div>
                            <div class="legal-popover-sub">● En línea · <span id="lblPopoverRole"><%= HttpUtility.HtmlEncode(PerfilCargo) %></span></div>
                        </div>
                    </div>
                    <div class="legal-popover-list">
                        <div class="legal-menu-item" onclick="abrirModalPerfilLegal()">
                            <svg width="16" height="16" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.9" stroke-linecap="round" stroke-linejoin="round"><path d="M12 20h9"/><path d="M16.5 3.5a2.121 2.121 0 0 1 3 3L7 19l-4 1 1-4L16.5 3.5z"/></svg>
                            <span>Editar perfil </span>
                        </div>
                        <div class="legal-menu-item" onclick="abrirModalConexionesLegal()">
                            <svg width="16" height="16" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.9" stroke-linecap="round" stroke-linejoin="round"><path d="M10 13a5 5 0 0 0 7.54.54l3-3a5 5 0 0 0-7.07-7.07l-1.72 1.71"/><path d="M14 11a5 5 0 0 0-7.54-.54l-3 3a5 5 0 0 0 7.07 7.07l1.71-1.71"/></svg>
                            <span>Mis conexiones</span>
                        </div>
                        <div class="legal-menu-sep"></div>
                        <div class="legal-menu-item" onclick="exportarResumenCsv()">
                            <svg width="16" height="16" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.9" stroke-linecap="round" stroke-linejoin="round"><path d="M21 15v4a2 2 0 0 1-2 2H5a2 2 0 0 1-2-2v-4"/><polyline points="7 10 12 15 17 10"/><line x1="12" y1="15" x2="12" y2="3"/></svg>
                            <span>Exportar resumen (Excel)</span>
                        </div>
                        <div class="legal-menu-item" onclick="imprimirResumenEjecutivo()">
                            <svg width="16" height="16" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.9" stroke-linecap="round" stroke-linejoin="round"><polyline points="6 9 6 2 18 2 18 9"/><path d="M6 18H4a2 2 0 0 1-2-2v-5a2 2 0 0 1 2-2h16a2 2 0 0 1 2 2v5a2 2 0 0 1-2 2h-2"/><rect x="6" y="14" width="12" height="8"/></svg>
                            <span>Imprimir resumen</span>
                        </div>
                    </div>
                </div>
            </div>
        </div>
    </div>

    <!-- 4 KPI CARDS  -->
    <div class="kpi-row">
        <div class="kpi-card kpi-card--green">
            <div>
                <div class="kpi-label">Asuntos activos</div>
                <div class="kpi-value"><asp:Literal ID="ltTotalAsuntos" runat="server">0</asp:Literal></div>
                <div class="kpi-sub success">↑ +<%= KpiActivosMes %> este mes</div>
            </div>
            <span class="kpi-icon green" aria-hidden="true">
                <svg viewBox="0 0 24 24"><rect x="2" y="7" width="20" height="14" rx="2" ry="2"/><path d="M16 21V5a2 2 0 0 0-2-2h-4a2 2 0 0 0-2 2v16"/></svg>
            </span>
        </div>
        <div class="kpi-card kpi-card--amber">
            <div>
                <div class="kpi-label">Pendientes</div>
                <div class="kpi-value"><%= KpiPendientes %></div>
                <div class="kpi-sub danger">↑ <%= KpiUrgentes %> urgentes</div>
            </div>
            <span class="kpi-icon amber" aria-hidden="true">
                <svg viewBox="0 0 24 24"><circle cx="12" cy="12" r="10"/><polyline points="12 6 12 12 16 14"/></svg>
            </span>
        </div>
        <div class="kpi-card kpi-card--red">
            <div>
                <div class="kpi-label">Vencidas</div>
                <div class="kpi-value danger"><%= KpiVencidas %></div>
                <div class="kpi-sub danger">⊘ Requieren atención</div>
            </div>
            <span class="kpi-icon red" aria-hidden="true">
                <svg viewBox="0 0 24 24"><path d="M10.29 3.86L1.82 18a2 2 0 0 0 1.71 3h16.94a2 2 0 0 0 1.71-3L13.71 3.86a2 2 0 0 0-3.42 0z"/><line x1="12" y1="9" x2="12" y2="13"/><line x1="12" y1="17" x2="12.01" y2="17"/></svg>
            </span>
        </div>
        <div class="kpi-card kpi-card--blue">
            <div>
                <div class="kpi-label">En revisión</div>
                <div class="kpi-value"><%= KpiEnRevision %></div>
                <div class="kpi-sub">○ Contratos y escritos</div>
            </div>
            <span class="kpi-icon blue" aria-hidden="true">
                <svg viewBox="0 0 24 24"><path d="M14 2H6a2 2 0 0 0-2 2v16a2 2 0 0 0 2 2h12a2 2 0 0 0 2-2V8z"/><polyline points="14 2 14 8 20 8"/><line x1="16" y1="13" x2="8" y2="13"/><line x1="16" y1="17" x2="8" y2="17"/></svg>
            </span>
        </div>
    </div>

    <!-- FILA PRINCIPAL  -->
    <div class="legal-main-grid">

        <!-- PENDIENTES DE ESTA SEMANA -->
        <div class="panel-card panel-card-pending flex flex-col justify-between h-full" style="display:flex;flex-direction:column;justify-content:space-between;height:100%;">
            <div>
                <div class="panel-card-header">
                    <h2>Pendientes · <%= HttpUtility.HtmlEncode(PeriodoEtiqueta) %></h2>
                    <a href="Tareas.aspx" class="btn-ver-todos">Ver todos</a>
                </div>
                <div class="panel-card-body">
                    <table class="pending-table">
                        <thead>
                            <tr>
                                <th>Fecha</th>
                                <th>Asunto</th>
                                <th>Cliente</th>
                                <th>Estado</th>
                            </tr>
                        </thead>
                        <tbody>
                            <asp:Literal ID="ltFilasPendientes" runat="server"></asp:Literal>
                        </tbody>
                    </table>
                </div>
            </div>
            <div class="panel-card-footer mt-auto" style="margin-top:auto;">
                <span>Haz clic en cualquier expediente para abrir su ficha completa</span>
                <div style="display:flex;align-items:center;gap:12px;flex-wrap:wrap;">
                    <span id="lblPendConteoFooter" style="color:#64748B;font-weight:600;">Mostrando <strong id="lblPendMostrando">0</strong> de <strong><%= TotalExpedientes %></strong> asuntos · Activos y pendientes</span>
                    <a href="Asuntos.aspx">Ver catálogo completo →</a>
                </div>
            </div>
        </div>

        <div class="legal-right-stack">

            <!-- AVANCE SEMANAL + AGENDA DE HOY -->
            <div class="panel-card">
                <div class="panel-card-header" style="display:flex; justify-content:space-between; align-items:center;">
                    <h2>Pulso operativo y agenda</h2>
                    <a href="Calendario.aspx" style="font-size: 0.75rem; color: #2563eb; font-weight: 600; text-decoration:none;">Ver calendario →</a>
                </div>
                <div class="panel-card-body" style="padding-top:6px;padding-bottom:8px;">
                    <%= ObtenerGaugeAvanceHtml() %>
                    <div style="margin-top:8px;border-top:1px solid #F1F5F9;padding-top:6px;">
                        <%= ObtenerAgendaHoyHtml() %>
                    </div>
                </div>
            </div>

            <!-- FLUJO EN CURSO + SOLICITUDES Y PAPELES -->
            <div class="panel-card">
                <div class="panel-card-header" style="display:flex; justify-content:space-between; align-items:center;">
                    <h2>Flujo activo y pendientes</h2>
                    <a href="Solicitudes.aspx" style="font-size: 0.75rem; color: #2563eb; font-weight: 600; text-decoration:none;">Ver solicitudes →</a>
                </div>
                <div class="panel-card-body" style="padding-top:6px;padding-bottom:8px;">
                    <%= ObtenerEmbudoFlujoHtml() %>
                    <div style="margin-top:8px;border-top:1px solid #F1F5F9;padding-top:6px;">
                        <%= ObtenerSolicitudesYPapelesHtml() %>
                    </div>
                </div>
                <div class="panel-card-footer">
                    <span>Operación diaria · Flujo y terceros</span>
                    <a href="Reportes.aspx">Ir a Reportes →</a>
                </div>
            </div>

        </div>

    </div>

</div>

<script>
    (function () {
        var labels = <%= JsonPaisesLabels %> || [];
        var data = <%= JsonPaisesData %> || [];
        var palette = ['#1D63DC', '#0EA5E9', '#F59E0B', '#10B981', '#8B5CF6', '#EC4899', '#14B8A6', '#F97316'];
        var isoMap = { 'ecuador':'ec','colombia':'co','perú':'pe','peru':'pe','chile':'cl','méxico':'mx','mexico':'mx','argentina':'ar','costa rica':'cr','paraguay':'py','brasil':'br','portugal':'pt','japón':'jp','japon':'jp','españa':'es','estados unidos':'us','panamá':'pa','panama':'pa','uruguay':'uy','bolivia':'bo','venezuela':'ve','canadá':'ca','canada':'ca','reino unido':'gb','francia':'fr','alemania':'de','italia':'it','suiza':'ch','china':'cn' };
        var wrap = document.getElementById('svgPaisesWrap');
        if (wrap) {
            var total = 0;
            for (var i = 0; i < data.length; i++) total += (Number(data[i]) || 0);
            if (!total) {
                wrap.innerHTML = '<div style="padding:20px;color:#64748B;font-size:12.5px;">Sin expedientes registrados</div>';
            } else {
                var cx = 180, cy = 78, r = 48, sw = 13;
                var segs = [], dots = [], calls = [];
                var ang = -Math.PI / 2;
                for (var j = 0; j < data.length; j++) {
                    var val = Number(data[j]) || 0;
                    if (!val) continue;
                    var frac = val / total;
                    var sweep = frac * Math.PI * 2;
                    var end = ang + sweep;
                    var col = palette[j % palette.length];
                    var x1 = cx + r * Math.cos(ang), y1 = cy + r * Math.sin(ang);
                    var x2 = cx + r * Math.cos(end), y2 = cy + r * Math.sin(end);
                    var large = sweep > Math.PI ? 1 : 0;
                    if (frac >= 0.999) {
                        segs.push('<circle cx="' + cx + '" cy="' + cy + '" r="' + r + '" fill="none" stroke="' + col + '" stroke-width="' + sw + '" />');
                    } else {
                        segs.push('<path d="M ' + x1.toFixed(2) + ' ' + y1.toFixed(2) + ' A ' + r + ' ' + r + ' 0 ' + large + ' 1 ' + x2.toFixed(2) + ' ' + y2.toFixed(2) + '" fill="none" stroke="' + col + '" stroke-width="' + sw + '" stroke-linecap="round" />');
                    }
                    dots.push('<circle cx="' + x1.toFixed(2) + '" cy="' + y1.toFixed(2) + '" r="3.2" fill="#FFFFFF" />');
                    var mid = ang + sweep / 2;
                    var px1 = cx + (r + 9) * Math.cos(mid), py1 = cy + (r + 9) * Math.sin(mid);
                    var px2 = cx + (r + 20) * Math.cos(mid), py2 = cy + (r + 20) * Math.sin(mid);
                    var dir = Math.cos(mid) >= 0 ? 1 : -1;
                    var px3 = px2 + dir * 14;
                    var pct = Math.round(frac * 100);
                    var pTxt = String(labels[j] || 'Otros') + ' · ' + pct + '%';
                    calls.push('<polyline points="' + px1.toFixed(1) + ',' + py1.toFixed(1) + ' ' + px2.toFixed(1) + ',' + py2.toFixed(1) + ' ' + px3.toFixed(1) + ',' + py2.toFixed(1) + '" fill="none" stroke="#CBD5E1" stroke-width="1.2" />');
                    calls.push('<text x="' + (px3 + dir * 4).toFixed(1) + '" y="' + (py2 + 3.5).toFixed(1) + '" text-anchor="' + (dir > 0 ? 'start' : 'end') + '" fill="#0F172A" font-size="10.5" font-weight="700">' + pTxt + '</text>');
                    ang = end;
                }
                wrap.innerHTML = '<svg viewBox="0 0 360 156" style="width:100%;max-width:360px;height:auto;overflow:visible;">' +
                    segs.join('') + dots.join('') + calls.join('') +
                    '<text x="' + cx + '" y="' + (cy + 4) + '" text-anchor="middle" fill="#0F172A" font-size="20" font-weight="800" style="font-family:\'Plus Jakarta Sans\',sans-serif;">' + total + '</text>' +
                    '<text x="' + cx + '" y="' + (cy + 17) + '" text-anchor="middle" fill="#64748B" font-size="9.5" font-weight="600">asuntos</text>' +
                    '</svg>';
            }
            var leg = document.getElementById('legendPaisesCols');
            if (leg && leg.querySelector('.country-row')) {
                var htmlLeg = '';
                for (var k = 0; k < labels.length; k++) {
                    var iso = isoMap[String(labels[k] || '').toLowerCase()] || '';
                    var flagEl = iso
                        ? '<img src="https://flagcdn.com/w20/' + iso + '.png" alt="" style="width:16px;height:12px;border-radius:2px;object-fit:cover;box-shadow:0 0 0 1px rgba(15,23,42,.08);flex-shrink:0;" />'
                        : '<span style="width:8px;height:8px;border-radius:9999px;background:' + palette[k % palette.length] + ';display:inline-block;"></span>';
                    htmlLeg += '<div style="display:flex;flex-direction:column;gap:3px;">' +
                        '<div style="display:flex;align-items:center;gap:6px;font-size:11.5px;color:#475569;font-weight:600;">' + flagEl + '<span>' + labels[k] + '</span></div>' +
                        '<div style="font-family:\'Plus Jakarta Sans\',sans-serif;font-size:20px;font-weight:800;color:#0F172A;">' + (data[k] || 0) + '</div></div>';
                }
                leg.innerHTML = htmlLeg;
            }
        }

        var cw = document.getElementById('cargaAbogadasWrap');
        if (cw && cw.querySelector('.workload-row')) {
            var rows = cw.querySelectorAll('.workload-row');
            var itemsC = [], maxC = 1;
            for (var rIdx = 0; rIdx < rows.length && rIdx < 6; rIdx++) {
                var nm = (rows[rIdx].querySelector('.workload-name') || {}).textContent || '';
                var num = parseInt((rows[rIdx].querySelector('.workload-num') || {}).textContent || '0', 10) || 0;
                if (num > maxC) maxC = num;
                itemsC.push({ name: nm.trim(), val: num });
            }
            if (itemsC.length) {
                var w = 320, h = 148, topY = 20, botY = 98, ch = botY - topY, step = (w - 24) / itemsC.length;
                var s = '<svg viewBox="0 0 ' + w + ' ' + h + '" style="width:100%;max-height:152px;height:auto;display:block;overflow:visible;">' +
                    '<defs><linearGradient id="barBlueGrad" x1="0" y1="0" x2="0" y2="1"><stop offset="0%" stop-color="#38BDF8"/><stop offset="100%" stop-color="#2563EB"/></linearGradient></defs>';
                for (var g = 0; g < 3; g++) {
                    var gy = Math.round(topY + ch * (g / 2));
                    s += '<line x1="8" y1="' + gy + '" x2="' + (w - 8) + '" y2="' + gy + '" stroke="#E2E8F0" stroke-width="1" stroke-dasharray="4 4" />';
                }
                for (var idx = 0; idx < itemsC.length; idx++) {
                    var it = itemsC[idx], alerta = it.val >= 6, fillBar = alerta ? '#F43F5E' : 'url(#barBlueGrad)';
                    var bh = Math.max(12, Math.round((it.val / maxC) * (ch - 10)));
                    var cxC = Math.round(12 + step * idx + step / 2), by = botY - bh;
                    var cleanName = it.name.replace(/^(dra?|abg)\.?\s+/i, '').trim();
                    var pts = cleanName.split(/\s+/).filter(Boolean);
                    var sn = pts.slice(0, 2).join(' ') || it.name;
                    if (sn.length > 14) sn = sn.substring(0, 13) + '…';
                    var ini = pts.length >= 2 ? (pts[0][0] + pts[1][0]).toUpperCase() : sn.substring(0, 2).toUpperCase();
                    s += '<text x="' + cxC + '" y="' + (by - 6) + '" text-anchor="middle" fill="#0F172A" font-size="11" font-weight="700" style="font-family:\'JetBrains Mono\',monospace;">' + it.val + '</text>';
                    s += '<rect x="' + (cxC - 7) + '" y="' + by + '" width="14" height="' + bh + '" rx="7" ry="7" fill="' + fillBar + '" />';
                    s += '<circle cx="' + cxC + '" cy="' + (botY + 15) + '" r="9" fill="' + (alerta ? '#FFE4E6' : '#EFF6FF') + '" stroke="' + (alerta ? '#FECDD3' : '#BFDBFE') + '" stroke-width="1" />';
                    s += '<text x="' + cxC + '" y="' + (botY + 18) + '" text-anchor="middle" fill="' + (alerta ? '#BE123C' : '#1D4ED8') + '" font-size="7.5" font-weight="800">' + ini + '</text>';
                    s += '<text x="' + cxC + '" y="' + (botY + 35) + '" text-anchor="middle" fill="#475569" font-size="9.5" font-weight="600">' + sn + '</text>';
                }
                cw.innerHTML = s + '</svg>';
            }
        }

        var pendingRows = document.querySelectorAll('.pending-table tbody tr');
        var elPendMost = document.getElementById('lblPendMostrando');
        if (elPendMost) elPendMost.textContent = document.querySelectorAll('.pending-table tbody tr[data-id]').length || pendingRows.length;
        for (var i = 0; i < pendingRows.length; i++) {
            pendingRows[i].addEventListener('click', function (e) {
                var row = this.closest ? this.closest('tr') : this;
                var id = (row ? row.getAttribute('data-id') : null) || this.getAttribute('data-id') || 'A-008';
                window.location.href = 'FichaAsunto.aspx?id=' + encodeURIComponent(id);
            });
        }
    })();

    function cerrarPopoversLegal() {
        var pops = document.querySelectorAll('.legal-popover');
        for (var i = 0; i < pops.length; i++) pops[i].classList.remove('open');
        var chip = document.getElementById('btnLegalProfile');
        if (chip) chip.classList.remove('is-open');
    }

    function toggleLegalPopover(id, ev) {
        if (ev) ev.stopPropagation();
        var el = document.getElementById(id);
        var wasOpen = el && el.classList.contains('open');
        cerrarPopoversLegal();
        if (el && !wasOpen) {
            el.classList.add('open');
            if (id === 'popLegalProfile') {
                var chip = document.getElementById('btnLegalProfile');
                if (chip) chip.classList.add('is-open');
            }
            if (id === 'popLegalNotif') {
                var badge = document.getElementById('bellBadgeNum');
                if (badge) badge.classList.add('is-seen');
            }
        }
    }

    function actualizarContadorNotifs() {
        var badge = document.getElementById('bellBadgeNum');
        var lblCnt = document.getElementById('lblNotifUnreadCount');
        var itemsAll = document.querySelectorAll('#popLegalNotif .legal-notif-item');
        var restantes = document.querySelectorAll('#popLegalNotif .legal-notif-item:not(.is-read)').length;
        if (badge) {
            if (restantes > 0) { badge.textContent = restantes; badge.style.display = ''; }
            else { badge.style.display = 'none'; }
        }
        if (lblCnt) {
            lblCnt.textContent = restantes + ' sin leer';
            lblCnt.style.background = restantes > 0 ? '#FFFFFF' : 'rgba(255,255,255,0.18)';
            lblCnt.style.color = restantes > 0 ? '#0F315F' : '#E0F2FE';
        }
        var emptyEl = document.getElementById('lblNotifEmpty');
        if (emptyEl) emptyEl.style.display = (itemsAll.length === 0) ? '' : 'none';
    }

    function marcarNotifLeida(el, url) {
        if (!el) return;
        var key = el.getAttribute('data-notif-key') || '';
        if (!el.classList.contains('is-read')) {
            el.classList.add('is-read');
            actualizarContadorNotifs();
            if (key) {
                fetch('GuardarPerfilUsuario.ashx?accion=leernotif&key=' + encodeURIComponent(key), {
                    method: 'POST', keepalive: true
                }).catch(function () { });
            }
        }
        if (url) {
            setTimeout(function () { window.location.href = url; }, 120);
        }
    }

    function descartarNotif(btn, ev) {
        if (ev) ev.stopPropagation();
        var item = btn ? btn.closest('.legal-notif-item') : null;
        if (!item) return;
        var key = item.getAttribute('data-notif-key') || '';
        item.parentNode.removeChild(item);
        actualizarContadorNotifs();
        if (key) {
            fetch('GuardarPerfilUsuario.ashx?accion=descartarnotif&key=' + encodeURIComponent(key), {
                method: 'POST', keepalive: true
            }).catch(function () { });
        }
    }

    function marcarTodasLeidas(ev) {
        if (ev) ev.stopPropagation();
        var items = document.querySelectorAll('#popLegalNotif .legal-notif-item:not(.is-read)');
        var keys = [];
        for (var i = 0; i < items.length; i++) {
            items[i].classList.add('is-read');
            var k = items[i].getAttribute('data-notif-key');
            if (k) keys.push(k);
        }
        actualizarContadorNotifs();
        if (keys.length) {
            fetch('GuardarPerfilUsuario.ashx?accion=marcartodas&keys=' + encodeURIComponent(keys.join(',')), {
                method: 'POST', keepalive: true
            }).catch(function () { });
        }
    }

    function limpiarNotifsLeidas(ev) {
        if (ev) ev.stopPropagation();
        var items = document.querySelectorAll('#popLegalNotif .legal-notif-item.is-read');
        for (var i = 0; i < items.length; i++) {
            items[i].parentNode.removeChild(items[i]);
        }
        actualizarContadorNotifs();
        fetch('GuardarPerfilUsuario.ashx?accion=limpiarnotifs', {
            method: 'POST', keepalive: true
        }).catch(function () { });
    }

    function imprimirResumenEjecutivo() {
        cerrarPopoversLegal();
        var filasHtml = '';
        var trs = document.querySelectorAll('.pending-table tbody tr');
        for (var i = 0; i < trs.length; i++) {
            var tds = trs[i].querySelectorAll('td');
            if (tds.length >= 4) {
                var f = tds[0].textContent.replace(/\s+/g, ' ').trim();
                var asuEl = tds[1].querySelector('strong') || tds[1];
                var matEl = tds[1].querySelector('small, span, .sub');
                var a = asuEl ? asuEl.textContent.trim() : tds[1].textContent.trim();
                var m = matEl ? matEl.textContent.trim() : '';
                var c = tds[2].textContent.replace(/\s+/g, ' ').trim();
                var s = tds[3].textContent.replace(/\s+/g, ' ').trim();
                filasHtml += '<tr><td>' + f + '</td><td><strong>' + a + '</strong>' + (m ? '<div style="color:#64748b;font-size:11px;">' + m + '</div>' : '') + '</td><td>' + c + '</td><td><span class="badge">' + s + '</span></td></tr>';
            }
        }
        if (!filasHtml) filasHtml = '<tr><td colspan="4" style="text-align:center;color:#64748b;padding:16px;">Sin asuntos en este período.</td></tr>';

        var paisHtml = '';
        var pRows = document.querySelectorAll('.country-legend .country-row');
        for (var p = 0; p < pRows.length; p++) {
            var pn = pRows[p].querySelector('.country-name');
            var pv = pRows[p].querySelector('.country-num');
            if (pn && pv) paisHtml += '<div class="mini-row"><span>' + pn.textContent.trim() + '</span><strong>' + pv.textContent.trim() + '</strong></div>';
        }

        var cargaHtml = '';
        var wRows = document.querySelectorAll('.workload-row');
        for (var w = 0; w < wRows.length; w++) {
            var wn = wRows[w].querySelector('.workload-name');
            var wv = wRows[w].querySelector('.workload-num');
            if (wn && wv) cargaHtml += '<div class="mini-row"><span>' + wn.textContent.trim() + '</span><strong>' + wv.textContent.trim() + ' asuntos</strong></div>';
        }

        var fechaHoy = new Date().toLocaleString('es-EC', { dateStyle: 'medium', timeStyle: 'short' });
        var usuario = (legalPerfilActual && legalPerfilActual.nombre) ? (legalPerfilActual.nombre + ' · ' + (legalPerfilActual.rol || '')) : 'Área Legal';
        var docHtml = '<!DOCTYPE html><html><head><meta charset="utf-8"><title>Informe Ejecutivo - Área Legal</title><style>' +
            '@page{margin:14mm;} body{font-family:"Segoe UI",Arial,sans-serif;color:#0f172a;margin:0;font-size:12.5px;}' +
            '.rpt-head{display:flex;justify-content:space-between;align-items:flex-end;border-bottom:2.5px solid #0F315F;padding-bottom:10px;margin-bottom:16px;}' +
            '.rpt-brand{font-size:18px;font-weight:800;color:#0F315F;margin:0;} .rpt-sub{font-size:12px;color:#475569;margin-top:2px;}' +
            '.rpt-meta{text-align:right;font-size:11px;color:#64748b;line-height:1.4;}' +
            '.kpis{display:grid;grid-template-columns:repeat(4,1fr);gap:10px;margin-bottom:16px;}' +
            '.kpi{border:1px solid #cbd5e1;border-radius:8px;padding:10px 12px;background:#f8fafc;}' +
            '.kpi-l{font-size:10px;text-transform:uppercase;font-weight:700;color:#64748b;} .kpi-v{font-size:22px;font-weight:800;color:#0F315F;margin-top:3px;}' +
            'h2{font-size:13px;text-transform:uppercase;letter-spacing:.04em;color:#0F315F;margin:14px 0 8px;border-left:3px solid #0A54A9;padding-left:8px;}' +
            'table{width:100%;border-collapse:collapse;margin-bottom:16px;} th{text-align:left;background:#f1f5f9;color:#475569;font-size:10.5px;text-transform:uppercase;padding:8px 10px;border-bottom:1.5px solid #cbd5e1;}' +
            'td{padding:8px 10px;border-bottom:1px solid #e2e8f0;vertical-align:top;} .badge{display:inline-block;padding:2px 8px;border-radius:999px;background:#f1f5f9;font-size:10.5px;font-weight:700;color:#1e293b;}' +
            '.cols{display:grid;grid-template-columns:1fr 1fr;gap:14px;page-break-inside:avoid;} .box{border:1px solid #cbd5e1;border-radius:8px;padding:10px 14px;}' +
            '.mini-row{display:flex;justify-content:space-between;padding:5px 0;border-bottom:1px solid #f1f5f9;font-size:12px;} .mini-row:last-child{border-bottom:none;}' +
            '.rpt-foot{margin-top:18px;padding-top:8px;border-top:1px solid #e2e8f0;font-size:10.5px;color:#94a3b8;display:flex;justify-content:space-between;}' +
            '</style></head><body>' +
            '<div class="rpt-head"><div><div class="rpt-brand">Numeros-Asesoría Legal y Tributaria</div><div class="rpt-sub">Informe Ejecutivo de Gestión — <%= HttpUtility.JavaScriptStringEncode(PeriodoEtiqueta) %></div></div>' +
            '<div class="rpt-meta">Emitido: ' + fechaHoy + '<br/>Responsable: ' + usuario + '</div></div>' +
            '<div class="kpis">' +
            '  <div class="kpi"><div class="kpi-l">Asuntos Activos</div><div class="kpi-v"><%= KpiActivos %></div></div>' +
            '  <div class="kpi"><div class="kpi-l">Pendientes (Urgentes)</div><div class="kpi-v"><%= KpiPendientes %> (<%= KpiUrgentes %>)</div></div>' +
            '  <div class="kpi"><div class="kpi-l">Vencidas</div><div class="kpi-v" style="color:#b91c1c;"><%= KpiVencidas %></div></div>' +
            '  <div class="kpi"><div class="kpi-l">En Revisión</div><div class="kpi-v"><%= KpiEnRevision %></div></div>' +
            '</div>' +
            '<h2>Detalle de Asuntos (<%= HttpUtility.JavaScriptStringEncode(PeriodoEtiqueta) %>)</h2>' +
            '<table><thead><tr><th>Fecha</th><th>Asunto / Materia</th><th>Cliente</th><th>Estado</th></tr></thead><tbody>' + filasHtml + '</tbody></table>' +
            '<div class="cols">' +
            '  <div class="box"><h2 style="margin-top:0;">Distribución por País (' + '<%= TotalExpedientes %>' + ')</h2>' + (paisHtml || '<div style="color:#64748b;">Sin datos</div>') + '</div>' +
            '  <div class="box"><h2 style="margin-top:0;">Carga por Abogada</h2>' + (cargaHtml || '<div style="color:#64748b;">Sin datos</div>') + '</div>' +
            '</div>' +
            '<div class="rpt-foot"><span>Numeros-Asesoría Legal y Tributaria</span><span>Documento interno de gestión</span></div>' +
            '</body></html>';

        var frm = document.getElementById('frmPrintLegal');
        if (!frm) {
            frm = document.createElement('iframe');
            frm.id = 'frmPrintLegal';
            frm.style.cssText = 'position:fixed;right:0;bottom:0;width:0;height:0;border:0;visibility:hidden;';
            document.body.appendChild(frm);
        }
        var fDoc = frm.contentWindow.document;
        fDoc.open();
        fDoc.write(docHtml);
        fDoc.close();
        setTimeout(function () {
            frm.contentWindow.focus();
            frm.contentWindow.print();
        }, 180);
    }

    document.addEventListener('click', function () { cerrarPopoversLegal(); });

    var legalPerfilActual = <%= new System.Web.Script.Serialization.JavaScriptSerializer().Serialize(new { nombre = PerfilNombre, rol = PerfilCargo, iniciales = PerfilIniciales, foto = PerfilFoto }) %>;

    function aplicarPerfilGuardado() {
        var p = legalPerfilActual || {};
        if (p.nombre) {
            document.getElementById('lblProfileName').textContent = p.nombre;
            document.getElementById('lblPopoverName').textContent = p.nombre;
        }
        if (p.rol) {
            document.getElementById('lblProfileRole').textContent = p.rol;
            document.getElementById('lblPopoverRole').textContent = p.rol;
        }
        var iniVal = p.iniciales || 'BJ';
        var av1 = document.getElementById('lblProfileAvatar');
        var av2 = document.getElementById('lblPopoverAvatar');
        if (p.foto) {
            av1.style.backgroundImage = 'url(' + p.foto + ')';
            av1.style.backgroundSize = 'cover';
            av1.style.backgroundPosition = 'center';
            av1.textContent = '';
            av2.style.backgroundImage = 'url(' + p.foto + ')';
            av2.style.backgroundSize = 'cover';
            av2.style.backgroundPosition = 'center';
            av2.textContent = '';
        } else {
            av1.style.backgroundImage = '';
            av1.textContent = iniVal;
            av2.style.backgroundImage = '';
            av2.textContent = iniVal;
        }
    }
    aplicarPerfilGuardado();

    var tempPerfilFoto = '';
    var tempPerfilRol = 'Asistente Legal';

    function calcularInicialesNombre(nombre) {
        var partes = (nombre || '').trim().split(/\s+/).filter(function (p) {
            var l = p.replace(/\./g, '').toLowerCase();
            return l && l !== 'dra' && l !== 'dr' && l !== 'abg' && l !== 'ab' && l !== 'lic';
        });
        if (partes.length >= 2) return (partes[0][0] + partes[1][0]).toUpperCase();
        if (partes.length === 1) return partes[0].substring(0, 2).toUpperCase();
        return 'AB';
    }

    function actualizarPreviewFotoPerfil() {
        var prev = document.getElementById('imgPerfilPreview');
        var nom = (document.getElementById('txtPerfilNombre').value || '').trim() || 'Abg';
        var ini = calcularInicialesNombre(nom);
        if (tempPerfilFoto) {
            prev.style.backgroundImage = 'url(' + tempPerfilFoto + ')';
            prev.style.backgroundSize = 'cover';
            prev.style.backgroundPosition = 'center';
            prev.textContent = '';
        } else {
            prev.style.backgroundImage = '';
            prev.textContent = ini;
        }
    }

    function toggleCargoDropdown(ev) {
        if (ev) ev.stopPropagation();
        var wrap = document.getElementById('cselectPerfilRol');
        if (wrap) wrap.classList.toggle('open');
    }

    function seleccionarCargoPerfil(val, ev) {
        if (ev) ev.stopPropagation();
        tempPerfilRol = val;
        document.getElementById('lblPerfilRolSel').textContent = val;
        var opts = document.querySelectorAll('#cselectPerfilRol .legal-cselect-opt');
        for (var i = 0; i < opts.length; i++) {
            opts[i].classList.toggle('active', opts[i].getAttribute('data-val') === val);
        }
        document.getElementById('cselectPerfilRol').classList.remove('open');
    }

    function leerFotoPerfil(input) {
        if (!input || !input.files || !input.files[0]) return;
        var reader = new FileReader();
        reader.onload = function (ev) {
            var img = new Image();
            img.onload = function () {
                var size = 128;
                var canvas = document.createElement('canvas');
                canvas.width = size;
                canvas.height = size;
                var ctx = canvas.getContext('2d');
                var minSide = Math.min(img.width, img.height);
                var sx = (img.width - minSide) / 2;
                var sy = (img.height - minSide) / 2;
                ctx.drawImage(img, sx, sy, minSide, minSide, 0, 0, size, size);
                tempPerfilFoto = canvas.toDataURL('image/jpeg', 0.85);
                actualizarPreviewFotoPerfil();
            };
            img.src = ev.target.result;
        };
        reader.readAsDataURL(input.files[0]);
    }

    function quitarFotoPerfil() {
        tempPerfilFoto = '';
        var fInput = document.getElementById('filePerfilFoto');
        if (fInput) fInput.value = '';
        actualizarPreviewFotoPerfil();
    }

    function abrirModalPerfilLegal() {
        cerrarPopoversLegal();
        document.getElementById('txtPerfilNombre').value = (legalPerfilActual && legalPerfilActual.nombre) || 'Abg';
        document.getElementById('txtPerfilRol').value = (legalPerfilActual && legalPerfilActual.rol) || 'Asistente Legal';
        tempPerfilFoto = (legalPerfilActual && legalPerfilActual.foto) || '';
        actualizarPreviewFotoPerfil();
        document.getElementById('modalPerfilLegal').classList.add('open');
    }

    function cerrarModalPerfilLegal() {
        document.getElementById('modalPerfilLegal').classList.remove('open');
    }

    function guardarPerfilLegal() {
        var nombre = (document.getElementById('txtPerfilNombre').value || '').trim() || 'Abg';
        var rol = (document.getElementById('txtPerfilRol').value || '').trim() || 'Asistente Legal';
        var ini = calcularInicialesNombre(nombre);

        fetch('GuardarPerfilUsuario.ashx', {
            method: 'POST',
            headers: { 'Content-Type': 'application/json; charset=utf-8' },
            body: JSON.stringify({
                nombre: nombre,
                cargo: rol,
                iniciales: ini,
                foto: tempPerfilFoto || ''
            })
        })
        .then(function (r) { return r.json(); })
        .then(function (res) {
            if (res && res.success) {
                legalPerfilActual = {
                    nombre: res.nombre || nombre,
                    rol: res.cargo || rol,
                    iniciales: res.iniciales || ini,
                    foto: res.foto || ''
                };
                aplicarPerfilGuardado();
                cerrarModalPerfilLegal();
            } else {
                Swal.fire({ icon: 'error', title: 'No se pudo guardar', text: (res && res.error) ? res.error : 'No se pudo guardar el perfil.', confirmButtonColor: '#0f4c81' });
            }
        })
        .catch(function () {
            Swal.fire({ icon: 'error', title: 'Error de conexión', text: 'Error de conexión al guardar el perfil.', confirmButtonColor: '#0f4c81' });
        });
    }

    function exportarResumenCsv() {
        cerrarPopoversLegal();
        window.location.href = 'ReportesOperacion.ashx?op=exportar_excel&tipo=GERENCIAL';
    }
</script>

<div id="modalPerfilLegal" class="legal-profile-modal-bg" onclick="if(event.target===this){cerrarModalPerfilLegal();}else{var cs=document.getElementById('cselectPerfilRol');if(cs&&!cs.contains(event.target))cs.classList.remove('open');}">
    <div class="legal-profile-modal">
        <h3>Configurar perfil del tablero</h3>
        <div style="display:flex;align-items:center;gap:14px;margin-bottom:12px;padding:10px 12px;background:#f8fafc;border:1px solid #e2e8f0;border-radius:12px;">
            <span id="imgPerfilPreview" class="legal-profile-avatar" style="width:46px;height:46px;font-size:.95rem;flex-shrink:0;">BJ</span>
            <div style="display:flex;flex-wrap:wrap;gap:6px;">
                <input type="file" id="filePerfilFoto" accept="image/*" style="display:none;" onchange="leerFotoPerfil(this)" />
                <span role="button" tabindex="0" class="legal-pm-btn legal-pm-btn--cancel" style="padding:6px 11px;font-size:12px;" onclick="document.getElementById('filePerfilFoto').click()">Subir foto</span>
                <span role="button" tabindex="0" class="legal-pm-btn legal-pm-btn--cancel" style="padding:6px 11px;font-size:12px;" onclick="quitarFotoPerfil()">Quitar</span>
            </div>
        </div>
        <label for="txtPerfilNombre">Nombre visible</label>
        <input type="text" id="txtPerfilNombre" placeholder="Ej. Dra. Ana Lucía" oninput="actualizarPreviewFotoPerfil()" />
        <label for="txtPerfilRol">Cargo / Rol</label>
        <input type="text" id="txtPerfilRol" autocomplete="off" placeholder="Ej. Asistente Legal" />
        <div class="legal-pm-actions">
            <span role="button" tabindex="0" class="legal-pm-btn legal-pm-btn--cancel" onclick="cerrarModalPerfilLegal()">Cancelar</span>
            <span role="button" tabindex="0" class="legal-pm-btn legal-pm-btn--save" onclick="guardarPerfilLegal()">Guardar</span>
        </div>
    </div>
</div>
<div id="modalBuscadorGlobal" class="legal-profile-modal-bg" onclick="if(event.target===this)cerrarBuscadorGlobal();">
    <div class="legal-profile-modal" style="max-width:680px;width:calc(100vw - 32px);">
        <div style="display:flex;justify-content:space-between;align-items:center;gap:10px;margin-bottom:10px;">
            <h3 style="margin:0;">Buscar en el &Aacute;rea Legal</h3>
            <span role="button" tabindex="0" class="legal-pm-btn legal-pm-btn--cancel" style="padding:5px 11px;font-size:12px;" onclick="cerrarBuscadorGlobal()">Cerrar</span>
        </div>
        <input type="search" id="txtBuscadorGlobal" placeholder="Buscar expediente, documento, correo, tarea..." autocomplete="off"
               style="width:100%;padding:10px 14px;border:1px solid #cbd5e1;border-radius:10px;font-size:14px;margin-bottom:12px;box-sizing:border-box;"
               oninput="programarBusquedaGlobal()" />
        <div id="boxResultadosGlobales" style="max-height:380px;overflow-y:auto;display:flex;flex-direction:column;gap:8px;">
            <div style="font-size:13px;color:#64748b;padding:12px;text-align:center;">Escribe al menos 2 caracteres para buscar en todo el m&oacute;dulo.</div>
        </div>
    </div>
</div>
<script>
    var _timerBusqGlobal = null;
    function abrirBuscadorGlobal() {
        if (typeof cerrarPopoversLegal === 'function') cerrarPopoversLegal();
        var m = document.getElementById('modalBuscadorGlobal');
        if (m) m.classList.add('open');
        var inp = document.getElementById('txtBuscadorGlobal');
        if (inp) setTimeout(function () { inp.focus(); }, 60);
    }
    function cerrarBuscadorGlobal() {
        var m = document.getElementById('modalBuscadorGlobal');
        if (m) m.classList.remove('open');
    }
    function programarBusquedaGlobal() {
        clearTimeout(_timerBusqGlobal);
        _timerBusqGlobal = setTimeout(ejecutarBusquedaGlobal, 260);
    }
    function ejecutarBusquedaGlobal() {
        var q = (document.getElementById('txtBuscadorGlobal').value || '').trim();
        var box = document.getElementById('boxResultadosGlobales');
        if (!box) return;
        if (q.length < 2) {
            box.innerHTML = '<div style="font-size:13px;color:#64748b;padding:12px;text-align:center;">Escribe al menos 2 caracteres para buscar en todo el m&oacute;dulo.</div>';
            return;
        }
        box.innerHTML = '<div style="font-size:13px;color:#64748b;padding:12px;text-align:center;">Buscando...</div>';
        fetch('TransversalOperacion.ashx?op=buscar&q=' + encodeURIComponent(q), { credentials: 'same-origin' })
            .then(function (r) { return r.json(); })
            .then(function (res) {
                if (!res || !res.success) {
                    box.innerHTML = '<div style="color:#b42318;font-size:13px;padding:10px;">No se pudo completar la b&uacute;squeda.</div>';
                    return;
                }
                var list = res.resultados || [];
                if (!list.length) {
                    box.innerHTML = '<div style="font-size:13px;color:#64748b;padding:14px;text-align:center;">Sin coincidencias para &ldquo;' + escOAuthHtml(q) + '&rdquo;.</div>';
                    return;
                }
                box.innerHTML = list.map(function (it) {
                    return '<a href="' + escOAuthHtml(it.url || '#') + '" style="text-decoration:none;border:1px solid #e2e8f0;border-radius:10px;padding:10px 12px;background:#f8fafc;display:flex;justify-content:space-between;align-items:center;gap:10px;">' +
                        '<div style="min-width:0;flex:1;">' +
                            '<div style="display:flex;align-items:center;gap:7px;flex-wrap:wrap;">' +
                                '<span style="font-size:11px;font-weight:700;padding:2px 8px;border-radius:999px;background:#e0f2fe;color:#0369a1;">' + escOAuthHtml(it.tipo) + '</span>' +
                                '<strong style="font-size:13.5px;color:#0d2744;">' + escOAuthHtml(it.titulo) + '</strong>' +
                            '</div>' +
                            '<div style="font-size:12px;color:#475569;margin-top:3px;white-space:nowrap;overflow:hidden;text-overflow:ellipsis;">' + escOAuthHtml(it.subtitulo) + '</div>' +
                        '</div>' +
                        '<span style="font-size:12px;font-weight:700;color:#0f7f8c;flex-shrink:0;">Abrir &rarr;</span>' +
                    '</a>';
                }).join('');
            })
            .catch(function () {
                box.innerHTML = '<div style="color:#b42318;font-size:13px;padding:10px;">Error de conexi&oacute;n al buscar.</div>';
            });
    }
    document.addEventListener('keydown', function (e) {
        if ((e.ctrlKey || e.metaKey) && (e.key === 'k' || e.key === 'K')) {
            e.preventDefault();
            abrirBuscadorGlobal();
        } else if (e.key === 'Escape') {
            cerrarBuscadorGlobal();
        }
    });
</script>
<div id="modalConexionesLegal" class="legal-profile-modal-bg" onclick="if(event.target===this)cerrarModalConexionesLegal();">
    <div class="legal-profile-modal" style="max-width:520px;">
        <h3>Mis conexiones</h3>
        <p style="font-size:13px;color:#64748b;margin:0 0 14px;line-height:1.45;">
            Conecta, cambia o desconecta tu cuenta de Microsoft 365 o Google para autorizar correo y calendario según necesites.
        </p>
        <div id="boxConexionesEstado" style="display:flex;flex-direction:column;gap:10px;margin-bottom:14px;">
            <div style="font-size:13px;color:#64748b;padding:12px;border:1px solid #e2e8f0;border-radius:10px;">Cargando estado...</div>
        </div>
        <div class="legal-pm-actions">
            <span role="button" tabindex="0" class="legal-pm-btn legal-pm-btn--cancel" onclick="cerrarModalConexionesLegal()">Cerrar</span>
        </div>
    </div>
</div>
<script>
    function abrirModalConexionesLegal() {
        if (typeof cerrarPopoversLegal === 'function') cerrarPopoversLegal();
        var m = document.getElementById('modalConexionesLegal');
        if (m) m.classList.add('open');
        cargarEstadoConexionesLegal();
    }
    function cerrarModalConexionesLegal() {
        var m = document.getElementById('modalConexionesLegal');
        if (m) m.classList.remove('open');
    }
    function escOAuthHtml(s) {
        return String(s || '').replace(/&/g, '&amp;').replace(/</g, '&lt;').replace(/>/g, '&gt;').replace(/"/g, '&quot;');
    }
    function renderTarjetaConexion(prov, titulo, sub, info) {
        var con = info && info.conectado;
        var badge = con
            ? '<span style="font-size:11.5px;font-weight:700;padding:3px 9px;border-radius:999px;background:#e6f4ec;color:#1d6f42;">Conectado</span>'
            : '<span style="font-size:11.5px;font-weight:700;padding:3px 9px;border-radius:999px;background:#fff3dc;color:#9a5b00;">Sin vincular</span>';
        var det = con
            ? ('<div style="font-size:12.5px;color:#0f172a;margin-top:4px;font-weight:600;">' + escOAuthHtml(info.correo || info.nombre || 'Cuenta vinculada') + '</div>' +
               (info.fecha ? '<div style="font-size:11.5px;color:#64748b;">Vinculado: ' + escOAuthHtml(info.fecha) + '</div>' : ''))
            : ('<div style="font-size:12px;color:#64748b;margin-top:4px;">' + escOAuthHtml(sub) + '</div>' +
               ((info && !info.appConfigurada) ? '<div style="font-size:11.5px;color:#9a5b00;margin-top:3px;">Disponible al habilitar la integraci&oacute;n corporativa.</div>' : ''));
        var selId = 'selAlc_' + prov;
        var alcanceSel = '<select id="' + selId + '" style="border:1px solid #cbd5e1;border-radius:8px;padding:5px 8px;font-size:11.5px;color:#0f172a;background:#fff;">' +
            '<option value="ambos">Correo y calendario</option>' +
            '<option value="calendario">Solo calendario</option>' +
            '<option value="correo">Solo correo</option>' +
            '</select>';
        var btn = con
            ? ('<div style="display:flex;gap:6px;flex-wrap:wrap;align-items:center;">' +
               '<button type="button" onclick="iniciarOAuthLegal(\'' + prov + '\')" style="background:#fff;color:#0d2744;border:1px solid #cbd5e1;border-radius:8px;padding:6px 11px;font-size:12px;font-weight:600;cursor:pointer;">Cambiar</button>' +
               '<button type="button" onclick="desvincularOAuthLegal(\'' + prov + '\')" style="background:#fdecea;color:#b42318;border:1px solid #f5c2c0;border-radius:8px;padding:6px 11px;font-size:12px;font-weight:600;cursor:pointer;">Desconectar</button></div>')
            : ('<div style="display:flex;gap:6px;flex-wrap:wrap;align-items:center;">' + alcanceSel +
               '<button type="button" onclick="iniciarOAuthLegal(\'' + prov + '\')" style="background:#0d2744;color:#fff;border:none;border-radius:8px;padding:7px 13px;font-size:12px;font-weight:600;cursor:pointer;">Conectar</button></div>');
        return '<div style="border:1px solid #dde3ea;border-radius:12px;padding:12px 14px;background:#f8fafc;display:flex;justify-content:space-between;align-items:center;gap:12px;flex-wrap:wrap;">' +
            '<div style="flex:1;min-width:200px;"><div style="display:flex;align-items:center;gap:8px;font-weight:700;font-size:14px;color:#0d2744;"><span>' + escOAuthHtml(titulo) + '</span>' + badge + '</div>' + det + '</div>' +
            '<div>' + btn + '</div></div>';
    }
    function cargarEstadoConexionesLegal() {
        var box = document.getElementById('boxConexionesEstado');
        if (!box) return;
        fetch('VincularCuentaOAuth.ashx?op=estado', { credentials: 'same-origin' })
            .then(function (r) { return r.json(); })
            .then(function (res) {
                if (!res || !res.success) {
                    box.innerHTML = '<div style="color:#b42318;font-size:13px;">' + escOAuthHtml((res && res.error) || 'No se pudo consultar el estado.') + '</div>';
                    return;
                }
                box.innerHTML =
                    renderTarjetaConexion('MICROSOFT', 'Microsoft 365 / Teams / Outlook', 'Calendario, reuniones Teams y correo corporativo.', res.microsoft) +
                    renderTarjetaConexion('GOOGLE', 'Google Calendar / Gmail', 'Calendario de Google y cuenta de trabajo.', res.google);
            })
            .catch(function () {
                box.innerHTML = '<div style="color:#b42318;font-size:13px;">Error de conexi&oacute;n al consultar integraciones.</div>';
            });
    }
    function iniciarOAuthLegal(prov) {
        var sel = document.getElementById('selAlc_' + prov);
        var alc = sel ? sel.value : 'ambos';
        var w = 540, h = 660;
        var left = Math.max(0, (window.screen.width - w) / 2);
        var top = Math.max(0, (window.screen.height - h) / 2);
        window.open('VincularCuentaOAuth.ashx?op=iniciar&prov=' + encodeURIComponent(prov) + '&alcance=' + encodeURIComponent(alc),
            'legalOAuthPopup', 'width=' + w + ',height=' + h + ',left=' + left + ',top=' + top + ',resizable=yes,scrollbars=yes');
    }
    function desvincularOAuthLegal(prov) {
        Swal.fire({
            title: 'Desvincular cuenta',
            text: 'Se eliminará el acceso guardado para ' + prov + '.',
            icon: 'warning',
            showCancelButton: true,
            confirmButtonText: 'Sí, desvincular',
            cancelButtonText: 'Cancelar'
        }).then(function (ans) {
            if (!ans.isConfirmed) return;
            var fd = new FormData();
            fd.append('op', 'desvincular');
            fd.append('prov', prov);
            fetch('VincularCuentaOAuth.ashx', { method: 'POST', body: fd, credentials: 'same-origin' })
                .then(function (r) { return r.json(); })
                .then(function (res) {
                    if (res && res.success) {
                        cargarEstadoConexionesLegal();
                        Swal.fire('Desvinculado', 'La cuenta fue desvinculada.', 'success');
                    } else {
                        Swal.fire('Error', (res && res.error) || 'No se pudo desvincular.', 'error');
                    }
                });
        });
    }
    window.addEventListener('message', function (ev) {
        if (ev.origin !== window.location.origin) return;
        var d = ev.data;
        if (!d || d.type !== 'legal-oauth-done') return;
        cargarEstadoConexionesLegal();
        if (d.ok) {
            Swal.fire('Cuenta vinculada', (d.prov || '') + ': ' + (d.correo || d.nombre || 'Listo'), 'success');
        } else {
            Swal.fire('No se pudo vincular', d.mensaje || 'Intenta nuevamente.', 'warning');
        }
    });
</script>
<script>
(function () {
    fetch('BibliotecaOperacion.ashx?accion=avisos_resumen', { credentials: 'same-origin' })
        .then(function (r) { return r.json(); })
        .then(function (res) {
            if (!res || !res.ok || !res.total) return;
            var list = document.getElementById('listNotifItems');
            var empty = document.getElementById('lblNotifEmpty');
            if (!list) return;
            if (empty) empty.style.display = 'none';
            var item = document.createElement('div');
            item.className = 'legal-notif-item';
            item.onclick = function () { window.location.href = 'BibliotecaJuridica.aspx?tab=AVISOS'; };
            item.innerHTML = '<span class="legal-notif-dot" style="background:#f59e0b;"></span>' +
                '<div style="flex:1;min-width:0;"><strong>' + res.total + ' norma(s) con aviso de reforma</strong><br />' +
                '<span style="color:#64748b;font-size:11.5px;">' + (res.enUso > 0 ? (res.enUso + ' vinculada(s) a asuntos · ') : '') + 'Requiere verificación manual</span></div>';
            list.insertBefore(item, list.firstChild);

            var bell = document.getElementById('btnLegalBell');
            if (bell && !bell.querySelector('.legal-bell-dot')) {
                var dot = document.createElement('span');
                dot.className = 'legal-bell-dot';
                dot.style.cssText = 'position:absolute;top:6px;right:6px;width:8px;height:8px;border-radius:9999px;background:#ef4444;';
                bell.style.position = 'relative';
                bell.appendChild(dot);
            }
        })
        .catch(function () { });
})();
</script>
</asp:Content>
