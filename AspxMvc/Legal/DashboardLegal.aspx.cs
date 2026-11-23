//------------------------------------------------------------------------------
// DashboardLegal.aspx.cs con clase de conexión interna para evitar problemas de referencias en VS
//------------------------------------------------------------------------------
using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Linq;
using System.Text;
using System.Web;
using System.Web.UI;
using System.Web.UI.WebControls;

namespace AspxMvc.Legal
{
    public partial class DashboardLegal : System.Web.UI.Page
    {
        // Conexión directa encapsulada exclusivamente en este módulo
        private static readonly string CadenaConexionLegal =
            @"Data Source=68.178.204.190;Initial Catalog=SistemaJuridicoLocal;User ID=numericasoft;Password=NumericaEcuador2026$;Connect Timeout=30;";

        protected void Page_Load(object sender, EventArgs e)
        {
            if (!IsPostBack)
            {
                CargarDatosDashboard();
            }
        }

        protected int KpiActivos = 0;
        protected int KpiActivosMes = 0;
        protected int KpiPendientes = 0;
        protected int KpiUrgentes = 0;
        protected int KpiVencidas = 0;
        protected int KpiEnRevision = 0;
        protected int TotalExpedientes = 0;
        protected string HtmlPaisesLeyenda = "";
        protected string HtmlCargaAbogadas = "";
        protected string JsonPaisesLabels = "['Sin datos']";
        protected string JsonPaisesData = "[0]";
        protected string JsonPaisesColors = "['#e2e8f0']";
        protected string PerfilNombre = "Abg";
        protected string PerfilCargo = "Asistente Legal";
        protected string PerfilIniciales = "BJ";
        protected string PerfilFoto = "";
        protected int KpiSolicitudesNuevas = 0;
        protected string HtmlNotifSolicitudes = "";
        protected int TotalNotifSinLeer = 0;
        protected string NotifUrgKey = "";
        protected bool NotifUrgRead = false;
        protected string NotifVenKey = "";
        protected bool NotifVenRead = false;
        protected bool NotifUrgDiscarded = false;
        protected bool NotifVenDiscarded = false;
        protected string PeriodoActual = "semana";
        protected string PeriodoEtiqueta = "Esta semana";

        private static string ObtenerInicialesAbogada(string nombre)
        {
            if (string.IsNullOrWhiteSpace(nombre)) return "NA";
            string[] partes = nombre.Trim().Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            var validas = new System.Collections.Generic.List<string>();
            foreach (string p in partes)
            {
                string limpio = p.Trim('.');
                if (limpio.Equals("Dra", StringComparison.OrdinalIgnoreCase) ||
                    limpio.Equals("Dr", StringComparison.OrdinalIgnoreCase) ||
                    limpio.Equals("Abg", StringComparison.OrdinalIgnoreCase) ||
                    limpio.Equals("Ab", StringComparison.OrdinalIgnoreCase) ||
                    limpio.Equals("Lic", StringComparison.OrdinalIgnoreCase))
                    continue;
                validas.Add(limpio);
            }
            if (validas.Count >= 2)
                return (validas[0].Substring(0, 1) + validas[1].Substring(0, 1)).ToUpperInvariant();
            if (validas.Count == 1 && validas[0].Length >= 2)
                return validas[0].Substring(0, 2).ToUpperInvariant();
            if (validas.Count == 1)
                return validas[0].Substring(0, 1).ToUpperInvariant();
            return "NA";
        }

        private void CargarDatosDashboard()
        {
            string pReq = Request != null ? Convert.ToString(Request.QueryString["periodo"] ?? "").Trim().ToLowerInvariant() : "";
            string condFecha = "FechaApertura >= DATEADD(day, -7, CAST(GETDATE() AS DATE))";
            string condFechaAlias = "e.FechaApertura >= DATEADD(day, -7, CAST(GETDATE() AS DATE))";
            PeriodoActual = "semana";
            PeriodoEtiqueta = "Esta semana";
            if (pReq == "mes")
            {
                PeriodoActual = "mes";
                PeriodoEtiqueta = "Este mes";
                condFecha = "FechaApertura >= DATEFROMPARTS(YEAR(GETDATE()), MONTH(GETDATE()), 1)";
                condFechaAlias = "e.FechaApertura >= DATEFROMPARTS(YEAR(GETDATE()), MONTH(GETDATE()), 1)";
            }
            else if (pReq == "anio")
            {
                PeriodoActual = "anio";
                PeriodoEtiqueta = "Este año";
                condFecha = "FechaApertura >= DATEFROMPARTS(YEAR(GETDATE()), 1, 1)";
                condFechaAlias = "e.FechaApertura >= DATEFROMPARTS(YEAR(GETDATE()), 1, 1)";
            }

            try
            {
                using (SqlConnection con = new SqlConnection(CadenaConexionLegal))
                {
                    con.Open();

                    // 1. KPIs reales desde LegalExpedientes filtrados por período
                    string queryKpis = @"
                        SELECT
                            ISNULL(SUM(CASE WHEN UPPER(ISNULL(Estado,'')) = 'ACTIVO' THEN 1 ELSE 0 END), 0) AS Activos,
                            ISNULL(SUM(CASE WHEN UPPER(ISNULL(Estado,'')) = 'ACTIVO' AND FechaApertura >= DATEADD(day, -30, GETDATE()) THEN 1 ELSE 0 END), 0) AS ActivosMes,
                            ISNULL(SUM(CASE WHEN UPPER(ISNULL(Estado,'')) LIKE '%PEND%' OR UPPER(ISNULL(Estado,'')) LIKE '%PROCESO%' THEN 1 ELSE 0 END), 0) AS Pendientes,
                            ISNULL(SUM(CASE WHEN UPPER(ISNULL(Estado,'')) LIKE '%URGEN%' THEN 1 ELSE 0 END), 0) AS Urgentes,
                            ISNULL(SUM(CASE WHEN FechaCierre IS NOT NULL AND FechaCierre < CAST(GETDATE() AS DATE) AND UPPER(ISNULL(Estado,'')) NOT IN ('CERRADO','FINALIZADO') THEN 1 ELSE 0 END), 0) AS Vencidas,
                            ISNULL(SUM(CASE WHEN UPPER(ISNULL(Estado,'')) LIKE '%REVIS%' THEN 1 ELSE 0 END), 0) AS EnRevision,
                            COUNT(*) AS Total
                        FROM LegalExpedientes
                        WHERE " + condFecha;

                    using (SqlCommand cmd = new SqlCommand(queryKpis, con))
                    using (SqlDataReader r = cmd.ExecuteReader())
                    {
                        if (r.Read())
                        {
                            KpiActivos = Convert.ToInt32(r["Activos"]);
                            KpiActivosMes = Convert.ToInt32(r["ActivosMes"]);
                            KpiPendientes = Convert.ToInt32(r["Pendientes"]);
                            KpiUrgentes = Convert.ToInt32(r["Urgentes"]);
                            KpiVencidas = Convert.ToInt32(r["Vencidas"]);
                            KpiEnRevision = Convert.ToInt32(r["EnRevision"]);
                            TotalExpedientes = Convert.ToInt32(r["Total"]);
                        }
                    }

                    if (ltTotalAsuntos != null)
                    {
                        ltTotalAsuntos.Text = KpiActivos.ToString();
                    }

                    // 2. Asuntos por país (priorizando país del seguimiento internacional cuando existe)
                    bool tieneSegPais = new SqlCommand("SELECT CASE WHEN OBJECT_ID('dbo.LegalSeguimientoPais','U') IS NOT NULL THEN 1 ELSE 0 END", con).ExecuteScalar().ToString() == "1";
                    string queryPaises = tieneSegPais
                        ? @"
                        ;WITH AsuntosPais AS (
                            SELECT COALESCE(NULLIF(LTRIM(RTRIM(s.Pais)), ''), ISNULL(p.Nombre, 'Otros')) AS Pais
                            FROM dbo.LegalExpedientes e
                            LEFT JOIN dbo.LegalPaises p ON e.PaisId = p.PaisId
                            OUTER APPLY (
                                SELECT TOP 1 Pais
                                FROM dbo.LegalSeguimientoPais sp
                                WHERE sp.ExpedienteId = e.ExpedienteId
                                ORDER BY sp.SeguimientoId DESC
                            ) s
                            WHERE " + condFechaAlias + @"
                            UNION ALL
                            SELECT Pais
                            FROM dbo.LegalSeguimientoPais
                            WHERE ISNULL(ExpedienteId, 0) = 0 AND Estado <> 'Completado'
                        )
                        SELECT Pais, COUNT(*) AS Total
                        FROM AsuntosPais
                        GROUP BY Pais
                        ORDER BY Total DESC, Pais ASC"
                        : @"
                        SELECT ISNULL(p.Nombre, 'Otros') AS Pais, COUNT(*) AS Total
                        FROM LegalExpedientes e
                        LEFT JOIN LegalPaises p ON e.PaisId = p.PaisId
                        WHERE " + condFechaAlias + @"
                        GROUP BY ISNULL(p.Nombre, 'Otros')
                        ORDER BY Total DESC, Pais ASC";

                    var paises = new System.Collections.Generic.List<System.Collections.Generic.KeyValuePair<string, int>>();
                    int otrosTotal = 0;
                    using (SqlCommand cmd = new SqlCommand(queryPaises, con))
                    using (SqlDataReader r = cmd.ExecuteReader())
                    {
                        int idx = 0;
                        while (r.Read())
                        {
                            string nombrePais = r["Pais"].ToString();
                            int cant = Convert.ToInt32(r["Total"]);
                            if (idx < 8 && !nombrePais.Equals("Otros", StringComparison.OrdinalIgnoreCase))
                            {
                                paises.Add(new System.Collections.Generic.KeyValuePair<string, int>(nombrePais, cant));
                                idx++;
                            }
                            else
                            {
                                otrosTotal += cant;
                            }
                        }
                    }
                    if (otrosTotal > 0)
                    {
                        paises.Add(new System.Collections.Generic.KeyValuePair<string, int>("Otros", otrosTotal));
                    }

                    string[] paleta = { "#1D63DC", "#0EA5E9", "#F59E0B", "#10B981", "#8B5CF6", "#EC4899", "#14B8A6", "#F97316" };
                    var isoMap = new System.Collections.Generic.Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
                    {
                        { "Ecuador", "ec" }, { "Colombia", "co" }, { "Perú", "pe" }, { "Peru", "pe" },
                        { "Chile", "cl" }, { "México", "mx" }, { "Mexico", "mx" }, { "Argentina", "ar" },
                        { "Costa Rica", "cr" }, { "Paraguay", "py" }, { "Brasil", "br" }, { "Portugal", "pt" },
                        { "Japón", "jp" }, { "Japon", "jp" }, { "España", "es" }, { "Estados Unidos", "us" },
                        { "Panamá", "pa" }, { "Panama", "pa" }, { "Uruguay", "uy" }, { "Bolivia", "bo" },
                        { "Venezuela", "ve" }, { "Canadá", "ca" }, { "Canada", "ca" }, { "Reino Unido", "gb" },
                        { "Francia", "fr" }, { "Alemania", "de" }, { "Italia", "it" }, { "Suiza", "ch" }, { "China", "cn" }
                    };
                    var emojiMap = new System.Collections.Generic.Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
                    {
                        { "Ecuador", "🇪🇨" }, { "Colombia", "🇨🇴" }, { "Perú", "🇵🇪" }, { "Peru", "🇵🇪" },
                        { "Chile", "🇨🇱" }, { "México", "🇲🇽" }, { "Mexico", "🇲🇽" }, { "Argentina", "🇦🇷" },
                        { "Costa Rica", "🇨🇷" }, { "Paraguay", "🇵🇾" }, { "Brasil", "🇧🇷" }, { "Portugal", "🇵🇹" },
                        { "Japón", "🇯🇵" }, { "Japon", "🇯🇵" }, { "España", "🇪🇸" }, { "Estados Unidos", "🇺🇸" },
                        { "Panamá", "🇵🇦" }, { "Panama", "🇵🇦" }, { "Uruguay", "🇺🇾" }, { "Bolivia", "🇧🇴" },
                        { "Venezuela", "🇻🇪" }, { "Canadá", "🇨🇦" }, { "Canada", "🇨🇦" }, { "Reino Unido", "🇬🇧" },
                        { "Francia", "🇫🇷" }, { "Alemania", "🇩🇪" }, { "Italia", "🇮🇹" }, { "Suiza", "🇨🇭" }, { "China", "🇨🇳" }
                    };
                    if (paises.Count > 0)
                    {
                        var sbLeg = new StringBuilder();
                        var sbLabels = new StringBuilder("[");
                        var sbData = new StringBuilder("[");
                        var sbColors = new StringBuilder("[");

                        for (int i = 0; i < paises.Count; i++)
                        {
                            string color = i < paleta.Length ? paleta[i] : "#CBD5E1";
                            string pName = paises[i].Key;
                            int pCount = paises[i].Value;
                            string iso2 = isoMap.ContainsKey(pName) ? isoMap[pName] : "";
                            string emoji = emojiMap.ContainsKey(pName) ? emojiMap[pName] : "";
                            string flagHtml = !string.IsNullOrEmpty(iso2)
                                ? "<img src='https://flagcdn.com/w20/" + iso2 + ".png' alt='" + HttpUtility.HtmlAttributeEncode(emoji) + "' title='" + HttpUtility.HtmlAttributeEncode((emoji + " " + pName).Trim()) + "' onerror=\"this.outerHTML='<span>" + HttpUtility.JavaScriptStringEncode(emoji) + "</span>'\" style='width:16px;height:12px;border-radius:2px;object-fit:cover;box-shadow:0 0 0 1px rgba(15,23,42,.08);flex-shrink:0;' />"
                                : "<span style='width:8px;height:8px;border-radius:9999px;background:" + color + ";display:inline-block;flex-shrink:0;'></span>";

                            sbLeg.Append("<div style='display:flex;flex-direction:column;gap:3px;'>")
                                 .Append("<div style='display:flex;align-items:center;gap:6px;font-size:11.5px;color:#475569;font-weight:600;'>" + flagHtml + "<span>" + HttpUtility.HtmlEncode(pName) + "</span></div>")
                                 .Append("<div style='font-family:\"Plus Jakarta Sans\",sans-serif;font-size:20px;font-weight:800;color:#0F172A;letter-spacing:-.02em;'>" + pCount + "</div>")
                                 .Append("</div>");

                            if (i > 0) { sbLabels.Append(","); sbData.Append(","); sbColors.Append(","); }
                            sbLabels.Append("'" + HttpUtility.JavaScriptStringEncode(pName) + "'");
                            sbData.Append(pCount);
                            sbColors.Append("'" + color + "'");
                        }

                        sbLabels.Append("]");
                        sbData.Append("]");
                        sbColors.Append("]");

                        HtmlPaisesLeyenda = sbLeg.ToString();
                        JsonPaisesLabels = sbLabels.ToString();
                        JsonPaisesData = sbData.ToString();
                        JsonPaisesColors = sbColors.ToString();
                    }
                    else
                    {
                        HtmlPaisesLeyenda = "<div style='color:#64748B;font-size:12px;'>Sin expedientes</div>";
                    }

                    // 3. Carga de trabajo por abogada (expedientes + tareas activas, filtrado por responsables activos)
                    bool tieneResp = new SqlCommand("SELECT CASE WHEN OBJECT_ID('dbo.LegalResponsables','U') IS NOT NULL THEN 1 ELSE 0 END", con).ExecuteScalar().ToString() == "1";
                    string queryCarga = @"
                        ;WITH Base AS (
                            SELECT LTRIM(RTRIM(AbogadaResponsable)) AS Abogada, 1 AS Peso, 0 AS Alerta
                            FROM dbo.LegalExpedientes
                            WHERE " + condFecha + @" AND NULLIF(LTRIM(RTRIM(AbogadaResponsable)), '') IS NOT NULL
                            UNION ALL
                            SELECT LTRIM(RTRIM(Responsable)) AS Abogada, 1 AS Peso,
                                   CASE WHEN Prioridad = 'URGENTE' OR (FechaLimite IS NOT NULL AND FechaLimite < CAST(DATEADD(hour,-5,GETUTCDATE()) AS DATE)) THEN 1 ELSE 0 END AS Alerta
                            FROM dbo.LegalTareas
                            WHERE Estado <> 'COMPLETADA' AND NULLIF(LTRIM(RTRIM(Responsable)), '') IS NOT NULL
                        )
                        SELECT TOP 6 b.Abogada, SUM(b.Peso) AS Total, MAX(b.Alerta) AS TieneAlerta
                        FROM Base b
                        " + (tieneResp ? "INNER JOIN dbo.LegalResponsables r ON r.Activo = 1 AND LOWER(LTRIM(RTRIM(r.Nombre))) = LOWER(b.Abogada)" : "") + @"
                        GROUP BY b.Abogada
                        ORDER BY Total DESC, b.Abogada ASC";

                    var cargas = new System.Collections.Generic.List<Tuple<string, int, bool>>();
                    using (SqlCommand cmd = new SqlCommand(queryCarga, con))
                    using (SqlDataReader r = cmd.ExecuteReader())
                    {
                        while (r.Read())
                        {
                            cargas.Add(Tuple.Create(
                                r["Abogada"].ToString(),
                                Convert.ToInt32(r["Total"]),
                                Convert.ToInt32(r["TieneAlerta"]) > 0
                            ));
                        }
                    }

                    if (cargas.Count > 0)
                    {
                        int maxCarga = 1;
                        foreach (var cItem in cargas) if (cItem.Item2 > maxCarga) maxCarga = cItem.Item2;
                        int svgW = 320, svgH = 148, topY = 20, botY = 98, chartH = botY - topY;
                        var sbSvg = new StringBuilder();
                        sbSvg.Append("<svg viewBox='0 0 " + svgW + " " + svgH + "' style='width:100%;max-height:152px;height:auto;display:block;overflow:visible;'>");
                        sbSvg.Append("<defs><linearGradient id='barBlueGrad' x1='0' y1='0' x2='0' y2='1'><stop offset='0%' stop-color='#38BDF8'/><stop offset='100%' stop-color='#2563EB'/></linearGradient></defs>");
                        for (int g = 0; g < 3; g++)
                        {
                            int gy = topY + (int)Math.Round(chartH * (g / 2.0));
                            sbSvg.Append("<line x1='8' y1='" + gy + "' x2='" + (svgW - 8) + "' y2='" + gy + "' stroke='#E2E8F0' stroke-width='1' stroke-dasharray='4 4' />");
                        }
                        double step = (double)(svgW - 24) / cargas.Count;
                        for (int i = 0; i < cargas.Count; i++)
                        {
                            string ab = cargas[i].Item1;
                            int cant = cargas[i].Item2;
                            bool alerta = cargas[i].Item3 || cant >= 6;
                            string fillBar = alerta ? "#F43F5E" : "url(#barBlueGrad)";
                            int barH = Math.Max(12, (int)Math.Round((cant * 1.0 / maxCarga) * (chartH - 10)));
                            int cx = (int)Math.Round(12 + step * i + step / 2.0);
                            int by = botY - barH;
                            string ini = ObtenerInicialesAbogada(ab);
                            string clean = System.Text.RegularExpressions.Regex.Replace(ab, @"^(dra?|abg)\.?\s+", "", System.Text.RegularExpressions.RegexOptions.IgnoreCase).Trim();
                            string[] pts = clean.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                            string shortName = pts.Length >= 2 ? (pts[0] + " " + pts[1]) : (pts.Length == 1 ? pts[0] : ab);
                            if (shortName.Length > 14) shortName = shortName.Substring(0, 13) + "…";

                            sbSvg.Append("<text x='" + cx + "' y='" + (by - 6) + "' text-anchor='middle' fill='#0F172A' font-size='11' font-weight='700' style=\"font-family:'JetBrains Mono',monospace;\">" + cant + "</text>");
                            sbSvg.Append("<rect x='" + (cx - 7) + "' y='" + by + "' width='14' height='" + barH + "' rx='7' ry='7' fill='" + fillBar + "' />");
                            sbSvg.Append("<circle cx='" + cx + "' cy='" + (botY + 15) + "' r='9' fill='" + (alerta ? "#FFE4E6" : "#EFF6FF") + "' stroke='" + (alerta ? "#FECDD3" : "#BFDBFE") + "' stroke-width='1' />");
                            sbSvg.Append("<text x='" + cx + "' y='" + (botY + 18) + "' text-anchor='middle' fill='" + (alerta ? "#BE123C" : "#1D4ED8") + "' font-size='7.5' font-weight='800'>" + HttpUtility.HtmlEncode(ini) + "</text>");
                            sbSvg.Append("<text x='" + cx + "' y='" + (botY + 35) + "' text-anchor='middle' fill='#475569' font-size='9.5' font-weight='600'>" + HttpUtility.HtmlEncode(shortName) + "</text>");
                        }
                        sbSvg.Append("</svg>");
                        HtmlCargaAbogadas = sbSvg.ToString();
                    }
                    else
                    {
                        HtmlCargaAbogadas = "<div style='color:#64748b;font-size:13px;'>Sin carga asignada</div>";
                    }

                    // 4. Perfil visual del usuario desde SQL Server
                    string userLogin = Session != null ? Convert.ToString(Session["userName"] ?? Session["usuario"] ?? "").Trim() : "";
                    if (string.IsNullOrEmpty(userLogin)) userLogin = "ADMIN_LEGAL";
                    using (SqlCommand cmdPerf = new SqlCommand(
                        "SELECT TOP 1 NombreVisible, Cargo, Iniciales, ISNULL(FotoBase64,'') AS FotoBase64 FROM dbo.LegalPerfilesUsuario WHERE UsuarioLogin = @U", con))
                    {
                        cmdPerf.Parameters.AddWithValue("@U", userLogin);
                        using (SqlDataReader rp = cmdPerf.ExecuteReader())
                        {
                            if (rp.Read())
                            {
                                PerfilNombre = Convert.ToString(rp["NombreVisible"]);
                                PerfilCargo = Convert.ToString(rp["Cargo"]);
                                PerfilIniciales = Convert.ToString(rp["Iniciales"]);
                                PerfilFoto = Convert.ToString(rp["FotoBase64"]);
                            }
                        }
                    }

                    // 5. Alertas de solicitudes nuevas o urgentes + estado leído/descartado en BD
                    var leidas = new System.Collections.Generic.HashSet<string>(StringComparer.OrdinalIgnoreCase);
                    var descartadas = new System.Collections.Generic.HashSet<string>(StringComparer.OrdinalIgnoreCase);
                    using (SqlCommand cmdLeidas = new SqlCommand(
                        "SELECT NotifKey, ISNULL(Descartada, 0) AS Descartada FROM dbo.LegalNotificacionesLeidas WHERE UsuarioLogin = @U", con))
                    {
                        cmdLeidas.Parameters.AddWithValue("@U", userLogin);
                        using (SqlDataReader rl = cmdLeidas.ExecuteReader())
                        {
                            while (rl.Read())
                            {
                                string nk = Convert.ToString(rl["NotifKey"]);
                                leidas.Add(nk);
                                if (Convert.ToBoolean(rl["Descartada"])) descartadas.Add(nk);
                            }
                        }
                    }

                    using (SqlCommand cmdSolCnt = new SqlCommand(
                        "SELECT COUNT(*) FROM dbo.LegalSolicitudes WHERE Estado <> 'FINALIZADA'", con))
                    {
                        KpiSolicitudesNuevas = Convert.ToInt32(cmdSolCnt.ExecuteScalar());
                    }

                    int sinLeer = 0;
                    if (KpiSolicitudesNuevas > 0)
                    {
                        var sbSolNotif = new StringBuilder();
                        string sqlSolTop = @"
                            SELECT TOP 6
                                s.CodigoSolicitud, s.Titulo, s.CanalOrigen, s.Prioridad,
                                ISNULL(c.NombreRazonSocial, ISNULL(NULLIF(s.SolicitanteTexto,''), 'Cliente')) AS Solicitante
                            FROM dbo.LegalSolicitudes s
                            LEFT JOIN dbo.LegalClientes c ON s.ClienteId = c.ClienteId
                            WHERE s.Estado <> 'FINALIZADA'
                            ORDER BY s.FechaSolicitud DESC, s.SolicitudId DESC";
                        using (SqlCommand cmdTop = new SqlCommand(sqlSolTop, con))
                        using (SqlDataReader rs = cmdTop.ExecuteReader())
                        {
                            while (rs.Read())
                            {
                                string codS = Convert.ToString(rs["CodigoSolicitud"]);
                                string titS = Convert.ToString(rs["Titulo"]);
                                string canS = Convert.ToString(rs["CanalOrigen"]);
                                string priS = Convert.ToString(rs["Prioridad"]);
                                string solS = Convert.ToString(rs["Solicitante"]);
                                string nKey = "SOL-" + codS;
                                if (descartadas.Contains(nKey)) continue;
                                bool isRead = leidas.Contains(nKey);
                                if (!isRead) sinLeer++;
                                string dotCol = priS == "URGENTE" ? "#ef4444" : (priS == "ALTA" ? "#f59e0b" : "#2563eb");
                                string pref = priS == "URGENTE" ? "Solicitud URGENTE · " : "Nueva solicitud · ";
                                sbSolNotif.Append("<div class='legal-notif-item" + (isRead ? " is-read" : "") + "' data-notif-key='" + HttpUtility.HtmlEncode(nKey) + "' onclick=\"marcarNotifLeida(this, 'Solicitudes.aspx')\">")
                                          .Append("<span class='legal-notif-dot' style='background:" + dotCol + ";'></span>")
                                          .Append("<div style='flex:1;min-width:0;'><strong>" + pref + HttpUtility.HtmlEncode(solS) + "</strong><br />")
                                          .Append("<span style='color:#64748b;font-size:11.5px;'>" + HttpUtility.HtmlEncode(codS) + " · " + HttpUtility.HtmlEncode(canS) + " — " + HttpUtility.HtmlEncode(titS) + "</span></div>")
                                          .Append("<span class='legal-notif-close' title='Ocultar alerta' onclick=\"descartarNotif(this, event)\">✕</span>")
                                          .Append("</div>");
                            }
                        }
                        HtmlNotifSolicitudes = sbSolNotif.ToString();
                    }

                    NotifUrgKey = "URG-" + KpiUrgentes;
                    NotifUrgDiscarded = descartadas.Contains(NotifUrgKey);
                    NotifUrgRead = leidas.Contains(NotifUrgKey);
                    if (!NotifUrgDiscarded && !NotifUrgRead) sinLeer++;

                    NotifVenKey = "VEN-" + KpiVencidas + "-" + KpiPendientes;
                    NotifVenDiscarded = descartadas.Contains(NotifVenKey);
                    NotifVenRead = leidas.Contains(NotifVenKey);
                    if (!NotifVenDiscarded && !NotifVenRead) sinLeer++;

                    TotalNotifSinLeer = sinLeer;
                }

                // 4. Obtener los expedientes junto al nombre del cliente
                string queryAsuntos = @"
                    SELECT 
                        e.ExpedienteId,
                        e.Titulo,
                        e.Materia,
                        c.NombreRazonSocial AS Cliente,
                        e.Estado,
                        e.FechaApertura
                    FROM LegalExpedientes e
                    INNER JOIN LegalClientes c ON e.ClienteId = c.ClienteId
                    WHERE " + condFechaAlias + @"
                    ORDER BY e.FechaApertura DESC";

                DataTable dt = new DataTable();

                using (SqlConnection con = new SqlConnection(CadenaConexionLegal))
                {
                    using (SqlCommand cmd = new SqlCommand(queryAsuntos, con))
                    {
                        using (SqlDataAdapter da = new SqlDataAdapter(cmd))
                        {
                            da.Fill(dt);
                        }
                    }
                }

                StringBuilder html = new StringBuilder();

                if (dt != null && dt.Rows.Count > 0)
                {
                    foreach (DataRow row in dt.Rows)
                    {
                        DateTime fecha = Convert.ToDateTime(row["FechaApertura"]);
                        string titulo = row["Titulo"].ToString();
                        string materia = row["Materia"].ToString();
                        string cliente = row["Cliente"].ToString();
                        string estado = row["Estado"].ToString();
                        string estNorm = estado.Trim().ToUpperInvariant();
                        string dotCls = "dot-amber";
                        string badgeCls = "badge-proceso";
                        if (estNorm == "ACTIVO")
                        {
                            dotCls = "dot-green";
                            badgeCls = "badge-activo";
                        }
                        else if (estNorm.Contains("URGEN"))
                        {
                            dotCls = "dot-crimson";
                            badgeCls = "badge-urgente";
                        }
                        else if (estNorm.Contains("REVIS"))
                        {
                            dotCls = "dot-amber";
                            badgeCls = "badge-revision";
                        }

                        html.AppendFormat("<tr data-id='EXP-{0}'>", row["ExpedienteId"]);
                        html.AppendFormat("<td><span class='fecha-dot'><span class='dot {0}'></span> {1:dd MMM}</span></td>", dotCls, fecha);
                        html.AppendFormat("<td><div class='asunto-title'>{0}</div><div class='asunto-sub' style='font-size:0.75rem; color:#64748b;'>{1}</div></td>", titulo, materia);
                        html.AppendFormat("<td>{0}</td>", cliente);
                        html.AppendFormat("<td><span class='badge-estado {0}'>{1}</span></td>", badgeCls, estado);
                        html.Append("</tr>");
                    }
                }
                else
                {
                    html.Append("<tr><td colspan='4' style='text-align:center; padding: 20px; color:#64748b;'>No hay expedientes registrados.</td></tr>");
                }

                if (ltFilasPendientes != null)
                {
                    ltFilasPendientes.Text = html.ToString();
                }
            }
            catch (Exception ex)
            {
                if (ltFilasPendientes != null)
                {
                    ltFilasPendientes.Text = string.Format("<tr><td colspan='4' style='color:#ef4444; padding:15px;'><strong>Error de conexión:</strong> {0}</td></tr>", ex.Message);
                }
            }
        }
    }
}
