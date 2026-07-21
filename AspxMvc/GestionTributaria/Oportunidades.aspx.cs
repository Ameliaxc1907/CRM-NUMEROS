using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Web;
using System.Web.UI;
using System.Web.UI.WebControls;
using Telerik.Web.UI;

namespace AspxMvc.GestionTributaria
{
    public partial class Oportunidades : Page
    {
        private readonly string connectionString = ConfigurationManager.ConnectionStrings["DB_9AE444_facturacionAvConnectionString"].ConnectionString;
        private static readonly string[] Etapas = { "CITA_AGENDADA", "PRIMERA_REUNION", "PROPUESTA", "COTIZACION", "GANADA" };
        private static readonly string[] NombresEtapa = { "Cita agendada", "Primera reunión", "Propuesta", "Cotización", "Ganada" };
        private static readonly string[] ColoresEtapa = { "#0e7490", "#2563eb", "#ea580c", "#7c3aed", "#16a34a" };

        private int UsuarioActual
        {
            get
            {
                int usuario;
                return int.TryParse(Convert.ToString(Session["userId"]), out usuario) ? usuario : 0;
            }
        }

        private bool VistaFormulario
        {
            get
            {
                int id;
                return string.Equals(Convert.ToString(Request.QueryString["vista"]), "crear", StringComparison.OrdinalIgnoreCase)
                    || int.TryParse(Request.QueryString["id"], out id) && id > 0;
            }
        }

        private int OportunidadActual
        {
            get { return ViewState["OportunidadActual"] == null ? 0 : Convert.ToInt32(ViewState["OportunidadActual"]); }
            set { ViewState["OportunidadActual"] = value; }
        }

        protected void Page_Load(object sender, EventArgs e)
        {
            if (UsuarioActual <= 0)
            {
                Response.Redirect("~/PaginasUsuarios/IngresoSistema.aspx");
                return;
            }

            pnlTablero.Visible = !VistaFormulario;

            if (!IsPostBack)
            {
                CargarServicios();
                CargarUsuarios();
                CargarClientes("");
                CargarOrigenesFiltro();
                PrepararNuevaOportunidad();

                int id;
                if (int.TryParse(Request.QueryString["id"], out id) && id > 0)
                    CargarOportunidad(id);
                else if (VistaFormulario)
                    pnlFormulario.Visible = true;
            }
            CargarTablero();
        }

        private DataTable Consultar(string consulta, params SqlParameter[] parametros)
        {
            DataTable tabla = new DataTable();
            using (SqlConnection conexion = new SqlConnection(connectionString))
            using (SqlCommand comando = new SqlCommand(consulta, conexion))
            using (SqlDataAdapter adaptador = new SqlDataAdapter(comando))
            {
                if (parametros != null) comando.Parameters.AddRange(parametros);
                adaptador.Fill(tabla);
            }
            return tabla;
        }

        private void CargarServicios()
        {
            DataTable servicios = Consultar("SELECT idServicio, descripcion FROM GTSERVICIOS ORDER BY descripcion");
            ddlServicioPrincipal.DataSource = servicios;
            ddlServicioPrincipal.DataTextField = "descripcion";
            ddlServicioPrincipal.DataValueField = "idServicio";
            ddlServicioPrincipal.DataBind();
            ddlServicioPrincipal.Items.Insert(0, new ListItem("Seleccione un servicio", ""));

            lstServiciosAdicionales.DataSource = servicios;
            lstServiciosAdicionales.DataTextField = "descripcion";
            lstServiciosAdicionales.DataValueField = "idServicio";
            lstServiciosAdicionales.DataBind();
        }

        private void CargarUsuarios()
        {
            DataTable usuarios = Consultar("SELECT usu_secuencial, usu_nombre FROM Usuario WHERE usu_estado = 'A' ORDER BY usu_nombre");
            ddlResponsableActividad.DataSource = usuarios;
            ddlResponsableActividad.DataTextField = "usu_nombre";
            ddlResponsableActividad.DataValueField = "usu_secuencial";
            ddlResponsableActividad.DataBind();
            Seleccionar(ddlResponsableActividad, UsuarioActual.ToString());
        }

        private void CargarClientes(string filtro)
        {
            string texto = (filtro ?? "").Trim();
            string sql = "SELECT TOP 100 codCliente, nombreRazonSocial FROM CLIENTES WHERE estado = 'A'";
            if (!string.IsNullOrWhiteSpace(texto))
                sql += " AND (nombreRazonSocial LIKE @filtro OR numeroIdentificacion LIKE @filtro OR celular LIKE @filtro)";
            sql += " ORDER BY nombreRazonSocial";
            DataTable clientes = Consultar(sql, new SqlParameter("@filtro", "%" + texto + "%"));
            ddlCliente.DataSource = clientes;
            ddlCliente.DataTextField = "nombreRazonSocial";
            ddlCliente.DataValueField = "codCliente";
            ddlCliente.DataBind();
            ddlCliente.Items.Insert(0, new ListItem(texto == "" ? "Busque un cliente" : "Seleccione el cliente", ""));
        }

        protected void acbCliente_DataSourceSelect(object sender, AutoCompleteBoxDataSourceSelectEventArgs e)
        {
            string filtro = (e.FilterString ?? "").Trim().Replace(" ", "%");
            SqlClientesOportunidad.SelectParameters["filtro"].DefaultValue = "%" + filtro + "%";
        }

        protected void acbCliente_EntryAdded(object sender, AutoCompleteEntryEventArgs e)
        {
            AutoCompleteBoxEntry entrada = e == null ? null : e.Entry;
            if (entrada == null && acbCliente.Entries.Count > 0)
                entrada = acbCliente.Entries[acbCliente.Entries.Count - 1];
            if (entrada == null) return;

            acbCliente.Entries.Clear();
            acbCliente.Entries.Add(new AutoCompleteBoxEntry(entrada.Text, entrada.Value));
            hdnClienteId.Value = entrada.Value;
            lblClienteSeleccionado.Text = "Cliente seleccionado: " + entrada.Text;
            Seleccionar(ddlCliente, entrada.Value);
        }

        private void CargarOrigenesFiltro()
        {
            string seleccionado = ddlFiltroOrigen.SelectedValue;
            ddlFiltroOrigen.Items.Clear();
            ddlFiltroOrigen.Items.Add(new ListItem("Todos los orígenes", ""));
            DataTable origenes = Consultar("SELECT DISTINCT OrigenContacto FROM ComercialOportunidad WHERE Estado='ACTIVA' ORDER BY OrigenContacto");
            foreach (DataRow fila in origenes.Rows)
                ddlFiltroOrigen.Items.Add(new ListItem(Convert.ToString(fila[0]), Convert.ToString(fila[0])));
            Seleccionar(ddlFiltroOrigen, seleccionado);
        }

        private void PrepararNuevaOportunidad()
        {
            OportunidadActual = 0;
            litTituloFormulario.Text = "Nueva oportunidad";
            lblFechaCreacion.Text = DateTime.Now.ToString("dd/MM/yyyy HH:mm");
            lblResponsable.Text = ObtenerNombreUsuario(UsuarioActual);
            txtFechaActividad.Text = DateTime.Today.ToString("yyyy-MM-dd");
            txtHoraActividad.Text = DateTime.Now.ToString("HH:mm");
            hdnClienteId.Value = "";
            lblClienteSeleccionado.Text = "";
            acbCliente.Entries.Clear();
            ddlEtapa.SelectedValue = Etapas[0];
            ddlEtapa.Enabled = false;
            btnAvanzar.Visible = false;
            btnEliminar.Visible = false;
            litActividades.Text = "";
        }

        private string ObtenerNombreUsuario(int usuarioId)
        {
            DataTable usuario = Consultar("SELECT usu_nombre FROM Usuario WHERE usu_secuencial=@id", new SqlParameter("@id", usuarioId));
            return usuario.Rows.Count == 0 ? "Usuario" : Convert.ToString(usuario.Rows[0][0]);
        }

        protected void btnNueva_Click(object sender, EventArgs e)
        {
            Response.Redirect("Oportunidades.aspx?vista=crear", false);
            Context.ApplicationInstance.CompleteRequest();
        }

        protected void btnCerrarFormulario_Click(object sender, EventArgs e)
        {
            Response.Redirect("Oportunidades.aspx", false);
            Context.ApplicationInstance.CompleteRequest();
        }

        protected void btnFiltrar_Click(object sender, EventArgs e)
        {
            CargarTablero();
        }

        private void CargarOportunidad(int id)
        {
            DataTable datos = Consultar(@"SELECT o.*, c.nombreRazonSocial, u.usu_nombre, s.descripcion AS Servicio
                FROM ComercialOportunidad o
                LEFT JOIN CLIENTES c ON c.codCliente=o.ClienteId
                LEFT JOIN Usuario u ON u.usu_secuencial=o.ResponsableUsuarioId
                LEFT JOIN GTSERVICIOS s ON s.idServicio=o.ServicioPrincipalId
                WHERE o.Id=@id AND o.Estado='ACTIVA'", new SqlParameter("@id", id));
            if (datos.Rows.Count == 0) return;

            DataRow fila = datos.Rows[0];
            OportunidadActual = id;
            pnlFormulario.Visible = true;
            litTituloFormulario.Text = "Editar oportunidad #" + id;
            lblFechaCreacion.Text = Convert.ToDateTime(fila["FechaCreacion"]).ToString("dd/MM/yyyy HH:mm");
            lblResponsable.Text = Convert.ToString(fila["usu_nombre"]);
            CargarClientes(Convert.ToString(fila["nombreRazonSocial"]));
            Seleccionar(ddlCliente, Convert.ToString(fila["ClienteId"]));
            hdnClienteId.Value = Convert.ToString(fila["ClienteId"]);
            acbCliente.Entries.Clear();
            acbCliente.Entries.Add(new AutoCompleteBoxEntry(Convert.ToString(fila["nombreRazonSocial"]), Convert.ToString(fila["ClienteId"])));
            lblClienteSeleccionado.Text = "Cliente seleccionado: " + Convert.ToString(fila["nombreRazonSocial"]);
            Seleccionar(ddlOrigen, Convert.ToString(fila["OrigenContacto"]));
            Seleccionar(ddlServicioPrincipal, Convert.ToString(fila["ServicioPrincipalId"]));
            SeleccionarMultiples(lstServiciosAdicionales, Convert.ToString(fila["ServiciosAdicionales"]));
            txtValorEstimado.Text = Convert.ToDecimal(fila["ValorEstimado"]).ToString("0.##", CultureInfo.InvariantCulture);
            Seleccionar(ddlMoneda, Convert.ToString(fila["Moneda"]));
            txtProbabilidad.Text = Convert.ToDecimal(fila["ProbabilidadCierre"]).ToString("0.##", CultureInfo.InvariantCulture);
            Seleccionar(ddlEtapa, Convert.ToString(fila["Etapa"]));
            ddlEtapa.Enabled = false;
            if (fila["FechaEstimadaCierre"] != DBNull.Value) txtFechaCierre.Text = Convert.ToDateTime(fila["FechaEstimadaCierre"]).ToString("yyyy-MM-dd");
            Seleccionar(ddlPrioridad, Convert.ToString(fila["Prioridad"]));
            txtDescripcion.Text = Convert.ToString(fila["DescripcionNecesidad"]);
            btnEliminar.Visible = true;
            btnAvanzar.Visible = Array.IndexOf(Etapas, Convert.ToString(fila["Etapa"])) < Etapas.Length - 1;
            btnAvanzar.Text = "Avanzar a " + NombreSiguienteEtapa(Convert.ToString(fila["Etapa"]));
            CargarActividades(id);
        }

        private void CargarActividades(int oportunidadId)
        {
            DataTable actividades = Consultar(@"SELECT TOP 6 a.FechaActividad,a.TipoActividad,a.Nota,u.usu_nombre
                FROM ComercialOportunidadActividad a LEFT JOIN Usuario u ON u.usu_secuencial=a.ResponsableUsuarioId
                WHERE a.OportunidadId=@id ORDER BY a.FechaActividad DESC", new SqlParameter("@id", oportunidadId));
            if (actividades.Rows.Count == 0) { litActividades.Text = ""; return; }
            StringBuilder html = new StringBuilder("<ul class='op-activity-list'><li><strong>Últimas actividades</strong></li>");
            foreach (DataRow fila in actividades.Rows)
            {
                html.Append("<li><strong>").Append(Encode(Convert.ToString(fila["TipoActividad"]))).Append("</strong> · ")
                    .Append(Convert.ToDateTime(fila["FechaActividad"]).ToString("dd/MM/yyyy HH:mm"))
                    .Append(" · ").Append(Encode(Convert.ToString(fila["usu_nombre"]))).Append("<br/>")
                    .Append(Encode(Convert.ToString(fila["Nota"]))).Append("</li>");
            }
            litActividades.Text = html.Append("</ul>").ToString();
        }

        protected void btnGuardar_Click(object sender, EventArgs e)
        {
            int clienteId, servicioId;
            if (!int.TryParse(hdnClienteId.Value, out clienteId) && !int.TryParse(ddlCliente.SelectedValue, out clienteId) || !int.TryParse(ddlServicioPrincipal.SelectedValue, out servicioId))
            {
                MostrarMensaje("Seleccione un cliente y el servicio principal.", true);
                return;
            }
            decimal valor = Numero(txtValorEstimado.Text);
            decimal probabilidad = Numero(txtProbabilidad.Text);
            if (valor < 0 || probabilidad < 0 || probabilidad > 100)
            {
                MostrarMensaje("Revise el valor estimado y la probabilidad (0 a 100).", true);
                return;
            }

            DateTime fechaCierre;
            DateTime? cierre = DateTime.TryParse(txtFechaCierre.Text, out fechaCierre) ? (DateTime?)fechaCierre : null;
            string adicionales = string.Join(",", lstServiciosAdicionales.Items.Cast<ListItem>().Where(a => a.Selected && a.Value != ddlServicioPrincipal.SelectedValue).Select(a => a.Value));
            int oportunidadId = OportunidadActual;

            using (SqlConnection conexion = new SqlConnection(connectionString))
            {
                conexion.Open();
                SqlTransaction transaccion = conexion.BeginTransaction();
                try
                {
                    if (oportunidadId == 0)
                    {
                        SqlCommand insertar = CrearComando(conexion, transaccion, @"INSERT INTO ComercialOportunidad
                            (ClienteId,ResponsableUsuarioId,OrigenContacto,ServicioPrincipalId,ServiciosAdicionales,DescripcionNecesidad,ValorEstimado,Moneda,ProbabilidadCierre,Etapa,FechaEstimadaCierre,Prioridad)
                            VALUES (@cliente,@usuario,@origen,@servicio,@adicionales,@descripcion,@valor,@moneda,@probabilidad,@etapa,@cierre,@prioridad); SELECT CAST(SCOPE_IDENTITY() AS INT);");
                        AgregarParametrosOportunidad(insertar, clienteId, servicioId, adicionales, valor, probabilidad, cierre);
                        oportunidadId = Convert.ToInt32(insertar.ExecuteScalar());
                        InsertarHistorial(conexion, transaccion, oportunidadId, null, ddlEtapa.SelectedValue);
                    }
                    else
                    {
                        SqlCommand actualizar = CrearComando(conexion, transaccion, @"UPDATE ComercialOportunidad SET ClienteId=@cliente,OrigenContacto=@origen,ServicioPrincipalId=@servicio,
                            ServiciosAdicionales=@adicionales,DescripcionNecesidad=@descripcion,ValorEstimado=@valor,Moneda=@moneda,ProbabilidadCierre=@probabilidad,
                            FechaEstimadaCierre=@cierre,Prioridad=@prioridad,FechaActualizacion=GETDATE() WHERE Id=@id AND Estado='ACTIVA'");
                        AgregarParametrosOportunidad(actualizar, clienteId, servicioId, adicionales, valor, probabilidad, cierre);
                        actualizar.Parameters.AddWithValue("@id", oportunidadId);
                        actualizar.ExecuteNonQuery();
                    }
                    GuardarActividadSiCorresponde(conexion, transaccion, oportunidadId);
                    transaccion.Commit();
                    Response.Redirect("Oportunidades.aspx?vista=crear&id=" + oportunidadId, false);
                    Context.ApplicationInstance.CompleteRequest();
                }
                catch (Exception ex)
                {
                    transaccion.Rollback();
                    MostrarMensaje("No fue posible guardar la oportunidad: " + ex.Message, true);
                }
            }
        }

        private void AgregarParametrosOportunidad(SqlCommand comando, int clienteId, int servicioId, string adicionales, decimal valor, decimal probabilidad, DateTime? cierre)
        {
            comando.Parameters.AddWithValue("@cliente", clienteId);
            comando.Parameters.AddWithValue("@usuario", UsuarioActual);
            comando.Parameters.AddWithValue("@origen", ddlOrigen.SelectedValue);
            comando.Parameters.AddWithValue("@servicio", servicioId);
            comando.Parameters.AddWithValue("@adicionales", (object)adicionales ?? DBNull.Value);
            comando.Parameters.AddWithValue("@descripcion", (object)txtDescripcion.Text.Trim() ?? DBNull.Value);
            comando.Parameters.AddWithValue("@valor", valor);
            comando.Parameters.AddWithValue("@moneda", ddlMoneda.SelectedValue);
            comando.Parameters.AddWithValue("@probabilidad", probabilidad);
            comando.Parameters.AddWithValue("@etapa", ddlEtapa.SelectedValue);
            comando.Parameters.AddWithValue("@cierre", cierre.HasValue ? (object)cierre.Value.Date : DBNull.Value);
            comando.Parameters.AddWithValue("@prioridad", ddlPrioridad.SelectedValue);
        }

        private void GuardarActividadSiCorresponde(SqlConnection conexion, SqlTransaction transaccion, int oportunidadId)
        {
            if (string.IsNullOrWhiteSpace(ddlTipoActividad.SelectedValue)) return;
            DateTime fecha;
            if (!DateTime.TryParse(txtFechaActividad.Text + " " + txtHoraActividad.Text, out fecha))
                throw new InvalidOperationException("Ingrese una fecha y hora válidas para la actividad.");
            int responsable;
            if (!int.TryParse(ddlResponsableActividad.SelectedValue, out responsable)) responsable = UsuarioActual;
            SqlCommand actividad = CrearComando(conexion, transaccion, "INSERT INTO ComercialOportunidadActividad (OportunidadId,FechaActividad,TipoActividad,ResponsableUsuarioId,Nota) VALUES (@id,@fecha,@tipo,@responsable,@nota)");
            actividad.Parameters.AddWithValue("@id", oportunidadId);
            actividad.Parameters.AddWithValue("@fecha", fecha);
            actividad.Parameters.AddWithValue("@tipo", ddlTipoActividad.SelectedValue);
            actividad.Parameters.AddWithValue("@responsable", responsable);
            actividad.Parameters.AddWithValue("@nota", (object)txtNotaActividad.Text.Trim() ?? DBNull.Value);
            actividad.ExecuteNonQuery();
        }

        protected void btnAvanzar_Click(object sender, EventArgs e)
        {
            if (OportunidadActual <= 0) return;
            string etapaActual = ddlEtapa.SelectedValue;
            int indice = Array.IndexOf(Etapas, etapaActual);
            if (indice < 0 || indice >= Etapas.Length - 1) return;
            string siguiente = Etapas[indice + 1];
            using (SqlConnection conexion = new SqlConnection(connectionString))
            {
                conexion.Open();
                SqlTransaction transaccion = conexion.BeginTransaction();
                try
                {
                    SqlCommand actualizar = CrearComando(conexion, transaccion, "UPDATE ComercialOportunidad SET Etapa=@destino, FechaActualizacion=GETDATE() WHERE Id=@id AND Estado='ACTIVA'");
                    actualizar.Parameters.AddWithValue("@destino", siguiente);
                    actualizar.Parameters.AddWithValue("@id", OportunidadActual);
                    actualizar.ExecuteNonQuery();
                    InsertarHistorial(conexion, transaccion, OportunidadActual, etapaActual, siguiente);
                    transaccion.Commit();
                    Response.Redirect("Oportunidades.aspx?vista=crear&id=" + OportunidadActual, false);
                    Context.ApplicationInstance.CompleteRequest();
                }
                catch (Exception ex)
                {
                    transaccion.Rollback();
                    MostrarMensaje("No fue posible avanzar la oportunidad: " + ex.Message, true);
                }
            }
        }

        protected void btnEliminar_Click(object sender, EventArgs e)
        {
            if (OportunidadActual <= 0) return;
            using (SqlConnection conexion = new SqlConnection(connectionString))
            {
                conexion.Open();
                SqlTransaction transaccion = conexion.BeginTransaction();
                try
                {
                    foreach (string tabla in new[] { "ComercialOportunidadActividad", "ComercialOportunidadEtapaHistorial", "ComercialOportunidad" })
                    {
                        SqlCommand eliminar = CrearComando(conexion, transaccion, "DELETE FROM " + tabla + " WHERE " + (tabla == "ComercialOportunidad" ? "Id" : "OportunidadId") + "=@id");
                        eliminar.Parameters.AddWithValue("@id", OportunidadActual);
                        eliminar.ExecuteNonQuery();
                    }
                    transaccion.Commit();
                    Response.Redirect("Oportunidades.aspx", false);
                    Context.ApplicationInstance.CompleteRequest();
                }
                catch (Exception ex)
                {
                    transaccion.Rollback();
                    MostrarMensaje("No fue posible eliminar la oportunidad: " + ex.Message, true);
                }
            }
        }

        private void InsertarHistorial(SqlConnection conexion, SqlTransaction transaccion, int oportunidadId, string origen, string destino)
        {
            SqlCommand historial = CrearComando(conexion, transaccion, "INSERT INTO ComercialOportunidadEtapaHistorial (OportunidadId,EtapaOrigen,EtapaDestino,UsuarioId) VALUES (@id,@origen,@destino,@usuario)");
            historial.Parameters.AddWithValue("@id", oportunidadId);
            historial.Parameters.AddWithValue("@origen", string.IsNullOrWhiteSpace(origen) ? (object)DBNull.Value : origen);
            historial.Parameters.AddWithValue("@destino", destino);
            historial.Parameters.AddWithValue("@usuario", UsuarioActual);
            historial.ExecuteNonQuery();
        }

        private static SqlCommand CrearComando(SqlConnection conexion, SqlTransaction transaccion, string texto)
        {
            SqlCommand comando = new SqlCommand(texto, conexion, transaccion);
            return comando;
        }

        private void CargarTablero()
        {
            string filtro = (txtFiltro.Text ?? "").Trim();
            string origen = ddlFiltroOrigen.SelectedValue;
            DataTable oportunidades = Consultar(@"SELECT o.Id,o.Etapa,o.ValorEstimado,o.Moneda,o.ProbabilidadCierre,o.Prioridad,o.FechaEstimadaCierre,o.OrigenContacto,
                    c.nombreRazonSocial,s.descripcion AS Servicio,u.usu_nombre
                FROM ComercialOportunidad o
                LEFT JOIN CLIENTES c ON c.codCliente=o.ClienteId
                LEFT JOIN GTSERVICIOS s ON s.idServicio=o.ServicioPrincipalId
                LEFT JOIN Usuario u ON u.usu_secuencial=o.ResponsableUsuarioId
                WHERE o.Estado='ACTIVA' AND (@origen='' OR o.OrigenContacto=@origen)
                  AND (@filtro='' OR c.nombreRazonSocial LIKE @like OR s.descripcion LIKE @like OR u.usu_nombre LIKE @like)
                ORDER BY o.FechaActualizacion DESC", new SqlParameter("@origen", origen), new SqlParameter("@filtro", filtro), new SqlParameter("@like", "%" + filtro + "%"));
            RenderizarMetricas(oportunidades);
            RenderizarTablero(oportunidades);
            RenderizarForecast(oportunidades);
            RenderizarOrigenes(oportunidades);
            RenderizarConversion();
        }

        private void RenderizarMetricas(DataTable datos)
        {
            decimal total = datos.AsEnumerable().Sum(a => a.Field<decimal>("ValorEstimado"));
            decimal ponderado = datos.AsEnumerable().Sum(a => a.Field<decimal>("ValorEstimado") * a.Field<decimal>("ProbabilidadCierre") / 100m);
            int ganadas = datos.AsEnumerable().Count(a => Convert.ToString(a["Etapa"]) == "GANADA");
            litMetricas.Text = Metrica("Oportunidades activas", datos.Rows.Count.ToString()) + Metrica("Valor estimado", "$ " + total.ToString("N2")) + Metrica("Forecast ponderado", "$ " + ponderado.ToString("N2")) + Metrica("Ganadas", ganadas.ToString());
        }

        private static string Metrica(string titulo, string valor) { return "<div class='op-metric'><small>" + Encode(titulo) + "</small><strong>" + Encode(valor) + "</strong></div>"; }

        private void RenderizarTablero(DataTable datos)
        {
            StringBuilder html = new StringBuilder();
            for (int i = 0; i < Etapas.Length; i++)
            {
                string etapa = Etapas[i];
                List<DataRow> filas = datos.AsEnumerable().Where(a => Convert.ToString(a["Etapa"]) == etapa).ToList();
                decimal valor = filas.Sum(a => a.Field<decimal>("ValorEstimado"));
                html.Append("<section class='op-stage' style='--stage:").Append(ColoresEtapa[i]).Append("'><div class='op-stage-head'><strong>").Append(NombresEtapa[i]).Append("</strong><span>").Append(filas.Count).Append("</span><small>$ ").Append(valor.ToString("N2")).Append("</small></div>");
                if (filas.Count == 0) html.Append("<div class='op-empty'>Sin oportunidades</div>");
                foreach (DataRow fila in filas)
                {
                    string fecha = fila["FechaEstimadaCierre"] == DBNull.Value ? "Sin fecha" : Convert.ToDateTime(fila["FechaEstimadaCierre"]).ToString("dd/MM/yyyy");
                    html.Append("<a class='op-card' style='--stage:").Append(ColoresEtapa[i]).Append("' href='Oportunidades.aspx?vista=crear&amp;id=").Append(fila["Id"]).Append("'><h4>")
                        .Append(Encode(Convert.ToString(fila["nombreRazonSocial"]))).Append("</h4><p>").Append(Encode(Convert.ToString(fila["Servicio"]))).Append("</p><div class='op-card-value'>")
                        .Append(Encode(Convert.ToString(fila["Moneda"]))).Append(" ").Append(Convert.ToDecimal(fila["ValorEstimado"]).ToString("N2")).Append("</div><div class='op-card-meta'><span class='op-priority ")
                        .Append(Encode(Convert.ToString(fila["Prioridad"]))).Append("'>").Append(Encode(Convert.ToString(fila["Prioridad"]))).Append("</span><span>").Append(fecha).Append("</span></div></a>");
                }
                html.Append("</section>");
            }
            litTablero.Text = html.ToString();
        }

        private void RenderizarForecast(DataTable datos)
        {
            int maximo = Math.Max(1, datos.Rows.Count);
            StringBuilder html = new StringBuilder();
            for (int i = 0; i < Etapas.Length; i++)
            {
                List<DataRow> filas = datos.AsEnumerable().Where(a => Convert.ToString(a["Etapa"]) == Etapas[i]).ToList();
                decimal valor = filas.Sum(a => a.Field<decimal>("ValorEstimado"));
                int ancho = Math.Max(14, filas.Count * 100 / maximo);
                html.Append("<div class='op-funnel-row'><div class='op-funnel-bar' style='width:").Append(ancho).Append("%;background:").Append(ColoresEtapa[i]).Append("'></div><span>").Append(NombresEtapa[i]).Append(" (").Append(filas.Count).Append(")</span><small>$ ").Append(valor.ToString("N2")).Append("</small></div>");
            }
            litForecast.Text = html.ToString();
        }

        private void RenderizarOrigenes(DataTable datos)
        {
            string[] colores = { "#0e6687", "#16a34a", "#f59e0b", "#7c3aed", "#ef4444", "#64748b" };
            var grupos = datos.AsEnumerable().GroupBy(a => string.IsNullOrWhiteSpace(Convert.ToString(a["OrigenContacto"])) ? "Sin origen" : Convert.ToString(a["OrigenContacto"])).OrderByDescending(a => a.Count()).ToList();
            if (grupos.Count == 0) { litOrigenGrafico.Text = "<div class='op-empty'>Sin oportunidades registradas.</div>"; return; }
            int total = grupos.Sum(a => a.Count()); int acumulado = 0; List<string> cortes = new List<string>(); StringBuilder lista = new StringBuilder("<ul class='op-origin-list'>");
            for (int i = 0; i < grupos.Count; i++)
            {
                int inicio = acumulado * 100 / total; acumulado += grupos[i].Count(); int fin = acumulado * 100 / total;
                cortes.Add(colores[i % colores.Length] + " " + inicio + "% " + fin + "%");
                lista.Append("<li><span><i style='background:").Append(colores[i % colores.Length]).Append("'></i>").Append(Encode(grupos[i].Key)).Append("</span><strong>").Append(grupos[i].Count()).Append("</strong></li>");
            }
            lista.Append("</ul>");
            litOrigenGrafico.Text = "<div class='op-origin'><div class='op-donut' style='background:conic-gradient(" + string.Join(",", cortes) + ")'></div>" + lista + "</div>";
        }

        private void RenderizarConversion()
        {
            DataTable historial = Consultar("SELECT EtapaOrigen,EtapaDestino FROM ComercialOportunidadEtapaHistorial WHERE EtapaOrigen IS NOT NULL");
            StringBuilder html = new StringBuilder();
            for (int i = 0; i < Etapas.Length - 1; i++)
            {
                int intentos = historial.AsEnumerable().Count(a => Convert.ToString(a["EtapaOrigen"]) == Etapas[i]);
                int exitos = historial.AsEnumerable().Count(a => Convert.ToString(a["EtapaOrigen"]) == Etapas[i] && Convert.ToString(a["EtapaDestino"]) == Etapas[i + 1]);
                decimal porcentaje = intentos == 0 ? 0 : Math.Round(exitos * 100m / intentos, 0);
                html.Append("<div class='op-conv-row'><div class='op-conv-label'><span>").Append(NombresEtapa[i]).Append(" → ").Append(NombresEtapa[i + 1]).Append("</span><strong>").Append(porcentaje.ToString("0")).Append("%</strong></div><div class='op-progress'><b style='width:").Append(porcentaje.ToString(CultureInfo.InvariantCulture)).Append("%'></b></div></div>");
            }
            litConversion.Text = html.ToString();
        }

        private static decimal Numero(string texto)
        {
            decimal valor;
            if (decimal.TryParse(texto, NumberStyles.Any, CultureInfo.InvariantCulture, out valor)) return valor;
            if (decimal.TryParse(texto, NumberStyles.Any, new CultureInfo("es-EC"), out valor)) return valor;
            return 0m;
        }

        private static void Seleccionar(ListControl control, string valor)
        {
            if (control.Items.FindByValue(valor) != null) control.SelectedValue = valor;
        }

        private static void SeleccionarMultiples(ListBox control, string valores)
        {
            HashSet<string> ids = new HashSet<string>((valores ?? "").Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries));
            foreach (ListItem item in control.Items) item.Selected = ids.Contains(item.Value);
        }

        private static string NombreSiguienteEtapa(string etapa)
        {
            int indice = Array.IndexOf(Etapas, etapa);
            return indice >= 0 && indice < NombresEtapa.Length - 1 ? NombresEtapa[indice + 1] : "";
        }

        private void MostrarMensaje(string texto, bool esError)
        {
            lblMensaje.Text = Encode(texto);
            lblMensaje.CssClass = esError ? "op-message op-error" : "op-message";
            lblMensaje.Visible = true;
            pnlFormulario.Visible = true;
        }

        private static string Encode(string texto) { return HttpUtility.HtmlEncode(texto ?? ""); }
    }
}
