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
            @"Data Source=68.178.204.190;Initial Catalog=SistemaJuridicoLocal;User ID=numericasoft;Password=numericaecuador;Connect Timeout=30;";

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
            try
            {
                using (SqlConnection con = new SqlConnection(CadenaConexionLegal))
                {
                    con.Open();

                    // 1. KPIs reales desde LegalExpedientes
                    string queryKpis = @"
                        SELECT
                            ISNULL(SUM(CASE WHEN UPPER(ISNULL(Estado,'')) = 'ACTIVO' THEN 1 ELSE 0 END), 0) AS Activos,
                            ISNULL(SUM(CASE WHEN UPPER(ISNULL(Estado,'')) = 'ACTIVO' AND FechaApertura >= DATEADD(day, -30, GETDATE()) THEN 1 ELSE 0 END), 0) AS ActivosMes,
                            ISNULL(SUM(CASE WHEN UPPER(ISNULL(Estado,'')) LIKE '%PEND%' OR UPPER(ISNULL(Estado,'')) LIKE '%PROCESO%' THEN 1 ELSE 0 END), 0) AS Pendientes,
                            ISNULL(SUM(CASE WHEN UPPER(ISNULL(Estado,'')) LIKE '%URGEN%' THEN 1 ELSE 0 END), 0) AS Urgentes,
                            ISNULL(SUM(CASE WHEN FechaCierre IS NOT NULL AND FechaCierre < CAST(GETDATE() AS DATE) AND UPPER(ISNULL(Estado,'')) NOT IN ('CERRADO','FINALIZADO') THEN 1 ELSE 0 END), 0) AS Vencidas,
                            ISNULL(SUM(CASE WHEN UPPER(ISNULL(Estado,'')) LIKE '%REVIS%' THEN 1 ELSE 0 END), 0) AS EnRevision,
                            COUNT(*) AS Total
                        FROM LegalExpedientes";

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

                    // 2. Asuntos por país
                    string queryPaises = @"
                        SELECT ISNULL(p.Nombre, 'Otros') AS Pais, COUNT(*) AS Total
                        FROM LegalExpedientes e
                        LEFT JOIN LegalPaises p ON e.PaisId = p.PaisId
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
                            if (idx < 4 && !nombrePais.Equals("Otros", StringComparison.OrdinalIgnoreCase))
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

                    string[] paleta = { "#3b82f6", "#2563eb", "#f59e0b", "#10b981", "#64748b" };
                    if (paises.Count > 0)
                    {
                        var sbLeg = new StringBuilder();
                        var sbLabels = new StringBuilder("[");
                        var sbData = new StringBuilder("[");
                        var sbColors = new StringBuilder("[");

                        for (int i = 0; i < paises.Count; i++)
                        {
                            string color = i < paleta.Length ? paleta[i] : "#64748b";
                            string pName = paises[i].Key;
                            int pCount = paises[i].Value;

                            sbLeg.Append("<div class='country-row'>")
                                 .Append("<span class='country-name'><span class='cc' style='background:" + color + "'></span> " + HttpUtility.HtmlEncode(pName) + "</span>")
                                 .Append("<span class='country-num'>" + pCount + "</span>")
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
                        HtmlPaisesLeyenda = "<div class='country-row'><span class='country-name'>Sin expedientes</span><span class='country-num'>0</span></div>";
                    }

                    // 3. Carga de trabajo por abogada
                    string queryCarga = @"
                        SELECT ISNULL(NULLIF(LTRIM(RTRIM(AbogadaResponsable)), ''), 'Sin asignar') AS Abogada, COUNT(*) AS Total
                        FROM LegalExpedientes
                        GROUP BY ISNULL(NULLIF(LTRIM(RTRIM(AbogadaResponsable)), ''), 'Sin asignar')
                        ORDER BY Total DESC, Abogada ASC";

                    var cargas = new System.Collections.Generic.List<System.Collections.Generic.KeyValuePair<string, int>>();
                    using (SqlCommand cmd = new SqlCommand(queryCarga, con))
                    using (SqlDataReader r = cmd.ExecuteReader())
                    {
                        while (r.Read())
                        {
                            cargas.Add(new System.Collections.Generic.KeyValuePair<string, int>(
                                r["Abogada"].ToString(),
                                Convert.ToInt32(r["Total"])
                            ));
                        }
                    }

                    if (cargas.Count > 0)
                    {
                        int maxCarga = cargas[0].Value;
                        var sbCarga = new StringBuilder();
                        for (int i = 0; i < cargas.Count; i++)
                        {
                            string abogada = cargas[i].Key;
                            int cant = cargas[i].Value;
                            int pct = maxCarga > 0 ? (int)Math.Round(cant * 100.0 / maxCarga) : 0;
                            string avClass = "av" + ((i % 3) + 1);
                            string iniciales = ObtenerInicialesAbogada(abogada);

                            sbCarga.Append("<div class='workload-row'>")
                                   .Append("<div class='workload-avatar " + avClass + "'>" + HttpUtility.HtmlEncode(iniciales) + "</div>")
                                   .Append("<div class='workload-name'>" + HttpUtility.HtmlEncode(abogada) + "</div>")
                                   .Append("<div class='workload-bar-wrap'><div class='workload-bar' style='width:" + pct + "%'></div></div>")
                                   .Append("<div class='workload-num'>" + cant + "</div>")
                                   .Append("</div>");
                        }
                        HtmlCargaAbogadas = sbCarga.ToString();
                    }
                    else
                    {
                        HtmlCargaAbogadas = "<div style='color:#64748b;font-size:13px;'>Sin carga asignada</div>";
                    }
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
