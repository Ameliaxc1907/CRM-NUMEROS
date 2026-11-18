using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Web;
using System.Web.Script.Serialization;
using System.Web.UI;

namespace AspxMvc.GestionTributaria
{
    public partial class LegalizacionDecimosAnalisis : Page
    {
        private bool puedeEditar;
        private string patrono = "", identificacion = "", representante = "", identificacionRep = "";
        protected int IdClienteServicio
        {
            get { int id; return int.TryParse(Request.QueryString["idServicio"], out id) ? id : 0; }
        }
        private int UsuarioId { get { return Convert.ToInt32(Session["userId"], CultureInfo.InvariantCulture); } }

        protected override void OnInit(EventArgs e)
        {
            if (Session != null) ViewStateUserKey = Session.SessionID;
            base.OnInit(e);
        }

        protected void Page_Load(object sender, EventArgs e)
        {
            if (Session["userId"] == null) { Response.Redirect("~/PaginasUsuarios/IngresoSistema.aspx"); return; }
            btnGuardar.Enabled = btnFinalizar.Enabled = false;
            if (IdClienteServicio <= 0) { Mensaje("Seleccione una venta de Legalización Décimos desde Análisis.", false); return; }
            try
            {
                using (var db = new Datos.DB_9AE444_facturacionAvEntities())
                {
                    var venta = db.GTCLIENTESSERVICIOS.FirstOrDefault(v => v.sec == IdClienteServicio);
                    if (venta == null) throw new InvalidOperationException("No se encontró el servicio solicitado.");
                    var servicio = db.GTSERVICIOS.FirstOrDefault(s => s.idServicio == venta.idServicio);
                    if (venta.idServicio != 82 || servicio == null ||
                        !string.Equals((servicio.descripcion ?? "").Trim(), "LEGALIZACION DECIMOS", StringComparison.OrdinalIgnoreCase))
                        throw new InvalidOperationException("Esta venta no corresponde a Legalización Décimos.");
                    if (string.Equals((venta.estado ?? "").Trim(), "COTIZACION", StringComparison.OrdinalIgnoreCase) ||
                        string.Equals((venta.estado ?? "").Trim(), "ELIMINADO", StringComparison.OrdinalIgnoreCase))
                        throw new InvalidOperationException("La gestión requiere una venta disponible en Análisis.");
                    int perfil; int.TryParse(Convert.ToString(Session["tipouser"]), out perfil);
                    bool global = perfil == 1 || perfil == 7 || perfil == 13;
                    if (!global && perfil != 4 && perfil != 10)
                        throw new InvalidOperationException("Su perfil no tiene acceso a esta gestión de Análisis.");
                    if (!global && venta.asignacionUsuario != UsuarioId)
                        throw new InvalidOperationException("Ingrese con el analista asignado a esta venta.");
                    int clienteParametro;
                    if (int.TryParse(Request.QueryString["idCli"], out clienteParametro) && clienteParametro != venta.idCliente)
                        throw new InvalidOperationException("El cliente no corresponde a esta venta.");

                    var cliente = db.CLIENTES.FirstOrDefault(c => c.codCliente == venta.idCliente);
                    if (cliente == null) throw new InvalidOperationException("No se encontró el cliente de esta venta.");
                    patrono = cliente.nombreRazonSocial ?? "";
                    identificacion = cliente.numeroIdentificacion ?? "";
                    representante = cliente.representante ?? "";
                    identificacionRep = cliente.identificacionRep ?? "";
                    lblCliente.Text = HttpUtility.HtmlEncode(patrono);
                    lblIdentificacion.Text = HttpUtility.HtmlEncode(identificacion);
                    lblProceso.Text = HttpUtility.HtmlEncode(venta.proceso ?? "");
                    lblServicio.Text = IdClienteServicio.ToString(CultureInfo.InvariantCulture);
                    puedeEditar = venta.estadoProceso == 2 || venta.estadoProceso == 6;
                    lblEstado.Text = venta.estadoProceso == 1 ? "Finalizado" : puedeEditar ? "En Análisis" : "Solo lectura";
                    lnkVolver.NavigateUrl = "~/GestionTributaria/PrincipalFlujo.aspx";

                    string error;
                    Dictionary<int, decimal> bases = LegalizacionDecimosStore.ObtenerBases(out error);
                    if (error != null) { puedeEditar = false; Mensaje(error, false); return; }
                    DecimosDocumento guardado;
                    if (!LegalizacionDecimosStore.Cargar(IdClienteServicio, out guardado, out error))
                    { puedeEditar = false; Mensaje(error, false); return; }

                    string claveIess = "", claveMrl = "";
                    try
                    {
                        var passwords = db.CLIENTEPASSWORD.Where(p => p.idCliente == venta.idCliente).ToList();
                        var passIess = passwords.FirstOrDefault(p => (p.Institucion ?? "").ToUpper().Contains("IESS"));
                        if (passIess == null)
                        {
                            // Si no tiene fila con nombre 'IESS', tomar la primera credencial registrada del cliente
                            passIess = passwords.FirstOrDefault();
                        }
                        if (passIess != null) claveIess = passIess.Password ?? "";
                        else if (!string.IsNullOrWhiteSpace(cliente.Password)) claveIess = cliente.Password;

                        var passMrl = passwords.FirstOrDefault(p => (p.Institucion ?? "").ToUpper().Contains("MINISTERIO") || (p.Institucion ?? "").ToUpper().Contains("TRABAJO") || (p.Institucion ?? "").ToUpper().Contains("SUT") || (p.Institucion ?? "").ToUpper().Contains("SALARIOS"));
                        if (passMrl != null) claveMrl = passMrl.Password ?? "";
                    }
                    catch { }

                    var serializador = Serializador();
                    hfConfiguracion.Value = serializador.Serialize(new {
                        CamposCuarto = LegalizacionDecimosStore.CamposCuarto,
                        CamposTercero = LegalizacionDecimosStore.CamposTercero,
                        CamposRdep = LegalizacionDecimosStore.CamposRdep,
                        Bases = bases.ToDictionary(p => p.Key.ToString(CultureInfo.InvariantCulture), p => p.Value),
                        Empleador = new {
                            Patrono = patrono,
                            Identificacion = identificacion,
                            Representante = representante,
                            IdentificacionRep = identificacionRep,
                            ClaveIess = claveIess,
                            ClaveMrl = claveMrl
                        }
                    });
                    if (!IsPostBack)
                    {
                        int anio;
                        if (guardado.Anio == 0)
                        {
                            if (int.TryParse((venta.anio ?? "").Trim(), out anio) && anio >= 1900 && anio <= 9999)
                                guardado.Anio = anio;
                            else
                                guardado.Anio = DateTime.Today.Year;
                        }
                        if (string.IsNullOrWhiteSpace(guardado.RegionCuarto))
                        {
                            guardado.RegionCuarto = "SIERRA";
                        }
                        hfDocumento.Value = serializador.Serialize(guardado);
                        hfPestana.Value = "trabajadores";
                    }
                    btnGuardar.Enabled = btnFinalizar.Enabled = puedeEditar;
                    hfSoloLectura.Value = puedeEditar ? "0" : "1";
                    hfNomina.Value = "[]";
                    btnImportarNomina.Enabled = puedeEditar;
                    if (puedeEditar)
                    {
                        try
                        {
                            hfNomina.Value = serializador.Serialize(NominaStore.ObtenerTrabajadoresParaCompartir(venta.idCliente.Value)
                                .Where(t => t.Identificacion.Length <= 50).ToList());
                        }
                        catch (Exception ex)
                        {
                            System.Diagnostics.Trace.TraceWarning("Décimos, trabajadores de Nómina: " + ex.GetType().Name);
                        }
                    }
                }
            }
            catch (InvalidOperationException ex) { Mensaje(ex.Message, false); }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.TraceWarning("Legalización Décimos: " + ex.GetType().Name + " - " + ex.Message);
                Mensaje("No fue posible cargar la gestión. Revise la conexión del sistema.", false);
            }
        }

        protected void btnGuardar_Click(object sender, EventArgs e) { Guardar(false); }
        protected void btnFinalizar_Click(object sender, EventArgs e) { Guardar(true); }

        protected void btnImportarNomina_Click(object sender, EventArgs e)
        {
            if (!puedeEditar) { Mensaje("La gestión no está disponible para edición.", false); return; }
            try
            {
                using (var db = new Datos.DB_9AE444_facturacionAvEntities())
                {
                    int servicioId = IdClienteServicio;
                    var venta = db.GTCLIENTESSERVICIOS.FirstOrDefault(v => v.sec == servicioId);
                    if (venta == null || venta.idServicio != 82 || !venta.idCliente.HasValue ||
                        (venta.estadoProceso != 2 && venta.estadoProceso != 6) ||
                        string.Equals(venta.estadoEliminado, "SI", StringComparison.OrdinalIgnoreCase))
                        throw new InvalidOperationException("La gestión ya no está disponible para importar trabajadores.");
                    var fuente = NominaStore.ObtenerTrabajadoresParaCompartir(venta.idCliente.Value)
                        .Where(t => t.Identificacion.Length <= 50).ToDictionary(t => t.Id);
                    var seleccion = (Request.Form.GetValues("nominaSeleccion") ?? new string[0])
                        .SelectMany(v => v.Split(',')).Select(v => { int id; return int.TryParse(v, out id) ? id : 0; })
                        .Where(id => id > 0).Distinct().ToList();
                    var doc = Serializador().Deserialize<DecimosDocumento>(hfDocumento.Value);
                    if (doc == null || doc.Trabajadores == null || doc.Trabajadores.Count > 1000)
                        throw new InvalidOperationException("El borrador está incompleto.");
                    var existentes = new HashSet<string>(doc.Trabajadores
                        .Where(t => t != null && !string.IsNullOrWhiteSpace(t.Identificacion))
                        .Select(t => t.Identificacion.Trim().ToUpperInvariant()), StringComparer.Ordinal);
                    int agregados = 0;
                    foreach (int id in seleccion)
                    {
                        NominaStore.IdentidadTrabajador t;
                        if (!fuente.TryGetValue(id, out t) || !existentes.Add(t.Identificacion.ToUpperInvariant())) continue;
                        if (doc.Trabajadores.Count >= 1000) break;
                        doc.Trabajadores.Add(new DecimosTrabajador { Id = Guid.NewGuid().ToString("D"),
                            Nombres = t.Nombres, Apellidos = t.Apellidos, Identificacion = t.Identificacion });
                        agregados++;
                    }
                    hfDocumento.Value = Serializador().Serialize(doc);
                    hfPestana.Value = "trabajadores";
                    if (agregados > 0) hfNominaPendiente.Value = "1";
                    Mensaje(agregados > 0
                        ? agregados + " trabajador(es) incorporado(s) al borrador. Guarde el borrador para conservarlos."
                        : "No se agregaron trabajadores: selección vacía, ya registrados o no disponibles.", agregados > 0);
                }
            }
            catch (InvalidOperationException ex) { Mensaje(ex.Message, false); }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.TraceWarning("Décimos, importar trabajadores: " + ex.GetType().Name);
                Mensaje("No se pudo consultar Nómina. El borrador de Décimos se conserva.", false);
            }
        }

        private void Guardar(bool finalizar)
        {
            if (!puedeEditar) { Mensaje("La venta no está disponible para edición en Análisis.", false); return; }
            try
            {
                DecimosDocumento documento = Serializador().Deserialize<DecimosDocumento>(hfDocumento.Value);
                if (documento == null) throw new InvalidOperationException("El borrador está incompleto.");
                // Solo se guardan complementos cuando el dato aún no existe en CLIENTES.
                if (!string.IsNullOrWhiteSpace(patrono)) documento.PatronoComplemento = "";
                if (!string.IsNullOrWhiteSpace(identificacion)) documento.IdentificacionComplemento = "";
                if (!string.IsNullOrWhiteSpace(representante)) documento.RepresentanteComplemento = "";
                if (!string.IsNullOrWhiteSpace(identificacionRep)) documento.IdentificacionRepComplemento = "";
                if (finalizar && (string.IsNullOrWhiteSpace(patrono + documento.PatronoComplemento) ||
                    string.IsNullOrWhiteSpace(identificacion + documento.IdentificacionComplemento) ||
                    string.IsNullOrWhiteSpace(representante + documento.RepresentanteComplemento) ||
                    string.IsNullOrWhiteSpace(identificacionRep + documento.IdentificacionRepComplemento)))
                    throw new InvalidOperationException("Complete los datos del empleador y representante antes de finalizar.");
                string error;
                if (!LegalizacionDecimosStore.Guardar(IdClienteServicio, UsuarioId, documento, finalizar, out error))
                { Mensaje(error, false); return; }

                if (!string.IsNullOrWhiteSpace(documento.ClaveMrlComplemento) || !string.IsNullOrWhiteSpace(documento.ClaveIessComplemento))
                {
                    try
                    {
                        using (var db = new Datos.DB_9AE444_facturacionAvEntities())
                        {
                            var venta = db.GTCLIENTESSERVICIOS.FirstOrDefault(v => v.sec == IdClienteServicio);
                            if (venta != null && venta.idCliente.HasValue)
                            {
                                int idCli = venta.idCliente.Value;
                                if (!string.IsNullOrWhiteSpace(documento.ClaveMrlComplemento))
                                {
                                    var cp = db.CLIENTEPASSWORD.FirstOrDefault(p => p.idCliente == idCli &&
                                        ((p.Institucion ?? "").ToUpper().Contains("MINISTERIO") || (p.Institucion ?? "").ToUpper().Contains("TRABAJO") || (p.Institucion ?? "").ToUpper().Contains("SUT") || (p.Institucion ?? "").ToUpper().Contains("SALARIOS")));
                                    if (cp == null)
                                    {
                                        db.CLIENTEPASSWORD.Add(new Datos.CLIENTEPASSWORD
                                        {
                                            idCliente = idCli,
                                            Institucion = "Ministerio de trabajo",
                                            NombreUsuario = identificacion,
                                            Password = documento.ClaveMrlComplemento.Trim()
                                        });
                                    }
                                    else
                                    {
                                        cp.Password = documento.ClaveMrlComplemento.Trim();
                                    }
                                }
                                if (!string.IsNullOrWhiteSpace(documento.ClaveIessComplemento))
                                {
                                    var cp = db.CLIENTEPASSWORD.FirstOrDefault(p => p.idCliente == idCli &&
                                        (p.Institucion ?? "").ToUpper().Contains("IESS"));
                                    if (cp == null)
                                    {
                                        db.CLIENTEPASSWORD.Add(new Datos.CLIENTEPASSWORD
                                        {
                                            idCliente = idCli,
                                            Institucion = "IESS Patronal",
                                            NombreUsuario = identificacion,
                                            Password = documento.ClaveIessComplemento.Trim()
                                        });
                                    }
                                    else
                                    {
                                        cp.Password = documento.ClaveIessComplemento.Trim();
                                    }
                                }
                                db.SaveChanges();
                            }
                        }
                    }
                    catch { }
                }

                DecimosDocumento comprobado;
                if (!LegalizacionDecimosStore.Cargar(IdClienteServicio, out comprobado, out error) ||
                    comprobado.Revision != documento.Revision || comprobado.Trabajadores.Count != documento.Trabajadores.Count)
                { Mensaje("El borrador fue enviado a guardar, pero no se pudo comprobar su lectura. Revise el caso antes de continuar.", false); return; }
                hfDocumento.Value = Serializador().Serialize(comprobado);
                hfNominaPendiente.Value = "0";
                if (finalizar)
                {
                    ServicioArchivos.Generar(IdClienteServicio);
                    if (!VentasFlujoService.FinalizarVenta(IdClienteServicio, UsuarioId))
                    { Mensaje("El borrador quedó guardado, pero no se pudo finalizar el proceso.", false); return; }
                    btnGuardar.Enabled = btnFinalizar.Enabled = false;
                    hfSoloLectura.Value = "1";
                    lblEstado.Text = "Finalizado";
                    Mensaje("Gestión guardada y servicio finalizado en el flujo de Análisis.", true);
                }
                else Mensaje("Borrador guardado. Puede volver y continuar más tarde.", true);
            }
            catch (InvalidOperationException ex) { Mensaje(ex.Message, false); }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.TraceWarning("Legalización Décimos: " + ex.GetType().Name + " - " + ex.Message);
                Mensaje("No se pudo completar la operación. El borrador anterior se conserva.", false);
            }
        }

        private static JavaScriptSerializer Serializador() { return new JavaScriptSerializer { MaxJsonLength = 2097152 }; }
        private void Mensaje(string texto, bool correcto)
        {
            lblMensaje.Text = HttpUtility.HtmlEncode(texto ?? "");
            lblMensaje.CssClass = correcto ? "ld-alert ld-alert--ok" : "ld-alert ld-alert--error";
        }
    }
}
