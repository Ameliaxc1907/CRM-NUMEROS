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
    public partial class Inicio1 : System.Web.UI.Page
    {
        Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities();
        Clases.valida v = new Clases.valida();
        protected AspxMvc.Controls.BorradoresDeclaracionPanel panelBorradoresDeclaracion;
        protected void Page_Load(object sender, EventArgs e)
        {
            if (Page.IsPostBack == false)
            {
                if (Session["userName"] == null) { Response.Redirect("~/PaginasUsuarios/IngresoSistema.aspx"); return; }
                if (Session["sinId"] != null)
                {
                    if (Session["sinId"].ToString() == "")
                    {
                        ScriptManager.RegisterClientScriptBlock(Page, GetType(), "msgbox", "alert('Registre primero la informacion inicial del servicio solicitado');", true);
                    }
                }
                lblIdCli.Text = Session["idCliente"] != null ? Session["idCliente"].ToString() : "0";
                int idCli = v.validaNumInt(lblIdCli.Text);
                int idServicio = v.validaNumInt(Session["idServicio"] != null ? Session["idServicio"].ToString() : "0");
                lblIdServicio.Text = Session["idServicio"] != null ? Session["idServicio"].ToString() : "0";
                cargaTipoPeriodo();
                cargaPeriodicidad();
                cargaServicio(idServicio);
                cargaCliente(idCli);
                if (Session["mesTextoGrid"] != null && !string.IsNullOrEmpty(Session["mesTextoGrid"].ToString()))
                {
                    txtMesDeclaracion.Text = Session["mesTextoGrid"].ToString();
                }
                if (Session["anioTextoGrid"] != null && !string.IsNullOrEmpty(Session["anioTextoGrid"].ToString()))
                {
                    txtAnioDeclaracion.Text = Session["anioTextoGrid"].ToString();
                }
                cargaInicio(idServicio);
                cargaRegimen();
                cargaActividades();
                //visibleTipoPeriodicidad();                
                cargaDeclaracion();
                calcularCampos();
                calcularPromedio();
                cargarDashboardMovimientos();
                verificaActividadIngresos();
                verificaActividadEgresos();
            }
            panelBorradoresDeclaracion.VentaId = v.validaNumInt(lblIdServicio.Text);
        }

        void cargaTipoPeriodo()
        {
            ddlMesInicio.DataSource = db.GTPERIODICIDADTIPO.ToList();
            ddlMesInicio.DataTextField = "descripcion";
            ddlMesInicio.DataValueField = "idPeriodoTipo";
            ddlMesInicio.DataBind();

            ddlMesFinal.DataSource = db.GTPERIODICIDADTIPO.ToList();
            ddlMesFinal.DataTextField = "descripcion";
            ddlMesFinal.DataValueField = "idPeriodoTipo";
            ddlMesFinal.DataBind();
        }
        void calculoMes(Label lblIngresos, Label lblCompras, Label lblRetencion, Label lblTotal, Label lblInc, int mes)
        {
            Clases.sqlMetodos sql = new Clases.sqlMetodos();
            int idMov = v.validaNumInt(lblIdMovimiento.Text);

            try
            {
                lblIngresos.Text = sql.EjecutarConsulta("SELECT COUNT(*) AS Expr1 " +
"FROM(SELECT COUNT(numFactura) AS Expr1 " +
            "FROM      GTINGRESOS,gtInicial " +
            "WHERE(estado = 'true' and gtInicial.sec = idMovimiento and gtInicial.idCli = " + lblIdCli.Text + " and desdeMesNum = " + mes + " AND GTINICIAL.anio = " + txtAnioInicio.Text + ") " +
            "GROUP BY numFactura, serie, ruc) AS filas", null).Tables[0].Rows[0][0].ToString();
            }
            catch
            {

            }
            try
            {
                lblCompras.Text = sql.EjecutarConsulta("SELECT COUNT(*) AS Expr1 " +
"FROM(SELECT COUNT(numFactura) AS Expr1 " +
            "FROM      GTCOMPRAS,gtInicial " +
            "WHERE(estado = 'true' and gtInicial.sec = idMovimiento and gtInicial.idCli = " + lblIdCli.Text + " and desdeMesNum = " + mes + " AND GTINICIAL.anio = " + txtAnioInicio.Text + ") " +
            "GROUP BY numFactura, serie, ruc) AS filas", null).Tables[0].Rows[0][0].ToString();
            }
            catch
            {
            }
            try
            {
                lblRetencion.Text = sql.EjecutarConsulta("SELECT COUNT(*) AS Expr1 " +
               "FROM(SELECT COUNT(numFactura) AS Expr1 " +
                             "FROM      GTINGRESORETE,gtInicial " +
                             "WHERE(estado = 'true' and gtInicial.sec = idMovimiento and gtInicial.idCli = " + lblIdCli.Text + " and desdeMesNum = " + mes + " AND GTINICIAL.anio = " + txtAnioInicio.Text + ") " +
                             "GROUP BY numFactura, serie, ruc) AS filas", null).Tables[0].Rows[0][0].ToString();
            }
            catch
            {

            }

            lblTotal.Text = (v.validaNum(lblIngresos.Text) + v.validaNum(lblCompras.Text) + v.validaNum(lblRetencion.Text)).ToString();

        }
        void calcularCampos()
        {
            limpiarTotales();
            calculoMes(lbl1, lbl13, lbl25, lblTotal1, null, 1);
            calculoMes(lbl2, lbl14, lbl26, lblTotal2, lblPor1, 2);
            calculoMes(lbl3, lbl15, lbl27, lblTotal3, lblPor2, 3);
            calculoMes(lbl4, lbl16, lbl28, lblTotal4, lblPor3, 4);
            calculoMes(lbl5, lbl17, lbl29, lblTotal5, lblPor4, 5);
            calculoMes(lbl6, lbl18, lbl30, lblTotal6, lblPor5, 6);
            calculoMes(lbl7, lbl19, lbl31, lblTotal7, lblPor6, 7);
            calculoMes(lbl8, lbl20, lbl32, lblTotal8, lblPor7, 8);
            calculoMes(lbl9, lbl21, lbl33, lblTotal9, lblPor8, 9);
            calculoMes(lbl10, lbl22, lbl34, lblTotal10, lblPor9, 10);
            calculoMes(lbl11, lbl23, lbl35, lblTotal11, lblPor10, 11);
            calculoMes(lbl12, lbl24, lbl36, lblTotal12, lblPor11, 12);
        }
        void calcularPromedio()
        {
            decimal cont = 0;
            decimal suma = 0;

            suma += v.validaNumInt(lblTotal1.Text) + v.validaNumInt(lblTotal2.Text) +
            v.validaNumInt(lblTotal3.Text) + v.validaNumInt(lblTotal4.Text) +
            v.validaNumInt(lblTotal5.Text) + v.validaNumInt(lblTotal6.Text) +
            v.validaNumInt(lblTotal7.Text) + v.validaNumInt(lblTotal8.Text) +
            v.validaNumInt(lblTotal9.Text) + v.validaNumInt(lblTotal10.Text) +
            v.validaNumInt(lblTotal11.Text) + v.validaNumInt(lblTotal12.Text);
            if (v.validaNumInt(lblTotal1.Text) > 0)
                cont += 1;
            if (v.validaNumInt(lblTotal2.Text) > 0)
                cont += 1;
            if (v.validaNumInt(lblTotal3.Text) > 0)
                cont += 1;
            if (v.validaNumInt(lblTotal4.Text) > 0)
                cont += 1;
            if (v.validaNumInt(lblTotal5.Text) > 0)
                cont += 1;
            if (v.validaNumInt(lblTotal6.Text) > 0)
                cont += 1;
            if (v.validaNumInt(lblTotal7.Text) > 0)
                cont += 1;
            if (v.validaNumInt(lblTotal8.Text) > 0)
                cont += 1;
            if (v.validaNumInt(lblTotal9.Text) > 0)
                cont += 1;
            if (v.validaNumInt(lblTotal10.Text) > 0)
                cont += 1;
            if (v.validaNumInt(lblTotal11.Text) > 0)
                cont += 1;
            if (v.validaNumInt(lblTotal12.Text) > 0)
                cont += 1;
            if (cont > 0)
                lblPromedio.Text = decimal.Round((suma / cont), 2).ToString();
        }
        void cargarDashboardMovimientos()
        {
            string[] meses = { "Ene", "Feb", "Mar", "Abr", "May", "Jun", "Jul", "Ago", "Sep", "Oct", "Nov", "Dic" };
            Label[] ingresos = { lbl1, lbl2, lbl3, lbl4, lbl5, lbl6, lbl7, lbl8, lbl9, lbl10, lbl11, lbl12 };
            Label[] compras = { lbl13, lbl14, lbl15, lbl16, lbl17, lbl18, lbl19, lbl20, lbl21, lbl22, lbl23, lbl24 };
            Label[] retenciones = { lbl25, lbl26, lbl27, lbl28, lbl29, lbl30, lbl31, lbl32, lbl33, lbl34, lbl35, lbl36 };
            Label[] totales = { lblTotal1, lblTotal2, lblTotal3, lblTotal4, lblTotal5, lblTotal6, lblTotal7, lblTotal8, lblTotal9, lblTotal10, lblTotal11, lblTotal12 };

            DataTable movimientos = new DataTable();
            movimientos.Columns.Add("Mes", typeof(string));
            movimientos.Columns.Add("Ingresos", typeof(int));
            movimientos.Columns.Add("Compras", typeof(int));
            movimientos.Columns.Add("Retenciones", typeof(int));
            movimientos.Columns.Add("Total", typeof(int));

            int totalIngresos = 0;
            int totalCompras = 0;
            int totalRetenciones = 0;
            int totalGeneral = 0;
            int alertas = 0;
            int mayorValor = 0;
            string mayorMes = "-";

            for (int i = 0; i < meses.Length; i++)
            {
                int ingreso = v.validaNumInt(ingresos[i].Text);
                int compra = v.validaNumInt(compras[i].Text);
                int retencion = v.validaNumInt(retenciones[i].Text);
                int total = v.validaNumInt(totales[i].Text);

                movimientos.Rows.Add(meses[i], ingreso, compra, retencion, total);
                totalIngresos += ingreso;
                totalCompras += compra;
                totalRetenciones += retencion;
                totalGeneral += total;

                if (total > mayorValor)
                {
                    mayorValor = total;
                    mayorMes = meses[i];
                }

                if (i > 0)
                {
                    int anterior = v.validaNumInt(totales[i - 1].Text);
                    if (anterior > 0 && total > anterior * 1.25m)
                    {
                        alertas++;
                    }
                }
            }

            DataTable composicion = new DataTable();
            composicion.Columns.Add("Tipo", typeof(string));
            composicion.Columns.Add("Total", typeof(int));
            composicion.Rows.Add("Ingresos", totalIngresos);
            composicion.Rows.Add("Compras", totalCompras);
            composicion.Rows.Add("Retenciones", totalRetenciones);

            chartMovimientosMensuales.DataSource = movimientos;
            chartMovimientosMensuales.DataBind();
            chartMovimientosTipo.DataSource = composicion;
            chartMovimientosTipo.DataBind();

            lblDashboardTotal.Text = totalGeneral.ToString();
            lblDashboardPromedio.Text = lblPromedio.Text;
            lblDashboardMesMayor.Text = mayorMes;
            lblDashboardMesMayorDetalle.Text = mayorValor + " movimientos";
            lblDashboardAlertas.Text = alertas.ToString();
        }
        void limpiarTotales()
        {
            lblTotal1.Text = "0";
            lblTotal2.Text = "0";
            lblTotal3.Text = "0";
            lblTotal4.Text = "0";
            lblTotal5.Text = "0";
            lblTotal6.Text = "0";
            lblTotal7.Text = "0";
            lblTotal8.Text = "0";
            lblTotal9.Text = "0";
            lblTotal10.Text = "0";
            lblTotal11.Text = "0";
            lblTotal12.Text = "0";
            lblPromedio.Text = "0";

        }
        void cargaActividades()
        {
            try
            {
                ddlActividad1.DataTextField = "descripcion";
                ddlActividad1.DataValueField = "sec";
                ddlActividad1.DataSource = db.GTACTIVIDADESPARAM.Where(a => a.estado == true).ToList().OrderBy(b => b.descripcion);
                ddlActividad1.DataBind();
                ddlActividad1.Items.Insert(0, "Seleccione actividad 1");

                ddlActividad2.DataTextField = "descripcion";
                ddlActividad2.DataValueField = "sec";
                ddlActividad2.DataSource = db.GTACTIVIDADESPARAM.Where(a => a.estado == true).ToList().OrderBy(b => b.descripcion);
                ddlActividad2.DataBind();
                ddlActividad2.Items.Insert(0, "Seleccione actividad 2");
            }
            catch
            {

            }

        }
        void cargaDeclaracion()
        {
            ddlDeclaracion.DataTextField = "descripcion";
            ddlDeclaracion.DataValueField = "idTipoDeclaracion";
            ddlDeclaracion.DataSource = db.GTDECLARACIONTIPO.ToList().OrderBy(b => b.descripcion);
            ddlDeclaracion.DataBind();
        }
        void cargaRegimen()
        {
            try
            {
                ddlRegimen.DataTextField = "descripcion";
                ddlRegimen.DataValueField = "sec";
                ddlRegimen.DataSource = db.GTREGIMENPARAM.Where(a => a.estado == true).ToList().OrderBy(b => b.descripcion);
                ddlRegimen.DataBind();
                ddlRegimen.Items.Insert(0, "Seleccione Regimen");
            }
            catch
            {

            }

        }
        void cargaractividades(int idMovimiento)
        {
            //var r = db.GTACTIVIDADRELACION.Where(a => a.idMovimiento == idMovimiento && a.origen == "INICIO");
            //if (r.Count() == 0)
            //    idMovimiento = v.validaNumInt(lblIdCli.Text);
            //for (int i = 0; i < chkActividades.Items.Count - 1; i++)
            //{
            //    int idActividad = v.validaNumInt(chkActividades.Items[i].Value);
            //    Datos.GTACTIVIDADRELACION ar = new Datos.GTACTIVIDADRELACION();
            //    try
            //    {
            //        if (r.Count() != 0)
            //            ar = db.GTACTIVIDADRELACION.Single(a => a.idMovimiento == idMovimiento && a.origen == "INICIO" && a.idActividad == idActividad);
            //        else
            //            ar = db.GTACTIVIDADRELACION.Single(a => a.idMovimiento == idMovimiento && a.origen == "CLIENTES" && a.idActividad == idActividad);
            //        chkActividades.Items[i].Selected = true;
            //    }
            //    catch (Exception)
            //    {
            //        chkActividades.Items[i].Selected = false;
            //    }

            //}

        }
        void grabaActividades(int idMovimiento)
        {
            Clases.sqlMetodos sql = new Clases.sqlMetodos();
            sql.EjecutarComando("delete from GTACTIVIDADRELACION where idMovimiento = " + idMovimiento + " and origen = 'INICIO'", null);
            for (int i = 0; i < chkActividades.Items.Count - 1; i++)
            {
                using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
                {
                    if (chkActividades.Items[i].Selected == true)
                    {
                        Datos.GTACTIVIDADRELACION ar = new Datos.GTACTIVIDADRELACION();
                        ar.anio = v.validaNumInt(txtAnioInicio.Text);
                        ar.idActividad = v.validaNumInt(chkActividades.Items[i].Value);
                        ar.idCliente = v.validaNumInt(lblIdCli.Text);
                        ar.idMovimiento = idMovimiento;
                        ar.mes = ddlMes.SelectedValue;
                        ar.origen = "INICIO";
                        db.GTACTIVIDADRELACION.Add(ar);
                        db.SaveChanges();
                    }
                }
            }
        }
        void CalculaEdad()
        {
            int idCli = v.validaNumInt(lblIdCli.Text);
            using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                try
                {
                    Datos.CLIENTES c = db.CLIENTES.Single(a => a.codCliente == idCli);
                    Clases.sqlMetodos edad = new Clases.sqlMetodos();
                    lblEdad.Text = edad.CalcularEdad(Convert.ToDateTime(c.fechaNacimiento), DateTime.Now).ToString();
                }
                catch (Exception)
                {

                    throw;
                }
            }
            if (v.validaNumInt(lblEdad.Text) >= 65)
            {
                lblTerceraEdad.Text = "SI";
            }
            else
            {
                lblTerceraEdad.Text = "NO";
            }
        }
        Datos.GTCLIENTEPERIODSERV ObtenerServicioPeriodoCliente(Datos.DB_9AE444_facturacionAvEntities db, Datos.GTCLIENTESSERVICIOS servicioVenta)
        {
            if (servicioVenta == null || !servicioVenta.idCliente.HasValue || !servicioVenta.idServicio.HasValue)
                return null;

            var consulta = db.GTCLIENTEPERIODSERV.Where(a =>
                a.estado == true &&
                a.idCliente == servicioVenta.idCliente &&
                a.idServicio == servicioVenta.idServicio);

            if (servicioVenta.idServicioTipo.HasValue)
                consulta = consulta.Where(a => a.idServicioTipo == servicioVenta.idServicioTipo);

            return consulta
                .OrderByDescending(a => a.fechaInicioServicio)
                .ThenByDescending(a => a.fechaRegistro)
                .ThenByDescending(a => a.sec)
                .FirstOrDefault();
        }
        int ObtenerPeriodicidadServicio(Datos.DB_9AE444_facturacionAvEntities db, Datos.GTCLIENTESSERVICIOS servicioVenta)
        {
            var servicioPeriodo = ObtenerServicioPeriodoCliente(db, servicioVenta);
            if (servicioPeriodo != null && servicioPeriodo.idPeriodicidad.HasValue)
                return servicioPeriodo.idPeriodicidad.Value;

            return servicioVenta != null && servicioVenta.periodicidad.HasValue
                ? servicioVenta.periodicidad.Value
                : 0;
        }
        void GuardarPeriodicidadServicio(Datos.DB_9AE444_facturacionAvEntities db, int idServicioVenta, int idPeriodicidad)
        {
            var servicioVenta = db.GTCLIENTESSERVICIOS.FirstOrDefault(a => a.sec == idServicioVenta);
            if (servicioVenta == null)
                return;

            servicioVenta.periodicidad = idPeriodicidad;

            var servicioPeriodo = ObtenerServicioPeriodoCliente(db, servicioVenta);
            if (servicioPeriodo != null)
                servicioPeriodo.idPeriodicidad = idPeriodicidad;
        }
        void SeleccionarSemestrePorRango(string mesInicio, string mesFin)
        {
            if (mesInicio == "1" && mesFin == "6" && ddlSemestre.Items.FindByText("PRIMERO") != null)
                ddlSemestre.SelectedValue = "PRIMERO";
            else if (mesInicio == "7" && mesFin == "12" && ddlSemestre.Items.FindByText("SEGUNDO") != null)
                ddlSemestre.SelectedValue = "SEGUNDO";
        }
        void cargaInicio(int idServicio)
        {
            using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                Datos.GTINICIAL c = new Datos.GTINICIAL();
                try
                {
                    string mes = ddlMes.SelectedItem.Text;
                    string semestre = ddlSemestre.SelectedItem.Text;
                    int anio = v.validaNumInt(txtAnioInicio.Text);
                    //if (ddlPeriodicidad.SelectedValue == "2")
                    //{
                        c = db.GTINICIAL.Single(a => a.idServicio == idServicio );//&& a.semestre == semestre && a.anio == anio);
                    //}
                    //else
                    //{
                    //    c = db.GTINICIAL.Single(a => a.idServicio == idServicio && a.mes == mes && a.anio == anio);
                    //}

                    try
                    {
                        ddlDiscapacidad.SelectedValue = c.aplicaDiscapacidad;
                    }
                    catch
                    {

                    }

                    lblTerceraEdad.Text = c.aplicaTerceraEdad;
                    try
                    {
                        ddlRegimen.SelectedValue = c.regimen.ToString();
                    }
                    catch
                    {

                    }

                    txtPorcDiscapacidad.Text = c.porcentaje.ToString();
                    txtCompras.Text = c.ctCompras.ToString();
                    txtRetenciones.Text = c.ctRetencion.ToString();
                    txtIva.Text = c.IvaPendiente.ToString();
                    txtComprasSemestral.Text = c.casilla485.ToString();
                    txtRetencionesSemestral.Text = c.c485Credito.ToString();
                    txtRentaAniosAnt.Text = c.aniosAnteriores.ToString();
                    txtRentaAnio.Text = c.anioAnterior.ToString();
                    txtIsdAcumulado.Text = c.isdAnterior.ToString();
                    txtAporteSegSocial.Text = c.creditoTributarioAporteP.ToString();
                    txtCredRentaUnico.Text = c.enagenación.ToString();
                    lblIdMovimiento.Text = c.sec.ToString();
                    txtRebaja.Text = c.rebaja.ToString();
                    txtPrescipcion.Text = c.c625.ToString();
                    try
                    {
                        ddlActividad1.SelectedValue = c.actividad;
                    }
                    catch
                    {

                    }
                    try
                    {
                        ddlActividad2.SelectedValue = c.actividad2;
                    }
                    catch
                    {
                    }

                    try
                    {
                        ddlDeclaracion.SelectedValue = c.declaracion.ToString();
                    }
                    catch
                    {

                    }


                    txtFactor.Text = c.factor.ToString();
                    txtImpuesto.Text = c.impuesto.ToString();
                    txtInteres.Text = c.interes.ToString();
                    txtMulta.Text = c.multa.ToString();
                    try
                    {
                        ddlTipo.SelectedValue = c.tipo;
                    }
                    catch
                    {

                    }
                    CheckBox1.Checked = Convert.ToBoolean(c.chkVentas);
                    if (CheckBox1.Checked == true)
                    {
                        pnlVentas.Visible = true;
                    }
                    else
                    {
                        pnlVentas.Visible = false;
                    }
                    if (CheckBox2.Checked == true)
                    {
                        pnlPorcentaje.Visible = true;
                    }
                    else
                    {
                        pnlPorcentaje.Visible = false;
                    }
                    CheckBox2.Checked = Convert.ToBoolean(c.chkPorc);
                    try
                    {
                        ddlMesAPagar.SelectedValue = c.casilla486.ToString();
                    }
                    catch
                    {

                    }
                    try
                    {
                        ddlCopci.Text = c.casilla487.ToString();
                    }
                    catch
                    {

                    }

                    txt10.Text = c.por10.ToString();
                    txt20.Text = c.por20.ToString();
                    txt30.Text = c.por30.ToString();
                    txt50.Text = c.por50.ToString();
                    txt70.Text = c.por70.ToString();
                    txt100.Text = c.por100.ToString();
                    try
                    {
                        if (c.mesNumero.HasValue && ddlMes.Items.FindByValue(c.mesNumero.Value.ToString()) != null)
                            ddlMes.SelectedValue = c.mesNumero.Value.ToString();
                    }
                    catch
                    {
                    }
                    try
                    {
                        if (!string.IsNullOrWhiteSpace(c.semestre) && ddlSemestre.Items.FindByText(c.semestre) != null)
                            ddlSemestre.SelectedValue = c.semestre;
                    }
                    catch
                    {
                    }
                    visibleTipoPeriodicidad();
                    cargaractividades(c.sec);
                    //visibleTipoPeriodicidad();
                }
                catch
                {
                    CalculaEdad();
                }

            }
        }
        void cargaServicio(int idServicio)
        {
            using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                Datos.GTCLIENTESSERVICIOS s = new Datos.GTCLIENTESSERVICIOS();
                                s = db.GTCLIENTESSERVICIOS.Single(a => a.sec == idServicio);

                try
                {
                    Clases.sqlMetodos sqlServ = new Clases.sqlMetodos();
                    string mesTexto = "";
                    if (!string.IsNullOrEmpty(s.mes) && s.mes != "0")
                    {
                        int numM = v.validaNumInt(s.mes);
                        if (numM > 0 && numM <= 12)
                            mesTexto = sqlServ.DevuelveMes(numM);
                        else
                            mesTexto = s.mes;
                    }
                    if (!string.IsNullOrEmpty(s.mesHasta) && s.mesHasta != "0")
                    {
                        int numM2 = v.validaNumInt(s.mesHasta);
                        string m2Text = (numM2 > 0 && numM2 <= 12) ? sqlServ.DevuelveMes(numM2) : s.mesHasta;
                        if (!string.IsNullOrEmpty(mesTexto))
                            mesTexto += " - " + m2Text;
                        else
                            mesTexto = m2Text;
                    }

                    string anioTexto = "";
                    if (!string.IsNullOrEmpty(s.anio) && s.anio != "0")
                    {
                        anioTexto = s.anio;
                    }
                    if (!string.IsNullOrEmpty(s.anioHasta) && s.anioHasta != "0" && s.anioHasta != s.anio)
                    {
                        if (!string.IsNullOrEmpty(anioTexto))
                            anioTexto += " - " + s.anioHasta;
                        else
                            anioTexto = s.anioHasta;
                    }

                    if (!string.IsNullOrEmpty(mesTexto))
                    {
                        txtMesDeclaracion.Text = mesTexto;
                    }
                    if (!string.IsNullOrEmpty(anioTexto))
                    {
                        txtAnioDeclaracion.Text = anioTexto;
                    }
                }
                catch { }
                int idPeriodicidad = ObtenerPeriodicidadServicio(db, s);
                if (idPeriodicidad > 0 && ddlPeriodicidad.Items.FindByValue(idPeriodicidad.ToString()) != null)
                    ddlPeriodicidad.SelectedValue = idPeriodicidad.ToString();
                if (s.idServicioTipo == 1)
                {
                    ddlTipo.SelectedValue = "GENERAL";
                    Label1.Text = "Periodo";
                }
                if (s.idServicioTipo == 2)
                {
                    ddlTipo.SelectedValue = "MANEJO";
                    Label1.Text = "Inicio del servicio";
                }
                if (s.idServicioTipo == 3)
                {
                    ddlTipo.SelectedValue = "NUEVO";
                    Label1.Text = "Periodo de Analisis";
                }

                Datos.GTSERVICIOS se = new Datos.GTSERVICIOS();
                se = db.GTSERVICIOS.Single(a => a.idServicio == s.idServicio);
                lblServicio.Text = se.descripcion;
                lblServicio_Header.Text = se.descripcion;
                if (se.anioDesde == true)
                {
                    lblAnioInicio.Visible = true;
                    txtAnioInicio.Visible = true;
                }
                else
                {
                    lblAnioInicio.Visible = false;
                    txtAnioInicio.Visible = false;
                }
                if (se.mesDesde == true)
                {
                    lblMesInicio.Visible = true;
                    ddlMesInicio.Visible = true;
                }
                else
                {
                    lblMesInicio.Visible = false;
                    ddlMesInicio.Visible = false;
                }
                if (se.anioHasta == true)
                {
                    lblDesde.Visible = true;
                    lblHasta.Visible = true;
                    lblAnioHasta.Visible = true;
                    txtAnioFinal.Visible = true;
                }
                else
                {
                    lblDesde.Visible = false;
                    lblHasta.Visible = false;
                    lblAnioHasta.Visible = false;
                    txtAnioFinal.Visible = false;
                }
                if (se.mesHasta == true)
                {

                    lblMesHasta.Visible = true;
                    ddlMesFinal.Visible = true;
                }
                else
                {
                    lblMesHasta.Visible = false;
                    ddlMesFinal.Visible = false;
                }
                txtAnioInicio.Text = s.anio.ToString();
                try
                {
                    txtAnioFinal.Text = s.anioHasta.ToString();
                }
                catch
                {

                }

                try
                {
                    ddlMesInicio.SelectedValue = s.mes;
                }
                catch
                {

                }
                try
                {
                    ddlMesFinal.SelectedValue = s.mesHasta;
                }
                catch
                {

                }
                try
                {
                    if (ddlMes.Items.FindByValue(s.mes) != null)
                        ddlMes.SelectedValue = s.mes;
                }
                catch
                {
                }

                SeleccionarSemestrePorRango(s.mes, s.mesHasta);
                visibleTipoPeriodicidad();
                //if (s.mes != null)
                //{
                //    ddlSemestre.Visible = true;
                //    ddlMes.Visible = false;
                //}
                //else
                //{
                //    ddlSemestre.Visible = false;
                //    ddlMes.Visible = true;
                //}
            }
        }
        void cargaPeriodicidad()
        {
            using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                ddlPeriodicidad.DataSource = db.GTIVAPERIODICIDAD.ToList();
                ddlPeriodicidad.DataTextField = "descripcion";
                ddlPeriodicidad.DataValueField = "idPeriodicidad";
                ddlPeriodicidad.DataBind();
            }
        }
        protected void txtNombreC_DataSourceSelect1(object sender, Telerik.Web.UI.AutoCompleteBoxDataSourceSelectEventArgs e)
        {
            if (cbx_opcion.SelectedValue == "N")
            {
                string filtro = "%" + e.FilterString.Trim();
                filtro = filtro.Replace(" ", "%");
                filtro = filtro + "%";
                SqlDataSource1.SelectCommand = "SELECT [codCliente], [nombreRazonSocial] FROM [CLIENTES] where nombreRazonSocial like '" + filtro + "' and estado = 'A'";
            }
            else
            {
                SqlDataSource1.SelectCommand = "SELECT [codCliente], [nombreRazonSocial] FROM [CLIENTES] where numeroIdentificacion like '%" + e.FilterString + "%' and estado = 'A'";
            }
        }

        protected void txtNombreC_EntryAdded1(object sender, Telerik.Web.UI.AutoCompleteEntryEventArgs e)
        {
            int idCli = v.validaNumInt(txtNombreC.Entries[0].Value);
            cargaCliente(idCli);
        }
        void cargaCliente(int idCli)
        {
            using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                Datos.CLIENTES c = new Datos.CLIENTES();
                c = db.CLIENTES.Single(a => a.codCliente == idCli);
                lblNombre.Text = c.nombreRazonSocial;
                try {
                    if (!lblServicio_Header.Text.Contains(c.nombreRazonSocial)) {
                        lblServicio_Header.Text = lblServicio.Text + " - " + c.nombreRazonSocial;
                    }
                } catch {}
                lblRuc.Text = c.numeroIdentificacion;
                lblActividadesRuc.Text = c.actividadEconomica;
                lblActEmpresarial.Text = c.actividadContribuyente;

                if (string.IsNullOrEmpty(txtClase.Text)) txtClase.Text = c.clasificacionPyme;
                if (string.IsNullOrEmpty(txtTipoDeclaracion.Text)) txtTipoDeclaracion.Text = c.observaciones;
                if (string.IsNullOrEmpty(txtMesDeclaracion.Text)) txtMesDeclaracion.Text = c.mesIngreso;
                if (string.IsNullOrEmpty(txtAnioDeclaracion.Text)) txtAnioDeclaracion.Text = c.anioIngreso;

                if (c.periodicidad != null)
                {
                    var per = db.GTIVAPERIODICIDAD.FirstOrDefault(p => p.idPeriodicidad == c.periodicidad);
                    lblPeriodicidadText.Text = per != null ? per.descripcion : "";
                }
                else
                {
                    lblPeriodicidadText.Text = "";
                }
            }
        }
        protected void cbx_opcion_SelectedIndexChanged(object sender, EventArgs e)
        {

        }



        protected void ddlDiscapacidad_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (ddlDiscapacidad.SelectedValue == "SI")
            {
                lblPorcDis.Visible = true;
                txtPorcDiscapacidad.Visible = true;
            }
            else
            {
                lblPorcDis.Visible = false;
                txtPorcDiscapacidad.Visible = false;
            }
        }

        protected void ddlSemestre_SelectedIndexChanged(object sender, EventArgs e)
        {
            cargaInicio(v.validaNumInt(lblIdServicio.Text));
            cargaractividades(v.validaNumInt(lblIdMovimiento.Text));
            Session["idMovimiento"] = lblIdMovimiento.Text;

        }

        protected void ddlMes_SelectedIndexChanged(object sender, EventArgs e)
        {
            cargaInicio(v.validaNumInt(lblIdServicio.Text));
            //cargaractividades(v.validaNumInt(lblIdMovimiento.Text));
            Session["idMovimiento"] = lblIdMovimiento.Text;
        }

        protected void ddlPeriodicidad_SelectedIndexChanged(object sender, EventArgs e)
        {
            visibleTipoPeriodicidad();
        }
        void visibleTipoPeriodicidad()
        {
            lblTipoPeriodicidad.Visible = true;
            if (ddlPeriodicidad.SelectedValue == "1")
            {
                ddlMes.Visible = true;
                ddlSemestre.Visible = false;
                lblTipoPeriodicidad.Text = "Seleccione Mes";

            }
            if (ddlPeriodicidad.SelectedValue == "2")
            {
                ddlMes.Visible = false;
                ddlSemestre.Visible = true;
                lblTipoPeriodicidad.Text = "Seleccione Semestre";

            }
        }

        protected void txtAnioInicio_TextChanged(object sender, EventArgs e)
        {
            cargaInicio(v.validaNumInt(lblIdServicio.Text));
            Session["idMovimiento"] = lblIdMovimiento.Text;

        }

        protected void ImageButton1_Click(object sender, ImageClickEventArgs e)
        {

            //if (ddlActividad1.SelectedIndex == 0)
            //{
            //    ScriptManager.RegisterClientScriptBlock(Page, GetType(), "msgbox", "alert('Seleccione actividad 1');", true);
            //    return;
            //}
            //if (ddlActividad2.SelectedIndex == 0)
            //{
            //    ScriptManager.RegisterClientScriptBlock(Page, GetType(), "msgbox", "alert('Seleccione actividad 2');", true);
            //    return;
            //}
            //if (ddlPeriodicidad.SelectedValue == "1")
            //{
            //    if (ddlMesInicio .SelectedValue == "0")
            //    {
            //        ScriptManager.RegisterClientScriptBlock(Page, GetType(), "msgbox", "alert('Seleccione mes');", true);
            //        return;
            //    }
            //}
            //if (v.validaNumInt(txtAnioInicio.Text) == 0)
            //{
            //    ScriptManager.RegisterClientScriptBlock(Page, GetType(), "msgbox", "alert('Ingrese anio');", true);
            //    return;
            //}
            //if (ddlPeriodicidad.SelectedValue == "2")
            //{
            //    if (ddlMesInicio.SelectedValue == "0")
            //    {
            //        ScriptManager.RegisterClientScriptBlock(Page, GetType(), "msgbox", "alert('Ingrese en que mes inicia el semestre');", true);
            //        return;
            //    }
            //    if (ddlMesFinal.SelectedValue == "0")
            //    {
            //        ScriptManager.RegisterClientScriptBlock(Page, GetType(), "msgbox", "alert('Ingrese en que mes finaliza el semestre');", true);
            //        return;
            //    }
            //}
            using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                int idServicio = v.validaNumInt(lblIdServicio.Text);
                string mes = ddlMes.SelectedItem.Text;
                string semestre = ddlSemestre.SelectedItem.Text;
                int anio = v.validaNumInt(txtAnioInicio.Text);
                Datos.GTINICIAL c = new Datos.GTINICIAL();
                Boolean graba = false;
                try
                {
                   
                        c = db.GTINICIAL.Single(a => a.idServicio == idServicio);
                    
                }
                catch
                {
                    graba = true;
                }
                                int idCliToSave = v.validaNumInt(lblIdCli.Text);
                if (idCliToSave > 0)
                {
                    var cli = db.CLIENTES.FirstOrDefault(x => x.codCliente == idCliToSave);
                    if (cli != null)
                    {
                        cli.clasificacionPyme = txtClase.Text;
                        cli.observaciones = txtTipoDeclaracion.Text;
                        cli.mesIngreso = txtMesDeclaracion.Text;
                        cli.anioIngreso = txtAnioDeclaracion.Text;
                    }
                }

                c.anio = v.validaNumInt(txtAnioInicio.Text);
                c.aplicaDiscapacidad = ddlDiscapacidad.SelectedValue;
                c.aplicaTerceraEdad = lblTerceraEdad.Text;
                c.idCli = v.validaNumInt(lblIdCli.Text);
                c.idServicio = v.validaNumInt(lblIdServicio.Text);
                c.porcentaje = v.validaNumInt(txtPorcDiscapacidad.Text);
                try
                {
                    c.regimen = v.validaNumInt(ddlRegimen.SelectedValue);
                }
                catch
                {

                }

                c.ctCompras = v.validaNum(txtCompras.Text);
                c.ctRetencion = v.validaNum(txtRetenciones.Text);
                c.IvaPendiente = v.validaNum(txtIva.Text);
                c.casilla485 = v.validaNum(txtComprasSemestral.Text);
                c.c485Credito = v.validaNum(txtRetencionesSemestral.Text);
                c.aniosAnteriores = v.validaNum(txtRentaAniosAnt.Text);
                c.anioAnterior = v.validaNumInt(txtRentaAnio.Text);
                c.isdAnterior = v.validaNum(txtIsdAcumulado.Text);
                c.creditoTributarioAporteP = v.validaNum(txtAporteSegSocial.Text);
                c.enagenación = v.validaNum(txtCredRentaUnico.Text);
                c.periodicidad = v.validaNumInt(ddlPeriodicidad.SelectedValue);
                c.mes = ddlPeriodicidad.SelectedValue == "1" ? ddlMes.SelectedItem.Text : null;
                c.semestre = ddlPeriodicidad.SelectedValue == "2" ? ddlSemestre.SelectedItem.Text : null;
                c.actividad = ddlActividad1.SelectedValue;
                try
                {
                    c.actividad2 = ddlActividad2.SelectedValue;
                }
                catch
                {

                }

                c.declaracion = v.validaNumInt(ddlDeclaracion.SelectedValue);
                c.desdeMes = ddlMesInicio.SelectedItem.Text;
                c.hastaMes = ddlMesFinal.SelectedItem.Text;
                c.factor = v.validaNum(txtFactor.Text);
                c.impuesto = v.validaNum(txtImpuesto.Text);
                c.interes = v.validaNum(txtInteres.Text);
                c.multa = v.validaNum(txtMulta.Text);
                c.tipo = ddlTipo.SelectedValue;
                c.mesNumero = ddlPeriodicidad.SelectedValue == "1" ? v.validaNumInt(ddlMes.SelectedValue) : 0;
                c.desdeMesNum = v.validaNumInt(ddlMesInicio.SelectedValue);
                c.hastaMesNum = v.validaNumInt(ddlMesFinal.SelectedValue);
                c.rebaja = v.validaNum(txtRebaja.Text);
                c.c625 = v.validaNum(txtPrescipcion.Text);
                c.chkVentas = CheckBox1.Checked;
                c.chkPorc = CheckBox2.Checked;
                if (CheckBox1.Checked == true)
                {
                    c.casilla486 = v.validaNumInt(ddlMesAPagar.SelectedValue);
                    c.casilla487 = ddlCopci.SelectedValue;
                }
                else
                {
                    c.casilla486 = 0;
                    c.casilla487 = "0";
                }
                if (CheckBox2.Checked == true)
                {
                    c.por10 = v.validaNum(txt10.Text);
                    c.por20 = v.validaNum(txt20.Text);
                    c.por30 = v.validaNum(txt30.Text);
                    c.por50 = v.validaNum(txt50.Text);
                    c.por70 = v.validaNum(txt70.Text);
                    c.por100 = v.validaNum(txt100.Text);
                }
                else
                {
                    c.por10 = 0;
                    c.por20 = 0;
                    c.por30 = 0;
                    c.por50 = 0;
                    c.por70 = 0;
                    c.por100 = 0;
                }
                GuardarPeriodicidadServicio(db, idServicio, v.validaNumInt(ddlPeriodicidad.SelectedValue));
                if (graba == true)
                    db.GTINICIAL.Add(c);
                try
                {
                    db.SaveChanges();
                }
                catch(Exception ex)
                {

                }
                
                lblIdMovimiento.Text = c.sec.ToString();
                Session["idMovimiento"] = lblIdMovimiento.Text;
                grabaCred();
                //grabaActividades(c.sec);
                //Response.Redirect("Ingresos.aspx");
                //ltrVentas.Text = @"<iframe width =""100%"" src=ingresos.aspx></iframe>";
                //try
                //{
                //    if (v.validaNumInt(Session["pestana"].ToString()) == 1)
                //    {
                //        RadTabStrip1.SelectedIndex = 1;
                //        paginas.SelectedIndex = 1;
                //    }
                //    if (v.validaNumInt(Session["pestana"].ToString()) == 2)
                //    {
                //        RadTabStrip1.SelectedIndex = 2;
                //        paginas.SelectedIndex = 2;
                //    }
                //    if (v.validaNumInt(Session["pestana"].ToString()) == 3)
                //    {
                //        RadTabStrip1.SelectedIndex = 3;
                //        paginas.SelectedIndex = 3;
                //    }
                //}
                //catch
                //{
                //    RadTabStrip1.SelectedIndex = 1;
                //    paginas.SelectedIndex = 1;
                //}

            }
        }

        protected void CheckBox1_CheckedChanged(object sender, EventArgs e)
        {
            if (CheckBox1.Checked == true)
                pnlVentas.Visible = true;
            else
                pnlVentas.Visible = false;
        }

        protected void CheckBox2_CheckedChanged(object sender, EventArgs e)
        {
            if (CheckBox2.Checked == true)
                pnlPorcentaje.Visible = true;
            else
                pnlPorcentaje.Visible = false;
        }

        void grabaCred()
        {
            using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                int idMov = v.validaNumInt(lblIdMovimiento.Text);
                var Ini = db.GTINICIAL.Single(a => a.sec == idMov);
                int numMeses = v.validaNumInt(Ini.casilla486.ToString());
                DateTime fechaInicio;
                DateTime fechaPagar;
                try
                {
                    fechaInicio = Convert.ToDateTime(Ini.anio + "/" + Ini.desdeMesNum + "/01");
                    fechaPagar = fechaInicio.AddMonths(numMeses);
                }
                catch
                {
                    fechaPagar = DateTime.Today;
                }


                Datos.GTPAGOCREDITO p = new Datos.GTPAGOCREDITO();
                try
                {
                    p = db.GTPAGOCREDITO.Single(a => a.idInicio == idMov);
                    p.fechaPago = fechaPagar;
                    db.SaveChanges();
                }
                catch
                {

                }
            }
        }
        protected void RadTabStrip1_TabClick1(object sender, RadTabStripEventArgs e)
        {
            try {
                System.IO.File.AppendAllText(@"C:\Users\franc\.gemini\antigravity\brain\8f836ff2-a1c1-4537-968e-6e3495e9f935\scratch\debug.log", "TabClick1 fired at " + System.DateTime.Now.ToString() + ". Clicked Index: " + e.Tab.Index + ", SelectedIndex before: " + RadTabStrip1.SelectedIndex + ", lblIdMovimiento: " + lblIdMovimiento.Text + "\n");
            } catch {}
            try {
                lblServicio_Header.Text = lblServicio.Text + " - " + lblNombre.Text;
            } catch {}
            ltrCompras.Text = "";
            ltrDdeclaracion.Text = "";
            //ltrReportes.Text = "";
            ltrVentas.Text = "";
            Session["idMovimiento"] = lblIdMovimiento.Text;
            if (RadTabStrip1.SelectedIndex == 1)
            {
                //Session["pestana"] = 1;
                if (lblIdMovimiento.Text == "")
                    ImageButton1_Click(null, null);
                else
                    ltrVentas.Text = @"<iframe width =""100%"" src=ingresos.aspx></iframe>";
            }
            if (RadTabStrip1.SelectedIndex == 2)
            {
                //Session["pestana"] = 2;
                if (lblIdMovimiento.Text == "")
                    ImageButton1_Click(null, null);
                else
                    ltrCompras.Text = @"<iframe width =""100%"" src=compras.aspx?v=2></iframe>";

            }
            if (RadTabStrip1.SelectedIndex == 3)
            {
                //Session["pestana"] = 3;
                if (lblIdMovimiento.Text == "")
                    ImageButton1_Click(null, null);
                else
                    ltrDdeclaracion.Text = @"<iframe width =""100%"" src=DeclaracionIva.aspx></iframe>";

            }
            if (RadTabStrip1.SelectedIndex == 5)
            {
                var pvResumen = paginas.FindPageViewByID("RESUMEN_IVA");
                if (pvResumen != null)
                {
                    pvResumen.ContentUrl = string.IsNullOrWhiteSpace(lblIdMovimiento.Text)
                        ? "ResumenDeclaracionIva.aspx"
                        : "ResumenDeclaracionIva.aspx?idMov=" + Server.UrlEncode(lblIdMovimiento.Text) + "&v=" + DateTime.UtcNow.Ticks;
                }
            }
            if (RadTabStrip1.SelectedIndex == 6)
            {
                var pvReporte = paginas.FindPageViewByID("REPORTE_IRG");
                if (pvReporte != null)
                {
                    pvReporte.ContentUrl = string.IsNullOrWhiteSpace(lblIdMovimiento.Text)
                        ? "ReporteIngresosRetencionesGastos.aspx"
                        : "ReporteIngresosRetencionesGastos.aspx?idMov=" + Server.UrlEncode(lblIdMovimiento.Text) + "&v=" + DateTime.UtcNow.Ticks;
                }
            }
        }

        protected void ddlActividad1_SelectedIndexChanged(object sender, EventArgs e)
        {
            lblMensajeTipoAct.Text = "";
            verificaActividadIngresos();
            verificaActividadEgresos();
        }
        void verificaActividadIngresos()
        {
            try
            {
                using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
                {
                    int idMov = v.validaNumInt(lblIdMovimiento.Text);
                    var Ini = db.GTINICIAL.Single(a => a.sec == idMov);
                    Clases.sqlMetodos sql = new Clases.sqlMetodos();
                    DataTable dt;
                    string cond = "";
                    if (ddlActividad1.SelectedIndex > 0)
                    {
                        cond = " and tipoFacturacion <> " + ddlActividad1.SelectedValue;
                    }
                    if (ddlActividad2.SelectedIndex > 0)
                    {
                        cond += " and tipoFacturacion <> " + ddlActividad2.SelectedValue;
                    }
                    dt = sql.EjecutarConsulta("select  * from gtingresos where year(fechaEmision) = " + Ini.anio + " and idCliente = " + lblIdCli.Text + " " + cond + "", null).Tables[0];
                    if (dt.Rows.Count > 0)
                    {
                        lblMensajeTipoAct.Text = "Existen tipos de actividades registradas en Ventas diferentes a las descritas";
                    }

                }

            }
            catch
            {

            }


        }
        void verificaActividadEgresos()
        {
            try
            {
                using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
                {
                    int idMov = v.validaNumInt(lblIdMovimiento.Text);
                    var Ini = db.GTINICIAL.Single(a => a.sec == idMov);
                    Clases.sqlMetodos sql = new Clases.sqlMetodos();
                    DataTable dt;
                    string cond = "";
                    if (ddlActividad1.SelectedIndex > 0)
                    {
                        cond = " and tipoFacturacion <> " + ddlActividad1.SelectedValue;
                    }
                    if (ddlActividad2.SelectedIndex > 0)
                    {
                        cond += " and tipoFacturacion <> " + ddlActividad2.SelectedValue;
                    }
                    dt = sql.EjecutarConsulta("select  * from gtcompras where year(fechaEmision) = " + Ini.anio + " and idCliente = " + lblIdCli.Text + " " + cond + "", null).Tables[0];
                    if (dt.Rows.Count > 0)
                    {
                        lblMensajeTipoAct.Text += "<br>Existen tipos de actividades registradas en Compras diferentes a las descritas";
                    }

                }

            }
            catch
            {

            }


        }
        protected void ddlActividad2_SelectedIndexChanged(object sender, EventArgs e)
        {
            lblMensajeTipoAct.Text = "";
            verificaActividadIngresos();
            verificaActividadEgresos();
        }
    
        protected void btnFinalizarInicio_Click(object sender, EventArgs e)
        {
            try
            {
                int cod = v.validaNumInt(lblIdMovimiento.Text);
                if (cod <= 0)
                {
                    ScriptManager.RegisterClientScriptBlock(this, GetType(), "errorSinMovimiento",
                        "alert('No se pudo identificar el servicio activo para finalizar.');", true);
                    return;
                }

                using (Datos.DB_9AE444_facturacionAvEntities dbVenta = new Datos.DB_9AE444_facturacionAvEntities())
                {
                    var vta = dbVenta.GTCLIENTESSERVICIOS.FirstOrDefault(a => a.sec == cod);
                    if (vta != null)
                    {
                        int idServicioVta = vta.idServicio ?? 0;
                        var srvVta = dbVenta.GTSERVICIOS.FirstOrDefault(s => s.idServicio == idServicioVta);
                        string descVta = srvVta != null ? (srvVta.descripcion ?? "") : "";

                        if (AspxMvc.GestionTributaria.HerenciaStore.EsHerencia(idServicioVta, descVta))
                        {
                            string errorHerencia;
                            if (!AspxMvc.GestionTributaria.HerenciaStore.PuedeFinalizar(cod, out errorHerencia))
                            {
                                ScriptManager.RegisterClientScriptBlock(this, GetType(), "bloqueoFinalizarHerencia",
                                    "alert(" + AspxMvc.GestionTributaria.HerenciaStore.Serializador().Serialize(errorHerencia).Replace("<", "\\u003c") + ");", true);
                                return;
                            }
                        }

                        if (AspxMvc.GestionTributaria.AnexoPatrimonialStore.EsAnexoPatrimonial(idServicioVta, descVta))
                        {
                            var estadoAnalisis = AspxMvc.GestionTributaria.AnexoPatrimonialStore.ObtenerEstadoAnalisis(cod);
                            if (!estadoAnalisis.PuedeFinalizar)
                            {
                                ScriptManager.RegisterClientScriptBlock(this, GetType(), "bloqueoFinalizarPatrimonial",
                                    "alert('El Anexo Patrimonial requiere validación de las 3 categorías (Inmuebles, Vehículos, Bienes Muebles), confirmación del análisis y generación del archivo ZIP antes de finalizar. Ingrese a la gestión para completar el flujo.');", true);
                                return;
                            }
                        }
                    }
                }

                int usuarioId = 0;
                if (Session["userId"] != null)
                    usuarioId = Convert.ToInt32(Session["userId"]);

                if (!AspxMvc.VentasFlujoService.FinalizarVenta(cod, usuarioId))
                {
                    ScriptManager.RegisterClientScriptBlock(this, GetType(), "errorFinalizar",
                        "alert('No fue posible finalizar el servicio.');", true);
                }
                else
                {
                    ScriptManager.RegisterClientScriptBlock(this, GetType(), "okFinalizar",
                        "alert('El servicio ha sido finalizado con éxito.'); window.location.href = window.location.href;", true);
                }
            }
            catch (Exception ex)
            {
                ScriptManager.RegisterClientScriptBlock(this, GetType(), "errorExcFinalizar",
                    "alert('Error al finalizar el servicio: " + ex.Message.Replace("'", "") + "');", true);
            }
        }
}
}
