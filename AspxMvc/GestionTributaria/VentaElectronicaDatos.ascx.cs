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
        protected FileUpload archivo;
        protected Button cargarArchivo, descargar;
        protected Label archivoActual, error;
        protected TextBox emision, establecimiento, secuencia;
        protected CheckBox firma, clave;
        protected HiddenField facturasJson;
        public event EventHandler ArchivoActualizado;

        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            // El requisito puede aparecer por AJAX después de renderizar el formulario inicial.
            if (Page.Form != null) Page.Form.Enctype = "multipart/form-data";
            var manager=ScriptManager.GetCurrent(Page);
            if(manager!=null) { manager.RegisterPostBackControl(cargarArchivo); manager.RegisterPostBackControl(descargar); }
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

        public string Exportar(bool esPaquete)
        {
            var datos=new DatosElectronicosVenta();
            if(esPaquete) datos.Paquete=new DatosPaqueteVenta {
                NombrePdf=Convert.ToString(ViewState["NombrePdf"]),PdfToken=Convert.ToString(ViewState["PdfToken"]),
                PuntoEmision=emision.Text.Trim(),PuntoEstablecimiento=establecimiento.Text.Trim(),Secuencia=secuencia.Text.Trim(),
                FirmaElectronica=firma.Checked,Clave=clave.Checked };
            else
            {
                try { datos.Facturas=VentaElectronicaDatosService.Json.Deserialize<System.Collections.Generic.List<FacturaProcesoElectronico>>(facturasJson.Value); }
                catch(ArgumentException) { throw new InvalidOperationException("Revise la información de las facturas."); }
            }
            string json=VentaElectronicaDatosService.Json.Serialize(datos);
            VentaElectronicaDatosService.Leer(json);
            return json;
        }

        public void CargarVenta(int ventaId, bool esPaquete)
        {
            Limpiar();
            ViewState["VentaId"] = ventaId;
            if(esPaquete) {
                var p=VentaElectronicaDatosService.ObtenerPaquete(ventaId);
                if(p==null) return;
                emision.Text=p.PuntoEmision; establecimiento.Text=p.PuntoEstablecimiento; secuencia.Text=p.Secuencia;
                firma.Checked=p.FirmaElectronica; clave.Checked=p.Clave;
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
            ViewState["VentaId"]=null; descargar.Visible=false;
        }

        public void SoloConsulta(bool soloLectura = true)
        {
            ViewState["SoloConsulta"] = soloLectura;
            archivo.Visible=cargarArchivo.Visible=!soloLectura;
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
            var documento=VentaElectronicaDatosService.Documento(Convert.ToInt32(ViewState["VentaId"]),Convert.ToInt32(Session["userId"]));
            if(documento==null || documento.Contenido==null) { error.Text="El PDF no está disponible.";return; }
            Response.Clear(); Response.ContentType="application/pdf";
            Response.AddHeader("Content-Disposition","attachment; filename*=UTF-8''"+Uri.EscapeDataString(documento.Nombre));
            Response.BinaryWrite(documento.Contenido); Response.End();
        }
    }
}
