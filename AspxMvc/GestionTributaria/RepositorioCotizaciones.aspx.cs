using System;
using System.Data;
using System.Data.SqlClient;
using System.Globalization;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.UI.WebControls;
using AspxMvc.Clases;

namespace AspxMvc.GestionTributaria
{
    public partial class RepositorioCotizaciones : System.Web.UI.Page
    {
        protected void Page_Load(object sender, EventArgs e)
        {
            Response.Cache.SetCacheability(HttpCacheability.NoCache);
            Response.Cache.SetNoStore();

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
            string filtros = string.Empty;
            string estado = (ddlEstado.SelectedValue ?? string.Empty).Trim();
            if (!string.IsNullOrEmpty(estado))
            {
                filtros += " AND Cotizaciones.Estado = @estado";
                parametros.Add(new SqlParameter("@estado", estado.ToUpperInvariant()));
            }

            int servicio;
            if (int.TryParse(ddlServicio.SelectedValue, out servicio) && servicio > 0)
            {
                filtros += " AND Cotizaciones.IdServicio = @idServicio";
                parametros.Add(new SqlParameter("@idServicio", servicio));
            }

            DateTime desde;
            if (DateTime.TryParseExact(txtDesde.Text, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out desde))
            {
                filtros += " AND Cotizaciones.FechaRegistro >= @fechaDesde";
                parametros.Add(new SqlParameter("@fechaDesde", SqlDbType.DateTime2) { Value = desde });
            }

            DateTime hasta;
            if (DateTime.TryParseExact(txtHasta.Text, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out hasta)
                && hasta < DateTime.MaxValue.Date)
            {
                filtros += " AND Cotizaciones.FechaRegistro < @fechaHasta";
                parametros.Add(new SqlParameter("@fechaHasta", SqlDbType.DateTime2) { Value = hasta.AddDays(1) });
            }

            string texto = (txtBuscar.Text ?? string.Empty).Trim();
            if (!string.IsNullOrEmpty(texto))
            {
                filtros += " AND (Cotizaciones.NumCotizacion LIKE @texto OR Cotizaciones.Cliente LIKE @texto OR Cotizaciones.Servicio LIKE @texto)";
                parametros.Add(new SqlParameter("@texto", "%" + texto + "%"));
            }
            return filtros;
        }

        private string ConsultaCotizaciones(string filtrosExternos, bool incluirSoloMcSinEnlace = true)
        {
            bool tieneMc = false;
            try { tieneMc = new CotizadorManejoContableRepository().TablasInstaladas(); }
            catch { tieneMc = false; }

            string selectClientesServicios = @"SELECT GTCLIENTESSERVICIOS.sec AS Id,
                    GTCLIENTESSERVICIOS.idCliente AS IdCliente,
                    ISNULL(GTCLIENTESSERVICIOS.NumCotizacion,'') AS NumCotizacion,
                    " + (tieneMc
                        ? "COALESCE(NULLIF(LTRIM(RTRIM(CLIENTES.nombreRazonSocial)),''), NULLIF(LTRIM(RTRIM(mc.NombreClienteSnapshot)),''), 'Sin cliente')"
                        : "ISNULL(NULLIF(LTRIM(RTRIM(CLIENTES.nombreRazonSocial)),''),'Sin cliente')") + @" AS Cliente,
                    GTCLIENTESSERVICIOS.idServicio AS IdServicio,
                    ISNULL(GTSERVICIOS.descripcion,'Sin servicio') AS Servicio,
                    " + ExpresionEstadoCotizacion() + @" AS Estado,
                    ISNULL(GTCLIENTESSERVICIOS.total,0) AS Total,
                    ISNULL(COALESCE(VENDEDOR.nombre, UsuarioVendedor.usu_nombre),'Sin asignar') AS Vendedor,
                    GTCLIENTESSERVICIOS.fechaRegistro AS FechaRegistro,
                    CONVERT(varchar(10), GTCLIENTESSERVICIOS.fechaRegistro, 103) AS Fecha,
                    ISNULL(GTCLIENTESSERVICIOS.Detalle,'') AS Detalle
                FROM GTCLIENTESSERVICIOS
                LEFT JOIN CLIENTES ON GTCLIENTESSERVICIOS.idCliente = CLIENTES.codCliente
                LEFT JOIN GTSERVICIOS ON GTCLIENTESSERVICIOS.idServicio = GTSERVICIOS.idServicio
                " + (tieneMc ? "LEFT JOIN dbo.GTCOTIZACION_MANEJO_CONTABLE mc ON mc.CotizacionServicioSec = GTCLIENTESSERVICIOS.sec" : string.Empty) + @"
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
                  ) " + CondicionPermiso();

            string unionMc = string.Empty;
            if (tieneMc && incluirSoloMcSinEnlace)
            {
                unionMc = @"
                UNION ALL
                SELECT -mc.Id AS Id,
                    mc.IdCliente AS IdCliente,
                    ISNULL(mc.NumCotizacion,'') AS NumCotizacion,
                    COALESCE(NULLIF(LTRIM(RTRIM(c.nombreRazonSocial)),''), NULLIF(LTRIM(RTRIM(mc.NombreClienteSnapshot)),''), 'Sin cliente') AS Cliente,
                    ISNULL(srv.idServicio, 88) AS IdServicio,
                    ISNULL(srv.descripcion, 'CONTABILIDAD') AS Servicio,
                    CASE
                        WHEN UPPER(LTRIM(RTRIM(ISNULL(mc.Estado,'')))) = 'CONVERTIDA' THEN 'CONVERTIDA'
                        WHEN UPPER(LTRIM(RTRIM(ISNULL(mc.Estado,'')))) = 'RECHAZADA' THEN 'RECHAZADA'
                        ELSE 'REGISTRADA'
                    END AS Estado,
                    ISNULL(mc.HonorarioMensualSugerido, 0) AS Total,
                    ISNULL(NULLIF(LTRIM(RTRIM(mc.NombreUsuarioRegistro)),''), ISNULL(u.usu_nombre, 'Sin asignar')) AS Vendedor,
                    mc.FechaRegistro AS FechaRegistro,
                    CONVERT(varchar(10), mc.FechaRegistro, 103) AS Fecha,
                    'Manejo Contable (' + ISNULL(mc.Modalidad,'') + ') | ' + ISNULL(mc.TipoEmpresa,'') + ' | ' + CONVERT(varchar(20), CONVERT(decimal(10,2), ISNULL(mc.TotalHoras,0))) + ' h/mes | Honorario: $' + CONVERT(varchar(20), CONVERT(decimal(14,2), ISNULL(mc.HonorarioMensualSugerido,0))) AS Detalle
                FROM dbo.GTCOTIZACION_MANEJO_CONTABLE mc
                LEFT JOIN CLIENTES c ON mc.IdCliente = c.codCliente
                LEFT JOIN Usuario u ON mc.IdUsuarioRegistro = u.usu_secuencial
                OUTER APPLY (
                    SELECT TOP (1) s.idServicio, s.descripcion
                    FROM dbo.GTSERVICIOS s
                    WHERE s.idServicio = 88 OR UPPER(s.descripcion) = 'CONTABILIDAD'
                    ORDER BY CASE WHEN s.idServicio = 88 THEN 0 ELSE 1 END
                ) srv
                WHERE mc.CotizacionServicioSec IS NULL
                  AND NOT EXISTS (
                      SELECT 1
                      FROM dbo.GTCLIENTESSERVICIOS cs
                      WHERE cs.NumCotizacion = mc.NumCotizacion
                        AND ISNULL(cs.estadoEliminado,'NO') <> 'SI'
                  ) " + CondicionPermisoMc();
            }

            return @"SELECT * FROM (" + selectClientesServicios + unionMc + @") AS Cotizaciones
                WHERE 1=1 " + filtrosExternos + @"
                ORDER BY Cotizaciones.FechaRegistro DESC, ABS(Cotizaciones.Id) DESC";
        }

        private string CondicionPermisoMc()
        {
            int idUsuario = Convert.ToInt32(Session["userId"]);
            int tipoUsuario = Convert.ToInt32(Session["tipouser"]);
            if (tipoUsuario == 1 || tipoUsuario == 7 || tipoUsuario == 13 || tipoUsuario == 4 || tipoUsuario == 10 || tipoUsuario == 14 || tipoUsuario == 6 || tipoUsuario == 16)
                return string.Empty;
            if (tipoUsuario == 2 || tipoUsuario == 3)
                return " AND (mc.IdUsuarioRegistro = " + idUsuario + " OR c.idVendedor = " + idUsuario + " OR c.idVendedor IN (SELECT sec FROM VENDEDOR WHERE idUsuario = " + idUsuario + "))";
            if (tipoUsuario == 5 || tipoUsuario == 8)
                return " AND (c.idEjecutivoCuenta = " + idUsuario + " OR mc.IdUsuarioRegistro = " + idUsuario + ")";
            return " AND mc.IdUsuarioRegistro = " + idUsuario;
        }

        private string ExpresionEstadoCotizacion()
        {
            return @"CASE
                WHEN ISNULL(GTCLIENTESSERVICIOS.vendido,0)=1
                  OR UPPER(LTRIM(RTRIM(ISNULL(GTCLIENTESSERVICIOS.estadoAprobado,''))))='CONVERTIDA'
                  OR UPPER(LTRIM(RTRIM(ISNULL(GTCLIENTESSERVICIOS.aprobacion,'')))) LIKE 'CONVERTIDA%'
                  OR (COL_LENGTH('dbo.GTCLIENTESSERVICIOS','CotizacionOrigenId') IS NOT NULL AND EXISTS (
                      SELECT 1 FROM dbo.GTCLIENTESSERVICIOS v
                      WHERE v.CotizacionOrigenId = GTCLIENTESSERVICIOS.sec
                        AND ISNULL(v.estadoEliminado,'NO')<>'SI'
                        AND UPPER(LTRIM(RTRIM(ISNULL(v.estado,'')))) NOT IN ('COTIZACION','INCOMPLETA','ELIMINADO')
                  )) THEN 'CONVERTIDA'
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
            if (!int.TryParse(Convert.ToString(e.CommandArgument), out id) || id == 0)
                return;

            if (e.CommandName == "Detalle")
            {
                CargarDetalle(id);
                return;
            }

            if (e.CommandName == "CrearVenta")
            {
                if (id > 0 && !CotizacionPuedeConvertirse(id, true))
                {
                    CargarCotizaciones();
                    ClientScript.RegisterStartupScript(GetType(), "cotizacionNoDisponible",
                        "Swal.fire({icon:'info',title:'Cotización convertida',text:'Esta cotización ya fue convertida a venta.'});", true);
                    return;
                }

                if (id < 0 || CotizacionEsClienteTemporal(id))
                {
                    string urlCliente = ResolveUrl("~/Mantenimientos/Clientes.aspx?desdeCotizacionMc=" + id);
                    ClientScript.RegisterStartupScript(GetType(), "cotizacionClienteTemporal",
                        "Swal.fire({icon:'info',title:'Cliente sin registro maestro',text:'Esta cotización pertenece a un cliente temporal sin ficha en Clientes. Registre primero al cliente para generar la venta.',showCancelButton:true,confirmButtonText:'Registrar cliente',cancelButtonText:'Cancelar'}).then(function(r){if(r.isConfirmed){window.location.href='" + urlCliente + "';}});", true);
                    return;
                }

                if (!CotizacionPuedeConvertirse(id, false))
                {
                    CargarCotizaciones();
                    ClientScript.RegisterStartupScript(GetType(), "cotizacionNoDisponible",
                        "Swal.fire({icon:'info',title:'Cotización convertida',text:'Esta cotización ya fue convertida a venta.'});", true);
                    return;
                }

                Response.Redirect("~/GestionTributaria/GTVENTAS.aspx?modo=VENTA&cotizacionId=" + id, false);
                Context.ApplicationInstance.CompleteRequest();
                return;
            }

        }

        private bool CotizacionEsClienteTemporal(int id)
        {
            if (id < 0) return true;
            List<SqlParameter> parametros = new List<SqlParameter>();
            parametros.Add(new SqlParameter("@id", id));
            DataTable resultado = Consultar(
                ConsultaCotizaciones(" AND Cotizaciones.Id = @id", false),
                parametros.ToArray());
            if (resultado.Rows.Count != 1) return false;
            int idCliente = 0;
            int.TryParse(Convert.ToString(resultado.Rows[0]["IdCliente"]), out idCliente);
            return idCliente <= 0;
        }

        private bool CotizacionPuedeConvertirse(int id, bool permitirSinCliente)
        {
            if (id <= 0) return false;
            List<SqlParameter> parametros = new List<SqlParameter>();
            parametros.Add(new SqlParameter("@id", id));
            string filtroCliente = permitirSinCliente ? string.Empty : " AND ISNULL(Cotizaciones.IdCliente, 0) > 0";
            DataTable resultado = Consultar(
                ConsultaCotizaciones(" AND Cotizaciones.Id = @id" + filtroCliente, false),
                parametros.ToArray());
            return resultado.Rows.Count == 1 && PuedeConvertir(resultado.Rows[0]["Estado"]);
        }

        private void CargarDetalle(int id)
        {
            List<SqlParameter> parametros = new List<SqlParameter>();
            parametros.Add(new SqlParameter("@id", id));
            string consulta = ConsultaCotizaciones(" AND Cotizaciones.Id = @id");
            DataTable detalle = Consultar(consulta, parametros.ToArray());
            if (detalle.Rows.Count == 0)
            {
                LimpiarDetalle();
                return;
            }

            DataRow fila = detalle.Rows[0];
            string numCotizacion = Convert.ToString(fila["NumCotizacion"]);

            CotizacionMcDetalleGuardadoDto detalleMc = null;
            try
            {
                int tipoUsuario = Convert.ToInt32(Session["tipouser"]);
                detalleMc = new CotizadorManejoContableService()
                    .ObtenerDetalleGuardadoPorRepositorio(id, numCotizacion, tipoUsuario);
            }
            catch
            {
                detalleMc = null;
            }

            if (detalleMc != null && detalleMc.Solicitud != null && detalleMc.Resultado != null)
            {
                CargarDetalleManejoContable(id, fila, detalleMc);
                return;
            }

            pnlDetalleMc.Visible = false;
            lblDetalleNumero.Text = Server.HtmlEncode(numCotizacion);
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

        private void CargarDetalleManejoContable(int cotizacionServicioSec, DataRow filaRepo, CotizacionMcDetalleGuardadoDto detalleMc)
        {
            pnlDetalle.Visible = false;

            var sol = detalleMc.Solicitud;
            var res = detalleMc.Resultado;
            string numero = string.IsNullOrWhiteSpace(detalleMc.NumCotizacion)
                ? Convert.ToString(filaRepo["NumCotizacion"])
                : detalleMc.NumCotizacion;
            object estadoRepo = filaRepo["Estado"];
            string estadoLegible = EstadoLegible(estadoRepo);

            lblMcNumeroHeader.Text = Server.HtmlEncode(numero);
            lblMcEstadoHeader.Text = estadoLegible;
            lblMcEstadoHeader.CssClass = EstadoCss(estadoRepo);

            lnkDescargarPdfMc.NavigateUrl = "~/GestionTributaria/CotizadorManejoContablePdf.ashx?cotizacionServicioSec="
                + cotizacionServicioSec
                + "&numCotizacion=" + HttpUtility.UrlEncode(numero ?? string.Empty);

            lblMcNumero.Text = Server.HtmlEncode(numero);
            lblMcFecha.Text = detalleMc.FechaRegistro.ToString("dd/MM/yyyy HH:mm", CultureInfo.InvariantCulture);
            lblMcEstadoTexto.Text = Server.HtmlEncode(estadoLegible);
            string vendedor = Convert.ToString(filaRepo["Vendedor"]);
            if (string.IsNullOrWhiteSpace(vendedor) || vendedor == "Sin asignar")
                vendedor = string.IsNullOrWhiteSpace(detalleMc.UsuarioRegistro) ? "Sin asignar" : detalleMc.UsuarioRegistro;
            lblMcVendedor.Text = Server.HtmlEncode(vendedor);
            lblMcPeriodo.Text = Server.HtmlEncode(string.IsNullOrWhiteSpace(sol.PeriodoCotizacion) ? "Mensual" : sol.PeriodoCotizacion);
            lblMcModalidad.Text = Server.HtmlEncode(
                string.Equals(res.Modalidad, ModalidadesManejoContable.Supervision, StringComparison.OrdinalIgnoreCase)
                    ? "Manejo Contable con Supervisión"
                    : "Manejo Contable Integral");

            lblMcCliente.Text = Server.HtmlEncode(string.IsNullOrWhiteSpace(sol.NombreCliente) ? Convert.ToString(filaRepo["Cliente"]) : sol.NombreCliente);
            lblMcRuc.Text = Server.HtmlEncode(string.IsNullOrWhiteSpace(sol.Ruc) ? "No especificado" : sol.Ruc);
            lblMcTipoEmpresa.Text = Server.HtmlEncode(string.Equals(res.TipoEmpresa, "BIENES", StringComparison.OrdinalIgnoreCase) ? "Bienes" : "Servicios");
            lblMcAgenteRetencion.Text = res.EsAgenteRetencion ? "Sí" : "No";
            lblMcParametrosOperativos.Text = string.Format(
                CultureInfo.InvariantCulture,
                "{0} empl. · {1} ctas. · {2} suc.",
                sol.NumeroEmpleados, sol.NumeroCuentasBancarias, sol.NumeroSucursales);

            lblMcHonorario.Text = res.HonorarioMensualSugerido.ToString("C2", CultureInfo.GetCultureInfo("en-US"));
            lblMcTotalHoras.Text = string.Format(CultureInfo.InvariantCulture, "{0:0.00} h/mes", res.TotalHoras);
            lblMcTotalCotizacion.Text = FormatearValor(filaRepo["Total"]);

            var opsActivas = (res.Operaciones ?? new List<OperacionCalculadaMcDto>())
                .Where(o => o.CantidadMensual > 0)
                .ToList();
            rptMcOperaciones.Visible = opsActivas.Count > 0;
            pnlMcSinOperaciones.Visible = opsActivas.Count == 0;
            rptMcOperaciones.DataSource = opsActivas;
            rptMcOperaciones.DataBind();

            lblMcObservaciones.Text = Server.HtmlEncode(
                string.IsNullOrWhiteSpace(sol.Observaciones)
                    ? "Sin observaciones registradas."
                    : sol.Observaciones.Trim());

            pnlDetalleMc.Visible = true;
        }

        protected void btnVolverRepositorio_Click(object sender, EventArgs e)
        {
            LimpiarDetalle();
        }

        private void LimpiarDetalle()
        {
            pnlDetalle.Visible = false;
            pnlDetalleMc.Visible = false;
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
