using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Web;
using System.Web.UI;
using System.Web.UI.WebControls;
using AspxMvc.Clases;

namespace AspxMvc.GestionTributaria
{
    public partial class FacturacionElectronica : Page
    {
        protected Button btnEditarServicio, btnHistorialPaquetes;
        protected HistorialCliente historialCliente;
        protected System.Web.UI.HtmlControls.HtmlButton btnObservaciones;
        protected HiddenField hfDevolucionAbierta;
        protected Repeater rptObservacionesVenta;
        protected Label lblObservacionVentaMensaje, lblObservacionesVacias;
        private const int TamanoMaximoEvidencia = 8 * 1024 * 1024;
        private static readonly HashSet<string> ExtensionesEvidencia = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            ".pdf", ".jpg", ".jpeg", ".png"
        };

        private readonly string cadenaConexion = ConfigurationManager.ConnectionStrings["DB_9AE444_facturacionAvConnectionString"].ConnectionString;

        private int UsuarioActual
        {
            get
            {
                int id;
                return int.TryParse(Convert.ToString(Session["userId"]), out id) ? id : 0;
            }
        }

        protected void Page_Load(object sender, EventArgs e)
        {
            if (Session["userName"] == null)
            {
                Response.Redirect("~/PaginasUsuarios/IngresoSistema.aspx");
                return;
            }

            txtBuscar.Attributes["list"] = "feSugerenciasBusqueda";
            historialCliente.RegistrarApertura(btnHistorialPaquetes);
            historialCliente.RegistrarApertura(btnHistorialCorreos);
            chkCorreoAdjuntarEvidencia.InputAttributes["class"] = "radPreventDecorate";

            if (!IsPostBack)
            {
                CargarComerciales();
                CargarBandeja();
                int seleccionada;
                if (int.TryParse(Request.QueryString["servicio"], out seleccionada) && seleccionada > 0)
                    MostrarGestion(seleccionada, false);
            }
        }

        protected override void OnPreRender(EventArgs e)
        {
            pnlDevolucion.Style["display"] = hfDevolucionAbierta.Value == "1" ? "flex" : "none";
            pnlHerramientasOrden.Visible = pnlGestion.Visible;
            lblClienteTitulo.Text = pnlGestion.Visible ? lblClienteGestion.Text : string.Empty;
            lblClienteTitulo.Visible = !string.IsNullOrEmpty(lblClienteTitulo.Text);
            bool abierta = pnlGestion.Visible && pnlNuevaFactura.Visible && hfFacturaModalAbierto.Value == "1";
            pnlNuevaFactura.CssClass = "fe-invoice-modal" + (abierta ? " is-open" : string.Empty);
            pnlNuevaFactura.Attributes["aria-hidden"] = abierta ? "false" : "true";
            base.OnPreRender(e);
        }

        private void CargarSugerenciasBusqueda(DataTable ventas)
        {
            SortedSet<string> valores = new SortedSet<string>(StringComparer.CurrentCultureIgnoreCase);
            foreach (DataRow venta in ventas.Rows)
            {
                string[] candidatos =
                {
                    Convert.ToString(venta["Cliente"]).Trim(),
                    Convert.ToString(venta["Identificacion"]).Trim(),
                    Convert.ToString(venta["Proceso"]).Trim()
                };
                foreach (string candidato in candidatos)
                    if (!string.IsNullOrEmpty(candidato))
                        valores.Add(candidato);
            }

            DataTable sugerencias = new DataTable();
            sugerencias.Columns.Add("Valor", typeof(string));
            foreach (string valor in valores)
                sugerencias.Rows.Add(valor);

            rptSugerenciasBusqueda.DataSource = sugerencias;
            rptSugerenciasBusqueda.DataBind();
        }

        protected void btnConsultar_Click(object sender, EventArgs e)
        {
            gvVentas.PageIndex = 0;
            OcultarGestion();
            CargarBandeja();
        }

        protected void btnLimpiar_Click(object sender, EventArgs e)
        {
            txtBuscar.Text = string.Empty;
            ddlEstado.SelectedValue = "ACTIVAS";
            txtFechaDesde.Text = string.Empty;
            txtFechaHasta.Text = string.Empty;
            gvVentas.PageIndex = 0;
            OcultarGestion();
            CargarBandeja();
        }

        protected void btnVerRetornos_Click(object sender, EventArgs e)
        {
            MostrarRespuestaRetorno(0);
        }

        protected void btnCerrarRespuestaRetorno_Click(object sender, EventArgs e)
        {
            pnlRespuestaRetorno.Visible = false;
            hfRespuestaVentaId.Value = string.Empty;
        }

        protected void btnGestionarRespuesta_Click(object sender, EventArgs e)
        {
            int ventaId;
            if (!int.TryParse(hfRespuestaVentaId.Value, out ventaId) || ventaId <= 0)
                return;

            pnlRespuestaRetorno.Visible = false;
            MostrarGestion(ventaId, false);
        }

        protected void btnVerRespuestaGestion_Click(object sender, EventArgs e)
        {
            int ventaId;
            if (int.TryParse(hfVentaId.Value, out ventaId) && ventaId > 0)
                MostrarRespuestaRetorno(ventaId);
        }

        private List<KeyValuePair<int, string>> usuariosAsignacion;

        protected void gvVentas_RowDataBound(object sender, GridViewRowEventArgs e)
        {
            if (e.Row.RowType != DataControlRowType.DataRow) return;
            var fila = (DataRowView)e.Row.DataItem;
            var lista = (DropDownList)e.Row.FindControl("ddlAsignacionGestion");
            if (usuariosAsignacion == null) usuariosAsignacion = FacturacionElectronicaFlujoService.UsuariosServicioCliente();
            lista.DataSource = usuariosAsignacion;
            lista.DataValueField = "Key";
            lista.DataTextField = "Value";
            lista.DataBind();
            lista.Items.Insert(0, new ListItem("Sin asignar", "0"));
            int asignado = LeerEntero(fila["AsignacionUsuario"]);
            var seleccionado = lista.Items.FindByValue(asignado.ToString(CultureInfo.InvariantCulture));
            if (seleccionado != null) seleccionado.Selected = true;
            lista.Enabled = FacturacionElectronicaFlujoService.PuedeAsignarGestion(
                LeerEntero(fila["EstadoProceso"]), asignado, UsuarioActual, LeerEntero(Session["tipouser"]));
        }

        protected bool PuedeAgregarObservacionVenta(object estado, object asignado)
        {
            return FacturacionElectronicaFlujoService.PuedeAgregarObservacion(LeerEntero(estado),
                LeerEntero(asignado), UsuarioActual, LeerEntero(Session["tipouser"]));
        }

        protected void GuardarObservacionVenta_Click(object sender, EventArgs e)
        {
            try
            {
                int ventaId = LeerEntero(hfObservacionVentaId.Value);
                if (ventaId <= 0 || ventaId != LeerEntero(hfVentaId.Value))
                    throw new InvalidOperationException("Seleccione nuevamente la orden.");
                FacturacionElectronicaFlujoService.AgregarObservacion(ventaId, UsuarioActual, txtObservacionVenta.Text);
                txtObservacionVenta.Text = string.Empty;
                CargarObservacionesVenta(ventaId);
                lblObservacionVentaMensaje.Text = "Observación guardada correctamente.";
            }
            catch (InvalidOperationException ex) { lblObservacionVentaMensaje.Text = HttpUtility.HtmlEncode(ex.Message); }
        }

        private void CargarObservacionesVenta(int ventaId)
        {
            var observaciones = FacturacionElectronicaFlujoService.ObtenerObservaciones(ventaId, UsuarioActual);
            rptObservacionesVenta.DataSource = observaciones;
            rptObservacionesVenta.DataBind();
            lblObservacionesVacias.Visible = observaciones.Count == 0;
        }

        protected void AsignacionGestion_Changed(object sender, EventArgs e)
        {
            var lista = (DropDownList)sender;
            var fila = (GridViewRow)lista.NamingContainer;
            int ventaId = LeerEntero(gvVentas.DataKeys[fila.RowIndex].Value);
            try
            {
                FacturacionElectronicaFlujoService.AsignarGestion(ventaId, LeerEntero(lista.SelectedValue), UsuarioActual);
                if (hfVentaId.Value == ventaId.ToString(CultureInfo.InvariantCulture)) OcultarGestion();
                MostrarMensaje("Asignación guardada correctamente.", true);
            }
            catch (InvalidOperationException ex) { MostrarMensaje(ex.Message, false); }
            CargarVentas();
        }

        protected void gvVentas_PageIndexChanging(object sender, GridViewPageEventArgs e)
        {
            gvVentas.PageIndex = e.NewPageIndex;
            OcultarGestion();
            CargarBandeja();
        }

        protected void gvVentas_RowCommand(object sender, GridViewCommandEventArgs e)
        {
            int ventaId;
            if (!int.TryParse(Convert.ToString(e.CommandArgument), out ventaId) || ventaId <= 0)
                return;

            if (EsConsultaSupervisor && (e.CommandName == "Tomar" || e.CommandName == "Gestionar" || e.CommandName == "VerGestion"))
            {
                MostrarGestion(ventaId, true);
                return;
            }

            if (e.CommandName == "Tomar")
            {
                if (UsuarioActual <= 0)
                {
                    MostrarMensaje("No fue posible identificar al usuario conectado.", false);
                    return;
                }

                string responsable;
                if (!FacturacionElectronicaFlujoService.TomarGestion(ventaId, UsuarioActual, out responsable))
                {
                    MostrarMensaje("La orden ya no está disponible para gestión en Servicio al Cliente.", false);
                    CargarBandeja();
                    return;
                }

                MostrarGestion(ventaId, false);
                CargarBandeja();
                MostrarMensaje("Orden disponible para gestión.", true);
            }
            else if (e.CommandName == "Gestionar")
            {
                MostrarGestion(ventaId, false);
            }
            else if (e.CommandName == "VerGestion")
            {
                MostrarGestion(ventaId, true);
            }
        }

        protected void btnFinalizarGestion_Click(object sender, EventArgs e)
        {
            int ventaId;
            if (!int.TryParse(hfVentaId.Value, out ventaId) || ventaId <= 0)
            {
                MostrarMensaje("Seleccione nuevamente la orden que desea finalizar.", false);
                return;
            }

            DateTime fechaFinalizacion;
            if (!DateTime.TryParseExact(txtFechaFinalizacion.Text, "yyyy-MM-dd", CultureInfo.InvariantCulture,
                DateTimeStyles.None, out fechaFinalizacion))
            {
                MostrarMensaje("Ingrese una fecha de finalización válida.", false);
                return;
            }

            DateTime fechaVencimientoValor;
            DateTime? fechaVencimiento = null;
            if (!string.IsNullOrWhiteSpace(txtFechaVencimiento.Text))
            {
                if (!DateTime.TryParseExact(txtFechaVencimiento.Text, "yyyy-MM-dd", CultureInfo.InvariantCulture,
                    DateTimeStyles.None, out fechaVencimientoValor))
                {
                    MostrarMensaje("Ingrese una fecha de vencimiento válida.", false);
                    return;
                }
                fechaVencimiento = fechaVencimientoValor.Date;
            }

            if (string.IsNullOrWhiteSpace(txtReferenciaEfact.Text))
            {
                MostrarMensaje("No fue posible identificar el número del proceso.", false);
                return;
            }
            string rutaFisica = null;
            string nombreOriginal = null;
            string rutaVirtual = null;
            string tipoArchivo = null;
            int tamanoArchivo = 0;

            if (fuEvidencia.HasFile)
            {
                string extension = Path.GetExtension(fuEvidencia.FileName);
                if (!ExtensionesEvidencia.Contains(extension))
                {
                    MostrarMensaje("La evidencia debe ser un archivo PDF, JPG o PNG.", false);
                    return;
                }
                if (fuEvidencia.PostedFile.ContentLength <= 0 || fuEvidencia.PostedFile.ContentLength > TamanoMaximoEvidencia)
                {
                    MostrarMensaje("La evidencia está vacía o supera el límite de 8 MB.", false);
                    return;
                }

                nombreOriginal = Path.GetFileName(fuEvidencia.FileName);
                string nombreSeguro = ventaId + "_" + Guid.NewGuid().ToString("N") + extension.ToLowerInvariant();
                int cliFe = AspxMvc.Clases.OneDriveStorageService.ResolverClientePorVenta(ventaId);
                rutaFisica = null;
                rutaVirtual = cliFe > 0
                    ? AspxMvc.Clases.OneDriveStorageService.SubirStreamCliente(cliFe, "FACTURACION_ELECTRONICA", nombreSeguro, fuEvidencia.PostedFile.InputStream, fuEvidencia.PostedFile.ContentLength)
                    : AspxMvc.Clases.OneDriveStorageService.SubirStreamSinCliente("FACTURACION_ELECTRONICA", "EVIDENCIAS", nombreSeguro, fuEvidencia.PostedFile.InputStream, fuEvidencia.PostedFile.ContentLength);
                tipoArchivo = fuEvidencia.PostedFile.ContentType;
                tamanoArchivo = fuEvidencia.PostedFile.ContentLength;
            }

            try
            {
                if (!string.IsNullOrEmpty(rutaFisica))
                    fuEvidencia.SaveAs(rutaFisica);
                string error;
                string resumenFinal = string.IsNullOrEmpty(rutaVirtual) ? "Gestión finalizada con evidencia existente." : "Gestión finalizada con evidencia.";
                bool finalizada = FacturacionElectronicaFlujoService.FinalizarGestion(ventaId, UsuarioActual,
                    txtReferenciaEfact.Text, fechaFinalizacion, fechaVencimiento, resumenFinal,
                    string.Empty, nombreOriginal, rutaVirtual, tipoArchivo,
                    tamanoArchivo, out error);
                if (!finalizada)
                {
                    if (AspxMvc.Clases.OneDriveStorageService.EsReferencia(rutaVirtual))
                        AspxMvc.Clases.OneDriveStorageService.EliminarSiExiste(rutaVirtual);
                    else if (!string.IsNullOrEmpty(rutaFisica) && File.Exists(rutaFisica))
                        File.Delete(rutaFisica);
                    MostrarMensaje(error, false);
                    return;
                }

                OcultarGestion();
                CargarBandeja();
                MostrarMensaje("La orden fue finalizada y quedó registrada en el historial.", true);
            }
            catch (Exception ex)
            {
                if (AspxMvc.Clases.OneDriveStorageService.EsReferencia(rutaVirtual))
                    AspxMvc.Clases.OneDriveStorageService.EliminarSiExiste(rutaVirtual);
                else if (!string.IsNullOrEmpty(rutaFisica) && File.Exists(rutaFisica))
                    File.Delete(rutaFisica);
                MostrarMensaje("No fue posible finalizar la orden: " + ex.Message, false);
            }
        }

        protected void btnAbrirDevolucion_Click(object sender, EventArgs e)
        {
            int ventaId;
            if (!int.TryParse(hfVentaId.Value, out ventaId) || ventaId <= 0)
            {
                MostrarMensaje("Seleccione nuevamente la orden que desea devolver.", false);
                return;
            }

            HistorialDevueltasService.PrepararDestinos(ddlDestinoDevolucion, ventaId, "SERVICIO_CLIENTE");
            ddlComercialDevolucion.SelectedValue = "0";
            txtMotivoDevolucion.Text = string.Empty;
            pnlDevolucion.Visible = true;
            hfDevolucionAbierta.Value = "1";
            ScriptManager.RegisterStartupScript(this, GetType(), "destinoDevolucion",
                "feActualizarDestinoComercial();", true);
        }

        protected VentaElectronicaDatos datosPaquete;
        protected Panel pnlRequisitosPaquete;
        protected DatosAccesoEfact datosAccesoEfact;
        protected Panel pnlHerramientasOrden;
        protected Button btnGuardarRequisitosPaquete;
        protected Label lblRequisitosPaqueteMensaje, lblClienteTitulo;

        protected void ReabrirRequisitosPaquete(object sender, EventArgs e)
        {
            ScriptManager.RegisterStartupScript(this, GetType(), "requisitosPaquete",
                "var p=document.getElementById('" + pnlRequisitosPaquete.ClientID + "');var d=p&&p.querySelector('.paquete-ventana');if(d&&!d.open)d.showModal();", true);
        }

        protected void GuardarRequisitosPaquete(object sender, EventArgs e)
        {
            int ventaId;
            if (!int.TryParse(hfVentaId.Value, out ventaId) || ventaId <= 0) return;
            try
            {
                VentaElectronicaDatosService.ActualizarPaquete(ventaId, UsuarioActual, datosPaquete.Exportar(true));
                datosPaquete.CargarVenta(ventaId, true);
                lblRequisitosPaqueteMensaje.Text = "Requisitos guardados correctamente.";
            }
            catch (InvalidOperationException ex) { lblRequisitosPaqueteMensaje.Text = HttpUtility.HtmlEncode(ex.Message); }
            catch (SqlException ex)
            {
                System.Diagnostics.Trace.TraceError("Paquete de facturación: error SQL {0} al guardar requisitos.", ex.Number);
                lblRequisitosPaqueteMensaje.Text = "No fue posible guardar los requisitos. Intente nuevamente.";
            }
            ReabrirRequisitosPaquete(sender, e);
        }

        protected void btnConfirmarDevolucion_Click(object sender, EventArgs e)
        {
            int ventaId;
            if (!int.TryParse(hfVentaId.Value, out ventaId) || ventaId <= 0)
            {
                pnlDevolucion.Visible = false;
                MostrarMensaje("Seleccione nuevamente la orden que desea devolver.", false);
                return;
            }

            string destino = ddlDestinoDevolucion.SelectedValue;
            int receptorComercial = 0;
            if (destino == "COMERCIAL")
                int.TryParse(ddlComercialDevolucion.SelectedValue, out receptorComercial);

            if (!VentasFlujoService.DevolverVenta(ventaId, destino, txtMotivoDevolucion.Text,
                UsuarioActual, receptorComercial))
            {
                hfDevolucionAbierta.Value = "1";
                MostrarMensaje("Ingrese el motivo y verifique el departamento o destinatario seleccionado.", false);
                ScriptManager.RegisterStartupScript(this, GetType(), "destinoDevolucion",
                    "feActualizarDestinoComercial();", true);
                return;
            }

            string nombreDestino = ddlDestinoDevolucion.SelectedItem == null
                ? "el departamento seleccionado" : ddlDestinoDevolucion.SelectedItem.Text;
            pnlDevolucion.Visible = false;
            OcultarGestion();
            CargarBandeja();
            MostrarMensaje("La orden fue enviada a " + nombreDestino + " con el motivo registrado.", true);
        }

        protected void btnCancelarGestion_Click(object sender, EventArgs e)
        {
            OcultarGestion();
        }

        protected void btnDescargarEvidencia_Click(object sender, EventArgs e)
        {
            int ventaId;
            if (!int.TryParse(hfVentaId.Value, out ventaId) || ventaId <= 0)
                return;

            string ruta = null;
            string nombre = null;
            string tipo = null;
            using (SqlConnection conexion = new SqlConnection(cadenaConexion))
            using (SqlCommand comando = new SqlCommand(@"
                SELECT G.EvidenciaRuta, G.EvidenciaNombre, G.EvidenciaTipo
                  FROM dbo.FacturacionElectronicaGestion G
                  INNER JOIN GTCLIENTESSERVICIOS V ON V.sec = G.VentaId
                  INNER JOIN GTSERVICIOS S ON S.idServicio = V.idServicio
                 WHERE G.VentaId = @venta
                   AND S.descripcion COLLATE Latin1_General_CI_AI IN ('FACTURACION ELECTRONICA', 'PAQUETE DE FACTURACION')", conexion))
            {
                comando.Parameters.Add("@venta", SqlDbType.Int).Value = ventaId;
                conexion.Open();
                using (SqlDataReader lector = comando.ExecuteReader())
                {
                    if (lector.Read())
                    {
                        ruta = Convert.ToString(lector["EvidenciaRuta"]);
                        nombre = Path.GetFileName(Convert.ToString(lector["EvidenciaNombre"]));
                        tipo = Convert.ToString(lector["EvidenciaTipo"]);
                    }
                }
            }

            if (string.IsNullOrWhiteSpace(ruta))
            {
                MostrarMensaje("La orden no tiene una evidencia disponible.", false);
                return;
            }

            string raiz = Path.GetFullPath(Server.MapPath("~/App_Data/FacturacionElectronicaEvidencias"));
            string archivo = Path.GetFullPath(Server.MapPath(ruta));
            if (!archivo.StartsWith(raiz + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase) || !File.Exists(archivo))
            {
                MostrarMensaje("El archivo de evidencia no está disponible.", false);
                return;
            }

            Response.Clear();
            Response.ContentType = string.IsNullOrWhiteSpace(tipo) ? "application/octet-stream" : tipo;
            Response.AddHeader("Content-Disposition", "attachment; filename=\"" + (nombre ?? "evidencia").Replace("\"", string.Empty) + "\"");
            Response.TransmitFile(archivo);
            HttpContext.Current.ApplicationInstance.CompleteRequest();
        }

        private void CargarEvidenciasGestion(int ventaId, DataRow fila)
        {
            string evidenciaNombre = Convert.ToString(fila["EvidenciaNombre"]);
            string evidenciaRuta = Convert.ToString(fila["EvidenciaRuta"]);

            // En Servicio al Cliente únicamente se presenta la evidencia de Aprobación de la operación Efact
            if (phEvidenciaConfirmacionDisponible != null) phEvidenciaConfirmacionDisponible.Visible = false;
            if (phEvidenciaConfirmacionPendiente != null) phEvidenciaConfirmacionPendiente.Visible = false;

            // Aprobación de la operación (Efact / BackOffice)
            try
            {
                string carpetaEvidencias = Server.MapPath("~/App_Data/FacturacionElectronicaEvidencias");
                var infoAprobacion = FacturacionElectronicaFlujoService.ObtenerEvidenciaAprobacionEfact(ventaId, carpetaEvidencias);
                if (infoAprobacion != null && infoAprobacion.TieneAprobacion && !string.IsNullOrWhiteSpace(infoAprobacion.AprobacionDataUrl))
                {
                    imgEvidenciaAprobacion.ImageUrl = infoAprobacion.AprobacionDataUrl;
                    imgEvidenciaAprobacion.Visible = true;
                    lblEvidenciaAprobacionNombre.Text = infoAprobacion.AprobacionNombre ?? "Comprobante Efact";
                    phEvidenciaAprobacionDisponible.Visible = true;
                    phEvidenciaAprobacionPendiente.Visible = false;
                    hfAprobacionRutaVirtual.Value = infoAprobacion.AprobacionRutaVirtual ?? string.Empty;
                    hfAprobacionTipo.Value = infoAprobacion.AprobacionTipo ?? "image/png";
                    hfAprobacionNombre.Value = infoAprobacion.AprobacionNombre ?? "efact_aprobacion.png";
                }
                else
                {
                    phEvidenciaAprobacionDisponible.Visible = false;
                    phEvidenciaAprobacionPendiente.Visible = EfactApiFabrica.IntegracionHabilitada;
                    lblEstadoAprobacionTexto.Text = (infoAprobacion != null && !string.IsNullOrWhiteSpace(infoAprobacion.AprobacionEstadoTexto))
                        ? infoAprobacion.AprobacionEstadoTexto : "Pendiente de aprobación en Efact";
                    hfAprobacionRutaVirtual.Value = string.Empty;
                    hfAprobacionTipo.Value = string.Empty;
                    hfAprobacionNombre.Value = string.Empty;
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.TraceWarning("Error al cargar evidencia aprobación Efact venta {0}: {1}", ventaId, ex.Message);
                phEvidenciaAprobacionDisponible.Visible = false;
                phEvidenciaAprobacionPendiente.Visible = EfactApiFabrica.IntegracionHabilitada;
                lblEstadoAprobacionTexto.Text = "Pendiente de aprobación en Efact";
            }

            // Sección manual de respaldo / finalización
            // No mostrar si corresponde al comprobante automático de Efact
            bool esEvidenciaAutomatica = !string.IsNullOrWhiteSpace(evidenciaNombre)
                && (evidenciaNombre.StartsWith("efact_aprobacion_", StringComparison.OrdinalIgnoreCase)
                    || evidenciaNombre.StartsWith("confirmacion_compra_", StringComparison.OrdinalIgnoreCase)
                    || evidenciaNombre.StartsWith("comprobante_efact_", StringComparison.OrdinalIgnoreCase));
            lblEvidenciaActual.Text = (!string.IsNullOrWhiteSpace(evidenciaNombre) && !esEvidenciaAutomatica)
                ? "Archivo registrado: " + evidenciaNombre : string.Empty;
            btnDescargarEvidencia.Visible = !string.IsNullOrWhiteSpace(evidenciaRuta) && !esEvidenciaAutomatica;
        }

        protected void btnDescargarConfirmacion_Click(object sender, EventArgs e)
        {
            btnDescargarEvidencia_Click(sender, e);
        }

        protected void btnDescargarAprobacion_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(hfAprobacionRutaVirtual.Value))
            {
                MostrarMensaje("El comprobante de aprobación no está disponible.", false);
                return;
            }

            string raiz = Path.GetFullPath(Server.MapPath("~/App_Data/FacturacionElectronicaEvidencias"));
            string archivo = Path.GetFullPath(Server.MapPath(hfAprobacionRutaVirtual.Value));
            if (!archivo.StartsWith(raiz + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase) || !File.Exists(archivo))
            {
                MostrarMensaje("El archivo de aprobación no está disponible en el servidor.", false);
                return;
            }

            Response.Clear();
            Response.ContentType = string.IsNullOrWhiteSpace(hfAprobacionTipo.Value) ? "application/octet-stream" : hfAprobacionTipo.Value;
            string nombreDescarga = string.IsNullOrWhiteSpace(hfAprobacionNombre.Value) ? "efact_aprobacion.png" : hfAprobacionNombre.Value;
            Response.AddHeader("Content-Disposition", "attachment; filename=\"" + nombreDescarga.Replace("\"", string.Empty) + "\"");
            Response.TransmitFile(archivo);
            HttpContext.Current.ApplicationInstance.CompleteRequest();
        }

        protected void btnHistorialPaquetes_Click(object sender, EventArgs e)
        {
            int ventaId;
            if (int.TryParse(hfVentaId.Value, out ventaId) && ventaId > 0) historialCliente.Mostrar(ventaId, true);
        }
        protected void btnHistorialCorreos_Click(object sender, EventArgs e)
        {
            int ventaId;
            if (int.TryParse(hfVentaId.Value, out ventaId) && ventaId > 0) historialCliente.Mostrar(ventaId, false);
        }
        protected void btnEnviarCorreo_Click(object sender, EventArgs e)
        {
            int ventaId;
            if (!int.TryParse(hfVentaId.Value, out ventaId) || ventaId <= 0)
            {
                MostrarMensaje("Seleccione nuevamente la orden.", false);
                ReabrirModalCorreo();
                return;
            }

            string destinatarios;
            if (string.IsNullOrWhiteSpace(txtCorreoPara.Text) || !ValidarDestinatariosOpcionales(txtCorreoPara.Text, out destinatarios))
            {
                MostrarMensaje("Ingrese un correo válido en Para.", false);
                ReabrirModalCorreo();
                return;
            }
            if (string.IsNullOrWhiteSpace(txtCorreoAsunto.Text) || string.IsNullOrWhiteSpace(txtCorreoMensaje.Text))
            {
                MostrarMensaje("Ingrese el asunto y el mensaje del correo.", false);
                ReabrirModalCorreo();
                return;
            }

            string cc;
            string cco;
            if (!ValidarDestinatariosOpcionales(txtCorreoCC.Text, out cc)
                || !ValidarDestinatariosOpcionales(txtCorreoCCO.Text, out cco))
            {
                MostrarMensaje("Revise las direcciones ingresadas en Copia y Copia oculta.", false);
                ReabrirModalCorreo();
                return;
            }

            bool pieAutomatico = !string.Equals(ddlCorreoPie.SelectedValue, "MANUAL", StringComparison.OrdinalIgnoreCase);
            if (!pieAutomatico && string.IsNullOrWhiteSpace(txtCorreoPieManual.Text) && !fuCorreoPieImagen.HasFile)
            {
                MostrarMensaje("Ingrese el texto del pie de página o seleccione una imagen.", false);
                ReabrirModalCorreo();
                return;
            }

            byte[] adjunto = null;
            string nombreAdjunto = null;
            if (chkCorreoAdjuntarEvidencia.Checked)
            {
                string errorAdjunto;
                if (!ObtenerAdjuntoCorreo(ventaId, out adjunto, out nombreAdjunto, out errorAdjunto))
                {
                    MostrarMensaje(errorAdjunto, false);
                    ReabrirModalCorreo();
                    return;
                }
            }

            try
            {
                byte[] pieImagen;
                string pieImagenNombre;
                string errorPie;
                if (!ObtenerImagenPieCorreo(pieAutomatico, out pieImagen, out pieImagenNombre, out errorPie))
                {
                    MostrarMensaje(errorPie, false);
                    ReabrirModalCorreo();
                    return;
                }

                string mensaje = HttpUtility.HtmlEncode(txtCorreoMensaje.Text).Replace("\r\n", "<br/>").Replace("\n", "<br/>");
                if (!pieAutomatico && !string.IsNullOrWhiteSpace(txtCorreoPieManual.Text))
                    mensaje += "<br/><br/>" + HttpUtility.HtmlEncode(txtCorreoPieManual.Text).Replace("\r\n", "<br/>").Replace("\n", "<br/>");
                bool enviado = new CrmComunicaciones().EnviarCorreo(UsuarioActual, ventaId, destinatarios,
                    txtCorreoAsunto.Text.Trim(), mensaje, adjunto, nombreAdjunto, false, false,
                    cc, cco, false, true, pieImagen, pieImagenNombre, true);
                if (!enviado)
                {
                    MostrarMensaje("El usuario no tiene una cuenta de correo activa configurada en el CRM.", false);
                    ReabrirModalCorreo();
                    return;
                }

                MostrarMensaje("Correo enviado correctamente al cliente.", true);
                ScriptManager.RegisterStartupScript(this, GetType(), "cerrarCorreo", "feCerrarCorreo();if(window.AppGlobalLoader)window.AppGlobalLoader.hide();", true);
            }
            catch
            {
                MostrarMensaje("No fue posible enviar el correo con la configuración actual del CRM.", false);
                ReabrirModalCorreo();
            }
        }

        private bool EsConsultaSupervisor
        {
            get { return FacturacionElectronicaFlujoService.EsPerfilConsulta(LeerEntero(Session["tipouser"])); }
        }

        private bool EsAdministrador
        {
            get { return LeerEntero(Session["tipouser"]) == 1; }
        }

        protected bool PuedeCambiarEstado(object estado, object asignado, object gestion)
        {
            int actual = LeerEntero(estado);
            return !EsConsultaSupervisor && UsuarioActual > 0
                && (actual == 10 || (actual == 1 && LeerEntero(gestion) == 1));
        }

        protected string ValorEstadoGestion(object estado, object asignado)
        {
            return FacturacionElectronicaFlujoService.ValorEstado(LeerEntero(estado), LeerEntero(asignado));
        }

        protected void EstadoGestion_Changed(object sender, EventArgs e)
        {
            if (EsConsultaSupervisor) { CargarBandeja(); return; }
            var lista = (DropDownList)sender;
            int ventaId;
            if (!int.TryParse(lista.Attributes["data-venta"], out ventaId)) return;
            string seleccionado = lista.SelectedValue;
            if (seleccionado == "10")
            {
                bool liberada = FacturacionElectronicaFlujoService.LiberarGestion(ventaId, UsuarioActual);
                OcultarGestion();
                CargarBandeja();
                MostrarMensaje(liberada ? "Servicio en gestión." : "No puede cambiar el estado de este servicio.", liberada);
                return;
            }
            if (lista.Attributes["data-estado"] == "1" && !FacturacionElectronicaFlujoService.LiberarGestion(ventaId, UsuarioActual))
            {
                MostrarMensaje("No puede reabrir este servicio.", false);
                CargarBandeja();
                return;
            }
            string responsable;
            if (!FacturacionElectronicaFlujoService.TomarGestion(ventaId, UsuarioActual, out responsable))
            {
                MostrarMensaje("El servicio ya no está disponible para su gestión.", false);
                CargarBandeja();
                return;
            }
            MostrarGestion(ventaId, false);
            if (seleccionado == "7" || seleccionado == "6" || seleccionado == "11")
            {
                btnAbrirDevolucion_Click(sender, e);
                ddlDestinoDevolucion.SelectedValue = seleccionado == "7" ? "COMERCIAL" : seleccionado == "6" ? "ANALISIS" : "COBRANZA";
                ScriptManager.RegisterStartupScript(this, GetType(), "estadoDevolucion", "feActualizarDestinoComercial();", true);
            }
            else if (seleccionado == "1")
            {
                MostrarMensaje("Complete los datos y la evidencia de finalización del servicio.", true);
                ScriptManager.RegisterStartupScript(this, GetType(), "estadoFinalizar", "document.querySelector('.fe-management').scrollIntoView({block:'start'});", true);
            }
            CargarBandeja();
        }
        protected string ObtenerComandoAccion(object estadoProceso, object asignacionUsuario, object tieneGestion)
        {
            int estado = LeerEntero(estadoProceso);
            int asignado = LeerEntero(asignacionUsuario);
            if (estado == 2 || estado == 6 || estado == 7 || estado == 11) return string.Empty;
            if (EsConsultaSupervisor) return "VerGestion";
            if (EsAdministrador && estado != FacturacionElectronicaFlujoService.EstadoProceso) return "VerGestion";
            if (estado == 1 && LeerEntero(tieneGestion) == 1)
                return "VerGestion";
            if (estado != FacturacionElectronicaFlujoService.EstadoProceso)
                return string.Empty;
            return asignado == 0 ? "Tomar" : "Gestionar";
        }

        protected string ObtenerTextoAccion(object estadoProceso, object asignacionUsuario, object tieneGestion)
        {
            string comando = ObtenerComandoAccion(estadoProceso, asignacionUsuario, tieneGestion);
            if (EsConsultaSupervisor) return "VER VENTA";
            if (comando == "Tomar") return "GESTIONAR";
            if (comando == "Gestionar") return "PENDIENTE";
            if (comando == "VerGestion") return "VER CIERRE";
            return string.Empty;
        }

        protected bool PuedeMostrarAccion(object estadoProceso, object asignacionUsuario, object tieneGestion)
        {
            return !string.IsNullOrEmpty(ObtenerComandoAccion(estadoProceso, asignacionUsuario, tieneGestion));
        }

        protected string ObtenerClaseEstado(object estadoProceso)
        {
            int estado = LeerEntero(estadoProceso);
            if (estado == 1) return "fe-status fe-status--done";
            if (estado == 2 || estado == 6 || estado == 7 || estado == 11) return "fe-status fe-status--returned";
            return "fe-status";
        }

        private void MostrarGestion(int ventaId, bool soloLectura)
        {
            soloLectura = soloLectura || EsConsultaSupervisor;
            DataTable datos = new DataTable();
            using (SqlConnection conexion = new SqlConnection(cadenaConexion))
            using (SqlCommand comando = new SqlCommand(@"
                SELECT V.sec, V.idCliente, V.Detalle,V.FechaVenta,V.FechaVencimientoServicio,V.CantidadFacturasEmitir,
                       ISNULL(NULLIF(LTRIM(RTRIM(V.proceso)), ''), CONVERT(varchar(20), V.sec)) AS Proceso,
                       C.nombreRazonSocial AS Cliente, S.descripcion AS Servicio, V.estadoProceso,
                       ISNULL(V.asignacionUsuario, 0) AS AsignacionUsuario,
                       G.ReferenciaEfact, G.FechaFinalizacion, G.FechaVencimiento, G.Resultado, G.Observacion,
                       G.EvidenciaNombre, G.EvidenciaRuta
                  FROM GTCLIENTESSERVICIOS V
                  INNER JOIN CLIENTES C ON C.codCliente = V.idCliente
                  INNER JOIN GTSERVICIOS S ON S.idServicio = V.idServicio
                  LEFT JOIN dbo.FacturacionElectronicaGestion G ON G.VentaId = V.sec
                 WHERE V.sec = @venta
                   AND S.descripcion COLLATE Latin1_General_CI_AI IN ('FACTURACION ELECTRONICA', 'PAQUETE DE FACTURACION')", conexion))
            {
                comando.Parameters.Add("@venta", SqlDbType.Int).Value = ventaId;
                using (SqlDataAdapter adaptador = new SqlDataAdapter(comando))
                    adaptador.Fill(datos);
            }

            if (datos.Rows.Count == 0)
            {
                MostrarMensaje("No se encontró la orden seleccionada.", false);
                return;
            }

            DataRow fila = datos.Rows[0];
            int estado = LeerEntero(fila["estadoProceso"]);
            if (estado == 2 || estado == 6 || estado == 7 || estado == 11)
            {
                pnlGestion.Visible = false;
                MostrarMensaje("La orden está en otro departamento. Podrá abrirla cuando retorne a Servicio al Cliente.", false);
                return;
            }
            if (!soloLectura && estado != FacturacionElectronicaFlujoService.EstadoProceso)
            {
                MostrarMensaje("La orden ya no está activa en Servicio al Cliente.", false);
                return;
            }

            string responsable;
            if (!soloLectura
                && !FacturacionElectronicaFlujoService.TomarGestion(ventaId, UsuarioActual, out responsable))
            {
                MostrarMensaje("La orden ya no está disponible para gestión.", false);
                return;
            }

            hfVentaId.Value = ventaId.ToString(CultureInfo.InvariantCulture);
            lblClienteGestion.Text = HttpUtility.HtmlEncode(Convert.ToString(fila["Cliente"]));
            string servicio = Convert.ToString(fila["Servicio"]);
            bool esFacturacion = FacturacionElectronicaFlujoService.EsFacturacionElectronica(servicio);
            string proveedor = esFacturacion
                ? FacturacionElectronicaFlujoService.ObtenerProveedor(Convert.ToString(fila["Detalle"]))
                : "Firma Electrónica";
            lblTituloPagina.Text = esFacturacion
                ? (FacturacionElectronicaFlujoService.EsPaqueteFacturacion(servicio) ? "Paquete de facturación" : "Facturación electrónica")
                : "Firma Electrónica";
            lblGestionTitulo.Text = (soloLectura ? (estado == 1 ? "Cierre de la Orden " : "Consultar Orden ") : "Gestionar Orden ") + proveedor;
            ConfigurarCredencialesProveedor(LeerEntero(fila["idCliente"]), FacturacionElectronicaFlujoService.EsPaqueteFacturacion(servicio) ? "Efact" : proveedor,
                esFacturacion);
            lnkAccesoProveedor.NavigateUrl = Clases.AccesosFacturacion.Url(proveedor);
            lnkAccesoProveedor.Text = "Acceder a " + proveedor.ToLowerInvariant();
            bool esPaquete = FacturacionElectronicaFlujoService.EsPaqueteFacturacion(servicio);
            pnlRequisitosPaquete.Visible = esPaquete;
            if (esPaquete)
            {
                datosPaquete.Configurar(true, DateTime.Today, string.Empty, string.Empty, "Efact");
                datosPaquete.CargarVenta(ventaId, true);
                datosPaquete.SoloConsulta(soloLectura);
            }
            btnGuardarRequisitosPaquete.Visible = esPaquete && !soloLectura;
            lblRequisitosPaqueteMensaje.Text = string.Empty;

            if (string.Equals(proveedor, "Efact", StringComparison.OrdinalIgnoreCase) && esPaquete)
            {
                FacturacionElectronicaFlujoService.ProcesarRecargaAutomatica(ventaId);
            }

            var efactIntegracion = (Controls.EfactIntegracionPanel)pnlGestion.FindControl("integracionEfact");
            if (efactIntegracion != null)
            {
                efactIntegracion.Preparar(
                    LeerEntero(fila["idCliente"]), string.Equals(proveedor, "Efact", StringComparison.OrdinalIgnoreCase) ? "DOCUMENTOS" : "", ventaId);
            }
            txtReferenciaEfact.Text = Convert.ToString(fila["Proceso"]);
            txtFechaFinalizacion.Text = fila["FechaFinalizacion"] == DBNull.Value
                ? DateTime.Today.ToString("yyyy-MM-dd") : Convert.ToDateTime(fila["FechaFinalizacion"]).ToString("yyyy-MM-dd");
            txtFechaVencimiento.Text = fila["FechaVencimiento"] == DBNull.Value
                ? (fila["FechaVencimientoServicio"] == DBNull.Value
                    ? VentaRevisionService.VencimientoPredeterminado(fila["FechaVenta"] == DBNull.Value ? DateTime.Today : Convert.ToDateTime(fila["FechaVenta"]),
                        Convert.ToString(fila["Servicio"]), Convert.ToString(fila["Detalle"])).ToString("yyyy-MM-dd")
                    : Convert.ToDateTime(fila["FechaVencimientoServicio"]).ToString("yyyy-MM-dd"))
                : Convert.ToDateTime(fila["FechaVencimiento"]).ToString("yyyy-MM-dd");
            CargarEvidenciasGestion(ventaId, fila);
            string evidencia = Convert.ToString(fila["EvidenciaNombre"]);

            txtReferenciaEfact.ReadOnly = true;
            txtFechaFinalizacion.ReadOnly = soloLectura;
            txtFechaVencimiento.ReadOnly = soloLectura;
            fuEvidencia.Enabled = !soloLectura;
            btnFinalizarGestion.Visible = !soloLectura;
            btnAbrirDevolucion.Visible = !soloLectura;
            btnVerRespuestaGestion.Visible = !soloLectura
                && FacturacionElectronicaFlujoService.ObtenerRespuestaRetorno(
                    ventaId, UsuarioActual, "FACTURACION ELECTRONICA") != null;
            bool permiteFacturas = esFacturacion && !FacturacionElectronicaFlujoService.EsPaqueteFacturacion(servicio);
            seccionFacturas.Visible = permiteFacturas;
            btnHistorialPaquetes.Visible = esPaquete;
            btnHistorialCorreos.Visible = !esPaquete;
            ViewState["FacturaSoloLectura"] = soloLectura || !permiteFacturas;
            pnlNuevaFactura.Visible = permiteFacturas && !soloLectura;
            btnEditarServicio.Visible = !soloLectura;
            btnEditarServicio.Enabled = true;
            btnEditarServicio.Attributes.Remove("disabled");
            LimpiarNuevaFactura();
            CargarResumenEconomicoVenta(ventaId);
            if (permiteFacturas)
            {
                CargarDatosOrdenFactura(ventaId);
                CargarFacturasProceso(ventaId);
                ActualizarIndicadorSaldoModal(ventaId);
            }
            else
            {
                CargarInformacionFacturacionComercial(ventaId);
            }
            CargarContactoCliente(ventaId, evidencia);
            HistorialDevueltasService.PrepararDestinos(ddlDestinoDevolucion, ventaId, "SERVICIO_CLIENTE");
            pnlDevolucion.Visible = !soloLectura;
            hfDevolucionAbierta.Value = "0";
            hfObservacionVentaId.Value = ventaId.ToString(CultureInfo.InvariantCulture);
            btnObservaciones.Attributes["data-permite-observacion"] = PuedeAgregarObservacionVenta(estado, fila["asignacionUsuario"]) ? "1" : "0";
            txtObservacionVenta.Text = string.Empty;
            lblObservacionVentaMensaje.Text = string.Empty;
            CargarObservacionesVenta(ventaId);
            pnlGestion.Visible = true;
        }

        private void CargarDatosOrdenFactura(int ventaId)
        {
            DatosOrdenFacturaElectronica datos = FacturacionElectronicaFlujoService.ObtenerDatosOrdenFactura(ventaId);
            txtFacturaAsesor.Text = datos == null ? string.Empty : datos.Asesor;
            txtFacturaSistema.Text = datos == null ? string.Empty : datos.SistemaFacturacion;
            txtFacturaClienteNumeros.Text = datos == null ? string.Empty : datos.ClienteNumeros;
            txtFacturaRuc.Text = string.Empty;
            hfFechaVentaOriginal.Value = datos == null || !datos.FechaVenta.HasValue ? string.Empty
                : datos.FechaVenta.Value.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            txtFacturaFecha.Text = hfFechaVentaOriginal.Value;
            CargarFormasPagoEfact();
        }

        private decimal LeerImporteFactura(TextBox campo, string nombre, decimal? sugerido = null)
        {
            if (string.IsNullOrWhiteSpace(campo.Text) && sugerido.HasValue)
                return sugerido.Value;
            decimal importe;
            if (!FacturacionElectronicaFlujoService.IntentarLeerDecimalFactura(campo.Text, out importe))
                throw new InvalidOperationException("Ingrese un valor válido para " + nombre + ", usando coma o punto decimal sin separadores de miles.");
            return importe;
        }

        protected void btnAgregarFactura_Click(object sender, EventArgs e)
        {
            int ventaId;
            if (!int.TryParse(hfVentaId.Value, out ventaId) || ventaId <= 0)
            {
                MostrarErrorFactura("Seleccione una orden para registrar la factura.");
                return;
            }
            try
            {
                int facturaId = 0;
                if (!string.IsNullOrWhiteSpace(hfFacturaId.Value) && !int.TryParse(hfFacturaId.Value, out facturaId))
                    throw new InvalidOperationException("El registro seleccionado no es válido.");
                decimal cantidad = LeerImporteFactura(txtFacturaCantidad, "cantidad");
                decimal unitario = LeerImporteFactura(txtFacturaUnitario, "valor unitario");
                decimal base0 = LeerImporteFactura(txtFacturaIva0, "facturación IVA 0 %", 0m);
                decimal base15 = LeerImporteFactura(txtFacturaIva15, "facturación IVA 15 %",
                    Math.Max(0m, decimal.Round(cantidad * unitario, 2, MidpointRounding.AwayFromZero) - base0));
                decimal iva = LeerImporteFactura(txtFacturaIva, "IVA 15 %",
                    decimal.Round(base15 * 0.15m, 2, MidpointRounding.AwayFromZero));
                decimal total = LeerImporteFactura(txtFacturaTotal, "total", base0 + base15 + iva);
                FacturacionElectronicaFlujoService.RegistrarFactura(ventaId, UsuarioActual, new FacturaProcesoElectronico
                {
                    IdFactura = facturaId, FechaEmision = txtFacturaFecha.Text.Trim(),
                    ClienteFactura = txtFacturaClienteFactura.Text.Trim(), Ruc = txtFacturaRuc.Text.Trim(), Direccion = txtFacturaDireccion.Text.Trim(),
                    Telefono = txtFacturaTelefono.Text.Trim(), Correo = txtFacturaCorreo.Text.Trim(),
                    Concepto = txtFacturaConcepto.Text.Trim(), Detalle = txtFacturaDetalle.Text.Trim(),
                    Cantidad = cantidad, ValorUnitario = unitario, FacturacionIva0 = base0,
                    FacturacionIva15 = base15, Iva15 = iva, Total = total,
                    FormaPago = ddlFacturaFormaPago.SelectedValue, Observacion = null
                });
                LimpiarNuevaFactura();
                CargarFacturasProceso(ventaId);
                MostrarMensaje("Registro de facturación guardado correctamente.", true);
            }
            catch (InvalidOperationException ex) { MostrarErrorFactura(ex.Message); }
            catch (Exception)
            {
                MostrarErrorFactura("No se pudo guardar el registro de facturación. Si el problema continúa, contacte al administrador.");
            }
        }

        private void CargarFormasPagoEfact()
        {
            if (ddlFacturaFormaPago == null || ddlFacturaFormaPago.Items.Count > 0) return;
            var codigosPermitidos = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "01", "19", "20" };
            try
            {
                var catalogo = EfactFormaPagoDto.CatalogoEstandar;
                if (EfactApiFabrica.IntegracionHabilitada)
                {
                    var transporte = EfactApiFabrica.CrearOperativo(HttpContext.Current);
                    var servicioDocs = new EfactDocumentosService(transporte);
                    catalogo = servicioDocs.ConsultarFormasPagoAsync().GetAwaiter().GetResult();
                }
                if (catalogo == null || catalogo.Count == 0) catalogo = EfactFormaPagoDto.CatalogoEstandar;
                var filtrado = catalogo.Where(c => codigosPermitidos.Contains(c.Codigo)).ToList();
                if (filtrado.Count == 0) filtrado = EfactFormaPagoDto.CatalogoEstandar.Where(c => codigosPermitidos.Contains(c.Codigo)).ToList();
                ddlFacturaFormaPago.DataSource = filtrado;
                ddlFacturaFormaPago.DataTextField = "Descripcion";
                ddlFacturaFormaPago.DataValueField = "Codigo";
                ddlFacturaFormaPago.DataBind();
            }
            catch
            {
                ddlFacturaFormaPago.Items.Clear();
                foreach (var item in EfactFormaPagoDto.CatalogoEstandar.Where(c => codigosPermitidos.Contains(c.Codigo)))
                    ddlFacturaFormaPago.Items.Add(new ListItem(item.Descripcion, item.Codigo));
            }
            ddlFacturaFormaPago.Items.Insert(0, new ListItem("-- Seleccione --", ""));
            ddlFacturaFormaPago.ClearSelection();
        }

        protected void btnEmitirEfact_Click(object sender, EventArgs e)
        {
            if (!EfactApiFabrica.IntegracionHabilitada) return;
            int facturaEdicionId;
            if (int.TryParse(hfFacturaId.Value, out facturaEdicionId) && facturaEdicionId > 0)
            {
                MostrarErrorFactura("La emisión a Efact no está permitida durante la edición de una factura existente.");
                return;
            }
            int ventaId;
            if (!int.TryParse(hfVentaId.Value, out ventaId) || ventaId <= 0)
            {
                MostrarErrorFactura("Seleccione una orden para emitir la factura a Efact.");
                return;
            }

            try
            {
                int clienteId = 0;
                using (var conexion = new SqlConnection(cadenaConexion))
                using (var comando = new SqlCommand("SELECT idCliente FROM GTCLIENTESSERVICIOS WHERE sec = @VentaId", conexion))
                {
                    comando.Parameters.Add("@VentaId", SqlDbType.Int).Value = ventaId;
                    conexion.Open();
                    object res = comando.ExecuteScalar();
                    if (res != null && res != DBNull.Value) clienteId = Convert.ToInt32(res, CultureInfo.InvariantCulture);
                }

                if (clienteId <= 0)
                {
                    MostrarErrorFactura("No se encontró el cliente asociado a esta orden.");
                    return;
                }

                string ambiente = ConfigurationManager.AppSettings["EfactAmbiente"] ?? "PRODUCCION";
                var repoVinculo = new EfactVinculoRepositorio(cadenaConexion, UsuarioActual);
                var vinculo = repoVinculo.Consultar(clienteId, "Efact", ambiente);
                if (vinculo == null || !vinculo.IdUsuario.HasValue || vinculo.IdUsuario.Value <= 0)
                {
                    MostrarErrorFactura("El cliente no tiene un usuario Efact vinculado. Realice la vinculación desde Clientes antes de emitir.");
                    return;
                }

                long idUsuarioEfact = vinculo.IdUsuario.Value;
                var transporte = EfactApiFabrica.CrearOperativo(HttpContext.Current);
                var repoOperacion = new EfactOperacionRepositorio(cadenaConexion);
                var coordinador = new EfactOperacionCoordinador(repoOperacion);
                var servicioDocs = new EfactDocumentosService(transporte, coordinador);

                // Consulta y verificación previa de saldo documental
                var saldoRes = servicioDocs.ConsultarSaldoAsync(idUsuarioEfact).GetAwaiter().GetResult();
                if (saldoRes == null)
                {
                    MostrarErrorFactura("No se pudo conectar con el servicio de saldo documental de Efact. No se autoriza la emisiÃ³n sin saldo confirmado.");
                    ActualizarIndicadorSaldoModal(ventaId);
                    return;
                }
                else if (!saldoRes.ConsultaCorrecta || !saldoRes.SaldoDocumentos.HasValue)
                {
                    string errSaldo = saldoRes.HttpStatus == 401
                        ? "Error de autenticaciÃ³n con Efact (HTTP 401) al verificar saldo de documentos."
                        : "No se pudo verificar el saldo documental en Efact por error de conexiÃ³n o credenciales. No se autoriza la emisiÃ³n sin saldo confirmado.";
                    MostrarErrorFactura(errSaldo);
                    ActualizarIndicadorSaldoModal(ventaId);
                    return;
                }
                else if (saldoRes.SaldoDocumentos.Value <= 0)
                {
                    MostrarErrorFactura("El cliente no dispone de documentos electrÃ³nicos en Efact (saldo: 0). Adquiera un paquete de facturaciÃ³n antes de emitir.");
                    ActualizarIndicadorSaldoModal(ventaId);
                    return;
                }
                if (!EfactActivacionFunciones.Permite(transporte, EfactFuncion.EmisionFactura))
                {
                    MostrarErrorFactura("La emisión a Efact está desactivada en este entorno (modo seguro de pruebas).");
                    return;
                }

                decimal cantidad = LeerImporteFactura(txtFacturaCantidad, "cantidad");
                decimal unitario = LeerImporteFactura(txtFacturaUnitario, "valor unitario");
                decimal base0 = LeerImporteFactura(txtFacturaIva0, "facturación IVA 0 %", 0m);
                decimal base15 = LeerImporteFactura(txtFacturaIva15, "facturación IVA 15 %",
                    Math.Max(0m, decimal.Round(cantidad * unitario, 2, MidpointRounding.AwayFromZero) - base0));
                decimal iva = LeerImporteFactura(txtFacturaIva, "IVA 15 %",
                    decimal.Round(base15 * 0.15m, 2, MidpointRounding.AwayFromZero));
                decimal total = LeerImporteFactura(txtFacturaTotal, "total", base0 + base15 + iva);

                string ruc = (txtFacturaRuc.Text ?? string.Empty).Trim();
                string razonSocial = (txtFacturaClienteFactura.Text ?? string.Empty).Trim();
                string direccion = (txtFacturaDireccion.Text ?? string.Empty).Trim();
                string telefono = (txtFacturaTelefono.Text ?? string.Empty).Trim();
                string correo = (txtFacturaCorreo.Text ?? string.Empty).Trim();
                string concepto = (txtFacturaConcepto.Text ?? string.Empty).Trim();
                string detalle = (txtFacturaDetalle.Text ?? string.Empty).Trim();

                if (string.IsNullOrWhiteSpace(ruc))
                {
                    MostrarErrorFactura("Ingrese el RUC o cédula del cliente a facturar.");
                    return;
                }
                if (string.IsNullOrWhiteSpace(razonSocial))
                {
                    MostrarErrorFactura("Ingrese la razón social o nombre del cliente factura.");
                    return;
                }
                if (string.IsNullOrWhiteSpace(direccion))
                {
                    MostrarErrorFactura("Ingrese la dirección del cliente a facturar.");
                    return;
                }
                if (string.IsNullOrWhiteSpace(correo))
                {
                    MostrarErrorFactura("Ingrese el correo electrónico del cliente a facturar.");
                    return;
                }
                if (string.IsNullOrWhiteSpace(telefono))
                {
                    MostrarErrorFactura("Ingrese el teléfono del cliente a facturar.");
                    return;
                }

                string tipoId = ruc.Length == 13 ? "04" : (ruc.Length == 10 ? "05" : "04");
                string formaPago = (ddlFacturaFormaPago != null && !string.IsNullOrWhiteSpace(ddlFacturaFormaPago.SelectedValue))
                    ? ddlFacturaFormaPago.SelectedValue.Trim()
                    : "01";

                int facturaId = 0;
                int.TryParse(hfFacturaId.Value, out facturaId);

                if (facturaId <= 0)
                {
                    FacturacionElectronicaFlujoService.RegistrarFactura(ventaId, UsuarioActual, new FacturaProcesoElectronico
                    {
                        IdFactura = 0,
                        FechaEmision = txtFacturaFecha.Text.Trim(),
                        ClienteFactura = razonSocial,
                        Ruc = ruc,
                        Direccion = direccion,
                        Telefono = telefono,
                        Correo = correo,
                        Concepto = concepto,
                        Detalle = detalle,
                        Cantidad = cantidad,
                        ValorUnitario = unitario,
                        FacturacionIva0 = base0,
                        FacturacionIva15 = base15,
                        Iva15 = iva,
                        Total = total,
                        FormaPago = ddlFacturaFormaPago.SelectedValue,
                        Observacion = "Borrador previo a emisión Efact"
                    });
                    var facturasGuardadas = FacturacionElectronicaFlujoService.ObtenerFacturas(ventaId);
                    if (facturasGuardadas != null && facturasGuardadas.Count > 0)
                    {
                        facturaId = facturasGuardadas[facturasGuardadas.Count - 1].IdFactura;
                        hfFacturaId.Value = facturaId.ToString(CultureInfo.InvariantCulture);
                    }
                }

                if (facturaId <= 0)
                {
                    MostrarErrorFactura("No se pudo determinar el registro local de la factura para asociar la emisión.");
                    return;
                }

                var detalles = new List<EfactFacturaDetalle>();
                if (base0 > 0 && base15 > 0)
                {
                    detalles.Add(new EfactFacturaDetalle
                    {
                        Descripcion = (string.IsNullOrWhiteSpace(concepto) ? "Servicio" : concepto) + " (Tarifa 0%)",
                        Cantidad = 1,
                        PrecioUnitario = base0,
                        Descuento = 0m,
                        Iva = 0
                    });
                    detalles.Add(new EfactFacturaDetalle
                    {
                        Descripcion = (string.IsNullOrWhiteSpace(concepto) ? "Servicio" : concepto) + " (Tarifa 15%)",
                        Cantidad = 1,
                        PrecioUnitario = base15,
                        Descuento = 0m,
                        Iva = 15
                    });
                }
                else
                {
                    detalles.Add(new EfactFacturaDetalle
                    {
                        Descripcion = string.IsNullOrWhiteSpace(concepto) ? "Servicio" : concepto,
                        Cantidad = cantidad,
                        PrecioUnitario = unitario,
                        Descuento = 0m,
                        Iva = base15 > 0 ? 15 : 0
                    });
                }

                var solFactura = new EfactFacturaSolicitud
                {
                    FormaPago = formaPago,
                    DocumentosNecesariosConfirmados = 1,
                    ImportesCrm = new EfactFacturaImportes
                    {
                        Base0 = base0,
                        Base15 = base15,
                        Iva15 = iva,
                        Total = total
                    },
                    Cliente = new EfactFacturaCliente
                    {
                        TipoIdentificacion = tipoId,
                        Identificacion = ruc,
                        RazonSocial = razonSocial,
                        Direccion = direccion,
                        Correo = correo,
                        Celular = telefono
                    },
                    Detalles = detalles
                };

                string requestId = string.Format(CultureInfo.InvariantCulture, "factura-crm-{0}-{1}",
                    ventaId, facturaId);

                var operacion = new EfactOperacionSolicitud
                {
                    RequestId = requestId,
                    ClaveOperacion = facturaId.ToString(CultureInfo.InvariantCulture),
                    VentaId = ventaId,
                    FacturaId = facturaId,
                    ClienteId = clienteId,
                    IdUsuario = idUsuarioEfact,
                    Proveedor = "Efact",
                    Ambiente = ambiente,
                    Tipo = EfactDocumentosService.TipoEmision
                };

                var resultado = servicioDocs.EmitirFacturaAsync(operacion, solFactura).GetAwaiter().GetResult();
                if (resultado != null && (resultado.Estado == "CONFIRMADA" || resultado.FacturaAutorizada == true))
                {
                    FacturacionElectronicaFlujoService.RegistrarFactura(ventaId, UsuarioActual, new FacturaProcesoElectronico
                    {
                        IdFactura = facturaId,
                        NumFactura = resultado.NumeroComprobante,
                        FechaEmision = txtFacturaFecha.Text.Trim(),
                        ClienteFactura = razonSocial,
                        Ruc = ruc,
                        Direccion = direccion,
                        Telefono = telefono,
                        Correo = correo,
                        Concepto = concepto,
                        Detalle = detalle,
                        Cantidad = cantidad,
                        ValorUnitario = unitario,
                        FacturacionIva0 = base0,
                        FacturacionIva15 = base15,
                        Iva15 = iva,
                        Total = total,
                        FormaPago = ddlFacturaFormaPago.SelectedValue,
                        Observacion = "Emitida y autorizada en Efact: " + resultado.NumeroComprobante
                    });
                    LimpiarNuevaFactura();
                    CargarFacturasProceso(ventaId);
                    MostrarMensaje("Factura emitida y autorizada correctamente por el SRI. N° Comprobante: " + resultado.NumeroComprobante, true);
                }
                else if (resultado != null && resultado.Estado == "PENDIENTE")
                {
                    FacturacionElectronicaFlujoService.RegistrarFactura(ventaId, UsuarioActual, new FacturaProcesoElectronico
                    {
                        IdFactura = facturaId,
                        NumFactura = resultado.NumeroComprobante,
                        FechaEmision = txtFacturaFecha.Text.Trim(),
                        ClienteFactura = razonSocial,
                        Ruc = ruc,
                        Direccion = direccion,
                        Telefono = telefono,
                        Correo = correo,
                        Concepto = concepto,
                        Detalle = detalle,
                        Cantidad = cantidad,
                        ValorUnitario = unitario,
                        FacturacionIva0 = base0,
                        FacturacionIva15 = base15,
                        Iva15 = iva,
                        Total = total,
                        FormaPago = ddlFacturaFormaPago.SelectedValue,
                        Observacion = "En proceso de autorización SRI: " + (resultado.NumeroComprobante ?? string.Empty)
                    });
                    LimpiarNuevaFactura();
                    CargarFacturasProceso(ventaId);
                    string numMsg = !string.IsNullOrWhiteSpace(resultado.NumeroComprobante)
                        ? (" N° Comprobante: " + resultado.NumeroComprobante + ".") : "";
                    MostrarMensaje("La factura fue recibida por Efact y está pendiente de autorización por el SRI." + numMsg + " No vuelva a emitirla.", false);
                }
                else if (resultado != null && resultado.Estado == "RESULTADO_DESCONOCIDO")
                {
                    lblFacturaMensaje.Text = "La solicitud no obtuvo respuesta a tiempo y está en verificación. No vuelva a emitir el comprobante mientras no se confirme el resultado. ID de seguimiento: " + HttpUtility.HtmlEncode(requestId);
                    lblFacturaMensaje.CssClass = "fe-invoice-msg--warning";
                    lblFacturaMensaje.Visible = true;
                    hfFacturaModalAbierto.Value = "1";
                    btnEmitirEfact.Enabled = false;
                    btnEmitirEfact.ToolTip = "Solicitud en verificación. No vuelva a emitir.";
                    MostrarMensaje("Atención: La emisión está en verificación externa (ID: " + requestId + "). No vuelva a emitir hasta verificar en Efact.", false);
                }
                else if (resultado != null && resultado.Estado == "RECHAZADA")
                {
                    string msg = !string.IsNullOrWhiteSpace(resultado.Mensaje)
                        ? resultado.Mensaje
                        : "La solicitud fue rechazada por Efact o el SRI.";
                    lblFacturaMensaje.Text = "Rechazo de emisión: " + HttpUtility.HtmlEncode(msg) + ". Verifique los datos del cliente y los importes.";
                    lblFacturaMensaje.CssClass = "fe-invoice-error";
                    lblFacturaMensaje.Visible = true;
                    hfFacturaModalAbierto.Value = "1";
                    btnEmitirEfact.Enabled = Convert.ToBoolean(ViewState["EfactSaldoValido"] ?? false);
                }
                else
                {
                    string msg = resultado != null && !string.IsNullOrWhiteSpace(resultado.Mensaje)
                        ? resultado.Mensaje
                        : "No se pudo emitir la factura a Efact.";
                    lblFacturaMensaje.Text = HttpUtility.HtmlEncode(msg);
                    lblFacturaMensaje.CssClass = "fe-invoice-error";
                    lblFacturaMensaje.Visible = true;
                    hfFacturaModalAbierto.Value = "1";
                    btnEmitirEfact.Enabled = Convert.ToBoolean(ViewState["EfactSaldoValido"] ?? false);
                }
            }
            catch (InvalidOperationException ex)
            {
                MostrarErrorFactura(ex.Message);
            }
            catch (Exception ex)
            {
                MostrarErrorFactura("Error al procesar emisión Efact: " + ex.Message);
            }
        }

        private void MostrarErrorFactura(string mensaje)
        {
            lblFacturaMensaje.Text = HttpUtility.HtmlEncode(mensaje);
            lblFacturaMensaje.CssClass = "fe-invoice-error";
            lblFacturaMensaje.Visible = true;
            hfFacturaModalAbierto.Value = "1";
        }

        protected string FormatearNumeroComprobante(object valor)
        {
            string num = valor != null ? valor.ToString().Trim() : string.Empty;
            if (string.IsNullOrWhiteSpace(num))
                return "<span style=\"color:#64748b;font-style:italic;\">Sin número asignado</span>";
            return HttpUtility.HtmlEncode(num);
        }

        protected string ObtenerClaseEstadoFactura(object dataItem)
        {
            var factura = dataItem as FacturaProcesoElectronico;
            string texto, clase;
            FacturacionElectronicaFlujoService.DeterminarEstadoPresentacion(factura, out texto, out clase);
            return clase;
        }

        protected string ObtenerTextoEstadoFactura(object dataItem)
        {
            var factura = dataItem as FacturaProcesoElectronico;
            string texto, clase;
            FacturacionElectronicaFlujoService.DeterminarEstadoPresentacion(factura, out texto, out clase);
            return texto;
        }

        protected string ObtenerDetalleEstadoFactura(object dataItem)
        {
            var factura = dataItem as FacturaProcesoElectronico;
            if (factura == null) return string.Empty;

            string motivo = !string.IsNullOrWhiteSpace(factura.MensajeOperacion)
                ? factura.MensajeOperacion.Trim()
                : (!string.IsNullOrWhiteSpace(factura.Observacion) ? factura.Observacion.Trim() : string.Empty);

            if (string.IsNullOrWhiteSpace(motivo)) return string.Empty;

            if (motivo.StartsWith("Emitida y autorizada", StringComparison.OrdinalIgnoreCase))
                return string.Empty;

            string encoded = HttpUtility.HtmlEncode(motivo);
            string corto = motivo.Length > 36 ? HttpUtility.HtmlEncode(motivo.Substring(0, 33)) + "…" : encoded;
            return string.Format(CultureInfo.InvariantCulture,
                "<div class=\"fe-invoice-status-detail\" title=\"{0}\">{1}</div>", encoded, corto);
        }

        protected bool TieneCodFactura(object dataItem)
        {
            var f = dataItem as FacturaProcesoElectronico;
            return f != null && f.CodFactura.HasValue && f.CodFactura.Value > 0;
        }

        protected string ObtenerAlertaEstadoFactura(object dataItem)
        {
            var factura = dataItem as FacturaProcesoElectronico;
            if (factura == null) return string.Empty;

            if (factura.FacturaAutorizada == true
                || string.Equals(factura.EstadoSRI, "AUTORIZADO", StringComparison.OrdinalIgnoreCase))
                return string.Empty;

            if (string.Equals(factura.EstadoSRI, "RECHAZADO", StringComparison.OrdinalIgnoreCase)
                || string.Equals(factura.EstadoSRI, "DEVUELTO", StringComparison.OrdinalIgnoreCase)
                || string.Equals(factura.EstadoEfact, "RECHAZADA", StringComparison.OrdinalIgnoreCase)
                || string.Equals(factura.EstadoEfact, "RESULTADO_DESCONOCIDO", StringComparison.OrdinalIgnoreCase))
            {
                return "<div class=\"fe-invoice-alert-revisar\" title=\"Comprobante no confirmado o con observaciones por el SRI. Revise los detalles en su cuenta de Efact.\"><span class=\"fe-alert-icon\">&#9888;</span> Revisar en cuenta de Efact</div>";
            }

            return string.Empty;
        }

        private void ActualizarIndicadorSaldoModal(int ventaId)
        {
            lblSaldoDocumentalModal.Visible = EfactApiFabrica.IntegracionHabilitada;
            if (!EfactApiFabrica.IntegracionHabilitada) return;
            try
            {
                int clienteId = 0;
                using (var conexion = new SqlConnection(cadenaConexion))
                using (var comando = new SqlCommand("SELECT idCliente FROM GTCLIENTESSERVICIOS WHERE sec = @VentaId", conexion))
                {
                    comando.Parameters.Add("@VentaId", SqlDbType.Int).Value = ventaId;
                    conexion.Open();
                    object res = comando.ExecuteScalar();
                    if (res != null && res != DBNull.Value) clienteId = Convert.ToInt32(res, CultureInfo.InvariantCulture);
                }

                if (clienteId <= 0)
                {
                    lblSaldoDocumentalModal.Text = "Saldo disponible: No disponible (Cliente no identificado)";
                    AplicarEstadoSaldoModal(false, "No se puede emitir: cliente no identificado.");
                    lblSaldoDocumentalModal.CssClass = "fe-invoice-saldo-badge fe-invoice-saldo-badge--warning";
                    return;
                }

                string ambiente = ConfigurationManager.AppSettings["EfactAmbiente"] ?? "PRODUCCION";
                var repoVinculo = new EfactVinculoRepositorio(cadenaConexion, UsuarioActual);
                var vinculo = repoVinculo.Consultar(clienteId, "Efact", ambiente);
                if (vinculo == null || !vinculo.IdUsuario.HasValue || vinculo.IdUsuario.Value <= 0)
                {
                    lblSaldoDocumentalModal.Text = "Saldo disponible: No vinculado a Efact";
                    AplicarEstadoSaldoModal(false, "No se puede emitir: el cliente no está vinculado a Efact.");
                    lblSaldoDocumentalModal.CssClass = "fe-invoice-saldo-badge fe-invoice-saldo-badge--warning";
                    return;
                }

                var transporte = EfactApiFabrica.CrearOperativo(HttpContext.Current);
                var repoOperacion = new EfactOperacionRepositorio(cadenaConexion);
                var coordinador = new EfactOperacionCoordinador(repoOperacion);
                var servicioDocs = new EfactDocumentosService(transporte, coordinador);
                var saldoRes = servicioDocs.ConsultarSaldoAsync(vinculo.IdUsuario.Value).GetAwaiter().GetResult();

                if (saldoRes != null && saldoRes.ConsultaCorrecta && saldoRes.SaldoDocumentos.HasValue)
                {
                    long saldo = saldoRes.SaldoDocumentos.Value;
                    if (saldo <= 0)
                    {
                        lblSaldoDocumentalModal.Text = "Saldo disponible: 0 docs (Sin saldo disponible)";
                        AplicarEstadoSaldoModal(false, "El cliente no dispone de documentos electrónicos en Efact (saldo: 0). Adquiera un paquete de facturación.");
                        lblSaldoDocumentalModal.CssClass = "fe-invoice-saldo-badge fe-invoice-saldo-badge--danger";
                    }
                    else
                    {
                        lblSaldoDocumentalModal.Text = "Saldo disponible: " + saldo.ToString(CultureInfo.InvariantCulture) + " docs";
                        AplicarEstadoSaldoModal(true, string.Empty);
                        lblSaldoDocumentalModal.CssClass = "fe-invoice-saldo-badge";
                    }
                }
                else
                {
                    string errDetalle = saldoRes != null && saldoRes.HttpStatus == 401 ? "Error de autenticación" : "No disponible";
                    lblSaldoDocumentalModal.Text = "Saldo disponible: " + errDetalle;
                    AplicarEstadoSaldoModal(false, "No se pudo verificar el saldo documental en Efact. Emisión bloqueada hasta confirmar el saldo.");
                    lblSaldoDocumentalModal.CssClass = "fe-invoice-saldo-badge fe-invoice-saldo-badge--warning";
                }
            }
            catch (Exception)
            {
                lblSaldoDocumentalModal.Text = "Saldo disponible: No disponible (Error de comunicación)";
                AplicarEstadoSaldoModal(false, "No se pudo consultar el saldo en Efact por error de comunicación.");
                lblSaldoDocumentalModal.CssClass = "fe-invoice-saldo-badge fe-invoice-saldo-badge--warning";
            }
        }

        private void AplicarEstadoSaldoModal(bool valido, string motivo)
        {
            ViewState["EfactSaldoValido"] = valido;
            ViewState["EfactSaldoMotivo"] = motivo ?? string.Empty;
            if (hfSaldoDocumentalValido != null)
                hfSaldoDocumentalValido.Value = valido ? "1" : "0";
            if (hfSaldoDocumentalMensaje != null)
                hfSaldoDocumentalMensaje.Value = motivo ?? string.Empty;

            bool soloLectura = Convert.ToBoolean(ViewState["FacturaSoloLectura"]);
            bool saldoValido = Convert.ToBoolean(ViewState["EfactSaldoValido"] ?? false);
            string motivoSaldo = Convert.ToString(ViewState["EfactSaldoMotivo"] ?? string.Empty);
            if (!soloLectura && btnEmitirEfact != null)
            {
                if (!valido)
                {
                    btnEmitirEfact.Enabled = false;
                    btnEmitirEfact.ToolTip = motivo;
                }
            }
        }

        private void ActualizarEstadoEmisionOrden(int ventaId, List<FacturaProcesoElectronico> facturas)
        {
            // El botón de registro manual fue retirado de esta vista; la información proviene de Comercial.
        }

        private void ConfigurarModalSegunEstado(FacturaProcesoElectronico factura)
        {
            bool soloLectura = Convert.ToBoolean(ViewState["FacturaSoloLectura"]);
            bool saldoValido = Convert.ToBoolean(ViewState["EfactSaldoValido"] ?? false);
            string motivoSaldo = Convert.ToString(ViewState["EfactSaldoMotivo"] ?? string.Empty);
            bool esEdicion = factura != null && factura.IdFactura > 0;
            if (!esEdicion)
            {
                btnEmitirEfact.Visible = EfactApiFabrica.IntegracionHabilitada && !soloLectura;
                btnEmitirEfact.Enabled = !soloLectura && saldoValido;
                btnEmitirEfact.Text = "Emitir a Efact";
                btnEmitirEfact.ToolTip = !saldoValido ? motivoSaldo : string.Empty;
                btnAgregarFactura.Visible = !soloLectura;
                EstablecerCamposFacturaSoloLectura(false);
                return;
            }

            bool autorizada = factura.FacturaAutorizada == true
                || string.Equals(factura.EstadoEfact, "CONFIRMADA", StringComparison.OrdinalIgnoreCase)
                || string.Equals(factura.EstadoSRI, "AUTORIZADO", StringComparison.OrdinalIgnoreCase);

            bool enTramite = string.Equals(factura.EstadoEfact, "PENDIENTE", StringComparison.OrdinalIgnoreCase)
                || string.Equals(factura.EstadoEfact, "RESULTADO_DESCONOCIDO", StringComparison.OrdinalIgnoreCase);

            btnEmitirEfact.Visible = false;
            btnEmitirEfact.Enabled = false;
            btnEmitirEfact.Text = "Emitir a Efact";
            btnEmitirEfact.ToolTip = string.Empty;

            if (autorizada)
            {
                btnAgregarFactura.Visible = false;
                lblFacturaMensaje.Text = "Factura autorizada por el SRI. N° Comprobante: " + (factura.NumFactura ?? "Asignado");
                lblFacturaMensaje.CssClass = "fe-invoice-msg--info";
                lblFacturaMensaje.Visible = true;
                EstablecerCamposFacturaSoloLectura(true);
            }
            else if (enTramite)
            {
                btnAgregarFactura.Visible = false;
                lblFacturaMensaje.Text = "La operación está en proceso o verificación previa en Efact. No vuelva a emitir.";
                lblFacturaMensaje.CssClass = "fe-invoice-msg--warning";
                lblFacturaMensaje.Visible = true;
                EstablecerCamposFacturaSoloLectura(true);
            }
            else
            {
                btnAgregarFactura.Visible = !soloLectura;
                EstablecerCamposFacturaSoloLectura(soloLectura);
            }
        }

        private void EstablecerCamposFacturaSoloLectura(bool soloLectura)
        {
            txtFacturaFecha.ReadOnly = soloLectura;
            txtFacturaRuc.ReadOnly = soloLectura;
            txtFacturaClienteFactura.ReadOnly = soloLectura;
            txtFacturaDireccion.ReadOnly = soloLectura;
            txtFacturaTelefono.ReadOnly = soloLectura;
            txtFacturaCorreo.ReadOnly = soloLectura;
            txtFacturaConcepto.ReadOnly = soloLectura;
            txtFacturaDetalle.ReadOnly = soloLectura;
            txtFacturaCantidad.ReadOnly = soloLectura;
            txtFacturaUnitario.ReadOnly = soloLectura;
            txtFacturaIva0.ReadOnly = soloLectura;
            txtFacturaIva15.ReadOnly = soloLectura;
            txtFacturaIva.ReadOnly = soloLectura;
            txtFacturaTotal.ReadOnly = soloLectura;
            ddlFacturaFormaPago.Enabled = !soloLectura;
        }

        private void CargarFacturaEnModal(FacturaProcesoElectronico factura)
        {
            if (factura == null) return;
            hfFacturaId.Value = factura.IdFactura.ToString(CultureInfo.InvariantCulture);
            txtFacturaAsesor.Text = factura.Asesor ?? string.Empty;
            txtFacturaFecha.Text = factura.FechaEmision ?? string.Empty;
            txtFacturaSistema.Text = factura.SistemaFacturacion ?? string.Empty;
            txtFacturaClienteNumeros.Text = factura.ClienteNumeros ?? string.Empty;
            txtFacturaClienteFactura.Text = factura.ClienteFactura ?? string.Empty;
            txtFacturaRuc.Text = factura.Ruc ?? string.Empty;
            txtFacturaDireccion.Text = factura.Direccion ?? string.Empty;
            txtFacturaTelefono.Text = factura.Telefono ?? string.Empty;
            txtFacturaCorreo.Text = factura.Correo ?? string.Empty;
            txtFacturaConcepto.Text = factura.Concepto ?? string.Empty;
            txtFacturaDetalle.Text = factura.Detalle ?? string.Empty;
            txtFacturaCantidad.Text = factura.Cantidad.ToString("0.####", CultureInfo.InvariantCulture);
            txtFacturaUnitario.Text = factura.ValorUnitario.ToString("0.####", CultureInfo.InvariantCulture);
            txtFacturaIva0.Text = factura.FacturacionIva0.ToString("0.00", CultureInfo.InvariantCulture);
            txtFacturaIva15.Text = factura.FacturacionIva15.ToString("0.00", CultureInfo.InvariantCulture);
            txtFacturaIva.Text = factura.Iva15.ToString("0.00", CultureInfo.InvariantCulture);
            txtFacturaTotal.Text = factura.Total.ToString("0.00", CultureInfo.InvariantCulture);
            CargarFormasPagoEfact();
            if (!string.IsNullOrEmpty(factura.FormaPago) && ddlFacturaFormaPago.Items.FindByValue(factura.FormaPago) != null)
                ddlFacturaFormaPago.SelectedValue = factura.FormaPago;
            else
                ddlFacturaFormaPago.ClearSelection();
            btnAgregarFactura.Text = "Guardar cambios";
            lblFacturaMensaje.Visible = false;
            ConfigurarModalSegunEstado(factura);
            hfFacturaModalAbierto.Value = "1";
        }

        protected void gvFacturasProceso_RowCommand(object sender, GridViewCommandEventArgs e)
        {
            if (e.CommandName == "ConsultarEstado")
            {
                int ventaIdConsulta, facturaIdConsulta;
                if (int.TryParse(hfVentaId.Value, out ventaIdConsulta) && int.TryParse(Convert.ToString(e.CommandArgument), out facturaIdConsulta))
                {
                    ConsultarEstadoFacturaEfact(ventaIdConsulta, facturaIdConsulta);
                }
                return;
            }

            if (e.CommandName != "EditarFactura" && e.CommandName != "FinalizarFactura") return;
            int ventaId, facturaId;
            if (Convert.ToBoolean(ViewState["FacturaSoloLectura"]) || !int.TryParse(hfVentaId.Value, out ventaId)
                || !int.TryParse(Convert.ToString(e.CommandArgument), out facturaId)) return;
            try
            {
                if (e.CommandName == "FinalizarFactura")
                {
                    FacturacionElectronicaFlujoService.FinalizarFactura(ventaId, facturaId, UsuarioActual);
                    CargarFacturasProceso(ventaId);
                    MostrarMensaje("Registro marcado como finalizado.", true);
                    return;
                }
                FacturaProcesoElectronico factura = FacturacionElectronicaFlujoService.ObtenerFacturas(ventaId)
                    .FirstOrDefault(a => a.IdFactura == facturaId);
                if (factura == null) throw new InvalidOperationException("No se encontró el registro en esta orden.");
                ActualizarIndicadorSaldoModal(ventaId);
                CargarFacturaEnModal(factura);
            }
            catch (InvalidOperationException ex) { MostrarMensaje(ex.Message, false); }
            catch (Exception) { MostrarMensaje("No se pudo cargar o finalizar el registro de facturación.", false); }
        }

        private void ConsultarEstadoFacturaEfact(int ventaId, int facturaId)
        {
            if (!EfactApiFabrica.IntegracionHabilitada) return;
            try
            {
                var factura = FacturacionElectronicaFlujoService.ObtenerFacturas(ventaId)
                    .FirstOrDefault(f => f.IdFactura == facturaId);
                if (factura == null)
                {
                    MostrarMensaje("No se encontró la factura seleccionada.", false);
                    return;
                }

                if (!factura.CodFactura.HasValue || factura.CodFactura.Value <= 0)
                {
                    MostrarMensaje("La factura no tiene un identificador Efact (codFactura) asociado para consultar.", false);
                    return;
                }

                var transporte = EfactApiFabrica.CrearOperativo(HttpContext.Current);
                var servicioDocs = new EfactDocumentosService(transporte);
                var estadoRespuesta = servicioDocs.ConsultarEstadoFacturaAsync(factura.CodFactura.Value).GetAwaiter().GetResult();

                if (estadoRespuesta == null)
                {
                    MostrarMensaje("No se recibió respuesta del servicio Efact.", false);
                    return;
                }

                if (estadoRespuesta.Estado == "ERROR_CONEXION" || estadoRespuesta.Estado == "ERROR" || estadoRespuesta.Estado == "DESACTIVADO")
                {
                    MostrarMensaje("Atención al consultar Efact: " + estadoRespuesta.Mensaje + " La información local se mantiene intacta.", false);
                    return;
                }

                FacturacionElectronicaFlujoService.ActualizarEstadoFacturaEfact(ventaId, facturaId, estadoRespuesta, UsuarioActual);
                CargarFacturasProceso(ventaId);

                if (estadoRespuesta.Autorizada == true || string.Equals(estadoRespuesta.EstadoSri, "AUTORIZADO", StringComparison.OrdinalIgnoreCase))
                {
                    string autMsg = !string.IsNullOrWhiteSpace(estadoRespuesta.NumeroAutorizacion)
                        ? " N° Autorización: " + estadoRespuesta.NumeroAutorizacion
                        : "";
                    MostrarMensaje("Factura autorizada por el SRI." + autMsg, true);
                }
                else if (string.Equals(estadoRespuesta.EstadoSri, "RECHAZADO", StringComparison.OrdinalIgnoreCase) || string.Equals(estadoRespuesta.EstadoSri, "DEVUELTO", StringComparison.OrdinalIgnoreCase))
                {
                    string rechazoMsg = !string.IsNullOrWhiteSpace(estadoRespuesta.Mensaje) ? estadoRespuesta.Mensaje : "Revisar en cuenta de Efact";
                    MostrarMensaje("Factura no autorizada por el SRI (" + (estadoRespuesta.EstadoSri ?? "RECHAZADA") + "): " + rechazoMsg + ". Revise en su cuenta de Efact.", false);
                }
                else
                {
                    string sriMsg = !string.IsNullOrWhiteSpace(estadoRespuesta.EstadoSri)
                        ? "Estado SRI: " + estadoRespuesta.EstadoSri
                        : "En proceso de autorización";
                    MostrarMensaje("Estado de factura consultado en Efact: " + sriMsg + ".", false);
                }
            }
            catch (Exception ex)
            {
                MostrarMensaje("No se pudo consultar el estado en Efact: " + ex.Message + ". Los datos guardados se conservan.", false);
            }
        }

        protected void btnEditarServicio_Click(object sender, EventArgs e)
        {
            if (Convert.ToBoolean(ViewState["FacturaSoloLectura"]) && seccionFacturas.Visible) return;
            if (seccionFacturas.Visible)
            {
                int facturaId;
                if (!int.TryParse(hfFacturaId.Value, out facturaId) || facturaId <= 0)
                {
                    MostrarMensaje("Seleccione una factura para editar su información.", false);
                    return;
                }
                gvFacturasProceso_RowCommand(sender, new GridViewCommandEventArgs(sender,
                    new CommandEventArgs("EditarFactura", facturaId)));
                return;
            }
            txtFechaFinalizacion.ReadOnly = false;
            txtFechaVencimiento.ReadOnly = false;
            txtFechaFinalizacion.Focus();
        }

        private void LimpiarNuevaFactura()
        {
            hfFacturaModalAbierto.Value = "0";
            lblFacturaMensaje.Visible = false;
            hfFacturaId.Value = string.Empty;
            txtFacturaFecha.Text = hfFechaVentaOriginal.Value;
            txtFacturaClienteFactura.Text = string.Empty;
            txtFacturaDireccion.Text = string.Empty;
            txtFacturaTelefono.Text = string.Empty;
            txtFacturaCorreo.Text = string.Empty;
            txtFacturaConcepto.Text = string.Empty;
            txtFacturaDetalle.Text = string.Empty;
            txtFacturaCantidad.Text = string.Empty;
            txtFacturaUnitario.Text = string.Empty;
            txtFacturaIva0.Text = string.Empty;
            txtFacturaIva15.Text = string.Empty;
            txtFacturaIva.Text = string.Empty;
            txtFacturaTotal.Text = string.Empty;
            btnAgregarFactura.Text = "Guardar factura";
            EstablecerCamposFacturaSoloLectura(false);
            CargarFormasPagoEfact();
            if (ddlFacturaFormaPago != null) ddlFacturaFormaPago.ClearSelection();
        }

        protected void gvFacturasProceso_RowDataBound(object sender, GridViewRowEventArgs e)
        {
            if (e.Row.RowType != DataControlRowType.DataRow || Convert.ToBoolean(ViewState["FacturaSoloLectura"])) return;
            var factura = (FacturaProcesoElectronico)e.Row.DataItem;
            e.Row.CssClass = "fe-invoice-selectable";
            e.Row.Attributes["data-factura-registro"] = Newtonsoft.Json.JsonConvert.SerializeObject(factura);
            e.Row.Attributes["tabindex"] = "0";
            e.Row.Attributes["aria-selected"] = "false";
            e.Row.Attributes["aria-label"] = "Seleccionar factura de " + factura.ClienteFactura;
        }

        private void CargarFacturasProceso(int ventaId)
        {
            List<FacturaProcesoElectronico> facturas = FacturacionElectronicaFlujoService.ObtenerFacturas(ventaId);
            gvFacturasProceso.DataSource = facturas;
            gvFacturasProceso.DataBind();
            gvFacturasProceso.Visible = facturas.Count > 0;
            pnlFacturasVacio.Visible = facturas.Count == 0;
            btnEditarServicio.Attributes["disabled"] = "disabled";
            ActualizarEstadoEmisionOrden(ventaId, facturas);
            CargarInformacionFacturacionComercial(ventaId, facturas);
        }

        private void CargarResumenEconomicoVenta(int ventaId)
        {
            try
            {
                var resumen = VentasFlujoService.ObtenerResumenEconomico(ventaId);
                if (resumen == null)
                {
                    pnlResumenEconomicoVenta.Visible = false;
                    return;
                }
                Func<decimal, string> moneda = v => "$" + v.ToString("0.00", CultureInfo.InvariantCulture);
                lblEcoTotal.Text = moneda(resumen.TotalVenta);
                lblEcoAnticipo.Text = moneda(resumen.Anticipo);
                lblEcoPagado.Text = moneda(resumen.TotalPagado);
                lblEcoSaldo.Text = moneda(resumen.SaldoPendiente);
                lblEcoCondicion.Text = HttpUtility.HtmlEncode(resumen.CondicionPago ?? "No especificada");
                bool pagada = resumen.SaldoPendiente <= 0m
                    && (string.Equals(resumen.EstadoPago, "PAGADA", StringComparison.OrdinalIgnoreCase) || resumen.TotalVenta > 0m);
                lblEcoEstadoPago.Text = pagada ? "PAGADA" : "PENDIENTE DE COBRO";
                lblEcoEstadoPago.CssClass = pagada ? "fe-badge fe-badge--success" : "fe-badge fe-badge--warning";
                pnlResumenEconomicoVenta.Visible = true;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.TraceError("FacturacionElectronica CargarResumenEconomicoVenta({0}): {1}", ventaId, ex);
                pnlResumenEconomicoVenta.Visible = false;
            }
        }

        internal sealed class FacturaComercialCardVm
        {
            public int IdFactura { get; set; }
            public string NumeroComprobanteVisible { get; set; }
            public string EstadoTexto { get; set; }
            public string EstadoClase { get; set; }
            public bool EsEmitida { get; set; }
            public bool ExpandidaPorDefecto { get; set; }
            public string ClienteNumeros { get; set; }
            public string ClienteFactura { get; set; }
            public string Ruc { get; set; }
            public string Telefono { get; set; }
            public string Direccion { get; set; }
            public string Correo { get; set; }
            public string Asesor { get; set; }
            public string SistemaFacturacion { get; set; }
            public string FechaEmision { get; set; }
            public string FormaPagoDescripcion { get; set; }
            public string Concepto { get; set; }
            public string Detalle { get; set; }
            public string CantidadFormateada { get; set; }
            public string PrecioUnitarioFormateado { get; set; }
            public string ImporteFormateado { get; set; }
            public string Base0Formateada { get; set; }
            public string Base15Formateada { get; set; }
            public string Iva15Formateado { get; set; }
            public string TotalFormateado { get; set; }
            public decimal TotalValor { get; set; }
        }

        internal static List<FacturaComercialCardVm> ConstruirTarjetasFacturacionComercial(List<FacturaProcesoElectronico> lista)
        {
            var tarjetas = new List<FacturaComercialCardVm>();
            if (lista == null) return tarjetas;

            Func<string, string> texto = s => string.IsNullOrWhiteSpace(s) ? "—" : s.Trim();
            Func<decimal, string> moneda = v => "$" + v.ToString("#,##0.00", CultureInfo.InvariantCulture);

            for (int i = 0; i < lista.Count; i++)
            {
                FacturaProcesoElectronico f = lista[i];
                string estadoTexto, estadoClase;
                FacturacionElectronicaFlujoService.DeterminarEstadoPresentacion(f, out estadoTexto, out estadoClase);

                bool emitida = f.FacturaAutorizada == true
                    || string.Equals(f.EstadoEfact, "CONFIRMADA", StringComparison.OrdinalIgnoreCase)
                    || string.Equals(f.EstadoSRI, "AUTORIZADO", StringComparison.OrdinalIgnoreCase)
                    || f.Finalizada;

                decimal importeLinea = decimal.Round(f.Cantidad * f.ValorUnitario, 2, MidpointRounding.AwayFromZero);

                tarjetas.Add(new FacturaComercialCardVm
                {
                    IdFactura = f.IdFactura,
                    NumeroComprobanteVisible = string.IsNullOrWhiteSpace(f.NumFactura) ? "Sin número asignado" : f.NumFactura.Trim(),
                    EstadoTexto = estadoTexto,
                    EstadoClase = estadoClase,
                    EsEmitida = emitida,
                    ExpandidaPorDefecto = i == 0,
                    ClienteNumeros = texto(f.ClienteNumeros),
                    ClienteFactura = texto(f.ClienteFactura),
                    Ruc = texto(f.Ruc),
                    Telefono = texto(f.Telefono),
                    Direccion = texto(f.Direccion),
                    Correo = texto(f.Correo),
                    Asesor = texto(f.Asesor),
                    SistemaFacturacion = texto(f.SistemaFacturacion),
                    FechaEmision = texto(f.FechaEmision),
                    FormaPagoDescripcion = string.IsNullOrWhiteSpace(f.FormaPagoDescripcion) || f.FormaPagoDescripcion == "—"
                        ? "Sin especificar" : f.FormaPagoDescripcion,
                    Concepto = texto(f.Concepto),
                    Detalle = texto(f.Detalle),
                    CantidadFormateada = f.Cantidad.ToString("0.####", CultureInfo.InvariantCulture),
                    PrecioUnitarioFormateado = "$" + f.ValorUnitario.ToString("#,##0.00##", CultureInfo.InvariantCulture),
                    ImporteFormateado = moneda(importeLinea),
                    Base0Formateada = moneda(f.FacturacionIva0),
                    Base15Formateada = moneda(f.FacturacionIva15),
                    Iva15Formateado = moneda(f.Iva15),
                    TotalFormateado = moneda(f.Total),
                    TotalValor = f.Total
                });
            }

            return tarjetas;
        }

        private void CargarInformacionFacturacionComercial(int ventaId, List<FacturaProcesoElectronico> facturas = null)
        {
            try
            {
                List<FacturaProcesoElectronico> lista = facturas ?? FacturacionElectronicaFlujoService.ObtenerFacturas(ventaId);
                if (lista == null || lista.Count == 0)
                {
                    pnlFacturacionResumenInline.Visible = false;
                    pnlFacturacionComercialVacia.Visible = true;
                    pnlFacturacionComercialDatos.Visible = false;
                    rptFacturasComercial.DataSource = null;
                    rptFacturasComercial.DataBind();
                    return;
                }

                List<FacturaComercialCardVm> tarjetas = ConstruirTarjetasFacturacionComercial(lista);
                decimal totalFacturado = tarjetas.Sum(t => t.TotalValor);

                lblFacKpiCantidad.Text = tarjetas.Count == 1 ? "1 factura" : tarjetas.Count.ToString(CultureInfo.InvariantCulture) + " facturas";
                lblFacKpiTotal.Text = "$" + totalFacturado.ToString("#,##0.00", CultureInfo.InvariantCulture);
                pnlFacturacionResumenInline.Visible = true;

                rptFacturasComercial.DataSource = tarjetas;
                rptFacturasComercial.DataBind();

                pnlFacturacionComercialVacia.Visible = false;
                pnlFacturacionComercialDatos.Visible = true;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.TraceError("FacturacionElectronica CargarInformacionFacturacionComercial({0}): {1}", ventaId, ex);
                pnlFacturacionResumenInline.Visible = false;
                pnlFacturacionComercialVacia.Visible = true;
                pnlFacturacionComercialDatos.Visible = false;
            }
        }

        private void OcultarGestion()
        {
            hfDevolucionAbierta.Value = "0";
            pnlGestion.Visible = false;
            pnlDevolucion.Visible = false;
            hfVentaId.Value = string.Empty;
            lblTituloPagina.Text = "Facturación electrónica";
            lnkAccesoProveedor.NavigateUrl = Clases.AccesosFacturacion.Url("Efact");
            lnkAccesoProveedor.Visible = !string.IsNullOrEmpty(lnkAccesoProveedor.NavigateUrl);
            lnkAccesoProveedor.Text = "Acceder a efact";
            datosAccesoEfact.Visible = false;
            hfTelefonoCliente.Value = string.Empty;
            hfCorreoCliente.Value = string.Empty;
            hfNombreCliente.Value = string.Empty;
            gvFacturasProceso.DataSource = null;
            gvFacturasProceso.DataBind();
            gvFacturasProceso.Visible = false;
            pnlFacturasVacio.Visible = true;
        }

        private void CargarContactoCliente(int ventaId, string evidencia)
        {
            ContactoProcesoElectronico contacto = FacturacionElectronicaFlujoService.ObtenerContacto(ventaId);
            hfTelefonoCliente.Value = contacto == null ? string.Empty
                : FacturacionElectronicaFlujoService.NormalizarTelefonoWhatsApp(contacto.Telefono);
            hfCorreoCliente.Value = contacto == null ? string.Empty : (contacto.Correo ?? string.Empty).Trim();
            hfNombreCliente.Value = contacto == null ? string.Empty : (contacto.Cliente ?? string.Empty).Trim();
            txtCorreoPara.Text = hfCorreoCliente.Value;
            txtCorreoAsunto.Text = ClienteCorreoService.AsuntoCliente(ventaId);
            lblCorreoAdjunto.Text = string.IsNullOrWhiteSpace(evidencia) ? "Evidencia pendiente de seleccionar" : evidencia;
            txtCorreoCC.Text = string.Empty;
            txtCorreoCCO.Text = string.Empty;
            chkCorreoAdjuntarEvidencia.Checked = !string.IsNullOrWhiteSpace(evidencia) || fuEvidencia.HasFile;
            ddlCorreoPie.SelectedValue = "AUTO";
            txtCorreoPieManual.Text = string.Empty;
        }

        private void ReabrirModalCorreo()
        {
            ScriptManager.RegisterStartupScript(this, GetType(), "abrirCorreo",
                "feMostrarErrorCorreo('" + HttpUtility.JavaScriptStringEncode(lblMensaje.Text) + "');", true);
        }

        private bool ObtenerImagenPieCorreo(bool automatico, out byte[] contenido, out string nombre, out string error)
        {
            contenido = null;
            nombre = null;
            error = string.Empty;
            if (automatico)
            {
                string ruta = Server.MapPath("~/imagenes/pie-correo-pruebas.png");
                if (!File.Exists(ruta))
                {
                    error = "La imagen del pie automático no está disponible.";
                    return false;
                }
                contenido = File.ReadAllBytes(ruta);
                nombre = "pie-correo-pruebas.png";
                return true;
            }

            if (!fuCorreoPieImagen.HasFile)
                return true;

            string extension = Path.GetExtension(fuCorreoPieImagen.FileName).ToLowerInvariant();
            int tamano = fuCorreoPieImagen.PostedFile.ContentLength;
            if ((extension != ".png" && extension != ".jpg" && extension != ".jpeg")
                || tamano <= 0 || tamano > 2 * 1024 * 1024)
            {
                error = "La imagen del pie debe ser PNG o JPG y no superar 2 MB.";
                return false;
            }

            contenido = fuCorreoPieImagen.FileBytes;
            bool png = contenido.Length >= 8 && contenido[0] == 0x89 && contenido[1] == 0x50
                && contenido[2] == 0x4E && contenido[3] == 0x47 && contenido[4] == 0x0D
                && contenido[5] == 0x0A && contenido[6] == 0x1A && contenido[7] == 0x0A;
            bool jpg = contenido.Length >= 3 && contenido[0] == 0xFF && contenido[1] == 0xD8
                && contenido[2] == 0xFF;
            if (extension == ".png" ? !png : !jpg)
            {
                error = "El archivo seleccionado no corresponde a una imagen PNG o JPG válida.";
                return false;
            }

            nombre = Path.GetFileName(fuCorreoPieImagen.FileName);
            return true;
        }

        private static bool ValidarDestinatariosOpcionales(string valor, out string normalizado)
        {
            normalizado = string.Empty;
            if (string.IsNullOrWhiteSpace(valor))
                return true;

            List<string> correos = new List<string>();
            foreach (string elemento in valor.Split(new[] { ';', ',', '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries))
            {
                string correo = elemento.Trim();
                try
                {
                    var direccion = new System.Net.Mail.MailAddress(correo);
                    if (!string.Equals(direccion.Address, correo, StringComparison.OrdinalIgnoreCase))
                        return false;
                    correos.Add(direccion.Address);
                }
                catch (FormatException)
                {
                    return false;
                }
            }

            normalizado = string.Join(";", correos);
            return correos.Count > 0;
        }

        private bool ObtenerAdjuntoCorreo(int ventaId, out byte[] contenido, out string nombre, out string error)
        {
            contenido = null;
            nombre = null;
            error = string.Empty;
            if (fuEvidencia.HasFile)
            {
                string extension = Path.GetExtension(fuEvidencia.FileName);
                if (!ExtensionesEvidencia.Contains(extension) || fuEvidencia.PostedFile.ContentLength <= 0
                    || fuEvidencia.PostedFile.ContentLength > TamanoMaximoEvidencia)
                {
                    error = "La evidencia debe ser un PDF, JPG o PNG de máximo 8 MB.";
                    return false;
                }
                contenido = fuEvidencia.FileBytes;
                nombre = Path.GetFileName(fuEvidencia.FileName);
                return true;
            }

            EvidenciaProcesoElectronico evidencia = FacturacionElectronicaFlujoService.ObtenerEvidencia(ventaId);
            if (evidencia == null || string.IsNullOrWhiteSpace(evidencia.Ruta))
            {
                error = "Seleccione la evidencia de finalización antes de enviar el correo.";
                return false;
            }

            string raiz = Path.GetFullPath(Server.MapPath("~/App_Data/FacturacionElectronicaEvidencias"));
            string archivo = Path.GetFullPath(Server.MapPath(evidencia.Ruta));
            if (!archivo.StartsWith(raiz + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase) || !File.Exists(archivo))
            {
                error = "El archivo de evidencia no está disponible.";
                return false;
            }
            contenido = File.ReadAllBytes(archivo);
            nombre = Path.GetFileName(evidencia.Nombre);
            return true;
        }

        private void ConfigurarCredencialesProveedor(int clienteId, string proveedor, bool esFacturacion)
        {
            lnkAccesoProveedor.NavigateUrl = Clases.AccesosFacturacion.Url(proveedor);
            lnkAccesoProveedor.Text = "Acceder a " + (proveedor ?? "Efact").ToLowerInvariant();
            lnkAccesoProveedor.Visible = !string.IsNullOrEmpty(lnkAccesoProveedor.NavigateUrl);
            datosAccesoEfact.Visible = esFacturacion && clienteId > 0;
            if (esFacturacion && clienteId > 0) datosAccesoEfact.Cargar(clienteId, proveedor);
        }

        private void MostrarMensaje(string mensaje, bool exitoso)
        {
            pnlMensaje.CssClass = "fe-message " + (exitoso ? "fe-message--ok" : "fe-message--error");
            lblMensaje.Text = mensaje;
            pnlMensaje.Visible = true;
        }

        private void MostrarRespuestaRetorno(int ventaId)
        {
            RespuestaRetornoElectronico respuesta =
                FacturacionElectronicaFlujoService.ObtenerRespuestaRetorno(
                    ventaId, UsuarioActual, "FACTURACION ELECTRONICA");
            if (respuesta == null)
            {
                pnlRespuestaRetorno.Visible = false;
                hfRespuestaVentaId.Value = string.Empty;
                MostrarMensaje("No se encontró una respuesta de retorno disponible para esta orden.", false);
                return;
            }

            hfRespuestaVentaId.Value = respuesta.VentaId.ToString(CultureInfo.InvariantCulture);
            lblRespuestaProceso.Text = respuesta.Proceso;
            lblRespuestaCliente.Text = respuesta.Cliente;
            lblRespuestaUsuario.Text = respuesta.RespondidoPor;
            lblRespuestaFecha.Text = respuesta.Fecha.ToString("dd/MM/yyyy HH:mm", CultureInfo.InvariantCulture);
            lblRespuestaRetorno.Text = respuesta.Respuesta;
            pnlRespuestaRetorno.Visible = true;
        }

        private void CargarBandeja()
        {
            FacturacionElectronicaFlujoService.RestaurarRetornosEnGestion();
            CargarAvisoRetornos();
            CargarVentas();
        }

        private void CargarAvisoRetornos()
        {
            int cantidad = FacturacionElectronicaFlujoService.ContarRetornosPendientes(
                UsuarioActual, "FACTURACION ELECTRONICA");
            pnlRetornos.Visible = cantidad > 0;
            lblRetornos.Text = cantidad == 1
                ? "1 orden retornada requiere continuar la gestión en Facturación Electrónica."
                : cantidad + " órdenes retornadas requieren continuar la gestión en Facturación Electrónica.";
        }

        private void CargarComerciales()
        {
            ddlComercialDevolucion.DataTextField = "usu_nombre";
            ddlComercialDevolucion.DataValueField = "usu_secuencial";
            ddlComercialDevolucion.DataSource = Clases.AccesoAdministrador.UsuariosActivos(2, 3);
            ddlComercialDevolucion.DataBind();
            ddlComercialDevolucion.Items.Insert(0, new ListItem("Todos", "0"));
        }

        private void CargarVentas()
        {
            string consulta = @"
                SELECT V.sec,
                    ISNULL(NULLIF(LTRIM(RTRIM(V.proceso)), ''), CONVERT(varchar(20), V.sec)) AS Proceso,
                    ISNULL(C.nombreRazonSocial, '') AS Cliente,
                    ISNULL(C.numeroIdentificacion, '') AS Identificacion,
                    S.descripcion AS Servicio,
                    ISNULL(V.Observacion, '') AS ObservacionVenta,
                    COALESCE(NULLIF(LTRIM(RTRIM(V.Detalle)), ''), NULLIF(LTRIM(RTRIM(V.Especificaciones)), ''), '-') AS Detalle,
                    COALESCE(V.FechaVenta, V.fechaRegistro) AS FechaIngreso,
                    V.FechaEntrega,
                    COALESCE(NULLIF(UA.usu_nombre, ''), NULLIF(UE.usu_nombre, ''), 'Sin asignar') AS Responsable,
                    V.estadoProceso AS EstadoProceso,
                    ISNULL(V.asignacionUsuario, 0) AS AsignacionUsuario,
                    CASE WHEN G.IdGestion IS NULL THEN 0 ELSE 1 END AS TieneGestion,
                    CASE
                        WHEN V.estadoProceso = 1 THEN 'FINALIZADO'
                        WHEN V.estadoProceso = 7 THEN 'COMERCIAL'
                        WHEN V.estadoProceso IN (2,6) THEN 'ANÁLISIS'
                        WHEN V.estadoProceso = 11 THEN 'COBRANZA'
                        WHEN V.estadoProceso = 3 OR (V.estadoProceso = 10 AND ISNULL(V.asignacionUsuario, 0) > 0) THEN 'PENDIENTE'
                        ELSE 'EN GESTIÓN'
                    END AS EstadoFlujo,
                    ISNULL(V.total, 0) AS Total
                FROM GTCLIENTESSERVICIOS V
                INNER JOIN GTSERVICIOS S ON S.idServicio = V.idServicio
                INNER JOIN CLIENTES C ON C.codCliente = V.idCliente
                LEFT JOIN Usuario UA ON UA.usu_secuencial = V.asignacionUsuario
                LEFT JOIN Usuario UE ON UE.usu_secuencial = C.idEjecutivoCuenta
                LEFT JOIN dbo.FacturacionElectronicaGestion G ON G.VentaId = V.sec
                WHERE S.descripcion COLLATE Latin1_General_CI_AI IN ('FACTURACION ELECTRONICA', 'PAQUETE DE FACTURACION')
                  AND V.idServicio <> 62
                  AND UPPER(LTRIM(RTRIM(ISNULL(V.estado, '')))) NOT IN ('COTIZACION', 'ELIMINADO')
                  AND ISNULL(V.estadoEliminado, 'NO') <> 'SI'
                  AND V.estadoProceso IN (1, 2, 3, 6, 7, 10, 11)";

            using (SqlConnection conexion = new SqlConnection(cadenaConexion))
            using (SqlCommand comando = new SqlCommand())
            {
                comando.Connection = conexion;

                if (!string.IsNullOrWhiteSpace(txtBuscar.Text))
                {
                    consulta += @" AND (C.nombreRazonSocial LIKE @Busqueda
                                      OR C.numeroIdentificacion LIKE @Busqueda
                                      OR V.proceso LIKE @Busqueda
                                      OR CONVERT(varchar(20), V.sec) LIKE @Busqueda)";
                    comando.Parameters.Add("@Busqueda", SqlDbType.VarChar, 180).Value = "%" + txtBuscar.Text.Trim() + "%";
                }

                consulta += FacturacionElectronicaFlujoService.FiltroEstadoBandeja(ddlEstado.SelectedValue);

                if (Request.QueryString["devueltos"] == "1")
                    consulta += " AND V.estadoProceso IN (3,10)" + HistorialDevueltasService.FiltroVigente("V");

                DateTime fecha;
                if (DateTime.TryParse(txtFechaDesde.Text, out fecha))
                {
                    consulta += " AND COALESCE(V.FechaVenta, V.fechaRegistro) >= @FechaDesde";
                    comando.Parameters.Add("@FechaDesde", SqlDbType.Date).Value = fecha.Date;
                }
                if (DateTime.TryParse(txtFechaHasta.Text, out fecha))
                {
                    consulta += " AND COALESCE(V.FechaVenta, V.fechaRegistro) < DATEADD(day, 1, @FechaHasta)";
                    comando.Parameters.Add("@FechaHasta", SqlDbType.Date).Value = fecha.Date;
                }

                consulta += @"
                    ORDER BY V.sec DESC;";
                comando.CommandText = consulta;

                DataTable ventas = new DataTable();
                using (SqlDataAdapter adaptador = new SqlDataAdapter(comando))
                    adaptador.Fill(ventas);

                CargarSugerenciasBusqueda(ventas);
                gvVentas.DataSource = ventas;
                gvVentas.DataBind();
                pnlVacio.Visible = ventas.Rows.Count == 0;
                lblResultados.Text = ventas.Rows.Count == 1 ? "1 venta" : ventas.Rows.Count + " ventas";
            }
        }

        private static int LeerEntero(object valor)
        {
            return valor == null || valor == DBNull.Value ? 0 : Convert.ToInt32(valor, CultureInfo.InvariantCulture);
        }

    }
}
