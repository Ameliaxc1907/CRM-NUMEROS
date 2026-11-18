using System;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Web;
using System.Web.UI;
using System.Web.UI.WebControls;

namespace AspxMvc.GestionTributaria
{
    public class ArchivosServicio : Page
    {
        protected Literal encabezado;
        protected Label mensaje;
        protected Button generar;
        protected HyperLink zip;
        protected GridView archivos;
        protected FileUpload adjunto;
        protected Button subir;
        private int Id { get { int id; return int.TryParse(Request.QueryString["idServicio"], out id) ? id : 0; } }

        protected override void OnInit(EventArgs e)
        {
            ViewStateUserKey = Session.SessionID;
            base.OnInit(e);
        }

        protected void Page_Load(object sender, EventArgs e)
        {
            generar.Enabled = subir.Enabled = zip.Visible = false;
            try
            {
                var caso = ServicioArchivos.ValidarAcceso(Id);
                encabezado.Text = "<p><strong>" + HttpUtility.HtmlEncode(caso.Servicio) + "</strong> · " +
                    HttpUtility.HtmlEncode(caso.Cliente) + " · Venta " + Id + (caso.Finalizado ? " · Finalizado" : " · En gestión") + "</p>";
                if (Request.QueryString["descargar"] != null)
                {
                    string nombre = Request.QueryString["descargar"];
                    byte[] bytes = nombre == "todos" ? ServicioArchivos.CrearZip(Id) : ServicioArchivos.Leer(Id, nombre, out nombre);
                    Enviar(bytes, nombre == "todos" ? "Archivos_servicio_" + Id + ".zip" : nombre);
                    return;
                }
                generar.Enabled = subir.Enabled = true;
                if (!IsPostBack)
                {
                    try { ServicioArchivos.Generar(Id); }
                    catch (InvalidOperationException ex) { MostrarError("Se muestran los archivos disponibles. " + ex.Message); }
                    Cargar();
                }
            }
            catch (InvalidOperationException ex) { MostrarError(ex.Message); }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.TraceError("Archivos del servicio {0}: {1}", Id, ex.GetType().Name);
                MostrarError("No se pudieron consultar los archivos del servicio. Intente nuevamente.");
            }
        }

        protected void Subir_Click(object sender, EventArgs e)
        {
            if (!subir.Enabled) return;
            try
            {
                if (!adjunto.HasFile || adjunto.PostedFile.ContentLength > 8 * 1024 * 1024)
                    throw new InvalidOperationException("Seleccione un archivo de hasta 8 MB.");
                using (var contenido = new MemoryStream())
                {
                    adjunto.PostedFile.InputStream.CopyTo(contenido);
                    ServicioArchivos.Adjuntar(Id, adjunto.FileName, contenido.ToArray());
                }
                mensaje.Text = "Archivo adjuntado. Ya está disponible individualmente y dentro del ZIP.";
            }
            catch (InvalidOperationException ex) { MostrarError(ex.Message); }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.TraceError("Adjunto del servicio {0}: {1}", Id, ex.GetType().Name);
                MostrarError("No fue posible guardar el adjunto. Los archivos anteriores se conservan.");
            }
            Cargar();
        }

        protected void Generar_Click(object sender, EventArgs e)
        {
            if (!generar.Enabled) return;
            try
            {
                ServicioArchivos.Generar(Id);
                Cargar();
                mensaje.Text = "Archivos archivados. Las versiones anteriores se conservan; el contenido idéntico no se duplica.";
            }
            catch (InvalidOperationException ex) { MostrarError(ex.Message); }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.TraceError("Generación de archivos {0}: {1}", Id, ex.GetType().Name);
                MostrarError("No fue posible archivar los documentos. Los archivos anteriores se conservan.");
            }
        }

        private void Cargar()
        {
            var lista = ServicioArchivos.Listar(Id);
            archivos.DataSource = lista.Select(f => new {
                Documento = f.Nombre, f.Origen, f.Estado,
                Formato = Path.GetExtension(f.Nombre).TrimStart('.').ToUpperInvariant(),
                Fecha = f.FechaUtc.HasValue ? f.FechaUtc.Value.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture) + " UTC" : "—",
                Tamano = f.Tamano.HasValue ? (f.Tamano.Value / 1024m).ToString("N1") + " KB" : "—", Url = f.Disponible ? Url(f.Id) : null
            });
            archivos.DataBind();
            zip.Visible = lista.Count > 0;
            zip.NavigateUrl = Url("todos");
        }

        private string Url(string archivo)
        { return ResolveUrl("~/GestionTributaria/ArchivosServicio.aspx?idServicio=" + Id + "&descargar=" + HttpUtility.UrlEncode(archivo)); }

        private void MostrarError(string texto)
        { mensaje.Text = HttpUtility.HtmlEncode(texto); mensaje.CssClass = "text-danger"; }

        private void Enviar(byte[] bytes, string nombre)
        {
            Response.Clear();
            Response.ContentType = MimeMapping.GetMimeMapping(nombre);
            Response.Cache.SetCacheability(HttpCacheability.NoCache);
            Response.Cache.SetNoStore();
            string seguro = System.Text.RegularExpressions.Regex.Replace(Path.GetFileName(nombre), "[^a-zA-Z0-9._ -]", "_");
            Response.AddHeader("Content-Disposition", "attachment; filename=\"" + seguro + "\"; filename*=UTF-8''" + Uri.EscapeDataString(Path.GetFileName(nombre)));
            Response.AddHeader("X-Content-Type-Options", "nosniff");
            Response.BinaryWrite(bytes);
            Context.ApplicationInstance.CompleteRequest();
        }

        protected override void Render(HtmlTextWriter writer)
        { if (Request.QueryString["descargar"] == null || Response.ContentType == "text/html") base.Render(writer); }
    }
}
