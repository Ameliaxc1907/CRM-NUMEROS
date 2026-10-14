using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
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
            if (Session["userName"] == null)
            {
                Response.Redirect("~/PaginasUsuarios/IngresoSistema.aspx");
                return;
            }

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

        private DataTable ConsultarClientes()
        {
            string nombreCliente = ObtenerNombreClienteBuscado();
            string identificacion = (txtFiltroIdentificacion.Text ?? string.Empty).Trim();
            string estado = ddlFiltroEstado.SelectedValue;
            var filtros = new List<string>();
            var parametros = new List<SqlParameter>();

            if (!string.IsNullOrWhiteSpace(nombreCliente))
            {
                filtros.Add("CLIENTES.nombreRazonSocial LIKE @nombreCliente");
                parametros.Add(new SqlParameter("@nombreCliente", "%" + nombreCliente + "%"));
            }

            if (!string.IsNullOrWhiteSpace(identificacion))
            {
                filtros.Add("CLIENTES.numeroIdentificacion LIKE @identificacion");
                parametros.Add(new SqlParameter("@identificacion", "%" + identificacion + "%"));
            }

            if (estado == "A" || estado == "I")
            {
                filtros.Add("CLIENTES.estado = @estado");
                parametros.Add(new SqlParameter("@estado", estado));
            }

            string filtrosConsulta = filtros.Count == 0 ? string.Empty : " AND " + string.Join(" AND ", filtros);

            Clases.sqlMetodos sql = new Clases.sqlMetodos();
            DataSet resultado = sql.EjecutarConsulta("SELECT CLIENTES.codCliente,nombreRazonSocial as CLIENTE, CLIENTES.numeroIdentificacion, ISNULL((SELECT TOP 1 descripcion FROM GTTELEFONOSPARAM WHERE GTTELEFONOSPARAM.idCliente = CLIENTES.codCliente and estado = 'true' ORDER BY sec), '') as telefono,"
                        + " GTPUNTOVENTAPARAM.descripcion, tipocliente.tcl_descripcion, CLIENTES.fechaIngreso,"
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
                        + " TIPOCLIENTE ON CLIENTES.tipo_cliente = TIPOCLIENTE.tcl_sec WHERE CLIENTES.codCliente > 0"
                        + filtrosConsulta
                        + " ORDER BY CLIENTES.fechaIngreso DESC", parametros.Count == 0 ? null : parametros.ToArray());

            return resultado != null && resultado.Tables.Count > 0
                ? resultado.Tables[0]
                : new DataTable();
        }

        protected void RadGrid1_NeedDataSource(object sender, GridNeedDataSourceEventArgs e)
        {
            DataTable clientes = ConsultarClientes();
            RadGrid1.DataSource = clientes;
            ActualizarResumen(clientes);
        }

        protected void RadGrid1_FilterCheckListItemsRequested(object sender, GridFilterCheckListItemsRequestedEventArgs e)
        {
            IGridDataColumn columna = e.Column as IGridDataColumn;
            if (columna == null)
                return;

            string campo = columna.GetActiveDataField();
            bool campoPermitido = string.Equals(campo, "CLIENTE", StringComparison.OrdinalIgnoreCase) ||
                                  string.Equals(campo, "numeroIdentificacion", StringComparison.OrdinalIgnoreCase) ||
                                  string.Equals(campo, "telefono", StringComparison.OrdinalIgnoreCase) ||
                                  string.Equals(campo, "estado", StringComparison.OrdinalIgnoreCase) ||
                                  string.Equals(campo, "pendientesCliente", StringComparison.OrdinalIgnoreCase);
            if (!campoPermitido)
                return;

            DataTable distintos = ConsultarClientes().DefaultView.ToTable(true, campo);
            e.ListBox.DataSource = distintos;
            e.ListBox.DataKeyField = campo;
            e.ListBox.DataTextField = campo;
            e.ListBox.DataValueField = campo;
            e.ListBox.DataBind();
        }

        protected void btnBuscarNombre_Click(object sender, EventArgs e)
        {
            AplicarFiltros();
        }

        protected void btnLimpiarNombre_Click(object sender, EventArgs e)
        {
            txtBusquedaPrincipal.Entries.Clear();
            txtFiltroIdentificacion.Text = string.Empty;
            ddlFiltroEstado.SelectedIndex = 0;
            AplicarFiltros();
        }

        protected void txtBusquedaPrincipal_DataSourceSelect(object sender, AutoCompleteBoxDataSourceSelectEventArgs e)
        {
            SqlClientesBusqueda.SelectParameters["filtro"].DefaultValue = CrearPatronBusqueda(e.FilterString);
        }

        protected void txtBusquedaPrincipal_EntryAdded(object sender, AutoCompleteEntryEventArgs e)
        {
            AplicarFiltros();
        }

        protected void txtBusquedaPrincipal_EntryRemoved(object sender, AutoCompleteEntryEventArgs e)
        {
            AplicarFiltros();
        }

        private string ObtenerNombreClienteBuscado()
        {
            if (txtBusquedaPrincipal.Entries.Count > 0)
                return (txtBusquedaPrincipal.Entries[0].Text ?? string.Empty).Trim();

            return Clases.FiltrosAutomaticos.Texto(this, txtBusquedaPrincipal, txtBusquedaPrincipal.Text).Trim();
        }

        private static string CrearPatronBusqueda(string filtro)
        {
            string[] terminos = (filtro ?? string.Empty)
                .Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            return terminos.Length == 0 ? "%" : "%" + string.Join("%", terminos) + "%";
        }

        private void AplicarFiltros()
        {
            RadGrid1.CurrentPageIndex = 0;
            RadGrid1.Rebind();
        }

        protected void RadGrid1_PreRender(object sender, EventArgs e)
        {
            CargarPeriodicidadVisible();
        }

        private void CargarPeriodicidadVisible()
        {
            if (RadGrid1.Items.Count == 0)
                return;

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
