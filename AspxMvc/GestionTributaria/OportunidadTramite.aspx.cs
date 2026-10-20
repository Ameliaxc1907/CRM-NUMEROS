using System;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.Web.UI;
using System.Web.UI.WebControls;

namespace AspxMvc.GestionTributaria
{
    public partial class OportunidadTramite : Page
    {
        private readonly string connectionString = ConfigurationManager.ConnectionStrings["DB_9AE444_facturacionAvConnectionString"].ConnectionString;

        protected void Page_Load(object sender, EventArgs e)
        {
            if (!IsPostBack) CargarListado();
        }

        protected void btnBuscar_Click(object sender, EventArgs e) { CargarListado(); }

        protected void btnLimpiarBusqueda_Click(object sender, EventArgs e)
        {
            txtBuscar.Text = string.Empty;
            CargarListado();
        }

        protected void gvTramites_RowCommand(object sender, GridViewCommandEventArgs e)
        {
            if (e.CommandName != "TomarCaso") return;
            int id;
            if (!int.TryParse(Convert.ToString(e.CommandArgument), out id)) return;
            if (!RepositorioTramitesService.EstructuraDisponible())
            {
                MostrarMensaje("Antes de continuar, ejecute manualmente el script CrearAnalisisOportunidadTramite.sql actualizado.", true);
                return;
            }

            using (SqlConnection conexion = new SqlConnection(connectionString))
            using (SqlCommand comando = new SqlCommand(@"UPDATE dbo.AnalisisOportunidadTramite
                SET Estado='EN_ANALISIS',FechaActualizacion=GETDATE()
                WHERE Id=@id AND Estado IN ('REPOSITORIO','ACTIVA')", conexion))
            {
                comando.Parameters.AddWithValue("@id", id);
                conexion.Open();
                if (comando.ExecuteNonQuery() != 1)
                {
                    MostrarMensaje("El trámite ya fue tomado por otro usuario o ya no está disponible.", true);
                    CargarListado();
                    return;
                }
                using (var consultarCliente = new SqlCommand("SELECT ClienteId FROM dbo.AnalisisOportunidadTramite WHERE Id=@id", conexion))
                {
                    consultarCliente.Parameters.AddWithValue("@id", id);
                    object cliente = consultarCliente.ExecuteScalar();
                    if (cliente != null && cliente != DBNull.Value)
                        Cliente360ActividadService.Registrar(conexion, null, Convert.ToInt32(cliente), Cliente360ActividadService.UsuarioActual(),
                            "Trámite tomado para análisis", "Trámite #" + id + ".");
                }
            }
            Response.Redirect("TramitesAnalisis.aspx");
        }

        private void CargarListado()
        {
            if (!RepositorioTramitesService.EstructuraDisponible())
            {
                gvTramites.DataSource = null;
                gvTramites.DataBind();
                lblResultados.Text = "0 trámite(s) mostrado(s)";
                MostrarMensaje("Para enlazar automáticamente las ventas, ejecute manualmente el script CrearAnalisisOportunidadTramite.sql actualizado.", true);
                return;
            }

            string filtro = (txtBuscar.Text ?? string.Empty).Trim();
            string consulta = @"SELECT o.Id,o.Id AS NumeroProceso,c.nombreRazonSocial AS Cliente,s.descripcion AS Servicio,
                CASE
                  WHEN o.AnioDesde BETWEEN 1900 AND 2200 AND o.AnioDesde=o.AnioHasta THEN CONVERT(VARCHAR(4),o.AnioDesde)
                  WHEN o.AnioDesde BETWEEN 1900 AND 2200 AND o.AnioHasta BETWEEN 1900 AND 2200
                       THEN RIGHT('0'+CONVERT(VARCHAR(2),o.MesDesde),2)+'/'+CONVERT(VARCHAR(4),o.AnioDesde)+' a '+RIGHT('0'+CONVERT(VARCHAR(2),o.MesHasta),2)+'/'+CONVERT(VARCHAR(4),o.AnioHasta)
                  ELSE CONVERT(VARCHAR(4),YEAR(o.FechaIngreso))
                END AS Periodo,
                CONVERT(VARCHAR(10),o.FechaIngreso,103) AS FechaIngreso,CONVERT(VARCHAR(10),o.FechaEntrega,103) AS FechaEntrega
                FROM dbo.AnalisisOportunidadTramite o
                INNER JOIN CLIENTES c ON c.codCliente=o.ClienteId
                INNER JOIN GTSERVICIOS s ON s.idServicio=o.ServicioId
                WHERE o.Estado IN ('REPOSITORIO','ACTIVA')";
            SqlParameter parametro = null;
            if (!string.IsNullOrWhiteSpace(filtro))
            {
                consulta += @" AND (c.nombreRazonSocial LIKE @filtro OR s.descripcion LIKE @filtro OR CONVERT(VARCHAR(20),o.Id) LIKE @filtro
                    OR CONVERT(VARCHAR(4),o.AnioDesde) LIKE @filtro OR CONVERT(VARCHAR(4),o.AnioHasta) LIKE @filtro)";
                parametro = new SqlParameter("@filtro", "%" + filtro + "%");
            }
            consulta += " ORDER BY o.Id DESC";
            DataTable datos = Consultar(consulta, parametro);
            gvTramites.DataSource = datos;
            gvTramites.DataBind();
            lblResultados.Text = datos.Rows.Count + " trámite(s) mostrado(s)";
        }

        private DataTable Consultar(string consulta, SqlParameter parametro)
        {
            DataTable tabla = new DataTable();
            using (SqlConnection conexion = new SqlConnection(connectionString))
            using (SqlCommand comando = new SqlCommand(consulta, conexion))
            using (SqlDataAdapter adaptador = new SqlDataAdapter(comando))
            {
                if (parametro != null) comando.Parameters.Add(parametro);
                adaptador.Fill(tabla);
            }
            return tabla;
        }

        private void MostrarMensaje(string texto, bool error)
        {
            lblMensaje.Visible = true;
            lblMensaje.CssClass = "rt-message " + (error ? "error" : "ok");
            lblMensaje.Text = Server.HtmlEncode(texto);
        }
    }
}
