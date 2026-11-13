using System;
using System.Collections.Generic;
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
using AspxMvc.Clases;
using OfficeOpenXml;
using Telerik.Web.UI;

namespace AspxMvc.GestionTributaria
{
    public partial class Xperticia360 : Page
    {
        private readonly string connectionString = ConfigurationManager.ConnectionStrings["DB_9AE444_facturacionAvConnectionString"].ConnectionString;
        private readonly CobranzaDataAccess cobranzaDataAccess = new CobranzaDataAccess();
        private static readonly string[] ExtensionesPermitidas = { ".pdf", ".doc", ".docx", ".xls", ".xlsx", ".jpg", ".jpeg", ".png", ".zip" };

        private int ClienteActual
        {
            get { return ViewState["ClienteActual"] == null ? 0 : Convert.ToInt32(ViewState["ClienteActual"]); }
            set { ViewState["ClienteActual"] = value; }
        }

        protected int ClienteActualId
        {
            get { return ClienteActual; }
        }

        private string FiltroLineaServicios
        {
            get { return Convert.ToString(ViewState["FiltroLineaServicios"]); }
            set { ViewState["FiltroLineaServicios"] = value ?? String.Empty; }
        }

        private bool descargaGenerada;

        private int PaginaDocumentos
        {
            get { return ViewState["PaginaDocumentos"] == null ? 0 : (int)ViewState["PaginaDocumentos"]; }
            set { ViewState["PaginaDocumentos"] = value; }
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
            pnlDocumentosCliente.Attributes.Remove("data-x360-open");
            if (!IsPostBack)
            {
                CargarTiposDeAtencion();
                CargarEstados();
                int idClienteQS = 0;
                if (!string.IsNullOrEmpty(Request.QueryString["idCliente"]))
                    int.TryParse(Request.QueryString["idCliente"], out idClienteQS);
                else if (!string.IsNullOrEmpty(Request.QueryString["nhcl"]))
                    int.TryParse(Request.QueryString["nhcl"], out idClienteQS);

                if (idClienteQS > 0)
                    MostrarCliente(idClienteQS);
                else
                    MostrarVacio();
            }
        }

        protected override void Render(HtmlTextWriter writer)
        {
            if (!descargaGenerada)
                base.Render(writer);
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
            ddlTipoAtencion.Items.Add(new ListItem("Llamada de seguimiento", "Llamada de seguimiento"));
            ddlTipoAtencion.Items.Add(new ListItem("Seguimiento de cobranza", "Seguimiento de cobranza"));
            ddlTipoAtencion.Items.Add(new ListItem("Revisión de servicios activos", "Revisión de servicios activos"));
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
            FiltroLineaServicios = String.Empty;
            pnlClienteInfo.Visible = false;
            pnlResumenCliente.Visible = false;
            pnlResumenDashboard.Visible = false;
            pnlServiciosTramitesCliente.Visible = false;
            pnlCotizacionesCliente.Visible = false;
            pnlPagosCobranzaCliente.Visible = false;
            pnlDocumentosCliente.Visible = false;
            PaginaDocumentos = 0;
            pnlNavegacionCliente.Visible = false;
            pnlAvisoCliente.Visible = false;
            pnlHistorial.Visible = false;
            pnlAgregarComentario.Visible = false;
            pnlResumen.Visible = false;
            pnlInstruccion.Visible = true;
            btnExportarPdf.Visible = false;
            btnExportarExcel.Visible = false;
        }

        private void MostrarCliente(int clienteId)
        {
            if (ClienteActual != clienteId)
            {
                FiltroLineaServicios = String.Empty;
                PaginaDocumentos = 0;
                pnlDocumentosCliente.Attributes.Remove("data-x360-open");
            }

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
            CargarCotizacionesCliente(clienteId);
            CargarPagosCobranzaCliente(clienteId);
            CargarDocumentosCliente();

            pnlClienteInfo.Visible = true;
            pnlResumenCliente.Visible = true;
            pnlResumenDashboard.Visible = true;
            pnlServiciosTramitesCliente.Visible = true;
            pnlCotizacionesCliente.Visible = true;
            pnlPagosCobranzaCliente.Visible = true;
            pnlDocumentosCliente.Visible = true;
            pnlNavegacionCliente.Visible = true;
            pnlAvisoCliente.Visible = true;
            pnlHistorial.Visible = true;
            pnlAgregarComentario.Visible = true;
            pnlResumen.Visible = true;
            pnlInstruccion.Visible = false;
            btnExportarPdf.Visible = true;
            btnExportarExcel.Visible = true;
            CargarFiltroHistorial();
            CargarAtenciones();
        }

        private void CargarDocumentosCliente()
        {
            var documentos = Cliente360DocumentosService.Listar(ClienteActual, UsuarioActual, PaginaDocumentos);
            foreach (string columna in new[] { "TipoVisible", "NombreVisible", "VentaVisible", "ProcesoVisible", "ServicioVisible", "OrigenVisible", "VistaUrl" })
                documentos.Columns.Add(columna, typeof(string));
            foreach (DataRow fila in documentos.Rows)
            {
                string origen = Convert.ToString(fila["Origen"]);
                string nombre = Convert.ToString(fila["Nombre"]);
                fila["TipoVisible"] = Convert.ToString(fila["Tipo"]).Replace('_', ' ');
                fila["NombreVisible"] = string.IsNullOrWhiteSpace(nombre) ? Path.GetFileName(Convert.ToString(fila["Ruta"]).Replace('\\', '/')) : nombre;
                bool tieneVenta = fila["VentaId"] != DBNull.Value;
                string proceso = Convert.ToString(fila["Proceso"]).Trim();
                string servicio = Convert.ToString(fila["Servicio"]).Trim();
                fila["VentaVisible"] = tieneVenta ? "Venta #" + fila["VentaId"] : "Documento del cliente";
                fila["ProcesoVisible"] = proceso.Length > 0 ? proceso : (tieneVenta ? "Sin proceso registrado" : "Sin venta vinculada");
                fila["ServicioVisible"] = servicio.Length > 0 ? servicio : (tieneVenta ? "Sin servicio registrado" : "Sin venta vinculada");
                fila["OrigenVisible"] = origen == "GESTION" ? (Convert.ToString(fila["Tipo"]) == "Formulario 104 original" ? "Análisis de arrastre" : "Gestión de Cliente 360") : origen == "EXPEDIENTE" ? "Expediente de devolución"
                    : origen == "DEVOLUCION_GESTION" ? "Gestión de devolución" : origen == "CONTRATO" ? "Contrato"
                    : origen == "COBRANZA" || origen == "COBRO_VALIDACION" ? "Cobranza" : origen == "LIQUIDACION" ? "Liquidación"
                    : origen == "CRM" ? "CRM Comercial" : origen == "SERVICIO_CLIENTE" ? "Servicio al Cliente"
                    : origen == "PAQUETE" ? "Paquete de facturación" : origen == "ARRASTRE" ? "Análisis de arrastre" : "Servicio electrónico";
                fila["VistaUrl"] = ResolveUrl(Cliente360DocumentosService.CrearEnlace(ClienteActual, UsuarioActual, origen, Convert.ToInt64(fila["DocumentoId"])));
            }
            rptDocumentosCliente.DataSource = documentos;
            rptDocumentosCliente.DataBind();
            lblDocumentosCliente.Text = Server.HtmlEncode(lblNombreCliente.Text) + " · Cliente #" + ClienteActual;
            int total = documentos.Rows.Count == 0 ? 0 : Convert.ToInt32(documentos.Rows[0]["TotalRegistros"]);
            lblSinDocumentosCliente.Visible = documentos.Rows.Count == 0;
            lblPaginaDocumentos.Text = total == 0 ? "Sin documentos" : "Página " + (PaginaDocumentos + 1) + " · " + total + " registros";
            btnDocumentosAnterior.Enabled = PaginaDocumentos > 0;
            btnDocumentosSiguiente.Enabled = (PaginaDocumentos + 1) * Cliente360DocumentosService.TamanoPagina < total;
        }

        protected void ActualizarDocumentos_Click(object sender, EventArgs e)
        {
            PaginaDocumentos = 0;
            MostrarDocumentosCliente();
        }

        protected void CambiarPaginaDocumentos_Click(object sender, EventArgs e)
        {
            PaginaDocumentos = Math.Max(0, PaginaDocumentos + Convert.ToInt32(((Button)sender).CommandArgument));
            MostrarDocumentosCliente();
        }

        private void MostrarDocumentosCliente()
        {
            if (ClienteActual <= 0) return;
            CargarDocumentosCliente();
            pnlDocumentosCliente.Attributes["data-x360-open"] = "1";
        }

        private void CargarResumenCliente(int clienteId, int totalAtenciones)
        {
            DataTable indicadores = Consultar(@"SELECT
                (SELECT COUNT(*) FROM GTCLIENTEPERIODSERV p WHERE p.idCliente=@clienteId AND p.estado=1) AS ServiciosActivos,
                (SELECT COUNT(*) FROM GTCLIENTESSERVICIOS s WHERE s.idCliente=@clienteId AND ISNULL(s.estado,'') <> 'ELIMINADO' AND UPPER(LTRIM(RTRIM(ISNULL(s.estado,'')))) <> 'COTIZACION') AS TramitesProceso,
                ISNULL((SELECT SUM(ISNULL(s.total,ISNULL(s.valor,0))) FROM GTCLIENTESSERVICIOS s WHERE s.idCliente=@clienteId AND ISNULL(s.estado,'') <> 'ELIMINADO' AND UPPER(LTRIM(RTRIM(ISNULL(s.estado,'')))) <> 'COTIZACION'),0) AS Facturado,
                ISNULL((SELECT SUM(CASE
                    WHEN ISNULL(s.total,ISNULL(s.valor,0)) <= ISNULL(s.anticipo,0) + ISNULL(pagosSistema.MontoPagado,0) + ISNULL(pagosCobranza.MontoPagado,0)
                        THEN ISNULL(s.total,ISNULL(s.valor,0))
                    ELSE ISNULL(s.anticipo,0) + ISNULL(pagosSistema.MontoPagado,0) + ISNULL(pagosCobranza.MontoPagado,0)
                END)
                FROM GTCLIENTESSERVICIOS s
                OUTER APPLY (SELECT SUM(ISNULL(p.pago,0)) AS MontoPagado FROM GTPAGOSERVICIOS p WHERE p.idServicio=s.sec AND ISNULL(p.estado,'') <> 'ELIMINADO') pagosSistema
                OUTER APPLY (SELECT SUM(ISNULL(cp.MontoPagado,0)) AS MontoPagado FROM CobranzaDocumento d INNER JOIN CobranzaPago cp ON cp.IdDocumentoCartera=d.IdDocumentoCartera WHERE d.OrigenDocumento='GTCLIENTESSERVICIOS' AND d.IdOrigen=s.sec AND ISNULL(cp.Estado,'REGISTRADO') NOT IN ('ANULADO','ELIMINADO')) pagosCobranza
                WHERE s.idCliente=@clienteId AND ISNULL(s.estado,'') <> 'ELIMINADO' AND UPPER(LTRIM(RTRIM(ISNULL(s.estado,'')))) <> 'COTIZACION'),0) AS Pagado",
                new SqlParameter("@clienteId", clienteId));

            DataRow fila = indicadores.Rows[0];
            decimal facturado = Convert.ToDecimal(fila["Facturado"]);
            decimal pagado = Convert.ToDecimal(fila["Pagado"]);
            lblServiciosActivos.Text = Convert.ToString(fila["ServiciosActivos"]);
            lblTramitesProceso.Text = Convert.ToString(fila["TramitesProceso"]);
            lblAtencionesResumen.Text = totalAtenciones.ToString(CultureInfo.InvariantCulture);
            lblServiciosActivosDashboard.Text = lblServiciosActivos.Text;
            lblTramitesProcesoDashboard.Text = lblTramitesProceso.Text;
            lblAtencionesResumenDashboard.Text = lblAtencionesResumen.Text;
            lblTotalFacturado.Text = facturado.ToString("C2", new CultureInfo("es-EC"));
            lblTotalPagado.Text = pagado.ToString("C2", new CultureInfo("es-EC"));
            decimal pendiente = Math.Max(0m, facturado - pagado);
            lblSaldoPendiente.Text = pendiente.ToString("C2", new CultureInfo("es-EC"));
            lblPendienteCobro.Text = pendiente.ToString("C2", new CultureInfo("es-EC"));
            lblSaldoPendienteDashboard.Text = lblSaldoPendiente.Text;
            lblTotalFacturadoDashboard.Text = lblTotalFacturado.Text;
            lblTotalPagadoDashboard.Text = lblTotalPagado.Text;
            lblPendienteCobroDashboard.Text = lblPendienteCobro.Text;

            DataTable servicios = Consultar(@"SELECT * FROM (
                    SELECT ISNULL(NULLIF(gs.descripcion,''),'Servicio') AS Servicio,
                        'TRÁMITE' AS Tipo,
                        COALESCE(NULLIF(NULLIF(NULLIF(UPPER(LTRIM(RTRIM(CONVERT(varchar(100),gl.descripcion)))),'SIN LINEA'),'SIN LÍNEA'),''), NULLIF(NULLIF(NULLIF(UPPER(LTRIM(RTRIM(CONVERT(varchar(100),gs.linea)))),'SIN LINEA'),'SIN LÍNEA'),''), CASE
                            WHEN UPPER(ISNULL(gs.descripcion,'')) LIKE '%LEGAL%' OR UPPER(ISNULL(gs.descripcion,'')) LIKE '%CONTRATO%' OR UPPER(ISNULL(gs.descripcion,'')) LIKE '%DEMANDA%' THEN 'LEGALES'
                            WHEN UPPER(ISNULL(gs.descripcion,'')) LIKE '%CONTABIL%' OR UPPER(ISNULL(gs.descripcion,'')) LIKE '%IGUALACION%' THEN 'CONTABILIDAD'
                            WHEN UPPER(ISNULL(gs.descripcion,'')) LIKE '%LABORAL%' OR UPPER(ISNULL(gs.descripcion,'')) LIKE '%IESS%' OR UPPER(ISNULL(gs.descripcion,'')) LIKE '%NOMINA%' OR UPPER(ISNULL(gs.descripcion,'')) LIKE '%FINIQUITO%' OR UPPER(ISNULL(gs.descripcion,'')) LIKE '%DECIMOS%' OR UPPER(ISNULL(gs.descripcion,'')) LIKE '%ROLES%' THEN 'LABORAL'
                            WHEN UPPER(ISNULL(gs.descripcion,'')) LIKE '%MUNICIP%' OR UPPER(ISNULL(gs.descripcion,'')) LIKE '%LUAE%' OR UPPER(ISNULL(gs.descripcion,'')) LIKE '%PATENTE%' OR UPPER(ISNULL(gs.descripcion,'')) LIKE '%PRESCRIPCION%' THEN 'MUNICIPAL'
                            WHEN UPPER(ISNULL(gs.descripcion,'')) LIKE '%CAPACITACION%' OR UPPER(ISNULL(gs.descripcion,'')) LIKE '%PREIMPRESA%' OR UPPER(ISNULL(gs.descripcion,'')) LIKE '%DOMICILIO%' THEN 'COMPLEMENTARIOS'
                            WHEN UPPER(ISNULL(gs.descripcion,'')) LIKE '%IVA%' OR UPPER(ISNULL(gs.descripcion,'')) LIKE '%RUC%' OR UPPER(ISNULL(gs.descripcion,'')) LIKE '%RENTA%' OR UPPER(ISNULL(gs.descripcion,'')) LIKE '%TRIBUT%' OR UPPER(ISNULL(gs.descripcion,'')) LIKE '%DECLARACION%' OR UPPER(ISNULL(gs.descripcion,'')) LIKE '%ANEXO%' OR UPPER(ISNULL(gs.descripcion,'')) LIKE '%HERENCIA%' OR UPPER(ISNULL(gs.descripcion,'')) LIKE '%FIRMA ELECTRONICA%' THEN 'TRIBUTARIA'
                            ELSE 'OTROS' END) AS Linea,
                        ISNULL(NULLIF(cs.estado,''),'EN PROCESO') AS Estado,
                        COALESCE(NULLIF(LTRIM(RTRIM(ISNULL(cs.mes,'') + CASE WHEN ISNULL(cs.anio,'')='' THEN '' ELSE ' ' + cs.anio END)),''),'Sin período') AS Periodo,
                        ISNULL(ip.descripcion,'Ocasional') AS Periodicidad,
                        ISNULL(cs.Tarifa,ISNULL(cs.valor,0)) AS Honorarios,
                        COALESCE(cs.fechaAnalisis,cs.FechaEntrega,cs.FechaVenta,cs.fechaRegistro) AS Fecha,
                        ISNULL(cs.total,ISNULL(cs.valor,0)) AS Valor,
                        CASE WHEN ISNULL(cs.total,ISNULL(cs.valor,0)) > ISNULL(cs.anticipo,0) + ISNULL(pagosSistema.MontoPagado,0) + ISNULL(pagosCobranza.MontoPagado,0) THEN ISNULL(cs.total,ISNULL(cs.valor,0))-ISNULL(cs.anticipo,0)-ISNULL(pagosSistema.MontoPagado,0)-ISNULL(pagosCobranza.MontoPagado,0) ELSE 0 END AS Saldo,
                        ISNULL(NULLIF(cs.proceso,''),'') AS NumeroProceso,
                        ISNULL(NULLIF(cs.estadoAprobado,''),'Pendiente') AS EstadoSolicitud,
                        COALESCE(NULLIF(vendedorCliente.idUsuario,0), NULLIF(usuarioCliente.usu_secuencial,0), NULLIF(clienteActual.idVendedor,0), 0) AS VendedorId,
                        COALESCE(NULLIF(usuarioCliente.usu_nombre,''), NULLIF(vendedorCliente.nombre,''),'') AS VendedorNombre
                    FROM GTCLIENTESSERVICIOS cs
                    LEFT JOIN GTSERVICIOS gs ON gs.idServicio=cs.idServicio
                    LEFT JOIN GTSERVICIOSLINEA gl ON gl.idLinea=gs.linea
                    LEFT JOIN GTIVAPERIODICIDAD ip ON ip.idPeriodicidad=cs.periodicidad
                    LEFT JOIN CLIENTES clienteActual ON clienteActual.codCliente=cs.idCliente
                    LEFT JOIN VENDEDOR vendedorCliente ON clienteActual.idVendedor=vendedorCliente.sec OR clienteActual.idVendedor=vendedorCliente.idUsuario
                    LEFT JOIN Usuario usuarioCliente ON usuarioCliente.usu_secuencial=ISNULL(vendedorCliente.idUsuario,clienteActual.idVendedor)
                    OUTER APPLY (SELECT SUM(ISNULL(p.pago,0)) AS MontoPagado FROM GTPAGOSERVICIOS p WHERE p.idServicio=cs.sec AND ISNULL(p.estado,'') <> 'ELIMINADO') pagosSistema
                    OUTER APPLY (SELECT SUM(ISNULL(cp.MontoPagado,0)) AS MontoPagado FROM CobranzaDocumento d INNER JOIN CobranzaPago cp ON cp.IdDocumentoCartera=d.IdDocumentoCartera WHERE d.OrigenDocumento='GTCLIENTESSERVICIOS' AND d.IdOrigen=cs.sec AND ISNULL(cp.Estado,'REGISTRADO') NOT IN ('ANULADO','ELIMINADO')) pagosCobranza
                    WHERE cs.idCliente=@clienteId AND ISNULL(cs.estado,'') <> 'ELIMINADO'
                      AND UPPER(LTRIM(RTRIM(ISNULL(cs.estado,'')))) <> 'COTIZACION'
                    UNION ALL
                    SELECT ISNULL(NULLIF(gs.descripcion,''),'Servicio periódico') AS Servicio,
                        'SERVICIO' AS Tipo,
                        COALESCE(NULLIF(NULLIF(NULLIF(UPPER(LTRIM(RTRIM(CONVERT(varchar(100),gl.descripcion)))),'SIN LINEA'),'SIN LÍNEA'),''), NULLIF(NULLIF(NULLIF(UPPER(LTRIM(RTRIM(CONVERT(varchar(100),gs.linea)))),'SIN LINEA'),'SIN LÍNEA'),''), CASE
                            WHEN UPPER(ISNULL(gs.descripcion,'')) LIKE '%LEGAL%' OR UPPER(ISNULL(gs.descripcion,'')) LIKE '%CONTRATO%' OR UPPER(ISNULL(gs.descripcion,'')) LIKE '%DEMANDA%' THEN 'LEGALES'
                            WHEN UPPER(ISNULL(gs.descripcion,'')) LIKE '%CONTABIL%' OR UPPER(ISNULL(gs.descripcion,'')) LIKE '%IGUALACION%' THEN 'CONTABILIDAD'
                            WHEN UPPER(ISNULL(gs.descripcion,'')) LIKE '%LABORAL%' OR UPPER(ISNULL(gs.descripcion,'')) LIKE '%IESS%' OR UPPER(ISNULL(gs.descripcion,'')) LIKE '%NOMINA%' OR UPPER(ISNULL(gs.descripcion,'')) LIKE '%FINIQUITO%' OR UPPER(ISNULL(gs.descripcion,'')) LIKE '%DECIMOS%' OR UPPER(ISNULL(gs.descripcion,'')) LIKE '%ROLES%' THEN 'LABORAL'
                            WHEN UPPER(ISNULL(gs.descripcion,'')) LIKE '%MUNICIP%' OR UPPER(ISNULL(gs.descripcion,'')) LIKE '%LUAE%' OR UPPER(ISNULL(gs.descripcion,'')) LIKE '%PATENTE%' OR UPPER(ISNULL(gs.descripcion,'')) LIKE '%PRESCRIPCION%' THEN 'MUNICIPAL'
                            WHEN UPPER(ISNULL(gs.descripcion,'')) LIKE '%CAPACITACION%' OR UPPER(ISNULL(gs.descripcion,'')) LIKE '%PREIMPRESA%' OR UPPER(ISNULL(gs.descripcion,'')) LIKE '%DOMICILIO%' THEN 'COMPLEMENTARIOS'
                            WHEN UPPER(ISNULL(gs.descripcion,'')) LIKE '%IVA%' OR UPPER(ISNULL(gs.descripcion,'')) LIKE '%RUC%' OR UPPER(ISNULL(gs.descripcion,'')) LIKE '%RENTA%' OR UPPER(ISNULL(gs.descripcion,'')) LIKE '%TRIBUT%' OR UPPER(ISNULL(gs.descripcion,'')) LIKE '%DECLARACION%' OR UPPER(ISNULL(gs.descripcion,'')) LIKE '%ANEXO%' OR UPPER(ISNULL(gs.descripcion,'')) LIKE '%HERENCIA%' OR UPPER(ISNULL(gs.descripcion,'')) LIKE '%FIRMA ELECTRONICA%' THEN 'TRIBUTARIA'
                            ELSE 'OTROS' END) AS Linea,
                        'ACTIVO' AS Estado,
                        COALESCE(CONVERT(varchar(10),ps.fechaInicioServicio,103),'Sin período') AS Periodo,
                        ISNULL(ip.descripcion,'Periódico') AS Periodicidad,
                        CAST(0 AS decimal(18,2)) AS Honorarios,
                        COALESCE(ps.fechaInicioServicio,ps.fechaRegistro) AS Fecha,
                        CAST(0 AS decimal(18,2)) AS Valor,
                        CAST(0 AS decimal(18,2)) AS Saldo,
                        '' AS NumeroProceso,
                        'Activo' AS EstadoSolicitud,
                        COALESCE(NULLIF(vendedorCliente.idUsuario,0), NULLIF(usuarioCliente.usu_secuencial,0), NULLIF(clienteActual.idVendedor,0), 0) AS VendedorId,
                        COALESCE(NULLIF(usuarioCliente.usu_nombre,''), NULLIF(vendedorCliente.nombre,''),'') AS VendedorNombre
                    FROM GTCLIENTEPERIODSERV ps
                    LEFT JOIN GTSERVICIOS gs ON gs.idServicio=ps.idServicio
                    LEFT JOIN GTSERVICIOSLINEA gl ON gl.idLinea=gs.linea
                    LEFT JOIN GTIVAPERIODICIDAD ip ON ip.idPeriodicidad=ps.idPeriodicidad
                    LEFT JOIN CLIENTES clienteActual ON clienteActual.codCliente=ps.idCliente
                    LEFT JOIN VENDEDOR vendedorCliente ON clienteActual.idVendedor=vendedorCliente.sec OR clienteActual.idVendedor=vendedorCliente.idUsuario
                    LEFT JOIN Usuario usuarioCliente ON usuarioCliente.usu_secuencial=ISNULL(vendedorCliente.idUsuario,clienteActual.idVendedor)
                    WHERE ps.idCliente=@clienteId AND ps.estado=1
                ) resumen ORDER BY Fecha DESC", new SqlParameter("@clienteId", clienteId));
            DataTable serviciosResumen = servicios.Clone();
            for (int i = 0; i < servicios.Rows.Count && i < 5; i++) serviciosResumen.ImportRow(servicios.Rows[i]);
            rptServiciosActivos.DataSource = serviciosResumen;
            rptServiciosActivos.DataBind();
            rptServiciosResumen.DataSource = serviciosResumen;
            rptServiciosResumen.DataBind();
            ConfigurarFiltrosServicios(servicios);
            DataTable serviciosDetalle = servicios.Clone();
            foreach (DataRow servicio in servicios.Rows)
            {
                if (String.IsNullOrEmpty(FiltroLineaServicios) || String.Equals(NormalizarLineaServicio(servicio["Linea"]), FiltroLineaServicios, StringComparison.OrdinalIgnoreCase))
                    serviciosDetalle.ImportRow(servicio);
            }
            rptServiciosDetalle.DataSource = serviciosDetalle;
            rptServiciosDetalle.DataBind();
            lblServiciosDetalleTotal.Text = serviciosDetalle.Rows.Count.ToString(CultureInfo.InvariantCulture);
            lblSinServiciosActivos.Visible = servicios.Rows.Count == 0;
            lblSinServiciosDetalle.Visible = serviciosDetalle.Rows.Count == 0;
            CargarAlertasCliente(clienteId, servicios);
        }

        private void CargarCotizacionesCliente(int clienteId)
        {
            DataTable cotizaciones = Consultar(@"SELECT
                    COALESCE(NULLIF(LTRIM(RTRIM(cs.proceso)),''), NULLIF(LTRIM(RTRIM(cs.NumCotizacion)),''), 'Sin número') AS Numero,
                    COALESCE(NULLIF(UPPER(LTRIM(RTRIM(CONVERT(varchar(100), gl.descripcion)))),''),
                             NULLIF(UPPER(LTRIM(RTRIM(CONVERT(varchar(100), gs.linea)))),''),
                             'SIN LÍNEA') AS Linea,
                    ISNULL(NULLIF(gs.descripcion,''),'Servicio') AS Servicio,
                    COALESCE(NULLIF(LTRIM(RTRIM(ISNULL(cs.mes,'') + CASE WHEN ISNULL(cs.anio,'')='' THEN '' ELSE ' ' + cs.anio END)),''),'Sin período') AS Periodo,
                    ISNULL(ip.descripcion,'Ocasional') AS Tipo,
                    COALESCE(cs.FechaVenta, cs.fechaRegistro) AS Fecha,
                    ISNULL(cs.total, ISNULL(cs.valor,0)) AS Valor,
                    ISNULL(NULLIF(cs.estado,''),'COTIZACION') AS Estado,
                    ISNULL(NULLIF(cs.estadoAprobado,''), ISNULL(NULLIF(cs.aprobacion,''),'Pendiente')) AS Aprobacion
                FROM GTCLIENTESSERVICIOS cs
                LEFT JOIN GTSERVICIOS gs ON gs.idServicio=cs.idServicio
                LEFT JOIN GTSERVICIOSLINEA gl ON gl.idLinea=gs.linea
                LEFT JOIN GTIVAPERIODICIDAD ip ON ip.idPeriodicidad=cs.periodicidad
                WHERE cs.idCliente=@clienteId
                  AND UPPER(LTRIM(RTRIM(ISNULL(cs.estado,''))))='COTIZACION'
                ORDER BY cs.sec DESC", new SqlParameter("@clienteId", clienteId));

            rptCotizacionesCliente.DataSource = cotizaciones;
            rptCotizacionesCliente.DataBind();
            lblCotizacionesDetalleTotal.Text = cotizaciones.Rows.Count.ToString(CultureInfo.InvariantCulture);
            lblSinCotizacionesCliente.Visible = cotizaciones.Rows.Count == 0;
        }

        private void CargarPagosCobranzaCliente(int clienteId)
        {
            DataTable documentos = cobranzaDataAccess.ObtenerEstadoCuenta(clienteId);
            decimal totalPendiente = 0m;
            int vencidos = 0;

            foreach (DataRow documento in documentos.Rows)
            {
                decimal saldo;
                if (Decimal.TryParse(Convert.ToString(documento["SaldoPendiente"]), out saldo)) totalPendiente += saldo;

                int diasMora;
                if (Int32.TryParse(Convert.ToString(documento["DiasMora"]), out diasMora) && diasMora > 0) vencidos++;
            }

            rptPagosCobranzaCliente.DataSource = documentos;
            rptPagosCobranzaCliente.DataBind();
            lblPagosCobranzaCliente.Text = lblNombreCliente.Text;
            lblPagosCobranzaTotal.Text = documentos.Rows.Count.ToString(CultureInfo.InvariantCulture);
            lblPagosCobranzaPendiente.Text = totalPendiente.ToString("C2", new CultureInfo("es-EC"));
            lblPagosCobranzaVencidos.Text = vencidos.ToString(CultureInfo.InvariantCulture);
            lblSinPagosCobranzaCliente.Visible = documentos.Rows.Count == 0;
        }

        private void ConfigurarFiltrosServicios(DataTable servicios)
        {
            LinkButton[] botones = { lnkFiltroServiciosTodos, lnkFiltroServiciosTributaria, lnkFiltroServiciosLegales, lnkFiltroServiciosContabilidad, lnkFiltroServiciosLaboral, lnkFiltroServiciosMunicipal, lnkFiltroServiciosComplementarios, lnkFiltroServiciosOtros };
            string[] lineas = { String.Empty, "TRIBUTARIA", "LEGALES", "CONTABILIDAD", "LABORAL", "MUNICIPAL", "COMPLEMENTARIOS", "OTROS" };
            for (int i = 0; i < botones.Length; i++)
            {
                bool existe = i == 0 || servicios.AsEnumerable().Any(r => String.Equals(NormalizarLineaServicio(r["Linea"]), lineas[i], StringComparison.OrdinalIgnoreCase));
                botones[i].Visible = existe;
                botones[i].CssClass = "x360-services-filter" + (String.Equals(FiltroLineaServicios, lineas[i], StringComparison.OrdinalIgnoreCase) ? " is-active" : String.Empty);
            }
        }

        private static string NormalizarLineaServicio(object valor)
        {
            string linea = Convert.ToString(valor).Trim().ToUpperInvariant();
            if (linea.StartsWith("LEGAL")) return "LEGALES";
            if (linea.StartsWith("TRIBUT")) return "TRIBUTARIA";
            if (linea.StartsWith("CONTAB")) return "CONTABILIDAD";
            if (linea.StartsWith("COMPLEMENT")) return "COMPLEMENTARIOS";
            return linea;
        }

        private void CargarAlertasCliente(int clienteId, DataTable servicios)
        {
            DataTable alertas = new DataTable();
            alertas.Columns.Add("Clase");
            alertas.Columns.Add("Icono");
            alertas.Columns.Add("Titulo");
            alertas.Columns.Add("Detalle");
            alertas.Columns.Add("Accion");
            alertas.Columns.Add("TipoGestion");
            alertas.Columns.Add("Destino");
            alertas.Columns.Add("ClienteId", typeof(int));
            alertas.Columns.Add("VendedorId", typeof(int));
            alertas.Columns.Add("VendedorNombre");
            alertas.Columns.Add("Mensaje");
            alertas.Columns.Add("DocumentoId", typeof(int));

            DataTable documentos = cobranzaDataAccess.ObtenerDocumentosPendientesPago(clienteId, true);
            foreach (DataRow documento in documentos.Rows)
            {
                string saldo = Convert.ToDecimal(documento["SaldoPendiente"]).ToString("C2", new CultureInfo("es-EC"));
                string detalle = Convert.ToString(documento["Servicio"]) + " · Proceso " + Convert.ToString(documento["NumeroDocumento"]);
                AgregarAlerta(alertas, "x360-summary-alert-warning", "fa-money", "Cobro pendiente por " + saldo,
                    detalle, "Registrar cobro", "Seguimiento de cobranza", "registro-pagos", clienteId,
                    documentoId: Convert.ToInt32(documento["IdDocumentoCartera"]));
            }

            foreach (DataRow servicio in servicios.Rows)
            {
                DateTime fecha;
                string estado = Convert.ToString(servicio["Estado"]);
                if (EsEstadoFinal(estado) || !DateTime.TryParse(Convert.ToString(servicio["Fecha"]), out fecha)) continue;
                int dias = (DateTime.Today - fecha.Date).Days;
                if (dias < 8) continue;
                string nombreServicio = Convert.ToString(servicio["Servicio"]);
                int vendedorId;
                Int32.TryParse(Convert.ToString(servicio["VendedorId"]), out vendedorId);
                string vendedorNombre = Convert.ToString(servicio["VendedorNombre"]);
                string mensaje = "Por favor, verifique el estado del trámite " + nombreServicio + " del cliente " + lblNombreCliente.Text + ".";
                AgregarAlerta(alertas, "x360-summary-alert-warning", "fa-clock-o", "Trámite sin actualización", nombreServicio + " requiere revisión; última actualización hace " + dias + " días.", "Informar a cobranza", "Revisión de servicios activos", "informar-cobranza", clienteId, vendedorId, vendedorNombre, mensaje);
                break;
            }

            // Temporalmente desactivada: se conserva la lógica para reactivarla cuando sea aprobada.
            const bool alertasContratoHabilitadas = false;
            if (alertasContratoHabilitadas) CargarAlertasContrato(clienteId, alertas);

            DataTable seguimientos = Consultar(@"SELECT TOP 1 TipoAtencion, FechaAtencion
                FROM Xperticia360Atencion
                WHERE ClienteId=@clienteId AND ISNULL(Estado,'EN_SEGUIMIENTO')='EN_SEGUIMIENTO'
                ORDER BY FechaAtencion ASC", new SqlParameter("@clienteId", clienteId));
            if (seguimientos.Rows.Count > 0)
            {
                DateTime fecha;
                if (DateTime.TryParse(Convert.ToString(seguimientos.Rows[0]["FechaAtencion"]), out fecha) && (DateTime.Today - fecha.Date).Days >= 3)
                    AgregarAlerta(alertas, "x360-summary-alert-info", "fa-refresh", "Seguimiento pendiente", Convert.ToString(seguimientos.Rows[0]["TipoAtencion"]) + " requiere una nueva gestión.", "Registrar gestión", "Llamada de seguimiento");
            }

            rptAlertasCliente.DataSource = alertas;
            rptAlertasCliente.DataBind();
            lblSinAlertasCliente.Visible = alertas.Rows.Count == 0;
        }

        private void CargarAlertasContrato(int clienteId, DataTable alertas)
        {
            DataTable columnas = Consultar("SELECT CASE WHEN COL_LENGTH('dbo.GTCLIENTESSERVICIOS','ContratoFirmado') IS NOT NULL AND COL_LENGTH('dbo.GTCLIENTESSERVICIOS','ContratoArchivoRuta') IS NOT NULL THEN 1 ELSE 0 END AS Disponible");
            if (columnas.Rows.Count == 0 || Convert.ToInt32(columnas.Rows[0]["Disponible"]) == 0) return;

            DataTable contratos = Consultar(@"SELECT ISNULL(gs.descripcion,'Servicio') AS Servicio,
                    ISNULL(cs.ContratoFirmado,0) AS Firmado,
                    ISNULL(cs.ContratoArchivoRuta,'') AS Ruta
                FROM GTCLIENTESSERVICIOS cs
                LEFT JOIN GTSERVICIOS gs ON gs.idServicio=cs.idServicio
                WHERE cs.idCliente=@clienteId AND ISNULL(cs.estado,'') <> 'ELIMINADO'",
                new SqlParameter("@clienteId", clienteId));

            string contratoFirmado = null;
            foreach (DataRow contrato in contratos.Rows)
            {
                string servicio = Convert.ToString(contrato["Servicio"]);
                if (!AspxMvc.ContratoServicios.RequiereContrato(servicio)) continue;
                bool firmado = Convert.ToBoolean(contrato["Firmado"]) && !String.IsNullOrWhiteSpace(Convert.ToString(contrato["Ruta"]));
                if (!firmado)
                {
                    AgregarAlerta(alertas, "x360-summary-alert-warning", "fa-file-text-o", "Contrato pendiente de firma", servicio + " requiere cargar el contrato firmado para continuar el proceso.", "Ver trámite", "Revisión de servicios activos");
                    return;
                }
                if (contratoFirmado == null) contratoFirmado = servicio;
            }

            if (contratoFirmado != null)
                AgregarAlerta(alertas, "x360-summary-alert-success", "fa-check", "Contrato firmado correctamente", "El contrato de " + contratoFirmado + " está cargado y habilitado para el proceso de cobro.", "Ver trámite", "Revisión de servicios activos");
        }

        private static bool EsEstadoFinal(string estado)
        {
            string valor = (estado ?? String.Empty).ToUpperInvariant();
            return valor.Contains("FINALIZ") || valor.Contains("PROCESAD") || valor.Contains("CERRAD") || valor.Contains("ELIMINAD");
        }

        private static void AgregarAlerta(DataTable alertas, string clase, string icono, string titulo, string detalle, string accion, string tipoGestion, string destino = "", int clienteId = 0, int vendedorId = 0, string vendedorNombre = "", string mensaje = "", int documentoId = 0)
        {
            DataRow alerta = alertas.NewRow();
            alerta["Clase"] = clase;
            alerta["Icono"] = icono;
            alerta["Titulo"] = titulo;
            alerta["Detalle"] = detalle;
            alerta["Accion"] = accion;
            alerta["TipoGestion"] = tipoGestion;
            alerta["Destino"] = destino;
            alerta["ClienteId"] = clienteId;
            alerta["VendedorId"] = vendedorId;
            alerta["VendedorNombre"] = vendedorNombre;
            alerta["Mensaje"] = mensaje;
            alerta["DocumentoId"] = documentoId;
            alertas.Rows.Add(alerta);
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
                    CASE WHEN a.UsuarioId = 0 THEN 'Sistema'
                         ELSE ISNULL(NULLIF(u.usu_nombre, ''), 'Usuario no disponible') END AS UsuarioNombre,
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
            DataTable ultimasGestiones = resumen.Clone();
            for (int i = 0; i < resumen.Rows.Count && i < 4; i++) ultimasGestiones.ImportRow(resumen.Rows[i]);
            rptUltimasGestiones.DataSource = ultimasGestiones;
            rptUltimasGestiones.DataBind();
        }

        protected void txtBusquedaCliente_SelectedIndexChanged(object sender, RadComboBoxSelectedIndexChangedEventArgs e)
        {
            int clienteId;
            if (int.TryParse(txtBusquedaCliente.SelectedValue, out clienteId) && clienteId > 0)
            {
                FiltroLineaServicios = String.Empty;
                MostrarCliente(clienteId);
            }
            else
                MostrarVacio();
        }

        protected void lnkFiltroServicios_Click(object sender, EventArgs e)
        {
            LinkButton boton = sender as LinkButton;
            FiltroLineaServicios = boton == null ? String.Empty : boton.CommandArgument;
            if (ClienteActual > 0)
            {
                MostrarCliente(ClienteActual);
                pnlServiciosTramitesCliente.Attributes["data-x360-open"] = "1";
            }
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

        protected void btnExportarExcel_Click(object sender, EventArgs e)
        {
            if (!ValidarClienteParaReporte()) return;

            DataTable cliente = ObtenerClienteReporte();
            DataTable servicios = ObtenerServiciosReporte();
            DataTable atenciones = ObtenerAtenciones(false);
            using (ExcelPackage paquete = new ExcelPackage())
            {
                var resumen = paquete.Workbook.Worksheets.Add("Cliente");
                resumen.Cells["A1"].Value = "REPORTE CLIENTE 360";
                resumen.Cells["A3"].Value = "Cliente";
                resumen.Cells["B3"].Value = cliente.Rows[0]["Nombre"];
                resumen.Cells["A4"].Value = "Identificación";
                resumen.Cells["B4"].Value = cliente.Rows[0]["Identificacion"];
                resumen.Cells["A5"].Value = "Correo";
                resumen.Cells["B5"].Value = cliente.Rows[0]["Correo"];
                resumen.Cells["A6"].Value = "Teléfono";
                resumen.Cells["B6"].Value = cliente.Rows[0]["Telefono"];
                resumen.Cells["A7"].Value = "Dirección";
                resumen.Cells["B7"].Value = cliente.Rows[0]["Direccion"];
                resumen.Cells["A9"].Value = "Total facturado";
                resumen.Cells["B9"].Value = lblTotalFacturado.Text;
                resumen.Cells["A10"].Value = "Total pagado";
                resumen.Cells["B10"].Value = lblTotalPagado.Text;
                resumen.Cells["A11"].Value = "Pendiente de cobro";
                resumen.Cells["B11"].Value = lblPendienteCobro.Text;
                resumen.Cells.AutoFitColumns();

                var hojaServicios = paquete.Workbook.Worksheets.Add("Servicios");
                hojaServicios.Cells["A1"].LoadFromDataTable(servicios, true);
                hojaServicios.Cells.AutoFitColumns();
                var hojaGestiones = paquete.Workbook.Worksheets.Add("Gestiones");
                hojaGestiones.Cells["A1"].LoadFromDataTable(atenciones, true);
                hojaGestiones.Cells.AutoFitColumns();

                DescargarArchivo(paquete.GetAsByteArray(), "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                    "cliente-360-" + ClienteActual + ".xlsx");
            }
        }

        protected void btnExportarPdf_Click(object sender, EventArgs e)
        {
            if (!ValidarClienteParaReporte()) return;

            DataRow cliente = ObtenerClienteReporte().Rows[0];
            DataTable servicios = ObtenerServiciosReporte();
            DataTable atenciones = ObtenerAtenciones(false);
            List<string> lineas = new List<string>();
            AgregarLineaPdf(lineas, "REPORTE CLIENTE 360");
            AgregarLineaPdf(lineas, "Fecha de emisión: " + DateTime.Now.ToString("dd/MM/yyyy HH:mm"));
            AgregarLineaPdf(lineas, "");
            AgregarLineaPdf(lineas, "DATOS DEL CLIENTE");
            AgregarLineaPdf(lineas, "Cliente: " + Convert.ToString(cliente["Nombre"]));
            AgregarLineaPdf(lineas, "Identificación: " + Convert.ToString(cliente["Identificacion"]));
            AgregarLineaPdf(lineas, "Correo: " + Convert.ToString(cliente["Correo"]));
            AgregarLineaPdf(lineas, "Teléfono: " + Convert.ToString(cliente["Telefono"]));
            AgregarLineaPdf(lineas, "Dirección: " + Convert.ToString(cliente["Direccion"]));
            AgregarLineaPdf(lineas, "Total facturado: " + lblTotalFacturado.Text + " | Total pagado: "
                + lblTotalPagado.Text + " | Pendiente: " + lblPendienteCobro.Text);
            AgregarLineaPdf(lineas, "");
            AgregarLineaPdf(lineas, "SERVICIOS Y TRÁMITES");
            foreach (DataRow servicio in servicios.Rows)
                AgregarLineaPdf(lineas, FormatearFechaReporte(servicio["Fecha"]) + " | " + Convert.ToString(servicio["Servicio"])
                    + " | " + Convert.ToString(servicio["Estado"]) + " | Valor: " + Moneda(servicio["Valor"])
                    + " | Saldo: " + Moneda(servicio["Saldo"]));
            if (servicios.Rows.Count == 0) AgregarLineaPdf(lineas, "Sin servicios registrados.");
            AgregarLineaPdf(lineas, "");
            AgregarLineaPdf(lineas, "GESTIONES");
            foreach (DataRow atencion in atenciones.Rows)
            {
                AgregarLineaPdf(lineas, FormatearFechaReporte(atencion["FechaAtencion"]) + " | "
                    + Convert.ToString(atencion["TipoAtencion"]) + " | " + EstadoTexto(atencion["Estado"])
                    + " | " + Convert.ToString(atencion["UsuarioNombre"]));
                AgregarLineaPdf(lineas, "  " + Convert.ToString(atencion["Comentario"]));
            }
            if (atenciones.Rows.Count == 0) AgregarLineaPdf(lineas, "Sin gestiones registradas.");

            DescargarArchivo(CrearPdfTexto(lineas), "application/pdf", "cliente-360-" + ClienteActual + ".pdf");
        }

        private bool ValidarClienteParaReporte()
        {
            if (ClienteActual > 0 && ObtenerClienteReporte().Rows.Count > 0) return true;
            MostrarMensaje("Seleccione un cliente antes de generar el reporte.", false);
            return false;
        }

        private DataTable ObtenerClienteReporte()
        {
            return Consultar(@"SELECT nombreRazonSocial AS Nombre, numeroIdentificacion AS Identificacion,
                    ISNULL(correo, '') AS Correo,
                    COALESCE(NULLIF(celular, ''), NULLIF(telefonoConvencional, ''), '') AS Telefono,
                    ISNULL(direccion, '') AS Direccion
                FROM CLIENTES WHERE codCliente=@clienteId",
                new SqlParameter("@clienteId", ClienteActual));
        }

        private DataTable ObtenerServiciosReporte()
        {
            return Consultar(@"SELECT ISNULL(gs.descripcion, 'Servicio') AS Servicio,
                    ISNULL(NULLIF(cs.estado, ''), 'EN PROCESO') AS Estado,
                    COALESCE(cs.fechaAnalisis, cs.FechaEntrega, cs.FechaVenta, cs.fechaRegistro) AS Fecha,
                    COALESCE(NULLIF(LTRIM(RTRIM(ISNULL(cs.mes, '') + CASE WHEN ISNULL(cs.anio, '')='' THEN '' ELSE ' ' + cs.anio END)), ''), 'Sin período') AS Periodo,
                    ISNULL(cs.total, ISNULL(cs.valor, 0)) AS Valor,
                    CASE WHEN ISNULL(cs.total, ISNULL(cs.valor,0)) > ISNULL(cs.anticipo,0) + ISNULL(pagos.MontoPagado,0) + ISNULL(cobros.MontoPagado,0)
                         THEN ISNULL(cs.total,ISNULL(cs.valor,0))-ISNULL(cs.anticipo,0)-ISNULL(pagos.MontoPagado,0)-ISNULL(cobros.MontoPagado,0) ELSE 0 END AS Saldo
                FROM GTCLIENTESSERVICIOS cs
                LEFT JOIN GTSERVICIOS gs ON gs.idServicio=cs.idServicio
                OUTER APPLY (SELECT SUM(ISNULL(p.pago,0)) AS MontoPagado FROM GTPAGOSERVICIOS p WHERE p.idServicio=cs.sec AND ISNULL(p.estado,'') <> 'ELIMINADO') pagos
                OUTER APPLY (SELECT SUM(ISNULL(cp.MontoPagado,0)) AS MontoPagado FROM CobranzaDocumento d INNER JOIN CobranzaPago cp ON cp.IdDocumentoCartera=d.IdDocumentoCartera WHERE d.OrigenDocumento='GTCLIENTESSERVICIOS' AND d.IdOrigen=cs.sec AND ISNULL(cp.Estado,'REGISTRADO') NOT IN ('ANULADO','ELIMINADO')) cobros
                WHERE cs.idCliente=@clienteId AND ISNULL(cs.estado,'') <> 'ELIMINADO'
                  AND UPPER(LTRIM(RTRIM(ISNULL(cs.estado,'')))) <> 'COTIZACION'
                ORDER BY cs.sec DESC",
                new SqlParameter("@clienteId", ClienteActual));
        }

        private void DescargarArchivo(byte[] contenido, string tipo, string nombre)
        {
            if (contenido == null || contenido.Length == 0)
                throw new InvalidOperationException("No fue posible generar el archivo solicitado.");

            Response.Clear();
            Response.ClearHeaders();
            Response.BufferOutput = true;
            Response.ContentType = tipo;
            Response.Cache.SetCacheability(HttpCacheability.NoCache);
            Response.Cache.SetNoStore();
            Response.AddHeader("Content-Disposition", "attachment; filename=\"" + nombre.Replace("\"", String.Empty) + "\"");
            Response.AddHeader("Content-Length", contenido.Length.ToString(CultureInfo.InvariantCulture));
            Response.OutputStream.Write(contenido, 0, contenido.Length);
            descargaGenerada = true;
            HttpContext.Current.ApplicationInstance.CompleteRequest();
        }

        private static string FormatearFechaReporte(object valor)
        {
            DateTime fecha;
            return DateTime.TryParse(Convert.ToString(valor), out fecha) ? fecha.ToString("dd/MM/yyyy HH:mm") : "Sin fecha";
        }

        private static void AgregarLineaPdf(List<string> lineas, string texto)
        {
            texto = (texto ?? string.Empty).Replace("\r", " ").Replace("\n", " ").TrimEnd();
            if (texto.Length == 0) { lineas.Add(string.Empty); return; }
            const int ancho = 92;
            while (texto.Length > ancho)
            {
                int corte = texto.LastIndexOf(' ', ancho);
                if (corte < 1) corte = ancho;
                lineas.Add(texto.Substring(0, corte).Trim());
                texto = texto.Substring(corte).TrimStart();
            }
            lineas.Add(texto);
        }

        private static byte[] CrearPdfTexto(List<string> lineas)
        {
            const int lineasPorPagina = 50;
            List<List<string>> paginas = new List<List<string>>();
            for (int i = 0; i < lineas.Count; i += lineasPorPagina)
                paginas.Add(lineas.Skip(i).Take(lineasPorPagina).ToList());
            if (paginas.Count == 0) paginas.Add(new List<string> { "Reporte sin datos." });

            Encoding codificacion = Encoding.GetEncoding(1252);
            int fuenteId = 3 + paginas.Count * 2;
            byte[][] objetos = new byte[fuenteId + 1][];
            objetos[1] = codificacion.GetBytes("<< /Type /Catalog /Pages 2 0 R >>");
            string hijos = string.Join(" ", Enumerable.Range(0, paginas.Count).Select(i => (3 + i * 2) + " 0 R"));
            objetos[2] = codificacion.GetBytes("<< /Type /Pages /Kids [" + hijos + "] /Count " + paginas.Count + " >>");
            for (int i = 0; i < paginas.Count; i++)
            {
                int paginaId = 3 + i * 2;
                int contenidoId = paginaId + 1;
                objetos[paginaId] = codificacion.GetBytes("<< /Type /Page /Parent 2 0 R /MediaBox [0 0 612 792] /Resources << /Font << /F1 " + fuenteId + " 0 R >> >> /Contents " + contenidoId + " 0 R >>");
                StringBuilder contenido = new StringBuilder("BT\n/F1 10 Tf\n45 755 Td\n13 TL\n");
                foreach (string linea in paginas[i])
                    contenido.Append('(').Append(EscaparPdf(linea)).Append(") Tj\nT*\n");
                contenido.Append("ET");
                byte[] flujo = codificacion.GetBytes(contenido.ToString());
                objetos[contenidoId] = Combinar(codificacion.GetBytes("<< /Length " + flujo.Length + " >>\nstream\n"), flujo, codificacion.GetBytes("\nendstream"));
            }
            objetos[fuenteId] = codificacion.GetBytes("<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica /Encoding /WinAnsiEncoding >>");

            using (MemoryStream salida = new MemoryStream())
            {
                EscribirPdf(salida, codificacion, "%PDF-1.4\n");
                long[] posiciones = new long[objetos.Length];
                for (int i = 1; i < objetos.Length; i++)
                {
                    posiciones[i] = salida.Position;
                    EscribirPdf(salida, codificacion, i + " 0 obj\n");
                    salida.Write(objetos[i], 0, objetos[i].Length);
                    EscribirPdf(salida, codificacion, "\nendobj\n");
                }
                long inicioXref = salida.Position;
                EscribirPdf(salida, codificacion, "xref\n0 " + objetos.Length + "\n0000000000 65535 f \n");
                for (int i = 1; i < objetos.Length; i++)
                    EscribirPdf(salida, codificacion, posiciones[i].ToString("D10", CultureInfo.InvariantCulture) + " 00000 n \n");
                EscribirPdf(salida, codificacion, "trailer\n<< /Size " + objetos.Length + " /Root 1 0 R >>\nstartxref\n" + inicioXref + "\n%%EOF");
                return salida.ToArray();
            }
        }

        private static string EscaparPdf(string texto)
        {
            return (texto ?? string.Empty).Replace("\\", "\\\\").Replace("(", "\\(").Replace(")", "\\)");
        }

        private static byte[] Combinar(params byte[][] partes)
        {
            int tamano = partes.Sum(a => a.Length);
            byte[] resultado = new byte[tamano];
            int posicion = 0;
            foreach (byte[] parte in partes) { System.Buffer.BlockCopy(parte, 0, resultado, posicion, parte.Length); posicion += parte.Length; }
            return resultado;
        }

        private static void EscribirPdf(Stream destino, Encoding codificacion, string texto)
        {
            byte[] datos = codificacion.GetBytes(texto);
            destino.Write(datos, 0, datos.Length);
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
        protected string JavaScript(object valor) { return HttpUtility.JavaScriptStringEncode(Convert.ToString(valor)); }
        protected string Iniciales(object valor)
        {
            string[] partes = Convert.ToString(valor).Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            return String.Concat(partes.Take(2).Select(p => p.Substring(0, 1))).ToUpperInvariant();
        }
        protected string FormatearFecha(object valor)
        {
            DateTime fecha;
            return DateTime.TryParse(Convert.ToString(valor), out fecha) ? fecha.ToString("dd MMM yyyy - HH:mm", new CultureInfo("es-EC")) : "Sin fecha";
        }
        protected string Moneda(object valor)
        {
            decimal monto;
            return Decimal.TryParse(Convert.ToString(valor), out monto) ? monto.ToString("C2", new CultureInfo("es-EC")) : "$0,00";
        }
        protected string EstadoTexto(object valor) { return String.Equals(Convert.ToString(valor), "RESUELTO", StringComparison.OrdinalIgnoreCase) ? "Resuelto" : "En seguimiento"; }
        protected string ClaseEstado(object valor) { return "x360-status " + (String.Equals(Convert.ToString(valor), "RESUELTO", StringComparison.OrdinalIgnoreCase) ? "x360-status-resuelto" : "x360-status-seguimiento"); }
        protected string ClaseIconoGestion(object valor)
        {
            string tipo = Convert.ToString(valor).ToUpperInvariant();
            if (tipo.Contains("LLAMADA")) return "x360-gestion-icon-phone";
            if (tipo.Contains("COBRANZA")) return "x360-gestion-icon-money";
            if (tipo.Contains("REVIS")) return "x360-gestion-icon-review";
            if (tipo.Contains("CONSULTA")) return "x360-gestion-icon-help";
            if (tipo.Contains("REPORTE")) return "x360-gestion-icon-report";
            if (tipo.Contains("TRIBUT")) return "x360-gestion-icon-tax";
            return "x360-gestion-icon-other";
        }
        protected string SimboloGestion(object valor)
        {
            string tipo = Convert.ToString(valor).ToUpperInvariant();
            if (tipo.Contains("LLAMADA")) return "☎";
            if (tipo.Contains("COBRANZA")) return "$";
            if (tipo.Contains("REVIS")) return "⌕";
            if (tipo.Contains("CONSULTA")) return "?";
            if (tipo.Contains("REPORTE")) return "▤";
            if (tipo.Contains("TRIBUT")) return "§";
            return "•";
        }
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
