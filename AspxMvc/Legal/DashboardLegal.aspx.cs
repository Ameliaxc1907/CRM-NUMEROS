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

        private void CargarDatosDashboard()
        {
            try
            {
                // 1. Obtener total de expedientes activos
                string queryCount = "SELECT COUNT(*) FROM LegalExpedientes WHERE Estado = 'ACTIVO'";
                object total = null;

                using (SqlConnection con = new SqlConnection(CadenaConexionLegal))
                {
                    using (SqlCommand cmd = new SqlCommand(queryCount, con))
                    {
                        con.Open();
                        total = cmd.ExecuteScalar();
                    }
                }

                if (ltTotalAsuntos != null)
                {
                    ltTotalAsuntos.Text = (total != null) ? total.ToString() : "0";
                }

                // 2. Obtener los expedientes junto al nombre del cliente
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

                        html.AppendFormat("<tr data-id='EXP-{0}'>", row["ExpedienteId"]);
                        html.AppendFormat("<td><span class='fecha-dot'><span class='dot dot-amber'></span> {0:dd MMM}</span></td>", fecha);
                        html.AppendFormat("<td><div class='asunto-title'>{0}</div><div class='asunto-sub' style='font-size:0.75rem; color:#64748b;'>{1}</div></td>", titulo, materia);
                        html.AppendFormat("<td>{0}</td>", cliente);
                        html.AppendFormat("<td><span class='badge-estado badge-proceso'>{0}</span></td>", estado);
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
