using System;
using System.Collections.Generic;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace AspxMvc.Clases
{
    #region 1. Usuario Admin

    /// <summary>
    /// Respuesta de búsqueda de usuario administrativo por identificación:
    /// GET /api/usuarios-admin/buscar-id?valor={identificacion}
    /// </summary>
    public class UsuarioAdminDto
    {
        [JsonProperty("idUsuario")]
        public int IdUsuario { get; set; }

        [JsonProperty("nombres")]
        public string Nombres { get; set; }

        [JsonProperty("apellidos")]
        public string Apellidos { get; set; }

        [JsonProperty("identificacion")]
        public string Identificacion { get; set; }

        [JsonProperty("correo")]
        public string Correo { get; set; }
    }

    #endregion

    #region 2. Saldo e Historial de Documentos

    /// <summary>
    /// Respuesta de consulta de saldo e historial de recargas de documentos:
    /// GET /api/documentos/compra?idUsuario={id}
    /// </summary>
    public class ConsultaSaldoHistorialResponse
    {
        public ConsultaSaldoHistorialResponse()
        {
            Historial = new List<HistorialRecargaItem>();
        }

        [JsonProperty("idUsuario")]
        public int IdUsuario { get; set; }

        [JsonProperty("saldoDocumentos")]
        public int SaldoDocumentos { get; set; }

        [JsonProperty("fechaUltimaRecargaDocumentos")]
        public DateTime? FechaUltimaRecargaDocumentos { get; set; }

        [JsonProperty("historial")]
        public List<HistorialRecargaItem> Historial { get; set; }
    }

    /// <summary>
    /// Detalle individual del historial de compras/recargas documentales.
    /// </summary>
    public class HistorialRecargaItem
    {
        [JsonProperty("id")]
        public string Id { get; set; }

        [JsonProperty("fecha")]
        public DateTime? Fecha { get; set; }

        [JsonProperty("documentos")]
        public int Documentos { get; set; }

        [JsonProperty("montoTotal")]
        public decimal MontoTotal { get; set; }

        [JsonProperty("estado")]
        public string Estado { get; set; }

        [JsonProperty("descripcion")]
        public string Descripcion { get; set; }

        [JsonProperty("reference")]
        public string Reference { get; set; }

        [JsonProperty("authorizationCode")]
        public string AuthorizationCode { get; set; }

        [JsonProperty("customValue")]
        public string CustomValue { get; set; }

        [JsonProperty("formaPago")]
        public string FormaPago { get; set; }

        [JsonProperty("emailDestino")]
        public string EmailDestino { get; set; }

        [JsonProperty("saldoAplicado")]
        public bool SaldoAplicado { get; set; }

        [JsonProperty("esIlimitado")]
        public bool EsIlimitado { get; set; }

        [JsonProperty("esPermanente")]
        public bool EsPermanente { get; set; }

        [JsonProperty("codFactura")]
        public int? CodFactura { get; set; }

        [JsonProperty("numeroFactura")]
        public string NumeroFactura { get; set; }
    }

    #endregion

    #region 3. Solicitud de Firma Electrónica

    /// <summary>
    /// Payload para registro de emisión de firma electrónica:
    /// POST /api/mobile/e-rubrica/solicitudes/transferencia-numeros-one
    /// </summary>
    public class SolicitudFirmaRequest
    {
        // --- Parámetros de la firma ---
        [JsonProperty("solFormatoFirma")]
        public string SolFormatoFirma { get; set; }

        [JsonProperty("solVigencia")]
        public string SolVigencia { get; set; }

        [JsonProperty("solTipoPersona")]
        public string SolTipoPersona { get; set; }

        [JsonProperty("solTipoIdentificacion")]
        public string SolTipoIdentificacion { get; set; }

        // --- Datos del solicitante ---
        [JsonProperty("solIdentificacion")]
        public string SolIdentificacion { get; set; }

        [JsonProperty("solCodigoDactilar")]
        public string SolCodigoDactilar { get; set; }

        [JsonProperty("solTieneRuc")]
        public bool? SolTieneRuc { get; set; }

        [JsonProperty("solNroRuc")]
        public string SolNroRuc { get; set; }

        [JsonProperty("solNombres")]
        public string SolNombres { get; set; }

        [JsonProperty("solPrimerApellido")]
        public string SolPrimerApellido { get; set; }

        [JsonProperty("solSegundoApellido")]
        public string SolSegundoApellido { get; set; }

        [JsonProperty("solFechaNacimiento")]
        public string SolFechaNacimiento { get; set; }

        [JsonProperty("solSexo")]
        public string SolSexo { get; set; }

        [JsonProperty("solNacionalidad")]
        public string SolNacionalidad { get; set; }

        // --- Contacto y Domicilio ---
        [JsonProperty("solTelefono1")]
        public string SolTelefono1 { get; set; }

        [JsonProperty("solTelefono2")]
        public string SolTelefono2 { get; set; }

        [JsonProperty("solCorreo1")]
        public string SolCorreo1 { get; set; }

        [JsonProperty("solCorreo2")]
        public string SolCorreo2 { get; set; }

        [JsonProperty("solProvincia")]
        public string SolProvincia { get; set; }

        [JsonProperty("solCanton")]
        public string SolCanton { get; set; }

        [JsonProperty("solDireccion")]
        public string SolDireccion { get; set; }

        [JsonProperty("solReason")]
        public string SolReason { get; set; }

        // --- Representación legal / Empresa (opcionales según tipo) ---
        [JsonProperty("solCompanyName")]
        public string SolCompanyName { get; set; }

        [JsonProperty("solDepartment")]
        public string SolDepartment { get; set; }

        [JsonProperty("solPosition")]
        public string SolPosition { get; set; }

        [JsonProperty("solIdentificationTypeManager")]
        public string SolIdentificationTypeManager { get; set; }

        [JsonProperty("solIdentificationManager")]
        public string SolIdentificationManager { get; set; }

        [JsonProperty("solNamesManager")]
        public string SolNamesManager { get; set; }

        [JsonProperty("solLastNameManager")]
        public string SolLastNameManager { get; set; }

        // --- Documentos y Biometría en Base64 ---
        [JsonProperty("cedulaFrontalBase64")]
        public string CedulaFrontalBase64 { get; set; }

        [JsonProperty("cedulaPosteriorBase64")]
        public string CedulaPosteriorBase64 { get; set; }

        [JsonProperty("selfieCedulaBase64")]
        public string SelfieCedulaBase64 { get; set; }

        [JsonProperty("videoAceptacionBase64")]
        public string VideoAceptacionBase64 { get; set; }

        [JsonProperty("rucFileBase64")]
        public string RucFileBase64 { get; set; }

        [JsonProperty("nombramientoBase64")]
        public string NombramientoBase64 { get; set; }

        [JsonProperty("constitucionBase64")]
        public string ConstitucionBase64 { get; set; }

        [JsonProperty("cedulaRepresentanteBase64")]
        public string CedulaRepresentanteBase64 { get; set; }

        [JsonProperty("autorizacionBase64")]
        public string AutorizacionBase64 { get; set; }

        [JsonProperty("aceptacionNombramientoBase64")]
        public string AceptacionNombramientoBase64 { get; set; }

        [JsonProperty("archivoAdicionalBase64")]
        public string ArchivoAdicionalBase64 { get; set; }
    }

    #endregion

    #region 4. Respuesta Registro de Firma

    /// <summary>
    /// Respuesta recibida tras registrar la solicitud de firma:
    /// POST /api/mobile/e-rubrica/solicitudes/transferencia-numeros-one
    /// </summary>
    public class SolicitudFirmaResponse
    {
        [JsonProperty("solicitudId")]
        public int SolicitudId { get; set; }

        [JsonProperty("idReporte")]
        public int? IdReporte { get; set; }

        [JsonProperty("idUsuario")]
        public int IdUsuario { get; set; }

        [JsonProperty("status")]
        public string Status { get; set; }

        [JsonProperty("subtotal")]
        public decimal Subtotal { get; set; }

        [JsonProperty("iva")]
        public decimal Iva { get; set; }

        [JsonProperty("total")]
        public decimal Total { get; set; }

        [JsonProperty("message")]
        public string Message { get; set; }
    }

    #endregion

    #region 5. Estado de Pago de Firma

    /// <summary>
    /// Respuesta de consulta de estado del pago de la firma:
    /// GET /api/mobile/e-rubrica/solicitudes/{id}/estado-pago?idUsuario={idUsuario}
    /// </summary>
    public class SolicitudFirmaEstadoPagoResponse
    {
        [JsonProperty("solicitudId")]
        public int SolicitudId { get; set; }

        [JsonProperty("idUsuario")]
        public int IdUsuario { get; set; }

        [JsonProperty("idReporte")]
        public int? IdReporte { get; set; }

        [JsonProperty("estado")]
        public string Estado { get; set; }

        [JsonProperty("pagoAprobado")]
        public bool PagoAprobado { get; set; }

        [JsonProperty("estadoBackOffice")]
        public string EstadoBackOffice { get; set; }

        [JsonProperty("fechaSolicitud")]
        public DateTime? FechaSolicitud { get; set; }

        [JsonProperty("fechaPago")]
        public DateTime? FechaPago { get; set; }

        [JsonProperty("mensaje")]
        public string Mensaje { get; set; }
    }

    #endregion

    #region 6. Formas de Pago

    /// <summary>
    /// Modelo para el catálogo de formas de pago:
    /// GET /api/Facturas/formas-pago
    /// </summary>
    public class EfactFormaPagoDto
    {
        [JsonProperty("codigo")]
        public string Codigo { get; set; }

        [JsonProperty("descripcion")]
        public string Descripcion { get; set; }

        public static readonly List<EfactFormaPagoDto> CatalogoEstandar = new List<EfactFormaPagoDto>
        {
            new EfactFormaPagoDto { Codigo = "01", Descripcion = "01 — Sin utilización del sistema financiero" },
            new EfactFormaPagoDto { Codigo = "15", Descripcion = "15 — Compensación de deudas" },
            new EfactFormaPagoDto { Codigo = "16", Descripcion = "16 — Tarjeta de débito" },
            new EfactFormaPagoDto { Codigo = "17", Descripcion = "17 — Dinero electrónico" },
            new EfactFormaPagoDto { Codigo = "18", Descripcion = "18 — Tarjeta prepago" },
            new EfactFormaPagoDto { Codigo = "19", Descripcion = "19 — Tarjeta de crédito" },
            new EfactFormaPagoDto { Codigo = "20", Descripcion = "20 — Otros con utilización del sistema financiero" },
            new EfactFormaPagoDto { Codigo = "21", Descripcion = "21 — Endoso de títulos" }
        };
    }

    #endregion

    #region 5. Estado de Factura

    /// <summary>
    /// Modelo de respuesta de estado de factura electrónica:
    /// GET /api/Facturas/estado/{codfactura}
    /// </summary>
    public class EfactFacturaEstadoResponse
    {
        [JsonProperty("codfactura")]
        public long? CodFactura { get; set; }

        [JsonProperty("estado")]
        public string Estado { get; set; }

        [JsonProperty("autorizada")]
        public bool? Autorizada { get; set; }

        [JsonProperty("estadoSri")]
        public string EstadoSri { get; set; }

        [JsonProperty("mensaje")]
        public string Mensaje { get; set; }

        [JsonProperty("numeroAutorizacion")]
        public string NumeroAutorizacion { get; set; }

        [JsonProperty("fechaAutorizacion")]
        public string FechaAutorizacion { get; set; }

        [JsonProperty("sri")]
        public JObject Sri { get; set; }
    }

    #endregion
}
