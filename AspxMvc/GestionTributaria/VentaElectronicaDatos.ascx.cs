using System;
using System.IO;
using System.Web;
using System.Web.UI;
using System.Web.UI.HtmlControls;
using System.Web.UI.WebControls;

namespace AspxMvc.GestionTributaria
{
    public partial class VentaElectronicaDatos : UserControl
    {
        protected HtmlGenericControl contenido;
        protected Panel paquete, facturacion;
        protected FileUpload archivo, archivoFirma, archivoClave;
        protected Button cargarArchivo, descargar, cargarFirma, cargarClave, descargarFirma, descargarClave;
        protected Label archivoActual, firmaActual, claveActual, error;
        protected TextBox emision, establecimiento, secuencia;
        protected CheckBox firma, clave;
        protected HiddenField facturasJson;
        public event EventHandler ArchivoActualizado;
        public string ControlCantidadFacturas { get { return contenido.Attributes["data-cantidad-control"]; } set { contenido.Attributes["data-cantidad-control"] = value; } }
        public int CantidadFacturas { get { return LeerFacturas().Count; } }

        private System.Collections.Generic.List<FacturaProcesoElectronico> LeerFacturas()
        {
            try { return VentaElectronicaDatosService.Json.Deserialize<System.Collections.Generic.List<FacturaProcesoElectronico>>(facturasJson.Value)
                ?? new System.Collections.Generic.List<FacturaProcesoElectronico>(); }
            catch (ArgumentException) { throw new InvalidOperationException("Revise la información de las facturas."); }
        }

        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            contenido.Attributes["data-consulta-identificacion"] = ResolveUrl("~/GestionTributaria/ConsultaIdentificacion.ashx");
            // El requisito puede aparecer por AJAX después de renderizar el formulario inicial.
            if (Page.Form != null) Page.Form.Enctype = "multipart/form-data";
            var manager=ScriptManager.GetCurrent(Page);
            if(manager!=null) {
                foreach (var boton in new[] { cargarArchivo, descargar, cargarFirma, cargarClave, descargarFirma, descargarClave })
                    manager.RegisterPostBackControl(boton);
            }
        }

        public void Configurar(bool esPaquete, DateTime fecha, string asesor, string cliente, string sistema, string controlFechaVenta = null)
        {
            ViewState["EsPaquete"] = esPaquete;
            paquete.Visible=esPaquete; facturacion.Visible=!esPaquete;
            if (!string.IsNullOrEmpty(controlFechaVenta)) contenido.Attributes["data-fecha-venta-control"]=controlFechaVenta;
            contenido.Attributes["data-contexto"]=VentaElectronicaDatosService.Json.Serialize(new {
                FechaEmision=fecha.ToString("yyyy-MM-dd"),Asesor=asesor,ClienteNumeros=cliente,SistemaFacturacion=sistema });
        }

        protected void SubirPdf(object sender, EventArgs e)
        {
            try
            {
                if(!archivo.HasFile || archivo.PostedFile.ContentLength>8*1024*1024)
                    throw new InvalidOperationException("Seleccione un PDF de hasta 8 MB.");
                byte[] bytes=archivo.FileBytes;
                if(Path.GetFileName(archivo.FileName).Length>260 || bytes.Length<5 || System.Text.Encoding.ASCII.GetString(bytes,0,5)!="%PDF-"
                    || !string.Equals(Path.GetExtension(archivo.FileName),".pdf",StringComparison.OrdinalIgnoreCase))
                    throw new InvalidOperationException("El archivo debe ser un PDF válido.");
                string token=Guid.NewGuid().ToString("N");
                Session["PaquetePdf:"+token]=new DocumentoPaquete {Contenido=bytes,Nombre=Path.GetFileName(archivo.FileName)};
                ViewState["PdfToken"]=token;
                archivoActual.Text=HttpUtility.HtmlEncode(Path.GetFileName(archivo.FileName));
                ViewState["NombrePdf"]=Path.GetFileName(archivo.FileName);
                error.Text="";
            }
            catch(InvalidOperationException ex) { error.Text=HttpUtility.HtmlEncode(ex.Message); }
            if (ArchivoActualizado != null) ArchivoActualizado(this, EventArgs.Empty);
        }

        protected void SubirFirma(object sender, EventArgs e) { SubirRequisito(archivoFirma, firmaActual, "Firma", ".p12", ".pfx"); }
        protected void SubirClave(object sender, EventArgs e) { SubirRequisito(archivoClave, claveActual, "Clave", ".txt", ".pdf", ".jpg", ".jpeg", ".png"); }

        private void SubirRequisito(FileUpload control, Label nombreActual, string tipo, params string[] extensiones)
        {
            try
            {
                if (Convert.ToBoolean(ViewState["SoloConsulta"])) throw new InvalidOperationException("Los requisitos están en modo de consulta.");
                string nombre = Path.GetFileName(control.FileName);
                if (!control.HasFile || control.PostedFile.ContentLength <= 0 || control.PostedFile.ContentLength > 8 * 1024 * 1024
                    || nombre.Length > 260 || !Array.Exists(extensiones, extension => string.Equals(extension, Path.GetExtension(nombre), StringComparison.OrdinalIgnoreCase)))
                    throw new InvalidOperationException("Seleccione un archivo de " + tipo.ToLowerInvariant() + " de hasta 8 MB: " + string.Join(", ", extensiones) + ".");
                string token = Guid.NewGuid().ToString("N");
                Session["Paquete" + tipo + ":" + token] = new DocumentoPaquete { Contenido = control.FileBytes, Nombre = nombre };
                ViewState[tipo + "Token"] = token;
                ViewState["Nombre" + tipo] = nombre;
                nombreActual.Text = HttpUtility.HtmlEncode(nombre);
                error.Text = "";
            }
            catch (InvalidOperationException ex) { error.Text = HttpUtility.HtmlEncode(ex.Message); }
            if (ArchivoActualizado != null) ArchivoActualizado(this, EventArgs.Empty);
        }

        public string Exportar(bool esPaquete)
        {
            var datos=new DatosElectronicosVenta();
            if(esPaquete) datos.Paquete=new DatosPaqueteVenta {
                NombrePdf=Convert.ToString(ViewState["NombrePdf"]),PdfToken=Convert.ToString(ViewState["PdfToken"]),
                NombreFirma=Convert.ToString(ViewState["NombreFirma"]),FirmaToken=Convert.ToString(ViewState["FirmaToken"]),
                NombreClave=Convert.ToString(ViewState["NombreClave"]),ClaveToken=Convert.ToString(ViewState["ClaveToken"]),
                PuntoEmision=emision.Text.Trim(),PuntoEstablecimiento=establecimiento.Text.Trim(),Secuencia=secuencia.Text.Trim(),
                FirmaElectronica=firma.Checked || !string.IsNullOrEmpty(Convert.ToString(ViewState["NombreFirma"])),
                Clave=clave.Checked || !string.IsNullOrEmpty(Convert.ToString(ViewState["NombreClave"])) };
            else datos.Facturas=LeerFacturas();
            string json=VentaElectronicaDatosService.Json.Serialize(datos);
            return VentaElectronicaDatosService.Json.Serialize(VentaElectronicaDatosService.Leer(json));
        }

        public void CargarVenta(int ventaId, bool esPaquete)
        {
            Limpiar();
            ViewState["VentaId"] = ventaId;
            if(esPaquete) {
                var p=VentaElectronicaDatosService.ObtenerPaquete(ventaId);
                if(p==null) return;
                emision.Text=p.PuntoEmision; establecimiento.Text=p.PuntoEstablecimiento; secuencia.Text=p.Secuencia;
                firma.Checked=p.FirmaElectronica && string.IsNullOrEmpty(p.NombreFirma);
                clave.Checked=p.Clave && string.IsNullOrEmpty(p.NombreClave);
                ViewState["NombreFirma"]=p.NombreFirma; ViewState["NombreClave"]=p.NombreClave;
                firmaActual.Text=HttpUtility.HtmlEncode(p.NombreFirma); claveActual.Text=HttpUtility.HtmlEncode(p.NombreClave);
                descargarFirma.Visible=!string.IsNullOrEmpty(p.NombreFirma); descargarClave.Visible=!string.IsNullOrEmpty(p.NombreClave);
                ViewState["NombrePdf"]=p.NombrePdf; ViewState["PdfToken"]=null;
                archivoActual.Text=HttpUtility.HtmlEncode(p.NombrePdf);
                descargar.Visible=!string.IsNullOrEmpty(p.NombrePdf);
            }
            else facturasJson.Value=VentaElectronicaDatosService.Json.Serialize(FacturacionElectronicaFlujoService.ObtenerFacturas(ventaId));
        }

        public void Limpiar()
        {
            emision.Text=establecimiento.Text=secuencia.Text=archivoActual.Text=error.Text="";
            firma.Checked=clave.Checked=false; facturasJson.Value="[]";
            ViewState["NombrePdf"]=ViewState["PdfToken"]=null;
            ViewState["NombreFirma"]=ViewState["FirmaToken"]=ViewState["NombreClave"]=ViewState["ClaveToken"]=null;
            firmaActual.Text=claveActual.Text=""; descargarFirma.Visible=descargarClave.Visible=false;
            ViewState["VentaId"]=null; descargar.Visible=false;
        }

        public void SoloConsulta(bool soloLectura = true)
        {
            ViewState["SoloConsulta"] = soloLectura;
            archivo.Visible=cargarArchivo.Visible=!soloLectura;
            archivoFirma.Visible=cargarFirma.Visible=archivoClave.Visible=cargarClave.Visible=!soloLectura;
            emision.ReadOnly=establecimiento.ReadOnly=secuencia.ReadOnly=soloLectura;
            firma.Enabled=clave.Enabled=!soloLectura;
        }

        protected override void OnPreRender(EventArgs e)
        {
            // Aplicar el modo después de cargar el estado de los controles hijos.
            bool esPaquete = Convert.ToBoolean(ViewState["EsPaquete"]);
            paquete.Visible = esPaquete;
            facturacion.Visible = !esPaquete;
            contenido.Attributes["data-modo"] = esPaquete ? "paquete" : "facturacion";
            SoloConsulta(Convert.ToBoolean(ViewState["SoloConsulta"]));
            base.OnPreRender(e);
        }

        protected void DescargarPdf(object sender, EventArgs e)
        {
            DescargarDocumento("Pdf");
        }

        protected void DescargarFirma(object sender, EventArgs e) { DescargarDocumento("Firma"); }
        protected void DescargarClave(object sender, EventArgs e) { DescargarDocumento("Clave"); }

        private void DescargarDocumento(string tipo)
        {
            var documento=VentaElectronicaDatosService.DocumentoRequisito(Convert.ToInt32(ViewState["VentaId"]),Convert.ToInt32(Session["userId"]),tipo);
            if(documento==null || documento.Contenido==null) { error.Text="El archivo no está disponible.";return; }
            Response.Clear(); Response.ContentType=tipo=="Pdf"?"application/pdf":"application/octet-stream";
            Response.AddHeader("Content-Disposition","attachment; filename*=UTF-8''"+Uri.EscapeDataString(documento.Nombre));
            Response.BinaryWrite(documento.Contenido); Response.End();
        }
    }
}
