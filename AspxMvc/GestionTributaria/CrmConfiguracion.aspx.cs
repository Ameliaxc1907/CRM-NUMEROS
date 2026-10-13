using System;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.IO;
using System.Web.UI;
using System.Web.UI.WebControls;
using Telerik.Web.UI;

namespace AspxMvc.GestionTributaria
{
    public partial class CrmConfiguracion : Page
    {
        protected RadGrid rgFirmas;
        protected Label MensajeFirma;
        private readonly string connString = ConfigurationManager.ConnectionStrings["DB_9AE444_facturacionAvConnectionString"].ConnectionString;

        protected override void OnInit(EventArgs e)
        {
            if (Session["userName"] == null)
            {
                Response.Redirect("~/PaginasUsuarios/IngresoSistema.aspx");
                return;
            }
            if (Convert.ToString(Session["tipouser"]) != "1")
                throw new System.Web.HttpException(403, "Solo el administrador puede configurar las cuentas y firmas de correo.");
            ViewStateUserKey = Session.SessionID;
            base.OnInit(e);
            if (Page.Form != null)
                Page.Form.Enctype = "multipart/form-data";
        }

        protected void Page_Load(object sender, EventArgs e)
        {
            if (!IsPostBack && string.Equals(Request.QueryString["tab"], "firmas", StringComparison.OrdinalIgnoreCase))
            {
                RadTabStrip1.SelectedIndex = 3;
                RadMultiPage1.SelectedIndex = 3;
            }
        }

        private DataTable Consultar(string sql)
        {
            DataTable dt = new DataTable();
            using (SqlConnection conn = new SqlConnection(connString))
            {
                using (SqlCommand cmd = new SqlCommand(sql, conn))
                {
                    using (SqlDataAdapter da = new SqlDataAdapter(cmd))
                    {
                        da.Fill(dt);
                    }
                }
            }
            return dt;
        }

        private void EjecutarComando(string sql, Action<SqlCommand> addParams)
        {
            using (SqlConnection conn = new SqlConnection(connString))
            {
                using (SqlCommand cmd = new SqlCommand(sql, conn))
                {
                    addParams?.Invoke(cmd);
                    conn.Open();
                    cmd.ExecuteNonQuery();
                }
            }
        }

        // --- SMTP ---
        protected void rgSmtp_NeedDataSource(object sender, GridNeedDataSourceEventArgs e)
        {
            rgSmtp.DataSource = Consultar("SELECT * FROM GTCrmConfiguracionSmtp");
        }

                protected void rgSmtp_InsertCommand(object sender, GridCommandEventArgs e)
        {
            var item = e.Item as GridEditableItem;
            EjecutarComando("INSERT INTO GTCrmConfiguracionSmtp (Servidor, Puerto, Usuario, Contrasena, UsaSsl, RemitenteNombre, Activo, ServidorImap, PuertoImap, UsaSslImap, CarpetaEnviados) VALUES (@s, @p, @u, @c, @ssl, @rn, @a, @si, @pi, @ssli, @ce)", cmd => {
                cmd.Parameters.AddWithValue("@s", (item["Servidor"].Controls[0] as System.Web.UI.WebControls.TextBox).Text);
                cmd.Parameters.AddWithValue("@p", int.Parse((item["Puerto"].Controls[0] as RadNumericTextBox).Text));
                cmd.Parameters.AddWithValue("@u", (item["Usuario"].Controls[0] as System.Web.UI.WebControls.TextBox).Text);
                cmd.Parameters.AddWithValue("@c", (item["Contrasena"].Controls[0] as System.Web.UI.WebControls.TextBox).Text);
                cmd.Parameters.AddWithValue("@ssl", (item["UsaSsl"].Controls[0] as System.Web.UI.WebControls.CheckBox).Checked);
                cmd.Parameters.AddWithValue("@rn", (item["RemitenteNombre"].Controls[0] as System.Web.UI.WebControls.TextBox).Text);
                cmd.Parameters.AddWithValue("@a", (item["Activo"].Controls[0] as System.Web.UI.WebControls.CheckBox).Checked);
                
                object si = DBNull.Value;
                var txtSi = item["ServidorImap"].Controls[0] as System.Web.UI.WebControls.TextBox;
                if (txtSi != null && !string.IsNullOrWhiteSpace(txtSi.Text)) si = txtSi.Text;
                cmd.Parameters.AddWithValue("@si", si);
                
                object pi = DBNull.Value;
                var txtPi = item["PuertoImap"].Controls[0] as RadNumericTextBox;
                if (txtPi != null && !string.IsNullOrWhiteSpace(txtPi.Text)) pi = int.Parse(txtPi.Text);
                cmd.Parameters.AddWithValue("@pi", pi);
                
                bool ssli = true;
                var chkSsli = item["UsaSslImap"].Controls[0] as System.Web.UI.WebControls.CheckBox;
                if (chkSsli != null) ssli = chkSsli.Checked;
                cmd.Parameters.AddWithValue("@ssli", ssli);
                var carpetaEnviados = item["CarpetaEnviados"].Controls[0] as System.Web.UI.WebControls.TextBox;
                cmd.Parameters.AddWithValue("@ce", carpetaEnviados == null || string.IsNullOrWhiteSpace(carpetaEnviados.Text) ? (object)DBNull.Value : carpetaEnviados.Text.Trim());
            });
        }

                protected void rgSmtp_UpdateCommand(object sender, GridCommandEventArgs e)
        {
            var item = e.Item as GridEditableItem;
            int id = (int)item.GetDataKeyValue("Id");
            EjecutarComando("UPDATE GTCrmConfiguracionSmtp SET Servidor=@s, Puerto=@p, Usuario=@u, Contrasena=@c, UsaSsl=@ssl, RemitenteNombre=@rn, Activo=@a, ServidorImap=@si, PuertoImap=@pi, UsaSslImap=@ssli, CarpetaEnviados=@ce WHERE Id=@id", cmd => {
                cmd.Parameters.AddWithValue("@s", (item["Servidor"].Controls[0] as System.Web.UI.WebControls.TextBox).Text);
                cmd.Parameters.AddWithValue("@p", int.Parse((item["Puerto"].Controls[0] as RadNumericTextBox).Text));
                cmd.Parameters.AddWithValue("@u", (item["Usuario"].Controls[0] as System.Web.UI.WebControls.TextBox).Text);
                cmd.Parameters.AddWithValue("@c", (item["Contrasena"].Controls[0] as System.Web.UI.WebControls.TextBox).Text);
                cmd.Parameters.AddWithValue("@ssl", (item["UsaSsl"].Controls[0] as System.Web.UI.WebControls.CheckBox).Checked);
                cmd.Parameters.AddWithValue("@rn", (item["RemitenteNombre"].Controls[0] as System.Web.UI.WebControls.TextBox).Text);
                cmd.Parameters.AddWithValue("@a", (item["Activo"].Controls[0] as System.Web.UI.WebControls.CheckBox).Checked);
                cmd.Parameters.AddWithValue("@id", id);

                object si = DBNull.Value;
                var txtSi = item["ServidorImap"].Controls[0] as System.Web.UI.WebControls.TextBox;
                if (txtSi != null && !string.IsNullOrWhiteSpace(txtSi.Text)) si = txtSi.Text;
                cmd.Parameters.AddWithValue("@si", si);
                
                object pi = DBNull.Value;
                var txtPi = item["PuertoImap"].Controls[0] as RadNumericTextBox;
                if (txtPi != null && !string.IsNullOrWhiteSpace(txtPi.Text)) pi = int.Parse(txtPi.Text);
                cmd.Parameters.AddWithValue("@pi", pi);
                
                bool ssli = true;
                var chkSsli = item["UsaSslImap"].Controls[0] as System.Web.UI.WebControls.CheckBox;
                if (chkSsli != null) ssli = chkSsli.Checked;
                cmd.Parameters.AddWithValue("@ssli", ssli);
                var carpetaEnviados = item["CarpetaEnviados"].Controls[0] as System.Web.UI.WebControls.TextBox;
                cmd.Parameters.AddWithValue("@ce", carpetaEnviados == null || string.IsNullOrWhiteSpace(carpetaEnviados.Text) ? (object)DBNull.Value : carpetaEnviados.Text.Trim());
            });
        }

        protected void rgSmtp_DeleteCommand(object sender, GridCommandEventArgs e)
        {
            int id = (int)((GridDataItem)e.Item).GetDataKeyValue("Id");
            EjecutarComando("DELETE FROM GTCrmConfiguracionSmtp WHERE Id=@id", cmd => cmd.Parameters.AddWithValue("@id", id));
        }

        // --- WhatsApp ---
        protected void rgWa_NeedDataSource(object sender, GridNeedDataSourceEventArgs e)
        {
            rgWa.DataSource = Consultar("SELECT * FROM GTCrmConfiguracionWhatsApp");
        }

        protected void rgWa_InsertCommand(object sender, GridCommandEventArgs e)
        {
            var item = e.Item as GridEditableItem;
            EjecutarComando("INSERT INTO GTCrmConfiguracionWhatsApp (NombreCuenta, PhoneNumberId, AppId, AccessToken, Activo) VALUES (@n, @p, @app, @t, @a)", cmd => {
                cmd.Parameters.AddWithValue("@n", (item["NombreCuenta"].Controls[0] as System.Web.UI.WebControls.TextBox).Text);
                cmd.Parameters.AddWithValue("@p", (item["PhoneNumberId"].Controls[0] as System.Web.UI.WebControls.TextBox).Text);
                cmd.Parameters.AddWithValue("@app", (item["AppId"].Controls[0] as System.Web.UI.WebControls.TextBox).Text);
                cmd.Parameters.AddWithValue("@t", (item["AccessToken"].Controls[0] as System.Web.UI.WebControls.TextBox).Text);
                cmd.Parameters.AddWithValue("@a", (item["Activo"].Controls[0] as System.Web.UI.WebControls.CheckBox).Checked);
            });
        }

        protected void rgWa_UpdateCommand(object sender, GridCommandEventArgs e)
        {
            var item = e.Item as GridEditableItem;
            int id = (int)item.GetDataKeyValue("Id");
            EjecutarComando("UPDATE GTCrmConfiguracionWhatsApp SET NombreCuenta=@n, PhoneNumberId=@p, AppId=@app, AccessToken=@t, Activo=@a WHERE Id=@id", cmd => {
                cmd.Parameters.AddWithValue("@n", (item["NombreCuenta"].Controls[0] as System.Web.UI.WebControls.TextBox).Text);
                cmd.Parameters.AddWithValue("@p", (item["PhoneNumberId"].Controls[0] as System.Web.UI.WebControls.TextBox).Text);
                cmd.Parameters.AddWithValue("@app", (item["AppId"].Controls[0] as System.Web.UI.WebControls.TextBox).Text);
                cmd.Parameters.AddWithValue("@t", (item["AccessToken"].Controls[0] as System.Web.UI.WebControls.TextBox).Text);
                cmd.Parameters.AddWithValue("@a", (item["Activo"].Controls[0] as System.Web.UI.WebControls.CheckBox).Checked);
                cmd.Parameters.AddWithValue("@id", id);
            });
        }

        protected void rgWa_DeleteCommand(object sender, GridCommandEventArgs e)
        {
            int id = (int)((GridDataItem)e.Item).GetDataKeyValue("Id");
            EjecutarComando("DELETE FROM GTCrmConfiguracionWhatsApp WHERE Id=@id", cmd => cmd.Parameters.AddWithValue("@id", id));
        }

        // --- Usuarios ---
        protected void rgUsuarios_NeedDataSource(object sender, GridNeedDataSourceEventArgs e)
        {
            string sql = @"
                SELECT u.usu_secuencial, u.usu_nombre, 
                       c.IdConfiguracionSmtp, c.IdConfiguracionWhatsApp, c.FirmaCorreo
                FROM Usuario u
                LEFT JOIN GTCrmUsuarioConfiguracion c ON u.usu_secuencial = c.IdUsuario
                WHERE u.usu_estado = 'A'
            ";
            ((RadGrid)sender).DataSource = Consultar(sql);
        }

        protected void rgFirmas_UpdateCommand(object sender, GridCommandEventArgs e)
        {
            var item = (GridEditableItem)e.Item;
            int usuario = Convert.ToInt32(item.GetDataKeyValue("usu_secuencial"));
            var imagen = (FileUpload)item.FindControl("ImagenFirma");
            bool quitar = ((CheckBox)item.FindControl("QuitarFirma")).Checked;
            string firma = string.Empty;
            string archivoNuevo = null;
            bool guardada = false;
            try
            {
                if (imagen.HasFile && quitar)
                    throw new InvalidOperationException("Seleccione una imagen o marque Quitar pie, pero no ambas opciones.");
                if (!imagen.HasFile && !quitar)
                    throw new InvalidOperationException("Seleccione la imagen que desea cargar o marque Quitar pie.");
                if (imagen.HasFile)
                {
                    if (imagen.PostedFile.ContentLength > 2 * 1024 * 1024)
                        throw new InvalidOperationException("La imagen debe ser PNG o JPG y no superar 2 MB.");
                    byte[] contenido = imagen.FileBytes;
                    string extension = ValidarImagenFirma(contenido, imagen.FileName);
                    firma = "~/DocumentosCRM/Firmas/" + Guid.NewGuid().ToString("N") + extension;
                    archivoNuevo = Server.MapPath(firma);
                    Directory.CreateDirectory(Path.GetDirectoryName(archivoNuevo));
                    File.WriteAllBytes(archivoNuevo, contenido);
                }
                using (var conexion = new SqlConnection(connString))
                {
                    conexion.Open();
                    using (var transaccion = conexion.BeginTransaction())
                    using (var comando = new SqlCommand(@"
                        UPDATE GTCrmUsuarioConfiguracion WITH (UPDLOCK,SERIALIZABLE) SET FirmaCorreo=@firma WHERE IdUsuario=@usuario;
                        IF @@ROWCOUNT=0 INSERT GTCrmUsuarioConfiguracion (IdUsuario,FirmaCorreo) VALUES (@usuario,@firma);", conexion, transaccion))
                    {
                        comando.Parameters.Add("@usuario", SqlDbType.Int).Value = usuario;
                        comando.Parameters.Add("@firma", SqlDbType.NVarChar, -1).Value = firma.Length == 0 ? (object)DBNull.Value : firma;
                        comando.ExecuteNonQuery();
                        transaccion.Commit();
                        guardada = true;
                    }
                }
                MensajeFirma.Text = quitar ? "Pie de correo eliminado."
                    : "Imagen guardada. Se incluirá automáticamente en los próximos correos de este usuario.";
            }
            catch (InvalidOperationException ex)
            {
                e.Canceled = true;
                MensajeFirma.Text = Server.HtmlEncode(ex.Message);
            }
            catch (SqlException ex)
            {
                System.Diagnostics.Trace.TraceError("CrmConfiguracion firma: {0}", ex);
                e.Canceled = true;
                MensajeFirma.Text = "No se pudo guardar la firma. Intente nuevamente.";
            }
            catch (IOException ex)
            {
                System.Diagnostics.Trace.TraceError("CrmConfiguracion imagen: {0}", ex);
                e.Canceled = true;
                MensajeFirma.Text = "No se pudo guardar la imagen. Verifique el acceso a la carpeta DocumentosCRM/Firmas.";
            }
            catch (UnauthorizedAccessException ex)
            {
                System.Diagnostics.Trace.TraceError("CrmConfiguracion imagen: {0}", ex);
                e.Canceled = true;
                MensajeFirma.Text = "No se pudo guardar la imagen. Verifique el acceso a la carpeta DocumentosCRM/Firmas.";
            }
            finally
            {
                if (!guardada && archivoNuevo != null && File.Exists(archivoNuevo))
                {
                    try { File.Delete(archivoNuevo); }
                    catch (IOException ex) { System.Diagnostics.Trace.TraceError("CrmConfiguracion limpieza imagen: {0}", ex); }
                    catch (UnauthorizedAccessException ex) { System.Diagnostics.Trace.TraceError("CrmConfiguracion limpieza imagen: {0}", ex); }
                }
            }
        }

        internal static string ValidarImagenFirma(byte[] contenido, string nombre)
        {
            string extension = Path.GetExtension(nombre).ToLowerInvariant();
            if ((extension != ".png" && extension != ".jpg" && extension != ".jpeg")
                || contenido == null || contenido.Length == 0 || contenido.Length > 2 * 1024 * 1024)
                throw new InvalidOperationException("La imagen debe ser PNG o JPG y no superar 2 MB.");
            try
            {
                using (var stream = new MemoryStream(contenido))
                using (var imagen = System.Drawing.Image.FromStream(stream, false, true))
                {
                    bool png = imagen.RawFormat.Guid == System.Drawing.Imaging.ImageFormat.Png.Guid;
                    bool jpg = imagen.RawFormat.Guid == System.Drawing.Imaging.ImageFormat.Jpeg.Guid;
                    if ((extension == ".png" ? !png : !jpg) || (long)imagen.Width * imagen.Height > 20000000)
                        throw new InvalidOperationException("Seleccione una imagen PNG o JPG válida de hasta 20 millones de píxeles.");
                    return png ? ".png" : ".jpg";
                }
            }
            catch (ArgumentException)
            {
                throw new InvalidOperationException("El archivo seleccionado no es una imagen PNG o JPG válida.");
            }
            catch (OutOfMemoryException)
            {
                throw new InvalidOperationException("El archivo seleccionado no es una imagen PNG o JPG válida.");
            }
        }

        protected string ImagenFirmaUrl(object firma)
        {
            return CrmComunicaciones.RutaImagenFirma(firma);
        }

        protected string TextoFirma(object firma)
        {
            string texto = System.Text.RegularExpressions.Regex.Replace(Convert.ToString(firma), @"<br\s*/?>|</(?:p|div|li)>", "\n", System.Text.RegularExpressions.RegexOptions.IgnoreCase);
            texto = System.Web.HttpUtility.HtmlDecode(System.Text.RegularExpressions.Regex.Replace(texto, "<[^>]*>", string.Empty)).Trim();
            return Server.HtmlEncode(texto.Length == 0 ? "Sin firma configurada" : texto);
        }

        protected void rgUsuarios_UpdateCommand(object sender, GridCommandEventArgs e)
        {
            var item = e.Item as GridEditableItem;
            int idUsu = (int)item.GetDataKeyValue("usu_secuencial");
            string idSmtpStr = (item["IdConfiguracionSmtp"].Controls[0] as RadComboBox).SelectedValue;
            string idWaStr = (item["IdConfiguracionWhatsApp"].Controls[0] as RadComboBox).SelectedValue;
            
            object idSmtp = string.IsNullOrEmpty(idSmtpStr) ? (object)DBNull.Value : int.Parse(idSmtpStr);
            object idWa = string.IsNullOrEmpty(idWaStr) ? (object)DBNull.Value : int.Parse(idWaStr);

            EjecutarComando(@"
                IF EXISTS (SELECT 1 FROM GTCrmUsuarioConfiguracion WHERE IdUsuario=@usu)
                    UPDATE GTCrmUsuarioConfiguracion SET IdConfiguracionSmtp=@smtp, IdConfiguracionWhatsApp=@wa WHERE IdUsuario=@usu
                ELSE
                    INSERT INTO GTCrmUsuarioConfiguracion (IdUsuario, IdConfiguracionSmtp, IdConfiguracionWhatsApp) VALUES (@usu, @smtp, @wa)", 
            cmd => {
                cmd.Parameters.AddWithValue("@usu", idUsu);
                cmd.Parameters.AddWithValue("@smtp", idSmtp);
                cmd.Parameters.AddWithValue("@wa", idWa);
            });
        }
    }
}
