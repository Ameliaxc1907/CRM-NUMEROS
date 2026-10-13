using AspxMvc.Clases;
using AspxMvc.Datos;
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
    public partial class GTReporteClientesGeneral : System.Web.UI.Page
    {
        protected void Page_Load(object sender, EventArgs e)
        {

            if (Session["userName"] == null)
                Response.Redirect("~/PaginasUsuarios/IngresoSistema.aspx");
            if (Page.IsPostBack == false)
            {
                //cargaTipoPeriodo();
            }
        }
        //void cargaTipoPeriodo()
        //{
        //    using (DB_9AE444_facturacionAvEntities db = new DB_9AE444_facturacionAvEntities())
        //    {
        //        ddlMesSri.DataSource = db.GTPERIODICIDADTIPO.ToList().Where (a=> a.idPeriodoTipo < 13);
        //        ddlMesSri.DataTextField = "descripcion";
        //        ddlMesSri.DataValueField = "idPeriodoTipo";
        //        ddlMesSri.DataBind();

        //        ddlMesMunicipio.DataSource = db.GTPERIODICIDADTIPO.ToList().Where(a => a.idPeriodoTipo < 13);
        //        ddlMesMunicipio.DataTextField = "descripcion";
        //        ddlMesMunicipio.DataValueField = "idPeriodoTipo";
        //        ddlMesMunicipio.DataBind();
        //    }
        //}
        void Consulta()
        {
            List<ClienteObj> l = new List<ClienteObj>();
            sqlMetodos sql = new sqlMetodos();
            string consulta = "";
            //string cond = "";
            DataTable dt;

            consulta = "select * from clientes ";//+ condicion() + ""
            dt = sql.EjecutarConsulta(consulta, null).Tables[0];
            for (int i = 0; i < dt.Rows.Count; i++)
            {
                ClienteObj c = new ClienteObj();
                c.Id = int.Parse(dt.Rows[i]["codCLiente"].ToString());
                c.Nombre = dt.Rows[i]["nombreRazonSocial"].ToString();
                c.Ruc = dt.Rows[i]["numeroIdentificacion"].ToString();
                string inst = "";
                using (DB_9AE444_facturacionAvEntities db = new DB_9AE444_facturacionAvEntities())
                {
                    var ins = db.CLIENTEPASSWORD.Where(a => a.idCliente == c.Id);
                    int cont = 0;
                    foreach (var d in ins)
                    {
                        if (cont > 0)
                            c.InfoInstituciones += "<br>";
                        c.InfoInstituciones += d.Institucion + ":" + d.Password;
                        cont += 1;
                    }
                }
                c.FechaSri = dt.Rows[i]["fechaDeclaracionSRI"].ToString();
                c.FechaMunicipio = dt.Rows[i]["fechaDeclaracionMun"].ToString();
                c.Empresa = dt.Rows[i]["grupo"].ToString();
                c.Representante = dt.Rows[i]["representante"].ToString();
                c.Conexion = dt.Rows[i]["referencia"].ToString();
                c.Direccion = dt.Rows[i]["direccion"].ToString();
                using (DB_9AE444_facturacionAvEntities db = new DB_9AE444_facturacionAvEntities())
                {
                    var ins = db.GTTELEFONOSPARAM.Where(a => a.idCliente == c.Id && a.area == "natural");
                    int cont = 0;
                    foreach (var d in ins)
                    {
                        if (cont > 0)
                            c.Telefono += "<br>";
                        c.Telefono += d.descripcion;
                        cont += 1;

                    }
                }
                //c.Telefono = dt.Rows[i]["telefonoConvencional"].ToString().Trim();
                //if (c.Telefono == "")
                //{
                //    c.Telefono = dt.Rows[i]["celular"].ToString();
                //}
                //else
                //{
                //    if (dt.Rows[i]["celular"].ToString().Trim() != "")
                //        c.Telefono = "/" + dt.Rows[i]["celular"].ToString();
                //}
                using (DB_9AE444_facturacionAvEntities db = new DB_9AE444_facturacionAvEntities())
                {
                    var ins = db.GTEMAILPARAM.Where(a => a.idCliente == c.Id && a.area=="natural");
                    int cont = 0;
                    foreach (var d in ins)
                    {
                        if (cont > 0)
                            c.Correo += "<br>";
                        c.Correo += d.descripcion;
                        cont += 1;

                    }
                }
                //c.Correo = dt.Rows[i]["correo"].ToString();
                c.Actividad = dt.Rows[i]["actividadEconomica"].ToString();
                using (DB_9AE444_facturacionAvEntities db = new DB_9AE444_facturacionAvEntities())
                {
                    var ins = db.GTCLIENTEPERIODSERV.Where(a => a.idCliente == c.Id && a.idServicioTipo == 1);
                    int cont = 0;
                    foreach (var d in ins)
                    {
                        if (cont > 0)
                            c.PeriodicidadGeneral += "<br>";
                        c.PeriodicidadGeneral += db.GTIVAPERIODICIDAD.Single(a => a.idPeriodicidad == d.idPeriodicidad).descripcion;
                        cont += 1;

                    }
                }
                using (DB_9AE444_facturacionAvEntities db = new DB_9AE444_facturacionAvEntities())
                {
                    var ins = db.GTCLIENTEPERIODSERV.Where(a => a.idCliente == c.Id && a.idServicioTipo == 1);
                    int cont = 0;
                    foreach (var d in ins)
                    {
                        if (cont > 0)
                            c.ServiciosPeriodicidadGeneral += "<br>";
                        c.ServiciosPeriodicidadGeneral += db.GTSERVICIOS.Single(a => a.idServicio == d.idServicio).descripcion;
                        cont += 1;

                    }
                }

                using (DB_9AE444_facturacionAvEntities db = new DB_9AE444_facturacionAvEntities())
                {
                    var ins = db.GTCLIENTEPERIODSERV.Where(a => a.idCliente == c.Id && a.idServicioTipo == 2);
                    int cont = 0;
                    foreach (var d in ins)
                    {
                        if (cont > 0)
                            c.PeriodicidadPeriodico += "<br>";
                        c.PeriodicidadPeriodico += db.GTIVAPERIODICIDAD.Single(a => a.idPeriodicidad == d.idPeriodicidad).descripcion;
                        cont += 1;

                    }


                }
                using (DB_9AE444_facturacionAvEntities db = new DB_9AE444_facturacionAvEntities())
                {
                    var ins = db.GTCLIENTEPERIODSERV.Where(a => a.idCliente == c.Id && a.idServicioTipo == 2);
                    int cont = 0;
                    foreach (var d in ins)
                    {
                        if (cont > 0)
                            c.ServiciosPeriodicidadPeriodico += "<br>";
                        c.ServiciosPeriodicidadPeriodico += db.GTSERVICIOS.Single(a => a.idServicio == d.idServicio).descripcion;
                        cont += 1;

                    }


                }


                using (DB_9AE444_facturacionAvEntities db = new DB_9AE444_facturacionAvEntities())
                {
                    var ins = db.GTCLIENTEPERIODSERV.Where(a => a.idCliente == c.Id && a.idServicioTipo == 3);
                    int cont = 0;
                    foreach (var d in ins)
                    {
                        if (cont > 0)
                            c.PeriodicidadDevoluciones += "<br>";
                        c.PeriodicidadDevoluciones += db.GTIVAPERIODICIDAD.Single(a => a.idPeriodicidad == d.idPeriodicidad).descripcion;
                        cont += 1;

                    }


                }
                using (DB_9AE444_facturacionAvEntities db = new DB_9AE444_facturacionAvEntities())
                {
                    var ins = db.GTCLIENTEPERIODSERV.Where(a => a.idCliente == c.Id && a.idServicioTipo == 3);
                    int cont = 0;
                    foreach (var d in ins)
                    {
                        if (cont > 0)
                            c.ServiciosPeriodicidadDevoluciones += "<br>";
                        c.ServiciosPeriodicidadDevoluciones += db.GTSERVICIOS.Single(a => a.idServicio == d.idServicio).descripcion;
                        cont += 1;

                    }


                }
                c.Discapapcidad = dt.Rows[i]["discapacidad"].ToString().Trim();
                c.TerceraEdad = dt.Rows[i]["terceraEdad"].ToString().Trim();
                c.Estado = dt.Rows[i]["estado"].ToString().Trim();
                c.Origen = dt.Rows[i]["origen"].ToString().Trim();
                c.FechaIngreso = dt.Rows[i]["fechaIngreso"].ToString().Trim();
                c.FechaCaducidad = dt.Rows[i]["fechaCaducidadReferido"].ToString().Trim();
                c.CausaInactividad = dt.Rows[i]["causaInactividad"].ToString().Trim();
                c.GestionDevolucion = "";
                c.Vendedor1 = dt.Rows[i]["vendedor"].ToString().Trim();
                c.Referido = dt.Rows[i]["referido"].ToString().Trim();
                c.FechaCaducidad = dt.Rows[i]["fechaCaducidadReferido"].ToString().Trim();
                c.Observacion = dt.Rows[i]["observaciones"].ToString().Trim();
                c.FechaReferido = dt.Rows[i]["fechaIngresoReferido"].ToString().Trim();
                try
                {
                    if (Convert.ToDateTime(c.FechaCaducidad) != null)
                    {
                        if (Convert.ToDateTime(c.FechaCaducidad) < DateTime.Today)
                        {
                            c.EstadoReferido = "Caducado";
                        }
                        else
                        {
                            c.EstadoReferido = "";
                        }
                    }
                }
                catch
                {

                }
                l.Add(c);
            }
            RadGrid1.DataSource = l;
           // RadGrid1.DataBind();
        }
        void HabilitaColumnas(CheckBox chk, string idColumna)
        {
            if (chk.Checked == false)
            {
                GridColumn columna = RadGrid1.MasterTableView.GetColumn(idColumna);
                if (columna != null)
                {
                    columna.Display = false;
                }
            }
            else
            {
                GridColumn columna = RadGrid1.MasterTableView.GetColumn(idColumna);
                if (columna != null)
                {
                    columna.Display = true;
                }

            }


        }
        void HabilitaTodos(CheckBox chk, string idColumna)
        {
            GridColumn columna = RadGrid1.MasterTableView.GetColumn(idColumna);
            if (columna != null)
            {
                columna.Display = true;
            }

        }
        //private string condicion()
        //{
        //    string cond = "";
        //    if (txtId.Text.Trim() != "")
        //    {
        //        cond = " where codCliente = " + txtId.Text.Trim() + "";
        //    }
        //    else
        //    {
        //        cond = "  where codCliente > 0 ";
        //    }
        //    if (txtNombre.Text.Trim() != "")
        //    {
        //        cond += " and nombreRazonSocial like '" + txtNombre.Text.Trim() + "'";
        //    }
        //    if (txtRuc.Text.Trim() != "")
        //    {
        //        cond += " and numeroIdentificacion = '" + txtRuc.Text.Trim() + "'";
        //    }
        //    if (txtInstitucion.Text.Trim() != "")
        //    {
        //        cond += " and numeroIdentificacion = '" + txtRuc.Text.Trim() + "'";
        //    }
        //    return cond;
        //}

        protected override void OnPreRender(EventArgs e)
        {
            Consultar.Style["display"] = "none";
            if ((Request.Form["__EVENTTARGET"] ?? string.Empty).IndexOf("$chk", StringComparison.Ordinal) >= 0)
                Consultar_Click(this, EventArgs.Empty);
            base.OnPreRender(e);
        }
        protected void Consultar_Click(object sender, EventArgs e)
        {
            if (chkTodos.Checked == false)
            {
                HabilitaColumnas(chkId, "Id");
                HabilitaColumnas(chkNombre, "Nombre");
                HabilitaColumnas(chkRuc , "Ruc");
                HabilitaColumnas(chkInstitucion , "infoInstituciones");
                HabilitaColumnas(chkFecSri, "fechaSri");
                HabilitaColumnas(chkFecMun, "fechaMunicipio");
                HabilitaColumnas(chkEmp, "empresa");
                HabilitaColumnas(chkRepresentante, "representante");
                HabilitaColumnas(chkConexion, "conexion");
                HabilitaColumnas(chkDireccion, "direccion");
                HabilitaColumnas(chkTelefono, "telefono");
                HabilitaColumnas(chkCorreo, "correo");
                HabilitaColumnas(chkActividad, "actividad");
                HabilitaColumnas(chkPerGen, "periodicidadGeneral");
                HabilitaColumnas(chkPerSerGen, "serviciosPeriodicidadGeneral");
                HabilitaColumnas(chkPerPer, "periodicidadPeriodico");
                HabilitaColumnas(chkPerSerPer, "serviciosPeriodicidadPeriodico");
                HabilitaColumnas(chkPerDev, "periodicidadDevoluciones");
                HabilitaColumnas(chkPerSerDev, "serviciosPeriodicidadDevoluciones");
                HabilitaColumnas(chkDiscapacidad, "discapapcidad");
                HabilitaColumnas(chkTerceraEdad, "terceraEdad");
                HabilitaColumnas(chkEstado, "estado");
                HabilitaColumnas(chkOrigen, "origen");
                HabilitaColumnas(chkFecIngreso, "fechaIngreso");
                HabilitaColumnas(chkFecRef, "fechaReferido");
                HabilitaColumnas(chkCausaIn, "causaInactividad");
                HabilitaColumnas(chkGEstionDev, "gestionDevolucion");
                HabilitaColumnas(chkVendedor, "vendedor1");
                HabilitaColumnas(chkReferido, "referido");
                HabilitaColumnas(chkFechaCad, "fechaCaducidad");
                HabilitaColumnas(chkObservacion, "observacion");
                HabilitaColumnas(chkEstadoRef, "estadoReferido");
                HabilitaColumnas(chkMesIngreso, "mesIngreso");
                HabilitaColumnas(chkAnioIngreso, "añoIngreso");
            }
            else
            {
                HabilitaTodos(chkId, "Id");
                HabilitaTodos(chkNombre, "Nombre");
                HabilitaTodos(chkRuc, "Ruc");
                HabilitaTodos(chkInstitucion, "infoInstituciones");
                HabilitaTodos(chkFecSri, "fechaSri");
                HabilitaTodos(chkFecMun, "fechaMunicipio");
                HabilitaTodos(chkEmp, "empresa");
                HabilitaTodos(chkRepresentante, "representante");
                HabilitaTodos(chkConexion, "conexion");
                HabilitaTodos(chkDireccion, "direccion");
                HabilitaTodos(chkTelefono, "telefono");
                HabilitaTodos(chkCorreo, "correo");
                HabilitaTodos(chkActividad, "actividad");
                HabilitaTodos(chkPerGen, "periodicidadGeneral");
                HabilitaTodos(chkPerSerGen, "serviciosPeriodicidadGeneral");
                HabilitaTodos(chkPerPer, "periodicidadPeriodico");
                HabilitaTodos(chkPerSerPer, "serviciosPeriodicidadPeriodico");
                HabilitaTodos(chkPerDev, "periodicidadDevoluciones");
                HabilitaTodos(chkPerSerDev, "serviciosPeriodicidadDevoluciones");
                HabilitaTodos(chkDiscapacidad, "discapapcidad");
                HabilitaTodos(chkTerceraEdad, "terceraEdad");
                HabilitaTodos(chkEstado, "estado");
                HabilitaTodos(chkOrigen, "origen");
                HabilitaTodos(chkFecIngreso, "fechaIngreso");
                HabilitaTodos(chkFecRef, "fechaReferido");
                HabilitaTodos(chkCausaIn, "causaInactividad");
                HabilitaTodos(chkGEstionDev, "gestionDevolucion");
                HabilitaTodos(chkVendedor, "vendedor1");
                HabilitaTodos(chkReferido, "referido");
                HabilitaTodos(chkFechaCad, "fechaCaducidad");
                HabilitaTodos(chkObservacion, "observacion");
                HabilitaTodos(chkEstadoRef, "estadoReferido");
                HabilitaTodos(chkMesIngreso, "mesIngreso");
                HabilitaTodos(chkAnioIngreso, "añoIngreso");
            }
            Consulta();
        }

        protected void RadGrid1_ItemCommand(object sender, GridCommandEventArgs e)
        {

        }

        protected void RadGrid1_NeedDataSource(object sender, GridNeedDataSourceEventArgs e)
        {
            Consulta();
        }

        protected void chkTodos_CheckedChanged(object sender, EventArgs e)
        {
            desactivarChecks();
        }
        void desactivarChecks()
        {
            if(chkTodos .Checked == true)
            {
                chkActividad.Checked = false;
                chkAnioIngreso.Checked = false;
                chkCausaIn.Checked = false;
                chkConexion.Checked = false;
                chkCorreo.Checked = false;
                chkDireccion.Checked = false;
                chkDiscapacidad.Checked = false;
                chkEmp.Checked = false;
                chkEstado.Checked = false;
                chkEstadoRef.Checked = false;
                chkFechaCad.Checked = false;
                chkFecIngreso.Checked = false;
                chkFecMun.Checked = false;
                chkFecRef.Checked = false;
                chkFecSri.Checked = false;
                chkGEstionDev.Checked = false;
                chkId.Checked = false;
                chkInstitucion.Checked = false;
                chkMesIngreso.Checked = false;
                chkNombre.Checked = false;
                chkObservacion.Checked = false;
                chkOrigen.Checked = false;
                chkPerDev.Checked = false;
                chkPerGen.Checked = false;
                chkPerPer.Checked = false;
                chkPerSerDev.Checked = false;
                chkPerSerGen.Checked = false;
                chkPerSerPer.Checked = false;
                chkReferido.Checked = false;
                chkRepresentante.Checked = false;
                chkRuc.Checked = false;
                chkTelefono.Checked = false;
                chkTerceraEdad.Checked = false;
                chkVendedor.Checked = false;
               
            }
            //else
            //{
            //    chkActividad.Checked = true;
            //    chkAnioIngreso.Checked = true;
            //    chkCausaIn.Checked = true;
            //    chkConexion.Checked = true;
            //    chkCorreo.Checked = true;
            //    chkDireccion.Checked = true;
            //    chkDiscapacidad.Checked = true;
            //    chkEmp.Checked = true;
            //    chkEstado.Checked = true;
            //    chkEstadoRef.Checked = true;
            //    chkFechaCad.Checked = true;
            //    chkFecIngreso.Checked = true;
            //    chkFecMun.Checked = true;
            //    chkFecRef.Checked = true;
            //    chkFecSri.Checked = true;
            //    chkGEstionDev.Checked = true;
            //    chkId.Checked = true;
            //    chkInstitucion.Checked = true;
            //    chkMesIngreso.Checked = true;
            //    chkNombre.Checked = true;
            //    chkObservacion.Checked = true;
            //    chkOrigen.Checked = true;
            //    chkPerDev.Checked = true;
            //    chkPerGen.Checked = true;
            //    chkPerPer.Checked = true;
            //    chkPerSerDev.Checked = true;
            //    chkPerSerGen.Checked = true;
            //    chkPerSerPer.Checked = true;
            //    chkReferido.Checked = true;
            //    chkRepresentante.Checked = true;
            //    chkRuc.Checked = true;
            //    chkTelefono.Checked = true;
            //    chkTerceraEdad.Checked = true;
            //    chkVendedor.Checked = true;

            //}
        }

        protected void chkId_CheckedChanged(object sender, EventArgs e)
        {
            chkTodos.Checked = false;
        }

        protected void chkFecSri_CheckedChanged(object sender, EventArgs e)
        {
            chkTodos.Checked = false;
        }

        protected void chkConexion_CheckedChanged(object sender, EventArgs e)
        {
            chkTodos.Checked = false;
        }

        protected void chkActividad_CheckedChanged(object sender, EventArgs e)
        {
            chkTodos.Checked = false;
        }

        protected void chkPerSerPer_CheckedChanged(object sender, EventArgs e)
        {
            chkTodos.Checked = false;
        }

        protected void chkNombre_CheckedChanged(object sender, EventArgs e)
        {
            chkTodos.Checked = false;
        }

        protected void chkFecMun_CheckedChanged(object sender, EventArgs e)
        {
            chkTodos.Checked = false;
        }

        protected void chkDireccion_CheckedChanged(object sender, EventArgs e)
        {
            chkTodos.Checked = false;
        }

        protected void chkPerGen_CheckedChanged(object sender, EventArgs e)
        {
            chkTodos.Checked = false;
        }

        protected void chkPerDev_CheckedChanged(object sender, EventArgs e)
        {
            chkTodos.Checked = false;
        }

        protected void chkRuc_CheckedChanged(object sender, EventArgs e)
        {
            chkTodos.Checked = false;
        }

        protected void chkEmp_CheckedChanged(object sender, EventArgs e)
        {
            chkTodos.Checked = false;
        }

        protected void chkTelefono_CheckedChanged(object sender, EventArgs e)
        {
            chkTodos.Checked = false;
        }

        protected void chkPerSerGen_CheckedChanged(object sender, EventArgs e)
        {
            chkTodos.Checked = false;
        }

        protected void chkPerSerDev_CheckedChanged(object sender, EventArgs e)
        {
            chkTodos.Checked = false;
        }

        protected void chkInstitucion_CheckedChanged(object sender, EventArgs e)
        {
            chkTodos.Checked = false;
        }

        protected void chkRepresentante_CheckedChanged(object sender, EventArgs e)
        {
            chkTodos.Checked = false;
        }

        protected void chkCorreo_CheckedChanged(object sender, EventArgs e)
        {
            chkTodos.Checked = false;
        }

        protected void chkPerPer_CheckedChanged(object sender, EventArgs e)
        {
            chkTodos.Checked = false;
        }

        protected void chkDiscapacidad_CheckedChanged(object sender, EventArgs e)
        {
            chkTodos.Checked = false;
        }

        protected void chkReferido_CheckedChanged(object sender, EventArgs e)
        {
            chkTodos.Checked = false;
        }

        protected void chkFecIngreso_CheckedChanged(object sender, EventArgs e)
        {
            chkTodos.Checked = false;
        }

        protected void chkOrigen_CheckedChanged(object sender, EventArgs e)
        {
            chkTodos.Checked = false;
        }

        protected void chkEstado_CheckedChanged(object sender, EventArgs e)
        {
            chkTodos.Checked = false;
        }

        protected void chkTerceraEdad_CheckedChanged(object sender, EventArgs e)
        {
            chkTodos.Checked = false;
        }

        protected void chkEstadoRef_CheckedChanged(object sender, EventArgs e)
        {
            chkTodos.Checked = false;
        }

        protected void chkCausaIn_CheckedChanged(object sender, EventArgs e)
        {
            chkTodos.Checked = false;
        }

        protected void chkGEstionDev_CheckedChanged(object sender, EventArgs e)
        {
            chkTodos.Checked = false;
        }

        protected void chkVendedor_CheckedChanged(object sender, EventArgs e)
        {
            chkTodos.Checked = false;
        }

        protected void chkAnioIngreso_CheckedChanged(object sender, EventArgs e)
        {
            chkTodos.Checked = false;
        }

        protected void chkFecRef_CheckedChanged(object sender, EventArgs e)
        {
            chkTodos.Checked = false;
        }

        protected void chkFechaCad_CheckedChanged(object sender, EventArgs e)
        {
            chkTodos.Checked = false;
        }

        protected void chkObservacion_CheckedChanged(object sender, EventArgs e)
        {
            chkTodos.Checked = false;
        }

        protected void chkMesIngreso_CheckedChanged(object sender, EventArgs e)
        {
            chkTodos.Checked = false;
        }
    }
}