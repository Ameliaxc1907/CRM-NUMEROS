using System;
using System.Globalization;
using System.Linq;
using System.Web;
using System.Web.UI;
using System.Web.UI.HtmlControls;
using System.Web.UI.WebControls;
using AspxMvc.GestionTributaria;

namespace AspxMvc.Controls
{
    public class BorradoresDeclaracionPanel : UserControl
    {
        protected Panel borradores, carga, revision;
        protected Label contexto, estado, mensaje;
        protected PlaceHolder lanzador, contenido;
        protected HtmlGenericControl distribucion;
        protected HtmlInputHidden modalAbierto;
        protected DropDownList periodo, version, respuesta;
        protected FileUpload archivo;
        protected Repeater periodos;
        protected TextBox motivo, fechaPrevista;

        public int VentaId
        {
            get { return (int?)ViewState["VentaBorradorId"] ?? 0; }
            set { ViewState["VentaBorradorId"] = value; }
        }
        public bool DesdeAnalisis { get; set; }
        public event EventHandler RespuestaRegistrada;

        public void Abrir(int ventaId)
        {
            if (VentaId != ventaId)
            {
                motivo.Text = fechaPrevista.Text = string.Empty;
                version.ClearSelection();
                respuesta.ClearSelection();
            }
            VentaId = ventaId;
            modalAbierto.Value = "1";
        }

        private int UsuarioId
        {
            get { return int.TryParse(Convert.ToString(Session["userId"]), out int usuario) ? usuario : 0; }
        }

        protected override void OnInit(EventArgs e)
        {
            Page.ViewStateUserKey = Session.SessionID;
            var hojaEstilos = new HtmlLink { Href = ResolveUrl("~/Content/borradores-declaracion.css") };
            hojaEstilos.Attributes["rel"] = "stylesheet";
            Page.Header.Controls.Add(hojaEstilos);
            var script = new HtmlGenericControl("script");
            script.Attributes["src"] = ResolveUrl("~/Scripts/borradores-declaracion.js");
            script.Attributes["defer"] = "defer";
            Page.Header.Controls.Add(script);
            base.OnInit(e);
        }

        protected override void OnPreRender(EventArgs e)
        {
            var vista = DesdeAnalisis || modalAbierto.Value == "1"
                ? BorradoresDeclaracion.Consultar(VentaId, UsuarioId, DesdeAnalisis) : null;
            bool mostrarErrorAcceso = vista == null && !DesdeAnalisis && VentaId > 0 && modalAbierto.Value == "1";
            borradores.Visible = vista != null || mostrarErrorAcceso;
            borradores.Attributes["data-draft-sale"] = VentaId.ToString(CultureInfo.InvariantCulture);
            lanzador.Visible = DesdeAnalisis && vista != null;
            contenido.Visible = vista != null;
            if (mostrarErrorAcceso)
            {
                mensaje.Text = "No tiene acceso a los borradores de esta venta.";
                mensaje.CssClass = "declaration-drafts-feedback text-danger";
            }
            if (vista != null)
            {
                string proceso = string.IsNullOrWhiteSpace(vista.Venta.proceso)
                    ? "Venta #" + VentaId : "Proceso " + vista.Venta.proceso.Trim();
                contexto.Text = HttpUtility.HtmlEncode((vista.Categoria == "IVA" ? "Declaración IVA" : "Declaración Renta") + " · " + proceso);
                int totalPeriodos = vista.Periodos.Count(p => p.Registrado);
                estado.Text = totalPeriodos == 0 ? "La venta requiere un período válido antes de poder gestionar el borrador."
                    : totalPeriodos > 1 ? BorradoresDeclaracion.DescripcionEstado(vista.Estado) : string.Empty;
                periodo.Items.Clear();
                foreach (var actual in vista.Periodos.Where(p => p.AdmiteEnvio))
                    periodo.Items.Add(new ListItem(BorradoresDeclaracion.NombrePeriodo(actual.Codigo) +
                        (actual.Vigente == null ? " · primer borrador" : " · enviar corrección"),
                        Clave(actual.Codigo, actual.Vigente?.Id ?? 0)));
                carga.Visible = DesdeAnalisis && periodo.Items.Count > 0;

                periodos.DataSource = vista.Periodos;
                periodos.DataBind();

                string seleccionVersion = version.SelectedValue;
                string seleccionRespuesta = respuesta.SelectedValue;
                version.Items.Clear();
                if (!DesdeAnalisis && vista.PuedeResponder)
                    foreach (var actual in vista.Periodos.Where(p => p.AdmiteRespuesta))
                        version.Items.Add(new ListItem(BorradoresDeclaracion.NombrePeriodo(actual.Codigo)
                            + " · versión " + actual.Vigente.Version,
                            Clave(actual.Vigente.Id, actual.UltimaRespuesta?.Id ?? 0)));
                revision.Visible = version.Items.Count > 0;
                distribucion.Attributes["class"] = "declaration-drafts-layout"
                    + (carga.Visible || revision.Visible ? " declaration-drafts-layout--actions" : string.Empty);
                if (revision.Visible)
                {
                    if (version.Items.FindByValue(seleccionVersion) != null)
                        version.SelectedValue = seleccionVersion;
                    LeerClave(version.SelectedValue, out int documentoId, out _);
                    var vigente = vista.Periodos.Single(p => p.Vigente?.Id == documentoId);
                    respuesta.Items.Clear();
                    respuesta.Items.Add(new ListItem("Seleccione una respuesta", ""));
                    respuesta.Items.Add(new ListItem("Solicitar cambios", BorradoresDeclaracion.EstadoEnCorreccion));
                    if (vigente.Estado != BorradoresDeclaracion.EstadoAplazada)
                        respuesta.Items.Add(new ListItem("Aplazar presentación", BorradoresDeclaracion.EstadoAplazada));
                    respuesta.Items.Add(new ListItem("Autorizar presentación", BorradoresDeclaracion.EstadoAutorizada));
                    if (respuesta.Items.FindByValue(seleccionRespuesta) != null)
                        respuesta.SelectedValue = seleccionRespuesta;
                }
            }
            base.OnPreRender(e);
        }

        protected void Enviar_Click(object sender, EventArgs e)
        {
            if (!DesdeAnalisis)
                return;

            Ejecutar(() =>
            {
                if (!LeerClave(periodo.SelectedValue, out int valor, out int documentoBase) || !archivo.HasFile
                    || archivo.PostedFile.ContentLength > BorradoresDeclaracion.LimitePdf)
                    throw new InvalidOperationException("Seleccione el período y un PDF de hasta 8 MB.");
                BorradoresDeclaracion.Enviar(VentaId, UsuarioId, valor, documentoBase, archivo.FileName, archivo.FileBytes);
            }, "Borrador enviado al vendedor responsable.");
        }

        protected void Responder_Click(object sender, EventArgs e)
        {
            if (DesdeAnalisis)
                return;

            bool registrada = Ejecutar(() =>
            {
                if (!LeerClave(version.SelectedValue, out int documentoId, out int respuestaAnterior))
                    throw new InvalidOperationException("Seleccione la versión revisada por el cliente.");
                DateTime? fecha = null;
                if (respuesta.SelectedValue == BorradoresDeclaracion.EstadoAplazada && !string.IsNullOrWhiteSpace(fechaPrevista.Text))
                {
                    if (!DateTime.TryParseExact(fechaPrevista.Text, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime prevista))
                        throw new InvalidOperationException("Ingrese una fecha prevista válida.");
                    fecha = prevista;
                }
                BorradoresDeclaracion.RegistrarRespuesta(VentaId, UsuarioId, documentoId, respuestaAnterior, respuesta.SelectedValue, motivo.Text, fecha);
                motivo.Text = fechaPrevista.Text = string.Empty;
                respuesta.ClearSelection();
            }, "Respuesta del cliente registrada.");
            if (registrada)
                RespuestaRegistrada?.Invoke(this, EventArgs.Empty);
        }

        protected string TituloPeriodo(object codigo, object registrado)
        {
            return BorradoresDeclaracion.NombrePeriodo(Convert.ToInt32(codigo))
                + (Convert.ToBoolean(registrado) ? string.Empty : " · período anterior");
        }

        protected string TextoEstado(object valor)
        {
            return BorradoresDeclaracion.DescripcionEstado(Convert.ToString(valor));
        }

        protected string UrlPdf(object id)
        {
            return ResolveUrl("~/GestionTributaria/BorradorDeclaracionPdf.ashx?venta=" + VentaId + "&documento=" + id);
        }

        private static string Clave(int id, int relacionado)
        {
            return id.ToString(CultureInfo.InvariantCulture) + ":" + relacionado.ToString(CultureInfo.InvariantCulture);
        }

        private static bool LeerClave(string clave, out int id, out int relacionado)
        {
            id = relacionado = 0;
            string[] partes = clave.Split(':');
            return partes.Length == 2 && int.TryParse(partes[0], out id) && int.TryParse(partes[1], out relacionado);
        }

        private bool Ejecutar(Action accion, string exito)
        {
            modalAbierto.Value = "1";
            try
            {
                accion();
                mensaje.Text = exito;
                mensaje.CssClass = "declaration-drafts-feedback text-success";
                return true;
            }
            catch (InvalidOperationException ex)
            {
                mensaje.Text = HttpUtility.HtmlEncode(ex.Message);
                mensaje.CssClass = "declaration-drafts-feedback text-danger";
            }
            catch (Exception ex) when (ex is System.Data.SqlClient.SqlException
                || ex is System.Data.Entity.Infrastructure.DbUpdateException)
            {
                System.Diagnostics.Trace.TraceError("Gestión del borrador para venta {0}: {1}", VentaId, ex.GetBaseException().GetType().Name);
                mensaje.Text = "No se pudo registrar la gestión. Intente nuevamente.";
                mensaje.CssClass = "declaration-drafts-feedback text-danger";
            }
            return false;
        }
    }
}
