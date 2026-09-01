using System;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.Globalization;
using System.Linq;
using System.Web.UI;
using System.Web.UI.WebControls;

namespace AspxMvc.GestionTributaria
{
    public partial class OportunidadTramite : Page
    {
        private readonly string connectionString = ConfigurationManager.ConnectionStrings["DB_9AE444_facturacionAvConnectionString"].ConnectionString;

        private int UsuarioActual
        {
            get
            {
                int usuario;
                return int.TryParse(Convert.ToString(Session["userId"]), out usuario) ? usuario : 0;
            }
        }

        protected void Page_Load(object sender, EventArgs e)
        {
            if (!IsPostBack)
            {
                CargarLineasServicio();
                CargarPeriodos();
                CargarListado();
            }
        }

        protected void btnIngresarOportunidad_Click(object sender, EventArgs e)
        {
            pnlFormulario.Visible = true;
            PrepararFormulario();
        }

        protected void ddlLineaServicio_SelectedIndexChanged(object sender, EventArgs e)
        {
            pnlFormulario.Visible = true;
            CargarServicios();
        }

        protected void btnBuscarCliente_Click(object sender, EventArgs e)
        {
            pnlFormulario.Visible = true;
            string filtro = (txtRazonSocial.Text ?? string.Empty).Trim();
            if (string.IsNullOrWhiteSpace(filtro))
            {
                MostrarMensaje("Ingrese una razón social para buscar un cliente existente.", true);
                return;
            }

            DataTable clientes = Consultar(@"SELECT TOP 10 codCliente,nombreRazonSocial,ISNULL(numeroIdentificacion,'') AS numeroIdentificacion
                FROM CLIENTES WHERE estado='A' AND (nombreRazonSocial LIKE @filtro OR numeroIdentificacion LIKE @filtro)
                ORDER BY nombreRazonSocial", new SqlParameter("@filtro", "%" + filtro + "%"));
            gvClientesEncontrados.DataSource = clientes;
            gvClientesEncontrados.DataBind();
            pnlClientesEncontrados.Visible = true;
            if (clientes.Rows.Count == 0)
                lblClienteSeleccionado.Text = "No se encontró un cliente activo. Al enviar se creará uno provisional con la razón social ingresada.";
        }

        protected void gvClientesEncontrados_RowCommand(object sender, GridViewCommandEventArgs e)
        {
            if (e.CommandName != "SeleccionarCliente") return;
            int clienteId;
            if (!int.TryParse(Convert.ToString(e.CommandArgument), out clienteId)) return;

            DataTable cliente = Consultar("SELECT codCliente,nombreRazonSocial FROM CLIENTES WHERE codCliente=@id AND estado='A'", new SqlParameter("@id", clienteId));
            if (cliente.Rows.Count == 0)
            {
                MostrarMensaje("El cliente seleccionado ya no está disponible.", true);
                return;
            }

            txtRazonSocial.Text = Convert.ToString(cliente.Rows[0]["nombreRazonSocial"]);
            txtRazonSocial.ReadOnly = true;
            hdnClienteId.Value = clienteId.ToString();
            btnCambiarCliente.Visible = true;
            pnlClientesEncontrados.Visible = false;
            lblClienteSeleccionado.Text = "Cliente existente seleccionado. Solo se registrará la oportunidad.";
        }

        protected void btnCambiarCliente_Click(object sender, EventArgs e)
        {
            pnlFormulario.Visible = true;
            hdnClienteId.Value = string.Empty;
            txtRazonSocial.ReadOnly = false;
            txtRazonSocial.Text = string.Empty;
            btnCambiarCliente.Visible = false;
            pnlClientesEncontrados.Visible = false;
            lblClienteSeleccionado.Text = string.Empty;
        }

        protected void btnEnviar_Click(object sender, EventArgs e)
        {
            pnlFormulario.Visible = true;
            if (!TablaDisponible())
            {
                MostrarMensaje("Antes de enviar, ejecute manualmente el script CrearAnalisisOportunidadTramite.sql.", true);
                return;
            }

            int servicioId, mesDesde, anioDesde, mesHasta, anioHasta;
            DateTime fechaIngreso, fechaEntrega;
            string razonSocial = (txtRazonSocial.Text ?? string.Empty).Trim();
            if (string.IsNullOrWhiteSpace(razonSocial) || !int.TryParse(ddlServicio.SelectedValue, out servicioId) ||
                !int.TryParse(ddlMesDesde.SelectedValue, out mesDesde) || !int.TryParse(ddlAnioDesde.SelectedValue, out anioDesde) ||
                !int.TryParse(ddlMesHasta.SelectedValue, out mesHasta) || !int.TryParse(ddlAnioHasta.SelectedValue, out anioHasta) ||
                !DateTime.TryParseExact(txtFechaIngreso.Text, "dd/MM/yyyy", CultureInfo.InvariantCulture, DateTimeStyles.None, out fechaIngreso) ||
                !DateTime.TryParse(txtFechaEntrega.Text, out fechaEntrega))
            {
                MostrarMensaje("Complete la razón social, servicio, período y fechas requeridos.", true);
                return;
            }
            if (fechaEntrega.Date < fechaIngreso.Date || anioHasta * 12 + mesHasta < anioDesde * 12 + mesDesde)
            {
                MostrarMensaje("La fecha y el período final no pueden ser anteriores al inicial.", true);
                return;
            }

            using (SqlConnection conexion = new SqlConnection(connectionString))
            {
                conexion.Open();
                SqlTransaction transaccion = conexion.BeginTransaction();
                try
                {
                    bool clienteCreado;
                    int clienteId = ObtenerOCrearCliente(conexion, transaccion, razonSocial, out clienteCreado);
                    SqlCommand insertar = CrearComando(conexion, transaccion, @"INSERT INTO dbo.AnalisisOportunidadTramite
                        (ClienteId,ClienteCreadoPorOportunidad,LineaServicioId,ServicioId,FechaIngreso,FechaEntrega,MesDesde,AnioDesde,MesHasta,AnioHasta,UsuarioRegistroId)
                        VALUES (@cliente,@creado,@linea,@servicio,@ingreso,@entrega,@mesDesde,@anioDesde,@mesHasta,@anioHasta,@usuario);
                        SELECT CAST(SCOPE_IDENTITY() AS INT);");
                    insertar.Parameters.AddWithValue("@cliente", clienteId);
                    insertar.Parameters.AddWithValue("@creado", clienteCreado);
                    insertar.Parameters.AddWithValue("@linea", ddlLineaServicio.SelectedValue);
                    insertar.Parameters.AddWithValue("@servicio", servicioId);
                    insertar.Parameters.AddWithValue("@ingreso", fechaIngreso.Date);
                    insertar.Parameters.AddWithValue("@entrega", fechaEntrega.Date);
                    insertar.Parameters.AddWithValue("@mesDesde", mesDesde);
                    insertar.Parameters.AddWithValue("@anioDesde", anioDesde);
                    insertar.Parameters.AddWithValue("@mesHasta", mesHasta);
                    insertar.Parameters.AddWithValue("@anioHasta", anioHasta);
                    insertar.Parameters.AddWithValue("@usuario", UsuarioActual > 0 ? (object)UsuarioActual : DBNull.Value);
                    int numeroProceso = Convert.ToInt32(insertar.ExecuteScalar());
                    transaccion.Commit();
                    pnlFormulario.Visible = false;
                    MostrarMensaje("Oportunidad de trámite " + numeroProceso + " guardada correctamente.", false);
                    CargarListado();
                }
                catch (Exception ex)
                {
                    transaccion.Rollback();
                    MostrarMensaje("No fue posible guardar la oportunidad: " + ex.Message, true);
                }
            }
        }

        protected void gvTramites_RowCommand(object sender, GridViewCommandEventArgs e)
        {
            int oportunidadId;
            if (!int.TryParse(Convert.ToString(e.CommandArgument), out oportunidadId)) return;
            if (e.CommandName == "ActualizarDatos") ActualizarDatosTramite(oportunidadId, e.CommandSource as Control);
            else if (e.CommandName == "EliminarTramite") EliminarTramite(oportunidadId);
        }

        protected void btnBuscar_Click(object sender, EventArgs e)
        {
            CargarListado();
        }

        protected void btnLimpiarBusqueda_Click(object sender, EventArgs e)
        {
            txtBuscar.Text = string.Empty;
            CargarListado();
        }

        private void ActualizarDatosTramite(int oportunidadId, Control origen)
        {
            GridViewRow fila = origen == null ? null : origen.NamingContainer as GridViewRow;
            TextBox numeroTramite = fila == null ? null : fila.FindControl("txtNumeroTramite") as TextBox;
            TextBox valorSolicitado = fila == null ? null : fila.FindControl("txtValorSolicitado") as TextBox;
            decimal valor = 0m;
            string textoValor = valorSolicitado == null ? string.Empty : valorSolicitado.Text.Trim();
            string textoNumero = numeroTramite == null ? string.Empty : numeroTramite.Text.Trim();
            if (string.IsNullOrWhiteSpace(textoNumero) || string.IsNullOrWhiteSpace(textoValor) || !IntentarLeerValor(textoValor, out valor) || valor < 0)
            {
                MostrarMensaje("Ingrese el número de trámite y un valor solicitado válido para enviarlo a Seguimiento de trámites.", true);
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
                        SqlCommand actualizar = CrearComando(conexion, transaccion, @"UPDATE dbo.AnalisisOportunidadTramite
                            SET NumeroTramite=@numero,ValorSolicitado=@valor,FechaActualizacion=GETDATE()
                            WHERE Id=@id AND Estado='ACTIVA'");
                        actualizar.Parameters.AddWithValue("@numero", string.IsNullOrWhiteSpace(textoNumero) ? (object)DBNull.Value : textoNumero);
                        actualizar.Parameters.AddWithValue("@valor", string.IsNullOrWhiteSpace(textoValor) ? (object)DBNull.Value : valor);
                        actualizar.Parameters.AddWithValue("@id", oportunidadId);
                        if (actualizar.ExecuteNonQuery() == 0)
                            throw new InvalidOperationException("La oportunidad ya no está activa o no existe.");

                        bool sincronizado = SincronizarOportunidadSeguimiento(conexion, transaccion, oportunidadId);
                        if (!sincronizado)
                            throw new InvalidOperationException("No fue posible preparar el trámite para Seguimiento de Trámites.");

                        SqlCommand enviar = CrearComando(conexion, transaccion, "UPDATE dbo.AnalisisOportunidadTramite SET Estado='EN_SEGUIMIENTO',FechaActualizacion=GETDATE() WHERE Id=@id AND Estado='ACTIVA'");
                        enviar.Parameters.AddWithValue("@id", oportunidadId);
                        if (enviar.ExecuteNonQuery() != 1)
                            throw new InvalidOperationException("El trámite no pudo marcarse como enviado.");

                        transaccion.Commit();
                        MostrarMensaje("Número de trámite y valor solicitado guardados. El trámite ya fue enviado a Seguimiento de Trámites.", false);
                    }
                    catch
                    {
                        transaccion.Rollback();
                        throw;
                    }
                }
            }
            catch (Exception ex)
            {
                MostrarMensaje("No fue posible guardar el trámite: " + ex.Message, true);
            }

            CargarListado();
        }

        private bool SincronizarOportunidadSeguimiento(SqlConnection conexion, SqlTransaction transaccion, int oportunidadId)
        {
            SqlCommand verificar = CrearComando(conexion, transaccion, @"
SELECT CASE WHEN OBJECT_ID(N'dbo.GTSEGUIMIENTOTRAMITES',N'U') IS NOT NULL
              AND OBJECT_ID(N'dbo.GTSEGUIMIENTOTRAMITESLOG',N'U') IS NOT NULL
              AND OBJECT_ID(N'dbo.fn_GT_SumarDiasLaborables',N'FN') IS NOT NULL
            THEN 1 ELSE 0 END");
            if (Convert.ToInt32(verificar.ExecuteScalar()) != 1)
                throw new InvalidOperationException("La estructura de Seguimiento de Trámites no está completa en esta base. Ejecute el script 20260831_001_seguimiento_tramites.sql.");

            SqlCommand sincronizar = CrearComando(conexion, transaccion, @"
DECLARE @cliente INT,
        @servicio INT,
        @numero VARCHAR(100),
        @valor DECIMAL(18,2),
        @nombre NVARCHAR(250),
        @tipo NVARCHAR(250),
        @detalle NVARCHAR(MAX),
        @fechaBase DATETIME;

SELECT @cliente=o.ClienteId,
       @servicio=o.ServicioId,
       @numero=NULLIF(LTRIM(RTRIM(o.NumeroTramite)),''),
       @valor=o.ValorSolicitado,
       @nombre=c.nombreRazonSocial,
       @tipo=s.descripcion,
       @detalle='Periodo ' + RIGHT('0'+CONVERT(VARCHAR(2),o.MesDesde),2) + '/' + CONVERT(VARCHAR(4),o.AnioDesde)
            + ' a ' + RIGHT('0'+CONVERT(VARCHAR(2),o.MesHasta),2) + '/' + CONVERT(VARCHAR(4),o.AnioHasta),
       @fechaBase=ISNULL(o.FechaActualizacion,o.FechaCreacion)
FROM dbo.AnalisisOportunidadTramite o
INNER JOIN dbo.CLIENTES c ON c.codCliente=o.ClienteId
INNER JOIN dbo.GTSERVICIOS s ON s.idServicio=o.ServicioId
WHERE o.Id=@id AND o.Estado='ACTIVA';

IF @cliente IS NULL OR @numero IS NULL OR @valor IS NULL
BEGIN
    SELECT CAST(0 AS INT);
    RETURN;
END;

IF EXISTS
(
    SELECT 1 FROM dbo.GTSEGUIMIENTOTRAMITES
    WHERE tramiteNum=@numero AND activo=1
      AND ISNULL(idOportunidad,0)<>@id
)
    THROW 51020, 'El número de trámite ya está asociado a otra oportunidad activa en Seguimiento de Trámites.', 1;

IF EXISTS (SELECT 1 FROM dbo.GTSEGUIMIENTOTRAMITES WHERE idOportunidad=@id)
BEGIN
    UPDATE dbo.GTSEGUIMIENTOTRAMITES
    SET idCliente=@cliente,
        idServicio=@servicio,
        nombreRazonSocial=@nombre,
        tipoTramite=@tipo,
        detalle=@detalle,
        valorSolicitado=@valor,
        tramiteNum=@numero,
        fechaActualizacion=GETDATE()
    WHERE idOportunidad=@id;

    DECLARE @secExistente INT=(SELECT TOP 1 sec FROM dbo.GTSEGUIMIENTOTRAMITES WHERE idOportunidad=@id ORDER BY sec DESC);
    INSERT INTO dbo.GTSEGUIMIENTOTRAMITESLOG(idSeguimiento,tipo,mensaje)
    VALUES(@secExistente,'ACTUALIZACION','Número de trámite/valor actualizado desde Crear Oportunidad de Trámite.');

    SELECT CAST(1 AS INT);
    RETURN;
END;

INSERT INTO dbo.GTSEGUIMIENTOTRAMITES
(
    idCliente,idServicio,idOportunidad,nombreRazonSocial,tipoTramite,detalle,
    valorSolicitado,fechaIngreso,tramiteNum,estadoCrm,fechaEstimadaVencimiento,
    mesAnioIngreso,fechaCreacion,fechaActualizacion
)
VALUES
(
    @cliente,@servicio,@id,@nombre,@tipo,@detalle,
    @valor,@fechaBase,@numero,'EN_SEGUIMIENTO',dbo.fn_GT_SumarDiasLaborables(@fechaBase,120),
    UPPER(LEFT(DATENAME(MONTH,@fechaBase),3)) + ' ' + CONVERT(VARCHAR(4),YEAR(@fechaBase)),GETDATE(),GETDATE()
);

DECLARE @secNuevo INT=CAST(SCOPE_IDENTITY() AS INT);
INSERT INTO dbo.GTSEGUIMIENTOTRAMITESLOG(idSeguimiento,tipo,mensaje)
VALUES(@secNuevo,'INGRESO','Trámite enviado a Seguimiento desde el botón Guardar de Crear Oportunidad.');

SELECT CAST(1 AS INT);");
            sincronizar.Parameters.AddWithValue("@id", oportunidadId);
            object resultado = sincronizar.ExecuteScalar();
            return resultado != null && resultado != DBNull.Value && Convert.ToInt32(resultado) == 1;
        }

        private void EliminarTramite(int oportunidadId)
        {
            if (!TablaDisponible()) return;
            using (SqlConnection conexion = new SqlConnection(connectionString))
            {
                conexion.Open();
                SqlTransaction transaccion = conexion.BeginTransaction();
                try
                {
                    SqlCommand consultar = CrearComando(conexion, transaccion, "SELECT ClienteId,ClienteCreadoPorOportunidad FROM dbo.AnalisisOportunidadTramite WITH (UPDLOCK,ROWLOCK) WHERE Id=@id AND Estado='ACTIVA'");
                    consultar.Parameters.AddWithValue("@id", oportunidadId);
                    int clienteId;
                    bool clienteCreado;
                    using (SqlDataReader lector = consultar.ExecuteReader())
                    {
                        if (!lector.Read()) throw new InvalidOperationException("La oportunidad ya no está disponible.");
                        clienteId = Convert.ToInt32(lector["ClienteId"]);
                        clienteCreado = Convert.ToBoolean(lector["ClienteCreadoPorOportunidad"]);
                    }

                    SqlCommand eliminar = CrearComando(conexion, transaccion, "UPDATE dbo.AnalisisOportunidadTramite SET Estado='ELIMINADA',FechaActualizacion=GETDATE() WHERE Id=@id AND Estado='ACTIVA'");
                    eliminar.Parameters.AddWithValue("@id", oportunidadId);
                    eliminar.ExecuteNonQuery();

                    if (clienteCreado)
                    {
                        SqlCommand inactivar = CrearComando(conexion, transaccion, @"UPDATE c SET estado='I',observaciones=ISNULL(c.observaciones + ' ','') + 'Inactivado al eliminar la oportunidad de trámite que lo creó.'
                            FROM CLIENTES c WHERE c.codCliente=@cliente AND c.estado='A'
                            AND NOT EXISTS (SELECT 1 FROM dbo.AnalisisOportunidadTramite o WHERE o.ClienteId=c.codCliente AND o.Estado='ACTIVA')
                            AND NOT EXISTS (SELECT 1 FROM GTCLIENTESSERVICIOS s WHERE s.IdCliente=c.codCliente)");
                        inactivar.Parameters.AddWithValue("@cliente", clienteId);
                        inactivar.ExecuteNonQuery();
                    }
                    transaccion.Commit();
                    MostrarMensaje("Oportunidad eliminada. Un cliente creado desde esta pantalla solo se inactiva si no tiene otro trámite ni servicio asociado.", false);
                    CargarListado();
                }
                catch (Exception ex)
                {
                    transaccion.Rollback();
                    MostrarMensaje("No fue posible eliminar la oportunidad: " + ex.Message, true);
                }
            }
        }

        private int ObtenerOCrearCliente(SqlConnection conexion, SqlTransaction transaccion, string razonSocial, out bool clienteCreado)
        {
            int clienteId;
            clienteCreado = false;
            if (int.TryParse(hdnClienteId.Value, out clienteId))
            {
                SqlCommand existe = CrearComando(conexion, transaccion, "SELECT COUNT(1) FROM CLIENTES WHERE codCliente=@id AND estado='A'");
                existe.Parameters.AddWithValue("@id", clienteId);
                if (Convert.ToInt32(existe.ExecuteScalar()) == 1) return clienteId;
                throw new InvalidOperationException("El cliente seleccionado ya no está activo.");
            }

            SqlCommand insertar = CrearComando(conexion, transaccion, @"INSERT INTO CLIENTES(nombreRazonSocial,estado,usuario,fechaIngreso,observaciones)
                VALUES(@nombre,'A',@usuario,GETDATE(),'Cliente provisional creado desde Crear oportunidad de trámite');
                SELECT CAST(SCOPE_IDENTITY() AS INT);");
            insertar.Parameters.AddWithValue("@nombre", razonSocial);
            insertar.Parameters.AddWithValue("@usuario", UsuarioActual > 0 ? (object)UsuarioActual : DBNull.Value);
            clienteCreado = true;
            return Convert.ToInt32(insertar.ExecuteScalar());
        }

        private void CargarListado()
        {
            if (!TablaDisponible())
            {
                gvTramites.DataSource = null;
                gvTramites.DataBind();
                lblResultados.Text = "0 trámite(s) mostrado(s)";
                return;
            }
            string filtro = (txtBuscar.Text ?? string.Empty).Trim();
            string consulta = @"SELECT o.Id,o.Id AS NumeroProceso,c.nombreRazonSocial AS Cliente,s.descripcion AS Servicio,
                RIGHT('0'+CONVERT(VARCHAR(2),o.MesDesde),2)+'/'+CONVERT(VARCHAR(4),o.AnioDesde)+' a '+RIGHT('0'+CONVERT(VARCHAR(2),o.MesHasta),2)+'/'+CONVERT(VARCHAR(4),o.AnioHasta) AS Periodo,
                CONVERT(VARCHAR(10),o.FechaIngreso,103) AS FechaIngreso,CONVERT(VARCHAR(10),o.FechaEntrega,103) AS FechaEntrega,
                ISNULL(o.NumeroTramite,'') AS NumeroTramite,ISNULL(CONVERT(VARCHAR(30),o.ValorSolicitado),'') AS ValorSolicitado
                FROM dbo.AnalisisOportunidadTramite o INNER JOIN CLIENTES c ON c.codCliente=o.ClienteId
                INNER JOIN GTSERVICIOS s ON s.idServicio=o.ServicioId WHERE o.Estado='ACTIVA'";
            SqlParameter[] parametros = null;
            if (!string.IsNullOrWhiteSpace(filtro))
            {
                consulta += @" AND (c.nombreRazonSocial LIKE @filtro OR s.descripcion LIKE @filtro
                    OR CONVERT(VARCHAR(20),o.Id) LIKE @filtro
                    OR CONVERT(VARCHAR(4),o.AnioDesde) LIKE @filtro OR CONVERT(VARCHAR(4),o.AnioHasta) LIKE @filtro)";
                parametros = new[] { new SqlParameter("@filtro", "%" + filtro + "%") };
            }
            consulta += " ORDER BY o.Id DESC";
            DataTable tramites = Consultar(consulta, parametros);
            gvTramites.DataSource = tramites;
            gvTramites.DataBind();
            lblResultados.Text = tramites.Rows.Count + " trámite(s) mostrado(s)";
        }

        private void PrepararFormulario()
        {
            DateTime hoy = DateTime.Today;
            hdnClienteId.Value = string.Empty;
            txtRazonSocial.Text = string.Empty;
            txtRazonSocial.ReadOnly = false;
            btnCambiarCliente.Visible = false;
            pnlClientesEncontrados.Visible = false;
            lblClienteSeleccionado.Text = string.Empty;
            txtFechaIngreso.Text = hoy.ToString("dd/MM/yyyy");
            txtFechaEntrega.Text = SumarDiasLaborables(hoy, 5).ToString("yyyy-MM-dd");
            Seleccionar(ddlMesDesde, hoy.Month.ToString());
            Seleccionar(ddlMesHasta, hoy.Month.ToString());
            Seleccionar(ddlAnioDesde, hoy.Year.ToString());
            Seleccionar(ddlAnioHasta, hoy.Year.ToString());
            lblNumeroProceso.Text = TablaDisponible() ? ObtenerSiguienteProceso().ToString() : "Se asignará al guardar";
        }

        private int ObtenerSiguienteProceso()
        {
            return Convert.ToInt32(Escalar("SELECT ISNULL(MAX(Id),0)+1 FROM dbo.AnalisisOportunidadTramite"));
        }

        private void CargarLineasServicio()
        {
            using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                ddlLineaServicio.DataSource = db.GTSERVICIOSLINEA.OrderBy(x => x.descripcion).ToList();
                ddlLineaServicio.DataTextField = "descripcion";
                ddlLineaServicio.DataValueField = "idLinea";
                ddlLineaServicio.DataBind();
                ddlLineaServicio.Items.Insert(0, new ListItem("Seleccione una línea", string.Empty));
            }
            CargarServicios();
        }

        private void CargarServicios()
        {
            string linea = ddlLineaServicio.SelectedValue ?? string.Empty;
            ddlServicio.Items.Clear();
            ddlServicio.Items.Add(new ListItem("Seleccione un servicio", string.Empty));
            if (string.IsNullOrWhiteSpace(linea)) return;
            using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                string lineaBusqueda = string.Equals(linea, "LEGALES", StringComparison.OrdinalIgnoreCase) ? "LEGAL" : linea;
                ddlServicio.DataSource = db.GTSERVICIOS.Where(x => x.linea == linea || x.linea == lineaBusqueda).OrderBy(x => x.descripcion).ToList();
                ddlServicio.DataTextField = "descripcion";
                ddlServicio.DataValueField = "idServicio";
                ddlServicio.DataBind();
                ddlServicio.Items.Insert(0, new ListItem("Seleccione un servicio", string.Empty));
            }
        }

        private void CargarPeriodos()
        {
            string[] meses = { "Enero", "Febrero", "Marzo", "Abril", "Mayo", "Junio", "Julio", "Agosto", "Septiembre", "Octubre", "Noviembre", "Diciembre" };
            foreach (DropDownList lista in new[] { ddlMesDesde, ddlMesHasta })
                for (int mes = 1; mes <= 12; mes++) lista.Items.Add(new ListItem(meses[mes - 1], mes.ToString()));
            int anioActual = DateTime.Today.Year;
            foreach (DropDownList lista in new[] { ddlAnioDesde, ddlAnioHasta })
                for (int anio = anioActual - 10; anio <= anioActual + 5; anio++) lista.Items.Add(new ListItem(anio.ToString(), anio.ToString()));
        }

        private bool TablaDisponible()
        {
            try { return Convert.ToInt32(Escalar("SELECT CASE WHEN OBJECT_ID(N'dbo.AnalisisOportunidadTramite',N'U') IS NULL THEN 0 ELSE 1 END")) == 1; }
            catch { return false; }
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

        private object Escalar(string consulta)
        {
            using (SqlConnection conexion = new SqlConnection(connectionString))
            using (SqlCommand comando = new SqlCommand(consulta, conexion))
            {
                conexion.Open();
                return comando.ExecuteScalar();
            }
        }

        private void Ejecutar(string consulta, params SqlParameter[] parametros)
        {
            using (SqlConnection conexion = new SqlConnection(connectionString))
            using (SqlCommand comando = new SqlCommand(consulta, conexion))
            {
                comando.Parameters.AddRange(parametros);
                conexion.Open();
                comando.ExecuteNonQuery();
            }
        }

        private static SqlCommand CrearComando(SqlConnection conexion, SqlTransaction transaccion, string consulta)
        {
            return new SqlCommand(consulta, conexion, transaccion);
        }

        private static void Seleccionar(DropDownList lista, string valor)
        {
            ListItem item = lista.Items.FindByValue(valor);
            if (item != null) lista.SelectedValue = valor;
        }

        private static bool IntentarLeerValor(string valor, out decimal resultado)
        {
            return decimal.TryParse(valor, NumberStyles.Number, CultureInfo.CurrentCulture, out resultado) || decimal.TryParse(valor, NumberStyles.Number, CultureInfo.InvariantCulture, out resultado);
        }

        private static DateTime SumarDiasLaborables(DateTime fecha, int dias)
        {
            DateTime resultado = fecha;
            int agregados = 0;
            while (agregados < dias)
            {
                resultado = resultado.AddDays(1);
                if (resultado.DayOfWeek != DayOfWeek.Saturday && resultado.DayOfWeek != DayOfWeek.Sunday) agregados++;
            }
            return resultado;
        }

        private void MostrarMensaje(string mensaje, bool error)
        {
            lblMensaje.Visible = true;
            lblMensaje.CssClass = "ot-message " + (error ? "error" : "ok");
            lblMensaje.Text = Server.HtmlEncode(mensaje);
        }
    }
}
