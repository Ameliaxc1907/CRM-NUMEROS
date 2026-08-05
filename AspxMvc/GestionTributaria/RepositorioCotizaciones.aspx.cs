using System;
using System.Data;
using System.Data.SqlClient;
using System.Globalization;
using System.Collections.Generic;
using System.Linq;
using System.Web.UI.WebControls;

namespace AspxMvc.GestionTributaria
{
    public partial class RepositorioCotizaciones : System.Web.UI.Page
    {
        protected void Page_Load(object sender, EventArgs e)
        {
            if (Session["userName"] == null || Session["userId"] == null || Session["tipouser"] == null)
            {
                Response.Redirect("~/PaginasUsuarios/IngresoSistema.aspx");
                return;
            }

            if (!IsPostBack)
            {
                CargarServicios();
                CargarCotizaciones();
            }
        }

        private void CargarServicios()
        {
            DataTable servicios = Consultar("SELECT idServicio, descripcion FROM GTSERVICIOS ORDER BY descripcion", null);
            ddlServicio.DataSource = servicios;
            ddlServicio.DataValueField = "idServicio";
            ddlServicio.DataTextField = "descripcion";
            ddlServicio.DataBind();
            ddlServicio.Items.Insert(0, new ListItem("Todos los servicios", ""));
        }

        private void CargarCotizaciones()
        {
            List<SqlParameter> parametros = new List<SqlParameter>();
            string filtros = ConstruirFiltros(parametros);
            DataTable cotizaciones = Consultar(ConsultaCotizaciones(filtros), parametros.Count == 0 ? null : parametros.ToArray());

            grdCotizaciones.DataSource = cotizaciones;
            grdCotizaciones.DataBind();
            CargarResumen(cotizaciones);
        }

        private string ConstruirFiltros(List<SqlParameter> parametros)
        {
            string filtros = CondicionPermiso();
            string estado = (ddlEstado.SelectedValue ?? string.Empty).Trim();
            if (!string.IsNullOrEmpty(estado))
            {
                filtros += " AND " + ExpresionEstadoCotizacion() + " = @estado";
                parametros.Add(new SqlParameter("@estado", estado.ToUpperInvariant()));
            }

            int servicio;
            if (int.TryParse(ddlServicio.SelectedValue, out servicio) && servicio > 0)
            {
                filtros += " AND GTCLIENTESSERVICIOS.idServicio = @idServicio";
                parametros.Add(new SqlParameter("@idServicio", servicio));
            }

            if (txtDesde.SelectedDate.HasValue)
            {
                filtros += " AND GTCLIENTESSERVICIOS.fechaRegistro >= @fechaDesde";
                parametros.Add(new SqlParameter("@fechaDesde", txtDesde.SelectedDate.Value.Date));
            }

            if (txtHasta.SelectedDate.HasValue)
            {
                filtros += " AND GTCLIENTESSERVICIOS.fechaRegistro < @fechaHasta";
                parametros.Add(new SqlParameter("@fechaHasta", txtHasta.SelectedDate.Value.Date.AddDays(1)));
            }

            string texto = (txtBuscar.Text ?? string.Empty).Trim();
            if (!string.IsNullOrEmpty(texto))
            {
                filtros += " AND (GTCLIENTESSERVICIOS.NumCotizacion LIKE @texto OR CLIENTES.nombreRazonSocial LIKE @texto OR GTSERVICIOS.descripcion LIKE @texto)";
                parametros.Add(new SqlParameter("@texto", "%" + texto + "%"));
            }
            return filtros;
        }

        private string ConsultaCotizaciones(string filtros)
        {
            return @"SELECT GTCLIENTESSERVICIOS.sec AS Id,
                    ISNULL(GTCLIENTESSERVICIOS.NumCotizacion,'') AS NumCotizacion,
                    ISNULL(CLIENTES.nombreRazonSocial,'Sin cliente') AS Cliente,
                    ISNULL(GTSERVICIOS.descripcion,'Sin servicio') AS Servicio,
                    " + ExpresionEstadoCotizacion() + @" AS Estado,
                    ISNULL(GTCLIENTESSERVICIOS.total,0) AS Total,
                    ISNULL(COALESCE(VENDEDOR.nombre, UsuarioVendedor.usu_nombre),'Sin asignar') AS Vendedor,
                    CONVERT(varchar(10), GTCLIENTESSERVICIOS.fechaRegistro, 103) AS Fecha,
                    ISNULL(GTCLIENTESSERVICIOS.Detalle,'') AS Detalle
                FROM GTCLIENTESSERVICIOS
                LEFT JOIN CLIENTES ON GTCLIENTESSERVICIOS.idCliente = CLIENTES.codCliente
                LEFT JOIN GTSERVICIOS ON GTCLIENTESSERVICIOS.idServicio = GTSERVICIOS.idServicio
                LEFT JOIN VENDEDOR ON GTCLIENTESSERVICIOS.idVendedor1 = VENDEDOR.sec OR GTCLIENTESSERVICIOS.idVendedor1 = VENDEDOR.idUsuario
                LEFT JOIN Usuario UsuarioVendedor ON GTCLIENTESSERVICIOS.idUser = UsuarioVendedor.usu_secuencial
                WHERE ISNULL(GTCLIENTESSERVICIOS.estado,'') <> 'ELIMINADO'
                  AND ISNULL(GTCLIENTESSERVICIOS.estadoEliminado,'NO') <> 'SI'
                  AND NULLIF(LTRIM(RTRIM(GTCLIENTESSERVICIOS.NumCotizacion)),'') IS NOT NULL
                  AND (
                      UPPER(LTRIM(RTRIM(ISNULL(GTCLIENTESSERVICIOS.estado,'')))) = 'COTIZACION'
                      OR NOT EXISTS (
                          SELECT 1
                          FROM GTCLIENTESSERVICIOS CotizacionNueva
                          WHERE UPPER(LTRIM(RTRIM(ISNULL(CotizacionNueva.estado,'')))) = 'COTIZACION'
                            AND LTRIM(RTRIM(ISNULL(CotizacionNueva.NumCotizacion,''))) = LTRIM(RTRIM(ISNULL(GTCLIENTESSERVICIOS.NumCotizacion,'')))
                      )
                  ) " + filtros + @"
                ORDER BY GTCLIENTESSERVICIOS.fechaRegistro DESC, GTCLIENTESSERVICIOS.sec DESC";
        }

        private string ExpresionEstadoCotizacion()
        {
            return @"CASE
                WHEN UPPER(LTRIM(RTRIM(ISNULL(NULLIF(GTCLIENTESSERVICIOS.estadoAprobado,''), ISNULL(NULLIF(GTCLIENTESSERVICIOS.estado,''),'BORRADOR'))))) IN ('ESPERA','GENERADA') THEN 'BORRADOR'
                WHEN UPPER(LTRIM(RTRIM(ISNULL(NULLIF(GTCLIENTESSERVICIOS.estadoAprobado,''), ISNULL(NULLIF(GTCLIENTESSERVICIOS.estado,''),'BORRADOR'))))) IN ('PENDIENTE APROBACION','PENDIENTE APROBACIÓN') THEN 'PENDIENTE'
                WHEN UPPER(LTRIM(RTRIM(ISNULL(NULLIF(GTCLIENTESSERVICIOS.estadoAprobado,''), ISNULL(NULLIF(GTCLIENTESSERVICIOS.estado,''),'BORRADOR'))))) IN ('ACEPTADO','ACEPTADA') THEN 'APROBADO'
                ELSE UPPER(LTRIM(RTRIM(ISNULL(NULLIF(GTCLIENTESSERVICIOS.estadoAprobado,''), ISNULL(NULLIF(GTCLIENTESSERVICIOS.estado,''),'BORRADOR')))))
            END";
        }

        private string CondicionPermiso()
        {
            int idUsuario = Convert.ToInt32(Session["userId"]);
            int tipoUsuario = Convert.ToInt32(Session["tipouser"]);
            if (tipoUsuario == 1 || tipoUsuario == 7 || tipoUsuario == 13)
                return string.Empty;
            if (tipoUsuario == 2 || tipoUsuario == 3)
                return " AND (CLIENTES.idVendedor = " + idUsuario + " OR CLIENTES.idVendedor IN (SELECT sec FROM VENDEDOR WHERE idUsuario = " + idUsuario + ") OR GTCLIENTESSERVICIOS.idUser = " + idUsuario + " OR GTCLIENTESSERVICIOS.idVendedor1 = " + idUsuario + " OR GTCLIENTESSERVICIOS.idVendedor1 IN (SELECT sec FROM VENDEDOR WHERE idUsuario = " + idUsuario + "))";
            if (tipoUsuario == 5 || tipoUsuario == 8)
                return " AND CLIENTES.idEjecutivoCuenta = " + idUsuario;
            if (tipoUsuario == 4 || tipoUsuario == 10)
                return " AND (CLIENTES.idEjecutivoCuenta = " + idUsuario + " OR GTCLIENTESSERVICIOS.asignacionUsuario = " + idUsuario + " OR GTCLIENTESSERVICIOS.asignacionNovedades = " + idUsuario + " OR EXISTS (SELECT 1 FROM GTFLUJOESTADO WHERE GTFLUJOESTADO.idServicioFlujo = GTCLIENTESSERVICIOS.sec AND GTFLUJOESTADO.idReceptor = " + idUsuario + "))";
            if (tipoUsuario == 14 || tipoUsuario == 6 || tipoUsuario == 16)
                return " AND GTCLIENTESSERVICIOS.estado IN ('PROCESADO','COTIZACION')";
            if (tipoUsuario == 15)
                return " AND (GTCLIENTESSERVICIOS.asignacionUsuario = " + idUsuario + " OR EXISTS (SELECT 1 FROM GTFLUJOESTADO WHERE GTFLUJOESTADO.idServicioFlujo = GTCLIENTESSERVICIOS.sec AND GTFLUJOESTADO.idReceptor = " + idUsuario + "))";
            return " AND GTCLIENTESSERVICIOS.asignacionUsuario = " + idUsuario;
        }

        private void CargarResumen(DataTable cotizaciones)
        {
            lblTotal.Text = cotizaciones.Rows.Count.ToString();
            lblBorrador.Text = ContarEstado(cotizaciones, "BORRADOR").ToString();
            lblPendiente.Text = ContarEstado(cotizaciones, "PENDIENTE").ToString();
            lblAceptada.Text = ContarEstado(cotizaciones, "APROBADO").ToString();
            lblRechazada.Text = (ContarEstado(cotizaciones, "RECHAZADO") + ContarEstado(cotizaciones, "RECHAZADA")).ToString();
            lblConvertida.Text = ContarEstado(cotizaciones, "CONVERTIDA").ToString();
        }

        private int ContarEstado(DataTable cotizaciones, string estado)
        {
            int total = 0;
            foreach (DataRow fila in cotizaciones.Rows)
            {
                if (string.Equals(Convert.ToString(fila["Estado"]), estado, StringComparison.OrdinalIgnoreCase))
                    total++;
            }
            return total;
        }

        protected void btnBuscar_Click(object sender, EventArgs e)
        {
            grdCotizaciones.PageIndex = 0;
            CargarCotizaciones();
            LimpiarDetalle();
        }

        protected void btnLimpiar_Click(object sender, EventArgs e)
        {
            ddlEstado.SelectedIndex = 0;
            ddlServicio.SelectedIndex = 0;
            txtDesde.Clear();
            txtHasta.Clear();
            txtBuscar.Text = string.Empty;
            grdCotizaciones.PageIndex = 0;
            CargarCotizaciones();
            LimpiarDetalle();
        }

        protected void grdCotizaciones_PageIndexChanging(object sender, GridViewPageEventArgs e)
        {
            grdCotizaciones.PageIndex = e.NewPageIndex;
            CargarCotizaciones();
        }

        protected void grdCotizaciones_RowCommand(object sender, GridViewCommandEventArgs e)
        {
            int id;
            if (!int.TryParse(Convert.ToString(e.CommandArgument), out id) || id <= 0)
                return;

            if (e.CommandName == "Detalle")
            {
                CargarDetalle(id);
                return;
            }

            if (e.CommandName == "CrearVenta")
            {
                if (!CotizacionPuedeConvertirse(id))
                {
                    CargarCotizaciones();
                    ClientScript.RegisterStartupScript(GetType(), "cotizacionNoDisponible",
                        "alert('La cotización ya fue convertida o ya no está aprobada.');", true);
                    return;
                }

                Response.Redirect("~/GestionTributaria/GTVENTAS.aspx?modo=VENTA&cotizacionId=" + id, false);
                Context.ApplicationInstance.CompleteRequest();
                return;
            }

            if (e.CommandName == "EnviarAprobacion")
            {
                if (!CotizacionPuedeEnviarse(id))
                {
                    CargarCotizaciones();
                    ClientScript.RegisterStartupScript(GetType(), "cotizacionNoEnviada",
                        "alert('La cotización ya no está en borrador o no tiene permiso para enviarla.');", true);
                    return;
                }

                int serviciosEnviados = EnviarCotizacionAprobacion(id);
                CargarCotizaciones();
                LimpiarDetalle();
                string mensaje = serviciosEnviados > 0
                    ? "Cotización enviada a Análisis con " + serviciosEnviados + " servicio(s)."
                    : "No fue posible enviar la cotización a aprobación.";
                ClientScript.RegisterStartupScript(GetType(), "cotizacionEnviada",
                    "alert('" + mensaje.Replace("'", "\\'") + "');", true);
            }
        }

        private bool CotizacionPuedeEnviarse(int id)
        {
            List<SqlParameter> parametros = new List<SqlParameter>();
            parametros.Add(new SqlParameter("@id", id));
            DataTable resultado = Consultar(
                ConsultaCotizaciones(CondicionPermiso() + " AND GTCLIENTESSERVICIOS.sec = @id"),
                parametros.ToArray());
            return resultado.Rows.Count == 1 && PuedeEnviar(resultado.Rows[0]["Estado"]);
        }

        private int EnviarCotizacionAprobacion(int id)
        {
            using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                Datos.GTCLIENTESSERVICIOS origen = db.GTCLIENTESSERVICIOS.FirstOrDefault(a => a.sec == id);
                if (origen == null || string.IsNullOrWhiteSpace(origen.NumCotizacion))
                    return 0;

                List<Datos.GTCLIENTESSERVICIOS> servicios = db.GTCLIENTESSERVICIOS
                    .Where(a => a.idCliente == origen.idCliente &&
                                a.NumCotizacion == origen.NumCotizacion &&
                                a.estado == "COTIZACION" &&
                                a.estadoEliminado != "SI")
                    .ToList()
                    .Where(a => EsEstadoBorrador(a.estadoAprobado))
                    .ToList();
                if (servicios.Count == 0)
                    return 0;

                List<int> receptores = db.Usuario
                    .Where(a => (a.tipoUsuario == 4 || a.tipoUsuario == 10) && a.usu_estado == "A")
                    .Select(a => a.usu_secuencial)
                    .ToList();
                int idEmisor = Convert.ToInt32(Session["userId"]);
                string cliente = db.CLIENTES
                    .Where(a => a.codCliente == origen.idCliente)
                    .Select(a => a.nombreRazonSocial)
                    .FirstOrDefault() ?? "Sin cliente";

                foreach (Datos.GTCLIENTESSERVICIOS servicio in servicios)
                {
                    servicio.estadoAprobado = "PENDIENTE";
                    servicio.aprobacion = "NO AUTORIZADO";
                    string mensaje = "Cotización pendiente de aprobación, Cliente: " + cliente +
                        " valor: " + servicio.total.GetValueOrDefault().ToString("0.00");

                    foreach (int idReceptor in receptores)
                    {
                        Datos.GTFLUJOESTADO flujo = db.GTFLUJOESTADO.FirstOrDefault(a =>
                            a.idServicioFlujo == servicio.sec &&
                            a.idReceptor == idReceptor &&
                            a.origen == "VENTAS");
                        if (flujo == null)
                        {
                            flujo = new Datos.GTFLUJOESTADO();
                            db.GTFLUJOESTADO.Add(flujo);
                        }

                        flujo.mensajeEmisor = mensaje;
                        flujo.fechaEmisor = DateTime.Today;
                        flujo.idEstadoProceso = 0;
                        flujo.idEmisor = idEmisor;
                        flujo.idReceptor = idReceptor;
                        flujo.estado = "PENDIENTE";
                        flujo.idServicioFlujo = servicio.sec;
                        flujo.origen = "VENTAS";
                        flujo.respuestaLeido = false;
                        flujo.EmisorLeido = false;
                        flujo.atendido = false;
                    }
                }

                db.SaveChanges();
                return servicios.Count;
            }
        }

        private bool EsEstadoBorrador(string estado)
        {
            string normalizado = (estado ?? string.Empty).Trim().ToUpperInvariant();
            return normalizado == "BORRADOR" || normalizado == "GENERADA" || normalizado == "ESPERA";
        }

        private bool CotizacionPuedeConvertirse(int id)
        {
            List<SqlParameter> parametros = new List<SqlParameter>();
            parametros.Add(new SqlParameter("@id", id));
            DataTable resultado = Consultar(
                ConsultaCotizaciones(CondicionPermiso() + " AND GTCLIENTESSERVICIOS.sec = @id"),
                parametros.ToArray());
            return resultado.Rows.Count == 1 && PuedeConvertir(resultado.Rows[0]["Estado"]);
        }

        private void CargarDetalle(int id)
        {
            List<SqlParameter> parametros = new List<SqlParameter>();
            parametros.Add(new SqlParameter("@id", id));
            string consulta = ConsultaCotizaciones(CondicionPermiso() + " AND GTCLIENTESSERVICIOS.sec = @id");
            DataTable detalle = Consultar(consulta, parametros.ToArray());
            if (detalle.Rows.Count == 0)
            {
                LimpiarDetalle();
                return;
            }

            DataRow fila = detalle.Rows[0];
            lblDetalleNumero.Text = Convert.ToString(fila["NumCotizacion"]);
            lblDetalleCliente.Text = Convert.ToString(fila["Cliente"]);
            lblDetalleServicio.Text = Convert.ToString(fila["Servicio"]);
            lblDetalleEstado.Text = EstadoLegible(fila["Estado"]);
            lblDetalleVendedor.Text = Convert.ToString(fila["Vendedor"]);
            lblDetalleFecha.Text = Convert.ToString(fila["Fecha"]);
            lblDetalleDescripcion.Text = Convert.ToString(fila["Detalle"]);
            lblDetalleTotal.Text = FormatearValor(fila["Total"]);
            pnlSinDetalle.Visible = false;
            pnlDatosDetalle.Visible = true;
        }

        private void LimpiarDetalle()
        {
            pnlSinDetalle.Visible = true;
            pnlDatosDetalle.Visible = false;
        }

        private DataTable Consultar(string consulta, SqlParameter[] parametros)
        {
            Clases.sqlMetodos sql = new Clases.sqlMetodos();
            DataSet resultado = sql.EjecutarConsulta(consulta, parametros);
            return resultado != null && resultado.Tables.Count > 0 ? resultado.Tables[0] : new DataTable();
        }

        protected string EstadoLegible(object valor)
        {
            string estado = Convert.ToString(valor).Trim();
            if (string.Equals(estado, "APROBADO", StringComparison.OrdinalIgnoreCase)) return "Aceptada";
            if (string.Equals(estado, "ACEPTADO", StringComparison.OrdinalIgnoreCase) || string.Equals(estado, "ACEPTADA", StringComparison.OrdinalIgnoreCase)) return "Aceptada";
            if (string.Equals(estado, "RECHAZADO", StringComparison.OrdinalIgnoreCase)) return "Rechazada";
            if (string.Equals(estado, "PENDIENTE", StringComparison.OrdinalIgnoreCase)) return "Pendiente";
            if (string.Equals(estado, "CONVERTIDA", StringComparison.OrdinalIgnoreCase)) return "Convertida a venta";
            if (string.Equals(estado, "BORRADOR", StringComparison.OrdinalIgnoreCase) || string.Equals(estado, "GENERADA", StringComparison.OrdinalIgnoreCase) || string.Equals(estado, "ESPERA", StringComparison.OrdinalIgnoreCase)) return "Borrador";
            if (string.IsNullOrEmpty(estado)) return "Generada";
            return CultureInfo.CurrentCulture.TextInfo.ToTitleCase(estado.ToLowerInvariant());
        }

        protected string EstadoCss(object valor)
        {
            string estado = Convert.ToString(valor).ToUpperInvariant();
            if (estado == "APROBADO") return "state state-accepted";
            if (estado == "RECHAZADO" || estado == "RECHAZADA") return "state state-rejected";
            if (estado == "PENDIENTE") return "state state-pending";
            if (estado == "BORRADOR" || estado == "GENERADA") return "state state-draft";
            if (estado == "CONVERTIDA") return "state state-converted";
            return "state";
        }

        protected bool PuedeConvertir(object valor)
        {
            string estado = Convert.ToString(valor).Trim().ToUpperInvariant();
            return estado == "APROBADO" || estado == "ACEPTADO" || estado == "ACEPTADA";
        }

        protected bool PuedeEnviar(object valor)
        {
            return EsEstadoBorrador(Convert.ToString(valor));
        }

        protected string FormatearValor(object valor)
        {
            decimal total;
            return decimal.TryParse(Convert.ToString(valor), out total) ? total.ToString("C2") : "$0.00";
        }
    }
}
