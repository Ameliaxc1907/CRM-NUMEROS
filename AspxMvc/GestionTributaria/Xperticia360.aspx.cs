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
using System.Web.Script.Serialization;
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

        private const int TamanoPaginaHistorial = 5;

        private int PaginaHistorial
        {
            get { return ViewState["PaginaHistorial"] == null ? 0 : (int)ViewState["PaginaHistorial"]; }
            set { ViewState["PaginaHistorial"] = Math.Max(0, value); }
        }

        private string VistaHistorial
        {
            get { return Convert.ToString(ViewState["VistaHistorial"]) == String.Empty ? "CONVERSACIONES" : Convert.ToString(ViewState["VistaHistorial"]); }
            set { ViewState["VistaHistorial"] = String.IsNullOrWhiteSpace(value) ? "CONVERSACIONES" : value; }
        }

        private bool MostrarAlertasResueltas
        {
            get { return ViewState["MostrarAlertasResueltas"] != null && (bool)ViewState["MostrarAlertasResueltas"]; }
            set { ViewState["MostrarAlertasResueltas"] = value; }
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
            pnlAgregarComentario.Attributes.Remove("data-x360-open");
            pnlCorregirInteraccion.Attributes.Remove("data-x360-open");
            pnlHistorialCambios.Attributes.Remove("data-x360-open");
            pnlTareaInteraccion.Attributes.Remove("data-x360-open");
            pnlPreferenciaModal.Attributes.Remove("data-x360-open");
            pnlAlertaModal.Attributes.Remove("data-x360-open");
            if (!IsPostBack)
            {
                CargarTiposDeAtencion();
                CargarEstados();
                CargarCatalogosInteraccion();
                int idClienteQS = 0;
                if (!string.IsNullOrEmpty(Request.QueryString["idCliente"]))
                    int.TryParse(Request.QueryString["idCliente"], out idClienteQS);
                else if (!string.IsNullOrEmpty(Request.QueryString["nhcl"]))
                    int.TryParse(Request.QueryString["nhcl"], out idClienteQS);

                if (idClienteQS > 0)
                {
                    MostrarCliente(idClienteQS);
                    string seccionQS = (Request.QueryString["seccion"] ?? string.Empty).Trim().ToLowerInvariant();
                    if (seccionQS == "gestiones" || seccionQS == "interacciones")
                        pnlAgregarComentario.Attributes["data-x360-open"] = "1";
                    else if (seccionQS == "documentos")
                        pnlDocumentosCliente.Attributes["data-x360-open"] = "1";
                }
                else
                    MostrarVacio();
            }
            else if (ClienteActual > 0)
            {
                AplicarAtributosVentasInteraccion(ClienteActual);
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
            ddlCorregirEstado.Items.Clear();
            ddlCorregirEstado.Items.Add(new ListItem("En seguimiento", "EN_SEGUIMIENTO"));
            ddlCorregirEstado.Items.Add(new ListItem("Resuelto", "RESUELTO"));
        }

        private void CargarCatalogosInteraccion()
        {
            foreach (var ddl in new[] { ddlCanalInteraccion, ddlCorregirCanal, ddlPrefCanal })
            {
                ddl.Items.Clear();
                ddl.Items.Add(new ListItem("Seleccione un canal", ""));
                ddl.Items.Add(new ListItem("WhatsApp", "WHATSAPP"));
                ddl.Items.Add(new ListItem("Llamada", "LLAMADA"));
                ddl.Items.Add(new ListItem("Reunión", "REUNION"));
                ddl.Items.Add(new ListItem("Correo electrónico", "CORREO"));
                ddl.Items.Add(new ListItem("Visita", "VISITA"));
                ddl.Items.Add(new ListItem("Otro", "OTRO"));
            }

            foreach (var ddl in new[] { ddlMotivoInteraccion, ddlCorregirMotivo })
            {
                ddl.Items.Clear();
                ddl.Items.Add(new ListItem("Seleccione un motivo", ""));
                ddl.Items.Add(new ListItem("Seguimiento general", "SEGUIMIENTO_GENERAL"));
                ddl.Items.Add(new ListItem("Cobranza", "COBRANZA"));
                ddl.Items.Add(new ListItem("Servicio o trámite", "SERVICIO_TRAMITE"));
                ddl.Items.Add(new ListItem("Consulta o soporte", "CONSULTA_SOPORTE"));
                ddl.Items.Add(new ListItem("Entrega de información", "ENTREGA_INFORMACION"));
                ddl.Items.Add(new ListItem("Documentos", "DOCUMENTOS"));
                ddl.Items.Add(new ListItem("Reclamo", "RECLAMO"));
                ddl.Items.Add(new ListItem("Otro", "OTRO"));
            }

            ddlFiltroCanal.Items.Clear();
            ddlFiltroCanal.Items.Add(new ListItem("Todos los canales", ""));
            foreach (ListItem it in ddlCanalInteraccion.Items)
                if (!String.IsNullOrEmpty(it.Value)) ddlFiltroCanal.Items.Add(new ListItem(it.Text, it.Value));

            ddlFiltroMotivo.Items.Clear();
            ddlFiltroMotivo.Items.Add(new ListItem("Todos los motivos", ""));
            foreach (ListItem it in ddlMotivoInteraccion.Items)
                if (!String.IsNullOrEmpty(it.Value)) ddlFiltroMotivo.Items.Add(new ListItem(it.Text, it.Value));

            ddlFiltroEstado.Items.Clear();
            ddlFiltroEstado.Items.Add(new ListItem("Todos los estados", ""));
            ddlFiltroEstado.Items.Add(new ListItem("En seguimiento", "EN_SEGUIMIENTO"));
            ddlFiltroEstado.Items.Add(new ListItem("Resuelto", "RESUELTO"));

            CargarCatalogoEtiquetasUI();
        }

        private void CargarCatalogoEtiquetasUI()
        {
            DataTable etiquetas = Cliente360EtiquetasService.ListarCatalogoActivas();
            cblEtiquetasInteraccion.Items.Clear();
            ddlFiltroEtiqueta.Items.Clear();
            ddlFiltroEtiqueta.Items.Add(new ListItem("Todas las etiquetas", ""));
            foreach (DataRow e in etiquetas.Rows)
            {
                string id = Convert.ToString(e["Id"]);
                string nom = Convert.ToString(e["Nombre"]);
                cblEtiquetasInteraccion.Items.Add(new ListItem(nom, id));
                ddlFiltroEtiqueta.Items.Add(new ListItem(nom, id));
            }
            lblSinEtiquetasCatalogo.Visible = cblEtiquetasInteraccion.Items.Count == 0;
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
            LimpiarControlesFiltroDocumentos();
            PaginaHistorial = 0;
            VistaHistorial = "CONVERSACIONES";
            pnlNavegacionCliente.Visible = false;
            pnlAvisoCliente.Visible = false;
            pnlHistorial.Visible = false;
            pnlAgregarComentario.Visible = false;
            pnlProximasAccionesCliente.Visible = false;
            pnlPreferenciasCliente.Visible = false;
            pnlAlertasManualesCliente.Visible = false;
            MostrarAlertasResueltas = false;
            pnlResumen.Visible = false;
            pnlInstruccion.Visible = true;
            btnExportarPdf.Visible = false;
            btnExportarExcel.Visible = false;
        }

        private void MostrarCliente(int clienteId)
        {
            bool clienteCambiado = ClienteActual != clienteId;
            if (clienteCambiado)
            {
                FiltroLineaServicios = String.Empty;
                PaginaDocumentos = 0;
                PaginaHistorial = 0;
                VistaHistorial = "CONVERSACIONES";
                LimpiarControlesFiltroHistorial();
                pnlDocumentosCliente.Attributes.Remove("data-x360-open");
            }

            if (!TablaAtencionesExiste())
            {
                MostrarVacio();
                MostrarMensaje("Falta configurar la tabla o el estado de las atenciones. Ejecute los scripts de Cliente 360 en la base de datos y vuelva a cargar la página.", false);
                return;
            }

            string colCategoriaSql = TieneColumnaCategoriaComercial()
                ? "ISNULL(c.categoriaComercial, '') AS CategoriaComercial,"
                : "CAST('' AS varchar(10)) AS CategoriaComercial,";
            string groupCategoriaSql = TieneColumnaCategoriaComercial()
                ? ", c.categoriaComercial"
                : string.Empty;

            DataTable cliente = Consultar(@"SELECT c.nombreRazonSocial, c.numeroIdentificacion,
                    " + colCategoriaSql + @"
                    ISNULL(c.correo, '') AS Correo,
                    COALESCE(NULLIF(c.celular, ''), NULLIF(c.telefonoConvencional, ''), 'Sin teléfono') AS Telefono,
                    COALESCE(NULLIF(c.direccion, ''), 'Sin dirección registrada') AS Direccion,
                    COUNT(a.Id) AS TotalAtenciones,
                    COUNT(DISTINCT a.UsuarioId) AS UsuariosDiferentes,
                    MAX(a.FechaAtencion) AS UltimaAtencion
                FROM CLIENTES c
                LEFT JOIN Xperticia360Atencion a ON a.ClienteId = c.codCliente
                WHERE c.codCliente = @clienteId AND c.estado = 'A'
                GROUP BY c.nombreRazonSocial, c.numeroIdentificacion, c.correo, c.celular, c.telefonoConvencional, c.direccion" + groupCategoriaSql,
                new SqlParameter("@clienteId", clienteId));

            if (cliente.Rows.Count == 0)
            {
                MostrarVacio();
                MostrarMensaje("No se encontró el cliente seleccionado.", false);
                return;
            }

            DataRow fila = cliente.Rows[0];
            ClienteActual = clienteId;
            string categoriaComercial = Convert.ToString(fila["CategoriaComercial"] ?? string.Empty).Trim().ToUpperInvariant();
            lblCategoriaComercial.Visible = !string.IsNullOrEmpty(categoriaComercial);
            lblCategoriaComercial.Text = lblCategoriaComercial.Visible
                ? "Categoría 2026: " + categoriaComercial
                : string.Empty;

            lblCategoriaComercialVigente.Visible = false;
            lblCategoriaComercialVigente.Text = string.Empty;
            try
            {
                var catVigente = Clases.CategoriaComercialService.CalcularCategoriaVigente(clienteId, DateTime.Today);
                if (catVigente != null && !string.IsNullOrEmpty(catVigente.Categoria))
                {
                    lblCategoriaComercialVigente.Visible = true;
                    lblCategoriaComercialVigente.Text = "Categoría vigente (" + catVigente.Anio + "): " + catVigente.Categoria;
                }
            }
            catch
            {
                // No bloquear Cliente 360 si falla el calculo de categoria vigente
                lblCategoriaComercialVigente.Visible = false;
            }
            lblNombreCliente.Text = Convert.ToString(fila["nombreRazonSocial"]);
            lblCedulaCliente.Text = Convert.ToString(fila["numeroIdentificacion"]);
            lblCorreo.Text = TextoOmitido(fila["Correo"], "Sin correo registrado");
            lblTelefono.Text = Convert.ToString(fila["Telefono"]);
            lblDireccion.Text = Convert.ToString(fila["Direccion"]);
            lblTotalAtenciones.Text = Convert.ToString(fila["TotalAtenciones"]);
            lblUsuariosDiferentes.Text = Convert.ToString(fila["UsuariosDiferentes"]);
            lblUltimaAtencion.Text = fila["UltimaAtencion"] == DBNull.Value ? "Sin registros" : Convert.ToDateTime(fila["UltimaAtencion"]).ToString("dd MMM yyyy", new CultureInfo("es-EC"));

            lblRefNombre.Text = "Sin referente";
            lblRefTipo.Text = string.Empty;
            lblRefTipo.Visible = false;
            lblRefFechas.Text = "No registrada";
            lblRefEstado.Text = "Sin referente";
            lblRefEstado.CssClass = "x360-ref-estado x360-ref-neutral";
            try
            {
                var refInfo = Clases.ReferidosRelacionesService.ObtenerResumenReferenteDeCliente(clienteId);
                if (refInfo != null)
                {
                    lblRefNombre.Text = Server.HtmlEncode(refInfo.ReferenteNombre);
                    if (refInfo.TieneReferente && !string.IsNullOrWhiteSpace(refInfo.TipoReferente) && refInfo.TipoReferente != "—")
                    {
                        lblRefTipo.Text = "(" + Server.HtmlEncode(refInfo.TipoReferente) + ")";
                        lblRefTipo.Visible = true;
                    }
                    string fIng = refInfo.FechaIngresoReferido.HasValue ? refInfo.FechaIngresoReferido.Value.ToString("dd/MM/yyyy") : "No registrada";
                    string fCad = refInfo.FechaCaducidadReferido.HasValue ? refInfo.FechaCaducidadReferido.Value.ToString("dd/MM/yyyy") : "No registrada";
                    lblRefFechas.Text = refInfo.TieneReferente || refInfo.FechaIngresoReferido.HasValue || refInfo.FechaCaducidadReferido.HasValue
                        ? (fIng + " / " + fCad)
                        : "No registrada";
                    lblRefEstado.Text = Server.HtmlEncode(refInfo.EstadoVigencia);
                    string estUpper = (refInfo.EstadoVigencia ?? string.Empty).Trim().ToUpperInvariant();
                    lblRefEstado.CssClass = estUpper == "VIGENTE"
                        ? "x360-ref-estado x360-ref-vigente"
                        : (estUpper == "CADUCADO" ? "x360-ref-estado x360-ref-caducado" : "x360-ref-estado x360-ref-neutral");
                }
            }
            catch
            {
                // No bloquear Cliente 360 si falla consulta informativa de referidos
            }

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
            pnlProximasAccionesCliente.Visible = true;
            pnlPreferenciasCliente.Visible = true;
            pnlAlertasManualesCliente.Visible = true;
            pnlResumen.Visible = true;
            pnlInstruccion.Visible = false;
            btnExportarPdf.Visible = true;
            btnExportarExcel.Visible = true;
            lblClienteFormulario.Text = Server.HtmlEncode(Convert.ToString(fila["nombreRazonSocial"]));
            lblAreaRegistro.Text = Server.HtmlEncode(ObtenerAreaUsuarioActual());
            if (clienteCambiado || ddlVentaInteraccion.Items.Count == 0)
            {
                CargarVentasYContactosInteraccion(clienteId);
                CargarSelectorDocumentosInteraccion(clienteId);
                CargarFiltrosAutorYVenta(clienteId);
            }
            if (clienteCambiado || String.IsNullOrWhiteSpace(hfOperacionId.Value))
                ReiniciarFormularioInteraccion();
            CargarFiltroHistorial();
            CargarAtenciones();
        }

        private DataTable catalogoDocsRequest;
        private int catalogoDocsClienteId;

        private DataTable ObtenerCatalogoDocsRequest(int clienteId)
        {
            if (catalogoDocsRequest == null || catalogoDocsClienteId != clienteId)
            {
                catalogoDocsRequest = Cliente360DocumentosService.ListarParaSelector(clienteId, UsuarioActual, 100);
                catalogoDocsClienteId = clienteId;
            }
            return catalogoDocsRequest;
        }

        private string CategoriaDocumentosActual
        {
            get { return Convert.ToString(ViewState["CategoriaDocumentos"] ?? "TODOS"); }
            set { ViewState["CategoriaDocumentos"] = string.IsNullOrWhiteSpace(value) ? "TODOS" : value; }
        }

        private void LimpiarControlesFiltroDocumentos()
        {
            CategoriaDocumentosActual = "TODOS";
            if (txtDocSearch != null) txtDocSearch.Text = string.Empty;
        }

        private FiltroDocumentosCliente ObtenerFiltroDocumentosActual()
        {
            return new FiltroDocumentosCliente
            {
                Categoria = CategoriaDocumentosActual,
                Busqueda = txtDocSearch == null ? string.Empty : txtDocSearch.Text.Trim()
            };
        }

        protected string ClaseTabCategoriaDocs(object codigoObj)
        {
            string codigo = Convert.ToString(codigoObj ?? string.Empty);
            return string.Equals(codigo, CategoriaDocumentosActual, StringComparison.OrdinalIgnoreCase)
                ? "x360-doc-cat-tab is-active"
                : "x360-doc-cat-tab";
        }

        protected static string ClasePillProcedenciaDoc(object procedenciaCodigoObj)
        {
            string codigo = Convert.ToString(procedenciaCodigoObj ?? string.Empty).ToUpperInvariant();
            if (codigo == "ASESOR") return "x360-doc-proc-pill is-asesor";
            if (codigo == "SISTEMA") return "x360-doc-proc-pill is-sistema";
            return "x360-doc-proc-pill is-unknown";
        }

        private void CargarCategoriasDocumentos()
        {
            var todas = Cliente360DocumentosService.ObtenerResumenCategorias(ClienteActual, UsuarioActual);
            var visibles = todas.Where(c => c.Codigo == "TODOS" || c.Cantidad > 0).ToList();
            if (!visibles.Any(c => string.Equals(c.Codigo, CategoriaDocumentosActual, StringComparison.OrdinalIgnoreCase)))
                CategoriaDocumentosActual = "TODOS";
            rptCategoriasDocs.DataSource = visibles;
            rptCategoriasDocs.DataBind();
        }

        private void CargarDocumentosCliente()
        {
            CargarCategoriasDocumentos();
            var filtro = ObtenerFiltroDocumentosActual();
            DataTable documentos;
            if (!filtro.TieneFiltros && PaginaDocumentos == 0)
            {
                DataTable origenCompleto = ObtenerCatalogoDocsRequest(ClienteActual);
                documentos = origenCompleto.Clone();
                for (int i = 0; i < origenCompleto.Rows.Count && i < Cliente360DocumentosService.TamanoPagina; i++)
                    documentos.ImportRow(origenCompleto.Rows[i]);
            }
            else
            {
                documentos = Cliente360DocumentosService.Listar(ClienteActual, UsuarioActual, PaginaDocumentos, filtro);
            }
            foreach (string columna in new[] { "TipoVisible", "NombreVisible", "VentaVisible", "ProcesoVisible", "ServicioVisible", "VistaUrl" })
                if (!documentos.Columns.Contains(columna))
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
                fila["VistaUrl"] = ResolveUrl(Cliente360DocumentosService.CrearEnlace(ClienteActual, UsuarioActual, origen, Convert.ToInt64(fila["DocumentoId"])));
            }
            rptDocumentosCliente.DataSource = documentos;
            rptDocumentosCliente.DataBind();
            lblDocumentosCliente.Text = Server.HtmlEncode(lblNombreCliente.Text) + " · Cliente #" + ClienteActual;
            int total = documentos.Rows.Count == 0 ? 0 : Convert.ToInt32(documentos.Rows[0]["TotalRegistros"]);
            ViewState["TotalDocsFiltrados"] = total;
            btnLimpiarFiltrosDocs.Visible = filtro.TieneFiltros;
            lblSinDocumentosCliente.Visible = documentos.Rows.Count == 0;
            lblSinDocumentosCliente.Text = filtro.TieneFiltros
                ? "No se encontraron documentos en la categoría o búsqueda seleccionada."
                : "Este cliente no tiene documentos registrados.";
            int totalPaginas = total == 0 ? 1 : (int)Math.Ceiling(total / (double)Cliente360DocumentosService.TamanoPagina);
            lblPaginaDocumentos.Text = total == 0 ? "Sin documentos" : "Página " + (PaginaDocumentos + 1) + " de " + totalPaginas + " · " + total + " registros";
            btnDocumentosAnterior.Enabled = PaginaDocumentos > 0;
            btnDocumentosSiguiente.Enabled = (PaginaDocumentos + 1) * Cliente360DocumentosService.TamanoPagina < total;
        }

        protected void rptCategoriasDocs_ItemCommand(object source, RepeaterCommandEventArgs e)
        {
            if (e.CommandName != "FiltrarCategoria") return;
            CategoriaDocumentosActual = Convert.ToString(e.CommandArgument);
            PaginaDocumentos = 0;
            MostrarDocumentosCliente();
        }

        protected void AplicarFiltrosDocumentos_Click(object sender, EventArgs e)
        {
            PaginaDocumentos = 0;
            MostrarDocumentosCliente();
        }

        protected void LimpiarFiltrosDocumentos_Click(object sender, EventArgs e)
        {
            LimpiarControlesFiltroDocumentos();
            PaginaDocumentos = 0;
            MostrarDocumentosCliente();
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

            Cliente360IndicadoresResumen indResumen = Cliente360ResumenService.ObtenerIndicadores(clienteId, 0);
            lblAtencionesResumenDashboard.Text = indResumen.Conversaciones.ToString(CultureInfo.InvariantCulture);
            lblEventosResumenDashboard.Text = String.Format("{0} sist. · {1} doc.", indResumen.EventosAutomaticos, indResumen.EventosDocumentales);
            lblCompromisosDashboard.Text = String.Format("{0} / {1}", indResumen.CompromisosVigentes, indResumen.CompromisosVencidos);
            lblAlertasAbiertasDashboard.Text = indResumen.AlertasTotales.ToString(CultureInfo.InvariantCulture);
            lblPreferenciasResumenDashboard.Text = indResumen.PreferenciasActivas.ToString(CultureInfo.InvariantCulture);
            ViewState["AlertasManualesAbiertas"] = indResumen.AlertasManualesAbiertas;

            CargarAccionesResumenPortada(clienteId);

            DataTable servicios = Consultar(@"SELECT * FROM (
                    SELECT cs.sec AS VentaId, cs.idCliente AS ClienteId, cs.idServicio AS ServicioId,
                        ISNULL(NULLIF(gs.descripcion,''),'Servicio') AS Servicio,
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
                        COALESCE(NULLIF(usuarioCliente.usu_nombre,''), NULLIF(vendedorCliente.nombre,''),'') AS VendedorNombre,
                        ISNULL(clienteActual.numeroIdentificacion,'') AS ClienteIdentificacion,
                        ISNULL(cs.asignacionUsuario,0) AS AsignacionUsuario,
                        ISNULL(cs.estadoProceso,0) AS EstadoProcesoId,
                        ISNULL(ep.descripcion,'') AS EstadoProcesoDesc,
                        ISNULL(od.Estado,'') AS OrdenEstado,
                        ISNULL(odg.Departamento,'') AS OrdenDepto,
                        ISNULL(odg.Etapa,'') AS OrdenEtapa,
                        ISNULL(odg.Aceptacion,'') AS OrdenAceptacion,
                        odg.FechaActualizacion AS OrdenFechaAct,
                        ISNULL(tram.estadoCrm,'') AS TramiteEstadoCrm,
                        ISNULL(tram.estadoSri,'') AS TramiteEstadoSri,
                        tram.fechaIngreso AS TramiteFechaIngreso,
                        ISNULL(ultDev.Movimiento,'') AS UltDevMov,
                        ingOdg.Fecha AS FechaIngresoOrden,
                        ingDev.Fecha AS FechaIngresoDev,
                        ultFlujo.fechaEmisor AS FechaFlujo,
                        cs.fechaAnalisis AS FechaAnalisis,
                        cs.FechaVenta AS FechaVenta,
                        cs.fechaRegistro AS FechaRegistro,
                        ISNULL(cs.EstadoBorradorDeclaracion,'') AS EstadoBorradorDeclaracion
                    FROM GTCLIENTESSERVICIOS cs
                    LEFT JOIN GTSERVICIOS gs ON gs.idServicio=cs.idServicio
                    LEFT JOIN GTSERVICIOSLINEA gl ON gl.idLinea=gs.linea
                    LEFT JOIN GTIVAPERIODICIDAD ip ON ip.idPeriodicidad=cs.periodicidad
                    LEFT JOIN gtestadoproceso ep ON ep.idEstadoProc=cs.estadoProceso
                    LEFT JOIN CLIENTES clienteActual ON clienteActual.codCliente=cs.idCliente
                    LEFT JOIN VENDEDOR vendedorCliente ON clienteActual.idVendedor=vendedorCliente.sec OR clienteActual.idVendedor=vendedorCliente.idUsuario
                    LEFT JOIN Usuario usuarioCliente ON usuarioCliente.usu_secuencial=ISNULL(vendedorCliente.idUsuario,clienteActual.idVendedor)
                    OUTER APPLY (SELECT TOP(1) o.Id, o.Estado FROM GTORDENESDEVOLUCIONES o WHERE o.VentaId=cs.sec ORDER BY o.Id DESC) od
                    LEFT JOIN GTOrdenDevolucionGestion odg ON odg.OrdenId=od.Id
                    OUTER APPLY (SELECT TOP(1) st.estadoCrm, st.estadoSri, st.fechaIngreso FROM AnalisisOportunidadTramite aot LEFT JOIN GTSEGUIMIENTOTRAMITES st ON st.idOportunidad=aot.Id AND st.activo=1 WHERE aot.VentaId=cs.sec ORDER BY st.sec DESC, aot.Id DESC) tram
                    OUTER APPLY (SELECT TOP(1) vdh.Movimiento, vdh.Fecha FROM VentasDevueltasHistorial vdh WHERE vdh.VentaId=cs.sec ORDER BY vdh.Id DESC) ultDev
                    OUTER APPLY (SELECT TOP(1) h.Fecha FROM GTOrdenDevolucionHistorial h WHERE h.OrdenId=od.Id AND h.Departamento=odg.Departamento AND h.Fecha > ISNULL((SELECT MAX(h2.Fecha) FROM GTOrdenDevolucionHistorial h2 WHERE h2.OrdenId=od.Id AND h2.Departamento<>odg.Departamento),'1900-01-01') ORDER BY h.Fecha ASC, h.Id ASC) ingOdg
                    OUTER APPLY (SELECT TOP(1) vdh2.Fecha FROM VentasDevueltasHistorial vdh2 WHERE vdh2.VentaId=cs.sec AND vdh2.AreaDestino = CASE WHEN cs.estadoProceso IN (2,6) THEN N'Análisis' WHEN cs.estadoProceso=7 THEN N'Comercial' WHEN cs.estadoProceso IN (3,10) THEN N'Servicio al Cliente' WHEN cs.estadoProceso=11 THEN N'Cobranza' ELSE N'' END ORDER BY vdh2.Id DESC) ingDev
                    OUTER APPLY (SELECT TOP(1) fe.fechaEmisor FROM GTFLUJOESTADO fe WHERE fe.idServicioFlujo=cs.sec AND fe.origen='FLUJO' ORDER BY fe.sec DESC) ultFlujo
                    OUTER APPLY (SELECT SUM(ISNULL(p.pago,0)) AS MontoPagado FROM GTPAGOSERVICIOS p WHERE p.idServicio=cs.sec AND ISNULL(p.estado,'') <> 'ELIMINADO') pagosSistema
                    OUTER APPLY (SELECT SUM(ISNULL(cp.MontoPagado,0)) AS MontoPagado FROM CobranzaDocumento d INNER JOIN CobranzaPago cp ON cp.IdDocumentoCartera=d.IdDocumentoCartera WHERE d.OrigenDocumento='GTCLIENTESSERVICIOS' AND d.IdOrigen=cs.sec AND ISNULL(cp.Estado,'REGISTRADO') NOT IN ('ANULADO','ELIMINADO')) pagosCobranza
                    WHERE cs.idCliente=@clienteId AND ISNULL(cs.estado,'') <> 'ELIMINADO'
                      AND UPPER(LTRIM(RTRIM(ISNULL(cs.estado,'')))) <> 'COTIZACION'
                    UNION ALL
                    SELECT 0 AS VentaId, ps.idCliente AS ClienteId, ps.idServicio AS ServicioId,
                        ISNULL(NULLIF(gs.descripcion,''),'Servicio periódico') AS Servicio,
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
                        COALESCE(NULLIF(usuarioCliente.usu_nombre,''), NULLIF(vendedorCliente.nombre,''),'') AS VendedorNombre,
                        ISNULL(clienteActual.numeroIdentificacion,'') AS ClienteIdentificacion,
                        0 AS AsignacionUsuario,
                        0 AS EstadoProcesoId,
                        '' AS EstadoProcesoDesc,
                        '' AS OrdenEstado,
                        '' AS OrdenDepto,
                        '' AS OrdenEtapa,
                        '' AS OrdenAceptacion,
                        CAST(NULL AS datetime) AS OrdenFechaAct,
                        '' AS TramiteEstadoCrm,
                        '' AS TramiteEstadoSri,
                        CAST(NULL AS datetime) AS TramiteFechaIngreso,
                        '' AS UltDevMov,
                        CAST(NULL AS datetime) AS FechaIngresoOrden,
                        CAST(NULL AS datetime) AS FechaIngresoDev,
                        CAST(NULL AS datetime) AS FechaFlujo,
                        CAST(NULL AS datetime) AS FechaAnalisis,
                        CAST(NULL AS datetime) AS FechaVenta,
                        ps.fechaRegistro AS FechaRegistro,
                        '' AS EstadoBorradorDeclaracion
                    FROM GTCLIENTEPERIODSERV ps
                    LEFT JOIN GTSERVICIOS gs ON gs.idServicio=ps.idServicio
                    LEFT JOIN GTSERVICIOSLINEA gl ON gl.idLinea=gs.linea
                    LEFT JOIN GTIVAPERIODICIDAD ip ON ip.idPeriodicidad=ps.idPeriodicidad
                    LEFT JOIN CLIENTES clienteActual ON clienteActual.codCliente=ps.idCliente
                    LEFT JOIN VENDEDOR vendedorCliente ON clienteActual.idVendedor=vendedorCliente.sec OR clienteActual.idVendedor=vendedorCliente.idUsuario
                    LEFT JOIN Usuario usuarioCliente ON usuarioCliente.usu_secuencial=ISNULL(vendedorCliente.idUsuario,clienteActual.idVendedor)
                    WHERE ps.idCliente=@clienteId AND ps.estado=1
                ) resumen ORDER BY Fecha DESC", new SqlParameter("@clienteId", clienteId));
            EnriquecerSeguimientoServicios(servicios);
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
            DataTable documentos;
            try
            {
                documentos = cobranzaDataAccess.ObtenerEstadoCuenta(clienteId);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.TraceError("Cliente360 Pagos y cobranzas (cliente {0}): {1}", clienteId, ex);
                rptPagosCobranzaCliente.DataSource = null;
                rptPagosCobranzaCliente.DataBind();
                lblPagosCobranzaCliente.Text = lblNombreCliente.Text;
                lblPagosCobranzaTotal.Text = "0";
                lblPagosCobranzaPendiente.Text = "No disponible";
                lblPagosCobranzaVencidos.Text = "No disponible";
                lblSinPagosCobranzaCliente.CssClass = "x360-payment-empty x360-payment-error";
                lblSinPagosCobranzaCliente.Text = "No fue posible cargar la información de pagos y cobranzas. Intente actualizar la página; si el problema continúa, comuníquese con soporte.";
                lblSinPagosCobranzaCliente.Visible = true;
                return;
            }
            lblSinPagosCobranzaCliente.CssClass = "x360-payment-empty";
            lblSinPagosCobranzaCliente.Text = "Este cliente no registra documentos pendientes.";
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
            DataTable alertas = Cliente360AlertasService.CalcularAutomaticas(clienteId, lblNombreCliente.Text, servicios, cobranzaDataAccess);
            rptAlertasCliente.DataSource = alertas;
            rptAlertasCliente.DataBind();
            lblSinAlertasCliente.Visible = alertas.Rows.Count == 0;
            int manuales = ViewState["AlertasManualesAbiertas"] == null ? 0 : (int)ViewState["AlertasManualesAbiertas"];
            lblAlertasAbiertasDashboard.Text = (manuales + alertas.Rows.Count).ToString(CultureInfo.InvariantCulture);
            rptAlertasAutomaticas.DataSource = alertas;
            rptAlertasAutomaticas.DataBind();
            lblSinAlertasAutomaticas.Visible = alertas.Rows.Count == 0;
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

        private bool TablaInteraccionesExiste()
        {
            DataTable resultado = Consultar("SELECT CASE WHEN OBJECT_ID('dbo.Xperticia360Interaccion', 'U') IS NOT NULL AND OBJECT_ID('dbo.Xperticia360InteraccionCambio', 'U') IS NOT NULL THEN 1 ELSE 0 END AS Listo");
            return resultado.Rows.Count > 0 && Convert.ToInt32(resultado.Rows[0]["Listo"]) == 1;
        }

        private bool TieneColumnaCategoriaComercial()
        {
            DataTable resultado = Consultar("SELECT CASE WHEN COL_LENGTH('dbo.CLIENTES', 'categoriaComercial') IS NOT NULL THEN 1 ELSE 0 END AS Listo");
            return resultado.Rows.Count > 0 && Convert.ToInt32(resultado.Rows[0]["Listo"]) == 1;
        }

        private bool ColumnaResumenHtmlExiste()
        {
            DataTable resultado = Consultar("SELECT CASE WHEN COL_LENGTH(N'dbo.Xperticia360Interaccion', N'ResumenHtml') IS NOT NULL THEN 1 ELSE 0 END AS Listo");
            return resultado.Rows.Count > 0 && Convert.ToInt32(resultado.Rows[0]["Listo"]) == 1;
        }

        private bool TablaInteraccionDocumentosExiste()
        {
            DataTable resultado = Consultar("SELECT CASE WHEN OBJECT_ID('dbo.Xperticia360InteraccionDocumento', 'U') IS NOT NULL THEN 1 ELSE 0 END AS Listo");
            return resultado.Rows.Count > 0 && Convert.ToInt32(resultado.Rows[0]["Listo"]) == 1;
        }

        private void CargarSelectorDocumentosInteraccion(int clienteId)
        {
            DataTable docs = ObtenerCatalogoDocsRequest(clienteId);
            var tabla = new DataTable();
            foreach (string col in new[] { "Clave", "NombreVisible", "TipoVisible", "OrigenVisible", "ClaseOrigen", "ProcesoVisible", "ServicioVisible", "FechaVisible", "UsuarioVisible", "ExtensionBadge", "VistaUrl" })
                tabla.Columns.Add(col, typeof(string));

            foreach (DataRow doc in docs.Rows)
            {
                string origen = Convert.ToString(doc["Origen"]);
                long docId = Convert.ToInt64(doc["DocumentoId"]);
                string nombre = Convert.ToString(doc["Nombre"]);
                string ruta = Convert.ToString(doc["Ruta"]);
                if (String.IsNullOrWhiteSpace(nombre))
                    nombre = Path.GetFileName(ruta.Replace('\\', '/'));
                string proceso = Convert.ToString(doc["Proceso"]).Trim();
                string servicio = Convert.ToString(doc["Servicio"]).Trim();
                string tipo = Convert.ToString(doc["Tipo"]).Replace('_', ' ').Trim();
                string usuario = Convert.ToString(doc["Usuario"]).Trim();
                string fecha = doc["Fecha"] == DBNull.Value ? "Sin fecha" : FormatearFecha(doc["Fecha"]);
                string procesoVisible = !String.IsNullOrWhiteSpace(proceso)
                    ? "Proceso " + proceso
                    : (doc["VentaId"] != DBNull.Value ? "Venta #" + doc["VentaId"] : "General del cliente");

                DataRow fila = tabla.NewRow();
                fila["Clave"] = origen + "|" + docId.ToString(CultureInfo.InvariantCulture);
                fila["NombreVisible"] = String.IsNullOrWhiteSpace(nombre) ? "Documento #" + docId : nombre;
                fila["TipoVisible"] = String.IsNullOrWhiteSpace(tipo) ? "Documento" : tipo;
                fila["OrigenVisible"] = EtiquetaOrigenDocumento(origen);
                fila["ClaseOrigen"] = ClaseOrigenDocumento(origen);
                fila["ProcesoVisible"] = procesoVisible;
                fila["ServicioVisible"] = servicio;
                fila["FechaVisible"] = fecha;
                fila["UsuarioVisible"] = usuario;
                fila["ExtensionBadge"] = BadgeExtensionDocumento(nombre, ruta);
                fila["VistaUrl"] = ResolveUrl(Cliente360DocumentosService.CrearEnlace(clienteId, UsuarioActual, origen, docId));
                tabla.Rows.Add(fila);
            }

            rptDocumentosVincular.DataSource = tabla;
            rptDocumentosVincular.DataBind();
            lblSinDocumentosVincular.Visible = tabla.Rows.Count == 0;
        }

        private static string ClaseOrigenDocumento(string origen)
        {
            switch ((origen ?? String.Empty).ToUpperInvariant())
            {
                case "COBRANZA":
                case "COBRO_VALIDACION":
                    return "x360-origin-cobranza";
                case "EXPEDIENTE":
                case "DEVOLUCION_GESTION":
                case "LIQUIDACION":
                case "ARRASTRE":
                case "RENTA_CONTABLE":
                    return "x360-origin-tributaria";
                case "CONTRATO":
                case "CRM":
                    return "x360-origin-comercial";
                case "GESTION":
                case "SERVICIO_CLIENTE":
                    return "x360-origin-servicio";
                default:
                    return "x360-origin-otro";
            }
        }

        private static string BadgeExtensionDocumento(string nombre, string ruta)
        {
            string ext = Path.GetExtension(!String.IsNullOrWhiteSpace(nombre) ? nombre : (ruta ?? String.Empty)).ToLowerInvariant();
            switch (ext)
            {
                case ".pdf": return "PDF";
                case ".png":
                case ".jpg":
                case ".jpeg":
                case ".gif":
                case ".webp": return "IMG";
                case ".doc":
                case ".docx": return "WORD";
                case ".xls":
                case ".xlsx":
                case ".xlsm":
                case ".csv": return "EXCEL";
                case ".zip":
                case ".rar": return "ZIP";
                default: return String.IsNullOrEmpty(ext) ? "DOC" : ext.TrimStart('.').ToUpperInvariant();
            }
        }

        private static string EtiquetaOrigenDocumento(string origen)
        {
            switch ((origen ?? String.Empty).ToUpperInvariant())
            {
                case "GESTION": return "Gestión";
                case "EXPEDIENTE": return "Expediente";
                case "DEVOLUCION_GESTION": return "Devolución";
                case "CONTRATO": return "Contrato";
                case "COBRANZA": return "Cobranza";
                case "COBRO_VALIDACION": return "Validación cobro";
                case "CRM": return "CRM";
                case "SERVICIO_CLIENTE": return "Servicio al Cliente";
                case "LIQUIDACION": return "Liquidación";
                case "ARRASTRE": return "Arrastre IVA";
                case "RENTA_CONTABLE": return "Renta contable";
                case "ELECTRONICA": return "Servicio electrónico";
                case "PAQUETE": return "Paquete facturación";
                default: return origen;
            }
        }

        private string ObtenerAreaUsuarioActual()
        {
            DataTable area = Consultar(@"SELECT TOP 1 NULLIF(LTRIM(RTRIM(t.descripcion)), '') AS Area
                FROM dbo.Usuario u
                LEFT JOIN dbo.USUARIOTIPO t ON t.idTipoUsuario = u.tipoUsuario AND t.estado = 1
                WHERE u.usu_secuencial = @usuario", new SqlParameter("@usuario", UsuarioActual));
            string valor = area.Rows.Count > 0 ? Convert.ToString(area.Rows[0]["Area"]) : String.Empty;
            return String.IsNullOrWhiteSpace(valor) ? "Sin área asignada" : valor;
        }

        private DataTable ObtenerVentasClienteInteraccion(int clienteId)
        {
            return Consultar(@"SELECT cs.sec AS VentaId,
                    ISNULL(NULLIF(LTRIM(RTRIM(cs.proceso)), ''), 'Sin proceso') AS NumeroProceso,
                    ISNULL(NULLIF(LTRIM(RTRIM(gs.descripcion)), ''), 'Servicio') AS Servicio,
                    ISNULL(NULLIF(LTRIM(RTRIM(cs.estado)), ''), 'EN PROCESO') AS Estado
                FROM dbo.GTCLIENTESSERVICIOS cs
                LEFT JOIN dbo.GTSERVICIOS gs ON gs.idServicio = cs.idServicio
                WHERE cs.idCliente = @clienteId
                  AND ISNULL(cs.estado, '') <> 'ELIMINADO'
                  AND UPPER(LTRIM(RTRIM(ISNULL(cs.estado, '')))) <> 'COTIZACION'
                ORDER BY cs.sec DESC", new SqlParameter("@clienteId", clienteId));
        }

        private void CargarVentasYContactosInteraccion(int clienteId)
        {
            DataTable ventas = ObtenerVentasClienteInteraccion(clienteId);
            foreach (var ddl in new[] { ddlVentaInteraccion, ddlCorregirVenta })
            {
                ddl.Items.Clear();
                ddl.Items.Add(new ListItem("Seleccione una venta del cliente", ""));
                foreach (DataRow venta in ventas.Rows)
                {
                    string id = Convert.ToString(venta["VentaId"]);
                    string proceso = Convert.ToString(venta["NumeroProceso"]);
                    string servicio = Convert.ToString(venta["Servicio"]);
                    string estado = Convert.ToString(venta["Estado"]);
                    var item = new ListItem(String.Format("Venta #{0} · {1} · {2} ({3})", id, proceso, servicio, estado), id);
                    item.Attributes["data-proceso"] = proceso;
                    item.Attributes["data-servicio"] = servicio + " (" + estado + ")";
                    ddl.Items.Add(item);
                }
            }

            DataTable contactos = Consultar(@"SELECT sec, nombre, NULLIF(LTRIM(RTRIM(cargo)), '') AS cargo
                FROM dbo.GTCONTACTOS
                WHERE idCliente = @clienteId AND estado = 1
                ORDER BY nombre", new SqlParameter("@clienteId", clienteId));
            foreach (var ddl in new[] { ddlContactoInteraccion, ddlCorregirContacto })
            {
                ddl.Items.Clear();
                ddl.Items.Add(new ListItem("Sin contacto específico", ""));
                foreach (DataRow contacto in contactos.Rows)
                {
                    string cargo = Convert.ToString(contacto["cargo"]);
                    string texto = String.IsNullOrWhiteSpace(cargo)
                        ? Convert.ToString(contacto["nombre"])
                        : String.Format("{0} ({1})", contacto["nombre"], cargo);
                    ddl.Items.Add(new ListItem(texto, Convert.ToString(contacto["sec"])));
                }
            }
        }

        private void AplicarAtributosVentasInteraccion(int clienteId)
        {
            DataTable ventas = ObtenerVentasClienteInteraccion(clienteId);
            var mapa = new Dictionary<string, DataRow>(StringComparer.Ordinal);
            foreach (DataRow venta in ventas.Rows)
                mapa[Convert.ToString(venta["VentaId"])] = venta;
            foreach (var ddl in new[] { ddlVentaInteraccion, ddlCorregirVenta })
            {
                foreach (ListItem item in ddl.Items)
                {
                    DataRow venta;
                    if (!String.IsNullOrEmpty(item.Value) && mapa.TryGetValue(item.Value, out venta))
                    {
                        item.Attributes["data-proceso"] = Convert.ToString(venta["NumeroProceso"]);
                        item.Attributes["data-servicio"] = Convert.ToString(venta["Servicio"]) + " (" + Convert.ToString(venta["Estado"]) + ")";
                    }
                }
            }
        }

        private void ReiniciarFormularioInteraccion()
        {
            hfOperacionId.Value = Guid.NewGuid().ToString("D");
            rblContextoInteraccion.SelectedValue = "GENERAL";
            if (ddlVentaInteraccion.Items.Count > 0) ddlVentaInteraccion.SelectedIndex = 0;
            if (ddlContactoInteraccion.Items.Count > 0) ddlContactoInteraccion.SelectedIndex = 0;
            if (ddlCanalInteraccion.Items.Count > 0) ddlCanalInteraccion.SelectedIndex = 0;
            if (ddlMotivoInteraccion.Items.Count > 0) ddlMotivoInteraccion.SelectedIndex = 0;
            txtCanalOtro.Text = String.Empty;
            txtMotivoOtro.Text = String.Empty;
            txtTituloInteraccion.Text = String.Empty;
            hfResumenHtml.Value = String.Empty;
            txtComentario.Text = String.Empty;
            txtAcuerdosInteraccion.Text = String.Empty;
            ddlEstado.SelectedValue = "EN_SEGUIMIENTO";
            DateTime ahoraLocal = TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, TimeZoneInfo.FindSystemTimeZoneById("SA Pacific Standard Time"));
            txtFechaConversacion.Text = ahoraLocal.ToString("yyyy-MM-ddTHH:mm", CultureInfo.InvariantCulture);
            foreach (RepeaterItem item in rptDocumentosVincular.Items)
            {
                var chk = item.FindControl("chkDoc") as CheckBox;
                if (chk != null) chk.Checked = false;
            }
            foreach (ListItem item in cblEtiquetasInteraccion.Items) item.Selected = false;
        }

        private void LimpiarControlesFiltroHistorial()
        {
            txtFiltroTexto.Text = String.Empty;
            txtFiltroDesde.Text = String.Empty;
            txtFiltroHasta.Text = String.Empty;
            if (ddlFiltroCanal.Items.Count > 0) ddlFiltroCanal.SelectedIndex = 0;
            if (ddlFiltroMotivo.Items.Count > 0) ddlFiltroMotivo.SelectedIndex = 0;
            if (ddlFiltroEstado.Items.Count > 0) ddlFiltroEstado.SelectedIndex = 0;
            if (ddlFiltroAutor.Items.Count > 0) ddlFiltroAutor.SelectedIndex = 0;
            if (ddlFiltroVenta.Items.Count > 0) ddlFiltroVenta.SelectedIndex = 0;
            if (ddlFiltroEtiqueta.Items.Count > 0) ddlFiltroEtiqueta.SelectedIndex = 0;
            if (ddlFiltroHistorial.Items.Count > 0) ddlFiltroHistorial.SelectedIndex = 0;
        }

        private void CargarFiltrosAutorYVenta(int clienteId)
        {
            ddlFiltroVenta.Items.Clear();
            ddlFiltroVenta.Items.Add(new ListItem("Todas las ventas", ""));
            foreach (ListItem it in ddlVentaInteraccion.Items)
                if (!String.IsNullOrEmpty(it.Value)) ddlFiltroVenta.Items.Add(new ListItem(it.Text, it.Value));

            DataTable autores = Consultar(@"SELECT DISTINCT A.UsuarioId,
    CASE WHEN A.UsuarioId = 0 THEN N'Sistema' ELSE ISNULL(NULLIF(U.usu_nombre, N''), N'Usuario') END AS Nombre
FROM dbo.Xperticia360Atencion A
LEFT JOIN dbo.Usuario U ON U.usu_secuencial = A.UsuarioId
WHERE A.ClienteId=@cliente
ORDER BY Nombre;", new SqlParameter("@cliente", clienteId));
            ddlFiltroAutor.Items.Clear();
            ddlFiltroAutor.Items.Add(new ListItem("Todos los autores", ""));
            foreach (DataRow r in autores.Rows)
                ddlFiltroAutor.Items.Add(new ListItem(Convert.ToString(r["Nombre"]), Convert.ToString(r["UsuarioId"])));
        }

        private DataTable ObtenerAtenciones(bool aplicarFiltro)
        {
            return ObtenerAtencionesConsulta(aplicarFiltro, false, 0, 200);
        }

        private DataTable ObtenerAtencionesPaginadas(int pagina, int tamano)
        {
            return ObtenerAtencionesConsulta(true, true, pagina * tamano, tamano);
        }

        private DataTable ObtenerAtencionesConsulta(bool aplicarFiltro, bool aplicarVistaYPaginacion, int offset, int tamano, string naturalezaFiltro = null)
        {
            bool conInteracciones = TablaInteraccionesExiste();
            bool tieneCrmCom;
            bool tieneServCom;
            Cliente360ComunicacionesService.DetectarModulos(out tieneCrmCom, out tieneServCom);
            bool tieneCobranzaGes = TablaCobranzaGestionExiste();
            string colResumenHtml = (conInteracciones && ColumnaResumenHtmlExiste()) ? "i.ResumenHtml" : "CAST(NULL AS nvarchar(max)) AS ResumenHtml";
            string filtroDeduplicacion = String.Empty;
            if (tieneCrmCom)
                filtroDeduplicacion += " AND NOT (a.TipoAtencion LIKE N'Interacción registrada:%' AND a.Comentario LIKE N'Oportunidad #%')";
            if (tieneServCom)
                filtroDeduplicacion += " AND NOT (a.TipoAtencion LIKE N'Interacción registrada:%' AND a.Comentario LIKE N'Seguimiento #%')";
            if (tieneCobranzaGes)
                filtroDeduplicacion += " AND NOT (a.TipoAtencion = N'Actividad automática' AND (a.Comentario LIKE N'Acción automática: Cobranza:%Gestion #%' OR a.Comentario LIKE N'Acción automática: Cobranza:%Recordatorio #%'))";

            string baseSql = conInteracciones
                ? @"SELECT a.Id, a.UsuarioId, a.FechaAtencion, a.TipoAtencion, a.Comentario,
                    a.ArchivoNombre, a.ArchivoRuta,
                    ISNULL(NULLIF(a.Estado, ''), 'EN_SEGUIMIENTO') AS Estado,
                    CASE WHEN a.UsuarioId = 0 THEN 'Sistema'
                         ELSE ISNULL(NULLIF(u.usu_nombre, ''), 'Usuario no disponible') END AS UsuarioNombre,
                    ISNULL(NULLIF(i.AreaRegistro, ''), ISNULL(NULLIF(fp.Area, ''), ISNULL(NULLIF(t.descripcion, ''), 'Sin área'))) AS UsuarioArea,
                    i.Titulo, i.Acuerdos, i.Canal, i.CanalOtro, i.Motivo, i.MotivoOtro, i.VentaId, i.ContactoId, " + colResumenHtml + @",
                    'CLIENTE360' AS ModuloOrigen, CAST(a.Id AS bigint) AS OrigenId, CAST(NULL AS nvarchar(200)) AS ContextoModulo,
                    CASE WHEN i.AtencionId IS NOT NULL THEN 1 ELSE 0 END AS TieneExtension,
                    (SELECT COUNT(*) FROM dbo.Xperticia360InteraccionCambio c WHERE c.AtencionId = a.Id) AS CantidadCambios,
                    CASE WHEN cs.sec IS NOT NULL THEN 1 ELSE 0 END AS VentaVigente,
                    ISNULL(NULLIF(LTRIM(RTRIM(cs.proceso)), ''), '') AS NumeroProceso,
                    ISNULL(NULLIF(LTRIM(RTRIM(gs.descripcion)), ''), '') AS ServicioNombre,
                    CASE WHEN co.sec IS NOT NULL THEN 1 ELSE 0 END AS ContactoVigente,
                    ISNULL(NULLIF(LTRIM(RTRIM(co.nombre)), ''), '') AS ContactoNombre,
                    COALESCE(CONVERT(datetime, SWITCHOFFSET(i.FechaConversacionUtc, '-05:00')), a.FechaAtencion) AS FechaOrden,
                    CASE
                        WHEN i.AtencionId IS NOT NULL THEN 'CONVERSACION'
                        WHEN a.TipoAtencion IN (N'Propuesta comercial', N'Documento firmado del cliente', N'Contrato de servicios', N'Contrato firmado', N'Formulario 104 original')
                             OR a.TipoAtencion LIKE N'Informe de Diagnóstico%'
                             OR a.TipoAtencion LIKE N'Contrato%'
                             OR a.TipoAtencion LIKE N'Propuesta%'
                             OR a.TipoAtencion LIKE N'Documento firmado%'
                             OR (a.TipoAtencion = N'Actividad automática' AND (a.Comentario LIKE '%documento%' OR a.Comentario LIKE '%archivo%' OR a.Comentario LIKE '%acta%' OR a.Comentario LIKE '%104%' OR a.Comentario LIKE '%Autorización firmada%')) THEN 'DOCUMENTO'
                        WHEN a.TipoAtencion = N'Actividad automática' AND (a.Comentario LIKE '%correo%' OR a.Comentario LIKE '%email%' OR a.Comentario LIKE '%WhatsApp%') THEN 'CONVERSACION'
                        WHEN a.TipoAtencion = N'Actividad automática'
                             OR a.TipoAtencion LIKE N'Autorización%'
                             OR a.TipoAtencion LIKE N'Acción automática%'
                             OR a.TipoAtencion LIKE N'Gestión automática%'
                             OR a.TipoAtencion LIKE N'Liquidación%'
                             OR a.TipoAtencion LIKE N'Post-liquidación%'
                             OR a.TipoAtencion LIKE N'Notificación%'
                             OR a.TipoAtencion LIKE N'Interacción registrada:%'
                             OR a.Comentario LIKE N'Acción automática:%' THEN 'SISTEMA'
                        ELSE 'CONVERSACION'
                    END AS NaturalezaCodigo
                FROM Xperticia360Atencion a
                LEFT JOIN dbo.Xperticia360Interaccion i ON i.AtencionId = a.Id AND i.ClienteId = a.ClienteId
                LEFT JOIN dbo.GTCLIENTESSERVICIOS cs ON cs.sec = i.VentaId AND cs.idCliente = a.ClienteId
                LEFT JOIN dbo.GTSERVICIOS gs ON gs.idServicio = cs.idServicio
                LEFT JOIN dbo.GTCONTACTOS co ON co.sec = i.ContactoId AND co.idCliente = a.ClienteId
                LEFT JOIN Usuario u ON u.usu_secuencial = a.UsuarioId
                LEFT JOIN Administrativo_FichaPersonal fp ON fp.UsuarioId = u.usu_secuencial
                LEFT JOIN USUARIOTIPO t ON t.idTipoUsuario = u.tipoUsuario
                WHERE a.ClienteId=@clienteId" + filtroDeduplicacion
                : @"SELECT a.Id, a.UsuarioId, a.FechaAtencion, a.TipoAtencion, a.Comentario,
                    a.ArchivoNombre, a.ArchivoRuta,
                    ISNULL(NULLIF(a.Estado, ''), 'EN_SEGUIMIENTO') AS Estado,
                    CASE WHEN a.UsuarioId = 0 THEN 'Sistema'
                         ELSE ISNULL(NULLIF(u.usu_nombre, ''), 'Usuario no disponible') END AS UsuarioNombre,
                    ISNULL(NULLIF(fp.Area, ''), ISNULL(NULLIF(t.descripcion, ''), 'Sin área')) AS UsuarioArea,
                    CAST(NULL AS nvarchar(120)) AS Titulo, CAST(NULL AS nvarchar(1000)) AS Acuerdos,
                    CAST(NULL AS varchar(20)) AS Canal, CAST(NULL AS nvarchar(100)) AS CanalOtro,
                    CAST(NULL AS varchar(40)) AS Motivo, CAST(NULL AS nvarchar(200)) AS MotivoOtro,
                    CAST(NULL AS int) AS VentaId, CAST(NULL AS int) AS ContactoId,
                    CAST(NULL AS nvarchar(max)) AS ResumenHtml,
                    'CLIENTE360' AS ModuloOrigen, CAST(a.Id AS bigint) AS OrigenId, CAST(NULL AS nvarchar(200)) AS ContextoModulo,
                    0 AS TieneExtension, 0 AS CantidadCambios,
                    0 AS VentaVigente, CAST('' AS varchar(50)) AS NumeroProceso, CAST('' AS nvarchar(200)) AS ServicioNombre,
                    0 AS ContactoVigente, CAST('' AS nvarchar(200)) AS ContactoNombre,
                    a.FechaAtencion AS FechaOrden,
                    CASE
                        WHEN a.TipoAtencion IN (N'Propuesta comercial', N'Documento firmado del cliente', N'Contrato de servicios', N'Contrato firmado', N'Formulario 104 original')
                             OR a.TipoAtencion LIKE N'Informe de Diagnóstico%'
                             OR a.TipoAtencion LIKE N'Contrato%'
                             OR a.TipoAtencion LIKE N'Propuesta%'
                             OR a.TipoAtencion LIKE N'Documento firmado%'
                             OR (a.TipoAtencion = N'Actividad automática' AND (a.Comentario LIKE '%documento%' OR a.Comentario LIKE '%archivo%' OR a.Comentario LIKE '%acta%' OR a.Comentario LIKE '%104%' OR a.Comentario LIKE '%Autorización firmada%')) THEN 'DOCUMENTO'
                        WHEN a.TipoAtencion = N'Actividad automática' AND (a.Comentario LIKE '%correo%' OR a.Comentario LIKE '%email%' OR a.Comentario LIKE '%WhatsApp%') THEN 'CONVERSACION'
                        WHEN a.TipoAtencion = N'Actividad automática'
                             OR a.TipoAtencion LIKE N'Autorización%'
                             OR a.TipoAtencion LIKE N'Acción automática%'
                             OR a.TipoAtencion LIKE N'Gestión automática%'
                             OR a.TipoAtencion LIKE N'Liquidación%'
                             OR a.TipoAtencion LIKE N'Post-liquidación%'
                             OR a.TipoAtencion LIKE N'Notificación%'
                             OR a.TipoAtencion LIKE N'Interacción registrada:%'
                             OR a.Comentario LIKE N'Acción automática:%' THEN 'SISTEMA'
                        ELSE 'CONVERSACION'
                    END AS NaturalezaCodigo
                FROM Xperticia360Atencion a
                LEFT JOIN Usuario u ON u.usu_secuencial = a.UsuarioId
                LEFT JOIN Administrativo_FichaPersonal fp ON fp.UsuarioId = u.usu_secuencial
                LEFT JOIN USUARIOTIPO t ON t.idTipoUsuario = u.tipoUsuario
                WHERE a.ClienteId=@clienteId" + filtroDeduplicacion;

            var parametros = new List<SqlParameter> { new SqlParameter("@clienteId", ClienteActual) };
            var condiciones = new List<string>();
            if (aplicarFiltro && !String.IsNullOrWhiteSpace(ddlFiltroHistorial.SelectedValue))
            {
                baseSql += " AND a.TipoAtencion=@tipo";
                parametros.Add(new SqlParameter("@tipo", ddlFiltroHistorial.SelectedValue));
            }
            if (!aplicarFiltro || String.IsNullOrWhiteSpace(ddlFiltroHistorial.SelectedValue))
            {
                if (tieneCrmCom)
                {
                    baseSql += @"
                UNION ALL
                SELECT -c.Id AS Id, ISNULL(c.IdUsuario, 0) AS UsuarioId, c.FechaRegistro AS FechaAtencion,
                    N'Comunicación CRM' AS TipoAtencion, ISNULL(c.Mensaje, N'') AS Comentario,
                    CASE WHEN NULLIF(LTRIM(RTRIM(c.ArchivosAdjuntos)), '') IS NOT NULL THEN N'Adjuntos de comunicación #' + CONVERT(nvarchar(20), c.Id) ELSE NULL END AS ArchivoNombre,
                    NULLIF(LTRIM(RTRIM(c.ArchivosAdjuntos)), '') AS ArchivoRuta,
                    ISNULL(NULLIF(UPPER(LTRIM(RTRIM(c.EstadoEnvio))), ''), 'REGISTRADO') AS Estado,
                    ISNULL(NULLIF(u.usu_nombre, ''), 'Sistema') AS UsuarioNombre,
                    ISNULL(NULLIF(fp.Area, ''), ISNULL(NULLIF(t.descripcion, ''), 'Comercial')) AS UsuarioArea,
                    LEFT(ISNULL(NULLIF(LTRIM(RTRIM(c.Asunto)), N''), N'Comunicación CRM · Oportunidad #' + CONVERT(nvarchar(20), o.Id)), 120) AS Titulo,
                    CAST(NULL AS nvarchar(1000)) AS Acuerdos,
                    UPPER(LEFT(ISNULL(NULLIF(LTRIM(RTRIM(c.TipoInteraccion)), ''), 'CRM'), 20)) AS Canal,
                    CAST(NULL AS nvarchar(100)) AS CanalOtro,
                    CAST(NULL AS varchar(40)) AS Motivo, CAST(NULL AS nvarchar(200)) AS MotivoOtro,
                    CAST(NULL AS int) AS VentaId, CAST(NULL AS int) AS ContactoId,
                    CAST(NULL AS nvarchar(max)) AS ResumenHtml,
                    'CRM' AS ModuloOrigen, CAST(c.Id AS bigint) AS OrigenId,
                    N'Oportunidad #' + CONVERT(nvarchar(20), o.Id) + N' (sin venta vinculada)' AS ContextoModulo,
                    0 AS TieneExtension, 0 AS CantidadCambios,
                    0 AS VentaVigente, CAST('' AS varchar(50)) AS NumeroProceso, CAST('' AS nvarchar(200)) AS ServicioNombre,
                    0 AS ContactoVigente, ISNULL(NULLIF(LTRIM(RTRIM(c.Destinatario)), ''), '') AS ContactoNombre,
                    c.FechaRegistro AS FechaOrden, 'CONVERSACION' AS NaturalezaCodigo
                FROM dbo.GTCrmInteracciones c
                JOIN dbo.ComercialOportunidad o ON o.Id = c.IdOportunidad
                LEFT JOIN Usuario u ON u.usu_secuencial = c.IdUsuario
                LEFT JOIN Administrativo_FichaPersonal fp ON fp.UsuarioId = u.usu_secuencial
                LEFT JOIN USUARIOTIPO t ON t.idTipoUsuario = u.tipoUsuario
                WHERE o.ClienteId = @clienteId";
                }
                if (tieneServCom)
                {
                    baseSql += @"
                UNION ALL
                SELECT (-10000000 - sc.Id) AS Id, ISNULL(sc.IdUsuario, 0) AS UsuarioId, sc.FechaRegistro AS FechaAtencion,
                    N'Comunicación Servicio al Cliente' AS TipoAtencion, ISNULL(sc.Mensaje, N'') AS Comentario,
                    CASE WHEN NULLIF(LTRIM(RTRIM(sc.ArchivosAdjuntos)), '') IS NOT NULL THEN N'Adjuntos de Servicio al Cliente #' + CONVERT(nvarchar(20), sc.Id) ELSE NULL END AS ArchivoNombre,
                    NULLIF(LTRIM(RTRIM(sc.ArchivosAdjuntos)), '') AS ArchivoRuta,
                    ISNULL(NULLIF(UPPER(LTRIM(RTRIM(sc.EstadoEnvio))), ''), 'REGISTRADO') AS Estado,
                    ISNULL(NULLIF(u.usu_nombre, ''), 'Sistema') AS UsuarioNombre,
                    ISNULL(NULLIF(fp.Area, ''), ISNULL(NULLIF(t.descripcion, ''), 'Servicio al Cliente')) AS UsuarioArea,
                    LEFT(ISNULL(NULLIF(LTRIM(RTRIM(sc.Asunto)), N''), N'Servicio al Cliente · Seguimiento #' + CONVERT(nvarchar(20), s.Id)), 120) AS Titulo,
                    CAST(NULL AS nvarchar(1000)) AS Acuerdos,
                    UPPER(LEFT(ISNULL(NULLIF(LTRIM(RTRIM(sc.TipoInteraccion)), ''), 'SERVICIO'), 20)) AS Canal,
                    CAST(NULL AS nvarchar(100)) AS CanalOtro,
                    CAST(NULL AS varchar(40)) AS Motivo, CAST(NULL AS nvarchar(200)) AS MotivoOtro,
                    CAST(NULL AS int) AS VentaId, CAST(NULL AS int) AS ContactoId,
                    CAST(NULL AS nvarchar(max)) AS ResumenHtml,
                    'SERVICIO_CLIENTE' AS ModuloOrigen, CAST(sc.Id AS bigint) AS OrigenId,
                    N'Seguimiento #' + CONVERT(nvarchar(20), s.Id) + N' (sin venta vinculada)' AS ContextoModulo,
                    0 AS TieneExtension, 0 AS CantidadCambios,
                    0 AS VentaVigente, CAST('' AS varchar(50)) AS NumeroProceso, CAST('' AS nvarchar(200)) AS ServicioNombre,
                    0 AS ContactoVigente, ISNULL(NULLIF(LTRIM(RTRIM(sc.Destinatario)), ''), '') AS ContactoNombre,
                    sc.FechaRegistro AS FechaOrden, 'CONVERSACION' AS NaturalezaCodigo
                FROM dbo.ServicioClienteInteracciones sc
                JOIN dbo.ServicioClienteSeguimiento s ON s.Id = sc.IdSeguimiento
                LEFT JOIN Usuario u ON u.usu_secuencial = sc.IdUsuario
                LEFT JOIN Administrativo_FichaPersonal fp ON fp.UsuarioId = u.usu_secuencial
                LEFT JOIN USUARIOTIPO t ON t.idTipoUsuario = u.tipoUsuario
                WHERE s.ClienteId = @clienteId";
                }
                if (tieneCobranzaGes)
                {
                    string filtroNoDuplicarInteraccionGes = conInteracciones
                        ? @" AND NOT EXISTS (SELECT 1 FROM dbo.Xperticia360Interaccion ix
                             WHERE ix.ClienteId = @clienteId
                               AND ix.OperacionId = CONVERT(uniqueidentifier, HASHBYTES('MD5', 'AspxMvc.Cobranza.CobranzaGestion:' + CONVERT(varchar(20), cg.IdGestion))))"
                        : String.Empty;
                    string filtroNoDuplicarInteraccionRec = conInteracciones
                        ? @" AND NOT EXISTS (SELECT 1 FROM dbo.Xperticia360Interaccion ix
                             WHERE ix.ClienteId = @clienteId
                               AND ix.OperacionId = CONVERT(uniqueidentifier, HASHBYTES('MD5', 'AspxMvc.Cobranza.CobranzaRecordatorio:' + CONVERT(varchar(20), cr.IdRecordatorio))))"
                        : String.Empty;

                    baseSql += @"
                UNION ALL
                SELECT (-20000000 - cg.IdGestion) AS Id, ISNULL(cg.UsuarioGestion, 0) AS UsuarioId, cg.FechaGestion AS FechaAtencion,
                    N'Interacción' AS TipoAtencion,
                    CASE WHEN NULLIF(LTRIM(RTRIM(cg.Observacion)), N'') IS NOT NULL
                         THEN LTRIM(RTRIM(cg.Observacion)) + N' [Resultado: ' + ISNULL(cg.Resultado, N'REGISTRADA') + N']'
                         ELSE N'Gestión #' + CONVERT(nvarchar(20), cg.IdGestion) + N' - Resultado: ' + ISNULL(cg.Resultado, N'REGISTRADA') END AS Comentario,
                    CAST(NULL AS nvarchar(255)) AS ArchivoNombre,
                    CAST(NULL AS nvarchar(500)) AS ArchivoRuta,
                    CASE WHEN cg.ProximaFechaGestion IS NOT NULL THEN N'EN_SEGUIMIENTO' ELSE N'RESUELTO' END AS Estado,
                    ISNULL(NULLIF(u.usu_nombre, ''), 'Cobranza') AS UsuarioNombre,
                    N'Cobranza' AS UsuarioArea,
                    CASE UPPER(LTRIM(RTRIM(ISNULL(cg.TipoGestion, ''))))
                        WHEN 'WHATSAPP' THEN N'Gestión Cobranza: Mensaje WhatsApp'
                        WHEN 'LLAMADA' THEN N'Gestión Cobranza: Llamada'
                        WHEN 'CORREO' THEN N'Gestión Cobranza: Correo electrónico'
                        WHEN 'NOTA_INTERNA' THEN N'Gestión Cobranza: Nota interna'
                        WHEN 'RECORDATORIO' THEN N'Gestión Cobranza: Recordatorio'
                        WHEN 'ACUERDO' THEN N'Gestión Cobranza: Acuerdo de pago'
                        WHEN 'ESTADO_CUENTA' THEN N'Gestión Cobranza: Estado de cuenta'
                        WHEN 'SUSPENSION' THEN N'Gestión Cobranza: Suspensión de servicio'
                        WHEN 'REGISTRAR_PAGO' THEN N'Gestión Cobranza: Registro de pago'
                        ELSE LEFT(N'Gestión Cobranza: ' + ISNULL(cg.TipoGestion, N'Seguimiento'), 120) END AS Titulo,
                    CASE WHEN cg.ProximaFechaGestion IS NOT NULL
                         THEN N'Próxima acción: ' + CONVERT(nvarchar(16), cg.ProximaFechaGestion, 103) + N' ' + CONVERT(nvarchar(5), cg.ProximaFechaGestion, 108)
                         ELSE NULL END AS Acuerdos,
                    CASE UPPER(LTRIM(RTRIM(ISNULL(cg.TipoGestion, ''))))
                        WHEN 'WHATSAPP' THEN 'WHATSAPP'
                        WHEN 'LLAMADA' THEN 'LLAMADA'
                        WHEN 'CORREO' THEN 'CORREO'
                        ELSE 'OTRO' END AS Canal,
                    CASE UPPER(LTRIM(RTRIM(ISNULL(cg.TipoGestion, ''))))
                        WHEN 'WHATSAPP' THEN NULL
                        WHEN 'LLAMADA' THEN NULL
                        WHEN 'CORREO' THEN NULL
                        WHEN 'NOTA_INTERNA' THEN N'Nota interna'
                        WHEN 'RECORDATORIO' THEN N'Recordatorio'
                        WHEN 'ACUERDO' THEN N'Acuerdo de pago'
                        WHEN 'ESTADO_CUENTA' THEN N'Estado de cuenta'
                        WHEN 'SUSPENSION' THEN N'Suspensión de servicio'
                        WHEN 'REGISTRAR_PAGO' THEN N'Registro de pago'
                        ELSE LEFT(ISNULL(NULLIF(LTRIM(RTRIM(cg.TipoGestion)), N''), N'Cobranza'), 100) END AS CanalOtro,
                    'COBRANZA' AS Motivo, CAST(NULL AS nvarchar(200)) AS MotivoOtro,
                    CASE WHEN cd.OrigenDocumento = 'GTCLIENTESSERVICIOS' THEN cd.IdOrigen ELSE NULL END AS VentaId, CAST(NULL AS int) AS ContactoId,
                    CAST(NULL AS nvarchar(max)) AS ResumenHtml,
                    'COBRANZA' AS ModuloOrigen, CAST(cg.IdGestion AS bigint) AS OrigenId,
                    CASE WHEN NULLIF(LTRIM(RTRIM(cd.NumeroDocumento)), '') IS NOT NULL
                         THEN N'Documento ' + LTRIM(RTRIM(cd.NumeroDocumento))
                         ELSE N'Gestión de cobranza #' + CONVERT(nvarchar(20), cg.IdGestion) END AS ContextoModulo,
                    0 AS TieneExtension, 0 AS CantidadCambios,
                    CASE WHEN cs.sec IS NOT NULL THEN 1 ELSE 0 END AS VentaVigente,
                    ISNULL(NULLIF(LTRIM(RTRIM(cs.proceso)), ''), '') AS NumeroProceso,
                    ISNULL(NULLIF(LTRIM(RTRIM(gs.descripcion)), ''), '') AS ServicioNombre,
                    0 AS ContactoVigente, CAST('' AS nvarchar(200)) AS ContactoNombre,
                    cg.FechaGestion AS FechaOrden,
                    CASE WHEN UPPER(LTRIM(RTRIM(ISNULL(cg.TipoGestion, '')))) IN ('WHATSAPP', 'LLAMADA', 'CORREO', 'ACUERDO', 'RECORDATORIO', 'VISITA', 'REUNION', 'MENSAJE')
                         THEN 'CONVERSACION'
                         ELSE 'SISTEMA' END AS NaturalezaCodigo
                FROM dbo.CobranzaGestion cg
                LEFT JOIN dbo.CobranzaDocumento cd ON cd.IdDocumentoCartera = cg.IdDocumentoCartera AND cd.IdCliente = cg.IdCliente
                LEFT JOIN dbo.GTCLIENTESSERVICIOS cs ON cs.sec = cd.IdOrigen AND cd.OrigenDocumento = 'GTCLIENTESSERVICIOS' AND cs.idCliente = cg.IdCliente
                LEFT JOIN dbo.GTSERVICIOS gs ON gs.idServicio = cs.idServicio
                LEFT JOIN Usuario u ON u.usu_secuencial = cg.UsuarioGestion
                WHERE cg.IdCliente = @clienteId" + filtroNoDuplicarInteraccionGes + @"
                UNION ALL
                SELECT (-30000000 - cr.IdRecordatorio) AS Id, ISNULL(cr.UsuarioRegistro, 0) AS UsuarioId, cr.FechaRegistro AS FechaAtencion,
                    N'Interacción' AS TipoAtencion,
                    ISNULL(NULLIF(LTRIM(RTRIM(cr.Asunto)), N''), N'Recordatorio de cobranza')
                        + CASE WHEN NULLIF(LTRIM(RTRIM(cr.Descripcion)), N'') IS NOT NULL THEN N' — ' + LTRIM(RTRIM(cr.Descripcion)) ELSE N'' END AS Comentario,
                    CAST(NULL AS nvarchar(255)) AS ArchivoNombre,
                    CAST(NULL AS nvarchar(500)) AS ArchivoRuta,
                    CASE WHEN UPPER(LTRIM(RTRIM(ISNULL(cr.Estado, '')))) = 'PENDIENTE' THEN N'EN_SEGUIMIENTO' ELSE N'RESUELTO' END AS Estado,
                    ISNULL(NULLIF(u.usu_nombre, ''), 'Cobranza') AS UsuarioNombre,
                    N'Cobranza' AS UsuarioArea,
                    N'Gestión Cobranza: Recordatorio' AS Titulo,
                    N'Recordatorio programado para ' + CONVERT(nvarchar(10), cr.FechaRecordatorio, 103) + N' ' + CONVERT(nvarchar(5), cr.FechaRecordatorio, 108) + N' (' + ISNULL(cr.Estado, N'PENDIENTE') + N')' AS Acuerdos,
                    'OTRO' AS Canal,
                    N'Recordatorio' AS CanalOtro,
                    'COBRANZA' AS Motivo, CAST(NULL AS nvarchar(200)) AS MotivoOtro,
                    CASE WHEN cd.OrigenDocumento = 'GTCLIENTESSERVICIOS' THEN cd.IdOrigen ELSE NULL END AS VentaId, CAST(NULL AS int) AS ContactoId,
                    CAST(NULL AS nvarchar(max)) AS ResumenHtml,
                    'COBRANZA' AS ModuloOrigen, CAST(cr.IdRecordatorio AS bigint) AS OrigenId,
                    CASE WHEN NULLIF(LTRIM(RTRIM(cd.NumeroDocumento)), '') IS NOT NULL
                         THEN N'Documento ' + LTRIM(RTRIM(cd.NumeroDocumento))
                         ELSE N'Recordatorio de cobranza #' + CONVERT(nvarchar(20), cr.IdRecordatorio) END AS ContextoModulo,
                    0 AS TieneExtension, 0 AS CantidadCambios,
                    CASE WHEN cs.sec IS NOT NULL THEN 1 ELSE 0 END AS VentaVigente,
                    ISNULL(NULLIF(LTRIM(RTRIM(cs.proceso)), ''), '') AS NumeroProceso,
                    ISNULL(NULLIF(LTRIM(RTRIM(gs.descripcion)), ''), '') AS ServicioNombre,
                    0 AS ContactoVigente, CAST('' AS nvarchar(200)) AS ContactoNombre,
                    cr.FechaRegistro AS FechaOrden, 'CONVERSACION' AS NaturalezaCodigo
                FROM dbo.CobranzaRecordatorio cr
                LEFT JOIN dbo.CobranzaDocumento cd ON cd.IdDocumentoCartera = cr.IdDocumentoCartera AND cd.IdCliente = cr.IdCliente
                LEFT JOIN dbo.GTCLIENTESSERVICIOS cs ON cs.sec = cd.IdOrigen AND cd.OrigenDocumento = 'GTCLIENTESSERVICIOS' AND cs.idCliente = cr.IdCliente
                LEFT JOIN dbo.GTSERVICIOS gs ON gs.idServicio = cs.idServicio
                LEFT JOIN Usuario u ON u.usu_secuencial = cr.UsuarioRegistro
                WHERE cr.IdCliente = @clienteId
                  AND ISNULL(cr.EsAutomatico, 0) = 0
                  AND ISNULL(cr.Descripcion, N'') LIKE N'%Gestión de Cartera%'" + filtroNoDuplicarInteraccionRec;
                }
            }

            if (!String.IsNullOrWhiteSpace(naturalezaFiltro))
            {
                condiciones.Add("NaturalezaCodigo = @naturalezaFiltro");
                parametros.Add(new SqlParameter("@naturalezaFiltro", naturalezaFiltro.Trim().ToUpperInvariant()));
            }

            if (aplicarVistaYPaginacion)
            {
                if (String.Equals(VistaHistorial, "CONVERSACIONES", StringComparison.OrdinalIgnoreCase))
                    condiciones.Add("NaturalezaCodigo = 'CONVERSACION'");
                else if (String.Equals(VistaHistorial, "DOCUMENTALES", StringComparison.OrdinalIgnoreCase))
                    condiciones.Add("NaturalezaCodigo = 'DOCUMENTO'");

                string texto = (txtFiltroTexto.Text ?? String.Empty).Trim();
                if (!String.IsNullOrEmpty(texto))
                {
                    condiciones.Add(@"(ISNULL(Titulo, N'') COLLATE Latin1_General_100_CI_AI LIKE @q
                        OR ISNULL(Comentario, N'') COLLATE Latin1_General_100_CI_AI LIKE @q
                        OR ISNULL(Acuerdos, N'') COLLATE Latin1_General_100_CI_AI LIKE @q
                        OR ISNULL(ArchivoNombre, N'') COLLATE Latin1_General_100_CI_AI LIKE @q
                        OR ISNULL(NumeroProceso, N'') COLLATE Latin1_General_100_CI_AI LIKE @q
                        OR ISNULL(ServicioNombre, N'') COLLATE Latin1_General_100_CI_AI LIKE @q)");
                    parametros.Add(new SqlParameter("@q", "%" + texto.Replace("[", "[[]").Replace("%", "[%]").Replace("_", "[_]") + "%"));
                }

                DateTime fDesde;
                if (DateTime.TryParseExact((txtFiltroDesde.Text ?? "").Trim(), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out fDesde))
                {
                    condiciones.Add("FechaOrden >= @fDesde");
                    parametros.Add(new SqlParameter("@fDesde", fDesde.Date));
                }
                DateTime fHasta;
                if (DateTime.TryParseExact((txtFiltroHasta.Text ?? "").Trim(), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out fHasta))
                {
                    condiciones.Add("FechaOrden < @fHasta");
                    parametros.Add(new SqlParameter("@fHasta", fHasta.Date.AddDays(1)));
                }
                if (!String.IsNullOrWhiteSpace(ddlFiltroCanal.SelectedValue))
                {
                    condiciones.Add("Canal = @canalFiltro");
                    parametros.Add(new SqlParameter("@canalFiltro", ddlFiltroCanal.SelectedValue));
                }
                if (!String.IsNullOrWhiteSpace(ddlFiltroMotivo.SelectedValue))
                {
                    condiciones.Add("Motivo = @motivoFiltro");
                    parametros.Add(new SqlParameter("@motivoFiltro", ddlFiltroMotivo.SelectedValue));
                }
                if (!String.IsNullOrWhiteSpace(ddlFiltroEstado.SelectedValue))
                {
                    condiciones.Add("Estado = @estadoFiltro");
                    parametros.Add(new SqlParameter("@estadoFiltro", ddlFiltroEstado.SelectedValue));
                }
                int autorFiltro;
                if (!String.IsNullOrWhiteSpace(ddlFiltroAutor.SelectedValue) && int.TryParse(ddlFiltroAutor.SelectedValue, out autorFiltro))
                {
                    condiciones.Add("UsuarioId = @autorFiltro");
                    parametros.Add(new SqlParameter("@autorFiltro", autorFiltro));
                }
                int ventaFiltro;
                if (!String.IsNullOrWhiteSpace(ddlFiltroVenta.SelectedValue) && int.TryParse(ddlFiltroVenta.SelectedValue, out ventaFiltro))
                {
                    condiciones.Add("VentaId = @ventaFiltro");
                    parametros.Add(new SqlParameter("@ventaFiltro", ventaFiltro));
                }
                int etiquetaFiltro;
                if (conInteracciones && !String.IsNullOrWhiteSpace(ddlFiltroEtiqueta.SelectedValue) && int.TryParse(ddlFiltroEtiqueta.SelectedValue, out etiquetaFiltro))
                {
                    condiciones.Add("EXISTS (SELECT 1 FROM dbo.Xperticia360InteraccionEtiqueta ie WHERE ie.AtencionId = q.Id AND ie.ClienteId = @clienteId AND ie.EtiquetaId = @etiquetaFiltro)");
                    parametros.Add(new SqlParameter("@etiquetaFiltro", etiquetaFiltro));
                }
            }

            string filtroVista = condiciones.Count > 0 ? (" WHERE " + String.Join(" AND ", condiciones)) : String.Empty;

            string sqlFinal = "SELECT *, COUNT(*) OVER() AS TotalFilas FROM (" + baseSql + ") q" + filtroVista +
                " ORDER BY FechaOrden DESC, Id DESC OFFSET @desde ROWS FETCH NEXT @tamano ROWS ONLY";
            parametros.Add(new SqlParameter("@desde", Math.Max(0, offset)));
            parametros.Add(new SqlParameter("@tamano", Math.Max(1, tamano)));

            DataTable tabla = Consultar(sqlFinal, parametros.ToArray());
            foreach (string col in new[] { "EtiquetaVisible", "NaturalezaVisible", "ClaseNaturaleza", "ContextoVentaVisible", "ContactoVisible", "DocumentoVisorUrl" })
                tabla.Columns.Add(col, typeof(string));
            tabla.Columns.Add("PuedeCorregir", typeof(bool));
            bool esAdmin = UsuarioEsAdministrador();

            foreach (DataRow row in tabla.Rows)
            {
                string canal = Convert.ToString(row["Canal"]);
                string motivo = Convert.ToString(row["Motivo"]);
                string nat = Convert.ToString(row["NaturalezaCodigo"]);
                string moduloOrigen = Convert.ToString(row["ModuloOrigen"]);
                bool esModuloExterno = moduloOrigen == "CRM" || moduloOrigen == "SERVICIO_CLIENTE";
                bool esEstructurada = !esModuloExterno && !String.IsNullOrWhiteSpace(canal);

                if (esModuloExterno)
                {
                    row["Comentario"] = Cliente360ComunicacionesService.SanearContenidoCorreo(Convert.ToString(row["Comentario"]));
                    row["Titulo"] = Cliente360ComunicacionesService.SanearContenidoCorreo(Convert.ToString(row["Titulo"]));
                }

                string tipoAtencion = Convert.ToString(row["TipoAtencion"]);
                if (!esModuloExterno)
                    row["Comentario"] = FormatearComentarioAutorizacionTarifa(tipoAtencion, Convert.ToString(row["Comentario"]));
                bool esCorreoAutomatico = !esModuloExterno && !esEstructurada && nat == "CONVERSACION"
                    && String.Equals(tipoAtencion, "Actividad automática", StringComparison.OrdinalIgnoreCase);

                row["NaturalezaVisible"] = esModuloExterno
                    ? (moduloOrigen == "CRM" ? "CRM · #" + row["OrigenId"] : "Servicio al Cliente · #" + row["OrigenId"])
                    : (nat == "DOCUMENTO"
                        ? "Evento documental"
                        : (nat == "SISTEMA"
                            ? (String.Equals(moduloOrigen, "COBRANZA", StringComparison.OrdinalIgnoreCase) ? "Gestión de cobranza" : "Gestión automática")
                            : (esEstructurada ? "Conversación" : (esCorreoAutomatico ? "Comunicación automática" : "Conversación histórica"))));
                row["ClaseNaturaleza"] = nat == "DOCUMENTO"
                    ? "x360-nature-badge x360-nature-documento"
                    : (nat == "SISTEMA" ? "x360-nature-badge x360-nature-sistema" : "x360-nature-badge");

                if (esModuloExterno)
                {
                    string dest = Convert.ToString(row["ContactoNombre"]);
                    row["EtiquetaVisible"] = String.IsNullOrWhiteSpace(dest)
                        ? EtiquetaCanal(canal, null)
                        : String.Format("{0} · {1}", EtiquetaCanal(canal, null), dest);
                }
                else
                {
                    row["EtiquetaVisible"] = esEstructurada
                        ? String.Format("{0} · {1}", EtiquetaCanal(canal, Convert.ToString(row["CanalOtro"])), EtiquetaMotivo(motivo, Convert.ToString(row["MotivoOtro"])))
                        : (esCorreoAutomatico ? "Correo enviado al cliente" : tipoAtencion);
                }

                if (esModuloExterno)
                {
                    row["ContextoVentaVisible"] = Convert.ToString(row["ContextoModulo"]);
                }
                else if (row["VentaId"] != DBNull.Value)
                {
                    if (Convert.ToInt32(row["VentaVigente"]) == 1)
                    {
                        string proceso = Convert.ToString(row["NumeroProceso"]);
                        string servicio = Convert.ToString(row["ServicioNombre"]);
                        row["ContextoVentaVisible"] = String.Format("Venta #{0}{1}{2}",
                            row["VentaId"],
                            String.IsNullOrWhiteSpace(proceso) ? "" : " · " + proceso,
                            String.IsNullOrWhiteSpace(servicio) ? "" : " · " + servicio);
                    }
                    else
                    {
                        row["ContextoVentaVisible"] = String.Format("Venta #{0} (no vigente en este cliente)", row["VentaId"]);
                    }
                }
                else
                {
                    string ctxMod = Convert.ToString(row["ContextoModulo"]);
                    row["ContextoVentaVisible"] = !String.IsNullOrWhiteSpace(ctxMod)
                        ? ctxMod
                        : (nat == "CONVERSACION"
                            ? (esEstructurada ? "Conversación general (sin venta)" : "Histórico (sin venta vinculada)")
                            : String.Empty);
                }

                if (row["ContactoId"] != DBNull.Value)
                {
                    row["ContactoVisible"] = Convert.ToInt32(row["ContactoVigente"]) == 1
                        ? Convert.ToString(row["ContactoNombre"])
                        : String.Format("Contacto #{0} (no vigente)", row["ContactoId"]);
                }
                else
                {
                    row["ContactoVisible"] = String.Empty;
                }

                string rutaAdjunto = Convert.ToString(row["ArchivoRuta"]);
                string origenDoc = esModuloExterno ? moduloOrigen : "GESTION";
                long idDoc = esModuloExterno ? Convert.ToInt64(row["OrigenId"]) : Convert.ToInt64(row["Id"]);
                row["DocumentoVisorUrl"] = String.IsNullOrWhiteSpace(rutaAdjunto)
                    ? String.Empty
                    : ResolveUrl(Cliente360DocumentosService.CrearEnlace(ClienteActual, UsuarioActual, origenDoc, idDoc));
                row["PuedeCorregir"] = Convert.ToInt32(row["TieneExtension"]) == 1
                    && (Convert.ToInt32(row["UsuarioId"]) == UsuarioActual || esAdmin);
            }
            return tabla;
        }

        private static string FormatearComentarioAutorizacionTarifa(string tipoAtencion, string comentario)
        {
            if (string.IsNullOrWhiteSpace(comentario))
                return comentario;

            string raw = comentario.Trim();
            if (!raw.StartsWith("{", StringComparison.Ordinal) || !raw.EndsWith("}", StringComparison.Ordinal))
                return comentario;

            if (!string.Equals(tipoAtencion, "Autorización cambio tarifa", StringComparison.OrdinalIgnoreCase)
                && raw.IndexOf("\"SolicitudId\"", StringComparison.OrdinalIgnoreCase) < 0)
                return comentario;

            try
            {
                var ser = new JavaScriptSerializer { MaxJsonLength = int.MaxValue };
                var data = ser.Deserialize<Dictionary<string, object>>(raw);
                if (data == null || !data.ContainsKey("SolicitudId"))
                    return comentario;

                Func<string, string> str = k => data.ContainsKey(k) && data[k] != null ? Convert.ToString(data[k], CultureInfo.InvariantCulture).Trim() : string.Empty;
                Func<string, string> money = k =>
                {
                    if (!data.ContainsKey(k) || data[k] == null) return string.Empty;
                    decimal v;
                    return decimal.TryParse(Convert.ToString(data[k], CultureInfo.InvariantCulture), NumberStyles.Any, CultureInfo.InvariantCulture, out v)
                        ? v.ToString("N2", new CultureInfo("es-EC"))
                        : string.Empty;
                };

                var partes = new List<string>();
                string sol = str("SolicitudId");
                string venta = str("VentaId");
                string orden = str("OrdenId");
                string estado = str("Estado");
                string cab = "Solicitud #" + sol;
                if (!string.IsNullOrEmpty(venta) && venta != "0") cab += " · Venta #" + venta;
                if (!string.IsNullOrEmpty(orden) && orden != "0") cab += " · Orden #" + orden;
                if (!string.IsNullOrEmpty(estado)) cab += " · Estado: " + estado;
                partes.Add(cab);

                string srv = str("ServicioNombre");
                string per = str("PeriodoFiscal");
                if (!string.IsNullOrEmpty(srv) || !string.IsNullOrEmpty(per))
                    partes.Add(string.IsNullOrEmpty(per) ? srv : (srv + " (" + per + ")"));

                string baseRec = money("ValorRecuperableBase");
                string tOrig = str("TarifaOriginal");
                string hOrig = money("HonorariosOriginalesTotal");
                string tSol = str("TarifaSolicitada");
                string hSol = money("HonorariosSolicitadosTotal");
                string dif = money("DiferenciaTotal");
                var detalleTarifa = new List<string>();
                if (!string.IsNullOrEmpty(baseRec)) detalleTarifa.Add("Base: $" + baseRec);
                if (!string.IsNullOrEmpty(tOrig)) detalleTarifa.Add("Tarifa original: " + tOrig + "%" + (!string.IsNullOrEmpty(hOrig) ? " ($" + hOrig + ")" : ""));
                if (!string.IsNullOrEmpty(tSol)) detalleTarifa.Add("Tarifa solicitada: " + tSol + "%" + (!string.IsNullOrEmpty(hSol) ? " ($" + hSol + ")" : ""));
                if (!string.IsNullOrEmpty(dif)) detalleTarifa.Add("Diferencia: $" + dif);
                string tAut = str("TarifaAutorizada");
                if (!string.IsNullOrEmpty(tAut)) detalleTarifa.Add("Tarifa autorizada: " + tAut + "%");
                if (detalleTarifa.Count > 0)
                    partes.Add(string.Join(" | ", detalleTarifa));

                string motivo = str("MotivoSolicitud");
                if (!string.IsNullOrEmpty(motivo)) partes.Add("Motivo: " + motivo);
                string rechazo = str("MotivoRechazo");
                if (!string.IsNullOrEmpty(rechazo)) partes.Add("Motivo rechazo: " + rechazo);

                return string.Join("\n", partes);
            }
            catch
            {
                return comentario;
            }
        }

        private static string EtiquetaCanal(string canal, string otro)
        {
            switch ((canal ?? String.Empty).ToUpperInvariant())
            {
                case "WHATSAPP": return "WhatsApp";
                case "LLAMADA": return "Llamada";
                case "REUNION": return "Reunión";
                case "CORREO": return "Correo";
                case "VISITA": return "Visita";
                case "OTRO": return String.IsNullOrWhiteSpace(otro) ? "Otro canal" : otro;
                default: return canal;
            }
        }

        private static string EtiquetaMotivo(string motivo, string otro)
        {
            switch ((motivo ?? String.Empty).ToUpperInvariant())
            {
                case "SEGUIMIENTO_GENERAL": return "Seguimiento general";
                case "COBRANZA": return "Cobranza";
                case "SERVICIO_TRAMITE": return "Servicio o trámite";
                case "CONSULTA_SOPORTE": return "Consulta / Soporte";
                case "ENTREGA_INFORMACION": return "Entrega de información";
                case "DOCUMENTOS": return "Documentos";
                case "RECLAMO": return "Reclamo";
                case "OTRO": return String.IsNullOrWhiteSpace(otro) ? "Otro motivo" : otro;
                default: return motivo;
            }
        }

        private Dictionary<int, DataTable> documentosPorAtencion;
        private Dictionary<int, DataTable> tareasPorAtencion;
        private Dictionary<int, DataTable> etiquetasPorAtencion;

        private void CargarEtiquetasPorAtencion(DataTable atenciones)
        {
            etiquetasPorAtencion = new Dictionary<int, DataTable>();
            if (atenciones == null || atenciones.Rows.Count == 0) return;
            DataTable chk = Consultar("SELECT CASE WHEN OBJECT_ID(N'dbo.Xperticia360InteraccionEtiqueta', N'U') IS NOT NULL THEN 1 ELSE 0 END");
            if (chk.Rows.Count == 0 || Convert.ToInt32(chk.Rows[0][0]) != 1) return;

            var ids = new List<int>();
            foreach (DataRow r in atenciones.Rows) ids.Add(Convert.ToInt32(r["Id"]));
            DataTable filas = Consultar(@"SELECT IE.AtencionId, E.Nombre
FROM dbo.Xperticia360InteraccionEtiqueta IE
JOIN dbo.Xperticia360Etiqueta E ON E.Id = IE.EtiquetaId
WHERE IE.ClienteId=@clienteId AND IE.AtencionId IN (" + string.Join(",", ids) + @")
ORDER BY E.Nombre ASC", new SqlParameter("@clienteId", ClienteActual));
            foreach (DataRow f in filas.Rows)
            {
                int atId = Convert.ToInt32(f["AtencionId"]);
                DataTable dt;
                if (!etiquetasPorAtencion.TryGetValue(atId, out dt))
                {
                    dt = new DataTable();
                    dt.Columns.Add("Nombre", typeof(string));
                    etiquetasPorAtencion[atId] = dt;
                }
                dt.Rows.Add(Convert.ToString(f["Nombre"]));
            }
        }

        private bool TablaInteraccionTareasExiste()
        {
            DataTable resultado = Consultar("SELECT CASE WHEN OBJECT_ID('dbo.Xperticia360InteraccionTarea', 'U') IS NOT NULL THEN 1 ELSE 0 END AS Listo");
            return resultado.Rows.Count > 0 && Convert.ToInt32(resultado.Rows[0]["Listo"]) == 1;
        }

        private bool TablaCobranzaGestionExiste()
        {
            DataTable resultado = Consultar("SELECT CASE WHEN OBJECT_ID('dbo.CobranzaGestion', 'U') IS NOT NULL AND OBJECT_ID('dbo.CobranzaRecordatorio', 'U') IS NOT NULL THEN 1 ELSE 0 END AS Listo");
            return resultado.Rows.Count > 0 && Convert.ToInt32(resultado.Rows[0]["Listo"]) == 1;
        }

        private void CargarTareasPorAtencion(DataTable atenciones)
        {
            tareasPorAtencion = new Dictionary<int, DataTable>();
            if (atenciones == null || atenciones.Rows.Count == 0 || !TablaInteraccionTareasExiste()) return;

            var ids = new List<int>();
            foreach (DataRow r in atenciones.Rows) ids.Add(Convert.ToInt32(r["Id"]));
            DataTable filas = Consultar(@"SELECT IT.AtencionId, IT.TareaId, T.tar_asunto, T.tar_fin,
    ISNULL(NULLIF(T.tar_estado, N''), N'Pendiente') AS tar_estado,
    ISNULL(NULLIF(U.usu_nombre, N''), N'Sin asignar') AS ResponsableNombre
FROM dbo.Xperticia360InteraccionTarea IT
JOIN dbo.Tarea T ON T.tar_secuencial = IT.TareaId
LEFT JOIN dbo.Usuario U ON U.usu_secuencial = T.usu_asignado
WHERE IT.ClienteId=@clienteId AND IT.AtencionId IN (" + string.Join(",", ids) + @")
ORDER BY IT.Id ASC", new SqlParameter("@clienteId", ClienteActual));
            if (filas.Rows.Count == 0) return;

            DateTime ahoraLocal = TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, TimeZoneInfo.FindSystemTimeZoneById("SA Pacific Standard Time"));
            foreach (DataRow f in filas.Rows)
            {
                int atencionId = Convert.ToInt32(f["AtencionId"]);
                DataTable dt;
                if (!tareasPorAtencion.TryGetValue(atencionId, out dt))
                {
                    dt = new DataTable();
                    dt.Columns.Add("tar_asunto", typeof(string));
                    dt.Columns.Add("ResponsableNombre", typeof(string));
                    dt.Columns.Add("tar_fin", typeof(DateTime));
                    dt.Columns.Add("EstadoVisible", typeof(string));
                    dt.Columns.Add("EstaVencida", typeof(bool));
                    tareasPorAtencion[atencionId] = dt;
                }
                string estado = Convert.ToString(f["tar_estado"]);
                DateTime fin = f["tar_fin"] == DBNull.Value ? DateTime.MaxValue : Convert.ToDateTime(f["tar_fin"]);
                bool vencida = fin < ahoraLocal
                    && !String.Equals(estado, "Completada", StringComparison.OrdinalIgnoreCase)
                    && !String.Equals(estado, "Eliminado", StringComparison.OrdinalIgnoreCase);
                string estadoVisible = vencida ? (estado + " · Vencida") : (String.Equals(estado, "Eliminado", StringComparison.OrdinalIgnoreCase) ? "Retirada en Agenda" : estado);
                dt.Rows.Add(Convert.ToString(f["tar_asunto"]), Convert.ToString(f["ResponsableNombre"]), fin, estadoVisible, vencida);
            }
        }

        private void CargarDocumentosPorAtencion(DataTable atenciones)
        {
            documentosPorAtencion = new Dictionary<int, DataTable>();
            if (atenciones == null || atenciones.Rows.Count == 0 || !TablaInteraccionDocumentosExiste()) return;

            var ids = new List<int>();
            foreach (DataRow r in atenciones.Rows) ids.Add(Convert.ToInt32(r["Id"]));
            DataTable vinculos = Consultar(
                "SELECT AtencionId, Origen, DocumentoId FROM dbo.Xperticia360InteraccionDocumento WHERE ClienteId=@clienteId AND AtencionId IN (" + string.Join(",", ids) + ") ORDER BY Id ASC",
                new SqlParameter("@clienteId", ClienteActual));
            if (vinculos.Rows.Count == 0) return;

            DataTable catalogo = ObtenerCatalogoDocsRequest(ClienteActual);
            var mapaCatalogo = new Dictionary<string, DataRow>(StringComparer.OrdinalIgnoreCase);
            foreach (DataRow d in catalogo.Rows)
            {
                string key = Convert.ToString(d["Origen"]).ToUpperInvariant() + "|" + Convert.ToInt64(d["DocumentoId"]).ToString(CultureInfo.InvariantCulture);
                if (!mapaCatalogo.ContainsKey(key)) mapaCatalogo[key] = d;
            }

            var conGestion = new HashSet<int>();
            foreach (DataRow v in vinculos.Rows)
            {
                int atencionId = Convert.ToInt32(v["AtencionId"]);
                string origen = Convert.ToString(v["Origen"]).ToUpperInvariant();
                long docId = Convert.ToInt64(v["DocumentoId"]);
                string key = origen + "|" + docId.ToString(CultureInfo.InvariantCulture);
                DataRow cat;
                if (!mapaCatalogo.TryGetValue(key, out cat)) continue;

                DataTable dt;
                if (!documentosPorAtencion.TryGetValue(atencionId, out dt))
                {
                    dt = new DataTable();
                    dt.Columns.Add("NombreVisible", typeof(string));
                    dt.Columns.Add("OrigenVisible", typeof(string));
                    dt.Columns.Add("VistaUrl", typeof(string));
                    documentosPorAtencion[atencionId] = dt;
                }
                string nombre = Convert.ToString(cat["Nombre"]);
                if (String.IsNullOrWhiteSpace(nombre)) nombre = Path.GetFileName(Convert.ToString(cat["Ruta"]).Replace('\\', '/'));
                string url = ResolveUrl(Cliente360DocumentosService.CrearEnlace(ClienteActual, UsuarioActual, origen, docId));
                dt.Rows.Add(nombre, EtiquetaOrigenDocumento(origen), url);
                if (origen == "GESTION" && docId == atencionId) conGestion.Add(atencionId);
            }

            foreach (DataRow r in atenciones.Rows)
            {
                if (conGestion.Contains(Convert.ToInt32(r["Id"])))
                    r["DocumentoVisorUrl"] = String.Empty;
            }
        }

        private sealed class GrupoFechaHistorial
        {
            public string FechaClave { get; set; }
            public string FechaTitulo { get; set; }
            public int Cantidad { get; set; }
            public string CantidadTexto { get; set; }
            public bool ExpandidoPorDefecto { get; set; }
            public bool EsHoy { get; set; }
            public DataTable Registros { get; set; }
        }

        private static List<GrupoFechaHistorial> AgruparAtencionesPorFecha(DataTable atenciones)
        {
            var grupos = new List<GrupoFechaHistorial>();
            var mapa = new Dictionary<string, GrupoFechaHistorial>(StringComparer.Ordinal);
            var cultura = CultureInfo.GetCultureInfo("es-EC");
            string hoyClave = DateTime.Today.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

            foreach (DataRow fila in atenciones.Rows)
            {
                DateTime fecha = fila["FechaOrden"] == DBNull.Value ? DateTime.MinValue : Convert.ToDateTime(fila["FechaOrden"]);
                string clave = fecha == DateTime.MinValue ? "sin-fecha" : fecha.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
                GrupoFechaHistorial grupo;
                if (!mapa.TryGetValue(clave, out grupo))
                {
                    bool esHoy = string.Equals(clave, hoyClave, StringComparison.Ordinal);
                    string titulo = fecha == DateTime.MinValue ? "Sin fecha" : fecha.ToString("d 'de' MMMM 'de' yyyy", cultura);
                    grupo = new GrupoFechaHistorial
                    {
                        FechaClave = clave,
                        FechaTitulo = titulo,
                        EsHoy = esHoy,
                        ExpandidoPorDefecto = esHoy,
                        Registros = atenciones.Clone()
                    };
                    mapa[clave] = grupo;
                    grupos.Add(grupo);
                }
                grupo.Registros.ImportRow(fila);
            }

            foreach (var g in grupos)
            {
                g.Cantidad = g.Registros.Rows.Count;
                g.CantidadTexto = g.Cantidad == 1 ? "1 gestión" : g.Cantidad + " gestiones";
            }
            return grupos;
        }

        protected void rptGruposFecha_ItemDataBound(object sender, RepeaterItemEventArgs e)
        {
            if (e.Item.ItemType != ListItemType.Item && e.Item.ItemType != ListItemType.AlternatingItem) return;
            var grupo = e.Item.DataItem as GrupoFechaHistorial;
            if (grupo == null) return;
            var rpt = e.Item.FindControl("rptHistorial") as Repeater;
            if (rpt != null)
            {
                rpt.DataSource = grupo.Registros;
                rpt.DataBind();
            }
        }

        protected void rptHistorial_ItemDataBound(object sender, RepeaterItemEventArgs e)
        {
            if (e.Item.ItemType != ListItemType.Item && e.Item.ItemType != ListItemType.AlternatingItem) return;
            var rv = e.Item.DataItem as DataRowView;
            if (rv == null) return;
            int atencionId = Convert.ToInt32(rv["Id"]);
            var rpt = e.Item.FindControl("rptDocsVinculados") as Repeater;
            if (rpt != null && documentosPorAtencion != null)
            {
                DataTable dt;
                if (documentosPorAtencion.TryGetValue(atencionId, out dt))
                {
                    rpt.DataSource = dt;
                    rpt.DataBind();
                }
            }
            var rptTareas = e.Item.FindControl("rptTareasVinculadas") as Repeater;
            if (rptTareas != null && tareasPorAtencion != null)
            {
                DataTable dtTareas;
                if (tareasPorAtencion.TryGetValue(atencionId, out dtTareas))
                {
                    rptTareas.DataSource = dtTareas;
                    rptTareas.DataBind();
                }
            }
            var rptEtiq = e.Item.FindControl("rptEtiquetasInteraccion") as Repeater;
            if (rptEtiq != null && etiquetasPorAtencion != null)
            {
                DataTable dtEtiq;
                if (etiquetasPorAtencion.TryGetValue(atencionId, out dtEtiq))
                {
                    rptEtiq.DataSource = dtEtiq;
                    rptEtiq.DataBind();
                }
            }
        }

        private void CargarAtenciones()
        {
            DataTable atenciones = ObtenerAtencionesPaginadas(PaginaHistorial, TamanoPaginaHistorial);
            if (atenciones.Rows.Count == 0 && PaginaHistorial > 0)
            {
                PaginaHistorial = 0;
                atenciones = ObtenerAtencionesPaginadas(0, TamanoPaginaHistorial);
            }
            CargarDocumentosPorAtencion(atenciones);
            CargarTareasPorAtencion(atenciones);
            CargarEtiquetasPorAtencion(atenciones);
            ActualizarResumenFiltrosActivos();
            rptGruposFecha.DataSource = AgruparAtencionesPorFecha(atenciones);
            rptGruposFecha.DataBind();
            lblSinHistorial.Visible = atenciones.Rows.Count == 0;

            int totalFilas = atenciones.Rows.Count > 0 ? Convert.ToInt32(atenciones.Rows[0]["TotalFilas"]) : 0;
            int totalPaginas = Math.Max(1, (int)Math.Ceiling(totalFilas / (double)TamanoPaginaHistorial));
            pnlPaginacionHistorial.Visible = totalFilas > 0;
            int desde = totalFilas == 0 ? 0 : (PaginaHistorial * TamanoPaginaHistorial) + 1;
            int hasta = (PaginaHistorial * TamanoPaginaHistorial) + atenciones.Rows.Count;
            lblPaginaHistorial.Text = String.Format("Mostrando {0}–{1} de {2} · Página {3} de {4}", desde, hasta, totalFilas, PaginaHistorial + 1, totalPaginas);
            btnHistorialAnterior.Enabled = PaginaHistorial > 0;
            btnHistorialSiguiente.Enabled = (PaginaHistorial + 1) < totalPaginas;

            lnkVistaConversaciones.CssClass = "x360-timeline-tab" + (VistaHistorial == "CONVERSACIONES" ? " is-active" : "");
            lnkVistaActividadCompleta.CssClass = "x360-timeline-tab" + (VistaHistorial == "TODAS" ? " is-active" : "");
            lnkVistaDocumentales.CssClass = "x360-timeline-tab" + (VistaHistorial == "DOCUMENTALES" ? " is-active" : "");

            DataTable resumen = ObtenerAtencionesConsulta(false, false, 0, 25);
            gvResumen.DataSource = resumen;
            gvResumen.DataBind();
            DataTable ultimasGestiones;
            try
            {
                ultimasGestiones = ObtenerAtencionesConsulta(false, false, 0, 5, "CONVERSACION");
                lblSinGestionesResumen.CssClass = "x360-conv-empty";
                lblSinGestionesResumen.Text = "No hay conversaciones registradas para este cliente. Las interacciones de Comercial, Cobranza y Servicio al Cliente aparecerán aquí.";
            }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.TraceError("Cliente360 Últimas conversaciones (cliente {0}): {1}", ClienteActual, ex);
                ultimasGestiones = resumen.Clone();
                lblSinGestionesResumen.CssClass = "x360-conv-empty x360-conv-error";
                lblSinGestionesResumen.Text = "No fue posible recuperar las conversaciones recientes. Intente actualizar la página.";
            }
            rptUltimasGestiones.DataSource = ultimasGestiones;
            rptUltimasGestiones.DataBind();
            int totalConv = ultimasGestiones.Rows.Count > 0 && ultimasGestiones.Columns.Contains("TotalFilas")
                ? Convert.ToInt32(ultimasGestiones.Rows[0]["TotalFilas"])
                : ultimasGestiones.Rows.Count;
            if (lblUltimasConvCount != null)
                lblUltimasConvCount.Text = totalConv == 0 ? "0" : (totalConv > ultimasGestiones.Rows.Count ? ultimasGestiones.Rows.Count + " de " + totalConv : totalConv.ToString(CultureInfo.InvariantCulture));
            lblSinGestionesResumen.Visible = ultimasGestiones.Rows.Count == 0;
            CargarProximasAccionesCliente();
            CargarPreferenciasCliente();
            CargarAlertasManualesCliente();
        }

        private void CargarAccionesResumenPortada(int clienteId)
        {
            var dt = new DataTable();
            dt.Columns.Add("Titulo", typeof(string));
            dt.Columns.Add("Detalle", typeof(string));
            dt.Columns.Add("Estado", typeof(string));
            dt.Columns.Add("ClaseEstado", typeof(string));

            try
            {
                DataTable tareas = Cliente360TareasService.ListarProximasYVencidas(clienteId);
                foreach (DataRow r in tareas.Rows)
                {
                    bool vencida = Convert.ToBoolean(r["EstaVencida"]);
                    dt.Rows.Add(
                        Convert.ToString(r["tar_asunto"]),
                        "Resp: " + Convert.ToString(r["ResponsableNombre"]) + " · Vence: " + FormatearFecha(r["tar_fin"]),
                        vencida ? "Vencida" : "Vigente",
                        vencida ? "x360-action-danger" : "x360-action-info");
                    if (dt.Rows.Count >= 4) break;
                }
            }
            catch { }

            try
            {
                DataTable alertas = Cliente360AlertasService.ListarManuales(clienteId, false);
                foreach (DataRow r in alertas.Rows)
                {
                    if (dt.Rows.Count >= 6) break;
                    dt.Rows.Add(
                        "Alerta: " + Convert.ToString(r["Titulo"]),
                        "Prioridad " + Convert.ToString(r["Prioridad"]) + " · " + Convert.ToString(r["Motivo"]),
                        Convert.ToString(r["Estado"]),
                        "x360-action-danger");
                }
            }
            catch { }

            try
            {
                DataTable prefs = Cliente360PreferenciasService.ListarVigentes(clienteId);
                if (prefs.Rows.Count > 0 && dt.Rows.Count < 6)
                {
                    DataRow p = prefs.Rows[0];
                    dt.Rows.Add(
                        "Preferencia: " + Convert.ToString(p["CanalPreferido"]),
                        Convert.ToString(p["FranjaHoraria"]),
                        prefs.Rows.Count == 1 ? "Vigente" : prefs.Rows.Count + " vigentes",
                        "x360-action-info");
                }
            }
            catch { }

            rptAccionesResumen.DataSource = dt;
            rptAccionesResumen.DataBind();
            lblSinAccionesResumen.Visible = dt.Rows.Count == 0;
        }

        private void AbrirGestionesConVista(string vista)
        {
            if (ClienteActual <= 0) return;
            VistaHistorial = vista;
            PaginaHistorial = 0;
            pnlAgregarComentario.Attributes["data-x360-open"] = "1";
            CargarAtenciones();
        }

        protected void lnkKpiConversaciones_Click(object sender, EventArgs e) { AbrirGestionesConVista("CONVERSACIONES"); }
        protected void lnkKpiDocumentales_Click(object sender, EventArgs e) { AbrirGestionesConVista("DOCUMENTALES"); }
        protected void lnkKpiCompromisos_Click(object sender, EventArgs e) { AbrirGestionesConVista("TODAS"); }
        protected void lnkKpiAlertas_Click(object sender, EventArgs e) { AbrirGestionesConVista("TODAS"); }
        protected void lnkKpiPreferencias_Click(object sender, EventArgs e) { AbrirGestionesConVista("TODAS"); }

        private void CargarAlertasManualesCliente()
        {
            DataTable dt = Cliente360AlertasService.ListarManuales(ClienteActual, MostrarAlertasResueltas);
            foreach (string c in new[] { "EstadoVisible" }) dt.Columns.Add(c, typeof(string));
            foreach (string c in new[] { "PuedeAtender", "PuedeResolver", "PuedeReabrir" }) dt.Columns.Add(c, typeof(bool));
            bool esAdmin = UsuarioEsAdministrador();
            foreach (DataRow r in dt.Rows)
            {
                string est = Convert.ToString(r["Estado"]).ToUpperInvariant();
                int autorId = Convert.ToInt32(r["UsuarioRegistroId"]);
                int respId = Convert.ToInt32(r["ResponsableId"]);
                bool puedeOperar = UsuarioActual == respId || UsuarioActual == autorId || esAdmin;
                r["EstadoVisible"] = est == "ABIERTA" ? "Abierta" : (est == "ATENDIDA" ? "Atendida" : "Resuelta");
                r["PuedeAtender"] = est == "ABIERTA" && puedeOperar;
                r["PuedeResolver"] = (est == "ABIERTA" || est == "ATENDIDA") && puedeOperar;
                r["PuedeReabrir"] = est == "RESUELTA" && (UsuarioActual == autorId || esAdmin);
            }
            rptAlertasManuales.DataSource = dt;
            rptAlertasManuales.DataBind();
            lblSinAlertasManuales.Visible = dt.Rows.Count == 0;
            lnkToggleAlertasResueltas.Text = MostrarAlertasResueltas ? "Ocultar resueltas" : "Ver resueltas";
        }

        protected void lnkToggleAlertasResueltas_Click(object sender, EventArgs e)
        {
            if (ClienteActual <= 0) return;
            MostrarAlertasResueltas = !MostrarAlertasResueltas;
            pnlAgregarComentario.Attributes["data-x360-open"] = "1";
            CargarAlertasManualesCliente();
        }

        protected void lnkNuevaAlertaCliente_Click(object sender, EventArgs e)
        {
            if (ClienteActual <= 0) return;
            pnlAgregarComentario.Attributes["data-x360-open"] = "1";
            AbrirModalAlertaNueva(null);
        }

        private void AbrirModalAlertaNueva(int? atencionId)
        {
            hfAlertaAccion.Value = "ALTA";
            hfAlertaId.Value = "";
            hfAlertaAtencionId.Value = atencionId.HasValue ? atencionId.Value.ToString(CultureInfo.InvariantCulture) : "";
            lblAlertaModalTitulo.Text = "Nueva alerta manual";
            lblAlertaOrigen.Text = atencionId.HasValue
                ? ("Origen: Interacción #" + atencionId.Value + " del cliente")
                : ("Origen: Cliente #" + ClienteActual + " · " + HttpUtility.HtmlEncode(lblNombreCliente.Text));
            pnlAlertaCamposAlta.Visible = true;
            pnlAlertaDetalleEstado.Visible = false;
            lblAlertaError.Visible = false;
            txtAlertaTitulo.Text = String.Empty;
            txtAlertaMotivo.Text = String.Empty;
            txtAlertaFechaObjetivo.Text = String.Empty;
            ddlAlertaPrioridad.SelectedValue = "MEDIA";

            DataTable responsables = Consultar("SELECT usu_secuencial, usu_nombre FROM dbo.Usuario WHERE usu_estado='A' ORDER BY usu_nombre");
            ddlAlertaResponsable.Items.Clear();
            ddlAlertaResponsable.Items.Add(new ListItem("Seleccione un responsable", ""));
            foreach (DataRow u in responsables.Rows)
                ddlAlertaResponsable.Items.Add(new ListItem(Convert.ToString(u["usu_nombre"]), Convert.ToString(u["usu_secuencial"])));
            if (ddlAlertaResponsable.Items.FindByValue(UsuarioActual.ToString(CultureInfo.InvariantCulture)) != null)
                ddlAlertaResponsable.SelectedValue = UsuarioActual.ToString(CultureInfo.InvariantCulture);

            ddlAlertaVenta.Items.Clear();
            ddlAlertaVenta.Items.Add(new ListItem("Sin venta específica", ""));
            foreach (ListItem it in ddlVentaInteraccion.Items)
                if (!String.IsNullOrEmpty(it.Value)) ddlAlertaVenta.Items.Add(new ListItem(it.Text, it.Value));

            pnlAlertaModal.Attributes["data-x360-open"] = "1";
        }

        protected void rptAlertasManuales_ItemCommand(object source, RepeaterCommandEventArgs e)
        {
            if (ClienteActual <= 0) return;
            int alertaId;
            if (!int.TryParse(Convert.ToString(e.CommandArgument), out alertaId) || alertaId <= 0) return;
            pnlAgregarComentario.Attributes["data-x360-open"] = "1";

            if (e.CommandName == "Historial")
            {
                try
                {
                    DataTable cambios = Cliente360AlertasService.ListarCambiosAlerta(Session, ClienteActual, alertaId);
                    var tabla = new DataTable();
                    foreach (string c in new[] { "AccionVisible", "ActorNombre", "FechaLocal", "Motivo", "ResumenAntes", "ResumenDespues" })
                        tabla.Columns.Add(c, typeof(string));
                    TimeZoneInfo zona = TimeZoneInfo.FindSystemTimeZoneById("SA Pacific Standard Time");
                    foreach (DataRow row in cambios.Rows)
                    {
                        DateTime utc = DateTime.SpecifyKind(Convert.ToDateTime(row["FechaUtc"]), DateTimeKind.Utc);
                        string fecha = TimeZoneInfo.ConvertTimeFromUtc(utc, zona).ToString("dd MMM yyyy - HH:mm", new CultureInfo("es-EC"));
                        tabla.Rows.Add(Convert.ToString(row["Accion"]), Convert.ToString(row["ActorNombre"]), fecha,
                            Convert.ToString(row["Detalle"]),
                            "Estado: " + (row["EstadoAnterior"] == DBNull.Value ? "—" : Convert.ToString(row["EstadoAnterior"])),
                            "Estado: " + Convert.ToString(row["EstadoNuevo"]));
                    }
                    lblCambiosTitulo.Text = "Historial de alerta #" + alertaId;
                    rptHistorialCambios.DataSource = tabla;
                    rptHistorialCambios.DataBind();
                    pnlHistorialCambios.Attributes["data-x360-open"] = "1";
                }
                catch (Exception ex) { MostrarMensaje(HttpUtility.HtmlEncode(ex.Message), false); }
                return;
            }

            string accion = e.CommandName == "Atender" ? "ATENDIDA" : (e.CommandName == "Resolver" ? "RESUELTA" : "ABIERTA");
            hfAlertaAccion.Value = accion;
            hfAlertaId.Value = alertaId.ToString(CultureInfo.InvariantCulture);
            lblAlertaModalTitulo.Text = accion == "ATENDIDA" ? "Atender alerta #" + alertaId
                : (accion == "RESUELTA" ? "Resolver alerta #" + alertaId : "Reabrir alerta #" + alertaId);
            lblAlertaOrigen.Text = "Cambio de estado de alerta manual #" + alertaId;
            lblAlertaDetalleLabel.Text = accion == "RESUELTA" ? "Explicación de resolución *"
                : (accion == "ABIERTA" ? "Motivo de reapertura *" : "Nota de atención (opcional)");
            pnlAlertaCamposAlta.Visible = false;
            pnlAlertaDetalleEstado.Visible = true;
            txtAlertaDetalleEstado.Text = String.Empty;
            lblAlertaError.Visible = false;
            pnlAlertaModal.Attributes["data-x360-open"] = "1";
        }

        protected void btnGuardarAlerta_Click(object sender, EventArgs e)
        {
            if (ClienteActual <= 0) return;
            pnlAgregarComentario.Attributes["data-x360-open"] = "1";
            pnlAlertaModal.Attributes["data-x360-open"] = "1";
            lblAlertaError.Visible = false;

            try
            {
                if (hfAlertaAccion.Value == "ALTA")
                {
                    int respId;
                    if (!int.TryParse(ddlAlertaResponsable.SelectedValue, out respId) || respId <= 0)
                        throw new InvalidOperationException("Seleccione un responsable activo.");
                    int? atencionId = null;
                    int aId;
                    if (int.TryParse(hfAlertaAtencionId.Value, out aId) && aId > 0) atencionId = aId;
                    int? ventaId = null;
                    int vId;
                    if (int.TryParse(ddlAlertaVenta.SelectedValue, out vId) && vId > 0) ventaId = vId;
                    DateTime? fechaObj = null;
                    DateTime f;
                    if (!String.IsNullOrWhiteSpace(txtAlertaFechaObjetivo.Text))
                    {
                        if (!DateTime.TryParseExact(txtAlertaFechaObjetivo.Text.Trim(), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out f))
                            throw new InvalidOperationException("Ingrese una fecha objetivo válida.");
                        fechaObj = f;
                    }
                    Cliente360AlertasService.CrearManual(Session, ClienteActual, atencionId, ventaId,
                        txtAlertaTitulo.Text, txtAlertaMotivo.Text, ddlAlertaPrioridad.SelectedValue, respId, fechaObj);
                    pnlAlertaModal.Attributes.Remove("data-x360-open");
                    CargarAlertasManualesCliente();
                    MostrarMensaje("Alerta manual creada correctamente.", true);
                    return;
                }

                int alertaId;
                if (!int.TryParse(hfAlertaId.Value, out alertaId) || alertaId <= 0)
                    throw new InvalidOperationException("Alerta no válida.");
                Cliente360AlertasService.CambiarEstado(Session, ClienteActual, alertaId, hfAlertaAccion.Value, txtAlertaDetalleEstado.Text);
                pnlAlertaModal.Attributes.Remove("data-x360-open");
                CargarAlertasManualesCliente();
                MostrarMensaje("Alerta #" + alertaId + " actualizada correctamente.", true);
            }
            catch (Exception ex)
            {
                lblAlertaError.Text = HttpUtility.HtmlEncode(ex.Message);
                lblAlertaError.Visible = true;
            }
        }

        private void CargarPreferenciasCliente()
        {
            DataTable dt = Cliente360PreferenciasService.ListarVigentes(ClienteActual);
            dt.Columns.Add("CanalVisible", typeof(string));
            dt.Columns.Add("HorarioVisible", typeof(string));
            dt.Columns.Add("PuedeModificar", typeof(bool));
            bool esAdmin = UsuarioEsAdministrador();
            foreach (DataRow r in dt.Rows)
            {
                r["CanalVisible"] = EtiquetaCanal(Convert.ToString(r["CanalPreferido"]), null);
                string dias = Convert.ToString(r["DiasAtencion"]);
                string franja = Convert.ToString(r["FranjaHoraria"]);
                r["HorarioVisible"] = (dias + " " + franja).Trim();
                r["PuedeModificar"] = Convert.ToInt32(r["UsuarioRegistroId"]) == UsuarioActual || esAdmin;
            }
            rptPreferenciasVigentes.DataSource = dt;
            rptPreferenciasVigentes.DataBind();
            lblSinPreferencias.Visible = dt.Rows.Count == 0;
        }

        protected void lnkNuevaPreferencia_Click(object sender, EventArgs e)
        {
            if (ClienteActual <= 0) return;
            pnlAgregarComentario.Attributes["data-x360-open"] = "1";
            hfPrefAccion.Value = "ALTA";
            hfPrefRetirarId.Value = "";
            lblPrefModalTitulo.Text = "Registrar o actualizar preferencia";
            pnlPrefCamposAlta.Visible = true;
            pnlPrefMotivoCambio.Visible = false;
            lblPrefError.Visible = false;

            ddlPrefContacto.Items.Clear();
            ddlPrefContacto.Items.Add(new ListItem("General del cliente", ""));
            foreach (ListItem it in ddlContactoInteraccion.Items)
            {
                if (!String.IsNullOrEmpty(it.Value))
                    ddlPrefContacto.Items.Add(new ListItem("Contacto: " + it.Text, it.Value));
            }
            if (ddlPrefCanal.Items.Count > 0) ddlPrefCanal.SelectedIndex = 0;
            txtPrefDias.Text = String.Empty;
            txtPrefFranja.Text = String.Empty;
            txtPrefCondiciones.Text = String.Empty;
            txtPrefProcedencia.Text = String.Empty;
            txtPrefConfirmadoPor.Text = String.Empty;
            DateTime ahoraLocal = TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, TimeZoneInfo.FindSystemTimeZoneById("SA Pacific Standard Time"));
            txtPrefFechaConfirmacion.Text = ahoraLocal.ToString("yyyy-MM-ddTHH:mm", CultureInfo.InvariantCulture);
            pnlPreferenciaModal.Attributes["data-x360-open"] = "1";
        }

        protected void rptPreferenciasVigentes_ItemCommand(object source, RepeaterCommandEventArgs e)
        {
            if (ClienteActual <= 0 || e.CommandName != "Retirar") return;
            pnlAgregarComentario.Attributes["data-x360-open"] = "1";
            hfPrefAccion.Value = "RETIRAR";
            hfPrefRetirarId.Value = Convert.ToString(e.CommandArgument);
            lblPrefModalTitulo.Text = "Retirar preferencia vigente";
            pnlPrefCamposAlta.Visible = false;
            pnlPrefMotivoCambio.Visible = true;
            txtPrefMotivoRetiro.Text = String.Empty;
            lblPrefError.Visible = false;
            pnlPreferenciaModal.Attributes["data-x360-open"] = "1";
        }

        protected void btnGuardarPreferencia_Click(object sender, EventArgs e)
        {
            if (ClienteActual <= 0) return;
            pnlAgregarComentario.Attributes["data-x360-open"] = "1";
            pnlPreferenciaModal.Attributes["data-x360-open"] = "1";
            lblPrefError.Visible = false;

            try
            {
                if (hfPrefAccion.Value == "RETIRAR")
                {
                    int prefId;
                    if (!int.TryParse(hfPrefRetirarId.Value, out prefId) || prefId <= 0)
                        throw new InvalidOperationException("Preferencia no válida.");
                    Cliente360PreferenciasService.Retirar(Session, ClienteActual, prefId, txtPrefMotivoRetiro.Text);
                    pnlPreferenciaModal.Attributes.Remove("data-x360-open");
            pnlAlertaModal.Attributes.Remove("data-x360-open");
                    CargarPreferenciasCliente();
                    MostrarMensaje("Preferencia retirada correctamente.", true);
                    return;
                }

                int? contactoId = null;
                if (!String.IsNullOrWhiteSpace(ddlPrefContacto.SelectedValue))
                {
                    int cId;
                    if (int.TryParse(ddlPrefContacto.SelectedValue, out cId) && cId > 0) contactoId = cId;
                }
                DateTime fechaConf;
                string[] fmts = { "yyyy-MM-dd'T'HH:mm", "yyyy-MM-dd'T'HH:mm:ss", "yyyy-MM-dd HH:mm" };
                if (!DateTime.TryParseExact((txtPrefFechaConfirmacion.Text ?? "").Trim(), fmts, CultureInfo.InvariantCulture, DateTimeStyles.None, out fechaConf))
                    throw new InvalidOperationException("Ingrese una fecha de confirmación válida.");

                Cliente360PreferenciasService.Registrar(Session, ClienteActual, contactoId,
                    ddlPrefCanal.SelectedValue, txtPrefDias.Text, txtPrefFranja.Text, txtPrefCondiciones.Text,
                    txtPrefProcedencia.Text, txtPrefConfirmadoPor.Text, fechaConf);
                pnlPreferenciaModal.Attributes.Remove("data-x360-open");
            pnlAlertaModal.Attributes.Remove("data-x360-open");
                CargarPreferenciasCliente();
                MostrarMensaje("Preferencia de atención registrada correctamente.", true);
            }
            catch (Exception ex)
            {
                lblPrefError.Text = HttpUtility.HtmlEncode(ex.Message);
                lblPrefError.Visible = true;
            }
        }

        protected void lnkHistorialPreferencias_Click(object sender, EventArgs e)
        {
            if (ClienteActual <= 0) return;
            pnlAgregarComentario.Attributes["data-x360-open"] = "1";
            try
            {
                DataTable hist = Cliente360PreferenciasService.ListarHistorial(Session, ClienteActual);
                var tabla = new DataTable();
                foreach (string c in new[] { "AccionVisible", "ActorNombre", "FechaLocal", "Motivo", "ResumenAntes", "ResumenDespues" })
                    tabla.Columns.Add(c, typeof(string));

                TimeZoneInfo zona = TimeZoneInfo.FindSystemTimeZoneById("SA Pacific Standard Time");
                foreach (DataRow row in hist.Rows)
                {
                    DateTime utc = DateTime.SpecifyKind(Convert.ToDateTime(row["FechaRegistroUtc"]), DateTimeKind.Utc);
                    string fecha = TimeZoneInfo.ConvertTimeFromUtc(utc, zona).ToString("dd MMM yyyy - HH:mm", new CultureInfo("es-EC"));
                    string detalle = String.Format("{0} · {1} | {2} {3} | Confirmó: {4} ({5})",
                        row["AlcanceNombre"], EtiquetaCanal(Convert.ToString(row["CanalPreferido"]), null),
                        row["DiasAtencion"], row["FranjaHoraria"], row["ConfirmadoPor"], FormatearFecha(row["FechaConfirmacion"]));
                    string cierre = Convert.ToString(row["Estado"]) == "VIGENTE"
                        ? "Estado: VIGENTE"
                        : String.Format("{0} por {1}", row["Estado"], row["UsuarioCierreNombre"]);
                    tabla.Rows.Add(Convert.ToString(row["Estado"]), Convert.ToString(row["UsuarioRegistroNombre"]), fecha,
                        Convert.ToString(row["MotivoCambio"]), detalle, cierre);
                }
                lblCambiosTitulo.Text = "Historial de preferencias del cliente";
                rptHistorialCambios.DataSource = tabla;
                rptHistorialCambios.DataBind();
                pnlHistorialCambios.Attributes["data-x360-open"] = "1";
            }
            catch (Exception ex)
            {
                MostrarMensaje(HttpUtility.HtmlEncode(ex.Message), false);
            }
        }

        private void CargarProximasAccionesCliente()
        {
            DataTable dt = Cliente360TareasService.ListarProximasYVencidas(ClienteActual);
            dt.Columns.Add("EstadoVisible", typeof(string));
            dt.Columns.Add("EstaVencida", typeof(bool));
            DateTime ahoraLocal = TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, TimeZoneInfo.FindSystemTimeZoneById("SA Pacific Standard Time"));
            foreach (DataRow r in dt.Rows)
            {
                string est = Convert.ToString(r["tar_estado"]);
                DateTime fin = r["tar_fin"] == DBNull.Value ? DateTime.MaxValue : Convert.ToDateTime(r["tar_fin"]);
                bool vencida = fin < ahoraLocal;
                r["EstaVencida"] = vencida;
                r["EstadoVisible"] = vencida ? (est + " · Vencida") : est;
            }
            rptProximasAcciones.DataSource = dt;
            rptProximasAcciones.DataBind();
            lblSinProximasAcciones.Visible = dt.Rows.Count == 0;
        }

        protected void rptProximasAcciones_ItemCommand(object source, RepeaterCommandEventArgs e)
        {
            if (ClienteActual <= 0 || e.CommandName != "HistorialTarea") return;
            int tareaId;
            if (!int.TryParse(Convert.ToString(e.CommandArgument), out tareaId) || tareaId <= 0) return;
            pnlAgregarComentario.Attributes["data-x360-open"] = "1";
            try
            {
                DataTable cambios = Cliente360TareasService.ListarCambiosTarea(Session, ClienteActual, tareaId);
                var tabla = new DataTable();
                foreach (string c in new[] { "AccionVisible", "ActorNombre", "FechaLocal", "Motivo", "ResumenAntes", "ResumenDespues" })
                    tabla.Columns.Add(c, typeof(string));

                TimeZoneInfo zona = TimeZoneInfo.FindSystemTimeZoneById("SA Pacific Standard Time");
                foreach (DataRow row in cambios.Rows)
                {
                    DateTime utc = DateTime.SpecifyKind(Convert.ToDateTime(row["FechaUtc"]), DateTimeKind.Utc);
                    string fecha = TimeZoneInfo.ConvertTimeFromUtc(utc, zona).ToString("dd MMM yyyy - HH:mm", new CultureInfo("es-EC"));
                    string antes = String.Format("Estado: {0} | Resp: {1} | Vence: {2}",
                        row["EstadoAnterior"], row["RespAntesNombre"], row["VencimientoAnterior"] == DBNull.Value ? "—" : FormatearFecha(row["VencimientoAnterior"]));
                    string despues = String.Format("Estado: {0} | Resp: {1} | Vence: {2}",
                        row["EstadoNuevo"], row["RespDespNombre"], row["VencimientoNuevo"] == DBNull.Value ? "—" : FormatearFecha(row["VencimientoNuevo"]));
                    tabla.Rows.Add(Convert.ToString(row["Accion"]), Convert.ToString(row["ActorNombre"]), fecha, Convert.ToString(row["Motivo"]), antes, despues);
                }
                lblCambiosTitulo.Text = "Historial de tarea #" + tareaId;
                rptHistorialCambios.DataSource = tabla;
                rptHistorialCambios.DataBind();
                pnlHistorialCambios.Attributes["data-x360-open"] = "1";
            }
            catch (Exception ex)
            {
                MostrarMensaje(HttpUtility.HtmlEncode(ex.Message), false);
            }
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
            if (ClienteActual > 0)
            {
                PaginaHistorial = 0;
                pnlAgregarComentario.Attributes["data-x360-open"] = "1";
                CargarAtenciones();
            }
        }

        protected void lnkVistaHistorial_Click(object sender, EventArgs e)
        {
            var boton = sender as LinkButton;
            if (ClienteActual <= 0 || boton == null) return;
            VistaHistorial = boton.CommandArgument;
            PaginaHistorial = 0;
            pnlAgregarComentario.Attributes["data-x360-open"] = "1";
            CargarAtenciones();
        }

        protected void btnHistorialAnterior_Click(object sender, EventArgs e)
        {
            if (ClienteActual <= 0) return;
            if (PaginaHistorial > 0) PaginaHistorial--;
            pnlAgregarComentario.Attributes["data-x360-open"] = "1";
            CargarAtenciones();
        }

        private void ActualizarResumenFiltrosActivos()
        {
            var activos = new List<string>();
            if (!String.IsNullOrWhiteSpace(txtFiltroTexto.Text)) activos.Add("Texto: «" + txtFiltroTexto.Text.Trim() + "»");
            if (!String.IsNullOrWhiteSpace(txtFiltroDesde.Text)) activos.Add("Desde: " + txtFiltroDesde.Text);
            if (!String.IsNullOrWhiteSpace(txtFiltroHasta.Text)) activos.Add("Hasta: " + txtFiltroHasta.Text);
            if (!String.IsNullOrWhiteSpace(ddlFiltroCanal.SelectedValue)) activos.Add("Canal: " + ddlFiltroCanal.SelectedItem.Text);
            if (!String.IsNullOrWhiteSpace(ddlFiltroMotivo.SelectedValue)) activos.Add("Motivo: " + ddlFiltroMotivo.SelectedItem.Text);
            if (!String.IsNullOrWhiteSpace(ddlFiltroEstado.SelectedValue)) activos.Add("Estado: " + ddlFiltroEstado.SelectedItem.Text);
            if (!String.IsNullOrWhiteSpace(ddlFiltroAutor.SelectedValue)) activos.Add("Autor: " + ddlFiltroAutor.SelectedItem.Text);
            if (!String.IsNullOrWhiteSpace(ddlFiltroVenta.SelectedValue)) activos.Add("Venta: #" + ddlFiltroVenta.SelectedValue);
            if (!String.IsNullOrWhiteSpace(ddlFiltroEtiqueta.SelectedValue)) activos.Add("Etiqueta: " + ddlFiltroEtiqueta.SelectedItem.Text);
            lblFiltrosActivos.Visible = activos.Count > 0;
            if (activos.Count > 0)
                lblFiltrosActivos.Text = HttpUtility.HtmlEncode("Filtros activos: " + String.Join(" · ", activos) + " (la búsqueda de texto consulta contenido registrado y metadatos/nombres de documentos).");
        }

        protected void btnAplicarFiltros_Click(object sender, EventArgs e)
        {
            if (ClienteActual <= 0) return;
            PaginaHistorial = 0;
            pnlAgregarComentario.Attributes["data-x360-open"] = "1";
            CargarAtenciones();
        }

        protected void lnkLimpiarFiltros_Click(object sender, EventArgs e)
        {
            if (ClienteActual <= 0) return;
            LimpiarControlesFiltroHistorial();
            PaginaHistorial = 0;
            pnlAgregarComentario.Attributes["data-x360-open"] = "1";
            CargarAtenciones();
        }

        protected void btnHistorialSiguiente_Click(object sender, EventArgs e)
        {
            if (ClienteActual <= 0) return;
            PaginaHistorial++;
            pnlAgregarComentario.Attributes["data-x360-open"] = "1";
            CargarAtenciones();
        }

        private bool UsuarioEsAdministrador()
        {
            if (UsuarioActual <= 0) return false;
            DataTable dt = Consultar("SELECT ISNULL(tipoUsuario, 0) FROM dbo.Usuario WHERE usu_secuencial=@u AND usu_estado='A'", new SqlParameter("@u", UsuarioActual));
            return dt.Rows.Count > 0 && Convert.ToInt32(dt.Rows[0][0]) == AccesoAdministrador.TipoUsuarioAdministrador;
        }

        protected void rptHistorial_ItemCommand(object source, RepeaterCommandEventArgs e)
        {
            if (ClienteActual <= 0) return;
            int atencionId;
            if (!int.TryParse(Convert.ToString(e.CommandArgument), out atencionId) || atencionId <= 0) return;
            pnlAgregarComentario.Attributes["data-x360-open"] = "1";

            if (e.CommandName == "Corregir")
                AbrirModalCorreccion(atencionId);
            else if (e.CommandName == "Historial")
                AbrirModalCambios(atencionId);
            else if (e.CommandName == "Tarea")
                AbrirModalTarea(atencionId);
            else if (e.CommandName == "Alerta")
                AbrirModalAlertaNueva(atencionId);
        }

        private void AbrirModalTarea(int atencionId)
        {
            try
            {
                DataRow row = Cliente360InteraccionesService.Obtener(Session, ClienteActual, atencionId);
                hfTareaAtencionId.Value = atencionId.ToString(CultureInfo.InvariantCulture);
                hfTareaOperacionId.Value = Guid.NewGuid().ToString("D");
                rblTareaModo.SelectedValue = "NUEVA";
                lblTareaOrigen.Text = String.Format("Interacción #{0} · {1}{2}",
                    atencionId,
                    HttpUtility.HtmlEncode(Convert.ToString(row["Titulo"])),
                    row["VentaId"] == DBNull.Value ? "" : " · Venta #" + row["VentaId"]);
                txtTareaAsunto.Text = Convert.ToString(row["Titulo"]);
                string acuerdos = Convert.ToString(row["Acuerdos"]);
                txtTareaDescripcion.Text = String.IsNullOrWhiteSpace(acuerdos) ? Convert.ToString(row["Comentario"]) : acuerdos;

                DateTime ahoraLocal = TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, TimeZoneInfo.FindSystemTimeZoneById("SA Pacific Standard Time"));
                txtTareaInicio.Text = ahoraLocal.ToString("yyyy-MM-ddTHH:mm", CultureInfo.InvariantCulture);
                txtTareaVencimiento.Text = ahoraLocal.AddDays(1).ToString("yyyy-MM-ddTHH:mm", CultureInfo.InvariantCulture);

                DataTable responsables = Consultar("SELECT usu_secuencial, usu_nombre FROM dbo.Usuario WHERE usu_estado='A' ORDER BY usu_nombre");
                ddlTareaResponsable.Items.Clear();
                ddlTareaResponsable.Items.Add(new ListItem("Seleccione un responsable", ""));
                foreach (DataRow u in responsables.Rows)
                    ddlTareaResponsable.Items.Add(new ListItem(Convert.ToString(u["usu_nombre"]), Convert.ToString(u["usu_secuencial"])));
                if (ddlTareaResponsable.Items.FindByValue(UsuarioActual.ToString(CultureInfo.InvariantCulture)) != null)
                    ddlTareaResponsable.SelectedValue = UsuarioActual.ToString(CultureInfo.InvariantCulture);

                DataTable vinculables = Cliente360TareasService.ListarVinculables(Session, ClienteActual);
                ddlTareaExistente.Items.Clear();
                ddlTareaExistente.Items.Add(new ListItem("Seleccione una tarea existente", ""));
                foreach (DataRow t in vinculables.Rows)
                {
                    string finTxt = t["tar_fin"] == DBNull.Value ? "Sin fecha" : Convert.ToDateTime(t["tar_fin"]).ToString("dd/MM/yyyy HH:mm");
                    ddlTareaExistente.Items.Add(new ListItem(String.Format("#{0} · {1} ({2} · {3})",
                        t["tar_secuencial"], t["tar_asunto"], t["ResponsableNombre"], finTxt), Convert.ToString(t["tar_secuencial"])));
                }

                lblTareaError.Visible = false;
                pnlTareaInteraccion.Attributes["data-x360-open"] = "1";
            }
            catch (Exception ex)
            {
                MostrarMensaje(HttpUtility.HtmlEncode(ex.Message), false);
            }
        }

        protected void btnGuardarTarea_Click(object sender, EventArgs e)
        {
            pnlAgregarComentario.Attributes["data-x360-open"] = "1";
            pnlTareaInteraccion.Attributes["data-x360-open"] = "1";
            lblTareaError.Visible = false;

            int atencionId;
            Guid operacion;
            if (!int.TryParse(hfTareaAtencionId.Value, out atencionId) || atencionId <= 0
                || !Guid.TryParse(hfTareaOperacionId.Value, out operacion) || operacion == Guid.Empty)
            {
                lblTareaError.Text = "La solicitud de tarea no es válida.";
                lblTareaError.Visible = true;
                return;
            }

            try
            {
                DataRow tarea;
                if (String.Equals(rblTareaModo.SelectedValue, "VINCULAR", StringComparison.OrdinalIgnoreCase))
                {
                    int tareaId;
                    if (!int.TryParse(ddlTareaExistente.SelectedValue, out tareaId) || tareaId <= 0)
                    {
                        lblTareaError.Text = "Seleccione una tarea existente autorizada.";
                        lblTareaError.Visible = true;
                        return;
                    }
                    tarea = Cliente360TareasService.VincularExistente(Session, ClienteActual, atencionId, tareaId, operacion);
                }
                else
                {
                    int responsableId;
                    if (!int.TryParse(ddlTareaResponsable.SelectedValue, out responsableId) || responsableId <= 0)
                    {
                        lblTareaError.Text = "Seleccione un responsable activo.";
                        lblTareaError.Visible = true;
                        return;
                    }
                    DateTime inicio, fin;
                    string[] fmts = { "yyyy-MM-dd'T'HH:mm", "yyyy-MM-dd'T'HH:mm:ss", "yyyy-MM-dd HH:mm" };
                    if (!DateTime.TryParseExact((txtTareaInicio.Text ?? "").Trim(), fmts, CultureInfo.InvariantCulture, DateTimeStyles.None, out inicio)
                        || !DateTime.TryParseExact((txtTareaVencimiento.Text ?? "").Trim(), fmts, CultureInfo.InvariantCulture, DateTimeStyles.None, out fin))
                    {
                        lblTareaError.Text = "Ingrese fechas de inicio y vencimiento válidas.";
                        lblTareaError.Visible = true;
                        return;
                    }
                    tarea = Cliente360TareasService.CrearDesdeInteraccion(Session, ClienteActual, atencionId,
                        txtTareaAsunto.Text, txtTareaDescripcion.Text, responsableId, inicio, fin, operacion);
                }

                pnlTareaInteraccion.Attributes.Remove("data-x360-open");
                MostrarCliente(ClienteActual);
                pnlAgregarComentario.Attributes["data-x360-open"] = "1";
                MostrarMensaje(String.Format("Tarea #{0} («{1}») vinculada correctamente en Agenda para {2}.",
                    tarea["TareaId"], HttpUtility.HtmlEncode(Convert.ToString(tarea["tar_asunto"])), HttpUtility.HtmlEncode(Convert.ToString(tarea["ResponsableNombre"]))), true);
            }
            catch (Exception ex)
            {
                lblTareaError.Text = HttpUtility.HtmlEncode(ex.Message);
                lblTareaError.Visible = true;
            }
        }

        private void AbrirModalCorreccion(int atencionId)
        {
            try
            {
                DataRow row = Cliente360InteraccionesService.Obtener(Session, ClienteActual, atencionId);
                hfCorregirAtencionId.Value = atencionId.ToString(CultureInfo.InvariantCulture);
                hfCorregirVersion.Value = Convert.ToBase64String((byte[])row["Version"]);
                hfCorregirOperacionId.Value = Guid.NewGuid().ToString("D");

                DataTable autor = Consultar("SELECT usu_nombre FROM dbo.Usuario WHERE usu_secuencial=@u", new SqlParameter("@u", Convert.ToInt32(row["UsuarioId"])));
                string autorNombre = autor.Rows.Count > 0 ? Convert.ToString(autor.Rows[0][0]) : "Usuario";
                DateTime fechaOrig = Convert.ToDateTime(row["FechaAtencion"]);
                lblCorregirOrigen.Text = String.Format("Interacción #{0} · Autor original: {1} · Registro: {2}",
                    atencionId, HttpUtility.HtmlEncode(autorNombre), fechaOrig.ToString("dd/MM/yyyy HH:mm"));

                if (row["VentaId"] != DBNull.Value)
                {
                    rblCorregirContexto.SelectedValue = "VENTA";
                    string vVal = Convert.ToString(row["VentaId"]);
                    if (ddlCorregirVenta.Items.FindByValue(vVal) == null)
                        ddlCorregirVenta.Items.Add(new ListItem("Venta #" + vVal + " (histórica)", vVal));
                    ddlCorregirVenta.SelectedValue = vVal;
                }
                else
                {
                    rblCorregirContexto.SelectedValue = "GENERAL";
                    if (ddlCorregirVenta.Items.Count > 0) ddlCorregirVenta.SelectedIndex = 0;
                }

                if (row["ContactoId"] != DBNull.Value)
                {
                    string cVal = Convert.ToString(row["ContactoId"]);
                    if (ddlCorregirContacto.Items.FindByValue(cVal) == null)
                        ddlCorregirContacto.Items.Add(new ListItem("Contacto #" + cVal + " (histórico)", cVal));
                    ddlCorregirContacto.SelectedValue = cVal;
                }
                else if (ddlCorregirContacto.Items.Count > 0)
                {
                    ddlCorregirContacto.SelectedIndex = 0;
                }

                DateTimeOffset fechaConv = (DateTimeOffset)row["FechaConversacionUtc"];
                DateTime fechaLocal = TimeZoneInfo.ConvertTimeFromUtc(fechaConv.UtcDateTime, TimeZoneInfo.FindSystemTimeZoneById("SA Pacific Standard Time"));
                txtCorregirFecha.Text = fechaLocal.ToString("yyyy-MM-ddTHH:mm", CultureInfo.InvariantCulture);

                ddlCorregirCanal.SelectedValue = Convert.ToString(row["Canal"]);
                txtCorregirCanalOtro.Text = Convert.ToString(row["CanalOtro"]);
                ddlCorregirMotivo.SelectedValue = Convert.ToString(row["Motivo"]);
                txtCorregirMotivoOtro.Text = Convert.ToString(row["MotivoOtro"]);
                txtCorregirTitulo.Text = Convert.ToString(row["Titulo"]);
                hfCorregirResumenHtml.Value = Convert.ToString(row["ResumenHtml"]);
                txtCorregirResumen.Text = Convert.ToString(row["Comentario"]);
                ddlCorregirEstado.SelectedValue = Convert.ToString(row["Estado"]);
                txtCorregirAcuerdos.Text = Convert.ToString(row["Acuerdos"]);
                txtCorregirMotivoCambio.Text = String.Empty;
                lblCorregirError.Visible = false;
                btnRecargarCorreccion.Visible = false;
                pnlCorregirInteraccion.Attributes["data-x360-open"] = "1";
            }
            catch (Exception ex)
            {
                MostrarMensaje(HttpUtility.HtmlEncode(ex.Message), false);
            }
        }

        protected void btnRecargarCorreccion_Click(object sender, EventArgs e)
        {
            pnlAgregarComentario.Attributes["data-x360-open"] = "1";
            int atencionId;
            if (int.TryParse(hfCorregirAtencionId.Value, out atencionId) && atencionId > 0)
                AbrirModalCorreccion(atencionId);
        }

        protected void btnGuardarCorreccion_Click(object sender, EventArgs e)
        {
            pnlAgregarComentario.Attributes["data-x360-open"] = "1";
            pnlCorregirInteraccion.Attributes["data-x360-open"] = "1";
            lblCorregirError.Visible = false;
            btnRecargarCorreccion.Visible = false;

            int atencionId;
            Guid operacion;
            byte[] versionBytes;
            if (!int.TryParse(hfCorregirAtencionId.Value, out atencionId) || atencionId <= 0
                || !Guid.TryParse(hfCorregirOperacionId.Value, out operacion) || operacion == Guid.Empty)
            {
                lblCorregirError.Text = "La solicitud de corrección no es válida.";
                lblCorregirError.Visible = true;
                return;
            }
            try { versionBytes = Convert.FromBase64String(hfCorregirVersion.Value ?? String.Empty); }
            catch { versionBytes = null; }

            int? ventaId = null;
            if (String.Equals(rblCorregirContexto.SelectedValue, "VENTA", StringComparison.OrdinalIgnoreCase))
            {
                int vId;
                if (!int.TryParse(ddlCorregirVenta.SelectedValue, out vId) || vId <= 0)
                {
                    lblCorregirError.Text = "Seleccione la venta del cliente.";
                    lblCorregirError.Visible = true;
                    return;
                }
                ventaId = vId;
            }

            int? contactoId = null;
            if (!String.IsNullOrWhiteSpace(ddlCorregirContacto.SelectedValue))
            {
                int cId;
                if (int.TryParse(ddlCorregirContacto.SelectedValue, out cId) && cId > 0) contactoId = cId;
            }

            DateTimeOffset? fechaConv = null;
            if (!String.IsNullOrWhiteSpace(txtCorregirFecha.Text))
            {
                DateTime fechaLocal;
                if (!DateTime.TryParseExact(txtCorregirFecha.Text.Trim(),
                    new[] { "yyyy-MM-dd'T'HH:mm", "yyyy-MM-dd'T'HH:mm:ss", "yyyy-MM-dd HH:mm" },
                    CultureInfo.InvariantCulture, DateTimeStyles.None, out fechaLocal))
                {
                    lblCorregirError.Text = "Ingrese una fecha y hora válida.";
                    lblCorregirError.Visible = true;
                    return;
                }
                TimeZoneInfo zona = TimeZoneInfo.FindSystemTimeZoneById("SA Pacific Standard Time");
                fechaConv = new DateTimeOffset(DateTime.SpecifyKind(fechaLocal, DateTimeKind.Unspecified), zona.GetUtcOffset(fechaLocal));
            }

            var entrada = new Cliente360InteraccionDatos
            {
                VentaId = ventaId,
                ContactoId = contactoId,
                Canal = ddlCorregirCanal.SelectedValue,
                CanalOtro = String.Equals(ddlCorregirCanal.SelectedValue, "OTRO", StringComparison.OrdinalIgnoreCase) ? txtCorregirCanalOtro.Text : null,
                Motivo = ddlCorregirMotivo.SelectedValue,
                MotivoOtro = String.Equals(ddlCorregirMotivo.SelectedValue, "OTRO", StringComparison.OrdinalIgnoreCase) ? txtCorregirMotivoOtro.Text : null,
                Titulo = txtCorregirTitulo.Text,
                Resumen = txtCorregirResumen.Text,
                ResumenHtml = hfCorregirResumenHtml.Value,
                Acuerdos = txtCorregirAcuerdos.Text,
                Estado = ddlCorregirEstado.SelectedValue,
                FechaConversacion = fechaConv
            };

            try
            {
                Cliente360InteraccionesService.Corregir(Session, ClienteActual, atencionId, versionBytes, entrada, txtCorregirMotivoCambio.Text, operacion);
                pnlCorregirInteraccion.Attributes.Remove("data-x360-open");
                MostrarCliente(ClienteActual);
                pnlAgregarComentario.Attributes["data-x360-open"] = "1";
                MostrarMensaje(String.Format("Interacción #{0} corregida correctamente.", atencionId), true);
            }
            catch (Exception ex)
            {
                lblCorregirError.Text = HttpUtility.HtmlEncode(ex.Message);
                lblCorregirError.Visible = true;
                if (ex.Message.IndexOf("Otra persona actualizó", StringComparison.OrdinalIgnoreCase) >= 0)
                    btnRecargarCorreccion.Visible = true;
            }
        }

        private void AbrirModalCambios(int atencionId)
        {
            try
            {
                DataTable cambios = Cliente360InteraccionesService.Cambios(Session, ClienteActual, atencionId, 0);
                var tabla = new DataTable();
                foreach (string c in new[] { "AccionVisible", "ActorNombre", "FechaLocal", "Motivo", "ResumenAntes", "ResumenDespues" })
                    tabla.Columns.Add(c, typeof(string));

                TimeZoneInfo zona = TimeZoneInfo.FindSystemTimeZoneById("SA Pacific Standard Time");
                var js = new JavaScriptSerializer();
                foreach (DataRow row in cambios.Rows)
                {
                    int actorId = Convert.ToInt32(row["ActorId"]);
                    DataTable u = Consultar("SELECT usu_nombre FROM dbo.Usuario WHERE usu_secuencial=@u", new SqlParameter("@u", actorId));
                    string actor = u.Rows.Count > 0 ? Convert.ToString(u.Rows[0][0]) : ("Usuario #" + actorId);
                    DateTime utc = DateTime.SpecifyKind(Convert.ToDateTime(row["FechaUtc"]), DateTimeKind.Utc);
                    string fecha = TimeZoneInfo.ConvertTimeFromUtc(utc, zona).ToString("dd MMM yyyy - HH:mm", new CultureInfo("es-EC"));
                    string accion = Convert.ToString(row["Accion"]) == "ALTA" ? "Registro inicial" : "Corrección";
                    tabla.Rows.Add(accion, actor, fecha, Convert.ToString(row["Motivo"]),
                        FormatearInstantanea(js, Convert.ToString(row["ValoresAntes"])),
                        FormatearInstantanea(js, Convert.ToString(row["ValoresDespues"])));
                }
                lblCambiosTitulo.Text = "Historial de versiones · Interacción #" + atencionId;
                rptHistorialCambios.DataSource = tabla;
                rptHistorialCambios.DataBind();
                pnlHistorialCambios.Attributes["data-x360-open"] = "1";
            }
            catch (Exception ex)
            {
                MostrarMensaje(HttpUtility.HtmlEncode(ex.Message), false);
            }
        }

        private static string FormatearInstantanea(JavaScriptSerializer js, string json)
        {
            if (String.IsNullOrWhiteSpace(json)) return "— (Registro inicial)";
            var d = js.Deserialize<Dictionary<string, object>>(json);
            if (d == null) return "—";
            return String.Format("Título: {0} | Canal: {1} | Motivo: {2} | Estado: {3} | Resumen: {4}{5}",
                d.ContainsKey("Titulo") ? Convert.ToString(d["Titulo"]) : "",
                d.ContainsKey("Canal") ? Convert.ToString(d["Canal"]) : "",
                d.ContainsKey("Motivo") ? Convert.ToString(d["Motivo"]) : "",
                d.ContainsKey("Estado") ? Convert.ToString(d["Estado"]) : "",
                d.ContainsKey("Comentario") ? Convert.ToString(d["Comentario"]) : "",
                d.ContainsKey("Acuerdos") && d["Acuerdos"] != null ? " | Acuerdos: " + Convert.ToString(d["Acuerdos"]) : "");
        }

        protected void btnGuardar_Click(object sender, EventArgs e)
        {
            pnlAgregarComentario.Attributes["data-x360-open"] = "1";
            if (ClienteActual <= 0)
            {
                MostrarMensaje("Seleccione un cliente antes de registrar una interacción.", false);
                return;
            }
            if (!TablaInteraccionesExiste())
            {
                MostrarMensaje("Falta configurar las tablas de interacciones y auditoría en la base de datos.", false);
                return;
            }

            Guid operacion;
            if (!Guid.TryParse(hfOperacionId.Value, out operacion) || operacion == Guid.Empty)
            {
                MostrarMensaje("La operación del formulario no es válida. Recargue el cliente e inténtelo nuevamente.", false);
                return;
            }

            int? ventaId = null;
            if (String.Equals(rblContextoInteraccion.SelectedValue, "VENTA", StringComparison.OrdinalIgnoreCase))
            {
                int ventaSeleccionada;
                if (!int.TryParse(ddlVentaInteraccion.SelectedValue, out ventaSeleccionada) || ventaSeleccionada <= 0)
                {
                    MostrarMensaje("Seleccione la venta del cliente a la que corresponde la conversación.", false);
                    return;
                }
                ventaId = ventaSeleccionada;
            }

            int? contactoId = null;
            if (!String.IsNullOrWhiteSpace(ddlContactoInteraccion.SelectedValue))
            {
                int contactoSeleccionado;
                if (!int.TryParse(ddlContactoInteraccion.SelectedValue, out contactoSeleccionado) || contactoSeleccionado <= 0)
                {
                    MostrarMensaje("El contacto seleccionado no es válido.", false);
                    return;
                }
                contactoId = contactoSeleccionado;
            }

            DateTimeOffset? fechaConversacion = null;
            if (!String.IsNullOrWhiteSpace(txtFechaConversacion.Text))
            {
                DateTime fechaLocal;
                if (!DateTime.TryParseExact(txtFechaConversacion.Text.Trim(),
                    new[] { "yyyy-MM-dd'T'HH:mm", "yyyy-MM-dd'T'HH:mm:ss", "yyyy-MM-dd HH:mm" },
                    CultureInfo.InvariantCulture, DateTimeStyles.None, out fechaLocal))
                {
                    MostrarMensaje("Ingrese una fecha y hora de conversación válida.", false);
                    return;
                }
                TimeZoneInfo zona = TimeZoneInfo.FindSystemTimeZoneById("SA Pacific Standard Time");
                fechaConversacion = new DateTimeOffset(DateTime.SpecifyKind(fechaLocal, DateTimeKind.Unspecified), zona.GetUtcOffset(fechaLocal));
            }

            var entrada = new Cliente360InteraccionDatos
            {
                VentaId = ventaId,
                ContactoId = contactoId,
                Canal = ddlCanalInteraccion.SelectedValue,
                CanalOtro = String.Equals(ddlCanalInteraccion.SelectedValue, "OTRO", StringComparison.OrdinalIgnoreCase) ? txtCanalOtro.Text : null,
                Motivo = ddlMotivoInteraccion.SelectedValue,
                MotivoOtro = String.Equals(ddlMotivoInteraccion.SelectedValue, "OTRO", StringComparison.OrdinalIgnoreCase) ? txtMotivoOtro.Text : null,
                Titulo = txtTituloInteraccion.Text,
                Resumen = txtComentario.Text,
                ResumenHtml = hfResumenHtml.Value,
                Acuerdos = txtAcuerdosInteraccion.Text,
                Estado = ddlEstado.SelectedValue,
                FechaConversacion = fechaConversacion
            };

            var docsSeleccionados = new List<Cliente360DocumentoRef>();
            foreach (RepeaterItem item in rptDocumentosVincular.Items)
            {
                var chk = item.FindControl("chkDoc") as CheckBox;
                var hfKey = item.FindControl("hfDocKey") as HiddenField;
                if (chk == null || !chk.Checked || hfKey == null || String.IsNullOrWhiteSpace(hfKey.Value)) continue;
                string[] partes = hfKey.Value.Split('|');
                long docId;
                if (partes.Length == 2 && long.TryParse(partes[1], out docId) && docId > 0)
                    docsSeleccionados.Add(new Cliente360DocumentoRef { Origen = partes[0], DocumentoId = docId });
            }

            string rutaFisica = null;
            string rutaCloud = null;
            Cliente360AdjuntoNuevo adjuntoNuevo = null;
            try
            {
                if (fuAdjunto.HasFile)
                {
                    ValidarAdjunto();
                    string extension = Path.GetExtension(fuAdjunto.FileName).ToLowerInvariant();
                    string nombreArchivo = Path.GetFileName(fuAdjunto.FileName);
                    string nombreSeguro = Guid.NewGuid().ToString("N") + extension;
                    string rutaGuardada;
                    if (Cliente360CloudStorage.EstaConectado())
                    {
                        string nomCliente = Cliente360CloudStorage.ObtenerNombreCliente(ClienteActual);
                        string nombreEnNube = Path.GetFileNameWithoutExtension(nombreArchivo);
                        if (nombreEnNube.Length > 60) nombreEnNube = nombreEnNube.Substring(0, 60).Trim();
                        string fileCloud = (string.IsNullOrWhiteSpace(nombreEnNube) ? "archivo" : nombreEnNube) + "_" + DateTime.Now.ToString("yyyyMMddHHmmss") + extension;
                        rutaCloud = Cliente360CloudStorage.SubirArchivo(ClienteActual, nomCliente, "GESTION", fileCloud, fuAdjunto.PostedFile.InputStream, fuAdjunto.PostedFile.ContentLength);
                        rutaGuardada = rutaCloud;
                    }
                    else
                    {
                        string carpeta = Server.MapPath("~/Uploads/Xperticia360");
                        Directory.CreateDirectory(carpeta);
                        rutaFisica = Path.Combine(carpeta, nombreSeguro);
                        fuAdjunto.SaveAs(rutaFisica);
                        rutaGuardada = "~/Uploads/Xperticia360/" + nombreSeguro;
                    }
                    adjuntoNuevo = new Cliente360AdjuntoNuevo
                    {
                        Nombre = nombreArchivo,
                        Ruta = rutaGuardada,
                        Tipo = fuAdjunto.PostedFile.ContentType,
                        Tamano = fuAdjunto.PostedFile.ContentLength
                    };
                }

                DataRow guardada = Cliente360InteraccionesService.RegistrarConDocumentos(Session, ClienteActual, entrada, operacion, docsSeleccionados, adjuntoNuevo);
                var etiquetasSeleccionadas = new List<int>();
                foreach (ListItem it in cblEtiquetasInteraccion.Items)
                {
                    int eId;
                    if (it.Selected && int.TryParse(it.Value, out eId) && eId > 0) etiquetasSeleccionadas.Add(eId);
                }
                if (etiquetasSeleccionadas.Count > 0)
                    Cliente360EtiquetasService.AsignarAInteraccion(Session, ClienteActual, Convert.ToInt32(guardada["AtencionId"]), etiquetasSeleccionadas);
                ReiniciarFormularioInteraccion();
                CargarSelectorDocumentosInteraccion(ClienteActual);
                MostrarCliente(ClienteActual);
                pnlAgregarComentario.Attributes["data-x360-open"] = "1";
                MostrarMensaje(String.Format("Interacción #{0} («{1}») registrada correctamente.",
                    guardada["AtencionId"], HttpUtility.HtmlEncode(Convert.ToString(guardada["Titulo"]))), true);
            }
            catch (UnauthorizedAccessException ex)
            {
                if (!String.IsNullOrEmpty(rutaFisica) && File.Exists(rutaFisica)) File.Delete(rutaFisica);
                if (!String.IsNullOrEmpty(rutaCloud)) Cliente360CloudStorage.EliminarSiExiste(rutaCloud);
                MostrarMensaje(HttpUtility.HtmlEncode(ex.Message), false);
            }
            catch (InvalidOperationException ex)
            {
                if (!String.IsNullOrEmpty(rutaFisica) && File.Exists(rutaFisica)) File.Delete(rutaFisica);
                if (!String.IsNullOrEmpty(rutaCloud)) Cliente360CloudStorage.EliminarSiExiste(rutaCloud);
                MostrarMensaje(HttpUtility.HtmlEncode(ex.Message), false);
            }
            catch (Exception ex)
            {
                if (!String.IsNullOrEmpty(rutaFisica) && File.Exists(rutaFisica)) File.Delete(rutaFisica);
                if (!String.IsNullOrEmpty(rutaCloud)) Cliente360CloudStorage.EliminarSiExiste(rutaCloud);
                System.Diagnostics.Trace.TraceError("Cliente 360 btnGuardar_Click: {0}", ex);
                string detalle = ex is SqlException ? ("SQL #" + ((SqlException)ex).Number) : ex.GetType().Name;
                MostrarMensaje("No fue posible registrar la interacción (" + HttpUtility.HtmlEncode(detalle) + "). Se conservó el contenido del formulario para reintentar.", false);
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

        private DataTable ObtenerAtencionesParaExportacion()
        {
            DataTable origen = ObtenerAtencionesConsulta(true, true, 0, 5000);
            var export = new DataTable();
            foreach (string col in new[] { "Fecha", "Origen", "Naturaleza", "Canal / Tipo", "Motivo", "Estado", "Autor", "Área", "Contexto / Venta", "Contacto", "Título", "Contenido", "Acuerdos" })
                export.Columns.Add(col, typeof(string));

            foreach (DataRow r in origen.Rows)
            {
                string mod = Convert.ToString(r["ModuloOrigen"]);
                string origenTxt = mod == "CRM" ? "CRM #" + r["OrigenId"] : (mod == "SERVICIO_CLIENTE" ? "Servicio al Cliente #" + r["OrigenId"] : "Cliente 360 #" + r["Id"]);
                string motivoTxt = String.IsNullOrWhiteSpace(Convert.ToString(r["Motivo"])) ? "" : EtiquetaMotivo(Convert.ToString(r["Motivo"]), Convert.ToString(r["MotivoOtro"]));

                export.Rows.Add(
                    Cliente360ResumenService.SanearCeldaHojaCalculo(FormatearFechaReporte(r["FechaOrden"])),
                    Cliente360ResumenService.SanearCeldaHojaCalculo(origenTxt),
                    Cliente360ResumenService.SanearCeldaHojaCalculo(r["NaturalezaVisible"]),
                    Cliente360ResumenService.SanearCeldaHojaCalculo(r["EtiquetaVisible"]),
                    Cliente360ResumenService.SanearCeldaHojaCalculo(motivoTxt),
                    Cliente360ResumenService.SanearCeldaHojaCalculo(EstadoTexto(r["Estado"])),
                    Cliente360ResumenService.SanearCeldaHojaCalculo(r["UsuarioNombre"]),
                    Cliente360ResumenService.SanearCeldaHojaCalculo(r["UsuarioArea"]),
                    Cliente360ResumenService.SanearCeldaHojaCalculo(r["ContextoVentaVisible"]),
                    Cliente360ResumenService.SanearCeldaHojaCalculo(r["ContactoVisible"]),
                    Cliente360ResumenService.SanearCeldaHojaCalculo(r["Titulo"]),
                    Cliente360ResumenService.SanearCeldaHojaCalculo(r["Comentario"]),
                    Cliente360ResumenService.SanearCeldaHojaCalculo(r["Acuerdos"]));
            }
            return export;
        }

        private string ResumenFiltrosExportacion()
        {
            string activos = (lblFiltrosActivos.Text ?? String.Empty).Trim();
            return "Vista: " + VistaHistorial + (String.IsNullOrEmpty(activos) ? " (sin filtros adicionales)" : " | " + activos);
        }

        protected void btnExportarExcel_Click(object sender, EventArgs e)
        {
            if (!ValidarClienteParaReporte()) return;

            DataTable cliente = ObtenerClienteReporte();
            DataTable servicios = ObtenerServiciosReporte();
            DataTable atenciones = ObtenerAtencionesParaExportacion();
            using (ExcelPackage paquete = new ExcelPackage())
            {
                var resumen = paquete.Workbook.Worksheets.Add("Cliente");
                resumen.Cells["A1"].Value = "REPORTE CLIENTE 360";
                resumen.Cells["A3"].Value = "Cliente";
                resumen.Cells["B3"].Value = Cliente360ResumenService.SanearCeldaHojaCalculo(cliente.Rows[0]["Nombre"]);
                resumen.Cells["A4"].Value = "Identificación";
                resumen.Cells["B4"].Value = Cliente360ResumenService.SanearCeldaHojaCalculo(cliente.Rows[0]["Identificacion"]);
                resumen.Cells["A5"].Value = "Correo";
                resumen.Cells["B5"].Value = Cliente360ResumenService.SanearCeldaHojaCalculo(cliente.Rows[0]["Correo"]);
                resumen.Cells["A6"].Value = "Teléfono";
                resumen.Cells["B6"].Value = Cliente360ResumenService.SanearCeldaHojaCalculo(cliente.Rows[0]["Telefono"]);
                resumen.Cells["A7"].Value = "Dirección";
                resumen.Cells["B7"].Value = Cliente360ResumenService.SanearCeldaHojaCalculo(cliente.Rows[0]["Direccion"]);
                resumen.Cells["A9"].Value = "Total facturado";
                resumen.Cells["B9"].Value = lblTotalFacturado.Text;
                resumen.Cells["A10"].Value = "Total pagado";
                resumen.Cells["B10"].Value = lblTotalPagado.Text;
                resumen.Cells["A11"].Value = "Pendiente de cobro";
                resumen.Cells["B11"].Value = lblPendienteCobro.Text;
                resumen.Cells["A12"].Value = "Filtros aplicados";
                resumen.Cells["B12"].Value = Cliente360ResumenService.SanearCeldaHojaCalculo(ResumenFiltrosExportacion());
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
            DataTable atenciones = ObtenerAtencionesParaExportacion();
            string rutaLogo = Server.MapPath("~/imagenes/numeros-logo.png");
            byte[] pdf = Cliente360ReportePdfService.Generar(
                ClienteActual,
                cliente,
                lblTotalFacturado.Text,
                lblTotalPagado.Text,
                lblPendienteCobro.Text,
                ResumenFiltrosExportacion(),
                servicios,
                atenciones,
                FormatearFechaReporte,
                Moneda,
                rutaLogo);

            DescargarArchivo(pdf, "application/pdf", "cliente-360-" + ClienteActual + ".pdf");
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
        protected string RenderizarNota(object htmlObj, object textoObj) { return Cliente360NotasHtml.RenderizarParaVista(htmlObj, textoObj); }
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
        protected string FormatearFechaIngreso(object valor)
        {
            DateTime fecha;
            return DateTime.TryParse(Convert.ToString(valor), out fecha) ? fecha.ToString("dd MMM yyyy", new CultureInfo("es-EC")) : "—";
        }
        protected string FechaIso(object valor)
        {
            DateTime fecha;
            return DateTime.TryParse(Convert.ToString(valor), out fecha) ? fecha.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) : String.Empty;
        }
        protected string ClaseEstadoGestion(object valor)
        {
            string estado = Convert.ToString(valor).Trim().ToUpperInvariant();
            if (estado == "FINALIZADO" || estado == "ACTIVO") return "x360-service-status is-ok";
            if (estado == "EN GESTIÓN") return "x360-service-status is-info";
            if (estado == "CANCELADO" || estado == "RECHAZADO") return "x360-service-status is-danger";
            if (estado == "DEVUELTO") return "x360-service-status is-returned";
            if (estado == "PENDIENTE" || estado == "EN REVISIÓN") return "x360-service-status is-pending";
            return "x360-service-status is-neutral";
        }
        protected string ClaseAreaServicio(object valor)
        {
            string area = NormalizarClaveArea(Convert.ToString(valor));
            if (area == "COMERCIAL") return "x360-service-area is-area-comercial";
            if (area == "SERVICIO AL CLIENTE") return "x360-service-area is-area-servicio-cliente";
            if (area == "ANALISIS") return "x360-service-area is-area-analisis";
            if (area == "CONTABLE" || area == "CONTABILIDAD") return "x360-service-area is-area-contable";
            if (area == "ADMINISTRATIVO") return "x360-service-area is-area-administrativo";
            if (area == "LEGAL" || area == "LEGALES") return "x360-service-area is-area-legal";
            if (area == "COBRANZA") return "x360-service-area is-area-cobranza";
            return "x360-service-area is-area-empresa";
        }
        protected string EtapaHtml(object etapaObj, object areaObj)
        {
            string etapa = Convert.ToString(etapaObj ?? String.Empty).Trim();
            if (String.IsNullOrEmpty(etapa)) return "<span class=\"x360-stage-detail\">—</span>";
            return "<span class=\"x360-stage-detail\">" + HttpUtility.HtmlEncode(etapa) + "</span>";
        }
        private static string NormalizarClaveArea(string valor)
        {
            return (valor ?? String.Empty).Trim().ToUpperInvariant()
                .Replace("Á", "A").Replace("É", "E").Replace("Í", "I").Replace("Ó", "O").Replace("Ú", "U");
        }
        private static void EnriquecerSeguimientoServicios(DataTable servicios)
        {
            if (servicios == null) return;
            if (!servicios.Columns.Contains("AreaActual")) servicios.Columns.Add("AreaActual", typeof(string));
            if (!servicios.Columns.Contains("EtapaActual")) servicios.Columns.Add("EtapaActual", typeof(string));
            if (!servicios.Columns.Contains("FechaIngresoArea")) servicios.Columns.Add("FechaIngresoArea", typeof(DateTime));
            if (!servicios.Columns.Contains("EstadoGestion")) servicios.Columns.Add("EstadoGestion", typeof(string));
            foreach (DataRow fila in servicios.Rows)
            {
                string tipo = Convert.ToString(fila["Tipo"]).Trim().ToUpperInvariant();
                if (tipo == "SERVICIO")
                {
                    fila["AreaActual"] = "Sin área asignada";
                    fila["EtapaActual"] = "Servicio periódico";
                    fila["FechaIngresoArea"] = DBNull.Value;
                    fila["EstadoGestion"] = "Activo";
                    continue;
                }
                string area = ResolverAreaActual(fila);
                fila["AreaActual"] = area;
                fila["EtapaActual"] = ResolverEtapaActual(fila, area);
                DateTime? fechaIngreso = ResolverFechaIngresoArea(fila);
                fila["FechaIngresoArea"] = fechaIngreso.HasValue ? (object)fechaIngreso.Value : DBNull.Value;
                fila["EstadoGestion"] = ResolverEstadoGestion(fila);
            }
        }
        private static string ResolverAreaActual(DataRow fila)
        {
            string ordenDepto = Convert.ToString(fila["OrdenDepto"]).Trim().ToUpperInvariant();
            if (ordenDepto == "ANALISIS") return "Análisis";
            if (ordenDepto == "COMERCIAL") return "Comercial";
            if (ordenDepto == "SERVICIO_CLIENTE") return "Servicio al Cliente";
            if (ordenDepto == "COBRANZA") return "Cobranza";

            int estadoProc = fila["EstadoProcesoId"] == DBNull.Value ? 0 : Convert.ToInt32(fila["EstadoProcesoId"]);
            if (estadoProc == 2 || estadoProc == 6) return "Análisis";
            if (estadoProc == 7) return "Comercial";
            if (estadoProc == 3 || estadoProc == 10) return "Servicio al Cliente";
            if (estadoProc == 11) return "Cobranza";
            if (estadoProc == 1)
            {
                if (!String.IsNullOrWhiteSpace(Convert.ToString(fila["TramiteEstadoCrm"])) || !String.IsNullOrWhiteSpace(Convert.ToString(fila["TramiteEstadoSri"])))
                    return "Análisis";
                return "Finalizado";
            }

            string desc = Convert.ToString(fila["EstadoProcesoDesc"]).Trim();
            if (!String.IsNullOrWhiteSpace(desc))
                return CultureInfo.GetCultureInfo("es-EC").TextInfo.ToTitleCase(desc.ToLowerInvariant());

            string estadoReg = Convert.ToString(fila["Estado"]).Trim().ToUpperInvariant();
            if (estadoReg == "COORDINADORC") return "Comercial";
            if (estadoReg == "REPOSITORIO_TRAMITE") return "Análisis";
            return "Sin área asignada";
        }
        private static string ResolverEtapaActual(DataRow fila, string area)
        {
            string ordenEtapa = Convert.ToString(fila["OrdenEtapa"]).Trim().ToUpperInvariant();
            string ordenDepto = Convert.ToString(fila["OrdenDepto"]).Trim().ToUpperInvariant();
            if (!String.IsNullOrEmpty(ordenEtapa))
            {
                switch (ordenEtapa)
                {
                    case "EN_ANALISIS": return "Preanálisis";
                    case "PENDIENTE_ACEPTACION": return "Pendiente de aceptación";
                    case "RECHAZADA": return "Rechazada";
                    case "ACEPTADA": return ordenDepto == "ANALISIS" ? "En análisis" : "Aceptada";
                    case "EN_COBRANZA": return "Gestión de cobro";
                    case "ORDENES_ACEPTADAS": return "Trámite SRI";
                    case "EN_SEGUIMIENTO": return "Seguimiento SRI";
                    case "FINALIZADA": return "Finalizada";
                    default: return ordenEtapa;
                }
            }
            string ordenEstado = Convert.ToString(fila["OrdenEstado"]).Trim().ToUpperInvariant();
            if (!String.IsNullOrEmpty(ordenEstado))
            {
                if (ordenEstado == "PREANALISIS") return "Preanálisis";
                if (ordenEstado == "PROCESAR") return "En análisis";
                if (ordenEstado == "CANCELAR") return "Cancelada";
                if (ordenEstado == "FINALIZADO") return "Finalizada";
            }
            string tramCrm = Convert.ToString(fila["TramiteEstadoCrm"]).Trim();
            string tramSri = Convert.ToString(fila["TramiteEstadoSri"]).Trim();
            if (!String.IsNullOrEmpty(tramCrm) || !String.IsNullOrEmpty(tramSri))
                return !String.IsNullOrEmpty(tramCrm) ? tramCrm : tramSri;

            string borrador = Convert.ToString(fila["EstadoBorradorDeclaracion"]).Trim();
            if (!String.IsNullOrEmpty(borrador))
                return "Borrador (" + borrador + ")";

            string estadoReg = Convert.ToString(fila["Estado"]).Trim().ToUpperInvariant();
            if (estadoReg == "REPOSITORIO_TRAMITE") return "Repositorio de trámites";

            int estadoProc = fila["EstadoProcesoId"] == DBNull.Value ? 0 : Convert.ToInt32(fila["EstadoProcesoId"]);
            int asignado = fila["AsignacionUsuario"] == DBNull.Value ? 0 : Convert.ToInt32(fila["AsignacionUsuario"]);
            if (estadoProc == 1) return "Finalizado";
            if (estadoProc == 2 || estadoProc == 6) return asignado > 0 ? "En análisis" : "Pendiente de análisis";
            if (estadoProc == 7) return "Gestión comercial";
            if (estadoProc == 3 || estadoProc == 10) return "Atención de solicitud";
            if (estadoProc == 11) return "Gestión de cobro";

            string desc = Convert.ToString(fila["EstadoProcesoDesc"]).Trim();
            if (!String.IsNullOrEmpty(desc)) return desc;
            return "Registrado";
        }
        private static DateTime? ResolverFechaIngresoArea(DataRow fila)
        {
            string[] campos = { "FechaIngresoOrden", "FechaIngresoDev", "TramiteFechaIngreso", "OrdenFechaAct", "FechaFlujo", "FechaAnalisis", "FechaVenta", "FechaRegistro" };
            foreach (string campo in campos)
            {
                if (fila.Table.Columns.Contains(campo) && fila[campo] != DBNull.Value)
                {
                    DateTime dt;
                    if (DateTime.TryParse(Convert.ToString(fila[campo]), out dt) && dt.Year > 1900)
                        return dt;
                }
            }
            return null;
        }
        private static string ResolverEstadoGestion(DataRow fila)
        {
            string ordenEstado = Convert.ToString(fila["OrdenEstado"]).Trim().ToUpperInvariant();
            string ordenEtapa = Convert.ToString(fila["OrdenEtapa"]).Trim().ToUpperInvariant();
            string estadoReg = Convert.ToString(fila["Estado"]).Trim().ToUpperInvariant();
            int estadoProc = fila["EstadoProcesoId"] == DBNull.Value ? 0 : Convert.ToInt32(fila["EstadoProcesoId"]);
            int asignado = fila["AsignacionUsuario"] == DBNull.Value ? 0 : Convert.ToInt32(fila["AsignacionUsuario"]);
            string ultDev = Convert.ToString(fila["UltDevMov"]).Trim().ToUpperInvariant();

            if (ordenEstado == "CANCELAR" || estadoReg == "ANULADO") return "Cancelado";
            if (ordenEtapa == "RECHAZADA") return "Rechazado";
            if (estadoProc == 1 || ordenEstado == "FINALIZADO" || ordenEtapa == "FINALIZADA") return "Finalizado";
            if ((ultDev == "DEVOLUCION" || ultDev == "RETORNO") && (estadoProc == 3 || estadoProc == 7 || estadoProc == 10 || estadoProc == 11)) return "Devuelto";
            if (ordenEtapa == "PENDIENTE_ACEPTACION" || estadoReg == "REPOSITORIO_TRAMITE") return "En revisión";
            if (asignado > 0 || ordenEtapa == "EN_ANALISIS" || ordenEtapa == "ORDENES_ACEPTADAS" || ordenEtapa == "EN_SEGUIMIENTO") return "En gestión";
            return "Pendiente";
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
        // Presentación únicamente: el texto del estado se muestra tal cual; solo se asigna un tono visual.
        protected string ClaseEstadoCobranza(object valor)
        {
            string e = (Convert.ToString(valor) ?? String.Empty).Trim().ToUpperInvariant();
            string tono = e.Contains("PARCIAL") ? "is-partial"
                : e.Contains("VENCID") ? "is-overdue"
                : (e.Contains("COBRADO") || e.Contains("PAGAD")) ? "is-paid"
                : e.Contains("PEND") ? "is-pending"
                : "is-neutral";
            return "x360-payment-state " + tono;
        }
        protected string MoraHtml(object valor)
        {
            int dias;
            if (!Int32.TryParse(Convert.ToString(valor), out dias)) dias = 0;
            if (dias > 0)
                return "<span class=\"x360-payment-overdue is-late\" title=\"Documento vencido: " + dias + " día(s) de mora\"><svg viewBox=\"0 0 24 24\" aria-hidden=\"true\"><circle cx=\"12\" cy=\"12\" r=\"9\"></circle><path d=\"M12 7v5l3 2\"></path></svg>" + dias + "</span>";
            return "<span class=\"x360-payment-overdue is-none\" title=\"Sin mora\">" + dias + "</span>";
        }
        protected string FormatearTituloConversacion(object naturalezaObj, object etiquetaObj, object tituloObj)
        {
            string nat = (Convert.ToString(naturalezaObj) ?? String.Empty).Trim();
            string etq = (Convert.ToString(etiquetaObj) ?? String.Empty).Trim();
            string tit = (Convert.ToString(tituloObj) ?? String.Empty).Trim();
            var partes = new List<string>();
            if (!String.IsNullOrEmpty(nat)) partes.Add(nat);
            if (!String.IsNullOrEmpty(tit)) partes.Add(tit);
            else if (!String.IsNullOrEmpty(etq)) partes.Add(etq);
            return partes.Count > 0 ? String.Join(" · ", partes) : "Conversación";
        }
        protected string FormatearDetalleConversacion(object moduloObj, object comentarioObj)
        {
            string mod = (Convert.ToString(moduloObj) ?? String.Empty).Trim();
            string com = (Convert.ToString(comentarioObj) ?? String.Empty).Trim();
            string modVisible = mod == "COBRANZA" ? "Cobranza"
                : mod == "COMERCIAL" ? "Comercial"
                : mod == "SERVICIO_CLIENTE" ? "Servicio al Cliente"
                : (mod == "XPERTICIA360" || mod == "CLIENTE360" ? "Cliente 360" : mod);
            if (!String.IsNullOrEmpty(modVisible) && !String.IsNullOrEmpty(com))
                return modVisible + " · " + com;
            return !String.IsNullOrEmpty(com) ? com : modVisible;
        }
        protected string FormatearMetaConversacion(object fechaObj, object usuarioObj)
        {
            string fecha = FormatearFecha(fechaObj);
            string usr = (Convert.ToString(usuarioObj) ?? String.Empty).Trim();
            return !String.IsNullOrEmpty(usr) ? (fecha + " · Responsable: " + usr) : fecha;
        }
        protected string ClaseEstadoConversacion(object estadoObj)
        {
            string e = (Convert.ToString(estadoObj) ?? String.Empty).Trim().ToUpperInvariant();
            if (e.Contains("RESUELT") || e.Contains("CERRAD") || e.Contains("COMPLET")) return "x360-conv-badge is-ok";
            if (e.Contains("SEGUIMIENTO") || e.Contains("PEND")) return "x360-conv-badge is-pending";
            return "x360-conv-badge is-neutral";
        }
        // Presentación únicamente: no altera el dato almacenado (mes + año); solo lo distribuye en dos niveles cuando ambos existen.
        protected string PeriodoHtml(object valor)
        {
            string texto = (Convert.ToString(valor) ?? String.Empty).Trim();
            if (texto.Length == 0 || String.Equals(texto, "Sin período", StringComparison.OrdinalIgnoreCase))
                return "<span class=\"x360-period-empty\" title=\"" + HttpUtility.HtmlAttributeEncode(texto.Length == 0 ? "Sin período" : texto) + "\">Sin período</span>";
            var m = System.Text.RegularExpressions.Regex.Match(texto, @"^(?<p>\S+)\s+(?<a>\d{4})$");
            string titulo = HttpUtility.HtmlAttributeEncode(texto);
            if (m.Success)
            {
                string p = m.Groups["p"].Value;
                int n;
                string principal = p;
                if (int.TryParse(p, out n) && n >= 1 && n <= 12)
                {
                    string nombreMes = new CultureInfo("es-EC").DateTimeFormat.GetMonthName(n);
                    principal = nombreMes.Substring(0, 1).ToUpper(new CultureInfo("es-EC")) + nombreMes.Substring(1);
                }
                return "<span class=\"x360-period\" title=\"" + titulo + "\"><span class=\"x360-period-main\">" + HttpUtility.HtmlEncode(principal) + "</span><span class=\"x360-period-year\">Ejercicio " + m.Groups["a"].Value + "</span></span>";
            }
            if (System.Text.RegularExpressions.Regex.IsMatch(texto, @"^\d{4}$"))
                return "<span class=\"x360-period\" title=\"" + titulo + "\"><span class=\"x360-period-year is-solo\">Ejercicio " + texto + "</span></span>";
            return "<span class=\"x360-period\" title=\"" + titulo + "\"><span class=\"x360-period-main\">" + HttpUtility.HtmlEncode(texto) + "</span></span>";
        }
        protected string ClaseSolicitudServicio(object valor)
        {
            string e = (Convert.ToString(valor) ?? String.Empty).Trim().ToUpperInvariant();
            string tono = e.Contains("PEND") ? "is-pending"
                : (e.Contains("RECHAZ") || e.Contains("ELIMIN") || e.Contains("ANUL")) ? "is-danger"
                : (e.Contains("PAGAD") || e.Contains("APROB") || e.Contains("ACTIV") || e.Contains("RESUELT")) ? "is-ok"
                : "is-neutral";
            return "x360-service-status " + tono;
        }
        protected string ClaseSaldoServicio(object valor)
        {
            decimal monto;
            return Decimal.TryParse(Convert.ToString(valor), out monto) && monto > 0m ? "x360-services-money x360-services-balance is-due" : "x360-services-money x360-services-balance";
        }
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

        protected bool PuedeSolicitarBajaFilaX360(object ventaIdObj)
        {
            int ventaId;
            if (ventaIdObj == null || !int.TryParse(Convert.ToString(ventaIdObj), out ventaId) || ventaId <= 0)
                return false;

            string msg;
            return BajaServicioAutorizacionService.UsuarioPuedeAccederVenta(ventaId, UsuarioActual, "Xperticia360.aspx", out msg);
        }

        protected void rptServiciosDetalle_ItemDataBound(object sender, RepeaterItemEventArgs e)
        {
            if (e.Item.ItemType != ListItemType.Item && e.Item.ItemType != ListItemType.AlternatingItem)
                return;

            LinkButton btnSolicitarBajaX360 = e.Item.FindControl("btnSolicitarBajaX360") as LinkButton;
            if (btnSolicitarBajaX360 == null || !btnSolicitarBajaX360.Visible)
                return;

            int ventaId;
            object ventaObj = DataBinder.Eval(e.Item.DataItem, "VentaId");
            if (ventaObj != null && int.TryParse(Convert.ToString(ventaObj), out ventaId) && ventaId > 0)
            {
                BajaServicioAutorizacionService.ConfigurarControlSolicitudBaja(btnSolicitarBajaX360, ventaId, UsuarioActual);
            }
        }

        protected void rptServiciosDetalle_ItemCommand(object source, RepeaterCommandEventArgs e)
        {
            if (e.CommandName != "SolicitarBaja")
                return;

            int ventaId;
            if (!int.TryParse(Convert.ToString(e.CommandArgument), out ventaId) || ventaId <= 0)
                return;

            string msgAcceso;
            if (!BajaServicioAutorizacionService.UsuarioPuedeAccederVenta(ventaId, UsuarioActual, "Xperticia360.aspx", out msgAcceso))
            {
                ScriptManager.RegisterClientScriptBlock(this, GetType(), "x360BajaDenegada",
                    "alert('" + HttpUtility.JavaScriptStringEncode(msgAcceso) + "');", true);
                return;
            }

            var resumen = BajaServicioAutorizacionService.ObtenerResumenVenta(ventaId);
            if (resumen == null || (ClienteActualId > 0 && resumen.ClienteId != ClienteActualId))
            {
                ScriptManager.RegisterClientScriptBlock(this, GetType(), "x360BajaInvalida",
                    "alert('El registro seleccionado no corresponde al cliente o ya no está vigente.');", true);
                return;
            }

            var solicitudVigente = BajaServicioAutorizacionService.ObtenerSolicitudVigente(ventaId);
            if (solicitudVigente != null)
            {
                string msgVigente = solicitudVigente.UsuarioSolicitanteId != UsuarioActual
                    ? string.Format("Este servicio ya fue solicitado de baja por otro asesor ({0}).", solicitudVigente.NombreSolicitante)
                    : string.Format("Ya existe una solicitud de baja vigente (#{0}, estado: {1}) para este servicio.", solicitudVigente.SolicitudId, solicitudVigente.Estado);
                ScriptManager.RegisterClientScriptBlock(this, GetType(), "x360BajaDuplicada",
                    "alert('" + HttpUtility.JavaScriptStringEncode(msgVigente) + "');", true);
                return;
            }

            hfBajaVentaIdX360.Value = ventaId.ToString(CultureInfo.InvariantCulture);
            lblBajaProcesoX360.Text = Server.HtmlEncode(string.IsNullOrWhiteSpace(resumen.Proceso) ? ("Venta #" + ventaId) : resumen.Proceso);
            lblBajaClienteX360.Text = Server.HtmlEncode(string.IsNullOrWhiteSpace(resumen.ClienteNombre) ? ("Cliente #" + resumen.ClienteId) : resumen.ClienteNombre);
            lblBajaServicioX360.Text = Server.HtmlEncode(string.IsNullOrWhiteSpace(resumen.ServicioNombre) ? "Servicio" : resumen.ServicioNombre);
            lblBajaAreaX360.Text = Server.HtmlEncode(resumen.AreaResuelta);
            txtMotivoBajaX360.Text = string.Empty;
            pnlModalSolicitudBajaX360.Visible = true;
            pnlServiciosTramitesCliente.Attributes["data-x360-open"] = "1";
        }

        protected void btnCancelarBajaX360_Click(object sender, EventArgs e)
        {
            pnlModalSolicitudBajaX360.Visible = false;
            hfBajaVentaIdX360.Value = string.Empty;
            txtMotivoBajaX360.Text = string.Empty;
            pnlServiciosTramitesCliente.Attributes["data-x360-open"] = "1";
        }

        protected void btnConfirmarBajaX360_Click(object sender, EventArgs e)
        {
            int ventaId;
            if (!int.TryParse(hfBajaVentaIdX360.Value, out ventaId) || ventaId <= 0)
            {
                ScriptManager.RegisterClientScriptBlock(this, GetType(), "x360VentaInv",
                    "alert('Identificador de venta inválido.');", true);
                return;
            }

            var resumen = BajaServicioAutorizacionService.ObtenerResumenVenta(ventaId);
            if (resumen == null || ClienteActual <= 0 || resumen.ClienteId != ClienteActual)
            {
                pnlModalSolicitudBajaX360.Visible = false;
                hfBajaVentaIdX360.Value = string.Empty;
                txtMotivoBajaX360.Text = string.Empty;
                pnlServiciosTramitesCliente.Attributes["data-x360-open"] = "1";
                ScriptManager.RegisterClientScriptBlock(this, GetType(), "x360ClienteMismatch",
                    "alert('El registro seleccionado no pertenece al cliente actual o no es válido.');", true);
                return;
            }

            string motivo = (txtMotivoBajaX360.Text ?? string.Empty).Trim();
            if (string.IsNullOrWhiteSpace(motivo))
            {
                ScriptManager.RegisterClientScriptBlock(this, GetType(), "x360MotivoReq",
                    "alert('Debe ingresar el motivo de la solicitud de desactivación.');", true);
                pnlServiciosTramitesCliente.Attributes["data-x360-open"] = "1";
                return;
            }

            var res = BajaServicioAutorizacionService.CrearSolicitudBaja(ventaId, UsuarioActual, motivo, "Xperticia360.aspx");
            pnlModalSolicitudBajaX360.Visible = false;
            hfBajaVentaIdX360.Value = string.Empty;
            txtMotivoBajaX360.Text = string.Empty;
            pnlServiciosTramitesCliente.Attributes["data-x360-open"] = "1";

            ScriptManager.RegisterClientScriptBlock(this, GetType(), "x360BajaRes",
                "alert('" + HttpUtility.JavaScriptStringEncode(res.Mensaje) + "');", true);
        }
    }
}
