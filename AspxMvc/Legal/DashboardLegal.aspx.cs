//------------------------------------------------------------------------------
// DashboardLegal.aspx.cs con clase de conexión interna para evitar problemas de referencias en VS
//------------------------------------------------------------------------------
using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using AspxMvc.Legal.Datos;
using System.Linq;
using System.Text;
using System.Web;
using System.Web.UI;

namespace AspxMvc.Legal
{
    public partial class DashboardLegal : Page
    {
        private DashUserCtx contextoUsuarioLegal;

        protected override void OnPreInit(EventArgs e)
        {
            if (Session["userName"] == null)
            {
                Response.Redirect("~/PaginasUsuarios/IngresoSistema");
                return;
            }

            Session["modulo"] = "LEGAL";
            base.OnPreInit(e);
        }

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

        protected sealed class DashUserCtx
        {
            public string UsuarioLogin = "";
            public bool EsAdmin = false;
            public List<int> ResponsableIds = new List<int>();
            public List<string> Nombres = new List<string>();
            public List<string> Correos = new List<string>();
        }

        protected DashUserCtx ResolverContextoUsuarioLegal(SqlConnection con)
        {
            if (contextoUsuarioLegal != null) return contextoUsuarioLegal;

            var ctx = new DashUserCtx();
            string u = Session != null ? Convert.ToString(Session["userName"] ?? Session["usuario"] ?? "").Trim() : "";
            ctx.UsuarioLogin = u;
            if (string.IsNullOrEmpty(u)) return ctx;

            var nombresSet = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { u };
            var correosSet = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var respIds = new HashSet<int>();

            if (string.Equals(u, "ADMIN", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(u, "ADMIN_LEGAL", StringComparison.OrdinalIgnoreCase))
                ctx.EsAdmin = true;

            try
            {
                using (var cmdU = new SqlCommand(@"
                    SELECT TOP 1 ISNULL(u.usu_nombre,''), ISNULL(t.descripcion,'')
                    FROM dbo.Usuario u
                    LEFT JOIN dbo.USUARIOTIPO t ON t.idTipoUsuario = u.idTipoUsuario
                    WHERE UPPER(LTRIM(RTRIM(u.usu_userName))) = UPPER(@U)", con))
                {
                    cmdU.Parameters.AddWithValue("@U", u);
                    using (var r = cmdU.ExecuteReader())
                    {
                        if (r.Read())
                        {
                            string nom = Convert.ToString(r[0]).Trim();
                            string td = Convert.ToString(r[1]).Trim().ToUpperInvariant();
                            if (!string.IsNullOrEmpty(nom)) nombresSet.Add(nom);
                            if (td.Contains("ADMIN")) ctx.EsAdmin = true;
                        }
                    }
                }
            }
            catch { }

            try
            {
                using (var cmdP = new SqlCommand("IF OBJECT_ID('dbo.LegalPerfilesUsuario','U') IS NOT NULL SELECT TOP 1 ISNULL(NombreVisible,'') FROM dbo.LegalPerfilesUsuario WHERE UsuarioLogin = @U", con))
                {
                    cmdP.Parameters.AddWithValue("@U", u);
                    object v = cmdP.ExecuteScalar();
                    string nv = v != null && v != DBNull.Value ? Convert.ToString(v).Trim() : "";
                    if (!string.IsNullOrEmpty(nv)) nombresSet.Add(nv);
                }
            }
            catch { }

            try
            {
                using (var cmdO = new SqlCommand("IF OBJECT_ID('dbo.LegalCuentasOAuth','U') IS NOT NULL SELECT ISNULL(CorreoVinculado,''), ISNULL(NombreVinculado,'') FROM dbo.LegalCuentasOAuth WHERE UsuarioLogin = @U AND ISNULL(Activo,0) = 1", con))
                {
                    cmdO.Parameters.AddWithValue("@U", u);
                    using (var r = cmdO.ExecuteReader())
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

            try
            {
                using (var cmdR = new SqlCommand("IF OBJECT_ID('dbo.LegalResponsables','U') IS NOT NULL SELECT ResponsableId, LTRIM(RTRIM(ISNULL(Nombre,''))), LTRIM(RTRIM(ISNULL(Correo,''))) FROM dbo.LegalResponsables WHERE ISNULL(Activo,1) = 1", con))
                using (var r = cmdR.ExecuteReader())
                {
                    while (r.Read())
                    {
                        string rnom = r.GetString(1);
                        string rcor = r.GetString(2);
                        if ((!string.IsNullOrEmpty(rnom) && nombresSet.Contains(rnom)) ||
                            (!string.IsNullOrEmpty(rcor) && correosSet.Contains(rcor)))
                        {
                            respIds.Add(r.GetInt32(0));
                            if (!string.IsNullOrEmpty(rnom)) nombresSet.Add(rnom);
                            if (!string.IsNullOrEmpty(rcor)) correosSet.Add(rcor);
                        }
                    }
                }
            }
            catch { }

            ctx.ResponsableIds.AddRange(respIds);
            ctx.Nombres.AddRange(nombresSet);
            ctx.Correos.AddRange(correosSet);
            contextoUsuarioLegal = ctx;
            return ctx;
        }

        protected static string ConstruirInParametrizado(SqlCommand cmd, string prefix, IEnumerable<string> valores, string colExpr)
        {
            var list = valores != null ? valores.Where(x => !string.IsNullOrWhiteSpace(x)).Distinct(StringComparer.OrdinalIgnoreCase).ToList() : new List<string>();
            if (list.Count == 0) return "1=0";
            var pars = new List<string>();
            for (int i = 0; i < list.Count; i++)
            {
                string pn = "@" + prefix + i;
                pars.Add(pn);
                cmd.Parameters.AddWithValue(pn, list[i].Trim().ToUpperInvariant());
            }
            return "UPPER(LTRIM(RTRIM(ISNULL(" + colExpr + ",'')))) IN (" + string.Join(",", pars) + ")";
        }

        private void CargarDatosDashboard()
        {
            string pReq = Request != null ? Convert.ToString(Request.QueryString["periodo"] ?? "").Trim().ToLowerInvariant() : "";
            DateTime hoy = DateTime.UtcNow.AddHours(-5).Date;
            int offsetSem = ((int)hoy.DayOfWeek + 6) % 7;
            DateTime iniPeriodo = hoy.AddDays(-offsetSem);
            DateTime finPeriodo = iniPeriodo.AddDays(7);
            PeriodoActual = "semana";
            PeriodoEtiqueta = "Esta semana";
            if (pReq == "mes")
            {
                PeriodoActual = "mes";
                PeriodoEtiqueta = "Este mes";
                iniPeriodo = new DateTime(hoy.Year, hoy.Month, 1);
                finPeriodo = iniPeriodo.AddMonths(1);
            }
            else if (pReq == "anio")
            {
                PeriodoActual = "anio";
                PeriodoEtiqueta = "Este año";
                iniPeriodo = new DateTime(hoy.Year, 1, 1);
                finPeriodo = iniPeriodo.AddYears(1);
            }

            string condFecha = "FechaApertura >= @IniPer AND FechaApertura < @FinPer";
            string condFechaAlias = "e.FechaApertura >= @IniPer AND e.FechaApertura < @FinPer";

            try
            {
                using (SqlConnection con = LegalConexion.ObtenerConexion())
                {
                    con.Open();
                    var uCtx = ResolverContextoUsuarioLegal(con);

                    // 1. KPIs independientes (Asuntos activos, Vencimientos sin resolver) + En revisión (temporal) + Pendientes coherentes con el listado
                    DateTime iniMes = new DateTime(hoy.Year, hoy.Month, 1);
                    DateTime finMes = iniMes.AddMonths(1);
                    using (var cmdAct = new SqlCommand())
                    {
                        cmdAct.Connection = con;
                        string filtroExp = uCtx.EsAdmin ? "" : (" AND " + ConstruirInParametrizado(cmdAct, "ea", uCtx.Nombres, "AbogadaResponsable"));
                        cmdAct.CommandText = @"
                            SELECT
                                ISNULL(SUM(CASE WHEN UPPER(ISNULL(Estado,'')) NOT IN ('CERRADO','FINALIZADO','ARCHIVADO') THEN 1 ELSE 0 END), 0) AS Activos,
                                ISNULL(SUM(CASE WHEN UPPER(ISNULL(Estado,'')) NOT IN ('CERRADO','FINALIZADO','ARCHIVADO') AND FechaApertura >= @IniMes AND FechaApertura < @FinMes THEN 1 ELSE 0 END), 0) AS ActivosMes,
                                ISNULL(SUM(CASE WHEN UPPER(ISNULL(Estado,'')) LIKE '%REVIS%' AND FechaApertura >= @IniPer AND FechaApertura < @FinPer THEN 1 ELSE 0 END), 0) AS EnRevisionPeriod,
                                COUNT(*) AS Total
                            FROM dbo.LegalExpedientes
                            WHERE 1=1 " + filtroExp;
                        cmdAct.Parameters.AddWithValue("@IniMes", iniMes);
                        cmdAct.Parameters.AddWithValue("@FinMes", finMes);
                        cmdAct.Parameters.AddWithValue("@IniPer", iniPeriodo);
                        cmdAct.Parameters.AddWithValue("@FinPer", finPeriodo);
                        using (var r = cmdAct.ExecuteReader())
                        {
                            if (r.Read())
                            {
                                KpiActivos = Convert.ToInt32(r["Activos"]);
                                KpiActivosMes = Convert.ToInt32(r["ActivosMes"]);
                                KpiEnRevision = Convert.ToInt32(r["EnRevisionPeriod"]);
                                TotalExpedientes = Convert.ToInt32(r["Total"]);
                            }
                        }
                    }

                    // Contratos en revisión dentro del período seleccionado
                    using (var cmdCtrRev = new SqlCommand())
                    {
                        cmdCtrRev.Connection = con;
                        bool hasCtrResp = Convert.ToInt32(new SqlCommand("SELECT CASE WHEN COL_LENGTH('dbo.LegalContratos','Responsable') IS NOT NULL THEN 1 ELSE 0 END", con).ExecuteScalar()) == 1;
                        string filtroCtr = (!uCtx.EsAdmin && hasCtrResp) ? (" AND " + ConstruirInParametrizado(cmdCtrRev, "cr", uCtx.Nombres, "Responsable")) : "";
                        cmdCtrRev.CommandText = @"
                            SELECT COUNT(*)
                            FROM dbo.LegalContratos
                            WHERE UPPER(ISNULL(EtapaActual,'')) LIKE '%REVIS%'
                              AND ISNULL(FechaCreacion, FechaVencimiento) >= @IniPer
                              AND ISNULL(FechaCreacion, FechaVencimiento) < @FinPer" + filtroCtr;
                        cmdCtrRev.Parameters.AddWithValue("@IniPer", iniPeriodo);
                        cmdCtrRev.Parameters.AddWithValue("@FinPer", finPeriodo);
                        try { KpiEnRevision += Convert.ToInt32(cmdCtrRev.ExecuteScalar()); } catch { }
                    }

                    // Pendientes, Urgentes y Vencidas sin resolver (coherentes entre sí y con el listado Pendientes y vencimientos)
                    using (var cmdPend = new SqlCommand())
                    {
                        cmdPend.Connection = con;
                        string fTar = uCtx.EsAdmin ? "" : (" AND " + ConstruirInParametrizado(cmdPend, "pt", uCtx.Nombres, "t.Responsable"));
                        string fExp = uCtx.EsAdmin ? "" : (" AND " + ConstruirInParametrizado(cmdPend, "pe", uCtx.Nombres, "e.AbogadaResponsable"));
                        bool hasCtrResp = Convert.ToInt32(new SqlCommand("SELECT CASE WHEN COL_LENGTH('dbo.LegalContratos','Responsable') IS NOT NULL THEN 1 ELSE 0 END", con).ExecuteScalar()) == 1;
                        string fCtr = (!uCtx.EsAdmin && hasCtrResp) ? (" AND " + ConstruirInParametrizado(cmdPend, "pc", uCtx.Nombres, "c.Responsable")) : "";

                        cmdPend.CommandText = @"
                            SELECT
                                COUNT(*) AS TotalPendientes,
                                ISNULL(SUM(EsUrgente), 0) AS TotalUrgentes,
                                ISNULL(SUM(CASE WHEN FechaRef IS NOT NULL AND FechaRef < @Hoy THEN 1 ELSE 0 END), 0) AS TotalVencidas
                            FROM (
                                SELECT COALESCE(t.FechaVencimiento, t.FechaLimite) AS FechaRef,
                                       CASE WHEN UPPER(ISNULL(t.Prioridad,'')) = 'URGENTE' THEN 1 ELSE 0 END AS EsUrgente
                                FROM dbo.LegalTareas t
                                WHERE UPPER(ISNULL(t.Estado,'')) NOT IN ('COMPLETADA','CERRADA','CANCELADA')" + fTar + @"
                                UNION ALL
                                SELECT c.FechaVencimiento AS FechaRef,
                                       0 AS EsUrgente
                                FROM dbo.LegalContratos c
                                WHERE c.FechaVencimiento IS NOT NULL
                                  AND UPPER(ISNULL(c.EtapaActual,'')) NOT IN ('ARCHIVO','RESCINDIDO','ANULADO')" + fCtr + @"
                                UNION ALL
                                SELECT COALESCE(e.FechaLimite, e.FechaCierre) AS FechaRef,
                                       CASE WHEN UPPER(ISNULL(e.Estado,'')) LIKE '%URGEN%' THEN 1 ELSE 0 END AS EsUrgente
                                FROM dbo.LegalExpedientes e
                                WHERE UPPER(ISNULL(e.Estado,'')) NOT IN ('CERRADO','FINALIZADO','ARCHIVADO')
                                  AND (COALESCE(e.FechaLimite, e.FechaCierre) IS NOT NULL OR UPPER(ISNULL(e.Estado,'')) LIKE '%PEND%' OR UPPER(ISNULL(e.Estado,'')) LIKE '%PROCESO%' OR UPPER(ISNULL(e.Estado,'')) LIKE '%URGEN%')" + fExp + @"
                            ) x";
                        cmdPend.Parameters.AddWithValue("@Hoy", hoy);
                        using (var rp = cmdPend.ExecuteReader())
                        {
                            if (rp.Read())
                            {
                                KpiPendientes = Convert.ToInt32(rp["TotalPendientes"]);
                                KpiUrgentes = Convert.ToInt32(rp["TotalUrgentes"]);
                                KpiVencidas = Convert.ToInt32(rp["TotalVencidas"]);
                            }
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
                    {
                        cmd.Parameters.AddWithValue("@IniPer", iniPeriodo);
                        cmd.Parameters.AddWithValue("@FinPer", finPeriodo);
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
                    }
                    if (otrosTotal > 0)
                    {
                        paises.Add(new System.Collections.Generic.KeyValuePair<string, int>("Otros", otrosTotal));
                    }

                    string[] paleta = { "#1D63DC", "#0EA5E9", "#F59E0B", "#10B981", "#8B5CF6", "#EC4899", "#14B8A6", "#F97316" };
                    if (paises.Count > 0)
                    {
                        var sbLabels = new StringBuilder("[");
                        var sbData = new StringBuilder("[");
                        var sbColors = new StringBuilder("[");

                        for (int i = 0; i < paises.Count; i++)
                        {
                            string color = i < paleta.Length ? paleta[i] : "#CBD5E1";
                            string pName = paises[i].Key;
                            int pCount = paises[i].Value;
                            if (i > 0) { sbLabels.Append(","); sbData.Append(","); sbColors.Append(","); }
                            sbLabels.Append("'" + HttpUtility.JavaScriptStringEncode(pName) + "'");
                            sbData.Append(pCount);
                            sbColors.Append("'" + color + "'");
                        }

                        sbLabels.Append("]");
                        sbData.Append("]");
                        sbColors.Append("]");

                        JsonPaisesLabels = sbLabels.ToString();
                        JsonPaisesData = sbData.ToString();
                        JsonPaisesColors = sbColors.ToString();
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
            }
            catch (SqlException ex)
            {
                System.Diagnostics.Trace.TraceWarning("No se pudo cargar el panel legal. Error SQL {0}.", ex.Number);
            }
        }
    }
}
