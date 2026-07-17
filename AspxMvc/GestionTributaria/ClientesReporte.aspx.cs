using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Web;
using System.Web.UI;
using System.Web.UI.WebControls;
using Telerik.Web.UI;

namespace AspxMvc.GestionTributaria
{
    public partial class ClientesReporte : System.Web.UI.Page
    {
        protected void Page_Load(object sender, EventArgs e)
        {
            if (Page.IsPostBack == false)
            {
                cargaGrid();
                cargaPeriodicidad();
                cargaAsesor();
                cargaPuntoVenta();
            }
        }
      
        void cargaPeriodicidad()
        {
            Clases.sqlMetodos sql = new Clases.sqlMetodos();
            ddlPeriodicidad.DataSource = sql.EjecutarConsulta("select idPeriodicidad, descripcion from gtIvaPeriodicidad order by descripcion", null).Tables[0];
            ddlPeriodicidad.DataValueField = "idPeriodicidad";
            ddlPeriodicidad.DataTextField = "descripcion";
            ddlPeriodicidad.DataBind();
            ddlPeriodicidad.Items.Insert(0, "Seleccione Periodicidad");
        }
        void cargaAsesor()
        {
            Clases.sqlMetodos sql = new Clases.sqlMetodos();
            ddlAsesor .DataSource = sql.EjecutarConsulta("select sec, nombre from vendedor order by nombre", null).Tables[0];
            ddlAsesor.DataValueField = "sec";
            ddlAsesor.DataTextField = "nombre";
            ddlAsesor.DataBind();
            ddlAsesor.Items.Insert(0, "Seleccione Asesor");
        }
        void cargaPuntoVenta()
        {
            Clases.sqlMetodos sql = new Clases.sqlMetodos();
            ddlPuntoVenta .DataSource = sql.EjecutarConsulta("select idPuntoVenta, descripcion from GTPUNTOVENTAPARAM order by descripcion", null).Tables[0];
            ddlPuntoVenta.DataValueField = "idPuntoVenta";
            ddlPuntoVenta.DataTextField = "descripcion";
            ddlPuntoVenta.DataBind();
            ddlPuntoVenta.Items.Insert(0, "Seleccione Punto de Venta");
        }
        protected void Button1_Click(object sender, EventArgs e)
        {
            cargaGrid();
        }

        protected void txtBusquedaPrincipal_TextChanged(object sender, EventArgs e)
        {
            cargaGrid();
        }

        protected void RadGrid1_PageIndexChanged(object sender, GridPageChangedEventArgs e)
        {
            cargaGrid();
        }

        protected void RadGrid1_PageSizeChanged(object sender, GridPageSizeChangedEventArgs e)
        {
            cargaGrid();
        }

        protected void RadGrid1_SortCommand(object sender, GridSortCommandEventArgs e)
        {
            cargaGrid();
        }

        string obtenerOrdenClientes()
        {
            List<string> ordenes = new List<string>();

            if (!string.IsNullOrWhiteSpace(ddlOrdenClienteClientes.SelectedValue))
                ordenes.Add("CLIENTES.nombreRazonSocial " + ddlOrdenClienteClientes.SelectedValue);

            if (!string.IsNullOrWhiteSpace(ddlOrdenRegistroClientes.SelectedValue))
                ordenes.Add("CLIENTES.fechaIngreso " + ddlOrdenRegistroClientes.SelectedValue);

            if (!string.IsNullOrWhiteSpace(ddlOrdenValorClientes.SelectedValue))
                ordenes.Add("valorCliente " + ddlOrdenValorClientes.SelectedValue);

            if (ordenes.Count == 0)
                ordenes.Add("CLIENTES.fechaIngreso desc");

            return string.Join(", ", ordenes);
        }

        void AgregarTextoPeriodicidad(Dictionary<int, List<string>> periodicidadPorCliente, int idCliente, string texto)
        {
            if (string.IsNullOrWhiteSpace(texto))
                return;

            if (!periodicidadPorCliente.ContainsKey(idCliente))
                periodicidadPorCliente[idCliente] = new List<string>();

            if (!periodicidadPorCliente[idCliente].Any(a => string.Equals(a, texto, StringComparison.InvariantCultureIgnoreCase)))
                periodicidadPorCliente[idCliente].Add(texto);
        }

        void AgregarPeriodicidadLegacy(Dictionary<int, List<string>> periodicidadPorCliente, Datos.CLIENTES cliente, Dictionary<int, string> periodicidades)
        {
            if (cliente == null)
                return;

            Action<int?, string> agregar = (idPeriodicidad, servicio) =>
            {
                if (!idPeriodicidad.HasValue)
                    return;

                string periodicidad;
                if (!periodicidades.TryGetValue(idPeriodicidad.Value, out periodicidad))
                    return;

                AgregarTextoPeriodicidad(periodicidadPorCliente, cliente.codCliente, periodicidad + " - " + servicio);
            };

            agregar(cliente.Contabilidad, "ASESORIA TRIBUTARIA");
            agregar(cliente.DevolucionIva1, "DEVOLUCION IVA");
            agregar(cliente.DevolucionIva2, "DEVOLUCION IVA");
            agregar(cliente.reporteIngresosEgresos, "REPORTE INGRESOS Y EGRESOS");
            agregar(cliente.nomina, "NOMINA");
            agregar(cliente.periodicidad, "DECLARACION IVA");
        }

        void cargaGrid()
        {
            string cond = "";
            if (txtNombreC.Entries.Count > 0)
            {
                cond = " and codCliente = " + txtNombreC.Entries[txtNombreC.Entries.Count - 1].Value + "";
            }
            string busqueda = (txtBusquedaPrincipal.Text ?? "").Trim().Replace("'", "''");
            if (busqueda != "")
            {
                cond += " and (CLIENTES.nombreRazonSocial like '%" + busqueda + "%'"
                    + " or CLIENTES.numeroIdentificacion like '%" + busqueda + "%'"
                    + " or VENDEDOR.nombre like '%" + busqueda + "%'"
                    + " or ISNULL((SELECT Usuario.usu_nombre FROM GTEJECUTIVOCUENTA INNER JOIN Usuario ON GTEJECUTIVOCUENTA.idUsuario = Usuario.usu_secuencial WHERE GTEJECUTIVOCUENTA.idEjecutivoCuenta = CLIENTES.idEjecutivoCuenta), '') like '%" + busqueda + "%'"
                    + " or exists(select 1 from GTTELEFONOSPARAM tel where tel.idCliente = CLIENTES.codCliente and tel.estado = 'true' and tel.descripcion like '%" + busqueda + "%')"
                    + " or exists(select 1 from GTEMAILPARAM mail where mail.idCliente = CLIENTES.codCliente and mail.estado = 'true' and mail.descripcion like '%" + busqueda + "%'))";
            }
            if (txtDesde .SelectedDate != null)
            {
                cond += " and fechaIngreso >= '"+ Convert.ToDateTime (txtDesde .SelectedDate).ToString("yyyyMMdd") +"'"; 
            }
            if (txtHasta.SelectedDate != null)
            {
                cond += " and fechaIngreso <= '" + Convert.ToDateTime(txtHasta.SelectedDate).ToString("yyyyMMdd") + "'";
            }
            if(ddlDeclaracionSRI.SelectedIndex > 0)
            {
                cond += " and fechaDeclaracionSRI = '"+ ddlDeclaracionSRI.SelectedValue + "'";
            }
            if (ddlDeclaracionMunicipio.SelectedIndex > 0)
            {
                cond += " and fechaDeclaracionMun = '" + ddlDeclaracionMunicipio.SelectedValue + "'";
            }
            if (!string.IsNullOrWhiteSpace(ddlEstadoCliente.SelectedValue))
            {
                cond += " and CLIENTES.estado = '" + ddlEstadoCliente.SelectedValue + "'";
            }
            if (ddlPuntoVenta .SelectedIndex > 0)
            {
                cond += " and origen = " + ddlPuntoVenta.SelectedValue + "";
            }
            if (ddlPeriodicidad .SelectedIndex > 0)
            {
                cond += " and (select count(idcliente) from GTCLIENTEPERIODSERV where GTCLIENTEPERIODSERV.idPeriodicidad = " + ddlPeriodicidad.SelectedValue + " and idCliente = codcliente and estado = 'true') > 0";
            }
            if (ddlAsesor .SelectedIndex > 0)
            {
                cond += " and idVendedor = " + ddlAsesor.SelectedValue + "";
            }
            DataTable dt;
            Clases.sqlMetodos sql = new Clases.sqlMetodos();
            dt = sql.EjecutarConsulta("SELECT CLIENTES.codCliente,nombreRazonSocial as CLIENTE, CLIENTES.numeroIdentificacion, ISNULL((SELECT TOP 1 descripcion FROM GTTELEFONOSPARAM WHERE GTTELEFONOSPARAM.idCliente = CLIENTES.codCliente and estado = 'true' ORDER BY sec), '') as telefono,"
                        + " GTPUNTOVENTAPARAM.descripcion, tipocliente.tcl_descripcion, CONVERT(varchar,CLIENTES.fechaIngreso,103) as fechaIngreso,"
                        + " CASE WHEN CLIENTES.estado = 'A' THEN 'Activo' ELSE 'Inactivo' END AS estado,"
                        + " CASE WHEN CLIENTES.estado = 'A' THEN 'status-chip status-chip-active' ELSE 'status-chip status-chip-inactive' END AS estadoCss,"
                        + " CLIENTES.grupo, (select count(sec) from GTCLIENTEPERIODSERV where GTCLIENTEPERIODSERV.idCliente = CLIENTES.codCliente and estado = 'true') as serviciosActivos,"
                        + " (select count(sec) from GTCLIENTESSERVICIOS where GTCLIENTESSERVICIOS.idCliente = CLIENTES.codCliente and estado <> 'ELIMINADO' and ISNULL(estadoAprobado,'') <> 'APROBADO') as pendientesCliente,"
                        + " ISNULL((select sum(total) from GTCLIENTESSERVICIOS where GTCLIENTESSERVICIOS.idCliente = CLIENTES.codCliente and estado <> 'ELIMINADO'), 0) as valorCliente,"
                        + " VENDEDOR.nombre AS VENDEDOR, ISNULL"
                        + " ((SELECT Usuario.usu_nombre"
                        + " FROM GTEJECUTIVOCUENTA INNER JOIN"
                        + " Usuario ON GTEJECUTIVOCUENTA.idUsuario = Usuario.usu_secuencial"
                        + " WHERE(GTEJECUTIVOCUENTA.idEjecutivoCuenta = CLIENTES.idEjecutivoCuenta)), '') AS ejecutivoCuenta,"
                        + " fechaDeclaracionSRI, fechaDeclaracionMun FROM CLIENTES LEFT OUTER JOIN"
                        + " GTPUNTOVENTAPARAM ON GTPUNTOVENTAPARAM.idPuntoVenta = CLIENTES.origen LEFT OUTER JOIN"
                        + " VENDEDOR ON CLIENTES.idVendedor = VENDEDOR.sec LEFT OUTER JOIN"
                        + " TIPOCLIENTE ON CLIENTES.tipo_cliente = TIPOCLIENTE.tcl_sec where codCliente > 0 "+ cond +""
                        + " ORDER BY " + obtenerOrdenClientes(), null).Tables[0];
            RadGrid1.DataSource = dt;
            RadGrid1.DataBind();
            ActualizarResumen(dt);

            using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                var idsCliente = RadGrid1.Items
                    .Cast<GridDataItem>()
                    .Select(a => Convert.ToInt32(a.GetDataKeyValue("codCliente")))
                    .Distinct()
                    .ToList();

                var periodos = db.GTCLIENTEPERIODSERV
                    .Where(a => a.idCliente.HasValue && idsCliente.Contains(a.idCliente.Value) && a.estado == true)
                    .Select(a => new { a.idCliente, a.idPeriodicidad, a.idServicio, a.idServicioTipo })
                    .ToList();

                var periodosValidos = periodos
                    .Where(a => a.idPeriodicidad.HasValue && (a.idServicio.HasValue || a.idServicioTipo.HasValue))
                    .ToList();

                var idsPeriodicidad = periodosValidos
                    .Select(a => a.idPeriodicidad.Value)
                    .Distinct()
                    .ToList();

                var idsServicio = periodosValidos
                    .Where(a => a.idServicio.HasValue)
                    .Select(a => a.idServicio.Value)
                    .Distinct()
                    .ToList();

                var idsServicioTipo = periodosValidos
                    .Where(a => a.idServicioTipo.HasValue)
                    .Select(a => a.idServicioTipo.Value)
                    .Distinct()
                    .ToList();

                var periodicidades = db.GTIVAPERIODICIDAD
                    .Where(a => idsPeriodicidad.Contains(a.idPeriodicidad))
                    .ToDictionary(a => a.idPeriodicidad, a => a.descripcion);

                var servicios = db.GTSERVICIOS
                    .Where(a => idsServicio.Contains(a.idServicio))
                    .ToDictionary(a => a.idServicio, a => a.descripcion);

                var tiposServicio = db.GTSERVICIOTIPO
                    .Where(a => idsServicioTipo.Contains(a.idTipoServicio))
                    .ToDictionary(a => a.idTipoServicio, a => a.descripcion);

                var clientesLegacy = db.CLIENTES
                    .Where(a => idsCliente.Contains(a.codCliente))
                    .ToList();

                var periodicidadPorCliente = new Dictionary<int, List<string>>();

                foreach (var periodo in periodosValidos)
                {
                    string periodicidad;
                    if (!periodicidades.TryGetValue(periodo.idPeriodicidad.Value, out periodicidad))
                        continue;

                    string servicio = null;
                    if (periodo.idServicio.HasValue)
                        servicios.TryGetValue(periodo.idServicio.Value, out servicio);

                    if (string.IsNullOrWhiteSpace(servicio) && periodo.idServicioTipo.HasValue)
                        tiposServicio.TryGetValue(periodo.idServicioTipo.Value, out servicio);

                    if (string.IsNullOrWhiteSpace(servicio))
                        continue;

                    AgregarTextoPeriodicidad(periodicidadPorCliente, periodo.idCliente.Value, periodicidad + " - " + servicio);
                }

                foreach (var cliente in clientesLegacy)
                    AgregarPeriodicidadLegacy(periodicidadPorCliente, cliente, periodicidades);

                for (int i = 0; i < RadGrid1.Items.Count; i++)
                {
                    int idCliente = Convert.ToInt32(RadGrid1.Items[i].GetDataKeyValue("codCliente"));
                    Label lblPeriodicidad = (Label)RadGrid1.Items[i].FindControl("lblPeriodicidad");
                    lblPeriodicidad.Text = periodicidadPorCliente.ContainsKey(idCliente)
                        ? string.Join("<br />", periodicidadPorCliente[idCliente])
                        : "";
                }
            }
        }

        void ActualizarResumen(DataTable dt)
        {
            int activos = 0;
            int inactivos = 0;
            int pendientes = 0;

            foreach (DataRow row in dt.Rows)
            {
                if (row["estado"].ToString() == "Activo")
                    activos++;
                else
                    inactivos++;

                int valor;
                if (int.TryParse(row["pendientesCliente"].ToString(), out valor) && valor > 0)
                    pendientes++;
            }

            lblTotalClientes.Text = dt.Rows.Count.ToString();
            lblClientesActivos.Text = activos.ToString();
            lblClientesInactivos.Text = inactivos.ToString();
            lblClientesPendientes.Text = pendientes.ToString();
        }
      

    }
}
