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
            lista.Items[0].Attributes["disabled"] = "disabled";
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
                FacturacionElectronicaFlujoService.AgregarObservacion(LeerEntero(hfObservacionVentaId.Value),
                    UsuarioActual, txtObservacionVenta.Text);
                MostrarMensaje("Observación guardada correctamente.", true);
            }
            catch (InvalidOperationException ex) { MostrarMensaje(ex.Message, false); }
            CargarVentas();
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
            if (!fuEvidencia.HasFile)
            {
                MostrarMensaje("Adjunte un PDF, JPG o PNG que demuestre la finalización en E-fact.", false);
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
            ScriptManager.RegisterStartupScript(this, GetType(), "destinoDevolucion",
                "feActualizarDestinoComercial();", true);
        }

        protected void btnCancelarDevolucion_Click(object sender, EventArgs e)
        {
            pnlDevolucion.Visible = false;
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

                Cliente360ActividadService.RegistrarVenta(ventaId, UsuarioActual,
                    adjunto == null ? "Correo enviado al cliente" : "Evidencia enviada por correo al cliente");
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
                MostrarMensaje(liberada ? "Servicio pendiente de gestión." : "No puede cambiar el estado de este servicio.", liberada);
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
            if (comando == "Gestionar") return "EN GESTIÓN";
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
                ? "Facturación Electrónica - " + proveedor
                : "Firma Electrónica";
            lblGestionTitulo.Text = (soloLectura ? (estado == 1 ? "Cierre de la Orden " : "Consultar Orden ") : "Gestionar Orden ") + proveedor;
            ConfigurarCredencialesProveedor(LeerEntero(fila["idCliente"]), proveedor,
                esFacturacion && !FacturacionElectronicaFlujoService.EsPaqueteFacturacion(servicio));

            if (string.Equals(proveedor, "Efact", StringComparison.OrdinalIgnoreCase) && FacturacionElectronicaFlujoService.EsPaqueteFacturacion(servicio))
            {
                FacturacionElectronicaFlujoService.ProcesarRecargaAutomatica(ventaId);
            }

            ((Controls.EfactIntegracionPanel)pnlGestion.FindControl("integracionEfact")).Preparar(
                LeerEntero(fila["idCliente"]), string.Equals(proveedor, "Efact", StringComparison.OrdinalIgnoreCase) ? "DOCUMENTOS" : "", ventaId);
            txtReferenciaEfact.Text = Convert.ToString(fila["Proceso"]);
            txtFechaFinalizacion.Text = fila["FechaFinalizacion"] == DBNull.Value
                ? DateTime.Today.ToString("yyyy-MM-dd") : Convert.ToDateTime(fila["FechaFinalizacion"]).ToString("yyyy-MM-dd");
            txtFechaVencimiento.Text = fila["FechaVencimiento"] == DBNull.Value
                ? (fila["FechaVencimientoServicio"] == DBNull.Value
                    ? VentaRevisionService.VencimientoPredeterminado(fila["FechaVenta"] == DBNull.Value ? DateTime.Today : Convert.ToDateTime(fila["FechaVenta"]),
                        Convert.ToString(fila["Servicio"]), Convert.ToString(fila["Detalle"])).ToString("yyyy-MM-dd")
                    : Convert.ToDateTime(fila["FechaVencimientoServicio"]).ToString("yyyy-MM-dd"))
                : Convert.ToDateTime(fila["FechaVencimiento"]).ToString("yyyy-MM-dd");
            string evidencia = Convert.ToString(fila["EvidenciaNombre"]);
            lblEvidenciaActual.Text = string.IsNullOrWhiteSpace(evidencia) ? string.Empty : "Archivo registrado: " + evidencia;
            btnDescargarEvidencia.Visible = !string.IsNullOrWhiteSpace(Convert.ToString(fila["EvidenciaRuta"]));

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
            btnHistorialPaquetes.Visible = FacturacionElectronicaFlujoService.EsPaqueteFacturacion(servicio);
            ViewState["FacturaSoloLectura"] = soloLectura || !permiteFacturas;
            pnlNuevaFactura.Visible = permiteFacturas && !soloLectura;
            btnNuevaFactura.Visible = permiteFacturas && !soloLectura;
            btnEditarServicio.Visible = !soloLectura;
            btnEditarServicio.Enabled = true;
            btnEditarServicio.Attributes.Remove("disabled");
            LimpiarNuevaFactura();
            if (permiteFacturas)
            {
                CargarDatosOrdenFactura(ventaId);
                CargarFacturasProceso(ventaId);
            }
            CargarContactoCliente(ventaId, evidencia);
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
                    FacturacionIva15 = base15, Iva15 = iva, Total = total, Observacion = null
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
            try
            {
                var catalogo = EfactFormaPagoDto.CatalogoEstandar;
                ddlFacturaFormaPago.DataSource = catalogo;
                ddlFacturaFormaPago.DataTextField = "Descripcion";
                ddlFacturaFormaPago.DataValueField = "Codigo";
                ddlFacturaFormaPago.DataBind();
                if (ddlFacturaFormaPago.Items.FindByValue("01") != null)
                    ddlFacturaFormaPago.SelectedValue = "01";
            }
            catch
            {
                ddlFacturaFormaPago.Items.Clear();
                ddlFacturaFormaPago.Items.Add(new ListItem("01 — Sin utilización del sistema financiero", "01"));
            }
        }

        protected void btnEmitirEfact_Click(object sender, EventArgs e)
        {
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
                var transporte = EfactApiFabrica.CrearSoloLecturaLocal(HttpContext.Current);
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
                string formaPago = ddlFacturaFormaPago != null ? ddlFacturaFormaPago.SelectedValue : "01";
                if (string.IsNullOrWhiteSpace(formaPago) || formaPago == "01") formaPago = "efectivo";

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

                var repoOperacion = new EfactOperacionRepositorio(cadenaConexion);
                var coordinador = new EfactOperacionCoordinador(repoOperacion);
                var servicioDocs = new EfactDocumentosService(transporte, coordinador);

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
                    Detalles = new List<EfactFacturaDetalle>
                    {
                        new EfactFacturaDetalle
                        {
                            Descripcion = string.IsNullOrWhiteSpace(concepto) ? "Servicio" : concepto,
                            Cantidad = cantidad,
                            PrecioUnitario = unitario,
                            Descuento = 0m,
                            Iva = base15 > 0 ? 15 : 0
                        }
                    }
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
                        Observacion = "Emitida a Efact: " + resultado.NumeroComprobante
                    });
                    LimpiarNuevaFactura();
                    CargarFacturasProceso(ventaId);
                    MostrarMensaje("Factura emitida y autorizada correctamente. Comprobante: " + resultado.NumeroComprobante, true);
                }
                else
                {
                    string msg = resultado != null && !string.IsNullOrWhiteSpace(resultado.Mensaje)
                        ? resultado.Mensaje
                        : "No se pudo emitir la factura a Efact.";
                    MostrarErrorFactura(msg);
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
            lblFacturaMensaje.Visible = true;
            hfFacturaModalAbierto.Value = "1";
        }

        protected void btnNuevaFactura_Click(object sender, EventArgs e)
        {
            if (Convert.ToBoolean(ViewState["FacturaSoloLectura"])) return;
            LimpiarNuevaFactura();
            hfFacturaModalAbierto.Value = "1";
        }

        protected void gvFacturasProceso_RowCommand(object sender, GridViewCommandEventArgs e)
        {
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
                btnAgregarFactura.Text = "Guardar cambios";
                lblFacturaMensaje.Visible = false;
                hfFacturaModalAbierto.Value = "1";
            }
            catch (InvalidOperationException ex) { MostrarMensaje(ex.Message, false); }
            catch (Exception) { MostrarMensaje("No se pudo cargar o finalizar el registro de facturación.", false); }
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
            CargarFormasPagoEfact();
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
        }

        private void OcultarGestion()
        {
            pnlGestion.Visible = false;
            pnlDevolucion.Visible = false;
            hfVentaId.Value = string.Empty;
            lblTituloPagina.Text = "Facturación electrónica";
            lnkAccesoProveedor.Visible = false;
            lnkAccesoProveedor.NavigateUrl = string.Empty;
            pnlCredencialesProveedor.Visible = false;
            pnlCredencialesVacio.Visible = false;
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
            pnlCredencialesProveedor.Visible = false;
            pnlCredencialesVacio.Visible = false;

            if (!esFacturacion || clienteId <= 0)
                return;

            string proveedorMayus = (proveedor ?? string.Empty).ToUpperInvariant();
            DataTable credenciales = new DataTable();
            using (SqlConnection conexion = new SqlConnection(cadenaConexion))
            using (SqlCommand comando = new SqlCommand(@"
                SELECT sec, Institucion, NombreUsuario, Password, DatosAdicionales
                  FROM CLIENTEPASSWORD
                 WHERE idCliente = @cliente
                 ORDER BY sec DESC", conexion))
            {
                comando.Parameters.Add("@cliente", SqlDbType.Int).Value = clienteId;
                using (SqlDataAdapter adaptador = new SqlDataAdapter(comando))
                    adaptador.Fill(credenciales);
            }

            DataRow credencialEncontrada = null;
            foreach (DataRow credencial in credenciales.Rows)
            {
                if (FacturacionElectronicaFlujoService.InstitucionCorresponde(
                    Convert.ToString(credencial["Institucion"]), proveedor))
                {
                    credencialEncontrada = credencial;
                    break;
                }
            }

            if (credencialEncontrada == null)
            {
                lblCredVacioTitulo.Text = "ACCESO A " + proveedorMayus;
                pnlCredencialesVacio.Visible = true;
                return;
            }

            pnlCredencialesProveedor.Visible = true;
            lblCredTitulo.Text = "ACCESO A " + proveedorMayus;

            string usuario = Convert.ToString(credencialEncontrada["NombreUsuario"]).Trim();
            lblCredUsuario.Text = string.IsNullOrEmpty(usuario) ? "No registrado" : usuario;

            string contrasena = Convert.ToString(credencialEncontrada["Password"]);
            if (string.IsNullOrEmpty(contrasena))
            {
                lblCredPassDisplay.Text = "No registrada";
                lblCredPassDisplay.Attributes["data-masked"] = "0";
                lblCredPassDisplay.Attributes["data-pass"] = string.Empty;
                btnToggleCredPass.Visible = false;
            }
            else
            {
                lblCredPassDisplay.Text = "••••••••";
                lblCredPassDisplay.Attributes["data-masked"] = "1";
                lblCredPassDisplay.Attributes["data-pass"] = contrasena;
                btnToggleCredPass.Visible = true;
                btnToggleCredPass.InnerText = "Ver";
            }

            string enlace = Clases.AccesosFacturacion.DatosAcceso(proveedor,
                FacturacionElectronicaFlujoService.ExtraerUrlAcceso(Convert.ToString(credencialEncontrada["DatosAdicionales"])));

            if (!string.IsNullOrEmpty(enlace))
            {
                string textoLink = "Acceder a " + proveedor.ToLowerInvariant();

                lnkAccesoProveedor.NavigateUrl = enlace;
                lnkAccesoProveedor.Text = textoLink;
                lnkAccesoProveedor.Attributes["rel"] = "noopener noreferrer";
                lnkAccesoProveedor.Target = "_blank";
                lnkAccesoProveedor.Visible = true;

                lnkCredUrl.NavigateUrl = enlace;
                lnkCredUrl.Text = textoLink;
                lnkCredUrl.Attributes["rel"] = "noopener noreferrer";
                lnkCredUrl.Target = "_blank";
                lnkCredUrl.Visible = true;
                lblCredUrlNoRegistrado.Visible = false;
            }
            else
            {
                lnkAccesoProveedor.Visible = false;
                lnkCredUrl.Visible = false;
                lblCredUrlNoRegistrado.Visible = true;
            }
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
            ddlComercialDevolucion.Items.Clear();
            ddlComercialDevolucion.Items.Add(new ListItem("Todos", "0"));
            using (SqlConnection conexion = new SqlConnection(cadenaConexion))
            using (SqlCommand comando = new SqlCommand(@"
                SELECT usu_secuencial, usu_nombre
                  FROM Usuario
                 WHERE usu_estado = 'A' AND tipoUsuario IN (2, 3)
                 ORDER BY usu_nombre", conexion))
            {
                conexion.Open();
                using (SqlDataReader lector = comando.ExecuteReader())
                {
                    while (lector.Read())
                        ddlComercialDevolucion.Items.Add(new ListItem(
                            Convert.ToString(lector["usu_nombre"]),
                            Convert.ToString(lector["usu_secuencial"])));
                }
            }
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
                        WHEN V.estadoProceso = 3 OR (V.estadoProceso = 10 AND ISNULL(V.asignacionUsuario, 0) > 0) THEN 'EN GESTIÓN'
                        ELSE 'PENDIENTE'
                    END AS EstadoFlujo,
                    ISNULL(V.total, 0) AS Total
                FROM GTCLIENTESSERVICIOS V
                INNER JOIN GTSERVICIOS S ON S.idServicio = V.idServicio
                INNER JOIN CLIENTES C ON C.codCliente = V.idCliente
                LEFT JOIN Usuario UA ON UA.usu_secuencial = V.asignacionUsuario
                LEFT JOIN Usuario UE ON UE.usu_secuencial = C.idEjecutivoCuenta
                LEFT JOIN dbo.FacturacionElectronicaGestion G ON G.VentaId = V.sec
                WHERE S.descripcion COLLATE Latin1_General_CI_AI IN ('FACTURACION ELECTRONICA', 'PAQUETE DE FACTURACION')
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
