<%@ Page Title="Área Legal" Language="C#" MasterPageFile="~/Site1.Master" AutoEventWireup="true" CodeBehind="DashboardLegal.aspx.cs" Inherits="AspxMvc.Legal.DashboardLegal" %>
<%@ Import Namespace="AspxMvc.Legal.Datos" %>
<script runat="server">
    protected string ObtenerPendientesYVencimientosHtml()
    {
        var sb = new System.Text.StringBuilder();
        var items = new System.Collections.Generic.List<Tuple<DateTime?, string, string, string>>();
        try
        {
            using (var con = LegalConexion.ObtenerConexion())
            {
                con.Open();
                var uCtx = ResolverContextoUsuarioLegal(con);
                using (var cmd = new System.Data.SqlClient.SqlCommand())
                {
                    cmd.Connection = con;
                    string fTar = uCtx.EsAdmin ? "" : (" AND " + ConstruirInParametrizado(cmd, "lt", uCtx.Nombres, "t.Responsable"));
                    string fExp = uCtx.EsAdmin ? "" : (" AND " + ConstruirInParametrizado(cmd, "le", uCtx.Nombres, "e.AbogadaResponsable"));
                    string fCtr = uCtx.EsAdmin ? "" : (" AND " + ConstruirInParametrizado(cmd, "lc", uCtx.Nombres, "c.AbogadaResponsable"));

                    cmd.CommandText = @"
                        SELECT TOP 5 FechaRef, Titulo, Tipo, DestinoUrl FROM (
                            SELECT t.FechaLimite AS FechaRef, t.Titulo, 'Tarea' AS Tipo,
                                   CASE WHEN ISNULL(t.ExpedienteId, 0) > 0 THEN 'FichaAsunto.aspx?id=EXP-' + CAST(t.ExpedienteId AS VARCHAR(12)) + '&tab=tareas' ELSE 'Tareas.aspx?id=' + CAST(t.TareaId AS VARCHAR(12)) END AS DestinoUrl
                            FROM dbo.LegalTareas t
                            WHERE UPPER(ISNULL(t.Estado,'')) NOT IN ('COMPLETADA','CERRADA','CANCELADA')" + fTar + @"
                            UNION ALL
                            SELECT c.FechaVencimiento AS FechaRef, c.Titulo, 'Contrato' AS Tipo, 'Contratos.aspx?id=' + CAST(c.ContratoId AS VARCHAR(12)) AS DestinoUrl
                            FROM dbo.LegalContratos c
                            WHERE c.FechaVencimiento IS NOT NULL
                              AND UPPER(ISNULL(c.EtapaActual,'')) NOT IN ('ARCHIVO','RESCINDIDO','ANULADO')" + fCtr + @"
                            UNION ALL
                            SELECT e.FechaCierre AS FechaRef, e.Titulo, 'Asunto' AS Tipo, 'FichaAsunto.aspx?id=EXP-' + CAST(e.ExpedienteId AS VARCHAR(12)) AS DestinoUrl
                            FROM dbo.LegalExpedientes e
                            WHERE UPPER(ISNULL(e.Estado,'')) NOT IN ('CERRADO','FINALIZADO','ARCHIVADO')
                              AND (e.FechaCierre IS NOT NULL OR UPPER(ISNULL(e.Estado,'')) LIKE '%PEND%' OR UPPER(ISNULL(e.Estado,'')) LIKE '%PROCESO%' OR UPPER(ISNULL(e.Estado,'')) LIKE '%URGEN%')" + fExp + @"
                        ) x
                        ORDER BY CASE WHEN x.FechaRef IS NULL THEN 1 ELSE 0 END, x.FechaRef ASC";
                    using (var r = cmd.ExecuteReader())
                    {
                        while (r.Read())
                        {
                            DateTime? fec = r[0] == DBNull.Value ? (DateTime?)null : Convert.ToDateTime(r[0]).Date;
                            items.Add(Tuple.Create(fec, Convert.ToString(r[1]), Convert.ToString(r[2]), Convert.ToString(r[3])));
                        }
                    }
                }
            }
        }
        catch { }

        if (items.Count == 0)
            return "<div class='dl-empty'>Sin pendientes ni vencimientos próximos.</div>";

        DateTime hoy = DateTime.UtcNow.AddHours(-5).Date;
        var cul = System.Globalization.CultureInfo.GetCultureInfo("es-ES");
        foreach (var it in items)
        {
            string cls = "dl-date--blue";
            string fTxt = "S/F";
            if (it.Item1.HasValue)
            {
                int diff = (it.Item1.Value - hoy).Days;
                cls = diff <= 0 ? "dl-date--red" : (diff <= 3 ? "dl-date--amber" : "dl-date--blue");
                fTxt = it.Item1.Value.ToString("dd MMM", cul).Replace(".", "").ToUpperInvariant();
            }
            sb.Append("<a class='dl-list-row' href='").Append(HttpUtility.HtmlAttributeEncode(it.Item4)).Append("'>")
              .Append("<span class='dl-date ").Append(cls).Append("'>").Append(HttpUtility.HtmlEncode(fTxt)).Append("</span>")
              .Append("<span class='dl-row-title'>").Append(HttpUtility.HtmlEncode(it.Item2)).Append("</span>")
              .Append("<span class='dl-row-tag'>").Append(HttpUtility.HtmlEncode(it.Item3)).Append("</span>")
              .Append("</a>");
        }
        return sb.ToString();
    }

    protected string ObtenerActividadJuridicaHtml()
    {
        int totalT = 0, compT = 0;
        DateTime hoy = DateTime.UtcNow.AddHours(-5).Date;
        DateTime iniPer, finPer;
        string[] etiquetas;
        string sufijoPeriodo;
        if (PeriodoActual == "mes")
        {
            iniPer = new DateTime(hoy.Year, hoy.Month, 1);
            finPer = iniPer.AddMonths(1);
            etiquetas = new[] { "Sem 1", "Sem 2", "Sem 3", "Sem 4", "Sem 5" };
            sufijoPeriodo = "este mes";
        }
        else if (PeriodoActual == "anio")
        {
            iniPer = new DateTime(hoy.Year, 1, 1);
            finPer = iniPer.AddYears(1);
            etiquetas = new[] { "E-F", "M-A", "M-J", "J-A", "S-O", "N-D" };
            sufijoPeriodo = "este año";
        }
        else
        {
            int offset = ((int)hoy.DayOfWeek + 6) % 7;
            iniPer = hoy.AddDays(-offset);
            finPer = iniPer.AddDays(7);
            etiquetas = new[] { "Lun", "Mar", "Mié", "Jue", "Vie", "Sáb", "Dom" };
            sufijoPeriodo = "esta semana";
        }

        int numCols = etiquetas.Length;
        int[] rec = new int[numCols];
        int[] ate = new int[numCols];

        try
        {
            using (var con = LegalConexion.ObtenerConexion())
            {
                con.Open();
                var uCtx = ResolverContextoUsuarioLegal(con);

                string colFecTar = "COALESCE(FechaCreacion, FechaLimite)";

                using (var cmd = new System.Data.SqlClient.SqlCommand())
                {
                    cmd.Connection = con;
                    string fTar = uCtx.EsAdmin ? "" : (" AND " + ConstruirInParametrizado(cmd, "at", uCtx.Nombres, "Responsable"));
                    cmd.CommandText = @"
                        SELECT COUNT(*),
                               SUM(CASE WHEN UPPER(ISNULL(Estado,'')) IN ('COMPLETADA','CERRADA') THEN 1 ELSE 0 END)
                        FROM dbo.LegalTareas
                        WHERE " + colFecTar + " >= @Ini AND " + colFecTar + " < @Fin" + fTar;
                    cmd.Parameters.AddWithValue("@Ini", iniPer);
                    cmd.Parameters.AddWithValue("@Fin", PeriodoActual == "semana" ? iniPer.AddDays(7) : finPer);
                    using (var r = cmd.ExecuteReader())
                    {
                        if (r.Read())
                        {
                            totalT = r[0] != DBNull.Value ? Convert.ToInt32(r[0]) : 0;
                            compT = r[1] != DBNull.Value ? Convert.ToInt32(r[1]) : 0;
                        }
                    }
                }

                bool hasSolResp = Convert.ToInt32(new System.Data.SqlClient.SqlCommand("SELECT CASE WHEN COL_LENGTH('dbo.LegalSolicitudes','Responsable') IS NOT NULL THEN 1 ELSE 0 END", con).ExecuteScalar()) == 1;
                using (var cmdS = new System.Data.SqlClient.SqlCommand())
                {
                    cmdS.Connection = con;
                    string fSol = (!uCtx.EsAdmin && hasSolResp) ? (" AND " + ConstruirInParametrizado(cmdS, "sr", uCtx.Nombres, "Responsable")) : "";
                    cmdS.CommandText = @"
                        SELECT CAST(FechaRegistro AS DATE) AS Dia,
                               COUNT(*) AS Recibidas,
                               SUM(CASE WHEN UPPER(ISNULL(Estado,'')) IN ('CONVERTIDA','FINALIZADA','ATENDIDA','RESUELTA','APROBADA','RECHAZADA') THEN 1 ELSE 0 END) AS Atendidas
                        FROM dbo.LegalSolicitudes
                        WHERE FechaRegistro >= @Ini AND FechaRegistro < @Fin" + fSol + @"
                        GROUP BY CAST(FechaRegistro AS DATE)";
                    cmdS.Parameters.AddWithValue("@Ini", iniPer);
                    cmdS.Parameters.AddWithValue("@Fin", finPer);
                    using (var r = cmdS.ExecuteReader())
                    {
                        while (r.Read())
                        {
                            DateTime d = Convert.ToDateTime(r[0]).Date;
                            int idx;
                            if (PeriodoActual == "mes") idx = Math.Min(4, (d.Day - 1) / 7);
                            else if (PeriodoActual == "anio") idx = (d.Month - 1) / 2;
                            else idx = (d - iniPer).Days;

                            if (idx >= 0 && idx < numCols)
                            {
                                rec[idx] += r[1] != DBNull.Value ? Convert.ToInt32(r[1]) : 0;
                                ate[idx] += r[2] != DBNull.Value ? Convert.ToInt32(r[2]) : 0;
                            }
                        }
                    }
                }
            }
        }
        catch { }

        int pct = totalT > 0 ? (int)Math.Round(compT * 100.0 / totalT) : 0;
        double circ = 2.0 * Math.PI * 38.0;
        double dash = Math.Round((Math.Min(100, Math.Max(0, pct)) / 100.0) * circ, 1);

        int maxVal = 0;
        for (int i = 0; i < numCols; i++)
        {
            if (rec[i] > maxVal) maxVal = rec[i];
            if (ate[i] > maxVal) maxVal = ate[i];
        }
        bool haySolicitudes = maxVal > 0;
        if (maxVal == 0) maxVal = 1;

        var bars = new System.Text.StringBuilder();
        int step = numCols == 7 ? 31 : (numCols == 6 ? 37 : 44);
        int startX = numCols == 7 ? 11 : (numCols == 6 ? 10 : 14);
        int barW = numCols == 7 ? 9 : 11;
        int gapB = numCols == 7 ? 10 : 13;
        for (int i = 0; i < numCols; i++)
        {
            int x = startX + i * step;
            int hRec = rec[i] > 0 ? Math.Max(8, (int)Math.Round(rec[i] * 74.0 / maxVal)) : 0;
            int hAte = ate[i] > 0 ? Math.Max(8, (int)Math.Round(ate[i] * 74.0 / maxVal)) : 0;
            if (hRec > 0) bars.Append("<rect x='").Append(x).Append("' y='").Append(88 - hRec).Append("' width='").Append(barW).Append("' height='").Append(hRec).Append("' rx='3' fill='#0B4383'/>");
            if (hAte > 0) bars.Append("<rect x='").Append(x + gapB).Append("' y='").Append(88 - hAte).Append("' width='").Append(barW).Append("' height='").Append(hAte).Append("' rx='3' fill='#93C5FD'/>");
            bars.Append("<text x='").Append(x + barW).Append("' y='104' text-anchor='middle' font-size='9.5' font-weight='600' fill='#64748B'>").Append(etiquetas[i]).Append("</text>");
        }

        string ringLbl = totalT > 0 ? "Tareas completadas" : "Sin tareas en el período";
        string caption = haySolicitudes
            ? ("Solicitudes recibidas y atendidas (" + sufijoPeriodo + ")")
            : ("Sin solicitudes registradas (" + sufijoPeriodo + ")");
        string ringArc = (pct > 0 && dash > 0)
            ? ("<circle cx='50' cy='50' r='38' fill='none' stroke='#0B4383' stroke-width='11' stroke-linecap='round' transform='rotate(-90 50 50)' stroke-dasharray='" + dash.ToString(System.Globalization.CultureInfo.InvariantCulture) + " " + circ.ToString("F1", System.Globalization.CultureInfo.InvariantCulture) + "'/>")
            : "";

        return "<div class='dl-act-grid'>" +
               "<div class='dl-ring-wrap'>" +
               "<svg viewBox='0 0 100 100' class='dl-ring-svg'>" +
               "<circle cx='50' cy='50' r='38' fill='none' stroke='#E2E8F0' stroke-width='11'/>" +
               ringArc +
               "<text x='50' y='55' text-anchor='middle' font-size='19' font-weight='800' fill='#0B315B'>" + pct + "%</text>" +
               "</svg>" +
               "<div class='dl-ring-lbl'>" + ringLbl + "</div>" +
               "</div>" +
               "<div class='dl-bars-wrap'>" +
               "<svg viewBox='0 0 236 110' class='dl-bars-svg'>" +
               "<line x1='8' y1='16' x2='228' y2='16' stroke='#E2E8F0' stroke-dasharray='3 3'/>" +
               "<line x1='8' y1='52' x2='228' y2='52' stroke='#E2E8F0' stroke-dasharray='3 3'/>" +
               "<line x1='8' y1='88' x2='228' y2='88' stroke='#E2E8F0'/>" +
               bars.ToString() +
               "</svg>" +
               "</div>" +
               "</div>" +
               "<div class='dl-act-caption'>" + HttpUtility.HtmlEncode(caption) + "</div>";
    }

    protected string ObtenerAgendaHoyHtml()
    {
        var sb = new System.Text.StringBuilder();
        try
        {
            using (var con = LegalConexion.ObtenerConexion())
            {
                con.Open();
                var uCtx = ResolverContextoUsuarioLegal(con);
                bool hasUsuReg = Convert.ToInt32(new System.Data.SqlClient.SqlCommand("SELECT CASE WHEN COL_LENGTH('dbo.Legal_CalendarioEventos','UsuarioRegistro') IS NOT NULL THEN 1 ELSE 0 END", con).ExecuteScalar()) == 1;
                string sql = @"
                    SELECT TOP 12 ev.IdEvento, ISNULL(ev.Titulo,''), ISNULL(ev.TipoActuacion,''),
                           ev.FechaEvento, ISNULL(ev.HoraInicioTexto, RIGHT('0' + CAST(ISNULL(ev.HoraInicio,9) AS VARCHAR(2)), 2) + ':00') AS HoraTxt,
                           ISNULL(ev.Modalidad,'NINGUNA') AS Modalidad, ISNULL(ev.EnlaceODireccion,'') AS Enlace,
                           ISNULL(ev.IdResponsableTitular,0), ISNULL(ev.IdResponsableSuplente,0),
                           ISNULL(ev.CorreosInvitados,''), " + (hasUsuReg ? "ISNULL(ev.UsuarioRegistro,'')" : "''") + @"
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
                        if (!uCtx.EsAdmin)
                        {
                            int idT = r.GetInt32(7), idS = r.GetInt32(8);
                            string inv = r.GetString(9), ureg = r.GetString(10);
                            bool perm = uCtx.ResponsableIds.Contains(idT) || uCtx.ResponsableIds.Contains(idS)
                                || string.Equals(ureg.Trim(), uCtx.UsuarioLogin, StringComparison.OrdinalIgnoreCase)
                                || uCtx.Correos.Any(c => !string.IsNullOrWhiteSpace(c) && inv.IndexOf(c.Trim(), StringComparison.OrdinalIgnoreCase) >= 0);
                            if (!perm) continue;
                        }
                        if (n >= 3) break;
                        n++;
                        string tit = Convert.ToString(r[1]);
                        DateTime fec = Convert.ToDateTime(r[3]);
                        string hora = Convert.ToString(r[4]);
                        string mod = Convert.ToString(r[5]).ToUpperInvariant();
                        string enl = Convert.ToString(r[6]);
                        bool esVirtual = (mod == "ZOOM" || mod == "TEAMS") && enl.StartsWith("http", StringComparison.OrdinalIgnoreCase);

                        sb.Append("<div class='dl-agenda-row'>")
                          .Append("<span class='dl-agenda-time'>").Append(HttpUtility.HtmlEncode(hora)).Append("</span>")
                          .Append("<a class='dl-agenda-title' href='Calendario.aspx'>").Append(HttpUtility.HtmlEncode(tit)).Append(" <span class='dl-agenda-day'>· ").Append(fec.ToString("dd/MM")).Append("</span></a>");
                        if (esVirtual)
                            sb.Append("<a href='").Append(HttpUtility.HtmlAttributeEncode(enl)).Append("' target='_blank' rel='noopener' class='dl-agenda-join'>Unirse</a>");
                        sb.Append("</div>");
                    }
                    if (n == 0)
                        sb.Append("<div class='dl-empty'>Sin citas o audiencias próximas.</div>");
                }
            }
        }
        catch
        {
            sb.Append("<div class='dl-empty'>Agenda no disponible</div>");
        }
        return sb.ToString();
    }

    protected string ObtenerCasilleroSatjeHtml()
    {
        bool satjeActivo = false;
        string casillero = "";
        var notifs = new System.Collections.Generic.List<Dictionary<string, object>>();
        try
        {
            using (var con = LegalConexion.ObtenerConexion())
            {
                con.Open();
                using (var cmd = new System.Data.SqlClient.SqlCommand(@"
                    IF OBJECT_ID('dbo.LegalConfigSatje', 'U') IS NOT NULL
                    BEGIN
                        DECLARE @hayClave nvarchar(150) = CASE
                            WHEN COL_LENGTH('dbo.LegalConfigSatje','ClaveCifradaCorp') IS NULL THEN N'0 = 1'
                            ELSE N'LEN(LTRIM(RTRIM(ISNULL(ClaveCifradaCorp, SPACE(0))))) > 0'
                        END;
                        DECLARE @consulta nvarchar(1000) = N'
                            SELECT TOP 1 ISNULL(CasilleroNumero, SPACE(0)),
                                ISNULL(CorreoVinculado, ISNULL(CorreoNotificaciones, SPACE(0))), ISNULL(Activo, 0),
                                CASE WHEN LEN(LTRIM(RTRIM(ISNULL(AccessTokenCifrado, SPACE(0))))) > 0 OR ' + @hayClave + N'
                                    THEN CAST(1 AS bit) ELSE CAST(0 AS bit) END
                            FROM dbo.LegalConfigSatje WHERE ConfigId = 1;';
                        EXEC sys.sp_executesql @consulta;
                    END", con))
                using (var r = cmd.ExecuteReader())
                {
                    if (r.Read())
                    {
                        casillero = Convert.ToString(r[0] ?? "").Trim();
                        string correo = Convert.ToString(r[1] ?? "").Trim();
                        satjeActivo = r.GetBoolean(2) && r.GetBoolean(3) && !string.IsNullOrWhiteSpace(correo);
                    }
                }

                if (satjeActivo)
                {
                    using (var cmdN = new System.Data.SqlClient.SqlCommand(@"
                        IF OBJECT_ID('dbo.LegalNotificacionesSatje', 'U') IS NOT NULL
                            SELECT TOP 4 NotificacionId, ISNULL(Titulo,'Notificación judicial'), FechaNotificacion, ISNULL(EnlaceUrl,'Asuntos.aspx'),
                                   ISNULL(NumeroProceso,''), ISNULL(PlazoDetectadoDias,0),
                                   CASE WHEN FechaLimitePropuesta IS NOT NULL THEN CONVERT(VARCHAR(10), FechaLimitePropuesta, 23) ELSE '' END,
                                   ISNULL(PlazoConfirmado,0), ISNULL(Estado,'PENDIENTE')
                            FROM dbo.LegalNotificacionesSatje
                            ORDER BY FechaNotificacion DESC, NotificacionId DESC;", con))
                    using (var rn = cmdN.ExecuteReader())
                    {
                        while (rn.Read())
                        {
                            string fec = rn[2] != DBNull.Value ? Convert.ToDateTime(rn[2]).ToString("dd/MM HH:mm") : "Reciente";
                            notifs.Add(new Dictionary<string, object>
                            {
                                { "id", Convert.ToInt32(rn[0]) },
                                { "tit", Convert.ToString(rn[1]) },
                                { "fec", fec },
                                { "url", Convert.ToString(rn[3]) },
                                { "proc", Convert.ToString(rn[4]) },
                                { "dias", Convert.ToInt32(rn[5]) },
                                { "flim", Convert.ToString(rn[6]) },
                                { "conf", Convert.ToBoolean(rn[7]) },
                                { "est", Convert.ToString(rn[8]) }
                            });
                        }
                    }
                }
            }
        }
        catch { }

        var sb = new System.Text.StringBuilder();
        sb.Append("<div class='dl-satje-head' data-satje-activo='").Append(satjeActivo ? "1" : "0").Append("'>")
          .Append("<div class='dl-satje-title' style='justify-content:space-between;'>")
          .Append("<span style='display:inline-flex;align-items:center;gap:8px;'>")
          .Append("<svg width='18' height='18' viewBox='0 0 24 24' fill='none' stroke='#1769C2' stroke-width='2' stroke-linecap='round' stroke-linejoin='round'><path d='M12 3v18'/><path d='M5 7h14'/><path d='M3 13l3-6 3 6a3 3 0 0 1-6 0z'/><path d='M15 13l3-6 3 6a3 3 0 0 1-6 0z'/></svg>")
          .Append("<span>Casillero judicial</span>");
        if (satjeActivo && notifs.Count > 0)
            sb.Append("<span class='dl-satje-count'>").Append(notifs.Count).Append("</span>");
        sb.Append("</span>");
        if (satjeActivo)
            sb.Append("<span role='button' tabindex='0' onclick='sincronizarSatjeDash(false)' style='font-size:11.5px;font-weight:700;color:#1769C2;cursor:pointer;'>Sincronizar</span>");
        sb.Append("</div>")
          .Append("<div class='dl-satje-sub'>Notificaciones SATJE</div>")
          .Append("</div>");

        if (!satjeActivo)
        {
            sb.Append("<div class='dl-satje-pending'>")
              .Append("<span class='dl-satje-pill'>Pendiente de vinculación</span>")
              .Append("<p>Autoriza el buzón institucional en Configuración para recibir notificaciones SATJE automáticamente.</p>")
              .Append("<a href='Configuracion.aspx' class='dl-btn-outline'>Configurar casillero</a>")
              .Append("</div>");
        }
        else if (notifs.Count == 0)
        {
            sb.Append("<div class='dl-satje-pending'>")
              .Append("<span class='dl-satje-pill dl-satje-pill--ok'>").Append(string.IsNullOrEmpty(casillero) ? "Buzón vinculado" : ("Casillero " + HttpUtility.HtmlEncode(casillero) + " vinculado")).Append("</span>")
              .Append("<p>Sin notificaciones judiciales recientes por revisar.</p>")
              .Append("</div>");
        }
        else
        {
            sb.Append("<div class='dl-satje-list'>");
            foreach (var n in notifs)
            {
                int nId = Convert.ToInt32(n["id"]);
                string tit = Convert.ToString(n["tit"]);
                string fec = Convert.ToString(n["fec"]);
                string url = Convert.ToString(n["url"]);
                string proc = Convert.ToString(n["proc"]);
                int plazoDias = Convert.ToInt32(n["dias"]);
                string fLim = Convert.ToString(n["flim"]);
                bool conf = Convert.ToBoolean(n["conf"]);
                string est = Convert.ToString(n["est"]);
                sb.Append("<div class='dl-satje-item'>")
                  .Append("<div class='dl-satje-item-title'>").Append(HttpUtility.HtmlEncode(tit)).Append("</div>")
                  .Append("<div class='dl-satje-item-time'>").Append(HttpUtility.HtmlEncode(fec))
                  .Append(string.IsNullOrEmpty(proc) ? "" : (" · Proceso " + HttpUtility.HtmlEncode(proc)))
                  .Append("</div>")
                  .Append("<div style='display:flex;align-items:center;gap:10px;flex-wrap:wrap;'>")
                  .Append("<a href='").Append(HttpUtility.HtmlAttributeEncode(url)).Append("' class='dl-satje-link'>Ver notificación</a>");
                if (plazoDias > 0 && !conf && est != "REVISADO")
                {
                    sb.Append("<span role='button' tabindex='0' onclick=\"confirmarPlazoSatje(").Append(nId).Append(", '").Append(HttpUtility.JavaScriptStringEncode(fLim)).Append("', '").Append(HttpUtility.JavaScriptStringEncode(tit)).Append("')\" style='font-size:11px;font-weight:700;padding:2px 8px;border-radius:9999px;background:#FEF3C7;color:#92400E;cursor:pointer;'>Confirmar plazo (").Append(plazoDias).Append("d)</span>");
                }
                else if (conf)
                {
                    sb.Append("<span style='font-size:11px;font-weight:700;color:#15803D;'>Plazo confirmado</span>");
                }
                sb.Append("</div></div>");
            }
            sb.Append("</div>");
        }

        sb.Append("<div class='dl-satje-foot'>")
          .Append("<a href='Asuntos.aspx' class='dl-btn-outline'>Ver todas las notificaciones</a>")
          .Append("<a href='https://procesosjudiciales.funcionjudicial.gob.ec/busqueda-filtros' target='_blank' rel='noopener' class='dl-satje-ext'>Abrir casillero judicial</a>")
          .Append("</div>");
        return sb.ToString();
    }
</script>

<asp:Content ID="Content1" ContentPlaceHolderID="head" runat="server">
    <link href="LegalTypography.css" rel="stylesheet" />
    <script src="https://cdn.jsdelivr.net/npm/sweetalert2@11"></script>
    <script src="LegalSwalFix.js?v=20261211-capa"></script>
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
        /* ===== CENTRO DE ALERTAS LEGALES (.legal-notifications AISLADO DE theme-polish.css) ===== */
        #popLegalNotif.legal-notifications {
            width: 460px;
            max-width: calc(100vw - 24px);
            background: #FFFFFF !important;
            background-image: none !important;
            border: 1px solid #E5E7EB !important;
            border-radius: 16px !important;
            box-shadow: 0 12px 32px rgba(15, 23, 42, 0.10) !important;
            font-family: 'Inter', -apple-system, BlinkMacSystemFont, 'Segoe UI', Roboto, sans-serif;
            color: #111827;
            padding: 0;
            overflow: hidden;
            text-align: left;
        }
        html body .app-content .legal-notifications *,
        html body .app-content .legal-notifications *::before,
        html body .app-content .legal-notifications *::after {
            box-sizing: border-box;
            background-image: none !important;
            text-shadow: none !important;
        }
        html body .app-content .legal-notifications button,
        html body .app-content .legal-notifications button:hover,
        html body .app-content .legal-notifications button:focus,
        html body .app-content .legal-notifications button:active {
            appearance: none !important;
            -webkit-appearance: none !important;
            background: transparent !important;
            background-color: transparent !important;
            background-image: none !important;
            border: 0 !important;
            border-radius: 0 !important;
            min-height: 0 !important;
            height: auto !important;
            padding: 0 !important;
            margin: 0;
            box-shadow: none !important;
            transform: none !important;
            font-family: 'Inter', -apple-system, BlinkMacSystemFont, 'Segoe UI', Roboto, sans-serif !important;
            font-size: 12px !important;
            font-weight: 500 !important;
            line-height: 1.3 !important;
            letter-spacing: normal !important;
            outline: none !important;
        }
        .ln-head {
            display: flex;
            align-items: center;
            justify-content: space-between;
            gap: 12px;
            padding: 14px 18px;
            background: #0F315F;
            color: #FFFFFF;
        }
        .ln-head-left {
            display: flex;
            align-items: center;
            gap: 10px;
            min-width: 0;
        }
        .ln-head-ic {
            color: #93C5FD;
            display: inline-flex;
            align-items: center;
            flex-shrink: 0;
        }
        .ln-head-title {
            font-size: 14px;
            font-weight: 600;
            color: #FFFFFF;
            letter-spacing: -0.01em;
            line-height: 1.25;
            margin: 0;
        }
        .ln-head-sub {
            font-size: 11.5px;
            font-weight: 400;
            color: #CBD5E1;
            margin-top: 1px;
        }
        .ln-unread-pill {
            font-size: 11px;
            font-weight: 600;
            color: #E2E8F0;
            background: rgba(255, 255, 255, 0.14);
            padding: 3px 9px;
            border-radius: 9999px;
            white-space: nowrap;
            flex-shrink: 0;
        }
        .ln-unread-pill.has-unread {
            color: #0F315F;
            background: #FFFFFF;
        }
        .ln-tabs {
            display: flex;
            align-items: center;
            gap: 18px;
            padding: 0 18px;
            border-bottom: 1px solid #E5E7EB;
            background: #FFFFFF;
            overflow: hidden;
        }
        html body .app-content .legal-notifications .ln-tab {
            position: relative;
            display: inline-flex;
            align-items: center;
            gap: 6px;
            padding: 10px 0 9px !important;
            border: 0 !important;
            border-bottom: 2px solid transparent !important;
            margin-bottom: -1px !important;
            background: transparent !important;
            color: #6B7280 !important;
            font-size: 12px !important;
            font-weight: 500 !important;
            cursor: pointer;
            white-space: nowrap;
            transition: color .12s, border-color .12s;
        }
        html body .app-content .legal-notifications .ln-tab:hover { color: #0F315F !important; }
        html body .app-content .legal-notifications .ln-tab.is-active {
            color: #0F315F !important;
            font-weight: 600 !important;
            border-bottom: 2px solid #0F315F !important;
        }
        .ln-tab-cnt {
            font-size: 11px;
            color: #9CA3AF;
            font-weight: 500;
        }
        .ln-tab.is-active .ln-tab-cnt { color: #0F315F; }
        .ln-actions-bar {
            display: flex;
            align-items: center;
            justify-content: space-between;
            padding: 8px 18px;
            border-bottom: 1px solid #F3F4F6;
            background: #FFFFFF;
        }
        html body .app-content .legal-notifications .ln-act-btn {
            display: inline-flex;
            align-items: center;
            gap: 5px;
            padding: 2px 0 !important;
            border: 0 !important;
            background: transparent !important;
            color: #0F315F !important;
            font-size: 11.5px !important;
            font-weight: 500 !important;
            cursor: pointer;
            transition: color .12s, opacity .12s;
            white-space: nowrap;
        }
        html body .app-content .legal-notifications .ln-act-btn:hover { opacity: 0.75; text-decoration: underline; }
        html body .app-content .legal-notifications .ln-act-btn--muted { color: #6B7280 !important; }
        html body .app-content .legal-notifications .ln-act-btn--muted:hover { color: #111827 !important; opacity: 1; }
        .ln-list {
            max-height: 340px;
            overflow-y: auto;
            background: #FFFFFF;
            scrollbar-width: thin;
            scrollbar-color: #E5E7EB transparent;
        }
        .ln-list::-webkit-scrollbar { width: 5px; }
        .ln-list::-webkit-scrollbar-track { background: transparent; }
        .ln-list::-webkit-scrollbar-thumb { background: #E5E7EB; border-radius: 9999px; }
        .ln-list::-webkit-scrollbar-thumb:hover { background: #D1D5DB; }
        .ln-item {
            display: flex;
            align-items: flex-start;
            gap: 10px;
            padding: 10px 16px;
            border-bottom: 1px solid #F3F4F6;
            background: #FFFFFF;
            cursor: pointer;
            transition: background .12s;
        }
        .ln-item:last-of-type { border-bottom: none; }
        .ln-item:hover { background: #F9FAFB; }
        .ln-prio-dot {
            width: 7px;
            height: 7px;
            border-radius: 50%;
            margin-top: 5px;
            flex-shrink: 0;
            background: #3B82F6;
        }
        .ln-item.tone-danger .ln-prio-dot { background: #EF4444; }
        .ln-item.tone-warn .ln-prio-dot { background: #F59E0B; }
        .ln-item.tone-info .ln-prio-dot { background: #3B82F6; }
        .ln-type-ic {
            color: #6B7280;
            margin-top: 2px;
            flex-shrink: 0;
            display: inline-flex;
            align-items: center;
        }
        .ln-item.is-read .ln-type-ic { color: #9CA3AF; }
        .ln-body { flex: 1; min-width: 0; }
        .ln-row-top {
            display: flex;
            align-items: baseline;
            justify-content: space-between;
            gap: 8px;
        }
        .ln-tit {
            font-size: 12.5px;
            font-weight: 600;
            color: #111827;
            white-space: nowrap;
            overflow: hidden;
            text-overflow: ellipsis;
        }
        .ln-item.is-read .ln-tit {
            font-weight: 500;
            color: #111827;
        }
        .ln-tag {
            font-size: 10.5px;
            font-weight: 600;
            color: #6B7280;
            white-space: nowrap;
            flex-shrink: 0;
        }
        .ln-item.tone-danger .ln-tag { color: #DC2626; }
        .ln-item.tone-warn .ln-tag { color: #D97706; }
        .ln-item.tone-info .ln-tag { color: #2563EB; }
        .ln-sub {
            font-size: 11.5px;
            color: #6B7280;
            white-space: nowrap;
            overflow: hidden;
            text-overflow: ellipsis;
            margin-top: 2px;
        }
        .ln-close {
            width: 22px;
            height: 22px;
            border-radius: 5px;
            flex-shrink: 0;
            display: inline-flex;
            align-items: center;
            justify-content: center;
            color: #9CA3AF;
            opacity: 0.55;
            cursor: pointer;
            transition: opacity .12s, background .12s, color .12s;
        }
        .ln-item:hover .ln-close { opacity: 1; }
        .ln-close:hover { background: #F3F4F6; color: #111827; }
        .ln-empty {
            text-align: center;
            padding: 32px 16px;
            background: #FFFFFF;
        }
        .ln-empty-ic {
            width: 32px;
            height: 32px;
            margin: 0 auto 8px;
            color: #9CA3AF;
            display: inline-flex;
            align-items: center;
            justify-content: center;
        }
        .ln-empty-tit { font-size: 13px; font-weight: 600; color: #111827; }
        .ln-empty-sub { font-size: 12px; color: #6B7280; margin-top: 2px; }
        .ln-footer {
            display: flex;
            align-items: center;
            justify-content: space-between;
            padding: 9px 16px;
            border-top: 1px solid #E5E7EB;
            background: #FFFFFF;
        }
        .ln-foot-link {
            display: inline-flex;
            align-items: center;
            gap: 5px;
            font-size: 12px;
            font-weight: 500;
            color: #4B5563;
            cursor: pointer;
            padding: 3px 6px;
            border-radius: 6px;
            transition: background .12s, color .12s;
        }
        .ln-foot-link:hover { background: #F3F4F6; color: #111827; }
        .ln-foot-link--primary { color: #111827; font-weight: 600; }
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
            width: 100% !important; box-sizing: border-box !important; padding: 9px 12px !important;
            border: 1px solid #cbd5e1 !important; border-left-width: 1px !important; border-radius: 9px !important; font-size: 13px !important;
            background: #fff !important; color: #0f172a !important; box-shadow: none !important;
            font-family: inherit !important;
        }
        .legal-profile-modal input:focus { border-color: var(--legal-accent, #1769C2) !important; outline: none !important; box-shadow: none !important; }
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
            padding: 8px 16px; border-radius: 9999px; font-size: 13px; font-weight: 700; cursor: pointer; user-select: none;
            transition: all .15s;
        }
        .legal-pm-btn--cancel { background: var(--legal-soft, #f1f5f9); color: var(--legal-control-ink, #475569); border: 1px solid var(--legal-border, #e2e8f0); }
        .legal-pm-btn--save { background: var(--legal-accent, #1769C2); color: var(--legal-on, #fff); border: 1px solid var(--legal-accent, #1769C2); }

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
            grid-template-columns: minmax(0, 1.55fr) minmax(290px, 0.95fr);
            gap: 16px;
            align-items: start;
        }
        @media (max-width: 980px) {
            .legal-main-grid { grid-template-columns: 1fr; }
        }
        .dl-left-stack { display: flex; flex-direction: column; gap: 16px; min-width: 0; }
        .dl-right-col { min-width: 0; }
        .dl-card {
            background: #FFFFFF;
            border-radius: 16px;
            border: 1px solid #E2E8F0;
            box-shadow: 0 4px 16px rgba(11, 49, 91, .04);
            padding: 16px 20px;
        }
        .dl-card-head {
            display: flex; align-items: center; justify-content: space-between; gap: 10px;
            margin-bottom: 10px;
        }
        .dl-card-head h2 { margin: 0; font-size: 15px; font-weight: 800; color: #0B315B; }
        .dl-list-row {
            display: flex; align-items: center; gap: 12px;
            padding: 10px 0; border-top: 1px solid #F1F5F9;
            text-decoration: none; color: #0F172A; transition: background-color .12s;
        }
        .dl-list-row:hover { background: #F8FAFC; }
        .dl-date { font-size: 11.5px; font-weight: 800; min-width: 52px; letter-spacing: .02em; flex-shrink: 0; }
        .dl-date--red { color: #DC2626; }
        .dl-date--amber { color: #B45309; }
        .dl-date--blue { color: #1769C2; }
        .dl-row-title { font-size: 13.5px; font-weight: 600; color: #0F172A; flex: 1; min-width: 0; overflow: hidden; text-overflow: ellipsis; white-space: nowrap; }
        .dl-row-tag { font-size: 11px; font-weight: 700; color: #64748B; background: #F1F5F9; padding: 2px 8px; border-radius: 9999px; flex-shrink: 0; }
        .dl-empty { padding: 14px 4px; text-align: center; font-size: 12.5px; color: #64748B; }

        .dl-act-grid { display: grid; grid-template-columns: auto 1fr; gap: 18px; align-items: center; padding: 4px 0 6px; }
        @media (max-width: 560px) { .dl-act-grid { grid-template-columns: 1fr; justify-items: center; } }
        .dl-ring-wrap { display: flex; flex-direction: column; align-items: center; gap: 6px; }
        .dl-ring-svg { width: 108px; height: 108px; }
        .dl-ring-lbl { font-size: 11.5px; font-weight: 600; color: #64748B; text-align: center; }
        .dl-bars-wrap { width: 100%; min-width: 0; }
        .dl-bars-svg { width: 100%; max-height: 126px; display: block; }
        .dl-act-caption { margin-top: 8px; padding-top: 8px; border-top: 1px solid #F1F5F9; text-align: center; font-size: 12.5px; font-weight: 600; color: #64748B; }

        .dl-agenda-row { display: flex; align-items: center; gap: 12px; padding: 8px 0; border-top: 1px solid #F1F5F9; }
        .dl-agenda-time { font-size: 13px; font-weight: 700; color: #1769C2; min-width: 46px; flex-shrink: 0; }
        .dl-agenda-title { font-size: 13.5px; font-weight: 600; color: #0F172A; text-decoration: none; flex: 1; min-width: 0; overflow: hidden; text-overflow: ellipsis; white-space: nowrap; }
        .dl-agenda-title:hover { color: #1769C2; }
        .dl-agenda-day { font-size: 11.5px; font-weight: 600; color: #64748B; }
        .dl-agenda-join { font-size: 11.5px; font-weight: 700; color: #1769C2; background: #EFF6FF; border: 1px solid #BFDBFE; padding: 3px 10px; border-radius: 9999px; text-decoration: none; flex-shrink: 0; }

        .dl-satje-head { padding-bottom: 12px; border-bottom: 1px solid #F1F5F9; }
        .dl-satje-title { display: flex; align-items: center; gap: 8px; font-size: 15px; font-weight: 800; color: #0B315B; }
        .dl-satje-count { display: inline-flex; align-items: center; justify-content: center; min-width: 22px; height: 22px; padding: 0 6px; border-radius: 9999px; background: #FEE2E2; color: #DC2626; font-size: 11.5px; font-weight: 800; }
        .dl-satje-sub { margin-top: 4px; font-size: 12.5px; color: #64748B; }
        .dl-satje-list { display: flex; flex-direction: column; }
        .dl-satje-item { padding: 12px 0 12px 12px; border-bottom: 1px solid #F1F5F9; border-left: 3px solid #DC2626; margin-top: 10px; }
        .dl-satje-item-title { font-size: 13.5px; font-weight: 700; color: #0B315B; }
        .dl-satje-item-time { font-size: 12px; color: #64748B; margin: 3px 0 6px; }
        .dl-satje-link { font-size: 12.5px; font-weight: 600; color: #1769C2; text-decoration: none; }
        .dl-satje-link:hover { text-decoration: underline; }
        .dl-satje-pending { padding: 18px 12px; margin-top: 12px; background: #F8FAFC; border: 1px dashed #CBD5E1; border-radius: 12px; text-align: center; }
        .dl-satje-pending p { margin: 10px 0 12px; font-size: 12.5px; color: #64748B; line-height: 1.45; }
        .dl-satje-pill { display: inline-flex; padding: 4px 10px; border-radius: 9999px; background: #FFF3D6; color: #92400E; font-size: 11.5px; font-weight: 700; }
        .dl-satje-pill--ok { background: #DDF7E7; color: #166534; }
        .dl-satje-foot { margin-top: 14px; padding-top: 12px; border-top: 1px solid #F1F5F9; display: flex; flex-direction: column; gap: 10px; align-items: center; }
        .dl-btn-outline { display: inline-flex; align-items: center; justify-content: center; width: 100%; box-sizing: border-box; padding: 9px 14px; border-radius: 10px; border: 1px solid #E2E8F0; background: #FFFFFF; color: #1769C2; font-size: 12.5px; font-weight: 700; text-decoration: none; }
        .dl-btn-outline:hover { background: #EFF6FF; border-color: #1769C2; }
        .dl-satje-ext { font-size: 12.5px; font-weight: 600; color: #1769C2; text-decoration: none; }
        .dl-satje-ext:hover { text-decoration: underline; }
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
                <div id="popLegalNotif" class="legal-popover legal-notifications" onclick="if(event)event.stopPropagation();">
                    <div class="ln-head">
                        <div class="ln-head-left">
                            <span class="ln-head-ic" aria-hidden="true">
                                <svg width="17" height="17" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.75" stroke-linecap="round" stroke-linejoin="round"><path d="M18 8A6 6 0 0 0 6 8c0 7-3 9-3 9h18s-3-2-3-9"></path><path d="M13.73 21a2 2 0 0 1-3.46 0"></path></svg>
                            </span>
                            <div style="min-width:0;">
                                <div class="ln-head-title">Centro de Alertas Legales</div>
                                <div class="ln-head-sub">Plazos críticos, SATJE y solicitudes</div>
                            </div>
                        </div>
                        <span id="lblNotifUnreadCount" class="ln-unread-pill<%= TotalNotifSinLeer > 0 ? " has-unread" : "" %>"><span id="lblNotifUnreadText"><%= TotalNotifSinLeer %> sin leer</span></span>
                    </div>
                    <div class="ln-tabs">
                        <button type="button" class="ln-tab is-active" data-cat-tab="all" onclick="filtrarNotifsCat('all', this, event)">
                            <span>Todas</span>
                            <span id="cntTabAll" class="ln-tab-cnt"><%= CntNotifTodas %></span>
                        </button>
                        <button type="button" class="ln-tab" data-cat-tab="plazos" onclick="filtrarNotifsCat('plazos', this, event)">
                            <span>Plazos</span>
                            <span id="cntTabPlazos" class="ln-tab-cnt"><%= CntNotifPlazos %></span>
                        </button>
                        <button type="button" class="ln-tab" data-cat-tab="satje" onclick="filtrarNotifsCat('satje', this, event)">
                            <span>SATJE</span>
                            <span id="cntTabSatje" class="ln-tab-cnt"><%= CntNotifSatje %></span>
                        </button>
                        <button type="button" class="ln-tab" data-cat-tab="solicitudes" onclick="filtrarNotifsCat('solicitudes', this, event)">
                            <span>Solicitudes</span>
                            <span id="cntTabSolicitudes" class="ln-tab-cnt"><%= CntNotifSolicitudes %></span>
                        </button>
                    </div>
                    <div class="ln-actions-bar">
                        <button type="button" class="ln-act-btn" onclick="marcarTodasLeidas(event)">
                            <svg width="13" height="13" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.75" stroke-linecap="round" stroke-linejoin="round"><polyline points="20 6 9 17 4 12"/></svg>
                            <span>Marcar todas como leídas</span>
                        </button>
                        <button type="button" class="ln-act-btn ln-act-btn--muted" onclick="limpiarNotifsLeidas(event)">
                            <svg width="13" height="13" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.75" stroke-linecap="round" stroke-linejoin="round"><polyline points="3 6 5 6 21 6"/><path d="M19 6l-1 14a2 2 0 0 1-2 2H8a2 2 0 0 1-2-2L5 6"/></svg>
                            <span>Limpiar leídas</span>
                        </button>
                    </div>
                    <div class="ln-list" id="listNotifItems">
                        <%= HtmlNotifPlazos %>
                        <%= HtmlNotifSatje %>
                        <%= HtmlNotifSolicitudes %>
                        <div id="lblNotifEmpty" class="ln-empty" style="<%= (string.IsNullOrEmpty(HtmlNotifPlazos) && string.IsNullOrEmpty(HtmlNotifSatje) && string.IsNullOrEmpty(HtmlNotifSolicitudes)) ? "" : "display:none;" %>">
                            <span class="ln-empty-ic">
                                <svg width="20" height="20" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.75" stroke-linecap="round" stroke-linejoin="round"><polyline points="20 6 9 17 4 12"/></svg>
                            </span>
                            <div class="ln-empty-tit">Todo al día</div>
                            <div class="ln-empty-sub">No tienes alertas pendientes por revisar</div>
                        </div>
                    </div>
                    <div class="ln-footer">
                        <span role="button" tabindex="0" class="ln-foot-link" onclick="window.location.href='Asuntos.aspx?filtro=vencidas'">
                            <svg width="13" height="13" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.75" stroke-linecap="round" stroke-linejoin="round"><line x1="8" y1="6" x2="21" y2="6"/><line x1="8" y1="12" x2="21" y2="12"/><line x1="8" y1="18" x2="21" y2="18"/><line x1="3" y1="6" x2="3.01" y2="6"/><line x1="3" y1="12" x2="3.01" y2="12"/><line x1="3" y1="18" x2="3.01" y2="18"/></svg>
                            <span>Ver vencidas</span>
                        </span>
                        <span role="button" tabindex="0" class="ln-foot-link ln-foot-link--primary" onclick="window.location.href='Solicitudes.aspx'">
                            <span>Bandeja de Solicitudes</span>
                            <svg width="13" height="13" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.75" stroke-linecap="round" stroke-linejoin="round"><line x1="5" y1="12" x2="19" y2="12"/><polyline points="12 5 19 12 12 19"/></svg>
                        </span>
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
                <div class="kpi-sub success">↑ +<%= KpiActivosMes %> abiertos este mes</div>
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

    <!-- FILA PRINCIPAL -->
    <div class="legal-main-grid">

        <div class="dl-left-stack">
            <section class="dl-card">
                <div class="dl-card-head">
                    <h2>Pendientes y vencimientos</h2>
                    <a href="Tareas.aspx" class="btn-ver-todos">Ver todos</a>
                </div>
                <div>
                    <%= ObtenerPendientesYVencimientosHtml() %>
                </div>
            </section>

            <section class="dl-card">
                <div class="dl-card-head">
                    <h2>Actividad jurídica</h2>
                    <a href="Solicitudes.aspx" style="font-size:12px;color:#1769C2;font-weight:700;text-decoration:none;">Solicitudes →</a>
                </div>
                <%= ObtenerActividadJuridicaHtml() %>
            </section>

            <section class="dl-card">
                <div class="dl-card-head">
                    <h2>Próxima agenda</h2>
                    <a href="Calendario.aspx" style="font-size:12px;color:#1769C2;font-weight:700;text-decoration:none;">Ver calendario →</a>
                </div>
                <div>
                    <%= ObtenerAgendaHoyHtml() %>
                </div>
            </section>
        </div>

        <aside class="dl-right-col">
            <section class="dl-card">
                <%= ObtenerCasilleroSatjeHtml() %>
            </section>
        </aside>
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

    function cerrarPopoversLegal(incluirNotif) {
        var pops = document.querySelectorAll('.legal-popover');
        for (var i = 0; i < pops.length; i++) {
            if (!incluirNotif && pops[i].id === 'popLegalNotif') continue;
            pops[i].classList.remove('open');
        }
        var chip = document.getElementById('btnLegalProfile');
        if (chip) chip.classList.remove('is-open');
    }

    function toggleLegalPopover(id, ev) {
        if (ev) ev.stopPropagation();
        var el = document.getElementById(id);
        var wasOpen = el && el.classList.contains('open');
        cerrarPopoversLegal(true);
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

    var notifCatActual = 'all';

    function filtrarNotifsCat(cat, btn, ev) {
        if (ev) ev.stopPropagation();
        notifCatActual = cat || 'all';
        var tabs = document.querySelectorAll('#popLegalNotif .ln-tab');
        for (var i = 0; i < tabs.length; i++) {
            tabs[i].classList.toggle('is-active', tabs[i].getAttribute('data-cat-tab') === notifCatActual);
        }
        actualizarContadorNotifs();
    }

    function actualizarContadorNotifs() {
        var badge = document.getElementById('bellBadgeNum');
        var lblCnt = document.getElementById('lblNotifUnreadCount');
        var lblTxt = document.getElementById('lblNotifUnreadText');
        var itemsAll = document.querySelectorAll('#popLegalNotif .ln-item');
        var restantes = document.querySelectorAll('#popLegalNotif .ln-item:not(.is-read)').length;
        var visiblesEnTab = 0;
        var cntPlazos = 0, cntSatje = 0, cntSol = 0;
        for (var i = 0; i < itemsAll.length; i++) {
            var it = itemsAll[i];
            var cat = it.getAttribute('data-cat') || 'plazos';
            if (cat === 'satje') cntSatje++;
            else if (cat === 'solicitudes') cntSol++;
            else cntPlazos++;
            var show = (notifCatActual === 'all') || (cat === notifCatActual);
            it.style.display = show ? '' : 'none';
            if (show) visiblesEnTab++;
        }
        var elAll = document.getElementById('cntTabAll');
        var elPlz = document.getElementById('cntTabPlazos');
        var elSat = document.getElementById('cntTabSatje');
        var elSol = document.getElementById('cntTabSolicitudes');
        if (elAll) elAll.textContent = itemsAll.length;
        if (elPlz) elPlz.textContent = cntPlazos;
        if (elSat) elSat.textContent = cntSatje;
        if (elSol) elSol.textContent = cntSol;

        if (badge) {
            if (restantes > 0) { badge.textContent = restantes; badge.style.display = ''; }
            else { badge.style.display = 'none'; }
        }
        if (lblCnt) {
            if (lblTxt) lblTxt.textContent = restantes + ' sin leer';
            else lblCnt.textContent = restantes + ' sin leer';
            lblCnt.classList.toggle('has-unread', restantes > 0);
        }
        var emptyEl = document.getElementById('lblNotifEmpty');
        if (emptyEl) emptyEl.style.display = (visiblesEnTab === 0) ? '' : 'none';
    }

    function marcarNotifLeida(el, url) {
        if (!el) return;
        var key = el.getAttribute('data-notif-key') || '';
        if (!el.classList.contains('is-read')) {
            el.classList.add('is-read');
            actualizarContadorNotifs();
            if (key) {
                fetch('GuardarPerfilUsuario.ashx?accion=leernotif&key=' + encodeURIComponent(key), {
                    method: 'POST', credentials: 'same-origin', keepalive: true
                }).catch(function () { });
            }
        }
        if (url) {
            setTimeout(function () { window.location.href = url; }, 120);
        }
    }

    function descartarNotif(btn, ev) {
        if (ev) ev.stopPropagation();
        var item = btn ? btn.closest('.ln-item') : null;
        if (!item) return;
        var key = item.getAttribute('data-notif-key') || '';
        item.parentNode.removeChild(item);
        actualizarContadorNotifs();
        if (key) {
            fetch('GuardarPerfilUsuario.ashx?accion=descartarnotif&key=' + encodeURIComponent(key), {
                method: 'POST', credentials: 'same-origin', keepalive: true
            }).catch(function () { });
        }
    }

    function marcarTodasLeidas(ev) {
        if (ev) ev.stopPropagation();
        var items = document.querySelectorAll('#popLegalNotif .ln-item:not(.is-read)');
        var keys = [];
        for (var i = 0; i < items.length; i++) {
            items[i].classList.add('is-read');
            var k = items[i].getAttribute('data-notif-key');
            if (k) keys.push(k);
        }
        actualizarContadorNotifs();
        if (keys.length) {
            fetch('GuardarPerfilUsuario.ashx?accion=marcartodas', {
                method: 'POST',
                credentials: 'same-origin',
                headers: { 'Content-Type': 'application/x-www-form-urlencoded; charset=UTF-8' },
                body: 'keys=' + encodeURIComponent(keys.join(',')),
                keepalive: true
            }).catch(function () { });
        }
    }

    function limpiarNotifsLeidas(ev) {
        if (ev) ev.stopPropagation();
        var items = document.querySelectorAll('#popLegalNotif .ln-item.is-read');
        var keys = [];
        for (var i = 0; i < items.length; i++) {
            var k = items[i].getAttribute('data-notif-key');
            if (k) keys.push(k);
            items[i].parentNode.removeChild(items[i]);
        }
        actualizarContadorNotifs();
        fetch('GuardarPerfilUsuario.ashx?accion=limpiarnotifs', {
            method: 'POST',
            credentials: 'same-origin',
            headers: { 'Content-Type': 'application/x-www-form-urlencoded; charset=UTF-8' },
            body: 'keys=' + encodeURIComponent(keys.join(',')),
            keepalive: true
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
            '<div class="rpt-head"><div style="display:flex;align-items:center;gap:12px;"><img src="<%= ResolveUrl("~/Legal/img/numeros-one-logo.jpg") %>" alt="Números - Asesoría Legal y Tributaria" style="height:44px;width:auto;object-fit:contain;" /><div><div class="rpt-brand">Números - Asesoría Legal y Tributaria</div><div class="rpt-sub">Informe Ejecutivo de Gestión — <%= HttpUtility.JavaScriptStringEncode(PeriodoEtiqueta) %></div></div></div>' +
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
            '<div class="rpt-foot"><span>Números - Asesoría Legal y Tributaria</span><span>Documento interno de gestión</span></div>' +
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

    document.addEventListener('click', function (e) {
        if (e && e.target && (e.target.closest('#popLegalNotif') || e.target.closest('#btnLegalBell'))) return;
        cerrarPopoversLegal(true);
    });
    document.addEventListener('keydown', function (e) {
        if (e && e.key === 'Escape') cerrarPopoversLegal(true);
    });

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
        var nomActual = (legalPerfilActual && legalPerfilActual.nombre) ? legalPerfilActual.nombre.trim() : '';
        var rolActual = (legalPerfilActual && legalPerfilActual.rol) ? legalPerfilActual.rol.trim() : '';
        document.getElementById('txtPerfilNombre').value = (nomActual === 'Abg' || nomActual === 'Mi perfil') ? '' : nomActual;
        document.getElementById('txtPerfilRol').value = (rolActual === 'Asistente Legal' || rolActual === 'Configurar cargo') ? '' : rolActual;
        tempPerfilFoto = (legalPerfilActual && legalPerfilActual.foto) || '';
        actualizarPreviewFotoPerfil();
        document.getElementById('modalPerfilLegal').classList.add('open');
    }

    function cerrarModalPerfilLegal() {
        document.getElementById('modalPerfilLegal').classList.remove('open');
    }

    function guardarPerfilLegal() {
        var nombre = (document.getElementById('txtPerfilNombre').value || '').trim();
        var rol = (document.getElementById('txtPerfilRol').value || '').trim();
        if (!nombre) {
            if (window.Swal) Swal.fire({ icon: 'warning', title: 'Nombre requerido', text: 'Ingresa tu nombre visible.' });
            return;
        }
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

<div id="modalPerfilLegal" class="legal-profile-modal-bg" onclick="var cs=document.getElementById('cselectPerfilRol');if(cs&&!cs.contains(event.target))cs.classList.remove('open');">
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
        <input type="text" id="txtPerfilNombre" placeholder="Ingresa tu nombre" oninput="actualizarPreviewFotoPerfil()" />
        <label for="txtPerfilRol">Cargo / Rol</label>
        <input type="text" id="txtPerfilRol" autocomplete="off" placeholder="Ingresa tu cargo o rol" />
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
    <div class="legal-profile-modal" style="max-width:520px;padding:0;overflow:hidden;border-radius:16px;border:1px solid #e2e8f0;background:#f8fafc;">
        <div style="background:#0B2545;color:#fff;padding:16px 20px;display:flex;align-items:center;justify-content:space-between;gap:12px;">
            <div style="display:flex;align-items:center;gap:11px;">
                <svg width="20" height="20" viewBox="0 0 24 24" fill="none" stroke="#ffffff" stroke-width="2" stroke-linecap="round" stroke-linejoin="round"><path d="M10 13a5 5 0 0 0 7.54.54l3-3a5 5 0 0 0-7.07-7.07l-1.72 1.71"/><path d="M14 11a5 5 0 0 0-7.54-.54l-3 3a5 5 0 0 0 7.07 7.07l1.71-1.71"/></svg>
                <div>
                    <h3 style="margin:0;font-size:17px;font-weight:700;color:#fff !important;line-height:1.2;">Mis conexiones</h3>
                    <div style="font-size:12px;color:#cbd5e1;margin-top:2px;">Administra tus herramientas de trabajo</div>
                </div>
            </div>
            <span role="button" tabindex="0" onclick="cerrarModalConexionesLegal()" style="color:#fff;font-size:18px;cursor:pointer;padding:4px 8px;line-height:1;">✕</span>
        </div>

        <div id="boxConexionesEstado" style="padding:16px 18px;display:flex;flex-direction:column;gap:12px;">
            <div style="font-size:13px;color:#64748b;padding:14px;border:1px solid #e2e8f0;border-radius:12px;background:#fff;">Cargando estado...</div>
        </div>
    </div>
</div>
<script>
    var _connEstado = { google: {}, microsoft: {} };
    var _connProvSel = 'GOOGLE';
    var _connSvcCorreo = true;
    var _connSvcCal = true;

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
    function selProvConexion(prov) {
        _connProvSel = prov;
        renderModalConexiones();
    }
    function toggleSvcConexion(tipo) {
        if (tipo === 'correo') _connSvcCorreo = !_connSvcCorreo;
        else _connSvcCal = !_connSvcCal;
        if (!_connSvcCorreo && !_connSvcCal) {
            if (tipo === 'correo') _connSvcCorreo = true;
            else _connSvcCal = true;
        }
        renderModalConexiones();
    }
    function renderModalConexiones() {
        var box = document.getElementById('boxConexionesEstado');
        if (!box) return;
        var g = _connEstado.google || {};
        var m = _connEstado.microsoft || {};
        var cp = _connEstado.corporativo || {};
        var selInfo = (_connProvSel === 'GOOGLE') ? g : (_connProvSel === 'MICROSOFT' ? m : cp);
        var conectadoSel = !!(selInfo && selInfo.conectado);
        var hayConectado = !!(g.conectado || m.conectado || cp.conectado);
        var badgeTxt = conectadoSel ? ('Conectado' + (selInfo.correo ? ': ' + selInfo.correo : '')) : (hayConectado ? 'Otro conectado' : 'Sin conectar');
        var badgeStyle = conectadoSel
            ? 'background:#DDF7E7;color:#166534;'
            : 'background:#F1F5F9;color:#475569;';

        function radioIco(active) {
            return active
                ? '<svg width="20" height="20" viewBox="0 0 24 24" fill="none" stroke="#1769C2" stroke-width="2"><circle cx="12" cy="12" r="9"/><path d="m9 12 2 2 4-4"/></svg>'
                : '<span style="width:18px;height:18px;border-radius:50%;background:#94A3B8;display:inline-block;"></span>';
        }
        function checkSvcIco(on) {
            return on
                ? '<span style="width:22px;height:22px;border-radius:50%;background:#0F172A;color:#fff;display:inline-flex;align-items:center;justify-content:center;"><svg width="13" height="13" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2.6"><path d="M20 6 9 17l-5-5"/></svg></span>'
                : '<span style="width:22px;height:22px;border-radius:50%;border:1.5px solid #CBD5E1;background:#fff;display:inline-block;"></span>';
        }

        var gBorder = _connProvSel === 'GOOGLE' ? '1.5px solid #1769C2' : '1px solid #E2E8F0';
        var cBorder = _connProvSel === 'CORPORATIVO_IMAP' ? '1.5px solid #1769C2' : '1px solid #E2E8F0';
        var gSub = g.conectado ? ('Conectado: ' + (g.correo || 'Cuenta Google')) : 'Gmail y Google Calendar';
        var cSub = cp.conectado ? ('Conectado: ' + (cp.correo || 'Correo corporativo')) : 'Cuenta de correo de la firma';

        var corpFormHtml = '';
        if (_connProvSel === 'CORPORATIVO_IMAP' && !conectadoSel) {
            corpFormHtml =
                '<div style="background:#F8FAFC;border:1px solid #E2E8F0;border-radius:11px;padding:12px 13px;margin-top:8px;display:flex;flex-direction:column;gap:8px;">' +
                    '<input id="connCorpEmail" name="corp_mail_personal_nc" type="email" autocomplete="off" placeholder="tu.nombre@numerosasesores.com" style="width:100%;box-sizing:border-box;padding:9px 11px;border:1px solid #CBD5E1;border-radius:9px;font-size:13px;background:#fff;cursor:text;" />' +
                    '<input id="connCorpPass" name="corp_key_personal_nc" type="password" autocomplete="new-password" placeholder="Contraseña de tu correo" style="width:100%;box-sizing:border-box;padding:9px 11px;border:1px solid #CBD5E1;border-radius:9px;font-size:13px;background:#fff;cursor:text;" />' +
                '</div>';
        }

        var accHtml = '';
        if (_connProvSel === 'CORPORATIVO_IMAP') {
            accHtml = conectadoSel
                ? '<span role="button" tabindex="0" class="legal-pm-btn legal-pm-btn--cancel" onclick="desvincularOAuthLegal(\'CORPORATIVO_IMAP\')" style="width:100%;box-sizing:border-box;color:#B91C1C !important;border-color:#FECACA !important;">Desconectar correo corporativo</span>'
                : '<span role="button" tabindex="0" class="legal-pm-btn legal-pm-btn--save" onclick="vincularCorreoCorpPersonal()" style="width:100%;box-sizing:border-box;">Vincular correo corporativo</span>';
        } else if (conectadoSel) {
            accHtml =
                '<div style="display:flex;gap:8px;">' +
                    '<span role="button" tabindex="0" class="legal-pm-btn legal-pm-btn--save" onclick="iniciarOAuthLegal(\'' + _connProvSel + '\')" style="flex:1;">Cambiar cuenta de ' + (_connProvSel === 'GOOGLE' ? 'Google' : 'Microsoft') + '</span>' +
                    '<span role="button" tabindex="0" class="legal-pm-btn legal-pm-btn--cancel" onclick="desvincularOAuthLegal(\'' + _connProvSel + '\')" style="color:#B91C1C !important;border-color:#FECACA !important;">Desconectar</span>' +
                '</div>';
        } else {
            accHtml =
                '<span role="button" tabindex="0" class="legal-pm-btn legal-pm-btn--save" onclick="iniciarOAuthLegal(\'' + _connProvSel + '\')" style="width:100%;box-sizing:border-box;">Vincular cuenta de ' + (_connProvSel === 'GOOGLE' ? 'Google' : 'Microsoft') + '</span>';
        }

        box.innerHTML =
            '<div style="background:#fff;border:1px solid #E2E8F0;border-radius:14px;padding:14px 16px;">' +
                '<div style="display:flex;align-items:center;justify-content:space-between;gap:8px;margin-bottom:4px;">' +
                    '<div style="font-size:14px;font-weight:700;color:#0F172A;">Mi cuenta de trabajo</div>' +
                    '<span style="font-size:11.5px;font-weight:600;padding:3px 10px;border-radius:999px;' + badgeStyle + '">' + escOAuthHtml(badgeTxt) + '</span>' +
                '</div>' +
                '<div style="font-size:12px;color:#64748B;margin-bottom:10px;">Selecciona el servicio que utilizas habitualmente.</div>' +
                '<div style="display:flex;flex-direction:column;gap:8px;">' +
                    '<div onclick="selProvConexion(\'GOOGLE\')" style="border:' + gBorder + ';border-radius:11px;padding:11px 13px;display:flex;align-items:center;justify-content:space-between;gap:10px;cursor:pointer;background:#fff;">' +
                        '<div style="display:flex;align-items:center;gap:12px;">' +
                            '<svg width="24" height="24" viewBox="0 0 24 24"><path fill="#EA4335" d="M12 10.2v3.9h5.5c-.24 1.25-.96 2.31-2.04 3.02l3.3 2.56c1.92-1.77 3.03-4.38 3.03-7.48 0-.72-.06-1.41-.19-2.08H12z"/><path fill="#4285F4" d="M21.8 12.2c0-.72-.06-1.41-.19-2.08H12v3.9h5.5c-.24 1.25-.96 2.31-2.04 3.02l3.3 2.56c1.92-1.77 3.04-4.3 3.04-7.4z"/><path fill="#FBBC05" d="M5.27 14.29A5.99 5.99 0 0 1 4.95 12c0-.8.14-1.57.32-2.29L1.97 7.15A9.97 9.97 0 0 0 1 12c0 1.61.39 3.14 1.07 4.49l3.2-2.2z"/><path fill="#34A853" d="M12 22c2.7 0 4.96-.9 6.62-2.42l-3.3-2.56c-.9.6-2.04.96-3.32.96-2.55 0-4.71-1.72-5.48-4.04l-3.25 2.51C4.92 19.69 8.21 22 12 22z"/></svg>' +
                            '<div><div style="font-size:13.5px;font-weight:700;color:#0F172A;">Google</div><div style="font-size:12px;color:#64748B;">' + escOAuthHtml(gSub) + '</div></div>' +
                        '</div>' +
                        radioIco(_connProvSel === 'GOOGLE') +
                    '</div>' +

                    '<div onclick="selProvConexion(\'CORPORATIVO_IMAP\')" style="border:' + cBorder + ';border-radius:11px;padding:11px 13px;display:flex;align-items:center;justify-content:space-between;gap:10px;cursor:pointer;background:#fff;">' +
                        '<div style="display:flex;align-items:center;gap:12px;">' +
                            '<span style="width:24px;height:24px;border-radius:6px;background:#EFF6FF;color:#0B315B;display:inline-flex;align-items:center;justify-content:center;"><svg width="16" height="16" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2"><rect x="2" y="4" width="20" height="16" rx="2"/><path d="m22 7-8.97 5.7a1.94 1.94 0 0 1-2.06 0L2 7"/></svg></span>' +
                            '<div><div style="font-size:13.5px;font-weight:700;color:#0F172A;">Correo corporativo</div><div style="font-size:12px;color:#64748B;">' + escOAuthHtml(cSub) + '</div></div>' +
                        '</div>' +
                        radioIco(_connProvSel === 'CORPORATIVO_IMAP') +
                    '</div>' +
                '</div>' +
                corpFormHtml +
            '</div>' +

            (_connProvSel === 'CORPORATIVO_IMAP' ? '' :
            '<div style="background:#fff;border:1px solid #E2E8F0;border-radius:14px;padding:14px 16px;">' +
                '<div style="font-size:13.5px;font-weight:700;color:#0F172A;margin-bottom:10px;">Servicios que deseo utilizar</div>' +
                '<div onclick="toggleSvcConexion(\'correo\')" style="display:flex;align-items:center;justify-content:space-between;gap:10px;padding:8px 0;border-bottom:1px solid #F1F5F9;cursor:pointer;">' +
                    '<div style="display:flex;align-items:center;gap:12px;">' +
                        '<span style="width:36px;height:36px;border-radius:10px;background:#EFF6FF;color:#1769C2;display:inline-flex;align-items:center;justify-content:center;"><svg width="17" height="17" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2"><rect x="2" y="4" width="20" height="16" rx="2"/><path d="m22 7-8.97 5.7a1.94 1.94 0 0 1-2.06 0L2 7"/></svg></span>' +
                        '<div><div style="font-size:13.5px;font-weight:700;color:#0F172A;">Mi correo electr&oacute;nico</div><div style="font-size:12px;color:#64748B;">Enviar comunicaciones y documentos.</div></div>' +
                    '</div>' +
                    checkSvcIco(_connSvcCorreo) +
                '</div>' +
                '<div onclick="toggleSvcConexion(\'calendario\')" style="display:flex;align-items:center;justify-content:space-between;gap:10px;padding:10px 0 2px;cursor:pointer;">' +
                    '<div style="display:flex;align-items:center;gap:12px;">' +
                        '<span style="width:36px;height:36px;border-radius:10px;background:#EFF6FF;color:#1769C2;display:inline-flex;align-items:center;justify-content:center;"><svg width="17" height="17" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2"><rect x="3" y="4" width="18" height="18" rx="2"/><path d="M16 2v4M8 2v4M3 10h18"/></svg></span>' +
                        '<div><div style="font-size:13.5px;font-weight:700;color:#0F172A;">Mi calendario</div><div style="font-size:12px;color:#64748B;">Sincronizar reuniones y audiencias.</div></div>' +
                    '</div>' +
                    checkSvcIco(_connSvcCal) +
                '</div>' +
            '</div>') +

            accHtml +

            '<div style="display:flex;align-items:center;justify-content:center;gap:6px;font-size:12px;color:#64748B;padding-top:2px;">' +
                '<svg width="14" height="14" viewBox="0 0 24 24" fill="none" stroke="#16A34A" stroke-width="2"><path d="M12 22s8-4 8-10V5l-8-3-8 3v7c0 6 8 10 8 10z"/><path d="m9 12 2 2 4-4"/></svg>' +
                '<span>Conexi&oacute;n segura y permisos individuales.</span>' +
            '</div>';
        var ce = document.getElementById('connCorpEmail');
        var cpw = document.getElementById('connCorpPass');
        if (ce) ce.value = '';
        if (cpw) cpw.value = '';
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
                _connEstado = res;
                if (res.corporativo && res.corporativo.conectado && !(res.google && res.google.conectado)) _connProvSel = 'CORPORATIVO_IMAP';
                renderModalConexiones();
            })
            .catch(function () {
                box.innerHTML = '<div style="color:#b42318;font-size:13px;">Error de conexi&oacute;n al consultar integraciones.</div>';
            });
    }
    function vincularCorreoCorpPersonal() {
        var cor = (document.getElementById('connCorpEmail') ? document.getElementById('connCorpEmail').value : '').trim();
        var clv = (document.getElementById('connCorpPass') ? document.getElementById('connCorpPass').value : '');
        if (!cor || !clv) {
            Swal.fire('Campos requeridos', 'Ingresa tu correo corporativo y contraseña.', 'warning');
            return;
        }
        var fd = new FormData();
        fd.append('op', 'vincular_corp');
        fd.append('correo', cor);
        fd.append('clave', clv);
        fetch('VincularCuentaOAuth.ashx', { method: 'POST', body: fd, credentials: 'same-origin' })
            .then(function (r) {
                return r.text().then(function (txt) {
                    try { return JSON.parse(txt); }
                    catch (e) { return { success: false, error: 'Respuesta inesperada del servidor (HTTP ' + r.status + ').' }; }
                });
            })
            .then(function (res) {
                if (res && res.success) {
                    cargarEstadoConexionesLegal();
                    Swal.fire('Cuenta vinculada', 'Tu correo corporativo quedó conectado correctamente.', 'success');
                } else {
                    Swal.fire('No se pudo conectar', (res && res.error) || 'Verifica tu correo y contraseña.', 'error');
                }
            }).catch(function () {
                Swal.fire('Error de conexión', 'No se pudo validar el correo en este momento.', 'error');
            });
    }
    function iniciarOAuthLegal(prov) {
        var alc = (_connSvcCorreo && _connSvcCal) ? 'ambos' : (_connSvcCorreo ? 'correo' : 'calendario');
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
    var _bibLeidas = <%= JsonNotifLeidas %>;
    var _bibDescartadas = <%= JsonNotifDescartadas %>;
    fetch('BibliotecaOperacion.ashx?accion=avisos_resumen', { credentials: 'same-origin' })
        .then(function (r) { return r.json(); })
        .then(function (res) {
            if (!res || !res.ok || !res.total) return;
            var bibKey = 'BIB-AVISOS-' + res.total;
            if (_bibDescartadas.indexOf(bibKey) >= 0) return;
            var isRead = _bibLeidas.indexOf(bibKey) >= 0;
            var list = document.getElementById('listNotifItems');
            if (!list) return;
            var item = document.createElement('div');
            item.className = 'ln-item tone-warn' + (isRead ? ' is-read' : '');
            item.setAttribute('data-cat', 'plazos');
            item.setAttribute('data-notif-key', bibKey);
            item.onclick = function () { marcarNotifLeida(item, 'BibliotecaJuridica.aspx?tab=AVISOS'); };
            item.innerHTML = '<span class="ln-prio-dot" aria-hidden="true"></span>' +
                '<span class="ln-type-ic" aria-hidden="true"><svg width="14" height="14" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.75" stroke-linecap="round" stroke-linejoin="round"><path d="M10.29 3.86L1.82 18a2 2 0 0 0 1.71 3h16.94a2 2 0 0 0 1.71-3L13.71 3.86a2 2 0 0 0-3.42 0z"/><line x1="12" y1="9" x2="12" y2="13"/><line x1="12" y1="17" x2="12.01" y2="17"/></svg></span>' +
                '<div class="ln-body"><div class="ln-row-top"><span class="ln-tit">' + res.total + ' norma(s) con aviso de reforma</span><span class="ln-tag">NORMATIVO</span></div>' +
                '<div class="ln-sub">' + (res.enUso > 0 ? (res.enUso + ' vinculada(s) a asuntos · ') : '') + 'Requiere verificación manual</div></div>' +
                '<span role="button" tabindex="0" class="ln-close" title="Ocultar alerta" onclick="descartarNotif(this, event)"><svg width="13" height="13" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.75" stroke-linecap="round" stroke-linejoin="round"><line x1="18" y1="6" x2="6" y2="18"/><line x1="6" y1="6" x2="18" y2="18"/></svg></span>';
            list.insertBefore(item, list.firstChild);
            actualizarContadorNotifs();

            if (!isRead) {
                var bell = document.getElementById('btnLegalBell');
                if (bell && !bell.querySelector('.legal-bell-dot')) {
                    var dot = document.createElement('span');
                    dot.className = 'legal-bell-dot';
                    dot.style.cssText = 'position:absolute;top:6px;right:6px;width:8px;height:8px;border-radius:9999px;background:#ef4444;';
                    bell.style.position = 'relative';
                    bell.appendChild(dot);
                }
            }
        })
        .catch(function () { });

    if (document.querySelector('[data-satje-activo="1"]')) {
        setTimeout(function () { sincronizarSatjeDash(true); }, 1500);
        setInterval(function () { sincronizarSatjeDash(true); }, 900000);
    }
})();

function sincronizarSatjeDash(auto) {
    fetch('SatjeOperacion.ashx?op=sincronizar' + (auto ? '&auto=1' : ''), { method: 'POST', credentials: 'same-origin' })
        .then(function (r) { return r.json(); })
        .then(function (res) {
            if (!res) return;
            if (!auto) {
                if (res.success) {
                    Swal.fire({ icon: 'success', title: 'SATJE sincronizado', text: 'Nuevas notificaciones: ' + (res.nuevos || 0), timer: 1600, showConfirmButton: false })
                        .then(function () { if (res.nuevos > 0) window.location.reload(); });
                } else {
                    Swal.fire({ icon: 'warning', title: 'Aviso SATJE', text: res.error || 'No se pudo sincronizar.' });
                }
            } else if (res.success && res.nuevos > 0) {
                window.location.reload();
            }
        }).catch(function () { });
}

function confirmarPlazoSatje(id, fechaProp, titulo) {
    Swal.fire({
        title: 'Confirmar plazo judicial',
        html: '<div style="text-align:left;font-size:13px;color:#334155;">' +
              '<p style="margin:0 0 10px;">Revisa y confirma la fecha límite antes de crear la tarea en el sistema:</p>' +
              '<label style="display:block;font-weight:700;margin-bottom:4px;">Título de la tarea</label>' +
              '<input id="swSatjeTit" class="swal2-input" style="margin:0 0 10px;width:100%;box-sizing:border-box;" value="Plazo SATJE: ' + String(titulo || '').replace(/"/g, '&quot;') + '">' +
              '<label style="display:block;font-weight:700;margin-bottom:4px;">Fecha límite</label>' +
              '<input id="swSatjeFec" type="date" class="swal2-input" style="margin:0;width:100%;box-sizing:border-box;" value="' + String(fechaProp || '') + '">' +
              '</div>',
        showCancelButton: true,
        showDenyButton: true,
        confirmButtonText: 'Confirmar y crear tarea',
        denyButtonText: 'Descartar plazo',
        cancelButtonText: 'Cancelar',
        confirmButtonColor: '#0B315B',
        preConfirm: function () {
            var f = document.getElementById('swSatjeFec').value;
            var t = document.getElementById('swSatjeTit').value;
            if (!f) { Swal.showValidationMessage('Selecciona una fecha límite.'); return false; }
            return { fecha: f, titulo: t };
        }
    }).then(function (r) {
        if (r.isConfirmed && r.value) {
            var body = new URLSearchParams({ id: id, fechaLimite: r.value.fecha, titulo: r.value.titulo });
            fetch('SatjeOperacion.ashx?op=confirmar_plazo', {
                method: 'POST', headers: { 'Content-Type': 'application/x-www-form-urlencoded; charset=UTF-8' },
                body: body.toString(), credentials: 'same-origin'
            }).then(function (resp) { return resp.json(); }).then(function (res) {
                if (res && res.success) {
                    Swal.fire({ icon: 'success', title: 'Plazo confirmado', timer: 1400, showConfirmButton: false }).then(function () { window.location.reload(); });
                } else {
                    Swal.fire({ icon: 'error', title: 'Error', text: (res && res.error) || 'No se pudo confirmar.' });
                }
            });
        } else if (r.isDenied) {
            fetch('SatjeOperacion.ashx?op=descartar_plazo', {
                method: 'POST', headers: { 'Content-Type': 'application/x-www-form-urlencoded; charset=UTF-8' },
                body: 'id=' + encodeURIComponent(id), credentials: 'same-origin'
            }).then(function () { window.location.reload(); });
        }
    });
}
</script>
</asp:Content>
