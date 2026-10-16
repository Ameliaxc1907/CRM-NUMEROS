using AspxMvc.Clases;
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
    public partial class Renovacion : System.Web.UI.Page
    {
        Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities();
        Clases.valida v = new Clases.valida();
        protected void Page_Load(object sender, EventArgs e)
        {
            if (Session["userName"] == null)
                Response.Redirect("~/PaginasUsuarios/IngresoSistema.aspx");
            if (Page.IsPostBack == false)
            {
                cargaFiltroServicios();
                cargaRenovaciones();
            }
        }
     
        protected void txtNombreC_EntryAdded1(object sender, Telerik.Web.UI.AutoCompleteEntryEventArgs e)
        {
            cargaRenovaciones();
        }

        protected void ddlFiltroServicio_SelectedIndexChanged(object sender, EventArgs e)
        {
            cargaRenovaciones();
        }

        void cargaFiltroServicios()
        {
            ddlFiltroServicio.DataTextField = "descripcion";
            ddlFiltroServicio.DataValueField = "idServicio";
            ddlFiltroServicio.DataSource = db.GTSERVICIOS.OrderBy(a => a.descripcion).ToList();
            ddlFiltroServicio.DataBind();
            ddlFiltroServicio.Items.Insert(0, new ListItem("Todos los servicios", "0"));
        }
        void cargaRenovaciones()
        {
            Clases.sqlMetodos sql = new Clases.sqlMetodos();
            DataTable dt;
            List<Clases.SeviciosObj> ls = new List<Clases.SeviciosObj>();
            string cond = "";
            if (txtNombreC.Entries.Count > 0)
                cond += " and CLIENTES.codCliente = " + txtNombreC.Entries[0].Value;
            if (ddlFiltroServicio.Items.Count > 0 && v.validaNumInt(ddlFiltroServicio.SelectedValue) > 0)
                cond += " and GTCLIENTEPERIODSERV.idServicio = " + v.validaNumInt(ddlFiltroServicio.SelectedValue);

            dt = sql.EjecutarConsulta("SELECT GTCLIENTEPERIODSERV.sec, CLIENTES.codCliente, CLIENTES.nombreRazonSocial as nombre, "
                        + " ISNULL(Usuario.usu_nombre,'') as asesor, GTIVAPERIODICIDAD.descripcion as periodicidad, "
                        + " GTSERVICIOTIPO.descripcion AS tipo, GTSERVICIOS.descripcion AS servicio, "
                        + " GTCLIENTEPERIODSERV.observacion, GTCLIENTEPERIODSERV.idServicio "
                        + " FROM GTCLIENTEPERIODSERV LEFT OUTER JOIN "
                        + " GTIVAPERIODICIDAD ON GTCLIENTEPERIODSERV.idPeriodicidad = GTIVAPERIODICIDAD.idPeriodicidad LEFT OUTER JOIN "
                        + " GTSERVICIOS ON GTCLIENTEPERIODSERV.idServicio = GTSERVICIOS.idServicio LEFT OUTER JOIN "
                        + " GTSERVICIOTIPO ON GTCLIENTEPERIODSERV.idServicioTipo = GTSERVICIOTIPO.idTipoServicio LEFT OUTER JOIN "
                        + " CLIENTES ON GTCLIENTEPERIODSERV.idCliente = CLIENTES.codCliente LEFT OUTER JOIN "
                        + " Usuario ON CLIENTES.idVendedor = Usuario.usu_secuencial " + (AccesoAdministrador.Actual ? "" : " AND Usuario.tipoUsuario in (2,3) ")
                        + " where GTCLIENTEPERIODSERV.estado = 'true' and CLIENTES.estado = 'A' " + cond
                        + " order by CLIENTES.nombreRazonSocial, GTSERVICIOS.descripcion", null).Tables[0];

            for (int i = 0; i < dt.Rows.Count; i++)
            {
                string periodicidad = dt.Rows[i]["periodicidad"].ToString();
                int mesesPeriodicidad = mesesPorPeriodicidad(periodicidad);

                if (mesesPeriodicidad <= 0)
                    continue;

                int idCliente = v.validaNumInt(dt.Rows[i]["codCliente"].ToString());
                int idServicio = v.validaNumInt(dt.Rows[i]["idServicio"].ToString());
                Datos.GTCLIENTESSERVICIOS ultimaVenta = ultimaVentaServicio(idCliente, idServicio);
                if (ultimaVenta == null)
                    continue;

                DateTime? periodoUltimaVenta = periodoVenta(ultimaVenta);
                if (periodoUltimaVenta == null)
                    continue;

                DateTime limite = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1).AddMonths(-1);
                DateTime? periodoPendiente = periodoRenovacionPendiente(periodoUltimaVenta.Value, mesesPeriodicidad, limite);

                if (periodoPendiente != null && (mesesPeriodicidad == 12 || !existeVentaPeriodo(idCliente, idServicio, periodoPendiente.Value)))
                {
                    Clases.SeviciosObj s = new Clases.SeviciosObj();
                    s.IdCli = idCliente;
                    s.IdServCli = ultimaVenta.sec;
                    s.Asesor = obtenerAsesorVenta(ultimaVenta, dt.Rows[i]["asesor"].ToString());
                    s.Nombre = dt.Rows[i]["nombre"].ToString();
                    s.Observacion = dt.Rows[i]["observacion"].ToString();
                    s.Periodicidad = periodicidad;
                    s.TipoServ = dt.Rows[i]["tipo"].ToString();
                    s.Servicio = dt.Rows[i]["servicio"].ToString();
                    s.PreServicio = periodoPendiente.Value.Year + "-" + periodoPendiente.Value.Month;
                    s.Deuda = calcularDeuda(ultimaVenta.sec);
                    s.TiempoVencimiento = (DateTime.Today.Date - periodoPendiente.Value.Date).Days + " días";
                    ls.Add(s);
                }
            }
            RadGrid3.DataSource = ls;
            RadGrid3.DataBind();
        }

        DateTime? periodoRenovacionPendiente(DateTime ultimoPeriodo, int mesesPeriodicidad, DateTime limite)
        {
            if (ultimoPeriodo > limite)
                return null;

            if (mesesPeriodicidad == 1)
                return limite > ultimoPeriodo ? limite : (DateTime?)null;

            if (mesesPeriodicidad == 12 && ultimoPeriodo.Year == limite.Year)
                return ultimoPeriodo;

            DateTime siguientePeriodo = ultimoPeriodo.AddMonths(mesesPeriodicidad);
            if (siguientePeriodo <= limite)
                return siguientePeriodo;

            return null;
        }

        int mesesPorPeriodicidad(string periodicidad)
        {
            if (periodicidad == null)
                return 0;
            periodicidad = periodicidad.Trim().ToUpper();
            if (periodicidad.Contains("MENSUAL"))
                return 1;
            if (periodicidad.Contains("TRIMESTRAL"))
                return 3;
            if (periodicidad.Contains("SEMESTRAL"))
                return 6;
            if (periodicidad.Contains("ANUAL"))
                return 12;
            return 0;
        }

        DateTime? periodoVenta(Datos.GTCLIENTESSERVICIOS venta)
        {
            if (venta == null)
                return null;
            int anio = v.validaNumInt(venta.anio);
            int mes = v.validaNumInt(venta.mes);
            if (anio < 1990 || anio > DateTime.MaxValue.Year || mes < 1 || mes > 12)
                return null;
            return new DateTime(anio, mes, 1);
        }

        Datos.GTCLIENTESSERVICIOS ultimaVentaServicio(int idCliente, int idServicio)
        {
            List<Datos.GTCLIENTESSERVICIOS> ventas = db.GTCLIENTESSERVICIOS.Where(a => a.idCliente == idCliente
                    && a.idServicio == idServicio
                    && a.estado != "ELIMINADO")
                .ToList();

            Datos.GTCLIENTESSERVICIOS ultimaVenta = null;
            DateTime? ultimoPeriodo = null;
            foreach (Datos.GTCLIENTESSERVICIOS venta in ventas)
            {
                DateTime? periodo = periodoVenta(venta);
                if (periodo == null)
                    continue;
                if (ultimoPeriodo == null || periodo.Value > ultimoPeriodo.Value)
                {
                    ultimoPeriodo = periodo;
                    ultimaVenta = venta;
                }
            }
            return ultimaVenta;
        }

        bool existeVentaPeriodo(int idCliente, int idServicio, DateTime periodo)
        {
            string anio = periodo.Year.ToString();
            string mes = periodo.Month.ToString();
            return db.GTCLIENTESSERVICIOS.Any(a => a.idCliente == idCliente
                && a.idServicio == idServicio
                && a.estado != "ELIMINADO"
                && a.anio == anio
                && a.mes == mes);
        }

        string obtenerAsesorVenta(Datos.GTCLIENTESSERVICIOS venta, string asesorCliente)
        {
            int idVendedor = venta == null ? 0 : venta.idVendedor1.GetValueOrDefault();
            string asesor = obtenerNombreAsesorUsuario(idVendedor);
            if (asesor != "")
                return asesor;

            try
            {
                if (idVendedor > 0)
                {
                    Datos.VENDEDOR vendedorAsignado = db.VENDEDOR.FirstOrDefault(a => a.sec == idVendedor || a.idUsuario == idVendedor);
                    if (vendedorAsignado != null)
                    {
                        asesor = obtenerNombreAsesorUsuario(vendedorAsignado.idUsuario.GetValueOrDefault());
                        if (asesor != "")
                            return asesor;
                        if (asesorValido(vendedorAsignado.nombre))
                            return vendedorAsignado.nombre;
                    }
                }
            }
            catch
            {
            }

            return asesorValido(asesorCliente) ? asesorCliente : "";
        }

        bool asesorValido(string nombre)
        {
            if (string.IsNullOrWhiteSpace(nombre))
                return false;
            string nombreNormalizado = nombre.Trim().ToUpper();
            return AccesoAdministrador.Actual || (!nombreNormalizado.Contains("OFICINA") && !nombreNormalizado.Contains("SERVICIO AL CLIENTE"));
        }

        string obtenerNombreAsesorUsuario(int idUsuario)
        {
            if (idUsuario <= 0)
                return "";
            bool administrador = AccesoAdministrador.Actual;
            Datos.Usuario usuario = db.Usuario.FirstOrDefault(a => a.usu_secuencial == idUsuario && (administrador || a.tipoUsuario == 2 || a.tipoUsuario == 3));
            if (usuario == null || !asesorValido(usuario.usu_nombre))
                return "";
            return usuario.usu_nombre;
        }

        string obtenerNombreEjecutivoCuenta(int idEjecutivoCuenta)
        {
            if (idEjecutivoCuenta <= 0)
                return "";

            Datos.GTEJECUTIVOCUENTA ejecutivo = db.GTEJECUTIVOCUENTA.FirstOrDefault(a => a.idEjecutivoCuenta == idEjecutivoCuenta);
            if (ejecutivo == null)
                ejecutivo = db.GTEJECUTIVOCUENTA.FirstOrDefault(a => a.idUsuario == idEjecutivoCuenta);

            if (ejecutivo != null && ejecutivo.idUsuario.GetValueOrDefault() > 0)
                return obtenerNombreUsuario(ejecutivo.idUsuario.GetValueOrDefault());

            return obtenerNombreUsuario(idEjecutivoCuenta);
        }

        string obtenerNombreUsuario(int idUsuario)
        {
            if (idUsuario <= 0)
                return "";
            Datos.Usuario usuario = db.Usuario.FirstOrDefault(a => a.usu_secuencial == idUsuario);
            if (usuario == null || usuario.usu_nombre == null)
                return "";
            return usuario.usu_nombre;
        }
        string calcularDeuda(int idVenta)
        {
            Clases.sqlMetodos sql = new Clases.sqlMetodos();
            Datos.GTCLIENTESSERVICIOS venta = db.GTCLIENTESSERVICIOS.FirstOrDefault(a => a.sec == idVenta);
            if (venta == null)
                return "0.00";
            decimal total = venta.total.GetValueOrDefault();
            decimal anticipo = venta.anticipo.GetValueOrDefault();
            decimal pagos = 0;
            try
            {
                pagos = v.validaNum(sql.EjecutarConsulta("select isnull(sum(pago),0) from GTPAGOSERVICIOS where idServicio = " + idVenta + " and estado <> 'ELIMINADO'", null).Tables[0].Rows[0][0].ToString());
            }
            catch
            {
                pagos = 0;
            }
            return decimal.Round(total - anticipo - pagos, 2).ToString("0.00");
        }

        void mostrarMensaje(string mensaje)
        {
            ScriptManager.RegisterClientScriptBlock(this, GetType(), "msgbox", "alert('" + mensaje.Replace("'", "\\'") + "');", true);
        }

        bool obtenerPeriodo(string texto, out int anio, out int mes)
        {
            anio = 0;
            mes = 0;
            if (texto == null)
                return false;
            texto = texto.Replace("&nbsp;", "").Trim();
            string[] partes = texto.Split('-');
            if (partes.Length < 2)
                return false;
            anio = v.validaNumInt(partes[0]);
            mes = v.validaNumInt(partes[1]);
            return anio >= 1990 && mes >= 1 && mes <= 12;
        }
        void grabaRequisitos(int idServicio)
        {
            using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                for (int i = 0; i < rdgRequisitos.Items.Count; i++)
                {
                    RadioButton rdgSI = (RadioButton)rdgRequisitos.Items[i].FindControl("rdgSI");
                    Datos.GTSERVICIODEVREQ p = new Datos.GTSERVICIODEVREQ();
                    p.estado = rdgSI.Checked;
                    p.idClientesServicios = idServicio;
                    p.idDevolucionRequisitos = v.validaNumInt(rdgRequisitos.Items[i].GetDataKeyValue("Id").ToString());
                    db.GTSERVICIODEVREQ.Add(p);
                }
                db.SaveChanges();
            }
        }

        void cargarRequisitosVenta(int idServicio)
        {
            using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                var req = db.GTSERVICIODEVREQ.Where(a => a.idClientesServicios == idServicio).ToList();
                foreach (GridDataItem item in rdgRequisitos.Items)
                {
                    int idReq = v.validaNumInt(item.GetDataKeyValue("Id").ToString());
                    var guardado = req.FirstOrDefault(a => a.idDevolucionRequisitos == idReq);
                    if (guardado == null)
                        continue;

                    RadioButton rdgSI = (RadioButton)item.FindControl("rdgSI");
                    RadioButton rdgNA = (RadioButton)item.FindControl("rdgNA");
                    rdgSI.Checked = guardado.estado == true;
                    rdgNA.Checked = guardado.estado != true;
                }
            }
        }
        int cont = 0;
        string numProceso(int anio)
        {
            string numProc;
            Clases.sqlMetodos sql = new Clases.sqlMetodos();
            try
            {
                numProc = sql.EjecutarConsulta("select max(numproceso) from gtnumproceso where anio = " + anio + "", null).Tables[0].Rows[0][0].ToString();
                if (v.validaNumInt(numProc) == 0)
                {
                    numProc = "1";
                }
                else
                {
                    numProc = (v.validaNumInt(numProc) + 1).ToString();
                }
            }
            catch
            {
                numProc = "1";
            }
            int resultado;
            resultado = sql.EjecutarComando("insert into gtnumproceso (numproceso, anio) values (" + numProc + "," + anio + ")", null);
            if (resultado == -1)
            {
                if (cont < 2)
                {
                    cont += 1;
                    return numProceso(anio);
                }
            }
            else
            {
                cont = 0;
            }
            return anio + "-" + numProc;
        }

        protected void RadGrid3_ItemCommand(object sender, GridCommandEventArgs e)
        {
            if (e.CommandName != "generar")
                return;

            GridDataItem item = e.Item as GridDataItem;
            if (item == null)
                return;

            int idVentaOrigen = v.validaNumInt(item["IdServCli"].Text);
            int anio;
            int mes;
            if (!obtenerPeriodo(item["PreServicio"].Text, out anio, out mes))
            {
                mostrarMensaje("NO SE PUDO DETERMINAR EL PERÍODO DE LA RENOVACIÓN");
                return;
            }

            cargarVentaRenovacion(idVentaOrigen, anio, mes);
            string script = "function f(){$find(\"" + RadWindow1.ClientID + "\").show(); Sys.Application.remove_load(f);}Sys.Application.add_load(f);";
            ScriptManager.RegisterStartupScript(Page, Page.GetType(), "key", script, true);
        }

        void cargarVentaRenovacion(int idVentaOrigen, int anio, int mes)
        {
            cargaPeriodicidad();
            cargaVendedor();
            cargaIva();
            cargaCondiciones();
            cargaTipoServicio();
            cargaTipoPeriodo();
            cargaEjecutivo();

            using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                Datos.GTCLIENTESSERVICIOS origen = db.GTCLIENTESSERVICIOS.Single(a => a.sec == idVentaOrigen);
                Datos.CLIENTES cliente = db.CLIENTES.Single(a => a.codCliente == origen.idCliente);
                Datos.GTSERVICIOS servicio = db.GTSERVICIOS.Single(a => a.idServicio == origen.idServicio);

                lblIdVenta.Text = "";
                lblServCli.Text = idVentaOrigen.ToString();
                lblIdCliente.Text = origen.idCliente.ToString();
                lblNombre.Text = cliente.nombreRazonSocial;
                txtFechaVenta.SelectedDate = null;
                txtCotizacion.Text = origen.NumCotizacion;

                seleccionarEjecutivoCuenta(origen.idEjecutivoCuenta);
                seleccionarItem(cbxVendedor2, origen.idVendedor2);
                seleccionarItem(ddlServicioLinea, origen.lineaServicio);
                cargaServicios();
                seleccionarItem(ddlServicios, origen.idServicio);
                seleccionarItem(ddlPeriodicidad, origen.periodicidad);
                cargarPeriodicidadServ();
                seleccionarItem(ddlPeriodicidad, origen.periodicidad);

                lblIdVendedor.Text = origen.idVendedor1.ToString();
                try
                {
                    lblVendedor.Text = db.VENDEDOR.Single(a => a.sec == origen.idVendedor1).nombre;
                }
                catch
                {
                    lblVendedor.Text = "";
                }

                txtAnioInicio.Text = anio.ToString();
                seleccionarItem(ddlMesInicio, mes);
                txtAnioFinal.Text = "";
                if (ddlMesFinal.Items.Count > 0)
                    ddlMesFinal.SelectedIndex = 0;

                txtDetalle.Text = origen.Detalle;
                txtEspecificaciones.Text = origen.Especificaciones;
                txtFechaEntrega.SelectedDate = origen.FechaEntrega;
                txtValorSolicitar.Text = origen.valor.ToString();
                txtExtra.Text = origen.cargoExtra.ToString();
                seleccionarItem(ddlIva, origen.porcentajeIva);
                lblValorIva.Text = origen.iva.ToString();
                lblTotal.Text = origen.total.ToString();
                txtAnticipo.Text = origen.anticipo.ToString();
                lblSaldo.Text = decimal.Round(v.validaNum(lblTotal.Text) - v.validaNum(txtAnticipo.Text), 2).ToString("0.00");
                seleccionarItem(ddlCondiciones, origen.condicionesPago);

                cargaCamposRequisitos();
                cargarRequisitosVenta(origen.sec);
                CargaGrid();
            }
        }

        void seleccionarItem(DropDownList lista, object valor)
        {
            if (valor == null)
                return;
            string valorTexto = valor.ToString();
            if (lista.Items.FindByValue(valorTexto) != null)
                lista.SelectedValue = valorTexto;
        }

        void seleccionarEjecutivoCuenta(object valor)
        {
            if (valor == null)
                return;

            string valorTexto = valor.ToString();
            if (ddlEjecutivoCuenta.Items.FindByValue(valorTexto) != null)
            {
                ddlEjecutivoCuenta.SelectedValue = valorTexto;
                return;
            }

            int idUsuario = v.validaNumInt(valorTexto);
            Datos.GTEJECUTIVOCUENTA ejecutivo = db.GTEJECUTIVOCUENTA.FirstOrDefault(a => a.idUsuario == idUsuario);
            if (ejecutivo == null)
                return;

            string idEjecutivoCuenta = ejecutivo.idEjecutivoCuenta.ToString();
            if (ddlEjecutivoCuenta.Items.FindByValue(idEjecutivoCuenta) != null)
                ddlEjecutivoCuenta.SelectedValue = idEjecutivoCuenta;
        }

        int idClienteSeleccionado()
        {
            if (txtNombreC.Entries.Count > 0)
                return v.validaNumInt(txtNombreC.Entries[0].Value);
            return v.validaNumInt(lblIdCliente.Text);
        }
        void cargaVendedor()
        {
            sqlMetodos sql = new sqlMetodos();
            DataTable dt;
            dt = global::AspxMvc.Clases.AccesoAdministrador.UsuariosActivos(2, 3, 6, 13);
            cbxVendedor2.DataTextField = "usu_nombre";
            cbxVendedor2.DataValueField = "usu_secuencial";
            cbxVendedor2.DataSource = dt;
            cbxVendedor2.DataBind();
            cbxVendedor2.Items.Insert(0, "Seleccione Vendedor");
        }
        void cargaTipoServicio()
        {
            using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                ddlServicioLinea.DataSource = db.GTSERVICIOSLINEA.ToList();
                ddlServicioLinea.DataTextField = "descripcion";
                ddlServicioLinea.DataValueField = "idLinea";
                ddlServicioLinea.DataBind();
                ddlServicioLinea.Items.Insert(0, "Seleccione un tipo");
            }
        }
        protected void ddlServicio_SelectedIndexChanged(object sender, EventArgs e)
        {
            try
            {

                lblIdServicio.Text = "0";
                cargaServicios();
            }
            catch (Exception ex)
            {
                string err = ex.Message;
            }
            string script = "function f(){$find(\"" + RadWindow1.ClientID + "\").show(); Sys.Application.remove_load(f);}Sys.Application.add_load(f);";
            ScriptManager.RegisterStartupScript(Page, Page.GetType(), "key", script, true);
        }
        void cargaServicios()
        {

            using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                string idServicioLinea = ddlServicioLinea.SelectedValue;
                ddlServicios.DataSource = db.GTSERVICIOS.Where(a => a.linea == idServicioLinea).ToList();
                ddlServicios.DataTextField = "descripcion";
                ddlServicios.DataValueField = "idServicio";
                ddlServicios.DataBind();
                ddlServicios.Items.Insert(0, "Selecciones un servicio");

            }
        }
        protected void cbxServicios_SelectedIndexChanged(object sender, EventArgs e)
        {
            cargaCamposRequisitos();
            cargaFechaEntrega();
            string script = "function f(){$find(\"" + RadWindow1.ClientID + "\").show(); Sys.Application.remove_load(f);}Sys.Application.add_load(f);";
            ScriptManager.RegisterStartupScript(Page, Page.GetType(), "key", script, true);
        }
        void cargaCamposRequisitos()
        {

            lblAnioHasta.Visible = false;
            lblMesInicio.Visible = false;
            txtAnioInicio.Visible = false;
            pnlRequisitos.Visible = false;
            lblPeriodo.Visible = false;
            using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                int idServicio = v.validaNumInt(ddlServicios.SelectedValue);
                var p = db.GTSERVICIOSAREAS.Where(a => a.idServicio == idServicio && a.tipo == "campo");
                foreach (var a in p)
                {
                    lblPeriodo.Visible = true;
                    if (a.area == "año")
                    {
                        lblAnioInicio.Visible = true;
                        txtAnioInicio.Visible = true;
                    }
                    if (a.area == "mes")
                    {
                        lblMesInicio.Visible = true;
                        ddlMesInicio.Visible = true;
                    }
                }
                var r = db.GTSERVICIOSAREAS.Where(a => a.idServicio == idServicio && a.tipo == "requisito");
                int tamaño = r.Count();
                List<requisitoLista> lr = new List<requisitoLista>();

                foreach (var a in r)
                {
                    requisitoLista l = new requisitoLista();

                    l.Id = v.validaNumInt(a.area);
                    l.Descripcion = db.GTSERVICIOREQUISITOS.Single(b => b.sec == l.Id).requisito;
                    lr.Add(l);
                }
                if (ddlServicios.SelectedItem != null && ddlServicios.SelectedItem.Text.IndexOf("FIRMA", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    int clienteId = v.validaNumInt(lblIdCliente.Text);
                    string tipoFirma = db.CLIENTES.Where(c => c.codCliente == clienteId).Select(c => c.tipo_cliente).FirstOrDefault() == "2" ? "EMPRESA" : "NATURAL";
                    lr = AspxMvc.GestionTributaria.VentaRevisionService.RequisitosFirmaServicio(db, idServicio, tipoFirma);
                }
                try
                {
                    if (lr.Count > 0)
                    {
                        pnlRequisitos.Visible = true;
                        rdgRequisitos.DataSource = lr;
                        rdgRequisitos.DataBind();
                    }
                }
                catch
                {

                }

            }
        }
        void cargaFechaEntrega()
        {
            using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                try
                {
                    int idCLi = v.validaNumInt(lblIdCliente.Text);
                    int idServ = v.validaNumInt(ddlServicios.SelectedValue);
                    int dias = 0;
                    int mes = 0;
                    var cli = db.CLIENTES.Single(a => a.codCliente == idCLi);
                    var serv = db.GTSERVICIOS.Single(a => a.idServicio == idServ);


                    var clienteExiste = db.GTCLIENTESSERVICIOS.Where(a => a.idCliente == idCLi);
                    if (clienteExiste.Count() == 0)
                    {
                        try
                        {
                            int diaDec = v.validaNumInt(cli.fechaDeclaracionSRI);
                            mes = (int)serv.mesEntrega;
                            int año = Convert.ToDateTime(txtFechaVenta.SelectedDate).Year + 1;
                            txtFechaEntrega.SelectedDate = Convert.ToDateTime(año + "/" + mes + "/" + diaDec);
                        }
                        catch
                        {

                        }
                    }
                    else
                    {
                        int sucursal = (int)cli.origen;
                        if (sucursal == 1)
                            dias = (int)serv.diasMatriz;
                        else
                            dias = (int)serv.diasSucursal;
                        txtFechaEntrega.SelectedDate = Convert.ToDateTime(txtFechaVenta.SelectedDate).AddDays(dias);
                    }
                }
                catch
                {
                }
            }
        }
        protected void txtTasa_TextChanged(object sender, EventArgs e)
        {
            calculaTasa();
            string script = "function f(){$find(\"" + RadWindow1.ClientID + "\").show(); Sys.Application.remove_load(f);}Sys.Application.add_load(f);";
            ScriptManager.RegisterStartupScript(Page, Page.GetType(), "key", script, true);
        }
        void calculaTasa()
        {
            decimal valorIva = v.validaNum(ddlIva.SelectedValue);
            lblValorIva.Text = decimal.Round(valorIva / 100 * v.validaNum(txtValorSolicitar.Text) * v.validaNum(txtTasa.Text) / 100, 2).ToString();
            lblTotal.Text = decimal.Round(v.validaNum(txtValorSolicitar.Text) * v.validaNum(txtTasa.Text) / 100 + v.validaNum(lblValorIva.Text), 2).ToString();
            //txtTarifa.Text = decimal.Round(v.validaNum(txtValorSolicitar.Text) * v.validaNum(txtTasa.Text) / 100, 2).ToString();

        }
        protected void txtValorSolicitar_TextChanged(object sender, EventArgs e)
        {
            string script = "";
            if (idClienteSeleccionado() == 0)
            {
                ScriptManager.RegisterClientScriptBlock(this, GetType(), "msgbox", "alert('Primero seleccione un cliente');", true);
                script = "function f(){$find(\"" + RadWindow1.ClientID + "\").show(); Sys.Application.remove_load(f);}Sys.Application.add_load(f);";
                ScriptManager.RegisterStartupScript(Page, Page.GetType(), "key", script, true);
                return;
            }
            calcularValorTarifa();
            script = "function f(){$find(\"" + RadWindow1.ClientID + "\").show(); Sys.Application.remove_load(f);}Sys.Application.add_load(f);";
            ScriptManager.RegisterStartupScript(Page, Page.GetType(), "key", script, true);
        }
        void calcularValorTarifa()
        {
         
            calculoTotal();
        }
        void calculoTotal()
        {
            decimal precio = 0;
            precio = v.validaNum(txtValorSolicitar.Text) + v.validaNum(txtExtra.Text);
            decimal iva = v.validaNum(ddlIva.SelectedValue);
            lblValorIva.Text = (decimal.Round(precio * iva / 100, 2)).ToString();
            lblTotal.Text = (decimal.Round(v.validaNum(lblValorIva.Text) + precio, 2)).ToString();
            lblSaldo.Text = (decimal.Round(v.validaNum(lblTotal.Text) - v.validaNum(txtAnticipo.Text), 2)).ToString();
        }
        protected void txtExtra_TextChanged(object sender, EventArgs e)
        {
            string script;
            if (idClienteSeleccionado() == 0)
            {
                ScriptManager.RegisterClientScriptBlock(this, GetType(), "msgbox", "alert('Primero seleccione un cliente');", true);
                script = "function f(){$find(\"" + RadWindow1.ClientID + "\").show(); Sys.Application.remove_load(f);}Sys.Application.add_load(f);";
                ScriptManager.RegisterStartupScript(Page, Page.GetType(), "key", script, true);
                return;
            }
            calculaTarifa();
            script = "function f(){$find(\"" + RadWindow1.ClientID + "\").show(); Sys.Application.remove_load(f);}Sys.Application.add_load(f);";
            ScriptManager.RegisterStartupScript(Page, Page.GetType(), "key", script, true);
        }
        void calculaTarifa()
        {

            decimal valorIva = v.validaNum(ddlIva.SelectedValue);
            lblValorIva.Text = decimal.Round(valorIva / 100 * v.validaNum(txtValorSolicitar.Text), 2).ToString();
            lblTotal.Text = decimal.Round(v.validaNum(txtValorSolicitar.Text) + v.validaNum(lblValorIva.Text), 2).ToString();
        }
        protected void ddlCondiciones_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (v.validaNumInt(lblIdServicio.Text) == 0)
            {
            if (ddlCondiciones.SelectedValue == "2")
                    lblEstado.Text = "Requiere aprobación";
                else
                    lblEstado.Text = "";
            }
        }

        protected void txtAnticipo_TextChanged(object sender, EventArgs e)
        {
            if (idClienteSeleccionado() == 0)
            {
                ScriptManager.RegisterClientScriptBlock(this, GetType(), "msgbox", "alert('Primero seleccione un cliente');", true);
                string script = "function f(){$find(\"" + RadWindow1.ClientID + "\").show(); Sys.Application.remove_load(f);}Sys.Application.add_load(f);";
                ScriptManager.RegisterStartupScript(Page, Page.GetType(), "key", script, true);
                return;
            }
            calcularValorTarifa();
        }

        protected void RadGrid1_ItemCommand(object sender, GridCommandEventArgs e)
        {
            GridDataItem item = e.Item as GridDataItem;
            int cod = v.validaNumInt(item["COD"].Text);
            lblIdVenta.Text = cod.ToString();
            if (e.CommandName == "Aprobar")
            {
                Clases.sqlMetodos sql = new Clases.sqlMetodos();
                sql.EjecutarComando("update GTCLIENTESSERVICIOS SET estadoAprobado = 'APROBADO' WHERE SEC = " + lblIdVenta.Text + "", null);
                CargaGrid();
            }
        }
        void CargaGrid()
        {
            DataTable dt = new DataTable();
            Clases.sqlMetodos sql = new Clases.sqlMetodos();
            dt = sql.EjecutarConsulta("SELECT  proceso as PROCESO,VENDEDOR.nombre AS VENDEDOR,CONVERT(varchar,fechaVenta,103) as fechaVenta,CONVERT(varchar,fechaEntrega,103) as fechaEntrega,datediff(DAY, fechaVenta, fechaEntrega) AS DIASTRANSCURRIDOS,GTCLIENTESSERVICIOS.SEC AS COD, CLIENTES.nombreRazonSocial as CLIENTE, GTSERVICIOS.descripcion AS SERVICIO, DETALLE,ESPECIFICACIONES,OBSERVACION,gtserviciotipo.descripcion as serviciotipo,gtivaperiodicidad.descripcion as periodicidad,ESTADOAPROBADO"
                 + " ,GTCLIENTESSERVICIOS.anio + '  ' + isnull(GTCLIENTESSERVICIOS.mes,'') + '  ' + isnull(GTCLIENTESSERVICIOS.anioHasta,'') + '  ' + isnull(GTCLIENTESSERVICIOS.mesHasta,'') as tiempo  FROM     GTCLIENTESSERVICIOS left outer JOIN"
                 + " GTIVAPERIODICIDAD ON GTCLIENTESSERVICIOS.PERIODICIDAD = GTIVAPERIODICIDAD.idPeriodicidad left outer JOIN "
                 + " GTSERVICIOTIPO ON GTCLIENTESSERVICIOS.IDSERVICIOTIPO = GTSERVICIOTIPO.idTipoServicio left outer JOIN "
                 + " GTSERVICIOS ON GTCLIENTESSERVICIOS.idServicio = GTSERVICIOS.idServicio left outer JOIN "
                 + " CLIENTES ON GTCLIENTESSERVICIOS.idCliente = CLIENTES.codCliente left outer JOIN "
                 + " VENDEDOR ON GTCLIENTESSERVICIOS.idVendedor1 = VENDEDOR.sec WHERE idCliente = " + lblIdCliente.Text + " AND GTCLIENTESSERVICIOS.ESTADO <> 'ELIMINADO' AND ESTADOAPROBADO IN ('PENDIENTE','Pendiente Aprobación') order by GTCLIENTESSERVICIOS.sec DESC", null).Tables[0];
            RadGrid1.DataSource = dt;
            RadGrid1.DataBind();


            dt = sql.EjecutarConsulta("SELECT  proceso as PROCESO,VENDEDOR.nombre AS VENDEDOR,CONVERT(varchar,fechaVenta,103) as fechaVenta,CONVERT(varchar,fechaEntrega,103) as fechaEntrega,datediff(DAY, fechaVenta, fechaEntrega) AS DIASTRANSCURRIDOS,GTCLIENTESSERVICIOS.SEC AS COD, CLIENTES.nombreRazonSocial as CLIENTE, GTSERVICIOS.descripcion AS SERVICIO, DETALLE,ESPECIFICACIONES,OBSERVACION,gtserviciotipo.descripcion as serviciotipo,gtivaperiodicidad.descripcion as periodicidad,ESTADOAPROBADO"
                 + " ,GTCLIENTESSERVICIOS.anio + '  ' + isnull(GTCLIENTESSERVICIOS.mes,'') + '  ' + isnull(GTCLIENTESSERVICIOS.anioHasta,'') + '  ' + isnull(GTCLIENTESSERVICIOS.mesHasta,'') as tiempo FROM     GTCLIENTESSERVICIOS left outer JOIN"
                 + " GTIVAPERIODICIDAD ON GTCLIENTESSERVICIOS.PERIODICIDAD = GTIVAPERIODICIDAD.idPeriodicidad left outer JOIN "
                 + " GTSERVICIOTIPO ON GTCLIENTESSERVICIOS.IDSERVICIOTIPO = GTSERVICIOTIPO.idTipoServicio left outer JOIN "
                 + " GTSERVICIOS ON GTCLIENTESSERVICIOS.idServicio = GTSERVICIOS.idServicio left outer JOIN "
                 + " CLIENTES ON GTCLIENTESSERVICIOS.idCliente = CLIENTES.codCliente left outer JOIN "
                 + " VENDEDOR ON GTCLIENTESSERVICIOS.idVendedor1 = VENDEDOR.sec WHERE idCliente = " + lblIdCliente.Text + " AND GTCLIENTESSERVICIOS.ESTADO <> 'ELIMINADO' AND ESTADOAPROBADO = 'APROBADO' order by GTCLIENTESSERVICIOS.sec DESC", null).Tables[0];
            RadGrid2.DataSource = dt;
            RadGrid2.DataBind();
        }
        protected void RadGrid2_ItemCommand(object sender, GridCommandEventArgs e)
        {
            GridDataItem item = e.Item as GridDataItem;
            int cod = v.validaNumInt(item["COD"].Text);
            lblIdVenta.Text = cod.ToString();
          
            if (e.CommandName == "Desaprobar")
            {
                Clases.sqlMetodos sql = new Clases.sqlMetodos();
                sql.EjecutarComando("update GTCLIENTESSERVICIOS SET estadoAprobado = 'Pendiente Aprobación' WHERE SEC = " + lblIdVenta.Text + "", null);
                CargaGrid();
            }
        }

    

        protected void ddlIva_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (v.validaNumInt (lblIdCliente.Text) == 0)
            {
                ScriptManager.RegisterClientScriptBlock(this, GetType(), "msgbox", "alert('Primero seleccione un cliente');", true);
                string script = "function f(){$find(\"" + RadWindow1.ClientID + "\").show(); Sys.Application.remove_load(f);}Sys.Application.add_load(f);";
                ScriptManager.RegisterStartupScript(Page, Page.GetType(), "key", script, true);
                return;
            }
            calculoTotal();
        }

        protected void Button1_Click(object sender, EventArgs e)
        {
            int idVenta = v.validaNumInt(lblIdVenta.Text);
            if (idClienteSeleccionado() == 0)
            {
                ScriptManager.RegisterClientScriptBlock(this, GetType(), "msgbox", "alert('POR FAVOR, SELECCIONE UN CLIENTE');", true);
                string script = "function f(){$find(\"" + RadWindow1.ClientID + "\").show(); Sys.Application.remove_load(f);}Sys.Application.add_load(f);";
                ScriptManager.RegisterStartupScript(Page, Page.GetType(), "key", script, true);
                return;
            }
            if (txtFechaVenta.SelectedDate == null)
            {
                ScriptManager.RegisterClientScriptBlock(this, GetType(), "msgbox", "alert('POR FAVOR, SELECCIONE FECHA DE VENTA');", true);
                string script  = "function f(){$find(\"" + RadWindow1.ClientID + "\").show(); Sys.Application.remove_load(f);}Sys.Application.add_load(f);";
                ScriptManager.RegisterStartupScript(Page, Page.GetType(), "key", script, true);
                return;
            }
            if (txtAnioInicio.Visible == true)
            {
                if (txtAnioInicio.Text == "")
                {
                    ScriptManager.RegisterClientScriptBlock(this, GetType(), "msgbox", "alert('POR FAVOR, INGRESE AÑO');", true);
                    string script  = "function f(){$find(\"" + RadWindow1.ClientID + "\").show(); Sys.Application.remove_load(f);}Sys.Application.add_load(f);";
                    ScriptManager.RegisterStartupScript(Page, Page.GetType(), "key", script, true);
                    return;
                }
            }
            if (ddlMesInicio.Visible == true)
            {
                if (ddlMesInicio.SelectedIndex == 0)
                {
                    ScriptManager.RegisterClientScriptBlock(this, GetType(), "msgbox", "alert('POR FAVOR, INGRESE MES');", true);
                    string script = "function f(){$find(\"" + RadWindow1.ClientID + "\").show(); Sys.Application.remove_load(f);}Sys.Application.add_load(f);";
                    ScriptManager.RegisterStartupScript(Page, Page.GetType(), "key", script, true);
                    return;
                }
            }
            
            string proceso = numProceso(txtFechaVenta.SelectedDate.Value.Year);
            using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                Boolean grabar = false;
                Datos.GTCLIENTESSERVICIOS c = new Datos.GTCLIENTESSERVICIOS();
                try
                {
                    c = db.GTCLIENTESSERVICIOS.Single(a => a.sec == idVenta);
                }
                catch
                {
                    grabar = true;
                }
                c.fechaRegistro = txtFechaVenta.SelectedDate.Value;
                c.FechaVenta = txtFechaVenta.SelectedDate;
                c.NumCotizacion = txtCotizacion.Text;
                c.proceso = proceso;

                c.total = v.validaNum(lblTotal.Text);

                c.iva = v.validaNum(lblValorIva.Text);
                c.anticipo = v.validaNum(txtAnticipo.Text);
                c.condicionesPago = v.validaNum(ddlCondiciones.SelectedValue).ToString();

                c.Especificaciones = txtEspecificaciones.Text;

                c.FechaEntrega = txtFechaEntrega.SelectedDate;

                c.idCliente = idClienteSeleccionado();
                c.idServicio = v.validaNumInt(ddlServicios.SelectedValue);
                c.idVendedor1 = v.validaNumInt(lblIdVendedor.Text);
                c.idVendedor2 = v.validaNumInt(cbxVendedor2.SelectedValue);
                c.porcentajeIva = v.validaNum(ddlIva.SelectedValue);

                c.estadoAprobado = "APROBADO";
                c.aprobacion = "AUTORIZADO";
                lblAprobado.Text = "AUTORIZADO";
                c.estadoEliminado = "NO";
                c.valor = v.validaNum(txtValorSolicitar.Text);

                if (txtAnioInicio.Visible == true)
                    c.anio = txtAnioInicio.Text;
                if (ddlMesInicio.Visible == true)
                    c.mes = ddlMesInicio.SelectedValue;
                if (txtAnioFinal.Visible == true)
                    c.anioHasta = txtAnioFinal.Text;
                if (ddlMesFinal.Visible == true)
                    c.mesHasta = ddlMesFinal.SelectedValue;

                c.cargoExtra = v.validaNum(txtExtra.Text);
                c.lineaServicio = ddlServicioLinea.SelectedValue;
                int idUser = (int)Session["userId"];
                c.idUser = idUser;
                c.estado = "PROCESADO";
                c.periodicidad = v.validaNumInt(ddlPeriodicidad.SelectedValue);
                c.idEjecutivoCuenta = v.validaNumInt(ddlEjecutivoCuenta.SelectedValue);
                if (grabar == true)
                    db.GTCLIENTESSERVICIOS.Add(c);
                db.SaveChanges();
                grabaRequisitos(c.sec);
                limpiar();
                cargaRenovaciones();
                //CargaGrid();
                ScriptManager.RegisterClientScriptBlock(this, GetType(), "msgbox", "alert('TRANSACCIÓN REGISTRADA');", true);
                return;
            }
        }
        void limpiar()
        {
            lblVendedor.Text = "";
            lblEstado.Text = "";
            lblIdPeriodo.Text = "0";
            txtFechaVenta.SelectedDate = null;
            txtCotizacion.Text = "";
            lblNumProceso.Text = "";

            lblTotal.Text = "";
            txtValorSolicitar.Text = "";
            lblValorIva.Text = "";
            txtAnticipo.Text = "";
            ddlCondiciones.SelectedIndex = 0;

            txtEspecificaciones.Text = "";

            txtFechaEntrega.SelectedDate = null;

            txtDetalle.Text = "";
            txtExtra.Text = "";
            txtAnioInicio.Text = "";
            txtAnioFinal.Text = "";
            ddlMesInicio.SelectedIndex = 0;
            ddlMesFinal.SelectedIndex = 0;

            try
            {
                ddlServicios.SelectedIndex = 0;

            }
            catch
            {

            }

            try
            {
                cbxVendedor.SelectedIndex = 0;
            }
            catch (Exception)
            {
            }
            try
            {
                cbxVendedor2.SelectedIndex = 0;
            }
            catch
            {

            }

            lblAprobado.Text = "";
            lblIdVenta.Text = "";
            chkRequisitos.Items.Clear();
            rdgRequisitos.DataSource = new string[] { };
            rdgRequisitos.DataBind();
            RadGrid1.DataSource = new string[] { };
            RadGrid1.DataBind();
            RadGrid2.DataSource = new string[] { };
            RadGrid2.DataBind();
            RadGrid3.DataSource = new string[] { };
            RadGrid3.DataBind();
            pnlRequisitos.Visible = false;
            lblPeriodo.Visible = false;
            lblAnioHasta.Visible = false;
            lblAnioInicio.Visible = false;
            lblMesHasta.Visible = false;
            lblMesInicio.Visible = false;
            txtAnioFinal.Visible = false;
            txtAnioInicio.Visible = false;
            ddlMesFinal.Visible = false;
            ddlMesInicio.Visible = false;

        }

        protected void Button2_Click(object sender, EventArgs e)
        {
            int idVenta = v.validaNumInt(lblIdVenta.Text);
            string script = "";
            if (idClienteSeleccionado() == 0)
            {
                ScriptManager.RegisterClientScriptBlock(this, GetType(), "msgbox", "alert('POR FAVOR, SELECCIONE UN CLIENTE');", true);
                script = "function f(){$find(\"" + RadWindow1.ClientID + "\").show(); Sys.Application.remove_load(f);}Sys.Application.add_load(f);";
                ScriptManager.RegisterStartupScript(Page, Page.GetType(), "key", script, true);
                return;
            }
            if (pnlRequisitos.Visible == true)
            {
                if (rdgRequisitos.Items.Count > 0)
                {
                    for (int i = 0; i < rdgRequisitos.Items.Count; i++)
                    {
                        RadioButton rdgSI = (RadioButton)rdgRequisitos.Items[i].FindControl("rdgSI");
                        RadioButton rdgNA = (RadioButton)rdgRequisitos.Items[i].FindControl("rdgNA");
                        if (rdgSI.Checked == false && rdgNA.Checked == false)
                        {
                            ScriptManager.RegisterClientScriptBlock(this, GetType(), "msgbox", "alert('POR FAVOR, DEBE SELECCIONAR LOS REQUISITOS');", true);
                            script  = "function f(){$find(\"" + RadWindow1.ClientID + "\").show(); Sys.Application.remove_load(f);}Sys.Application.add_load(f);";
                            ScriptManager.RegisterStartupScript(Page, Page.GetType(), "key", script, true);
                            return;
                        }
                    }
                }
            }
            string proceso = numProceso(txtFechaVenta.SelectedDate.Value.Year);
            using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                Datos.GTCLIENTESSERVICIOS c = new Datos.GTCLIENTESSERVICIOS();

                c.fechaRegistro = txtFechaVenta.SelectedDate.Value;
                c.FechaVenta = txtFechaVenta.SelectedDate;
                c.NumCotizacion = txtCotizacion.Text;
                c.proceso = proceso;

                c.total = v.validaNum(lblTotal.Text);

                c.iva = v.validaNum(lblValorIva.Text);
                c.anticipo = v.validaNum(txtAnticipo.Text);
                c.condicionesPago = v.validaNum(ddlCondiciones.SelectedValue).ToString();

                c.Especificaciones = txtEspecificaciones.Text;

                c.FechaEntrega = txtFechaEntrega.SelectedDate;

                c.idCliente = idClienteSeleccionado();
                c.idServicio = v.validaNumInt(ddlServicios.SelectedValue);
                c.idVendedor1 = v.validaNumInt(lblIdVendedor.Text);
                c.idVendedor2 = v.validaNumInt(cbxVendedor2.SelectedValue);
                c.porcentajeIva = v.validaNum(ddlIva.SelectedValue);
                c.aprobacion = "NO AUTORIZADO";
                lblAprobado.Text = "NO AUTORIZADO";
                c.estadoAprobado = "Pendiente Aprobación";
                c.estadoEliminado = "NO";

                c.valor = v.validaNum(txtValorSolicitar.Text);

                c.anio = txtAnioInicio.Text;
                if (ddlMesInicio.SelectedIndex > 0)
                    c.mes = ddlMesInicio.SelectedValue;
                c.anioHasta = txtAnioFinal.Text;
                if (ddlMesFinal.SelectedIndex > 0)
                    c.mesHasta = ddlMesFinal.SelectedValue;
                c.Detalle = txtDetalle.Text;
                c.cargoExtra = v.validaNum(txtExtra.Text);
                c.lineaServicio = ddlServicioLinea.SelectedValue;
                int idUser = (int)Session["userId"];
                c.idUser = idUser;
                c.estado = "PROCESADO";
                c.periodicidad = v.validaNumInt(ddlPeriodicidad.SelectedValue);
                c.idEjecutivoCuenta = v.validaNumInt(ddlEjecutivoCuenta.SelectedValue);
                db.GTCLIENTESSERVICIOS.Add(c);
                db.SaveChanges();
                grabaRequisitos(c.sec);
                limpiar();
                cargaRenovaciones();
                mostrarMensaje("TRANSACCIÓN REGISTRADA");
            }
        }
        void cargarPeriodicidadServ()
        {
            Clases.sqlMetodos sql = new Clases.sqlMetodos();
            try
            {
                rdgServiciosPeriodicos.DataSource = sql.EjecutarConsulta("select sec, (SELECT descripcion tipo FROM GTIVAPERIODICIDAD where GTIVAPERIODICIDAD.idPeriodicidad = GTCLIENTEPERIODSERV.idPeriodicidad) as Periodicidad,(SELECT descripcion FROM GTSERVICIOTIPO where GTSERVICIOTIPO.idTipoServicio = GTCLIENTEPERIODSERV.idServicioTipo) as ServicioTipo,(SELECT descripcion FROM GTSERVICIOS where GTSERVICIOS.idServicio = GTCLIENTEPERIODSERV.idServicio) as Servicio from GTCLIENTEPERIODSERV where idCliente = " + lblIdCliente.Text + " and estado = 'true'", null).Tables[0];
                rdgServiciosPeriodicos.DataBind();
            }
            catch
            {

            }
            ddlPeriodicidad.SelectedIndex = 0;
        }

        void cargaEjecutivo()
        {
            Clases.sqlMetodos sql = new Clases.sqlMetodos();
            DataTable dt;
            dt = sql.EjecutarConsulta("select usu_nombre, idEjecutivoCuenta from usuario,gtEjecutivoCuenta where idUsuario = usu_secuencial", null).Tables[0];
            ddlEjecutivoCuenta.DataTextField = "usu_nombre";
            ddlEjecutivoCuenta.DataValueField = "idEjecutivoCuenta";
            ddlEjecutivoCuenta.DataSource = dt;
            ddlEjecutivoCuenta.DataBind();
            ddlEjecutivoCuenta.Items.Insert(0, "Seleccione Ejecutivo");
        }
        void cargaFechaDeclaracionSRI()
        {
            try
            {
                int idCli = v.validaNumInt(lblIdCliente.Text);
                string txtNIdentNat = db.CLIENTES.Single(a => a.codCliente == idCli).numeroIdentificacion;
                string f = txtNIdentNat.Substring(8, 1);
                Datos.GTFECHADECLARACIONSRI gt = new Datos.GTFECHADECLARACIONSRI();
                gt = db.GTFECHADECLARACIONSRI.Single(a => a.digitoVerificador == f);
                string num = gt.resultado;
                if (txtFechaVenta.SelectedDate == null)
                    return;
                DateTime fechaBase = txtFechaVenta.SelectedDate.Value;
                DateTime fecha = Convert.ToDateTime(fechaBase.Year + "/" + fechaBase.Month + "/" + num);
                txtFechaEntrega.SelectedDate = fecha;
            }
            catch
            {

            }

        }
        void cargaTipoPeriodo()
        {
            ddlMesInicio.DataSource = db.GTPERIODICIDADTIPO.ToList();
            ddlMesInicio.DataTextField = "descripcion";
            ddlMesInicio.DataValueField = "idPeriodoTipo";
            ddlMesInicio.DataBind();
            ddlMesInicio.Items.Insert(0, "Seleccione mes");

            ddlMesFinal.DataSource = db.GTPERIODICIDADTIPO.ToList();
            ddlMesFinal.DataTextField = "descripcion";
            ddlMesFinal.DataValueField = "idPeriodoTipo";
            ddlMesFinal.DataBind();
            ddlMesFinal.Items.Insert(0, "Seleccione mes");
        }
        void cargaRequisitos()
        {
            using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                try
                {
                    string idServ = ddlServicios.SelectedValue;
                    chkRequisitos.DataSource = db.GTDEVOLUCIONREQPARAM.Where(a => a.estado == true).ToList().OrderBy(b => b.descripcion); //&& a.idDevReq.Contains(idServ)
                    chkRequisitos.DataTextField = "descripcion";
                    chkRequisitos.DataValueField = "idDevolucionRequisitos";
                    chkRequisitos.DataBind();
                    foreach (System.Web.UI.WebControls.ListItem requisito in chkRequisitos.Items)
                        requisito.Text = requisitoLista.ConInicialMayuscula(requisito.Text);
                }
                catch (Exception ex)
                {
                    string error = ex.Message;
                }

            }
        }

        void cargaPeriodicidad()
        {
            try
            {
                Clases.sqlMetodos sql = new Clases.sqlMetodos();

                ddlPeriodicidad.DataSource = sql.EjecutarConsulta("select * from GTIVAPERIODICIDAD", null).Tables[0];// db.GTIVAPERIODICIDAD.Where(a => a.tipo.Contains("ivaPer")).ToList();
                ddlPeriodicidad.DataTextField = "descripcion";
                ddlPeriodicidad.DataValueField = "idPeriodicidad";
                ddlPeriodicidad.DataBind();
            }
            catch
            {

            }
        }

        void cargaCondiciones()
        {
            ddlCondiciones.DataTextField = "descripcion";
            ddlCondiciones.DataValueField = "idCondicion";
            ddlCondiciones.DataSource = db.GTCONDICIONES.Where(a => a.estado == true && (a.IdCondicion == 1 || a.IdCondicion == 2)).OrderBy(a => a.IdCondicion).ToList();
            ddlCondiciones.DataBind();
            ddlCondiciones.Items.Insert(0, "Seleccione Condiciones");
        }
        void cargaIva()
        {

            ddlIva.DataTextField = "descripcion";
            ddlIva.DataValueField = "valor";
            ddlIva.DataSource = db.PORCENTAJEIVA.Where(a => a.estadoTributario == "A").ToList();
            ddlIva.DataBind();
        }
        
     
        protected void Button4_Click(object sender, EventArgs e)
        {
            Button2_Click(sender, e);
        }

        protected void Button3_Click(object sender, EventArgs e)
        {

        }

        protected void nuevo_Click1(object sender, EventArgs e)
        {
            limpiar();
        }
    }
}
