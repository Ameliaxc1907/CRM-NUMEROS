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
        protected string PerfilNombre = "Mi perfil";
        protected string PerfilCargo = "Configurar cargo";
        protected string PerfilIniciales = "MP";
        protected string PerfilFoto = "";
        protected int KpiSolicitudesNuevas = 0;
        protected string HtmlNotifSolicitudes = "";
        protected string HtmlNotifPlazos = "";
        protected string HtmlNotifSatje = "";
        protected int CntNotifPlazos = 0;
        protected int CntNotifSatje = 0;
        protected int CntNotifSolicitudes = 0;
        protected int CntNotifTodas = 0;
        protected int TotalNotifSinLeer = 0;
        protected string JsonNotifLeidas = "[]";
        protected string JsonNotifDescartadas = "[]";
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
                        string filtroCtr = uCtx.EsAdmin ? "" : (" AND " + ConstruirInParametrizado(cmdCtrRev, "cr", uCtx.Nombres, "AbogadaResponsable"));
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
                        string fCtr = uCtx.EsAdmin ? "" : (" AND " + ConstruirInParametrizado(cmdPend, "pc", uCtx.Nombres, "c.AbogadaResponsable"));

                        cmdPend.CommandText = @"
                            SELECT
                                COUNT(*) AS TotalPendientes,
                                ISNULL(SUM(EsUrgente), 0) AS TotalUrgentes,
                                ISNULL(SUM(CASE WHEN FechaRef IS NOT NULL AND FechaRef < @Hoy THEN 1 ELSE 0 END), 0) AS TotalVencidas
                            FROM (
                                SELECT t.FechaLimite AS FechaRef,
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
                                SELECT e.FechaCierre AS FechaRef,
                                       CASE WHEN UPPER(ISNULL(e.Estado,'')) LIKE '%URGEN%' THEN 1 ELSE 0 END AS EsUrgente
                                FROM dbo.LegalExpedientes e
                                WHERE UPPER(ISNULL(e.Estado,'')) NOT IN ('CERRADO','FINALIZADO','ARCHIVADO')
                                  AND (e.FechaCierre IS NOT NULL OR UPPER(ISNULL(e.Estado,'')) LIKE '%PEND%' OR UPPER(ISNULL(e.Estado,'')) LIKE '%PROCESO%' OR UPPER(ISNULL(e.Estado,'')) LIKE '%URGEN%')" + fExp + @"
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
                                string nomBd = Convert.ToString(rp["NombreVisible"] ?? "").Trim();
                                if (!string.IsNullOrEmpty(nomBd) && !nomBd.Equals("Abg", StringComparison.OrdinalIgnoreCase))
                                {
                                    PerfilNombre = nomBd;
                                    PerfilCargo = Convert.ToString(rp["Cargo"]);
                                    PerfilIniciales = Convert.ToString(rp["Iniciales"]);
                                    PerfilFoto = Convert.ToString(rp["FotoBase64"]);
                                }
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
                    var jsSerNotif = new System.Web.Script.Serialization.JavaScriptSerializer();
                    JsonNotifLeidas = jsSerNotif.Serialize(leidas.ToArray());
                    JsonNotifDescartadas = jsSerNotif.Serialize(descartadas.ToArray());

                    using (SqlCommand cmdSolCnt = new SqlCommand(
                        "SELECT COUNT(*) FROM dbo.LegalSolicitudes WHERE Estado <> 'FINALIZADA'", con))
                    {
                        KpiSolicitudesNuevas = Convert.ToInt32(cmdSolCnt.ExecuteScalar());
                    }

                    int sinLeer = 0;
                    var culNotif = System.Globalization.CultureInfo.GetCultureInfo("es-ES");

                    // 5a. Plazos críticos, vencimientos y asuntos urgentes individuales con enlace directo
                    var sbPlazos = new StringBuilder();
                    using (var cmdPlz = new SqlCommand())
                    {
                        cmdPlz.Connection = con;
                        string fTarN = uCtx.EsAdmin ? "" : (" AND " + ConstruirInParametrizado(cmdPlz, "nt", uCtx.Nombres, "t.Responsable"));
                        string fExpN = uCtx.EsAdmin ? "" : (" AND " + ConstruirInParametrizado(cmdPlz, "ne", uCtx.Nombres, "e.AbogadaResponsable"));
                        string fCtrN = uCtx.EsAdmin ? "" : (" AND " + ConstruirInParametrizado(cmdPlz, "nc", uCtx.Nombres, "c.AbogadaResponsable"));

                        cmdPlz.CommandText = @"
                            SELECT TOP 12 ItemKey, FechaRef, EsUrgente, Titulo, Subtitulo, DestinoUrl FROM (
                                SELECT
                                    'PLZ-TAR-' + CAST(t.TareaId AS VARCHAR(12)) AS ItemKey,
                                    t.FechaLimite AS FechaRef,
                                    CASE WHEN UPPER(ISNULL(t.Prioridad,'')) = 'URGENTE' THEN 1 ELSE 0 END AS EsUrgente,
                                    ISNULL(t.Titulo, 'Tarea pendiente') AS Titulo,
                                    'Tarea' + CASE WHEN ISNULL(t.Responsable,'') <> '' THEN ' · ' + t.Responsable ELSE '' END AS Subtitulo,
                                    CASE WHEN ISNULL(t.ExpedienteId, 0) > 0
                                         THEN 'FichaAsunto.aspx?id=EXP-' + CAST(t.ExpedienteId AS VARCHAR(12)) + '&tab=tareas'
                                         ELSE 'Tareas.aspx?id=' + CAST(t.TareaId AS VARCHAR(12))
                                    END AS DestinoUrl
                                FROM dbo.LegalTareas t
                                WHERE UPPER(ISNULL(t.Estado,'')) NOT IN ('COMPLETADA','CERRADA','CANCELADA')" + fTarN + @"
                                UNION ALL
                                SELECT
                                    'PLZ-CTR-' + CAST(c.ContratoId AS VARCHAR(12)) AS ItemKey,
                                    c.FechaVencimiento AS FechaRef,
                                    0 AS EsUrgente,
                                    ISNULL(c.Titulo, 'Contrato por vencer') AS Titulo,
                                    'Contrato · ' + ISNULL(NULLIF(c.EtapaActual,''), 'Activo') AS Subtitulo,
                                    'Contratos.aspx?id=' + CAST(c.ContratoId AS VARCHAR(12)) AS DestinoUrl
                                FROM dbo.LegalContratos c
                                WHERE c.FechaVencimiento IS NOT NULL
                                  AND UPPER(ISNULL(c.EtapaActual,'')) NOT IN ('ARCHIVO','RESCINDIDO','ANULADO')" + fCtrN + @"
                                UNION ALL
                                SELECT
                                    'PLZ-EXP-' + CAST(e.ExpedienteId AS VARCHAR(12)) AS ItemKey,
                                    e.FechaCierre AS FechaRef,
                                    CASE WHEN UPPER(ISNULL(e.Estado,'')) LIKE '%URGEN%' THEN 1 ELSE 0 END AS EsUrgente,
                                    ISNULL(e.Titulo, 'Asunto legal') AS Titulo,
                                    ISNULL(e.CodigoIdentificador, 'EXP-' + CAST(e.ExpedienteId AS VARCHAR(12))) + ' · ' + ISNULL(e.Estado, 'Pendiente') AS Subtitulo,
                                    'FichaAsunto.aspx?id=EXP-' + CAST(e.ExpedienteId AS VARCHAR(12)) AS DestinoUrl
                                FROM dbo.LegalExpedientes e
                                WHERE UPPER(ISNULL(e.Estado,'')) NOT IN ('CERRADO','FINALIZADO','ARCHIVADO')
                                  AND (e.FechaCierre IS NOT NULL OR UPPER(ISNULL(e.Estado,'')) LIKE '%PEND%' OR UPPER(ISNULL(e.Estado,'')) LIKE '%PROCESO%' OR UPPER(ISNULL(e.Estado,'')) LIKE '%URGEN%')" + fExpN + @"
                            ) x
                            ORDER BY
                                CASE WHEN x.FechaRef IS NOT NULL AND x.FechaRef < @HoyN THEN 0
                                     WHEN x.FechaRef IS NOT NULL AND x.FechaRef = @HoyN THEN 1
                                     WHEN x.EsUrgente = 1 THEN 2
                                     WHEN x.FechaRef IS NOT NULL THEN 3
                                     ELSE 4 END,
                                x.FechaRef ASC";
                        cmdPlz.Parameters.AddWithValue("@HoyN", hoy);
                        using (var rpl = cmdPlz.ExecuteReader())
                        {
                            while (rpl.Read())
                            {
                                string nKey = Convert.ToString(rpl["ItemKey"]);
                                if (descartadas.Contains(nKey)) continue;
                                bool isRead = leidas.Contains(nKey);
                                if (!isRead) sinLeer++;
                                CntNotifPlazos++;

                                DateTime? fRef = rpl["FechaRef"] == DBNull.Value ? (DateTime?)null : Convert.ToDateTime(rpl["FechaRef"]).Date;
                                bool esUrg = Convert.ToInt32(rpl["EsUrgente"]) == 1;
                                string titP = Convert.ToString(rpl["Titulo"]);
                                string subP = Convert.ToString(rpl["Subtitulo"]);
                                string urlP = Convert.ToString(rpl["DestinoUrl"]);

                                string badgeTxt = esUrg ? "URGENTE" : "PENDIENTE";
                                string toneCls = esUrg ? "tone-danger" : "tone-info";
                                string iconKind = "doc";
                                if (fRef.HasValue)
                                {
                                    int diff = (fRef.Value - hoy).Days;
                                    if (diff < 0)
                                    {
                                        badgeTxt = "VENCIDA · " + fRef.Value.ToString("dd MMM", culNotif).Replace(".", "").ToUpperInvariant();
                                        toneCls = "tone-danger";
                                        iconKind = "calendar";
                                    }
                                    else if (diff == 0)
                                    {
                                        badgeTxt = "VENCE HOY";
                                        toneCls = "tone-danger";
                                        iconKind = "calendar";
                                    }
                                    else if (diff <= 3)
                                    {
                                        badgeTxt = "VENCE EN " + diff + " DÍAS · " + fRef.Value.ToString("dd MMM", culNotif).Replace(".", "").ToUpperInvariant();
                                        toneCls = "tone-warn";
                                        iconKind = "calendar";
                                    }
                                    else
                                    {
                                        badgeTxt = "PLAZO · " + fRef.Value.ToString("dd MMM", culNotif).Replace(".", "").ToUpperInvariant();
                                        toneCls = esUrg ? "tone-danger" : "tone-info";
                                        iconKind = "doc";
                                    }
                                }

                                sbPlazos.Append(ConstruirNotifCardHtml("plazos", nKey, isRead, toneCls, iconKind, badgeTxt, titP, subP, urlP));
                            }
                        }
                    }
                    HtmlNotifPlazos = sbPlazos.ToString();

                    // 5b. Notificaciones SATJE recientes
                    var sbSatje = new StringBuilder();
                    try
                    {
                        using (var cmdSat = new SqlCommand())
                        {
                            cmdSat.Connection = con;
                            string fSatExp = uCtx.EsAdmin ? "" : (" AND (ISNULL(n.ExpedienteId, 0) = 0 OR " + ConstruirInParametrizado(cmdSat, "ns", uCtx.Nombres, "e.AbogadaResponsable") + ")");
                            cmdSat.CommandText = @"
                            IF OBJECT_ID('dbo.LegalNotificacionesSatje', 'U') IS NOT NULL
                                SELECT TOP 6 n.NotificacionId, ISNULL(n.Titulo,'Notificación judicial') AS Titulo,
                                       n.FechaNotificacion,
                                       CASE WHEN ISNULL(n.ExpedienteId, 0) > 0 AND (NULLIF(LTRIM(RTRIM(n.EnlaceUrl)),'') IS NULL OR n.EnlaceUrl = 'Asuntos.aspx')
                                            THEN 'FichaAsunto.aspx?id=EXP-' + CAST(n.ExpedienteId AS VARCHAR(12))
                                            ELSE ISNULL(NULLIF(n.EnlaceUrl,''), 'Asuntos.aspx')
                                       END AS EnlaceUrl,
                                       ISNULL(n.NumeroProceso,'') AS NumeroProceso
                                FROM dbo.LegalNotificacionesSatje n
                                LEFT JOIN dbo.LegalExpedientes e ON e.ExpedienteId = n.ExpedienteId
                                WHERE UPPER(ISNULL(n.Estado,'')) <> 'DESCARTADA'" + fSatExp + @"
                                ORDER BY n.FechaNotificacion DESC, n.NotificacionId DESC";
                            using (var rsj = cmdSat.ExecuteReader())
                            {
                                while (rsj.Read())
                                {
                                    int sId = Convert.ToInt32(rsj["NotificacionId"]);
                                    string nKey = "SATJE-" + sId;
                                    if (descartadas.Contains(nKey)) continue;
                                    bool isRead = leidas.Contains(nKey);
                                    if (!isRead) sinLeer++;
                                    CntNotifSatje++;

                                    string titJ = Convert.ToString(rsj["Titulo"]);
                                    string procJ = Convert.ToString(rsj["NumeroProceso"]);
                                    string urlJ = Convert.ToString(rsj["EnlaceUrl"]);
                                    string fecJ = rsj["FechaNotificacion"] != DBNull.Value
                                        ? Convert.ToDateTime(rsj["FechaNotificacion"]).ToString("dd MMM HH:mm", culNotif).Replace(".", "")
                                        : "Reciente";

                                    string subJ = string.IsNullOrEmpty(procJ) ? "Notificación judicial" : "Juicio " + procJ;
                                    sbSatje.Append(ConstruirNotifCardHtml("satje", nKey, isRead, "tone-info", "scale", "SATJE · " + fecJ.ToUpperInvariant(), titJ, subJ, urlJ));
                                }
                            }
                        }
                    }
                    catch { }
                    HtmlNotifSatje = sbSatje.ToString();

                    // 5c. Solicitudes abiertas con enlace directo al detalle
                    if (KpiSolicitudesNuevas > 0)
                    {
                        var sbSolNotif = new StringBuilder();
                        using (SqlCommand cmdTop = new SqlCommand())
                        {
                            cmdTop.Connection = con;
                            string fSolResp = uCtx.EsAdmin ? "" : (" AND (ISNULL(LTRIM(RTRIM(s.ResponsableAsignado)),'') = '' OR " + ConstruirInParametrizado(cmdTop, "nsol", uCtx.Nombres, "s.ResponsableAsignado") + ")");
                            cmdTop.CommandText = @"
                            SELECT TOP 6
                                s.SolicitudId, s.CodigoSolicitud, s.Titulo, s.CanalOrigen, s.Prioridad,
                                ISNULL(c.NombreRazonSocial, ISNULL(NULLIF(s.SolicitanteTexto,''), 'Cliente')) AS Solicitante
                            FROM dbo.LegalSolicitudes s
                            LEFT JOIN dbo.LegalClientes c ON s.ClienteId = c.ClienteId
                            WHERE s.Estado <> 'FINALIZADA'" + fSolResp + @"
                            ORDER BY s.FechaSolicitud DESC, s.SolicitudId DESC";
                            using (SqlDataReader rs = cmdTop.ExecuteReader())
                            {
                                while (rs.Read())
                                {
                                    int solId = Convert.ToInt32(rs["SolicitudId"]);
                                    string codS = Convert.ToString(rs["CodigoSolicitud"]);
                                    string titS = Convert.ToString(rs["Titulo"]);
                                    string canS = Convert.ToString(rs["CanalOrigen"]);
                                    string priS = Convert.ToString(rs["Prioridad"]);
                                    string solS = Convert.ToString(rs["Solicitante"]);
                                    string nKey = "SOL-" + codS;
                                    if (descartadas.Contains(nKey)) continue;
                                    bool isRead = leidas.Contains(nKey);
                                    if (!isRead) sinLeer++;
                                    CntNotifSolicitudes++;
                                    string toneS = priS == "URGENTE" ? "tone-danger" : (priS == "ALTA" ? "tone-warn" : "tone-info");
                                    string pref = priS == "URGENTE" ? "SOLICITUD URGENTE" : "NUEVA SOLICITUD";
                                    string urlSol = "Solicitudes.aspx?id=" + solId;
                                    sbSolNotif.Append(ConstruirNotifCardHtml("solicitudes", nKey, isRead, toneS, "mail", pref + " · " + codS, solS + " — " + titS, "Canal: " + canS, urlSol));
                                }
                            }
                        }
                        HtmlNotifSolicitudes = sbSolNotif.ToString();
                    }

                    CntNotifTodas = CntNotifPlazos + CntNotifSatje + CntNotifSolicitudes;
                    TotalNotifSinLeer = sinLeer;
                }
            }
            catch (SqlException ex)
            {
                System.Diagnostics.Trace.TraceWarning("No se pudo cargar el panel legal. Error SQL {0}.", ex.Number);
            }
        }

        private static string ObtenerNotifSvgIcon(string kind)
        {
            switch (kind)
            {
                case "calendar":
                    return "<svg width='14' height='14' viewBox='0 0 24 24' fill='none' stroke='currentColor' stroke-width='1.75' stroke-linecap='round' stroke-linejoin='round'><rect x='3' y='4' width='18' height='18' rx='2'/><line x1='16' y1='2' x2='16' y2='6'/><line x1='8' y1='2' x2='8' y2='6'/><line x1='3' y1='10' x2='21' y2='10'/></svg>";
                case "scale":
                    return "<svg width='14' height='14' viewBox='0 0 24 24' fill='none' stroke='currentColor' stroke-width='1.75' stroke-linecap='round' stroke-linejoin='round'><path d='M16 16l3-8 3 8c-.87.65-1.92 1-3 1s-2.13-.35-3-1z'/><path d='M2 16l3-8 3 8c-.87.65-1.92 1-3 1s-2.13-.35-3-1z'/><path d='M7 21h10'/><path d='M12 3v18'/><path d='M3 7h2c2 0 5-1 7-2 2 1 5 2 7 2h2'/></svg>";
                case "mail":
                    return "<svg width='14' height='14' viewBox='0 0 24 24' fill='none' stroke='currentColor' stroke-width='1.75' stroke-linecap='round' stroke-linejoin='round'><rect x='2' y='4' width='20' height='16' rx='2'/><polyline points='22 6 12 13 2 6'/></svg>";
                default:
                    return "<svg width='14' height='14' viewBox='0 0 24 24' fill='none' stroke='currentColor' stroke-width='1.75' stroke-linecap='round' stroke-linejoin='round'><path d='M14 2H6a2 2 0 0 0-2 2v16a2 2 0 0 0 2 2h12a2 2 0 0 0 2-2V8z'/><polyline points='14 2 14 8 20 8'/><line x1='16' y1='13' x2='8' y2='13'/><line x1='16' y1='17' x2='8' y2='17'/></svg>";
            }
        }

        private static string ConstruirNotifCardHtml(string cat, string nKey, bool isRead, string toneCls, string iconKind, string badgeTxt, string tit, string sub, string url)
        {
            string closeSvg = "<svg width='13' height='13' viewBox='0 0 24 24' fill='none' stroke='currentColor' stroke-width='1.75' stroke-linecap='round' stroke-linejoin='round'><line x1='18' y1='6' x2='6' y2='18'/><line x1='6' y1='6' x2='18' y2='18'/></svg>";
            return "<div class='ln-item " + toneCls + (isRead ? " is-read" : "") + "' data-cat='" + HttpUtility.HtmlAttributeEncode(cat) + "' data-notif-key='" + HttpUtility.HtmlEncode(nKey) + "' onclick=\"marcarNotifLeida(this, '" + HttpUtility.JavaScriptStringEncode(url) + "')\">" +
                   "<span class='ln-prio-dot' aria-hidden='true'></span>" +
                   "<span class='ln-type-ic' aria-hidden='true'>" + ObtenerNotifSvgIcon(iconKind) + "</span>" +
                   "<div class='ln-body'><div class='ln-row-top'><span class='ln-tit'>" + HttpUtility.HtmlEncode(tit) + "</span><span class='ln-tag'>" + HttpUtility.HtmlEncode(badgeTxt) + "</span></div>" +
                   "<div class='ln-sub'>" + HttpUtility.HtmlEncode(sub) + "</div></div>" +
                   "<span role='button' tabindex='0' class='ln-close' title='Ocultar alerta' onclick=\"descartarNotif(this, event)\">" + closeSvg + "</span>" +
                   "</div>";
        }
    }
}
