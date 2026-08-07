using System;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Web;
using System.Web.UI;
using System.Web.UI.WebControls;
using Telerik.Web.UI;

namespace AspxMvc.GestionTributaria
{
    public partial class Xperticia360 : Page
    {
        private readonly string connectionString = ConfigurationManager.ConnectionStrings["DB_9AE444_facturacionAvConnectionString"].ConnectionString;
        private static readonly string[] ExtensionesPermitidas = { ".pdf", ".doc", ".docx", ".xls", ".xlsx", ".jpg", ".jpeg", ".png", ".zip" };

        private int ClienteActual
        {
            get { return ViewState["ClienteActual"] == null ? 0 : Convert.ToInt32(ViewState["ClienteActual"]); }
            set { ViewState["ClienteActual"] = value; }
        }

        private int UsuarioActual
        {
            get { int id; return int.TryParse(Convert.ToString(Session["userId"]), out id) ? id : 0; }
        }

        protected void Page_Load(object sender, EventArgs e)
        {
            if (UsuarioActual <= 0)
            {
                Response.Redirect("~/PaginasUsuarios/IngresoSistema.aspx");
                return;
            }

            Page.Form.Enctype = "multipart/form-data";
            if (!IsPostBack)
            {
                CargarTiposDeAtencion();
                CargarEstados();
                MostrarVacio();
            }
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

        private void CargarTiposDeAtencion()
        {
            ddlTipoAtencion.Items.Clear();
            ddlTipoAtencion.Items.Add(new ListItem("Seleccione un tipo", ""));
            ddlTipoAtencion.Items.Add(new ListItem("Consulta / Soporte", "Consulta / Soporte"));
            ddlTipoAtencion.Items.Add(new ListItem("Reporte de Ingresos", "Reporte de Ingresos"));
            ddlTipoAtencion.Items.Add(new ListItem("Línea Tributaria", "Línea Tributaria"));
            ddlTipoAtencion.Items.Add(new ListItem("Otros", "Otros"));
        }

        private void CargarEstados()
        {
            ddlEstado.Items.Clear();
            ddlEstado.Items.Add(new ListItem("En seguimiento", "EN_SEGUIMIENTO"));
            ddlEstado.Items.Add(new ListItem("Resuelto", "RESUELTO"));
        }

        protected void txtBusquedaCliente_ItemsRequested(object sender, RadComboBoxItemsRequestedEventArgs e)
        {
            string texto = (e.Text ?? String.Empty).Trim();
            string filtro = "%" + texto.Replace(" ", "%") + "%";
            DataTable clientes = Consultar(@"SELECT TOP 50 codCliente,
                    ISNULL(numeroIdentificacion, '') + ' - ' + nombreRazonSocial AS Nombre
                FROM CLIENTES
                WHERE estado = 'A'
                  AND (nombreRazonSocial COLLATE Latin1_General_100_CI_AI LIKE @filtro
                       OR numeroIdentificacion LIKE @filtro)
                ORDER BY nombreRazonSocial",
                new SqlParameter("@filtro", filtro));

            txtBusquedaCliente.Items.Clear();
            foreach (DataRow cliente in clientes.Rows)
                txtBusquedaCliente.Items.Add(new RadComboBoxItem(Convert.ToString(cliente["Nombre"]), Convert.ToString(cliente["codCliente"])));
            e.EndOfItems = true;
        }

        private void MostrarVacio()
        {
            ClienteActual = 0;
            pnlClienteInfo.Visible = false;
            pnlResumenCliente.Visible = false;
            pnlHistorial.Visible = false;
            pnlAgregarComentario.Visible = false;
            pnlResumen.Visible = false;
            pnlInstruccion.Visible = true;
        }

        private void MostrarCliente(int clienteId)
        {
            if (!TablaAtencionesExiste())
            {
                MostrarVacio();
                MostrarMensaje("Falta configurar la tabla o el estado de las atenciones. Ejecute los scripts de Cliente 360 en la base de datos y vuelva a cargar la página.", false);
                return;
            }

            DataTable cliente = Consultar(@"SELECT c.nombreRazonSocial, c.numeroIdentificacion,
                    ISNULL(c.correo, '') AS Correo,
                    COALESCE(NULLIF(c.celular, ''), NULLIF(c.telefonoConvencional, ''), 'Sin teléfono') AS Telefono,
                    COALESCE(NULLIF(c.direccion, ''), 'Sin dirección registrada') AS Direccion,
                    COUNT(a.Id) AS TotalAtenciones,
                    COUNT(DISTINCT a.UsuarioId) AS UsuariosDiferentes,
                    MAX(a.FechaAtencion) AS UltimaAtencion
                FROM CLIENTES c
                LEFT JOIN Xperticia360Atencion a ON a.ClienteId = c.codCliente
                WHERE c.codCliente = @clienteId AND c.estado = 'A'
                GROUP BY c.nombreRazonSocial, c.numeroIdentificacion, c.correo, c.celular, c.telefonoConvencional, c.direccion",
                new SqlParameter("@clienteId", clienteId));

            if (cliente.Rows.Count == 0)
            {
                MostrarVacio();
                MostrarMensaje("No se encontró el cliente seleccionado.", false);
                return;
            }

            DataRow fila = cliente.Rows[0];
            ClienteActual = clienteId;
            lblNombreCliente.Text = Convert.ToString(fila["nombreRazonSocial"]);
            lblCedulaCliente.Text = Convert.ToString(fila["numeroIdentificacion"]);
            lblCorreo.Text = TextoOmitido(fila["Correo"], "Sin correo registrado");
            lblTelefono.Text = Convert.ToString(fila["Telefono"]);
            lblDireccion.Text = Convert.ToString(fila["Direccion"]);
            lblTotalAtenciones.Text = Convert.ToString(fila["TotalAtenciones"]);
            lblUsuariosDiferentes.Text = Convert.ToString(fila["UsuariosDiferentes"]);
            lblUltimaAtencion.Text = fila["UltimaAtencion"] == DBNull.Value ? "Sin registros" : Convert.ToDateTime(fila["UltimaAtencion"]).ToString("dd MMM yyyy", new CultureInfo("es-EC"));

            CargarResumenCliente(clienteId, Convert.ToInt32(fila["TotalAtenciones"]));

            pnlClienteInfo.Visible = true;
            pnlResumenCliente.Visible = true;
            pnlHistorial.Visible = true;
            pnlAgregarComentario.Visible = true;
            pnlResumen.Visible = true;
            pnlInstruccion.Visible = false;
            CargarFiltroHistorial();
            CargarAtenciones();
        }

        private void CargarResumenCliente(int clienteId, int totalAtenciones)
        {
            DataTable indicadores = Consultar(@"SELECT
                (SELECT COUNT(*) FROM GTCLIENTEPERIODSERV p WHERE p.idCliente=@clienteId AND p.estado=1) AS ServiciosActivos,
                (SELECT COUNT(*) FROM GTCLIENTESSERVICIOS s WHERE s.idCliente=@clienteId AND ISNULL(s.estado,'') <> 'ELIMINADO') AS TramitesProceso,
                ISNULL((SELECT SUM(ISNULL(f.valorTotal,0)) FROM FACTURA f WHERE f.codClientes=@clienteId AND ISNULL(f.estado,'') <> 'ANULADO'),0) AS Facturado,
                ISNULL((SELECT SUM(ISNULL(a.abono,0)) FROM ABONOS a INNER JOIN FACTURA f ON f.codFactura=a.codFactura WHERE f.codClientes=@clienteId AND ISNULL(a.estado,1)=1),0) AS Pagado",
                new SqlParameter("@clienteId", clienteId));

            DataRow fila = indicadores.Rows[0];
            decimal facturado = Convert.ToDecimal(fila["Facturado"]);
            decimal pagado = Convert.ToDecimal(fila["Pagado"]);
            lblServiciosActivos.Text = Convert.ToString(fila["ServiciosActivos"]);
            lblTramitesProceso.Text = Convert.ToString(fila["TramitesProceso"]);
            lblAtencionesResumen.Text = totalAtenciones.ToString(CultureInfo.InvariantCulture);
            lblTotalFacturado.Text = facturado.ToString("C2", new CultureInfo("es-EC"));
            lblTotalPagado.Text = pagado.ToString("C2", new CultureInfo("es-EC"));
            decimal pendiente = Math.Max(0m, facturado - pagado);
            lblSaldoPendiente.Text = pendiente.ToString("C2", new CultureInfo("es-EC"));
            lblPendienteCobro.Text = pendiente.ToString("C2", new CultureInfo("es-EC"));

            DataTable servicios = Consultar(@"SELECT TOP 5 * FROM (
                    SELECT ISNULL(NULLIF(gs.descripcion,''),'Servicio') AS Servicio,
                        ISNULL(NULLIF(cs.estado,''),'EN PROCESO') AS Estado,
                        COALESCE(cs.FechaVenta,cs.fechaRegistro) AS Fecha
                    FROM GTCLIENTESSERVICIOS cs
                    LEFT JOIN GTSERVICIOS gs ON gs.idServicio=cs.idServicio
                    WHERE cs.idCliente=@clienteId AND ISNULL(cs.estado,'') <> 'ELIMINADO'
                    UNION ALL
                    SELECT ISNULL(NULLIF(gs.descripcion,''),'Servicio periódico') AS Servicio,
                        'ACTIVO' AS Estado, COALESCE(ps.fechaInicioServicio,ps.fechaRegistro) AS Fecha
                    FROM GTCLIENTEPERIODSERV ps
                    LEFT JOIN GTSERVICIOS gs ON gs.idServicio=ps.idServicio
                    WHERE ps.idCliente=@clienteId AND ps.estado=1
                ) resumen ORDER BY Fecha DESC", new SqlParameter("@clienteId", clienteId));
            rptServiciosActivos.DataSource = servicios;
            rptServiciosActivos.DataBind();
            lblSinServiciosActivos.Visible = servicios.Rows.Count == 0;
        }

        private void CargarFiltroHistorial()
        {
            string seleccionado = ddlFiltroHistorial.SelectedValue;
            DataTable tipos = Consultar("SELECT DISTINCT TipoAtencion FROM Xperticia360Atencion WHERE ClienteId=@clienteId ORDER BY TipoAtencion", new SqlParameter("@clienteId", ClienteActual));
            ddlFiltroHistorial.Items.Clear();
            ddlFiltroHistorial.Items.Add(new ListItem("Todas", ""));
            foreach (DataRow tipo in tipos.Rows)
                ddlFiltroHistorial.Items.Add(new ListItem(Convert.ToString(tipo[0]), Convert.ToString(tipo[0])));
            if (ddlFiltroHistorial.Items.FindByValue(seleccionado) != null)
                ddlFiltroHistorial.SelectedValue = seleccionado;
        }

        private bool TablaAtencionesExiste()
        {
            DataTable resultado = Consultar("SELECT CASE WHEN OBJECT_ID('dbo.Xperticia360Atencion', 'U') IS NOT NULL AND COL_LENGTH('dbo.Xperticia360Atencion', 'Estado') IS NOT NULL THEN 1 ELSE 0 END AS Listo");
            return resultado.Rows.Count > 0 && Convert.ToInt32(resultado.Rows[0]["Listo"]) == 1;
        }

        private DataTable ObtenerAtenciones(bool aplicarFiltro)
        {
            string consulta = @"SELECT a.Id, a.FechaAtencion, a.TipoAtencion, a.Comentario,
                    a.ArchivoNombre, a.ArchivoRuta,
                    ISNULL(NULLIF(a.Estado, ''), 'EN_SEGUIMIENTO') AS Estado,
                    ISNULL(NULLIF(u.usu_nombre, ''), 'Usuario no disponible') AS UsuarioNombre,
                    ISNULL(NULLIF(fp.Area, ''), ISNULL(NULLIF(t.descripcion, ''), 'Sin área')) AS UsuarioArea
                FROM Xperticia360Atencion a
                LEFT JOIN Usuario u ON u.usu_secuencial = a.UsuarioId
                LEFT JOIN Administrativo_FichaPersonal fp ON fp.UsuarioId = u.usu_secuencial
                LEFT JOIN USUARIOTIPO t ON t.idTipoUsuario = u.tipoUsuario
                WHERE a.ClienteId=@clienteId";
            SqlParameter[] parametros;
            if (aplicarFiltro && !String.IsNullOrWhiteSpace(ddlFiltroHistorial.SelectedValue))
            {
                consulta += " AND a.TipoAtencion=@tipo";
                parametros = new[] { new SqlParameter("@clienteId", ClienteActual), new SqlParameter("@tipo", ddlFiltroHistorial.SelectedValue) };
            }
            else
                parametros = new[] { new SqlParameter("@clienteId", ClienteActual) };
            return Consultar(consulta + " ORDER BY a.FechaAtencion DESC, a.Id DESC", parametros);
        }

        private void CargarAtenciones()
        {
            DataTable atenciones = ObtenerAtenciones(true);
            rptHistorial.DataSource = atenciones;
            rptHistorial.DataBind();
            lblSinHistorial.Visible = atenciones.Rows.Count == 0;

            DataTable resumen = ObtenerAtenciones(false);
            gvResumen.DataSource = resumen;
            gvResumen.DataBind();
        }

        protected void txtBusquedaCliente_SelectedIndexChanged(object sender, RadComboBoxSelectedIndexChangedEventArgs e)
        {
            int clienteId;
            if (int.TryParse(txtBusquedaCliente.SelectedValue, out clienteId) && clienteId > 0)
                MostrarCliente(clienteId);
            else
                MostrarVacio();
        }

        protected void ddlFiltroHistorial_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (ClienteActual > 0) CargarAtenciones();
        }

        protected void btnGuardar_Click(object sender, EventArgs e)
        {
            if (ClienteActual <= 0)
            {
                MostrarMensaje("Seleccione un cliente antes de registrar una atención.", false);
                return;
            }
            if (String.IsNullOrWhiteSpace(ddlTipoAtencion.SelectedValue) || String.IsNullOrWhiteSpace(txtComentario.Text))
            {
                MostrarMensaje("El tipo de atención y el comentario son obligatorios.", false);
                return;
            }
            if (txtComentario.Text.Trim().Length > 2000)
            {
                MostrarMensaje("El comentario no puede superar los 2.000 caracteres.", false);
                return;
            }

            string nombreArchivo = null;
            string rutaArchivo = null;
            string tipoArchivo = null;
            int? tamanoArchivo = null;
            string rutaFisica = null;
            try
            {
                if (fuAdjunto.HasFile)
                {
                    ValidarAdjunto();
                    string extension = Path.GetExtension(fuAdjunto.FileName).ToLowerInvariant();
                    nombreArchivo = Path.GetFileName(fuAdjunto.FileName);
                    string nombreSeguro = Guid.NewGuid().ToString("N") + extension;
                    string carpeta = Server.MapPath("~/Uploads/Xperticia360");
                    Directory.CreateDirectory(carpeta);
                    rutaFisica = Path.Combine(carpeta, nombreSeguro);
                    rutaArchivo = "~/Uploads/Xperticia360/" + nombreSeguro;
                    tipoArchivo = fuAdjunto.PostedFile.ContentType;
                    tamanoArchivo = fuAdjunto.PostedFile.ContentLength;
                    fuAdjunto.SaveAs(rutaFisica);
                }

                using (SqlConnection conexion = new SqlConnection(connectionString))
                using (SqlCommand comando = new SqlCommand(@"INSERT INTO Xperticia360Atencion
                    (ClienteId, UsuarioId, FechaAtencion, TipoAtencion, Estado, Comentario, ArchivoNombre, ArchivoRuta, ArchivoTipo, ArchivoTamanoBytes)
                    VALUES (@clienteId, @usuarioId, GETDATE(), @tipo, @estado, @comentario, @archivoNombre, @archivoRuta, @archivoTipo, @archivoTamano)", conexion))
                {
                    comando.Parameters.AddWithValue("@clienteId", ClienteActual);
                    comando.Parameters.AddWithValue("@usuarioId", UsuarioActual);
                    comando.Parameters.AddWithValue("@tipo", ddlTipoAtencion.SelectedValue.Trim());
                    comando.Parameters.AddWithValue("@estado", ddlEstado.SelectedValue);
                    comando.Parameters.AddWithValue("@comentario", txtComentario.Text.Trim());
                    comando.Parameters.AddWithValue("@archivoNombre", (object)nombreArchivo ?? DBNull.Value);
                    comando.Parameters.AddWithValue("@archivoRuta", (object)rutaArchivo ?? DBNull.Value);
                    comando.Parameters.AddWithValue("@archivoTipo", (object)tipoArchivo ?? DBNull.Value);
                    comando.Parameters.AddWithValue("@archivoTamano", (object)tamanoArchivo ?? DBNull.Value);
                    conexion.Open();
                    comando.ExecuteNonQuery();
                }

                txtComentario.Text = String.Empty;
                ddlTipoAtencion.SelectedIndex = 0;
                ddlEstado.SelectedValue = "EN_SEGUIMIENTO";
                MostrarCliente(ClienteActual);
                MostrarMensaje("La atención fue registrada correctamente.", true);
            }
            catch (Exception ex)
            {
                if (!String.IsNullOrEmpty(rutaFisica) && File.Exists(rutaFisica)) File.Delete(rutaFisica);
                MostrarMensaje("No fue posible registrar la atención. " + HttpUtility.HtmlEncode(ex.Message), false);
            }
        }

        private void ValidarAdjunto()
        {
            if (fuAdjunto.PostedFile.ContentLength <= 0) throw new InvalidOperationException("El archivo adjunto está vacío.");
            if (fuAdjunto.PostedFile.ContentLength > 10 * 1024 * 1024) throw new InvalidOperationException("El archivo adjunto supera el límite de 10 MB.");
            string extension = Path.GetExtension(fuAdjunto.FileName).ToLowerInvariant();
            if (!ExtensionesPermitidas.Contains(extension)) throw new InvalidOperationException("El tipo de archivo adjunto no está permitido.");
        }

        protected void btnLimpiar_Click(object sender, EventArgs e)
        {
            txtBusquedaCliente.ClearSelection();
            txtBusquedaCliente.Text = String.Empty;
            MostrarVacio();
            pnlMensaje.Visible = false;
        }

        protected void btnExportar_Click(object sender, EventArgs e)
        {
            if (ClienteActual <= 0)
            {
                MostrarMensaje("Seleccione un cliente antes de exportar el historial.", false);
                return;
            }
            DataTable datos = ObtenerAtenciones(false);
            StringBuilder csv = new StringBuilder();
            csv.AppendLine("Fecha;Usuario;Tipo de atención;Comentario;Estado;Archivo adjunto");
            foreach (DataRow fila in datos.Rows)
                csv.Append(EscapeCsv(Convert.ToDateTime(fila["FechaAtencion"]).ToString("dd/MM/yyyy HH:mm"))).Append(';')
                    .Append(EscapeCsv(Convert.ToString(fila["UsuarioNombre"]))).Append(';')
                    .Append(EscapeCsv(Convert.ToString(fila["TipoAtencion"]))).Append(';')
                    .Append(EscapeCsv(Convert.ToString(fila["Comentario"]))).Append(';')
                    .Append(EscapeCsv(EstadoTexto(fila["Estado"]))).Append(';')
                    .Append(EscapeCsv(Convert.ToString(fila["ArchivoNombre"]))).AppendLine();
            Response.Clear();
            Response.ContentType = "text/csv";
            Response.ContentEncoding = Encoding.UTF8;
            Response.AddHeader("Content-Disposition", "attachment; filename=historial-xperticia-" + ClienteActual + ".csv");
            Response.BinaryWrite(Encoding.UTF8.GetPreamble());
            Response.Write(csv.ToString());
            HttpContext.Current.ApplicationInstance.CompleteRequest();
        }

        private void MostrarMensaje(string mensaje, bool exitoso)
        {
            pnlMensaje.CssClass = "x360-message " + (exitoso ? "x360-message-ok" : "x360-message-error");
            pnlMensaje.Controls.Clear();
            pnlMensaje.Controls.Add(new Literal { Text = mensaje });
            pnlMensaje.Visible = true;
        }

        private static string TextoOmitido(object valor, string alterno)
        {
            string texto = Convert.ToString(valor);
            return String.IsNullOrWhiteSpace(texto) ? alterno : texto;
        }

        protected string Encode(object valor) { return HttpUtility.HtmlEncode(Convert.ToString(valor)); }
        protected string Iniciales(object valor)
        {
            string[] partes = Convert.ToString(valor).Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            return String.Concat(partes.Take(2).Select(p => p.Substring(0, 1))).ToUpperInvariant();
        }
        protected string FormatearFecha(object valor) { return Convert.ToDateTime(valor).ToString("dd MMM yyyy - HH:mm", new CultureInfo("es-EC")); }
        protected string EstadoTexto(object valor) { return String.Equals(Convert.ToString(valor), "RESUELTO", StringComparison.OrdinalIgnoreCase) ? "Resuelto" : "En seguimiento"; }
        protected string ClaseEstado(object valor) { return "x360-status " + (String.Equals(Convert.ToString(valor), "RESUELTO", StringComparison.OrdinalIgnoreCase) ? "x360-status-resuelto" : "x360-status-seguimiento"); }
        protected string Atributo(object valor) { return HttpUtility.HtmlAttributeEncode(Convert.ToString(valor)); }
        protected string RutaArchivo(object valor)
        {
            string ruta = Convert.ToString(valor);
            return String.IsNullOrWhiteSpace(ruta) ? String.Empty : ResolveUrl(ruta);
        }
        protected string ComentarioCorto(object valor)
        {
            string comentario = Convert.ToString(valor);
            return Encode(comentario.Length > 80 ? comentario.Substring(0, 80) + "..." : comentario);
        }
        private static string EscapeCsv(string valor) { return "\"" + (valor ?? String.Empty).Replace("\"", "\"\"").Replace("\r", " ").Replace("\n", " ") + "\""; }
    }
}
