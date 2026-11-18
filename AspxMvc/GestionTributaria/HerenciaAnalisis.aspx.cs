using System;
using System.Linq;
using System.Web;
using System.Web.UI;

namespace AspxMvc.GestionTributaria
{
    public partial class HerenciaAnalisis : System.Web.UI.Page
    {
        private bool puedeEditar;
        private string beneficiarioNombre = "", beneficiarioId = "";
        protected int IdClienteServicio
        {
            get { int id; return int.TryParse(Request.QueryString["idServicio"] ?? Convert.ToString(Session["IdServicio"]), out id) ? id : 0; }
        }
        private int UsuarioId { get { return Convert.ToInt32(Session["userId"]); } }

        protected override void OnInit(EventArgs e)
        {
            ViewStateUserKey = Session.SessionID;
            base.OnInit(e);
        }

        protected void Page_Load(object sender, EventArgs e)
        {
            if (Session["userId"] == null)
            { Response.Redirect("~/PaginasUsuarios/IngresoSistema.aspx"); return; }
            btnGuardar.Enabled = btnFinalizar.Enabled = false;
            try
            {
                using (var db = new Datos.DB_9AE444_facturacionAvEntities())
                {
                    var venta = db.GTCLIENTESSERVICIOS.FirstOrDefault(v => v.sec == IdClienteServicio);
                    if (venta == null) throw new InvalidOperationException("No se encontró la venta del servicio.");
                    if (string.Equals((venta.estado ?? "").Trim(), "COTIZACION", StringComparison.OrdinalIgnoreCase) ||
                        string.Equals((venta.estado ?? "").Trim(), "ELIMINADO", StringComparison.OrdinalIgnoreCase))
                        throw new InvalidOperationException("La gestión de Herencias requiere una venta generada y disponible en Análisis.");
                    var servicio = db.GTSERVICIOS.FirstOrDefault(s => s.idServicio == venta.idServicio);
                    if (!HerenciaStore.EsHerencia(venta.idServicio ?? 0, servicio == null ? "" : servicio.descripcion))
                        throw new InvalidOperationException("Esta venta no corresponde a Declaración de Herencias.");
                    int tipo; int.TryParse(Convert.ToString(Session["tipouser"]), out tipo);
                    bool global = tipo == 1 || tipo == 7 || tipo == 13;
                    if (!global && tipo != 4 && tipo != 10) throw new InvalidOperationException("Su perfil no tiene acceso al análisis de Herencias.");
                    if (!global && venta.asignacionUsuario != UsuarioId)
                        throw new InvalidOperationException("Ingrese a esta gestión desde la bandeja de Análisis con el analista asignado.");
                    int clienteParam;
                    if (int.TryParse(Request.QueryString["idCli"], out clienteParam) && clienteParam != venta.idCliente)
                        throw new InvalidOperationException("El cliente no corresponde a esta venta.");
                    var cliente = db.CLIENTES.FirstOrDefault(c => c.codCliente == venta.idCliente);
                    beneficiarioNombre = cliente == null ? "" : cliente.nombreRazonSocial;
                    beneficiarioId = cliente == null ? "" : cliente.numeroIdentificacion;
                    lblCliente.Text = HttpUtility.HtmlEncode(cliente == null ? "Cliente" : cliente.nombreRazonSocial);
                    lblRuc.Text = HttpUtility.HtmlEncode(cliente == null ? "" : cliente.numeroIdentificacion);
                    lblVenta.Text = IdClienteServicio.ToString();
                    puedeEditar = venta.estadoProceso == 2 || venta.estadoProceso == 6;
                    hfSoloLectura.Value = puedeEditar ? "0" : "1";
                    lblEstado.Text = venta.estadoProceso == 1 ? "Caso finalizado" : "Pendiente de declaración en el SRI";
                    if (!IsPostBack)
                    {
                        HerenciaDocumento doc; string error;
                        if (!HerenciaStore.Cargar(IdClienteServicio, out doc, out error))
                        { Mensaje(error, false); return; }
                        doc = doc ?? new HerenciaDocumento { VersionFlujo = 2 };
                        if (!doc.Datos.ContainsKey("InformarValores")) doc.Datos["InformarValores"] = "SI";
                        if (!doc.Datos.ContainsKey("TipoDeclaracion")) doc.Datos["TipoDeclaracion"] = "ORIGINAL";
                        PrecargarBeneficiario(doc);
                        try { HerenciaStore.RecalcularYValidar(doc, false); }
                        catch (InvalidOperationException ex) { Mensaje("Revise el borrador: " + ex.Message, false); }
                        hfDocumento.Value = HerenciaStore.Serializador().Serialize(doc);
                        lblEstado.Text = venta.estadoProceso == 1 ? "Caso finalizado" : doc.DeclaradoSri ? "Declaración SRI registrada; pendiente de finalizar" : "Pendiente de declaración en el SRI";
                    }
                    // Revalidar en cada envío: no sobrescribir información si no pudo recuperarse de SQL.
                    else
                    {
                        HerenciaDocumento anterior; string error;
                        if (!HerenciaStore.Cargar(IdClienteServicio, out anterior, out error))
                        { puedeEditar = false; Mensaje(error, false); return; }
                    }
                    btnGuardar.Enabled = btnFinalizar.Enabled = puedeEditar;
                }
            }
            catch (InvalidOperationException ex) { puedeEditar = false; Mensaje(ex.Message, false); }
            catch (Exception) { puedeEditar = false; Mensaje("No fue posible cargar la gestión de Herencias. Revise la conexión del sistema.", false); }
            finally
            {
                hfConfiguracion.Value = HerenciaStore.Serializador().Serialize(new {
                    Campos = HerenciaStore.CamposDatos, Tablas = HerenciaStore.Tablas, Tarifas = HerenciaStore.Tarifas.ToDictionary(t => t.Key.ToString(), t => t.Value),
                    Beneficiario = new { Nombres = beneficiarioNombre, Identificacion = beneficiarioId }
                });
            }
        }

        protected void btnGuardar_Click(object sender, EventArgs e) { Guardar(false); }
        protected void btnFinalizar_Click(object sender, EventArgs e) { Guardar(true); }

        private void Guardar(bool finalizar)
        {
            if (!puedeEditar) { Mensaje("La gestión no está disponible para edición.", false); return; }
            try
            {
                var doc = HerenciaStore.Serializador().Deserialize<HerenciaDocumento>(hfDocumento.Value);
                if (doc == null) throw new InvalidOperationException("Información incompleta.");
                PrecargarBeneficiario(doc);
                HerenciaStore.RecalcularYValidar(doc, finalizar);
                string error;
                if (!HerenciaStore.Guardar(IdClienteServicio, UsuarioId, doc, out error))
                { Mensaje(error, false); return; }
                hfDocumento.Value = HerenciaStore.Serializador().Serialize(doc);
                if (finalizar)
                {
                    ServicioArchivos.Generar(IdClienteServicio);
                    if (!VentasFlujoService.FinalizarVenta(IdClienteServicio, UsuarioId))
                    { Mensaje("El avance quedó guardado, pero no fue posible finalizar el proceso.", false); return; }
                    btnGuardar.Enabled = btnFinalizar.Enabled = false; hfSoloLectura.Value = "1";
                    lblEstado.Text = "Caso finalizado";
                    Mensaje("Declaración SRI registrada. Caso finalizado y proceso avanzado. Redirigiendo a la bandeja de Análisis...", true);
                    string urlFlujo = ResolveUrl("~/GestionTributaria/PrincipalFlujo.aspx");
                    ScriptManager.RegisterStartupScript(this, GetType(), "finalizadoRedirect",
                        "alert('Declaración SRI registrada. Caso finalizado y proceso avanzado.'); window.location.href='" + urlFlujo + "';", true);
                }
                else
                {
                    lblEstado.Text = doc.DeclaradoSri ? "Declaración SRI registrada; pendiente de finalizar" : "Pendiente de declaración en el SRI";
                    Mensaje("Avance guardado. Puede salir y volver a esta gestión para continuar.", true);
                }
            }
            catch (InvalidOperationException ex) { Mensaje(ex.Message, false); }
            catch (ArgumentException) { Mensaje("Revise los datos ingresados antes de guardar.", false); }
            catch (Exception) { Mensaje("No se pudo completar la operación. La información guardada previamente se conserva; revise el estado antes de reintentar.", false); }
        }

        private void Mensaje(string texto, bool correcto)
        { lblMensaje.Text = HttpUtility.HtmlEncode(texto); lblMensaje.CssClass = correcto ? "alert alert-success" : "alert alert-danger"; }

        private void PrecargarBeneficiario(HerenciaDocumento doc)
        {
            if (doc.Datos == null) throw new InvalidOperationException("Información incompleta.");
            doc.Datos["BeneficiarioNombre"] = beneficiarioNombre ?? "";
            doc.Datos["BeneficiarioId"] = beneficiarioId ?? "";
        }
    }
}
