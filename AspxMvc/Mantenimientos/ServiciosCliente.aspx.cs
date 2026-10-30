using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.UI;
using System.Web.UI.WebControls;
using System.Data;
using Telerik.Web.UI;

namespace AspxMvc.Mantenimientos
{
    public partial class ServiciosCliente : System.Web.UI.Page
    {
        Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities();
        Clases.valida v = new Clases.valida();
        Clases.sqlMetodos sql = new Clases.sqlMetodos();

        protected void Page_Load(object sender, EventArgs e)
        {
            if (!IsPostBack)
            {
                string op = Request.QueryString["op"];
                if (op == "nuevo")
                {
                    lblTituloBusqueda.Text = "SELECCIONE EL CLIENTE PARA AGREGAR UN SERVICIO";
                }
                else if (op == "editar")
                {
                    lblTituloBusqueda.Text = "SELECCIONE EL CLIENTE PARA EDITAR SERVICIOS";
                }
                else
                {
                    lblTituloBusqueda.Text = "PARÁMETROS DE BÚSQUEDA";
                }

                cargarPeriodicidad();
                if (Request.QueryString["idCli"] != null)
                {
                    int idCli = v.validaNumInt(Request.QueryString["idCli"].ToString());
                    if (idCli > 0)
                    {
                        CargarCliente(idCli);
                    }
                }
            }
        }

        void cargarPeriodicidad()
        {
            ddlPeriodicidad.DataSource = db.GTIVAPERIODICIDAD.Where(a => a.estado == true).ToList();
            ddlPeriodicidad.DataTextField = "descripcion";
            ddlPeriodicidad.DataValueField = "idPeriodicidad";
            ddlPeriodicidad.DataBind();
            ddlPeriodicidad.Items.Insert(0, new ListItem("Seleccione periodicidad", ""));
        }

        protected void btnBuscarCliente_Click(object sender, EventArgs e)
        {
            lblMensajeError.Text = "";
            RadGridClientesBusqueda.Visible = false;
            pnlServicios.Visible = false;
            
            Datos.CLIENTES cliente = ObtenerClienteSeleccionado(txtIdentificacion) ?? ObtenerClienteSeleccionado(txtNombreC);

            if (cliente != null)
            {
                CargarCliente(cliente.codCliente);
            }
            else
            {
                string cedula = txtIdentificacion.Text.Trim();
                string nombre = Clases.FiltrosAutomaticos.Texto(this, txtNombreC, txtNombreC.Text).Trim();
                string searchTerm = !string.IsNullOrEmpty(cedula) ? cedula : nombre;
                
                if (!string.IsNullOrEmpty(searchTerm))
                {
                    var clientesMatches = !string.IsNullOrEmpty(cedula)
                        ? db.CLIENTES.Where(c => c.estado == "A" && c.numeroIdentificacion.StartsWith(cedula)).ToList()
                        : db.CLIENTES.Where(c => c.estado == "A" && c.nombreRazonSocial.Contains(nombre)).ToList();
                    
                    if (clientesMatches.Count == 1)
                    {
                        CargarCliente(clientesMatches[0].codCliente);
                    }
                    else if (clientesMatches.Count > 1)
                    {
                        RadGridClientesBusqueda.DataSource = clientesMatches;
                        RadGridClientesBusqueda.DataBind();
                        RadGridClientesBusqueda.Visible = true;
                        lblMensajeError.Text = "Se encontraron múltiples coincidencias. Seleccione el cliente deseado en la tabla inferior.";
                        lblMensajeError.ForeColor = System.Drawing.Color.Orange;
                    }
                    else
                    {
                        lblMensajeError.Text = "No se encontró un cliente con esos parámetros.";
                        lblMensajeError.ForeColor = System.Drawing.Color.Red;
                        lblNombreCliente.Text = "";
                        lblIdCliente.Text = "";
                    }
                }
                else
                {
                    lblMensajeError.Text = "Ingrese una cédula/RUC o seleccione un cliente por nombre.";
                    lblMensajeError.ForeColor = System.Drawing.Color.Red;
                    return;
                }
            }
        }

        Datos.CLIENTES ObtenerClienteSeleccionado(RadAutoCompleteBox buscador)
        {
            if (buscador.Entries.Count == 0)
                return null;

            int codCliente;
            string valor = buscador.Entries[buscador.Entries.Count - 1].Value;
            return int.TryParse(valor, out codCliente)
                ? db.CLIENTES.FirstOrDefault(c => c.codCliente == codCliente && c.estado == "A")
                : null;
        }

        protected void RadGridClientesBusqueda_ItemCommand(object sender, Telerik.Web.UI.GridCommandEventArgs e)
        {
            if (e.CommandName == "SeleccionarCliente")
            {
                int codCliente;
                if (int.TryParse(e.CommandArgument.ToString(), out codCliente))
                {
                    CargarCliente(codCliente);
                    RadGridClientesBusqueda.Visible = false;
                    lblMensajeError.Text = "";
                }
            }
        }

        void CargarCliente(int idCli)
        {
            var cliente = db.CLIENTES.FirstOrDefault(c => c.codCliente == idCli);
            if (cliente != null)
            {
                lblIdCliente.Text = cliente.codCliente.ToString();
                lblNombreCliente.Text = cliente.nombreRazonSocial != null ? cliente.nombreRazonSocial.Trim() : "";
                pnlServicios.Visible = true;
                RadGridServicios.Rebind();
            }
        }

        protected void ddlLineaServicio_SelectedIndexChanged(object sender, EventArgs e)
        {
            cargaServicios();
        }

        void cargaServicios()
        {
            string linea = ddlLineaServicio.SelectedValue;
            string cond = "";
            
            if (linea == "Tributaria") 
                cond = "WHERE descripcion COLLATE Latin1_General_CI_AI IN ('ANEXO GASTOS PERSONALES', 'ANEXO PATRIMONIAL', 'ANEXO RELACION DEPENDENCIA', 'ASESORIA TRIBUTARIA', 'ACTUALIZACION RUC', 'DECLARACION DE HERENCIAS', 'DECLARACION IVA', 'DECLARACION RENTA', 'OTRAS DECLARACIONES', 'DEVOLUCION IVA DISCAPACITADOS', 'DEVOLUCION IVA TERCERA EDAD', 'FACTURACION ELECTRONICA', 'PAQUETE DE FACTURACION', 'FIRMA ELECTRONICA', 'PROYECCION DE GASTOS', 'DEVOLUCION DE RETENCION EN LA FUENTE DE IVA EMPRESAS', 'DEVOLUCION DE RETENCION EN LA FUENTE DE IVA NATURALES', 'RECLAMO DE IVA NATURALES', 'RECLAMO DE RENTA NATURALES', 'REPORTE INGRESOS Y EGRESOS')";
            else if (linea == "Municipal") 
                cond = "WHERE descripcion IN ('ASESORIA MUNICIPAL', 'BAJA DE OBLIGACIONES MUNICIPALES', 'GENERACION PATENTE ANUAL', 'LICENCIA LUAE', 'IGUALACION PATENTE DESDE 3 años', 'SOLICITUD DE PRESCRIPCION', 'OBTENCION CLAVE MUNICIPIO')";
            else if (linea == "Laboral") 
                cond = "WHERE descripcion IN ('ANEXO RDEP', 'ASESORIA LABORAL', 'CERRAR ACTAS DE FINIQUITO', 'CREAR CONTRATOS EN EL SUT', 'CARGA DE DECIMOS Y UTILIDADES SUT', 'CREAR AVISOS DE ENTRADA Y SALIDA', 'CUADRE DE PLANILLAS DE APORTES IESS', 'GENERACION COMPROBANTES DE PAGO', 'OBTENCION CLAVE IESS PATRONAL Y SUT', 'REPORTE HORAS EXTRAS', 'ELABORACION DE CONTRATO TRABAJO', 'LEGALIZACION ACTA DE FINIQUITO', 'LEGALIZACION CONTRATO TRABAJO', 'LEGALIZACION DECIMOS', 'AVISO DE ENTRADA IESS', 'AVISO DE SALIDA IESS', 'NOMINA PAQUETE BASICO', 'NOMINA PAQUETE IDEAL', 'NOMINA PAQUETE PREMIUM')";
            else if (linea == "Contable") 
                cond = "WHERE descripcion IN ('CONTABILIDAD')";
            else if (linea == "Legal") 
                cond = "WHERE descripcion IN ('ASISTENCIA LEGAL')";
            else if (linea == "Otros") 
                cond = "WHERE descripcion IN ('SERVICIO A DOMICILIO', 'CAPACITACION', 'OTROS SERVICIOS', 'REEMBOLSO DE GASTOS')";

            if (string.IsNullOrEmpty(cond))
            {
                cbxServicios.Items.Clear();
                cbxServicios.Items.Insert(0, new ListItem("Seleccione servicio", ""));
                return;
            }

            DataTable servicios = sql.EjecutarConsulta("select * from gtServicios " + cond, null).Tables[0];
            cbxServicios.DataSource = servicios;
            cbxServicios.DataTextField = "descripcion";
            cbxServicios.DataValueField = "idServicio";
            cbxServicios.DataBind();
            cbxServicios.Items.Insert(0, new ListItem("Seleccione servicio", ""));
        }

        protected void btnAgregarServicio_Click(object sender, ImageClickEventArgs e)
        {
            lblMensajeError.Text = "";
            int idCliente = v.validaNumInt(lblIdCliente.Text);
            if (idCliente == 0) return;

            if (cbxServicios.SelectedValue == "" || ddlPeriodicidad.SelectedValue == "")
            {
                lblMensajeError.Text = "Seleccione el servicio y la periodicidad.";
                return;
            }

            int idServicio = v.validaNumInt(cbxServicios.SelectedValue);
            int idPeriodicidad = v.validaNumInt(ddlPeriodicidad.SelectedValue);

            bool existe = db.GTCLIENTEPERIODSERV.Any(x => x.idCliente == idCliente && x.idServicio == idServicio && x.estado == true);
            if (existe)
            {
                lblMensajeError.Text = "Este servicio ya está asignado al cliente.";
                return;
            }

            Datos.GTCLIENTEPERIODSERV c = new Datos.GTCLIENTEPERIODSERV();
            c.idPeriodicidad = idPeriodicidad;
            c.idServicioTipo = 0;
            c.idCliente = idCliente;
            c.idServicio = idServicio;
            c.observacion = txtObs.Text.Trim();
            c.estado = true;
            if (txtInicioServicio.SelectedDate != null)
                c.fechaInicioServicio = txtInicioServicio.SelectedDate;

            db.GTCLIENTEPERIODSERV.Add(c);
            db.SaveChanges();

            txtObs.Text = "";
            cbxServicios.SelectedIndex = 0;
            ddlPeriodicidad.SelectedIndex = 0;
            txtInicioServicio.Clear();

            RadGridServicios.Rebind();
        }

        protected void RadGridServicios_NeedDataSource(object sender, GridNeedDataSourceEventArgs e)
        {
            int idCliente = v.validaNumInt(lblIdCliente.Text);
            if (idCliente > 0)
            {
                string s = "select c.sec, p.descripcion as periodicidad, s.descripcion as Servicio, c.fechaInicioServicio, c.observacion " +
                           "from GTCLIENTEPERIODSERV c " +
                           "join GTIVAPERIODICIDAD p on c.idPeriodicidad = p.idPeriodicidad " +
                           "join GTSERVICIOS s on c.idServicio = s.idServicio " +
                           "where c.idCliente = " + idCliente + " and c.estado = 1";
                           
                DataTable dt = sql.EjecutarConsulta(s, null).Tables[0];
                RadGridServicios.DataSource = dt;
            }
        }

        protected void RadGridServicios_ItemCommand(object sender, GridCommandEventArgs e)
        {
            if (e.CommandName == "Eliminar")
            {
                GridDataItem item = e.Item as GridDataItem;
                int sec = v.validaNumInt(item["sec"].Text);
                var reg = db.GTCLIENTEPERIODSERV.FirstOrDefault(x => x.sec == sec);
                if (reg != null)
                {
                    reg.estado = false;
                    db.SaveChanges();
                    RadGridServicios.Rebind();
                }
            }
        }

        protected void btnGuardar_Click(object sender, ImageClickEventArgs e)
        {
            // Just refresh or show success. Services are added instantly on "btnAgregarServicio"
            lblMensajeError.Text = "Cambios guardados correctamente.";
            lblMensajeError.ForeColor = System.Drawing.Color.Green;
        }
    }
}
