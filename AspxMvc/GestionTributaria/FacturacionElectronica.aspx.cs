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
    public partial class FacturacionElectronica : Page
    {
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
                CargarSugerenciasBusqueda();
                CargarBandeja();
                if (pnlRetornos.Visible)
                    MostrarRespuestaRetorno(0);
            }
        }

        private void CargarSugerenciasBusqueda()
        {
            const string consulta = @"
                SELECT DISTINCT Valor
                FROM (
                    SELECT LTRIM(RTRIM(C.nombreRazonSocial)) AS Valor
                    FROM GTCLIENTESSERVICIOS V
                    INNER JOIN GTSERVICIOS S ON S.idServicio = V.idServicio
                    INNER JOIN CLIENTES C ON C.codCliente = V.idCliente
                    WHERE S.descripcion COLLATE Latin1_General_CI_AI = 'FACTURACION ELECTRONICA'
                      AND UPPER(LTRIM(RTRIM(ISNULL(V.estado, '')))) NOT IN ('COTIZACION', 'ELIMINADO')
                      AND ISNULL(V.estadoEliminado, 'NO') <> 'SI'
                    UNION
                    SELECT LTRIM(RTRIM(C.numeroIdentificacion))
                    FROM GTCLIENTESSERVICIOS V
                    INNER JOIN GTSERVICIOS S ON S.idServicio = V.idServicio
                    INNER JOIN CLIENTES C ON C.codCliente = V.idCliente
                    WHERE S.descripcion COLLATE Latin1_General_CI_AI = 'FACTURACION ELECTRONICA'
                      AND UPPER(LTRIM(RTRIM(ISNULL(V.estado, '')))) NOT IN ('COTIZACION', 'ELIMINADO')
                      AND ISNULL(V.estadoEliminado, 'NO') <> 'SI'
                    UNION
                    SELECT ISNULL(NULLIF(LTRIM(RTRIM(V.proceso)), ''), CONVERT(varchar(20), V.sec))
                    FROM GTCLIENTESSERVICIOS V
                    INNER JOIN GTSERVICIOS S ON S.idServicio = V.idServicio
                    WHERE S.descripcion COLLATE Latin1_General_CI_AI = 'FACTURACION ELECTRONICA'
                      AND UPPER(LTRIM(RTRIM(ISNULL(V.estado, '')))) NOT IN ('COTIZACION', 'ELIMINADO')
                      AND ISNULL(V.estadoEliminado, 'NO') <> 'SI'
                ) Sugerencias
                WHERE NULLIF(Valor, '') IS NOT NULL
                ORDER BY Valor";

            using (SqlConnection conexion = new SqlConnection(cadenaConexion))
            using (SqlDataAdapter adaptador = new SqlDataAdapter(consulta, conexion))
            {
                DataTable datos = new DataTable();
                adaptador.Fill(datos);
                rptSugerenciasBusqueda.DataSource = datos;
                rptSugerenciasBusqueda.DataBind();
            }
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
            ddlEstado.SelectedValue = "10";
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
                    MostrarMensaje("La orden ya fue tomada por " + responsable + ".", false);
                    CargarBandeja();
                    return;
                }

                MostrarGestion(ventaId, false);
                CargarBandeja();
                MostrarMensaje("La orden fue asignada correctamente. Registre el resultado cuando termine el trabajo en E-fact.", true);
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

            ddlDestinoDevolucion.SelectedValue = "COMERCIAL";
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
                   AND S.descripcion COLLATE Latin1_General_CI_AI = 'FACTURACION ELECTRONICA'", conexion))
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

        protected void btnEnviarCorreo_Click(object sender, EventArgs e)
        {
            int ventaId;
            if (!int.TryParse(hfVentaId.Value, out ventaId) || ventaId <= 0)
            {
                MostrarMensaje("Seleccione nuevamente la orden.", false);
                ReabrirModalCorreo();
                return;
            }

            ContactoProcesoElectronico contacto = FacturacionElectronicaFlujoService.ObtenerContacto(ventaId);
            if (contacto == null || string.IsNullOrWhiteSpace(contacto.Correo))
            {
                MostrarMensaje("El cliente no tiene un correo electrónico registrado.", false);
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
                bool enviado = new CrmComunicaciones().EnviarCorreo(UsuarioActual, ventaId, contacto.Correo.Trim(),
                    txtCorreoAsunto.Text.Trim(), mensaje, adjunto, nombreAdjunto, false, false,
                    cc, cco, false, true, pieImagen, pieImagenNombre);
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

        protected string ObtenerComandoAccion(object estadoProceso, object asignacionUsuario, object tieneGestion)
        {
            int estado = LeerEntero(estadoProceso);
            int asignado = LeerEntero(asignacionUsuario);
            if (estado == 1 && LeerEntero(tieneGestion) == 1)
                return "VerGestion";
            if (estado != FacturacionElectronicaFlujoService.EstadoProceso)
                return string.Empty;
            return asignado == 0 ? "Tomar" : asignado == UsuarioActual ? "Gestionar" : string.Empty;
        }

        protected string ObtenerTextoAccion(object estadoProceso, object asignacionUsuario, object tieneGestion)
        {
            string comando = ObtenerComandoAccion(estadoProceso, asignacionUsuario, tieneGestion);
            if (comando == "Tomar") return "TOMAR GESTIÓN";
            if (comando == "Gestionar") return "GESTIONAR";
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
            if (estado == 7) return "fe-status fe-status--returned";
            return "fe-status";
        }

        private void MostrarGestion(int ventaId, bool soloLectura)
        {
            DataTable datos = new DataTable();
            using (SqlConnection conexion = new SqlConnection(cadenaConexion))
            using (SqlCommand comando = new SqlCommand(@"
                SELECT V.sec, V.idCliente, V.Detalle,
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
                   AND S.descripcion COLLATE Latin1_General_CI_AI = 'FACTURACION ELECTRONICA'", conexion))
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
            int asignado = LeerEntero(fila["AsignacionUsuario"]);
            int estado = LeerEntero(fila["estadoProceso"]);
            if (!soloLectura && (estado != FacturacionElectronicaFlujoService.EstadoProceso || asignado != UsuarioActual))
            {
                MostrarMensaje("La orden no está asignada al usuario conectado.", false);
                return;
            }

            hfVentaId.Value = ventaId.ToString(CultureInfo.InvariantCulture);
            string servicio = Convert.ToString(fila["Servicio"]);
            bool esFacturacion = FacturacionElectronicaFlujoService.EsFacturacionElectronica(servicio);
            string proveedor = esFacturacion
                ? FacturacionElectronicaFlujoService.ObtenerProveedor(Convert.ToString(fila["Detalle"]))
                : "Firma Electrónica";
            lblTituloPagina.Text = esFacturacion
                ? "Facturación Electrónica - " + proveedor
                : "Firma Electrónica";
            lblGestionTitulo.Text = (soloLectura ? "Cierre de la Orden " : "Gestionar Orden ") + proveedor;
            ConfigurarCredencialesProveedor(LeerEntero(fila["idCliente"]), proveedor, esFacturacion);
            lblGestionContexto.Text = "Proceso " + Convert.ToString(fila["Proceso"]) + " · "
                + Convert.ToString(fila["Cliente"]) + " · " + Convert.ToString(fila["Servicio"]);
            txtReferenciaEfact.Text = Convert.ToString(fila["Proceso"]);
            txtFechaFinalizacion.Text = fila["FechaFinalizacion"] == DBNull.Value
                ? DateTime.Today.ToString("yyyy-MM-dd") : Convert.ToDateTime(fila["FechaFinalizacion"]).ToString("yyyy-MM-dd");
            txtFechaVencimiento.Text = fila["FechaVencimiento"] == DBNull.Value
                ? string.Empty : Convert.ToDateTime(fila["FechaVencimiento"]).ToString("yyyy-MM-dd");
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
            CargarFacturasProceso(ventaId);
            CargarContactoCliente(ventaId, evidencia);
            pnlGestion.Visible = true;
        }

        private void CargarFacturasProceso(int ventaId)
        {
            List<FacturaProcesoElectronico> facturas = FacturacionElectronicaFlujoService.ObtenerFacturas(ventaId);
            gvFacturasProceso.DataSource = facturas;
            gvFacturasProceso.DataBind();
            gvFacturasProceso.Visible = facturas.Count > 0;
            pnlFacturasVacio.Visible = facturas.Count == 0;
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
            txtCorreoAsunto.Text = "Confirmación del proceso " + txtReferenciaEfact.Text;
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
            lnkAccesoProveedor.Visible = false;
            lnkAccesoProveedor.NavigateUrl = string.Empty;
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

            string enlace = FacturacionElectronicaFlujoService.ExtraerUrlAcceso(
                Convert.ToString(credencialEncontrada["DatosAdicionales"]));

            if (!string.IsNullOrEmpty(enlace))
            {
                string textoLink = "Acceder a " + proveedor + " ↗";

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
            CargarIndicadores();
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

        private void CargarIndicadores()
        {
            const string consulta = @"
                SELECT
                    SUM(CASE WHEN V.estadoProceso = 10 AND ISNULL(V.asignacionUsuario, 0) = 0 THEN 1 ELSE 0 END) AS Pendientes,
                    SUM(CASE WHEN V.estadoProceso = 10 AND ISNULL(V.asignacionUsuario, 0) > 0 THEN 1 ELSE 0 END) AS EnGestion,
                    SUM(CASE WHEN V.estadoProceso = 1 THEN 1 ELSE 0 END) AS Finalizadas
                FROM GTCLIENTESSERVICIOS V
                INNER JOIN GTSERVICIOS S ON S.idServicio = V.idServicio
                WHERE S.descripcion COLLATE Latin1_General_CI_AI = 'FACTURACION ELECTRONICA'
                  AND UPPER(LTRIM(RTRIM(ISNULL(V.estado, '')))) NOT IN ('COTIZACION', 'ELIMINADO')
                  AND ISNULL(V.estadoEliminado, 'NO') <> 'SI';";

            using (SqlConnection conexion = new SqlConnection(cadenaConexion))
            using (SqlCommand comando = new SqlCommand(consulta, conexion))
            {
                conexion.Open();
                using (SqlDataReader lector = comando.ExecuteReader())
                {
                    if (!lector.Read())
                        return;
                    lblPendientes.Text = LeerEntero(lector["Pendientes"]).ToString(CultureInfo.InvariantCulture);
                    lblEnGestion.Text = LeerEntero(lector["EnGestion"]).ToString(CultureInfo.InvariantCulture);
                    lblFinalizadas.Text = LeerEntero(lector["Finalizadas"]).ToString(CultureInfo.InvariantCulture);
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
                    COALESCE(NULLIF(LTRIM(RTRIM(V.Detalle)), ''), NULLIF(LTRIM(RTRIM(V.Especificaciones)), ''), '-') AS Detalle,
                    COALESCE(V.FechaVenta, V.fechaRegistro) AS FechaIngreso,
                    V.FechaEntrega,
                    COALESCE(NULLIF(UA.usu_nombre, ''), NULLIF(UE.usu_nombre, ''), 'Sin asignar') AS Responsable,
                    V.estadoProceso AS EstadoProceso,
                    ISNULL(V.asignacionUsuario, 0) AS AsignacionUsuario,
                    CASE WHEN G.IdGestion IS NULL THEN 0 ELSE 1 END AS TieneGestion,
                    CASE
                        WHEN V.estadoProceso = 1 THEN 'FINALIZADA'
                        WHEN V.estadoProceso = 7 THEN 'DEVUELTA A COMERCIAL'
                        WHEN ISNULL(V.asignacionUsuario, 0) > 0 THEN 'EN GESTIÓN'
                        ELSE 'PENDIENTE'
                    END AS EstadoFlujo,
                    ISNULL(V.total, 0) AS Total
                FROM GTCLIENTESSERVICIOS V
                INNER JOIN GTSERVICIOS S ON S.idServicio = V.idServicio
                INNER JOIN CLIENTES C ON C.codCliente = V.idCliente
                LEFT JOIN Usuario UA ON UA.usu_secuencial = V.asignacionUsuario
                LEFT JOIN Usuario UE ON UE.usu_secuencial = C.idEjecutivoCuenta
                LEFT JOIN dbo.FacturacionElectronicaGestion G ON G.VentaId = V.sec
                WHERE S.descripcion COLLATE Latin1_General_CI_AI = 'FACTURACION ELECTRONICA'
                  AND UPPER(LTRIM(RTRIM(ISNULL(V.estado, '')))) NOT IN ('COTIZACION', 'ELIMINADO')
                  AND ISNULL(V.estadoEliminado, 'NO') <> 'SI'
                  AND V.estadoProceso IN (1, 7, 10)";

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

                if (ddlEstado.SelectedValue == "10-GESTION")
                {
                    consulta += " AND V.estadoProceso = 10 AND ISNULL(V.asignacionUsuario, 0) > 0";
                }
                else
                {
                    int estado;
                    if (int.TryParse(ddlEstado.SelectedValue, out estado) && estado > 0)
                    {
                        consulta += " AND V.estadoProceso = @Estado";
                        comando.Parameters.Add("@Estado", SqlDbType.Int).Value = estado;
                    }
                }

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
                    ORDER BY
                        CASE WHEN V.estadoProceso = 10 AND ISNULL(V.asignacionUsuario, 0) = 0 THEN 0
                             WHEN V.estadoProceso = 10 THEN 1 WHEN V.estadoProceso = 7 THEN 2 ELSE 3 END,
                        COALESCE(V.FechaVenta, V.fechaRegistro), V.sec;";
                comando.CommandText = consulta;

                DataTable ventas = new DataTable();
                using (SqlDataAdapter adaptador = new SqlDataAdapter(comando))
                    adaptador.Fill(ventas);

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
