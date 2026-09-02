using System;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.Web.UI;
using System.Web.UI.WebControls;

namespace AspxMvc.GestionTributaria
{
    public partial class TramitesAnalisis : Page
    {
        private readonly string connectionString = ConfigurationManager.ConnectionStrings["DB_9AE444_facturacionAvConnectionString"].ConnectionString;

        private int UsuarioActual
        {
            get { int usuario; return int.TryParse(Convert.ToString(Session["userId"]), out usuario) ? usuario : 0; }
        }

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
            if (e.CommandName != "Gestionar") return;
            int id;
            if (!int.TryParse(Convert.ToString(e.CommandArgument), out id)) return;
            GridViewRow fila = (e.CommandSource as Control) == null ? null : (e.CommandSource as Control).NamingContainer as GridViewRow;
            TextBox observacion = fila == null ? null : fila.FindControl("txtObservacion") as TextBox;
            string texto = observacion == null ? string.Empty : observacion.Text.Trim();
            if (string.IsNullOrWhiteSpace(texto))
            {
                MostrarMensaje("Ingrese una observación antes de gestionar el trámite.", true);
                return;
            }

            int clienteId;
            using (SqlConnection conexion = new SqlConnection(connectionString))
            {
                conexion.Open();
                using (SqlTransaction transaccion = conexion.BeginTransaction())
                {
                    try
                    {
                        using (SqlCommand consultar = new SqlCommand("SELECT ClienteId FROM dbo.AnalisisOportunidadTramite WHERE Id=@id AND Estado='EN_ANALISIS'", conexion, transaccion))
                        {
                            consultar.Parameters.AddWithValue("@id", id);
                            object resultado = consultar.ExecuteScalar();
                            if (resultado == null || resultado == DBNull.Value) throw new InvalidOperationException("El trámite ya no está disponible en análisis.");
                            clienteId = Convert.ToInt32(resultado);
                        }
                        using (SqlCommand actualizar = new SqlCommand("UPDATE dbo.AnalisisOportunidadTramite SET FechaActualizacion=GETDATE() WHERE Id=@id AND Estado='EN_ANALISIS'", conexion, transaccion))
                        {
                            actualizar.Parameters.AddWithValue("@id", id);
                            actualizar.ExecuteNonQuery();
                        }
                        transaccion.Commit();
                    }
                    catch (Exception ex)
                    {
                        transaccion.Rollback();
                        MostrarMensaje("No fue posible gestionar el trámite: " + ex.Message, true);
                        return;
                    }
                }
            }

            Cliente360ActividadService.Registrar(clienteId, UsuarioActual, "Gestión de trámite", "Proceso " + id + ". " + texto);
            MostrarMensaje("Gestión registrada en Cliente 360.", false);
            CargarListado();
        }

        private void CargarListado()
        {
            if (!RepositorioTramitesService.EstructuraDisponible())
            {
                gvTramites.DataSource = null;
                gvTramites.DataBind();
                lblResultados.Text = "0 trámite(s) mostrado(s)";
                MostrarMensaje("Antes de usar esta sección, ejecute manualmente el script CrearAnalisisOportunidadTramite.sql actualizado.", true);
                return;
            }

            string filtro = (txtBuscar.Text ?? string.Empty).Trim();
            string consulta = @"SELECT o.Id,o.Id AS NumeroProceso,c.nombreRazonSocial AS Cliente,s.descripcion AS Servicio,
                RIGHT('0'+CONVERT(VARCHAR(2),o.MesDesde),2)+'/'+CONVERT(VARCHAR(4),o.AnioDesde)+' a '+RIGHT('0'+CONVERT(VARCHAR(2),o.MesHasta),2)+'/'+CONVERT(VARCHAR(4),o.AnioHasta) AS Periodo,
                CONVERT(VARCHAR(10),o.FechaIngreso,103) AS FechaIngreso,CONVERT(VARCHAR(10),o.FechaEntrega,103) AS FechaEntrega,
                ISNULL(o.ValorSolicitado,0) AS ValorSolicitado,ISNULL(o.Tasa,0) AS Tasa
                FROM dbo.AnalisisOportunidadTramite o
                INNER JOIN CLIENTES c ON c.codCliente=o.ClienteId
                INNER JOIN GTSERVICIOS s ON s.idServicio=o.ServicioId
                WHERE o.Estado='EN_ANALISIS'";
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
            lblMensaje.CssClass = "ta-message " + (error ? "error" : "ok");
            lblMensaje.Text = Server.HtmlEncode(texto);
        }
    }
}
