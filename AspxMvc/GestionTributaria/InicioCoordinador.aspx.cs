using System;
using System.Data;
using System.Data.SqlClient;
using System.Linq;
using System.Web.UI;
using System.Web.UI.WebControls;
using Telerik.Web.UI;

namespace AspxMvc.GestionTributaria
{
    public partial class InicioCoordinador : System.Web.UI.Page
    {
        private readonly Clases.valida v = new Clases.valida();
        private readonly Clases.CobranzaDataAccess cobranza = new Clases.CobranzaDataAccess();

        protected void Page_Load(object sender, EventArgs e)
        {
            if (Session["userName"] == null)
            {
                Response.Redirect("~/PaginasUsuarios/IngresoSistema.aspx");
                return;
            }

            if (!Clases.CobranzaAuthorization.PuedeCobrarEnComercial(Session))
            {
                Response.Redirect("~/Principal.aspx");
                return;
            }

            int idDocEstadoCuenta = v.validaNumInt(Request.QueryString["estadoCuentaDoc"]);
            if (idDocEstadoCuenta > 0)
            {
                GenerarEstadoCuentaPendiente(idDocEstadoCuenta, v.validaNumInt(Request.QueryString["idCli"]));
                return;
            }

            bool puedeRevisarVentas = VentasFlujoService.PuedeResolverExcepcionSinAnticipo(ObtenerUsuarioId(), ObtenerTipoUsuario());
            string vista = (Request.QueryString["vista"] ?? string.Empty).Trim().ToLowerInvariant();
            bool verVentas = puedeRevisarVentas && vista == "sin-anticipo";
            bool verSeguimiento = vista == "seguimiento";
            pnlVentasSinAnticipo.Visible = verVentas;
            pnlSeguimientoComercial.Visible = verSeguimiento;
            pnlCobros.Visible = !verVentas && !verSeguimiento;
            lnkVentasSinAnticipo.Visible = puedeRevisarVentas;
            lnkAsignacionPagos.Visible = Clases.CobranzaAuthorization.PuedeGestionar(Session);
            HyperLink tabActivo = verVentas ? lnkVentasSinAnticipo : (verSeguimiento ? lnkSeguimientoComercial : lnkCobros);
            tabActivo.CssClass = "coord-tab is-active";
            tabActivo.Attributes["aria-current"] = "page";
        }

        protected void RadGridCobros_NeedDataSource(object sender, GridNeedDataSourceEventArgs e)
        {
            if (!pnlCobros.Visible)
            {
                RadGridCobros.DataSource = new DataTable();
                return;
            }

            try
            {
                int cantidad = RadGridCobros.PageSize;
                string busqueda = txtBuscarCobros.Text.Trim();
                DataTable cobros = cobranza.ObtenerCobrosPendientesComercial(busqueda,
                    RadGridCobros.CurrentPageIndex * cantidad, cantidad, !IsPostBack);
                if (cobros.Rows.Count == 0 && RadGridCobros.CurrentPageIndex > 0)
                {
                    RadGridCobros.CurrentPageIndex = 0;
                    cobros = cobranza.ObtenerCobrosPendientesComercial(busqueda, 0, cantidad, false);
                }
                RadGridCobros.VirtualItemCount = cobros.Rows.Count == 0 ? 0 : Convert.ToInt32(cobros.Rows[0]["TotalRegistros"]);
                RadGridCobros.DataSource = cobros;
                lblErrorCobros.Visible = false;
            }
            catch (SqlException ex)
            {
                System.Diagnostics.Trace.TraceError("Bandeja de cobros de Comercial: {0}", ex);
                MostrarErrorCobros("No se pudo consultar la bandeja de cobros. Vuelva a intentarlo.");
            }
            catch (InvalidOperationException ex)
            {
                MostrarErrorCobros(ex.Message);
            }
        }

        private void MostrarErrorCobros(string mensaje)
        {
            RadGridCobros.VirtualItemCount = 0;
            RadGridCobros.DataSource = new DataTable();
            lblErrorCobros.Text = Server.HtmlEncode(mensaje);
            lblErrorCobros.Visible = true;
        }

        protected void btnBuscarCobros_Click(object sender, EventArgs e)
        {
            RadGridCobros.CurrentPageIndex = 0;
            RadGridCobros.Rebind();
        }

        private void GenerarEstadoCuentaPendiente(int idDocumentoCartera, int idCliente)
        {
            if (idDocumentoCartera <= 0 || idCliente <= 0)
            {
                MostrarErrorCobros("Parámetros inválidos para generar el estado de cuenta.");
                return;
            }

            try
            {
                string motivoRechazo;
                if (!cobranza.EsElegibleEstadoCuentaComercial(idCliente, idDocumentoCartera, out motivoRechazo))
                {
                    MostrarErrorCobros(motivoRechazo);
                    return;
                }

                DataRow datosBasicos = cobranza.ObtenerDatosBasicosClienteCobranza(idCliente);
                Cobranza.EstadoCuenta.DescargarPdfDocumentoPendiente(Response, cobranza, idCliente, idDocumentoCartera, datosBasicos);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.TraceError("Generación de estado de cuenta en Comercial: {0}", ex);
                MostrarErrorCobros("No se pudo generar el estado de cuenta del servicio seleccionado.");
            }
        }

        protected void RadGridSeguimiento_NeedDataSource(object sender, GridNeedDataSourceEventArgs e)
        {
            if (!pnlSeguimientoComercial.Visible)
            {
                RadGridSeguimiento.DataSource = new DataTable();
                return;
            }

            try
            {
                int cantidad = RadGridSeguimiento.PageSize;
                string busqueda = txtBuscarSeguimiento.Text.Trim();
                DataTable datos = cobranza.ObtenerVentasFinalizadasPagadasComercial(busqueda,
                    RadGridSeguimiento.CurrentPageIndex * cantidad, cantidad);
                if (datos.Rows.Count == 0 && RadGridSeguimiento.CurrentPageIndex > 0)
                {
                    RadGridSeguimiento.CurrentPageIndex = 0;
                    datos = cobranza.ObtenerVentasFinalizadasPagadasComercial(busqueda, 0, cantidad);
                }
                RadGridSeguimiento.VirtualItemCount = datos.Rows.Count == 0 ? 0 : Convert.ToInt32(datos.Rows[0]["TotalRegistros"]);
                RadGridSeguimiento.DataSource = datos;
                lblErrorSeguimiento.Visible = false;
            }
            catch (SqlException ex)
            {
                System.Diagnostics.Trace.TraceError("Seguimiento comercial de Comercial: {0}", ex);
                RadGridSeguimiento.VirtualItemCount = 0;
                RadGridSeguimiento.DataSource = new DataTable();
                lblErrorSeguimiento.Text = "No se pudo consultar el seguimiento comercial. Vuelva a intentarlo.";
                lblErrorSeguimiento.Visible = true;
            }
        }

        protected void btnBuscarSeguimiento_Click(object sender, EventArgs e)
        {
            RadGridSeguimiento.CurrentPageIndex = 0;
            RadGridSeguimiento.Rebind();
        }

        protected void RadGridVentas_NeedDataSource(object sender, GridNeedDataSourceEventArgs e)
        {
            DataTable pendientes = pnlVentasSinAnticipo.Visible ? ConsultarVentasSinAnticipoPendientes() : CrearTablaVacia();
            RadGridVentas.DataSource = pendientes;
            lblPendientes.Text = pendientes.Rows.Count.ToString();
        }

        protected void RadGridVentas_ItemCommand(object sender, GridCommandEventArgs e)
        {
            if (!pnlVentasSinAnticipo.Visible || (e.CommandName != "AprobarVenta" && e.CommandName != "RechazarVenta"))
                return;

            GridDataItem item = e.Item as GridDataItem;
            if (item == null)
                return;

            int idVenta = Convert.ToInt32(item.GetDataKeyValue("COD"));
            bool aprobar = e.CommandName == "AprobarVenta";
            TextBox txtMotivo = item.FindControl("txtMotivo") as TextBox;
            string observacion = txtMotivo == null ? string.Empty : txtMotivo.Text.Trim();

            if (!aprobar && string.IsNullOrWhiteSpace(observacion))
            {
                MostrarMensaje("Ingrese el motivo del rechazo.");
                return;
            }

            int usuarioId = ObtenerUsuarioId();
            int tipoUsuario = ObtenerTipoUsuario();
            bool resuelta = VentasFlujoService.ResolverVentaSinAnticipo(
                idVenta,
                aprobar,
                observacion,
                usuarioId,
                tipoUsuario);

            if (!resuelta)
            {
                MostrarMensaje("No fue posible procesar la decisión. Verifique que la venta siga pendiente y que el usuario sea coordinador comercial activo.");
                RadGridVentas.Rebind();
                return;
            }

            MostrarMensaje(aprobar
                ? "Venta aprobada. Se envió al flujo correspondiente."
                : "Venta rechazada. La decisión fue registrada.");

            RadGridVentas.Rebind();
        }

        private DataTable ConsultarVentasSinAnticipoPendientes()
        {
            string consulta = @"
                SELECT
                    S.sec AS COD,
                    ISNULL(CONVERT(varchar(30), S.proceso), '') AS PROCESO,
                    CONVERT(varchar, S.fechaVenta, 103) AS FECHAINGRESO,
                    COALESCE(NULLIF(V.nombre, ''), NULLIF(UV.usu_nombre, ''), 'Sin vendedor') AS VENDEDOR,
                    ISNULL(C.nombreRazonSocial, '') AS CLIENTE,
                    ISNULL(SV.descripcion, '') AS SERVICIO,
                    COALESCE(NULLIF(LTRIM(RTRIM(S.Detalle)), ''),
                             NULLIF(LTRIM(RTRIM(S.Especificaciones)), ''),
                             NULLIF(LTRIM(RTRIM(S.Observacion)), ''),
                             'Sin detalle') AS DETALLE,
                    ISNULL(S.total, 0) AS TOTAL
                FROM GTCLIENTESSERVICIOS S
                INNER JOIN GTSERVICIOS SV ON SV.idServicio = S.idServicio
                INNER JOIN CLIENTES C ON C.codCliente = S.idCliente
                LEFT JOIN VENDEDOR V ON V.sec = S.idVendedor1 OR V.idUsuario = S.idVendedor1
                LEFT JOIN Usuario UV ON UV.usu_secuencial = S.idUser
                WHERE TRY_CONVERT(int, S.condicionesPago) = 3
                  AND UPPER(LTRIM(RTRIM(ISNULL(S.estado, '')))) = 'COORDINADORC'
                  AND UPPER(LTRIM(RTRIM(ISNULL(S.aprobacion, '')))) = 'PENDIENTE COORDINADOR COMERCIAL'
                  AND UPPER(LTRIM(RTRIM(ISNULL(S.estado, '')))) <> 'COTIZACION'
                  AND ISNULL(S.estadoEliminado, 'NO') <> 'SI'
                ORDER BY S.sec DESC";

            DataSet datos = new Clases.sqlMetodos().EjecutarConsulta(consulta, null);
            return datos != null && datos.Tables.Count > 0
                ? datos.Tables[0]
                : CrearTablaVacia();
        }

        private DataTable CrearTablaVacia()
        {
            DataTable tabla = new DataTable();
            tabla.Columns.Add("COD", typeof(int));
            tabla.Columns.Add("PROCESO", typeof(string));
            tabla.Columns.Add("FECHAINGRESO", typeof(string));
            tabla.Columns.Add("VENDEDOR", typeof(string));
            tabla.Columns.Add("CLIENTE", typeof(string));
            tabla.Columns.Add("SERVICIO", typeof(string));
            tabla.Columns.Add("DETALLE", typeof(string));
            tabla.Columns.Add("TOTAL", typeof(decimal));
            return tabla;
        }

        private int ObtenerUsuarioId()
        {
            return Session["userId"] == null ? 0 : v.validaNumInt(Convert.ToString(Session["userId"]));
        }

        private int ObtenerTipoUsuario()
        {
            return Session["tipouser"] == null ? 0 : v.validaNumInt(Convert.ToString(Session["tipouser"]));
        }

        private void MostrarMensaje(string mensaje)
        {
            string texto = (mensaje ?? string.Empty)
                .Replace("\\", "\\\\")
                .Replace("'", "\\'")
                .Replace("\r", " ")
                .Replace("\n", " ");

            ScriptManager.RegisterClientScriptBlock(
                this,
                GetType(),
                Guid.NewGuid().ToString("N"),
                "alert('" + texto + "');",
                true);
        }
    }
}
