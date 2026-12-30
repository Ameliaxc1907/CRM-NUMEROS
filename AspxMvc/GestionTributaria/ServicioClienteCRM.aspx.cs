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
    public partial class ServicioClienteCRM : Page
    {
        private readonly string connectionString = ConfigurationManager.ConnectionStrings["DB_9AE444_facturacionAvConnectionString"].ConnectionString;
        private static readonly string[] Etapas = { "NUEVO", "EN_ATENCION", "REUNION", "RESUELTO" };
        private static readonly string[] NombresEtapa = { "Nuevo", "En Atencion", "Reunion / Gestion", "Resuelto / Cerrado" };
        private static readonly string[] ColoresEtapa = { "#0e7490", "#2563eb", "#ea580c", "#16a34a" };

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

        private int SeguimientoActual
        {
            get { return ViewState["SeguimientoActual"] == null ? 0 : Convert.ToInt32(ViewState["SeguimientoActual"]); }
            set { ViewState["SeguimientoActual"] = value; }
        }

        private int ClienteActual
        {
            get { return ViewState["ClienteActual"] == null ? 0 : Convert.ToInt32(ViewState["ClienteActual"]); }
            set { ViewState["ClienteActual"] = value; }
        }

        protected void Page_PreRender(object sender, EventArgs e)
        {
            int cliId;
            if (!int.TryParse(hdnClienteId.Value, out cliId) || cliId <= 0)
                cliId = ClienteActual;
            if (cliId > 0)
            {
                lnkCliente360.NavigateUrl = "~/GestionTributaria/Xperticia360.aspx?idCliente=" + cliId + "&seccion=gestiones";
                lnkCliente360.Visible = true;
            }
            else
            {
                lnkCliente360.Visible = false;
            }
        }

        protected void Page_Load(object sender, EventArgs e)
        {
            if (UsuarioActual <= 0)
            {
                Response.Redirect("~/PaginasUsuarios/IngresoSistema.aspx");
                return;
            }
            
            lblMensaje.Text = "";
            lblMensaje.Visible = false;

            pnlTablero.Visible = !VistaFormulario;

            if (!IsPostBack)
            {
                CargarServicios();
                CargarUsuarios();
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
            
            DataTable correos = Consultar("SELECT usu_nombre, usu_email FROM Usuario WHERE usu_estado = 'A' AND usu_email IS NOT NULL AND usu_email <> '' ORDER BY usu_nombre");
            ddlCrmCC.DataSource = correos;
            ddlCrmCC.DataTextField = "usu_email";
            ddlCrmCC.DataValueField = "usu_email";
            ddlCrmCC.DataBind();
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

            DataTable dt = Consultar("SELECT c.nombreRazonSocial, ISNULL(NULLIF(c.celular, ''), ISNULL((SELECT TOP 1 descripcion FROM GTTELEFONOSPARAM WHERE idCliente = c.codCliente AND estado = 'true' AND tipo = 'movil' ORDER BY sec DESC), (SELECT TOP 1 descripcion FROM GTTELEFONOSPARAM WHERE idCliente = c.codCliente AND estado = 'true' ORDER BY sec DESC))) AS celular, ISNULL(NULLIF(c.correo, ''), (SELECT TOP 1 descripcion FROM GTEMAILPARAM WHERE idCliente = c.codCliente AND estado = 'true' ORDER BY sec DESC)) AS correo FROM CLIENTES c WHERE c.codCliente=@id", new SqlParameter("@id", entrada.Value));
            if (dt.Rows.Count > 0)
            {
                txtClientePotencialNombre.Text = Convert.ToString(dt.Rows[0]["nombreRazonSocial"]);
                CargarContactosCliente(Convert.ToInt32(entrada.Value));
            }
        }

        
        
        private void CheckAndSaveNewContactos(int clienteId)
        {
            if (clienteId <= 0) return;
            string newTel = ddlClienteTelefonos.Text.Trim();
            if (!string.IsNullOrEmpty(newTel) && ddlClienteTelefonos.FindItemByText(newTel) == null)
            {
                // Verify it doesn't already exist in GTTELEFONOSPARAM for this client
                DataTable dt = Consultar("SELECT sec FROM GTTELEFONOSPARAM WHERE idCliente=@id AND descripcion=@desc", new SqlParameter("@id", clienteId), new SqlParameter("@desc", newTel));
                if (dt.Rows.Count == 0)
                {
                    
                    using (SqlConnection conn = new SqlConnection(connectionString))
                    {
                        conn.Open();
                        using (SqlCommand cmd = new SqlCommand("INSERT INTO GTTELEFONOSPARAM (idCliente, descripcion, tipo, estado) VALUES (@id, @desc, \'movil\', \'true\')", conn))
                        {
                            cmd.Parameters.AddWithValue("@id", clienteId);
                            cmd.Parameters.AddWithValue("@desc", newTel);
                            cmd.Parameters.AddWithValue("@usu", UsuarioActual);
                            if (cmd.ExecuteNonQuery() > 0) Cliente360ActividadService.Registrar(conn, null, clienteId, UsuarioActual, "Contacto del cliente agregado", "Datos de contacto registrados desde Servicio al Cliente.");
                        }
                    }

                }
            }
            
            string newMail = ddlClienteCorreos.Text.Trim();
            if (!string.IsNullOrEmpty(newMail) && ddlClienteCorreos.FindItemByText(newMail) == null)
            {
                DataTable dt = Consultar("SELECT sec FROM GTEMAILPARAM WHERE idCliente=@id AND descripcion=@desc", new SqlParameter("@id", clienteId), new SqlParameter("@desc", newMail));
                if (dt.Rows.Count == 0)
                {
                    
                    using (SqlConnection conn = new SqlConnection(connectionString))
                    {
                        conn.Open();
                        using (SqlCommand cmd = new SqlCommand("INSERT INTO GTEMAILPARAM (idCliente, descripcion, estado) VALUES (@id, @desc, \'true\')", conn))
                        {
                            cmd.Parameters.AddWithValue("@id", clienteId);
                            cmd.Parameters.AddWithValue("@desc", newMail);
                            cmd.Parameters.AddWithValue("@usu", UsuarioActual);
                            if (cmd.ExecuteNonQuery() > 0) Cliente360ActividadService.Registrar(conn, null, clienteId, UsuarioActual, "Contacto del cliente agregado", "Datos de contacto registrados desde Servicio al Cliente.");
                        }
                    }

                }
            }
        }

        private void CargarContactosCliente(int clienteId)
        {
            ddlClienteTelefonos.Items.Clear();
            ddlClienteCorreos.Items.Clear();

            // Teléfonos
            DataTable dtTel = Consultar("SELECT descripcion FROM GTTELEFONOSPARAM WHERE idCliente = @id AND estado = 'true' ORDER BY tipo DESC, sec DESC", new SqlParameter("@id", clienteId));
            foreach(DataRow row in dtTel.Rows)
            {
                string tel = Convert.ToString(row["descripcion"]).Trim();
                if(!string.IsNullOrEmpty(tel))
                {
                    string[] parts = tel.Split(new char[] { '/', '-', ',', ';' }, StringSplitOptions.RemoveEmptyEntries);
                    foreach(string p in parts)
                    {
                        string cleanP = p.Trim();
                        if(cleanP.Length > 0 && ddlClienteTelefonos.Items.FindItemByValue(cleanP) == null)
                            ddlClienteTelefonos.Items.Add(new Telerik.Web.UI.RadComboBoxItem(cleanP, cleanP));
                    }
                }
            }

            // Correos
            DataTable dtMail = Consultar("SELECT descripcion FROM GTEMAILPARAM WHERE idCliente = @id AND estado = 'true' ORDER BY sec DESC", new SqlParameter("@id", clienteId));
            foreach(DataRow row in dtMail.Rows)
            {
                string mail = Convert.ToString(row["descripcion"]).Trim();
                if(!string.IsNullOrEmpty(mail))
                {
                    string[] parts = mail.Split(new char[] { '/', ',', ';' }, StringSplitOptions.RemoveEmptyEntries);
                    foreach(string p in parts)
                    {
                        string cleanP = p.Trim();
                        if(cleanP.Length > 0 && ddlClienteCorreos.Items.FindItemByValue(cleanP) == null)
                            ddlClienteCorreos.Items.Add(new Telerik.Web.UI.RadComboBoxItem(cleanP, cleanP));
                    }
                }
            }

            // Datos tabla CLIENTES (por si no hay params)
            DataTable dtCli = Consultar("SELECT celular, correo FROM CLIENTES WHERE codCliente=@id", new SqlParameter("@id", clienteId));
            if(dtCli.Rows.Count > 0) 
            {
                string cel = Convert.ToString(dtCli.Rows[0]["celular"]).Trim();
                if(!string.IsNullOrEmpty(cel) && ddlClienteTelefonos.Items.FindItemByValue(cel) == null)
                    ddlClienteTelefonos.Items.Insert(0, new Telerik.Web.UI.RadComboBoxItem(cel, cel));
                    
                string cor = Convert.ToString(dtCli.Rows[0]["correo"]).Trim();
                if(!string.IsNullOrEmpty(cor) && ddlClienteCorreos.Items.FindItemByValue(cor) == null)
                    ddlClienteCorreos.Items.Insert(0, new Telerik.Web.UI.RadComboBoxItem(cor, cor));
            }

            if(ddlClienteTelefonos.Items.Count == 0) ddlClienteTelefonos.Items.Add(new Telerik.Web.UI.RadComboBoxItem("No registra teléfono", ""));
            if(ddlClienteCorreos.Items.Count == 0) ddlClienteCorreos.Items.Add(new Telerik.Web.UI.RadComboBoxItem("No registra correo", ""));
        }

        private void CargarOrigenesFiltro()
        {
            string seleccionado = ddlFiltroOrigen.SelectedValue;
            ddlFiltroOrigen.Items.Clear();
            ddlFiltroOrigen.Items.Add(new ListItem("Todos los orí­genes", ""));
            DataTable origenes = Consultar("SELECT DISTINCT OrigenContacto FROM ServicioClienteSeguimiento WHERE Estado='ACTIVA' ORDER BY OrigenContacto");
            foreach (DataRow fila in origenes.Rows)
                ddlFiltroOrigen.Items.Add(new ListItem(Convert.ToString(fila[0]), Convert.ToString(fila[0])));
            Seleccionar(ddlFiltroOrigen, seleccionado);
        }

        private void PrepararNuevaOportunidad()
        {
            pnlInteracciones.Visible = false;
            SeguimientoActual = 0;
            ClienteActual = 0;
            litTituloFormulario.Text = "Nuevo registro CRM";
            lblFechaCreacion.Text = DateTime.Now.ToString("dd/MM/yyyy HH:mm");
            lblResponsable.Text = ObtenerNombreUsuario(UsuarioActual);
            txtFechaActividad.Text = DateTime.Today.ToString("yyyy-MM-dd");
            txtHoraActividad.Text = DateTime.Now.ToString("HH:mm");
            hdnClienteId.Value = "";
            lblClienteSeleccionado.Text = "";
            acbCliente.Entries.Clear();
            txtClientePotencialNombre.Text = "";
            ddlClienteCorreos.Text = "";
            ddlClienteTelefonos.Text = "";
            ddlEtapa.SelectedValue = Etapas[0];
            ddlEtapa.Enabled = false;
            LimpiarDetalleEtapas();
            ConfigurarEtapa(Etapas[0], false, false);
            btnEliminar.Visible = false;
            litActividades.Text = "";
            litCrmTimeline.Text = "";
        }

        private string ObtenerNombreUsuario(int usuarioId)
        {
            DataTable usuario = Consultar("SELECT usu_nombre FROM Usuario WHERE usu_secuencial=@id", new SqlParameter("@id", usuarioId));
            return usuario.Rows.Count == 0 ? "Usuario" : Convert.ToString(usuario.Rows[0][0]);
        }

        protected void btnNueva_Click(object sender, EventArgs e)
        {
            Response.Redirect("ServicioClienteCRM.aspx?vista=crear", false);
            Context.ApplicationInstance.CompleteRequest();
        }

        protected void btnCerrarFormulario_Click(object sender, EventArgs e)
        {
            Response.Redirect("ServicioClienteCRM.aspx", false);
            Context.ApplicationInstance.CompleteRequest();
        }

        protected void btnFiltrar_Click(object sender, EventArgs e)
        {
            CargarTablero();
        }

        private void CargarOportunidad(int id)
        {
            DataTable datos = Consultar(@"SELECT o.*, c.nombreRazonSocial AS NombreCliente,
                    ISNULL(NULLIF(c.correo, ''), (SELECT TOP 1 descripcion FROM GTEMAILPARAM WHERE idCliente = c.codCliente AND estado = 'true' ORDER BY sec DESC)) AS CorreoCliente, ISNULL(NULLIF(c.celular, ''), ISNULL((SELECT TOP 1 descripcion FROM GTTELEFONOSPARAM WHERE idCliente = c.codCliente AND estado = 'true' AND tipo = 'movil' ORDER BY sec DESC), (SELECT TOP 1 descripcion FROM GTTELEFONOSPARAM WHERE idCliente = c.codCliente AND estado = 'true' ORDER BY sec DESC))) AS TelefonoCliente,
                     CASE WHEN c.codCliente IS NOT NULL
                               AND NULLIF(LTRIM(RTRIM(c.nombreRazonSocial)),'') IS NOT NULL
                               AND NULLIF(LTRIM(RTRIM(c.numeroIdentificacion)),'') IS NOT NULL
                               AND NULLIF(LTRIM(RTRIM(c.tipoIdentificacion)),'') IS NOT NULL
                               AND NULLIF(LTRIM(RTRIM(c.celular)),'') IS NOT NULL
                               AND c.fechaIngreso IS NOT NULL AND NULLIF(LTRIM(RTRIM(c.canal)),'') IS NOT NULL
                               AND NULLIF(LTRIM(RTRIM(c.grupo)),'') IS NOT NULL AND ISNULL(c.idVendedor,0)>0
                               AND ISNULL(c.origen,0)>0 AND ISNULL(c.idEjecutivoCuenta,0)>0 AND ISNULL(c.regimen,0)>0
                               AND NULLIF(LTRIM(RTRIM(c.actividadEconomica)),'') IS NOT NULL
                               AND ((c.tipo_cliente='1' AND NULLIF(LTRIM(RTRIM(c.nombre1)),'') IS NOT NULL
                                     AND NULLIF(LTRIM(RTRIM(c.apellidoPaterno)),'') IS NOT NULL
                                     AND c.fechaNacimiento IS NOT NULL AND LEN(LTRIM(RTRIM(ISNULL(c.direccion,''))))>=10)
                                    OR (c.tipo_cliente='2')) THEN 1 ELSE 0 END AS ClienteCompleto,
                    u.usu_nombre, s.descripcion AS Servicio
                FROM ServicioClienteSeguimiento o
                LEFT JOIN CLIENTES c ON c.codCliente=o.ClienteId
                
                LEFT JOIN Usuario u ON u.usu_secuencial=o.ResponsableUsuarioId
                LEFT JOIN GTSERVICIOS s ON s.idServicio=o.ServicioPrincipalId
                WHERE o.Id=@id AND o.Estado='ACTIVA'", new SqlParameter("@id", id));
            if (datos.Rows.Count == 0) return;

            DataRow fila = datos.Rows[0];
            SeguimientoActual = id;
            ClienteActual = fila["ClienteId"] == DBNull.Value ? 0 : Convert.ToInt32(fila["ClienteId"]);
            pnlFormulario.Visible = true;
            litTituloFormulario.Text = "Editar registro CRM #" + id;
            lblFechaCreacion.Text = Convert.ToDateTime(fila["FechaCreacion"]).ToString("dd/MM/yyyy HH:mm");
            lblResponsable.Text = Convert.ToString(fila["usu_nombre"]);
            
            acbCliente.Entries.Clear();
            if (ClienteActual > 0)
            {
                acbCliente.Entries.Add(new Telerik.Web.UI.AutoCompleteBoxEntry(Convert.ToString(fila["NombreCliente"]), ClienteActual.ToString()));
                hdnClienteId.Value = ClienteActual.ToString();
                lblClienteSeleccionado.Text = "Cliente seleccionado: " + Convert.ToString(fila["NombreCliente"]);
            }
            
            txtClientePotencialNombre.Text = Convert.ToString(fila["NombreCliente"]);
            ddlClienteCorreos.Text = Convert.ToString(fila["CorreoCliente"]);
            ddlClienteTelefonos.Text = Convert.ToString(fila["TelefonoCliente"]);
            txtCrmDestinatario.Text = Convert.ToString(fila["CorreoCliente"]);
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
            pnlInteracciones.Visible = true;
                ddlEstadoTimeline.SelectedValue = Convert.ToString(fila["Etapa"]);
                btnEliminar.Visible = true;
            bool clienteCompleto = Convert.ToBoolean(fila["ClienteCompleto"]);
            CargarDetalleEtapas(id);
            ConfigurarEtapa(Convert.ToString(fila["Etapa"]), true, clienteCompleto);
            CargarActividades(id);
        }

                        private void ConfigurarEtapa(string etapa, bool guardada, bool clienteCompleto)
        {
            if (pnlDetalleNuevo == null)
            {
                pnlDetalleNuevo = (Panel)pnlFormulario.FindControl("pnlDetalleNuevo");
                pnlDetalleEnAtencion = (Panel)pnlFormulario.FindControl("pnlDetalleEnAtencion");
                pnlDetalleReunion = (Panel)pnlFormulario.FindControl("pnlDetalleReunion");
                pnlDetalleResuelto = (Panel)pnlFormulario.FindControl("pnlDetalleResuelto");
                pnlDetalleResueltoOculto = (Panel)pnlFormulario.FindControl("pnlDetalleResueltoOculto");
                btnAvanzar = (Button)pnlFormulario.FindControl("btnAvanzar");
                btnResolverCaso = (Button)pnlFormulario.FindControl("btnResolverCaso");
                btnCerrarCaso = (Button)pnlFormulario.FindControl("btnCerrarCaso");
            }

            int indice = Array.IndexOf(Etapas, etapa);
            if (pnlDetalleNuevo != null) pnlDetalleNuevo.Visible = false; // Oculto por peticion del usuario
            //if (pnlDetalleEnAtencion != null) pnlDetalleEnAtencion.Visible = indice >= 1;
            //if (pnlDetalleReunion != null) pnlDetalleReunion.Visible = indice >= 2;
            //if (pnlDetalleResuelto != null) pnlDetalleResuelto.Visible = indice >= 3;
            if (pnlDetalleResueltoOculto != null) pnlDetalleResueltoOculto.Visible = false;

            if (btnAvanzar != null)
            {
                btnAvanzar.Visible = false; // Oculto por peticion del usuario
                btnAvanzar.Text = btnAvanzar.Visible ? "Avanzar a " + NombreSiguienteEtapa(etapa) : "Avanzar";
            }
            if (btnResolverCaso != null) btnResolverCaso.Visible = false;
            if (btnCerrarCaso != null) btnCerrarCaso.Visible = false;
        }

        protected void btnResolverCaso_Click(object sender, EventArgs e)
        {
            if (SeguimientoActual <= 0 || ddlEtapa.SelectedValue != "PROPUESTA")
                return;
            string error;
            if (!ValidarDetalleEtapa("PROPUESTA", out error))
            {
                MostrarMensaje(error, true);
                return;
            }

            try
            {
                int clienteId;
                bool clienteCreado;
                using (SqlConnection conexion = new SqlConnection(connectionString))
                {
                    conexion.Open();
                    SqlTransaction transaccion = conexion.BeginTransaction();
                    try
                    {
                        GuardarDetalleEtapas(conexion, transaccion, SeguimientoActual);
                        CambiarEtapa(conexion, transaccion, "PROPUESTA", "COTIZACION");
                        clienteId = ObtenerOCrearClienteParaCotizacion(conexion, transaccion, out clienteCreado);
                        transaccion.Commit();
                    }
                    catch
                    {
                        transaccion.Rollback();
                        throw;
                    }
                }
                if (clienteCreado)
                    AspxMvc.Cliente360ActividadService.Registrar(clienteId, UsuarioActual, "Cliente creado", "Cliente provisional creado desde una oportunidad para generar una cotización.");
                Response.Redirect("GTVENTAS.aspx?modo=COTIZACION&idCli=" + clienteId + "&SeguimientoId=" + SeguimientoActual, false);
                Context.ApplicationInstance.CompleteRequest();
            }
            catch (Exception ex)
            {
                MostrarMensaje("No fue posible generar la cotización: " + ex.Message, true);
            }
        }

        protected void btnCerrarCaso_Click(object sender, EventArgs e)
        {
            if (SeguimientoActual <= 0)
                return;

            string etapa = ddlEtapa.SelectedValue;
            string error;
            if ((etapa == "PROPUESTA" || etapa == "COTIZACION") && !ValidarDetalleEtapa(etapa, out error))
            {
                MostrarMensaje(error, true);
                return;
            }

            try
            {
                using (SqlConnection conexion = new SqlConnection(connectionString))
                {
                    conexion.Open();
                    SqlTransaction transaccion = conexion.BeginTransaction();
                    try
                    {
                        GuardarDetalleEtapas(conexion, transaccion, SeguimientoActual);
                        if (etapa == "PROPUESTA" || etapa == "COTIZACION")
                            CambiarEtapa(conexion, transaccion, etapa, "GANADA");
                        else if (etapa != "GANADA")
                            throw new InvalidOperationException("La venta sólo puede generarse desde propuesta, cotización o ganada.");
                        transaccion.Commit();
                    }
                    catch
                    {
                        transaccion.Rollback();
                        throw;
                    }
                }
                RedirigirAVenta();
            }
            catch (Exception ex)
            {
                MostrarMensaje("No fue posible iniciar la venta: " + ex.Message, true);
            }
        }

        private void RedirigirAVenta()
        {
            DataTable datos = Consultar(@"
                SELECT o.ClienteId,o.Etapa,
                       (SELECT TOP 1 q.sec FROM GTCLIENTESSERVICIOS q
                         WHERE q.SeguimientoId=o.Id AND UPPER(LTRIM(RTRIM(ISNULL(q.estado,''))))='COTIZACION'
                         ORDER BY q.sec DESC) AS CotizacionId,
                       CASE WHEN c.codCliente IS NOT NULL
                                  AND NULLIF(LTRIM(RTRIM(c.nombreRazonSocial)),'') IS NOT NULL
                                  AND NULLIF(LTRIM(RTRIM(c.numeroIdentificacion)),'') IS NOT NULL
                                  AND NULLIF(LTRIM(RTRIM(c.tipoIdentificacion)),'') IS NOT NULL
                                  AND NULLIF(LTRIM(RTRIM(c.celular)),'') IS NOT NULL
                                  AND c.fechaIngreso IS NOT NULL AND NULLIF(LTRIM(RTRIM(c.canal)),'') IS NOT NULL
                                  AND NULLIF(LTRIM(RTRIM(c.grupo)),'') IS NOT NULL AND ISNULL(c.idVendedor,0)>0
                                  AND ISNULL(c.origen,0)>0 AND ISNULL(c.idEjecutivoCuenta,0)>0 AND ISNULL(c.regimen,0)>0
                                  AND NULLIF(LTRIM(RTRIM(c.actividadEconomica)),'') IS NOT NULL
                                  AND ((c.tipo_cliente='1' AND NULLIF(LTRIM(RTRIM(c.nombre1)),'') IS NOT NULL
                                        AND NULLIF(LTRIM(RTRIM(c.apellidoPaterno)),'') IS NOT NULL
                                        AND c.fechaNacimiento IS NOT NULL AND LEN(LTRIM(RTRIM(ISNULL(c.direccion,''))))>=10)
                                       OR (c.tipo_cliente='2')) THEN 1 ELSE 0 END AS ClienteCompleto
                FROM ServicioClienteSeguimiento o
                LEFT JOIN CLIENTES c ON c.codCliente=o.ClienteId
                WHERE o.Id=@id AND o.Estado='ACTIVA'", new SqlParameter("@id", SeguimientoActual));
            if (datos.Rows.Count == 0 || Convert.ToString(datos.Rows[0]["Etapa"]) != "GANADA")
                throw new InvalidOperationException("La oportunidad debe estar ganada antes de generar la venta.");

            int clienteId = datos.Rows[0]["ClienteId"] == DBNull.Value ? 0 : Convert.ToInt32(datos.Rows[0]["ClienteId"]);
            int cotizacionId = datos.Rows[0]["CotizacionId"] == DBNull.Value ? 0 : Convert.ToInt32(datos.Rows[0]["CotizacionId"]);
            if (!Convert.ToBoolean(datos.Rows[0]["ClienteCompleto"]))
            {
                string completar = "../Mantenimientos/Clientes.aspx?SeguimientoId=" + SeguimientoActual + "&destino=VENTA";
                if (clienteId > 0) completar += "&nhcl=" + clienteId;
                if (cotizacionId > 0) completar += "&cotizacionId=" + cotizacionId;
                Response.Redirect(completar, false);
                Context.ApplicationInstance.CompleteRequest();
                return;
            }

            string url = "GTVENTAS.aspx?modo=VENTA&idCli=" + clienteId + "&SeguimientoId=" + SeguimientoActual;
            if (cotizacionId > 0) url += "&cotizacionId=" + cotizacionId;
            Response.Redirect(url, false);
            Context.ApplicationInstance.CompleteRequest();
        }

        private int ObtenerOCrearClienteParaCotizacion(SqlConnection conexion, SqlTransaction transaccion, out bool clienteCreado)
        {
            clienteCreado = false;
            SqlCommand consultar = CrearComando(conexion, transaccion, "SELECT ISNULL(ClienteId,0) FROM ServicioClienteSeguimiento WITH (UPDLOCK,ROWLOCK) WHERE Id=@id AND Etapa='COTIZACION' AND Estado='ACTIVA'");
            consultar.Parameters.AddWithValue("@id", SeguimientoActual);
            object resultado = consultar.ExecuteScalar();
            if (resultado == null)
                throw new InvalidOperationException("La oportunidad ya no está disponible.");
            int clienteId = Convert.ToInt32(resultado);
            if (clienteId > 0)
                return clienteId;

            throw new InvalidOperationException("Cliente inválido"); } 

        private static void ActualizarClienteProvisional(SqlConnection conexion, SqlTransaction transaccion, int SeguimientoId, string nombre, string correo, string telefono)
        {
            SqlCommand actualizar = CrearComando(conexion, transaccion, @"UPDATE c
                SET c.nombreRazonSocial=UPPER(@nombre),c.correo=@correo,c.celular=@telefono
                FROM CLIENTES c
                INNER JOIN ServicioClienteSeguimiento o ON o.ClienteId=c.codCliente
                WHERE o.Id=@id
                  AND (NULLIF(LTRIM(RTRIM(c.numeroIdentificacion)),'') IS NULL OR ISNULL(c.tipo_cliente,'') NOT IN ('1','2'))");
            actualizar.Parameters.AddWithValue("@id", SeguimientoId);
            actualizar.Parameters.AddWithValue("@nombre", nombre);
            actualizar.Parameters.AddWithValue("@correo", correo);
            actualizar.Parameters.AddWithValue("@telefono", string.IsNullOrWhiteSpace(telefono) ? (object)DBNull.Value : telefono);
            actualizar.ExecuteNonQuery();
        }

        private static bool EsCorreoValido(string correo)
        {
            try { return new System.Net.Mail.MailAddress(correo).Address == correo; }
            catch { return false; }
        }

                private void LimpiarDetalleEtapas()
        {
            foreach (TextBox control in new[] { txtNuevoFecha, txtNuevoDetalle, txtCitaObjetivo, txtReunionFecha, txtReunionHora, txtReunionAcuerdos, txtReunionSiguientesPasos, txtReunionFecha2, txtPropuestaRespuesta, txtResueltoFecha, txtResueltoValor, txtCotizacionComentarios, txtGanadaFecha, txtGanadaFormaPago, txtGanadaInicio, txtGanadaMotivo, txtGanadaObservaciones })
                if(control != null) control.Text = "";
            if(ddlCitaModalidad != null) ddlCitaModalidad.SelectedIndex = 0;
            if(ddlPropuestaMetodo != null) ddlPropuestaMetodo.SelectedIndex = 0;
        }

        private void CargarDetalleEtapas(int SeguimientoId)
        {
            DataTable detalle = Consultar("SELECT * FROM ServicioClienteSeguimientoDetalle WHERE SeguimientoId=@id", new SqlParameter("@id", SeguimientoId));
            if (detalle.Rows.Count == 0) return;
            DataRow fila = detalle.Rows[0];
            
            if (txtNuevoFecha != null) txtNuevoFecha.Text = fila["NuevoFecha"] != DBNull.Value ? Convert.ToDateTime(fila["NuevoFecha"]).ToString("yyyy-MM-ddTHH:mm") : "";
            Seleccionar(ddlCitaModalidad, Convert.ToString(fila["CitaModalidad"]));
            if (txtNuevoDetalle != null) txtNuevoDetalle.Text = Convert.ToString(fila["NuevoDetalle"]);
            if (txtCitaObjetivo != null) txtCitaObjetivo.Text = Convert.ToString(fila["CitaObjetivo"]);
            
            if (txtReunionFecha != null) txtReunionFecha.Text = FechaParaControl(fila["ReunionFecha"], false);
            if (txtReunionHora != null) txtReunionHora.Text = Convert.ToString(fila["ReunionHora"]);
            if (txtReunionAcuerdos != null) txtReunionAcuerdos.Text = Convert.ToString(fila["ReunionAcuerdos"]);
            if (txtReunionSiguientesPasos != null) txtReunionSiguientesPasos.Text = Convert.ToString(fila["ReunionSiguientesPasos"]);
            
            if (txtReunionFecha2 != null) txtReunionFecha2.Text = FechaParaControl(fila["ReunionFecha2"], false);
            Seleccionar(ddlPropuestaMetodo, Convert.ToString(fila["PropuestaMetodo"]));
            if (txtPropuestaRespuesta != null) txtPropuestaRespuesta.Text = FechaParaControl(fila["PropuestaRespuesta"], false);
            
            if (txtResueltoFecha != null) txtResueltoFecha.Text = FechaParaControl(fila["ResueltoFecha"], false);
            if (txtResueltoValor != null) txtResueltoValor.Text = fila["ResueltoValor"] != DBNull.Value ? Convert.ToDecimal(fila["ResueltoValor"]).ToString("0.##", System.Globalization.CultureInfo.InvariantCulture) : "";
            if (txtCotizacionComentarios != null) txtCotizacionComentarios.Text = Convert.ToString(fila["CotizacionComentarios"]);
            
            if (txtGanadaFecha != null) txtGanadaFecha.Text = FechaParaControl(fila["GanadaFecha"], false);
            if (txtGanadaFormaPago != null) txtGanadaFormaPago.Text = Convert.ToString(fila["GanadaFormaPago"]);
            if (txtGanadaInicio != null) txtGanadaInicio.Text = FechaParaControl(fila["GanadaInicio"], false);
            if (txtGanadaMotivo != null) txtGanadaMotivo.Text = Convert.ToString(fila["GanadaMotivo"]);
            if (txtGanadaObservaciones != null) txtGanadaObservaciones.Text = Convert.ToString(fila["GanadaObservaciones"]);
        }

        private void GuardarDetalleEtapas(SqlConnection conexion, SqlTransaction transaccion, int SeguimientoId)
        {
            SqlCommand comando = CrearComando(conexion, transaccion, @"
                IF EXISTS (SELECT 1 FROM ServicioClienteSeguimientoDetalle WHERE SeguimientoId=@id)
                    UPDATE ServicioClienteSeguimientoDetalle SET
                        NuevoFecha=@NuevoFecha, CitaModalidad=@CitaModalidad, NuevoDetalle=@NuevoDetalle, CitaObjetivo=@CitaObjetivo,
                        ReunionFecha=@ReunionFecha, ReunionHora=@ReunionHora, ReunionAcuerdos=@ReunionAcuerdos, ReunionSiguientesPasos=@ReunionSiguientesPasos,
                        ReunionFecha2=@ReunionFecha2, PropuestaMetodo=@PropuestaMetodo, PropuestaRespuesta=@PropuestaRespuesta,
                        ResueltoFecha=@ResueltoFecha, ResueltoValor=@ResueltoValor, CotizacionComentarios=@CotizacionComentarios,
                        GanadaFecha=@GanadaFecha, GanadaFormaPago=@GanadaFormaPago, GanadaInicio=@GanadaInicio, GanadaMotivo=@GanadaMotivo, GanadaObservaciones=@GanadaObservaciones
                    WHERE SeguimientoId=@id;
                ELSE
                    INSERT INTO ServicioClienteSeguimientoDetalle (SeguimientoId, NuevoFecha, CitaModalidad, NuevoDetalle, CitaObjetivo, ReunionFecha, ReunionHora, ReunionAcuerdos, ReunionSiguientesPasos, ReunionFecha2, PropuestaMetodo, PropuestaRespuesta, ResueltoFecha, ResueltoValor, CotizacionComentarios, GanadaFecha, GanadaFormaPago, GanadaInicio, GanadaMotivo, GanadaObservaciones)
                    VALUES (@id, @NuevoFecha, @CitaModalidad, @NuevoDetalle, @CitaObjetivo, @ReunionFecha, @ReunionHora, @ReunionAcuerdos, @ReunionSiguientesPasos, @ReunionFecha2, @PropuestaMetodo, @PropuestaRespuesta, @ResueltoFecha, @ResueltoValor, @CotizacionComentarios, @GanadaFecha, @GanadaFormaPago, @GanadaInicio, @GanadaMotivo, @GanadaObservaciones);
            ");
            comando.Parameters.AddWithValue("@id", SeguimientoId);
            
            DateTime dtNuevoFecha;
            comando.Parameters.AddWithValue("@NuevoFecha", DateTime.TryParse(txtNuevoFecha.Text, out dtNuevoFecha) ? (object)dtNuevoFecha : DBNull.Value);
            comando.Parameters.AddWithValue("@CitaModalidad", ddlCitaModalidad.SelectedValue);
            comando.Parameters.AddWithValue("@NuevoDetalle", string.IsNullOrWhiteSpace(txtNuevoDetalle.Text) ? (object)DBNull.Value : txtNuevoDetalle.Text);
            comando.Parameters.AddWithValue("@CitaObjetivo", string.IsNullOrWhiteSpace(txtCitaObjetivo.Text) ? (object)DBNull.Value : txtCitaObjetivo.Text);
            
            DateTime dtReunionFecha;
            comando.Parameters.AddWithValue("@ReunionFecha", DateTime.TryParse(txtReunionFecha.Text, out dtReunionFecha) ? (object)dtReunionFecha.Date : DBNull.Value);
            comando.Parameters.AddWithValue("@ReunionHora", string.IsNullOrWhiteSpace(txtReunionHora.Text) ? (object)DBNull.Value : txtReunionHora.Text);
            comando.Parameters.AddWithValue("@ReunionAcuerdos", string.IsNullOrWhiteSpace(txtReunionAcuerdos.Text) ? (object)DBNull.Value : txtReunionAcuerdos.Text);
            comando.Parameters.AddWithValue("@ReunionSiguientesPasos", string.IsNullOrWhiteSpace(txtReunionSiguientesPasos.Text) ? (object)DBNull.Value : txtReunionSiguientesPasos.Text);
            
            DateTime dtReunionFecha2;
            comando.Parameters.AddWithValue("@ReunionFecha2", DateTime.TryParse(txtReunionFecha2.Text, out dtReunionFecha2) ? (object)dtReunionFecha2.Date : DBNull.Value);
            comando.Parameters.AddWithValue("@PropuestaMetodo", ddlPropuestaMetodo.SelectedValue);
            DateTime dtPropuestaRespuesta;
            comando.Parameters.AddWithValue("@PropuestaRespuesta", DateTime.TryParse(txtPropuestaRespuesta.Text, out dtPropuestaRespuesta) ? (object)dtPropuestaRespuesta.Date : DBNull.Value);
            
            DateTime dtResueltoFecha;
            comando.Parameters.AddWithValue("@ResueltoFecha", DateTime.TryParse(txtResueltoFecha.Text, out dtResueltoFecha) ? (object)dtResueltoFecha.Date : DBNull.Value);
            comando.Parameters.AddWithValue("@ResueltoValor", Numero(txtResueltoValor.Text) > 0 ? (object)Numero(txtResueltoValor.Text) : DBNull.Value);
            comando.Parameters.AddWithValue("@CotizacionComentarios", string.IsNullOrWhiteSpace(txtCotizacionComentarios.Text) ? (object)DBNull.Value : txtCotizacionComentarios.Text);
            
            DateTime dtGanadaFecha;
            comando.Parameters.AddWithValue("@GanadaFecha", DateTime.TryParse(txtGanadaFecha.Text, out dtGanadaFecha) ? (object)dtGanadaFecha.Date : DBNull.Value);
            comando.Parameters.AddWithValue("@GanadaFormaPago", string.IsNullOrWhiteSpace(txtGanadaFormaPago.Text) ? (object)DBNull.Value : txtGanadaFormaPago.Text);
            DateTime dtGanadaInicio;
            comando.Parameters.AddWithValue("@GanadaInicio", DateTime.TryParse(txtGanadaInicio.Text, out dtGanadaInicio) ? (object)dtGanadaInicio.Date : DBNull.Value);
            comando.Parameters.AddWithValue("@GanadaMotivo", string.IsNullOrWhiteSpace(txtGanadaMotivo.Text) ? (object)DBNull.Value : txtGanadaMotivo.Text);
            comando.Parameters.AddWithValue("@GanadaObservaciones", string.IsNullOrWhiteSpace(txtGanadaObservaciones.Text) ? (object)DBNull.Value : txtGanadaObservaciones.Text);
            
            comando.ExecuteNonQuery(); Cliente360ActividadService.RegistrarOportunidad(conexion, transaccion, SeguimientoId, UsuarioActual, "Detalle de oportunidad actualizado", true);
        }

        private void ValidarDetalleEtapa(string etapa)
        {
            if (etapa == "NUEVO" && (string.IsNullOrWhiteSpace(txtNuevoFecha.Text) || string.IsNullOrWhiteSpace(ddlCitaModalidad.SelectedValue)))
                throw new InvalidOperationException("Para continuar, ingrese la fecha y modalidad en el detalle de Nuevo.");
            
            if (etapa == "EN_ATENCION" && string.IsNullOrWhiteSpace(txtReunionAcuerdos.Text))
                throw new InvalidOperationException("Para continuar, ingrese los acuerdos de la reunin en el detalle.");
            
            if (etapa == "REUNION" && string.IsNullOrWhiteSpace(txtReunionFecha2.Text))
                throw new InvalidOperationException("Para continuar, ingrese la fecha enviada en el detalle.");
                
            if (etapa == "RESUELTO" && string.IsNullOrWhiteSpace(txtResueltoFecha.Text))
                throw new InvalidOperationException("Para marcar como resuelto, ingrese la fecha de resolucin.");
        }

        

        

        private bool ValidarDetalleEtapa(string etapa, out string error)
        {
            error = "";
            DateTime fecha;
            if (etapa == "CITA_AGENDADA" && (!DateTime.TryParse(txtNuevoFecha.Text, out fecha) || string.IsNullOrWhiteSpace(ddlCitaModalidad.SelectedValue) || string.IsNullOrWhiteSpace(txtCitaObjetivo.Text)))
                error = "Complete fecha y hora, modalidad y objetivo de la cita antes de avanzar.";
            else if (etapa == "PRIMERA_REUNION" && (!DateTime.TryParse(txtReunionFecha.Text, out fecha) || (txtReunionAcuerdos != null && string.IsNullOrWhiteSpace(txtReunionAcuerdos.Text)) || string.IsNullOrWhiteSpace(txtReunionAcuerdos.Text)))
                error = "Complete fecha, necesidades detectadas y próximos pasos de la primera reunión.";
            else if (etapa == "PROPUESTA" && (!DateTime.TryParse(txtReunionFecha2.Text, out fecha) || (txtCotizacionComentarios != null && string.IsNullOrWhiteSpace(txtCotizacionComentarios.Text)) || (txtResueltoValor != null && string.IsNullOrWhiteSpace(txtResueltoValor.Text))))
                error = "Complete fecha de enví­o, alcance y condiciones de la propuesta.";
            else if (etapa == "COTIZACION" && ddlPrioridad.SelectedValue != "ACEPTADA")
                error = "Marque la cotización como aceptada antes de cerrar la oportunidad como ganada.";
            return string.IsNullOrEmpty(error);
        }

        private static void AgregarParametro(SqlCommand comando, string nombre, object valor)
        {
            comando.Parameters.AddWithValue(nombre, valor ?? DBNull.Value);
        }

        private static object TextoDb(string texto)
        {
            string valor = (texto ?? "").Trim();
            return string.IsNullOrWhiteSpace(valor) ? (object)DBNull.Value : valor;
        }

        private static object FechaDb(string texto)
        {
            DateTime valor;
            return DateTime.TryParse(texto, out valor) ? (object)valor : DBNull.Value;
        }

        private static object DecimalDb(string texto)
        {
            if (string.IsNullOrWhiteSpace(texto)) return DBNull.Value;
            decimal valor = Numero(texto);
            return valor >= 0 ? (object)valor : DBNull.Value;
        }

        private static string FechaParaControl(object valor, bool incluirHora)
        {
            if (valor == null || valor == DBNull.Value) return "";
            return Convert.ToDateTime(valor).ToString(incluirHora ? "yyyy-MM-ddTHH:mm" : "yyyy-MM-dd");
        }

        private void GuardarActividadSiCorresponde(SqlConnection conexion, SqlTransaction transaccion, int SeguimientoId)
        {
            if (string.IsNullOrWhiteSpace(ddlTipoActividad.SelectedValue)) return;
            DateTime fecha;
            if (!DateTime.TryParse(txtFechaActividad.Text + " " + txtHoraActividad.Text, out fecha))
                throw new InvalidOperationException("Ingrese una fecha y hora válidas para la actividad.");
            int responsable;
            if (!int.TryParse(ddlResponsableActividad.SelectedValue, out responsable)) responsable = UsuarioActual;
            SqlCommand actividad = CrearComando(conexion, transaccion, "INSERT INTO ServicioClienteSeguimientoActividad (SeguimientoId,FechaActividad,TipoActividad,ResponsableUsuarioId,Nota) VALUES (@id,@fecha,@tipo,@responsable,@nota)");
            actividad.Parameters.AddWithValue("@id", SeguimientoId);
            actividad.Parameters.AddWithValue("@fecha", fecha);
            actividad.Parameters.AddWithValue("@tipo", ddlTipoActividad.SelectedValue);
            actividad.Parameters.AddWithValue("@responsable", responsable);
            actividad.Parameters.AddWithValue("@nota", (object)txtNotaActividad.Text.Trim() ?? DBNull.Value);
            actividad.ExecuteNonQuery(); Cliente360ActividadService.RegistrarOportunidad(conexion, transaccion, SeguimientoId, UsuarioActual, "Actividad de seguimiento programada", true);
        }

        protected void btnAvanzar_Click(object sender, EventArgs e)
        {
            if (SeguimientoActual <= 0) return;
            string etapaActual = ddlEtapa.SelectedValue;
            int indice = Array.IndexOf(Etapas, etapaActual);
            if (indice < 0 || indice >= 2) return;
            string error;
            if (!ValidarDetalleEtapa(etapaActual, out error))
            {
                MostrarMensaje(error, true);
                return;
            }
            string siguiente = Etapas[indice + 1];
            using (SqlConnection conexion = new SqlConnection(connectionString))
            {
                conexion.Open();
                SqlTransaction transaccion = conexion.BeginTransaction();
                try
                {
                    GuardarDetalleEtapas(conexion, transaccion, SeguimientoActual);
                    CambiarEtapa(conexion, transaccion, etapaActual, siguiente);
                    transaccion.Commit();
                    Response.Redirect("ServicioClienteCRM.aspx?vista=crear&id=" + SeguimientoActual, false);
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
            if (SeguimientoActual <= 0) return;
            using (SqlConnection conexion = new SqlConnection(connectionString))
            {
                conexion.Open();
                SqlTransaction transaccion = conexion.BeginTransaction();
                try
                {
                    foreach (string tabla in new[] { "ServicioClienteSeguimientoActividad", "ServicioClienteSeguimientoHistorial", "ServicioClienteSeguimiento" })
                    {
                        SqlCommand eliminar = CrearComando(conexion, transaccion, "DELETE FROM " + tabla + " WHERE " + (tabla == "ServicioClienteSeguimiento" ? "Id" : "SeguimientoId") + "=@id");
                        eliminar.Parameters.AddWithValue("@id", SeguimientoActual);
                        eliminar.ExecuteNonQuery();
                    }
                    Cliente360ActividadService.RegistrarOportunidad(conexion, transaccion, SeguimientoActual, UsuarioActual, "Oportunidad eliminada", true); transaccion.Commit();
                    Response.Redirect("ServicioClienteCRM.aspx", false);
                    Context.ApplicationInstance.CompleteRequest();
                }
                catch (Exception ex)
                {
                    transaccion.Rollback();
                    MostrarMensaje("No fue posible eliminar la oportunidad: " + ex.Message, true);
                }
            }
        }

        private void InsertarHistorial(SqlConnection conexion, SqlTransaction transaccion, int SeguimientoId, string origen, string destino)
        {
            SqlCommand historial = CrearComando(conexion, transaccion, "INSERT INTO ServicioClienteSeguimientoHistorial (SeguimientoId,EtapaOrigen,EtapaDestino,UsuarioId) VALUES (@id,@origen,@destino,@usuario)");
            historial.Parameters.AddWithValue("@id", SeguimientoId);
            historial.Parameters.AddWithValue("@origen", string.IsNullOrWhiteSpace(origen) ? (object)DBNull.Value : origen);
            historial.Parameters.AddWithValue("@destino", destino);
            historial.Parameters.AddWithValue("@usuario", UsuarioActual);
            historial.ExecuteNonQuery();
            Cliente360ActividadService.RegistrarOportunidad(conexion, transaccion, SeguimientoId, UsuarioActual,
                "Etapa de seguimiento: " + destino, true);
        }

        private static SqlCommand CrearComando(SqlConnection conexion, SqlTransaction transaccion, string texto)
        {
            SqlCommand comando = new SqlCommand(texto, conexion, transaccion);
            return comando;
        }

        
        protected void ddlEstadoTimeline_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (SeguimientoActual <= 0) return;
            string nuevoEstado = ddlEstadoTimeline.SelectedValue;
            
            try
            {
                using (SqlConnection conexion = new SqlConnection(connectionString))
                {
                    conexion.Open();
                    using (SqlTransaction transaccion = conexion.BeginTransaction())
                    {
                        SqlCommand cmd = CrearComando(conexion, transaccion, "UPDATE ServicioClienteSeguimiento SET Etapa = @etapa WHERE Id = @id");
                        cmd.Parameters.AddWithValue("@etapa", nuevoEstado);
                        cmd.Parameters.AddWithValue("@id", SeguimientoActual);
                        cmd.ExecuteNonQuery();
                        transaccion.Commit();
                    }
                }
                
                // Register in timeline
                string nombreEstado = ddlEstadoTimeline.SelectedItem.Text;
                CrmComunicaciones crm = new CrmComunicaciones();
                crm.RegistrarInteraccionPublica(SeguimientoActual, UsuarioActual, "ESTADO", "", "Cambio de Estado", "El estado general cambió a: " + nombreEstado, "COMPLETADO", esServicioCliente: true);
                
                // Also update the left panel ddlEtapa to match
                ddlEtapa.SelectedValue = nuevoEstado;
                CargarTimelineCrm(SeguimientoActual);
                
            if (!string.IsNullOrEmpty(hdnClienteId.Value))
            {
                int cliId = 0;
                if (int.TryParse(hdnClienteId.Value, out cliId))
                {
                    CheckAndSaveNewContactos(cliId);
                }
            }

            CargarTimelineCrm(SeguimientoActual);
                CargarTablero();
            }
            catch (Exception ex)
            {
                MostrarMensaje("Error al cambiar estado: " + ex.Message, true);
            }
        }

        private void CargarTablero()
        {
            string filtro = (txtFiltro.Text ?? "").Trim();
            string origen = ddlFiltroOrigen.SelectedValue;
            DataTable oportunidades = Consultar(@"SELECT o.Id,o.Etapa,o.ValorEstimado,o.Moneda,o.ProbabilidadCierre,o.Prioridad,o.FechaEstimadaCierre,o.FechaCreacion,o.OrigenContacto,
                    c.nombreRazonSocial AS NombreCliente, ISNULL(NULLIF(c.correo, ''), (SELECT TOP 1 descripcion FROM GTEMAILPARAM WHERE idCliente = c.codCliente AND estado = 'true' ORDER BY sec DESC)) AS Correo, ISNULL(NULLIF(c.celular, ''), ISNULL((SELECT TOP 1 descripcion FROM GTTELEFONOSPARAM WHERE idCliente = c.codCliente AND estado = 'true' AND tipo = 'movil' ORDER BY sec DESC), (SELECT TOP 1 descripcion FROM GTTELEFONOSPARAM WHERE idCliente = c.codCliente AND estado = 'true' ORDER BY sec DESC))) AS Telefono,s.descripcion AS Servicio,u.usu_nombre,
                    (SELECT TOP 1 TipoInteraccion + ' [' + ISNULL(EstadoEnvio, '') + ']' FROM ServicioClienteInteracciones WHERE IdSeguimiento = o.Id ORDER BY FechaRegistro DESC) AS UltimoTimeline
                FROM ServicioClienteSeguimiento o
                LEFT JOIN CLIENTES c ON c.codCliente=o.ClienteId
                
                LEFT JOIN GTSERVICIOS s ON s.idServicio=o.ServicioPrincipalId
                LEFT JOIN Usuario u ON u.usu_secuencial=o.ResponsableUsuarioId
                WHERE o.Estado='ACTIVA' AND (@origen='' OR o.OrigenContacto=@origen)
                  AND (@filtro='' OR c.nombreRazonSocial LIKE @like OR s.descripcion LIKE @like OR u.usu_nombre LIKE @like)
                ORDER BY o.FechaActualizacion DESC", new SqlParameter("@origen", origen), new SqlParameter("@filtro", filtro), new SqlParameter("@like", "%" + filtro + "%"));
            RenderizarMetricas(oportunidades);
            RenderizarNuevosRegistros(oportunidades);
            RenderizarTablero(oportunidades);
            RenderizarForecast(oportunidades);
            RenderizarOrigenes(oportunidades);
            RenderizarConversion();
        }

        private void RenderizarMetricas(DataTable datos)
        {
            int ganadas = datos.AsEnumerable().Count(a => Convert.ToString(a["Etapa"]) == "GANADA");
            int whatsapp = ContarOrigen(datos, "WhatsApp");
            int instagram = ContarOrigen(datos, "Instagram");
            int facebook = ContarOrigen(datos, "Facebook");
            int manuales = datos.AsEnumerable().Count(a => !new[] { "WhatsApp", "Instagram", "Facebook", "TikTok" }.Contains(Convert.ToString(a["OrigenContacto"]), StringComparer.OrdinalIgnoreCase));
            litMetricas.Text = Metrica("Nuevas oportunidades", datos.Rows.Count.ToString(), "new", "op-source-new")
                + Metrica("Desde WhatsApp", whatsapp.ToString(), "whatsapp", "op-source-whatsapp")
                + Metrica("Desde Instagram", instagram.ToString(), "instagram", "op-source-instagram")
                + Metrica("Desde Facebook", facebook.ToString(), "facebook", "op-source-facebook")
                + Metrica("Creadas manualmente", manuales.ToString(), "manual", "op-source-manual")
                + Metrica("Ganadas", ganadas.ToString(), "won", "op-source-won");
        }

        private static int ContarOrigen(DataTable datos, string origen) { return datos.AsEnumerable().Count(a => string.Equals(Convert.ToString(a["OrigenContacto"]), origen, StringComparison.OrdinalIgnoreCase)); }

        private static string Metrica(string titulo, string valor, string icono, string clase) { return "<div class='op-source-card " + clase + "'><span class='op-source-icon'>" + IconoMetrica(icono) + "</span><div class='op-source-copy'><strong>" + Encode(valor) + "</strong><small>" + Encode(titulo) + "</small></div><em class='op-source-period'>&Uacute;ltimas 24 horas</em><span class='op-source-link'>Ver todas &rsaquo;</span></div>"; }

        private static string IconoMetrica(string icono)
        {
            switch (icono)
            {
                case "whatsapp": return "<svg viewBox='0 0 24 24'><path d='M20 11.5a8 8 0 0 1-11.8 7L4 20l1.5-4.1A8 8 0 1 1 20 11.5Z'/><path d='M9 8.5c.3 2.2 2 4 4.2 4.5l1.2-1.2 1.5.7c-.2 1.2-1.2 1.8-2.2 1.5-3.4-1-5.4-3-6.3-6.1-.3-1 .4-2 1.5-2.2l.7 1.5Z'/></svg>";
                case "instagram": return "<svg viewBox='0 0 24 24'><rect x='4' y='4' width='16' height='16' rx='5'/><circle cx='12' cy='12' r='3.5'/><path d='M17.2 6.8h.01'/></svg>";
                case "facebook": return "<svg viewBox='0 0 24 24'><path d='M14 20v-8h3l.5-3H14V7.4c0-.9.3-1.4 1.5-1.4H18V3.3c-.5-.1-1.4-.3-2.5-.3-2.5 0-4.2 1.5-4.2 4.3V9H8v3h3.3v8'/></svg>";
                case "manual": return "<svg viewBox='0 0 24 24'><path d='M6.8 4.8 9.3 7l-1.5 2.2c1 2 2.5 3.5 4.6 4.5l2.1-1.5 2.3 2.5c-.6 1.7-2.3 2.4-3.8 1.8-4.1-1.6-6.8-4.2-8.3-8.2-.6-1.6.1-3 2.1-3.5Z'/></svg>";
                case "won": return "<svg viewBox='0 0 24 24'><path d='M7 4h10v5a5 5 0 0 1-10 0Z'/><path d='M7 6H4v1a4 4 0 0 0 4 4M17 6h3v1a4 4 0 0 1-4 4M12 14v4M8 21h8M9 18h6'/></svg>";
                default: return "<svg viewBox='0 0 24 24'><circle cx='9' cy='8' r='3'/><circle cx='17' cy='9' r='2'/><path d='M3.5 20a5.5 5.5 0 0 1 11 0M14 19a4 4 0 0 1 6 0'/></svg>";
            }
        }

        private void RenderizarNuevosRegistros(DataTable datos)
        {
            StringBuilder html = new StringBuilder("<div class='op-new-leads-head'><h3>Nuevas oportunidades recibidas</h3><span>Registros recientes</span></div><div class='op-new-table-wrap'><table class='op-new-table'><thead><tr><th>Fecha / hora</th><th>Prospecto</th><th>Origen</th><th>Servicio</th><th>Tel&#233;fono</th><th>Correo</th><th>Estado</th><th>&#218;ltima interacci&#243;n</th><th>Responsable</th><th>Acci&#243;n</th></tr></thead><tbody>");
            foreach (DataRow fila in datos.AsEnumerable().Take(6))
            {
                string fecha = fila["FechaCreacion"] == DBNull.Value ? "Sin fecha" : Convert.ToDateTime(fila["FechaCreacion"]).ToString("dd/MM/yyyy HH:mm");
                html.Append("<tr><td>").Append(fecha).Append("</td><td>").Append(Encode(Convert.ToString(fila["NombreCliente"]))).Append("</td><td><span class='op-source-tag'>")
                    .Append(Encode(string.IsNullOrWhiteSpace(Convert.ToString(fila["OrigenContacto"])) ? "Sin origen" : Convert.ToString(fila["OrigenContacto"]))).Append("</span></td><td>")
                    .Append(Encode(Convert.ToString(fila["Servicio"]))).Append("</td><td>").Append(Encode(Convert.ToString(fila["Telefono"]))).Append("</td><td>")
                    .Append(Encode(Convert.ToString(fila["Correo"]))).Append("</td><td><span class='op-stage-tag'>").Append(Encode(NombreEtapaActual(Convert.ToString(fila["Etapa"])))).Append("</span></td><td>")
                    .Append(Encode(Convert.ToString(fila["UltimoTimeline"]))).Append("</td><td>")
                    .Append(Encode(Convert.ToString(fila["usu_nombre"]))).Append("</td><td><a class='op-new-view' href='ServicioClienteCRM.aspx?vista=crear&amp;id=").Append(fila["Id"]).Append("'>Ver</a></td></tr>");
            }
            if (datos.Rows.Count == 0) html.Append("<tr><td colspan='10' class='op-empty'>No hay oportunidades para mostrar.</td></tr>");
            html.Append("</tbody></table></div>");
            litNuevosRegistros.Text = html.ToString();
        }

        private static string NombreEtapaActual(string etapa)
        {
            int indice = Array.IndexOf(Etapas, etapa);
            return indice >= 0 ? NombresEtapa[indice] : etapa;
        }

        private void RenderizarTablero(DataTable datos)
        {
            StringBuilder html = new StringBuilder();
            for (int i = 0; i < Etapas.Length; i++)
            {
                string etapa = Etapas[i];
                List<DataRow> filas = datos.AsEnumerable().Where(a => Convert.ToString(a["Etapa"]) == etapa).ToList();
                decimal valor = filas.Sum(a => a.Field<decimal>("ValorEstimado"));
                html.Append("<section class='op-stage' style='--stage:").Append(ColoresEtapa[i]).Append("'><div class='op-stage-head'><strong>").Append(NombresEtapa[i]).Append("</strong><span>").Append(filas.Count).Append("</span><small>$ ").Append(valor.ToString("N2")).Append("</small></div>");
                if (filas.Count == 0) html.Append("<div class='op-empty'>Sin registros</div>");
                foreach (DataRow fila in filas)
                {
                    string fecha = fila["FechaEstimadaCierre"] == DBNull.Value ? "Sin fecha" : Convert.ToDateTime(fila["FechaEstimadaCierre"]).ToString("dd/MM/yyyy");
                    html.Append("<a class='op-card' style='--stage:").Append(ColoresEtapa[i]).Append("' href='ServicioClienteCRM.aspx?vista=crear&amp;id=").Append(fila["Id"]).Append("'><h4>")
                        .Append(Encode(Convert.ToString(fila["NombreCliente"]))).Append("</h4><p>").Append(Encode(Convert.ToString(fila["Servicio"]))).Append("</p><div class='op-card-value'>")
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
            if (grupos.Count == 0) { litOrigenGrafico.Text = "<div class='op-empty'>Sin registros CRM.</div>"; return; }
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
            DataTable historial = Consultar("SELECT EtapaOrigen,EtapaDestino FROM ServicioClienteSeguimientoHistorial WHERE EtapaOrigen IS NOT NULL");
            StringBuilder html = new StringBuilder();
            for (int i = 0; i < Etapas.Length - 1; i++)
            {
                int intentos = historial.AsEnumerable().Count(a => Convert.ToString(a["EtapaOrigen"]) == Etapas[i]);
                int exitos = historial.AsEnumerable().Count(a => Convert.ToString(a["EtapaOrigen"]) == Etapas[i] && Convert.ToString(a["EtapaDestino"]) == Etapas[i + 1]);
                decimal porcentaje = intentos == 0 ? 0 : Math.Round(exitos * 100m / intentos, 0);
                html.Append("<div class='op-conv-row'><div class='op-conv-label'><span>").Append(NombresEtapa[i]).Append(" â†’ ").Append(NombresEtapa[i + 1]).Append("</span><strong>").Append(porcentaje.ToString("0")).Append("%</strong></div><div class='op-progress'><b style='width:").Append(porcentaje.ToString(CultureInfo.InvariantCulture)).Append("%'></b></div></div>");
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
            if (control != null && control.Items.FindByValue(valor) != null) control.SelectedValue = valor;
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
            protected void btnCrmGuardarNota_Click(object sender, EventArgs e)
        {
            if (SeguimientoActual <= 0) { ScriptManager.RegisterStartupScript(this, GetType(), "avisoNuevo", "alert('Debe crear el caso primero haciendo clic en el botn [Guardar Cambios] arriba a la derecha, antes de registrar interacciones.');", true); return; } if (string.IsNullOrWhiteSpace(txtCrmNota.Text)) return;
            CrmComunicaciones crm = new CrmComunicaciones();
            crm.RegistrarInteraccionPublica(SeguimientoActual, UsuarioActual, "NOTA", "", "Nota Interna", txtCrmNota.Text, "COMPLETADO", esServicioCliente: true);
            txtCrmNota.Text = "";
            
            if (!string.IsNullOrEmpty(hdnClienteId.Value))
            {
                int cliId = 0;
                if (int.TryParse(hdnClienteId.Value, out cliId))
                {
                    CheckAndSaveNewContactos(cliId);
                }
            }

            CargarTimelineCrm(SeguimientoActual);
        }

        protected void btnRegistrarWAEnviado_Click(object sender, EventArgs e)
        {
            if (SeguimientoActual <= 0) { ScriptManager.RegisterStartupScript(this, GetType(), "avisoNuevo", "alert('Debe crear el caso primero haciendo clic en el botn [Guardar Cambios] arriba a la derecha, antes de registrar interacciones.');", true); return; }
            
            string adjuntosSaved = "";
            if (fuCrmEnviadoWA.HasFile)
            {
                string fileName = Guid.NewGuid().ToString().Substring(0, 8) + "_" + System.IO.Path.GetFileName(fuCrmEnviadoWA.FileName).Replace("|", "_");
                int cliWaOut = AspxMvc.Clases.OneDriveStorageService.ResolverClientePorOportunidad(SeguimientoActual, true);
                adjuntosSaved = cliWaOut > 0
                    ? AspxMvc.Clases.OneDriveStorageService.SubirStreamCliente(cliWaOut, "COMUNICACIONES", fileName, fuCrmEnviadoWA.PostedFile.InputStream, fuCrmEnviadoWA.PostedFile.ContentLength)
                    : AspxMvc.Clases.OneDriveStorageService.SubirStreamSinCliente("COMUNICACIONES", "WHATSAPP", fileName, fuCrmEnviadoWA.PostedFile.InputStream, fuCrmEnviadoWA.PostedFile.ContentLength);
            }
            
            if (string.IsNullOrWhiteSpace(txtCrmMensajeWA.Text) && string.IsNullOrEmpty(adjuntosSaved)) return;

            CrmComunicaciones crm = new CrmComunicaciones();
            string msgLog = !string.IsNullOrEmpty(adjuntosSaved) ? $"{txtCrmMensajeWA.Text}\n[Adjunto enviado]" : txtCrmMensajeWA.Text;
            crm.RegistrarInteraccionPublica(SeguimientoActual, UsuarioActual, "WHATSAPP_OUT", ddlClienteTelefonos.Text, "WhatsApp Enviado", msgLog, "ENVIADO", adjuntosSaved, esServicioCliente: true);
            txtCrmMensajeWA.Text = "";
            
            if (!string.IsNullOrEmpty(hdnClienteId.Value))
            {
                int cliId = 0;
                if (int.TryParse(hdnClienteId.Value, out cliId))
                {
                    CheckAndSaveNewContactos(cliId);
                }
            }

            CargarTimelineCrm(SeguimientoActual);
        }

        protected void btnCrmGuardarRespuestaWA_Click(object sender, EventArgs e)
        {
            if (SeguimientoActual <= 0) { ScriptManager.RegisterStartupScript(this, GetType(), "avisoNuevo", "alert('Debe crear el caso primero haciendo clic en el botn [Guardar Cambios] arriba a la derecha, antes de registrar interacciones.');", true); return; }
            
            string adjuntosSaved = "";
            if (fuCrmRecibidoWA.HasFile)
            {
                string fileName = Guid.NewGuid().ToString().Substring(0, 8) + "_" + System.IO.Path.GetFileName(fuCrmRecibidoWA.FileName).Replace("|", "_");
                int cliWaIn = AspxMvc.Clases.OneDriveStorageService.ResolverClientePorOportunidad(SeguimientoActual, true);
                adjuntosSaved = cliWaIn > 0
                    ? AspxMvc.Clases.OneDriveStorageService.SubirStreamCliente(cliWaIn, "COMUNICACIONES", fileName, fuCrmRecibidoWA.PostedFile.InputStream, fuCrmRecibidoWA.PostedFile.ContentLength)
                    : AspxMvc.Clases.OneDriveStorageService.SubirStreamSinCliente("COMUNICACIONES", "WHATSAPP", fileName, fuCrmRecibidoWA.PostedFile.InputStream, fuCrmRecibidoWA.PostedFile.ContentLength);
            }
            
            if (string.IsNullOrWhiteSpace(txtCrmRespuestaWA.Text) && string.IsNullOrEmpty(adjuntosSaved)) return;

            CrmComunicaciones crm = new CrmComunicaciones();
            crm.RegistrarInteraccionPublica(SeguimientoActual, UsuarioActual, "WHATSAPP_IN", ddlClienteTelefonos.Text, "WhatsApp Recibido", txtCrmRespuestaWA.Text, "RECIBIDO", adjuntosSaved, esServicioCliente: true);
            txtCrmRespuestaWA.Text = "";
            
            if (!string.IsNullOrEmpty(hdnClienteId.Value))
            {
                int cliId = 0;
                if (int.TryParse(hdnClienteId.Value, out cliId))
                {
                    CheckAndSaveNewContactos(cliId);
                }
            }

            CargarTimelineCrm(SeguimientoActual);
        }

                protected void btnCrmGuardarActividad_Click(object sender, EventArgs e)
        {
            if (SeguimientoActual <= 0)
            {
                MostrarMensaje("Debe guardar la oportunidad primero antes de programar actividades.", true);
                return;
            }
            string tipo = ddlTipoActividad.SelectedValue;
            string fecha = txtFechaActividad.Text + " " + txtHoraActividad.Text;
            string responsable = ddlResponsableActividad.SelectedItem != null ? ddlResponsableActividad.SelectedItem.Text : "";
            string nota = txtNotaActividad.Text;
            
            if (string.IsNullOrEmpty(tipo))
            {
                MostrarMensaje("Por favor seleccione un Tipo de actividad.", true);
                return;
            }
            
            string msj = $"Programada para: {fecha}\nResponsable: {responsable}\nNota: {nota}";
            
            CrmComunicaciones crm = new CrmComunicaciones();
            crm.RegistrarInteraccionPublica(SeguimientoActual, UsuarioActual, "ACTIVIDAD", "", "Actividad: " + tipo, msj, "PENDIENTE", esServicioCliente: true);
            
            txtFechaActividad.Text = "";
            txtHoraActividad.Text = "";
            ddlTipoActividad.SelectedIndex = 0;
            txtNotaActividad.Text = "";
            
            if (!string.IsNullOrEmpty(hdnClienteId.Value))
            {
                int cliId = 0;
                if (int.TryParse(hdnClienteId.Value, out cliId))
                {
                    CheckAndSaveNewContactos(cliId);
                }
            }

            CargarTimelineCrm(SeguimientoActual);
        }
protected void btnCrmGuardarLlamada_Click(object sender, EventArgs e)
        {
            if (SeguimientoActual <= 0) { ScriptManager.RegisterStartupScript(this, GetType(), "avisoNuevo", "alert('Debe crear el caso primero haciendo clic en el botn [Guardar Cambios] arriba a la derecha, antes de registrar interacciones.');", true); return; }
            string indic = ddlCrmIndicadorLlamada.SelectedValue;
            string obs = txtCrmLlamadaObservacion.Text;
            if (string.IsNullOrEmpty(indic) && string.IsNullOrWhiteSpace(obs)) return;
            
            string msj = "Indicador: " + indic + (string.IsNullOrWhiteSpace(obs) ? "" : "\nObservaciones: " + obs);
            
            CrmComunicaciones crm = new CrmComunicaciones();
            crm.RegistrarInteraccionPublica(SeguimientoActual, UsuarioActual, "LLAMADA", ddlClienteTelefonos.Text, "Llamada Telefónica", msj, "COMPLETADO", esServicioCliente: true);
            
            ddlCrmIndicadorLlamada.SelectedIndex = 0;
            txtCrmLlamadaObservacion.Text = "";
            
            if (!string.IsNullOrEmpty(hdnClienteId.Value))
            {
                int cliId = 0;
                if (int.TryParse(hdnClienteId.Value, out cliId))
                {
                    CheckAndSaveNewContactos(cliId);
                }
            }

            CargarTimelineCrm(SeguimientoActual);
        } 


        private void CargarActividades(int oportunidadId)
        {
            DataTable actividades = Consultar(@"SELECT TOP 6 a.FechaActividad,a.TipoActividad,a.Nota,u.usu_nombre
                FROM ServicioClienteSeguimientoActividad a LEFT JOIN Usuario u ON u.usu_secuencial=a.ResponsableUsuarioId
                WHERE a.SeguimientoId=@id ORDER BY a.FechaActividad DESC", new SqlParameter("@id", oportunidadId));
            if (actividades.Rows.Count == 0) { litActividades.Text = ""; CargarTimelineCrm(oportunidadId); return; }
            StringBuilder html = new StringBuilder("<ul class='op-activity-list'><li><strong>íšltimas actividades</strong></li>");
            foreach (DataRow fila in actividades.Rows)
            {
                html.Append("<li><strong>").Append(Encode(Convert.ToString(fila["TipoActividad"]))).Append("</strong> Â· ")
                    .Append(Convert.ToDateTime(fila["FechaActividad"]).ToString("dd/MM/yyyy HH:mm"))
                    .Append(" Â· ").Append(Encode(Convert.ToString(fila["usu_nombre"]))).Append("<br/>")
                    .Append(Encode(Convert.ToString(fila["Nota"]))).Append("</li>");
            }
            litActividades.Text = html.Append("</ul>").ToString(); CargarTimelineCrm(oportunidadId);
        }

        private void CargarTimelineCrm(int oportunidadId)
        {
            DataTable dt = Consultar("SELECT TipoInteraccion, FechaRegistro, Destinatario, Mensaje, EstadoEnvio, u.usu_nombre, ArchivosAdjuntos, EstadoGeneral FROM ServicioClienteInteracciones i LEFT JOIN Usuario u ON i.IdUsuario=u.usu_secuencial WHERE IdSeguimiento=@id ORDER BY FechaRegistro DESC", new SqlParameter("@id", oportunidadId));
            if (dt.Rows.Count == 0) {
                litCrmTimeline.Text = "<p style='color:#64748b; font-size:12px; margin:0;'>No hay interacciones recientes.</p>";
                return;
            }
            System.Text.StringBuilder sb = new System.Text.StringBuilder("<ul style='list-style:none; padding:0; margin:0;'>");
            foreach(DataRow row in dt.Rows) {
                string tipo = Convert.ToString(row["TipoInteraccion"]);
                string color = tipo.Contains("WHATSAPP") ? "#16a34a" : (tipo == "EMAIL" ? "#0e7490" : "#64748b");
                string fecha = Convert.ToDateTime(row["FechaRegistro"]).ToString("dd/MMM/yyyy HH:mm");
                string estado = Convert.ToString(row["EstadoEnvio"]);
                string estadoStyle = estado == "ERROR" ? "color:#ef4444;" : "color:#10b981;";
                
                sb.Append($"<li data-type='{tipo}' style='margin-bottom:12px; padding-bottom:12px; border-bottom:1px solid #f1f5f9;'>");
                string estadoGen = Convert.ToString(row["EstadoGeneral"]);
                string bgBadge = estadoGen == "RESUELTO" ? "#dcfce7" : "#e0f2fe";
                string colBadge = estadoGen == "RESUELTO" ? "#166534" : "#0369a1";
                string badgeHtml = string.IsNullOrEmpty(estadoGen) ? "" : $"<span style='background:{bgBadge}; color:{colBadge}; padding: 2px 6px; border-radius: 4px; font-size: 10px; margin-left: 5px; vertical-align: middle;'>{NombreEtapaActual(estadoGen)}</span>";
                sb.Append($"<div style='display:flex; justify-content:space-between; margin-bottom:4px;'><strong style='color:{color}; font-size:12px; display:flex; align-items:center;'>{tipo} - {Convert.ToString(row["usu_nombre"])} {badgeHtml}</strong><span style='font-size:11px; color:#94a3b8;'>{fecha}</span></div>");
                sb.Append($"<div style='font-size:11px; color:#64748b; margin-bottom:4px;'>Para: {Convert.ToString(row["Destinatario"])} <span style='{estadoStyle} margin-left:10px;'>[{estado}]</span></div>");
                sb.Append($"<div style='font-size:12px; color:#334155;'>{Convert.ToString(row["Mensaje"]).Replace("\n", "<br/>")}</div>");
                
                string adjuntos = Convert.ToString(row["ArchivosAdjuntos"]);
                if (!string.IsNullOrEmpty(adjuntos))
                {
                    string[] archivos = adjuntos.Split(new[] { '|' }, StringSplitOptions.RemoveEmptyEntries);
                    sb.Append("<div style='margin-top:6px;'>");
                    foreach (string archivo in archivos)
                    {
                        string nombreArchivo = System.IO.Path.GetFileName(archivo);
                        sb.Append($"<a href='{archivo}' target='_blank' style='display:inline-block; font-size:11px; color:#3b82f6; text-decoration:none; background:#eff6ff; padding:2px 6px; border-radius:4px; margin-right:4px; border:1px solid #bfdbfe;'>? {nombreArchivo}</a>");
                    }
                    sb.Append("</div>");
                }
                
                sb.Append("</li>");
            }
            sb.Append("</ul>");
            litCrmTimeline.Text = sb.ToString();
        }

        private void CambiarEtapa(SqlConnection conexion, SqlTransaction transaccion, string origen, string destino)
        {
            SqlCommand actualizar = CrearComando(conexion, transaccion, @"UPDATE ServicioClienteSeguimiento
                SET Etapa=@destino,FechaActualizacion=GETDATE()
                WHERE Id=@id AND Etapa=@origen AND Estado='ACTIVA'");
            actualizar.Parameters.AddWithValue("@destino", destino);
            actualizar.Parameters.AddWithValue("@origen", origen);
            actualizar.Parameters.AddWithValue("@id", SeguimientoActual);
            if (actualizar.ExecuteNonQuery() != 1)
                throw new InvalidOperationException("La etapa cambió previamente; recargue la oportunidad.");
            InsertarHistorial(conexion, transaccion, SeguimientoActual, origen, destino);
            if (destino == "GANADA")
            {
                SqlCommand cerrar = CrearComando(conexion, transaccion, @"UPDATE ServicioClienteSeguimientoDetalle SET GanadaFecha=ISNULL(GanadaFecha,CAST(GETDATE() AS DATE)) WHERE SeguimientoId=@id");
                cerrar.Parameters.AddWithValue("@id", SeguimientoActual);
                cerrar.ExecuteNonQuery();
            }
        }


            protected void btnAbrirWhatsApp_Click(object sender, EventArgs e)
        {
            pnlCrmComunicaciones.Visible = true;
            divCrmAsunto.Visible = false;
            btnCrmEnviarMensaje.CommandName = "WHATSAPP";
            btnCrmEnviarMensaje.Text = "Enviar WhatsApp";
            txtCrmDestinatario.Text = ddlClienteTelefonos.Text;
            txtCrmAsunto.Text = "";
            txtCrmMensaje.Text = "";
        }

        protected void btnAbrirEmail_Click(object sender, EventArgs e)
        {
            pnlCrmComunicaciones.Visible = true;
            divCrmAsunto.Visible = true;
            btnCrmEnviarMensaje.CommandName = "EMAIL";
            btnCrmEnviarMensaje.Text = "Enviar Email";
            txtCrmDestinatario.Text = ddlClienteCorreos.Text;
            txtCrmAsunto.Text = "Seguimiento CRM";
            txtCrmMensaje.Text = "";
        }

        protected void btnCrmCancelar_Click(object sender, EventArgs e)
        {
            pnlCrmComunicaciones.Visible = false;
        }

        protected async void btnCrmEnviarMensaje_Click(object sender, EventArgs e)
        {
            if (SeguimientoActual <= 0) { ScriptManager.RegisterStartupScript(this, GetType(), "avisoNuevo", "alert('Debe crear el caso primero haciendo clic en el botn [Guardar Cambios] arriba a la derecha, antes de registrar interacciones.');", true); return; }
            CrmComunicaciones crm = new CrmComunicaciones();
            bool exito = false;
            byte[] fileBytes = null;
            string fileName = null;

            if (fuCrmAdjunto.HasFile)
            {
                fileBytes = fuCrmAdjunto.FileBytes;
                fileName = fuCrmAdjunto.FileName;
            }

            if (btnCrmEnviarMensaje.CommandName == "WHATSAPP")
            {
                exito = await crm.EnviarWhatsApp(UsuarioActual, SeguimientoActual, txtCrmDestinatario.Text, txtCrmMensaje.Text, fileBytes, fileName, true);
            }
            else if (btnCrmEnviarMensaje.Text == "Enviar Correo")
            {
                exito = crm.EnviarCorreo(UsuarioActual, SeguimientoActual, txtCrmDestinatario.Text, txtCrmAsunto.Text,
                    txtCrmMensaje.Text, fileBytes, fileName, esServicioCliente: true, registrarInteraccion: true,
                    cc: ddlCrmCC.Text, usarOpcionesAvanzadas: true);
            }

            if (exito)
            {
                pnlCrmComunicaciones.Visible = false;
                
            if (!string.IsNullOrEmpty(hdnClienteId.Value))
            {
                int cliId = 0;
                if (int.TryParse(hdnClienteId.Value, out cliId))
                {
                    CheckAndSaveNewContactos(cliId);
                }
            }

            CargarTimelineCrm(SeguimientoActual);
                ScriptManager.RegisterStartupScript(this, GetType(), "okMsg", "alert('Mensaje enviado correctamente.');", true);
            }
            else
            {
                ScriptManager.RegisterStartupScript(this, GetType(), "errMsg", "alert('Error al enviar el mensaje.');", true);
            }
        }

        protected void btnSincronizarCorreos_Click(object sender, EventArgs e)
        {
            CrmComunicaciones crm = new CrmComunicaciones();
            crm.SincronizarCorreosEntrantes(UsuarioActual, true);
            
            if (SeguimientoActual > 0)
            {
                
            if (!string.IsNullOrEmpty(hdnClienteId.Value))
            {
                int cliId = 0;
                if (int.TryParse(hdnClienteId.Value, out cliId))
                {
                    CheckAndSaveNewContactos(cliId);
                }
            }

            CargarTimelineCrm(SeguimientoActual);
                ScriptManager.RegisterStartupScript(this, GetType(), "syncMsg", "alert('Sincronizacion completada.');", true);
            }
        }

        protected void btnGuardar_Click(object sender, EventArgs e)
        {
            int servicioId;
            int clienteId = 0;
            if (!int.TryParse(hdnClienteId.Value, out clienteId) || clienteId <= 0)
            {
                MostrarMensaje("Debe seleccionar un cliente.", true);
                return;
            }
            if (!int.TryParse(ddlServicioPrincipal.SelectedValue, out servicioId))
            {
                MostrarMensaje("Seleccione el servicio principal.", true);
                return;
            }
            decimal valor = Numero(txtValorEstimado.Text);
            decimal probabilidad = Numero(txtProbabilidad.Text);
            if (valor < 0 || probabilidad < 0 || probabilidad > 100)
            {
                MostrarMensaje("Revise el valor estimado y probabilidad (0-100).", true);
                return;
            }

            DateTime fechaCierre;
            DateTime? cierre = DateTime.TryParse(txtFechaCierre.Text, out fechaCierre) ? (DateTime?)fechaCierre : null;
            string adicionales = string.Join(",", lstServiciosAdicionales.Items.Cast<ListItem>().Where(a => a.Selected && a.Value != ddlServicioPrincipal.SelectedValue).Select(a => a.Value));
            int seguimientoId = SeguimientoActual;

            using (SqlConnection conexion = new SqlConnection(connectionString))
            {
                conexion.Open();
                SqlTransaction transaccion = conexion.BeginTransaction();
                try
                {
                    if (seguimientoId == 0)
                    {
                        SqlCommand insertar = CrearComando(conexion, transaccion, @"INSERT INTO ServicioClienteSeguimiento
                            (ClienteId,ResponsableUsuarioId,OrigenContacto,ServicioPrincipalId,ServiciosAdicionales,DescripcionNecesidad,ValorEstimado,Moneda,ProbabilidadCierre,Etapa,FechaEstimadaCierre,Prioridad)
                            VALUES (@clienteId,@usuario,@origen,@servicio,@adicionales,@descripcion,@valor,@moneda,@probabilidad,@etapa,@cierre,@prioridad); SELECT CAST(SCOPE_IDENTITY() AS INT);");
                        AgregarParametrosSeguimiento(insertar, clienteId, servicioId, adicionales, valor, probabilidad, cierre);
                        seguimientoId = Convert.ToInt32(insertar.ExecuteScalar());
                        InsertarHistorial(conexion, transaccion, seguimientoId, null, ddlEtapa.SelectedValue);
                    }
                    else
                    {
                        SqlCommand actualizar = CrearComando(conexion, transaccion, @"UPDATE ServicioClienteSeguimiento SET ClienteId=@clienteId,OrigenContacto=@origen,ServicioPrincipalId=@servicio,
                            ServiciosAdicionales=@adicionales,DescripcionNecesidad=@descripcion,ValorEstimado=@valor,Moneda=@moneda,ProbabilidadCierre=@probabilidad,
                            FechaEstimadaCierre=@cierre,Prioridad=@prioridad,FechaActualizacion=GETDATE() WHERE Id=@id AND Estado='ACTIVA'");
                        AgregarParametrosSeguimiento(actualizar, clienteId, servicioId, adicionales, valor, probabilidad, cierre);
                        actualizar.Parameters.AddWithValue("@id", seguimientoId);
                        actualizar.ExecuteNonQuery();
                    }
                    GuardarDetalleEtapas(conexion, transaccion, seguimientoId);
                    GuardarActividadSiCorresponde(conexion, transaccion, seguimientoId);
                    transaccion.Commit();
                    CheckAndSaveNewContactos(clienteId);
                    Response.Redirect("ServicioClienteCRM.aspx?vista=crear&id=" + seguimientoId, false);
                    Context.ApplicationInstance.CompleteRequest();
                }
                catch (Exception ex)
                {
                    transaccion.Rollback();
                    MostrarMensaje("Error al guardar: " + ex.Message.Replace("'", ""), true);
                }
            }
        }
        
        private void AgregarParametrosSeguimiento(SqlCommand comando, int clienteId, int servicioId, string adicionales, decimal valor, decimal probabilidad, DateTime? cierre)
        {
            comando.Parameters.AddWithValue("@clienteId", clienteId);
            comando.Parameters.AddWithValue("@usuario", UsuarioActual);
            comando.Parameters.AddWithValue("@origen", ddlOrigen.SelectedValue);
            comando.Parameters.AddWithValue("@servicio", servicioId);
            comando.Parameters.AddWithValue("@adicionales", string.IsNullOrEmpty(adicionales) ? (object)DBNull.Value : adicionales);
            comando.Parameters.AddWithValue("@descripcion", string.IsNullOrEmpty(txtDescripcion.Text.Trim()) ? (object)DBNull.Value : txtDescripcion.Text.Trim());
            comando.Parameters.AddWithValue("@valor", valor);
            comando.Parameters.AddWithValue("@moneda", ddlMoneda.SelectedValue);
            comando.Parameters.AddWithValue("@probabilidad", probabilidad);
            comando.Parameters.AddWithValue("@etapa", ddlEtapa.SelectedValue);
            comando.Parameters.AddWithValue("@cierre", cierre.HasValue ? (object)cierre.Value.Date : DBNull.Value);
            comando.Parameters.AddWithValue("@prioridad", ddlPrioridad.SelectedValue);
        }
    }
}
