using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.Globalization;
using System.IO;
using System.Web;
using System.Web.UI;
using System.Web.UI.WebControls;

namespace AspxMvc.GestionTributaria
{
    public partial class FirmaElectronica : Page
    {
        protected Button btnEditarServicio;
        protected Repeater rptRequisitosFirma;
        protected Label lblRequisitosFirma;
        protected Button btnGuardarRequisitosFirma;
        protected HistorialCliente historialCliente;
        protected System.Web.UI.HtmlControls.HtmlButton btnObservaciones;
        protected HiddenField hfDevolucionAbierta;
        protected Repeater rptObservacionesVenta;
        protected Label lblObservacionVentaMensaje, lblObservacionesVacias;
        protected Label lblClienteTitulo;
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

        private bool EsSolicitudAlertas
        {
            get { return string.Equals(Request.QueryString["alertas"], "1", StringComparison.OrdinalIgnoreCase); }
        }

        protected void Page_Load(object sender, EventArgs e)
        {
            if (Session["userName"] == null)
            {
                Response.Redirect("~/PaginasUsuarios/IngresoSistema.aspx");
                return;
            }

            txtBuscar.Attributes["list"] = "firmaSugerenciasBusqueda";
            historialCliente.RegistrarApertura(btnHistorialCorreos);
            chkCorreoAdjuntarEvidencia.InputAttributes["class"] = "radPreventDecorate";

            if (!IsPostBack)
            {
                CargarComerciales();
                if (EsSolicitudAlertas)
                    ddlEstado.SelectedValue = "ALERTAS";
                CargarBandeja();
                int ventaAlerta;
                if (int.TryParse(Request.QueryString["alerta"], out ventaAlerta) && ventaAlerta > 0)
                {
                    MostrarGestion(ventaAlerta, true);
                    if (pnlGestion.Visible)
                        lblGestionTitulo.Text = "Gestión de alerta de firma electrónica";
                }
                int seleccionada;
                if (int.TryParse(Request.QueryString["servicio"], out seleccionada) && seleccionada > 0)
                    MostrarGestion(seleccionada, false);
            }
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
            ddlEstado.SelectedValue = EsSolicitudAlertas ? "ALERTAS" : "ACTIVAS";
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
                if (ddlEstado.SelectedValue == "ALERTAS" && pnlGestion.Visible)
                    lblGestionTitulo.Text = "Gestión de alerta de firma electrónica";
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
            if (!DateTime.TryParseExact(txtFechaVencimientoConfirmacion.Text, "yyyy-MM-dd", CultureInfo.InvariantCulture,
                DateTimeStyles.None, out fechaVencimientoValor))
            {
                MostrarMensaje("Ingrese la fecha exacta de vencimiento de la firma electrónica.", false);
                ScriptManager.RegisterStartupScript(this, GetType(), "abrirVencimiento", "document.getElementById('feVencimientoModal').style.display='flex';", true);
                return;
            }
            DateTime? fechaVencimiento = fechaVencimientoValor.Date;
            txtFechaVencimiento.Text = fechaVencimientoValor.ToString("yyyy-MM-dd");

            if (string.IsNullOrWhiteSpace(txtReferenciaEfact.Text))
            {
                MostrarMensaje("No fue posible identificar el número del proceso.", false);
                return;
            }
            if (!fuEvidencia.HasFile)
            {
                MostrarMensaje("Adjunte un PDF, JPG o PNG que demuestre la finalización de la firma electrónica.", false);
                return;
            }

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

            string carpetaVirtual = "~/App_Data/FacturacionElectronicaEvidencias";
            string carpetaFisica = Server.MapPath(carpetaVirtual);
            Directory.CreateDirectory(carpetaFisica);
            string nombreOriginal = Path.GetFileName(fuEvidencia.FileName);
            string nombreSeguro = ventaId + "_" + Guid.NewGuid().ToString("N") + extension.ToLowerInvariant();
            string rutaFisica = Path.Combine(carpetaFisica, nombreSeguro);
            string rutaVirtual = carpetaVirtual + "/" + nombreSeguro;

            try
            {
                fuEvidencia.SaveAs(rutaFisica);
                string error;
                bool finalizada = FacturacionElectronicaFlujoService.FinalizarGestion(ventaId, UsuarioActual,
                    txtReferenciaEfact.Text, fechaFinalizacion, fechaVencimiento, "Gestión finalizada con evidencia.",
                    string.Empty, nombreOriginal, rutaVirtual, fuEvidencia.PostedFile.ContentType,
                    fuEvidencia.PostedFile.ContentLength, out error);
                if (!finalizada)
                {
                    if (File.Exists(rutaFisica))
                        File.Delete(rutaFisica);
                    MostrarMensaje(error, false);
                    return;
                }

                OcultarGestion();
                CargarBandeja();
                MostrarMensaje("La orden fue finalizada con evidencia y quedó registrada en el historial.", true);
            }
            catch (Exception ex)
            {
                if (File.Exists(rutaFisica))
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

        protected DatosAccesoEfact datosAccesoEfact;
        protected Panel pnlHerramientasOrden;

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
                   AND S.descripcion COLLATE Latin1_General_CI_AI = 'FIRMA ELECTRONICA'", conexion))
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

                Cliente360ActividadService.RegistrarVenta(ventaId, UsuarioActual,
                    adjunto == null ? "Correo de firma electrónica enviado al cliente" : "Evidencia de firma electrónica enviada por correo");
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
                ScriptManager.RegisterStartupScript(this, GetType(), "estadoFinalizar", "feAbrirVencimiento();", true);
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
            if (comando == "VerGestion")
                return ddlEstado.SelectedValue == "ALERTAS" ? "GESTIONAR ALERTA" : "VER CIERRE";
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

        private DataTable ObtenerDatosGestion(int ventaId)
        {
            DataTable datos = new DataTable();
            using (SqlConnection conexion = new SqlConnection(cadenaConexion))
            using (SqlCommand comando = new SqlCommand(@"
                SELECT V.sec, V.idCliente, V.Detalle, V.FechaVenta, V.FechaVencimientoServicio, ISNULL(NULLIF(LTRIM(RTRIM(V.proceso)), ''), CONVERT(varchar(20), V.sec)) AS Proceso,
                       C.nombreRazonSocial AS Cliente, S.descripcion AS Servicio, V.estadoProceso,
                       ISNULL(V.asignacionUsuario, 0) AS AsignacionUsuario,
                       G.ReferenciaEfact, G.FechaFinalizacion, G.FechaVencimiento, G.Resultado, G.Observacion,
                       G.EvidenciaNombre, G.EvidenciaRuta
                  FROM GTCLIENTESSERVICIOS V
                  INNER JOIN CLIENTES C ON C.codCliente = V.idCliente
                  INNER JOIN GTSERVICIOS S ON S.idServicio = V.idServicio
                  LEFT JOIN dbo.FacturacionElectronicaGestion G ON G.VentaId = V.sec
                 WHERE V.sec = @venta
                   AND S.descripcion COLLATE Latin1_General_CI_AI = 'FIRMA ELECTRONICA'", conexion))
            {
                comando.Parameters.Add("@venta", SqlDbType.Int).Value = ventaId;
                using (SqlDataAdapter adaptador = new SqlDataAdapter(comando))
                    adaptador.Fill(datos);
            }

            return datos;
        }

        private void MostrarGestion(int ventaId, bool soloLectura)
        {
            soloLectura = soloLectura || EsConsultaSupervisor;
            DataTable datos = ObtenerDatosGestion(ventaId);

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

            CargarRequisitosFirma(ventaId, soloLectura);

            hfVentaId.Value = ventaId.ToString(CultureInfo.InvariantCulture);
            datosAccesoEfact.Cargar(LeerEntero(fila["idCliente"]));
            lblClienteGestion.Text = HttpUtility.HtmlEncode(Convert.ToString(fila["Cliente"]));
            ((Controls.EfactIntegracionPanel)pnlGestion.FindControl("integracionEfact")).Preparar(LeerEntero(fila["idCliente"]), "FIRMA", ventaId);
            lblGestionTitulo.Text = soloLectura ? (estado == 1 ? "Cierre de la firma electrónica" : "Consultar firma electrónica") : "Gestionar firma electrónica";
            txtReferenciaEfact.Text = Convert.ToString(fila["Proceso"]);
            txtFechaFinalizacion.Text = fila["FechaFinalizacion"] == DBNull.Value
                ? DateTime.Today.ToString("yyyy-MM-dd") : Convert.ToDateTime(fila["FechaFinalizacion"]).ToString("yyyy-MM-dd");
            txtFechaVencimiento.Text = fila["FechaVencimiento"] == DBNull.Value
                ? (fila["FechaVencimientoServicio"] == DBNull.Value
                    ? VentaRevisionService.VencimientoPredeterminado(fila["FechaVenta"] == DBNull.Value ? DateTime.Today : Convert.ToDateTime(fila["FechaVenta"]),
                        Convert.ToString(fila["Servicio"]), Convert.ToString(fila["Detalle"])).ToString("yyyy-MM-dd")
                    : Convert.ToDateTime(fila["FechaVencimientoServicio"]).ToString("yyyy-MM-dd"))
                : Convert.ToDateTime(fila["FechaVencimiento"]).ToString("yyyy-MM-dd");
            txtFechaVencimientoConfirmacion.Text = txtFechaVencimiento.Text;
            string evidencia = Convert.ToString(fila["EvidenciaNombre"]);
            lblEvidenciaActual.Text = string.IsNullOrWhiteSpace(evidencia) ? string.Empty : "Archivo registrado: " + evidencia;
            btnDescargarEvidencia.Visible = !string.IsNullOrWhiteSpace(Convert.ToString(fila["EvidenciaRuta"]));

            txtReferenciaEfact.ReadOnly = true;
            txtFechaFinalizacion.ReadOnly = soloLectura;
            txtFechaVencimiento.ReadOnly = soloLectura;
            fuEvidencia.Enabled = !soloLectura;
            btnFinalizarGestion.Visible = !soloLectura;
            btnEditarServicio.Visible = !soloLectura;
            btnAbrirDevolucion.Visible = !soloLectura;
            btnVerRespuestaGestion.Visible = !soloLectura
                && FacturacionElectronicaFlujoService.ObtenerRespuestaRetorno(
                    ventaId, UsuarioActual, "FIRMA ELECTRONICA") != null;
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

        protected void btnEditarServicio_Click(object sender, EventArgs e)
        {
            txtFechaFinalizacion.ReadOnly = false;
            txtFechaVencimiento.ReadOnly = false;
            txtFechaFinalizacion.Focus();
        }

        private void CargarRequisitosFirma(int ventaId, bool soloLectura)
        {
            var requisitos = VentaRevisionService.RequisitosFirma(ventaId);
            rptRequisitosFirma.DataSource = requisitos;
            rptRequisitosFirma.DataBind();
            foreach (RepeaterItem item in rptRequisitosFirma.Items)
            {
                ((RadioButton)item.FindControl("rdgSI")).Enabled = !soloLectura;
                ((RadioButton)item.FindControl("rdgNA")).Enabled = !soloLectura;
            }
            btnGuardarRequisitosFirma.Visible = !soloLectura && requisitos.Count > 0;
            lblRequisitosFirma.Text = requisitos.Count == 0 ? "No hay requisitos configurados para este servicio."
                : soloLectura ? "Consulta de los requisitos registrados en la venta."
                : "Los mismos requisitos de la venta. Seleccione Sí o N/A y guarde los cambios.";
        }

        protected void RequisitoFirma_ItemDataBound(object sender, RepeaterItemEventArgs e)
        {
            var requisito = e.Item.DataItem as VentaRevisionService.RequisitoFirma;
            if (requisito == null) return;
            foreach (string control in new[] { "rdgSI", "rdgNA" })
            {
                var opcion = (RadioButton)e.Item.FindControl(control);
                opcion.InputAttributes["class"] = "radPreventDecorate";
                opcion.InputAttributes["aria-label"] = (control == "rdgSI" ? "Sí: " : "N/A: ") + requisito.Descripcion;
            }
        }

        protected void btnGuardarRequisitosFirma_Click(object sender, EventArgs e)
        {
            int ventaId;
            if (!int.TryParse(hfVentaId.Value, out ventaId) || ventaId <= 0) return;
            try
            {
                var requisitos = new Dictionary<int, bool>();
                foreach (RepeaterItem item in rptRequisitosFirma.Items)
                {
                    int id;
                    if (!int.TryParse(((HiddenField)item.FindControl("hfRequisitoId")).Value, out id)
                        || id <= 0 || requisitos.ContainsKey(id))
                        throw new InvalidOperationException("Los requisitos cambiaron. Abra nuevamente la orden antes de guardar.");
                    bool si = ((RadioButton)item.FindControl("rdgSI")).Checked;
                    bool na = ((RadioButton)item.FindControl("rdgNA")).Checked;
                    if (si == na) throw new InvalidOperationException("Seleccione una sola opción, Sí o N/A, para cada requisito.");
                    requisitos.Add(id, si);
                }
                VentaRevisionService.GuardarRequisitosFirma(ventaId, UsuarioActual, requisitos);
                CargarRequisitosFirma(ventaId, false);
                MostrarMensaje("Requisitos guardados. Los cambios también se reflejan en la venta.", true);
            }
            catch (InvalidOperationException ex) { MostrarMensaje(ex.Message, false); }
            catch (SqlException ex)
            {
                System.Diagnostics.Trace.TraceError("FirmaElectronica requisitos: {0}", ex);
                MostrarMensaje("No fue posible guardar los requisitos. Intente nuevamente.", false);
            }
        }

        private void OcultarGestion()
        {
            hfDevolucionAbierta.Value = "0";
            pnlGestion.Visible = false;
            pnlDevolucion.Visible = false;
            hfVentaId.Value = string.Empty;
            hfTelefonoCliente.Value = string.Empty;
            hfCorreoCliente.Value = string.Empty;
            hfNombreCliente.Value = string.Empty;
        }

        protected override void OnPreRender(EventArgs e)
        {
            pnlDevolucion.Style["display"] = hfDevolucionAbierta.Value == "1" ? "flex" : "none";
            pnlHerramientasOrden.Visible = pnlGestion.Visible;
            lblClienteTitulo.Text = pnlGestion.Visible ? lblClienteGestion.Text : string.Empty;
            lblClienteTitulo.Visible = !string.IsNullOrEmpty(lblClienteTitulo.Text);
            base.OnPreRender(e);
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
                    ventaId, UsuarioActual, "FIRMA ELECTRONICA");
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
                UsuarioActual, "FIRMA ELECTRONICA");
            pnlRetornos.Visible = cantidad > 0;
            lblRetornos.Text = cantidad == 1
                ? "1 orden retornada requiere continuar la gestión en Firma Electrónica."
                : cantidad + " órdenes retornadas requieren continuar la gestión en Firma Electrónica.";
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
                WHERE S.descripcion COLLATE Latin1_General_CI_AI = 'FIRMA ELECTRONICA'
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

                bool soloAlertas = ddlEstado.SelectedValue == "ALERTAS";
                if (soloAlertas)
                {
                    consulta += @"
                        AND V.estadoProceso = 1
                        AND G.Estado = 'FINALIZADA'
                        AND G.FechaAlerta IS NOT NULL
                        AND G.FechaVencimiento IS NOT NULL
                        AND G.FechaAlerta <= CONVERT(date, GETDATE())
                        AND G.IdGestion =
                        (
                            SELECT TOP (1) G2.IdGestion
                              FROM dbo.FacturacionElectronicaGestion G2
                              INNER JOIN GTCLIENTESSERVICIOS V2 ON V2.sec = G2.VentaId
                              INNER JOIN GTSERVICIOS S2 ON S2.idServicio = V2.idServicio
                             WHERE V2.idCliente = V.idCliente
                               AND S2.descripcion COLLATE Latin1_General_CI_AI = 'FIRMA ELECTRONICA'
                               AND G2.Estado = 'FINALIZADA'
                               AND V2.estadoProceso = 1
                               AND ISNULL(V2.estadoEliminado, 'NO') <> 'SI'
                               AND G2.FechaVencimiento IS NOT NULL
                               AND G2.FechaAlerta IS NOT NULL
                             ORDER BY G2.FechaFinalizacion DESC, G2.IdGestion DESC
                        )";
                }
                else
                {
                    consulta += FacturacionElectronicaFlujoService.FiltroEstadoBandeja(ddlEstado.SelectedValue);
                }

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

                if (soloAlertas)
                    consulta += " ORDER BY G.FechaVencimiento, G.IdGestion;";
                else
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
                lblResultados.Text = soloAlertas
                    ? (ventas.Rows.Count == 1 ? "1 alerta activa" : ventas.Rows.Count + " alertas activas")
                    : (ventas.Rows.Count == 1 ? "1 venta" : ventas.Rows.Count + " ventas");
            }
        }

        private static int LeerEntero(object valor)
        {
            return valor == null || valor == DBNull.Value ? 0 : Convert.ToInt32(valor, CultureInfo.InvariantCulture);
        }

    }
}
