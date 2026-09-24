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
    public partial class InicioCoordinador : System.Web.UI.Page
    {
        Clases.valida v = new Clases.valida();
        protected void Page_Load(object sender, EventArgs e)
        {
            if (Session["userName"] == null)
                Response.Redirect("~/PaginasUsuarios/IngresoSistema.aspx");
            if (Page.IsPostBack == false)
            {
                CargaGrid(v.validaNumInt(DropDownList1.SelectedValue));
            }
        }

        void CargaGrid(int condicion)
        {
            using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                int idVendedor = 0;
                int idUser = (int)Session["userId"];
                string cond = "";
                try
                {
                    idVendedor = int.Parse(db.Usuario.Single(a => a.usu_secuencial == idUser).idVendedor.ToString());
                    
                }
                catch
                {

                }
                if (condicion == 1)
                {
                    cond = " and ATENDIDO = 'false' and idReceptor = " + idUser;
                }
                if (condicion == 2)
                {
                    cond = " and ATENDIDO = 'true' and idReceptor = " + idUser;
                }
                if (condicion == 3)
                {
                    cond = "";
                }
                if (condicion == 4)
                {
                    cond = " and ATENDIDO = 'true' ";
                }
                if (condicion == 5)
                {
                    cond = " and ATENDIDO = 'false' ";
                }

                DataTable dt = new DataTable();
                Clases.sqlMetodos sql = new Clases.sqlMetodos();
                //dt = sql.EjecutarConsulta("SELECT  isnull((select descripcion from gtestadoproceso where idEstadoProc = ESTADOPROCESO),'') as PROCESO,VENDEDOR.nombre AS VENDEDOR,CONVERT(varchar,fechaVenta,103) as fechaVenta, CLIENTES.nombreRazonSocial as CLIENTE, GTSERVICIOS.descripcion AS SERVICIO, DETALLE,OBSERVACIONANALISIS AS OBSERVACION, CONVERT(varchar,FECHAOBSANALISIS,103) AS FECHA"
                //       + " FROM     GTCLIENTESSERVICIOS INNER JOIN"
                //       + " GTSERVICIOS ON GTCLIENTESSERVICIOS.idServicio = GTSERVICIOS.idServicio INNER JOIN "
                //       + " CLIENTES ON GTCLIENTESSERVICIOS.idCliente = CLIENTES.codCliente INNER JOIN "
                //       + " VENDEDOR ON GTCLIENTESSERVICIOS.idVendedor1 = VENDEDOR.sec where ESTADOPROCESO = 2 and OBSERVACIONANALISIS <> ''", null).Tables[0];// WHERE idCliente = " + lblIdCliente.Text + "", null).Tables[0];
                //RadGrid1.DataSource = dt;
                //RadGrid1.DataBind();
                string consulta = "SELECT GTCLIENTESSERVICIOS.sec, GTFLUJOESTADO.sec as COD, CLIENTES.nombreRazonSocial as CLIENTE, GTSERVICIOS.descripcion as SERVICIO, GTFLUJOESTADO.fechaEmisor as FECHA, GTFLUJOESTADO.mensajeEmisor, GTFLUJOESTADO.mensajeReceptor, (select usu_nombre from usuario where usu_secuencial = GTFLUJOESTADO.idEmisor) as VENDEDOR, respuestaLeido" +
                   " ,isnull((select usu_nombre from usuario where usu_secuencial = GTFLUJOESTADO.idReceptor),0) as RecibidoPor,emisorLeido,idEmisor,idReceptor,CONVERT(varchar,fechaVenta,103) as fechaVenta, atendido FROM GTSERVICIOS INNER JOIN" +
                   " GTCLIENTESSERVICIOS ON GTSERVICIOS.idServicio = GTCLIENTESSERVICIOS.idServicio INNER JOIN" +
                          " GTFLUJOESTADO ON GTCLIENTESSERVICIOS.sec = GTFLUJOESTADO.idServicioFlujo INNER JOIN" +
                          " CLIENTES ON GTCLIENTESSERVICIOS.idCliente = CLIENTES.codCliente where ATENDIDO = 'false' and GTFLUJOESTADO.origen = 'FLUJO' and idReceptor = " + idUser;
                DataTable dtFlujo = sql.EjecutarConsulta(consulta, null).Tables[0];
                RadGrid1.DataSource = dtFlujo;
                RadGrid1.DataBind();

                //dt = sql.EjecutarConsulta("SELECT GTCLIENTESSERVICIOS.SEC AS COD,  VENDEDOR.nombre AS VENDEDOR,CONVERT(varchar,fechaVenta,103) as fechaVenta, CLIENTES.nombreRazonSocial as CLIENTE, GTSERVICIOS.descripcion AS SERVICIO, DETALLE,isnull((select descripcion from gtCONDICIONES where idCondicion = condicionesPago),'') AS CONDICIONESPAGO, acuerdoPago,observacionCoordinador,estadoAprobado"
                //       + " FROM     GTCLIENTESSERVICIOS INNER JOIN"
                //       + " GTSERVICIOS ON GTCLIENTESSERVICIOS.idServicio = GTSERVICIOS.idServicio INNER JOIN "
                //       + " CLIENTES ON GTCLIENTESSERVICIOS.idCliente = CLIENTES.codCliente INNER JOIN "
                //       + " VENDEDOR ON GTCLIENTESSERVICIOS.idVendedor1 = VENDEDOR.sec where ESTADOAPROBADO = 'PENDIENTE'", null).Tables[0];// WHERE idCliente = " + lblIdCliente.Text + "", null).Tables[0];
                //RadGrid2.DataSource = dt;
                //RadGrid2.DataBind();

                consulta = "SELECT GTCLIENTESSERVICIOS.sec, GTFLUJOESTADO.sec as COD, CLIENTES.nombreRazonSocial as CLIENTE, GTSERVICIOS.descripcion as SERVICIO, GTCLIENTESSERVICIOS.Detalle AS DETALLE, ISNULL((SELECT TOP 1 descripcion FROM GTCONDICIONES WHERE idCondicion = TRY_CONVERT(int, GTCLIENTESSERVICIOS.condicionesPago)), GTCLIENTESSERVICIOS.condicionesPago) AS condicionesPago, ISNULL(GTCLIENTESSERVICIOS.acuerdoPago, '') AS acuerdoPago, GTFLUJOESTADO.fechaEmisor as FECHA, GTFLUJOESTADO.mensajeEmisor, GTFLUJOESTADO.mensajeReceptor, (select usu_nombre from usuario where usu_secuencial = GTFLUJOESTADO.idEmisor) as VENDEDOR, respuestaLeido,observacionCoordinador, GTCLIENTESSERVICIOS.estadoAprobado" +
                 " ,isnull((select usu_nombre from usuario where usu_secuencial = GTFLUJOESTADO.idReceptor),0) as RecibidoPor,emisorLeido,idEmisor,idReceptor,CONVERT(varchar,fechaVenta,103) as fechaVenta, atendido FROM GTSERVICIOS INNER JOIN" +
                 " GTCLIENTESSERVICIOS ON GTSERVICIOS.idServicio = GTCLIENTESSERVICIOS.idServicio INNER JOIN" +
                        " GTFLUJOESTADO ON GTCLIENTESSERVICIOS.sec = GTFLUJOESTADO.idServicioFlujo INNER JOIN" +
                        " CLIENTES ON GTCLIENTESSERVICIOS.idCliente = CLIENTES.codCliente where GTFLUJOESTADO.origen = 'VENTAS' " + cond;
                dt = sql.EjecutarConsulta(consulta, null).Tables[0];
                RadGrid2.DataSource = dt;
                RadGrid2.DataBind();
                for (int i = 0; i < RadGrid2.Items.Count; i++)
                {
                    string estadoAprobado = RadGrid2.Items[i]["estadoAprobado"].Text;
                    if (estadoAprobado == "PENDIENTE")
                    {
                        estadoAprobado = "Pendiente Aprobación";
                    }

                    DropDownList ddlEstadoServicio = (DropDownList)RadGrid2.Items[i].FindControl("ddlEstadoServicio");
                    if (ddlEstadoServicio != null && ddlEstadoServicio.Items.FindByValue(estadoAprobado) != null)
                    {
                        ddlEstadoServicio.SelectedValue = estadoAprobado;
                    }
                }
                CargarDashboardCoordinador(dtFlujo, dt);

            }
        }

        void CargarDashboardCoordinador(DataTable flujo, DataTable casos)
        {
            int totalFlujo = flujo == null ? 0 : flujo.Rows.Count;
            int totalCasos = casos == null ? 0 : casos.Rows.Count;
            int atendidos = 0;
            int noAtendidos = 0;

            Dictionary<string, int> cargaVendedor = new Dictionary<string, int>();

            if (flujo != null)
            {
                foreach (DataRow row in flujo.Rows)
                {
                    AgregarCargaVendedor(cargaVendedor, row["VENDEDOR"].ToString());
                }
            }

            if (casos != null)
            {
                foreach (DataRow row in casos.Rows)
                {
                    bool atendido = Convert.ToString(row["atendido"]).Equals("true", StringComparison.OrdinalIgnoreCase);
                    if (atendido)
                        atendidos++;
                    else
                        noAtendidos++;

                    AgregarCargaVendedor(cargaVendedor, row["VENDEDOR"].ToString());
                }
            }

            DataTable atencion = new DataTable();
            atencion.Columns.Add("Estado", typeof(string));
            atencion.Columns.Add("Total", typeof(int));
            atencion.Rows.Add("Atendidos", atendidos);
            atencion.Rows.Add("No atendidos", noAtendidos + totalFlujo);

            DataTable vendedores = new DataTable();
            vendedores.Columns.Add("Vendedor", typeof(string));
            vendedores.Columns.Add("Total", typeof(int));
            foreach (KeyValuePair<string, int> item in cargaVendedor.OrderByDescending(a => a.Value).Take(8))
            {
                vendedores.Rows.Add(item.Key, item.Value);
            }

            chartCoordAtencion.DataSource = atencion;
            chartCoordAtencion.DataBind();
            chartCoordVendedor.DataSource = vendedores;
            chartCoordVendedor.DataBind();

            lblCoordFlujo.Text = totalFlujo.ToString();
            lblCoordCasos.Text = totalCasos.ToString();
            lblCoordAtendidos.Text = atendidos.ToString();
            lblCoordNoAtendidos.Text = (noAtendidos + totalFlujo).ToString();
        }

        void AgregarCargaVendedor(Dictionary<string, int> cargaVendedor, string vendedor)
        {
            if (string.IsNullOrWhiteSpace(vendedor))
            {
                vendedor = "Sin asignar";
            }

            if (!cargaVendedor.ContainsKey(vendedor))
            {
                cargaVendedor[vendedor] = 0;
            }

            cargaVendedor[vendedor]++;
        }

        protected void RadGrid2_ItemCommand(object sender, Telerik.Web.UI.GridCommandEventArgs e)
        {
            Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities();
            GridDataItem item = e.Item as GridDataItem;
            int cod = v.validaNumInt(item["COD"].Text);
            int sec = v.validaNumInt(item["sec"].Text);
            if (e.CommandName == "Editar")
            {
                string motivo = (item.FindControl("txtMotivoNegado") as TextBox).Text;
                DropDownList ddlEstadoServicio = (DropDownList)item.FindControl("ddlEstadoServicio");
                if (ddlEstadoServicio.SelectedValue == "PENDIENTE")
                {
                    ScriptManager.RegisterClientScriptBlock(this, GetType(), "decisionPendiente", "alert('Seleccione Aprobar excepción o Rechazar.');", true);
                }
                else
                {
                    bool aprobar = ddlEstadoServicio.SelectedValue == "APROBADO";
                    if (!aprobar && string.IsNullOrWhiteSpace(motivo))
                    {
                        ScriptManager.RegisterClientScriptBlock(this, GetType(), "motivoRechazo", "alert('Ingrese el motivo del rechazo.');", true);
                    }
                    else
                    {
                        int usuarioId = (int)Session["userId"];
                        int tipoUsuario = v.validaNumInt(Convert.ToString(Session["tipouser"]));
                        bool resuelta = VentasFlujoService.ResolverVentaSinAnticipo(sec, aprobar, motivo, usuarioId, tipoUsuario);
                        string mensaje = resuelta
                            ? (aprobar ? "Venta autorizada y enviada al flujo correspondiente." : "Venta sin anticipo rechazada.")
                            : "No fue posible procesar la decisión. Verifique el perfil y el estado de la venta.";
                        ScriptManager.RegisterClientScriptBlock(this, GetType(), "resultadoDecision", "alert('" + mensaje + "');", true);
                    }
                }
            }
            if (e.CommandName == "MensajeReceptor")
            {
                lblIdMensaje.Text = item["COD"].Text;
                int idEmisor = v.validaNumInt(item["idEmisor"].Text);
                string obs = item["MensajeReceptor"].Text;
                string script = "function f(){$find(\"" + RadWindow1.ClientID + "\").show(); Sys.Application.remove_load(f);}Sys.Application.add_load(f);";
                ScriptManager.RegisterStartupScript(Page, Page.GetType(), "key", script, true);

            }
            CargaGrid(v.validaNumInt(DropDownList1.SelectedValue));
        }

        protected void RadGrid1_ItemCommand(object sender, GridCommandEventArgs e)
        {
            GridDataItem item = e.Item as GridDataItem;
            if (e.CommandName == "Editar")
            {
                int cod = v.validaNumInt(item["COD"].Text);
                Clases.sqlMetodos sql = new Clases.sqlMetodos();
                CheckBox chk = (CheckBox)item.FindControl("chkAtendido");
                sql.EjecutarComando("update gtFlujoEstado set atendido = '" + chk.Checked + "' where sec = " + cod, null);
            }


            if (e.CommandName == "MensajeReceptor")
            {
                lblIdMensaje.Text = item["COD"].Text;
                int idEmisor = v.validaNumInt(item["idEmisor"].Text);
                string obs = item["MensajeReceptor"].Text;
                string script = "function f(){$find(\"" + RadWindow1.ClientID + "\").show(); Sys.Application.remove_load(f);}Sys.Application.add_load(f);";
                ScriptManager.RegisterStartupScript(Page, Page.GetType(), "key", script, true);

            }
            CargaGrid(v.validaNumInt(DropDownList1.SelectedValue));
        }
        protected void Button1_Click(object sender, EventArgs e)
        {
            Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities();
            int sec = v.validaNumInt(lblIdMensaje.Text);
            if (txtEnvio.Text.Trim() == "")
            {
                ScriptManager.RegisterClientScriptBlock(this, GetType(), "mensaje", "alert('Ingrese una observación o mensaje');", true);
                return;
            }
            DateTime fecha = DateTime.Today;
            Datos.GTFLUJOESTADO p = new Datos.GTFLUJOESTADO();
            p = db.GTFLUJOESTADO.Single(a => a.sec == sec);
            Clases.sqlMetodos sql = new Clases.sqlMetodos();
            int? idEmisor = p.idEmisor;
            int idUser = (int)Session["userId"];
            if (idUser == idEmisor)
            {
                sql.EjecutarComando("update GTFLUJOESTADO set emisorLeido = 'true' where sec = " + sec + "", null);
                p.estado = "PENDIENTE";
                p.fechaEmisor = DateTime.Today;
                p.idSecOriginal = p.sec;
                p.mensajeEmisor = txtEnvio.Text.Trim();
                p.respuestaLeido = false;
                p.idReceptor = p.idReceptor;
                p.idEmisor = idUser;
                p.mensajeReceptor = null;
                p.fechaReceptor = null;
                p.origen = p.origen;
                p.atendido = false;
                db.GTFLUJOESTADO.Add(p);
                db.SaveChanges();
                CargaGrid(v.validaNumInt(DropDownList1.SelectedValue));
                return;
            }
            if (p.mensajeEmisor != null && p.mensajeReceptor != null)
            {
                sql.EjecutarComando("update GTFLUJOESTADO set emisorLeido = 'true' where sec = " + sec + "", null);
                p.estado = "PENDIENTE";
                p.fechaEmisor = DateTime.Today;
                p.idSecOriginal = p.sec;
                p.mensajeEmisor = txtEnvio.Text.Trim();
                p.respuestaLeido = false;
                p.idReceptor = p.idReceptor;
                p.idEmisor = idUser;
                p.mensajeReceptor = null;
                p.fechaReceptor = null;
                p.origen = p.origen;
                p.atendido = false;
                db.GTFLUJOESTADO.Add(p);
            }
            else
            {
                p.respuestaLeido = true;
                p.estado = "PROCESADO";
                p.mensajeReceptor = txtEnvio.Text.Trim();
                p.fechaReceptor = DateTime.Today;
                p.idSecOriginal = p.sec;
                p.EmisorLeido = false;
            }
            //}
            db.SaveChanges();
            CargaGrid(v.validaNumInt(DropDownList1.SelectedValue));
        }

        protected void DropDownList1_SelectedIndexChanged(object sender, EventArgs e)
        {
            CargaGrid(v.validaNumInt (DropDownList1 .SelectedValue));
        }

        protected void RadGrid2_NeedDataSource(object sender, GridNeedDataSourceEventArgs e)
        {

        }
    }
}
