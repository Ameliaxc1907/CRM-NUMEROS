using System;
using System.IO;
using System.Web;
using System.Collections.Generic;
using Telerik.Web.UI.Widgets;
using Telerik.Web.UI;
using AspxMvc.Clases;
using System.Xml;
using System.Xml.Linq;
using System.Web.UI.WebControls;
using System.Linq;
using System.Web.UI;
using System.Data;
using System.Data.SqlClient;
using System.Globalization;

namespace AspxMvc.GestionTributaria
{
    public partial class CargaDocumentos : System.Web.UI.Page
    {
        private readonly CRespuestaAutorizacionSRI cRespuestaAutorizacion;
        //private readonly IWebHostEnvironment webHostEnvironment;
        string razonSocial, nombreComercial, ruc, claveAccesoXML, estab, ptoEmi, secuencial
            , nombre, razon, numDocumento, serie, telefono, correo, direccion, homologado, contabilizado, codDoc;


        decimal vTotal, subtotal, subtotal0, subtotal12, descuento, iva;
        int idCliente, codFac;
        DateTime fecFac;
        protected void Page_Load(object sender, EventArgs e)
        {

            if (Session["userName"] == null)
                Response.Redirect("~/PaginasUsuarios/IngresoSistema.aspx");
            if (!IsPostBack)
            {
                cargaClasificacionPrincipal();
                fechaDesde.SelectedDate = null;
                fechaHasta.SelectedDate = null;
                cargarFormasPago();

                //be sure to set content provider first before doing anything involving paths (e.g. set InitialPath)
                RadFileExplorer1.Configuration.ContentProviderTypeName = typeof(CustomColumnsContentProvider).AssemblyQualifiedName;
                RadFileExplorer1.InitialPath = Page.ResolveUrl("~/archivosXml/");
            }
            AddDateAndOwnerColumns();
        }     
        private void AddGridColumn(string name, string uniqueName, bool sortable)
        {
            //remove first if grid has a column with that name
            RemoveGridColumn(uniqueName);
            // Add a new column with the specified name
            GridTemplateColumn gridTemplateColumn1 = new GridTemplateColumn();
            gridTemplateColumn1.HeaderText = name;
            if (sortable)
                gridTemplateColumn1.SortExpression = uniqueName;
            gridTemplateColumn1.UniqueName = uniqueName;
            gridTemplateColumn1.DataField = uniqueName;

            RadFileExplorer1.Grid.Columns.Add(gridTemplateColumn1);
        }

        private void RemoveGridColumn(string uniqueName)
        {
            if (!Object.Equals(RadFileExplorer1.Grid.Columns.FindByUniqueNameSafe(uniqueName), null))
            {
                RadFileExplorer1.Grid.Columns.Remove(RadFileExplorer1.Grid.Columns.FindByUniqueNameSafe(uniqueName));
            }
        }

        private void AddDateAndOwnerColumns()
        {           
                AddGridColumn("Creation Date", "Date", true);                
        }

        protected void RadFileExplorer1_ExplorerPopulated(object sender, RadFileExplorerPopulatedEventArgs e)
        {
            //implement sorting for the custom Date column
            string sortingColumn = e.SortColumnName;
            if (sortingColumn == "Date")
            {
                DateComparer dc = new DateComparer();
                e.List.Sort(dc);
                if (e.SortDirection.IndexOf("DESC") != -1)
                {
                    //reverse order
                    e.List.Reverse();
                }
            }
        }
        public class DateComparer : IComparer<FileBrowserItem>
        {
            int IComparer<FileBrowserItem>.Compare(FileBrowserItem item1, FileBrowserItem item2)
            {
                //treat folders separate from files
                DateTime date1 = DateTime.Parse(item1.Attributes["Date"]);
                DateTime date2 = DateTime.Parse(item2.Attributes["Date"]);
                if (item1 is DirectoryItem)
                {
                    if (item2 is DirectoryItem)
                    {
                        return DateTime.Compare(date1, date2);
                    }
                    else
                    {
                        return -1;
                    }
                }
                else
                {
                    if (item2 is DirectoryItem)
                    {
                        return 1;
                    }
                    else
                    {
                        return DateTime.Compare(date1, date2);
                    }
                }
            }
        }

        public class CustomColumnsContentProvider : FileSystemContentProvider
        {
            public CustomColumnsContentProvider(HttpContext context, string[] searchPatterns, string[] viewPaths, string[] uploadPaths, string[] deletePaths, string selectedUrl, string selectedItemTag)
                : base(context, searchPatterns, viewPaths, uploadPaths, deletePaths, selectedUrl, selectedItemTag)
            {
                // Declaring a constructor is required when creating a custom content provider class
            }

            public override DirectoryItem ResolveDirectory(string path)
            {
                // Update all file items with the additional information (date, owner)
                DirectoryItem oldItem = base.ResolveDirectory(path);

                foreach (FileItem fileItem in oldItem.Files)
                {
                    // Get the information from the physical file
                    FileInfo fInfo = new FileInfo(Context.Server.MapPath(VirtualPathUtility.AppendTrailingSlash(oldItem.Path) + fileItem.Name));

                    // Add the information to the attributes collection of the item. It will be automatically picked up by the FileExplorer
                    // If the name attribute matches the unique name of a grid column

                    fileItem.Attributes.Add("Date", fInfo.CreationTime.ToString());

                    // Type targetType = typeof(System.Security.Principal.NTAccount);
                    // string value = fInfo.GetAccessControl().GetOwner(targetType).Value.Replace("\\", "\\\\");
                    string ownerName = "Telerik";
                    fileItem.Attributes.Add("Owner", ownerName);
                }

                return oldItem;
            }

            //public override DirectoryItem ResolveRootDirectoryAsTree(string path)
            //{
            //    // Update all directory items with the additional information (date, owner)
            //    DirectoryItem oldItem = base.ResolveRootDirectoryAsTree(path);

            //    foreach (DirectoryItem dirItem in oldItem.Directories)
            //    {
            //        // Get the information from the physical directory
            //        DirectoryInfo dInfo = new DirectoryInfo(Context.Server.MapPath(VirtualPathUtility.AppendTrailingSlash(dirItem.Path)));

            //        // Add the information to the attributes collection of the item. It will be automatically picked up by the FileExplorer
            //        // If the name attribute matches the unique name of a grid column

            //        dirItem.Attributes.Add("Date", dInfo.LastWriteTime.ToString());

            //        //Type targetType = typeof(System.Security.Principal.NTAccount);
            //        //string value = dInfo.GetAccessControl().GetOwner(targetType).Value.Replace("\\", "\\\\");
            //        string ownerName = "Telerik";
            //        dirItem.Attributes.Add("Owner", ownerName);
            //    }
            //    return oldItem;
            //}
        }

        protected void gvDetalle_SelectedIndexChanging(object sender, GridViewSelectEventArgs e)
        {
            string scriptext = "";
            int id = int.Parse(gvDetalle.Rows[e.NewSelectedIndex].Cells[3].Text);
            int codProducto = int.Parse(gvDetalle.Rows[e.NewSelectedIndex].Cells[5].Text);
            sqlMetodos sql = new sqlMetodos();
            int index = Convert.ToInt32(e.NewSelectedIndex);
            string cuenta = ((RadAutoCompleteBox)gvDetalle.Rows[index].FindControl("txtCuentaDebe")).Entries[0].Value;

            sql.EjecutarComando("update COMPRASDETALLEFAC set cuentaContable = '" + cuenta + "' where codProducto = " + codProducto + " and cuentaContable = ''", null);
            scriptext = "function f(){$find(\"" + RadWindow1.ClientID + "\").show(); Sys.Application.remove_load(f);}Sys.Application.add_load(f);";
            ScriptManager.RegisterStartupScript(Page, Page.GetType(), "key", scriptext, true);
        }

        protected void btnActualizar_Click1(object sender, EventArgs e)
        {
            for (int i = 0; i < gvDetalle.Rows.Count; i++)
            {
                string scriptext = "";
                int id = int.Parse(gvDetalle.Rows[i].Cells[3].Text);
                int codProducto = int.Parse(gvDetalle.Rows[i].Cells[5].Text);
                sqlMetodos sql = new sqlMetodos();
                try
                {
                    string cuenta = ((RadAutoCompleteBox)gvDetalle.Rows[i].FindControl("txtCuentaDebe")).Entries[0].Value;
                    if (cuenta.Trim() != "")
                    {
                        sql.EjecutarComando("update COMPRASDETALLEFAC set cuentaContable = '" + cuenta + "' where codProducto = " + codProducto + " and (cuentaContable = '' or cuentaContable is null)", null);
                        scriptext = "function f(){$find(\"" + RadWindow1.ClientID + "\").show(); Sys.Application.remove_load(f);}Sys.Application.add_load(f);";
                        ScriptManager.RegisterStartupScript(Page, Page.GetType(), "key", scriptext, true);
                    }
                }
                catch
                {

                }

            }
            VerificarHomologarConta();

        }

        Clases.valida v = new valida();

        protected void btnEjecutar_Click(object sender, EventArgs e)
        {
            DirectoryInfo di = new DirectoryInfo(Server.MapPath(@"\archivosXml\"));
            Console.WriteLine("No search pattern returns:");
            foreach (var fi in di.GetFiles())
            {

                //leer archivo y hacerlo datatab
                cargaProv(fi.FullName);
               
            }
        }
        public void cargaProv(string path)
        {
            string scriptext;
            var sql = new sqlMetodos();
            var listaDetalle = new List<DetalleFacturaCompraObj>();
            var listaProd = new List<DetalleFacturaCompraObj>();
            var doc = new XmlDocument();
            string fullName = path;
            try
            {
                doc.Load(fullName);
            }
            catch
            {

            }

            try
            {

                listaDetalle = cargarObjeto(doc, fullName);

                string idFactura = txtNumDocumento.Text;
                string serie = txtSerie.Text;
                string ruc = txtTIdentificacion.Text;

                using (var db = new Datos.DB_9AE444_facturacionAvEntities())
                {

                    var query = from c in db.COMPRASFACTURA
                                join
                                p in db.PROVEEDORES on c.codClientes equals p.idProveedor
                                where c.numFactura == idFactura & c.serie == serie & p.ruc == ruc
                                select c;

                    if (query.Count() > 0)
                    {

                        //scriptext = "alert('Factura ya se encuentra registrada');";
                        //ScriptManager.RegisterClientScriptBlock(Page, typeof(Page), "mensaje", scriptext, true);
                        return;

                    }

                }

                using (var db = new Datos.DB_9AE444_facturacionAvEntities())
                {

                    var query = from p in db.PROVEEDORES
                                where p.ruc == ruc
                                select p;
                    lblIdCliente.Text = "";
                    if (query.Count() == 0)
                    {
                        Clases.CConsultaSri r = new Clases.CConsultaSri();
                        Clases.DatosPersonaSri d = new DatosPersonaSri();
                        
                        //scriptext = "alert('Proveedor no registrado');";
                        //ScriptManager.RegisterClientScriptBlock(Page, typeof(Page), "mensaje", scriptext, true);
                        d = r.GetRucSri(ruc);
                        lblIdCliente.Text = sql.grabarProveedor(d.numeroRuc, d.razonSocial, (string)d.nombreComercial, d.estadoPersonaNatural, (string)d.estadoSociedad, d.claseContribuyente
                            , d.obligado, d.actividadContribuyente, d.Persona_MiPyme.clasificacionMiPyme, d.personaEstablecimientos[0].direccionCompleta);


                    }
                    else
                    {
                        foreach (var a in query)
                        {
                            lblIdCliente.Text = a.idProveedor.ToString();
                        }
                    }

                }

          
            }

            catch (Exception ex)
            {
                string err = ex.Message;
            }
            return;
        }
        public List<DetalleFacturaCompraObj> cargarObjeto(XmlDocument d, string nombreArchivo)
        {

            var myCI = new CultureInfo("en-US", false);
            DataSet dsdatos;
            sqlMetodos sql = new sqlMetodos();
            string consulta = "";
            var listaDetalle = new List<DetalleFacturaCompraObj>();
            try
            {
                var xdoc = new XmlDocument();
                XmlNodeList xmlRootNode = d.GetElementsByTagName("comprobante");
                string Sxml = xmlRootNode.Item(0).InnerText;
                xdoc.LoadXml(Sxml);
                XmlNodeList NodeAut = d.GetElementsByTagName("numeroAutorizacion");
                txtAutorizacion.Text = NodeAut[0].InnerXml;
                XmlNode rucNode = xdoc.SelectSingleNode("//ruc");
                txtTIdentificacion.Text = rucNode.InnerText;
                string txtRuc = rucNode.InnerText;
                XmlNode razonSocial = xdoc.SelectSingleNode("//razonSocial");
                txtNombre.Text = razonSocial.InnerXml;
                string txtRazon = razonSocial.InnerXml;
                string txtNomComercial;
                try
                {
                    XmlNode nombreComercial = xdoc.SelectSingleNode("//nombreComercial");
                     txtNomComercial = nombreComercial.InnerText;
                }
                catch 
                {
                     txtNomComercial = "-";
                }
                
                XmlNode fechaEmision = xdoc.SelectSingleNode("//fechaEmision");
                string codDocumento = "";
                try
                {
                    XmlNode codDoc = xdoc.SelectSingleNode("//codDoc");
                    codDocumento = codDoc.InnerXml;
                }
                catch
                {

                }
                try
                {
                    //txtFechaFactura.SelectedDate = Convert.ToDateTime(Convert.ToDateTime(fechaEmision.InnerXml).ToString("dd/MM/yyyy"));
                    var fechaArr = fechaEmision.InnerText.Split('/');
                    var fechaEmision1 = new DateTime(v.validaNumInt(fechaArr[2]), v.validaNumInt(fechaArr[1]), v.validaNumInt(fechaArr[0]));
                    txtFechaFactura.SelectedDate = Convert.ToDateTime(fechaEmision1);
                }
                catch
                {

                }

                XmlNode establecimiento = xdoc.SelectSingleNode("//estab");
                XmlNode puntoEmision = xdoc.SelectSingleNode("//ptoEmi");
                txtSerie.Text = establecimiento.InnerXml + puntoEmision.InnerXml;
                XmlNode dirMatriz = xdoc.SelectSingleNode("//dirMatriz");
                txtDireccion.Text = dirMatriz.InnerXml;
                string txtDir = dirMatriz.InnerText;
                XmlNode nodeSec = xdoc.SelectSingleNode("//secuencial");
                txtNumDocumento.Text = nodeSec.InnerText;
                XmlNode totalSinImpuestos = xdoc.SelectSingleNode("//totalSinImpuestos");
                txtSTSImpuesto.Text = totalSinImpuestos.InnerText;
                XmlNode totalDescuento = xdoc.SelectSingleNode("//totalDescuento");
                txtTDescuento.Text = totalDescuento.InnerText;
                XmlNode iva = xdoc.SelectSingleNode("//valor");
                txtTIVA.Text = iva.InnerText;
                XmlNode importeTotal = xdoc.SelectSingleNode("//importeTotal");
                txtVTotal.Text = importeTotal.InnerText;
                XmlNode nodeInfoDetalles = xdoc.SelectSingleNode("//detalles");
                decimal sumaIVA = 0m;

                XmlNode nodeImpuestos = xdoc.SelectSingleNode("//totalConImpuestos");

                foreach (XmlNode n in nodeImpuestos.ChildNodes)
                {

                    if (n["codigoPorcentaje"].InnerText.ToString() == "2" || n["codigoPorcentaje"].InnerText.ToString() == "4" || n["codigoPorcentaje"].InnerText.ToString() == "5" || n["codigoPorcentaje"].InnerText.ToString() == "8")
                    {

                        sumaIVA = v.validaNum(n["valor"].InnerText.ToString());
                        txtST12.Text = n["baseImponible"].InnerText.ToString();

                    }

                    if (n["codigoPorcentaje"].InnerText.ToString() == "0")
                    {

                        txtST0.Text = n["baseImponible"].InnerText.ToString();

                    }

                }


                foreach (XmlNode n in nodeInfoDetalles.ChildNodes)
                {
                    var det = new DetalleFacturaCompraObj();
                    det.Codigoprincipal = n["codigoPrincipal"].InnerText;
                    det.Descripcion = n["descripcion"].InnerText;
                    det.Cantidad = n["cantidad"].InnerText;
                    det.PrecioUnitario = n["precioUnitario"].InnerText;
                    det.Descuento = n["descuento"].InnerText;
                    det.PrecioTotalSinImpuesto = n["precioTotalSinImpuesto"].InnerText;
                    det.BaseImponible = n["impuestos"]["impuesto"]["baseImponible"].InnerText;
                    det.Valor = n["impuestos"]["impuesto"]["valor"].InnerText;
                    det.Tarifa = n["impuestos"]["impuesto"]["tarifa"].InnerText;
                    listaDetalle.Add(det);
                }

                txtTIVA.Text = sumaIVA.ToString();
                DataTable dt;
                //string scriptext;
                consulta = "Select ruc from proveedores WHERE RUC = '" + txtTIdentificacion.Text + "' and estado = 'S'";
                dsdatos = sql.EjecutarConsulta(consulta, null);
                dt = dsdatos.Tables[0];
                if (dt.Rows.Count == 0)
                {
                   //         string script = "function f(){$find(\"" + rdwProv.ClientID + "\").show(); Sys.Application.remove_load(f);}Sys.Application.add_load(f);";
                   // ScriptManager.RegisterStartupScript(Page, Page.GetType(), "key", script, true);
                   
                }
            }

            catch (Exception ex)
            {
                var e = ex;
            }
            return listaDetalle;
        }
        protected void btnActualizarPC_Click(object sender, EventArgs e)
        {
            sqlMetodos sql = new sqlMetodos();
            for (int i = 0; i < GridView1.Rows.Count; i++)
            {
                int id = v.validaNumInt(((Label)GridView1.Rows[i].FindControl("lblIdGrd")).Text);
                RadAutoCompleteBox Prod = (RadAutoCompleteBox)GridView1.Rows[i].FindControl("txtProdGrd");
                RadAutoCompleteBox cuen = (RadAutoCompleteBox)GridView1.Rows[i].FindControl("txtCuentaGrd");
                if (Prod.Entries.Count > 0)
                {
                    sql.EjecutarComando("update COMPRASDETALLEFAC set codProducto = " + Prod.Entries[0].Value + " where codLinea = " + id + "", null);
                }

                if (cuen.Entries.Count > 0)
                {
                    sql.EjecutarComando("update COMPRASDETALLEFAC set cuentaContable = " + cuen.Entries[0].Value + " where codLinea = " + id + "", null);
                }
            }
        }

    
        public void cargarFormasPago()
        {
            using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                ddlTipoPagoDoc.DataTextField = "descripcion";
                ddlTipoPagoDoc.DataValueField = "codigo";
                ddlTipoPagoDoc.DataSource = db.FORMASDEPAGO.Where(a => a.tipoVenta == true && a.estado == true).ToList();
                ddlTipoPagoDoc.DataBind();
                ddlTipoPagoDoc.Items.Insert(0, "Seleccione forma de pago");

                ddlTipoPago.DataTextField = "descripcion";
                ddlTipoPago.DataValueField = "codigo";
                ddlTipoPago.DataSource = db.FORMASDEPAGO.Where(a => a.tipoVenta == true && a.estado == true).ToList();
                ddlTipoPago.DataBind();
                ddlTipoPago.Items.Insert(0, "Seleccione forma de pago");
            }
        }
        protected Button btnBuscarDocumentos;

        protected override void OnPreRender(EventArgs e)
        {
            fechaDesde.DateInput.Attributes["data-filtro-boton"] = btnBuscarDocumentos.ClientID;
            fechaHasta.DateInput.Attributes["data-filtro-boton"] = btnBuscarDocumentos.ClientID;
            txtClave.Attributes["data-filtro-boton"] = btnBuscarDocumentos.ClientID;
            base.OnPreRender(e);
        }

        protected void btnBuscarDocumentos_Click(object sender, EventArgs e)
        {
            string consulta = @"SELECT 'Factura' AS COMPROBANTE,serie+'-'+numFactura AS SERIE_COMPROBANTE,
                (SELECT ruc FROM proveedores WHERE idProveedor=codClientes) AS RUC_EMISOR,
                (SELECT NOMBRE FROM proveedores WHERE idProveedor=codClientes) AS RAZON_SOCIAL_EMISOR,
                fchAutorizacion AS FECHA_EMISION,[numAutorización] AS NUMERO_AUTORIZACION,codFactura
                FROM comprasFactura WHERE codFactura>0 AND estado='E'
                    AND (@desde IS NULL OR fchAutorizacion>=@desde)
                    AND (@hasta IS NULL OR fchAutorizacion<DATEADD(day,1,@hasta))
                    AND (@clave='' OR [numAutorización] LIKE '%'+@clave+'%') ORDER BY codFactura DESC";
            using (var conexion = new SqlConnection(System.Configuration.ConfigurationManager.ConnectionStrings["DB_9AE444_facturacionAvConnectionString"].ConnectionString))
            using (var comando = new SqlCommand(consulta, conexion))
            {
                comando.Parameters.Add("@desde", SqlDbType.Date).Value = (object)fechaDesde.SelectedDate ?? DBNull.Value;
                comando.Parameters.Add("@hasta", SqlDbType.Date).Value = (object)fechaHasta.SelectedDate ?? DBNull.Value;
                comando.Parameters.Add("@clave", SqlDbType.VarChar, 49).Value = txtClave.Text.Trim();
                var tabla = new DataTable();
                new SqlDataAdapter(comando).Fill(tabla);
                rdgDocumentos.DataSource = tabla;
                rdgDocumentos.DataBind();
                VerificarHomologarConta();
            }
        }
        protected void btnConsultar_Click(object sender, EventArgs e)
        {
            lblErrores.Text = "";
            rdgDocumentos.DataSource = new string[] { };
            rdgDocumentos.DataBind();
            //String line;
            //string[] partes = null;
            DataTable dt;
            string path = "";
            if (txtClave.Text.Trim() != "")
            {
                using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
                {
                    claveAccesoXML = txtClave.Text;
                    try
                    {
                        fechaDesde.SelectedDate = null;
                        fechaHasta.SelectedDate = null;
                        int cont = db.COMPRASFACTURA.Where(a => a.numAutorización == claveAccesoXML).Count();
                        if (cont > 0)
                        {
                            string cond = "";
                            string consulta = "";
                            cond = " and numAutorización = '" + txtClave.Text + "'";
                            sqlMetodos sql = new sqlMetodos();
                            consulta = "select 'Factura' as COMPROBANTE,serie + '-' + numFactura as SERIE_COMPROBANTE, (select ruc from proveedores where idProveedor = codClientes) as RUC_EMISOR";
                            consulta += ",(select NOMBRE from proveedores where idProveedor = codClientes) as RAZON_SOCIAL_EMISOR,fchAutorizacion as FECHA_EMISION,numAutorización as NUMERO_AUTORIZACION";
                            consulta += ",codFactura from comprasFactura where codFactura > 0 and estado = 'E' " + cond + "";
                            dt = sql.EjecutarConsulta(consulta, null).Tables[0];
                            rdgDocumentos.DataSource = dt;
                            rdgDocumentos.DataBind();
                            VerificarHomologarConta();
                            return;
                        }
                        else
                        {
                            if (txtClave.Text.Length == 49)
                                grabaCompra(claveAccesoXML, "");
                        }

                    }
                    catch
                    {

                    }
                }
            }

            if (FileUpload1.HasFile == false)
            {
                string cond = "";
                string consulta = "";
                if (fechaDesde.SelectedDate != null)
                    cond = " and fchAutorizacion >= '" + Convert.ToDateTime(fechaDesde.SelectedDate).ToString("yyyyMMdd 00:00:00") + "'";
                if (fechaHasta.SelectedDate != null)
                    cond += " and fchAutorizacion <= '" + Convert.ToDateTime(fechaHasta.SelectedDate).ToString("yyyyMMdd 23:59:59") + "'";
                if (txtClave.Text != "")
                    cond += " and numAutorización = '" + txtClave.Text.Trim() + "'";
                sqlMetodos sql = new sqlMetodos();
                consulta = "select 'Factura' as COMPROBANTE,serie + '-' + numFactura as SERIE_COMPROBANTE, (select ruc from proveedores where idProveedor = codClientes) as RUC_EMISOR";
                consulta += ",(select NOMBRE from proveedores where idProveedor = codClientes) as RAZON_SOCIAL_EMISOR,fchAutorizacion as FECHA_EMISION,numAutorización as NUMERO_AUTORIZACION";
                consulta += ",codFactura from comprasFactura where codFactura > 0 and estado = 'E' " + cond + "";
                dt = sql.EjecutarConsulta(consulta, null).Tables[0];
                rdgDocumentos.DataSource = dt;
                rdgDocumentos.DataBind();
                VerificarHomologarConta();
                return;
            }
            if (ddlTipoPago.SelectedIndex == 0)
            {
                ScriptManager.RegisterClientScriptBlock(Page, GetType(), "msgbox", "alert('Seleccione un tipo de pago.');", true);
                return;
            }
            try
            {
                if (FileUpload1.HasFile)
                {
                    var listaProd = new List<DetalleFacturaCompraObjMasivo>();
                    string nombreArchivo = FileUpload1.FileName;
                    path = Server.MapPath(@"ArchivosTxtSri\" + nombreArchivo + DateTime.Now.ToString("yyyyMMddHHmmss"));
                    FileUpload1.SaveAs(path);
                    //leer archivo y hacerlo datatab
                    dt = ConvertToDataTable(path);
                    rdgDocumentos.DataSource = dt;
                    rdgDocumentos.DataBind();
                }
            }

            catch (Exception ex)
            {

                var e1 = ex;

            }
            try
            {

            }
            catch (Exception ex)
            {
                Console.WriteLine("Exception: " + ex.Message);
            }
            finally
            {
                Console.WriteLine("Executing finally block.");
            }
            VerificarHomologarConta();
            if (lblErrores.Text != "")
                Panel3.Visible = true;
            else
                Panel3.Visible = false;
        }
        public DataTable ConvertToDataTable(string filePath)
        {
            DataTable tbl = new DataTable();
            sqlMetodos sql = new sqlMetodos();
            int cont = 0;
            Clases.CConsultaSri r = new Clases.CConsultaSri();
            Clases.DatosPersonaSri d = new DatosPersonaSri();

            string[] lines = System.IO.File.ReadAllLines(filePath);
            foreach (string line in lines)
            {
                var cols = line.Split('\t');

                DataRow dr = tbl.NewRow();
                for (int cIndex = 0; cIndex < cols.Length; cIndex++)
                {
                    tbl.Columns.Add(new DataColumn(cols[cIndex]));
                }
                break;
            }

            foreach (string line in lines)
            {
                if (cont == 0)
                {
                    cont += 1;
                    continue;
                }
                var cols = line.Split('\t');
                if (cols.Length == 1)
                    continue;
                DataRow dr = tbl.NewRow();
                for (int cIndex = 0; cIndex < cols.Length; cIndex++)
                {
                    try
                    {

                        if (cols[cIndex].Trim() == "")
                        {
                            dr[cIndex] = cols[cIndex + 1];
                            continue;
                        }
                        else
                        {
                            dr[cIndex] = cols[cIndex];
                        }

                        using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
                        {
                            Datos.PROVEEDORES p = new Datos.PROVEEDORES();
                            try
                            {
                                string ruc = cols[2];
                                p = db.PROVEEDORES.Single(a => a.ruc == ruc);

                            }
                            catch
                            {
                                if (cIndex == 2)
                                {
                                    d = r.GetRucSri(cols[2]);
                                    idCliente = v.validaNumInt(sql.grabarProveedor(d.numeroRuc, d.razonSocial, (string)d.nombreComercial, d.estadoPersonaNatural, (string)d.estadoSociedad, d.claseContribuyente
                                        , d.obligado, d.actividadContribuyente, d.Persona_MiPyme.clasificacionMiPyme, d.personaEstablecimientos[0].direccionCompleta));
                                }
                            }
                        }
                        using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
                        {
                            claveAccesoXML = cols[9];
                            try
                            {
                                int conta = db.COMPRASFACTURA.Where(a => a.numAutorización == claveAccesoXML).Count();
                                if (conta == 0)
                                    grabaCompra(claveAccesoXML, cols[1]);
                            }
                            catch
                            {

                            }


                        }


                    }
                    catch
                    {

                    }

                }

                tbl.Rows.Add(dr);

            }

            return tbl;
        }

        protected void grabaCompra(string clave, string idDoc)
        {
            try
            {
                CRespuestaAutorizacionSRI archivo = new CRespuestaAutorizacionSRI();
                CRespuestaAutorizacion resultado = new CRespuestaAutorizacion();
                resultado = archivo.AutorizacionComprobanteoffline(clave);
                XmlDocument xmlDoc = new XmlDocument();
                xmlDoc.LoadXml(resultado.Comprobantes[0].Comprobante);
                cargaProvClave(xmlDoc);
            }
            catch
            {
                lblErrores.Text += "Error al intentar obtener información del SRI, documento Nº " + idDoc + " <br>";
            }
        }
        public void cargaProvClave(XmlDocument xml)
        {
            var sql = new sqlMetodos();
            var listaDetalle = new List<DetalleFacturaCompraObjMasivo>();
            var listaProd = new List<DetalleFacturaCompraObjMasivo>();
            var doc = new XmlDocument();

            try
            {
                listaDetalle = cargarObjetoClave(xml, "");
            }
            catch (Exception ex)
            {
                string err = ex.Message;
            }
            return;
        }
        public List<DetalleFacturaCompraObjMasivo> cargarObjetoClave(XmlDocument d, string nombreArchivo)
        {
            vTotal = 0;
            subtotal = 0;
            subtotal0 = 0;
            subtotal12 = 0;
            descuento = 0;
            iva = 0;
            razonSocial = "";
            nombreComercial = "";
            ruc = "";
            claveAccesoXML = "";
            estab = "";
            ptoEmi = "";
            secuencial = "";
            nombre = "";
            razon = "";
            numDocumento = "";
            serie = "";
            telefono = "";
            correo = "";
            direccion = "";
            homologado = "";
            contabilizado = "";
            codDoc = "";

            sqlMetodos sql = new sqlMetodos();
            XDocument FacturaXML = ConvertXmlDocXdoc.ToXDocument(d);


            razonSocial = (from item in FacturaXML.Descendants("razonSocial")
                           select item.Value).FirstOrDefault();
            nombreComercial = (from item in FacturaXML.Descendants("nombreComercial")
                               select item.Value).FirstOrDefault();
            nombre = nombreComercial;
            razon = razonSocial;

            ruc = (from item in FacturaXML.Descendants("ruc")
                   select item.Value).FirstOrDefault();
            using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
                estab = (from item in FacturaXML.Descendants("estab")
                         select item.Value).FirstOrDefault();
            codDoc = (from item in FacturaXML.Descendants("codDoc")
                      select item.Value).FirstOrDefault();
            ptoEmi = (from item in FacturaXML.Descendants("ptoEmi")
                      select item.Value).FirstOrDefault();
            serie = estab + ptoEmi;
            claveAccesoXML = (from item in FacturaXML.Descendants("claveAcceso")
                              select item.Value).FirstOrDefault();
            secuencial = (from item in FacturaXML.Descendants("secuencial")
                          select item.Value).FirstOrDefault();
            numDocumento = secuencial;


            using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                string identificacionComprador = (from item in FacturaXML.Descendants("identificacionComprador")
                                                  select item.Value).FirstOrDefault();
                DataTable dtRuc = sql.EjecutarConsulta("select ruc from emisor where ruc = '" + identificacionComprador + "'", null).Tables[0];
                if (dtRuc.Rows.Count == 0)
                {
                    lblErrores.Text += "Factura Nº " + secuencial + " del proveedor " + nombre + "  no pertenece al ruc asignado en el sistema, por lo tanto no se registró.<br>";
                    return null;
                }

            }


            string fechaEmision, totalSinImpuestos, totalDescuento, propina, importeTotal, moneda, formaPago, total;
            try
            {
                fechaEmision = (from item in FacturaXML.Descendants("fechaEmision")
                                select item.Value).FirstOrDefault();
                var fechaArr = fechaEmision.Split('/');
                var fechaEmision1 = new DateTime(v.validaNumInt(fechaArr[2]), v.validaNumInt(fechaArr[1]), v.validaNumInt(fechaArr[0]));
                fecFac = Convert.ToDateTime(fechaEmision1);
            }
            catch
            {

            }

            totalSinImpuestos = (from item in FacturaXML.Descendants("totalSinImpuestos")
                                 select item.Value).FirstOrDefault();
            subtotal = v.validaNum(totalSinImpuestos);
            totalDescuento = (from item in FacturaXML.Descendants("totalDescuento")
                              select item.Value).FirstOrDefault();
            descuento = v.validaNum(totalDescuento);

            string codigoPorcentajexml, baseImponiblexml, valorxml;

            decimal sumaIVA = 0m, ValorTotal = 0m;

            foreach (XElement xmltotalImpuesto in FacturaXML.Descendants("totalImpuesto"))
            {
                codigoPorcentajexml = xmltotalImpuesto.Element("codigoPorcentaje").Value;
                baseImponiblexml = xmltotalImpuesto.Element("baseImponible").Value;
                valorxml = xmltotalImpuesto.Element("valor").Value;
                if (codigoPorcentajexml == "2")
                {
                    sumaIVA = v.validaNum(valorxml);
                    subtotal12 = v.validaNum(baseImponiblexml);
                }
                if (codigoPorcentajexml == "0")
                {
                    subtotal0 = v.validaNum(baseImponiblexml);
                }
            }
            iva = sumaIVA;
            propina = (from item in FacturaXML.Descendants("propina")
                       select item.Value).FirstOrDefault();
            importeTotal = (from item in FacturaXML.Descendants("importeTotal")
                            select item.Value).FirstOrDefault();
            ValorTotal = v.validaNum(importeTotal);
            moneda = (from item in FacturaXML.Descendants("moneda")
                      select item.Value).FirstOrDefault();
            formaPago = (from item in FacturaXML.Descendants("formaPago")
                         select item.Value).FirstOrDefault();
            total = (from item in FacturaXML.Descendants("total")
                     select item.Value).FirstOrDefault();
            vTotal = v.validaNum(total);
            var listaDetalle = new List<DetalleFacturaCompraObjMasivo>();
            XmlNode nodeInfoDetalles = d.SelectSingleNode("//detalles");
            string consulta = "";
            DataTable dt;
            foreach (XmlNode n in nodeInfoDetalles.ChildNodes)
            {

                var det = new DetalleFacturaCompraObjMasivo();
                det.Codigoprincipal = n["codigoPrincipal"].InnerText;
                try
                {
                    consulta = "select codigoSime from productoHomologado where codigo = '" + n["codigoPrincipal"].InnerText + "' and ruc = '" + ruc + "'";
                    dt = sql.EjecutarConsulta(consulta, null).Tables[0];
                    if (dt.Rows.Count > 0)
                    {
                        det.CodProd = dt.Rows[0][0].ToString();
                        try
                        {
                            using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
                            {
                                int idProd = 0;
                                idProd = int.Parse(det.CodProd);
                                int max = db.COMPRASDETALLEFAC.Where(a => a.codProducto == idProd).Max(a => a.codLinea);
                                string cuenta = db.COMPRASDETALLEFAC.Single(a => a.codLinea == max).cuentaContable;
                                det.Cuenta = cuenta;
                            }
                        }
                        catch
                        {

                        }
                    }
                    else
                    {
                        det.CodProd = "0";
                    }
                }
                catch
                {
                    det.CodProd = "0";
                }

                det.Descripcion = n["descripcion"].InnerText;
                det.Cantidad = n["cantidad"].InnerText;
                det.PrecioUnitario = n["precioUnitario"].InnerText;
                det.Descuento = n["descuento"].InnerText;
                det.PrecioTotalSinImpuesto = n["precioTotalSinImpuesto"].InnerText;
                det.BaseImponible = n["impuestos"]["impuesto"]["baseImponible"].InnerText;
                det.Valor = n["impuestos"]["impuesto"]["valor"].InnerText;
                det.Tarifa = n["impuestos"]["impuesto"]["tarifa"].InnerText;
                det.Codigo = n["impuestos"]["impuesto"]["codigo"].InnerText;
                det.CodigoPorcentaje = n["impuestos"]["impuesto"]["codigoPorcentaje"].InnerText;
                listaDetalle.Add(det);
            }

            using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                Datos.COMPRASFACTURA f = new Datos.COMPRASFACTURA();
                idCliente = db.PROVEEDORES.Single(a => a.ruc == ruc).idProveedor;
                f.codClientes = idCliente;
                f.numAutorización = claveAccesoXML;
                f.tiempoCredito = v.validaNumInt("30");
                //try
                //{
                //    f.fechaVence = txtFechaVencimiento.SelectedDate;
                //}
                //catch
                //{

                f.fechaVence = diasPlazo(fecFac);
                //}
                //try
                //{
                //    f.fechaCaducidad = txtFechaCaducidad.SelectedDate;
                //}
                //catch
                //{
                f.fechaCaducidad = fecFac;
                //}

                f.numFactura = numDocumento;

                try
                {
                    f.descuentos = descuento;
                }
                catch
                {

                    f.descuentos = 0;
                }

                f.subtotal = subtotal;
                f.subtotal0 = subtotal0;
                f.subtotal12 = subtotal12;
                f.valorTotal = ValorTotal;
                f.iva = iva;
                //try
                //{
                //    f.fechaRegistro = txtFechaIngreso.SelectedDate;
                //}
                //catch (Exception)
                //{

                f.fechaRegistro = null;
                //}

                try
                {
                    f.fchAutorizacion = fecFac;
                }
                catch
                {
                    f.fchAutorizacion = null;


                }
                int idUser = (int)Session["userId"];
                int idSucursal = (int)Session["idSucursal"];
                int idEmpresa = (int)Session["idEmpresa"];
                f.usuario = idUser;
                f.idSucursal = idSucursal;
                f.serie = serie;
                f.tipoPago = formaPago;
                f.estadoPago = "PENDIENTE";
                Clases.sqlMetodos am = new Clases.sqlMetodos();
                f.estado = "E";
                f.tipoDocumento = codDoc;
                f.txtNumCuotas = 1;
                if (iva > 0)
                {
                    f.tieneSustentoTributario = true;
                }
                else
                {
                    f.tieneSustentoTributario = false;
                }
                f.idEmpresa = idEmpresa;
                f.mensaje = "Carga Masiva";
                f.fechaRegistro = txtFechaIngreso.SelectedDate;
                try
                {
                    f.cuentaContable = "";
                }
                catch
                {

                }
                db.COMPRASFACTURA.Add(f);
                db.SaveChanges();
                codFac = f.codFactura;

                foreach (DetalleFacturaCompraObjMasivo a in listaDetalle)
                {
                    Datos.COMPRASDETALLEFAC c = new Datos.COMPRASDETALLEFAC();
                    c.codFactura = codFac;
                    c.cantProducto = v.validaNum(a.Cantidad);
                    c.codPrincipal = a.Codigoprincipal.Trim();
                    c.codAuxiliar = "0";
                    c.codProducto = v.validaNumInt(a.CodProd);
                    c.descripProducto = a.Descripcion;
                    try
                    {
                        c.descuento = Convert.ToDecimal(a.Descuento);
                    }
                    catch (Exception)
                    {
                        c.descuento = 0;
                    }

                    c.precioProducto = v.validaNum(a.PrecioUnitario);
                    c.valorTProducto = v.validaNum(a.PrecioTotalSinImpuesto);
                    c.codImp = v.validaNumInt(a.Codigo.Split('.')[0]);
                    c.porImp = v.validaNumInt(a.CodigoPorcentaje.Split('.')[0]);
                    c.tarifa = v.validaNumInt(a.Tarifa.Split('.')[0]);
                    c.costo = v.validaNum(a.PrecioUnitario);
                    c.valorIVA = v.validaNum(a.Valor);
                    c.comision = 0;
                    c.valorEmpPagar = 0;
                    c.idvendedor = 0;
                    c.idEmpPagar = 0;
                    c.estadoAtendido = "pendiente";
                    c.cuentaContable = a.Cuenta;
                    db.COMPRASDETALLEFAC.Add(c);
                    db.SaveChanges();
                }

                //try
                //{
                //    TextBox lote = (TextBox)row.FindControl("txtLoteGrd");
                //    RadDatePicker fecCadu = (RadDatePicker)row.FindControl("txtFechaCaducaGrd");
                //    d.lote = lote.Text;//HttpUtility.HtmlDecode(row.Cells[20].Text);
                //    if (lote.Text != "")
                //    {
                //        DateTime fecha = Convert.ToDateTime(fecCadu.SelectedDate);//Convert.ToDateTime(row.Cells[21].Text);
                //        d.fechaCaduca = fecha;
                //    }
                //}
                //catch (Exception ex)
                //{
                //    string ver = ex.Message;
                //}


            }

            return listaDetalle;
        }

        private DateTime diasPlazo(DateTime fecFac)
        {

            Clases.valida v = new Clases.valida();
            DateTime fecha;
            int numDias = 30;
            fecha = fecFac.AddDays(numDias);

            if (fecha.DayOfWeek.ToString().Equals("Sunday") || fecha.DayOfWeek.ToString().Equals("Domingo"))
            {
                fecha = fecha.AddDays(1);
            }
            if (fecha.DayOfWeek.ToString().Equals("Saturday") || fecha.DayOfWeek.ToString().Equals("Sabado"))
            {
                fecha = fecha.AddDays(2);
            }
            return fecha;
        }
        private void VerificarHomologarConta()
        {
            for (int i = 0; i < rdgDocumentos.Items.Count; i++)
            {
                LinkButton homo = (LinkButton)rdgDocumentos.Items[i].FindControl("lnkHomologacion");
                LinkButton conta = (LinkButton)rdgDocumentos.Items[i].FindControl("lnkContabilizar");
                string aut = rdgDocumentos.Items[i].Cells[11].Text;
                int idFac = v.validaNumInt(rdgDocumentos.Items[i].Cells[15].Text);
                using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
                {
                    if (idFac == 0)
                    {
                        try
                        {
                            idFac = db.COMPRASFACTURA.Single(a => a.numAutorización == aut).codFactura;
                        }
                        catch
                        {

                        }

                    }
                    try
                    {
                        int cont = db.COMPRASDETALLEFAC.Where(a => a.codFactura == idFac && a.codProducto == 0).Count();
                        if (cont == 0)
                        {
                            homo.Text = "OK";
                        }
                    }
                    catch
                    {
                    }
                    try
                    {
                        int cont = db.COMPRASDETALLEFAC.Where(a => a.codFactura == idFac && (a.cuentaContable == "" || a.cuentaContable == null)).Count();
                        if (cont == 0)
                        {
                            conta.Text = "OK";
                        }
                    }
                    catch
                    {

                    }
                }
            }
        }
        public partial class DetalleFacturaCompraObjMasivo
        {
            private string _codigoprincipal;
            private string _descripcion;
            private string _cantidad;
            private string _precioUnitario;
            private string _descuento;
            private string _precioTotalSinImpuesto;
            private string _tarifa;
            private string _baseImponible;
            private string _valor;
            private string _codigo;
            private string _codigoPorcentaje;
            private string _codProd;
            private string _cuenta;
            public string Codigoprincipal
            {
                get
                {
                    return _codigoprincipal;
                }
                set
                {
                    _codigoprincipal = value;
                }
            }

            public string Descripcion
            {
                get
                {
                    return _descripcion;
                }
                set
                {
                    _descripcion = value;
                }
            }

            public string Cantidad
            {
                get
                {
                    return _cantidad;
                }
                set
                {
                    _cantidad = value;
                }
            }

            public string PrecioUnitario
            {
                get
                {
                    return _precioUnitario;
                }
                set
                {
                    _precioUnitario = value;
                }
            }

            public string Descuento
            {
                get
                {
                    return _descuento;
                }
                set
                {
                    _descuento = value;
                }
            }

            public string PrecioTotalSinImpuesto
            {
                get
                {
                    return _precioTotalSinImpuesto;
                }
                set
                {
                    _precioTotalSinImpuesto = value;
                }
            }

            public string Tarifa
            {
                get
                {
                    return _tarifa;
                }
                set
                {
                    _tarifa = value;
                }
            }

            public string BaseImponible
            {
                get
                {
                    return _baseImponible;
                }
                set
                {
                    _baseImponible = value;
                }
            }

            public string Valor
            {
                get
                {
                    return _valor;
                }
                set
                {
                    _valor = value;
                }
            }

            public string Codigo { get => _codigo; set => _codigo = value; }
            public string CodigoPorcentaje { get => _codigoPorcentaje; set => _codigoPorcentaje = value; }
            public string CodProd { get => _codProd; set => _codProd = value; }
            public string Cuenta { get => _cuenta; set => _cuenta = value; }
        }
        protected void rdgDocumentos_ItemCommand(object sender, Telerik.Web.UI.GridCommandEventArgs e)
        {
            string scriptext = "";
            LinkButton homo = (LinkButton)rdgDocumentos.Items[e.Item.ItemIndex].FindControl("lnkHomologacion");
            string aut = rdgDocumentos.Items[e.Item.ItemIndex].Cells[11].Text;
            string ruc = rdgDocumentos.Items[e.Item.ItemIndex].Cells[4].Text;
            lblRuc.Text = ruc;
            int idFac = v.validaNumInt(rdgDocumentos.Items[e.Item.ItemIndex].Cells[15].Text);
            sqlMetodos sql = new sqlMetodos();
            using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                if (idFac == 0)
                {
                    try
                    {
                        idFac = db.COMPRASFACTURA.Single(a => a.numAutorización == aut).codFactura;
                    }
                    catch
                    {
                        ScriptManager.RegisterClientScriptBlock(Page, GetType(), "msgbox", "alert('Error en Facturación');", true);
                        return;
                    }

                }

                if (e.CommandName == "Homo")
                {
                    rdgNoHomologados.DataSource = sql.EjecutarConsulta("select distinct codPrincipal, descripProducto as Descripcion from comprasdetallefac where codFactura = " + idFac + " and codProducto = 0", null).Tables[0];
                    rdgNoHomologados.DataBind();

                    pnlTabla.Visible = true;
                    pnlProd.Visible = false;
                    scriptext = "function f(){$find(\"" + rdwNoHomologados.ClientID + "\").show(); Sys.Application.remove_load(f);}Sys.Application.add_load(f);";
                    ScriptManager.RegisterStartupScript(Page, Page.GetType(), "key", scriptext, true);

                }
                if (e.CommandName == "Conta")
                {
                    if (homo.Text == "OK")
                    {
                        gvDetalle.DataSource = sql.EjecutarConsulta("select distinct codLinea as [# Trs], descripProducto as Descripción, codProducto as Código from comprasdetallefac where codFactura = " + idFac + " and (cuentaContable='' or cuentaContable is NULL)", null).Tables[0];
                        gvDetalle.DataBind();
                        scriptext = "function f(){$find(\"" + RadWindow1.ClientID + "\").show(); Sys.Application.remove_load(f);}Sys.Application.add_load(f);";
                        ScriptManager.RegisterStartupScript(Page, Page.GetType(), "key", scriptext, true);
                    }
                    else
                    {
                        ScriptManager.RegisterClientScriptBlock(Page, GetType(), "msgbox", "alert('Primero homologue todos los productos');", true);
                    }
                }
                if (e.CommandName == "ver")
                {
                    cargaFactura(idFac);
                }
            }
        }
        public void cargaFactura(int idFac)
        {
            using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                Datos.COMPRASFACTURA f = new Datos.COMPRASFACTURA();
                f = db.COMPRASFACTURA.Single(a => a.codFactura == idFac);
                txtAutorizacion.Text = f.numAutorización;
                try
                {
                    txtFechaVencimiento.SelectedDate = f.fechaVence;
                }
                catch
                {

                }
                try
                {
                    txtFechaCaducidad.SelectedDate = f.fechaCaducidad;
                }
                catch
                {

                }

                txtNumDocumento.Text = f.numFactura;

                try
                {
                    txtTDescuento.Text = f.descuentos.ToString();
                }
                catch
                {

                    f.descuentos = 0;
                }

                txtSTSImpuesto.Text = f.subtotal.ToString();
                txtST0.Text = f.subtotal0.ToString();
                txtST12.Text = f.subtotal12.ToString();
                txtVTotal.Text = f.valorTotal.ToString();
                txtTIVA.Text = f.iva.ToString();
                try
                {
                    txtFechaIngreso.SelectedDate = f.fechaRegistro;
                }
                catch (Exception)
                {

                }

                try
                {
                    txtFechaFactura.SelectedDate = f.fchAutorizacion;
                }
                catch
                {

                }

                txtSerie.Text = f.serie;
                ddlTipoPagoDoc.SelectedValue = f.tipoPago;
                ddlTipoDocumento.SelectedValue = f.tipoDocumento;
                txtNumCuotas.Text = f.txtNumCuotas.ToString();
                tdtDetalle.Text = f.mensaje;
                string consulta = "";
                sqlMetodos sql = new sqlMetodos();
                DataTable dt;
                consulta = "select codlinea as Id,codProducto as [IdProducto],descripProducto as Descripcion,cantProducto as Cantidad,PrecioProducto as Costo,";
                consulta += " descuento as Descuento, valorTproducto as Valor, valorIva as IVA, (select codigo + ' ' + cuenta from contplancuentas where codigo = cuentaContable ) as cuentaContable from comprasDetalleFac where codFactura = " + idFac + "";
                dt = sql.EjecutarConsulta(consulta, null).Tables[0];
                GridView1.DataSource = dt;
                GridView1.DataBind();


                try
                {
                    Datos.PROVEEDORES cl = new Datos.PROVEEDORES();
                    int idCli = v.validaNumInt(f.codClientes.ToString());
                    cl = db.PROVEEDORES.Single(a => a.idProveedor == idCli);
                    lblIdCliente.Text = Convert.ToString(idCli);
                    txtTIdentificacion.Text = cl.ruc;
                    txtTConvencional.Text = cl.telefono;
                    txtCorreo.Text = cl.email;
                    txtNombre.Text = cl.nombre;
                    txtDireccion.Text = cl.direccion;

                }
                catch
                {

                }

                //GridView1.HeaderRow.Cells[0].Visible = false;
                for (int i = 0; i < GridView1.Rows.Count; i++)
                {
                    //GridView1.Rows[i].Cells[0].Visible = false;
                    if (((Label)GridView1.Rows[i].FindControl("lblIdProdGrd")).Text == "0")
                    {
                        ((Label)GridView1.Rows[i].FindControl("lblDesc")).Text = "NO HOMOLOGADO";
                    }

                    if (Server.HtmlDecode(((Label)GridView1.Rows[i].FindControl("lblCuen")).Text).Trim() == "")
                    {
                        ((Label)GridView1.Rows[i].FindControl("lblCuen")).Text = "NO CONTABILIZADO";
                    }
                }

                //string script = "function f(){$find(\"" + rdwDocumento.ClientID + "\").show(); Sys.Application.remove_load(f);}Sys.Application.add_load(f);";
                //ScriptManager.RegisterStartupScript(Page, Page.GetType(), "key", script, true);

            }
        }

        protected void RadButton2_Click(object sender, EventArgs e)
        {
            var db = new Datos.DB_9AE444_facturacionAvEntities();
            sqlMetodos sql = new sqlMetodos();
            for (int i = 0; i < rdgNoHomologados.Items.Count; i++)
            {
                string ruc = lblRuc.Text;
                int idProv = db.PROVEEDORES.Single(a => a.ruc == ruc).idProveedor;
                RadAutoCompleteBox radAutoComplete = rdgNoHomologados.Items[i].FindControl("txtProductosBuscar") as RadAutoCompleteBox;
                if (radAutoComplete.Entries.Count == 0)
                {
                    continue;
                }
                string codigo = rdgNoHomologados.Items[i].Cells[3].Text.Trim();
                var productoHomologado = new Datos.PRODUCTOHOMOLOGADO();
                productoHomologado.ruc = ruc;
                productoHomologado.idProveedor = idProv;
                productoHomologado.codigoSime = v.validaNumInt(radAutoComplete.Entries[0].Value);
                productoHomologado.costo = 0;
                productoHomologado.nombreProducto = rdgNoHomologados.Items[i].Cells[4].Text.Trim();
                productoHomologado.prod_nombreCompra = radAutoComplete.Entries[0].Text;
                productoHomologado.codigo = codigo;
                db.PRODUCTOHOMOLOGADO.Add(productoHomologado);


                db.SaveChanges();

                SqlParameter[] parametros = new SqlParameter[4];

                parametros[0] = new SqlParameter("@codProducto", SqlDbType.Int);
                parametros[0] = new SqlParameter("@codProducto", SqlDbType.Int);
                parametros[0].Value = v.validaNumInt(radAutoComplete.Entries[0].Value);
                parametros[1] = new SqlParameter("@descripProducto", SqlDbType.VarChar);
                parametros[1].Value = radAutoComplete.Entries[0].Text;
                parametros[2] = new SqlParameter("@codPrincipal", SqlDbType.VarChar);
                parametros[2].Value = codigo.Trim();
                parametros[3] = new SqlParameter("@descripProducto2", SqlDbType.VarChar);
                parametros[3].Value = rdgNoHomologados.Items[i].Cells[4].Text.Trim();
                sql.EjecutarComando("update COMPRASDETALLEFAC set codProducto = @codProducto, descripProducto = @descripProducto where RTRIM(LTRIM(codPrincipal)) = @codPrincipal and codProducto = 0", parametros);
            }
            VerificarHomologarConta();
        }
        protected void rdgNoHomologados_ItemCommand(object sender, GridCommandEventArgs e)
        {
            if (e.CommandName == "nuevoProd")
            {
                pnlTabla.Visible = false;
                pnlProd.Visible = true;
                lblCodProv.Text = rdgNoHomologados.Items[e.Item.ItemIndex]["codPrincipal"].Text.Trim();
                txtNProducto.Text = rdgNoHomologados.Items[e.Item.ItemIndex]["Descripcion"].Text.Trim();
                //txtVUnitario.Text = rdgNoHomologados.Items[e.Item.ItemIndex]["PrecioUnitario"].Text;
                decimal iva = v.validaNum(rdgNoHomologados.Items[e.Item.ItemIndex]["Valor"].Text);
                int tarifa = v.validaNumInt(rdgNoHomologados.Items[e.Item.ItemIndex]["Tarifa"].Text);
                lblIndexHomo.Text = e.Item.ItemIndex.ToString();
                try
                {
                    if (iva > 0)
                    {
                        ddlPorImp.SelectedValue = "2";
                    }
                    else
                    {
                        ddlPorImp.SelectedValue = "0";
                    }
                }
                catch
                {

                }

                string script = "function f(){$find(\"" + rdwNoHomologados.ClientID + "\").show(); Sys.Application.remove_load(f);}Sys.Application.add_load(f);";
                ScriptManager.RegisterStartupScript(Page, Page.GetType(), "key", script, true);

            }

        }
        protected void ddlClasificacion_SelectedIndexChanged(object sender, EventArgs e)
        {
            cargaSubclasificacion();
            cargaMarca();
            ddlSubClasificacion.Focus();
            string script = "function f(){$find(\"" + rdwNoHomologados.ClientID + "\").show(); Sys.Application.remove_load(f);}Sys.Application.add_load(f);";
            ScriptManager.RegisterStartupScript(Page, Page.GetType(), "key", script, true);
        }
        public void cargaClasificacionPrincipal()
        {
            Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities();
            try
            {
                var t = db.PRODUCTOTIPO.Where(a => a.estado == "S").OrderBy(a => a.descripción).ToList();
                ddlClasificacion.DataTextField = "descripción";
                ddlClasificacion.DataValueField = "idtipoProducto";
                ddlClasificacion.DataSource = t;
                ddlClasificacion.DataBind();
                ddlClasificacion.Items.Insert(0, "Seleccione Clasificación");
                if (ddlClasificacion.Items.Count == 1)
                {
                    ddlClasificacion.Enabled = false;

                }
                else
                {
                    ddlClasificacion.Enabled = true;
                }
            }
            catch
            {

            }

        }
        public void cargaMarca()
        {
            Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities();
            ddlMarca.DataTextField = "descripcion";
            ddlMarca.DataValueField = "idmarca";
            ddlMarca.DataSource = db.PRODUCTOMARCA.Where(a => a.estado == "S").OrderBy(a => a.descripcion).ToList();
            ddlMarca.DataBind();
            ddlMarca.Items.Insert(0, "Seleccione Marca");
            if (ddlMarca.Items.Count == 1)
            {
                ddlMarca.Enabled = false;

            }
            else
            {
                ddlMarca.Enabled = true;
            }
        }
        public void cargaSubclasificacion()
        {
            Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities();
            int idClasificacion = v.validaNumInt(ddlClasificacion.SelectedValue);
            this.ddlSubClasificacion.DataTextField = "descripcion";
            ddlSubClasificacion.DataValueField = "idsubTipo";
            ddlSubClasificacion.DataSource = db.PRODUCTOSUBTIPO.Where(a => a.estado == "S" && a.idTipoProducto == idClasificacion).OrderBy(a => a.descripcion).ToList();
            ddlSubClasificacion.DataBind();
            ddlSubClasificacion.Items.Insert(0, "Seleccione Subclasificación");
            if (ddlSubClasificacion.Items.Count == 1)
            {
                ddlSubClasificacion.Enabled = false;

            }
            else
            {
                ddlSubClasificacion.Enabled = true;
            }


        }
        protected void btnGrabProd_Click(object sender, EventArgs e)
        {
            string script = "";
            if (ddlClasificacion.SelectedIndex == 0)
            {
                ScriptManager.RegisterClientScriptBlock(Page, GetType(), "msgbox", "alert('Ingrese clasificación');", true);
                script = "function f(){$find(\"" + rdwNoHomologados.ClientID + "\").show(); Sys.Application.remove_load(f);}Sys.Application.add_load(f);";
                ScriptManager.RegisterStartupScript(Page, Page.GetType(), "key", script, true);
                return;
            }
            Datos.PRODUCTO ps = new Datos.PRODUCTO();

            if (txtNProducto.Text.Trim() == "")
            {
                ScriptManager.RegisterClientScriptBlock(Page, GetType(), "msgbox", "alert('Ingrese nombre del producto');", true);
                script = "function f(){$find(\"" + rdwNoHomologados.ClientID + "\").show(); Sys.Application.remove_load(f);}Sys.Application.add_load(f);";
                ScriptManager.RegisterStartupScript(Page, Page.GetType(), "key", script, true);
                return;

            }

            txtVUnitario.Text = txtVUnitario.Text.Replace(",", ".");
            using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                try
                {
                    string nombre = txtNProducto.Text;
                    ps = db.PRODUCTO.Single(ap => ap.NOMBRE == nombre && ap.estado == "A");
                    ScriptManager.RegisterClientScriptBlock(Page, GetType(), "msgbox", "alert('Producto ya existe');", true);
                    script = "function f(){$find(\"" + rdwNoHomologados.ClientID + "\").show(); Sys.Application.remove_load(f);}Sys.Application.add_load(f);";
                    ScriptManager.RegisterStartupScript(Page, Page.GetType(), "key", script, true);
                    return;
                }
                catch
                {


                }
            }
            GrabarProducto();
            pnlProd.Visible = false;
            pnlTabla.Visible = true;

            script = "function f(){$find(\"" + rdwNoHomologados.ClientID + "\").show(); Sys.Application.remove_load(f);}Sys.Application.add_load(f);";
            ScriptManager.RegisterStartupScript(Page, Page.GetType(), "key", script, true);

        }
        public int GrabarProducto()
        {
            Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities();
            try
            {
                int idUser = (int)Session["userId"];
                int idEmpresa = (int)Session["idEmpresa"];
                int idSucursal = (int)Session["idSucursal"];
                Datos.PRODUCTO ps = new Datos.PRODUCTO();
                ps.COD_AUXILIAR = txtCAuxiliar.Text;
                ps.CODIGO_PRINCIPAL = txtBarrasProd.Text.Trim();
                ps.NOMBRE = txtNProducto.Text;
                ps.VALOR_UNITARIO = v.validaNum(txtVUnitario.Text);
                ps.CODIGOIMPUESTO = ddlCodImpProd.SelectedValue;
                ps.PORCENTAJEIMPUESTO = ddlPorImp.SelectedValue;
                ps.usuario = idUser;
                ps.idEmpresa = idEmpresa;
                ps.idSucursal = idSucursal;
                ps.estado = "A";
                ps.grupo = v.validaNumInt(ddlClasificacion.SelectedValue);
                ps.idClasificacion = v.validaNumInt(ddlClasificacion.SelectedValue);
                ps.idMarca = v.validaNumInt(ddlMarca.SelectedValue);
                ps.idSubclasificacion = v.validaNumInt(ddlSubClasificacion.SelectedValue);
                ps.facturable = "S";
                ps.TIPO_PRODUCTO = DllBienServicio.SelectedValue;
                ps.observacion = txtObs.Text;
                db.PRODUCTO.Add(ps);
                db.SaveChanges();

                RadAutoCompleteBox a = (RadAutoCompleteBox)rdgNoHomologados.Items[v.validaNumInt(lblIndexHomo.Text)].FindControl("txtProductosBuscar");
                a.Entries.Clear();
                a.Entries.Insert(0, new AutoCompleteBoxEntry(ps.NOMBRE, ps.CODIGO.ToString()));

                return ps.CODIGO;
            }
            catch
            {
                return -1;
            }
        }
        protected void gvDetalle_RowDeleting(object sender, GridViewDeleteEventArgs e)
        {
            sqlMetodos sql = new sqlMetodos();
            int index = Convert.ToInt32(e.RowIndex);
            string cuenta = ((RadAutoCompleteBox)gvDetalle.Rows[e.RowIndex].FindControl("txtCuentaDebe")).Entries[0].Value;

            sql.EjecutarComando("update COMPRASDETALLEFAC set cuentaContable = '" + cuenta + "' where codLinea = " + gvDetalle.Rows[index].Cells[1].Text + "", null);

        }
        protected void gvDetalle_RowDataBound(object sender, GridViewRowEventArgs e)
        {
            try
            {
                if (e.Row.RowType == DataControlRowType.DataRow)
                {
                    LinkButton ctrlEliminar = (LinkButton)e.Row.Cells[1].Controls[0];
                    ctrlEliminar.OnClientClick = "return confirm('¿Esta seguro de eliminar este registro?');";
                }
            }
            catch
            {

            }

        }
    }
}