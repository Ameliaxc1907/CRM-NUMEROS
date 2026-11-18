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
        private int Id { get { int id; return int.TryParse(Request.QueryString["idServicio"], out id) ? id : 0; } }

        protected override void OnInit(EventArgs e)
        {
            ViewStateUserKey = Session.SessionID;
            base.OnInit(e);
        }

        protected void Page_Load(object sender, EventArgs e)
        {
            generar.Enabled = zip.Visible = false;
            try
            {
                var caso = ServicioArchivos.ValidarAcceso(Id);
                encabezado.Text = "<p><strong>" + HttpUtility.HtmlEncode(caso.Servicio) + "</strong> · " +
                    HttpUtility.HtmlEncode(caso.Cliente) + " · Venta " + Id + (caso.Finalizado ? " · Finalizado" : " · En gestión") + "</p>";
                if (Request.QueryString["descargar"] != null)
                {
                    string nombre = Request.QueryString["descargar"];
                    byte[] bytes = nombre == "todos" ? ServicioArchivos.CrearZip(Id) : ServicioArchivos.Leer(Id, nombre);
                    Enviar(bytes, nombre == "todos" ? "Archivos_servicio_" + Id + ".zip" : nombre);
                    return;
                }
                generar.Enabled = true;
                if (!IsPostBack) Cargar();
            }
            catch (InvalidOperationException ex) { MostrarError(ex.Message); }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.TraceError("Archivos del servicio {0}: {1}", Id, ex.GetType().Name);
                MostrarError("No se pudieron consultar los archivos del servicio. Intente nuevamente.");
            }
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
                Documento = Path.GetFileNameWithoutExtension(f.Name).Substring(0, Path.GetFileNameWithoutExtension(f.Name).Length - 65).Replace('_', ' '),
                Formato = f.Extension.TrimStart('.').ToUpperInvariant(),
                Fecha = f.CreationTimeUtc.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture) + " UTC",
                Tamano = (f.Length / 1024m).ToString("N1") + " KB", Url = Url(f.Name)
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
            Response.ContentType = nombre.EndsWith(".zip", StringComparison.Ordinal) ? "application/zip" :
                nombre.EndsWith(".pdf", StringComparison.Ordinal) ? "application/pdf" : "application/xml";
            Response.Cache.SetCacheability(HttpCacheability.NoCache);
            Response.Cache.SetNoStore();
            Response.AddHeader("Content-Disposition", "attachment; filename=\"" + nombre + "\"");
            Response.AddHeader("X-Content-Type-Options", "nosniff");
            Response.BinaryWrite(bytes);
            Context.ApplicationInstance.CompleteRequest();
        }

        protected override void Render(HtmlTextWriter writer)
        { if (Request.QueryString["descargar"] == null || Response.ContentType == "text/html") base.Render(writer); }
    }
}
