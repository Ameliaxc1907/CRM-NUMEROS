using System;
using System.Data;
using System.Data.SqlClient;
using System.Globalization;
using System.Collections.Generic;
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
            if (grdCotizaciones.HeaderRow != null)
                grdCotizaciones.HeaderRow.TableSection = TableRowSection.TableHeader;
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

            DateTime desde;
            if (DateTime.TryParseExact(txtDesde.Text, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out desde))
            {
                filtros += " AND GTCLIENTESSERVICIOS.fechaRegistro >= @fechaDesde";
                parametros.Add(new SqlParameter("@fechaDesde", SqlDbType.DateTime2) { Value = desde });
            }

            DateTime hasta;
            if (DateTime.TryParseExact(txtHasta.Text, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out hasta)
                && hasta < DateTime.MaxValue.Date)
            {
                filtros += " AND GTCLIENTESSERVICIOS.fechaRegistro < @fechaHasta";
                parametros.Add(new SqlParameter("@fechaHasta", SqlDbType.DateTime2) { Value = hasta.AddDays(1) });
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
                OUTER APPLY (
                    SELECT TOP (1) v.nombre FROM VENDEDOR v
                    WHERE GTCLIENTESSERVICIOS.idVendedor1 = v.sec OR GTCLIENTESSERVICIOS.idVendedor1 = v.idUsuario
                    ORDER BY CASE WHEN GTCLIENTESSERVICIOS.idVendedor1 = v.sec THEN 0 ELSE 1 END, v.sec
                ) VENDEDOR
                LEFT JOIN Usuario UsuarioVendedor ON GTCLIENTESSERVICIOS.idUser = UsuarioVendedor.usu_secuencial
                WHERE ISNULL(GTCLIENTESSERVICIOS.estado,'') <> 'ELIMINADO'
                  AND ISNULL(GTCLIENTESSERVICIOS.estadoEliminado,'NO') <> 'SI'
                  AND NULLIF(LTRIM(RTRIM(GTCLIENTESSERVICIOS.NumCotizacion)),'') IS NOT NULL
                  AND UPPER(LTRIM(RTRIM(ISNULL(GTCLIENTESSERVICIOS.estado,'')))) = 'COTIZACION'
                  AND NOT EXISTS (
                      SELECT 1
                      FROM dbo.GTORDENESDEVOLUCIONES od WITH (NOLOCK)
                      WHERE od.VentaId = GTCLIENTESSERVICIOS.sec
                  ) " + filtros + @"
                ORDER BY GTCLIENTESSERVICIOS.sec DESC";
        }

        private string ExpresionEstadoCotizacion()
        {
            return @"CASE
                WHEN ISNULL(GTCLIENTESSERVICIOS.vendido,0)=1
                  OR UPPER(LTRIM(RTRIM(ISNULL(GTCLIENTESSERVICIOS.estadoAprobado,''))))='CONVERTIDA'
                  OR UPPER(LTRIM(RTRIM(ISNULL(GTCLIENTESSERVICIOS.aprobacion,'')))) LIKE 'CONVERTIDA%' THEN 'CONVERTIDA'
                WHEN UPPER(LTRIM(RTRIM(ISNULL(GTCLIENTESSERVICIOS.estadoAprobado,'')))) = 'RECHAZADO'
                  OR UPPER(LTRIM(RTRIM(ISNULL(GTCLIENTESSERVICIOS.aprobacion,'')))) LIKE 'RECHAZAD%' THEN 'RECHAZADA'
                ELSE 'REGISTRADA'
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
                return string.Empty;
            if (tipoUsuario == 14 || tipoUsuario == 6 || tipoUsuario == 16)
                return " AND GTCLIENTESSERVICIOS.estado IN ('PROCESADO','COTIZACION')";
            if (tipoUsuario == 15)
                return " AND (GTCLIENTESSERVICIOS.asignacionUsuario = " + idUsuario + " OR EXISTS (SELECT 1 FROM GTFLUJOESTADO WHERE GTFLUJOESTADO.idServicioFlujo = GTCLIENTESSERVICIOS.sec AND GTFLUJOESTADO.idReceptor = " + idUsuario + "))";
            return " AND GTCLIENTESSERVICIOS.asignacionUsuario = " + idUsuario;
        }

        private void CargarResumen(DataTable cotizaciones)
        {
            lblTotal.Text = cotizaciones.Rows.Count.ToString();
            lblConvertida.Text = ContarEstado(cotizaciones, "CONVERTIDA").ToString();
            lblBorrador.Text = ContarEstado(cotizaciones, "REGISTRADA").ToString();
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
            txtDesde.Text = string.Empty;
            txtHasta.Text = string.Empty;
            txtBuscar.Text = string.Empty;
            grdCotizaciones.PageIndex = 0;
            CargarCotizaciones();
            LimpiarDetalle();
        }

        protected void grdCotizaciones_PageIndexChanging(object sender, GridViewPageEventArgs e)
        {
            grdCotizaciones.PageIndex = e.NewPageIndex;
            CargarCotizaciones();
            LimpiarDetalle();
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
                        "Swal.fire({icon:'info',text:'La cotización ya fue convertida o no está disponible.'});", true);
                    return;
                }

                Response.Redirect("~/GestionTributaria/GTVENTAS.aspx?modo=VENTA&cotizacionId=" + id, false);
                Context.ApplicationInstance.CompleteRequest();
                return;
            }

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
            lblDetalleNumero.Text = Server.HtmlEncode(Convert.ToString(fila["NumCotizacion"]));
            lblDetalleCliente.Text = Server.HtmlEncode(Convert.ToString(fila["Cliente"]));
            lblDetalleServicio.Text = Server.HtmlEncode(Convert.ToString(fila["Servicio"]));
            lblDetalleEstado.Text = EstadoLegible(fila["Estado"]);
            lblDetalleEstado.CssClass = EstadoCss(fila["Estado"]);
            lblDetalleVendedor.Text = Server.HtmlEncode(Convert.ToString(fila["Vendedor"]));
            lblDetalleFecha.Text = Convert.ToString(fila["Fecha"]);
            lblDetalleDescripcion.Text = Server.HtmlEncode(Convert.ToString(fila["Detalle"]));
            lblDetalleTotal.Text = FormatearValor(fila["Total"]);
            pnlDetalle.Visible = true;
        }

        private void LimpiarDetalle()
        {
            pnlDetalle.Visible = false;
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
            if (string.Equals(estado, "REGISTRADA", StringComparison.OrdinalIgnoreCase)) return "Registrada";
            if (string.Equals(estado, "CONVERTIDA", StringComparison.OrdinalIgnoreCase)) return "Convertida a venta";
            if (string.Equals(estado, "BORRADOR", StringComparison.OrdinalIgnoreCase) || string.Equals(estado, "GENERADA", StringComparison.OrdinalIgnoreCase) || string.Equals(estado, "ESPERA", StringComparison.OrdinalIgnoreCase)) return "Borrador";
            if (string.IsNullOrEmpty(estado)) return "Generada";
            return CultureInfo.CurrentCulture.TextInfo.ToTitleCase(estado.ToLowerInvariant());
        }

        protected string EstadoCss(object valor)
        {
            string estado = Convert.ToString(valor).ToUpperInvariant();
            if (estado == "CONVERTIDA") return "quote-state quote-state--converted";
            if (estado == "RECHAZADA") return "quote-state quote-state--rejected";
            return "quote-state";
        }

        protected bool PuedeConvertir(object valor)
        {
            string estado = Convert.ToString(valor).Trim().ToUpperInvariant();
            return estado == "REGISTRADA";
        }

        protected string FormatearValor(object valor)
        {
            decimal total;
            return decimal.TryParse(Convert.ToString(valor), out total) ? total.ToString("C2") : "$0.00";
        }
    }
}
