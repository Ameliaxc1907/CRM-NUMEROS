using AspxMvc.Clases;
using System;
using System.Linq;
using System.Web.UI;
using System.Web.UI.WebControls;
namespace AspxMvc.PaginasUsuarios
{
    public partial class adminUsers : System.Web.UI.Page
    {
        Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities();
        valida v = new valida();
        protected void Page_Load(object sender, EventArgs e)
        {
            if (Session["userName"] == null)
                Response.Redirect("IngresoSistema.aspx");
            Clases.validaAccesos v = new Clases.validaAccesos();
            int userId = (int)Session["userId"];
            //if (v.acceso("usuarios", userId) == false)
            //    Response.Redirect("../inicial.aspx");
            pnlCargaMasivaClientes.Visible = UsuarioAdminCargaClientes();
            if (Page.IsPostBack == false)
            {
                cargaTipoUsuario();
                cagarVendedor();
                ActualizarEstadoFormulario();

            }
        }

        private void ActualizarEstadoFormulario()
        {
            bool enEdicion = !string.IsNullOrWhiteSpace(lblIdUser.Text);
            pnlModoEdicion.Visible = enEdicion;
            btnGrabar.Text = enEdicion ? "💾 Guardar cambios" : "💾 Grabar Usuario";

            if (enEdicion)
            {
                lblModoEdicion.Text = "Editando usuario ID " + lblIdUser.Text + " (" + txtUserName.Text.Trim() + ").";
            }
            else
            {
                lblModoEdicion.Text = string.Empty;
            }
        }

        private void SincronizarNombreCompleto()
        {
            txtNombre.Text = ObtenerNombreCompletoUsuario();
        }

        private string ObtenerNombreCompletoUsuario()
        {
            return (txtApellidos.Text.Trim() + " " + txtNombres.Text.Trim()).Trim();
        }

        public void cagarVendedor()
        {

            ddlVendedor.DataTextField = "nombre";
            ddlVendedor.DataValueField = "sec";
            ddlVendedor.DataSource = db.VENDEDOR.Where(a => a.estado == "S").ToList();
            ddlVendedor.DataBind();
            ddlVendedor.Items.Insert(0, "Seleccione vendedor");
        }
        void cargaTipoUsuario()
        {
            ddlTipoUsuario.DataTextField = "descripcion";
            ddlTipoUsuario.DataValueField = "idTipoUsuario";
            ddlTipoUsuario.DataSource = db.USUARIOTIPO.ToList();
            ddlTipoUsuario.DataBind();
            ddlTipoUsuario.Items.Insert(0, "Seleccione tipo Usuario");
        }
        protected void btnGrabar_Click(object sender, EventArgs e)
        {
            AdminUsuario valida = new AdminUsuario();
            //if (lblIdUser.Text == "")
            //{
            //    if (valida.verificaUser(txtUserName.Text) == 1)
            //    {
            //        // ClientScript.RegisterClientScriptBlock(GetType(), "mensaje", "alert('Usuario ya existe');", true);
            //        ScriptManager.RegisterClientScriptBlock(Page, GetType(), "mensaje", "alert('Usuario ya existe');document.getElementById('ContentPlaceHolder1_txtUserName').focus();", true);
            //        return;
            //    }
            //}
            if (ddlTipoUsuario.SelectedIndex == 0)
            {
                ScriptManager.RegisterClientScriptBlock(Page, GetType(), "mensaje", "alert('Seleccione tipo de usuario');document.getElementById('ContentPlaceHolder1_txtUserName').focus();", true);
                return;
            }
            //if (ddlVendedor.SelectedIndex == 0)
            //{
            //    ScriptManager.RegisterClientScriptBlock(Page, GetType(), "mensaje", "alert('Seleccione Vendedor');", true);
            //    return;
            //}
            Administracion ad = new Administracion();
            int resultado = 0;
            int idUser = (int)Session["userId"];
            int idEmpresa = 1;//(int)Session["idEmpresa"];
            int idSucursal = 1;//(int)Session["idSucursal"];
            int idCaja = 0;
            SincronizarNombreCompleto();
            grabaSucursal();
            grabaCaja();
            idSucursal = int.Parse(lblIdSucursal.Text);
            idCaja = int.Parse(lblIdCaja.Text);
            if (lblIdUser.Text == "")
            {
                if (txtPass.Text.Trim() == "")
                {
                    ScriptManager.RegisterClientScriptBlock(Page, GetType(), "mensaje", "alert('Nuevo usuario, es necesario que registre su password');", true);
                    return;
                }
                resultado = grabaUsuario(txtNombre.Text, txtUserName.Text, txtPass.Text, ddlEstado.SelectedValue, idUser, idEmpresa, idSucursal, idCaja);
                //    if (ddlTipoUsuario.SelectedValue == "3")
                //    {
                //        Datos.VENDEDOR v = new Datos.VENDEDOR();
                //        Boolean graba = false;
                //        try
                //        {
                //            v = db.VENDEDOR.Single(a => a.idUsuario == idUser);
                //        }
                //        catch
                //        {
                //            graba = true;
                //        }

                //        v.nombre = txtNombre.Text;
                //        if (graba == true)
                //            db.VENDEDOR.Add(v);
                //        db.SaveChanges();
                //        Datos.Usuario u = new Datos.Usuario();
                //        u = db.Usuario.Single(a => a.usu_secuencial == resultado);
                //        u.idVendedor = v.sec;
                //        db.SaveChanges();
                //    }
            }
            else
            {
                resultado = actualiza();
                if (resultado != 0)
                {
                    ScriptManager.RegisterClientScriptBlock(Page, GetType(), "mensaje", "alert('Actualización Exitosa');", true);
                    limpiar();
                }
                else
                    ScriptManager.RegisterClientScriptBlock(Page, GetType(), "mensaje", "alert('Error al actualizar el usuario');", true);
                return;
            }
            if (resultado != 0)
            {
                grabaPermisos(resultado);
                ScriptManager.RegisterClientScriptBlock(Page, GetType(), "mensaje", "alert('Ingreso Exitoso');", true);

            }
            else
                ScriptManager.RegisterClientScriptBlock(Page, GetType(), "mensaje", "alert('Error en el ingreso');", true);

            limpiar();

        }
        public int grabaUsuario(string nombre, string usuario, string pass, string estado, int idUser, int idEmpresa, int idSucursal, int idCaja)
        {
            Administracion ad = new Administracion();
            try
            {
                Datos.Usuario us = new Datos.Usuario();
                us.usu_estado = estado;
                us.usu_nombre = ObtenerNombreCompletoUsuario();
                us.usu_usuPassword = ad.devuelvePass(pass);
                us.usu_userName = usuario;
                us.usuario1 = idUser;
                us.idEmpresa = idEmpresa;
                us.idSucursal = idSucursal;
                us.idCaja = idCaja;
                us.tipoUsuario = int.Parse(ddlTipoUsuario.SelectedValue);
                us.Apellidos = txtApellidos.Text.Trim();
                us.Nombres = txtNombres.Text.Trim();
                us.cobranza = CheckBox1.Checked;
                db.Usuario.Add(us);
                using (var transaccion = db.Database.BeginTransaction())
                {
                    db.SaveChanges();
                    CambioPasswordService.MarcarPendiente(db, us.usu_secuencial);
                    transaccion.Commit();
                }
                lblIdUser.Text = us.usu_secuencial.ToString();
                grabaPerfil();
                grabaEjecutivo(us.usu_secuencial);
                grabaVendedor(us.usu_secuencial);
                return us.usu_secuencial;
            }
            catch
            {
                return 0;
            }
        }

        public int actualiza()
        {
            Administracion pass = new Administracion();
            try
            {
                Datos.CAJA c = new Datos.CAJA();
                Datos.SUCURSAL s = new Datos.SUCURSAL();
                Datos.Usuario u = new Datos.Usuario();
                int idUsu = int.Parse(lblIdUser.Text);
                int idCaja = int.Parse(lblIdCaja.Text);
                int idSuc = int.Parse(lblIdSucursal.Text);
                u = db.Usuario.Single(a => a.usu_secuencial == idUsu);
                u.usu_nombre = ObtenerNombreCompletoUsuario();
                u.usu_userName = txtUserName.Text.Trim();
                if (txtPass.Text.Trim() != "")
                    u.usu_usuPassword = pass.devuelvePass(txtPass.Text);
                u.usu_estado = ddlEstado.SelectedValue;
                u.tipoUsuario = int.Parse(ddlTipoUsuario.SelectedValue);
                u.Apellidos = txtApellidos.Text.Trim();
                u.Nombres = txtNombres.Text.Trim();
                u.idCaja = idCaja;
                u.idSucursal = idSuc;

                //if (u.idVendedor == null)
                //{
                //    Datos.VENDEDOR v = new Datos.VENDEDOR();
                //    v.nombre = txtNombre.Text;
                //    v.estado = "S";
                //    db.VENDEDOR.Add(v);
                //    db.SaveChanges();
                //    u.idVendedor = v.sec;
                //}
                u.cobranza = CheckBox1.Checked;
                //grabaPerfil();
                using (var transaccion = db.Database.BeginTransaction())
                {
                    db.SaveChanges();
                    if (txtPass.Text.Trim() != "")
                        CambioPasswordService.MarcarPendiente(db, u.usu_secuencial);
                    transaccion.Commit();
                }
                grabaEjecutivo(u.usu_secuencial);
                grabaVendedor(u.usu_secuencial);
                return 1;
            }
            catch
            {

                return 0;
            }

        }
        public void grabaEjecutivo(int idUsuario)
        {
            try
            {
                Boolean? Ejecutivo = false;
                int tipoUser = int.Parse(ddlTipoUsuario.SelectedValue);
                Datos.USUARIOTIPO tu = new Datos.USUARIOTIPO();
                int cont = 0;
                try
                {
                    tu = db.USUARIOTIPO.Single(a => a.idTipoUsuario == tipoUser);
                    Ejecutivo = tu.ejecutivoCuenta;
                    if (Ejecutivo == null)
                        Ejecutivo = false;
                }
                catch
                {
                }

                Datos.GTEJECUTIVOCUENTA us = new Datos.GTEJECUTIVOCUENTA();
                try
                {
                    us = db.GTEJECUTIVOCUENTA.Single(a => a.idEjecutivoCuenta == idUsuario);
                    cont = 1;
                }
                catch
                {

                }

                us.estado = Ejecutivo;
                us.idUsuario = idUsuario;
                us.fecha = DateTime.Today; ;
                if (cont == 0 && Ejecutivo == true)
                    db.GTEJECUTIVOCUENTA.Add(us);

                db.SaveChanges();

            }
            catch
            {

            }

        }
        public void grabaVendedor(int idUsuario)
        {
            try
            {
                Boolean? Vendedor = false;
                int tipoUser = int.Parse(ddlTipoUsuario.SelectedValue);
                Datos.USUARIOTIPO tu = new Datos.USUARIOTIPO();
                int cont = 0;
                try
                {
                    tu = db.USUARIOTIPO.Single(a => a.idTipoUsuario == tipoUser);
                    Vendedor = tu.vendedor;
                    if (Vendedor == null)
                        Vendedor = false;
                }
                catch
                {
                }

                Datos.VENDEDOR us = new Datos.VENDEDOR();
                try
                {
                    us = db.VENDEDOR.Single(a => a.idUsuario == idUsuario);
                    cont = 1;
                }
                catch
                {

                }
                if (Vendedor == true)
                    us.estado = "S";
                else
                    us.estado = "N";
                us.idUsuario = idUsuario;
                us.nombre = ObtenerNombreCompletoUsuario();
                us.Apellidos = txtApellidos.Text.Trim();
                us.codigo = txtCodigo.Text.Trim();
                us.Nombres = txtNombres.Text.Trim();
                if (cont == 0 && Vendedor == true)
                    db.VENDEDOR.Add(us);
                db.SaveChanges();
            }
            catch
            {

            }

        }
        public int grabaCaja()
        {

            int idSuc = int.Parse(lblIdSucursal.Text);
            int idCaja = int.Parse(lblIdCaja.Text);
            if (txtCodEst.Text.Trim() != "" && txtPtoEmi.Text.Trim() != "")
            {
                Datos.CAJA c = new Datos.CAJA();
                try
                {
                    c = db.CAJA.Single(a => a.numCaja == idCaja);
                    c.serie = txtCodEst.Text + txtPtoEmi.Text;
                    db.SaveChanges();
                    lblIdSucursal.Text = c.idSucursal.ToString();
                    lblIdCaja.Text = c.numCaja.ToString();
                    return (int)c.numCaja;
                }
                catch
                {
                    var max = db.CAJA.Max(a => a.numCaja);
                    c.serie = txtCodEst.Text + txtPtoEmi.Text;
                    c.numCaja = max + 1;
                    c.idSucursal = idSuc;
                    db.CAJA.Add(c);
                    db.SaveChanges();
                    lblIdCaja.Text = c.numCaja.ToString();
                    return (int)c.numCaja;
                }
            }
            return 0;
        }

        public int grabaSucursal()
        {

            if (txtDirEst.Text.Trim() != "")
            {
                Datos.SUCURSAL c = new Datos.SUCURSAL();
                try
                {
                    if (lblIdSucursal.Text == "0")
                    {
                        var max = db.SUCURSAL.Max(a => a.idSucursal);
                        c.Direccion = txtDirEst.Text.Trim();
                        c.idSucursal = max + 1;
                        db.SUCURSAL.Add(c);
                        db.SaveChanges();
                        lblIdSucursal.Text = c.idSucursal.ToString();
                        return (int)c.idSucursal;
                    }
                    else
                    {
                        int idsuc = int.Parse(lblIdSucursal.Text);
                        c = db.SUCURSAL.Single(a => a.idSucursal == idsuc);
                        c.Direccion = txtDirEst.Text;
                        db.SaveChanges();
                    }
                }
                catch
                {

                }
            }
            return 0;
        }

        public void grabaPermisos(int idUser)
        {
            Datos.PERMISO p = new Datos.PERMISO();
            p.Retencion = "N";
            p.Clientes = "N";
            p.Emisor = "N";
            p.Factura = "N";
            p.GuiaRemisión = "N";
            p.NotaCredito = "N";
            p.NotaDebito = "N";
            p.Productos = "N";
            p.Retencion = "N";
            p.usuarios = "N";
            p.userId = idUser;
            db.PERMISO.Add(p);
            db.SaveChanges();
        }
        public void limpiar()
        {
            txtNombre.Text = "";
            txtPass.Text = "";
            txtUserName.Text = "";
            lblIdUser.Text = "";
            txtDirEst.Text = "";
            txtCodEst.Text = "";
            txtPtoEmi.Text = "";
            lblIdCaja.Text = "0";
            lblIdSucursal.Text = "0";
            txtConsulta.Text = "";
            txtCodigo.Text = "";
            ddlVendedor.SelectedIndex = 0;
            ddlTipoUsuario.SelectedIndex = 0;
            ddlEstado.SelectedValue = "A";
            txtApellidos.Text = "";
            txtNombres.Text = "";
            CheckBox1.Checked = false;
            ActualizarEstadoFormulario();
        }

        protected void txtUserName_TextChanged(object sender, EventArgs e)
        {

        }

        protected void TextBox1_TextChanged(object sender, EventArgs e)
        {

        }

        protected void Button1_Click(object sender, EventArgs e)
        {
            try
            {
                Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities();
                var query = from u in db.Usuario
                            where (u.usu_nombre.Contains(txtConsulta.Text) || u.usu_userName.Contains(txtConsulta.Text))
                            select new
                            {
                                Id_Usuario = u.usu_secuencial,
                                Apellidos = u.Apellidos,
                                Nombre = u.Nombres,
                                Nombre_Usuario = u.usu_userName,
                                Estado = u.usu_estado
                            };


                GridView1.Visible = true;
                GridView1.DataSource = query.ToList();
                GridView1.DataBind();
                GridView1.Visible = true;
            }
            catch
            {


            }

        }

        protected void Button2_Click(object sender, EventArgs e)
        {
            //if (lblIdUser.Text == "")
            //{
            //    ScriptManager.RegisterClientScriptBlock(Page, GetType(), "mensaje", "alert('Seleccione usuario');document.getElementById('ContentPlaceHolder1_txtUserName').focus();", true);
            //    return;
            //}
            //Session["NombreUsuario"] = txtNombre.Text;
            //Session["idUsuario"] = lblIdUser.Text;
            Response.Redirect("permisosUsuarios.aspx");
        }

        protected void GridView1_SelectedIndexChanging(object sender, GridViewSelectEventArgs e)
        {
            try
            {
                Datos.CAJA c = new Datos.CAJA();
                Datos.SUCURSAL s = new Datos.SUCURSAL();
                Datos.Usuario u = new Datos.Usuario();

                
                lblIdUser.Text = GridView1.Rows[e.NewSelectedIndex].Cells[1].Text;
                int idUser = int.Parse(lblIdUser.Text);
                u = db.Usuario.Single(a => a.usu_secuencial == idUser);
                try
                {
                    ddlVendedor.SelectedValue = u.idVendedor.ToString();
                }
                catch
                {

                }
                try
                {
                    ddlTipoUsuario.SelectedValue = u.tipoUsuario.ToString();
                }
                catch
                {

                }
                try
                {
                    txtCodigo.Text = db.VENDEDOR.Single(a => a.sec == u.idVendedor).codigo;
                }
                catch
                {

                }
                txtApellidos.Text = u.Apellidos;
                txtNombres.Text = u.Nombres;
                txtNombre.Text = u.usu_nombre;
                txtUserName.Text = u.usu_userName;
                lblIdCaja.Text = (u.idCaja ?? 0).ToString();
                lblIdSucursal.Text = (u.idSucursal ?? 1).ToString();
                ddlEstado.SelectedValue = string.IsNullOrWhiteSpace(u.usu_estado) ? "A" : u.usu_estado;
                try
                {
                    CheckBox1.Checked = Convert.ToBoolean(u.cobranza);
                }
                catch
                {

                }
                GridView1.Visible = false;
                ActualizarEstadoFormulario();
            }
            catch
            {
            }

        }
        public string verificaCaja()
        {
            Datos.CAJA c = new Datos.CAJA();
            try
            {
                c = db.CAJA.Single(a => a.serie == txtCodEst.Text + txtPtoEmi.Text);
                lblIdSucursal.Text = c.idSucursal.ToString();
                lblIdCaja.Text = c.numCaja.ToString();

                return c.serie;
            }
            catch
            {
                lblIdCaja.Text = "0";
                return "";
            }

        }
        public string sucursalCaja()
        {
            Datos.SUCURSAL c = new Datos.SUCURSAL();

            try
            {
                var ca = db.CAJA.Where(a => a.serie.Substring(0, 3) == txtCodEst.Text);
                foreach (var caja in ca)
                {
                    lblIdSucursal.Text = caja.idSucursal.ToString();
                    break;
                }
                if (ca.ToList().Count != 0)
                {
                    int idSuc = int.Parse(lblIdSucursal.Text);
                    lblIdSucursal.Text = idSuc.ToString();
                    c = db.SUCURSAL.Single(a => a.idSucursal == idSuc);
                    txtDirEst.Text = c.Direccion;
                    return c.Direccion;
                }
                else
                {
                    txtDirEst.Text = "";
                    lblIdSucursal.Text = "0";
                    return "";
                }
            }
            catch
            {
                return "";
            }

        }
        protected void txtPtoEmi_TextChanged(object sender, EventArgs e)
        {
            if (txtPtoEmi.Text == "")
            {
                string serie = "";
                serie = verificaCaja();
                txtDirEst.Focus();
            }

        }

        protected void txtCodEst_TextChanged(object sender, EventArgs e)
        {
            string serie = "";
            sucursalCaja();
            serie = verificaCaja();
            txtPtoEmi.Focus();
        }

        protected void Button3_Click(object sender, EventArgs e)
        {
            limpiar();
            GridView1.Visible = false;
        }

        protected void btnCancelarEdicion_Click(object sender, EventArgs e)
        {
            limpiar();
            GridView1.Visible = false;
        }

        protected void btnGrabar0_Click(object sender, EventArgs e)
        {
            //    grabaVendedor();
            //    cagarVendedor();
            //    ScriptManager.RegisterClientScriptBlock(Page, GetType(), "mensaje", "alert('Vendedor registrado con éxito');document.getElementById('ContentPlaceHolder1_txtUserName').focus();", true);
            //    return;
        }
        //protected Boolean grabaVendedor()
        //{
        //    Boolean graba = false;
        //    try
        //    {

        //        int idVend = v.validaNumInt(lblid.Text);
        //        Datos.VENDEDOR p = new Datos.VENDEDOR();
        //        try
        //        {
        //            p = db.VENDEDOR.Single(a => a.sec == idVend);
        //        }
        //        catch
        //        {
        //            graba = true;
        //        }
        //        p.nombre = txtApellidos.Text.Trim() + " " + txtNombre.Text.Trim();
        //        p.Apellidos = txtApellidos.Text.Trim();
        //        p.codigo = txtCodigo.Text.Trim();
        //        p.Nombres = txtNombre.Text.Trim();
        //        if (graba == true)
        //            db.VENDEDOR.Add(p);
        //        db.SaveChanges();
        //        ddlVendedor.SelectedValue = p.sec.ToString();
        //        return true;
        //    }
        //    catch
        //    {
        //        return false;

        //    }


        //}
        private void grabaPerfil()
        {
            string envio = "";
            int idUsu = int.Parse(lblIdUser.Text);
            int idPerfil = v.validaNumInt(ddlTipoUsuario.SelectedValue);
            int resultado = 0;
            string scriptext = "";
            sqlMetodos sql = new sqlMetodos();
            var p = from a in db.PERFILES
                    where a.idPerfil == idPerfil
                    select new { a }
                    ;
            foreach (var b in p)
            {
                envio = "insert into menuacceso values (" + b.a.idMenu + "," + idUsu + ")";
                resultado = sql.EjecutarComando(envio, null);
                if (resultado < 0)
                {
                    scriptext = "alert('" + sql.MensajeError.Replace("'", "-") + "');";
                    ScriptManager.RegisterClientScriptBlock(Page, GetType(), "mensaje", scriptext, true);
                    break;
                }
            }

            if (resultado != -1)
            {
                scriptext = "alert('Transacción Exitosa');";
                ScriptManager.RegisterClientScriptBlock(Page, GetType(), "mensaje", scriptext, true);
                limpiar();
                return;
            }

        }
    }
}
