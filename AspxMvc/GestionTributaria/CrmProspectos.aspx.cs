using System;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.Web.UI;
using System.Web.UI.WebControls;
using Telerik.Web.UI;

namespace AspxMvc.GestionTributaria
{
    public partial class CrmProspectos : Page
    {
        private readonly string connString = ConfigurationManager.ConnectionStrings["DB_9AE444_facturacionAvConnectionString"].ConnectionString;

        protected bool PuedeAbrirPreanalisis
        {
            get
            {
                int perfil;
                return Session["userName"] != null && int.TryParse(Convert.ToString(Session["tipouser"]), out perfil)
                    && PreanalisisIvaProspectoService.EsPerfilSolicitante(perfil);
            }
        }

        protected void Page_Load(object sender, EventArgs e)
        {
            if (!IsPostBack)
            {
                CargarServicios();
                if (Request.QueryString["filtro"] == "reagendadas")
                {
                    ddlEstadoFiltro.SelectedValue = "CONTACTAR_LUEGO";
                }
            }
        }

        private void CargarServicios()
        {
            using (SqlConnection conn = new SqlConnection(connString))
            {
                string sql = "SELECT idServicio, descripcion FROM GTSERVICIOS ORDER BY descripcion";
                using (SqlCommand cmd = new SqlCommand(sql, conn))
                {
                    using (SqlDataAdapter da = new SqlDataAdapter(cmd))
                    {
                        DataTable dt = new DataTable();
                        da.Fill(dt);
                        ddlServicio.DataSource = dt;
                        ddlServicio.DataTextField = "descripcion";
                        ddlServicio.DataValueField = "idServicio";
                        ddlServicio.DataBind();
                    }
                }
            }
        }

        protected void btnFiltrar_Click(object sender, EventArgs e)
        {
            rgProspectos.Rebind();
        }

        protected void rgProspectos_NeedDataSource(object sender, GridNeedDataSourceEventArgs e)
        {
            using (SqlConnection conn = new SqlConnection(connString))
            {
                string sql = @"
                    SELECT c.idClienteSuperintendencia, c.ruc, c.nombre, c.telf1, c.celular1, c.email1,
                           ISNULL(c.telf1, '') + ' ' + ISNULL(c.celular1, '') AS Telefonos,
                           ISNULL(c.CrmEstado, 'NUEVO') AS CrmEstado, c.CrmIndicador, c.CrmObservacion, 
                           t.situacionLegal, ISNULL(t.creditoTributarioIva, 0) AS creditoTributarioIva, ISNULL(t.creditoTributarioRenta, 0) AS creditoTributarioRenta,
                           {0} AS AccesoPreanalisis
                    FROM GTSUPERINTENDENCIACLIENTES c
                    LEFT JOIN GTSUPERINTENDENCIATRIBUTARIO t ON c.idClienteSuperintendencia = t.idClienteSuperintendencia
                    WHERE (ISNULL(c.CrmEstado, 'NUEVO') = @estado OR @estado = 'TODOS')";

                if (!string.IsNullOrWhiteSpace(txtBusqueda.Text))
                {
                    sql += " AND (c.nombre LIKE @busq OR c.ruc LIKE @busq)";
                }
                
                sql += " ORDER BY c.CrmFechaProximaLlamada ASC, c.nombre ASC";

                const string sinSolicitud = "N'Sin solicitud'";
                const string responsables = @"COALESCE(STUFF((
                    SELECT NCHAR(10) + N'Solicitante: ' + COALESCE(v.usu_nombre,CONVERT(nvarchar(20),s.VendedorId))
                        + N' · Analista: ' + COALESCE(a.usu_nombre,CONVERT(nvarchar(20),s.AnalistaId),N'Por asignar')
                    FROM dbo.PreanalisisIvaProspecto s
                    LEFT JOIN dbo.Usuario v ON v.usu_secuencial=s.VendedorId
                    LEFT JOIN dbo.Usuario a ON a.usu_secuencial=s.AnalistaId
                    WHERE s.EsClientePotencial=0 AND s.ProspectoId=c.idClienteSuperintendencia
                    ORDER BY s.Id
                    FOR XML PATH(''), TYPE).value('.','nvarchar(max)'),1,1,N''),N'Sin solicitud')";
                string consulta = "IF OBJECT_ID(N'dbo.PreanalisisIvaProspecto',N'U') IS NOT NULL BEGIN "
                    + string.Format(sql, responsables) + " END ELSE BEGIN " + string.Format(sql, sinSolicitud) + " END";

                using (SqlCommand cmd = new SqlCommand(consulta, conn))
                {
                    cmd.Parameters.AddWithValue("@estado", ddlEstadoFiltro.SelectedValue);
                    if (!string.IsNullOrWhiteSpace(txtBusqueda.Text))
                    {
                        cmd.Parameters.AddWithValue("@busq", "%" + txtBusqueda.Text.Trim() + "%");
                    }

                    using (SqlDataAdapter da = new SqlDataAdapter(cmd))
                    {
                        DataTable dt = new DataTable();
                        da.Fill(dt);
                        rgProspectos.DataSource = dt;
                    }
                }
            }
        }

        protected void rgProspectos_ItemDataBound(object sender, GridItemEventArgs e)
        {
            if (e.Item is GridDataItem dataItem)
            {
                var lblSemaforo = dataItem.FindControl("lblSemaforo") as Label;
                var fila = (DataRowView)dataItem.DataItem;
                string situacion = Convert.ToString(fila["situacionLegal"]);
                decimal iva = Convert.ToDecimal(fila["creditoTributarioIva"]);
                decimal renta = Convert.ToDecimal(fila["creditoTributarioRenta"]);

                if (situacion.ToUpper().Contains("ACTIVA"))
                {
                    if (iva > 0 || renta > 0)
                    {
                        lblSemaforo.Text = "ALTA Prioridad";
                        lblSemaforo.CssClass = "semaforo-verde";
                    }
                    else
                    {
                        lblSemaforo.Text = "MEDIA Prioridad";
                        lblSemaforo.CssClass = "semaforo-amarillo";
                    }
                }
                else
                {
                    lblSemaforo.Text = "BAJA Prioridad";
                    lblSemaforo.CssClass = "semaforo-rojo";
                }
            }
        }

        protected void rgProspectos_ItemCommand(object sender, GridCommandEventArgs e)
        {
            if (e.Item is GridDataItem dataItem)
            {
                int idProspecto = (int)dataItem.GetDataKeyValue("idClienteSuperintendencia");
                
                                if (e.CommandName == "Gestionar")
                {
                    hfGestionId.Value = idProspecto.ToString();
                    txtGestionProspecto.Text = dataItem.GetDataKeyValue("ruc")?.ToString() + " - " + dataItem.GetDataKeyValue("nombre")?.ToString();
                    
                    // Cargar valores previos
                    string ind = Convert.ToString(dataItem.GetDataKeyValue("CrmIndicador"));
                    string obs = Convert.ToString(dataItem.GetDataKeyValue("CrmObservacion"));
                    
                    if (ddlIndicador.Items.FindByValue(ind) != null) ddlIndicador.SelectedValue = ind;
                    else ddlIndicador.SelectedIndex = 0;
                    
                    txtObservacion.Text = obs;
                    
                    pnlModalGestion.Visible = true;
                }
                else if (e.CommandName == "Convertir")
                {
                    hfProspectoId.Value = idProspecto.ToString();
                    hfRuc.Value = dataItem.GetDataKeyValue("ruc")?.ToString();
                    hfNombre.Value = dataItem.GetDataKeyValue("nombre")?.ToString();
                    hfEmail.Value = dataItem.GetDataKeyValue("email1")?.ToString();
                    hfTelf.Value = dataItem.GetDataKeyValue("telf1")?.ToString();
                    
                    txtProspectoNombre.Text = hfRuc.Value + " - " + hfNombre.Value;
                    ddlServicio.SelectedIndex = 0;
                    txtValorEstimado.Text = "";
                    txtNecesidad.Text = "";

                    pnlModalOportunidad.Visible = true;
                }
            }
        }

                private void CambiarEstadoProspecto(int id, string estado, string indicador = null, string observacion = null, DateTime? fechaProximaLlamada = null)
        {
            using (SqlConnection conn = new SqlConnection(connString))
            {
                string sql = "UPDATE GTSUPERINTENDENCIACLIENTES SET CrmEstado = @est, CrmFechaGestion = GETDATE()";
                if (indicador != null) sql += ", CrmIndicador = @ind";
                if (observacion != null) sql += ", CrmObservacion = @obs";
                if (fechaProximaLlamada != null) sql += ", CrmFechaProximaLlamada = @prox";
                else sql += ", CrmFechaProximaLlamada = NULL"; // Clear it if not postponed
                sql += " WHERE idClienteSuperintendencia = @id";
                
                using (SqlCommand cmd = new SqlCommand(sql, conn))
                {
                    cmd.Parameters.AddWithValue("@est", estado);
                    cmd.Parameters.AddWithValue("@id", id);
                    if (indicador != null) cmd.Parameters.AddWithValue("@ind", indicador);
                    if (observacion != null) cmd.Parameters.AddWithValue("@obs", observacion);
                    if (fechaProximaLlamada != null) cmd.Parameters.AddWithValue("@prox", fechaProximaLlamada.Value);
                    conn.Open();
                    cmd.ExecuteNonQuery();
                }
            }
        }

                protected void btnCancelarGestion_Click(object sender, EventArgs e)
        {
            pnlModalGestion.Visible = false;
        }

        protected void btnGuardarGestion_Click(object sender, EventArgs e)
        {
            int idProspecto = int.Parse(hfGestionId.Value);
            string indicador = ddlIndicador.SelectedValue;
            
            // Lgica Inteligente de Mapeo de Estado
            string estadoDestino = "NUEVO";
            if (indicador == "Equivocado / No Existe" || indicador == "Rechazado / No Interesado")
            {
                estadoDestino = "DESCARTADO";
            }
            else if (indicador == "No Contesta" || indicador == "Volver a Llamar" || indicador == "Interesado")
            {
                estadoDestino = "CONTACTAR_LUEGO";
            }
            
            DateTime? proxima = null;
            if (estadoDestino == "CONTACTAR_LUEGO")
            {
                if (DateTime.TryParse(txtFechaProximaLlamada.Text + " " + txtHoraProximaLlamada.Text, out DateTime parsed))
                {
                    proxima = parsed;
                }
            }
            
            CambiarEstadoProspecto(idProspecto, estadoDestino, indicador, txtObservacion.Text, proxima);
            
            pnlModalGestion.Visible = false;
            rgProspectos.Rebind();
        }

        protected void btnCancelarOportunidad_Click(object sender, EventArgs e)
        {
            pnlModalOportunidad.Visible = false;
        }

        protected void btnGuardarOportunidad_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrEmpty(ddlServicio.SelectedValue))
            {
                ScriptManager.RegisterStartupScript(this, GetType(), "err", "alert('Seleccione un servicio principal.');", true);
                return;
            }

            int idProspecto = int.Parse(hfProspectoId.Value);
            string ruc = hfRuc.Value;
            string nombre = hfNombre.Value;
            string email = hfEmail.Value;
            string telf = hfTelf.Value;
            
            // 1. Obtener ID de Usuario Actual (Mocked to 54, assuming static context or Session)
            int idUsuario = Session["usu_secuencial"] != null ? Convert.ToInt32(Session["usu_secuencial"]) : 54;

            int idClientePotencial = 0;

            using (SqlConnection conn = new SqlConnection(connString))
            {
                conn.Open();
                
                // Buscar si ya existe el Cliente Potencial por Nombre o Email
                string sqlCheck = "SELECT TOP 1 Id FROM ComercialClientePotencial WHERE NombreCompleto = @nom OR (Correo = @email AND Correo <> '')";
                using (SqlCommand cmd = new SqlCommand(sqlCheck, conn))
                {
                    cmd.Parameters.AddWithValue("@nom", nombre);
                    cmd.Parameters.AddWithValue("@email", email);
                    object res = cmd.ExecuteScalar();
                    if (res != null)
                    {
                        idClientePotencial = Convert.ToInt32(res);
                    }
                }

                // Si no existe, lo creamos
                if (idClientePotencial == 0)
                {
                    string sqlInsertCP = @"INSERT INTO ComercialClientePotencial (NombreCompleto, Correo, Telefono, UsuarioRegistroId) 
                                           OUTPUT INSERTED.Id 
                                           VALUES (@nom, @email, @tel, @usu)";
                    using (SqlCommand cmd = new SqlCommand(sqlInsertCP, conn))
                    {
                        cmd.Parameters.AddWithValue("@nom", nombre);
                        cmd.Parameters.AddWithValue("@email", email);
                        cmd.Parameters.AddWithValue("@tel", telf);
                        cmd.Parameters.AddWithValue("@usu", idUsuario);
                        idClientePotencial = (int)cmd.ExecuteScalar();
                    }
                }

                // 2. Crear la Oportunidad
                string sqlInsertOp = @"INSERT INTO ComercialOportunidad 
                                      (ClientePotencialId, ResponsableUsuarioId, OrigenContacto, ServicioPrincipalId, DescripcionNecesidad, ValorEstimado, Etapa, ProbabilidadCierre, Prioridad, Estado)
                                      VALUES (@cp, @resp, 'Superintendencia', @srv, @nec, @val, 'PRIMERA_REUNION', 30, 'MEDIA', 'ACTIVA')";
                
                using (SqlCommand cmd = new SqlCommand(sqlInsertOp, conn))
                {
                    cmd.Parameters.AddWithValue("@cp", idClientePotencial);
                    cmd.Parameters.AddWithValue("@resp", idUsuario);
                    cmd.Parameters.AddWithValue("@srv", ddlServicio.SelectedValue);
                    cmd.Parameters.AddWithValue("@nec", txtNecesidad.Text);
                    cmd.Parameters.AddWithValue("@val", string.IsNullOrEmpty(txtValorEstimado.Text) ? 0 : decimal.Parse(txtValorEstimado.Text));
                    cmd.ExecuteNonQuery();
                }
            }

            // 3. Cambiar estado del prospecto a CONVERTIDO
            CambiarEstadoProspecto(idProspecto, "CONVERTIDO", null, null);

            pnlModalOportunidad.Visible = false;
            rgProspectos.Rebind();
            
            ScriptManager.RegisterStartupScript(this, GetType(), "ok", "alert('Prospecto convertido exitosamente en oportunidad.');", true);
        }
    }
}
